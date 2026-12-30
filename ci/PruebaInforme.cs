// MCKAY CARSCAN - Prueba de la 0.32: cada cuadro habla de lo suyo, lo que las computadoras se avisan llega al informe, los datos nuevos y el orden sin repetir.
// Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE). Solo para las pruebas: no va en la app.
using System;
using System.Collections.Generic;
using System.IO;

namespace McKayCarScan
{
    public static class PruebaInforme
    {
        static readonly List<string> mal = new List<string>();
        static void Que(bool si, string que) { if (!si) mal.Add(que); }
        static byte[] Rpm(int n) { return new[] { (byte)(n * 4 >> 8), (byte)(n * 4 & 255) }; }
        static Hallazgo H(Revision rv, string empieza) { return rv.Hallazgos.Find(delegate(Hallazgo h) { return h.Titulo.StartsWith(empieza, StringComparison.Ordinal); }); }
        static string[] Cuadro(Revision rv, string id) { return Informe.Cuadros(rv).Find(delegate(string[] x) { return x[0] == id; }); }
        static string Titulos(Revision rv) { var l = new List<string>(); foreach (var h in rv.Hallazgos) l.Add(h.Nivel + " " + h.Titulo); return string.Join(" / ", l.ToArray()); }
        static ModuloLeido Compu(string tipo, params string[] codigos) { var m = new ModuloLeido { Tipo = tipo, Ecu = "7E" + tipo.Length, Estado = "ok" }; foreach (var c in codigos) m.Errores.Add(new ErrorModulo { Codigo = c, Info = CodigosDb.Buscar(c), Estado = 0x09 }); return m; }
        static Revision Con(Action<Revision> pone) { var rv = new Revision { Monitores = EstadoMonitores.Desde(new byte[] { 0, 7, 0x61, 0 }) }; rv.Instantaneos.Add(Pids.Decodificar(0x0C, Rpm(800), "")); pone(rv); Evaluador.Evaluar(rv); return rv; }

        public static string Todo()
        {
            mal.Clear(); foreach (var p in new Action[] { Cuadros, Red, Limites_, Linea, Fechas, Llamados, Repetido, DePrueba, Llaves }) try { p(); } catch (Exception ex) { mal.Add(p.Method.Name + ": " + ex.Message + " " + ex.StackTrace); }
            return string.Join("; ", mal.ToArray());
        }

        // «Fallas» dice en qué computadora están, y «Frenos» habla solo de los frenos
        static void Cuadros()
        {
            var rv = Con(delegate(Revision r) { r.Modulos.Add(Compu("carroceria", "B1015")); }); string[] f = Cuadro(rv, "errores"), fr = Cuadro(rv, "computadoras");
            Que(f[2] == "1 falla" && f[4].Contains("Carrocería") && !f[4].Contains("Motor"), "la falla es de la carrocería: " + f[2] + " " + f[4]); Que(fr[1] == "Frenos" && fr[2] == "No se leyeron" && fr[3] == "info", "los frenos no se leyeron: " + fr[2] + " " + fr[3]);
            rv = Con(delegate(Revision r) { r.Modulos.Add(Compu("frenos")); }); fr = Cuadro(rv, "computadoras"); Que(fr[2] == "Sin fallas" && fr[3] == "ok", "frenos leídos: " + fr[2]);
            rv = Con(delegate(Revision r) { r.Modulos.Add(Compu("frenos", "C0035")); }); fr = Cuadro(rv, "computadoras"); Que(fr[2] == "1 falla" && fr[3] == "problema", "frenos con falla: " + fr[2] + " " + fr[3]);
            var b = H(Con(delegate(Revision r) { r.Modulos.Add(Compu("carroceria", "B1015")); }), "Sin "); Que(b == null, "con una falla en otra computadora no dice que el auto no tiene: " + (b == null ? "" : b.Titulo));
        }

        // Los avisos de la red: solo si están prendidos, los que se prenden al dar contacto solo con el motor en marcha, y siempre «a probar»
        static Revision Oye(int rpm, params string[] mensajes)
        {
            var a = AutoVirtual.Crear("c3"); a.DemoraMs = 0; a.Quieto = true; a.Ecus[0].Pids[0x0C] = Rpm(rpm); a.Red.RemoveAll(delegate(MensajeVirtual m) { return m.Id == "208"; });      // lo demás queda: por la red también dice su chasis
            foreach (var x in mensajes) { var q = x.Split(' '); a.Red.RemoveAll(delegate(MensajeVirtual m) { return m.Id == q[0]; }); var d = Elm.Hex(q[1]); var n = new int[d.Length]; for (int i = 0; i < n.Length; i++) n[i] = d[i]; a.Manda("500", q[0], 100, n); }
            PruebaEscucha.Espia e; var o = PruebaEscucha.Conectar(a, out e); var rv = o.Revisar(null, "", ""); Que(PruebaPuente.LoRaro(e.Mandado).Length == 0, "solo lee: " + PruebaPuente.LoRaro(e.Mandado)); return rv;
        }
        static void Red()
        {
            var rv = Oye(800, "50D 0400000000000000"); var h = H(rv, "El auto avisa que las pastillas"); Que(h != null && h.Nivel == "atencion" && h.Certeza == "dudoso" && h.Detalle.Contains("A probar"), "pastillas gastadas: " + Titulos(rv));
            Que(Repaso.De(rv).Buscar("frenos").Nivel == "atencion" && Reporte.Historia(rv).Exists(delegate(GrupoInforme g) { return g.Id == "red" && g.Filas.Exists(delegate(Renglon f) { return f.Nombre.StartsWith("Pastillas", StringComparison.Ordinal); }); }), "van en la tarjeta de los frenos"); Que(Informe.QueRevisar(rv).Exists(delegate(string s) { return s.Contains("pastillas") && s.Contains("a probar"); }) && Cuadro(rv, "computadoras")[2] == "Para mirar", "y en la hoja: " + string.Join(" / ", Informe.QueRevisar(rv).ToArray()));
            rv = Oye(800, "50D 0000000000000000", "588 0000000000000000", "495 0000000000", "348 0000000000000000"); Que(!rv.Hallazgos.Exists(delegate(Hallazgo x) { return AvisosRed.Tarjeta(x.Titulo).Length > 0; }) && AvisosRed.Prendidos(rv).Count == 0, "sin avisos no dice nada: " + Titulos(rv));
            rv = Oye(0, "50D 0100000000000000", "588 0000010000000000"); Que(H(rv, "El ABS pide") == null && H(rv, "El auto avisa poca") == null, "en contacto, la luz del ABS y la del aceite son normales: " + Titulos(rv));
            rv = Oye(800, "50D 0100000000000000", "588 0000010000000000"); Que(H(rv, "El ABS pide") != null && H(rv, "El auto avisa poca") != null, "con el motor en marcha, no: " + Titulos(rv));
            rv.Red.De = rv.Fecha.AddDays(-3); Que(AvisosRed.Prendidos(rv).Count == 0, "los de otro día no son de hoy");
            rv = Oye(0, "792 0000000000000000".Substring(0, 18)); var c = Reporte.Computadoras(rv).Find(delegate(Renglon f) { return f.Tipo == "carroceria"; }); Que(c != null && !c.Sabe && c.Nota.Contains("no tiene fallas guardadas (a probar)"), "la carrocería avisa sola: " + (c == null ? "" : c.Valor + " " + c.Nota));
        }

        // La sonda y el catalizador, con el límite del propio auto (los números son los de un C3 y un 208)
        static void Limites_()
        {
            var l = Modo06.Desde(Elm.Hex("4601010A0E660E660E6601091001E0002807D0010A10029400C80834010B02280000FFFF")); l.AddRange(Modo06.Desde(Elm.Hex("462181036FFC00008FA0"))); l.AddRange(Modo06.Desde(Elm.Hex("4642A10B02D2015F0289")));
            var r = Reporte.Sonda(new Revision { Modo06 = l }); var t = new List<string>(); foreach (var f in r) t.Add(f.Nombre + " " + f.Valor + " " + f.Nota + " " + f.Nivel); string j = string.Join(" | ", t.ToArray());
            Que(r.Count == 3 && j.Contains("entre cambios 0,48 s De 0,04 s a 2,00 s") && j.Contains("ida y vuelta 0,66 s De 0,20 s a 2,10 s") && j.Contains("Catalizador 287 Máximo 368"), "contra su límite: " + j);
            Que(r.TrueForAll(delegate(Renglon f) { return f.Nivel == "dato" && f.Parte > 0 && f.Parte < 1; }), "sin opinar");
            Que(Reporte.Sonda(new Revision { Modo06 = Modo06.Desde(Elm.Hex("4621810000000000FFFF")) }).Count == 0, "sin límite no se muestra");
        }

        // A qué km se borraron. Si no cierra, o el auto no lo guarda, no se inventa
        static void Linea()
        {
            Func<double, double, Revision> de = delegate(double km, double desde) { var rv = new Revision { Monitores = EstadoMonitores.Desde(new byte[] { 0, 7, 0x61, 0 }), KmDesdeBorrado = desde }; rv.Km.Referencia = km; return rv; };
            var a = de(120000, 21450); Que(Reporte.BorradoEn(a) == 98550 && Reporte.BorradoFrase(a).Contains("98.550 km") && Reporte.BorradoFrase(a).Contains("hace 21.450 km") && Dibujos.LineaKm(a) != null, "borradas a los 98.550: " + Reporte.BorradoFrase(a));
            Que(double.IsNaN(Reporte.BorradoEn(de(120000, 65535))) && double.IsNaN(Reporte.BorradoEn(de(5000, 21450))) && double.IsNaN(Reporte.BorradoEn(de(double.NaN, 100))), "los que no cierran");
            a = de(120000, double.NaN); Que(Dibujos.LineaKm(a) == null && Reporte.BorradoFrase(a).StartsWith("Este auto no guarda", StringComparison.Ordinal), "si no lo guarda, lo dice");
            a = de(45377, 8200); a.Km.Resultado = "nocoincide"; Que(double.IsNaN(Reporte.BorradoEn(a)) && Reporte.BorradoFrase(a).Length == 0 && Dibujos.LineaKm(a) == null, "si los km no coinciden, no se dice a cuántos fue: " + Reporte.BorradoFrase(a));
            a = de(120000, double.NaN); a.KmConLuz = 860; Que(double.IsNaN(Reporte.LuzDesde(a)), "con la luz apagada no se sabe cuándo fue"); a.Monitores = EstadoMonitores.Desde(new byte[] { 0x81, 7, 0x61, 0 }); Que(Reporte.LuzDesde(a) == 119140 && Dibujos.LineaKm(a) != null, "luz prendida desde los 119.140");
        }

        // Cuándo programaron el motor: un 208, un C3 y un Palio de verdad
        static void Fechas()
        {
            var v = new PiezaPsa { Computadora = "V345" }; var m = new PiezaPsa { Computadora = "ME749_EC5" };
            Que(PiezasPsa.Programada(v, Elm.Hex("CB810000060D0D080FC1060B050D080FFE02000001919997")) == new DateTime(2015, 8, 13), "208"); Que(PiezasPsa.Programada(m, Elm.Hex("81740000031617040D070A153217040DFE02000002673921")) == new DateTime(2013, 4, 23), "C3");
            Que(PiezasPsa.Programada(m, Elm.Hex("81740000031617040D070A1532000000FE02000002673921")) == DateTime.MinValue && PiezasPsa.Programada(new PiezaPsa { Computadora = "J34P" }, Elm.Hex("CB810000060D0D080FC1060B050D080FFE02000001919997")) == DateTime.MinValue && PiezasPsa.Programada(v, new byte[3]) == DateTime.MinValue, "si no es una fecha, o no se sabe dónde está, no se dice");
            DateTime f; Que(LectorModulos.FechaBcd(Elm.Hex("20160318"), out f) && f == new DateTime(2016, 3, 18), "Palio");
        }

        // Los llamados de la marca: uno por tema, el oficial, y arriba de todo
        static void Llamados()
        {
            foreach (var x in new[] { "Fiat|Palio|2017", "Citroën|C3|2014" })
            {
                var q = x.Split('|'); var rv = new Revision { Auto = new AutoReconocido { Marca = q[0], Modelo = q[1], Anio = q[2] } }; var l = Avisos.DeCampanas(rv).FindAll(delegate(AvisoModelo a) { return a.Titulo == "Airbag Takata"; });
                Que(l.Count == 1 && l[0].Quien.StartsWith("Aviso oficial", StringComparison.Ordinal) && Avisos.Llamado(l).Contains("airbag Takata"), x + ": " + l.Count + " " + (l.Count > 0 ? l[0].Quien : ""));
            }
            Que(Avisos.Llamado(new List<AvisoModelo>()).Length == 0, "sin llamados no hay renglón");
        }

        // Lo que ya está en «Fallas» o en los km no se repite, y las listas vacías van en un renglón
        static void Repetido()
        {
            var rv = PruebaArranque.Leer("fallas", -1, "", ""); var l = new List<string>(); foreach (var h in rv.Hallazgos) if (h.Nivel != "ok" && h.Nivel != "dato" && !Reporte.YaEsta(rv, h)) l.Add(h.Titulo); string t = string.Join(" / ", l.ToArray());
            Que(l.Count > 0 && !t.Contains("falla prendida") && !l.Exists(delegate(string s) { return s.StartsWith("Tiene ", StringComparison.Ordinal) || s.Contains("guardada"); }), "sin repetir: " + t); Que(Reporte.DeLasFallas(rv).Count >= 3, "al pie, la luz y la foto");
            rv = PruebaArranque.Leer("sano", -1, "", ""); var g = Reporte.Historia(rv)[0]; int n = g.Filas.FindAll(delegate(Renglon f) { return f.Valor == "Ninguna"; }).Count; Que(n == 1 && g.Filas[0].Nombre.StartsWith("Guardadas", StringComparison.Ordinal), "un solo «Ninguna»: " + n); Que(Reporte.DeLasFallas(rv).Count == 0, "sin fallas no hay nada al pie");
        }

        // Al pasar el mouse por un auto de prueba, lo que dice es lo que después sale en el informe
        static void DePrueba()
        {
            foreach (var x in AutoVirtual.Lista)
            {
                string que = AutoVirtual.Crear(x[0]).QueTiene(); var rv = PruebaArranque.Leer(x[0], -1, "", ""); var j = rv.Juntos();
                Que(j.Count == 0 ? que.StartsWith("Sin fallas", StringComparison.Ordinal) : que.StartsWith("Tiene " + j.Count + " falla", StringComparison.Ordinal), x[0] + ": «" + que.Split('\n')[0] + "» y el informe tiene " + j.Count);
                foreach (var c in j) Que(que.Contains(c.Codigo), x[0] + ": no nombra " + c.Codigo); Que(que.Contains("Luz de falla prendida") == (rv.Monitores != null && rv.Monitores.LuzFalla), x[0] + ": la luz");
            }
        }

        // Con la llave afuera no es que el motor siga en marcha, ni que el adaptador esté trabado
        static object Esperar(Tarea t) { for (int i = 0; i < 6000 && !t.Terminada; i++) System.Threading.Thread.Sleep(20); return t.Resultado; }
        static void Llaves()
        {
            var s = new Sesion(); string era = Historial.Carpeta; Historial.Carpeta = Path.Combine(Path.GetTempPath(), "carscan-llave");
            try
            {
                Esperar(s.Conectar("virtual", "sano")); var a = ((CanalVirtual)((CanalRegistrado)s.Obd.Elm.Canal).Dentro).Auto; a.DemoraMs = 0; a.Obedece = false; byte[] anda = a.Ecus[0].Pids[0x0C]; a.Ecus[0].Pids[0x0C] = Rpm(0); Esperar(s.Revisar("", "", ""));
                a.SinContacto = true; Tarea t = s.SumarMotor(); Esperar(t); Que((t.Error ?? "").Contains("contacto"), "llave afuera, «Ya lo arranqué»: " + t.Error); t = s.LeerAirbag(); Esperar(t); Que((t.Error ?? "").Contains("contacto"), "llave afuera, el airbag: " + t.Error);
                a.SinContacto = false; a.Ecus[0].Pids[0x0C] = anda; t = s.LeerAirbag(); Esperar(t); Que((t.Error ?? "").Contains("en marcha"), "con el motor en marcha no se lee: " + t.Error); s.Desconectar();
                // El de prueba obedece: la app lo apaga sola para leer el airbag, y lo deja como estaba
                s.OlvidarLoDeHoy(); Esperar(s.Conectar("virtual", "sano")); a = ((CanalVirtual)((CanalRegistrado)s.Obd.Elm.Canal).Dentro).Auto; a.DemoraMs = 0; var rv = (Revision)Esperar(s.Revisar("", "", "")); bool falta = rv != null && rv.EnMarcha && rv.Airbag == null; t = s.LeerAirbag(); Esperar(t);
                Que(falta && s.Ultima.Airbag != null && s.Ultima.Airbag.Estado == "ok" && s.Ultima.EnMarcha && s.Obd.LeerPidMotor(0x0C).Valor > 300, "el de prueba se apaga y se prende solo: " + t.Error); s.Desconectar();
            }
            finally { Historial.Carpeta = era; }
        }
    }
}

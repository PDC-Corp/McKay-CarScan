// MCKAY CARSCAN - Prueba de lo que trae la 0.41: los códigos propios de Peugeot y Citroën, el Onix nuevo, el filtro de partículas, las horas regulando, las luces que se escuchan y los autos que se reconocen por el chasis.
// Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE). Solo para las pruebas: no va en la app.
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace McKayCarScan
{
    public static class PruebaNuevos
    {
        static readonly List<string> mal = new List<string>();
        static void Que(bool si, string que) { if (!si) mal.Add(que); }
        static Revision Con(Action<Revision> pone) { var rv = new Revision { Monitores = EstadoMonitores.Desde(new byte[] { 0, 7, 0x61, 0 }) }; pone(rv); Evaluador.Evaluar(rv); return rv; }

        public static string Todo()
        {
            mal.Clear(); foreach (var p in new Action[] { CodigosPeugeot, PeugeotEntero, PeugeotNuevo }) try { p(); } catch (Exception ex) { mal.Add(p.Method.Name + ": " + ex.GetType().Name + " " + ex.Message); }
            return string.Join("; ", mal.ToArray());
        }

        // ---- Peugeot, Citroën y DS: el mismo número, según qué computadora lo dio ----
        static PiezaPsa Pieza(string tipo, string cual) { return new PiezaPsa { Tipo = tipo, Computadora = cual }; }
        static ModuloLeido Compu(string tipo, string ecu, string cual, params string[] codigos) { var m = new ModuloLeido { Tipo = tipo, Ecu = ecu, Estado = "ok", Pieza = cual.Length > 0 ? Pieza(tipo, cual) : null }; foreach (var c in codigos) m.Errores.Add(new ErrorModulo { Codigo = c, Info = CodigosDb.Buscar(c, "psa") }); return m; }
        static void CodigosPeugeot()
        {
            Que(CodigosPsa.Cantidad >= 1400, "códigos: " + CodigosPsa.Cantidad);
            var i = CodigosDb.Buscar("C1320", "psa/frenos/ESP81"); Que(i.Conocido && i.Titulo == "Sensor de velocidad de la rueda delantera izquierda" && i.Confirmado == "computadora" && Fichas.DeCodigo("C1320", i.Familia).Certeza == "probable", "rueda: " + i.Titulo);
            i = CodigosDb.Buscar("C1320", "psa/frenos"); Que(i.Conocido && i.Confirmado == "todas" && Fichas.DeCodigo("C1320", i.Familia).Certeza == "dudoso", "sin saber la computadora, dudoso: " + i.Titulo + " " + i.Confirmado);
            // El mismo número, dos cosas distintas: sin saber cuál es, no se dice ninguna
            string a = CodigosDb.Buscar("C1301", "psa/frenos/ABSMK100").Titulo, b = CodigosDb.Buscar("C1301", "psa/frenos/ESP81").Titulo; i = CodigosDb.Buscar("C1301", "psa/frenos");
            Que(a != b && a.StartsWith("Sensor de presión", StringComparison.Ordinal) && b.StartsWith("No coinciden", StringComparison.Ordinal) && !i.Conocido && Fichas.DeCodigo("C1301", "psa/frenos").Porque.Contains("según la computadora"), "C1301: " + a + " / " + b + " / " + i.Titulo);
            // Ni en otra computadora del auto, ni en otra marca
            Que(!CodigosDb.Buscar("C1320", "psa/direccion").Conocido && !CodigosDb.Buscar("C1320", "psa/motor").Conocido && !CodigosDb.Buscar("C1320", "psa/tablero").Conocido && !CodigosDb.Buscar("C1320", "psa").Conocido, "C1320 es de los frenos");
            foreach (var f in new[] { "", "vw", "ford", "toyota", "gm", "gmlan", "fiat", "fiat50", "fca", "renault", "nissan", "hyundai", "opel" }) { i = CodigosDb.Buscar("C1389", f); Que(!i.Titulo.StartsWith("Nivel de líquido de freno", StringComparison.Ordinal), "C1389 en " + f + ": " + i.Titulo); }
            // Los de la norma no cambian
            Que(CodigosDb.Buscar("P0301", "psa/motor/V345").Titulo == CodigosDb.Buscar("P0301").Titulo && Fichas.DeCodigo("P0301", "psa/motor/V345").Id == "codigo:P0301" && Piezas.DeCodigo("P0301", "psa/motor/V345")[1] == "cil1", "P0301 es el de siempre");
            foreach (var k in CodigosPsa.Claves) { string c = k.Split('|')[1]; if (CodigosDb.EsDeLaNorma(c)) { Que(false, c + " ya está en la norma"); break; } }
            // Ningún renglón vacío, y cada pieza que señala existe
            var usadas = new HashSet<string>(); foreach (var c in Piezas.Codigos) if (c.IndexOf('|') < 0) { var w = Piezas.DeCodigo(c, ""); if (w != null) usadas.Add(w[0] + "|" + w[1]); }
            int n = 0; foreach (var k in CodigosPsa.Claves) { var q = k.Split('|'); foreach (var x in CodigosPsa.Todos(q[1])) { n++; if (x.Titulo.Length < 4 || x.Titulo.Length > 110 || char.IsLower(x.Titulo[0])) Que(false, "título raro: " + k + " " + x.Titulo); if (!x.Familia.StartsWith("psa/", StringComparison.Ordinal)) Que(false, k); var w = Piezas.DeCodigo(q[1], x.Familia); if (w != null && !usadas.Contains(w[0] + "|" + w[1])) Que(false, "no hay dibujo de " + w[0] + "|" + w[1] + " (" + k + ")"); } }
            Que(n > 1500, "significados: " + n);

            // En una revisión: cada falla con su computadora, y la lista dice el significado
            var rv = Con(delegate(Revision r) { r.Familia = "psa"; r.Marca = "Peugeot"; r.Modulos.Add(Compu("frenos", "68D", "ABSMK100", "C1320", "C1301")); r.Modulos.Add(Compu("direccion", "695", "DAE", "U1118")); r.MotorPropio = Compu("motor", "688", "V345"); r.Codigos.Add(new CodigoLeido { Codigo = "P1351", Tipo = "Guardado", Ecu = "7E8", Modulo = "Motor", Info = CodigosDb.Buscar("P1351") }); });
            var t = new Dictionary<string, string>(); foreach (var j in rv.Juntos()) t[j.Codigo] = j.Titulo;
            Que(t.Count == 4 && t["C1320"].Contains("delantera izquierda") && t["C1301"].StartsWith("Sensor de presión", StringComparison.Ordinal) && t["U1118"].Contains("BSI"), "en la revisión: " + string.Join(" / ", new List<string>(t.Values).ToArray()));
            // La misma falla en dos computadoras, con la misma explicación: una sola vez. Si cada una la usa para otra cosa, se dicen las dos
            rv = Con(delegate(Revision r) { r.Familia = "psa"; r.Modulos.Add(Compu("frenos", "68D", "ABSMK100", "U1003", "C1418")); r.Modulos.Add(Compu("direccion", "695", "GEP", "U1003", "C1418")); r.Modulos.Add(Compu("caja", "689", "BVA_AL4", "P1770")); });
            var l = rv.Juntos(); var dos = l.Find(delegate(CodigoJunto j) { return j.Codigo == "U1003"; }); Que(l.Count == 3 && dos.Titulo == "Red CAN del auto: falla de comunicación" && dos.Donde.Count == 2, "la misma en las dos: " + dos.Titulo + " " + dos.DondeTexto);
            Que(l.Find(delegate(CodigoJunto j) { return j.Codigo == "P1770"; }).Titulo == "Caja: aceite gastado", "la caja");
            string f1 = CodigosDb.Buscar("C1398", "psa/frenos/ESP90").Titulo, f2 = CodigosDb.Buscar("C1398", "psa/direccion/DAE_UDS").Titulo;
            rv = Con(delegate(Revision r) { r.Familia = "psa"; r.Modulos.Add(Compu("frenos", "68D", "ESP90", "C1398")); r.Modulos.Add(Compu("direccion", "695", "DAE_UDS", "C1398")); }); Que(f1 != f2 && rv.Juntos()[0].Titulo.Contains(f1) && rv.Juntos()[0].Titulo.Contains(f2), "dos cosas distintas: " + rv.Juntos()[0].Titulo);
            // Un auto de otra marca con la misma falla: nada cambia
            rv = Con(delegate(Revision r) { r.Familia = "fca"; r.Modulos.Add(Compu("frenos", "504", "", "C1320")); }); Que(rv.Juntos()[0].Titulo.IndexOf("rueda delantera izquierda", StringComparison.Ordinal) < 0, "en otra marca: " + rv.Juntos()[0].Titulo);
            // Buscado a mano
            var todo = CodigosPsa.Todos("C1301"); Que(todo.Count == 2 && todo[0].QueEs.Contains("más de una vez") && CodigosPsa.DeQuien(todo[0].Familia) == "Peugeot, Citroën, DS (computadora de los frenos)", "a mano: " + todo.Count); Que(CodigosPsa.Todos("P0301").Count == 0 && CodigosPsa.Todos("C9999").Count == 0, "lo que no está, no está");
        }

        // Un C3 de punta a punta: la falla de los frenos sale con su explicación, y todo lo que se mandó fue leer
        static void PeugeotEntero()
        {
            var a = AutoVirtual.Crear("c3"); a.DemoraMs = 0; a.Quieto = true; var f = a.Modulos.Find(delegate(ModuloVirtual m) { return m.Pide == "6AD"; }); f.Errores.Add("C1330-05"); PruebaEscucha.Espia e; var o = PruebaEscucha.Conectar(a, out e); var rv = o.Revisar(null, "Citroën", "");
            var j = rv.Juntos().Find(delegate(CodigoJunto x) { return x.Codigo == "C1330"; }); Que(j != null && j.Titulo == "Sensor de velocidad de la rueda delantera derecha" && j.Info.Confirmado == "computadora", "el C3: " + (j == null ? "no salió" : j.Titulo + " " + j.Info.Familia)); Que(PruebaPuente.LoRaro(e.Mandado).Length == 0, "solo lee: " + PruebaPuente.LoRaro(e.Mandado));
            Que(CodigosDb.Buscar("P0460", "psa/motor/ME749_EC5").Titulo == CodigosDb.Buscar("P0460").Titulo, "P0460");
            var v = Piezas.Ver(rv).Find(delegate(PiezaVista p) { return p.Codigos.Contains("C1330"); }); Que(v != null && v.Id == "freno", "la pieza: " + (v == null ? "ninguna" : v.Id));
            string inf = Informe.Html(rv); Que(inf.Contains("rueda delantera derecha"), "el informe");
        }

        // Uno nuevo: contesta en la forma de ahora y da su número de pieza con 22 F0 FE o 22 F0 80
        static void PeugeotNuevo()
        {
            var a = new AutoVirtual(); a = AutoVirtual.Crear("c3"); a.DemoraMs = 0; a.Quieto = true; a.Modulos.Clear();
            var m = a.Modulo("6AD", "68D", "VF3CCHNZTHT000001"); m.Errores.Add("C1391-00-09"); m.Datos["22F0FE"] = Elm.Hex("0000000000000000000000000000000000000000FE789033".Substring(0, 42) + Numero("frenos", "ESPMK100_UDS"));
            m = a.Modulo("6B5", "695", "VF3CCHNZTHT000001"); m.Errores.Add("C1202-00-09"); m.Datos["22F080"] = Elm.Hex(NumeroLargo("direccion", "GEP_UDS") + "000996");
            PruebaEscucha.Espia e; var o = PruebaEscucha.Conectar(a, out e); var rv = o.Revisar(null, "Peugeot", ""); var fr = rv.Modulos.Find(delegate(ModuloLeido x) { return x.Tipo == "frenos"; }); var di = rv.Modulos.Find(delegate(ModuloLeido x) { return x.Tipo == "direccion"; });
            Que(fr != null && fr.Pieza != null && fr.Pieza.Computadora == "ESPMK100_UDS" && di != null && di.Pieza != null && di.Pieza.Computadora == "GEP_UDS", "las reconoce: " + (fr == null || fr.Pieza == null ? "-" : fr.Pieza.Computadora) + " " + (di == null || di.Pieza == null ? "-" : di.Pieza.Computadora));
            var t = new List<string>(); foreach (var j in rv.Juntos()) t.Add(j.Codigo + " " + j.Titulo + " " + j.Info.Confirmado); string s = string.Join(" / ", t.ToArray()); Que(s.Contains("C1391 Torque del motor: no responde al pedido del ESP computadora") && s.Contains("C1202 Dirección asistida recalentada computadora"), "y dice qué es: " + s);
            Que(PruebaPuente.LoRaro(e.Mandado).Length == 0, "solo lee: " + PruebaPuente.LoRaro(e.Mandado));
        }
        static string Numero(string tipo, string cual) { return Buscar(tipo, cual, 6); }
        static string NumeroLargo(string tipo, string cual) { return Buscar(tipo, cual, 10); }
        static string Buscar(string tipo, string cual, int cifras)
        {
            foreach (var l in File.ReadAllLines(Path.Combine(Path.GetDirectoryName(Piezas.Carpeta), "psa-piezas.tsv"), Encoding.UTF8)) { var p = l.Split('\t'); if (p.Length > 5 && p[0] == tipo && p[1] == cual) foreach (var n in p[5].Split(' ')) if (n.Length == cifras) return n; } return new string('0', cifras);
        }
    }
}

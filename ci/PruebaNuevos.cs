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
            mal.Clear(); foreach (var p in new Action[] { CodigosPeugeot, PeugeotEntero, PeugeotNuevo, OnixNuevo, Filtro, Horas, LuzMazda, PorChasis, CopiarPorChasis, TablaRota }) try { p(); } catch (Exception ex) { mal.Add(p.Method.Name + ": " + ex.GetType().Name + " " + ex.Message); }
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
            var todo = CodigosPsa.Todos("C1301"); Que(todo.Count == 2 && todo[0].QueEs.Contains("más de una vez") && CodigosPsa.DeQuien(todo[0]) == "Peugeot, Citroën, DS (computadora de los frenos)", "a mano: " + todo.Count); var iguales = new HashSet<string>(); todo = CodigosPsa.Todos("U1118"); foreach (var x in todo) iguales.Add(x.Titulo); Que(todo.Count > 1 && iguales.Count == todo.Count && CodigosPsa.DeQuien(todo[0]) == "Peugeot, Citroën, DS (computadora del motor, de la caja, de los frenos y de la dirección)", "lo mismo, una sola vez: " + todo.Count + " " + CodigosPsa.DeQuien(todo[0])); Que(CodigosPsa.Todos("P0301").Count == 0 && CodigosPsa.Todos("C9999").Count == 0, "lo que no está, no está");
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
        // ---- El Onix nuevo: habla con números largos. La caja y la vida del aceite, como en uno de 2022 ----
        static AutoVirtual Chevrolet(string vin, int protocolo, string motor) { var a = AutoVirtual.Crear("fiesta"); a.DemoraMs = 0; a.Protocolo = protocolo; a.Modulos.Clear(); a.Quieto = true; var m = a.Ecus[0]; m.Id = motor; m.Vin = vin; m.Guardados.Clear(); m.Pendientes.Clear(); m.Pids[0x01] = new byte[] { 0, 7, 0x65, 0 }; return a; }
        static void OnixNuevo()
        {
            var a = Chevrolet("9BGEA48A0NG123456", 7, "18DAF111"); a.Modulo("18DA11F1", "18DAF111", "9BGEA48A0NG123456").Datos["224DC0"] = new byte[] { 0xD9 }; a.Modulo("18DA18F1", "18DAF118", "9BGEA48A0NG123456").Errores.Add("P0741-00-09");
            PruebaEscucha.Espia e; var o = PruebaEscucha.Conectar(a, out e); var rv = o.Revisar(null, "", ""); var c = rv.Modulos.Find(delegate(ModuloLeido m) { return m.Tipo == "caja"; });
            Que(rv.Auto.Modelo == "Onix" && rv.AceiteQueda == 85, "Onix 2022, vida del aceite: " + rv.Auto.Titulo + " " + rv.AceiteQueda); Que(c != null && c.Contesto && c.Ecu == "18DAF118" && c.Errores.Count == 1, "la caja: " + (c == null ? "no está" : c.Estado + " " + c.Ecu + " " + c.Errores.Count)); Que(PruebaPuente.LoRaro(e.Mandado).Length == 0, "solo lee: " + PruebaPuente.LoRaro(e.Mandado));
            Que(Reporte.Historia(rv).Exists(delegate(GrupoInforme g) { return g.Id == "service" && g.Filas.Exists(delegate(Renglon f) { return f.Valor == "85 %" && f.Nivel == "dato"; }); }), "se ve en Service");
            // El Onix de antes (Joy) habla con números cortos: no se le pregunta. Y si contesta otra cosa, no se cree
            a = Chevrolet("9BGKS48A0LG123456", 6, "7E8"); o = PruebaEscucha.Conectar(a, out e); rv = o.Revisar(null, "", ""); Que(double.IsNaN(rv.AceiteQueda) && !e.Mandado.Contains("224DC0"), "a un Joy no se le pregunta"); var q = DeMarca.Todos.Find(delegate(DatoDeMarca x) { return x.Marca == "Chevrolet"; });
            Que(q != null && DeMarca.Valor(q, new byte[] { 0xD9 }) == 85 && DeMarca.Valor(q, new byte[] { 255 }) == 100 && DeMarca.Valor(q, new byte[] { 0 }) == 0 && double.IsNaN(DeMarca.Valor(q, new byte[] { 1, 2 })) && double.IsNaN(DeMarca.Valor(q, null)), "la cuenta");
            Que(DeMarca.Para(new AutoReconocido { Marca = "Chevrolet", Modelo = "Onix", Anio = "2022" }, "", false) == null && DeMarca.Para(new AutoReconocido { Marca = "Chevrolet", Modelo = "Onix", Anio = "2018" }, "", true) == null && DeMarca.Para(new AutoReconocido { Marca = "Fiat", Modelo = "Argo", Anio = "2022" }, "", true) == null, "solo los de números largos, desde 2020");
        }

        // ---- El filtro de partículas: los números son de autos de verdad (OBDb) ----
        static string F(string hexa) { var f = FiltroParticulas.De(Elm.Hex(hexa)); return f == null ? "nada" : f.Km + " km " + f.Minutos + " min" + (f.Limpiando ? " limpiando" : ""); }
        static void Filtro()
        {
            foreach (var x in new[] { "7F000000DE005D|93 km 222 min", "7F002B010400CA|202 km 260 min", "7F0096027702 3C|572 km 631 min".Replace(" 3C", "3C"), "7302820 39E0320|800 km 926 min".Replace(" ", ""), "5F00BA000000CD|205 km -1 min", "1F00FF00000000|nada", "00000000000000|nada", "0300000000 0000|nada".Replace(" ", ""), "53 00FF00000123|291 km -1 min".Replace(" ", ""), "7F01FF01A10114|276 km 417 min limpiando", "7F0000FFFFFFFF|nada", "7F0000|nada", "3F000000DE005D|-1 km 222 min", "5F000000DE005D|93 km -1 min", "1F000000DE005D|nada", "7E010000DE005D|93 km 222 min" /* si el primer byte no dice que lo trae, no se cree */ })
            { var p = x.Split('|'); string s = F(p[0]), debe = p[1].Replace("km", " km ").Replace("min", " min").Replace("  ", " ").Trim(); Que(s.Replace(" ", "") == debe.Replace(" ", ""), p[0] + ": " + s + " y era " + debe); }
            var a = AutoVirtual.Crear("fiesta"); a.DemoraMs = 0; a.Ecus[0].Pids[0x8B] = Elm.Hex("7F000000DE005D"); PruebaEscucha.Espia e; var o = PruebaEscucha.Conectar(a, out e); var rv = o.Revisar(null, "", ""); var g = Reporte.Uso(rv).Filas.Find(delegate(Renglon f) { return f.Nombre.StartsWith("El filtro de partículas", StringComparison.Ordinal); });
            Que(g != null && g.Valor == "93 km" && g.Nivel == "dato" && g.Nota.Contains("222 minutos"), "se ve en Uso: " + (g == null ? "no" : g.Valor + " " + g.Nota + " " + g.Nivel));
            a = AutoVirtual.Crear("fiesta"); a.DemoraMs = 0; o = PruebaEscucha.Conectar(a, out e); rv = o.Revisar(null, "", ""); Que(rv.Filtro == null && !e.Mandado.Contains("018B") && !Reporte.Uso(rv).Filas.Exists(delegate(Renglon f) { return f.Nombre.Contains("filtro"); }), "si no lo tiene, no se pregunta ni aparece");
        }

        // ---- Las horas: 017F trae las de marcha y, a veces, las que estuvo regulando ----
        static void Horas()
        {
            byte[] ranger = Elm.Hex("0300CD935C004751FB00000000"), bmw = Elm.Hex("0100866F3000000000FFFFFFFF"), nada = Elm.Hex("0000941BA400112A8000000000"), mal_ = Elm.Hex("03000F42400010000000000000");
            Que(Math.Round(Obd.Horas(ranger)) == 3742 && Math.Round(Obd.Regulando(ranger)) == 1298, "la Ranger 2021: " + Obd.Horas(ranger) + " " + Obd.Regulando(ranger)); Que(Obd.Horas(bmw) > 2000 && double.IsNaN(Obd.Regulando(bmw)), "una BMW que solo da las de marcha"); Que(double.IsNaN(Obd.Horas(nada)) && double.IsNaN(Obd.Regulando(nada)), "si dice que no las trae, no"); Que(double.IsNaN(Obd.Regulando(Elm.Hex("0100CD935C004751FB00000000"))), "si dice que no trae las de regulando, no"); Que(!double.IsNaN(Obd.Horas(mal_)) && double.IsNaN(Obd.Regulando(mal_)), "regulando no puede ser más que en marcha");
            Que(double.IsNaN(Obd.Regulando(null)) && double.IsNaN(Obd.Regulando(new byte[] { 3, 0, 1 })), "cortado");
            var a = AutoVirtual.Crear("fiesta"); a.DemoraMs = 0; a.Ecus[0].Pids[0x7F] = ranger; PruebaEscucha.Espia e; var o = PruebaEscucha.Conectar(a, out e); var rv = o.Revisar(null, "", ""); var f = Reporte.Uso(rv).Filas.Find(delegate(Renglon x) { return x.Nombre == "De esas, regulando"; }); Que(f != null && f.Valor == "1.298 horas" && f.Nota.Contains("35 %"), "se ve en Uso: " + (f == null ? "no" : f.Valor + " " + f.Nota));
        }

        // ---- La luz del ABS en un Mazda: 1 es prendida. Con el motor apagado, o en otra marca, no se dice nada ----
        static bool Abs(string vin, int rpm, string datos)
        {
            var a = AutoVirtual.Crear("fiesta"); a.DemoraMs = 0; a.Quieto = true; a.Modulos.Clear(); a.Red.Clear(); var m = a.Ecus[0]; m.Vin = vin; m.Guardados.Clear(); m.Pendientes.Clear(); m.Pids[0x0C] = new[] { (byte)(rpm * 4 >> 8), (byte)(rpm * 4 & 255) };
            var d = Elm.Hex(datos); var n = new int[d.Length]; for (int i = 0; i < d.Length; i++) n[i] = d[i]; a.Manda("500", "415", 100, n); PruebaEscucha.Espia e; var o = PruebaEscucha.Conectar(a, out e); var rv = o.Revisar(null, "", "");
            string raro = PruebaPuente.LoRaro(e.Mandado.FindAll(delegate(string x) { return x != "1901FF"; })); Que(raro.Length == 0, "solo lee: " + raro); return rv.Hallazgos.Exists(delegate(Hallazgo h) { return h.Titulo == "El ABS pide prender su luz" && h.Nivel == "atencion" && h.Certeza == "dudoso" && h.Porque.Contains("opendbc"); });
        }
        static void LuzMazda()
        {
            const string cx5 = "JM3KFBDM5N0123456"; Que(Abs(cx5, 800, "0100000000000000"), "prendida y con el motor en marcha, avisa"); Que(!Abs(cx5, 0, "0100000000000000"), "en contacto es normal: no avisa"); foreach (var x in new[] { "0000000000000000", "0200000000000000", "0300000000000000", "FC00000000000000", "0000000000000001" }) Que(!Abs(cx5, 800, x), "no avisa con " + x);
            Que(!Abs(cx5, 800, "01000000"), "si tiene otro largo, es otro mensaje"); Que(!Abs("KMHDH41EABU123456", 800, "0100000000000000") && !Abs("8AFAR23N5CJ123456", 800, "0100000000000000"), "en un Hyundai o un Ford, ese número es otra cosa");
        }

        // ---- Los modelos que tienen las computadoras en otros números que los demás de la marca: lo dice el chasis ----
        static List<string> Llamados(PruebaEscucha.Espia e) { var r = new List<string>(); foreach (var m in e.Mandado) { string x = m.Replace(" ", "").ToUpperInvariant(); if (x.StartsWith("ATSH", StringComparison.Ordinal) && x.Length == 7 && x != "ATSH7DF" && !r.Contains(x.Substring(4))) r.Add(x.Substring(4)); } return r; }
        static Revision Con(string vin, out List<string> llamo, params string[] compus)
        {
            var a = AutoVirtual.Crear("fiesta"); a.DemoraMs = 0; a.Quieto = true; a.Modulos.Clear(); a.Red.Clear(); var m = a.Ecus[0]; m.Vin = vin; m.Guardados.Clear(); m.Pendientes.Clear(); m.Pids[0x01] = new byte[] { 0, 7, 0x65, 0 }; m.Pids[0x0C] = new byte[] { 0, 0 }; a.Voltaje = "12.6V";
            foreach (var c in compus) { var q = c.Split(' '); var v = a.Modulo(q[0], q[1], ""); if (q.Length > 2) { v.SinErrores = true; v.Datos["1800FF00"] = Elm.Hex(q[2]); } }
            PruebaEscucha.Espia e; var o = PruebaEscucha.Conectar(a, out e); var rv = o.Revisar(null, "", ""); llamo = Llamados(e); string raro = PruebaPuente.LoRaro(e.Mandado.FindAll(delegate(string x) { return x != "1901FF"; })); Que(raro.Length == 0, vin + ", solo lee: " + raro); return rv;
        }
        static string Leidas(Revision rv) { var l = new List<string>(); foreach (var m in rv.Modulos) if (m.Estado == "ok") l.Add(m.Tipo); l.Sort(StringComparer.Ordinal); return string.Join(" ", l.ToArray()); }
        static void PorChasis()
        {
            List<string> ll; const string jk = "1C4BJWEG0EL123456", jl = "1C4HJXDG0JW000000", renegade = "988611157FK123456";
            // Un Wrangler de 2014: contestan las suyas, con la pregunta de antes (18 00), y a los números de los otros Jeep no se los llama
            var rv = Con(jk, out ll, "784 785 01523440", "788 789 00", "620 504 01B210D0", "6A0 514 00", "688 511 00", "6B0 516 00"); string s = Leidas(rv);
            Que(rv.Familia == "fiat" && s == "climatizador electrica frenos palanca radio tablero", "Wrangler 2014: " + rv.Familia + " " + s); foreach (var n in new[] { "747", "742", "75A", "761", "744", "740", "753", "600", "622", "6E0" }) Que(!ll.Contains(n), "en un Wrangler 2014 llamó al " + n);
            var fr = rv.Modulos.Find(delegate(ModuloLeido m) { return m.Tipo == "frenos"; }); Que(fr != null && fr.Errores.Count == 1 && fr.Errores[0].Codigo == "C1234", "la falla del ABS: " + (fr == null || fr.Errores.Count == 0 ? "no" : fr.Errores[0].Codigo));
            foreach (var n in new[] { "608", "67F", "6FA", "6FB", "6FD", "6FE", "6FF", "700", "702", "7B8" }) Que(!ll.Contains(n), "ese número lo usa el Wrangler para hablar solo: " + n);
            // El que sigue (JL) y un Renegade: los de siempre, y ninguno de los del otro
            foreach (var v in new[] { jl, renegade }) { rv = Con(v, out ll, "747 4C7", "742 4C2"); Que(Leidas(rv).Contains("frenos") && ll.Contains("747") && !ll.Contains("784") && !ll.Contains("620") && !ll.Contains("6A0") && !ll.Contains("688") && !ll.Contains("6B0"), v + ": " + Leidas(rv) + " llamó a " + string.Join(",", ll.ToArray())); }
            // El chasis se mira entero: uno de 2011 que empieza como los nuevos no existe, y un TJ de 2006 tampoco es
            Func<string, string, int> cuantas = delegate(string f, string v) { return ModulosDb.De(f, v).FindAll(delegate(DireccionModulo d) { return d.Chasis.Length > 0; }).Count; };
            foreach (var x in new[] { "1C4BJWA50BL000000|0", "1J4BA5H10BL000000|7", "1C4BJWA50CL000000|7", "1C4BJWDG0JL000000|7", "1C4HJXDG0JW000000|0", "1J4FA49S86P700000|0", "1J4AA2D17AL100000|7", "988611157FK123456|0", "1C4BJW|0", "|0" }) { var p = x.Split('|'); int n = cuantas("fiat", p[0]); Que(n.ToString() == p[1], p[0] + ": " + n); }
            Que(ModulosDb.De("fiat", jk).TrueForAll(delegate(DireccionModulo d) { return d.Chasis.Length > 0 || d.Pide == "7E1"; }) && ModulosDb.KmDe("fiat", jk).TrueForAll(delegate(DatoKm k) { return k.Pide.StartsWith("7E", StringComparison.Ordinal); }) && ModulosDb.De("fiat", renegade).Count == ModulosDb.De("fiat").Count, "en el Wrangler, solo las suyas");
            // La CX-5 nueva: las de todos los Mazda y las suyas. La del botón de arranque, no
            rv = Con("JM3KFBDM5N0123456", out ll, "760 768", "756 75E", "784 78C", "7B7 7BF", "7C4 7CC", "7C6 7CE"); s = Leidas(rv); Que(s.Contains("frenos") && s.Contains("frenomano") && s.Contains("carroceria2") && s.Contains("puntociego puntociego2") && s.Contains("radio") && !ll.Contains("731"), "CX-5 2022: " + s);
            rv = Con("JM3KE2CY5F0123456", out ll, "760 768", "756 75E"); Que(!ll.Contains("756") && !ll.Contains("7C4") && Leidas(rv).Contains("frenos"), "a una CX-5 de 2015, no: " + Leidas(rv));
            // El Clase A de 2012 a 2018. En otro Mercedes no
            rv = Con("WDD1760421J123456", out ll, "632 486", "6B2 496", "60A 481", "732 4A6", "703 4E0", "70B 4E1", "76A 4AD", "772 4AE"); s = Leidas(rv); Que(s == "direccion faroder faroizq frenomano frenos puertader puertaizq tablero" && !ll.Contains("612") && !ll.Contains("68B") && !ll.Contains("64A"), "Clase A: " + s); rv = Con("WDD2050421J123456", out ll, "632 486"); Que(!ll.Contains("632") && !ll.Contains("6B2"), "a un Clase C, no: " + string.Join(",", ll.ToArray()) + " " + rv.Auto.Titulo + " " + rv.Familia);
            // De dónde sale: la fuente es la de ese auto. Dos con el mismo nombre se pisan, y la app mostraba la otra
            foreach (var x in new[] { "computadora:fiat:frenos:784|IfritisZ", "computadora:mazda:radio:784|IfritisZ", "computadora:mercedes:tablero:60A|Mearman", "computadora:gm:caja:18DA18F1|samuvieceli", "arranque:motor|Norma de California", "llegada:frio|CARB" }) { var p = x.Split('|'); Que(Fichas.De(p[0]).Fuentes.Exists(delegate(Fuente f) { return f.Nombre.Contains(p[1]); }), "la fuente de " + x); } Que(Fichas.De("computadora:mazda:radio:784").Porque.Contains("por el chasis") && !Fichas.De("computadora:mazda:frenos").Porque.Contains("por el chasis"), "dice que es por el chasis");
            if (PruebaPuente.Carpeta.Length > 0) { var ids = new HashSet<string>(); foreach (var l in File.ReadAllLines(Path.Combine(PruebaPuente.Carpeta, "fuentes.tsv"), Encoding.UTF8)) if (l.Length > 0 && l[0] != '#') Que(ids.Add(l.Split('\t')[0]), "fuente repetida: " + l.Split('\t')[0]); }
            // Nada de esto se mezcla con los nombres de las demás marcas
            foreach (var n in new[] { "504", "514", "481", "486", "785" }) { var x = ModulosDb.Mejor(delegate(DireccionModulo d) { return d.Contesta == n; }, "fiat"); Que(x == null || x.Chasis.Length == 0, "los nombres sueltos no salen de acá: " + n); } foreach (var d in ModulosDb.Todas) if (d.Chasis.Length > 0) { Que(!LasDemas.EsLlave(d.Familia, d.Pide) && ModulosDb.Nombre(d.Tipo) != d.Tipo && Fichas.De(d.Id).Porque.Length > 10 && Fichas.De(d.Id).Fuentes.Count >= 2, d.Id); Que(ModulosDb.DireccionPorId(d.Id) == d, "se repite: " + d.Id); }
        }

        // «Copiar el auto» y «Aprender con Claude» van a las mismas: si el plan tuviera una de las otras, la app se negaría a preguntarle y la copia se cortaría
        static void CopiarPorChasis()
        {
            foreach (var x in new[] { "fiat 1C4BJWEG0EL123456 7", "mazda JM3KFBDM5N0123456 5", "mercedes WDD1760421J123456 16", "fiat 988611157FK123456 0" })
            {
                var q = x.Split(' '); var plan = PlanCopia.Para(q[0], "can", (Cinta)null, q[1]); var suyas = ModulosDb.De(q[0], q[1]); int n = 0;
                foreach (var p in plan) { if (p.Norma || p.AQuien.Length == 0) continue; var d = suyas.Find(delegate(DireccionModulo y) { return y.Pide == p.AQuien.Split(' ')[0]; }); if (d == null) Que(false, "el plan de " + q[1] + " tiene la " + p.AQuien); else if (d.Chasis.Length > 0) n++; }
                Que(n.ToString() == q[2] && PlanCopia.Para(q[0], "can", (Cinta)null, q[1].Substring(0, 10)).Count == plan.Count, "el plan de " + q[1] + ": " + n + " (y alcanza con los diez primeros, que es lo que queda en una copia)");
            }
            var a = AutoVirtual.Crear("fiesta"); a.DemoraMs = 0; a.Quieto = true; a.Modulos.Clear(); a.Red.Clear(); var m = a.Ecus[0]; m.Vin = "1C4BJWEG0EL123456"; m.Pids[0x0C] = new byte[] { 0, 0 }; a.Voltaje = "12.6V"; a.Modulo("784", "785", ""); a.Modulo("6A0", "514", "");
            PruebaEscucha.Espia e; var o = PruebaEscucha.Conectar(a, out e); var rv = o.Revisar(null, "", ""); e.Mandado.Clear(); var ya = new Dictionary<string, Intercambio>(); foreach (var c in new[] { "785", "514" }) ya[c + "|3E"] = new Intercambio { Contesta = c, Caso = Caso.Contesto }; var dice = new List<string>(); var co = new CorredorPuente(o) { Familia = rv.Familia, Escribir = delegate(string t) { dice.Add(t); } };
            var pl = PlanCopia.Para(rv.Familia, "can", ya, o.ChasisActual); string corte = co.Correr(GuionPuente.Leer(PlanCopia.Faltan(pl, ya, true) + PlanCopia.Faltan(pl, ya, false))); var ll = Llamados(e);
            Que(corte.Length == 0 && !dice.Exists(delegate(string t) { return t.Contains("no se le habla"); }) && ll.Contains("784") && ll.Contains("6A0") && !ll.Contains("747") && !ll.Contains("742") && !ll.Contains("600"), "copiar un Wrangler: " + corte + " llamó a " + string.Join(",", ll.ToArray()));
        }

        // Una tabla que quedó cortada o rota (un disco lleno, un antivirus): se pierde el renglón, pero ninguno pasa a valer para otro auto ni se cae nada
        static void TablaRota()
        {
            string buena = PruebaPuente.Carpeta, c = Path.Combine(Path.GetTempPath(), "carscan-rota-" + Guid.NewGuid().ToString("N")); if (buena.Length == 0) return; Directory.CreateDirectory(c);
            try
            {
                string t = File.ReadAllText(Path.Combine(buena, "computadoras.tsv"), Encoding.UTF8); int desde = t.IndexOf("fiat !", StringComparison.Ordinal), sanas = ModulosDb.De("fiat").Count, sanasM = ModulosDb.De("mazda").Count, sanasB = ModulosDb.De("mercedes").Count; Que(desde > 0 && sanas > 5, "está la tabla");
                for (int i = desde; i < t.Length; i += 3)
                {
                    File.WriteAllText(Path.Combine(c, "computadoras.tsv"), t.Substring(0, i), Encoding.UTF8); ModulosDb.Cargar(c); if (ModulosDb.De("fiat").Count != sanas || ModulosDb.De("mazda").Count != sanasM || ModulosDb.De("mercedes").Count != sanasB) { Que(false, "cortada en " + i + ": " + t.Substring(t.LastIndexOf('\n', i - 1) + 1, i - t.LastIndexOf('\n', i - 1) - 1)); break; }
                    ModulosDb.De("fiat", "1C4BJWEG0EL123456"); ModulosDb.De("mazda", "JM3KFBDM5N0123456"); ModulosDb.De("mercedes", "WDD1760421J123456");      // que no se caiga
                }
                File.WriteAllText(Path.Combine(c, "mensajes.tsv"), "mazda\t500\t415\t\tabs\tsin lugar\t1\t0\t\t\t0=a;=;b\taviso\tdudoso\t\topendbc\tAbs\nmazda\t500\t415\t\tabs\t3@\t1\t0\t\t\t\taviso\tdudoso\t\topendbc\tAbs\n", Encoding.UTF8); MensajesDb.Cargar(c); Que(MensajesDb.Cantidad == 0, "un mensaje roto no se usa: " + MensajesDb.Cantidad);
                File.WriteAllText(Path.Combine(c, "codigos-psa.tsv"), "frenos\tC1320\nfrenos\tC1320\tTítulo\t\t\nfrenos\tC1321\tOtro\n\t\t\t\t\n", Encoding.UTF8); CodigosPsa.Cargar(Path.Combine(c, "codigos-psa.tsv")); Que(CodigosPsa.Buscar("C1320", "psa/frenos") == null && CodigosPsa.Buscar("C1321", "psa/frenos/ESP81") == null, "un código roto no explica nada");
            }
            finally { ModulosDb.Cargar(buena); MensajesDb.Cargar(buena); CodigosPsa.Cargar(Path.Combine(buena, "codigos-psa.tsv")); try { Directory.Delete(c, true); } catch (IOException) { } }
            Que(ModulosDb.Direcciones >= 320 && MensajesDb.Cantidad >= 115 && CodigosPsa.Cantidad >= 1400, "quedó todo como estaba");
        }

        static string Numero(string tipo, string cual) { return Buscar(tipo, cual, 6); }
        static string NumeroLargo(string tipo, string cual) { return Buscar(tipo, cual, 10); }
        static string Buscar(string tipo, string cual, int cifras)
        {
            foreach (var l in File.ReadAllLines(Path.Combine(Path.GetDirectoryName(Piezas.Carpeta), "psa-piezas.tsv"), Encoding.UTF8)) { var p = l.Split('\t'); if (p.Length > 5 && p[0] == tipo && p[1] == cual) foreach (var n in p[5].Split(' ')) if (n.Length == cifras) return n; } return new string('0', cifras);
        }
    }
}

// MCKAY CARSCAN - Prueba de la 0.39: cómo estaba el motor al enchufarlo, el arranque que se graba solo, y los datos de Ford y Toyota. Sobre todo, lo que puede salir mal.
// Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE). Solo para las pruebas: no va en la app.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;

namespace McKayCarScan
{
    public static class PruebaAlArrancar
    {
        static readonly List<string> mal = new List<string>();
        static void Que(bool si, string que) { if (!si) mal.Add(que); }
        static object Esperar(Tarea t) { for (int i = 0; i < 6000 && !t.Terminada; i++) Thread.Sleep(20); if (t.Error != null && t.Error.Length > 0) mal.Add(t.Error); return t.Resultado; }
        static Hallazgo H(Revision rv, string empieza) { return rv.Hallazgos.Find(delegate(Hallazgo h) { return h.Titulo.StartsWith(empieza, StringComparison.Ordinal); }); }
        static byte[] Rpm(int n) { return new[] { (byte)(n * 4 >> 8), (byte)(n * 4 & 255) }; }
        static AutoVirtual De(Sesion s) { return ((CanalVirtual)((CanalRegistrado)s.Obd.Elm.Canal).Dentro).Auto; }
        static bool Hasta(Func<bool> f, double seg) { for (int i = 0; i < seg * 50; i++) { if (f()) return true; Thread.Sleep(20); } return f(); }

        public static string Todo(string carpeta)
        {
            mal.Clear(); Directory.CreateDirectory(carpeta); donde = Path.Combine(carpeta, "guardadas"); Directory.CreateDirectory(donde); string era = Historial.Carpeta, autos = AutosCopiados.Carpeta, clave = AutosCopiados.ArchivoClave, elegidos = Modelos.ArchivoElegidos; double dura = Obd.SegundosArranque;
            Historial.Carpeta = Path.Combine(carpeta, "historial"); AutosCopiados.Carpeta = Path.Combine(carpeta, "virtuales"); AutosCopiados.ArchivoClave = Path.Combine(carpeta, "clave"); Sesion.CarpetaCopias = Path.Combine(carpeta, "copias"); Modelos.ArchivoElegidos = Path.Combine(carpeta, "autos.tsv"); Sesion.VigilarVirtuales = true; Obd.SegundosArranque = 10;
            try { foreach (var p in new Action<string>[] { Llegada, Marca, Arranca, NoArranca, SeApaga, Interrumpen, SeMueve, SeDesenchufa, LineaVieja, YaAndaba, MismoDia, AlCopiar }) try { var r = System.Diagnostics.Stopwatch.StartNew(); p(carpeta); Tardo.Add(p.Method.Name + " " + r.Elapsed.TotalSeconds.ToString("0", CultureInfo.InvariantCulture)); } catch (Exception ex) { mal.Add(p.Method.Name + ": " + ex.Message + " " + ex.StackTrace); } }
            finally { Historial.Carpeta = era; AutosCopiados.Carpeta = autos; AutosCopiados.ArchivoClave = clave; Sesion.CarpetaCopias = null; Modelos.ArchivoElegidos = elegidos; Sesion.VigilarVirtuales = false; Obd.SegundosArranque = dura; }
            return string.Join("; ", mal.ToArray());
        }
        public static readonly List<string> Tardo = new List<string>();

        // Un auto parado, con la batería en reposo. Lo que diga «pone» va antes de revisarlo
        static Sesion Abrir(string id, Action<AutoVirtual> pone)
        {
            var s = new Sesion { SegundosAlCopiar = 1 }; Esperar(s.Conectar("virtual", id)); var a = De(s); a.DemoraMs = 1; a.Quieto = true; a.Obedece = false; a.Voltaje = "12.4V"; a.VoltReposo = 12.4; var m = a.Ecus[0]; m.Pids[0x0C] = Rpm(0); m.Pids[0x0D] = new byte[] { 0 }; m.Pids[0x03] = new byte[] { 1, 0 }; m.Pids.Remove(0x1F); if (a.Ecus.Count > 1) a.Ecus.RemoveRange(1, a.Ecus.Count - 1); if (pone != null) pone(a);
            Esperar(s.Revisar("", "", "")); return s;
        }
        // Le dan arranque: a los 2,4 segundos gira, y queda en marcha y regulando
        static void Arrancar(AutoVirtual a) { a.EmpezarArranque(); a.Ecus[0].Pids[0x0C] = Rpm(850); a.Ecus[0].Pids[0x03] = new byte[] { 2, 0 }; a.Voltaje = "14.1V"; }
        static string donde = "";
        static string Guardada(Sesion s) { string f = s.GuardarRegistro(donde); s.Desconectar(); return f; }
        static Revision Reabrir(string f) { var v = new Sesion(); Esperar(v.Conectar("registro", f)); return (Revision)Esperar(v.Revisar("", "", "")); }
        static int Notas(Sesion s, string que) { int n = 0, i = 0; string t = s.Registrador.Texto(0); while ((i = t.IndexOf(que, i, StringComparison.Ordinal)) >= 0) { n++; i += que.Length; } return n; }

        static GrupoInforme Grupo(Revision rv, string valor) { foreach (var g in Reporte.Historia(rv)) if (g.Filas.Exists(delegate(Renglon r) { return r.Valor.StartsWith(valor, StringComparison.Ordinal); })) return g; return null; }
        static AlLlegar L(double agua, double aire, double afuera) { return new AlLlegar { Agua = agua, Aire = aire, Afuera = afuera }; }
        static void Llegada(string carpeta)
        {
            double no = double.NaN;
            Que(!L(44, 37, no).NoEstabaFrio && L(72, 25, no).NoEstabaFrio && !L(45, 30, 44).NoEstabaFrio && L(60, 30, 44).NoEstabaFrio && !L(39, 10, no).NoEstabaFrio && L(40, 25, no).NoEstabaFrio && !L(54, 40, no).NoEstabaFrio && !L(80, no, no).NoEstabaFrio && !L(no, 20, 20).NoEstabaFrio, "caliente solo cuando no hay duda");
            var x = new AlLlegar { Agua = 72, Aire = 25, AfueraMal = true }; var y = AlLlegar.De(x.ATexto()); Que(y != null && y.Agua == 72 && y.Aire == 25 && double.IsNaN(y.Afuera) && y.AfueraMal && Math.Abs((y.Hora - x.Hora).TotalSeconds) < 1.1, "la llegada se guarda y se lee igual: " + x.ATexto());
            foreach (var t in new[] { null, "", "cualquier cosa", "2027-01-01 10:00:00;agua=;aire=;afuera=;mal=0", "2027-01-01 10:00:00;agua=7" }) Que(AlLlegar.De(t) == null, "llegada rota: " + t);
            Action<AutoVirtual, int, int, int> t3 = delegate(AutoVirtual a, int agua, int aire, int afuera) { var p = a.Ecus[0].Pids; p[0x05] = new[] { (byte)(agua + 40) }; if (aire == -99) p.Remove(0x0F); else p[0x0F] = new[] { (byte)(aire + 40) }; if (afuera == -99) p.Remove(0x46); else p[0x46] = new[] { (byte)(afuera + 40) }; };
            var s = Abrir("sano", delegate(AutoVirtual a) { t3(a, 72, 24, 21); }); var rv = s.Ultima; var h = H(rv, "El motor no estaba frío al enchufarlo (72 °C)"); string res = rv.Resultado;
            Que(rv.Llegada != null && h != null && h.Nivel == "info" && h.Detalle.Contains("24 °C") && Notas(s, "# LLEGADA: ") == 1, "venía caliente: lo dice, sin alarmar"); string f = Guardada(s); var g = Reabrir(f); Que(g.Llegada != null && g.Llegada.Agua == 72 && H(g, "El motor no estaba frío") != null && g.Resultado == res, "y al reabrirla también");
            Que(Reporte.Motor(rv).Exists(delegate(Renglon r) { return r.Tipo == "llegada" && r.Nota.Contains("No estaba frío") && r.Nivel == "dato"; }), "se ve en el informe");
            s = Abrir("sano", delegate(AutoVirtual a) { t3(a, 23, 22, 21); }); rv = s.Ultima; Que(rv.Llegada != null && !rv.Llegada.NoEstabaFrio && H(rv, "El motor no estaba") == null && rv.Resultado == res, "frío: muestra los números y no opina; el resultado es el mismo"); string todo = ""; foreach (var q in rv.Hallazgos) todo += q.Titulo + q.Detalle; foreach (var q in Reporte.Motor(rv)) todo += q.Nombre + q.Nota; Que(todo.IndexOf("estaba frío", StringComparison.Ordinal) < 0, "nunca dice que estaba frío"); s.Desconectar();
            s = Abrir("sano", delegate(AutoVirtual a) { t3(a, 72, -99, -99); }); Que(s.Ultima.Llegada == null && H(s.Ultima, "El motor no estaba") == null, "sin temperatura del aire no dice nada"); s.Desconectar();
            s = Abrir("sano", delegate(AutoVirtual a) { t3(a, 72, -40, -99); }); Que(s.Ultima.Llegada == null, "aire a -40 no se usa"); s.Desconectar();
            s = Abrir("sano", delegate(AutoVirtual a) { t3(a, 30, 25, -40); }); h = H(s.Ultima, "La temperatura de afuera marca -40"); Que(h != null && h.Nivel == "info" && !s.Ultima.Llegada.NoEstabaFrio && s.Ultima.Resultado == res, "afuera a -40: lo avisa, sin tocar el resultado"); s.Desconectar();
            s = Abrir("sano", delegate(AutoVirtual a) { t3(a, 90, 25, 20); a.Ecus[0].Pids[0x0C] = Rpm(850); }); Que(s.Ultima.EnMarcha && s.Ultima.Llegada == null, "en marcha no se compara"); s.Vigilar(); Que(Hasta(delegate { return s.VigiaEstado == ""; }, 3) && !s.Vigilar(), "y no hay nada que esperar"); s.Desconectar();
        }

        static AutoReconocido A(string marca, string modelo, string anio) { return new AutoReconocido { Marca = marca, Modelo = modelo, Anio = anio }; }
        static void Marca(string carpeta)
        {
            Que(DeMarca.Todos.Count == 20, "modelos con dato propio: " + DeMarca.Todos.Count); foreach (var q in DeMarca.Todos) Que(LectorModulos.SoloLee(q.Pedido) && (q.Que == "aceite" && q.Marca == "Ford" && q.Pide == "7E0" && q.Pedido == "22054B" && q.Largo == 1 && q.Lleno == 0 || q.Que == "aceite" && q.Marca == "Chevrolet" && q.Modelo == "*" && q.Desde == 2020 && q.Pide == "18DA11F1" && q.Contesta == "18DAF111" && q.Pedido == "224DC0" && q.Largo == 1 && q.Lleno == 255 || q.Que == "corte" && q.Marca == "Toyota" && q.Pide == "700" && q.Pedido == "22106C" && q.Largo == 2), "renglón raro: " + q.Marca + " " + q.Modelo);
            Que(DeMarca.Para(A("Ford", "Focus", "2016"), "", false) != null && DeMarca.Para(A("Ford", "Focus", "2012"), "", false) == null && DeMarca.Para(A("Ford", "Focus", ""), "2016", false) != null && DeMarca.Para(A("Ford", "Focus", ""), "", false) == null && DeMarca.Para(A("Ford", "", "2016"), "", false) == null && DeMarca.Para(null, "2016", false) == null && DeMarca.Para(A("Ford", "Ka", "2018"), "", false) == null && DeMarca.Para(A("Ford", "Fiesta", "2015"), "", false) == null, "Ford: solo los modelos y años vistos");
            Que(DeMarca.Para(A("Toyota", "Corolla", "2020"), "", false) != null && DeMarca.Para(A("Toyota", "Corolla", "2019"), "", false) == null && DeMarca.Para(A("Toyota", "Yaris", "2022"), "", false) == null && DeMarca.Para(A("Toyota", "Yaris Cross", "2025"), "", false) == null && DeMarca.Para(A("Volkswagen", "Corolla", "2022"), "", false) == null, "Toyota: el Yaris no");
            var ac = DeMarca.Para(A("Ford", "Focus", "2016"), "", false); var co = DeMarca.Para(A("Toyota", "Corolla", "2020"), "", false);
            Que(DeMarca.Valor(ac, new byte[] { 62 }) == 62 && double.IsNaN(DeMarca.Valor(ac, new byte[] { 101 })) && double.IsNaN(DeMarca.Valor(ac, new byte[] { 0, 62 })) && double.IsNaN(DeMarca.Valor(ac, null)) && DeMarca.Valor(co, new byte[] { 0xC3, 0x50 }) == 50000 && double.IsNaN(DeMarca.Valor(co, new byte[] { 5 })), "los números");
            Que(DeMarca.MasQueElTablero(50000, 40000) && !DeMarca.MasQueElTablero(41000, 40000) && !DeMarca.MasQueElTablero(65535, 40000) && !DeMarca.MasQueElTablero(65535, 200000) && !DeMarca.MasQueElTablero(50000, double.NaN) && !DeMarca.MasQueElTablero(double.NaN, 40000) && !DeMarca.MasQueElTablero(600, 300), "Toyota contra el tablero");

            Action<AutoVirtual, string, int> chasis = delegate(AutoVirtual a, string vin, int n) { a.Ecus[0].Vin = vin; foreach (var m in a.Modulos) if (m.Vin.Length > 0) m.Vin = vin; };
            // El Focus de 2012 no está en la lista; el mismo, de 2016, sí
            var s = Abrir("focus", null); string vinF = s.Ultima.Vin; Que(double.IsNaN(s.Ultima.AceiteQueda) && Notas(s, "22054B") == 0, "Focus 2012: ni se pregunta"); s.Desconectar();
            Func<AutoVirtual, ModuloVirtual> motor = delegate(AutoVirtual a) { var m = a.Modulos.Find(delegate(ModuloVirtual z) { return z.Pide == "7E0"; }); return m ?? a.Modulo("7E0", "7E8", ""); };
            string v16 = vinF.Length == 17 ? vinF.Substring(0, 9) + "G" + vinF.Substring(10) : "";
            s = Abrir("focus", delegate(AutoVirtual a) { chasis(a, v16, 0); motor(a).Datos["22054B"] = new byte[] { 62 }; }); var rv = s.Ultima; Que(rv.AceiteQueda == 62, "Focus 2016 (" + rv.Auto.Titulo + " " + rv.Vin + "): " + rv.AceiteQueda);
            var g = Grupo(rv, "62 %"); Que(g != null && g.Filas[0].Valor == "62 %" && g.Filas[0].Nivel == "dato" && g.Filas[0].Nota.Contains("no prueba"), "se ve en Service"); string f = Guardada(s); var r = Reabrir(f); Que(r.AceiteQueda == 62, "y al reabrirla");
            s = Abrir("focus", delegate(AutoVirtual a) { chasis(a, v16, 0); }); Que(double.IsNaN(s.Ultima.AceiteQueda) && s.Ultima.Resultado.Length > 0, "si no lo da, no aparece"); s.Desconectar();
            s = Abrir("fallas", null); string vinC = s.Ultima.Vin; Que(double.IsNaN(s.Ultima.KmSinCorte) && Notas(s, "22106C") == 0, "Corolla 2012: ni se pregunta"); s.Desconectar(); string v20 = vinC.Length == 17 ? vinC.Substring(0, 9) + "L" + vinC.Substring(10) : "";
            foreach (int km in new[] { 300, 30000, 65000, 65535 })
            {
                s = new Sesion(); Esperar(s.Conectar("virtual", "fallas")); var a = De(s); a.DemoraMs = 1; a.Quieto = true; a.Ecus[0].Pids[0x0C] = Rpm(0); a.Ecus[0].Pids[0x0D] = new byte[] { 0 }; chasis(a, v20, 0); var m = a.Modulos.Find(delegate(ModuloVirtual z) { return z.Pide == "700"; }) ?? a.Modulo("700", "708", ""); m.Datos["22106C"] = new[] { (byte)(km >> 8), (byte)km }; Esperar(s.Revisar("", "40.000", "")); rv = s.Ultima; var h = H(rv, "El motor cuenta más km");
                Que(rv.KmSinCorte == km, "Corolla 2020 (" + rv.Auto.Titulo + "): " + rv.KmSinCorte); Que((h != null) == (km == 65000) && (h == null || h.Nivel == "info"), "aviso solo si marca de más: " + km + " " + (h != null)); var gu = Grupo(rv, km.ToString("N0", new CultureInfo("es-AR"))) ?? new GrupoInforme(); var u = gu.Filas.Find(delegate(Renglon z) { return z.Nombre.Contains("desconectaron la batería"); }); Que((u != null) == (km != 65535) && (u == null || (km == 300) == u.Nota.Contains("hace poco")), "en Uso del motor: " + km); s.Desconectar();
            }
        }

        static void Arranca(string carpeta)
        {
            var s = Abrir("versa", delegate(AutoVirtual z) { z.Ecus[0].Pids[0x05] = new byte[] { 63 }; z.Ecus[0].Pids[0x0F] = new byte[] { 61 }; }); var a = De(s); var rv = s.Ultima; Que(!rv.EnMarcha && rv.Arrancada == null && rv.Bateria == null, "parado");
            Que(s.Vigilar() && !s.Vigilar() && s.VigiaEstado == "mira", "se pone a mirar, una vez"); Thread.Sleep(2200); Que(s.VigiaEstado == "mira" && Notas(s, "> ATRV") + Notas(s, ">ATRV") < 4 && rv.Arrancada == null, "si no lo arrancan no hace nada ni llena la lectura: " + Notas(s, "ATRV"));
            Arrancar(a); Que(Hasta(delegate { return s.VigiaEstado == "graba"; }, 12), "se da cuenta sola: " + s.VigiaEstado); Que(s.VigiaQuedan > 0 && s.VigiaQuedan <= 10, "cuánto falta: " + s.VigiaQuedan); Que(Hasta(delegate { return s.VigiaLista; }, 20), "termina: " + s.VigiaEstado); Que(rv.Arrancada == null, "el informe no cambia hasta que la ventana lo pida");
            Esperar(s.CerrarArrancada()); var x = rv.Arrancada; Que(ReferenceEquals(rv, s.Ultima) && x != null && x.Fin == "" && x.Motor.Dura > 8 && x.Motor.Dura < 12 && x.Motor.Series.Exists(delegate(SerieMinuto q) { return q.Id == "rpm" && q.Puntos.Count > 12 && q.Max == 850; }), "grabó: " + (x == null ? "nada" : x.ATexto())); if (x == null) return; Que(x.Motor.Series[0].Puntos[0].Key < 1, "desde el primer segundo: " + x.Motor.Series[0].Puntos[0].Key); Que(x.ATexto().Length < 3500, "sin llenar el archivo: " + x.ATexto().Length);
            Que(!double.IsNaN(x.Regula) && x.Regula < 5 && x.Motor.Series.Exists(delegate(SerieMinuto q) { return q.Id == "mezcla"; }), "cuándo empezó a regular: " + x.Regula);
            Que(rv.Bateria != null && rv.Bateria.LecturasAbajo >= 3 && Math.Abs(rv.Bateria.Sostenida - 10.7) < 0.3 && rv.Bateria.EnMarcha && H(rv, "Al arrancar, la batería bajó") != null, "de paso midió la batería: " + (rv.Bateria == null ? "no" : rv.Bateria.Titulo + " " + rv.Bateria.LecturasAbajo));
            Que(rv.EnMarcha && rv.SumoMotor != DateTime.MinValue && !rv.FaltaApagado, "y sumó lo del motor prendido, sin tocar nada"); Que(!s.Vigilar() && s.VigiaEstado == "", "ya está: no mira más");
            string uno = x.ATexto(), res = rv.Resultado; var dos = Arrancada.De(uno); Que(dos != null && dos.ATexto() == uno && dos.Bateria != null && dos.Bateria.Titulo == rv.Bateria.Titulo, "se guarda y se lee igual: " + uno + " / " + (dos == null ? "" : dos.ATexto()));
            string f = Guardada(s); var r = Reabrir(f); Que(r.Arrancada != null && r.Arrancada.ATexto() == uno && r.Bateria != null && r.Bateria.Titulo == rv.Bateria.Titulo && r.EnMarcha && r.Resultado == res, "al reabrirla quedó igual: " + r.EnMarcha + " " + r.Resultado + " " + res + " " + (r.Arrancada == null ? "sin arranque" : r.Arrancada.ATexto()));
            Que(r.Hallazgos.Count == rv.Hallazgos.Count, "los mismos avisos: " + r.Hallazgos.Count + " " + rv.Hallazgos.Count); foreach (var t in new[] { null, "", "x|y", "a|b|c|d|e", uno.Substring(0, uno.Length / 3) }) { var q = Arrancada.De(t); Que(q == null || q.Sirve || q.Bateria != null, "arranque roto: " + t); }
        }

        // La tensión se mueve por otra cosa, o giran la llave y no arranca
        static void NoArranca(string carpeta)
        {
            var s = Abrir("sano", null); var a = De(s); s.Vigilar(); Thread.Sleep(1500); a.Voltaje = "11.5V"; Que(Hasta(delegate { return s.VigiaEstado == "arranca"; }, 3), "ve que bajó"); Thread.Sleep(900); a.Voltaje = "12.4V"; Que(Hasta(delegate { return s.VigiaEstado == "mira"; }, 25) && s.Ultima.Arrancada == null && !s.VigiaLista, "no arrancó: sigue mirando y no dice nada: " + s.VigiaEstado);
            Thread.Sleep(1500); Arrancar(a); Que(Hasta(delegate { return s.VigiaEstado == "graba"; }, 14), "y si después arranca, lo graba: " + s.VigiaEstado); Hasta(delegate { return s.VigiaLista; }, 20); Esperar(s.CerrarArrancada()); Que(s.Ultima.Arrancada != null, "quedó"); s.Desconectar();
            // Nadie lo arranca: se desconecta y no quedó nada
            s = Abrir("sano", null); s.Vigilar(); Thread.Sleep(1200); var r = System.Diagnostics.Stopwatch.StartNew(); s.Desconectar(); Que(r.Elapsed.TotalSeconds < 2 && s.VigiaEstado == "" && s.Ultima.Arrancada == null && Notas(s, "ARRANQUE") == 0, "desconectar mientras mira: " + r.Elapsed.TotalSeconds);
            // Sin la tensión del adaptador no hay forma de darse cuenta
            s = Abrir("sano", null); De(s).Voltaje = "0.0V"; De(s).Fijas["ATRV"] = "?\r\r>"; s.Vigilar(); Que(Hasta(delegate { return s.VigiaEstado == ""; }, 8) && !s.Vigilar(), "si el adaptador no da la tensión, no insiste"); s.Desconectar();
        }

        static void SeApaga(string carpeta)
        {
            var s = Abrir("sano", null); var a = De(s); var rv = s.Ultima; s.Vigilar(); Thread.Sleep(1200); double era = Obd.SegundosArranque; Obd.SegundosArranque = 40;
            try
            {
                Arrancar(a); Hasta(delegate { return s.VigiaEstado == "graba"; }, 14); a.Ecus[0].Pids[0x0C] = Rpm(0); a.Voltaje = "12.4V"; Que(Hasta(delegate { return s.VigiaLista; }, 20), "se apagó: termina"); Esperar(s.CerrarArrancada());
                var x = rv.Arrancada; Que(x != null && x.Fin == "apago" && x.Corta && x.Resumen.Contains("se apagó a los") && !rv.EnMarcha, "dice que se apagó, y no lo da por medido en marcha: " + (x == null ? "" : x.Fin + " " + x.Motor.Dura) + " " + rv.EnMarcha); if (x == null) return;
                Que(s.Vigilar(), "sigue mirando"); Thread.Sleep(1500); Arrancar(a); Hasta(delegate { return s.VigiaEstado == "graba"; }, 14); Obd.SegundosArranque = 10; Hasta(delegate { return s.VigiaLista; }, 20); Esperar(s.CerrarArrancada()); Que(rv.Arrancada != null && !ReferenceEquals(rv.Arrancada, x) && rv.Arrancada.SeApagoAntes == x.Motor.Dura && rv.Arrancada.Explica.Contains("Antes había arrancado") && rv.EnMarcha, "la segunda vez cuenta la primera: " + (rv.Arrancada == null ? "" : rv.Arrancada.Explica));
                string uno = rv.Arrancada.ATexto(); var r = Reabrir(Guardada(s)); Que(r.Arrancada != null && r.Arrancada.ATexto() == uno && r.EnMarcha, "y guardada vale la última");
            }
            finally { Obd.SegundosArranque = era; }
        }

        // Mientras graba, la persona pide otra cosa: va primero, y lo grabado queda
        static void Interrumpen(string carpeta)
        {
            var s = Abrir("sano", null); var a = De(s); var rv = s.Ultima; s.Vigilar(); Thread.Sleep(1200); Arrancar(a); Hasta(delegate { return s.VigiaEstado == "graba"; }, 14); Thread.Sleep(5200); var t = System.Diagnostics.Stopwatch.StartNew(); Esperar(s.SumarMotor()); Que(rv.Arrancada != null && rv.Arrancada.Fin == "otra" && rv.EnMarcha && s.VigiaEstado == "", "«Medir ya»: " + (rv.Arrancada == null ? "perdió lo grabado" : rv.Arrancada.Fin) + " " + rv.EnMarcha + " " + s.VigiaEstado);
            string uno = rv.Arrancada == null ? "" : rv.Arrancada.ATexto(); var r = Reabrir(Guardada(s)); Que(r.EnMarcha && r.Arrancada != null && r.Arrancada.ATexto() == uno, "guardado igual");
            // Una tarea pide el adaptador mientras solo mira
            s = Abrir("sano", null); s.Vigilar(); Thread.Sleep(900); Esperar(s.LeerCodigos()); Que(s.VigiaEstado == "" && s.Ultima.Arrancada == null && s.Vigilar(), "deja pasar y después vuelve a mirar"); Esperar(s.Revisar("", "", "")); Que(s.VigiaEstado == "" && s.Ultima != null, "revisar de nuevo mientras mira"); s.Desconectar();
            // Dura muy poco: no queda un arranque a medias
            s = Abrir("sano", null); a = De(s); s.Vigilar(); Thread.Sleep(1200); Arrancar(a); Hasta(delegate { return s.VigiaEstado == "graba"; }, 14); s.Desconectar(); Que(s.Ultima.Arrancada == null || s.Ultima.Arrancada.Motor.Dura >= Arrancada.Poco, "desconectar apenas arranca");
        }

        static void SeMueve(string carpeta)
        {
            var s = Abrir("sano", null); var a = De(s); var rv = s.Ultima; s.Vigilar(); Thread.Sleep(1200); Arrancar(a); Hasta(delegate { return s.VigiaEstado == "graba"; }, 14); Thread.Sleep(3200); a.Ecus[0].Pids[0x0D] = new byte[] { 20 }; Que(Hasta(delegate { return s.VigiaLista; }, 12), "se mueve: corta"); Esperar(s.CerrarArrancada());
            Que(rv.Arrancada != null && rv.Arrancada.Fin == "movio" && !rv.EnMarcha, "se movió: " + (rv.Arrancada == null ? "nada" : rv.Arrancada.Fin) + " " + rv.EnMarcha); string res = rv.Resultado; var r = Reabrir(Guardada(s)); Que(!r.EnMarcha && r.Resultado == res && r.Arrancada != null && r.Arrancada.Fin == "movio", "al reabrirla no da por medido lo que no se midió: " + r.EnMarcha);
        }

        static void SeDesenchufa(string carpeta)
        {
            var s = Abrir("sano", null); var a = De(s); var rv = s.Ultima; s.Vigilar(); Thread.Sleep(1200); a.Desenchufado = true; Que(Hasta(delegate { return s.VigiaEstado == ""; }, 5) && rv.Arrancada == null, "se desenchufa mientras mira: " + s.VigiaEstado); s.Desconectar();
            s = Abrir("sano", null); a = De(s); rv = s.Ultima; s.Vigilar(); Thread.Sleep(1200); Arrancar(a); Hasta(delegate { return s.VigiaEstado == "graba"; }, 14); Thread.Sleep(5500); a.Desenchufado = true; Que(Hasta(delegate { return s.VigiaLista; }, 8), "se desenchufa mientras graba: " + s.VigiaEstado); Esperar(s.CerrarArrancada()); Que(rv.Arrancada != null && rv.Arrancada.Fin == "corto" && rv.Arrancada.Motor.Dura >= 5 && !rv.EnMarcha, "queda lo que había: " + (rv.Arrancada == null ? "nada" : rv.Arrancada.ATexto())); s.Desconectar();
        }

        // El Palio viejo: la tensión cae tanto que el adaptador se reinicia, y la charla se corta
        static void LineaVieja(string carpeta)
        {
            var s = Abrir("viejo", null); var a = De(s); var rv = s.Ultima; Que(s.Vigilar(), "línea vieja: mira"); Thread.Sleep(1200); Arrancar(a); Que(Hasta(delegate { return s.VigiaEstado == "graba"; }, 25), "línea vieja: se da cuenta: " + s.VigiaEstado); Hasta(delegate { return s.VigiaLista; }, 25); Esperar(s.CerrarArrancada());
            Que(rv.Arrancada != null && rv.Bateria == null && rv.EnMarcha, "se reinició el adaptador: graba el motor, y de la batería no dice nada: " + (rv.Arrancada == null ? "no grabó" : "") + " " + (rv.Bateria == null ? "" : rv.Bateria.Titulo) + " " + rv.EnMarcha); string uno = rv.Arrancada == null ? "" : rv.Arrancada.ATexto(); var r = Reabrir(Guardada(s)); Que(r.EnMarcha && r.Arrancada != null && r.Arrancada.ATexto() == uno, "y guardada igual: " + r.EnMarcha);
            s = Abrir("viejo", delegate(AutoVirtual z) { z.SeApagaAlArrancar = false; z.VoltArranque = 9.2; }); a = De(s); rv = s.Ultima; s.Vigilar(); Thread.Sleep(1200); Arrancar(a); Hasta(delegate { return s.VigiaLista; }, 40); Esperar(s.CerrarArrancada()); Que(rv.Bateria != null && rv.Bateria.Nivel == "atencion", "batería que cae mucho: " + (rv.Bateria == null ? "no midió" : rv.Bateria.Titulo)); s.Desconectar();
        }

        // Lo arrancaron sin que la app lo viera, y el alternador de los autos nuevos carga de a ratos: eso no es un arranque
        static void YaAndaba(string carpeta)
        {
            var s = Abrir("sano", null); var a = De(s); a.Ecus[0].Pids[0x0C] = Rpm(850); a.Voltaje = "12.6V"; s.Vigilar(); Que(Hasta(delegate { return s.VigiaEstado == ""; }, 4) && !s.Vigilar(), "ya andaba: no mira"); s.Desconectar();
            s = Abrir("sano", null); a = De(s); s.Vigilar(); Thread.Sleep(1500); a.Ecus[0].Pids[0x0C] = Rpm(850); a.Ecus[0].Pids[0x1F] = new byte[] { 1, 144 }; a.Voltaje = "14.2V"; Que(Hasta(delegate { return s.VigiaEstado == ""; }, 20) && s.Ultima.Arrancada == null && !s.VigiaLista, "el auto dice que hace rato que anda: no se inventa un arranque: " + s.VigiaEstado); s.Desconectar();
        }

        static void MismoDia(string carpeta)
        {
            var hoy = DateTime.Today.AddHours(10); Func<int, AlLlegar, Revision> r = delegate(int min, AlLlegar l) { var x = new Revision { Monitores = EstadoMonitores.Desde(new byte[] { 0, 7, 0x61, 0 }), Fecha = hoy.AddMinutes(min), Llegada = l }; if (l != null) l.Hora = x.Fecha; return x; };
            double no = double.NaN; var a = r(0, L(24, 22, no)); var b = r(40, L(80, 30, no)); Juntar.Conservar(b, a); Que(ReferenceEquals(b.Llegada, a.Llegada), "vale la primera del día");
            a = r(0, null); a.SumoMotor = a.Fecha; b = r(40, L(80, 30, no)); Juntar.Conservar(b, a); Que(b.Llegada == null, "antes ya lo habían arrancado: que esté caliente no dice nada");
            a = r(0, null); b = r(40, L(80, 30, no)); Juntar.Conservar(b, a); Que(b.Llegada != null, "antes no se pudo medir: vale la de ahora");
            a = r(-60 * 24, L(80, 22, no)); b = r(0, L(24, 22, no)); Juntar.Conservar(b, a); Que(b.Llegada.Agua == 24, "la de ayer no cuenta");
        }

        // Copiar un auto no pide nada nuevo: lo del arranque sale de lo que ya contestó
        static void AlCopiar(string carpeta)
        {
            var s = Abrir("c3", delegate(AutoVirtual z) { z.Obedece = true; }); Que(s.Vigilar(), "mira"); Esperar(s.CopiarAuto("", "", "")); var rv = s.Ultima; Que(s.Copiando.Termino && rv.EnMarcha && s.VigiaEstado == "", "copió: " + s.Copiando.Corte); Que(rv.Arrancada != null && rv.Arrancada.Sirve && double.IsNaN(rv.Arrancada.Regula), "con el arranque: " + (rv.Arrancada == null ? "no" : rv.Arrancada.ATexto())); s.Desconectar();
        }
    }
}

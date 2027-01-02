// MCKAY CARSCAN - Lo que se sabe de un auto puede venir de más de una lectura: lo que se midió charlando con Claude, o lo que se leyó un rato antes, en otra conexión.
// Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE).
// Cada auto se lee una sola vez, y en esa visita no se puede perder nada. En un C3 los frenos y la dirección contestaron con el motor apagado, y nueve minutos después,
// con el motor en marcha, el informe nuevo decía que no.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace McKayCarScan
{
    public static class Juntar
    {
        static readonly CultureInfo Es = new CultureInfo("es-AR");

        // ¿Son el mismo auto? Por el chasis o, si falta en alguna, por el programa del motor y el mismo día. Con la duda, no
        public static bool ElMismo(Revision a, Revision b)
        {
            if (a == null || b == null || a.EsVirtual != b.EsVirtual) return false;
            if (a.Patente.Length > 0 && b.Patente.Length > 0 && !string.Equals(a.Patente, b.Patente, StringComparison.OrdinalIgnoreCase)) return false;
            if (a.Vin.Length == 17 && b.Vin.Length == 17) return a.Vin == b.Vin && !a.VinDudoso && !b.VinDudoso;
            return a.Calibraciones.Count > 0 && b.Calibraciones.Count > 0 && a.Calibraciones[0].Trim().Length > 0 && a.Calibraciones[0] == b.Calibraciones[0] && a.Fecha.Date == b.Fecha.Date;
        }
        static string Cuando(Revision rv, DateTime f) { return f.Date == rv.Fecha.Date ? "leído a las " + f.ToString("HH:mm", Es) : "leído el " + f.ToString("dd/MM/yyyy", Es); }

        // Lo que esta lectura no pudo leer y la otra sí. No cambia nada de lo que esta leyó. Verdadero: se sumó algo
        public static bool Conservar(Revision rv, Revision antes)
        {
            if (rv == null || antes == null || ReferenceEquals(rv, antes)) return false; bool algo = false;
            foreach (var m in antes.Modulos)
            {
                if (m.Estado != "ok") continue; var hoy = rv.Modulos.Find(delegate(ModuloLeido x) { return x.Tipo == m.Tipo && x.Estado == "ok"; }); if (hoy != null) continue;
                rv.Modulos.RemoveAll(delegate(ModuloLeido x) { return x.Tipo == m.Tipo; }); rv.Modulos.Add(De(rv, antes, m)); algo = true;
            }
            if (antes.Airbag != null && antes.Airbag.Estado == "ok" && (rv.Airbag == null || rv.Airbag.Estado != "ok")) { rv.Airbag = De(rv, antes, antes.Airbag); algo = true; }
            if (antes.MotorPropio != null && antes.MotorPropio.Estado == "ok" && (rv.MotorPropio == null || rv.MotorPropio.Estado != "ok"))
            {
                rv.MotorPropio = De(rv, antes, antes.MotorPropio); rv.FaltaMotorPropio = false; algo = true; if (antes.CajaManual) rv.CajaManual = true;
                foreach (var c in antes.Codigos) if (c.Tipo == CodigoLeido.DeLaMarca && !rv.Codigos.Exists(delegate(CodigoLeido x) { return x.Codigo == c.Codigo; })) rv.Codigos.Add(c);
            }
            if (rv.MotorProgramado == DateTime.MinValue && antes.MotorProgramado != DateTime.MinValue) { rv.MotorProgramado = antes.MotorProgramado; algo = true; }
            if (rv.ArranquesComo != "leido" && antes.ArranquesComo == "leido") { rv.Arranques = antes.Arranques; rv.ArranquesComo = "leido"; rv.ArranquesDe = antes.ArranquesDe; algo = true; }
            if (rv.Vin.Length != 17 && antes.Vin.Length == 17 && !antes.VinDudoso) { rv.Vin = antes.Vin; rv.VinEscrito = antes.VinEscrito; rv.VinDe = antes.VinDe; rv.Marca = Vin.Fabricante(rv.Vin); rv.AnioModelo = Vin.Anio(rv.Vin); algo = true; }
            // Los km de otro día son otros: solo los del mismo
            if (rv.Fecha.Date == antes.Fecha.Date) foreach (var k in antes.Kms) if (!k.Descartado && !k.Dudoso && !rv.Kms.Exists(delegate(KmLeido x) { return x.Lugar == k.Lugar && x.De == k.De && !x.Descartado; })) { rv.Kms.Add(k); rv.KmSinLeer.Remove(k.Lugar); algo = true; }
            if (rv.CambiosKm == null && antes.CambiosKm != null) { rv.CambiosKm = antes.CambiosKm; algo = true; }
            if (rv.Red == null && antes.Red != null) { rv.Red = antes.Red; if (rv.Fecha.Date != antes.Fecha.Date && rv.Red.De == DateTime.MinValue) rv.Red.De = antes.Fecha; rv.CorrienteSeg = antes.CorrienteSeg; rv.CorrienteEn = antes.CorrienteEn == DateTime.MinValue ? antes.Fecha : antes.CorrienteEn; algo = true; }
            if (double.IsNaN(rv.HorasMotor) && !double.IsNaN(antes.HorasMotor)) { rv.HorasMotor = antes.HorasMotor; rv.HorasRegulando = antes.HorasRegulando; algo = true; }
            if (rv.Filtro == null && antes.Filtro != null) { rv.Filtro = new FiltroParticulas { Km = antes.Filtro.Km, Minutos = antes.Filtro.Minutos }; algo = true; }      // que se estuviera limpiando era de ese momento
            if (rv.Foto == null && antes.Foto != null && rv.Codigos.Exists(delegate(CodigoLeido c) { return c.Codigo == antes.Foto.CodigoQueLaProvoco; })) { rv.Foto = antes.Foto; algo = true; }
            // Lo del motor prendido: si esta es en contacto y la otra lo midió, vale lo que midió la otra
            if (!rv.EnMarcha && antes.EnMarcha && rv.Fecha.Date == antes.Fecha.Date) { rv.TensionApagado = rv.TensionBateria; rv.VolverA(antes); rv.SumoMotor = antes.SumoMotor == DateTime.MinValue ? antes.Fecha : antes.SumoMotor; algo = true; }
            else if (rv.EnMarcha && !antes.EnMarcha && double.IsNaN(rv.TensionApagado) && rv.Fecha.Date == antes.Fecha.Date) rv.TensionApagado = antes.TensionBateria;
            algo |= DeLaLlegada(rv, antes); if (double.IsNaN(rv.AceiteQueda) && !double.IsNaN(antes.AceiteQueda) && rv.Fecha.Date == antes.Fecha.Date) { rv.AceiteQueda = antes.AceiteQueda; algo = true; } if (double.IsNaN(rv.KmSinCorte) && !double.IsNaN(antes.KmSinCorte) && rv.Fecha.Date == antes.Fecha.Date) { rv.KmSinCorte = antes.KmSinCorte; algo = true; }
            if (rv.ModulosPorque == Obd.ApagarloParaLeer && rv.Modulos.Exists(delegate(ModuloLeido m) { return m.De != DateTime.MinValue; })) rv.ModulosPorque = "";
            return algo;
        }
        // Cómo estaba al llegar lo dice la primera lectura del día. Si en una de antes ya anduvo, que ahora esté caliente no dice nada del que lo vende
        static bool DeLaLlegada(Revision rv, Revision antes)
        {
            if (rv.Fecha.Date != antes.Fecha.Date) return false; bool algo = false; if (rv.Arrancada == null && antes.Arrancada != null) { rv.Arrancada = antes.Arrancada; algo = true; }
            if (ReferenceEquals(rv.Llegada, antes.Llegada)) return algo; if (antes.Llegada != null && (rv.Llegada == null || antes.Llegada.Hora < rv.Llegada.Hora)) { rv.Llegada = antes.Llegada; return true; }
            if (rv.Llegada != null && antes.Llegada == null && antes.Fecha < rv.Llegada.Hora && (antes.EnMarcha || antes.SumoMotor != DateTime.MinValue || antes.Arrancada != null)) { rv.Llegada = null; return true; } return algo;
        }
        static ModuloLeido De(Revision rv, Revision antes, ModuloLeido m)
        {
            var c = m.Clon(); if (c.De == DateTime.MinValue && antes.Fecha != rv.Fecha) c.De = antes.Fecha; if (antes.Fecha == rv.Fecha) return c; string q = Cuando(rv, c.De); c.Nota = c.Nota.Length == 0 ? q : c.Nota.IndexOf("leído ", StringComparison.Ordinal) >= 0 ? c.Nota : c.Nota + ", " + q; return c;
        }

        // Lo que se midió en la charla con Claude con el motor en marcha entra en el resultado. En un 208 dio +21 % de mezcla durante 16 minutos, y el informe decía que no había problemas.
        // Las mismas reglas que al revisar: motor a 70 °C o más, regulando, y varias medidas. Verdadero: cambió algo
        public static bool DeLaCharla(Revision rv, Cinta g, DateTime desde)
        {
            if (rv == null || g == null) return false; string ecu = ""; var ult = new Dictionary<int, ValorPid>(); var cuando = new Dictionary<int, DateTime>();
            var b1 = new List<double>(); var b2 = new List<double>(); bool sirve = false; DateTime fin = DateTime.MinValue;
            foreach (var x in g.Todo)
            {
                if (x.Hora < desde || !x.EnMarcha || x.Caso != Caso.Contesto || x.Danada || x.Pide.Length > 0 || x.Pedido.Length != 4 || !x.Pedido.StartsWith("01", StringComparison.Ordinal)) continue;
                int pid = Convert.ToInt32(x.Pedido.Substring(2), 16); if (pid == 0x03) { var d = x.Dato; sirve = d.Length > 0 && (d[0] == 2 || d[0] == 16); continue; }
                if (pid == 0x0C) ecu = x.Contesta; else if (ecu.Length > 0 && x.Contesta != ecu) continue;
                var v = Pids.Decodificar(pid, x.Dato, x.Contesta); if (v == null || Pids.Imposible(pid, v.Valor)) continue; ult[pid] = v; cuando[pid] = x.Hora; fin = x.Hora;
                if (pid != 0x06 && pid != 0x08) continue;
                // La corta va y viene: se suma con la última larga, y solo si estaba caliente y regulando en ese momento
                ValorPid larga, temp, rpm; if (!ult.TryGetValue(pid + 1, out larga) || (x.Hora - cuando[pid + 1]).TotalSeconds > 60 || !ult.TryGetValue(0x05, out temp) || temp.Valor < 70 || (x.Hora - cuando[0x05]).TotalSeconds > 180 || !ult.TryGetValue(0x0C, out rpm) || rpm.Valor < 300 || !sirve) continue;
                (pid == 0x06 ? b1 : b2).Add(v.Valor + larga.Valor);
            }
            if (ult.Count == 0 || !ult.ContainsKey(0x0C)) return false; bool algo = false;
            if (!rv.EnMarcha)
            {
                var l = new List<ValorPid>(ult.Values); foreach (var v in rv.Instantaneos) if (!ult.ContainsKey(v.Pid)) l.Add(v); rv.TensionApagado = rv.TensionBateria; rv.Instantaneos = l; rv.MezclaPorque = "En la charla no se midió con el motor caliente"; algo = true;
                double max = double.NaN; foreach (double x in g.CargasDesde(desde)) { rv.MedidasCarga++; max = double.IsNaN(max) ? x : Math.Max(max, x); }
                if (double.IsNaN(max) && ult.ContainsKey(0x42)) { max = ult[0x42].Valor; rv.MedidasCarga = 1; }
                rv.TensionBateria = max;
            }
            if (rv.Combustible != "Diésel" && b1.Count >= 5) { rv.MezclaB1 = Promedio(b1); rv.MedidasMezcla = b1.Count; rv.MezclaPorque = ""; rv.MezclaFria = double.NaN; algo = true; if (b2.Count >= 5) rv.MezclaB2 = Promedio(b2); }
            if (algo) rv.SumoMotor = fin;
            return algo;
        }
        // Lo que contestaron las computadoras mientras se copiaba o se charlaba con Claude, y la revisión no tenía: el airbag, una que no se había leído, los km que guarda otra y con cuántos apareció cada falla.
        // No cambia nada de lo que la revisión leyó. Verdadero: se sumó algo
        public static bool DeLasPreguntas(Revision rv, Cinta g, DateTime desde)
        {
            if (rv == null || g == null || rv.Familia.Length == 0 || rv.Familia == "psa") return false; bool algo = false; var l = g.Todo.FindAll(delegate(Intercambio x) { return x.Hora >= desde && x.Caso == Caso.Contesto && !x.Danada && !x.Tapado && x.Pide.Length > 0; }); if (l.Count == 0) return false;
            foreach (var d in ModulosDb.De(rv.Familia, rv.VinDudoso ? "" : rv.Vin))
            {
                bool bolsa = d.Tipo == "airbag"; if (d.Tipo == "motor" || d.Idioma.Length > 0 || (bolsa ? rv.Airbag != null && rv.Airbag.Estado == "ok" : rv.Modulos.Exists(delegate(ModuloLeido m) { return (m.Tipo == d.Tipo || m.Ecu == d.Contesta) && m.Estado == "ok"; }))) continue;
                var x = l.FindLast(delegate(Intercambio y) { return y.Contesta == d.Contesta && (y.Pedido == "1902FF" || y.Pedido == "19020D"); }); var e = x == null ? null : LectorModulos.DeLaLista(x.Datos); if (e == null) continue;
                var n = new ModuloLeido { Tipo = d.Tipo, Ecu = d.Contesta, Certeza = d.Certeza, Ficha = d.Id, Estado = "ok", Errores = e, Detalle = e.Count == 0 ? "Sin fallas" : e.Count == 1 ? "1 falla" : e.Count + " fallas" }; foreach (var q in e) q.Info = CodigosDb.Buscar(q.Codigo, rv.Familia);
                if (bolsa) rv.Airbag = n; else { rv.Modulos.RemoveAll(delegate(ModuloLeido m) { return m.Tipo == d.Tipo; }); rv.Modulos.Add(n); } algo = true;
            }
            foreach (var k in ModulosDb.KmDe(rv.Familia, rv.VinDudoso ? "" : rv.Vin))
            {
                if (rv.Kms.Exists(delegate(KmLeido y) { return y.Lugar == k.Lugar && !y.Descartado && !y.Dudoso; })) continue; var s = l.FindAll(delegate(Intercambio y) { return y.Contesta == k.Contesta && y.Pedido == k.Pedido; }); if (s.Count == 0) continue;
                // Vale si lo dijo dos veces igual, o si es el mismo número que ya dio otra
                double dijo; bool millas; double km = k.Leer(s[s.Count - 1].Dato, out dijo, out millas); if (double.IsNaN(km) || km < 1) continue; bool dos = s.Count > 1 && s[s.Count - 1].Hexa == s[s.Count - 2].Hexa; if (!dos && !rv.Kms.Exists(delegate(KmLeido y) { return !y.Descartado && !y.Dudoso && Math.Abs(y.Km - km) <= 5; })) continue;
                rv.Kms.RemoveAll(delegate(KmLeido y) { return y.Lugar == k.Lugar; }); rv.KmSinLeer.Remove(k.Lugar); rv.Kms.Add(new KmLeido { Lugar = k.Lugar, Ecu = k.Contesta, Km = km, Dijo = dijo, Millas = millas, Certeza = k.Certeza, Ficha = k.Id, Nota = k.Nota }); algo = true;
            }
            if (rv.Familia == "ford")
            {
                double tope = Kilometros.Anotados(rv.KmTablero); foreach (var k in rv.Kms) if (!k.Dudoso && !k.Descartado && k.Lugar != "falla" && !(k.Km <= tope)) tope = k.Km;
                var todos = new List<ModuloLeido>(rv.Modulos); if (rv.MotorPropio != null) todos.Add(rv.MotorPropio);
                foreach (var m in todos) foreach (var e in m.Errores)
                {
                    if (!double.IsNaN(e.Km) || e.Id == null) continue; string p = DetalleFalla.Pide("ford", e.Id); var x = l.FindLast(delegate(Intercambio y) { return y.Contesta == m.Ecu && y.Pedido == p; }); if (x == null) continue;
                    var r = l.FindLast(delegate(Intercambio y) { return y.Contesta == m.Ecu && y.Pedido == "22DD00" && y.Dato.Length == 4; }); var t = r == null ? null : r.Dato; if (DetalleFalla.LeerFord(x.Dato, tope, t == null ? 0 : t[0] * 16777216L + t[1] * 65536 + t[2] * 256 + t[3], r == null ? x.Hora : r.Hora, e)) { e.SinKm = false; algo = true; }
                }
            }
            return algo;
        }

        // Lo que la persona le contestó a Claude sobre su auto y el auto no puede decir: qué motor tiene, si es el único posible con ese número, y si la caja es manual
        public static bool DeLoQueDijo(Revision rv, string pregunta, string dijo)
        {
            if (rv == null || (dijo ?? "").Trim().Length == 0) return false; string p = PasoAuto.Llano(pregunta ?? ""), d = PasoAuto.Llano(dijo).Trim();
            if (p.IndexOf("caja", StringComparison.Ordinal) >= 0 && p.IndexOf("manual", StringComparison.Ordinal) >= 0 && d == "manual" && !rv.CajaManual && !rv.Modulos.Exists(delegate(ModuloLeido m) { return m.Tipo == "caja" && m.Contesto; })) { rv.CajaManual = true; return true; }
            var n = Regex.Match(d, "^(\\d)[.,](\\d)\\b"); if (p.IndexOf("motor", StringComparison.Ordinal) < 0 || !n.Success || rv.Auto.Motor.Length > 0) return false;
            var l = rv.Auto.MotoresPosibles.FindAll(delegate(string m) { return m.StartsWith(n.Groups[1].Value + "." + n.Groups[2].Value, StringComparison.Ordinal); }); if (l.Count != 1) return false;
            rv.MotorDicho = l[0]; Obd.PonerMotorDicho(rv); return true;
        }
        static double Promedio(List<double> l) { double s = 0; foreach (double x in l) s += x; return s / l.Count; }
    }

    // El Historial, con un solo lugar por auto. Se juntan solas las que son del mismo con seguridad; con la duda, se le pregunta a la persona. No se borra ni se cambia ninguna lectura
    public class AutoHistorial
    {
        public readonly List<EntradaHistorial> Veces = new List<EntradaHistorial>();      // de la más nueva a la más vieja
        public EntradaHistorial Ultima { get { return Veces[0]; } }
        // La que más dice: la última con el modelo reconocido y los km. Es la que da el nombre y la foto
        public EntradaHistorial Mejor { get { return Veces.Find(delegate(EntradaHistorial e) { return e.Modelo.Length > 0 && e.Km.Length > 0; }) ?? Veces.Find(delegate(EntradaHistorial e) { return e.Modelo.Length > 0; }) ?? Veces[0]; } }
        public string Clave { get { return Path.GetFileName(Veces[Veces.Count - 1].Archivo); } }      // la primera: no cambia al sumar otras
        public string AMano = "";
    }
    public static class HistorialPorAuto
    {
        static string Anotado { get { return Path.Combine(Historial.Carpeta, "mismo-auto.tsv"); } }
        static readonly Dictionary<string, string> programas = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        static string Pat(string s) { s = Regex.Replace((s ?? "").ToUpperInvariant(), "[^A-Z0-9]", ""); return s.Length >= 6 ? s : ""; }
        static string Entero(string v) { return v.Length == 17 && !v.EndsWith("0000000", StringComparison.Ordinal) ? v : ""; }

        // El programa del motor, que está en la lectura guardada. Sirve cuando el auto no da su chasis
        public static string Programa(EntradaHistorial e)
        {
            string p; string k = Path.GetFileName(e.Archivo); lock (programas) if (programas.TryGetValue(k, out p)) return p; p = e.HayLectura ? ProgramaEn(e.Lectura) : "";
            lock (programas) programas[k] = p; return p;
        }
        public static string ProgramaEn(string lectura)
        {
            string p = "";
            try
            {
                var sb = new StringBuilder(); int n = 0, falta = -1; foreach (var l in File.ReadLines(lectura, Encoding.UTF8)) { sb.Append(l).Append('\n'); if (falta < 0 && l.IndexOf(">   0904", StringComparison.Ordinal) > 0) falta = 40; if (falta > 0 && --falta == 0 || ++n > 4000) break; }
                foreach (var x in Cinta.DeTexto(sb.ToString(), "").Todo) if (x.Pedido == "0904" && x.Caso == Caso.Contesto) { foreach (byte b in x.Dato) if (b > 32 && b < 127) p += (char)b; if (p.Length > 0) break; }
            }
            catch (Exception) { p = ""; }
            return p;
        }

        static List<string[]> LeerAnotado() { var l = new List<string[]>(); try { if (File.Exists(Anotado)) foreach (var x in File.ReadAllLines(Anotado, Encoding.UTF8)) { var p = x.Split('\t'); if (p.Length == 3) l.Add(p); } } catch (IOException) { } return l; }
        static void Anotar(string que, string a, string b) { Directory.CreateDirectory(Historial.Carpeta); File.AppendAllText(Anotado, que + "\t" + a + "\t" + b + Environment.NewLine, new UTF8Encoding(false)); }
        // que: «si», son el mismo · «no», no lo son · «solo», esa lectura no es de ese auto
        public static void Juntar(AutoHistorial a, AutoHistorial b) { Anotar("si", a.Clave, b.Clave); }
        public static void NoSon(AutoHistorial a, AutoHistorial b) { Anotar("no", a.Clave, b.Clave); }
        public static void Separar(string archivo) { Anotar("solo", Path.GetFileName(archivo), DateTime.Now.ToString("o")); }

        // ¿Esa copia es de este auto? 1: la persona dijo que sí · -1: que no · 0: no se preguntó. Manda lo último que dijo
        public static int DijoCopia(AutoHistorial a, string copia) { int n = 0; foreach (var x in LeerAnotado()) if ((x[0] == "copia" || x[0] == "nocopia") && string.Equals(x[2], copia, StringComparison.OrdinalIgnoreCase) && Tiene(a, x[1])) n = x[0] == "copia" ? 1 : -1; return n; }
        public static void AnotarCopia(AutoHistorial a, string copia, bool es) { Anotar(es ? "copia" : "nocopia", a.Clave, copia); }

        static bool ChocaCon(AutoHistorial a, EntradaHistorial e)
        {
            string v = Entero(e.Vin), p = Pat(e.Patente); foreach (var x in a.Veces) { string v2 = Entero(x.Vin), p2 = Pat(x.Patente); if (v.Length > 0 && v2.Length > 0 && v != v2) return true; if (!(v.Length > 0 && v == v2) && p.Length > 0 && p2.Length > 0 && p != p2) return true; } return false;
        }
        static bool Seguro(EntradaHistorial a, EntradaHistorial b)
        {
            string v = Entero(a.Vin), p = Pat(a.Patente); if (v.Length > 0 && v == Entero(b.Vin)) return true; if (p.Length > 0 && p == Pat(b.Patente)) return true;
            if (a.Fecha.Date != b.Fecha.Date) return false; string q = Programa(a); return q.Length > 0 && q == Programa(b);
        }
        public static List<AutoHistorial> Agrupar(List<EntradaHistorial> todas)
        {
            var r = new List<AutoHistorial>(); var an = LeerAnotado(); var solas = new HashSet<string>(StringComparer.OrdinalIgnoreCase); foreach (var x in an) if (x[0] == "solo") solas.Add(x[1]);
            var l = new List<EntradaHistorial>(todas); l.Sort(delegate(EntradaHistorial a, EntradaHistorial b) { return b.Fecha.CompareTo(a.Fecha); });
            foreach (var e in l)
            {
                // Los autos de prueba y las pruebas de manejo viejas quedan sueltos
                var g = e.Tipo == "manejo" || solas.Contains(Path.GetFileName(e.Archivo)) ? null : r.Find(delegate(AutoHistorial a) { return a.Veces[0].Tipo != "manejo" && !solas.Contains(Path.GetFileName(a.Veces[0].Archivo)) && a.Veces[0].EsVirtual == e.EsVirtual && !ChocaCon(a, e) && a.Veces.Exists(delegate(EntradaHistorial x) { return Seguro(x, e); }); });
                if (g == null) r.Add(g = new AutoHistorial()); g.Veces.Add(e);
            }
            // Lo que dijo la persona. Manda lo último que dijo de esos dos
            for (int i = 0; i < an.Count; i++)
            {
                var x = an[i]; if (x[0] != "si" || an.FindLastIndex(delegate(string[] y) { return y[0] == "solo" && (y[1] == x[1] || y[1] == x[2]); }) > i) continue; var a = Con(r, x[1]); var b = Con(r, x[2]); if (a == null || b == null || a == b) continue;
                a.Veces.AddRange(b.Veces); r.Remove(b); a.Veces.Sort(delegate(EntradaHistorial p, EntradaHistorial q) { return q.Fecha.CompareTo(p.Fecha); });
            }
            r.Sort(delegate(AutoHistorial a, AutoHistorial b) { return b.Ultima.Fecha.CompareTo(a.Ultima.Fecha); }); return r;
        }
        static AutoHistorial Con(List<AutoHistorial> l, string archivo) { return l.Find(delegate(AutoHistorial a) { return a.Veces.Exists(delegate(EntradaHistorial e) { return string.Equals(Path.GetFileName(e.Archivo), archivo, StringComparison.OrdinalIgnoreCase); }); }); }
        public static AutoHistorial De(List<AutoHistorial> l, string archivo) { return Con(l, Path.GetFileName(archivo ?? "")); }

        // Dos que podrían ser el mismo: tienen el mismo programa del motor, nada los contradice y todavía no se preguntó. null: ninguno
        public static AutoHistorial[] ParaPreguntar(List<AutoHistorial> l)
        {
            var an = LeerAnotado();
            for (int i = 0; i < l.Count; i++) for (int j = i + 1; j < l.Count; j++)
            {
                AutoHistorial a = l[i], b = l[j]; if (a.Ultima.Tipo == "manejo" || b.Ultima.Tipo == "manejo" || a.Ultima.EsVirtual || b.Ultima.EsVirtual || b.Veces.Exists(delegate(EntradaHistorial e) { return ChocaCon(a, e); })) continue;
                if (an.Exists(delegate(string[] x) { return (x[0] == "no" && ((Tiene(a, x[1]) && Tiene(b, x[2])) || (Tiene(a, x[2]) && Tiene(b, x[1])))) || (x[0] == "solo" && (Tiene(a, x[1]) || Tiene(b, x[1]))); })) continue;
                string p = ""; foreach (var e in a.Veces) if ((p = Programa(e)).Length > 0) break; if (p.Length == 0) continue; if (b.Veces.Exists(delegate(EntradaHistorial e) { return Programa(e) == p; })) return new[] { a, b };
            }
            return null;
        }
        static bool Tiene(AutoHistorial a, string archivo) { return a.Veces.Exists(delegate(EntradaHistorial e) { return string.Equals(Path.GetFileName(e.Archivo), archivo, StringComparison.OrdinalIgnoreCase); }); }
    }

    public partial class Sesion
    {
        public const int CuantasJuntar = 3;      // cada una se vuelve a leer entera: son unos segundos
        // Al abrir una lectura del Historial, se suma lo que las otras del mismo auto leyeron y esta no
        int SumarOtras(Revision rv, EntradaHistorial b, Action<string, int> avisar)
        {
            int n = 0; if (b.EsRegistro) return 0; var g = HistorialPorAuto.De(HistorialPorAuto.Agrupar(Historial.Leer()), b.Archivo); if (g == null) return 0; var l = g.Veces.FindAll(delegate(EntradaHistorial e) { return e.Archivo != b.Archivo && e.HayLectura; });
            l.Sort(delegate(EntradaHistorial x, EntradaHistorial y) { return Math.Abs((x.Fecha - b.Fecha).TotalMinutes).CompareTo(Math.Abs((y.Fecha - b.Fecha).TotalMinutes)); });      // primero las más cercanas a esa
            for (int i = 0; i < l.Count && i < CuantasJuntar; i++)
            {
                avisar("Sumando lo que se leyó de este auto " + (l[i].Fecha.Date == b.Fecha.Date ? "a las " + l[i].Fecha.ToString("HH:mm") : "el " + l[i].Fecha.ToString("dd/MM/yyyy")) + "...", 60 + i * 12);
                try { using (var o = new Obd(new CanalRepetido(l[i].Lectura))) { o.Conectar(null); var otra = o.Revisar(null, b.Patente, l[i].KmTablero); otra.Fecha = l[i].Fecha; LoDelArranque(o, otra); if (Juntar.Conservar(rv, otra)) n++; } } catch (Exception) { }
            }
            return n;
        }

        // Las revisiones de esta sesión: si se corta y se conecta de nuevo, lo que ya se había leído de ese auto no se pierde
        readonly List<Revision> deHoy = new List<Revision>();
        public void OlvidarLoDeHoy() { deHoy.Clear(); }      // para las pruebas
        bool SumarLoDeAntes(Revision rv)
        {
            bool algo = false; for (int i = deHoy.Count - 1; i >= 0; i--) if (Juntar.ElMismo(rv, deHoy[i])) algo |= Juntar.Conservar(rv, deHoy[i]);
            if (!deHoy.Contains(rv)) deHoy.Add(rv); if (deHoy.Count > 12) deHoy.RemoveAt(0);
            if (algo) { McKayCarScan.Obd.Reconocer(rv); Evaluador.Evaluar(rv); Registrador.Nota("Se conservó lo que ya se había leído de este auto"); } return algo;
        }
        // Se había revisado con el motor en marcha y ahora está apagado: se lee lo que faltaba
        public Tarea LeerApagado()
        {
            return Tarea.Iniciar(delegate(Tarea t)
            {
                ExigirAdaptador(); Energia.NoSuspender(); var rv = Ultima; if (rv == null) throw new Exception("Primero revisá el auto.");
                lock (this)
                {
                    Obd.EsperarContacto(delegate(string s, int p) { t.Avisar(s, p); t.FaltaContacto = Obd.FaltaContacto; }, delegate { return t.Cancelada; }); t.FaltaContacto = false;
                    Obd.LeerApagado(rv, delegate(string s, int p) { t.Avisar(s, Math.Max(5, (p - 90) * 9)); });
                    if (!Obd.EsRegistro) { Registrador.Nota("Se sumó lo que se lee con el motor apagado: " + rv.Resultado); foreach (var m in rv.Modulos) Registrador.Conocer(m.Vin); AnotarFichas(rv); Registrador.Resumen = ResumenDe(rv, Completa, Escucha, Aprendido); CopiarRegistro(); }
                    try { UltimoInforme = Historial.Actualizar(rv, UltimoInforme); GuardarLectura(rv); MemoriaKm.Guardar(rv); } catch (Exception ex) { NoGuardo(ex); }
                    return rv;
                }
            });
        }
        // Lo tocó la persona: las que no contestaron, en el otro idioma de su marca (ver Idiomas.cs)
        public Tarea ProbarIdioma()
        {
            return Tarea.Iniciar(delegate(Tarea t)
            {
                ExigirAdaptador(); Energia.NoSuspender(); var rv = Ultima; if (rv == null) throw new Exception("Primero revisá el auto.");
                lock (this)
                {
                    Obd.EsperarContacto(delegate(string s, int p) { t.Avisar(s, p); t.FaltaContacto = Obd.FaltaContacto; }, delegate { return t.Cancelada; }); t.FaltaContacto = false;
                    var i = Obd.FaltaProbar(rv); Registrador.Nota("Se prueba otro idioma, porque la persona lo pidió: " + (i == null ? "" : i.Id));
                    Obd.ProbarIdioma(rv, delegate(string s, int p) { t.Avisar(s, p); });
                    Registrador.Nota("Se probó otro idioma: " + rv.Resultado); foreach (var m in rv.Modulos) Registrador.Conocer(m.Vin); AnotarFichas(rv); Registrador.Resumen = ResumenDe(rv, Completa, Escucha, Aprendido); CopiarRegistro();
                    try { UltimoInforme = Historial.Actualizar(rv, UltimoInforme); GuardarLectura(rv); MemoriaKm.Guardar(rv); } catch (Exception ex) { NoGuardo(ex); }
                    return rv;
                }
            });
        }
        // Copiar lee todo, también con el motor prendido: con eso el informe también queda completo
        void CompletarInforme(Revision rv, bool enMarcha, Action<string, int> avisar)
        {
            try { if (enMarcha) { if (rv.EnMarcha) return; Obd.SumarMotor(rv, avisar); } else { if (!rv.FaltaApagado) return; Obd.LeerApagado(rv, avisar); } Registrador.Nota("El informe sumó lo del motor " + (enMarcha ? "prendido" : "apagado")); UltimoInforme = Historial.Actualizar(rv, UltimoInforme); }
            catch (AdaptadorMudo) { throw; }
            catch (Exception) { }      // la copia sigue igual
        }
        // Al terminar la copia: lo que contestaron las computadoras y la revisión no tenía
        void SumarLoPreguntado(Revision rv, Cinta g, DateTime desde)
        {
            try { if (!Juntar.DeLasPreguntas(rv, g, desde)) return; Evaluador.Evaluar(rv); Registrador.Nota("El informe sumó lo que se leyó al copiar: " + rv.Resultado); UltimoInforme = Historial.Actualizar(rv, UltimoInforme); }
            catch (Exception) { }      // la copia sigue igual
        }
        // Al terminar cada pedido de Claude
        void SumarDeLaCharla(CorredorPuente c, DateTime empezo)
        {
            var rv = Ultima; if (rv == null || c == null || Obd == null || Obd.EsRegistro) return;
            try { var g = Cinta.DeTexto(Registrador.Texto(0), ""); var desde = empezo > rv.Fecha ? empezo : rv.Fecha; bool algo = Juntar.DeLasPreguntas(rv, g, desde) | c.SeSupoAlgo; c.SeSupoAlgo = false; if (c.EnMarcha == true) algo |= Juntar.DeLaCharla(rv, g, desde); if (!algo) return; Evaluador.Evaluar(rv); Registrador.Nota("Lo que se supo en la charla entró en el resultado: " + rv.Resultado); UltimoInforme = Historial.Actualizar(rv, UltimoInforme); }
            catch (Exception) { }      // es un agregado: la charla sigue igual
        }
    }
}

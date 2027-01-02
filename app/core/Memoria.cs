// MCKAY CARSCAN - La Memoria: todo lo que se hizo con cada auto, junto, para comparar después y corregir la app
// Documentos, McKay CarScan, Memoria: una carpeta por auto, adentro una por cada vez que se lo conectó, y un índice que va creciendo.
// Se guarda sola y queda nada más que en esta compu. Va sin la patente y con el final del chasis tapado. Lo de los autos de prueba no se guarda.
// Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE).

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace McKayCarScan
{
    // Una vez que se conectó un auto, o una charla sobre él
    public class Vez
    {
        public string Carpeta = ""; public Dictionary<string, string> D = new Dictionary<string, string>();
        public string this[string k] { get { string v; return D.TryGetValue(k, out v) ? v : ""; } set { if (string.IsNullOrEmpty(value)) D.Remove(k); else D[k] = value; } }
        public string DeQuien { get { return Path.GetDirectoryName(Carpeta); } }
        public string Donde { get { return Path.GetFileName(DeQuien) + "\\" + Path.GetFileName(Carpeta); } }
        public DateTime Fecha { get { DateTime f; return DateTime.TryParseExact(this["fecha"], "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out f) ? f : DateTime.MinValue; } }
        public bool Fue(DateTime f) { string m = f.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture); return this["fecha"] == m || (", " + this["revisiones"] + ",").Contains(", " + m + ","); }
        // Las charlas llevan su cuenta: mensajes de la persona, de Claude, los que sirvieron y los que no
        public int[] Charlas { get { var r = new int[4]; foreach (var k in D) if (k.Key.StartsWith("charla ", StringComparison.Ordinal)) { var p = k.Value.Split('|'); int n; for (int i = 0; i < 4 && i < p.Length; i++) if (int.TryParse(p[i], out n)) r[i] += n; } return r; } }
    }

    public static class Memoria
    {
        public static string Carpeta = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "McKay CarScan", "Memoria");
        public static string Donde { get { return "Documentos, McKay CarScan, Memoria"; } }
        public static bool IncluirVirtuales;         // solo para las pruebas automáticas
        public static readonly object Traba = new object();
        public static volatile int Vuelta;           // cambia cada vez que hay algo nuevo
        public const string SinReconocer = "Sin reconocer", SinAuto = "Sin auto";
        static readonly UTF8Encoding Utf = new UTF8Encoding(true); static readonly CultureInfo Inv = CultureInfo.InvariantCulture, Es = new CultureInfo("es-AR");

        static string Limpio(string s) { var b = new StringBuilder(); foreach (char c in s ?? "") b.Append(char.IsLetterOrDigit(c) || c == '-' || c == '.' ? c : ' '); string r = Regex.Replace(b.ToString(), " +", " ").Trim(' ', '.'); return r.Length > 60 ? r.Substring(0, 60).Trim(' ', '.') : r; }
        public static string Minuto(DateTime f) { return f.ToString("yyyy-MM-dd HH:mm", Inv); }
        public static void Texto(string ruta, string s) { string t = ruta + ".tmp"; File.WriteAllText(t, s, Utf); if (File.Exists(ruta)) File.Delete(ruta); File.Move(t, ruta); }
        // Lo que escribe una persona puede traer la patente o el chasis
        public static string Tapar(string s, string patente) { s = InformeClaude.Tapar(s ?? ""); patente = (patente ?? "").Trim(); return patente.Length >= 5 ? Regex.Replace(s, Regex.Escape(patente), "(patente)", RegexOptions.IgnoreCase) : s; }

        public static Vez Leer(string carpeta) { var d = AutosCopiados.LeerClaves(Path.Combine(carpeta, "vez.txt")); return d == null ? null : new Vez { Carpeta = carpeta, D = d }; }
        public static List<Vez> Todas()
        {
            var r = new List<Vez>(); if (!Directory.Exists(Carpeta)) return r;
            foreach (var a in Directory.GetDirectories(Carpeta)) foreach (var d in Directory.GetDirectories(a)) { var v = Leer(d); if (v != null) r.Add(v); }
            r.Sort(delegate(Vez a, Vez b) { int c = b.Fecha.CompareTo(a.Fecha); return c != 0 ? c : string.CompareOrdinal(b.Carpeta, a.Carpeta); }); return r;
        }
        static readonly string[] Orden = { "auto", "marca", "modelo", "año", "motor", "usa", "fecha", "revisiones", "origen", "km del tablero", "km de las computadoras", "km", "motor al leer", "resultado", "fallas", "computadoras", "batería", "programa del motor", "al final", "al final, anotado", "copia", "preguntas al auto", "versión" };
        public static void Guardar(Vez v)
        {
            Directory.CreateDirectory(v.Carpeta); var l = new List<string>();
            foreach (var k in Orden) if (v[k].Length > 0) { l.Add(k); l.Add(v[k]); }
            var otras = new List<string>(); foreach (var k in v.D.Keys) if (Array.IndexOf(Orden, k) < 0) otras.Add(k); otras.Sort(StringComparer.Ordinal); foreach (var k in otras) { l.Add(k); l.Add(v[k]); }
            AutosCopiados.Escribir(Path.Combine(v.Carpeta, "vez.txt"), l.ToArray()); Vuelta++;
        }

        // De quién es cada carpeta. Si dio el chasis, o se anotó la patente, se sabe si es el mismo auto sin guardarlos: queda una cuenta que solo se puede hacer en esta compu
        static string Dato(string carpeta, string k) { var d = AutosCopiados.LeerClaves(Path.Combine(carpeta, "auto.txt")); string x; return d != null && d.TryGetValue(k, out x) ? x : ""; }
        static bool Choca(string a, string b) { return a.Length > 0 && b.Length > 0 && a != b; }
        // El mismo auto, se llame como se llame la carpeta. Con el modelo sin reconocer alcanza con el principio del chasis
        static string ElMismo(string chasis, string huella, string hp, bool sabe)
        {
            string parecido = ""; if (!Directory.Exists(Carpeta)) return "";
            foreach (var d in Directory.GetDirectories(Carpeta))
            {
                string h = Dato(d, "huella"), p = Dato(d, "huella de la patente"), c = Dato(d, "chasis"); if (huella.Length > 0 && h == huella) return d;
                if (Choca(h, huella) || Choca(c, chasis)) continue; if (hp.Length > 0 && p == hp) return d; if (!sabe && chasis.Length > 0 && c == chasis && parecido.Length == 0) parecido = d;
            }
            return parecido;
        }
        // Sin chasis ni patente: dos veces del mismo día, con el mismo programa en el motor y casi los mismos km, son del mismo auto. Es la regla del Historial (ver Juntar.cs)
        public const double KmDelDia = 500;
        static double KmDe(Vez v) { double n; return double.TryParse(v["km del tablero"].Replace(".", ""), NumberStyles.Integer, Inv, out n) ? n : double.NaN; }
        internal static bool MismoDia(Vez a, Vez b)
        {
            string p = a["programa del motor"]; if (p.Length == 0 || p != b["programa del motor"] || a.Fecha.Date != b.Fecha.Date) return false; double x = KmDe(a), y = KmDe(b); return double.IsNaN(x) || double.IsNaN(y) || Math.Abs(x - y) <= KmDelDia;
        }
        static string PorPrograma(Vez v, string chasis, string huella, string hp)
        {
            var no = new HashSet<string>(StringComparer.OrdinalIgnoreCase); var todas = Todas(); string q = v["programa del motor"]; if (q.Length == 0) return "";
            foreach (var x in todas) if (x["programa del motor"] == q && x.Fecha.Date == v.Fecha.Date && x.Carpeta != v.Carpeta && !MismoDia(v, x)) no.Add(x.DeQuien);      // ahí hay una de ese día con otros km: es otro igual
            foreach (var x in todas)
            {
                string d = x.DeQuien, n = Path.GetFileName(d); if (no.Contains(d) || n == SinReconocer || n == SinAuto || string.Equals(x.Carpeta, v.Carpeta, StringComparison.OrdinalIgnoreCase) || !MismoDia(v, x)) continue;
                if (!Choca(Dato(d, "huella"), huella) && !Choca(Dato(d, "chasis"), chasis) && !Choca(Dato(d, "huella de la patente"), hp)) return d;
            }
            return "";
        }
        static string PorNombre(string n, string chasis, string huella, string hp, string menos)
        {
            if (Directory.Exists(Carpeta)) foreach (var d in Directory.GetDirectories(Carpeta))
                if (d != menos && string.Equals(Dato(d, "auto"), n, StringComparison.OrdinalIgnoreCase) && !Choca(Dato(d, "huella"), huella) && !Choca(Dato(d, "chasis"), chasis) && !Choca(Dato(d, "huella de la patente"), hp)) return d;
            string r = Path.Combine(Carpeta, n); for (int i = 2; Directory.Exists(r); i++) r = Path.Combine(Carpeta, n + " " + i); return r;
        }
        // Al mudar una carpeta se mudan también las otras veces de ese auto: el que las tenía a mano las encuentra igual
        static readonly Dictionary<string, string> mudanzas = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        internal static void Seguir(Vez v) { string r; for (int i = 0; i < 20 && !Directory.Exists(v.Carpeta) && mudanzas.TryGetValue(v.Carpeta, out r); i++) v.Carpeta = r; }
        static string Mudar(string de, string casa, string nombre)
        {
            string b = Path.Combine(casa, nombre), r = b; for (int i = 2; Directory.Exists(r); i++) r = b + " (" + i + ")"; string antes = Path.GetDirectoryName(de); Directory.CreateDirectory(casa); Directory.Move(de, r); mudanzas[de] = r;
            if (!HayVeces(antes)) try { File.Delete(Path.Combine(antes, "auto.txt")); Directory.Delete(antes); } catch (IOException) { } catch (UnauthorizedAccessException) { } return r;
        }
        // Una vez que se quedó sin nada: sus archivos ya están con otra
        internal static void Vaciar(Vez v)
        {
            foreach (var f in Directory.GetFiles(v.Carpeta, "*", SearchOption.AllDirectories)) if (Path.GetFileName(f) != "vez.txt") return; string casa = v.DeQuien; Directory.Delete(v.Carpeta, true); Vuelta++;
            if (HayVeces(casa)) return; foreach (var f in Directory.GetFiles(casa)) if (Path.GetFileName(f) != "auto.txt") return; Directory.Delete(casa, true);
        }
        internal static bool SeSabeDeQuien(string carpeta) { return Dato(carpeta, "huella").Length > 0 || Dato(carpeta, "huella de la patente").Length > 0; }
        // Pone la vez en la carpeta de su auto. Si antes no se sabía cuál era, o se corrigió el modelo, la muda. sabe: el modelo está reconocido
        public static void Ubicar(Vez v, string titulo, bool sabe, string vin, string patente)
        {
            string pat = Regex.Replace((patente ?? "").ToUpperInvariant(), "[^A-Z0-9]", "");
            Ubicar(v, titulo, sabe, vin.Length == 17 ? vin.Substring(0, 10) : "", vin.Length == 17 && !vin.EndsWith("0000000", StringComparison.Ordinal) ? AutosCopiados.HuellaDe(vin) : "", pat.Length >= 6 ? AutosCopiados.HuellaDe("patente " + pat) : "");
        }
        internal static void Ubicar(Vez v, string titulo, bool sabe, string chasis, string huella, string hp)
        {
            string n = Limpio(titulo), casa = v.Carpeta.Length > 0 ? v.DeQuien : "", m = ElMismo(chasis, huella, hp, sabe), va; Directory.CreateDirectory(Carpeta); if (m.Length == 0) m = PorPrograma(v, chasis, huella, hp);
            // Con el año se sabe más que sin él: «Fiat Palio» no le cambia el nombre a «Fiat Palio 2017»
            if (m.Length > 0 && (n.Length == 0 || !sabe || string.Equals(Dato(m, "auto"), n, StringComparison.OrdinalIgnoreCase) || Dato(m, "auto").StartsWith(n + " ", StringComparison.OrdinalIgnoreCase))) va = m;
            else if (n.Length == 0) va = casa.Length > 0 ? casa : Path.Combine(Carpeta, SinReconocer);
            else if (m.Length > 0)
            {
                // Ya estaba con otro nombre: es el mismo auto, así que va todo junto con el nombre bueno
                va = PorNombre(n, chasis, huella, hp, m); foreach (var d in Directory.GetDirectories(m)) { string r = Mudar(d, va, Path.GetFileName(d)); if (string.Equals(d, v.Carpeta, StringComparison.OrdinalIgnoreCase)) { v.Carpeta = r; casa = va; } }
            }
            else if (casa.Length > 0 && string.Equals(Dato(casa, "auto"), n, StringComparison.OrdinalIgnoreCase) && !Choca(Dato(casa, "huella"), huella) && !Choca(Dato(casa, "chasis"), chasis) && !Choca(Dato(casa, "huella de la patente"), hp)) va = casa;
            else va = PorNombre(n, chasis, huella, hp, "");
            Directory.CreateDirectory(va);
            if (Path.GetFileName(va) != SinReconocer)
            {
                var d = AutosCopiados.LeerClaves(Path.Combine(va, "auto.txt")) ?? new Dictionary<string, string>(); bool cambio = false; string x;
                foreach (var k in new[] { new[] { "auto", n }, new[] { "chasis", chasis }, new[] { "huella", huella }, new[] { "huella de la patente", hp } }) if (k[1].Length > 0 && (!d.TryGetValue(k[0], out x) || x.Length == 0)) { d[k[0]] = k[1]; cambio = true; }
                if (cambio) { var l = new List<string>(); foreach (var k in new[] { "auto", "chasis", "huella", "huella de la patente" }) if (d.TryGetValue(k, out x) && x.Length > 0) { l.Add(k); l.Add(x); } AutosCopiados.Escribir(Path.Combine(va, "auto.txt"), l.ToArray()); }
            }
            if (v.Carpeta.Length > 0 && string.Equals(va, v.DeQuien, StringComparison.OrdinalIgnoreCase)) { Directory.CreateDirectory(v.Carpeta); return; }
            string nombre = v.Fecha.ToString("yyyy-MM-dd HH.mm", Inv);
            if (v.Carpeta.Length > 0 && Directory.Exists(v.Carpeta)) { v.Carpeta = Mudar(v.Carpeta, va, nombre); return; }
            string b = Path.Combine(va, nombre), q = b; for (int i = 2; Directory.Exists(q); i++) q = b + " (" + i + ")"; Directory.CreateDirectory(q); v.Carpeta = q;
        }
        public static string RutaCopia(string carpeta) { carpeta = (carpeta ?? "").TrimEnd('\\'); return carpeta.Length == 0 ? "" : "Autos virtuales\\" + Path.GetFileName(Path.GetDirectoryName(carpeta)) + "\\" + Path.GetFileName(carpeta); }
        static bool HayVeces(string d) { return Directory.GetDirectories(d).Length > 0; }

        public static string Titulo(Revision rv) { return rv == null ? "" : rv.Auto.Reconocido ? rv.Auto.Titulo : (rv.Marca + " " + rv.AnioModelo).Trim(); }
        // Lo que se sabe de esa vez, en pocos renglones
        public static void Llenar(Vez v, Revision rv)
        {
            string f = Minuto(rv.Fecha); if (v["fecha"].Length == 0) v["fecha"] = f; if (!v.Fue(rv.Fecha)) v["revisiones"] = (v["revisiones"].Length > 0 ? v["revisiones"] + ", " : "") + f;
            v["auto"] = Titulo(rv); v["marca"] = rv.Auto.Reconocido ? rv.Auto.Marca : rv.Marca; v["modelo"] = rv.Auto.Reconocido ? rv.Auto.Modelo : ""; v["año"] = rv.Auto.Anio.Length > 0 ? rv.Auto.Anio : rv.AnioModelo; v["motor"] = rv.Auto.Motor; if (rv.Usa.Length > 0) v["usa"] = rv.Usa; if (rv.Arreglo.Length > 0) v["arreglo grande"] = Tapar(rv.Arreglo, rv.Patente); if (rv.ArregloKm.Length > 0) v["km del arreglo"] = rv.ArregloKm;
            if (rv.KmTablero.Length > 0) v["km del tablero"] = rv.KmTablero; var km = new List<string>(); foreach (var k in rv.Kms) if (!k.Descartado) km.Add(k.Nombre + " " + k.Km.ToString("0", Inv) + (k.Dudoso ? " (dudoso)" : "")); v["km de las computadoras"] = string.Join(", ", km.ToArray()); v["km"] = rv.Km.Titulo;
            v["motor al leer"] = rv.MotorAlLeer; v["resultado"] = rv.ResultadoTexto.Split(':')[0]; var fa = new List<string>(); foreach (var c in rv.Juntos()) fa.Add(c.Codigo); v["fallas"] = string.Join(", ", fa.ToArray());
            var co = new List<string>(); foreach (var m in rv.Modulos) co.Add(m.Nombre + " " + m.Estado); v["computadoras"] = string.Join(", ", co.ToArray());
            var mudas = new List<string>(); foreach (var q in rv.Preguntadas) if (!q.Hablo && !rv.Modulos.Exists(delegate(ModuloLeido m) { return m.Tipo == q.Tipo && m.Contesto; }) && !mudas.Contains(q.Nombre)) mudas.Add(q.Nombre); v["no contestaron"] = string.Join(", ", mudas.ToArray());
            if (rv.Preguntadas.Count > 0) v["fallas nuevas al leer"] = rv.FallasNuevas.Count > 0 ? string.Join(", ", rv.FallasNuevas.ToArray()) : "ninguna"; if (rv.CodigoMotor.Length > 0) v["código del motor"] = rv.CodigoMotor; v["batería"] = double.IsNaN(rv.TensionBateria) ? "" : rv.TensionBateria.ToString("0.0", Inv) + " V"; v["versión"] = Registrador.Version;
            if (rv.Calibraciones.Count > 0 && rv.Calibraciones[0].Trim().Length > 0) v["programa del motor"] = rv.Calibraciones[0].Trim();
        }
        public static Vez Buscar(DateTime f, string titulo)
        {
            foreach (var v in Todas()) if (v.Fue(f) && !v["origen"].StartsWith("charla", StringComparison.Ordinal) && (titulo.Length == 0 || v["auto"].Length == 0 || v["auto"] == titulo)) return v; return null;
        }

        // ---- La charla con Claude --------------------------------------------------------------------------------------------
        public static void GuardarCharla(Vez v, IList<MensajePuente> l, DateTime empezo, string patente)
        {
            if (l.Count == 0) return; var s = new StringBuilder("CHARLA CON CLAUDE · empezó el " + empezo.ToString("dd/MM/yyyy HH:mm", Inv) + "\r\n\r\n"); var n = new int[4];
            foreach (var m in l)
            {
                if (m.Quien == "Vos") n[0]++; else if (m.Quien == "Claude") n[1]++; if (m.Voto > 0) n[2]++; else if (m.Voto < 0) n[3]++;
                s.Append(m.Hora.ToString("HH:mm:ss", Inv)).Append(" · ").Append(m.Quien == "Vos" ? "La persona" : m.Quien == "App" ? "La app" : m.Quien).Append(m.Voto > 0 ? " · la persona marcó que SIRVIÓ" : m.Voto < 0 ? " · la persona marcó que NO ERA ESO" : "").Append(": ").Append(Tapar(m.Texto, patente).Replace("\r\n", "\n").Replace("\n", "\r\n    ")).Append("\r\n");
            }
            string nombre = "charla " + empezo.ToString("yyyy-MM-dd HH.mm.ss", Inv); Directory.CreateDirectory(v.Carpeta); Texto(Path.Combine(v.Carpeta, nombre + ".txt"), s.ToString()); v[nombre] = n[0] + "|" + n[1] + "|" + n[2] + "|" + n[3]; Guardar(v);
        }
        // Lo que Claude le preguntó al auto y lo que contestó, tal cual
        public static void GuardarPreguntas(Vez v, string nombre, DateTime cuando, string pedido, string respuesta, string patente)
        {
            string d = Path.Combine(v.Carpeta, "preguntas al auto"), f = Path.Combine(d, cuando.ToString("yyyy-MM-dd HH.mm.ss", Inv) + " " + nombre); if (File.Exists(f)) return; Directory.CreateDirectory(d);
            Texto(f, "=== LO QUE SE PIDIÓ\r\n" + Tapar(pedido, patente).Replace("\r\n", "\n").Replace("\n", "\r\n").TrimEnd() + "\r\n\r\n=== LO QUE CONTESTÓ\r\n" + Tapar(respuesta, patente)); v["preguntas al auto"] = Directory.GetFiles(d, "*.txt").Length.ToString(Inv); Guardar(v);
        }
        public static Vez Suelta(DateTime f)
        {
            var v = new Vez(); v["fecha"] = Minuto(f); v["origen"] = "charla sin ningún auto"; v["versión"] = Registrador.Version; string b = Path.Combine(Path.Combine(Carpeta, SinAuto), f.ToString("yyyy-MM-dd HH.mm", Inv)); v.Carpeta = b; for (int i = 2; Directory.Exists(v.Carpeta); i++) v.Carpeta = b + " (" + i + ")"; Directory.CreateDirectory(v.Carpeta); return v;
        }

        // ---- El índice: un renglón por vez. Se arma de nuevo con lo que hay, así nunca queda mal; si está abierto en Excel, se escribe la próxima ---------
        static string Celda(string s) { s = (s ?? "").Replace("\r", " ").Replace("\n", " "); if (s.Length > 0 && "=+-@".IndexOf(s[0]) >= 0) s = "'" + s; return s.IndexOfAny(new[] { ';', '"' }) >= 0 ? "\"" + s.Replace("\"", "\"\"") + "\"" : s; }
        public static bool Indice()
        {
            lock (Traba)
            {
                if (!Directory.Exists(Carpeta)) return false; var s = new StringBuilder("Fecha;Auto;Km del tablero;Km de las computadoras;Resultado;Fallas;Preguntas a Claude;Respuestas de Claude;Sirvió;No era eso;Preguntas al auto;Qué era al final;De dónde salió;Carpeta\r\n"); var l = Todas(); l.Reverse();
                foreach (var v in l) { var c = v.Charlas; var q = new[] { v["fecha"], v["auto"].Length > 0 ? v["auto"] : v["origen"].StartsWith("charla", StringComparison.Ordinal) ? "(sin auto)" : "(sin reconocer)", v["km del tablero"], v["km de las computadoras"], v["resultado"], v["fallas"], c[0].ToString(Inv), c[1].ToString(Inv), c[2].ToString(Inv), c[3].ToString(Inv), v["preguntas al auto"], v["al final"], v["origen"], v.Donde }; for (int i = 0; i < q.Length; i++) s.Append(i > 0 ? ";" : "").Append(Celda(q[i])); s.Append("\r\n"); }
                try { Texto(Path.Combine(Carpeta, "indice.csv"), s.ToString()); string le = Path.Combine(Carpeta, "LEEME.txt"); if (!File.Exists(le) || File.ReadAllText(le) != Leeme) Texto(le, Leeme); return true; }
                catch (IOException) { return false; } catch (UnauthorizedAccessException) { return false; }
            }
        }
        public static string Leeme = "";             // lo pone la ventana: app\datos\memoria-leeme.txt
        public static string Resumen()
        {
            int autos = 0, veces = 0, final = 0; long tam = 0; if (!Directory.Exists(Carpeta)) return "Todavía está vacía. Se llena sola cuando conectes un auto.";
            foreach (var a in Directory.GetDirectories(Carpeta)) if (File.Exists(Path.Combine(a, "auto.txt")) && HayVeces(a)) autos++; foreach (var v in Todas()) { veces++; if (v["al final"].Length > 0) final++; }
            if (veces == 0) return "Todavía está vacía. Se llena sola cuando conectes un auto."; foreach (var f in Directory.GetFiles(Carpeta, "*", SearchOption.AllDirectories)) try { tam += new FileInfo(f).Length; } catch (IOException) { }
            return (autos == 1 ? "1 auto" : autos + " autos") + " · " + (veces == 1 ? "1 vez" : veces + " veces") + (final > 0 ? " · " + (final == 1 ? "1 con lo que era al final" : final + " con lo que era al final") : "") + " · " + (tam < 1048576 ? Math.Max(1, tam / 1024).ToString("N0", Es) + " KB" : (tam / 1048576.0).ToString("N1", Es) + " MB");
        }

        // ---- Los que se parecen: para que Claude compare ----------------------------------------------------------------------
        static string Renglon(Vez v) { var c = v.Charlas; return v["fecha"] + " · " + v["auto"] + (v["km del tablero"].Length > 0 ? " · " + v["km del tablero"] + " km" : "") + " · " + (v["fallas"].Length > 0 ? "fallas " + v["fallas"] : "sin fallas") + (v["al final"].Length > 0 ? " · AL FINAL ERA: " + v["al final"] : "") + (c[1] > 0 ? " · hay una charla" : "") + (c[3] > 0 ? " (algo que dijo Claude no era)" : "") + " · carpeta: " + v.Donde; }
        public static string Parecidos(Revision rv, Vez esta)
        {
            if (!Directory.Exists(Carpeta)) return ""; var s = new StringBuilder(); var iguales = new List<string>(); var falla = new List<string>(); var cod = new List<string>(); if (rv != null) foreach (var c in rv.Juntos()) cod.Add(c.Codigo); int hay = 0;
            foreach (var v in Todas())
            {
                if (v["auto"].Length == 0) continue; hay++; if (rv == null || (esta != null && string.Equals(v.Carpeta, esta.Carpeta, StringComparison.OrdinalIgnoreCase))) continue;
                if (rv.Auto.Reconocido && v["marca"] == rv.Auto.Marca && v["modelo"] == rv.Auto.Modelo) iguales.Add(Renglon(v)); else if (cod.Exists(delegate(string x) { return (", " + v["fallas"] + ",").Contains(", " + x + ","); })) falla.Add(Renglon(v));
            }
            if (hay == 0) return "";
            s.Append("\r\nLO QUE YA HAY EN LA MEMORIA (otras veces y otros autos: no es de esta lectura)\r\nEstá en " + Carpeta + ". Empezá por su LEEME.txt; en cada carpeta está el informe.txt de esa vez.\r\n");
            if (esta != null && esta["al final"].Length > 0) s.Append("De esta misma vez, la persona anotó qué era al final: " + esta["al final"] + "\r\n");
            Action<string, List<string>> poner = delegate(string t, List<string> l) { if (l.Count == 0) return; s.Append(t + "\r\n"); for (int i = 0; i < l.Count && i < 8; i++) s.Append("  " + l[i] + "\r\n"); if (l.Count > 8) s.Append("  y " + (l.Count - 8) + " más\r\n"); };
            poner("Del mismo modelo (puede ser el mismo auto en otro día):", iguales); poner("De otro modelo, con alguna de estas fallas:", falla);
            if (rv != null && iguales.Count + falla.Count == 0) s.Append("Ninguno se parece a este.\r\n"); return s.ToString();
        }

        // ---- Lo que ya había antes de que existiera la Memoria ------------------------------------------------------------------
        public static Vez DesdeLectura(string ruta, string vin, string patente, string origen)
        {
            var x = Lecturas.Leer(ruta); if (x == null || (x.EsVirtual && !IncluirVirtuales)) return null; string auto = x.Auto;
            lock (Traba)
            {
                var v = Buscar(x.Fecha, auto); if (v != null) return v; v = new Vez(); v["fecha"] = Minuto(x.Fecha); v["origen"] = origen; v["auto"] = auto; v["km del tablero"] = x.Km; v["resultado"] = x.Resultado.Split(':')[0]; v["usa"] = x.Usa; v["motor al leer"] = x.Motor; v["versión"] = x.Version;
                var fallas = new List<string>(); var km = new List<string>(); var inf = new StringBuilder("LO QUE LEYÓ McKAY CARSCAN DE ESTE AUTO\r\nSe sumó a la Memoria después: sale del archivo de la lectura.\r\n\r\n"); string chasis = "", l;
                using (var f = new StreamReader(new FileStream(ruta, FileMode.Open, FileAccess.Read, FileShare.ReadWrite), Encoding.UTF8)) for (int i = 0; i < 3000 && (l = f.ReadLine()) != null && !l.StartsWith(Registrador.MarcaConexion, StringComparison.Ordinal); i++)
                {
                    if (!l.StartsWith("# | ", StringComparison.Ordinal)) continue; l = l.Substring(4); if (!l.StartsWith("LO QUE LA APP ENTENDIÓ", StringComparison.Ordinal)) inf.Append(l).Append("\r\n"); Match m;
                    if ((m = Regex.Match(l, "^Error ([A-Z][0-9A-F]{4}[^ ]*) ·")).Success) { if (!fallas.Contains(m.Groups[1].Value)) fallas.Add(m.Groups[1].Value); }
                    else if ((m = Regex.Match(l, "^Km en (.+?): ([0-9.]+)")).Success && l.IndexOf("(descartado)", StringComparison.Ordinal) < 0) km.Add(m.Groups[1].Value + " " + m.Groups[2].Value.Replace(".", "")); else if ((m = Regex.Match(l, "^Chasis: ([A-Z0-9]{17})")).Success) chasis = m.Groups[1].Value;
                    else if (x.Reconocido && (m = Regex.Match(l, "^Modelo y motor: (.+?) \\((lo confirmó|por el chasis)")).Success) { string q = m.Groups[1].Value; foreach (var ma in Modelos.Marcas()) if (q.StartsWith(ma + " ", StringComparison.OrdinalIgnoreCase)) { v["marca"] = ma; v["modelo"] = q.Substring(ma.Length + 1); } }
                }
                v["fallas"] = string.Join(", ", fallas.ToArray()); v["km de las computadoras"] = string.Join(", ", km.ToArray()); Ubicar(v, auto, x.Reconocido, vin.Length == 17 ? vin : chasis, patente);
                Texto(Path.Combine(v.Carpeta, "lectura.txt"), File.ReadAllText(ruta, Encoding.UTF8)); Texto(Path.Combine(v.Carpeta, "informe.txt"), Tapar(inf.ToString(), patente)); Guardar(v); return v;
            }
        }
        // Devuelve cuántas veces sumó. Los originales no se tocan, y lo que ya está no se repite
        public static int Traer(string puente)
        {
            int antes = Todas().Count; var h = Historial.Leer(); Action<Action> cuidar = delegate(Action a) { try { a(); } catch (IOException) { } catch (UnauthorizedAccessException) { } catch (FormatException) { } };
            var ls = Lecturas.Todas(); ls = ls.FindAll(delegate(LecturaGuardada y) { return y.Reconocido; }); foreach (var y in Lecturas.Todas()) if (!y.Reconocido) ls.Add(y);
            foreach (var x in ls) { var x1 = x; cuidar(delegate { var e = h.Find(delegate(EntradaHistorial y) { return Minuto(y.Fecha) == Minuto(x1.Fecha); }); DesdeLectura(x1.Ruta, e == null ? "" : e.Vin ?? "", e == null ? "" : e.Patente ?? "", "lectura de antes"); }); }
            foreach (var e in h) { var e1 = e; if (e.HayLectura) cuidar(delegate { DesdeLectura(e1.Lectura, e1.Vin ?? "", e1.Patente ?? "", "lectura de antes"); }); }
            foreach (var a in AutosCopiados.Todos()) if (!a.Prueba || IncluirVirtuales) foreach (var c in a.Copias) { var c1 = c; var a1 = a; cuidar(delegate { var l = c1.Lecturas; if (l.Count == 0) return; lock (Traba) { var v = DesdeLectura(l[0], "", "", "copia del auto"); if (v == null) return; v["copia"] = RutaCopia(c1.Carpeta); if (!v.Fue(c1.Fecha)) v["revisiones"] = (v["revisiones"].Length > 0 ? v["revisiones"] + ", " : "") + Minuto(c1.Fecha);
                // De un auto copiado la persona confirmó cuál es: vale más que lo que se creyó al leerlo
                if (a1.Modelo.Length > 0) { v["auto"] = (a1.Marca + " " + a1.Modelo + " " + a1.Anio).Trim(); v["marca"] = a1.Marca; v["modelo"] = a1.Modelo; v["año"] = a1.Anio; if (a1.Motor.Length > 0) v["motor"] = a1.Motor; Ubicar(v, v["auto"], true, a1.Chasis, a1.Huella, ""); }
                Guardar(v); } }); }
            var ds = new List<string> { puente }; string hechos = Path.Combine(puente ?? "", "hechos"); if (Directory.Exists(hechos)) ds.AddRange(Directory.GetDirectories(hechos));
            foreach (var d in ds) { string rs = Path.Combine(d, "respuestas"); if (!Directory.Exists(rs)) continue; foreach (var f in Directory.GetFiles(rs, "*.txt")) { var f1 = f; var d1 = d; cuidar(delegate { DeAntes(f1, Path.Combine(Path.Combine(d1, "pedidos"), Path.GetFileName(f1))); }); } }
            Indice(); return Todas().Count - antes;
        }
        // Hasta cuándo siguió enchufado: lo dice la lectura, arriba
        internal static DateTime Hasta(Vez v)
        {
            DateTime f; string r = Path.Combine(v.Carpeta, "lectura.txt"); if (!File.Exists(r)) return DateTime.MinValue;
            try { int n = 0; foreach (var l in File.ReadLines(r, Encoding.UTF8)) { if (l.StartsWith("# Guardado: ", StringComparison.Ordinal)) return DateTime.TryParseExact(l.Substring(12).Trim(), "yyyy-MM-dd HH:mm:ss", Inv, DateTimeStyles.None, out f) ? f : DateTime.MinValue; if (++n > 12) break; } }
            catch (IOException) { } catch (UnauthorizedAccessException) { } return DateTime.MinValue;
        }
        // La vez que estaba enchufada a esa hora. Las preguntas se guardaban con el nombre que la app creía en ese momento, y así las de un Palio quedaron en la carpeta de un Punto
        internal static Vez LaQueEstaba(DateTime f, Vez menos)
        {
            Vez r = null; foreach (var v in Todas()) if ((menos == null || v.Carpeta != menos.Carpeta) && (r == null || v.Fecha > r.Fecha) && Minuto(v.Fecha).CompareTo(Minuto(f)) <= 0 && Hasta(v) >= f) r = v; return r;
        }
        static void DeAntes(string respuesta, string pedido)
        {
            string t = File.ReadAllText(respuesta, Encoding.UTF8); if (t.IndexOf("# AUTO VIRTUAL", StringComparison.Ordinal) >= 0 && !IncluirVirtuales) return; Match a = Regex.Match(t, "(?m)^# auto \\| (.+?)\\r?$"), e = Regex.Match(t, "(?m)^# empezó \\| (.+?)\\r?$"); DateTime f;
            if (!a.Success || !e.Success || !DateTime.TryParseExact(e.Groups[1].Value.Trim(), "yyyy-MM-dd HH:mm:ss", Inv, DateTimeStyles.None, out f)) return; string auto = a.Groups[1].Value.Replace("(modelo sin reconocer)", "").Trim(); if (auto == "sin revisar") return;
            lock (Traba)
            {
                Vez mejor = LaQueEstaba(f, null); if (mejor == null) foreach (var v in Todas()) { double h = (f - v.Fecha).TotalHours; if (v["auto"] == auto && h > -0.1 && h < 12 && (mejor == null || v.Fecha > mejor.Fecha)) mejor = v; }
                if (mejor == null) { mejor = new Vez(); mejor["fecha"] = Minuto(f); mejor["auto"] = auto; mejor["origen"] = "preguntas de antes"; Ubicar(mejor, auto, true, "", ""); }
                GuardarPreguntas(mejor, Path.GetFileName(respuesta), f, File.Exists(pedido) ? File.ReadAllText(pedido, Encoding.UTF8) : "(no quedó guardado)", t, "");
            }
        }
        static readonly object Unico = new object();      // después de recuperar una copia se pide de nuevo: nunca dos a la vez
        // Sin frenar la app. Traer se hace una sola vez, y la marca dice que ya se hizo; ordenar, cada vez que hay algo de una versión anterior
        public static void TraerSola(string puente, string marca, Func<bool> esperar)
        {
            var h = new Thread(delegate()
            {
                lock (Unico) {
                try { if (!File.Exists(marca)) { int n = Traer(puente); Directory.CreateDirectory(Path.GetDirectoryName(marca)); File.WriteAllText(marca, n.ToString(Inv)); } } catch (Exception) { }
                try { Ordenar.Todo(delegate { while (esperar != null && esperar()) Thread.Sleep(3000); return false; }); } catch (Exception) { } }
            }) { IsBackground = true, Name = "Memoria", Priority = ThreadPriority.BelowNormal }; h.Start();
        }
    }

    // Una charla que se va guardando mientras pasa. Si en el medio se cambia de auto, lo que sigue queda con el otro
    public class CharlaEnMemoria
    {
        readonly EstadoPuente st; Vez vez; int desde, alEsperar = -1, van = -1; DateTime empezo = DateTime.MinValue, indice = DateTime.MinValue; bool sucio;
        public CharlaEnMemoria(EstadoPuente st) { this.st = st; }
        static bool Suelta(Vez v) { return v != null && v["origen"].StartsWith("charla", StringComparison.Ordinal); }
        public void Mirar(Sesion s, bool fin)
        {
            try
            {
                int v = st.Vuelta; string como; var va = s.VezDeAhora(out como); var todo = st.Charla; int ultimo = todo.Length > 0 ? todo[todo.Length - 1].N : 0;
                if (como == "no") { if (vez != null) Escribir(todo, ultimo, s); vez = null; desde = ultimo; van = v; return; }      // un auto de prueba: no se guarda
                if (como == "espera" && !fin) { if (alEsperar < 0) alEsperar = ultimo; return; }      // lo que se escriba mientras lee es del auto que viene
                lock (Memoria.Traba)
                {
                    if (va != null ? !ReferenceEquals(va, vez) && (vez == null || !string.Equals(va.Carpeta, vez.Carpeta, StringComparison.OrdinalIgnoreCase)) : vez != null && !Suelta(vez) && como == "nada")
                    {
                        int corte = alEsperar >= 0 ? Math.Min(alEsperar, ultimo) : ultimo; if (vez != null) { Escribir(todo, corte, s); desde = Math.Max(desde, corte); }
                        vez = va; empezo = DateTime.MinValue; van = -1;
                    }
                    alEsperar = -1;
                    if (van != v || fin)
                    {
                        if (vez == null && ultimo > desde) { vez = Memoria.Suelta(DateTime.Now); empezo = DateTime.MinValue; }
                        if (vez != null) Escribir(todo, ultimo, s); van = v;
                    }
                }
                if (sucio && (fin || (DateTime.UtcNow - indice).TotalSeconds > 5)) { indice = DateTime.UtcNow; sucio = !Memoria.Indice(); }
            }
            catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
        void Escribir(MensajePuente[] todo, int hasta, Sesion s)
        {
            var l = new List<MensajePuente>(); foreach (var m in todo) if (m.N > desde && m.N <= hasta) l.Add(m); if (l.Count == 0 || !Directory.Exists(vez.Carpeta)) return; if (empezo == DateTime.MinValue) empezo = l[0].Hora;
            var d = Memoria.Leer(vez.Carpeta); if (d != null) vez.D = d.D; Memoria.GuardarCharla(vez, l, empezo, s.Ultima == null ? "" : s.Ultima.Patente); sucio = true;
        }
    }

    public partial class Sesion
    {
        Vez vez, vezVista; DateTime vezInicio; string vezVin = ""; Revision vezDe;

        // Todo lo de esta conexión, en la Memoria. Se llama sola cada vez que hay algo nuevo
        void GuardarMemoria()
        {
            if (Registrador.Vacio || !(Registrador.HayReal || Memoria.IncluirVirtuales) || (Obd != null && Obd.EsRegistro)) return;
            try
            {
                lock (Memoria.Traba)
                {
                    var rv = Ultima; string vin = rv == null ? "" : rv.Vin; if (rv != null && rv.EsSimulado && !Memoria.IncluirVirtuales) return;
                    bool misma = vez != null && vezInicio == Registrador.Inicio && Directory.Exists(vez.Carpeta) && (vezVin.Length == 0 || vin.Length == 0 || vezVin == vin);
                    if (!misma) { vez = new Vez(); vez["fecha"] = Memoria.Minuto(rv == null ? DateTime.Now : rv.Fecha); vez["origen"] = "auto enchufado"; vez["versión"] = Registrador.Version; vezVin = ""; }
                    else { var d = Memoria.Leer(vez.Carpeta); if (d != null) vez.D = d.D; }
                    vezInicio = Registrador.Inicio; if (vin.Length > 0) vezVin = vin; if (rv != null) Memoria.Llenar(vez, rv);
                    Memoria.Ubicar(vez, Memoria.Titulo(rv), rv != null && rv.Auto.Reconocido, vin, rv == null ? "" : rv.Patente); if (rv != null) Registrador.Resumen = ResumenDe(rv, Completa, Escucha, Aprendido);
                    Registrador.Copiar(Path.Combine(vez.Carpeta, "lectura.txt")); Memoria.Guardar(vez); vezVista = vez; vezDe = rv;
                }
                Memoria.Indice();
            }
            catch (IOException) { } catch (UnauthorizedAccessException) { }      // la lectura ya quedó en su carpeta: la Memoria no frena nada
        }

        // De fondo, y solo cuando no hay un auto enchufado: leer el auto va primero
        public void MemoriaAlDia(string puente, string marca) { Memoria.TraerSola(puente, marca, delegate { var o = Obd; return Conectando || (o != null && o.Conectado && !o.EsRegistro); }); }

        // La vez de lo que se está mirando. como: si / espera (todavía se está leyendo) / nada (no hay auto) / no (es de prueba: no se guarda)
        public Vez VezDeAhora(out string como)
        {
            var o = Obd; var rv = Ultima; bool con = o != null && o.Conectado;
            if (!con && rv == null) { como = "nada"; return null; }
            if ((rv != null && rv.EsSimulado || con && o.EsSimulado) && !Memoria.IncluirVirtuales) { como = "no"; return null; }
            if (rv == null) { como = "espera"; return null; }
            lock (Memoria.Traba)
            {
                como = "si"; if (vezVista != null && ReferenceEquals(vezDe, rv) && Directory.Exists(vezVista.Carpeta)) return vezVista;
                var cr = con && o.EsCopia ? o.Elm.Canal as CanalRepetido : null; string deCopia = cr == null ? "" : Memoria.RutaCopia(cr.Copia); var v = deCopia.Length == 0 ? null : Memoria.Todas().Find(delegate(Vez x) { return x["copia"] == deCopia; });
                if (v == null) v = Memoria.Buscar(rv.Fecha, Memoria.Titulo(rv));
                if (v == null && con && !o.EsRegistro) { como = "espera"; return null; }      // la está guardando
                if (v == null) { v = new Vez(); v["copia"] = deCopia; v["origen"] = o != null && o.EsCopia ? "copia del auto" : "lectura guardada"; Memoria.Llenar(v, rv); Memoria.Ubicar(v, Memoria.Titulo(rv), rv.Auto.Reconocido, rv.Vin, rv.Patente); if (o != null && o.EsRegistro && !o.EsCopia && RutaRegistro.Length > 0 && File.Exists(RutaRegistro)) Memoria.Texto(Path.Combine(v.Carpeta, "lectura.txt"), File.ReadAllText(RutaRegistro)); Memoria.Guardar(v); }
                vezVista = v; vezDe = rv; return v;
            }
        }
        // Lo que se ve en el informe, al lado de la lectura. Lo llama la ventana cuando cambia algo
        public void InformeAMemoria()
        {
            try
            {
                string como; var v = VezDeAhora(out como); if (v == null) return; var rv = Ultima; if (rv == null) return;
                if (Obd != null && Obd.EsRegistro && rv.KmTablero.Length == 0 && v["km del tablero"].Length > 0 && File.Exists(Path.Combine(v.Carpeta, "informe.txt"))) return;      // se abrió con menos datos que ese día
                lock (Memoria.Traba)
                {
                    var d = Memoria.Leer(v.Carpeta); if (d != null) v.D = d.D; Memoria.Llenar(v, rv); Memoria.Ubicar(v, Memoria.Titulo(rv), rv.Auto.Reconocido, rv.Vin, rv.Patente);
                    Memoria.Texto(Path.Combine(v.Carpeta, "informe.txt"), InformeClaude.De(rv, ResumenDe(rv, Completa, Escucha, Aprendido), "")); Memoria.Guardar(v);
                }
                Memoria.Indice();
            }
            catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
        public string AlFinal { get { string como; var v = VezDeAhora(out como); if (v == null) return ""; var d = Memoria.Leer(v.Carpeta); return d == null ? "" : d["al final"]; } }
        // Qué tenía de verdad, cuando se supo. Vacío lo saca. Devuelve "" o por qué no se pudo
        public string PonerAlFinal(string texto)
        {
            string como; var v = VezDeAhora(out como); if (v == null && como == "espera") { GuardarMemoria(); v = VezDeAhora(out como); }
            if (v == null) return como == "no" ? "Es un auto de prueba: no se guarda." : "Primero hay que leer un auto.";
            texto = Memoria.Tapar(Regex.Replace(texto ?? "", "\\s+", " ").Trim(), Ultima == null ? "" : Ultima.Patente); if (texto.Length > 500) texto = texto.Substring(0, 500);
            try { lock (Memoria.Traba) { var d = Memoria.Leer(v.Carpeta); if (d != null) v.D = d.D; v["al final"] = texto; v["al final, anotado"] = texto.Length > 0 ? Memoria.Minuto(DateTime.Now) : ""; Memoria.Guardar(v); } Memoria.Indice(); return ""; }
            catch (IOException ex) { return ex.Message; } catch (UnauthorizedAccessException ex) { return ex.Message; }
        }
        void CopiaAMemoria(CopiaAuto c)
        {
            try { lock (Memoria.Traba) { if (vez == null || vezInicio != Registrador.Inicio || !Directory.Exists(vez.Carpeta)) return; var d = Memoria.Leer(vez.Carpeta); if (d != null) vez.D = d.D; vez["copia"] = Memoria.RutaCopia(c.Carpeta); Memoria.Guardar(vez); } } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
        void PreguntasAMemoria(string n, string pedido, string respuesta)
        {
            try { string como; var v = VezDeAhora(out como); if (v == null) return; lock (Memoria.Traba) { var d = Memoria.Leer(v.Carpeta); if (d != null) v.D = d.D; Memoria.GuardarPreguntas(v, n, DateTime.Now, pedido, respuesta, Ultima == null ? "" : Ultima.Patente); } } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
    }
}

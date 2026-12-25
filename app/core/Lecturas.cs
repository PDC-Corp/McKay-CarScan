// MCKAY CARSCAN - Las lecturas para pasar: una carpeta en Documentos, con un archivo por auto
// Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text;

namespace McKayCarScan
{
    // Lo que dice el principio de un archivo de lectura (los renglones «# |»)
    public class LecturaGuardada
    {
        public string Ruta = "", Auto = "", Km = "", Resultado = "", Motor = "", Usa = "", Nota = "", Estado = "", Version = "", Completa = "";
        public DateTime Fecha; public long Tam; public bool EsVirtual, Reconocido, Revisada;
        public string Nombre { get { return Path.GetFileName(Ruta); } }
        public bool EsCompleta { get { return Completa.Length > 0; } }
        public string FechaTexto { get { return Fecha.ToString("dd/MM/yyyy HH:mm"); } }
    }

    public static class Lecturas
    {
        public static string Carpeta = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "McKay CarScan", "Lecturas");
        // Para decir dónde está sin la ruta entera
        public static string Donde { get { return "Documentos, McKay CarScan, Lecturas"; } }

        // «2026-12-26 11.03 Peugeot 208 2016.txt»: ordenadas por fecha, y se sabe de qué auto es sin abrirla
        public static string NombrePara(string auto, DateTime f, bool esVirtual)
        {
            var sb = new StringBuilder(); foreach (char c in auto ?? "") sb.Append(char.IsLetterOrDigit(c) || c == '-' || c == '.' ? c : ' ');
            string a = sb.ToString(); while (a.IndexOf("  ", StringComparison.Ordinal) >= 0) a = a.Replace("  ", " "); a = a.Trim(' ', '.');
            return f.ToString("yyyy-MM-dd HH.mm", CultureInfo.InvariantCulture) + " " + (a.Length > 0 ? a : "auto sin reconocer") + (esVirtual ? " - AUTO VIRTUAL" : "") + ".txt";
        }
        // La ruta para guardarla. Si ya hay una con ese nombre y no es la misma lectura, no la pisa
        public static string RutaPara(string carpeta, string nombre, string laMisma)
        {
            string r = Path.Combine(carpeta, nombre), b = Path.GetFileNameWithoutExtension(nombre);
            for (int i = 2; File.Exists(r) && !string.Equals(r, laMisma, StringComparison.OrdinalIgnoreCase); i++) r = Path.Combine(carpeta, b + " (" + i + ").txt");
            return r;
        }

        static string Despues(string l, string que) { return l.StartsWith(que, StringComparison.Ordinal) ? l.Substring(que.Length).Trim() : null; }
        // null si no es una lectura de la app
        public static LecturaGuardada Leer(string ruta)
        {
            var x = new LecturaGuardada { Ruta = ruta };
            try
            {
                var fi = new FileInfo(ruta); x.Tam = fi.Length; x.Fecha = fi.LastWriteTime;
                using (var f = new StreamReader(new FileStream(ruta, FileMode.Open, FileAccess.Read, FileShare.ReadWrite), Encoding.UTF8))
                {
                    if (f.ReadLine() != Registrador.Encabezado) return null;
                    string l; bool conFecha = false;
                    for (int i = 0; i < 400 && (l = f.ReadLine()) != null; i++)
                    {
                        string v;
                        if ((v = Despues(l, "# Versión de la app:")) != null) { x.Version = v.Split(' ')[0]; continue; }
                        if (l.StartsWith(Registrador.MarcaConexion, StringComparison.Ordinal))
                        {
                            if (l.IndexOf("=== SIMULADA", StringComparison.Ordinal) > 0) x.EsVirtual = true;
                            DateTime c; var p = l.Split(new[] { " · " }, StringSplitOptions.None); if (!conFecha && p.Length > 1 && DateTime.TryParseExact(p[1].Trim(), "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out c)) x.Fecha = c;
                            break;
                        }
                        v = Despues(l, "# |"); if (v == null) continue;
                        string w;
                        if ((w = Despues(v, "Fecha:")) != null) { if (w.IndexOf("AUTO VIRTUAL", StringComparison.Ordinal) >= 0) x.EsVirtual = true; DateTime d; if (w.Length >= 16 && DateTime.TryParseExact(w.Substring(0, 16), "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out d)) { x.Fecha = d; conFecha = true; } x.Revisada = true; }
                        else if ((w = Despues(v, "Auto:")) != null) { const string s = "(modelo sin reconocer)"; x.Reconocido = w.IndexOf(s, StringComparison.Ordinal) < 0; x.Auto = w.Replace(s, "").Trim(); }
                        else if ((w = Despues(v, "Km del tablero (los anota la persona):")) != null) x.Km = w == "no los anotó" ? "" : w;
                        else if ((w = Despues(v, "Usa (lo dice la persona):")) != null) x.Usa = w == "no lo dijo" ? "" : w;
                        else if ((w = Despues(v, "Motor al leer:")) != null) x.Motor = w;
                        else if ((w = Despues(v, "Nota de la persona:")) != null) x.Nota = w == "ninguna" ? "" : w;
                        else if ((w = Despues(v, "Resultado:")) != null) x.Resultado = w.Split(new[] { " · Lectura:" }, StringSplitOptions.None)[0];
                        else if ((w = Despues(v, "LECTURA COMPLETA:")) != null) x.Completa = w.Split(new[] { " · " }, StringSplitOptions.None)[0];
                    }
                }
                return x;
            }
            catch (IOException) { return null; }
            catch (UnauthorizedAccessException) { return null; }
        }

        public static List<LecturaGuardada> Todas()
        {
            var r = new List<LecturaGuardada>(); if (!Directory.Exists(Carpeta)) return r;
            foreach (var f in Directory.GetFiles(Carpeta, "*.txt")) { var x = Leer(f); if (x != null) r.Add(x); }
            r.Sort(delegate(LecturaGuardada a, LecturaGuardada b) { int c = b.Fecha.CompareTo(a.Fecha); return c != 0 ? c : string.CompareOrdinal(b.Nombre, a.Nombre); });
            return r;
        }

        static string Renglon(LecturaGuardada x)
        {
            return x.FechaTexto + " · " + (x.Auto.Length > 0 ? x.Auto : "auto sin reconocer") + (x.Reconocido || x.Auto.Length == 0 ? "" : " (modelo sin reconocer)") + " · " + (x.EsCompleta ? "lectura completa" : x.Revisada ? "solo la revisión" : "no se pudo leer")
                + " · km del tablero: " + (x.Km.Length > 0 ? x.Km : "no los anotó") + (x.Usa.Length > 0 ? " · usa " + x.Usa : "") + (x.Resultado.Length > 0 ? " · " + x.Resultado : "") + (x.Nota.Length > 0 ? " · nota: " + x.Nota : "") + " · " + x.Nombre;
        }

        // Todas en un solo archivo, para adjuntar. Las de autos virtuales no van: son de mentira. Devuelve la ruta
        public static string Juntar(string carpeta, out int cuantas)
        {
            var l = new List<LecturaGuardada>(); foreach (var x in Todas()) if (!x.EsVirtual) l.Add(x);
            cuantas = l.Count; if (l.Count == 0) throw new Exception("Todavía no hay lecturas de autos de verdad.");
            Directory.CreateDirectory(carpeta);
            string ruta = Path.Combine(carpeta, "Lecturas para pasar " + DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + ".zip"), prov = ruta + ".tmp";
            using (var fs = new FileStream(prov, FileMode.Create))
            using (var z = new ZipArchive(fs, ZipArchiveMode.Create))
            {
                var sb = new StringBuilder("McKay CarScan · " + l.Count + (l.Count == 1 ? " lectura" : " lecturas") + "\r\n\r\n"); foreach (var x in l) sb.Append(Renglon(x)).Append("\r\n");
                using (var w = new StreamWriter(z.CreateEntry("LISTA.txt").Open(), new UTF8Encoding(true))) w.Write(sb.ToString());
                foreach (var x in l) using (var s = z.CreateEntry(x.Nombre, CompressionLevel.Optimal).Open()) using (var f = new FileStream(x.Ruta, FileMode.Open, FileAccess.Read, FileShare.ReadWrite)) f.CopyTo(s);
            }
            if (File.Exists(ruta)) File.Delete(ruta);
            File.Move(prov, ruta); return ruta;
        }

        // Solo borra lecturas que están en la carpeta
        public static bool Borrar(string nombre)
        {
            string r = Path.Combine(Carpeta, Path.GetFileName(nombre ?? "")); if (!File.Exists(r) || Leer(r) == null) return false;
            File.Delete(r); return true;
        }

        // La primera vez: copia las que habían quedado sueltas en el Escritorio y las del Historial. Los originales no se tocan
        public static int Traer(string escritorio)
        {
            var de = new List<string>(); var ya = new List<string>();
            foreach (var x in Todas()) ya.Add(Clave(x));
            try { if (Directory.Exists(escritorio)) de.AddRange(Directory.GetFiles(escritorio, "McKay-CarScan lectura *.txt")); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            foreach (var e in Historial.Leer()) if (e.HayLectura && !e.EsVirtual) de.Add(e.Lectura);
            var mejores = new Dictionary<string, LecturaGuardada>();
            foreach (var f in de)
            {
                var x = Leer(f); if (x == null || x.EsVirtual) continue; string k = Clave(x); if (ya.Contains(k)) continue;
                LecturaGuardada o; if (!mejores.TryGetValue(k, out o) || (x.EsCompleta && !o.EsCompleta) || (x.EsCompleta == o.EsCompleta && x.Tam > o.Tam)) mejores[k] = x;
            }
            if (mejores.Count == 0) return 0;
            Directory.CreateDirectory(Carpeta);
            foreach (var x in mejores.Values) File.Copy(x.Ruta, RutaPara(Carpeta, NombrePara(x.Auto, x.Fecha, false), ""), false);
            return mejores.Count;
        }
        static string Clave(LecturaGuardada x) { return x.Fecha.ToString("yyyyMMddHHmm", CultureInfo.InvariantCulture) + "|" + x.Auto; }
    }
}

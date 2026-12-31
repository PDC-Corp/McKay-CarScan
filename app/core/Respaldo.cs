// MCKAY CARSCAN - Copia de seguridad: todo lo que la app guarda, en un solo archivo, y recuperarlo en esta computadora o en otra
// Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE).
//
// Lo guardado está en dos lugares: Documentos\McKay CarScan (Memoria, Autos virtuales, Lecturas, Puente) y AppData\Local\McKayCarScan (el Historial, los km y los autos que se confirmaron).
// Con copiar Documentos a mano se pierde el Historial. Y las huellas de los chasis se hacen con una clave de esta computadora: sin ella, en otra, el mismo auto parecería otro.
// Recuperar suma lo que falta. No borra ni pisa nada de lo que ya hay.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace McKayCarScan
{
    public class CopiaDeTodo
    {
        public string Archivo = "", Mal = "", Version = ""; public DateTime Fecha; public int Archivos, Autos, Lecturas, Veces, Informes, Nuevos, YaEstaban; public long Tam;
        public readonly List<string> Afuera = new List<string>();      // los que no se pudieron leer
        static string N(int n, string uno, string varios) { return n == 1 ? "1 " + uno : n + " " + varios; }
        // «2 autos copiados, 13 lecturas y 12 informes del Historial»
        public string Trae
        {
            get
            {
                var l = new List<string>(); if (Autos > 0) l.Add(N(Autos, "auto copiado", "autos copiados")); if (Lecturas > 0) l.Add(N(Lecturas, "lectura", "lecturas")); if (Veces > 0) l.Add(N(Veces, "vez en la Memoria", "veces en la Memoria")); if (Informes > 0) l.Add(N(Informes, "informe del Historial", "informes del Historial"));
                return l.Count == 0 ? "todavía no hay nada guardado" : l.Count == 1 ? l[0] : string.Join(", ", l.GetRange(0, l.Count - 1).ToArray()) + " y " + l[l.Count - 1];
            }
        }
        public string TamTexto { get { return Tam < 1048576 ? Math.Max(1, Tam / 1024) + " KB" : (Tam / 1048576.0).ToString("0.0", new CultureInfo("es-AR")) + " MB"; } }
    }

    public static class Respaldo
    {
        const string Acta = "copia.txt", Formato = "McKay CarScan, copia de todo, formato 1", NoEs = "Ese archivo no es una copia de McKay CarScan, o está dañado. No se tocó nada.";
        const long MaxTotal = 4L * 1024 * 1024 * 1024; static readonly CultureInfo Inv = CultureInfo.InvariantCulture; static readonly UTF8Encoding Utf = new UTF8Encoding(true), SinMarca = new UTF8Encoding(false);
        static string[][] Carpetas { get { return new[] { new[] { "Memoria", Memoria.Carpeta }, new[] { "Autos virtuales", AutosCopiados.Carpeta }, new[] { "Lecturas", McKayCarScan.Lecturas.Carpeta }, new[] { "Puente/hechos", Path.Combine(BuzonPuente.Carpeta, "hechos") }, new[] { "Historial", Historial.Carpeta }, new[] { "Registros", Sesion.CarpetaCopias } }; } }
        static string[][] Sueltos { get { return new[] { new[] { "Datos/autos.tsv", Modelos.ArchivoElegidos }, new[] { "Datos/km.tsv", MemoriaKm.Archivo }, new[] { "Datos/huella.key", AutosCopiados.ArchivoClave } }; } }

        static List<string[]> Que()
        {
            var r = new List<string[]>();
            foreach (var c in Carpetas) if (Directory.Exists(c[1])) foreach (var f in Directory.GetFiles(c[1], "*", SearchOption.AllDirectories))
            {
                string x = Path.GetExtension(f).ToLowerInvariant(); if (x == ".tmp" || x == ".zip") continue; r.Add(new[] { c[0] + "/" + f.Substring(c[1].TrimEnd('\\', '/').Length + 1).Replace('\\', '/'), f });
            }
            foreach (var s in Sueltos) if (File.Exists(s[1])) r.Add(s); return r;
        }
        static void Contar(CopiaDeTodo r, string n)
        {
            var p = n.Split('/'); if (p[0] == "Autos virtuales" && p.Length == 3 && p[2] == "auto.txt") r.Autos++; else if (p[0] == "Lecturas" && n.EndsWith(".txt", StringComparison.OrdinalIgnoreCase)) r.Lecturas++;
            else if (p[0] == "Memoria" && p.Length == 4 && p[3] == "vez.txt") r.Veces++; else if (p[0] == "Historial" && n.EndsWith(".html", StringComparison.OrdinalIgnoreCase)) r.Informes++;
        }
        static ZipArchive Abrir(string f) { var s = new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.Read); try { return new ZipArchive(s, ZipArchiveMode.Read, false, Encoding.UTF8); } catch { s.Dispose(); throw; } }
        static byte[] Leer(string f) { using (var s = new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)) return Todo(s); }
        static byte[] Todo(Stream s) { using (var m = new MemoryStream()) { s.CopyTo(m); return m.ToArray(); } }
        static string Marca(byte[] b) { using (var h = SHA256.Create()) return BitConverter.ToString(h.ComputeHash(b)); }

        // Lo que se guardaría ahora
        public static CopiaDeTodo Hay() { var r = new CopiaDeTodo(); foreach (var x in Que()) { r.Archivos++; Contar(r, x[0]); } return r; }

        public static Tarea Guardar(string destino)
        {
            return Tarea.Iniciar(delegate(Tarea t)
            {
                Energia.NoSuspender(); var r = new CopiaDeTodo { Archivo = destino, Fecha = DateTime.Now, Version = Registrador.Version }; string prov = destino + ".tmp"; var marcas = new Dictionary<string, string>();
                try
                {
                    var l = Que(); int n = 0;
                    using (var fs = new FileStream(prov, FileMode.Create, FileAccess.Write)) using (var z = new ZipArchive(fs, ZipArchiveMode.Create, false, Encoding.UTF8))
                    {
                        foreach (var x in l)
                        {
                            t.Avisar("Guardando (" + (n + 1) + " de " + l.Count + ")...", n++ * 70 / l.Count); byte[] b;
                            try { b = Leer(x[1]); } catch (IOException) { r.Afuera.Add(x[0]); continue; } catch (UnauthorizedAccessException) { r.Afuera.Add(x[0]); continue; }
                            var e = z.CreateEntry(x[0], CompressionLevel.Optimal); var f = File.GetLastWriteTime(x[1]); if (f.Year >= 1980 && f.Year < 2107) e.LastWriteTime = f; using (var o = e.Open()) o.Write(b, 0, b.Length);
                            marcas[x[0]] = Marca(b); r.Archivos++; Contar(r, x[0]);
                        }
                        using (var w = new StreamWriter(z.CreateEntry(Acta).Open(), Utf)) w.Write("formato: " + Formato + "\r\nfecha: " + r.Fecha.ToString("yyyy-MM-dd HH:mm:ss", Inv) + "\r\nversión de la app: " + r.Version + "\r\narchivos: " + r.Archivos + "\r\n\r\nPara usarla: McKay CarScan, Ajustes, «Recuperar una copia». Lleva patentes y chasis enteros: no la subas a ningún lado público.\r\n");
                    }
                    // Una copia que no se puede leer no sirve: se la abre y se compara archivo por archivo
                    n = 0; using (var z = Abrir(prov)) foreach (var e in z.Entries)
                    {
                        if (e.FullName == Acta) continue; t.Avisar("Comprobando que quedó bien (" + (n + 1) + " de " + marcas.Count + ")...", 70 + n++ * 30 / Math.Max(1, marcas.Count)); string m; using (var s = e.Open()) if (!marcas.TryGetValue(e.FullName, out m) || m != Marca(Todo(s))) throw new Exception("La copia quedó mal grabada. Probá en otro lugar.");
                    }
                    if (n != marcas.Count) throw new Exception("La copia quedó incompleta. Probá en otro lugar."); if (File.Exists(destino)) File.Delete(destino); File.Move(prov, destino); r.Tam = new FileInfo(destino).Length; return r;
                }
                catch (UnauthorizedAccessException) { throw new Exception("Windows no deja guardar en ese lugar. Elegí otro."); }
                finally { try { if (File.Exists(prov)) File.Delete(prov); } catch (IOException) { } catch (UnauthorizedAccessException) { } }
            });
        }

        // Solo nombres que la app guarda. Nada que salga de sus carpetas
        static bool Sirve(string n)
        {
            if (n.Length == 0 || n.Length > 240 || n.IndexOfAny(new[] { '\\', ':', '*', '?', '"', '<', '>', '|' }) >= 0 || !Array.Exists(new[] { ".txt", ".tsv", ".html", ".csv", ".key" }, delegate(string x) { return n.EndsWith(x, StringComparison.OrdinalIgnoreCase); })) return false;
            foreach (var p in n.Split('/')) { if (p.Length == 0 || p == "." || p == ".." || p.EndsWith(".", StringComparison.Ordinal) || p.EndsWith(" ", StringComparison.Ordinal)) return false; foreach (char c in p) if (c < 32) return false; }
            foreach (var c in Carpetas) if (n.StartsWith(c[0] + "/", StringComparison.Ordinal)) return true; foreach (var s in Sueltos) if (n == s[0]) return true; return false;
        }
        // Qué trae ese archivo. No toca nada
        public static CopiaDeTodo Mirar(string zip)
        {
            var r = new CopiaDeTodo { Archivo = zip };
            try
            {
                using (var z = Abrir(zip))
                {
                    var a = z.GetEntry(Acta); if (a == null || a.Length > 100000) { r.Mal = NoEs; return r; } var d = new Dictionary<string, string>();
                    using (var s = new StreamReader(a.Open(), Encoding.UTF8)) { string l; while ((l = s.ReadLine()) != null) { int p = l.IndexOf(": ", StringComparison.Ordinal); if (p > 0 && !d.ContainsKey(l.Substring(0, p))) d[l.Substring(0, p)] = l.Substring(p + 2).Trim(); } }
                    string f; if (!d.TryGetValue("formato", out f) || !f.StartsWith("McKay CarScan, copia de todo", StringComparison.Ordinal)) { r.Mal = NoEs; return r; } if (f != Formato) { r.Mal = "Esa copia es de una versión más nueva de la app. Actualizá la app y probá de nuevo."; return r; }
                    if (d.TryGetValue("fecha", out f)) DateTime.TryParseExact(f, "yyyy-MM-dd HH:mm:ss", Inv, DateTimeStyles.None, out r.Fecha); d.TryGetValue("versión de la app", out r.Version);
                    foreach (var e in z.Entries) { if (e.FullName == Acta) continue; if (!Sirve(e.FullName)) { r.Mal = NoEs; return r; } r.Archivos++; r.Tam += e.Length; Contar(r, e.FullName); } if (r.Tam > MaxTotal) r.Mal = NoEs;
                }
            }
            catch (InvalidDataException) { r.Mal = NoEs; } catch (IOException) { r.Mal = "No se pudo abrir ese archivo."; } catch (UnauthorizedAccessException) { r.Mal = "Windows no deja abrir ese archivo."; }
            return r;
        }

        public static Tarea Recuperar(string zip)
        {
            return Tarea.Iniciar(delegate(Tarea t)
            {
                Energia.NoSuspender(); var r = Mirar(zip); if (r.Mal.Length > 0) throw new Exception(r.Mal); string tmp = Path.Combine(Path.GetTempPath(), "McKayCarScan-recuperar-" + Guid.NewGuid().ToString("N"));
                try
                {
                    // Primero se abre entera, aparte: si está dañada, no se tocó nada
                    int n = 0; try { using (var z = Abrir(zip)) foreach (var e in z.Entries)
                    {
                        if (e.FullName == Acta) continue; t.Avisar("Abriendo la copia (" + (n + 1) + " de " + r.Archivos + ")...", n++ * 50 / Math.Max(1, r.Archivos)); string f = Path.Combine(tmp, e.FullName.Replace('/', '\\')); Directory.CreateDirectory(Path.GetDirectoryName(f));
                        using (var s = e.Open()) File.WriteAllBytes(f, Todo(s)); File.SetLastWriteTime(f, e.LastWriteTime.DateTime);
                    } }
                    catch (InvalidDataException) { throw new Exception(NoEs); }
                    t.Avisar("Sumando lo que falta...", 55);
                    lock (Memoria.Traba)
                    {
                        Clave(tmp); var mudadas = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                        SumarAutos(Path.Combine(tmp, "Autos virtuales"), AutosCopiados.Carpeta, r, mudadas, null); t.Avisar("Sumando lo que falta...", 65);
                        SumarAutos(Path.Combine(tmp, "Memoria"), Memoria.Carpeta, r, null, mudadas); t.Avisar("Sumando lo que falta...", 80);
                        SumarLecturas(Path.Combine(tmp, "Lecturas"), r); Sumar(Path.Combine(tmp, "Puente\\hechos"), Path.Combine(BuzonPuente.Carpeta, "hechos"), r); Sumar(Path.Combine(tmp, "Registros"), Sesion.CarpetaCopias, r); t.Avisar("Sumando lo que falta...", 90);
                        string h = Path.Combine(tmp, "Historial"); Renglones(Path.Combine(h, "historial.tsv"), Path.Combine(Historial.Carpeta, "historial.tsv"), 8, r); Renglones(Path.Combine(h, "mismo-auto.tsv"), Path.Combine(Historial.Carpeta, "mismo-auto.tsv"), -1, r); Sumar(h, Historial.Carpeta, r);
                        Renglones(Path.Combine(tmp, "Datos\\autos.tsv"), Modelos.ArchivoElegidos, 0, r); Renglones(Path.Combine(tmp, "Datos\\km.tsv"), MemoriaKm.Archivo, 0, r); Memoria.Vuelta++;
                    }
                    Memoria.Indice(); return r;
                }
                catch (UnauthorizedAccessException) { throw new Exception("Windows no dejó escribir en las carpetas de la app. Lo que ya se sumó quedó; probá de nuevo."); }
                finally { try { if (Directory.Exists(tmp)) Directory.Delete(tmp, true); } catch (IOException) { } catch (UnauthorizedAccessException) { } }
            });
        }

        // La clave de las huellas. Si esta computadora no tenía, queda la de la copia. Si tenía otra, las huellas que vienen se hacen de nuevo con la de acá: los chasis enteros están en el Historial
        static void Clave(string tmp)
        {
            string f = Path.Combine(tmp, "Datos\\huella.key"); if (!File.Exists(f)) return; byte[] otra, esta; try { otra = Convert.FromBase64String(File.ReadAllText(f).Trim()); } catch (FormatException) { return; }
            if (!File.Exists(AutosCopiados.ArchivoClave)) { Directory.CreateDirectory(Path.GetDirectoryName(AutosCopiados.ArchivoClave)); File.Copy(f, AutosCopiados.ArchivoClave); return; }
            try { esta = Convert.FromBase64String(File.ReadAllText(AutosCopiados.ArchivoClave).Trim()); } catch (FormatException) { return; } if (Convert.ToBase64String(otra) == Convert.ToBase64String(esta)) return;
            var pasa = new Dictionary<string, string>(); Action<string> sumar = delegate(string que) { pasa[AutosCopiados.HuellaCon(otra, que)] = AutosCopiados.HuellaCon(esta, que); };
            foreach (var x in new[] { new[] { "Historial\\historial.tsv", "2", "1" }, new[] { "Datos\\km.tsv", "1", "2" }, new[] { "Datos\\autos.tsv", "0", "0" } })
            {
                string h = Path.Combine(tmp, x[0]); if (!File.Exists(h)) continue; int v = int.Parse(x[1]), p = int.Parse(x[2]);
                foreach (var l in File.ReadAllLines(h, Encoding.UTF8))
                {
                    var c = l.Split('\t'); if (v < c.Length && c[v].Length == 17) sumar(c[v].ToUpperInvariant()); if (p >= c.Length || (p == v && !c[p].StartsWith("P:", StringComparison.Ordinal))) continue;
                    string pat = Regex.Replace((p == v ? c[p].Substring(2) : c[p]).ToUpperInvariant(), "[^A-Z0-9]", ""); if (pat.Length >= 6) sumar("patente " + pat);
                }
            }
            foreach (var raiz in new[] { "Memoria", "Autos virtuales" }) if (Directory.Exists(Path.Combine(tmp, raiz))) foreach (var a in Directory.GetFiles(Path.Combine(tmp, raiz), "auto.txt", SearchOption.AllDirectories))
            {
                // La que no se puede hacer de nuevo se saca: así la app pregunta si es el mismo, en vez de decir que es otro
                var s = new StringBuilder(); foreach (var l in File.ReadAllLines(a, Encoding.UTF8)) { int p = l.IndexOf(": ", StringComparison.Ordinal); string k = p < 0 ? l : l.Substring(0, p), n; if (!k.StartsWith("huella", StringComparison.Ordinal)) s.Append(l); else s.Append(k).Append(": ").Append(p > 0 && pasa.TryGetValue(l.Substring(p + 2).Trim(), out n) ? n : ""); s.Append("\r\n"); }
                File.WriteAllText(a, s.ToString(), Utf);
            }
        }

        // Los archivos que faltan. Los que están quedan como están
        static void Sumar(string de, string a, CopiaDeTodo r)
        {
            if (!Directory.Exists(de)) return;
            foreach (var f in Directory.GetFiles(de, "*", SearchOption.AllDirectories)) { string d = Path.Combine(a, f.Substring(de.Length + 1)); if (File.Exists(d)) { r.YaEstaban++; continue; } Directory.CreateDirectory(Path.GetDirectoryName(d)); File.Copy(f, d); r.Nuevos++; }
        }
        // columna: la que dice que dos renglones son de lo mismo; -1, el renglón entero. Lo de esta computadora vale más
        static void Renglones(string de, string a, int columna, CopiaDeTodo r)
        {
            if (!File.Exists(de)) return; if (!File.Exists(a)) { Directory.CreateDirectory(Path.GetDirectoryName(a)); File.Copy(de, a); File.Delete(de); r.Nuevos++; return; }
            Func<string, string> clave = delegate(string l) { var c = l.Split('\t'); return columna >= 0 && columna < c.Length ? c[columna] : l; }; var hay = new HashSet<string>(StringComparer.OrdinalIgnoreCase); foreach (var l in File.ReadAllLines(a, Encoding.UTF8)) hay.Add(clave(l));
            var s = new StringBuilder(); int n = 0; foreach (var l in File.ReadAllLines(de, Encoding.UTF8)) if (l.Trim().Length > 0 && !hay.Contains(clave(l))) { s.Append(l).Append("\r\n"); n++; }
            if (n > 0) { byte[] b = Leer(a); File.AppendAllText(a, (b.Length > 0 && b[b.Length - 1] != 10 ? "\r\n" : "") + s, SinMarca); r.Nuevos += n; } File.Delete(de);
        }
        static void SumarLecturas(string de, CopiaDeTodo r)
        {
            if (!Directory.Exists(de)) return; string a = McKayCarScan.Lecturas.Carpeta; var hay = new HashSet<string>(); if (Directory.Exists(a)) foreach (var f in Directory.GetFiles(a, "*.txt")) hay.Add(Marca(Leer(f))); Directory.CreateDirectory(a);
            foreach (var f in Directory.GetFiles(de)) if (hay.Contains(Marca(Leer(f)))) r.YaEstaban++; else { File.Copy(f, McKayCarScan.Lecturas.RutaPara(a, Path.GetFileName(f), "")); r.Nuevos++; }
        }

        // ---- Una carpeta por auto y adentro una por vez: la misma vez puede estar acá con otro nombre, y dos autos distintos pueden llamarse igual -------------------------
        static Dictionary<string, string> Claves(string carpeta, string archivo) { return AutosCopiados.LeerClaves(Path.Combine(carpeta, archivo)) ?? new Dictionary<string, string>(); }
        static string Con(Dictionary<string, string> d, string k) { foreach (var x in d) if (x.Key.StartsWith(k, StringComparison.Ordinal) && !(k == "huella" && x.Key != "huella") && x.Value.Length > 0) return x.Value; return ""; }
        static bool Choca(string a, string b) { var x = Claves(a, "auto.txt"); var y = Claves(b, "auto.txt"); foreach (var k in new[] { "huella", "chasis", "huella de la patente" }) { string p = Con(x, k), q = Con(y, k); if (p.Length > 0 && q.Length > 0) return p != q; } return false; }
        static bool Coincide(string a, string b) { var x = Claves(a, "auto.txt"); var y = Claves(b, "auto.txt"); foreach (var k in new[] { "huella", "huella de la patente" }) { string p = Con(x, k); if (p.Length > 0 && p == Con(y, k)) return true; } return false; }
        // Las marcas de las lecturas de esa vez. Sin lecturas, las de lo que se charló o se preguntó
        static List<string> Marcas(string vez)
        {
            var r = new List<string>(); foreach (var f in Directory.GetFiles(vez, "lectura*.txt")) r.Add(Marca(Leer(f))); if (r.Count == 0) foreach (var f in Directory.GetFiles(vez, "*", SearchOption.AllDirectories)) { string n = Path.GetFileName(f); if (n != "vez.txt" && n != "informe.txt" && n != "acta.txt") r.Add(Marca(Leer(f))); } return r;
        }
        static void SumarAutos(string de, string a, CopiaDeTodo r, Dictionary<string, string> mudadas, Dictionary<string, string> copias)
        {
            if (!Directory.Exists(de)) return; Directory.CreateDirectory(a); var donde = new Dictionary<string, string>();
            foreach (var x in Directory.GetDirectories(a)) foreach (var v in Directory.GetDirectories(x)) foreach (var m in Marcas(v)) donde[m] = v;
            foreach (var x in Directory.GetDirectories(de))
            {
                string casa = "", n = Path.GetFileName(x); var falta = new List<string>();
                foreach (var v in Directory.GetDirectories(x))
                {
                    string ya = null, q; foreach (var m in Marcas(v)) if (donde.TryGetValue(m, out q)) { ya = q; break; } if (ya == null) { falta.Add(v); continue; }
                    Completar(v, ya, r); if (casa.Length == 0) casa = Path.GetDirectoryName(ya); if (mudadas != null) mudadas[n + "\\" + Path.GetFileName(v)] = Path.GetFileName(Path.GetDirectoryName(ya)) + "\\" + Path.GetFileName(ya);
                }
                if (falta.Count == 0 && casa.Length > 0) continue;
                // Sin ninguna vez en común: la carpeta del mismo auto, si se sabe cuál es; si no, una con ese nombre que no lo contradiga y esté vacía, o una nueva
                if (casa.Length == 0) foreach (var y in Directory.GetDirectories(a)) if (Coincide(x, y)) { casa = y; break; }
                if (casa.Length == 0) { bool suelta = !File.Exists(Path.Combine(x, "auto.txt")); casa = Path.Combine(a, n); for (int i = 2; Directory.Exists(casa) && !suelta && (Choca(x, casa) || Directory.GetDirectories(casa).Length > 0); i++) casa = Path.Combine(a, n + " " + i); }
                Directory.CreateDirectory(casa); foreach (var f in Directory.GetFiles(x)) { string d = Path.Combine(casa, Path.GetFileName(f)); if (File.Exists(d)) r.YaEstaban++; else { File.Copy(f, d); r.Nuevos++; } }
                foreach (var v in falta)
                {
                    string b = Path.Combine(casa, Path.GetFileName(v)), d = b; for (int i = 2; Directory.Exists(d); i++) d = b + " (" + i + ")"; Sumar(v, d, r); if (mudadas != null) mudadas[n + "\\" + Path.GetFileName(v)] = Path.GetFileName(casa) + "\\" + Path.GetFileName(d);
                    // La vez dice cuál es su copia: si esa quedó con otro nombre, se corrige
                    string c; var z = copias == null ? null : Memoria.Leer(d); if (z != null && z["copia"].StartsWith("Autos virtuales\\", StringComparison.Ordinal) && copias.TryGetValue(z["copia"].Substring(16), out c) && "Autos virtuales\\" + c != z["copia"]) { z["copia"] = "Autos virtuales\\" + c; Memoria.Guardar(z); }
                }
            }
        }
        // Es la misma vez: se suman los archivos que faltan, y lo que había anotado la persona si acá no está
        static void Completar(string de, string a, CopiaDeTodo r)
        {
            int habia = r.Nuevos; Sumar(de, a, r); var x = Memoria.Leer(de); var y = Memoria.Leer(a); if (x == null || y == null) return; bool algo = false;
            foreach (var k in x.D) if ((k.Key.StartsWith("al final", StringComparison.Ordinal) || k.Key.StartsWith("charla ", StringComparison.Ordinal)) && y[k.Key].Length == 0) { y[k.Key] = k.Value; algo = true; }
            string p = Path.Combine(a, "preguntas al auto"); if (r.Nuevos > habia && Directory.Exists(p)) { string n = Directory.GetFiles(p, "*.txt").Length.ToString(Inv); if (y["preguntas al auto"] != n) { y["preguntas al auto"] = n; algo = true; } }
            if (algo) Memoria.Guardar(y);
        }
    }
}

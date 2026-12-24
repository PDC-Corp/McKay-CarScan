// MCKAY CARSCAN - Actualizar la app: buscar, bajar y comprobar la versión nueva.
// Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE).
// Solo mira las versiones publicadas en GitHub y solo cuando la persona toca el botón. No manda nada del auto ni de la persona.
// Acá no se toca la app instalada: se baja aparte y se comprueba. El cambio lo hace Instalar.ps1 con la app cerrada.

using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace McKayCarScan
{
    public class VersionNueva
    {
        public string Numero = "", Zip = "", Sha256 = "";
        public long Tamano;
        public bool EsNueva;
        public List<string> Novedades = new List<string>();
        public string Pesa { get { return (Tamano / 1048576.0).ToString("0.#", new System.Globalization.CultureInfo("es-AR")) + " MB"; } }
    }

    public static class Actualizador
    {
        public const string Publicadas = "https://github.com/PDC-Corp/McKay-CarScan/releases/";
        public static string Base = Publicadas;      // las pruebas usan un servidor en la misma compu
        const string Raiz = "McKay CarScan/";
        const long TopeZip = 400L * 1048576, TopeSuelto = 1200L * 1048576;

        // --- Bajar -----------------------------------------------------------------------------------------------
        static bool Permitido(Uri u)
        {
            if (u.Scheme == "http") return u.Host == "127.0.0.1" && Base.StartsWith("http://127.0.0.1:", StringComparison.Ordinal);
            string h = u.Host.ToLowerInvariant();
            return u.Scheme == "https" && (h == "github.com" || h.EndsWith(".github.com", StringComparison.Ordinal) || h.EndsWith(".githubusercontent.com", StringComparison.Ordinal));
        }

        // GitHub pasa el pedido a otra dirección suya: cada salto se controla
        static HttpWebResponse Pedir(string url)
        {
            try { ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072; } catch (NotSupportedException) { }
            var u = new Uri(url);
            for (int salto = 0; salto < 8; salto++)
            {
                if (!Permitido(u)) throw new InvalidOperationException("La dirección no es de GitHub: " + u.Host + ". No bajé nada.");
                var p = (HttpWebRequest)WebRequest.Create(u);
                p.AllowAutoRedirect = false; p.UserAgent = "McKay-CarScan"; p.Timeout = 20000; p.ReadWriteTimeout = 30000;
                if (u.Host == "127.0.0.1") p.Proxy = null;
                var r = (HttpWebResponse)p.GetResponse();
                int c = (int)r.StatusCode;
                if (c >= 300 && c < 400) { string a = r.Headers["Location"]; r.Close(); if (string.IsNullOrEmpty(a)) break; u = new Uri(u, a); continue; }
                return r;
            }
            throw new InvalidOperationException("GitHub no contestó lo que esperaba. Probá más tarde.");
        }

        static string Traducir(WebException ex)
        {
            var r = ex.Response as HttpWebResponse;
            if (r != null) return (int)r.StatusCode == 404 ? "404" : "GitHub contestó con un error (" + (int)r.StatusCode + "). Probá más tarde.";
            return ex.Status == WebExceptionStatus.Timeout ? "GitHub tardó demasiado en contestar. Probá de nuevo." : "No pude entrar a GitHub. Fijate si hay internet y probá de nuevo.";
        }

        static VersionNueva Leer(string texto, string actual)
        {
            var v = new VersionNueva(); var ls = texto.Replace("\r", "").TrimStart('\uFEFF').Split('\n');
            if (ls[0] != "McKay CarScan") throw new InvalidOperationException("El aviso de versión nueva no se entiende. Probá más tarde.");
            foreach (var l in ls)
            {
                int i = l.IndexOf('\t'); if (i < 0) continue;
                string k = l.Substring(0, i), t = l.Substring(i + 1).Trim();
                if (k == "version") v.Numero = t; else if (k == "zip") v.Zip = t; else if (k == "sha256") v.Sha256 = t.ToLowerInvariant();
                else if (k == "tamano") long.TryParse(t, out v.Tamano); else if (k == "novedad" && v.Novedades.Count < 12) v.Novedades.Add(t.Length > 200 ? t.Substring(0, 200) : t);
            }
            if (!Regex.IsMatch(v.Numero, @"^\d{1,4}\.\d{1,4}\.\d{1,4}$") || !Regex.IsMatch(v.Zip, @"^[A-Za-z0-9._-]+\.zip$") || !Regex.IsMatch(v.Sha256, "^[0-9a-f]{64}$") || v.Tamano <= 0 || v.Tamano > TopeZip)
                throw new InvalidOperationException("El aviso de versión nueva vino incompleto. Probá más tarde.");
            v.EsNueva = new Version(v.Numero) > new Version(actual);
            return v;
        }

        // null: todavía no hay ninguna versión publicada
        public static Tarea Buscar(string actual)
        {
            return Tarea.Iniciar(delegate(Tarea t)
            {
                t.Avisar("Buscando en GitHub...", 0);
                try
                {
                    using (var r = Pedir(Base + "latest/download/actualizacion.txt")) using (var s = r.GetResponseStream()) using (var m = new MemoryStream())
                    {
                        var b = new byte[8192]; int n;
                        while ((n = s.Read(b, 0, b.Length)) > 0) { m.Write(b, 0, n); if (m.Length > 65536) throw new InvalidOperationException("El aviso de versión nueva no se entiende. Probá más tarde."); }
                        return Leer(Encoding.UTF8.GetString(m.ToArray()), actual);
                    }
                }
                catch (WebException ex) { string q = Traducir(ex); if (q == "404") return null; throw new InvalidOperationException(q); }
                catch (IOException) { throw new InvalidOperationException("Se cortó la conexión. Probá de nuevo."); }
            });
        }

        // Baja, comprueba y descomprime en «carpeta». Devuelve dónde quedó la versión nueva, lista para instalar
        public static Tarea Bajar(VersionNueva v, string carpeta)
        {
            return Tarea.Iniciar(delegate(Tarea t)
            {
                string zip = Path.Combine(carpeta, "nueva.zip"), nueva = Path.Combine(carpeta, "nueva");
                try
                {
                    if (Directory.Exists(nueva)) Directory.Delete(nueva, true);
                    Directory.CreateDirectory(carpeta);
                    t.Avisar("Bajando la versión " + v.Numero + "...", 1);
                    using (var r = Pedir(Base + "download/v" + v.Numero + "/" + v.Zip)) using (var s = r.GetResponseStream()) using (var f = File.Create(zip))
                    {
                        var b = new byte[81920]; int n; long van = 0;
                        while ((n = s.Read(b, 0, b.Length)) > 0)
                        {
                            if (t.Cancelada) throw new InvalidOperationException("Cancelado.");
                            van += n; if (van > v.Tamano) throw new InvalidOperationException("La descarga no es la que tenía que ser. No cambié nada.");
                            f.Write(b, 0, n); t.Avisar("Bajando la versión " + v.Numero + "...", (int)(van * 85 / v.Tamano));
                        }
                        if (van != v.Tamano) throw new InvalidOperationException("La descarga se cortó. No cambié nada: probá de nuevo.");
                    }
                    t.Avisar("Comprobando que llegó entera...", 87);
                    if (Huella(zip) != v.Sha256) throw new InvalidOperationException("La descarga llegó dañada. No cambié nada: probá de nuevo.");
                    Descomprimir(zip, nueva);
                    t.Avisar("Comprobando que llegó entera...", 96);
                    string mal = Controlar(nueva, v.Numero);
                    if (mal.Length > 0) throw new InvalidOperationException("A la versión nueva le falta algo (" + mal + "). No cambié nada.");
                    File.Delete(zip);
                    t.Avisar("Lista para instalar.", 100);
                    return nueva;
                }
                catch (Exception ex)
                {
                    try { File.Delete(zip); if (Directory.Exists(nueva)) Directory.Delete(nueva, true); } catch { }
                    var w = ex as WebException;
                    if (w != null) { string q = Traducir(w); throw new InvalidOperationException(q == "404" ? "Esa versión ya no está en GitHub. Buscá de nuevo." : q); }
                    if (ex is InvalidOperationException) throw;
                    if (ex is InvalidDataException) throw new InvalidOperationException("La descarga llegó dañada. No cambié nada: probá de nuevo.");
                    throw new InvalidOperationException("No pude bajar la versión nueva: " + ex.Message + " No cambié nada.");
                }
            });
        }

        // --- Comprobar -------------------------------------------------------------------------------------------
        public static string Huella(string archivo)
        {
            using (var h = SHA256.Create()) using (var f = File.OpenRead(archivo)) return BitConverter.ToString(h.ComputeHash(f)).Replace("-", "").ToLowerInvariant();
        }

        static void Descomprimir(string zip, string destino)
        {
            string tope = Path.GetFullPath(destino).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar; long suelto = 0;
            using (var f = File.OpenRead(zip)) using (var z = new ZipArchive(f, ZipArchiveMode.Read))
                foreach (var e in z.Entries)
                {
                    string n = e.FullName.Replace('\\', '/');
                    if (n.EndsWith("/", StringComparison.Ordinal)) continue;
                    if (!n.StartsWith(Raiz, StringComparison.Ordinal) || !RutaBuena(n.Substring(Raiz.Length))) throw new InvalidDataException();
                    string a = Path.GetFullPath(Path.Combine(destino, n.Substring(Raiz.Length).Replace('/', Path.DirectorySeparatorChar)));
                    if (!a.StartsWith(tope, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException();
                    suelto += e.Length; if (suelto > TopeSuelto) throw new InvalidDataException();
                    Directory.CreateDirectory(Path.GetDirectoryName(a));
                    using (var s = e.Open()) using (var d = File.Create(a)) s.CopyTo(d);
                }
        }

        // Una ruta de adentro de la app: sin unidad, sin «..» y sin nada raro
        static bool RutaBuena(string r)
        {
            if (r.Length == 0 || r[0] == '/' || r.IndexOf(':') >= 0) return false;
            foreach (var p in r.Split('/')) if (p.Length == 0 || p == "." || p == ".." || p.EndsWith(" ", StringComparison.Ordinal) || p.EndsWith(".", StringComparison.Ordinal)) return false;
            return r.IndexOfAny(Path.GetInvalidPathChars()) < 0;
        }

        // archivos.txt: la huella y la ruta de cada archivo de la app. Devuelve "" si está todo
        public static string Controlar(string carpeta, string version)
        {
            string lista = Path.Combine(carpeta, "archivos.txt");
            if (!File.Exists(lista)) return "archivos.txt";
            var vistos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var l in File.ReadAllLines(lista, Encoding.UTF8))
            {
                var p = l.Split('\t'); if (p.Length != 2) continue;
                if (!RutaBuena(p[1])) return "una ruta rara";
                string a = Path.Combine(carpeta, p[1].Replace('/', Path.DirectorySeparatorChar));
                if (!File.Exists(a) || Huella(a) != p[0]) return p[1];
                vistos.Add(p[1]);
            }
            foreach (var x in new[] { "McKay CarScan.exe", "McKayCarScan.ps1", "Instalar.ps1", "version.txt", "ui/Ventana.xaml", "core/Obd.cs" }) if (!vistos.Contains(x)) return x;
            return File.ReadAllText(Path.Combine(carpeta, "version.txt")).Trim() == version ? "" : "version.txt";
        }

        // ¿Esta copia se puede actualizar sola? "" si sí; si no, por qué
        public static string PorQueNo(string app)
        {
            if (!File.Exists(Path.Combine(app, "archivos.txt"))) return "Esta copia no se puede actualizar sola. Bajá el .zip de la versión nueva y descomprimilo.";
            string p = Path.Combine(app, "prueba-de-escritura.tmp");
            try { File.WriteAllText(p, ""); File.Delete(p); return ""; }
            catch (Exception ex) { if (ex is UnauthorizedAccessException || ex is IOException) return "Windows no deja cambiar archivos en esta carpeta. Pasá la carpeta de la app a Documentos o al Escritorio y probá de nuevo."; throw; }
        }
    }
}

// MCKAY CARSCAN - Lo que se le pregunta al auto charlando con Claude se suma solo a su copia.
// Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE).
// Si es la misma conexión con la que se copió, la lectura de la copia sigue creciendo: es la misma grabación, más larga.
// Si es otro día, queda al lado, en «charla.txt»: suma lo que la copia no tenía a la lista de datos, y no a lo que se ve al abrir la copia, porque los km de ese día pueden ser otros.
// Nunca se pone en la copia de otro auto: tiene que ser el mismo chasis. En los archivos el chasis va tapado, como siempre.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace McKayCarScan
{
    public static class CharlaACopia
    {
        // Los renglones de la grabación, desde la primera conexión. Lo de arriba (cuándo se guardó, el resumen) cambia cada vez
        internal static readonly object Traba = new object();
        static int Desde(string[] l) { for (int i = 0; i < l.Length; i++) if (l[i].StartsWith(Registrador.MarcaConexion, StringComparison.Ordinal)) return i; return -1; }
        // ¿«larga» es la misma grabación que «corta», con algo más que se charló con Claude?
        internal static bool Sigue(string[] corta, string[] larga)
        {
            int a = Desde(corta), b = Desde(larga), n = corta.Length; if (a < 0 || b < 0) return false; while (n > a && corta[n - 1].Trim().Length == 0) n--;
            if (larga.Length - b <= n - a) return false; for (int i = 0; i < n - a; i++) if (corta[a + i] != larga[b + i]) return false;
            for (int i = b + n - a; i < larga.Length; i++) if (Cinta.EsDeCharla(larga[i])) return true; return false;
        }
        // Escribe al lado y después cambia el nombre: si se corta la luz, queda el de antes entero
        internal static void Cambiar(string ruta, Action<string> escribir)
        {
            string prov = ruta + ".tmp"; escribir(prov); if (File.Exists(ruta)) File.Replace(prov, ruta, null); else File.Move(prov, ruta);
        }

        // Lo que ya se había charlado antes de esta versión: la Memoria tiene la grabación entera y la copia se cortó al terminar de copiar. Devuelve cuántas copias completó
        public static int Traer(Func<bool> cortar)
        {
            int n = 0; List<Vez> veces = null;
            foreach (var a in AutosCopiados.Todos())
            {
                bool toco = false;
                foreach (var c in a.Copias) foreach (var f in c.Lecturas)
                {
                    if (cortar != null && cortar()) return n; if (veces == null) veces = Memoria.Todas(); string suya = Memoria.RutaCopia(c.Carpeta);
                    foreach (var v in veces)
                    {
                        string m = Path.Combine(v.Carpeta, "lectura.txt"); if (v["copia"] != suya || !File.Exists(m)) continue;
                        try
                        {
                            lock (Traba) { if (new FileInfo(m).Length <= new FileInfo(f).Length || !Sigue(File.ReadAllLines(f, Encoding.UTF8), File.ReadAllLines(m, Encoding.UTF8))) continue;
                            Cambiar(f, delegate(string p) { File.Copy(m, p, true); }); toco = true; n++; Momentos(c); c.Guardar(); }
                        }
                        catch (IOException) { } catch (UnauthorizedAccessException) { }
                    }
                }
                if (toco) try { AutosCopiados.EscribirResumen(AutosCopiados.Buscar(a.Id) ?? a); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            }
            return n;
        }
        internal static void Momentos(CopiaAuto c) { foreach (var g in c.Cintas) foreach (var x in g.Todo) if (x.Motor.Length > 0) c.Momentos = AutosCopiados.SumarMomento(c.Momentos, x.Motor); }

        // Cuántas preguntas contestó charlando que la copia no tenía
        public static int Sumadas(AutoCopiado a)
        {
            var de = new HashSet<string>(); var otras = new HashSet<string>();
            foreach (var c in a.Copias) { foreach (var g in c.Cintas) foreach (var x in g.Todo) if (x.Caso == Caso.Contesto && x.Contesta.Length > 0) (x.DeCharla ? de : otras).Add(x.Clave); foreach (var g in c.Charlas) foreach (var x in g.Todo) if (x.Caso == Caso.Contesto && x.Contesta.Length > 0 && x.DeCharla) de.Add(x.Clave); }
            de.ExceptWith(otras); return de.Count;
        }
        public static string Texto(AutoCopiado a) { int n = Sumadas(a); return n == 0 ? "" : n == 1 ? "1 dato más, de lo que se le preguntó charlando" : n.ToString("N0", new CultureInfo("es-AR")) + " datos más, de lo que se le preguntó charlando"; }
    }

    public partial class Sesion
    {
        string charlaRuta = ""; bool charlaFalta; DateTime charlaInicio, charlaResumen = DateTime.MinValue;
        // Después de cada tanda de preguntas. Es un agregado: si algo no se puede, la charla sigue igual y todo queda en la Memoria
        void CharlaALaCopia(bool fin)
        {
            if (fin && !charlaFalta) return; charlaFalta = !fin; var rv = Ultima; if (rv == null || Registrador.Vacio || Obd == null && !fin || Obd != null && Obd.EsRegistro) return;
            try
            {
                lock (CharlaACopia.Traba)
                {
                    AutoCopiado a = null; CopiaAuto c = null; string ruta = "";
                    bool seguro; var hay = AutosCopiados.Parecidos(rv, out seguro);
                    if (copiaRuta.Length > 0 && copiaInicio == Registrador.Inicio && File.Exists(copiaRuta))
                    {
                        // La misma conexión con la que se copió
                        string suya = Path.GetDirectoryName(copiaRuta); a = AutosCopiados.Buscar(Path.GetFileName(Path.GetDirectoryName(suya))); c = a == null ? null : a.Copias.Find(delegate(CopiaAuto x) { return string.Equals(x.Carpeta, suya, StringComparison.OrdinalIgnoreCase); }); ruta = copiaRuta;
                        if (seguro && hay.Count == 1 && a != null && hay[0].Id != a.Id || a != null && a.Prueba != rv.EsSimulado) return;
                    }
                    else if (seguro && hay.Count == 1 && hay[0].Ultima != null)
                    {
                        // Otro día, el mismo chasis
                        a = hay[0]; c = a.Ultima; if (charlaInicio != Registrador.Inicio || !string.Equals(Path.GetDirectoryName(charlaRuta), c.Carpeta, StringComparison.OrdinalIgnoreCase)) { int n = c.ArchivosDeCharla.Count; charlaRuta = Path.Combine(c.Carpeta, n == 0 ? "charla.txt" : "charla " + (n + 1) + ".txt"); charlaInicio = Registrador.Inicio; }
                        ruta = charlaRuta;
                    }
                    if (c == null) return; Registrador.Resumen = ResumenDe(rv, Completa, Escucha, Aprendido); CharlaACopia.Cambiar(ruta, delegate(string p) { Registrador.Copiar(p); });
                    if (!fin && (DateTime.UtcNow - charlaResumen).TotalSeconds < 60) return; charlaResumen = DateTime.UtcNow;      // las cuentas de cuánto se copió llevan un rato con una lectura larga
                    if (ruta == copiaRuta) { CharlaACopia.Momentos(c); c.Guardar(); } AutosCopiados.EscribirResumen(AutosCopiados.Buscar(a.Id) ?? a);
                }
            }
            catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
    }
}

// MCKAY CARSCAN - Imágenes de los autos: qué imagen le toca a cada modelo y dónde van los puntos de cada zona.
// Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE). Las imágenes tienen su propia licencia (ver ATRIBUCIONES.txt).
// Las imágenes están en app\datos\autos\*.jpg; las tablas, en app\datos\autos.tsv y app\datos\disenos.tsv.
// Las de carimageryapi.com (autos-ci\*.jpg, autos-ci.tsv y disenos-ci.tsv) van primero, pero solo si la imagen está: no se reparten con el código.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace McKayCarScan
{
    public class AutoImagen
    {
        public string Id = "", Etiqueta = "", Modelo = "", Autor = "", Licencia = "", Enlace = "", Archivo = "";
        public bool Aparte;      // de carimageryapi.com: por modelo y año, no se ofrece como forma
        // Qué auto es de verdad (cual-es.tsv): marca y modelo de la lista de la app, y los años de esa forma
        public string EsMarca = "", EsModelo = "", EsCarroceria = "", EsAnios = "", EsNota = "";
        public int EsDesde, EsHasta;
        public string AniosTexto { get { return EsHasta >= 2100 ? "Desde " + EsDesde : EsDesde == EsHasta ? EsDesde.ToString() : EsDesde + " a " + EsHasta; } }
        public Dictionary<string, Point> Puntos = new Dictionary<string, Point>();
        public override string ToString() { return Etiqueta; }
    }

    public static class Imagenes
    {
        static readonly List<AutoImagen> lista = new List<AutoImagen>();
        static readonly List<string[]> reglas = new List<string[]>();
        static readonly Dictionary<string, ImageSource> fotos = new Dictionary<string, ImageSource>();
        public static IList<AutoImagen> Todas { get { return lista; } }

        // Cuando no se sabe qué auto es: una silueta sin marca (dibujo propio), nunca la imagen de un auto de verdad. No sale en la galería
        public const string SinModelo = "sin-modelo";
        static AutoImagen silueta;

        public static void Cargar(string carpeta)
        {
            Historial.ImagenDe = delegate(Revision r) { return De(r.Auto, Resumen.Carroceria(r, r.Adaptador)); };
            lista.Clear(); reglas.Clear(); fotos.Clear(); chicas.Clear();
            // primero todas las imágenes: una regla de las aparte puede apuntar a una propia
            LeerImagenes(carpeta, "autos-ci", true); LeerImagenes(carpeta, "autos", false);
            foreach (var x in lista) if (x.Aparte) { LeerReglas(Path.Combine(carpeta, "disenos-ci.tsv")); break; }
            LeerReglas(Path.Combine(carpeta, "disenos.tsv"));
            string si = Path.Combine(carpeta, "autos", SinModelo + ".jpg"); var igual = Buscar("sedan-mediano");
            silueta = igual == null || !File.Exists(si) ? null : new AutoImagen { Id = SinModelo, Etiqueta = "Sin reconocer", Modelo = "Silueta", Autor = "PDC", Licencia = "GPL-3.0", Archivo = si, Puntos = igual.Puntos };
            string f = Path.Combine(carpeta, "cual-es.tsv");
            if (File.Exists(f))
                foreach (var l in File.ReadAllLines(f, Encoding.UTF8))
                {
                    var p = l.Split('\t');
                    var a = p.Length >= 6 && !l.StartsWith("#") ? Buscar(p[0]) : null;
                    if (a == null) continue;
                    a.EsMarca = p[1]; a.EsModelo = p[2]; a.EsCarroceria = p[3]; a.EsAnios = p[4]; a.EsNota = p[5];
                    var q = p[4].Replace("hoy", "2100").Split('-');
                    int.TryParse(q[0], out a.EsDesde); int.TryParse(q[q.Length - 1], out a.EsHasta);
                }
        }

        static void LeerImagenes(string carpeta, string cual, bool aparte)
        {
            string f = Path.Combine(carpeta, cual + ".tsv");
            if (File.Exists(f))
                foreach (var l in File.ReadAllLines(f, Encoding.UTF8))
                {
                    var p = l.Split('\t');
                    if (p.Length < 7 || l.StartsWith("#")) continue;
                    var a = new AutoImagen { Id = p[0], Etiqueta = p[1], Modelo = p[2], Autor = p[4], Licencia = p[5], Enlace = p[6], Aparte = aparte, Archivo = Path.Combine(carpeta, cual, p[0] + ".jpg") };
                    if (aparte && !File.Exists(a.Archivo)) continue;
                    foreach (var z in p[3].Split(' '))
                    {
                        var q = z.Split(':', ',');
                        double x, y;
                        if (q.Length == 3 && double.TryParse(q[1], NumberStyles.Float, CultureInfo.InvariantCulture, out x) && double.TryParse(q[2], NumberStyles.Float, CultureInfo.InvariantCulture, out y)) a.Puntos[q[0]] = new Point(x, y);
                    }
                    lista.Add(a);
                }
        }

        static void LeerReglas(string f)
        {
            if (File.Exists(f))
                foreach (var l in File.ReadAllLines(f, Encoding.UTF8))
                {
                    var p = l.Split('\t');
                    if (p.Length >= 5 && !l.StartsWith("#") && Buscar(p[4]) != null) reglas.Add(p);
                }
        }

        public static AutoImagen Buscar(string id)
        {
            foreach (var a in lista) if (a.Id == id) return a;
            return id == SinModelo && silueta != null ? silueta : null;
        }

        static bool AnioJusto(string anios, int anio)
        {
            if (anios == "*") return true;
            if (anios == "0") return anio <= 0;
            if (anio <= 0) return false;      // sin año no se elige una fila que depende del año
            var p = anios.Replace("hoy", "2100").Split('-');
            int a, b;
            return p.Length == 2 && int.TryParse(p[0], out a) && int.TryParse(p[1], out b) && anio >= a && anio <= b;
        }

        // Imagen para un modelo de la lista; si el modelo no está, "" 
        public static string DelModelo(string marca, string modelo, int anio, string carroceria)
        {
            foreach (var r in reglas)
                if (string.Equals(r[0], marca, StringComparison.OrdinalIgnoreCase) && string.Equals(r[1], modelo, StringComparison.OrdinalIgnoreCase)
                    && AnioJusto(r[2], anio) && (r[3] == "*" || r[3] == carroceria)) return r[4];
            return "";
        }

        // Imagen para una forma genérica (cuando no se sabe el modelo)
        public static string DeLaForma(string carroceria)
        {
            switch (carroceria)
            {
                case "pickup": return "pickup-mediana-doble";
                case "pickupchica": return "pickup-chica-doble";
                case "hatchback": return "auto5-chico";
                case "suv": return "suv-mediana";
                case "utilitario": return "utilitario-chico";
                default: return "sedan-mediano";
            }
        }

        // La que corresponde a esta revisión: la elegida a mano, la del modelo o la de la forma
        public static string De(AutoReconocido a, string carroceria)
        {
            if (a != null && a.Reconocido)
            {
                if (a.Forma.Length > 0 && Buscar(a.Forma) != null) return a.Forma;
                int anio; int.TryParse(a.Anio, out anio);
                string id = DelModelo(a.Marca, a.Modelo, anio, a.Carroceria);
                if (id.Length > 0) return id;
                return DeLaForma(carroceria);
            }
            return silueta != null ? SinModelo : DeLaForma(carroceria);
        }

        // Qué tanto se parece la imagen al auto: "exacto", "version" (mismo modelo, otra forma), "parecido" (otro modelo) o "" (no se sabe qué auto es)
        public static string Parecido(string id, string marca, string modelo, int anio, string carroceria)
        {
            var a = Buscar(id);
            if (a == null || string.IsNullOrEmpty(modelo)) return "";
            if (!string.Equals(a.EsMarca, marca, StringComparison.OrdinalIgnoreCase) || !string.Equals(a.EsModelo, modelo, StringComparison.OrdinalIgnoreCase)) return "parecido";
            bool baul = (a.EsCarroceria == "sedan" && carroceria == "hatchback") || (a.EsCarroceria == "hatchback" && carroceria == "sedan");
            if (baul || a.EsDesde < 1900 || (anio > 0 && (anio < a.EsDesde || anio > a.EsHasta))) return "version";
            return "exacto";
        }

        static readonly Dictionary<string, ImageSource> chicas = new Dictionary<string, ImageSource>();
        // Imagen chica para la galería (carpeta mini): las grandes, todas juntas, ocuparían demasiada memoria
        public static ImageSource Miniatura(string id)
        {
            ImageSource s;
            if (chicas.TryGetValue(id, out s)) return s;
            var a = Buscar(id);
            if (a == null) return null;
            string f = Path.Combine(Path.GetDirectoryName(a.Archivo), "mini", a.Id + ".jpg");
            s = Abrir(File.Exists(f) ? f : a.Archivo);
            if (s != null) chicas[id] = s;
            return s;
        }

        internal static ImageSource Abrir(string archivo)
        {
            if (!File.Exists(archivo)) return null;
            try
            {
                var b = new BitmapImage();
                b.BeginInit(); b.CacheOption = BitmapCacheOption.OnLoad; b.UriSource = new Uri(archivo); b.EndInit(); b.Freeze();
                return b;
            }
            catch (Exception) { return null; }    // imagen dañada: se usa el plano
        }

        public static ImageSource Foto(string id)
        {
            ImageSource s;
            if (fotos.TryGetValue(id, out s)) return s;
            var a = Buscar(id);
            if (a == null) return null;
            s = Abrir(a.Archivo);
            if (s == null) return null;
            fotos[id] = s;
            return s;
        }
    }
}

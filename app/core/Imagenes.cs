// MCKAY CARSCAN - Imágenes de los autos: qué imagen le toca a cada modelo y dónde van los puntos de cada zona.
// Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE). Las imágenes tienen su propia licencia (ver ATRIBUCIONES.txt).
// Las imágenes están en app\datos\autos\*.jpg; las tablas, en app\datos\autos.tsv y app\datos\disenos.tsv.
// Cada una tiene además su recorte (-m.png) y el auto por dentro (-d.jpg): ver Estudio.cs. Dónde va cada pieza por dentro: autos-dentro.tsv y autos-ci-dentro.tsv.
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
        public bool Oculta;      // propia que ahora muestra una de Carimagery (reemplazos-ci.tsv): sirve como forma, no sale en «Autos»
        // Qué auto es de verdad (cual-es.tsv): marca y modelo de la lista de la app, y los años de esa forma
        public string EsMarca = "", EsModelo = "", EsCarroceria = "", EsAnios = "", EsNota = "";
        public int EsDesde, EsHasta;
        public string AniosTexto { get { return EsAnios.StartsWith("~") ? "Alrededor de " + EsDesde : EsHasta >= 2100 ? "Desde " + EsDesde : EsDesde == EsHasta ? EsDesde.ToString() : EsDesde + " a " + EsHasta; } }
        public Dictionary<string, Point> Puntos = new Dictionary<string, Point>();
        public Dictionary<string, double[]> Lugares = new Dictionary<string, double[]>();      // por dentro: pieza -> x, y, ancho (fracción de la imagen)
        public override string ToString() { return Etiqueta; }
    }

    public static class Imagenes
    {
        static readonly List<AutoImagen> lista = new List<AutoImagen>();
        static readonly List<string[]> reglas = new List<string[]>();
        static readonly Dictionary<string, ImageSource> fotos = new Dictionary<string, ImageSource>();
        public static IList<AutoImagen> Todas { get { return lista; } }
        // Las que se ven en «Autos»
        public static List<AutoImagen> Visibles { get { return lista.FindAll(delegate(AutoImagen a) { return !a.Oculta; }); } }

        // Cuando no se sabe qué auto es, o todavía no está la imagen de ese modelo: una silueta de la misma forma, sin marca (dibujo propio).
        // Nunca la imagen de otro auto. No salen en la galería. Se hacen con herramientas\siluetas\siluetas.py
        public const string SinModelo = "sin-modelo";
        static readonly List<AutoImagen> siluetas = new List<AutoImagen>();
        public static IList<AutoImagen> Siluetas { get { return siluetas; } }
        public static bool EsSilueta(string id) { return id != null && id.StartsWith(SinModelo, StringComparison.Ordinal); }
        public static string Silueta(string carroceria)
        {
            string id = string.IsNullOrEmpty(carroceria) || carroceria == "sedan" || carroceria == "auto" ? SinModelo : SinModelo + "-" + carroceria;
            return Buscar(id) != null ? id : Buscar(SinModelo) != null ? SinModelo : "";
        }

        public static void Cargar(string carpeta)
        {
            Historial.ImagenDe = delegate(Revision r) { return De(r.Auto, Resumen.Carroceria(r, r.Adaptador)); };
            lista.Clear(); reglas.Clear(); fotos.Clear(); chicas.Clear(); dentro.Clear(); dentroChicas.Clear(); contornos.Clear();
            // primero todas las imágenes: una regla de las aparte puede apuntar a una propia
            LeerImagenes(carpeta, "autos-ci", true); LeerImagenes(carpeta, "autos", false);
            foreach (var x in lista) if (x.Aparte) { LeerReglas(Path.Combine(carpeta, "disenos-ci.tsv")); break; }
            LeerReglas(Path.Combine(carpeta, "disenos.tsv"));
            siluetas.Clear();
            // Cada silueta está dibujada en la misma posición que una de las imágenes propias: usa los puntos de esa
            foreach (var q in new[] { "|sedan-mediano|de un auto", "-hatchback|auto5-chico|de un cinco puertas", "-suv|suv-mediana|de una SUV", "-pickup|pickup-mediana-doble|de una pickup", "-pickupchica|pickup-compacta|de una pickup chica", "-utilitario|utilitario-chico|de un utilitario" })
            {
                var p = q.Split('|'); string si = Path.Combine(carpeta, "autos", SinModelo + p[0] + ".jpg"); var igual = Buscar(p[1]);
                if (igual != null && File.Exists(si)) siluetas.Add(new AutoImagen { Id = SinModelo + p[0], Etiqueta = p[2], Modelo = "Silueta", Autor = "PDC", Licencia = "GPL-3.0", Archivo = si, Puntos = igual.Puntos });
            }
            LeerLugares(Path.Combine(carpeta, "autos-ci-dentro.tsv")); LeerLugares(Path.Combine(carpeta, "autos-dentro.tsv"));
            string f = Path.Combine(carpeta, "cual-es.tsv");
            if (File.Exists(f))
                foreach (var l in File.ReadAllLines(f, Encoding.UTF8))
                {
                    var p = l.Split('\t');
                    var a = p.Length >= 6 && !l.StartsWith("#") ? Buscar(p[0]) : null;
                    if (a == null) continue;
                    a.EsMarca = p[1]; a.EsModelo = p[2]; a.EsCarroceria = p[3]; a.EsAnios = p[4]; a.EsNota = p[5];
                    var q = p[4].Replace("hoy", "2100").TrimStart('~').Split('-');
                    int.TryParse(q[0], out a.EsDesde); int.TryParse(q[q.Length - 1], out a.EsHasta);
                }
            Reemplazar(Path.Combine(carpeta, "reemplazos-ci.tsv"));
        }

        // Con las de Carimagery, las propias (modelos 3D de otras páginas) no se ven más: cada una pasa a mostrar la que le toca. Las siluetas ya se quedaron con los puntos de antes
        static void Reemplazar(string f)
        {
            if (!File.Exists(f)) return;
            foreach (var l in File.ReadAllLines(f, Encoding.UTF8))
            {
                var p = l.Split('\t'); if (p.Length != 3 || l.StartsWith("#")) continue;
                AutoImagen a = Buscar(p[0]), b = Buscar(p[1]); if (a == null || b == null || a.Aparte) continue;
                if (p[2].Length > 0) a.Etiqueta = p[2];
                a.Oculta = true; a.Archivo = b.Archivo; a.Puntos = b.Puntos; a.Lugares = b.Lugares; a.Modelo = b.Modelo; a.Autor = b.Autor; a.Licencia = b.Licencia; a.Enlace = b.Enlace;
                a.EsMarca = b.EsMarca; a.EsModelo = b.EsModelo; a.EsCarroceria = b.EsCarroceria; a.EsAnios = b.EsAnios; a.EsNota = b.EsNota; a.EsDesde = b.EsDesde; a.EsHasta = b.EsHasta;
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

        static void LeerLugares(string f)
        {
            if (!File.Exists(f)) return;
            foreach (var l in File.ReadAllLines(f, Encoding.UTF8))
            {
                var p = l.Split('\t'); var a = p.Length == 2 && !l.StartsWith("#") ? Buscar(p[0]) : null; if (a == null) continue;
                foreach (var z in p[1].Split(' '))
                {
                    var q = z.Split(':', ','); if (q.Length != 4) continue;
                    a.Lugares[q[0]] = new[] { double.Parse(q[1], CultureInfo.InvariantCulture), double.Parse(q[2], CultureInfo.InvariantCulture), double.Parse(q[3], CultureInfo.InvariantCulture) };
                }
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
            foreach (var a in siluetas) if (a.Id == id) return a;
            return null;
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

        // Imagen para un modelo de la lista; si el modelo no está, "". Si no hay ninguna o lo único que hay es otro modelo parecido, va la silueta de esa forma
        public static string DelModelo(string marca, string modelo, int anio, string carroceria)
        {
            string id = DeLasReglas(marca, modelo, anio, carroceria);
            if (id.Length == 0)
            {
                id = MasCercana(marca, modelo, anio, carroceria); if (id.Length > 0) return id;
                string c = string.IsNullOrEmpty(carroceria) ? Modelos.CarroceriaDe(marca, modelo) : carroceria; return c.Length == 0 ? "" : Silueta(c);
            }
            if (Parecido(id, marca, modelo, anio, carroceria) != "parecido") return id;
            // Sin el año, sirve cualquier imagen de ese mismo modelo: la más nueva
            AutoImagen propia = null;
            if (anio <= 0) foreach (var a in lista) if (!a.Oculta && a.EsMarca == marca && a.EsModelo == modelo && a.EsCarroceria == carroceria && a.EsDesde >= 1900 && (propia == null || a.EsDesde > propia.EsDesde)) propia = a;
            if (propia != null) return propia.Id;
            string s = Silueta(string.IsNullOrEmpty(carroceria) ? Buscar(id).EsCarroceria : carroceria);
            return s.Length > 0 ? s : id;
        }

        // Un modelo sin reglas propias: de sus imágenes, la de años más cercanos (y de la misma forma, si hay). Sin el año, la más nueva
        public static string MasCercana(string marca, string modelo, int anio, string carroceria)
        {
            AutoImagen mejor = null; int menos = int.MaxValue;
            foreach (var a in lista)
            {
                if (a.Oculta || a.EsDesde < 1900 || !string.Equals(a.EsMarca, marca, StringComparison.OrdinalIgnoreCase) || !string.Equals(a.EsModelo, modelo, StringComparison.OrdinalIgnoreCase)) continue;
                int d = anio <= 0 ? 2200 - a.EsDesde : anio < a.EsDesde ? a.EsDesde - anio : anio > a.EsHasta ? anio - a.EsHasta : 0;
                if (!string.IsNullOrEmpty(carroceria) && a.EsCarroceria != carroceria) d += 1000;
                if (d < menos) { menos = d; mejor = a; }
            }
            return mejor == null ? "" : mejor.Id;
        }

        static string DeLasReglas(string marca, string modelo, int anio, string carroceria)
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
                int anio; if (!int.TryParse(a.Anio, out anio)) anio = a.AnioImagen;
                string id = DelModelo(a.Marca, a.Modelo, anio, a.Carroceria);
                if (id.Length > 0) return id;
                id = Silueta(carroceria);
                return id.Length > 0 ? id : DeLaForma(carroceria);
            }
            return Buscar(SinModelo) != null ? SinModelo : DeLaForma(carroceria);
        }

        static string SinBaul(string modelo) { return modelo.EndsWith(" sedán", StringComparison.OrdinalIgnoreCase) ? modelo.Substring(0, modelo.Length - 6) : modelo; }
        // Qué tanto se parece la imagen al auto: "exacto", "version" (mismo modelo, otra forma), "parecido" (otro modelo: solo si se eligió a mano),
        // "silueta" (no hay imagen de ese modelo) o "" (no se sabe qué auto es)
        public static string Parecido(string id, string marca, string modelo, int anio, string carroceria)
        {
            var a = Buscar(id);
            if (a == null || string.IsNullOrEmpty(modelo)) return "";
            if (EsSilueta(id)) return "silueta";
            if (!string.Equals(a.EsMarca, marca, StringComparison.OrdinalIgnoreCase) || !string.Equals(SinBaul(a.EsModelo), SinBaul(modelo), StringComparison.OrdinalIgnoreCase)) return "parecido";
            if (!string.Equals(a.EsModelo, modelo, StringComparison.OrdinalIgnoreCase)) return "version";      // Ka y Ka sedán: el mismo auto, con baúl o sin él
            bool baul = (a.EsCarroceria == "sedan" && carroceria == "hatchback") || (a.EsCarroceria == "hatchback" && carroceria == "sedan");
            if (baul || a.EsDesde < 1900 || (anio > 0 && (anio < a.EsDesde || anio > a.EsHasta))) return "version";
            return "exacto";
        }

        // Una revisión vieja puede tener guardada la imagen de un auto parecido: en ese caso va la silueta. titulo: "Volkswagen Nivus 2022"
        public static string DelHistorial(string id, string titulo)
        {
            var a = Buscar(id);
            if (a == null) return SinModelo;
            if (EsSilueta(id) || string.IsNullOrEmpty(titulo) || a.EsMarca.Length == 0) return id;
            string s = Silueta(a.EsCarroceria);
            return titulo.StartsWith(a.EsMarca + " " + SinBaul(a.EsModelo), StringComparison.OrdinalIgnoreCase) || s.Length == 0 ? id : s;
        }

        static string Chica(string archivo) { return Path.Combine(Path.GetDirectoryName(archivo), "mini", Path.GetFileName(archivo)); }
        static readonly Dictionary<string, ImageSource> chicas = new Dictionary<string, ImageSource>();
        // Imagen chica para la galería (carpeta mini): las grandes, todas juntas, ocuparían demasiada memoria
        public static ImageSource Miniatura(string id)
        {
            ImageSource s;
            if (chicas.TryGetValue(id, out s)) return s;
            var a = Buscar(id);
            if (a == null) return null;
            string f = Chica(a.Archivo);
            s = Estudio.Foto(File.Exists(f) ? f : a.Archivo);
            if (s != null) chicas[id] = s;
            return s;
        }

        // El auto por dentro (solo las líneas), grande y chico. null si no está
        static readonly Dictionary<string, BitmapSource> dentro = new Dictionary<string, BitmapSource>(), dentroChicas = new Dictionary<string, BitmapSource>();
        public static BitmapSource Dentro(string id)
        {
            BitmapSource s; if (dentro.TryGetValue(id, out s)) return s;
            var a = Buscar(id); s = a == null ? null : Estudio.Dentro(a.Archivo);
            if (dentro.Count > 12) dentro.Clear();      // cada una ocupa casi 4 MB
            dentro[id] = s; return s;
        }
        public static BitmapSource DentroChica(string id)
        {
            BitmapSource s; if (dentroChicas.TryGetValue(id, out s)) return s;
            var a = Buscar(id); s = a == null ? null : Estudio.Dentro(Chica(a.Archivo));
            dentroChicas[id] = s; return s;
        }
        // Qué lugar ocupa el auto adentro de su imagen
        static readonly Dictionary<string, Contorno> contornos = new Dictionary<string, Contorno>();
        public static Contorno Contorno(string id)
        {
            Contorno c; if (contornos.TryGetValue(id, out c)) return c;
            var m = Miniatura(id) as BitmapSource; c = m == null || m.Format != PixelFormats.Pbgra32 ? new Contorno() : Estudio.Medir(m, 90);
            contornos[id] = c; return c;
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
            s = Estudio.Foto(a.Archivo);
            if (s == null) return null;
            fotos[id] = s;
            return s;
        }
    }
}

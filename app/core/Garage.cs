// MCKAY CARSCAN - Garage: el fondo de Inicio y de Herramientas, el auto leído parado adentro y la entrada con la camioneta al abrir la app.
// Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE).
// El garage es propio (herramientas\garage) y está en ui\garage. El auto que entra se elige en Ajustes: están en datos\entradas.tsv.
// Dónde están las ruedas y los apoyos de cada auto: datos\garage.tsv, y sus vidrios en <id>-v.png. Los hace herramientas\autos\ruedas.py.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace McKayCarScan
{
    // Lo que hay que saber de una foto para pararla en el piso. En píxeles de la foto (1280 x 720)
    public class MedidasAuto
    {
        public double[][] Ruedas = new double[0][];      // x, y, radio a lo ancho, radio a lo alto
        public Point[] Apoyos = new Point[3];            // las cubiertas: adelante del otro lado, adelante y atrás
        public double Desde, Hasta, Metros, Luz = 1;
        // Dónde queda en el garage (en medidas del dibujo de 1044 x 760): los más largos, un poco más atrás
        public double Lejos { get { return 1300 * Metros / 500; } }
        public double Ancho { get { return 500 / (Hasta - Desde) * 1280; } }
        public double X { get { return 1024 - Hasta / 1280 * Ancho; } }
        public double Y { get { return 363.5 + 1891.5 / Lejos - Apoyos[1].Y / 1280 * Ancho; } }

        static readonly Dictionary<string, MedidasAuto> tabla = new Dictionary<string, MedidasAuto>(StringComparer.OrdinalIgnoreCase);
        public static int Cantidad { get { return tabla.Count; } }
        static double[] N(string s) { var p = s.Split(','); var r = new double[p.Length]; for (int i = 0; i < r.Length; i++) r[i] = double.Parse(p[i], CultureInfo.InvariantCulture); return r; }
        public static void Cargar(string carpeta)
        {
            tabla.Clear(); string f = Path.Combine(carpeta, "garage.tsv"); if (!File.Exists(f)) return;
            foreach (var l in File.ReadAllLines(f, Encoding.UTF8))
            {
                var p = l.Split('\t'); if (p.Length < 7 || l.StartsWith("#")) continue;
                try
                {
                    var m = new MedidasAuto { Ruedas = new[] { N(p[1]), N(p[2]) }, Metros = N(p[5])[0], Luz = N(p[6])[0] }; var a = p[3].Split(' '); var x = N(p[4]);
                    for (int i = 0; i < 3; i++) { var q = N(a[i]); m.Apoyos[i] = new Point(q[0], q[1]); }
                    m.Desde = x[0]; m.Hasta = x[1]; tabla[p[0]] = m;
                }
                catch (FormatException) { }
            }
        }
        // Por el archivo y no por el id: hay formas propias que muestran la foto de otra
        public static MedidasAuto De(AutoImagen a) { MedidasAuto m; return a != null && tabla.TryGetValue(Path.GetFileNameWithoutExtension(a.Archivo), out m) ? m : null; }
    }

    // Las cuentas de colores, sin nada de la ventana: así se prueban solas
    public static class CuentasGarage
    {
        public const int W = 1280, H = 720, MW = 640, MH = 400;
        static double S(double a, double b, double x) { double t = Math.Max(0, Math.Min(1, (x - a) / (b - a))); return t * t * (3 - 2 * t); }

        // Un desenfoque de tres pasadas, parecido al de campana
        static float[] Borroso(float[] v, int w, int h, int r)
        {
            var a = v; if (r < 1) return a;
            for (int k = 0; k < 3; k++)
            {
                var b = new float[a.Length]; float n = 1f / (2 * r + 1);
                for (int y = 0; y < h; y++) { float s = 0; int o = y * w; for (int x = -r; x <= r; x++) s += a[o + Math.Max(0, Math.Min(w - 1, x))]; for (int x = 0; x < w; x++) { b[o + x] = s * n; s += a[o + Math.Min(w - 1, x + r + 1)] - a[o + Math.Max(0, x - r)]; } }
                var c = new float[a.Length];
                for (int x = 0; x < w; x++) { float s = 0; for (int y = -r; y <= r; y++) s += b[Math.Max(0, Math.Min(h - 1, y)) * w + x]; for (int y = 0; y < h; y++) { c[y * w + x] = s * n; s += b[Math.Min(h - 1, y + r + 1) * w + x] - b[Math.Max(0, y - r) * w + x]; } }
                a = c;
            }
            return a;
        }

        // La carrocería con la luz del garage: viene del techo. foto: azul, verde, rojo, nada · vidrio: 320 x 180 o null. Sale lista para apoyar
        public static int[] Cuerpo(byte[] foto, byte[] recorte, byte[] vidrio, double luz)
        {
            var o = new int[W * H]; var m = new float[W * H]; for (int i = 0; i < m.Length; i++) m[i] = recorte[i] / 255f;
            var bo = Borroso(m, W, H, 2); var fx = new float[W]; for (int x = 0; x < W; x++) fx[x] = (float)(1 - .18 * S(.45, .95, x / 1279.0));
            var pot = new float[3][]; double[] tono = { 1.04, 1.0, .96 };
            for (int c = 0; c < 3; c++) { pot[c] = new float[256]; for (int i = 0; i < 256; i++) pot[c][i] = (float)(Math.Pow(i / 255.0, 1.30) * luz * tono[c] * 255); }
            for (int y = 0; y < H; y++)
            {
                float fy = (float)(1 - .40 * S(.36, .66, y / 799.0)), vy = Math.Min(178.99f, Math.Max(0, (y - 1.5f) / 4)); int y0 = (int)vy; vy -= y0;
                for (int x = 0; x < W; x++)
                {
                    int i = y * W + x; if (recorte[i] == 0) continue;
                    double a = S(.30, .95, m[i]); if (a <= 0) continue;
                    int b = foto[i * 4], g = foto[i * 4 + 1], r = foto[i * 4 + 2]; double k = fx[x] * fy;
                    if (vidrio != null && y < 420)
                    {
                        float vx = Math.Min(318.99f, Math.Max(0, (x - 1.5f) / 4)); int x0 = (int)vx; vx -= x0; int j = y0 * 320 + x0;
                        double v = ((vidrio[j] * (1 - vx) + vidrio[j + 1] * vx) * (1 - vy) + (vidrio[j + 320] * (1 - vx) + vidrio[j + 321] * vx) * vy) / 255;
                        if (v > .01) k *= 1 - .80 * v * S(.10, .40, (.114 * b + .587 * g + .299 * r) / 255);
                    }
                    k *= (.45 + .55 * S(0, 1, bo[i] * 2 - 1)) * a;
                    int A = (int)(a * 255 + .5); o[i] = A << 24 | Math.Min(A, (int)(pot[2][r] * k + .5)) << 16 | Math.Min(A, (int)(pot[1][g] * k + .5)) << 8 | Math.Min(A, (int)(pot[0][b] * k + .5));
                }
            }
            return o;
        }

        // Cuando no se sabe qué auto es: el símbolo de la app, con luz propia
        public static int[] Simbolo(byte[] lineas, byte[] recorte, byte[] cuerpo)
        {
            var o = new int[W * H];
            for (int i = 0; i < o.Length; i++)
            {
                double l = lineas[i] / 255.0 * .92, a = 1 - (1 - recorte[i] / 255.0 * .82) * (1 - (cuerpo == null ? 0 : cuerpo[(i / W / 4) * 320 + i % W / 4] / 255.0 * .80)); if (a < .004) continue;      // atrás, oscuro: que no se vea el garage por la parrilla
                int A = (int)(a * 255 + .5); double f = .02 * a; o[i] = A << 24 | Math.Min(A, (int)((l * .90 + f) * 255 + .5)) << 16 | Math.Min(A, (int)((l * .95 + f) * 255 + .5)) << 8 | Math.Min(A, (int)((l * .98 + f) * 255 + .5));
            }
            return o;
        }

        public static int[] Rueda(int[] cuerpo, double[] e, out int x0, out int y0, out int w, out int h)
        {
            x0 = Math.Max(0, (int)(e[0] - e[2] - 3)); y0 = Math.Max(0, (int)(e[1] - e[3] - 3)); w = Math.Min(W, (int)(e[0] + e[2] + 4)) - x0; h = Math.Min(H, (int)(e[1] + e[3] + 4)) - y0; var o = new int[w * h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                double dx = (x + x0 - e[0]) / e[2], dy = (y + y0 - e[1]) / e[3], a = S(1, .94, Math.Sqrt(dx * dx + dy * dy)); if (a <= 0) continue;
                uint p = (uint)cuerpo[(y + y0) * W + x + x0]; o[y * w + x] = (int)((uint)((p >> 24) * a) << 24 | (uint)((p >> 16 & 255) * a) << 16 | (uint)((p >> 8 & 255) * a) << 8 | (uint)((p & 255) * a));
            }
            return o;
        }

        // El pedazo de piso de abajo: la sombra y el reflejo, que se va apagando. Mide 640 x 400 y tapa los 1280 x 800 de la foto con su piso
        public static int[] Piso(int[] cuerpo, Point[] ap)
        {
            var c = new float[4][]; for (int k = 0; k < 4; k++) c[k] = new float[MW * MH]; var dist = new float[MW * MH];
            for (int x = 0; x < MW; x++)
            {
                double X = x * 2, q = X < ap[1].X ? ap[0].Y + (X - ap[0].X) * (ap[1].Y - ap[0].Y) / Math.Max(1, ap[1].X - ap[0].X) : ap[1].Y + (X - ap[1].X) * (ap[2].Y - ap[1].Y) / Math.Max(1, ap[2].X - ap[1].X);
                for (int y = (int)Math.Max(0, q / 2); y < MH; y++)
                {
                    double d = y * 2 - q; if (d < 0) continue;
                    int i = y * MW + x; dist[i] = (float)d; int my = (int)(q - d); if (my < 0 || my >= H - 1) continue;
                    int j = my * W + (int)X, j2 = Math.Min(W * H - 1, j + 1); uint a = (uint)cuerpo[j], b = (uint)cuerpo[j2];
                    for (int k = 0; k < 4; k++) c[k][i] = ((a >> (k * 8) & 255) + (b >> (k * 8) & 255)) / 510f;
                }
            }
            for (int k = 0; k < 4; k++) c[k] = Borroso(c[k], MW, MH, 1);
            // La sombra: un manchón debajo del auto
            var so = new float[MW * MH]; double ax = ap[0].X, ay = ap[0].Y, bx = ap[1].X, by = ap[1].Y, cx = ap[2].X, cy = ap[2].Y;
            double[] px = { ax - 60, ax + 40, bx - 50, bx + 75, cx + 50, cx + 20, bx, ax - 40 }, py = { ay - 8, ay + 8, by + 3, by + 2, cy, cy - 60, by - 70, ay - 60 };
            for (int y = 0; y < MH; y++) for (int x = 0; x < MW; x++)
            {
                double X = x * 2, Y = y * 2; bool d = false;
                for (int i = 0, j = 7; i < 8; j = i++) if ((py[i] > Y) != (py[j] > Y) && X < (px[j] - px[i]) * (Y - py[i]) / (py[j] - py[i]) + px[i]) d = !d;
                if (d) so[y * MW + x] = 1;
            }
            var s1 = Borroso(so, MW, MH, 3); var s2 = Borroso(so, MW, MH, 10); var o = new int[MW * MH];
            for (int y = 0; y < MH; y++)
            {
                double fin = S(1, .93, y / 399.0);
                for (int x = 0; x < MW; x++)
                {
                    int i = y * MW + x; double d = dist[i], re = c[3][i] * Math.Exp(-d / 300) * .92, so2 = Math.Min(.96, s1[i] * .8 + s2[i] * .45), a = (1 - (1 - re) * (1 - so2)) * fin; if (a < .004) continue;
                    double luz = (.10 + .42 * Math.Exp(-d / 110)) * re * fin / Math.Max(.02, c[3][i]); int A = (int)(a * 255 + .5), v = 0;
                    for (int k = 0; k < 3; k++) v |= Math.Min(A, (int)((c[k][i] * luz + .004 * a) * 255 + .5)) << (k * 8);
                    o[i] = A << 24 | v;
                }
            }
            return o;
        }
    }

    // Un auto listo para mostrarse en el garage
    public class AutoEnGarage
    {
        public string Id = ""; public MedidasAuto M; public BitmapSource Cuerpo, Piso; public BitmapSource[] Ruedas = new BitmapSource[0]; public Rect[] Lugares = new Rect[0]; public Dictionary<string, double[]> Puntos = new Dictionary<string, double[]>();

        static BitmapSource Leer(string f, PixelFormat formato, int w, int h)
        {
            if (!File.Exists(f)) return null;
            try
            {
                var b = new BitmapImage(); b.BeginInit(); b.CacheOption = BitmapCacheOption.OnLoad; b.CreateOptions = BitmapCreateOptions.PreservePixelFormat; b.UriSource = new Uri(f); b.EndInit();
                BitmapSource s = b; if (b.PixelWidth != w || b.PixelHeight != h) s = new TransformedBitmap(b, new ScaleTransform(w / (double)b.PixelWidth, h / (double)b.PixelHeight));
                return s.Format == formato ? s : new FormatConvertedBitmap(s, formato, null, 0);
            }
            catch (Exception) { return null; }
        }
        static byte[] Bytes(BitmapSource s, int porPunto) { if (s == null) return null; var p = new byte[s.PixelWidth * s.PixelHeight * porPunto]; s.CopyPixels(p, s.PixelWidth * porPunto, 0); return p; }
        static BitmapSource Hacer(int[] p, int w, int h) { var r = BitmapSource.Create(w, h, 96, 96, PixelFormats.Pbgra32, null, p, w * 4); r.Freeze(); return r; }

        // null si falta la foto, su recorte o sus medidas
        public static AutoEnGarage Armar(AutoImagen im)
        {
            var m = MedidasAuto.De(im); if (m == null) return null;
            string b = Path.Combine(Path.GetDirectoryName(im.Archivo), Path.GetFileNameWithoutExtension(im.Archivo)); int W = CuentasGarage.W, H = CuentasGarage.H; bool sim = Imagenes.EsSimbolo(im.Id);
            var re = Bytes(Leer(b + "-m.png", PixelFormats.Gray8, W, H), 1); if (re == null) return null;
            int[] c;
            if (sim) { var l = Bytes(Leer(b + "-d.jpg", PixelFormats.Gray8, W, H), 1); if (l == null) return null; c = CuentasGarage.Simbolo(l, re, Bytes(Leer(b + "-v.png", PixelFormats.Gray8, 320, 180), 1)); }
            else { var f = Bytes(Leer(im.Archivo, PixelFormats.Bgr32, W, H), 4); if (f == null) return null; c = CuentasGarage.Cuerpo(f, re, Bytes(Leer(b + "-v.png", PixelFormats.Gray8, 320, 180), 1), m.Luz); }
            var a = new AutoEnGarage { Id = im.Id, M = m, Cuerpo = Hacer(c, W, H), Piso = Hacer(CuentasGarage.Piso(c, m.Apoyos), CuentasGarage.MW, CuentasGarage.MH), Puntos = im.Lugares };
            int nr = sim ? 0 : 2; a.Ruedas = new BitmapSource[nr]; a.Lugares = new Rect[nr];      // el símbolo no tiene ruedas
            for (int i = 0; i < nr; i++) { int x, y, w, h; var p = CuentasGarage.Rueda(c, m.Ruedas[i], out x, out y, out w, out h); a.Ruedas[i] = Hacer(p, w, h); a.Lugares[i] = new Rect(x, y, w, h); }
            return a;
        }
    }

    // Un cartel que sale de una parte del auto
    public class CartelGarage { public string Lugar = "", Titulo = "", Detalle = "", Nivel = "info"; public bool Grande; }

    // Uno de los autos que pueden entrar al abrir la app
    public class EntradaAuto { public string Id { get; set; } public string Nombre { get; set; } public string Carpeta { get; set; } public string Chica { get; set; } }

    // El fondo. Todo se dibuja en medidas de una ventana de 1044 x 760 y después se agranda hasta tapar la ventana de verdad
    public class Garage : Grid
    {
        const double DW = 1044, DH = 760, FugaX = 2130, FugaY = 363.5;      // hacia dónde se achica un auto que se aleja
        public const double Dura = 5300;
        const double T0 = 300, TF = 1200, Frena = 2750, Largo = 20.7, Vel = 7;

        public static readonly DependencyProperty ArribaProperty = DependencyProperty.Register("Arriba", typeof(double), typeof(Garage), new FrameworkPropertyMetadata(132.0, delegate(DependencyObject o, DependencyPropertyChangedEventArgs e) { ((Garage)o).Acomodar(); }));
        public double Arriba { get { return (double)GetValue(ArribaProperty); } set { SetValue(ArribaProperty, value); } }      // lo que ocupan las barras de arriba
        public double Menu = 226;      // y el menú
        // En Inicio el auto va más arriba, para que abajo entren «Tus autos». Hasta donde da la imagen
        double subir; public double Subir { get { return subir; } set { if (Math.Abs(value - subir) < .5) return; subir = value; Acomodar(); } }
        public double PisoPortada { get { return EnPantalla(0, 241 + (rp[0][1] + rp[0][3]) * 700.0 / 1280).Y; } }      // dónde pisa la camioneta, en la ventana

        readonly Canvas mundo = new Canvas { Width = DW, Height = DH }, plano = new Canvas { Width = DW, Height = DH }, camioneta = new Canvas { Width = 700, Height = 437.5 }, autos = new Canvas { Width = DW, Height = DH };
        readonly ScaleTransform escala = new ScaleTransform(1, 1); readonly TranslateTransform lugar = new TranslateTransform(); readonly MatrixTransform camara = new MatrixTransform();
        readonly Image[] luces = new Image[6]; Image final; readonly Canvas oscInicio, oscVacio, oscMas; readonly System.Windows.Shapes.Rectangle velo = new System.Windows.Shapes.Rectangle { Fill = Paleta.P(Paleta.Fondo), Opacity = 0 }, grano = new System.Windows.Shapes.Rectangle(); readonly Carteles carteles = new Carteles();
        Image pi, mb, ru, lu, hz, fr; readonly Image[] ll = new Image[2]; Canvas ca; System.Windows.Shapes.Rectangle brillo; readonly TranslateTransform brilloEn = new TranslateTransform(); Image[] polvo = new Image[0]; bool conFinal;
        static readonly double[][] RuedasPortada = { new double[] { 689, 472, 44, 67 }, new double[] { 1040, 431, 23, 52 } }; double[][] rp = RuedasPortada;

        public bool HayFondo { get; private set; } public bool HayCamioneta { get; private set; }
        public string Muestra { get; private set; }      // "camioneta", "vacio" o el id del auto
        public bool Entrando { get; private set; }
        public Carteles Rotulos { get { return carteles; } }
        public AutoEnGarage Auto { get; private set; }

        // -------------------------------------------------- los autos que pueden entrar: datos\\entradas.tsv. Cada uno está solo si están sus imágenes
        public static List<EntradaAuto> Entradas(string app)
        {
            var r = new List<EntradaAuto>(); string f = Path.Combine(app, "datos", "entradas.tsv"); if (!File.Exists(f)) return r;
            foreach (var l in File.ReadAllLines(f, System.Text.Encoding.UTF8))
            {
                var p = l.Split('\t'); if (l.StartsWith("#") || p.Length < 3) continue; string d = Path.Combine(app, p[2].Replace('\\', Path.DirectorySeparatorChar));
                if (File.Exists(Path.Combine(d, "ca.png"))) r.Add(new EntradaAuto { Id = p[0], Nombre = p[1], Carpeta = d, Chica = Path.Combine(d, "mini.jpg") });
            }
            return r;
        }
        // El elegido, si está; si no, el primero de la lista
        public static EntradaAuto Entra(string app, string id) { var l = Entradas(app); foreach (var x in l) if (x.Id == id) return x; return l.Count > 0 ? l[0] : null; }
        public static string Elegido { get; private set; }

        // -------------------------------------------------- imágenes: se leen en otro hilo mientras se abre la app
        static Dictionary<string, BitmapSource> listas; static Thread hilo; static string dirPortada = "", dirGarage = "";
        static readonly string[] Tandas = { "g0.jpg", "g1.jpg", "g2.jpg", "g3.jpg", "g4.jpg" }, DelAuto = { "gf.jpg", "ca.png", "ru.png", "ll0.png", "ll1.png", "lu.png", "hz.png", "mb.png", "bm.png", "pi.png" };
        static BitmapSource Abrir(string f) { if (!File.Exists(f)) return null; try { var b = new BitmapImage(); b.BeginInit(); b.CacheOption = BitmapCacheOption.OnLoad; b.UriSource = new Uri(f); b.EndInit(); b.Freeze(); return b; } catch (Exception) { return null; } }
        public static void Precargar(string app) { Precargar(app, ""); }
        public static void Precargar(string app, string cual)
        {
            if (hilo != null) return;
            hilo = new Thread(delegate()
            {
                var d = new Dictionary<string, BitmapSource>(); string g = dirGarage = Path.Combine(app, "ui", "garage");
                try
                {
                    foreach (var n in new[] { "ga.jpg", "gn.png", "pa.png", "hu.png" }) d[n] = Abrir(Path.Combine(g, n)); foreach (var n in Tandas) d[n] = Abrir(Path.Combine(g, n));
                    var e = Entra(app, cual); if (e != null) { dirPortada = e.Carpeta; Elegido = e.Id; foreach (var n in DelAuto) d["p/" + n] = Abrir(Path.Combine(e.Carpeta, n)); }
                }
                catch (Exception) { }
                listas = d;
            }) { IsBackground = true, Priority = ThreadPriority.BelowNormal };
            hilo.Start();
        }
        static BitmapSource Dame(string n) { if (hilo != null) hilo.Join(8000); BitmapSource b; return listas != null && listas.TryGetValue(n, out b) ? b : null; }

        // Cambiar el auto que entra, desde Ajustes
        public bool CambiarEntrada(string app, string id)
        {
            var e = Entra(app, id); if (e == null || e.Id != id) return false; if (Entrando) Saltear(); if (hilo != null) hilo.Join(8000); if (listas == null) return false; NoSeVa();
            dirPortada = e.Carpeta; Elegido = e.Id; foreach (var n in DelAuto) listas["p/" + n] = Abrir(Path.Combine(e.Carpeta, n)); if (!armado || !HayFondo) return true;
            conFinal = Dame("p/gf.jpg") != null; final.Source = Dame("p/gf.jpg"); plano.Children.Remove(camioneta); camioneta.Children.Clear(); brillo = null; polvo = new Image[0]; rp = RuedasPortada;
            HayCamioneta = Dame("p/ca.png") != null && Dame("p/ru.png") != null && Dame("p/pi.png") != null; if (HayCamioneta) { plano.Children.Remove(autos); ArmarCamioneta(); plano.Children.Add(autos); }
            Mostrar(Muestra == "camioneta" ? "camioneta" : Auto != null && Muestra == Auto.Id ? "auto" : "vacio", true); return true;
        }

        static Image Foto(BitmapSource s, double x, double y, double w, double h) { var i = new Image { Source = s, Stretch = Stretch.Fill, Width = w, Height = h, IsHitTestVisible = false }; Canvas.SetLeft(i, x); Canvas.SetTop(i, y); return i; }
        static Color N(int a) { return Color.FromArgb((byte)a, 4, 7, 10); }
        static GradientStopCollection Paradas(double[] v) { var g = new GradientStopCollection(); for (int i = 0; i < v.Length; i += 2) g.Add(new GradientStop(N((int)v[i]), v[i + 1])); return g; }
        static Brush Redondo(double x, double y, double rx, double ry, params double[] v) { var b = new RadialGradientBrush(Paradas(v)) { MappingMode = BrushMappingMode.Absolute, Center = new Point(x, y), GradientOrigin = new Point(x, y), RadiusX = rx, RadiusY = ry }; b.Freeze(); return b; }
        // grados como en una página web: 0 va para arriba y 90 para la derecha
        static Brush Recto(double grados, params double[] v) { double r = grados * Math.PI / 180, dx = Math.Sin(r), dy = -Math.Cos(r), l = (Math.Abs(DW * dx) + Math.Abs(DH * dy)) / 2; var b = new LinearGradientBrush(Paradas(v)) { MappingMode = BrushMappingMode.Absolute, StartPoint = new Point(DW / 2 - dx * l, DH / 2 - dy * l), EndPoint = new Point(DW / 2 + dx * l, DH / 2 + dy * l) }; b.Freeze(); return b; }
        static Canvas Capa(params Brush[] b) { var c = new Canvas { Width = DW, Height = DH, IsHitTestVisible = false }; foreach (var x in b) c.Children.Add(new System.Windows.Shapes.Rectangle { Width = DW + 4, Height = DH + 4, Fill = x, Margin = new Thickness(-2) }); return c; }

        public Garage()
        {
            ClipToBounds = true; IsHitTestVisible = false; Background = Paleta.P(Paleta.Fondo); Muestra = "";
            oscInicio = Capa(Redondo(390, 250, 340, 230, 208, 0, 208, .2, 0, 1), Recto(100, 238, .26, 176, .44, 48, .64, 0, .76), Recto(0, 240, 0, 216, .15, 0, .31), Recto(180, 144, .17, 0, .34));
            oscVacio = Capa(Redondo(400, 225, 390, 190, 224, 0, 224, .2, 0, 1), Recto(100, 224, .24, 160, .40, 0, .66), Recto(180, 136, .17, 0, .36));
            oscMas = Capa(Redondo(450, 270, 470, 200, 230, 0, 230, .3, 0, 1), Recto(180, 153, .34, 51, .50, 0, .60));
            var t = new TransformGroup(); t.Children.Add(escala); t.Children.Add(lugar); mundo.RenderTransform = t; mundo.HorizontalAlignment = HorizontalAlignment.Left; mundo.VerticalAlignment = VerticalAlignment.Top; plano.RenderTransform = camara;
            mundo.Children.Add(plano); Children.Add(mundo); Children.Add(grano); Children.Add(velo); Children.Add(carteles);
            carteles.De = this; SizeChanged += delegate { Acomodar(); };
        }

        bool armado;
        void Armar()
        {
            if (armado) return; armado = true; var ga = Dame("ga.jpg"); HayFondo = ga != null; if (!HayFondo) return;
            for (int i = 0; i < 6; i++) { luces[i] = Foto(i < 5 ? Dame("g" + i + ".jpg") : ga, 0, 0, DW, DH); luces[i].Opacity = i == 5 ? 1 : 0; luces[i].Visibility = i == 5 ? Visibility.Visible : Visibility.Collapsed; plano.Children.Add(luces[i]); }
            conFinal = Dame("p/gf.jpg") != null; final = Foto(Dame("p/gf.jpg"), 0, 0, DW, DH); final.Opacity = 0; plano.Children.Add(final);
            plano.Children.Add(oscInicio); plano.Children.Add(oscVacio); plano.Children.Add(oscMas);
            HayCamioneta = Dame("p/ca.png") != null && Dame("p/ru.png") != null && Dame("p/pi.png") != null;
            if (HayCamioneta) ArmarCamioneta();
            plano.Children.Add(autos); camioneta.Visibility = Visibility.Collapsed;
            var gn = Dame("gn.png"); if (gn != null) { var b = new ImageBrush(gn) { TileMode = TileMode.Tile, ViewportUnits = BrushMappingMode.Absolute, Viewport = new Rect(0, 0, 261, 190), Stretch = Stretch.Fill }; b.Freeze(); grano.Fill = b; }
            Acomodar();
        }

        void ArmarCamioneta()
        {
            const double E = 700.0 / 1280; Canvas.SetLeft(camioneta, 424); Canvas.SetTop(camioneta, 241);
            string f = Path.Combine(dirPortada, "ruedas.txt"); if (File.Exists(f)) try { var l = File.ReadAllLines(f); rp = new double[2][]; for (int i = 0; i < 2; i++) { rp[i] = new double[4]; for (int k = 0; k < 4; k++) rp[i][k] = double.Parse(l[i].Split(',')[k], CultureInfo.InvariantCulture); } } catch (Exception) { rp = RuedasPortada; }
            pi = Foto(Dame("p/pi.png"), 0, 0, 700, conFinal ? 437.5 * 1.1875 : 437.5); mb = Foto(Dame("p/mb.png"), 0, 0, 700, 437.5); ru = Foto(Dame("p/ru.png"), 0, 0, 700, 437.5);
            foreach (var x in new[] { pi, mb, ru }) camioneta.Children.Add(x);
            for (int i = 0; i < 2; i++) { var r = rp[i]; ll[i] = Foto(Dame("p/ll" + i + ".png"), (r[0] - r[2] - 3) * E, (r[1] - r[3] - 3) * E, (2 * r[2] + 6) * E, (2 * r[3] + 6) * E); ll[i].RenderTransformOrigin = new Point(.5, .5); camioneta.Children.Add(ll[i]); }
            ca = new Canvas { Width = 700, Height = 437.5, RenderTransformOrigin = new Point(.81, .63) }; ca.Children.Add(Foto(Dame("p/ca.png"), 0, 0, 700, 437.5));
            var bm = Dame("p/bm.png"); var pa = Dame("pa.png");
            if (bm != null && pa != null)
            {
                brillo = new System.Windows.Shapes.Rectangle { Width = 700, Height = 437.5, Fill = new ImageBrush(pa) { ViewportUnits = BrushMappingMode.Absolute, Viewport = new Rect(-420, 17.5, 1610, 148.75), Stretch = Stretch.Fill, Transform = brilloEn }, OpacityMask = new ImageBrush(bm) { Stretch = Stretch.Fill } }; ca.Children.Add(brillo);
            }
            lu = Foto(Dame("p/lu.png"), 0, 0, 700, 437.5); hz = Foto(Dame("p/hz.png"), 0, 0, 700, 437.5); ca.Children.Add(lu); ca.Children.Add(hz); camioneta.Children.Add(ca);
            polvo = new Image[5]; for (int i = 0; i < 5; i++) { polvo[i] = Foto(Dame("hu.png"), 0, 0, 190, 150); polvo[i].RenderTransformOrigin = new Point(.5, .5); polvo[i].Opacity = 0; camioneta.Children.Add(polvo[i]); }
            plano.Children.Add(camioneta);
        }

        // -------------------------------------------------- el tamaño: siempre tapa todo, y el auto queda a la derecha y a media altura
        public double Escala { get { return escala.ScaleX; } }
        public Point EnPantalla(double x, double y) { return new Point(lugar.X + x * escala.ScaleX, lugar.Y + y * escala.ScaleY); }
        public Rect Contenido { get { return new Rect(Math.Min(Menu, ActualWidth), Math.Min(Arriba, ActualHeight), Math.Max(0, ActualWidth - Menu), Math.Max(0, ActualHeight - Arriba)); } }
        void Acomodar()
        {
            double w = ActualWidth, h = ActualHeight; if (w < 10 || h < 10) return; var c = Contenido;
            double s = Math.Max(Math.Max(c.Width / (DW - 226), c.Height / (DH - 132)), Math.Max(w / DW, h / DH)); escala.ScaleX = escala.ScaleY = s; lugar.X = w - DW * s;
            lugar.Y = Math.Max(h - DH * s, Math.Min(0, c.Top + c.Height * .49 - 430 * s - subir)); carteles.InvalidateVisual();
        }

        static void Ver(UIElement e, bool si) { if (e != null) e.Visibility = si ? Visibility.Visible : Visibility.Collapsed; }
        static double Cl(double x) { return Math.Max(0, Math.Min(1, x)); }
        static double Ss(double a, double b, double x) { double t = Cl((x - a) / (b - a)); return t * t * (3 - 2 * t); }
        static double Ga(double t, double a, double s) { double q = (t - a) / s; return Math.Exp(-q * q); }

        // -------------------------------------------------- qué se ve
        // que: "camioneta", "vacio" o "auto". enInicio: con lugar abajo para los números
        public void Mostrar(string que, bool enInicio)
        {
            Armar(); if (!HayFondo) { Muestra = que; return; }
            if (Entrando) { if (que == "camioneta") return; Saltear(); }      // al abrir, la ventana se acomoda y pide de nuevo lo mismo: la entrada sigue
            if (que == "auto" && Auto == null) que = "vacio"; if (que == "camioneta" && !HayCamioneta) que = "vacio";
            bool seVa = que == "auto" && Muestra == "camioneta" && IsVisible; if (yendo != null && !seVa) NoSeVa();
            Muestra = que == "auto" ? Auto.Id : que; bool cam = que == "camioneta"; camara.Matrix = Matrix.Identity;
            for (int i = 0; i < 6; i++) { Ver(luces[i], i == 5); luces[i].Opacity = 1; }
            Ver(final, cam); final.Opacity = cam ? 1 : 0; Ver(camioneta, cam); if (cam) Quieta(); Ver(autos, que == "auto");
            oscInicio.Opacity = oscVacio.Opacity = oscMas.Opacity = 1; Ver(oscInicio, que != "vacio"); Ver(oscVacio, que == "vacio"); Ver(oscMas, que == "auto" && !enInicio); carteles.InvalidateVisual();
            if (seVa) Despedir();
        }
        // La camioneta se va de a poco cuando entra el auto leído
        EventHandler yendo;
        void NoSeVa() { if (yendo == null) return; CompositionTarget.Rendering -= yendo; yendo = null; Ver(final, false); Ver(camioneta, false); camioneta.Opacity = 1; final.Opacity = 1; }
        void Despedir()
        {
            NoSeVa(); var r = Stopwatch.StartNew(); Ver(final, true); Ver(camioneta, true); final.Opacity = conFinal ? 1 : 0; camioneta.Opacity = 1;
            yendo = delegate { double u = r.ElapsedMilliseconds / 420.0; if (u >= 1) { NoSeVa(); return; } camioneta.Opacity = 1 - Ss(0, 1, u); final.Opacity = conFinal ? 1 - Ss(0, 1, u) : 0; }; CompositionTarget.Rendering += yendo;
        }
        void Quieta() { Cuadro(Dura, false); }

        // El auto leído. entra: llega andando los últimos metros; si no, aparece parado
        readonly Dictionary<string, AutoEnGarage> hechos = new Dictionary<string, AutoEnGarage>(); int pedido;
        public bool Preparando { get; private set; }      // todavía se está armando el auto
        public void PonerAuto(string id, bool entra) { PonerAuto(id, entra, false); }
        public void PonerAuto(string id, bool entra, bool yaMismo)
        {
            Preparando = false; if (string.IsNullOrEmpty(id)) { pedido++; Auto = null; Parar(); autos.Children.Clear(); return; }
            if (Auto != null && Auto.Id == id && !entra) return;
            var im = Imagenes.Buscar(id); int este = ++pedido; AutoEnGarage a;
            if (im == null) { PonerAuto("", false); return; }
            if (hechos.TryGetValue(id, out a) || yaMismo) { if (a == null) a = AutoEnGarage.Armar(im); Llega(id, a, entra); return; }
            Preparando = true; var d = Dispatcher;      // prepararlo lleva un rato: se hace aparte y la ventana no se traba
            ThreadPool.QueueUserWorkItem(delegate { AutoEnGarage x = null; try { x = AutoEnGarage.Armar(im); } catch (Exception) { } d.BeginInvoke(new Action(delegate { if (este == pedido) Llega(id, x, entra); })); });
        }
        public event Action Cambio;      // ya está el auto
        void Llega(string id, AutoEnGarage a, bool entra)
        {
            Preparando = false; Parar(); autos.Children.Clear(); Auto = a; if (a == null) { if (Cambio != null) Cambio(); return; }
            if (hechos.Count > 4) hechos.Clear(); hechos[id] = a; double e = a.M.Ancho / 1280;
            var c = new Canvas { Width = a.M.Ancho, Height = a.M.Ancho * .625 }; Canvas.SetLeft(c, a.M.X); Canvas.SetTop(c, a.M.Y); c.Children.Add(Foto(a.Piso, 0, 0, a.M.Ancho, a.M.Ancho * .625)); c.Children.Add(Foto(a.Cuerpo, 0, 0, a.M.Ancho, a.M.Ancho * .5625));
            for (int i = 0; i < a.Ruedas.Length; i++) { var r = a.Lugares[i]; var f = Foto(a.Ruedas[i], r.X * e, r.Y * e, r.Width * e, r.Height * e); f.Visibility = Visibility.Collapsed; c.Children.Add(f); }
            autos.Children.Add(c); if (Cambio != null) Cambio(); carteles.InvalidateVisual();
            if (entra && IsVisible) Entra(c, a);
        }

        EventHandler andando; Canvas elQueEntra;
        void Parar() { if (andando != null) { CompositionTarget.Rendering -= andando; andando = null; } if (elQueEntra != null) { CuadroAuto(elQueEntra, null, 1, 1); elQueEntra = null; } carteles.Opacity = 1; }
        public const double DuraAuto = 1250;
        void Entra(Canvas c, AutoEnGarage a)
        {
            var r = Stopwatch.StartNew(); elQueEntra = c; CuadroAuto(c, a, 0, 0);
            andando = delegate { double t = r.ElapsedMilliseconds; if (t > DuraAuto + 700) { Parar(); return; } CuadroAuto(c, a, t / DuraAuto, (t - DuraAuto) / 1000); }; CompositionTarget.Rendering += andando;
        }
        // Para las pruebas: el auto a una parte del camino (0 a 1)
        public void AutoEn(double parte) { Parar(); if (Auto != null && autos.Children.Count > 0) CuadroAuto((Canvas)autos.Children[0], Auto, parte, parte < 1 ? -1 : 9); }
        void CuadroAuto(Canvas c, AutoEnGarage a, double u, double x)
        {
            u = Cl(u); bool listo = u >= 1 && x > .6 || a == null;
            for (int i = 2; i < c.Children.Count; i++)
            {
                var f = (Image)c.Children[i]; Ver(f, !listo && u < 1); if (listo || u >= 1) continue;
                double[] r = a.M.Ruedas[i - 2]; f.RenderTransformOrigin = new Point(.5, .5); f.RenderTransform = Gira(2.6 * (1 - u) * (1 - u) / .32, r[2] / r[3]);
            }
            if (listo) { c.RenderTransform = Transform.Identity; c.Opacity = 1; carteles.Opacity = 1; return; }
            // Frena parejo: la distancia que falta baja con el cuadrado del tiempo. Al parar, cabecea apenas
            double m = 2.6 * (1 - u) * (1 - u), cab = u < 1 ? Ss(0, .25, u) : Math.Exp(-x / .2) * Math.Cos(x * 9.7), s = 1 / (1 + m / (2.1 * a.M.Lejos)); c.Opacity = Ss(0, .28, u); carteles.Opacity = Ss(0, .35, x);
            c.RenderTransform = Hacia(s, FugaX - a.M.X, FugaY - a.M.Y, -.22 * cab);
        }
        static Transform Hacia(double s, double x, double y, double grados) { var m = Matrix.Identity; m.ScaleAt(s, s, x, y); m.RotateAt(grados, x, y); var t = new MatrixTransform(m); t.Freeze(); return t; }
        // Una rueda vista de costado es un óvalo: se la vuelve redonda, se la gira y se la vuelve a achatar
        static Transform Gira(double vueltas, double q) { var m = Matrix.Identity; m.Scale(1 / q, 1); m.Rotate(vueltas * 180 / Math.PI); m.Scale(q, 1); var t = new MatrixTransform(m); t.Freeze(); return t; }

        // -------------------------------------------------- tapar el fondo cuando arriba hay mucho para leer
        double veloA; EventHandler tapando;
        public double Velo { get { return veloA; } }
        public void Tapar(double cuanto, bool deGolpe)
        {
            cuanto = Cl(cuanto); if (Math.Abs(cuanto - veloA) < .004 && !deGolpe) return; veloA = cuanto; if (tapando != null) { CompositionTarget.Rendering -= tapando; tapando = null; }
            if (deGolpe) { velo.Opacity = cuanto; carteles.Visibility = cuanto > .5 ? Visibility.Hidden : Visibility.Visible; return; }
            double de = velo.Opacity; var r = Stopwatch.StartNew();
            tapando = delegate { double u = Cl(r.ElapsedMilliseconds / 180.0); velo.Opacity = de + (cuanto - de) * u; if (u >= 1) { CompositionTarget.Rendering -= tapando; tapando = null; } };
            carteles.Visibility = cuanto > .5 ? Visibility.Hidden : Visibility.Visible; CompositionTarget.Rendering += tapando;
        }

        // -------------------------------------------------- la entrada, una vez, al abrir la app
        UIElement[] lado, arribas, textos, abajo; MarcaEntrada marca; Action alTerminar; EventHandler entrando; Stopwatch relojE;
        // Falta andar, en metros: viene parejo a 25 km/h y frena siempre igual hasta parar. De ahí salen el tamaño, el lugar y las vueltas de las ruedas
        static double Falta(double t) { double a = Vel * 1000 / (Frena - TF); return t >= Frena ? 0 : t > TF ? a * Math.Pow((Frena - t) / 1000, 2) / 2 : a * Math.Pow((Frena - TF) / 1000, 2) / 2 + Vel * (TF - Math.Max(t, T0)) / 1000; }
        static double Tubo(double t) { return t < 0 ? 0 : t < 60 ? .85 * t / 60 : t < 120 ? .85 - .7 * (t - 60) / 60 : t < 170 ? .15 + .6 * (t - 120) / 50 : t < 215 ? .75 - .45 * (t - 170) / 45 : Cl(.3 + .7 * (t - 215) / 120); }

        public bool Entrada(UIElement[] lado, UIElement[] arribas, UIElement[] textos, UIElement[] abajo, MarcaEntrada marca, Action alTerminar)
        {
            Armar(); if (!HayFondo || !HayCamioneta || Entrando) return false;
            this.lado = lado; this.arribas = arribas; this.textos = textos; this.abajo = abajo; this.marca = marca; this.alTerminar = alTerminar; Mostrar("camioneta", true);
            for (int i = 0; i < 5; i++) if (luces[i].Source == null) luces[i].Source = Dame(Tandas[i]) ?? Abrir(Path.Combine(dirGarage, Tandas[i]));      // después de la primera vez se sacan de la memoria
            Entrando = true; Cuadro(0, true); return true;
        }
        public string ComoFue { get; private set; }      // cuánto tardó, y si se salteó por lenta
        public void Andar()
        {
            if (!Entrando || entrando != null) return; relojE = Stopwatch.StartNew(); double t = 0, antes = 0; ComoFue = "";
            entrando = delegate
            {
                // Al abrir la ventana los primeros cuadros tardan: en vez de saltar, la entrada los espera. Después va con el reloj
                double real = relojE.ElapsedMilliseconds, paso = real - antes; if (paso < 1) return; antes = real; t += Math.Min(paso, t < 1300 ? 60 : 250);
                bool lenta = real > 3000 && t < 1300; ComoFue = (int)real + " ms" + (lenta ? ", salteada: la compu no llega a moverla" : "");
                if (t >= Dura || lenta) { Saltear(); return; }
                Cuadro(t, true);
            };
            CompositionTarget.Rendering += entrando;
        }
        public void Saltear()
        {
            if (!Entrando) return; if (entrando != null) { CompositionTarget.Rendering -= entrando; entrando = null; }
            Entrando = false; Cuadro(Dura, true); foreach (var g in new[] { lado, arribas, textos, abajo }) foreach (var x in g) { x.Opacity = 1; x.RenderTransform = Transform.Identity; } if (marca != null) { marca.Visibility = Visibility.Collapsed; if (marca.Fija != null) marca.Fija.Opacity = 1; }
            for (int i = 0; i < 5; i++) luces[i].Source = null; mb.Visibility = Visibility.Collapsed; if (listas != null) foreach (var n in new[] { "g0.jpg", "g1.jpg", "g2.jpg", "g3.jpg", "g4.jpg", "p/mb.png" }) listas.Remove(n);      // no se usan más
            Mostrar("camioneta", true); var a = alTerminar; alTerminar = null; if (a != null) a();
        }
        static void Pon(UIElement e, double op, double dx, double dy) { e.Opacity = op; e.RenderTransform = new TranslateTransform(dx, dy); }

        // Cómo se ve la entrada en un momento (en milésimas). Los tiempos son los de la maqueta elegida
        static readonly double[][] Puf = { new double[] { 600, 560, 0, 1.1 }, new double[] { 690, 585, 70, 1.35 }, new double[] { 1000, 520, 40, .8 }, new double[] { 640, 590, 150, 1.5 }, new double[] { 240, 560, 110, 1 } };
        public void Cuadro(double t, bool todo)
        {
            if (!HayCamioneta) return; bool fin = t >= Dura; double m0 = Falta(t), s = 1 / (1 + m0 / Largo), v = t < TF ? 1 : Cl((Frena - t) / (Frena - TF)), x = (t - Frena) / 1000;
            double cab = x > 0 ? Math.Exp(-x / .27) * Math.Cos(x * 2 * Math.PI * 1.55) : Ss(TF, TF + 260, t), gui = Ga(t, 3360, 60) + Ga(t, 3590, 70);
            if (todo)
            {
                double[] pr = { 420, 720, 1020, 1320, 1620 }; double en0 = Ss(2700, 3000, t), sube = Ss(0, 420, t); int tapa = 0;
                for (int i = 1; i < 6; i++) { double o = Tubo(t - pr[i - 1]); luces[i].Opacity = o; if (o >= 1) tapa = i; }
                luces[0].Opacity = 1; for (int i = 0; i < 6; i++) Ver(luces[i], i >= tapa && luces[i].Opacity > 0);
                final.Opacity = conFinal ? en0 : 0; Ver(final, conFinal && en0 > 0); velo.Opacity = Math.Max(1 - sube, 0);
                double tm = x > 0 ? Math.Exp(-x / .13) * Math.Sin(x * 46) * 1.1 : 0, z = 1.06 - .06 * Ss(0, 3300, t); var c = Matrix.Identity; c.ScaleAt(z, z, DW * .74, DH * .48); c.Translate(tm * .3, tm); camara.Matrix = c; oscInicio.Opacity = Ss(3500, 4200, t);
            }
            camioneta.RenderTransform = Hacia(s, FugaX - 424, FugaY - 241, 0); pi.Opacity = conFinal ? 1 - Ss(2960, 3200, t) : 1; Ver(pi, pi.Opacity > 0);
            var cb = Matrix.Identity; cb.Translate(0, 1.1 * cab); cb.Rotate(-.55 * cab); ca.RenderTransform = new MatrixTransform(cb);
            for (int i = 0; i < 2; i++) { Ver(ll[i], m0 > 0); if (m0 > 0) ll[i].RenderTransform = Gira(m0 / .445, rp[i][2] / rp[i][3]); }
            double mv = m0 > 0 ? v : 0; bool rapido = mv > .12 && mb.Source != null; Ver(mb, rapido); ru.Opacity = rapido ? 1 - .42 * mv : 1; ca.Opacity = rapido ? 1 - .42 * mv : 1;
            if (brillo != null) { brilloEn.X = -((1 - s) * 150 + 2) / 100 * 1610; brillo.Opacity = .10 + .22 * Ss(700, 2000, t) + .2 * gui; }
            hz.Opacity = Cl(.8 + gui * .2); lu.Opacity = 1;
            for (int i = 0; i < polvo.Length; i++)
            {
                double q = Cl((t - 2250 - Puf[i][2]) / 1700), k = Puf[i][3]; Ver(polvo[i], q > 0 && q < 1); if (q <= 0 || q >= 1) continue;
                polvo[i].Opacity = .17 * k * Ss(0, .15, q) * Math.Pow(1 - q, 1.5); Canvas.SetLeft(polvo[i], Puf[i][0] / 1280 * 700 - 95 - 34 * q - 8); Canvas.SetTop(polvo[i], Puf[i][1] / 800 * 437.5 - 75 - 16 * q);
                var g = Matrix.Identity; g.Rotate(i * 70 + q * 24); g.Scale(.4 + 1.3 * q * k, .4 + 1.3 * q * k); polvo[i].RenderTransform = new MatrixTransform(g);
            }
            if (!todo || fin || lado == null) return;
            // La marca aparece primero y después se va a su lugar, arriba a la izquierda. Ahí entran el menú, las barras y los textos
            double me = Ss(3600, 4100, t), en = Ss(500, 1150, t), a = Ss(3920, 4350, t); if (marca != null) { marca.Visibility = Visibility.Visible; marca.Poner(me, en, en * (1 - Ss(4180, 4300, t))); if (marca.Fija != null) marca.Fija.Opacity = Ss(4180, 4300, t); }
            foreach (var e in lado) Pon(e, a, -40 * (1 - a), 0); foreach (var e in arribas) Pon(e, a, 0, -24 * (1 - a));
            for (int i = 0; i < textos.Length; i++) { double k = Ss(3900 + i * 95, 4400 + i * 95, t); Pon(textos[i], k, 0, 10 * (1 - k)); } foreach (var e in abajo) Pon(e, Ss(4500, 5000, t), 0, 0);
        }
    }

    // El logo y el nombre que aparecen con la entrada y se van a la barra de arriba
    public class MarcaEntrada : FrameworkElement
    {
        public ImageSource Logo; public UIElement Fija; double m, corrido, op;
        public MarcaEntrada() { IsHitTestVisible = false; Visibility = Visibility.Collapsed; }
        public void Poner(double viaje, double entra, double opaca) { m = viaje; corrido = (1 - entra) * -14; op = opaca; Opacity = op; InvalidateVisual(); }
        protected override void OnRender(DrawingContext dc)
        {
            double h = ActualHeight, lw = 118 + (42 - 118) * m, lx = 74 + (17 - 74) * m + corrido * (1 - m), cy = h * .455 + (23 - h * .455) * m, fs = 38 + (15 - 38) * m, sep = 20 + (11 - 20) * m, lh = lw * 28 / 42;
            if (Logo != null) dc.DrawImage(Logo, new Rect(lx, cy - lh / 2, lw, lh));
            var t = Paleta.T("McKay CarScan", 38, Paleta.Texto, true); dc.PushTransform(new MatrixTransform(fs / 38, 0, 0, fs / 38, lx + lw + sep, cy - t.Height * fs / 38 / 2)); dc.DrawText(t, new Point(0, 0)); dc.Pop();
        }
    }

    // Los carteles sobre el auto: cada computadora o pieza en su lugar, con su línea. Los textos no crecen con la ventana
    public class Carteles : FrameworkElement
    {
        internal Garage De; public double Tope = 34, TextoHasta = 0; List<CartelGarage> lista = new List<CartelGarage>(); bool cables; double texto = 372;
        public Carteles() { IsHitTestVisible = false; }
        public void Poner(IList<CartelGarage> l, bool conCables, double anchoTexto) { lista = l == null ? new List<CartelGarage>() : new List<CartelGarage>(l); cables = conCables; texto = anchoTexto; InvalidateVisual(); }
        public int Cuantos { get { return lista.Count; } }
        public List<string> Textos { get { var r = new List<string>(); foreach (var c in lista) r.Add(c.Titulo + ": " + c.Detalle); return r; } }
        public int Dibujados { get; private set; }      // los que entraron; con la ventana chica no se muestran

        class Puesto { public CartelGarage C; public Point En; public string Col; public FormattedText A, B; public double X; public double W { get { return Math.Max(A.Width, B.Width); } } }
        static Point? Donde(AutoEnGarage a, string k) { double[] p; return a.Puntos.TryGetValue(k, out p) ? new Point(p[0] * 1280, p[1] * 720) : (Point?)null; }
        // En una fila: cada uno cerca de su punto, sin pisarse y sin salirse
        static void Repartir(List<Puesto> l, double de, double a)
        {
            l.Sort(delegate(Puesto x, Puesto y) { return x.En.X.CompareTo(y.En.X); }); double x0 = de;
            for (int i = 0; i < l.Count; i++) { l[i].X = Math.Max(x0 + l[i].W / 2, l[i].X); x0 = l[i].X + l[i].W / 2 + 20; }
            double x1 = a; for (int i = l.Count - 1; i >= 0; i--) { l[i].X = Math.Min(x1 - l[i].W / 2, l[i].X); x1 = l[i].X - l[i].W / 2 - 20; }
        }

        protected override void OnRender(DrawingContext dc)
        {
            Dibujados = 0; var a = De == null ? null : De.Auto; if (a == null || lista.Count == 0 || De.Muestra != a.Id) return; var z = De.Contenido; if (z.Width < 640 || z.Height < 330) return;
            double e = a.M.Ancho / 1280; Func<double, double, Point> P = delegate(double x, double y) { return De.EnPantalla(a.M.X + x * e, a.M.Y + y * e); };
            double izq = P(a.M.Desde, 0).X, der = P(a.M.Hasta, 0).X, techo = P(0, 75).Y, piso = P(0, a.M.Apoyos[1].Y).Y, fin = z.Left + 34 + texto; List<Puesto> arr = new List<Puesto>(), aba = new List<Puesto>(), lad = new List<Puesto>(); var todos = new List<Puesto>();
            foreach (var c in lista)
            {
                var q = Donde(a, c.Lugar); if (q == null) continue; string col = Paleta.Nivel(c.Nivel); bool normal = c.Nivel != "problema" && c.Nivel != "atencion"; if (normal && c.Nivel != "ok") col = "#B9CBD4";
                var p = new Puesto { C = c, En = P(q.Value.X, q.Value.Y), Col = col, A = Paleta.T(c.Titulo, c.Grande ? 20 : 17, normal ? Paleta.Texto : col, true), B = Paleta.T(c.Detalle, 13.5, Paleta.Texto2, false) }; p.A.MaxTextWidth = p.B.MaxTextWidth = 230; p.B.MaxLineCount = 2; p.B.Trimming = TextTrimming.CharacterEllipsis; p.X = p.En.X; todos.Add(p);
                double fx = q.Value.X / 1280; bool sube = c.Lugar == "motor" || c.Lugar == "bateria" || c.Lugar == "c-motor" || c.Lugar == "c-tablero" || c.Lugar == "airbag" || c.Lugar == "c-airbag" || c.Lugar == "refrigeracion";
                if (fx < .30 && c.Lugar.StartsWith("c-", StringComparison.Ordinal) && izq - 24 - p.W > (TextoHasta > 0 ? z.Left + 20 : fin + 8) /* la lista de al lado no se tapa */ && TextoHasta < z.Bottom - 130) lad.Add(p); else if (sube) arr.Add(p); else aba.Add(p);
            }
            double yA = Math.Max(z.Top + Tope, techo - 66), yB = Math.Min(z.Bottom - 46, piso + 34); if (arr.Count > 0) { double med = (P(500, 0).X + P(900, 0).X) / 2; foreach (var p in arr) p.X += (p.En.X - med) * .7; }
            foreach (var p in aba) p.X += (p.En.X - (izq + der) / 2) * .35;
            Repartir(arr, Math.Max(fin + 14, z.Left + 34), z.Right - 26); Repartir(aba, TextoHasta > 0 ? z.Left + 34 : fin + 14, z.Right - 26);
            if (cables && todos.Count > 1)
            {
                var o = new List<Puesto>(todos); string[] orden = { "c-frenos", "c-motor", "c-direccion", "c-caja", "c-tablero", "c-airbag", "c-carroceria" }; o.Sort(delegate(Puesto x, Puesto y) { return Array.IndexOf(orden, x.C.Lugar).CompareTo(Array.IndexOf(orden, y.C.Lugar)); });
                var cable = new Pen(Paleta.P("#DFF0F7", .5), 1.6); for (int i = 1; i < o.Count; i++) dc.DrawLine(cable, o[i - 1].En, o[i].En);
            }
            foreach (var p in arr) { double y = yA; Linea(dc, p, new Point(p.X, y + p.A.Height + p.B.Height + 5), 14); Texto(dc, p, p.X - p.A.Width / 2, p.X - p.B.Width / 2, y); }
            foreach (var p in aba) { Linea(dc, p, new Point(p.X, yB - 3), -18); Texto(dc, p, p.X - p.A.Width / 2, p.X - p.B.Width / 2, yB); }
            double yl = Math.Max(TextoHasta, techo + (piso - techo) * .66); foreach (var p in lad) { double x = izq - 24; var g = new Pen(Raya(p), 1.3); dc.DrawLine(g, new Point(x + 8, yl + 13), new Point(x + 40, yl + 13)); dc.DrawLine(g, new Point(x + 40, yl + 13), p.En); Texto(dc, p, x - p.A.Width, x - p.B.Width, yl); yl += 54; }
            foreach (var p in todos) { bool mal = p.C.Nivel == "problema" || p.C.Nivel == "atencion"; double r = mal ? 15 : 10; dc.DrawEllipse(Paleta.P(p.Col, .16), new Pen(Paleta.P(p.Col), 1.5), p.En, r, r); dc.DrawEllipse(Paleta.P(p.Col), null, p.En, 4.6, 4.6); Dibujados++; }
        }
        static Brush Raya(Puesto p) { return p.C.Nivel == "problema" || p.C.Nivel == "atencion" ? Paleta.P(p.Col) : Paleta.P("#B9CBD4"); }
        static void Linea(DrawingContext dc, Puesto p, Point de, double baja) { var g = new Pen(Raya(p), 1.3); var m = new Point(de.X, de.Y + baja); dc.DrawLine(g, de, m); dc.DrawLine(g, m, p.En); }
        // Con un borde oscuro, para que se lea arriba de cualquier cosa
        static void Texto(DrawingContext dc, Puesto p, double xa, double xb, double y)
        {
            var g = new Pen(Paleta.P("#04070A", .72), 4) { LineJoin = PenLineJoin.Round }; dc.DrawGeometry(null, g, p.A.BuildGeometry(new Point(xa, y))); dc.DrawGeometry(null, g, p.B.BuildGeometry(new Point(xb, y + p.A.Height)));
            dc.DrawText(p.A, new Point(xa, y)); dc.DrawText(p.B, new Point(xb, y + p.A.Height));
        }
    }
}

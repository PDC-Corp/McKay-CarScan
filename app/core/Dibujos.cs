// MCKAY CARSCAN - Dibujos: auto en estilo "plano técnico", piezas, relojes, gráficos, tablero y mapa de computadoras.
// Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE).
// Todo se dibuja con WPF a partir de los datos reales de la revisión; el auto usa una imagen de referencia (ver Imagenes.cs) y, si falta, el plano.
// Necesita PresentationCore, PresentationFramework, WindowsBase y System.Xaml.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace McKayCarScan
{
    public static class Paleta
    {
        public static Color C(string hex) { return (Color)ColorConverter.ConvertFromString(hex); }
        public static SolidColorBrush P(string hex) { var b = new SolidColorBrush(C(hex)); b.Freeze(); return b; }
        public static SolidColorBrush P(string hex, double alfa) { var c = C(hex); c.A = (byte)Math.Round(255 * alfa); var b = new SolidColorBrush(c); b.Freeze(); return b; }
        public const string Linea = "#66ADF0", Azul = "#4A9BE8", Texto = "#EEF2F5", Texto2 = "#CBD3DA", Mudo = "#A3AEB8", Tarjeta = "#151A1F", Fondo = "#0B0F12", Pista = "#252D35";
        public static string Nivel(string n) { return n == "problema" ? "#F2756A" : n == "atencion" ? "#E5A84A" : n == "ok" ? "#3CC48E" : n == "leido" ? "#4A9BE8" : n == "leyendo" ? "#CBD3DA" : "#8F99A4"; }
    }

    // Una tarjeta de la pantalla «Piezas», con su miniatura ya pintada (g apagada, v bien, a revisar, r falla)
    public class CartaPieza
    {
        static readonly Dictionary<string, ImageSource> fotos = new Dictionary<string, ImageSource>();
        public string Id { get; set; }
        public string Titulo { get; set; }
        public string Pie { get; set; }
        public string Color { get; set; }
        public string Etiqueta { get { return "pieza|" + Id; } }
        public ImageSource Foto
        {
            get
            {
                ImageSource f; string k = Id + "-" + Color;
                if (!fotos.TryGetValue(k, out f)) fotos[k] = f = Imagenes.Abrir(System.IO.Path.Combine(Piezas.Carpeta, "mini", k + ".jpg"));
                return f;
            }
        }
    }

    public static class Dibujos
    {
        static TextBlock T(string s, double tam, string color, bool negrita)
        {
            return new TextBlock { Text = s, FontSize = tam, Foreground = Paleta.P(color), FontWeight = negrita ? FontWeights.SemiBold : FontWeights.Normal, FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI") };
        }
        static void En(Canvas c, UIElement e, double x, double y) { Canvas.SetLeft(e, x); Canvas.SetTop(e, y); c.Children.Add(e); }
        static Polygon Poli(IList<Point> pts, Brush relleno, Brush borde, double grosor)
        {
            var p = new Polygon { Fill = relleno, Stroke = borde, StrokeThickness = grosor, StrokeLineJoin = PenLineJoin.Round };
            foreach (var x in pts) p.Points.Add(x);
            return p;
        }

        // ---------------------------------------------------------------- Planos (auto y motor) ----
        // Los dibujos están en app\datos\dibujos\*.txt (los genera herramientas\dibujos\generar.py, que también hace la vista previa).
        public static string Carpeta = "";
        class Figura { public string Tipo, Estilo, Zona; public List<Point> Pts = new List<Point>(); }
        class Plano { public double W = 800, H = 300; public List<Figura> Figs = new List<Figura>(); public List<Figura> Anclas = new List<Figura>(); }
        static readonly Dictionary<string, Plano> planos = new Dictionary<string, Plano>();

        static Plano Cargar(string nombre)
        {
            Plano p;
            if (planos.TryGetValue(nombre, out p)) return p;
            p = new Plano();
            string f = System.IO.Path.Combine(Carpeta, nombre + ".txt");
            if (System.IO.File.Exists(f))
            {
                var ci = CultureInfo.InvariantCulture;
                foreach (var l0 in System.IO.File.ReadAllLines(f))
                {
                    var t = l0.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                    if (t.Length == 0 || t[0].StartsWith("#")) continue;
                    if (t[0] == "tam") { p.W = double.Parse(t[1], ci); p.H = double.Parse(t[2], ci); continue; }
                    var fg = new Figura { Tipo = t[0] };
                    int desde;
                    if (t[0] == "ancla") { fg.Zona = t[1]; fg.Estilo = t[3]; desde = 2; }
                    else { fg.Estilo = t[1]; fg.Zona = t[2]; desde = 3; }
                    int hasta = t[0] == "ancla" ? 3 : t.Length;
                    for (int k = desde; k < hasta; k++)
                    {
                        var xy = t[k].Split(',');
                        fg.Pts.Add(new Point(double.Parse(xy[0], ci), double.Parse(xy[1], ci)));
                    }
                    if (t[0] == "ancla") p.Anclas.Add(fg); else p.Figs.Add(fg);
                }
            }
            planos[nombre] = p;
            return p;
        }

        static Shape Forma(Figura f)
        {
            if (f.Tipo == "elipse")
            {
                var e = new Ellipse { Width = f.Pts[1].X * 2, Height = f.Pts[1].Y * 2 };
                Canvas.SetLeft(e, f.Pts[0].X - f.Pts[1].X); Canvas.SetTop(e, f.Pts[0].Y - f.Pts[1].Y);
                return e;
            }
            if (f.Tipo == "linea")
            {
                var pl = new Polyline { StrokeLineJoin = PenLineJoin.Round, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round };
                foreach (var q in f.Pts) pl.Points.Add(q);
                return pl;
            }
            var pg = new Polygon { StrokeLineJoin = PenLineJoin.Round };
            foreach (var q in f.Pts) pg.Points.Add(q);
            return pg;
        }

        // Pinta una figura según su estilo; si es una pieza con zona y la zona tiene datos, va con el color del nivel
        static void Estilo(Shape s, Figura f, string nivel)
        {
            string e = f.Estilo, AZ = Paleta.Azul, LI = Paleta.Linea;
            Brush relleno = null, borde = null; double grosor = 1; DoubleCollection guiones = null;
            if (e.StartsWith("cara:")) { double luz = double.Parse(e.Substring(5), CultureInfo.InvariantCulture); relleno = Paleta.P(AZ, 0.05 + 0.12 * luz); borde = Paleta.P(AZ, 0.55); }
            else if (e.StartsWith("macizo-") || e.StartsWith("tapa-"))
            {
                string cara = e.Substring(e.IndexOf('-') + 1);
                bool tapa = e.StartsWith("tapa-");
                relleno = Paleta.P(cara == "techo" ? (tapa ? "#30506E" : "#2A3F55") : cara == "lado" ? (tapa ? "#203347" : "#1B2836") : (tapa ? "#284058" : "#223246"));
                borde = Paleta.P(LI, 0.85); grosor = 1.2;
            }
            else switch (e)
            {
                case "sombra": relleno = new RadialGradientBrush(Color.FromArgb(140, 0, 0, 0), Color.FromArgb(0, 0, 0, 0)); break;
                case "cuerpo-lejos": borde = Paleta.P(AZ, 0.4); grosor = 1.1; break;
                case "cuerpo-cerca": relleno = Paleta.P(AZ, 0.09); borde = Paleta.P(LI, 0.95); grosor = 1.6; break;
                case "vidrio": relleno = Paleta.P(AZ, 0.2); borde = Paleta.P(LI, 0.8); break;
                case "detalle": borde = Paleta.P(LI, 0.55); grosor = 0.9; break;
                case "detalle-lleno": relleno = Paleta.P(LI, 0.6); break;
                case "faro": relleno = Paleta.P("#E6EAEE", 0.75); borde = Paleta.P(LI, 0.9); grosor = 0.8; break;
                case "trasera": relleno = Paleta.P("#F2756A", 0.8); break;
                case "rueda-lejos": borde = Paleta.P(AZ, 0.35); grosor = 1.1; break;
                case "rueda": relleno = Paleta.P(Paleta.Fondo); borde = Paleta.P(LI); grosor = 1.6; break;
                case "llanta": borde = Paleta.P(AZ, 0.7); break;
                case "caño": borde = Paleta.P(AZ, 0.45); grosor = 2.2; break;
                case "red": borde = Paleta.P(AZ, 0.35); guiones = new DoubleCollection { 3, 3 }; break;
                case "polea": relleno = Paleta.P("#1B2836"); borde = Paleta.P(LI, 0.85); grosor = 1.2; break;
                case "biela": borde = Paleta.P(LI, 0.7); grosor = 2; break;
                default: relleno = Paleta.P(AZ, 0.08); borde = Paleta.P(AZ, 0.4); guiones = new DoubleCollection { 3, 2 }; break;   // pieza, cilindro, pistón
            }
            if (nivel != null && nivel != "info")
            {
                string col = Paleta.Nivel(nivel);
                if (e == "caño" || e == "red") { borde = Paleta.P(col, 0.9); guiones = null; }
                else { relleno = Paleta.P(col, e == "cilindro" ? 0.25 : e == "piston" ? 0.55 : 0.35); borde = Paleta.P(col); guiones = null; grosor = Math.Max(grosor, 1.2); }
            }
            s.Fill = relleno; s.Stroke = borde; s.StrokeThickness = grosor;
            if (guiones != null) s.StrokeDashArray = guiones;
        }

        static Canvas DibujarPlano(Plano p, Func<string, string> nivelDe, double arriba, double abajoExtra)
        {
            var c = new Canvas { Width = p.W, Height = p.H + arriba + abajoExtra };
            var capa = new Canvas { Width = p.W, Height = p.H };
            Canvas.SetTop(capa, arriba);
            c.Children.Add(capa);
            foreach (var f in p.Figs)
            {
                var s = Forma(f);
                Estilo(s, f, f.Zona == "-" ? null : nivelDe(f.Zona));
                capa.Children.Add(s);
            }
            return c;
        }

        static void Brillo(Canvas c, double x, double y, string col, double r)
        {
            var cc = Paleta.C(col);
            var e = new Ellipse { Width = r * 2, Height = r * 2, IsHitTestVisible = false, Fill = new RadialGradientBrush(Color.FromArgb(140, cc.R, cc.G, cc.B), Color.FromArgb(0, cc.R, cc.G, cc.B)) };
            En(c, e, x - r, y - r);
            En(c, new Ellipse { Width = 7, Height = 7, Fill = Paleta.P(col) }, x - 3.5, y - 3.5);
        }

        // Auto con imagen: cada zona que el auto informó lleva un punto y su etiqueta (arriba o abajo, sin pisarse)
        class Rotulo { public Border Caja; public double X, Y, W, H, Izq; public string Color; public bool Arriba; }
        static readonly string[] ZonasArriba = { "motor", "bateria", "airbag", "red" };
        static FrameworkElement AutoFoto(AutoImagen im, ImageSource foto, IList<ZonaAuto> zonas, double letra)
        {
            const double W = 800, H = 450;
            var c = new Canvas { Width = W, Height = H };
            var img = new Image { Source = foto, Width = W, Height = H, Stretch = Stretch.Fill };
            RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality);
            c.Children.Add(img);
            var todos = new List<Rotulo>();
            if (zonas != null) foreach (var z in zonas)
            {
                Point q;
                if (z.Nivel == "info" || !im.Puntos.TryGetValue(z.Id, out q)) continue;
                string col = Paleta.Nivel(z.Nivel);
                var caja = new Border { Background = Paleta.P(z.Nivel == "problema" ? "#3A2023" : z.Nivel == "atencion" ? "#2E2517" : z.Nivel == "leido" ? "#12222F" : z.Nivel == "leyendo" ? "#212932" : "#14251F"), BorderBrush = Paleta.P(col, 0.85), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8), Padding = new Thickness(13, 5, 13, 6), Child = T(z.Nombre, 13.5 * letra, z.Nivel == "problema" ? "#F9B4AD" : z.Nivel == "atencion" ? "#F0C987" : z.Nivel == "leido" ? "#A9D2F8" : z.Nivel == "leyendo" ? "#EEF2F5" : "#8FE3BE", true), ToolTip = z.Detalle };
                caja.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                var r = new Rotulo { Caja = caja, X = q.X * W, Y = q.Y * H, W = caja.DesiredSize.Width, H = caja.DesiredSize.Height, Color = col, Arriba = Array.IndexOf(ZonasArriba, z.Id) >= 0 };
                r.Izq = r.X - r.W / 2;
                todos.Add(r);
            }
            foreach (bool arriba in new[] { true, false })
            {
                var g = todos.FindAll(delegate(Rotulo r) { return r.Arriba == arriba; });
                g.Sort(delegate(Rotulo a, Rotulo b) { return a.X.CompareTo(b.X); });
                const double aire = 10, borde = 14;
                for (int vuelta = 0; vuelta < 60; vuelta++)
                {
                    for (int i = 0; i + 1 < g.Count; i++)
                    {
                        double falta = g[i].Izq + g[i].W + aire - g[i + 1].Izq;
                        if (falta > 0) { g[i].Izq -= falta / 2; g[i + 1].Izq += falta / 2; }
                    }
                    foreach (var r in g) r.Izq = Math.Min(Math.Max(r.Izq, borde), W - borde - r.W);
                }
            }
            // primero las líneas y los puntos, después las etiquetas
            foreach (var r in todos)
            {
                double yt = r.Arriba ? 12 : H - 14 - r.H;
                double xl = Math.Min(Math.Max(r.X, r.Izq + 12), r.Izq + r.W - 12);
                c.Children.Add(new Line { X1 = r.X, Y1 = r.Y, X2 = xl, Y2 = r.Arriba ? yt + r.H : yt, Stroke = Paleta.P(r.Color, 0.9), StrokeThickness = 1.2 });
                En(c, new Ellipse { Width = 22, Height = 22, Fill = Paleta.P(r.Color, 0.28) }, r.X - 11, r.Y - 11);
                En(c, new Ellipse { Width = 11, Height = 11, Fill = Paleta.P(r.Color), Stroke = Paleta.P("#0B0F12", 0.55), StrokeThickness = 1 }, r.X - 5.5, r.Y - 5.5);
                En(c, r.Caja, r.Izq, yt);
            }
            return new Viewbox { Child = c, Stretch = Stretch.Uniform, StretchDirection = StretchDirection.Both };
        }

        public static FrameworkElement Auto(string tipo, IList<ZonaAuto> zonas) { return Auto(tipo, zonas, 1); }
        public static FrameworkElement Auto(string tipo, IList<ZonaAuto> zonas, double letra)
        {
            var im = Imagenes.Buscar(tipo);
            if (im != null)
            {
                var foto = Imagenes.Foto(tipo);
                if (foto != null) return AutoFoto(im, foto, zonas, letra);
                tipo = tipo.StartsWith("pickup") ? "pickup" : tipo.StartsWith("suv") || tipo == "todoterreno" ? "suv" : tipo.StartsWith("auto") ? "hatchback" : tipo == "furgon" || tipo == "utilitario-chico" ? "utilitario" : "sedan";
            }
            string nombre = Array.IndexOf(new[] { "pickup", "pickupchica", "hatchback", "suv", "utilitario" }, tipo) >= 0 ? tipo : "sedan";
            var p = Cargar(nombre);
            var porId = new Dictionary<string, ZonaAuto>();
            if (zonas != null) foreach (var z in zonas) porId[z.Id] = z;
            Func<string, string> nivelDe = delegate(string id) { ZonaAuto z; return porId.TryGetValue(id, out z) ? z.Nivel : "info"; };
            const double arriba = 40;
            var c = DibujarPlano(p, nivelDe, arriba, 40);
            // etiquetas: una fila arriba y otra abajo, ordenadas de izquierda a derecha para que no se pisen
            foreach (var lado in new[] { "arriba", "abajo" })
            {
                var grupo = new List<Figura>();
                foreach (var a in p.Anclas) if (a.Estilo == lado && nivelDe(a.Zona) != "info") grupo.Add(a);
                grupo.Sort(delegate(Figura a, Figura b) { return a.Pts[0].X.CompareTo(b.Pts[0].X); });
                double xMin = 4, yFila = lado == "arriba" ? 4 : p.H + arriba + 40 - 30;
                foreach (var a in grupo)
                {
                    var z = porId[a.Zona];
                    string col = Paleta.Nivel(z.Nivel);
                    double x = a.Pts[0].X, y = a.Pts[0].Y + arriba;
                    Brillo(c, x, y, col, 34);
                    var t = T(z.Nombre, 13, col, true);
                    var et = new Border { Background = Paleta.P(Paleta.Tarjeta, 0.95), BorderBrush = Paleta.P(col), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(6), Padding = new Thickness(8, 3, 8, 4), Child = t, ToolTip = z.Detalle };
                    et.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                    double w = et.DesiredSize.Width, h = et.DesiredSize.Height;
                    double lx = Math.Min(Math.Max(x - w / 2, xMin), p.W - w - 4);
                    xMin = lx + w + 8;
                    double ly = lado == "arriba" ? yFila : yFila;
                    c.Children.Add(new Line { X1 = x, Y1 = y, X2 = lx + w / 2, Y2 = lado == "arriba" ? ly + h : ly, Stroke = Paleta.P(col, 0.9), StrokeThickness = 1.1 });
                    En(c, et, lx, ly);
                }
            }
            return new Viewbox { Child = c, Stretch = Stretch.Uniform, StretchDirection = StretchDirection.Both };
        }

        // ---------------------------------------------------------------- Piezas ----
        // Cada pieza es una imagen en gris (app\datos\piezas\*.jpg) y, encima, el recorte de cada parte de la que el auto dijo algo (verde, ámbar o rojo)
        class Capa { public string Parte, Color; public double X, Y, W, H, Ax, Ay; }
        class Lamina { public double W = 800, H = 624; public Rect Vista = new Rect(0, 0, 800, 624), Pantalla = Rect.Empty; public ImageSource Base; public List<Capa> Capas = new List<Capa>(); }
        static readonly Dictionary<string, Lamina> laminas = new Dictionary<string, Lamina>();
        static readonly Dictionary<string, ImageSource> recortes = new Dictionary<string, ImageSource>();

        static ImageSource Recorte(string archivo)
        {
            ImageSource s;
            if (!recortes.TryGetValue(archivo, out s)) { s = Imagenes.Abrir(System.IO.Path.Combine(Piezas.Carpeta, archivo)); recortes[archivo] = s; }
            return s;
        }

        static Lamina LeerLamina(string id)
        {
            Lamina l;
            if (laminas.TryGetValue(id, out l)) return l;
            l = new Lamina { Base = Recorte(id + ".jpg") };
            string f = System.IO.Path.Combine(Piezas.Carpeta, id + ".txt");
            if (l.Base == null || !System.IO.File.Exists(f)) return null;
            var ci = CultureInfo.InvariantCulture;
            foreach (var r in System.IO.File.ReadAllLines(f))
            {
                var t = r.Split(' ');
                if (t[0] == "tam") { l.W = double.Parse(t[1], ci); l.H = double.Parse(t[2], ci); }
                else if (t[0] == "vista" || t[0] == "pantalla") { var q = new Rect(double.Parse(t[1], ci), double.Parse(t[2], ci), double.Parse(t[3], ci), double.Parse(t[4], ci)); if (t[0] == "vista") l.Vista = q; else l.Pantalla = q; }
                else if (t.Length >= 8) l.Capas.Add(new Capa { Parte = t[0], Color = t[1], X = double.Parse(t[2], ci), Y = double.Parse(t[3], ci), W = double.Parse(t[4], ci), H = double.Parse(t[5], ci), Ax = double.Parse(t[6], ci), Ay = double.Parse(t[7], ci) });
            }
            laminas[id] = l;
            return l;
        }

        // Las partes que se prendieron de verdad (para las pruebas): "cil2:a"
        public static readonly List<string> Prendidas = new List<string>();

        public static FrameworkElement Pieza(PiezaVista v) { return Pieza(v, 1); }
        public static FrameworkElement Pieza(PiezaVista v, double letra)
        {
            Prendidas.Clear();
            var l = v.HayImagen ? LeerLamina(v.Imagen) : null;
            if (l == null) return null;
            var c = new Canvas { Width = l.Vista.Width, Height = l.Vista.Height, ClipToBounds = true, Background = Paleta.P("#15191D") };
            var capa = new Canvas { Width = l.W, Height = l.H }; En(c, capa, -l.Vista.X, -l.Vista.Y);
            Action<ImageSource, double, double, double, double> pegar = delegate(ImageSource s, double x, double y, double w, double h)
            {
                if (s == null) return;
                var im = new Image { Source = s, Width = w, Height = h, Stretch = Stretch.Fill }; RenderOptions.SetBitmapScalingMode(im, BitmapScalingMode.HighQuality); En(capa, im, x, y);
            };
            pegar(l.Base, 0, 0, l.W, l.H);
            // Primero lo verde y después lo que falla, para que nada lo tape
            foreach (bool falla in new[] { false, true })
                foreach (var k in l.Capas)
                {
                    var p = v.Partes.Find(delegate(ParteVista x) { return x.Id == k.Parte; });
                    if (p == null || p.Nivel.Length == 0 || p.Falla != falla || k.Color != (p.Nivel == "problema" ? "r" : p.Nivel == "atencion" ? "a" : "v")) continue;
                    pegar(Recorte(v.Imagen + "-" + k.Parte + "-" + k.Color + ".png"), k.X, k.Y, k.W, k.H);
                    Prendidas.Add(k.Parte + ":" + k.Color);
                }
            if (v.EnPantalla.Length > 0 && !l.Pantalla.IsEmpty)
            {
                var sp = new StackPanel { Width = l.Pantalla.Width };
                var a = T(v.EnPantalla, v.EnPantalla.Length > 7 ? 23 : 27, "#EAF3F8", true); a.TextAlignment = TextAlignment.Center; sp.Children.Add(a);
                var b = T("km", 17, "#A9C3D0", false); b.TextAlignment = TextAlignment.Center; sp.Children.Add(b);
                sp.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                En(capa, sp, l.Pantalla.X, l.Pantalla.Y + (l.Pantalla.Height - sp.DesiredSize.Height) / 2);
            }
            // Carteles: el nombre de lo que falla. En motores e inyectores va el número de cada uno
            var puestos = new List<Rect>(); var hechas = new List<string>();
            foreach (bool falla in new[] { true, false })
                foreach (var k in l.Capas)
                {
                    var p = v.Partes.Find(delegate(ParteVista x) { return x.Id == k.Parte; });
                    if (k.Color != "a" || p == null || p.Falla != falla || hechas.Contains(p.Id)) continue;
                    bool numero = p.Corto.Length > 0;
                    if (!falla && !numero) continue;
                    if (v.Partes.Count == 1) continue;      // una sola parte: ya lo dice el título
                    hechas.Add(p.Id);
                    string col = p.Nivel == "problema" ? "#F2756A" : p.Nivel == "atencion" ? "#E5A84A" : p.Nivel == "ok" ? "#3CC48E" : "#8F99A4";
                    var caja = new Border { Background = Paleta.P(p.Nivel == "problema" ? "#3A2023" : p.Nivel == "atencion" ? "#2E2517" : p.Nivel == "ok" ? "#14251F" : "#212932"), BorderBrush = Paleta.P(col, falla ? 0.95 : 0.6), BorderThickness = new Thickness(1.4), CornerRadius = new CornerRadius(numero ? 15 : 9), Padding = numero ? new Thickness(9, 2, 9, 3) : new Thickness(12, 4, 12, 6), Child = T(numero ? p.Corto : p.Nombre.Split(new[] { " (" }, StringSplitOptions.None)[0], (falla ? 20 : 17) * letra, p.Nivel == "problema" ? "#F9B4AD" : p.Nivel == "atencion" ? "#F0C987" : p.Nivel == "ok" ? "#8FE3BE" : "#CBD3DA", true) };
                    caja.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                    double w = caja.DesiredSize.Width, h = caja.DesiredSize.Height, ax = k.Ax * l.W - l.Vista.X, ay = k.Ay * l.H - l.Vista.Y;
                    var q = new Rect(Math.Min(Math.Max(ax - w / 2, 8), l.Vista.Width - w - 8), Math.Max(6, ay - h - 16), w, h);
                    for (int i = 0; i < 12; i++) { bool choca = false; foreach (var o in puestos) if (o.IntersectsWith(q)) { choca = true; q.Y = o.Y - h - 5 >= 4 ? o.Y - h - 5 : o.Bottom + 5; } if (!choca) break; }
                    puestos.Add(q);
                    if (q.Bottom < ay - 2) c.Children.Add(new Line { X1 = ax, Y1 = ay, X2 = Math.Min(Math.Max(ax, q.X + 10), q.Right - 10), Y2 = q.Bottom, Stroke = Paleta.P(col, 0.8), StrokeThickness = 1.4 });
                    En(c, caja, q.X, q.Y);
                }
            return new Viewbox { Child = c, Stretch = Stretch.Uniform };
        }

        // Cuántas fallas de encendido contó el auto en cada cilindro
        public static FrameworkElement BarrasCilindros(int cilindros, IDictionary<int, double> fallas, IDictionary<int, string> niveles)
        {
            const double alto = 46, paso = 52;
            var c = new Canvas { Width = paso * cilindros, Height = alto + 44 };
            for (int cil = 1; cil <= cilindros; cil++)
            {
                double v; bool hay = fallas.TryGetValue(cil, out v);
                string nivel; if (!niveles.TryGetValue(cil, out nivel)) nivel = "info";      // el auto no lo informa: no se pinta de verde
                string hex = Paleta.Nivel(nivel);
                double x = paso * (cil - 0.5), lleno = Math.Min(alto, Math.Max(3, v * 1.5));
                En(c, new Rectangle { Width = 24, Height = alto, Fill = Paleta.P(Paleta.Pista), RadiusX = 4, RadiusY = 4, ToolTip = hay ? string.Format("Cilindro {0}: {1:N0} fallas de encendido", cil, v) : "Cilindro " + cil + ": sin dato" }, x - 12, 20);
                if (hay) En(c, new Rectangle { Width = 24, Height = lleno, Fill = Paleta.P(hex), RadiusX = 4, RadiusY = 4 }, x - 12, 20 + alto - lleno);
                var tv = T(hay ? v.ToString("N0") : "–", 13, hex, true); tv.Width = 50; tv.TextAlignment = TextAlignment.Center; En(c, tv, x - 25, 0);
                var tc = T("Cil " + cil, 12, Paleta.Texto2, true); tc.Width = 50; tc.TextAlignment = TextAlignment.Center; En(c, tc, x - 25, 20 + alto + 4);
            }
            return c;
        }

        // ---------------------------------------------------------------- Tablero ----
        static FrameworkElement Icono(string id, Brush color)
        {
            string d = null;
            switch (id)
            {
                case "motor": d = "M2,10 H5 V8 H8 V6 H15 V8 H18 L20,10 H22 V17 H20 L18,19 H8 L6,17 H5 V15 H2 Z"; break;
                case "temperatura": d = "M11,2 H13 V13.5 A3.5,3.5 0 1 1 11,13.5 Z M14,5 H17 M14,8 H17 M14,11 H16 M3,20 Q6,18 9,20 T15,20 T21,20"; break;
                case "bateria": d = "M2,7 H22 V20 H2 Z M5,4 H9 V7 H5 Z M15,4 H19 V7 H15 Z M5,13 H9 M15,13 H19 M17,11 V15"; break;
                case "aceite": d = "M1,12 L6,9 H15 L21,6 V8 L16,12 V17 H4 V12 Z M21,10 Q22,13 21,14"; break;
            }
            if (d != null)
            {
                var p = new Path { Data = Geometry.Parse(d), Stroke = color, StrokeThickness = 1.8, StrokeLineJoin = PenLineJoin.Round, Width = 34, Height = 30, Stretch = Stretch.Uniform };
                if (id == "motor" || id == "bateria") p.Fill = null;
                return p;
            }
            string txt = id == "abs" ? "ABS" : id == "airbag" ? "SRS" : "( ! )";
            var t = T(txt, id == "freno" ? 15 : 14, "#000000", true);
            t.Foreground = color;
            var b = new Border { Width = 40, Height = 30, BorderBrush = color, BorderThickness = new Thickness(id == "freno" ? 0 : 1.8), CornerRadius = new CornerRadius(15), Child = t };
            t.HorizontalAlignment = HorizontalAlignment.Center; t.VerticalAlignment = VerticalAlignment.Center;
            return b;
        }

        public static FrameworkElement Tablero(IList<Luz> luces)
        {
            var wp = new System.Windows.Controls.Primitives.UniformGrid { Rows = 1, Margin = new Thickness(0, 0, -8, 0) };
            foreach (var l in luces)
            {
                bool on = l.Estado == "encendida", nose = l.Estado == "desconocida";
                string col = on ? Paleta.Nivel(l.Nivel) : nose ? "#5C6772" : "#7C8996";
                var sp = new StackPanel();
                var ico = Icono(l.Id, Paleta.P(col));
                ico.HorizontalAlignment = HorizontalAlignment.Center;
                if (on) ico.Effect = new DropShadowEffect { Color = Paleta.C(col), BlurRadius = 18, ShadowDepth = 0, Opacity = 0.9 };
                var g = new Grid { Height = 40 };
                g.Children.Add(ico);
                if (nose)
                {
                    var q = new Border { Width = 18, Height = 18, CornerRadius = new CornerRadius(9), Background = Paleta.P(Paleta.Pista), HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 0, 16, 0) };
                    var tq = T("?", 11, Paleta.Mudo, true); tq.HorizontalAlignment = HorizontalAlignment.Center; tq.VerticalAlignment = VerticalAlignment.Center; q.Child = tq;
                    g.Children.Add(q);
                }
                sp.Children.Add(g);
                var n = T(l.Nombre, 12, Paleta.Texto2, true); n.TextAlignment = TextAlignment.Center; n.TextWrapping = TextWrapping.Wrap; n.Margin = new Thickness(0, 4, 0, 0);
                sp.Children.Add(n);
                var est = l.Valor.Length > 0 ? T(l.Valor, 17, on ? col : Paleta.Texto, true) : T(on ? "Encendida" : nose ? "No se sabe" : "Apagada", 14, on ? col : nose ? Paleta.Mudo : "#3CC48E", true);
                est.TextAlignment = TextAlignment.Center; sp.Children.Add(new Viewbox { Child = est, StretchDirection = StretchDirection.DownOnly });      // con poco lugar se achica, no se corta
                var f = T(l.Fuente, 11, Paleta.Mudo, false); f.TextAlignment = TextAlignment.Center; f.TextWrapping = TextWrapping.Wrap; f.Opacity = 0.85;
                sp.Children.Add(f);
                var marco = new Border { Child = sp, Padding = new Thickness(4, 8, 4, 8), Margin = new Thickness(0, 0, 8, 8), CornerRadius = new CornerRadius(10), Background = Paleta.P(Paleta.Fondo, 0.6), BorderBrush = Paleta.P(nose ? "#38424C" : col, nose ? 1 : 0.8), BorderThickness = new Thickness(1), ToolTip = l.Detalle };
                if (nose) marco.BorderBrush = new SolidColorBrush(Paleta.C("#38424C"));
                wp.Children.Add(marco);
            }
            return wp;
        }

        // ---------------------------------------------------------------- Mapa de computadoras ----
        public static FrameworkElement Mapa(string protocolo, IList<NodoMapa> nodos)
        {
            int cols = Math.Max(4, nodos.Count);
            double ancho = 132, sep = 12, W = 40 + cols * (ancho + sep), H = 160;
            var c = new Canvas { Width = W, Height = H };
            var adapt = new Border { Width = 150, Height = 40, CornerRadius = new CornerRadius(8), BorderBrush = Paleta.P(Paleta.Linea), BorderThickness = new Thickness(1.4), Background = Paleta.P(Paleta.Azul, 0.12) };
            var ta = T("Adaptador OBD", 14, Paleta.Texto, true); ta.HorizontalAlignment = HorizontalAlignment.Center; ta.VerticalAlignment = VerticalAlignment.Center; adapt.Child = ta;
            En(c, adapt, 20, 10);
            c.Children.Add(new Line { X1 = 95, Y1 = 50, X2 = 95, Y2 = 80, Stroke = Paleta.P(Paleta.Linea), StrokeThickness = 1.6 });
            c.Children.Add(new Line { X1 = 20, Y1 = 80, X2 = W - 20, Y2 = 80, Stroke = Paleta.P(Paleta.Linea), StrokeThickness = 2.2 });
            En(c, T(protocolo, 13, Paleta.Mudo, false), 180, 58);
            for (int i = 0; i < nodos.Count; i++) Nodo(c, nodos[i], 20 + i * (ancho + sep), 100, ancho);
            return new Viewbox { Child = c, Stretch = Stretch.Uniform };
        }

        static void Nodo(Canvas c, NodoMapa n, double x, double y, double ancho)
        {
            string col = Paleta.Nivel(n.Nivel);
            c.Children.Add(new Line { X1 = x + ancho / 2, Y1 = y - 20, X2 = x + ancho / 2, Y2 = y, Stroke = Paleta.P(Paleta.Linea), StrokeThickness = 1.4 });
            var b = new Border { Width = ancho, Height = 48, CornerRadius = new CornerRadius(8), BorderBrush = Paleta.P(col), BorderThickness = new Thickness(1.4), Background = Paleta.P(col, 0.16), ToolTip = n.Nombre + (n.Direccion.Length > 0 ? " (" + n.Direccion + ")" : "") + ": " + n.Detalle };
            var sp = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 6, 0) };
            sp.Children.Add(T(n.Nombre, 14, Paleta.Texto, true));
            sp.Children.Add(T(n.Detalle, 13, col, false));
            b.Child = sp;
            En(c, b, x, y);
        }

        // ---------------------------------------------------------------- Km por computadora ----
        // Una barra por lugar y una línea donde está el tablero: de un vistazo se ve cuál se sale
        public static FrameworkElement BarrasKm(Revision rv)
        {
            var ci = CultureInfo.GetCultureInfo("es-AR");
            var g = new Grid();
            double max = double.IsNaN(rv.Km.Referencia) ? 0 : rv.Km.Referencia;
            var filas = rv.Kms.FindAll(delegate(KmLeido k) { return !k.Descartado; });
            foreach (var k in filas) max = Math.Max(max, k.Km);
            foreach (var w in new[] { 190.0, -1, 120 }) g.ColumnDefinitions.Add(new ColumnDefinition { Width = w < 0 ? new GridLength(1, GridUnitType.Star) : new GridLength(w) });
            if (max <= 0) return g;
            double anotado = Kilometros.Anotados(rv.KmTablero);
            int f = 0;
            if (!double.IsNaN(anotado)) Barra(g, f++, "Tablero (lo que anotaste)", rv.Km.Referencia, max, rv.Km.Referencia, Paleta.Azul, "", ci);
            foreach (var k in filas)
            {
                string col = k.Dudoso ? "#8F99A4" : k.Contra == "mas" ? "#F2756A" : k.Contra == "menos" ? "#E5A84A" : k.Contra == "igual" ? "#3CC48E" : Paleta.Azul;
                string nota = k.Dudoso ? "Dijo otra cosa cada vez" : k.Contra == "mas" ? "Tiene más km que el tablero" : k.Contra == "menos" ? "Tiene menos km" : k.Millas ? k.Nota : "";
                Barra(g, f++, k.Nombre, k.Km, max, rv.Km.Referencia, col, nota, ci);
            }
            return g;
        }

        static void Barra(Grid g, int fila, string nombre, double km, double max, double refe, string col, string nota, CultureInfo ci)
        {
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            var sp = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 8, 12, 8) };
            var tn = T(nombre, 14.5, Paleta.Texto, true); tn.TextWrapping = TextWrapping.Wrap; sp.Children.Add(tn);
            if (nota.Length > 0) { var tt = T(nota, 12.5, col, false); tt.TextWrapping = TextWrapping.Wrap; sp.Children.Add(tt); }
            Grid.SetRow(sp, fila); g.Children.Add(sp);
            var barra = new Grid { Height = 16, VerticalAlignment = VerticalAlignment.Center };
            double p = Math.Max(0.01, Math.Min(1, km / max * 0.97));
            barra.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(p, GridUnitType.Star) }); barra.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1 - p, GridUnitType.Star) });
            var fondo = new Border { Background = Paleta.P(Paleta.Pista), CornerRadius = new CornerRadius(8) }; Grid.SetColumnSpan(fondo, 2); barra.Children.Add(fondo);
            barra.Children.Add(new Border { Background = Paleta.P(col), CornerRadius = new CornerRadius(8) });
            Grid.SetRow(barra, fila); Grid.SetColumn(barra, 1); g.Children.Add(barra);
            if (!double.IsNaN(refe))
            {
                double q = Math.Max(0.01, Math.Min(0.99, refe / max * 0.97));
                var linea = new Grid(); linea.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(q, GridUnitType.Star) }); linea.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1 - q, GridUnitType.Star) });
                linea.Children.Add(new Border { Width = 2, Background = Paleta.P("#EEF2F5", 0.75), HorizontalAlignment = HorizontalAlignment.Right, ToolTip = "Lo que marca el tablero" });
                Grid.SetRow(linea, fila); Grid.SetColumn(linea, 1); g.Children.Add(linea);
            }
            var tk = T(km.ToString("N0", ci) + " km", 15, col == Paleta.Azul || col == "#3CC48E" ? Paleta.Texto : col, true); tk.HorizontalAlignment = HorizontalAlignment.Right; tk.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetRow(tk, fila); Grid.SetColumn(tk, 2); g.Children.Add(tk);
        }

        // ---------------------------------------------------------------- Mezcla ----
        // Barra centrada: a la izquierda la computadora saca combustible (rica), a la derecha agrega (pobre)
        public static FrameworkElement Mezcla(double porcentaje, string porque)
        {
            // Sin dato no hay barra: se dice por qué
            if (double.IsNaN(porcentaje)) { var s = T(porque.Length > 0 ? porque + "." : "El auto no lo informó.", 14.5, Paleta.Texto2, true); s.TextWrapping = TextWrapping.Wrap; s.VerticalAlignment = VerticalAlignment.Top; return s; }
            var c = new Canvas { Width = 420, Height = 70 };
            double x0 = 20, ancho = 380, medio = x0 + ancho / 2;
            var g = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 0) };
            g.GradientStops.Add(new GradientStop(Paleta.C("#F2756A"), 0)); g.GradientStops.Add(new GradientStop(Paleta.C("#E5A84A"), 0.25)); g.GradientStops.Add(new GradientStop(Paleta.C("#3CC48E"), 0.42));
            g.GradientStops.Add(new GradientStop(Paleta.C("#3CC48E"), 0.58)); g.GradientStops.Add(new GradientStop(Paleta.C("#E5A84A"), 0.75)); g.GradientStops.Add(new GradientStop(Paleta.C("#F2756A"), 1));
            En(c, new Rectangle { Width = ancho, Height = 10, RadiusX = 5, RadiusY = 5, Fill = g, Opacity = 0.85 }, x0, 26);
            c.Children.Add(new Line { X1 = medio, Y1 = 20, X2 = medio, Y2 = 42, Stroke = Paleta.P(Paleta.Texto2), StrokeThickness = 1 });
            En(c, T("Rica (saca)", 13, Paleta.Mudo, false), x0, 42);
            En(c, T("Pobre (agrega)", 13, Paleta.Mudo, false), x0 + ancho - 90, 42);
            double v = Math.Max(-30, Math.Min(30, porcentaje));
            double x = medio + v / 30 * ancho / 2;
            c.Children.Add(Poli(new[] { new Point(x, 22), new Point(x - 7, 10), new Point(x + 7, 10) }, Paleta.P(Paleta.Texto), null, 0));
            En(c, T(porcentaje.ToString("+0;-0", CultureInfo.InvariantCulture) + " %", 12.5, Paleta.Texto, true), x - 14, -6);
            return new Viewbox { Child = c, Stretch = Stretch.Uniform };
        }
    }

    // ---------------------------------------------------------------- Dato en vivo ----
    // La línea de los últimos dos minutos, con la franja normal pintada atrás: si la línea se sale de la franja, algo pasa
    public class GraficoBanda : FrameworkElement
    {
        List<double> y = new List<double>();
        double min = 0, max = 1, desde = double.NaN, hasta = double.NaN;
        string color = Paleta.Azul;
        static readonly CultureInfo ci = CultureInfo.GetCultureInfo("es-AR");
        public GraficoBanda() { Height = 84; SnapsToDevicePixels = true; }
        public int Puntos { get { return y.Count; } }

        public void Poner(IList<double> valores, double min, double max, EstadoVivo e)
        {
            y = new List<double>(valores);
            foreach (var v in y) { if (v < min) min = v; if (v > max) max = v; }
            this.min = min; this.max = max <= min ? min + 1 : max; desde = e.Desde; hasta = e.Hasta;
            color = e.Nivel == "problema" || e.Nivel == "atencion" || e.Nivel == "ok" ? Paleta.Nivel(e.Nivel) : Paleta.Azul;
            InvalidateVisual();
        }

        static FormattedText F(string s, double tam, string col)
        {
#pragma warning disable 618
            return new FormattedText(s, ci, FlowDirection.LeftToRight, new Typeface("Segoe UI"), tam, Paleta.P(col));
#pragma warning restore 618
        }
        static string N(double v) { return v.ToString(Math.Abs(v) >= 100 ? "N0" : "0.#", ci); }

        protected override void OnRender(DrawingContext dc)
        {
            double der = 44, w = ActualWidth - der, h = ActualHeight;
            if (w < 40 || h < 20) return;
            dc.DrawRoundedRectangle(Paleta.P(Paleta.Fondo, 0.75), null, new Rect(0, 0, w, h), 8, 8);
            dc.PushClip(new RectangleGeometry(new Rect(0, 0, w, h), 8, 8));
            Func<double, double> Y = delegate(double v) { return h - 6 - (h - 12) * (v - min) / (max - min); };
            if (!double.IsNaN(desde) && !double.IsNaN(hasta))
            {
                double a = Y(Math.Min(hasta, max)), b = Y(Math.Max(desde, min));
                if (b > a) dc.DrawRectangle(Paleta.P("#3CC48E", 0.17), null, new Rect(0, a, w, b - a));
                var p = new Pen(Paleta.P("#3CC48E", 0.5), 1) { DashStyle = new DashStyle(new double[] { 4, 4 }, 0) };
                if (hasta < max) dc.DrawLine(p, new Point(0, a), new Point(w, a));
                if (desde > min) dc.DrawLine(p, new Point(0, b), new Point(w, b));
            }
            if (y.Count >= 2)
            {
                var g = new StreamGeometry();
                using (var c = g.Open())
                    for (int i = 0; i < y.Count; i++) { var q = new Point(4 + (w - 12) * i / (y.Count - 1), Y(y[i])); if (i == 0) c.BeginFigure(q, false, false); else c.LineTo(q, true, true); }
                g.Freeze();
                dc.DrawGeometry(null, new Pen(Paleta.P(color), 2.2) { LineJoin = PenLineJoin.Round }, g);
                dc.DrawEllipse(Paleta.P(color), null, new Point(w - 8, Y(y[y.Count - 1])), 4, 4);
            }
            dc.Pop();
            if (y.Count == 0) return;      // todavía sin datos: no se escriben números que no son nada
            // al costado: los límites de la franja normal; si no hay, los del gráfico
            bool hay = !double.IsNaN(desde) && !double.IsNaN(hasta);
            var arriba = F(N(hay ? hasta : max), 12, hay ? "#8FE3BE" : Paleta.Mudo); var abajo = F(N(hay ? desde : min), 12, hay ? "#8FE3BE" : Paleta.Mudo);
            double ya = hay ? Math.Max(0, Math.Min(h - 32, Y(Math.Min(hasta, max)) - 8)) : 0, yb = hay ? Math.Max(ya + 15, Math.Min(h - 16, Y(Math.Max(desde, min)) - 8)) : h - 16;
            dc.DrawText(arriba, new Point(w + 6, ya)); dc.DrawText(abajo, new Point(w + 6, yb));
        }
    }

    // ---------------------------------------------------------------- Batería al arrancar ----
    // La tensión segundo a segundo, con el límite de 9,6 V marcado. Solo dibuja lo que se midió
    public class GraficoArranque : FrameworkElement
    {
        static readonly CultureInfo ci = CultureInfo.GetCultureInfo("es-AR");
        List<double[]> p = new List<double[]>();
        double desde = double.NaN, hasta = double.NaN;
        string color = Paleta.Azul;
        public GraficoArranque() { Height = 210; SnapsToDevicePixels = true; }
        public int Puntos { get { return p.Count; } }

        public void Poner(PruebaBateria b)
        {
            p = new List<double[]>();
            if (b != null) lock (b.Puntos) p.AddRange(b.Puntos);
            desde = b == null ? double.NaN : b.Desde; hasta = b == null ? double.NaN : b.Hasta;
            color = b == null || b.Nivel == "info" ? Paleta.Azul : Paleta.Nivel(b.Nivel);
            // Lo que importa es el momento del arranque: se muestra desde un ratito antes
            if (!double.IsNaN(desde)) { double d = desde - 1.5; p.RemoveAll(delegate(double[] x) { return x[0] < d; }); }
            else if (p.Count > 0) { double u = p[p.Count - 1][0] - 12; p.RemoveAll(delegate(double[] x) { return x[0] < u; }); }
            InvalidateVisual();
        }

        static FormattedText F(string s, double tam, string col)
        {
#pragma warning disable 618
            return new FormattedText(s, ci, FlowDirection.LeftToRight, new Typeface("Segoe UI"), tam, Paleta.P(col));
#pragma warning restore 618
        }

        protected override void OnRender(DrawingContext dc)
        {
            double izq = 40, w = ActualWidth - izq, h = ActualHeight - 22;
            if (w < 60 || h < 40) return;
            double min = 8, max = 15;
            foreach (var x in p) { if (x[1] < min) min = Math.Floor(x[1]); if (x[1] > max) max = Math.Ceiling(x[1]); }
            double t0 = p.Count > 0 ? p[0][0] : 0, t1 = p.Count > 1 ? Math.Max(p[p.Count - 1][0], t0 + 3) : t0 + 3;
            Func<double, double> Y = delegate(double v) { return h - 4 - (h - 8) * (v - min) / (max - min); };
            Func<double, double> X = delegate(double t) { return izq + 6 + (w - 16) * (t - t0) / (t1 - t0); };
            dc.DrawRoundedRectangle(Paleta.P(Paleta.Fondo, 0.75), null, new Rect(izq, 0, w, h), 8, 8);
            for (double v = Math.Ceiling(min); v <= max; v += 2)
            {
                dc.DrawLine(new Pen(Paleta.P(Paleta.Pista), 1), new Point(izq, Y(v)), new Point(izq + w, Y(v)));
                var n = F(v.ToString("0", ci) + " V", 12, Paleta.Mudo); dc.DrawText(n, new Point(izq - 8 - n.Width, Math.Max(0, Math.Min(h - 14, Y(v) - 8))));
            }
            if (!double.IsNaN(desde) && !double.IsNaN(hasta))
            {
                double a = X(Math.Max(t0, desde)), b = Math.Max(a + 3, X(hasta));
                dc.DrawRectangle(Paleta.P(color, 0.14), null, new Rect(a, 0, b - a, h));
                var q = F("Arrancando", 12, Paleta.Texto2); dc.DrawText(q, new Point(Math.Min(a + 4, izq + w - q.Width - 4), 4));
            }
            double l = Y(McKayCarScan.Bateria.Baja);
            dc.DrawLine(new Pen(Paleta.P("#F2756A"), 1.4) { DashStyle = new DashStyle(new double[] { 5, 4 }, 0) }, new Point(izq, l), new Point(izq + w, l));
            var lim = F("Límite 9,6 V", 12, "#F2756A"); dc.DrawText(lim, new Point(izq + w - lim.Width - 6, l + 2));
            if (p.Count >= 2)
            {
                var g = new StreamGeometry();
                using (var c = g.Open()) for (int i = 0; i < p.Count; i++) { var q = new Point(X(p[i][0]), Y(p[i][1])); if (i == 0) c.BeginFigure(q, false, false); else c.LineTo(q, true, true); }
                g.Freeze();
                dc.DrawGeometry(null, new Pen(Paleta.P(color), 2.4) { LineJoin = PenLineJoin.Round }, g);
            }
            for (double s = 1; s <= t1 - t0; s += t1 - t0 > 8 ? 2 : 1) { var q = F(s.ToString("0", ci) + " s", 12, Paleta.Mudo); dc.DrawText(q, new Point(X(t0 + s) - q.Width / 2, h + 5)); }
        }
    }

    // Cuántos km hizo por cada arranque, en una regla: poco, lo común o mucho
    public class ReglaArranques : FrameworkElement
    {
        static readonly CultureInfo ci = CultureInfo.GetCultureInfo("es-AR");
        double km = double.NaN;
        public ReglaArranques() { Height = 74; SnapsToDevicePixels = true; }
        public void Poner(double kmPor) { km = kmPor; InvalidateVisual(); }

        static FormattedText F(string s, double tam, string col, bool fuerte)
        {
#pragma warning disable 618
            return new FormattedText(s, ci, FlowDirection.LeftToRight, new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, fuerte ? FontWeights.SemiBold : FontWeights.Normal, FontStretches.Normal), tam, Paleta.P(col));
#pragma warning restore 618
        }

        protected override void OnRender(DrawingContext dc)
        {
            double w = ActualWidth, y = 30, alto = 14;
            if (w < 120) return;
            // De 0,5 a 200 km por arranque, en escala de a pasos parejos (cada paso multiplica)
            Func<double, double> X = delegate(double v) { return w * (Math.Log(Math.Max(0.5, Math.Min(200, v))) - Math.Log(0.5)) / (Math.Log(200) - Math.Log(0.5)); };
            double a = X(Arranques.Pocos), b = X(Arranques.Muchos);
            dc.PushClip(new RectangleGeometry(new Rect(0, y, w, alto), alto / 2, alto / 2));
            dc.DrawRectangle(Paleta.P("#E5A84A"), null, new Rect(0, y, a, alto));
            dc.DrawRectangle(Paleta.P(Paleta.Azul), null, new Rect(a, y, b - a, alto));
            dc.DrawRectangle(Paleta.P("#5C6873"), null, new Rect(b, y, w - b, alto));
            dc.Pop();
            var t = new[] { F("Muy poco", 12.5, "#E5A84A", false), F("Lo común", 12.5, Paleta.Texto2, false), F("Mucho", 12.5, Paleta.Mudo, false) };
            dc.DrawText(t[0], new Point(0, y + alto + 6)); dc.DrawText(t[1], new Point((a + b - t[1].Width) / 2, y + alto + 6)); dc.DrawText(t[2], new Point(w - t[2].Width, y + alto + 6));
            if (double.IsNaN(km)) return;
            double x = Math.Max(5, Math.Min(w - 5, X(km)));
            dc.DrawRoundedRectangle(Paleta.P(Paleta.Texto), new Pen(Paleta.P(Paleta.Fondo), 2), new Rect(x - 4, y - 5, 8, alto + 10), 4, 4);
            var n = F(km.ToString(km < 10 ? "N1" : "N0", ci) + " km por arranque", 13.5, Paleta.Texto, true);
            dc.DrawText(n, new Point(Math.Max(0, Math.Min(w - n.Width, x - n.Width / 2)), 0));
        }
    }

    // ---------------------------------------------------------------- Gráfico de líneas ----
    public class Serie
    {
        public string Nombre, Color, Valor = "";
        public double Min = double.NaN, Max = double.NaN;
        public List<double> X = new List<double>(), Y = new List<double>();
    }

    public class GraficoLineas : Viewbox
    {
        readonly Canvas c;
        readonly double W, H;
        public string EjeX = "";

        public GraficoLineas(double ancho, double alto)
        {
            W = ancho; H = alto;
            c = new Canvas { Width = ancho, Height = alto, ClipToBounds = true };
            Child = c; Stretch = Stretch.Uniform;
        }

        public void Poner(IList<Serie> series)
        {
            c.Children.Clear();
            double izq = 12, der = 12, arriba = 34, abajo = 22, w = W - izq - der, h = H - arriba - abajo;
            for (int i = 0; i <= 4; i++)
            {
                double y = arriba + h * i / 4;
                c.Children.Add(new Line { X1 = izq, Y1 = y, X2 = izq + w, Y2 = y, Stroke = Paleta.P(Paleta.Azul, i == 4 ? 0.35 : 0.10), StrokeThickness = 1 });
            }
            double minX = double.MaxValue, maxX = double.MinValue;
            foreach (var s in series) foreach (var x in s.X) { minX = Math.Min(minX, x); maxX = Math.Max(maxX, x); }
            if (maxX <= minX) maxX = minX + 1;
            double ley = izq;
            foreach (var s in series)
            {
                var punto = new Ellipse { Width = 9, Height = 9, Fill = Paleta.P(s.Color) };
                Canvas.SetLeft(punto, ley); Canvas.SetTop(punto, 9); c.Children.Add(punto);
                var t = new TextBlock { Text = s.Nombre + (s.Valor.Length > 0 ? "  " + s.Valor : ""), FontSize = 13, Foreground = Paleta.P(Paleta.Texto2), FontWeight = FontWeights.SemiBold };
                Canvas.SetLeft(t, ley + 14); Canvas.SetTop(t, 4); c.Children.Add(t);
                t.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                ley += t.DesiredSize.Width + 32;
                if (s.Y.Count < 2) continue;
                double mn = s.Min, mx = s.Max;
                if (double.IsNaN(mn) || double.IsNaN(mx))
                {
                    mn = double.MaxValue; mx = double.MinValue;
                    foreach (var y in s.Y) { mn = Math.Min(mn, y); mx = Math.Max(mx, y); }
                    double marg = Math.Max((mx - mn) * 0.15, Math.Max(0.5, Math.Abs(mx) * 0.02));
                    mn -= marg; mx += marg;
                }
                if (mx <= mn) mx = mn + 1;
                var pl = new Polyline { Stroke = Paleta.P(s.Color), StrokeThickness = 2, StrokeLineJoin = PenLineJoin.Round };
                for (int i = 0; i < s.Y.Count && i < s.X.Count; i++)
                    pl.Points.Add(new Point(izq + w * (s.X[i] - minX) / (maxX - minX), arriba + h - h * (Math.Max(mn, Math.Min(mx, s.Y[i])) - mn) / (mx - mn)));
                c.Children.Add(pl);
            }
            if (EjeX.Length > 0)
            {
                var ex = new TextBlock { Text = EjeX, FontSize = 12, Foreground = Paleta.P(Paleta.Mudo) };
                Canvas.SetLeft(ex, izq); Canvas.SetTop(ex, H - 18); c.Children.Add(ex);
            }
        }
    }
}

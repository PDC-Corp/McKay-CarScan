// MCKAY CARSCAN - Dibujos: auto en estilo "plano técnico", motor por cilindros, relojes, gráficos, tablero y mapa de computadoras.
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
        public static string Nivel(string n) { return n == "problema" ? "#F2756A" : n == "atencion" ? "#E5A84A" : n == "ok" ? "#3CC48E" : "#8F99A4"; }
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
        static FrameworkElement AutoFoto(AutoImagen im, ImageSource foto, IList<ZonaAuto> zonas)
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
                var caja = new Border { Background = Paleta.P(z.Nivel == "problema" ? "#3A2023" : z.Nivel == "atencion" ? "#2E2517" : "#14251F"), BorderBrush = Paleta.P(col, 0.85), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8), Padding = new Thickness(13, 5, 13, 6), Child = T(z.Nombre, 13.5, z.Nivel == "problema" ? "#F9B4AD" : z.Nivel == "atencion" ? "#F0C987" : "#8FE3BE", true), ToolTip = z.Detalle };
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

        public static FrameworkElement Auto(string tipo, IList<ZonaAuto> zonas)
        {
            var im = Imagenes.Buscar(tipo);
            if (im != null)
            {
                var foto = Imagenes.Foto(tipo);
                if (foto != null) return AutoFoto(im, foto, zonas);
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

        // ---------------------------------------------------------------- Motor ----
        public static FrameworkElement Motor(int cilindros, bool enV, IDictionary<int, double> fallas, IDictionary<int, string> niveles)
        {
            int usar = 8;
            string plano;
            if (enV && cilindros >= 6) { usar = cilindros <= 6 ? 6 : 8; plano = "motor" + usar + "v"; }
            else
            {
                foreach (int n in new[] { 3, 4, 5, 6, 8 }) if (n >= cilindros) { usar = n; break; }
                plano = "motor" + usar;
            }
            var p = Cargar(plano);
            Func<string, string> nivelDe = delegate(string id)
            {
                int cil;
                if (!id.StartsWith("cil") || !int.TryParse(id.Substring(3), out cil)) return "info";
                if (cil > cilindros) return "info";
                string nivel;
                return niveles.TryGetValue(cil, out nivel) ? nivel : "info";   // el auto no lo informa: no se pinta de verde
            };
            const double abajo = 150;
            var c = DibujarPlano(p, nivelDe, 0, abajo);
            // brillo sobre los cilindros con fallas
            foreach (var a in p.Anclas)
            {
                int cil;
                if (!a.Zona.StartsWith("cil") || !int.TryParse(a.Zona.Substring(3), out cil) || cil > cilindros) continue;
                string nivel = nivelDe(a.Zona);
                if (nivel == "atencion" || nivel == "problema") Brillo(c, a.Pts[0].X, a.Pts[0].Y + 10, Paleta.Nivel(nivelDe(a.Zona)), 26);
            }
            // barras de fallas: una por cilindro, repartidas de izquierda a derecha en orden (en los motores en V los bancos se superponen)
            double alto = 50, by = p.H + 26, margen = 40, paso = (p.W - 2 * margen) / Math.Max(1, cilindros);
            for (int cil = 1; cil <= cilindros; cil++)
            {
                double v; bool hay = fallas.TryGetValue(cil, out v);
                string nivel = nivelDe("cil" + cil), hex = Paleta.Nivel(nivel);
                double x = margen + paso * (cil - 0.5), ancho = Math.Min(30, paso * 0.6), lleno = Math.Min(alto, Math.Max(3, v * 2));
                En(c, new Rectangle { Width = ancho, Height = alto, Fill = Paleta.P(Paleta.Pista), RadiusX = 4, RadiusY = 4, ToolTip = hay ? string.Format("Cilindro {0}: {1:N0} fallas de encendido", cil, v) : "Cilindro " + cil + ": sin dato" }, x - ancho / 2, by);
                En(c, new Rectangle { Width = ancho, Height = lleno, Fill = Paleta.P(hex), RadiusX = 4, RadiusY = 4 }, x - ancho / 2, by + alto - lleno);
                var tv = T(hay ? v.ToString("N0") : "–", 13, hex, true); tv.Width = 50; tv.TextAlignment = TextAlignment.Center; En(c, tv, x - 25, by - 19);
                var tc = T("Cil " + cil, 12, Paleta.Texto2, true); tc.Width = 50; tc.TextAlignment = TextAlignment.Center; En(c, tc, x - 25, by + alto + 3);
            }
            var nota = T("Fallas de encendido en el último recorrido, según la computadora del motor (modo 06). Dibujo esquemático" + (enV ? "; la numeración de los cilindros de cada banco depende del fabricante." : "."), 12, Paleta.Mudo, false);
            nota.Width = p.W - 20; nota.TextWrapping = TextWrapping.Wrap;
            En(c, nota, 10, p.H + abajo - 38);
            return new Viewbox { Child = c, Stretch = Stretch.Uniform };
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
                est.TextAlignment = TextAlignment.Center; sp.Children.Add(est);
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
            var consultados = new List<NodoMapa>(); var otros = new List<NodoMapa>();
            foreach (var x in nodos) (x.Consultado ? consultados : otros).Add(x);
            int cols = Math.Max(4, Math.Max(consultados.Count, otros.Count));
            double ancho = 132, sep = 12, W = 40 + cols * (ancho + sep), H = otros.Count > 0 ? 250 : 160;
            var c = new Canvas { Width = W, Height = H };
            var adapt = new Border { Width = 150, Height = 40, CornerRadius = new CornerRadius(8), BorderBrush = Paleta.P(Paleta.Linea), BorderThickness = new Thickness(1.4), Background = Paleta.P(Paleta.Azul, 0.12) };
            var ta = T("Adaptador OBD", 14, Paleta.Texto, true); ta.HorizontalAlignment = HorizontalAlignment.Center; ta.VerticalAlignment = VerticalAlignment.Center; adapt.Child = ta;
            En(c, adapt, 20, 10);
            c.Children.Add(new Line { X1 = 95, Y1 = 50, X2 = 95, Y2 = 80, Stroke = Paleta.P(Paleta.Linea), StrokeThickness = 1.6 });
            c.Children.Add(new Line { X1 = 20, Y1 = 80, X2 = W - 20, Y2 = 80, Stroke = Paleta.P(Paleta.Linea), StrokeThickness = 2.2 });
            En(c, T(protocolo, 13, Paleta.Mudo, false), 180, 58);
            for (int i = 0; i < consultados.Count; i++) Nodo(c, consultados[i], 20 + i * (ancho + sep), 100, ancho, true);
            if (otros.Count > 0)
            {
                c.Children.Add(new Line { X1 = 20, Y1 = 176, X2 = W - 20, Y2 = 176, Stroke = Paleta.P("#5C6772"), StrokeThickness = 1.2, StrokeDashArray = new DoubleCollection { 4, 4 } });
                En(c, T("No se consultan por OBD estándar (próximamente, por marca):", 13, Paleta.Mudo, false), 20, 154);
                for (int i = 0; i < otros.Count; i++) Nodo(c, otros[i], 20 + i * (ancho + sep), 188, ancho, false);
            }
            return new Viewbox { Child = c, Stretch = Stretch.Uniform };
        }

        static void Nodo(Canvas c, NodoMapa n, double x, double y, double ancho, bool consultado)
        {
            string col = consultado ? Paleta.Nivel(n.Nivel) : "#5C6772";
            c.Children.Add(new Line { X1 = x + ancho / 2, Y1 = y - (consultado ? 20 : 12), X2 = x + ancho / 2, Y2 = y, Stroke = Paleta.P(consultado ? Paleta.Linea : "#5C6772"), StrokeThickness = 1.4, StrokeDashArray = consultado ? null : new DoubleCollection { 3, 3 } });
            var b = new Border { Width = ancho, Height = 48, CornerRadius = new CornerRadius(8), BorderBrush = Paleta.P(col), BorderThickness = new Thickness(1.4), Background = Paleta.P(col, consultado ? 0.16 : 0.06), ToolTip = n.Detalle };
            if (!consultado) b.BorderBrush = Paleta.P("#5C6772", 0.8);
            var sp = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 6, 0) };
            sp.Children.Add(T(n.Nombre + (n.Direccion.Length > 0 ? " (" + n.Direccion + ")" : ""), 14, consultado ? Paleta.Texto : Paleta.Mudo, true));
            sp.Children.Add(T(consultado ? n.Detalle : "No se consulta", 13, consultado ? col : Paleta.Mudo, false));
            b.Child = sp;
            En(c, b, x, y);
        }

        // ---------------------------------------------------------------- Mezcla ----
        // Barra centrada: a la izquierda la computadora saca combustible (rica), a la derecha agrega (pobre)
        public static FrameworkElement Mezcla(double porcentaje, string porque)
        {
            var c = new Canvas { Width = 420, Height = 70 };
            double x0 = 20, ancho = 380, medio = x0 + ancho / 2;
            var g = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 0) };
            g.GradientStops.Add(new GradientStop(Paleta.C("#F2756A"), 0)); g.GradientStops.Add(new GradientStop(Paleta.C("#E5A84A"), 0.25)); g.GradientStops.Add(new GradientStop(Paleta.C("#3CC48E"), 0.42));
            g.GradientStops.Add(new GradientStop(Paleta.C("#3CC48E"), 0.58)); g.GradientStops.Add(new GradientStop(Paleta.C("#E5A84A"), 0.75)); g.GradientStops.Add(new GradientStop(Paleta.C("#F2756A"), 1));
            En(c, new Rectangle { Width = ancho, Height = 10, RadiusX = 5, RadiusY = 5, Fill = g, Opacity = 0.85 }, x0, 26);
            c.Children.Add(new Line { X1 = medio, Y1 = 20, X2 = medio, Y2 = 42, Stroke = Paleta.P(Paleta.Texto2), StrokeThickness = 1 });
            En(c, T("Rica (saca)", 13, Paleta.Mudo, false), x0, 42);
            En(c, T("Pobre (agrega)", 13, Paleta.Mudo, false), x0 + ancho - 90, 42);
            if (!double.IsNaN(porcentaje))
            {
                double v = Math.Max(-30, Math.Min(30, porcentaje));
                double x = medio + v / 30 * ancho / 2;
                c.Children.Add(Poli(new[] { new Point(x, 22), new Point(x - 7, 10), new Point(x + 7, 10) }, Paleta.P(Paleta.Texto), null, 0));
                En(c, T(porcentaje.ToString("+0;-0", CultureInfo.InvariantCulture) + " %", 12.5, Paleta.Texto, true), x - 14, -6);
            }
            else { var tp = T(porque.Length > 0 ? porque : "Sin dato", 12.5, Paleta.Texto2, false); tp.Width = 420; tp.TextAlignment = TextAlignment.Center; En(c, tp, 0, 2); }
            return new Viewbox { Child = c, Stretch = Stretch.Uniform };
        }
    }

    // ---------------------------------------------------------------- Reloj ----
    // Arco que se llena hasta el valor (con el color de la zona en la que está), el número grande en el centro
    // y una marquita en el borde. Nada se superpone: el texto va adentro del arco y el arco no tiene aguja.
    public class Reloj : Viewbox
    {
        readonly Canvas c = new Canvas { Width = 180, Height = 150 };
        readonly Path lleno;
        readonly Ellipse marca;
        readonly TextBlock valor, unidad;
        readonly double min, max;
        readonly double[] tramos; readonly string[] niveles;
        const double Inicio = 135, Barrido = 270, R = 66, Cx = 90, Cy = 76, Grosor = 11;

        public Reloj(string titulo, double min, double max, double[] tramos, string[] niveles)
        {
            this.min = min; this.max = max; this.tramos = tramos; this.niveles = niveles;
            Child = c; Stretch = Stretch.Uniform;
            c.Children.Add(Arco(min, max, R, Paleta.P(Paleta.Pista), Grosor));
            // franja fina por fuera con las zonas (bien / cuidado / mal)
            double desde = min;
            for (int i = 0; i < tramos.Length; i++)
            {
                if (niveles[i] != "info" && niveles[i] != "ok") c.Children.Add(Arco(desde, tramos[i], R + 10, Paleta.P(Paleta.Nivel(niveles[i]), 0.9), 3));
                desde = tramos[i];
            }
            lleno = Arco(min, min, R, Paleta.P(Paleta.Azul), Grosor);
            c.Children.Add(lleno);
            marca = new Ellipse { Width = 15, Height = 15, Fill = Paleta.P("#E6EAEE"), Stroke = Paleta.P("#1B2129"), StrokeThickness = 3 };
            c.Children.Add(marca);
            // mínimo y máximo en las puntas del arco
            foreach (var par in new[] { new { V = min, X = Cx - 52.0 }, new { V = max, X = Cx + 22.0 } })
            {
                var t = new TextBlock { Text = par.V.ToString("0.#"), FontSize = 11, Foreground = Paleta.P(Paleta.Mudo), Width = 30, TextAlignment = TextAlignment.Center };
                Canvas.SetLeft(t, par.X); Canvas.SetTop(t, Cy + 50); c.Children.Add(t);
            }
            valor = new TextBlock { Text = "—", FontSize = 30, FontWeight = FontWeights.SemiBold, Foreground = Paleta.P(Paleta.Texto), Width = 180, TextAlignment = TextAlignment.Center };
            Canvas.SetTop(valor, Cy - 26); c.Children.Add(valor);
            unidad = new TextBlock { Text = "", FontSize = 12.5, Foreground = Paleta.P(Paleta.Texto2), Width = 180, TextAlignment = TextAlignment.Center };
            Canvas.SetTop(unidad, Cy + 12); c.Children.Add(unidad);
            var tt = new TextBlock { Text = titulo, FontSize = 13.5, FontWeight = FontWeights.SemiBold, Foreground = Paleta.P(Paleta.Texto2), Width = 180, TextAlignment = TextAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
            Canvas.SetTop(tt, Cy + 62); c.Children.Add(tt);
            Poner(double.NaN, "—");
        }

        double Ang(double v) { double f = (Math.Max(min, Math.Min(max, v)) - min) / (max - min); return Inicio + f * Barrido; }

        string NivelDe(double v)
        {
            double desde = min;
            for (int i = 0; i < tramos.Length; i++) { if (v <= tramos[i]) return niveles[i]; desde = tramos[i]; }
            return niveles.Length > 0 ? niveles[niveles.Length - 1] : "ok";
        }

        Path Arco(double desde, double hasta, double r, Brush color, double grosor)
        {
            double a1 = Ang(desde) * Math.PI / 180, a2 = Ang(hasta) * Math.PI / 180;
            if (a2 - a1 < 0.001) a2 = a1 + 0.001;
            var fig = new PathFigure { StartPoint = new Point(Cx + r * Math.Cos(a1), Cy + r * Math.Sin(a1)), IsClosed = false };
            fig.Segments.Add(new ArcSegment(new Point(Cx + r * Math.Cos(a2), Cy + r * Math.Sin(a2)), new Size(r, r), 0, (a2 - a1) > Math.PI, SweepDirection.Clockwise, true));
            var g = new PathGeometry(); g.Figures.Add(fig);
            return new Path { Data = g, Stroke = color, StrokeThickness = grosor, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round };
        }

        public string Texto { get { return valor.Text; } }
        // El dato dejó de llegar: se apaga la aguja en vez de dejarla clavada en el último valor
        public void SinDatos() { Poner(double.NaN, "—"); unidad.Text = "sin datos"; }

        public void Poner(double v, string texto)
        {
            // "1.085 rpm" -> número grande y unidad abajo
            string num = texto ?? "—", uni = "";
            int esp = num.LastIndexOf(' ');
            if (esp > 0) { uni = num.Substring(esp + 1); num = num.Substring(0, esp); }
            valor.Text = num; unidad.Text = uni;
            if (double.IsNaN(v)) { lleno.Visibility = Visibility.Hidden; marca.Visibility = Visibility.Hidden; valor.Foreground = Paleta.P(Paleta.Mudo); return; }
            string nivel = NivelDe(v), hex = nivel == "ok" || nivel == "info" ? Paleta.Azul : Paleta.Nivel(nivel);
            var nuevo = Arco(min, v, R, Paleta.P(hex), Grosor);
            lleno.Data = nuevo.Data; lleno.Stroke = nuevo.Stroke; lleno.Visibility = Visibility.Visible;
            double a = Ang(v) * Math.PI / 180;
            Canvas.SetLeft(marca, Cx + R * Math.Cos(a) - 7.5); Canvas.SetTop(marca, Cy + R * Math.Sin(a) - 7.5); marca.Visibility = Visibility.Visible;
            valor.Foreground = Paleta.P(nivel == "problema" || nivel == "atencion" ? Paleta.Nivel(nivel) : Paleta.Texto);
        }
    }

    // ---------------------------------------------------------------- Tiras: un gráfico chico por dato ----
    // Cada dato tiene su propia fila con su escala, su valor actual y el mínimo y máximo del rato.
    public class GraficoTiras : Viewbox
    {
        readonly Canvas c;
        double W;
        public string EjeX = "";
        IList<Serie> ultimas;

        // Sin escalar: el texto queda siempre del mismo tamaño y el gráfico se estira al ancho disponible
        public GraficoTiras(double ancho)
        {
            W = ancho; c = new Canvas { Width = ancho, Height = 100 }; Child = c; Stretch = Stretch.None; HorizontalAlignment = HorizontalAlignment.Stretch;
            SizeChanged += delegate { if (ActualWidth > 300 && Math.Abs(ActualWidth - W) > 4 && ultimas != null) Poner(ultimas); };
        }

        public void Poner(IList<Serie> series)
        {
            ultimas = series;
            if (ActualWidth > 300) W = ActualWidth;
            c.Width = W;
            c.Children.Clear();
            double alto = 74, izq = 150, der = 70, w = W - izq - der, y0 = 4;
            foreach (var s in series)
            {
                var punto = new Ellipse { Width = 10, Height = 10, Fill = Paleta.P(s.Color) };
                Canvas.SetLeft(punto, 0); Canvas.SetTop(punto, y0 + 9); c.Children.Add(punto);
                var tn = new TextBlock { Text = s.Nombre, FontSize = 13, Foreground = Paleta.P(Paleta.Texto2), Width = izq - 22, TextTrimming = TextTrimming.CharacterEllipsis };
                Canvas.SetLeft(tn, 16); Canvas.SetTop(tn, y0 + 4); c.Children.Add(tn);
                var tv = new TextBlock { Text = s.Valor.Length > 0 ? s.Valor : "—", FontSize = 22, FontWeight = FontWeights.SemiBold, Foreground = Paleta.P(Paleta.Texto) };
                Canvas.SetLeft(tv, 16); Canvas.SetTop(tv, y0 + 24); c.Children.Add(tv);
                // fondo de la tira
                var fondo = new Rectangle { Width = w, Height = alto - 14, Fill = Paleta.P(Paleta.Azul, 0.05), RadiusX = 6, RadiusY = 6 };
                Canvas.SetLeft(fondo, izq); Canvas.SetTop(fondo, y0 + 4); c.Children.Add(fondo);
                if (s.Y.Count >= 2)
                {
                    double mn = double.MaxValue, mx = double.MinValue;
                    foreach (var y in s.Y) { mn = Math.Min(mn, y); mx = Math.Max(mx, y); }
                    double vmn = mn, vmx = mx;
                    double marg = Math.Max((mx - mn) * 0.2, Math.Max(0.5, Math.Abs(mx) * 0.03));
                    mn -= marg; mx += marg;
                    if (!double.IsNaN(s.Min)) mn = Math.Max(mn, s.Min);
                    if (mx <= mn) mx = mn + 1;
                    double ht = alto - 22, top = y0 + 8;
                    int n = s.Y.Count;
                    var area = new Polygon { Fill = Paleta.P(s.Color, 0.12) };
                    var pl = new Polyline { Stroke = Paleta.P(s.Color), StrokeThickness = 2, StrokeLineJoin = PenLineJoin.Round };
                    for (int i = 0; i < n; i++)
                    {
                        var pt = new Point(izq + w * i / (n - 1), top + ht - ht * (s.Y[i] - mn) / (mx - mn));
                        pl.Points.Add(pt); area.Points.Add(pt);
                    }
                    area.Points.Add(new Point(izq + w, top + ht)); area.Points.Add(new Point(izq, top + ht));
                    c.Children.Add(area); c.Children.Add(pl);
                    var ult = pl.Points[n - 1];
                    var p = new Ellipse { Width = 8, Height = 8, Fill = Paleta.P(s.Color) };
                    Canvas.SetLeft(p, ult.X - 4); Canvas.SetTop(p, ult.Y - 4); c.Children.Add(p);
                    var tmx = new TextBlock { Text = "máx " + vmx.ToString(Math.Abs(vmx) >= 100 ? "N0" : "0.#", System.Globalization.CultureInfo.GetCultureInfo("es-AR")), FontSize = 11, Foreground = Paleta.P(Paleta.Mudo) };
                    Canvas.SetLeft(tmx, izq + w + 8); Canvas.SetTop(tmx, top - 2); c.Children.Add(tmx);
                    var tmn = new TextBlock { Text = "mín " + vmn.ToString(Math.Abs(vmn) >= 100 ? "N0" : "0.#", System.Globalization.CultureInfo.GetCultureInfo("es-AR")), FontSize = 11, Foreground = Paleta.P(Paleta.Mudo) };
                    Canvas.SetLeft(tmn, izq + w + 8); Canvas.SetTop(tmn, top + ht - 12); c.Children.Add(tmn);
                }
                else
                {
                    var t = new TextBlock { Text = "Esperando datos...", FontSize = 12, Foreground = Paleta.P(Paleta.Mudo) };
                    Canvas.SetLeft(t, izq + 12); Canvas.SetTop(t, y0 + 28); c.Children.Add(t);
                }
                y0 += alto;
            }
            if (EjeX.Length > 0)
            {
                var a = new TextBlock { Text = EjeX, FontSize = 11.5, Foreground = Paleta.P(Paleta.Mudo) };
                Canvas.SetLeft(a, izq); Canvas.SetTop(a, y0); c.Children.Add(a);
                var b = new TextBlock { Text = "ahora", FontSize = 11.5, Foreground = Paleta.P(Paleta.Mudo), Width = 60, TextAlignment = TextAlignment.Right };
                Canvas.SetLeft(b, izq + w - 60); Canvas.SetTop(b, y0); c.Children.Add(b);
                y0 += 18;
            }
            c.Height = Math.Max(40, y0);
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

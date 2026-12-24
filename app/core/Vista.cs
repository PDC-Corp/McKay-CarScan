// MCKAY CARSCAN - Vista: el auto por dentro (o una pieza sola) con sus carteles. Los carteles se acomodan solos al lado del dibujo, sin taparlo ni taparse.
// Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE).
// Dónde va cada pieza en cada auto está en app\datos\autos-dentro.tsv y autos-ci-dentro.tsv (los hace herramientas\autos\lugares.py).
// Regla: una pieza se pinta solo con lo que dijo el auto. De lo que no se pudo leer no hay color ni cartel: la pieza queda apagada.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace McKayCarScan
{
    public class Vista : Panel
    {
        class Capa { public Image Img; public Rect R; }
        class Cartel { public Point A; public StackPanel Caja; public TextBlock Nombre, Detalle; public string Color; public bool Falla, Izq; public double Y, Medio, Borde; public Size Tam; }
        class Brillo { public Point C; public double R; public string Color; }
        class Punto { public Point A; public string Color, Numero; public bool Lleno; }

        // Lo que va por encima de las imágenes: guías, puntos y cables
        class Rayas : FrameworkElement
        {
            public Vista Duena;
            protected override void OnRender(DrawingContext dc) { Duena.PintarEncima(dc); }
        }

        readonly List<Capa> capas = new List<Capa>();
        readonly List<Cartel> carteles = new List<Cartel>();
        readonly List<Brillo> brillos = new List<Brillo>();
        readonly List<Punto> puntos = new List<Punto>();
        readonly List<Point[]> cables = new List<Point[]>();
        readonly Rayas rayas;
        readonly double prop;            // alto / ancho de la imagen entera
        readonly Contorno contorno;
        Rect marco; Size hecho = Size.Empty; bool conCarteles;
        List<Cartel> izq = new List<Cartel>(), der = new List<Cartel>();

        public double AnchoCartel = 170;      // lo más ancho que puede ser un cartel
        public double Angosto = 600;          // con menos lugar que esto no van carteles: quedan los puntos
        public double Letra = 1;
        public double Halo = 1;               // el resplandor de atrás
        public double Aire = 0.02;            // margen arriba y abajo, en fracción del alto
        public int Carteles { get { return carteles.Count; } }
        public int Encendidas { get; set; }   // cuántas piezas tienen color
        public bool SeVenCarteles { get { return conCarteles; } }
        public IEnumerable<string> Textos { get { foreach (var c in carteles) yield return c.Nombre.Text + ": " + c.Detalle.Text; } }

        public Vista(double anchoImagen, double altoImagen, Contorno c)
        {
            prop = altoImagen / anchoImagen; contorno = c ?? new Contorno();
            ClipToBounds = true;
            rayas = new Rayas { Duena = this, IsHitTestVisible = false }; SetZIndex(rayas, 5); Children.Add(rayas);
        }

        // Una imagen, en fracción de la imagen entera
        public Image Poner(ImageSource s, Rect r, string cuenta)
        {
            var im = new Image { Source = s, Stretch = Stretch.Fill }; RenderOptions.SetBitmapScalingMode(im, BitmapScalingMode.HighQuality);
            if (!string.IsNullOrEmpty(cuenta)) im.ToolTip = cuenta;
            capas.Add(new Capa { Img = im, R = r }); Children.Add(im); return im;
        }
        // Una pieza (800 x 624) centrada en su lugar
        // Todo lo puesto hasta acá, más suave
        public void Suavizar(double cuanto) { foreach (var c in capas) c.Img.Opacity = cuanto; }
        public Rect Pieza(ImageSource s, double[] lugar, double mas, string cuenta)
        {
            double w = lugar[2] * mas, h = w * 0.78 / prop; var r = new Rect(lugar[0] - w / 2, lugar[1] - h / 2, w, h);
            Poner(s, r, cuenta); return r;
        }
        public void Resplandor(Point c, double radio, string color) { brillos.Add(new Brillo { C = c, R = radio, Color = color }); }
        public void Marca(Point a, string color, string numero, bool lleno) { puntos.Add(new Punto { A = a, Color = color, Numero = numero, Lleno = lleno }); }
        public void Cable(Point a, Point b) { cables.Add(new[] { a, b }); }

        // Un cartel con su guía hasta el punto. grande: el nombre va en letra grande (los km)
        public void Rotular(Point a, string nombre, string detalle, string color, bool falla, string cuenta, bool grande)
        {
            var n = new TextBlock { Text = nombre, FontSize = (grande ? 19 : 14.5) * Letra, FontWeight = FontWeights.SemiBold, FontFamily = Paleta.Letra, Foreground = Paleta.P(falla ? color : Paleta.Texto), TextWrapping = TextWrapping.Wrap };
            var d = new TextBlock { Text = detalle, FontSize = 13 * Letra, FontFamily = Paleta.Letra, Foreground = Paleta.P(Paleta.Mudo), TextWrapping = TextWrapping.Wrap, TextTrimming = TextTrimming.CharacterEllipsis, LineHeight = 17 * Letra, LineStackingStrategy = LineStackingStrategy.BlockLineHeight, MaxHeight = 51 * Letra };
            if (detalle.Length == 0) d.Visibility = Visibility.Collapsed;
            var s = new StackPanel(); s.Children.Add(n); s.Children.Add(d);
            if (!string.IsNullOrEmpty(cuenta)) s.ToolTip = cuenta;
            SetZIndex(s, 6); Children.Add(s);
            carteles.Add(new Cartel { A = a, Caja = s, Nombre = n, Detalle = d, Color = color, Falla = falla });
        }

        // Para cuando hay poco alto (el informe con muchas fallas): menos renglones por cartel y, si hace falta, solo los de lo que falla
        public void Abreviar(int renglones, bool soloFallas)
        {
            foreach (var c in new List<Cartel>(carteles))
            {
                c.Detalle.MaxHeight = 17 * Letra * renglones;
                // En un solo renglón entra el código, no la explicación: a medias no dice nada
                if (renglones == 1 && c.Detalle.Text.Length > 20) { var m = System.Text.RegularExpressions.Regex.Match(c.Detalle.Text, "^[PCBU][0-9A-F]{4}"); c.Detalle.Text = m.Value; if (m.Value.Length == 0) c.Detalle.Visibility = Visibility.Collapsed; }
                if (!soloFallas || c.Falla) continue;
                Children.Remove(c.Caja); carteles.Remove(c); puntos.Add(new Punto { A = c.A, Color = c.Color });
            }
            InvalidateMeasure();
        }

        // ---- Dónde va cada cosa -------------------------------------------------------------------------------
        // Se busca el dibujo más grande con el que todos los carteles entran a los costados, cada uno a la altura que le conviene
        void Acomodar(Size s)
        {
            Ubicar(s); if (conCarteles) { SinCruces(s, true); SinCruces(s, false); }
        }
        void Ubicar(Size s)
        {
            var k = contorno.Cuerpo; double forma = k.Width / (k.Height * prop);       // ancho / alto del dibujo
            conCarteles = carteles.Count > 0 && s.Width >= Angosto;
            double borde = Math.Max(s.Height * Aire, puntos.Exists(delegate(Punto p) { return !string.IsNullOrEmpty(p.Numero); }) ? 15 : puntos.Count + carteles.Count > 0 ? 10 : 3), alto = Math.Max(20, s.Height - 2 * borde), tope = Math.Min(s.Width, alto * forma);
            if (!conCarteles) { Marco(s, tope, 0); foreach (var c in carteles) c.Caja.Measure(new Size(AnchoCartel * Letra, 400)); return; }
            double cw = AnchoCartel * Letra;
            foreach (var c in carteles) { c.Caja.Measure(new Size(cw, 400)); c.Tam = c.Caja.DesiredSize; c.Medio = c.Nombre.FontSize * 0.66; }
            var orden = new List<Cartel>(carteles); orden.Sort(delegate(Cartel a, Cartel b) { return a.A.X.CompareTo(b.A.X); });
            izq = new List<Cartel>(); der = new List<Cartel>(); double medio = k.X + k.Width * 0.5;
            foreach (var c in orden) if (c.A.X < medio) izq.Add(c); else der.Add(c);
            // Repartidos: si de un lado hay muchos más, los del medio cruzan
            while (izq.Count > der.Count + 1 && izq.Count > 2) { der.Insert(0, izq[izq.Count - 1]); izq.RemoveAt(izq.Count - 1); }
            while (der.Count > izq.Count + 1 && der.Count > 2) { izq.Add(der[0]); der.RemoveAt(0); }
            foreach (var c in izq) c.Izq = true; foreach (var c in der) c.Izq = false;
            Comparison<Cartel> porAlto = delegate(Cartel a, Cartel b) { return a.A.Y.CompareTo(b.A.Y); }; izq.Sort(porAlto); der.Sort(porAlto);
            foreach (var c in carteles) { c.Nombre.TextAlignment = c.Detalle.TextAlignment = c.Izq ? TextAlignment.Right : TextAlignment.Left; }
            for (double w = tope; w > 120; w *= 0.975)
                foreach (double corre in new[] { 0.0, 0.3, -0.3, 0.6, -0.6, 1.0, -1.0 })
                {
                    Marco(s, w, corre);
                    if (Entran(izq, s, true) && Entran(der, s, false)) return;
                }
            conCarteles = false; Marco(s, tope, 0);      // no hay forma de que entren: queda el dibujo con los puntos
        }

        // Con el tamaño ya elegido, se prueba en qué orden van los carteles de cada lado para que las guías no se crucen
        void SinCruces(Size s, bool izquierda)
        {
            var l = izquierda ? izq : der; if (l.Count < 2 || l.Count > 6) return;
            var mejor = new List<Cartel>(l); double menos = Enredo(l); if (menos < 1) return;
            foreach (var o in Ordenes(l)) { if (!Entran(o, s, izquierda)) continue; double e = Enredo(o); if (e < menos - 0.01) { menos = e; mejor = o; } }
            if (izquierda) izq = mejor; else der = mejor;
            Entran(mejor, s, izquierda);
        }
        static IEnumerable<List<Cartel>> Ordenes(List<Cartel> l)
        {
            if (l.Count < 2) { yield return new List<Cartel>(l); yield break; }
            for (int i = 0; i < l.Count; i++) { var r = new List<Cartel>(l); r.RemoveAt(i); foreach (var o in Ordenes(r)) { o.Insert(0, l[i]); yield return o; } }
        }
        // Cada cruce entre dos guías vale 10; una guía que pasa por arriba del punto de otra, 3; y un poco por el largo, para elegir la más corta
        double Enredo(List<Cartel> l)
        {
            double e = 0; var g = new List<Point[]>(); foreach (var c in l) g.Add(Guia(c));
            for (int i = 0; i < g.Count; i++)
            {
                e += (Math.Abs(g[i][0].X - g[i][2].X) + Math.Abs(g[i][0].Y - g[i][2].Y)) / 2000;
                for (int k = 0; k < g.Count; k++)
                {
                    if (k > i) for (int a = 0; a < 2; a++) for (int b = 0; b < 2; b++) if (Cruza(g[i][a], g[i][a + 1], g[k][b], g[k][b + 1])) e += 10;
                    if (k != i) for (int a = 0; a < 2; a++) if (Lejos(g[k][2], g[i][a], g[i][a + 1]) < 9) e += 3;
                }
            }
            return e;
        }
        static double Lado(Point a, Point b, Point c) { return (b.X - a.X) * (c.Y - a.Y) - (b.Y - a.Y) * (c.X - a.X); }
        static bool Cruza(Point a, Point b, Point c, Point d) { return Lado(a, b, c) * Lado(a, b, d) < 0 && Lado(c, d, a) * Lado(c, d, b) < 0; }
        static double Lejos(Point p, Point a, Point b)
        {
            double x = b.X - a.X, y = b.Y - a.Y, n = x * x + y * y, t = n < 0.01 ? 0 : Math.Max(0, Math.Min(1, ((p.X - a.X) * x + (p.Y - a.Y) * y) / n)); x = a.X + t * x - p.X; y = a.Y + t * y - p.Y;
            return Math.Sqrt(x * x + y * y);
        }
        // La guía de un cartel: sale derecha del nombre y dobla en diagonal hasta el punto
        Point[] Guia(Cartel c)
        {
            var a = En(c.A); double x0 = c.Izq ? c.Borde + 9 : c.Borde - 9, y = Math.Round(c.Y + c.Medio) + 0.5, dy = Math.Abs(a.Y - y), xe = c.Izq ? Math.Max(x0 + 12, a.X - dy) : Math.Min(x0 - 12, a.X + dy);
            if (c.Izq ? xe > a.X : xe < a.X) xe = a.X;
            return new[] { new Point(x0, y), new Point(xe, y), a };
        }

        void Marco(Size s, double ancho, double corre)
        {
            var k = contorno.Cuerpo; double w = ancho / k.Width, h = w * prop, libre = (s.Width - ancho) / 2;
            marco = new Rect(libre + libre * corre - k.X * w, (s.Height - k.Height * h) / 2 - k.Y * h, w, h);
        }

        bool Entran(List<Cartel> l, Size s, bool izquierda)
        {
            if (l.Count == 0) return true;
            foreach (double sube in izquierda ? new[] { 0, -0.10, -0.20, -0.30, -0.40, 0.12, 0.25 } : new[] { 0, 0.10, -0.12, 0.20, -0.22, 0.30, -0.32 })
            {
                Alturas(l, s, sube * s.Height);
                bool bien = true;
                foreach (var c in l)
                {
                    double b = contorno.Borde((c.Y - 4 - marco.Y) / marco.Height, (c.Y + c.Tam.Height + 4 - marco.Y) / marco.Height, izquierda), aire = 24;
                    if (izquierda) { c.Borde = b > 1.5 ? marco.X + marco.Width * c.A.X - 40 : marco.X + marco.Width * b - aire; c.Borde = Math.Min(c.Borde, marco.X + marco.Width * c.A.X - 26); if (c.Borde - c.Tam.Width < 0) bien = false; }
                    else { c.Borde = b < 0 ? marco.X + marco.Width * c.A.X + 40 : marco.X + marco.Width * b + aire; c.Borde = Math.Max(c.Borde, marco.X + marco.Width * c.A.X + 26); if (c.Borde + c.Tam.Width > s.Width) bien = false; }
                }
                if (bien) return true;
            }
            return false;
        }

        // Cada cartel a la altura de su punto, separados y sin salirse
        void Alturas(List<Cartel> l, Size s, double sube)
        {
            const double aire = 14;
            foreach (var c in l) c.Y = marco.Y + marco.Height * c.A.Y - c.Medio + sube;
            for (int v = 0; v < 40; v++)
            {
                for (int i = 0; i + 1 < l.Count; i++) { double falta = l[i].Y + l[i].Tam.Height + aire - l[i + 1].Y; if (falta > 0) { l[i].Y -= falta / 2; l[i + 1].Y += falta / 2; } }
                foreach (var c in l) c.Y = Math.Max(2, Math.Min(s.Height - c.Tam.Height - 2, c.Y));
            }
        }

        protected override Size MeasureOverride(Size a)
        {
            double w = double.IsInfinity(a.Width) ? 800 : a.Width, h = double.IsInfinity(a.Height) ? w * prop : a.Height; hecho = new Size(w, h);
            Acomodar(hecho);
            foreach (var c in capas) c.Img.Measure(new Size(c.R.Width * marco.Width, c.R.Height * marco.Height));
            rayas.Measure(hecho); return hecho;
        }

        protected override Size ArrangeOverride(Size f)
        {
            if (Math.Abs(f.Width - hecho.Width) > 0.5 || Math.Abs(f.Height - hecho.Height) > 0.5) { hecho = f; Acomodar(f); }
            foreach (var c in capas) c.Img.Arrange(new Rect(marco.X + c.R.X * marco.Width, marco.Y + c.R.Y * marco.Height, c.R.Width * marco.Width, c.R.Height * marco.Height));
            foreach (var c in carteles) c.Caja.Arrange(conCarteles ? new Rect(c.Izq ? c.Borde - c.Tam.Width : c.Borde, c.Y, c.Tam.Width, c.Tam.Height) : new Rect(-4000, -4000, c.Caja.DesiredSize.Width, c.Caja.DesiredSize.Height));
            rayas.Arrange(new Rect(f)); rayas.InvalidateVisual(); InvalidateVisual();
            return f;
        }

        Point En(Point p) { return new Point(marco.X + p.X * marco.Width, marco.Y + p.Y * marco.Height); }

        // Atrás de todo: el halo y el resplandor de lo que falla
        protected override void OnRender(DrawingContext dc)
        {
            dc.DrawRectangle(Brushes.Transparent, null, new Rect(RenderSize));
            var k = contorno.Cuerpo;
            // Hacia los bordes se apaga de a poco: si no, se ve dónde termina la caja
            dc.PushOpacityMask(Apagar(RenderSize.Width, 0)); dc.PushOpacityMask(Apagar(0, RenderSize.Height));
            if (Halo > 0)
            {
                var c = En(new Point(k.X + k.Width / 2, k.Y + k.Height * 0.55)); double rx = k.Width * marco.Width * 0.62, ry = k.Height * marco.Height * 0.86;
                var g = new RadialGradientBrush { GradientStops = { new GradientStop(Paleta.C("#122028", 0.95 * Halo), 0), new GradientStop(Paleta.C("#0A1117", 0.8 * Halo), 0.55), new GradientStop(Paleta.C("#05080B", 0), 1) } }; g.Freeze();
                dc.DrawEllipse(g, null, c, rx, ry);
            }
            foreach (var b in brillos)
            {
                var g = new RadialGradientBrush { GradientStops = { new GradientStop(Paleta.C(b.Color, 0.36), 0), new GradientStop(Paleta.C(b.Color, 0.13), 0.5), new GradientStop(Paleta.C(b.Color, 0), 1) } }; g.Freeze();
                double r = b.R * marco.Width; dc.DrawEllipse(g, null, En(b.C), r, r * 0.8);
            }
            dc.Pop(); dc.Pop();
        }
        static Brush Apagar(double w, double h)
        {
            double f = Math.Min(0.2, 46 / Math.Max(1, w + h));
            var g = new LinearGradientBrush { MappingMode = BrushMappingMode.Absolute, StartPoint = new Point(0, 0), EndPoint = new Point(w, h), GradientStops = { new GradientStop(Color.FromArgb(0, 0, 0, 0), 0), new GradientStop(Color.FromArgb(120, 0, 0, 0), f * 0.45), new GradientStop(Colors.Black, f), new GradientStop(Colors.Black, 1 - f), new GradientStop(Color.FromArgb(120, 0, 0, 0), 1 - f * 0.45), new GradientStop(Color.FromArgb(0, 0, 0, 0), 1) } };
            g.Freeze(); return g;
        }

        internal void PintarEncima(DrawingContext dc)
        {
            foreach (var c in cables)
            {
                dc.DrawLine(new Pen(Paleta.P("#BFE6F5", 0.14), 6), En(c[0]), En(c[1]));
                dc.DrawLine(new Pen(Paleta.P("#DDF1F9", 0.75), 1.5), En(c[0]), En(c[1]));
            }
            if (conCarteles)
                foreach (var c in carteles)
                {
                    var k = Guia(c); var g = new StreamGeometry(); using (var q = g.Open()) { q.BeginFigure(k[0], false, false); q.LineTo(k[1], true, true); q.LineTo(k[2], true, true); } g.Freeze();
                    dc.DrawGeometry(null, new Pen(Paleta.P(c.Falla ? c.Color : "#CFE3EC", c.Falla ? 0.95 : 0.55), 1.2) { LineJoin = PenLineJoin.Round }, g);
                }
            foreach (var c in carteles) { var a = En(c.A); dc.DrawEllipse(null, new Pen(Paleta.P(c.Color, 0.45), 1.2), a, 8.5, 8.5); dc.DrawEllipse(Paleta.P(c.Color), null, a, 3.8, 3.8); }
            foreach (var p in puntos)
            {
                var a = En(p.A);
                if (string.IsNullOrEmpty(p.Numero)) { dc.DrawEllipse(null, new Pen(Paleta.P(p.Color, 0.45), 1.2), a, 8.5, 8.5); dc.DrawEllipse(Paleta.P(p.Color), null, a, 3.8, 3.8); continue; }
                dc.DrawEllipse(Paleta.P(p.Lleno ? p.Color : "#0A1015", p.Lleno ? 1 : 0.86), new Pen(Paleta.P(p.Color, 0.9), 1.2), a, 11, 11);
                var t = Paleta.T(p.Numero, 13, p.Lleno ? Paleta.Fondo : p.Color, true); dc.DrawText(t, new Point(a.X - t.Width / 2, a.Y - t.Height / 2));
            }
        }
    }

    // Acomoda tarjetas en columnas iguales que llenan todo el ancho. Entran tantas como permita el ancho mínimo
    public class Rejilla : Panel
    {
        public static readonly DependencyProperty MinimoProperty = DependencyProperty.Register("Minimo", typeof(double), typeof(Rejilla), new FrameworkPropertyMetadata(220.0, FrameworkPropertyMetadataOptions.AffectsMeasure));
        public static readonly DependencyProperty AireProperty = DependencyProperty.Register("Aire", typeof(double), typeof(Rejilla), new FrameworkPropertyMetadata(16.0, FrameworkPropertyMetadataOptions.AffectsMeasure));
        public static readonly DependencyProperty MaximoProperty = DependencyProperty.Register("Maximo", typeof(int), typeof(Rejilla), new FrameworkPropertyMetadata(12, FrameworkPropertyMetadataOptions.AffectsMeasure));
        public double Minimo { get { return (double)GetValue(MinimoProperty); } set { SetValue(MinimoProperty, value); } }
        public double Aire { get { return (double)GetValue(AireProperty); } set { SetValue(AireProperty, value); } }
        public static readonly DependencyProperty AireVProperty = DependencyProperty.Register("AireV", typeof(double), typeof(Rejilla), new FrameworkPropertyMetadata(double.NaN, FrameworkPropertyMetadataOptions.AffectsMeasure));
        public double AireV { get { return (double)GetValue(AireVProperty); } set { SetValue(AireVProperty, value); } }      // entre renglones; sin poner, el mismo que entre columnas
        double Entre { get { return double.IsNaN(AireV) ? Aire : AireV; } }
        public int Maximo { get { return (int)GetValue(MaximoProperty); } set { SetValue(MaximoProperty, value); } }
        public int Columnas(double ancho) { return Math.Max(1, Math.Min(Maximo, (int)Math.Floor((ancho + Aire) / (Minimo + Aire)))); }

        List<UIElement> Visibles() { var l = new List<UIElement>(); foreach (UIElement x in InternalChildren) if (x != null && x.Visibility != Visibility.Collapsed) l.Add(x); return l; }
        protected override Size MeasureOverride(Size a)
        {
            double w = double.IsInfinity(a.Width) ? 900 : a.Width, alto = 0, fila = 0; int n = Columnas(w), i = 0; double c = Math.Max(1, (w - Aire * (n - 1)) / n);
            foreach (UIElement x in InternalChildren)
            {
                if (x == null) continue;
                x.Measure(new Size(c, double.PositiveInfinity)); if (x.Visibility == Visibility.Collapsed) continue;
                fila = Math.Max(fila, x.DesiredSize.Height); i++;
                if (i % n == 0) { alto += fila + Entre; fila = 0; }
            }
            if (fila > 0) alto += fila + Entre;
            return new Size(w, Math.Max(0, alto - Entre));
        }
        protected override Size ArrangeOverride(Size f)
        {
            var l = Visibles(); int n = Columnas(f.Width); double c = Math.Max(1, (f.Width - Aire * (n - 1)) / n), y = 0;
            for (int i = 0; i < l.Count; i += n)
            {
                double fila = 0; for (int k = i; k < Math.Min(l.Count, i + n); k++) fila = Math.Max(fila, l[k].DesiredSize.Height);
                for (int k = i; k < Math.Min(l.Count, i + n); k++) l[k].Arrange(new Rect((k - i) * (c + Aire), y, c, fila));
                y += fila + Entre;
            }
            return f;
        }
    }

    // El encabezado de una pantalla: el título a la izquierda y los botones a la derecha. Si no entran, los botones pasan abajo, en una fila
    public class Cabecera : Panel
    {
        double minimo = 330; const double Aire = 24, Abajo = 14;
        public double Minimo { get { return minimo; } set { minimo = value; InvalidateMeasure(); } }      // lo menos que necesita el título
        public bool Apilada { get; private set; }

        protected override Size MeasureOverride(Size a)
        {
            if (InternalChildren.Count < 2) { foreach (UIElement x in InternalChildren) { x.Measure(a); return x.DesiredSize; } return new Size(); }
            var t = InternalChildren[0]; var b = InternalChildren[1]; double w = double.IsInfinity(a.Width) ? 900 : a.Width;
            b.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity)); double bw = b.DesiredSize.Width;
            Apilada = bw > 0 && w - bw - Aire < Minimo;
            t.Measure(new Size(Apilada || bw <= 0 ? w : w - bw - Aire, double.PositiveInfinity));
            if (!Apilada) return new Size(w, Math.Max(t.DesiredSize.Height, b.DesiredSize.Height));
            b.Measure(new Size(w, double.PositiveInfinity)); return new Size(w, t.DesiredSize.Height + Abajo + b.DesiredSize.Height);
        }
        protected override Size ArrangeOverride(Size f)
        {
            if (InternalChildren.Count < 2) { foreach (UIElement x in InternalChildren) x.Arrange(new Rect(f)); return f; }
            var t = InternalChildren[0]; var b = InternalChildren[1]; double bw = b.DesiredSize.Width;
            if (Apilada) { t.Arrange(new Rect(0, 0, f.Width, t.DesiredSize.Height)); b.Arrange(new Rect(0, t.DesiredSize.Height + Abajo, Math.Min(bw, f.Width), b.DesiredSize.Height)); }
            else { t.Arrange(new Rect(0, 0, Math.Max(0, bw <= 0 ? f.Width : f.Width - bw - Aire), f.Height)); b.Arrange(new Rect(Math.Max(0, f.Width - bw), 0, bw, b.DesiredSize.Height)); }
            return f;
        }
    }

    // ---------------------------------------------------------------- Armar el auto ----
    public static class AutoPorDentro
    {
        const string Rojo = "#FF4E42";
        // Cada pieza, en qué zona cuenta y en qué lugar del auto se pone. Las de más van en los huecos del vano del motor
        static readonly Dictionary<string, string[]> Donde = new Dictionary<string, string[]>
        {
            {"motor", new[] {"motor","motor","1"}}, {"refrigeracion", new[] {"refrigeracion","refrigeracion","1"}}, {"bateria", new[] {"bateria","bateria","1"}}, {"alternador", new[] {"bateria","+","1.7"}}, {"arranque", new[] {"motor","+","1.7"}},
            {"escape", new[] {"escape","escape","1"}}, {"catalizador", new[] {"escape","escape","0.9"}}, {"sonda", new[] {"escape","escape","0.8"}}, {"dpf", new[] {"escape","escape","1"}}, {"scr", new[] {"escape","escape","1"}},
            {"tanque", new[] {"tanque","tanque","1"}}, {"eje", new[] {"tanque","tanque","1"}}, {"hibrido", new[] {"motor","red","1.8"}}, {"caja", new[] {"caja","caja","1"}}, {"abs", new[] {"frenos","c-frenos","1.4"}}, {"freno", new[] {"frenos","frenos","1"}}, {"direccion", new[] {"frenos","c-direccion","2"}},
            {"airbag", new[] {"airbag","airbag","1"}}, {"puerta", new[] {"airbag","c-carroceria","1.7"}}, {"aire", new[] {"airbag","+","1.5"}}, {"red", new[] {"red","red","1.9"}}, {"ecu", new[] {"red","red","1.1"}}, {"tablero", new[] {"tablero","c-tablero","1.4"}}, {"pedal", new[] {"motor","c-direccion","1.1"}},
            {"turbo", new[] {"motor","+","1.7"}}, {"egr", new[] {"motor","+","1.8"}}, {"admision", new[] {"motor","+","2"}}, {"inyeccion", new[] {"motor","+","2"}}, {"inyector", new[] {"motor","+","1.4"}}, {"bombaalta", new[] {"motor","+","1.4"}}, {"encendido", new[] {"motor","+","1.7"}},
            {"precalentador", new[] {"motor","+","1.6"}}, {"detonacion", new[] {"motor","+","1.4"}}, {"distribucion", new[] {"motor","+","1.7"}}, {"aceite", new[] {"motor","+","1.7"}}, {"airesec", new[] {"motor","+","1.8"}}
        };
        // De atrás para adelante
        static readonly string[] Siempre = { "refrigeracion", "tanque", "caja", "motor", "bateria", "escape" };
        static readonly string[] Huecos = { "c-motor", "c-frenos" };
        static readonly Dictionary<string, string> Cortos = new Dictionary<string, string> { { "motor", "Motor" }, { "escape", "Escape" }, { "caja", "Caja" }, { "tanque", "Tanque" }, { "bateria", "Batería" }, { "frenos", "Frenos" }, { "airbag", "Airbag" }, { "red", "Comunicación" }, { "refrigeracion", "Refrigeración" }, { "tablero", "Tablero" } };
        static readonly CultureInfo Es = CultureInfo.GetCultureInfo("es-AR");

        static int Peso(string n) { return n == "problema" ? 3 : n == "atencion" ? 2 : n == "ok" ? 1 : 0; }

        // La vista vacía de un auto: la foto o las líneas. null si no hay imagen
        public static Vista Nueva(AutoImagen im, bool foto)
        {
            if (im == null) return null;
            var d = Imagenes.Dentro(im.Id); var f = foto || d == null ? Imagenes.Foto(im.Id) as BitmapSource : null; var s = f ?? d;
            if (s == null) return null;
            var v = new Vista(s.PixelWidth, s.PixelHeight, Imagenes.Contorno(im.Id)); v.Tag = im.Id; return v;
        }
        // La carrocería va al final, arriba de las piezas
        static void Carroceria(Vista v, AutoImagen im, bool foto) { v.Poner(foto || Imagenes.Dentro(im.Id) == null ? Imagenes.Foto(im.Id) : Imagenes.Dentro(im.Id), new Rect(0, 0, 1, 1), ""); }

        static double[] Lugar(AutoImagen im, string cual)
        {
            double[] l; if (im.Lugares.TryGetValue(cual, out l)) return l;
            Point p; if (im.Puntos.TryGetValue(cual, out p)) return new[] { p.X, p.Y, 0.1 };
            return null;
        }

        // Todo lo que se sabe de una zona, en dos renglones
        class Dato { public string Zona, Nivel, Nombre, Detalle, Largo; public Point A; public bool Hay; }

        public static Vista Resultado(string id, Revision rv, bool foto, double letra)
        {
            var im = Imagenes.Buscar(id); var v = Nueva(im, foto); if (v == null) return null;
            v.Letra = letra;
            var zonas = Resumen.Zonas(rv); var piezas = Piezas.Ver(rv); var datos = new Dictionary<string, Dato>(); var orden = new List<string>();
            foreach (var z in zonas) { datos[z.Id] = new Dato { Zona = z.Id, Nivel = z.Nivel, Nombre = Cortos[z.Id], Detalle = z.Nivel == "ok" ? "Sin fallas" : Corto(z.Detalle), Largo = z.Detalle }; orden.Add(z.Id); }
            // Las piezas de cada zona: se dibuja la peor de cada lugar
            var enLugar = new Dictionary<string, PiezaVista>(); var usadas = new List<string>(); int hueco = 0;
            foreach (var p in piezas)       // vienen ordenadas: primero las que fallan
            {
                string[] q; if (!Donde.TryGetValue(p.Id, out q)) continue;
                string lugar = q[1];
                if (lugar == "+") { if (p.Nivel == "ok" || !p.HayImagen) lugar = ""; else if (hueco < Huecos.Length) lugar = Huecos[hueco++]; else lugar = ""; }
                if (lugar.Length > 0 && !enLugar.ContainsKey(lugar)) enLugar[lugar] = p;
                Dato d;
                if (!datos.TryGetValue(q[0], out d)) { d = new Dato { Zona = q[0], Nivel = "", Nombre = Cortos[q[0]], Detalle = "", Largo = "" }; datos[q[0]] = d; orden.Add(q[0]); }
                // Si el auto nombró una parte («cilindro 2»), el cartel dice esa y no solo «luz de falla prendida», que ya está arriba y en la lista
                bool precisa = p.Nivel == "atencion" && d.Nivel == "problema" && p.HayImagen && !usadas.Contains(q[0]);
                if (Peso(p.Nivel) > Peso(d.Nivel) || precisa || (p.Nivel == d.Nivel && !usadas.Contains(q[0]) && p.Nivel != "ok"))
                {
                    string antes = d.Largo; usadas.Add(q[0]); d.Nivel = p.Nivel;
                    if (p.Nivel != "ok") { d.Nombre = Titulo(p); d.Detalle = p.Dice.Count > 0 ? Corto(p.Dice[0]) : d.Detalle; d.Largo = string.Join("\n", p.Dice.ToArray()) + (precisa && antes.Length > 0 ? "\n" + antes : ""); }
                    else { d.Detalle = "Sin fallas"; d.Largo = string.Join("\n", p.Dice.ToArray()); }
                }
            }
            // Lo medido, con su número
            foreach (var x in rv.Instantaneos) if (x.Pid == 0x05 && datos.ContainsKey("refrigeracion") && datos["refrigeracion"].Nivel == "ok") datos["refrigeracion"].Detalle = string.Format(Es, "{0:N0} °C, normal", x.Valor);
            if (datos["bateria"].Nivel == "ok" && !double.IsNaN(rv.TensionBateria)) datos["bateria"].Detalle = string.Format(Es, "{0:N1} V, bien", rv.TensionBateria);
            // Si lo que falla en el motor es solo la temperatura, ya lo dice el cartel de la refrigeración
            if (datos.ContainsKey("refrigeracion") && Peso(datos["refrigeracion"].Nivel) > 1 && !usadas.Contains("motor") && datos["motor"].Largo.IndexOf('·') < 0 && datos["motor"].Largo.StartsWith("Motor", StringComparison.Ordinal)) orden.Remove("motor");

            if (!foto && im.Lugares.Count > 0)
            {
                var poner = new List<string>(); foreach (var x in new[] { "c-frenos", "frenos" }) if (enLugar.ContainsKey(x)) poner.Add(x);
                foreach (var x in Siempre) poner.Add(x);
                foreach (var x in new[] { "red", "airbag", "c-tablero", "c-direccion", "c-carroceria", "c-motor" }) if (enLugar.ContainsKey(x)) poner.Add(x);
                foreach (var x in poner) PonerPieza(v, im, rv, x, enLugar.ContainsKey(x) ? enLugar[x] : null, datos);
            }
            Carroceria(v, im, foto);
            foreach (var z in orden)
            {
                var d = datos[z]; if (Peso(d.Nivel) == 0) continue;
                if (!d.Hay) { var l = Lugar(im, z == "tablero" ? "c-tablero" : z == "refrigeracion" ? "refrigeracion" : z); if (l == null) l = Lugar(im, z == "tablero" ? "airbag" : "motor"); if (l == null) continue; d.A = new Point(l[0], l[1]); }
                v.Rotular(d.A, d.Nombre, d.Detalle, Paleta.Nivel(d.Nivel), Peso(d.Nivel) > 1, d.Largo, false);
            }
            return v;
        }

        static void PonerPieza(Vista v, AutoImagen im, Revision rv, string lugar, PiezaVista p, Dictionary<string, Dato> datos)
        {
            var l = Lugar(im, lugar); if (l == null) return;
            double mas = 1; string zona = lugar;
            if (p != null) { var q = Donde[p.Id]; mas = double.Parse(q[2], CultureInfo.InvariantCulture); zona = q[0]; }
            Dato d; datos.TryGetValue(zona, out d);
            string nombre = p != null && p.HayImagen ? p.Imagen : lugar == "motor" ? Piezas.MotorDe(rv) : lugar == "escape" ? Piezas.EscapeDe(rv) : lugar == "frenos" || lugar.StartsWith("c-", StringComparison.Ordinal) || lugar == "red" ? "" : lugar;
            Point? parte = null; BitmapSource s = null;
            if (nombre.Length > 0)
            {
                bool pinta = p != null && p.HayImagen;
                s = Dibujos.PiezaConLuz(nombre, pinta ? p.Partes : null, out parte);
            }
            bool falla = p != null && Peso(p.Nivel) > 1 || p == null && d != null && Peso(d.Nivel) > 1 && zona == lugar;
            string nivel = p != null ? p.Nivel : d != null ? d.Nivel : "";
            double w = l[2] * mas, h = w * 0.78 * 16 / 9; var c = new Point(l[0], l[1]);
            var a = parte.HasValue ? new Point(c.X - w / 2 + parte.Value.X * w, c.Y - h / 2 + parte.Value.Y * h) : c;
            if (falla) v.Resplandor(a, Math.Max(0.055, w * 0.55), Paleta.Nivel(nivel));
            if (s != null) v.Pieza(s, l, mas, d == null || Peso(d.Nivel) == 0 ? "" : d.Nombre + ": " + d.Largo);
            if (parte.HasValue) v.Encendidas++;
            // El cartel de la zona señala la parte que falla (o la primera que dio bien)
            if (d != null && (!d.Hay || falla && Peso(nivel) == Peso(d.Nivel)) && (p == null || Peso(p.Nivel) == Peso(d.Nivel))) { d.A = a; d.Hay = true; }
        }

        static string Titulo(PiezaVista p) { string d = p.Donde; return d.Length > 0 && d.IndexOf(',') < 0 && d.Length <= 26 ? (d.StartsWith("Cilindro", StringComparison.Ordinal) ? "Motor, " + d.ToLowerInvariant() : d) : p.Id == "motor" ? "Motor" : p.Titulo; }
        // «P0420 · Título del código (guardado)» -> sin lo del paréntesis del final; de una lista, lo primero
        static string Corto(string s)
        {
            if (s.StartsWith("Medido: ", StringComparison.Ordinal)) s = s.Substring(8, 1).ToUpper(Es) + s.Substring(9);
            int k = s.LastIndexOf(" (", StringComparison.Ordinal); if (k > 8 && s.EndsWith(")", StringComparison.Ordinal)) s = s.Substring(0, k);
            var m = System.Text.RegularExpressions.Regex.Match(s, "^([PCBU][0-9A-F]{4}[^·]*?) · (?=[PCBU][0-9A-F]{4})"); if (m.Success) s = m.Groups[1].Value;
            k = s.IndexOf(". ", StringComparison.Ordinal); return k > 12 ? s.Substring(0, k) : s;
        }

        // ---- Las computadoras en su lugar -------------------------------------------------------------------------
        static string LugarDe(string nombre)
        {
            string n = nombre.ToLowerInvariant();
            return n.StartsWith("motor") ? "c-motor" : n.IndexOf("abs") >= 0 || n.StartsWith("freno") ? "c-frenos" : n.StartsWith("tablero") ? "c-tablero" : n.StartsWith("direcc") ? "c-direccion" : n.StartsWith("caja") ? "c-caja" : n.StartsWith("airbag") ? "c-airbag" : "c-carroceria";
        }
        static readonly string[] Orden = { "c-frenos", "c-motor", "c-direccion", "c-caja", "c-tablero", "c-airbag", "c-carroceria" };

        class Compu { public string Lugar, Nombre, Detalle, Color, Letra, Largo; public bool Falla, Grande; }
        static Vista ConComputadoras(string id, List<Compu> l, bool cables)
        {
            var im = Imagenes.Buscar(id); var v = Nueva(im, false); if (v == null) return null;
            v.AnchoCartel = 150;
            l.Sort(delegate(Compu a, Compu b) { return Array.IndexOf(Orden, a.Lugar).CompareTo(Array.IndexOf(Orden, b.Lugar)); });
            var hechos = new Dictionary<string, int>(); var puestos = new List<KeyValuePair<Compu, Point>>();
            foreach (var c in l)
            {
                var q = Lugar(im, c.Lugar) ?? Lugar(im, "red"); if (q == null) continue;
                int n; hechos.TryGetValue(c.Lugar, out n); hechos[c.Lugar] = n + 1;       // dos en el mismo lugar: una al lado de la otra
                puestos.Add(new KeyValuePair<Compu, Point>(c, new Point(q[0] + n * 0.075, q[1] + n * 0.05)));
            }
            if (cables) for (int i = 0; i + 1 < puestos.Count; i++) v.Cable(puestos[i].Value, puestos[i + 1].Value);
            foreach (var x in puestos)
            {
                var q = new[] { x.Value.X, x.Value.Y, (Lugar(im, x.Key.Lugar) ?? new[] { 0, 0, 0.075 })[2] };
                if (x.Key.Falla) v.Resplandor(x.Value, 0.07, x.Key.Color);
                Point? parte; var p = new ParteVista { Id = "todo", Nivel = x.Key.Letra == "r" ? "problema" : x.Key.Letra == "a" ? "atencion" : x.Key.Letra == "v" ? "ok" : "" };
                var s = Dibujos.PiezaConLuz("ecu", p.Nivel.Length > 0 ? new List<ParteVista> { p } : null, out parte); if (s != null) v.Pieza(s, q, 1, x.Key.Nombre + ": " + x.Key.Largo);
            }
            Carroceria(v, im, false);
            foreach (var x in puestos) v.Rotular(x.Value, x.Key.Nombre, x.Key.Detalle, x.Key.Color, x.Key.Falla, x.Key.Largo, x.Key.Grande);
            return v;
        }

        public static Vista Computadoras(string id, Revision rv)
        {
            var l = new List<Compu>();
            foreach (var n in Resumen.Mapa(rv)) l.Add(new Compu { Lugar = LugarDe(n.Nombre), Nombre = n.Nombre.Replace(" (ABS)", ""), Detalle = n.Detalle, Largo = n.Detalle, Color = Paleta.Nivel(n.Nivel), Falla = Peso(n.Nivel) > 1, Letra = n.Nivel == "problema" ? "r" : n.Nivel == "atencion" ? "a" : n.Nivel == "ok" ? "v" : "" });
            return l.Count == 0 ? SoloAuto(id) : ConComputadoras(id, l, true);
        }

        public static Vista Km(string id, Revision rv)
        {
            var l = new List<Compu>(); double anotado = Kilometros.Anotados(rv.KmTablero);
            if (!double.IsNaN(anotado)) l.Add(new Compu { Lugar = "c-tablero", Nombre = anotado.ToString("N0", Es) + " km", Detalle = "Tablero, lo que anotaste", Largo = "Lo que marca el tablero, anotado por vos", Color = "#CFE3EC", Letra = "", Grande = true });
            foreach (var k in rv.Kms)
            {
                if (k.Descartado || (k.Lugar == "tablero" && !double.IsNaN(anotado))) continue;
                bool mal = !k.Dudoso && (k.Contra == "mas" || k.Contra == "menos");
                l.Add(new Compu { Lugar = LugarDe(k.Nombre), Nombre = k.Km.ToString("N0", Es) + " km", Detalle = k.Nombre, Largo = k.Nombre, Grande = true, Falla = mal, Letra = k.Dudoso ? "" : k.Contra == "mas" ? "r" : k.Contra == "menos" ? "a" : k.Contra == "igual" ? "v" : "", Color = k.Dudoso ? Paleta.Nivel("info") : k.Contra == "mas" ? Rojo : k.Contra == "menos" ? Paleta.Nivel("atencion") : k.Contra == "igual" ? Paleta.Nivel("ok") : "#CFE3EC" });
            }
            return l.Count == 0 ? SoloAuto(id) : ConComputadoras(id, l, false);
        }

        // Solo las líneas, con las piezas apagadas
        public static Vista SoloAuto(string id)
        {
            var im = Imagenes.Buscar(id); var v = Nueva(im, false); if (v == null) return null;
            Carroceria(v, im, false); return v;
        }
        // La foto sola, y el auto por dentro con todo apagado (la pantalla «Autos»)
        public static Vista SoloFoto(string id)
        {
            var im = Imagenes.Buscar(id); var v = Nueva(im, true); if (v == null) return null;
            Carroceria(v, im, true); return v;
        }
        public static Vista Apagado(string id)
        {
            var im = Imagenes.Buscar(id); var v = Nueva(im, false); if (v == null) return null;
            foreach (var x in Siempre) { var l = Lugar(im, x); var s = l == null || l.Length < 3 || im.Lugares.Count == 0 ? null : Dibujos.PiezaEntera(x == "motor" ? "motor-l4" : x == "escape" ? "escape2" : x); if (s != null) v.Pieza(s, l, 1, ""); }
            v.Suavizar(0.7); Carroceria(v, im, false); return v;
        }
        // Inicio: dónde se enchufa el adaptador
        public static Vista Adaptador(string id)
        {
            var im = Imagenes.Buscar(id); var v = Nueva(im, false); if (v == null) return null;
            var l = Lugar(im, "c-direccion") ?? Lugar(im, "bateria");
            if (l != null) v.Resplandor(new Point(l[0], l[1]), 0.10, "#DCEFF7");
            Carroceria(v, im, false); v.AnchoCartel = 210;
            if (l != null) v.Rotular(new Point(l[0], l[1]), "El adaptador va acá", "Abajo del volante,\ndel lado del que maneja", "#FFFFFF", false, "", false);
            return v;
        }

        // La pieza de la fama de un modelo: el auto con esa parte en ámbar
        public static Vista Fama(AutoFama x)
        {
            var im = Imagenes.Buscar(x.Imagen); var v = Nueva(im, false); if (v == null) return null;
            string[] q; string lugar = Donde.TryGetValue(x.Falla.Pieza, out q) ? (q[1] == "+" ? "motor" : q[1]) : "motor"; var l = Lugar(im, lugar);
            if (l != null)
            {
                var partes = new List<ParteVista>(); foreach (var p in x.Falla.Parte.Split(',')) if (p.Length > 0) partes.Add(new ParteVista { Id = p, Nivel = "atencion" });
                Point? parte; var s = Dibujos.PiezaConLuz(x.Falla.Imagen, partes, out parte);
                v.Resplandor(new Point(l[0], l[1]), Math.Max(0.09, l[2] * 0.6), Paleta.Nivel("atencion"));
                if (s != null) v.Pieza(s, l, lugar == "motor" || lugar == "escape" || lugar == "tanque" ? 1 : 1.25, x.Corta);
            }
            Carroceria(v, im, false); return v;
        }

        // Qué pieza se muestra al lado de cada dato en vivo: imagen y parte; null si no hay una que lo represente
        public static string[] DeDato(int pid, Revision rv)
        {
            switch (pid)
            {
                case 0x05: return new[] { "refrigeracion", "agua" };
                case 0x42: return new[] { "bateria", "todo" };
                case 0x0C: case 0x04: { string m = rv == null ? "" : Piezas.MotorDe(rv); return m.Length > 0 ? new[] { m, "" } : null; }
                case 0x06: case 0x07: case 0x08: case 0x09: case 0x44: case 0x0A: case 0x23: case 0x5E: { int n = rv == null ? 4 : rv.Auto.Cilindros; string i = "inyeccion" + n; return new[] { Piezas.Hay(i) ? i : "inyeccion4", "riel" }; }
                case 0x10: return new[] { "admision", "caudal" };
                case 0x0B: return new[] { "admision", "presion" };
                case 0x0F: return new[] { "admision", "temperatura" };
                case 0x11: case 0x45: return new[] { "admision", "mariposa" };
                case 0x2C: return new[] { "egr", "valvula" };
                case 0x5C: return new[] { "aceite", "aceite" };
                default: return null;
            }
        }
        // Una pieza sola con una parte prendida, sin nada que ver con las fallas de un auto
        public static FrameworkElement PiezaSuelta(string imagen, string parte, string nivel, double letra)
        {
            var x = Muestrario.Buscar(imagen); if (x == null) return null;
            var v = Muestrario.Armar(imagen, "", ""); foreach (var p in v.Partes) { p.Corto = ""; if (p.Id == parte) p.Nivel = nivel == "info" ? "" : nivel; }
            return Dibujos.Pieza(v, letra);
        }

        // ---- En chico, para las tarjetas: una sola imagen ya armada ------------------------------------------------
        static readonly Dictionary<string, BitmapSource> chicas = new Dictionary<string, BitmapSource>();
        public static ImageSource Chica(string id, string pieza, string color)
        {
            string k = id + "|" + pieza + "|" + color; BitmapSource r; if (chicas.TryGetValue(k, out r)) return r;
            var im = Imagenes.Buscar(id); var a = Imagenes.DentroChica(id); if (im == null || a == null) return Imagenes.Miniatura(id);
            var l = new List<KeyValuePair<Rect, BitmapSource>>();
            foreach (var x in pieza.Length > 0 ? new[] { pieza } : new[] { "refrigeracion", "tanque", "caja", "motor-l4", "bateria", "escape2" })
            {
                string id0 = x.StartsWith("motor-", StringComparison.Ordinal) ? "motor" : x.StartsWith("escape", StringComparison.Ordinal) ? "escape" : x; string[] q; string lugar = Donde.TryGetValue(id0, out q) ? (q[1] == "+" ? "motor" : q[1]) : "motor"; var p = Lugar(im, lugar); var s = MiniPieza(x, color); if (p == null) continue;
                double w = p[2] * 0.95 * (pieza.Length > 0 && lugar != "motor" && lugar != "escape" && lugar != "tanque" ? 1.35 : 1), h = w * 300 / 452 * 16 / 9;
                if (s != null) l.Add(new KeyValuePair<Rect, BitmapSource>(new Rect(p[0] - w / 2, p[1] - h / 2, w, h), s));
                if (pieza.Length > 0) l.Insert(0, new KeyValuePair<Rect, BitmapSource>(new Rect(p[0] - w * 0.8, p[1] - h * 0.8, w * 1.6, h * 1.6), Mancha(color)));
            }
            r = Estudio.Juntar(a, l); if (chicas.Count > 220) chicas.Clear(); chicas[k] = r; return r;
        }
        static readonly Dictionary<string, BitmapSource> minis = new Dictionary<string, BitmapSource>();
        static BitmapSource MiniPieza(string id, string color)
        {
            string k = id + "-" + color; BitmapSource s;
            if (!minis.TryGetValue(k, out s)) minis[k] = s = Estudio.Pieza(System.IO.Path.Combine(Piezas.Carpeta, "mini", k + ".jpg"), null, false);
            return s;
        }
        static readonly Dictionary<string, BitmapSource> manchas = new Dictionary<string, BitmapSource>();
        static BitmapSource Mancha(string color)
        {
            BitmapSource s; if (manchas.TryGetValue(color, out s)) return s;
            string c = Paleta.Nivel(color == "r" ? "problema" : color == "a" ? "atencion" : color == "v" ? "ok" : "info");
            var v = new DrawingVisual(); using (var dc = v.RenderOpen()) dc.DrawEllipse(new RadialGradientBrush { GradientStops = { new GradientStop(Paleta.C(c, 0.5), 0), new GradientStop(Paleta.C(c, 0.16), 0.5), new GradientStop(Paleta.C(c, 0), 1) } }, null, new Point(60, 60), 60, 60);
            var r = new RenderTargetBitmap(120, 120, 96, 96, PixelFormats.Pbgra32); r.Render(v); r.Freeze(); return manchas[color] = r;
        }
    }
}

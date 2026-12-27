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
        class Cartel { public Point A; public StackPanel Caja; public TextBlock Nombre, Detalle; public string Color; public bool Falla, Izq, Va = true; public double Y, Medio, Borde; public Size Tam; }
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
        public void Rotular(Point a, string nombre, string detalle, string color, bool falla, string cuenta, bool grande) { Rotular(a, nombre, detalle, color, falla, cuenta, grande, 0); }
        // mas: cuántas cosas más hay de lo mismo (se leen pasando el mouse y en la lista)
        public void Rotular(Point a, string nombre, string detalle, string color, bool falla, string cuenta, bool grande, int mas)
        {
            // Dos cosas en el mismo lugar: una al lado de la otra, para que se vean las dos
            while (carteles.Exists(delegate(Cartel c) { return Math.Abs(c.A.X - a.X) < 0.02 && Math.Abs(c.A.Y - a.Y) < 0.03; })) a = new Point(a.X + 0.035, a.Y + 0.01);
            var n = new TextBlock { Text = nombre, FontSize = (grande ? 19 : 14.5) * Letra, FontWeight = FontWeights.SemiBold, FontFamily = Paleta.Letra, Foreground = Paleta.P(falla ? color : Paleta.Texto), TextWrapping = TextWrapping.Wrap };
            var d = new TextBlock { Text = detalle, FontSize = 13 * Letra, FontFamily = Paleta.Letra, Foreground = Paleta.P(Paleta.Mudo), TextWrapping = TextWrapping.Wrap, TextTrimming = TextTrimming.CharacterEllipsis, LineHeight = 17 * Letra, LineStackingStrategy = LineStackingStrategy.BlockLineHeight, MaxHeight = (falla ? 68 : 51) * Letra };
            if (detalle.Length == 0) d.Visibility = Visibility.Collapsed;
            var s = new StackPanel(); s.Children.Add(n); s.Children.Add(d);
            if (mas > 0) s.Children.Add(new TextBlock { Text = "y " + mas + " más", FontSize = 13 * Letra, FontFamily = Paleta.Letra, Foreground = Paleta.P(Paleta.Suave) });
            if (!string.IsNullOrEmpty(cuenta)) s.ToolTip = cuenta;
            SetZIndex(s, 6); Children.Add(s);
            hecho = Size.Empty; carteles.Add(new Cartel { A = a, Caja = s, Nombre = n, Detalle = d, Color = color, Falla = falla });
        }

        // Para cuando hay poco alto (el informe con muchas fallas): menos renglones por cartel y, si hace falta, solo los de lo que falla
        public void Abreviar(int renglones, bool soloFallas)
        {
            foreach (var c in new List<Cartel>(carteles))
            {
                c.Detalle.MaxHeight = 17 * Letra * renglones;
                // En un solo renglón entra el código, no la explicación: a medias no dice nada
                if (renglones == 1 && c.Detalle.Text.Length > 20) { var m = System.Text.RegularExpressions.Regex.Match(c.Detalle.Text, "[PCBU][0-9A-F]{4}"); c.Detalle.Text = m.Value; if (m.Value.Length == 0) foreach (UIElement x in c.Caja.Children) if (x != c.Nombre) x.Visibility = Visibility.Collapsed; }
                if (!soloFallas || c.Falla) continue;
                Children.Remove(c.Caja); carteles.Remove(c); puntos.Add(new Punto { A = c.A, Color = c.Color });
            }
            hecho = Size.Empty; InvalidateMeasure();
        }

        // ---- Dónde va cada cosa -------------------------------------------------------------------------------
        // Se busca el dibujo más grande con el que todos los carteles entran a los costados, cada uno a la altura que le conviene
        void Acomodar(Size s)
        {
            Ubicar(s); if (!conCarteles) return;
            SinCruces(s, true); SinCruces(s, false);
            // Si igual quedaron guías cruzadas, se prueba con el auto un poco más chico o más al costado: gana el que menos enreda
            double menos = Enredo(izq, der) + Enredo(der, izq); if (menos < 3) return;
            double ancho = marco.Width * contorno.Cuerpo.Width; var i0 = izq; var d0 = der; Rect m0 = marco; double f1 = 0, c1 = 0;
            foreach (double f in new[] { 1, 0.95, 0.90, 0.85 }) foreach (double c in new[] { 0, 0.5, -0.5, 1, -1 })
            {
                if (menos < 3 || !Otra(s, ancho * f, c, i0, d0)) continue;
                double e = Enredo(izq, der) + Enredo(der, izq) + (1 - f) * 8; if (e < menos - 0.5) { menos = e; f1 = f; c1 = c; }
            }
            if (f1 > 0) { Otra(s, ancho * f1, c1, i0, d0); return; }
            marco = m0; izq = i0; der = d0; SinCruces(s, true); SinCruces(s, false);
        }
        bool Otra(Size s, double ancho, double corre, List<Cartel> i, List<Cartel> d)
        {
            Marco(s, ancho, corre); izq = new List<Cartel>(i); der = new List<Cartel>(d);
            Comparison<Cartel> porAlto = delegate(Cartel a, Cartel b) { return a.A.Y.CompareTo(b.A.Y); }; izq.Sort(porAlto); der.Sort(porAlto);
            if (!Alguno(s, true) || !Alguno(s, false)) return false;
            SinCruces(s, true); SinCruces(s, false); return true;
        }
        // El primer orden que entra, si el de arriba a abajo no entra
        bool Alguno(Size s, bool izquierda)
        {
            var l = izquierda ? izq : der; if (Entran(l, s, izquierda)) return true; if (l.Count > 5) return false;
            foreach (var o in Ordenes(l)) if (Entran(o, s, izquierda)) { if (izquierda) izq = o; else der = o; return true; }
            return false;
        }
        void Ubicar(Size s)
        {
            var k = contorno.Cuerpo; double forma = k.Width / (k.Height * prop);       // ancho / alto del dibujo
            double borde = Math.Max(s.Height * Aire, puntos.Exists(delegate(Punto p) { return !string.IsNullOrEmpty(p.Numero); }) ? 15 : puntos.Count + carteles.Count > 0 ? 10 : 3);
            double alto = Math.Max(20, s.Height - 2 * borde), tope = Math.Min(s.Width, alto * forma), cw = AnchoCartel * Letra;
            foreach (var c in carteles) { c.Caja.Measure(new Size(cw, 400)); c.Tam = c.Caja.DesiredSize; c.Medio = c.Nombre.FontSize * 0.66; c.Va = true; }
            conCarteles = carteles.Count > 0 && s.Width >= Angosto;
            if (conCarteles && Probar(s, carteles, tope, 0.42)) return;
            // Sin lugar para todos, primero se callan los que están bien: de esos queda el punto
            var fallan = carteles.FindAll(delegate(Cartel c) { return c.Falla; });
            if (conCarteles && fallan.Count > 0 && fallan.Count < carteles.Count) { foreach (var c in carteles) c.Va = c.Falla; if (Probar(s, fallan, tope, 0.3)) return; }
            // Y si tampoco entran todas las fallas, las más graves
            if (conCarteles)
            {
                var graves = fallan.FindAll(delegate(Cartel c) { return c.Color == Paleta.Nivel("problema"); }); if (graves.Count == 0) graves = fallan;
                for (int n = Math.Min(4, graves.Count); n >= 1; n--)
                {
                    var l = graves.GetRange(0, n); foreach (var c in carteles) c.Va = l.Contains(c);
                    if (Probar(s, l, tope, 0.3)) return;
                }
            }
            conCarteles = false; izq = new List<Cartel>(); der = new List<Cartel>(); Marco(s, tope, 0);      // ni así: queda el dibujo con los puntos
        }
        bool Probar(Size s, List<Cartel> lista, double tope, double minimo)
        {
            var k = contorno.Cuerpo; var orden = new List<Cartel>(lista); orden.Sort(delegate(Cartel a, Cartel b) { return a.A.X.CompareTo(b.A.X); });
            izq = new List<Cartel>(); der = new List<Cartel>(); double medio = k.X + k.Width * 0.5;
            foreach (var c in orden) if (c.A.X < medio) izq.Add(c); else der.Add(c);
            // Repartidos: si de un lado hay muchos más, los del medio cruzan
            while (izq.Count > der.Count + 1 && izq.Count > 2) { der.Insert(0, izq[izq.Count - 1]); izq.RemoveAt(izq.Count - 1); }
            while (der.Count > izq.Count + 1 && der.Count > 2) { izq.Add(der[0]); der.RemoveAt(0); }
            foreach (var c in izq) c.Izq = true; foreach (var c in der) c.Izq = false;
            Comparison<Cartel> porAlto = delegate(Cartel a, Cartel b) { return a.A.Y.CompareTo(b.A.Y); }; izq.Sort(porAlto); der.Sort(porAlto);
            foreach (var c in lista) { c.Nombre.TextAlignment = c.Detalle.TextAlignment = c.Izq ? TextAlignment.Right : TextAlignment.Left; if (c.Caja.Children.Count > 2) ((TextBlock)c.Caja.Children[2]).TextAlignment = c.Nombre.TextAlignment; }
            for (double w = tope; w > Math.Max(120, tope * minimo); w *= 0.975)
                foreach (double corre in new[] { 0.0, 0.3, -0.3, 0.6, -0.6, 1.0, -1.0 })
                {
                    Marco(s, w, corre);
                    if (Entran(izq, s, true) && Entran(der, s, false)) return true;
                }
            return false;
        }
        // ¿Se leen los carteles con este tamaño? Si no, la ventana los pone abajo, en una fila
        public bool Cabe(double ancho, double alto) { var s = new Size(ancho, alto); Ubicar(s); hecho = Size.Empty; InvalidateMeasure(); return conCarteles && !carteles.Exists(delegate(Cartel c) { return !c.Va; }); }

        // Con el tamaño ya elegido, se prueba en qué orden van los carteles de cada lado para que las guías no se crucen
        void SinCruces(Size s, bool izquierda)
        {
            var l = izquierda ? izq : der; var otros = izquierda ? der : izq; if (l.Count == 0) return;
            var mejor = new List<Cartel>(l); double menos = Enredo(l, otros), alto = double.NaN; if (menos < 0.8) return;
            // También a otra altura: a veces alcanza con subir o bajar los carteles para que una guía no pase por arriba de otro punto
            foreach (var o in l.Count < 6 ? Ordenes(l) : Cambios(l)) foreach (double sube in izquierda ? SubeIzq : SubeDer)
            {
                if (!Entra(o, s, izquierda, sube)) continue;
                double e = Enredo(o, otros) + Math.Abs(sube) * 0.6; if (e < menos - 0.01) { menos = e; mejor = o; alto = sube; }
            }
            if (izquierda) izq = mejor; else der = mejor;
            if (double.IsNaN(alto)) Entran(mejor, s, izquierda); else Entra(mejor, s, izquierda, alto);
        }
        static IEnumerable<List<Cartel>> Ordenes(List<Cartel> l)
        {
            if (l.Count < 2) { yield return new List<Cartel>(l); yield break; }
            for (int i = 0; i < l.Count; i++) { var r = new List<Cartel>(l); r.RemoveAt(i); foreach (var o in Ordenes(r)) { o.Insert(0, l[i]); yield return o; } }
        }
        // Con muchos carteles son demasiados órdenes: solo se prueba cambiar dos de lugar
        static IEnumerable<List<Cartel>> Cambios(List<Cartel> l) { for (int i = 0; i < l.Count; i++) for (int k = i + 1; k < l.Count; k++) { var r = new List<Cartel>(l); r[i] = l[k]; r[k] = l[i]; yield return r; } }
        // Cada cruce entre dos guías vale 10; una guía que pasa por arriba del punto de otra, 3; y un poco por el largo, para elegir la más corta
        double Enredo(List<Cartel> l, List<Cartel> otros)
        {
            double e = 0; var g = new List<Point[]>(); foreach (var c in l) g.Add(Guia(c));
            for (int i = 0; i < g.Count; i++)
            {
                e += (Math.Abs(g[i][0].X - g[i][2].X) + Math.Abs(g[i][0].Y - g[i][2].Y)) / 2000;
                for (int k = 0; k < g.Count; k++)
                {
                    if (k > i) for (int a = 0; a < 2; a++) for (int b = 0; b < 2; b++) if (Cruza(g[i][a], g[i][a + 1], g[k][b], g[k][b + 1])) e += 10;
                    if (k != i) for (int a = 0; a < 2; a++) if (Lejos(g[k][2], g[i][a], g[i][a + 1]) < 12) e += 3;
                }
                foreach (var c in otros) for (int a = 0; a < 2; a++) if (Lejos(En(c.A), g[i][a], g[i][a + 1]) < 12) e += 3;
                foreach (var p in puntos) for (int a = 0; a < 2; a++) if (Lejos(En(p.A), g[i][a], g[i][a + 1]) < 13 && Lejos(En(p.A), g[i][2], g[i][2]) > 13) e += 3;
                // Por arriba de otra pieza molesta según cuánto la cruza (la carrocería, que ocupa todo, no cuenta)
                foreach (var p in capas)
                {
                    if (p.R.Width > 0.9) continue;
                    var r = new Rect(marco.X + (p.R.X + p.R.Width * 0.15) * marco.Width, marco.Y + (p.R.Y + p.R.Height * 0.2) * marco.Height, p.R.Width * 0.7 * marco.Width, p.R.Height * 0.6 * marco.Height);
                    if (r.Contains(g[i][2])) continue;
                    int dentro = 0; for (int a = 0; a < 2; a++) for (int q = 0; q <= 12; q++) if (r.Contains(new Point(g[i][a].X + (g[i][a + 1].X - g[i][a].X) * q / 12, g[i][a].Y + (g[i][a + 1].Y - g[i][a].Y) * q / 12))) dentro++;
                    e += dentro * 0.35;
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
            foreach (double sube in izquierda ? SubeIzq : SubeDer) if (Entra(l, s, izquierda, sube)) return true;
            return false;
        }
        static readonly double[] SubeIzq = { 0, -0.10, -0.20, -0.30, -0.40, 0.12, 0.25 }, SubeDer = { 0, 0.10, -0.12, 0.20, -0.22, 0.30, -0.32, -0.42 };
        bool Entra(List<Cartel> l, Size s, bool izquierda, double sube)
        {
            Alturas(l, s, sube * s.Height);
            for (int i = 0; i + 1 < l.Count; i++) if (l[i].Y + l[i].Tam.Height > l[i + 1].Y + 1) return false;
            foreach (var c in l)
            {
                double b = contorno.Borde((c.Y - 4 - marco.Y) / marco.Height, (c.Y + c.Tam.Height + 4 - marco.Y) / marco.Height, izquierda), aire = 24;
                if (izquierda) { c.Borde = b > 1.5 ? marco.X + marco.Width * c.A.X - 40 : marco.X + marco.Width * b - aire; c.Borde = Math.Min(c.Borde, marco.X + marco.Width * c.A.X - 26); if (c.Borde - c.Tam.Width < 0) return false; }
                else { c.Borde = b < 0 ? marco.X + marco.Width * c.A.X + 40 : marco.X + marco.Width * b + aire; c.Borde = Math.Max(c.Borde, marco.X + marco.Width * c.A.X + 26); if (c.Borde + c.Tam.Width > s.Width) return false; }
            }
            return true;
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
            double w = double.IsInfinity(a.Width) ? 800 : a.Width, h = double.IsInfinity(a.Height) ? w * prop : a.Height; var pide = new Size(w, h);
            if (pide != hecho) { hecho = pide; Acomodar(hecho); }
            foreach (var c in capas) c.Img.Measure(new Size(c.R.Width * marco.Width, c.R.Height * marco.Height));
            rayas.Measure(hecho); return hecho;
        }

        protected override Size ArrangeOverride(Size f)
        {
            if (Math.Abs(f.Width - hecho.Width) > 0.5 || Math.Abs(f.Height - hecho.Height) > 0.5) { hecho = f; Acomodar(f); }
            foreach (var c in capas) c.Img.Arrange(new Rect(marco.X + c.R.X * marco.Width, marco.Y + c.R.Y * marco.Height, c.R.Width * marco.Width, c.R.Height * marco.Height));
            foreach (var c in carteles) c.Caja.Arrange(conCarteles && c.Va ? new Rect(c.Izq ? c.Borde - c.Tam.Width : c.Borde, c.Y, c.Tam.Width, c.Tam.Height) : new Rect(-4000, -4000, c.Caja.DesiredSize.Width, c.Caja.DesiredSize.Height));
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
                double r = Math.Min(b.R * marco.Width, Math.Max(30, Math.Min(RenderSize.Width * 0.46, RenderSize.Height * 0.56))); dc.DrawEllipse(g, null, En(b.C), r, r * 0.8);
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
                    if (!c.Va) continue;
                    var k = Guia(c); var g = new StreamGeometry(); using (var q = g.Open()) { q.BeginFigure(k[0], false, false); q.LineTo(k[1], true, true); q.LineTo(k[2], true, true); } g.Freeze();
                    dc.DrawGeometry(null, new Pen(Paleta.P(c.Falla ? c.Color : "#CFE3EC", c.Falla ? 0.95 : 0.55), 1.2) { LineJoin = PenLineJoin.Round }, g);
                }
            // Lo más grave, arriba de todo
            foreach (bool rojo in new[] { false, true }) foreach (var c in carteles) { if ((c.Color == Paleta.Nivel("problema")) != rojo) continue; var a = En(c.A); dc.DrawEllipse(null, new Pen(Paleta.P(c.Color, 0.45), 1.2), a, 8.5, 8.5); dc.DrawEllipse(Paleta.P(c.Color), null, a, 3.8, 3.8); }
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

        // Cuatro cosas en tres columnas dejan una suelta: mejor dos y dos
        int Cuantas(double ancho, int hay) { int n = Columnas(ancho); return Maximo == 4 && hay == 4 && n == 3 ? 2 : Maximo == 6 && hay == 6 && (n == 4 || n == 5) ? 3 : n; }
        List<UIElement> Visibles() { var l = new List<UIElement>(); foreach (UIElement x in InternalChildren) if (x != null && x.Visibility != Visibility.Collapsed) l.Add(x); return l; }
        protected override Size MeasureOverride(Size a)
        {
            double w = double.IsInfinity(a.Width) ? 900 : a.Width, alto = 0, fila = 0; int n = Cuantas(w, Visibles().Count), i = 0; double c = Math.Max(1, (w - Aire * (n - 1)) / n);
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
            var l = Visibles(); int n = Cuantas(f.Width, l.Count); double c = Math.Max(1, (f.Width - Aire * (n - 1)) / n), y = 0;
            for (int i = 0; i < l.Count; i += n)
            {
                double fila = 0; for (int k = i; k < Math.Min(l.Count, i + n); k++) fila = Math.Max(fila, l[k].DesiredSize.Height);
                for (int k = i; k < Math.Min(l.Count, i + n); k++) l[k].Arrange(new Rect((k - i) * (c + Aire), y, c, fila));
                y += fila + Entre;
            }
            return f;
        }
    }

    // Arriba de todo: el buscador siempre en el mismo lugar, al medio, y al costado el aviso de que no es un auto enchufado
    public class AlMedio : Panel
    {
        const double Ancho = 400, Izq = 34, Aire = 14;
        double Caja(double w, double aviso, out double x)
        {
            double libre = w - Aire - aviso, a = Math.Max(60, Math.Min(Ancho, libre - Izq));
            x = Math.Max(Izq, Math.Min((w - a) / 2, libre - a)); return a;
        }
        protected override Size MeasureOverride(Size a)
        {
            double w = double.IsInfinity(a.Width) ? 900 : a.Width, h = 0, x; if (InternalChildren.Count < 2) return new Size();
            InternalChildren[1].Measure(new Size(double.PositiveInfinity, a.Height)); InternalChildren[0].Measure(new Size(Caja(w, InternalChildren[1].DesiredSize.Width, out x), a.Height));
            foreach (UIElement q in InternalChildren) h = Math.Max(h, q.DesiredSize.Height); return new Size(w, h);
        }
        protected override Size ArrangeOverride(Size f)
        {
            if (InternalChildren.Count < 2) return f; double x, av = InternalChildren[1].DesiredSize.Width, a = Caja(f.Width, av, out x);
            InternalChildren[0].Arrange(new Rect(x, 0, a, f.Height)); InternalChildren[1].Arrange(new Rect(Math.Max(0, f.Width - av), 0, av, f.Height)); return f;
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

        // Un cartel: de qué habla, con qué nivel, y dónde apoya la guía
        class Dato { public string Nivel = "", Nombre = "", Detalle = "", Largo = "", Lugar = ""; public int Mas; public PiezaVista Pieza; }
        const string LuzFalla = "Luz de falla prendida";
        static string CodigoEn(string s) { var m = System.Text.RegularExpressions.Regex.Match(s, "[PCBU][0-9A-F]{4}"); return m.Success ? m.Value : ""; }

        public static Vista Resultado(string id, Revision rv, bool foto, double letra)
        {
            var im = Imagenes.Buscar(id); var v = Nueva(im, foto); if (v == null) return null;
            v.Letra = letra;
            var zonas = Resumen.Zonas(rv); var piezas = Piezas.Ver(rv); var orden = new List<string>(); var porZona = new Dictionary<string, ZonaAuto>();
            foreach (var z in zonas) { porZona[z.Id] = z; orden.Add(z.Id); }
            // Las piezas de cada zona, y en qué lugar del auto se dibuja cada una: en cada lugar, la peor
            var enLugar = new Dictionary<string, PiezaVista>(); var dondeQuedo = new Dictionary<PiezaVista, string>(); int hueco = 0;
            var fallan = new Dictionary<string, List<PiezaVista>>(); var bien = new Dictionary<string, PiezaVista>(); string dicho = ""; var codigos = new List<string>();
            foreach (var p in piezas)       // vienen ordenadas: primero las que fallan
            {
                string[] q; if (!Donde.TryGetValue(p.Id, out q)) continue;
                string lugar = q[1];
                if (lugar == "+") { if (p.Nivel == "ok" || !p.HayImagen) lugar = ""; else if (hueco < Huecos.Length) lugar = Huecos[hueco++]; else lugar = ""; }
                if (lugar.Length > 0 && !enLugar.ContainsKey(lugar)) { enLugar[lugar] = p; dondeQuedo[p] = lugar; }
                if (!porZona.ContainsKey(q[0]) && !orden.Contains(q[0])) orden.Add(q[0]);
                if (p.Nivel == "ok") { if (!bien.ContainsKey(q[0])) bien[q[0]] = p; continue; }
                if (!fallan.ContainsKey(q[0])) fallan[q[0]] = new List<PiezaVista>(); fallan[q[0]].Add(p);
                dicho += "\n" + string.Join("\n", p.Dice.ToArray()).ToLower(Es); codigos.AddRange(p.Codigos);
            }
            var datos = new List<Dato>();
            foreach (var zona in orden)
            {
                ZonaAuto z; porZona.TryGetValue(zona, out z); List<PiezaVista> pz; if (!fallan.TryGetValue(zona, out pz)) pz = new List<PiezaVista>();
                // Lo que el auto dijo de esta zona y no nombra ninguna de las piezas
                var sueltos = new List<Motivo>(); bool luz = false;
                if (z != null) foreach (var m in z.Motivos)
                {
                    if (m.Texto == LuzFalla) { luz = true; continue; }
                    string c = CodigoEn(m.Texto), t = m.Texto.Replace(" no pasa su autochequeo", "").ToLower(Es);
                    if (c.Length > 0 ? codigos.Contains(c) : dicho.IndexOf(t, StringComparison.Ordinal) >= 0 || t.StartsWith("fallas de encendido en el cilindro", StringComparison.Ordinal) && dicho.IndexOf("de encendido", StringComparison.Ordinal) >= 0) continue;
                    sueltos.Add(m);
                }
                sueltos.Sort(delegate(Motivo a, Motivo b) { return Peso(b.Nivel).CompareTo(Peso(a.Nivel)); });
                int pesoP = pz.Count > 0 ? Peso(pz[0].Nivel) : 0; string todo = "";
                foreach (var p in pz) foreach (var s in p.Dice) todo += (todo.Length > 0 ? "\n" : "") + s;
                foreach (var m in sueltos) todo += (todo.Length > 0 ? "\n" : "") + m.Texto;
                if (luz) todo += (todo.Length > 0 ? "\n" : "") + LuzFalla;
                // Lo más grave va siempre a la vista: si no es de una pieza dibujada, tiene su propio cartel
                bool propio = sueltos.Count > 0 && Peso(sueltos[0].Nivel) > pesoP;
                if (propio) { var d = DeMotivo(z, sueltos[0]); d.Mas = sueltos.Count - 1; d.Largo = todo; datos.Add(d); }
                if (pz.Count > 0) datos.Add(new Dato { Nivel = pz[0].Nivel, Nombre = Titulo(pz[0]), Detalle = pz[0].Dice.Count > 0 ? Corto(pz[0].Dice[0]) : "", Largo = todo, Mas = pz.Count - 1 + (propio ? 0 : sueltos.Count), Pieza = pz[0], Lugar = zona });
                else if (!propio && luz) datos.Add(new Dato { Nivel = "problema", Nombre = Cortos[zona], Detalle = LuzFalla, Largo = z.Detalle, Lugar = zona });
                else if (!propio && sueltos.Count == 0 && z != null && z.Nivel == "ok") datos.Add(DeBien(rv, z, bien.ContainsKey(zona) ? bien[zona] : null));
                else if (z == null && bien.ContainsKey(zona)) datos.Add(new Dato { Nivel = "ok", Nombre = zona == "tablero" ? "Km del tablero" : Cortos[zona], Detalle = zona == "tablero" ? "Los km coinciden" : "Sin fallas", Largo = string.Join("\n", bien[zona].Dice.ToArray()), Pieza = bien[zona], Lugar = zona });
            }
            // Lo medido, con su número
            foreach (var d in datos)
            {
                if (d.Nivel != "ok") continue;
                if (d.Lugar == "refrigeracion") foreach (var x in rv.Instantaneos) if (x.Pid == 0x05) d.Detalle = string.Format(Es, "{0:N0} °C, normal", x.Valor);
                if (d.Lugar == "bateria" && !double.IsNaN(rv.TensionBateria)) d.Detalle = string.Format(Es, "{0:N1} V, bien", rv.TensionBateria);
            }

            var apoyo = new Dictionary<string, Point>();
            if (!foto && im.Lugares.Count > 0)
            {
                var poner = new List<string>(); foreach (var x in new[] { "c-frenos", "frenos" }) if (enLugar.ContainsKey(x)) poner.Add(x);
                foreach (var x in Siempre) poner.Add(x);
                foreach (var x in new[] { "red", "airbag", "c-tablero", "c-direccion", "c-carroceria", "c-motor" }) if (enLugar.ContainsKey(x)) poner.Add(x);
                foreach (var x in poner) PonerPieza(v, im, rv, x, enLugar.ContainsKey(x) ? enLugar[x] : null, apoyo);
                // No se sabe qué motor es: en vez de inventar uno, se muestra su computadora, que es la que habló
                if (!apoyo.ContainsKey("motor") && !apoyo.ContainsKey("c-motor"))
                {
                    var d = datos.Find(delegate(Dato x) { return x.Lugar == "motor"; }); var l = Lugar(im, "c-motor"); Point? parte;
                    if (d != null && l != null)
                    {
                        var s = Dibujos.PiezaConLuz("ecu", new List<ParteVista> { new ParteVista { Id = "todo", Nivel = d.Nivel } }, out parte);
                        if (Peso(d.Nivel) > 1) v.Resplandor(new Point(l[0], l[1]), Math.Max(0.055, l[2]), Paleta.Nivel(d.Nivel));
                        if (s != null) { var r = v.Pieza(s, l, 1.4, d.Nombre + ": " + d.Largo); apoyo["motor"] = parte.HasValue ? new Point(r.X + parte.Value.X * r.Width, r.Y + parte.Value.Y * r.Height) : new Point(l[0], l[1]); v.Encendidas++; }
                    }
                }
            }
            Carroceria(v, im, foto);
            datos.Sort(delegate(Dato a, Dato b) { return Peso(b.Nivel).CompareTo(Peso(a.Nivel)); });
            foreach (var d in datos)
            {
                Point a; string donde = ""; double[] l;
                if (d.Pieza != null && dondeQuedo.ContainsKey(d.Pieza)) donde = dondeQuedo[d.Pieza];
                if (donde.Length == 0 || !apoyo.TryGetValue(donde, out a))
                {
                    donde = d.Lugar == "tablero" ? "c-tablero" : d.Lugar;
                    bool hay = apoyo.TryGetValue(donde, out a);
                    if (!hay || d.Pieza == null && Peso(d.Nivel) > 1)
                    {
                        l = Lugar(im, donde) ?? Lugar(im, "motor"); if (l == null) continue;
                        // Al lado de una pieza que ya tiene su guía, la de la zona apoya un poco más allá
                        if (!hay) a = new Point(l[0], l[1]); else if (datos.Exists(delegate(Dato x) { return x != d && x.Pieza != null && dondeQuedo.ContainsKey(x.Pieza) && dondeQuedo[x.Pieza] == donde; })) a = new Point(l[0] - l[2] * 0.27, l[1] + l[2] * 0.12);
                        if (Peso(d.Nivel) > 1 && !foto) v.Resplandor(a, 0.06, Paleta.Nivel(d.Nivel));
                    }
                }
                v.Rotular(a, d.Nombre, d.Detalle, Paleta.Nivel(d.Nivel), Peso(d.Nivel) > 1, d.Largo, false, d.Mas);
            }
            return v;
        }

        // «Frenos (ABS): C0044 Título» o «P0171 Título»: el cartel lleva el nombre de la computadora que avisó
        static Dato DeMotivo(ZonaAuto z, Motivo m)
        {
            var d = new Dato { Nivel = m.Nivel, Nombre = Cortos[z.Id], Lugar = z.Id, Detalle = m.Texto };
            var r = System.Text.RegularExpressions.Regex.Match(m.Texto, "^(?:([^:]{3,30}): )?([PCBU][0-9A-F]{4}) ?(.*)$");
            if (r.Success)
            {
                string quien = r.Groups[1].Value.Replace(" (ABS)", ""); d.Detalle = r.Groups[2].Value + (r.Groups[3].Length > 0 ? " · " + r.Groups[3].Value : "");
                if (quien.Length > 0) { d.Nombre = quien; string l = LugarDe(quien); if (z.Id == "red" || quien.StartsWith("Direcc", StringComparison.Ordinal)) d.Lugar = l; }
            }
            return d;
        }
        // Una zona que contestó sin fallas. Los frenos y la dirección van juntos: se nombra solo la que contestó
        static Dato DeBien(Revision rv, ZonaAuto z, PiezaVista p)
        {
            var d = new Dato { Nivel = "ok", Nombre = Cortos[z.Id], Detalle = "Sin fallas", Largo = z.Detalle, Lugar = z.Id, Pieza = p };
            if (z.Id == "frenos" && !rv.Modulos.Exists(delegate(ModuloLeido m) { return m.Tipo == "frenos" && m.Estado == "ok"; })) { d.Nombre = "Dirección"; if (p == null) d.Lugar = "c-direccion"; }
            return d;
        }

        static void PonerPieza(Vista v, AutoImagen im, Revision rv, string lugar, PiezaVista p, Dictionary<string, Point> apoyo)
        {
            var l = Lugar(im, lugar); if (l == null) return;
            double mas = 1; if (p != null) mas = double.Parse(Donde[p.Id][2], CultureInfo.InvariantCulture);
            string nombre = p != null && p.HayImagen ? p.Imagen : lugar == "motor" ? Piezas.MotorDe(rv) : lugar == "escape" ? Piezas.EscapeDe(rv) : lugar == "frenos" || lugar.StartsWith("c-", StringComparison.Ordinal) || lugar == "red" ? "" : lugar;
            Point? parte = null; BitmapSource s = nombre.Length > 0 ? Dibujos.PiezaConLuz(nombre, p != null && p.HayImagen ? p.Partes : null, out parte) : null;
            bool falla = p != null && Peso(p.Nivel) > 1;
            if (s == null && !falla) return;
            double w = l[2] * mas, h = w * 0.78 * 16 / 9; var c = new Point(l[0], l[1]);
            var a = parte.HasValue ? new Point(c.X - w / 2 + parte.Value.X * w, c.Y - h / 2 + parte.Value.Y * h) : c;
            if (falla) v.Resplandor(a, Math.Max(0.055, w * 0.55), Paleta.Nivel(p.Nivel));
            if (s != null) v.Pieza(s, l, mas, p == null ? "" : p.Titulo + ": " + string.Join("\n", p.Dice.ToArray()));
            if (parte.HasValue) v.Encendidas++;
            apoyo[lugar] = a;
        }

        // «Sensor», «Bomba», «Válvula»: solos no dicen de qué
        static readonly string[] Sueltas = { "Sensor", "Bomba", "Válvula", "Filtro", "Enfriador", "Catalizador", "Múltiple", "Sensor de presión", "Control de presión" };
        public static string NombreDe(PiezaVista p) { return Titulo(p); }
        static string Titulo(PiezaVista p)
        {
            string d = p.Donde; if (d.Length == 0 || d.IndexOf(',') >= 0) return p.Id == "motor" ? "Motor" : p.Titulo;
            if (d.StartsWith("Cilindro", StringComparison.Ordinal)) return "Motor, " + d.ToLowerInvariant();
            if (Array.IndexOf(Sueltas, d) >= 0 && p.Id != "escape") return p.Titulo + ", " + d.ToLowerInvariant();
            return d.Split(new[] { " (antes", " (despu" }, StringSplitOptions.None)[0];
        }
        // «P0420 · Título del código (guardado)» -> sin cómo estaba guardado; de una lista, lo primero
        static readonly System.Text.RegularExpressions.Regex Como = new System.Text.RegularExpressions.Regex(" \\((guardado|pendiente|permanente|quedó guardado|está pasando ahora)[^()]*\\)$", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        static string Corto(string s)
        {
            if (s.StartsWith("Medido: ", StringComparison.Ordinal)) s = s.Substring(8, 1).ToUpper(Es) + s.Substring(9);
            s = Como.Replace(s, "");
            var m = System.Text.RegularExpressions.Regex.Match(s, "^([PCBU][0-9A-F]{4}[^·]*?) · (?=[PCBU][0-9A-F]{4})"); if (m.Success) s = m.Groups[1].Value;
            int k = s.IndexOf(". ", StringComparison.Ordinal); return k > 12 ? s.Substring(0, k) : s;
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
                if (k.Descartado || (k.Lugar == "tablero" && !double.IsNaN(anotado) && k.Contra != "mas" && k.Contra != "menos")) continue;
                bool mal = !k.Dudoso && (k.Contra == "mas" || k.Contra == "menos");
                l.Add(new Compu { Lugar = LugarDe(k.Nombre), Nombre = k.Km.ToString("N0", Es) + " km", Detalle = k.Nombre, Largo = k.Nombre, Grande = true, Falla = mal, Letra = k.Dudoso ? "" : k.Contra == "mas" ? "r" : k.Contra == "menos" ? "a" : k.Contra == "igual" ? "v" : "", Color = k.Dudoso ? Paleta.Nivel("info") : k.Contra == "mas" ? Rojo : k.Contra == "menos" ? Paleta.Nivel("atencion") : k.Contra == "igual" ? Paleta.Nivel("ok") : "#CFE3EC" });
            }
            return l.Count == 0 ? SoloAuto(id) : ConComputadoras(id, l, false);
        }

        // Los mismos datos, para los carteles del auto que está en el garage (ver Garage.cs)
        public static List<CartelGarage> CartelesKm(Revision rv)
        {
            var l = new List<CartelGarage>(); if (rv == null) return l; double anotado = Kilometros.Anotados(rv.KmTablero);
            if (!double.IsNaN(anotado)) l.Add(new CartelGarage { Lugar = "c-tablero", Titulo = anotado.ToString("N0", Es) + " km", Detalle = "Tablero, anotado", Grande = true });
            foreach (var k in rv.Kms)
            {
                if (k.Descartado || (k.Lugar == "tablero" && !double.IsNaN(anotado) && k.Contra != "mas" && k.Contra != "menos")) continue; string n = k.Nombre; int p = n.IndexOf(" (última", StringComparison.Ordinal); if (p > 0) n = n.Substring(0, p);
                l.Add(new CartelGarage { Lugar = LugarDe(k.Nombre), Titulo = k.Km.ToString("N0", Es) + " km", Detalle = n, Grande = true, Nivel = k.Dudoso ? "info" : k.Contra == "mas" ? "problema" : k.Contra == "menos" ? "atencion" : k.Contra == "igual" && rv.Kms.Count > 1 ? "ok" : "info" });
            }
            return Juntos(l);
        }
        public static List<CartelGarage> CartelesCompu(Revision rv)
        {
            var l = new List<CartelGarage>(); if (rv != null) foreach (var n in Resumen.Mapa(rv)) l.Add(new CartelGarage { Lugar = LugarDe(n.Nombre), Titulo = n.Nombre.Replace(" (ABS)", ""), Detalle = n.Detalle, Nivel = n.Nivel }); return Juntos(l);
        }
        // Las fallas, cada una en la parte del auto donde está
        public static List<CartelGarage> CartelesCodigos(Revision rv)
        {
            var l = new List<CartelGarage>(); if (rv == null) return l; var niveles = Piezas.Niveles(rv); var piezas = Piezas.Ver(rv); var cods = new Dictionary<string, List<string>>();
            foreach (var c in rv.Juntos())
            {
                string lugar = "", nombre = ""; string[] q;
                foreach (var p in piezas) if (p.Codigos.Contains(c.Codigo) && Donde.TryGetValue(p.Id, out q)) { lugar = q[1] == "+" ? q[0] : q[1]; nombre = p.Donde.Length > 0 && p.Donde.Length <= 20 ? p.Donde : ""; break; }
                if (lugar.Length == 0) { string z = Resumen.ZonaDeCodigo(c.Codigo); bool motor = c.Donde.Count == 0 || c.Donde[0].StartsWith("Motor", StringComparison.Ordinal); lugar = motor ? (z == "frenos" ? "c-frenos" : z) : LugarDe(c.Donde[0]); if (!motor) nombre = c.Donde[0].Replace(" (ABS)", ""); }
                string nv; if (!niveles.TryGetValue(c.Codigo, out nv)) nv = "atencion"; if (nombre.Length == 0 && !Cortos.TryGetValue(lugar, out nombre)) nombre = lugar == "c-frenos" ? "Frenos" : lugar == "c-direccion" ? "Dirección" : lugar == "c-tablero" ? "Tablero" : lugar == "c-carroceria" ? "Carrocería" : "Motor";
                if (lugar.Length == 0) lugar = "motor"; CartelGarage e = l.Find(delegate(CartelGarage x) { return x.Lugar == lugar; });
                if (e == null) { e = new CartelGarage { Lugar = lugar, Titulo = nombre, Nivel = nv }; l.Add(e); cods[lugar] = new List<string>(); } else { if (e.Titulo != nombre && Cortos.ContainsKey(lugar)) e.Titulo = Cortos[lugar]; if (Peso(nv) > Peso(e.Nivel)) e.Nivel = nv; }
                cods[lugar].Add(c.Codigo);
            }
            foreach (var e in l) { var v = cods[e.Lugar]; e.Detalle = v.Count == 1 ? v[0] : v.Count == 2 ? v[0] + " y " + v[1] : v[0] + " y " + (v.Count - 1) + " más"; }
            return l;
        }
        // Dos en el mismo lugar no se pueden poner uno arriba del otro: queda el que está peor
        static List<CartelGarage> Juntos(List<CartelGarage> l)
        {
            var r = new List<CartelGarage>(); foreach (var c in l) { var e = r.Find(delegate(CartelGarage x) { return x.Lugar == c.Lugar; }); if (e == null) r.Add(c); else if (Peso(c.Nivel) > Peso(e.Nivel)) r[r.IndexOf(e)] = c; } return r;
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
        // Revisar, antes de leer un auto: qué mira la app, cada cosa en su lugar
        static readonly string[][] Mira = { new[] { "c-frenos", "Frenos", "Fallas guardadas" }, new[] { "motor", "Motor", "Fallas, temperatura y mezcla" }, new[] { "c-tablero", "Kilómetros", "Si todos coinciden" }, new[] { "bateria", "Batería", "Si carga bien" }, new[] { "escape", "Escape", "Sondas y catalizador" }, new[] { "caja", "Caja", "Fallas guardadas" } };
        public static Vista Revisa(string id)
        {
            var im = Imagenes.Buscar(id); var v = Nueva(im, false); if (v == null) return null;
            foreach (var x in Siempre) { var l = Lugar(im, x); var s = l == null || l.Length < 3 ? null : Dibujos.PiezaEntera(x == "motor" ? "motor-l4" : x == "escape" ? "escape2" : x); if (s != null) v.Pieza(s, l, 1, ""); }
            v.Suavizar(0.85); Carroceria(v, im, false); v.AnchoCartel = 170;
            foreach (var x in Mira) { var l = Lugar(im, x[0]); if (l != null) v.Rotular(new Point(l[0], l[1]), x[1], x[2], "#FFFFFF", false, "", false); }
            return v;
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
                // Que la mezcla esté corrida no señala una pieza: los inyectores van de referencia, sin prender nada. La presión sí es la del riel
                case 0x06: case 0x07: case 0x08: case 0x09: case 0x44: case 0x0A: case 0x23: case 0x5E: { int n = rv == null ? 4 : rv.Auto.Cilindros; string i = "inyeccion" + n; return new[] { Piezas.Hay(i) ? i : "inyeccion4", pid == 0x0A || pid == 0x23 ? "riel" : "" }; }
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
        public static FrameworkElement PiezaSuelta(string imagen, string parte, string nivel, double letra) { return PiezaSuelta(imagen, parte, nivel, letra, false); }
        // ejemplo: se buscó un código a mano; el cartel nombra la parte pero no dice que esté fallada
        public static FrameworkElement PiezaSuelta(string imagen, string parte, string nivel, double letra, bool ejemplo)
        {
            var x = Muestrario.Buscar(imagen); if (x == null) return null;
            var v = Muestrario.Armar(imagen, "", ""); v.Ejemplo = ejemplo; foreach (var p in v.Partes) { p.Corto = ""; if (p.Id == parte) p.Nivel = nivel == "info" ? "" : nivel; }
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

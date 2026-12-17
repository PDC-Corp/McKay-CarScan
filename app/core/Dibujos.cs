// MCKAY CARSCAN - Dibujos: auto en estilo "plano técnico", motor por cilindros, relojes, gráficos, tablero y mapa de computadoras.
// Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE).
// Todo se dibuja con WPF (sin imágenes ni librerías de afuera) a partir de los datos reales de la revisión.
// Necesita PresentationCore, PresentationFramework, WindowsBase y System.Xaml.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;

namespace McKayCarScan
{
    public static class Paleta
    {
        public static Color C(string hex) { return (Color)ColorConverter.ConvertFromString(hex); }
        public static SolidColorBrush P(string hex) { var b = new SolidColorBrush(C(hex)); b.Freeze(); return b; }
        public static SolidColorBrush P(string hex, double alfa) { var c = C(hex); c.A = (byte)Math.Round(255 * alfa); var b = new SolidColorBrush(c); b.Freeze(); return b; }
        public const string Linea = "#66ADF0", Azul = "#4A9BE8", Texto = "#E6EAEE", Texto2 = "#CED4DB", Mudo = "#9CA6B0", Tarjeta = "#1F242C", Fondo = "#14181C", Pista = "#313942";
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

        // ---------------------------------------------------------------- Auto ----
        class Modelo { public double[] Perfil; public double[] Ruedas; public double[][] Ventanas; public double Dx, Dy; public double Largo; }

        static Modelo Forma(string tipo)
        {
            if (tipo == "pickup") return new Modelo
            {
                Perfil = new double[] { 0, -14, 0, -66, 170, -66, 172, -120, 188, -126, 290, -126, 330, -78, 408, -72, 420, -52, 418, -14 },
                Ruedas = new double[] { 84, 4, 33, 338, 4, 33 },
                Ventanas = new[] { new double[] { 184, -80, 184, -118, 232, -119, 232, -80 }, new double[] { 240, -80, 240, -119, 286, -119, 318, -80 } },
                Dx = 62, Dy = -36, Largo = 420
            };
            if (tipo == "hatchback") return new Modelo
            {
                Perfil = new double[] { 0, -20, 3, -60, 24, -98, 60, -108, 246, -108, 302, -66, 376, -58, 388, -40, 386, -18 },
                Ruedas = new double[] { 70, 0, 26, 306, 0, 26 },
                Ventanas = new[] { new double[] { 34, -66, 52, -98, 120, -101, 120, -66 }, new double[] { 128, -66, 128, -101, 240, -102, 290, -66 } },
                Dx = 58, Dy = -34, Largo = 388
            };
            return new Modelo
            {
                Perfil = new double[] { 0, -18, 2, -52, 30, -60, 95, -64, 140, -104, 262, -108, 318, -66, 392, -58, 404, -40, 402, -18 },
                Ruedas = new double[] { 78, 0, 27, 322, 0, 27 },
                Ventanas = new[] { new double[] { 104, -66, 144, -100, 196, -101, 196, -66 }, new double[] { 204, -66, 204, -101, 258, -102, 306, -66 } },
                Dx = 58, Dy = -34, Largo = 404
            };
        }

        // Dónde va cada zona (x relativa al largo, y desde el piso) y hacia dónde sale la etiqueta
        static readonly Dictionary<string, double[]> PosZona = new Dictionary<string, double[]>
        {
            { "motor",   new double[] { 0.86, -62, 20, -70 } },
            { "bateria", new double[] { 0.93, -46, 60, -30 } },
            { "caja",    new double[] { 0.70, -22, 34, -78 } },
            { "escape",  new double[] { 0.58, -4, 10, 52 } },
            { "tanque",  new double[] { 0.30, -12, -40, 56 } },
            { "frenos",  new double[] { 0.19, 0, -110, 40 } },
            { "airbag",  new double[] { 0.60, -88, -60, -64 } },
            { "red",     new double[] { 0.42, -70, -150, -60 } }
        };

        public static FrameworkElement Auto(string tipo, IList<ZonaAuto> zonas)
        {
            var m = Forma(tipo);
            double ox = 150, oy = 230;
            var c = new Canvas { Width = 760, Height = 330, ClipToBounds = false };
            var P = new List<Point>(); var F = new List<Point>();
            for (int i = 0; i < m.Perfil.Length; i += 2) { var p = new Point(ox + m.Perfil[i], oy + m.Perfil[i + 1]); P.Add(p); F.Add(new Point(p.X + m.Dx, p.Y + m.Dy)); }

            // sombra en el piso
            var sombra = new Ellipse { Width = m.Largo + 120, Height = 46, Fill = new RadialGradientBrush(Color.FromArgb(150, 0, 0, 0), Color.FromArgb(0, 0, 0, 0)) };
            En(c, sombra, ox - 40 + m.Dx / 2, oy - 18 + m.Dy / 2);
            // grilla del piso (estilo consola)
            for (int g = -4; g <= 4; g++)
            {
                var l = new Line { X1 = ox - 60 + g * 0, Y1 = oy + 18 + g * 0, X2 = ox + m.Largo + 140, Y2 = oy + 18, Stroke = Paleta.P(Paleta.Azul, 0.06), StrokeThickness = 1 };
                if (g == 0) c.Children.Add(l);
            }

            var linea = Paleta.P(Paleta.Linea); var lineaSuave = Paleta.P(Paleta.Azul, 0.45);
            // ruedas lejanas
            for (int i = 0; i < m.Ruedas.Length; i += 3)
            {
                double r = m.Ruedas[i + 2];
                var e = new Ellipse { Width = r * 2, Height = r * 2, Stroke = lineaSuave, StrokeThickness = 1.2 };
                En(c, e, ox + m.Ruedas[i] + m.Dx - r, oy + m.Ruedas[i + 1] + m.Dy - r);
            }
            c.Children.Add(Poli(F, null, lineaSuave, 1.2));
            // caras de techo, capot y frentes
            int n = P.Count;
            for (int i = 0; i < n; i++)
            {
                Point a = P[i], b = P[(i + 1) % n];
                double ex = b.X - a.X, ey = b.Y - a.Y, nx = ey, ny = -ex;
                if (ny >= -0.01 && nx <= 0) continue;
                double luz = Math.Max(0, (-ny * 0.8 + nx * 0.35) / Math.Max(1e-6, Math.Sqrt(nx * nx + ny * ny)));
                c.Children.Add(Poli(new[] { a, b, F[(i + 1) % n], F[i] }, Paleta.P(Paleta.Azul, 0.06 + 0.12 * luz), Paleta.P(Paleta.Azul, 0.6), 1.1));
            }
            c.Children.Add(Poli(P, Paleta.P(Paleta.Azul, 0.10), linea, 1.7));
            foreach (var v in m.Ventanas)
            {
                var pts = new List<Point>();
                for (int i = 0; i < v.Length; i += 2) pts.Add(new Point(ox + v[i], oy + v[i + 1]));
                c.Children.Add(Poli(pts, Paleta.P(Paleta.Azul, 0.20), Paleta.P(Paleta.Linea, 0.85), 1.1));
            }
            // línea de cintura, faro y luz trasera
            c.Children.Add(new Line { X1 = ox + 8, Y1 = oy - 34, X2 = ox + m.Largo - 8, Y2 = oy - 34, Stroke = Paleta.P(Paleta.Azul, 0.35), StrokeThickness = 1 });
            En(c, new Rectangle { Width = 15, Height = 7, Fill = Paleta.P("#E6EAEE", 0.75), RadiusX = 2, RadiusY = 2 }, ox + m.Largo - 18, oy - 52);
            En(c, new Rectangle { Width = 7, Height = 9, Fill = Paleta.P("#F2756A", 0.85), RadiusX = 1, RadiusY = 1 }, ox + 3, oy - 52);
            // ruedas cercanas
            for (int i = 0; i < m.Ruedas.Length; i += 3)
            {
                double r = m.Ruedas[i + 2], x = ox + m.Ruedas[i], y = oy + m.Ruedas[i + 1];
                En(c, new Ellipse { Width = r * 2, Height = r * 2, Fill = Paleta.P(Paleta.Fondo), Stroke = linea, StrokeThickness = 1.7 }, x - r, y - r);
                En(c, new Ellipse { Width = r * 1.1, Height = r * 1.1, Stroke = Paleta.P(Paleta.Azul, 0.6), StrokeThickness = 1 }, x - r * 0.55, y - r * 0.55);
            }

            // zonas: brillo de color, punto y etiqueta (las grises van sin etiqueta: se explican en la lista)
            if (zonas != null)
                foreach (var z in zonas)
                {
                    double[] pz;
                    if (!PosZona.TryGetValue(z.Id, out pz)) continue;
                    string col = Paleta.Nivel(z.Nivel);
                    double x = ox + m.Largo * pz[0] + m.Dx * 0.5, y = oy + pz[1] + m.Dy * 0.5;
                    if (z.Nivel != "info")
                    {
                        var cc = Paleta.C(col);
                        var brillo = new Ellipse { Width = 84, Height = 84, IsHitTestVisible = false, Fill = new RadialGradientBrush(Color.FromArgb(z.Nivel == "ok" ? (byte)110 : (byte)190, cc.R, cc.G, cc.B), Color.FromArgb(0, cc.R, cc.G, cc.B)) };
                        En(c, brillo, x - 42, y - 42);
                    }
                    En(c, new Ellipse { Width = 10, Height = 10, Fill = Paleta.P(col), ToolTip = z.Nombre + ": " + z.Detalle }, x - 5, y - 5);
                    if (z.Nivel == "info") continue;
                    double lx = x + pz[2], ly = y + pz[3];
                    c.Children.Add(new Line { X1 = x, Y1 = y, X2 = lx + 4, Y2 = ly + 11, Stroke = Paleta.P(col), StrokeThickness = 1.2 });
                    var et = new Border { Background = Paleta.P(Paleta.Tarjeta, 0.95), BorderBrush = Paleta.P(col), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(6), Padding = new Thickness(7, 2, 7, 3), ToolTip = z.Detalle };
                    et.Child = T(z.Nombre, 12.5, col, true);
                    En(c, et, lx - 2, ly);
                }
            return new Viewbox { Child = c, Stretch = Stretch.Uniform, StretchDirection = StretchDirection.Both };
        }

        // ---------------------------------------------------------------- Motor ----
        public static FrameworkElement Motor(int cilindros, IDictionary<int, double> fallas)
        {
            if (cilindros < 3) cilindros = 4;
            int filas = cilindros > 6 ? 2 : 1;
            int porFila = filas == 2 ? (cilindros + 1) / 2 : cilindros;
            double paso = 56, w = 30 + porFila * paso, h = 80, dx = 40, dy = -24, ox = 30, oy = 130;
            var c = new Canvas { Width = Math.Max(360, w + 120), Height = 260 };
            var linea = Paleta.P(Paleta.Linea);
            c.Children.Add(Poli(new[] { new Point(ox + w, oy), new Point(ox + w + dx, oy + dy), new Point(ox + w + dx, oy - h + dy), new Point(ox + w, oy - h) }, Paleta.P(Paleta.Azul, 0.06), linea, 1.3));
            c.Children.Add(Poli(new[] { new Point(ox, oy - h), new Point(ox + w, oy - h), new Point(ox + w + dx, oy - h + dy), new Point(ox + dx, oy - h + dy) }, Paleta.P(Paleta.Azul, 0.14), linea, 1.3));
            c.Children.Add(Poli(new[] { new Point(ox, oy), new Point(ox + w, oy), new Point(ox + w, oy - h), new Point(ox, oy - h) }, Paleta.P(Paleta.Azul, 0.09), linea, 1.3));
            for (int i = 0; i < cilindros; i++)
            {
                int cil = i + 1, col = i % porFila, fila = i / porFila;
                double v; fallas.TryGetValue(cil, out v);
                string nivel = v >= 10 ? "problema" : v > 0 ? "atencion" : "ok";
                string hex = Paleta.Nivel(nivel);
                double x = ox + 30 + col * paso + dx * (fila == 0 ? 0.35 : 0.7), y = oy - h + dy * (fila == 0 ? 0.35 : 0.7);
                var e = new Ellipse { Width = 42, Height = 21, Fill = Paleta.P(hex, v > 0 ? 0.55 : 0.22), Stroke = Paleta.P(hex), StrokeThickness = 2, ToolTip = string.Format("Cilindro {0}: {1:N0} fallas de encendido", cil, v) };
                En(c, e, x - 21, y - 10.5);
                var tn = T(cil.ToString(), 12, Paleta.Texto, true); En(c, tn, x - 4, y - 9);
                // barra de fallas
                double bx = ox + 14 + i * (cilindros > 6 ? 30 : paso), by = oy + 30, alto = 62, lleno = Math.Min(alto, Math.Max(3, v * 2));
                double ancho = cilindros > 6 ? 22 : 34;
                En(c, new Rectangle { Width = ancho, Height = alto, Fill = Paleta.P(Paleta.Pista), RadiusX = 4, RadiusY = 4 }, bx, by);
                En(c, new Rectangle { Width = ancho, Height = lleno, Fill = Paleta.P(hex), RadiusX = 4, RadiusY = 4 }, bx, by + alto - lleno);
                En(c, T(v.ToString("N0"), 12, hex, true), bx + 4, by - 18);
                En(c, T(cilindros > 6 ? cil.ToString() : "Cil " + cil, 11.5, Paleta.Texto2, false), bx + 1, by + alto + 3);
            }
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
            var wp = new WrapPanel();
            foreach (var l in luces)
            {
                bool on = l.Estado == "encendida", nose = l.Estado == "desconocida";
                string col = on ? Paleta.Nivel(l.Nivel) : nose ? "#5C6772" : "#3A4552";
                var sp = new StackPanel { Width = 104 };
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
                var est = T(on ? "Encendida" : nose ? "No se puede saber" : "Apagada", 11.5, on ? col : nose ? Paleta.Mudo : "#3CC48E", on);
                est.TextAlignment = TextAlignment.Center; sp.Children.Add(est);
                var f = T(l.Fuente, 10.5, Paleta.Mudo, false); f.TextAlignment = TextAlignment.Center; f.TextWrapping = TextWrapping.Wrap; f.Opacity = 0.85;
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
            double ancho = 150, sep = 14, W = 40 + cols * (ancho + sep), H = 250;
            var c = new Canvas { Width = W, Height = H };
            var adapt = new Border { Width = 150, Height = 40, CornerRadius = new CornerRadius(8), BorderBrush = Paleta.P(Paleta.Linea), BorderThickness = new Thickness(1.4), Background = Paleta.P(Paleta.Azul, 0.12) };
            var ta = T("Adaptador OBD", 12.5, Paleta.Texto, true); ta.HorizontalAlignment = HorizontalAlignment.Center; ta.VerticalAlignment = VerticalAlignment.Center; adapt.Child = ta;
            En(c, adapt, 20, 10);
            c.Children.Add(new Line { X1 = 95, Y1 = 50, X2 = 95, Y2 = 80, Stroke = Paleta.P(Paleta.Linea), StrokeThickness = 1.6 });
            c.Children.Add(new Line { X1 = 20, Y1 = 80, X2 = W - 20, Y2 = 80, Stroke = Paleta.P(Paleta.Linea), StrokeThickness = 2.2 });
            En(c, T(protocolo, 11.5, Paleta.Mudo, false), 180, 60);
            for (int i = 0; i < consultados.Count; i++) Nodo(c, consultados[i], 20 + i * (ancho + sep), 100, ancho, true);
            if (otros.Count > 0)
            {
                c.Children.Add(new Line { X1 = 20, Y1 = 176, X2 = W - 20, Y2 = 176, Stroke = Paleta.P("#5C6772"), StrokeThickness = 1.2, StrokeDashArray = new DoubleCollection { 4, 4 } });
                En(c, T("Estas no se consultan por OBD estándar (próximamente, con funciones por marca):", 11.5, Paleta.Mudo, false), 20, 158);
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
            sp.Children.Add(T(n.Nombre + (n.Direccion.Length > 0 ? "  (" + n.Direccion + ")" : ""), 12.5, consultado ? Paleta.Texto : Paleta.Mudo, true));
            sp.Children.Add(T(consultado ? n.Detalle : "No se consulta", 11.5, consultado ? col : Paleta.Mudo, false));
            b.Child = sp;
            En(c, b, x, y);
        }

        // ---------------------------------------------------------------- Mezcla ----
        // Barra centrada: a la izquierda la computadora saca combustible (rica), a la derecha agrega (pobre)
        public static FrameworkElement Mezcla(double porcentaje)
        {
            var c = new Canvas { Width = 420, Height = 70 };
            double x0 = 20, ancho = 380, medio = x0 + ancho / 2;
            var g = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 0) };
            g.GradientStops.Add(new GradientStop(Paleta.C("#F2756A"), 0)); g.GradientStops.Add(new GradientStop(Paleta.C("#E5A84A"), 0.25)); g.GradientStops.Add(new GradientStop(Paleta.C("#3CC48E"), 0.42));
            g.GradientStops.Add(new GradientStop(Paleta.C("#3CC48E"), 0.58)); g.GradientStops.Add(new GradientStop(Paleta.C("#E5A84A"), 0.75)); g.GradientStops.Add(new GradientStop(Paleta.C("#F2756A"), 1));
            En(c, new Rectangle { Width = ancho, Height = 10, RadiusX = 5, RadiusY = 5, Fill = g, Opacity = 0.85 }, x0, 26);
            c.Children.Add(new Line { X1 = medio, Y1 = 20, X2 = medio, Y2 = 42, Stroke = Paleta.P(Paleta.Texto2), StrokeThickness = 1 });
            En(c, T("Rica (saca)", 11.5, Paleta.Mudo, false), x0, 44);
            En(c, T("Pobre (agrega)", 11.5, Paleta.Mudo, false), x0 + ancho - 80, 44);
            if (!double.IsNaN(porcentaje))
            {
                double v = Math.Max(-30, Math.Min(30, porcentaje));
                double x = medio + v / 30 * ancho / 2;
                c.Children.Add(Poli(new[] { new Point(x, 22), new Point(x - 7, 10), new Point(x + 7, 10) }, Paleta.P(Paleta.Texto), null, 0));
                En(c, T(porcentaje.ToString("+0;-0", CultureInfo.InvariantCulture) + " %", 12.5, Paleta.Texto, true), x - 14, -6);
            }
            else En(c, T("El auto no informa la corrección de mezcla", 11.5, Paleta.Mudo, false), medio - 120, 4);
            return new Viewbox { Child = c, Stretch = Stretch.Uniform };
        }
    }

    // ---------------------------------------------------------------- Reloj de aguja ----
    public class Reloj : Viewbox
    {
        readonly Canvas c = new Canvas { Width = 180, Height = 150 };
        readonly Line aguja;
        readonly TextBlock valor;
        readonly double min, max;
        const double Inicio = 135, Barrido = 270, R = 70, Cx = 90, Cy = 82;

        public Reloj(string titulo, double min, double max, double[] tramos, string[] niveles)
        {
            this.min = min; this.max = max;
            Child = c; Stretch = Stretch.Uniform;
            c.Children.Add(Arco(min, max, Paleta.Pista, 10));
            double desde = min;
            for (int i = 0; i < tramos.Length; i++) { c.Children.Add(Arco(desde, tramos[i], Paleta.Nivel(niveles[i]), 4)); desde = tramos[i]; }
            for (int k = 0; k <= 10; k++)
            {
                double a = Ang(min + (max - min) * k / 10.0) * Math.PI / 180;
                double r1 = k % 5 == 0 ? R - 16 : R - 11;
                c.Children.Add(new Line { X1 = Cx + r1 * Math.Cos(a), Y1 = Cy + r1 * Math.Sin(a), X2 = Cx + (R - 6) * Math.Cos(a), Y2 = Cy + (R - 6) * Math.Sin(a), Stroke = Paleta.P(Paleta.Texto2, 0.7), StrokeThickness = k % 5 == 0 ? 1.6 : 1 });
            }
            aguja = new Line { X1 = Cx, Y1 = Cy, X2 = Cx, Y2 = Cy - R + 14, Stroke = Paleta.P("#E6EAEE"), StrokeThickness = 2.6, StrokeEndLineCap = PenLineCap.Round };
            c.Children.Add(aguja);
            var centro = new Ellipse { Width = 12, Height = 12, Fill = Paleta.P(Paleta.Azul) };
            Canvas.SetLeft(centro, Cx - 6); Canvas.SetTop(centro, Cy - 6); c.Children.Add(centro);
            valor = new TextBlock { Text = "—", FontSize = 22, FontWeight = FontWeights.SemiBold, Foreground = Paleta.P(Paleta.Texto), Width = 180, TextAlignment = TextAlignment.Center };
            Canvas.SetTop(valor, Cy + 18); c.Children.Add(valor);
            var t = new TextBlock { Text = titulo, FontSize = 12, Foreground = Paleta.P(Paleta.Mudo), Width = 180, TextAlignment = TextAlignment.Center };
            Canvas.SetTop(t, Cy + 46); c.Children.Add(t);
            Poner(double.NaN, "—");
        }

        double Ang(double v) { double f = (Math.Max(min, Math.Min(max, v)) - min) / (max - min); return Inicio + f * Barrido; }

        Path Arco(double desde, double hasta, string color, double grosor)
        {
            double a1 = Ang(desde) * Math.PI / 180, a2 = Ang(hasta) * Math.PI / 180;
            var fig = new PathFigure { StartPoint = new Point(Cx + R * Math.Cos(a1), Cy + R * Math.Sin(a1)), IsClosed = false };
            fig.Segments.Add(new ArcSegment(new Point(Cx + R * Math.Cos(a2), Cy + R * Math.Sin(a2)), new Size(R, R), 0, (a2 - a1) > Math.PI, SweepDirection.Clockwise, true));
            var g = new PathGeometry(); g.Figures.Add(fig);
            return new Path { Data = g, Stroke = Paleta.P(color), StrokeThickness = grosor, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round };
        }

        public void Poner(double v, string texto)
        {
            valor.Text = texto;
            if (double.IsNaN(v)) { aguja.Visibility = Visibility.Hidden; return; }
            aguja.Visibility = Visibility.Visible;
            aguja.RenderTransform = new RotateTransform(Ang(v) + 90, Cx, Cy);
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
                var t = new TextBlock { Text = s.Nombre + (s.Valor.Length > 0 ? "  " + s.Valor : ""), FontSize = 12, Foreground = Paleta.P(Paleta.Texto2), FontWeight = FontWeights.SemiBold };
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
                var ex = new TextBlock { Text = EjeX, FontSize = 11, Foreground = Paleta.P(Paleta.Mudo) };
                Canvas.SetLeft(ex, izq); Canvas.SetTop(ex, H - 18); c.Children.Add(ex);
            }
        }
    }
}

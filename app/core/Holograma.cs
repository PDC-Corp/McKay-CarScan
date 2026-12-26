// MCKAY CARSCAN - Holograma: el auto virtual. Se enciende de abajo para arriba hasta donde se pudo copiar
// Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE).
// Sale de la misma imagen que ya tiene la app de ese modelo: se tiñe en el momento y no se guarda en ningún lado.

using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;

namespace McKayCarScan
{
    public class Holograma : FrameworkElement
    {
        static DependencyProperty P(string n, Type t, object de, PropertyChangedCallback alCambiar) { return DependencyProperty.Register(n, t, typeof(Holograma), new FrameworkPropertyMetadata(de, FrameworkPropertyMetadataOptions.AffectsRender, alCambiar)); }
        public static readonly DependencyProperty AutoProperty = P("Auto", typeof(string), "", null);
        public static readonly DependencyProperty PorcentajeProperty = P("Porcentaje", typeof(double), 0.0, null);
        public static readonly DependencyProperty ChicoProperty = P("Chico", typeof(bool), false, null);
        public static readonly DependencyProperty BarridoProperty = P("Barrido", typeof(double), -1.0, null);
        public static readonly DependencyProperty CopiandoProperty = P("Copiando", typeof(bool), false, delegate(DependencyObject o, DependencyPropertyChangedEventArgs e)
        {
            var h = (Holograma)o; h.BeginAnimation(BarridoProperty, (bool)e.NewValue && SystemParameters.ClientAreaAnimation ? new DoubleAnimation(0, 1, TimeSpan.FromSeconds(2.6)) { RepeatBehavior = RepeatBehavior.Forever } : null);
        });
        public string Auto { get { return (string)GetValue(AutoProperty); } set { SetValue(AutoProperty, value); } }
        public double Porcentaje { get { return (double)GetValue(PorcentajeProperty); } set { SetValue(PorcentajeProperty, value); } }
        public bool Chico { get { return (bool)GetValue(ChicoProperty); } set { SetValue(ChicoProperty, value); } }
        public bool Copiando { get { return (bool)GetValue(CopiandoProperty); } set { SetValue(CopiandoProperty, value); } }
        public double Barrido { get { return (double)GetValue(BarridoProperty); } set { SetValue(BarridoProperty, value); } }

        // Sube de a poco, no de golpe
        double va = -1;
        public void Ir(double p) { p = Math.Max(0, Math.Min(100, p)); if (Math.Abs(p - va) < 0.05) return; va = p; BeginAnimation(PorcentajeProperty, new DoubleAnimation(p, TimeSpan.FromMilliseconds(900)) { EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut } }); }
        public void Poner(string auto, double p) { Auto = auto; va = p; BeginAnimation(PorcentajeProperty, null); Porcentaje = p; }

        // Qué imagen le toca a un auto guardado
        public static string De(AutoCopiado a)
        {
            if (a.Forma.Length > 0 && Imagenes.Buscar(a.Forma) != null) return a.Forma; if (a.Modelo.Length == 0) return Imagenes.SinModelo;
            int n; if (!int.TryParse(a.Anio, out n)) int.TryParse(a.AnioFoto, out n); string id = Imagenes.DelModelo(a.Marca, a.Modelo, n, Modelos.CarroceriaDe(a.Marca, a.Modelo)); return id.Length > 0 ? id : Imagenes.SinModelo;
        }

        // Las dos caras del holograma: encendida y apagada (nada más que las líneas)
        static readonly Dictionary<string, BitmapSource[]> hechas = new Dictionary<string, BitmapSource[]>();
        static BitmapSource[] Caras(string id, bool chico)
        {
            string k = id + (chico ? "|c" : ""); BitmapSource[] r; if (hechas.TryGetValue(k, out r)) return r;
            var f = (chico ? Imagenes.Miniatura(id) : Imagenes.Foto(id)) as BitmapSource; r = f == null || f.Format != PixelFormats.Pbgra32 ? null : Hacer(f, chico ? 2 : 3);
            if (hechas.Count > 40) hechas.Clear(); hechas[k] = r; return r;
        }
        static BitmapSource[] Hacer(BitmapSource f, int renglon)
        {
            int w = f.PixelWidth, h = f.PixelHeight, n = w * h; var p = new int[n]; f.CopyPixels(p, w * 4, 0); var luz = new byte[n]; var tapa = new byte[n]; var cuenta = new int[256]; int hay = 0;
            for (int i = 0; i < n; i++)
            {
                int v = p[i], a = v >> 24 & 255; tapa[i] = (byte)a; if (a < 8) continue;
                int l = Math.Min(255, ((v >> 16 & 255) * 30 + (v >> 8 & 255) * 59 + (v & 255) * 11) / 100 * 255 / a); luz[i] = (byte)l; if (a > 200) { cuenta[l]++; hay++; }
            }
            // Un auto blanco y uno negro tienen que quedar igual de encendidos
            int bajo = 0, alto = 255, van = 0; for (int i = 0; i < 256; i++) { van += cuenta[i]; if (van > hay * 0.04) { bajo = i; break; } } van = 0; for (int i = 255; i >= 0; i--) { van += cuenta[i]; if (van > hay * 0.04) { alto = i; break; } }
            double rango = Math.Max(30, alto - bajo); var si = new int[n]; var no = new int[n];
            for (int y = 1; y < h - 1; y++) for (int x = 1; x < w - 1; x++)
            {
                int i = y * w + x, a = tapa[i]; if (a < 8) continue;
                int gx = luz[i + 1] - luz[i - 1], gy = luz[i + w] - luz[i - w], cx = tapa[i + 1] - tapa[i - 1], cy = tapa[i + w] - tapa[i - w];
                double borde = Math.Min(1, (Math.Abs(gx) + Math.Abs(gy)) / rango * 1.15), fuera = Math.Min(1, (Math.Abs(cx) + Math.Abs(cy)) / 255.0), t = Math.Max(0, Math.Min(1, (luz[i] - bajo) / rango)); borde = borde < 0.10 ? 0 : borde;
                double v = Math.Min(1, t * 0.72 + Math.Max(borde * 0.75, fuera * 0.8)), raya = y % renglon == 0 ? 0.62 : 1, op = a / 255.0 * (0.62 + 0.38 * v) * raya;
                si[i] = Punto(18 + 175 * v * v, 74 + 172 * v, 128 + 127 * Math.Pow(v, 0.6), op);
                double q = Math.Max(borde, fuera) * a / 255.0; no[i] = Punto(110, 176, 204, Math.Min(0.75, 0.05 * a / 255.0 + q * 0.85) * raya);
            }
            var s = BitmapSource.Create(w, h, 96, 96, PixelFormats.Pbgra32, null, si, w * 4); s.Freeze(); var o = BitmapSource.Create(w, h, 96, 96, PixelFormats.Pbgra32, null, no, w * 4); o.Freeze(); return new[] { s, o };
        }
        static int Punto(double r, double g, double b, double a) { a = Math.Max(0, Math.Min(1, a)); return ((int)(a * 255) << 24) | ((int)(Math.Min(255, r) * a) << 16) | ((int)(Math.Min(255, g) * a) << 8) | (int)(Math.Min(255, b) * a); }

        static Brush Luz(double fuerza) { var g = new RadialGradientBrush { GradientStops = { new GradientStop(Paleta.C(Paleta.Celeste, fuerza), 0), new GradientStop(Paleta.C(Paleta.Celeste, fuerza * 0.35), 0.55), new GradientStop(Paleta.C(Paleta.Celeste, 0), 1) } }; g.Freeze(); return g; }
        protected override void OnRender(DrawingContext dc)
        {
            double w = ActualWidth, h = ActualHeight; if (w < 20 || h < 20) return; dc.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, w, h));
            string id = Auto ?? ""; var caras = id.Length == 0 ? null : Caras(id, Chico); var im = caras == null ? null : caras[0]; double pct = Math.Max(0, Math.Min(100, Porcentaje));
            var c = caras == null ? new Rect(0.1, 0.2, 0.8, 0.6) : Imagenes.Contorno(id).Cuerpo; if (c.Width < 0.05 || c.Height < 0.05) c = new Rect(0.05, 0.1, 0.9, 0.8);
            double iw = im == null ? 16 : im.PixelWidth, ih = im == null ? 9 : im.PixelHeight, piso = h * 0.86, esc = Math.Min(w * 0.86 / (c.Width * iw), h * 0.74 / (c.Height * ih)), aw = c.Width * iw * esc, ah = c.Height * ih * esc, x0 = (w - aw) / 2, y0 = piso - ah;
            // La base de donde sale la luz: más prendida cuanto más se copió
            double fuerza = 0.10 + 0.22 * pct / 100, rx = aw * 0.56, ry = Math.Min(h * 0.12, rx * 0.17); var centro = new Point(w / 2, piso - ry * 0.35);
            var haz = new LinearGradientBrush(Paleta.C(Paleta.Celeste, 0), Paleta.C(Paleta.Celeste, fuerza * 0.55), 90); haz.Freeze(); var g = new StreamGeometry(); using (var q = g.Open()) { q.BeginFigure(new Point(centro.X - rx, centro.Y), true, true); q.LineTo(new Point(centro.X - rx * 0.78, y0), true, false); q.LineTo(new Point(centro.X + rx * 0.78, y0), true, false); q.LineTo(new Point(centro.X + rx, centro.Y), true, false); } g.Freeze();
            dc.DrawGeometry(haz, null, g); dc.DrawEllipse(Luz(fuerza * 1.6), new Pen(Paleta.P(Paleta.Celeste, 0.25 + 0.35 * pct / 100), Chico ? 1 : 1.4), centro, rx, ry); dc.DrawEllipse(null, new Pen(Paleta.P(Paleta.Celeste, 0.14 + 0.2 * pct / 100), 1), centro, rx * 0.82, ry * 0.8);
            if (im == null) return;
            var todo = new Rect(x0 - c.X * iw * esc, y0 - c.Y * ih * esc, iw * esc, ih * esc); double nivel = piso - ah * pct / 100;
            dc.PushClip(new RectangleGeometry(new Rect(0, 0, w, Math.Max(0, nivel)))); dc.DrawImage(caras[1], todo); dc.Pop();
            if (pct > 0) { dc.PushClip(new RectangleGeometry(new Rect(0, nivel, w, Math.Max(0, h - nivel)))); dc.DrawImage(im, todo); dc.Pop(); }
            // Hasta dónde llegó
            if (pct > 0.5 && pct < 99.95) Raya(dc, w / 2, nivel, aw * 0.56, 0.95, Chico ? 1.4 : 2);
            if (Copiando && Barrido >= 0) Raya(dc, w / 2, piso - ah * Barrido, aw * 0.54, 0.75 * Math.Sin(Math.PI * Barrido), 1.5);
        }
        void Raya(DrawingContext dc, double x, double y, double medio, double a, double alto)
        {
            var b = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 0), GradientStops = { new GradientStop(Paleta.C("#DFF6FF", 0), 0), new GradientStop(Paleta.C("#DFF6FF", a), 0.5), new GradientStop(Paleta.C("#DFF6FF", 0), 1) } }; b.Freeze();
            dc.DrawRectangle(b, null, new Rect(x - medio, y - alto / 2, medio * 2, alto)); var l = new LinearGradientBrush(Paleta.C(Paleta.Celeste, a * 0.28), Paleta.C(Paleta.Celeste, 0), 90); l.Freeze(); dc.DrawRectangle(l, null, new Rect(x - medio * 0.86, y, medio * 1.72, Chico ? 5 : 12));
        }
    }

    // Cuánto se copió de una computadora: celeste, copiado · amarillo, no contestó · gris, falta preguntar o no se llega
    public class BarraCopia : FrameworkElement
    {
        static DependencyProperty P(string n) { return DependencyProperty.Register(n, typeof(double), typeof(BarraCopia), new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender)); }
        public static readonly DependencyProperty CopiadaProperty = P("Copiada"), CalladaProperty = P("Callada");
        public double Copiada { get { return (double)GetValue(CopiadaProperty); } set { SetValue(CopiadaProperty, value); } }
        public double Callada { get { return (double)GetValue(CalladaProperty); } set { SetValue(CalladaProperty, value); } }
        protected override void OnRender(DrawingContext dc)
        {
            double w = ActualWidth, h = ActualHeight, r = h / 2; if (w < 4 || h < 2) return; dc.PushClip(new RectangleGeometry(new Rect(0, 0, w, h), r, r)); dc.DrawRectangle(Paleta.P("#22313B"), null, new Rect(0, 0, w, h));
            double a = w * Math.Max(0, Math.Min(1, Copiada)), b = w * Math.Max(0, Math.Min(1, Callada)); if (Copiada > 0) a = Math.Max(a, 4); if (Callada > 0) b = Math.Max(b, 4);
            if (a > 0) dc.DrawRectangle(Paleta.P(Paleta.Celeste), null, new Rect(0, 0, a, h)); if (b > 0) dc.DrawRectangle(Paleta.P(Paleta.Ambar), null, new Rect(a, 0, Math.Min(b, w - a), h)); dc.Pop();
        }
    }
}

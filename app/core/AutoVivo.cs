// MCKAY CARSCAN - AutoVivo: la foto de un auto que, al pasarle el mouse, se vuelve holograma (solo las líneas, sin nada adentro). En «Mala fama» marca la zona con un punto.
// Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE).
// Las líneas son las de <id>-d.jpg (ver Estudio.cs). Dónde va el punto lo dice Lugares, en Escenario.cs: marca la zona, no el punto exacto.

using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;

namespace McKayCarScan
{
    public class AutoVivo : FrameworkElement
    {
        static DependencyProperty P(string n, Type t, object de, PropertyChangedCallback alCambiar) { return DependencyProperty.Register(n, t, typeof(AutoVivo), new FrameworkPropertyMetadata(de, FrameworkPropertyMetadataOptions.AffectsRender, alCambiar)); }
        public static readonly DependencyProperty AutoProperty = P("Auto", typeof(string), "", null);
        public static readonly DependencyProperty ZonaProperty = P("Zona", typeof(string), "", null);          // en qué parte va el punto; vacío: sin punto
        public static readonly DependencyProperty GrandeProperty = P("Grande", typeof(bool), false, null);     // con la imagen grande y ajustada al lugar que hay
        public static readonly DependencyProperty SaleProperty = P("Sale", typeof(string), "", null);          // hacia dónde va la línea del punto: derecha o abajo
        public static readonly DependencyProperty BarridoProperty = P("Barrido", typeof(double), 0.0, null);   // 0: la foto; 1: el holograma
        public static readonly DependencyProperty TrazaProperty = P("Traza", typeof(double), 1.0, null);
        public static readonly DependencyProperty EncimaProperty = P("Encima", typeof(bool), false, delegate(DependencyObject o, DependencyPropertyChangedEventArgs e) { ((AutoVivo)o).Pasar((bool)e.NewValue); });
        public string Auto { get { return (string)GetValue(AutoProperty); } set { SetValue(AutoProperty, value); } }
        public string Zona { get { return (string)GetValue(ZonaProperty); } set { SetValue(ZonaProperty, value); } }
        public bool Grande { get { return (bool)GetValue(GrandeProperty); } set { SetValue(GrandeProperty, value); } }
        public string Sale { get { return (string)GetValue(SaleProperty); } set { SetValue(SaleProperty, value); } }
        public double Barrido { get { return (double)GetValue(BarridoProperty); } set { SetValue(BarridoProperty, value); } }
        public double Traza { get { return (double)GetValue(TrazaProperty); } set { SetValue(TrazaProperty, value); } }
        public bool Encima { get { return (bool)GetValue(EncimaProperty); } set { SetValue(EncimaProperty, value); } }

        void Ir(DependencyProperty que, double a, int ms)
        {
            if (!SystemParameters.ClientAreaAnimation || !IsVisible) { BeginAnimation(que, null); SetValue(que, a); return; }
            BeginAnimation(que, new DoubleAnimation(a, TimeSpan.FromMilliseconds(ms)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseInOut } });
        }
        void Pasar(bool si) { Ir(BarridoProperty, si ? 1 : 0, si ? 420 : 200); }
        // Otro auto: el holograma ya puesto y la línea dibujándose hasta la pieza
        public void Mostrar(string auto, string zona, bool holograma)
        {
            Auto = auto; Zona = zona; BeginAnimation(EncimaProperty, null); Encima = holograma; BeginAnimation(BarridoProperty, null); Barrido = holograma ? 1 : 0;
            if (zona.Length > 0) { BeginAnimation(TrazaProperty, null); Traza = SystemParameters.ClientAreaAnimation ? 0 : 1; Ir(TrazaProperty, 1, 560); }
        }

        protected override Size MeasureOverride(Size a)
        {
            double w = double.IsInfinity(a.Width) ? 480 : a.Width; return Grande ? new Size(w, double.IsInfinity(a.Height) ? w * 0.6 : a.Height) : new Size(w, w * 9 / 16);
        }

        // La foto grande, aclarada, de a una: ocupa casi 4 MB
        static string deCual = ""; static BitmapSource clara;
        static BitmapSource Foto(string id) { if (deCual != id) { var s = Imagenes.Foto(id) as BitmapSource; clara = s == null ? null : Estudio.Aclarar(s, 1.24); deCual = id; } return clara; }

        protected override void OnRender(DrawingContext dc)
        {
            double w = RenderSize.Width, h = RenderSize.Height; dc.DrawRectangle(Brushes.Transparent, null, new Rect(RenderSize)); var im = Imagenes.Buscar(Auto ?? ""); if (im == null || w < 10 || h < 10) return;
            ImageSource foto = Grande ? Foto(im.Id) : Imagenes.Miniatura(im.Id), lineas = Grande ? Imagenes.Dentro(im.Id) : Imagenes.DentroChica(im.Id); if (foto == null) return;
            var k = Imagenes.Contorno(im.Id).Cuerpo; double arriba = Sale == "derecha" ? 58 : 14, abajo = Sale == "abajo" ? 40 : 26, prop = foto.Height / foto.Width; Rect r;
            if (!Grande) r = new Rect(0, 0, w, h);
            else { double fw = Math.Min(w - 20 - (Sale == "derecha" ? 26 : 0), (h - arriba - abajo) / (k.Height * prop / k.Width)), iw = Math.Max(10, fw) / k.Width, ih = iw * prop; r = new Rect((w - fw - (Sale == "derecha" ? 26 : 0)) / 2 - k.X * iw, arriba + (h - arriba - abajo - k.Height * ih) / 2 - k.Y * ih, iw, ih); }
            if (Grande)
            {
                double fh = k.Height * r.Height, cx = r.X + (k.X + k.Width / 2) * r.Width, piso = r.Y + (k.Y + k.Height) * r.Height; var g = new RadialGradientBrush { GradientStops = { new GradientStop(Paleta.C("#33444F", 0.55), 0), new GradientStop(Paleta.C("#1D2830", 0.3), 0.55), new GradientStop(Paleta.C("#1D2830", 0), 1) } }; g.Freeze();
                dc.DrawEllipse(g, null, new Point(cx, piso - fh * 0.12), k.Width * r.Width * 0.55, fh * 0.26);
            }
            double b = lineas == null ? 0 : Barrido, x = r.X + (k.X - 0.01 + (k.Width + 0.02) * b) * r.Width; RenderOptions.SetBitmapScalingMode(this, BitmapScalingMode.HighQuality);
            if (b < 0.999) { dc.PushClip(new RectangleGeometry(b <= 0.001 ? new Rect(0, 0, w, h) : new Rect(x, 0, Math.Max(0, w - x), h))); dc.DrawImage(foto, r); dc.Pop(); }
            if (b > 0.001) { dc.PushClip(new RectangleGeometry(b >= 0.999 ? new Rect(0, 0, w, h) : new Rect(0, 0, Math.Max(0, x), h))); dc.DrawImage(lineas, r); dc.Pop(); }
            if (b > 0.01 && b < 0.99)
            {
                double y0 = r.Y + (k.Y - 0.03) * r.Height, alto = (k.Height + 0.06) * r.Height; var luz = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(0, 1), GradientStops = { new GradientStop(Paleta.C("#F1F7FA", 0), 0), new GradientStop(Paleta.C("#F1F7FA", 0.95), 0.5), new GradientStop(Paleta.C("#F1F7FA", 0), 1) } }; luz.Freeze();
                dc.DrawRectangle(luz, null, new Rect(x - 1, y0, 2, alto)); dc.PushOpacity(0.16); dc.DrawRectangle(luz, null, new Rect(x - 7, y0, 14, alto)); dc.Pop();
            }
            if (string.IsNullOrEmpty(Zona) || b < 0.9) return;
            var q = Zona == "atras" ? Lugares.De(im, "frenos", "trasera izquierda") : Lugares.De(im, Zona); var p = new Point(r.X + q.X * r.Width, r.Y + q.Y * r.Height); string ambar = Paleta.Ambar;
            if (Sale.Length == 0)
            {
                dc.PushOpacity((b - 0.9) * 10); var m = new RadialGradientBrush(Paleta.C(ambar, 0.55), Paleta.C(ambar, 0)); m.Freeze(); dc.DrawEllipse(m, null, p, w * 0.062, w * 0.062); dc.DrawEllipse(Paleta.P(ambar), null, p, Math.Max(3.4, w * 0.0135), Math.Max(3.4, w * 0.0135)); dc.Pop(); return;
            }
            double v = r.Y + k.Y * r.Height - 26; const double c = 12;
            var l = Sale == "derecha" ? new List<Point> { p, new Point(p.X, v + c), new Point(p.X + c * 0.3, v + c * 0.3), new Point(p.X + c, v), new Point(w, v) } : new List<Point> { p, new Point(p.X, h) };
            l = Escenario.Hasta(l, Traza); Escenario.Linea(dc, l, "#05080B", 0.5, 7); Escenario.Linea(dc, l, ambar, 1, 2.6);
            dc.DrawEllipse(null, new Pen(Paleta.P(ambar, 0.8), 1.6), p, 15, 15); dc.DrawEllipse(Paleta.P(ambar), new Pen(Paleta.P("#05080B"), 2.4), p, 8, 8);
        }
    }

    // El auto y, al costado, el panel de la pieza. Si no hay ancho, el panel va abajo y la línea también
    public class ConPanel : Panel
    {
        double pw; bool lado;
        protected override Size MeasureOverride(Size a)
        {
            double w = double.IsInfinity(a.Width) ? 1000 : a.Width; var auto = InternalChildren[0] as AutoVivo; var panel = InternalChildren[1]; lado = w >= 780; pw = lado ? Math.Max(320, Math.Min(430, w * 0.34)) : w;
            panel.Measure(new Size(pw, double.PositiveInfinity)); double alto = lado ? Math.Max(panel.DesiredSize.Height, Math.Min(620, (w - pw) * 0.62)) : w * 0.56; string sale = lado ? "derecha" : "abajo"; if (auto.Sale != sale) auto.Sale = sale;
            auto.Measure(new Size(lado ? w - pw : w, alto)); return new Size(w, lado ? alto : alto + panel.DesiredSize.Height);
        }
        protected override Size ArrangeOverride(Size f)
        {
            var auto = InternalChildren[0]; var panel = InternalChildren[1];
            if (lado) { auto.Arrange(new Rect(0, 0, Math.Max(0, f.Width - pw), f.Height)); panel.Arrange(new Rect(f.Width - pw, 0, pw, f.Height)); }
            else { double alto = f.Width * 0.56; auto.Arrange(new Rect(0, 0, f.Width, alto)); panel.Arrange(new Rect(0, alto, f.Width, Math.Max(0, f.Height - alto))); }
            return f;
        }
    }
}

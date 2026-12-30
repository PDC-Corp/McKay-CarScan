// MCKAY CARSCAN - El menú de la izquierda: el riel, con una sola luz que se desliza hasta la pantalla elegida.
// Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE).

using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;

namespace McKayCarScan
{
    public class RielMenu : Grid
    {
        const double Alto = 28; readonly Border luz; readonly TranslateTransform lugar = new TranslateTransform(); FrameworkElement donde; double y = double.NaN;
        public bool Quieto;                                       // en las pruebas: sin animación
        public double LuzEn { get { return y; } }                 // NaN: apagada
        public bool Prendida { get { return luz.Visibility == Visibility.Visible; } }

        public RielMenu()
        {
            luz = new Border { Width = 3, Height = Alto, CornerRadius = new CornerRadius(1.5), Background = Brushes.White, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(16.2, 0, 0, 0), IsHitTestVisible = false, Visibility = Visibility.Hidden, RenderTransform = lugar };
            luz.Effect = new DropShadowEffect { Color = Color.FromRgb(0xE6, 0xF1, 0xF6), BlurRadius = 18, ShadowDepth = 0, Opacity = 1 };
            LayoutUpdated += delegate { Mover(false); };          // se abrió o se cerró «Más herramientas»: la acompaña, sin animación
        }
        protected override void OnInitialized(EventArgs e) { base.OnInitialized(e); Children.Add(luz); }

        // Hasta el renglón elegido. Si no está en el riel («Ajustes»), se apaga
        public void Ir(FrameworkElement a) { donde = a; UpdateLayout(); Mover(true); }

        void Mover(bool deslizar)
        {
            if (donde == null || !donde.IsVisible || donde.ActualHeight <= 0 || !IsAncestorOf(donde)) { if (luz.Visibility == Visibility.Visible) luz.Visibility = Visibility.Hidden; y = double.NaN; return; }
            double n = donde.TransformToAncestor(this).Transform(new Point(0, donde.ActualHeight / 2)).Y - Alto / 2; if (Math.Abs(n - y) < 0.5) return;
            bool prende = double.IsNaN(y); y = n; luz.Visibility = Visibility.Visible;
            if (!deslizar || prende || Quieto || !SystemParameters.ClientAreaAnimation) { lugar.BeginAnimation(TranslateTransform.YProperty, null); lugar.Y = n; return; }
            lugar.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(n, TimeSpan.FromMilliseconds(240)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseInOut } });
        }
    }
}

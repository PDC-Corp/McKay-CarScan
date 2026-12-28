// MCKAY CARSCAN - Ventana: que entre siempre en la pantalla, que la rueda del mouse se mueva lo justo y que los carteles de ayuda no frenen los relojes
// Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE).

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace McKayCarScan
{
    // En Windows nuevo (.NET 4.8.1) los carteles de ayuda duran «para siempre»: 2.147.483.647 ms. Ese número se pasa de largo en la cuenta de los relojes de WPF:
    // si se abre un cartel con otro reloj atrasado, se paran todos, y la pantalla queda en «Leyendo» aunque la lectura haya terminado. Con medio minuto no pasa.
    // Va una sola vez, antes de armar la ventana
    public static class CartelesDeAyuda
    {
        public const int Duran = 30000; static bool ya;
        public static void Limitar() { if (ya) return; ya = true; ToolTipService.ShowDurationProperty.OverrideMetadata(typeof(DependencyObject), new FrameworkPropertyMetadata(Duran)); }
    }

    public static class Ubicacion
    {
        public const double AnchoIdeal = 1240, AltoIdeal = 760, AnchoMinimo = 860, AltoMinimo = 480;

        // Dónde y de qué tamaño abrir. areas: la parte útil de cada pantalla (sin la barra de tareas); la primera es la principal.
        // guardada: cómo quedó la última vez (o null). El resultado siempre entra entero en una pantalla.
        public static Rect Calcular(Rect? guardada, IList<Rect> areas)
        {
            Rect area = areas[0];
            double ancho = AnchoIdeal, alto = AltoIdeal;
            bool sirve = false;
            if (guardada.HasValue && guardada.Value.Width >= 200 && guardada.Value.Height >= 200)
            {
                double mejor = 0;
                foreach (var a in areas)
                {
                    var c = Rect.Intersect(a, guardada.Value);
                    double sup = c.IsEmpty ? 0 : c.Width * c.Height;
                    if (sup > mejor) { mejor = sup; area = a; sirve = true; }
                }
                if (sirve) { ancho = guardada.Value.Width; alto = guardada.Value.Height; }
            }
            double margen = sirve ? 0 : 24;    // la primera vez se deja un poco de aire alrededor
            ancho = Math.Min(Math.Max(ancho, Math.Min(AnchoMinimo, area.Width)), area.Width - (area.Width > AnchoMinimo + margen ? margen : 0));
            alto = Math.Min(Math.Max(alto, Math.Min(AltoMinimo, area.Height)), area.Height - (area.Height > AltoMinimo + margen ? margen : 0));
            double x = sirve ? guardada.Value.X : area.X + (area.Width - ancho) / 2;
            double y = sirve ? guardada.Value.Y : area.Y + (area.Height - alto) / 2;
            x = Math.Max(area.X, Math.Min(x, area.Right - ancho));
            y = Math.Max(area.Y, Math.Min(y, area.Bottom - alto));
            return new Rect(Math.Floor(x), Math.Floor(y), Math.Floor(ancho), Math.Floor(alto));
        }

        public static void Guardar(string archivo, Rect r, bool maximizada)
        {
            try
            {
                if (r.IsEmpty) return;
                var ci = CultureInfo.InvariantCulture;
                File.WriteAllText(archivo, string.Join(";", new[] { r.X.ToString(ci), r.Y.ToString(ci), r.Width.ToString(ci), r.Height.ToString(ci), maximizada ? "1" : "0" }));
            }
            catch { }
        }

        public static Rect? Leer(string archivo, out bool maximizada)
        {
            maximizada = false;
            try
            {
                if (!File.Exists(archivo)) return null;
                var p = File.ReadAllText(archivo).Trim().Split(';');
                var n = new double[4];
                for (int i = 0; i < 4; i++) { n[i] = double.Parse(p[i], CultureInfo.InvariantCulture); if (double.IsNaN(n[i]) || double.IsInfinity(n[i])) return null; }
                if (n[2] <= 0 || n[3] <= 0) return null;
                maximizada = p.Length > 4 && p[4] == "1";
                return new Rect(n[0], n[1], n[2], n[3]);
            }
            catch { return null; }
        }
    }

    // WPF mueve 48 píxeles por cada aviso de la rueda, sin mirar cuánto giró. Los mouse de rueda fina y los touchpads
    // mandan muchos avisos chiquitos y la página salía volando. Acá se mueve según el giro, y acompañando.
    public static class Rueda
    {
        public const double PixelesPorVuelta = 48;    // un "click" de una rueda común
        class Destino { public double Y; }
        static readonly Dictionary<ScrollViewer, Destino> moviendo = new Dictionary<ScrollViewer, Destino>();
        static bool enganchado;

        public static void Enganchar(Window w) { w.PreviewMouseWheel += Girar; }

        static DependencyObject Padre(DependencyObject o)
        {
            if (o is Visual || o is System.Windows.Media.Media3D.Visual3D) return VisualTreeHelper.GetParent(o) ?? LogicalTreeHelper.GetParent(o);
            return LogicalTreeHelper.GetParent(o);   // ej. un pedazo de texto
        }

        static void Girar(object s, MouseWheelEventArgs e)
        {
            for (var o = e.OriginalSource as DependencyObject; o != null; o = Padre(o))
            {
                if (o is ComboBox) return;    // las listas desplegables se mueven de a un renglón, como siempre
                var sv = o as ScrollViewer;
                if (sv == null || sv.ScrollableHeight <= 0) continue;
                if (sv.CanContentScroll) return;
                Destino d;
                if (!moviendo.TryGetValue(sv, out d)) { d = new Destino { Y = sv.VerticalOffset }; moviendo[sv] = d; }
                d.Y = Math.Max(0, Math.Min(sv.ScrollableHeight, d.Y - e.Delta / 120.0 * PixelesPorVuelta));
                if (!enganchado) { CompositionTarget.Rendering += Cuadro; enganchado = true; }
                e.Handled = true;
                return;
            }
        }

        static void Cuadro(object s, EventArgs e)
        {
            foreach (var sv in new List<ScrollViewer>(moviendo.Keys))
            {
                moviendo[sv].Y = Math.Min(moviendo[sv].Y, sv.ScrollableHeight);   // la página pudo achicarse mientras se movía
                double falta = moviendo[sv].Y - sv.VerticalOffset;
                if (Math.Abs(falta) < 1 || !sv.IsVisible) { if (sv.IsVisible) sv.ScrollToVerticalOffset(moviendo[sv].Y); moviendo.Remove(sv); }
                else sv.ScrollToVerticalOffset(sv.VerticalOffset + falta * 0.4);
            }
            if (moviendo.Count == 0) { CompositionTarget.Rendering -= Cuadro; enganchado = false; }
        }
    }
}

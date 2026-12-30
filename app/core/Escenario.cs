// MCKAY CARSCAN - Escenario: el auto entero, abajo una tarjeta por parte y una línea que une cada una con su lugar. Al costado, la pieza elegida en grande.
// Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE).
// Regla: adentro del auto no va nada dibujado. La pieza va siempre afuera y la línea marca la zona, no el punto exacto. Qué va en cada tarjeta lo decide Repaso.cs.
// Las tarjetas van en el mismo orden que sus lugares en el auto y cada línea dobla a su altura: así ninguna se cruza con otra.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace McKayCarScan
{
    // Dónde queda cada parte en la foto de un auto, en fracción de la imagen
    public static class Lugares
    {
        // Si de esa foto no hay medidas: lo común en un auto visto así, en fracción de lo que ocupa el auto
        static readonly Dictionary<string, Point> Comunes = new Dictionary<string, Point>
        {
            { "refrigeracion", new Point(0.135, 0.52) }, { "motor", new Point(0.354, 0.43) }, { "bateria", new Point(0.489, 0.42) }, { "direccion", new Point(0.489, 0.55) }, { "caja", new Point(0.497, 0.63) }, { "frenos", new Point(0.55, 0.79) },
            { "tablero", new Point(0.594, 0.35) }, { "airbag", new Point(0.69, 0.39) }, { "escape", new Point(0.70, 0.80) }, { "red", new Point(0.735, 0.49) }, { "carroceria", new Point(0.81, 0.54) }, { "tanque", new Point(0.862, 0.61) }, { "luces", new Point(0.40, 0.52) }
        };
        static Point Rueda(double[] r) { return new Point(r[0] / 1280, r[1] / 720); }
        public static Point De(AutoImagen im, string cual) { return De(im, cual, ""); }
        // De las luces no hay medidas: van con la parte que sí las tiene y está al lado. rueda: «atras» o «adelante»
        // rueda: «delantera izquierda»... La foto muestra el costado izquierdo: de las del otro lado se ve solo dónde apoya la de adelante
        public static Point De(AutoImagen im, string cual, string rueda)
        {
            var c = Imagenes.Contorno(im.Id); var k = c.Cuerpo; double[] l, m; Point p; var med = MedidasAuto.De(im); var comun = new Point(k.X + Comunes[cual].X * k.Width, k.Y + Comunes[cual].Y * k.Height);
            if (cual == "frenos" && med != null && med.Ruedas.Length > 1) return rueda == "delantera derecha" ? new Point(med.Apoyos[0].X / 1280, med.Apoyos[0].Y / 720 - 0.05) : rueda.StartsWith("trasera", StringComparison.Ordinal) ? Rueda(med.Ruedas[1]) : Rueda(med.Ruedas[0]);
            if (cual == "luces")
            {
                if (rueda == "atras") return new Point(k.X + 0.966 * k.Width, De(im, "tanque").Y - 0.095);
                Point a = De(im, "motor"), b = De(im, "frenos"); return new Point(a.X + 0.48 * (b.X - a.X) - 0.02, a.Y + 0.28 * (b.Y - a.Y) - 0.015);
            }
            string id = cual == "tablero" || cual == "direccion" || cual == "airbag" || cual == "carroceria" ? "c-" + cual : cual;
            if (!im.Lugares.TryGetValue(id, out l)) return im.Puntos.TryGetValue(cual, out p) && cual != "escape" ? p : cual == "escape" ? Abajo(c, comun) : comun;
            if (cual == "motor" && im.Lugares.TryGetValue("c-motor", out m)) return new Point((l[0] + m[0]) / 2, (l[1] + m[1]) / 2);      // arriba del capó
            return cual == "escape" ? Abajo(c, new Point(l[0] - 0.015, l[1])) : new Point(l[0], l[1]);
        }
        // El escape va por debajo del auto
        static Point Abajo(Contorno c, Point p) { double y = c.Fondo(p.X); return y > 0 ? new Point(p.X, y - 0.012) : p; }
    }

    public class Escenario : Panel
    {
        class Carta { public Tarjeta T; public ContentControl B; public Border Caja; public Point Lugar, Hasta; public double Desde, Carril; public Rect R; }
        // Las líneas y los puntos van por encima de la foto
        class Rayas : FrameworkElement { public Escenario Duena; protected override void OnRender(DrawingContext dc) { Duena.Pintar(dc); } }

        public static readonly DependencyProperty AvanceProperty = DependencyProperty.Register("Avance", typeof(double), typeof(Escenario), new PropertyMetadata(1.0, delegate(DependencyObject o, DependencyPropertyChangedEventArgs e) { ((Escenario)o).rayas.InvalidateVisual(); }));
        public double Avance { get { return (double)GetValue(AvanceProperty); } set { SetValue(AvanceProperty, value); } }      // cuánto se dibujó de la línea elegida

        public double AltoMaximo = 640, Letra = 1;
        public bool SinPanel, Quieto;
        public event EventHandler Revisar;               // el botón de «antes de leer»

        readonly Rayas rayas; readonly Image foto = new Image { Stretch = Stretch.Fill, IsHitTestVisible = false }; readonly Border panel = new Border { CornerRadius = new CornerRadius(14), BorderThickness = new Thickness(1) };
        readonly List<Carta> cartas = new List<Carta>(); List<Carta> puestas = new List<Carta>();
        Repaso datos = new Repaso(); AutoImagen auto; string firma = "", panelDe = ""; Tarjeta elegida; Cosa cosa;
        FrameworkElement cabeza, cuerpo; Rect rFoto, rPanel; double e = 1, hecho = -1, piso; bool lado;

        public Escenario()
        {
            rayas = new Rayas { Duena = this, IsHitTestVisible = false }; RenderOptions.SetBitmapScalingMode(foto, BitmapScalingMode.HighQuality);
            Children.Add(foto); Children.Add(rayas); Children.Add(panel); SetZIndex(rayas, 3); SetZIndex(panel, 4);
        }

        public Repaso Datos { get { return datos; } }
        public string Elegida { get { return elegida == null ? "" : elegida.Id; } }
        public Cosa Viendo { get { return cosa ?? (elegida == null ? null : elegida.Bien); } }
        public bool PanelAlLado { get { return lado; } }
        public int Lineas { get { return Trazadas().Count; } }
        public IEnumerable<string> Textos { get { foreach (var c in puestas) yield return c.T.Nombre + ": " + c.T.Estado; } }

        // null si no hay ninguna foto para mostrar
        public static Escenario Con(string id, Repaso r) { var x = new Escenario(); return x.Poner(id, r) ? x : null; }

        public bool Poner(string id, Repaso r)
        {
            var im = Imagenes.Buscar(id); var s = im == null ? null : Imagenes.Foto(id) as BitmapSource; if (s == null) return false;
            string f = id + "|" + r.Modo; foreach (var t in r.Tarjetas) f += "|" + t.Id + t.Nivel + t.Estado + t.Cosas.Count; foreach (var p in r.Pasos) f += "|" + p[1]; if (f == firma) return true;
            bool termino = datos.Modo == "leyendo" && r.Modo == "resultado"; string antes = Elegida, modo = datos.Modo; firma = f; datos = r;
            if (auto == null || auto.Id != id) { auto = im; foto.Source = Estudio.Aclarar(s, 1.24); }
            foto.Opacity = r.Modo == "antes" ? 0.8 : 1;
            foreach (var c in cartas) Children.Remove(c.B); cartas.Clear();
            foreach (var t in r.Tarjetas) { var c = Hacer(t); cartas.Add(c); Children.Add(c.B); }
            cartas.Sort(delegate(Carta a, Carta b) { return a.Lugar.X.CompareTo(b.Lugar.X); });
            if (termino && !Parado) for (int i = 0; i < cartas.Count; i++) cartas[i].B.BeginAnimation(OpacityProperty, new DoubleAnimation(0.25, 1, TimeSpan.FromMilliseconds(260)) { BeginTime = TimeSpan.FromMilliseconds(70 * i), FillBehavior = FillBehavior.Stop });
            elegida = null; cosa = null; panelDe = "";
            if (r.Modo == "leyendo") elegida = r.Ahora; else if (r.Modo == "resultado") { cosa = r.Cosas.Count > 0 ? r.Cosas[0] : null; elegida = cosa != null ? cosa.De : SinPanel ? null : r.Buscar("tablero"); }
            Listo(antes != Elegida || modo != r.Modo); return true;
        }
        bool Parado { get { return Quieto || !SystemParameters.ClientAreaAnimation; } }

        // Al tocarla de nuevo, si tiene varias cosas pasa a la que sigue
        public void Elegir(string id)
        {
            var t = datos.Buscar(id); if (t == null || datos.Modo != "resultado") return;
            if (t.Cosas.Count == 0) cosa = null; else cosa = t == elegida && cosa != null ? t.Cosas[(t.Cosas.IndexOf(cosa) + 1) % t.Cosas.Count] : t.Cosas[0];
            bool otra = t != elegida; elegida = t; Listo(otra || t.Cosas.Count > 1);
        }
        public void Mover(int cuanto)
        {
            if (datos.Cosas.Count == 0) return; int i = cosa == null ? (cuanto > 0 ? -1 : 0) : datos.Cosas.IndexOf(cosa); cosa = datos.Cosas[(i + cuanto + datos.Cosas.Count) % datos.Cosas.Count]; elegida = cosa.De; Listo(true);
        }
        void Listo(bool dibujar)
        {
            foreach (var c in cartas) Vestir(c, false); hecho = -1; InvalidateMeasure(); InvalidateVisual(); rayas.InvalidateVisual();
            BeginAnimation(AvanceProperty, null); Avance = 1;
            if (dibujar && !Parado) BeginAnimation(AvanceProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(520)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }, FillBehavior = FillBehavior.Stop });
        }

        // ---- Las tarjetas --------------------------------------------------------------------------------------------
        static string Color(string n) { return n == "info" || n.Length == 0 ? "#96A7B1" : Paleta.Nivel(n); }
        static LinearGradientBrush Fondo(string arriba, string abajo) { var b = new LinearGradientBrush(Paleta.C(arriba), Paleta.C(abajo), 90); b.Freeze(); return b; }
        static readonly Brush Liso = Fondo("#141D24", "#0B1116"), Rojizo = Fondo("#34140F", "#190C0B"), Ambarino = Fondo("#30230C", "#18120A");
        TextBlock T(string s, double tam, string col, bool fuerte)
        {
            return new TextBlock { Text = s, FontSize = tam, FontFamily = Paleta.Letra, FontWeight = fuerte ? FontWeights.Bold : FontWeights.Medium, Foreground = Paleta.P(col), TextWrapping = TextWrapping.Wrap };
        }
        Carta Hacer(Tarjeta t)
        {
            var c = new Carta { T = t, Lugar = Lugares.De(auto, t.Id, t.Primera.Rueda) };
            c.Caja = new Border { CornerRadius = new CornerRadius(12), BorderThickness = new Thickness(1) };
            c.B = new ContentControl { Content = c.Caja, Cursor = datos.Modo == "resultado" ? Cursors.Hand : Cursors.Arrow, Focusable = datos.Modo == "resultado", HorizontalContentAlignment = HorizontalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Stretch };
            c.B.SetValue(FocusVisualStyleProperty, null); AutomationProperties.SetName(c.B, t.Nombre + ": " + t.Estado);
            c.B.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs a) { a.Handled = true; Elegir(t.Id); }; c.B.KeyDown += delegate(object s, KeyEventArgs a) { if (a.Key != Key.Enter && a.Key != Key.Space) return; a.Handled = true; Elegir(t.Id); };
            c.B.MouseEnter += delegate { Vestir(c, true); }; c.B.MouseLeave += delegate { Vestir(c, false); }; c.B.IsKeyboardFocusedChanged += delegate { Vestir(c, false); };
            return c;
        }
        void Vestir(Carta c, bool encima)
        {
            string n = c.T.Nivel; bool sel = c.T == elegida, toca = datos.Modo == "resultado";
            c.Caja.Background = n == "problema" ? Rojizo : n == "atencion" ? Ambarino : Liso;
            c.Caja.BorderThickness = new Thickness(sel ? 2 : 1);
            c.Caja.BorderBrush = c.B.IsKeyboardFocused && !sel ? Paleta.P("#8FD6F2") : sel ? Paleta.P(Color(n)) : encima && toca ? Paleta.P("#5A7280") : n == "problema" ? Paleta.P("#A3382F") : n == "atencion" ? Paleta.P("#8F6720") : Paleta.P("#26343E");
        }
        // Lo de adentro se arma con el tamaño ya elegido
        void Llenar(Carta c, double alto)
        {
            var t = c.T; var s = new StackPanel { Margin = new Thickness(3, 9 * e, 3, 0) }; string n = t.Nivel;
            s.Children.Add(new Border { Height = alto, Child = Dibujo(t.Primera, 0, alto), Margin = new Thickness(5, 0, 5, 0) });
            var a = T(t.Nombre, Math.Max(12.6, 17.5 * e) * Letra, Paleta.Texto, true); a.TextWrapping = TextWrapping.NoWrap; s.Children.Add(new Viewbox { Child = a, StretchDirection = StretchDirection.DownOnly, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 6 * e, 0, 0) });
            var f = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 1, 0, 0) };
            bool hueco = n == "info"; f.Children.Add(new Ellipse { Width = 8, Height = 8, Fill = hueco ? null : Paleta.P(Color(n)), Stroke = hueco ? Paleta.P(Color(n)) : null, StrokeThickness = 1.6, Margin = new Thickness(0, 1, 5, 0), VerticalAlignment = VerticalAlignment.Center });
            f.Children.Add(new TextBlock { Text = t.Estado, FontSize = Math.Max(11.6, 15 * e) * Letra, FontFamily = Paleta.Letra, FontWeight = FontWeights.Medium, Foreground = Paleta.P(n == "problema" ? "#FF8278" : n == "atencion" ? "#FFC465" : n == "leyendo" ? "#8FDFFF" : Paleta.Mudo) });
            s.Children.Add(new Viewbox { Child = f, StretchDirection = StretchDirection.DownOnly, HorizontalAlignment = HorizontalAlignment.Center }); c.Caja.Child = s;
        }

        // Una pieza con su parte prendida, recortada para que no quede chica
        static readonly Dictionary<string, BitmapSource> recortadas = new Dictionary<string, BitmapSource>();
        static Image Dibujo(Cosa c, double ancho, double alto)
        {
            Point? parte; BitmapSource s; bool prende = c.Partes != null && c.Partes.Exists(delegate(ParteVista p) { return p.Nivel.Length > 0; });
            s = prende ? Dibujos.PiezaConLuz(c.Imagen, c.Partes, out parte) : c.Apagada ? Dibujos.PiezaConLuz(c.Imagen, null, out parte) : Dibujos.PiezaEntera(c.Imagen); if (s == null) return new Image();
            string k = c.Imagen + "|" + c.Apagada; if (prende) foreach (var p in c.Partes) k += "|" + p.Id + p.Nivel; BitmapSource r;
            if (!recortadas.TryGetValue(k, out r))
            {
                var m = Estudio.Medir(s, 26).Cuerpo; int x = (int)(m.X * s.PixelWidth), y = (int)(m.Y * s.PixelHeight), w = Math.Max(1, (int)(m.Width * s.PixelWidth)), h = Math.Max(1, (int)(m.Height * s.PixelHeight));
                r = Estudio.Recortar(s, new Int32Rect(x, y, Math.Min(w, s.PixelWidth - x), Math.Min(h, s.PixelHeight - y))); if (recortadas.Count > 60) recortadas.Clear(); recortadas[k] = r;
            }
            var i = new Image { Source = r, Stretch = Stretch.Uniform, StretchDirection = StretchDirection.DownOnly, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }; if (alto > 0) i.MaxHeight = alto; if (ancho > 0) i.MaxWidth = ancho;
            RenderOptions.SetBitmapScalingMode(i, BitmapScalingMode.HighQuality); return i;
        }

        // Una pieza suelta con sus partes prendidas, para «Mala fama». null si no hay dibujo
        public static ImageSource Suelta(string imagen, string partes, string nivel)
        {
            var c = new Cosa { Imagen = imagen, Partes = new List<ParteVista>() }; foreach (var p in partes.Split(',')) if (p.Length > 0) c.Partes.Add(new ParteVista { Id = p, Nivel = nivel }); return imagen.Length == 0 ? null : Dibujo(c, 0, 0).Source;
        }

        // ---- El panel: la pieza en grande y qué tiene ------------------------------------------------------------------
        // Los estilos son los de la ventana
        static Button Boton(string texto, string tag, string estilo) { var b = new Button { Content = texto, Tag = tag, HorizontalAlignment = HorizontalAlignment.Left }; b.SetResourceReference(StyleProperty, estilo); return b; }
        static Border Raya(double aire) { return new Border { Height = 1, Background = Paleta.P("#26343E"), Margin = new Thickness(0, aire, 0, aire - 3) }; }
        void ArmarPanel()
        {
            var c = Viendo; string n = datos.Modo == "leyendo" ? "leyendo" : c == null ? "" : cosa != null ? c.Nivel : elegida.Nivel, col = Color(n); int i = cosa == null ? -1 : datos.Cosas.IndexOf(cosa);
            string k = firma + "|" + Elegida + "|" + i + "|" + lado; if (k == panelDe) return; panelDe = k;
            var top = new DockPanel { LastChildFill = false, MinHeight = lado ? 32 : 0 }; cabeza = top;
            if (i >= 0) { var q = T(datos.Cosas.Count == 1 ? "Lo que hay para mirar" : (i + 1) + " de " + datos.Cosas.Count + " para mirar", 14, Paleta.Mudo, false); q.VerticalAlignment = VerticalAlignment.Center; top.Children.Add(q); }
            else if (datos.Modo == "resultado" && lado) { var q = T(elegida.Nombre, 14, Paleta.Mudo, false); q.VerticalAlignment = VerticalAlignment.Center; top.Children.Add(q); }
            if (i >= 0 && datos.Cosas.Count > 1 || i < 0 && datos.Cosas.Count > 0)
            {
                var f = new StackPanel { Orientation = Orientation.Horizontal }; DockPanel.SetDock(f, Dock.Right); var a = Boton("‹", null, "BtnSm"); a.Click += delegate { Mover(-1); }; AutomationProperties.SetName(a, "La anterior"); var b = Boton("›", null, "BtnSm"); b.Click += delegate { Mover(1); }; b.Margin = new Thickness(6, 0, 0, 0); AutomationProperties.SetName(b, "La que sigue"); f.Children.Add(a); f.Children.Add(b); top.Children.Add(f);
            }
            var s = new StackPanel(); cuerpo = s; Image dib = null;
            if (datos.Modo == "antes")
            {
                s.Children.Add(T("Todo con un botón", 25, Paleta.Texto, true)); var x = T("Lee el motor, los frenos, el tablero y las otras computadoras que contesten.", 15, "#D0DCE2", false); x.Margin = new Thickness(0, 7, 0, 12); s.Children.Add(x);
                foreach (var q in new[] { "problema|Importante", "atencion|Para atender", "ok|Bien: lo dijo el auto", "dato|Solo el número, sin opinar", "info|No se pudo leer" }) { var p = q.Split('|'); var f = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 3, 0, 3) }; bool v = p[0] == "info"; f.Children.Add(new Ellipse { Width = 9, Height = 9, Fill = v ? null : Paleta.P(Color(p[0])), Stroke = v ? Paleta.P(Color(p[0])) : null, StrokeThickness = 1.7, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 1, 10, 0) }); f.Children.Add(T(p[1], 15, Paleta.Texto, false)); s.Children.Add(f); }
                var g = Boton("Revisar el auto", null, "BtnAcc"); g.HorizontalAlignment = HorizontalAlignment.Stretch; g.HorizontalContentAlignment = HorizontalAlignment.Center; g.Height = 50; g.FontSize = 18; g.Margin = new Thickness(0, 20, 0, 9); g.Click += delegate { if (Revisar != null) Revisar(this, EventArgs.Empty); }; s.Children.Add(g);
                var z = T("La app solo lee: no cambia nada en el auto.", 14, Paleta.Mudo, false); s.Children.Add(z);
            }
            else if (datos.Modo == "leyendo")
            {
                if (elegida != null) dib = Dibujo(elegida.Bien, 280, lado ? 200 : 110);
                s.Children.Add(T(elegida == null ? "Conectando" : elegida.Nombre, 26, Paleta.Texto, true)); s.Children.Add(T(elegida == null ? "Buscando el número de chasis" : "Preguntándole a la computadora", 15.5, Paleta.Celeste, false)); s.Children.Add(new Border { Height = 10 });
                foreach (var p in datos.Pasos)
                {
                    var f = new DockPanel(); var v = T(p[1] == "listo" ? "Listo" : p[1] == "ahora" ? "Leyendo..." : p[1] == "mal" ? "No se pudo" : "Falta", 14, p[1] == "listo" ? Paleta.Verde : p[1] == "ahora" ? Paleta.Celeste : p[1] == "mal" ? Paleta.Ambar : "#96A7B1", false); DockPanel.SetDock(v, Dock.Right); f.Children.Add(v); f.Children.Add(T(p[0], 14, p[1] == "falta" ? "#96A7B1" : Paleta.Texto, false));
                    s.Children.Add(new Border { BorderBrush = Paleta.P("#1D2830"), BorderThickness = new Thickness(0, 1, 0, 0), Padding = new Thickness(0, 6, 0, 6), Child = f });
                }
            }
            else if (c != null)
            {
                dib = Dibujo(c, 0, lado ? 0 : 130); double tam = c.Titulo.Length > 34 ? 20 : c.Titulo.Length > 22 ? 23 : 27; s.Children.Add(T(c.Titulo, tam, Paleta.Texto, true)); if (c.Sub.Length > 0) s.Children.Add(T(c.Sub, 16, n == "info" ? Paleta.Mudo : col, false));
                if (c.Km != null) s.Children.Add(Barras(c.Km));
                if (c.Texto.Length > 0) { var x = T(c.Texto, 15, "#D0DCE2", false); x.Margin = new Thickness(0, 9, 0, 0); s.Children.Add(x); }
                if (c.Mecanico.Length > 0) { s.Children.Add(Raya(13)); s.Children.Add(T("Qué decirle al mecánico", 14, Paleta.Mudo, false)); var x = T(c.Mecanico, 15, "#D0DCE2", false); x.Margin = new Thickness(0, 2, 0, 0); s.Children.Add(x); }
                if (c.Ir.Length > 0) { var b = Boton(c.IrTexto, c.Ir, "BtnLink"); b.Margin = new Thickness(-6, 9, 0, 0); s.Children.Add(b); }
            }
            var foco = new Border { Background = new RadialGradientBrush { GradientStops = { new GradientStop(Paleta.C(col, n == "info" || n.Length == 0 ? 0.08 : 0.2), 0), new GradientStop(Paleta.C(col, 0), 1) } }, Child = dib };
            var grilla = new Grid(); panel.Background = Liso; panel.BorderBrush = Paleta.P(datos.Modo == "resultado" && i >= 0 && !lado ? (n == "problema" ? "#A3382F" : "#8F6720") : "#26343E"); panel.Padding = lado ? new Thickness(24, 18, 24, 18) : new Thickness(20, 16, 20, 16);
            if (lado)
            {
                foreach (var h in new[] { GridLength.Auto, new GridLength(1, GridUnitType.Star), GridLength.Auto }) grilla.RowDefinitions.Add(new RowDefinition { Height = h }); grilla.RowDefinitions[1].MaxHeight = dib == null ? 0 : 262;
                foco.Margin = new Thickness(-24, 6, -24, 12); if (dib != null) dib.MaxWidth = 290; Grid.SetRow(foco, 1); Grid.SetRow(cuerpo, 2); grilla.Children.Add(cabeza); grilla.Children.Add(foco); grilla.Children.Add(cuerpo);
            }
            else
            {
                grilla.ColumnDefinitions.Add(new ColumnDefinition { Width = dib == null ? new GridLength(0) : new GridLength(150) }); grilla.ColumnDefinitions.Add(new ColumnDefinition());
                if (dib != null) dib.MaxWidth = 140; foco.VerticalAlignment = VerticalAlignment.Top; foco.Margin = new Thickness(-8, 0, 0, 0); var d = new StackPanel { Margin = new Thickness(dib == null ? 0 : 20, 0, 0, 0) }; d.Children.Add(cabeza); d.Children.Add(cuerpo); Grid.SetColumn(d, 1); grilla.Children.Add(foco); grilla.Children.Add(d);
            }
            panel.Child = grilla;
        }

        // Los km de cada computadora, uno abajo del otro: la diferencia se ve de un vistazo
        FrameworkElement Barras(Revision rv)
        {
            var es = CultureInfo.GetCultureInfo("es-AR"); var s = new StackPanel { Margin = new Thickness(0, 9, 0, 3) }; double anotado = Kilometros.Anotados(rv.KmTablero), max = double.IsNaN(anotado) ? 0 : rv.Km.Referencia > 0 ? rv.Km.Referencia : anotado; var l = new List<object[]>();
            if (max > 0) l.Add(new object[] { "Tablero, anotado", max, Paleta.Texto });
            foreach (var k in rv.Kms)
            {
                if (k.Descartado || k.Lugar == "tablero" && !double.IsNaN(anotado) && k.Contra != "mas" && k.Contra != "menos") continue; max = Math.Max(max, k.Km); if (l.Count >= 5) continue;
                l.Add(new object[] { k.Nombre.Replace(" (ABS)", ""), k.Km, Paleta.Km(rv, k) });
            }
            foreach (var q in l)
            {
                var f = new DockPanel(); var v = T(((double)q[1]).ToString("N0", es) + " km", 15, (string)q[2], true); v.TextWrapping = TextWrapping.NoWrap; DockPanel.SetDock(v, Dock.Right); f.Children.Add(v); f.Children.Add(T((string)q[0], 15, Paleta.Texto, false)); s.Children.Add(new Border { Child = f, Margin = new Thickness(0, 6, 0, 3) });
                double p = max > 0 ? Math.Max(0.02, Math.Min(1, (double)q[1] / max)) : 0.02; var g = new Grid { Height = 9 }; g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(p, GridUnitType.Star) }); g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1 - p, GridUnitType.Star) });
                var pista = new Border { Background = Paleta.P("#1D2830"), CornerRadius = new CornerRadius(4.5) }; Grid.SetColumnSpan(pista, 2); g.Children.Add(pista); g.Children.Add(new Border { Background = Paleta.P((string)q[2]), CornerRadius = new CornerRadius(4.5) }); s.Children.Add(g);
            }
            return s;
        }

        // ---- Dónde va cada cosa --------------------------------------------------------------------------------------
        // Con la ventana angosta no entran todas: se sacan primero las que no tienen nada para mirar. Lo que dicen está igual en el informe
        static readonly string[] Salen = { "direccion", "airbag", "caja", "carroceria", "red", "tanque", "refrigeracion", "escape", "frenos", "bateria" };
        List<Carta> QueEntran(int caben)
        {
            var l = new List<Carta>(cartas); foreach (var id in Salen) { if (l.Count <= caben) break; l.RemoveAll(delegate(Carta c) { return c.T.Id == id && c.T.Cosas.Count == 0; }); } return l;
        }
        // En la hoja, con poco alto: el auto a la izquierda y las tarjetas a la derecha, en dos filas y sin líneas
        Size Apaisar(double w)
        {
            e = 0.86; lado = false; panel.Visibility = Visibility.Collapsed; foreach (var c in cartas) c.B.Visibility = Visibility.Collapsed; puestas = QueEntran(8); foreach (var c in puestas) c.B.Visibility = Visibility.Visible;
            int col = (puestas.Count + 1) / 2; double aire = 8, x0 = w * 0.37, cw = (w - x0 - aire * (col - 1)) / col, alto = (AltoMaximo - aire) / 2, dib = Math.Max(30, alto - 62); var k = Imagenes.Contorno(auto.Id).Cuerpo; double prop = k.Height * foto.Source.Height / (k.Width * foto.Source.Width), fw = Math.Min(x0 - 20, (AltoMaximo - 14) / prop), fh = fw * prop, iw = fw / k.Width, ih = fh / k.Height;
            for (int i = 0; i < puestas.Count; i++) { var c = puestas[i]; Llenar(c, dib); c.R = new Rect(x0 + i % col * (cw + aire), i / col * (alto + aire), cw, alto); c.B.Measure(new Size(cw, alto)); }
            rFoto = new Rect((x0 - 14 - fw) / 2 - k.X * iw, (AltoMaximo - fh) / 2 - k.Y * ih, iw, ih); foto.Measure(new Size(iw, ih)); piso = (AltoMaximo + fh) / 2; rayas.Measure(new Size(w, AltoMaximo)); return new Size(w, AltoMaximo);
        }
        bool Apaisado { get { return SinPanel && AltoMaximo < 370; } }
        Size Calcular(double w)
        {
            if (Apaisado) return Apaisar(w);
            lado = !SinPanel && w >= 860; double pw = lado ? Math.Max(296, Math.Min(392, w * 0.262)) : 0, sw = lado ? w - pw - 16 : w; e = Math.Max(0.6, Math.Min(1, sw / 1104)); double aire = Math.Max(6, 11 * e);
            foreach (var c in cartas) c.B.Visibility = Visibility.Collapsed; puestas = QueEntran(Math.Max(4, (int)((sw + aire) / (94 * Letra + aire)))); foreach (var c in puestas) c.B.Visibility = Visibility.Visible;
            int n = Math.Max(1, puestas.Count); double cw = Math.Min(172, (sw - aire * (n - 1)) / n), x0 = (sw - cw * n - aire * (n - 1)) / 2, dib = Math.Max(46, 84 * e), alto = 0;
            foreach (var c in puestas) { Llenar(c, dib); c.B.Measure(new Size(cw, double.PositiveInfinity)); alto = Math.Max(alto, c.B.DesiredSize.Height); } alto += 11 * e;
            // La foto: tan grande como entre, sin pasarse del alto que hay
            var k = Imagenes.Contorno(auto.Id).Cuerpo; double prop = k.Height * foto.Source.Height / (k.Width * foto.Source.Width), carriles = 26 + Math.Max(7, 11 * e) * Math.Max(3, n / 2), libre = Math.Max(170, AltoMaximo - alto - carriles - 6), fw = Math.Min(sw * 0.84, libre / prop), fh = fw * prop, total = 6 + fh + carriles + alto, todo = 0;
            if (SinPanel) panel.Visibility = Visibility.Collapsed;
            else
            {
                panel.Visibility = Visibility.Visible; ArmarPanel();
                if (lado)
                {
                    panel.Measure(new Size(pw, double.PositiveInfinity)); double pide = cabeza.DesiredSize.Height + cuerpo.DesiredSize.Height + 40 + (datos.Modo == "antes" ? 0 : 130);
                    // Si el panel es más alto, el auto crece hasta donde da la ventana. Con poco alto el panel sigue para abajo y las tarjetas quedan a la vista
                    if (pide > total) { double mas = Math.Min(Math.Min(pide, Math.Max(total, AltoMaximo)) - total, Math.Max(0, sw * 0.90 * prop - fh)); fh += mas; fw = fh / prop; total = pide <= AltoMaximo ? pide : 6 + fh + carriles + alto; }
                    todo = Math.Max(total, pide); rPanel = new Rect(sw + 16, 0, pw, todo); panel.Measure(new Size(pw, todo));
                }
                else { panel.Measure(new Size(w, double.PositiveInfinity)); rPanel = new Rect(0, total + 12, w, panel.DesiredSize.Height); }
            }
            double y0 = lado ? (total - (fh + carriles + alto)) / 2 : 6, iw = fw / k.Width, ih = fh / k.Height, arriba = lado ? total - alto : total - alto; y0 = Math.Min(y0, arriba - carriles - fh);
            rFoto = new Rect((sw - fw) / 2 - k.X * iw, y0 - k.Y * ih, iw, ih); foto.Measure(new Size(iw, ih)); piso = y0 + fh;
            for (int i = 0; i < puestas.Count; i++)
            {
                var c = puestas[i]; c.R = new Rect(x0 + i * (cw + aire), arriba, cw, alto); c.B.Measure(new Size(cw, alto)); c.Desde = c.R.X + cw / 2;
                var p = cosa != null && cosa.De == c.T && cosa.Rueda.Length > 0 ? Lugares.De(auto, c.T.Id, cosa.Rueda) : c.Lugar; c.Hasta = new Point(rFoto.X + p.X * iw, rFoto.Y + p.Y * ih);
                if (i > 0 && c.Hasta.X < puestas[i - 1].Hasta.X + 14) c.Hasta.X = puestas[i - 1].Hasta.X + 14;      // dos en el mismo lugar: una al lado de la otra
            }
            // A qué altura dobla cada una. Las que van para la derecha, la primera más arriba; las que van para la izquierda, al revés
            var der = puestas.FindAll(delegate(Carta c) { return c.Hasta.X > c.Desde + 1; }); var izq = puestas.FindAll(delegate(Carta c) { return c.Hasta.X < c.Desde - 1; }); double paso = Math.Min(Math.Max(7, 11 * e), (carriles - 26) / Math.Max(1, Math.Max(der.Count, izq.Count) - 1));
            for (int i = 0; i < der.Count; i++) der[i].Carril = arriba - 15 - paso * (der.Count - 1 - i); for (int i = 0; i < izq.Count; i++) izq[i].Carril = arriba - 15 - paso * i;
            rayas.Measure(new Size(sw, total)); return new Size(w, SinPanel ? total : lado ? Math.Max(total, todo) : rPanel.Bottom);
        }
        Size medida;
        protected override Size MeasureOverride(Size a)
        {
            double w = double.IsInfinity(a.Width) ? 1100 : a.Width; if (auto == null || w < 40) return new Size(0, 0);
            if (Math.Abs(w - hecho) > 0.5) { medida = Calcular(w); hecho = w; }
            return medida;
        }
        protected override Size ArrangeOverride(Size f)
        {
            if (auto == null) return f; foto.Arrange(rFoto); foreach (var c in cartas) c.B.Arrange(puestas.Contains(c) ? c.R : new Rect(0, 0, 0, 0)); panel.Arrange(SinPanel ? new Rect(0, 0, 0, 0) : rPanel); rayas.Arrange(new Rect(f)); rayas.InvalidateVisual(); return f;
        }
        // Mientras cambia la altura que hay en la ventana
        public void PonerAlto(double alto) { if (Math.Abs(alto - AltoMaximo) < 4) return; AltoMaximo = alto; hecho = -1; InvalidateMeasure(); InvalidateVisual(); }

        // ---- Lo que se dibuja ----------------------------------------------------------------------------------------
        List<Carta> Trazadas()
        {
            if (Imagenes.EsSimbolo(auto.Id)) return new List<Carta>();      // sin la foto de ese auto no hay un lugar para marcar
            var l = puestas.FindAll(delegate(Carta c) { return c.T != elegida && c.T.Cosas.Count > 0; }); var s = puestas.Find(delegate(Carta c) { return c.T == elegida; }); if (s != null) l.Add(s); return l;      // la elegida, arriba de todas
        }
        static List<Point> Camino(Carta c, double arriba)
        {
            double a = c.Desde, b = c.Hasta.X, v = c.Carril, d = b > a ? 1 : -1, r = Math.Min(10, Math.Abs(b - a) / 2); var l = new List<Point> { new Point(a, arriba) };
            if (Math.Abs(b - a) > 1) { Esquina(l, new Point(a, v + r), new Point(a, v), new Point(a + d * r, v)); Esquina(l, new Point(b - d * r, v), new Point(b, v), new Point(b, v - r)); }
            l.Add(c.Hasta); return l;
        }
        static void Esquina(List<Point> l, Point a, Point b, Point c) { for (int i = 0; i <= 8; i++) { double t = i / 8.0, u = 1 - t; l.Add(new Point(u * u * a.X + 2 * u * t * b.X + t * t * c.X, u * u * a.Y + 2 * u * t * b.Y + t * t * c.Y)); } }
        // El pedazo del principio, hasta esa fracción del largo
        internal static List<Point> Hasta(List<Point> l, double cuanto)
        {
            if (cuanto >= 1) return l; double total = 0, va = 0; for (int i = 1; i < l.Count; i++) total += (l[i] - l[i - 1]).Length; total *= Math.Max(0, cuanto); var r = new List<Point> { l[0] };
            for (int i = 1; i < l.Count; i++) { double t = (l[i] - l[i - 1]).Length; if (va + t >= total) { if (t > 0.01) r.Add(l[i - 1] + (l[i] - l[i - 1]) * ((total - va) / t)); break; } va += t; r.Add(l[i]); }
            return r;
        }
        internal static void Linea(DrawingContext dc, List<Point> l, string color, double alfa, double ancho)
        {
            if (l.Count < 2) return; var g = new StreamGeometry(); using (var q = g.Open()) { q.BeginFigure(l[0], false, false); for (int i = 1; i < l.Count; i++) q.LineTo(l[i], true, true); } g.Freeze();
            var p = new Pen(Paleta.P(color, alfa), ancho) { LineJoin = PenLineJoin.Round, StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round }; p.Freeze(); dc.DrawGeometry(null, p, g);
        }
        void Pintar(DrawingContext dc)
        {
            if (auto == null || puestas.Count == 0 || Apaisado) return;
            foreach (var c in Trazadas())
            {
                bool sel = c.T == elegida; string col = Color(c.T.Nivel); var l = Hasta(Camino(c, c.R.Y), sel ? Avance : 1); Linea(dc, l, "#05080B", 0.5, sel ? 7 : 6); Linea(dc, l, col, sel ? 1 : 0.62, sel ? 2.6 : 1.6);
                double r = sel ? 7.5 : 5.5; if (sel && Avance < 0.98) continue; if (sel) dc.DrawEllipse(null, new Pen(Paleta.P(col, 0.75), 1.6), c.Hasta, 14, 14); dc.DrawEllipse(Paleta.P(col), new Pen(Paleta.P("#05080B"), 2.4), c.Hasta, r, r);
            }
        }
        // Atrás de todo: la luz del piso y el brillo de la tarjeta elegida
        protected override void OnRender(DrawingContext dc)
        {
            dc.DrawRectangle(Brushes.Transparent, null, new Rect(RenderSize)); if (auto == null || puestas.Count == 0) return;
            var k = Imagenes.Contorno(auto.Id).Cuerpo; double fw = k.Width * rFoto.Width, fh = k.Height * rFoto.Height, cx = rFoto.X + (k.X + k.Width / 2) * rFoto.Width;
            Mancha(dc, new Point(cx, piso - fh * 0.13), fw * 0.56, fh * 0.27, "#5B7383", 0.62, "#33444F", 0.36); Mancha(dc, new Point(cx - fw * 0.01, piso - fh * 0.075), fw * 0.46, fh * 0.09, "#000000", 0.85, "#000000", 0.55);
            foreach (var c in puestas) if (c.T == elegida) for (int i = 4; i > 0; i--) { var r = c.R; r.Inflate(i * 2.4, i * 2.4); dc.DrawRoundedRectangle(Paleta.P(Color(c.T.Nivel), 0.055), null, r, 12 + i * 2, 12 + i * 2); }
        }
        static void Mancha(DrawingContext dc, Point c, double rx, double ry, string a, double fa, string b, double fb)
        {
            var g = new RadialGradientBrush { GradientStops = { new GradientStop(Paleta.C(a, fa), 0), new GradientStop(Paleta.C(b, fb), 0.55), new GradientStop(Paleta.C(b, 0), 1) } }; g.Freeze(); dc.DrawEllipse(g, null, c, rx, ry);
        }

        // Tocar el punto del auto es lo mismo que tocar la tarjeta
        Carta EnPunto(Point p) { return datos.Modo != "resultado" ? null : Trazadas().Find(delegate(Carta c) { return (c.Hasta - p).Length < 17; }); }
        protected override void OnMouseMove(MouseEventArgs a) { base.OnMouseMove(a); Cursor = EnPunto(a.GetPosition(this)) != null ? Cursors.Hand : null; }
        protected override void OnMouseLeftButtonUp(MouseButtonEventArgs a) { base.OnMouseLeftButtonUp(a); var c = EnPunto(a.GetPosition(this)); if (c == null) return; Elegir(c.T.Id); a.Handled = true; }
    }
}

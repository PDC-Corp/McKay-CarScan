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
        // La letra de la app (la pone la ventana al abrir); si falta el archivo, la de Windows
        public static FontFamily Letra = new FontFamily("Segoe UI"), Titulo = new FontFamily("Segoe UI");
        static readonly Dictionary<string, SolidColorBrush> pinceles = new Dictionary<string, SolidColorBrush>();
        static readonly Dictionary<string, Color> colores = new Dictionary<string, Color>();
        public static Color C(string hex) { Color c; if (!colores.TryGetValue(hex, out c)) colores[hex] = c = (Color)ColorConverter.ConvertFromString(hex); return c; }
        public static Color C(string hex, double alfa) { var c = C(hex); c.A = (byte)Math.Round(255 * Math.Max(0, Math.Min(1, alfa))); return c; }
        public static SolidColorBrush P(string hex) { return P(hex, 1); }
        public static SolidColorBrush P(string hex, double alfa)
        {
            string k = hex + "|" + alfa.ToString(CultureInfo.InvariantCulture); SolidColorBrush b;
            if (!pinceles.TryGetValue(k, out b)) { b = new SolidColorBrush(C(hex, alfa)); b.Freeze(); pinceles[k] = b; }
            return b;
        }
        public const string Linea = "#8FB3C2", Azul = "#8FD6F2", Texto = "#E6EFF3", Texto2 = "#C4D2D9", Mudo = "#9FB0BA", Suave = "#728590", Tarjeta = "#0E161C", Fondo = "#05080B", Pista = "#17222A", Raya = "#1D2830";
        public const string Verde = "#39D3A2", Ambar = "#FFB037", Rojo = "#FF4E42", Celeste = "#2BC8FF";
        // Las barras de los km: verde solo si hubo otra computadora con qué comparar y coincidió. El tablero solo no se confirma a sí mismo
        public static string Km(Revision rv, KmLeido k)
        {
            return k.Dudoso ? Suave : k.Contra == "mas" ? rv.Km.Nivel == "problema" ? Rojo : Ambar : k.Contra == "menos" ? Ambar : k.Contra == "igual" && rv.Km.Resultado == "coincide" && k.Lugar != "tablero" && k.Lugar != "red" ? Verde : Texto;
        }
        public static string Nivel(string n) { return n == "problema" ? Rojo : n == "atencion" ? Ambar : n == "ok" ? Verde : n == "leido" || n == "leyendo" ? Celeste : n == "dato" ? Texto : Suave; }
        // Un texto para dibujar a mano
        public static FormattedText T(string s, double tam, string col, bool fuerte)
        {
#pragma warning disable 618
            return new FormattedText(s, CultureInfo.GetCultureInfo("es-AR"), FlowDirection.LeftToRight, new Typeface(Letra, FontStyles.Normal, fuerte ? FontWeights.SemiBold : FontWeights.Normal, FontStretches.Normal), tam, P(col));
#pragma warning restore 618
        }
    }

    // Una tarjeta de la pantalla «Piezas», con su miniatura ya pintada (g apagada, v bien, a revisar, r falla)
    public class CartaPieza : System.ComponentModel.INotifyPropertyChanged
    {
        public event System.ComponentModel.PropertyChangedEventHandler PropertyChanged; bool elegida;
        public bool Elegida { get { return elegida; } set { if (elegida == value) return; elegida = value; if (PropertyChanged != null) PropertyChanged(this, new System.ComponentModel.PropertyChangedEventArgs("Elegida")); } }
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
                if (!fotos.TryGetValue(k, out f)) fotos[k] = f = Estudio.Pieza(System.IO.Path.Combine(Piezas.Carpeta, "mini", k + ".jpg"), null, false);
                return f;
            }
        }
    }

    public static class Dibujos
    {
        static TextBlock T(string s, double tam, string color, bool negrita)
        {
            return new TextBlock { Text = s, FontSize = tam, Foreground = Paleta.P(color), FontWeight = negrita ? FontWeights.SemiBold : FontWeights.Normal, FontFamily = Paleta.Letra };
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
                relleno = Paleta.P(cara == "techo" ? (tapa ? "#22323B" : "#1C2A32") : cara == "lado" ? (tapa ? "#17232A" : "#121C22") : (tapa ? "#1D2B33" : "#18242B"));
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
                case "trasera": relleno = Paleta.P(Paleta.Rojo, 0.8); break;
                case "rueda-lejos": borde = Paleta.P(AZ, 0.35); grosor = 1.1; break;
                case "rueda": relleno = Paleta.P(Paleta.Fondo); borde = Paleta.P(LI); grosor = 1.6; break;
                case "llanta": borde = Paleta.P(AZ, 0.7); break;
                case "caño": borde = Paleta.P(AZ, 0.45); grosor = 2.2; break;
                case "red": borde = Paleta.P(AZ, 0.35); guiones = new DoubleCollection { 3, 3 }; break;
                case "polea": relleno = Paleta.P("#121C22"); borde = Paleta.P(LI, 0.85); grosor = 1.2; break;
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

        // Auto con imagen: cada zona con dato lleva su cartel al costado (ver Vista.cs)
        static Vista AutoConZonas(AutoImagen im, IList<ZonaAuto> zonas, double letra)
        {
            var v = AutoPorDentro.Nueva(im, false); if (v == null) return null;
            v.Letra = letra; v.Poner(Imagenes.Dentro(im.Id) ?? Imagenes.Foto(im.Id), new Rect(0, 0, 1, 1), "");
            if (zonas != null) foreach (var z in zonas) { Point q; if (z.Nivel == "info" || !im.Puntos.TryGetValue(z.Id, out q)) continue; v.Rotular(q, z.Nombre, z.Detalle ?? "", Paleta.Nivel(z.Nivel), z.Nivel == "problema" || z.Nivel == "atencion", z.Detalle, false); }
            return v;
        }

        public static FrameworkElement Auto(string tipo, IList<ZonaAuto> zonas) { return Auto(tipo, zonas, 1); }
        public static FrameworkElement Auto(string tipo, IList<ZonaAuto> zonas, double letra)
        {
            var im = Imagenes.Buscar(tipo);
            if (im != null)
            {
                var con = AutoConZonas(im, zonas, letra); if (con != null) return con;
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
        class Capa { public string Parte, Color; public double X, Y, W, H, Ax, Ay, Px, Py; }      // A: dónde va el número; P: el punto de la parte donde apoya su guía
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
                else if (t.Length >= 8) l.Capas.Add(new Capa { Parte = t[0], Color = t[1], X = double.Parse(t[2], ci), Y = double.Parse(t[3], ci), W = double.Parse(t[4], ci), H = double.Parse(t[5], ci), Ax = double.Parse(t[6], ci), Ay = double.Parse(t[7], ci), Px = double.Parse(t[t.Length > 9 ? 8 : 6], ci), Py = double.Parse(t[t.Length > 9 ? 9 : 7], ci) });
            }
            laminas[id] = l;
            return l;
        }

        // Las partes que se prendieron de verdad (para las pruebas): "cil2:a"
        public static readonly List<string> Prendidas = new List<string>();

        static string ColorDe(string nivel) { return nivel == "problema" ? "r" : nivel == "atencion" ? "a" : "v"; }
        // Los recortes de las partes con color. Primero lo verde y después lo que falla, para que nada lo tape
        static List<Recorte> Prender(string imagen, Lamina l, List<ParteVista> partes, List<string> cuales)
        {
            var r = new List<Recorte>();
            if (partes != null) foreach (bool falla in new[] { false, true })
                foreach (var k in l.Capas)
                {
                    var p = partes.Find(delegate(ParteVista x) { return x.Id == k.Parte; });
                    if (p == null || p.Nivel.Length == 0 || p.Falla != falla || k.Color != ColorDe(p.Nivel)) continue;
                    r.Add(new Recorte { Archivo = System.IO.Path.Combine(Piezas.Carpeta, imagen + "-" + k.Parte + "-" + k.Color + ".png"), X = k.X, Y = k.Y, W = k.W, H = k.H });
                    if (cuales != null) cuales.Add(k.Parte + ":" + k.Color);
                }
            return r;
        }

        // Una pieza sin nada prendido, con todo su brillo
        public static BitmapSource PiezaEntera(string imagen) { return LeerLamina(imagen) == null ? null : Estudio.Pieza(System.IO.Path.Combine(Piezas.Carpeta, imagen + ".jpg"), null, false); }

        // La pieza lista para apoyar sobre el negro. parte: dónde está lo que se prendió (en fracción de la imagen); sin nada prendido, la pieza va apagada
        public static BitmapSource PiezaConLuz(string imagen, List<ParteVista> partes, out Point? parte)
        {
            parte = null; var l = LeerLamina(imagen); if (l == null) return null;
            var r = Prender(imagen, l, partes, null); Capa elegida = null;
            if (partes != null) foreach (bool falla in new[] { true, false }) foreach (var k in l.Capas)
            {
                var p = partes.Find(delegate(ParteVista x) { return x.Id == k.Parte; });
                if (elegida == null && k.Color == "a" && p != null && p.Nivel.Length > 0 && p.Falla == falla) elegida = k;
            }
            if (elegida != null) { string col = ColorDe(partes.Find(delegate(ParteVista x) { return x.Id == elegida.Parte; }).Nivel); var c = l.Capas.Find(delegate(Capa x) { return x.Parte == elegida.Parte && x.Color == col; }) ?? elegida; parte = new Point(c.Px, c.Py); }
            return Estudio.Pieza(System.IO.Path.Combine(Piezas.Carpeta, imagen + ".jpg"), r, r.Count == 0);
        }

        static readonly Dictionary<string, Contorno> contornos = new Dictionary<string, Contorno>();
        public static FrameworkElement Pieza(PiezaVista v) { return Pieza(v, 1); }
        public static FrameworkElement Pieza(PiezaVista v, double letra)
        {
            Prendidas.Clear();
            var l = v.HayImagen ? LeerLamina(v.Imagen) : null;
            if (l == null) return null;
            var s = Estudio.Pieza(System.IO.Path.Combine(Piezas.Carpeta, v.Imagen + ".jpg"), Prender(v.Imagen, l, v.Partes, Prendidas), false); if (s == null) return null;
            Contorno c; if (!contornos.TryGetValue(v.Imagen, out c)) contornos[v.Imagen] = c = Estudio.Medir(s, 26);
            var vista = new Vista(l.W, l.H, c) { Letra = letra, AnchoCartel = 150, Angosto = 430, Aire = 0.03, Tag = v.Imagen };
            vista.Poner(s, new Rect(0, 0, 1, 1), "");
            if (v.EnPantalla.Length > 0 && !l.Pantalla.IsEmpty) vista.Poner(EnPantalla(v.EnPantalla, l.Pantalla), new Rect(l.Pantalla.X / l.W, l.Pantalla.Y / l.H, l.Pantalla.Width / l.W, l.Pantalla.Height / l.H), "");
            var hechas = new List<string>();
            foreach (var k in l.Capas)
            {
                var p = v.Partes.Find(delegate(ParteVista x) { return x.Id == k.Parte; });
                if (k.Color != "a" || p == null || hechas.Contains(p.Id)) continue;
                hechas.Add(p.Id); var suya = l.Capas.Find(delegate(Capa x) { return x.Parte == k.Parte && x.Color == ColorDe(p.Nivel); }) ?? k; var a = p.Corto.Length > 0 ? new Point(k.Ax, k.Ay) : new Point(suya.Px, suya.Py); string col = Paleta.Nivel(p.Nivel);
                if (p.Falla) vista.Resplandor(a, Math.Max(0.16, Math.Max(k.W / l.W, k.H / l.H) * 0.75), col);
                if (p.Corto.Length > 0) vista.Marca(a, col, p.Corto, p.Falla);
                if (v.Partes.Count == 1) continue;      // una sola parte: ya lo dice el título
                if (p.Falla) vista.Rotular(a, p.Nombre.Split(new[] { " (" }, StringSplitOptions.None)[0], v.Ejemplo ? "" : p.Nivel == "problema" ? "Con falla" : "Para revisar", col, true, p.Nombre, false);
                else if (p.Nivel == "ok" && p.Corto.Length == 0 && v.Partes.Count <= 5) vista.Rotular(a, p.Nombre.Split(new[] { " (" }, StringSplitOptions.None)[0], "Bien", col, false, p.Nombre, false);
            }
            return vista;
        }

        // Los km escritos en la pantallita del tablero
        static ImageSource EnPantalla(string km, Rect r)
        {
            var v = new DrawingVisual(); var a = Paleta.T(km, km.Length > 7 ? 23 : 27, "#EAF3F8", true); var b = Paleta.T("km", 17, "#A9C3D0", false);
            using (var dc = v.RenderOpen()) { dc.PushTransform(new ScaleTransform(2, 2)); double y = (r.Height - a.Height - b.Height) / 2; dc.DrawText(a, new Point((r.Width - a.Width) / 2, y)); dc.DrawText(b, new Point((r.Width - b.Width) / 2, y + a.Height)); }
            var t = new RenderTargetBitmap((int)(r.Width * 2), (int)(r.Height * 2), 96, 96, PixelFormats.Pbgra32); t.Render(v); t.Freeze(); return t;
        }

        // Cuántas fallas de encendido contó el auto en cada cilindro
        public static FrameworkElement BarrasCilindros(int cilindros, IDictionary<int, double> fallas, IDictionary<int, string> niveles)
        {
            const double alto = 46, paso = 52;
            var c = new Canvas { Width = paso * cilindros - 24, Height = alto + 44 }; double tope = 30; foreach (var q in fallas.Values) tope = Math.Max(tope, q);      // la escala no opina: es para comparar un cilindro con otro
            for (int cil = 1; cil <= cilindros; cil++)
            {
                double v; bool hay = fallas.TryGetValue(cil, out v);
                string nivel; if (!niveles.TryGetValue(cil, out nivel)) nivel = "info";      // el auto no lo informa: no se pinta de verde
                string hex = Paleta.Nivel(nivel);
                double x = paso * (cil - 1) + 14, lleno = Math.Max(3, alto * v / tope);
                En(c, new Rectangle { Width = 24, Height = alto, Fill = Paleta.P(Paleta.Pista), RadiusX = 4, RadiusY = 4, ToolTip = hay ? string.Format("Cilindro {0}: {1:N0} fallas de encendido", cil, v) : "Cilindro " + cil + ": sin dato" }, x - 12, 20);
                if (hay) En(c, new Rectangle { Width = 24, Height = lleno, Fill = Paleta.P(hex), RadiusX = 4, RadiusY = 4 }, x - 12, 20 + alto - lleno);
                var tv = T(hay ? v.ToString("N0") : "–", 13, hex, true); tv.Width = 50; tv.TextAlignment = TextAlignment.Center; En(c, tv, x - 25, 0);
                var tc = T("Cil " + cil, 12, Paleta.Texto2, true); tc.Width = 50; tc.TextAlignment = TextAlignment.Center; En(c, tc, x - 25, 20 + alto + 4);
            }
            return c;
        }

        // ---------------------------------------------------------------- Temperatura y batería ----
        // El número en blanco, y abajo con qué se compara y de quién es ese valor. Amarillo solo si se sale de un rango publicado
        public static FrameworkElement Tablero(IList<Luz> luces)
        {
            var wp = new System.Windows.Controls.Primitives.UniformGrid { Rows = 1 };
            foreach (var l in luces)
            {
                string col = l.Nivel == "atencion" ? Paleta.Ambar : Paleta.Texto;
                var sp = new StackPanel { Margin = new Thickness(0, 0, 18, 0) };
                var n = T(l.Nombre, 13.5, Paleta.Mudo, false); n.TextWrapping = TextWrapping.Wrap; sp.Children.Add(n);
                var fila = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 3, 0, 1) };
                var est = T(l.Valor, 23, col, true); est.FontFamily = Paleta.Titulo; fila.Children.Add(est);
                if (l.Estado.Length > 0) { var q = T(l.Estado, 13.5, l.Nivel == "atencion" ? Paleta.Ambar : Paleta.Texto2, true); q.VerticalAlignment = VerticalAlignment.Center; q.Margin = new Thickness(9, 2, 0, 0); fila.Children.Add(q); }
                sp.Children.Add(new Viewbox { Child = fila, StretchDirection = StretchDirection.DownOnly, HorizontalAlignment = HorizontalAlignment.Left });      // con poco lugar se achica, no se corta
                if (l.Fuente.Length > 0) { var f = T(l.Fuente, 13, Paleta.Mudo, false); f.TextWrapping = TextWrapping.Wrap; f.Margin = new Thickness(0, 3, 0, 0); sp.Children.Add(f); }
                wp.Children.Add(sp);
            }
            return wp;
        }

        // ---------------------------------------------------------------- Km por computadora ----
        // Una barra por lugar y una línea donde está el tablero: de un vistazo se ve cuál se sale
        // Toda la vida del auto en una línea: de cero a los km de hoy, con la marca donde se borraron las fallas y el tramo con la luz prendida. null: el auto no guarda ninguno de los dos datos
        public static FrameworkElement LineaKm(Revision rv)
        {
            double hoy = rv.Km == null ? double.NaN : rv.Km.Referencia, borrado = Reporte.BorradoEn(rv), luz = Reporte.LuzDesde(rv); if (double.IsNaN(borrado) && double.IsNaN(luz)) return null;
            var ci = CultureInfo.GetCultureInfo("es-AR"); var sp = new StackPanel(); var g = new Grid { Height = 22 }; sp.Children.Add(g);
            Func<double, double, UIElement, Grid> poner = delegate(double de, double a, UIElement x)
            {
                var c = new Grid(); foreach (double w in new[] { de, a - de, 1 - a }) c.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Max(0.0001, w), GridUnitType.Star) }); Grid.SetColumn(x, 1); c.Children.Add(x); g.Children.Add(c); return c;
            };
            g.Children.Add(new Border { Height = 7, CornerRadius = new CornerRadius(3.5), VerticalAlignment = VerticalAlignment.Center, Background = Paleta.P(Paleta.Linea, 0.55) });
            if (!double.IsNaN(luz)) poner(Math.Min(luz / hoy, 0.985), 1, new Border { Height = 7, MinWidth = 7, CornerRadius = new CornerRadius(3.5), VerticalAlignment = VerticalAlignment.Center, Background = Paleta.P(Paleta.Rojo) });
            bool cerca = rv.BorradoHace.Length > 0; if (!double.IsNaN(borrado)) poner(0, Math.Max(0.006, Math.Min(0.994, borrado / hoy)), new Border { Width = 3, HorizontalAlignment = HorizontalAlignment.Right, Background = Paleta.P(cerca ? Paleta.Ambar : Paleta.Texto), CornerRadius = new CornerRadius(1.5) });
            var pie = new DockPanel { Margin = new Thickness(0, 3, 0, 0) }; var der = T(hoy.ToString("N0", ci) + " km, hoy", 13.5, Paleta.Texto2, false); DockPanel.SetDock(der, Dock.Right); pie.Children.Add(der); pie.Children.Add(T("0 km", 13.5, Paleta.Suave, false)); sp.Children.Add(pie);
            if (!double.IsNaN(luz)) sp.Children.Add(Clave(Paleta.Rojo, "Con la luz de falla prendida desde cerca de los " + luz.ToString("N0", ci) + " km"));
            return sp;
        }
        static UIElement Clave(string color, string texto)
        {
            var d = new DockPanel { Margin = new Thickness(0, 5, 0, 0) }; d.Children.Add(new Border { Width = 14, Height = 5, CornerRadius = new CornerRadius(2.5), Background = Paleta.P(color), VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 8, 9, 0) }); var t = T(texto, 14, Paleta.Texto2, false); t.TextWrapping = TextWrapping.Wrap; d.Children.Add(t); return d;
        }

        // Lo que midió el auto adentro de su propio límite: la raya blanca es lo que dio, y la barra entera, hasta dónde lo deja llegar el auto
        public static FrameworkElement EnSuLimite(double parte, bool pasa)
        {
            if (double.IsNaN(parte)) return null; double p = Math.Max(0.008, Math.Min(0.992, parte)); var g = new Grid { Height = 14 }; g.Children.Add(new Border { Height = 6, CornerRadius = new CornerRadius(3), VerticalAlignment = VerticalAlignment.Center, Background = Paleta.P(Paleta.Raya) });
            var c = new Grid(); c.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(p, GridUnitType.Star) }); c.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1 - p, GridUnitType.Star) });
            c.Children.Add(new Border { Height = 6, CornerRadius = new CornerRadius(3), VerticalAlignment = VerticalAlignment.Center, Background = Paleta.P(pasa ? Paleta.Linea : Paleta.Ambar, 0.6) }); c.Children.Add(new Border { Width = 3, CornerRadius = new CornerRadius(1.5), HorizontalAlignment = HorizontalAlignment.Right, Background = Paleta.P(pasa ? Paleta.Texto : Paleta.Ambar) }); g.Children.Add(c); return g;
        }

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
            if (!double.IsNaN(anotado)) Barra(g, f++, "Tablero (lo que anotaste)", rv.Km.Referencia, max, rv.Km.Referencia, Paleta.Texto, "", ci);
            foreach (var k in filas)
            {
                string col = Paleta.Km(rv, k); double dif = Math.Abs(k.Km - rv.Km.Referencia);
                string nota = k.Dudoso ? "Dijo otra cosa cada vez" : k.Contra == "mas" ? "Tiene más km que el tablero" : k.Contra == "menos" ? "Tiene menos km" : k.Contra == "antes" ? "Es de antes: no confirma los de hoy" : k.Contra == "casi" ? dif.ToString("N0", ci) + " km de diferencia" : k.Millas ? k.Nota : "";
                Barra(g, f++, k.Nombre, k.Km, max, rv.Km.Referencia, col, nota, ci);
            }
            return g;
        }

        static void Barra(Grid g, int fila, string nombre, double km, double max, double refe, string col, string nota, CultureInfo ci)
        {
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            var sp = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 7, 12, 7) };
            var tn = T(nombre, 14.5, Paleta.Texto, true); tn.TextWrapping = TextWrapping.Wrap; sp.Children.Add(tn);
            if (nota.Length > 0) { var tt = T(nota, 12.5, col, false); tt.TextWrapping = TextWrapping.Wrap; sp.Children.Add(tt); }
            Grid.SetRow(sp, fila); g.Children.Add(sp);
            var barra = new Grid { Height = 7, VerticalAlignment = VerticalAlignment.Center };
            double p = Math.Max(0.01, Math.Min(1, km / max * 0.97));
            barra.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(p, GridUnitType.Star) }); barra.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1 - p, GridUnitType.Star) });
            var fondo = new Border { Background = Paleta.P(Paleta.Pista), CornerRadius = new CornerRadius(3.5) }; Grid.SetColumnSpan(fondo, 2); barra.Children.Add(fondo);
            barra.Children.Add(new Border { Background = Paleta.P(col), CornerRadius = new CornerRadius(3.5) });
            Grid.SetRow(barra, fila); Grid.SetColumn(barra, 1); g.Children.Add(barra);
            if (!double.IsNaN(refe))
            {
                double q = Math.Max(0.01, Math.Min(0.99, refe / max * 0.97));
                var linea = new Grid(); linea.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(q, GridUnitType.Star) }); linea.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1 - q, GridUnitType.Star) });
                linea.Children.Add(new Border { Width = 2, Background = Paleta.P(Paleta.Texto, 0.85), HorizontalAlignment = HorizontalAlignment.Right, ToolTip = "Lo que marca el tablero" });
                Grid.SetRow(linea, fila); Grid.SetColumn(linea, 1); g.Children.Add(linea);
            }
            var tk = T(km.ToString("N0", ci) + " km", 15, col == Paleta.Linea || col == Paleta.Verde ? Paleta.Texto : col, true); tk.HorizontalAlignment = HorizontalAlignment.Right; tk.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetRow(tk, fila); Grid.SetColumn(tk, 2); g.Children.Add(tk);
        }

        // ---------------------------------------------------------------- Mezcla ----
        // Barra centrada: a la izquierda la computadora saca combustible (rica), a la derecha agrega (pobre)
        public static FrameworkElement Mezcla(double porcentaje, string porque)
        {
            // Sin dato no hay barra: se dice por qué
            if (double.IsNaN(porcentaje)) { var s = T(porque.Length > 0 ? porque + "." : "El auto no lo informó.", 14.5, Paleta.Texto2, true); s.TextWrapping = TextWrapping.Wrap; s.VerticalAlignment = VerticalAlignment.Top; return s; }
            return new ReglaMezcla(porcentaje);
        }
    }

    // Cuánto corrige la mezcla: a la izquierda saca nafta, a la derecha agrega. La parte clara es el rango que da General Motors
    public class ReglaMezcla : FrameworkElement
    {
        readonly double v;
        public ReglaMezcla(double porcentaje) { v = porcentaje; Height = 78; SnapsToDevicePixels = true; ToolTip = "Lo que corrige la computadora del motor"; }
        protected override void OnRender(DrawingContext dc)
        {
            double w = ActualWidth, y = 38, alto = 7; if (w < 80) return;
            Func<double, double> X = delegate(double p) { return w / 2 + Math.Max(-30, Math.Min(30, p)) / 30 * w / 2; };
            dc.DrawRoundedRectangle(Paleta.P(Paleta.Pista), null, new Rect(0, y, w, alto), alto / 2, alto / 2);
            double a1 = X(-Limites.Mezcla), a2 = X(Limites.Mezcla); dc.DrawRectangle(Paleta.P(Paleta.Texto2, 0.5), null, new Rect(a1, y, a2 - a1, alto));
            dc.DrawLine(new Pen(Paleta.P(Paleta.Texto2, 0.6), 1), new Point(w / 2, y - 4), new Point(w / 2, y + alto + 4));
            double x = Math.Max(4, Math.Min(w - 4, X(v)));
            dc.DrawRoundedRectangle(Paleta.P(Paleta.Texto), new Pen(Paleta.P(Paleta.Fondo), 2), new Rect(x - 4, y - 6, 8, alto + 12), 4, 4);
            var n = Paleta.T(v.ToString("+0;-0;0", CultureInfo.InvariantCulture) + " %", 16, Math.Abs(v) > Limites.Mezcla ? Paleta.Ambar : Paleta.Texto, true); dc.DrawText(n, new Point(Math.Max(0, Math.Min(w - n.Width, x - n.Width / 2)), 4));
            var a = Paleta.T("Saca nafta", 13, Paleta.Mudo, false); var b = Paleta.T("Agrega nafta", 13, Paleta.Mudo, false); dc.DrawText(a, new Point(0, y + alto + 9)); dc.DrawText(b, new Point(w - b.Width, y + alto + 9));
            var m = Paleta.T("Rango de GM: 10 %", 13, Paleta.Texto2, false); if (w > a.Width + b.Width + m.Width + 24) dc.DrawText(m, new Point((w - m.Width) / 2, y + alto + 9));
        }
    }

    // Un dato durante un minuto. Solo la línea y sus números: no lleva colores de bien o mal, porque no hay con qué compararlo
    public class GraficoMinuto : FrameworkElement
    {
        readonly SerieMinuto s; readonly double dura;
        public GraficoMinuto(SerieMinuto s, double dura) { this.s = s; this.dura = Math.Max(1, dura); Height = 92; SnapsToDevicePixels = true; ToolTip = s.Nombre + ", durante un minuto"; }
        // La escala no se achica de más: si no, un motor parejo parecería que tiembla
        public static double[] Escala(SerieMinuto s)
        {
            double piso = s.Id == "rpm" ? 400 : s.Id == "temp" ? 20 : 20, a = s.Min, b = s.Max; if (s.Id == "mezcla") { a = Math.Min(a, -10); b = Math.Max(b, 10); } double falta = piso - (b - a); if (falta > 0) { a -= falta / 2; b += falta / 2; } else { double m = (b - a) * 0.08; a -= m; b += m; }
            if (s.Id != "mezcla" && s.Id != "temp" && a < 0) { b -= a; a = 0; } return new[] { a, b };
        }
        protected override void OnRender(DrawingContext dc)
        {
            double w = ActualWidth, h = Height - 18; if (w < 60 || s.Puntos.Count < 2) return; var e = Escala(s); Func<double, double> Y = delegate(double v) { return 3 + (h - 6) * (1 - (v - e[0]) / (e[1] - e[0])); };
            dc.DrawRoundedRectangle(Paleta.P(Paleta.Linea, 0.28), null, new Rect(0, 0, w, h), 6, 6);
            if (s.Id == "mezcla") dc.DrawLine(new Pen(Paleta.P(Paleta.Mudo, 0.6), 1), new Point(0, Y(0)), new Point(w, Y(0)));
            var g = new StreamGeometry(); using (var c = g.Open()) for (int i = 0; i < s.Puntos.Count; i++) { var p = new Point(Math.Max(0, Math.Min(w, s.Puntos[i].Key / dura * w)), Y(s.Puntos[i].Value)); if (i == 0) c.BeginFigure(p, false, false); else c.LineTo(p, true, true); } g.Freeze();
            dc.DrawGeometry(null, new Pen(Paleta.P(Paleta.Texto), 1.8) { LineJoin = PenLineJoin.Round }, g);
            var a = Paleta.T("0 s", 12.5, Paleta.Mudo, false); var b = Paleta.T(dura.ToString("0", CultureInfo.InvariantCulture) + " s", 12.5, Paleta.Mudo, false); dc.DrawText(a, new Point(0, h + 2)); dc.DrawText(b, new Point(w - b.Width, h + 2));
        }
    }

    // ---------------------------------------------------------------- Dato en vivo ----
    // La línea de los últimos dos minutos, con el rango de referencia pintado atrás, si lo hay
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
            y = new List<double>(valores); desde = e.Desde; hasta = e.Hasta;
            // Con un rango, el gráfico se acerca a él: así se ve si la línea está adentro o se sale
            if (!double.IsNaN(desde) && !double.IsNaN(hasta) && hasta > desde) { double r = (hasta - desde) * 0.75; min = Math.Max(min, desde - r); max = Math.Min(max, hasta + r); }
            foreach (var v in y) { if (v < min) min = v; if (v > max) max = v; }
            this.min = min; this.max = max <= min ? min + 1 : max;
            color = e.Nivel == "atencion" ? Paleta.Ambar : e.Nivel == "dato" ? Paleta.Texto : Paleta.Texto2;
            InvalidateVisual();
        }

        static FormattedText F(string s, double tam, string col) { return Paleta.T(s, tam, col, false); }
        static string N(double v) { return v.ToString(Math.Abs(v) >= 100 ? "N0" : "0.#", ci); }

        protected override void OnRender(DrawingContext dc)
        {
            double der = 44, w = ActualWidth - der, h = ActualHeight;
            if (w < 40 || h < 20) return;
            dc.PushClip(new RectangleGeometry(new Rect(0, 0, w, h)));
            Func<double, double> Y = delegate(double v) { return h - 6 - (h - 12) * (v - min) / (max - min); };
            if (!double.IsNaN(desde) && !double.IsNaN(hasta))
            {
                double a = Y(Math.Min(hasta, max)), b = Y(Math.Max(desde, min));
                if (b > a) dc.DrawRectangle(Paleta.P(Paleta.Texto2, 0.13), null, new Rect(0, a, w, b - a));
                var p = new Pen(Paleta.P(Paleta.Texto2, 0.45), 1) { DashStyle = new DashStyle(new double[] { 4, 4 }, 0) };
                if (hasta < max) dc.DrawLine(p, new Point(0, a), new Point(w, a));
                if (desde > min) dc.DrawLine(p, new Point(0, b), new Point(w, b));
            }
            if (y.Count >= 2)
            {
                var g = new StreamGeometry();
                using (var c = g.Open())
                    for (int i = 0; i < y.Count; i++) { var q = new Point(4 + (w - 12) * i / (y.Count - 1), Y(y[i])); if (i == 0) { c.BeginFigure(new Point(0, q.Y), false, false); if (q.X > 0) c.LineTo(q, true, true); } else c.LineTo(q, true, true); }
                g.Freeze();
                dc.DrawGeometry(null, new Pen(Paleta.P(color), 2) { LineJoin = PenLineJoin.Round }, g);
                var u = new Point(w - 9, Y(y[y.Count - 1])); dc.DrawEllipse(Paleta.P(color, 0.25), null, u, 8, 8); dc.DrawEllipse(Paleta.P(color), null, u, 3.8, 3.8);
            }
            dc.Pop();
            if (y.Count == 0) return;      // todavía sin datos: no se escriben números que no son nada
            // al costado: los límites del rango; si no hay, los del gráfico
            bool hay = !double.IsNaN(desde) && !double.IsNaN(hasta);
            var arriba = F(N(hay ? hasta : max), 12.5, hay ? Paleta.Texto2 : Paleta.Mudo); var abajo = F(N(hay ? desde : min), 12.5, hay ? Paleta.Texto2 : Paleta.Mudo);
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
        public GraficoArranque() { Height = 250; SnapsToDevicePixels = true; }
        public int Puntos { get { return p.Count; } }

        public void Poner(PruebaBateria b)
        {
            p = new List<double[]>();
            if (b != null) lock (b.Puntos) p.AddRange(b.Puntos);
            desde = b == null ? double.NaN : b.Desde; hasta = b == null ? double.NaN : b.Hasta;
            color = b == null || b.Nivel == "info" ? Paleta.Texto2 : Paleta.Nivel(b.Nivel);
            // Lo que importa es el momento del arranque: se muestra desde un ratito antes
            if (!double.IsNaN(desde)) { double d = desde - 1.5; p.RemoveAll(delegate(double[] x) { return x[0] < d; }); }
            else if (p.Count > 0) { double u = p[p.Count - 1][0] - 12; p.RemoveAll(delegate(double[] x) { return x[0] < u; }); }
            InvalidateVisual();
        }

        static FormattedText F(string s, double tam, string col) { return Paleta.T(s, tam, col, false); }

        protected override void OnRender(DrawingContext dc)
        {
            double izq = 40, w = ActualWidth - izq, h = ActualHeight - 22;
            if (w < 60 || h < 40) return;
            double min = 8, max = 15;
            foreach (var x in p) { if (x[1] < min) min = Math.Floor(x[1]); if (x[1] > max) max = Math.Ceiling(x[1]); }
            double t0 = p.Count > 0 ? p[0][0] : 0, t1 = p.Count > 1 ? Math.Max(p[p.Count - 1][0], t0 + 3) : t0 + 3;
            Func<double, double> Y = delegate(double v) { return h - 4 - (h - 8) * (v - min) / (max - min); };
            Func<double, double> X = delegate(double t) { return izq + 6 + (w - 16) * (t - t0) / (t1 - t0); };
            for (double v = Math.Ceiling(min); v <= max; v += 2)
            {
                dc.DrawLine(new Pen(Paleta.P(Paleta.Raya), 1), new Point(izq, Y(v)), new Point(izq + w, Y(v)));
                var n = F(v.ToString("0", ci) + " V", 12, Paleta.Mudo); dc.DrawText(n, new Point(izq - 8 - n.Width, Math.Max(0, Math.Min(h - 14, Y(v) - 8))));
            }
            if (!double.IsNaN(desde) && !double.IsNaN(hasta))
            {
                double a = X(Math.Max(t0, desde)), b = Math.Max(a + 3, X(hasta));
                dc.DrawRectangle(Paleta.P(color, 0.14), null, new Rect(a, 0, b - a, h));
                var q = F("Arrancando", 12, Paleta.Texto2); dc.DrawText(q, new Point(q.Width + 8 <= b - a ? a + 4 : Math.Min(b + 6, izq + w - q.Width - 4), 4));      // si no entra en la franja, va al costado
            }
            double l = Y(McKayCarScan.Bateria.Baja);
            dc.DrawLine(new Pen(Paleta.P(Paleta.Ambar), 1.4) { DashStyle = new DashStyle(new double[] { 5, 4 }, 0) }, new Point(izq, l), new Point(izq + w, l));
            var lim = F("Mínimo de Bosch: 9,6 V", 12, Paleta.Ambar); dc.DrawText(lim, new Point(izq + w - lim.Width - 6, l + 2));
            if (p.Count >= 2)
            {
                var g = new StreamGeometry();
                using (var c = g.Open()) for (int i = 0; i < p.Count; i++) { var q = new Point(X(p[i][0]), Y(p[i][1])); if (i == 0) { c.BeginFigure(new Point(izq, q.Y), false, false); c.LineTo(q, true, true); } else c.LineTo(q, true, true); }
                g.Freeze();
                dc.DrawGeometry(null, new Pen(Paleta.P(color), 2.4) { LineJoin = PenLineJoin.Round }, g);
            }
            for (double s = 1; s <= t1 - t0; s += t1 - t0 > 8 ? 2 : 1) { var q = F(s.ToString("0", ci) + " s", 12, Paleta.Mudo); dc.DrawText(q, new Point(X(t0 + s) - q.Width / 2, h + 5)); }
        }
    }
}

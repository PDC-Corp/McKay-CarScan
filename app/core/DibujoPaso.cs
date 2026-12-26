// MCKAY CARSCAN - El dibujo de cada cosa que se le pide a la persona en «Aprender con Claude»
// Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE).
// Todo se dibuja acá, con líneas: no usa ninguna imagen. Lo celeste es lo que hay que tocar.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace McKayCarScan
{
    public class DibujoPaso : FrameworkElement
    {
        const double W = 260, H = 180;                  // el lugar donde se dibuja; se agranda parejo
        string id = ""; bool soltar;
        public string Paso { get { return id; } set { id = value ?? ""; InvalidateVisual(); } }
        public bool Soltar { get { return soltar; } set { soltar = value; InvalidateVisual(); } }      // el de dejar de hacerlo
        public void Poner(string cual, bool alReves) { if (id == (cual ?? "") && soltar == alReves) return; id = cual ?? ""; soltar = alReves; InvalidateVisual(); }

        protected override Size MeasureOverride(Size s)
        {
            double k = Math.Min(double.IsInfinity(s.Width) ? 1 : s.Width / W, double.IsInfinity(s.Height) ? 1 : s.Height / H); if (double.IsNaN(k) || k <= 0) k = 1;
            return new Size(W * k, H * k);
        }

        DrawingContext dc;
        static readonly Brush Cuerpo = Paleta.P("#15212A"), Vidrio = Paleta.P("#22323D"), Luz = Paleta.P("#FFF1C2");
        static Pen Lap(string color, double g) { var p = new Pen(Paleta.P(color), g) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round }; p.Freeze(); return p; }
        static Pen Punteada(string color, double g) { var p = new Pen(Paleta.P(color), g) { DashStyle = new DashStyle(new double[] { 2, 2.4 }, 0), DashCap = PenLineCap.Round }; p.Freeze(); return p; }
        static readonly Pen Borde = Lap(Paleta.Linea, 1.6), Fino = Lap(Paleta.Suave, 1.2), Vivo = Lap(Paleta.Celeste, 3), Fantasma = Punteada(Paleta.Suave, 1.4);
        static Point P(double x, double y) { return new Point(x, y); }
        static Point Polar(Point c, double r, double grados) { double a = grados * Math.PI / 180; return new Point(c.X + r * Math.Sin(a), c.Y - r * Math.Cos(a)); }      // 0 arriba, para la derecha
        static Geometry G(string s) { var g = Geometry.Parse(s); g.Freeze(); return g; }

        void Letra(string s, double x, double y, double tam, string color, bool fuerte) { var t = Paleta.T(s, tam, color, fuerte); dc.DrawText(t, new Point(x - t.Width / 2, y - t.Height / 2)); }
        void Punta(Point donde, double grados, string color, double t)
        {
            Point a = Polar(donde, t, grados + 180 - 28), b = Polar(donde, t, grados + 180 + 28);
            var g = new StreamGeometry(); using (var c = g.Open()) { c.BeginFigure(donde, true, true); c.LineTo(a, true, true); c.LineTo(b, true, true); } g.Freeze(); dc.DrawGeometry(Paleta.P(color), Lap(color, 1.5), g);
        }
        void Flecha(Point a, Point b, string color, double g) { dc.DrawLine(Lap(color, g), a, b); Punta(b, Math.Atan2(b.X - a.X, a.Y - b.Y) * 180 / Math.PI, color, g * 3.4); }
        // Una flecha que gira: de un ángulo a otro
        void Giro(Point c, double r, double de, double a, string color, double g)
        {
            var s = new StreamGeometry(); using (var x = s.Open()) { x.BeginFigure(Polar(c, r, de), false, false); x.ArcTo(Polar(c, r, a), new Size(r, r), 0, Math.Abs(a - de) > 180, a > de ? SweepDirection.Clockwise : SweepDirection.Counterclockwise, true, true); } s.Freeze();
            dc.DrawGeometry(null, Lap(color, g), s); Punta(Polar(c, r, a), a + (a > de ? 96 : -96), color, g * 3.4);
        }

        protected override void OnRender(DrawingContext d)
        {
            double k = Math.Min(ActualWidth / W, ActualHeight / H); if (!(k > 0)) return;
            dc = d; dc.PushTransform(new TranslateTransform((ActualWidth - W * k) / 2, (ActualHeight - H * k) / 2)); dc.PushTransform(new ScaleTransform(k, k));
            try
            {
                switch (id)
                {
                    case "contacto": case "apagar": case "marcha": Llave(); break;
                    case "puerta": case "puerta-acompanante": case "puerta-atras": case "baul": case "capot":
                    case "posicion": case "bajas": case "altas": case "giro-izquierdo": case "giro-derecho": case "balizas": Auto(); break;
                    case "freno": case "embrague": Pedales(); break;
                    case "vueltas": Cuentavueltas(); break;
                    case "freno-de-mano": FrenoDeMano(); break;
                    case "reversa": Palanca(); break;
                    case "cinturon": Cinturon(); break;
                    case "volante": Volante(); break;
                    case "aire": Aire(); break;
                    case "tablero": Tablero(); break;
                    case "esperar": Reloj(); break;
                    case "pregunta": Globo("?"); break;
                    case "auto": Preguntando(); break;
                    case "claude": Globo("..."); break;
                    default: Mano(); break;
                }
            }
            finally { dc.Pop(); dc.Pop(); dc = null; }
        }

        // La cerradura de contacto, con sus tres lugares
        void Llave()
        {
            Point c = P(130, 108); double apagado = -62, contacto = 0, arranque = 58;
            dc.DrawEllipse(Cuerpo, Borde, c, 50, 50); dc.DrawEllipse(Vidrio, Fino, c, 38, 38);
            double va = id == "marcha" ? arranque : contacto;
            foreach (var x in new[] { apagado, contacto, arranque }) dc.DrawLine(x == va ? Vivo : Borde, Polar(c, 52, x), Polar(c, 58, x));
            Letra("Apagado", 30, id == "apagar" ? 50 : 66, 13, id == "apagar" ? Paleta.Ambar : Paleta.Mudo, false); Letra("Contacto", 130, 12, 14.5, id == "marcha" ? Paleta.Mudo : Paleta.Celeste, id != "marcha"); Letra("Arranque", 222, 72, 13, id == "marcha" ? Paleta.Celeste : Paleta.Mudo, id == "marcha");
            // La llave, metida
            dc.PushTransform(new RotateTransform(va, c.X, c.Y));
            dc.DrawRoundedRectangle(Paleta.P(Paleta.Celeste, 0.22), Vivo, new Rect(c.X - 8, c.Y - 32, 16, 64), 8, 8); dc.DrawLine(Lap(Paleta.Celeste, 2), P(c.X, c.Y - 22), P(c.X, c.Y - 10));
            dc.Pop();
            if (id == "contacto") Giro(c, 68, apagado + 8, contacto - 12, Paleta.Celeste, 3);
            else if (id == "marcha") Giro(c, 68, contacto + 14, arranque - 8, Paleta.Celeste, 3);
            else
            {
                // Para atrás hasta que se apague, y de nuevo a contacto
                Giro(c, 82, contacto - 8, apagado + 2, Paleta.Ambar, 3); Giro(c, 66, apagado + 8, contacto - 14, Paleta.Celeste, 3);
                dc.DrawEllipse(Paleta.P(Paleta.Ambar), null, P(38, 122), 10, 10); Letra("1", 38, 122, 12.5, Paleta.Fondo, true); dc.DrawEllipse(Paleta.P(Paleta.Celeste), null, P(222, 122), 10, 10); Letra("2", 222, 122, 12.5, Paleta.Fondo, true);
                Letra("se apaga", 38, 144, 12.5, Paleta.Ambar, false); Letra("a contacto", 222, 144, 12.5, Paleta.Celeste, false);
            }
            if (id != "apagar") Letra(id == "marcha" ? "" : "sin arrancar", 130, 172, 13, Paleta.Mudo, false);
        }

        // El auto visto de arriba, con la trompa para arriba: la izquierda del dibujo es el lado del conductor
        void Auto()
        {
            bool luces = id == "posicion" || id == "bajas" || id == "altas", giros = id.StartsWith("giro", StringComparison.Ordinal) || id == "balizas"; double dy = luces ? 22 : 0;
            dc.PushTransform(new TranslateTransform(0, dy)); if (luces) dc.PushTransform(new ScaleTransform(0.86, 0.86, 130, 90));
            if (luces)
            {
                double largo = id == "altas" ? 62 : id == "bajas" ? 36 : 14, abre = id == "altas" ? 20 : 14; Brush haz = new LinearGradientBrush(Color.FromArgb((byte)(soltar ? 0 : 190), 255, 241, 194), Color.FromArgb(0, 255, 241, 194), P(0, 1), P(0, 0));
                foreach (int s in new[] { -1, 1 }) { double x = 130 + s * 25; var g = G(string.Format(CultureInfo.InvariantCulture, "M {0} 14 L {1} {2} L {3} {2} L {4} 14 Z", x - 7, x - 7 - abre, 14 - largo, x + 7 + abre, x + 7)); dc.DrawGeometry(haz, soltar ? Fantasma : null, g); }
            }
            foreach (int s in new[] { -1, 1 }) foreach (double y in new[] { 44.0, 138 }) dc.DrawRoundedRectangle(Paleta.P(Paleta.Fondo), Fino, new Rect(130 + s * 41 - 5, y - 13, 10, 26), 3, 3);
            dc.DrawGeometry(Cuerpo, Borde, G("M 99 14 Q 130 4 161 14 Q 171 20 171 40 L 171 150 Q 170 168 158 171 Q 130 176 102 171 Q 90 168 89 150 L 89 40 Q 89 20 99 14 Z"));
            dc.DrawGeometry(Vidrio, Fino, G("M 98 62 Q 130 50 162 62 L 155 80 Q 130 73 105 80 Z")); dc.DrawGeometry(Vidrio, Fino, G("M 105 132 Q 130 137 155 132 L 160 146 Q 130 153 100 146 Z"));
            dc.DrawLine(Fino, P(105, 82), P(105, 130)); dc.DrawLine(Fino, P(155, 82), P(155, 130)); dc.DrawLine(Fino, P(89, 108), P(105, 107)); dc.DrawLine(Fino, P(171, 108), P(155, 107));
            // Los faros
            string col = giros ? Paleta.Ambar : "#FFF1C2"; bool izq = id == "giro-izquierdo" || id == "balizas", der = id == "giro-derecho" || id == "balizas";
            foreach (int s in new[] { -1, 1 })
            {
                bool va = !soltar && (luces || (giros && (s < 0 ? izq : der)));
                dc.DrawEllipse(va ? Paleta.P(col) : Vidrio, va ? Lap(col, 1.5) : Fino, P(130 + s * 28, 18), 7, 4.5); dc.DrawEllipse(va ? Paleta.P(giros ? col : Paleta.Rojo) : Vidrio, va ? Lap(giros ? col : Paleta.Rojo, 1.5) : Fino, P(130 + s * 28, 166), 7, 3.8);
                if (va && giros) foreach (double y in new[] { 18.0, 166 }) for (int i = 1; i < 3; i++) Giron(P(130 + s * 28, y), 7 + i * 7, s, col);
            }
            // Dónde está el volante
            dc.DrawEllipse(null, Fino, P(117, 90), 7, 3.2);
            if (id.StartsWith("puerta", StringComparison.Ordinal))
            {
                bool atras = id == "puerta-atras", otra = id == "puerta-acompanante"; int s = otra ? 1 : -1; double y = atras ? 109 : 82, largo = atras ? 25 : 27, x = 130 + s * 41; Point bisagra = P(x, y), punta = P(x + s * 27, y + largo * 0.62), cerrada = P(x, y + largo);
                if (!soltar) { dc.DrawLine(Lap(Paleta.Celeste, 6), bisagra, punta); dc.DrawLine(Fantasma, bisagra, cerrada); Flecha(P(x + s * 12, y + largo + 9), P(x + s * 32, y + largo + 1), Paleta.Celeste, 2.6); }
                else { dc.DrawLine(Fantasma, bisagra, punta); dc.DrawLine(Lap(Paleta.Celeste, 6), bisagra, cerrada); Flecha(P(x + s * 34, y + largo - 2), P(x + s * 10, y + largo - 2), Paleta.Celeste, 2.6); }
                Letra(atras ? "atrás" : otra ? "acompañante" : "conductor", x + s * 48, y - 14, 13, Paleta.Celeste, false);
            }
            else if (id == "baul" || id == "capot")
            {
                bool b = id == "baul"; var g = b ? G("M 101 150 Q 130 156 159 150 L 157 169 Q 130 174 103 169 Z") : G("M 99 20 Q 130 10 161 20 L 162 57 Q 130 46 98 57 Z");
                dc.DrawGeometry(Paleta.P(Paleta.Celeste, soltar ? 0.08 : 0.3), Vivo, g); double y = b ? 160 : 36; if (soltar) Flecha(P(214, y), P(178, y), Paleta.Celeste, 2.6); else Flecha(P(178, y), P(214, y), Paleta.Celeste, 2.6); Letra(b ? "baúl" : "capot", 214, y - 16, 13, Paleta.Celeste, false);
            }
            if (luces) dc.Pop(); dc.Pop();
            if (luces || giros)
            {
                string n = id == "posicion" ? "posición" : id == "bajas" ? "bajas" : id == "altas" ? "altas" : id == "balizas" ? "balizas" : id == "giro-izquierdo" ? "izquierdo" : "derecho";
                double x = id == "giro-derecho" ? 222 : id == "giro-izquierdo" ? 38 : 222; Letra(n, x, 96, 14, giros ? Paleta.Ambar : "#FFF1C2", true); Letra(soltar ? "apagar" : "prender", x, 114, 12.5, Paleta.Mudo, false);
            }
        }
        void Giron(Point c, double r, int lado, string color)
        {
            var s = new StreamGeometry(); using (var x = s.Open()) { x.BeginFigure(Polar(c, r, lado * 60), false, false); x.ArcTo(Polar(c, r, lado * 120), new Size(r, r), 0, false, lado > 0 ? SweepDirection.Clockwise : SweepDirection.Counterclockwise, true, true); } s.Freeze(); dc.DrawGeometry(null, Lap(color, 2), s);
        }

        void Pedales()
        {
            string[] n = { "Embrague", "Freno", "Acelerador" }; double[] x = { 56, 130, 206 }; int cual = id == "embrague" ? 0 : 1;
            dc.DrawLine(Fino, P(16, 150), P(244, 150));
            for (int i = 0; i < 3; i++)
            {
                bool va = i == cual; double baja = va && !soltar ? 12 : 0; Rect r = i == 2 ? new Rect(x[i] - 13, 62 + baja, 26, 66) : new Rect(x[i] - 25, 78 + baja, 50, 40);
                dc.DrawLine(va ? Vivo : Borde, P(x[i], 24), P(x[i], r.Top)); if (va) dc.DrawRoundedRectangle(null, Fantasma, new Rect(r.X, r.Y + (soltar ? 12 : -12), r.Width, r.Height), 6, 6);
                dc.DrawRoundedRectangle(va ? Paleta.P(Paleta.Celeste, 0.22) : Cuerpo, va ? Vivo : Borde, r, 6, 6); for (double y = r.Top + 10; y < r.Bottom - 5; y += 9) dc.DrawLine(va ? Lap(Paleta.Celeste, 1.3) : Fino, P(r.Left + 7, y), P(r.Right - 7, y));
                Letra(n[i], x[i], 166, 13.5, va ? Paleta.Celeste : Paleta.Mudo, va); if (va) { double fx = x[i] + (i == 1 ? 40 : 40); if (soltar) Flecha(P(fx, 124), P(fx, 84), Paleta.Celeste, 3); else Flecha(P(fx, 76), P(fx, 116), Paleta.Celeste, 3); }
            }
        }

        void Cuentavueltas()
        {
            Point c = P(130, 104); double r = 74; Func<double, double> ang = delegate(double v) { return -120 + v * 240 / 7; };
            dc.DrawEllipse(Cuerpo, Borde, c, r, r);
            for (int i = 0; i <= 7; i++) { bool rojo = i >= 6; dc.DrawLine(rojo ? Lap(Paleta.Rojo, 2.4) : Borde, Polar(c, r - 4, ang(i)), Polar(c, r - 13, ang(i))); Letra(i.ToString(), Polar(c, r - 23, ang(i)).X, Polar(c, r - 23, ang(i)).Y, 12.5, rojo ? Paleta.Rojo : Paleta.Texto2, false); if (i < 7) dc.DrawLine(Fino, Polar(c, r - 4, ang(i + .5)), Polar(c, r - 9, ang(i + .5))); }
            double va = soltar ? 0.8 : 2.5; dc.DrawLine(Vivo, c, Polar(c, 48, ang(va))); dc.DrawEllipse(Paleta.P(Paleta.Celeste), null, c, 6, 6); if (!soltar) dc.DrawEllipse(null, Lap(Paleta.Celeste, 2), Polar(c, r + 1, ang(2.5)), 5, 5);
            Letra(soltar ? "soltá el pedal" : "2.500", 130, 146, soltar ? 13 : 17, Paleta.Celeste, true);
        }

        void FrenoDeMano()
        {
            // Las dos posiciones: puesto (arriba) y suelto (abajo)
            Point e = P(92, 132); dc.DrawRoundedRectangle(Cuerpo, Borde, new Rect(52, 126, 104, 28), 8, 8);
            foreach (var a in new[] { 82.0, 48.0 }) { dc.PushTransform(new RotateTransform(a - 90, e.X, e.Y)); bool va = a < 60; dc.DrawRoundedRectangle(va ? Paleta.P(Paleta.Celeste, 0.2) : null, va ? Vivo : Fantasma, new Rect(e.X, e.Y - 8, 112, 16), 8, 8); if (va) dc.DrawEllipse(Paleta.P(Paleta.Celeste), null, P(e.X + 112, e.Y), 3.5, 3.5); dc.Pop(); }
            dc.DrawEllipse(Vidrio, Borde, e, 9, 9); Giro(e, 128, 52, 78, Paleta.Celeste, 2.8); Giro(e, 128, 74, 49, Paleta.Celeste, 2.8);
            Letra("puesto", 158, 30, 13.5, Paleta.Celeste, false); Letra("suelto", 226, 132, 13.5, Paleta.Mudo, false);
        }

        void Palanca()
        {
            var v = soltar ? Borde : Vivo; dc.DrawRoundedRectangle(Cuerpo, Borde, new Rect(58, 14, 144, 152), 22, 22);
            foreach (var x in new[] { 92.0, 130, 168 }) dc.DrawLine(Borde, P(x, 50), P(x, 130)); dc.DrawLine(Borde, P(92, 90), P(168, 90)); dc.DrawLine(v, P(168, 90), P(168, 130)); if (!soltar) dc.DrawLine(v, P(130, 90), P(168, 90));
            string[] n = { "1", "2", "3", "4", "5", "R" }; for (int i = 0; i < 6; i++) Letra(n[i], 92 + i / 2 * 38, i % 2 == 0 ? 36 : 145, 17, n[i] == "R" && !soltar ? Paleta.Celeste : Paleta.Mudo, n[i] == "R");
            Point b = soltar ? P(130, 90) : P(168, 130); dc.DrawEllipse(Paleta.P(Paleta.Celeste, 0.3), Vivo, b, 11, 11); if (soltar) { Letra("punto", 30, 84, 12, Paleta.Celeste, false); Letra("muerto", 30, 98, 12, Paleta.Celeste, false); }
            else Letra("donde esté", 30, 84, 11.5, Paleta.Mudo, false); if (!soltar) Letra("la R", 30, 98, 11.5, Paleta.Mudo, false);
        }

        void Cinturon()
        {
            // Una butaca, la cinta cruzada y la traba
            dc.DrawRoundedRectangle(Cuerpo, Borde, new Rect(108, 8, 44, 26), 10, 10); dc.DrawGeometry(Cuerpo, Borde, G("M 92 44 Q 92 36 102 36 L 158 36 Q 168 36 168 44 L 172 122 L 88 122 Z")); dc.DrawGeometry(Cuerpo, Borde, G("M 80 122 L 180 122 Q 188 122 188 132 L 188 150 Q 188 160 178 160 L 82 160 Q 72 160 72 150 L 72 132 Q 72 122 80 122 Z"));
            if (!soltar)
            {
                dc.DrawLine(Lap(Paleta.Celeste, 9), P(104, 40), P(176, 126)); dc.DrawLine(Lap(Paleta.Celeste, 9), P(86, 128), P(176, 128));
                dc.DrawRoundedRectangle(Paleta.P(Paleta.Rojo), Lap(Paleta.Texto, 1.2), new Rect(170, 118, 18, 22), 4, 4); Flecha(P(214, 92), P(192, 114), Paleta.Celeste, 3);
            }
            else
            {
                dc.DrawLine(Fantasma, P(104, 40), P(176, 126)); dc.DrawLine(Lap(Paleta.Celeste, 7), P(97, 42), P(84, 124)); dc.DrawRoundedRectangle(Paleta.P(Paleta.Celeste), null, new Rect(77, 96, 14, 14), 3, 3);
                dc.DrawRoundedRectangle(Paleta.P(Paleta.Rojo), Lap(Paleta.Texto, 1.2), new Rect(170, 118, 18, 22), 4, 4); Flecha(P(192, 114), P(214, 92), Paleta.Celeste, 3);
            }
        }

        void Volante()
        {
            Point c = P(130, 96); dc.DrawEllipse(null, Lap(Paleta.Linea, 11), c, 58, 58); dc.DrawEllipse(null, Lap("#15212A", 7), c, 58, 58);
            dc.PushTransform(new RotateTransform(soltar ? 0 : -90, c.X, c.Y)); dc.DrawLine(Lap(Paleta.Linea, 9), P(c.X - 52, c.Y), P(c.X + 52, c.Y)); dc.DrawLine(Lap(Paleta.Linea, 9), c, P(c.X, c.Y + 52)); dc.DrawEllipse(Vidrio, Borde, c, 18, 18); dc.DrawEllipse(Paleta.P(Paleta.Celeste), null, P(c.X, c.Y - 58), 5, 5); dc.Pop();
            if (soltar) Giro(c, 78, -84, -8, Paleta.Celeste, 3); else Giro(c, 78, 8, -84, Paleta.Celeste, 3);
        }

        void Aire()
        {
            Point c = P(130, 80); dc.DrawRoundedRectangle(Paleta.P(Paleta.Celeste, soltar ? 0.05 : 0.2), soltar ? Borde : Vivo, new Rect(76, 26, 108, 108), 20, 20); var l = soltar ? Borde : Lap(Paleta.Celeste, 3.4);
            for (int i = 0; i < 6; i++) { Point p = Polar(c, 38, i * 60), q = Polar(c, 25, i * 60); dc.DrawLine(l, c, p); dc.DrawLine(l, q, Polar(q, 11, i * 60 - 45)); dc.DrawLine(l, q, Polar(q, 11, i * 60 + 45)); }
            dc.DrawEllipse(soltar ? Paleta.P(Paleta.Suave) : Paleta.P(Paleta.Verde), null, P(130, 122), 5, 3); Letra("A/C", 130, 156, 17, soltar ? Paleta.Mudo : Paleta.Celeste, true);
        }

        void Tablero()
        {
            dc.DrawGeometry(Cuerpo, Borde, G("M 18 150 Q 20 44 130 40 Q 240 44 242 150 Z")); foreach (double x in new[] { 82.0, 178 }) { dc.DrawEllipse(Vidrio, Borde, P(x, 104), 34, 34); for (int i = 0; i <= 6; i++) dc.DrawLine(Fino, Polar(P(x, 104), 31, -120 + i * 40), Polar(P(x, 104), 25, -120 + i * 40)); }
            dc.DrawLine(Vivo, P(82, 104), Polar(P(82, 104), 24, -100)); dc.DrawLine(Vivo, P(178, 104), Polar(P(178, 104), 24, -100)); dc.DrawRoundedRectangle(Paleta.P(Paleta.Celeste, 0.16), Vivo, new Rect(106, 126, 48, 18), 3, 3); Letra("000000", 130, 135, 11, Paleta.Celeste, true);
        }

        void Reloj() { Point c = P(130, 92); dc.DrawEllipse(Cuerpo, Borde, c, 58, 58); for (int i = 0; i < 12; i++) dc.DrawLine(i % 3 == 0 ? Borde : Fino, Polar(c, 54, i * 30), Polar(c, i % 3 == 0 ? 45 : 49, i * 30)); dc.DrawLine(Vivo, c, Polar(c, 40, 0)); dc.DrawLine(Vivo, c, Polar(c, 28, 110)); dc.DrawEllipse(Paleta.P(Paleta.Celeste), null, c, 5, 5); Giro(c, 74, 20, 100, Paleta.Celeste, 2.6); }

        void Globo(string que)
        {
            dc.DrawGeometry(Cuerpo, id == "pregunta" ? Vivo : Borde, G("M 62 26 L 198 26 Q 214 26 214 42 L 214 112 Q 214 128 198 128 L 122 128 L 92 158 L 94 128 L 62 128 Q 46 128 46 112 L 46 42 Q 46 26 62 26 Z"));
            if (que == "?") Letra("?", 130, 76, 62, Paleta.Celeste, true); else for (int i = 0; i < 3; i++) dc.DrawEllipse(Paleta.P(Paleta.Celeste, 0.45 + i * 0.27), null, P(100 + i * 30, 77), 8, 8);
        }

        // La app hablando con el auto: el enchufe y el ida y vuelta
        void Preguntando()
        {
            dc.DrawRoundedRectangle(Cuerpo, Borde, new Rect(24, 54, 74, 50), 5, 5); dc.DrawLine(Borde, P(14, 114), P(108, 114)); dc.DrawLine(Lap(Paleta.Celeste, 2), P(36, 70), P(66, 70)); dc.DrawLine(Lap(Paleta.Celeste, 2), P(36, 80), P(82, 80)); dc.DrawLine(Fino, P(36, 90), P(58, 90));
            dc.DrawGeometry(Cuerpo, Borde, G("M 166 66 L 242 66 Q 246 66 245 70 L 238 104 Q 237 108 233 108 L 175 108 Q 171 108 170 104 L 163 70 Q 162 66 166 66 Z")); for (int f = 0; f < 2; f++) for (int i = 0; i < 8; i++) dc.DrawRectangle(Paleta.P(f == 0 && i == 5 || f == 1 && i == 5 ? Paleta.Celeste : Paleta.Suave), null, new Rect(174 + i * 7.7 + f, 75 + f * 16, 3.6, 8));
            Flecha(P(112, 78), P(152, 78), Paleta.Celeste, 2.8); Flecha(P(152, 96), P(112, 96), Paleta.Verde, 2.8); Letra("no toques nada", 130, 148, 14, Paleta.Mudo, false);
        }

        // Una mano señalando, para lo que no tiene dibujo propio
        void Mano()
        {
            dc.DrawEllipse(Paleta.P(Paleta.Celeste, 0.12), null, P(130, 52), 34, 34); dc.DrawEllipse(null, Lap(Paleta.Celeste, 2), P(130, 52), 22, 22);
            dc.DrawGeometry(Cuerpo, Lap(Paleta.Texto2, 2.2), G("M 122 56 Q 122 48 130 48 Q 138 48 138 56 L 138 96 L 142 90 Q 150 86 154 92 L 155 98 Q 163 92 168 100 L 169 105 Q 178 102 180 110 L 178 138 Q 174 164 150 164 L 136 164 Q 122 164 114 150 L 98 124 Q 95 114 104 112 Q 110 112 114 118 L 122 128 Z"));
        }
    }
}

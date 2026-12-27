// MCKAY CARSCAN - Estudio: prepara las imágenes para apoyarlas sobre el negro. Recorta el auto, arma el auto «por dentro» y prende las partes de cada pieza.
// Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE).
// De cada auto hay tres archivos: <id>.jpg (la foto), <id>-m.png (el recorte) y <id>-d.jpg (las líneas por dentro: cuanto más claro, más se ve).
// Los hace herramientas\autos\por_dentro.py. Si falta el recorte, la foto va como está.

using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace McKayCarScan
{
    // Qué lugar ocupa el dibujo adentro de la imagen, y dónde empieza y termina en cada renglón: con eso los carteles no lo tapan
    public class Contorno
    {
        public const int Renglones = 60;
        public Rect Cuerpo = new Rect(0, 0, 1, 1);
        public double[] Izq = new double[Renglones], Der = new double[Renglones];     // fracción del ancho; sin nada en ese renglón: 2 y -1
        public double[] Abajo = new double[Renglones];                                // hasta dónde baja, de izquierda a derecha: fracción del alto
        public double Fondo(double x) { return Abajo[Math.Max(0, Math.Min(Renglones - 1, (int)(x * Renglones)))]; }

        // Lo más a la izquierda (o a la derecha) que llega el dibujo entre dos alturas (en fracción del alto)
        public double Borde(double y0, double y1, bool izquierda)
        {
            int a = Math.Max(0, (int)Math.Floor(y0 * Renglones)), b = Math.Min(Renglones - 1, (int)Math.Ceiling(y1 * Renglones));
            double r = izquierda ? 2 : -1;
            for (int i = a; i <= b; i++) r = izquierda ? Math.Min(r, Izq[i]) : Math.Max(r, Der[i]);
            return r;
        }
    }

    // Un recorte de color para apoyar sobre una pieza
    public class Recorte { public string Archivo; public double X, Y, W, H; }

    public static class Estudio
    {
        // El color de las líneas del auto por dentro
        const int R = 230, G = 241, B = 244;
        // El fondo con el que se hicieron las imágenes de las piezas: se resta y queda solo lo que brilla
        const int Fr = 21, Fg = 24, Fb = 29;

        static BitmapSource Leer(string archivo, PixelFormat formato)
        {
            if (!File.Exists(archivo)) return null;
            try
            {
                var b = new BitmapImage();
                b.BeginInit(); b.CacheOption = BitmapCacheOption.OnLoad; b.CreateOptions = BitmapCreateOptions.PreservePixelFormat; b.UriSource = new Uri(archivo); b.EndInit();
                return b.Format == formato ? (BitmapSource)b : new FormatConvertedBitmap(b, formato, null, 0);
            }
            catch (Exception) { return null; }
        }
        static int[] Puntos(BitmapSource s) { var p = new int[s.PixelWidth * s.PixelHeight]; s.CopyPixels(p, s.PixelWidth * 4, 0); return p; }
        static byte[] Grises(BitmapSource s) { var p = new byte[s.PixelWidth * s.PixelHeight]; s.CopyPixels(p, s.PixelWidth, 0); return p; }
        static BitmapSource Hacer(int w, int h, int[] p) { var r = BitmapSource.Create(w, h, 96, 96, PixelFormats.Pbgra32, null, p, w * 4); r.Freeze(); return r; }
        static string Con(string jpg, string que) { return Path.Combine(Path.GetDirectoryName(jpg), Path.GetFileNameWithoutExtension(jpg) + que); }

        // La foto recortada. null si no se pudo leer
        public static ImageSource Foto(string jpg)
        {
            var c = Leer(jpg, PixelFormats.Bgr32); if (c == null) return null;
            var m = Leer(Con(jpg, "-m.png"), PixelFormats.Gray8);
            if (m == null || m.PixelWidth != c.PixelWidth || m.PixelHeight != c.PixelHeight) { if (c.CanFreeze) c.Freeze(); return c; }
            int[] p = Puntos(c); byte[] a = Grises(m);
            for (int i = 0; i < p.Length; i++)
            {
                int k = a[i];
                if (k == 0) { p[i] = 0; continue; }
                if (k == 255) { p[i] |= unchecked((int)0xFF000000); continue; }
                int v = p[i]; p[i] = (k << 24) | (((v >> 16 & 255) * k / 255) << 16) | (((v >> 8 & 255) * k / 255) << 8) | ((v & 255) * k / 255);
            }
            return Hacer(c.PixelWidth, c.PixelHeight, p);
        }

        // La misma foto, un poco más clara: sobre el negro, un auto gris se pierde
        public static BitmapSource Aclarar(BitmapSource s, double cuanto)
        {
            if (s.Format != PixelFormats.Pbgra32) return s; int[] p = Puntos(s);
            for (int i = 0; i < p.Length; i++) { int v = p[i], a = v >> 24 & 255; if (a == 0) continue; p[i] = (a << 24) | (Math.Min(a, (int)((v >> 16 & 255) * cuanto)) << 16) | (Math.Min(a, (int)((v >> 8 & 255) * cuanto)) << 8) | Math.Min(a, (int)((v & 255) * cuanto)); }
            return Hacer(s.PixelWidth, s.PixelHeight, p);
        }
        public static BitmapSource Recortar(BitmapSource s, Int32Rect r) { var p = new int[r.Width * r.Height]; s.CopyPixels(r, p, r.Width * 4, 0); return Hacer(r.Width, r.Height, p); }

        // El auto por dentro: solo las líneas. null si ese auto no lo tiene
        public static BitmapSource Dentro(string jpg)
        {
            var g = Leer(Con(jpg, "-d.jpg"), PixelFormats.Gray8); if (g == null) return null;
            byte[] a = Grises(g); var p = new int[a.Length];
            var t = new int[256]; for (int v = 3; v < 256; v++) t[v] = (v << 24) | ((R * v / 255) << 16) | ((G * v / 255) << 8) | (B * v / 255);
            for (int i = 0; i < a.Length; i++) p[i] = t[a[i]];
            return Hacer(g.PixelWidth, g.PixelHeight, p);
        }

        // Una pieza con las partes que se prendieron. fria: apagada, para las que el auto no nombró
        static readonly Dictionary<string, BitmapSource> piezas = new Dictionary<string, BitmapSource>();
        public static BitmapSource Pieza(string jpg, IList<Recorte> partes, bool fria)
        {
            string k = jpg + (fria ? "|fria" : ""); if (partes != null) foreach (var x in partes) k += "|" + x.Archivo;
            BitmapSource r;
            if (piezas.TryGetValue(k, out r)) return r;
            var b = Leer(jpg, PixelFormats.Bgr32); if (b == null) return null;
            int w = b.PixelWidth, h = b.PixelHeight; int[] p = Puntos(b);
            if (partes != null) foreach (var x in partes) Poner(p, w, h, x);
            for (int i = 0; i < p.Length; i++)
            {
                int cr = Math.Max(0, (p[i] >> 16 & 255) - Fr), cg = Math.Max(0, (p[i] >> 8 & 255) - Fg), cb = Math.Max(0, (p[i] & 255) - Fb), a = Math.Max(cr, Math.Max(cg, cb));
                if (a < 2) { p[i] = 0; continue; }
                a = Math.Min(255, a * 17 / 10);
                if (fria) { int g = (cr * 30 + cg * 59 + cb * 11) / 100; cr = g * 44 / 100; cg = g * 49 / 100; cb = g * 54 / 100; a = a * 60 / 100; }
                p[i] = (a << 24) | (Math.Min(a, cr) << 16) | (Math.Min(a, cg) << 8) | Math.Min(a, cb);
            }
            r = Hacer(w, h, p);
            if (piezas.Count > 60) piezas.Clear();      // cada una ocupa 2 MB
            piezas[k] = r; return r;
        }

        static void Poner(int[] p, int w, int h, Recorte x)
        {
            BitmapSource s = Leer(x.Archivo, PixelFormats.Bgra32); if (s == null) return;
            int sw = (int)Math.Round(x.W), sh = (int)Math.Round(x.H);
            if (s.PixelWidth != sw || s.PixelHeight != sh) { s = new TransformedBitmap(s, new ScaleTransform((double)sw / s.PixelWidth, (double)sh / s.PixelHeight)); sw = s.PixelWidth; sh = s.PixelHeight; }
            int[] q = Puntos(s); int x0 = (int)Math.Round(x.X), y0 = (int)Math.Round(x.Y);
            for (int j = 0; j < sh; j++)
            {
                int y = y0 + j; if (y < 0 || y >= h) continue;
                for (int i = 0; i < sw; i++)
                {
                    int xx = x0 + i; if (xx < 0 || xx >= w) continue;
                    int v = q[j * sw + i], a = v >> 24 & 255; if (a == 0) continue;
                    int u = p[y * w + xx], n = 255 - a;
                    p[y * w + xx] = ((((v >> 16 & 255) * a + (u >> 16 & 255) * n) / 255) << 16) | ((((v >> 8 & 255) * a + (u >> 8 & 255) * n) / 255) << 8) | (((v & 255) * a + (u & 255) * n) / 255);
                }
            }
        }

        // Dónde está el dibujo adentro de una imagen con transparencia
        public static Contorno Medir(BitmapSource s, int minimo)
        {
            var c = new Contorno(); int w = s.PixelWidth, h = s.PixelHeight; int[] p = Puntos(s);
            double x0 = 1, x1 = 0, y0 = 1, y1 = 0;
            for (int k = 0; k < Contorno.Renglones; k++) { c.Izq[k] = 2; c.Der[k] = -1; }
            for (int y = 0; y < h; y++)
            {
                int a = -1, b = -1, f = y * w;
                for (int x = 0; x < w; x++) if ((p[f + x] >> 24 & 255) >= minimo) { a = x; break; }
                if (a < 0) continue;
                for (int x = w - 1; x >= a; x--) if ((p[f + x] >> 24 & 255) >= minimo) { b = x; break; }
                int k = y * Contorno.Renglones / h; double l = (double)a / w, r = (double)(b + 1) / w, v = (double)y / h;
                c.Izq[k] = Math.Min(c.Izq[k], l); c.Der[k] = Math.Max(c.Der[k], r);
                x0 = Math.Min(x0, l); x1 = Math.Max(x1, r); y0 = Math.Min(y0, v); y1 = Math.Max(y1, v + 1.0 / h);
                for (int x = a; x <= b; x++) if ((p[f + x] >> 24 & 255) >= minimo) c.Abajo[x * Contorno.Renglones / w] = v + 1.0 / h;
            }
            if (x1 > x0 && y1 > y0) c.Cuerpo = new Rect(x0, y0, x1 - x0, y1 - y0);
            return c;
        }

        // Una cosa arriba de la otra, en una sola imagen (para las tarjetas): cada pieza va centrada en su lugar
        public static BitmapSource Juntar(BitmapSource auto, IList<KeyValuePair<Rect, BitmapSource>> debajo)
        {
            int w = auto.PixelWidth, h = auto.PixelHeight; var v = new DrawingVisual(); RenderOptions.SetBitmapScalingMode(v, BitmapScalingMode.HighQuality);
            using (var dc = v.RenderOpen())
            {
                foreach (var x in debajo) dc.DrawImage(x.Value, new Rect(x.Key.X * w, x.Key.Y * h, x.Key.Width * w, x.Key.Height * h));
                dc.DrawImage(auto, new Rect(0, 0, w, h));
            }
            var r = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32); r.Render(v); r.Freeze(); return r;
        }
    }
}

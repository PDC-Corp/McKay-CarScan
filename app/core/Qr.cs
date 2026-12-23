// MCKAY CARSCAN - Qr: arma el código QR del informe. Se hace acá mismo, sin internet y sin mandar nada a ningún lado.
// Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE).
// Escrito siguiendo la norma ISO/IEC 18004 (modo de bytes, corrección M). Se comprueba en las pruebas leyéndolo con otro programa.

using System;
using System.Collections.Generic;
using System.Text;

namespace McKayCarScan
{
    public class Qr
    {
        public readonly int Version, Lado, Mascara;
        readonly bool[,] negro, fijo;
        public bool this[int x, int y] { get { return x >= 0 && y >= 0 && x < Lado && y < Lado && negro[y, x]; } }

        // Corrección M, versiones 1 a 40: bytes de corrección por bloque y cantidad de bloques
        static readonly int[] Correccion = { 10, 16, 26, 18, 24, 16, 18, 22, 22, 26, 30, 22, 22, 24, 24, 28, 28, 26, 26, 26, 26, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28 };
        static readonly int[] Bloques = { 1, 1, 1, 2, 2, 4, 4, 4, 5, 5, 5, 8, 9, 9, 10, 10, 11, 13, 14, 16, 17, 17, 18, 20, 21, 23, 25, 26, 28, 29, 31, 33, 35, 37, 38, 40, 43, 45, 47, 49 };

        static int Modulos(int v)
        {
            int r = (16 * v + 128) * v + 64;
            if (v >= 2) { int n = v / 7 + 2; r -= (25 * n - 10) * n - 55; if (v >= 7) r -= 36; }
            return r;
        }
        static int Capacidad(int v) { return Modulos(v) / 8 - Correccion[v - 1] * Bloques[v - 1]; }

        // Sin tildes ni eñes: hay celulares que leen mal esas letras
        public static string SinTildes(string s)
        {
            var sb = new StringBuilder();
            foreach (char c in (s ?? "").Normalize(NormalizationForm.FormD))
                if (System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.NonSpacingMark) sb.Append(c == '·' ? '-' : c == '°' ? ' ' : c == '«' || c == '»' ? '"' : c < 127 ? c : '?');
            return sb.ToString();
        }

        public Qr(string texto) : this(texto, -1) { }
        public Qr(string texto, int mascara)
        {
            byte[] d = Encoding.ASCII.GetBytes(SinTildes(texto));
            int v = 1;
            while (v <= 40 && 4 + (v < 10 ? 8 : 16) + d.Length * 8 > Capacidad(v) * 8) v++;
            if (v > 40) throw new ArgumentException("El texto es demasiado largo para un QR.");
            Version = v; Lado = v * 4 + 17;
            negro = new bool[Lado, Lado]; fijo = new bool[Lado, Lado];

            var bits = new List<bool>();
            Poner(bits, 4, 4); Poner(bits, d.Length, v < 10 ? 8 : 16);
            foreach (byte b in d) Poner(bits, b, 8);
            int total = Capacidad(v) * 8;
            Poner(bits, 0, Math.Min(4, total - bits.Count));
            Poner(bits, 0, (8 - bits.Count % 8) % 8);
            for (int r = 0xEC; bits.Count < total; r ^= 0xEC ^ 0x11) Poner(bits, r, 8);
            var datos = new byte[bits.Count / 8];
            for (int i = 0; i < bits.Count; i++) if (bits[i]) datos[i >> 3] |= (byte)(1 << (7 - (i & 7)));

            DibujarFijo();
            DibujarDatos(Mezclar(datos));
            if (mascara < 0)
            {
                int mejor = int.MaxValue;
                for (int m = 0; m < 8; m++) { Enmascarar(m); Formato(m); int p = Puntaje(); if (p < mejor) { mejor = p; mascara = m; } Enmascarar(m); }
            }
            Mascara = mascara;
            Enmascarar(mascara); Formato(mascara);
        }

        static void Poner(List<bool> b, int v, int n) { for (int i = n - 1; i >= 0; i--) b.Add(((v >> i) & 1) != 0); }

        // --- Corrección de errores (Reed-Solomon)
        static int Por(int x, int y) { int z = 0; for (int i = 7; i >= 0; i--) { z = (z << 1) ^ ((z >> 7) * 0x11D); z ^= ((y >> i) & 1) * x; } return z; }

        byte[] Mezclar(byte[] datos)
        {
            int nb = Bloques[Version - 1], ec = Correccion[Version - 1], todo = Modulos(Version) / 8, cortos = nb - todo % nb, largo = todo / nb;
            var gen = new int[ec]; gen[ec - 1] = 1;
            for (int i = 0, raiz = 1; i < ec; i++, raiz = Por(raiz, 2))
                for (int j = 0; j < ec; j++) { gen[j] = Por(gen[j], raiz); if (j + 1 < ec) gen[j] ^= gen[j + 1]; }
            var bloques = new List<byte[]>();
            for (int i = 0, k = 0; i < nb; i++)
            {
                int n = largo - ec + (i < cortos ? 0 : 1);
                var b = new byte[largo + 1];
                Array.Copy(datos, k, b, 0, n);
                var resto = new int[ec];
                for (int j = 0; j < n; j++)
                {
                    int f = datos[k + j] ^ resto[0];
                    Array.Copy(resto, 1, resto, 0, ec - 1); resto[ec - 1] = 0;
                    for (int q = 0; q < ec; q++) resto[q] ^= Por(gen[q], f);
                }
                for (int j = 0; j < ec; j++) b[largo + 1 - ec + j] = (byte)resto[j];
                bloques.Add(b); k += n;
            }
            var r = new List<byte>();
            for (int i = 0; i <= largo; i++)
                for (int j = 0; j < nb; j++) if (i != largo - ec || j >= cortos) r.Add(bloques[j][i]);
            return r.ToArray();
        }

        // --- Dibujo
        void Fijo(int x, int y, bool n) { negro[y, x] = n; fijo[y, x] = true; }

        void DibujarFijo()
        {
            for (int i = 0; i < Lado; i++) { Fijo(6, i, i % 2 == 0); Fijo(i, 6, i % 2 == 0); }
            foreach (var c in new[] { new[] { 3, 3 }, new[] { Lado - 4, 3 }, new[] { 3, Lado - 4 } })
                for (int dy = -4; dy <= 4; dy++) for (int dx = -4; dx <= 4; dx++)
                {
                    int d = Math.Max(Math.Abs(dx), Math.Abs(dy)), x = c[0] + dx, y = c[1] + dy;
                    if (x >= 0 && x < Lado && y >= 0 && y < Lado) Fijo(x, y, d != 2 && d != 4);
                }
            var p = Alineacion();
            for (int i = 0; i < p.Count; i++) for (int j = 0; j < p.Count; j++)
            {
                if ((i == 0 && j == 0) || (i == 0 && j == p.Count - 1) || (i == p.Count - 1 && j == 0)) continue;
                for (int dy = -2; dy <= 2; dy++) for (int dx = -2; dx <= 2; dx++) Fijo(p[i] + dx, p[j] + dy, Math.Max(Math.Abs(dx), Math.Abs(dy)) != 1);
            }
            Formato(0);
            if (Version >= 7)
            {
                int r = Version;
                for (int i = 0; i < 12; i++) r = (r << 1) ^ ((r >> 11) * 0x1F25);
                int b = Version << 12 | r;
                for (int i = 0; i < 18; i++) { bool n = ((b >> i) & 1) != 0; int a = Lado - 11 + i % 3, c = i / 3; Fijo(a, c, n); Fijo(c, a, n); }
            }
        }

        List<int> Alineacion()
        {
            var r = new List<int>();
            if (Version == 1) return r;
            int n = Version / 7 + 2, paso = Version == 32 ? 26 : (Version * 4 + n * 2 + 1) / (n * 2 - 2) * 2;
            r.Add(6);
            for (int i = n - 2; i >= 0; i--) r.Add(Lado - 7 - i * paso);
            return r;
        }

        void Formato(int m)
        {
            int d = 0 << 3 | m, r = d;       // 0 = corrección M
            for (int i = 0; i < 10; i++) r = (r << 1) ^ ((r >> 9) * 0x537);
            int b = (d << 10 | r) ^ 0x5412;
            for (int i = 0; i <= 5; i++) Fijo(8, i, Bit(b, i));
            Fijo(8, 7, Bit(b, 6)); Fijo(8, 8, Bit(b, 7)); Fijo(7, 8, Bit(b, 8));
            for (int i = 9; i < 15; i++) Fijo(14 - i, 8, Bit(b, i));
            for (int i = 0; i < 8; i++) Fijo(Lado - 1 - i, 8, Bit(b, i));
            for (int i = 8; i < 15; i++) Fijo(8, Lado - 15 + i, Bit(b, i));
            Fijo(8, Lado - 8, true);
        }
        static bool Bit(int b, int i) { return ((b >> i) & 1) != 0; }

        void DibujarDatos(byte[] d)
        {
            int i = 0;
            for (int der = Lado - 1; der >= 1; der -= 2)
            {
                if (der == 6) der = 5;
                for (int v = 0; v < Lado; v++)
                    for (int j = 0; j < 2; j++)
                    {
                        int x = der - j, y = ((der + 1) & 2) == 0 ? Lado - 1 - v : v;
                        if (fijo[y, x] || i >= d.Length * 8) continue;
                        negro[y, x] = ((d[i >> 3] >> (7 - (i & 7))) & 1) != 0;
                        i++;
                    }
            }
        }

        void Enmascarar(int m)
        {
            for (int y = 0; y < Lado; y++) for (int x = 0; x < Lado; x++)
            {
                if (fijo[y, x]) continue;
                bool c = m == 0 ? (x + y) % 2 == 0 : m == 1 ? y % 2 == 0 : m == 2 ? x % 3 == 0 : m == 3 ? (x + y) % 3 == 0 : m == 4 ? (x / 3 + y / 2) % 2 == 0 : m == 5 ? x * y % 2 + x * y % 3 == 0 : m == 6 ? (x * y % 2 + x * y % 3) % 2 == 0 : ((x + y) % 2 + x * y % 3) % 2 == 0;
                if (c) negro[y, x] = !negro[y, x];
            }
        }

        // Cuál de las 8 formas se lee mejor (menos es mejor). Cualquiera es válida
        int Puntaje()
        {
            int p = 0, n = 0;
            for (int eje = 0; eje < 2; eje++)
                for (int a = 0; a < Lado; a++)
                {
                    int racha = 0; bool color = false; int ventana = 0;
                    for (int b = 0; b < Lado; b++)
                    {
                        bool c = eje == 0 ? negro[a, b] : negro[b, a];
                        if (b == 0 || c != color) { racha = 1; color = c; } else { racha++; if (racha == 5) p += 3; else if (racha > 5) p++; }
                        ventana = (ventana << 1 | (c ? 1 : 0)) & 0x7FF;
                        if (b >= 10 && (ventana == 0x05D || ventana == 0x5D0)) p += 40;
                    }
                }
            for (int y = 0; y < Lado; y++) for (int x = 0; x < Lado; x++)
            {
                if (negro[y, x]) n++;
                if (x + 1 < Lado && y + 1 < Lado && negro[y, x] == negro[y, x + 1] && negro[y, x] == negro[y + 1, x] && negro[y, x] == negro[y + 1, x + 1]) p += 3;
            }
            return p + Math.Abs(n * 20 - Lado * Lado * 10) / (Lado * Lado) * 10;
        }

        // Para el informe: un dibujo que se imprime nítido a cualquier tamaño
        public string Svg()
        {
            var sb = new StringBuilder();
            int t = Lado + 8;
            sb.Append("<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 ").Append(t).Append(' ').Append(t).Append("\" shape-rendering=\"crispEdges\"><rect width=\"100%\" height=\"100%\" fill=\"#fff\"/><path fill=\"#000\" d=\"");
            for (int y = 0; y < Lado; y++)
                for (int x = 0; x < Lado; x++)
                {
                    if (!negro[y, x]) continue;
                    int h = x; while (h < Lado && negro[y, h]) h++;
                    sb.Append('M').Append(x + 4).Append(' ').Append(y + 4).Append('h').Append(h - x).Append("v1h-").Append(h - x).Append('z');
                    x = h;
                }
            return sb.Append("\"/></svg>").ToString();
        }

        public string Renglones()      // para las pruebas
        {
            var sb = new StringBuilder();
            for (int y = 0; y < Lado; y++) { for (int x = 0; x < Lado; x++) sb.Append(negro[y, x] ? '1' : '0'); sb.Append('\n'); }
            return sb.ToString();
        }
    }
}

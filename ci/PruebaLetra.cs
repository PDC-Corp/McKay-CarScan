// MCKAY CARSCAN - Que cada ícono que usa la app esté en su letra. Si falta uno, en la pantalla queda un hueco. Copyright (c) 2026 PDC. GPL-3.0
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace McKayCarScan
{
    public static class PruebaLetra
    {
        // Los códigos que tiene la letra (tabla cmap, formato 4)
        public static HashSet<int> Codigos(string ttf)
        {
            var b = File.ReadAllBytes(ttf); var r = new HashSet<int>();
            Func<int, int> u2 = delegate(int i) { return b[i] << 8 | b[i + 1]; }; Func<int, int> u4 = delegate(int i) { return u2(i) << 16 | u2(i + 2); };
            for (int t = 0; t < u2(4); t++)
            {
                int d = 12 + 16 * t; if (Encoding.ASCII.GetString(b, d, 4) != "cmap") continue;
                int c = u4(d + 8);
                for (int s = 0; s < u2(c + 2); s++)
                {
                    int m = c + u4(c + 4 + 8 * s + 4); if (u2(m) != 4) continue;
                    int n = u2(m + 6) / 2, fin = m + 14, ini = fin + 2 * n + 2;
                    for (int k = 0; k < n; k++) for (int x = u2(ini + 2 * k); x <= u2(fin + 2 * k) && x < 0xFFFF; x++) r.Add(x);
                }
            }
            return r;
        }

        // Vacío = están todos
        public static string Faltan(string app, out int usados)
        {
            var hay = Codigos(Path.Combine(app, "ui", "letra", "CarScan-Iconos.ttf")); var usa = new SortedSet<int>();
            var archivos = new List<string> { Path.Combine(app, "McKayCarScan.ps1"), Path.Combine(app, "ui", "Ventana.xaml"), Path.Combine(app, "ui", "Estilos.xaml") }; archivos.AddRange(Directory.GetFiles(Path.Combine(app, "core"), "*.cs"));
            foreach (var f in archivos) foreach (Match m in Regex.Matches(File.ReadAllText(f, Encoding.UTF8), "(?:&#x|\\[char\\]0x|\\\\u)(E[0-9A-F]{3})")) usa.Add(int.Parse(m.Groups[1].Value, NumberStyles.HexNumber));
            usados = usa.Count; var l = new List<string>(); foreach (int x in usa) if (!hay.Contains(x)) l.Add(x.ToString("X4"));
            return string.Join(" ", l.ToArray());
        }
    }
}

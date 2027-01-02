// MCKAY CARSCAN - Lo que se midió en «Datos en vivo», resumido: de cada dato, el mínimo, el promedio y el máximo. Son números solos: no opina.
// Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE).

using System;
using System.Collections.Generic;
using System.Globalization;

namespace McKayCarScan
{
    public class ResumenVivo
    {
        public class Uno { public int Pid, Veces; public double Min, Max, Suma; public double Promedio { get { return Veces == 0 ? double.NaN : Suma / Veces; } } }
        public readonly SortedDictionary<int, Uno> Datos = new SortedDictionary<int, Uno>(); public double Segundos;
        static readonly CultureInfo Es = new CultureInfo("es-AR"), Inv = CultureInfo.InvariantCulture;

        public void Sumar(int pid, double v)
        {
            if (double.IsNaN(v) || double.IsInfinity(v)) return; Uno u; if (!Datos.TryGetValue(pid, out u)) Datos[pid] = u = new Uno { Pid = pid, Min = v, Max = v };
            u.Veces++; u.Suma += v; if (v < u.Min) u.Min = v; if (v > u.Max) u.Max = v;
        }
        // De lo que se midió una o dos veces no hay resumen
        public List<Uno> Lista { get { var l = new List<Uno>(); foreach (var u in Datos.Values) if (u.Veces >= 3) l.Add(u); return l; } }
        // Con una o dos medidas no hay nada que resumir
        public bool Sirve { get { foreach (var u in Datos.Values) if (u.Veces >= 3) return true; return false; } }

        // Queda en la lectura guardada, en un renglón «EN VIVO», y por eso se vuelve a ver sin el auto
        public string ATexto()
        {
            var l = new List<string>(); l.Add(Segundos.ToString("0", Inv)); foreach (var u in Datos.Values) if (u.Veces >= 3) l.Add(u.Pid.ToString("X2") + "," + u.Veces.ToString(Inv) + "," + u.Min.ToString("0.###", Inv) + "," + u.Promedio.ToString("0.###", Inv) + "," + u.Max.ToString("0.###", Inv)); return string.Join(";", l.ToArray());
        }
        // Algo que no se entiende se saltea: una lectura rota no tiene que cerrar la app
        public static ResumenVivo De(string s)
        {
            var r = new ResumenVivo(); var p = (s ?? "").Trim().Split(';'); double seg; if (!double.TryParse(p[0], NumberStyles.Float, Inv, out seg)) return null; r.Segundos = seg;
            for (int i = 1; i < p.Length; i++)
            {
                var q = p[i].Split(','); int pid, n; double a, b, c; if (q.Length != 5 || !int.TryParse(q[0], NumberStyles.HexNumber, Inv, out pid) || !int.TryParse(q[1], out n) || n < 1 || !double.TryParse(q[2], NumberStyles.Float, Inv, out a) || !double.TryParse(q[3], NumberStyles.Float, Inv, out b) || !double.TryParse(q[4], NumberStyles.Float, Inv, out c)) continue;
                r.Datos[pid] = new Uno { Pid = pid, Veces = n, Min = a, Max = c, Suma = b * n };
            }
            return r.Sirve ? r : null;
        }

        static string Numero(int pid, double v)
        {
            DefPid d; if (pid == Vivo.Bateria || pid == 0x42) return v.ToString("N1", Es); return v.ToString("N" + (Pids.Tabla.TryGetValue(pid, out d) ? d.Decimales : 1), Es);
        }
        static string Unidad(int pid) { DefPid d; return pid == Vivo.Bateria || pid == 0x42 ? " V" : Pids.Tabla.TryGetValue(pid, out d) && d.Unidad.Length > 0 ? (d.Unidad == "°" ? "" : " ") + d.Unidad : ""; }
        public static string Valor(Uno u) { string a = Numero(u.Pid, u.Min), b = Numero(u.Pid, u.Max), q = Unidad(u.Pid); return a == b ? a + q : "De " + a + " a " + b + q; }
        public static string Nota(Uno u) { return "Promedio " + Numero(u.Pid, u.Promedio) + Unidad(u.Pid) + ", en " + u.Veces.ToString("N0", Es) + " medidas."; }
        public string Dura { get { return Segundos < 2 ? "un momento" : Segundos >= 90 ? Math.Round(Segundos / 60).ToString("N0", Es) + " minutos" : Segundos.ToString("N0", Es) + " segundos"; } }
        static string Linea(Uno u) { string v = Valor(u); return Vivo.Nombre(u.Pid) + ": " + char.ToLower(v[0], Es) + v.Substring(1) + ", promedio " + Numero(u.Pid, u.Promedio); }
        public string Resumen { get { var l = new List<string>(); foreach (var u in Lista) l.Add(Linea(u)); return string.Join(" · ", l.ToArray()); } }
        // Para la hoja, que son dos carillas: los que más se miran. Los demás están en la app
        static readonly int[] Primero = { 0x05, Vivo.Bateria, 0x0C, 0x07 };
        public string Corto
        {
            get { var l = new List<string>(); var todos = Lista; int n = todos.Count; foreach (int p in Primero) { var u = todos.Find(delegate(Uno x) { return x.Pid == p; }); if (u != null) l.Add(Linea(u)); } return string.Join(" · ", l.ToArray()) + (l.Count > 0 ? ". " : "") + (n > l.Count ? l.Count == 0 ? "Los " + n + " datos están en la app." : "Y " + (n - l.Count) + " más, en la app." : ""); }
        }
    }
}

// MCKAY CARSCAN - Con el número de pieza de una computadora de Peugeot o Citroën: de qué auto es, qué motor lleva y dónde cuenta los arranques.
// Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE).
// La tabla sale de PSA-RE (Apache 2.0). Comprobada con las computadoras de dos autos de verdad: dio bien en todas.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace McKayCarScan
{
    public class PiezaPsa
    {
        public string Tipo = "", Computadora = "", Motor = "";      // motor, caja, frenos o dirección · su nombre en la base · «EC5» si se sabe
        public string[] Autos = new string[0];                       // «Citroën C3», «Peugeot 208»...
        public string PideArranques = ""; public int Desde, Cuantos, Largo;      // «21C4», y en qué lugar de la respuesta está la cuenta. Vacío: no la lleva
    }

    public static class PiezasPsa
    {
        static readonly Dictionary<string, PiezaPsa> tabla = new Dictionary<string, PiezaPsa>(StringComparer.Ordinal);
        public static int Cantidad { get { return tabla.Count; } }

        public static void Cargar(string carpeta)
        {
            tabla.Clear(); string f = Path.Combine(carpeta, "psa-piezas.tsv"); if (!File.Exists(f)) return;
            foreach (var l in File.ReadAllLines(f, Encoding.UTF8))
            {
                var p = l.Split('\t'); if (p.Length < 6 || l.StartsWith("#", StringComparison.Ordinal)) continue;
                var x = new PiezaPsa { Tipo = p[0], Computadora = p[1], Motor = p[2], Autos = p[4].Split(';') };
                var a = p[3].Split(':'); if (a.Length == 4) { x.PideArranques = a[0]; x.Desde = int.Parse(a[1], CultureInfo.InvariantCulture); x.Cuantos = int.Parse(a[2], CultureInfo.InvariantCulture); x.Largo = int.Parse(a[3], CultureInfo.InvariantCulture); }
                foreach (var n in p[5].Split(' ')) if (n.Length > 0) tabla[p[0] + ":" + n] = x;
            }
        }

        // Los números con los que se nombra: los cinco primeros bytes de 21 80 (así vino en dos autos de verdad) o del octavo al duodécimo (así lo dice PSA-RE para otras), y los tres
        // últimos de 21 FE. Probar los dos lugares no confunde: tiene que ser un número de diez cifras que esté en la tabla, en ese tipo de computadora
        public static PiezaPsa De(string tipo, byte[] d80, byte[] dFE)
        {
            PiezaPsa x; if (d80 != null && d80.Length >= 5 && (tabla.TryGetValue(tipo + ":" + Hexa(d80, 0, 5), out x) || (d80.Length >= 12 && tabla.TryGetValue(tipo + ":" + Hexa(d80, 7, 5), out x)))) return x;
            return dFE != null && dFE.Length >= 24 && tabla.TryGetValue(tipo + ":" + Hexa(dFE, 21, 3).TrimStart('0'), out x) ? x : null;
        }
        public static string Numero(byte[] d80) { return d80 == null || d80.Length < 5 ? "" : Hexa(d80, 0, 5); }
        static string Hexa(byte[] d, int i, int n) { return BitConverter.ToString(d, i, n).Replace("-", ""); }

        // La cuenta de arranques, de lo que contestó. -1: no la trae
        public static int Arranques(PiezaPsa p, byte[] d)
        {
            if (p == null || p.PideArranques.Length == 0 || d == null || d.Length != p.Largo) return -1;
            int n = 0; for (int i = 0; i < p.Cuantos; i++) n = n * 256 + d[p.Desde + i]; return n;
        }

        // Cuándo cargaron el programa del motor por última vez: día, mes y año, en el mismo lugar en las seis computadoras de motor donde PSA-RE lo dice. En un 208 y un C3 dio una fecha posible
        static readonly string[] DiceFecha = { "EDC16C3", "EDC17CP42", "ME749_EC5", "V344", "V345", "V46" };
        public static DateTime Programada(PiezaPsa p, byte[] dFE)
        {
            if (p == null || dFE == null || dFE.Length != 24 || Array.IndexOf(DiceFecha, p.Computadora) < 0) return DateTime.MinValue; DateTime f;
            return DateTime.TryParseExact(dFE[13].ToString("00") + dFE[14].ToString("00") + "20" + dFE[15].ToString("00"), "ddMMyyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out f) && f <= DateTime.Now ? f : DateTime.MinValue;
        }

        // Los autos que tienen en común todas las piezas que se reconocieron
        public static List<string> Autos(IEnumerable<PiezaPsa> piezas)
        {
            List<string> r = null; foreach (var p in piezas) { if (p == null) continue; if (r == null) r = new List<string>(p.Autos); else r.RemoveAll(delegate(string a) { return Array.IndexOf(p.Autos, a) < 0; }); }
            return r ?? new List<string>();
        }
    }
}

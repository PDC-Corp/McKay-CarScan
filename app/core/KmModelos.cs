// MCKAY CARSCAN - Antes de ir a ver un auto: en ese modelo y esos años, ¿se van a poder comparar los km?
// Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE).
// Sale de km-modelos.tsv: a qué autos de ese modelo se les preguntó, y qué contestaron. Nunca dice «sí» a secas: casi todos eran de otros países.

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace McKayCarScan
{
    public class KmDeModelo
    {
        public string Marca = "", Modelo = "", Estado = "", Cuales = "", Quien = "", Escrito = "", Fuente = "";
        public int Desde, Hasta;                 // Hasta 0: sigue
        public List<int> Si = new List<int>(), SoloTablero = new List<int>(), No = new List<int>();

        public string Anios { get { return Desde == 0 ? "" : Hasta == 0 ? "Desde " + Desde : Desde == Hasta ? Desde.ToString() : Desde + " a " + Hasta; } }
        public string Titulo
        {
            get
            {
                switch (Estado) { case "si": return "Es probable que sí"; case "aveces": return "A veces sí y a veces no"; case "tablero": return "No hay con qué compararlos"; case "no": return "Es probable que no"; case "mixto": return "Depende de cuál sea"; }
                return "No se sabe";
            }
        }
        public string Texto
        {
            get
            {
                if (Escrito.Length > 0) return Escrito;
                var l = new List<string>(); string quien = Quien.Length > 0 ? ": " + Quien : "";
                if (Si.Count > 0) l.Add((Cuales.IndexOf(" y ", StringComparison.Ordinal) > 0 ? "Los dieron " : "Los dio ") + Cuales + ", " + (Si.Count == 1 ? "en uno de " + Si[0] + quien : "en los de " + Lista(Si) + quien) + ".");
                else if (SoloTablero.Count > 0) l.Add("Los dio solo el tablero, " + (SoloTablero.Count == 1 ? "en uno de " + SoloTablero[0] + quien : "en los de " + Lista(SoloTablero) + quien) + ".");
                if (No.Count == 1) l.Add("A uno de " + No[0] + " se le preguntó y no contestó."); else if (No.Count > 1) l.Add("A los de " + Lista(No) + " se les preguntó y no contestaron.");
                return string.Join(" ", l.ToArray());
            }
        }

        // «2015, 2018 y 2019» · «2013 a 2019» · «2018 y 2020 a 2025»
        public static string Lista(List<int> l)
        {
            var r = new List<string>();
            for (int i = 0; i < l.Count; )
            {
                int j = i; while (j + 1 < l.Count && l[j + 1] == l[j] + 1) j++;
                if (j - i >= 2) r.Add(l[i] + " a " + l[j]); else for (int k = i; k <= j; k++) r.Add(l[k].ToString());
                i = j + 1;
            }
            return r.Count <= 1 ? string.Join("", r.ToArray()) : string.Join(", ", r.GetRange(0, r.Count - 1).ToArray()) + " y " + r[r.Count - 1];
        }
    }

    public static class KmModelos
    {
        static readonly List<KmDeModelo> todos = new List<KmDeModelo>();
        public static IList<KmDeModelo> Todos { get { return todos; } }

        public static void Cargar(string carpeta)
        {
            todos.Clear(); string f = Path.Combine(carpeta, "km-modelos.tsv"); if (!File.Exists(f)) return;
            foreach (var l in File.ReadAllLines(f, Encoding.UTF8))
            {
                var p = l.Split('\t'); int d, h; if (p.Length != 12 || l.StartsWith("#", StringComparison.Ordinal) || !int.TryParse(p[2], out d) || !int.TryParse(p[3], out h)) continue;
                todos.Add(new KmDeModelo { Marca = p[0], Modelo = p[1], Desde = d, Hasta = h, Estado = p[4], Si = Anios(p[5]), Cuales = p[6], SoloTablero = Anios(p[7]), No = Anios(p[8]), Quien = p[9], Escrito = p[10], Fuente = p[11] });
            }
        }
        static List<int> Anios(string t) { var r = new List<int>(); int n; foreach (var x in t.Split(',')) if (int.TryParse(x, out n)) r.Add(n); return r; }

        // Lo que se sabe de ese modelo en esos años. Si quedan más de dos años sin dato, van al final como «No se sabe»: menos que eso es solo cómo se partió la ficha
        public static List<KmDeModelo> De(string marca, string modelo, int desde, int hasta)
        {
            bool todo = desde < 1900; int hoy = DateTime.Today.Year; if (hasta < desde || hasta > hoy) hasta = Math.Max(desde, hoy);
            var r = todos.FindAll(delegate(KmDeModelo k) { return string.Equals(k.Marca, marca, StringComparison.OrdinalIgnoreCase) && string.Equals(k.Modelo, modelo, StringComparison.OrdinalIgnoreCase) && (todo || (k.Desde <= hasta && (k.Hasta == 0 || k.Hasta >= desde))); });
            r.Sort(delegate(KmDeModelo a, KmDeModelo b) { return a.Desde.CompareTo(b.Desde); });
            int faltan = 0; if (!todo) for (int y = desde; y <= hasta; y++) if (!r.Exists(delegate(KmDeModelo k) { return k.Desde <= y && (k.Hasta == 0 || k.Hasta >= y); })) faltan++;
            if (r.Count == 0 || faltan > 2) r.Add(new KmDeModelo { Marca = marca, Modelo = modelo, Escrito = (r.Count == 0 ? "No encontré" : "De los otros años no encontré") + " ninguno que haya contestado. La app se los pregunta igual." });
            return r;
        }
    }
}

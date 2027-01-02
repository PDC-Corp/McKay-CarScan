// MCKAY CARSCAN - DeMarca: datos sueltos que solo dan algunos modelos. SOLO LEE.
// Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE).
// Ford y Chevrolet nuevos: cuánto le queda al aceite. Toyota: cuántos km hizo desde que le desconectaron la batería. Se pregunta nada más que en los modelos y desde los años en que contestó
// un auto de verdad (app\datos\de-marca.tsv): en otro auto, el mismo número puede ser otra cosa. En un Volkswagen, el de Toyota lo es.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace McKayCarScan
{
    public class DatoDeMarca { public string Marca = "", Modelo = "", Que = "", Pide = "", Contesta = "", Pedido = "", Vistos = ""; public int Desde, Largo; public double Lleno; }

    public static class DeMarca
    {
        static readonly CultureInfo ci = new CultureInfo("es-AR");
        public static List<DatoDeMarca> Todos = new List<DatoDeMarca>();
        public const double Tope = 65535;
        public static void Cargar(string carpeta)
        {
            var l = new List<DatoDeMarca>(); string f = Path.Combine(carpeta, "de-marca.tsv"); if (File.Exists(f)) foreach (var x in File.ReadAllLines(f, Encoding.UTF8))
            {
                var p = x.Split('\t'); int d, n; if (x.StartsWith("#", StringComparison.Ordinal) || p.Length < 9 || !int.TryParse(p[2], out d) || !int.TryParse(p[7], out n) || !LectorModulos.SoloLee(p[6]) || !p[6].StartsWith("22", StringComparison.Ordinal)) continue;
                l.Add(new DatoDeMarca { Marca = p[0], Modelo = p[1], Desde = d, Que = p[3], Pide = p[4], Contesta = p[5], Pedido = p[6], Largo = n, Vistos = p[8], Lleno = p.Length > 9 && p[9].Length > 0 ? double.Parse(p[9], CultureInfo.InvariantCulture) : 0 });
            }
            Todos = l;
        }
        // Hace falta saber el modelo y el año. Sin eso no se pregunta. largos: el auto habla con números largos (29 bits)
        public static DatoDeMarca Para(AutoReconocido a, string anioDelChasis, bool largos)
        {
            int an; if (a == null || (!int.TryParse(a.Anio, out an) && !int.TryParse(anioDelChasis, out an))) return null;
            return Todos.Find(delegate(DatoDeMarca x) { return string.Equals(x.Marca, a.Marca, StringComparison.OrdinalIgnoreCase) && (x.Modelo == "*" || (a.Modelo.Length > 0 && string.Equals(x.Modelo, a.Modelo, StringComparison.OrdinalIgnoreCase))) && an >= x.Desde && (x.Pide.Length == 8) == largos; });
        }
        // NaN: no es un número que se pueda creer
        public static double Valor(DatoDeMarca q, byte[] d)
        {
            if (q == null || d == null || d.Length != q.Largo) return double.NaN; double v = 0; foreach (byte b in d) v = v * 256 + b; if (q.Lleno > 0) v = Math.Round(v * 100 / q.Lleno); return q.Que == "aceite" && v > 100 ? double.NaN : v;
        }
        // ¿Ese contador puede ser cierto? Lleno, con menos km en el tablero, no: está sin usar
        public static bool SirveCorte(double corte, double km) { return !double.IsNaN(corte) && !(corte >= Tope && km > 0 && km < Tope); }
        // Marca más que el tablero, y no por poco: las cuentas de dos computadoras nunca dan iguales
        public static bool MasQueElTablero(double corte, double km) { return SirveCorte(corte, km) && corte < Tope && km > 0 && corte > km * 1.05 + 500; }
        static string N(double v) { return v.ToString("N0", ci); }
        public static void Sumar(Revision rv, List<Hallazgo> h)
        {
            double km = rv.Km == null ? double.NaN : rv.Km.Referencia; if (!MasQueElTablero(rv.KmSinCorte, km)) return;
            h.Add(new Hallazgo { Nivel = "info", Titulo = "El motor cuenta más km que los que se ven (a probar)", Certeza = "dudoso", Ficha = "demarca:corte",
                Detalle = "Dice que hizo " + N(rv.KmSinCorte) + " km desde la última vez que le desconectaron la batería, y los km dan " + N(km) + ". No cierra: puede ser el tablero, o una computadora de otro auto. Solo con esto no alcanza: compará con los service y la VTV.",
                Porque = "El dato está en el manual de Toyota. Con qué número se pide sale de un solo lugar, y falta verlo en un auto acá." });
        }
    }

    public partial class Obd
    {
        void LeerDeMarca(Revision rv)
        {
            if (!elm.EsCan) return; var q = DeMarca.Para(rv.Auto, rv.AnioModelo, elm.Es29Bits); if (q == null) return;
            var rep = elm.Canal as CanalRepetido; if (rep != null && !rep.SeGrabo(q.Pide + ">" + q.Pedido)) return;      // las lecturas de antes no lo preguntaban
            bool sabe; if (SeMueve(out sabe) || !sabe) return; var lector = new LectorModulos(this);
            try
            {
                if (!lector.Entrar(q.Pide, q.Contesta)) return; bool igual; double v = DeMarca.Valor(q, lector.Dato(q.Pedido, q.Contesta, out igual)); if (!igual || double.IsNaN(v)) return;
                if (q.Que == "aceite") rv.AceiteQueda = v; else if (q.Que == "corte") rv.KmSinCorte = v;
            }
            finally { lector.Salir(); }
        }
    }
}

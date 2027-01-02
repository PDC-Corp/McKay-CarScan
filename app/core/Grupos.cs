// MCKAY CARSCAN - Grupos: cuáles fallas conviene mirar antes de comprar, cuáles son para arreglar y cuáles quedaron guardadas de antes.
// Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE).
// Es un orden, no un veredicto: la app no dice «compralo» ni «no importa». Sale de dos cosas que dice el auto: qué computadora la guardó, y el número de estado de cada falla (ISO 14229).
// Lo que no se sabe explicar va aparte y lo dice: nunca se lo da por menor.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;

namespace McKayCarScan
{
    public static class Grupos
    {
        public const int Mirar = 1, Arreglar = 2, DeAntes = 3, SinExplicar = 4;
        public static readonly int[] Orden = { Mirar, SinExplicar, Arreglar, DeAntes };
        public static int Lugar(int g) { int i = Array.IndexOf(Orden, g); return i < 0 ? 0 : i; }
        public static string Titulo(int g) { return g == Mirar ? "Para mirar antes de comprar" : g == Arreglar ? "Para arreglar, con menos apuro" : g == DeAntes ? "Guardadas de antes" : "Sin explicación en la app"; }
        public static string Pie(int g)
        {
            return g == Mirar ? "Son del motor, de los frenos, de la dirección o del airbag, o luces de freno." : g == Arreglar ? "Siguen apareciendo, y no son de esas partes."
                : g == DeAntes ? "El auto las guardó, y cuando se leyó no estaban volviendo a aparecer." : "La app no sabe qué quieren decir: no se puede saber si son importantes. Preguntale a un mecánico.";
        }

        // Las que paran, doblan o mueven el auto, y el airbag
        static bool Importa(string tipo) { return tipo == "motor" || tipo == "caja" || LasDemas.DeSeguridad(tipo) || !LasDemas.DeComodidad(tipo) && !LasDemas.EsDeSiempre(tipo); }
        // Una falla que sigue y habla de los frenos, del airbag, de la dirección o del motor también, aunque la haya anotado otra computadora: la carrocería avisa que no se puede hablar con el airbag
        static readonly Regex Freno = new Regex("freno|airbag|\\bABS\\b|dirección (asistida|eléctrica)|ángulo de dirección|dinámica del vehículo|control de estabilidad|\\b(ECM|PCM|TCM)\\b|computadora del motor", RegexOptions.IgnoreCase);
        public static int De(CodigoJunto j)
        {
            if (j.DeLaNorma) return Mirar; bool sigue = false, info = j.Info != null && j.Info.Conocido;
            foreach (var c in j.Casos)
            {
                var e = c.Value; bool volvio = e.Volvio || e.SinEstado && !e.Paso; sigue |= volvio; if (c.Key == "motor" || c.Key == "airbag") return Mirar;
                // Un aviso de que no se pudo hablar con otra computadora, viejo, no es una falla de los frenos
                if (Importa(c.Key) && (volvio || j.Codigo.Length > 0 && j.Codigo[0] != 'U')) return Mirar;
            }
            if (sigue && info && Freno.IsMatch(j.Info.Titulo)) return Mirar;
            return !info ? SinExplicar : sigue ? Arreglar : DeAntes;
        }

        public static int Cuantas(List<CodigoJunto> l, int grupo) { int n = 0; foreach (var j in l) if (De(j) == grupo) n++; return n; }

        // De qué parte es: la computadora que la guardó. Si la guardaron varias, la primera; en el renglón van todas
        public static string Parte(CodigoJunto j) { return j.Donde.Count > 0 ? j.Donde[0] : "Motor"; }
        static readonly string[] Partes = { "Motor", "Caja", "Frenos", "Dirección", "Airbag", "Carrocería" };
        public static int LugarDe(string parte) { for (int i = 0; i < Partes.Length; i++) if (parte.StartsWith(Partes[i], StringComparison.OrdinalIgnoreCase)) return i; return Partes.Length; }
        // En el orden en que se muestran: por grupo y, adentro, las de cada parte juntas, primero el motor. Lo demás queda como vino
        public static List<CodigoJunto> EnOrden(List<CodigoJunto> l)
        {
            var r = new List<CodigoJunto>();
            foreach (int g in Orden)
            {
                var suyas = l.FindAll(delegate(CodigoJunto j) { return De(j) == g; }); var partes = new List<string>(); foreach (var j in suyas) if (!partes.Contains(Parte(j))) partes.Add(Parte(j));
                for (int i = 0; i <= Partes.Length; i++) foreach (var p in partes) if (LugarDe(p) == i) foreach (var j in suyas) if (Parte(j) == p) r.Add(j);
            }
            return r;
        }

        // El título de cada parte dentro de un grupo: «Motor: 3 fallas»
        public static string DeParte(string parte, int cuantas) { return parte + ": " + N(cuantas); }

        // En todos lados se cuenta cada falla, también cuando dos son de lo mismo: así el número es el de la lista
        static string N(int n) { return n == 1 ? "1 falla" : n + " fallas"; }
        // En pocas palabras, para un cuadro o un renglón: lo que conviene mirar primero. El número solo cuando todas son del mismo grupo
        public static string Corto(List<CodigoJunto> j)
        {
            int mirar = Cuantas(j, Mirar), sin = Cuantas(j, SinExplicar), arreglar = Cuantas(j, Arreglar); if (j.Count == 0) return "Sin fallas";
            if (mirar == j.Count || sin == j.Count) return N(j.Count);
            return mirar > 0 ? mirar + " para mirar" : sin > 0 ? sin + " sin explicar" : arreglar > 0 ? arreglar + " para arreglar" : Cuantas(j, DeAntes) + " de antes";
        }
        // El número del menú: lo que hay que mirar o, si no hay nada de eso, lo que no se sabe explicar
        public static int ParaElMenu(List<CodigoJunto> j) { int n = Cuantas(j, Mirar); return n > 0 ? n : Cuantas(j, SinExplicar); }
        // Arriba de la lista de «Fallas»
        public static string Frase(List<CodigoJunto> j)
        {
            int n = Cuantas(j, Mirar); string r = Resto(j, n > 0 ? Mirar : 0); if (n == 0) return j.Count == 0 ? "" : r.Replace("Además hay", "Hay");
            return N(n) + " para mirar antes de comprar." + (r.Length > 0 ? " " + r : "");
        }

        // «Además hay 6 fallas para arreglar con menos apuro y 6 guardadas de antes.» menos: el grupo que ya está en el título
        public static string Resto(List<CodigoJunto> l, int menos)
        {
            var p = new List<string>(); Action<int, string> mas = delegate(int g, string que) { int n = Cuantas(l, g); if (n == 0 || g == menos) return; p.Add((n == 1 ? "una" : n.ToString()) + (p.Count == 0 ? n == 1 ? " falla" : " fallas" : "") + (g == DeAntes ? n == 1 ? " guardada de antes" : " guardadas de antes" : que)); };
            mas(SinExplicar, " que la app no sabe explicar"); mas(Arreglar, " para arreglar con menos apuro"); mas(DeAntes, "");
            return p.Count == 0 ? "" : "Además hay " + (p.Count == 1 ? p[0] : string.Join(", ", p.GetRange(0, p.Count - 1).ToArray()) + " y " + p[p.Count - 1]) + ".";
        }

        // A cada falla de la lista común del motor se le suma lo que el motor dice de ella en su propia lista: cómo está y con cuántos km apareció
        public static void Poner(Revision rv)
        {
            var m = rv.MotorPropio; if (m == null) return;
            foreach (var c in rv.Codigos) if (c.Modulo == "Motor") { var e = m.Errores.Find(delegate(ErrorModulo x) { return x.Codigo == c.Codigo && !x.SinEstado; }); if (e != null) c.E = e; }
        }

        // ¿Es de antes o de después del arreglo que anotó la persona? "": no se sabe
        public static string ConArreglo(ErrorModulo e, double arreglo) { return e == null || double.IsNaN(e.Km) || !(arreglo > 0) ? "" : e.Km < arreglo ? "antes del arreglo" : "después del arreglo"; }
    }

    // Los nombres de las fallas de carrocería y de red de los Ford de ahora. En los de antes, el mismo número quería decir otra cosa: solo valen si la computadora contesta con la norma nueva
    public static class CodigosFord
    {
        public const string Familia = "fordnuevo"; const int DesdeAnio = 2011;
        public static void Poner(Revision rv)
        {
            if (rv.Familia != "ford") return; int anio; if (int.TryParse(rv.AnioModelo, NumberStyles.Integer, CultureInfo.InvariantCulture, out anio) && anio < DesdeAnio) return;
            var l = new List<ModuloLeido>(rv.Modulos); if (rv.Airbag != null) l.Add(rv.Airbag);
            foreach (var m in l) if (!m.Kwp && m.Idioma.Length == 0) foreach (var e in m.Errores) if (e.Info == null || !e.Info.Conocido) { var i = CodigosDb.Buscar(e.Codigo, Familia); if (i.Conocido) e.Info = i; }
        }
    }
}

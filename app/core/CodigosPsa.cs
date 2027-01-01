// MCKAY CARSCAN - Los códigos de falla propios de Peugeot, Citroën y DS. El mismo número puede querer decir otra cosa según qué computadora lo dio.
// Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE).
// Los números salen de PSA-RE (Apache 2.0); lo que dice cada uno está dicho con palabras nuestras. La tabla la arma herramientas/modulos/armar_codigos_psa.py.

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace McKayCarScan
{
    public static class CodigosPsa
    {
        // En el mismo código, lo que dice cada grupo de computadoras. Todas: vale también sin saber cuál es, porque todas las listas que lo tienen dicen lo mismo
        class Dice { public string Titulo = "", Pieza = "", Parte = ""; public bool Todas; public HashSet<string> En = new HashSet<string>(StringComparer.Ordinal); }
        static readonly Dictionary<string, List<Dice>> tabla = new Dictionary<string, List<Dice>>(StringComparer.Ordinal);      // "frenos|C1320"
        public static readonly string[] Tipos = { "motor", "caja", "frenos", "direccion" };      // las únicas que tienen lista
        public static int Cantidad { get { return tabla.Count; } }
        public static IEnumerable<string> Claves { get { return tabla.Keys; } }

        public static void Cargar(string f)
        {
            tabla.Clear(); if (!File.Exists(f)) return;
            foreach (var l in File.ReadAllLines(f, Encoding.UTF8))
            {
                var p = l.Split('\t'); if (p.Length < 5 || l.StartsWith("#", StringComparison.Ordinal)) continue;
                var d = new Dice { Titulo = p[2] }; var q = p[3].Split('|'); if (q.Length == 2) { d.Pieza = q[0]; d.Parte = q[1]; }
                foreach (var c in p[4].Split(' ')) if (c == "*") d.Todas = true; else if (c.Length > 0) d.En.Add(c);
                List<Dice> ya; if (!tabla.TryGetValue(p[0] + "|" + p[1], out ya)) tabla[p[0] + "|" + p[1]] = ya = new List<Dice>(); ya.Add(d);
            }
        }

        // Con qué se busca: «psa/frenos/ESP81». Si no se sabe qué computadora es, «psa/frenos»
        public static string Familia(string tipo, PiezaPsa p) { return "psa/" + tipo + (p != null && p.Tipo == tipo ? "/" + p.Computadora : ""); }
        public static bool EsDe(string familia) { return familia != null && familia.StartsWith("psa/", StringComparison.Ordinal); }

        static Dice Cual(string codigo, string familia, out bool deEsa)
        {
            deEsa = false; var f = familia.Split('/'); List<Dice> l; if (f.Length < 2 || !tabla.TryGetValue(f[1] + "|" + codigo, out l)) return null;
            if (f.Length > 2) { var d = l.Find(delegate(Dice x) { return x.En.Contains(f[2]); }); if (d != null) { deEsa = true; return d; } }
            return l.Find(delegate(Dice x) { return x.Todas; });
        }

        static InfoCodigo Info(string codigo, string familia, Dice d, bool deEsa)
        {
            return new InfoCodigo { Codigo = codigo, Titulo = d.Titulo, Conocido = true, Familia = familia, Confirmado = deEsa ? "computadora" : "todas",
                QueEs = "Es un código propio de Peugeot, Citroën y DS. " + (deEsa ? "El significado sale de la lista de esa misma computadora: la app la reconoció por su número de pieza." : "No se pudo saber qué computadora es, pero todas las listas que lo tienen dicen lo mismo.") };
        }

        // null: no está, o cada computadora lo usa para otra cosa y no se sabe cuál es la de este auto
        public static InfoCodigo Buscar(string codigo, string familia) { bool deEsa; var d = Cual(codigo, familia, out deEsa); return d == null ? null : Info(codigo, familia, d, deEsa); }
        public static string[] Pieza(string codigo, string familia) { bool deEsa; var d = Cual(codigo, familia, out deEsa); return d == null || d.Pieza.Length == 0 ? null : new[] { d.Pieza, d.Parte }; }
        // Está en la lista, pero con más de un significado
        public static bool Depende(string codigo, string familia) { var f = (familia ?? "").Split('/'); return f.Length > 1 && f[0] == "psa" && tabla.ContainsKey(f[1] + "|" + codigo) && Buscar(codigo, familia) == null; }

        // Buscado a mano, sin un auto: todo lo que puede querer decir, cada cosa una sola vez, y en qué computadoras
        public static List<InfoCodigo> Todos(string codigo)
        {
            var r = new List<InfoCodigo>();
            foreach (var t in Tipos)
            {
                List<Dice> l; if (!tabla.TryGetValue(t + "|" + codigo, out l)) continue;
                foreach (var d in l)
                {
                    string una = ""; foreach (var c in d.En) { una = c; break; } if (una.Length == 0 && l.Count > 1) continue;      // lo que tienen en común ya está dicho en las demás
                    if (!r.Exists(delegate(InfoCodigo x) { return x.Titulo == d.Titulo; })) r.Add(Info(codigo, "psa/" + t + (una.Length > 0 ? "/" + una : ""), d, una.Length > 0));
                }
            }
            foreach (var i in r) i.QueEs = "Es un código propio de Peugeot, Citroën y DS" + (r.Count > 1 ? ". Según qué computadora lo dé, puede querer decir otra cosa: por eso aparece más de una vez." : ", dado por la computadora " + Cuales(i) + ".");
            return r;
        }
        // Las computadoras que usan ese número para decir eso: «de los frenos y de la dirección»
        static string Cuales(InfoCodigo i)
        {
            var q = new List<string>(); foreach (var t in Tipos) { List<Dice> l; if (tabla.TryGetValue(t + "|" + i.Codigo, out l) && l.Exists(delegate(Dice x) { return x.Titulo == i.Titulo; })) q.Add(De(t)); }
            return q.Count < 2 ? string.Join("", q.ToArray()) : string.Join(", ", q.GetRange(0, q.Count - 1).ToArray()) + " y " + q[q.Count - 1];
        }
        static string De(string tipo) { return tipo == "motor" ? "del motor" : tipo == "caja" ? "de la caja" : tipo == "frenos" ? "de los frenos" : "de la dirección"; }
        public static string DeQuien(InfoCodigo i) { string c = Cuales(i); return "Peugeot, Citroën, DS" + (c.Length > 0 ? " (computadora " + c + ")" : ""); }

        // Las fallas de una revisión: cada una, con la lista de la computadora que la dio
        public static void Poner(Revision rv)
        {
            if (rv.Familia != "psa") return;
            foreach (var m in rv.Modulos) foreach (var e in m.Errores) if (e.Info == null || !e.Info.Conocido) e.Info = CodigosDb.Buscar(e.Codigo, m.Idioma.Length > 0 ? m.Idioma : Familia(m.Tipo, m.Pieza));
            if (rv.MotorPropio != null) foreach (var e in rv.MotorPropio.Errores) if (e.Info == null || !e.Info.Conocido) e.Info = CodigosDb.Buscar(e.Codigo, rv.FamiliaDe("motor"));
        }
        // De un auto copiado: qué computadora es la que contestó ahí, por el número de pieza que quedó en la copia
        public static string DeCopia(string contesta, Dictionary<string, Intercambio> ya)
        {
            string en = contesta == "7E8" ? "688" : contesta == "7E9" ? "689" : contesta; var d = ModulosDb.De("psa").Find(delegate(DireccionModulo x) { return x.Contesta == en; }); if (d == null) return "psa";
            return Familia(d.Tipo, PiezasPsa.De(d.Tipo, Dio(ya, en + "|2180") ?? Dio(ya, en + "|22F080"), Dio(ya, en + "|21FE") ?? Dio(ya, en + "|22F0FE")));
        }
        static byte[] Dio(Dictionary<string, Intercambio> ya, string que) { Intercambio i; return ya.TryGetValue(que, out i) && i.Caso == Caso.Contesto ? i.Dato : null; }

        // Dos computadoras dieron el mismo número y cada una lo usa para otra cosa: se dicen las dos
        public static InfoCodigo LosDos(InfoCodigo a, InfoCodigo b, string donde)
        {
            return new InfoCodigo { Codigo = a.Codigo, Titulo = a.Titulo + ". En " + donde + ": " + b.Titulo, Conocido = true, Familia = a.Familia, Confirmado = a.Confirmado, Gravedad = a.Gravedad, QueEs = a.QueEs };
        }
    }
}

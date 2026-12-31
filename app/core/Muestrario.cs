// MCKAY CARSCAN - Pantalla «Piezas»: todas las imágenes de piezas que tiene la app, sin que haga falta un auto.
// Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE).
// Es solo un muestrario: el color lo elige la persona. Lo que avisa un auto se ve en «Revisar el auto» (Piezas.cs).

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace McKayCarScan
{
    public class FichaPieza
    {
        public string Id = "", Grupo = "", Titulo = "", Que = "";
        public List<ParteVista> Partes = new List<ParteVista>();
    }

    public static class Muestrario
    {
        static readonly List<FichaPieza> lista = new List<FichaPieza>();
        public static IList<FichaPieza> Todas { get { return lista; } }

        // Después de Piezas.Cargar
        public static void Cargar(string carpeta)
        {
            lista.Clear();
            string f = Path.Combine(carpeta, "muestrario.tsv");
            if (!File.Exists(f)) return;
            foreach (var l in File.ReadAllLines(f, Encoding.UTF8))
            {
                var p = l.Split('\t');
                if (p.Length < 4 || l.StartsWith("#", StringComparison.Ordinal) || !Piezas.Hay(p[1])) continue;
                var x = new FichaPieza { Grupo = p[0], Id = p[1], Titulo = p[2], Que = p[3] };
                foreach (var r in File.ReadAllLines(Path.Combine(Piezas.Carpeta, p[1] + ".txt")))
                {
                    var q = r.Split(' ');
                    if (q.Length >= 8 && q[0] != "block" && !x.Partes.Exists(delegate(ParteVista v) { return v.Id == q[0]; })) x.Partes.Add(new ParteVista { Id = q[0], Nombre = Nombre(x, q[0]) });
                }
                lista.Add(x);
            }
        }

        public static FichaPieza Buscar(string id) { return lista.Find(delegate(FichaPieza x) { return x.Id == id; }); }

        public static List<FichaPieza> Filtrar(string texto)
        {
            var pal = Llano(texto).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            return lista.FindAll(delegate(FichaPieza x)
            {
                var b = new StringBuilder(x.Grupo + " " + x.Titulo + " " + x.Que); foreach (var p in x.Partes) b.Append(' ').Append(p.Nombre);
                string c = Llano(b.ToString()); foreach (var p in pal) if (c.IndexOf(p, StringComparison.Ordinal) < 0) return false; return true;
            });
        }
        public static string Llano(string t)
        {
            var b = new StringBuilder();
            foreach (char c in (t ?? "").Normalize(NormalizationForm.FormD)) if (System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.NonSpacingMark) b.Append(char.ToLowerInvariant(c));
            return b.ToString();
        }

        static string Nombre(FichaPieza x, string id)
        {
            if (id.StartsWith("cil", StringComparison.Ordinal)) return "Cilindro " + id.Substring(3);
            if (id.StartsWith("iny", StringComparison.Ordinal)) return "Inyector " + id.Substring(3);
            if (id == "riel") return "Riel de combustible";
            if (x.Id.StartsWith("motor-v", StringComparison.Ordinal)) return (id[0] == 'a' ? "Atrás " : "Adelante ") + id[1];
            if (x.Id.StartsWith("escape", StringComparison.Ordinal))
            {
                if (id[0] == 'c') return x.Partes.Exists(delegate(ParteVista p) { return p.Id == "c1"; }) || x.Id == "escape3" || x.Id == "escape4" ? "Catalizador " + id[1] : "Catalizador";
                return Piezas.NombreDeSonda(id, x.Id);
            }
            return Piezas.NombreDeParte(x.Id, id) ?? x.Titulo;
        }

        // Los códigos que prenden esa parte; con parte vacía, los de toda la pieza
        public static List<string> Codigos(string id, string parte)
        {
            var x = Buscar(id); var r = new List<string>();
            if (x == null || id.StartsWith("motor-v", StringComparison.Ordinal)) return r;
            foreach (var c in Piezas.Codigos)
            {
                if (c.IndexOf('|') >= 0) continue;
                var q = Piezas.DeCodigo(c, "");
                bool va;
                if (id.StartsWith("motor-", StringComparison.Ordinal)) va = q[0] == "motor" && Es(x, q[1], parte);
                else if (id.StartsWith("escape", StringComparison.Ordinal)) va = (q[0] == "sonda" || q[0] == "catalizador") && Es(x, q[1], parte);
                else if (id == "correa") va = q[0] == "distribucion" && q[1] == "cadena";      // para el auto es lo mismo: nombra la distribución
                else if (id == "inyector") va = q[0] == "inyeccion" && q[1].StartsWith("iny", StringComparison.Ordinal);
                else if (id.StartsWith("inyeccion", StringComparison.Ordinal)) va = q[0] == "inyeccion" && Es(x, q[1], parte);
                else va = q[0] == id && (x.Partes.Count == 1 || (parte.Length == 0 && q[1] == "*") || Es(x, q[1], parte));
                if (va) r.Add(c);
            }
            r.Sort(StringComparer.Ordinal);
            return r;
        }
        static bool Es(FichaPieza x, string deLaTabla, string parte) { return parte.Length > 0 ? deLaTabla == parte : x.Partes.Exists(delegate(ParteVista p) { return p.Id == deLaTabla; }); }

        // Para dibujarla grande: «color» es problema, atencion, ok o "" (apagada); «parte» vacía, todas
        public static PiezaVista Armar(string id, string parte, string color)
        {
            var x = Buscar(id); if (x == null) return null;
            var v = new PiezaVista { Id = id, Titulo = x.Titulo, Imagen = id, Nivel = color.Length > 0 ? color : "ok" };
            foreach (var p in x.Partes) v.Partes.Add(new ParteVista { Id = p.Id, Nombre = p.Nombre, Nivel = parte.Length == 0 || parte == p.Id ? color : "" });
            return v;
        }
    }
}

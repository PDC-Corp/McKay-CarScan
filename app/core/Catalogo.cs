// MCKAY CARSCAN - Pantalla «Autos»: todas las imágenes agrupadas por modelo y el listado de ARCA con buscador.
// Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE).
// El listado es el oficial de ARCA para Bienes Personales (app\datos\arca.tsv): el valor es el fiscal, no el precio de mercado.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Media;

namespace McKayCarScan
{
    public class CartaAuto
    {
        public string Id { get; set; }
        public string Titulo { get; set; }
        public string Pie { get; set; }
        public string Nota { get; set; }
        public string Etiqueta { get { return "auto|" + Id; } }
        public ImageSource Foto { get { return Imagenes.Miniatura(Id); } }
        public ImageSource Dentro { get { return AutoPorDentro.Chica(Id, "", "g"); } }      // al pasar el mouse
    }

    public class GrupoAutos
    {
        public string Titulo { get; set; }
        public string Cuenta { get; set; }
        public List<CartaAuto> Autos { get; set; }
    }

    public class VersionArca
    {
        public string Marca { get; set; }
        public string Modelo { get; set; }
        public string Version { get; set; }
        public string Carroceria { get; set; }
        public int Desde { get; set; }
        public int Hasta { get; set; }
        public long Valor { get; set; }          // del año elegido o, si no, el más nuevo que tenga
        public int AnioValor { get; set; }
        public string ValorTexto { get { return Valor > 0 ? "$ " + Valor.ToString("N0", Catalogo.Es) : "—"; } }
        public string Anios { get { return Desde == Hasta ? Desde.ToString() : Desde + " - " + Hasta; } }
        public string AnioValorTexto { get { return AnioValor > 0 ? AnioValor.ToString() : ""; } }
        internal long[] Valores; internal string Clave;
        internal long ValorDe(int anio) { int i = Catalogo.UltimoAnio - anio; return i >= 0 && i < Valores.Length ? Valores[i] : 0; }
    }

    public static class Catalogo
    {
        public const int UltimoAnio = 2025, PrimerAnio = 2001;
        internal static readonly CultureInfo Es = new CultureInfo("es-AR");
        static List<VersionArca> arca = new List<VersionArca>();
        public static int CantidadArca { get { return arca.Count; } }

        // Sin tildes y en minúscula, para buscar "citroen" y encontrar "Citroën"
        public static string Llano(string t)
        {
            var b = new StringBuilder();
            foreach (char c in (t ?? "").Normalize(NormalizationForm.FormD)) if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) b.Append(char.ToLowerInvariant(c));
            return b.ToString();
        }
        static bool Tiene(string clave, string[] palabras) { foreach (var p in palabras) if (clave.IndexOf(p, StringComparison.Ordinal) < 0) return false; return true; }
        static string[] Palabras(string texto) { return Llano(texto).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries); }

        // ---- Imágenes -------------------------------------------------------------------------------------
        public static List<string> MarcasConImagen()
        {
            var h = new SortedSet<string>(StringComparer.CurrentCultureIgnoreCase);
            foreach (var a in Imagenes.Visibles) if (a.EsMarca.Length > 0) h.Add(a.EsMarca);
            return new List<string>(h);
        }

        public static List<GrupoAutos> Grupos(string texto, string marca)
        {
            var pal = Palabras(texto);
            var l = new List<AutoImagen>();
            foreach (var a in Imagenes.Visibles)
                if (a.EsMarca.Length > 0 && (string.IsNullOrEmpty(marca) || a.EsMarca == marca) && Tiene(Llano(a.EsMarca + " " + a.EsModelo + " " + a.EsAnios + " " + a.Modelo), pal)) l.Add(a);
            l.Sort(delegate(AutoImagen a, AutoImagen b)
            {
                int c = string.Compare(a.EsMarca + " " + a.EsModelo, b.EsMarca + " " + b.EsModelo, StringComparison.CurrentCultureIgnoreCase);
                if (c == 0) c = a.EsDesde.CompareTo(b.EsDesde);
                return c != 0 ? c : string.CompareOrdinal(a.Id, b.Id);
            });
            var r = new List<GrupoAutos>(); GrupoAutos g = null;
            foreach (var a in l)
            {
                string t = a.EsMarca + " " + a.EsModelo;
                if (g == null || g.Titulo != t) { g = new GrupoAutos { Titulo = t, Autos = new List<CartaAuto>() }; r.Add(g); }
                g.Autos.Add(new CartaAuto { Id = a.Id, Titulo = a.EsDesde < 1900 ? a.EsNota : a.AniosTexto + (a.EsNota.Length > 0 ? " · " + a.EsNota : ""), Pie = a.Aparte ? "Carimagery" : "Propia (modelo 3D)" });
            }
            foreach (var x in r) x.Cuenta = x.Autos.Count == 1 ? "1 imagen" : x.Autos.Count + " imágenes";
            return r;
        }

        // Todas seguidas, para la grilla: el nombre del auto y sus años
        public static List<CartaAuto> Cartas(string texto, string marca)
        {
            var r = new List<CartaAuto>();
            foreach (var g in Grupos(texto, marca)) foreach (var x in g.Autos) { var a = Imagenes.Buscar(x.Id); r.Add(new CartaAuto { Id = x.Id, Titulo = g.Titulo, Pie = a.EsDesde < 1900 ? "" : a.AniosTexto, Nota = a.EsNota.Length > 0 && a.EsDesde >= 1900 ? " · " + a.EsNota : a.EsNota }); }
            return r;
        }

        // Modelos de la lista de la app que todavía no tienen ninguna imagen: muestran una silueta. Una versión de otro país cuenta: se muestra y se dice
        public static List<string> SinImagenPropia()
        {
            var r = new List<string>();
            foreach (var ma in Modelos.Marcas()) foreach (var mo in Modelos.ModelosDe(ma))
            {
                bool hay = false;
                foreach (var a in Imagenes.Todas) if (a.EsMarca == ma && a.EsModelo == mo) { hay = true; break; }
                if (!hay) r.Add(ma + " " + mo);
            }
            return r;
        }

        // ---- Listado de ARCA ------------------------------------------------------------------------------
        public static void CargarArca(string archivo)
        {
            var l = new List<VersionArca>();
            if (File.Exists(archivo))
                foreach (var f in File.ReadAllLines(archivo, Encoding.UTF8))
                {
                    var p = f.Split('\t');
                    if (p.Length < 7 || f.StartsWith("#")) continue;
                    int d, h; int.TryParse(p[4], out d); int.TryParse(p[5], out h);
                    var v = p[6].Split(';'); var n = new long[v.Length];
                    for (int i = 0; i < v.Length; i++) long.TryParse(v[i], NumberStyles.Integer, CultureInfo.InvariantCulture, out n[i]);
                    l.Add(new VersionArca { Marca = p[0], Modelo = p[1], Version = p[2], Carroceria = p[3], Desde = d, Hasta = h, Valores = n, Clave = Llano(p[0] + " " + p[1] + " " + p[2]) });
                }
            arca = l;
        }

        public static List<string> Distintos(string que, string marca)
        {
            var h = new SortedSet<string>(StringComparer.CurrentCultureIgnoreCase);
            foreach (var v in arca) if (string.IsNullOrEmpty(marca) || v.Marca == marca) h.Add(que == "marca" ? v.Marca : que == "modelo" ? v.Modelo : v.Carroceria);
            return new List<string>(h);
        }

        // anio 0 = cualquiera
        public static List<VersionArca> Buscar(string texto, string marca, string modelo, int anio, string carroceria)
        {
            var pal = Palabras(texto); var r = new List<VersionArca>();
            foreach (var v in arca)
            {
                if (!string.IsNullOrEmpty(marca) && v.Marca != marca) continue;
                if (!string.IsNullOrEmpty(modelo) && v.Modelo != modelo) continue;
                if (!string.IsNullOrEmpty(carroceria) && v.Carroceria != carroceria) continue;
                if (anio > 0 && (anio < v.Desde || anio > v.Hasta)) continue;
                if (!Tiene(v.Clave, pal)) continue;
                v.Valor = 0; v.AnioValor = 0;
                if (anio > 0) { v.Valor = v.ValorDe(anio); v.AnioValor = v.Valor > 0 ? anio : 0; }
                else for (int i = 0; i < v.Valores.Length; i++) if (v.Valores[i] > 0) { v.Valor = v.Valores[i]; v.AnioValor = UltimoAnio - i; break; }
                r.Add(v);
            }
            return r;
        }
    }
}

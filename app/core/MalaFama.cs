// MCKAY CARSCAN - Pantalla «Mala fama»: autos con una falla que se repite, según dueños, talleres y prensa.
// Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE).
// Es la fama del modelo: no dice nada de un auto en particular y no cambia el semáforo. El aviso al revisar un auto está en Avisos.cs.
// Tablas: app\datos\fama.tsv (las fallas, con quién lo cuenta y dónde leerlo) y app\datos\fama-autos.tsv (a qué autos les toca).

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace McKayCarScan
{
    public class FallaFama
    {
        public string Id = "", Tipo = "", Corta = "", Falla = "", Mirar = "", SoloSi = "", De = "", Ademas = "", Quien = "", Revisado = "";
        public string Pieza = "", Imagen = "", Parte = "";      // qué se prende en el dibujo (fama-piezas.tsv)
        public bool DeAca;      // hay casos o prensa de Argentina; si no, se cuenta casi todo afuera
        public string[] Enlaces = new string[0];
    }

    public class AutoFama
    {
        public FallaFama Falla;
        public string Marca = "", Modelo = "", Version = "", Carroceria = "";
        public string Motor = "";       // qué motores de motores.tsv la pueden tener
        public bool Alcanza;            // con saber el motor ya está; si no, falta algo que el auto no dice (la caja)
        public int Desde, Hasta;
        public string Id { get { return Falla.Id + "|" + Marca + "|" + Modelo; } }
        public string Etiqueta { get { return "fama|" + Id; } }
        public string Titulo { get { return Marca + " " + Modelo; } }
        public string Corta { get { return Falla.Corta; } }
        // La tabla se armó con años hasta 2025: de esos no se sabe si terminaron
        public string Anios { get { return Hasta >= MalaFama.SigueHasta ? "desde " + Desde : Desde + " a " + Hasta; } }
        public string VerAfuera { get { return Falla.DeAca ? "Collapsed" : "Visible"; } }
        public string Pie { get { return Version + " · " + Anios; } }
        public string Imagen { get; set; }
        public bool OtrosAnios { get; set; }      // la foto es del mismo modelo, pero de años que no son estos
        public string Zona { get { return Falla.Pieza == "eje" ? "atras" : Repaso.TarjetaDe(Falla.Pieza); } }      // en qué parte del auto va el punto
    }

    public class GrupoFama
    {
        public string Titulo { get; set; }
        public string Cuenta { get; set; }
        public List<AutoFama> Autos { get; set; }
    }

    public static class MalaFama
    {
        // En fama-autos.tsv, un renglón que llega hasta este año quiere decir «y sigue». Va aparte del último año de la lista de ARCA: cuando salga la nueva, esto no cambia
        public const int SigueHasta = 2025;
        static readonly List<AutoFama> lista = new List<AutoFama>();
        public static IList<AutoFama> Todos { get { return lista; } }

        // Después de Imagenes.Cargar
        public static void Cargar(string carpeta)
        {
            lista.Clear();
            var fallas = new Dictionary<string, FallaFama>();
            foreach (var p in Filas(Path.Combine(carpeta, "fama.tsv"), 10))
                fallas[p[0]] = new FallaFama { Id = p[0], Tipo = p[1], DeAca = p[2] == "si", Corta = p[3], Falla = p[4], Mirar = p[5], SoloSi = p[6], Quien = p[7], Enlaces = p[8].Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries), Revisado = p[9], De = p.Length > 11 ? p[10] : "", Ademas = p.Length > 11 ? p[11] : "" };
            foreach (var p in Filas(Path.Combine(carpeta, "fama-piezas.tsv"), 4)) { FallaFama f; if (fallas.TryGetValue(p[0], out f)) { f.Pieza = p[1]; f.Imagen = p[2]; f.Parte = p[3]; } }
            foreach (var p in Filas(Path.Combine(carpeta, "fama-autos.tsv"), 7))
            {
                FallaFama f; int d, h;
                if (!fallas.TryGetValue(p[0], out f) || !int.TryParse(p[4], out d) || !int.TryParse(p[5], out h)) continue;
                var a = new AutoFama { Falla = f, Marca = p[1], Modelo = p[2], Version = p[3], Desde = d, Hasta = h, Carroceria = p[6], Motor = p.Length > 8 ? p[7] : "", Alcanza = p.Length > 8 && p[8] == "si" };
                a.Imagen = ImagenDe(a); lista.Add(a);
            }
            // Al final, las marcas de las que solo hay casos de afuera; y dentro de cada marca, lo mismo
            var deAca = new HashSet<string>(); foreach (var x in lista) if (x.Falla.DeAca) deAca.Add(x.Marca);
            lista.Sort(delegate(AutoFama a, AutoFama b)
            {
                int c = deAca.Contains(b.Marca).CompareTo(deAca.Contains(a.Marca));
                if (c == 0) c = string.Compare(a.Marca, b.Marca, StringComparison.CurrentCultureIgnoreCase);
                if (c == 0) c = b.Falla.DeAca.CompareTo(a.Falla.DeAca);
                if (c == 0) c = string.Compare(a.Modelo, b.Modelo, StringComparison.CurrentCultureIgnoreCase);
                if (c == 0) c = a.Desde.CompareTo(b.Desde);
                return c != 0 ? c : string.CompareOrdinal(a.Falla.Id, b.Falla.Id);
            });
        }

        static List<string[]> Filas(string archivo, int columnas)
        {
            var r = new List<string[]>();
            if (File.Exists(archivo))
                foreach (var l in File.ReadAllLines(archivo, Encoding.UTF8)) { var p = l.Split('\t'); if (p.Length >= columnas && !l.StartsWith("#", StringComparison.Ordinal)) r.Add(p); }
            return r;
        }

        // Para cada año, la imagen que la app le pone a ese auto. Se usa la que más se repite, si es justo ese modelo de esos años y cubre al menos un tercio.
        // Si no, la del mismo modelo con los años más cercanos (y la pantalla lo dice). El símbolo, solo si de ese modelo no hay ninguna: nunca otro auto
        static string ImagenDe(AutoFama x)
        {
            var veces = new Dictionary<string, int>(); string mejor = "";
            for (int anio = x.Desde; anio <= x.Hasta; anio++)
            {
                string id = Imagenes.DelModelo(x.Marca, x.Modelo, anio, x.Carroceria);
                if (Imagenes.Parecido(id, x.Marca, x.Modelo, anio, x.Carroceria) != "exacto") continue;
                int n; veces.TryGetValue(id, out n); veces[id] = n + 1;
                if (mejor.Length == 0 || veces[id] > veces[mejor]) mejor = id;
            }
            if (mejor.Length > 0 && veces[mejor] * 3 >= x.Hasta - x.Desde + 1) return mejor;
            string cerca = mejor.Length > 0 ? mejor : Imagenes.MasCercana(x.Marca, x.Modelo, (x.Desde + x.Hasta) / 2, x.Carroceria);
            var im = Imagenes.Buscar(cerca); x.OtrosAnios = im != null && (im.EsDesde > x.Hasta || im.EsHasta < x.Desde); return cerca.Length > 0 ? cerca : Imagenes.SinModelo;
        }

        public static AutoFama Buscar(string id) { return lista.Find(delegate(AutoFama x) { return x.Id == id; }); }

        // Lo que se cuenta de ese mismo modelo, además de esta falla
        public static List<AutoFama> Otras(AutoFama y) { return lista.FindAll(delegate(AutoFama x) { return x != y && x.Marca == y.Marca && x.Modelo == y.Modelo; }); }

        public static List<string> Marcas()
        {
            var r = new List<string>();
            foreach (var x in lista) if (!r.Contains(x.Marca)) r.Add(x.Marca);
            r.Sort(StringComparer.CurrentCultureIgnoreCase);
            return r;
        }

        // Cada palabra tiene que estar. Si así no aparece nada, un número como 2016 se toma como año: primero va el modelo, por el Peugeot 2008
        public static List<AutoFama> Filtrar(string texto, string marca, string tipo)
        {
            var pal = Catalogo.Llano(texto).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            var r = Filtrar(pal, marca, tipo, false);
            return r.Count > 0 ? r : Filtrar(pal, marca, tipo, true);
        }
        // Desde el principio de una palabra: «mini» es el Mini, no «aluminio»
        static bool Empieza(string texto, string p)
        {
            for (int i = texto.IndexOf(p, StringComparison.Ordinal); i >= 0; i = texto.IndexOf(p, i + 1, StringComparison.Ordinal)) if (i == 0 || !char.IsLetterOrDigit(texto[i - 1])) return true;
            return false;
        }
        static List<AutoFama> Filtrar(string[] pal, string marca, string tipo, bool conAnios)
        {
            return lista.FindAll(delegate(AutoFama x)
            {
                if ((!string.IsNullOrEmpty(marca) && x.Marca != marca) || (!string.IsNullOrEmpty(tipo) && x.Falla.Tipo != tipo)) return false;
                string c = Catalogo.Llano(x.Titulo + " " + x.Version + " " + x.Corta + " " + x.Falla.Falla);
                foreach (var p in pal)
                {
                    int anio;
                    if (Empieza(c, p)) continue;
                    if (conAnios && p.Length == 4 && int.TryParse(p, out anio) && anio >= x.Desde && (anio <= x.Hasta || x.Hasta >= MalaFama.SigueHasta)) continue;
                    return false;
                }
                return true;
            });
        }

        public static List<GrupoFama> Grupos(List<AutoFama> autos)
        {
            var r = new List<GrupoFama>(); GrupoFama g = null;
            foreach (var x in autos)
            {
                if (g == null || g.Titulo != x.Marca) { g = new GrupoFama { Titulo = x.Marca, Autos = new List<AutoFama>() }; r.Add(g); }
                g.Autos.Add(x);
            }
            foreach (var x in r) x.Cuenta = Modelos(x.Autos);
            return r;
        }

        // Un auto con dos fallas se cuenta una sola vez
        public static string Modelos(List<AutoFama> autos)
        {
            var h = new HashSet<string>(); foreach (var x in autos) h.Add(x.Titulo);
            return h.Count == 1 ? "1 auto" : h.Count + " autos";
        }
    }
}

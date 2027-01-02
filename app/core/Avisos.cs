// MCKAY CARSCAN - Avisos del modelo: campañas de revisión de la marca (por el chasis) y mala fama.
// Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE).
// No salen de lo que se leyó del auto: van aparte, nunca se mezclan entre sí y no cambian el semáforo.
// Estar en el rango de una campaña NO quiere decir que el auto esté afectado: los números no son consecutivos.
// Tablas: app\datos\campanas.tsv, app\datos\consultas.tsv y app\datos\fama-autos.tsv (columnas motor y alcanza).

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace McKayCarScan
{
    public class Campana
    {
        public string Id = "", Grupo = "", Marca = "", SoloSi = "", Corta = "", Falla = "", Aviso = "", Consulta = "", Telefono = "", Revisado = "";
        public string[] Modelos = new string[0], Principios = new string[0];
        public List<string[]> Rangos = new List<string[]>();
        public int Desde, Hasta;
        public bool Alcanza;        // el principio del chasis y el rango ya dicen qué modelo es
        public bool Oficial;        // se leyó en la página de la marca o del Estado. Si no, es el aviso copiado por la prensa
        public string Titulo { get { return Marca + " " + string.Join(" o ", Modelos); } }
        public string Anios { get { return Desde == Hasta ? Desde.ToString() : Desde + " a " + Hasta; } }
    }

    // La página de cada marca que contesta con el chasis: es la única que sabe si a ese auto le toca
    public class ConsultaMarca
    {
        public string Marca = "", Pagina = "", Pide = "";
        public bool SoloTakata;     // la página es nada más que para esos airbags
    }

    // Un llamado que se cargó después de la última lectura de un auto guardado
    public class LlamadoNuevo
    {
        public string Auto = "", Clave = "", Que = "", Pagina = "";
        public EntradaHistorial Lectura;      // la última que se puede volver a abrir. null: no hay ninguna
        public DateTime Fecha;
        public List<string> Ids = new List<string>();
    }

    public class AvisoModelo
    {
        public string Tipo = "";        // campana / fama
        public string Id = "", Titulo = "", Texto = "", Condicion = "", Porque = "", Quien = "", Boton = "", Ir = "", Boton2 = "", Ir2 = "";
        public int Orden;               // primero lo más seguro
        public string Resumen { get { return Titulo + (Condicion.Length > 0 ? ". " + Condicion : "."); } }
    }

    public static class Avisos
    {
        static readonly List<Campana> campanas = new List<Campana>();
        public static IList<Campana> Campanas { get { return campanas; } }

        public static void Cargar(string carpeta)
        {
            campanas.Clear(); CargarConsultas(Path.Combine(carpeta, "consultas.tsv"));
            string f = Path.Combine(carpeta, "campanas.tsv");
            if (!File.Exists(f)) return;
            foreach (var l in File.ReadAllLines(f, Encoding.UTF8))
            {
                var p = l.Split('\t'); int d, h;
                if (p.Length < 17 || l.StartsWith("#", StringComparison.Ordinal) || !int.TryParse(p[4], out d) || !int.TryParse(p[5], out h)) continue;
                var c = new Campana { Id = p[0], Grupo = p[1], Marca = p[2], Modelos = p[3].Split('|'), Desde = d, Hasta = h, Principios = p[6].Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries), Alcanza = p[7] == "si", SoloSi = p[9], Corta = p[10], Falla = p[11], Oficial = p[12] == "oficial", Aviso = p[13], Consulta = p[14], Telefono = p[15], Revisado = p[16] };
                foreach (var r in p[8].Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries)) { var x = r.Split('-'); if (x.Length == 2 && x[0].Length == 8 && x[1].Length == 8) c.Rangos.Add(x); }
                campanas.Add(c);
            }
        }

        // --- La página de cada marca ------------------------------------------------------------------------------
        static readonly List<ConsultaMarca> consultas = new List<ConsultaMarca>();
        static void CargarConsultas(string f)
        {
            consultas.Clear(); if (!File.Exists(f)) return;
            foreach (var l in File.ReadAllLines(f, Encoding.UTF8)) { var p = l.Split('\t'); if (p.Length == 5 && !l.StartsWith("#", StringComparison.Ordinal)) consultas.Add(new ConsultaMarca { Marca = p[0], Pagina = p[1], SoloTakata = p[2] == "takata", Pide = p[3] }); }
        }
        public static IList<ConsultaMarca> Consultas { get { return consultas; } }
        // null: esa marca no tiene, o la que tiene es solo de airbags
        public static ConsultaMarca ConsultaDe(string marca) { return consultas.Find(delegate(ConsultaMarca c) { return !c.SoloTakata && Igual(c.Marca, marca); }); }
        static string PaginaPara(Campana c)
        {
            var x = consultas.Find(delegate(ConsultaMarca q) { return Igual(q.Marca, c.Marca) && (!q.SoloTakata || c.Grupo == "takata"); });
            return x != null ? x.Pagina : c.Consulta;
        }

        // --- Los autos guardados: ¿salió un llamado después de leerlos? ---------------------------------------------
        static string Vistos { get { return Path.Combine(Historial.Carpeta, "llamados-vistos.tsv"); } }
        public static List<LlamadoNuevo> Nuevos(List<AutoHistorial> autos)
        {
            var r = new List<LlamadoNuevo>(); var visto = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            try { if (File.Exists(Vistos)) foreach (var l in File.ReadAllLines(Vistos, Encoding.UTF8)) visto.Add(l); } catch (IOException) { }
            foreach (var a in autos)
            {
                var rv = DelHistorial(a); if (rv == null) continue;
                var toca = DeCampanas(rv); var n = new LlamadoNuevo { Auto = (rv.Auto.Marca + " " + rv.Auto.Modelo).Trim(), Clave = a.Clave, Fecha = a.Ultima.Fecha, Lectura = a.Veces.Find(delegate(EntradaHistorial e) { return e.HayLectura; }) };
                var que = new List<string>();
                foreach (var x in toca)
                {
                    var c = campanas.Find(delegate(Campana q) { return q.Id == x.Id; }); if (c == null || !DespuesDe(c, a.Ultima.Fecha)) continue;
                    if (x.Orden > 1 && AnioDe(rv) == 0) continue;      // sin chasis y sin año, avisaría de más
                    // Ya se le había avisado de lo mismo con otro renglón
                    if (toca.Exists(delegate(AvisoModelo y) { var d = campanas.Find(delegate(Campana q) { return q.Id == y.Id; }); return d != null && d != c && d.Grupo == c.Grupo && !DespuesDe(d, a.Ultima.Fecha); })) continue;
                    bool ya = false; foreach (var v in a.Veces) if (visto.Contains(Path.GetFileName(v.Archivo) + "\t" + c.Id)) ya = true; if (ya) continue;
                    n.Ids.Add(c.Id); if (n.Pagina.Length == 0) n.Pagina = c.Aviso; string t = char.ToLower(x.Titulo[0]) + x.Titulo.Substring(1); if (!que.Contains(t)) que.Add(t);
                }
                if (n.Ids.Count == 0) continue;
                n.Que = que.Count > 2 ? que[0] + ", " + que[1] + " y " + (que.Count - 2) + " más" : string.Join(" y ", que.ToArray()); r.Add(n);
            }
            return r;
        }
        public static void MarcarVisto(LlamadoNuevo n)
        {
            var sb = new StringBuilder(); foreach (var id in n.Ids) sb.Append(n.Clave).Append('\t').Append(id).Append(Environment.NewLine);
            Directory.CreateDirectory(Historial.Carpeta); File.AppendAllText(Vistos, sb.ToString(), new UTF8Encoding(false));
        }
        static bool DespuesDe(Campana c, DateTime lectura) { DateTime d; return DateTime.TryParseExact(c.Revisado, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out d) && d.Date > lectura.Date; }
        // Lo que hace falta para comparar sale del renglón del historial: no se vuelve a abrir la lectura. null: no se sabe qué auto es
        static Revision DelHistorial(AutoHistorial a)
        {
            var m = a.Mejor; if (a.Ultima.Tipo == "manejo" || a.Ultima.EsSimulado || m.Modelo.Length == 0) return null;
            var an = Regex.Match(m.Modelo, " (\\d{4})$"); string titulo = an.Success ? m.Modelo.Substring(0, an.Index) : m.Modelo, marca = "";
            foreach (var c in campanas) if (c.Marca.Length > marca.Length && titulo.StartsWith(c.Marca + " ", StringComparison.OrdinalIgnoreCase)) marca = c.Marca;
            if (marca.Length == 0) return null;
            var rv = new Revision { Fecha = a.Ultima.Fecha, AnioModelo = m.Anio.Length > 0 ? m.Anio : an.Groups[1].Value, Auto = new AutoReconocido { Marca = marca, Modelo = titulo.Substring(marca.Length + 1) } };
            foreach (var e in a.Veces) { rv.Vin = e.Vin; if (SirveElChasis(rv)) break; rv.Vin = ""; }
            return rv;
        }

        // --- El chasis -------------------------------------------------------------------------------------------
        const string LetrasDeAnio = "ABCDEFGHJKLMNPRSTVWXY123456789";
        static readonly Regex ChasisBueno = new Regex("^[A-HJ-NPR-Z0-9]{17}$");

        // Solo un chasis completo, leído sin dudas y sin tapar
        public static bool SirveElChasis(Revision rv)
        {
            string v = (rv.Vin ?? "").Trim().ToUpperInvariant();
            return !rv.VinDudoso && ChasisBueno.IsMatch(v) && !v.EndsWith("0000000", StringComparison.Ordinal);
        }

        static bool Empieza(string vin, string patron)
        {
            if (patron.Length > vin.Length) return false;
            for (int i = 0; i < patron.Length; i++) if (patron[i] != '?' && patron[i] != vin[i]) return false;
            return true;
        }

        // Los últimos 8: letra del año, planta y número. El número arranca de nuevo cada año, por eso no se comparan de corrido
        static bool EntreLosDos(string cola, string desde, string hasta)
        {
            int a = LetrasDeAnio.IndexOf(cola[0]), d = LetrasDeAnio.IndexOf(desde[0]), h = LetrasDeAnio.IndexOf(hasta[0]);
            if (a < 0 || d < 0 || h < 0 || a < d || a > h) return false;
            bool sinPlanta = desde[1] == '?';
            if (!sinPlanta && desde[1] == hasta[1] && cola[1] != desde[1]) return false;
            int corte = sinPlanta || desde[1] == hasta[1] ? 2 : 1;
            string n = cola.Substring(corte);
            if (a == d && string.CompareOrdinal(n, desde.Substring(corte)) < 0) return false;
            if (a == h && string.CompareOrdinal(n, hasta.Substring(corte)) > 0) return false;
            return true;
        }

        public static bool EnRango(Campana c, string vin)
        {
            vin = (vin ?? "").Trim().ToUpperInvariant();
            if (c.Rangos.Count == 0 || !ChasisBueno.IsMatch(vin)) return false;
            if (c.Principios.Length > 0) { if (!Array.Exists(c.Principios, delegate(string p) { return Empieza(vin, p); })) return false; }
            else if (!Vin.Fabricante(vin).StartsWith(c.Marca, StringComparison.OrdinalIgnoreCase)) return false;
            string cola = vin.Substring(9);
            return c.Rangos.Exists(delegate(string[] r) { return EntreLosDos(cola, r[0], r[1]); });
        }

        // --- El auto ---------------------------------------------------------------------------------------------
        static bool Igual(string a, string b) { return string.Equals(a, b, StringComparison.OrdinalIgnoreCase); }
        static bool EsDe(Campana c, AutoReconocido a) { return Igual(a.Marca, c.Marca) && Array.Exists(c.Modelos, delegate(string m) { return Igual(m, a.Modelo); }); }
        static bool NoEsSeguro(AutoReconocido a) { return a.Como.IndexOf("probable", StringComparison.OrdinalIgnoreCase) >= 0; }
        static int AnioDe(Revision rv) { int n; return int.TryParse(rv.AnioModelo, out n) || (rv.EsCopia && int.TryParse(rv.AnioCopia, out n)) ? n : 0; }      // en una copia sin chasis, el año que se anotó al copiarla
        static string Junta(List<string> l) { return l.Count == 0 ? "" : "Le toca solo si " + Unir(l) + "."; }
        static string Unir(List<string> l) { return (l.Count == 1 ? l[0] : string.Join(", ", l.GetRange(0, l.Count - 1).ToArray()) + " y " + l[l.Count - 1]); }

        public static List<AvisoModelo> DeCampanas(Revision rv)
        {
            var r = new List<AvisoModelo>(); var porChasis = new HashSet<string>();
            bool sirve = SirveElChasis(rv); int anio = AnioDe(rv);
            foreach (var c in campanas)
            {
                if (c.Rangos.Count == 0 || !sirve || !EnRango(c, rv.Vin)) continue;
                var si = new List<string>();
                if (!c.Alcanza)
                {
                    if (rv.Auto.Reconocido && !EsDe(c, rv.Auto) && !NoEsSeguro(rv.Auto)) continue;
                    if (!rv.Auto.Reconocido || !EsDe(c, rv.Auto) || NoEsSeguro(rv.Auto)) si.Add("el modelo es " + string.Join(" o ", c.Modelos));
                }
                if (c.SoloSi.Length > 0) si.Add(c.SoloSi);
                porChasis.Add(c.Grupo);
                r.Add(Nuevo(c, Junta(si), "El chasis de este auto está entre los números del aviso. No todos los de ahí tienen la falla: confirmalo.", si.Count == 0 ? 0 : 1));
            }
            // Sin números de chasis para comparar: alcanza con el modelo y los años, y se dice. Del mismo llamado puede haber dos avisos: se muestra uno, el oficial
            var deModelo = campanas.FindAll(delegate(Campana c) { return !porChasis.Contains(c.Grupo) && !(c.Rangos.Count > 0 && sirve) && rv.Auto.Reconocido && EsDe(c, rv.Auto) && (anio == 0 || (anio >= c.Desde && anio <= c.Hasta)); });
            foreach (var c in campanas)
            {
                if (!deModelo.Contains(c) || (!c.Oficial && deModelo.Exists(delegate(Campana o) { return o != c && o.Grupo == c.Grupo && o.Oficial && o.SoloSi == c.SoloSi; }))) continue;
                var si = new List<string>();
                if (NoEsSeguro(rv.Auto)) si.Add("el modelo es " + rv.Auto.Modelo);
                if (anio == 0) si.Add("es de " + c.Anios);
                if (c.SoloSi.Length > 0) si.Add(c.SoloSi);
                r.Add(Nuevo(c, Junta(si), c.Rangos.Count == 0 ? "Es para este modelo y estos años. El aviso no da números de chasis que sirvan para comparar: preguntá con el del auto." : rv.Vin.Length == 0 ? "Es para este modelo y estos años. Este auto no dijo su chasis: miralo en la cédula y preguntá." : "Es para este modelo y estos años. No tengo el chasis completo para compararlo: miralo en la cédula y preguntá.", c.Rangos.Count == 0 ? 2 : 3));
            }
            r.Sort(delegate(AvisoModelo a, AvisoModelo b) { return a.Orden != b.Orden ? a.Orden.CompareTo(b.Orden) : string.CompareOrdinal(a.Id, b.Id); });
            return r;
        }

        static AvisoModelo Nuevo(Campana c, string condicion, string porque, int orden)
        {
            string propia = ConsultaDe(c.Marca) == null ? PaginaPara(c) : "";      // si la página sirve para cualquier llamado, el botón va una sola vez, abajo
            string quien = c.Oficial ? "Aviso oficial" : "Aviso de la marca, copiado por la prensa";
            return new AvisoModelo { Tipo = "campana", Id = c.Id, Titulo = c.Corta, Texto = c.Falla, Condicion = condicion, Porque = porque, Orden = orden,
                Quien = quien + (c.Telefono.Length > 0 ? " · " + c.Marca + ": " + c.Telefono : ""), Boton = "Ver el aviso", Ir = c.Aviso, Boton2 = propia.Length > 0 ? "Consultar el chasis en " + c.Marca : "", Ir2 = propia.Length > 0 ? "consulta|" + propia : "" };
        }

        // El renglón de arriba de todo. Es del modelo y no de este auto: por eso no lleva color. "": la marca no llamó a revisar nada
        public static string Llamado(Revision rv) { return Llamado(DeCampanas(rv)); }
        internal static string Llamado(List<AvisoModelo> l)
        {
            if (l.Count == 0) return ""; var n = new List<string>(); foreach (var x in l) { string t = char.ToLower(x.Titulo[0]) + x.Titulo.Substring(1); if (!n.Contains(t)) n.Add(t); }
            return "La marca llamó a revisar este modelo: " + (n.Count > 2 ? n[0] + ", " + n[1] + " y " + (n.Count - 2) + " más" : string.Join(" y ", n.ToArray())) + ". Preguntá si ya se lo hicieron.";
        }

        // La mala fama del modelo. Si el motor leído o elegido no es el que falla, no se avisa. Si no se sabe, se dice «solo si»
        public static List<AvisoModelo> DeFama(Revision rv)
        {
            var r = new List<AvisoModelo>(); var a = rv.Auto;
            if (!a.Reconocido) return r;
            int anio = AnioDe(rv);
            foreach (var x in MalaFama.Todos)
            {
                if (!Igual(x.Marca, a.Marca) || !Igual(x.Modelo, a.Modelo)) continue;
                if (anio > 0 && (anio < x.Desde || (anio > x.Hasta && x.Hasta < MalaFama.SigueHasta))) continue;
                bool seguro;
                if (!PuedeSer(x, a, rv.Combustible, out seguro)) continue;
                if (x.Falla.De.Length == 0 && string.Equals(x.Version, "todos", StringComparison.OrdinalIgnoreCase)) seguro = true;      // «El problema es de: Todos» no decía nada
                var si = new List<string>();
                if (NoEsSeguro(a) && !a.Como.StartsWith("por el VIN", StringComparison.Ordinal)) si.Add("el modelo es " + a.Modelo);      // si lo dice el chasis ya se sabe qué es, y arriba se pregunta si es ese
                if (anio == 0) si.Add("es " + x.Anios.Replace("desde ", "de ") + (x.Hasta >= MalaFama.SigueHasta ? " en adelante" : ""));
                // «Solo si es el 1.4 turbo» no decía si ese es el que falla o el que conviene: ahora dice de cuál es el problema
                string de = seguro ? "" : "El problema es de: " + (x.Falla.De.Length > 0 ? x.Falla.De : x.Version.Replace(", todos", "")) + ". Falta saber si este es ese.";
                string cond = (de + (si.Count > 0 ? " Fijate si " + Unir(si) + "." : "")).Trim();
                r.Add(new AvisoModelo { Tipo = "fama", Id = x.Id, Titulo = x.Corta, Texto = x.Falla.Falla, Condicion = cond, Porque = x.Falla.Mirar, Quien = x.Falla.Quien + ".", Boton = "Ver qué mirar", Ir = x.Etiqueta, Orden = cond.Length == 0 ? 0 : 1 });
            }
            r.Sort(delegate(AvisoModelo p, AvisoModelo q) { return p.Orden != q.Orden ? p.Orden.CompareTo(q.Orden) : string.CompareOrdinal(p.Id, q.Id); });
            return r;
        }

        // ¿Este auto puede llevar el motor que falla? seguro: ya se sabe que es ese y no hace falta nada más
        static bool PuedeSer(AutoFama x, AutoReconocido a, string combustible, out bool seguro)
        {
            seguro = false;
            if (x.Motor.Length == 0) return true;
            var re = new Regex(x.Motor, RegexOptions.CultureInvariant);
            // Un solo motor posible (el que eligió la persona, o el único que queda): manda ese
            if (a.MotoresPosibles.Count == 1) { seguro = x.Alcanza; return re.IsMatch(NombreDe(x, a.MotoresPosibles[0])); }
            string comb = combustible == "Diésel" ? "diesel" : combustible == "Nafta" ? "nafta" : "";
            int cil = a.ComoCilindros == "informados por el motor" ? a.Cilindros : 0;
            bool alguno = false;
            foreach (var m in Modelos.MotoresDe(x.Marca, x.Modelo))
                if (re.IsMatch(m.Nombre) && (comb.Length == 0 || m.Combustible == comb) && (cil == 0 || m.Cilindros == cil)) alguno = true;
            if (!alguno) return false;
            if (a.MotoresPosibles.Count == 0) return true;
            bool todos = true;
            foreach (var t in a.MotoresPosibles) if (!re.IsMatch(NombreDe(x, t))) todos = false;
            seguro = todos && x.Alcanza;
            return true;
        }
        // En el auto el motor viene con todo el detalle ("1.6 nafta · 4 cilindros..."): acá se necesita solo el nombre
        static string NombreDe(AutoFama x, string texto)
        {
            foreach (var m in Modelos.MotoresDe(x.Marca, x.Modelo)) if (m.Texto == texto) return m.Nombre;
            return texto;
        }
    }
}

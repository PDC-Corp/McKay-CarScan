// MCKAY CARSCAN - Módulos: hablar con cada computadora del auto (frenos, airbag, dirección, tablero...). SOLO LEE.
// Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE).
// Se hizo con las normas públicas (ISO 14229 "UDS", ISO 15765-2) y la hoja de datos del ELM327. Las direcciones de cada marca
// están en app\datos\computadoras.tsv, con cuántos autos reales contestaron ahí. Ver herramientas\modulos\LEEME.md.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace McKayCarScan
{
    // Dónde contesta una computadora, según la marca
    public class DireccionModulo
    {
        public string Familia, Tipo, Pide, Contesta, Certeza, Fuentes;
        public int Autos;            // modelos y años de autos reales que contestaron ahí
        public string Idioma = "";  // cómo se le habla, si no es como dice la norma (ver Idiomas.cs)
        public bool Nueva;           // se sumó en la 0.40: las lecturas de antes no le preguntaban
        public bool Otra;            // la marca ya tiene una dirección para eso: esta se prueba si aquella no contesta
        public string Chasis = "";   // vale nada más que para los chasis que empiezan así: un modelo que no es como los demás de la marca. "": para todos
        public bool Sola;            // y en ese modelo no vale ninguna de las otras de la marca
        public string Id { get { return "computadora:" + Familia + ":" + Tipo + (Idioma.Length > 0 ? ":" + Idioma : Pide.StartsWith("7B0:", StringComparison.Ordinal) ? ":50" : Otra || Chasis.Length > 0 ? ":" + Pide : ""); } }
    }

    // Dónde guarda los km
    public class DatoKm
    {
        public string Familia, Lugar, Pide, Contesta, Pedido, Orden, Unidad, Nota, Certeza, Confirmados, Fuentes;
        public int Desde, Largo, LargoMax;
        public int Entera;           // la respuesta trae más cosas: cuántos bytes tiene que tener en total. 0: solo los km
        public bool Nuevo;           // se sumó en la 0.40: las lecturas de antes no lo preguntaban
        public int DesdeAnio;        // en autos de antes, ese mismo pedido contesta otra cosa. 0: vale siempre
        public double Multiplica, Divide;
        public int Autos;
        public readonly HashSet<double> Falsos = new HashSet<double>();
        public string Id { get { return "km:" + Familia + ":" + Lugar + ":" + Pedido + ":" + Pide; } }

        // En VW está confirmado: en el mismo auto, el tablero, la caja o la norma dan el mismo número. En las demás marcas, todavía no
        public bool SinConfirmar(byte[] d) { return Entera == 0 && Desde == 0 && d.Length == LargoMax + 1 && Familia != "vw"; }

        // NaN: no es un número de km que se pueda creer. crudo: lo que dijo, para contarlo
        public double Leer(byte[] d, out double crudo, out bool millas)
        {
            crudo = double.NaN; millas = false;
            // Algunos autos dan el mismo número con un lugar más adelante (VW desde 2020: 00 02 0B 2B). Si sobra más que eso, no es el dato que conocemos
            int largo = Entera == 0 && Desde == 0 && d.Length == LargoMax + 1 ? d.Length : Math.Min(LargoMax, d.Length - Desde);
            if (largo < Largo || (Entera > 0 ? d.Length != Entera : Desde == 0 && d.Length > LargoMax + 1)) return double.NaN;
            bool todoFF = true;
            double n = 0;
            for (int i = 0; i < largo; i++)
            {
                byte b = d[Desde + (Orden == "reves" ? largo - 1 - i : i)];
                if (b != 0xFF) todoFF = false;
                n = n * 256 + b;
            }
            if (todoFF || n == 0xFFFE || (n == 0xFFFF && largo > 2) || n == 0xFFFFFE || (n == 0xFFFFFF && largo > 3)) return double.NaN;      // "no lo sé"
            if (Orden == "normal28") n %= 268435456;             // los cuatro bits de más arriba son otra cosa
            if (Familia == "renault" && Pedido == "220207" && largo == 3 && d[2] == 0 && n > 500000) n = d[1] * 256 + d[0];      // el Dacia Spring (acá, el Kwid eléctrico) los da al revés: 2F 93 00 son 37.679 (OBDb)
            if (LargoMax > Largo && largo == Largo) n *= 10;     // el mismo dato, en la forma corta, viene de a 10 km
            crudo = n * Multiplica / Divide;
            if (Unidad == "byte") { if (d[0] == 2) millas = true; else if (d[0] != 1) return double.NaN; }
            if (millas) crudo *= 1.609344;
            if (Falsos.Contains(crudo) || crudo > 1500000 || crudo < 1) return double.NaN;
            return crudo;
        }
    }

    public static class ModulosDb
    {
        static readonly List<DireccionModulo> direcciones = new List<DireccionModulo>();
        static readonly List<DatoKm> kms = new List<DatoKm>();
        public static int Direcciones { get { return direcciones.Count; } }
        public static List<DireccionModulo> Todas { get { return direcciones; } }
        public static List<DatoKm> Kms { get { return kms; } }
        public static int DatosKm { get { return kms.Count; } }

        static bool EsPatron(string t) { if (t.Length < 3) return false; try { new System.Text.RegularExpressions.Regex(t); return true; } catch (ArgumentException) { return false; } }
        public static void Cargar(string carpeta)
        {
            direcciones.Clear(); kms.Clear(); Vin.Cargar(carpeta); PiezasPsa.Cargar(carpeta); IdiomasDb.Cargar(carpeta); DeMarca.Cargar(carpeta);
            string f = Path.Combine(carpeta, "computadoras.tsv");
            if (File.Exists(f))
                foreach (var l in File.ReadAllLines(f, Encoding.UTF8))
                {
                    var p = l.Split('\t');
                    if (p.Length < 8 || l.StartsWith("#", StringComparison.Ordinal)) continue;
                    string chasis = ""; int lugar = p[0].IndexOf(' '); if (lugar > 0) { chasis = p[0].Substring(lugar + 1); p[0] = p[0].Substring(0, lugar); if (!EsPatron(chasis.TrimStart('!'))) continue; }
                    var d = new DireccionModulo { Familia = p[0], Tipo = p[1], Pide = p[2], Contesta = p[3], Certeza = p[4], Autos = Entero(p[5]) + Entero(p[6]), Fuentes = p[7], Nueva = p.Length > 8 && p[8].Length > 0 };
                    if (chasis.Length > 0) { d.Sola = chasis[0] == '!'; d.Chasis = chasis.TrimStart('!'); }
                    d.Otra = d.Chasis.Length == 0 && direcciones.Exists(delegate(DireccionModulo x) { return x.Familia == d.Familia && x.Tipo == d.Tipo && x.Chasis.Length == 0; }); direcciones.Add(d);
                }
            f = Path.Combine(carpeta, "kilometros.tsv");
            if (File.Exists(f))
                foreach (var l in File.ReadAllLines(f, Encoding.UTF8))
                {
                    var p = l.Split('\t');
                    if (p.Length < 17 || l.StartsWith("#", StringComparison.Ordinal)) continue;
                    var k = new DatoKm { Familia = p[0], Lugar = p[1], Pide = p[2], Contesta = p[3], Pedido = p[4], Desde = Entero(p[5]), Orden = p[7], Multiplica = Numero(p[8]), Divide = Numero(p[9]), Unidad = p[10], Nota = p[12], Certeza = p[13], Autos = Entero(p[14]), Confirmados = p[15], Fuentes = p[16], DesdeAnio = p.Length > 17 ? Entero(p[17]) : 0, Nuevo = p.Length > 18 && p[18].Length > 0 };
                    int barra = p[6].IndexOf('/'); if (barra > 0) { k.Entera = Entero(p[6].Substring(barra + 1)); p[6] = p[6].Substring(0, barra); }
                    var g = p[6].Split(':');
                    k.Largo = Entero(g[0]); k.LargoMax = g.Length > 1 ? Entero(g[1]) : k.Largo;
                    foreach (var x in p[11].Split(',')) if (x.Trim().Length > 0) k.Falsos.Add(Numero(x));
                    kms.Add(k);
                }
        }

        static int Entero(string s) { int n; int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out n); return n; }
        static double Numero(string s) { double n; double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out n); return n; }

        // La que cumple, primero en esa marca; si no, entre las computadoras que tiene cualquier auto
        public static DireccionModulo Mejor(Predicate<DireccionModulo> es, string familia)
        {
            DireccionModulo r = null; foreach (var d in direcciones) { if (d.Chasis.Length > 0 || !es(d)) continue; if (familia.Length > 0 && d.Familia == familia) return d; if (r == null || (!LasDemas.EsDeSiempre(r.Tipo) && LasDemas.EsDeSiempre(d.Tipo))) r = d; } return r;
        }
        // Las de cualquier auto de la marca
        public static List<DireccionModulo> De(string familia) { return direcciones.FindAll(delegate(DireccionModulo d) { return d.Familia == familia && d.Chasis.Length == 0; }); }
        // Las de este auto: si es de un modelo que tiene las suyas, esas van primero. En el Jeep Wrangler de 2007 a 2018 son las únicas, además de las que fija la norma: las de los otros Jeep y Fiat ahí no son nada
        public static List<DireccionModulo> De(string familia, string vin)
        {
            var l = De(familia); var suyas = Suyas(familia, vin); if (suyas.Count == 0) return l; if (suyas[0].Sola) l.RemoveAll(delegate(DireccionModulo d) { return !DeLaNorma(d.Pide); });
            l.RemoveAll(delegate(DireccionModulo d) { return suyas.Exists(delegate(DireccionModulo s) { return s.Pide == d.Pide; }); }); l.InsertRange(0, suyas); return l;
        }
        static List<DireccionModulo> Suyas(string familia, string vin) { return string.IsNullOrEmpty(vin) || vin.Length < 10 ? new List<DireccionModulo>() : direcciones.FindAll(delegate(DireccionModulo d) { return d.Familia == familia && d.Chasis.Length > 0 && System.Text.RegularExpressions.Regex.IsMatch(vin, d.Chasis, System.Text.RegularExpressions.RegexOptions.CultureInvariant); }); }
        static bool DeLaNorma(string pide) { return pide.Length == 3 && string.CompareOrdinal(pide, "7E0") >= 0 && string.CompareOrdinal(pide, "7E7") <= 0; }
        // El tablero y la carrocería de los Fiat con el motor en la línea vieja (Palio, Siena, Punto): contestan por los contactos 6 y 14, a 50. Van aparte de las demás
        // porque se les habla solo si esa red se oyó a esa velocidad. Contestaron en un Palio 2017 (26/12/2026), y son las mismas direcciones que da PSA-RE para el Ducato
        public static readonly DireccionModulo[] Linea50 = {
            new DireccionModulo { Familia = "fiat", Tipo = "tablero", Pide = "7B0:85", Contesta = "7C3:F1", Certeza = "probable", Fuentes = "lecturas psa-re", Autos = 1 },
            new DireccionModulo { Familia = "fiat", Tipo = "carroceria", Pide = "7B0:04", Contesta = "7C0:F1", Certeza = "probable", Fuentes = "lecturas psa-re", Autos = 1 } };
        public static List<DatoKm> KmDe(string familia) { return kms.FindAll(delegate(DatoKm d) { return d.Familia == familia; }); }
        // En un modelo que tiene solo las suyas, los km de las otras de la marca tampoco se piden
        public static List<DatoKm> KmDe(string familia, string vin) { var s = Suyas(familia, vin); return KmDe(familia).FindAll(delegate(DatoKm k) { return s.Count == 0 || !s[0].Sola || DeLaNorma(k.Pide) || s.Exists(delegate(DireccionModulo d) { return d.Pide == k.Pide; }); }); }
        public static DatoKm KmPorId(string id) { return kms.Find(delegate(DatoKm d) { return d.Id == id; }); }
        public static DireccionModulo DireccionPorId(string id) { return direcciones.Find(delegate(DireccionModulo d) { return d.Id == id; }) ?? Array.Find(Linea50, delegate(DireccionModulo d) { return d.Id == id; }) ?? IdiomasDb.Direccion(id); }

        // Peugeot y Citroën de los últimos años: el resto de las computadoras va por los contactos 3 y 8 del enchufe, y los adaptadores comunes usan el 6 y el 14
        // El motor, la caja, el ABS y la dirección, en cambio, están en la red que sale por el 6 y el 14 (ver LectorModulos.EsKwp)
        public const string OtrosContactos = "En muchos Peugeot y Citroën varias van por otros contactos del enchufe, y los adaptadores comunes no llegan ahí. No es una falla del auto.";
        public const string NoLlega = "En los Peugeot y Citroën suele ir por otros contactos del enchufe, y los adaptadores comunes no llegan ahí. No es una falla del auto.";

        // Con qué marca se le habla a un auto. Manda la que dice el chasis: si se eligió otra por error, con los números de esa se le hablaría a quien no es
        // (en un Hyundai, el número del tablero de Toyota es el que calibra el sensor del volante: ver NoTocar.cs). La Alaskan es una Nissan Frontier con otra marca
        public static string MarcaPara(AutoReconocido a, string marcaDelChasis)
        {
            string chasis = Familia(marcaDelChasis), elegida = a == null ? "" : a.Marca; if (a != null && a.Modelo == "Alaskan" && (chasis.Length == 0 || chasis == "renault")) return "Nissan";
            return chasis.Length > 0 || elegida.Length == 0 ? marcaDelChasis ?? "" : elegida;
        }
        public static string FamiliaDe(AutoReconocido a, string marcaDelChasis) { return Familia(MarcaPara(a, marcaDelChasis)); }

        // Marcas que usan las mismas computadoras. "" = no sabemos cómo preguntarle
        public static string Familia(string marca)
        {
            string m = " " + (marca ?? "").ToLowerInvariant() + " ";
            string[][] t = {
                new[] { "vw", "volkswagen", "audi", "seat", "škoda", "skoda" }, new[] { "ford", "ford" }, new[] { "toyota", "toyota", "lexus" },
                new[] { "nissan", "nissan" }, new[] { "renault", "renault", "dacia" }, new[] { "psa", "peugeot", "citroën", "citroen", " ds " },
                new[] { "honda", "honda" }, new[] { "fiat", "fiat", "jeep", "alfa romeo", "chrysler", "dodge", " ram " }, new[] { "gm", "chevrolet", " gmc ", "cadillac", "buick", " opel " },
                new[] { "hyundai", "hyundai", " kia " }, new[] { "mitsubishi", "mitsubishi" }, new[] { "mercedes", "mercedes" }, new[] { "bmw", " bmw ", " mini " }, new[] { "subaru", "subaru" }, new[] { "mg", " mg " },
                new[] { "mazda", "mazda" }, new[] { "volvo", "volvo" }, new[] { "landrover", "land rover", "jaguar" }, new[] { "smart", " smart " }, new[] { "suzuki", "suzuki" }, new[] { "daihatsu", "daihatsu" }, new[] { "chery", "chery" } };
            foreach (var f in t) for (int i = 1; i < f.Length; i++) if (m.Contains(f[i])) return f[0];
            return "";
        }

        public static string Nombre(string tipo)
        {
            switch (tipo)
            {
                case "motor": return "Motor";
                case "caja": return "Caja";
                case "frenos": return "Frenos (ABS)";
                case "direccion": return "Dirección";
                case "tablero": return "Tablero";
                case "carroceria": return "Carrocería";
                case "airbag": return "Airbag";
                case "hibrido": return "Sistema híbrido";
                case "bateriahibrida": return "Batería híbrida";
                case "ultimouso": return "Frenos (última limpieza)";
                case "devida": return "Motor (km de toda la vida)";
                case "red": return "Red del auto";
                case "falla": return "Una falla guardada";
                default: return LasDemas.Nombre(tipo);
            }
        }
    }

    public class ErrorModulo
    {
        public string Codigo;        // "C0035"
        public int TipoFalla;        // el tercer número: qué clase de falla es
        public int Estado;
        public bool Ahora { get { return (Estado & 0x01) != 0 && !Paso; } }
        public bool Confirmado { get { return (Estado & 0x08) != 0; } }
        // Lo que dice el número de estado de la norma (ISO 14229). En el idioma viejo de Peugeot y Citroën no se sabe qué quiere decir
        public bool SinEstado;
        public bool Volvio { get { return !Paso && !SinEstado && (Estado & 0x05) != 0; } }      // está fallando, o falló en este uso del auto o en el anterior
        public bool SinProbar { get { return !SinEstado && (Estado & 0x40) != 0; } }             // en este uso del auto todavía no se fijó: que no esté fallando no dice nada
        public bool Paso;                       // la computadora dice que está pasando, pero lo que se midió dice que no
        // Los km son los de cuando quedó guardada, y no los de la última vez: una de hace mucho puede seguir apareciendo
        public string Cuando { get { string k = Detalle; if (k.Length > 0) k = " " + k; return Paso ? "Quedó guardado" + k : Ahora ? "Está pasando ahora" + (k.Length > 0 ? "; quedó guardado" + k : "") : Confirmado ? "Quedó guardado" + k + (Volvio ? "; volvió a aparecer hace poco" : "") : k.Length > 0 ? "Apareció" + k + ", sin confirmar" : "Pendiente"; } }
        // Lo que algunas marcas anotan junto con cada falla (ver DetalleFalla)
        public byte[] Id;                       // los tres números con los que la computadora la nombra
        public double Km = double.NaN;          // cuántos km tenía el auto
        public DateTime? Fecha;                 // según el reloj del auto
        public int Veces;                       // cuántas veces pasó; 0: no se sabe
        public bool SinConfirmar;               // en esta marca todavía no se vio en un auto real
        public bool FechaCerca;                 // la fecha sale de una cuenta con el reloj del auto (Ford)
        public bool SinKm;                      // se le preguntó con cuántos km apareció, y contestó que no lo tiene
        public string Detalle { get { return double.IsNaN(Km) ? "" : "a los " + Km.ToString("N0", new CultureInfo("es-AR")) + " km" + (Fecha == null ? "" : " (" + (FechaCerca ? "cerca del " : "") + Fecha.Value.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture) + ")") + (SinConfirmar ? ", a probar" : ""); } }
        public InfoCodigo Info;
        public string Clave { get { return Codigo + "-" + TipoFalla.ToString("X2"); } }
        public string Texto { get { string t = TipoDeFalla.Texto(TipoFalla); return Codigo + (t.Length > 0 ? " (" + t + ")" : ""); } }
    }

    // Con cuántos km, qué día y cuántas veces quedó guardada cada falla (19 06 y, en Ford, 19 04; solo lectura). Si a un tablero le bajan los km, esto no cambia.
    // Volkswagen: documentado en ODIS-project-explorer y en ediabaslib, que además trae dos respuestas de una Touran de 2011: 37.651 km el 11/05/2018 y
    // 42.234 km el 28/07/2018. Renault: base de computadoras de la marca (ecudocs); falta verlo en un auto
    // Ford: la foto de cada falla (19 04) trae los km en DD01 y el reloj del auto en DD00. Son los mismos datos que se piden sueltos con 22 DD01 y 22 DD00, y FORScan los nombra «Total distance» y
    // «Event time». Comprobado en una Ranger 2013 (01/01/2027): once fallas de cuatro computadoras, siempre en orden y ninguna con más km que el tablero
    public static class DetalleFalla
    {
        public static bool Sabe(string familia) { return familia == "vw" || familia == "renault" || familia == "ford"; }
        public static int Tope(string familia) { return familia == "ford" ? 8 : 4; }      // de cada computadora alcanza con unas pocas
        public static string Pide(string familia, byte[] id) { return (familia == "ford" ? "1904" : "1906") + id[0].ToString("X2") + id[1].ToString("X2") + id[2].ToString("X2") + "FF"; }

        // La foto de Ford: número de foto, cuántos datos trae y los datos, cada uno con su nombre de dos bytes. tope: los km que se sabe que tiene el auto. ahora: lo que marca el reloj de esa computadora
        public static bool LeerFord(byte[] d, double tope, long ahora, DateTime hoy, ErrorModulo e)
        {
            if (d == null || d.Length < 13 || d[2] != 0xDD || d[3] != 0x00 || d[8] != 0xDD || d[9] != 0x01) return false;
            long reloj = d[4] * 16777216L + d[5] * 65536 + d[6] * 256 + d[7]; double km = KmFord(d[10], d[11], d[12], tope); if (double.IsNaN(km)) return false;      // todo en cero: no anotó ninguno de los dos
            e.Km = km;
            // El reloj cuenta de a una décima de segundo y vuelve a empezar cada 13,6 años: la resta da bien igual
            if (reloj > 0 && ahora > 0) { double dias = ((ahora - reloj) & 0xFFFFFFFFL) / 864000.0; if (dias < 4000) { e.Fecha = hoy.AddDays(-dias); e.FechaCerca = true; } }
            return true;
        }
        // En las fotos del tablero de esa Ranger los km vienen al revés, y en las demás computadoras no. Se prueban las dos formas, y solo vale si una sola puede ser
        public const double KmMaximo = 1500000;
        public static double KmFord(byte a, byte b, byte c, double tope)
        {
            double x = a * 65536 + b * 256 + c, y = c * 65536 + b * 256 + a; bool sx = x >= 1 && x <= KmMaximo, sy = y >= 1 && y <= KmMaximo; if (sx && x == y) return x;
            if (sx && sy) { if (double.IsNaN(tope)) return double.NaN; sx = x <= tope + 5; sy = y <= tope + 5; }
            return sx == sy ? double.NaN : sx ? x : y;
        }

        // d: lo que sigue al nombre de la falla y su estado. Son registros uno atrás del otro: un número que dice cuál es y sus datos
        public static bool Leer(string familia, byte[] d, ErrorModulo e)
        {
            double km = double.NaN; int veces = 0; DateTime? fecha = null;
            if (familia == "vw")
            {
                // 01: prioridad y cuántas veces · 02: cuánto falta para que se olvide, tres de km, uno en cero y cinco de fecha y hora
                if (d.Length < 14 || d[0] != 1 || d[3] != 2 || d[8] != 0) return false;
                km = d[5] * 65536 + d[6] * 256 + d[7]; if (km >= 0x0FFFFF) km = double.NaN;
                veces = d[2] == 0xFF ? 0 : d[2]; fecha = Dia(d, 9);
            }
            else if (familia == "renault")
            {
                for (int i = 0; i < d.Length; )
                {
                    int que = d[i], largo = que == 0x80 || que == 0x85 || que == 0x87 ? 3 : que == 0x81 || que == 0x82 ? 1 : 0;
                    if (largo == 0 || i + largo >= d.Length) break;
                    if (que == 0x82) veces = d[i + 1] == 0xFF ? 0 : d[i + 1];
                    if (que == 0x80) { km = d[i + 1] * 65536 + d[i + 2] * 256 + d[i + 3]; if (km > 1500000) km = double.NaN; }
                    i += 1 + largo;
                }
                e.SinConfirmar = true;
            }
            if (double.IsNaN(km) || km < 1) return false;
            e.Km = km; e.Veces = veces; e.Fecha = fecha;
            return true;
        }

        // Año desde 2000 (7 lugares), mes (4), día (5), hora (5), minuto (6) y segundo (6)
        static DateTime? Dia(byte[] d, int i)
        {
            long t = 0; for (int k = 0; k < 5; k++) t = t * 256 + d[i + k];
            int seg = (int)(t & 63), min = (int)(t >> 6 & 63), hora = (int)(t >> 12 & 31), dia = (int)(t >> 17 & 31), mes = (int)(t >> 22 & 15), anio = 2000 + (int)(t >> 26 & 127);
            if (t == 0 || seg > 59 || min > 59 || hora > 23 || mes < 1 || mes > 12 || anio < 2008 || dia < 1 || dia > DateTime.DaysInMonth(anio, mes)) return null;
            var f = new DateTime(anio, mes, dia, hora, min, seg); return f > DateTime.Now.AddDays(2) ? (DateTime?)null : f;
        }
    }

    // Lo que se supo de una computadora
    public class ModuloLeido
    {
        public string Tipo = "", Ecu = "", Vin = "";
        public string Nombre { get { return ModulosDb.Nombre(Tipo); } }
        public string EnTexto { get { return Kilometros.Articulo(Tipo); } }      // "los frenos"
        // ok (contestó y se leyeron los errores) · nosesabe (contestó, pero no los errores) · nocontesta · noleido
        public string Estado = "noleido";
        public string Detalle = "";
        public string Certeza = "", Ficha = "";
        public bool VinDudoso;
        public bool Fallo;           // no se pudo leer por un problema de la conexión (no porque el auto no la tenga)
        public bool Contesto { get { return Estado == "ok" || Estado == "nosesabe"; } }
        public bool Kwp;             // contestó en el idioma más viejo de Peugeot y Citroën
        public string Idioma = "", IdiomaNombre = "";      // si contestó en uno de los nuevos, cuál (ver Idiomas.cs)
        public string Nota = "";      // algo más que dijo de sí misma: cuándo la programaron
        public DateTime Programada = DateTime.MinValue;      // lo mismo, del motor. MinValue: no lo dijo
        public bool FaltoSaludo;     // no contestó, y no se la saludó porque el motor no estaba apagado
        public List<ErrorModulo> Errores = new List<ErrorModulo>();
        internal ModuloLeido Clon() { return (ModuloLeido)MemberwiseClone(); }
        public string Numero = ""; public PiezaPsa Pieza;      // el número de pieza y qué es, si está en la tabla (Peugeot y Citroën)
        public DateTime De = DateTime.MinValue;                // se leyó en una revisión anterior del mismo auto. MinValue: en esta
        public int Arranques = -1;                             // cuántas veces arrancó, según el motor en el idioma de la marca. -1: no lo dio
        public bool CajaManual;                                // el motor dice que el auto es de caja manual
        public byte[] Condiciones;                             // en qué momento apareció la primera falla (21 87 01)
    }

    // El tercer número de un error moderno: la clase de falla (norma SAE J2012-DA / ISO 15031-6)
    public static class TipoDeFalla
    {
        static readonly Dictionary<int, string> tabla = new Dictionary<int, string>
        {
            {0x01,"falla eléctrica"},{0x02,"falla de la señal"},{0x03,"falla de la señal de pulsos"},{0x04,"falla interna"},{0x05,"falla de programación"},{0x06,"falla de cálculo"},{0x07,"falla mecánica"},{0x08,"falla de comunicación"},{0x09,"falla del componente"},
            {0x11,"cortocircuito a masa"},{0x12,"cortocircuito a positivo"},{0x13,"circuito cortado"},{0x14,"a masa o cortado"},{0x15,"a positivo o cortado"},{0x16,"tensión baja"},{0x17,"tensión alta"},{0x18,"corriente baja"},{0x19,"corriente alta"},{0x1A,"resistencia baja"},{0x1B,"resistencia alta"},{0x1C,"tensión fuera de rango"},{0x1D,"corriente fuera de rango"},{0x1E,"resistencia fuera de rango"},{0x1F,"falso contacto"},
            {0x21,"señal muy chica"},{0x22,"señal muy grande"},{0x23,"señal trabada en baja"},{0x24,"señal trabada en alta"},{0x25,"forma de la señal mala"},{0x26,"señal que cambia muy lento"},{0x27,"señal que cambia muy rápido"},{0x28,"señal corrida de su cero"},{0x29,"señal no válida"},{0x2F,"señal errática"},
            {0x31,"sin señal"},{0x38,"frecuencia incorrecta"},
            {0x41,"falla de memoria"},{0x42,"falla de memoria"},{0x43,"falla de memoria"},{0x44,"falla de memoria"},{0x45,"falla de memoria"},{0x46,"falla de memoria de ajustes"},{0x47,"falla del control de seguridad interno"},{0x48,"falla del programa"},{0x49,"falla electrónica interna"},{0x4A,"pieza que no corresponde"},{0x4B,"recalentada"},
            {0x51,"sin programar"},{0x52,"sin activar"},{0x53,"desactivada"},{0x54,"falta calibrar"},{0x55,"sin configurar"},
            {0x61,"falla de cálculo de la señal"},{0x62,"las señales no coinciden"},{0x63,"tardó demasiado"},{0x64,"dato que no es creíble"},{0x67,"señal incorrecta después de un hecho"},{0x68,"información de un hecho"},
            {0x71,"trabado"},{0x72,"trabado abierto"},{0x73,"trabado cerrado"},{0x74,"patina"},{0x75,"no llega a la posición de emergencia"},{0x76,"mal montado"},{0x77,"no llega a la posición pedida"},{0x78,"mal alineado o ajustado"},{0x79,"falla de la unión mecánica"},{0x7A,"pérdida o mal sello"},{0x7B,"nivel bajo"},
            {0x81,"dato no válido"},{0x82,"dato repetido o salteado"},{0x83,"dato mal protegido"},{0x84,"por debajo de lo permitido"},{0x85,"por encima de lo permitido"},{0x86,"dato no válido"},{0x87,"falta un mensaje"},{0x88,"red de datos caída"},
            {0x91,"fuera de medida"},{0x92,"funciona mal"},{0x93,"no funciona"},{0x94,"funcionó cuando no debía"},{0x95,"mal armado"},{0x96,"falla interna de la pieza"},{0x97,"tapado o bloqueado"},{0x98,"temperatura muy alta"}
        };
        public static int Cantidad { get { return tabla.Count; } }
        public static string Texto(int n) { string t; return tabla.TryGetValue(n, out t) ? t : ""; }
    }

    // Entra a hablar con una computadora puntual y después deja el adaptador como estaba
    public partial class LectorModulos
    {
        readonly Obd obd;
        readonly Elm elm;
        List<string> antes;
        bool adentro;
        internal ICanal Canal { get { return elm.Canal; } }
        public bool DijoQueNo { get { return elm.UltimaNegada; } }      // contestó que no tiene ese dato
        public bool NoLlego { get { return !elm.UltimaNegada && (elm.UltimaDanada || elm.HuboDano || elm.UltimaLectura == Lectura.Fallo || elm.EcusPendientes.Count > 0); } }
        public bool AdaptadorNoPuede;       // le faltan los comandos para esto (clones)
        public bool AntesDeSalirFallo;      // no se pudo dejar el adaptador como estaba

        public LectorModulos(Obd obd) { this.obd = obd; elm = obd.Elm; Familia = obd.FamiliaActual; }
        public string Familia = "";         // de qué marca es el auto
        public string Vedada = "";          // por qué no se le habló a la última. Vacío: se le habló
        readonly HashSet<string> contestaron = new HashSet<string>();      // números que ya contestaron cuando se les preguntó a todas juntas: esos son de diagnóstico, lo dijo el auto

        // Si a una computadora con esa dirección se le puede hablar por la línea en la que está este auto: números cortos (7E0, o 6F1:60 en BMW) o largos (18DA10F1)
        public bool MismaForma(string pide) { return MismaForma(elm, pide); }
        public static bool MismaForma(Elm elm, string pide)
        {
            if (!elm.EsCan) return pide.Length == 6 && pide.IndexOf(':') < 0 && (elm.Protocolo == 4 || elm.Protocolo == 5);      // la línea vieja: 8110F1
            return elm.Es29Bits ? pide.Length == 8 : pide.Length == 3 || pide.IndexOf(':') == 3;
        }

        // Lo único que la app puede preguntarle a una computadora: leer un dato (22, 21), sus datos de fábrica (1A), los errores (19 02; 18 0x FF 00 o 17 FF 00 en las más viejas), los códigos de un Toyota (13 81), cuántos tiene (19 01)
        // (A9 81 12 en Chevrolet) o el detalle de uno (19 04, 19 06; 21 87 con su número de orden en Peugeot y Citroën).
        // Nada de borrar (14), escribir (2E, 3D), mover piezas (2F, 30, 31), reiniciar (11) ni abrir sesiones (10, 27). Las excepciones, que no pasan por acá: Saludar, AbrirCharla y, solo si la persona lo pide, Abrir (Idiomas.cs).
        public static bool SoloLee(string pedido)
        {
            if (pedido == null) return false;
            foreach (char c in pedido) if (!Uri.IsHexDigit(c)) return false;
            return (pedido.Length == 6 && (pedido.StartsWith("22", StringComparison.Ordinal) || pedido.StartsWith("1902", StringComparison.Ordinal))) || (pedido.Length == 4 && (pedido.StartsWith("21", StringComparison.Ordinal) || pedido.StartsWith("1A", StringComparison.Ordinal)))
                || (pedido.Length == 8 && pedido.StartsWith("180", StringComparison.Ordinal) && pedido[3] <= '3' && pedido.EndsWith("FF00", StringComparison.Ordinal))
                || pedido == "17FF00" || pedido == "1381" || pedido == "1901FF" || pedido == "A98112" || (pedido.Length == 6 && pedido.StartsWith("2187", StringComparison.Ordinal))
                || (pedido.Length == 12 && (pedido.StartsWith("1904", StringComparison.Ordinal) || pedido.StartsWith("1906", StringComparison.Ordinal)));
        }

        bool entroUnaVez;
        bool Ok(string cmd, ref int noLoConoce)
        {
            var l = elm.Comando(cmd, 1000);
            foreach (var x in l) if (x.IndexOf("OK", StringComparison.OrdinalIgnoreCase) >= 0) return true;
            foreach (var x in l) if (x.IndexOf('?') >= 0) { noLoConoce++; break; }
            return false;
        }

        public bool Entrar(string pide, string contesta)
        {
            Despedir(); Vedada = "";
            if (AdaptadorNoPuede || !MismaForma(pide)) return false;
            // Por acá pasa todo lo que va a una computadora sola: a los números que este auto usa para otra cosa, no se les habla
            if (elm.EsCan && !contestaron.Contains(pide) && (Vedada = NoTocar.PorQue(Familia, pide)).Length > 0) return false;
            obd.AdaptadorSucio = true; aQuien = "";
            if (!adentro) { antes = elm.Configuracion == null ? new List<string>() : new List<string>(elm.Configuracion); adentro = true; }
            var cab = new List<string>(); int dos = pide.IndexOf(':'); quien = contesta.Split(':')[0];
            if (dos < 0 && elm.EsCan && elm.Extendida) cab.Add("ATCEA");      // la anterior estaba detrás de otro número, y esta no
            elm.Extendida = dos > 0; if (dos > 0) elm.ParaMi = Convert.ToByte(contesta.Substring(contesta.IndexOf(':') + 1), 16);
            if (!elm.EsCan) { quien = contesta; cab.Add("ATSH" + pide); }
            else if (dos > 0)
            {
                // BMW: todo se manda al 6F1 y el primer byte dice para qué computadora es. La respuesta vuelve igual, con F1 adelante. Toyota: varias están detrás de la 750, y contestan con su propio número adelante
                string a = pide.Substring(0, dos), x = pide.Substring(dos + 1);
                cab.Add("ATSH" + a); cab.Add("ATCEA" + x); cab.Add("ATCRA" + quien); cab.Add("ATFCSH" + a); cab.Add("ATFCSD" + x + "300000"); cab.Add("ATFCSM1");
            }
            else if (pide.Length == 8) { cab.Add("ATCP" + pide.Substring(0, 2)); cab.Add("ATSH" + pide.Substring(2)); cab.Add("ATCRA" + contesta); cab.Add("ATFCSH" + pide); }
            else { cab.Add("ATSH" + pide); cab.Add("ATCRA" + contesta); cab.Add("ATFCSH" + pide); }
            if (elm.EsCan && dos < 0) { cab.Add("ATFCSD300000"); cab.Add("ATFCSM1"); }
            // Si el adaptador se reinicia en el medio, se le vuelve a mandar todo, también a quién se le está hablando
            var todo = new List<string>(antes); todo.AddRange(comoLinea); todo.AddRange(cab);
            elm.Configuracion = null;
            foreach (var c in cab)
            {
                // Un comando que se pierde no quiere decir que el adaptador sea trucho: tiene que decir tres veces que no lo conoce
                int noLoConoce = 0;
                if (Ok(c, ref noLoConoce) || Ok(c, ref noLoConoce) || Ok(c, ref noLoConoce)) continue;
                AdaptadorNoPuede = noLoConoce == 3 && !entroUnaVez;
                return false;
            }
            elm.Configuracion = todo; entroUnaVez = true; aQuien = pide;
            return true;
        }

        string quien = "", aQuien = "";      // con qué número contesta la computadora a la que se le está hablando · a cuál se le habla

        // --- El idioma más viejo de Peugeot y Citroën (KWP, ISO 14230, por CAN) -----------------------------------------
        // Hasta cerca de 2017, el motor, la caja, el ABS y la dirección no entienden las preguntas modernas (22, 19): se les lee con 21 y los errores con 17, y antes hay que saludarlas (81).
        // Están en la red que sale por los contactos 6 y 14. Lo dicen por separado PSA-RE (que tiene la dirección del 208 hecho en Brasil), arduino-psa-diag y PyPSADiag,
        // y ElmAllOBD anota haberlas leído en un 208 con un ELM327. Falta verlo con esta app en un auto
        static readonly string[] Kwp = { "6A8", "6A9", "6AD", "6B5" };
        public static bool EsKwp(string pide) { return Array.IndexOf(Kwp, pide) >= 0; }

        // El que llama tiene que haber comprobado que el motor está apagado, además de que el auto esté quieto. Sin eso no se saluda
        public bool MotorApagado;
        public string Presentacion = "";      // lo que contestó al saludo
        bool saludada; DateTime charlo;       // si la charla está abierta · la última vez que se dijeron algo: a los 5 segundos la computadora la cierra sola

        // «Empezar la charla» (81; contesta C1). No lee ni cambia nada en el auto: es el mismo saludo que el adaptador manda solo en la línea vieja.
        // Es el único pedido que no es de lectura, junto con el de cerrarla (82). Va solo a esas cuatro, y no se puede pedir desde afuera: SoloLee no lo deja pasar
        public bool Saludar()
        {
            if (!MotorApagado || !elm.EsCan || elm.Es29Bits || elm.Extendida || comoLinea.Length > 0 || !EsKwp(aQuien)) return false;
            string yo = quien; var r = elm.Pedir("81", 1500).Find(delegate(Mensaje m) { return m.Ecu == yo && !m.Danado; });
            saludada = r != null; charlo = DateTime.UtcNow; Presentacion = r == null ? "" : BitConverter.ToString(r.Datos).Replace("-", " ");
            return saludada;
        }
        // «Terminar la charla» (82; contesta C2). Si no llega, no pasa nada: se cierra sola
        void Despedir() { if (!saludada) return; saludada = false; elm.Pedir("82", 800); }

        // --- El tablero y la carrocería de los Fiat, por la red de 50 ----------------------------------------------------
        // «Abrir la charla común» (10 81; contesta 50 81). Es la charla en la que ya está al poner el contacto (sesión 81: «Default session / end of diagnostic», PSA-RE): no lee ni cambia nada.
        // Autorizado por el dueño del proyecto (26/12) solo para estas dos, con el motor apagado y si no contestan sin eso. No se puede pedir desde afuera: SoloLee no deja pasar ningún 10
        static readonly string[] SeAbren = { "7B0:85", "7B0:04" };
        public static bool SeAbre(string pide) { return Array.IndexOf(SeAbren, pide) >= 0; }
        public bool Pidio, Abierta;           // hizo falta pedírselo · dijo que sí
        // prueba: qué preguntarle antes. Si a algo contesta, aunque sea que no, no hace falta abrir nada
        public bool AbrirCharla(params string[] prueba)
        {
            Pidio = Abierta = false; Presentacion = "";
            if (!MotorApagado || comoLinea.Length == 0 || EnLaSegunda || !elm.Extendida || !SeAbre(aQuien)) return false;
            foreach (var p in prueba) if (Pedir(p, quien).Count > 0 || elm.UltimaNegada || elm.EcusPendientes.Count > 0) return true;
            Pidio = true; string yo = quien; var r = elm.Pedir("1081", 1500).Find(delegate(Mensaje m) { return m.Ecu == yo && !m.Danado; });
            Abierta = r != null; if (r != null) Presentacion = BitConverter.ToString(r.Datos).Replace("-", " ");
            return Abierta || elm.UltimaNegada;
        }

        // Lee una de esas dos: sus errores (18 00 FF 00) y cuándo la programaron (1A 99, año, mes y día). Se entra con el motor apagado, y después de haber oído la red de 50
        public ModuloLeido Leer50(DireccionModulo d)
        {
            var r = new ModuloLeido { Tipo = d.Tipo, Ecu = d.Contesta, Certeza = d.Certeza, Ficha = d.Id };
            if (!PasarALinea50() || !Entrar(d.Pide, d.Contesta)) { r.Fallo = !AdaptadorNoPuede; r.Detalle = AdaptadorNoPuede ? "Este adaptador no puede preguntarle a cada computadora." : "No se le pudo preguntar: el adaptador no contestó bien."; return r; }
            if (!AbrirCharla("1A80", d.Tipo == "tablero" ? "2121" : "2123")) { r.Estado = "nocontesta"; r.Detalle = "No contesta: puede que este auto hable de otra forma."; return r; }
            r.Kwp = true; r.Estado = "nosesabe"; bool igual, negada, mal;
            DateTime f; var x = Dato("1A99", d.Contesta, out igual); if (igual && FechaBcd(x, out f)) r.Nota = "Programada el " + f.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
            var l = LeerErrores(d.Contesta, "1800FF00", out negada, out mal);
            if (l != null) { r.Estado = "ok"; r.Errores = l; r.Detalle = l.Count == 0 ? "Sin fallas" : l.Count == 1 ? "1 falla" : l.Count + " fallas"; }
            else { r.Fallo = mal && !negada; r.Detalle = r.Fallo ? "Contesta, pero las fallas no llegaron bien." : "Contesta, pero la app todavía no sabe leerle las fallas."; }
            return r;
        }
        // 20 16 04 05: 5 de abril de 2016
        public static bool FechaBcd(byte[] d, out DateTime f) { f = DateTime.MinValue; return d != null && d.Length == 4 && DateTime.TryParseExact(BitConverter.ToString(d).Replace("-", ""), "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out f) && f.Year >= 1995 && f.Year <= DateTime.Now.Year; }

        void Recordar() { if (!adentro) { antes = elm.Configuracion == null ? new List<string>() : new List<string>(elm.Configuracion); adentro = true; } obd.AdaptadorSucio = true; }

        // Los Ford tienen otra línea en los contactos 3 y 11, a 125: en varios está ahí el tablero o la carrocería. Pocos adaptadores llegan: el vLinker FS es uno
        // En los de antes va a 125; en los nuevos, a 500, y ahí están los frenos, la dirección y el airbag (un Fusion 2018, nepeat). El que llama tiene que haber escuchado a cuál va: hablar a otra velocidad los molestaría
        static readonly string[] Nada = new string[0], Ford2 = { "STP53" }, Ford2Rapida = { "STP53", "STPBR500000" };
        string[] comoLinea = Nada; int eraProtocolo;       // qué se le mandó al adaptador para cambiar de línea · con qué hablaba el motor
        bool EnLaSegunda { get { return comoLinea == Ford2 || comoLinea == Ford2Rapida; } }
        public bool PasarASegundaLinea(string velocidad)
        {
            if (!elm.EsCan || elm.Es29Bits || AdaptadorNoPuede || !obd.EsStn || (velocidad != "125" && velocidad != "500")) return false;
            Recordar(); elm.Configuracion = null; int no = 0; var como = velocidad == "500" ? Ford2Rapida : Ford2;
            foreach (var c in como) if (!Ok(c, ref no) && (no > 0 || !Ok(c, ref no))) return false;
            comoLinea = como; return true;
        }

        // Los Fiat con el motor en la línea vieja (Palio, Siena) tienen el tablero y la carrocería por 6 y 14, a 50. Se les pregunta por ahí solo si antes se los oyó a esa velocidad:
        // hablar a otra velocidad molestaría a las computadoras. Eso lo controla el que llama
        public bool PasarALinea50()
        {
            if (elm.EsCan) return comoLinea.Length > 0 && !EnLaSegunda && comoLinea != Largos && comoLinea != Cortos;
            if (AdaptadorNoPuede) return false;
            Recordar(); elm.Configuracion = null; int no = 0;
            var como = obd.EsStn && !obd.OirComoElm ? new[] { "STP33", "STPBR50000" } : new[] { "ATPB810A", "ATSPB" };
            foreach (var c in como) if (!Ok(c, ref no) && !Ok(c, ref no)) return false;
            eraProtocolo = elm.Protocolo; elm.Protocolo = 6; comoLinea = como; cortada = true; return true;
        }

        // En la línea vieja hay motores que solo le contestan todo al que empieza la charla hablándole a él, y no a todos. Se corta la charla y se empieza de nuevo así.
        // Es el mismo saludo que el adaptador hace solo al conectar, con otra dirección: no cambia nada en el auto
        bool suelto;                       // el adaptador quedó para mandar tramas sueltas (ver Idiomas.cs)
        bool cortada;                      // se cortó la charla de siempre: al salir hay que empezarla de nuevo
        bool conElMotor;                   // y se la empezó con el motor solo: para volver a la de siempre también hay que esperar callado
        public string Claves = "";         // con qué se presentó la computadora
        public bool EntrarSola(string pide, string contesta)
        {
            if (AdaptadorNoPuede || elm.EsCan || !MismaForma(pide)) return false;
            Recordar(); elm.Extendida = false; elm.Configuracion = null; cortada = true; quien = contesta; Claves = ""; int no = 0; string a = pide.Substring(2, 2); bool dio = false;
            var cab = new List<string> { "ATSP" + elm.Protocolo, "ATSH" + pide }; if (elm.Protocolo == 4) cab.Add("ATIIA" + a);
            // La espera hace falta con la que ya estaba hablando, que es el motor. A las otras se las saluda una vez y ya
            bool hablaba = contesta == obd.EcuMotor; conElMotor |= hablaba;
            for (int vez = 0; vez < (hablaba ? 2 : 1) && !dio; vez++)
            {
                if (hablaba) Callar(); else elm.Comando("ATPC", 1000);
                foreach (var c in cab) if (!Ok(c, ref no) && !Ok(c, ref no)) return false;
                if (vez > 0) Ok("ATKW0", ref no);      // la segunda vez no se fija en cómo se presenta: hay motores que no usan las claves de la norma. Al salir, ATD lo deja como estaba
                dio = elm.Comando(elm.Protocolo == 4 ? "ATSI" : "ATFI", 5000).TrueForAll(delegate(string x) { return !Elm.EsError(x) && x.IndexOf("ERROR", StringComparison.OrdinalIgnoreCase) < 0; });
            }
            if (!dio) return false;
            Ok("ATWM" + pide + "3E", ref no);      // el «sigo acá» que el adaptador manda solo cada 3 segundos, también para ella
            Claves = elm.ComandoTexto("ATKW", 1000); return true;
        }

        // Cierra la charla y espera callado. La computadora sigue creyendo que la charla está abierta hasta que pasan 5 segundos sin que nadie hable (P3, ISO 14230-2), y mientras tanto
        // no contesta otro saludo. Medido en un Peugeot 407 por la línea vieja (torzilla0/407canim): sin la espera da «BUS INIT: ERROR», y con 6 segundos anda
        public static int Silencio = 6000;
        void Callar() { Callar(elm); }
        internal static void Callar(Elm elm) { elm.Comando("ATPC", 1000); if (!elm.Canal.EsRegistro) System.Threading.Thread.Sleep(elm.Canal.EsSimulado ? Math.Min(Silencio, 60) : Silencio); }

        public List<Mensaje> Pedir(string pedido, string contesta)
        {
            if (!SoloLee(pedido)) throw new InvalidOperationException("La app solo lee: no manda " + pedido);
            contesta = quien;
            if (saludada && (DateTime.UtcNow - charlo).TotalSeconds > 4) Saludar();      // la charla se está por cerrar sola
            var r = elm.Pedir(pedido, elm.EsCan ? 2500 : 4000); charlo = DateTime.UtcNow;
            if (r.Count == 0 && elm.EcusPendientes.Count > 0)
            {
                // Pidió que la esperen: se le da el tiempo más largo que permite el adaptador
                elm.Comando("ATSTFF", 800);
                r = elm.Pedir(pedido, 6000);
                elm.Comando(obd.Espera, 800);
            }
            r.RemoveAll(delegate(Mensaje m) { return m.Ecu != contesta; });
            return r;
        }

        bool buscando;      // se les preguntó a todas juntas con una espera más larga: al salir se vuelve a la de siempre

        // Deja todo como estaba y comprueba que el motor siga contestando
        public bool Salir()
        {
            Despedir(); aQuien = "";
            if (!adentro) return true;
            adentro = false;
            elm.Configuracion = antes;
            bool extendida = elm.Extendida; elm.Extendida = false;
            if (linea7) Desarmar7();      // los Volkswagen viejos (VwViejos.cs)
            if (suelto)      // se le hablaba con tramas sueltas: se borra todo lo que se le cambió
            {
                CerrarCanal(); suelto = false; elm.Configuracion = null; elm.Comando("ATPC", 1000); if (obd.EsStn) elm.Comando("STFAC", 1000); elm.Comando("ATD", 1500); foreach (var c in antes) elm.Comando(c, 1000); elm.Configuracion = antes;
            }
            if (buscando) { buscando = false; elm.Configuracion = null; foreach (var c in new[] { "ATCFC1", "ATAT1", obd.Espera }) elm.Comando(c, 1000); elm.Configuracion = antes; }
            if (comoLinea.Length > 0)      // vuelve a la línea de siempre
            {
                bool otra = comoLinea == Largos || comoLinea == Cortos, vuelve = EnLaSegunda || otra; comoLinea = Nada; if (!vuelve || otra) elm.Protocolo = eraProtocolo;
                if (vuelve) { elm.Configuracion = null; bool dicho = false; foreach (var c in antes) if (c.StartsWith("ATSP", StringComparison.Ordinal)) { elm.Comando(c, 1000); dicho = true; } if (!dicho) elm.Comando("ATSP" + elm.Protocolo, 1000); elm.Configuracion = antes; }
            }
            bool deCero = cortada, esperar = conElMotor; cortada = conElMotor = false;
            for (int i = 0; i < 3; i++)
            {
                if (!elm.EsCan)
                {
                    // Primero se vuelve a hablarle a todas, sin cortar la charla. Si no, se empieza de nuevo: hay que cerrarla (ATPC). Si no se la cierra, el adaptador
                    // cree que la charla sigue y no vuelve a saludar: así se trabó en el Palio
                    if (i == 0 && !deCero) elm.Comando("ATSHC233F1", 1000);
                    else { elm.Configuracion = null; if (i > 0 || esperar) Callar(); else elm.Comando("ATPC", 1000); elm.Comando("ATD", 1500); foreach (var c in antes) elm.Comando(c, 1000); elm.Configuracion = antes; }
                    if (elm.Pedir("0100", 9000).Exists(delegate(Mensaje m) { return obd.EcuMotor.Length == 0 || m.Ecu == obd.EcuMotor; })) { obd.AdaptadorSucio = false; return true; }
                    continue;
                }
                if (extendida) elm.Comando("ATCEA", 1000);
                if (i > 0) { elm.Comando("ATD", 1500); foreach (var c in antes) elm.Comando(c, 1000); }
                else
                {
                    elm.Comando("ATFCSM0", 1000);
                    elm.Comando("ATCRA", 1000); elm.Comando("ATAR", 1000);
                    if (elm.Es29Bits) { elm.Comando("ATCP18", 1000); elm.Comando("ATSHDB33F1", 1000); } else elm.Comando("ATSH7DF", 1000);
                }
                var r = elm.Pedir("0100", 3000);
                if (r.Exists(delegate(Mensaje m) { return obd.EcuMotor.Length == 0 || m.Ecu == obd.EcuMotor; })) { obd.AdaptadorSucio = false; return true; }
            }
            AntesDeSalirFallo = true;
            return false;
        }

        // Un dato, leído dos veces. null: no lo dio. igual: las dos veces dijo lo mismo
        public byte[] Dato(string pedido, string contesta, out bool igual)
        {
            igual = false;
            byte[] a = Uno(pedido, contesta);
            if (a == null) return null;
            byte[] b = Uno(pedido, contesta) ?? Uno(pedido, contesta);
            if (Iguales(a, b)) { igual = true; return a; }
            byte[] c = Uno(pedido, contesta);
            if (Iguales(c, b) || Iguales(c, a)) { igual = true; return c; }
            return a;
        }

        byte[] Uno(string pedido, string contesta)
        {
            int salta = pedido.Length / 2;
            foreach (var m in Pedir(pedido, contesta)) if (!m.Danado && m.Datos.Length > salta) return Elm.Sub(m.Datos, salta, m.Datos.Length - salta);
            return null;
        }

        public static bool Iguales(byte[] a, byte[] b)
        {
            if (a == null || b == null || a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
            return true;
        }

        // Lee una computadora: si está, su número de chasis y sus errores
        public ModuloLeido Leer(DireccionModulo d, bool errores)
        {
            if (d.Idioma.Length > 0) return LeerIdioma(d);
            var r = new ModuloLeido { Tipo = d.Tipo, Ecu = d.Contesta, Certeza = d.Certeza, Ficha = d.Id };
            if (!Entrar(d.Pide, d.Contesta)) { r.Fallo = !AdaptadorNoPuede; r.Detalle = AdaptadorNoPuede ? "Este adaptador no puede preguntarle a cada computadora." : "No se le pudo preguntar: el adaptador no contestó bien."; return r; }
            bool hablo = false, mal = false, igual;
            byte[] v = null;
            // Dos vueltas antes de decir que no está: un solo «no contesta» puede ser un corte
            for (int vuelta = 0; vuelta < 2; vuelta++)
            {
                if (v == null)
                {
                    v = Dato("22F190", d.Contesta, out igual);
                    hablo |= v != null || elm.UltimaNegada || elm.EcusPendientes.Count > 0;
                    mal |= v == null && (elm.UltimaDanada || elm.HuboDano || elm.UltimaLectura == Lectura.Fallo);
                    if (v != null) { r.Vin = TextoVin(v); r.VinDudoso = !igual; }
                }
                if (!errores) { if (hablo) break; continue; }
                bool negada, m2;
                var l = LeerErrores(d.Contesta, out negada, out m2);
                mal |= m2;
                // Peugeot y Citroën nuevos: el ABS de un Opel de la misma base (Mokka-e 2023, EscoEvObdScanner) contesta quién es y a las fallas no dice nada. El programa de la marca las pide
                // con 19 02 09 (PSA-RE, diag/protocols/UDS.yml; PyPSADiag): se prueba así antes de decir que no las da. Si el servicio 19 entero no lo conoce (motivo 11), no
                if (l == null && hablo && d.Familia == "psa" && !(negada && elm.UltimoMotivo == 0x11) && (elm.Canal as CanalRepetido == null || ((CanalRepetido)elm.Canal).Tiene("190209"))) { bool n9, m9; l = LeerErrores(d.Contesta, "190209", out n9, out m9); }
                if (l != null) { r.Estado = "ok"; r.Errores = l; r.Detalle = l.Count == 0 ? "Sin fallas" : l.Count == 1 ? "1 falla" : l.Count + " fallas"; if (d.Familia == "psa") IdentificarNuevo(d, r); return r; }
                // «No entiendo» a la forma nueva: puede que hable solo la de la marca. Pasó con el motor de un C3
                if (negada) { if (EsKwp(d.Pide) ? LeerKwp(d, errores, r) : LeerDeAntes(d, r)) return r; r.Estado = "nosesabe"; r.Detalle = OtroIdioma; return r; }
            }
            if (!hablo && EsKwp(d.Pide) && LeerKwp(d, errores, r)) return r;
            if (!errores) r.Estado = hablo ? "nosesabe" : "nocontesta";
            else if (hablo || mal) { r.Estado = "nosesabe"; r.Fallo = true; r.Detalle = hablo ? "Contesta, pero las fallas no llegaron bien." : "No se entendió lo que contestó."; }
            else { r.Estado = "nocontesta"; r.Detalle = r.FaltoSaludo ? "No contestó. " + ApagarElMotor : "No contesta: puede que este auto no la tenga o que hable de otra forma."; }
            return r;
        }
        public const string ApagarElMotor = "Con el motor apagado y el contacto puesto se le puede preguntar de otra forma.";

        // Peugeot y Citroën hasta cerca de 2017. Primero sin saludarla, y si no dice nada, con el saludo. Falso: tampoco habla así
        bool LeerKwp(DireccionModulo d, bool errores, ModuloLeido r)
        {
            var rep = elm.Canal as CanalRepetido; if (rep != null && !rep.Tiene("2180")) return false;      // las lecturas de antes no lo preguntaban
            bool igual, negada, mal; var d80 = Dato("2180", d.Contesta, out igual); bool dijoNo = d80 == null && elm.UltimaNegada;
            if (d80 == null)
            {
                // Sin el saludo hay computadoras que dicen que no a todo: el motor de un C3
                if (!MotorApagado) { r.FaltoSaludo = rep == null; return false; }
                if (rep != null && !rep.Tiene("81")) return false;
                if (!Saludar() && !elm.UltimaNegada && !dijoNo) return false;
                d80 = Dato("2180", d.Contesta, out igual);
            }
            Identificar(d, r, d80);
            r.Kwp = true; r.Estado = "nosesabe"; if (!errores) return true;
            var l = LeerErrores(d.Contesta, "17FF00", out negada, out mal);
            if (l != null) { r.Estado = "ok"; r.Errores = l; r.Detalle = l.Count == 0 ? "Sin fallas" : l.Count == 1 ? "1 falla" : l.Count + " fallas"; }
            else { r.Fallo = !negada; r.Detalle = negada ? "Contesta, pero la app todavía no sabe leerle las fallas." : "Contesta, pero las fallas no llegaron bien."; }
            return true;
        }

        // Qué pieza es: con eso se sabe de qué auto, qué motor lleva y dónde cuenta los arranques
        void Identificar(DireccionModulo d, ModuloLeido r, byte[] d80)
        {
            var rep = elm.Canal as CanalRepetido; bool igual; r.Numero = PiezasPsa.Numero(d80); r.Pieza = PiezasPsa.De(d.Tipo, d80, null); if (r.Pieza != null || (rep != null && !rep.Tiene("21FE"))) return;
            r.Pieza = PiezasPsa.De(d.Tipo, d80, Dato("21FE", d.Contesta, out igual));
        }

        // Lo mismo en los nuevos, con la pregunta de ahora (22 F0 FE y 22 F0 80, PSA-RE): son datos de identificación, solo se leen
        void IdentificarNuevo(DireccionModulo d, ModuloLeido r)
        {
            if (Array.IndexOf(CodigosPsa.Tipos, d.Tipo) < 0) return; var rep = elm.Canal as CanalRepetido; bool igual;
            if (rep == null || rep.Tiene("22F0FE")) { r.Pieza = PiezasPsa.De(d.Tipo, null, Dato("22F0FE", d.Contesta, out igual)); if (r.Pieza != null) return; }
            if (rep != null && !rep.Tiene("22F080")) return; var x = Dato("22F080", d.Contesta, out igual); r.Numero = PiezasPsa.Numero(x); r.Pieza = PiezasPsa.De(d.Tipo, x, null);
        }

        // El motor de un Peugeot o Citroën, en el idioma de la marca: su propia lista de fallas (la de la norma puede estar vacía y esta no), en qué momento apareció la primera y cuántas veces
        // arrancó. Solo con el motor apagado, porque hay que saludarlo. null: no se le pudo preguntar así
        public ModuloLeido LeerMotorPropio(DireccionModulo d)
        {
            var r = new ModuloLeido { Tipo = d.Tipo, Ecu = d.Contesta, Certeza = d.Certeza, Ficha = d.Id }; bool igual;
            if (!EsKwp(d.Pide) || !Entrar(d.Pide, d.Contesta) || !LeerKwp(d, true, r)) return null;
            var rep = elm.Canal as CanalRepetido;
            if (r.Errores.Count > 0 && (rep == null || rep.Tiene("218701"))) r.Condiciones = Dato("218701", d.Contesta, out igual);
            if (r.Pieza != null && (rep == null || rep.Tiene("21FE"))) r.Programada = PiezasPsa.Programada(r.Pieza, Dato("21FE", d.Contesta, out igual));
            // Qué caja lleva, en los dos motores donde se comprobó con un auto de verdad (un C3 y un 208, los dos manuales)
            int en = r.Pieza == null ? 0 : r.Pieza.Computadora == "V345" ? 22 : r.Pieza.Computadora == "ME749_EC5" ? 24 : 0;
            if (en > 0 && (rep == null || rep.Tiene("21A0"))) { var x = Dato("21A0", d.Contesta, out igual); if (igual && x.Length == en) { byte c = x[en == 22 ? 11 : 12]; r.CajaManual = c == 0xFD || (en == 24 && c == 0xFE); } }
            if (r.Pieza != null && r.Pieza.PideArranques.Length > 0 && (rep == null || rep.Tiene(r.Pieza.PideArranques))) { int a = PiezasPsa.Arranques(r.Pieza, Uno(r.Pieza.PideArranques, d.Contesta)), b = PiezasPsa.Arranques(r.Pieza, Uno(r.Pieza.PideArranques, d.Contesta)); if (a == b) r.Arranques = a; }
            return r;
        }
        // Los Fiat con el motor en la línea vieja, después de empezarle la charla a él solo. null: no contestó
        public List<ErrorModulo> FallasPropias(string contesta, string pedido) { bool negada, mal; return LeerErrores(contesta, pedido, out negada, out mal); }

        // Cuándo programaron el motor de un Fiat de línea vieja (1A 99, año, mes y día), con la misma charla. Con dos respuestas iguales
        public DateTime FechaPropia(string contesta) { bool igual; DateTime f; var x = Dato("1A99", contesta, out igual); return igual && FechaBcd(x, out f) ? f : DateTime.MinValue; }

        // De cada falla, con cuántos km y cuándo quedó guardada. Si la primera no lo dice, no se insiste
        // tope: los km que se sabe que tiene el auto
        public void Detallar(List<ErrorModulo> l, string contesta, string familia, double tope = double.NaN)
        {
            if (!DetalleFalla.Sabe(familia)) return;
            var rep = elm.Canal as CanalRepetido; int van = 0; bool ford = familia == "ford"; long reloj = -1;
            // Primero las que están pasando o volvieron a aparecer
            var orden = new List<ErrorModulo>(l.FindAll(delegate(ErrorModulo e) { return e.Volvio; })); orden.AddRange(l.FindAll(delegate(ErrorModulo e) { return !e.Volvio; }));
            foreach (var e in orden)
            {
                if (e.Id == null || van++ >= DetalleFalla.Tope(familia)) continue;
                string pedido = DetalleFalla.Pide(familia, e.Id); bool igual;
                if (rep != null && !rep.Tiene(pedido)) continue;      // las lecturas de antes no lo preguntaban
                var d = Dato(pedido, contesta, out igual);
                // En Ford, de una sola falla puede no haber foto (motivo 31). Si no conoce la pregunta, no se insiste
                if (d == null) { if (!ford) return; e.SinKm = DijoQueNo; if (!DijoQueNo || elm.UltimoMotivo != 0x31) { if (DijoQueNo) foreach (var x in l) if (double.IsNaN(x.Km)) x.SinKm = true; return; } continue; }
                if (!igual) continue; if (!ford) { DetalleFalla.Leer(familia, d, e); continue; }
                if (reloj < 0) { reloj = 0; if (rep == null || rep.Tiene("22DD00")) { bool ig; var r = Dato("22DD00", contesta, out ig); if (r != null && r.Length == 4) reloj = r[0] * 16777216L + r[1] * 65536 + r[2] * 256 + r[3]; } }
                if (!DetalleFalla.LeerFord(d, tope, reloj, Hoy, e)) e.SinKm = true;
            }
        }
        public DateTime Hoy = DateTime.Now;      // cuándo se está leyendo. En una lectura guardada, el día en que se guardó

        internal static string TextoVin(byte[] d)
        {
            var sb = new StringBuilder();
            foreach (byte b in d) if (b > 32 && b < 127) sb.Append((char)b);
            string s = sb.ToString().ToUpperInvariant();
            if (s.Length != 17 || s.Trim(s[0]).Length == 0) return "";      // todo ceros o todo X: no lo tiene cargado
            foreach (char c in s) if (!((c >= '0' && c <= '9') || (c >= 'A' && c <= 'Z')) || c == 'I' || c == 'O' || c == 'Q') return "";
            return s;
        }

        // null: no se pudieron leer. Se leen dos veces y quedan los que salieron iguales
        public List<ErrorModulo> LeerErrores(string contesta, out bool negada, out bool mal) { return LeerErrores(contesta, "", out negada, out mal); }
        // viejo: con qué se le piden en el idioma viejo (17 FF 00 en Peugeot y Citroën, 18 00 FF 00 en Fiat), o de otra forma de la norma (19 02 09). Vacío: la de siempre, 19 02 0D
        List<ErrorModulo> LeerErrores(string contesta, string viejo, out bool negada, out bool mal)
        {
            negada = false; mal = false; var rep = elm.Canal as CanalRepetido;
            if (viejo.Length == 0 && rep != null && !rep.Tiene("19020D") && rep.Tiene("1902FF")) viejo = "1902FF";      // en una copia, a algunas se les pidió la lista entera: trae las mismas, con su estado
            List<ErrorModulo> a = null;
            for (int i = 0; i < 4; i++)
            {
                bool n, m;
                var b = viejo.Length == 0 || viejo.StartsWith("1902", StringComparison.Ordinal) ? Lista(contesta, viejo.Length == 0 ? "19020D" : viejo, out n, out m) : ListaKwp(contesta, viejo, out n, out m);
                negada |= n; mal |= m;
                if (b == null) { if (n) return null; if (!m && a == null && i >= 1) return null; continue; }
                if (a != null && Mismos(a, b)) return b;
                a = b;
            }
            mal = true;
            return null;
        }

        static bool Mismos(List<ErrorModulo> a, List<ErrorModulo> b)
        {
            if (a.Count != b.Count) return false;
            foreach (var x in a) if (!b.Exists(delegate(ErrorModulo y) { return y.Clave == x.Clave; })) return false;
            return true;
        }

        // 57 (o 58) <cuántos> y de a tres: código (2) y estado. En el 57, Qué quiere decir cada estado no está publicado: se dice nada más que quedó guardado, y el número va en el archivo de la lectura
        // 53 <cuántos> y de a dos: el código solo, sin decir cuándo pasó
        public static List<ErrorModulo> ErroresKwp(byte[] d)
        {
            if (d.Length >= 2 && d[0] == 0x53)
            {
                if (d.Length != 2 + 2 * d[1]) return null; var s = new List<ErrorModulo>();
                for (int i = 2; i + 1 < d.Length; i += 2) { string c = d[i] == 0 && d[i + 1] == 0 ? null : Pids.Dtc(d[i], d[i + 1]); if (c != null && !s.Exists(delegate(ErrorModulo y) { return y.Codigo == c; })) s.Add(new ErrorModulo { Codigo = c, Estado = 0x08, SinEstado = true }); }
                return s;
            }
            if (d.Length < 2 || (d[0] != 0x57 && d[0] != 0x58) || d.Length != 2 + 3 * d[1]) return null;
            var l = new List<ErrorModulo>();
            for (int i = 2; i + 2 < d.Length; i += 3)
            {
                string c = d[i] == 0 && d[i + 1] == 0 ? null : Pids.Dtc(d[i], d[i + 1]); if (c == null) continue;
                // En el 18 (ISO 14230-3) los bits 5 y 6 dicen si está pasando (11), si quedó guardado (01) o si todavía no es seguro (10). En el Palio, la luz de patente quemada vino con 11
                int cuando = d[0] == 0x58 ? d[i + 2] >> 5 & 3 : 1;
                var e = new ErrorModulo { Codigo = c, Estado = cuando == 3 ? 0x09 : cuando == 2 ? 0x04 : 0x08, SinEstado = d[0] == 0x57 }; if (!l.Exists(delegate(ErrorModulo y) { return y.Clave == e.Clave; })) l.Add(e);
            }
            return l;
        }
        List<ErrorModulo> ListaKwp(string contesta, string pedido, out bool negada, out bool mal)
        {
            var ms = Pedir(pedido, contesta); negada = ms.Count == 0 && elm.UltimaNegada; mal = elm.UltimaDanada || (ms.Count == 0 && elm.UltimaLectura == Lectura.Fallo);
            foreach (var m in ms) { var l = m.Danado || elm.UltimaDanada ? null : ErroresKwp(m.Datos); if (l == null) mal = true; else return l; }
            return null;
        }

        // 59 02 y de a cuatro: código (2), clase de falla, estado. null: no es una lista de esas
        public static List<ErrorModulo> DeLaLista(byte[] d)
        {
            if (d == null || d.Length < 3 || d[0] != 0x59 || d[1] != 0x02 || (d.Length - 3) % 4 != 0) return null; var l = new List<ErrorModulo>();
            for (int i = 3; i + 3 < d.Length; i += 4)
            {
                int estado = d[i + 3];
                if ((estado & 0x0D) == 0) continue;       // solo dice que todavía no lo probó
                string c = Pids.Dtc(d[i], d[i + 1]);
                if (c == null) continue;
                var e = new ErrorModulo { Codigo = c, TipoFalla = d[i + 2], Estado = estado, Id = Elm.Sub(d, i, 3) };
                if (!l.Exists(delegate(ErrorModulo y) { return y.Clave == e.Clave; })) l.Add(e);
            }
            return l;
        }
        List<ErrorModulo> Lista(string contesta, string pedido, out bool negada, out bool mal)
        {
            var ms = Pedir(pedido, contesta);
            negada = ms.Count == 0 && elm.UltimaNegada;
            mal = elm.UltimaDanada || (ms.Count == 0 && elm.UltimaLectura == Lectura.Fallo);
            foreach (var m in ms)
            {
                // 59 02 <qué estados maneja> y de a cuatro: código (2), clase de falla, estado
                if (m.Danado || m.Datos.Length < 3 || (m.Datos.Length - 3) % 4 != 0) { mal = true; continue; }
                var l = DeLaLista(m.Datos);
                if (elm.UltimaDanada) { mal = true; return null; }
                return l;
            }
            return null;
        }
    }
}

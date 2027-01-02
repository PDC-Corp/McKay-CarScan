// MCKAY CARSCAN - Autos virtuales: guarda la copia de cada auto, dice cuánto se pudo copiar y compara una copia con otra
// Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE).
//
// Una copia es la grabación de lo que contestó el auto, con sus archivos originales. No es lo que las computadoras tienen guardado adentro:
// por el enchufe solo se ve lo que contestan. De ahí sale todo lo demás, y cada dato dice de qué archivo y de qué renglón es.
// Qué se le pregunta a cada computadora está en app\datos\copiar.tsv.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text;

namespace McKayCarScan
{
    // Lo que la app sabe preguntarle a una computadora
    public class PlanCompu
    {
        public string Tipo = "", AQuien = "", Contesta = "", PorQueNo = "";
        public bool Vivas;               // se le pregunta solo si ya contestó algo: en esta marca puede estar en varios números
        public bool Puede;               // hay autos que no la tienen: si no contesta, no se cuenta
        public readonly List<string> Pedidos = new List<string>();
        public bool Norma { get { return AQuien == "motor"; } }
    }

    public static class PlanCopia
    {
        static readonly List<string[]> filas = new List<string[]>();
        public static int Filas { get { return filas.Count; } }
        public static void Cargar(string carpeta)
        {
            filas.Clear(); string f = Path.Combine(carpeta, "copiar.tsv"); if (!File.Exists(f)) return;
            foreach (var l in File.ReadAllLines(f, Encoding.UTF8)) { var p = l.Split('\t'); if (p.Length >= 8 && !l.StartsWith("#", StringComparison.Ordinal)) filas.Add(p); }
        }

        static readonly string[] Quien = { "22F187", "22F188", "22F189", "22F18A", "22F18B", "22F190", "22F191", "22F192", "22F193", "22F194", "22F195", "22F197", "22F199", "22F19E", "1902FF" };
        // Las que tiene cualquier auto de estos años. Si no se sabe cómo hablarles, igual se cuentan: el porcentaje no tiene que hacer creer que se copió más de lo que se copió
        static readonly string[] Todas = { "motor", "tablero", "carroceria", "frenos", "direccion", "airbag" };
        public const string NoSabemos = "Todavía no sabemos cómo preguntarle a la de este auto.";

        // linea: can · vieja. chasis: alcanza con los diez primeros lugares, hay modelos que tienen las computadoras en otros números
        public static List<PlanCompu> Para(string familia, string linea, Cinta c, string chasis = "") { return Para(familia, linea, c == null ? null : Mejores(new[] { c }), chasis); }
        public static List<PlanCompu> Para(string familia, string linea, Dictionary<string, Intercambio> ya, string chasis = "")
        {
            var r = new List<PlanCompu>(); var motor = new PlanCompu { Tipo = "motor", AQuien = "motor" }; string ecu; motor.Pedidos.AddRange(DeLaNorma(ya, out ecu)); motor.Contesta = ecu; r.Add(motor); bool propias = false;
            foreach (var p in filas)
            {
                if (p[0] != familia || p[1] != linea) continue; propias = true;
                var x = new PlanCompu { Tipo = p[2], AQuien = p[3], Contesta = p[4], Puede = p[6] == "puede", PorQueNo = p[7] }; x.Pedidos.AddRange(Abrir(p[5])); r.Add(x);
            }
            if (!propias && linea == "can")
                foreach (var d in ModulosDb.De(familia, chasis))
                {
                    if (d.Tipo == "motor" || GuionPuente.Es50(d.Pide)) continue;
                    var x = new PlanCompu { Tipo = d.Tipo, AQuien = d.Pide + " " + d.Contesta, Contesta = d.Contesta, Vivas = true, Puede = d.Otra || Array.IndexOf(Todas, d.Tipo) < 0 }; x.Pedidos.AddRange(Quien);
                    if (d.Tipo != "airbag") foreach (var k in ModulosDb.KmDe(familia, chasis)) if (k.Pide == d.Pide && k.Contesta == d.Contesta && k.Pedido.StartsWith("22", StringComparison.Ordinal) && !x.Pedidos.Contains(k.Pedido)) x.Pedidos.Add(k.Pedido);
                    r.Add(x);
                }
            if (!propias) foreach (var t in Todas) if (!r.Exists(delegate(PlanCompu y) { return y.Tipo == t; })) r.Add(new PlanCompu { Tipo = t, PorQueNo = NoSabemos });
            return r;
        }

        // «2100-21FF 1800FF00»: todas, de a una
        public static List<string> Abrir(string s)
        {
            var r = new List<string>();
            foreach (var x in s.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
            {
                int g = x.IndexOf('-'); if (g < 0) { r.Add(x); continue; }
                int a = int.Parse(x.Substring(0, g), NumberStyles.HexNumber, CultureInfo.InvariantCulture), b = int.Parse(x.Substring(g + 1), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
                for (int n = a; n <= b; n++) r.Add(n.ToString("X" + g));
            }
            return r;
        }

        // Lo que el motor da por la norma: lo dice él mismo, en sus listas (01 00, 01 20..., 06 00, 09 00)
        static List<string> DeLaNorma(Dictionary<string, Intercambio> ya, out string ecu)
        {
            var r = new List<string>(); ecu = "";
            if (ya != null) foreach (var x in ya.Values) if (x.Pedido == "0100" && x.Caso == Caso.Contesto && (ecu.Length == 0 || x.Contesta == "7E8" || x.Contesta == "10")) ecu = x.Contesta;
            foreach (var s in new[] { "01", "06", "09" })
                for (int b = 0; b < 0xE0; b += 0x20)
                {
                    string q = s + b.ToString("X2"); r.Add(q); Intercambio x; if (ya == null || !ya.TryGetValue(ecu + "|" + q, out x) || x.Caso != Caso.Contesto) break;
                    int desde = Math.Max(2, x.Datos.Length - 4); bool sigue = false;      // en algunas líneas viene un lugar antes de la lista
                    for (int i = 0; i < 32 && desde + i / 8 < x.Datos.Length; i++)
                    {
                        if ((x.Datos[desde + i / 8] & (1 << (7 - i % 8))) == 0) continue; int n = b + i + 1; if (n % 0x20 == 0) { sigue = true; continue; }
                        if (s == "09" && (n == 1 || n == 3 || n == 5 || n == 7 || n == 9)) continue;      // solo dicen cuántos renglones tiene el que sigue
                        r.Add(s + n.ToString("X2"));
                    }
                    if (!sigue) break;
                }
            r.Add("03"); r.Add("07"); r.Add("0A"); return r;
        }

        // De cada pregunta, lo mejor que se supo; entre dos iguales, lo más nuevo
        public static Dictionary<string, Intercambio> Mejores(IEnumerable<Cinta> cintas)
        {
            var r = new Dictionary<string, Intercambio>();
            foreach (var c in cintas) foreach (var x in c.Todo)
            {
                Intercambio y; if (x.Contesta.Length == 0) continue;
                if (!r.TryGetValue(x.Clave, out y) || Vale(x) > Vale(y) || (Vale(x) == Vale(y) && (MismoMomento(x, y) ? x.Hora >= y.Hora : !x.EnMarcha))) r[x.Clave] = x;
            }
            return r;
        }
        // De lo que se charló en otra fecha, solo lo que la copia no tenía
        public static Dictionary<string, Intercambio> ConCharlas(Dictionary<string, Intercambio> ya, List<Cinta> charlas)
        {
            if (charlas.Count > 0) foreach (var x in Mejores(charlas)) { Intercambio y; if (x.Value.DeCharla && (!ya.TryGetValue(x.Key, out y) || !y.Copiada && x.Value.Copiada)) ya[x.Key] = x.Value; } return ya;
        }
        static int Vale(Intercambio x) { return (x.Copiada ? 10 : 0) + (int)x.Caso; }

        // Lo que cada computadora da en su idioma no se mezcla: vale lo del motor apagado, y lo de en marcha va aparte. Si no, dos copias iguales parecerían distintas
        static bool EnSuIdioma(string pedido) { return pedido.StartsWith("21", StringComparison.Ordinal) || pedido.StartsWith("22", StringComparison.Ordinal); }
        internal static bool MismoMomento(Intercambio a, Intercambio b) { return a.EnMarcha == b.EnMarcha || !EnSuIdioma(a.Pedido); }

        internal static bool HayEnMarcha(IEnumerable<Cinta> cintas) { foreach (var c in cintas) foreach (var x in c.Todo) if (x.EnMarcha && x.Copiada && EnSuIdioma(x.Pedido)) return true; return false; }
        // Lo que el motor ya contestó en su idioma, para preguntárselo de nuevo en marcha: solo ahí se ve qué está midiendo. Son las mismas preguntas, y a una computadora que contesta sin pedirle nada.
        // En los Peugeot y Citroën no: a esa se la saluda solo con el motor apagado. vuelta: 1, 2... Lo que ya se preguntó esas veces no se repite
        public const int VueltasEnMarcha = 2;
        public static string FaltanEnMarcha(string familia, string linea, IList<Cinta> cintas, int vuelta)
        {
            var ya = Mejores(cintas); var veces = new Dictionary<string, int>(); foreach (var c in cintas) foreach (var x in c.Todo) if (x.EnMarcha && x.Copiada) { int n; veces.TryGetValue(x.Clave, out n); veces[x.Clave] = n + 1; }
            var s = new StringBuilder();
            foreach (var p in Para(familia, linea, ya))
            {
                string pide = p.AQuien.Split(' ')[0]; if (p.Tipo != "motor" || p.Norma || pide.Length == 0 || LectorModulos.EsKwp(pide) || LectorModulos.SeAbre(pide)) continue;
                var f = p.Pedidos.FindAll(delegate(string q) { Intercambio x; int n; return EnSuIdioma(q) && ya.TryGetValue(p.Contesta + "|" + q, out x) && x.Caso == Caso.Contesto && !(veces.TryGetValue(x.Clave, out n) && n >= vuelta); }); if (f.Count == 0) continue;
                s.Append("a ").Append(p.AQuien).Append('\n'); for (int i = 0; i < f.Count; i += 12) s.Append("? ").Append(string.Join(" ", f.GetRange(i, Math.Min(12, f.Count - i)).ToArray())).Append('\n');
            }
            return s.ToString();
        }

        // ¿Contestó por los contactos 3 y 11? En los Ford y los Mazda hay computadoras que por 6 y 14 no están. Vale por dónde contestó, no por dónde se la llamó
        public static bool EnLaSegunda(PlanCompu p, Dictionary<string, Intercambio> ya)
        {
            bool si = false; if (p.Norma || p.Contesta.Length == 0 || ya == null) return false;
            foreach (var x in ya.Values) if (x.Contesta == p.Contesta && (x.Caso == Caso.Contesto || x.Caso == Caso.DijoQueNo)) { if (x.Linea != "3/11") return false; si = true; } return si;
        }
        // Lo que falta, escrito como un pedido para el que le pregunta al auto. "": no falta nada
        public static string Faltan(List<PlanCompu> plan, Dictionary<string, Intercambio> ya, bool norma)
        {
            var s = new StringBuilder(); bool segunda = false; var orden = new List<PlanCompu>(plan.FindAll(delegate(PlanCompu p) { return !EnLaSegunda(p, ya); })); orden.AddRange(plan.FindAll(delegate(PlanCompu p) { return EnLaSegunda(p, ya); }));
            foreach (var p in orden)
            {
                if (p.AQuien.Length == 0 || p.Norma != norma) continue;
                if (p.Vivas) { bool viva = false; foreach (var x in ya.Values) viva |= x.Contesta == p.Contesta && (x.Caso == Caso.Contesto || x.Caso == Caso.DijoQueNo); if (!viva) continue; }
                var f = p.Pedidos.FindAll(delegate(string q) { Intercambio x; return !ya.TryGetValue(p.Contesta + "|" + q, out x) || !x.Copiada; }); if (f.Count == 0) continue;
                if (!segunda && EnLaSegunda(p, ya)) { segunda = true; s.Append("linea ford2\n"); }
                s.Append("a ").Append(p.AQuien).Append('\n'); var sueltas = new List<string>();
                for (int i = 0; i < f.Count; )
                {
                    int n = 1; while (i + n < f.Count && f[i + n].Length == f[i].Length && Convert.ToInt64(f[i + n], 16) == Convert.ToInt64(f[i], 16) + n) n++;
                    if (n >= 8 && f[i].Length == 4 && !p.Norma) { s.Append("rango ").Append(f[i]).Append(' ').Append(f[i + n - 1]).Append('\n'); } else { n = 1; sueltas.Add(f[i]); }
                    i += n;
                }
                // Primero las sueltas: son las que dicen quién es y qué errores tiene
                if (sueltas.Count > 0) { string t = "a " + p.AQuien + "\n"; int en = s.ToString().LastIndexOf(t, StringComparison.Ordinal) + t.Length; var u = new StringBuilder(); for (int i = 0; i < sueltas.Count; i += 12) u.Append("? ").Append(string.Join(" ", sueltas.GetRange(i, Math.Min(12, sueltas.Count - i)).ToArray())).Append('\n'); s.Insert(en, u.ToString()); }
            }
            return s.ToString();
        }
    }

    // Cuánto se copió de una computadora
    public class CompuCopiada
    {
        public string Tipo = "", Contesta = "", Detalle = "", Pieza = "", Programa = "";
        public string Nombre { get { return ModulosDb.Nombre(Tipo); } }
        public int Total, Copiadas, Calladas, Datos, Otras;      // Calladas: se preguntó y no contestó, o no llegó bien · Datos: a cuántas contestó con un dato · Otras: preguntas de otra clase, que tampoco contestó
        public int SinPreguntar { get { return Math.Max(0, Total - Copiadas - Calladas); } }
        public double Porcentaje { get { return Total == 0 ? 0 : 100.0 * Copiadas / Total; } }
        // copiada · parte · callada · sinpreguntar · nollega
        public string Estado = "sinpreguntar";
        public bool Cuenta = true, Habla;      // Habla: a otra cosa sí contestó, así que está
        public DateTime? Fecha;          // cuándo dice que la programaron o la hicieron
        public bool FechaAProbar;        // se vio en pocos autos
        public DateTime? OtraFecha;      // los mismos números, leídos de la otra forma, también dan una fecha posible
        public int Errores = -1;         // -1: no se sabe
        public readonly List<string> Codigos = new List<string>();
        public string Titulo { get { switch (Estado) { case "copiada": return "Se le preguntó todo"; case "parte": return "Falta preguntarle"; case "callada": return "No contestó"; case "sincompu": return "Normal si es manual"; case "nollega": return "No se llega"; } return "Sin preguntar"; } }
        public double ParteCopiada { get { return Total == 0 ? 0 : (double)Copiadas / Total; } }
        public double ParteCallada { get { return Total == 0 ? 0 : (double)Calladas / Total; } }
    }

    // Una vez que se copió: los archivos y cómo estaba el auto
    public class CopiaAuto
    {
        public string Carpeta = "", Km = "", Nafta = "", Momentos = "", Corte = "", Version = "", Nota = "", Errores = ""; public DateTime Fecha; public bool Termino; public double Antes = double.NaN, Despues = double.NaN;
        public string Nombre { get { return Path.GetFileName(Carpeta); } }
        public string FechaTexto { get { return Fecha.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture); } }
        public double KmNumero { get { double n; return double.TryParse(Km.Replace(".", "").Replace(",", "").Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out n) && n >= 1 ? n : double.NaN; } }
        public List<string> Lecturas
        {
            get { return Archivos("lectura*.txt"); }
        }
        List<string> Archivos(string cuales) { var r = new List<string>(); if (Directory.Exists(Carpeta)) foreach (var f in Directory.GetFiles(Carpeta, cuales)) r.Add(f); r.Sort(StringComparer.OrdinalIgnoreCase); return r; }
        // Lo que se le preguntó charlando con Claude en otra fecha (ver CharlaACopia.cs). Aparte: no es de cuando se copió, y los km pueden ser otros
        public List<string> ArchivosDeCharla { get { return Archivos("charla*.txt"); } }
        public List<Cinta> Charlas { get { return Leer(ArchivosDeCharla); } }
        static readonly Dictionary<string, Cinta> cintas = new Dictionary<string, Cinta>();
        public List<Cinta> Cintas { get { return Leer(Lecturas); } }
        List<Cinta> Leer(List<string> archivos)
        {
            var r = new List<Cinta>();
            foreach (var f in archivos)
            {
                try
                {
                    var i = new FileInfo(f); string k = f + "|" + i.Length + "|" + i.LastWriteTimeUtc.Ticks; Cinta c;
                    lock (cintas) if (!cintas.TryGetValue(k, out c)) { c = Cinta.Leer(f); c.Archivo = Nombre + "\\" + i.Name; foreach (var x in c.Todo) x.Archivo = c.Archivo; if (cintas.Count > 60) cintas.Clear(); cintas[k] = c; }
                    r.Add(c);
                }
                catch (Exception) { }      // un archivo roto no tiene que esconder a los demás
            }
            return r;
        }
        public string Acta { get { return Path.Combine(Carpeta, "acta.txt"); } }
        internal static string Num(double v) { return double.IsNaN(v) ? "" : v.ToString("0.0", CultureInfo.InvariantCulture); }
        public void Guardar()
        {
            Directory.CreateDirectory(Carpeta);
            AutosCopiados.Escribir(Acta, "fecha", Fecha.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture), "km del tablero (los anota la persona)", Km, "nafta (la anota la persona)", Nafta, "batería al empezar", Num(Antes), "batería al terminar", Num(Despues), "con el auto", Momentos,
                "terminó", Termino ? "sí" : "no", "por qué se cortó", Corte, "errores antes y después", Errores, "versión de la app", Version, "nota", Nota);
        }
        public static CopiaAuto Leer(string carpeta)
        {
            var d = AutosCopiados.LeerClaves(Path.Combine(carpeta, "acta.txt")); if (d == null) return null; Func<string, string> v = delegate(string k) { string x; return d.TryGetValue(k, out x) ? x : ""; }; Func<string, double> n = delegate(string k) { double x; return double.TryParse(v(k), NumberStyles.Float, CultureInfo.InvariantCulture, out x) ? x : double.NaN; };
            var c = new CopiaAuto { Carpeta = carpeta, Km = v("km del tablero (los anota la persona)"), Nafta = v("nafta (la anota la persona)"), Antes = n("batería al empezar"), Despues = n("batería al terminar"), Momentos = v("con el auto"), Termino = v("terminó") == "sí", Corte = v("por qué se cortó"), Errores = v("errores antes y después"), Version = v("versión de la app"), Nota = v("nota") };
            if (!DateTime.TryParseExact(v("fecha"), "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out c.Fecha)) c.Fecha = Directory.GetCreationTime(carpeta);
            return c;
        }
    }

    public class CambioCopia { public string Compu = "", Pregunta = "", Antes = "", Despues = "", Que = ""; public bool ComoLosKm; }
    public class Comparacion
    {
        public bool TableroIgual;      // los km que guarda el tablero subieron lo mismo que lo anotado
        // En una frase, sin las preguntas ni los números crudos
        public string Simple { get { return Anduvo >= 1 ? "Entre las dos últimas anduvo " + Anduvo.ToString("N0", Es) + " km" + (TableroIgual ? ", y el tablero subió lo mismo." : ".") : Anduvo == 0 ? "Las dos últimas son con los mismos km." : ""; } }
        static readonly CultureInfo Es = new CultureInfo("es-AR");
        public CopiaAuto A, B; public int Repetidas, Iguales; public double Anduvo = double.NaN; public readonly List<CambioCopia> Cambios = new List<CambioCopia>();
        public string Texto
        {
            get
            {
                if (Repetidas == 0) return "Las dos copias no tienen ninguna pregunta en común: no se pueden comparar.";
                int k = Cambios.FindAll(delegate(CambioCopia c) { return c.ComoLosKm; }).Count, o = Cambios.Count - k;
                return "De " + Repetidas + (Repetidas == 1 ? " pregunta que está" : " preguntas que están") + " en las dos, " + Iguales + (Iguales == 1 ? " contestó" : " contestaron") + " lo mismo." + (k > 0 ? " " + (k == 1 ? "Una subió" : k + " subieron") + " igual que los km del tablero." : "") + (o > 0 ? " " + (o == 1 ? "Otra cambió." : (k > 0 ? "Otras " : "") + o + " cambiaron.") : "");
            }
        }
    }

    public class AutoCopiado
    {
        public string Carpeta = "", Nombre = "", Marca = "", Modelo = "", Anio = "", Motor = "", Usa = "", Familia = "", Linea = "", Forma = "", AnioFoto = "", Chasis = "", Huella = ""; public bool Prueba;      // Forma y AnioFoto: para elegir la imagen
        public readonly List<CopiaAuto> Copias = new List<CopiaAuto>();      // la más nueva primero
        public string Titulo { get { string t = (Marca + " " + Modelo + " " + Anio).Replace("  ", " ").Trim(); return t.Length > 0 ? t : "Auto sin reconocer"; } }
        public string Id { get { return Path.GetFileName(Carpeta); } }
        public CopiaAuto Ultima { get { return Copias.Count > 0 ? Copias[0] : null; } }
        // La que se puede usar como auto virtual: la más nueva que tenga la revisión entera
        public CopiaAuto ParaUsar { get { foreach (var c in Copias) if (c.Cintas.Exists(delegate(Cinta x) { return x.Revisada; })) return c; return null; } }
        public Dictionary<string, Intercambio> Mejores { get { var l = new List<Cinta>(); var otras = new List<Cinta>(); foreach (var c in Copias) { l.AddRange(c.Cintas); otras.AddRange(c.Charlas); } return PlanCopia.ConCharlas(PlanCopia.Mejores(l), otras); } }

        List<CompuCopiada> compus; double porcentaje;
        public List<CompuCopiada> Compus { get { if (compus == null) compus = AutosCopiados.Contar(Familia, Linea, Mejores, out porcentaje, Chasis); return compus; } }
        public double Porcentaje { get { var x = Compus; return x == null ? 0 : porcentaje; } }
        public string PorcentajeTexto { get { return AutosCopiados.Entero(Porcentaje) + " %"; } }
        public int DatosCopiados { get { int n = 0; foreach (var c in Compus) n += c.Datos; return n; } }

        // Fiat por la red de 50: el tablero guarda, además de los km, una cuenta que baja igual que ellos (visto en un Palio de 2017)
        public string CuentaTexto
        {
            get
            {
                foreach (var c in Copias)
                {
                    Intercambio x; if (double.IsNaN(c.KmNumero) || !PlanCopia.Mejores(c.Cintas).TryGetValue("7C3:F1|2139", out x) || x.Caso != Caso.Contesto) continue;
                    double v = Cuenta(x.Dato, c.KmNumero); var es = new CultureInfo("es-AR"); if (double.IsNaN(v)) return "";
                    return "El tablero guarda una cuenta que baja igual que los km. Puede ser la del service: " + (v < 0 ? "estaría vencido hace " + (-v).ToString("N0", es) + " km, desde los " + (c.KmNumero + v).ToString("N0", es) : "faltarían " + v.ToString("N0", es) + " km") + ". Falta confirmarlo.";
                }
                return "";
            }
        }
        // Dos bytes con signo. NaN: vacía, o no puede ser una cuenta de km
        public static double Cuenta(byte[] d, double km) { if (d == null || d.Length != 2) return double.NaN; int v = (short)(d[0] * 256 + d[1]); return v == 0 || v == -1 || (km > 0 && km + v <= 0) ? double.NaN : v; }
        public double CuentaService
        {
            get
            {
                foreach (var c in Copias) { Intercambio x; if (double.IsNaN(c.KmNumero) || !PlanCopia.Mejores(c.Cintas).TryGetValue("7C3:F1|2139", out x) || x.Caso != Caso.Contesto) continue; return Cuenta(x.Dato, c.KmNumero); }
                return double.NaN;
            }
        }
        public string FechasTexto { get { string t, n; AutosCopiados.MirarFechas(Compus, out t, out n); return t; } }
        public string FechasNivel { get { string t, n; AutosCopiados.MirarFechas(Compus, out t, out n); return n; } }

        // Una copia se controla con otra: qué computadoras contestaron lo mismo en dos copias, y cuáles se copiaron una sola vez. Con menos de 3 preguntas repetidas no alcanza
        public string ComprobadoTexto
        {
            get
            {
                if (Copias.Count < 2) return ""; var si = new List<string>(); var no = new List<string>(); var l = new List<Dictionary<string, Intercambio>>(); foreach (var c in Copias) l.Add(PlanCopia.Mejores(c.Cintas));
                foreach (var c in Compus)
                {
                    if (c.Copiadas == 0) continue; int mas = 0;
                    for (int i = 0; i < l.Count; i++) for (int j = i + 1; j < l.Count; j++)
                    {
                        int rep = 0, igual = 0; foreach (var k in l[i]) { Intercambio a = k.Value, b; if (AutosCopiados.NombreDe(a.Contesta) != c.Nombre || !AutosCopiados.Quieta(a) || !l[j].TryGetValue(k.Key, out b) || b.Caso != Caso.Contesto || !PlanCopia.MismoMomento(a, b)) continue; rep++; if (a.Hexa == b.Hexa) igual++; }
                        if (rep >= 3 && igual * 10 >= rep * 8) mas = Math.Max(mas, igual);
                    }
                    (mas > 0 ? si : no).Add(Kilometros.Articulo(c.Tipo));
                }
                return (si.Count > 0 ? "Comprobado con otra copia: " + Y(si) + "." : "") + (no.Count > 0 ? (si.Count > 0 ? " " : "") + "Copiado una sola vez: " + Y(no) + "." : "");
            }
        }
        static string Y(List<string> l) { return l.Count < 2 ? string.Join("", l.ToArray()) : string.Join(", ", l.GetRange(0, l.Count - 1).ToArray()) + " y " + l[l.Count - 1]; }

        // Lo que quedó sin copiar. Cada auto se enchufa una vez: no se le pide a nadie que vuelva
        public List<string> Pendientes
        {
            get
            {
                var r = new List<string>(); if (Copias.Count == 0) { r.Add("Copiarlo por primera vez."); return r; }
                if (File.Exists(ParaProbar)) r.Add("Lo que dejó escrito Claude después de estudiarlo.");
                foreach (var c in Compus)
                {
                    if (c.Estado == "callada" && c.Cuenta) r.Add(c.Nombre + ": no contestó.");
                    else if (c.Estado != "nollega" && c.Estado != "callada" && c.SinPreguntar + c.Calladas > 0 && c.Cuenta) r.Add(c.Nombre + ": falta" + (c.SinPreguntar + c.Calladas == 1 ? " 1 pregunta." : "n " + (c.SinPreguntar + c.Calladas) + " preguntas."));
                }
                if (!Copias.Exists(delegate(CopiaAuto x) { return x.Momentos.IndexOf("en marcha", StringComparison.Ordinal) >= 0; })) r.Add("La parte con el motor prendido.");
                else { var l = new List<Cinta>(); foreach (var c in Copias) l.AddRange(c.Cintas); if (!PlanCopia.HayEnMarcha(l) && PlanCopia.FaltanEnMarcha(Familia, Linea, l, 1).Length > 0) r.Add("Los datos propios del motor, con el motor prendido."); }
                return r;
            }
        }
        public string ParaProbar { get { return Path.Combine(Carpeta, "para probar.txt"); } }

        public void Guardar()
        {
            Directory.CreateDirectory(Carpeta);
            AutosCopiados.Escribir(Path.Combine(Carpeta, "auto.txt"), "nombre", Nombre, "marca", Marca, "modelo", Modelo, "año", Anio, "motor", Motor, "usa", Usa, "familia", Familia, "línea", Linea, "forma", Forma, "año para la imagen", AnioFoto, "chasis (los primeros 10 lugares)", Chasis, "huella", Huella, "inventado, para probar la app", Prueba ? "sí" : "no");
        }
        public static AutoCopiado Leer(string carpeta)
        {
            var d = AutosCopiados.LeerClaves(Path.Combine(carpeta, "auto.txt")); if (d == null) return null; Func<string, string> v = delegate(string k) { string x; return d.TryGetValue(k, out x) ? x : ""; };
            var a = new AutoCopiado { Carpeta = carpeta, Nombre = v("nombre"), Marca = v("marca"), Modelo = v("modelo"), Anio = v("año"), Motor = v("motor"), Usa = v("usa"), Familia = v("familia"), Linea = v("línea"), Forma = v("forma"), AnioFoto = v("año para la imagen"), Chasis = v("chasis (los primeros 10 lugares)"), Huella = v("huella"), Prueba = v("inventado, para probar la app") == "sí" };
            foreach (var x in Directory.GetDirectories(carpeta)) { var c = CopiaAuto.Leer(x); if (c != null) a.Copias.Add(c); }
            a.Copias.Sort(delegate(CopiaAuto x, CopiaAuto y) { return y.Fecha.CompareTo(x.Fecha); });
            return a;
        }
    }

    public static class AutosCopiados
    {
        public static string Carpeta = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "McKay CarScan", "Autos virtuales");
        public static string Donde { get { return "Documentos, McKay CarScan, Autos virtuales"; } }
        static readonly UTF8Encoding Utf = new UTF8Encoding(true); static readonly CultureInfo Es = new CultureInfo("es-AR"), Inv = CultureInfo.InvariantCulture;

        internal static void Escribir(string ruta, params string[] claves)
        {
            var s = new StringBuilder(); for (int i = 0; i + 1 < claves.Length; i += 2) s.Append(claves[i]).Append(": ").Append((claves[i + 1] ?? "").Replace('\r', ' ').Replace('\n', ' ')).Append("\r\n");
            string t = ruta + ".tmp"; File.WriteAllText(t, s.ToString(), Utf); if (File.Exists(ruta)) File.Delete(ruta); File.Move(t, ruta);
        }
        internal static Dictionary<string, string> LeerClaves(string ruta)
        {
            try
            {
                if (!File.Exists(ruta)) return null; var r = new Dictionary<string, string>();
                foreach (var l in File.ReadAllLines(ruta, Encoding.UTF8)) { int p = l.IndexOf(": ", StringComparison.Ordinal); if (p > 0) r[l.Substring(0, p)] = l.Substring(p + 2).Trim(); }
                return r;
            }
            catch (IOException) { return null; } catch (UnauthorizedAccessException) { return null; }
        }

        public static List<AutoCopiado> Todos()
        {
            var r = new List<AutoCopiado>(); if (!Directory.Exists(Carpeta)) return r;
            foreach (var d in Directory.GetDirectories(Carpeta)) { var a = AutoCopiado.Leer(d); if (a != null) r.Add(a); }
            r.Sort(delegate(AutoCopiado a, AutoCopiado b) { DateTime x = a.Ultima == null ? DateTime.MinValue : a.Ultima.Fecha, y = b.Ultima == null ? DateTime.MinValue : b.Ultima.Fecha; int c = y.CompareTo(x); return c != 0 ? c : string.Compare(a.Nombre, b.Nombre, StringComparison.CurrentCultureIgnoreCase); });
            return r;
        }
        public static AutoCopiado Buscar(string id) { if (string.IsNullOrEmpty(id)) return null; string d = Path.Combine(Carpeta, Path.GetFileName(id)); return Directory.Exists(d) ? AutoCopiado.Leer(d) : null; }

        static string Limpio(string s) { var b = new StringBuilder(); foreach (char c in s ?? "") b.Append(char.IsLetterOrDigit(c) || c == '-' || c == '_' ? c : ' '); string r = b.ToString(); while (r.IndexOf("  ", StringComparison.Ordinal) >= 0) r = r.Replace("  ", " "); r = r.Trim(); return r.Length > 60 ? r.Substring(0, 60).Trim() : r; }
        static string Libre(string nombre, string laMisma)
        {
            string b = Limpio(nombre); if (b.Length == 0) b = "Auto"; string r = Path.Combine(Carpeta, b);
            for (int i = 2; Directory.Exists(r) && !string.Equals(r, laMisma, StringComparison.OrdinalIgnoreCase); i++) r = Path.Combine(Carpeta, b + " " + i);
            return r;
        }
        // Un auto nuevo en la biblioteca, todavía sin copiar
        public static AutoCopiado Crear(string nombre, string marca, string modelo, string anio)
        {
            var a = new AutoCopiado { Marca = marca ?? "", Modelo = modelo ?? "", Anio = anio ?? "" }; a.Familia = ModulosDb.Familia(a.Marca); a.Nombre = string.IsNullOrEmpty(nombre) ? "" : nombre.Trim();
            a.Carpeta = Libre(a.Nombre.Length > 0 ? a.Nombre : a.Titulo, ""); a.Guardar(); return a;
        }
        // Lo que se sabe del auto después de revisarlo
        public static void Poner(AutoCopiado a, Revision rv, bool esCan)
        {
            if (rv.Auto.Reconocido) { a.Marca = rv.Auto.Marca; a.Modelo = rv.Auto.Modelo; if (rv.Auto.Anio.Length > 0) a.Anio = rv.Auto.Anio; if (rv.Auto.Motor.Length > 0) a.Motor = rv.Auto.Motor; }
            else if (a.Marca.Length == 0) { a.Marca = rv.Marca; a.Anio = rv.AnioModelo; }
            if (rv.Usa.Length > 0) a.Usa = rv.Usa; string f = ModulosDb.FamiliaDe(rv.Auto, rv.Marca); if (f.Length > 0) a.Familia = f; a.Linea = esCan ? "can" : "vieja"; a.Prueba |= rv.EsSimulado;
            if (rv.Vin.Length == 17) { a.Chasis = rv.Vin.Substring(0, 10); if (!rv.Vin.EndsWith("0000000", StringComparison.Ordinal)) a.Huella = HuellaDe(rv.Vin); }
            if (rv.Auto.Forma.Length > 0) a.Forma = rv.Auto.Forma; if (rv.Auto.AnioImagen > 0) a.AnioFoto = rv.Auto.AnioImagen.ToString(Inv);
        }

        // Al abrir la copia, la app puede saber más que el día que se hizo: el motor, el año o el chasis. Se corrige solo lo que dice el auto, y nada más que si sigue siendo el mismo modelo.
        // Un C3 quedó copiado como 1.4 porque así se lo eligió, y su computadora dice que es el 1.6. Verdadero: cambió algo
        public static bool Corregir(AutoCopiado a, Revision rv)
        {
            if (a == null || rv == null || a.Prueba || !rv.Auto.Reconocido || rv.Auto.Marca != a.Marca || rv.Auto.Modelo != a.Modelo || !Directory.Exists(a.Carpeta)) return false; bool algo = false;
            if (rv.Auto.MotorComo.Length > 0 && rv.Auto.Motor.Length > 0 && rv.Auto.Motor != a.Motor) { a.Motor = rv.Auto.Motor; algo = true; }
            if (rv.Vin.Length == 17 && !rv.VinEscrito && !rv.VinDudoso)
            {
                if (a.Chasis.Length == 0) { a.Chasis = rv.Vin.Substring(0, 10); algo = true; }
                if (a.Anio.Length == 0 && rv.AnioModelo.Length > 0 && rv.Vin.StartsWith(a.Chasis, StringComparison.Ordinal)) { a.Anio = rv.AnioModelo; algo = true; }
            }
            if (algo) try { a.Guardar(); EscribirResumen(a); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            return algo;
        }

        // Para saber si es el mismo auto sin guardar su chasis: una cuenta con una clave que queda solo en esta compu. Sola no dice nada de nadie
        public static string ArchivoClave = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "McKayCarScan", "huella.key");
        internal static string HuellaDe(string vin)
        {
            try
            {
                byte[] k; if (File.Exists(ArchivoClave)) k = Convert.FromBase64String(File.ReadAllText(ArchivoClave).Trim());
                else { k = new byte[32]; using (var g = System.Security.Cryptography.RandomNumberGenerator.Create()) g.GetBytes(k); Directory.CreateDirectory(Path.GetDirectoryName(ArchivoClave)); File.WriteAllText(ArchivoClave, Convert.ToBase64String(k)); }
                return HuellaCon(k, vin);
            }
            catch (Exception) { return ""; }
        }

        internal static string HuellaCon(byte[] clave, string vin) { using (var h = new System.Security.Cryptography.HMACSHA256(clave)) return BitConverter.ToString(h.ComputeHash(Encoding.ASCII.GetBytes(vin)), 0, 8).Replace("-", ""); }

        // Cuáles de los guardados pueden ser este auto. seguro: el chasis dice que es ese
        public static List<AutoCopiado> Parecidos(Revision rv, out bool seguro)
        {
            seguro = false; var r = new List<AutoCopiado>(); string h = rv.Vin.Length == 17 && !rv.Vin.EndsWith("0000000", StringComparison.Ordinal) ? HuellaDe(rv.Vin) : "", v = rv.Vin.Length == 17 ? rv.Vin.Substring(0, 10) : "";
            foreach (var a in Todos())
            {
                if (a.Prueba != rv.EsSimulado && a.Copias.Count > 0) continue;
                if (h.Length > 0 && a.Huella == h) { seguro = true; return new List<AutoCopiado> { a }; }
                if ((h.Length > 0 && a.Huella.Length > 0) || (v.Length > 0 && a.Chasis.Length > 0 && a.Chasis != v)) continue;      // dieron chasis distintos: es otro
                if (rv.Auto.Reconocido && a.Marca == rv.Auto.Marca && a.Modelo == rv.Auto.Modelo) r.Add(a);
            }
            return r;
        }

        // La copia de ese auto del Historial. Es la suya si coincide el chasis, si tienen el mismo programa en el motor y son del mismo día, o si lo dijo la persona.
        // «duda»: se llama igual y nada la contradice, pero puede ser otro del mismo modelo. Se pregunta: antes alcanzaba con el nombre, y a otro Palio 2017 le abría esta copia
        public static AutoCopiado DelHistorial(AutoHistorial h, List<AutoCopiado> todas, out AutoCopiado duda)
        {
            duda = null; var r = new List<AutoCopiado>();
            foreach (var a in todas ?? Todos())
            {
                if (a.ParaUsar == null || a.Prueba && !Historial.IncluirVirtuales) continue;
                int dijo = HistorialPorAuto.DijoCopia(h, a.Id); if (dijo > 0) return a; if (dijo < 0) continue;
                bool es = false, otro = false, nombre = false; string programa = null;
                foreach (var e in h.Veces)
                {
                    string v = (e.Vin ?? "").Length == 17 && !e.Vin.EndsWith("0000000", StringComparison.Ordinal) ? HuellaDe(e.Vin) : "";
                    if (v.Length > 0 && a.Huella.Length > 0) { if (v == a.Huella) es = true; else otro = true; continue; }
                    if (a.Chasis.Length > 0 && (e.Vin ?? "").Length == 17 && e.Vin.Substring(0, 10) != a.Chasis) { otro = true; continue; }
                    if (SeLlama(a, e.Modelo)) nombre = true;
                    if (es || !a.Copias.Exists(delegate(CopiaAuto x) { return x.Fecha.Date == e.Fecha.Date; })) continue;
                    if (programa == null) programa = ProgramaDe(a); if (programa.Length > 0 && programa == HistorialPorAuto.Programa(e)) es = true;
                }
                if (otro) continue; if (es) return a; if (nombre) r.Add(a);
            }
            if (r.Count == 1) duda = r[0]; return null;
        }
        static bool SeLlama(AutoCopiado a, string titulo)
        {
            if (a.Modelo.Length == 0 || string.IsNullOrEmpty(titulo)) return false; string t = a.Marca + " " + a.Modelo;
            return titulo == t || titulo == t + " " + a.Anio || (a.Anio.Length == 0 && titulo.StartsWith(t + " ", StringComparison.OrdinalIgnoreCase) && titulo.Length == t.Length + 5);
        }
        static string ProgramaDe(AutoCopiado a)
        {
            foreach (var c in a.Copias) foreach (var g in c.Cintas) foreach (var x in g.Todo) if (x.Pedido == "0904" && x.Caso == Caso.Contesto) { string p = ""; foreach (byte b in x.Dato) if (b > 32 && b < 127) p += (char)b; if (p.Length > 0) return p; }
            return "";
        }

        public static string Renombrar(AutoCopiado a, string nombre)
        {
            nombre = (nombre ?? "").Trim(); if (nombre.Length > 60) nombre = nombre.Substring(0, 60); a.Nombre = nombre; a.Guardar();
            string ya = Libre(nombre.Length > 0 ? nombre : a.Titulo, a.Carpeta); if (string.Equals(ya, a.Carpeta, StringComparison.OrdinalIgnoreCase)) return a.Id;
            try { Directory.Move(a.Carpeta, ya); a.Carpeta = ya; } catch (IOException) { } catch (UnauthorizedAccessException) { }      // con la carpeta abierta no se puede: queda el nombre igual
            return a.Id;
        }
        // Solo borra autos que están en la carpeta, y nada más que lo que hizo la app
        public static bool Borrar(string id)
        {
            var a = Buscar(id); if (a == null) return false; Directory.Delete(a.Carpeta, true); return true;
        }

        // ---- Cuánto se copió -------------------------------------------------------------------------------------------------
        public static int Entero(double p) { return p >= 99.95 ? 100 : (int)Math.Min(99, Math.Round(p)); }      // 100 es todo: con una sola que falte, 99
        public static List<CompuCopiada> Contar(string familia, string linea, Dictionary<string, Intercambio> ya, out double porcentaje, string chasis = "")
        {
            var r = new List<CompuCopiada>(); var plan = PlanCopia.Para(familia, linea.Length > 0 ? linea : "can", ya, chasis);
            foreach (var p in plan)
            {
                var c = r.Find(delegate(CompuCopiada x) { return x.Tipo == p.Tipo; }); int total = 0, copiadas = 0, calladas = 0, datos = 0;
                foreach (var q in p.Pedidos)
                {
                    total++; Intercambio x; if (p.Contesta.Length == 0 && !p.Norma) continue; if (!ya.TryGetValue(p.Contesta + "|" + q, out x)) continue;
                    if (x.Copiada) copiadas++; else calladas++; if (x.Caso == Caso.Contesto) datos++;
                }
                // Se le habló de todas las formas y por ese número no hay nadie: si la misma contesta por otro lado, ese no cuenta
                Intercambio sal; bool nadie = copiadas == 0 && !p.Norma && p.AQuien.EndsWith(" sola", StringComparison.Ordinal) && (ya.TryGetValue(p.Contesta + "|81", out sal) || ya.TryGetValue(p.Contesta + "|1081", out sal) || ya.TryGetValue(p.Contesta + "|saludo", out sal)) && sal.Caso != Caso.Contesto;
                if (nadie && c != null && c.Copiadas > 0) continue;
                bool habla = false; if (copiadas == 0 && p.Contesta.Length > 0 && !p.Norma) foreach (var o in ya.Values) habla |= o.Contesta == p.Contesta && (o.Caso == Caso.Contesto || o.Caso == Caso.DijoQueNo);
                int otras = 0; if (copiadas == 0 && p.Contesta.Length > 0 && !p.Norma) foreach (var o in ya.Values) if (o.Contesta == p.Contesta && !o.Copiada && !p.Pedidos.Contains(o.Pedido)) otras++;
                bool otraPuerta = c != null && !p.Norma && !(c.Contesta == "" || c.Contesta == "norma");      // la misma computadora puede estar en dos números, según el auto: vale el que contestó
                if (c == null) { c = new CompuCopiada { Tipo = p.Tipo, Cuenta = !p.Puede, Contesta = p.Norma ? "norma" : p.Contesta, Detalle = p.PorQueNo }; r.Add(c); }
                else if (otraPuerta) { if (copiadas <= c.Copiadas) continue; c.Total = c.Copiadas = c.Calladas = c.Datos = 0; c.Contesta = p.Contesta; }
                c.Habla |= habla;
                c.Total += total; c.Copiadas += copiadas; c.Calladas += calladas; c.Datos += datos; c.Otras += otras;
                if (p.AQuien.Length == 0) c.Estado = "nollega";
            }
            double suma = 0; int cuentan = 0;
            foreach (var c in r)
            {
                if (c.Estado != "nollega") c.Estado = c.Copiadas == 0 ? c.Habla ? "parte" : c.Calladas + c.Otras > 0 ? "callada" : "sinpreguntar" : c.Porcentaje >= 97 ? "copiada" : "parte";
                if (c.Estado != "nollega" || c.Copiadas > 0) c.Detalle = Explicar(c);
                Ficha(c, familia, ya); if (c.Copiadas > 0 || c.Habla) c.Cuenta = true; else if (!c.Cuenta) c.Detalle += (c.Detalle.Length > 0 ? " " : "") + "Puede que este auto no la tenga: no se cuenta.";
                // Los de caja manual no tienen esta computadora: que no conteste es lo normal, y no falta nada
                if (c.Tipo == "caja" && c.Estado == "callada" && !c.Cuenta) { c.Estado = "sincompu"; c.Calladas = 0; c.Detalle = "No contestó. Los autos de caja manual no tienen esta computadora. No se cuenta."; }
                if (c.Cuenta) { cuentan++; suma += c.Porcentaje; }
            }
            porcentaje = cuentan == 0 ? 0 : suma / cuentan; return r;
        }
        static string Preguntas(int n) { return n == 1 ? "1 pregunta" : n.ToString("N0", Es) + " preguntas"; }
        static string Explicar(CompuCopiada c)
        {
            if (c.Estado == "sinpreguntar") return "Todavía no se le preguntó nada."; if (c.Copiadas == 0 && c.Habla) return "Contestó al revisar el auto, pero falta hacerle las preguntas de la copia.";
            if (c.Estado == "callada") return "Se le hicieron " + Preguntas(c.Calladas + c.Otras) + " y no contestó." + (c.SinPreguntar > 0 ? " Falta" + (c.SinPreguntar == 1 ? " otra" : "n otras " + c.SinPreguntar) + " por probar." : "");
            var l = new List<string>(); if (c.Calladas > 0) l.Add(c.Calladas == 1 ? "1 quedó sin contestar" : c.Calladas + " quedaron sin contestar"); if (c.SinPreguntar > 0) l.Add(c.SinPreguntar == 1 ? "1 no se preguntó" : c.SinPreguntar + " no se preguntaron");
            // Lo que vale son los datos: a la mayoría de las preguntas dice que eso no lo tiene
            return (c.Datos == 1 ? "Dio 1 dato" : "Dio " + c.Datos.ToString("N0", Es) + " datos") + ", en " + Preguntas(c.Copiadas) + (c.Copiadas < c.Total ? " de " + c.Total.ToString("N0", Es) : "") + (l.Count > 0 ? ". " + char.ToUpper(string.Join(" y ", l.ToArray())[0]) + string.Join(" y ", l.ToArray()).Substring(1) : "") + ".";
        }

        // Lo que la computadora dice de sí misma
        static void Ficha(CompuCopiada c, string familia, Dictionary<string, Intercambio> ya)
        {
            foreach (var x in ya.Values)
            {
                if (x.Caso != Caso.Contesto || !EsDe(x, c)) continue; byte[] d = x.Dato; string t = Letras(d); DateTime f;
                if ((x.Pedido == "1A99" || x.Pedido == "22F199" || x.Pedido == "22F18B") && Dia(d, out f) && (c.Fecha == null || x.Pedido != "22F18B")) c.Fecha = f;
                if (c.Fecha == null && FechaPsa(x, out f)) { c.Fecha = f; c.FechaAProbar = true; c.OtraFecha = Directa(d, f); }
                if ((x.Pedido == "1A91" || x.Pedido == "1A87" || x.Pedido == "22F187") && t.Length >= 5 && c.Pieza.Length == 0) c.Pieza = t;
                if ((x.Pedido == "1A94" || x.Pedido == "22F195" || x.Pedido == "22F189") && t.Length >= 3 && c.Programa.Length == 0) c.Programa = t;
                var l = CodigosDe(x); if (l == null) continue; foreach (var k in l) if (!c.Codigos.Contains(k)) c.Codigos.Add(k); c.Errores = c.Codigos.Count;
            }
        }
        // Peugeot y Citroën, en 21FE: día, mes y año en los lugares 7 a 9, en hexadecimal. En los frenos y la dirección de un 208 coincide con la de 2182, que viene escrita de otra forma
        internal static bool FechaPsa(Intercambio x, out DateTime f)
        {
            f = DateTime.MinValue; byte[] d = x.Dato; if (x.Pedido != "21FE" || d.Length < 9 || (x.Contesta != "688" && x.Contesta != "68D" && x.Contesta != "695" && x.Contesta != "689")) return false;
            int di = d[6], m = d[7], a = 2000 + d[8]; if (di < 1 || m < 1 || m > 12 || a < 2005 || a > DateTime.Now.Year || di > DateTime.DaysInMonth(a, m)) return false; f = new DateTime(a, m, di); return f <= DateTime.Now;
        }
        // Los mismos tres bytes, leídos tal como se escriben. En la dirección de un C3 una forma daba seis años después y la otra, a los pocos días de los frenos
        static DateTime? Directa(byte[] d, DateTime f) { DateTime o; return DateTime.TryParseExact(d[6].ToString("X2") + d[7].ToString("X2") + "20" + d[8].ToString("X2"), "ddMMyyyy", Inv, DateTimeStyles.None, out o) && o.Year >= 2005 && o <= DateTime.Now && o != f ? (DateTime?)o : null; }
        static bool EsDe(Intercambio x, CompuCopiada c) { return c.Tipo == "motor" ? x.Contesta == "7E8" || x.Contesta == "10" || x.Contesta == "688" || x.Contesta == "18DAF110" : c.Contesta.Length > 0 && x.Contesta == c.Contesta; }
        // Los errores que hay en una respuesta de errores. null: no es de errores
        // Con 1902FF, un Ford contesta todos los códigos que conoce: los que no fallaron no son una falla (ver LectorModulos.DeLaLista)
        internal static List<string> CodigosDe(Intercambio x)
        {
            byte[] d = x.Datos; string p = x.Pedido; int desde, paso; if (p == "03" || p == "07" || p == "0A") { desde = x.Linea == "K" || x.Linea == "J1850" ? 1 : 2; paso = 2; } else if (p == "1800FF00" || p == "17FF00") { desde = 2; paso = 3; } else if (p == "1902FF") { desde = 3; paso = 4; } else return null;
            var r = new List<string>(); for (int i = desde; i + paso <= d.Length; i += paso) if ((d[i] != 0 || d[i + 1] != 0) && (paso != 4 || (d[i + 3] & 0x0D) != 0)) { string k = Pids.Dtc(d[i], d[i + 1]); if (!r.Contains(k)) r.Add(k); } return r;
        }
        // 20 16 04 05, o 16 04 05
        static bool Dia(byte[] d, out DateTime f)
        {
            if (LectorModulos.FechaBcd(d, out f)) return true; if (d.Length != 3) return false;
            return DateTime.TryParseExact("20" + BitConverter.ToString(d).Replace("-", ""), "yyyyMMdd", Inv, DateTimeStyles.None, out f) && f.Year >= 2000 && f <= DateTime.Now.AddDays(2);
        }
        public static string Letras(byte[] d)
        {
            var s = new StringBuilder(); foreach (byte b in d) { if (b == 0 || b == 0xFF) { if (s.Length > 0 && s[s.Length - 1] != ' ') s.Append(' '); continue; } if (b < 0x20 || b > 0x7E) return ""; s.Append((char)b); }
            return s.ToString().Trim();
        }

        // ¿Son todas de la misma época? Una mucho más nueva puede ser una pieza cambiada, o que la hayan reprogramado en un taller: no prueba nada, pero es para preguntar
        public const int DiasJuntas = 365;
        public static void MirarFechas(List<CompuCopiada> l, out string texto, out string nivel)
        {
            var con = l.FindAll(delegate(CompuCopiada c) { return c.Fecha != null; }); nivel = "info"; con.Sort(delegate(CompuCopiada a, CompuCopiada b) { return a.Fecha.Value.CompareTo(b.Fecha.Value); });
            // Si una se puede leer de dos formas, vale la que coincide con las otras: con la duda no se acusa a nadie
            string dudosa = "";
            foreach (var c in con)
            {
                if (c.OtraFecha == null || con.Count < 2) continue; Func<DateTime, double> lejos = delegate(DateTime x) { double m = double.MaxValue; foreach (var o in con) if (o != c) m = Math.Min(m, Math.Abs((o.Fecha.Value - x).TotalDays)); return m; };
                if (lejos(c.Fecha.Value) <= DiasJuntas || lejos(c.OtraFecha.Value) >= lejos(c.Fecha.Value)) continue; var era = c.Fecha.Value; c.Fecha = c.OtraFecha; c.OtraFecha = era;
                dudosa += (" La de " + Kilometros.Articulo(c.Tipo)).Replace("de el ", "del ") + " se puede leer de dos formas (también daría " + era.ToString("dd/MM/yyyy", Inv) + "): se tomó la que coincide con las demás.";
            }
            con.Sort(delegate(CompuCopiada a, CompuCopiada b) { return a.Fecha.Value.CompareTo(b.Fecha.Value); });
            if (con.Count == 0) { texto = "Ninguna computadora dijo su fecha."; return; }
            if (con.Count == 1) { texto = "Solo " + Kilometros.Articulo(con[0].Tipo) + " dijo su fecha: " + con[0].Fecha.Value.ToString("dd/MM/yyyy", Inv) + ". No hay con qué compararla." + AProbar(con); return; }
            var p = con[0]; var u = con[con.Count - 1]; var partes = new List<string>(); foreach (var c in con) partes.Add(c.Nombre.ToLower(Es).Replace("(abs)", "(ABS)") + " " + c.Fecha.Value.ToString("dd/MM/yyyy", Inv)); string cuales = string.Join(", ", partes.ToArray());
            if ((u.Fecha.Value - p.Fecha.Value).TotalDays <= DiasJuntas) { nivel = dudosa.Length > 0 ? "info" : "ok"; texto = "Las fechas de las computadoras coinciden entre sí: " + cuales + "." + (dudosa.Length > 0 ? dudosa : " No hay señal de que hayan cambiado una.") + AProbar(con); return; }
            nivel = "atencion"; var raras = con.FindAll(delegate(CompuCopiada c) { return (c.Fecha.Value - p.Fecha.Value).TotalDays > DiasJuntas; });
            texto = (raras.Count == 1 ? ("La fecha de " + Kilometros.Articulo(raras[0].Tipo)).Replace("de el ", "del ") + " es de mucho después que la primera" : "Hay fechas muy separadas") + ": " + cuales + ". Puede ser una pieza cambiada, o que la hayan reprogramado en un taller. Preguntá qué se le hizo." + AProbar(con);
        }
        static string AProbar(List<CompuCopiada> l) { return l.Exists(delegate(CompuCopiada c) { return c.FechaAProbar; }) ? " Falta confirmarlo: en los Peugeot y Citroën estas fechas se vieron nada más que en dos autos." : ""; }

        // ---- Comparar dos copias del mismo auto ----------------------------------------------------------------------------------
        // Los datos que cambian todo el tiempo (01) y los resultados de los autochequeos (06) no se comparan: no dicen nada
        internal static bool Quieta(Intercambio p) { return p.Caso == Caso.Contesto && p.Pedido.Length >= 4 && !p.Pedido.StartsWith("01", StringComparison.Ordinal) && !p.Pedido.StartsWith("02", StringComparison.Ordinal) && !p.Pedido.StartsWith("06", StringComparison.Ordinal) && p.Pedido != "1081" && p.Pedido != "saludo"; }
        public static Comparacion Comparar(CopiaAuto a, CopiaAuto b)
        {
            if (a.Fecha > b.Fecha) { var t = a; a = b; b = t; } var r = new Comparacion { A = a, B = b }; if (!double.IsNaN(a.KmNumero) && !double.IsNaN(b.KmNumero)) r.Anduvo = b.KmNumero - a.KmNumero;
            var x = PlanCopia.Mejores(a.Cintas); var y = PlanCopia.Mejores(b.Cintas);
            foreach (var k in x)
            {
                Intercambio p = k.Value, q; if (!Quieta(p) || !y.TryGetValue(k.Key, out q) || q.Caso != Caso.Contesto || !PlanCopia.MismoMomento(p, q)) continue;
                r.Repetidas++; if (p.Hexa == q.Hexa) { r.Iguales++; continue; }
                var c = new CambioCopia { Compu = NombreDe(p.Contesta), Pregunta = p.Pedido, Antes = Elm.Sub(p.Datos, p.Pedido.Length / 2, 24).Length == 0 ? "" : BitConverter.ToString(p.Dato).Replace("-", " "), Despues = BitConverter.ToString(q.Dato).Replace("-", " ") };
                double sube = Sube(p.Dato, q.Dato, r.Anduvo); bool son = p.Contesta == "7C3:F1" && p.Pedido == "2121"; if (!double.IsNaN(sube)) { c.ComoLosKm = true; r.TableroIgual |= son; c.Que = son ? "Son los km del tablero: subieron " + sube.ToString("0.#", Es) + "." : "Subió " + sube.ToString("0.#", Es) + ", igual que los km del tablero. Pueden ser km guardados: a probar."; }
                else if (Baja(p.Dato, q.Dato, r.Anduvo)) c.Que = "Bajó " + r.Anduvo.ToString("0", Es) + ", lo mismo que anduvo el auto. Puede ser lo que falta para el service: a probar.";
                r.Cambios.Add(c);
            }
            r.Cambios.Sort(delegate(CambioCopia p, CambioCopia q) { int c = q.ComoLosKm.CompareTo(p.ComoLosKm); return c != 0 ? c : string.CompareOrdinal(p.Compu + p.Pregunta, q.Compu + q.Pregunta); });
            return r;
        }
        // Un número de dos bytes que bajó justo lo que anduvo. Con pocos km sería casualidad
        static bool Baja(byte[] a, byte[] b, double anduvo) { return anduvo >= 15 && a.Length == 2 && b.Length == 2 && ((a[0] * 256 + a[1]) - (b[0] * 256 + b[1]) + 65536) % 65536 == (int)anduvo; }
        // Un número de 3 o 4 bytes que subió lo mismo que anduvo el auto. Con menos de 5 km sería casualidad
        static double Sube(byte[] a, byte[] b, double anduvo)
        {
            if (!(anduvo >= 5) || a.Length != b.Length) return double.NaN;
            for (int n = 4; n >= 3; n--) for (int i = 0; i + n <= a.Length; i++)
            {
                double x = 0, y = 0; for (int k = 0; k < n; k++) { x = x * 256 + a[i + k]; y = y * 256 + b[i + k]; } if (x == 0 || y <= x) continue;
                foreach (double por in new double[] { 1, 10 }) if (Math.Abs((y - x) / por - anduvo) <= (por == 1 ? 1 : 1.2)) return (y - x) / por;
            }
            return double.NaN;
        }

        public static string NombreDe(string contesta, string familia = "")
        {
            if (contesta == "7E8" || contesta == "10" || contesta == "688" || contesta == "18DAF110") return "Motor"; if (contesta == "7E9" || contesta == "18" || contesta == "689") return "Caja";
            foreach (var d in ModulosDb.Linea50) if (d.Contesta == contesta) return ModulosDb.Nombre(d.Tipo);
            var m = ModulosDb.Mejor(delegate(DireccionModulo d) { return d.Contesta == contesta; }, familia); return m == null ? contesta : ModulosDb.Nombre(m.Tipo);
        }

        // ---- La planilla con cada dato: qué se preguntó, qué contestó y de dónde sale -----------------------------------------------
        // Pistas que se ven solas. Son pistas: si no se comprueba con el auto, no se da por cierto
        // Lo que ya se entendió en el Palio, comparándolo con la norma o con lo que anduvo. Sin decir de más: lo que falta confirmar dice «a probar»
        static readonly Dictionary<string, string> Sabidos = new Dictionary<string, string> { { "10|2130", "vueltas del motor, por 4 (a probar)" }, { "10|2131", "presión del múltiple, en mbar" }, { "10|2132", "temperatura del aire, más 40" }, { "10|2133", "temperatura del motor, más 40" }, { "7C3:F1|2139", "baja igual que los km: puede ser lo que falta para el service (a probar)" } };
        static string Pista(Intercambio x, double km, Dictionary<string, List<string>> iguales)
        {
            var l = new List<string>(); byte[] d = x.Dato; string t = Letras(d); DateTime f; if (t.Length >= 4) l.Add("texto «" + t + "»"); if (Dia(d, out f) && x.Pedido.Substring(0, 2) != "01") l.Add("puede ser una fecha: " + f.ToString("dd/MM/yyyy", Inv));
            string sabe; if (Sabidos.TryGetValue(x.Contesta + "|" + x.Pedido, out sabe) && d.Length == 2) l.Add(sabe);
            if (km >= 1000 && d.Length <= 64) { var k = BuscaKm.En(d, 0, km); if (k.Count > 0) l.Add(k[0]); }
            List<string> o; if (d.Length >= 3 && !Vacio(d) && iguales.TryGetValue(BitConverter.ToString(d), out o) && o.Count > 1) { var otras = o.FindAll(delegate(string s) { return s != NombreDe(x.Contesta) + " " + x.Pedido; }); if (otras.Count > 0 && otras.Count <= 4) l.Add("es igual a: " + string.Join(", ", otras.ToArray())); }
            if (x.Tapado) return "contestó: la app lo tapó, para no guardar el chasis"; if (Vacio(d) && d.Length > 0) l.Add("vacío"); return string.Join(" · ", l.ToArray());
        }
        static bool Vacio(byte[] d) { foreach (byte b in d) if (b != d[0]) return false; return d.Length == 0 || d[0] == 0 || d[0] == 0xFF || d[0] == 0x20; }

        // Los números de serie no van en lo que se comparte
        static readonly string[] Series = { "22F18C", "1A8C", "22F18D" }, SeriesDe = { "7C0:F1|2128", "688|2182", "688|219A", "68D|2182", "695|2182", "689|2182" };
        public static bool EsSerie(Intercambio x) { return Array.IndexOf(Series, x.Pedido) >= 0 || Array.IndexOf(SeriesDe, x.Contesta + "|" + x.Pedido) >= 0; }

        // Los valores distintos que dio con el motor en marcha, en el orden en que salieron
        static string EnMarcha(List<string> l) { return string.Join(" · ", l.GetRange(0, Math.Min(6, l.Count)).ToArray()) + (l.Count > 6 ? " · y " + (l.Count - 6) + " más" : ""); }

        public static string Planilla(CopiaAuto c, bool sinSeries)
        {
            var veces = new Dictionary<string, int>(); var valores = new Dictionary<string, HashSet<string>>(); var andando = new Dictionary<string, List<string>>();
            var charlas = c.Charlas; var todas = c.Cintas; todas.AddRange(charlas); var alCopiar = new HashSet<string>();
            foreach (var g in todas) foreach (var x in g.Todo) { if (!x.DeCharla && x.Copiada && !charlas.Contains(g)) alCopiar.Add(x.Clave); int n; veces.TryGetValue(x.Clave, out n); veces[x.Clave] = n + 1; HashSet<string> h; if (!valores.TryGetValue(x.Clave, out h)) valores[x.Clave] = h = new HashSet<string>(); if (x.Caso != Caso.Contesto) continue; h.Add(x.Hexa); if (!x.EnMarcha) continue; List<string> m; if (!andando.TryGetValue(x.Clave, out m)) andando[x.Clave] = m = new List<string>(); if (!m.Contains(x.Hexa)) m.Add(x.Hexa); }
            var l = new List<Intercambio>(PlanCopia.ConCharlas(PlanCopia.Mejores(c.Cintas), charlas).Values); l.Sort(delegate(Intercambio a, Intercambio b) { int k = string.CompareOrdinal(NombreDe(a.Contesta), NombreDe(b.Contesta)); if (k == 0) k = string.CompareOrdinal(a.Contesta, b.Contesta); return k != 0 ? k : string.CompareOrdinal(a.Pedido, b.Pedido); });
            var iguales = new Dictionary<string, List<string>>(); foreach (var x in l) if (x.Caso == Caso.Contesto && x.Dato.Length >= 3) { string k = BitConverter.ToString(x.Dato); List<string> o; if (!iguales.TryGetValue(k, out o)) iguales[k] = o = new List<string>(); o.Add(NombreDe(x.Contesta) + " " + x.Pedido); }
            var s = new StringBuilder("computadora\tcontesta\tlinea\tpregunta\tcomo\tdato\tveces\tvalores_distintos\tmotor\thora\tarchivo\trenglon\ten_marcha\tpista\tde_donde\r\n"); double km = c.KmNumero;
            foreach (var x in l)
            {
                bool otroDia = x.Archivo.IndexOf("\\charla", StringComparison.Ordinal) >= 0, serie = sinSeries && EsSerie(x); if (x.Pedido == "saludo" && x.Caso != Caso.Contesto && NombreDe(x.Contesta) == x.Contesta) continue;
                s.Append(NombreDe(x.Contesta)).Append('\t').Append(x.Contesta).Append('\t').Append(x.Linea).Append('\t').Append(x.Pedido).Append('\t').Append(Intercambio.Nombre(x.Caso, x.Despierta)).Append(x.Motivo > 0 ? " (" + x.Motivo.ToString("X2") + ")" : "").Append('\t').Append(serie ? "(número de serie: no va)" : x.Caso == Caso.Contesto ? x.Hexa : "")
                    .Append('\t').Append(veces[x.Clave]).Append('\t').Append(serie ? 0 : valores[x.Clave].Count).Append('\t').Append(x.Motor).Append('\t').Append(x.Hora == DateTime.MinValue ? "" : x.Hora.ToString("yyyy-MM-dd HH:mm:ss", Inv)).Append('\t').Append(x.Archivo).Append('\t').Append(x.Renglon).Append('\t').Append(serie || !andando.ContainsKey(x.Clave) ? "" : EnMarcha(andando[x.Clave])).Append('\t').Append(serie || x.Caso != Caso.Contesto ? "" : Pista(x, otroDia ? double.NaN : km, iguales).Replace('\t', ' ')).Append('\t').Append(otroDia ? "charla con Claude, en otra fecha" : alCopiar.Contains(x.Clave) || !x.DeCharla ? "copia" : "charla con Claude").Append("\r\n");
            }
            return s.ToString();
        }

        // Lo que se ve al abrir la carpeta: qué hay y cuánto se copió
        public static void EscribirResumen(AutoCopiado a)
        {
            var s = new StringBuilder(); s.Append("McKay CarScan · auto virtual\r\n").Append(a.Nombre.Length > 0 ? a.Nombre + " · " : "").Append(a.Titulo).Append("\r\n"); if (a.Prueba) s.Append("AUTO INVENTADO, para probar la app.\r\n");
            s.Append("\r\nCopiado: ").Append(a.PorcentajeTexto).Append(". Cada computadora del auto vale lo mismo, y las que no se llega cuentan como cero.\r\n");
            foreach (var c in a.Compus) s.Append("- ").Append(c.Nombre).Append(": ").Append(c.Titulo).Append(c.Copiadas > 0 ? ", " + Entero(c.Porcentaje) + " %" : "").Append(". ").Append(c.Detalle).Append("\r\n");
            s.Append("\r\n").Append(a.FechasTexto).Append("\r\n\r\nLo que no se copió:\r\n"); if (a.Pendientes.Count == 0) s.Append("- Nada de lo que la app sabe pedirle.\r\n"); foreach (var p in a.Pendientes) s.Append("- ").Append(p).Append("\r\n");
            s.Append("\r\nCada copia está en su carpeta: la lectura entera, el acta (cómo estaba el auto) y datos.tsv, con cada pregunta, qué contestó, si fue al copiarlo o charlando con Claude, y en qué renglón de la lectura está. Lo que no está ahí no se preguntó: no se sabe.\r\n");
            File.WriteAllText(Path.Combine(a.Carpeta, "LEEME.txt"), s.ToString(), Utf);
            foreach (var c in a.Copias) { string f = Path.Combine(c.Carpeta, "datos.tsv"); if (c.Lecturas.Count > 0) File.WriteAllText(f, Planilla(c, false), Utf); }
        }

        // ---- Para que lo estudie Claude: un archivo sin el chasis, sin números de serie y sin el nombre que le puso la persona ------------------
        public static string Lleva(AutoCopiado a)
        {
            int n = 0; foreach (var c in a.Copias) n += c.Lecturas.Count + c.ArchivosDeCharla.Count;
            return "Lleva: qué auto es, " + (a.Copias.Count == 1 ? "su copia" : "sus " + a.Copias.Count + " copias") + " (" + (n == 1 ? "1 lectura" : n + " lecturas") + "), los km que anotaste, las fallas y cada dato con su hora.\nNo lleva: el final del chasis, los números de serie que la app conoce, la patente, el nombre que le pusiste ni datos de las llaves.";
        }
        public static string ArmarParaClaude(AutoCopiado a)
        {
            if (a.Copias.Count == 0) throw new Exception("Este auto todavía no tiene ninguna copia.");
            string ruta = Path.Combine(Path.GetDirectoryName(Carpeta), "Para Claude - " + Limpio(a.Titulo) + " " + DateTime.Now.ToString("yyyy-MM-dd", Inv) + ".zip"), prov = ruta + ".tmp";
            using (var fs = new FileStream(prov, FileMode.Create)) using (var z = new ZipArchive(fs, ZipArchiveMode.Create))
            {
                var s = new StringBuilder("McKay CarScan · copia de un auto para estudiar\r\n\r\nauto: " + a.Titulo + "\r\nmotor: " + a.Motor + "\r\nusa: " + a.Usa + "\r\nfamilia: " + a.Familia + "\r\nlínea: " + a.Linea + "\r\ninventado: " + (a.Prueba ? "sí" : "no") + "\r\ncopiado: " + a.PorcentajeTexto + "\r\n\r\n");
                foreach (var c in a.Compus) s.Append("- ").Append(c.Nombre).Append(": ").Append(c.Titulo).Append(". ").Append(c.Detalle).Append("\r\n");
                s.Append("\r\n").Append(a.FechasTexto).Append("\r\n\r\nLo que no se copió:\r\n"); if (a.Pendientes.Count == 0) s.Append("- Nada de lo que la app sabe pedirle.\r\n"); foreach (var p in a.Pendientes) s.Append("- ").Append(p).Append("\r\n");
                s.Append("\r\nLo que no está en datos.tsv no se preguntó: no se sabe qué contestaría. Lo que se encuentre se prueba con el auto antes de darlo por cierto.\r\n«motor» dice cómo estaba cuando dio ese dato. En «en_marcha» están los valores que la misma pregunta dio con el motor prendido: lo que cambia de uno a otro es lo que se está midiendo. «de_donde» dice si salió al copiarlo o charlando con Claude.\r\nPara dejar preguntas para otro auto igual: un archivo «para probar.txt» en la carpeta del auto, escrito como dice puente-leeme.txt. Solo lectura.\r\n");
                Meter(z, "LEEME.txt", s.ToString());
                foreach (var c in a.Copias)
                {
                    string b = c.Nombre + "/"; if (File.Exists(c.Acta)) { var t = new StringBuilder(); foreach (var l in File.ReadAllLines(c.Acta, Encoding.UTF8)) if (!l.StartsWith("nota:", StringComparison.Ordinal)) t.Append(l).Append("\r\n"); Meter(z, b + "acta.txt", t.ToString()); }
                    Meter(z, b + "datos.tsv", Planilla(c, true)); foreach (var f in c.Lecturas) Meter(z, b + Path.GetFileName(f), SinSeries(f)); foreach (var f in c.ArchivosDeCharla) Meter(z, b + Path.GetFileName(f), SinSeries(f));
                }
            }
            if (File.Exists(ruta)) File.Delete(ruta); File.Move(prov, ruta); return ruta;
        }
        static void Meter(ZipArchive z, string nombre, string texto) { using (var w = new StreamWriter(z.CreateEntry(nombre, CompressionLevel.Optimal).Open(), Utf)) w.Write(texto); }

        // La lectura, sin las preguntas que contestan un número de serie ni lo que anotó la persona
        static string SinSeries(string ruta)
        {
            var g = Cinta.Leer(ruta); var saca = new HashSet<int>(); foreach (var x in g.Todo) if (EsSerie(x)) saca.Add(x.Renglon);
            var s = new StringBuilder(); int n = 0; bool sacando = false;
            foreach (var l in File.ReadAllLines(ruta, Encoding.UTF8))
            {
                n++; if (l.StartsWith("# | Nota de la persona:", StringComparison.Ordinal) || l.StartsWith("# | Informe:", StringComparison.Ordinal)) continue;
                double seg; string signo, t; bool charla = CanalRepetido.Partir(l, out seg, out signo, out t);
                if (charla && signo == ">") { sacando = saca.Contains(n); if (sacando) s.Append("# (acá se sacó una pregunta: la respuesta es un número de serie)\r\n"); }
                if (!sacando || !charla) s.Append(l).Append("\r\n");
            }
            return s.ToString();
        }

        // ---- Los primeros autos: con las lecturas que ya están guardadas ----------------------------------------------------------------
        // Cada lectura se vuelve a abrir para saber qué auto es. Las que están cerca en el tiempo y son del mismo auto van juntas. Los originales no se tocan
        public const double HorasJuntas = 2;
        public static int Traer(Func<bool> cortar, Action<string, int> avisar)
        {
            Modelos.SinRecientes = true; try { return TraerTodas(cortar, avisar); } finally { Modelos.SinRecientes = false; }
        }
        static int TraerTodas(Func<bool> cortar, Action<string, int> avisar)
        {
            var ls = Lecturas.Todas(); ls.Reverse(); int hechas = 0, i = 0; var ya = new HashSet<string>();
            foreach (var a in Todos()) foreach (var c in a.Copias) foreach (var g in c.Cintas) ya.Add(g.Empezo.ToString("yyyyMMddHHmmss", Inv));
            foreach (var x in ls)
            {
                if (cortar != null && cortar()) break; if (avisar != null) avisar("Armando los autos con tus lecturas (" + (i + 1) + " de " + ls.Count + ")...", i * 100 / Math.Max(1, ls.Count)); i++;
                if (x.EsVirtual) continue;
                try
                {
                    var g = Cinta.Leer(x.Ruta); if (!g.Revisada || g.Simulada || ya.Contains(g.Empezo.ToString("yyyyMMddHHmmss", Inv))) continue;
                    Revision rv; bool can; using (var o = new Obd(new CanalRepetido(x.Ruta))) { o.Conectar(null); rv = o.Revisar(null, "", x.Km); can = o.Elm.EsCan; }
                    if (!rv.Auto.Reconocido) continue; if (x.Usa.Length > 0) rv.Usa = x.Usa;      // sin saber qué auto es no se puede poner en ninguno
                    bool seguro; var hay = Parecidos(rv, out seguro); AutoCopiado a = hay.Count > 0 ? hay[0] : null;
                    if (a == null) { a = new AutoCopiado(); Poner(a, rv, can); a.Carpeta = Libre(a.Titulo, ""); } else Poner(a, rv, can);
                    if (a.Anio.Length == 0 && x.Auto.StartsWith(a.Marca + " " + a.Modelo + " ", StringComparison.Ordinal)) { string an = x.Auto.Substring(x.Auto.LastIndexOf(' ') + 1); int na; if (an.Length == 4 && int.TryParse(an, out na)) a.Anio = an; }      // lo había dicho la persona
                    a.Guardar(); var c = a.Copias.Find(delegate(CopiaAuto y) { return Math.Abs((y.Fecha - x.Fecha).TotalHours) <= HorasJuntas; });
                    if (c == null) c = new CopiaAuto { Carpeta = Path.Combine(a.Carpeta, x.Fecha.ToString("yyyy-MM-dd HH.mm", Inv)), Fecha = x.Fecha, Nota = "Armada con lecturas de antes.", Termino = true };
                    if (x.Km.Length > 0) c.Km = x.Km; c.Version = x.Version; if (g.Tensiones.Count > 0) { if (double.IsNaN(c.Antes)) c.Antes = g.Tensiones[0]; c.Despues = g.Tensiones[g.Tensiones.Count - 1]; }
                    foreach (var y in g.Todo) c.Momentos = SumarMomento(c.Momentos, y.Motor);
                    c.Guardar(); int n = c.Lecturas.Count; File.Copy(x.Ruta, Path.Combine(c.Carpeta, n == 0 ? "lectura.txt" : "lectura " + (n + 1) + ".txt"), false); hechas++;
                }
                catch (UnauthorizedAccessException) { throw new Exception("Windows no deja guardar en Documentos."); }
                catch (Exception) { }      // una lectura que no se puede abrir no frena a las demás
            }
            foreach (var a in Todos()) if (hechas > 0 && a.Copias.Count > 0) try { EscribirResumen(a); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            return hechas;
        }
        internal static string SumarMomento(string hay, string motor)
        {
            string x = motor == "marcha" ? "en marcha" : motor == "apagado" ? "en contacto" : ""; if (x.Length == 0 || hay.IndexOf(x, StringComparison.Ordinal) >= 0) return hay; return hay.Length == 0 ? x : x == "en contacto" ? "en contacto y en marcha" : hay + " y " + x;
        }
    }
}

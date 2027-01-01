// MCKAY CARSCAN - Modelos: reconocer qué auto es (modelo, motor, cilindros y forma) a partir del VIN y de lo que informa el motor.
// Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE).
// Tablas en app\datos\modelos.tsv (VIN -> modelo) y app\datos\motores.tsv (motores de cada modelo), armadas con fuentes públicas.
// Si no se puede reconocer, la persona lo elige una vez y queda guardado en %LOCALAPPDATA%\McKayCarScan\autos.tsv.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace McKayCarScan
{
    public class MotorModelo
    {
        public string Marca, Modelo, Anios, Nombre, Combustible, Disposicion, Carroceria;
        public int Cilindros;
        public bool Turbo, Incierto;      // Incierto: la fuente no lo dice claro, falta confirmarlo
        public string Texto { get { return string.Format("{0} {1} · {2} cilindros{3}{4}", Nombre, Combustible == "diesel" ? "diésel" : "nafta", Cilindros, Disposicion == "V" ? " en V" : Disposicion == "boxer" ? " bóxer" : " en línea", Turbo ? " · turbo" : ""); } }
    }

    public class AutoReconocido
    {
        public string Marca = "", Modelo = "", Carroceria = "", Anio = "", Forma = "";   // Forma: imagen elegida a mano
        public int AnioImagen;               // el año no se sabe, pero sí de qué época es: sirve nada más que para la imagen
        public string Motor = "";            // texto del motor si se pudo saber cuál es
        public List<string> MotoresPosibles = new List<string>();
        public int Cilindros;                // 0 = no se sabe
        public bool EnV { get { return Disposicion == "V"; } }
        public string Disposicion = "";      // "linea", "V", "boxer" o "" (no se sabe)
        public string Como = "";             // "por el VIN", "elegido por vos", ...
        public string MotorComo = "";        // "por el chasis" o "por su computadora": lo dijo el auto, y vale más que lo elegido a mano
        public string MotorElegido = "";     // el que había elegido la persona, si el auto dice otro
        public string ComoCilindros = "";    // "informados por el motor", "según el modelo"
        public bool Reconocido { get { return Modelo.Length > 0; } }
        // «Ford (Brasil)» -> «Ford»
        public string MarcaCorta { get { int i = Marca.IndexOf(" (", StringComparison.Ordinal); return i > 0 ? Marca.Substring(0, i) : Marca; } }
        public string Titulo { get { return Reconocido ? (Marca + " " + Modelo + (Anio.Length > 0 ? " " + Anio : "")).Trim() : (Marca.Length > 0 ? Marca + (Anio.Length > 0 ? " " + Anio : "") + " (modelo sin reconocer)" : "Auto sin reconocer"); } }
    }

    public static class Modelos
    {
        class Patron { public string Wmi, Marca, Modelo, Carroceria, Anios; public bool Probable; public List<int[]> Tramos = new List<int[]>(); public List<string> Valores = new List<string>(); }
        static readonly List<Patron> patrones = new List<Patron>();
        static readonly List<MotorModelo> motores = new List<MotorModelo>();
        static readonly List<string[]> sinMotores = new List<string[]>();      // marca, modelo, carrocería: se reconocen o tienen imagen, pero no están cargados sus motores
        static readonly Dictionary<string, string[]> programas = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);      // programa del motor: marca y modelo
        public static string ArchivoElegidos = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "McKayCarScan", "autos.tsv");

        public static void Cargar(string carpeta)
        {
            patrones.Clear(); motores.Clear(); sinMotores.Clear(); programas.Clear();
            string pr = Path.Combine(carpeta, "programas.tsv");
            if (File.Exists(pr)) foreach (var l in File.ReadAllLines(pr, Encoding.UTF8)) { var p = l.Split('\t'); if (p.Length > 2 && !p[0].StartsWith("#", StringComparison.Ordinal)) programas[p[0]] = new[] { p[1], p[2], p.Length > 3 ? p[3] : "" }; }
            string f = Path.Combine(carpeta, "modelos.tsv");
            if (File.Exists(f))
                foreach (var l in File.ReadAllLines(f, Encoding.UTF8))
                {
                    var p = l.Split('\t');
                    if (p.Length < 7 || l.StartsWith("#")) continue;
                    // posiciones "7-8" o varios tramos "4,6-8" con valores "K,9BT": tienen que coincidir todos
                    var tramos = p[1].Split(','); var valores = p[2].ToUpperInvariant().Split(',');
                    if (tramos.Length != valores.Length) continue;
                    var pat = new Patron { Wmi = p[0].ToUpperInvariant(), Marca = p[3], Modelo = p[4], Carroceria = p[5], Anios = p[6], Probable = p.Length > 7 && p[7] == "probable" };
                    bool ok = true;
                    for (int i = 0; i < tramos.Length; i++)
                    {
                        var r = tramos[i].Split('-'); int d, h;
                        if (!int.TryParse(r[0], out d)) { ok = false; break; }
                        if (r.Length < 2 || !int.TryParse(r[1], out h)) h = d;
                        if (d < 1 || h > 17 || h - d + 1 != valores[i].Length) { ok = false; break; }
                        pat.Tramos.Add(new[] { d, h }); pat.Valores.Add(valores[i]);
                    }
                    if (ok) patrones.Add(pat);   // se respeta el orden del archivo: las filas más específicas van primero
                }
            f = Path.Combine(carpeta, "motores.tsv");
            if (File.Exists(f))
                foreach (var l in File.ReadAllLines(f, Encoding.UTF8))
                {
                    var p = l.Split('\t');
                    if (p.Length < 9 || l.StartsWith("#")) continue;
                    int c; int.TryParse(p[5], out c);
                    motores.Add(new MotorModelo { Marca = p[0], Modelo = p[1], Anios = p[2], Nombre = p[3], Combustible = p[4], Cilindros = c, Disposicion = p[6], Turbo = p[7] == "si", Carroceria = p[8], Incierto = p.Length > 9 && p[9].StartsWith("INCIERTO", StringComparison.Ordinal) });
                }
            foreach (var p in patrones) SumarSinMotores(p.Marca, p.Modelo, p.Carroceria);
            f = Path.Combine(carpeta, "cual-es.tsv");
            if (File.Exists(f))
                foreach (var l in File.ReadAllLines(f, Encoding.UTF8)) { var p = l.Split('\t'); if (p.Length > 4 && !l.StartsWith("#") && p[0].StartsWith("ci-", StringComparison.Ordinal)) SumarSinMotores(p[1], p[2], p[3]); }
            // Las marcas que se sumaron en la 0.40, del listado de ARCA
            f = Path.Combine(carpeta, "otros-modelos.tsv");
            if (File.Exists(f)) foreach (var l in File.ReadAllLines(f, Encoding.UTF8)) { var p = l.Split('\t'); if (p.Length > 2 && !l.StartsWith("#", StringComparison.Ordinal)) { SumarSinMotores(p[0], p[1], p[2]); soloNombre.Add(p[0]); } }
        }
        // Las marcas que están solo para poder elegirlas: no tienen motores ni imágenes cargados, y no se cuentan como que les falta
        static readonly HashSet<string> soloNombre = new HashSet<string>();
        public static bool SoloNombre(string marca) { return soloNombre.Contains(marca); }

        static void SumarSinMotores(string marca, string modelo, string carroceria)
        {
            if (marca.Length == 0 || modelo.Length == 0) return;
            foreach (var m in motores) if (m.Marca == marca && m.Modelo == modelo) return;
            foreach (var x in sinMotores) if (x[0] == marca && x[1] == modelo) { if (x[2].Length == 0) x[2] = carroceria; return; }
            sinMotores.Add(new[] { marca, modelo, carroceria });
        }
        // La forma de un modelo: la de sus motores o, si no están cargados, la que dice su imagen
        public static string CarroceriaDe(string marca, string modelo)
        {
            foreach (var m in motores) if (string.Equals(m.Marca, marca, StringComparison.OrdinalIgnoreCase) && string.Equals(m.Modelo, modelo, StringComparison.OrdinalIgnoreCase)) return m.Carroceria;
            foreach (var x in sinMotores) if (string.Equals(x[0], marca, StringComparison.OrdinalIgnoreCase) && string.Equals(x[1], modelo, StringComparison.OrdinalIgnoreCase)) return x[2];
            return "";
        }

        public static int CantidadModelos { get { var h = new HashSet<string>(); foreach (var m in motores) h.Add(m.Marca + "|" + m.Modelo); foreach (var x in sinMotores) h.Add(x[0] + "|" + x[1]); return h.Count; } }

        public static List<string> Marcas()
        {
            var h = new SortedSet<string>(StringComparer.CurrentCultureIgnoreCase);
            foreach (var m in motores) h.Add(m.Marca);
            foreach (var x in sinMotores) h.Add(x[0]);
            return new List<string>(h);
        }
        public static List<string> ModelosDe(string marca)
        {
            var h = new SortedSet<string>(StringComparer.CurrentCultureIgnoreCase);
            foreach (var m in motores) if (string.Equals(m.Marca, marca, StringComparison.OrdinalIgnoreCase)) h.Add(m.Modelo);
            foreach (var x in sinMotores) if (string.Equals(x[0], marca, StringComparison.OrdinalIgnoreCase)) h.Add(x[1]);
            return new List<string>(h);
        }
        public static List<MotorModelo> MotoresDe(string marca, string modelo)
        {
            var r = new List<MotorModelo>();
            foreach (var m in motores) if (string.Equals(m.Marca, marca, StringComparison.OrdinalIgnoreCase) && string.Equals(m.Modelo, modelo, StringComparison.OrdinalIgnoreCase)) r.Add(m);
            return r;
        }

        // Un motor de la lista que falta confirmar. texto: como lo muestra la app
        public static bool SinConfirmar(string marca, string modelo, string texto) { return MotoresDe(marca, modelo).Exists(delegate(MotorModelo m) { return m.Incierto && m.Texto == texto; }); }

        public static bool AnioEn(string anios, int anio)
        {
            if (anio <= 0 || string.IsNullOrEmpty(anios)) return true;
            var p = anios.Replace("hoy", "2100").Replace("–", "-").Split('-');
            int a, b;
            if (!int.TryParse(p[0].Trim(), out a)) return true;
            if (p.Length < 2 || !int.TryParse(p[1].Trim(), out b)) b = a;
            return anio >= a - 1 && anio <= b + 1;
        }

        // Reconoce el auto. combustible: "nafta"/"diesel"/""; cilindrosLeidos: los que informó el motor (modo 06) o 0
        public static AutoReconocido Reconocer(string vin, string patente, string marcaVin, string anioVin, string combustible, int cilindrosLeidos) { return Reconocer(vin, patente, marcaVin, anioVin, combustible, cilindrosLeidos, ""); }
        // programa: el de la computadora del motor. Cuando el auto no da su chasis es lo único que dice qué auto es
        public static AutoReconocido Reconocer(string vin, string patente, string marcaVin, string anioVin, string combustible, int cilindrosLeidos, string programa) { return Reconocer(vin, patente, marcaVin, anioVin, combustible, cilindrosLeidos, programa, null); }
        // piezas: las computadoras que se reconocieron por su número de pieza (Peugeot y Citroën)
        public static AutoReconocido Reconocer(string vin, string patente, string marcaVin, string anioVin, string combustible, int cilindrosLeidos, string programa, List<PiezaPsa> piezas)
        {
            var a = new AutoReconocido { Marca = marcaVin ?? "", Anio = anioVin ?? "" };
            int anio; int.TryParse(a.Anio, out anio);
            // 1. ¿Ya lo eligió la persona para este VIN o patente?
            var elegido = BuscarElegido(vin, patente);
            if (elegido != null)
            {
                a.Marca = elegido[0]; a.Modelo = elegido[1]; a.Motor = elegido[2]; a.Carroceria = elegido[3]; a.Forma = elegido[4]; a.Como = "elegido por vos";
            }
            // 2. Por el VIN
            else if (!string.IsNullOrEmpty(vin) && vin.Length == 17)
            {
                string v = vin.ToUpperInvariant();
                foreach (var p in patrones)
                {
                    if (!v.StartsWith(p.Wmi)) continue;
                    bool coincide = true;
                    for (int i = 0; i < p.Tramos.Count && coincide; i++)
                        if (v.Substring(p.Tramos[i][0] - 1, p.Tramos[i][1] - p.Tramos[i][0] + 1) != p.Valores[i]) coincide = false;
                    if (!coincide || !AnioEn(p.Anios, anio)) continue;
                    a.Marca = p.Marca; a.Modelo = p.Modelo; a.Carroceria = p.Carroceria; a.Como = p.Probable ? "por el VIN (probable)" : "por el VIN";
                    break;
                }
            }
            // 2b. Sin chasis: por el programa del motor. Primero lo que dijo la persona la vez anterior. Otro modelo parecido puede tener el mismo, así que se pregunta
            else if (string.IsNullOrEmpty(vin) && Clave(programa).Length > 0)
            {
                var antes = SinElegidos ? null : BuscarEn("M:" + Clave(programa)); string[] x;
                if (antes != null) { a.Marca = antes[0]; a.Modelo = antes[1]; a.Motor = antes[2]; a.Carroceria = antes[3]; a.Forma = antes[4]; a.Como = "por el programa, como la otra vez (probable)"; }
                else if (programas.TryGetValue(programa.Trim(), out x)) { a.Marca = x[0]; a.Modelo = x[1]; a.Como = "por el programa (probable)"; }
                if (a.Reconocido && programas.TryGetValue(programa.Trim(), out x) && x[1] == a.Modelo) int.TryParse(x[2], out a.AnioImagen);
            }
            // 2c. Ni el chasis ni el programa: por el número de pieza de sus computadoras, si entre todas señalan un solo modelo
            if (!a.Reconocido && piezas != null && piezas.Count > 0)
            {
                var de = PiezasPsa.Autos(piezas); if (de.Count == 1) { int e = de[0].IndexOf(' '); a.Marca = de[0].Substring(0, e); a.Modelo = de[0].Substring(e + 1); a.Como = "por sus computadoras (probable)"; }
                // Varios modelos llevan las mismas: por lo menos se sabe la marca
                else if (a.Marca.Length == 0 && de.Count > 1 && de.TrueForAll(delegate(string s) { return s.Split(' ')[0] == de[0].Split(' ')[0]; })) a.Marca = de[0].Split(' ')[0];
            }
            // 3. Motor: de la tabla del modelo, filtrando por año, combustible y cilindros leídos
            if (a.Reconocido)
            {
                var cand = new List<MotorModelo>();
                foreach (var m in MotoresDe(a.Marca, a.Modelo))
                {
                    if (!AnioEn(m.Anios, anio)) continue;
                    if (!string.IsNullOrEmpty(combustible) && m.Combustible != combustible) continue;
                    if (cilindrosLeidos > 0 && m.Cilindros != cilindrosLeidos) continue;
                    cand.Add(m);
                }
                // En los Peugeot y Citroën hechos en Brasil, las letras 6 a 8 del chasis dicen el motor. YFZ es el 1.5 (visto en un 208 de 2016) y NFP el 1.6 16v EC5 (visto en un C3,
                // y es lo mismo que dice el número de pieza de su computadora). Lo que dice el auto vale más que lo que se eligió a mano
                string dice = "", comoDice = "";
                if (vin != null && vin.Length == 17 && (vin.StartsWith("936", StringComparison.OrdinalIgnoreCase) || vin.StartsWith("935", StringComparison.OrdinalIgnoreCase))) { string t = vin.Substring(5, 3).ToUpperInvariant(); dice = t == "YFZ" ? "1.5" : t == "NFP" ? "EC5" : ""; if (dice.Length > 0) comoDice = "por el chasis"; }
                if (dice.Length == 0 && piezas != null) foreach (var p in piezas) if (p.Tipo == "motor" && p.Motor.Length > 0) { dice = p.Motor; comoDice = "por su computadora"; }
                if (dice.Length > 0)
                {
                    Predicate<MotorModelo> es = delegate(MotorModelo m) { return dice == "1.5" ? m.Nombre.StartsWith("1.5", StringComparison.Ordinal) : m.Nombre.IndexOf(dice, StringComparison.Ordinal) >= 0; };
                    var solo = cand.FindAll(es);
                    if (solo.Count > 0)
                    {
                        cand = solo; a.MotorComo = comoDice; if (a.Motor.Length > 0 && !solo.Exists(delegate(MotorModelo m) { return m.Texto == a.Motor || m.Nombre == a.Motor; })) { a.MotorElegido = a.Motor; a.Motor = ""; }
                    }
                }
                if (a.Motor.Length > 0)
                {
                    foreach (var m in MotoresDe(a.Marca, a.Modelo)) if (m.Texto == a.Motor || m.Nombre == a.Motor) { cand.Clear(); cand.Add(m); break; }
                }
                foreach (var m in cand) if (!a.MotoresPosibles.Contains(m.Texto)) a.MotoresPosibles.Add(m.Texto);
                if (cand.Count > 0)
                {
                    if (a.Carroceria.Length == 0) a.Carroceria = cand[0].Carroceria;
                    if (a.MotoresPosibles.Count == 1) a.Motor = cand[0].Texto;
                    // si todos los posibles tienen la misma cantidad de cilindros, se sabe aunque no se sepa el motor exacto
                    bool igual = true, misma = true;
                    foreach (var m in cand) { if (m.Cilindros != cand[0].Cilindros) igual = false; if (m.Disposicion != cand[0].Disposicion) misma = false; }
                    if (igual && cand[0].Cilindros > 0) { a.Cilindros = cand[0].Cilindros; if (misma) a.Disposicion = cand[0].Disposicion; a.ComoCilindros = "según el modelo"; }
                }
            }
            if (cilindrosLeidos > 0) { a.Cilindros = cilindrosLeidos; a.ComoCilindros = "informados por el motor"; }
            if (a.Carroceria.Length == 0 && a.Reconocido) a.Carroceria = CarroceriaDe(a.Marca, a.Modelo);
            if (a.Carroceria.Length == 0) a.Carroceria = "sedan";
            return a;
        }

        static string Clave(string s) { return (s ?? "").Trim().ToUpperInvariant().Replace(" ", ""); }

        // En los registros guardados el chasis termina en 7 ceros y lo comparten muchos autos:
        // lo elegido vale solo mientras ese registro está abierto y nunca se guarda.
        static string[] elegidoDeRegistro;
        // Auto sin chasis ni patente: lo elegido vale para esta conexión, y si después se escribe la patente se guarda con ella
        static string[] elegidoSinClave;
        // Un auto virtual ya se sabe cuál es: vale mientras está abierto, y tampoco se guarda
        public static void ElegirDeCopia(string marca, string modelo, string motor, string forma) { elegidoDeRegistro = elegidoSinClave = new[] { marca, modelo, motor ?? "", CarroceriaDe(marca, modelo), forma ?? "" }; }
        public static void OlvidarElegidosDeRegistro() { elegidoDeRegistro = null; elegidoSinClave = null; }
        public static void PasarAPatente(string vin, string patente)
        {
            var e = elegidoSinClave;
            if (e == null || Clave(vin).Length > 0 || Clave(patente).Length == 0) return;
            elegidoSinClave = null;
            Elegir(vin, patente, e[0], e[1], e[2], e[3], e[4]);
        }
        static bool ChasisTapado(string vin) { return Clave(vin).Length == 17 && Clave(vin).EndsWith("0000000", StringComparison.Ordinal); }

        [ThreadStatic] public static bool SinRecientes;     // lo elegido para el auto que está abierto no vale para las lecturas que se miran en segundo plano
        [ThreadStatic] public static bool SinElegidos;      // la autorrevisión no mira lo que eligió la persona
        [ThreadStatic] static string[] deEsteHilo;          // la Memoria vuelve a abrir lecturas de fondo: de cada una ya se sabe qué auto es
        public static void ElegirAca(string marca, string modelo, string motor, string forma) { deEsteHilo = string.IsNullOrEmpty(marca) || string.IsNullOrEmpty(modelo) ? null : new[] { marca, modelo, motor ?? "", CarroceriaDe(marca, modelo), forma ?? "" }; }
        static string[] BuscarElegido(string vin, string patente)
        {
            if (SinElegidos) return null;
            if (ChasisTapado(vin)) return SinRecientes ? deEsteHilo : elegidoDeRegistro;
            if (Clave(vin).Length == 0 && Clave(patente).Length == 0) return SinRecientes ? deEsteHilo : elegidoSinClave;
            string kv = Clave(vin), kp = Clave(patente);
            return kv.Length > 0 ? BuscarEn(kv) : BuscarEn("P:" + kp);
        }
        static string[] BuscarEn(string clave)
        {
            if (!File.Exists(ArchivoElegidos)) return null;
            string[] hallado = null;
            foreach (var l in File.ReadAllLines(ArchivoElegidos, Encoding.UTF8))
            {
                var p = l.Split('\t');
                if (p.Length < 5) continue;
                if (p[0] == clave) hallado = new[] { p[1], p[2], p.Length > 6 ? p[3] : SinElDeSiempre(p[1], p[2], p[3]), p[4], p.Length > 5 ? p[5] : "" };
            }
            return hallado;
        }

        // Hasta la 0.28 la lista de motores venía con el primero ya marcado: si quedó anotado ese, no se sabe si alguien lo eligió. Así salió un C3 1.6 como 1.4
        static string SinElDeSiempre(string marca, string modelo, string motor) { var l = MotoresDe(marca, modelo); return l.Count > 1 && motor.Length > 0 && l[0].Texto == motor ? "" : motor; }

        // La persona eligió el modelo a mano: se guarda para este VIN (o patente si el auto no informa VIN)
        public static void Elegir(string vin, string patente, string marca, string modelo, string motor, string carroceria) { Elegir(vin, patente, marca, modelo, motor, carroceria, ""); }
        public static void Elegir(string vin, string patente, string marca, string modelo, string motor, string carroceria, string forma) { Elegir(vin, patente, marca, modelo, motor, carroceria, forma, ""); }
        // programa: el del motor, para reconocerlo la próxima vez aunque no dé su chasis. En una lectura guardada va vacío
        public static void Elegir(string vin, string patente, string marca, string modelo, string motor, string carroceria, string forma, string programa)
        {
            string k = Clave(vin).Length > 0 ? Clave(vin) : (Clave(patente).Length > 0 ? "P:" + Clave(patente) : "");
            if (Clave(vin).Length == 0 && Clave(programa).Length > 0) Anotar("M:" + Clave(programa), marca, modelo, motor, carroceria, forma);
            if (k.Length == 0) { elegidoSinClave = new[] { marca, modelo, motor ?? "", carroceria ?? "", forma ?? "" }; return; }
            if (ChasisTapado(vin)) { elegidoDeRegistro = new[] { marca, modelo, motor ?? "", carroceria ?? "", forma ?? "" }; return; }
            Anotar(k, marca, modelo, motor, carroceria, forma);
        }
        static void Anotar(string k, string marca, string modelo, string motor, string carroceria, string forma)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ArchivoElegidos));
            File.AppendAllText(ArchivoElegidos, string.Join("\t", new[] { k, marca, modelo, motor ?? "", carroceria ?? "", forma ?? "", "elegido" }) + Environment.NewLine, new UTF8Encoding(false));
        }
    }
}

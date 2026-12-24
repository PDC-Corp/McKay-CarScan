// MCKAY CARSCAN - Piezas: de lo que dijo el auto a la pieza que falla y su imagen.
// Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE).
// Regla de oro: una parte se prende solo si el auto la nombró (un código, un autochequeo o un valor medido).
//  - Rojo o ámbar: el auto avisó una falla ahí. Verde: el auto la controló y dio bien. Gris: el auto no dijo nada de esa parte.
//  - Si no se puede señalar ninguna parte, no hay dibujo. Si falta la imagen justa (por ejemplo, un motor de 2 cilindros), se dice; nunca se muestra otra parecida.
// Qué pieza nombra cada código está en app\datos\piezas.tsv (lo arma herramientas\piezas\armar_piezas.py con los títulos de la norma).

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace McKayCarScan
{
    public class ParteVista
    {
        public string Id = "", Nombre = "", Corto = "", Nivel = "";      // problema / atencion / ok / "" (el auto no dijo nada)
        public bool Falla { get { return Nivel == "problema" || Nivel == "atencion"; } }
    }

    public class PiezaVista
    {
        public string Id = "", Titulo = "", Nivel = "ok", Imagen = "", Nota = "", SinImagen = "";
        public List<ParteVista> Partes = new List<ParteVista>();
        public List<string> Dice = new List<string>();        // lo que dijo el auto, tal cual
        public List<string> Codigos = new List<string>();
        public string EnPantalla = "";                         // solo el tablero: los km
        public bool Ejemplo;                                    // no salió de un auto
        public bool HayImagen { get { return Imagen.Length > 0; } }
        public string Donde
        {
            get
            {
                var l = new List<string>(); int total = 0;
                foreach (var p in Partes) { total++; if (p.Falla && p.Nombre != Titulo && !l.Contains(p.Nombre)) l.Add(p.Nombre); }
                return l.Count == 0 || total == 1 ? "" : string.Join(", ", l.ToArray());
            }
        }
    }

    public static class Piezas
    {
        static readonly Dictionary<string, string[]> tabla = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
        static readonly HashSet<string> imagenes = new HashSet<string>();
        public static string Carpeta = "";
        public static int Cantidad { get { return tabla.Count; } }
        public static int Imagenes { get { return imagenes.Count; } }
        public static IEnumerable<string> Codigos { get { return tabla.Keys; } }

        public static void Cargar(string carpeta)
        {
            tabla.Clear(); imagenes.Clear();
            Carpeta = Path.Combine(carpeta, "piezas");
            string f = Path.Combine(carpeta, "piezas.tsv");
            if (File.Exists(f))
                foreach (var l in File.ReadAllLines(f, Encoding.UTF8))
                {
                    var p = l.Split('\t');
                    if (p.Length >= 3 && !l.StartsWith("#", StringComparison.Ordinal)) tabla[p[0]] = new[] { p[1], p[2] };
                }
            if (Directory.Exists(Carpeta))
                foreach (var j in Directory.GetFiles(Carpeta, "*.jpg")) if (File.Exists(Path.ChangeExtension(j, ".txt"))) imagenes.Add(Path.GetFileNameWithoutExtension(j));
        }

        public static bool Hay(string imagen) { return imagenes.Contains(imagen); }

        // La pieza y la parte que nombra un código; null si no nombra ninguna. Igual que con los significados: primero la norma, después la marca
        public static string[] DeCodigo(string codigo, string familia)
        {
            string[] r;
            if (tabla.TryGetValue(codigo, out r)) return r;
            if (!string.IsNullOrEmpty(familia) && !CodigosDb.EsDeLaNorma(codigo) && tabla.TryGetValue(familia + "|" + codigo, out r)) return r;
            return null;
        }

        // ---- Lo que dijo el auto ---------------------------------------------------------------------------
        class Aviso { public string Pieza, Parte, Nivel, Texto, Codigo = "", Titulo = "", Donde = ""; }
        static int Peso(string n) { return n == "problema" ? 3 : n == "atencion" ? 2 : n == "ok" ? 1 : 0; }
        static readonly CultureInfo Es = new CultureInfo("es-AR");

        // Los códigos que no señalan ninguna pieza de las que hay dibujadas (los llena Ver)
        class Cuenta { public List<Aviso> Avisos = new List<Aviso>(); public List<string> Sueltos = new List<string>(); }

        static string NivelDe(CodigoLeido c)
        {
            return c.Tipo == "Pendiente" ? "atencion" : (c.Info != null && c.Info.Gravedad == "problema") || c.Tipo == "Permanente" ? "problema" : "atencion";
        }

        // El color de cada código en toda la app (la lista, las piezas y el informe): el peor de los lugares donde apareció, con el mismo criterio que las zonas del auto
        public static Dictionary<string, string> Niveles(Revision rv) { return Niveles(rv, rv.Codigos); }
        public static Dictionary<string, string> Niveles(Revision rv, List<CodigoLeido> delMotor)
        {
            var nivel = new Dictionary<string, string>();
            foreach (var c in delMotor) Peor(nivel, c.Codigo, NivelDe(c));
            var todos = new List<ModuloLeido>(rv.Modulos); if (rv.Airbag != null) todos.Add(rv.Airbag);
            foreach (var m in todos) foreach (var e in m.Errores)
                Peor(nivel, e.Codigo, e.Ahora && (m.Tipo == "frenos" || m.Tipo == "direccion" || m.Tipo == "airbag") && e.Codigo[0] != 'U' ? "problema" : "atencion");
            return nivel;
        }

        static Cuenta Juntar(Revision rv)
        {
            // 1. Códigos: cada uno una vez
            var r = new Cuenta(); var nivel = Niveles(rv);
            var todos = new List<ModuloLeido>(rv.Modulos); if (rv.Airbag != null) todos.Add(rv.Airbag);
            foreach (var j in rv.Juntos())
            {
                var p = DeCodigo(j.Codigo, rv.Familia);
                string t = j.Codigo + " · " + j.Titulo + " (" + j.ComoTexto.ToLowerInvariant() + ")";
                if (p == null) { r.Sueltos.Add(t); continue; }
                r.Avisos.Add(new Aviso { Pieza = p[0], Parte = p[1], Nivel = nivel[j.Codigo], Texto = t, Codigo = j.Codigo, Titulo = j.Info.Titulo, Donde = j.DondeTexto });
            }
            // 2. Autochequeos del modo 06: los que no pasan y los que sí
            foreach (var p in rv.Modo06)
            {
                if (p.SinHacer || p.EsConteoFallas) continue;
                var q = DeAutochequeo(p.Mid);
                if (q == null) { if (!p.Pasa) Suelto(r, "Autochequeo que no pasa: " + p.Nombre); continue; }
                r.Avisos.Add(new Aviso { Pieza = q[0], Parte = q[1], Nivel = p.Pasa ? "ok" : "atencion", Texto = p.Pasa ? "Autochequeo bien: " + p.Nombre : (p.Mid >= 0x41 && p.Mid <= 0x50 ? "A repetir: " : "Autochequeo que no pasa: ") + p.Nombre + (p.Mid >= 0x41 && p.Mid <= 0x50 ? ". No quiere decir que la sonda mida mal" : "") });
            }
            // 3. Fallas de encendido contadas en cada cilindro
            int cil; var cuenta = Resumen.FallasPorCilindro(rv.Modo06, out cil);
            foreach (var kv in Resumen.NivelPorCilindro(rv.Modo06))
            {
                double v; bool hay = cuenta.TryGetValue(kv.Key, out v);
                r.Avisos.Add(new Aviso { Pieza = "motor", Parte = "cil" + kv.Key, Nivel = kv.Value, Texto = kv.Value == "ok" ? "" : string.Format(Es, "Cilindro {0}: {1:N0} {2} de encendido en el último recorrido", kv.Key, hay ? v : 0, v == 1 ? "falla" : "fallas") + (kv.Value != "ok" && v < Modo06.MuchasFallas ? ", y se repite en los anteriores" : "") });
            }
            // 4. Lo que se midió: temperatura, batería y km
            foreach (var h in rv.Hallazgos)
            {
                string t = h.Titulo;
                if (t.StartsWith("Motor recalentado", StringComparison.Ordinal) || t.StartsWith("Motor muy caliente", StringComparison.Ordinal) || t.StartsWith("El motor no llega", StringComparison.Ordinal))
                    r.Avisos.Add(new Aviso { Pieza = "refrigeracion", Parte = "agua", Nivel = h.Nivel, Texto = "Medido: " + Minuscula(t) });
                else if (t.StartsWith("Carga baja", StringComparison.Ordinal) || t.StartsWith("Carga justa", StringComparison.Ordinal) || t.StartsWith("Tensión", StringComparison.Ordinal) || t.StartsWith("Batería baja", StringComparison.Ordinal))
                    r.Avisos.Add(new Aviso { Pieza = "bateria", Parte = "todo", Nivel = h.Nivel, Texto = "Medido: " + Minuscula(t) });
                else if (t.StartsWith("Batería bien", StringComparison.Ordinal)) r.Avisos.Add(new Aviso { Pieza = "bateria", Parte = "todo", Nivel = "ok", Texto = "Medido: " + Minuscula(t) });
                else if (t.StartsWith("La computadora agrega", StringComparison.Ordinal) || t.StartsWith("La computadora saca", StringComparison.Ordinal)) r.Sueltos.Add(t);
            }
            if (rv.Bateria != null && rv.Bateria.Nivel != "info") r.Avisos.Add(new Aviso { Pieza = "bateria", Parte = "todo", Nivel = rv.Bateria.Nivel, Texto = "Medido: " + Minuscula(rv.Bateria.Titulo) });
            // Si el sensor de temperatura tiene una falla, lo que mide no sirve para decir que el agua está bien
            bool sensorMal = r.Avisos.Exists(delegate(Aviso a) { return a.Pieza == "refrigeracion" && a.Parte == "sensor" && a.Nivel != "ok"; });
            foreach (var v in rv.Instantaneos)
                if (!sensorMal && v.Pid == 0x05 && v.Valor >= 75 && v.Valor < Limites.TempAlta) r.Avisos.Add(new Aviso { Pieza = "refrigeracion", Parte = "agua", Nivel = "ok", Texto = string.Format(Es, "Medido: el agua está a {0:N0} °C", v.Valor) });
            int punto = rv.Km.Detalle.IndexOf(". ", StringComparison.Ordinal); string km = rv.Km.Titulo + ". " + (punto > 0 ? rv.Km.Detalle.Substring(0, punto + 1) : rv.Km.Detalle);
            if (rv.Km.Resultado == "nocoincide") r.Avisos.Add(new Aviso { Pieza = "tablero", Parte = "todo", Nivel = rv.Km.Nivel, Texto = km });
            else if (rv.Km.Resultado == "coincide") r.Avisos.Add(new Aviso { Pieza = "tablero", Parte = "todo", Nivel = "ok", Texto = km });
            // 5. Lo que el auto dio por bueno. Si faltó leer errores, no se da nada por bueno
            if (rv.FaltaLeer.Count == 0) DadoPorBueno(rv, r.Avisos, todos);
            return r;
        }

        static void Suelto(Cuenta r, string t) { if (!r.Sueltos.Contains(t)) r.Sueltos.Add(t); }
        static void Peor(Dictionary<string, string> d, string k, string n) { string a; if (!d.TryGetValue(k, out a) || Peso(n) > Peso(a)) d[k] = n; }
        static string Minuscula(string s) { return s.Length > 1 ? char.ToLower(s[0], Es) + s.Substring(1) : s; }

        // Los controles de la norma (SAE J1979) que hablan de una sola pieza. Los de mezcla y los de NOx no dicen cuál: quedan afuera
        static string[] DeAutochequeo(int mid)
        {
            if (mid >= 0x01 && mid <= 0x10) return new[] { "sonda", "s" + ((mid - 1) / 4 + 1) + ((mid - 1) % 4 + 1) };
            if (mid >= 0x41 && mid <= 0x50) return new[] { "sonda", "s" + ((mid - 0x41) / 4 + 1) + ((mid - 0x41) % 4 + 1) };
            if (mid >= 0x21 && mid <= 0x24) return new[] { "catalizador", "c" + (mid - 0x20) };
            if (mid >= 0x31 && mid <= 0x34) return new[] { "egr", "*" };
            if (mid >= 0x35 && mid <= 0x38) return new[] { "distribucion", "variador" };
            if (mid >= 0x39 && mid <= 0x3D) return new[] { "tanque", "vapores" };
            if (mid >= 0x61 && mid <= 0x64) return new[] { "catalizador", "c" + (mid - 0x60) };
            if (mid >= 0x71 && mid <= 0x74) return new[] { "airesec", "*" };
            if (mid == 0x85 || mid == 0x86) return new[] { "turbo", "turbo" };
            if (mid == 0x98 || mid == 0x99) return new[] { "scr", "catalizador" };
            if (mid >= 0xA2 && mid <= 0xAD) return new[] { "motor", "cil" + (mid - 0xA1) };
            if (mid == 0xB0 || mid == 0xB1) return new[] { "dpf", "filtro" };
            return null;
        }

        static void DadoPorBueno(Revision rv, List<Aviso> l, List<ModuloLeido> modulos)
        {
            if (rv.Monitores != null)
                foreach (var m in rv.Monitores.Lista)
                {
                    if (!m.Completo) continue;
                    string pi = "", pa = "*";
                    switch (m.Nombre)
                    {
                        case "Fallas de encendido": pi = "motor"; break;
                        case "Catalizador": pi = "catalizador"; break;
                        case "Sensores de oxígeno": pi = "sonda"; break;
                        case "Sistema de evaporación (EVAP)": pi = "tanque"; pa = "vapores"; break;
                        case "Aire secundario": pi = "airesec"; break;
                        case "Presión del turbo": pi = "turbo"; pa = "turbo"; break;
                        case "Filtro de partículas (DPF)": pi = "dpf"; pa = "filtro"; break;
                    }
                    if (pi.Length > 0) l.Add(new Aviso { Pieza = pi, Parte = pa, Nivel = "ok", Texto = "El auto terminó ese autochequeo y no marcó fallas" });
                }
            foreach (var m in modulos)
                if (m.Estado == "ok" && m.Errores.Count == 0)
                {
                    string pi = m.Tipo == "frenos" ? "abs" : m.Tipo == "direccion" || m.Tipo == "airbag" || m.Tipo == "caja" ? m.Tipo : "";
                    if (pi.Length > 0) l.Add(new Aviso { Pieza = pi, Parte = "todo", Nivel = "ok", Texto = "Su computadora contestó que no tiene errores" });
                }
            if (rv.Computadoras.Exists(delegate(string s) { return s.EndsWith("Caja", StringComparison.Ordinal); }) && !rv.Codigos.Exists(delegate(CodigoLeido c) { return c.Modulo == "Caja"; }))
                l.Add(new Aviso { Pieza = "caja", Parte = "todo", Nivel = "ok", Texto = "Su computadora contestó que no tiene errores" });
        }

        // ---- De los avisos a las piezas ---------------------------------------------------------------------
        static readonly Dictionary<string, string> Titulos = new Dictionary<string, string>
        {
            {"motor","Motor"},{"escape","Escape"},{"sonda","Sonda lambda"},{"catalizador","Catalizador"},{"dpf","Filtro de partículas"},{"scr","Escape con urea (diésel)"},{"egr","Válvula EGR"},
            {"admision","Entrada de aire"},{"turbo","Turbo"},{"inyeccion","Inyección"},{"inyector","Inyector"},{"bombaalta","Regulador y bomba de alta presión"},{"encendido","Bobina y bujía"},{"precalentador","Bujías de precalentamiento"},
            {"detonacion","Sensor de detonación"},{"distribucion","Distribución"},{"refrigeracion","Refrigeración"},{"aceite","Aceite del motor"},{"tanque","Tanque de combustible"},{"airesec","Aire secundario"},
            {"bateria","Batería"},{"alternador","Alternador"},{"arranque","Arranque"},{"hibrido","Parte eléctrica del híbrido"},{"caja","Caja"},{"abs","Módulo del ABS"},{"freno","Sensor de rueda (ABS)"},
            {"direccion","Dirección asistida"},{"airbag","Airbag del conductor"},{"puerta","Puerta"},{"aire","Aire acondicionado"},{"red","Comunicación entre computadoras"},{"ecu","Computadora del motor"},{"pedal","Pedal del acelerador"},{"tablero","Km del tablero"}
        };
        public static string Titulo(string pieza) { string t; return Titulos.TryGetValue(pieza, out t) ? t : pieza; }

        // Las partes de cada imagen, en el orden del archivo, y cómo se llaman en criollo
        static readonly Dictionary<string, string> Partes = new Dictionary<string, string>
        {
            {"egr","valvula:Válvula|enfriador:Enfriador"},{"turbo","turbo:Turbo|valvula:Control de presión|sensor:Sensor de presión"},
            {"admision","caudal:Medidor de aire (MAF)|temperatura:Sensor de temperatura del aire|mariposa:Mariposa|presion:Sensor de presión (MAP)|multiple:Múltiple"},
            {"distribucion","variador:Variador de levas|cadena:Cadena o correa|levas:Sensor de levas|ciguenal:Sensor del cigüeñal"},
            {"refrigeracion","agua:Agua del motor|sensor:Sensor de temperatura|termostato:Termostato|ventilador:Electroventilador"},
            {"aceite","aceite:Aceite|bomba:Bomba|sensor:Sensor"},{"tanque","vapores:Vapores (EVAP)|bomba:Bomba de combustible|nivel:Medidor de nivel"},
            {"airesec","bomba:Bomba|valvula:Válvula"},{"aire","compresor:Compresor|sensor:Sensor de presión"},{"dpf","filtro:Filtro|sensor:Sensor de presión"},
            {"scr","catalizador:Catalizador|urea:Urea|nox:Sensor de NOx"},{"hibrido","bateria:Batería grande|motor:Motor eléctrico e inversor"},{"puerta","cerradura:Cerradura|vidrio:Levantavidrios"},
            {"red","computadora:La que no contesta|cable:Cableado de la red"}
        };

        // Todas las piezas de las que el auto dijo algo. Primero las que fallan
        public static List<PiezaVista> Ver(Revision rv, out List<string> sueltos)
        {
            var c = Juntar(rv); sueltos = c.Sueltos;
            var por = new Dictionary<string, List<Aviso>>(); var orden = new List<string>();
            foreach (var a in c.Avisos)
            {
                List<Aviso> l;
                if (!por.TryGetValue(a.Pieza, out l)) { por[a.Pieza] = l = new List<Aviso>(); orden.Add(a.Pieza); }
                l.Add(a);
            }
            var r = new List<PiezaVista>();
            Escape(rv, por, r);
            foreach (var id in orden)
            {
                if (id == "sonda" || id == "catalizador") continue;
                var l = por[id];
                if (id == "motor") Motor(rv, l, r);
                else if (id == "inyeccion") Inyeccion(rv, l, r);
                else
                {
                    var v = Nueva(id, id, l);
                    string ps;
                    foreach (var p in (Partes.TryGetValue(id, out ps) ? ps : "todo:" + v.Titulo).Split('|')) v.Partes.Add(new ParteVista { Id = p.Split(':')[0], Nombre = p.Split(':')[1] });
                    Pintar(v, l);
                    PonerNombre(v, l);
                    if (id == "tablero") v.EnPantalla = KmDelTablero(rv);
                    if (id == "tanque" && rv.Combustible == "Diésel") foreach (var p in v.Partes) if (p.Id == "bomba") p.Nombre = "Bomba de combustible";
                    Agregar(r, v);
                }
            }
            r.RemoveAll(delegate(PiezaVista v) { return v.Nivel == "ok" && !v.HayImagen; });      // está bien y no hay qué mostrar
            var o = new List<PiezaVista>();
            foreach (var n in new[] { "problema", "atencion", "ok" }) foreach (var v in r) if (v.Nivel == n) o.Add(v);
            return o;
        }
        public static List<PiezaVista> Ver(Revision rv) { List<string> s; return Ver(rv, out s); }

        static PiezaVista Nueva(string id, string imagen, List<Aviso> l)
        {
            var v = new PiezaVista { Id = id, Titulo = Titulo(id), Imagen = Hay(imagen) ? imagen : "" };
            foreach (var a in l)
            {
                if (Peso(a.Nivel) > Peso(v.Nivel)) v.Nivel = a.Nivel;
                if (a.Codigo.Length > 0 && !v.Codigos.Contains(a.Codigo)) v.Codigos.Add(a.Codigo);
            }
            // Si algo falla, se cuenta eso; lo que está bien se dice solo cuando está todo bien
            foreach (var a in l) if ((a.Nivel != "ok" || v.Nivel == "ok") && a.Texto.Length > 0 && !v.Dice.Contains(a.Texto)) v.Dice.Add(a.Texto);
            return v;
        }

        // Qué rueda, qué computadora: si el auto lo dijo, va con nombre
        static void PonerNombre(PiezaVista v, List<Aviso> l)
        {
            var nombres = new List<string>();
            foreach (var a in l)
            {
                if (a.Nivel == "ok" || a.Titulo.Length == 0) continue;
                string n = "";
                if (v.Id == "freno") { var m = System.Text.RegularExpressions.Regex.Match(a.Titulo, "rueda (delantera|trasera) (izquierda|derecha)"); n = m.Success ? "Sensor de la " + m.Value : "-"; }
                else if (v.Id == "red" && a.Parte == "computadora") { n = System.Text.RegularExpressions.Regex.Replace(a.Titulo.Substring(a.Titulo.IndexOf(" con ", StringComparison.Ordinal) + 5), "^(el|la|los|las) | [A-Z]$", "").Replace("ECM/PCM (computadora del motor)", "computadora del motor"); n = char.ToUpper(n[0], Es) + n.Substring(1); }
                else if (v.Id == "ecu") n = a.Donde == "Motor" ? "Computadora del motor" : a.Donde == "Caja" ? "Computadora de la caja" : "Una de las computadoras";
                if (n.Length > 0 && !nombres.Contains(n)) nombres.Add(n);
            }
            if (nombres.Count == 0) return;
            string t = nombres.Count == 1 && nombres[0] != "-" ? nombres[0] : v.Id == "red" ? "No contestan " + nombres.Count : v.Id == "ecu" ? "Computadoras" : "Sensores de rueda";
            v.Partes[0].Nombre = t; if (v.Id != "red") v.Titulo = t;
        }

        static void Pintar(PiezaVista v, List<Aviso> l)
        {
            foreach (var a in l) foreach (var p in v.Partes) if ((a.Parte == "*" || a.Parte == p.Id) && Peso(a.Nivel) > Peso(p.Nivel)) p.Nivel = a.Nivel;
        }

        // Sin nada para señalar no hay dibujo
        static void Agregar(List<PiezaVista> r, PiezaVista v)
        {
            bool algo = false; foreach (var p in v.Partes) algo |= v.Nivel == "ok" ? p.Nivel == "ok" : p.Falla;
            if (!algo) v.Imagen = "";
            if (!v.HayImagen && v.SinImagen.Length == 0) v.SinImagen = "Todavía falta la imagen de esta pieza.";
            if (v.HayImagen) v.SinImagen = "";
            r.Add(v);
        }

        static string KmDelTablero(Revision rv)
        {
            double a = Kilometros.Anotados(rv.KmTablero);
            if (!double.IsNaN(a)) return a.ToString("N0", Es);
            foreach (var k in rv.Kms) if (!k.Descartado && !k.Dudoso && k.Lugar == "tablero") return k.Km.ToString("N0", Es);
            return "";
        }

        // ---- Motor: solo si está la imagen de ESE motor ------------------------------------------------------
        // Cómo numera los cilindros en V cada marca de la lista (de la polea hacia atrás): a = fila derecha del motor, b = la izquierda.
        // Toyota (1GR-FE) alterna las filas; Ford (3.0 Lion y EcoBoost) y Volkswagen (3.0 TDI) van 1-2-3 a la derecha y 4-5-6 a la izquierda.
        static readonly Dictionary<string, string> EnV6 = new Dictionary<string, string> { { "Toyota", "a1 b1 a2 b2 a3 b3" }, { "Ford", "a1 a2 a3 b1 b2 b3" }, { "Volkswagen", "a1 a2 a3 b1 b2 b3" } };

        public static string ImagenDeMotor(int cilindros, string disposicion, bool diesel, string marca, out string falta)
        {
            falta = "";
            string clase = diesel ? " diésel" : "";
            if (cilindros <= 0) { falta = "No sé cuántos cilindros tiene este motor. Elegí el modelo y, si tengo la imagen, la muestro."; return ""; }
            string d = disposicion;
            if (d.Length == 0)
            {
                // De 3, 4 o 5 cilindros son en línea, salvo los bóxer. De 6 no se sabe: hay en línea, en V y bóxer
                bool boxer = marca.IndexOf("Subaru", StringComparison.OrdinalIgnoreCase) >= 0 || marca.IndexOf("Porsche", StringComparison.OrdinalIgnoreCase) >= 0;
                if (cilindros >= 3 && cilindros <= 5 && marca.Length > 0 && !boxer) d = "linea";
                else { falta = boxer ? "Todavía falta la imagen de un motor bóxer." : cilindros < 3 ? "Todavía falta la imagen de un motor de " + Cant(cilindros) + "." : "Es un motor de " + cilindros + " cilindros, pero no sé si es en línea o en V. Elegí el modelo para ver el que corresponde."; return ""; }
            }
            string id = (d == "V" ? "motor-v" : d == "linea" ? "motor-l" : "motor-" + d) + cilindros + (diesel ? "-diesel" : "");
            if (Hay(id)) return id;
            falta = "Todavía falta la imagen de un motor" + clase + " de " + Cant(cilindros) + (d == "V" ? " en V" : d == "linea" ? " en línea" : " bóxer") + ". No muestro otro para no confundir.";
            return "";
        }
        static string Cant(int n) { return n == 1 ? "un cilindro" : n + " cilindros"; }

        static int Cilindros(Revision rv)
        {
            if (rv.Auto.Cilindros > 0) return rv.Auto.Cilindros;
            int c; Resumen.FallasPorCilindro(rv.Modo06, out c); return c;
        }
        static bool Diesel(Revision rv) { return rv.Combustible.IndexOf("iésel", StringComparison.Ordinal) >= 0; }
        static string Marca(Revision rv) { return rv.Auto.Marca.Length > 0 ? rv.Auto.Marca : rv.Marca; }

        // De qué lado está el cilindro 1 en los motores en línea. Casi todas las marcas cuentan desde la correa. Peugeot, Citroën y Renault
        // cuentan desde la caja en los motores que se pudieron comprobar; en los demás de esas marcas (PureTech, THP, H4M, los de Fiat o Nissan)
        // no está claro: ahí no se marca ninguno. Los 1.4 TDCi de Ford son de Peugeot: tampoco
        public static string DesdeDonde(string marca, string motor, List<string> posibles)
        {
            bool francesa = false; foreach (var m in new[] { "Peugeot", "Citro", "Renault", "Dacia" }) francesa |= marca.IndexOf(m, StringComparison.OrdinalIgnoreCase) >= 0; francesa |= marca == "DS";
            var l = motor.Length > 0 ? new List<string> { motor } : new List<string>(posibles);
            if (!francesa) { foreach (var m in l) if (m.IndexOf("PSA", StringComparison.Ordinal) >= 0) return ""; return "correa"; }
            if (l.Count == 0) return "";
            foreach (var m in l) if (m.Contains("H4M") || !System.Text.RegularExpressions.Regex.IsMatch(m, @"\b(TU3|TU5|EC5|DV6|DW8|DW10|K4M|K7M|K9K|F4R|F8Q|D4F)\b|1\.5 dCi|2\.0 HDi")) return "";
            return "caja";
        }
        static string DesdeDonde(Revision rv) { return DesdeDonde(Marca(rv), rv.Auto.Motor, rv.Auto.MotoresPosibles); }
        static string NotaCuenta(string cuenta) { return cuenta == "caja" ? "En este motor el cilindro 1 es el del lado de la caja." : "El cilindro 1 es el del lado contrario a la caja (casi siempre, el de la correa o la cadena)."; }

        // El dibujo del motor y del escape de este auto, aunque no haya nada que avisar; "" si no se sabe cuál es
        public static string MotorDe(Revision rv) { string f; return rv.Combustible.Length == 0 ? "" : ImagenDeMotor(Cilindros(rv), rv.Auto.Disposicion, Diesel(rv), Marca(rv), out f); }
        public static string EscapeDe(Revision rv) { string[] p; string e = Escape(rv, out p); return e.Length > 0 && Hay(e) ? e : "catalizador"; }

        static void Motor(Revision rv, List<Aviso> l, List<PiezaVista> r)
        {
            int n = Cilindros(rv); string falta;
            string img = ImagenDeMotor(n, rv.Auto.Disposicion, Diesel(rv), Marca(rv), out falta);
            if (img.Length > 0 && rv.Combustible.Length == 0) { img = ""; falta = "El auto no dijo si es naftero o diésel, y son motores distintos. No muestro ninguno para no confundir."; }
            var v = Nueva("motor", img, l); v.SinImagen = falta;
            v.Titulo = n > 0 ? "Motor de " + Cant(n) + (rv.Auto.Disposicion == "V" ? " en V" : "") : "Motor";
            int mayor = 0; bool marcado = false, varios = false;
            foreach (var a in l)
            {
                int k;
                if (a.Nivel == "ok") continue;
                if (a.Parte.StartsWith("cil", StringComparison.Ordinal) && int.TryParse(a.Parte.Substring(3), out k)) { mayor = Math.Max(mayor, k); marcado = true; } else varios = true;
            }
            string[] lugar = null; string en;
            if (img.StartsWith("motor-v", StringComparison.Ordinal)) { if (n == 6 && EnV6.TryGetValue(rv.Auto.Marca, out en)) lugar = en.Split(' '); }
            string cuenta = DesdeDonde(rv);
            for (int i = 1; i <= Math.Max(n, 0); i++) v.Partes.Add(new ParteVista { Id = img.StartsWith("motor-v", StringComparison.Ordinal) ? (lugar == null ? "" : lugar[i - 1]) : "cil" + (cuenta == "caja" ? n + 1 - i : i), Nombre = "Cilindro " + i, Corto = i.ToString() });
            foreach (var a in l) foreach (var p in v.Partes) if ((a.Parte == "cil" + p.Corto || (a.Parte == "*" && !varios)) && Peso(a.Nivel) > Peso(p.Nivel)) p.Nivel = a.Nivel;
            if (img.Length > 0 && v.Nivel != "ok")
            {
                if (mayor > n) { v.Imagen = ""; v.SinImagen = "El auto habla del cilindro " + mayor + ", pero según el modelo este motor tiene " + Cant(n) + ". Fijate si el modelo elegido es el correcto."; }
                else if (!marcado) { v.Imagen = ""; v.SinImagen = "El auto avisa fallas de encendido, pero no dice en qué cilindro. Por eso no marco ninguno."; }
                else if (img.StartsWith("motor-v", StringComparison.Ordinal) && lugar == null) { v.Imagen = ""; v.SinImagen = "En los motores en V cada marca numera los cilindros a su manera, y de este no sé cuál es cuál. Por eso no marco ninguno: usá el número."; }
                else if (img.StartsWith("motor-l", StringComparison.Ordinal) && cuenta.Length == 0) { v.Imagen = ""; v.SinImagen = "Es el número que dijo el auto, pero en este motor no sé de qué lado está el cilindro 1: algunos cuentan desde la correa y otros desde la caja. Por eso no marco ninguno: usá el número."; }
                else if (img.StartsWith("motor-l", StringComparison.Ordinal)) v.Nota = NotaCuenta(cuenta);
            }
            if (img.Length > 0 && v.Nivel == "ok" && (img.StartsWith("motor-v", StringComparison.Ordinal) ? lugar == null : cuenta.Length == 0))
            {
                // Dieron bien, pero no se sabe cuál es cuál: se muestra solo si están todos bien, y sin números
                if (v.Partes.Exists(delegate(ParteVista p) { return p.Nivel != "ok"; }) || lugar == null && img.StartsWith("motor-v", StringComparison.Ordinal)) v.Imagen = "";
                foreach (var p in v.Partes) p.Corto = "";
            }
            Agregar(r, v);
        }

        static void Inyeccion(Revision rv, List<Aviso> l, List<PiezaVista> r)
        {
            int n = Cilindros(rv), mayor = 0;
            foreach (var a in l) { int k; if (a.Parte.StartsWith("iny", StringComparison.Ordinal) && int.TryParse(a.Parte.Substring(3), out k)) mayor = Math.Max(mayor, k); }
            string falta; string motor = ImagenDeMotor(n, rv.Auto.Disposicion, false, Marca(rv), out falta);
            // El riel con todos sus inyectores, solo si se sabe que el motor es en línea, cuántos tiene y de qué lado se cuentan
            bool hay = motor.StartsWith("motor-l", StringComparison.Ordinal) && Hay("inyeccion" + n); string cuenta = DesdeDonde(rv);
            if (hay && mayor <= n && (mayor == 0 || cuenta.Length > 0)) { Riel(l, n, cuenta, mayor > 0, r); return; }
            var del = new SortedDictionary<int, List<Aviso>>(); var riel = new List<Aviso>();
            foreach (var a in l) { int k; if (a.Parte.StartsWith("iny", StringComparison.Ordinal) && int.TryParse(a.Parte.Substring(3), out k)) { if (!del.ContainsKey(k)) del[k] = new List<Aviso>(); del[k].Add(a); } else riel.Add(a); }
            foreach (var kv in del)
            {
                var v = Nueva("inyector", "inyector", kv.Value); v.Titulo = "Inyector del cilindro " + kv.Key;
                v.Partes.Add(new ParteVista { Id = "todo", Nombre = v.Titulo, Nivel = v.Nivel }); Agregar(r, v);
            }
            if (riel.Count > 0 && hay) Riel(riel, n, cuenta, false, r);
            else if (riel.Count > 0) { var v = Nueva("inyeccion", "", riel); v.Titulo = "Riel de combustible"; v.SinImagen = n > 0 ? "Todavía falta la imagen del riel de este motor." : "No sé cuántos cilindros tiene este motor. Elegí el modelo y, si tengo la imagen, la muestro."; Agregar(r, v); }
        }

        static void Riel(List<Aviso> l, int n, string cuenta, bool numerados, List<PiezaVista> r)
        {
            var v = Nueva("inyeccion", "inyeccion" + n, l);
            v.Partes.Add(new ParteVista { Id = "riel", Nombre = "Riel de combustible" });
            for (int i = 1; i <= n; i++) v.Partes.Add(new ParteVista { Id = "iny" + (cuenta == "caja" ? n + 1 - i : i), Nombre = "Inyector " + i, Corto = i.ToString() });
            foreach (var a in l) foreach (var p in v.Partes) if ((a.Parte == "*" || a.Parte == (p.Corto.Length > 0 ? "iny" + p.Corto : p.Id)) && Peso(a.Nivel) > Peso(p.Nivel)) p.Nivel = a.Nivel;
            if (numerados) v.Nota = NotaCuenta(cuenta); else foreach (var p in v.Partes) p.Corto = "";
            Agregar(r, v);
        }

        // ---- Escape: con las sondas que el auto dice que tiene -------------------------------------------------
        // Los datos 13 y 1D de la norma dicen qué sondas hay. Con eso se elige el dibujo; si no lo dijo, cada pieza va sola
        static string Escape(Revision rv, out string[] partes)
        {
            partes = null;
            if (rv.Sondas == null || Diesel(rv)) return "";
            var s = new List<string>(rv.Sondas); s.Sort(StringComparer.Ordinal);
            switch (string.Join(" ", s.ToArray()))
            {
                case "s11": partes = new[] { "s11", "c1" }; return "escape1";
                case "s11 s12": partes = new[] { "s11", "c1", "s12" }; return "escape2";
                case "s11 s12 s13": partes = new[] { "s11", "c1", "s12", "c2", "s13" }; return "escape3";
                case "s11 s12 s21": partes = new[] { "s11", "s21", "c1", "s12" }; return "escapey";
                case "s11 s12 s21 s22": partes = new[] { "s11", "c1", "s12", "s21", "c2", "s22" }; return "escape4";
            }
            return "";
        }

        public static string NombreDeSonda(string id, string esc) { return NombreSonda(id, esc); }
        // Cómo se llama una parte de una pieza con varias; null si es de una sola
        public static string NombreDeParte(string pieza, string parte)
        {
            string ps; if (!Partes.TryGetValue(pieza, out ps)) return null;
            foreach (var p in ps.Split('|')) if (p.Split(':')[0] == parte) return p.Split(':')[1];
            return null;
        }

        static string NombreSonda(string id, string esc)
        {
            char b = id[1], n = id[2];
            string lugar = n == '1' ? " (antes del catalizador)" : esc == "escape3" ? (n == '2' ? " (en el medio)" : " (al final)") : " (después del catalizador)";
            return esc == "escape1" || esc == "escape2" || esc == "escape3" ? "Sonda " + n + lugar : esc == "escapey" && n == '2' ? "Sonda 2 (después del catalizador)" : esc.Length == 0 && b == '1' ? "Sonda " + n + lugar : "Sonda " + n + " de la fila " + b + (esc.Length > 0 ? "" : lugar);
        }

        static void Escape(Revision rv, Dictionary<string, List<Aviso>> por, List<PiezaVista> r)
        {
            List<Aviso> so, ca;
            if (!por.TryGetValue("sonda", out so)) so = new List<Aviso>();
            if (!por.TryGetValue("catalizador", out ca)) ca = new List<Aviso>();
            if (so.Count + ca.Count == 0) return;
            string[] ps; string esc = Escape(rv, out ps);
            // Lo que falla tiene que estar en ese dibujo; si el auto nombra una sonda que dijo no tener, va suelta
            if (esc.Length > 0)
            {
                foreach (var a in so) if (a.Nivel != "ok" && Array.IndexOf(ps, a.Parte) < 0) esc = "";
                foreach (var a in ca) if (a.Nivel != "ok" && a.Parte != "c1" && !(a.Parte == "c2" && esc == "escape4")) esc = "";
            }
            if (esc.Length > 0 && Hay(esc))
            {
                var todo = new List<Aviso>(so); todo.AddRange(ca);
                var v = Nueva("escape", esc, todo);
                foreach (var p in ps) v.Partes.Add(new ParteVista { Id = p, Nombre = p[0] == 's' ? NombreSonda(p, esc) : esc == "escape4" ? "Catalizador de la fila " + p[1] : "Catalizador" });
                foreach (var a in so) foreach (var p in v.Partes) if (p.Id[0] == 's' && (a.Parte == "*" || a.Parte == p.Id) && Peso(a.Nivel) > Peso(p.Nivel)) p.Nivel = a.Nivel;
                // Con dos catalizadores en fila el auto habla del conjunto: van los dos
                foreach (var a in ca) foreach (var p in v.Partes) if (p.Id[0] == 'c' && (a.Parte == "*" || a.Parte == p.Id || (esc == "escape3" && a.Parte == "c1")) && Peso(a.Nivel) > Peso(p.Nivel)) p.Nivel = a.Nivel;
                if (esc == "escape3" && v.Donde.Contains("Catalizador")) v.Nota = "Tiene dos catalizadores en fila y el auto no dice cuál: marco los dos.";
                Agregar(r, v); return;
            }
            // Sin saber cuántas tiene, solo las que fallan, de a una
            var hechas = new List<string>();
            foreach (var a in so)
            {
                if (a.Nivel == "ok" || hechas.Contains(a.Parte)) continue;
                hechas.Add(a.Parte);
                var l = so.FindAll(delegate(Aviso x) { return x.Parte == a.Parte && x.Nivel != "ok"; });
                var v = Nueva("sonda", "sonda", l); v.Titulo = NombreSonda(a.Parte, "");
                v.Partes.Add(new ParteVista { Id = "todo", Nombre = v.Titulo, Nivel = v.Nivel }); Agregar(r, v);
            }
            hechas.Clear();
            foreach (var a in ca)
            {
                if (hechas.Contains(a.Parte)) continue;
                bool falla = ca.Exists(delegate(Aviso x) { return x.Nivel != "ok"; });
                if (falla && a.Nivel == "ok") continue;
                hechas.Add(a.Parte);
                var l = ca.FindAll(delegate(Aviso x) { return x.Parte == a.Parte; });
                var v = Nueva("catalizador", "catalizador", l); if (a.Parte == "c2") v.Titulo = "Catalizador de la fila 2";
                v.Partes.Add(new ParteVista { Id = "todo", Nombre = v.Titulo, Nivel = v.Nivel }); Agregar(r, v);
                if (!falla) break;
            }
        }
    }
}

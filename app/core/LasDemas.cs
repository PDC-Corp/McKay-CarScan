// MCKAY CARSCAN - LasDemas: la regla para preguntarles a todas las computadoras del auto, la misma en todas las marcas. SOLO LEE.
// Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE).
// 1. A cada una se le habla en la dirección donde más autos contestaron (app\datos\computadoras.tsv, con su fuente).
// 2. Si no contesta, se prueban las otras direcciones conocidas de esa marca, y en las que mezclan, con números cortos o largos.
// 3. Si contesta pero no entiende la pregunta, se le pide lo mismo como decía la norma de antes.
// 4. A las demás (freno de mano, 4x4, climatizador...) se les hace una pregunta corta: muchos autos no las tienen.
// 5. Una sola pregunta a todas a la vez, para ver si quedó alguna que no está en la lista.
// 6. Lo que se pasan entre ellas se escucha (Escucha.cs). Lo que hace falta abrir, solo si la persona toca «Probar otro idioma» (Idiomas.cs).
// Todo queda anotado: a quién se le preguntó y qué pasó.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace McKayCarScan
{
    public static class LasDemas
    {
        public static readonly string[] DeSiempre = { "motor", "caja", "frenos", "direccion", "airbag", "tablero", "carroceria" };
        // tipo · cómo se llama · con su artículo. En el orden en que se les pregunta: primero lo que más caro sale
        static readonly string[][] t = {
            new[] { "frenomano", "Freno de mano", "el freno de mano" }, new[] { "traccion", "Tracción 4x4", "la tracción 4x4" }, new[] { "diferencial", "Diferencial", "el diferencial" },
            new[] { "servofreno", "Servofreno", "el servofreno" }, new[] { "suspension", "Suspensión", "la suspensión" }, new[] { "neumaticos", "Presión de los neumáticos", "el control de los neumáticos" },
            new[] { "climatizador", "Climatizador", "el climatizador" }, new[] { "palanca", "Palanca de cambios", "la palanca de cambios" }, new[] { "volante", "Columna del volante", "la columna del volante" },
            new[] { "electrica", "Distribución eléctrica", "la distribución eléctrica" }, new[] { "enlace", "Enlace entre computadoras", "el enlace entre computadoras" }, new[] { "adblue", "AdBlue", "el AdBlue" },
            new[] { "estacionamiento", "Ayuda para estacionar", "la ayuda para estacionar" }, new[] { "camara", "Cámara delantera", "la cámara delantera" }, new[] { "radar", "Radar delantero", "el radar delantero" }, new[] { "puntociego", "Radar de punto ciego", "el radar de punto ciego" }, new[] { "puntociego2", "Radar de punto ciego, el otro lado", "el radar de punto ciego del otro lado" }, new[] { "carroceria2", "Carrocería, la segunda", "la segunda computadora de la carrocería" },
            new[] { "luces", "Luces", "las luces" }, new[] { "puertas", "Puertas", "las puertas" }, new[] { "porton", "Portón", "el portón" }, new[] { "puertaizq", "Puerta izquierda", "la puerta izquierda" }, new[] { "puertader", "Puerta derecha", "la puerta derecha" }, new[] { "faroizq", "Faro izquierdo", "el faro izquierdo" }, new[] { "faroder", "Faro derecho", "el faro derecho" }, new[] { "asientos", "Asientos", "los asientos" }, new[] { "techo", "Techo", "el techo" },
            new[] { "radio", "Radio y pantalla", "la radio" }, new[] { "telematica", "Conexión a internet", "la conexión a internet" },
            new[] { "hibrido", "Sistema híbrido", "el sistema híbrido" }, new[] { "bateriahibrida", "Batería híbrida", "la batería híbrida" }, new[] { "cargador", "Cargador", "el cargador" } };
        public const string Otra = "otra ";      // una que contestó y no está en la lista: «otra 7B0»

        public static readonly List<string> Orden = new List<string>(Array.ConvertAll(t, delegate(string[] x) { return x[0]; }));
        public static bool EsDeSiempre(string tipo) { return Array.IndexOf(DeSiempre, tipo) >= 0; }
        // Las que paran y doblan el auto, y el airbag: si están fallando ahora, va en rojo
        public static bool DeSeguridad(string tipo) { return Array.IndexOf(new[] { "frenos", "direccion", "airbag", "frenomano", "servofreno" }, tipo) >= 0; }
        // Las demás (radio, cámara, puertas...): sus fallas viejas se cuentan todas juntas, así no tapan a las que importan
        static readonly string[] importan = { "frenomano", "servofreno", "traccion", "diferencial", "suspension", "palanca", "hibrido", "bateriahibrida" };
        public static bool DeComodidad(string tipo) { return !EsDeSiempre(tipo) && Array.IndexOf(importan, tipo) < 0; }
        public static bool EsVieja(ModuloLeido m) { return m.Errores.Count > 0 && DeComodidad(m.Tipo) && !m.Errores.Exists(delegate(ErrorModulo e) { return e.Ahora; }); }
        // En qué tarjeta va lo que dijo cada una (ver Repaso.cs). donde: su nombre, en minúsculas
        public static string Tarjeta(string donde)
        {
            foreach (var x in new[] { "servofreno|frenos", "luces|carroceria" /* a «Luces» van solo los códigos que nombran una luz */, "climatizador|carroceria", "puerta|carroceria", "faro|carroceria", "carrocería|carroceria", "portón|carroceria", "asientos|carroceria", "techo|carroceria", "distribución eléctrica|carroceria", "ayuda para estacionar|carroceria" }) if (donde.StartsWith(x.Split('|')[0], StringComparison.Ordinal)) return x.Split('|')[1]; return "red";
        }
        public static string Nombre(string tipo)
        {
            if (tipo == "ultimoservice") return "Tablero (último service)";
            if (tipo.StartsWith(Otra, StringComparison.Ordinal)) return "Otra computadora (" + tipo.Substring(Otra.Length) + ")";
            foreach (var x in t) if (x[0] == tipo) return x[1]; return tipo;
        }
        public static string Articulo(string tipo)
        {
            if (tipo == "ultimoservice") return "el tablero, en el último service";
            if (tipo.StartsWith(Otra, StringComparison.Ordinal)) return "otra computadora";
            foreach (var x in t) if (x[0] == tipo) return x[2]; return tipo;
        }

        // Lo que una computadora dice de sí misma (22 F1 97). Solo lo que no tiene dos sentidos: TCM es la caja en unas marcas y la tracción en otras
        static readonly string[][] sellama = { new[] { "ABS", "frenos" }, new[] { "ESP", "frenos" }, new[] { "ESC", "frenos" }, new[] { "VSC", "frenos" }, new[] { "EPS", "direccion" }, new[] { "AIRBAG", "airbag" }, new[] { "SRS", "airbag" }, new[] { "BCM", "carroceria" }, new[] { "TPMS", "neumaticos" }, new[] { "EPB", "frenomano" }, new[] { "HVAC", "climatizador" }, new[] { "CLUSTER", "tablero" }, new[] { "METER", "tablero" } };
        public static string TipoPorNombre(string dice)
        {
            string s = (dice ?? "").ToUpperInvariant(); var partes = s.Split(new[] { ' ', '-', '_', '/', '.', ',' }, StringSplitOptions.RemoveEmptyEntries); string r = "";
            foreach (var x in sellama) foreach (var p in partes) if (p == x[0]) { if (r.Length > 0 && r != x[1]) return ""; r = x[1]; } return r;
        }

        // Las de la llave, el inmovilizador y la alarma: se sabe dónde están, y a propósito no se les habla
        static readonly Dictionary<string, string> llaves = new Dictionary<string, string> { { "ford", "731 751" }, { "landrover", "731" }, { "hyundai", "7A5" }, { "subaru", "7B4 7C1" }, { "nissan", "799 750" }, { "renault", "799 750" }, { "smart", "799 750" }, { "mazda", "731" }, { "mercedes", "612 68B" }, { "fiat", "600" } };
        public static bool EsLlave(string familia, string pide) { string s; return llaves.TryGetValue(familia ?? "", out s) && Array.IndexOf(s.Split(' '), pide) >= 0; }

        // A qué número se le habla a la que contestó con ese. En cada marca la cuenta es otra; si no se sabe cuál es, lo más común. Después se comprueba hablándole
        public static string PideDe(string familia, string contesta, string vin = "")
        {
            if (contesta.Length == 8 && contesta.StartsWith("18DAF1", StringComparison.Ordinal)) return "18DA" + contesta.Substring(6) + "F1";
            int n; if (contesta.Length != 3 || !int.TryParse(contesta, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out n)) return "";
            var d = ModulosDb.De(familia, vin).Find(delegate(DireccionModulo x) { return x.Contesta == contesta; }); if (d != null) return d.Pide;
            if (n >= 0x7E8 && n <= 0x7EF) return (n - 8).ToString("X3");
            int menos = familia == "vw" ? 0x6A : familia == "nissan" || familia == "renault" || familia == "smart" ? 0x20 : familia == "mitsubishi" ? 1 : 8; return n - menos < 0x700 ? "" : (n - menos).ToString("X3");
        }
        // En estas marcas el número de la respuesta no sale de una cuenta, o las demás van por otros contactos: preguntarles a todas juntas no sirve
        public static bool SirveATodas(string familia) { return Array.IndexOf(new[] { "bmw", "psa", "gm" }, familia) < 0; }

        // Las marcas donde se vieron autos con el motor en números largos y otras computadoras en números cortos, o al revés (OBDb: Clio 2019 a 2024, Qashqai 2021, Outlander 2022, Clase E 2017, XC40 2023)
        static readonly string[] mezclan = { "renault", "nissan", "mitsubishi", "mercedes", "volvo" };
        public static bool Mezcla(string familia) { return Array.IndexOf(mezclan, familia) >= 0; }
    }

    // A quién se le preguntó y qué pasó
    public class Preguntada
    {
        public string Tipo = "", Pide = "", Como = "", Por = "";      // Como: leida · contesto · callada · nose · Por: si fue de otra forma, cuál
        public string Nombre { get { return ModulosDb.Nombre(Tipo); } }
        public bool Hablo { get { return Como == "leida" || Como == "contesto"; } }
        public string Texto { get { return Nombre + " (" + Pide + "): " + (Como == "leida" ? "se leyó" : Como == "contesto" ? "contestó, sin dar sus fallas" : Como == "callada" ? "no contestó" : "no se le pudo preguntar") + (Por.Length > 0 ? ", " + Por : ""); } }
    }

    public partial class LectorModulos
    {
        // Una pregunta de cada clase, una sola vez, para saber si está. Si dice algo, aunque sea que no, se la lee como a las demás
        public ModuloLeido Tantear(DireccionModulo d)
        {
            var r = new ModuloLeido { Tipo = d.Tipo, Ecu = d.Contesta, Certeza = d.Certeza, Ficha = d.Id };
            if (!Entrar(d.Pide, d.Contesta)) return NoSePudo(r);
            bool mal = false;
            foreach (var p in new[] { "22F190", "19020D" }) { if (Pedir(p, d.Contesta).Count > 0 || elm.UltimaNegada || elm.EcusPendientes.Count > 0) return Leer(d, true); mal |= elm.UltimaLectura == Lectura.Fallo; }
            if (mal) { r.Fallo = true; r.Detalle = "No se entendió lo que contestó."; } else { r.Estado = "nocontesta"; r.Detalle = "No contesta: muchos autos no la tienen."; }
            return r;
        }

        // Cómo se pedían las fallas antes de la norma de ahora (ISO 14230). Ya dijo que la de ahora no la entiende; no se le abre nada. Falso: así tampoco
        // Toyota: la dirección, los frenos y el tablero de 2006 a 2013 dicen que no a la de ahora y a la 18; su programa oficial se las pide con 13 81 (ISO 14230-3, leer códigos). Lo vio el autor de OBDScanner (MIT) en un Pontiac Vibe 2009, que es un Corolla
        static readonly string[] DeAntes = { "1800FF00", "1802FF00", "17FF00" }, DeToyota = { "1381", "1800FF00" };
        bool LeerDeAntes(DireccionModulo d, ModuloLeido r)
        {
            var rep = elm.Canal as CanalRepetido; bool negada, mal; if (!elm.EsCan || d.Familia == "renault" || d.Familia == "nissan" || d.Familia == "gm") return false;      // esas marcas tienen su propio idioma (Idiomas.cs)
            foreach (var p in d.Familia == "toyota" ? DeToyota : DeAntes)
            {
                if (rep != null && !rep.Tiene(p)) continue;      // las lecturas de antes no lo preguntaban
                var l = LeerErrores(d.Contesta, p, out negada, out mal);
                if (l != null) { r.Estado = "ok"; r.Kwp = true; r.Certeza = "dudoso"; r.Nota = "Contestó con la norma de antes, a probar"; r.Errores = l; r.Detalle = l.Count == 0 ? "Sin fallas" : l.Count == 1 ? "1 falla" : l.Count + " fallas"; return true; }
                if (!negada && !mal) return false;      // se quedó callada: no se insiste
            }
            return false;
        }

        // Números largos en un auto con el motor en cortos, o al revés. Es la misma línea a la misma velocidad: cambia el largo del número y nada más
        static readonly string[] Largos = { "ATSP7" }, Cortos = { "ATSP6" };
        public bool PasarAOtraForma()
        {
            if ((elm.Protocolo != 6 && elm.Protocolo != 7) || AdaptadorNoPuede || comoLinea.Length > 0) return false;
            var como = elm.Protocolo == 6 ? Largos : Cortos; Recordar(); elm.Extendida = false; elm.Configuracion = null; int no = 0;
            if (!Ok(como[0], ref no) && !Ok(como[0], ref no)) return false;
            eraProtocolo = elm.Protocolo; elm.Protocolo = como == Largos ? 7 : 6; comoLinea = como; return true;
        }

        // Una sola pregunta para todas juntas, «¿cuántas fallas tenés?» y «¿en qué charla estás?» (las dos contestan en un solo pedazo), como se le pregunta siempre al motor. Así lo hace Pleiades (MIT)
        // en un Subaru Forester 2022. Devuelve a qué número hablarle y con cuál contestó. Con el motor apagado: entre las que contestan puede estar el airbag
        public List<string[]> QuienEsta(string familia)
        {
            var r = new List<string[]>(); if (!elm.EsCan || AdaptadorNoPuede || !MotorApagado || comoLinea.Length > 0) return r;
            Despedir(); Recordar(); elm.Extendida = false; quien = aQuien = ""; buscando = true; elm.Configuracion = null; int no = 0;
            foreach (var c in elm.Es29Bits ? new[] { "ATCFC0", "ATAT0", "ATST32", "ATCF18DAF100", "ATCM1FFFFF00", "ATCP18", "ATSHDB33F1" } : new[] { "ATCFC0", "ATAT0", "ATST32", "ATCF700", "ATCM700", "ATSH7DF" }) if (!Ok(c, ref no) && !Ok(c, ref no)) return r;
            foreach (var p in new[] { "1901FF", "22F186" })
            {
                // Se escucha menos de un segundo y se corta: en una red con mucho movimiento el adaptador no terminaría nunca
                bool eco; if (!SoloLee(p)) continue;
                foreach (var m in elm.ArmarMensajes(Elm.Renglones(elm.Suelta(p, 900, null), p, out eco), p))
                {
                    if (!Elm.Corresponde(m, p) || r.Exists(delegate(string[] x) { return x[1] == m.Ecu; })) continue;
                    string pide = LasDemas.PideDe(familia, m.Ecu, obd.ChasisActual); if (pide.Length > 0) { r.Add(new[] { pide, m.Ecu }); contestaron.Add(pide); }
                }
            }
            return r;
        }

        // Cómo se llama a sí misma (22 F1 97). "": no lo dice
        public string SeLlama(string contesta)
        {
            bool igual; var d = Dato("22F197", contesta, out igual); if (d == null || !igual) return ""; var s = new StringBuilder(); foreach (byte b in d) if (b >= 32 && b < 127) s.Append((char)b);
            string t = s.ToString().Trim(); return t.Length < 2 || t.Trim(t[0]).Length == 0 ? "" : t.Length > 24 ? t.Substring(0, 24) : t;
        }
    }

    public partial class Obd
    {
        // ¿Está en la lectura guardada? Las de antes no les preguntaban a tantas. Con un auto de verdad, siempre sí
        internal static bool SeLePregunto(CanalRepetido reg, string pide)
        {
            if (reg == null) return true; int dos = pide.IndexOf(':'); return dos > 0 ? reg.SeGrabo("ATCEA" + pide.Substring(dos + 1)) : reg.SeGrabo("ATSH" + (pide.Length == 8 ? pide.Substring(2) : pide));
        }
        readonly HashSet<string> calladas = new HashSet<string>();      // en esta conexión, las que no contestaron
        // «Leer todo» no vuelve a llamar a las que ya se sabe que no están
        bool NoEsta(string familia, DireccionModulo d)
        {
            var reg = elm.Canal as CanalRepetido; if (d.Nueva && !SeLePregunto(reg, d.Pide)) return true; if (familia == "psa" && d.Nueva && d.Pide[0] == '7' && calladas.Contains("752")) return true;
            return calladas.Contains(d.Pide) && (d.Otra || !LasDemas.EsDeSiempre(d.Tipo));
        }
        void Anotar(Revision rv, string pide, ModuloLeido m, string por)
        {
            if (m.Estado == "nocontesta" && !m.FaltoSaludo) calladas.Add(pide); else if (m.Contesto) calladas.Remove(pide);
            rv.Preguntadas.RemoveAll(delegate(Preguntada x) { return x.Pide == pide && x.Tipo == m.Tipo; });
            rv.Preguntadas.Add(new Preguntada { Tipo = m.Tipo, Pide = pide, Por = por, Como = m.Estado == "ok" ? "leida" : m.Contesto ? "contesto" : m.Estado == "nocontesta" ? "callada" : "nose" });
        }
        static bool Callo(Revision rv, string pide) { return rv.Preguntadas.Exists(delegate(Preguntada x) { return x.Pide == pide && x.Como == "callada"; }) && !rv.Preguntadas.Exists(delegate(Preguntada x) { return x.Pide == pide && x.Hablo; }); }
        // Peugeot y Citroën: las de número 7xx salen por 6 y 14 solo en los nuevos. Si la carrocería no contestó por ahí, las demás tampoco están
        static bool PorOtrosContactos(Revision rv, DireccionModulo d) { return rv.Familia == "psa" && d.Pide[0] == '7' && d.Tipo != "carroceria" && !rv.Modulos.Exists(delegate(ModuloLeido m) { return m.Tipo == "carroceria" && m.Contesto; }); }

        // Las que no son de siempre, con una pregunta corta. Cada tanto se vuelve a mirar que el auto siga parado. Falso: hay que dejar de preguntar
        bool LeerLasDemas(Revision rv, LectorModulos lector, List<DireccionModulo> dirs, List<DatoKm> kms, HashSet<string> leidos, Action<string, int> avisar)
        {
            var reg = elm.Canal as CanalRepetido; if (!rv.Modulos.Exists(delegate(ModuloLeido m) { return m.Contesto && m.Idioma.Length == 0; })) return true;      // si ninguna de las de siempre habla así, estas tampoco
            var l = new List<DireccionModulo>(); foreach (var tipo in LasDemas.Orden) foreach (var d in dirs) if (d.Tipo == tipo && d.Idioma.Length == 0 && lector.MismaForma(d.Pide) && SeLePregunto(reg, d.Pide) && !PorOtrosContactos(rv, d)) l.Add(d);
            for (int i = 0, van = 0; i < l.Count; i++)
            {
                var d = l[i]; if (rv.Modulos.Exists(delegate(ModuloLeido x) { return x.Tipo == d.Tipo && x.Contesto; }) || rv.Modulos.Exists(delegate(ModuloLeido x) { return x.Ecu == d.Contesta && x.Contesto; })) continue;
                avisar("Preguntándoles a las demás computadoras: " + ModulosDb.Nombre(d.Tipo).ToLowerInvariant() + "...", 96);
                if (van++ % 5 == 0 && !SigueParado(rv, lector)) return false;
                var m = lector.Tantear(d); if (lector.AdaptadorNoPuede) return true;
                Sumar(rv, lector, d, m, "", kms, leidos);
            }
            return true;
        }
        void Sumar(Revision rv, LectorModulos lector, DireccionModulo d, ModuloLeido m, string por, List<DatoKm> kms, HashSet<string> leidos)
        {
            Anotar(rv, d.Pide, m, por); int i = rv.Modulos.FindIndex(delegate(ModuloLeido x) { return x.Tipo == d.Tipo; }); if (!m.Contesto) return;
            if (m.Errores.Count > 0) lector.Detallar(m.Errores, d.Contesta, rv.Familia);
            foreach (var e in m.Errores) e.Info = CodigosDb.Buscar(e.Codigo, rv.Familia);
            if (i < 0) rv.Modulos.Add(m); else if (!rv.Modulos[i].Contesto) rv.Modulos[i] = m; else return;
            foreach (var k in kms) if (k.Pide == d.Pide && (!m.Kwp || k.Pedido.StartsWith("21", StringComparison.Ordinal))) LeerKm(rv, lector, k, leidos);
        }
        bool SigueParado(Revision rv, LectorModulos lector)
        {
            if (!lector.Salir()) { rv.ModulosFallo = true; rv.ModulosPorque = "El motor dejó de contestar en el medio. Desconectá y volvé a conectar."; return false; }
            bool sabe; if (!SeMueve(out sabe) && sabe) return true; rv.ModulosPorque = SeMovia; rv.ModulosFallo = true; return false;
        }

        // El mismo auto, con los números de la otra forma: solo las que todavía no contestaron, y solo en las marcas donde se vio
        bool LeerOtraForma(Revision rv, LectorModulos lector, List<DireccionModulo> dirs, List<DatoKm> kms, HashSet<string> leidos, Action<string, int> avisar)
        {
            if (!LasDemas.Mezcla(rv.Familia) || (elm.Protocolo != 6 && elm.Protocolo != 7)) return true; var reg = elm.Canal as CanalRepetido; bool cortos = elm.Protocolo == 7;
            var l = new List<DireccionModulo>(); var orden = new List<string>(OrdenModulos); orden.AddRange(LasDemas.Orden);
            foreach (var tipo in orden) foreach (var d in dirs) if (d.Tipo == tipo && d.Idioma.Length == 0 && d.Pide.IndexOf(':') < 0 && (d.Pide.Length == 3) == cortos && (!cortos || d.Pide[0] == '7') && SeLePregunto(reg, d.Pide) && !rv.Modulos.Exists(delegate(ModuloLeido m) { return m.Tipo == tipo && m.Contesto; })) l.Add(d);
            // Los números cortos de menos de 700 no: en los autos nuevos las computadoras los usan para hablar entre ellas
            if (l.Count == 0) return true; int mudas = 0, van = 0; bool hablo = false;
            for (int i = 0; i < l.Count; i++)
            {
                var d = l[i]; if (rv.Modulos.Exists(delegate(ModuloLeido m) { return m.Tipo == d.Tipo && m.Contesto; })) continue;
                if (!hablo && !LasDemas.EsDeSiempre(d.Tipo)) break;      // si ninguna de las de siempre contestó así, este auto no los mezcla
                avisar("Preguntando de otra forma: " + ModulosDb.Nombre(d.Tipo).ToLowerInvariant().Replace("abs", "ABS") + "...", 96);
                if (van % 5 == 0 && !SigueParado(rv, lector)) return false;
                if (van++ % 5 == 0 && !lector.PasarAOtraForma()) return true;
                var m2 = lector.Tantear(d); if (lector.AdaptadorNoPuede) return true;
                if (m2.Contesto) hablo = true; else if (!hablo && ++mudas >= 6) break;
                Sumar(rv, lector, d, m2, cortos ? "con números cortos" : "con números largos", kms, leidos);
            }
            return SigueParado(rv, lector);
        }

        // ¿Quedó alguna que no está en la lista? Con el motor apagado. En las marcas que la app no conoce, es la única manera de llegar a algo más que el motor
        void LeerLasQueContestan(Revision rv, LectorModulos lector, Action<string, int> avisar)
        {
            var reg = elm.Canal as CanalRepetido; if (!LasDemas.SirveATodas(rv.Familia) || lector.AdaptadorNoPuede || (reg != null && !reg.SeGrabo("1901FF"))) return;
            if (!SigueParado(rv, lector)) return;
            if (!EstaApagado()) { if (!EsRegistro && !rv.Modulos.Exists(delegate(ModuloLeido m) { return m.Contesto; }) && (rv.ModulosPorque == MarcaSinLista || (rv.ModulosPorque.Length == 0 && ModulosDb.De(rv.Familia).Count <= 3))) rv.ModulosPorque = ApagarloParaBuscar; return; }      // en las marcas con lista ya se probó todo lo que se conoce: no vale la pena pedir que lo apaguen
            avisar("Mirando si hay alguna otra computadora...", 97);
            lector.MotorApagado = true; var hay = lector.QuienEsta(rv.Familia); if (!lector.Salir() || hay.Count == 0) return;
            foreach (var h in hay)
            {
                string pide = h[0], contesta = h[1]; if (contesta == EcuMotor || LasDemas.EsLlave(rv.Familia, pide)) continue;
                var ya = rv.Preguntadas.Find(delegate(Preguntada x) { return x.Pide == pide; }); if (ya != null && ya.Hablo) continue;
                var c = ModulosDb.De(rv.Familia, ChasisActual).Find(delegate(DireccionModulo x) { return x.Pide == pide; }); if (c != null && c.Tipo == "airbag") continue;      // el airbag se lee aparte
                var d = c ?? new DireccionModulo { Familia = rv.Familia, Tipo = LasDemas.Otra + contesta, Pide = pide, Contesta = contesta, Certeza = "probable", Fuentes = "uds" };
                if (!lector.MismaForma(pide)) continue; var m = lector.Tantear(d); if (lector.AdaptadorNoPuede) break; if (!m.Contesto) { Anotar(rv, pide, m, "preguntándoles a todas"); continue; }
                string dice = lector.SeLlama(contesta), tipo = c != null ? "" : LasDemas.TipoPorNombre(dice); if (dice.Length > 0) m.Nota = "Dice llamarse «" + dice + "»"; if (tipo == "airbag") { m.Tipo = tipo; if (rv.Airbag == null) rv.Airbag = m; foreach (var e in m.Errores) e.Info = CodigosDb.Buscar(e.Codigo, rv.Familia); Anotar(rv, pide, m, "preguntándoles a todas"); continue; }
                if (tipo.Length > 0 && !rv.Modulos.Exists(delegate(ModuloLeido x) { return x.Tipo == tipo && x.Contesto; })) { m.Tipo = tipo; rv.Modulos.RemoveAll(delegate(ModuloLeido x) { return x.Tipo == tipo; }); }
                if (c == null) m.Ficha = "norma:Computadoras que contestan a la norma OBD-II";
                foreach (var e in m.Errores) e.Info = CodigosDb.Buscar(e.Codigo, rv.Familia); Anotar(rv, pide, m, "preguntándoles a todas");
                rv.Modulos.RemoveAll(delegate(ModuloLeido x) { return x.Tipo == m.Tipo && !x.Contesto; }); rv.Modulos.Add(m);
            }
        }
        // No hay una lista para este auto, o no se sabe qué auto es: lo único que queda es preguntarles a todas juntas. Si una da el chasis, ya se sabe a quién más preguntarle
        public const string MarcaSinLista = "Todavía no sabemos preguntarles a las computadoras de esta marca.", ApagarloParaBuscar = "A las demás computadoras de este auto se las busca con el motor apagado y el contacto puesto.";
        void BuscarSinLista(Revision rv, Action<string, int> avisar)
        {
            string era = rv.ModulosPorque; var lector = new LectorModulos(this);
            try { LeerLasQueContestan(rv, lector, avisar); } finally { if (!lector.Salir()) { rv.ModulosFallo = true; rv.ModulosPorque = "Después de preguntarles, el motor no volvió a contestar. Desconectá y volvé a conectar."; } }
            if (rv.Airbag == null && !rv.Modulos.Exists(delegate(ModuloLeido m) { return m.Contesto; })) return;
            var con = rv.Modulos.Find(delegate(ModuloLeido m) { return m.Vin.Length == 17 && !m.VinDudoso; });
            if (rv.Vin.Length == 0 && con != null) { PonerChasisHallado(rv, con.Vin, con.EnTexto); Reconocer(rv); }
            // Si sigue sin saberse qué auto es, se lo sigue pidiendo
            string f = ModulosDb.FamiliaDe(rv.Auto, rv.Marca); if (rv.ModulosPorque == era && (f.Length > 0 || era == MarcaSinLista)) { rv.ModulosPorque = ""; rv.ModulosFallo = false; }
            if (rv.Familia.Length == 0 && f.Length > 0 && !rv.ModulosFallo && ModulosDb.De(f).Count > 0) { PreguntarModulos(rv, avisar, true); rv.Modulos.RemoveAll(delegate(ModuloLeido m) { return m.Tipo.StartsWith(LasDemas.Otra, StringComparison.Ordinal) && rv.Modulos.Exists(delegate(ModuloLeido x) { return x != m && x.Ecu == m.Ecu && x.Contesto; }); }); }
        }

        // Después de hablar con todas, ¿el motor anotó algo que antes no tenía? Hasta ahora no pasó nunca: si pasa, hay que saberlo
        void MirarSiAparecio(Revision rv)
        {
            if (EsRegistro || rv.Modulos.Count == 0 || rv.ModulosFallo || rv.FaltaLeer.Contains("las fallas guardadas") || rv.FaltaLeer.Contains("las fallas pendientes")) return;
            var antes = new HashSet<string>(); foreach (var c in rv.Codigos) antes.Add(c.Codigo);
            var a = FallasDelMotor(); a.RemoveAll(antes.Contains); if (a.Count == 0) return;
            var b = FallasDelMotor(); rv.FallasNuevas = a.FindAll(b.Contains);      // dos veces: un código mal leído no alcanza
        }

        // El código del motor, en los que lo dan: por la norma (09 0D) y en Volkswagen (22 F1 AD, «Engine Code Letters»). Sirve para compararlo con la cédula
        void LeerCodigoMotor(Revision rv, LectorModulos lector)
        {
            var reg = elm.Canal as CanalRepetido; if (rv.Familia != "vw" || !lector.MismaForma("7E0") || (reg != null && !reg.SeGrabo("7E0>22F1AD")) || !lector.Entrar("7E0", "7E8")) return;
            bool igual; var d = lector.Dato("22F1AD", "7E8", out igual); if (d == null || !igual) return; var s = new StringBuilder(); foreach (byte x in d) if (x > 32 && x < 127) s.Append((char)x);
            string t = s.ToString().ToUpperInvariant(); if (t.Length < 3 || t.Length > 4) return; foreach (char c in t) if (c < 'A' || c > 'Z') return; if (t.Trim(t[0]).Length == 0) return; rv.CodigoMotor = t;
        }
        void LeerSerieMotor(Revision rv)
        {
            if (elm.Canal is CanalRepetido) return;      // en lo guardado está tapado, como el chasis
            var m = elm.Pedir("0900", 2500).Find(delegate(Mensaje x) { return x.Ecu == EcuMotor && !x.Danado && x.Datos.Length >= 6; });
            if (m == null || (m.Datos[m.Datos.Length - 3] & 0x08) == 0) return;      // no anuncia que lo tenga
            string t = LeerTextoModo9(0x0D); if (t.Length >= 5 && t.Length <= 20 && t.Trim(t[0]).Length > 0 && t == LeerTextoModo9(0x0D)) rv.SerieMotor = t;
        }
    }
}

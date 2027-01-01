// MCKAY CARSCAN - VwViejos: los Volkswagen, Audi, Seat y Škoda de antes, por el contacto 7. SOLO LEE.
// Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE).
// Cada computadora se despierta con su número, muy despacio (5 bits por segundo), y ella dice cuál de dos idiomas habla:
//  · KWP1281: se dicen todo de a un byte, y cada byte hay que confirmárselo antes de que mande el que sigue.
//  · KWP2000: mensajes enteros, como los otros autos viejos.
// Un ELM327 no puede mandar un byte solo: hace falta un chip STN (el del vLinker FS), que tiene un comando para eso (STPX) desde su versión 4.2.
// De dónde sale: Caruspex (MIT, Copyright (c) 2026 SenseiIssei), stn_kline.rs, kwp1281.rs y kwp2000.rs. Ellos lo probaron en un Audi A4 de 2007 con un OBDLink EX. Los comandos del chip están
// en el «OBDLink Family Reference and Programming Manual». Que el grupo 2 del tablero trae los km lo dice la tabla de VAG-COM para el Golf IV y el Bora (1J0-920-xx6). Falta verlo con esta app en un auto.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Threading;

namespace McKayCarScan
{
    public partial class LectorModulos
    {
        // Lo único que se le puede pedir a una que habla de a un byte: las fallas (07), un grupo de datos (29), seguir (09) y terminar (06).
        // Nunca borrar (05), mover piezas (04), ajustar (28, 21, 22, 2A) ni entrar con clave (2B)
        const byte PideFallas = 0x07, PideGrupo = 0x29, Sigo = 0x09, Termino = 0x06;
        public static bool BloqueSoloLee(byte titulo) { return titulo == PideFallas || titulo == PideGrupo || titulo == Sigo || titulo == Termino; }

        bool linea7;                      // el adaptador quedó armado para hablar así: al salir hay que devolverlo como estaba
        bool charla7;                     // hay una charla abierta con una de estas
        bool deAUno;                      // esa charla es de a un byte
        bool juntos;                      // el chip acepta varios comandos en un renglón, separados con |
        int cuenta;                       // el número del último bloque
        byte a7;                          // a quién van dirigidos los mensajes enteros
        public string Presenta7 = "";     // lo que dijo de ella al despertarse
        public bool Oyo7;                 // alguna contestó algo, aunque después no se haya podido seguir

        void Pausa7(int ms) { if (!elm.Canal.EsRegistro && !elm.Canal.EsSimulado) Corte.Esperar(ms); }
        static bool Impar(int b) { int n = 0; while (b != 0) { n += b & 1; b >>= 1; } return (n & 1) == 1; }

        // Deja el adaptador listo. Falso: no tiene los comandos (los clones y los ELM327)
        bool Armar7()
        {
            if (linea7) return true; if (AdaptadorNoPuede) return false; if (!obd.EsStn) { AdaptadorNoPuede = true; return false; }
            Recordar(); elm.Extendida = false; elm.Configuracion = null; cortada = true; linea7 = true; int no = 0; elm.Comando("ATPC", 1000);
            if (!Ok("STP22", ref no) && !Ok("STP22", ref no)) { AdaptadorNoPuede = no >= 2; return false; }
            foreach (var c in new[] { "ATAL", "ATAT0", "STIAT0", "ATSW00" }) Ok(c, ref no); var j = elm.Comando("ATE0|ATL0", 1000); juntos = j.Count == 2 && j.TrueForAll(delegate(string x) { return x == "OK"; }); return true;
        }
        // Todo lo que se le cambió, como viene de fábrica. Después se le manda lo de siempre
        void Desarmar7()
        {
            if (!linea7) return; Cerrar7(); linea7 = false; elm.Configuracion = null;
            foreach (var c in new[] { "ATPC", "STPCB1", "STIAT1", "STPTRQ56", "STIP1X20", "STIP45", "STPBR10400", "ATIIA33" }) elm.Comando(c, 1000);
            elm.Comando("ATD", 1500); foreach (var c in antes) elm.Comando(c, 1000); elm.Configuracion = antes;
        }

        // La despierta a esa velocidad. 0: no contestó · 1: habla de a un byte · 2: mensajes enteros · -1: contestó, pero no se entiende (suele ser la velocidad)
        int Despertar7(int numero, int baudios)
        {
            int no = 0; elm.Comando("ATPC", 1000); string bps = "STPBR" + baudios.ToString(CultureInfo.InvariantCulture);
            foreach (var c in new[] { "STP22", "ATKW0", "ATIIA" + (Impar(numero) ? numero : numero | 0x80).ToString("X2"), bps, "STPCB0" }) if (!Ok(c, ref no) && !Ok(c, ref no)) return 0;
            Pausa7(400);
            var r = elm.Comando("ATSI", 7000); if (!r.TrueForAll(delegate(string x) { return !Elm.EsError(x) && x.IndexOf("ERROR", StringComparison.OrdinalIgnoreCase) < 0; })) return 0;
            Oyo7 = true; var k = System.Text.RegularExpressions.Regex.Match(elm.ComandoTexto("ATKW", 1000), "1: ?([0-9A-Fa-f]{2}).*2: ?([0-9A-Fa-f]{2})"); if (!k.Success) return -1;
            int k1 = Convert.ToInt32(k.Groups[1].Value, 16), k2 = Convert.ToInt32(k.Groups[2].Value, 16); if (!Impar(k2)) return -1;
            k1 &= 0x7F; k2 &= 0x7F; int que = k1 == 1 && (k2 == 0x0A || k2 == 0x05) ? 1 : k1 == 0x6B || k1 == 0x0F || k1 == 0x6D || k1 == 0x6E || k2 == 0x0F ? 2 : -1; if (que < 0) return -1;
            // Ella ya está esperando que le contesten: si se puede, todo de una vez; si no, primero lo que no puede faltar
            var cambia = new[] { "STP21", bps, "STPCB0" }; var ritmo = que == 1 ? new[] { "STPTRQ0", "STIP1X3", "STIP40" } : new[] { "STPTRQ56", "STIP1X20", "STIP45" };
            if (juntos) { var j = elm.Comando(string.Join("|", cambia) + "|" + string.Join("|", ritmo), 1500); return j.Count >= 3 && j[0] == "OK" && j[1] == "OK" && j[2] == "OK" ? que : -1; }
            foreach (var c in cambia) if (!Ok(c, ref no)) return -1;
            foreach (var c in ritmo) if (!Ok(c, ref no) && c == "STPTRQ0") Ok("STPTRQ1", ref no);
            return que;
        }

        // --- De a un byte (KWP1281) --------------------------------------------------------------------------------------
        // Manda un byte y espera el que vuelve. -1: no volvió nada, o no fue uno solo
        int Byte7(int manda, int ms)
        {
            int va = -1; foreach (var l in elm.Comando("STPX D:" + (manda & 255).ToString("X2") + ",R:1,T:" + ms, ms + 1500))
            { if (Elm.EsError(l)) continue; var b = Elm.Hex(l); if (b == null || b.Length != 1 || va >= 0) return -1; va = b[0]; }
            return va;
        }
        // Lee un bloque entero, ya sabiendo su largo, y confirma cada byte. null: se cortó o no cierra
        byte[] Bloque7(int largo, out int titulo)
        {
            titulo = -1; if (largo < 3 || largo > 255) return null;
            int c = Byte7(~largo, 1100); if (c < 0) return null; if (c == largo && !empezo7) { c = Byte7(~largo, 1100); if (c < 0) return null; }      // la primera vez, el largo puede llegar recién ahora
            empezo7 = true; cuenta = c; int t = Byte7(~c, 1100);
            for (int i = 0; t == largo && i < 32; i++) { if (Byte7(~t, 1100) != c) return null; t = Byte7(~c, 1100); }      // hay unas que arrancan el bloque de nuevo
            if (t < 0) return null; var d = new byte[largo - 3]; int ultimo = t;
            for (int i = 0; i < d.Length; i++) { ultimo = Byte7(~ultimo, 1100); if (ultimo < 0) return null; d[i] = (byte)ultimo; }
            if (Byte7(~ultimo, 1100) != 3) return null; titulo = t; return d;
        }
        bool empezo7;
        // Manda un bloque. Devuelve el largo del que contesta, que llega justo después del último byte. -1: no lo tomó
        int Mandar7(byte titulo, params byte[] datos)
        {
            if (!BloqueSoloLee(titulo)) throw new InvalidOperationException("La app solo lee: no manda el bloque " + titulo.ToString("X2"));
            cuenta = (cuenta + 1) & 255; var l = new List<byte> { (byte)(datos.Length + 3), (byte)cuenta, titulo }; l.AddRange(datos);
            foreach (var b in l) if (Byte7(b, 1100) != (~b & 255)) return -1;
            return Byte7(3, titulo == Termino ? 60 : 1100);
        }
        // Todos los bloques que manda hasta decir que terminó. Falso: se cortó
        bool Juntar7(int largo, List<KeyValuePair<int, byte[]>> todo)
        {
            for (int i = 0; i < 24; i++) { int t; var d = Bloque7(largo, out t); if (d == null) return false; if (t == Sigo) return true; todo.Add(new KeyValuePair<int, byte[]>(t, d)); if ((largo = Mandar7(Sigo)) < 0) return false; }
            return false;
        }
        List<ErrorModulo> Fallas7()
        {
            var l = new List<KeyValuePair<int, byte[]>>(); int n = Mandar7(PideFallas); if (n < 0 || !Juntar7(n, l)) return null; var r = new List<ErrorModulo>();
            foreach (var x in l) { if (x.Key != 0xFC || x.Value.Length % 3 != 0) return null; r.AddRange(FallasDeAUno(x.Value)); } return r;
        }
        // De a tres: número (2) y cómo está. El bit de arriba dice que va y viene; si no, está ahora
        public static List<ErrorModulo> FallasDeAUno(byte[] d)
        {
            var r = new List<ErrorModulo>(); for (int i = 0; d != null && i + 2 < d.Length; i += 3) { int n = d[i] << 8 | d[i + 1]; if (n == 0 || n == 0xFFFF) continue; var e = new ErrorModulo { Codigo = CodigoVw(n), Estado = (d[i + 2] & 0x80) != 0 ? 0x08 : 0x09 }; if (!r.Exists(delegate(ErrorModulo y) { return y.Clave == e.Clave; })) r.Add(e); } return r;
        }
        // El grupo 2 del tablero. Puede venir entero (E7), o primero los títulos (02) y en el pedido siguiente los números (F4)
        byte[] titulos7;                  // los manda una sola vez en cada charla
        double Km7()
        {
            for (int i = 0; i < 3; i++)
            {
                int n = Mandar7(PideGrupo, 2), t; if (n < 0) return double.NaN; var d = Bloque7(n, out t); if (d == null) return double.NaN;
                if (t == 0x02) { titulos7 = d; continue; }
                return KmDeGrupo(t, d, titulos7);
            }
            return double.NaN;
        }
        public static double KmDeGrupo(int titulo, byte[] d, byte[] titulos)
        {
            if (titulo == 0xE7 && d.Length >= 3) return KmVw(new byte[] { 0x61, 0x02, d[0], d[1], d[2] });
            return titulo == 0xF4 && titulos != null && titulos.Length >= 2 && d.Length >= 1 ? KmVw(new byte[] { 0x61, 0x02, titulos[0], titulos[1], d[0] }) : double.NaN;
        }

        // --- Mensajes enteros (KWP2000) ----------------------------------------------------------------------------------
        byte[] Entero7(string pedido, int ms)
        {
            if (!SoloLee(pedido) && !(Permiso && (pedido == "1089" || pedido == "82"))) return null;
            var p = Elm.Hex(pedido); var m = new List<byte> { (byte)(0x80 | p.Length), a7, 0xF1 }; m.AddRange(p); int s = 0; foreach (var b in m) s += b; m.Add((byte)s); string hex = BitConverter.ToString(m.ToArray()).Replace("-", ""); byte[] bien = null;
            for (int vez = 0; vez < 3 && bien == null; vez++)
            {
                bool espere = false; foreach (var d in Mensajes7(elm.Comando("STPX D:" + hex + ",T:" + ms, ms + 4000)))
                {
                    if (d.Length > 2 && d[0] == 0x7F && d[1] == p[0]) { if (d[2] == 0x78) { espere = true; continue; } return d; }
                    if (d.Length > 0 && d[0] == p[0] + 0x40 && (p[0] != 0x21 || (d.Length > 1 && d[1] == p[1]))) bien = d;
                }
                if (!espere) break; ms = 5000;
            }
            return bien;
        }
        // Lo que llegó, partido en mensajes. El que no cierra con su suma no se usa, y lo que sigue tampoco: ya no se sabe dónde empieza
        public static List<byte[]> Mensajes7(List<string> lineas)
        {
            var t = new List<byte>(); foreach (var l in lineas) { if (Elm.EsError(l)) continue; var b = Elm.Hex(l); if (b != null) t.AddRange(b); }
            var r = new List<byte[]>(); int i = 0;
            while (t.Count - i >= 5)
            {
                if ((t[i] & 0xC0) != 0x80) break; int n = t[i] & 0x3F, cab = 3; if (n == 0) { n = t[i + 3]; cab = 4; } if (n == 0 || i + cab + n >= t.Count) break;
                int s = 0; for (int k = 0; k < cab + n; k++) s += t[i + k]; if ((s & 255) != t[i + cab + n]) break; r.Add(t.GetRange(i + cab, n).ToArray()); i += cab + n + 1;
            }
            return r;
        }

        // --- Una computadora entera --------------------------------------------------------------------------------------
        bool Abrir7(int numero)
        {
            Presenta7 = ""; empezo7 = false; cuenta = 0; titulos7 = null;
            int que = 0; int[] vel = numero == 3 ? new[] { 10400, 9600 } : new[] { 9600, 10400 };      // los frenos suelen ser los más rápidos
            for (int i = 0; i < vel.Length && que <= 0; i++) { if (i > 0) Pausa7(que < 0 ? 5500 : 2600); que = Despertar7(numero, vel[i]); }      // si algo dijo, cree que la charla sigue: hay que darle más tiempo
            if (que <= 0) return false; charla7 = true; deAUno = que == 1;
            if (deAUno)
            {
                // Lo primero que manda es quién es. El largo de ese bloque lo toma el adaptador al despertarla: es siempre 15 (12 letras). Si no fuera, el bloque no cierra y se deja
                var l = new List<KeyValuePair<int, byte[]>>(); if (!Juntar7(0x0F, l)) { charla7 = false; return false; }
                var sb = new StringBuilder(); foreach (var x in l) if (x.Key == 0xF6) sb.Append(TextoDe(x.Value)); Presenta7 = sb.ToString(); return true;
            }
            // El tablero y los frenos atienden en otro número que el que los despierta (visto en un Audi A4 y un Audi TT)
            foreach (byte a in numero == 0x17 ? new byte[] { 0x17, 0x61 } : numero == 3 ? new byte[] { 0x03, 0x28 } : new[] { (byte)numero }) { a7 = a; var d = Entero7("1089", 1200); if (d == null) continue; if (d[0] == 0x50) return true; break; }
            Cerrar7(); return false;
        }
        static string TextoDe(byte[] d) { var s = new StringBuilder(); foreach (var b in d) { char c = (char)(b & 0x7F); if (c < 0x20 || c > 0x7E) return new string('.', d.Length); s.Append(c); } return s.ToString(); }
        // El tablero que tiene el inmovilizador adentro dice el chasis cuando se presenta: «WVWZZZ1JZ5W000001     VWZ7Z0...». Se toma solo si es de esta marca y después viene eso o un blanco
        public static string ChasisDe(string presenta)
        {
            foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(presenta ?? "", "(?=([A-HJ-NPR-Z0-9]{17})( |$|VWZ|AUZ|SEZ|SKZ))"))
            { string v = m.Groups[1].Value; if (ModulosDb.Familia(Vin.Fabricante(v)) == "vw") return v; }
            return "";
        }
        void Cerrar7() { if (!charla7) return; charla7 = false; if (deAUno) Mandar7(Termino); else Entero7("82", 300); }

        ModuloLeido LeerVwViejo(DireccionModulo d)
        {
            KmCanal = double.NaN; var r = Empezar(d); if (!PuedeAbrir(d)) return r; Oyo7 = false;
            if (!Armar7()) return NoSePudo(r); int numero = Convert.ToInt32(d.Pide.Substring(3), 16);
            if (!Abrir7(numero)) { if (Oyo7) { Con(r, d, null); r.Fallo = true; r.Detalle = "Contesta, pero no se le entendió."; } return r; }
            List<ErrorModulo> l = null, a = null; bool roto = false;
            try
            {
                for (int vez = 0; vez < 3 && l == null; vez++)
                {
                    List<ErrorModulo> b; if (deAUno) b = Fallas7(); else { var x = Entero7("1802FF00", 1200); if (x != null && x[0] == 0x7F) break; b = FallasVw(x); }
                    if (b == null) { roto = true; if (deAUno) { charla7 = false; break; } continue; } if (a != null && Mismos(a, b)) l = b; a = b;      // de a uno, si se perdió un byte ya no se sabe por dónde va
                }
                if (d.Tipo == "tablero" && charla7) { double k = KmTablero7(); if (k > 0 && k == KmTablero7()) KmCanal = k; string v = ChasisDe(Presenta7); if (v.Length == 17) r.Vin = v; }
            }
            finally { Cerrar7(); }
            Con(r, d, l); if (l == null && roto) { r.Fallo = true; r.Detalle = "Contesta, pero las fallas no llegaron bien."; } return r;
        }
        // El auto que no contesta de ninguna otra forma (ver Obd.LeerVwMudo): se lee y se suelta sin preguntarle nada más al motor
        internal ModuloLeido LeerSuelta(string tipo, string numero) { return LeerVwViejo(new DireccionModulo { Familia = "vw", Idioma = "vwviejo", Tipo = tipo, Pide = "K7:" + numero, Contesta = numero, Certeza = "dudoso", Fuentes = "caruspex" }); }
        internal void Soltar7() { if (!adentro) return; Desarmar7(); adentro = false; elm.Configuracion = antes; }
        double KmTablero7() { return !charla7 ? double.NaN : deAUno ? Km7() : KmVw(Entero7("2102", 1200)); }
    }

    // Lo que se pudo sacar de un Volkswagen viejo que no contesta de la forma de todos los autos
    public class VwMudo
    {
        public readonly List<ModuloLeido> Modulos = new List<ModuloLeido>(); public double Km = double.NaN; public string Vin = "";
        public bool Hablo { get { return Modulos.Exists(delegate(ModuloLeido m) { return m.Contesto; }); } }
        public string Texto()
        {
            if (!Hablo) return "Tampoco contestó así. Fijate que el contacto esté puesto y que la ficha haya entrado bien."; var es = new CultureInfo("es-AR"); var l = new List<string>();
            l.Add(double.IsNaN(Km) ? "Km: el tablero no los dio." : "Km que tiene guardados el tablero: " + Km.ToString("N0", es) + " (los da de a 10). Comparalos con los que marca.");
            if (Vin.Length == 17) l.Add("Chasis que tiene guardado: " + Vin + ". Comparalo con la cédula.");
            foreach (var m in Modulos)
            {
                string q = ModulosDb.Nombre(m.Tipo) + ": "; if (!m.Contesto) { l.Add(q + "no contestó."); continue; } if (m.Estado != "ok") { l.Add(q + m.Detalle); continue; }
                var c = new List<string>(); foreach (var e in m.Errores) c.Add(e.Codigo + (e.Info != null && e.Info.Conocido ? " (" + e.Info.Titulo + ")" : "") + (e.Ahora ? ", está ahora" : "")); l.Add(q + (c.Count == 0 ? "sin fallas guardadas." : string.Join("; ", c.ToArray()) + "."));
            }
            l.Add("Es una forma nueva de leer y está a probar: tomalo como una pista."); return string.Join("\n", l.ToArray());
        }
    }

    public partial class Obd
    {
        // El motor de muchos Volkswagen de antes no contesta la norma, pero sus computadoras hablan su propio idioma. Solo si la persona lo pide, con el motor apagado: sin el motor no se puede
        // comprobar por sus vueltas, así que se mira la tensión (con el alternador cargando pasa de 13,2 V)
        public VwMudo LeerVwMudo(Action<string, int> avisar)
        {
            if (avisar == null) avisar = delegate { }; SoloAdaptador = true; Conectar(avisar); if (!EsStn) throw new Exception("Este adaptador no puede hablar así: hace falta uno como el vLinker FS.");
            double v; string t = (Voltaje ?? "").Replace("V", "").Trim(); if (double.TryParse(t, NumberStyles.Float, CultureInfo.InvariantCulture, out v) && v > 13.2) throw new Exception(SigueEnMarcha);
            elm.Protocolo = 3; elm.Configuracion = new List<string> { "ATE0", "ATL0", "ATS1", "ATH1", "ATAT1", "ATSP0" };
            var r = new VwMudo(); var lector = new LectorModulos(this) { MotorApagado = true, Permiso = true }; int n = 0, calladas = 0;
            try
            {
                foreach (var x in new[] { "tablero:17", "motor:01", "frenos:03", "carroceria:09" })
                {
                    var p = x.Split(':'); avisar("Probando con " + (p[0] == "motor" ? "el motor" : p[0] == "tablero" ? "el tablero" : p[0] == "frenos" ? "los frenos" : "la carrocería") + "...", 30 + 15 * n++); var m = lector.LeerSuelta(p[0], p[1]); if (lector.AdaptadorNoPuede) throw new Exception("Este adaptador no puede hablar así: hace falta uno como el vLinker FS.");
                    foreach (var e in m.Errores) e.Info = CodigosDb.Buscar(e.Codigo, "vwviejo"); r.Modulos.Add(m); if (p[0] == "tablero") r.Km = lector.KmCanal; if (m.Vin.Length == 17) r.Vin = m.Vin;
                    if (!m.Contesto && ++calladas >= 2 && !r.Hablo) break;
                }
            }
            finally { lector.Soltar7(); }
            avisar("Listo", 100); return r;
        }
    }
}

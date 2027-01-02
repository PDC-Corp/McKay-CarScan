// MCKAY CARSCAN - Cinta: separa una lectura guardada en preguntas, y dice cómo salió cada una
// Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE).
//
// De cada pregunta se sabe a quién se le hizo, por qué línea, a qué hora, en qué renglón del archivo está y qué pasó:
//   contestó · dijo que no · se quedó callada · falló el adaptador. Lo que no está en el archivo no se preguntó: eso no se inventa nunca.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace McKayCarScan
{
    // De peor a mejor: cuando se preguntó varias veces vale la mejor
    public enum Caso { NoSePregunto = 0, Adaptador = 1, Callo = 2, DijoQueNo = 3, Contesto = 4 }

    public class Intercambio
    {
        public string Archivo = "", Linea = "", Pide = "", Contesta = "", Pedido = "", Crudo = "";      // Pide: a quién. "": a todas a la vez
        public int Renglon, Motivo; public double Seg, Tardo; public DateTime Hora;
        public Caso Caso; public byte[] Datos = new byte[0]; public bool Danada;
        public string Motor = "";        // apagado · marcha · "": todavía no se sabía
        public bool EnMarcha { get { return Motor == "marcha"; } }
        public bool Tapado;              // contestó, y acá no se ve qué: la app lo tapó porque es el chasis, o venía pegado a él
        public bool DeCharla;            // se le preguntó charlando con Claude, y no al copiarlo
        public bool Despierta;           // se quedó callada, pero antes y después contestó otras cosas: es así como dice que eso no lo tiene
        public string Clave { get { return Contesta + "|" + Pedido; } }
        // ¿Se sabe qué contesta a esto? Es lo que hace falta para poder repetirlo
        public bool Copiada { get { return Caso == Caso.Contesto || Caso == Caso.DijoQueNo || (Caso == Caso.Callo && Despierta); } }
        public string Hexa { get { return BitConverter.ToString(Datos).Replace("-", ""); } }
        // Lo que dijo, sin repetir la pregunta
        public byte[] Dato { get { int s = Math.Min(Datos.Length, Pedido.Length / 2); return Elm.Sub(Datos, s, Datos.Length - s); } }
        public static string Nombre(Caso c, bool despierta)
        {
            switch (c) { case Caso.Contesto: return "contestó"; case Caso.DijoQueNo: return "dijo que no"; case Caso.Callo: return despierta ? "se quedó callada, estando despierta" : "se quedó callada"; case Caso.Adaptador: return "falló el adaptador"; }
            return "no se le preguntó";
        }
    }

    public class Cinta
    {
        public readonly List<Intercambio> Todo = new List<Intercambio>();
        public readonly List<double> Tensiones = new List<double>();
        readonly List<KeyValuePair<DateTime, double>> cargas = new List<KeyValuePair<DateTime, double>>(); string motorAhora = "";      // la tensión, cada vez que se midió con el motor en marcha
        public List<double> CargasDesde(DateTime d) { var l = new List<double>(); foreach (var x in cargas) if (x.Key >= d) l.Add(x.Value); return l; }
        public string Archivo = "", Version = ""; public bool Simulada; public DateTime Empezo = DateTime.MinValue, Termino = DateTime.MinValue;
        public bool Revisada;            // tiene la revisión entera

        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        public static Cinta Leer(string ruta)
        {
            string t; using (var f = new StreamReader(new FileStream(ruta, FileMode.Open, FileAccess.Read, FileShare.ReadWrite), Encoding.UTF8)) t = f.ReadToEnd();
            if (!t.StartsWith(Registrador.Encabezado, StringComparison.Ordinal)) throw new Exception("Ese archivo no es una lectura de McKay CarScan.");
            return DeTexto(t, Path.GetFileName(ruta));
        }

        // Cómo está puesto el adaptador en cada momento: de eso depende a quién va la pregunta
        class Estado
        {
            public int Prot; public string Cab = "", Ext = "", Cp = "", Cra = "", Linea = ""; public bool Sola, Suelto;
            public void DeCero() { Cab = Ext = Cp = Cra = ""; Sola = Suelto = false; }
            public string Pide { get { return Cab.Length == 0 ? "" : Ext.Length > 0 ? Cab + ":" + Ext : Cab; } }
            public string ParaMi { get { return Cab == "750" ? Ext : "F1"; } }      // en Toyota, la que contesta pone su propio número
            public string Espera { get { if (Cab.Length == 0) return ""; if (Cra.Length > 0) return Cra + (Ext.Length > 0 ? ":" + ParaMi : ""); return GuionPuente.ConQueContesta(Pide); } }
        }

        static string NombreLinea(int p) { return p >= 1 && p <= 2 ? "J1850" : p >= 3 && p <= 5 ? "K" : p == 6 || p == 7 ? "500" : p == 8 || p == 9 ? "250" : ""; }
        static int PorLaForma(string r)
        {
            foreach (var l0 in r.Split('\r', '\n'))
            {
                var p = l0.Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries); if (p.Length < 4 || Elm.Hex(l0) == null) continue; if (p[0].Length == 3) return 6; if (p[0] == "18" && p[1] == "DA") return 7;
                if (p[0] == "48" && p[1] == "6B") return 3; if (p[1] == "F1" && string.CompareOrdinal(p[0], "80") >= 0) return 5;
            }
            return 0;
        }
        static bool Hexa(string s) { if (s.Length < 2 || s.Length % 2 == 1) return false; foreach (char c in s) if (!Uri.IsHexDigit(c)) return false; return true; }

        public static bool EsDeCharla(string l) { return l.StartsWith("# PUENTE: ", StringComparison.Ordinal) || l.StartsWith("# CHARLA CON CLAUDE: ", StringComparison.Ordinal); }
        public static Cinta DeTexto(string texto, string archivo)
        {
            var g = new Cinta { Archivo = archivo }; var e = new Estado(); bool real = false; DateTime hora = DateTime.MinValue; double base0 = double.NaN; string motor = "", principal = ""; bool charla = false;
            Intercambio va = null; var crudo = new StringBuilder(); bool termino = false; string cmd = ""; double desde = 0, fin = 0; int renglon = 0;
            var elm = new Elm(null); var antes = new List<Intercambio>(); bool arranca = false;
            Action cerrar = delegate
            {
                string r = crudo.ToString(); crudo.Length = 0; if (cmd.Length == 0) return; string c = cmd; cmd = "";
                if (va == null) { g.motorAhora = motor; g.DelAdaptador(c, r, e, g.Termino); return; }
                va.Tardo = Math.Max(0, fin - desde); va.Crudo = r.Trim('\r', '\n', ' ').Replace("\r", " / ");
                bool sinSaber = e.Prot == 0; if (sinSaber) { e.Prot = PorLaForma(r); if (e.Prot == 0) { va = null; return; } if (va.Linea.Length == 0) va.Linea = NombreLinea(e.Prot); }      // mientras el adaptador busca la línea, se la conoce por cómo viene la respuesta
                g.Separar(va, r, termino, elm, e, ref principal, ref motor); va = null; if (sinSaber) e.Prot = 0;
            };
            foreach (var l in texto.Replace("\r\n", "\n").Split('\n'))
            {
                renglon++;
                if (l.Length > 0 && l[0] == '#')
                {
                    if (l.StartsWith("# Versión de la app:", StringComparison.Ordinal)) g.Version = l.Substring(20).Trim().Split(' ')[0];
                    if (l.StartsWith("# Revisión terminada", StringComparison.Ordinal)) g.Revisada = true;
                    if (EsDeCharla(l)) { cerrar(); va = null; charla = !l.StartsWith("# PUENTE: cerrado", StringComparison.Ordinal) && l != "# CHARLA CON CLAUDE: contestó"; } else if (l.StartsWith("# COPIAR: ", StringComparison.Ordinal) || l.StartsWith(Registrador.MarcaConexion, StringComparison.Ordinal)) charla = false;
                    if (l.StartsWith(Arrancada.Empieza, StringComparison.Ordinal)) { cerrar(); va = null; arranca = true; } else if (l.StartsWith(Arrancada.Termina, StringComparison.Ordinal) || l.StartsWith(Registrador.MarcaConexion, StringComparison.Ordinal)) { if (arranca) { cerrar(); va = null; } arranca = false; }
                    if (!l.StartsWith(Registrador.MarcaConexion, StringComparison.Ordinal)) continue;
                    cerrar(); va = null; e = new Estado(); real |= l.Contains("=== REAL"); g.Simulada |= l.Contains("=== SIMULADA"); motor = ""; base0 = double.NaN;
                    var p = l.Split(new[] { " · " }, StringSplitOptions.None); DateTime d; if (p.Length > 1 && DateTime.TryParseExact(p[1].Trim(), "yyyy-MM-dd HH:mm:ss", Inv, DateTimeStyles.None, out d)) { hora = d; if (g.Empezo == DateTime.MinValue) g.Empezo = d; }
                    continue;
                }
                double seg; string signo, tx; if (!CanalRepetido.Partir(l, out seg, out signo, out tx)) continue;
                if (double.IsNaN(base0)) base0 = seg;
                if (signo[0] == '<') { crudo.Append(tx); termino = signo == "<"; fin = seg; continue; }
                if (signo != ">") continue;
                string cual = tx.Replace(" ", "").Replace("\r", "").Replace("\n", "").ToUpperInvariant();
                if (cual.Length == 0) { continue; }      // el espacio con el que se frena una escucha
                cerrar(); va = null; cmd = cual; termino = false; desde = fin = seg;
                if (arranca && Hexa(cual) && !cual.StartsWith("AT", StringComparison.Ordinal)) { cmd = ""; continue; }      // lo que se grabó solo al arrancar está resumido en su renglón: no es que se haya medido el motor en marcha (ver AlArrancar.cs)
                DateTime ahora = hora == DateTime.MinValue ? hora : hora.AddSeconds(Math.Max(0, seg - base0)); if (ahora > g.Termino) g.Termino = ahora;
                if (e.Suelto && Hexa(cual) && !cual.StartsWith("AT", StringComparison.Ordinal)) { cmd = ""; continue; }      // tramas sueltas de un idioma nuevo (ver Idiomas.cs): no son una pregunta como las demás
                bool saludo = cual == "ATFI" || cual == "ATSI";
                if (saludo ? e.Cab.Length > 0 : Hexa(cual) && !cual.StartsWith("AT", StringComparison.Ordinal))
                    va = new Intercambio { DeCharla = charla, Archivo = archivo, Renglon = renglon, Seg = seg, Hora = ahora, Linea = e.Linea.Length > 0 ? e.Linea : NombreLinea(e.Prot), Pide = e.Pide, Contesta = e.Espera, Pedido = saludo ? "saludo" : cual, Motor = motor };
                else Orden(cual, e);
            }
            cerrar(); g.Despiertas(); if (real) g.Simulada = false;
            return g;
        }

        // Lo que cambia a quién se le habla
        static void Orden(string c, Estado e)
        {
            if (c == "ATZ" || c == "ATWS") { e.DeCero(); e.Prot = 0; e.Linea = ""; }
            else if (c == "ATD") e.DeCero();
            else if (c.StartsWith("ATSP", StringComparison.Ordinal) || c.StartsWith("ATTP", StringComparison.Ordinal))
            {
                e.Linea = ""; e.Ext = ""; e.Cra = ""; string x = c.Substring(4).TrimStart('A'); if (c == "ATSPB" || c == "ATSPA" || c == "ATSPC") { e.Prot = 6; e.Linea = "50"; }
                else { int n; e.Prot = x.Length == 1 && int.TryParse(x, out n) ? n : 0; }
            }
            else if (c == "STP53") { e.Prot = 6; e.Linea = "3/11"; }
            else if (c.StartsWith("STP3", StringComparison.Ordinal)) { e.Prot = 6; e.Linea = "500"; e.Cab = e.Ext = e.Cra = ""; }
            else if (c.StartsWith("STPBR", StringComparison.Ordinal)) { int n; if (e.Linea != "3/11" && int.TryParse(c.Substring(5), out n)) e.Linea = (n / 1000).ToString(Inv); }
            else if (c.StartsWith("ATSH", StringComparison.Ordinal))
            {
                string h = c.Substring(4); bool largo = (e.Prot == 7 || e.Prot == 9) && h.Length == 6;
                e.Cab = h == "7DF" || h == "DB33F1" || h == "C233F1" || h == "6833F1" || h == "686AF1" || h == "616AF1" ? "" : largo ? (e.Cp.Length > 0 ? e.Cp : "18") + h : h;
            }
            else if (c == "ATCAF0" || c == "ATCAF1") e.Suelto = c == "ATCAF0";
            else if (c.StartsWith("ATCEA", StringComparison.Ordinal)) e.Ext = c.Substring(5);
            else if (c.StartsWith("ATCP", StringComparison.Ordinal)) e.Cp = c.Substring(4);
            else if (c.StartsWith("ATCRA", StringComparison.Ordinal)) e.Cra = c.Substring(5);
            else if (c == "ATAR" || c.StartsWith("ATCF7", StringComparison.Ordinal) || c.StartsWith("ATCF6", StringComparison.Ordinal) || c.StartsWith("ATCF1", StringComparison.Ordinal)) e.Cra = "";
        }

        void DelAdaptador(string c, string r, Estado e, DateTime cuando)
        {
            r = r.Trim('\r', '\n', ' ');
            if (c == "ATDPN") { int n; string x = r.TrimStart('A'); if (e.Linea.Length == 0 && x.Length == 1 && int.TryParse(x, out n)) e.Prot = n; }
            else if (c == "ATRV") { double v; if (double.TryParse(r.TrimEnd('V', 'v'), NumberStyles.Float, Inv, out v) && v > 5 && v < 20) { Tensiones.Add(v); if (motorAhora == "marcha") cargas.Add(new KeyValuePair<DateTime, double>(cuando, v)); } }
        }

        // «72E 00 00 00 00 00 00 00 00»
        static bool EnCeros(string s) { s = s.Replace(" ", ""); int cab = s.Length % 2 == 1 ? 3 : 8; if (s.Length < cab + 16) return false; for (int i = cab; i < s.Length; i++) if (s[i] != '0') return false; return true; }
        static readonly string[] NoContesta = { "NO DATA", "UNABLE TO CONNECT", "BUS INIT", "ERROR", "BUS ERROR", "FB ERROR" };
        void Separar(Intercambio x, string r, bool termino, Elm elm, Estado e, ref string principal, ref string motor)
        {
            bool eco; var ls = Elm.Renglones(r, x.Pedido, out eco); elm.Protocolo = e.Prot; elm.Extendida = e.Ext.Length > 0; byte yo; elm.ParaMi = byte.TryParse(e.ParaMi, NumberStyles.HexNumber, Inv, out yo) ? yo : (byte)0xF1; elm.Danada = false;
            if (x.Pedido == "saludo") { x.Caso = ls.TrueForAll(delegate(string s) { return !Elm.EsError(s) && s.IndexOf("ERROR", StringComparison.OrdinalIgnoreCase) < 0; }) && termino ? Caso.Contesto : Caso.Callo; Todo.Add(x); return; }
            byte servicio = Convert.ToByte(x.Pedido.Substring(0, 2), 16); bool hubo = false, rara = false;
            foreach (var m in elm.ArmarMensajes(ls, x.Pedido))
            {
                bool si = Elm.Corresponde(m, x.Pedido), no = !si && m.Datos.Length > 1 && m.Datos[0] == 0x7F && m.Datos[1] == servicio; if (!si && !no) { rara = true; continue; }
                var y = (Intercambio)Copia(x); y.Contesta = m.Ecu + (e.Ext.Length > 0 ? ":" + e.ParaMi : ""); y.Datos = m.Datos; y.Danada = m.Danado;
                if (no) { y.Motivo = m.Datos.Length > 2 ? m.Datos[2] : 0x10; y.Caso = y.Motivo == 0x21 || y.Motivo == 0x23 || y.Motivo == 0x78 ? Caso.Callo : Caso.DijoQueNo; }      // ocupada, o «esperá»: no llegó a contestar
                else y.Caso = m.Danado ? Caso.Adaptador : Caso.Contesto;
                if (x.Pide.Length == 0 && (principal.Length == 0 || y.Contesta == "7E8") && (servicio == 1 || servicio == 9)) principal = y.Contesta;
                if (x.Pedido == "010C" && y.Caso == Caso.Contesto && m.Datos.Length >= 4) { motor = (m.Datos[2] * 256 + m.Datos[3]) / 4 > 300 ? "marcha" : "apagado"; y.Motor = motor; }
                Todo.Add(y); hubo = true;
            }
            if (hubo) return;
            // En las lecturas hasta la 0.41 el chasis de un Ford quedaba tapado entero, también el principio de la respuesta: contestó, no falló el adaptador
            if (termino && ls.Count >= 3 && x.Pide.Length > 0 && ls.TrueForAll(delegate(string s) { return EnCeros(s); }))
            {
                int n = x.Pedido.Length / 2; x.Datos = new byte[n + 17]; for (int i = 0; i < n; i++) x.Datos[i] = Convert.ToByte(x.Pedido.Substring(i * 2, 2), 16); x.Datos[0] += 0x40; x.Tapado = true; x.Caso = Caso.Contesto; Todo.Add(x); return;
            }
            if (x.Contesta.Length == 0 && x.Pide.Length == 0) x.Contesta = principal;
            bool callo = termino && !rara && ls.Count > 0; foreach (var s in ls) callo &= Array.Exists(NoContesta, delegate(string n) { return s.StartsWith(n, StringComparison.OrdinalIgnoreCase); });
            x.Caso = callo ? Caso.Callo : Caso.Adaptador; Todo.Add(x);
        }
        static object Copia(Intercambio x) { return new Intercambio { DeCharla = x.DeCharla, Archivo = x.Archivo, Renglon = x.Renglon, Seg = x.Seg, Hora = x.Hora, Tardo = x.Tardo, Linea = x.Linea, Pide = x.Pide, Pedido = x.Pedido, Crudo = x.Crudo, Motor = x.Motor }; }

        // Hay computadoras que a lo que no tienen no contestan nada. Si justo antes y justo después contestaron otra cosa, estaban ahí
        const int Cerca = 14;
        void Despiertas()
        {
            var ultima = new Dictionary<string, int>(); var calladas = new Dictionary<string, List<Intercambio>>();
            for (int i = 0; i < Todo.Count; i++)
            {
                var x = Todo[i]; if (x.Contesta.Length == 0 || x.Pedido == "saludo" || x.Pedido == "81" || x.Pedido == "82") continue;
                string k = x.Pide + ">" + x.Contesta; List<Intercambio> l; if (!calladas.TryGetValue(k, out l)) calladas[k] = l = new List<Intercambio>();
                if (x.Caso == Caso.Contesto || x.Caso == Caso.DijoQueNo)
                {
                    if (ultima.ContainsKey(k) && l.Count <= Cerca) foreach (var y in l) if (y.Caso == Caso.Callo && y.Motivo == 0) y.Despierta = true;
                    l.Clear(); ultima[k] = i;
                }
                else l.Add(x);
            }
        }
    }
}

// MCKAY CARSCAN - Puertos de mentira para las pruebas automáticas (no va dentro de la app)
// Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE).

using System;
using System.Collections.Generic;
using System.IO.Ports;
using System.Text;
using System.Threading;

namespace McKayCarScan
{
    // Un auto virtual al que le llegan mal algunas respuestas: una letra cambiada, cortadas, repetidas, vacías o con error
    public class CanalSucio : ICanal
    {
        readonly AutoVirtual a; readonly Random r; readonly double p; string cola = "", antes = "";
        public int Danos;
        public CanalSucio(string auto, int semilla, double cuanto) { a = AutoVirtual.Crear(auto); a.DemoraMs = 0; r = new Random(semilla); p = cuanto; }
        public string Descripcion { get { return "sucio"; } }
        public bool Termino { get; private set; }
        public bool EsVirtual { get { return false; } }
        public bool EsRegistro { get { return false; } }
        public bool EsSimulado { get { return true; } }
        public void Abrir() { }
        public void Dispose() { }
        public string Vaciar() { cola = ""; return ""; }
        bool oye;
        public string LeerHastaPrompt(int ms)
        {
            if (oye) { bool lleno; string o = a.Oir(ms, out lleno); oye = !lleno; Termino = lleno; return o; }
            string s = cola; cola = ""; int i = s.IndexOf('>'); Termino = i >= 0; return i >= 0 ? s.Substring(0, i) : s;
        }
        public void Escribir(string t)
        {
            if (oye) { oye = false; cola = "\rSTOPPED\r\r>"; return; }      // estaba mostrando la red: cualquier letra lo frena
            string c = t.Trim(), x = a.Responder(c); oye = a.Oyendo; if (oye) return;
            if (!c.StartsWith("AT") && !c.StartsWith("ST") && r.NextDouble() < p) { string y = Ensuciar(x); if (y != x) Danos++; x = y; }
            antes = x; cola = x;
        }
        string Ensuciar(string x)
        {
            const string H = "0123456789ABCDEF"; var b = new StringBuilder(x); int i = r.Next(x.Length);
            switch (r.Next(9))
            {
                case 0: if (Uri.IsHexDigit(x[i])) b[i] = H[r.Next(16)]; return b.ToString();
                case 1: b.Remove(i, 1); return b.ToString().TrimEnd('>') + ">";
                case 2: b.Insert(i, H[r.Next(16)]); return b.ToString();
                case 3: return x.Substring(0, i) + "\r\r>";
                case 4: return "NO DATA\r\r>";
                case 5: return "CAN ERROR\r\r>";
                case 6: return "";
                case 7: return antes.Length > 0 ? antes : x;
                default: { var l = new List<string>(x.Split('\r')); if (l.Count > 1) l.RemoveAt(r.Next(l.Count - 1)); return string.Join("\r", l.ToArray()); }
            }
        }
        // Revisa muchas veces y dice qué salió mal: verde en un auto con fallas, errores que el auto no tiene u otro chasis
        public static List<string> Simular(int veces, double cuanto, out int leidas)
        {
            var mal = new List<string>(); leidas = 0;
            foreach (string auto in new[] { "sano", "fallas", "borrado", "viejo" })
            {
                var o0 = new Obd(new CanalSucio(auto, 1, 0)); o0.Conectar(null); var w = o0.Revisar(null, "", "");
                var son = new HashSet<string>(); foreach (var c in w.Codigos) son.Add(c.Codigo);
                for (int i = 0; i < veces; i++)
                {
                    Revision v;
                    try { var o = new Obd(new CanalSucio(auto, i + 7, cuanto)); o.Conectar(null); v = o.Revisar(null, "", ""); }
                    catch (NullReferenceException e) { mal.Add(auto + " " + i + ": " + e.StackTrace); continue; }
                    catch (ArgumentException e) { mal.Add(auto + " " + i + ": " + e.StackTrace); continue; }
                    catch (FormatException e) { mal.Add(auto + " " + i + ": " + e.StackTrace); continue; }
                    catch (IndexOutOfRangeException e) { mal.Add(auto + " " + i + ": " + e.StackTrace); continue; }
                    catch (Exception) { continue; }     // avisó que no pudo leer: está bien
                    leidas++;
                    if (v.Resultado == "ok" && w.Resultado != "ok") mal.Add(auto + " " + i + ": dio verde");
                    if (w.Resultado == "ok" && v.Resultado == "problema") mal.Add(auto + " " + i + ": dio rojo");
                    foreach (var c in v.Codigos) if (!son.Contains(c.Codigo)) mal.Add(auto + " " + i + ": inventó " + c.Codigo);
                    if (v.Vin.Length == 17 && v.Vin != w.Vin) mal.Add(auto + " " + i + ": otro chasis");
                }
            }
            return mal;
        }
    }

    // Una compu de mentira con varios puertos: dice qué se probó y cuánto se esperó, sin esperar de verdad
    public class CompuFalsa
    {
        public string Adaptador = "";       // en qué puerto está
        public int Velocidad;               // a qué velocidad contesta (0 = cualquiera)
        public bool Lento;                  // tarda más de lo que espera la pasada rápida
        public bool Interrumpido;           // el primer ATI contesta STOPPED
        public string Ocupado = "", Roto = "";
        public List<string> Pruebas = new List<string>();
        public int Espera;
        public int Abiertos;
        public ICanal Crear(string p, int b) { return new Canal { C = this, P = p, B = b }; }
        public ICanal Buscar(Buscador[] quedo, string anterior, int bAnterior, string[] puertos)
        {
            var l = new List<PuertoCom>();
            foreach (var x in puertos) { var a = x.Split('|'); l.Add(new PuertoCom { Nombre = a[0], Dispositivo = a[1], Tipo = PuertoCom.TipoDe(a[1]) }); }
            PuertoCom.Ordenar(l);
            var r = new Registrador();
            r.EmpezarConexion("prueba", true);
            quedo[0] = new Buscador(null, r, Crear);
            return quedo[0].Buscar(l, anterior, bAnterior);
        }

        class Canal : ICanal
        {
            public CompuFalsa C; public string P; public int B;
            string pide = ""; bool abierto;
            public string Descripcion { get { return P; } }
            public bool Termino { get; private set; }
            public bool EsVirtual { get { return false; } }
            public bool EsRegistro { get { return false; } }
            public bool EsSimulado { get { return true; } }
            public void Abrir()
            {
                C.Pruebas.Add(P + "@" + B);
                if (P == C.Ocupado) throw new UnauthorizedAccessException("Acceso denegado");
                if (P == C.Roto) throw new System.IO.IOException("No funciona");
                abierto = true; C.Abiertos++;
            }
            public void Escribir(string t) { pide = t.Trim(); }
            public string LeerHastaPrompt(int ms)
            {
                Termino = false;
                if (P != C.Adaptador || (C.Velocidad != 0 && B != C.Velocidad) || (C.Lento && ms < 1000)) { C.Espera += ms; return P == C.Adaptador && C.Velocidad != 0 && B != C.Velocidad ? "\0\xF8" : ""; }
                Termino = true;
                if (pide != "ATI") return "\r";
                if (C.Interrumpido) { C.Interrumpido = false; return "STOPPED\r\r"; }
                return "ELM327 v1.5\r\r";
            }
            public string Vaciar() { return ""; }
            public void Dispose() { if (abierto) { abierto = false; C.Abiertos--; } }
        }
    }

    // Un adaptador de mentira enchufado en la otra punta de un cable virtual entre dos puertos COM de verdad
    public class ElmEnPuerto : IDisposable
    {
        readonly SerialPort sp;
        readonly AutoVirtual auto;
        volatile bool seguir = true;
        public ElmEnPuerto(string puerto, string idAuto)
        {
            auto = AutoVirtual.Crear(idAuto);
            sp = new SerialPort(puerto, 115200) { ReadTimeout = 200, WriteTimeout = 2000 };
            sp.Open();
            var h = new Thread(Atender) { IsBackground = true };
            h.Start();
        }
        void Atender()
        {
            var sb = new StringBuilder();
            while (seguir)
            {
                try
                {
                    int c = sp.ReadChar();
                    if (c != 13) { sb.Append((char)c); continue; }
                    string r = auto.Responder(sb.ToString());
                    sb.Clear();
                    sp.Write(r);
                }
                catch (TimeoutException) { }
                catch { return; }
            }
        }
        public void Dispose() { seguir = false; try { sp.Close(); } catch { } }
    }

    // Un adaptador con un auto que contesta tarde. interrumpe: como el ELM327 de verdad, si se le habla antes corta con STOPPED;
    // si no, contesta todo en fila, atrasado (como algunos clones).
    public class CanalLento : ICanal
    {
        readonly AutoVirtual auto;
        readonly bool interrumpe;
        readonly Queue<KeyValuePair<long, string>> cola = new Queue<KeyValuePair<long, string>>();
        readonly System.Diagnostics.Stopwatch reloj = System.Diagnostics.Stopwatch.StartNew();
        long libre;
        string buffer = "";
        public Dictionary<string, int> Demoras = new Dictionary<string, int>();        // pedido -> cuánto tarda
        public Dictionary<string, string> Fijas = new Dictionary<string, string>();    // pedido -> respuesta a mano
        public Dictionary<string, Queue<string>> Secuencias = new Dictionary<string, Queue<string>>();   // pedido -> una respuesta distinta cada vez
        public string ApagadoDesde = "";   // desde este pedido el auto no contesta más (cortaron el contacto)
        bool apagado;
        public void Secuencia(string pedido, params string[] rs) { var q = new Queue<string>(); foreach (var x in rs) q.Enqueue(x + "\r\r>"); Secuencias[pedido] = q; }
        public string MudoDesde = "";      // desde este pedido no contesta nunca más
        bool mudo;
        public List<string> Pedidos = new List<string>();
        bool oyendo;
        public CanalLento(string idAuto, bool interrumpe) { auto = AutoVirtual.Crear(idAuto); this.interrumpe = interrumpe; }
        public string Descripcion { get { return "Adaptador lento de prueba"; } }
        public bool Termino { get; private set; }
        public bool EsVirtual { get { return false; } }
        public bool EsRegistro { get { return false; } }
        public bool EsSimulado { get { return true; } }
        public void Abrir() { }
        public void Dispose() { }
        void Juntar() { while (cola.Count > 0 && cola.Peek().Key <= reloj.ElapsedMilliseconds) buffer += cola.Dequeue().Value; }
        public void Escribir(string t)
        {
            string c = t.Trim();
            Pedidos.Add(c);
            if (c.Length > 0 && c == MudoDesde) mudo = true;
            if (mudo) return;
            Juntar();
            long ahora = reloj.ElapsedMilliseconds;
            if (oyendo) { oyendo = false; cola.Clear(); cola.Enqueue(new KeyValuePair<long, string>(ahora + 5, "\rSTOPPED\r\r>")); libre = ahora + 5; return; }      // estaba mostrando la red: cualquier letra lo frena
            if (interrumpe && cola.Count > 0)
            {
                cola.Clear();
                cola.Enqueue(new KeyValuePair<long, string>(ahora + 5, "STOPPED\r\r>"));
                cola.Enqueue(new KeyValuePair<long, string>(ahora + 10, "?\r\r>"));   // el primer carácter se perdió al cortar
                libre = ahora + 10;
                return;
            }
            int d; if (!Demoras.TryGetValue(c, out d)) d = 1;
            string r; if (!Fijas.TryGetValue(c, out r)) { r = auto.Responder(c); if (auto.Oyendo) { oyendo = true; return; } }
            Queue<string> sec; if (Secuencias.TryGetValue(c, out sec) && sec.Count > 0) r = sec.Dequeue();
            if (c == ApagadoDesde) apagado = true;
            if (apagado && !c.StartsWith("AT")) r = "NO DATA\r\r>";
            libre = Math.Max(libre, ahora) + d;
            cola.Enqueue(new KeyValuePair<long, string>(libre, r));
        }
        public string LeerHastaPrompt(int ms)
        {
            long fin = reloj.ElapsedMilliseconds + ms;
            Termino = false;
            if (oyendo) { bool lleno; string o = auto.Oir(ms, out lleno); Thread.Sleep(Math.Min(ms / 8, 200)); oyendo = !lleno; Termino = lleno; return o; }
            while (true)
            {
                Juntar();
                int p = buffer.IndexOf('>');
                if (p >= 0) { string r = buffer.Substring(0, p); buffer = buffer.Substring(p + 1); Termino = true; return r; }
                if (reloj.ElapsedMilliseconds >= fin) { string r = buffer; buffer = ""; return r; }
                Thread.Sleep(1);
            }
        }
        public string Vaciar() { Juntar(); string r = buffer; buffer = ""; return r; }
    }

    // Un auto que arranca con la app ya conectada: cambia la tensión y el adaptador se reinicia (pierde la configuración)
    public class CanalArranque : ICanal
    {
        readonly AutoVirtual auto;
        string cola = "";
        bool eco, cab = true;
        public bool ConAviso;                  // el adaptador avisa con LV RESET
        public string ReiniciaEn = "";         // en qué pedido se reinicia
        public string CortaEn = "";            // en qué pedido el auto deja de contestar un momento
        public string Tension = "12.4V";
        public string NoContesta = "";         // pedido que deja de contestar
        public List<string> Pedidos = new List<string>();
        public CanalArranque(string id) { auto = AutoVirtual.Crear(id); }
        public string Descripcion { get { return "Adaptador de prueba"; } }
        public bool Termino { get { return true; } }
        public bool EsVirtual { get { return false; } }
        public bool EsRegistro { get { return false; } }
        public bool EsSimulado { get { return true; } }
        public void Abrir() { }
        public void Dispose() { }
        public string Vaciar() { cola = ""; return ""; }
        public string LeerHastaPrompt(int ms) { string r = cola; cola = ""; return r.Replace(">", ""); }
        public void Escribir(string t)
        {
            string c = t.Trim();
            Pedidos.Add(c);
            if (c == ReiniciaEn)
            {
                ReiniciaEn = ""; eco = true; cab = false;
                auto.Responder("ATH0");
                if (ConAviso) { cola = "\r\rLV RESET\r\r>"; return; }
            }
            if (c == CortaEn) { CortaEn = ""; cola = "CAN ERROR\r\r>"; return; }
            if (c == "ATE0") { cola = (eco ? "ATE0\r" : "") + "OK\r\r>"; eco = false; return; }
            if (c == "ATH1") cab = true;
            string r = c == "ATRV" ? Tension + "\r\r>" : c == NoContesta ? "NO DATA\r\r>" : auto.Responder(c);
            cola = (eco ? c + "\r" : "") + r;
        }
        public bool ConCabeceras { get { return cab; } }
    }

    // Repite un auto real grabado entero (ci/datos/honda-odyssey-2023.tsv). Lo que no está grabado contesta NO DATA.
    public class CanalGrabado : ICanal
    {
        readonly Dictionary<string, string> d = new Dictionary<string, string>();
        string cola = "";
        public readonly Dictionary<string, string> Fijas = new Dictionary<string, string>();   // para completar o cambiar algo a mano
        public CanalGrabado(string archivo)
        {
            foreach (var l in System.IO.File.ReadAllLines(archivo))
            {
                if (l.Length == 0 || l[0] == '#') continue;
                int i = l.IndexOf('\t');
                d[l.Substring(0, i)] = l.Substring(i + 1).Replace("|", "\r");
            }
        }
        public string Descripcion { get { return "Auto real grabado"; } }
        public bool Termino { get { return true; } }
        public bool EsVirtual { get { return false; } }
        public bool EsRegistro { get { return false; } }
        public bool EsSimulado { get { return true; } }
        public void Abrir() { }
        public void Dispose() { }
        public string Vaciar() { cola = ""; return ""; }
        public string LeerHastaPrompt(int ms) { string r = cola; cola = ""; return r.Replace(">", ""); }
        public void Escribir(string t)
        {
            string c = t.Trim(), v;
            if (c.StartsWith("AT", StringComparison.Ordinal) && !Fijas.ContainsKey(c) && !d.ContainsKey(c)) v = "OK";
            else if (!Fijas.TryGetValue(c, out v) && !d.TryGetValue(c, out v)) v = "NO DATA";
            cola = v + "\r\r>";
        }
    }

    // Contesta a cada pedido con una respuesta leída de un auto real (ci/datos/obdb-lecturas.tsv)
    public class CanalLecturas : ICanal
    {
        readonly string cabecera;              // la computadora que contesta: "7E8" o "18DAF10E"
        string cola = "";
        public string Pedido = "", Respuesta = "";
        public int Protocolo;                  // 0: según la cabecera (CAN de 11 o de 29 bits)
        public string Mapa = "";               // para poner a mano lo que contesta al 0100 (varias computadoras)
        public CanalLecturas(string cabecera) { this.cabecera = cabecera; }
        public string Descripcion { get { return "Lecturas de autos reales"; } }
        public bool Termino { get { return true; } }
        public bool EsVirtual { get { return false; } }
        public bool EsRegistro { get { return false; } }
        public bool EsSimulado { get { return true; } }
        public void Abrir() { }
        public void Dispose() { }
        public string Vaciar() { cola = ""; return ""; }
        public string LeerHastaPrompt(int ms) { string r = cola; cola = ""; return r.Replace(">", ""); }
        public void Escribir(string t)
        {
            string c = t.Trim();
            if (c == "ATZ" || c == "ATI") cola = "ELM327 v1.5\r\r>";
            else if (c == "ATRV") cola = "14.1V\r\r>";
            else if (c == "ATDPN") cola = (Protocolo > 0 ? "A" + Protocolo : cabecera.Length > 3 ? "A7" : "A6") + "\r\r>";
            else if (c.StartsWith("AT", StringComparison.Ordinal)) cola = "OK\r\r>";
            else if (c == Pedido) cola = Respuesta + "\r\r>";
            else if (c == "0100" && Mapa.Length > 0) cola = Mapa + "\r\r>";
            else if (c.Length == 4 && c.StartsWith("01", StringComparison.Ordinal) && Convert.ToInt32(c.Substring(2), 16) % 32 == 0) cola = Separada(cabecera) + " 06 41 " + c.Substring(2) + " FF FF FF FF\r\r>";
            else cola = "NO DATA\r\r>";
        }

        public static string Separada(string h)
        {
            var sb = new System.Text.StringBuilder();
            int i = 0;
            if (!h.StartsWith("18", StringComparison.Ordinal)) { sb.Append(h.Substring(0, 3)); i = 3; }
            for (; i < h.Length; i += 2) { if (sb.Length > 0) sb.Append(' '); sb.Append(h, i, 2); }
            return sb.ToString();
        }

        // Lee cada respuesta por el mismo camino que usa la app y la compara con el valor anotado. Devuelve lo que no coincide.
        public static List<string> Comparar(string archivo, out int bien, out int datos, out int modelos)
        {
            var ci = System.Globalization.CultureInfo.InvariantCulture;
            var mal = new List<string>();
            var vistos = new HashSet<string>();
            var autos = new HashSet<string>();
            bien = 0;
            var canales = new Dictionary<string, CanalLecturas>();
            var obds = new Dictionary<string, Obd>();
            foreach (var linea in System.IO.File.ReadAllLines(archivo))
            {
                if (linea.Length == 0 || linea[0] == '#') continue;
                var p = linea.Split('\t');
                string k = p[1].Substring(0, p[1].StartsWith("18", StringComparison.Ordinal) ? 8 : 3);
                if (!canales.ContainsKey(k)) { canales[k] = new CanalLecturas(k); obds[k] = new Obd(canales[k]); obds[k].Conectar(null); }
                canales[k].Pedido = p[0]; canales[k].Respuesta = Separada(p[1]);
                vistos.Add(p[0]); autos.Add(p[3] + p[4]);
                string leido;
                bool ok;
                if (p[0] == "0101")
                {
                    var m = obds[k].LeerMonitores();
                    leido = m == null ? "nada" : (m.LuzFalla ? "1" : "0") + "/" + m.CantidadCodigos;
                    ok = leido == p[2];
                }
                else
                {
                    int pid = Convert.ToInt32(p[0].Substring(2), 16);
                    var l = obds[k].LeerPid(pid);
                    double esperado = double.Parse(p[2], ci);
                    leido = l.Count == 0 ? "nada" : l[0].Valor.ToString(ci);
                    // El valor anotado viene redondeado
                    ok = l.Count == 1 && Math.Abs(l[0].Valor - esperado) <= Math.Max(0.006, Math.Abs(esperado) * 0.00002);
                }
                if (ok) bien++; else mal.Add(linea.Replace('\t', ' ') + " -> la app lee " + leido);
            }
            datos = vistos.Count; modelos = autos.Count;
            return mal;
        }
    }
}

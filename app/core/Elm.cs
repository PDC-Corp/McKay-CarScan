// MCKAY CARSCAN - Elm: comandos al ELM327 y lectura de las respuestas del auto
// Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE).
// Escrito a partir de las normas públicas (hoja de datos del ELM327, SAE J1979, ISO 15765-4)
// y tomando ideas de python-OBD y pyobd (ver Créditos en la app).

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace McKayCarScan
{
    // Respuesta de una computadora (ECU) del auto: quién contestó y los datos desde el byte de servicio (ej. 41 0C ...)
    public class Mensaje
    {
        public string Ecu;
        public byte[] Datos;
        public bool Danado;    // llegó cortado o le falta un pedazo: lo que trae sirve, pero no está todo
        public override string ToString() { return Ecu + ": " + BitConverter.ToString(Datos).Replace("-", " "); }
    }

    // Leída: contestó · Nada: dijo que no tiene ese dato · Fallo: no se sabe (se cortó, no llegó o llegó dañada)
    public enum Lectura { Leida, Nada, Fallo }

    public class AdaptadorMudo : Exception
    {
        public AdaptadorMudo() : base("El adaptador dejó de contestar. Fijate que esté bien enchufado en el auto y en la compu, y volvé a conectar.") { }
    }

    public class Elm
    {
        readonly ICanal canal;
        public int Protocolo;          // 1..9 según ATDPN (0 = no se sabe)
        public string ProtocoloTexto = "";
        public string Version = "";

        public Elm(ICanal canal) { this.canal = canal; }
        public ICanal Canal { get { return canal; } }
        // Es una lectura guardada, y lo último que se preguntó no se le había preguntado al auto: que no conteste no quiere decir nada
        public bool NoSeSabe { get { var c = canal as CanalRepetido; return c != null && c.FaltoRecien; } }

        public bool EsCan { get { return Protocolo >= 6 && Protocolo <= 9; } }
        public bool Es29Bits { get { return Protocolo == 7 || Protocolo == 9; } }
        public bool Extendida;         // BMW: el primer byte de cada mensaje dice para quién es (F1, nosotros)
        public byte ParaMi = 0xF1;     // cuál es ese byte en lo que contestan. En Toyota es el número de la que contesta (758 40)

        public static string NombreProtocolo(int p)
        {
            switch (p)
            {
                case 1: return "SAE J1850 PWM (Ford viejos)";
                case 2: return "SAE J1850 VPW (GM viejos)";
                case 3: return "ISO 9141-2 (K-line)";
                case 4: return "ISO 14230-4 KWP2000 (K-line, inicio lento)";
                case 5: return "ISO 14230-4 KWP2000 (K-line, inicio rápido)";
                case 6: return "ISO 15765-4 CAN (11 bits, 500 kbps)";
                case 7: return "ISO 15765-4 CAN (29 bits, 500 kbps)";
                case 8: return "ISO 15765-4 CAN (11 bits, 250 kbps)";
                case 9: return "ISO 15765-4 CAN (29 bits, 250 kbps)";
                default: return "Desconocido";
            }
        }

        bool lenta, danada;
        public List<PedidoHecho> Pedidos;   // si no es null, se anota cómo salió cada pedido (durante la revisión)
        // Cómo hay que dejar el adaptador. Si se reinicia (pasa al arrancar el motor, cuando baja la tensión) se le vuelve a mandar todo.
        public List<string> Configuracion;
        public int Reinicios;
        public bool EcoNormal;      // hay clones que repiten el pedido siempre, aunque se les diga que no
        bool configurando, vioEco;
        bool busCaido;
        bool atrasado;   // la última respuesta no terminó: puede llegar mezclada con la del pedido siguiente

        // Manda un comando y devuelve las líneas útiles de la respuesta.
        // El ELM327 siempre termina con '>': hasta que no llega, no se le pregunta otra cosa.
        public List<string> Comando(string cmd, int msEspera)
        {
            var l = ComandoSimple(cmd, msEspera);
            for (int i = 0; i < 3 && Configuracion != null && !configurando && SeReinicio(cmd, l); i++)
            {
                Reinicios++;
                configurando = true;
                try { foreach (var c in Configuracion) ComandoSimple(c, 1000); }
                finally { configurando = false; }
                l = ComandoSimple(cmd, msEspera);
            }
            return l;
        }

        bool SeReinicio(string cmd, List<string> lineas)
        {
            if (vioEco && !EcoNormal) return true;   // recién prendido, el ELM327 repite lo que se le manda
            foreach (var x in lineas)
                if (x.IndexOf("LV RESET", StringComparison.OrdinalIgnoreCase) >= 0 || (x.StartsWith("ELM327", StringComparison.OrdinalIgnoreCase) && cmd != "ATI" && cmd != "ATZ" && cmd != "ATWS")) return true;
            return false;
        }

        List<string> ComandoSimple(string cmd, int msEspera)
        {
            string r;
            if (Corte.Hay) throw new Cortado();
            try
            {
                if (atrasado) PonerseAlDia();
                canal.Vaciar();
                canal.Escribir(cmd + "\r");
                r = canal.LeerHastaPrompt(msEspera);
                if (!canal.Termino && Corte.Hay)
                {
                    // Estaba buscando: con cualquier letra el adaptador para, y queda listo para la próxima
                    Corte.Soltar(); canal.Escribir(" "); canal.LeerHastaPrompt(1500); atrasado = !canal.Termino;
                    throw new Cortado();
                }
                lenta = !canal.Termino;
                if (!canal.Termino) r += canal.LeerHastaPrompt(cmd.StartsWith("AT", StringComparison.OrdinalIgnoreCase) ? 2000 : 6000);   // contesta lento
                atrasado = !canal.Termino;
            }
            catch (AdaptadorMudo) { throw; }
            catch (Cortado) { throw; }
            catch (Exception) { throw new AdaptadorMudo(); }   // se desenchufó (el motivo exacto queda en el registro)
            vioEco = false;
            return Renglones(r, cmd, out vioEco);
        }

        // Lo que contestó el adaptador, en renglones, sin el eco ni lo que dice mientras busca
        internal static List<string> Renglones(string r, string cmd, out bool eco)
        {
            var lineas = new List<string>(); eco = false;
            foreach (var l0 in r.Replace("\n", "\r").Split('\r'))
            {
                string l = l0.Trim();
                if (l.Length == 0) continue;
                if (l.Equals(cmd, StringComparison.OrdinalIgnoreCase)) { eco = true; continue; }   // eco
                if (l.StartsWith("SEARCHING", StringComparison.OrdinalIgnoreCase)) continue;
                if (l.StartsWith("BUS INIT", StringComparison.OrdinalIgnoreCase)) { l = l.Substring(8).Trim(' ', '.', ':'); if (l.Length == 0 || l.StartsWith("OK")) continue; }
                lineas.Add(l);
            }
            return lineas;
        }

        // Se le pregunta quién es y se tira todo lo que llegue antes de esa respuesta: así queda claro qué contesta a qué
        void PonerseAlDia()
        {
            for (int intento = 0; intento < 2; intento++)
            {
                canal.Vaciar();
                canal.Escribir("ATI\r");
                var reloj = System.Diagnostics.Stopwatch.StartNew();
                while (reloj.ElapsedMilliseconds < 5000)
                {
                    string r = canal.LeerHastaPrompt(5000 - (int)reloj.ElapsedMilliseconds);
                    if (!canal.Termino) break;
                    if (Buscador.EsAdaptador(r) || r.TrimEnd().EndsWith("?", StringComparison.Ordinal)) { atrasado = false; return; }
                }
            }
            throw new AdaptadorMudo();
        }

        // Despedida al cerrar: no espera de más, porque puede ser justo que el adaptador ya no esté
        public void Despedirse()
        {
            if (atrasado) return;
            try { canal.Vaciar(); canal.Escribir("ATPC\r"); canal.LeerHastaPrompt(500); } catch { }
        }

        // El adaptador muestra todo lo que pasa por la línea hasta que se le manda una letra.
        // Se frena con un espacio y no con Enter: si justo había terminado solo, un Enter repite el último comando
        public string Oir(string cmd, int ms)
        {
            string r;
            try
            {
                if (atrasado) PonerseAlDia();
                canal.Vaciar();
                canal.Escribir(cmd + "\r");
                r = canal.LeerHastaPrompt(ms);
                if (!canal.Termino) { canal.Escribir(" "); r += canal.LeerHastaPrompt(2500); atrasado = !canal.Termino; }
            }
            catch (AdaptadorMudo) { throw; }
            catch (Exception) { throw new AdaptadorMudo(); }
            return r;
        }

        // Manda una trama suelta y junta lo que llega hasta que alcanza o se acaba el tiempo. Ahí se frena al adaptador con un espacio, para contestarle a la computadora enseguida.
        // basta null: solo se le da tiempo a que salga
        public string Suelta(string trama, int ms, Func<string, bool> basta)
        {
            string r = "";
            if (Corte.Hay) throw new Cortado();
            try
            {
                if (atrasado) PonerseAlDia();
                canal.Vaciar(); canal.Escribir(trama + "\r"); var reloj = System.Diagnostics.Stopwatch.StartNew();
                while (true)
                {
                    r += canal.LeerHastaPrompt(15); if (canal.Termino) return r;
                    if ((basta != null && basta(r)) || reloj.ElapsedMilliseconds >= ms || canal.EsRegistro) break;      // en una lectura guardada ya está todo
                }
                canal.Escribir(" "); r += canal.LeerHastaPrompt(1500); atrasado = !canal.Termino;
            }
            catch (AdaptadorMudo) { throw; }
            catch (Exception) { throw new AdaptadorMudo(); }
            return r;
        }

        public bool VioEco { get { return vioEco; } }

        public string ComandoTexto(string cmd, int msEspera)
        {
            return string.Join(" ", Comando(cmd, msEspera).ToArray());
        }

        static readonly string[] Errores = { "NO DATA", "?", "UNABLE TO CONNECT", "CAN ERROR", "BUS ERROR", "BUS BUSY", "STOPPED", "ERROR", "DATA ERROR", "FB ERROR", "LV RESET", "BUFFER FULL", "ACT ALERT" };

        public static bool EsError(string l)
        {
            foreach (var e in Errores) if (l.StartsWith(e, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        // Cómo salió el último Pedir
        public Lectura UltimaLectura = Lectura.Fallo;

        // Pregunta algo al auto (ej. "010C") y devuelve un mensaje por cada computadora que contestó.
        // Solo devuelve respuestas a ESE pedido: si llega la de otro, se pone al día y pregunta de nuevo.
        public List<Mensaje> Pedir(string pedido, int msEspera)
        {
            bool huboLenta = false, huboDano = false, esperado = false;
            var juntados = new List<Mensaje>();      // lo bueno de los intentos anteriores: un intento peor no lo borra
            byte servicio = Convert.ToByte(pedido.Substring(0, 2), 16);
            EcusPendientes.Clear();
            UltimaNegada = false; HuboDano = false; UltimoMotivo = 0;
            for (int intento = 0; ; intento++)
            {
                var lineas = Comando(pedido, msEspera);
                var buenos = new List<Mensaje>();
                bool ajeno = false, negado = false, limpio = !atrasado;
                huboLenta |= lenta;
                danada = false;
                EcusPendientes.Clear();
                foreach (var m in ArmarMensajes(lineas, pedido))
                {
                    if (Corresponde(m, pedido)) buenos.Add(m);
                    else if (m.Datos.Length > 1 && m.Datos[0] == 0x7F && m.Datos[1] == servicio)
                    {
                        // 7F: "no". Pero 21 (ocupada), 22 (ahora no puede) y 78 (esperá, estoy en eso) no quieren decir que no tenga el dato
                        int motivo = m.Datos.Length > 2 ? m.Datos[2] : 0x10;
                        UltimoMotivo = motivo;
                        if (motivo != 0x21 && motivo != 0x22 && motivo != 0x23 && motivo != 0x78) UltimaNegada = true;
                        if (motivo == 0x21 || motivo == 0x22 || motivo == 0x23 || motivo == 0x78) EcusPendientes.Add(m.Ecu); else negado = true;
                    }
                    else ajeno = true;
                }
                foreach (var m in buenos) EcusPendientes.Remove(m.Ecu);
                if (buenos.Count > 0) busCaido = false;
                else if (intento == 0 && !busCaido && BusCortado(lineas))
                {
                    // Puede ser justo el arranque: las computadoras del auto se apagan un momento. Se espera una sola vez
                    busCaido = true;
                    System.Threading.Thread.Sleep(1500);
                    continue;
                }
                // Se quedan los mensajes nuevos, y de las computadoras que esta vez no contestaron, los de antes
                bool deAntes = false;
                foreach (var j in juntados) if (!buenos.Exists(delegate(Mensaje x) { return x.Ecu == j.Ecu; })) { buenos.Add(j); deAntes = true; }
                bool otraVez = danada && intento == 0;             // llegó algo dañado: se pide una vez más
                if (!otraVez && EcusPendientes.Count > 0 && intento < 3) { otraVez = true; esperado = true; }
                foreach (var l in lineas) if (l.StartsWith("STOPPED", StringComparison.OrdinalIgnoreCase)) ajeno = true;
                if (!otraVez && ajeno && buenos.Count == 0 && intento == 0) { otraVez = true; atrasado = true; }
                if (otraVez)
                {
                    huboDano = huboDano || danada;
                    HuboDano |= danada || EcusPendientes.Count > 0;   // dijo «esperá»: si después se calla, no es que no tenga nada
                    juntados = buenos;
                    if (esperado) System.Threading.Thread.Sleep(400);
                    continue;
                }
                HuboDano |= danada;
                // Dañada: la última vez también llegó mal, o hubo que quedarse con lo del intento dañado
                UltimaDanada = danada || (huboDano && (deAntes || lineas.TrueForAll(EsError))) || buenos.Exists(delegate(Mensaje x) { return x.Danado; });
                if (buenos.Count > 0) { UltimaLectura = Lectura.Leida; Anotar(pedido, UltimaDanada, intento > 0, huboLenta); return buenos; }
                foreach (var l in lineas) if (!negado && !l.StartsWith("NO DATA", StringComparison.OrdinalIgnoreCase)) limpio = false;
                UltimaLectura = limpio && !ajeno && !huboDano && !danada && EcusPendientes.Count == 0 && lineas.Count > 0 ? Lectura.Nada : Lectura.Fallo;
                Anotar(pedido, false, intento > 0, huboLenta);
                if (Pedidos != null) Pedidos[Pedidos.Count - 1].Ajena = ajeno;
                return buenos;
            }
        }

        // Del último Pedir: si lo que devolvió llegó dañado, y qué computadoras dijeron "esperá" y nunca contestaron
        public bool HuboDano;        // en algún intento del último Pedir llegó algo dañado, aunque después haya llegado bien
        public bool UltimaDanada;
        internal bool Danada { get { return danada; } set { danada = value; } }      // para leer una grabación
        public int UltimoMotivo;      // el número con el que dijo que no
        public bool UltimaNegada;     // alguna dijo claramente que no tiene ese dato (distinto de no contestar)
        public readonly HashSet<string> EcusPendientes = new HashSet<string>();

        static bool BusCortado(List<string> lineas)
        {
            foreach (var l in lineas)
                foreach (var e in new[] { "UNABLE TO CONNECT", "CAN ERROR", "BUS ERROR", "ERROR" }) if (l.StartsWith(e, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        void Anotar(string pedido, bool conDano, bool repetida, bool tardo)
        {
            if (Pedidos != null) Pedidos.Add(new PedidoHecho { Pedido = pedido, Como = UltimaLectura, Danada = conDano, Repetida = repetida, Lenta = tardo });
        }

        internal static bool Corresponde(Mensaje m, string pedido)
        {
            byte[] p = Hex(pedido);
            if (p == null || m.Datos.Length < 1 || m.Datos[0] != p[0] + 0x40) return false;
            bool conPid = p.Length > 1 && (p[0] == 1 || p[0] == 2 || p[0] == 6 || p[0] == 9 || p[0] == 0x19 || p[0] == 0x1A || p[0] == 0x21 || p[0] == 0x22);
            if (conPid && (m.Datos.Length < 2 || m.Datos[1] != p[1])) return false;
            return p[0] != 0x22 || (p.Length == 3 && m.Datos.Length > 2 && m.Datos[2] == p[2]);   // el dato tiene dos bytes
        }

        public List<Mensaje> ArmarMensajes(List<string> lineas, string pedido)
        {
            var tramas = new List<KeyValuePair<string, byte[]>>();
            foreach (var l in lineas)
            {
                if (EsError(l))
                {
                    // Un error al lado de datos buenos: a otra computadora se le cortó la respuesta
                    if (!l.StartsWith("NO DATA", StringComparison.OrdinalIgnoreCase) && !l.StartsWith("STOPPED", StringComparison.OrdinalIgnoreCase) && l != "?") danada = true;
                    continue;
                }
                byte[] b = Entera(l) ? Hex(l) : null;
                if (b == null) { danada = true; continue; }   // ej. "7E8 03 41 05 <DATA ERROR"
                if (EsCan)
                {
                    int largoCab = Es29Bits ? 4 : 0;
                    string ecu;
                    byte[] resto;
                    if (!Es29Bits)
                    {
                        // "7E8 06 41 0C ..." -> el primer grupo tiene 3 cifras
                        string[] partes = l.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                        if (partes.Length < 2) { danada = true; continue; }
                        if (partes[0].Length == 3) { ecu = partes[0].ToUpperInvariant(); resto = Hex(string.Join(" ", partes, 1, partes.Length - 1)); }
                        else { ecu = "7E8"; resto = b; }   // sin cabecera
                    }
                    else
                    {
                        if (b.Length < largoCab + 1) { danada = true; continue; }
                        ecu = BitConverter.ToString(b, 0, 4).Replace("-", "");
                        resto = Sub(b, 4, b.Length - 4);
                    }
                    if (resto == null || resto.Length < 1) continue;
                    if (Extendida) { if (resto[0] != ParaMi || resto.Length < 2) continue; resto = Sub(resto, 1, resto.Length - 1); }
                    tramas.Add(new KeyValuePair<string, byte[]>(ecu, resto));
                }
                else
                {
                    // K-line / J1850: 3 bytes de cabecera (prioridad, destino, origen) + datos + suma de control
                    if (b.Length < 5) { danada = true; continue; }
                    // En K-line la suma tiene que cerrar (J1850 usa otra cuenta, que controla el adaptador)
                    if (Protocolo >= 3 && Protocolo <= 5)
                    {
                        int suma = 0;
                        for (int i = 0; i < b.Length - 1; i++) suma += b[i];
                        if ((suma & 255) != b[b.Length - 1]) { danada = true; continue; }
                    }
                    string ecu = b[2].ToString("X2");
                    int cab = (Protocolo == 4 || Protocolo == 5) && (b[0] & 0x80) != 0 && (b[0] & 0x3F) == 0 && b.Length > 5 ? 4 : 3;      // los largos traen la cantidad aparte
                    tramas.Add(new KeyValuePair<string, byte[]>(ecu, Sub(b, cab, b.Length - cab - 1)));
                }
            }
            return EsCan ? UnirIsoTp(tramas) : UnirViejo(tramas, pedido);
        }

        // Si se perdió una cifra en el medio, todo lo que sigue queda corrido: el renglón no sirve
        static bool Entera(string l)
        {
            var p = l.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < p.Length; i++) if (p[i].Length % 2 == 1 && !(i == 0 && p[i].Length == 3)) return p.Length == 1 && p[i].Length > 3;
            return true;
        }

        // ISO-TP: arma los mensajes largos (VIN, varios códigos de falla) que vienen en varias tramas CAN
        List<Mensaje> UnirIsoTp(List<KeyValuePair<string, byte[]>> tramas)
        {
            var res = new List<Mensaje>();
            var largos = new Dictionary<string, int>();
            var armando = new Dictionary<string, List<byte>>();
            var sigue = new Dictionary<string, int>();
            var orden = new List<string>();
            int lleno = Extendida ? 7 : 8;
            foreach (var t in tramas)
            {
                byte[] d = t.Value;
                int tipo = d[0] >> 4;
                if (tipo == 0)
                {
                    int n = d[0] & 0x0F;
                    bool corto = n > d.Length - 1 || n == 0;
                    if (corto) danada = true;
                    if (n == 0 || n > d.Length - 1) n = d.Length - 1;
                    res.Add(new Mensaje { Ecu = t.Key, Datos = Sub(d, 1, n), Danado = corto });
                }
                else if (tipo == 1 && d.Length >= 2)
                {
                    int n = ((d[0] & 0x0F) << 8) | d[1];
                    largos[t.Key] = n;
                    var l = new List<byte>();
                    for (int i = 2; i < d.Length; i++) l.Add(d[i]);
                    armando[t.Key] = l;
                    sigue[t.Key] = d.Length == lleno ? 1 : -1;     // si este pedazo vino corto, lo que sigue quedaría corrido
                    if (!orden.Contains(t.Key)) orden.Add(t.Key);
                }
                else if (tipo == 2 && armando.ContainsKey(t.Key))
                {
                    // En la red de 50 de los Fiat el segundo pedazo viene con el número 0, y no con el 1 como dice la norma (se ve en capturas de otros autos con la misma red)
                    if (Extendida && sigue[t.Key] == 1 && (d[0] & 0x0F) == 0 && armando[t.Key].Count == lleno - 2) sigue[t.Key] = 0;
                    // Falta un pedazo en el medio: se corta ahí. Seguir correría los bytes e inventaría códigos que no existen
                    if ((d[0] & 0x0F) != sigue[t.Key]) { danada = true; sigue[t.Key] = -1; continue; }
                    sigue[t.Key] = d.Length == lleno ? ((d[0] & 0x0F) + 1) & 0x0F : -1;
                    for (int i = 1; i < d.Length; i++) armando[t.Key].Add(d[i]);
                }
                else danada = true;      // un pedazo suelto, o un tipo de trama que acá no puede venir
            }
            foreach (var k in orden)
            {
                var l = armando[k];
                bool corto = l.Count < largos[k];
                if (corto) danada = true;
                int n = Math.Min(largos[k], l.Count);
                res.Add(new Mensaje { Ecu = k, Datos = l.GetRange(0, n).ToArray(), Danado = corto });
            }
            return res;
        }

        // K-line / J1850: los mensajes largos llegan como varias tramas que repiten el servicio
        static List<Mensaje> UnirViejo(List<KeyValuePair<string, byte[]>> tramas, string pedido)
        {
            var porEcu = new Dictionary<string, List<byte[]>>();
            var orden = new List<string>();
            foreach (var t in tramas)
            {
                if (!porEcu.ContainsKey(t.Key)) { porEcu[t.Key] = new List<byte[]>(); orden.Add(t.Key); }
                porEcu[t.Key].Add(t.Value);
            }
            var res = new List<Mensaje>();
            string modo = pedido.Length >= 2 ? pedido.Substring(0, 2) : "";
            foreach (var k in orden)
            {
                var fs = porEcu[k];
                if (fs.Count == 1) { res.Add(new Mensaje { Ecu = k, Datos = fs[0] }); continue; }
                var l = new List<byte>();
                if (modo == "03" || modo == "07" || modo == "0A")
                {
                    l.Add(fs[0][0]);
                    foreach (var f in fs) for (int i = 1; i < f.Length; i++) l.Add(f[i]);
                }
                else if (modo == "09")
                {
                    l.Add(fs[0][0]); l.Add(fs[0].Length > 1 ? fs[0][1] : (byte)0);
                    fs.Sort(delegate(byte[] a, byte[] b) { return (a.Length > 2 ? a[2] : 0).CompareTo(b.Length > 2 ? b[2] : 0); });
                    foreach (var f in fs) for (int i = 3; i < f.Length; i++) l.Add(f[i]);
                }
                else
                {
                    l.AddRange(fs[0]);
                }
                res.Add(new Mensaje { Ecu = k, Datos = l.ToArray() });
            }
            return res;
        }

        public static byte[] Hex(string s)
        {
            var limpio = new StringBuilder();
            foreach (char c in s) { if (Uri.IsHexDigit(c)) limpio.Append(c); else if (c != ' ' && c != ':') return null; }
            string h = limpio.ToString();
            if (h.Length < 2) return null;
            if (h.Length % 2 == 1)
            {
                // cabecera CAN de 3 cifras: "7E8" + datos; se completa con un 0 adelante
                h = "0" + h;
            }
            var b = new byte[h.Length / 2];
            for (int i = 0; i < b.Length; i++) b[i] = byte.Parse(h.Substring(i * 2, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            return b;
        }

        public static byte[] Sub(byte[] b, int desde, int largo)
        {
            if (desde < 0 || largo < 0 || desde > b.Length) return new byte[0];
            largo = Math.Min(largo, b.Length - desde);
            var r = new byte[largo];
            Array.Copy(b, desde, r, 0, largo);
            return r;
        }
    }
}

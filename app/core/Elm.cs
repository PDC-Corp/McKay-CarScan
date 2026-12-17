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
        public override string ToString() { return Ecu + ": " + BitConverter.ToString(Datos).Replace("-", " "); }
    }

    public class Elm
    {
        readonly ICanal canal;
        public readonly List<string> Registro = new List<string>();   // últimas líneas enviadas y recibidas (para "Ver registro")
        public int Protocolo;          // 1..9 según ATDPN (0 = no se sabe)
        public string ProtocoloTexto = "";
        public string Version = "";

        public Elm(ICanal canal) { this.canal = canal; }
        public ICanal Canal { get { return canal; } }

        public bool EsCan { get { return Protocolo >= 6 && Protocolo <= 9; } }
        public bool Es29Bits { get { return Protocolo == 7 || Protocolo == 9; } }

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

        void Anotar(string s)
        {
            lock (Registro)
            {
                Registro.Add(DateTime.Now.ToString("HH:mm:ss.fff") + "  " + s);
                if (Registro.Count > 2000) Registro.RemoveRange(0, 500);
            }
        }

        // Manda un comando y devuelve las líneas útiles de la respuesta
        public List<string> Comando(string cmd, int msEspera)
        {
            canal.Vaciar();
            Anotar("> " + cmd);
            canal.Escribir(cmd + "\r");
            string r = canal.LeerHastaPrompt(msEspera);
            var lineas = new List<string>();
            foreach (var l0 in r.Replace("\n", "\r").Split('\r'))
            {
                string l = l0.Trim();
                if (l.Length == 0) continue;
                if (l.Equals(cmd, StringComparison.OrdinalIgnoreCase)) continue;   // eco
                if (l.StartsWith("SEARCHING", StringComparison.OrdinalIgnoreCase)) continue;
                if (l.StartsWith("BUS INIT", StringComparison.OrdinalIgnoreCase)) { l = l.Substring(8).Trim(' ', '.', ':'); if (l.Length == 0 || l.StartsWith("OK")) continue; }
                Anotar("< " + l);
                lineas.Add(l);
            }
            if (lineas.Count == 0) Anotar("< (sin respuesta)");
            return lineas;
        }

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

        // Pregunta algo al auto (ej. "010C") y devuelve un mensaje por cada computadora que contestó
        public List<Mensaje> Pedir(string pedido, int msEspera)
        {
            var lineas = Comando(pedido, msEspera);
            return ArmarMensajes(lineas, pedido);
        }

        public List<Mensaje> ArmarMensajes(List<string> lineas, string pedido)
        {
            var tramas = new List<KeyValuePair<string, byte[]>>();
            foreach (var l in lineas)
            {
                if (EsError(l)) continue;
                byte[] b = Hex(l);
                if (b == null) continue;
                if (EsCan)
                {
                    int largoCab = Es29Bits ? 4 : 0;
                    string ecu;
                    byte[] resto;
                    if (!Es29Bits)
                    {
                        // "7E8 06 41 0C ..." -> el primer grupo tiene 3 cifras
                        string[] partes = l.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                        if (partes.Length < 2) continue;
                        if (partes[0].Length == 3) { ecu = partes[0].ToUpperInvariant(); resto = Hex(string.Join(" ", partes, 1, partes.Length - 1)); }
                        else { ecu = "7E8"; resto = b; }   // sin cabecera
                    }
                    else
                    {
                        if (b.Length < largoCab + 1) continue;
                        ecu = BitConverter.ToString(b, 0, 4).Replace("-", "");
                        resto = Sub(b, 4, b.Length - 4);
                    }
                    if (resto == null || resto.Length < 1) continue;
                    tramas.Add(new KeyValuePair<string, byte[]>(ecu, resto));
                }
                else
                {
                    // K-line / J1850: 3 bytes de cabecera (prioridad, destino, origen) + datos + suma de control
                    if (b.Length < 5) continue;
                    string ecu = b[2].ToString("X2");
                    tramas.Add(new KeyValuePair<string, byte[]>(ecu, Sub(b, 3, b.Length - 4)));
                }
            }
            return EsCan ? UnirIsoTp(tramas) : UnirViejo(tramas, pedido);
        }

        // ISO-TP: arma los mensajes largos (VIN, varios códigos de falla) que vienen en varias tramas CAN
        static List<Mensaje> UnirIsoTp(List<KeyValuePair<string, byte[]>> tramas)
        {
            var res = new List<Mensaje>();
            var largos = new Dictionary<string, int>();
            var armando = new Dictionary<string, List<byte>>();
            var orden = new List<string>();
            foreach (var t in tramas)
            {
                byte[] d = t.Value;
                int tipo = d[0] >> 4;
                if (tipo == 0)
                {
                    int n = d[0] & 0x0F;
                    if (n == 0 || n > d.Length - 1) n = d.Length - 1;
                    res.Add(new Mensaje { Ecu = t.Key, Datos = Sub(d, 1, n) });
                }
                else if (tipo == 1 && d.Length >= 2)
                {
                    int n = ((d[0] & 0x0F) << 8) | d[1];
                    largos[t.Key] = n;
                    var l = new List<byte>();
                    for (int i = 2; i < d.Length; i++) l.Add(d[i]);
                    armando[t.Key] = l;
                    if (!orden.Contains(t.Key)) orden.Add(t.Key);
                }
                else if (tipo == 2 && armando.ContainsKey(t.Key))
                {
                    for (int i = 1; i < d.Length; i++) armando[t.Key].Add(d[i]);
                }
            }
            foreach (var k in orden)
            {
                var l = armando[k];
                int n = Math.Min(largos[k], l.Count);
                res.Add(new Mensaje { Ecu = k, Datos = l.GetRange(0, n).ToArray() });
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

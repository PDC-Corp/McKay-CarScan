// MCKAY CARSCAN - Canales: cómo se habla con el adaptador (USB/Bluetooth por puerto COM, WiFi por TCP o el auto virtual)
// Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE).
// C# 5 (lo compila el .NET Framework 4 que trae Windows 10 y 11).

using System;
using System.Collections.Generic;
using System.IO.Ports;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace McKayCarScan
{
    public interface ICanal : IDisposable
    {
        string Descripcion { get; }
        void Abrir();
        void Escribir(string texto);
        // Lee hasta el '>' del ELM327 o hasta que pase el tiempo. Devuelve lo leído (sin el '>').
        string LeerHastaPrompt(int milisegundos);
        // Si la última lectura terminó con el '>' (falso: se acabó el tiempo y la respuesta puede estar cortada)
        bool Termino { get; }
        // Tira lo que haya quedado sin leer y lo devuelve (para anotarlo en el registro)
        string Vaciar();
        bool EsVirtual { get; }     // no es un auto enchufado ahora: auto virtual o registro guardado
        bool EsRegistro { get; }    // es la repetición de un registro guardado
        bool EsSimulado { get; }    // los datos son inventados (auto virtual, o el registro de uno)
    }

    // Adaptador por puerto COM: USB (vLinker FS, OBDLink EX, ELM327 USB) o Bluetooth clásico emparejado
    public class CanalSerie : ICanal
    {
        readonly string puerto;
        int baudios;
        SerialPort sp;
        public static readonly int[] BaudiosComunes = { 38400, 115200, 500000, 9600, 230400, 57600 };

        public CanalSerie(string puerto, int baudios)
        {
            this.puerto = puerto;
            this.baudios = baudios;
        }

        public string Puerto { get { return puerto; } }
        public int Baudios { get { return baudios; } }
        public string Descripcion { get { return string.Format("{0} ({1} bps)", puerto, baudios); } }
        public bool Termino { get; private set; }
        public bool EsVirtual { get { return false; } }
        public bool EsSimulado { get { return false; } }
        public bool EsRegistro { get { return false; } }
        // Un carácter por byte, sin perder nada: así el registro guarda exactamente lo que llegó
        public static readonly Encoding Bytes = Encoding.GetEncoding(28591);

        public void Abrir()
        {
            if (sp != null && sp.IsOpen) return;   // Buscar() ya lo deja abierto: abrirlo de nuevo da "acceso denegado"
            sp = new SerialPort(puerto, baudios, Parity.None, 8, StopBits.One);
            sp.ReadTimeout = 200;
            sp.WriteTimeout = 2000;
            sp.DtrEnable = true;
            sp.RtsEnable = true;
            sp.Encoding = Bytes;
            sp.Open();
        }

        public void Escribir(string texto)
        {
            sp.Write(texto);
        }

        public string LeerHastaPrompt(int milisegundos)
        {
            var sb = new StringBuilder();
            Termino = false;
            var fin = DateTime.UtcNow.AddMilliseconds(milisegundos);
            while (DateTime.UtcNow < fin)
            {
                try
                {
                    int n = sp.BytesToRead;
                    if (n > 0)
                    {
                        var buf = new byte[n];
                        int leidos = sp.Read(buf, 0, n);
                        sb.Append(Bytes.GetString(buf, 0, leidos));
                        if (sb.ToString().IndexOf('>') >= 0) { Termino = true; break; }
                    }
                    else Thread.Sleep(5);
                }
                catch (TimeoutException) { }
            }
            return sb.ToString().Replace(">", "");
        }

        public string Vaciar()
        {
            try { return sp.BytesToRead > 0 ? sp.ReadExisting() : ""; } catch { return ""; }
        }

        public void Dispose()
        {
            try { if (sp != null) { sp.Close(); sp.Dispose(); } } catch { }
            sp = null;
        }

        // Busca el adaptador en todos los puertos COM: prueba cada velocidad y se queda con el primero que contesta como un ELM327
        public static CanalSerie Buscar(Action<string> avisar, Registrador reg)
        {
            var puertos = new List<string>(SerialPort.GetPortNames());
            puertos.Sort(StringComparer.OrdinalIgnoreCase);
            reg.Nota("Puertos que ve Windows: " + (puertos.Count == 0 ? "ninguno" : string.Join(", ", puertos.ToArray())));
            foreach (var p in puertos)
            {
                foreach (var b in BaudiosComunes)
                {
                    if (avisar != null) avisar(string.Format("Probando {0} a {1} bps...", p, b));
                    CanalSerie c = null;
                    try
                    {
                        c = new CanalSerie(p, b);
                        var r0 = new CanalRegistrado(c, reg);
                        r0.Abrir();
                        Thread.Sleep(50);
                        r0.Vaciar();
                        r0.Escribir("\r");
                        r0.LeerHastaPrompt(400);
                        r0.Escribir("ATI\r");
                        string r = r0.LeerHastaPrompt(1200);
                        if (r.IndexOf("ELM", StringComparison.OrdinalIgnoreCase) >= 0 || r.IndexOf("STN", StringComparison.OrdinalIgnoreCase) >= 0 || r.IndexOf("OBD", StringComparison.OrdinalIgnoreCase) >= 0)
                            return c;
                    }
                    catch { }
                    if (c != null) c.Dispose();
                }
            }
            return null;
        }
    }

    // Adaptador WiFi (casi todos usan 192.168.0.10:35000) o el simulador de pruebas
    public class CanalTcp : ICanal
    {
        readonly string host;
        readonly int puerto;
        TcpClient cli;
        NetworkStream ns;

        public CanalTcp(string host, int puerto)
        {
            this.host = host;
            this.puerto = puerto;
        }

        public string Descripcion { get { return string.Format("WiFi {0}:{1}", host, puerto); } }
        public bool Termino { get; private set; }
        public bool EsVirtual { get { return false; } }
        public bool EsSimulado { get { return false; } }
        public bool EsRegistro { get { return false; } }

        public void Abrir()
        {
            cli = new TcpClient();
            var r = cli.BeginConnect(host, puerto, null, null);
            if (!r.AsyncWaitHandle.WaitOne(4000)) { cli.Close(); throw new Exception("El adaptador WiFi no contesta en " + host + ":" + puerto); }
            cli.EndConnect(r);
            cli.NoDelay = true;
            ns = cli.GetStream();
        }

        public void Escribir(string texto)
        {
            var b = Encoding.ASCII.GetBytes(texto);
            ns.Write(b, 0, b.Length);
        }

        public string LeerHastaPrompt(int milisegundos)
        {
            var sb = new StringBuilder();
            Termino = false;
            var fin = DateTime.UtcNow.AddMilliseconds(milisegundos);
            var buf = new byte[4096];
            while (DateTime.UtcNow < fin)
            {
                if (ns.DataAvailable)
                {
                    int n = ns.Read(buf, 0, buf.Length);
                    if (n <= 0) break;
                    sb.Append(CanalSerie.Bytes.GetString(buf, 0, n));
                    if (sb.ToString().IndexOf('>') >= 0) { Termino = true; break; }
                }
                else Thread.Sleep(5);
            }
            return sb.ToString().Replace(">", "");
        }

        public string Vaciar()
        {
            var sb = new StringBuilder();
            try { var buf = new byte[4096]; while (ns.DataAvailable) { int n = ns.Read(buf, 0, buf.Length); if (n <= 0) break; sb.Append(CanalSerie.Bytes.GetString(buf, 0, n)); } } catch { }
            return sb.ToString();
        }

        public void Dispose()
        {
            try { if (ns != null) ns.Close(); } catch { }
            try { if (cli != null) cli.Close(); } catch { }
            ns = null; cli = null;
        }
    }

    // Auto virtual: contesta como un ELM327 conectado a un auto de mentira (ver AutoVirtual.cs)
    public class CanalVirtual : ICanal
    {
        readonly AutoVirtual auto;
        string pendiente = "";

        public CanalVirtual(AutoVirtual auto) { this.auto = auto; }
        public AutoVirtual Auto { get { return auto; } }
        public string Descripcion { get { return "Auto virtual: " + auto.Nombre; } }
        public bool Termino { get { return true; } }
        public bool EsVirtual { get { return true; } }
        public bool EsSimulado { get { return true; } }
        public bool EsRegistro { get { return false; } }
        public void Abrir() { }
        public void Escribir(string texto)
        {
            string cmd = texto.Replace("\r", "").Replace("\n", "").Trim();
            Thread.Sleep(auto.DemoraMs);
            pendiente = auto.Responder(cmd);
        }
        public string LeerHastaPrompt(int milisegundos)
        {
            string r = pendiente;
            pendiente = "";
            return r.Replace(">", "");
        }
        public string Vaciar() { pendiente = ""; return ""; }
        public void Dispose() { }
    }
}

// MCKAY CARSCAN - Canales: cómo se habla con el adaptador (USB/Bluetooth por puerto COM, WiFi por TCP o el auto virtual)
// Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE).
// C# 5 (lo compila el .NET Framework 4 que trae Windows 10 y 11).

using System;
using System.Collections.Generic;
using System.IO.Ports;
using System.Net.Sockets;
using System.Reflection;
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
        bool EsVirtual { get; }     // no es un auto enchufado ahora: auto virtual o lectura guardada
        bool EsRegistro { get; }    // es la repetición de una lectura guardada
        bool EsSimulado { get; }    // los datos son inventados (auto virtual, o el registro de uno)
    }

    // Adaptador por puerto COM: USB (vLinker FS, OBDLink EX, ELM327 USB) o Bluetooth clásico emparejado
    // «Cortar» y Escape. Vale solo para el hilo que está conectando o revisando: cada espera mira acá y termina en el momento
    public class Cortado : Exception { public Cortado() : base("Cortado. No quedó nada a medias.") { } }
    public static class Corte
    {
        [ThreadStatic] static Func<bool> pedido;
        public static void Mirar(Func<bool> cortar) { pedido = cortar; }
        public static void Soltar() { pedido = null; }
        public static bool Hay { get { return pedido != null && pedido(); } }
        // Una pausa que también se puede cortar
        public static void Esperar(int ms) { for (int i = 0; i < ms && !Hay; i += 50) Thread.Sleep(50); if (Hay) throw new Cortado(); }
    }

    public class CanalSerie : ICanal
    {
        readonly string puerto;
        int baudios;
        SerialPort sp;
        bool roto;   // falló al leer o al escribir: seguramente lo desenchufaron

        // El hilo de .NET que vigila el puerto cerraba la app entera si el puerto dejaba de existir. Microsoft lo arregló en .NET 4.7.1, pero lo deja apagado en los programas que no dicen ser
        // nuevos, y PowerShell es uno: hay que pedírselo antes de abrir el primer puerto («SerialPort background thread exceptions», en los cambios de la 4.7.1)
        static CanalSerie()
        {
            try { var t = typeof(object).Assembly.GetType("System.AppContext"); if (t != null) t.GetMethod("SetSwitch").Invoke(null, new object[] { "Switch.System.IO.Ports.DoNotCatchSerialStreamThreadExceptions", false }); } catch { }
        }

        public CanalSerie(string puerto, int baudios)
        {
            this.puerto = puerto;
            this.baudios = baudios;
        }

        // Si lo desenchufaron, no alcanza con enchufarlo otra vez: el puerto que estaba abierto ya no sirve
        public bool Vivo { get { if (roto || sp == null) return false; try { return sp.IsOpen && sp.BytesToRead >= 0; } catch { roto = true; return false; } } }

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
            if (sp != null && sp.IsOpen) return;   // el Buscador ya lo deja abierto: abrirlo de nuevo da "acceso denegado"
            sp = new SerialPort(puerto, baudios, Parity.None, 8, StopBits.One);
            sp.ReadTimeout = 200;
            sp.WriteTimeout = 2000;
            sp.DtrEnable = true;
            sp.RtsEnable = true;
            sp.Encoding = Bytes;
            roto = false;
            sp.Open();
            // Si se desenchufa, Windows limpia el puerto por su cuenta más tarde y ese error cierra la app de golpe. Acá se cierra a mano.
            try { GC.SuppressFinalize(sp.BaseStream); } catch { }
        }

        public void Escribir(string texto)
        {
            try { sp.Write(texto); } catch { roto = true; throw; }
        }

        public string LeerHastaPrompt(int milisegundos)
        {
            var sb = new StringBuilder();
            Termino = false;
            var fin = DateTime.UtcNow.AddMilliseconds(milisegundos);
            while (DateTime.UtcNow < fin && !Corte.Hay)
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
                catch { roto = true; throw; }
            }
            return sb.ToString().Replace(">", "");
        }

        public string Vaciar()
        {
            try { return sp.BytesToRead > 0 ? sp.ReadExisting() : ""; } catch { roto = true; return ""; }
        }

        public void Dispose()
        {
            var s = sp;
            sp = null;
            if (s == null) return;
            if (roto) FrenarVigilante(s);
            try { s.Close(); s.Dispose(); } catch { }
        }

        // SerialPort tiene un hilo propio que vigila el puerto. Si el puerto ya no está y se cierra con ese hilo andando, se puede caer
        // la app entera (falla conocida de .NET). Por eso primero se lo frena y se espera que termine.
        public static bool FrenarVigilante(SerialPort s)
        {
            try
            {
                const BindingFlags f = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
                object flujo = typeof(SerialPort).GetField("internalSerialStream", f).GetValue(s);
                if (flujo == null) return true;
                object v = flujo.GetType().GetField("eventRunner", f).GetValue(flujo);
                if (v == null) return true;
                var tv = v.GetType();
                tv.GetField("endEventLoop", f).SetValue(v, true);
                ((ManualResetEvent)tv.GetField("waitCommEventWaitHandle", f).GetValue(v)).Set();
                return ((ManualResetEvent)tv.GetField("eventLoopEndedSignal", f).GetValue(v)).WaitOne(1000);
            }
            catch { return false; }   // en otra versión de .NET: se cierra como siempre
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
            while (DateTime.UtcNow < fin && !Corte.Hay)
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
        bool oyendo;       // está mostrando lo que pasa por la red: no termina hasta que se le manda algo

        public CanalVirtual(AutoVirtual auto) { this.auto = auto; }
        public AutoVirtual Auto { get { return auto; } }
        public string Descripcion { get { return "Auto virtual: " + auto.Nombre; } }
        public bool Termino { get { return !oyendo; } }
        public bool EsVirtual { get { return true; } }
        public bool EsSimulado { get { return true; } }
        public bool EsRegistro { get { return false; } }
        public void Abrir() { }
        public void Escribir(string texto)
        {
            string cmd = texto.Replace("\r", "").Replace("\n", "").Trim();
            Thread.Sleep(auto.DemoraMs); if (auto.Desenchufado) throw new AdaptadorMudo();
            if (oyendo) { oyendo = false; pendiente = "\rSTOPPED\r\r>"; return; }
            if (cmd.Length == 0 && texto == " ") { pendiente = ""; return; }
            pendiente = auto.Responder(cmd);
            oyendo = auto.Oyendo;
        }
        public string LeerHastaPrompt(int milisegundos)
        {
            if (oyendo) { bool lleno; string o = auto.Oir(milisegundos, out lleno); Thread.Sleep(Math.Min(milisegundos / 8, 200)); oyendo = !lleno; return o; }
            string r = pendiente;
            pendiente = "";
            return r.Replace(">", "");
        }
        public string Vaciar() { pendiente = ""; oyendo = false; return ""; }
        public void Dispose() { }
    }
}

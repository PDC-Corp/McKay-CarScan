// MCKAY CARSCAN - Buscador: encuentra el adaptador entre los puertos COM (USB y Bluetooth) lo más rápido posible
// Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE).

using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Ports;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace McKayCarScan
{
    public enum TipoPuerto { Usb = 0, Otro = 1, Placa = 2, Bluetooth = 3 }   // el número es el orden en que se prueban

    public class PuertoCom
    {
        public string Nombre;
        public TipoPuerto Tipo = TipoPuerto.Otro;
        public string Dispositivo = "";     // cómo lo llama Windows, ej. \Device\VCP0 (para el registro)
        public string TipoTexto { get { return Tipo == TipoPuerto.Usb ? "USB" : Tipo == TipoPuerto.Bluetooth ? "Bluetooth" : Tipo == TipoPuerto.Placa ? "de la compu" : "otro"; } }
        public string Texto { get { return Nombre + (Tipo == TipoPuerto.Otro ? "" : " · " + TipoTexto); } }
        public int Numero { get { int n; int.TryParse(Regex.Replace(Nombre, "[^0-9]", ""), out n); return n; } }

        public static TipoPuerto TipoDe(string dispositivo)
        {
            string d = (dispositivo ?? "").ToUpperInvariant();
            if (d.Contains("BTHMODEM") || d.Contains("BLUETOOTH")) return TipoPuerto.Bluetooth;
            // FTDI (VCP), USB genérico, CP210x, CH340 y Prolific
            foreach (var k in new[] { "VCP", "USB", "SILAB", "CH34", "PROLIFIC" }) if (d.Contains(k)) return TipoPuerto.Usb;
            if (Regex.IsMatch(d, "\\\\SERIAL[0-9]+$")) return TipoPuerto.Placa;
            return TipoPuerto.Otro;
        }

        // Los puertos que ve Windows, primero los USB y al final los de Bluetooth
        public static List<PuertoCom> Listar()
        {
            var r = new List<PuertoCom>();
            try
            {
                using (var k = Microsoft.Win32.Registry.LocalMachine.OpenSubKey("HARDWARE\\DEVICEMAP\\SERIALCOMM"))
                    if (k != null)
                        foreach (var disp in k.GetValueNames()) Sumar(r, k.GetValue(disp) as string, disp);
            }
            catch { }
            try { foreach (var n in SerialPort.GetPortNames()) Sumar(r, n, ""); } catch { }
            Ordenar(r);
            return r;
        }

        static void Sumar(List<PuertoCom> r, string nombre, string disp)
        {
            var m = Regex.Match(nombre ?? "", "^COM[0-9]+", RegexOptions.IgnoreCase);   // a veces Windows agrega basura al final
            if (!m.Success) return;
            string n = m.Value.ToUpperInvariant();
            foreach (var x in r) if (x.Nombre == n) return;
            r.Add(new PuertoCom { Nombre = n, Dispositivo = disp, Tipo = TipoDe(disp) });
        }

        public static void Ordenar(List<PuertoCom> l)
        {
            l.Sort(delegate(PuertoCom a, PuertoCom b) { return a.Tipo != b.Tipo ? a.Tipo.CompareTo(b.Tipo) : a.Numero.CompareTo(b.Numero); });
        }
    }

    // El último puerto y velocidad que anduvieron
    public static class AdaptadorRecordado
    {
        public static string Archivo = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "McKayCarScan", "adaptador.txt");

        public static bool Leer(out string puerto, out int baudios)
        {
            puerto = ""; baudios = 0;
            try
            {
                if (!File.Exists(Archivo)) return false;
                var p = File.ReadAllText(Archivo, Encoding.UTF8).Trim().Split('@');
                if (p.Length != 2 || !int.TryParse(p[1], out baudios) || baudios <= 0) return false;
                puerto = p[0].ToUpperInvariant();
                return true;
            }
            catch { return false; }
        }

        public static void Guardar(string puerto, int baudios)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Archivo));
                File.WriteAllText(Archivo, puerto + "@" + baudios, new UTF8Encoding(false));
            }
            catch { }   // si no se puede recordar, la próxima vez se busca de cero
        }
    }

    public class Buscador
    {
        // 115200 es la del vLinker FS y otros nuevos; 38400, la de los ELM327 comunes
        public static readonly int[] Baudios = { 115200, 38400, 500000, 9600, 230400, 57600 };

        readonly Action<string> avisar;
        readonly Registrador reg;
        readonly Func<string, int, ICanal> crear;
        readonly HashSet<string> cerrados = new HashSet<string>();    // no se pudieron abrir: no se insiste
        readonly HashSet<string> hablaron = new HashSet<string>();    // mandaron algo, aunque no se entendió
        public readonly List<string> Ocupados = new List<string>();   // los está usando otro programa
        public string Puerto = "";
        public int Velocidad;

        // crear: cómo se abre un puerto (las pruebas ponen uno de mentira)
        public Buscador(Action<string> avisar, Registrador reg, Func<string, int, ICanal> crear)
        {
            this.avisar = avisar ?? delegate { };
            this.reg = reg;
            this.crear = crear ?? delegate(string p, int b) { return new CanalSerie(p, b); };
        }

        // Devuelve el canal ya abierto, o null si ningún puerto contestó como un ELM327
        public ICanal Buscar(List<PuertoCom> puertos, string puertoAnterior, int baudiosAnterior)
        {
            UsbSinPuerto.Ultimo = null;
            var nombres = new List<string>();
            foreach (var p in puertos) nombres.Add(p.Nombre + " (" + p.TipoTexto + (p.Dispositivo.Length > 0 ? ", " + p.Dispositivo : "") + ")");
            reg.Nota("Puertos que ve Windows: " + (nombres.Count == 0 ? "ninguno" : string.Join(", ", nombres.ToArray())));

            // 1. El que anduvo la última vez, con la espera larga
            foreach (var p in puertos)
                if (p.Nombre == puertoAnterior && baudiosAnterior > 0)
                {
                    var c = Probar(p, baudiosAnterior, true);
                    if (c != null) return c;
                }
            // 2. Pasada rápida por todos: un adaptador sano contesta en el momento
            foreach (var p in puertos)
            {
                // Por Bluetooth la velocidad no cambia nada: alcanza con probar una vez, pero con más paciencia
                if (p.Tipo == TipoPuerto.Bluetooth) { var c = Probar(p, 38400, true); if (c != null) return c; continue; }
                foreach (int b in Baudios)
                {
                    if (cerrados.Contains(p.Nombre)) break;
                    var c = Probar(p, b, false);
                    if (c != null) return c;
                }
            }
            // 3. Pasada lenta: las dos velocidades comunes, o todas si el puerto dio alguna señal
            foreach (var p in puertos)
            {
                if (p.Tipo == TipoPuerto.Bluetooth) continue;
                for (int i = 0; i < Baudios.Length; i++)
                {
                    if (cerrados.Contains(p.Nombre) || (i >= 2 && !hablaron.Contains(p.Nombre))) break;
                    var c = Probar(p, Baudios[i], true);
                    if (c != null) return c;
                }
            }
            return null;
        }

        ICanal Probar(PuertoCom p, int b, bool conPaciencia)
        {
            if (cerrados.Contains(p.Nombre)) return null;
            if (Corte.Hay) throw new Cortado();
            avisar(p.Tipo == TipoPuerto.Bluetooth ? "Probando " + p.Nombre + " (Bluetooth, puede tardar)..." : string.Format("Probando {0} a {1} bps...", p.Nombre, b));
            ICanal c = null;
            bool abierto = false;
            try
            {
                c = crear(p.Nombre, b);
                var r0 = new CanalRegistrado(c, reg);
                r0.Abrir();
                abierto = true;
                Thread.Sleep(50);
                r0.Vaciar();
                r0.Escribir("\r");
                string r = r0.LeerHastaPrompt(conPaciencia ? 400 : 200);
                r0.Escribir("ATI\r");
                string id = r0.LeerHastaPrompt(conPaciencia ? 1500 : 450);
                if ((r + id).Trim('\0', ' ', '\r', '\n').Length > 0) hablaron.Add(p.Nombre);
                if (id.Trim().Length > 0 && !EsAdaptador(id))
                {
                    // Contestó otra cosa: puede ser el final de un pedido anterior que quedó por la mitad. Se pregunta de nuevo
                    r0.Vaciar();
                    r0.Escribir("ATI\r");
                    id = r0.LeerHastaPrompt(conPaciencia ? 1500 : 450);
                }
                if (EsAdaptador(id)) { Puerto = p.Nombre; Velocidad = b; return c; }
            }
            catch (UnauthorizedAccessException) { cerrados.Add(p.Nombre); if (!abierto && !Ocupados.Contains(p.Nombre)) Ocupados.Add(p.Nombre); }
            catch (Exception) { cerrados.Add(p.Nombre); }
            if (c != null) c.Dispose();
            return null;
        }

        public static bool EsAdaptador(string id)
        {
            foreach (var k in new[] { "ELM", "STN", "OBD" }) if (id.IndexOf(k, StringComparison.OrdinalIgnoreCase) >= 0) return true;
            return false;
        }

        // Qué decirle a la persona cuando no se encontró
        public string PorQueNo(List<PuertoCom> puertos)
        {
            var chip = puertos.Exists(delegate(PuertoCom p) { return p.Tipo == TipoPuerto.Usb; }) ? null : UsbSinPuerto.Mirar(); UsbSinPuerto.Ultimo = chip; if (chip != null) return chip.Que;
            if (puertos.Count == 0) return "Windows no ve ningún adaptador. Si es USB, probá otro enchufe; si sigue igual, falta instalar su driver (el vLinker FS usa el de FTDI). Si es Bluetooth, primero emparejalo.";
            if (Ocupados.Count > 0) return "Otro programa está usando " + string.Join(", ", Ocupados.ToArray()) + ". Cerralo (por ejemplo FORScan, u otra ventana de esta app) y volvé a probar.";
            return "No encontré ningún adaptador. Desenchufalo del USB, volvé a enchufarlo y probá de nuevo (si es Bluetooth, fijate que esté emparejado). Si es WiFi, conectá la compu a su red y elegí \"WiFi\".";
        }
    }

    // Un adaptador USB enchufado que Windows ve, pero al que no le dio un puerto COM: le falta el driver. Solo mira lo que Windows ya sabe; no instala ni cambia nada
    public class UsbSinPuerto
    {
        public string Vid = "", Chip = "", Enlace = "";
        public string Que { get { return "Windows ve el adaptador, pero le falta el driver: por eso no se puede usar todavía. Tiene un chip " + Chip + (Vid == "VID_0403" ? ", como el vLinker FS" : "") + ". Instalá el driver «VCP»" + (Enlace.Length > 0 ? " desde la página de " + Chip : " de " + Chip) + ", desenchufá el adaptador, volvé a enchufarlo y probá de nuevo."; } }
        static readonly UsbSinPuerto[] Conocidos =
        {
            new UsbSinPuerto { Vid = "VID_0403", Chip = "FTDI", Enlace = "https://ftdichip.com/drivers/vcp-drivers/" },
            new UsbSinPuerto { Vid = "VID_1A86", Chip = "CH340 (WCH)" }, new UsbSinPuerto { Vid = "VID_10C4", Chip = "CP210x (Silicon Labs)" }, new UsbSinPuerto { Vid = "VID_067B", Chip = "PL2303 (Prolific)" }
        };
        public static UsbSinPuerto Ultimo;                     // el de la última búsqueda, para que la ventana ofrezca el enlace
        public static string Fingido = "";                     // las pruebas ponen uno de mentira
        [System.Runtime.InteropServices.DllImport("cfgmgr32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)] static extern int CM_Locate_DevNodeW(out uint nodo, string id, uint como);

        // Los USB que están enchufados ahora, como los nombra Windows. El registro recuerda también los que estuvieron alguna vez: se le pregunta por cada uno
        static List<string> Ver()
        {
            var r = new List<string>(); if (Fingido.Length > 0) { r.Add(Fingido); return r; }
            try
            {
                using (var k = Microsoft.Win32.Registry.LocalMachine.OpenSubKey("SYSTEM\\CurrentControlSet\\Enum\\USB"))
                    if (k != null) foreach (var n in k.GetSubKeyNames())
                    {
                        if (!Array.Exists(Conocidos, delegate(UsbSinPuerto c) { return n.StartsWith(c.Vid, StringComparison.OrdinalIgnoreCase); })) continue;
                        using (var s = k.OpenSubKey(n)) if (s != null) foreach (var x in s.GetSubKeyNames()) { uint d; if (CM_Locate_DevNodeW(out d, "USB\\" + n + "\\" + x, 0) == 0) r.Add(n); }
                    }
            }
            catch (Exception) { }
            return r;
        }
        // null: no hay ninguno de los que usan los adaptadores
        public static UsbSinPuerto Mirar()
        {
            var l = Ver(); foreach (var c in Conocidos) if (l.Exists(delegate(string n) { return n.StartsWith(c.Vid, StringComparison.OrdinalIgnoreCase); })) return c; return null;
        }
    }
}

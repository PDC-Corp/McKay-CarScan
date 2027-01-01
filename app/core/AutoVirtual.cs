// MCKAY CARSCAN - Autos virtuales: contestan como un ELM327 enchufado a un auto de mentira.
// Sirven para probar la app sin auto (pruebas automáticas y "Probar con un auto virtual" en Ajustes).
// Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE).
// Los datos del Nissan Versa salen de firmware-garage/ECU_Simulator (Copyright (c) 2026 firmware-garage, licencia MIT, ver ATRIBUCIONES.txt).

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace McKayCarScan
{
    public class EcuVirtual
    {
        public string Id;                                   // "7E8" (CAN) o "10" (K-line)
        public Dictionary<int, byte[]> Pids = new Dictionary<int, byte[]>();
        public List<string> Guardados = new List<string>();
        public List<string> Pendientes = new List<string>();
        public List<string> Permanentes = new List<string>();
        public string Vin = "";
        public string Calibracion = "";
        public string Serie = "";                           // el número de serie del motor: casi ningún auto lo da
        public int Pedazo = 1;                              // con qué número empieza el segundo pedazo de lo largo
        public int Arranques;                               // 0: no informa cuántas veces arrancó
        public Dictionary<int, byte[]> Foto = new Dictionary<int, byte[]>();
        public string CodigoFoto;
        public Dictionary<int, List<byte[]>> Modo06 = new Dictionary<int, List<byte[]>>();
        public void Prueba(int mid, int tid, int uas, int valor, int min, int max)
        {
            List<byte[]> l;
            if (!Modo06.TryGetValue(mid, out l)) { l = new List<byte[]>(); Modo06[mid] = l; }
            l.Add(new[] { (byte)mid, (byte)tid, (byte)uas, (byte)(valor >> 8 & 255), (byte)(valor & 255), (byte)(min >> 8 & 255), (byte)(min & 255), (byte)(max >> 8 & 255), (byte)(max & 255) });
        }
    }

    // Otra computadora del auto (frenos, tablero...): contesta solo si se le habla a ella
    public class ModuloVirtual
    {
        public string Pide, Contesta, Vin = "";
        public Dictionary<string, byte[]> Datos = new Dictionary<string, byte[]>();     // "22DD01" -> lo que guarda
        public List<string> Errores = new List<string>();     // "C0035-31-09": código, clase de falla y estado
        public bool Segunda;          // está en la segunda línea de los Ford (contactos 3 y 11)
        public bool ATodas;           // contesta también a lo que se les pregunta a todas juntas
        public int Veces;             // cuántas veces se le preguntó algo
        public bool DesdeCero;        // numera los pedazos de lo largo desde el 0, como los Fiat en la red de 50
        public bool Gm;               // habla el idioma de Chevrolet: 1A B0, 1A 90 y A9 81. Sus fallas van como «C0035-5A-10»: código, clase y estado de GM
        public bool Ocupada;          // con el motor en marcha dice que ahora no puede (22)
        public bool Callada;          // a lo que no tiene, no contesta nada
        public bool SinErrores;       // no sabe contestar los errores de la forma nueva
        public bool Kwp;              // habla el idioma más viejo de Peugeot y Citroën: 81 y 82, 21 y 17
        public bool Saludo;           // y sin saludarla no contesta nada. Si pasan 5 segundos callados, hay que saludarla de nuevo
        public bool DiceNo;           // antes de saludarla contesta, pero dice que no a todo
        public bool Hablando; public DateTime Hablo;
        public bool Cerrada;          // no contesta nada hasta que le piden abrir la charla (10 81)
        public bool SeNiega;          // y si se lo piden, dice que no
        public int Aperturas;         // cuántas veces se lo pidieron
        public bool SeDuerme;         // si pasan 5 segundos callados se cierra, y hay que pedírselo de nuevo
        public int Niega;             // con qué motivo dice que no a lo que no tiene. 0: el de siempre
        // "1A91=3532... 2121=0263FA": lo que contestó una de verdad
        public void Cargar(string lista) { foreach (var x in lista.Split(' ')) { int i = x.IndexOf('='); if (i > 0) Datos[x.Substring(0, i)] = Elm.Hex(x.Substring(i + 1)); } }
        public int Saludos, Chaus;    // cuántas veces la saludaron y cuántas cerraron la charla
        public ModuloVirtual Km(string pedido, int bytes, long v, params int[] antes)
        {
            var l = new List<byte>(); foreach (int a in antes) l.Add((byte)a);
            for (int i = bytes - 1; i >= 0; i--) l.Add((byte)(v >> (8 * i) & 255));
            Datos[pedido] = l.ToArray();
            return this;
        }
        public ModuloVirtual Error(string e) { Errores.Add(e); return this; }
        // Con cuántos km, qué día y cuántas veces quedó guardada una falla, como lo contestan los Volkswagen
        public ModuloVirtual KmDeFalla(string e, int km, DateTime f, int veces)
        {
            var g = e.Split('-'); var c = AutoVirtual.DtcBytes(g[0]); long t = ((((((long)(f.Year - 2000) << 4 | (long)f.Month) << 5 | (long)f.Day) << 5 | (long)f.Hour) << 6 | (long)f.Minute) << 6) | (long)f.Second;
            Datos["1906" + c[0].ToString("X2") + c[1].ToString("X2") + g[1] + "FF"] = new byte[] { 1, 2, (byte)veces, 2, 0x1F, (byte)(km >> 16), (byte)(km >> 8), (byte)km, 0, (byte)(t >> 32), (byte)(t >> 24), (byte)(t >> 16), (byte)(t >> 8), (byte)t };
            return this;
        }
    }

    // Un mensaje que una computadora manda sola cada tantos milisegundos
    public class MensajeVirtual
    {
        public string Red, Id;
        public int Cada;
        public Func<string, int, byte[]> Datos;      // según lo que se esté haciendo en el auto, y qué vuelta es
    }

    public class AutoVirtual
    {
        public string Id;
        public string Nombre;
        public int Protocolo = 6;
        public string Voltaje = "14.1V";
        public double VoltReposo = 12.5, VoltArranque = 10.7;      // para la prueba de la batería: antes de arrancar y mientras arranca
        public bool SeApagaAlArrancar;       // la tensión cae tanto que el adaptador se reinicia
        double arranque = double.NaN;         // en qué segundo le van a dar arranque
        bool seApago;
        public int DemoraMs = 8;
        public bool Desenchufado;            // para las pruebas: se sacó el adaptador
        public bool Clon;                    // se hace pasar por un ELM327 trucho (le faltan comandos)
        public bool SoloProtocoloFijo;       // no se detecta con ATSP0: hay que elegir el protocolo a mano
        public bool Calienta;                // la temperatura sube hasta recalentar (mientras anda)
        public bool Quieto;                  // contesta siempre los mismos valores: son los que se leyeron del auto
        public Dictionary<string, string> Fijas = new Dictionary<string, string>();   // respuestas puestas a mano (para simular fallas de lectura)
        int protocoloElegido;
        public List<EcuVirtual> Ecus = new List<EcuVirtual>();
        public List<ModuloVirtual> Modulos = new List<ModuloVirtual>();
        public List<MensajeVirtual> Red = new List<MensajeVirtual>();      // lo que pasa por los contactos 6 y 14
        public bool Stn;                     // se presenta como un chip STN (el del vLinker FS)
        public bool Obedece = true;          // la app le apaga y le prende el motor. false: en las pruebas, para que se porte como un auto de verdad
        bool? motor;                         // null: como viene
        public bool? Motor(bool? prendido) { vecesVelocidad = 0; var antes = motor; if (Obedece) motor = prendido; return antes; }      // devuelve cómo estaba
        public string StnFalla = "";         // para las pruebas: «filtros» o «stm» no conoce ese comando; «mudo» lo acepta y no muestra nada
        public string Accion = "";           // lo que se está haciendo en el auto (modo aprender)
        public bool SinContacto;             // giraron la llave para atrás: se apagó todo menos el adaptador
        public int NecesitaSilencio;         // la línea vieja: milésimas calladas antes de aceptar otro saludo (en un auto son 5 segundos)
        DateTime hablaron;
        public bool SoloConSaludo;           // la línea vieja: a una computadora sola se le puede hablar nada más que si la charla empezó con ella
        bool charla, cerrada;                // la línea vieja: si el adaptador cree que la charla sigue, y si el auto ya la cortó
        string saludo = "";                  // con quién empezó
        bool en50;                           // el adaptador habla (no solo escucha) por la red de 50
        void Cortar() { charla = cerrada = false; saludo = ""; }
        public bool Oyendo { get; private set; }
        bool porStn;                            // está mostrando la red con el comando propio del chip
        bool segunda;                           // está hablando por la segunda línea de los Ford
        public int SegundaVa = 125; int segundaA;   // a qué velocidad va esa línea en este auto · a cuál se le está hablando
        public int Molestias;                   // cuántas veces se habló por ahí a otra velocidad: en un auto de verdad puede dejar anotada una falla. Tiene que ser siempre cero
        string linea = "";                      // la que se eligió para escuchar
        readonly List<int[]> filtros = new List<int[]>();
        int filtroElm, mascaraElm;
        bool espacios = true;
        bool tp33;
        public AutoVirtual Manda(string red, string id, int cada, Func<string, int, byte[]> datos) { Red.Add(new MensajeVirtual { Red = red, Id = id, Cada = cada, Datos = datos }); return this; }
        public AutoVirtual Manda(string red, string id, int cada, params int[] datos) { var d = B(datos); return Manda(red, id, cada, delegate { return d; }); }

        // Lo que mostraría el adaptador en ese tiempo. lleno: no dio abasto y frenó solo
        public string Oir(int ms, out bool lleno)
        {
            lleno = false; Oyendo = false;
            var l = new List<KeyValuePair<double, string>>();
            foreach (var m in Red)
            {
                if (m.Red != linea || SinContacto) continue;
                int n = int.Parse(m.Id, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
                bool pasa = porStn ? StnFalla != "mudo" && filtros.Exists(delegate(int[] f) { return (n & f[1]) == (f[0] & f[1]); }) : (n & mascaraElm) == (filtroElm & mascaraElm);
                if (!pasa) continue;
                int vuelta = 0;
                for (double t = (n % 97) * m.Cada / 97.0; t < ms; t += m.Cada) l.Add(new KeyValuePair<double, string>(t, m.Id + (espacios ? " " : "") + (espacios ? Hx(m.Datos(Accion, vuelta++)) : Hx(m.Datos(Accion, vuelta++)).Replace(" ", ""))));
            }
            l.Sort(delegate(KeyValuePair<double, string> a, KeyValuePair<double, string> b) { return a.Key.CompareTo(b.Key); });
            // A 115200 entran unas 11.500 letras por segundo; lo que sobra se junta en la memoria del adaptador hasta que no entra más
            var sb = new StringBuilder();
            foreach (var x in l)
            {
                sb.Append(x.Value).Append('\r');
                if (sb.Length > 11500 * x.Key / 1000 + 2000) { sb.Append("BUFFER FULL\r\r"); lleno = true; break; }
            }
            return sb.ToString();
        }

        // Los comandos para escuchar. null: no es uno de esos
        string ParaEscuchar(string c)
        {
            string ok = "OK\r\r>";
            if (c.StartsWith("ST", StringComparison.Ordinal))
            {
                if (!Stn) return "?\r\r>";
                if (c == "STI") return "STN1170 v4.3.2\r\r>";
                if (c == "STP53") { segunda = true; segundaA = 125; return ok; }
                if (!segunda || !c.StartsWith("STPBR", StringComparison.Ordinal)) { Cortar(); en50 = false; }
                if (c == "STP31" || c == "STP32" || c == "STP33" || c == "STP51") segunda = false;
                if (c == "STP33") { linea = "500"; tp33 = true; return ok; }
                if (c.StartsWith("STP3", StringComparison.Ordinal)) tp33 = false;
                if (c == "STP31" || c == "STP32" || c == "STP51") { linea = (c == "STP51" ? "ms125" : "500") + (c == "STP32" ? "x" : ""); return ok; }
                if (c.StartsWith("STPBR", StringComparison.Ordinal) && (segunda || linea.StartsWith("ms", StringComparison.Ordinal))) { int bps = int.Parse(c.Substring(5), CultureInfo.InvariantCulture) / 1000; if (segunda) segundaA = bps; else linea = "ms" + bps; return ok; }
                if (c.StartsWith("STPBR", StringComparison.Ordinal)) { int bps = int.Parse(c.Substring(5), CultureInfo.InvariantCulture) / 1000; linea = bps + (linea.EndsWith("x", StringComparison.Ordinal) ? "x" : ""); en50 = tp33 && bps == 50; return ok; }
                if (c == "STCMM0" || c == "STP21" || c == "STP22") return ok; foreach (var x in new[] { "STPCB", "STIAT", "STPTRQ", "STIP" }) if (c.StartsWith(x, StringComparison.Ordinal)) return ok;      // para los Volkswagen viejos (VwViejos.cs)
                if (c == "STFAC") { filtros.Clear(); return ok; }
                if ((StnFalla == "filtros" && c.StartsWith("STFPA", StringComparison.Ordinal)) || (StnFalla == "stm" && c == "STM")) return "?\r\r>";
                if (c.StartsWith("STFPA", StringComparison.Ordinal)) { var p = c.Substring(5).Split(','); filtros.Add(new[] { int.Parse(p[0], NumberStyles.HexNumber, CultureInfo.InvariantCulture), int.Parse(p[1], NumberStyles.HexNumber, CultureInfo.InvariantCulture) }); return ok; }
                if (c == "STM") { Oyendo = porStn = true; return ""; }
                return "?\r\r>";
            }
            if (c.StartsWith("ATTP", StringComparison.Ordinal)) { Cortar(); en50 = false; int i = "6789BC".IndexOf(c[4]); if (i < 0) return "?\r\r>"; linea = new[] { "500", "500x", "250", "250x", "125", "50" }[i]; filtroElm = mascaraElm = 0; return ok; }
            if (c.StartsWith("ATCFC", StringComparison.Ordinal)) return Clon ? "?\r\r>" : ok;
            if (c.StartsWith("ATCF", StringComparison.Ordinal)) { filtroElm = int.Parse(c.Substring(4), NumberStyles.HexNumber, CultureInfo.InvariantCulture); return Clon ? "?\r\r>" : ok; }
            if (c.StartsWith("ATCM", StringComparison.Ordinal)) { mascaraElm = int.Parse(c.Substring(4), NumberStyles.HexNumber, CultureInfo.InvariantCulture); return Clon ? "?\r\r>" : ok; }
            if (c == "ATMA") { Oyendo = true; porStn = false; return ""; }
            if (c == "ATS0") { espacios = false; return ok; }
            if (c == "ATS1") { espacios = true; return ok; }
            return null;
        }
        string cabecera = "", prioridad = "18", filtro = "", flujo = "", flujoDatos = "", extendida = "";    // a quién se le está hablando
        bool flujoPropio;
        int vecesVelocidad;                  // al principio está parado; arranca cuando se le pide la velocidad muchas veces (datos en vivo)
        public ModuloVirtual Modulo(string pide, string contesta, string vin) { var m = new ModuloVirtual { Pide = pide, Contesta = contesta, Vin = vin }; Modulos.Add(m); return m; }
        bool cabeceras = true;
        readonly Random azar = new Random(7);
        readonly DateTime inicio = DateTime.UtcNow;

        // Los que se ofrecen en la pantalla de inicio
        // Qué tiene este auto de prueba: sale de lo mismo que va a contestar, así nunca dice otra cosa que el informe
        public string QueTiene()
        {
            var l = new List<string>(); bool luz = false; double borrado = double.NaN; string familia = ModulosDb.Familia((Nombre ?? "").Replace("VW ", "Volkswagen ").Split(' ')[0]);
            foreach (var e in Ecus) { foreach (var x in new[] { e.Guardados, e.Pendientes, e.Permanentes }) foreach (var c in x) Copiado(l, c, familia); byte[] d; if (e.Pids.TryGetValue(1, out d) && d.Length > 0 && (d[0] & 0x80) != 0) luz = true; if (double.IsNaN(borrado) && e.Pids.TryGetValue(0x31, out d) && d.Length == 2) borrado = d[0] * 256 + d[1]; }
            foreach (var m in Modulos) foreach (var c in m.Errores) Copiado(l, c.Split('-')[0], familia);
            return Lista_(l, luz, borrado < Limites.KmBorrado ? "Le borraron las fallas hace " + borrado.ToString("N0", CultureInfo.GetCultureInfo("es-AR")) + " km" : "");
        }
        static void Copiado(List<string> l, string codigo, string familia) { var i = CodigosDb.Buscar(codigo, familia); string x = codigo + (i != null && i.Conocido ? " · " + i.Titulo : ""); if (!l.Exists(delegate(string y) { return y.StartsWith(codigo, StringComparison.Ordinal); })) l.Add(x); }
        static string Lista_(List<string> l, bool luz, string mas)
        {
            int n = l.Count; if (n > 10) { l.RemoveRange(10, n - 10); l.Add("y " + (n - 10) + " más"); }
            if (n == 0) l.Add("Sin fallas"); else l.Insert(0, n == 1 ? "Tiene 1 falla:" : "Tiene " + n + " fallas:"); if (luz) l.Add("Luz de falla prendida"); if (mas.Length > 0) l.Add(mas); return string.Join("\n", l.ToArray());
        }
        // Lo mismo, de uno copiado: las fallas que dieron todas sus computadoras
        public static string QueTiene(AutoCopiado a)
        {
            var l = new List<string>(); var ya = a.Mejores; foreach (var x in ya.Values) { if (x.Caso != Caso.Contesto) continue; var k = AutosCopiados.CodigosDe(x); if (k == null || k.Count == 0) continue; string f = Array.IndexOf(new[] { "7B0:04", "7C0:F1" }, x.Contesta) >= 0 && a.Familia == "fiat" ? "fiat50" : a.Familia == "psa" ? CodigosPsa.DeCopia(x.Contesta, ya) : a.Familia; foreach (var c in k) Copiado(l, c, f); }
            if (l.Count == 0) return "Sin fallas en lo que contestó"; return Lista_(l, false, "");
        }

        public static readonly string[][] Lista =
        {
            new[] { "sano", "VW Gol Trend 2015 (nafta) · sin fallas" },
            new[] { "fallas", "Toyota Corolla 2012 (nafta) · con fallas y luz prendida" },
            new[] { "borrado", "Toyota Hilux 2019 (diésel) · fallas recién borradas" },
            new[] { "versa", "Nissan Versa 2012 (nafta) · datos leídos de un auto real" },
            new[] { "fiesta", "Ford Fiesta 2013 (nafta) · los km no coinciden (caso real)" },
            new[] { "c3", "Citroën C3 2016 (nafta) · con una falla guardada" },
            new[] { "cruze", "Chevrolet Cruze 2014 (nafta) · contesta en el idioma nuevo de Chevrolet" },
            new[] { "piezas", "VW Vento 2017 (nafta) · muchas fallas juntas, para ver las piezas" }
        };
        // Los que usan solo las pruebas automáticas: K-line, adaptador trucho y lecturas que salen mal
        public static readonly string[][] SoloPruebas =
        {
            new[] { "focus", "Ford Focus 2012 (nafta) · los km coinciden en todas (caso real)" },
            new[] { "galaxy", "Ford Galaxy 2016 (diésel) · tablero en millas (caso real)" },
            new[] { "usada", "VW Gol Trend 2015 (nafta) · frenos de otro auto, con fallas de airbag" },
            new[] { "viejo", "Fiat Palio 2009 (nafta) · K-line, protocolo viejo" },
            new[] { "palio", "Fiat Palio 2017 (nafta) · K-line, sin chasis, y la red de 50 de un auto real" },
            new[] { "palio-km", "Fiat Palio inventado (nafta) · K-line, sin chasis ni programa conocido, y con km en el motor" },
            new[] { "punto", "Fiat Punto 2008 (nafta) · K-line y la red de 50 de los Punto de antes" },
            new[] { "bmw", "BMW 118i 2014 (nafta) · direcciones de BMW" },
            new[] { "tahoe", "Chevrolet Tahoe 2022 (nafta) · números largos" },
            new[] { "manoso", "Peugeot 206 2008 (nafta) · no se detecta solo, adaptador trucho" },
            new[] { "parcial", "Ford Ka 2012 (nafta) · la lectura sale con fallas" },
            new[] { "noconfiable", "Renault Clio 2010 (nafta) · la lectura no es confiable" },
            new[] { "sinrespuesta", "Adaptador enchufado con el contacto apagado" }
        };

        static byte[] B(params int[] v) { var b = new byte[v.Length]; for (int i = 0; i < v.Length; i++) b[i] = (byte)v[i]; return b; }
        static byte[] W(int v) { return B(v >> 8 & 255, v & 255); }
        static byte[] L(long v) { return B((int)(v >> 24 & 255), (int)(v >> 16 & 255), (int)(v >> 8 & 255), (int)(v & 255)); }

        static EcuVirtual MotorBase(string id)
        {
            var e = new EcuVirtual { Id = id };
            e.Pids[0x04] = B(52); e.Pids[0x05] = B(128); e.Pids[0x06] = B(130); e.Pids[0x07] = B(126);
            e.Pids[0x0B] = B(34); e.Pids[0x0C] = W(3300); e.Pids[0x0D] = B(0); e.Pids[0x0E] = B(140);
            e.Pids[0x0F] = B(68); e.Pids[0x10] = W(410); e.Pids[0x11] = B(38); e.Pids[0x1C] = B(6);
            e.Pids[0x1F] = W(420); e.Pids[0x2F] = B(140); e.Pids[0x33] = B(101); e.Pids[0x42] = W(14100);
            e.Pids[0x46] = B(62); e.Pids[0x51] = B(1);
            return e;
        }

        public static AutoVirtual Crear(string id)
        {
            var a = new AutoVirtual { Id = id };
            EcuVirtual m; ModuloVirtual m2;
            switch (id)
            {
                case "fallas":
                    a.Nombre = "Toyota Corolla 2012 (nafta)";
                    m = MotorBase("7E8");
                    m.Vin = "9BRBD48E2C2512345"; m.Calibracion = "34F1E100"; m.Arranques = 21480; a.VoltReposo = 12.3; a.VoltArranque = 8.9;
                    m.Guardados.Add("P0420"); m.Guardados.Add("P0171");
                    m.Pendientes.Add("P0300");
                    m.Permanentes.Add("P0420");
                    m.Pids[0x01] = B(0x82, 0x07, 0x65, 0x00);
                    m.Pids[0x21] = W(860); m.Pids[0x31] = W(9120); m.Pids[0x30] = B(210); m.Pids[0x4D] = W(1540); m.Pids[0x4E] = W(16400);
                    m.Pids[0x07] = B(158); m.Pids[0x06] = B(141); m.Pids[0x13] = B(3);       // 13: las sondas que tiene (dos)
                    m.CodigoFoto = "P0171";
                    m.Prueba(0x01, 0x01, 0x0A, 3900, 0, 7400);              // sonda B1S1 bien
                    m.Prueba(0x21, 0x91, 0x01, 640, 0, 450);                // catalizador: no pasa
                    for (int c = 1; c <= 4; c++) { m.Prueba(0xA1 + c, 0x0B, 0x24, c == 2 ? 12 : 0, 0, 65535); m.Prueba(0xA1 + c, 0x0C, 0x24, c == 2 ? 31 : 0, 0, 65535); }
                    a.Calienta = true;
                    m.Foto[0x04] = B(60); m.Foto[0x05] = B(126); m.Foto[0x06] = B(150); m.Foto[0x07] = B(160); m.Foto[0x0C] = W(9200); m.Foto[0x0D] = B(78); m.Foto[0x0F] = B(70);
                    a.Ecus.Add(m);
                    break;
                case "borrado":
                    a.Nombre = "Toyota Hilux 2019 (diésel)";
                    m = MotorBase("7E8");
                    m.Vin = "8AJHA8CD8K2600123"; m.Calibracion = "89663-0K690"; m.Arranques = 9240;
                    m.Pids[0x01] = B(0x00, 0x0F, 0x6B, 0x6A);   // diésel, 5 autochequeos sin terminar
                    m.Pids[0x51] = B(4); m.Pids[0x23] = W(3500);
                    m.Pids[0x21] = W(0); m.Pids[0x31] = W(14); m.Pids[0x30] = B(3); m.Pids[0x4D] = W(0); m.Pids[0x4E] = W(38);
                    m.Pids[0xA6] = L(1482503);
                    m.Prueba(0xB0, 0x01, 0x14, 2100, 0, 6000);              // DPF bien
                    for (int c = 1; c <= 4; c++) { m.Prueba(0xA1 + c, 0x0B, 0x24, c == 4 ? 6 : 0, 0, 65535); m.Prueba(0xA1 + c, 0x0C, 0x24, c == 4 ? 4 : 0, 0, 65535); }
                    m.Pids[0x05] = B(122); m.Pids[0x0C] = W(3000);
                    a.Ecus.Add(m);
                    var caja = new EcuVirtual { Id = "7E9" };
                    caja.Pids[0x01] = B(0x00, 0x04, 0x00, 0x00);
                    a.Ecus.Add(caja);
                    break;
                case "viejo":
                    a.Nombre = "Fiat Palio 2009 (nafta)";
                    a.Protocolo = 5; a.Voltaje = "12.4V";
                    m = new EcuVirtual { Id = "10" };
                    m.Vin = "9BD17140T95301234"; m.Arranques = 17020; a.SeApagaAlArrancar = true;
                    m.Pids[0x01] = B(0x81, 0x07, 0x25, 0x01);
                    m.Pids[0x04] = B(0); m.Pids[0x05] = B(60); m.Pids[0x0C] = W(0); m.Pids[0x0D] = B(0); m.Pids[0x0F] = B(62); m.Pids[0x11] = B(32); m.Pids[0x1C] = B(6);
                    m.Guardados.Add("P0130");
                    m.CodigoFoto = "P0130";
                    m.Foto[0x05] = B(125); m.Foto[0x0C] = W(3600);
                    a.Ecus.Add(m);
                    break;
                case "manoso":
                    a.Nombre = "Peugeot 206 2008 (nafta)";
                    a.Protocolo = 3; a.Voltaje = "13.9V"; a.Clon = true; a.SoloProtocoloFijo = true;
                    m = new EcuVirtual { Id = "10" };
                    m.Vin = "8AD2AKFWU8G012345";
                    m.Pids[0x01] = B(0x00, 0x07, 0x65, 0x00);
                    m.Pids[0x04] = B(45); m.Pids[0x05] = B(126); m.Pids[0x0C] = W(3400); m.Pids[0x0D] = B(0); m.Pids[0x0F] = B(64); m.Pids[0x11] = B(30); m.Pids[0x1C] = B(6);
                    m.Pids[0x06] = B(128); m.Pids[0x07] = B(131); m.Pids[0x31] = W(30500); m.Pids[0x30] = B(255);
                    a.Ecus.Add(m);
                    break;
                case "versa":
                    // Leído de un Versa 1.6 automático con un escáner Autel, en marcha y frío (50 °C), con la válvula del cánister desenchufada.
                    // Lo que ese proyecto no leyó del auto y estimó está marcado acá como estimado. El final del chasis es inventado.
                    a.Nombre = "Nissan Versa 2012 (nafta)";
                    a.Voltaje = "14.4V";                                     // estimado: es la tensión que informó la computadora
                    a.Quieto = true;
                    m = new EcuVirtual { Id = "7E8" };
                    m.Vin = "3N1CN7AP3CL500456";                             // el número de calibración no se leyó: no contesta
                    m.Guardados.Add("P0444");
                    m.Pendientes.Add("P0444");
                    foreach (var c in new[] { "P0444", "P0603", "P0102", "P0113" }) m.Permanentes.Add(c);
                    m.Pids[0x01] = B(0x81, 0x07, 0xE5, 0xA5); m.Pids[0x03] = B(2, 0);
                    m.Pids[0x04] = B(51); m.Pids[0x05] = B(90); m.Pids[0x06] = B(135); m.Pids[0x07] = B(128);
                    m.Pids[0x0C] = W(3600); m.Pids[0x0D] = B(0); m.Pids[0x0E] = B(150); m.Pids[0x0F] = B(67);
                    m.Pids[0x10] = W(240); m.Pids[0x11] = B(13); m.Pids[0x13] = B(3); m.Pids[0x15] = B(54, 0xFF); m.Pids[0x1C] = B(1);
                    m.Pids[0x1F] = W(160); m.Pids[0x21] = W(0); m.Pids[0x24] = B(0x7F, 0x7D, 0x48, 0x08);   // 24: tensión estimada
                    m.Pids[0x2E] = B(0); m.Pids[0x2F] = B(8); m.Pids[0x30] = B(0); m.Pids[0x31] = W(0); m.Pids[0x32] = W(0); m.Pids[0x33] = B(100);
                    m.Pids[0x3C] = W(440);                                   // el auto informa 4 °C fijos: no mide el catalizador de verdad
                    m.Pids[0x42] = W(14400); m.Pids[0x43] = W(40); m.Pids[0x44] = W(0x7F7D); m.Pids[0x45] = B(6);
                    m.Pids[0x47] = B(14);                                    // estimado
                    m.Pids[0x49] = B(0); m.Pids[0x4A] = B(0);
                    m.Pids[0x4C] = B(13);                                    // estimado
                    m.Pids[0x4D] = W(2); m.Pids[0x4E] = W(4); m.Pids[0x51] = B(1);
                    m.CodigoFoto = "P0444";
                    m.Foto[0x04] = B(65); m.Foto[0x05] = B(87); m.Foto[0x06] = B(128); m.Foto[0x07] = B(128); m.Foto[0x0C] = W(4548); m.Foto[0x0D] = B(0);
                    m.Foto[0x0E] = B(142); m.Foto[0x0F] = B(65); m.Foto[0x10] = W(385); m.Foto[0x11] = B(18); m.Foto[0x2F] = B(7); m.Foto[0x42] = W(14480);
                    // El autochequeo de la sonda todavía no había corrido: el auto lo informa todo en cero (la unidad es estimada)
                    foreach (int t in new[] { 0x83, 0x84, 0x85, 0x86, 0x88, 0x8B }) m.Prueba(0x01, t, 0x0A, 0, 0, 0);
                    foreach (int t in new[] { 0x89, 0x8A, 0x8D, 0x8E, 0x8F, 0x90 }) m.Prueba(0x01, t, 0x01, 0, 0, 0);
                    a.Ecus.Add(m);
                    var cvt = new EcuVirtual { Id = "7E9" };                 // la caja automática también contesta
                    cvt.Permanentes.Add("U0100"); cvt.Permanentes.Add("U0073");
                    cvt.Pids[0x01] = B(0x00, 0x04, 0x00, 0x00);
                    cvt.Pids[0x04] = B(51); cvt.Pids[0x05] = B(92); cvt.Pids[0x0C] = W(3648); cvt.Pids[0x0D] = B(0); cvt.Pids[0x11] = B(13);
                    cvt.Pids[0x1C] = B(0x0D); cvt.Pids[0x1F] = W(159); cvt.Pids[0x21] = W(0); cvt.Pids[0x42] = W(14662); cvt.Pids[0x45] = B(6); cvt.Pids[0x47] = B(14);
                    a.Ecus.Add(cvt);
                    break;
                case "parcial":
                    a.Nombre = "Ford Ka 2012 (nafta)";
                    m = MotorBase("7E8");
                    m.Vin = "9BFZK53A2CB012345"; m.Calibracion = "KA2012";
                    m.Pids[0x01] = B(0x00, 0x07, 0x65, 0x00);
                    m.Pids[0x31] = W(9800); m.Pids[0x30] = B(180);
                    a.Ecus.Add(m);
                    a.Fijas["07"] = "CAN ERROR\r\r>";                         // los pendientes nunca llegan
                    a.Fijas["0105"] = "7E8 03 41 05 <DATA ERROR\r\r>";        // la temperatura llega cortada
                    break;
                case "noconfiable":
                    a.Nombre = "Renault Clio 2010 (nafta)";
                    m = MotorBase("7E8");
                    m.Vin = "8A1CB8205AL012345"; m.Calibracion = "CLIO2010";
                    m.Pids[0x01] = B(0x03, 0x07, 0x65, 0x00);
                    a.Ecus.Add(m);
                    foreach (var c in new[] { "03", "07", "0A" }) a.Fijas[c] = "CAN ERROR\r\r>";
                    break;
                case "fiesta":
                    // Los km son los que leyó un dueño de un Fiesta real (proyecto OBDb): 92.186 en el motor y unos 45.400 en frenos y tablero
                    a.Nombre = "Ford Fiesta 2013 (nafta)";
                    m = MotorBase("7E8");
                    m.Vin = "3FADP4BJ2DM500123"; m.Calibracion = "FIESTA13";
                    m.Pids[0x01] = B(0x00, 0x07, 0x65, 0x00); m.Pids[0x31] = W(8200); m.Pids[0x30] = B(190);
                    a.Ecus.Add(m);
                    a.Modulo("7E0", "7E8", m.Vin).Km("22DD01", 3, 92186);
                    a.Modulo("760", "768", m.Vin).Km("22DD01", 3, 45404).Error("C0034-31-08");
                    a.Modulo("730", "738", m.Vin);
                    a.Modulo("726", "72E", m.Vin);
                    a.Modulo("720", "728", m.Vin).Km("22404C", 3, 453770);
                    a.Modulo("737", "73F", m.Vin);
                    break;
                case "piezas":
                    // Inventado: un auto con de todo un poco, para ver cómo se muestra cada pieza
                    a.Nombre = "VW Vento 2017 (nafta)";
                    m = MotorBase("7E8");
                    m.Vin = "3VWDT616XHM012345"; m.Calibracion = "04E906027"; m.Arranques = 14100; a.VoltArranque = 9.8;
                    foreach (var c in new[] { "P0302", "P0203", "P0299", "P0117", "P0455", "P0335", "P0420" }) m.Guardados.Add(c);
                    m.Pendientes.Add("P0101");
                    m.Pids[0x01] = B(0x87, 0x07, 0x65, 0x00); m.Pids[0x13] = B(3); m.Pids[0x21] = W(320); m.Pids[0x31] = W(5400); m.Pids[0x30] = B(120);
                    m.CodigoFoto = "P0302"; m.Foto[0x05] = B(128); m.Foto[0x0C] = W(6400); m.Foto[0x0D] = B(60);
                    m.Prueba(0x01, 0x01, 0x0A, 3700, 0, 7400);
                    m.Prueba(0x21, 0x91, 0x01, 610, 0, 450);
                    for (int c = 1; c <= 4; c++) { m.Prueba(0xA1 + c, 0x0B, 0x24, c == 2 ? 22 : 0, 0, 65535); m.Prueba(0xA1 + c, 0x0C, 0x24, c == 2 ? 64 : 0, 0, 65535); }
                    a.Ecus.Add(m);
                    a.Modulo("7E0", "7E8", m.Vin).Km("22295A", 3, 104300);
                    a.Modulo("713", "77D", m.Vin).Km("22180E", 3, 104120, 0x10).Error("C0035-31-09").Error("U0126-00-08");
                    a.Modulo("712", "77C", m.Vin);
                    a.Modulo("714", "77E", m.Vin).Km("222203", 2, 10430);
                    a.Modulo("715", "77F", m.Vin);
                    break;
                case "focus":
                    a.Nombre = "Ford Focus 2012 (nafta)";
                    m = MotorBase("7E8");
                    m.Vin = "8AFUZZFHCCJ500123"; m.Calibracion = "FOCUS12"; m.Arranques = 65535;
                    m.Pids[0x01] = B(0x00, 0x07, 0x65, 0x00); m.Pids[0x31] = W(30100); m.Pids[0x30] = B(255);
                    m.Pids[0x7F] = Unir(Unir(B(0x01), L(235804L * 3600 / 38)), new byte[8]);
                    a.Ecus.Add(m);
                    a.Modulo("7E0", "7E8", m.Vin).Km("22DD01", 3, 235804);
                    a.Modulo("760", "768", m.Vin).Km("22DD01", 3, 235804);
                    a.Modulo("730", "738", m.Vin).Km("22DD01", 3, 235804);
                    a.Modulo("726", "72E", m.Vin).Km("22DD01", 3, 235804);
                    break;
                case "galaxy":
                    // 22.767,7 millas en motor, caja y tablero, y 36.640 rotulado como millas en la dirección: son km
                    a.Nombre = "Ford Galaxy 2016 (diésel)";
                    m = MotorBase("7E8");
                    m.Vin = "WF0JXXWPCJGL50123"; m.Calibracion = "GALAXY16"; m.Arranques = 120;
                    m.Pids[0x01] = B(0x00, 0x0F, 0x6B, 0x00); m.Pids[0x51] = B(4); m.Pids[0x31] = W(9000); m.Pids[0x30] = B(200);
                    a.Ecus.Add(m);
                    a.Modulo("7E0", "7E8", m.Vin).Km("22DD01", 3, 36641);
                    a.Modulo("7E1", "7E9", m.Vin).Km("22DD01", 3, 36641);
                    a.Modulo("730", "738", m.Vin).Km("22DD01", 3, 36640);
                    a.Modulo("720", "728", m.Vin).Km("22404C", 3, 366410);
                    break;
                case "c3":
                    // Los mensajes son los que mandaba un Peugeot 207 de 2008 parado, con el contacto puesto (foro de Arduino, tema 387242). Lo demás, como contestó un C3 1.6 de verdad, con otros números: el chasis no lo
                    // da nadie, pero se lo pasan por la red; el motor dice que no a todo hasta que lo saludan, y guarda una falla en su lista que la común no muestra. El final del chasis es inventado
                    a.Nombre = "Citroën C3 2016 (nafta)"; a.Stn = true; a.Voltaje = "12.4V"; a.Quieto = true;
                    m = MotorBase("7E8"); m.Vin = ""; m.Calibracion = "9807000080";
                    m.Pids[0x01] = B(0x00, 0x07, 0x65, 0x00); m.Pids[0x0C] = W(0); m.Pids[0x05] = B(61); m.Pids[0x0F] = B(61); m.Pids[0x04] = B(0); m.Pids[0x10] = W(0); m.Pids[0x1F] = W(0); m.Pids[0x42] = W(12400); m.Pids[0x31] = W(15300); m.Pids[0x30] = B(255);
                    a.Ecus.Add(m);
                    a.Manda("500", "412", 50, delegate(string x, int n) { return B(x == "manofreno" ? 0x30 : x == "freno" ? 0x38 : x == "reversa" ? 0x1C : 0x18, 0, 0, 0, 0, 0x3C, x == "puerta" ? 0x0A : x == "baul" ? 0x82 : 0x02, 0); });
                    a.Manda("500", "612", 200, delegate(string x, int n) { return B(0x73, x == "luces" ? 0x22 : 0x20, 0x01, 0x36, 0x00); });
                    a.Manda("500", "488", 500, 0x3D, 0x00, 0x70, 0x00, 0x1E, 0x3C, 0xFF, 0x3D).Manda("500", "208", 10, 0x00, 0x00, 0x21, 0x00, 0x0C, 0xFF, 0xFF, 0x4F);
                    a.Manda("500", "38D", 40, 0, 0, 0, 0, 0xAF, 0xD1, 0).Manda("500", "30D", 20, 0, 0, 0, 0, 0, 0, 0, 0).Manda("500", "348", 20, 0x00, 0x4F, 0x2D, 0x44, 0xC0, 0x01, 0x00, 0x40);
                    a.Manda("500", "432", 100, 0x81, 0x59, 0x48, 0xFE, 0x00, 0x00).Manda("500", "592", 500, 0, 0, 0).Manda("500", "2F5", 100, 0x5E, 0x00, 0x80).Manda("500", "50D", 200, 0, 0, 0, 0, 0, 0, 0);
                    a.Manda("500", "305", 10, delegate(string x, int n) { int g = x == "volante" ? 1800 : 3; return B(g >> 8, g & 255, 0, 0, 0, (n % 16) << 4, 0); });
                    a.Manda("500", "072", 10, delegate(string x, int n) { return B(0x02, 0x00, n & 255, 0x00, 0xFF - (n & 255)); });
                    a.Manda("500", "552", 1000, delegate(string x, int n) { int s = 43210 + n; return B(s >> 12 & 255, s >> 4 & 255, (s & 15) << 4, 0x14, 0x00); }).Manda("500", "788", 1000, 1, 0, 0, 0, 0, 0, 0);      // un reloj (20 días y 12 horas), no los km; y el motor avisando que guarda una falla
                    // El motor, los frenos y la dirección contestan en el idioma de la marca y después de saludarlos. Los números de pieza son los de ese C3
                    m2 = a.Modulo("6A8", "688", ""); m2.Kwp = m2.Saludo = m2.DiceNo = true; m2.Errores.Add("P0460-05"); m2.Datos["2180"] = Elm.Hex("98070000800003FFFFFFFFFF"); m2.Datos["21FE"] = Elm.Hex("0000000003011A0000014B0304140210FE02000002915970"); m2.Datos["21A0"] = Elm.Hex("03FFFFFFFFFFFFFFFFFFFFFFFDFFFFFFFFFFFF0E02000001");
                    m2 = a.Modulo("6AD", "68D", ""); m2.Kwp = m2.Saludo = true; m2.Datos["2180"] = Elm.Hex("96653758800009FFFFFFFFFF0102030400"); m2.Datos["21FE"] = Elm.Hex("0000000009010B0000010A0104140210FD00000101925263");
                    m2 = a.Modulo("6B5", "695", ""); m2.Kwp = m2.Saludo = true; m2.Datos["2180"] = Elm.Hex("96845864800013FFFFFFFFFF0102000000"); m2.Datos["21FE"] = Elm.Hex("0000000013010C0000010A0112140210FD00000101224478");
                    a.Manda("500", "4D2", 1000, 0x39, 0x33, 0x35).Manda("500", "492", 1000, 0x53, 0x4C, 0x4E, 0x46, 0x50, 0x30).Manda("500", "4B2", 1000, 0x47, 0x42, 0x35, 0x30, 0x30, 0x31, 0x32, 0x33);
                    break;
                case "palio":
                case "palio-km":
                    // Un Palio de verdad que se leyó con la app: motor por la línea vieja, sin chasis, los 27 mensajes de la red de 50 tal como se oyeron (25/12/2026) y lo que contestaron el motor,
                    // el tablero y la carrocería cuando se les empezó la charla (26/12/2026). «palio-km» es inventado: uno parecido, de otro programa, que da los km en el motor y contesta sin abrirle la charla
                    a.Nombre = "Fiat Palio 2017 (nafta)"; a.Stn = true; a.Protocolo = 5; a.Voltaje = "12.4V"; a.Quieto = true; a.SoloConSaludo = true; a.NecesitaSilencio = 40;
                    m = new EcuVirtual { Id = "10" }; m.Vin = new string(' ', 17); m.Calibracion = id == "palio" ? "313BB15" : "313ZZ99";
                    m.Pids[0x01] = B(0x00, 0x07, 0x65, 0x00); m.Pids[0x04] = B(0); m.Pids[0x05] = B(63); m.Pids[0x06] = B(0); m.Pids[0x07] = B(219); m.Pids[0x0C] = W(0); m.Pids[0x0D] = B(0); m.Pids[0x0F] = B(62); m.Pids[0x11] = B(18); m.Pids[0x1C] = B(6);
                    a.Ecus.Add(m);
                    if (id == "palio")
                    {
                        m2 = a.Modulo("8110F1", "10", ""); m2.Niega = 0x12; m2.Cargar("1800FF00=00 1A80=353532363033343520202049415737474648573230310033313342423135202020200000374746364420CD851F8C522020202020202020202020160318 1A82=FFFFFFFFFFFF 1A83=FFFFFFFFFFFFFFFFFFFFFFFFFFFFFF 1A90=FFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFF 1A91=3535323630333435202020 1A92=4941573747464857323031 1A93=00 1A94=3331334242313520202020 1A95=0000 1A96=374746364420 1A97=CD851F8C52 1A98=20202020202020202020 1A99=20160318 1A9E=010132385F303620202014500002 2101=00 2108=00 2109=0000 210A=0000 210B=00 210C=00000A 2126=00000000 2130=0000 2131=03E7 2132=0062 2133=007F 2134=00A4 2145=001F 2146=001B 215D=7689 2192=4941573747464857323031 2194=3331334242313520202020 2196=374746364420");
                        m2 = a.Modulo("7B0:85", "7C3:F1", ""); m2.Niega = 0x12; m2.DesdeCero = m2.Cerrada = m2.SeDuerme = true; m2.Cargar("1800FF00=00 1A80=3532303439333230202020353036313438333030303100303430303030323039343001403030303030303283D08A645345524945303030303020160405 1A91=3532303439333230202020 1A92=3530363134383330303031 1A93=00 1A94=3034303030303230393430 1A95=0140 1A96=303030303030 1A97=3283D08A64 1A98=5345524945303030303030 1A99=20160405 210B=00 210C=000000 2123=3334313936303030323738434B503A313120202020201604222B0000040900000485044006F400568000000006010A004082210011003000000000000000C205000504000000000010000000 2124=09 2125=000000 2126=20FFFFFF 2127=14 2128=49 2129=01 212A=000000000000000000 212B=01 212C=08 212D=20180120 212E=F62F 2130=0000 2131=0000 2132=0081 2133=0014 2134=0042 2138=00D8 2139=C316 213B=0006 213C=01 213D=0005 2182=202020202020 2183=00000000 2190=2020202020202020202020202020202020"); m2.Km("2121", 3, 156635);
                        m2 = a.Modulo("7B0:04", "7C0:F1", ""); m2.Niega = 0x12; m2.DesdeCero = m2.Cerrada = m2.SeDuerme = true; m2.Cargar("1800FF00=03901561D72660900562 1A80=35323034393331332020204243333236472E3035303005303434343431363632303005223030303030303E07860DAD434B503A31312020202020160422 1A91=3532303439333133202020 1A92=4243333236472E30353030 1A93=05 1A94=3034343434313636323030 1A95=0522 1A96=303030303030 1A97=3E07860DAD 1A98=434B503A313120202020 1A99=20160422 210B=00 2123=3334313936303030323738434B503A313120202020201604222B0000040900000485044006F400568000000006010A004082210011003000000000000000C205000504000000000010000000 2126=1B 2127=00000000000000000000000000000000000000000000000000 212A=000000000000000000 212B=000000000000000000000000000000000000000000000000000000000000000000 212D=00 2130=21 2131=43 2132=18 2133=00 2134=00 2135=05 2136=00 2139=01 213A=4E 213B=15 213C=00 213E=00 2182=202020202020 2190=2020202020202020202020202020202020 21A1=0400002B0400002B000000010000000100000000 21A2=0400002B040000090400002B0400000904000009 21AA=0400002B04000009000000290000000900000009 21C0=00 21C1=0000 21C2=0000 21C3=0000 21C7=56");
                    }
                    else
                    {
                    a.Modulo("8110F1", "10", "").Km("2103", 3, 1566205).Km("210B", 1, 1).Km("210C", 3, 0).Datos["1A80"] = Encoding.ASCII.GetBytes("55253000  IAW10GF.313BB15 ");
                    m2 = a.Modulo("7B0:85", "7C3:F1", "").Km("2121", 3, 156635); m2.Datos["1A80"] = Encoding.ASCII.GetBytes("51959000  "); m2.Callada = m2.DesdeCero = true;
                    m2 = a.Modulo("7B0:04", "7C0:F1", ""); m2.Datos["1A80"] = Encoding.ASCII.GetBytes("51960000  "); m2.Datos["2123"] = B(1, 2, 3, 4); m2.DesdeCero = true; m2.Datos["1800FF00"] = B(2, 0x15, 0x01, 0x60, 0x91, 0x23, 0x20);
                    }
                    a.Manda("50", "281", 50, delegate(string x, int n) { return x == "marcha" ? B(0x00, 0x01, 0x80, 0x45, 0x03, 0x07, 0x25, 0x00) : B(0x00, 0x81, 0x90, 0x44, 0, 0, 0, 0); });
                    a.Manda("50", "380", 250, delegate(string x, int n) { return B((x == "manofreno" ? 0x00 : 0x20) | (x == "luces" || x == "altas" ? 0x08 : 0), x == "puerta" ? 0x44 : 0x40, x == "marcha" ? 0x40 : 0x48, 0, 0, 0x1B, 0x0B, 0); });
                    a.Manda("50", "180", 250, delegate(string x, int n) { return B(x == "freno" || x == "manofreno" ? 0x80 : 0, x == "luces" ? 0x68 : x == "altas" ? 0x78 : 0, x == "giro" && n % 3 == 0 ? 0x40 : 0, 0, 0x08, 0); });
                    a.Manda("50", "3C3", 500, delegate(string x, int n) { return B(x == "manofreno" ? 0x00 : 0x20, 0x10, 0x50, 0, 0x02, 0, 0, 0); }).Manda("50", "39A", 250, 0, 1, 1, 0, 0x80, 0, 0, 0);
                    a.Manda("50", "3E0", 500, delegate(string x, int n) { return B(0, x == "marcha" ? 0x58 : 0x4D, 0, 0); }).Manda("50", "603", 1000, 0x14, 0x22, 0x63, 0xDB, 0x80, 0xB5, 0, 0);
                    a.Manda("50", "2C1", 50, 0, 0xC8, 0x41, 0, 0, 0, 0, 0).Manda("50", "286", 100, 0, 0, 0, 0, 0, 0, 0, 0).Manda("50", "2A0", 100, 0, 0, 0, 0xA2).Manda("50", "1A0", 1000, 0, 0, 0, 0, 0, 0, 0, 0).Manda("50", "3A0", 500, 0, 0);
                    a.Manda("50", "3C0", 250, 0, 0, 0, 0, 0, 0, 0, 0).Manda("50", "3C5", 250, new[] { 0 }).Manda("50", "623", 250, new[] { 0 }).Manda("50", "545", 1000, 0x56, 3, 0x8E, 1, 2, 0).Manda("50", "565", 1000, 0xA2, 0x8A, 0x28, 0xA2, 0x8A, 0x28, 0x80);
                    a.Manda("50", "643", 500, 0x10, 0x10, 0x15, 0x41, 0x07, 0x02, 0x2A, 0x90).Manda("50", "663", 500, 0x10, 0x10, 0x15, 0x41, 0x07, 0x02, 0x2A, 0x90).Manda("50", "683", 1000, 0x22, 0, 0x25, 0x12, 0x20, 0x26);
                    a.Manda("50", "6B3", 500, 0, 0, 1, 0x6E, 0, 0, 0, 0).Manda("50", "6E3", 1000, 0x18, 0, 0, 0, 0x42, 0, 0x60, 0).Manda("50", "700", 1000, 0, 0x1E, 4, 0, 0, 0x2B);
                    a.Manda("50", "703", 1000, 0, 0x0E).Manda("50", "705", 1000, 0, 6).Manda("50", "708", 1000, 0, 2).Manda("50", "71A", 1000, 0, 0x0E);
                    break;
                case "punto":
                    // La red de 50 de los Punto de antes (captura pública): otros números que en el Palio
                    a.Nombre = "Fiat Punto 2008 (nafta)"; a.Stn = true; a.Protocolo = 5; a.Voltaje = "12.4V"; a.Quieto = true;
                    m = new EcuVirtual { Id = "10" }; m.Vin = "9BD118181B1000000"; m.Calibracion = "51860000";
                    m.Pids[0x01] = B(0x00, 0x07, 0x65, 0x00); m.Pids[0x04] = B(0); m.Pids[0x05] = B(63); m.Pids[0x0C] = W(0); m.Pids[0x0D] = B(0); m.Pids[0x0F] = B(62); m.Pids[0x11] = B(18);
                    a.Ecus.Add(m); a.Modulo("8110F1", "10", "");
                    a.Manda("50", "0DD", 50, 0x80, 0x10, 0x3F, 0, 0, 0, 0).Manda("50", "0E5", 100, delegate(string x, int n) { return B(0, 0, 0x40, 0x5D); }).Manda("50", "0F3", 500, 0xA0, 0, 0);
                    a.Manda("50", "0F0", 250, delegate(string x, int n) { return B(x == "manofreno" ? 0x08 : 0x28, x == "puerta" ? 0x04 : 0x80, 0x48, 0, 0, 0x2A, 0x0D, 0); });
                    a.Manda("50", "0CF", 250, delegate(string x, int n) { return B(x == "freno" ? 0x80 : 0, x == "luces" ? 0x68 : 0, 0, 0, 0, 0); });
                    break;
                case "cruze":
                    // El mensaje 120 es el del Chevrolet Volt, que usa la misma red: en un Cruze falta verlo
                    a.Nombre = "Chevrolet Cruze 2014 (nafta)";
                    m = MotorBase("7E8"); m.Vin = "KL1PJ5C59EK500123"; m.Calibracion = "12642927"; m.Pids[0x01] = B(0x00, 0x07, 0x65, 0x00); m.Pids[0x31] = W(9000); m.Pids[0x30] = B(120);
                    a.Ecus.Add(m); a.Modulo("7E2", "7EA", m.Vin);
                    // Las demás, en el idioma de Chevrolet: una falla guardada en los frenos, en el sensor de una rueda
                    foreach (var g in new[] { "241 641 40", "243 643 28", "242 642 31", "24C 64C 60", "247 647 58" }) { var q = g.Split(' '); m2 = a.Modulo(q[0], q[1], m.Vin); m2.Gm = true; m2.Cargar("1AB0=" + q[2]); if (q[0] == "243") m2.Error("C0035-5A-10"); }
                    a.Manda("500", "120", 1000, delegate(string x, int n) { return Unir(L(103240L * 64 + 17), B(0)); });
                    a.Manda("500", "0C9", 12, 0x84, 0x0C, 0x80, 0, 0, 0, 8, 0).Manda("500", "3E9", 100, 0, 0, 0, 0, 0, 0, 0, 0);
                    break;
                case "bmw":
                    a.Nombre = "BMW 118i 2014 (nafta)"; a.Stn = true;
                    m = MotorBase("7E8"); m.Vin = "WBA1A1108EJ500123"; m.Calibracion = "7634985"; m.Pids[0x01] = B(0x00, 0x07, 0x65, 0x00); m.Pids[0x31] = W(9000); m.Pids[0x30] = B(120);
                    a.Ecus.Add(m);
                    a.Modulo("6F1:29", "629:F1", m.Vin); a.Modulo("6F1:30", "630:F1", m.Vin); a.Modulo("6F1:18", "618:F1", m.Vin).Km("22DA23", 4, 140107 / 8);
                    a.Modulo("6F1:60", "660:F1", m.Vin).Datos["22D10D"] = Unir(L(140100), L(140107));
                    a.Modulo("6F1:40", "640:F1", m.Vin).Km("221700", 4, 140099).Error("B1000-1B-09"); a.Modulo("6F1:12", "612:F1", m.Vin).Km("22558E", 4, 140107);
                    break;
                case "tahoe":
                    a.Nombre = "Chevrolet Tahoe 2022 (nafta)"; a.Protocolo = 7;
                    m = MotorBase("18DAF110"); m.Vin = "1GNSKPKD6NR500123"; m.Calibracion = "12690000"; m.Pids[0x01] = B(0x00, 0x07, 0x65, 0x00); m.Pids[0x31] = W(9000); m.Pids[0x30] = B(120);
                    a.Ecus.Add(m); a.Modulo("14DA1AF1", "142AF11A", m.Vin).Km("22448F", 4, 50512L * 64);
                    break;
                case "usada":
                    a.Nombre = "VW Gol Trend 2015 (nafta)";
                    a.Voltaje = "12.5V";
                    m = MotorBase("7E8");
                    m.Vin = "9BWAB45U8FT054321"; m.Calibracion = "032906032BB";
                    m.Pids[0x01] = B(0x00, 0x07, 0x65, 0x00); m.Pids[0x0C] = W(0); m.Pids[0x31] = W(21450); m.Pids[0x30] = B(255);
                    a.Ecus.Add(m);
                    a.Modulo("7E0", "7E8", m.Vin).Km("22295A", 3, 98120);
                    a.Modulo("713", "77D", "9BWAB45U6DT098765").Km("22180E", 3, 141200, 0x10).Error("C0044-29-09").KmDeFalla("C0044-29", 138420, new DateTime(2023, 5, 14, 18, 22, 5), 3).Error("U0121-00-08");
                    a.Modulo("712", "77C", m.Vin).SinErrores = true;
                    a.Modulo("714", "77E", m.Vin).Km("222203", 2, 9815);
                    a.Modulo("715", "77F", m.Vin).Error("B1000-1B-09");
                    break;
                case "sinrespuesta":
                    a.Nombre = "Contacto apagado"; a.Stn = true; a.Voltaje = "12.4V";
                    break;
                default:
                    a.Id = "sano";
                    a.Nombre = "VW Gol Trend 2015 (nafta)";
                    m = MotorBase("7E8");
                    m.Vin = "9BWAB45U8FT012345"; m.Calibracion = "032906032BB"; m.Arranques = 11930;
                    m.Pids[0x01] = B(0x00, 0x07, 0x65, 0x00);
                    m.Pids[0x21] = W(0); m.Pids[0x31] = W(21450); m.Pids[0x30] = B(255); m.Pids[0x4D] = W(0); m.Pids[0x4E] = W(9000); m.Pids[0x13] = B(3);
                    m.Prueba(0x01, 0x01, 0x0A, 3700, 0, 7400);
                    m.Prueba(0x21, 0x91, 0x01, 180, 0, 450);
                    for (int c = 1; c <= 4; c++) { m.Prueba(0xA1 + c, 0x0B, 0x24, 0, 0, 65535); m.Prueba(0xA1 + c, 0x0C, 0x24, 0, 0, 65535); }
                    a.Ecus.Add(m);
                    a.Modulo("7E0", "7E8", m.Vin).Km("22295A", 3, 87420);
                    a.Modulo("713", "77D", m.Vin).Km("22180E", 3, 87102, 0x10);
                    a.Modulo("712", "77C", m.Vin);
                    a.Modulo("714", "77E", m.Vin).Km("222203", 2, 8745);
                    a.Modulo("715", "77F", m.Vin);
                    break;
            }
            return a;
        }

        bool EsCan { get { return en50 || Protocolo >= 6; } }

        public string Responder(string cmd)
        {
            string c = cmd.ToUpperInvariant().Replace(" ", "");
            Oyendo = false;
            if (c.Length == 0) return "\r>";
            string fija;
            if (Fijas.TryGetValue(c, out fija)) return fija;
            string oir = ParaEscuchar(c); if (oir != null) return oir;
            if (c.StartsWith("AT"))
            {
                if (c == "ATZ" || c == "ATWS" || c == "ATD" || c.StartsWith("ATSP", StringComparison.Ordinal)) segunda = false;
                if (c == "ATZ" || c == "ATWS" || c == "ATPC") { Cortar(); en50 = false; }
                if (c == "ATPB810A") { pb50 = !Clon; return Clon ? "?\r\r>" : "OK\r\r>"; }
                if (c == "ATSPB") { Cortar(); en50 = pb50; linea = "50"; return "OK\r\r>"; }
                // Elegir la misma línea que ya estaba no corta la charla. Si venía de otra, sí
                if (c.StartsWith("ATSP", StringComparison.Ordinal)) { if (en50) Cortar(); en50 = false; }
                if (c == "ATFI" || c == "ATSI") { if (Protocolo != (c == "ATFI" ? 5 : 4) || protocoloElegido != Protocolo) return "?\r\r>"; bool esta = !SinContacto && (cabecera.Length == 0 || Modulos.Exists(delegate(ModuloVirtual x) { return x.Pide == cabecera; })); Cortar(); if (!esta || Reciente()) return "BUS INIT: ERROR\r\r>"; hablaron = DateTime.UtcNow; charla = true; saludo = cabecera; return "BUS INIT: OK\r\r>"; }
                if (c == "ATKW") return charla ? "1:EF 2:8F\r\r>" : "1:FF 2:FF\r\r>";
                if (c == "ATCAF0" || c == "ATCAF1") crudo = c == "ATCAF0";
                if (c == "ATZ" || c == "ATWS" || c == "ATD") { crudo = false; linea = ""; filtros.Clear(); espacios = true; extendida = ""; }
                if (c == "ATZ" || c == "ATWS") { protocoloElegido = 0; cabecera = ""; filtro = ""; flujoPropio = false; prioridad = "18"; vecesVelocidad = 0; return "\r\r" + (Clon ? "ELM327 v2.1" : Stn ? "ELM327 v2.3" : "ELM327 v1.5") + "\r\r>"; }
                if (c == "ATI") return (Clon ? "ELM327 v2.1" : Stn ? "ELM327 v2.3" : "ELM327 v1.5") + "\r\r>";
                if (c == "AT@1") return (Clon ? "?" : "OBDII to RS232 Interpreter") + "\r\r>";
                if (c == "ATPPS") return (Clon ? "?" : "00:FF F  01:FF F  02:FF F  03:32 F") + "\r\r>";
                if (Clon && (c == "ATR1" || c == "ATST32")) return "?\r\r>";
                if (c.StartsWith("ATSP") && c.Length == 5) { protocoloElegido = Convert.ToInt32(c.Substring(4), 16); return "OK\r\r>"; }
                if (c == "ATRV") return Tension() + "\r\r>";
                if (c == "ATDPN") return (Ecus.Count == 0 ? "0" : protocoloElegido > 0 ? protocoloElegido.ToString("X") : "A" + Protocolo.ToString("X")) + "\r\r>";
                if (c == "ATDP") return Elm.NombreProtocolo(Protocolo) + "\r\r>";
                if (c == "ATD") { cabecera = ""; filtro = ""; flujoPropio = false; prioridad = "18"; }
                if (Clon && (c.StartsWith("ATCRA") || c.StartsWith("ATFC"))) return "?\r\r>";
                if (c.StartsWith("ATCP")) prioridad = c.Substring(4);
                if (c.StartsWith("ATSH")) { cabecera = c.Substring(4); if (cabecera == "7DF" || cabecera == "DB33F1" || cabecera == "C233F1") cabecera = ""; else if (cabecera.Length == 6 && EsCan) cabecera = prioridad + cabecera; if (cabecera.Length > 0) vecesVelocidad = 0; /* mientras se les pregunta a las demás, está parado */ }
                if (c.StartsWith("ATCEA")) extendida = c.Substring(5);
                if (c.StartsWith("ATFCSD")) flujoDatos = c.Substring(6);
                if (c == "ATAR" || c == "ATD" || c == "ATZ" || c == "ATCRA") filtroElm = mascaraElm = 0;
                if (c == "ATAR") filtro = "";
                if (c.StartsWith("ATCRA")) filtro = c.Substring(5);
                if (c.StartsWith("ATFCSH")) flujo = c.Substring(6);
                if (c.StartsWith("ATFCSM")) flujoPropio = c == "ATFCSM1";
                if (c == "ATH0") cabeceras = false;
                if (c == "ATH1") cabeceras = true;
                return "OK\r\r>";
            }
            byte[] pedido = Elm.Hex(c);
            if (pedido == null || pedido.Length == 0) return "?\r\r>";
            if (Ecus.Count == 0) return "SEARCHING...\rUNABLE TO CONNECT\r\r>";
            if (!en50 && Protocolo >= 3 && Protocolo <= 5) { string mal = LineaVieja(); if (mal != null) return mal; }
            else if (SinContacto) return "NO DATA\r\r>";
            if (en50) return ContestarModulo(pedido);
            if (SoloProtocoloFijo && protocoloElegido != Protocolo) return (protocoloElegido == 0 ? "SEARCHING...\r" : "BUS INIT: ...") + "UNABLE TO CONNECT\r\r>";
            // La misma línea, con números del otro largo: las que los usan contestan, y las demás no dicen nada
            if (EsCan && cabecera.Length > 0 && (protocoloElegido == 6 || protocoloElegido == 7) && (Protocolo == 6 || Protocolo == 7) && protocoloElegido != Protocolo) return ContestarModulo(pedido);
            if (protocoloElegido != 0 && protocoloElegido != Protocolo) return "UNABLE TO CONNECT\r\r>";
            var sb = new StringBuilder();
            if (pedido.Length > 1 && pedido[0] == 9 && pedido[1] == 2) vecesVelocidad = 0;      // empieza una revisión: está parado
            if (crudo) return FallasGm(c);
            if (EsCan && cabecera.Length == 0 && (c == "1901FF" || c == "22F186"))
            {
                foreach (var m in Modulos)
                {
                    string id = m.Contesta.Split(':')[0]; int n; if (!m.ATodas || m.Segunda || m.Contesta.IndexOf(':') > 0 || (id.Length == 3) != (Protocolo == 6 || Protocolo == 8) || !int.TryParse(id, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out n) || (n & mascaraElm) != (filtroElm & mascaraElm)) continue;
                    sb.Append(id + (c == "1901FF" ? " 06 59 01 FF 01 00 " + m.Errores.Count.ToString("X2") : " 04 62 F1 86 01") + "\r");
                }
                return sb.Length == 0 ? "NO DATA\r\r>" : sb.ToString() + "\r>";
            }
            if (EsCan ? cabecera.Length > 0 || pedido[0] > 0x0A : cabecera.Length > 0) return ContestarModulo(pedido);
            if (!segunda) foreach (var e in Ecus)
            {
                if (filtro.Length > 0 && filtro != e.Id) continue;
                byte[] r = Contestar(e, pedido);
                if (r == null) continue;
                foreach (var linea in Tramas(e, r, pedido[0])) sb.Append(linea).Append("\r");
            }
            if (sb.Length == 0) return "NO DATA\r\r>";
            return sb.ToString() + "\r>";
        }

        // En Chevrolet cada falla viene sola, en el 5xx de la computadora, y una vacía avisa que terminó
        bool crudo;
        string FallasGm(string c)
        {
            var m = Modulos.Find(delegate(ModuloVirtual x) { return x.Pide == cabecera && x.Gm; });
            if (m == null || c != "03A9811200000000" || filtro != "5" + m.Contesta.Substring(1) || (m.Ocupada && motor != false && Ecus[0].Pids[0x0C][0] > 0)) return "NO DATA\r\r>";
            var sb = new StringBuilder(); foreach (var e in m.Errores) { var g = e.Split('-'); sb.Append(filtro + " 81 " + Hx(DtcBytes(g[0])) + " " + g[1] + " " + g[2] + " 00 00 00\r"); }
            return sb + filtro + " 81 00 00 00 13 00 00 00\r\r>";
        }

        // La línea vieja empieza con un saludo. null: la charla sigue
        string LineaVieja()
        {
            if (SinContacto) { bool estaba = charla; Cortar(); cerrada = true; charla = estaba; return estaba ? "NO DATA\r\r>" : "BUS INIT: ...ERROR\r\r>"; }
            if (!charla) { if (Reciente()) { hablaron = DateTime.UtcNow; return "BUS INIT: ...ERROR\r\r>"; } charla = true; cerrada = false; saludo = cabecera; }
            hablaron = DateTime.UtcNow;
            // Llamar a una que no está corta la charla, y el adaptador no se entera: así pasó en el Palio
            if (SoloConSaludo && cabecera.Length > 0 && !Modulos.Exists(delegate(ModuloVirtual x) { return x.Pide == cabecera; })) cerrada = true;
            if (cerrada || (SoloConSaludo && cabecera.Length > 0 && saludo != cabecera)) return "NO DATA\r\r>";
            return null;
        }
        // La computadora todavía cree que la charla anterior sigue abierta
        bool Reciente() { return NecesitaSilencio > 0 && (DateTime.UtcNow - hablaron).TotalMilliseconds < NecesitaSilencio; }
        bool pb50;

        static bool Dormida(ModuloVirtual m) { if ((DateTime.UtcNow - m.Hablo).TotalSeconds >= 5) m.Cerrada = true; return m.Cerrada; }

        string ContestarModulo(byte[] p)
        {
            string pide = cabecera + (extendida.Length > 0 ? ":" + extendida : ""); if (segunda && segundaA != SegundaVa) { Molestias++; return "CAN ERROR\r\r>"; }
            var m = Modulos.Find(delegate(ModuloVirtual x) { return x.Pide == pide && x.Segunda == segunda; }); if (m != null) m.Veces++;
            // Con el filtro abierto también entra lo que el auto manda solo
            string solos = ""; if (EsCan && filtro.Length == 0 && mascaraElm != 0) foreach (var x in Red) if (x.Red == (en50 ? "50" : "500") && x.Cada <= 200) { int n = int.Parse(x.Id, NumberStyles.HexNumber, CultureInfo.InvariantCulture); if ((n & mascaraElm) == (filtroElm & mascaraElm)) solos += x.Id + " " + Hx(x.Datos("", 0)) + "\r"; }
            if (solos.Length > 0 && m == null) return solos + "\r>";
            if (m == null || (filtro.Length > 0 && filtro != m.Contesta.Split(':')[0])) return "NO DATA\r\r>";
            // Sin decirle a quién escuchar, el adaptador muestra nada más que las de la norma (7E8 a 7EF, o las largas)
            if (EsCan && filtro.Length == 0) { string id = m.Contesta.Split(':')[0]; int n = int.Parse(id, NumberStyles.HexNumber, CultureInfo.InvariantCulture); if (mascaraElm != 0 ? (n & mascaraElm) != (filtroElm & mascaraElm) : id.Length == 3 && (n < 0x7E8 || n > 0x7EF)) return "NO DATA\r\r>"; }
            byte[] r;
            string c = BitConverter.ToString(p).Replace("-", "");
            if (m.Kwp)
            {
                bool abierta = !m.Saludo || (m.Hablando && (DateTime.UtcNow - m.Hablo).TotalSeconds < 5);
                if (c != "81" && !abierta && !m.DiceNo) return solos + "NO DATA\r\r>";
                if (abierta || c == "81") { m.Hablo = DateTime.UtcNow; m.Hablando = c != "82"; }
                if (!abierta && c != "81") r = B(0x7F, p[0], 0x11);
                else if (c == "81") { m.Saludos++; r = B(0xC1, 0xD0, 0x8F); }
                else if (c == "82") { m.Chaus++; r = B(0xC2); }
                else if (c == "17FF00") { var l = new List<byte> { 0x57, (byte)m.Errores.Count }; foreach (var e in m.Errores) { var g = e.Split('-'); l.AddRange(DtcBytes(g[0])); l.Add(Convert.ToByte(g[1], 16)); } r = l.ToArray(); }
                else if (m.Datos.ContainsKey(c)) { r = Unir(Elm.Sub(p, 0, Math.Min(2, p.Length)), m.Datos[c]); r[0] += 0x40; }
                else r = B(0x7F, p[0], p[0] == 0x21 ? 0x12 : 0x11);
            }
            else if (m.SeDuerme && Dormida(m) && c != "1081") return solos + "NO DATA\r\r>";
            else if (c == "1081") { m.Aperturas++; if (m.SeNiega) r = B(0x7F, 0x10, 0x12); else { m.Cerrada = false; r = B(0x50, 0x81); } }
            else if (m.Cerrada) return solos + "NO DATA\r\r>";
            else if (c == "22F190" && m.Vin.Length > 0) r = Unir(B(0x62, 0xF1, 0x90), Encoding.ASCII.GetBytes(m.Vin));
            else if (m.Gm && (p[0] == 0x19 || p[0] == 0x22)) r = B(0x7F, p[0], 0x11);
            else if (m.Gm && c == "1A90" && m.Vin.Length > 0) r = Unir(B(0x5A, 0x90), Encoding.ASCII.GetBytes(m.Vin));
            else if (m.Gm && c == "A98112") { if (!m.Ocupada) return "NO DATA\r\r>"; r = B(0x7F, 0xA9, 0x22); }
            else if (m.Datos.ContainsKey(c)) { r = Unir(p[0] == 0x18 || p[0] == 0x13 ? B(p[0]) : p, m.Datos[c]); r[0] += 0x40; }      // los errores de la línea vieja (18 y 13) no repiten lo que se les pidió: 58, cuántos, y de a tres
            else if (p[0] == 0x19 && !m.SinErrores && p.Length == 6) r = p[1] == 0x06 ? B(0x59, 0x06, p[2], p[3], p[4], 0x09, 0x01, 0x03) : B(0x59, 0x04, p[2], p[3], p[4], 0x09, 0x01, 0x01, 0xF4, 0x0D, 0x3C);      // cuántas veces, y a qué velocidad
            else if (p[0] == 0x19 && !m.SinErrores)
            {
                var l = new List<byte> { 0x59, p[1], 0xFF };
                foreach (var e in m.Errores) { var g = e.Split('-'); l.AddRange(DtcBytes(g[0])); l.Add(Convert.ToByte(g[1], 16)); l.Add(Convert.ToByte(g[2], 16)); }
                r = l.ToArray();
            }
            else if (m.Callada) return solos + "NO DATA\r\r>";
            else r = B(0x7F, p[0], p[0] == 0x19 ? 0x11 : m.Niega > 0 ? m.Niega : 0x31);
            m.Hablo = DateTime.UtcNow;
            if (!EsCan)
            {
                // Línea vieja, hablándole a ella sola: 80 más la cantidad, para quién, de quién, los datos y la suma. Si son muchos, la cantidad va aparte
                var v = new List<byte>(B(r.Length < 64 ? 0x80 + r.Length : 0x80, 0xF1, Convert.ToInt32(m.Contesta, 16))); if (r.Length >= 64) v.Add((byte)r.Length);
                v.AddRange(r); int suma = 0; foreach (var x in v) suma += x; v.Add((byte)suma);
                return Hx(v) + "\r\r>";
            }
            var tr = new List<string>(Tramas(new EcuVirtual { Id = m.Contesta.Split(':')[0], Pedazo = m.DesdeCero ? 0 : 1 }, r, p[0]));
            // Un mensaje largo solo sigue si el adaptador le avisa a ESA computadora que puede seguir
            bool avisa = cabecera.StartsWith("7E", StringComparison.Ordinal) && cabecera.Length == 3 ? true : flujoPropio && flujo == cabecera && flujoDatos.StartsWith(extendida + "30", StringComparison.Ordinal);
            if (tr.Count > 1 && !avisa) tr.RemoveRange(1, tr.Count - 1);
            return solos + string.Join("\r", tr.ToArray()) + "\r\r>";
        }

        byte[] Contestar(EcuVirtual e, byte[] p)
        {
            int modo = p[0];
            if (modo == 0x01 && p.Length >= 2)
            {
                int pid = p[1];
                if (pid % 0x20 == 0) return Soportados(e, pid);
                byte[] d;
                if (!e.Pids.TryGetValue(pid, out d)) return null;
                d = Variar(pid, d);
                return Unir(B(0x41, pid), d);
            }
            if (modo == 0x02 && p.Length >= 2)
            {
                int pid = p[1];
                if (e.CodigoFoto == null) return null;
                if (pid == 0x02) { var dtc = DtcBytes(e.CodigoFoto); return B(0x42, 0x02, 0x00, dtc[0], dtc[1]); }
                byte[] d;
                if (pid == 0x00) return B(0x42, 0x00, 0x00, 0x7F, 0xF8, 0x00, 0x01);
                if (!e.Foto.TryGetValue(pid, out d)) return null;
                return Unir(B(0x42, pid, 0x00), d);
            }
            if (modo == 0x03 || modo == 0x07 || modo == 0x0A)
            {
                var lista = modo == 0x03 ? e.Guardados : modo == 0x07 ? e.Pendientes : e.Permanentes;
                if (!e.Id.StartsWith("7E8") && !EsCan && lista.Count == 0 && e.Pids.Count == 0) return null;
                var l = new List<byte> { (byte)(modo + 0x40) };
                if (EsCan) l.Add((byte)lista.Count);
                foreach (var x in lista) l.AddRange(DtcBytes(x));
                if (e.Pids.Count == 0 && lista.Count == 0) return null;
                return l.ToArray();
            }
            if (modo == 0x06 && p.Length >= 2 && EsCan)
            {
                int mid = p[1];
                if (mid % 0x20 == 0)
                {
                    uint bits = 0;
                    foreach (int x in e.Modo06.Keys)
                    {
                        if (x > mid && x <= mid + 0x20) bits |= 1u << (32 - (x - mid));
                        if (x > mid + 0x20) bits |= 1u;
                    }
                    if (bits == 0) return null;
                    return B(0x46, mid, (int)(bits >> 24 & 255), (int)(bits >> 16 & 255), (int)(bits >> 8 & 255), (int)(bits & 255));
                }
                List<byte[]> l;
                if (!e.Modo06.TryGetValue(mid, out l)) return null;
                var r = new List<byte> { 0x46 };
                foreach (var g in l) r.AddRange(g);
                return r.ToArray();
            }
            if (modo == 0x09 && p.Length >= 2)
            {
                int pid = p[1];
                bool diesel = e.Pids.ContainsKey(0x51) && e.Pids[0x51][0] == 4;
                if (pid == 0x00) { byte[] mapa = B(0x49, 0x00, 0x54 | (e.Arranques > 0 && !diesel ? 1 : 0), 0x40 | (e.Arranques > 0 && diesel ? 0x20 : 0) | (e.Serie.Length > 0 ? 8 : 0), 0x00, 0x00); return EsCan ? mapa : Unir(B(0x49, 0x00, 0x01), Elm.Sub(mapa, 2, 4)); }
                if (e.Arranques > 0 && pid == (diesel ? 0x0B : 0x08))
                {
                    // Dieciséis datos de dos bytes: las veces que pudo chequear, los arranques y, de cada chequeo, las veces que se hizo y las que se podía
                    var l = new List<byte>(B(0x49, pid, 0x10)); l.AddRange(W(e.Arranques / 3)); l.AddRange(W(e.Arranques));
                    for (int i = 0; i < 14; i++) l.AddRange(W(e.Arranques / (i % 2 == 0 ? 6 : 3)));
                    return l.ToArray();
                }
                if (pid == 0x02 && e.Vin.Length > 0) return Unir(B(0x49, 0x02, 0x01), Encoding.ASCII.GetBytes(e.Vin));
                if (pid == 0x0D && e.Serie.Length > 0) return Unir(B(0x49, 0x0D, 0x01), Encoding.ASCII.GetBytes(e.Serie));
                if (pid == 0x04 && e.Calibracion.Length > 0) { var cal = (e.Calibracion + new string('\0', 16)).Substring(0, 16); return Unir(B(0x49, 0x04, 0x01), Encoding.ASCII.GetBytes(cal)); }
                return null;
            }
            return null;
        }

        byte[] Soportados(EcuVirtual e, int basePid)
        {
            uint bits = 0;
            var todos = new List<int>(e.Pids.Keys);
            if (e.Pids.Count > 0) { todos.Add(0x01); }
            foreach (int pid in todos)
            {
                if (pid > basePid && pid <= basePid + 0x20) bits |= 1u << (32 - (pid - basePid));
                // Si hay PIDs más arriba, se avisa con el último bit del bloque
                if (pid > basePid + 0x20) bits |= 1u;
            }
            if (bits == 0 && basePid > 0) return null;
            return B(0x41, basePid, (int)(bits >> 24 & 255), (int)(bits >> 16 & 255), (int)(bits >> 8 & 255), (int)(bits & 255));
        }

        // Hace de cuenta que el motor está apagado y que en un ratito le dan arranque
        public void EmpezarArranque() { arranque = (DateTime.UtcNow - inicio).TotalSeconds + 2.4; seApago = false; }
        string Tension()
        {
            double s = (DateTime.UtcNow - inicio).TotalSeconds - arranque;
            if (double.IsNaN(s) || s > 25) { arranque = double.NaN; double t; double.TryParse(Voltaje.TrimEnd('V'), NumberStyles.Float, CultureInfo.InvariantCulture, out t); return motor == false && t > 13 ? VoltReposo.ToString("0.0", CultureInfo.InvariantCulture) + "V" : motor == true && t < 13 ? "14.1V" : Voltaje; }
            double carga; double.TryParse(Voltaje.TrimEnd('V'), NumberStyles.Float, CultureInfo.InvariantCulture, out carga); if (carga < 13) carga = 14.1;
            if (s > 0.3 && SeApagaAlArrancar && !seApago) { seApago = true; return "LV RESET\r\rELM327 v1.5"; }
            double v = s < 0 ? VoltReposo : s < 0.08 ? VoltArranque - 1.1 : s < 1.1 ? VoltArranque + 0.25 * Math.Sin(s * 38) : Math.Min(carga, VoltReposo + (s - 1.1) * 1.6);
            return v.ToString("0.0", CultureInfo.InvariantCulture) + "V";
        }

        byte[] Variar(int pid, byte[] d)
        {
            double s = (DateTime.UtcNow - inicio).TotalSeconds;
            if (motor == false && (pid == 0x0C || pid == 0x0D || pid == 0x04)) return new byte[d.Length];
            // Uno que está parado, recién arrancado: regulando y caliente
            if (motor == true && Ecus[0].Pids[0x0C][0] == 0) { if (pid == 0x0C) return W(3400); if (pid == 0x05) return B(128); if (pid == 0x04) return B(70); if (pid == 0x03) return B(2, 0); if (pid == 0x42) return W(14100); }
            if (Quieto && (pid != 0x0C || double.IsNaN(arranque))) return d;
            if (pid == 0x0D) vecesVelocidad++;
            double vel = vecesVelocidad < 40 ? 0 : Math.Max(0, 50 * Math.Sin(s / 7.0) + 10);
            if (pid == 0x0D) { if (d[0] == 0 && Id == "viejo") return d; return B((int)vel); }
            if (pid == 0x0C)
            {
                if (!double.IsNaN(arranque) && s < arranque + 12) return W(s < arranque + 1.1 ? 0 : 3400);
                int rpm = d[0] * 256 + d[1];
                if (rpm == 0) return d;
                double base4 = rpm + vel * 28 * 4;
                int ruido = Calienta && vel < 1 ? 600 : 160;   // el Corolla con fallas tiene el ralentí inestable
                return W((int)(base4 + azar.Next(-ruido, ruido)));
            }
            if (pid == 0x05 && Calienta) return B(Math.Min(151, d[0] + (int)(s / 2)));
            if (pid == 0x04 && d[0] > 0) return B(Math.Max(0, Math.Min(255, d[0] + azar.Next(-6, 6))));
            if (pid == 0x10) { int v = d[0] * 256 + d[1]; return W(v + azar.Next(-25, 25)); }
            if (pid == 0x06) return B(Math.Max(0, Math.Min(255, d[0] + azar.Next(-4, 4))));
            if (pid == 0x42) { int v = d[0] * 256 + d[1]; return W(v + azar.Next(-60, 60)); }
            return d;
        }

        static byte[] Unir(byte[] a, byte[] b) { var r = new byte[a.Length + b.Length]; a.CopyTo(r, 0); b.CopyTo(r, a.Length); return r; }

        public static byte[] DtcBytes(string c)
        {
            int letra = "PCBU".IndexOf(c[0]);
            int n = int.Parse(c.Substring(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            int a = (letra << 6) | ((n >> 12) & 3) << 4 | ((n >> 8) & 0x0F);
            return B(a, n & 255);
        }

        static string Hx(IEnumerable<byte> b)
        {
            var sb = new StringBuilder();
            foreach (var x in b) sb.Append(x.ToString("X2")).Append(' ');
            return sb.ToString().TrimEnd();
        }

        IEnumerable<string> Tramas(EcuVirtual e, byte[] datos, int modo)
        {
            var r = new List<string>();
            if (EsCan)
            {
                string cab = (cabeceras ? e.Id + " " : "") + (extendida.Length > 0 && cabecera.Length > 0 ? (cabecera == "750" ? extendida : "F1") + " " : ""); int menos = extendida.Length > 0 && cabecera.Length > 0 ? 1 : 0;
                if (datos.Length <= 7 - menos) { r.Add(cab + datos.Length.ToString("X2") + " " + Hx(datos)); return r; }
                var l = new List<byte> { (byte)(0x10 | (datos.Length >> 8 & 0x0F)), (byte)(datos.Length & 255) };
                for (int i = 0; i < 6 - menos; i++) l.Add(datos[i]);
                r.Add(cab + Hx(l));
                int sec = e.Pedazo;
                for (int i = 6 - menos; i < datos.Length; i += 7 - menos)
                {
                    var f = new List<byte> { (byte)(0x20 | (sec & 0x0F)) };
                    for (int j = i; j < i + 7 - menos; j++) f.Add(j < datos.Length ? datos[j] : (byte)0);
                    r.Add(cab + Hx(f));
                    sec++;
                }
                return r;
            }
            // K-line: cabecera 48 6B <ecu>, hasta 7 bytes de datos por trama, suma de control al final
            byte origen = byte.Parse(e.Id, NumberStyles.HexNumber);
            var partes = new List<byte[]>();
            if ((modo == 0x03 || modo == 0x07 || modo == 0x0A) && datos.Length > 7)
            {
                for (int i = 1; i < datos.Length; i += 6)
                {
                    var f = new List<byte> { datos[0] };
                    for (int j = i; j < i + 6; j++) f.Add(j < datos.Length ? datos[j] : (byte)0);
                    partes.Add(f.ToArray());
                }
            }
            else if (modo == 0x09 && datos.Length > 7)
            {
                int sec = 1;
                for (int i = 3; i < datos.Length; i += 4, sec++)
                {
                    var f = new List<byte> { datos[0], datos[1], (byte)sec };
                    for (int j = i; j < i + 4; j++) f.Add(j < datos.Length ? datos[j] : (byte)0);
                    partes.Add(f.ToArray());
                }
            }
            else if (modo == 0x03 || modo == 0x07 || modo == 0x0A)
            {
                var f = new List<byte>(datos);
                while (f.Count < 7) f.Add(0);
                partes.Add(f.ToArray());
            }
            else partes.Add(datos);
            foreach (var p in partes)
            {
                var f = new List<byte> { 0x48, 0x6B, origen };
                f.AddRange(p);
                int suma = 0; foreach (var x in f) suma += x;
                f.Add((byte)(suma & 255));
                r.Add(cabeceras ? Hx(f) : Hx(p));
            }
            return r;
        }
    }
}

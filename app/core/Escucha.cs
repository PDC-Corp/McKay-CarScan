// MCKAY CARSCAN - Escucha: oír lo que las computadoras del auto se dicen entre ellas, y traducirlo. NO LE MANDA NADA AL AUTO.
// Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE).
//
// Las computadoras se mandan mensajes todo el tiempo por la misma línea que usa el enchufe (contactos 6 y 14). Preguntar es hablar; esto es solo oír.
// Se hizo con el manual de los chips STN (STP, STPBR, STFAC, STFPA, STM) y la hoja de datos del ELM327 (TP, CSM, CF, CM, MA).
// El adaptador queda en modo silencioso: ni siquiera avisa que recibió. Qué quiere decir cada mensaje sale de app\datos\mensajes.tsv.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;

namespace McKayCarScan
{
    // Cada línea donde el adaptador puede escuchar
    public class RedAuto
    {
        public string Id, Nombre;
        public bool Largos;            // los mensajes tienen número largo (29 bits)
        public int Tandas = 1;         // en cuántas partes se escucha, para que el adaptador dé abasto
        public string[] Stn, Elm;      // cómo se elige en un chip STN y en un ELM327 común. null: no puede

        public static readonly RedAuto[] Todas =
        {
            new RedAuto { Id = "500", Nombre = "500 kbps", Tandas = 8, Stn = new[] { "STP31" }, Elm = new[] { "ATTP6" } },
            new RedAuto { Id = "500x", Nombre = "500 kbps, números largos", Largos = true, Stn = new[] { "STP32" }, Elm = new[] { "ATTP7" } },
            new RedAuto { Id = "250", Nombre = "250 kbps", Tandas = 4, Stn = new[] { "STP31", "STPBR250000" }, Elm = new[] { "ATTP8" } },
            new RedAuto { Id = "250x", Nombre = "250 kbps, números largos", Largos = true, Stn = new[] { "STP32", "STPBR250000" }, Elm = new[] { "ATTP9" } },
            new RedAuto { Id = "125", Nombre = "125 kbps", Tandas = 2, Stn = new[] { "STP31", "STPBR125000" }, Elm = new[] { "ATTPB" } },
            new RedAuto { Id = "50", Nombre = "50 kbps", Stn = new[] { "STP31", "STPBR50000" }, Elm = new[] { "ATTPC" } },
            new RedAuto { Id = "50x", Nombre = "50 kbps, números largos", Largos = true, Stn = new[] { "STP32", "STPBR50000" } }
        };
        // Los contactos 3 y 11 de los Ford y los Mazda. Aparte: no se ofrecen para escuchar, son para saber a qué velocidad van antes de hablar por ahí
        static readonly RedAuto[] Segunda = { new RedAuto { Id = "3y11-125", Nombre = "3 y 11, a 125 kbps", Tandas = 2, Stn = new[] { "STP51" } }, new RedAuto { Id = "3y11-500", Nombre = "3 y 11, a 500 kbps", Tandas = 4, Stn = new[] { "STP51", "STPBR500000" } } };
        public static RedAuto Por(string id) { foreach (var r in Todas) if (r.Id == id) return r; foreach (var r in Segunda) if (r.Id == id) return r; return null; }
    }

    // Un mensaje: siempre lo manda la misma computadora, con el mismo número, muchas veces por segundo
    public class MensajeRed
    {
        public const int Tope = 40;
        public string Id = "";
        public int Veces, Largo = -1, Raros;
        public byte[] Primero, Ultimo, Unos, Ceros;                     // Unos y Ceros: qué bits estuvieron alguna vez prendidos y alguna vez apagados
        public readonly List<string> Valores = new List<string>();      // los distintos, en orden de aparición
        public bool HayMas;                                             // hubo más de los que se guardan

        public bool Sumar(byte[] d)
        {
            if (Largo >= 0 && d.Length != Largo) { Raros++; return false; }
            if (Largo < 0) { Largo = d.Length; Primero = d; Unos = new byte[d.Length]; Ceros = new byte[d.Length]; }
            Ultimo = d; Veces++;
            for (int i = 0; i < d.Length; i++) { Unos[i] |= d[i]; Ceros[i] |= (byte)~d[i]; }
            string h = Texto(d);
            if (!Valores.Contains(h)) { if (Valores.Count < Tope) Valores.Add(h); else HayMas = true; }
            return true;
        }
        // Los bits que no cambiaron nunca
        public byte Fijos(int i) { return (byte)~(Unos[i] & Ceros[i]); }
        public bool Quieto { get { return Valores.Count <= 1; } }
        public static string Texto(byte[] d) { return d == null || d.Length == 0 ? "" : BitConverter.ToString(d).Replace("-", " "); }
    }

    // Todo lo que se oyó en una línea
    public class CapturaRed
    {
        public string Red = "500";
        public readonly SortedDictionary<string, MensajeRed> Mensajes = new SortedDictionary<string, MensajeRed>(StringComparer.Ordinal);
        public int Total, Raras, Llenos;        // Llenos: cuántas veces el adaptador no dio abasto
        public bool NoConoce, Reinicio;         // no tiene el comando · se reinició en el medio
        public double Segundos;

        public MensajeRed De(string id) { MensajeRed m; return Mensajes.TryGetValue(id, out m) ? m : null; }

        // Suma lo que mostró el adaptador. Devuelve si se llenó
        public bool Sumar(string texto, bool largos)
        {
            bool lleno = false; int cab = largos ? 8 : 3;
            var ls = (texto ?? "").Replace('\n', '\r').Split('\r');
            int ultima = -1; for (int i = 0; i < ls.Length; i++) if (EsHex(ls[i].Replace(" ", ""))) ultima = i;
            for (int i = 0; i < ls.Length; i++)
            {
                string h = ls[i].Replace(" ", "").ToUpperInvariant();
                if (h.Length == 0) continue;
                if (!EsHex(h))
                {
                    if (h.IndexOf("BUFFERFULL", StringComparison.Ordinal) >= 0) { lleno = true; Llenos++; }
                    else if (h.IndexOf("LVRESET", StringComparison.Ordinal) >= 0 || h.StartsWith("ELM327", StringComparison.Ordinal)) Reinicio = true;
                    else if (h == "?") NoConoce = true;
                    else if (h != "STOPPED" && h != "OK" && h != "NODATA" && !h.StartsWith("ST", StringComparison.Ordinal) && !h.StartsWith("AT", StringComparison.Ordinal)) Raras++;
                    continue;
                }
                int resto = h.Length - cab;
                if (resto < 0 || resto > 16 || resto % 2 != 0) { Raras++; continue; }
                string id = h.Substring(0, cab);
                var d = new byte[resto / 2];
                for (int k = 0; k < d.Length; k++) d[k] = byte.Parse(h.Substring(cab + k * 2, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
                MensajeRed m;
                bool esta = Mensajes.TryGetValue(id, out m);
                // El último renglón puede haber quedado por la mitad al frenar: si es más corto que los demás, no se cuenta
                if (i == ultima && d.Length < 8 && esta && d.Length != m.Largo) continue;
                if (!esta) { m = new MensajeRed { Id = id }; Mensajes[id] = m; }
                if (m.Sumar(d)) Total++; else Raras++;
            }
            return lleno;
        }
        static bool EsHex(string s) { if (s.Length == 0) return false; foreach (char c in s) if (!Uri.IsHexDigit(c)) return false; return true; }

        // El número de chasis, si las computadoras se lo pasan entre ellas. En Peugeot y Citroën viene en tres pedazos
        public string Chasis(string familia)
        {
            string v = familia == "psa" ? Letras("4D2", 3) + Letras("492", 6) + Letras("4B2", 8) : "";
            if (v.Length != 17) return "";
            foreach (char c in v) if (!((c >= '0' && c <= '9') || (c >= 'A' && c <= 'Z')) || c == 'I' || c == 'O' || c == 'Q') return "";
            return v;
        }
        string Letras(string id, int n)
        {
            var m = De(id); if (m == null || m.Largo != n || !m.Quieto) return "";
            var sb = new StringBuilder(); foreach (byte b in m.Ultimo) sb.Append((char)b); return sb.ToString().ToUpperInvariant();
        }
    }

    // Dónde está cada dato adentro de un mensaje y qué quiere decir
    public class SenalRed
    {
        public string Familia, Red, Id, Dato, Unidad, Grupo, Certeza, Visto, Fuentes, Nombre, Solo = "";
        public int Desde, Hasta, Inicio, Cuantos;          // cuántos bytes tiene que tener el mensaje, y qué bits
        public bool Intel, ConSigno;
        public double Por = 1, Mas;
        public readonly HashSet<double> Nada = new HashSet<double>();
        public readonly Dictionary<int, string> Valores = new Dictionary<int, string>();
        public const int Otro = int.MinValue;              // qué dice cualquier valor que no está en la lista
        public string Que(double v) { string t; return Valores.TryGetValue((int)Math.Round(v), out t) || Valores.TryGetValue(Otro, out t) ? t : ""; }
        public string Ficha { get { return "red:" + Familia + ":" + Id + ":" + Dato + ":" + Inicio; } }

        public static bool Bits(byte[] d, int inicio, int cuantos, bool intel, out ulong v)
        {
            v = 0;
            if (intel)
            {
                for (int i = cuantos - 1; i >= 0; i--) { int b = inicio + i; if (b / 8 >= d.Length) return false; v = (v << 1) | (ulong)((d[b / 8] >> (b % 8)) & 1); }
                return true;
            }
            int p = inicio;      // el orden Motorola: del bit más alto para abajo, y sigue en el byte de al lado
            for (int i = 0; i < cuantos; i++) { if (p / 8 >= d.Length) return false; v = (v << 1) | (ulong)((d[p / 8] >> (p % 8)) & 1); p = p % 8 == 0 ? p + 15 : p - 1; }
            return true;
        }

        public bool Sirve(int largo) { return (Desde == 0 || largo >= Desde) && (Hasta == 0 || largo <= Hasta); }

        // NaN: el mensaje no lo trae o dice «no lo sé»
        public double Leer(byte[] d)
        {
            ulong c;
            if (d == null || !Sirve(d.Length) || !Bits(d, Inicio, Cuantos, Intel, out c) || Nada.Contains((double)c)) return double.NaN;
            double n = ConSigno && (c >> (Cuantos - 1) & 1) == 1 ? (double)c - Math.Pow(2, Cuantos) : (double)c;
            return n * Por + Mas;
        }
    }

    // Un dato ya traducido
    public class DatoRed
    {
        public SenalRed Senal;
        public double Valor = double.NaN;
        public string Texto = "";
        public bool Avisa, Cambio;         // hay algo para mirar · fue cambiando mientras se escuchaba
        public int Veces;
        public string Nombre { get { return Senal.Nombre; } }
        public string Id { get { return Senal.Id; } }
        public bool OtraRed;               // se vio en un auto real, pero con una red de otra generación
        public bool Confirmada { get { return Senal.Certeza == "probable" && !OtraRed; } }
    }

    // Lo que el auto avisa solo, por la red. Aparece solo si avisa: que no avise no quiere decir que ande (un auto sin sensor de pastillas también diría «bien»). Los lugares salen de una base
    // (PSA-RE) y todavía no se vio ninguno prendido en un auto de verdad: va «a probar» y en amarillo, nunca en rojo
    public static class AvisosRed
    {
        // dato · tarjeta · solo con el motor en marcha (antes de arrancar es normal) · título · qué hacer
        static readonly string[][] Tabla = {
            new[] { "worn_brake_pads_indicator", "frenos", "", "El auto avisa que las pastillas de freno están gastadas", "Lo dice el sensor de las pastillas. Pedí que las miren." },
            new[] { "brake_fluid_level_alert", "frenos", "", "El auto avisa que falta líquido de frenos", "Mirá el depósito antes de salir a probarlo." },
            new[] { "abs_fault_lamp_request", "frenos", "x", "El ABS pide prender su luz", "Fijate si la luz del ABS está prendida en el tablero." },
            new[] { "asr_esp_fault_lamp_request", "frenos", "x", "El control de estabilidad pide prender su luz", "Fijate si está prendida en el tablero." },
            new[] { "rear_left_wheel_speed_sensor_fault", "frenos", "", "Un sensor de rueda avisa una falla: trasera izquierda", "Es el que usa el ABS." },
            new[] { "rear_right_wheel_speed_sensor_fault", "frenos", "", "Un sensor de rueda avisa una falla: trasera derecha", "Es el que usa el ABS." },
            new[] { "coolant_temperature_alert", "refrigeracion", "x", "El auto avisa que el motor está muy caliente", "Apagalo y dejalo enfriar antes de seguir." },
            new[] { "oil_pressure_alert_lamp", "motor", "x", "El auto avisa poca presión de aceite", "Apagá el motor y mirá el nivel antes de seguir." },
            new[] { "engine_degraded_mode", "motor", "x", "El motor está en modo de emergencia", "Se limita la potencia para cuidarse. Fijate qué falla tiene guardada." },
            new[] { "eps_warning_lamp_state", "direccion", "x", "La dirección pide prender su luz", "Fijate si está prendida en el tablero, y si el volante está duro." },
            new[] { "eps_warning_lamp_state_2", "direccion", "x", "La dirección pide prender su luz", "Fijate si está prendida en el tablero, y si el volante está duro." },
            new[] { "fuel_gauge_diagnostic", "tanque", "", "El medidor de nafta avisa una falla", "Lo que marca la aguja puede no ser cierto." },
            new[] { "low_beam_left_fault", "luces", "", "El auto avisa que falla la luz baja izquierda", "Prendela y fijate si anda." },
            new[] { "low_beam_right_fault", "luces", "", "El auto avisa que falla la luz baja derecha", "Prendela y fijate si anda." },
            new[] { "high_beam_left_fault", "luces", "", "El auto avisa que falla la luz alta izquierda", "Prendela y fijate si anda." },
            new[] { "high_beam_right_fault", "luces", "", "El auto avisa que falla la luz alta derecha", "Prendela y fijate si anda." }
        };
        static string[] De(string dato) { return Array.Find(Tabla, delegate(string[] x) { return x[0] == dato; }); }
        public static string De(DatoRed d) { var x = De(d.Senal.Dato); return x == null ? "" : x[1]; }
        // En qué tarjeta va. "": no es uno de estos
        public static string Tarjeta(string titulo) { var x = Array.Find(Tabla, delegate(string[] y) { return y[3] == titulo; }); return x == null ? "" : x[1]; }

        // Con el motor en marcha: lo que dijo la misma red en ese momento, y si no se oyó, lo que se leyó
        static bool Andando(Revision rv) { var r = rv.Red.Datos.Find(delegate(DatoRed d) { return d.Senal.Dato == "engine_speed" || d.Senal.Dato == "rpm"; }); return r != null ? r.Valor > 300 : rv.EnMarcha; }
        public static List<DatoRed> Prendidos(Revision rv)
        {
            var l = new List<DatoRed>(); if (rv == null || rv.Red == null || rv.Red.De != DateTime.MinValue) return l; bool anda = Andando(rv);      // los de otro día no son de hoy
            foreach (var d in rv.Red.Datos) { var x = d.Avisa && d.Senal.Grupo == "aviso" ? De(d.Senal.Dato) : null; if (x != null && (x[2].Length == 0 || anda) && !l.Exists(delegate(DatoRed o) { return De(o.Senal.Dato)[3] == x[3]; })) l.Add(d); }
            return l;
        }
        public static void Agregar(Revision rv, List<Hallazgo> h)
        {
            foreach (var d in Prendidos(rv)) { var x = De(d.Senal.Dato); h.Add(new Hallazgo { Nivel = "atencion", Titulo = x[3], Detalle = x[4] + " Lo mandó una computadora del auto por la red. A probar: la app todavía no lo comprobó en un auto con ese problema.", Certeza = "dudoso", Porque = "Sale de la base " + (d.Senal.Fuentes == "opendbc" ? "opendbc" : "PSA-RE") + ", y todavía no se vio en un auto que lo tuviera.", Ficha = d.Senal.Ficha }); }
        }
    }

    // El reloj que la carrocería de los Peugeot y Citroën manda por la red (mensaje 552): cuenta desde la última vez que se quedó sin corriente y volvió. Segundos, y en la primera
    // generación también días y años (PSA-RE). En un 208 siguió contando con el auto dormido, y en un C3 las dos escuchas dieron el mismo segundo de arranque
    public static class RelojPsa
    {
        // Cuántos segundos lleva. NaN: no lo trae, o dice «no lo sé»
        public static double Segundos(CapturaRed c)
        {
            double no = double.NaN; var m = c == null || c.Red != "500" ? null : c.De("552"); if (m == null || m.Ultimo == null) return no; var d = m.Ultimo; double seg;
            if (m.Largo == 5) { int s = d[0] << 12 | d[1] << 4 | d[2] >> 4, dias = (d[2] & 15) << 8 | d[3]; if (s >= 86400 || dias == 4095 || d[4] == 255) return no; seg = s + (dias + d[4] * 365.25) * 86400; }
            else if (m.Largo == 8) { double t = d[0] * 16777216.0 + d[1] * 65536 + d[2] * 256 + d[3]; if (t >= 4294967294.0 || t <= 0) return no; seg = t / 10; }
            else return no;
            return seg < 60 || seg > 86400.0 * 365 * 25 ? no : seg;
        }
    }

    // Peugeot y Citroën tienen dos generaciones de red. Unos mensajes se vieron en un auto de la primera (un 207 de 2008) y otros en uno de la segunda (un 208 de 2016): cada dato
    // vale como confirmado solo en los autos de la generación donde se vio. Cuál tiene cada modelo lo anota PSA-RE; de los que no se sabe seguro, se dice «a probar»
    public static class RedPsa
    {
        static readonly string[] Primera = { "307|2006|2011", "407|2004|2011", "308|2008|2014", "408|2010|2022", "3008|2009|2016", "5008|2009|2016", "C3|2012|2021", "C3 Picasso|2009|2017", "C3 Aircross|2010|2019", "C4|2005|2012", "C4 Picasso|2006|2013", "3|2010|2015" };
        // De la segunda, los que usan la misma versión que el 208 que se leyó (AEE2010.eco)
        static readonly string[] Como208 = { "208|2012|2023", "2008|2013|2023", "301|2012|2022", "C-Elysée|2012|2022", "C4 Cactus|2014|2018" };
        public static bool EsComo208(string modelo, int anio)
        {
            foreach (var x in Como208) { var p = x.Split('|'); if (p[0] == modelo) return anio >= int.Parse(p[1], CultureInfo.InvariantCulture) && anio <= int.Parse(p[2], CultureInfo.InvariantCulture); }
            return false;
        }
        // Si el dato se vio en un auto con la misma red que este. De los que no se sabe cuál usan, tiene que haberse visto en las dos
        public static bool Visto(SenalRed s, string modelo, int anio) { return Visto(s, modelo, anio, 0); }
        public static bool Visto(SenalRed s, string modelo, int anio, int gen)
        {
            bool en1 = s.Visto.IndexOf("Peugeot 207", StringComparison.Ordinal) >= 0, en2 = s.Visto.IndexOf("Peugeot 208", StringComparison.Ordinal) >= 0;
            return gen == 1 || (gen == 0 && EsPrimera(modelo, anio)) ? en1 : EsComo208(modelo, anio) ? en2 : en1 && en2;
        }
        // Cuál es, mirando lo que manda y no el modelo: el 552 de la primera trae 5 bytes (un reloj) y el de la segunda 8 (el reloj y los km). 0: no se oyó
        public static int Generacion(CapturaRed c) { var m = c == null ? null : c.De("552"); return m == null ? 0 : m.Largo == 5 ? 1 : m.Largo == 8 ? 2 : 0; }
        public static bool EsPrimera(string modelo, int anio)
        {
            foreach (var x in Primera) { var p = x.Split('|'); if (p[0] == modelo) return anio >= int.Parse(p[1], CultureInfo.InvariantCulture) && anio <= int.Parse(p[2], CultureInfo.InvariantCulture); }
            return false;
        }
    }

    public static class MensajesDb
    {
        static readonly List<SenalRed> todas = new List<SenalRed>();
        static readonly CultureInfo ci = new CultureInfo("es-AR");
        public static int Cantidad { get { return todas.Count; } }
        public static IEnumerable<SenalRed> Todas { get { return todas; } }

        public static void Cargar(string carpeta)
        {
            todas.Clear();
            string f = Path.Combine(carpeta, "mensajes.tsv");
            if (!File.Exists(f)) return;
            foreach (var l in File.ReadAllLines(f, Encoding.UTF8))
            {
                var p = l.Split('\t');
                if (p.Length < 16 || l.StartsWith("#", StringComparison.Ordinal)) continue;
                var s = new SenalRed { Familia = p[0], Red = p[1], Id = p[2], Dato = p[4], Por = Numero(p[6]), Mas = Numero(p[7]), Unidad = p[8], Grupo = p[11], Certeza = p[12], Visto = p[13], Fuentes = p[14], Nombre = p[15], Solo = p.Length > 16 ? p[16] : "" };
                var g = p[3].Split(':');
                if (p[3].Length > 0) { s.Desde = Entero(g[0]); s.Hasta = Entero(g[g.Length - 1]); }
                int barra = p[5].IndexOf('|'), arroba = p[5].IndexOf('@'); if (barra < 1 || arroba < barra + 2 || arroba + 1 >= p[5].Length) continue;      // un renglón roto no se usa
                s.Inicio = Entero(p[5].Substring(0, barra)); s.Cuantos = Entero(p[5].Substring(barra + 1, arroba - barra - 1));
                s.Intel = p[5][arroba + 1] == '1'; s.ConSigno = p[5].EndsWith("-", StringComparison.Ordinal);
                foreach (var x in p[9].Split(',')) if (x.Trim().Length > 0) s.Nada.Add(Numero(x));
                foreach (var x in p[10].Split(';')) { int e = x.IndexOf('='); if (e > 0) s.Valores[x[0] == '*' ? SenalRed.Otro : Entero(x.Substring(0, e))] = x.Substring(e + 1); }
                todas.Add(s);
            }
        }
        static int Entero(string s) { int n; int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out n); return n; }
        static double Numero(string s) { double n; double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out n); return n; }

        public static List<SenalRed> De(string familia, string red) { return todas.FindAll(delegate(SenalRed s) { return s.Familia == familia && (red.Length == 0 || s.Red == red); }); }
        public static SenalRed PorFicha(string ficha) { return todas.Find(delegate(SenalRed s) { return s.Ficha == ficha; }); }
        // Los mensajes que traen los km en esta marca
        // Las luces de falla que se oyen en esa línea
        public static List<string> IdsAviso(string familia, string red)
        {
            var l = new List<string>(); foreach (var s in De(familia, red)) if (s.Grupo == "aviso" && !l.Contains(s.Id)) l.Add(s.Id); return l;
        }
        public static List<string> IdsKm(string familia, string red)
        {
            var l = new List<string>();
            foreach (var s in De(familia, red)) if (s.Grupo == "km" && !l.Contains(s.Id)) l.Add(s.Id);
            return l;
        }

        public static string Decir(SenalRed s, double v)
        {
            if (s.Valores.Count > 0) return s.Que(v).TrimStart('!');
            int dec = s.Grupo == "km" || s.Unidad == "rpm" || s.Por >= 1 || Math.Abs(v) >= 100 ? 0 : 1;
            return v.ToString("N" + dec, ci) + (s.Unidad.Length > 0 ? (s.Unidad == "%" || s.Unidad == "°" ? "" : " ") + s.Unidad : "");
        }

        // Todo lo que se puede traducir de lo que se oyó
        public static List<DatoRed> Traducir(CapturaRed c, string familia)
        {
            var l = new List<DatoRed>();
            if (c == null) return l;
            foreach (var s in De(familia, c.Red))
            {
                var m = c.De(s.Id);
                if (m == null || !s.Sirve(m.Largo)) continue;
                double v = s.Leer(m.Ultimo);
                if (double.IsNaN(v)) continue;
                string t = Decir(s, v); if (t.Length == 0) continue;
                bool cambio = false;
                foreach (var x in m.Valores) { double o = s.Leer(Elm.Hex(x)); if (!double.IsNaN(o) && Math.Abs(o - v) > s.Por * 0.5) { cambio = true; break; } }
                bool avisa = s.Que(v).StartsWith("!", StringComparison.Ordinal);
                // Para avisar algo tiene que haberlo dicho siempre, y más de una vez
                l.Add(new DatoRed { Senal = s, Valor = v, Texto = t, Cambio = cambio, Avisa = avisa && !cambio && m.Veces >= 2, Veces = m.Veces });
            }
            return l;
        }

        // Lo mismo, sabiendo qué auto es: marca lo que se vio solo en autos con otra red
        public static List<DatoRed> Traducir(CapturaRed c, string familia, string modelo, int anio)
        {
            var l = Traducir(c, familia); if (familia != "psa") return l;
            // Manda lo que se oyó. En un C3 sin año se usó la tabla de los autos nuevos, y decía «Motor: apagado» con el motor en marcha
            int gen = RedPsa.Generacion(c); bool primera = gen == 1 || (gen == 0 && RedPsa.EsPrimera(modelo, anio));
            if (primera) l.RemoveAll(delegate(DatoRed d) { return d.Senal.Solo == "2010"; }); else if (gen == 2 || modelo.Length > 0) l.RemoveAll(delegate(DatoRed d) { return d.Senal.Solo == "2004"; });
            foreach (var d in l) d.OtraRed = !RedPsa.Visto(d.Senal, modelo, anio, gen);
            return l;
        }

        // Los km: tienen que ser siempre los mismos y ser un número que pueda ser. Si el mismo mensaje se puede leer de dos formas, no se elige ninguna
        public static List<DatoRed> Km(CapturaRed c, string familia, string modelo, int anio)
        {
            var l = Traducir(c, familia, modelo, anio).FindAll(delegate(DatoRed d) { return d.Senal.Grupo == "km" && !d.Cambio && d.Valor >= 1 && d.Valor <= 1500000; });
            l.RemoveAll(delegate(DatoRed d) { return l.Exists(delegate(DatoRed o) { return o != d && o.Id == d.Id && Math.Abs(o.Valor - d.Valor) > 1; }); });
            return l;
        }
    }

    // Lo que quedó de escuchar un auto
    public class EscuchaLeida
    {
        // noleida · ok (se oyó algo) · silencio (no se oyó nada) · nopuede (el adaptador no sabe) · notiene (lectura guardada sin esa parte) · fallo
        public string Estado = "noleida";
        public string Porque = "";
        public string Familia = "", Modelo = ""; public int Anio;
        // De qué auto es: define cómo se traduce y qué tan confirmado está
        public void Es(Revision rv)
        {
            if (rv == null) return; string f = ModulosDb.FamiliaDe(rv.Auto, rv.Marca); if (f.Length == 0) return;
            Familia = f; Modelo = rv.Auto.Modelo; int.TryParse(rv.Auto.Anio.Length > 0 ? rv.Auto.Anio : rv.AnioModelo, out Anio);
        }
        public bool Entera;                          // se escuchó toda la línea, no solo los mensajes de los km
        public DateTime De = DateTime.MinValue;      // se oyó en una revisión anterior del mismo auto. MinValue: en esta
        public readonly List<CapturaRed> Capturas = new List<CapturaRed>();      // una por cada línea donde se oyó algo
        public CapturaRed Principal { get { CapturaRed m = null; foreach (var c in Capturas) if (m == null || c.Mensajes.Count > m.Mensajes.Count) m = c; return m; } }

        public List<DatoRed> Datos { get { var l = new List<DatoRed>(); foreach (var c in Capturas) l.AddRange(MensajesDb.Traducir(c, Familia, Modelo, Anio)); return l; } }
        public List<DatoRed> Km { get { var l = new List<DatoRed>(); foreach (var c in Capturas) l.AddRange(MensajesDb.Km(c, Familia, Modelo, Anio)); return l; } }
        public string Chasis { get { foreach (var c in Capturas) { string v = c.Chasis(Familia); if (v.Length > 0) return v; } return ""; } }
        public int Distintos { get { int n = 0; foreach (var c in Capturas) n += c.Mensajes.Count; return n; } }
        public int Total { get { int n = 0; foreach (var c in Capturas) n += c.Total; return n; } }
        // Cuántos de los que se oyeron tienen algo que se sabe traducir
        public int Conocidos
        {
            get
            {
                int n = 0;
                foreach (var c in Capturas) { var ya = new HashSet<string>(); foreach (var s in MensajesDb.De(Familia, c.Red)) { var m = c.De(s.Id); if (m != null && s.Sirve(m.Largo) && ya.Add(s.Id)) n++; } }
                return n;
            }
        }
        public string Titulo
        {
            get
            {
                switch (Estado)
                {
                    case "ok": return "Se oyeron " + Distintos + " mensajes distintos" + (Conocidos > 0 ? ", y " + Conocidos + (Conocidos == 1 ? " se sabe traducir" : " se saben traducir") : "");
                    case "silencio": return "No se oyó nada";
                    case "nopuede": return "Este adaptador no puede escuchar";
                    case "notiene": return "Esta lectura no tiene esa parte";
                    case "fallo": return "No se pudo escuchar";
                    default: return "Todavía no se escuchó";
                }
            }
        }
    }

    // Una cosa para hacer en el auto y descubrir en qué mensaje viaja
    public class AccionAuto
    {
        public string Id, Nombre, Antes, Hacer, Soltar;
        public string[] Datos;      // cómo se llama en el diccionario, para saber si acertó
        public static readonly AccionAuto[] Lista =
        {
            new AccionAuto { Id = "freno", Nombre = "El pedal de freno", Antes = "No toques nada.", Hacer = "Pisá el freno y mantenelo pisado.", Soltar = "Soltá el freno.", Datos = new[] { "brake_pedal_switch" } },
            new AccionAuto { Id = "puerta", Nombre = "La puerta del conductor", Antes = "Cerrá todas las puertas.", Hacer = "Abrí la puerta del conductor y dejala abierta.", Soltar = "Cerrala.", Datos = new[] { "driver_door" } },
            new AccionAuto { Id = "luces", Nombre = "Las luces bajas", Antes = "Dejá las luces apagadas.", Hacer = "Prendé las luces bajas.", Soltar = "Apagalas.", Datos = new[] { "low_beam_state" } },
            new AccionAuto { Id = "manofreno", Nombre = "El freno de mano", Antes = "Auto en un lugar plano, con el freno de mano puesto.", Hacer = "Pisá el freno y soltá el freno de mano.", Soltar = "Volvé a poner el freno de mano y soltá el pedal.", Datos = new[] { "parking_brake_switch" } },
            new AccionAuto { Id = "reversa", Nombre = "La marcha atrás", Antes = "Motor apagado, contacto puesto y punto muerto.", Hacer = "Poné la marcha atrás y dejala puesta.", Soltar = "Volvé a punto muerto.", Datos = new[] { "reverse_gear_manual_gearbox" } },
            new AccionAuto { Id = "baul", Nombre = "El baúl", Antes = "Cerrá el baúl.", Hacer = "Abrí el baúl.", Soltar = "Cerralo.", Datos = new[] { "trunk_state" } },
            new AccionAuto { Id = "cinturon", Nombre = "El cinturón del conductor", Antes = "Dejalo desabrochado.", Hacer = "Abrochalo.", Soltar = "Desabrochalo.", Datos = new string[0] },
            new AccionAuto { Id = "embrague", Nombre = "El pedal de embrague", Antes = "No toques nada.", Hacer = "Pisá el embrague a fondo y mantenelo.", Soltar = "Soltalo.", Datos = new string[0] },
            new AccionAuto { Id = "volante", Nombre = "El volante", Antes = "Volante derecho, motor en marcha y auto quieto.", Hacer = "Girá media vuelta a la izquierda y dejalo ahí.", Soltar = "Volvé a ponerlo derecho.", Datos = new[] { "steering_wheel_angle" } },
            new AccionAuto { Id = "aire", Nombre = "El aire acondicionado", Antes = "Motor en marcha y aire apagado.", Hacer = "Prendé el aire acondicionado.", Soltar = "Apagalo.", Datos = new string[0] },
            new AccionAuto { Id = "otra", Nombre = "Otra cosa", Antes = "No toques nada.", Hacer = "Hacé lo que quieras probar y dejalo así.", Soltar = "Volvé a dejarlo como estaba.", Datos = new string[0] }
        };
        public static AccionAuto Por(string id) { foreach (var a in Lista) if (a.Id == id) return a; return Lista[Lista.Length - 1]; }
    }

    // Un pedacito de un mensaje que cambió justo cuando se hizo algo y volvió cuando se dejó de hacer
    public class CambioRed
    {
        public string Red = "", Id = "";
        public int Byte;                    // desde 1
        public byte Cuales, Antes, Durante;  // qué bits cambiaron, y el byte entero antes y durante
        public int CuantosBits { get { int n = 0; for (int b = Cuales; b != 0; b >>= 1) n += b & 1; return n; } }
        public string Texto { get { return "Mensaje " + Id + ", byte " + Byte + ": " + Antes.ToString("X2") + " → " + Durante.ToString("X2") + " → " + Antes.ToString("X2"); } }
    }

    // El modo aprender: tres escuchas (antes, haciendo algo y después de dejar de hacerlo) y ver qué fue y volvió
    public class Aprendizaje
    {
        public AccionAuto Accion;
        public string Familia = "", Nota = "";
        public readonly CapturaRed[] Pasos = new CapturaRed[3];
        public readonly List<CambioRed> Cambios = new List<CambioRed>();        // del que cambió menos cosas al que cambió más
        public readonly List<string> Traducidos = new List<string>();           // "Pedal de freno: Suelto → Pisado → Suelto"
        public bool Acerto;                                                      // el diccionario decía eso mismo
        public int NoVolvieron;
        public bool Completo { get { return Pasos[0] != null && Pasos[1] != null && Pasos[2] != null; } }

        public void Comparar()
        {
            Cambios.Clear(); Traducidos.Clear(); Acerto = false; NoVolvieron = 0;
            if (!Completo) return;
            CapturaRed a = Pasos[0], b = Pasos[1], c = Pasos[2];
            var porMensaje = new Dictionary<string, int>();
            foreach (var kv in a.Mensajes)
            {
                MensajeRed x = kv.Value, y = b.De(kv.Key), z = c.De(kv.Key);
                if (y == null || z == null || y.Largo != x.Largo || z.Largo != x.Largo) continue;
                for (int i = 0; i < x.Largo; i++)
                {
                    // Solo cuentan los bits que se quedaron quietos en cada paso: así se descartan los contadores y lo que tiembla
                    int fijos = x.Fijos(i) & y.Fijos(i) & z.Fijos(i), cambio = (x.Ultimo[i] ^ y.Ultimo[i]) & fijos, volvio = ~(x.Ultimo[i] ^ z.Ultimo[i]);
                    int cuales = cambio & volvio & 0xFF;
                    if ((cambio & ~volvio & 0xFF) != 0) NoVolvieron++;
                    if (cuales == 0) continue;
                    var k = new CambioRed { Red = a.Red, Id = kv.Key, Byte = i + 1, Cuales = (byte)cuales, Antes = x.Ultimo[i], Durante = y.Ultimo[i] };
                    Cambios.Add(k);
                    int n; porMensaje.TryGetValue(k.Id, out n); porMensaje[k.Id] = n + k.CuantosBits;
                }
            }
            Cambios.Sort(delegate(CambioRed p, CambioRed q) { int r = porMensaje[p.Id].CompareTo(porMensaje[q.Id]); return r != 0 ? r : p.Id != q.Id ? string.CompareOrdinal(p.Id, q.Id) : p.Byte.CompareTo(q.Byte); });
            foreach (var s in MensajesDb.De(Familia, a.Red))
            {
                MensajeRed x = a.De(s.Id), y = b.De(s.Id), z = c.De(s.Id);
                if (x == null || y == null || z == null) continue;
                double u = s.Leer(x.Ultimo), v = s.Leer(y.Ultimo), w = s.Leer(z.Ultimo);
                if (double.IsNaN(u) || double.IsNaN(v) || double.IsNaN(w)) continue;
                // Fue y volvió: al medio cambió de verdad y al final quedó (casi) como al principio
                bool texto = s.Valores.Count > 0; double cambio = Math.Abs(v - u), resto = Math.Abs(w - u);
                if (texto ? cambio < 0.5 || resto > 0.5 : cambio <= s.Por * 5 || resto > cambio * 0.3) continue;
                string t = MensajesDb.Decir(s, u); if (t.Length == 0) continue;
                Traducidos.Add(s.Nombre + ": " + t + " → " + MensajesDb.Decir(s, v) + " → " + MensajesDb.Decir(s, w));
                if (Accion != null && Array.IndexOf(Accion.Datos, s.Dato) >= 0) Acerto = true;
            }
        }

        public string Titulo
        {
            get
            {
                if (!Completo) return "Falta terminar";
                if (Acerto) return "¡Lo encontró, y es lo que decía el diccionario!";
                int n = Mensajes.Count;
                return n == 0 ? "No cambió ningún mensaje" : n == 1 ? "Lo encontró: cambió un solo mensaje" : "Cambiaron " + n + " mensajes";
            }
        }
        // Para el principio del archivo: qué se hizo y qué cambió, con lo necesario para sumarlo al diccionario
        public string Renglon
        {
            get
            {
                var l = new List<string>(); foreach (var c in Cambios) { if (l.Count == 6) { l.Add("y " + (Cambios.Count - 6) + " más"); break; } l.Add("mensaje " + c.Id + ", byte " + c.Byte + ": " + c.Antes.ToString("X2") + " → " + c.Durante.ToString("X2")); }
                return Accion.Nombre + (Nota.Length > 0 ? " (" + Nota + ")" : "") + ": " + (Acerto ? "coincide con el diccionario · " : "") + (l.Count == 0 ? "no cambió nada" : string.Join(" · ", l.ToArray()));
            }
        }
        public List<string> Mensajes { get { var l = new List<string>(); foreach (var c in Cambios) if (!l.Contains(c.Id)) l.Add(c.Id); return l; } }
        public string Detalle
        {
            get
            {
                if (!Completo) return "";
                if (Cambios.Count == 0) return "Puede que ese dato no pase por esta línea, o que no se haya mantenido durante toda la escucha. Probá de nuevo con otra cosa, por ejemplo una puerta.";
                if (Acerto) return "Queda confirmado para este auto, y anotado en la lectura para aprovecharlo en los demás.";
                return Mensajes.Count == 1 ? "Ese mensaje lleva lo que hiciste. Quedó anotado en la lectura, para sumarlo al diccionario." : "El de arriba es el que menos cosas cambió: suele ser el bueno. Repetilo para estar seguro. Quedó anotado en la lectura.";
            }
        }
    }

    // Pone el adaptador a escuchar y después lo deja como estaba
    public class Oyente
    {
        public const int PorTanda = 1300;       // los mensajes más lentos salen una vez por segundo
        readonly Obd obd;
        readonly Elm elm;
        readonly bool stn;
        List<string> antes;
        RedAuto red;
        public bool NoPuede;                    // le faltan los comandos
        public Func<bool> Cortar;

        public Oyente(Obd obd) : this(obd, obd.EsStn && !obd.OirComoElm) { }
        // conStn: con los comandos propios del chip STN. Si no, con los que entiende cualquier ELM327
        public Oyente(Obd obd, bool conStn) { this.obd = obd; elm = obd.Elm; stn = conStn; }

        // Lo único que se le manda al adaptador para escuchar. Ninguno de estos comandos le manda algo al auto
        public static bool SoloEscucha(string c)
        {
            foreach (var x in new[] { "STP31", "STP32", "STP51", "STPBR", "STCMM0", "STFAC", "STFPA", "STM", "ATTP", "ATCSM1", "ATCAF0", "ATS0", "ATCF", "ATCM", "ATMA" }) if (c.StartsWith(x, StringComparison.Ordinal)) return true;
            return false;
        }

        bool Ok(string cmd)
        {
            if (!SoloEscucha(cmd)) throw new InvalidOperationException("Para escuchar no se manda " + cmd);
            for (int i = 0; i < 3; i++)
            {
                bool no = false;
                foreach (var x in elm.Comando(cmd, 1000)) { if (x.IndexOf("OK", StringComparison.OrdinalIgnoreCase) >= 0) return true; no |= x.IndexOf('?') >= 0; }
                if (!no) Thread.Sleep(50);
            }
            return false;
        }

        // Elige la línea. Falso: este adaptador no puede
        public bool Entrar(RedAuto r)
        {
            var como = stn ? r.Stn : r.Elm;
            if (como == null || NoPuede) return false;
            if (antes == null) { antes = elm.Configuracion == null ? new List<string>() : new List<string>(elm.Configuracion); obd.AdaptadorSucio = true; }
            elm.Configuracion = null; red = r;
            var cab = new List<string>(como); cab.Add("ATCAF0"); cab.Add("ATS0");
            foreach (var c in cab) if (!Ok(c)) { if (c != "ATS0") return false; }
            // Silencioso: no avisa que recibió. Es como viene de fábrica; se lo vuelve a decir por las dudas
            if (stn) return Ok("STCMM0");
            Ok("ATCSM1");
            return true;
        }

        bool Filtrar(string id, string mascara)
        {
            if (stn) return Ok("STFAC") && Ok("STFPA" + id + "," + mascara);
            return Ok("ATCF" + id) && Ok("ATCM" + mascara);
        }

        void Tanda(CapturaRed c, int id, int mascara, int ms)
        {
            if (Cortar != null && Cortar()) return;
            if (!Filtrar(id.ToString("X3"), mascara.ToString("X3"))) { c.NoConoce = true; return; }
            var reloj = System.Diagnostics.Stopwatch.StartNew();
            string oido = elm.Oir(stn ? "STM" : "ATMA", ms); if (oido.Trim() == "?") { c.NoConoce = true; return; }
            bool lleno = c.Sumar(oido, false);
            c.Segundos += reloj.Elapsed.TotalSeconds;
            if (c.Reinicio) { c.Reinicio = false; elm.Comando("ATE0", 1000); foreach (var x in antes) if (x.StartsWith("AT", StringComparison.Ordinal) && !x.StartsWith("ATSP", StringComparison.Ordinal)) elm.Comando(x, 1000); Entrar(red); }
            // No dio abasto: la misma tanda, en dos mitades
            int mitad = (~mascara & 0x7FF) + 1 >> 1;
            if (lleno && mitad >= 0x20) { Tanda(c, id, mascara | mitad, ms); Tanda(c, id | mitad, mascara | mitad, ms); }
        }

        // Escucha la línea entera, por tandas. solo: únicamente las tandas donde antes hubo algo
        public CapturaRed Todo(int ms, CapturaRed solo, Action<int, int> avance)
        {
            var c = new CapturaRed { Red = red.Id };
            if (red.Largos)
            {
                if (!Filtrar("00000000", "00000000")) { c.NoConoce = true; return c; }
                for (int i = 0; i < 3 && (Cortar == null || !Cortar()); i++) { var reloj = System.Diagnostics.Stopwatch.StartNew(); bool lleno = c.Sumar(elm.Oir(stn ? "STM" : "ATMA", ms), true); c.Segundos += reloj.Elapsed.TotalSeconds; if (!lleno) break; }
                return c;
            }
            int ancho = 0x800 / red.Tandas;
            for (int i = 0; i < red.Tandas; i++)
            {
                if (avance != null) avance(i, red.Tandas);
                if (solo != null) { bool hay = false; foreach (var id in solo.Mensajes.Keys) { int n = int.Parse(id, NumberStyles.HexNumber, CultureInfo.InvariantCulture); if (n >= i * ancho && n < (i + 1) * ancho) hay = true; } if (!hay) continue; }
                Tanda(c, i * ancho, 0x800 - ancho, ms);
                if (c.NoConoce) break;
            }
            return c;
        }

        // Los mismos mensajes que ya se oyeron, juntados de a varios para que el adaptador dé abasto. En el 208 baja de diez segundos a tres o cuatro
        public CapturaRed Rapido(CapturaRed como, int ms, Action<int, int> avance)
        {
            if (!stn || red.Largos || como == null || como.Mensajes.Count == 0) return Todo(ms, como, avance);
            var ids = new List<MensajeRed>(como.Mensajes.Values); ids.Sort(delegate(MensajeRed a, MensajeRed b) { int r = b.Veces.CompareTo(a.Veces); return r != 0 ? r : string.CompareOrdinal(a.Id, b.Id); });
            var grupos = new List<List<string>>(); var cuanto = new List<int>(); int tope = 330 * PorTanda / 1000;
            foreach (var m in ids)
            {
                int g = 0; while (g < grupos.Count && (cuanto[g] + m.Veces > tope || grupos[g].Count >= 16)) g++;
                if (g == grupos.Count) { grupos.Add(new List<string>()); cuanto.Add(0); }
                grupos[g].Add(m.Id); cuanto[g] += m.Veces;
            }
            var c = new CapturaRed { Red = red.Id };
            for (int g = 0; g < grupos.Count; g++)
            {
                if (Cortar != null && Cortar()) return c;
                if (avance != null) avance(g, grupos.Count);
                var x = Estos(grupos[g], ms); if (x.NoConoce || x.Llenos > 0 || x.Mensajes.Count == 0) return Todo(ms, como, avance);
                foreach (var m in x.Mensajes) c.Mensajes[m.Key] = m.Value; c.Total += x.Total; c.Raras += x.Raras; c.Segundos += x.Segundos;
            }
            return c;
        }

        // Un vistazo corto, sin separar por tandas: ¿pasa algo por esta línea?
        public bool Pasa(int ms)
        {
            var c = new CapturaRed { Red = red.Id }; string nada = red.Largos ? "00000000" : "000";
            if (!Filtrar(nada, nada)) return false;
            c.Sumar(elm.Oir(stn ? "STM" : "ATMA", ms), red.Largos);
            return c.Mensajes.Count > 0 || c.Llenos > 0;
        }

        // Escucha solo algunos mensajes
        public CapturaRed Estos(List<string> ids, int ms)
        {
            var c = new CapturaRed { Red = red.Id };
            string todos = red.Largos ? "1FFFFFFF" : "7FF";
            if (stn)
            {
                if (!Ok("STFAC")) { c.NoConoce = true; return c; }
                foreach (var id in ids) if (!Ok("STFPA" + id + "," + todos)) { c.NoConoce = true; return c; }
                var reloj = System.Diagnostics.Stopwatch.StartNew(); c.Sumar(elm.Oir("STM", ms), red.Largos); c.Segundos = reloj.Elapsed.TotalSeconds;
                return c;
            }
            foreach (var id in ids) { if (!Filtrar(id, todos)) { c.NoConoce = true; return c; } var reloj = System.Diagnostics.Stopwatch.StartNew(); c.Sumar(elm.Oir("ATMA", ms), red.Largos); c.Segundos += reloj.Elapsed.TotalSeconds; }
            return c;
        }

        // Deja todo como estaba y comprueba que el motor siga contestando. "": bien; si no, qué pasó
        public string Salir()
        {
            if (antes == null) return "";
            elm.Configuracion = antes; antes = null;
            try { obd.AsegurarAdaptador(); return ""; } catch (AdaptadorMudo) { throw; } catch (Exception ex) { return ex.Message; }
        }
    }

    public partial class Obd
    {
        public bool EsStn { get { return Chip.IndexOf("STN", StringComparison.OrdinalIgnoreCase) >= 0; } }
        public bool OirComoElm;        // con los comandos propios del chip no anduvo: se usan los comunes
        // Una lectura guardada de antes de que la app supiera escuchar
        bool SinEscuchaGuardada { get { var c = elm.Canal as CanalRepetido; return c != null && !c.TieneEscucha; } }
        // O una donde solo se escucharon los mensajes de los km
        bool SinEscuchaEntera { get { var c = elm.Canal as CanalRepetido; return c != null && !c.TieneEscuchaEntera; } }

        // En qué líneas conviene probar, según cómo habla el auto con el enchufe
        List<RedAuto> RedesPosibles()
        {
            var l = new List<RedAuto>();
            string[] ids = elm.Protocolo == 6 || elm.Protocolo == 7 ? new[] { "500", "500x" } : elm.Protocolo == 8 || elm.Protocolo == 9 ? new[] { "250", "250x" }
                // El motor va por la línea vieja: la de datos, si llega al enchufe, puede ser de cualquier velocidad (en Fiat, 50)
                : new[] { "50", "50x", "125", "500", "500x", "250", "250x" };
            foreach (var id in ids) l.Add(RedAuto.Por(id));
            return l;
        }

        // Escucha todo lo que pasa por la línea del enchufe. No le manda nada al auto
        public EscuchaLeida Escuchar(string familia, Func<bool> cortar, Action<string, int> avisar)
        {
            if (avisar == null) avisar = delegate { };
            var e = new EscuchaLeida { Familia = familia ?? "", Entera = true };
            if (SinEscuchaEntera) { e.Estado = "notiene"; e.Porque = "Cuando se guardó no se escuchó al auto."; return e; }
            AsegurarAdaptador();
            var o = new Oyente(this) { Cortar = cortar };
            var redes = RedesPosibles();
            bool pudo = false, conStn = EsStn && !OirComoElm; int hechas = 0;
            try
            {
                foreach (var r in redes)
                {
                    if (cortar != null && cortar()) break;
                    int desde = 5 + hechas++ * 90 / redes.Count, ancho = 90 / redes.Count;
                    avisar("Escuchando la línea de " + r.Nombre + "...", desde);
                    if (!o.Entrar(r)) continue;
                    pudo = true;
                    if (!elm.EsCan && r.Tandas > 1 && !o.Pasa(Oyente.PorTanda)) continue;
                    var c = o.Todo(Oyente.PorTanda, null, delegate(int i, int n) { avisar("Escuchando lo que se dicen las computadoras (" + (i + 1) + " de " + n + ")...", desde + i * ancho / n); });
                    if (c.NoConoce && c.Mensajes.Count == 0) { pudo = false; continue; }
                    if (c.Mensajes.Count > 0) { e.Capturas.Add(c); if (!elm.EsCan) break; }
                }
                // Con los comandos propios del chip no se oyó nada, o no los conoce: se prueba con los comunes, que hacen lo mismo
                if (e.Capturas.Count == 0 && conStn && (cortar == null || !cortar()) && o.Salir().Length == 0)
                {
                    o = new Oyente(this, false) { Cortar = cortar };
                    foreach (var r in redes)
                    {
                        if (cortar != null && cortar()) break;
                        avisar("Escuchando la línea de " + r.Nombre + " de otra forma...", 95);
                        if (!o.Entrar(r)) continue;
                        pudo = true; if (!o.Pasa(Oyente.PorTanda)) continue;
                        var c = o.Todo(Oyente.PorTanda, null, null); if (c.Mensajes.Count == 0) continue;
                        e.Capturas.Add(c); OirComoElm = true; if (!elm.EsCan) break;
                    }
                }
            }
            finally { string mal = o.Salir(); if (mal.Length > 0) e.Porque = mal; }
            e.Estado = e.Capturas.Count > 0 ? "ok" : pudo ? "silencio" : "nopuede";
            if (e.Estado == "silencio" && e.Porque.Length == 0) e.Porque = elm.EsCan ? "Las computadoras no se pasan nada por estos contactos: en muchos autos nuevos hay una que hace de puerta y no lo deja salir." : "Por los contactos del enchufe que usa este cable no pasa ninguna línea de datos.";
            if (e.Estado == "nopuede") e.Porque = "Le faltan los comandos para escuchar.";
            return e;
        }

        static readonly string[] VistazoPsa = { "788", "78D", "792", "795", "412", "612", "5B2" };
        // Lo que avisan solas: frenos, motor, aceite y dirección
        static readonly string[] AvisosPsa = { "50D", "348", "488", "588", "495" };
        // El chasis que se pasan entre ellas, en los Peugeot y Citroën. Se escucha aunque no se sepa la marca: si no es de esos, no aparece y listo
        string OirChasis()
        {
            var ids = new List<string> { "4D2", "492", "4B2" }; var rep = elm.Canal as CanalRepetido; if (rep != null && !rep.SeGrabo("STFPA4D2,7FF")) return "";
            var o = new Oyente(this); try { if (!o.Entrar(RedAuto.Por("500"))) return ""; var c = o.Estos(ids, EsStn && !OirComoElm ? 2300 : 1300); string v = c.Chasis("psa");
                // Se oyó algún pedazo y falta otro: una vuelta más
                if (v.Length == 0 && ids.Exists(delegate(string x) { return c.De(x) != null; })) v = o.Estos(ids, EsStn && !OirComoElm ? 3500 : 2000).Chasis("psa"); return v; } finally { o.Salir(); }
        }

        // Unos segundos, solo los mensajes que traen los km en esta marca
        public EscuchaLeida EscucharKm(string familia)
        {
            var e = OirKm(familia);
            if (e.Estado == "nopuede" && EsStn && !OirComoElm) { OirComoElm = true; e = OirKm(familia); }      // no conoce los comandos propios del chip: con los comunes
            return e;
        }
        EscuchaLeida OirKm(string familia)
        {
            var e = new EscuchaLeida { Familia = familia ?? "" };
            // Los Fiat con el motor en la línea vieja (Palio, Siena) tienen por 6 y 14 la línea del tablero, a 50
            string linea = !elm.EsCan ? "50" : elm.Protocolo == 6 || elm.Protocolo == 7 ? "500" : "";
            var ids = linea.Length == 0 ? new List<string>() : MensajesDb.IdsKm(e.Familia, linea);
            if (linea == "500" && e.Familia != "psa") foreach (var x in MensajesDb.IdsAviso(e.Familia, linea)) if (!ids.Contains(x)) ids.Add(x);      // Mazda: la luz del ABS. Peugeot y Citroën tienen su propia lista, más abajo
            if (ids.Count == 0) { e.Estado = "notiene"; return e; }
            if (SinEscuchaGuardada) { e.Estado = "notiene"; return e; }
            // Una lectura guardada donde se escuchó todo, pero no esto: si se pidiera acá, después no quedaría para «Escuchar al auto»
            var rep = elm.Canal as CanalRepetido; if (rep != null && EsStn && !OirComoElm && !ids.Exists(delegate(string x) { return rep.SeGrabo("STFPA" + x + ",7FF"); })) { e.Estado = "notiene"; return e; }
            if (rep != null && EsStn && !OirComoElm) ids.RemoveAll(delegate(string x) { return !rep.SeGrabo("STFPA" + x + ",7FF"); });      // los que se sumaron después no se le pueden pedir a una lectura de antes
            // En los mismos segundos, lo demás que sirve para revisarlo: si avisan que guardan fallas, la nafta y el medidor. Con un adaptador común se escucha de a uno, y no vale la espera
            if (linea == "500" && e.Familia == "psa" && EsStn && !OirComoElm && (rep == null || rep.SeGrabo("STFPA788,7FF"))) { ids.AddRange(VistazoPsa); if (rep == null || rep.SeGrabo("STFPA50D,7FF")) ids.AddRange(AvisosPsa); }
            var o = new Oyente(this);
            try
            {
                if (!o.Entrar(RedAuto.Por(linea))) { e.Estado = "nopuede"; return e; }
                var c = o.Estos(ids, 2300);
                e.Estado = c.Mensajes.Count > 0 ? "ok" : c.NoConoce ? "nopuede" : "silencio";
                if (c.Mensajes.Count > 0) e.Capturas.Add(c);
                return e;
            }
            finally { string mal = o.Salir(); if (mal.Length > 0) e.Porque = mal; }
        }

        // Un paso del modo aprender: la misma línea que ya se escuchó
        public CapturaRed EscucharPaso(CapturaRed como, Func<bool> cortar, Action<string, int> avisar)
        {
            AsegurarAdaptador();
            var o = new Oyente(this) { Cortar = cortar };
            var r = RedAuto.Por(como.Red);
            try
            {
                if (!o.Entrar(r)) throw new Exception("Este adaptador no puede escuchar.");
                return o.Rapido(como, Oyente.PorTanda, delegate(int i, int n) { if (avisar != null) avisar("Escuchando... no cambies nada", 5 + i * 90 / n); });
            }
            finally { string mal = o.Salir(); if (mal.Length > 0 && avisar != null) avisar(mal, 100); }
        }
    }

    public partial class Sesion
    {
        public EscuchaLeida Escucha;             // lo último que se escuchó de este auto
        public Aprendizaje Aprende;
        public readonly List<string> Aprendido = new List<string>();      // lo que se fue descubriendo de este auto, un renglón por cosa

        string FamiliaDelAuto { get { return Ultima == null ? "" : ModulosDb.FamiliaDe(Ultima.Auto, Ultima.Marca); } }
        // Si se escuchó antes de saber la marca, se traduce igual apenas se la sabe
        // Una lectura guardada que no trae esa parte: no hay nada para escuchar
        public bool SinEscuchaGuardada { get { var c = Obd == null ? null : Obd.Elm.Canal as CanalRepetido; return c != null && !c.TieneEscuchaEntera; } }
        public EscuchaLeida EscuchaDelAuto { get { if (Escucha != null) Escucha.Es(Ultima); return Escucha; } }
        void OlvidarEscucha() { Escucha = null; Aprende = null; Aprendido.Clear(); }

        // Lo que se oyó queda con la revisión. Los km que el auto manda solo entran en la cuenta, si no se los había dado ya la computadora del tablero
        internal static bool LoOido(Revision rv, EscuchaLeida e) { if (rv == null || e == null) return false; bool ch = McKayCarScan.Obd.ChasisOido(rv, e), red = McKayCarScan.Obd.PonerRed(rv, e), km = McKayCarScan.Obd.SumarKmDeLaRed(rv, e); return ch || red || km; }
        void SumarKmOidos(Revision rv, EscuchaLeida e)
        {
            if (!LoOido(rv, e)) return;
            Evaluador.Evaluar(rv);
            try { UltimoInforme = Historial.Actualizar(rv, UltimoInforme); } catch (Exception ex) { NoGuardo(ex); }
        }

        public Tarea Escuchar()
        {
            return Tarea.Iniciar(delegate(Tarea t)
            {
                ExigirAdaptador();
                Energia.NoSuspender();
                lock (this)
                {
                    if (Obd.EsRegistro && Escucha != null && Escucha.Entera && Escucha.Estado == "ok") return Escucha;      // al abrirla ya se oyó todo lo que trae
                    if (!Obd.EsRegistro) Registrador.Nota("ESCUCHAR: empieza");
                    var e = Obd.Escuchar(FamiliaDelAuto, delegate { return t.Cancelada; }, delegate(string s, int p) { t.Avisar(s, p); });
                    Escucha = e; Aprende = null;
                    SumarKmOidos(Ultima, e);
                    AnotarEscucha(e);
                    return e;
                }
            });
        }

        // En el archivo queda, además de lo crudo, lo que la app entendió
        void AnotarEscucha(EscuchaLeida e)
        {
            if (Obd == null || Obd.EsRegistro) return;
            Registrador.Nota("ESCUCHAR: " + e.Estado + " · " + e.Titulo + (e.Porque.Length > 0 ? " · " + e.Porque : ""));
            AnotarOido(e);
            GuardarLoOido();
        }
        void AnotarOido(EscuchaLeida e)
        {
            foreach (var c in e.Capturas) Registrador.Nota("Línea " + c.Red + ": " + c.Mensajes.Count + " mensajes distintos · " + c.Total + " en total · se llenó " + c.Llenos + " veces · raros " + c.Raras);
            foreach (var d in e.Datos) Registrador.Nota("Oído " + d.Id + " · " + d.Nombre + ": " + d.Texto + (d.Avisa ? " (AVISA)" : ""));
        }
        void GuardarLoOido() { if (Ultima != null) Registrador.Resumen = ResumenDe(Ultima, Completa, Escucha, Aprendido); CopiarRegistro(); GuardarLectura(Ultima); }

        // Modo aprender: 0 = antes, 1 = haciéndolo, 2 = después
        public Tarea AprenderPaso(string accion, int paso, string nota)
        {
            return Tarea.Iniciar(delegate(Tarea t)
            {
                ExigirAdaptador();
                if (Obd.EsRegistro) throw new Exception("Esto es una lectura guardada: para aprender hace falta el auto enchufado.");
                Energia.NoSuspender();
                lock (this)
                {
                    if (Escucha == null || Escucha.Principal == null) throw new Exception("Primero tocá «Escuchar al auto»: hay que saber por qué línea hablan.");
                    if (paso == 0 || Aprende == null) Aprende = new Aprendizaje { Accion = AccionAuto.Por(accion), Familia = FamiliaDelAuto, Nota = nota ?? "" };
                    Registrador.Nota("APRENDER " + Aprende.Accion.Id + (Aprende.Nota.Length > 0 ? " (" + Aprende.Nota + ")" : "") + ": " + (paso == 0 ? "antes" : paso == 1 ? "haciéndolo" : "después"));
                    var virt = Obd.Elm.Canal is CanalRegistrado ? ((CanalRegistrado)Obd.Elm.Canal).Dentro as CanalVirtual : null;
                    if (virt != null) virt.Auto.Accion = paso == 1 ? Aprende.Accion.Id : "";
                    var c = Obd.EscucharPaso(paso == 0 ? Escucha.Principal : Aprende.Pasos[0], delegate { return t.Cancelada; }, delegate(string s, int p) { t.Avisar(s, p); });
                    if (t.Cancelada) { Aprende = null; throw new Exception("Lo cortaste. Empezá de nuevo cuando quieras."); }
                    if (c.Mensajes.Count == 0) { Aprende = null; throw new Exception("Esta vez no se oyó nada. Fijate que el contacto esté puesto y probá de nuevo."); }
                    Aprende.Pasos[paso] = c;
                    if (paso == 2)
                    {
                        Aprende.Comparar();
                        Registrador.Nota("APRENDER " + Aprende.Accion.Id + ": " + Aprende.Titulo);
                        foreach (var x in Aprende.Traducidos) Registrador.Nota("Aprendido (diccionario) " + x);
                        int n = 0; foreach (var x in Aprende.Cambios) { if (++n > 40) break; Registrador.Nota("Aprendido " + x.Texto + " · bits " + x.Cuales.ToString("X2")); }
                        Aprendido.Add(Aprende.Renglon);
                        GuardarLoOido();
                    }
                    return Aprende;
                }
            });
        }
    }
}

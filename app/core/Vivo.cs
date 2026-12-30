// MCKAY CARSCAN - Vivo: qué datos en vivo vale la pena mirar y si lo que marcan es normal, raro o malo
// Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE).
// Solo se juzga lo que tiene un valor normal conocido, y con las condiciones en que vale (motor caliente, parado, en marcha). Lo demás se muestra sin opinar.

using System;
using System.Collections.Generic;
using System.Globalization;

namespace McKayCarScan
{
    public class ContextoVivo
    {
        public double Rpm = double.NaN, Temp = double.NaN, Vel = double.NaN;
        public bool Diesel;
        public bool EnMarcha { get { return Rpm > 300; } }
        public bool Caliente { get { return Temp >= Limites.AguaCaliente; } }
        public bool Parado { get { return !(Vel > 0); } }
        public bool Ralenti { get { return EnMarcha && Parado && Rpm < 1800; } }
    }

    public class EstadoVivo
    {
        public string Nivel = "info";       // atencion / dato (es lo que midió, sin opinar) / info (en este momento no dice nada)
        public string Palabra = "";         // En rango / Fuera de rango / Frío...
        public string Motivo = "";
        public bool Sin;                    // en este momento el número no quiere decir nada: no se muestra
        public double Desde = double.NaN, Hasta = double.NaN;      // el rango de referencia, si tiene fuente
    }

    // Los números de referencia, y de quién es cada uno (fuentes.tsv). Los usan la revisión y los datos en vivo: un solo lugar para cambiarlos.
    // Regla: con uno de estos se avisa en amarillo como mucho. El verde y el rojo son solo para lo que dijo el auto, y lo que no tiene fuente va sin opinar
    public static class Limites
    {
        public const double CargaMin = 13.7, CargaMax = 15.0;      // Hella: alternador a 2.000 vueltas y con las luces prendidas
        public const double BateriaMin = 12.4;                     // VARTA y Hella: con menos que esto, en reposo, hay que cargarla
        // Se mide con el contacto puesto, que ya baja la tensión: hay registros de autos sanos con 11,7 y 12,1 V. Recién abajo de esto se avisa
        public const double BateriaConContacto = 11.5;
        public const double Mezcla = 10;                           // General Motors, boletín 22-NA-056: de -10 a +10 %
        public const double AguaCaliente = 70;                     // la ley de California: desde acá cuenta que el motor se calentó
        // Sin fuente para cada motor: es un aviso de cuidado, por las dudas, y se dice que el límite es del tablero
        public const double AguaCuidado = 118;
        // Inspección de California: con menos, el auto puede no haber terminado de revisarse después de un borrado. 200 millas son 322 km
        public const double Calentadas = 15, KmBorrado = 322, MinutosBorrado = 400;
    }

    public static class Vivo
    {
        public const int Ralenti = 0x0C, Temp = 0x05, Bateria = 0x42;
        static readonly CultureInfo ci = new CultureInfo("es-AR");

        // Los grupos de la pantalla. "todo": lo que el auto informe, menos lo que no cambia o ya está en otro lado
        public static List<int> Grupo(string id, Obd o)
        {
            int[] l = id == "importante" ? new[] { 0x05, 0x42, 0x0C, 0x07 } : id == "mezcla" ? new[] { 0x06, 0x07, 0x08, 0x09, 0x44, 0x0A, 0x23, 0x5E } : id == "aire" ? new[] { 0x0B, 0x10, 0x0F, 0x11, 0x45, 0x2C } : null;
            var r = new List<int>();
            if (l == null)
            {
                foreach (var k in new[] { 0x05, 0x42, 0x0C, 0x0D, 0x04, 0x06, 0x07, 0x08, 0x09, 0x44, 0x0A, 0x23, 0x5E, 0x0B, 0x10, 0x0F, 0x11, 0x45, 0x49, 0x0E, 0x43, 0x62, 0x2C, 0x2D, 0x3C, 0x5C, 0x2F })
                    if (Hay(k, o)) r.Add(k);
                return r;
            }
            foreach (var k in l) if (Hay(k, o)) r.Add(k);
            return r;
        }
        static bool Hay(int pid, Obd o) { return o == null || o.Soporta(pid) || pid == Bateria; }    // la batería la puede medir el adaptador

        public static string Nombre(int pid)
        {
            switch (pid)
            {
                case 0x05: return "Temperatura del motor"; case 0x42: return "Batería y carga"; case 0x0C: return "Vueltas del motor"; case 0x0D: return "Velocidad";
                case 0x06: return "Mezcla: corrección del momento"; case 0x07: return "Mezcla: corrección aprendida"; case 0x08: return "Mezcla del otro banco: del momento"; case 0x09: return "Mezcla del otro banco: aprendida";
                case 0x44: return "Mezcla que pide la computadora (lambda)"; case 0x0B: return "Presión en el múltiple (MAP)"; case 0x10: return "Aire que entra (MAF)"; case 0x0F: return "Temperatura del aire que entra";
                case 0x11: return "Mariposa"; case 0x49: return "Pedal del acelerador"; case 0x0E: return "Avance del encendido"; case 0x5C: return "Temperatura del aceite";
                default: DefPid d; return Pids.Tabla.TryGetValue(pid, out d) ? d.Nombre : "Dato " + pid.ToString("X2");
            }
        }

        // Entre qué valores va el gráfico (si lo medido se sale, se agranda)
        public static void Eje(int pid, out double min, out double max)
        {
            DefPid d; min = 0; max = 100;
            if (Pids.Tabla.TryGetValue(pid, out d)) { min = d.Min; max = d.Max; }
            if (pid == 0x05) { min = 20; max = 130; } else if (pid == 0x42) { min = 10; max = 16; } else if (pid == 0x0C) { min = 0; max = 3000; } else if (pid == 0x0B) { min = 0; max = 110; }
            else if (pid == 0x10) { min = 0; max = 30; } else if (pid == 0x0F) { min = 0; max = 80; } else if (pid == 0x5C) { min = 20; max = 150; } else if (pid == 0x44) { min = 0.7; max = 1.3; } else if (pid == 0x0D) { min = 0; max = 120; }
        }

        static EstadoVivo E(string nivel, string palabra, string motivo, double desde, double hasta) { return new EstadoVivo { Nivel = nivel, Palabra = palabra, Motivo = motivo, Desde = desde, Hasta = hasta }; }

        // ultimos: lo que midió en el último rato, para ver si sube y baja
        public static EstadoVivo Juzgar(int pid, double v, IList<double> ultimos, ContextoVivo c)
        {
            double no = double.NaN;
            if (double.IsNaN(v)) return new EstadoVivo();
            if (Pids.Imposible(pid, v) && (pid < 0x06 || pid > 0x09)) return E("atencion", "No creíble", "Ese valor no puede ser: suele ser el sensor desconectado o un dato que llegó mal.", no, no);
            switch (pid)
            {
                case 0x05:
                    if (v >= Limites.AguaCuidado) return E("atencion", "Cuidado", "Es mucho. Pará el motor y dejalo enfriar, y no abras la tapa del agua en caliente.", no, no);
                    if (v < Limites.AguaCaliente) return E("info", c.EnMarcha ? "Calentando" : "Frío", c.EnMarcha ? "Todavía no calentó." : "El motor está frío.", no, no);
                    return E("dato", "", "Hasta cuánto es normal depende de cada motor. Si sube de más, avisa la luz del tablero.", no, no);
                case 0x42:
                    if (double.IsNaN(c.Rpm)) return E("info", "", "No se sabe si el motor está en marcha: no se puede comparar.", no, no);
                    if (!c.EnMarcha) return v < Limites.BateriaConContacto ? E("atencion", "Baja", "VARTA pide cargarla con menos de 12,4 V. Puede estar descargada o gastada.", 12.4, 13.2) : v < Limites.BateriaMin ? E("dato", "", "VARTA pide cargarla con menos de 12,4 V, pero medida en reposo. Con el contacto puesto siempre baja un poco.", 12.4, 13.2) : E("dato", "En rango", "Más de 12,4 V, que es lo que pide VARTA para una batería en reposo.", 12.4, 13.2);
                    if (v < Limites.BateriaMin) return ultimos != null && ultimos.Count >= 5 ? E("atencion", "Baja", "Es menos que una batería cargada y quieta (12,4 V): puede que el alternador no esté cargando.", 13.7, 15) : E("info", "Sin confirmar", "Con una sola medida no alcanza: algunos autos bajan la carga a propósito.", 13.7, 15);
                    if (v < Limites.CargaMin) return E("dato", "", "Hella da de 13,7 a 15 V, medido a 2.000 vueltas. Regulando puede dar menos, y algunos autos la bajan a propósito.", 13.7, 15);
                    if (v > Limites.CargaMax) return E("atencion", "Alta", "Hella pone el máximo en 15 V. Algunos autos llegan a eso un rato para recargar: si queda fija, que miren el regulador.", 13.7, 15);
                    return E("dato", "En rango", "Hella da de 13,7 a 15 V con el motor en marcha.", 13.7, 15);
                case 0x0C:
                    if (!c.EnMarcha) return E("info", "Apagado", "El motor está apagado.", no, no);
                    if (!c.Parado) return E("dato", "Andando", "", no, no);
                    if (double.IsNaN(c.Temp) || !c.Caliente) return E("dato", "Frío", "El motor todavía no calentó.", no, no);
                    if (v >= 1800) return E("dato", "Acelerado", "", no, no);
                    return E("dato", "", Vaiven(ultimos) > 0 ? "Parado y caliente. En el último rato varió unas " + Vaiven(ultimos).ToString("N0", ci) + " vueltas." : "Parado y caliente.", no, no);
                case 0x06: case 0x07: case 0x08: case 0x09:
                    bool aprendida = pid == 0x07 || pid == 0x09; double hasta = aprendida ? Limites.Mezcla : no;      // el rango de GM es de la aprendida; la del momento va y viene
                    if (c.Diesel) return E("info", "", "En los diésel no se usa.", no, no);
                    if (!c.EnMarcha) { var s = E("info", "", "Se mide con el motor en marcha.", -hasta, hasta); s.Sin = c.Rpm < 300; return s; }
                    if (Pids.Imposible(pid, v)) return E("info", "", "Este auto la da de una forma que la app todavía no entiende: ese número no sirve.", no, no);
                    if (!c.Caliente) return E("info", "Frío", "Todavía no se puede comparar: el motor está frío.", -hasta, hasta);
                    if (!aprendida) return E("dato", "", "Va y viene todo el tiempo.", no, no);
                    if (Math.Abs(v) > Limites.Mezcla) return E("atencion", "Fuera de rango", (v > 0 ? "Agrega nafta para compensar." : "Saca nafta para compensar.") + " GM da como normal hasta 10 % para cada lado, en sus motores. Si tiene GNC, medilo en nafta.", -hasta, hasta);
                    return E("dato", "En rango", "GM da como normal hasta 10 % para cada lado, en sus motores.", -hasta, hasta);
                case 0x04: return c.Rpm < 300 ? new EstadoVivo { Sin = true, Motivo = "Se mide con el motor en marcha." } : new EstadoVivo { Nivel = "dato" };
                default: return new EstadoVivo { Nivel = "dato" };
            }
        }

        // Diferencia entre lo más alto y lo más bajo de las últimas mediciones, sin contar la peor de cada lado
        static double Vaiven(IList<double> h)
        {
            // Solo las últimas seguidas en marcha lenta: si venía acelerado o recién arranca, no cuenta como que sube y baja
            const int Acomodarse = 5, Minimo = 12;
            if (h == null) return 0;
            int desde = h.Count;
            while (desde > 0 && h.Count - desde < 30 + Acomodarse && h[desde - 1] >= 300 && h[desde - 1] < 1800) desde--;
            if (desde > 0) desde += Acomodarse;
            if (h.Count - desde < Minimo) return 0;
            var l = new List<double>();
            for (int i = desde; i < h.Count; i++) l.Add(h[i]);
            l.Sort();
            return l[l.Count - 2] - l[1];
        }
    }
}

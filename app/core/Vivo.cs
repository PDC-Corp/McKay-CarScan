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
        public bool Caliente { get { return Temp >= 70; } }
        public bool Parado { get { return !(Vel > 0); } }
        public bool Ralenti { get { return EnMarcha && Parado && Rpm < 1800; } }
    }

    public class EstadoVivo
    {
        public string Nivel = "info";       // ok / atencion / problema / info (no se opina)
        public string Palabra = "";         // Normal / Raro / Mal / Frío...
        public string Motivo = "";
        public bool Sin;                    // en este momento el número no quiere decir nada: no se muestra
        public double Desde = double.NaN, Hasta = double.NaN;      // la franja normal
    }

    // Desde dónde algo es raro o está mal. Los usan la revisión y los datos en vivo: un solo lugar para cambiarlos
    public static class Limites
    {
        // Peugeot y Citroën regulan el agua en 105 °C, y algunos Chevrolet y VW con turbo llegan a 110 antes de prender el electro
        public const double TempAlta = 112, TempMala = 118;
        // Los alternadores que maneja la computadora bajan a propósito hasta 12,3 V, y para recargar llegan a 15,2
        public const double CargaMala = 12.0, CargaJusta = 13.0, CargaAlta = 15.0, CargaMuyAlta = 15.5;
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
                case 0x44: return "Mezcla que pide la computadora (lambda)"; case 0x0B: return "Vacío del múltiple (MAP)"; case 0x10: return "Aire que entra (MAF)"; case 0x0F: return "Temperatura del aire que entra";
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
                    if (v >= Limites.TempMala) return E("problema", "Mal", "Está recalentado. Pará el motor y dejalo enfriar: puede ser falta de agua, el electroventilador o el termostato.", 80, 110);
                    if (v >= Limites.TempAlta) return E("atencion", "Raro", "Está alta. Si no baja cuando prende el electroventilador, pará el motor.", 80, 110);
                    if (v < 70) return E("info", c.EnMarcha ? "Calentando" : "Frío", c.EnMarcha ? "Todavía está frío. En unos 10 minutos tendría que llegar a la franja verde." : "El motor está frío.", 80, 110);
                    return E("ok", "Normal", "En caliente, lo común es entre 80 y 105 °C. Algunos motores llegan a 110.", 80, 110);
                case 0x42:
                    if (double.IsNaN(c.Rpm)) return E("info", "", "No se sabe si el motor está en marcha: no se puede opinar.", no, no);
                    if (!c.EnMarcha) return v < 11.5 ? E("atencion", "Raro", "Es poco, aun con el contacto puesto: la batería puede estar gastada o descargada.", 12.2, 13) : v < 12.2 ? E("info", "Algo baja", "Con el contacto puesto un rato es común. Arrancá el motor para ver si carga.", 12.2, 13) : E("ok", "Normal", "Con el motor apagado, lo normal es más de 12,2 V.", 12.2, 13);
                    if (v < Limites.CargaMala) return E("problema", "Mal", "No está cargando: puede ser el alternador o la correa.", 13, 15);
                    if (v < Limites.CargaJusta) return (ultimos != null && ultimos.Count >= 5 ? E("atencion", "Raro", "Carga poco. Prendé las luces y el aire: tendría que subir. Algunos autos nuevos la bajan a propósito.", 13, 15) : E("info", "Sin confirmar", "Con una sola medida no alcanza: algunos autos bajan la carga a propósito.", 13, 15));
                    if (v > Limites.CargaMuyAlta) return E("problema", "Mal", "Carga de más: puede ser el regulador del alternador.", 13, 15);
                    if (v > Limites.CargaAlta) return E("atencion", "Raro", "Es alta. Algunos autos nuevos llegan a esto un rato para recargar; si queda fija, puede ser el regulador.", 13, 15);
                    return E("ok", "Normal", "En marcha, lo normal es entre 13 y 15 V.", 13, 15);
                case 0x0C:
                    if (!c.EnMarcha) return E("info", "Apagado", "El motor está apagado.", no, no);
                    if (!c.Parado) return E("info", "Andando", "El ralentí se mira con el auto parado.", no, no);
                    if (double.IsNaN(c.Temp) || !c.Caliente) return E("info", "Frío", "En frío es normal que gire más rápido.", no, no);
                    if (v >= 1800) return E("info", "Acelerado", "Soltá el acelerador para ver el ralentí.", 600, 1000);
                    if (Vaiven(ultimos) > 220) return E("atencion", "Raro", "Parado, sube y baja unas " + Vaiven(ultimos).ToString("N0", ci) + " vueltas. Puede ser una entrada de aire, la mariposa sucia o una bujía.", 600, 1000);
                    if (v < 550) return E("atencion", "Raro", "Gira muy lento: puede apagarse solo.", 600, 1000);
                    if (v > 1150) return E("atencion", "Raro", "Gira rápido para estar parado y caliente. Con el aire prendido sube un poco; si no, puede entrar aire de más.", 600, 1000);
                    return E("ok", "Normal", "Parado y caliente, lo normal es entre 600 y 1.000 vueltas, y que no suba y baje.", 600, 1000);
                case 0x06: case 0x07: case 0x08: case 0x09:
                    double hasta = pid == 0x06 || pid == 0x08 ? 20 : 10;      // la del momento va y viene más que la aprendida
                    if (c.Diesel) return E("info", "", "En los diésel no se usa para juzgar.", no, no);
                    if (!c.EnMarcha) { var s = E("info", "", "Se mide con el motor en marcha.", -hasta, hasta); s.Sin = c.Rpm < 300; return s; }
                    if (Pids.Imposible(pid, v)) return E("info", "", "Este auto la da de una forma que la app todavía no entiende: ese número no sirve.", no, no);
                    if (!c.Caliente) return E("info", "Frío", "Todavía no se puede juzgar: el motor está frío.", -hasta, hasta);
                    if (pid == 0x06 || pid == 0x08) return Math.Abs(v) > 20 ? E("atencion", "Raro", "Va y viene todo el tiempo; que quede tan lejos de cero mucho rato no es normal.", -hasta, hasta) : E("ok", "Normal", "Va y viene todo el tiempo alrededor de cero.", -hasta, hasta);
                    if (Math.Abs(v) > 25) return E("problema", "Mal", v > 0 ? "Agrega mucha nafta: entra aire de más, falta presión o hay un inyector tapado." : "Saca mucha nafta: un inyector que gotea, presión alta o un sensor que mide mal.", -hasta, hasta);
                    if (Math.Abs(v) > 15) return E("atencion", "Raro", (v > 0 ? "Agrega nafta de más para compensar. Puede ser una entrada de aire o un sensor sucio." : "Saca nafta para compensar. Puede ser presión alta o un sensor que mide mal.") + " Si tiene GNC, medilo en nafta.", -hasta, hasta);
                    if (Math.Abs(v) > 10) return E("info", "Algo corrida", "Un poco más de lo común. Con GNC es normal que se corra: medilo en nafta.", -hasta, hasta);
                    return E("ok", "Normal", "Lo normal es que quede entre -10 y +10 %.", -hasta, hasta);
                case 0x04: return c.Rpm < 300 ? new EstadoVivo { Sin = true, Motivo = "Se mide con el motor en marcha." } : new EstadoVivo();
                case 0x0B:
                    if (c.Diesel || !c.Ralenti || !c.Caliente) return E("info", "", c.Diesel ? "En los diésel no se usa para juzgar." : "Se juzga con el motor caliente, parado y regulando.", no, no);
                    return v <= 50 ? E("ok", "Normal", "Regulando, lo común es entre 20 y 50.", 20, 50) : E("info", "Alto", "Poco vacío para estar regulando. En motores que manejan el aire con las válvulas (Peugeot y Citroën VTi, Fiat MultiAir) es normal; en los demás puede entrar aire de más o faltar compresión.", 20, 50);
                case 0x5C:
                    return v > 135 ? E("atencion", "Raro", "Muy caliente para el aceite.", 80, 125) : v < 70 ? E("info", "Calentando", "El aceite tarda más que el agua en calentarse.", 80, 125) : E("ok", "Normal", "Lo común en caliente es entre 80 y 125 °C.", 80, 125);
                case 0x2F: return v < 10 ? E("info", "Bajo", "Queda poco combustible.", no, no) : new EstadoVivo();
                default: return new EstadoVivo();
            }
        }

        // Diferencia entre lo más alto y lo más bajo de las últimas mediciones, sin contar la peor de cada lado
        static double Vaiven(IList<double> h)
        {
            // Solo las últimas seguidas en ralentí: si venía acelerado o recién arranca, no cuenta como que sube y baja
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

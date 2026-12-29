// MCKAY CARSCAN - Pids: qué significa cada dato que da el auto (SAE J1979, modo 01) y los códigos de falla
// Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE).
// Las fórmulas salen de la norma SAE J1979 / ISO 15031-5 (tabla pública "OBD-II PIDs").

using System;
using System.Collections.Generic;
using System.Globalization;

namespace McKayCarScan
{
    public delegate double Formula(byte[] d);

    public class DefPid
    {
        public int Pid;
        public string Nombre;
        public string Unidad;
        public int Bytes;
        public Formula Calc;
        public string Grupo;      // Motor, Combustible, Aire, Escape, Eléctrico, Diésel, Contadores
        public int Decimales;
        public double Min, Max;   // para los gráficos
    }

    public class ValorPid
    {
        public int Pid;
        public string Nombre;
        public string Unidad;
        public double Valor;
        public string Texto;
        public string Grupo;
        public string Ecu;
    }

    public static class Pids
    {
        public static readonly Dictionary<int, DefPid> Tabla = new Dictionary<int, DefPid>();

        static void D(int pid, string nombre, string unidad, int bytes, Formula f, string grupo, int dec, double min, double max)
        {
            Tabla[pid] = new DefPid { Pid = pid, Nombre = nombre, Unidad = unidad, Bytes = bytes, Calc = f, Grupo = grupo, Decimales = dec, Min = min, Max = max };
        }
        static int AB(byte[] d) { return d[0] * 256 + d[1]; }

        static Pids()
        {
            D(0x04, "Carga del motor", "%", 1, d => d[0] * 100.0 / 255, "Motor", 0, 0, 100);
            D(0x05, "Temperatura del refrigerante", "°C", 1, d => d[0] - 40, "Motor", 0, -40, 130);
            D(0x06, "Ajuste de combustible corto (banco 1)", "%", 1, d => (d[0] - 128) * 100.0 / 128, "Combustible", 1, -30, 30);
            D(0x07, "Ajuste de combustible largo (banco 1)", "%", 1, d => (d[0] - 128) * 100.0 / 128, "Combustible", 1, -30, 30);
            D(0x08, "Ajuste de combustible corto (banco 2)", "%", 1, d => (d[0] - 128) * 100.0 / 128, "Combustible", 1, -30, 30);
            D(0x09, "Ajuste de combustible largo (banco 2)", "%", 1, d => (d[0] - 128) * 100.0 / 128, "Combustible", 1, -30, 30);
            D(0x0A, "Presión de combustible", "kPa", 1, d => d[0] * 3, "Combustible", 0, 0, 765);
            D(0x0B, "Presión del múltiple de admisión (MAP)", "kPa", 1, d => d[0], "Aire", 0, 0, 255);
            D(0x0C, "Vueltas del motor (RPM)", "rpm", 2, d => AB(d) / 4.0, "Motor", 0, 0, 7000);
            D(0x0D, "Velocidad", "km/h", 1, d => d[0], "Motor", 0, 0, 200);
            D(0x0E, "Avance del encendido", "°", 1, d => d[0] / 2.0 - 64, "Motor", 1, -20, 60);
            D(0x0F, "Temperatura del aire de admisión", "°C", 1, d => d[0] - 40, "Aire", 0, -40, 80);
            D(0x10, "Caudal de aire (MAF)", "g/s", 2, d => AB(d) / 100.0, "Aire", 1, 0, 200);
            D(0x11, "Posición de la mariposa", "%", 1, d => d[0] * 100.0 / 255, "Aire", 0, 0, 100);
            D(0x1F, "Tiempo desde que arrancó el motor", "s", 2, d => AB(d), "Contadores", 0, 0, 3600);
            D(0x21, "Km recorridos con la luz de falla prendida", "km", 2, d => AB(d), "Contadores", 0, 0, 65535);
            D(0x22, "Presión del riel (relativa)", "kPa", 2, d => AB(d) * 0.079, "Combustible", 0, 0, 5000);
            D(0x23, "Presión del riel de combustible", "kPa", 2, d => AB(d) * 10, "Diésel", 0, 0, 200000);
            D(0x2C, "EGR pedida", "%", 1, d => d[0] * 100.0 / 255, "Escape", 0, 0, 100);
            D(0x2D, "Error de la EGR", "%", 1, d => (d[0] - 128) * 100.0 / 128, "Escape", 0, -100, 100);
            D(0x2F, "Nivel de combustible", "%", 1, d => d[0] * 100.0 / 255, "Combustible", 0, 0, 100);
            D(0x30, "Arranques en caliente desde el último borrado", "", 1, d => d[0], "Contadores", 0, 0, 255);
            D(0x31, "Km desde el último borrado de errores", "km", 2, d => AB(d), "Contadores", 0, 0, 65535);
            D(0x33, "Presión atmosférica", "kPa", 1, d => d[0], "Aire", 0, 0, 120);
            D(0x3C, "Temperatura del catalizador (banco 1)", "°C", 2, d => AB(d) / 10.0 - 40, "Escape", 0, 0, 1000);
            D(0x42, "Tensión de la computadora (batería)", "V", 2, d => AB(d) / 1000.0, "Eléctrico", 1, 8, 16);
            D(0x43, "Carga absoluta", "%", 2, d => AB(d) * 100.0 / 255, "Motor", 0, 0, 200);
            D(0x44, "Lambda pedida", "", 2, d => AB(d) * 2.0 / 65536, "Combustible", 2, 0.5, 1.5);
            D(0x45, "Posición relativa de la mariposa", "%", 1, d => d[0] * 100.0 / 255, "Aire", 0, 0, 100);
            D(0x46, "Temperatura ambiente", "°C", 1, d => d[0] - 40, "Aire", 0, -20, 60);
            D(0x49, "Posición del acelerador", "%", 1, d => d[0] * 100.0 / 255, "Motor", 0, 0, 100);
            D(0x4D, "Minutos con la luz de falla prendida", "min", 2, d => AB(d), "Contadores", 0, 0, 65535);
            D(0x4E, "Minutos desde el último borrado de errores", "min", 2, d => AB(d), "Contadores", 0, 0, 65535);
            D(0x5C, "Temperatura del aceite", "°C", 1, d => d[0] - 40, "Motor", 0, -40, 160);
            D(0x5E, "Consumo de combustible", "L/h", 2, d => AB(d) / 20.0, "Combustible", 1, 0, 50);
            D(0x62, "Torque real", "%", 1, d => d[0] - 125, "Motor", 0, -125, 130);
            D(0xA6, "Odómetro (km del auto)", "km", 4, d => ((long)d[0] << 24 | (long)d[1] << 16 | (long)d[2] << 8 | d[3]) / 10.0, "Contadores", 0, 0, 2000000);
        }

        // Un valor que en un auto no puede ser: el sensor está desconectado o el dato llegó mal
        public static bool Imposible(int pid, double v)
        {
            switch (pid)
            {
                case 0x05: return v <= -40 || v > 150;
                case 0x0F: case 0x46: return v <= -40 || v > 120;
                case 0x5C: return v <= -40 || v > 180;
                case 0x0C: return v > 10000;
                case 0x06: case 0x07: case 0x08: case 0x09: return Math.Abs(v) > 50;      // ningún motor corrige tanto. En el Palio 2017 la computadora lo da en otra escala: decía 74 %
                case 0x42: return v < 6 || v > 18;
                default: return false;
            }
        }

        public static ValorPid Decodificar(int pid, byte[] datos, string ecu)
        {
            DefPid def;
            if (!Tabla.TryGetValue(pid, out def)) return null;
            if (datos == null || datos.Length < def.Bytes) return null;
            double v = def.Calc(datos);
            return new ValorPid
            {
                Pid = pid, Nombre = def.Nombre, Unidad = def.Unidad, Valor = v, Grupo = def.Grupo, Ecu = ecu,
                Texto = v.ToString("N" + def.Decimales, new CultureInfo("es-AR")) + (def.Unidad.Length > 0 ? " " + def.Unidad : "")
            };
        }

        public static string TipoCombustible(int v)
        {
            switch (v)
            {
                case 1: return "Nafta";
                case 2: return "Metanol";
                case 3: return "Etanol";
                case 4: return "Diésel";
                case 5: return "GLP";
                case 6: return "GNC";
                case 8: return "Eléctrico";
                case 9: return "Bi-combustible (nafta)";
                case 12: return "Bi-combustible (GLP)";
                case 13: return "Bi-combustible (GNC)";
                case 17: return "Híbrido (nafta)";
                case 19: return "Híbrido (diésel)";
                case 20: return "Híbrido (eléctrico)";
                default: return "";
            }
        }

        public static string NormaObd(int v)
        {
            switch (v)
            {
                case 1: return "OBD-II (California)";
                case 2: return "OBD (EPA, EE.UU.)";
                case 3: return "OBD y OBD-II";
                case 6: return "EOBD (Europa)";
                case 7: return "EOBD y OBD-II";
                case 9: return "EOBD, OBD y OBD-II";
                case 10: return "JOBD (Japón)";
                case 13: return "JOBD y EOBD";
                case 17: return "EMD";
                case 18: return "HD OBD-C";
                case 25: return "OBDBr-1 (Brasil)";
                case 26: return "OBDBr-2 (Brasil)";
                case 27: return "KOBD (Corea)";
                case 28: return "IOBD I (India)";
                case 29: return "IOBD II (India)";
                case 30: return "HD EOBD-IV";
                case 33: return "OBDBr-3 (Brasil)";
                default: return v > 0 ? "Norma " + v : "";
            }
        }

        // Dos bytes -> código de falla (SAE J2012). 0000 = vacío.
        public static string Dtc(byte a, byte b)
        {
            if (a == 0 && b == 0) return null;
            char letra = "PCBU"[(a >> 6) & 3];
            return string.Format("{0}{1}{2:X1}{3:X2}", letra, (a >> 4) & 3, a & 0x0F, b);
        }
    }

    // Monitores de emisiones (PID 01 01): el auto se va autochequeando. Si muchos están "sin terminar", probablemente borraron los errores hace poco.
    public class Monitor
    {
        public string Nombre;
        public bool Completo;
        public bool Continuo;      // se controla todo el tiempo mientras anda
    }

    public class EstadoMonitores
    {
        public bool LuzFalla;
        public int CantidadCodigos;
        public bool Diesel;
        public List<Monitor> Lista = new List<Monitor>();
        // Los de todo el tiempo no cuentan: tampoco los mira la inspección de California. En un Palio 2017 «Componentes» no figuró terminado en ninguna de las cinco lecturas
        public int Incompletos { get { int n = 0; foreach (var m in Lista) if (!m.Completo && Array.IndexOf(Continuos, m.Nombre) < 0) n++; return n; } }

        static readonly string[] Continuos = { "Fallas de encendido", "Sistema de combustible", "Componentes" };
        static readonly string[] Nafta = { "Catalizador", "Catalizador calefaccionado", "Sistema de evaporación (EVAP)", "Aire secundario", "Aire acondicionado", "Sensores de oxígeno", "Calentador de los sensores de oxígeno", "EGR / VVT" };
        static readonly string[] NombresDiesel = { "Catalizador NMHC", "NOx / SCR (urea)", "", "Presión del turbo", "", "Sensor de gases de escape", "Filtro de partículas (DPF)", "EGR / VVT" };

        // Varias computadoras (motor, caja): la luz está prendida si alguna la pide, los errores se suman
        // y un autochequeo está completo solo si lo está en todas
        public void Sumar(EstadoMonitores o)
        {
            LuzFalla |= o.LuzFalla;
            CantidadCodigos += o.CantidadCodigos;
            foreach (var m in o.Lista)
            {
                var x = Lista.Find(delegate(Monitor y) { return y.Nombre == m.Nombre; });
                if (x == null) Lista.Add(m); else x.Completo &= m.Completo;
            }
        }

        public static EstadoMonitores Desde(byte[] d)
        {
            if (d == null || d.Length < 4) return null;     // cortado: no se sabe, que no es lo mismo que "apagada"
            var e = new EstadoMonitores();
            e.LuzFalla = (d[0] & 0x80) != 0;
            e.CantidadCodigos = d[0] & 0x7F;
            e.Diesel = (d[1] & 0x08) != 0;
            for (int i = 0; i < 3; i++)
                if ((d[1] & (1 << i)) != 0) e.Lista.Add(new Monitor { Nombre = Continuos[i], Completo = (d[1] & (1 << (i + 4))) == 0, Continuo = true });
            var nombres = e.Diesel ? NombresDiesel : Nafta;
            for (int i = 0; i < 8; i++)
            {
                if (nombres[i].Length == 0) continue;
                if (!e.Diesel && i == 4) continue;   // A/C: obsoleto
                if ((d[2] & (1 << i)) != 0) e.Lista.Add(new Monitor { Nombre = nombres[i], Completo = (d[3] & (1 << i)) == 0 });
            }
            return e;
        }
    }
}

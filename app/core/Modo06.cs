// MCKAY CARSCAN - Modo 06: resultados de los autochequeos que hace la computadora del motor
// Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE).
// Sirve para ver problemas ANTES de que aparezca un código de falla (o aunque hayan borrado los errores):
// fallas de encendido por cilindro, eficiencia del catalizador, sondas lambda, EGR, EVAP, filtro de partículas.
// Formato según SAE J1979 / ISO 15031-5 (solo autos con CAN).

using System;
using System.Collections.Generic;
using System.Globalization;

namespace McKayCarScan
{
    public class Prueba06
    {
        public int Mid, Tid, Uas;
        public double Valor, Min, Max;
        public bool Pasa;
        public bool SinHacer;         // la computadora todavía no hizo esta prueba (informa valor y límites en cero)
        public string Nombre = "";
        public string Detalle = "";
        public int Cilindro;          // 1..12 en las pruebas de fallas de encendido (0 si no es de un cilindro)
        public bool SinMaximo, SinMinimo;      // el auto puso el tope de la escala: no le puso límite de ese lado
        public string Unidad = "";
        public bool EsConteoFallas;   // TID 0B/0C de los cilindros: cuántas fallas de encendido hubo
    }

    public static class Modo06
    {
        public static string NombreMid(int mid)
        {
            if (mid >= 0x01 && mid <= 0x10) { int i = mid - 1; return string.Format("Sonda lambda banco {0} sensor {1}", i / 4 + 1, i % 4 + 1); }
            if (mid >= 0x41 && mid <= 0x50) { int i = mid - 0x41; return string.Format("Calentador de la sonda banco {0} sensor {1}", i / 4 + 1, i % 4 + 1); }
            if (mid >= 0xA2 && mid <= 0xAD) return "Fallas de encendido, cilindro " + (mid - 0xA1);
            switch (mid)
            {
                case 0x21: return "Catalizador banco 1";
                case 0x22: return "Catalizador banco 2";
                case 0x23: return "Catalizador banco 3";
                case 0x24: return "Catalizador banco 4";
                case 0x31: return "EGR / VVT banco 1";
                case 0x32: return "EGR / VVT banco 2";
                case 0x35: return "VVT banco 1";
                case 0x36: return "VVT banco 2";
                case 0x39: return "EVAP: fuga de 0,150\"";
                case 0x3A: return "EVAP: fuga de 0,090\"";
                case 0x3B: return "EVAP: fuga de 0,040\"";
                case 0x3C: return "EVAP: fuga de 0,020\"";
                case 0x3D: return "EVAP: caudal de purga";
                case 0x61: return "Catalizador calefaccionado banco 1";
                case 0x62: return "Catalizador calefaccionado banco 2";
                case 0x71: return "Aire secundario 1";
                case 0x72: return "Aire secundario 2";
                case 0x81: return "Sistema de combustible banco 1";
                case 0x82: return "Sistema de combustible banco 2";
                case 0x85: return "Presión del turbo banco 1";
                case 0x86: return "Presión del turbo banco 2";
                case 0x90: return "Sistema de NOx banco 1";
                case 0x91: return "Sistema de NOx banco 2";
                case 0x98: return "Catalizador de NOx / SCR banco 1";
                case 0x99: return "Catalizador de NOx / SCR banco 2";
                case 0xA1: return "Fallas de encendido (general)";
                case 0xB0: return "Filtro de partículas (DPF) banco 1";
                case 0xB1: return "Filtro de partículas (DPF) banco 2";
                default: return "Autochequeo " + mid.ToString("X2");
            }
        }

        // Unidades de la norma SAE J1979 (UAS ID): escala, corrimiento y nombre. Las que no están se muestran tal cual, sin unidad.
        class Uas { public double Escala; public double Suma; public string Unidad; }
        static readonly Dictionary<int, Uas> Unidades = new Dictionary<int, Uas>();
        static void U(int id, double escala, string unidad, double suma) { Unidades[id] = new Uas { Escala = escala, Unidad = unidad, Suma = suma }; }
        static void U(int id, double escala, string unidad) { U(id, escala, unidad, 0); }
        static Modo06()
        {
            // Sin signo
            U(0x01, 1, ""); U(0x02, 0.1, ""); U(0x03, 0.01, ""); U(0x04, 0.001, ""); U(0x05, 0.0000305, ""); U(0x06, 0.000305, "");
            U(0x07, 0.25, "rpm"); U(0x08, 0.01, "km/h"); U(0x09, 1, "km/h");
            U(0x0A, 0.122, "mV"); U(0x0B, 0.001, "V"); U(0x0C, 0.01, "V"); U(0x0D, 0.00390625, "mA"); U(0x0E, 0.001, "A"); U(0x0F, 0.01, "A");
            U(0x10, 1, "ms"); U(0x11, 100, "ms"); U(0x12, 1, "s");
            U(0x13, 0.001, "ohm"); U(0x14, 1, "ohm"); U(0x15, 1000, "ohm");
            U(0x16, 0.1, "°C", -40);
            U(0x17, 0.01, "kPa"); U(0x18, 0.0117, "kPa"); U(0x19, 0.079, "kPa"); U(0x1A, 1, "kPa"); U(0x1B, 10, "kPa");
            U(0x1C, 0.01, "°"); U(0x1D, 0.5, "°"); U(0x1E, 0.0000305, "lambda"); U(0x1F, 0.05, "aire/combustible"); U(0x20, 0.00390625, "");
            U(0x21, 0.001, "Hz"); U(0x22, 1, "Hz"); U(0x23, 1000, "Hz"); U(0x24, 1, ""); U(0x25, 1, "km");
            U(0x27, 0.01, "g/s"); U(0x28, 1, "g/s"); U(0x2F, 0.01, "%"); U(0x30, 0.001526, "%"); U(0x34, 1, "min"); U(0x35, 10, "ms"); U(0x39, 0.01, "%", -327.68);
            U(0x26, 0.1, "mV"); U(0x29, 0.25, "Pa/s"); U(0x2A, 0.001, "kg/h"); U(0x2B, 1, "cambios"); U(0x2C, 0.01, "g"); U(0x2D, 0.01, "mg"); U(0x31, 0.001, "l");
            U(0x32, 0.0000305, "pulgadas"); U(0x33, 0.00024414, "lambda"); U(0x36, 0.01, "g"); U(0x37, 0.1, "g"); U(0x38, 1, "g"); U(0x3A, 0.001, "g"); U(0x3B, 0.0001, "g");
            U(0x3C, 0.1, "µs"); U(0x3D, 0.01, "mA"); U(0x3E, 0.00006103516, "mm"); U(0x3F, 0.01, "l"); U(0x40, 1, "ppm"); U(0x41, 0.01, "µA");
            // Con signo
            U(0x81, 1, ""); U(0x82, 0.1, ""); U(0x83, 0.01, ""); U(0x84, 0.001, ""); U(0x85, 0.0000305, ""); U(0x86, 0.000305, "");
            U(0x8A, 0.122, "mV"); U(0x8B, 0.001, "V"); U(0x8C, 0.01, "V"); U(0x8D, 0.00390625, "mA"); U(0x8E, 0.001, "A"); U(0x90, 1, "ms");
            U(0x96, 0.1, "°C"); U(0x9C, 0.01, "°"); U(0x9D, 0.5, "°"); U(0xA8, 1, "g/s"); U(0xAF, 0.01, "%"); U(0xB0, 0.003052, "%");
            U(0x87, 1, "ppm"); U(0x99, 0.1, "kPa"); U(0xA9, 0.25, "Pa/s"); U(0xAD, 0.01, "mg"); U(0xAE, 0.1, "mg"); U(0xB1, 2, "mV/s");
            U(0xFC, 0.01, "kPa"); U(0xFD, 0.001, "kPa"); U(0xFE, 0.25, "Pa");
        }

        // Cuántas fallas de encendido son muchas no lo dice la norma, y cada motor tiene su límite: la app muestra el número y lo pinta solo si el motor lo marcó con un código (P0300 a P0312)
        public static bool LoMarco(List<CodigoLeido> codigos) { return codigos != null && codigos.Exists(delegate(CodigoLeido c) { return string.CompareOrdinal(c.Codigo, "P0300") >= 0 && string.CompareOrdinal(c.Codigo, "P0312") <= 0; }); }

        public static List<Prueba06> Desde(byte[] d)
        {
            var r = new List<Prueba06>();
            if (d == null || d.Length < 10 || d[0] != 0x46) return r;
            for (int i = 1; i + 8 < d.Length; i += 9)
            {
                int mid = d[i], tid = d[i + 1], uas = d[i + 2];
                bool conSigno = uas >= 0x80;
                double v = Num(d[i + 3], d[i + 4], conSigno), mn = Num(d[i + 5], d[i + 6], conSigno), mx = Num(d[i + 7], d[i + 8], conSigno);
                Uas un;
                if (!Unidades.TryGetValue(uas, out un)) un = new Uas { Escala = 1, Unidad = "" };
                string unidad = un.Unidad;
                var p = new Prueba06 { Mid = mid, Tid = tid, Uas = uas, Valor = v * un.Escala + un.Suma, Min = mn * un.Escala + un.Suma, Max = mx * un.Escala + un.Suma, Pasa = v >= mn && v <= mx, Nombre = NombreMid(mid) };
                if (mid >= 0xA2 && mid <= 0xAD) p.Cilindro = mid - 0xA1;
                p.Unidad = unidad; p.SinMaximo = d[i + 7] == (conSigno ? 0x7F : 0xFF) && d[i + 8] == 0xFF; p.SinMinimo = conSigno ? d[i + 5] == 0x80 && d[i + 6] == 0 : d[i + 5] == 0 && d[i + 6] == 0;
                // Según la norma, después de borrar los errores todo queda en cero hasta que la prueba se hace. No es que haya dado bien.
                p.SinHacer = d[i + 3] == 0 && d[i + 4] == 0 && d[i + 5] == 0 && d[i + 6] == 0 && d[i + 7] == 0 && d[i + 8] == 0;
                if ((mid >= 0xA1 && mid <= 0xAD) && (tid == 0x0B || tid == 0x0C)) p.EsConteoFallas = true;
                if (p.SinHacer)
                {
                    p.Pasa = false;
                    p.Detalle = string.Format("Todavía no se hizo (prueba {0:X2})", tid);
                }
                else if (p.EsConteoFallas)
                {
                    p.Detalle = string.Format("{0:N0} {1} de encendido {2}", p.Valor, p.Valor == 1 ? "falla" : "fallas", tid == 0x0C ? "en el último recorrido" : "(promedio de los últimos 10 recorridos)");
                    p.Pasa = p.Max <= 0 || p.Valor <= p.Max;      // el límite que da el propio motor, si lo da
                }
                else
                {
                    var ci = new CultureInfo("es-AR");
                    string u = unidad.Length > 0 ? " " + unidad : "";
                    p.Detalle = string.Format(ci, "{0} (prueba {1:X2}): {2:0.###}{3}, límite {4:0.###} a {5:0.###}{3}", p.Pasa ? "Pasa" : "No pasa", tid, p.Valor, u, p.Min, p.Max);
                }
                r.Add(p);
            }
            return r;
        }

        // Las que dicen algo de la sonda de adelante y del catalizador, con el límite que trae el propio auto. El 09 y el 0A los define la norma (SAE J1979): cuánto tarda la sonda entre un cambio y
        // otro, y en ir y volver. Los del catalizador son de cada marca: se muestra el número tal cual. Sin un límite de verdad no se muestra nada
        public static List<Prueba06> ContraSuLimite(List<Prueba06> l)
        {
            return l.FindAll(delegate(Prueba06 p) { return !p.SinHacer && !p.EsConteoFallas && !(p.SinMaximo && p.SinMinimo) && (((p.Mid == 0x01 || p.Mid == 0x05) && (p.Tid == 0x09 || p.Tid == 0x0A) && p.Unidad == "ms" && !p.SinMaximo) || (p.Mid >= 0x21 && p.Mid <= 0x24)); });
        }
        public static string NombreCorto(Prueba06 p, bool dos)
        {
            string banco = !dos ? "" : p.Mid == 0x01 || p.Mid == 0x21 ? ", primera fila" : p.Mid == 0x05 || p.Mid == 0x22 ? ", segunda fila" : "";
            return p.Mid >= 0x21 ? "Catalizador" + banco : (p.Tid == 0x0A ? "Sonda de adelante: ida y vuelta" : "Sonda de adelante: entre cambios") + banco;
        }
        // Los tiempos, en segundos
        public static string Numero(Prueba06 p, double v) { var ci = new CultureInfo("es-AR"); return p.Unidad == "ms" ? (v / 1000).ToString("0.00", ci) + " s" : v.ToString(Math.Abs(v) >= 100 ? "0" : "0.###", ci) + (p.Unidad.Length > 0 ? " " + p.Unidad : ""); }
        public static string Tope(Prueba06 p) { return p.SinMaximo ? "mínimo " + Numero(p, p.Min) : p.SinMinimo ? "máximo " + Numero(p, p.Max) : "de " + Numero(p, p.Min) + " a " + Numero(p, p.Max); }

        static double Num(byte a, byte b, bool conSigno)
        {
            int v = a * 256 + b;
            if (conSigno && v >= 0x8000) v -= 0x10000;
            return v;
        }
    }
}

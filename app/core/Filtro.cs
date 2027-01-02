// MCKAY CARSCAN - Filtro: el filtro de partículas de los diésel (y de algunos nafteros nuevos), cada cuánto se limpia solo. SOLO LEE.
// Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE).
// Es un dato de la norma (SAE J1979, 01 8B). Va el número solo: no hay una fuente que diga cuánto es mucho o poco en cada motor.

using System;
using System.Globalization;

namespace McKayCarScan
{
    public class FiltroParticulas
    {
        public int Km = -1, Minutos = -1;      // promedio entre una limpieza y la siguiente. -1: no lo dice
        public bool Limpiando;                 // se está limpiando ahora

        // El primer byte dice qué trae. Un cero no es un dato: hay autos que avisan que lo tienen y dan siempre cero (un BMW, dos Volkswagen). null: no dice nada
        public static FiltroParticulas De(byte[] d)
        {
            if (d == null || d.Length < 7) return null; var f = new FiltroParticulas(); int m = d[3] * 256 + d[4], k = d[5] * 256 + d[6];
            if ((d[0] & 0x20) != 0 && m > 0 && m < 65535) f.Minutos = m; if ((d[0] & 0x40) != 0 && k > 0 && k < 65535) f.Km = k; f.Limpiando = (d[0] & 1) != 0 && (d[1] & 1) != 0;
            return f.Km > 0 || f.Minutos > 0 || f.Limpiando ? f : null;
        }
        static string N(int v) { return v.ToString("N0", CultureInfo.GetCultureInfo("es-AR")); }
        public string Cada { get { return Km > 0 ? N(Km) + " km" : Minutos > 0 ? N(Minutos) + " minutos" : ""; } }
        public string Nota { get { return "En promedio, según el motor." + (Km > 0 && Minutos > 0 ? " En tiempo, cada " + N(Minutos) + " minutos de andar." : ""); } }
    }

    public partial class Obd
    {
        // Dos veces, y tienen que dar lo mismo
        FiltroParticulas LeerFiltro()
        {
            if (!Soporta(0x8B) || NoSeGrabo("018B")) return null; var a = FiltroParticulas.De(LeerCrudo("018B", 0x41, 0x8B)); var b = FiltroParticulas.De(LeerCrudo("018B", 0x41, 0x8B));
            return a == null || b == null || a.Km != b.Km || a.Minutos != b.Minutos ? null : b;
        }
    }
}

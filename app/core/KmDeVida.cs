// MCKAY CARSCAN - KmDeVida: los km que el motor contó en toda su vida (servicio 09, dato 17). SOLO LEE.
// Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE).
// En Europa lo exigen en todos los autos con motor desde 2021 (Reglamento UE 2018/1832, anexo XXII). La ley dice qué contar, no cómo escribirlo: el orden de los números
// sale de Caruspex (MIT), que lo sacó de una Ford E-350 leída al lado de un escáner. Con un solo auto no alcanza para estar seguros: va como «falta confirmarlo», no confirma los km
// del tablero y, si marca de más, la app pide revisar pero no acusa. Se le pregunta solo al que dice que lo tiene.

using System;
using System.Collections.Generic;

namespace McKayCarScan
{
    public partial class Obd
    {
        void LeerKmDeVida(Revision rv)
        {
            if (!elm.EsCan || NoSeGrabo("0900") || !rv.Kms.TrueForAll(delegate(KmLeido k) { return k.Lugar != "devida"; })) return;
            string yo = EcuMotor; var lista = elm.Pedir("0900", 1500).Find(delegate(Mensaje m) { return m.Ecu == yo && !m.Danado; }); if (lista == null || !Ofrece09(lista.Datos, 0x17)) return;
            double a = DeVida(), b = DeVida(); if (double.IsNaN(a) || Math.Abs(a - b) > 1) return;
            rv.Kms.Add(new KmLeido { Lugar = "devida", Ecu = yo, Km = Math.Floor(a), Dijo = a, Certeza = "dudoso", Ficha = "norma09:Km de toda la vida (09 17)", Nota = "Lo que el motor contó desde nuevo. Falta confirmarlo con otro auto" });
        }
        double DeVida() { string yo = EcuMotor; var m = elm.Pedir("0917", 3000).Find(delegate(Mensaje x) { return x.Ecu == yo && !x.Danado; }); return m == null ? double.NaN : KmDeVida(m.Datos); }

        // 49 00, a veces cuántos vienen (01), y cuatro bytes: un bit por cada dato que ofrece
        public static bool Ofrece09(byte[] d, int dato)
        {
            int desde = d == null || d.Length < 6 || d[0] != 0x49 || d[1] != 0 ? 0 : d.Length == 6 ? 2 : d.Length == 7 && d[2] == 1 ? 3 : 0; if (desde == 0 || dato < 1 || dato > 32) return false;
            return (d[desde + (dato - 1) / 8] & (1 << (7 - (dato - 1) % 8))) != 0;
        }
        // 49 17, a veces 01, y cuatro números de cuatro bytes: km de hace poco, km de toda la vida (de a 0,1), litros de hace poco y litros de toda la vida (de a 0,01).
        // Si algo no cierra (más km hace poco que en toda la vida, o un consumo que no puede ser), no se usa
        public static double KmDeVida(byte[] d)
        {
            int desde = d == null || d.Length < 18 || d[0] != 0x49 || d[1] != 0x17 ? 0 : d.Length == 18 ? 2 : d.Length == 19 && d[2] == 1 ? 3 : 0; if (desde == 0) return double.NaN;
            var v = new double[4]; for (int i = 0; i < 4; i++) { double n = d[desde + i * 4] * 16777216.0 + d[desde + i * 4 + 1] * 65536 + d[desde + i * 4 + 2] * 256 + d[desde + i * 4 + 3]; v[i] = n < 1 || n >= 2147483647 ? double.NaN : n * (i < 2 ? 0.1 : 0.01); }
            if (double.IsNaN(v[1]) || v[1] > 3000000 || v[0] > v[1] || v[2] > v[3]) return double.NaN;
            if (v[1] >= 100 && !double.IsNaN(v[3])) { double cada100 = 100 * v[3] / v[1]; if (cada100 < 0.2 || cada100 > 60) return double.NaN; }
            return v[1];
        }
    }
}

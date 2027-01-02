// MCKAY CARSCAN - Pruebas de «Aprender con Claude»: que nunca salga una pregunta que no sea de solo lectura, y que lo que contesta esté bien. No va en la app.
// Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE).

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;

namespace McKayCarScan
{
    public static class PruebaPuente
    {
        static List<string> mal;
        static void Ver(bool bien, string que) { if (!bien) mal.Add(que); }

        // Lo que puede salir por el cable: configurar el adaptador, preguntas de solo lectura y nada más
        static readonly string[] DelAdaptador = { "ATZ", "ATWS", "ATD", "ATI", "AT@1", "ATE0", "ATL0", "ATH1", "ATS", "ATSP", "ATDP", "ATRV", "ATST", "ATAT", "ATSH", "ATCP", "ATCRA", "ATCEA", "ATAR", "ATAL", "ATFC", "ATCF", "ATCM", "ATCAF", "ATCS", "ATTP", "ATMA", "ATPPS", "ATPC", "ATKW", "ATM0", "ATR1", "ATIIA", "ATFI", "ATSI", "ATPB810A", "ATSW", "STI", "STP31", "STP32", "STP33", "STP53", "STPBR", "STCMM0", "STFAC", "STFPA", "STM" };
        public static string LoRaro(IEnumerable<string> mandado)
        {
            string aQuien = "", ext = ""; bool en50 = false;
            foreach (var m in mandado)
            {
                string c = m.Replace(" ", "").ToUpperInvariant(); if (c.Length == 0 || c == "(ESPACIO)") continue;
                bool ok = false; if (c.StartsWith("ATSH", StringComparison.Ordinal)) aQuien = c.Substring(4); if (c.StartsWith("ATCEA", StringComparison.Ordinal)) ext = c.Substring(5);
                if (c == "STP33" || c == "ATSPB") en50 = true; else if (c.StartsWith("STP3", StringComparison.Ordinal) || c.StartsWith("ATSP", StringComparison.Ordinal) || c == "ATD" || c == "ATZ") en50 = false;
                // Abrir la charla común, nada más que al tablero y a la carrocería de los Fiat, y por la red de 50
                if (c == "1081") { if (!en50 || aQuien != "7B0" || (ext != "85" && ext != "04")) return m + " a " + aQuien + ":" + ext; continue; }
                // Las fallas de un Chevrolet, en su idioma: solo esa lista, y solo a esas cinco
                if (c == "A98112" || c == "03A9811200000000") { if (Array.IndexOf(new[] { "241", "242", "243", "247", "24C" }, aQuien) < 0) return m + " a " + aQuien; continue; }
                // El saludo y la despedida, nada más que a las cuatro de Peugeot y Citroën
                if (c == "81" || c == "82") { if (Array.IndexOf(new[] { "6A8", "6A9", "6AD", "6B5" }, aQuien) < 0) return m + " a " + aQuien; continue; }
                if (c.StartsWith("AT", StringComparison.Ordinal) || c.StartsWith("ST", StringComparison.Ordinal)) { foreach (var x in DelAdaptador) if (c.StartsWith(x, StringComparison.Ordinal)) ok = true; if (c.StartsWith("ATCSM", StringComparison.Ordinal)) ok = c == "ATCSM1"; if (c.StartsWith("ATPP", StringComparison.Ordinal)) ok = c == "ATPPS"; if (c.StartsWith("ATWM", StringComparison.Ordinal)) ok = c.Length == 12 && c.StartsWith("ATWM81", StringComparison.Ordinal) && c.EndsWith("F13E", StringComparison.Ordinal); }
                else ok = GuionPuente.SePuede(c);
                if (!ok) return m;
            }
            return "";
        }

        static Obd Conectar(AutoVirtual a, out PruebaEscucha.Espia e) { e = new PruebaEscucha.Espia(a); var o = new Obd(e); o.Conectar(null); return o; }
        static List<string> Correr(Obd o, string familia, string guion, out string corte, out CorredorPuente c)
        {
            var l = new List<string>(); c = new CorredorPuente(o) { Familia = familia, Escribir = delegate(string s) { l.Add(s); } }; if (o.VinLeido.Length == 17) c.Vins.Add(o.VinLeido);
            var g = GuionPuente.Leer(guion); if (g.Mal.Count > 0) { corte = "MAL: " + string.Join(" / ", g.Mal.ToArray()); return l; }
            corte = c.Correr(g); return l;
        }
        static List<string> Correr(string auto, string familia, string guion, out string corte) { PruebaEscucha.Espia e; var a = AutoVirtual.Crear(auto); a.Quieto = true; var o = Conectar(a, out e); CorredorPuente c; var l = Correr(o, familia, guion, out corte, out c); string r = LoRaro(e.Mandado); Ver(r.Length == 0, auto + ": se mandó " + r); Ver(!o.AdaptadorSucio, auto + ": el adaptador no quedó como estaba"); Ver(o.LeerPid(0x0C).Count > 0, auto + ": después no contesta el motor"); return l; }
        static string Con(List<string> l, string parte) { foreach (var x in l) if (x.IndexOf(parte, StringComparison.Ordinal) >= 0) return x; return ""; }

        // Nada que borre, escriba, mueva o abra: ni solo, ni adentro de un rango, ni disfrazado
        static void NoSePuede()
        {
            foreach (var x in new[] { "04", "0400", "14FFFFFF", "14", "2EF190", "2EF19041", "3B90", "3D00", "2F0100", "300100", "310101", "3101FF00", "1101", "1001", "1003", "10C0", "1092", "2701", "2801", "8501", "8502", "34", "36", "37", "18", "1800", "180000", "1800FF01", "1804FF00", "1810FF00", "17FF01", "1700FF", "17FF0000", "17", "81", "82", "3E", "1081", "21870001", "21C08001", "3E00", "3E80", "0800", "080100", "0501", "050100", "2322F190", "23", "2A01", "2C01", "1802", "180200FF", "1802FF0000", "19", "1901FF", "1903", "190A", "220", "22F1", "22F190F1", "22F190 04", "ATZ", "ATSH7E0", "ATPP", "STI", "STP53", "ATMA", "22F19O", "0x04", "-04", "+04", "０４", "22F1 90" })
            {
                foreach (var g in new[] { x, "? " + x, "?" + x, "a 7E0 7E8\n? " + x, "a 7E0 7E8\n" + x, "repetir 2 0 " + x, "rango " + x + " " + x, "a motor\n? 010C " + x })
                {
                    if (x == "22F1 90" && g == "22F1 90") continue;
                    var r = GuionPuente.Leer(g); foreach (var o in r.Ordenes) foreach (var p in o.Pedidos) Ver(GuionPuente.SePuede(p), "se dejó pasar " + p + " en «" + g + "»");
                    Ver(r.Mal.Count > 0, "no se frenó «" + g.Replace("\n", " / ") + "»");
                }
            }
            foreach (var x in new[] { "rango 0100 04FF", "rango 21F0 2210", "rango 1A00 2200", "rango 22FF00 230000", "rango 0300 0500", "rango 03 04", "rango 190200 1902FF", "rango 22F1FF 22F100", "rango 220000 22FFFF", "rango 020000 02FFFF", "a 7DF", "a 7DF 7E8", "a 7E8 7E0", "a 7EA 7E2", "a 123 12B", "a 412 41A", "a 7E0 412", "a 7E0 7E0", "a 6F1", "a 18DB33F1", "a 18DB33F1 18DAF133", "a 18DA10F2", "a 18DA10F1 18DAF128", "a 000 7E8", "a C233F1", "a 8110F1 28", "a 7E0;04", "a", "?", "rango", "repetir", "repetir 9999 0 010C", "repetir 3 -1 010C", "repetir -3 1 010C", "repetir 2 NaN 010C", "esperar 9999", "esperar -1", "esperar NaN", "escuchar 33 5 412", "escuchar 33 5", "escuchar 500 999 412", "escuchar 500 5 ZZZ", "escuchar 500x 5 412", "linea 50", "linea ms", "linea", "km", "km hola", "km -5", "direcciones algo", "direcciones todas", "DIRECCIONES TODAS", "cada", "cada 04", "cada 14FFFFFF", "cada 010C", "cada 03", "cada rango 0100 0120", "cada cada 22F190", "cada escuchar", "cada repetir 2 0 22F190", "terminar", "terminar todo", "borrar", "borrar todo", "at z", "hola que tal", "a 7E0 7E8\n010C", "a 7E0 7E8\nrango 0100 0120", "a 7E0 7E8 sola", "a 752 652 sola", "a 6B5 sola\n81", "a 6B5 sola\n? 81", "a 6B5 sola\n? 3E", "a 6B5 sola\n? 10C0", "a 6B5 sola\n? 14FF00", "a 6B5 sola\n? 3101", "rango 218700 21870F" })
                Ver(GuionPuente.Leer(x).Mal.Count > 0, "no se frenó «" + x.Replace("\n", " / ") + "»");
            foreach (var x in new[] { "escuchar 500 5", "? 22F190", "22f190", "?0105", "? 0100 0120 03 07 0A 0902 020200 0600", "a 7E0\n? 22F190 1902FF 2180 1A90 1904C00350FF 1906C00350FF", "a 7e0 7e8\nrango 22f100 22f1ff", "a 18DA10F1\n? 22F190", "a 6F1:60\n? 22F190", "a 7A0 7A8\n1A80", "a 8110F1 sola\n? 1800FF00 1801FF00 1802FF00 1803FF00", "a 6B5 sola\n? 2180 21FE 17FF00 2187 218701", "a 6A8 688 sola\nrango 2180 21FF", "a 6AD 68D\n? 2180", "a motor\n03", "repetir 5 0,5 010C 010D", "escuchar", "escuchar 500 5 412 4D2", "# nada\n? 03\n\n   # otro", "decir hola", "listo Prendé las luces", "nota borrar 04", "km 87.420", "km 87420", "linea ford2\na 720 728\n22F190", "direcciones", "DIRECCIONES", "Línea ford2\na 720\n22DD01", "voltaje", "app", "terminar si no se oye", "cada 22F190 1902FF", "cada rango 22F180 22F19F", "cada ? 22F187", "esperar 2.5", "\uFEFF? 03", "```\n? 03\n```\nfin" })
            { var r = GuionPuente.Leer(x); Ver(r.Mal.Count == 0 && r.Ordenes.Count > 0, "se frenó «" + x.Replace("\n", " / ") + "»: " + string.Join(" ", r.Mal.ToArray())); }
        }

        // Miles de pedidos armados al azar, corridos de verdad contra autos virtuales: por el cable solo puede salir lectura
        static void AlAzar(int semilla, int cuantos)
        {
            var z = new Random(semilla); string[] palabras = { "?", "a", "a", "sola", "sola", "6B5", "6AD", "6A8", "17FF00", "2180", "8110F1", "7B0:85", "7C3:F1", "paso", "pedir", "puerta", "rango", "repetir", "escuchar", "linea", "voltaje", "direcciones", "cada", "cada", "todas", "motor", "ford2", "km", "nota", "fin", "app", "esperar", "#", "04", "14FFFFFF", "2E", "31", "1003", "22F190", "22F1FF", "22F180", "22F18F", "2100", "2107", "1A80", "1A87", "1902FF", "0100", "010C", "0105", "03", "07", "0A", "0902", "7E0", "7E8", "7DF", "7E1", "7E9", "720", "728", "18DA10F1", "18DAF110", "6F1:60", "660:F1", "8110F1", "10", "500", "50", "0", "1", "2", "0.01", "412", "ATZ", "ATPP0CSV00", "STP53", "87420", "," , ";04", "|" };
            string[] autos = { "c3", "palio", "fiesta", "sano", "bmw", "cruze" }; string[] fam = { "psa", "fiat", "ford", "vw", "bmw", "gm" };
            int corridos = 0; PruebaEscucha.Espia e = null; Obd o = null; int cual = 0;
            for (int i = 0; i < cuantos; i++)
            {
                if (i % 60 == 0) { if (e != null) { string r = LoRaro(e.Mandado); Ver(r.Length == 0, "al azar (" + semilla + ") se mandó " + r); } cual = z.Next(autos.Length); var a = AutoVirtual.Crear(autos[cual]); a.Quieto = true; o = Conectar(a, out e); }
                var sb = new StringBuilder(); int n = 1 + z.Next(4);
                for (int k = 0; k < n; k++) { int m = 1 + z.Next(5); for (int j = 0; j < m; j++) sb.Append(palabras[z.Next(palabras.Length)]).Append(z.Next(12) == 0 ? "" : " "); sb.Append('\n'); }
                var g = GuionPuente.Leer(sb.ToString()); if (g.Mal.Count > 0 || g.Ordenes.Exists(delegate(OrdenPuente x) { return x.Tipo == "listo" || x.Tipo == "preguntar" || x.Tipo == "probar" || x.Tipo == "comparar" || (x.Tipo == "escuchar" && x.Ids.Count == 0) || (x.Tipo == "esperar" && x.Segundos > 1) || (x.Tipo == "repetir" && x.Veces * x.Segundos > 2); }) || g.Pedidos > 300) continue;
                var c = new CorredorPuente(o) { Familia = fam[cual] }; string corte = c.Correr(g); corridos++;
                Ver(corte.Length == 0, "al azar se cortó: " + corte + " con «" + sb.ToString().Replace("\n", " / ") + "»");
            }
            string u = LoRaro(e.Mandado); Ver(u.Length == 0, "al azar (" + semilla + ") se mandó " + u);
            Ver(corridos > cuantos / 100, "al azar se corrieron muy pocos: " + corridos);
        }

        // Lo que contesta, en autos que hablan de cuatro formas distintas
        static void Contesta()
        {
            string corte; var l = Correr("sano", "vw", "km 87420\n? 0100 010C 0105 03 0902\ndirecciones\na motor\nvoltaje\nnota hola", out corte);
            Ver(corte.Length == 0, "sano: " + corte); Ver(Con(l, "? | 010C | si | 7E8 | 410C").Length > 0 && Con(l, "Vueltas del motor").Length > 0, "sano: las vueltas"); Ver(Con(l, "0000000»").Length > 0, "sano: el chasis tapado: " + Con(l, "0902")); Ver(Con(l, "N | hola").Length > 0, "sano: la nota");
            // Una computadora larga (números largos), una de BMW y una de la línea vieja
            foreach (var x in new[] { "bmw|bmw|a 6F1:60 660:F1", "cruze|gm|a 7E2 7EA", "palio|fiat|a 8110F1 10", "fiesta|ford|a 720 728" })
            {
                var p = x.Split('|'); l = Correr(p[0], p[1], p[2] + "\n? 22F190 1902FF\nrango 22F180 22F19F\nrango 2100 210F\na motor\n? 010C", out corte);
                Ver(corte.Length == 0, p[0] + ": " + corte); Ver(Con(l, "? | 010C | si").Length > 0, p[0] + ": el motor después de hablarle a otra"); Ver(Con(l, "R | 22F180-22F19F").Length > 0 || Con(l, "X | ").Length > 0, p[0] + ": el resumen del rango");
            }
            // El que no tiene una computadora: a la cuarta se deja de insistir
            l = Correr("c3", "psa", "a 6B3 693\nrango 220000 2200FF", out corte); Ver(Con(l, "se preguntaron 4 ").Length > 0 && Con(l, "no contesta").Length > 0, "una computadora que no está: " + Con(l, "R | "));
            // Un adaptador trucho
            var t = AutoVirtual.Crear("sano"); t.Quieto = true; t.Clon = true; PruebaEscucha.Espia e; var o = Conectar(t, out e); CorredorPuente c; l = Correr(o, "vw", "a 714 77E\n? 22F190\na motor\n? 010C\ndirecciones", out corte, out c);
            Ver(corte.Length == 0 && Con(l, "no puede").Length > 0 && Con(l, "? | 010C | si").Length > 0, "con un adaptador trucho: " + corte);
        }

        // A qué números se les habla. Hasta la 0.40 había una búsqueda que los llamaba a todos: entre esos hay algunos que los autos usan para avisar una falla o para calibrar el volante
        static List<string> Numeros(PruebaEscucha.Espia e) { var r = new List<string>(); foreach (var m in e.Mandado) { string x = m.Replace(" ", "").ToUpperInvariant(); if (x.StartsWith("ATSH", StringComparison.Ordinal) && x.Length == 7 && !r.Contains(x.Substring(4))) r.Add(x.Substring(4)); } return r; }
        static bool EsDe(string familia, string pide) { foreach (var d in ModulosDb.De(familia)) if (d.Pide.Split(':')[0] == pide) return true; return false; }
        static void Buscar()
        {
            string corte; CorredorPuente c; PruebaEscucha.Espia e;
            // Con las tablas: ninguna computadora de ninguna marca puede estar en un número que esa marca usa para otra cosa
            foreach (var d in ModulosDb.Todas) Ver(NoTocar.Para(d.Familia, d.Pide).Length == 0, "está en la tabla y no se le puede hablar: " + d.Familia + " " + d.Tipo + " " + d.Pide);
            foreach (var k in ModulosDb.Kms) Ver(NoTocar.Para(k.Familia, k.Pide).Length == 0, "km en un número que no se toca: " + k.Familia + " " + k.Pide);
            foreach (var x in new[] { "psa 76D", "psa 768", "psa 775", "psa 7C0", "psa 7E2", "hyundai 7C0", "vw 7C0", "vw 7C2", "gm 780", " 7C0", " 76D", " 78A" }) { var p = x.Split(' '); Ver(NoTocar.PorQue(p[0], p[1]).Length > 0, "se le podría hablar a " + x); }
            foreach (var x in new[] { "toyota 7C0", "subaru 7C0", "toyota 780", "hyundai 770", "psa 6AD", "psa 752", "psa 7E0", "vw 712", "gm 7E2", " 7E0", " 7E7", "psa 18DA10F1", "fiat 7B0:85", "bmw 6F1:60" }) { var p = x.Split(' '); Ver(NoTocar.PorQue(p[0], p[1]).Length == 0, "no se le podría hablar a " + x); }
            // Una que está en un número de esos, aunque conteste: no se la llama ni pidiéndolo. Y al que se oye en la red tampoco
            var a = AutoVirtual.Crear("c3"); a.Quieto = true; var m = a.Modulo("76D", "66D", "935SLYFZ0G7654321"); m.Datos["22F187"] = Encoding.ASCII.GetBytes("9812345680"); a.Modulo("6B3", "693", "").Datos["22F190"] = new byte[17]; a.Modulo("70A", "712", "").Datos["22F190"] = new byte[17];
            a.Manda("500", "6B3", 200, 1, 2, 3); var o = Conectar(a, out e);
            var l = Correr(o, "psa", "km 87420\ndirecciones\na 76D 66D\n? 22F187 22F190\nrango 22D300 22D30F\na 7C0 7C8\n? 22F190\na 6B3 693\n? 22F190\na 70A 712\n? 22F190\na motor\n? 010C", out corte, out c);
            Ver(corte.Length == 0 && Con(l, "? | 010C | si").Length > 0, "buscar: " + corte); string r = LoRaro(e.Mandado); Ver(r.Length == 0, "buscar: se mandó " + r); Ver(!o.AdaptadorSucio, "buscar: el adaptador no quedó como estaba");
            foreach (var x in new[] { "76D", "7C0", "6B3", "70A", "7E2", "744", "75F" }) Ver(!Numeros(e).Contains(x), "buscar: llamó al " + x);
            foreach (var x in new[] { "X | 76D | ese número lo usa el auto para avisar fallas", "X | 7C0 | ese número lo usa el auto para calibrar", "X | 6B3 | ese número lo usa el auto para hablar solo", "X | 70A | no está en la lista de esta marca", "D | 7E2 | 7EA | no se le preguntó", "D | 75F | 65F | no se le preguntó", "D | 6AD | 68D | está" }) Ver(Con(l, x).Length > 0, "buscar: falta «" + x + "»: " + string.Join(" / ", l.ToArray()));
            int oyo = e.Mandado.FindIndex(delegate(string x) { return x == "STMA" || x == "STM" || x == "ATMA"; }), hablo = e.Mandado.IndexOf("ATSH6AD"); Ver(oyo >= 0 && hablo > oyo, "buscar: preguntó antes de escuchar");
            foreach (var x in l) Ver(!x.Contains("7654321") && !x.Contains("37363534333231"), "se vio el chasis: " + x);
            // En cada marca, con las preguntas preparadas de siempre: a ningún número de los que no se tocan
            var guiones = new List<string> { "direcciones\ncada 22F190", "a 7C0 7C8\n? 22F190\na 76D 775\n? 22F190\na 780 788\n? 22F190\na 7E2\n? 22F190\ndirecciones" };
            foreach (var f in new[] { "psa", "hyundai", "vw", "gm", "toyota", "ford", "renault", "nissan", "fiat", "mazda", "" })
            {
                a = AutoVirtual.Crear("fiesta"); a.Modulos.Clear(); a.Quieto = true; a.Ecus[0].Pids[0x0C] = new byte[] { 0, 0 }; o = Conectar(a, out e); foreach (var g in guiones) { Correr(o, f, g, out corte, out c); Ver(corte.Length == 0, "buscar en " + f + ": " + corte); }
                foreach (var n in Numeros(e)) Ver(NoTocar.Para(f, n).Length == 0 && (n == "7DF" || (n.StartsWith("7E", StringComparison.Ordinal) && n[2] < '8') || EsDe(f, n)), "buscar en «" + f + "»: llamó al " + n);
                Ver(f.Length == 0 || Numeros(e).Count > 3, "buscar en " + f + ": no llamó a ninguna");
            }
            // Una que, a lo que no tiene, no le contesta nada: el rango igual llega al final
            a = AutoVirtual.Crear("c3"); a.Quieto = true; var muda = a.Modulo("6B3", "693", "935SLYFZ0G7654321"); muda.Datos["2220F0"] = new byte[] { 1, 2, 3 }; muda.Callada = true; PruebaEscucha.Espia e2; var o2 = Conectar(a, out e2); var l2 = Correr(o2, "psa", "a 6B3 693\n? 22F190\nrango 222000 2220FF\ndirecciones\na 6B3 693\nrango 222000 2220FF", out corte, out c);
            Ver(l2.FindAll(delegate(string x) { return x.StartsWith("? | 2220F0 | si", StringComparison.Ordinal); }).Count >= 1, "una computadora que se calla cuando no tiene el dato: " + Con(l2, "R | "));
        }

        // El auto en marcha, moviéndose, con la batería baja, y el airbag
        static void Seguros()
        {
            string corte; CorredorPuente c; PruebaEscucha.Espia e; var a = AutoVirtual.Crear("sano"); a.Quieto = true; a.Ecus[0].Pids[0x0D] = new byte[] { 40 }; var o = Conectar(a, out e); int n = e.Mandado.Count;
            Correr(o, "vw", "a 714 77E\n? 22F190", out corte, out c); Ver(corte.Contains("se está moviendo") && !e.Mandado.Contains("ATSH714"), "con el auto andando: " + corte);
            // El motor prendido: al airbag no
            a = AutoVirtual.Crear("sano"); a.Quieto = true; a.Ecus[0].Pids[0x0C] = new byte[] { 0x0B, 0xB8 }; o = Conectar(a, out e); var l = Correr(o, "vw", "a 715 77F\n? 22F190\na 714 77E\n? 22F190\ndirecciones", out corte, out c);
            Ver(corte.Length == 0 && Con(l, "X | 715").Length > 0 && !e.Mandado.Contains("ATSH715"), "el airbag con el motor en marcha"); Ver(e.Mandado.Contains("ATSH714"), "el tablero con el motor en marcha");
            a.Ecus[0].Pids[0x0C] = new byte[] { 0, 0 }; a.Voltaje = "12.4V"; e.Mandado.Clear(); l = Correr(o, "vw", "a 715 77F\nrango 220000 220010\n? 222203\nrepetir 2 0 22F190\n? 22F190 1902FF", out corte, out c);
            Ver(l.FindAll(delegate(string x) { return x.StartsWith("X | 715", StringComparison.Ordinal); }).Count == 3 && !e.Mandado.Contains("222203") && !e.Mandado.Contains("220000") && e.Mandado.Contains("1902FF"), "lo que se le puede preguntar al airbag: " + corte);
            // La batería baja
            a.Voltaje = "11.5V"; Correr(o, "vw", "? 010C", out corte, out c); Ver(corte.Contains("batería está baja"), "con la batería baja: " + corte);
            a.Voltaje = "11.9V"; l = Correr(o, "vw", "? 010C", out corte, out c); Ver(corte.Length == 0 && Con(l, "floja").Length > 0, "con la batería floja: " + corte);
            // La persona lo corta en el medio de un rango
            a.Voltaje = "12.6V"; int van = 0; c = new CorredorPuente(o) { Familia = "vw", Cortar = delegate { return ++van > 40; } }; corte = c.Correr(GuionPuente.Leer("a 714 77E\nrango 220000 2203FF")); Ver(corte.Contains("cortó la persona") && c.Estado.Hechas < 60 && !o.AdaptadorSucio, "al cortar: " + corte + " " + c.Estado.Hechas);
        }

        // El Palio: el motor contesta si se empieza la charla con él, llamar a una que no está no traba nada, y al tablero y la carrocería se les pregunta por la red de 50
        static void Fiat()
        {
            string corte; CorredorPuente c; PruebaEscucha.Espia e; var a = AutoVirtual.Crear("palio-km"); var o = Conectar(a, out e);
            var l = Correr(o, "fiat", "km 156635\na 8110F1\n? 2103\na 8110F1 sola\n? 2103 1A80\na motor\n? 010C\na 8111F1 11\n? 1A80\na motor\n? 010C\na 7B0:85\n? 2121 1A80\na 7B0:04\n? 2123 22F190 1800FF00\na 7B0:33 7D3:F1\n? 1A80\na motor\n? 010C", out corte, out c);
            Ver(corte.Length == 0, "Palio: " + corte); Ver(Con(l, "? | 2103 | nada").Length > 0 && Con(l, "? | 2103 | si").Length > 0, "Palio: el motor contesta solo si la charla empieza con él: " + Con(l, "? | 2103"));
            Ver(l.FindAll(delegate(string x) { return x.StartsWith("? | 010C | si", StringComparison.Ordinal); }).Count == 3, "Palio: el motor después de cada cosa"); Ver(Con(l, "? | 2121 | si | 7C3").Contains("PUEDEN SER LOS KM: 156635"), "Palio: los km del tablero por la red de 50: " + Con(l, "? | 2121"));
            Ver(Con(l, "? | 1A80 | si | 7C3").Contains("«51959000»"), "Palio: lo largo del tablero, que numera los pedazos desde el 0: " + Con(l, "? | 1A80 | si | 7C3")); Ver(Con(l, "? | 1800FF00 | si").Contains("| 58021501609123") && Con(l, "? | 1800FF00 | si").EndsWith("| P1501 (60) B1123 (20)", StringComparison.Ordinal), "Palio: las fallas de la carrocería: " + Con(l, "1800FF00"));
            Ver(Con(l, "? | 2123 | si | 7C0").Length > 0 && Con(l, "se oye la red de 50").Length > 0, "Palio: la carrocería"); string r = LoRaro(e.Mandado); Ver(r.Length == 0, "Palio: se mandó " + r); Ver(!o.AdaptadorSucio && o.Elm.Protocolo == 5, "Palio: el adaptador no quedó como estaba");
            int oyo = e.Mandado.IndexOf("STM"), hablo = e.Mandado.IndexOf("STP33"); Ver(oyo >= 0 && hablo > oyo, "Palio: habló por la red de 50 antes de oírla");
            a.Modulo("7B0:1A", "7DA:F1", "").Datos["1A80"] = new byte[] { 1, 2, 3 };
            l = Correr(o, "fiat", "direcciones\ncada 1A80\na 7B0:1A 7DA:F1\nrango 2100 2105", out corte, out c);
            foreach (var x in new[] { "D | 8110F1 | 10 | está", "D | 8128F1 | 28 | no contesta", "D | 7B0:85 | 7C3:F1 | está | Tablero", "X | 7B0:1A" }) Ver(Con(l, x).Length > 0, "Palio, buscar: falta «" + x + "»");
            Ver(corte.Length == 0 && LoRaro(e.Mandado).Length == 0, "Palio, buscar: " + corte + " " + LoRaro(e.Mandado));
            // Contestan solas: no se les pide abrir la charla
            var tab = a.Modulos.Find(delegate(ModuloVirtual x) { return x.Pide == "7B0:85"; }); var car = a.Modulos.Find(delegate(ModuloVirtual x) { return x.Pide == "7B0:04"; });
            l = Correr(o, "fiat", "a 7B0:85 7C3:F1 sola\n? 2121\na 7B0:04 sola\n? 1A80\ndirecciones", out corte, out c); Ver(corte.Length == 0 && tab.Aperturas == 0 && car.Aperturas == 0 && Con(l, "contestó sin abrirle la charla").Length > 0, "Palio: les pidió abrir la charla sin hacer falta: " + corte + " " + tab.Aperturas + car.Aperturas);
            // No contestan: ahí sí, una vez a cada una. Sin «sola», no se pide
            e.Mandado.Clear(); tab.Cerrada = car.Cerrada = true; l = Correr(o, "fiat", "a 7B0:85 7C3:F1\n? 2121 1A80", out corte, out c); Ver(tab.Aperturas == 0 && Con(l, "? | 2121 | nada").Length > 0, "Palio: abrió la charla sin que se lo pidieran");
            l = Correr(o, "fiat", "km 156635\na 7B0:85 7C3:F1 sola\n? 2121 1A80\na 7B0:04 7C0:F1 sola\n? 2123\na motor\n? 010C", out corte, out c);
            Ver(corte.Length == 0 && tab.Aperturas == 1 && car.Aperturas == 1 && Con(l, "la abrió: 50 81").Length > 0 && Con(l, "? | 2121 | si | 7C3").Contains("PUEDEN SER LOS KM: 156635") && Con(l, "? | 2123 | si | 7C0").Length > 0 && Con(l, "? | 010C | si").Length > 0, "Palio: abrir la charla: " + corte + " " + tab.Aperturas + car.Aperturas + " " + string.Join(" / ", l.ToArray()));
            tab.Cerrada = car.Cerrada = true; l = Correr(o, "fiat", "direcciones\ncada 1A80", out corte, out c); Ver(corte.Length == 0 && tab.Aperturas == 2 && car.Aperturas == 2 && Con(l, "D | 7B0:85 | 7C3:F1 | está").Length > 0 && Con(l, "? | 1A80 | si | 7C0").Length > 0, "Palio: buscar a las que piden abrir la charla: " + corte + " " + tab.Aperturas + car.Aperturas);
            tab.Cerrada = tab.SeNiega = true; l = Correr(o, "fiat", "a 7B0:85 sola\n? 2121", out corte, out c); Ver(corte.Length == 0 && Con(l, "y dijo que no").Length > 0, "Palio: el que se niega: " + string.Join(" / ", l.ToArray()));
            string raro = LoRaro(e.Mandado); Ver(raro.Length == 0, "Palio, abrir la charla: se mandó " + raro); Ver(!o.AdaptadorSucio && o.Elm.Protocolo == 5, "Palio, abrir la charla: el adaptador no quedó como estaba"); tab.SeNiega = tab.Cerrada = false;
            foreach (var x in new[] { "a 7B0:1A 7DA:F1 sola\n? 1A80", "a 7B0:85 sola\n? 1081", "a 7B0:85\n1081", "a 7B0:85\nrango 1080 1082", "a 7E0 sola\n? 1A80" }) Ver(GuionPuente.Leer(x).Mal.Count > 0, "Palio: dejó pasar " + x);
            // Con el motor en marcha no se le pide nada, aunque no conteste
            tab.Cerrada = true; int iba = tab.Aperturas; a.Ecus[0].Pids[0x0C] = new byte[] { 0x0F, 0xA0 }; Correr(o, "fiat", "a 7B0:85 sola\n? 2121\ndirecciones", out corte, out c); Ver(tab.Aperturas == iba, "Palio en marcha: pidió abrir la charla"); a.Ecus[0].Pids[0x0C] = new byte[] { 0, 0 }; tab.Cerrada = false;
            // Lo de las llaves no se le pregunta a la carrocería, ni suelto ni adentro de un rango. Al tablero, sí
            e.Mandado.Clear(); l = Correr(o, "fiat", "a 7B0:04\n? 21A3 2123\nrango 21A0 21A8\na motor\n? 010C", out corte, out c);
            Ver(corte.Length == 0 && !e.Mandado.Exists(delegate(string x) { return x.Contains("21A3") || x.Contains("21A4"); }) && e.Mandado.Exists(delegate(string x) { return x.Contains("21A5"); }), "Palio: preguntó por las llaves: " + corte);
            Ver(Con(l, "? | 21A3 | no se pregunta").Length > 0 && Con(l, "R | 21A0-21A8 | se preguntaron 7").Length > 0, "Palio: no dice que las llaves no se preguntan: " + Con(l, "21A0-21A8"));
            // Con el motor en marcha, o si la red de 50 no se oye, no se le pregunta
            a.Ecus[0].Pids[0x0C] = new byte[] { 0x0F, 0xA0 }; e.Mandado.Clear(); l = Correr(o, "fiat", "a 7B0:85\n? 2121\ndirecciones", out corte, out c); Ver(Con(l, "X | 7B0:85").Length > 0 && !e.Mandado.Contains("STP33"), "Palio en marcha: preguntó por la red de 50");
            a.Ecus[0].Pids[0x0C] = new byte[] { 0, 0 }; a.Red.Clear(); l = Correr(o, "fiat", "a 7B0:85\n? 2121", out corte, out c); Ver(Con(l, "no se oyó").Length > 0 && !e.Mandado.Contains("STP33"), "Palio sin la red de 50: igual preguntó");
            Correr(Conectar(AutoVirtual.Crear("viejo"), out e), "vw", "a 7B0:85\n? 2121", out corte, out c); Ver(!e.Mandado.Contains("STP33") && !e.Mandado.Contains("ATPB810A"), "la red de 50 en uno que no es Fiat");
            // Con los comandos comunes, para el que no tiene el chip STN
            a = AutoVirtual.Crear("palio-km"); a.Stn = false; o = Conectar(a, out e); l = Correr(o, "fiat", "a 7B0:85\n? 2121", out corte, out c); Ver(Con(l, "? | 2121 | si").Length > 0 && e.Mandado.Contains("ATPB810A") && LoRaro(e.Mandado).Length == 0, "Palio con un adaptador común: " + corte + " " + Con(l, "2121") + LoRaro(e.Mandado));
        }

        // Peugeot y Citroën hasta cerca de 2017: el motor, los frenos y la dirección hablan otro idioma, y contestan después de saludarlos. Solo con el motor apagado
        static void Peugeot()
        {
            string corte; CorredorPuente c; PruebaEscucha.Espia e; var a = AutoVirtual.Crear("c3"); var o = Conectar(a, out e); Func<string, ModuloVirtual> mod = delegate(string p) { return a.Modulos.Find(delegate(ModuloVirtual x) { return x.Pide == p; }); };
            mod("6A8").Datos["21CF"] = Elm.Hex("0100000014121500000A01FF"); mod("6AD").Errores.Add("C1321-28"); mod("6AD").Datos["218701"] = new byte[] { 1, 0x53, 0x21, 0, 0, 0, 1, 0, 0x9C, 0x40 };
            var l = Correr(o, "psa", "a 6B5 695\n? 2180\na 6B5 sola\n? 2180 21FE 17FF00 22F190 2199\na 6AD sola\n? 17FF00 218701\na 6A8 688 sola\n? 21CF\nrango 2180 2187\na motor\n? 010C", out corte, out c);
            Ver(corte.Length == 0, "Peugeot: " + corte); Ver(Con(l, "? | 2180 | nada").Length > 0, "Peugeot: sin saludarla no contesta: " + Con(l, "? | 2180"));
            foreach (var x in new[] { "saludó: C1 D0 8F", "número de pieza 9684586480", "programa 9822447880", "? | 17FF00 | si | 695 | 5700 | sin fallas", "? | 22F190 | no 11", "? | 2199 | no 12", "C1321 (28)", "apareció la falla C1321", "la última vez que la programaron", "R | 2180-2187", "? | 010C | si" }) Ver(Con(l, x).Length > 0, "Peugeot: falta «" + x + "»: " + string.Join(" / ", l.ToArray()));
            string r = LoRaro(e.Mandado); Ver(r.Length == 0, "Peugeot: se mandó " + r); Ver(!o.AdaptadorSucio, "Peugeot: el adaptador no quedó como estaba");
            foreach (var x in new[] { "6A8", "6AD", "6B5" }) Ver(mod(x).Saludos >= 1 && mod(x).Chaus == mod(x).Saludos && !mod(x).Hablando, "Peugeot: " + x + " quedó con la charla abierta: " + mod(x).Saludos + " y " + mod(x).Chaus);
            // Pasan más de 5 segundos: se la saluda de nuevo sola
            l = Correr(o, "psa", "a 6B5 sola\n? 2180\nesperar 5.6\n? 21FE", out corte, out c); Ver(Con(l, "? | 21FE | si").Length > 0, "Peugeot: después de un silencio: " + Con(l, "21FE"));
            l = Correr(o, "psa", "direcciones\ncada 17FF00", out corte, out c);
            foreach (var x in new[] { "D | 6A8 | 688 | está", "D | 6AD | 68D | está", "D | 6B5 | 695 | está", "D | 6A9 | 689 | no contesta", "D | 752 | 652 | no contesta", "contesta después de saludarla: «a 6B5 sola»" }) Ver(Con(l, x).Length > 0, "Peugeot, buscar: falta «" + x + "»");
            Ver(l.FindAll(delegate(string x) { return x.StartsWith("? | 17FF00 | si", StringComparison.Ordinal); }).Count == 3 && LoRaro(e.Mandado).Length == 0, "Peugeot: las fallas de cada una");
            // La revisión y la lectura completa
            e.Mandado.Clear(); var rv = o.Revisar(null, "", ""); var f = rv.Modulos.Find(delegate(ModuloLeido x) { return x.Tipo == "frenos"; }); var d = rv.Modulos.Find(delegate(ModuloLeido x) { return x.Tipo == "direccion"; }); var b = rv.Modulos.Find(delegate(ModuloLeido x) { return x.Tipo == "carroceria"; });
            Ver(f != null && f.Kwp && f.Estado == "ok" && f.Errores.Count == 1 && f.Errores[0].Codigo == "C1321" && f.Errores[0].Cuando == "Quedó guardado", "Peugeot, revisión: los frenos: " + (f == null ? "no están" : f.Estado + " " + f.Detalle)); Ver(d != null && d.Estado == "ok" && d.Detalle == "Sin fallas", "Peugeot, revisión: la dirección");
            Ver(b != null && b.Estado == "nocontesta" && b.Detalle.Contains("otros contactos"), "Peugeot, revisión: la carrocería: " + (b == null ? "" : b.Detalle)); Ver(LoRaro(e.Mandado).Length == 0 && !e.Mandado.Contains("ATSH744") && !o.AdaptadorSucio, "Peugeot, revisión: se mandó " + LoRaro(e.Mandado));
            var lc = o.LeerCompleta("Citroën", 0, null, null, null); foreach (var x in new[] { "Frenos (ABS)|Tiene 1 falla", "Dirección|Sin fallas", "Lo que guarda la computadora del motor|Tiene 1 falla" }) { var p = x.Split('|'); var pa = lc.Partes.Find(delegate(ParteLeida y) { return y.Nombre == p[0]; }); Ver(pa != null && pa.Detalle.Contains(p[1]), "Peugeot, lectura completa: " + x + ": " + (pa == null ? "no está" : pa.Estado + " " + pa.Detalle)); }
            Ver(e.Mandado.Contains("218701") && e.Mandado.Contains("21CF"), "Peugeot, lectura completa: los km de cada error"); foreach (var x in a.Modulos) Ver(!x.Hablando, "Peugeot, lectura completa: " + x.Pide + " quedó con la charla abierta");
            // Con el motor en marcha no se saluda a nadie, y se dice por qué. A los de otra marca, tampoco
            a.Ecus[0].Pids[0x0C] = new byte[] { 0x0F, 0xA0 }; e.Mandado.Clear(); l = Correr(o, "psa", "a 6B5 sola\n? 2180\ndirecciones", out corte, out c); rv = o.Revisar(null, "", ""); o.LeerCompleta("Citroën", 0, null, null, null); f = rv.Modulos.Find(delegate(ModuloLeido x) { return x.Tipo == "frenos"; });
            Ver(Con(l, "solo con el motor apagado").Length > 0 && !e.Mandado.Contains("81"), "Peugeot en marcha: saludó"); Ver(f != null && f.FaltoSaludo && f.Detalle.Contains("motor apagado") && rv.ModulosPorque.Contains("motor apagado"), "Peugeot en marcha: el motivo: " + rv.ModulosPorque);
            l = Correr("sano", "vw", "a 6B5 sola\n? 2180", out corte); Ver(Con(l, "X | 6B5 | no está en la lista de esta marca").Length > 0, "el saludo en uno que no es de esos: " + string.Join(" / ", l.ToArray()));
            // Prenden el motor en el medio: se frena, sin saludarla de nuevo
            a = AutoVirtual.Crear("c3"); o = Conectar(a, out e); int van = 0; var c2 = new CorredorPuente(o) { Familia = "psa", Cortar = delegate { if (++van == 30) a.Ecus[0].Pids[0x0C] = new byte[] { 0x0F, 0xA0 }; return false; } }; corte = c2.Correr(GuionPuente.Leer("a 6B5 sola\nrepetir 40 0.5 2180")); Ver(corte.Contains("Se prendió el motor") && !o.AdaptadorSucio, "Peugeot: prenden el motor en el medio: " + corte);
        }

        // Se gira la llave de más y se corta el contacto: espera, avisa y sigue cuando vuelve
        static void Contacto()
        {
            foreach (var id in new[] { "palio", "c3" })
            {
                PruebaEscucha.Espia e; var a = AutoVirtual.Crear(id); a.Quieto = true; var o = Conectar(a, out e); var l = new List<string>(); var c = new CorredorPuente(o) { Familia = id == "c3" ? "psa" : "fiat", Escribir = delegate(string s) { l.Add(s); } }; string corte = "?";
                a.Ecus[0].Pids[0x0C] = new byte[] { 0x0F, 0xA0 }; bool pidio = false;
                var h = new Thread(delegate() { corte = c.Correr(GuionPuente.Leer("? 010C\npedir apagar\n? 0105\npedir marcha\n? 010C")); }); h.Start();
                for (int i = 0; i < 200 && c.Estado.Pide.Length == 0; i++) Thread.Sleep(50); Ver(c.Estado.Dibujo == "apagar" && c.Estado.Sola, id + ": pedir que apague: " + c.Estado.Dibujo);
                a.SinContacto = true; a.Ecus[0].Pids[0x0C] = new byte[] { 0, 0 }; for (int i = 0; i < 300 && !pidio; i++) { Thread.Sleep(50); pidio = c.Estado.Pide.Contains("Se cortó también el contacto"); } Ver(pidio && c.Estado.Dibujo == "contacto", id + ": no se dio cuenta de que se cortó el contacto: " + c.Estado.Pide);
                a.SinContacto = false; for (int i = 0; i < 400 && c.Estado.Dibujo != "marcha"; i++) Thread.Sleep(50); a.Ecus[0].Pids[0x0C] = new byte[] { 0x0F, 0xA0 }; h.Join(40000);
                Ver(corte.Length == 0 && Con(l, "la app lo vio sola: contacto puesto").Length > 0 && Con(l, "la app lo vio sola: motor en marcha").Length > 0 && Con(l, "? | 0105 | si").Length > 0, id + ": al cortarse el contacto: " + corte + " " + string.Join(" / ", l.ToArray()));
                // En el medio de las preguntas
                l.Clear(); corte = "?"; a.SinContacto = true; h = new Thread(delegate() { corte = c.Correr(GuionPuente.Leer("? 0105")); }); h.Start(); for (int i = 0; i < 400 && !c.Estado.Pide.Contains("contacto"); i++) Thread.Sleep(50); bool espero = c.Estado.Pide.Length > 0; a.SinContacto = false; h.Join(40000);
                Ver(espero && corte.Length == 0 && Con(l, "se cortó el contacto y volvió").Length > 0 && Con(l, "? | 0105 | si").Length > 0, id + ": sin contacto al empezar: " + corte + " " + string.Join(" / ", l.ToArray()));
            }
        }

        // «probar»: antes, mientras y después. Y las preguntas a la persona
        static void ConLaPersona()
        {
            foreach (var x in new[] { "palio|fiat|freno|brake_pedal_switch|180", "palio|fiat|puerta|driver_door|380", "c3|psa|freno|brake_pedal_switch|412" })
            {
                var p = x.Split('|'); PruebaEscucha.Espia e; var a = AutoVirtual.Crear(p[0]); a.Quieto = true; var o = Conectar(a, out e); var l = new List<string>(); var c = new CorredorPuente(o) { Familia = p[1], Escribir = delegate(string s) { l.Add(s); } }; string corte = "?";
                var h = new Thread(delegate() { corte = c.Correr(GuionPuente.Leer("paso 2 de 5 Probar " + p[2] + "\nprobar " + p[2] + "\npreguntar ¿Se prendió algo? | Sí | No\n? 010C")); }); h.Start();
                foreach (var ac in new[] { p[2], "" }) { for (int i = 0; i < 600 && c.Estado.Pide.Length == 0; i++) Thread.Sleep(50); Ver(c.Estado.Dibujo == p[2] && c.Estado.Soltar == (ac.Length == 0) && c.Estado.Paso == 2 && c.Estado.De == 5, x + ": el paso " + c.Estado.Dibujo + " " + c.Estado.Soltar); a.Accion = ac; c.Estado.Listo(); Thread.Sleep(150); }
                for (int i = 0; i < 600 && c.Estado.Opciones.Length == 0; i++) Thread.Sleep(50); Ver(string.Join(",", c.Estado.Opciones) == "Sí,No", x + ": las respuestas para elegir"); c.Estado.Contestar("No"); h.Join(40000);
                Ver(corte.Length == 0 && Con(l, "C | ").Contains("confirmado") && Con(l, "B | " + p[2] + " | " + p[4] + " | ").Length > 0 && Con(l, "contestó: No").Length > 0 && LoRaro(e.Mandado).Length == 0, x + ": " + corte + " " + string.Join(" / ", l.ToArray()));
                Ver(l.FindAll(delegate(string y) { return y.StartsWith("B | ", StringComparison.Ordinal); }).Count <= 3, x + ": demasiados cambios");
            }
            // «comparar»: un mensaje con las vueltas, otro con la temperatura y otros que se mueven por su cuenta. Encuentra los dos primeros y nada más
            {
                PruebaEscucha.Espia e; var a = AutoVirtual.Crear("c3"); a.Quieto = true; a.Red.Clear(); var pi = a.Ecus[0].Pids; int paso = 0; var o = Conectar(a, out e); var l = new List<string>();
                a.Manda("500", "3A1", 100, delegate(string x, int n) { return new byte[] { 0x55, pi[0x0C][0], pi[0x0C][1], (byte)(n * 37) }; }).Manda("500", "3A2", 200, delegate(string x, int n) { return new byte[] { (byte)(pi[0x05][0] + 10), 7 }; }).Manda("500", "3A3", 100, delegate(string x, int n) { return new byte[] { (byte)(paso * 71 % 256), (byte)(n * 11), 9 }; });
                var c = new CorredorPuente(o) { Familia = "psa", Escribir = delegate(string s) { l.Add(s); } }; c.Avisar = delegate(string s, int n) { if (!s.StartsWith("Comparando", StringComparison.Ordinal)) return; paso++; int v = (800 + paso * 733 % 2400) * 4; pi[0x0C] = new[] { (byte)(v >> 8), (byte)v }; pi[0x05] = new[] { (byte)(90 + paso * 3 % 17) }; };
                string corte = c.Correr(GuionPuente.Leer("comparar 8\n? 010C")), junto = string.Join(" / ", l.FindAll(delegate(string s) { return s.StartsWith("M | ", StringComparison.Ordinal); }).ToArray());
                Ver(corte.Length == 0 && junto.Contains("M | 3A1 | bytes 2 y 3 | Vueltas del motor (RPM) | ×0.25 ") && junto.Contains("M | 3A2 | byte 1 | Temperatura del refrigerante | ×1 −50") && junto.Split('/').Length == 2 && LoRaro(e.Mandado).Length == 0, "comparar: " + corte + " " + junto);
            }
            foreach (var x in new[] { "Al aire libre, en punto muerto y con freno de mano puesto: arrancá el motor, dejalo regulando y tocá Listo|marcha", "Cerrá la puerta, prendé las luces bajas y tocá Listo|bajas", "Dejá las bajas, prendé las altas y tocá Listo|altas", "Apagá todas las luces, poné el giro izquierdo y tocá Listo|giro-izquierdo", "Pisá el pedal de freno, mantenelo pisado y tocá Listo|freno", "En punto muerto y con freno de mano: acelerá suave hasta unas 2.500 vueltas|vueltas", "Apagá el motor y dejá el contacto|apagar", "Abrí la puerta del conductor, dejala abierta y tocá Listo|puerta", "Girá la llave hasta contacto, sin arrancar|contacto", "Abrochate el cinturón|cinturon", "Saludá a la cámara|" })
            { var p = x.Split('|'); var d = PasoAuto.DeTexto(p[0]); Ver((d == null ? "" : d.Id) == p[1], "el dibujo de «" + p[0] + "» dio " + (d == null ? "ninguno" : d.Id)); }
        }

        // Las listas que vienen con la app: en cada auto, con las que le tocan
        static void Preparadas()
        {
            var todos = GuionPreparado.Todos(Path.Combine(Carpeta, "guiones")); Ver(todos.Count >= 5, "hay " + todos.Count + " listas preparadas");
            // La de los km pregunta en todos los lugares donde ya se sabe que alguna marca los guarda
            var pide = new HashSet<string>(); foreach (var g in todos) if (g.Archivo[0] == '2') foreach (var o in GuionPuente.Leer(g.Texto).Ordenes) foreach (var p in o.Pedidos) pide.Add(p);
            string faltan = ""; int km = 0; foreach (var l in File.ReadAllLines(Path.Combine(Carpeta, "kilometros.tsv"))) { var p = l.Split('\t'); if (l.StartsWith("#") || p.Length < 5 || !p[4].StartsWith("22")) continue; km++; if (!pide.Contains(p[4])) faltan += " " + p[4]; }
            Ver(km > 30 && faltan.Length == 0, "la lista de los km no pregunta" + faltan + " (" + km + ")");
            foreach (var x in new[] { "c3|psa|1257", "fiesta|ford|125", "bmw|bmw|125", "palio|fiat|1456", "punto|fiat|1456", "cruze|gm|125" })
            {
                var p = x.Split('|'); string van = "";
                foreach (var g in todos)
                {
                    PruebaEscucha.Espia e; var a = AutoVirtual.Crear(p[0]); a.Quieto = true; var o = Conectar(a, out e); if (!g.Sirve(p[1], o.Elm.EsCan)) continue; van += g.Archivo[0];
                    if (g.Archivo[0] == '5' && p[0] != "fiesta") continue;      // pide hacer cosas en el auto
                    var gg = GuionPuente.Leer(g.Texto); Ver(gg.Mal.Count == 0, "lista " + g.Archivo + ": " + string.Join(" ", gg.Mal.ToArray())); if (gg.Mal.Count > 0) continue;
                    var l = new List<string>(); var c = new CorredorPuente(o) { Familia = p[1], Km = 87420, Escribir = delegate(string s) { l.Add(s); } }; string corte = c.Correr(gg), r = LoRaro(e.Mandado);
                    Ver(corte.Length == 0 && r.Length == 0 && !o.AdaptadorSucio && l.Count > 3, "lista " + g.Archivo + " en " + p[0] + ": " + corte + " " + r + " " + l.Count);
                    if (g.Archivo[0] == '5') Ver(Con(l, "no tiene sentido seguir").Length > 0 && Con(l, "se le pidió").Length == 0, "la de las puertas, donde no se oye nada");
                }
                Ver(van == p[2], "a " + p[0] + " le tocan las listas " + van);
            }
        }
        public static string Carpeta = "";      // la de los datos de la app

        static void Km()
        {
            foreach (var x in new[] { "01557C|87420|PUEDEN SER LOS KM: 87420 (bytes 1 a 3, al derecho)", "7C5501|87420|al revés", "000D5698|87420|dividido 10", "0085645C00|87420|dividido 100", "00C350|50000|KM: 50000 (bytes 1 a 3", "50C30000|50000|al revés", "0000C35001|50000|KM: 50000", "0085655C00|87420|", "00000000|87420|", "142263DB80B50000|156635|KM: 156635 (bytes 2 a 4, los 20 bits de abajo)", "263DB4|156635|los 20 bits de arriba", "FFFFFFFF|87420|", "00D430|87420|en millas", "2226|87420|quizás", "01557C|0|", "01557C|999|", "4101557C99|87420|bytes 2 a 4" })
            { var p = x.Split('|'); string r = string.Join(" ", BuscaKm.En(Elm.Hex(p[0]), 0, double.Parse(p[1])).ToArray()); Ver(p[2].Length == 0 ? !r.Contains("PUEDEN") : r.Contains(p[2]), "buscar los km en " + x + " dio «" + r + "»"); }
            // Que no los encuentre en cualquier lado: veinte mil respuestas al azar de ocho bytes
            var z = new Random(5); int casual = 0; for (int i = 0; i < 20000; i++) { var d = new byte[8]; z.NextBytes(d); foreach (var s in BuscaKm.En(d, 0, 87420)) if (s.StartsWith("PUEDEN", StringComparison.Ordinal)) casual++; } Ver(casual < 40, "encontró los km de casualidad " + casual + " veces en 20.000");
        }

        // Todo junto, como lo usa la app: la carpeta, las preguntas que llegan, las que se pegan a mano, el estado y el corte
        static void Buzon(string raiz)
        {
            string b = Path.Combine(raiz, "Puente"); if (Directory.Exists(b)) Directory.Delete(b, true); Directory.CreateDirectory(Path.Combine(b, "pedidos")); File.WriteAllText(Path.Combine(b, "pedidos", "001.txt"), "? 010C\nnota estaba esperando", new UTF8Encoding(false));
            var s = new Sesion(); var t = s.Conectar("virtual", "fiesta"); t.Esperar(60000); Ver(t.Error == null, "buzón: conectar: " + t.Error); t = s.Revisar("", "87420", ""); t.Esperar(120000); Ver(t.Error == null, "buzón: revisar: " + t.Error);
            var p = s.PuenteAbrir(b, "instrucciones"); string r1 = Esperar(b, "001.txt"); Ver(r1.Contains("? | 010C | si") && r1.Contains("# terminó | ") && r1.Contains("AUTO VIRTUAL"), "buzón: lo que ya estaba esperando: " + r1); Ver(File.Exists(Path.Combine(b, "LEEME.txt")), "buzón: el LEEME");
            File.WriteAllText(Path.Combine(b, "pedidos", "002.txt"), "a 720 728\n? 22F190 04"); string r2 = Esperar(b, "002.txt"); Ver(r2.Contains("no se corrió") && r2.Contains("solo lectura"), "buzón: un pedido que no se puede: " + r2);
            File.WriteAllText(Path.Combine(b, "pedidos", "malo & raro.txt"), "? 03"); File.WriteAllText(Path.Combine(b, "pedidos", "003.txt"), "? 03\nkm 87420\napp"); string r3 = Esperar(b, "003.txt"); Ver(r3.Contains("? | 03 | si") && r3.Contains("I | Auto:"), "buzón: lo que entendió la app: " + r3);
            string n = s.PuenteDejar("pegado", "? 0105"); Ver(n.Length == 0, "buzón: pegar: " + n); n = s.PuenteDejado; string r4 = Esperar(b, n); Ver(n == "pegado-001.txt" && r4.Contains("? | 0105 | si"), "buzón: lo pegado a mano: " + n);
            Ver(s.PuenteDejar("pegado", "? 14FFFFFF").Contains("solo lectura"), "buzón: pegar algo que no se puede");
            // Se cambia un pedido ya contestado: se corre de nuevo
            File.Delete(Path.Combine(b, "respuestas", "001.txt")); File.WriteAllText(Path.Combine(b, "pedidos", "001.txt"), "? 0104\n? 0105"); Ver(Esperar(b, "001.txt").Contains("? | 0104 | si"), "buzón: un pedido cambiado");
            string es = File.ReadAllText(Path.Combine(b, "estado.txt")); Ver(es.Contains("puente: ") && es.Contains("km que marca el tablero: 87420") && es.Contains("marca: ford"), "buzón: el estado: " + es);
            // Pedirle algo a la persona
            File.WriteAllText(Path.Combine(b, "pedidos", "004.txt"), "listo Prendé las luces\n? 0105"); for (int i = 0; i < 100 && s.Puente.Pide.Length == 0; i++) Thread.Sleep(50); Ver(s.Puente.Pide == "Prendé las luces", "buzón: pedirle algo: " + s.Puente.Pide); s.Puente.Listo(); Ver(Esperar(b, "004.txt").Contains("tocó «Listo»"), "buzón: tocó Listo");
            // La persona le escribe a Claude: sale en el estado y en la próxima respuesta, una sola vez. Y si hay una pregunta abierta, es la respuesta
            s.PuenteEscribir("no encuentro el freno | de mano"); for (int i = 0; i < 80 && !File.ReadAllText(Path.Combine(b, "estado.txt")).Contains("la persona escribió ("); i++) Thread.Sleep(100); Ver(File.ReadAllText(Path.Combine(b, "estado.txt")).Contains("no encuentro el freno"), "buzón: lo que escribió la persona no salió en el estado");
            File.WriteAllText(Path.Combine(b, "pedidos", "006.txt"), "decir Claude: tranquilo\npreguntar ¿Qué auto es?\n? 0105"); for (int i = 0; i < 100 && s.Puente.Pide.Length == 0; i++) Thread.Sleep(50); s.PuenteEscribir("un Fiesta"); string r6 = Esperar(b, "006.txt");
            Ver(r6.Contains("P | la persona escribió | ") && r6.Contains("no encuentro el freno / de mano") && r6.Contains("contestó: un Fiesta") && r6.Split(new[] { "un Fiesta" }, StringSplitOptions.None).Length == 2, "buzón: lo que dijo la persona: " + r6); Ver(s.Puente.Charla.Length >= 4 && Array.Exists(s.Puente.Charla, delegate(MensajePuente m2) { return m2.Quien == "Claude" && m2.Texto == "Tranquilo"; }), "buzón: la charla");
            // Lo que escribió queda «leído» recién cuando Claude manda algo después de recibirlo, o lo dice
            Ver(s.Puente.SinLeer != null, "buzón: lo dio por leído antes de tiempo"); File.WriteAllText(Path.Combine(b, "pedidos", "007.txt"), "leido\ndecir Ya está, tocá «Terminar»."); Esperar(b, "007.txt"); Ver(s.Puente.SinLeer == null && s.Puente.Final, "buzón: leído y despedida"); s.PuenteEscribir("¿y el airbag?"); Ver(s.Puente.SinLeer != null && s.Puente.TextoSinLeer == "¿y el airbag?", "buzón: escribir después de la despedida");
            Ver(EstadoPuente.SeDespide("Listo. Tocá Terminar.") && !EstadoPuente.SeDespide("Cuando termine te aviso") && !EstadoPuente.SeDespide("Tocá Listo"), "buzón: reconocer la despedida");
            // «cerrar»: si quiere algo más, lo escribe y sale en la respuesta. Sigue abierto
            File.WriteAllText(Path.Combine(b, "pedidos", "008.txt"), "cerrar"); for (int i = 0; i < 100 && s.Puente.Pide.Length == 0; i++) Thread.Sleep(50); Ver(s.Puente.SinLeer != null && s.Puente.Opciones.Length == 2, "buzón: cerrar pregunta"); s.Puente.Contestar("Sí"); for (int i = 0; i < 100 && !s.Puente.Libre; i++) Thread.Sleep(50); s.PuenteEscribir("¿anda bien?"); string r8 = Esperar(b, "008.txt");
            Ver(r8.Contains("| ¿y el airbag?") && r8.Contains("| ¿anda bien?") && r8.Contains("«cerrar» otra vez") && s.Puente.Prendido, "buzón: quiere algo más: " + r8);
            // Y si escribe directo, sin tocar «Sí», vale igual
            File.WriteAllText(Path.Combine(b, "pedidos", "009.txt"), "leido\ncerrar"); for (int i = 0; i < 100 && s.Puente.Pide.Length == 0; i++) Thread.Sleep(50); s.PuenteEscribir("una más"); Ver(Esperar(b, "009.txt").Contains("| una más") && s.Puente.Prendido, "buzón: escribir sin tocar el botón");
            // Cortar en el medio
            File.WriteAllText(Path.Combine(b, "pedidos", "005.txt"), "repetir 300 1 010C"); for (int i = 0; i < 100 && !File.Exists(Path.Combine(b, "respuestas", "005.parcial")); i++) Thread.Sleep(50); Ver(File.Exists(Path.Combine(b, "respuestas", "005.parcial")), "buzón: lo que va llegando"); p.Cancelada = true; p.Esperar(20000);
            Ver(p.Terminada && p.Error == null && !s.Puente.Prendido, "buzón: al cortar: " + p.Error); Ver(File.ReadAllText(Path.Combine(b, "respuestas", "005.txt")).Contains("lo cortó la persona") && !File.Exists(Path.Combine(b, "respuestas", "005.parcial")), "buzón: la respuesta de lo que se cortó"); Ver(File.ReadAllText(Path.Combine(b, "estado.txt")).Contains("puente: cerrado"), "buzón: el estado al cerrar");
            Ver(!File.Exists(Path.Combine(b, "respuestas", "malo & raro.txt")), "buzón: un nombre raro");
            // Si no quiere nada más, la app cierra sola y sin error
            p = s.PuenteAbrir(b, ""); for (int i = 0; i < 100 && !s.Puente.Prendido; i++) Thread.Sleep(50); File.WriteAllText(Path.Combine(b, "pedidos", "001.txt"), "? 0105\ncerrar"); for (int i = 0; i < 100 && s.Puente.Pide.Length == 0; i++) Thread.Sleep(50); s.Puente.Contestar("No, terminamos"); p.Esperar(20000); Ver(p.Terminada && p.Error == null && s.Puente.Corte.Length == 0 && s.Puente.Cerrar && File.ReadAllText(Path.Combine(b, "respuestas", "001.txt")).Contains("se cerró sola"), "buzón: cerrar solo");
            // Dos veces en el mismo segundo: las dos quedan guardadas, y no queda nada de antes a la vista
            string be = Path.Combine(raiz, "buzon2"); for (int k = 0; k < 3; k++) { Directory.CreateDirectory(Path.Combine(be, "respuestas")); File.WriteAllText(Path.Combine(be, "respuestas", "001.txt"), "vez " + k); new BuzonPuente(be).Empezar(""); }
            Ver(Directory.GetFiles(Path.Combine(be, "respuestas")).Length == 0 && Directory.GetFiles(Path.Combine(be, "hechos"), "*.txt", SearchOption.AllDirectories).Length == 3, "buzón: tres veces seguidas");
            // La vez siguiente, lo de antes queda guardado aparte
            p = s.PuenteAbrir(b, ""); for (int i = 0; i < 100 && !s.Puente.Prendido; i++) Thread.Sleep(50); Thread.Sleep(300); Ver(Directory.GetFiles(Path.Combine(b, "respuestas")).Length == 0 && Directory.GetFiles(Path.Combine(b, "hechos"), "*.txt", SearchOption.AllDirectories).Length >= 8, "buzón: guardar lo de antes"); p.Cancelada = true; p.Esperar(20000);
            t = s.Revisar("", "", ""); t.Esperar(120000); Ver(t.Error == null && s.Ultima != null, "buzón: revisar después: " + t.Error); s.Desconectar();
        }
        // Una lectura con preguntas de Claude adentro se vuelve a abrir y dice lo mismo que ese día, y no se ve el chasis
        static string Todo1(Revision r) { return r.Auto.Titulo + "|" + r.Resultado + "|" + r.Lectura.Titulo + "|" + r.Km.Titulo + "|" + r.Kms.Count + "|" + r.Modulos.Count + "|" + r.Codigos.Count; }
        static void Reabrir(string raiz)
        {
            foreach (var x in new[] { "fiesta", "bmw", "palio" })
            {
                var s = new Sesion(); s.Conectar("virtual", x).Esperar(60000); s.Revisar("", "87420", "").Esperar(120000); string antes = Todo1(s.Ultima), vin = s.Ultima.Vin, b = Path.Combine(raiz, "Puente-" + x);
                var p = s.PuenteAbrir(b, ""); for (int i = 0; i < 100 && !s.Puente.Prendido; i++) Thread.Sleep(50);
                foreach (var g in s.GuionesPara(Path.Combine(Carpeta, "guiones"))) if (g.Archivo[0] == '1' || g.Archivo[0] == '7') { Ver(s.PuenteDejar(g.Archivo, g.Texto).Length == 0, "dejar " + g.Archivo); Ver(Esperar(b, s.PuenteDejado).Contains("# terminó"), x + ": " + g.Archivo); }
                p.Cancelada = true; p.Esperar(20000); string f = s.GuardarRegistro(Path.Combine(raiz, "reabrir-" + x)); s.Desconectar();
                string cola = vin.Length == 17 && !vin.EndsWith("0000000", StringComparison.Ordinal) ? vin.Substring(10) : ""; if (cola.Length > 0) Ver(!File.ReadAllText(f).Contains(cola) && !File.ReadAllText(f).Replace(" ", "").Contains(BitConverter.ToString(Encoding.ASCII.GetBytes(cola)).Replace("-", "")), x + ": se ve el chasis en la lectura");
                var v = new Sesion(); v.Conectar("registro", f).Esperar(60000); var t = v.Revisar("", "87420", ""); t.Esperar(120000); Ver(t.Error == null && v.Ultima != null && Todo1(v.Ultima) == antes, x + ": al abrirla de nuevo dice otra cosa: " + t.Error + " " + antes + " / " + (v.Ultima == null ? "" : Todo1(v.Ultima))); v.Desconectar();
            }
        }
        // «Preguntarle a Claude»: la charla que está siempre a mano, sin ocupar el adaptador
        static bool Hasta(Func<bool> q) { for (int i = 0; i < 400; i++) { if (q()) return true; Thread.Sleep(50); } return false; }
        static string Lee(string b, string n) { for (int i = 0; i < 20; i++) { try { return File.ReadAllText(Path.Combine(b, n)); } catch (IOException) { } Thread.Sleep(50); } return ""; }
        static void Pide(string b, string n, string t) { File.WriteAllText(Path.Combine(b, "pedidos", n), t, new UTF8Encoding(false)); }
        static void Charla(string raiz)
        {
            string b = Path.Combine(raiz, "Charla"); if (Directory.Exists(b)) Directory.Delete(b, true); Directory.CreateDirectory(b);
            // Sin ningún auto: se puede hablar igual, y al auto no se le pregunta
            var s = new Sesion(); s.Claude.Informe = s.InformeParaClaude(); s.CharlaAbrir(b, "cómo se usa"); var ch = s.Claude; var st = ch.Estado;
            Ver(Hasta(delegate { return File.Exists(Path.Combine(b, "informe.txt")) && Lee(b, "estado.txt").Contains("informe.txt: actualizado"); }), "charla: el informe"); string es = Lee(b, "estado.txt"), i0 = Lee(b, "informe.txt");
            Ver(es.Contains("charla: abierta") && es.Contains("se le puede preguntar al auto: no: no hay ningún auto") && i0.Contains("Todavía no se leyó ningún auto") && Lee(b, "LEEME.txt").Contains("cómo se usa"), "charla: sin auto: " + es + i0);
            Ver(!ch.Atento && !ch.Vino, "charla: Claude todavía no miró"); s.CharlaEscribir("¿Qué miro antes de comprar?"); Ver(Hasta(delegate { return Lee(b, "estado.txt").Contains("la persona escribió ("); }) && st.SinLeer != null, "charla: lo que escribió la persona");
            File.WriteAllText(Path.Combine(b, "atento.txt"), "x"); Ver(Hasta(delegate { return ch.Atento; }) && st.SinLeer != null, "charla: Claude está mirando");
            string largo = new string('a', 900); Pide(b, "001.txt", "leido\ndecir " + largo + "\ndecir Y otra cosa"); string r = Esperar(b, "001.txt");
            Ver(r.Contains("| ¿Qué miro antes de comprar?") && r.Contains("| bien |") && st.SinLeer == null && Array.Exists(st.Charla, delegate(MensajePuente m) { return m.Quien == "Claude" && m.Texto.Length == 900; }) && !Lee(b, "estado.txt").Contains("la persona escribió"), "charla: contestar: " + r);
            Pide(b, "002.txt", "? 010C"); r = Esperar(b, "002.txt"); Ver(r.Contains("no se corrió") && r.Contains("no hay ningún auto enchufado") && ch.Abierta, "charla: preguntarle a un auto que no está: " + r);
            Pide(b, "003.txt", "preguntar ¿Es a nafta? | Sí | No\ncerrar"); Ver(Hasta(delegate { return st.Pide.Length > 0; }), "charla: preguntarle a la persona"); s.CharlaEscribir("es a GNC"); r = Esperar(b, "003.txt"); Ver(r.Contains("contestó: es a GNC") && r.Contains("la charla queda abierta") && ch.Abierta && st.Final, "charla: la respuesta: " + r);
            foreach (var x in new[] { "? 04", "? 2F0101", "? 14FFFFFF", "a 720 728\n? 1003", "hola" }) { Pide(b, "004.txt", x); File.Delete(Path.Combine(b, "respuestas", "004.txt")); r = Esperar(b, "004.txt"); Ver(r.Contains("no se corrió"), "charla: dejó pasar «" + x + "»: " + r); }

            // Con el auto: mientras la app lee, espera su turno; si la persona empieza algo, se lo devuelve
            var t = s.Conectar("virtual", "fiesta"); t.Esperar(60000); Ver(t.Error == null && ch.Abierta, "charla: conectar con la charla abierta: " + t.Error);
            t = s.Revisar("AB123CD", "87420", "la patente es AB123CD"); Thread.Sleep(300); Pide(b, "010.txt", "? 010C 0105\ndecir listo"); Ver(Hasta(delegate { return ch.Espera || t.Terminada; }), "charla: no esperó"); bool espero = !t.Terminada; t.Esperar(120000); Ver(t.Error == null && s.Ultima != null, "charla: revisar con un pedido esperando: " + t.Error);
            r = Esperar(b, "010.txt"); Ver(espero && r.Contains("? | 010C | si") && r.Contains("| bien |"), "charla: después del turno: " + r);
            ch.Informe = s.InformeParaClaude(); string inf = ch.Informe, vin = s.Ultima.Vin; Ver(inf.Contains("Ford Fiesta") && inf.Contains("KILÓMETROS") && inf.Contains("HISTORIA DEL MOTOR") && inf.Contains("LO QUE VE LA PERSONA") && inf.Contains("EL DETALLE DE LO QUE SE LEYÓ"), "charla: el informe del auto: " + inf); Ver(vin.Length == 17 && !inf.Contains(vin.Substring(10)) && inf.Contains(vin.Substring(0, 10)) && inf.IndexOf("AB123CD", StringComparison.OrdinalIgnoreCase) < 0, "charla: se ve el chasis o la patente");
            Ver(Hasta(delegate { return Lee(b, "informe.txt") == inf; }), "charla: el informe no se actualizó"); es = Lee(b, "estado.txt"); Ver(es.Contains("se le puede preguntar al auto: sí") && es.Contains("marca: ford") && !es.Contains(vin.Substring(10)), "charla: el estado con el auto: " + es);
            Pide(b, "011.txt", "repetir 300 1 010C"); Ver(Hasta(delegate { return ch.ConElAuto && File.Exists(Path.Combine(b, "respuestas", "011.parcial")); }), "charla: preguntarle un rato"); var reloj = System.Diagnostics.Stopwatch.StartNew(); t = s.Revisar("", "87420", ""); t.Esperar(120000);
            r = Esperar(b, "011.txt"); Ver(t.Error == null && s.Ultima != null && r.Contains(Sesion.EmpezoOtra) && ch.Abierta && st.Prendido, "charla: devolver el adaptador: " + t.Error + " " + r); Ver(reloj.Elapsed.TotalSeconds < 60, "charla: tardó en devolverlo " + (int)reloj.Elapsed.TotalSeconds + " s");
            // Con los datos en vivo andando
            s.PidsEnVivo = new List<int> { 0x0C, 0x05 }; var v = s.EnVivoIniciar(); Ver(Hasta(delegate { return s.ValorDe(0x0C) != null; }), "charla: en vivo"); bool perdio = false; Pide(b, "012.txt", "? 0105 010D\nesperar 9\nvoltaje"); Hasta(delegate { perdio |= s.SinDato(0x0C, true); return File.Exists(Path.Combine(b, "respuestas", "012.txt")); }); r = Esperar(b, "012.txt");
            Ver(r.Contains("? | 0105 | si") && !perdio, "charla: con los datos en vivo: " + perdio + " " + r); int hay = s.HistoriaDe(0x0C).Count; Ver(Hasta(delegate { return s.HistoriaDe(0x0C).Count > hay; }), "charla: los datos en vivo siguen"); v.Cancelada = true; v.Esperar(5000);
            // Lo que sale por el cable es de solo lectura, y el adaptador queda como estaba
            Pide(b, "013.txt", "a 720 728\n? 22F190\nrango 22F180 22F18F\na motor\n? 03"); r = Esperar(b, "013.txt"); Ver(r.Contains("? | 03 | si") && !s.Obd.AdaptadorSucio && !r.Contains(vin.Substring(10)), "charla: preguntarle al tablero: " + r);
            // Desconectar en el medio, abrir una lectura guardada y pasar a «Aprender con Claude»
            Pide(b, "014.txt", "repetir 300 1 010C"); Hasta(delegate { return ch.ConElAuto; }); string f = s.GuardarRegistro(Path.Combine(raiz, "charla-lectura")); s.Desconectar(); r = Esperar(b, "014.txt"); Ver(r.Contains("# terminó") && ch.Abierta && s.Obd == null, "charla: desconectar en el medio: " + r);
            t = s.Conectar("registro", f); t.Esperar(60000); t = s.Revisar("", "", ""); t.Esperar(120000); Ver(t.Error == null, "charla: abrir una lectura: " + t.Error); inf = s.InformeParaClaude(); Ver(inf.Contains("lectura guardada") && inf.Contains("Ford Fiesta") && !inf.Contains(vin.Substring(10)), "charla: el informe de una guardada: " + inf);
            Pide(b, "015.txt", "? 010C"); r = Esperar(b, "015.txt"); Ver(r.Contains("es una lectura guardada"), "charla: preguntarle a una guardada: " + r); s.Desconectar();
            t = s.Conectar("virtual", "palio"); t.Esperar(60000); t = s.Revisar("", "", ""); t.Esperar(120000); var p = s.PuenteAbrir(b, "aprender"); Ver(Hasta(delegate { return s.Puente.Prendido; }) && !ch.Abierta, "charla: pasar a «Aprender con Claude»"); Pide(b, "020.txt", "? 010C"); r = Esperar(b, "020.txt"); Ver(r.Contains("? | 010C | si") && Lee(b, "LEEME.txt").Contains("aprender"), "charla: aprender después: " + r); p.Cancelada = true; p.Esperar(20000);
            s.CharlaAbrir(b, "charla"); var ch2 = s.Claude; Ver(ch2 != ch && Hasta(delegate { return Lee(b, "estado.txt").Contains("charla: abierta"); }), "charla: volver a abrir"); s.CharlaCerrar(5000); Ver(!ch2.Abierta && Lee(b, "estado.txt").Contains("charla: cerrada"), "charla: cerrar: " + Lee(b, "estado.txt")); s.Desconectar();
            Ver(InformeClaude.Tapar("chasis 3FADP4BJ2DM123456 y 8AP19628FH1234567.") == "chasis 3FADP4BJ2D0000000 y 8AP19628FH0000000." && InformeClaude.Tapar("KILOMETROSGUARDADO y 12345678901234567") == "KILOMETROSGUARDADO y 12345678901234567", "charla: tapar un chasis suelto: " + InformeClaude.Tapar("chasis 3FADP4BJ2DM123456 y 8AP19628FH1234567."));
        }

        // La Memoria: una carpeta por auto, una por vez, la charla y el índice. Nada con la patente ni el chasis entero
        static string Todo2(string d) { var s = new StringBuilder(); foreach (var f in Directory.GetFiles(d, "*", SearchOption.AllDirectories)) try { s.Append(f).Append("\n").Append(File.ReadAllText(f)).Append("\n"); } catch (FileNotFoundException) { } return s.ToString(); }      // mientras tanto la Memoria se sigue guardando
        // La app escribe en la Memoria en otro hilo: hay un instante en que el archivo no está. Se vuelve a mirar, en vez de caerse
        static int Charlas(string carpeta, int cual) { for (int i = 0; i < 40; i++) { var v = Memoria.Leer(carpeta); if (v != null) return v.Charlas[cual]; Thread.Sleep(25); } return -1; }
        static void EnMemoria(string raiz)
        {
            string b = Path.Combine(raiz, "Puente-m"), me = Path.Combine(raiz, "Memoria"); foreach (var x in new[] { b, me }) if (Directory.Exists(x)) Directory.Delete(x, true); Directory.CreateDirectory(b); string antes = Memoria.Carpeta, clave = AutosCopiados.ArchivoClave; Memoria.Carpeta = me; AutosCopiados.ArchivoClave = Path.Combine(raiz, "huella.key"); Memoria.Leeme = "cómo es"; Memoria.IncluirVirtuales = false; string como;
            try
            {
                // Los de prueba no se guardan
                var s = new Sesion(); s.Conectar("virtual", "fiesta").Esperar(60000); s.Revisar("", "", "").Esperar(120000); s.InformeAMemoria(); Ver(!Directory.Exists(me) && s.VezDeAhora(out como) == null && como == "no" && s.PonerAlFinal("x").Contains("de prueba"), "memoria: guardó un auto de prueba"); s.Desconectar();
                Memoria.IncluirVirtuales = Historial.IncluirVirtuales = true; s = new Sesion(); s.CharlaAbrir(b, ""); var ch = s.Claude; var st = ch.Estado; Hasta(delegate { return st.Prendido; });
                s.CharlaEscribir("¿qué miro antes?"); Pide(b, "001.txt", "leido\ndecir Mirá los km y el service"); Esperar(b, "001.txt"); Ver(Hasta(delegate { var t0 = Memoria.Todas(); return t0.Count == 1 && t0[0].Charlas[1] == 1; }), "memoria: la charla sin auto"); var su = Memoria.Todas()[0]; Ver(su.Donde.StartsWith("Sin auto", StringComparison.Ordinal) && su.Charlas[0] == 1, "memoria: dónde quedó: " + su.Donde);
                s.Conectar("virtual", "fiesta").Esperar(60000); s.Revisar("AB123CD", "87420", "lo vende Pepe, patente AB123CD").Esperar(120000); s.InformeAMemoria(); string vin = s.Ultima.Vin; var v = s.VezDeAhora(out como); Ver(como == "si" && v != null && v.Donde.StartsWith("Ford Fiesta 2013\\", StringComparison.Ordinal) && v["km del tablero"] == "87420" && v["fallas"].Contains("C0034") && v["km de las computadoras"].Contains("Motor 92186"), "memoria: el auto: " + (v == null ? como : v.Donde + " " + v["fallas"] + " " + v["km de las computadoras"]));
                foreach (var f in new[] { "vez.txt", "informe.txt", "lectura.txt" }) Ver(File.Exists(Path.Combine(v.Carpeta, f)), "memoria: falta " + f); Ver(Lecturas.Leer(Path.Combine(v.Carpeta, "lectura.txt")) != null, "memoria: la lectura no se puede abrir");
                Thread.Sleep(1500); s.CharlaEscribir("mirá el AB123CD, chasis " + vin); Pide(b, "002.txt", "leido\ndecir Los km no coinciden\n? 010C"); Esperar(b, "002.txt"); int n = Array.Find(st.Charla, delegate(MensajePuente m) { return m.Texto.StartsWith("Los km no", StringComparison.Ordinal); }).N; st.Votar(n, false); Ver(st.SinLeer != null && st.TextoSinLeer.StartsWith("No era eso: «Los km no coinciden»", StringComparison.Ordinal), "memoria: marcar que no era: " + st.TextoSinLeer); st.Votar(n, true);
                Ver(Hasta(delegate { var x = Memoria.Leer(v.Carpeta); return x != null && x.Charlas[2] == 1 && x["preguntas al auto"] == "1"; }), "memoria: la charla del auto: " + File.ReadAllText(Path.Combine(v.Carpeta, "vez.txt"))); string todo = Todo2(me);
                Ver(Charlas(su.Carpeta, 0) == 1, "memoria: la charla del auto quedó con la suelta"); Ver(todo.IndexOf("AB123CD", StringComparison.OrdinalIgnoreCase) < 0 && !todo.Contains(vin.Substring(10)) && todo.Contains(vin.Substring(0, 10)) && todo.Contains("SIRVIÓ") && todo.Contains("(patente)") && todo.Contains("=== LO QUE CONTESTÓ"), "memoria: se ve la patente o el chasis");
                Ver(s.PonerAlFinal("  =era la   computadora cambiada; patente AB123CD ").Length == 0 && s.AlFinal == "=era la computadora cambiada; patente (patente)", "memoria: qué era al final: " + s.AlFinal);
                // Revisarlo de nuevo sin desconectar es la misma vez, y no se pierde nada
                s.Revisar("AB123CD", "87420", "").Esperar(120000); s.InformeAMemoria(); var v2 = s.VezDeAhora(out como); Ver(v2.Carpeta == v.Carpeta && s.AlFinal.Length > 0 && Charlas(v2.Carpeta, 1) >= 1, "memoria: revisar otra vez: " + v2.Donde);
                string f1 = Path.Combine(v.Carpeta, "lectura.txt"); s.Desconectar(); Ver(s.AlFinal.Length > 0, "memoria: anotar con el auto desenchufado");
                // Otra conexión del mismo: otra vez, en la misma carpeta. Uno con otro chasis, aparte. Otro modelo, en la suya
                s.Conectar("virtual", "sano").Esperar(60000); s.Revisar("", "", "").Esperar(120000); var v3 = s.VezDeAhora(out como); Ver(v3 != null && v3.DeQuien != v.DeQuien, "memoria: otro modelo"); s.CharlaEscribir("¿y este?"); Pide(b, "003.txt", "decir Este está bien"); Esperar(b, "003.txt"); Ver(Hasta(delegate { return Charlas(v3.Carpeta, 1) == 1; }) && Charlas(v.Carpeta, 1) == 1, "memoria: la charla no pasó al otro auto"); s.Desconectar();
                s.Conectar("virtual", "fiesta").Esperar(60000); s.Revisar("", "87500", "").Esperar(120000); s.InformeAMemoria(); var v4 = s.VezDeAhora(out como); Ver(v4.DeQuien == v.DeQuien && v4.Carpeta != v.Carpeta && s.AlFinal.Length == 0, "memoria: el mismo auto otro día: " + v4.Donde);
                string pa = s.InformeParaClaude(); Ver(pa.Contains("LO QUE YA HAY EN LA MEMORIA") && pa.Contains("AL FINAL ERA: =era la computadora") && pa.Contains(v.Donde) && !pa.Contains("carpeta: " + v4.Donde), "memoria: lo parecido para Claude: " + pa.Substring(Math.Max(0, pa.Length - 700)));
                var o = new Vez(); o["fecha"] = "2026-01-02 03:04"; Memoria.Ubicar(o, "Ford Fiesta 2013", true, "3FADP4BJ2DM999999", ""); Ver(o.DeQuien != v.DeQuien && Path.GetFileName(o.DeQuien) == "Ford Fiesta 2013 2", "memoria: dos iguales con otro chasis: " + o.Donde); var o2 = new Vez(); o2["fecha"] = "2026-01-02 03:05"; Memoria.Ubicar(o2, "", false, "", ""); string de = o2.DeQuien; Ver(Path.GetFileName(de) == Memoria.SinReconocer, "memoria: sin reconocer"); Memoria.Ubicar(o2, "Fiat Palio 2017", true, "", ""); Ver(Path.GetFileName(o2.DeQuien) == "Fiat Palio 2017" && !Directory.Exists(de), "memoria: después se supo cuál era");
                // El mismo auto, que primero no se reconoció y después sí: todo junto con el nombre bueno
                var o3 = new Vez(); o3["fecha"] = "2026-02-01 10:00"; Memoria.Ubicar(o3, "Peugeot (Brasil) 2016", false, "936CLYFZ0GB000123", ""); Memoria.Guardar(o3); string c3 = o3.DeQuien; var o4 = new Vez(); o4["fecha"] = "2026-02-02 10:00"; Memoria.Ubicar(o4, "Peugeot 208 2016", true, "936CLYFZ0GB000123", ""); Memoria.Guardar(o4); Ver(Path.GetFileName(o4.DeQuien) == "Peugeot 208 2016" && !Directory.Exists(c3) && Directory.GetDirectories(o4.DeQuien).Length == 2, "memoria: juntar el mismo auto: " + o4.Donde); foreach (var x in new[] { o3, o4 }) if (Directory.Exists(o4.DeQuien)) Directory.Delete(o4.DeQuien, true);
                // Una lectura guardada: la misma vez, no otra
                int hay = Memoria.Todas().Count; s.Desconectar(); s.Conectar("registro", f1).Esperar(60000); s.Revisar("", "", "").Esperar(120000); s.InformeAMemoria(); var v5 = s.VezDeAhora(out como); Ver(v5 != null && v5.DeQuien == v.DeQuien && Memoria.Todas().Count == hay, "memoria: abrir una guardada: " + (v5 == null ? como : v5.Donde) + " " + hay + " " + Memoria.Todas().Count); Ver(Memoria.Leer(v.Carpeta)["km del tablero"] == "87420", "memoria: al abrir la guardada se perdieron los km"); s.Desconectar(); s.CharlaCerrar(5000);
                string ix = File.ReadAllText(Path.Combine(me, "indice.csv")); Ver(ix.Split('\n').Length >= 6 && ix.Contains("\"'=era la computadora cambiada; patente (patente)\"") && ix.Contains("(sin auto)") && File.ReadAllText(Path.Combine(me, "LEEME.txt")) == "cómo es", "memoria: el índice: " + ix); Ver(Memoria.Resumen().Contains("autos") && Memoria.Resumen().Contains("al final"), "memoria: " + Memoria.Resumen());
                // Lo de antes: se suma una sola vez y no se tocan los originales
                string m2 = Path.Combine(raiz, "Memoria2"), le = Path.Combine(raiz, "lec-antes"); foreach (var x in new[] { m2, le }) if (Directory.Exists(x)) Directory.Delete(x, true); Directory.CreateDirectory(le); File.Copy(f1, Path.Combine(le, "a.txt")); string l0 = Lecturas.Carpeta, h0 = Historial.Carpeta, a0 = AutosCopiados.Carpeta; Lecturas.Carpeta = le; Historial.Carpeta = Path.Combine(raiz, "nada"); AutosCopiados.Carpeta = Path.Combine(raiz, "nada2"); Memoria.Carpeta = m2;
                try { int t1 = Memoria.Traer(b), t2 = Memoria.Traer(b); var q = Memoria.Todas(); var qf = q.Find(delegate(Vez x) { return x["origen"] == "lectura de antes"; }); Ver(t1 >= 1 && t2 == 0 && qf != null && qf["auto"] == "Ford Fiesta 2013" && qf["marca"] == "Ford" && qf["modelo"] == "Fiesta" && qf["fallas"] == "C0034" && qf["km de las computadoras"].Contains("92186") && File.Exists(Path.Combine(le, "a.txt")) && File.Exists(Path.Combine(qf.Carpeta, "informe.txt")), "memoria: traer lo de antes: " + t1 + " " + t2 + " " + (qf == null ? "" : string.Join("; ", new List<string>(qf.D.Values).ToArray()))); Ver(q.Exists(delegate(Vez x) { return x["preguntas al auto"].Length > 0; }), "memoria: las preguntas de antes"); }
                finally { Lecturas.Carpeta = l0; Historial.Carpeta = h0; AutosCopiados.Carpeta = a0; }
            }
            finally { Memoria.Carpeta = antes; AutosCopiados.ArchivoClave = clave; Memoria.IncluirVirtuales = Historial.IncluirVirtuales = false; Memoria.Leeme = ""; }
        }

        static string Esperar(string b, string n) { string f = Path.Combine(b, "respuestas", n); for (int i = 0; i < 400; i++) { if (File.Exists(f)) { Thread.Sleep(40); try { return File.ReadAllText(f); } catch (IOException) { } } Thread.Sleep(50); } return "(no llegó " + n + ")"; }

        // carpeta: donde se pueden dejar archivos. Vacío = todo bien
        // Con nombres, nada más que esas partes
        public static string Todo(string carpeta) { return Solo(carpeta); }
        public static string SoloCharla(string carpeta) { mal = new List<string>(); string h = Historial.Carpeta, m = MemoriaKm.Archivo, l = Lecturas.Carpeta; Directory.CreateDirectory(carpeta); Historial.Carpeta = Path.Combine(carpeta, "historial"); MemoriaKm.Archivo = Path.Combine(carpeta, "km.tsv"); Lecturas.Carpeta = carpeta; try { EnMemoria(carpeta); if (Environment.GetEnvironmentVariable("SOLOMEM") == null) Charla(carpeta); } catch (Exception ex) { mal.Add("se cayó: " + ex); } finally { Historial.Carpeta = h; MemoriaKm.Archivo = m; Lecturas.Carpeta = l; } return string.Join("\n", mal.ToArray()); }
        public static string Solo(string carpeta, params string[] cuales)
        {
            mal = new List<string>(); string h = Historial.Carpeta, m = MemoriaKm.Archivo, l = Lecturas.Carpeta; Directory.CreateDirectory(carpeta); Memoria.Carpeta = Path.Combine(carpeta, "memoria-general");
            Historial.Carpeta = Path.Combine(carpeta, "historial"); MemoriaKm.Archivo = Path.Combine(carpeta, "km.tsv"); Lecturas.Carpeta = carpeta;
            try
            {
                foreach (var p in new Action[] { NoSePuede, Km, Peugeot, Fiat, Contacto, ConLaPersona, Preparadas, Contesta, Buscar, Seguros, delegate { foreach (int x in new[] { 1, 2, 3 }) AlAzar(x, 1500); }, delegate { Buzon(carpeta); }, delegate { Charla(carpeta); }, delegate { EnMemoria(carpeta); }, delegate { Reabrir(carpeta); } })
                    if (cuales.Length == 0 || Array.IndexOf(cuales, p.Method.Name) >= 0) try { p(); } catch (Exception ex) { mal.Add("se cayó " + p.Method.Name + ": " + ex.GetType().Name + " " + ex.Message + " " + ex.StackTrace.Split('\n')[0].Trim()); }
            }
            finally { Historial.Carpeta = h; MemoriaKm.Archivo = m; Lecturas.Carpeta = l; }
            return string.Join("; ", mal.ToArray());
        }
    }
}

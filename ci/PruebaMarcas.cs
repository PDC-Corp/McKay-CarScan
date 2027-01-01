// MCKAY CARSCAN - pruebas de la regla única: un auto inventado de cada marca, con todas las computadoras que la app conoce de esa marca. Lo que tiene que leer, y lo que nunca tiene que mandar.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace McKayCarScan
{
    public static class PruebaMarcas
    {
        static List<string> mal; public static readonly List<string> Tardo = new List<string>();
        static void Ver(bool bien, string que) { if (!bien) mal.Add(que); }

        // marca, comienzo del chasis, familia
        static readonly string[] Marcas = {
            "Volkswagen|9BW|vw", "Audi|WAU|vw", "SEAT|VSS|vw", "Chevrolet|8AG|gm", "Fiat|8AP|fiat", "Jeep|988|fiat", "RAM|3C6|fiat", "Dodge|3D4|fiat", "Alfa Romeo|ZAR|fiat", "Chrysler|1A8|fiat", "Renault|8A1|renault", "Citroën|8BC|psa", "Peugeot|8AD|psa", "DS|VR1|psa",
            "Ford|8AF|ford", "Toyota|8AJ|toyota", "Lexus|JTH|toyota", "Nissan|8AN|nissan", "Kia|KNA|hyundai", "Hyundai|KMH|hyundai", "Chery|LVV|chery", "Honda|93H|honda", "Suzuki|JS3|suzuki", "BMW|WBA|bmw", "MINI|WMW|bmw", "Subaru|JF1|subaru", "Mercedes|WDD|mercedes",
            "Mitsubishi|MMB|mitsubishi", "Land Rover|SAL|landrover", "Mazda|JM1|mazda", "Smart|WME|smart", "Volvo|YV1|volvo", "Daihatsu|JDA|daihatsu", "Opel|W0L|gm", "Isuzu|JAA|", "Daewoo|UU6|", "Rover|SAR|", "SsangYong|KPT|" };

        static AutoVirtual Auto(string wmi, int protocolo)
        {
            var a = AutoVirtual.Crear("fiesta"); a.Protocolo = protocolo; a.Modulos.Clear(); a.Quieto = true; var m = a.Ecus[0]; m.Id = protocolo == 7 ? "18DAF110" : "7E8"; m.Vin = wmi + "ZZZ99ZFM012345"; m.Guardados.Clear(); m.Pendientes.Clear(); m.Pids[0x01] = new byte[] { 0, 7, 0x65, 0 };
            return a;
        }
        static Revision Leer(AutoVirtual a, out PruebaEscucha.Espia e, bool stn) { a.Stn = stn; var o = PruebaEscucha.Conectar(a, out e); var rv = o.Revisar(delegate { }, "", ""); string malo = PruebaModulos.NoEsLeer(rv.Familia == "psa" ? e.Mandado.FindAll(delegate(string c) { return c != "81" && c != "82"; }) : e.Mandado); Ver(malo.Length == 0, a.Ecus[0].Vin.Substring(0, 3) + ": mandó " + malo); NoTocoNada(e, rv.Familia, a.Ecus[0].Vin.Substring(0, 3)); Ver(a.Molestias == 0, a.Ecus[0].Vin.Substring(0, 3) + ": habló a otra velocidad"); return rv; }
        // Los números cortos a los que se les habló
        static List<string> Numeros(PruebaEscucha.Espia e) { var r = new List<string>(); foreach (var m in e.Mandado) { string x = m.Replace(" ", "").ToUpperInvariant(); if (x.StartsWith("ATSH", StringComparison.Ordinal) && x.Length == 7 && !r.Contains(x.Substring(4))) r.Add(x.Substring(4)); } return r; }
        static void NoTocoNada(PruebaEscucha.Espia e, string familia, string que) { foreach (var n in Numeros(e)) Ver(n == "7DF" || NoTocar.Para(familia, n).Length == 0, que + ": le habló al " + n + ", que el auto usa para " + NoTocar.Para(familia, n)); }
        static void Apagar(AutoVirtual a) { a.Ecus[0].Pids[0x0C] = new byte[] { 0, 0 }; a.Voltaje = "12.6V"; }
        static bool Corta(DireccionModulo d) { return d.Pide.Length == 3 || d.Pide.IndexOf(':') == 3; }
        static ModuloLeido De(Revision rv, string tipo) { return rv.Modulos.Find(delegate(ModuloLeido m) { return m.Tipo == tipo; }); }
        static string Tipos(Revision rv) { var l = new List<string>(); foreach (var m in rv.Modulos) if (m.Contesto) l.Add(m.Tipo); return string.Join(",", l.ToArray()); }

        // Cada marca: con las primeras direcciones, y de nuevo con las otras. Todas tienen que salir leídas
        static void TodasLasMarcas()
        {
            foreach (var x in Marcas)
            {
                var p = x.Split('|'); string marca = p[0], f = p[2]; Ver(ModulosDb.Familia(Vin.Fabricante(p[1] + "ZZZ99ZFM012345")) == f, marca + ": el chasis da «" + Vin.Fabricante(p[1] + "ZZZ99ZFM012345") + "» y la familia «" + ModulosDb.Familia(Vin.Fabricante(p[1] + "ZZZ99ZFM012345")) + "»");
                Ver(ModulosDb.Familia(marca) == f, marca + ": familia «" + ModulosDb.Familia(marca) + "»"); if (f.Length == 0) continue;
                foreach (int prot in new[] { 6, 7 })
                {
                    var todas = ModulosDb.De(f).FindAll(delegate(DireccionModulo d) { return d.Tipo != "motor" && Corta(d) == (prot == 6) && d.Pide.Length != 6; }); if (todas.Count == 0) continue;
                    foreach (bool otras in new[] { false, true })
                    {
                        var hay = new List<DireccionModulo>(); foreach (var d in todas) { var iguales = todas.FindAll(delegate(DireccionModulo y) { return y.Tipo == d.Tipo; }); if (d == (otras ? iguales[iguales.Count - 1] : iguales[0])) hay.Add(d); }
                        if (otras && !todas.Exists(delegate(DireccionModulo d) { return d.Otra; })) continue;
                        var a = Auto(p[1], prot); Apagar(a); foreach (var d in hay) a.Modulo(d.Pide, d.Contesta, a.Ecus[0].Vin).Error("C0035-31-09");
                        PruebaEscucha.Espia e; var reloj = System.Diagnostics.Stopwatch.StartNew(); var rv = Leer(a, out e, false); string n = marca + (prot == 7 ? ", números largos" : "") + (otras ? ", las otras direcciones" : "");
                        Ver(!rv.ModulosFallo, n + ": " + rv.ModulosPorque); Ver(rv.Familia == f, n + ": familia " + rv.Familia);
                        foreach (var d in hay)
                        {
                            if (d.Tipo == "airbag") { Ver(d.Certeza == "dudoso" || (rv.Airbag != null && rv.Airbag.Estado == "ok" && rv.Airbag.Errores.Count == 1), n + ": airbag sin leer"); continue; }
                            var m = De(rv, d.Tipo); Ver(m != null && m.Estado == "ok" && m.Errores.Count == 1 && m.Ecu == d.Contesta && m.Vin == a.Ecus[0].Vin, n + ": " + d.Tipo + " (" + d.Pide + ") " + (m == null ? "no está" : m.Estado + ", " + m.Errores.Count + " fallas, " + m.Ecu));
                            Ver(rv.Preguntadas.Exists(delegate(Preguntada y) { return y.Tipo == d.Tipo && y.Como == "leida"; }), n + ": " + d.Tipo + " no quedó anotada");
                        }
                        Ver(rv.FallasNuevas.Count == 0, n + ": fallas nuevas"); Ver(LasDemas.Nombre("frenomano") == "Freno de mano", "nombre");
                        foreach (var m in rv.Modulos) Ver(m.Nombre != m.Tipo && m.EnTexto != m.Tipo, n + ": " + m.Tipo + " no tiene nombre");
                        Tardo.Add(n + ": " + e.Mandado.Count + " pedidos, " + reloj.ElapsedMilliseconds + " ms");
                    }
                }
            }
        }

        // Lo que se corrigió en la 0.41
        static void Correcciones()
        {
            PruebaEscucha.Espia e; Revision rv; string archivo = Modelos.ArchivoElegidos, otro = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "carscan-elegidos-" + Guid.NewGuid().ToString("N") + ".tsv");
            try
            {
                // Se eligió otra marca por error: para hablarle manda el chasis, al revisar, al leer todo y al leer el airbag. Lo elegido queda como está
                Modelos.ArchivoElegidos = otro;
                foreach (var x in new[] { "KMH|hyundai|Toyota|Hilux", "9BW|vw|Toyota|Corolla", "8AD|psa|Toyota|Etios", "8AP|fiat|Peugeot|208", "8A1|renault|Ford|Ka" })
                {
                    var p = x.Split('|'); var a = Auto(p[0], 6); Apagar(a); Modelos.Elegir(a.Ecus[0].Vin, "", p[2], p[3], "", "sedan"); var o = PruebaEscucha.Conectar(a, out e); rv = o.Revisar(delegate { }, "", ""); o.LeerCompleta(rv.MarcaAuto, 0, null, null, null); try { o.LeerAirbag(rv.MarcaAuto, null); } catch (Exception) { }
                    Ver(rv.Familia == p[1] && ModulosDb.Familia(rv.MarcaAuto) == p[1] && rv.Auto.Marca == p[2], "chasis " + p[0] + " con un " + p[2] + " elegido: le habló como " + rv.Familia + ", y quedó " + rv.Auto.Marca); NoTocoNada(e, p[1], "chasis " + p[0] + " con un " + p[2] + " elegido");
                }
                // Sin chasis, vale lo elegido. Y la Alaskan es una Nissan, salvo que el chasis diga otra cosa
                foreach (var x in new[] { "|Toyota|Hilux|toyota", "|Renault|Alaskan|nissan", "Renault (Argentina)|Renault|Alaskan|nissan", "Peugeot (Argentina)|Renault|Alaskan|psa", "Toyota (Argentina)|||toyota", "|||", "Isuzu|Chevrolet|Luv|gm" })
                { var p = x.Split('|'); string da = ModulosDb.FamiliaDe(new AutoReconocido { Marca = p[1], Modelo = p[2] }, p[0]); Ver(da == p[3], "marca para hablarle con «" + x + "»: " + da); }
            }
            finally { Modelos.ArchivoElegidos = archivo; try { System.IO.File.Delete(otro); } catch (System.IO.IOException) { } }
            // El ABS de un Peugeot nuevo que solo da sus fallas con 19 02 09. Y a los de antes, que no conocen el 19, no se les pregunta
            var n = Auto("VF3", 6); Apagar(n); var abs = n.Modulo("6AD", "68D", n.Ecus[0].Vin); abs.SinErrores = abs.Callada = true; abs.Datos["190209"] = new byte[] { 0x53, 0x21, 0x28, 0x08, 0x40, 0x31, 0x13, 0x09 }; rv = Leer(n, out e, true); var f = De(rv, "frenos");
            Ver(f != null && f.Estado == "ok" && f.Errores.Count == 2 && f.Errores[0].Codigo == "C1321" && f.Errores[1].Codigo == "C0031", "el ABS que contesta a 19 02 09: " + (f == null ? "no está" : f.Estado + " " + f.Detalle)); Ver(e.Mandado.Contains("190209"), "no probó 19 02 09");
            abs.Datos.Remove("190209"); rv = Leer(n, out e, true); f = De(rv, "frenos"); Ver(f != null && f.Contesto && f.Estado != "ok" && !f.Detalle.Contains("Sin fallas"), "el ABS que no da sus fallas de ninguna forma: " + (f == null ? "no está" : f.Estado + " " + f.Detalle));
            var v = AutoVirtual.Crear("c3"); v.Quieto = true; var c3 = PruebaEscucha.Conectar(v, out e); c3.Revisar(delegate { }, "", ""); Ver(!e.Mandado.Contains("190209"), "a un C3 de los de antes le preguntó 19 02 09"); c3.LeerCompleta("Citroën", 0, null, null, null); NoTocoNada(e, "psa", "C3");
        }

        // Uno que tiene solo el motor: no inventa nada, no da error y deja anotado a quién se le preguntó
        static void SoloElMotor()
        {
            foreach (var x in Marcas)
            {
                var p = x.Split('|'); var a = Auto(p[1], 6); Apagar(a); PruebaEscucha.Espia e; var rv = Leer(a, out e, true); string n = p[0] + ", solo el motor";
                Ver(!rv.ModulosFallo && !rv.Modulos.Exists(delegate(ModuloLeido m) { return m.Contesto; }), n + ": " + rv.ModulosPorque + " " + Tipos(rv)); Ver(rv.Vin == a.Ecus[0].Vin, n + ": chasis"); Ver(rv.Airbag == null || !rv.Airbag.Contesto, n + ": airbag");
                Ver(e.Mandado.Count < 420, n + ": " + e.Mandado.Count + " pedidos");
            }
        }

        // El motor con un largo de número y las demás con el otro
        static void Mezclados()
        {
            foreach (var x in new[] { "Renault|8A1|7|743 745 740 742 744", "Nissan|SJN|7|743 744 740", "Mitsubishi|JMB|7|743", "Mercedes|WDD|7|7E2 7E1", "Volvo|YV1|6|1DD01801 1DD01A01 1DD01631 1DD01632 1DD01638" })
            {
                var p = x.Split('|'); int prot = int.Parse(p[2]); var a = Auto(p[1], prot); Apagar(a); string f = ModulosDb.Familia(p[0]); var hay = new List<DireccionModulo>();
                foreach (var q in p[3].Split(' ')) { var d = ModulosDb.De(f).Find(delegate(DireccionModulo y) { return y.Pide == q; }); hay.Add(d); var m = a.Modulo(d.Pide, d.Contesta, a.Ecus[0].Vin).Error("U0121-00-08"); foreach (var k in ModulosDb.KmDe(f)) if (k.Pide == q && k.Entera <= 3 && k.Orden == "normal" && k.Divide == 1) m.Km(k.Pedido, 3, 88123); }
                PruebaEscucha.Espia e; var rv = Leer(a, out e, false); foreach (var d in hay) { var m = De(rv, d.Tipo); Ver(m != null && m.Estado == "ok" && m.Errores.Count == 1, p[0] + " mezclado: " + d.Tipo + " (" + d.Pide + ")"); }
                Ver(!rv.ModulosFallo && rv.Preguntadas.Exists(delegate(Preguntada y) { return y.Por.Contains(prot == 7 ? "números cortos" : "números largos"); }), p[0] + " mezclado: " + rv.ModulosPorque);
                if (p[0] != "Mercedes" && p[0] != "Mitsubishi") Ver(rv.Kms.Exists(delegate(KmLeido k) { return Math.Abs(k.Km - 88123) < 1; }), p[0] + " mezclado: sin km");
                // Y quedó hablando con el motor como siempre
                Ver(e.Mandado.FindLastIndex(delegate(string c) { return c == "ATSP" + prot; }) > e.Mandado.FindLastIndex(delegate(string c) { return c == "ATSP" + (prot == 7 ? 6 : 7); }), p[0] + " mezclado: no volvió a su línea");
            }
            var fo = Auto("8AF", 6); PruebaEscucha.Espia e2; Leer(fo, out e2, false); Ver(!e2.Mandado.Contains("ATSP7"), "a un Ford le habló con números largos");
        }

        // Una marca que la app no conoce: una sola pregunta a todas, y a las que contestan, de a una
        static void Desconocidas()
        {
            foreach (string wmi in new[] { "KPT", "JAA", "LVV", "XYZ" })
            {
                var a = Auto(wmi, 6); Apagar(a); var abs = a.Modulo("7B0", "7B8", a.Ecus[0].Vin).Error("C0035-31-09"); abs.ATodas = true; abs.Datos["22F197"] = Encoding.ASCII.GetBytes("ABS/ESC  "); var otra = a.Modulo("7C6", "7CE", ""); otra.ATodas = true; otra.Datos["22F197"] = Encoding.ASCII.GetBytes("TCM01"); a.Modulo("7A0", "7A8", "");
                PruebaEscucha.Espia e; var rv = Leer(a, out e, false); string n = "sin lista, " + wmi; var m = De(rv, "frenos"); Ver(m != null && m.Estado == "ok" && m.Errores.Count == 1 && m.Nota == "Dice llamarse «ABS/ESC»", n + ": frenos " + Tipos(rv) + " · " + rv.ModulosPorque);
                m = De(rv, LasDemas.Otra + "7CE"); Ver(m != null && m.Estado == "ok" && m.Nombre == "Otra computadora (7CE)" && m.Nota == "Dice llamarse «TCM01»", n + ": la otra " + Tipos(rv)); Ver(!rv.Modulos.Exists(delegate(ModuloLeido y) { return y.Ecu == "7A8"; }), n + ": una que no contestó a todas"); Ver(!rv.ModulosFallo, n + ": " + rv.ModulosPorque);
                // Con el motor en marcha no se les pregunta: entre ellas puede estar el airbag
                a = Auto(wmi, 6); a.Modulo("7B0", "7B8", "").ATodas = true; rv = Leer(a, out e, false); Ver(!e.Mandado.Contains("1901FF") && !rv.ModulosFallo, n + ": preguntó a todas en marcha");
            }
            // El airbag que aparece así queda como airbag, y las de la llave no se tocan
            var b = Auto("KPT", 6); Apagar(b); var ab = b.Modulo("7D2", "7DA", ""); ab.ATodas = true; ab.Datos["22F197"] = Encoding.ASCII.GetBytes("SRS AIRBAG"); PruebaEscucha.Espia e3; var r2 = Leer(b, out e3, false); Ver(r2.Airbag != null && r2.Airbag.Estado == "ok" && !r2.Modulos.Exists(delegate(ModuloLeido y) { return y.Ecu == "7DA"; }), "airbag encontrado");
            b = Auto("KMH", 6); Apagar(b); var ll = b.Modulo("7A5", "7AD", ""); ll.ATodas = true; b.Modulo("7D1", "7D9", "").ATodas = true; Leer(b, out e3, false); Ver(ll.Veces == 0, "le habló a la llave");
            // En las que la cuenta no sirve, no se pregunta a todas
            b = Auto("WBA", 6); Apagar(b); Leer(b, out e3, false); Ver(!e3.Mandado.Contains("1901FF"), "a un BMW le preguntó a todas");
        }

        // Las que no entienden la pregunta de ahora y sí la de antes
        static void DeAntes()
        {
            foreach (var p in new[] { "1800FF00", "1802FF00", "17FF00" })
            {
                var a = Auto("KMH", 6); Apagar(a); var m = a.Modulo("7D1", "7D9", ""); m.SinErrores = true; m.Datos[p] = p[1] == '8' ? new byte[] { 1, 0x40, 0x35, 0x60 } : new byte[0]; if (p == "17FF00") { m.Datos.Remove(p); m.Datos["17FF00"] = null; m.Datos.Remove("17FF00"); m.Kwp = true; m.Errores.Add("C0035-60"); }
                PruebaEscucha.Espia e; var rv = Leer(a, out e, false); var f = De(rv, "frenos"); Ver(f != null && f.Estado == "ok" && f.Errores.Count == 1 && f.Errores[0].Codigo == "C0035", "como antes, " + p + ": " + (f == null ? "nada" : f.Estado + " " + f.Detalle));
            }
            // Toyota de 2006 a 2013: 13 81. Con una falla, sin ninguna, y una respuesta que no cierra (no se inventa nada)
            foreach (var x in new[] { "1,82,113|1", "0|0", "2,82,113,82,114|2", "3,82,113|-1" })
            {
                var q = x.Split('|'); var a = Auto("8AJ", 6); Apagar(a); foreach (var y in new[] { "7B0|7B8", "7A1|7A9", "7C0|7C8" }) { var z = y.Split('|'); var m = a.Modulo(z[0], z[1], ""); m.SinErrores = true; m.Datos["1381"] = Array.ConvertAll(q[0].Split(','), byte.Parse); }
                PruebaEscucha.Espia e; var rv = Leer(a, out e, false); foreach (var t in new[] { "frenos", "direccion", "tablero" }) { var f = De(rv, t); int n = int.Parse(q[1]); Ver(f != null && (n < 0 ? f.Contesto && f.Estado != "ok" : f.Estado == "ok" && f.Errores.Count == n && (n == 0 || (f.Errores[0].Codigo == "C1271" && f.Errores[0].Info != null))), "Toyota con 13 81, " + x + ", " + t + ": " + (f == null ? "nada" : f.Estado + " " + f.Detalle)); }
            }
        }

        // Ford y Mazda por los contactos 3 y 11: se escucha antes, y se habla a la velocidad que va. Si no se oye nada, no se habla
        static void SegundaLinea()
        {
            foreach (var x in new[] { "8AF|125|720 726 733", "3FA|500|760 730 716", "JM1|125|720 733", "8AF|0|720" })
            {
                var p = x.Split('|'); int va = int.Parse(p[1]); var a = Auto(p[0], 6); a.SegundaVa = va; if (va > 0) a.Manda("ms" + va, "433", 100, 1, 2, 3, 4); string f = ModulosDb.Familia(Vin.Fabricante(p[0])); var l = new List<ModuloVirtual>(); var ds = new List<DireccionModulo>();
                foreach (var q in p[2].Split(' ')) { var d = ModulosDb.De(f).Find(delegate(DireccionModulo y) { return y.Pide == q; }); ds.Add(d); var m = a.Modulo(d.Pide, d.Contesta, a.Ecus[0].Vin); m.Segunda = true; l.Add(m); }
                PruebaEscucha.Espia e; var rv = Leer(a, out e, true); string n = "3 y 11, " + x;
                if (va == 0) { Ver(!e.Mandado.Contains("STP53") && l[0].Veces == 0, n + ": habló sin haber oído nada"); continue; }
                foreach (var d in ds) { var m = De(rv, d.Tipo); Ver(m != null && m.Estado == "ok", n + ": " + d.Tipo); } Ver(rv.Preguntadas.Exists(delegate(Preguntada y) { return y.Por == "por los contactos 3 y 11"; }) && !rv.ModulosFallo, n + ": " + rv.ModulosPorque);
                int oyo = e.Mandado.IndexOf("STM"), hablo = e.Mandado.IndexOf("STP53"); Ver(oyo >= 0 && hablo > oyo, n + ": no escuchó antes de hablar"); Ver(e.Mandado.Contains("STPBR500000") == (va == 500), n + ": velocidad");
                // Con un adaptador común no se llega: ni se intenta
                a = Auto(p[0], 6); a.SegundaVa = va; Leer(a, out e, false); Ver(!e.Mandado.Exists(delegate(string c) { return c.StartsWith("ST", StringComparison.Ordinal) && c != "STI"; }), n + ": comandos del chip a uno común");
            }
        }

        // El motor anota algo mientras se les pregunta: la app lo ve y lo dice. Y si ya estaba, no dice nada
        static void Aparecidas()
        {
            var a = Auto("9BW", 6); Apagar(a); var fr = a.Modulo("713", "77D", ""); a.Ecus[0].Pendientes.Add("P0101"); PruebaEscucha.Espia e; var rv = Leer(a, out e, false); Ver(rv.FallasNuevas.Count == 0, "una que ya estaba salió como nueva");
            a = Auto("9BW", 6); Apagar(a); a.Modulo("713", "77D", ""); a.Stn = false; var o = PruebaEscucha.Conectar(a, out e); int antes = 0; rv = o.Revisar(delegate(string s, int n) { if (s.Contains("computadora") && antes++ == 2) a.Ecus[0].Guardados.Add("U0121"); }, "", "");
            Ver(rv.FallasNuevas.Count == 1 && rv.FallasNuevas[0] == "U0121" && rv.Hallazgos.Exists(delegate(Hallazgo h) { return (h.Titulo + h.Detalle).Contains("U0121"); }), "no avisó que el motor anotó una falla: " + string.Join(",", rv.FallasNuevas.ToArray()));
        }

        // Con una falla en cada una: todas salen con su nombre, cada una tiene qué revisar, y ninguna se confunde con otra
        static void ConFallas()
        {
            foreach (var tipo in LasDemas.Orden)
            {
                DireccionModulo d = null; string wmi = ""; foreach (var x in Marcas) { var p = x.Split('|'); if (d != null || p[2].Length == 0 || p[2] == "psa" /* ahí las 7xx van por otros contactos */ || !ModulosDb.De(p[2]).Exists(delegate(DireccionModulo y) { return y.Tipo == "frenos" && y.Pide.Length == 3; })) continue; d = ModulosDb.De(p[2]).Find(delegate(DireccionModulo y) { return y.Tipo == tipo && !y.Otra && Corta(y) && y.Pide.Length == 3 && y.Pide[0] == '7'; }); if (d != null) wmi = p[1]; } if (d == null) continue;
                var fr = ModulosDb.De(d.Familia).Find(delegate(DireccionModulo y) { return y.Tipo == "frenos" && y.Pide.Length == 3; }); var a = Auto(wmi, 6); Apagar(a); a.Modulo(fr.Pide, fr.Contesta, a.Ecus[0].Vin); a.Modulo(d.Pide, d.Contesta, a.Ecus[0].Vin).Error("P1999-00-09"); PruebaEscucha.Espia e; var rv = Leer(a, out e, false);
                string n = ModulosDb.Nombre(tipo); var h = rv.Hallazgos.Find(delegate(Hallazgo y) { return y.Titulo == n + ": 1 falla"; }); Ver(h != null && h.Nivel == (LasDemas.DeSeguridad(tipo) ? "problema" : "atencion"), tipo + " con una falla: " + (h == null ? "no sale" : h.Nivel));
                var q = Informe.QueRevisar(rv); Ver(q.Exists(delegate(string y) { return y.StartsWith(n + ": ", StringComparison.Ordinal); }) && !q.Exists(delegate(string y) { return y.Contains("alternador") || y.Contains("prueben la batería"); }), tipo + ": qué revisar: " + string.Join(" / ", q.ToArray()));
                var r = Repaso.De(rv); int van = 0; foreach (var t in r.Tarjetas) foreach (var c in t.Cosas) { van++; Ver(c.Codigo == "P1999" && c.Texto.StartsWith("Está en: " + n + ". ", StringComparison.Ordinal), tipo + ": " + t.Id + " dice «" + c.Titulo + ". " + c.Texto + "»"); } Ver(van == 1, tipo + ": " + van + " cosas para mirar");
                var b = r.Buscar("bateria"); Ver(b == null || !b.Bien.Texto.Contains("P1999"), tipo + ": la batería de 12 V dice «" + (b == null ? "" : b.Bien.Texto) + "»");
            }
        }

        // Un código de carrocería que no está en ninguna lista no es del airbag, lo diga la computadora que lo diga. Y el que sí es del airbag, sí
        static void NoEsElAirbag()
        {
            foreach (var t in new[] { "caja", "carroceria", "frenomano", "radio", "climatizador" }) foreach (string estado in new[] { "08", "09" })
            {
                var a = Auto("9BW", 6); Apagar(a); a.Modulo("713", "77D", a.Ecus[0].Vin); var d = ModulosDb.De("vw").Find(delegate(DireccionModulo x) { return x.Tipo == t; }); a.Modulo(d.Pide, d.Contesta, a.Ecus[0].Vin).Error("B1234-00-" + estado); PruebaEscucha.Espia e; var rv = Leer(a, out e, false);
                var r = Repaso.De(rv); var c = r.Buscar("airbag"); Ver(c == null || c.Cosas.Count == 0, "B1234 en " + t + " (" + estado + ") salió como del airbag"); Ver(rv.Juntos().Exists(delegate(CodigoJunto j) { return j.Codigo == "B1234"; }), "B1234 en " + t + " se perdió");
            }
            var b = Auto("9BW", 6); Apagar(b); b.Modulo("713", "77D", b.Ecus[0].Vin); var ab = ModulosDb.De("vw").Find(delegate(DireccionModulo x) { return x.Tipo == "airbag"; }); b.Modulo(ab.Pide, ab.Contesta, b.Ecus[0].Vin).Error("B1234-00-09"); PruebaEscucha.Espia e2; var v = Leer(b, out e2, false);
            var q = Repaso.De(v).Buscar("airbag"); Ver(q != null && q.Cosas.Count == 1, "una falla que dio el airbag no salió en su tarjeta");
        }

        // El código del motor (Volkswagen) y su número de serie (por la norma): salen si tienen sentido, y el de serie no queda entero en lo que se guarda
        static void DelMotor()
        {
            foreach (var x in new[] { "CFZA|CFZA", "CFZ |CFZ", "CF|", "AAAA|", "C1ZA|", "\0\0\0\0|", "CFZAB|" })
            {
                var p = x.Split('|'); var a = Auto("9BW", 6); Apagar(a); a.Modulo("713", "77D", a.Ecus[0].Vin); a.Modulo("7E0", "7E8", a.Ecus[0].Vin).Datos["22F1AD"] = Encoding.ASCII.GetBytes(p[0]); PruebaEscucha.Espia e; var rv = Leer(a, out e, false);
                Ver(rv.CodigoMotor == p[1], "código del motor «" + p[0] + "»: dio «" + rv.CodigoMotor + "»"); Ver(Reporte.Uso(rv).Filas.Exists(delegate(Renglon r) { return r.Nombre == "Código del motor" && r.Valor == p[1]; }) == (p[1].Length > 0), "código del motor «" + p[0] + "» en el informe");
            }
            var s = Auto("8AJ", 6); Apagar(s); s.Ecus[0].Serie = "1KDU765432109"; var reg = new Registrador(); reg.EmpezarConexion("prueba", false); s.DemoraMs = 0; var o = new Obd(new CanalRegistrado(new CanalVirtual(s), reg)); o.Conectar(null); reg.Conectado("prueba"); var v = o.Revisar(null, "", ""); reg.Nota("Revisión terminada: prueba");
            Ver(v.SerieMotor == "1KDU765432109", "serie del motor: " + v.SerieMotor); string f = System.IO.Path.GetTempFileName(); reg.Guardar(f); string t = System.IO.File.ReadAllText(f); int en = t.IndexOf("090D", StringComparison.Ordinal);
            Ver(en > 0 && t.IndexOf("31 4B 44", en, StringComparison.Ordinal) > 0 && !t.Contains("37 36 35") && !t.Contains("33 32 31") && !t.Contains("765432"), "la serie del motor quedó en lo guardado");
            var r2 = new Obd(new CanalRepetido(f)); r2.Conectar(null); var v2 = r2.Revisar(null, "", ""); System.IO.File.Delete(f); Ver(v2.SerieMotor == "" && !v2.ModulosFallo && v2.Lectura.Nivel == v.Lectura.Nivel, "lo guardado no abre igual: " + v2.SerieMotor + " " + v2.ModulosPorque + " " + v2.Lectura.Nivel);
        }

        // Todos los lugares de km, uno por uno, en un auto de esa marca
        static void Kilometros_()
        {
            int van = 0; foreach (var k in ModulosDb.Kms)
            {
                if (k.Pide.Length == 6 || GuionPuente.Es50(k.Pide) || k.Familia == "mg") continue; string wmi = null; foreach (var x in Marcas) if (x.EndsWith("|" + k.Familia, StringComparison.Ordinal) && wmi == null) wmi = x.Split('|')[1];
                bool corta = k.Pide.Length == 3 || k.Pide.IndexOf(':') == 3; var a = Auto(wmi, corta ? 6 : 7); Apagar(a); if (!corta && a.Ecus[0].Id == k.Contesta) { } var m = a.Modulo(k.Pide, k.Contesta, a.Ecus[0].Vin); int largo = k.Entera > 0 ? k.Entera : k.Desde + k.LargoMax; var d = new byte[largo]; long crudo = (long)Math.Round(123456 * k.Divide / k.Multiplica); if (k.LargoMax > k.Largo && k.Familia == "vw") crudo = 123456;
                for (int i = 0; i < k.LargoMax; i++) d[k.Desde + (k.Orden == "reves" ? i : k.LargoMax - 1 - i)] = (byte)(crudo >> (8 * i) & 255); if (k.Unidad == "byte") d[0] = 1; m.Datos[k.Pedido] = d;
                PruebaEscucha.Espia e; var rv = Leer(a, out e, false); van++; Ver(rv.Kms.Exists(delegate(KmLeido y) { return y.Ficha == k.Id && Math.Abs(y.Km - 123456) <= 30; }), "km " + k.Id + ": no lo leyó · " + Tipos(rv) + " · " + rv.ModulosPorque);
            }
            Tardo.Add(van + " lugares de km");
        }

        // Cosas que salen mal en el medio
        static void Roturas()
        {
            // El auto empieza a moverse
            var a = Auto("8AJ", 6); foreach (var d in ModulosDb.De("toyota")) if (Corta(d) && !d.Otra) a.Modulo(d.Pide, d.Contesta, ""); PruebaEscucha.Espia e; var o = PruebaEscucha.Conectar(a, out e); int van = 0; var rv = o.Revisar(delegate(string s, int n) { if (s.StartsWith("Preguntándoles a las demás", StringComparison.Ordinal) && ++van == 4) a.Ecus[0].Pids[0x0D] = new byte[] { 20 }; }, "", "");
            Ver(rv.ModulosFallo && rv.ModulosPorque.Contains("se estaba moviendo") && De(rv, "frenos") != null, "andando: " + rv.ModulosPorque);
            // Sacan el contacto
            a = Auto("8AJ", 6); foreach (var d in ModulosDb.De("toyota")) if (Corta(d) && !d.Otra) a.Modulo(d.Pide, d.Contesta, ""); o = PruebaEscucha.Conectar(a, out e); van = 0; rv = o.Revisar(delegate(string s, int n) { if (s.StartsWith("Preguntándoles a las demás", StringComparison.Ordinal) && ++van == 3) a.SinContacto = true; }, "", "");
            Ver(rv.ModulosFallo && De(rv, "frenos") != null && De(rv, "frenos").Estado == "ok" && rv.FallasNuevas.Count == 0, "sin contacto: " + rv.ModulosPorque);
            // Se desenchufa
            a = Auto("8AJ", 6); foreach (var d in ModulosDb.De("toyota")) if (Corta(d) && !d.Otra) a.Modulo(d.Pide, d.Contesta, ""); o = PruebaEscucha.Conectar(a, out e); van = 0; string que = ""; try { rv = o.Revisar(delegate(string s, int n) { if (s.StartsWith("Preguntándoles a las demás", StringComparison.Ordinal) && ++van == 3) a.Desenchufado = true; }, "", ""); que = rv.ModulosPorque; } catch (Exception ex) { que = ex.Message; }
            Ver(que.Length > 0, "desenchufado: «" + que + "»");
            // Un clon al que le faltan comandos
            a = Auto("8AJ", 6); a.Clon = true; a.Modulo("7B0", "7B8", ""); rv = Leer(a, out e, false); Ver(rv.ModulosPorque.Contains("adaptador no puede"), "clon: " + rv.ModulosPorque);
        }

        public static string Todo() { return Todo(0); }
        public static string Todo(int cual)
        {
            mal = new List<string>(); Tardo.Clear();
            var l = new Action[] { TodasLasMarcas, SoloElMotor, Mezclados, Desconocidas, DeAntes, SegundaLinea, Aparecidas, Kilometros_, Roturas, DelMotor, NoEsElAirbag, ConFallas, Correcciones };
            for (int i = 0; i < l.Length; i++)
            {
                if (cual > 0 && cual != i + 1) continue; var reloj = System.Diagnostics.Stopwatch.StartNew();
                try { l[i](); } catch (Exception ex) { mal.Add(l[i].Method.Name + ": " + ex.Message + " " + (ex.StackTrace ?? "").Split('\n')[0]); }
                Tardo.Add(l[i].Method.Name + " " + reloj.ElapsedMilliseconds + " ms");
            }
            return string.Join("; ", mal.ToArray());
        }
    }
}

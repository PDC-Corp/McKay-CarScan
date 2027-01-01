// MCKAY CARSCAN - Pruebas de escuchar al auto, del modo aprender, de los Fiat viejos y de las marcas que se hablan distinto. No va en la app.
// Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE).

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace McKayCarScan
{
    public static class PruebaEscucha
    {
        static List<string> mal;
        static void Ver(bool bien, string que) { if (!bien) mal.Add(que); }

        // Anota todo lo que se le manda a un auto virtual que sabe mostrar lo que pasa por la red
        public class Espia : ICanal
        {
            readonly CanalVirtual c; public readonly List<string> Mandado = new List<string>();
            public Espia(AutoVirtual a) { a.DemoraMs = 0; c = new CanalVirtual(a); }
            public string Descripcion { get { return "espía"; } }
            public bool Termino { get { return c.Termino; } }
            public bool EsVirtual { get { return false; } }
            public bool EsRegistro { get { return false; } }
            public bool EsSimulado { get { return true; } }
            public void Abrir() { }
            public void Dispose() { }
            public string Vaciar() { return c.Vaciar(); }
            public void Escribir(string t) { Mandado.Add(t == " " ? "(espacio)" : t.Trim()); c.Escribir(t); }
            public string LeerHastaPrompt(int ms) { return c.LeerHastaPrompt(ms); }
        }

        internal static Obd Conectar(AutoVirtual a, out Espia e) { e = new Espia(a); var o = new Obd(e); o.Conectar(null); return o; }
        static string V(EscuchaLeida e, string dato) { foreach (var d in e.Datos) if (d.Senal.Dato == dato) return d.Texto; return "-"; }
        static string Num(double n) { return double.IsNaN(n) ? "-" : n.ToString("0.###", CultureInfo.InvariantCulture); }

        // De a uno: los lugares de cada dato contra cuentas hechas a mano
        static void Lugares()
        {
            foreach (var x in new[] { "7|16@0|1234|1234", "23|28@0|0000123456700000|1234567", "0|24@1|563412|123456", "40|20@1|00000000005634F2|23456", "11|20@0|0A1B2C3D|B2C3D", "3|1@0|08|1", "3|1@0|F7|0", "55|8@0|00000000000042|42" })
            {
                var p = x.Split('|', '@'); ulong v; var d = Elm.Hex(p[3]);
                bool ok = SenalRed.Bits(d, int.Parse(p[0]), int.Parse(p[1]), p[2] == "1", out v);
                Ver(ok && v.ToString("X").TrimStart('0') == p[4].TrimStart('0'), "lugar " + x + " dio " + v.ToString("X"));
            }
            ulong w; Ver(!SenalRed.Bits(new byte[2], 23, 8, false, out w), "un dato que no entra en el mensaje");
            // Los km que mandaron autos de verdad: Mégane III 2010, Leaf, 370Z 2010, Camry 2010 y Volt
            foreach (var x in new[] { "renault|5D7|00000186A000A000|", "nissan|5C5|44004C9C0000000C|19612", "nissan|5C5|44FFFFFF0000000C|", "gm|120|0064D3C1|103247.02", "hyundai|4F0|0000000000D20400|123.4", "psa|552|001B4C0010|", "psa|552|001B4C0001869F00|99999", "psa|54E|000F1200B3FD0000|4607.7", "psa|54E|000F12FFFFFF0000|" })
            {
                var p = x.Split('|'); var c = new CapturaRed(); for (int i = 0; i < 3; i++) c.Sumar(p[1] + p[2] + "\r", false);
                var l = MensajesDb.Km(c, p[0], "", 0); string dio = l.Count == 1 ? l[0].Valor.ToString("0.##", CultureInfo.InvariantCulture) : l.Count == 0 ? "" : "varios";
                if (p[0] == "renault") Ver(l.Count == 1 && l[0].Valor > 1, "km de Renault: " + dio); else Ver(dio == p[3], "km por la red " + x + " dio " + dio);
            }
            // En Ford hay dos formas de leer el mismo mensaje: si las dos dan un número creíble, no se elige ninguna
            var f = new CapturaRed(); for (int i = 0; i < 3; i++) f.Sumar("4300001F2440186A01\r", false);
            Ver(MensajesDb.Km(f, "ford", "", 0).Count == 0, "km de Ford que se pueden leer de dos formas");
            // Los renglones raros y el que queda por la mitad al frenar
            var r = new CapturaRed(); bool lleno = r.Sumar("412 18 00 00 00 00 3C 02 00\r4121800000000003C\r\rBUFFER FULL\r4121800000000\rSTOPPED\r", false);
            Ver(lleno && r.Llenos == 1 && r.De("412").Veces == 1, "renglones cortados (" + r.De("412").Veces + " veces, llenos " + r.Llenos + ")");
        }

        static void C3()
        {
            Espia x; var a = AutoVirtual.Crear("c3"); var o = Conectar(a, out x);
            var rv = o.Revisar(null, "", ""); int desde = x.Mandado.Count;
            var e = o.Escuchar(rv.Familia, null, null);
            Ver(rv.Auto.Titulo == "Citroën C3 2016" && rv.Familia == "psa", "C3 reconocido: " + rv.Auto.Titulo);
            Ver(e.Estado == "ok" && e.Capturas.Count == 1 && e.Principal.Red == "500" && e.Distintos == a.Red.Count, "C3: " + e.Titulo);
            string v = V(e, "engine_coolant_temperature") + " " + V(e, "powertrain_state_cabin_side") + " " + V(e, "fuel_level") + " " + V(e, "parking_brake_switch") + " " + V(e, "driver_door") + " " + V(e, "low_beam_state") + " " + V(e, "mil_lamp_steady_request") + " " + V(e, "battery_state_of_charge");
            Ver(v == "21 °C - 27,0 L Puesto Cerrada Apagadas Apagada -", "C3 traducido: " + v);
            Ver(e.Km.Count == 0 && V(e, "odometer") == "-", "C3: el reloj no son km");
            Ver(e.Chasis == "935SLNFP0GB500123", "C3: chasis de la red «" + e.Chasis + "»");
            // Mientras escucha no sale nada para el auto: solo comandos del adaptador
            var malos = x.Mandado.GetRange(desde, x.Mandado.Count - desde).FindAll(delegate(string c) { return !c.StartsWith("AT", StringComparison.Ordinal) && !c.StartsWith("ST", StringComparison.Ordinal) && c != "(espacio)" && c != "0100"; });
            int cien = x.Mandado.GetRange(desde, x.Mandado.Count - desde).FindAll(delegate(string c) { return c == "0100"; }).Count;
            Ver(malos.Count == 0 && cien == 1, "al escuchar se mandó " + string.Join(" ", malos.ToArray()) + " y " + cien + " veces 0100");
            // Y el adaptador queda como estaba
            Ver(!o.AdaptadorSucio && o.LeerPidMotor(5) != null && o.LeerPidMotor(5).Valor == 21 && o.LeerCodigos("03", "Guardado").Count == 0, "después de escuchar, el motor sigue contestando");
            // Se corta por la mitad y también queda bien
            int n = 0; e = o.Escuchar(rv.Familia, delegate { return ++n > 3; }, null);
            Ver(o.LeerPidMotor(5) != null && !o.AdaptadorSucio, "cortar la escucha por la mitad");
        }

        // El adaptador que no da abasto: tiene que partir la tanda y no perderse ningún mensaje
        static void MuchoTrafico()
        {
            var a = AutoVirtual.Crear("c3"); a.Red.Clear(); Espia x;
            for (int i = 0; i < 90; i++) a.Manda("500", (0x100 + i * 2).ToString("X3"), 10, 1, 2, 3, 4, 5, 6, 7, i);
            var o = Conectar(a, out x); var e = o.Escuchar("psa", null, null);
            Ver(e.Distintos == 90 && e.Principal.Llenos > 0, "mucho tráfico: " + e.Distintos + " de 90, se llenó " + (e.Principal == null ? 0 : e.Principal.Llenos) + " veces");
        }

        static void OtrosAdaptadores()
        {
            Espia x; var o = Conectar(AutoVirtual.Crear("cruze"), out x); var rv = o.Revisar(null, "", "");
            var k = rv.Kms.Find(delegate(KmLeido y) { return y.Lugar == "red"; });
            Ver(k != null && Math.Abs(k.Km - 103240) < 1 && k.Certeza == "dudoso" && rv.Km.Resultado == "nosesabe", "Cruze: km por la red " + (k == null ? "no" : Num(k.Km)) + " " + rv.Km.Resultado);
            var e = o.Escuchar(rv.Familia, null, null); Ver(e.Estado == "ok" && e.Distintos == 3, "adaptador común: " + e.Titulo);
            Ver(o.LeerPidMotor(5) != null, "adaptador común: sigue contestando");
            foreach (var p in new[] { "103240||nosesabe", "103500|103500|nosesabe", "60000|60000|revisar", "150000|150000|revisar" })
            {
                var t = p.Split('|'); rv = Leer(AutoVirtual.Crear("cruze"), t[1]);
                Ver(rv.Km.Resultado == t[2], "Cruze con " + t[1] + " anotado: " + rv.Km.Resultado + " · " + rv.Km.Titulo);
            }
            // La red dice lo mismo que el tablero: eso no confirma nada, pero si además el motor tiene más, se nota
            var a = AutoVirtual.Crear("cruze"); a.Ecus[0].Pids[0xA6] = new byte[] { 0, 0x18, 0x6A, 0x05 }; rv = Leer(a, ""); Ver(rv.Km.Resultado == "revisar" || rv.Km.Resultado == "nocoincide", "Cruze con más km en el motor: " + rv.Km.Resultado);
            a.Ecus[0].Pids[0xA6] = new byte[] { 0, 0x0F, 0xC0, 0xD0 }; rv = Leer(a, ""); Ver(rv.Km.Resultado == "coincide", "Cruze con los mismos km en el motor: " + rv.Km.Resultado + " " + rv.Km.Detalle);
            // Un clon sin los comandos: no puede, y lo dice
            a = AutoVirtual.Crear("c3"); a.Stn = false; a.Clon = true; o = Conectar(a, out x); e = o.Escuchar("psa", null, null);
            Ver(e.Estado == "nopuede" && o.LeerPidMotor(5) != null, "clon: " + e.Estado + " " + e.Titulo);
            // Un auto que no deja salir nada
            a = AutoVirtual.Crear("sano"); a.Stn = true; o = Conectar(a, out x); e = o.Escuchar("vw", null, null);
            Ver(e.Estado == "silencio" && e.Porque.Length > 0 && o.LeerPidMotor(5) != null, "auto callado: " + e.Estado);
        }
        static Revision Leer(AutoVirtual a, string km) { Espia x; return Conectar(a, out x).Revisar(null, "", km); }

        static void Aprender()
        {
            var s = new Sesion(); s.Conectar("virtual", "c3").Esperar(60000); s.Revisar("", "", "").Esperar(60000);
            var t = s.AprenderPaso("freno", 0, ""); t.Esperar(60000); Ver(t.Error != null, "aprender sin haber escuchado: tiene que avisar");
            s.Escuchar().Esperar(60000);
            foreach (var x in new[] { "freno|412.1 20|si", "puerta|412.7 08|si", "luces|612.2 02|si", "manofreno|412.1 28|si", "reversa|412.1 04|si", "baul|412.7 80|si", "volante|305.1 07|si", "embrague||no" })
            {
                var p = x.Split('|');
                for (int i = 0; i < 3; i++) { t = s.AprenderPaso(p[0], i, ""); t.Esperar(60000); if (t.Error != null) mal.Add("aprender " + p[0] + ": " + t.Error); }
                var c = s.Aprende.Cambios; string dio = c.Count == 0 ? "" : c[0].Id + "." + c[0].Byte + " " + c[0].Cuales.ToString("X2");
                Ver(dio == p[1] && s.Aprende.Acerto == (p[2] == "si"), "aprender " + p[0] + ": dio «" + dio + "», acertó " + s.Aprende.Acerto + " (" + s.Aprende.Titulo + ")");
            }
            Ver(s.Aprendido.Count == 8 && Sesion.ResumenDe(s.Ultima, null, s.Escucha, s.Aprendido).Contains("APRENDIDO: El pedal de freno: coincide con el diccionario · mensaje 412, byte 1: 18 → 38"), "lo aprendido queda en el resumen");
            s.OlvidarAuto(); Ver(s.Escucha == null && s.Aprende == null && s.Aprendido.Count == 0, "pasar a otro auto borra lo escuchado"); s.Desconectar();
        }

        // Se guarda, se abre de nuevo y tiene que dar lo mismo. Y el chasis, que también pasa por la red, tiene que quedar tapado
        static void Guardar(string carpeta)
        {
            foreach (var id in new[] { "c3", "cruze", "palio", "punto" })
            {
                var s = new Sesion { SegundosEnVivo = 1 }; s.Conectar("virtual", id).Esperar(60000); s.Revisar("", "", "").Esperar(60000);
                var t = s.LeerCompletaYGuardar(carpeta); t.Esperar(120000); var c = t.Resultado as LecturaCompleta;
                if (c == null || c.Archivo.Length == 0) { mal.Add(id + ": no se guardó " + t.Error); continue; }
                Ver(c.Corte.Length == 0 && c.Mal.Count == 0 && c.Partes.Exists(delegate(ParteLeida p) { return p.Nombre.StartsWith("Lo que las computadoras", StringComparison.Ordinal) && p.Estado == "ok"; }), id + ": lectura completa " + c.Titulo + " " + c.Texto);
                string como = Como(s); s.Desconectar();
                string todo = File.ReadAllText(c.Archivo, Encoding.UTF8), junto = todo.Replace(" ", "");
                if (id == "c3") Ver(todo.Contains("4B24730303030303030") && !junto.Contains("30303530303132") && !junto.Contains("35303031") && !todo.Contains("B500123") && todo.Contains("SE ESCUCHÓ AL AUTO"), "C3: el chasis de la red sale tapado");
                var r = new Sesion(); t = r.Conectar("registro", c.Archivo); t.Esperar(60000); if (t.Error != null) { mal.Add(id + ": no abre: " + t.Error); continue; }
                r.Revisar("", "", "").Esperar(60000); t = r.Escuchar(); t.Esperar(60000);
                Ver(t.Error == null && Como(r) == como, id + ": al abrirla de nuevo dio «" + (t.Error ?? Como(r)) + "» y era «" + como + "»");
                t = r.AprenderPaso("freno", 0, ""); t.Esperar(60000); Ver(t.Error != null && t.Error.StartsWith("Esto es una lectura guardada", StringComparison.Ordinal), id + ": aprender con una lectura guardada");
                r.Desconectar();
            }
            // Una lectura de antes, que no tiene la escucha: lo dice, y no inventa
            var v = new Sesion(); v.Conectar("virtual", "c3").Esperar(60000); v.Revisar("", "", "").Esperar(60000); string f = v.GuardarRegistro(carpeta); v.Desconectar();
            v = new Sesion(); v.Conectar("registro", f).Esperar(60000); v.Revisar("", "", "").Esperar(60000); var q = v.Escuchar(); q.Esperar(60000);
            foreach (var x in new[] { "frenos", "direccion" }) Ver(v.Ultima.Modulos.Exists(delegate(ModuloLeido m) { return m.Tipo == x && m.Kwp && m.Estado == "ok" && m.Detalle == "Sin fallas"; }), "C3 guardado y abierto de nuevo: " + x);
            Ver(v.Escucha != null && v.Escucha.Estado == "notiene", "lectura sin escucha: " + (v.Escucha == null ? q.Error : v.Escucha.Estado)); v.Desconectar();
        }
        static string Como(Sesion s)
        {
            var e = s.EscuchaDelAuto; var l = new List<string>(); if (e == null) return "(sin escuchar)";
            foreach (var d in e.Datos) if (d.Senal.Grupo != "vivo") l.Add(d.Id + "=" + d.Texto);
            foreach (var k in s.Ultima.Kms) l.Add(k.Lugar + ":" + k.Km.ToString("0", CultureInfo.InvariantCulture));
            return e.Estado + " " + e.Distintos + " " + string.Join(" ", l.ToArray()) + " " + s.Ultima.Km.Resultado;
        }

        // El Palio: motor por la línea vieja, sin chasis. Recién se le preguntan los km cuando la persona dice qué auto es
        static void Palio()
        {
            string antes = Modelos.ArchivoElegidos, f = Path.GetTempFileName(); Modelos.ArchivoElegidos = f; Modelos.OlvidarElegidosDeRegistro();
            try
            {
                var s = new Sesion(); s.Conectar("virtual", "palio-km").Esperar(60000); s.Revisar("", "", "").Esperar(60000);
                Ver(s.Ultima.Vin == "" && s.Ultima.Familia == "" && s.Ultima.Kms.Count == 0 && !s.FaltaPreguntar, "Palio sin elegir: fam «" + s.Ultima.Familia + "»");
                Modelos.Elegir("", "", "Fiat", "Palio", "", ""); s.Completar("", "156640", "");
                Ver(s.FaltaPreguntar, "Palio: al elegirlo falta preguntarle"); var t = s.PreguntarAhora(); t.Esperar(60000);
                var k = s.Ultima.Kms.Find(delegate(KmLeido x) { return x.Lugar == "motor"; });
                Ver(t.Error == null && k != null && Math.Abs(k.Km - 156620.5) < 0.1 && k.Certeza == "dudoso" && !s.Ultima.ModulosFallo && !s.FaltaPreguntar, "Palio: km del motor " + (k == null ? "no " + t.Error + " " + s.Ultima.ModulosPorque : Num(k.Km)));
                k = s.Ultima.Kms.Find(delegate(KmLeido x) { return x.Lugar == "tablero"; }); Ver(k != null && k.Km == 156635 && k.Certeza == "probable" && !s.Ultima.Kms.Exists(delegate(KmLeido x) { return x.Lugar == "red"; }), "Palio: km del tablero " + (k == null ? "no" : Num(k.Km) + " " + k.Certeza));
                Ver(s.Ultima.Km.Resultado == "coincide", "Palio: " + s.Ultima.Km.Resultado + " " + s.Ultima.Km.Certeza);
                s.Completar("", "40000", ""); Ver(s.Ultima.Km.Resultado == "nocoincide", "Palio con 40.000 en el tablero y 156.635 por la red: " + s.Ultima.Km.Resultado);
                s.Ultima.Kms.RemoveAll(delegate(KmLeido x) { return x.Lugar == "tablero"; }); s.Completar("", "40001", ""); Ver(s.Ultima.Km.Resultado == "revisar" && s.Ultima.Km.Nivel == "atencion", "Palio con 40.001: un dato sin confirmar no alcanza para acusar (" + s.Ultima.Km.Resultado + ")");
                s.Escuchar().Esperar(60000); Ver(s.Escucha.Estado == "ok" && s.Escucha.Principal.Red == "50" && V(s.Escucha, "driver_door") == "Cerrada" && V(s.Escucha, "refrigerante") == "28 °C" && V(s.Escucha, "voltaje") == "12,3 V", "Palio: red de 50 " + s.Escucha.Titulo);
                Ver(s.Obd.LeerPidMotor(5) != null, "Palio: después de escuchar el motor sigue contestando"); s.Desconectar();
                // Si el motor no quiere hablar a solas, la revisión vale igual
                var a = AutoVirtual.Crear("palio-km"); a.Modulos.Clear(); a.Red.Clear(); Espia e; var o = Conectar(a, out e); var rv = o.Revisar(null, "", "87500");
                Ver(rv.Kms.Count == 0 && !rv.ModulosFallo && o.LeerPidMotor(5) != null, "Palio que no da los km: " + rv.ModulosPorque);
                Ver(PruebaModulos.NoEsLeer(e.Mandado) == "", "Palio: se mandó " + PruebaModulos.NoEsLeer(e.Mandado));
            }
            finally { Modelos.ArchivoElegidos = antes; Modelos.OlvidarElegidosDeRegistro(); File.Delete(f); }
        }

        static void OtrasMarcas()
        {
            Espia e; var o = Conectar(AutoVirtual.Crear("bmw"), out e); var rv = o.Revisar(null, "", "140.100"); var l = new List<string>();
            foreach (var k in rv.Kms) l.Add(k.Lugar + ":" + k.Km.ToString("0", CultureInfo.InvariantCulture)); l.Sort(StringComparer.Ordinal);
            Ver(string.Join(" ", l.ToArray()) == "caja:140104 carroceria:140099 motor:140107 tablero:140107" && rv.Km.Resultado == "coincide", "BMW: " + string.Join(" ", l.ToArray()) + " " + rv.Km.Resultado);
            Ver(rv.Modulos.Count == 5 && rv.Modulos.TrueForAll(delegate(ModuloLeido m) { return m.Estado == "ok" && m.Vin == rv.Vin; }) && rv.Modulos.Exists(delegate(ModuloLeido m) { return m.Errores.Count == 1; }), "BMW: computadoras y su chasis");
            Ver(PruebaModulos.NoEsLeer(e.Mandado) == "" && o.LeerPidMotor(5) != null, "BMW: solo lee, y el motor sigue contestando");
            o = Conectar(AutoVirtual.Crear("tahoe"), out e); rv = o.Revisar(null, "", "50500");
            Ver(rv.Kms.Count == 1 && Math.Abs(rv.Kms[0].Km - 50512) < 1 && rv.Km.Resultado == "coincide" && o.LeerPidMotor(5) != null, "Tahoe: " + rv.Kms.Count + " km, " + rv.Km.Resultado + " " + rv.ModulosPorque);
            foreach (var m in new[] { "BMW", "MINI", "Subaru", "MG", "Chevrolet", "Jeep", "RAM", "Kia", "Hyundai", "Mercedes-Benz", "Mitsubishi", "Citroën", "Fiat", "Renault", "Toyota" }) Ver(ModulosDb.Familia(m).Length > 0 && ModulosDb.KmDe(ModulosDb.Familia(m)).Count > 0, "no se sabe preguntarle a " + m);
            // Un Renault que cuenta cuántas veces le cambiaron los km
            foreach (var x in new[] { "Logan|1|98500|atencion|una vez. Antes", "Logan|3|0|atencion|3 veces", "Logan|0|0|info|nunca", "Fluence|1|98500||", "Logan|255|0||" })
            {
                var p = x.Split('|'); var a = AutoVirtual.Crear("sano"); a.Ecus[0].Vin = p[0] == "Logan" ? "93Y4SRB2BGJ500123" : "8A1LZBW25GL500123"; a.Modulos.Clear();
                a.Modulo("7E0", "7E8", a.Ecus[0].Vin); a.Modulo("743", "763", a.Ecus[0].Vin).Km("220207", 3, 61200).Km("220208", 1, int.Parse(p[1])).Km("220209", 1, 0).Km("222605", 4, int.Parse(p[2]));
                rv = Leer(a, "61200"); var h = rv.Hallazgos.Find(delegate(Hallazgo y) { return y.Ficha == "cambioskm"; });
                Ver(rv.Auto.Modelo == p[0] && (h == null ? p[3] == "" : h.Nivel == p[3] && (h.Titulo + ". " + h.Detalle.Replace("Lo cuenta el propio tablero: fue con un aparato de diagnóstico. ", "")).Contains(p[4].Split('.')[0])), "cambios de km " + x + ": " + rv.Auto.Titulo + " " + (h == null ? "nada" : h.Nivel + " " + h.Titulo + " " + h.Detalle));
                if (p[2] == "98500" && h != null) Ver(h.Detalle.Contains("decía 98.500 km"), "cambios de km: lo que decía antes");
            }
            foreach (var x in new[] { "red:psa:412:brake_pedal_switch:5", "red:renault:5D7:km:23", "red:gm:120:km:7", "cambioskm", "km:fiat:motor:2103:8110F1", "km:bmw:tablero:22D10D:6F1:60", "km:fiat:motor:222001:18DA10F1" })
            { var f = Fichas.De(x); Ver(f.Titulo.Length > 5 && f.Porque.Length > 20 && f.Fuentes.Count > 0 && !f.Porque.Contains("así 0 "), "de dónde sale " + x + ": " + f.Titulo + " " + f.Porque + " " + f.Fuentes.Count); }
            foreach (var x in MensajesDb.Todas) foreach (var y in x.Fuentes.Split(' ')) if (Fichas.De(x.Ficha).Fuentes.Find(delegate(Fuente z) { return z.Id == y; }) == null) { mal.Add("el mensaje " + x.Ficha + " no tiene su fuente " + y); break; }
            // El mismo pedido de Toyota contesta otra cosa en motores de antes de 2010
            Ver(ModulosDb.KmDe("toyota").Exists(delegate(DatoKm k) { return k.Pedido == "2128" && k.DesdeAnio == 2010; }), "Toyota 2128 sin año");
        }

        // Con cuántos km quedó guardada cada falla
        static void KmDeFallas()
        {
            Func<string, byte[]> H = delegate(string s) { return Elm.Hex(s.Replace(" ", "")); };
            // Dos respuestas de una Touran de 2011, publicadas en ediabaslib (UdsFileReader/Program.cs), sin los seis primeros números
            foreach (var x in new[] { "01 02 01 02 1F 00 93 13 00 00 49 56 B0 A3 71 00 00 80 18 12 00 00 00 CA 84 00 00 FF 00 00 61 02 40 00 00 00 00 10|37651|2018-05-11|1", "01 06 01 02 94 00 A4 FA 00 00 49 F8 F7 95 71 02 86 5B 27 BE BF 01|42234|2018-07-28|1" })
            { var p = x.Split('|'); var e = new ErrorModulo(); Ver(DetalleFalla.Leer("vw", H(p[0]), e) && e.Km == int.Parse(p[1]) && e.Fecha != null && e.Fecha.Value.ToString("yyyy-MM-dd") == p[2] && e.Veces == int.Parse(p[3]) && !e.SinConfirmar, "falla de la Touran: " + e.Km + " " + e.Fecha + " " + e.Veces); }
            // Lo que no dice nada o viene de otra forma no se inventa
            foreach (var x in new[] { "vw|01 02 01 02 1F 0F FF FF 00 00 49 56 B0 A3", "vw|01 02 01 02 1F FF FF FF 00 00 49 56 B0 A3", "vw|01 02 01 02 1F 00 00 00 00 00 49 56 B0 A3", "vw|01 02 01 02 1F 00 93 13", "vw|01 03", "vw|02 1F 00 93 13 00 00 49 56 B0 A3 00 00 00", "vw|01 02 01 02 1F 00 93 13 05 00 49 56 B0 A3", "renault|80 FF FF FF 81 02", "renault|81 02 82 01", "renault|80 00 00 00", "renault|80 00 EF", "ford|01 02 01 02 1F 00 93 13 00 00 49 56 B0 A3" })
            { var p = x.Split('|'); var e = new ErrorModulo(); Ver(!DetalleFalla.Leer(p[0], H(p[1]), e) && double.IsNaN(e.Km) && e.Cuando == "Pendiente", "una falla que no dice los km: " + x + " " + e.Km); }
            var r = new ErrorModulo { Estado = 8 }; Ver(DetalleFalla.Leer("renault", H("80 02 2B 8E 81 28 82 05"), r) && r.Km == 142222 && r.Veces == 5 && r.Cuando == "Quedó guardado a los 142.222 km, a probar", "falla de Renault: " + r.Cuando);
            var sf = new ErrorModulo { Estado = 9 }; Ver(DetalleFalla.Leer("vw", H("01 02 01 02 1F 00 93 13 00 01 FF FF FF FF"), sf) && sf.Fecha == null && sf.Cuando == "Está pasando ahora; quedó guardado a los 37.651 km", "falla sin fecha: " + sf.Cuando);
            // En un auto: una falla con más km que el tablero acusa; con menos, es lo normal
            foreach (var x in new[] { "142200|87450|nocoincide", "61000|87450|coincide", "88500|87450|coincide", "142200||nocoincide", "142200|sin tablero|nosesabe", "61000|142000|revisar" })
            {
                var p = x.Split('|'); var a = AutoVirtual.Crear("sano"); a.Modulos.Find(delegate(ModuloVirtual m) { return m.Pide == "713"; }).Error("C0035-31-08").KmDeFalla("C0035-31", int.Parse(p[0]), new DateTime(2022, 3, 9, 8, 5, 0), 2);
                if (p[1] == "sin tablero") foreach (var m in a.Modulos) foreach (var k in new List<string>(m.Datos.Keys)) if (k.StartsWith("22", StringComparison.Ordinal) && k != "22F190") m.Datos.Remove(k);
                var rv = Leer(a, p[1] == "sin tablero" ? "" : p[1]); var f = rv.Kms.Find(delegate(KmLeido k) { return k.Lugar == "falla"; });
                Ver(rv.Km.Resultado == p[2] && f != null && f.Km == int.Parse(p[0]) && f.De == "frenos" && f.Nombre == "Frenos (falla guardada)" && rv.Lectura.Nivel == "ok", "km de una falla " + x + ": " + rv.Km.Resultado + " · " + rv.Km.Titulo + " · " + rv.Km.Detalle);
                if (p[2] == "nocoincide") Ver(rv.Km.Detalle.StartsWith("La computadora de los frenos guardó una falla con 142.200 km, el 09/03/2022, y ", StringComparison.Ordinal), "km de una falla, el texto: " + rv.Km.Detalle);
                if (p[2] == "nosesabe") Ver(rv.Km.Titulo == "El auto tiene más de 142.200 km", "km de una falla, sin tablero: " + rv.Km.Titulo + " " + rv.Km.Detalle);
                var c = rv.Juntos().Find(delegate(CodigoJunto y) { return y.Codigo == "C0035"; }); Ver(c != null && c.ComoTexto.StartsWith("Quedó guardado a los ", StringComparison.Ordinal) && c.ComoTexto.EndsWith("km (09/03/2022)", StringComparison.Ordinal), "la falla dice con cuántos km: " + (c == null ? "" : c.ComoTexto));
            }
            // La guardó el motor, que en Volkswagen las nombra con números propios: no se agrega como un código más
            var v = AutoVirtual.Crear("sano"); v.Modulos.Find(delegate(ModuloVirtual m) { return m.Pide == "7E0"; }).Error("P2295-00-08").KmDeFalla("P2295-00", 142200, new DateTime(2022, 3, 9), 1); var rm = Leer(v, "87450");
            Ver(rm.Km.Resultado == "nocoincide" && rm.Kms.Exists(delegate(KmLeido k) { return k.Nombre == "Motor (falla guardada)"; }) && rm.Juntos().Count == 0, "falla del motor: " + rm.Km.Detalle + " " + rm.Juntos().Count);
            // La computadora que vino de otro auto trae fallas de ese otro: se muestran, pero no cuentan para los km de este
            var u = Leer(AutoVirtual.Crear("usada"), "98150"); Ver(!u.Kms.Exists(delegate(KmLeido k) { return k.Lugar == "falla"; }) && u.Km.Titulo.StartsWith("Una computadora es de otro auto", StringComparison.Ordinal) && u.Juntos().Exists(delegate(CodigoJunto y) { return y.Codigo == "C0044" && y.ComoTexto.Contains("138.420 km (14/05/2023)"); }), "falla de otro auto: " + u.Km.Titulo);
            // Renault: sale de una base de datos, así que solo no acusa
            var re = AutoVirtual.Crear("sano"); re.Ecus[0].Vin = "93Y4SRB2BGJ500123"; re.Modulos.Clear(); re.Modulo("743", "763", re.Ecus[0].Vin).Km("220207", 3, 61200); re.Modulo("740", "760", re.Ecus[0].Vin).Error("C0035-31-08").Km("1906403531FF", 4, unchecked((int)0x80022B8E));
            var rr = Leer(re, "61200"); Ver(rr.Km.Resultado == "revisar" && rr.Km.Nivel == "atencion" && rr.Km.Avisos.Exists(delegate(string s) { return s.StartsWith("Frenos (falla guardada), a probar: ", StringComparison.Ordinal); }), "falla de Renault en el auto: " + rr.Km.Resultado + " " + rr.Km.Detalle + " " + string.Join(" / ", rr.Km.Avisos.ToArray()));
            foreach (var x in new[] { "kmfalla:vw", "kmfalla:renault" }) { var f = Fichas.De(x); Ver(f.Titulo.Length > 5 && f.Fuentes.Count >= 2, "de dónde sale " + x + ": " + f.Fuentes.Count); }
        }

        // Un Ford con el tablero en la segunda línea (contactos 3 y 11)
        static void SegundaLinea()
        {
            foreach (var x in new[] { "stn|si", "elm|no", "stn sin nada ahí|no", "stn y el tablero en la de siempre|nunca" })
            {
                var p = x.Split('|'); var a = AutoVirtual.Crear("fiesta"); a.Stn = p[0].StartsWith("stn", StringComparison.Ordinal);
                var t = a.Modulos.Find(delegate(ModuloVirtual m) { return m.Pide == "720"; }); if (p[1] == "si") { t.Segunda = true; a.SegundaVa = 125; a.Manda("ms125", "433", 100, 1, 2, 3, 4); } else if (p[1] == "no") a.Modulos.Remove(t);
                Espia e; var o = Conectar(a, out e); var rv = o.Revisar(null, "", "92100"); var mt = rv.Modulos.Find(delegate(ModuloLeido m) { return m.Tipo == "tablero"; });
                var km = rv.Kms.Find(delegate(KmLeido k) { return k.Lugar == "tablero"; });
                Ver((km != null) == (p[1] != "no") && (km == null || km.Km == 45377) && mt != null && mt.Contesto == (p[1] != "no") && rv.Lectura.Nivel == "ok" && !rv.ModulosFallo, "Ford, segunda línea " + x + ": " + (km == null ? "sin km" : km.Km.ToString()) + " " + rv.Lectura.Nivel + " " + rv.ModulosPorque);
                Ver(e.Mandado.Contains("STP53") == (p[1] == "si") /* si por ahí no se oye nada, no se habla */ && o.LeerPidMotor(5) != null && PruebaModulos.NoEsLeer(e.Mandado) == "", "Ford, segunda línea " + x + ": lo que se mandó");
            }
            // Si el chip no entiende sus propios comandos para escuchar, o no muestra nada, se usan los comunes
            foreach (var x in new[] { "filtros", "stm", "mudo", "" })
            {
                var a = AutoVirtual.Crear("c3"); a.StnFalla = x; Espia e; var o = Conectar(a, out e); var es = o.Escuchar("psa", null, null);
                Ver(es.Estado == "ok" && es.Datos.Count > 20 && o.OirComoElm == (x.Length > 0) && e.Mandado.Contains("ATMA") == (x.Length > 0) && o.LeerPidMotor(5) != null, "escuchar con el chip que falla en «" + x + "»: " + es.Estado + " " + es.Datos.Count + " " + es.Porque);
                var paso = o.EscucharPaso(es.Principal, null, null); Ver(paso.Mensajes.Count > 5, "enseñarle con el chip que falla en «" + x + "»: " + paso.Mensajes.Count);
                a = AutoVirtual.Crear("cruze"); a.Stn = true; a.StnFalla = x; o = Conectar(a, out e); var rv = o.Revisar(null, "", ""); Ver(rv.Kms.Exists(delegate(KmLeido k) { return k.Lugar == "red"; }) == (x != "mudo"), "km por la red con el chip que falla en «" + x + "»: " + rv.Km.Titulo);
            }
            // En los Peugeot y Citroën cada dato vale como confirmado solo en los de la generación donde se vio
            foreach (var x in new[] { "C3|2016|si", "208|2016|no", "2008|2016|no", "207|2012|no", "408|2015|si", "C4 Lounge|2016|no", "|0|no" }) { var p = x.Split('|'); Ver(RedPsa.EsPrimera(p[0], int.Parse(p[1])) == (p[2] == "si"), "generación de " + x); }
            foreach (var x in new[] { "936CLYFZ0GB012345|208|4|14", "|C3|11|40" })
            {
                var p = x.Split('|'); var a = AutoVirtual.Crear("c3"); if (p[0].Length > 0) { a.Ecus[0].Vin = p[0]; a.Red.RemoveAll(delegate(MensajeVirtual r) { return r.Id == "552"; }); a.Manda("500", "552", 1000, 0, 1, 2, 3, 1, 0xD8, 0x5E, 0); } Espia e; var o = Conectar(a, out e); var rv = o.Revisar(null, "", ""); var es = o.Escuchar("psa", null, null); es.Es(rv);
                int si = es.Datos.FindAll(delegate(DatoRed d) { return d.Confirmada; }).Count; Ver(rv.Auto.Modelo == p[1] && si > int.Parse(p[2]) && si < int.Parse(p[3]) && es.Datos.Count > 20, "lo que se oye en un " + p[1] + ": " + rv.Auto.Titulo + ", " + si + " de " + es.Datos.Count + " sin «a probar»");
            }
            // Lo guardado se vuelve a abrir igual
            var v = AutoVirtual.Crear("fiesta"); v.Stn = true; v.Modulos.Find(delegate(ModuloVirtual m) { return m.Pide == "720"; }).Segunda = true; v.SegundaVa = 125; v.Manda("ms125", "433", 100, 1, 2, 3, 4);
            var reg = new Registrador(); reg.EmpezarConexion("prueba", false); var or = new Obd(new CanalRegistrado(new CanalVirtual(v), reg)); or.Conectar(null); reg.Conectado("prueba"); or.Revisar(null, "", ""); reg.Nota("Revisión terminada: prueba");
            string f = Path.GetTempFileName(); reg.Guardar(f); var r2 = new Obd(new CanalRepetido(f)); r2.Conectar(null); var rv2 = r2.Revisar(null, "", ""); File.Delete(f);
            Ver(rv2.Kms.Exists(delegate(KmLeido k) { return k.Lugar == "tablero" && k.Km == 45377; }) && !rv2.ModulosFallo, "Ford, segunda línea guardada: " + rv2.Kms.Count + " " + rv2.ModulosPorque);
        }

        // Las lecturas de los dos autos donde se escuchó la red de verdad (25/12/2026): lo que la app entiende tiene que ser lo que se comprobó ese día
        static void LasReales()
        {
            string antes = Modelos.ArchivoElegidos, f = Path.GetTempFileName(); Modelos.ArchivoElegidos = f; Modelos.OlvidarElegidosDeRegistro();
            try
            {
                foreach (var x in new[] { "peugeot-208-2016-red.txt|120911", "fiat-palio-2017-red.txt|156635" })
                {
                    var p = x.Split('|'); bool es208 = p[0].StartsWith("peugeot", StringComparison.Ordinal); var s = new Sesion(); var t = s.Conectar("registro", Path.Combine(Datos, p[0])); t.Esperar(60000); if (t.Error != null) { mal.Add(p[0] + ": no abre: " + t.Error); continue; } s.Revisar("", "", "").Esperar(120000);
                    if (!es208) { Modelos.Elegir("", "", "Fiat", "Palio", "", ""); s.Completar("", "", ""); }
                    t = s.Escuchar(); t.Esperar(60000); var e = s.EscuchaDelAuto; Ver(t.Error == null && e != null && e.Estado == "ok" && e.Distintos == (es208 ? 33 : 27), p[0] + ": " + t.Error + " " + (e == null ? "" : e.Titulo)); if (e == null) continue;
                    var k = s.Ultima.Kms.Find(delegate(KmLeido y) { return y.Lugar == "red"; }); Ver(k != null && Num(k.Km) == p[1] && k.Certeza == "probable", p[0] + ": km " + (k == null ? "no" : Num(k.Km) + " " + k.Certeza));
                    string v = es208 ? V(e, "battery_state_of_charge") + "|" + V(e, "driver_door") + "|" + V(e, "powertrain_state_cabin_side") + "|" + V(e, "mil_lamp_steady_request").Split(' ')[0] + "|" + V(e, "battery_voltage_uc_brake") + "|" + V(e, "diagnostic_memory_state") + "|" + V(e, "service_due")
                        : V(e, "driver_door") + "|" + V(e, "parking_brake_switch") + "|" + V(e, "refrigerante") + "|" + V(e, "rpm") + "|" + V(e, "voltaje") + "|" + V(e, "autonomia") + "|" + V(e, "viaje_km") + "|" + V(e, "viaje_velocidad");
                    Ver(v == (es208 ? "-|Abierta|Apagado|Prendida|12,4 V|Dice que no tiene|-" : "Cerrada|Puesto|28 °C|0 rpm|12,3 V|181 km|887 km|21 km/h"), p[0] + ": " + v);
                    Ver(!e.Datos.Exists(delegate(DatoRed d) { return d.Avisa; }) && double.IsNaN(s.Ultima.MezclaB1), p[0] + ": avisa de algo que no era"); s.Desconectar();
                }
            }
            finally { Modelos.ArchivoElegidos = antes; Modelos.OlvidarElegidosDeRegistro(); File.Delete(f); }
        }

        // El Palio de 2017 que se leyó con la 0.17: motor apagado, chasis en blanco y la mezcla dando cualquier cosa
        static void PalioReal()
        {
            string antes = Modelos.ArchivoElegidos, f = Path.GetTempFileName(); Modelos.ArchivoElegidos = f; Modelos.OlvidarElegidosDeRegistro();
            try
            {
                var s = new Sesion(); s.Conectar("registro", Path.Combine(Datos, "fiat-palio-2017.txt")).Esperar(60000); s.Revisar("", "", "").Esperar(60000); var rv = s.Ultima;
                var c = rv.Lectura.Paso("chasis"); Ver(rv.Vin == "" && c.Estado == "noinforma" && c.Detalle.Contains("en blanco") && rv.Lectura.Nivel == "ok", "Palio real: chasis " + c.Estado + " " + c.Detalle);
                Ver(!rv.Instantaneos.Exists(delegate(ValorPid v) { return v.Pid == 0x06 || v.Pid == 0x07; }) && rv.Instantaneos.Exists(delegate(ValorPid v) { return v.Pid == 0x05; }), "Palio real: muestra la mezcla con el motor apagado");
                Ver(rv.Auto.Titulo == "Fiat Palio" && rv.Auto.Como == "por el programa (probable)" && rv.Modulos.Count == 0 && rv.ModulosPorque == Obd.ConexionVieja, "Palio real, por el programa del motor: " + rv.Auto.Titulo + " " + rv.Km.Titulo + " · " + rv.Lectura.Paso("km").Detalle);
                Ver(s.PonerChasis("9bd 196-27OhI123456") && rv.Vin == "9BD196270H1123456" && rv.VinEscrito, "chasis de la cédula: " + rv.Vin); s.Completar("", "", "");
                Ver(rv.Auto.Titulo == "Fiat Palio 2017" && rv.Familia == "fiat" && !s.FaltaPreguntar, "Palio por la cédula: " + rv.Auto.Titulo);
                Ver(Sesion.ResumenDe(rv, null).Contains("Chasis: 9BD196270H0000000 (lo escribió la persona"), "el chasis escrito sale tapado en el archivo");
                foreach (var x in new[] { "123", "", "9BD196270H11234567" }) Ver(!s.PonerChasis(x), "un chasis de " + x.Length + " letras no sirve");
                s.Revisar("", "", "").Esperar(60000); Ver(s.Ultima.Vin == "9BD196270H1123456" && s.Ultima.VinEscrito, "al revisar de nuevo sigue siendo ese auto"); s.Desconectar();
            }
            finally { Modelos.ArchivoElegidos = antes; Modelos.OlvidarElegidosDeRegistro(); File.Delete(f); }
            // Nunca pisa el chasis que dio el auto
            var v2 = new Sesion(); v2.Conectar("virtual", "sano").Esperar(60000); v2.Revisar("", "", "").Esperar(60000); Ver(!v2.PonerChasis("9BD196270H1123456") && v2.Ultima.Vin == "9BWAB45U8FT012345", "el chasis escrito pisó el del auto"); v2.Desconectar();
            foreach (var x in new[] { "936CLYFZ0GB012345|Peugeot|2016|1.5", "935SLYFZ0GB012345|Citroën|2016|1.5", "935SLN6A0GB012345|Citroën|2016|" })
            { var p = x.Split('|'); var a = Modelos.Reconocer(p[0], "", p[1], p[2], "nafta", 0); Ver(p[3].Length > 0 ? a.Motor.StartsWith(p[3], StringComparison.Ordinal) && a.MotoresPosibles.Count == 1 : a.Motor == "" && a.MotoresPosibles.Count > 1, "motor por el chasis " + p[0].Substring(0, 9) + ": «" + a.Motor + "» de " + a.MotoresPosibles.Count); }
            var off = new ContextoVivo { Rpm = 0, Temp = 38 }; var on = new ContextoVivo { Rpm = 800, Temp = 90 };
            Ver(Vivo.Juzgar(0x06, -100, null, off).Sin && Vivo.Juzgar(0x07, 71, null, off).Sin && Vivo.Juzgar(0x04, 100, null, off).Sin && !Vivo.Juzgar(0x06, 2, null, on).Sin && !Vivo.Juzgar(0x05, 38, null, off).Sin && !Vivo.Juzgar(0x06, 2, null, new ContextoVivo()).Sin, "datos en vivo con el motor apagado");
        }
        // El Palio como contestó el 26/12: se reconoce por el programa del motor, y hay que abrirles la charla al tablero y a la carrocería
        static void PalioCharla()
        {
            string antes = Modelos.ArchivoElegidos, f = Path.GetTempFileName(); Modelos.ArchivoElegidos = f; Modelos.OlvidarElegidosDeRegistro();
            try
            {
                Espia e; var a = AutoVirtual.Crear("palio"); var o = Conectar(a, out e); var rv = o.Revisar(null, "", "156640");
                Ver(rv.Auto.Titulo == "Fiat Palio" && rv.Auto.Como.EndsWith("(probable)", StringComparison.Ordinal) && !rv.NoSeSabiaQueEra, "Palio sin chasis: " + rv.Auto.Titulo + " " + rv.Auto.Como);
                var t = rv.Modulos.Find(delegate(ModuloLeido x) { return x.Tipo == "tablero"; }); var c = rv.Modulos.Find(delegate(ModuloLeido x) { return x.Tipo == "carroceria"; });
                Ver(t != null && t.Estado == "ok" && t.Errores.Count == 0 && t.Nota == "Programada el 05/04/2016", "Palio, tablero: " + (t == null ? "no" : t.Estado + " " + t.Detalle + " " + t.Nota));
                Ver(c != null && c.Estado == "ok" && c.Errores.Count == 3 && c.Errores.TrueForAll(delegate(ErrorModulo x) { return (x.Ahora || x.Codigo == "B1005") && x.Info.Conocido; }) && c.Errores[0].Info.Titulo == "Luz de la patente", "Palio, carrocería: " + (c == null ? "no" : c.Estado + " " + c.Detalle));
                Ver(rv.Kms.Count == 1 && rv.Kms[0].Lugar == "tablero" && rv.Kms[0].Km == 156635 && rv.Km.Resultado == "nosesabe" && rv.Km.Titulo == "Los km están guardados solo en el tablero", "Palio, km: " + rv.Kms.Count + " " + rv.Km.Titulo);
                Ver(rv.Hallazgos.Exists(delegate(Hallazgo x) { return x.Titulo == "Mirá la luz del airbag"; }) && rv.Resultado != "problema" && rv.Lectura.Paso("computadoras").Estado == "ok", "Palio: " + rv.Resultado + " " + rv.Lectura.Paso("computadoras").Detalle);
                Ver(rv.Auto.Anio == "" && rv.Auto.AnioImagen == 2017 && rv.SinRevisarTexto == "No se pudo revisar: frenos y airbag.", "Palio: " + rv.Auto.AnioImagen + " " + rv.SinRevisarTexto);
                foreach (var x in Resumen.Mapa(rv)) if (x.Nombre == "Carrocería") Ver(x.Nivel == "atencion", "Palio: una lamparita quemada en " + x.Nivel);
                int ap = 0; foreach (var m in a.Modulos) ap += m.Aperturas; string raro = PruebaPuente.LoRaro(e.Mandado); Ver(ap >= 2 && ap <= 4 && raro == "", "Palio: abrió la charla " + ap + " veces, y se mandó «" + raro + "»");
                Ver(e.Mandado.IndexOf("STM") >= 0 && e.Mandado.IndexOf("STP33") > e.Mandado.IndexOf("STM"), "Palio: habló por la red de 50 antes de oírla"); Ver(o.LeerPidMotor(5) != null && !o.AdaptadorSucio, "Palio: el motor sigue contestando");
                // Todo lo que guardan, sin lo de las llaves
                e.Mandado.Clear(); var l = o.LeerCompleta("Fiat", 0, null, null, null); var p = l.Partes.Find(delegate(ParteLeida x) { return x.Nombre == "Tablero"; }); var q = l.Partes.Find(delegate(ParteLeida x) { return x.Nombre == "Carrocería"; });
                Ver(p != null && p.Estado == "ok" && p.Detalle.Contains("Sin fallas") && q != null && q.Estado == "ok" && q.Detalle.Contains("Tiene 3 fallas"), "Palio, leer todo: " + (p == null ? "no" : p.Estado + " " + p.Detalle) + " / " + (q == null ? "no" : q.Estado + " " + q.Detalle));
                raro = PruebaPuente.LoRaro(e.Mandado); Ver(raro == "" && !e.Mandado.Exists(delegate(string x) { return x.Contains("21A3") || x.Contains("21A4"); }), "Palio, leer todo: se mandó " + raro);
                // Con el motor en marcha no se les pregunta nada, y se dice cómo
                a = AutoVirtual.Crear("palio"); a.Ecus[0].Pids[0x0C] = new byte[] { 0x0F, 0xA0 }; o = Conectar(a, out e); rv = o.Revisar(null, "", "");
                Ver(rv.Modulos.Count == 0 && rv.ModulosPorque == Obd.ApagarloParaLeer && !e.Mandado.Contains("1081") && !e.Mandado.Contains("ATCEA85") && rv.Kms.Exists(delegate(KmLeido x) { return x.Lugar == "red"; }), "Palio en marcha: " + rv.Modulos.Count + " " + rv.ModulosPorque);
                // Si no contestan ni así, la revisión vale igual
                a = AutoVirtual.Crear("palio"); a.Modulos.RemoveAll(delegate(ModuloVirtual x) { return x.Pide.StartsWith("7B0", StringComparison.Ordinal); }); o = Conectar(a, out e); rv = o.Revisar(null, "", "");
                Ver(!rv.ModulosFallo && rv.Modulos.Count == 2 && rv.Modulos.TrueForAll(delegate(ModuloLeido x) { return x.Estado == "nocontesta"; }) && rv.Km.Titulo.StartsWith("El auto manda sus km", StringComparison.Ordinal), "Palio mudo: " + rv.ModulosPorque + " " + rv.Km.Titulo);
                // Lo que elige la persona vale más que la tabla, y se recuerda para la próxima vez que venga uno con ese programa
                Modelos.Elegir("", "", "Fiat", "Siena", "", "", "", "313BB15"); Modelos.OlvidarElegidosDeRegistro(); a = AutoVirtual.Crear("palio"); o = Conectar(a, out e); rv = o.Revisar(null, "", "");
                Ver(rv.Auto.Titulo.StartsWith("Fiat Siena", StringComparison.Ordinal) && rv.Auto.Como.StartsWith("por el programa, como la otra vez", StringComparison.Ordinal), "elegido por la persona: " + rv.Auto.Titulo + " " + rv.Auto.Como);
                DateTime d; Ver(!LectorModulos.FechaBcd(new byte[] { 0x20, 0x16, 0x13, 0x05 }, out d) && !LectorModulos.FechaBcd(new byte[] { 0xFF, 0xFF, 0xFF, 0xFF }, out d) && !LectorModulos.FechaBcd(null, out d), "fechas que no son");
            }
            finally { Modelos.ArchivoElegidos = antes; Modelos.OlvidarElegidosDeRegistro(); File.Delete(f); }
        }
        // El Palio guardado y abierto de nuevo dice lo mismo
        static void PalioGuardado(string carpeta)
        {
            var s = new Sesion(); s.SegundosEnVivo = 0; s.Conectar("virtual", "palio").Esperar(60000); s.Revisar("", "156640", "").Esperar(60000); var t = s.LeerCompletaYGuardar(carpeta); t.Esperar(120000); var c = t.Resultado as LecturaCompleta; Ver(t.Error == null && c != null && c.Archivo.Length > 0, "Palio: guardar todo: " + t.Error); s.Desconectar(); if (c == null) return;
            string txt = File.ReadAllText(c.Archivo); Ver(!txt.Contains("Las demás computadoras:"), "Palio: dice que no se les puede preguntar a las demás");
            var r = new Sesion(); t = r.Conectar("registro", c.Archivo); t.Esperar(60000); r.Revisar("", "", "").Esperar(60000); var rv = r.Ultima;
            Ver(t.Error == null && rv.Modulos.Count == 2 && rv.Modulos.TrueForAll(delegate(ModuloLeido x) { return x.Estado == "ok"; }) && rv.Modulos[1].Errores.Count == 3 && rv.Modulos[0].Nota.Length > 0 && rv.Kms.Exists(delegate(KmLeido x) { return x.Lugar == "tablero" && x.Km == 156635; }) && !rv.ModulosFallo, "Palio reabierto: " + rv.Modulos.Count + " " + rv.ModulosPorque); r.Desconectar();
        }

        public static string Datos = "";      // la carpeta ci\datos

        // carpeta: donde se pueden dejar archivos. Vacío = todo bien
        public static string Todo(string carpeta)
        {
            mal = new List<string>(); string h = Historial.Carpeta, m = MemoriaKm.Archivo, l = Lecturas.Carpeta; Directory.CreateDirectory(carpeta);
            Historial.Carpeta = Path.Combine(carpeta, "historial"); MemoriaKm.Archivo = Path.Combine(carpeta, "km.tsv"); Lecturas.Carpeta = carpeta;
            try
            {
                foreach (var p in new Action[] { Lugares, C3, MuchoTrafico, OtrosAdaptadores, Aprender, delegate { Guardar(carpeta); }, Palio, PalioReal, PalioCharla, delegate { PalioGuardado(carpeta); }, LasReales, OtrasMarcas, KmDeFallas, SegundaLinea })
                    try { p(); } catch (Exception ex) { mal.Add("se cayó " + p.Method.Name + ": " + ex.GetType().Name + " " + ex.Message + " " + ex.StackTrace.Split('\n')[0].Trim()); }
            }
            finally { Historial.Carpeta = h; MemoriaKm.Archivo = m; Lecturas.Carpeta = l; }
            return string.Join("; ", mal.ToArray());
        }
    }
}

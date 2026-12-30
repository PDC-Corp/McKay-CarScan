// MCKAY CARSCAN - Prueba del contador de arranques y de la batería al arrancar, con casos hechos a mano.
// Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE). Solo para las pruebas: no va en la app.
using System;
using System.Collections.Generic;

namespace McKayCarScan
{
    public static class PruebaArranque
    {
        static byte[] B(string s) { return Elm.Hex(s); }

        // Una curva: reposo, después lo que se diga mientras arranca y al final la carga
        public static PruebaBateria Curva(double reposo, double[] abajo, double carga, bool enMarcha)
        {
            var p = new PruebaBateria { Reposo = reposo, EnMarcha = enMarcha }; double t = 0;
            for (int i = 0; i < 10; i++) { p.Puntos.Add(new[] { t, reposo }); t += 0.1; }
            foreach (double v in abajo) { p.Puntos.Add(new[] { t, v }); t += 0.1; }
            if (!double.IsNaN(carga)) for (int i = 0; i < 40; i++) { p.Puntos.Add(new[] { t, carga }); t += 0.1; }
            Bateria.Juzgar(p); return p;
        }

        public static Revision Con(double arranques, double km, double desdeBorrado)
        {
            var rv = new Revision { Arranques = arranques, ArranquesComo = "leido", ArranquesDesdeBorrado = desdeBorrado, KmTablero = double.IsNaN(km) ? "" : ((long)km).ToString() };
            Kilometros.Juzgar(rv); return rv;
        }

        // Lee un auto virtual con otro contador, u otra respuesta puesta a mano
        public static Revision Leer(string id, int arranques, string pedido, string respuesta)
        {
            var a = AutoVirtual.Crear(id); a.DemoraMs = 0;
            if (arranques >= 0 && a.Ecus.Count > 0) a.Ecus[0].Arranques = arranques;
            if (pedido.Length > 0) a.Fijas[pedido] = respuesta;
            using (var o = new Obd(new CanalVirtual(a))) { o.Conectar(null); return o.Revisar(null, "", ""); }
        }

        public static PruebaBateria Batear(string id, double reposo, double arranque, bool apaga)
        {
            var a = AutoVirtual.Crear(id); a.DemoraMs = 4; a.VoltReposo = reposo; a.VoltArranque = arranque; a.SeApagaAlArrancar = apaga;
            using (var o = new Obd(new CanalVirtual(a))) { o.Conectar(null); return o.ProbarBateria(delegate { }, delegate { return false; }, null); }
        }

        // Devuelve lo que salió mal
        public static List<string> Todos()
        {
            var mal = new List<string>();
            Action<bool, string> ver = delegate(bool bien, string que) { if (!bien) mal.Add(que); };
            // 1. La respuesta del auto
            string dieciseis = " 13 88 2E 9A" + string.Concat(new List<string>(new string[28]).ConvertAll(delegate(string x) { return " 11"; }).ToArray());
            ver(Arranques.DeRespuesta(B("49 08 10" + dieciseis), true) == 0x2E9A, "CAN, dieciséis datos");
            ver(Arranques.DeRespuesta(B("49 0B 10" + dieciseis), true) == 0x2E9A, "CAN, diésel");
            ver(Arranques.DeRespuesta(B("49 08" + dieciseis), false) == 0x2E9A, "protocolo viejo");
            ver(Arranques.DeRespuesta(B("49 08" + dieciseis.Substring(0, dieciseis.Length - 12)), false) == -1, "protocolo viejo, falta un mensaje");
            ver(Arranques.DeRespuesta(B("49 08 10 13 88 2E 9A"), true) == -1, "cortada");
            ver(Arranques.DeRespuesta(B("49 08 03 13 88 2E 9A 00 01 00"), true) == -1, "cantidad rara");
            ver(Arranques.DeRespuesta(B("49 04 10" + dieciseis), true) == -1, "otro dato");
            ver(Arranques.DeRespuesta(null, true) == -1, "nada");
            // 2. Leído de los autos virtuales
            foreach (var c in new[] { "sano 11930 leido", "fallas 21480 leido", "borrado 9240 leido", "viejo 17020 leido", "versa 0 noinforma", "fiesta 0 noinforma", "manoso 0 noinforma", "focus 65535 cero" })
            {
                var q = c.Split(' '); var rv = Leer(q[0], -1, "", "");
                ver(rv.ArranquesComo == q[2] && (q[2] != "leido" || rv.Arranques == int.Parse(q[1])) && (q[2] == "leido" || double.IsNaN(rv.Arranques)), q[0] + ": " + rv.ArranquesComo + " " + rv.Arranques);
            }
            ver(Leer("sano", 1000, "0908", "7E8 10 23 49 08 10 03\r7E8 21 E8 0B\r\r>").ArranquesComo == "fallo", "respuesta cortada");
            ver(Leer("sano", 1000, "0908", "CAN ERROR\r\r>").ArranquesComo == "fallo", "error del cable");
            ver(Leer("sano", 1000, "0908", "NO DATA\r\r>").ArranquesComo == "noinforma", "lo anuncia y no lo da");
            ver(Leer("sano", 1000, "0900", "NO DATA\r\r>").ArranquesComo == "noinforma", "no sabe qué informa");
            ver(Leer("sano", 1000, "0900", "CAN ERROR\r\r>").ArranquesComo == "fallo", "no llegó la lista");
            // 3. Contra los km
            foreach (var c in new[] { "11930 87420 255", "61000 87420 255", "35000 87420 255", "900 87420 100", "100 87420 50", "100 1200 50" })
            {
                var q = c.Split(' '); var rv = Con(double.Parse(q[0]), double.Parse(q[1]), double.Parse(q[2]));
                // muchos o pocos, la cuenta se muestra y no cambia lo que se dice de los km
                ver(rv.JuicioArranques.Nivel == "info" && Math.Abs(rv.JuicioArranques.KmPor - double.Parse(q[1]) / double.Parse(q[0])) < 0.001 && rv.Km.Resultado == "nosesabe" && !rv.Km.Detalle.Contains("arranc"), c + ": " + rv.JuicioArranques.Nivel + " " + rv.JuicioArranques.KmPor + " " + rv.Km.Resultado);
            }
            var men = Con(40, 87420, 210); ver(double.IsNaN(men.JuicioArranques.KmPor) && men.JuicioArranques.Certeza == "dudoso" && men.Km.Resultado == "nosesabe", "menos arranques que desde el borrado: el contador volvió a empezar");
            var sin = Con(5000, double.NaN, double.NaN); ver(double.IsNaN(sin.JuicioArranques.KmPor) && sin.JuicioArranques.Detalle.Contains("Anotá"), "sin km no compara");
            // 4. La batería, con curvas hechas a mano
            var n = double.NaN;
            ver(Curva(12.5, new[] { 9.4, 10.6, 10.8, 10.7, 10.9 }, 14.1, true).Nivel == "dato", "buena, con el golpe del principio");
            ver(Curva(12.5, new[] { 8.0, 8.9, 9.1, 9.0 }, 14.1, true).Nivel == "atencion", "gastada");
            var ju = Curva(12.5, new[] { 9.6, 9.8, 9.9, 9.8 }, 14.1, true); ver(ju.Nivel == "dato" && ju.Titulo.Contains("9,8 V") && ju.Detalle.Contains("9,6 V"), "cerca del mínimo: se dice el número, " + ju.Titulo);
            ver(Curva(11.4, new[] { 8.0, 8.9, 9.1, 9.0 }, 14.1, true).Titulo.Contains("ya estaba baja") && Curva(11.6, new[] { 8.0, 8.9, 9.1, 9.0 }, 14.1, true).Detalle.Contains("o descargada"), "descargada no es gastada");
            ver(Curva(12.5, new[] { 9.0 }, 14.1, true).Nivel == "info", "una sola medición no alcanza");
            ver(Curva(12.5, new double[0], n, false).Titulo.Contains("ningún arranque"), "no le dieron arranque");
            ver(Curva(12.5, new double[0], 14.0, true).Titulo.Contains("no se llegó"), "arrancó sin verse la caída");
            ver(!Curva(12.5, new[] { 12.2, 12.1, 12.2, 12.3 }, 12.5, false).SeVio, "las luces no son un arranque");
            var no = Curva(12.5, new[] { 10.5, 10.6, 10.5, 10.6, 10.5 }, 12.4, false); ver(no.SeVio && no.Detalle.Contains("no quedó en marcha"), "giró y no arrancó");
            foreach (var t in new[] { "12.4V", "12.4", " 9.8V " }) ver(!double.IsNaN(Bateria.DeTexto(t)), "lee " + t);
            foreach (var t in new[] { "", "?", "124V", "1.4V", "LV RESET", "12.V.4", null }) ver(double.IsNaN(Bateria.DeTexto(t)), "no usa " + t);
            // 5. La prueba entera, con autos virtuales
            var b = Batear("sano", 12.5, 10.7, false); ver(b.Nivel == "dato" && b.EnMarcha && b.LecturasAbajo >= 5 && b.Despues > 13, "virtual buena: " + b.Titulo + " " + b.LecturasAbajo + " " + b.Despues);
            b = Batear("versa", 12.5, 8.6, false); ver(b.Nivel == "atencion" && b.Sostenida < 9.6 && b.EnMarcha, "virtual gastada: " + b.Titulo);
            b = Batear("viejo", 12.4, 7, true); ver(b.SeApago && !b.SeCorto && b.Nivel == "atencion", "el adaptador se reinicia: " + b.Titulo);
            return mal;
        }
    }
}

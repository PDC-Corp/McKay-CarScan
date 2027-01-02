// MCKAY CARSCAN - Prueba de la 0.29 y la 0.30: sin dato no hay verde, la lista propia del motor, el chasis buscado solo, y que en una sola visita no se pierda nada.
// Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE). Solo para las pruebas: no va en la app.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;

namespace McKayCarScan
{
    public static class PruebaVisita
    {
        static readonly List<string> mal = new List<string>();
        static void Que(bool si, string que) { if (!si) mal.Add(que); }
        static object Esperar(Tarea t) { for (int i = 0; i < 6000 && !t.Terminada; i++) Thread.Sleep(20); if (t.Error != null && t.Error.Length > 0) mal.Add(t.Error); return t.Resultado; }
        static Hallazgo H(Revision rv, string empieza) { return rv.Hallazgos.Find(delegate(Hallazgo h) { return h.Titulo.StartsWith(empieza, StringComparison.Ordinal); }); }
        static byte[] Rpm(int n) { return new[] { (byte)(n * 4 >> 8), (byte)(n * 4 & 255) }; }
        static AutoVirtual Auto(string id, int rpm) { var a = AutoVirtual.Crear(id); a.DemoraMs = 0; a.Quieto = true; a.Ecus[0].Pids[0x0C] = Rpm(rpm); return a; }
        static string Titulos(Revision rv) { var l = new List<string>(); foreach (var h in rv.Hallazgos) l.Add(h.Nivel + " " + h.Titulo); return string.Join(" / ", l.ToArray()); }

        // app: la carpeta de la app, para buscar frases que no tienen que volver
        public static string Todo(string carpeta, string app)
        {
            mal.Clear(); Directory.CreateDirectory(carpeta); string elegidos = Modelos.ArchivoElegidos; Modelos.ArchivoElegidos = Path.Combine(carpeta, "autos.tsv"); if (File.Exists(Modelos.ArchivoElegidos)) File.Delete(Modelos.ArchivoElegidos);
            foreach (var p in new Action[] { Piezas, Reloj, C3, EnMarcha, Nada, Leyendo, Carga, Motores, NoConecta, SinPonerElContacto, Cortar, Luces, Color, Kms, Numeros }) try { p(); } catch (Exception ex) { mal.Add(p.Method.Name + ": " + ex.Message + " " + ex.StackTrace); }
            foreach (var p in new Action<string>[] { Antes, Charla, PorAuto, Copiar }) try { p(carpeta); } catch (Exception ex) { mal.Add(p.Method.Name + ": " + ex.Message + " " + ex.StackTrace); }
            Frases(app); Fuentes(app); Modelos.ArchivoElegidos = elegidos; return string.Join("; ", mal.ToArray());
        }

        // Las computadoras de un 208 de verdad y tres de las que llevan los C3
        static void Piezas()
        {
            var c3 = new List<PiezaPsa> { PiezasPsa.De("motor", null, Elm.Hex("0000000003011A0000014B0304140210FE02000002915970")), PiezasPsa.De("frenos", Elm.Hex("9665375880000996"), null), PiezasPsa.De("direccion", Elm.Hex("9684586480000996"), null) };
            var p208 = new List<PiezaPsa> { PiezasPsa.De("motor", null, Elm.Hex("0000000000000000000000000000000000000000FE919997".Substring(0, 42) + "919997")), PiezasPsa.De("frenos", null, Elm.Hex("0000000000000000000000000000000000000000FE789033".Substring(0, 42) + "789033")), PiezasPsa.De("direccion", Elm.Hex("9810202380000996"), null) };
            Que(PiezasPsa.Cantidad > 11000 && !c3.Contains(null) && !p208.Contains(null), "piezas: " + PiezasPsa.Cantidad); if (c3.Contains(null) || p208.Contains(null)) return;
            Que(c3[0].Motor == "EC5" && c3[0].Computadora == "ME749_EC5" && p208[0].Computadora == "V345" && p208[0].PideArranques == "21C4", "el motor de cada uno: " + c3[0].Computadora + " " + p208[0].Computadora);
            string a = string.Join(",", PiezasPsa.Autos(c3).ToArray()), b = string.Join(",", PiezasPsa.Autos(p208).ToArray()); Que(a.Contains("Citroën C3") && !a.Contains("Peugeot") && b.Contains("Peugeot 208") && !b.Contains("Citroën"), "de qué auto son: " + a + " / " + b);
            var d = new byte[p208[0].Largo]; d[p208[0].Desde] = 0x55; d[p208[0].Desde + 1] = 0x90; Que(PiezasPsa.Arranques(p208[0], d) == 21904 && PiezasPsa.Arranques(p208[0], new byte[3]) == -1, "los arranques del 208");
            var r = Modelos.Reconocer("", "", "", "", "nafta", 0, "", c3); Que(r.Marca == "Citroën" && r.Modelo.Length == 0, "sin chasis, varios modelos llevan las mismas: no se elige uno: " + r.Titulo + " " + r.Motor + " " + r.Como);
        }

        static CapturaRed Oido(string id, string hexa) { var a = AutoVirtual.Crear("c3"); a.Red.Clear(); var d = Elm.Hex(hexa); var n = new int[d.Length]; for (int i = 0; i < n.Length; i++) n[i] = d[i]; a.Manda("500", id, 100, n); PruebaEscucha.Espia e; var o = PruebaEscucha.Conectar(a, out e); return o.Escuchar("psa", null, null).Principal; }
        static void Reloj()
        {
            double s = RelojPsa.Segundos(Oido("552", "0A8CA01400")); Que(s == 43210 + 20 * 86400.0, "el reloj del C3: " + s);
            s = RelojPsa.Segundos(Oido("552", "0123456701D8560B".Substring(0, 16))); Que(Math.Abs(s - 0x01234567 / 10.0) < 0.01, "el reloj del 208: " + s);
            Que(double.IsNaN(RelojPsa.Segundos(Oido("552", "FFFFFFFFFF"))), "el reloj que dice que no sabe");
        }

        static void C3()
        {
            var a = Auto("c3", 0); PruebaEscucha.Espia e; var o = PruebaEscucha.Conectar(a, out e); var rv = o.Revisar(null, "", "84.200");
            Que(rv.Vin == "935SLNFP0GB500123" && rv.VinDe.Contains("se pasan") && rv.Auto.Titulo == "Citroën C3 2016" && !rv.VinEscrito, "C3: encuentra el chasis solo: «" + rv.Vin + "» " + rv.VinDe + " " + rv.Auto.Titulo);
            Que(rv.Auto.Motor.Contains("EC5") && rv.Auto.MotorComo == "por el chasis", "C3: el motor lo dice el auto: " + rv.Auto.Motor);
            Que(rv.MotorPropio != null && rv.MotorPropio.Estado == "ok" && rv.Codigos.Count == 1 && rv.Codigos[0].Codigo == "P0460" && rv.Codigos[0].Tipo == CodigoLeido.DeLaMarca, "C3: la falla que la lista común no muestra: " + rv.Codigos.Count);
            Que(rv.Resultado == "atencion" && H(rv, "1 falla guardada") != null && H(rv, "1 falla guardada").Detalle.Contains("No se sabe si está pasando ahora") && H(rv, "Sin fallas") == null, "C3: lo dice sin exagerar: " + Titulos(rv));
            Que(rv.CajaManual && !Reporte.Computadoras(rv).Exists(delegate(Renglon f) { return f.Tipo == "caja"; }), "C3: la caja manual no es una computadora que falte");
            Que((DateTime.Now - rv.Corriente).TotalDays > 20 && (DateTime.Now - rv.Corriente).TotalDays < 21 && H(rv, "Se quedó sin corriente hasta") != null && H(rv, "Se quedó sin corriente hasta").Nivel == "info", "C3: cuándo volvió la corriente: " + rv.Corriente);
            var re = Repaso.De(rv); Que(re.Buscar("tanque").Estado == "1 falla" && re.Buscar("motor").Estado == "Nada del motor" && re.Buscar("frenos").Bien.Texto.Contains("pastillas"), "C3: las tarjetas: " + re.Buscar("tanque").Estado + " / " + re.Buscar("motor").Estado);
            string nv, de; Que(Reporte.BorradoCorto(rv, out nv, out de).Length > 0, "borrado"); Que(PruebaPuente.LoRaro(e.Mandado).Length == 0, "C3: solo lee: " + PruebaPuente.LoRaro(e.Mandado));
            // El que escribió la persona no se pisa, pero si no es ese se avisa
            var p = Auto("c3", 0); o = PruebaEscucha.Conectar(p, out e); o.ChasisEscrito = "935SLNFP0GB999999"; rv = o.Revisar(null, "", ""); Que(rv.Vin == "935SLNFP0GB999999" && rv.VinOtro == "935SLNFP0GB500123" && H(rv, "El auto dice otro número") != null, "chasis escrito distinto: " + rv.Vin + " " + rv.VinOtro);
        }

        // Se empieza con el motor en marcha: no está todo leído, se dice qué falta, y al apagarlo se suma
        static void EnMarcha()
        {
            var a = Auto("c3", 800); a.Ecus[0].Pids[0x05] = new byte[] { 130 }; PruebaEscucha.Espia e; var o = PruebaEscucha.Conectar(a, out e); var rv = o.Revisar(null, "", "");
            Que(rv.EnMarcha && rv.FaltaApagado && !rv.Completo && rv.MotorPropio == null && H(rv, "El auto avisa que hay una falla guardada en el motor") != null, "en marcha: dice lo que falta: " + Titulos(rv));
            string dijo = ""; try { o.LeerApagado(rv, null); } catch (Exception ex) { dijo = ex.Message; } Que(dijo == Obd.SigueEnMarcha, "si sigue en marcha lo dice: " + dijo);
            a.Ecus[0].Pids[0x0C] = Rpm(0); o.LeerApagado(rv, null);
            Que(!rv.FaltaApagado && rv.EnMarcha && rv.Codigos.Exists(delegate(CodigoLeido c) { return c.Codigo == "P0460"; }) && rv.Modulos.Exists(delegate(ModuloLeido m) { return m.Tipo == "frenos" && m.Estado == "ok"; }) && H(rv, "El auto avisa que hay") == null, "al apagarlo se suma, sin perder lo medido en marcha: " + Titulos(rv));
        }

        // Un auto que casi no contesta: ningún verde que no salga de una respuesta
        static void Nada()
        {
            var a = Auto("sano", 0); a.Modulos.Clear(); var m = a.Ecus[0]; m.Vin = ""; foreach (int x in new[] { 0x31, 0x30, 0x4E, 0x21, 0x4D, 0x05, 0x42 }) m.Pids.Remove(x); m.Arranques = -1;
            PruebaEscucha.Espia e; var o = PruebaEscucha.Conectar(a, out e); var rv = o.Revisar(null, "", "100.000"); string nv, de, corto = Reporte.BorradoCorto(rv, out nv, out de);
            Que(corto == "No se sabe" && nv == "info", "sin contadores no hay verde en el borrado: " + corto + " " + nv);
            var km = Informe.Cuadros(rv)[0]; Que(km[3] == "info" && km[4] == "Anotados por vos", "los km anotados no parecen leídos: " + km[2] + " " + km[4]);
            foreach (var t in Repaso.De(rv).Tarjetas) if (t.Nivel == "ok" && Array.IndexOf(new[] { "motor", "escape", "tanque", "bateria", "caja" }, t.Id) < 0) mal.Add("verde sin dato en " + t.Nombre + ": " + t.Estado);
            Que(rv.Resultado != "ok" || !rv.ResultadoTexto.StartsWith("No se encontraron", StringComparison.Ordinal), "con el motor apagado no dice «No se encontraron problemas»: " + rv.ResultadoTexto);
            a = Auto("sano", 0); o = PruebaEscucha.Conectar(a, out e); rv = o.Revisar(null, "", ""); Que(rv.Resultado == "ok" && rv.ResultadoTexto.StartsWith("Sin fallas guardadas: falta medir", StringComparison.Ordinal) && !rv.Completo, "motor apagado: " + rv.ResultadoTexto);
            a.Ecus[0].Pids[0x0C] = Rpm(800); o.SumarMotor(rv, null); Que(rv.Completo && rv.ResultadoTexto == "No se encontraron problemas", "con todo leído y medido: " + rv.ResultadoTexto + " · " + rv.SinRevisarTexto);
        }

        static void Leyendo()
        {
            var q = new CalidadLectura(); q.Poner("contadores", "noinforma", ""); q.Poner("bateria", "ok", ""); q.Poner("computadoras", "ok", ""); q.PonerParte("frenos", "Leído"); q.PonerParte("tablero", "No contestó");
            var r = Repaso.Leyendo(q); Que(r.Buscar("tanque").Estado == "No lo informa" && r.Buscar("tanque").Nivel == "info" && r.Buscar("bateria").Estado == "Leído" && r.Buscar("frenos").Estado == "Leído" && r.Buscar("tablero").Estado == "No contestó" && r.Buscar("tablero").Nivel == "info", "«Leído» solo si contestó: " + r.Buscar("tanque").Estado + " / " + r.Buscar("tablero").Estado);
        }

        static void Carga()
        {
            Func<double, int, Revision> con = delegate(double v, int n) { var rv = new Revision { TensionBateria = v, MedidasCarga = n }; rv.Instantaneos.Add(Pids.Decodificar(0x0C, Rpm(800), "")); Evaluador.Evaluar(rv); return rv; };
            var a = con(12.8, 1); Que(H(a, "Carga del alternador: 12,8 V") != null && H(a, "Carga del alternador").Nivel == "dato" && Reporte.Tension(a).Nivel == "dato", "regulando, 12,8 V es un número y nada más: " + Titulos(a));
            a = con(12.1, 1); Que(!a.Hallazgos.Exists(delegate(Hallazgo y) { return y.Nivel == "atencion" || y.Nivel == "problema"; }) && Reporte.Tension(a).Nivel != "atencion", "una sola medida no alcanza: " + Titulos(a));
            a = con(12.1, 6); Que(H(a, "Carga baja con el motor en marcha (12,1 V)") != null && H(a, "Carga baja").Nivel == "atencion" && H(a, "Carga baja").Detalle.Contains("VARTA") && Reporte.Tension(a).Nivel == "atencion", "varias sí: " + Titulos(a));
            a = con(15.4, 1); Que(H(a, "Tensión alta (15,4 V)") != null && H(a, "Tensión alta").Nivel == "atencion", "arriba de lo que da Hella: " + Titulos(a));
            a = con(14.1, 1); Que(H(a, "Carga del alternador: 14,1 V") != null && H(a, "Carga del alternador").Nivel == "dato" && H(a, "Batería") == null, "en marcha se mide la carga, no la batería: " + Titulos(a));
            // Con el auto enchufado se mide varias veces sola
            var x = Auto("sano", 800); x.Voltaje = "12.1V"; PruebaEscucha.Espia e; var o = PruebaEscucha.Conectar(x, out e); var r = o.Revisar(null, "", ""); Que(r.MedidasCarga >= 5 && H(r, "Carga baja con el motor en marcha") != null, "la mide de nuevo: " + r.MedidasCarga);
        }

        static void Motores()
        {
            // Lo que quedó anotado con el primero de la lista no vale: la app lo dejaba marcado sola
            var l = Modelos.MotoresDe("Citroën", "C3"); File.WriteAllText(Modelos.ArchivoElegidos, "M:9807000080\tCitroën\tC3\t" + l[0].Texto + "\thatchback\t" + Environment.NewLine);
            var a = Modelos.Reconocer("", "", "", "", "nafta", 0, "9807000080"); Que(l.Count > 1 && a.Modelo == "C3" && a.Motor != l[0].Texto, "el motor que nadie eligió: " + a.Motor);
            Modelos.Elegir("", "", "Citroën", "C3", l[0].Texto, "hatchback", "", "9807000080"); a = Modelos.Reconocer("", "", "", "", "nafta", 0, "9807000080"); Que(a.Motor == l[0].Texto, "el que sí se eligió: " + a.Motor); File.Delete(Modelos.ArchivoElegidos);
            foreach (var x in new[] { "935SLNFP0EB012345|EC5", "935SLYFZ0GB012345|1.5" }) { var p = x.Split('|'); a = Modelos.Reconocer(p[0], "", "Citroën", "", "nafta", 0); Que(a.Motor.Contains(p[1]) && a.MotorComo == "por el chasis", "motor de " + p[0] + ": " + a.Motor); }
        }

        static void NoConecta()
        {
            var a = Auto("sano", 0); a.Ecus.Clear(); a.Modulos.Clear(); string dijo = ""; try { using (var o = new Obd(new CanalVirtual(a))) o.Conectar(null); } catch (Exception ex) { dijo = ex.Message; }
            Que(dijo == Obd.NoContesta && dijo.Contains("contacto") && !dijo.Contains("NO DATA"), "si no contesta, dice qué hacer: " + dijo);
        }

        // Tocó «Revisar» sin poner el contacto: se avisa, se sigue buscando, y cuando lo pone arranca sola. Un solo toque
        static void SinPonerElContacto()
        {
            int e = Obd.EsperaContacto, v = Obd.AvisoContacto; Que(e == 0 && v >= 7500, "el Palio tardó 5,2 s en contestar con el contacto puesto: no se avisa antes: " + v); Obd.EsperaContacto = 25; Obd.AvisoContacto = 40;
            try
            {
                foreach (string id in new[] { "sano", "viejo" })
                {
                    var a = AutoVirtual.Crear(id); a.DemoraMs = 1; a.SinContacto = true; var o = new Obd(new CanalVirtual(a)); var pasos = new List<string>(); string mal2 = "";
                    var h = new Thread(delegate() { try { o.Conectar(delegate(string s, int n) { lock (pasos) if (!pasos.Contains(s)) pasos.Add(s); }); } catch (Exception ex) { mal2 = ex.Message; } }); h.Start();
                    for (int i = 0; i < 200 && !o.FaltaContacto; i++) Thread.Sleep(20); bool aviso = o.FaltaContacto; Thread.Sleep(1500); bool sigue = h.IsAlive; a.SinContacto = false; h.Join(20000);
                    Que(aviso && sigue && o.Conectado && !o.FaltaContacto && mal2 == "" && pasos.Contains(Obd.PoneContacto), "poner el contacto después (" + id + "): " + aviso + sigue + o.Conectado + " " + mal2); o.Dispose();
                }
                // Si nunca lo pone, termina y dice qué hacer
                Obd.EsperaContacto = 1; string dijo = ""; var b = AutoVirtual.Crear("sano"); b.DemoraMs = 0; b.SinContacto = true; try { using (var o = new Obd(new CanalVirtual(b))) o.Conectar(null); } catch (Exception ex) { dijo = ex.Message; } Que(dijo == Obd.NoContesta, "nunca lo pone: " + dijo);
            }
            finally { Obd.EsperaContacto = e; Obd.AvisoContacto = v; }
        }

        // Las luces: una tarjeta que está solo si el auto avisa, con el dibujo de esa luz. «Carrocería» ya no muestra siempre una puerta
        static void Luces()
        {
            PruebaEscucha.Espia e; var rv = PruebaEscucha.Conectar(Auto("palio", 0), out e).Revisar(null, "", ""); var r = Repaso.De(rv); var l = r.Buscar("luces"); var ca = r.Buscar("carroceria");
            Que(l != null && l.Cosas.Count == 1 && l.Cosas[0].Codigo == "B1015" && l.Cosas[0].Titulo == "Luz de la patente" && l.Cosas[0].Rueda == "atras" && l.Cosas[0].Imagen == "luzpatente", "la luz de la patente del Palio: " + (l == null ? "sin tarjeta" : l.Cosas.Count + " " + l.Cosas[0].Titulo + " " + l.Cosas[0].Imagen + " " + l.Cosas[0].Rueda));
            Que(ca == null || !ca.Cosas.Exists(delegate(Cosa c) { return c.Imagen == "puerta"; }), "Carrocería sin puerta: " + (ca == null ? "" : ca.Cosas[0].Titulo + " " + ca.Cosas[0].Imagen));
            foreach (string id in new[] { "sano", "fallas", "c3" }) { rv = PruebaEscucha.Conectar(Auto(id, 0), out e).Revisar(null, "", ""); Que(Repaso.De(rv).Buscar("luces") == null, "sin avisos de luces no hay tarjeta: " + id); }
            // Todas las que puede avisar la carrocería de esos Fiat, y las de la norma
            var de = new Dictionary<string, string> { { "B1007", "optica" }, { "B1009", "optica" }, { "B100B", "farotrasero" }, { "B100D", "antiniebla" }, { "B100F", "optica" }, { "B1016", "farotrasero" }, { "B101B", "farotrasero" }, { "B101C", "optica" }, { "B102E", "optica" }, { "B0228", "antiniebla" }, { "B0235", "farotrasero" }, { "B0239", "luzpatente" }, { "B0811", "optica" }, { "B0841", "farotrasero" },
                { "B1017", "" }, { "B1019", "" }, { "B101A", "" }, { "B101D", "" }, { "B1025", "" }, { "B1010", "" }, { "B0260", "" }, { "B0240", "" }, { "B1006", "tanque" }, { "B1020", "alternador" }, { "B1029", "puerta" } };
            foreach (var kv in de)
            {
                rv = new Revision { Familia = "fiat" }; var m = new ModuloLeido { Tipo = "carroceria", Estado = "ok" }; m.Errores.Add(new ErrorModulo { Codigo = kv.Key, Estado = 0x0D, Info = CodigosDb.Buscar(kv.Key, kv.Key[1] == '0' ? "" : "fiat50") }); rv.Modulos.Add(m); r = Repaso.De(rv);
                var t = r.Tarjetas.Find(delegate(Tarjeta x) { return x.Cosas.Exists(delegate(Cosa c) { return c.Codigo == kv.Key; }); }); string ti = t == null ? "nada" : t.Id, im = t == null ? "" : t.Cosas[0].Imagen; bool luz = kv.Value == "optica" || kv.Value == "farotrasero" || kv.Value == "antiniebla" || kv.Value == "luzpatente";
                Que((ti == "luces") == luz && (kv.Value.Length == 0 ? ti == "carroceria" && im == "ecu" : im == kv.Value), kv.Key + " va en " + ti + " con " + im);
            }
            r = Repaso.De(new Revision()); Que(r.Buscar("luces") == null && r.Buscar("carroceria") == null, "sin leer nada, tampoco");
        }

        // «Cortar» y Escape: para enseguida, no guarda nada a medias y se puede empezar de nuevo
        static void Cortar()
        {
            int e = Obd.EsperaContacto; Obd.EsperaContacto = 60; string corto = new Cortado().Message;
            try
            {
                var s = new Sesion(); var t = s.Conectar("virtual", "sinrespuesta"); for (int i = 0; i < 200 && !t.FaltaContacto; i++) Thread.Sleep(20); bool aviso = t.FaltaContacto; t.Cancelada = true; var r = System.Diagnostics.Stopwatch.StartNew(); t.Esperar(20000);
                Que(aviso && t.Terminada && r.ElapsedMilliseconds < 3000 && t.Error == corto && s.Obd == null, "cortar mientras busca: " + aviso + " " + r.ElapsedMilliseconds + " " + t.Error);
                Esperar(s.Conectar("virtual", "sano")); t = s.Revisar("", "", ""); Thread.Sleep(150); bool iba = !t.Terminada; t.Cancelada = true; r = System.Diagnostics.Stopwatch.StartNew(); t.Esperar(20000);
                Que(iba && t.Terminada && r.ElapsedMilliseconds < 3000 && t.Error == corto && s.Ultima == null && s.UltimoInforme == "", "cortar la revisión: " + iba + " " + r.ElapsedMilliseconds + " " + t.Error);
                s.Desconectar(); Esperar(s.Conectar("virtual", "sano")); var rv = (Revision)Esperar(s.Revisar("", "", "")); Que(rv != null && rv.Resultado == "ok", "después de cortar se revisa igual"); s.Desconectar();
            }
            finally { Obd.EsperaContacto = e; }
        }

        // Dos conexiones con el mismo auto: en contacto y, un rato después, en marcha. No se pierde nada, y dice a qué hora se leyó
        static void Antes(string carpeta)
        {
            var s = new Sesion(); string era = Historial.Carpeta; Historial.Carpeta = Path.Combine(carpeta, "historial"); Sesion.CarpetaCopias = Path.Combine(carpeta, "copias");
            try
            {
                Esperar(s.Conectar("virtual", "c3")); var a = ((CanalVirtual)((CanalRegistrado)s.Obd.Elm.Canal).Dentro).Auto; a.DemoraMs = 0; a.Quieto = true; var r1 = (Revision)Esperar(s.Revisar("", "", "")); r1.Fecha = r1.Fecha.AddMinutes(-9); s.Desconectar();
                Esperar(s.Conectar("virtual", "c3")); a = ((CanalVirtual)((CanalRegistrado)s.Obd.Elm.Canal).Dentro).Auto; a.DemoraMs = 0; a.Quieto = true; a.Ecus[0].Pids[0x0C] = Rpm(800); var r2 = (Revision)Esperar(s.Revisar("", "", "")); s.Desconectar();
                var f = r2.Modulos.Find(delegate(ModuloLeido m) { return m.Tipo == "frenos"; }); Que(r2.EnMarcha && f != null && f.Estado == "ok" && f.Nota.Contains("leído a las ") && r2.MotorPropio != null && r2.Codigos.Exists(delegate(CodigoLeido c) { return c.Codigo == "P0460"; }) && !double.IsNaN(r2.TensionApagado), "revisar de nuevo no pierde lo anterior: " + (f == null ? "sin frenos" : f.Estado + " " + f.Nota));
                Esperar(s.Conectar("virtual", "sano")); var r3 = (Revision)Esperar(s.Revisar("", "", "")); s.Desconectar(); Que(r3.MotorPropio == null && !r3.Codigos.Exists(delegate(CodigoLeido c) { return c.Codigo == "P0460"; }), "y no se le pega a otro auto");
            }
            finally { Historial.Carpeta = era; Sesion.CarpetaCopias = null; }
        }

        // Lo que mide Claude con el motor en marcha y caliente llega al resultado
        static void Charla(string carpeta)
        {
            var b = new StringBuilder("# McKay CarScan - registro del adaptador (formato 1)\n# === CONEXION 1 === REAL · 2026-12-25 21:12:00 · puerto\n"); double t = 1; Action<string, string> q = delegate(string p, string r) { b.Append(t.ToString("0.000", CultureInfo.InvariantCulture).PadLeft(9)).Append("  >   ").Append(p).Append("\\r\n"); t += 0.1; b.Append(t.ToString("0.000", CultureInfo.InvariantCulture).PadLeft(9)).Append("  <   ").Append(r).Append("\\r\\r\n"); t += 0.1; };
            q("ATZ", "ELM327 v1.4b"); q("ATSP6", "OK"); q("0100", "7E8 06 41 00 BE 3E B8 11"); q("010C", "7E8 04 41 0C 00 00");
            for (int i = 0; i < 8; i++) { q("010C", "7E8 04 41 0C 0C 80"); q("0103", "7E8 04 41 03 02 00"); q("0105", "7E8 03 41 05 82"); q("0107", "7E8 03 41 07 94"); q("0106", "7E8 03 41 06 " + (0x86 + i % 3).ToString("X2")); q("ATRV", "14.2V"); }
            var g = Cinta.DeTexto(b.ToString(), ""); var rv = new Revision { TensionBateria = 12.3, Combustible = "Nafta" }; rv.Fecha = new DateTime(2026, 12, 25, 21, 12, 0); rv.Instantaneos.Add(Pids.Decodificar(0x0C, Rpm(0), "")); Evaluador.Evaluar(rv); string antes = rv.Resultado;
            bool si = Juntar.DeLaCharla(rv, g, rv.Fecha); Evaluador.Evaluar(rv);
            Que(antes == "ok" && si && rv.EnMarcha && rv.MezclaB1 > 20 && rv.MezclaB1 < 22 && rv.MedidasMezcla == 8 && rv.TensionBateria == 14.2 && rv.TensionApagado == 12.3 && rv.Resultado == "atencion" && H(rv, "La computadora agrega nafta (+21 %, banco 1)") != null, "lo medido en la charla: " + si + " " + rv.MezclaB1 + " (" + rv.MedidasMezcla + ") " + rv.TensionBateria + " " + Titulos(rv));
            // En frío no se juzga
            g = Cinta.DeTexto(b.ToString().Replace("41 05 82", "41 05 40"), ""); rv = new Revision { TensionBateria = 12.3 }; rv.Instantaneos.Add(Pids.Decodificar(0x0C, Rpm(0), "")); Juntar.DeLaCharla(rv, g, DateTime.MinValue); Evaluador.Evaluar(rv); Que(double.IsNaN(rv.MezclaB1) && H(rv, "La computadora agrega") == null, "en frío no se juzga");
        }

        static EntradaHistorial E(string carpeta, string nombre, int hora, string vin, string patente, string programa)
        {
            var f = new DateTime(2026, 12, 25, 10, 0, 0).AddHours(hora); string ruta = Path.Combine(carpeta, nombre + ".html"); File.WriteAllText(ruta, "x");
            if (programa.Length > 0) { var s = new StringBuilder("# McKay CarScan - registro del adaptador (formato 1)\n# === CONEXION 1 === REAL · 2026-12-25 10:00:00 · puerto\n    1.000  >   ATZ\\r\n    1.100  <   ELM327\\r\\r\n    1.200  >   ATSP6\\r\n    1.300  <   OK\\r\\r\n    1.400  >   0904\\r\n    1.500  <   7E8 10 13 49 04 01 "); foreach (char c in programa.Substring(0, 3)) s.Append(((int)c).ToString("X2")).Append(' '); s.Append("\\r7E8 21 "); foreach (char c in programa.Substring(3, 7)) s.Append(((int)c).ToString("X2")).Append(' '); s.Append("\\r7E8 22 00 00 00 00 00 00 00 \\r\\r\n"); File.WriteAllText(Path.ChangeExtension(ruta, ".txt"), s.ToString(), Encoding.UTF8); }
            return new EntradaHistorial { Fecha = f, Vin = vin, Patente = patente, Marca = "Fiat", Anio = "", Modelo = "Fiat Palio", Resultado = "ok", ResultadoTexto = "x", Archivo = ruta };
        }
        static void PorAuto(string carpeta)
        {
            string era = Historial.Carpeta, c = Path.Combine(carpeta, "porauto"); if (Directory.Exists(c)) Directory.Delete(c, true); Directory.CreateDirectory(c); Historial.Carpeta = c;
            try
            {
                var l = new List<EntradaHistorial> { E(c, "a1", 0, "936CLYFZ0GB000111", "", ""), E(c, "a2", 48, "936CLYFZ0GB000111", "AA123BB", ""), E(c, "b1", 1, "936CLYFZ0GB000222", "", ""), E(c, "p1", 2, "", "", "313BB15XXX"), E(c, "p2", 3, "", "", "313BB15XXX"), E(c, "p3", 60, "", "", "313BB15XXX"), E(c, "q1", 4, "", "", ""), E(c, "a3", 70, "", "aa 123 bb", "") };
                var g = HistorialPorAuto.Agrupar(l); Func<string, AutoHistorial> de = delegate(string n) { return HistorialPorAuto.De(g, n + ".html"); };
                Que(g.Count == 5 && de("a1") == de("a2") && de("a1") == de("a3") && de("a1").Veces.Count == 3 && de("b1").Veces.Count == 1, "por el chasis y la patente: " + g.Count);
                Que(de("p1") == de("p2") && de("p3") != de("p1") && de("q1").Veces.Count == 1, "sin chasis: el mismo programa el mismo día sí, otro día no");
                var par = HistorialPorAuto.ParaPreguntar(g); Que(par != null && (par[0] == de("p3") || par[1] == de("p3")), "con la duda, pregunta"); if (par == null) return;
                HistorialPorAuto.Juntar(par[0], par[1]); g = HistorialPorAuto.Agrupar(l); Que(g.Count == 4 && de("p1").Veces.Count == 3 && HistorialPorAuto.ParaPreguntar(g) == null, "con el sí los junta: " + g.Count);
                HistorialPorAuto.Separar("p3.html"); g = HistorialPorAuto.Agrupar(l); Que(de("p1").Veces.Count == 2 || de("p3").Veces.Count == 1, "y se puede separar"); Que(l.TrueForAll(delegate(EntradaHistorial e) { return File.Exists(e.Archivo); }), "no borra nada");
            }
            finally { Historial.Carpeta = era; }
        }

        // Copiar el auto deja también el informe completo: con la carga y la mezcla del motor en marcha
        static void Copiar(string carpeta)
        {
            var s = new Sesion(); string era = Historial.Carpeta, autos = AutosCopiados.Carpeta, clave = AutosCopiados.ArchivoClave; Historial.Carpeta = Path.Combine(carpeta, "historial"); AutosCopiados.Carpeta = Path.Combine(carpeta, "virtuales"); AutosCopiados.ArchivoClave = Path.Combine(carpeta, "clave"); Sesion.CarpetaCopias = Path.Combine(carpeta, "copias");
            try
            {
                Esperar(s.Conectar("virtual", "c3")); var a = ((CanalVirtual)((CanalRegistrado)s.Obd.Elm.Canal).Dentro).Auto; a.DemoraMs = 0; a.Quieto = true; var rv = (Revision)Esperar(s.Revisar("", "", "")); bool antes = rv.EnMarcha; Esperar(s.CopiarAuto("", "", ""));
                Que(!antes && s.Copiando.Termino && s.Ultima.EnMarcha && !double.IsNaN(s.Ultima.TensionApagado) && s.Ultima.Codigos.Exists(delegate(CodigoLeido c) { return c.Codigo == "P0460"; }), "al copiar, el informe suma lo del motor prendido: " + s.Ultima.EnMarcha + " " + s.Copiando.Corte); s.Desconectar();
            }
            finally { Historial.Carpeta = era; AutosCopiados.Carpeta = autos; AutosCopiados.ArchivoClave = clave; Sesion.CarpetaCopias = null; }
        }

        // ---- La regla de la 0.30: verde o rojo solo si lo dijo el auto; con fuente, amarillo como mucho; sin fuente, el número solo ----
        static Revision Con(int rpm, Action<Revision> pone, params string[] codigos)
        {
            var rv = new Revision { Monitores = EstadoMonitores.Desde(new byte[] { 0, 7, 0x61, 0 }) }; rv.Instantaneos.Add(Pids.Decodificar(0x0C, Rpm(rpm), ""));
            foreach (var c in codigos) rv.Codigos.Add(new CodigoLeido { Codigo = c.Split('|')[0], Tipo = c.Split('|')[1], Modulo = "Motor", Ecu = "7E8" });
            if (pone != null) pone(rv); Evaluador.Evaluar(rv); return rv;
        }
        static string[] Cuadro(Revision rv, string id) { return Informe.Cuadros(rv).Find(delegate(string[] x) { return x[0] == id; }); }
        static Renglon Fila(Revision rv, string grupo, string nombre) { var g = Reporte.Historia(rv).Find(delegate(GrupoInforme x) { return x.Id == grupo; }); return g == null ? null : g.Filas.Find(delegate(Renglon x) { return x.Nombre == nombre || x.Nombre.StartsWith(nombre + ", ", StringComparison.Ordinal) || x.Nombre.StartsWith(nombre + " y ", StringComparison.Ordinal); }); }

        static void Color()
        {
            // Recién borradas: que no haya fallas no va en verde en ningún lado
            foreach (var x in new[] { "14 200 9000 si", "9000 14 9000 si", "9000 200 399 si", "322 15 400 no", "9120 210 16000 no" })
            {
                var q = x.Split(' '); var rv = Con(800, delegate(Revision r) { r.KmDesdeBorrado = double.Parse(q[0]); r.ArranquesDesdeBorrado = double.Parse(q[1]); r.MinutosDesdeBorrado = double.Parse(q[2]); });
                bool hace = q[3] == "si"; string e = Cuadro(rv, "errores")[3], l = Cuadro(rv, "luz")[3]; var m = Repaso.De(rv).Buscar("motor");
                Que((rv.BorradoHace.Length > 0) == hace && e == (hace ? "dato" : "ok") && l == e && (m.Nivel == "ok") != hace && Fila(rv, "fallas", "Guardadas").Nivel == e, "borrado " + x + ": " + rv.BorradoHace + " / " + e + " " + l + " " + m.Nivel);
            }
            // El rojo de una falla lo decide el auto, no una lista de palabras
            var a = Con(800, null, "P0420|Guardado"); Que(a.Resultado == "atencion" && Evaluador.NivelDe(a.Codigos[0], a) == "atencion", "guardada, con la luz apagada: " + a.Resultado);
            a = Con(800, delegate(Revision r) { r.Monitores = EstadoMonitores.Desde(new byte[] { 0x81, 7, 0x61, 0 }); }, "P0420|Guardado", "P0300|Pendiente"); Que(a.Resultado == "problema" && Evaluador.NivelDe(a.Codigos[0], a) == "problema" && Evaluador.NivelDe(a.Codigos[1], a) == "atencion", "con la luz prendida: " + a.Resultado);
            a = Con(800, null, "P0420|Permanente"); Que(Evaluador.NivelDe(a.Codigos[0], a) == "problema", "permanente");
            // Una falla guardada que se volvió a ver en el último viaje no está «sin confirmar»
            a = Con(800, null, "P0444|Guardado", "P0444|Pendiente", "P0113|Pendiente"); Que(Fila(a, "fallas", "Vistas una sola vez").Valor == "P0113" && Fila(a, "fallas", "Guardadas").Nota.Contains("la misma"), "guardada y pendiente a la vez: " + Fila(a, "fallas", "Vistas una sola vez").Valor + " " + Fila(a, "fallas", "Guardadas").Nota);
            a = Con(800, delegate(Revision r) { r.NoSoportado.Add("Fallas pendientes"); }); Que(Fila(a, "fallas", "Vistas una sola vez") == null, "si no las informa, no dice que no hay");
            // El contador de la luz lleno no es un número
            a = Con(800, delegate(Revision r) { r.KmConLuz = 65535; }); Que(H(a, "La luz de falla estuvo prendida") == null, "contador lleno: " + Titulos(a));
            // Las fallas de encendido se muestran; si el motor no las marcó, sin opinar
            var m6 = new List<Prueba06>(); foreach (int c in new[] { 1, 2 }) m6.AddRange(Modo06.Desde(new byte[] { 0x46, (byte)(0xA1 + c), 0x0B, 0x24, 0, (byte)(c == 2 ? 60 : 0), 0, 0, 0xFF, 0xFF }));
            a = Con(800, delegate(Revision r) { r.Modo06 = m6; }); var n = Resumen.NivelPorCilindro(a); Que(n.Count == 2 && n[1] == "ok" && n[2] == "dato" && H(a, "El motor contó fallas de encendido") != null && a.Resultado == "ok", "60 fallas sin marcar: " + n.Count + " " + a.Resultado + " " + Titulos(a));
            a = Con(800, delegate(Revision r) { r.Modo06 = m6; }, "P0302|Pendiente"); Que(Resumen.NivelPorCilindro(a)[2] == "atencion", "marcadas por el motor");
        }

        static void Kms()
        {
            Func<double, double, Revision> de = delegate(double anotado, double motor) { var rv = new Revision { KmTablero = anotado.ToString("0", CultureInfo.InvariantCulture), Monitores = EstadoMonitores.Desde(new byte[] { 0, 7, 0x61, 0 }) }; rv.Kms.Add(new KmLeido { Lugar = "motor", Km = motor, Certeza = "probable" }); Evaluador.Evaluar(rv); return rv; };
            foreach (var x in new[] { "235800 235804 coincide ok", "235800 235700 coincide ok", "235800 229000 parecidos dato", "235800 180000 revisar atencion", "98000 148250 nocoincide problema" })
            {
                var q = x.Split(' '); var rv = de(double.Parse(q[0]), double.Parse(q[1])); var c = Cuadro(rv, "km"); string col = Paleta.Km(rv, rv.Kms[0]);
                Que(rv.Km.Resultado == q[2] && c[3] == q[3] && c[2].StartsWith(double.Parse(q[0]).ToString("N0", new CultureInfo("es-AR")), StringComparison.Ordinal) && (col == Paleta.Verde) == (q[2] == "coincide"), "km " + x + ": " + rv.Km.Resultado + " " + c[3] + " " + c[2] + " " + c[4] + " " + col);
                if (q[2] == "parecidos") Que(c[4].Contains("6.800 km de diferencia"), "dice cuánta diferencia hay: " + c[4]);
            }
            // Un km de hace tiempo (una falla guardada, la última limpieza de los frenos) no confirma los de hoy: ni verde ni «coinciden»
            var v = new Revision { KmTablero = "87450" }; v.Kms.Add(new KmLeido { Lugar = "ultimouso", Km = 87102, Certeza = "probable" }); Evaluador.Evaluar(v);
            Que(v.Km.Resultado != "coincide" && Paleta.Km(v, v.Kms[0]) != Paleta.Verde, "la última limpieza no confirma: " + v.Km.Resultado);
            // Ni las horas ni los arranques cambian lo que se dice de los km
            foreach (double h in new[] { 300.0, 90000.0 }) { var rv = new Revision { KmTablero = "100000", HorasMotor = h, Arranques = 60000, ArranquesComo = "leido" }; Evaluador.Evaluar(rv); Que(rv.Km.Resultado == "nosesabe" && rv.Km.Nivel == "info" && Cuadro(rv, "km")[3] == "info", "horas y arranques: " + rv.Km.Titulo); }
        }

        static void Numeros()
        {
            var c = new ContextoVivo { Rpm = 800, Temp = 95, Vel = 0 }; var ult = new List<double> { 800, 1100, 700, 1000, 760, 820 };
            foreach (var x in new[] { new[] { 0x05, 108.0 }, new[] { 0x05, 80.0 }, new[] { 0x0C, 800.0 }, new[] { 0x0C, 1400.0 }, new[] { 0x0B, 60.0 }, new[] { 0x5C, 125.0 }, new[] { 0x11, 14.0 }, new[] { 0x06, 9.0 } })
            { var e = Vivo.Juzgar((int)x[0], x[1], ult, c); Que(e.Nivel == "dato", "sin fuente, el número solo: " + ((int)x[0]).ToString("X2") + " " + x[1] + " " + e.Nivel + " " + e.Palabra); }
            foreach (var x in new[] { new[] { 0x42, 14.1, 0 }, new[] { 0x42, 15.4, 1 }, new[] { 0x42, 12.9, 0 }, new[] { 0x07, 9.0, 0 }, new[] { 0x07, 12.0, 1 }, new[] { 0x05, 119.0, 1 } })
            { var e = Vivo.Juzgar((int)x[0], x[1], ult, c); Que(e.Nivel == (x[2] > 0 ? "atencion" : "dato") && e.Palabra != "Normal" && e.Palabra != "Mal", "con fuente, amarillo como mucho: " + ((int)x[0]).ToString("X2") + " " + x[1] + " " + e.Nivel + " " + e.Palabra); }
        }

        // Cada referencia, con su fuente; y ninguna de las que se sacaron
        static void Fuentes(string app)
        {
            var ids = new List<string>(); foreach (var l in File.ReadAllLines(Path.Combine(app, "datos\\fuentes.tsv"), Encoding.UTF8)) if (l.Length > 0 && l[0] != '#') ids.Add(l.Split('\t')[0]);
            Que(!ids.Contains("taller"), "«estándar de taller» no es una fuente"); foreach (var x in new[] { "bosch", "varta", "hella", "gm-mezcla", "california", "epa", "peugeot-manual" }) Que(ids.Contains(x), "falta la fuente " + x);
            foreach (var x in new[] { "regla:bateria", "regla:mezcla", "regla:borrado", "arranque:bateria" }) { var f = Fichas.De(x); Que(f != null && f.Fuentes.Count > 0, "sin fuente: " + x); }
            Que(Fichas.De("codigo:P0420").Porque.Contains("lo escribimos nosotros"), "las causas de un código no son de la norma");
            // Las correas: el plazo, solo si es de ese modelo; y el dibujo, una correa
            foreach (var x in MalaFama.Todos)
            {
                if (!x.Falla.Id.StartsWith("correa", StringComparison.Ordinal)) continue; string t = x.Falla.Mirar; bool plazo = System.Text.RegularExpressions.Regex.IsMatch(t, @"\d\d\.000 km o \d+ años");
                Que(x.Falla.Imagen == "correa", "dibujo de " + x.Id + ": " + x.Falla.Imagen); Que(plazo || t.Contains("no lo encontramos"), "plazo de " + x.Id + ": " + t); if (x.Falla.Id == "correa-citroen" || x.Falla.Id == "correa-ds" || x.Falla.Id == "correa-chevrolet" || x.Falla.Id == "correa-seca-208") Que(!plazo, "plazo prestado en " + x.Id);
            }
            foreach (var x in new[] { "core\\Datos.cs|estándar de taller|Dificultad", "core\\Vivo.cs|\"Normal\"|\"Mal\"|ralentí", "core\\Resumen.cs|\"Normal\"", "McKayCarScan.ps1|Dificultad|Arreglo:", "ui\\Ventana.xaml|Causas más comunes|ReglaArranques" })
            {
                var p = x.Split('|'); string t = File.ReadAllText(Path.Combine(app, p[0]), Encoding.UTF8); for (int i = 1; i < p.Length; i++) if (t.IndexOf(p[i], StringComparison.Ordinal) >= 0) mal.Add("volvió «" + p[i] + "» en " + p[0]);
            }
        }

        // Frases que ya se sacaron una vez y volvieron. Cada auto se lee una sola vez: nada manda a volver otro día
        static void Frases(string app)
        {
            foreach (var x in new[] { "core\\Kilometros.cs|papeles|factura|libreta|VTV", "core\\Reporte.cs|papeles|factura|libreta|otro día|próxima vez", "core\\Copias.cs|otro día|próxima vez|otra vez, para comprobar", "core\\Datos.cs|volvé a revisarlo|No lo compres sin", "McKayCarScan.ps1|Está todo bien'|otro día.'|ya se leyó todo", "ui\\Ventana.xaml|Para la próxima vez" })
            {
                var p = x.Split('|'); string t = File.ReadAllText(Path.Combine(app, p[0]), Encoding.UTF8); for (int i = 1; i < p.Length; i++) if (t.IndexOf(p[i], StringComparison.OrdinalIgnoreCase) >= 0) mal.Add("volvió «" + p[i] + "» en " + p[0]);
            }
        }
    }
}

// MCKAY CARSCAN - Prueba de lo que trae la 0.42: las fallas del motor y sus km en los Ford, los tres grupos, de quién son los km, los arreglos anotados y el resumen de «Datos en vivo». Los números son inventados.
// Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE). Solo para las pruebas: no va en la app.
using System;
using System.Collections.Generic;
using System.IO;

namespace McKayCarScan
{
    public static class PruebaFallas
    {
        static readonly List<string> mal = new List<string>();
        static void Que(bool si, string que) { if (!si) mal.Add(que); }

        public static string Todo(string carpeta)
        {
            mal.Clear(); foreach (var p in new Action[] { LosGrupos, KmDeFord, FordEntero, DeQuienSon, EnVivo, Charla, Tapado, delegate { ElHistorial(carpeta); } }) try { p(); } catch (Exception ex) { mal.Add(p.Method.Name + ": " + ex.GetType().Name + " " + ex.Message + " " + ex.StackTrace); }
            return string.Join("; ", mal.ToArray());
        }

        static ErrorModulo Err(string codigo, int estado, double km) { return new ErrorModulo { Codigo = codigo, Estado = estado, Km = km, Info = CodigosDb.Buscar(codigo, CodigosFord.Familia) }; }
        static ModuloLeido Compu(string tipo, string nombre, params ErrorModulo[] e) { var m = new ModuloLeido { Tipo = tipo, Ecu = "7" + tipo.Length, Estado = "ok" }; m.Errores.AddRange(e); return m; }
        static Revision Con(params ModuloLeido[] l) { var rv = new Revision { Familia = "ford", Marca = "Ford", AnioModelo = "2013", Monitores = EstadoMonitores.Desde(new byte[] { 0, 7, 0x61, 0 }) }; foreach (var m in l) if (m.Tipo == "motor") { rv.MotorPropio = m; foreach (var x in m.Errores) rv.Codigos.Add(new CodigoLeido { Codigo = x.Codigo, Tipo = CodigoLeido.DeLaMarca, Ecu = "7E8", Modulo = "Motor", Info = x.Info, E = x }); } else rv.Modulos.Add(m); Evaluador.Evaluar(rv); return rv; }
        static int Gr(Revision rv, string c) { var j = rv.Juntos().Find(delegate(CodigoJunto x) { return x.Codigo == c; }); return j == null ? 0 : j.Grupo; }

        // ---- Qué va en cada grupo ----
        static void LosGrupos()
        {
            var rv = Con(Compu("frenos", "Frenos (ABS)", Err("C0031", 0x08, double.NaN), Err("U0100", 0x08, double.NaN)), Compu("tablero", "Tablero", Err("U0257", 0x48, 90000), Err("B2BBB", 0x08, double.NaN)),
                Compu("carroceria", "Carrocería", Err("C111A", 0x0C, 120000), Err("B1D00", 0x0C, 100000), Err("B1D01", 0x0C, 100100), Err("B1287", 0x08, 140000)), Compu("estacionar", "Ayuda para estacionar", Err("B1B44", 0x04, 130000)));
            foreach (var x in new[] { "C0031|1", "U0100|3", "U0257|3", "B2BBB|4", "C111A|1", "B1D00|2", "B1D01|2", "B1287|3", "B1B44|2" }) { var p = x.Split('|'); Que(Gr(rv, p[0]).ToString() == p[1], p[0] + " en el grupo " + Gr(rv, p[0]) + " y va en el " + p[1]); }
            var j = rv.Juntos(); string nv; var cu = Informe.Cuadros(rv).Find(delegate(string[] c) { return c[0] == "errores"; });
            Que(Grupos.Corto(j) == "2 para mirar" && cu[2] == "2 para mirar" && Grupos.ParaElMenu(j) == 2, "el número es el de lo que hay que mirar: " + Grupos.Corto(j) + " / " + cu[2] + " / " + Grupos.ParaElMenu(j));
            string f = Grupos.Frase(j); Que(f.StartsWith("2 fallas para mirar antes de comprar. Además hay una falla que la app no sabe explicar, 3 para arreglar con menos apuro y 3 guardadas de antes.", StringComparison.Ordinal), "la frase: " + f);
            // El número del título es el de la lista, y las de cada parte van juntas, primero las del motor
            rv = Con(Compu("motor", "Motor", Err("P0675", 0x08, 149000), Err("P064C", 0x08, 149000), Err("P0192", 0x08, double.NaN)), Compu("frenos", "Frenos (ABS)", Err("U0100", 0x08, 1000), Err("U3003", 0x08, 2000)), Compu("carroceria", "Carrocería", Err("C111A", 0x0C, 120000), Err("B1115", 0x0C, 120000), Err("B1D00", 0x0C, 100000), Err("B1D01", 0x0C, 100000)));
            j = Grupos.EnOrden(rv.Juntos()); string orden = string.Join(" ", j.ConvertAll(delegate(CodigoJunto x) { return Grupos.Parte(x).Substring(0, 1) + x.Grupo; }).ToArray()); Que(orden == "M1 M1 M1 C1 C1 C2 C2 F3 F3", "juntas por parte: " + orden);
            var re = Repaso.De(rv); Que(re.Titulo == "5 fallas para mirar" && Grupos.Corto(j) == "5 para mirar" && Grupos.ParaElMenu(j) == 5 && re.Tambien == "Además hay 2 fallas para arreglar con menos apuro y 2 guardadas de antes.", "el mismo número en todos lados: " + re.Titulo + ". " + re.Tambien);
            var mo = re.Buscar("motor"); Que(mo.Cosas.Count == 3 && mo.Estado == "3 fallas" && re.Donde(mo.Cosas[0]) == "Motor · 1 de 3" && re.Donde(mo.Cosas[2]) == "Motor · 3 de 3", "el motor: " + mo.Estado + " " + re.Donde(mo.Cosas[0]));
            Que(re.Buscar("frenos").Estado == "2 de antes", "la tarjeta de los frenos cuenta las dos que guardó: " + re.Buscar("frenos").Estado); int sueltas = 0; foreach (var t in re.Tarjetas) sueltas += t.Cosas.Count; Que(sueltas == 7 && re.Cosas.Count == 7, "ninguna se pierde ni se repite: " + sueltas + " " + re.Cosas.Count);
            // Solo viejas: no es amarillo ni suma en el menú. Y nunca desaparecen
            rv = Con(Compu("tablero", "Tablero", Err("U0257", 0x08, 90000))); j = rv.Juntos(); cu = Informe.Cuadros(rv).Find(delegate(string[] c) { return c[0] == "errores"; }); nv = cu[3]; Que(Gr(rv, "U0257") == 3 && Grupos.ParaElMenu(j) == 0 && nv == "dato" && cu[2] == "1 de antes" && Grupos.Frase(j) == "Hay una falla guardada de antes.", "solo una vieja: " + cu[2] + " " + nv + " " + Grupos.Frase(j));
            // Lo que no se sabe explicar nunca queda entre las viejas
            rv = Con(Compu("carroceria", "Carrocería", Err("B2BBB", 0x08, 1000))); Que(Gr(rv, "B2BBB") == 4 && Grupos.ParaElMenu(rv.Juntos()) == 1, "sin explicación y vieja: " + Gr(rv, "B2BBB"));
            // Motor y airbag, siempre para mirar, aunque sean viejas. La que dice que no pasó en este uso, también
            rv = Con(Compu("motor", "Motor", Err("P0675", 0x48, 149000))); Que(rv.Juntos().Count == 1 && Gr(rv, "P0675") == 1, "la del motor: " + rv.Juntos().Count);
            rv = Con(); rv.Airbag = Compu("airbag", "Airbag", Err("B0001", 0x08, double.NaN)); Evaluador.Evaluar(rv); Que(Gr(rv, "B0001") == 1, "la del airbag: " + Gr(rv, "B0001")); rv = Con(); rv.Airbag = Compu("airbag", "Airbag", Err("U0100", 0x08, double.NaN)); Evaluador.Evaluar(rv); Que(Gr(rv, "U0100") == 1, "una de red, vieja, en el airbag: " + Gr(rv, "U0100"));
            // Una marca que no dice cómo está cada falla: no se supone que es vieja
            var s = Err("C0031", 0, double.NaN); s.SinEstado = true; var b = Err("B1D00", 0, double.NaN); b.SinEstado = true; rv = Con(Compu("frenos", "Frenos", s), Compu("carroceria", "Carrocería", b)); Que(Gr(rv, "C0031") == 1 && Gr(rv, "B1D00") == 2, "sin estado: " + Gr(rv, "C0031") + " " + Gr(rv, "B1D00"));
            // Lo anotó otra computadora, pero habla del ABS o del motor: si sigue pasando, es para mirar
            rv = Con(Compu("tablero", "Tablero", Err("U0121", 0x0D, 100), Err("U0100", 0x0C, 100), Err("U0131", 0x08, 100))); Que(Gr(rv, "U0121") == 1 && Gr(rv, "U0100") == 1 && Gr(rv, "U0131") == 3, "el tablero habla de los frenos: " + Gr(rv, "U0121") + " " + Gr(rv, "U0100") + " " + Gr(rv, "U0131"));
            // La misma falla, vieja en una computadora y de ahora en otra: vale la de ahora
            rv = Con(Compu("carroceria", "Carrocería", Err("B1D00", 0x08, 100)), Compu("estacionar", "Ayuda para estacionar", Err("B1D00", 0x0D, 100))); Que(Gr(rv, "B1D00") == 2, "vieja en una y de ahora en otra: " + Gr(rv, "B1D00"));
            Que(Grupos.Corto(new List<CodigoJunto>()) == "Sin fallas" && Grupos.Frase(new List<CodigoJunto>()) == "", "sin fallas");
            // El arreglo anotado
            var k = Err("P0675", 8, 100000); Que(Grupos.ConArreglo(k, 120000) == "antes del arreglo" && Grupos.ConArreglo(k, 90000) == "después del arreglo" && Grupos.ConArreglo(k, double.NaN) == "" && Grupos.ConArreglo(k, 0) == "" && Grupos.ConArreglo(Err("P0675", 8, double.NaN), 90000) == "" && Grupos.ConArreglo(null, 1) == "", "antes o después del arreglo");
            rv = Con(Compu("motor", "Motor", Err("P0675", 8, 149000))); rv.Arreglo = "motor hecho."; rv.ArregloKm = "148.500"; var q = rv.Juntos()[0]; Que(q.MasTexto(rv.KmArreglo).Contains("después del arreglo") && rv.ArregloTexto == "Arreglo que anotaste: motor hecho, a los 148.500 km", "con el arreglo: " + q.MasTexto(rv.KmArreglo) + " " + rv.ArregloTexto);
            rv.ArregloKm = "no sé"; Que(double.IsNaN(rv.KmArreglo) && q.MasTexto(rv.KmArreglo).IndexOf("arreglo", StringComparison.Ordinal) < 0, "km del arreglo mal escritos");
        }

        // ---- La foto de cada falla de un Ford ----
        static byte[] Foto(long reloj, int a, int b, int c) { return new byte[] { 1, 2, 0xDD, 0, (byte)(reloj >> 24), (byte)(reloj >> 16), (byte)(reloj >> 8), (byte)reloj, 0xDD, 1, (byte)a, (byte)b, (byte)c }; }
        static void KmDeFord()
        {
            var hoy = new DateTime(2027, 1, 1); int km = 149049; var e = Err("B1D00", 8, double.NaN);      // 02 46 39
            Que(DetalleFalla.LeerFord(Foto(10 * 864000, 2, 0x46, 0x39), 150000, 40 * 864000, hoy, e) && e.Km == km && e.Fecha.Value.Date == new DateTime(2026, 12, 2) && e.FechaCerca, "derechos: " + e.Km + " " + e.Fecha);
            e = Err("B1D00", 8, double.NaN); Que(DetalleFalla.LeerFord(Foto(1, 0x39, 0x46, 2), 150000, 0, hoy, e) && e.Km == km && e.Fecha == null, "al revés, y sin reloj no hay fecha: " + e.Km);
            Que(double.IsNaN(DetalleFalla.KmFord(1, 0, 2, double.NaN)) && double.IsNaN(DetalleFalla.KmFord(1, 0, 2, 200000)), "si pueden ser las dos, ninguna");
            Que(DetalleFalla.KmFord(1, 0, 1, double.NaN) == 65537 && double.IsNaN(DetalleFalla.KmFord(0, 0, 0, 1000)) && double.IsNaN(DetalleFalla.KmFord(0xFF, 0xFF, 0xFF, 1000)), "iguales, en cero y vacíos");
            Que(DetalleFalla.KmFord(0, 200, 0, 60000) == 51200, "en el medio"); double mas = DetalleFalla.KmFord(3, 0, 0x10, 150000); Que(double.IsNaN(mas) || mas <= 150005, "nunca más que el tablero: " + mas);
            foreach (var d in new[] { null, new byte[0], new byte[] { 1, 2, 0xDD }, new byte[] { 1, 2, 0xDD, 1, 0, 0, 0, 0, 0xDD, 0, 1, 2, 3 }, Foto(0, 0, 0, 0) }) { e = Err("B1D00", 8, double.NaN); Que(!DetalleFalla.LeerFord(d, 150000, 1, hoy, e) && double.IsNaN(e.Km) && e.Fecha == null, "una foto que no sirve: " + (d == null ? "nada" : BitConverter.ToString(d))); }
            // El reloj dio la vuelta
            e = Err("B1D00", 8, double.NaN); DetalleFalla.LeerFord(Foto(0xFFFFFFFFL - 864000 + 1, 2, 0x46, 0x39), 150000, 864000, hoy, e); Que(e.Fecha != null && Math.Round((hoy - e.Fecha.Value).TotalDays) == 2, "el reloj dio la vuelta: " + e.Fecha);
        }

        // ---- Una Ranger de punta a punta, con el tablero por los contactos 3 y 11 ----
        static ModuloVirtual Falla(ModuloVirtual m, string e, long reloj, int km, bool alReves)
        {
            m.Errores.Add(e); var g = e.Split('-'); var c = AutoVirtual.DtcBytes(g[0]); int a = km >> 16, b = km >> 8 & 255, d = km & 255; if (km > 0) m.Datos["1904" + c[0].ToString("X2") + c[1].ToString("X2") + g[1] + "FF"] = alReves ? Foto(reloj, d, b, a) : Foto(reloj, a, b, d); else m.Datos["1904" + c[0].ToString("X2") + c[1].ToString("X2") + g[1] + "FF"] = Foto(0, 0, 0, 0); return m;
        }
        static AutoVirtual Ranger()
        {
            var a = AutoVirtual.Crear("fiesta"); a.DemoraMs = 0; a.Stn = true; const string vin = "8AFAR21L0DJ123456"; a.Ecus[0].Vin = vin; a.Modulos.Clear(); a.SegundaVa = 125; a.Manda("ms125", "433", 100, 1, 2, 3, 4);
            byte[] ahora = { 0x10, 0, 0, 0 }; long y = 0x10000000;
            var m = a.Modulo("7E0", "7E8", vin).Km("22DD01", 3, 150000); m.Datos["22DD00"] = ahora; Falla(m, "P0675-00-08", y - 864000, 149900, false); Falla(m, "P0192-00-08", 0, 0, false);
            m = a.Modulo("726", "72E", vin).Km("22DD01", 3, 150000); m.Datos["22DD00"] = ahora; Falla(m, "C111A-15-0C", y - 300 * 864000, 120000, false); Falla(m, "B1287-15-08", y - 2 * 864000, 149800, false);
            m = a.Modulo("760", "768", vin); Falla(m, "U3003-16-08", 0, 0, false);
            m = a.Modulo("720", "728", vin).Km("22DD01", 3, 150000); m.Segunda = true; m.Datos["22DD00"] = ahora; Falla(m, "U0257-00-08", y - 600 * 864000, 100007, true);
            return a;
        }
        static void FordEntero()
        {
            PruebaEscucha.Espia e; var o = PruebaEscucha.Conectar(Ranger(), out e); var rv = o.Revisar(null, "", "150000"); Comprobar(rv, "en vivo"); Que(PruebaModulos.NoEsLeer(e.Mandado) == "", "solo lee: " + PruebaModulos.NoEsLeer(e.Mandado));
            Que(rv.Km.Resultado == "coincide" && Kilometros.DeQuien(rv) == Kilometros.AnotadoIgual, "km: " + rv.Km.Resultado + " " + Kilometros.DeQuien(rv));
            // Guardada y vuelta a abrir, igual
            var v = Ranger(); var reg = new Registrador(); reg.EmpezarConexion("prueba", false); var or = new Obd(new CanalRegistrado(new CanalVirtual(v), reg)); or.Conectar(null); reg.Conectado("prueba"); or.Revisar(null, "", "150000"); reg.Nota("Revisión terminada: prueba");
            string f = Path.GetTempFileName(); reg.Guardar(f); using (var r2 = new Obd(new CanalRepetido(f))) { r2.Conectar(null); Comprobar(r2.Revisar(null, "", "150000"), "guardada"); }
            string t = File.ReadAllText(f); File.Delete(f); Que(!t.Contains("J123456") && !t.Contains("4A 31 32 33 34 35 36"), "el chasis entero quedó en la lectura");
            // Si la computadora dice que no sabe contestar la foto, no se inventa nada y las fallas están igual
            v = Ranger(); foreach (var m in v.Modulos) foreach (var k in new List<string>(m.Datos.Keys)) if (k.StartsWith("1904", StringComparison.Ordinal)) m.Datos.Remove(k); o = PruebaEscucha.Conectar(v, out e); rv = o.Revisar(null, "", ""); Que(rv.Juntos().Count == 6 && !rv.Juntos().Exists(delegate(CodigoJunto j) { return j.ConKm != null; }), "sin la foto: " + rv.Juntos().Count);
            // Otra marca con la misma falla en la lista del motor: se ve, y no se le piden cosas de Ford
            var q = AutoVirtual.Crear("sano"); q.DemoraMs = 0; q.Ecus[0].Vin = "8AJFR22G304512345"; q.Modulos.Clear(); { q.Modulo("7E0", "7E8", q.Ecus[0].Vin).Errores.Add("P0675-00-08"); o = PruebaEscucha.Conectar(q, out e); rv = o.Revisar(null, "", ""); Que(rv.Juntos().Exists(delegate(CodigoJunto j) { return j.Codigo == "P0675"; }) && !e.Mandado.Contains("1904067500FF"), "la lista propia del motor en otra marca (" + rv.Familia + "): " + rv.Juntos().Count); }
        }
        static void Comprobar(Revision rv, string como)
        {
            var s = new List<string>(); foreach (var j in rv.Juntos()) s.Add(j.Codigo + "/" + j.Grupo + "/" + (j.ConKm == null ? "-" : j.ConKm.Km.ToString("0"))); s.Sort(StringComparer.Ordinal); string d = string.Join(" ", s.ToArray());
            Que(d == "B1287/3/149800 C111A/1/120000 P0192/1/- P0675/1/149900 U0257/3/100007 U3003/3/-", "la Ranger, " + como + ": " + d); Que(rv.Juntos().Find(delegate(CodigoJunto j) { return j.Codigo == "P0192"; }).SinKm, "se dice que no guardó los km, " + como);
            var c = rv.Juntos().Find(delegate(CodigoJunto j) { return j.Codigo == "C111A"; }); Que(c.Titulo.StartsWith("Luz de freno derecha", StringComparison.Ordinal), "el nombre de Ford, " + como + ": " + c.Titulo); foreach (var l in new[] { "motor", "carroceria", "tablero" }) Que(rv.Kms.Exists(delegate(KmLeido k) { return k.Lugar == l && k.Km == 150000; }), "km de " + l + ", " + como);
        }

        // ---- De quién son los km ----
        static void DeQuienSon()
        {
            foreach (var x in new[] { "no|coincide|leídos del auto", "no|nosesabe|leídos del auto", "si|coincide|anotados por vos, y el auto dice lo mismo", "si|nocoincide|anotados por vos: el auto dice otra cosa", "si|nosesabe|anotados por vos", "si||anotados por vos", "si|parecidos|anotados por vos" }) { var p = x.Split('|'); string d = Kilometros.DeQuien(p[0] == "si", p[1]); Que(d == p[2], x + ": " + d); }
            Que(Kilometros.DeQuien(new Revision()) == "", "sin km no hay de quién"); var e = new EntradaHistorial { Km = "100000", KmTablero = "", SabeKm = false }; Que(e.KmDeQuien == "", "de las muy viejas no se sabe"); e.SabeKm = true; Que(e.KmDeQuien == "leídos del auto", "sin anotar"); e.KmTablero = "no sé"; Que(e.KmDeQuien == "leídos del auto", "mal anotado"); e.KmTablero = "100.000"; e.KmResultado = "coincide"; Que(e.KmDeQuien == Kilometros.AnotadoIgual, "anotado y coincide");
            // Anotados y el auto no los da: nunca dice que los leyó
            PruebaEscucha.Espia s; var a = AutoVirtual.Crear("sano"); a.DemoraMs = 0; a.Modulos.Clear(); var o = PruebaEscucha.Conectar(a, out s); var rv = o.Revisar(null, "", "88000"); var k = Informe.Cuadros(rv)[0]; Que(k[2].StartsWith("88.000", StringComparison.Ordinal) && k[4] == "Anotados por vos" && Informe.Html(rv).IndexOf("eídos del auto", StringComparison.Ordinal) < 0, "solo anotados: " + k[2] + " " + k[4]);
        }

        // ---- El resumen de «Datos en vivo» ----
        static void EnVivo()
        {
            var r = new ResumenVivo { Segundos = 130 }; foreach (double v in new[] { 800.0, 900, 1000, double.NaN, double.PositiveInfinity }) r.Sumar(0x0C, v); foreach (double v in new[] { 90.0, 90, 90 }) r.Sumar(5, v); r.Sumar(0x11, 20); foreach (double v in new[] { -2.5, 0, 2.5 }) r.Sumar(6, v);
            var b = ResumenVivo.De(r.ATexto()); Que(b != null && b.Datos.Count == 3 && b.Datos[0x0C].Min == 800 && b.Datos[0x0C].Max == 1000 && Math.Abs(b.Datos[0x0C].Promedio - 900) < .01 && b.Dura == "2 minutos", "ida y vuelta: " + r.ATexto());
            Que(ResumenVivo.Valor(b.Datos[0x0C]) == "De 800 a 1.000 rpm" && ResumenVivo.Valor(b.Datos[5]) == "90 °C" && ResumenVivo.Valor(b.Datos[6]) == "De -2,5 a 2,5 %" && ResumenVivo.Nota(b.Datos[0x0C]) == "Promedio 900 rpm, en 3 medidas.", "cómo se lee: " + ResumenVivo.Valor(b.Datos[0x0C]) + " / " + ResumenVivo.Valor(b.Datos[5]) + " / " + ResumenVivo.Valor(b.Datos[6]) + " / " + ResumenVivo.Nota(b.Datos[0x0C]));
            Que(b.Corto.StartsWith("Temperatura del motor: 90 °C, promedio 90 · Vueltas del motor: de 800 a 1.000 rpm, promedio 900", StringComparison.Ordinal) && b.Corto.EndsWith("Y 1 más, en la app.", StringComparison.Ordinal), "para la hoja: " + b.Corto); { var mu = new ResumenVivo(); for (int p = 4; p < 40; p++) for (int i = 0; i < 4; i++) mu.Sumar(p, i); Que(mu.Corto.Length < 420 && mu.Corto.EndsWith(" más, en la app.", StringComparison.Ordinal), "con muchos datos la hoja no se alarga: " + mu.Corto.Length + " " + mu.Corto); }
            foreach (var x in new[] { null, "", "hola", ";;;", "5", "5;", "5;0C", "5;0C,3", "5;0C,3,1,2", "5;ZZ,3,1,2,3", "5;0C,-3,1,2,3", "5;0C,2,1,2,3", "5;0C,3,a,b,c", "5;0C,99999999999,1,2,3" }) Que(ResumenVivo.De(x) == null, "un resumen roto: " + x);
            var bt = new ResumenVivo(); for (int i = 0; i < 3; i++) bt.Sumar(Vivo.Bateria, 14); Que(bt.Corto == "Batería y carga: 14,0 V, promedio 14,0. ", "la batería, una sola vez: " + bt.Corto); var n = new ResumenVivo(); n.Sumar(5, 90); n.Sumar(5, 91); Que(!n.Sirve, "con dos medidas no hay resumen");
            var rv = new Revision { EnVivo = b, Monitores = EstadoMonitores.Desde(new byte[] { 0, 7, 0x61, 0 }) }; var g = Reporte.Historia(rv).Find(delegate(GrupoInforme q) { return q.Id == "vivo"; }); Que(g != null && g.Filas.Count == 3 && !g.Filas.Exists(delegate(Renglon f) { return f.Nivel != "dato"; }) && !Reporte.Corta(rv).Exists(delegate(GrupoInforme q) { return q.Id == "vivo"; }), "en el informe, sin opinar y en el detalle"); string ho = Informe.Html(rv); int ab = System.Text.RegularExpressions.Regex.Matches(ho, "<div[ >]").Count, ce = System.Text.RegularExpressions.Regex.Matches(ho, "</div>").Count; Que(ho.Contains("Datos en vivo, 2 minutos") && ab == ce, "en la hoja, y nada queda sin cerrar: " + ab + " " + ce); Que(!Reporte.Historia(new Revision()).Exists(delegate(GrupoInforme q) { return q.Id == "vivo"; }), "si no se miró, no está");
        }

        // ---- «Aprender con Claude» ----
        static void Charla()
        {
            var st = new EstadoPuente(); st.Pedir("¿Es la misma?", "", false, false, new[] { "Sí", "No", "No sé" }); Que(st.Opciones.Length == 3 && st.Pide.Length > 0, "la pregunta"); st.Contestar("Sí"); Que(st.Opciones.Length == 0 && st.Pide.Length == 0 && st.Contesto == "Sí", "al contestar se van los botones: " + st.Opciones.Length);
            string t = ""; for (int i = 0; i < 30; i++) t += "Esta es la frase número " + i + ". "; string c = GuionPuente.Hasta(t, 700); Que(c.Length <= 701 && c.EndsWith(".", StringComparison.Ordinal) && !c.EndsWith("...", StringComparison.Ordinal), "el corte va al final de una frase: " + c.Length); Que(GuionPuente.Hasta("corto", 700) == "corto" && GuionPuente.Hasta(new string('a', 900), 700).Length <= 703, "lo corto va entero, y lo que no tiene frases también se corta");
            // Lo que dijo la persona: vale solo si es uno de los motores de ese modelo, y nunca arriba de lo que dijo el auto
            var rv = new Revision { Auto = new AutoReconocido { Marca = "Ford", Modelo = "Ranger", Anio = "2013" } }; rv.Auto.MotoresPosibles.AddRange(new[] { "2.2 TDCi (Duratorq Puma) diésel · 4 cilindros en línea · turbo", "3.2 TDCi (Duratorq Puma) diésel · 5 cilindros en línea · turbo" });
            Que(!Juntar.DeLoQueDijo(rv, "¿Qué motor tiene?", "4.0") && rv.Auto.Motor == "", "un motor que ese modelo no lleva"); Que(!Juntar.DeLoQueDijo(rv, "¿Cuántos km tiene?", "3.2"), "si no se preguntó por el motor, no"); Que(Juntar.DeLoQueDijo(rv, "¿Qué motor tiene?", "3.2 diésel") && rv.Auto.Motor.StartsWith("3.2", StringComparison.Ordinal) && rv.Auto.MotoresPosibles.Count == 1 && rv.MotorDicho.StartsWith("3.2", StringComparison.Ordinal), "el motor que dijo: " + rv.Auto.Motor);
            rv.Auto = new AutoReconocido { Marca = "Ford", Modelo = "Ranger", Motor = "2.2 lo dijo el auto" }; rv.Auto.MotoresPosibles.Add(rv.MotorDicho); Obd.PonerMotorDicho(rv); Que(rv.Auto.Motor == "2.2 lo dijo el auto", "lo que dice el auto vale más");
            rv = new Revision(); Que(Juntar.DeLoQueDijo(rv, "¿La caja es manual o automática?", "Manual") && rv.CajaManual, "caja manual"); rv = new Revision(); Que(!Juntar.DeLoQueDijo(rv, "¿La caja es manual o automática?", "Automática") && !rv.CajaManual && !Juntar.DeLoQueDijo(rv, "¿La caja es manual?", "") && !Juntar.DeLoQueDijo(null, "a", "b"), "automática, sin contestar y sin auto");
            // «Mala fama»: si el chasis dice qué modelo es, no se pregunta. Y con el motor sabido, tampoco se dice que falta saberlo
            if (MalaFama.Todos.Count > 0) foreach (var x in new[] { "por el VIN (probable)|3.2|no", "elegido por vos|3.2|no", "por el VIN (probable)||si" })
            {
                var p = x.Split('|'); rv = new Revision { Vin = "8AFAR21L0DJ123456", AnioModelo = "2013", Combustible = "Diésel", Auto = new AutoReconocido { Marca = "Ford", Modelo = "Ranger", Anio = "2013", Como = p[0] } }; foreach (var m in Modelos.MotoresDe("Ford", "Ranger")) if (m.Combustible == "diesel" && (p[1].Length == 0 || m.Nombre.StartsWith(p[1], StringComparison.Ordinal)) && !rv.Auto.MotoresPosibles.Contains(m.Texto)) rv.Auto.MotoresPosibles.Add(m.Texto);
                var fa = Avisos.DeFama(rv).Find(delegate(AvisoModelo y) { return y.Id.StartsWith("ranger-22", StringComparison.Ordinal); }); Que(fa != null && !fa.Condicion.Contains("Fijate si el modelo") && fa.Condicion.Contains("Falta saber") == (p[2] == "si"), "mala fama, " + x + ": " + (fa == null ? "no está" : fa.Condicion));
            }
        }

        // ---- El chasis, también con el relleno que le ponen los Ford ----
        static void Tapado()
        {
            foreach (var x in new[] { "62 F1 90 38 41 46 41 52 32 33 4C 33 44 4A 31 32 33 34 35 36", "62 F1 90 38 41 46 41 52 32 33 4C 33 44 4A 31 32 33 34 35 36 00 00 00 00 00 00 00" }) { bool c; string t = Chasis.TaparModulo(x, out c); Que(!t.Contains("31 32 33 34 35 36"), "quedó a la vista: " + t); }
        }

        // ---- Lo que se anota queda guardado y vuelve ----
        static void ElHistorial(string carpeta)
        {
            string antes = Historial.Carpeta; Historial.Carpeta = carpeta; try { Directory.Delete(carpeta, true); } catch (Exception) { }
            try
            {
                var rv = Con(Compu("motor", "Motor", Err("P0675", 8, 149000)), Compu("carroceria", "Carrocería", Err("B1D00", 0x0C, 100))); rv.Fecha = new DateTime(2027, 1, 1, 20, 0, 0); rv.Patente = "AA000AA"; rv.KmTablero = "150000"; rv.Arreglo = "motor\thecho"; rv.ArregloKm = "148500"; rv.MotorNumero = "ABC123"; Evaluador.Evaluar(rv); Historial.Guardar(rv);
                var l = Historial.Leer(); var e = l.Count == 1 ? l[0] : new EntradaHistorial(); Que(e.Arreglo == "motor hecho" && e.ArregloKm == "148500" && e.MotorNumero == "ABC123" && e.Fallas == "1 para mirar" && e.SabeKm && e.KmDeQuien == "anotados por vos", "vuelve: " + l.Count + " " + e.Arreglo + " " + e.ArregloKm + " " + e.MotorNumero + " " + e.Fallas + " " + e.KmDeQuien);
                string h = File.ReadAllText(e.Archivo); foreach (var x in new[] { "Para mirar antes de comprar", "Para arreglar, con menos apuro", "antes del arreglo", "después del arreglo", "148.500", "ABC123", "Tablero (anotado por vos)" }) Que(h.Contains(System.Net.WebUtility.HtmlEncode(x)) || h.Contains(x), "en la hoja falta «" + x + "»");
                // Un renglón de una versión de antes se sigue leyendo
                string f = Path.Combine(carpeta, "historial.tsv"); var p = File.ReadAllLines(f)[0].Split('\t'); File.WriteAllText(f, string.Join("\t", p, 0, 19) + Environment.NewLine); l = Historial.Leer(); Que(l.Count == 1 && l[0].Arreglo == "" && l[0].Fallas == "" && l[0].KmTablero == "150000", "uno de la 0.41"); File.WriteAllText(f, string.Join("\t", p, 0, 12) + Environment.NewLine); l = Historial.Leer(); Que(l.Count == 1 && l[0].KmDeQuien == "", "uno muy viejo");
            }
            finally { Historial.Carpeta = antes; try { Directory.Delete(carpeta, true); } catch (Exception) { } }
        }
    }
}

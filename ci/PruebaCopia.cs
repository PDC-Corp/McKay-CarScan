// MCKAY CARSCAN - Pruebas de los autos virtuales: que la copia no invente nada, que solo lea y que las cuentas estén bien. No va en la app.
// Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE).

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Threading;

namespace McKayCarScan
{
    public static class PruebaCopia
    {
        static List<string> mal; static string dir;
        static void Ver(bool bien, string que) { if (!bien) mal.Add(que); }

        // Una grabación escrita a mano: se sabe qué tiene que salir de cada renglón
        static string Lectura(params string[] ls)
        {
            var s = new StringBuilder(Registrador.Encabezado + "\r\n# Versión de la app: 0.0.0 · x\r\n# === CONEXION 1 === REAL · 2026-12-26 14:00:00 · puerto COM3\r\n"); double t = 0;
            foreach (var l in ls) { if (l[0] == '#') { s.Append(l).Append("\r\n"); continue; } t += 0.1; s.Append(t.ToString("0.000", CultureInfo.InvariantCulture).PadLeft(9)).Append("  ").Append(l[0]).Append("   ").Append(l.Substring(1)).Append(l[0] == '>' ? "\\r" : "\\r\\r").Append("\r\n"); }
            return s.ToString();
        }
        static Intercambio De(Cinta c, string pide, string pedido) { return c.Todo.Find(delegate(Intercambio x) { return x.Pide == pide && x.Pedido == pedido; }); }
        static string Como(Intercambio x) { return x == null ? "no está" : Intercambio.Nombre(x.Caso, x.Despierta) + (x.Motivo > 0 ? " " + x.Motivo.ToString("X2") : ""); }

        static void Separar()
        {
            var c = Cinta.DeTexto(Lectura(">ATZ", "<ELM327 v1.4b", ">ATSP0", "<OK", ">0100", "<7E8 06 41 00 BE 3E B8 11", ">ATDPN", "<A6", ">010C", "<7E8 04 41 0C 00 00", ">0105", "<7E8 03 41 05 5A", ">0131", "<7E8 03 7F 01 12", ">0133", "<NO DATA", ">0142", "<7E8 04 41 42 30 00", ">010F", "<?",
                ">ATSH6B5", "<OK", ">ATCRA695", "<OK", ">2180", "<NO DATA", ">81", "<695 03 C1 D0 8F", ">2181", "<NO DATA", ">2182", "<695 03 61 82 01", ">2183", "<NO DATA", ">2184", "<695 03 7F 21 12", ">2185", "<695 03 7F 21 78", ">ATSH7DF", "<OK", ">ATCRA7E8", "<OK", ">010C", "<7E8 04 41 0C 0F A0", ">010B", "<7E8 03 41 0B 1C"), "x");
            Ver(Como(De(c, "", "0100")) == "contestó", "0100: " + Como(De(c, "", "0100"))); Ver(Como(De(c, "", "0131")) == "dijo que no 12", "0131: " + Como(De(c, "", "0131"))); Ver(Como(De(c, "", "0133")) == "se quedó callada, estando despierta", "0133: " + Como(De(c, "", "0133")));
            Ver(Como(De(c, "", "010F")) == "falló el adaptador", "010F: " + Como(De(c, "", "010F"))); Ver(De(c, "", "0144") == null, "una pregunta que nadie hizo"); Ver(De(c, "", "0105").Contesta == "7E8" && De(c, "", "0105").Hexa == "41055A", "0105: " + De(c, "", "0105").Hexa);
            // Antes de saludarla no se sabe nada: que se calle no es una respuesta. Después, entre dos que contesta, sí
            Ver(Como(De(c, "6B5", "2180")) == "se quedó callada", "2180 sin saludar: " + Como(De(c, "6B5", "2180"))); Ver(Como(De(c, "6B5", "2183")) == "se quedó callada, estando despierta", "2183: " + Como(De(c, "6B5", "2183"))); Ver(Como(De(c, "6B5", "2184")) == "dijo que no 12" && Como(De(c, "6B5", "2185")) == "se quedó callada 78", "2184 y 2185: " + Como(De(c, "6B5", "2184")) + ", " + Como(De(c, "6B5", "2185")));
            Ver(De(c, "", "0105").Motor == "apagado" && De(c, "", "010B").Motor == "marcha", "con el motor: " + De(c, "", "0105").Motor + "/" + De(c, "", "010B").Motor); Ver(De(c, "6B5", "2182").Renglon > 0 && De(c, "6B5", "2182").Hora.Hour == 14, "de dónde salió cada dato");
            // La línea vieja y la red de 50 en la misma grabación: cada respuesta es de quien es
            c = Cinta.DeTexto(Lectura(">ATZ", "<ELM327 v1.4b", ">ATSP5", "<OK", ">0100", "<86 F1 10 41 00 BE 3E B8 11 8D", ">ATDPN", "<A5", ">0131", "<83 F1 10 7F 01 12 16", ">STP33", "<OK", ">STPBR50000", "<OK", ">ATSH7B0", "<OK", ">ATCEA85", "<OK", ">ATCRA7C3", "<OK", ">1A99", "<7C3 F1 06 5A 99 20 16 04 05", ">ATCEA04", "<OK", ">ATCRA7C0", "<OK", ">1A99", "<NO DATA",
                ">ATCEA", "<OK", ">ATSP5", "<OK", ">ATSH8118F1", "<OK", ">ATFI", "<BUS INIT: ERROR", ">ATSHC233F1", "<OK", ">010C", "<84 F1 10 41 0C 00 00 D2"), "x");
            Ver(De(c, "7B0:85", "1A99") != null && De(c, "7B0:85", "1A99").Contesta == "7C3:F1" && De(c, "7B0:85", "1A99").Linea == "50" && De(c, "7B0:85", "1A99").Hexa == "5A9920160405", "el tablero por la red de 50"); Ver(Como(De(c, "7B0:04", "1A99")) == "se quedó callada" && De(c, "7B0:04", "1A99").Contesta == "7C0:F1", "la carrocería callada");
            Ver(Como(De(c, "8118F1", "saludo")) == "se quedó callada" && De(c, "", "010C").Linea == "K" && De(c, "", "010C").Contesta == "10", "el saludo que no contestaron");
            // Lecturas de autos de verdad
            foreach (var f in new[] { "peugeot-208-2016.txt|7E8", "peugeot-208-2016-red.txt|7E8", "fiat-palio-2017.txt|10", "fiat-palio-2017-red.txt|10" }) { var p = f.Split('|'); var g = Cinta.Leer(Path.Combine(PruebaEscucha.Datos, p[0])); int si = 0; foreach (var x in g.Todo) if (x.Contesta == p[1] && x.Caso == Caso.Contesto) si++; Ver(g.Revisada && !g.Simulada && si > 30 && g.Empezo.Year == 2026, p[0] + ": " + si + " " + g.Empezo); }
        }

        // La lista de preguntas: todo de solo lectura, y nada de las llaves
        static void Plan()
        {
            Ver(PlanCopia.Filas >= 10, "copiar.tsv: " + PlanCopia.Filas);
            foreach (var f in new[] { "fiat|vieja", "psa|can", "vw|can", "ford|can", "toyota|can", "gm|can", "|can", "|vieja", "bmw|can" })
            {
                var p = f.Split('|'); var ya = new Dictionary<string, Intercambio>(); var plan = PlanCopia.Para(p[0], p[1], ya); var tipos = new HashSet<string>(); foreach (var x in plan) tipos.Add(x.Tipo); Ver(plan[0].Norma && plan.Count > 1 && tipos.Contains("airbag") && tipos.Contains("frenos"), f + ": " + plan.Count);
                foreach (var x in plan) { foreach (var q in x.Pedidos) Ver(GuionPuente.SePuede(q) && (x.Norma || LectorModulos.SoloLee(q)), f + ": " + q); if (x.Contesta == "7C0:F1") Ver(!x.Pedidos.Contains("21A3") && !x.Pedidos.Contains("21A4") && x.Pedidos.Contains("21A2"), "las llaves"); Ver(x.AQuien.Length > 0 || x.PorQueNo.Length > 0, f + ": " + x.Tipo + " sin motivo"); }
                foreach (var b in new[] { true, false }) { string t = PlanCopia.Faltan(plan, ya, b); if (t.Length == 0) continue; var g = GuionPuente.Leer(t); Ver(g.Mal.Count == 0, f + ": " + (g.Mal.Count > 0 ? g.Mal[0] : "")); }
            }
            // 100 es todo: con una sola que falte ya no
            Ver(AutosCopiados.Entero(100) == 100 && AutosCopiados.Entero(99.9) == 99 && AutosCopiados.Entero(0) == 0 && AutosCopiados.Entero(99.4) == 99, "el redondeo"); double pct; var c = AutosCopiados.Contar("", "can", new Dictionary<string, Intercambio>(), out pct); Ver(pct == 0 && c.Count == 6, "sin nada: " + pct);
        }

        static void Fechas()
        {
            { string t9, n9; var di = new CompuCopiada { Tipo = "direccion", Fecha = new DateTime(2020, 2, 18), OtraFecha = new DateTime(2014, 2, 12), FechaAProbar = true }; AutosCopiados.MirarFechas(new List<CompuCopiada> { new CompuCopiada { Tipo = "motor", Fecha = new DateTime(2014, 5, 23) }, new CompuCopiada { Tipo = "frenos", Fecha = new DateTime(2014, 2, 3) }, di }, out t9, out n9); Ver(n9 == "info" && t9.Contains("dirección 12/02/2014") && t9.Contains("dos formas") && !t9.Contains("cambiada"), "la fecha que se puede leer de dos formas no acusa: " + t9); }
            string t, n; Func<string, string, CompuCopiada> f = delegate(string tipo, string d) { return new CompuCopiada { Tipo = tipo, Fecha = DateTime.ParseExact(d, "yyyy-MM-dd", CultureInfo.InvariantCulture) }; };
            AutosCopiados.MirarFechas(new List<CompuCopiada> { f("motor", "2016-03-18"), f("tablero", "2016-04-05"), f("carroceria", "2016-04-22") }, out t, out n); Ver(n == "ok" && t.Contains("coinciden"), "fechas juntas: " + t);
            AutosCopiados.MirarFechas(new List<CompuCopiada> { f("motor", "2016-03-18"), f("tablero", "2021-04-05"), f("carroceria", "2016-04-22") }, out t, out n); Ver(n == "atencion" && t.Contains("La fecha del tablero") && t.Contains("Puede ser"), "tablero cambiado: " + t);
            AutosCopiados.MirarFechas(new List<CompuCopiada> { f("motor", "2016-03-18"), new CompuCopiada { Tipo = "tablero" } }, out t, out n); Ver(n == "info", "una sola fecha: " + t);
        }

        static Sesion Abrir(string id, out Revision rv) { var s = new Sesion { SegundosAlCopiar = 1 }; s.Conectar("virtual", id).Esperar(60000); var t = s.Revisar("AB123CD", "156635", "una nota privada"); t.Esperar(90000); rv = s.Ultima; if (rv == null) throw new Exception(id + ": no se revisó: " + t.Error); return s; }
        static List<string> Mandado(CopiaAuto c) { var r = new List<string>(); foreach (var f in c.Lecturas) foreach (var l in File.ReadAllLines(f)) { double s; string x, t; if (CanalRepetido.Partir(l, out s, out x, out t) && x == ">") r.Add(t.Trim()); } return r; }

        // Copiar de punta a punta, y usar la copia
        static void Copiar(string id, string marca, int alMenos, params string[] copiadas)
        {
            Revision rv; var s = Abrir(id, out rv); var t = s.CopiarAuto("", "Mi auto secreto", "Medio tanque"); t.Esperar(240000); var st = s.Copiando; var a = AutosCopiados.Buscar(st.Auto); s.Desconectar();
            Ver(t.Terminada && t.Error == null && st.Termino && a != null, id + ": " + t.Error + " " + st.Corte); if (a == null || a.Ultima == null) return; var c = a.Ultima;
            Ver(a.Prueba && a.Nombre == "Mi auto secreto" && a.Id == "Mi auto secreto" && c.Termino && c.Km == "156635" && c.Nafta == "Medio tanque" && c.Momentos.Contains("en contacto") && c.Momentos.Contains("en marcha") && c.Errores.Contains("las mismas"), id + ": el acta: " + c.Momentos + " / " + c.Errores);
            Ver(a.Porcentaje >= alMenos && a.Porcentaje <= 100 && Math.Abs(a.Porcentaje - st.Porcentaje) < 0.5, id + ": " + a.Porcentaje + " contra " + st.Porcentaje); foreach (var x in copiadas) { var y = a.Compus.Find(delegate(CompuCopiada z) { return z.Tipo == x; }); Ver(y != null && y.Estado == "copiada", id + ": " + x + " " + (y == null ? "no está" : y.Estado + ", " + y.Detalle)); }
            foreach (var x in a.Compus) Ver(x.Copiadas + x.Calladas <= x.Total && x.Copiadas >= 0, id + ": las cuentas de " + x.Tipo);
            if (id == "palio")
            {
                var veces = new Dictionary<string, int>(); var suyas = new List<string>(); int alTablero = 0; foreach (var g in c.Cintas) foreach (var x in g.Todo) { if (x.Contesta == "10" && x.Pedido.StartsWith("21") && x.Caso == Caso.Contesto) { if (!veces.ContainsKey(x.Pedido)) veces[x.Pedido] = 0; if (x.EnMarcha) veces[x.Pedido]++; } if (x.EnMarcha && x.Linea == "50" && x.Pedido.Length > 0) alTablero++; }
                foreach (var k in veces) if (k.Value != PlanCopia.VueltasEnMarcha) suyas.Add(k.Key + " " + k.Value); Ver(veces.Count >= 3 && suyas.Count == 0, "palio, lo suyo en marcha: " + veces.Count + ", mal " + string.Join(" ", suyas.ToArray())); Ver(alTablero == 0, "palio: con el motor en marcha se le preguntó " + alTablero + " veces al tablero o a la carrocería"); Ver(!a.Pendientes.Contains("Los datos propios del motor, con el motor prendido."), "palio: dice que falta");
            }
            string raro = PruebaPuente.LoRaro(Mandado(c)); Ver(raro.Length == 0, id + ": salió " + raro); Ver(File.Exists(Path.Combine(c.Carpeta, "datos.tsv")) && File.Exists(Path.Combine(a.Carpeta, "LEEME.txt")), id + ": los archivos");
            // Lo que se comparte no lleva nada de la persona
            string z0 = AutosCopiados.ArmarParaClaude(a); using (var z = ZipFile_(z0)) { var todo = new StringBuilder(); foreach (var e in z.Entries) using (var r = new StreamReader(e.Open(), Encoding.UTF8)) todo.Append(r.ReadToEnd()); string q = todo.ToString(); Ver(z.Entries.Count >= 4 && !q.Contains("secreto") && !q.Contains("AB123CD") && !q.Contains("una nota privada") && (rv.Vin.Length != 17 || !q.Contains(rv.Vin)), id + ": lo que se comparte"); Ver(q.Contains("datos") && q.Contains(a.Titulo), id + ": lo que lleva"); }
            // Abrirla: contesta lo mismo, y de lo que no se copió no inventa
            var v = new Sesion(); v.Conectar("registro", c.Carpeta).Esperar(60000); v.Revisar("", "156635", "").Esperar(90000); var ru = v.Ultima; Ver(ru != null && ru.EsCopia && v.Obd.EsCopia && ru.Auto.Marca == rv.Auto.Marca && ru.Auto.Modelo == rv.Auto.Modelo && ru.Juntos().Count == rv.Juntos().Count && ru.Kms.Count == rv.Kms.Count && ru.Modulos.Count == rv.Modulos.Count, id + ": abierta da otra cosa" + (ru == null ? "" : ": " + ru.Auto.Titulo + " " + ru.Juntos().Count + "/" + rv.Juntos().Count + " " + ru.Kms.Count + "/" + rv.Kms.Count));
            Ver(v.UltimoInforme.Length == 0 && Historial.Leer().Count == 0, id + ": fue al Historial"); var l = new List<string>(); var co = new CorredorPuente(v.Obd) { Familia = marca, Escribir = delegate(string x) { l.Add(x); } }; co.Correr(GuionPuente.Leer("a motor\n? 010C 01FE")); string dos = string.Join("\n", l.ToArray()); Ver(dos.Contains("? | 010C | si") && dos.Contains("? | 01FE | no se sabe") && !dos.Contains("01FE | nada"), id + ": lo que no se preguntó: " + dos.Replace("\n", " / ")); v.Desconectar();
            AutosCopiados.Borrar(a.Id); Ver(AutosCopiados.Buscar(a.Id) == null, id + ": borrar");
        }
        static ZipArchive ZipFile_(string f) { return new ZipArchive(new FileStream(f, FileMode.Open, FileAccess.Read), ZipArchiveMode.Read); }

        // Se corta en el medio y se sigue otro rato, con otra conexión: no se pregunta de nuevo lo que ya contestó
        static void SeCorta()
        {
            Revision rv; var s = Abrir("palio", out rv); var t = s.CopiarAuto("", "", ""); for (int i = 0; i < 1200 && !(s.Copiando.Fase == 1 && s.Copiando.Puente.Hechas > 150); i++) Thread.Sleep(20); t.Cancelada = true; t.Esperar(60000); s.Desconectar(); var a = AutosCopiados.Buscar(s.Copiando.Auto); if (a == null) { Ver(false, "cortada: no quedó nada"); return; } double antes = a.Porcentaje;
            Ver(!a.Ultima.Termino && s.Copiando.LaCorto && a.Copias.Count == 1 && antes > 10 && antes < 60, "cortada: " + antes + " " + a.Ultima.Corte); Ver(a.Pendientes.Count >= 2, "cortada: qué falta"); int hechas = s.Copiando.Puente.Hechas;
            s = Abrir("palio", out rv); bool seguro; var par = AutosCopiados.Parecidos(rv, out seguro); Ver(par.Count == 1 && !seguro, "cortada: ¿es este? " + par.Count);
            t = s.CopiarAuto(a.Id, "", ""); t.Esperar(240000); s.Desconectar(); a = AutosCopiados.Buscar(a.Id); Ver(s.Copiando.Sigue && s.Copiando.Termino && a.Copias.Count == 1 && a.Ultima.Lecturas.Count == 2 && a.Porcentaje > 59, "seguida: " + a.Copias.Count + " " + a.Ultima.Lecturas.Count + " " + a.Porcentaje + " " + s.Copiando.Corte + t.Error);
            Ver(s.Copiando.Puente.Hechas < 860 - 60, "seguida: preguntó " + s.Copiando.Puente.Hechas + " de nuevo, antes " + hechas); string raro = PruebaPuente.LoRaro(Mandado(a.Ultima)); Ver(raro.Length == 0, "seguida: salió " + raro);
            // Las dos lecturas juntas forman el auto virtual
            using (var o = new Obd(new CanalRepetido(a.Ultima.Carpeta))) { o.Conectar(null); var ru = o.Revisar(null, "", "156635"); Ver(ru.Modulos.Count == 2 && ru.Juntos().Count == 3, "seguida, abierta: " + ru.Modulos.Count + " " + ru.Juntos().Count); }

            // Lo que quedó escrito para probar: si tiene algo que no es de solo lectura, no se corre nada
            foreach (var x in new[] { "a 7B0:85 7C3:F1 sola\n? 2121|2121 | si", "a 7B0:85 7C3:F1 sola\n? 2121\n? 3101FF00|no se corrió" })
            {
                var p = x.Split(new[] { '|' }, 2); File.WriteAllText(a.ParaProbar, p[0]); a = AutosCopiados.Buscar(a.Id); Ver(a.Pendientes[0].Contains("Claude"), "para probar: no lo avisa"); s = Abrir("palio", out rv); t = s.CopiarAuto(a.Id, "", ""); t.Esperar(240000); s.Desconectar(); a = AutosCopiados.Buscar(a.Id);
                string r = Path.Combine(a.Ultima.Carpeta, "respuestas.txt"), y = File.Exists(r) ? File.ReadAllText(r) : ""; Ver(y.Contains(p[1]) && !File.Exists(a.ParaProbar) && File.Exists(Path.Combine(a.Ultima.Carpeta, "probado.txt")), "para probar: " + y.Replace("\r\n", " / ")); Ver(PruebaPuente.LoRaro(Mandado(a.Ultima)).Length == 0, "para probar: salió algo raro"); Thread.Sleep(1100);
            }
            // Tres copias: se comparan, y se puede cambiar el nombre
            Ver(a.Copias.Count == 3, "copias: " + a.Copias.Count); a.Copias[0].Km = "156700"; var m = AutosCopiados.Comparar(a.Copias[0], a.Copias[1]); Ver(m.Repetidas > 20 && m.Iguales == m.Repetidas && m.Anduvo == 65, "comparar: " + m.Texto + " " + m.Anduvo);
            Ver(a.ComprobadoTexto == "Comprobado con otra copia: el motor, el tablero y la carrocería.", "comprobado: " + a.ComprobadoTexto);
            string id = AutosCopiados.Renombrar(a, "Palio: blanco/nuevo"); a = AutosCopiados.Buscar(id); Ver(id == "Palio blanco nuevo" && a != null && a.Nombre == "Palio: blanco/nuevo" && a.Copias.Count == 3, "cambiar el nombre: " + id); AutosCopiados.Borrar(id);
        }

        // Una copia con los km adentro de otro dato: 31 km después, se encuentra solo
        static void Compara()
        {
            Func<string, string, string, CopiaAuto> hacer = delegate(string n, string km, string dato) { var c = new CopiaAuto { Carpeta = Path.Combine(dir, "cmp", n), Fecha = DateTime.Now.AddDays(n == "a" ? -1 : 0), Km = km, Termino = true }; c.Guardar(); File.WriteAllText(Path.Combine(c.Carpeta, "lectura.txt"), Lectura(">ATZ", "<ELM327 v1.4b", ">ATSP6", "<OK", ">ATSH742", "<OK", ">ATCRA4C2", "<OK", ">222001", "<4C2 07 62 20 01 " + dato, ">222002", "<4C2 05 62 20 02 11 " + (n == "a" ? "22" : "33"), ">222003", "<4C2 04 62 20 03 55"), new UTF8Encoding(true)); return CopiaAuto.Leer(c.Carpeta); };
            var m = AutosCopiados.Comparar(hacer("b", "156.666", "00 02 63 FA"), hacer("a", "156.635", "00 02 63 DB")); Ver(m.Anduvo == 31 && m.Repetidas == 3 && m.Iguales == 1 && m.Cambios.Count == 2 && m.Cambios[0].ComoLosKm && m.Cambios[0].Pregunta == "222001" && !m.Cambios[1].ComoLosKm, "los km en otro lado: " + m.Texto);
            // Y si algo bajó justo lo que anduvo, puede ser la cuenta para el service
            Func<string, string, string, CopiaAuto> palio = delegate(string n, string km, string dato) { var c = new CopiaAuto { Carpeta = Path.Combine(dir, "ser", n), Fecha = DateTime.Now.AddDays(n == "a" ? -1 : 0), Km = km, Termino = true }; c.Guardar(); File.WriteAllText(Path.Combine(c.Carpeta, "lectura.txt"), Lectura(">ATZ", "<ELM327 v1.4b", ">ATSP5", "<OK", ">0100", "<86 F1 10 41 00 BE 3E B8 11 8D", ">ATDPN", "<A5", ">STP33", "<OK", ">STPBR50000", "<OK", ">ATSH7B0", "<OK", ">ATCEA85", "<OK", ">ATCRA7C3", "<OK", ">2139", "<7C3 F1 04 61 39 " + dato), new UTF8Encoding(true)); return CopiaAuto.Leer(c.Carpeta); };
            var ca = palio("a", "156.666", "C3 16"); var cb = palio("b", "156.695", "C2 F9"); m = AutosCopiados.Comparar(ca, cb); Ver(m.Cambios.Count == 1 && !m.Cambios[0].ComoLosKm && m.Cambios[0].Que.StartsWith("Bajó 29"), "la cuenta que baja: " + (m.Cambios.Count > 0 ? m.Cambios[0].Que : m.Texto));
            var au = new AutoCopiado { Familia = "fiat", Linea = "vieja" }; au.Copias.Add(cb); Ver(au.CuentaTexto.Contains("vencido hace 15.623 km, desde los 141.072") && au.CuentaTexto.Contains("Falta confirmarlo"), "la cuenta del service: " + au.CuentaTexto); Ver(AutosCopiados.Planilla(cb, false).Contains("puede ser lo que falta para el service (a probar)"), "la pista del service");
        }

        // El motor da otra cosa en marcha: se guarda aparte, y no se mezcla al comparar dos copias
        static void Momento()
        {
            Func<string, string[], CopiaAuto> hacer = delegate(string n, string[] mas)
            {
                var c = new CopiaAuto { Carpeta = Path.Combine(dir, "mom", n), Fecha = DateTime.Now.AddDays(n == "a" ? -1 : 0), Km = "1000", Termino = true }; c.Guardar(); var l = new List<string> { ">ATZ", "<ELM327 v1.4b", ">ATSP5", "<OK", ">0100", "<86 F1 10 41 00 BE 3E B8 11 8D", ">ATDPN", "<A5" }; l.AddRange(mas);
                File.WriteAllText(Path.Combine(c.Carpeta, "lectura.txt"), Lectura(l.ToArray()), new UTF8Encoding(true)); return CopiaAuto.Leer(c.Carpeta);
            };
            string[] quieto = { ">010C", "<84 F1 10 41 0C 00 00 D2", ">ATSH8110F1", "<OK", ">2101", "<84 F1 10 61 01 00 11 F8", ">2102", "<84 F1 10 61 02 00 22 0A", ">2103", "<83 F1 10 7F 21 12 36", ">1A99", "<86 F1 10 5A 99 20 16 03 18 CB" };
            string[] marcha = { ">ATSHC233F1", "<OK", ">010C", "<84 F1 10 41 0C 0D 48 27", ">ATSH8110F1", "<OK", ">2101", "<84 F1 10 61 01 0D 48 3C", ">2102", "<84 F1 10 61 02 00 22 0A" }; var dos = new List<string>(quieto); dos.AddRange(marcha); dos.AddRange(new[] { ">2101", "<84 F1 10 61 01 0D 60 54" });
            var a = hacer("a", quieto); var b = hacer("b", dos.ToArray()); var m = AutosCopiados.Comparar(a, b); Ver(m.Repetidas == 3 && m.Iguales == 3, "apagado contra apagado: " + m.Texto);
            string p = AutosCopiados.Planilla(b, false); string f = Array.Find(p.Split('\n'), delegate(string x) { return x.Contains("\t2101\t"); }) ?? ""; Ver(f.Contains("\t61010011\t3\t3\tapagado\t") && f.Contains("\t61010D48 · 61010D60\t"), "la planilla: " + f);
            // Qué falta preguntarle en marcha: solo lo que contestó, y en Peugeot y Citroën nada
            string uno = PlanCopia.FaltanEnMarcha("fiat", "vieja", b.Cintas, 1), otra = PlanCopia.FaltanEnMarcha("fiat", "vieja", b.Cintas, 2), nada = PlanCopia.FaltanEnMarcha("fiat", "vieja", a.Cintas, 1); Ver(uno == "" && otra == "a 8110F1 sola\n? 2102\n" && nada == "a 8110F1 sola\n? 2101 2102\n", "lo que falta en marcha: " + uno + "/" + otra + "/" + nada);
            var psa = Cinta.DeTexto(Lectura(">ATZ", "<ELM327 v1.4b", ">ATSP6", "<OK", ">0100", "<7E8 06 41 00 BE 3E B8 11", ">ATDPN", "<A6", ">ATSH6A8", "<OK", ">ATCRA688", "<OK", ">81", "<688 03 C1 D0 8F", ">2180", "<688 04 61 80 11 22"), "x"); Ver(PlanCopia.FaltanEnMarcha("psa", "can", new[] { psa }, 1) == "" && PlanCopia.Mejores(new[] { psa }).ContainsKey("688|2180"), "a los Peugeot en marcha no");
            // Un 208 de verdad: las fechas de 21FE, la caja que no está y los números de serie. Los números de serie de acá son inventados
            psa = Cinta.DeTexto(Lectura(">ATZ", "<ELM327 v1.4b", ">ATSP6", "<OK", ">0100", "<7E8 06 41 00 BE 3E B8 11", ">ATDPN", "<A6", ">ATSH6A8", "<OK", ">ATCRA688", "<OK", ">81", "<688 03 C1 D0 8F", ">21FE", "<688 10 1A 61 FE CB 81 00 00\\r688 21 06 0D 0D 08 0F C1 06\\r688 22 0B 05 0D 08 0F FE 02\\r688 23 00 00 01 91 99 97",
                ">ATSH6AD", "<OK", ">ATCRA68D", "<OK", ">81", "<68D 03 C1 D0 8F", ">21FE", "<68D 10 1A 61 FE 00 01 00 00\\r68D 21 09 89 09 04 0F 01 09\\r68D 22 01 01 00 00 00 FE 02\\r68D 23 00 00 01 78 90 33", ">2182", "<68D 07 61 82 01 09 04 15 31", ">ATSH6A9", "<OK", ">ATCRA689", "<OK", ">81", "<NO DATA", ">2180", "<NO DATA"), "x");
            double pct; var ya = PlanCopia.Mejores(new[] { psa }); var cs = AutosCopiados.Contar("psa", "can", ya, out pct); Func<string, CompuCopiada> la = delegate(string t) { return cs.Find(delegate(CompuCopiada z) { return z.Tipo == t; }); }; string tx, ni; AutosCopiados.MirarFechas(cs, out tx, out ni);
            Ver(la("motor").Fecha == new DateTime(2015, 8, 13) && la("frenos").Fecha == new DateTime(2015, 4, 9) && la("frenos").FechaAProbar && ni == "ok" && tx.Contains("09/04/2015") && tx.Contains("Falta confirmarlo"), "las fechas del 208: " + tx); Ver(la("caja").Estado == "sincompu" && !la("caja").Cuenta && la("caja").Calladas == 0 && la("caja").Detalle.Contains("manual"), "la caja manual: " + la("caja").Estado + " " + la("caja").Detalle);
            Ver(AutosCopiados.EsSerie(ya["68D|2182"]) && !AutosCopiados.EsSerie(ya["68D|21FE"]), "el número de serie de los frenos");
        }

        // Lo que se le pregunta charlando con Claude se suma solo a la copia del mismo auto, y a la de otro nunca
        static string Preguntar(Sesion s, string b, string que)
        {
            var p = s.PuenteAbrir(b, ""); for (int i = 0; i < 200 && !s.Puente.Prendido; i++) Thread.Sleep(50); Directory.CreateDirectory(Path.Combine(b, "pedidos")); File.WriteAllText(Path.Combine(b, "pedidos", "001.txt"), que); string f = Path.Combine(b, "respuestas", "001.txt"), r = "";
            for (int i = 0; i < 400 && r.Length == 0; i++) { Thread.Sleep(50); try { if (File.Exists(f)) r = File.ReadAllText(f); } catch (IOException) { } } p.Cancelada = true; p.Esperar(30000); return r;
        }
        static void Responde(Sesion s, byte pid) { ((CanalVirtual)((CanalRegistrado)s.Obd.Elm.Canal).Dentro).Auto.Ecus[0].Pids[pid] = new byte[] { 0x12, pid }; }
        static bool Tiene(AutoCopiado a, string pedido) { Intercambio x; return a.Mejores.TryGetValue("7E8|" + pedido, out x) && x.Caso == Caso.Contesto; }
        static void Charla()
        {
            var fo = Cinta.DeTexto(Lectura(">ATZ", "<ELM327 v1.4b", ">ATSP6", "<OK", ">0100", "<7E8 06 41 00 BE 3E B8 11", ">ATDPN", "<A6", ">ATSH726", "<OK", ">ATCRA72E", "<OK", ">1902FF", "<72E 10 0F 59 02 FF 91 1A 15\\r72E 21 0C 9D 00 15 50 9D 01\\r72E 22 15 08 00 00 00 00 00"), "x"); var cf = AutosCopiados.CodigosDe(De(fo, "726", "1902FF")); Ver(cf != null && string.Join(" ", cf.ToArray()) == "B111A B1D01", "las que no fallaron no cuentan: " + (cf == null ? "nada" : string.Join(" ", cf.ToArray())));
            string mem = Memoria.Carpeta; Memoria.Carpeta = Path.Combine(dir, "memoria");
            try
            {
                // 1. Primero se copia y después se le pregunta, sin desenchufar
                Revision rv; var s = Abrir("sano", out rv); s.CopiarAuto("", "", "").Esperar(240000); string id = s.Copiando.Auto; var a = AutosCopiados.Buscar(id); string suya = a.Ultima.Lecturas[0]; var corta = File.ReadAllLines(suya); double antes = a.Porcentaje; Ver(!Tiene(a, "01FE") && CharlaACopia.Sumadas(a) == 0 && CharlaACopia.Texto(a) == "", "charla: antes no estaba");
                Responde(s, 0xFE); string r = Preguntar(s, Path.Combine(dir, "buzonc"), "? 01FE 010C"); Ver(r.Contains("? | 01FE | si"), "charla: no contestó: " + r); s.Desconectar(); a = AutosCopiados.Buscar(id); var larga = File.ReadAllLines(suya);
                Ver(Tiene(a, "01FE") && a.Copias.Count == 1 && a.Ultima.Lecturas.Count == 1 && a.Ultima.ArchivosDeCharla.Count == 0 && a.Porcentaje >= antes, "charla: no quedó en la copia"); Ver(CharlaACopia.Sumadas(a) == 1 && CharlaACopia.Texto(a).StartsWith("1 dato más", StringComparison.Ordinal), "charla: cuántas sumó: " + CharlaACopia.Texto(a));
                string tsv = File.ReadAllText(Path.Combine(a.Ultima.Carpeta, "datos.tsv")); string[] f = Array.Find(tsv.Split('\n'), delegate(string l) { return l.Contains("\t01FE\t"); }).Trim().Split('\t'), g = Array.Find(tsv.Split('\n'), delegate(string l) { return l.Contains("\t0105\t"); }).Trim().Split('\t'); Ver(f[f.Length - 1] == "charla con Claude" && g[g.Length - 1] == "copia" && f.Length == tsv.Split('\n')[0].Split('\t').Length, "charla: de dónde salió: " + f[f.Length - 1] + " / " + g[g.Length - 1]);
                Ver(!string.Join("\n", larga).Contains(rv.Vin), "charla: el chasis entero en la copia"); Ver(Directory.GetFiles(a.Ultima.Carpeta, "*.tmp").Length == 0, "charla: quedó algo a medio escribir");
                // La copia se sigue pudiendo abrir, y dice lo mismo
                using (var o = new Obd(new CanalRepetido(a.Ultima.Carpeta))) { o.Conectar(null); var ru = o.Revisar(null, "", "156635"); Ver(ru.Juntos().Count == rv.Juntos().Count && ru.Auto.Modelo == rv.Auto.Modelo, "charla: abierta da otra cosa"); }

                // 2. Otro día, el mismo chasis: va al lado, y lo de la copia no se toca
                string q = File.ReadAllText(suya); Thread.Sleep(1100); s = Abrir("sano", out rv); Responde(s, 0xFD); Preguntar(s, Path.Combine(dir, "buzonc2"), "? 01FD"); s.Desconectar(); a = AutosCopiados.Buscar(id);
                Ver(a.Copias.Count == 1 && a.Ultima.Lecturas.Count == 1 && a.Ultima.ArchivosDeCharla.Count == 1 && File.ReadAllText(suya) == q, "charla de otro día: " + a.Ultima.Lecturas.Count + " " + a.Ultima.ArchivosDeCharla.Count); Ver(Tiene(a, "01FD") && Tiene(a, "01FE") && CharlaACopia.Sumadas(a) == 2, "charla de otro día: " + CharlaACopia.Texto(a)); Ver(File.ReadAllText(Path.Combine(a.Ultima.Carpeta, "datos.tsv")).Contains("charla con Claude, en otra fecha"), "charla de otro día: la lista no lo dice");

                // 3. Otro auto: no se toca nada
                int hay = Directory.GetFiles(a.Carpeta, "*", SearchOption.AllDirectories).Length; s = Abrir("fiesta", out rv); Responde(s, 0xFC); Preguntar(s, Path.Combine(dir, "buzonc3"), "? 01FC"); s.Desconectar(); a = AutosCopiados.Buscar(id); Ver(!Tiene(a, "01FC") && Directory.GetFiles(a.Carpeta, "*", SearchOption.AllDirectories).Length == hay && AutosCopiados.Todos().Count == 1, "charla: lo de otro auto fue a esta copia");

                // 4. Lo que se había charlado con una versión de antes: la Memoria tiene la grabación entera y la copia se cortó al terminar
                int fin = Array.FindIndex(corta, delegate(string l) { return l == "# COPIAR: terminó"; }); Ver(fin > 0, "charla de antes: la copia no dice que terminó"); File.Delete(a.Ultima.ArchivosDeCharla[0]); File.WriteAllLines(suya, corta, new UTF8Encoding(true));
                string v = Path.Combine(Memoria.Carpeta, "Un auto", "2027-01-01 10.00"); Directory.CreateDirectory(v); File.WriteAllText(Path.Combine(v, "vez.txt"), "auto: Un auto\r\nfecha: 2027-01-01 10:00\r\ncopia: Autos virtuales\\otra\\una\r\n", new UTF8Encoding(true)); File.WriteAllLines(Path.Combine(v, "lectura.txt"), larga, new UTF8Encoding(true));
                Ver(CharlaACopia.Traer(null) == 0, "charla de antes: era de otra copia"); File.WriteAllText(Path.Combine(v, "vez.txt"), "auto: Un auto\r\nfecha: 2027-01-01 10:00\r\ncopia: " + Memoria.RutaCopia(a.Ultima.Carpeta) + "\r\n", new UTF8Encoding(true));
                var otra = (string[])larga.Clone(); otra[fin - 5] += " 00"; File.WriteAllLines(Path.Combine(v, "lectura.txt"), otra, new UTF8Encoding(true)); Ver(CharlaACopia.Traer(null) == 0 && File.ReadAllLines(suya).Length == corta.Length, "charla de antes: una grabación distinta la pisó");
                File.WriteAllLines(Path.Combine(v, "lectura.txt"), larga, new UTF8Encoding(true)); Ver(CharlaACopia.Traer(null) == 1 && Tiene(AutosCopiados.Buscar(id), "01FE"), "charla de antes: no la trajo"); Ver(CharlaACopia.Traer(null) == 0 && File.Exists(Path.Combine(v, "lectura.txt")), "charla de antes: dos veces"); AutosCopiados.Borrar(id);
            }
            finally { Memoria.Carpeta = mem; }
        }

        // Los que no se dejan copiar del todo
        static void Raros()
        {
            Revision rv; var s = Abrir("sano", out rv); var virt = ((CanalRegistrado)s.Obd.Elm.Canal).Dentro as CanalVirtual; virt.Auto.Voltaje = "11.2V"; var t = s.CopiarAuto("", "", ""); t.Esperar(120000); var a = AutosCopiados.Buscar(s.Copiando.Auto); Ver(!s.Copiando.Termino && s.Copiando.Corte.Contains("batería") && a != null && !a.Ultima.Termino, "batería baja: " + s.Copiando.Corte + t.Error); s.Desconectar(); if (a != null) AutosCopiados.Borrar(a.Id);
            // Si no quiere prender el motor, la copia vale igual y queda anotado qué faltó
            s = Abrir("palio", out rv); t = s.CopiarAuto("", "", ""); for (int i = 0; i < 6000 && !t.Terminada && s.Copiando.Puente.Pide.Length == 0; i++) Thread.Sleep(10); Ver(s.Copiando.Puente.Dibujo == "marcha", "no pidió arrancar"); s.Copiando.Puente.Listo(); t.Esperar(60000); s.Desconectar(); a = AutosCopiados.Buscar(s.Copiando.Auto);
            Ver(s.Copiando.Termino && a.Ultima.Momentos == "en contacto" && a.Porcentaje > 59 && a.Pendientes.Contains("La parte con el motor prendido.") && !a.Pendientes.Contains("Los datos propios del motor, con el motor prendido."), "sin prenderlo: " + a.Ultima.Momentos + " " + s.Copiando.Corte + t.Error); AutosCopiados.Borrar(a.Id);
            var c = AutosCopiados.Crear("", "Citroën", "C3", "2016"); c = AutosCopiados.Buscar(c.Id); Ver(c != null && c.Familia == "psa" && c.Porcentaje == 0 && c.Copias.Count == 0 && c.ParaUsar == null && c.Pendientes.Count == 1, "uno para después"); bool tiro = false; try { AutosCopiados.ArmarParaClaude(c); } catch (Exception) { tiro = true; } Ver(tiro, "compartir uno sin copiar"); AutosCopiados.Borrar(c.Id);
            Ver(AutosCopiados.Buscar("..\\..") == null && AutosCopiados.Buscar("") == null, "buscar fuera de la carpeta");
        }

        // Los primeros autos, con lecturas que ya estaban
        static void Traer()
        {
            string antes = Lecturas.Carpeta; Lecturas.Carpeta = Path.Combine(dir, "lecturas"); Directory.CreateDirectory(Lecturas.Carpeta); foreach (var f in new[] { "peugeot-208-2016-red.txt", "fiat-palio-2017-red.txt" }) File.Copy(Path.Combine(PruebaEscucha.Datos, f), Path.Combine(Lecturas.Carpeta, f), true);
            try { int n = AutosCopiados.Traer(null, null); var l = AutosCopiados.Todos(); Ver(n == 2 && l.Count == 2 && l.TrueForAll(delegate(AutoCopiado a) { return !a.Prueba && a.Copias.Count == 1 && a.Porcentaje > 1 && a.ParaUsar != null && a.ComprobadoTexto.Length == 0; }), "traer: " + n + " " + l.Count); Ver(AutosCopiados.Traer(null, null) == 0 && AutosCopiados.Todos().Count == 2, "traer dos veces"); Ver(Directory.GetFiles(Lecturas.Carpeta).Length == 2, "se tocaron los originales"); foreach (var a in l) AutosCopiados.Borrar(a.Id); }
            finally { Lecturas.Carpeta = antes; }
            Ver(!Modelos.SinRecientes, "traer: quedó sin mirar lo que elige la persona");
        }

        public static string Solo(string carpeta, params string[] partes) { return Correr(carpeta, partes); }
        public static string Todo(string carpeta) { return Correr(carpeta, "Separar", "Plan", "Fechas", "Compara", "Momento", "Charla", "Traer", "Raros", "SeCorta", "palio", "c3", "focus", "cruze"); }
        static string Correr(string carpeta, params string[] partes)
        {
            mal = new List<string>(); dir = carpeta; if (Directory.Exists(dir)) Directory.Delete(dir, true); Directory.CreateDirectory(dir);
            string c0 = AutosCopiados.Carpeta, k0 = AutosCopiados.ArchivoClave, h0 = Historial.Carpeta, l0 = Lecturas.Carpeta, m0 = MemoriaKm.Archivo, e0 = Modelos.ArchivoElegidos, r0 = Sesion.CarpetaCopias;
            try
            {
                AutosCopiados.Carpeta = Path.Combine(dir, "McKay", "Autos virtuales"); Directory.CreateDirectory(Path.GetDirectoryName(AutosCopiados.Carpeta)); AutosCopiados.ArchivoClave = Path.Combine(dir, "clave"); Historial.Carpeta = Path.Combine(dir, "historial"); Lecturas.Carpeta = Path.Combine(dir, "l"); MemoriaKm.Archivo = Path.Combine(dir, "km.tsv"); Modelos.ArchivoElegidos = Path.Combine(dir, "elegidos.tsv"); Sesion.CarpetaCopias = Path.Combine(dir, "c");
                foreach (var p in partes)
                {
                    try { switch (p) { case "Separar": Separar(); break; case "Plan": Plan(); break; case "Fechas": Fechas(); break; case "Compara": Compara(); break; case "Momento": Momento(); break; case "Charla": Charla(); break; case "Traer": Traer(); break; case "Raros": Raros(); break; case "SeCorta": SeCorta(); break; case "palio": Copiar("palio", "fiat", 59, "motor", "tablero", "carroceria"); break; case "c3": Copiar("c3", "psa", 45, "motor", "frenos", "direccion"); break; case "focus": Copiar("focus", "ford", 20, "motor"); break; case "cruze": Copiar("cruze", "gm", 15, "motor"); break; } }
                    catch (Exception ex) { mal.Add(p + ": " + ex.Message + " " + ex.StackTrace.Split('\n')[0].Trim()); }
                }
            }
            finally { AutosCopiados.Carpeta = c0; AutosCopiados.ArchivoClave = k0; Historial.Carpeta = h0; Lecturas.Carpeta = l0; MemoriaKm.Archivo = m0; Modelos.ArchivoElegidos = e0; Sesion.CarpetaCopias = r0; try { Directory.Delete(dir, true); } catch (IOException) { } }
            return string.Join("; ", mal.ToArray());
        }
    }
}

// MCKAY CARSCAN - Pruebas de la Memoria al día (Ordenar.cs) y de la copia de seguridad (Respaldo.cs). No va en la app.
// Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE).
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;

namespace McKayCarScan
{
    public static class PruebaOrden
    {
        static List<string> mal; static readonly UTF8Encoding Utf = new UTF8Encoding(true);
        const string Vin208 = "936CLYFZ0GB012345", VinPalio = "8AP196475H4012345", OtroVin = "936CLYFZ0GB999999";
        static void Ver(bool bien, string que) { if (!bien) mal.Add(que); }
        static void Pone(string ruta, string texto) { Directory.CreateDirectory(Path.GetDirectoryName(ruta)); File.WriteAllText(ruta, texto.Replace("\n", "\r\n"), Utf); }
        static string Lee(string ruta) { return File.Exists(ruta) ? File.ReadAllText(ruta, Encoding.UTF8) : ""; }
        // Todo lo que hay en una carpeta: nombre y contenido
        static Dictionary<string, string> Foto(string d) { var r = new Dictionary<string, string>(); if (Directory.Exists(d)) foreach (var f in Directory.GetFiles(d, "*", SearchOption.AllDirectories)) r[f.Substring(d.Length + 1)] = Convert.ToBase64String(File.ReadAllBytes(f)); return r; }
        static string Cambio(Dictionary<string, string> a, Dictionary<string, string> b) { foreach (var x in a) { string y; if (!b.TryGetValue(x.Key, out y)) return "falta " + x.Key; if (y != x.Value) return "cambió " + x.Key; } return ""; }

        // Cada computadora, con sus carpetas
        static string Pc(string d)
        {
            Memoria.Carpeta = Path.Combine(d, "Doc", "Memoria"); AutosCopiados.Carpeta = Path.Combine(d, "Doc", "Autos virtuales"); Lecturas.Carpeta = Path.Combine(d, "Doc", "Lecturas"); BuzonPuente.Carpeta = Path.Combine(d, "Doc", "Puente");
            Historial.Carpeta = Path.Combine(d, "Datos", "historial"); Sesion.CarpetaCopias = Path.Combine(d, "Datos", "registros"); Modelos.ArchivoElegidos = Path.Combine(d, "Datos", "autos.tsv"); MemoriaKm.Archivo = Path.Combine(d, "Datos", "km.tsv"); AutosCopiados.ArchivoClave = Path.Combine(d, "Datos", "huella.key"); return d;
        }
        static T Hacer<T>(Tarea t) where T : class { t.Esperar(120000); if (t.Error != null) throw new Exception(t.Error); return t.Resultado as T; }
        static string Falla(Tarea t) { t.Esperar(120000); return t.Error ?? ""; }

        // datos: ci\datos, con las lecturas de verdad (el chasis va tapado)
        public static string Todo(string datos, string raiz)
        {
            mal = new List<string>(); if (Directory.Exists(raiz)) Directory.Delete(raiz, true);
            string a1 = Memoria.Carpeta, a2 = AutosCopiados.Carpeta, a3 = Lecturas.Carpeta, a4 = BuzonPuente.Carpeta, a5 = Historial.Carpeta, a6 = Sesion.CarpetaCopias, a7 = Modelos.ArchivoElegidos, a8 = MemoriaKm.Archivo, a9 = AutosCopiados.ArchivoClave, ver = Registrador.Version;
            try { Registrador.Version = "9.9.9"; Orden(datos, Pc(Path.Combine(raiz, "uno"))); MismoAuto(Pc(Path.Combine(raiz, "mismo"))); Respaldar(raiz); }
            catch (Exception ex) { mal.Add("se cayó: " + ex.GetType().Name + " " + ex.Message + " " + ex.StackTrace); }
            finally { Memoria.Carpeta = a1; AutosCopiados.Carpeta = a2; Lecturas.Carpeta = a3; BuzonPuente.Carpeta = a4; Historial.Carpeta = a5; Sesion.CarpetaCopias = a6; Modelos.ArchivoElegidos = a7; MemoriaKm.Archivo = a8; AutosCopiados.ArchivoClave = a9; Registrador.Version = ver; }
            return string.Join("; ", mal.ToArray());
        }

        static void Orden(string datos, string pc)
        {
            string m = Memoria.Carpeta, pa = Path.Combine(m, "Fiat Palio 2017", "2026-12-25 21.42"), pu = Path.Combine(m, "Fiat Punto", "2026-12-25 21.45"), pe = Path.Combine(m, "Peugeot 208 2016", "2026-12-25 20.59"), so = Path.Combine(m, "Ford Ka", "2026-12-20 10.00");
            Pone(Path.Combine(m, "Fiat Palio 2017", "auto.txt"), "auto: Fiat Palio 2017\n"); Directory.CreateDirectory(pa); File.Copy(Path.Combine(datos, "fiat-palio-2017-red.txt"), Path.Combine(pa, "lectura.txt"));
            Pone(Path.Combine(pa, "vez.txt"), "auto: Fiat Palio 2017\nmarca: Fiat\nmodelo: Palio\nfecha: 2026-12-25 21:42\norigen: lectura de antes\nkm del tablero: 156635\nal final: era la bujía\nversión: 0.20.0\n"); Pone(Path.Combine(pa, "informe.txt"), "LO QUE LEYÓ\nNota de la persona: lo vende un vecino\n");
            Pone(Path.Combine(m, "Fiat Punto", "auto.txt"), "auto: Fiat Punto\n"); Pone(Path.Combine(pu, "vez.txt"), "auto: Fiat Punto\nfecha: 2026-12-25 21:45\norigen: preguntas de antes\npreguntas al auto: 1\n"); Pone(Path.Combine(pu, "preguntas al auto", "2026-12-25 21.45.10 001.txt"), "=== LO QUE SE PIDIÓ\n? 2121\n");
            Pone(Path.Combine(m, "Ford Ka", "auto.txt"), "auto: Ford Ka\n"); Pone(Path.Combine(so, "vez.txt"), "auto: Ford Ka\nfecha: 2026-12-20 10:00\norigen: preguntas de antes\npreguntas al auto: 1\n"); Pone(Path.Combine(so, "preguntas al auto", "2026-12-20 10.00.10 001.txt"), "x\n");
            string mot = ""; foreach (var x in Modelos.MotoresDe("Peugeot", "208")) if (!x.Nombre.StartsWith("1.5", StringComparison.Ordinal)) mot = x.Texto;
            string ca = Path.Combine(AutosCopiados.Carpeta, "Peugeot 208"), co = Path.Combine(ca, "2026-12-25 21.00"); Pone(Path.Combine(ca, "auto.txt"), "marca: Peugeot\nmodelo: 208\nmotor: " + mot + "\nfamilia: psa\nlínea: can\ninventado, para probar la app: no\n");
            Pone(Path.Combine(co, "acta.txt"), "fecha: 2026-12-25 21:00:00\nkm del tablero (los anota la persona): 120911\nterminó: sí\n"); File.Copy(Path.Combine(datos, "peugeot-208-2016-red.txt"), Path.Combine(co, "lectura.txt"));
            Pone(Path.Combine(m, "Peugeot 208 2016", "auto.txt"), "auto: Peugeot 208 2016\n"); Directory.CreateDirectory(pe); File.Copy(Path.Combine(datos, "peugeot-208-2016-red.txt"), Path.Combine(pe, "lectura.txt"));
            Pone(Path.Combine(pe, "vez.txt"), "auto: Peugeot 208 2016\nmarca: Peugeot\nmodelo: 208\nmotor: " + mot + "\nfecha: 2026-12-25 20:59\nrevisiones: 2026-12-25 21:00\norigen: lectura de antes\ncopia: Autos virtuales\\Peugeot 208\\2026-12-25 21.00\nversión: 0.21.0\n");
            // Una que no se puede abrir no frena a las demás, y no se prueba en cada arranque
            string ro = Path.Combine(m, "Sin reconocer", "2026-12-24 09.00"); Pone(Path.Combine(ro, "vez.txt"), "fecha: 2026-12-24 09:00\norigen: lectura de antes\nversión: 0.17.0\n"); Pone(Path.Combine(ro, "lectura.txt"), "esto no es una lectura\n");
            string l1 = Lee(Path.Combine(pa, "lectura.txt")), l2 = Lee(Path.Combine(pe, "lectura.txt")), l3 = Lee(Path.Combine(co, "lectura.txt")); Ver(mot.Length > 0, "orden: no hay otro motor para probar");

            int veces = 0; var c0 = Ordenar.Todo(delegate { veces++; return true; }); Ver(c0.Informes == 0 && veces > 0 && Lee(Path.Combine(pa, "informe.txt")).Contains("un vecino"), "orden: no se cortó");
            var r = Ordenar.Todo(null); Ver(r.Informes == 2 && r.Copias == 1 && r.SinAbrir == 1, "orden: informes " + r.Informes + ", copias " + r.Copias + ", sin abrir " + r.SinAbrir);
            var v = Memoria.Leer(pa); string inf = Lee(Path.Combine(pa, "informe.txt"));
            Ver(!Directory.Exists(Path.Combine(m, "Fiat Punto")) && File.Exists(Path.Combine(pa, "preguntas al auto", "2026-12-25 21.45.10 001.txt")) && v["preguntas al auto"] == "1", "orden: las preguntas del Punto no fueron con el Palio");
            Ver(File.Exists(Path.Combine(so, "preguntas al auto", "2026-12-20 10.00.10 001.txt")), "orden: tocó unas preguntas que no son de ninguna lectura");
            Ver(v["al final"] == "era la bujía" && v["km del tablero"] == "156635" && v["año"] == "2017" && v["auto"] == "Fiat Palio 2017" && v["versión"] == "9.9.9", "orden: la vez del Palio: " + Lee(Path.Combine(pa, "vez.txt")));
            Ver(inf.Contains("Hecho de nuevo con la versión 9.9.9") && inf.Contains("Nota de la persona: lo vende un vecino") && inf.Contains("LO QUE VE LA PERSONA EN LA PANTALLA"), "orden: el informe nuevo del Palio");
            var a = AutoCopiado.Leer(ca); Ver(a.Motor.StartsWith("1.5", StringComparison.Ordinal) && a.Anio == "2016" && a.Chasis == Vin208.Substring(0, 10), "orden: la copia quedó con " + a.Motor + " " + a.Anio + " " + a.Chasis); var w = Memoria.Leer(pe); Ver(w != null && w["motor"].StartsWith("1.5", StringComparison.Ordinal), "orden: el motor del 208 en la Memoria");
            Ver(l1 == Lee(Path.Combine(pa, "lectura.txt")) && l2 == Lee(Path.Combine(pe, "lectura.txt")) && l3 == Lee(Path.Combine(co, "lectura.txt")), "orden: tocó una lectura");
            var f = Foto(m); var r2 = Ordenar.Todo(null); Ver(r2.Informes + r2.Preguntas + r2.Copias + r2.SinAbrir == 0 && Cambio(f, Foto(m)).Length == 0, "orden: la segunda vez volvió a tocar algo " + Cambio(f, Foto(m)));
        }

        // Dos veces del mismo día con el mismo programa en el motor. Con otros km, es otro igual
        static Vez Una(string fecha, string km, string programa) { var v = new Vez(); v["fecha"] = fecha; v["km del tablero"] = km; v["programa del motor"] = programa; v["origen"] = "auto enchufado"; return v; }
        static void MismoAuto(string pc)
        {
            var a = Una("2026-12-28 11:08", "138224", "9801320699"); Memoria.Ubicar(a, "Citroën C3", true, "", ""); Memoria.Guardar(a); var b = Una("2026-12-28 11:17", "", "9801320699"); Memoria.Ubicar(b, "Citroën C3 2014", true, "935SLNFP0E0000000", ""); Memoria.Guardar(b); Memoria.Seguir(a);
            Ver(Path.GetFileName(b.DeQuien) == "Citroën C3 2014" && a.DeQuien == b.DeQuien && Memoria.Leer(a.Carpeta) != null && Directory.GetDirectories(Memoria.Carpeta).Length == 1, "mismo auto: no quedaron juntas: " + a.Donde + " · " + b.Donde);
            var c = Una("2026-12-28 12:00", "138230", "9801320699"); Memoria.Ubicar(c, "Citroën C3", true, "", ""); Memoria.Guardar(c); Ver(c.DeQuien == b.DeQuien && Directory.Exists(b.Carpeta), "mismo auto: sin el año le cambió el nombre: " + c.Donde);
            var d = Una("2026-12-28 13:00", "61000", "9801320699"); Memoria.Ubicar(d, "Citroën C3", true, "", ""); Memoria.Guardar(d); Ver(d.DeQuien != b.DeQuien, "mismo auto: juntó dos con otros km");
            var e = Una("2026-12-29 09:00", "", "9801320699"); Memoria.Ubicar(e, "Peugeot 208 2016", true, "", ""); Memoria.Guardar(e); Ver(e.DeQuien != b.DeQuien && Path.GetFileName(e.DeQuien) == "Peugeot 208 2016", "mismo auto: juntó dos de otro día");
        }

        static void Linea(string vin, string patente, string archivo) { Directory.CreateDirectory(Historial.Carpeta); File.AppendAllText(Path.Combine(Historial.Carpeta, "historial.tsv"), string.Join("\t", new[] { "2026-12-25T10:30:00.0000000-03:00", patente, vin, "Peugeot", "2016", "ok", "x", "0", archivo, "0", "revision", "", "120911" }) + "\r\n", new UTF8Encoding(false)); Pone(Path.Combine(Historial.Carpeta, archivo), "<html>" + archivo + "</html>"); }
        static void Respaldar(string raiz)
        {
            string uno = Pc(Path.Combine(raiz, "resp1")), zip = Path.Combine(raiz, "copia.zip"), h208 = AutosCopiados.HuellaDe(Vin208);
            Pone(Path.Combine(AutosCopiados.Carpeta, "Peugeot 208 2016", "auto.txt"), "marca: Peugeot\nmodelo: 208\nhuella: " + h208 + "\n"); Pone(Path.Combine(AutosCopiados.Carpeta, "Peugeot 208 2016", "2026-12-25 21.00", "acta.txt"), "fecha: 2026-12-25 21:00:00\n"); Pone(Path.Combine(AutosCopiados.Carpeta, "Peugeot 208 2016", "2026-12-25 21.00", "lectura.txt"), "lectura A\n");
            Pone(Path.Combine(Memoria.Carpeta, "Peugeot 208 2016", "auto.txt"), "auto: Peugeot 208 2016\nhuella: " + h208 + "\nhuella de la patente: " + AutosCopiados.HuellaDe("patente AB123CD") + "\n"); string ve = Path.Combine(Memoria.Carpeta, "Peugeot 208 2016", "2026-12-25 20.59");
            Pone(Path.Combine(ve, "vez.txt"), "auto: Peugeot 208 2016\nfecha: 2026-12-25 20:59\nal final: la correa\ncopia: Autos virtuales\\Peugeot 208 2016\\2026-12-25 21.00\n"); Pone(Path.Combine(ve, "lectura.txt"), "lectura A\n"); Pone(Path.Combine(ve, "preguntas al auto", "a 001.txt"), "pregunta\n");
            Pone(Path.Combine(Memoria.Carpeta, "Fiat Palio", "auto.txt"), "auto: Fiat Palio\nhuella: " + AutosCopiados.HuellaDe(VinPalio) + "\n"); Pone(Path.Combine(Memoria.Carpeta, "Fiat Palio", "2026-12-26 14.07", "vez.txt"), "auto: Fiat Palio\nfecha: 2026-12-26 14:07\n"); Pone(Path.Combine(Memoria.Carpeta, "Fiat Palio", "2026-12-26 14.07", "lectura.txt"), "lectura P\n");
            Pone(Path.Combine(Lecturas.Carpeta, "2026-12-25 20.59 Peugeot 208 2016.txt"), "lectura A\n"); Pone(Path.Combine(BuzonPuente.Carpeta, "hechos", "2026-12-25 21.43.55", "pedidos", "001.txt"), "? 0100\n"); Pone(Path.Combine(BuzonPuente.Carpeta, "estado.txt"), "no va\n"); Pone(Path.Combine(Sesion.CarpetaCopias, "copia 2026-12-25 103000.txt"), "r\n");
            Linea(Vin208, "AB123CD", "20261225-103000-AB123CD.html"); Pone(Path.Combine(Historial.Carpeta, "20261225-103000-AB123CD.txt"), "lectura A\n"); File.WriteAllText(Modelos.ArchivoElegidos, Vin208 + "\tPeugeot\t208\t1.5\thatch\t\telegido\r\n"); File.WriteAllText(MemoriaKm.Archivo, "2026-12-25T10:30:00\t" + Vin208 + "\tAB123CD\t120911\tel tablero\r\n");

            var hay = Respaldo.Hay(); var g = Hacer<CopiaDeTodo>(Respaldo.Guardar(zip)); Ver(g.Afuera.Count == 0 && g.Autos == 1 && g.Lecturas == 1 && g.Veces == 2 && g.Informes == 1 && g.Archivos == hay.Archivos && g.Tam > 0 && !File.Exists(zip + ".tmp"), "copia: lleva " + g.Trae + ", " + g.Archivos + " archivos");
            var q = Respaldo.Mirar(zip); Ver(q.Mal.Length == 0 && q.Autos == 1 && q.Veces == 2 && q.Version == "9.9.9" && q.Fecha.Date == DateTime.Now.Date, "copia: al mirarla: " + q.Mal + " " + q.Trae);
            // El que está en uso queda afuera y se dice
            using (new FileStream(Path.Combine(Lecturas.Carpeta, "2026-12-25 20.59 Peugeot 208 2016.txt"), FileMode.Open, FileAccess.Read, FileShare.None)) { var x = Hacer<CopiaDeTodo>(Respaldo.Guardar(Path.Combine(raiz, "otra.zip"))); Ver(x.Afuera.Count == 1 && x.Lecturas == 0, "copia: no dijo cuál quedó afuera"); }
            var antes = Foto(uno); var r0 = Hacer<CopiaDeTodo>(Respaldo.Recuperar(zip)); antes.Remove("Doc\\Memoria\\indice.csv"); Ver(r0.Nuevos == 0 && Cambio(antes, Foto(uno)).Length == 0, "recuperar donde ya está todo: " + r0.Nuevos + " " + Cambio(antes, Foto(uno)));

            // Una computadora nueva: queda igual
            string dos = Pc(Path.Combine(raiz, "resp2")); var r = Hacer<CopiaDeTodo>(Respaldo.Recuperar(zip)); antes.Remove("Doc\\Puente\\estado.txt"); antes.Remove("Doc\\Memoria\\LEEME.txt"); Ver(r.Nuevos > 0 && Cambio(antes, Foto(dos)).Length == 0 && AutosCopiados.HuellaDe(Vin208) == h208, "recuperar en otra: " + Cambio(antes, Foto(dos)));
            Ver(Hacer<CopiaDeTodo>(Respaldo.Recuperar(zip)).Nuevos == 0, "recuperar dos veces sumó de nuevo"); Ver(Historial.Leer().Count == 1 && Historial.Leer()[0].HayLectura, "recuperar: el Historial");

            // Otra que ya se usaba, con su clave y con otro 208 igual: nada se mezcla ni se pisa
            string tres = Pc(Path.Combine(raiz, "resp3")), otro = AutosCopiados.HuellaDe(OtroVin); Pone(Path.Combine(AutosCopiados.Carpeta, "Peugeot 208 2016", "auto.txt"), "marca: Peugeot\nmodelo: 208\nhuella: " + otro + "\n"); Pone(Path.Combine(AutosCopiados.Carpeta, "Peugeot 208 2016", "2026-12-25 21.00", "lectura.txt"), "lectura B\n");
            Pone(Path.Combine(Memoria.Carpeta, "Peugeot 208 2016", "auto.txt"), "auto: Peugeot 208 2016\nhuella: " + otro + "\n"); Pone(Path.Combine(Memoria.Carpeta, "Peugeot 208 2016", "2026-12-25 20.59", "vez.txt"), "auto: Peugeot 208 2016\nfecha: 2026-12-25 20:59\n"); Pone(Path.Combine(Memoria.Carpeta, "Peugeot 208 2016", "2026-12-25 20.59", "lectura.txt"), "lectura B\n");
            Linea(OtroVin, "AC999ZZ", "20261229-103000-AC999ZZ.html"); File.WriteAllText(Modelos.ArchivoElegidos, Vin208 + "\tPeugeot\t2008\t\t\t\telegido"); var f3 = Foto(Path.Combine(tres, "Doc")); Hacer<CopiaDeTodo>(Respaldo.Recuperar(zip)); string c3 = Path.Combine(AutosCopiados.Carpeta, "Peugeot 208 2016 2"), m3 = Path.Combine(Memoria.Carpeta, "Peugeot 208 2016 2");
            Ver(Cambio(f3, Foto(Path.Combine(tres, "Doc"))).Length == 0, "recuperar en una con cosas: " + Cambio(f3, Foto(Path.Combine(tres, "Doc")))); var a3 = AutoCopiado.Leer(c3); Ver(a3 != null && a3.Huella == AutosCopiados.HuellaDe(Vin208) && a3.Huella != h208 && a3.Copias.Count == 1, "recuperar: la huella con la clave de acá");
            var v3 = Memoria.Leer(Path.Combine(m3, "2026-12-25 20.59")); Ver(v3 != null && v3["copia"] == "Autos virtuales\\Peugeot 208 2016 2\\2026-12-25 21.00" && v3["al final"] == "la correa", "recuperar: la vez y su copia: " + (v3 == null ? "no está" : v3["copia"])); Ver(Lee(Path.Combine(m3, "auto.txt")).Contains("huella de la patente: " + AutosCopiados.HuellaDe("patente AB123CD")), "recuperar: la huella de la patente");
            Ver(Lee(Path.Combine(Memoria.Carpeta, "Fiat Palio", "auto.txt")).Contains("huella: \r\n"), "recuperar: una huella que no se puede hacer de nuevo"); Ver(Historial.Leer().Count == 2 && File.ReadAllLines(Modelos.ArchivoElegidos).Length == 1 && Lee(Modelos.ArchivoElegidos).Contains("2008"), "recuperar: lo de acá vale más");

            // Lo que no es una copia, o está dañado: no se toca nada
            string pc4 = Pc(Path.Combine(raiz, "resp4")), z1 = Path.Combine(raiz, "z1.zip"), z2 = Path.Combine(raiz, "z2.zip"), z3 = Path.Combine(raiz, "z3.zip"), z4 = Path.Combine(raiz, "z4.zip"); File.WriteAllText(z1, "hola");
            using (var fs = new FileStream(z2, FileMode.Create)) using (var z = new ZipArchive(fs, ZipArchiveMode.Create)) using (var w = new StreamWriter(z.CreateEntry("Memoria/x.txt").Open())) w.Write("x");
            foreach (var n in new[] { "Memoria/../../../fuera.txt", "Memoria/a/x.exe", "Otra/x.txt", "Memoria\\x.txt" })
            {
                using (var fs = new FileStream(z3, FileMode.Create)) using (var z = new ZipArchive(fs, ZipArchiveMode.Create)) { using (var w = new StreamWriter(z.CreateEntry("copia.txt").Open())) w.Write("formato: McKay CarScan, copia de todo, formato 1\r\n"); using (var w = new StreamWriter(z.CreateEntry(n).Open())) w.Write("x"); }
                Ver(Respaldo.Mirar(z3).Mal.Length > 0 && Falla(Respaldo.Recuperar(z3)).Length > 0, "recuperar: aceptó " + n);
            }
            byte[] b = File.ReadAllBytes(zip); for (int i = 60; i < b.Length / 2; i += 7) b[i] ^= 0x5A; File.WriteAllBytes(z4, b); foreach (var x in new[] { z1, z2, z4, Path.Combine(raiz, "no-esta.zip") }) Ver(Falla(Respaldo.Recuperar(x)).Length > 0, "recuperar: aceptó " + Path.GetFileName(x)); Ver(!Directory.Exists(pc4) || Foto(pc4).Count == 0, "recuperar: con uno malo escribió algo");
        }
    }
}

// MCKAY CARSCAN - Deja la Memoria al día: cada cosa con su auto, y los informes viejos hechos de nuevo con la app de ahora
// Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE).
// Cada auto se lee una sola vez. Lo que la app aprende después tiene que servir también para los que ya se leyeron: por eso se vuelve a abrir cada lectura guardada.
// La lectura no se toca, y tampoco lo que escribió la persona. Lo único que se escribe de nuevo es informe.txt y lo que la app anota sola en vez.txt.

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace McKayCarScan
{
    public class Ordenado { public int Preguntas, Informes, Copias, SinAbrir; }

    public static class Ordenar
    {
        const string NoSePudo = "no se pudo abrir con";
        // cortar: se mira entre una lectura y otra. Verdadero: queda para la próxima
        public static Ordenado Todo(Func<bool> cortar)
        {
            var r = new Ordenado(); if (!Directory.Exists(Memoria.Carpeta)) return r; bool antes = Modelos.SinRecientes; Modelos.SinRecientes = true;
            try
            {
                r.Preguntas = Preguntas(); Programas(); CharlaACopia.Traer(cortar);      // lo que se charló con Claude antes de la 0.43, a su copia
                foreach (var l in PorAuto()) { if (cortar != null && cortar()) break; Informes(l, r, cortar); }
                if (r.Preguntas + r.Informes + r.Copias > 0) Memoria.Indice();
            }
            finally { Modelos.SinRecientes = antes; Modelos.ElegirAca("", "", "", ""); }
            return r;
        }
        static bool AlDia(Vez v) { return v["versión"] == Registrador.Version || v[NoSePudo] == Registrador.Version; }
        static string Lectura(Vez v) { return Path.Combine(v.Carpeta, "lectura.txt"); }

        // Las preguntas que habían quedado solas, con la lectura que estaba abierta a esa hora. Se mudan los archivos: no se pierde ninguno
        public static int Preguntas()
        {
            int n = 0;
            lock (Memoria.Traba) foreach (var v in Memoria.Todas())
            {
                if (v["origen"] != "preguntas de antes" || File.Exists(Lectura(v))) continue; var d = Memoria.LaQueEstaba(v.Fecha, v); if (d == null) continue;
                try
                {
                    foreach (var f in Directory.GetFiles(v.Carpeta, "*", SearchOption.AllDirectories))
                    {
                        string que = f.Substring(v.Carpeta.Length + 1); if (que == "vez.txt" || que.EndsWith(".tmp", StringComparison.Ordinal)) continue;
                        string a = Path.Combine(d.Carpeta, que), b = Path.Combine(Path.GetDirectoryName(a), Path.GetFileNameWithoutExtension(a)); for (int i = 2; File.Exists(a); i++) a = b + " (" + i + ")" + Path.GetExtension(que);
                        Directory.CreateDirectory(Path.GetDirectoryName(a)); File.Move(f, a); n++;
                    }
                    foreach (var k in v.D) if ((k.Key.StartsWith("charla ", StringComparison.Ordinal) || k.Key.StartsWith("al final", StringComparison.Ordinal)) && d[k.Key].Length == 0) d[k.Key] = k.Value;
                    string p = Path.Combine(d.Carpeta, "preguntas al auto"); if (Directory.Exists(p)) d["preguntas al auto"] = Directory.GetFiles(p, "*.txt").Length.ToString(); Memoria.Guardar(d); Memoria.Vaciar(v);
                }
                catch (IOException) { } catch (UnauthorizedAccessException) { }      // hay algo abierto: queda para la próxima
            }
            return n;
        }

        // Con qué programa anda el motor: es lo que dice que dos veces del mismo día son del mismo auto cuando no da su chasis
        static void Programas()
        {
            foreach (var x in Memoria.Todas())
            {
                if (AlDia(x) || x["programa del motor"].Length > 0 || !File.Exists(Lectura(x))) continue; string p = HistorialPorAuto.ProgramaEn(Lectura(x)); if (p.Length == 0) continue;
                lock (Memoria.Traba) { var v = Memoria.Leer(x.Carpeta); if (v != null) { v["programa del motor"] = p; Memoria.Guardar(v); } }
            }
        }
        static List<List<Vez>> PorAuto()
        {
            var r = new List<List<Vez>>(); var d = new Dictionary<string, List<Vez>>(StringComparer.OrdinalIgnoreCase); List<Vez> l;
            foreach (var v in Memoria.Todas()) { if (!File.Exists(Lectura(v))) continue; if (!d.TryGetValue(v.DeQuien, out l)) { d[v.DeQuien] = l = new List<Vez>(); r.Add(l); } l.Add(v); }
            return r;
        }

        class Abierta { public Vez V; public Revision Rv; public EscuchaLeida Oyo; public AutoCopiado De; }
        const int CuantasJuntas = 12;      // de cada auto, para no llenar la memoria de la compu
        static void Informes(List<Vez> l, Ordenado r, Func<bool> cortar)
        {
            if (l.TrueForAll(AlDia)) return; if (l.Count > CuantasJuntas) l = l.GetRange(0, CuantasJuntas); var ab = new List<Abierta>(); l.Reverse();      // de la más vieja a la más nueva
            foreach (var v in l)
            {
                if (cortar != null && cortar()) return; Memoria.Seguir(v);
                try { var x = Abrir(v); if (x != null) { ab.Add(x); if (AutosCopiados.Corregir(x.De, x.Rv)) r.Copias++; continue; } } catch (Exception) { }
                r.SinAbrir++; lock (Memoria.Traba) { var y = Memoria.Leer(v.Carpeta); if (y != null) { y[NoSePudo] = Registrador.Version; Memoria.Guardar(y); } }      // si esta versión no la puede abrir, no se prueba en cada arranque
            }
            foreach (var x in ab)
            {
                if (AlDia(x.V)) continue; foreach (var y in ab) Memoria.Seguir(y.V); var otras = ab.FindAll(delegate(Abierta y) { return y != x && Math.Abs((y.V.Fecha - x.V.Fecha).TotalHours) <= AutosCopiados.HorasJuntas && ElMismo(x.V, y.V); }); bool algo = false;      // solo las de la misma visita: a la noche el motor estaba de otra manera
                otras.Sort(delegate(Abierta p, Abierta q) { return Math.Abs((p.V.Fecha - x.V.Fecha).TotalMinutes).CompareTo(Math.Abs((q.V.Fecha - x.V.Fecha).TotalMinutes)); });
                for (int i = 0; i < otras.Count && i < Sesion.CuantasJuntar; i++) algo |= Juntar.Conservar(x.Rv, otras[i].Rv);
                if (algo) { Obd.Reconocer(x.Rv); Evaluador.Evaluar(x.Rv); }
                try { if (Escribir(x)) r.Informes++; } catch (IOException) { } catch (UnauthorizedAccessException) { }
            }
        }
        // En la misma carpeta puede haber dos autos del mismo modelo: hace falta el chasis, la patente o el programa del motor
        static bool ElMismo(Vez a, Vez b) { return string.Equals(a.DeQuien, b.DeQuien, StringComparison.OrdinalIgnoreCase) && (Memoria.SeSabeDeQuien(a.DeQuien) || Memoria.MismoDia(a, b)); }

        static Abierta Abrir(Vez v)
        {
            var x = new Abierta { V = v }; var d = v["copia"].Split('\\'); if (d.Length == 3) x.De = AutoCopiado.Leer(Path.Combine(AutosCopiados.Carpeta, d[1])); var g = Lecturas.Leer(Lectura(v)); if (g == null || !g.Revisada) return null; var acta = d.Length == 3 ? CopiaAuto.Leer(Path.Combine(AutosCopiados.Carpeta, Path.Combine(d[1], d[2]))) : null; DateTime f = acta != null && v.Fue(acta.Fecha) ? acta.Fecha : g.Fecha;
            if (x.De != null && x.De.Modelo.Length > 0) Modelos.ElegirAca(x.De.Marca, x.De.Modelo, x.De.Motor, x.De.Forma); else Modelos.ElegirAca(v["marca"], v["modelo"], v["motor"], "");
            using (var o = new Obd(new CanalRepetido(Lectura(v))))
            {
                o.Conectar(null); var rv = o.Revisar(null, "", v["km del tablero"]); if (rv == null) return null; rv.DeBiblioteca = true; rv.Fecha = v.Fue(f) ? f : v.Fecha; rv.Usa = v["usa"]; rv.Arreglo = v["arreglo grande"]; rv.ArregloKm = v["km del arreglo"]; rv.Notas = Nota(v); x.Rv = rv;
                if (x.De != null) { rv.EsCopia = true; Sesion.DeQuienEs(rv, x.De); } else { rv.AnioCopia = Anio(v); Obd.Reconocer(rv); }
                Sesion.LoDelArranque(o, rv); Sesion.ComoQuedo(o, rv, delegate(string s, int p) { }); x.Oyo = Sesion.OirLoGuardado(o, rv);
                if (x.Oyo != null) { x.Oyo.Familia = rv.Familia; x.Oyo.Es(rv); Sesion.LoOido(rv, x.Oyo); }
                Evaluador.Evaluar(rv);
            }
            return x;
        }
        // Las primeras no lo tenían aparte, pero está en el nombre: «Fiat Palio 2017»
        static string Anio(Vez v) { int n; string t = v["auto"], a = v["año"]; return a.Length > 0 ? a : t.Length > 5 && t[t.Length - 5] == ' ' && int.TryParse(t.Substring(t.Length - 4), out n) && n >= 1980 && n < 2100 ? n.ToString() : ""; }
        // Lo que anotó la persona ese día está en el informe
        static string Nota(Vez v)
        {
            string f = Path.Combine(v.Carpeta, "informe.txt"), q = "Nota de la persona: "; if (File.Exists(f)) foreach (var l in File.ReadLines(f, Encoding.UTF8)) if (l.StartsWith(q, StringComparison.Ordinal)) { string t = l.Substring(q.Length).Trim(); return t == "ninguna" ? "" : t; } return "";
        }
        static bool Escribir(Abierta x)
        {
            lock (Memoria.Traba)
            {
                Memoria.Seguir(x.V); var v = Memoria.Leer(x.V.Carpeta); if (v == null || AlDia(v)) return false;      // la escribió la ventana mientras tanto
                string anio = Anio(v); Memoria.Llenar(v, x.Rv); if (v["año"].Length == 0) v["año"] = anio; Memoria.Ubicar(v, Memoria.Titulo(x.Rv), x.Rv.Auto.Reconocido, x.Rv.Vin, "");
                Memoria.Texto(Path.Combine(v.Carpeta, "informe.txt"), InformeClaude.De(x.Rv, Sesion.ResumenDe(x.Rv, null, x.Oyo, null), "Hecho de nuevo con la versión " + Registrador.Version + ", con la lectura de ese día.")); Memoria.Guardar(v); return true;
            }
        }
    }
}

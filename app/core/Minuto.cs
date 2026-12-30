// MCKAY CARSCAN - Un minuto del motor: quieto y regulando, cómo se portan las vueltas, la temperatura, la carga y la mezcla. SOLO LEE.
// Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE).
// Son los datos de la norma (01 0C, 05, 04, 06 y 07), uno atrás del otro. No opina: no hay una fuente que diga cuánto pueden moverse en cada motor, así que se muestra lo que hicieron y nada más.
// Queda en la lectura guardada, en un renglón «MINUTO», y por eso se vuelve a ver sin el auto.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace McKayCarScan
{
    public class SerieMinuto
    {
        public string Id = "", Nombre = "", Unidad = ""; public readonly List<KeyValuePair<double, double>> Puntos = new List<KeyValuePair<double, double>>();      // segundo · valor
        public double Min { get { double m = double.NaN; foreach (var p in Puntos) if (!(p.Value >= m)) m = p.Value; return m; } }
        public double Max { get { double m = double.NaN; foreach (var p in Puntos) if (!(p.Value <= m)) m = p.Value; return m; } }
        string N(double v) { string s = (Id == "mezcla" ? Math.Round(v, 1) : Math.Round(v)).ToString(Id == "mezcla" ? "0.#" : "N0", new CultureInfo("es-AR")); return Id == "mezcla" && v > 0.05 ? "+" + s : s; }
        // La temperatura va para un lado; lo demás va y viene
        public string Texto
        {
            get
            {
                if (Puntos.Count == 0) return "No lo dio"; string a = N(Min), b = N(Max), u = Unidad.Length > 0 ? " " + Unidad : ""; if (a == b) return "Fija en " + a + u;
                return Id == "temp" ? "De " + N(Puntos[0].Value) + " a " + N(Puntos[Puntos.Count - 1].Value) + u : "Entre " + a + " y " + b + u;
            }
        }
    }

    public class MinutoMotor
    {
        public DateTime Fecha = DateTime.Now; public double Dura; public readonly List<SerieMinuto> Series = new List<SerieMinuto>();
        public static List<SerieMinuto> Vacias() { return new List<SerieMinuto> { new SerieMinuto { Id = "rpm", Nombre = "Vueltas", Unidad = "rpm" }, new SerieMinuto { Id = "temp", Nombre = "Temperatura", Unidad = "°C" }, new SerieMinuto { Id = "carga", Nombre = "Carga del motor", Unidad = "%" }, new SerieMinuto { Id = "mezcla", Nombre = "Corrección de mezcla", Unidad = "%" } }; }
        public string Resumen { get { var l = new List<string>(); foreach (var s in Series) l.Add(s.Nombre + ": " + char.ToLowerInvariant(s.Texto[0]) + s.Texto.Substring(1)); return string.Join(" · ", l.ToArray()); } }
        // «2026-12-30 14:20;60;rpm=0.0:812,0.4:815;temp=1.0:88»
        public string ATexto()
        {
            var ci = CultureInfo.InvariantCulture; var sb = new StringBuilder(Fecha.ToString("yyyy-MM-dd HH:mm", ci) + ";" + Dura.ToString("0", ci));
            foreach (var s in Series) { sb.Append(";" + s.Id + "="); for (int i = 0; i < s.Puntos.Count; i++) sb.Append((i > 0 ? "," : "") + s.Puntos[i].Key.ToString("0.0", ci) + ":" + s.Puntos[i].Value.ToString("0.#", ci)); }
            return sb.ToString();
        }
        public static MinutoMotor De(string t)
        {
            var ci = CultureInfo.InvariantCulture; var p = (t ?? "").Trim().Split(';'); DateTime f; double d; if (p.Length < 3 || !DateTime.TryParseExact(p[0], "yyyy-MM-dd HH:mm", ci, DateTimeStyles.None, out f) || !double.TryParse(p[1], NumberStyles.Float, ci, out d)) return null;
            var m = new MinutoMotor { Fecha = f, Dura = d }; m.Series.AddRange(Vacias());
            for (int i = 2; i < p.Length; i++)
            {
                int k = p[i].IndexOf('='); if (k < 0) continue; string id = p[i].Substring(0, k); var s = m.Series.Find(delegate(SerieMinuto x) { return x.Id == id; }); if (s == null) continue;
                foreach (var q in p[i].Substring(k + 1).Split(',')) { var z = q.Split(':'); double a, b; if (z.Length == 2 && double.TryParse(z[0], NumberStyles.Float, ci, out a) && double.TryParse(z[1], NumberStyles.Float, ci, out b)) s.Puntos.Add(new KeyValuePair<double, double>(a, b)); }
            }
            m.Series.RemoveAll(delegate(SerieMinuto x) { return x.Puntos.Count == 0; }); return m.Series.Count == 0 ? null : m;
        }
    }

    public partial class Obd
    {
        public static double SegundosMinuto = 60;
        public const string SeMovioGrabando = "El auto se movió. Se graba con el auto quieto y regulando: probá de nuevo.", SeApagoGrabando = "El motor se apagó mientras se grababa.";
        public MinutoMotor GrabarMinuto(Revision rv, Action<string, int> avisar, Func<bool> cortar)
        {
            if (avisar == null) avisar = delegate { }; AsegurarAdaptador(); LlaveVirtual(true); avisar("Mirando si el motor está en marcha...", 2);
            int si = 0, no = 0; for (int i = 0; i < 4 && si < 2 && no < 2; i++) { var r = LeerPidMotor(0x0C); if (r != null) { if (r.Valor > 300) si++; else no++; } } if (si < 2) throw new Exception(no > 0 ? SigueApagado : NoContestaAhora);
            bool sabe; if (SeMueve(out sabe) && sabe) throw new Exception(SeMovioGrabando);
            var m = new MinutoMotor(); m.Series.AddRange(MinutoMotor.Vacias()); var reloj = System.Diagnostics.Stopwatch.StartNew(); double corta = double.NaN, larga = double.NaN; int vuelta = 0, quieto = 0, callado = 0; bool mezcla = rv == null || (rv.Combustible != "Diésel" && !rv.MezclaRara);
            Action<int, double> suma = delegate(int cual, double v) { m.Series[cual].Puntos.Add(new KeyValuePair<double, double>(reloj.Elapsed.TotalSeconds, v)); };
            while (reloj.Elapsed.TotalSeconds < SegundosMinuto)
            {
                if (cortar != null && cortar()) throw new Cortado(); double empezo = reloj.Elapsed.TotalSeconds;
                var r = LeerPidMotor(0x0C); if (r == null) { if (++callado >= 4) throw new Exception(NoContestaAhora); continue; } callado = 0;
                if (r.Valor < 300) { r = LeerPidMotor(0x0C); if (r != null && r.Valor < 300) throw new Exception(SeApagoGrabando); if (r == null) continue; } suma(0, r.Valor);
                ValorPid x;
                switch (vuelta++ % 5)
                {
                    case 0: if (Soporta(0x04) && (x = LeerPidMotor(0x04)) != null) suma(2, x.Valor); break;
                    case 1: if (mezcla && Soporta(0x06) && (x = LeerPidMotor(0x06)) != null) corta = x.Valor; if (!double.IsNaN(corta)) suma(3, corta + (double.IsNaN(larga) ? 0 : larga)); break;
                    case 2: if (Soporta(0x05) && (x = LeerPidMotor(0x05)) != null) suma(1, x.Valor); break;
                    case 3: if (mezcla && Soporta(0x07) && (x = LeerPidMotor(0x07)) != null) larga = x.Valor; break;
                    case 4: if (Soporta(0x0D) && (x = LeerPidMotor(0x0D)) != null) { quieto = x.Valor > 0 ? quieto + 1 : 0; if (quieto >= 2) throw new Exception(SeMovioGrabando); } break;
                }
                int falta = (int)Math.Ceiling(Math.Max(0, SegundosMinuto - reloj.Elapsed.TotalSeconds)); avisar("Grabando el motor: no lo aceleres ni muevas el auto. Quedan " + falta + " s.", (int)Math.Min(99, 100 * reloj.Elapsed.TotalSeconds / SegundosMinuto));
                double paso = SegundosMinuto / 150; int resto = (int)(1000 * (paso - (reloj.Elapsed.TotalSeconds - empezo))); if (resto > 0) System.Threading.Thread.Sleep(resto);
            }
            m.Dura = reloj.Elapsed.TotalSeconds; m.Series.RemoveAll(delegate(SerieMinuto s) { return s.Puntos.Count < 2; }); if (m.Series.Count == 0) throw new Exception(NoContestaAhora); return m;
        }
    }

    public partial class Sesion
    {
        public Tarea GrabarMinuto()
        {
            return Tarea.Iniciar(delegate(Tarea t)
            {
                ExigirAdaptador(); Energia.NoSuspender(); var rv = Ultima; if (rv == null) throw new Exception("Primero revisá el auto.");
                lock (this)
                {
                    Obd.EsperarContacto(delegate(string s, int p) { t.Avisar(s, p); t.FaltaContacto = Obd.FaltaContacto; }, delegate { return t.Cancelada; }); t.FaltaContacto = false;
                    var m = Obd.GrabarMinuto(rv, delegate(string s, int p) { t.Avisar(s, p); }, delegate { return t.Cancelada; }); rv.Minuto = m;
                    Registrador.Nota("MINUTO: " + m.ATexto()); Registrador.Resumen = ResumenDe(rv, Completa, Escucha, Aprendido); CopiarRegistro();
                    try { UltimoInforme = Historial.Actualizar(rv, UltimoInforme); GuardarLectura(rv); } catch { }
                    return rv;
                }
            });
        }
    }
}

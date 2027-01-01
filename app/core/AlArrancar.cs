// MCKAY CARSCAN - Al arrancar: cómo estaba el motor cuando se lo enchufó, y cómo se portó si alguien lo arrancó. SOLO LEE.
// Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE).
// Mientras no haya nada más que hacer, la app mira la tensión con el adaptador: eso no le pregunta nada al auto. Si la ve caer como cuando gira el burro, y el motor contesta que anda,
// graba sola los primeros dos minutos. No pide nada, no espera a nadie, y suelta el adaptador apenas se toca cualquier otra cosa.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Threading;

namespace McKayCarScan
{
    // El agua contra el aire, con el motor apagado y recién enchufado
    public class AlLlegar
    {
        // California toma como arranque en frío el agua hasta 15 °C por encima del aire (13 CCR 1968.2, orden de 2021). Para no errarle, la app pide además que el agua pase de 40:
        // ningún día acá calienta tanto un motor que no anduvo
        public const double Margen = 15, Tibia = 40;
        static readonly CultureInfo ci = new CultureInfo("es-AR");
        public DateTime Hora = DateTime.Now;
        public double Agua = double.NaN, Aire = double.NaN, Afuera = double.NaN;      // el aire que entra al motor · el de afuera, si el auto lo da
        public bool AfueraMal;                                                        // dio -40, dos veces: es lo que da un sensor desconectado
        // Contra cuál se compara: si están los dos, el más caliente. Uno que marque de menos no puede hacer pasar por caliente a un motor frío
        public double Contra { get { return double.IsNaN(Afuera) ? Aire : double.IsNaN(Aire) ? Afuera : Math.Max(Aire, Afuera); } }
        public bool Sirve { get { return !double.IsNaN(Agua) && !double.IsNaN(Contra); } }
        // Verdadero solo si no hay duda. Falso no quiere decir que estuviera frío: en un 208 dio 44 °C de agua y 37 de aire, porque debajo del capó el aire también se calienta
        public bool NoEstabaFrio { get { return Sirve && Agua >= Tibia && Agua - Contra >= Margen; } }
        static string G(double v) { return v.ToString("0", ci) + " °C"; }
        public string Numeros { get { return "Agua " + G(Agua) + (double.IsNaN(Aire) ? "" : " · aire que entra " + G(Aire)) + (double.IsNaN(Afuera) ? "" : " · afuera " + G(Afuera)); } }
        public void Sumar(List<Hallazgo> h)
        {
            if (NoEstabaFrio) h.Add(new Hallazgo { Nivel = "info", Titulo = "El motor no estaba frío al enchufarlo (" + G(Agua) + ")", Certeza = "probable", Ficha = "llegada:frio",
                Detalle = "El aire estaba a " + G(Contra) + ": anduvo hace poco. Si no lo usaste vos, pedí verlo en frío, sin que lo arranquen antes. Hay ruidos, humo y fallas que en caliente se notan menos. No quiere decir que escondan algo.",
                Porque = "El agua estaba más de 15 °C por encima del aire, que es hasta donde California lo toma como arranque en frío, y pasaba los 40 °C." });
            if (AfueraMal) h.Add(new Hallazgo { Nivel = "info", Titulo = "La temperatura de afuera marca -40 °C", Certeza = "dudoso", Ficha = "llegada:afuera", Detalle = "Puede ser el sensor o su cable, o que este auto no lo tenga. Si tiene climatizador, probalo: suele usar ese dato.", Porque = "Es el número que da un sensor desconectado. Se preguntó dos veces." });
        }
        static string N(double v) { return double.IsNaN(v) ? "" : v.ToString("0", CultureInfo.InvariantCulture); }
        public string ATexto() { return Hora.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) + ";agua=" + N(Agua) + ";aire=" + N(Aire) + ";afuera=" + N(Afuera) + ";mal=" + (AfueraMal ? 1 : 0); }
        public static AlLlegar De(string t)
        {
            var p = (t ?? "").Trim().Split(';'); DateTime f; if (p.Length != 5 || !DateTime.TryParseExact(p[0], "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out f)) return null;
            var r = new AlLlegar { Hora = f }; for (int i = 1; i < p.Length; i++) { int k = p[i].IndexOf('='); double v; if (k < 0 || !double.TryParse(p[i].Substring(k + 1), NumberStyles.Float, CultureInfo.InvariantCulture, out v)) continue; string n = p[i].Substring(0, k); if (n == "agua") r.Agua = v; else if (n == "aire") r.Aire = v; else if (n == "afuera") r.Afuera = v; else if (n == "mal") r.AfueraMal = v == 1; }
            return r.Sirve || r.AfueraMal ? r : null;
        }
    }

    // Lo que se grabó desde que arrancó
    public class Arrancada
    {
        public const double Poco = 5;            // con menos segundos que esto no hay nada que mostrar
        public const string Empieza = "# ARRANQUE, empieza", Termina = "# ARRANQUE, termina";      // en la lectura guardada, entre estos dos renglones está lo que se preguntó solo: no cuenta como haber medido el motor en marcha
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        public MinutoMotor Motor = new MinutoMotor();
        public PruebaBateria Bateria;            // solo si se vio bien la caída
        public double Regula = double.NaN;       // a los cuántos segundos empezó a corregir la mezcla sola
        public string Fin = "";                  // «apago»: se apagó solo o lo apagaron · «movio»: el auto se movió · «corto»: dejó de contestar · «otra»: se hizo otra cosa. Vacío: llegó al final
        public double SeApagoAntes = double.NaN; // antes de esta había arrancado y se apagó enseguida, a los tantos segundos
        public bool Corta { get { return Fin == "apago" && Motor.Dura < 20; } }
        public string Resumen
        {
            get
            {
                string s = Motor.Resumen; if (!double.IsNaN(Regula)) s += " · empezó a corregir la mezcla " + (Regula < 3 ? "enseguida" : "a los " + Regula.ToString("0", Inv) + " s");
                return s + (Fin == "apago" ? " · se apagó a los " + Motor.Dura.ToString("0", Inv) + " s" : "") + (double.IsNaN(SeApagoAntes) ? "" : " · antes había arrancado y se apagó a los " + SeApagoAntes.ToString("0", Inv) + " s");
            }
        }
        public string Explica { get { return "Se grabó solo: los primeros " + Motor.Dura.ToString("0", Inv) + " segundos desde que arrancó. Es lo que hizo; no dice si está bien o mal." + (Fin == "apago" ? " Después se apagó, o lo apagaron." : Fin == "movio" ? " Se cortó porque el auto se movió." : Fin == "corto" ? " Se cortó porque el auto dejó de contestar, o le sacaron el contacto." : "") + (double.IsNaN(SeApagoAntes) ? "" : " Antes había arrancado y se apagó a los " + SeApagoAntes.ToString("0", Inv) + " segundos."); } }

        // Queda en un renglón de la lectura guardada: así se vuelve a ver igual, sin el auto
        public string ATexto()
        {
            var sb = new StringBuilder(Motor.ATexto()); sb.Append("|regula=").Append(double.IsNaN(Regula) ? "" : Regula.ToString("0.#", Inv)).Append("|fin=").Append(Fin).Append("|antes=").Append(double.IsNaN(SeApagoAntes) ? "" : SeApagoAntes.ToString("0.#", Inv)).Append("|bat=");
            if (Bateria != null) { sb.Append(Bateria.Reposo.ToString("0.0", Inv)).Append(Bateria.EnMarcha ? ";1" : ";0"); foreach (var p in Bateria.Puntos) sb.Append(';').Append(p[0].ToString("0.00", Inv)).Append(':').Append(p[1].ToString("0.0", Inv)); }
            return sb.ToString();
        }
        public static Arrancada De(string t)
        {
            var p = (t ?? "").Trim().Split('|'); if (p.Length != 5) return null; var a = new Arrancada { Motor = MinutoMotor.De(p[0]) ?? new MinutoMotor() }; double v;
            foreach (var x in p) { int i = x.IndexOf('='); if (i < 0) continue; string n = x.Substring(0, i), d = x.Substring(i + 1); if (n == "regula" && double.TryParse(d, NumberStyles.Float, Inv, out v)) a.Regula = v; else if (n == "antes" && double.TryParse(d, NumberStyles.Float, Inv, out v)) a.SeApagoAntes = v; else if (n == "fin") a.Fin = d; else if (n == "bat" && d.Length > 0) a.Bateria = BateriaDe(d); }
            return a.Sirve || a.Bateria != null ? a : null;
        }
        static PruebaBateria BateriaDe(string d)
        {
            var q = d.Split(';'); double r; if (q.Length < 6 || !double.TryParse(q[0], NumberStyles.Float, Inv, out r)) return null; var b = new PruebaBateria { Reposo = r, EnMarcha = q[1] == "1" };
            for (int i = 2; i < q.Length; i++) { var z = q[i].Split(':'); double s, v; if (z.Length == 2 && double.TryParse(z[0], NumberStyles.Float, Inv, out s) && double.TryParse(z[1], NumberStyles.Float, Inv, out v)) b.Puntos.Add(new[] { s, v }); }
            McKayCarScan.Bateria.Juzgar(b); return Vale(b) ? b : null;
        }
        // La misma vara que la prueba hecha a mano: si no se midió bien mientras giraba, no se dice nada
        public static bool Vale(PruebaBateria b) { return b != null && !b.SeApago && b.SeVio && b.EnMarcha && (b.Nivel == "atencion" || b.Nivel == "dato"); }
        public bool Sirve { get { return Motor.Dura >= Poco && Motor.Series.Exists(delegate(SerieMinuto s) { return s.Id == "rpm"; }); } }

        // Al copiar el auto ya se le pregunta todo esto con el motor en marcha: sale de ahí, sin preguntarle nada de más ni pedir nada
        public static Arrancada DeCinta(Cinta g, DateTime desde)
        {
            if (g == null) return null; var a = new Arrancada(); var s = MinutoMotor.Vacias(); DateTime t0 = DateTime.MinValue; bool apagado = false; double larga = double.NaN, fin = 0; bool regula = false;      // en qué momento empezó a corregir la mezcla no se dice: al copiar se pregunta salteado
            foreach (var x in g.Todo)
            {
                if (x.Hora < desde || x.Caso != Caso.Contesto || x.Danada || x.Pide.Length > 0 || x.Pedido.Length != 4 || !x.Pedido.StartsWith("01", StringComparison.Ordinal)) continue;
                int pid = Convert.ToInt32(x.Pedido.Substring(2), 16); double en = (x.Hora - t0).TotalSeconds;
                if (pid == 0x0C)
                {
                    var r = Pids.Decodificar(pid, x.Dato, x.Contesta); if (r == null) continue;
                    if (t0 == DateTime.MinValue) { if (r.Valor < 300) { apagado = true; continue; } if (!apagado) return null; t0 = x.Hora; en = 0; }      // ya estaba en marcha: no se vio arrancar
                    else if (r.Valor < 300) { a.Fin = "apago"; break; }
                    if (en > Obd.SegundosArranque) break; s[0].Puntos.Add(new KeyValuePair<double, double>(en, r.Valor)); fin = en; continue;
                }
                if (t0 == DateTime.MinValue || en > Obd.SegundosArranque) continue;
                if (pid == 0x03) { var d = x.Dato; regula = d.Length > 0 && (d[0] == 2 || d[0] == 16); continue; }
                var v = Pids.Decodificar(pid, x.Dato, x.Contesta); if (v == null || Pids.Imposible(pid, v.Valor)) continue;
                if (pid == 0x05) s[1].Puntos.Add(new KeyValuePair<double, double>(en, v.Valor)); else if (pid == 0x04) s[2].Puntos.Add(new KeyValuePair<double, double>(en, v.Valor)); else if (pid == 0x07) larga = v.Valor; else if (pid == 0x06 && regula) s[3].Puntos.Add(new KeyValuePair<double, double>(en, v.Valor + (double.IsNaN(larga) ? 0 : larga)));
            }
            if (t0 == DateTime.MinValue) return null; a.Motor.Fecha = t0; a.Motor.Dura = fin; a.Motor.Series.AddRange(s.FindAll(delegate(SerieMinuto q) { return q.Puntos.Count >= 3; })); return a.Sirve ? a : null;
        }
    }

    public partial class Obd
    {
        // Se llama al final de la revisión, solo si el motor contestó que está quieto. El agua y el de afuera ya se leyeron; falta el aire que entra, que con el motor apagado no se pregunta nunca más
        internal void LeerAlLlegar(Revision rv)
        {
            if (elm.Canal is CanalRepetido) return; double rpm = double.NaN; var a = new AlLlegar(); foreach (var v in rv.Instantaneos) { if (v.Pid == 0x0C) rpm = v.Valor; else if (v.Pid == 0x05 && !Pids.Imposible(0x05, v.Valor)) a.Agua = v.Valor; }
            if (rpm != 0) return; double x;
            if (Soporta(0x0F) && Dos(0x0F, out x) && !Pids.Imposible(0x0F, x)) a.Aire = x;
            if (Soporta(0x46) && Dos(0x46, out x)) { if (x <= -40) a.AfueraMal = true; else if (!Pids.Imposible(0x46, x)) a.Afuera = x; }
            if (a.Sirve || a.AfueraMal) rv.Llegada = a;
        }
        // Dos veces y parecido: uno solo mal leído no sirve
        bool Dos(int pid, out double v) { v = double.NaN; var a = LeerPidMotor(pid); var b = a == null ? null : LeerPidMotor(pid); if (a == null || b == null || Math.Abs(a.Valor - b.Valor) > 3) return false; v = b.Valor; return true; }

        public static double SegundosArranque = 120;
    }

    // Lo que está haciendo el que mira. Lo escribe su hilo y lo lee la ventana
    public class Vigia
    {
        public volatile string Estado = "";      // mira · arranca · graba · listo · «»: no hay nada que mirar
        public volatile int Quedan;
        public volatile bool Soltar;             // hay otra cosa que hacer con el adaptador
        internal Thread Hilo; internal Obd De; internal Revision Rv; internal Arrancada Grabo; internal bool Sabe, Anda, YaAnda;      // Anda: al terminar, el motor seguía en marcha y nadie pidió otra cosa · YaAnda: lo que se vio no era un arranque
        readonly Stopwatch reloj = Stopwatch.StartNew(); internal double T { get { return reloj.Elapsed.TotalSeconds; } }
    }

    public partial class Sesion
    {
        Vigia vigia; Revision yaMiro;
        public static bool VigilarVirtuales = false;      // los autos de prueba no arrancan solos: solo para las pruebas
        public static double MinutosVigilando = 30;       // después deja de mirar: nadie está por arrancar nada
        const int Entre = 90;                             // cada cuántas milésimas mira la tensión

        public string VigiaEstado { get { var g = vigia; return g == null ? "" : g.Estado; } }
        public int VigiaQuedan { get { var g = vigia; return g == null ? 0 : g.Quedan; } }
        public bool VigiaLista { get { var g = vigia; return g != null && g.Estado == "listo"; } }

        // Lo llama la ventana cada tanto, cuando no está haciendo nada. Falso: no hace falta, o ya está mirando
        public bool Vigilar()
        {
            var o = Obd; var rv = Ultima; if (vigia != null || o == null || rv == null || ReferenceEquals(rv, yaMiro) || !o.Conectado || !o.Enchufado || o.EsRegistro || (o.EsVirtual && !VigilarVirtuales) || Claude.Espera || Claude.ConElAuto) return false;
            if (rv.DeBiblioteca || (rv.Arrancada != null && !rv.Arrancada.Corta)) return false;      // si ahora está apagado se lo pregunta al motor, una vez: lo que dice el informe puede ser de otra lectura del día
            var g = new Vigia { De = o, Rv = rv, Estado = "mira" }; vigia = g; g.Hilo = new Thread(delegate() { VigiaCorrer(g); }) { IsBackground = true, Name = "Vigía" }; g.Hilo.Start(); return true;
        }
        // Lo que la persona pide va primero. Lo que se haya grabado hasta acá queda
        internal void SoltarVigia()
        {
            var g = vigia; if (g == null) return; g.Soltar = true; if (g.Hilo != null && g.Hilo != Thread.CurrentThread && g.Hilo.IsAlive) g.Hilo.Join(5000);      // si no llegó a terminar, igual no vuelve a preguntar nada: mira «Soltar» antes de cada cosa
            if (g.Estado != "listo") vigia = null;
        }

        double Mirar(Vigia g)
        {
            lock (this)
            {
                if (g.Soltar) return double.NaN; var c = g.De.Elm.Canal as CanalRegistrado; if (c != null) c.Callado = true;      // son miles de medidas iguales: no van a la lectura guardada
                try { return McKayCarScan.Bateria.DeTexto(g.De.Elm.ComandoTexto("ATRV", 800)); } finally { if (c != null) c.Callado = false; }
            }
        }

        void VigiaCorrer(Vigia g)
        {
            bool hay = false;
            try
            {
                if (!EstaApagado(g)) return; var ult = new List<double[]>(); int nada = 0;
                while (!g.Soltar && g.T < MinutosVigilando * 60)
                {
                    double v = Mirar(g), t = g.T; if (g.Soltar) break;
                    if (double.IsNaN(v)) { if (++nada >= 12) break; Thread.Sleep(Entre); continue; } nada = 0;      // este adaptador no da la tensión: queda el botón de siempre
                    if (ult.Count >= 8)
                    {
                        double r = Reposo(ult); if (!g.Sabe && ult.Count <= 12 && r > 13.3) break;      // el motor no contestó, y el alternador está cargando: ya estaba en marcha
                        if (v <= r - McKayCarScan.Bateria.Caida || (v >= r + 0.6 && v > 13))
                        {
                            g.Estado = "arranca"; ult.Add(new[] { t, v }); if (Arranco(g, r, ult)) { hay = true; break; }
                            if (g.Soltar || g.YaAnda) break; g.Estado = "mira"; ult.Clear(); continue;      // fue otra cosa: las luces, el aire, un intento que no arrancó
                        }
                    }
                    ult.Add(new[] { t, v }); if (ult.Count > 30) ult.RemoveAt(0); Thread.Sleep(Entre);
                }
            }
            catch (AdaptadorMudo) { }      // se desenchufó o se durmió la compu: lo que se grabó, queda
            catch (Exception ex) { Registrador.Nota("No se pudo seguir mirando si arranca: " + ex.Message); }      // es un agregado: queda el botón de siempre
            finally
            {
                if (g.Grabo != null && !g.Grabo.Sirve && g.Grabo.Bateria == null) g.Grabo = null;
                if (hay || g.Grabo != null) g.Estado = "listo"; else { g.Estado = ""; if (!g.Soltar) yaMiro = g.Rv; if (vigia == g && !g.Soltar) vigia = null; }
            }
        }
        // Una sola pregunta antes de ponerse a mirar. Si ya está en marcha no se lo vio arrancar: en los autos nuevos el alternador carga de a ratos, y eso se parece a un arranque
        bool EstaApagado(Vigia g)
        {
            lock (this) { if (g.Soltar) return false; var r = g.De.LeerPidMotor(0x0C); g.Sabe = r != null; return r == null || r.Valor == 0; }
        }
        static double Reposo(List<double[]> l) { var o = l.ConvertAll(delegate(double[] x) { return x[1]; }); o.Sort(); return o[o.Count / 2]; }

        // Parece que le dieron arranque. Se mide seguido hasta que se recupere y después se le pregunta al motor. Falso: no arrancó
        bool Arranco(Vigia g, double reposo, List<double[]> antes)
        {
            var o = g.De; int reinicios = o.Elm.Reinicios; var b = new PruebaBateria { Reposo = reposo, EsVirtual = o.EsVirtual }; double t0 = antes[0][0]; foreach (var x in antes) b.Puntos.Add(new[] { x[0] - t0, x[1] });
            double empezo = g.T, fin = double.NaN, otra = 0; var vueltas = new List<KeyValuePair<double, double>>(); Registrador.Nota(Arrancada.Empieza.Substring(2));
            try
            {
                while (!g.Soltar)
                {
                    double v = Mirar(g), t = g.T; if (!double.IsNaN(v)) b.Puntos.Add(new[] { t - t0, v });
                    if (double.IsNaN(fin) && (McKayCarScan.Bateria.Terminada(b.Puntos, reposo) >= 0 || v >= reposo + 0.8)) fin = t + 2.5; if (t > fin || t > empezo + 15) break;
                    // Ya no gira el burro: las vueltas del primer momento, entre medida y medida. En la línea vieja no, que tarda
                    if (!double.IsNaN(fin) && o.Elm.EsCan && o.Elm.Reinicios == reinicios && t >= otra) { otra = t + 0.3; try { lock (this) { var r = g.Soltar ? null : o.LeerPidMotor(0x0C); if (r != null && r.Valor > 0) vueltas.Add(new KeyValuePair<double, double>(g.T, r.Valor)); } } catch (AdaptadorMudo) { throw; } catch (Exception) { } }
                    Thread.Sleep(15);
                }
                return !g.Soltar && Mide(g, reposo, b, double.IsNaN(fin) ? empezo : fin - 2.5, reinicios, vueltas);
            }
            finally { Registrador.Nota(Arrancada.Termina.Substring(2)); }
        }
        bool Mide(Vigia g, double reposo, PruebaBateria b, double giro, int reinicios, List<KeyValuePair<double, double>> vueltas)
        {
            var o = g.De;
            // En la línea vieja el arranque suele cortar la charla: se saluda de nuevo, como al sumar el motor a mano
            int si = 0, no = 0; double hasta = g.T + 12;
            while (!g.Soltar && si < 2 && no < 3 && g.T < hasta)
            {
                ValorPid r = null; try { lock (this) { if (g.Soltar) break; if (!o.Elm.EsCan && si == 0) o.AdaptadorSucio = true; r = o.LeerPidMotor(0x0C); } } catch (AdaptadorMudo) { throw; } catch (Exception) { }
                if (r == null) { Thread.Sleep(300); continue; } if (r.Valor > 300) si++; else { no++; Thread.Sleep(400); }
            }
            if (si < 2) return false; if (YaVenia(g, giro)) { g.YaAnda = true; return false; }
            b.EnMarcha = true; if (o.Elm.Reinicios > reinicios) b = null; else { b.Puntos = Recortar(b.Puntos, reposo); McKayCarScan.Bateria.Juzgar(b); if (!Arrancada.Vale(b) || b.Hasta - b.Desde > 6) b = null; }      // tanto rato abajo no es un arranque solo: pueden ser los calentadores de un diésel
            g.Grabo = new Arrancada { Bateria = b }; var vieja = g.Rv.Arrancada; if (vieja != null && vieja.Corta) { g.Grabo.SeApagoAntes = vieja.Motor.Dura; if (b == null) g.Grabo.Bateria = vieja.Bateria; }
            Grabar(g, giro, vueltas.ConvertAll(delegate(KeyValuePair<double, double> x) { return new KeyValuePair<double, double>(Math.Max(0, x.Key - giro), x.Value); })); return true;
        }
        // Si el auto cuenta hace cuánto que arrancó y es más que lo que se vio, ya estaba en marcha: lo que se movió fue otra cosa
        bool YaVenia(Vigia g, double giro) { lock (this) { if (g.Soltar || !g.De.Soporta(0x1F)) return false; var r = g.De.LeerPidMotor(0x1F); return r != null && r.Valor > g.T - giro + 15; } }
        // Un segundo antes de la caída y todo lo que sigue, hasta que se recuperó. De ahí en más alcanza con diez por segundo
        static List<double[]> Recortar(List<double[]> l, double reposo)
        {
            int i = l.FindIndex(delegate(double[] x) { return x[1] <= reposo - McKayCarScan.Bateria.Caida; }); if (i < 0) return l; double d = Math.Max(0, l[i][0] - 1); int f = McKayCarScan.Bateria.Terminada(l, reposo); var r = new List<double[]>(); double va = -1;
            for (int k = 0; k < l.Count; k++) { double s = Math.Round(l[k][0] - d, 2); if (s < 0 || (f >= 0 && k > f + 1 && s - va < 0.1)) continue; r.Add(new[] { s, l[k][1] }); va = s; } return r;
        }

        void Grabar(Vigia g, double giro, List<KeyValuePair<double, double>> vueltas)
        {
            var o = g.De; var a = g.Grabo; var m = a.Motor; m.Fecha = DateTime.Now; m.Series.AddRange(MinutoMotor.Vacias()); m.Series[0].Puntos.AddRange(vueltas); g.Quedan = (int)McKayCarScan.Obd.SegundosArranque; g.Estado = "graba"; Energia.NoSuspender();
            bool nafta = g.Rv.Combustible != "Diésel", regula = false, rara = false; double larga = double.NaN; int vuelta = 0, callado = 0, quieto = 0; Action<int, double> suma = delegate(int cual, double v) { m.Series[cual].Puntos.Add(new KeyValuePair<double, double>(Math.Max(0, g.T - giro), v)); };
            Func<int, ValorPid> pide = delegate(int pid) { lock (this) { if (g.Soltar) return null; return pid == 0x0C || o.Soporta(pid) ? o.LeerPidMotor(pid) : null; } };
            try
            {
                while (true)
                {
                    double t = g.T - giro; if (t >= McKayCarScan.Obd.SegundosArranque) { g.Anda = true; break; } if (g.Soltar) { a.Fin = "otra"; break; } g.Quedan = (int)Math.Ceiling(McKayCarScan.Obd.SegundosArranque - t); double empezo = g.T;
                    var r = pide(0x0C); if (g.Soltar) { a.Fin = "otra"; break; } if (r == null) { if (++callado >= 4) { a.Fin = "corto"; break; } Thread.Sleep(250); continue; } callado = 0;
                    if (r.Valor < 300) { r = pide(0x0C); if (r != null && r.Valor < 300) { a.Fin = "apago"; break; } if (r == null) continue; }
                    suma(0, r.Valor); ValorPid x;
                    switch (vuelta++ % 6)
                    {
                        case 0: if ((x = pide(0x05)) != null && !Pids.Imposible(0x05, x.Valor)) suma(1, x.Valor); break;
                        case 1: if (nafta && o.Soporta(0x03)) { byte[] d; lock (this) d = g.Soltar ? null : o.LeerCrudo("0103", 0x41, 0x03); if (d != null && d.Length > 0) { regula = d[0] == 2 || d[0] == 16; if (regula && double.IsNaN(a.Regula)) a.Regula = Math.Max(0, g.T - giro); } } break;
                        // La mezcla solo dice algo cuando el motor ya la está corrigiendo
                        case 2: if (regula && !rara && (x = pide(0x06)) != null) { if (Pids.Imposible(0x06, x.Valor)) rara = true; else suma(3, x.Valor + (double.IsNaN(larga) ? 0 : larga)); } break;
                        case 3: if ((x = pide(0x04)) != null) suma(2, x.Valor); break;
                        case 4: if (regula && !rara && (x = pide(0x07)) != null) { if (Pids.Imposible(0x07, x.Valor)) rara = true; else larga = x.Valor; } break;
                        case 5: if ((x = pide(0x0D)) != null) { quieto = x.Valor > 0 ? quieto + 1 : 0; if (quieto >= 2) { a.Fin = "movio"; return; } } break;
                    }
                    int resto = (int)(1000 * (0.35 - (g.T - empezo))); if (resto > 0) Thread.Sleep(resto);
                }
            }
            finally
            {
                if (!g.Anda && a.Fin.Length == 0) a.Fin = "corto";      // se desenchufó
                if (rara) { m.Series[3].Puntos.Clear(); a.Regula = double.NaN; } var v0 = m.Series[0].Puntos; m.Dura = v0.Count == 0 ? 0 : v0[v0.Count - 1].Key; m.Series.RemoveAll(delegate(SerieMinuto s) { return s.Puntos.Count < 2; }); g.Quedan = 0; Energia.Soltar();
            }
        }

        // Lo grabado entra en el informe. Si el motor sigue en marcha y nadie pidió otra cosa, se suma también lo que se mide con el motor prendido: es lo mismo que «Ya lo arranqué», sin tener que tocarlo
        public Tarea CerrarArrancada()
        {
            return Tarea.Iniciar(delegate(Tarea t)
            {
                var g = vigia; if (g == null || g.Estado != "listo") return Ultima; vigia = null; var rv = Ultima; if (rv == null || !ReferenceEquals(rv, g.Rv)) return rv;      // mientras tanto se leyó otro auto
                lock (this)
                {
                    bool algo = PonerArrancada(rv, g.Grabo);
                    if (g.Anda && (!rv.EnMarcha || Reporte.FaltaMedir(rv).Length > 0) && ReferenceEquals(Obd, g.De) && Obd.Enchufado)
                        try { Obd.SumarMotor(rv, delegate(string s, int p) { t.Avisar(s, p); }); algo = true; Registrador.Nota("Se sumó lo del motor prendido: " + rv.Resultado); AnotarFichas(rv); }
                        catch (Exception) { }      // queda el botón de siempre
                    if (algo) GuardarArrancada(rv);
                    return rv;
                }
            });
        }
        bool PonerArrancada(Revision rv, Arrancada a)
        {
            if (rv == null || a == null) return false; if (a.Sirve) rv.Arrancada = a; if (rv.Bateria == null && a.Bateria != null) { rv.Bateria = a.Bateria; if (!rv.Pruebas.Contains("batería al arrancar")) rv.Pruebas.Add("batería al arrancar"); }
            if (a.Sirve && !rv.Pruebas.Contains("los primeros minutos desde que arrancó")) rv.Pruebas.Add("los primeros minutos desde que arrancó"); Registrador.Nota("ARRANQUE: " + a.ATexto()); Evaluador.Evaluar(rv); return true;
        }
        void GuardarArrancada(Revision rv)
        {
            Registrador.Resumen = ResumenDe(rv, Completa, Escucha, Aprendido); CopiarRegistro(); try { UltimoInforme = Historial.Actualizar(rv, UltimoInforme); GuardarLectura(rv); } catch (Exception ex) { NoGuardo(ex); }
        }
        // Se está por desconectar: si había algo grabado y todavía no entró en el informe, entra ahora
        void CerrarVigia()
        {
            SoltarVigia(); var g = vigia; vigia = null; yaMiro = null; if (g == null || g.Estado != "listo" || g.Grabo == null || !ReferenceEquals(g.Rv, Ultima)) return;
            try { if (PonerArrancada(Ultima, g.Grabo)) GuardarArrancada(Ultima); } catch (Exception ex) { NoGuardo(ex); }
        }
    }
}

// MCKAY CARSCAN - Charla: «Preguntarle a Claude», siempre a mano, sin salir de lo que se está mirando
// Usa la misma carpeta y las mismas reglas que «Aprender con Claude» (ver Puente.cs), pero sin ocupar el adaptador: se lo pide solo cuando Claude quiere preguntarle algo al auto,
// espera su turno, y si la persona empieza otra cosa se lo devuelve. Sin el auto enchufado, la charla es sobre lo que ya se leyó.
// Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE).

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace McKayCarScan
{
    public class CharlaClaude
    {
        public readonly EstadoPuente Estado = new EstadoPuente();
        public volatile bool Abierta, Cerrar;
        public volatile bool Cede;                  // la persona empezó otra cosa: se le devuelve el adaptador
        public volatile bool Corta;                 // la persona tocó «Cortar»
        public volatile int Porcentaje;
        public volatile bool Espera, ConElAuto;     // esperando el turno · preguntándole al auto ahora
        public volatile string Informe = "", Mirando = "", Ocupada = "", Mal = "";      // los pone la ventana: lo que se leyó, qué pantalla se ve y qué está haciendo la app. Mal: no se pudo usar la carpeta
        public string Carpeta = "";
        internal BuzonPuente Buzon; internal Thread Hilo; internal DateTime Pausa = DateTime.MinValue, InformeDe = DateTime.MinValue;

        // Claude toca «atento.txt» mientras mira la carpeta. Se compara con la vez anterior y no con la hora: los relojes pueden no ser iguales
        public const int SegundosAtento = 90;
        long sello = -1, visto;
        internal void MirarAtento()
        {
            try { var f = new FileInfo(Path.Combine(Carpeta, "atento.txt")); long s = f.Exists ? f.LastWriteTimeUtc.Ticks : 0; if (sello >= 0 && s != sello && s != 0) Vio(); sello = s; }
            catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
        internal void Vio() { Interlocked.Exchange(ref visto, DateTime.UtcNow.Ticks); }
        public bool Atento { get { return Abierta && (Espera || ConElAuto || (DateTime.UtcNow - new DateTime(Interlocked.Read(ref visto), DateTimeKind.Utc)).TotalSeconds < SegundosAtento); } }
        public bool Vino { get { return Interlocked.Read(ref visto) > 0; } }      // alguna vez miró
    }

    // Lo que la app sabe de este auto, en un texto que Claude pueda leer. Sin el chasis entero ni la patente
    public static class InformeClaude
    {
        static readonly CultureInfo Es = new CultureInfo("es-AR");
        static string Uno(string s) { return (s ?? "").Replace("\r", " ").Replace("\n", " ").Trim(); }
        static readonly Regex Entero = new Regex("\\b([A-HJ-NPR-Z0-9]{10})(?=[A-HJ-NPR-Z0-9]*[0-9])[A-HJ-NPR-Z0-9]{7}\\b");
        // Por si algún texto trae el chasis entero: quedan los primeros 10 lugares
        public static string Tapar(string s) { return Entero.Replace(s ?? "", delegate(Match m) { string x = m.Value; int letras = 0, nums = 0; foreach (char c in x) if (char.IsDigit(c)) nums++; else letras++; return letras >= 3 && nums >= 3 ? x.Substring(0, 10) + "0000000" : x; }); }

        public static string Nivel(string n) { return n == "problema" ? "importante" : n == "atencion" ? "para atender" : n == "ok" ? "bien" : n == "dato" ? "medido, sin opinar" : "no se sabe"; }

        public static string De(Revision rv, string entendio, string dondeEsta)
        {
            var sb = new StringBuilder(); Action<string> r = delegate(string s) { sb.Append(s).Append("\r\n"); };
            r("LO QUE LEYÓ McKAY CARSCAN DE ESTE AUTO");
            if (rv == null) { r("Todavía no se leyó ningún auto. " + dondeEsta); return sb.ToString(); }
            r(dondeEsta); r("");
            var re = Repaso.De(rv);
            r("LO QUE VE LA PERSONA EN LA PANTALLA");
            r("Título: " + (re.Titulo.Length > 0 ? re.Titulo : rv.ResultadoTexto) + (re.Tambien.Length > 0 ? " · " + re.Tambien : ""));
            if (rv.SinRevisarTexto.Length > 0) r(Uno(rv.SinRevisarTexto));
            int n = 0; foreach (var c in re.Cosas) { r(++n + ". [" + Nivel(c.Nivel) + "] " + Uno(c.Titulo) + (c.Codigo.Length > 0 ? " · código " + c.Codigo : "") + (c.De != null ? " · en " + c.De.Nombre : "") + ": " + Uno(c.Texto)); if (c.Mecanico.Length > 0) r("   Para el mecánico: " + Uno(c.Mecanico)); }
            foreach (var t in re.Tarjetas) r("Tarjeta " + t.Nombre + ": " + Uno(t.Estado) + " (" + Nivel(t.Nivel) + ")");
            r(""); r("KILÓMETROS"); r(Uno(rv.Km.Titulo) + ". " + Uno(rv.Km.Detalle));
            r(""); r("HISTORIA DEL MOTOR");
            foreach (var g in Reporte.Historia(rv)) foreach (var f in g.Filas) r(Uno(g.Titulo) + " · " + Uno(f.Nombre) + ": " + Uno(f.Valor) + (f.Nota.Length > 0 ? " · " + Uno(f.Nota) : "") + (f.Sabe ? "" : " (este motor no lo informa)"));
            var av = Avisos.DeCampanas(rv); av.AddRange(Avisos.DeFama(rv));
            if (av.Count > 0) { r(""); r("LO QUE SE CUENTA DE ESTE MODELO (no se leyó en este auto)"); foreach (var a in av) r((a.Tipo == "campana" ? "Campaña de la marca: " : "Mala fama: ") + Uno(a.Titulo) + (a.Condicion.Length > 0 ? " · " + Uno(a.Condicion) : "") + (a.Texto.Length > 0 ? " · " + Uno(a.Texto) : "")); }
            r(""); foreach (var l in (entendio ?? "").Replace("\r", "").Split('\n')) if (l.StartsWith("# | LO QUE LA APP ENTENDIÓ", StringComparison.Ordinal)) r("EL DETALLE DE LO QUE SE LEYÓ"); else if (l.Length > 0) r(l.StartsWith("# | ", StringComparison.Ordinal) ? l.Substring(4) : l);
            string s2 = sb.ToString(); foreach (var v in Vins(rv)) if (v.Length == 17) s2 = s2.Replace(v, v.Substring(0, 10) + "0000000");
            if (rv.Patente.Length >= 5) s2 = Regex.Replace(s2, Regex.Escape(rv.Patente.Trim()), "(patente)", RegexOptions.IgnoreCase);
            return Tapar(s2);
        }
        static IEnumerable<string> Vins(Revision rv) { yield return rv.Vin; foreach (var m in rv.Modulos) yield return m.Vin ?? ""; }
    }

    public partial class Sesion
    {
        public CharlaClaude Claude = new CharlaClaude();
        public const int LargoDecir = 1200, SegundosTurno = 90;      // copiar un auto lleva 20 minutos: no se lo hace esperar tanto
        public const string EmpezoOtra = "la persona empezó otra cosa en la app: volvé a mandarlo cuando termine";

        // En qué está: enchufado, una lectura guardada, una copia o nada
        public string DondeEsta
        {
            get
            {
                var o = Obd; var rv = Ultima;
                if (o == null || !o.Conectado) return rv == null ? "No hay ningún auto enchufado." : "El auto ya no está enchufado: es lo que se leyó el " + rv.Fecha.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture) + ".";
                if (o.EsCopia) return "Es un auto virtual: la copia de uno real" + (rv == null ? "." : ", hecha el " + rv.Fecha.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture) + ".") + " El auto no está enchufado.";
                if (o.EsRegistro) return "Es una lectura guardada" + (rv == null ? "." : " del " + rv.Fecha.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture) + ".") + " El auto no está enchufado.";
                return (o.EsVirtual ? "Es un auto virtual de prueba, enchufado: los datos son simulados." : "El auto está enchufado ahora.") + (rv == null ? " Todavía no se lo revisó." : "");
            }
        }
        // Lo arma la ventana cuando cambia algo de la revisión
        public string InformeParaClaude() { var rv = Ultima; string d = DondeEsta; string como; var v = VezDeAhora(out como); if (rv != null && !rv.DeBiblioteca && lecturaRuta.Length > 0 && File.Exists(lecturaRuta)) d += "\r\nTodo lo que contestó, renglón por renglón (con el final del chasis tapado): " + lecturaRuta; return InformeClaude.De(rv, rv == null ? "" : ResumenDe(rv, Completa, Escucha, Aprendido), d) + Memoria.Parecidos(rv, v); }

        // Por qué no se le puede preguntar al auto. Vacío: se puede
        string SinAuto()
        {
            var o = Obd;
            if (o == null || !o.Conectado) return "no hay ningún auto enchufado: contestá con lo que ya se leyó";
            if (o.EsCopia) return "es la copia de un auto y el auto no está enchufado: contestá con lo que ya se leyó";
            if (o.EsRegistro) return "es una lectura guardada y el auto no está enchufado: contestá con lo que ya se leyó";
            return o.Enchufado ? "" : "el adaptador se desenchufó";
        }

        public void CharlaAbrir(string carpeta, string leeme)
        {
            if (Claude.Abierta) return;
            var ch = new CharlaClaude { Carpeta = carpeta, Buzon = new BuzonPuente(carpeta), Informe = Claude.Informe, Mirando = Claude.Mirando, Ocupada = Claude.Ocupada, Abierta = true };
            Claude = ch; ch.Hilo = new Thread(delegate() { CharlaCorrer(ch, leeme); }) { IsBackground = true, Name = "Charla" }; ch.Hilo.Start();
        }
        // Espera hasta ese tiempo a que suelte la carpeta y el adaptador
        public void CharlaCerrar(int ms) { var ch = Claude; ch.Cerrar = true; if (ch.Hilo != null && ch.Hilo != Thread.CurrentThread) ch.Hilo.Join(ms); }
        // Lo que la persona escribe. Si Claude le hizo una pregunta, es la respuesta
        public void CharlaEscribir(string texto)
        {
            texto = (texto ?? "").Trim(); if (texto.Length == 0) return; if (texto.Length > 1000) texto = texto.Substring(0, 1000);
            var st = Claude.Estado; if (st.Pide.Length > 0 && !st.Sola && (st.Libre || st.Opciones.Length > 0)) { st.Contestar(texto); return; }
            st.Hablar("Vos", texto, true);
        }
        public void CharlaCortar() { Claude.Corta = true; }
        // Lo que la app tiene para hacer va primero
        void CharlaCeder() { var ch = Claude; if (ch.ConElAuto && Thread.CurrentThread != ch.Hilo) ch.Cede = true; }

        void CharlaCorrer(CharlaClaude ch, string leeme)
        {
            var bz = ch.Buzon; var st = ch.Estado; var guarda = new CharlaEnMemoria(st); CorredorPuente c = null; Obd de = null;
            string ahora = "", ultimo = "", antes = "", inf = null; int pct = 0; StringBuilder sb = null; DateTime latido = DateTime.MinValue, escrito = DateTime.MinValue;
            Action<bool> latir = delegate(bool ya)
            {
                var hoy = DateTime.UtcNow; if (!ya && (hoy - latido).TotalSeconds < 1) return; latido = hoy; ch.MirarAtento();
                string i = ch.Informe; if (i != inf && bz.Informe(i)) { inf = i; ch.InformeDe = DateTime.Now; }
                string e = CharlaEstado(ch, c, ahora, pct, ultimo); if (ya || e != antes || (hoy - escrito).TotalSeconds >= 10) { bz.Estado("hora: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) + "\r\n" + e); antes = e; escrito = hoy; }
                guarda.Mirar(this, false); if (sb != null && ahora.Length > 0) bz.Parcial(ahora, sb.ToString());
            };
            Action<string> escribir = delegate(string l) { if (sb != null) sb.Append(l).Append("\r\n"); };
            Action<string, int> avisar = delegate(string s, int p) { pct = ch.Porcentaje = p; latir(false); };
            try
            {
                bz.Empezar(leeme); st.Prendido = true; st.Empezo = DateTime.UtcNow; latir(true);
                while (!ch.Cerrar)
                {
                    string texto, n = bz.Siguiente(out texto); if (n == null) { latir(false); Thread.Sleep(200); continue; }
                    ch.Vio(); st.Leido(); st.Final = false; ahora = n; pct = ch.Porcentaje = 0; ch.Corta = false; var reloj = System.Diagnostics.Stopwatch.StartNew(); int van = st.Hechas; var rv = Ultima; string corte;
                    sb = new StringBuilder("# McKay CarScan " + Registrador.Version + " · respuestas a " + n + "\r\n# auto | " + AutoTexto(rv) + "\r\n# empezó | " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) + "\r\n");
                    Action anotar = delegate { foreach (var m in st.Escrito(true)) sb.Append("P | la persona escribió | " + m.Hora.ToString("HH:mm:ss", CultureInfo.InvariantCulture) + " | " + m.Texto.Replace('|', '/').Replace('\r', ' ').Replace('\n', ' ') + "\r\n"); };
                    anotar();
                    var g = GuionPuente.Leer(texto, LargoDecir);
                    if (g.Mal.Count > 0) { corte = "no se corrió"; foreach (var m in g.Mal) escribir("X | no se corrió | " + m); }
                    else if (!g.ParaElAuto)
                    {
                        var solo = new CorredorPuente(null) { Estado = st, SinAuto = true, Siempre = true, Resumen = ch.Informe, Escribir = escribir, Avisar = avisar, Cortar = delegate { latir(false); return ch.Cerrar || ch.Corta; }, PorQueCorto = delegate { return ch.Corta ? "lo cortó la persona" : "se cerró la charla"; } };
                        corte = solo.Correr(g); st.Corte = "";
                    }
                    else corte = CharlaConElAuto(ch, g, ref c, ref de, escribir, avisar, latir, n);
                    anotar(); sb.Append("# terminó | " + DateTime.Now.ToString("HH:mm:ss", CultureInfo.InvariantCulture) + " | " + (corte.Length == 0 ? "bien" : corte) + " | " + (st.Hechas - van) + " preguntas en " + (int)reloj.Elapsed.TotalSeconds + " s\r\n");
                    string dijo = sb.ToString(); st.Ultima = bz.Responder(n, dijo); if (g.Mal.Count == 0 && g.ParaElAuto) PreguntasAMemoria(n, texto, dijo); ultimo = n; ahora = ""; sb = null; st.Respuestas++; st.Dice = ""; st.Contestada = DateTime.UtcNow; ch.Vio(); st.Vuelta++; latir(true);
                }
            }
            catch (Exception ex) { ch.Mal = "No se pudo usar la carpeta de la charla: " + ex.Message; }
            finally { if (System.Threading.Monitor.TryEnter(this)) try { CharlaALaCopia(true); } finally { System.Threading.Monitor.Exit(this); } /* si la app está copiando, lo escribe la copia al terminar */ st.Prendido = false; st.Trabajando = false; st.Pide = ""; ch.Espera = ch.ConElAuto = false; ch.Abierta = false; st.Vuelta++; try { latir(true); guarda.Mirar(this, true); } catch (Exception) { } }
        }

        // Espera su turno, le pregunta al auto y devuelve el adaptador. Nunca al mismo tiempo que otra cosa de la app
        string CharlaConElAuto(CharlaClaude ch, GuionPuente g, ref CorredorPuente c, ref Obd de, Action<string> escribir, Action<string, int> avisar, Action<bool> latir, string n)
        {
            var st = ch.Estado; string no = SinAuto(); bool mio = false;
            Func<string, string> nada = delegate(string s) { escribir("X | no se corrió | " + s); return "no se corrió: " + s; };
            if (no.Length > 0) return nada(no);
            ch.Espera = true; SoltarVigia(); st.Vuelta++; var reloj = System.Diagnostics.Stopwatch.StartNew();
            try
            {
                while (!mio)
                {
                    if (ch.Cerrar || ch.Corta) return nada(ch.Corta ? "lo cortó la persona" : "se cerró la charla");
                    if (reloj.Elapsed.TotalSeconds > SegundosTurno) return nada("la app está ocupada" + (ch.Ocupada.Length > 0 ? " (" + ch.Ocupada + ")" : "") + ". Mientras, podés seguir hablando con la persona. Mandalo de nuevo cuando estado.txt no diga «la app está haciendo»");
                    if (DateTime.UtcNow < ch.Pausa) Thread.Sleep(100); else mio = System.Threading.Monitor.TryEnter(this, 200);
                    latir(false); if (!mio && (no = SinAuto()).Length > 0) return nada(no);
                }
                no = SinAuto(); if (no.Length > 0) return nada(no);
                ch.Cede = false; ch.ConElAuto = true; ch.Espera = false; st.Vuelta++; Energia.NoSuspender();
                var virt = Obd.Elm.Canal is CanalRegistrado ? ((CanalRegistrado)Obd.Elm.Canal).Dentro as CanalVirtual : null; bool quieto = virt != null && virt.Auto.Quieto; if (virt != null) virt.Auto.Quieto = true;
                try
                {
                    // Con el mismo auto sigue el mismo: así cuenta los minutos con el motor apagado
                    if (c == null || !ReferenceEquals(de, Obd)) { c = NuevoCorredor(st, Ultima); de = Obd; } else PrepararCorredor(c, Ultima);
                    c.Siempre = true; c.PorQueCorto = delegate { return ch.Corta ? "lo cortó la persona" : ch.Cede && !ch.Cerrar ? EmpezoOtra : "se cerró la charla"; }; c.Escribir = escribir; c.Avisar = avisar; c.Cortar = delegate { latir(false); return ch.Cerrar || ch.Cede || ch.Corta; };
                    Registrador.Nota("CHARLA CON CLAUDE: " + n); string corte; try { corte = c.Correr(g); } finally { Registrador.Nota("CHARLA CON CLAUDE: contestó"); }
                    if (st.Corte.Length > 0) { st.Hablar("App", SinEmpezar(st.Corte)); st.Corte = ""; }
                    if (c.Escucha != null && c.Escucha != Escucha) { Escucha = c.Escucha; AnotarOido(Escucha); }
                    SumarDeLaCharla(c, st.Empezo.ToLocalTime()); CopiarRegistro(); GuardarLectura(Ultima); GuardarSola(); CharlaALaCopia(false); return corte;
                }
                finally { if (virt != null) virt.Auto.Quieto = quieto; }
            }
            catch (Exception ex) { return nada(ex.Message); }
            finally
            {
                bool cedio = ch.Cede; ch.Espera = ch.ConElAuto = ch.Cede = false; if (cedio) ch.Pausa = DateTime.UtcNow.AddMilliseconds(700);      // que lo agarre primero lo que empezó la persona
                if (mio) { lock (EnVivo) ultimaRespuesta = DateTime.UtcNow; System.Threading.Monitor.Exit(this); Energia.Soltar(); } st.Vuelta++;
            }
        }
        // Acá no hay nada para «empezar de nuevo»: la charla sigue
        static string SinEmpezar(string s) { return Regex.Replace(s, " ?(,|y) empezá de nuevo\\.", ".").Replace("Pará.", "Pará, y Claude sigue."); }

        string CharlaEstado(CharlaClaude ch, CorredorPuente c, string ahora, int pct, string ultimo)
        {
            var ci = CultureInfo.InvariantCulture; var s = new StringBuilder(); Action<string, string> r = delegate(string a, string b) { s.Append(a).Append(": ").Append(b).Append("\r\n"); };
            var st = ch.Estado; var rv = Ultima; var o = Obd; string no = SinAuto();
            r("app", "McKay CarScan " + Registrador.Version);
            r("charla", !st.Prendido ? "cerrada" : ch.Espera ? "abierta · " + ahora + " espera su turno: la app está ocupada" : ahora.Length > 0 ? "abierta · corriendo " + ahora + (ch.ConElAuto ? " (" + pct + "%) · " + st.Haciendo : "") : "abierta");
            r("auto", AutoTexto(rv) + (rv != null && rv.EsSimulado ? " · AUTO VIRTUAL" : "")); r("dónde está", DondeEsta); r("se le puede preguntar al auto", no.Length == 0 ? "sí" : "no: " + no);
            if (rv != null) { r("chasis", rv.Vin.Length == 17 ? rv.Vin.Substring(0, 10) + "0000000" : "no llegó"); r("km que marca el tablero", rv.KmTablero.Length > 0 ? rv.KmTablero + " (los anotó la persona, no los leyó la app)" : "la persona no los anotó"); }
            if (no.Length == 0 && o != null) { r("marca", FamiliaDelAuto); r("línea", ProtocoloCorto(o.Elm) + " · " + o.Elm.ProtocoloTexto); if (c != null) { r("voltaje", double.IsNaN(c.Tension) ? "" : c.Tension.ToString("0.0", ci)); r("motor", c.EnMarcha == null ? "no se sabe" : c.EnMarcha == true ? "en marcha" : "apagado"); } }
            r("informe.txt", ch.InformeDe == DateTime.MinValue ? "todavía no está" : "actualizado a las " + ch.InformeDe.ToString("HH:mm:ss", ci));
            if (ch.Ocupada.Length > 0) r("la app está haciendo", ch.Ocupada); if (ch.Mirando.Length > 0) r("la persona está mirando", ch.Mirando);
            if (ultimo.Length > 0) r("última respuesta", ultimo); if (st.Pide.Length > 0) r("esperando a la persona", st.Pide);
            foreach (var m in st.Escrito(false)) r("la persona escribió (" + m.Hora.ToString("HH:mm:ss", ci) + ")", m.Texto.Replace('\r', ' ').Replace('\n', ' '));
            return s.ToString();
        }
    }
}

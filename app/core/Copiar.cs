// MCKAY CARSCAN - Copiar un auto: le pregunta todo lo que la app sabe leer, con el auto quieto, y arma con eso un auto virtual. SOLO LEE.
// Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE).
//
// No manda nada por su cuenta: las preguntas salen de app\datos\copiar.tsv y pasan por el mismo control que las de «Aprender con Claude» (ver Puente.cs).
// Primero en contacto y después, si la persona quiere, con el motor en marcha. Cuida la batería, y mira los errores antes y después.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace McKayCarScan
{
    // Lo que mira la pantalla mientras se copia
    public class EstadoCopia
    {
        public static readonly string[] Fases = { "El motor", "Cada computadora", "Con el motor en marcha", "Guardar" };
        public volatile int Fase; public volatile string Haciendo = "", Corte = ""; public volatile bool Trabajando, Termino, LaCorto;
        public volatile List<CompuCopiada> Compus = new List<CompuCopiada>(); double pct; readonly object traba = new object();
        public double Porcentaje { get { lock (traba) return pct; } set { lock (traba) pct = value; } }
        public EstadoPuente Puente = new EstadoPuente();      // por acá se le pide algo a la persona
        public string Auto = "", Copia = "", Anterior = "";   // el auto y la copia, por su carpeta · Anterior: la copia de antes, para comparar
        public bool Sigue;               // se siguió una que había quedado a medias
        public DateTime Empezo = DateTime.UtcNow; public int Minutos { get { return (int)Math.Round((DateTime.UtcNow - Empezo).TotalMinutes); } }
    }

    public partial class Sesion
    {
        public EstadoCopia Copiando = new EstadoCopia();
        string copiaRuta = ""; DateTime copiaInicio;
        public int SegundosAlCopiar = 8;
        public const int HorasParaSeguir = 24;

        // id: el auto guardado, por su carpeta. "": es nuevo
        public bool SeguirLaCopia;      // a la última le faltó la parte con el motor prendido, y la persona tocó «Seguir»
        public Tarea CopiarAuto(string id, string nombre, string nafta)
        {
            var st = new EstadoCopia(); Copiando = st;
            return Tarea.Iniciar(delegate(Tarea t)
            {
                ExigirAdaptador();
                if (Obd.EsRegistro) throw new Exception("Esto es una lectura guardada: para copiar un auto hace falta tenerlo enchufado.");
                var rv = Ultima; if (rv == null) throw new Exception("Primero hacé la revisión: así se sabe qué auto es.");
                Energia.NoSuspender();
                lock (this)
                {
                    st.Trabajando = true; var virt = Obd.Elm.Canal is CanalRegistrado ? ((CanalRegistrado)Obd.Elm.Canal).Dentro as CanalVirtual : null; bool quieto = virt != null && virt.Auto.Quieto; byte[] rpmDeAntes = null; DateTime pidio = DateTime.MinValue;
                    if (virt != null) virt.Auto.Quieto = true;
                    AutoCopiado a = AutosCopiados.Buscar(id); if (a == null) a = AutosCopiados.Crear(nombre, rv.Auto.Reconocido ? rv.Auto.Marca : rv.Marca, rv.Auto.Modelo, rv.Auto.Reconocido ? rv.Auto.Anio : rv.AnioModelo);
                    AutosCopiados.Poner(a, rv, Obd.Elm.EsCan); a.Guardar(); st.Auto = a.Id; string familia = a.Familia.Length > 0 ? a.Familia : FamiliaDelAuto, linea = a.Linea, chasis = Obd.ChasisActual.Length > 0 ? Obd.ChasisActual : a.Chasis;
                    // Si la última quedó a medias hace poco, se sigue esa: no se pregunta de nuevo lo que ya contestó
                    var c = a.Ultima; st.Sigue = c != null && (!c.Termino || (SeguirLaCopia && c.Momentos.IndexOf("en marcha", StringComparison.Ordinal) < 0)) && c.Lecturas.Count > 0 && Math.Abs((DateTime.Now - c.Fecha).TotalHours) < HorasParaSeguir;
                    if (st.Sigue) { if (a.Copias.Count > 1) st.Anterior = a.Copias[1].Nombre; }
                    else
                    {
                        if (c != null) st.Anterior = c.Nombre; var ahora = DateTime.Now; string b = Path.Combine(a.Carpeta, ahora.ToString("yyyy-MM-dd HH.mm", CultureInfo.InvariantCulture)), d = b; for (int i = 2; Directory.Exists(d); i++) d = b + " (" + i + ")";
                        c = new CopiaAuto { Carpeta = d, Fecha = ahora };
                    }
                    st.Copia = c.Nombre; if (rv.KmTablero.Length > 0) c.Km = rv.KmTablero; if (!string.IsNullOrEmpty(nafta)) c.Nafta = nafta; c.Version = Registrador.Version; c.Corte = "se estaba copiando"; c.Guardar();
                    bool misma = st.Sigue && copiaRuta.Length > 0 && copiaInicio == Registrador.Inicio && string.Equals(Path.GetDirectoryName(copiaRuta), c.Carpeta, StringComparison.OrdinalIgnoreCase) && File.Exists(copiaRuta);
                    var deAntes = new List<Cinta>(); foreach (var g in c.Cintas) if (!misma || !g.Archivo.EndsWith("\\" + Path.GetFileName(copiaRuta), StringComparison.OrdinalIgnoreCase)) deAntes.Add(g);
                    if (!misma) { int n = c.Lecturas.Count; copiaRuta = Path.Combine(c.Carpeta, n == 0 ? "lectura.txt" : "lectura " + (n + 1) + ".txt"); copiaInicio = Registrador.Inicio; }

                    Dictionary<string, Intercambio> ya = null; Cinta va = null; var miro = DateTime.MinValue; double espera = 3; var guardo = DateTime.UtcNow;
                    Action mirar = delegate
                    {
                        var r = System.Diagnostics.Stopwatch.StartNew(); va = Cinta.DeTexto(Registrador.Texto(0), ""); var l = new List<Cinta>(deAntes); l.Add(va); ya = PlanCopia.Mejores(l); double p; st.Compus = AutosCopiados.Contar(familia, linea, ya, out p, chasis); st.Porcentaje = p;
                        espera = Math.Max(3, r.Elapsed.TotalSeconds * 12); miro = DateTime.UtcNow;      // con una lectura larga se mira más espaciado: copiar va primero
                    };
                    Action guardar = delegate { Registrador.Resumen = ResumenDe(rv, Completa, Escucha, Aprendido); Registrador.Copiar(copiaRuta); c.Guardar(); guardo = DateTime.UtcNow; };
                    Func<bool> cortar = delegate
                    {
                        if ((DateTime.UtcNow - miro).TotalSeconds > espera) mirar();
                        if ((DateTime.UtcNow - guardo).TotalSeconds > 60) try { guardar(); } catch (IOException) { guardo = DateTime.UtcNow; } catch (UnauthorizedAccessException) { guardo = DateTime.UtcNow; }      // si se corta la luz o se cierra la app, queda lo que haya
                        // El auto de prueba arranca y se apaga solo cuando se lo piden
                        if (virt != null && virt.Auto.Ecus.Count > 0 && st.Puente.Pide.Length > 0 && (st.Puente.Dibujo == "marcha" || st.Puente.Dibujo == "apagar"))
                        {
                            if (pidio == DateTime.MinValue) pidio = DateTime.UtcNow;
                            else if ((DateTime.UtcNow - pidio).TotalSeconds > 1.5) { if (rpmDeAntes == null) { virt.Auto.Ecus[0].Pids.TryGetValue(0x0C, out rpmDeAntes); rpmDeAntes = rpmDeAntes ?? new byte[2]; } virt.Auto.Ecus[0].Pids[0x0C] = st.Puente.Dibujo == "marcha" ? new byte[] { 0x0D, 0x48 } : new byte[2]; }
                        }
                        else pidio = DateTime.MinValue;
                        return t.Cancelada;
                    };
                    Action<string, int> avisar = delegate(string s, int p) { st.Haciendo = s; t.Avisar(s, p); }; string corte = "";
                    try
                    {
                        var empezoCopia = DateTime.Now.AddSeconds(-2); Registrador.Nota("COPIAR: empieza" + (st.Sigue ? ", sigue una que quedó a medias" : "")); avisar("Mirando que el auto esté parado...", 0); mirar();
                        var co = NuevoCorredor(st.Puente, rv); co.UnaVez = true; co.Familia = familia; co.Cortar = cortar; co.Avisar = avisar; co.Cuidar(true); c.Antes = double.IsNaN(c.Antes) ? co.Tension : c.Antes;
                        if (co.EnMarcha == true) corte = Correr(co, "pedir apagar\n");
                        if (corte.Length == 0 && co.EnMarcha == false) CompletarInforme(rv, false, avisar);

                        // 1. Lo que da el motor por la norma, y lo que se dicen las computadoras entre ellas
                        st.Fase = 0; bool entera = Completa != null && Completa.Corte.Length == 0 && Completa.Escucha != null;
                        if (corte.Length == 0 && !entera && !(st.Sigue && PlanCopia.Faltan(PlanCopia.Para(familia, linea, ya, chasis), ya, true).Length == 0))
                        {
                            var l = Obd.LeerCompleta(rv.MarcaAuto, SegundosAlCopiar, cortar, avisar, Registrador.Nota); Completa = l;
                            if (l.Escucha != null) { Escucha = l.Escucha; Aprende = null; SumarKmOidos(rv, l.Escucha); if (l.Escucha.Estado == "ok") AnotarOido(l.Escucha); co.Escucha = l.Escucha; }
                            if (l.LaCortaron) corte = Lacorto; else if (l.Corte.Length > 0) corte = l.Corte;
                        }
                        mirar();

                        // 2. A cada computadora, lo que falte
                        st.Fase = 1;
                        if (corte.Length == 0)
                        {
                            var plan = PlanCopia.Para(familia, linea, ya, chasis); string que = PlanCopia.Faltan(plan, ya, true) + PlanCopia.Faltan(plan, ya, false); if (que.Length > 0) corte = Correr(co, que);
                            mirar(); SumarLoPreguntado(rv, va, empezoCopia);      // el airbag, por ejemplo, se lee al copiar: tiene que estar en el informe
                        }
                        // Lo que quedó escrito después de estudiarlo. Pasa por el mismo control que todo: si algo no es de solo lectura, no se corre nada
                        if (corte.Length == 0 && File.Exists(a.ParaProbar))
                        {
                            var g = GuionPuente.Leer(File.ReadAllText(a.ParaProbar, Encoding.UTF8)); var r = new StringBuilder("# respuestas a «para probar.txt» · " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) + "\r\n");
                            if (g.Mal.Count > 0) foreach (var m in g.Mal) r.Append("X | no se corrió | " + m + "\r\n"); else { co.Escribir = delegate(string x) { r.Append(x).Append("\r\n"); }; corte = co.Correr(g); co.Escribir = null; }
                            File.WriteAllText(Path.Combine(c.Carpeta, "respuestas.txt"), r.ToString(), new UTF8Encoding(true)); if (g.Mal.Count > 0 || corte.Length == 0) try { File.Move(a.ParaProbar, Path.Combine(c.Carpeta, "probado.txt")); } catch (IOException) { } mirar();
                        }
                        // Los errores otra vez: si apareció alguno nuevo, que se sepa
                        if (corte.Length == 0) { corte = Correr(co, "a motor\n? 03 07\n" + ErroresDe(familia, linea, ya, chasis)); mirar(); c.Errores = AntesYDespues(va); }
                        c.Momentos = Momentos(c, va); guardar();

                        // 3. Con el motor en marcha, sin mover el auto
                        st.Fase = 2;
                        Func<int, string> suyas = delegate(int vuelta) { mirar(); var l = new List<Cinta>(deAntes); l.Add(va); return PlanCopia.FaltanEnMarcha(familia, linea, l, vuelta); };
                        if (corte.Length == 0 && (c.Momentos.IndexOf("en marcha", StringComparison.Ordinal) < 0 || suyas(PlanCopia.VueltasEnMarcha).Length > 0))
                        {
                            corte = Correr(co, "pedir marcha\n");
                            if (corte.Length == 0 && co.EnMarcha == true)
                            {
                                // Lo de la norma antes, en el medio y al final: es con lo que se compara lo que el motor da en su idioma
                                string medir = "a motor\nrepetir {0} 1 " + EnMarcha() + "\n"; corte = Correr(co, string.Format(medir, 6));
                                for (int v = 1; v <= PlanCopia.VueltasEnMarcha && corte.Length == 0; v++) { string que = suyas(v); if (que.Length > 0) corte = Correr(co, que + string.Format(medir, 3)); }
                                if (corte.Length == 0) corte = Correr(co, "a motor\n? 03 07\nvoltaje\nescuchar\n"); mirar(); c.Momentos = Momentos(c, va);
                                CompletarInforme(rv, true, avisar); mirar();
                                // Si se lo vio arrancar, los primeros minutos salen de lo que ya contestó: no se pide ni se pregunta nada de más
                                if (rv.Arrancada == null && (virt == null || VigilarVirtuales)) try { PonerArrancada(rv, Arrancada.DeCinta(va, empezoCopia)); } catch (Exception) { }
                            }
                        }
                        if (!double.IsNaN(co.Tension)) c.Despues = co.Tension;
                        if (co.Escucha != null && co.Escucha != Escucha && co.Escucha.Estado == "ok") { Escucha = co.Escucha; AnotarOido(Escucha); }
                    }
                    catch (FrenoPuente ex) { corte = ex.Message; }
                    catch (AdaptadorMudo ex) { corte = ex.Message; }
                    finally
                    {
                        st.Fase = 3; if (t.Cancelada && corte.Length == 0) corte = Lacorto; st.LaCorto = corte == Lacorto; st.Puente.Pide = ""; st.Haciendo = "Guardando la copia..."; t.Avisar(st.Haciendo, 99); c.Corte = corte; c.Termino = corte.Length == 0; st.Corte = corte;
                        Registrador.Nota("COPIAR: " + (corte.Length == 0 ? "terminó" : "se cortó · " + corte));
                        if (virt != null) { virt.Auto.Quieto = quieto; if (rpmDeAntes != null) virt.Auto.Ecus[0].Pids[0x0C] = rpmDeAntes; }
                        mirar(); c.Momentos = Momentos(c, va); guardar(); a = AutosCopiados.Buscar(a.Id) ?? a; AutosCopiados.EscribirResumen(a);
                        CopiarRegistro(); GuardarLectura(rv); GuardarSola(); CopiaAMemoria(c); st.Termino = c.Termino; st.Trabajando = false;
                    }
                    return st;
                }
            });
        }

        // Arma los primeros autos con las lecturas que ya estaban, en segundo plano. Devuelve cuántas usó
        public static readonly object TrabaTraer = new object();
        public Tarea TraerVirtuales() { return Tarea.Iniciar(delegate(Tarea t) { lock (TrabaTraer) return AutosCopiados.Traer(delegate { return t.Cancelada; }, delegate(string s, int p) { t.Avisar(s, p); }); }); }

        const string Lacorto = "La cortaste vos.";
        static string Correr(CorredorPuente co, string que)
        {
            var g = GuionPuente.Leer(que); if (g.Mal.Count > 0) throw new Exception("La app armó mal una pregunta: " + g.Mal[0]);
            string corte = co.Correr(g); return corte == "lo cortó la persona" ? Lacorto : corte;
        }

        // Los mismos errores que ya se leyeron, a las que contestaron
        static string ErroresDe(string familia, string linea, Dictionary<string, Intercambio> ya, string chasis)
        {
            var s = new StringBuilder(); var otra = new StringBuilder();      // las que contestaron por 3 y 11, al final
            foreach (var p in PlanCopia.Para(familia, linea, ya, chasis)) if (!p.Norma && p.AQuien.Length > 0) foreach (var q in new[] { "1800FF00", "17FF00", "1902FF" }) { Intercambio x; if (p.Pedidos.Contains(q) && ya.TryGetValue(p.Contesta + "|" + q, out x) && x.Caso == Caso.Contesto) (PlanCopia.EnLaSegunda(p, ya) ? otra : s).Append("a ").Append(p.AQuien).Append("\n? ").Append(q).Append('\n'); }
            return s + (otra.Length > 0 ? "linea ford2\n" + otra : "");
        }

        // Lo que cambia con el motor en marcha, de lo que este motor da
        string EnMarcha()
        {
            var l = new List<string>(); foreach (int x in new[] { 0x0C, 0x05, 0x03, 0x04, 0x0B, 0x0E, 0x0F, 0x10, 0x11, 0x06, 0x07, 0x14, 0x34, 0x2F, 0x42 }) if (x == 0x0C || Obd.Soporta(x)) l.Add("01" + x.ToString("X2")); return string.Join(" ", l.ToArray());
        }
        static string Momentos(CopiaAuto c, Cinta va) { string m = c.Momentos; if (va != null) foreach (var x in va.Todo) if (x.Seg > 0) m = AutosCopiados.SumarMomento(m, x.Motor); return m; }

        // ¿Los errores guardados son los mismos al empezar y al terminar? Si copiar dejara alguno, se tiene que ver
        public static string AntesYDespues(Cinta g)
        {
            var p = new Dictionary<string, Intercambio>(); var u = new Dictionary<string, Intercambio>(); if (g == null) return "";
            foreach (var x in g.Todo) if (x.Caso == Caso.Contesto && (x.Pedido == "03" || x.Pedido == "07" || x.Pedido == "1800FF00" || x.Pedido == "17FF00" || x.Pedido == "1902FF")) { if (!p.ContainsKey(x.Clave)) p[x.Clave] = x; u[x.Clave] = x; }
            var cambio = new List<string>(); int veces = 0; foreach (var k in p) { if (u[k.Key] == k.Value) continue; veces++; if (Codigos(k.Value) != Codigos(u[k.Key])) { string n = AutosCopiados.NombreDe(k.Value.Contesta); if (!cambio.Contains(n)) cambio.Add(n); } }
            if (veces == 0) return ""; return cambio.Count == 0 ? "Las fallas guardadas son las mismas antes y después de copiar." : "Las fallas guardadas cambiaron mientras se copiaba, en: " + string.Join(", ", cambio.ToArray()) + ".";
        }
        // Solo qué errores son. El número que dice cómo está cada uno puede cambiar solo
        static string Codigos(Intercambio x)
        {
            var l = new List<string>(); byte[] d = x.Datos; string q = x.Pedido; int desde = q.Length == 2 ? (x.Linea == "K" || x.Linea == "J1850" ? 1 : 2) : q == "1902FF" ? 3 : 2, paso = q.Length == 2 ? 2 : q == "1902FF" ? 4 : 3, usa = q == "1902FF" ? 3 : 2;
            for (int i = desde; i + usa <= d.Length; i += paso) { string h = BitConverter.ToString(d, i, usa); if (h.Trim('0', '-').Length > 0 && !l.Contains(h)) l.Add(h); }
            l.Sort(StringComparer.Ordinal); return string.Join(" ", l.ToArray());
        }

        // Los datos en común con «Aprender con Claude»
        CorredorPuente NuevoCorredor(EstadoPuente st, Revision rv)
        {
            var c = new CorredorPuente(Obd) { Estado = st }; PrepararCorredor(c, rv); return c;
        }
        void PrepararCorredor(CorredorPuente c, Revision rv)
        {
            c.Rv = rv; c.Anota = Registrador.Nota; c.Familia = FamiliaDelAuto; c.Escucha = Escucha; c.Resumen = rv == null ? "" : ResumenDe(rv, Completa, Escucha, Aprendido); c.Vins.Clear();
            double kmT; if (rv != null && double.TryParse(rv.KmTablero.Replace(".", "").Replace(",", "").Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out kmT) && kmT >= 1000) c.Km = kmT;      // si los anotó, se buscan solos
            if (rv != null) { c.Vins.Add(rv.Vin); foreach (var m in rv.Modulos) c.Vins.Add(m.Vin); }
            if (Obd.VinLeido.Length == 17) c.Vins.Add(Obd.VinLeido);
            c.Vins.RemoveAll(delegate(string v) { return v == null || v.Length != 17 || v.EndsWith("0000000", StringComparison.Ordinal); }); foreach (var v in c.Vins) Registrador.Conocer(v);
        }
    }
}

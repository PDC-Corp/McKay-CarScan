// MCKAY CARSCAN - Arranque: cuántas veces arrancó el motor en su vida y cómo aguanta la batería al darle arranque
// Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE).
// Regla de oro: el contador lo da el auto y la tensión la mide el adaptador. Si algo no llegó, se dice; nunca se completa.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;

namespace McKayCarScan
{
    // --- Contador de arranques (norma OBD-II: datos 08 y 0B del pedido de información del auto) -----------------
    public class JuicioArranques
    {
        public string Estado = "";         // leido · noinforma · cero · dudoso · fallo · nosegrabo · "" (todavía no se leyó)
        public double Veces = double.NaN;
        public double KmPor = double.NaN;  // km por cada arranque. NaN: no se sabe cuántos km tiene
        public string Zona = "";           // pocos · justo · comun · muchos
        public string Nivel = "info", Titulo = "", Detalle = "", Certeza = "sindato", Porque = "";
    }

    public static class Arranques
    {
        static readonly CultureInfo ci = new CultureInfo("es-AR");
        // No salen de ninguna norma: son un criterio nuestro, a propósito muy amplio, para no acusar a nadie de más
        public const double Pocos = 2, Justo = 3, Muchos = 60;
        public const double Minimo = 500;      // con menos arranques la cuenta no dice nada

        // Lo que contestó una computadora: 49 08 <cuántos datos> <veces que pudo chequear> <arranques> ... De a dos bytes.
        // En los protocolos viejos no viene el «cuántos datos» y los mensajes ya llegan unidos. -1: no se entiende
        public static int DeRespuesta(byte[] d, bool can)
        {
            if (d == null || d.Length < 3 || d[0] != 0x49 || (d[1] != 0x08 && d[1] != 0x0B)) return -1;
            int desde = can ? 3 : 2;
            if (can) { if (d[2] < 4 || d[2] % 2 != 0 || d.Length < 3 + d[2] * 2) return -1; }
            else if (d.Length < 2 + 32 || (d.Length - 2) % 4 != 0) return -1;      // le falta un mensaje: los datos quedarían corridos
            return d[desde + 2] * 256 + d[desde + 3];
        }

        public static JuicioArranques Juzgar(Revision rv)
        {
            var j = new JuicioArranques { Estado = rv.ArranquesComo, Veces = rv.Arranques };
            if (j.Estado != "leido")
            {
                j.Titulo = j.Estado == "noinforma" ? "Este auto no informa cuántas veces arrancó" : j.Estado == "cero" ? "Este auto no lleva bien la cuenta" : j.Estado == "nosegrabo" ? "Esta lectura no tiene ese dato" : j.Estado == "" ? "Todavía no se leyó" : "No llegó bien";
                j.Detalle = j.Estado == "noinforma" ? "Es común, sobre todo en autos de más de 10 años. No quiere decir nada malo." : j.Estado == "cero" ? "Tiene el contador, pero está en cero o lleno: no sirve para comparar." : j.Estado == "nosegrabo" ? "Cuando se grabó, la app todavía no lo preguntaba." : j.Estado == "" ? "" : "Cada vez que se preguntó contestó distinto, o la respuesta llegó cortada. Repetí la revisión.";
                return j;
            }
            string v = rv.Arranques.ToString("N0", ci), nota = " Este contador no debería borrarse junto con los errores, pero vuelve a cero si reprograman la computadora y, en algunos autos, al desconectar la batería.";
            j.Titulo = "El motor arrancó " + v + (rv.Arranques == 1 ? " vez" : " veces"); j.Certeza = "probable"; j.Porque = rv.ArranquesDe == "psa" ? "Lo contó la computadora del motor, en el idioma de la marca, y lo dijo dos veces igual." : "Lo contó la computadora del motor y lo dijo dos veces igual.";
            // Desde el último borrado arrancó más veces que en toda la vida: el contador volvió a empezar
            if (rv.ArranquesDesdeBorrado > rv.Arranques && rv.ArranquesDesdeBorrado <= 255) { j.Zona = "muchos"; j.Certeza = "dudoso"; j.Porque = "Los contadores del motor no coinciden entre sí."; j.Detalle = "Son menos que los que cuenta desde el último borrado de errores (" + rv.ArranquesDesdeBorrado.ToString("N0", ci) + "): ese contador volvió a empezar y no sirve para comparar con los km."; return j; }
            double km = rv.Km.Referencia;
            if (double.IsNaN(km) || km < 1) { j.Detalle = "Anotá los km del tablero para saber cuántos km hizo por arranque." + nota; return j; }
            j.KmPor = km / rv.Arranques;
            string por = "Con " + km.ToString("N0", ci) + " km, da " + (j.KmPor < 10 ? j.KmPor.ToString("N1", ci) : j.KmPor.ToString("N0", ci)) + " km por cada arranque. ";
            if (rv.Arranques < Minimo) { j.Zona = j.KmPor > Muchos ? "muchos" : "comun"; j.Detalle = por + (km > 20000 ? "Son muy pocos arranques para esos km: ese contador volvió a empezar, o le cambiaron la computadora." : "Todavía son pocos arranques para sacar una conclusión.") + nota; return j; }
            j.Zona = j.KmPor < Pocos ? "pocos" : j.KmPor < Justo ? "justo" : j.KmPor > Muchos ? "muchos" : "comun";
            if (j.Zona == "pocos") { j.Nivel = "atencion"; j.Detalle = por + "Es muy poco. Puede ser un auto que hizo solo viajes muy cortos, o que tenga más km que los que muestra: preguntalo."; }
            else if (j.Zona == "justo") j.Detalle = por + "Es poco, pero pasa en autos que hacen solo viajes cortos en la ciudad.";
            else if (j.Zona == "muchos") j.Detalle = por + "Es mucho. Puede ser un auto de ruta, o que ese contador haya vuelto a empezar." + nota;
            else j.Detalle = por + "Es un número común: no llama la atención. No prueba que los km sean ciertos.";
            return j;
        }
    }

    // --- Prueba de la batería al arrancar ------------------------------------------------------------------------
    public class PruebaBateria
    {
        public DateTime Fecha = DateTime.Now;
        public bool EsVirtual;
        public List<double[]> Puntos = new List<double[]>();     // segundos, volts
        public double Reposo = double.NaN;      // antes de arrancar, con el contacto puesto
        public double Minima = double.NaN;      // lo más bajo que se llegó a ver
        public double Sostenida = double.NaN;   // lo que mantuvo mientras el burro giraba
        public double Despues = double.NaN;     // al final, ya en marcha
        public int LecturasAbajo;               // cuántas veces se midió mientras arrancaba
        public double Desde = double.NaN, Hasta = double.NaN;      // en qué segundo empezó y terminó la caída
        public bool SeVio;                      // se vio la caída del arranque
        public bool EnMarcha;                   // al final el motor quedó andando
        public bool SeApago;                    // el adaptador se reinició o dejó de contestar justo ahí
        public bool SeCorto;                    // además se perdió la conexión: hay que volver a conectar
        public string Nivel = "info", Titulo = "", Detalle = "", Certeza = "dudoso", Porque = "";
    }

    public static class Bateria
    {
        static readonly CultureInfo ci = new CultureInfo("es-AR");
        // 9,6 V es el límite de la prueba de carga de los talleres; con menos de 10 V algunas computadoras ya no prenden la inyección
        public const double Baja = 9.6, Justa = 10.0;
        public const double Caida = 0.7;             // lo que tiene que bajar para decir que le dieron arranque (las luces o los calentadores del diésel bajan menos)
        const int Pocas = 3;

        static double Medio(List<double> l) { if (l.Count == 0) return double.NaN; var o = new List<double>(l); o.Sort(); return o.Count % 2 == 1 ? o[o.Count / 2] : (o[o.Count / 2 - 1] + o[o.Count / 2]) / 2; }
        static string V(double v) { return v.ToString("N1", ci) + " V"; }

        // Una respuesta de ATRV: "12.4V". Lo que no puede ser la tensión de un auto no se usa
        public static double DeTexto(string t)
        {
            double v;
            if (!double.TryParse((t ?? "").Replace("V", "").Replace("v", "").Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out v)) return double.NaN;
            return v >= 4 && v <= 17 ? v : double.NaN;
        }

        // ¿Ya se recuperó de la caída? Lo usa la lectura para saber cuándo terminar
        public static int Terminada(List<double[]> p, double reposo)      // el lugar donde terminó de arrancar, o -1
        {
            bool bajo = false; int seguidas = 0;
            for (int i = 0; i < p.Count; i++)
            {
                if (p[i][1] <= reposo - Caida) { bajo = true; seguidas = 0; }
                else if (bajo && p[i][1] > reposo - 0.3) { if (++seguidas >= 2) return i - 1; }
                else seguidas = 0;
            }
            return -1;
        }

        public static void Juzgar(PruebaBateria p)
        {
            int fin = Terminada(p.Puntos, p.Reposo), ini = -1;
            var abajo = new List<double>(); var despues = new List<double>();
            for (int i = 0; i < p.Puntos.Count; i++)
            {
                double t = p.Puntos[i][0], v = p.Puntos[i][1];
                bool cae = v <= p.Reposo - Caida;
                if (cae && ini < 0) { ini = i; p.Desde = t; }
                if (cae && (fin < 0 || i < fin)) { abajo.Add(v); p.Hasta = t; }
            }
            p.LecturasAbajo = abajo.Count; p.SeVio = abajo.Count > 0;
            if (p.SeVio) { p.Minima = abajo[0]; foreach (double v in abajo) p.Minima = Math.Min(p.Minima, v); p.Sostenida = Medio(abajo); }
            double ultimo = p.Puntos.Count > 0 ? p.Puntos[p.Puntos.Count - 1][0] : 0;
            foreach (var x in p.Puntos) if (x[0] > ultimo - 1.5 && (ini < 0 || x[0] > p.Hasta + 1)) despues.Add(x[1]);
            p.Despues = fin >= 0 || !p.SeVio ? Medio(despues) : double.NaN;
            if (p.Despues >= p.Reposo + 0.6) p.EnMarcha = true;

            bool descargada = p.Reposo < 12.0;
            string carga = p.EnMarcha && !double.IsNaN(p.Despues) ? p.Despues >= Limites.CargaJusta && p.Despues <= Limites.CargaAlta ? " Ya en marcha quedó cargando a " + V(p.Despues) + ", bien." : " Ya en marcha marcó " + V(p.Despues) + ": mirá la carga en la revisión, con el motor un rato en marcha." : "";
            string vacia = descargada ? " Antes de arrancar ya estaba baja (" + V(p.Reposo) + "): puede estar descargada y no gastada. Cargala o andá un rato y repetila." : "";
            if (p.SeApago)
            {
                Poner(p, "atencion", "El adaptador se apagó justo al arrancar", "O la tensión cayó mucho, o el adaptador hizo mal contacto. Repetila: si vuelve a pasar, que prueben la batería y los cables." + (p.SeCorto ? " Hay que volver a conectar el adaptador." : ""), "dudoso", "No se llegó a medir: se sabe solo que el adaptador se quedó sin corriente.");
                return;
            }
            if (!p.SeVio)
            {
                if (p.EnMarcha) Poner(p, "info", "Arrancó, pero no se llegó a ver la caída", "Fue demasiado rápido para este adaptador, o el motor ya estaba caliente y arrancó enseguida. Repetila con el motor frío." + carga, "sindato", "Faltan las mediciones del momento justo.");
                else Poner(p, "info", "No se vio ningún arranque", "La tensión no se movió de " + V(p.Reposo) + ". Empezá de nuevo y dale arranque recién cuando la app te avise.", "sindato", "No se midió ningún arranque.");
                return;
            }
            string medida = "Bajó de " + V(p.Reposo) + " a " + V(p.Sostenida) + " mientras arrancaba" + (p.Minima < p.Sostenida - 0.15 ? " (lo más bajo, " + V(p.Minima) + ")" : "") + ".";
            string pocas = " El golpe del primer instante dura muy poco y el adaptador puede no verlo.";
            if (p.LecturasAbajo < Pocas) { Poner(p, "info", "Se midió muy poco para asegurar algo", medida + " Se alcanzó a medir solo " + (p.LecturasAbajo == 1 ? "una vez" : p.LecturasAbajo + " veces") + ". Repetila con el motor frío." + carga, "sindato", "Hacen falta por lo menos " + Pocas + " mediciones mientras arranca."); return; }
            string porque = "Se midió " + p.LecturasAbajo + " veces mientras arrancaba. El adaptador puede errarle unas décimas: no reemplaza al probador de un taller.";
            if (p.Sostenida < Baja) Poner(p, "atencion", descargada ? "La tensión cayó mucho, pero la batería ya estaba baja" : "La batería cae mucho al arrancar (" + V(p.Sostenida) + ")", medida + " Lo normal es que se quede arriba de 9,6 V." + (descargada ? vacia : " Puede estar gastada, o ser los cables o el burro de arranque. Con mucho frío baja más. Que la prueben antes de comprar.") + carga, descargada ? "dudoso" : "probable", porque);
            else if (p.Sostenida < Justa) Poner(p, "atencion", "La batería aguantó justo (" + V(p.Sostenida) + ")", medida + " Está cerca del límite de 9,6 V." + (descargada ? vacia : " Puede quedarle poca vida: preguntá qué antigüedad tiene.") + carga, "dudoso", porque);
            else Poner(p, "ok", "La batería aguantó bien al arrancar (" + V(p.Sostenida) + ")", medida + " Quedó arriba del límite de 9,6 V." + (descargada ? " Igual estaba algo baja antes de arrancar (" + V(p.Reposo) + ")." : "") + pocas + carga, "probable", porque);
            if (!p.EnMarcha) p.Detalle += " El motor no quedó en marcha.";
        }

        static void Poner(PruebaBateria p, string nivel, string titulo, string detalle, string certeza, string porque) { p.Nivel = nivel; p.Titulo = titulo; p.Detalle = detalle; p.Certeza = certeza; p.Porque = porque; }
    }

    public partial class Obd
    {
        // Solo con un auto virtual: para que haga de cuenta que le dan arranque
        AutoVirtual Virtual { get { var r = elm.Canal as CanalRegistrado; var v = (r != null ? r.Dentro : elm.Canal) as CanalVirtual; return v == null ? null : v.Auto; } }

        // Pide el contador dos veces: si no sale igual, una tercera desempata
        void LeerArranques(Revision rv)
        {
            string pedido = "";
            var mapa = LeerCrudo("0900", 0x49, 0x00);
            if (mapa == null && !NoSeGrabo("0900")) mapa = LeerCrudo("0900", 0x49, 0x00);      // un «no tengo» suelto puede ser un tropiezo de la conexión
            if (mapa != null && mapa.Length >= 2)
            {
                if (elm.EsCan == false && mapa.Length == 5) mapa = Elm.Sub(mapa, 1, 4);      // en los viejos viene antes el número de mensaje
                bool b08 = (mapa[0] & 0x01) != 0, b0B = (mapa[1] & 0x20) != 0;
                if (!b08 && !b0B) { rv.ArranquesComo = "noinforma"; return; }
                pedido = b08 && b0B ? (rv.Combustible.StartsWith("Diésel", StringComparison.Ordinal) ? "090B" : "0908") : b08 ? "0908" : "090B";
            }
            else if (NoSeGrabo("0900")) { rv.ArranquesComo = "nosegrabo"; return; }
            else if (elm.UltimaLectura == Lectura.Nada) { rv.ArranquesComo = "noinforma"; return; }
            else { rv.ArranquesComo = "fallo"; return; }

            var vistos = new List<int>(); int nadas = 0;
            for (int i = 0; i < 3; i++)
            {
                int n = LeerContadorArranques(pedido);
                if (n < 0) { if (elm.UltimaLectura == Lectura.Nada && ++nadas == 2) { rv.ArranquesComo = "noinforma"; return; } continue; }
                if (vistos.Exists(delegate(int x) { return Math.Abs(x - n) <= 1; }))
                {
                    if (n == 0 || n == 65535) { rv.ArranquesComo = "cero"; return; }
                    rv.Arranques = n; rv.ArranquesComo = "leido"; return;
                }
                vistos.Add(n);
            }
            rv.ArranquesComo = vistos.Count > 1 ? "dudoso" : "fallo";
        }

        int LeerContadorArranques(string pedido)
        {
            var ms = elm.Pedir(pedido, 3000);
            if (elm.UltimaDanada) return -1;
            foreach (var m in ms) if (Modulo(m.Ecu) == "Motor") return Arranques.DeRespuesta(m.Datos, elm.EsCan);
            return -1;       // lo de la caja u otra computadora no es del motor
        }

        // Mide la tensión seguido mientras la persona le da arranque. No le pide nada al auto: la mide el adaptador
        public PruebaBateria ProbarBateria(Action<string, int> avisar, Func<bool> cancelada, Action<PruebaBateria> alMedir)
        {
            if (EsRegistro) throw new Exception("Esta prueba se hace con el auto enchufado: una lectura guardada no la tiene.");
            AsegurarAdaptador();
            var p = new PruebaBateria { EsVirtual = EsVirtual };
            if (Virtual != null) Virtual.EmpezarArranque();
            avisar("Mirando que el motor esté apagado...", 5);
            var rpm = Soporta(0x0C) ? LeerPidMotor(0x0C) : null;
            if (rpm != null && rpm.Valor > 300) throw new Exception("El motor está en marcha. Apagalo, dejá el contacto puesto y empezá de nuevo.");
            avisar("Midiendo la batería antes de arrancar...", 10);
            int reinicios = elm.Reinicios;
            var reposo = new List<double>();
            for (int i = 0; i < 14 && reposo.Count < 8; i++) { double v = Bateria.DeTexto(elm.ComandoTexto("ATRV", 800)); if (!double.IsNaN(v)) reposo.Add(v); Thread.Sleep(25); }
            if (reposo.Count < 4) throw new Exception("Este adaptador no da la tensión de la batería: no se puede hacer la prueba.");
            reposo.Sort(); p.Reposo = reposo[reposo.Count / 2];
            if (p.Reposo > 13.2 && Virtual == null) throw new Exception("Hay " + p.Reposo.ToString("N1", new CultureInfo("es-AR")) + " V: el motor parece estar en marcha. Apagalo, dejá el contacto puesto y empezá de nuevo.");

            var reloj = System.Diagnostics.Stopwatch.StartNew();
            double fin = double.NaN;
            try
            {
                while (!cancelada())
                {
                    double t = reloj.Elapsed.TotalSeconds, v = Bateria.DeTexto(elm.ComandoTexto("ATRV", 800));
                    if (elm.Reinicios > reinicios) { p.SeApago = true; break; }
                    if (!double.IsNaN(v)) { lock (p.Puntos) p.Puntos.Add(new[] { t, v }); if (alMedir != null) alMedir(p); }
                    bool bajo = !double.IsNaN(v) && v <= p.Reposo - Bateria.Caida;
                    if (double.IsNaN(fin) && (Bateria.Terminada(p.Puntos, p.Reposo) >= 0 || v >= p.Reposo + 0.8)) fin = t + 4;      // ya arrancó: se mira un poco más cómo carga
                    if (double.IsNaN(fin)) avisar(bajo ? "Arrancando..." : "¡Ahora! Dale arranque y dejalo en marcha.", bajo ? 60 : 30);
                    else avisar("Arrancó. Mirando cómo carga...", 80);
                    if (t > fin || (double.IsNaN(fin) && t > 45)) break;
                    Thread.Sleep(15);
                }
            }
            catch (AdaptadorMudo) { p.SeApago = true; p.SeCorto = true; }
            if (cancelada()) return null;
            if (!p.SeApago)
            {
                try { var r = Soporta(0x0C) ? LeerPidMotor(0x0C) : null; p.EnMarcha = r != null && r.Valor > 300; }
                catch (AdaptadorMudo) { p.SeCorto = true; }
            }
            Bateria.Juzgar(p);
            return p;
        }
    }

    public partial class Sesion
    {
        public PruebaBateria Bateria;            // la última de este auto
        public PruebaBateria BateriaMidiendo;    // la que se está haciendo, para dibujarla mientras tanto

        public Tarea ProbarBateria()
        {
            return Tarea.Iniciar(delegate(Tarea t)
            {
                ExigirAdaptador();
                Energia.NoSuspender();
                lock (this)
                {
                    BateriaMidiendo = null;
                    try
                    {
                        var p = Obd.ProbarBateria(delegate(string s, int n) { t.Avisar(s, n); }, delegate { return t.Cancelada; }, delegate(PruebaBateria x) { BateriaMidiendo = x; });
                        if (p == null) return null;
                        Bateria = p;
                        Registrador.Nota("Batería al arrancar: " + p.Titulo + " · " + p.Detalle);
                        if (Ultima != null)
                        {
                            Ultima.Bateria = p; if (!Ultima.Pruebas.Contains("batería al arrancar")) Ultima.Pruebas.Add("batería al arrancar");
                            Evaluador.Evaluar(Ultima);
                            try { UltimoInforme = Historial.Actualizar(Ultima, UltimoInforme); GuardarLectura(Ultima); } catch { }
                        }
                        CopiarRegistro();
                        return p;
                    }
                    finally { BateriaMidiendo = null; }
                }
            });
        }
    }
}

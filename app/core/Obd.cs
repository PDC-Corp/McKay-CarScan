// MCKAY CARSCAN - Obd: conectar con el auto, leer todo y armar la revisión de auto usado
// Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE).

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;

namespace McKayCarScan
{
    public class CodigoLeido
    {
        public string Codigo;
        public string Tipo;      // "Guardado", "Pendiente", "Permanente" o DeLaMarca
        // De la lista propia del motor, en el idioma de la marca. En un C3 la lista de la norma estaba vacía y en esta había una
        public const string DeLaMarca = "Guardado en la lista de la marca";
        public string Ecu;
        public string Modulo;    // "Motor", "Caja", ...
        public InfoCodigo Info;  // título en español, gravedad, explicación
        public ErrorModulo E;    // lo que el motor dice de esa falla en su propia lista: cómo está y con cuántos km apareció. null: no lo dijo
        // Cómo se cuenta: de la lista propia, lo que dice el motor; de la común, cuál es y, si se sabe, con cuántos km
        public string Como { get { return E == null ? Tipo : Tipo == DeLaMarca ? E.Cuando : Tipo + (E.Detalle.Length > 0 ? " " + E.Detalle : ""); } }
    }

    public class FotoFalla
    {
        public string CodigoQueLaProvoco;
        public List<ValorPid> Valores = new List<ValorPid>();
    }

    public class Hallazgo
    {
        public string Nivel;      // "ok", "atencion", "problema", "info"
        public string Titulo;
        public string Detalle;
        public string Certeza = "seguro";   // seguro / probable / dudoso / sindato
        public string Porque = "";          // por qué se dice eso
        public string Ficha = "";           // de dónde sale (ver Fuentes.cs)
        public string CertezaTexto { get { return Certezas.Texto(Certeza); } }
    }

    public class Revision
    {
        public DateTime Fecha = DateTime.Now;
        public string Patente = "";
        public string KmTablero = "";
        public string Notas = "";
        public string Arreglo = "", ArregloKm = "";      // un arreglo grande, anotado por la persona: qué le hicieron y a qué km
        public string MotorNumero = "";                  // el número de motor, anotado de la cédula. Si el auto lo da, está en SerieMotor
        public double KmArreglo { get { return Arreglo.Trim().Length == 0 && ArregloKm.Trim().Length == 0 ? double.NaN : Kilometros.Anotados(ArregloKm); } }
        // «Arreglo que anotaste: motor hecho, a los 150.000 km.»
        public string ArregloTexto { get { string q = Arreglo.Trim(); double k = KmArreglo; if (q.Length == 0 && double.IsNaN(k)) return ""; return "Arreglo que anotaste" + (q.Length > 0 ? ": " + q.TrimEnd('.') : "") + (double.IsNaN(k) ? "" : ", a los " + k.ToString("N0", new CultureInfo("es-AR")) + " km"); } }
        public ResumenVivo EnVivo;                       // lo último que se vio en «Datos en vivo», resumido
        public string Usa = "";          // lo dice la persona: Nafta, Nafta y GNC o Diésel
        public bool DeBiblioteca;        // se volvió a abrir desde el Historial: no se guarda de nuevo
        public readonly List<string> Pruebas = new List<string>();      // qué más se le hizo: batería al arrancar
        public string MotorAlLeer
        {
            get
            {
                double rpm = double.NaN, t = double.NaN; foreach (var v in Instantaneos) { if (v.Pid == 0x0C) rpm = v.Valor; else if (v.Pid == 0x05) t = v.Valor; }
                string a = double.IsNaN(rpm) ? "no se sabe si estaba en marcha" : rpm > 300 ? "en marcha" : "apagado";
                return a + (double.IsNaN(t) ? "" : ", " + (t < 70 ? "frío" : "caliente") + " (" + t.ToString("0", CultureInfo.InvariantCulture) + " °C)");
            }
        }
        // Con el motor en marcha y caliente es cuando se puede medir todo
        public bool EnMarcha { get { foreach (var v in Instantaneos) if (v.Pid == 0x0C) return v.Valor > 300; return false; } }
        public string Adaptador = "";
        public string Protocolo = "";
        public string Vin = "";
        public string Marca = "";
        public string AnioModelo = "";
        public string Norma = "";
        public string Combustible = "";
        public List<string> Sondas;                              // qué sondas lambda dice que tiene: "s11" = fila 1, sonda 1. null: no lo dijo
        public List<string> Calibraciones = new List<string>();
        public List<string> Computadoras = new List<string>();   // "7E8 Motor", "7E9 Caja"
        public double TensionBateria = double.NaN;
        public double MezclaB1 = double.NaN, MezclaB2 = double.NaN;   // corrección promedio. NaN: no se podía juzgar
        // Lo que este auto no dio y hay que mirar de otra forma. El airbag se lee aparte: si todavía no se leyó, se dice eso
        public List<string> SinRevisar
        {
            get
            {
                var l = new List<string>();
                if (!Kms.Exists(delegate(KmLeido k) { return !k.Descartado && !k.Dudoso; })) l.Add("km");
                if (!Modulos.Exists(delegate(ModuloLeido m) { return m.Tipo == "frenos" && m.Estado == "ok"; })) l.Add("frenos");
                if (AirbagNoLlega || (Airbag != null && Airbag.Estado != "ok")) l.Add("airbag");
                return l;
            }
        }
        // En este auto no se le puede preguntar: no tiene sentido mandar a leerlo aparte
        public bool AirbagNoLlega { get { return Airbag == null && ModulosNota.Length > 0; } }
        public string SinRevisarTexto
        {
            get
            {
                var l = SinRevisar; int n = l.Count;
                string t = n == 0 ? "" : "No se pudo revisar: " + (n == 1 ? l[0] : string.Join(", ", l.GetRange(0, n - 1).ToArray()) + " y " + l[n - 1]) + ".";
                return Airbag != null || AirbagNoLlega ? t : (t.Length > 0 ? t + " " : "") + (EsRegistro ? "Falta el airbag: esa vez no se le preguntó." : "Falta el airbag: se lee con el motor apagado.");
            }
        }
        public int Juntadas;                                            // con cuántas lecturas más de este auto se completó, al abrirla del Historial
        public int MedidasMezcla;                                       // cuántas veces, si se midió en la charla con Claude
        public int MedidasCarga;                                        // cuántas veces se midió la tensión con el motor en marcha
        public bool CajaManual;                                         // lo dijo el motor (Peugeot y Citroën, 21 A0): no tiene computadora de caja
        public bool EsCargaSegura { get { return MedidasCarga >= 5; } }  // con una sola medida baja no se dice nada: hay alternadores que bajan a propósito (un C3 pide entre 12,8 y 14,8 V)
        public double CorrienteSeg = double.NaN; public DateTime CorrienteEn = DateTime.MinValue;      // el reloj de la carrocería: cuántos segundos llevaba, y cuándo se lo oyó
        public DateTime Corriente { get { return double.IsNaN(CorrienteSeg) ? DateTime.MinValue : (CorrienteEn == DateTime.MinValue ? Fecha : CorrienteEn).AddSeconds(-CorrienteSeg); } }
        // Se midió con el motor en marcha y se leyó todo lo que la app sabe leer en ese auto. Si no, el resultado lo dice
        public bool Completo { get { return EnMarcha && SinRevisar.Count == 0 && !FaltaApagado && FaltaLeer.Count == 0 && !ModulosFallo && (Airbag != null || AirbagNoLlega); } }
        public double MezclaFria = double.NaN;                         // la corrección aprendida, si el motor estaba frío: orienta, no alcanza para juzgar
        public bool MezclaRara;                                         // dio un número que no puede ser
        public string MezclaPorque = "";                                // por qué no se pudo
        public EstadoMonitores Monitores;
        public List<CodigoLeido> Codigos = new List<CodigoLeido>();
        public FotoFalla Foto;
        public double KmDesdeBorrado = double.NaN;
        public bool BorradoDudoso;           // lo único que se ve son pruebas del motor sin terminar: puede ser un borrado o una batería desconectada
        public bool PuedeBorrado { get { return BorradoHace.Length > 0 || BorradoDudoso; } }      // en los dos casos, que no haya fallas no va en verde
        public string BorradoTexto { get { return BorradoHace.Length > 0 ? "Pero las borraron " + BorradoHace : BorradoDudoso ? "Puede que las hayan borrado hace poco" : ""; } }
        public string BorradoHace = "";      // «hace 14 km»: si las borraron hace poco, que no haya fallas ni luz no quiere decir que esté bien. Lo llena Evaluar
        public double KmConLuz = double.NaN;
        public double ArranquesDesdeBorrado = double.NaN;
        public double MinutosDesdeBorrado = double.NaN;
        public double MinutosConLuz = double.NaN;
        public double Odometro = double.NaN;
        public double Arranques = double.NaN;                    // cuántas veces arrancó el motor en su vida
        public string ArranquesDe = "";                          // «psa»: lo dio en el idioma de la marca. Vacío: por la norma
        public string ArranquesComo = "";                        // leido / noinforma / cero / dudoso / fallo / nosegrabo
        public JuicioArranques JuicioArranques = new JuicioArranques();
        public PruebaBateria Bateria;                            // solo si se hizo la prueba al arrancar
        public List<Preguntada> Preguntadas = new List<Preguntada>();      // a quién se le preguntó y qué pasó (ver LasDemas.cs)
        public List<string> FallasNuevas = new List<string>();             // las que el motor anotó mientras se les preguntaba a las demás
        public string CodigoMotor = "", SerieMotor = "";                   // las letras del motor (Volkswagen) · su número de serie, en los que lo dan por la norma
        public double CuentaService = double.NaN;                // a probar: km que faltan para el service, o negativos si se pasó
        public double TensionApagado = double.NaN;               // la batería sola, antes de arrancar
        public DateTime SumoMotor = DateTime.MinValue;           // cuándo se le sumó lo que se mide con el motor prendido
        internal Revision MemberwiseCopia() { return (Revision)MemberwiseClone(); }
        // Si al sumar lo del motor prendido algo se cortó, queda lo de antes
        internal void VolverA(Revision o) { Instantaneos = o.Instantaneos; MezclaB1 = o.MezclaB1; MezclaB2 = o.MezclaB2; MezclaFria = o.MezclaFria; MezclaRara = o.MezclaRara; MezclaPorque = o.MezclaPorque; TensionBateria = o.TensionBateria; TensionApagado = o.TensionApagado; Monitores = o.Monitores; Codigos = o.Codigos; }
        public List<ValorPid> Instantaneos = new List<ValorPid>();
        public List<Hallazgo> Hallazgos = new List<Hallazgo>();
        public string Resultado = "ok";   // ok / atencion / problema
        public string ResultadoTexto = "";
        public List<string> NoSoportado = new List<string>();
        public List<Prueba06> Modo06 = new List<Prueba06>();
        public DateTime MotorProgramado = DateTime.MinValue;      // cuándo le cargaron el programa por última vez, según la computadora del motor. MinValue: no lo dijo
        public bool EsVirtual;
        public List<string> FaltaLeer = new List<string>();   // lo que no se pudo saber de los errores: con algo acá nunca da verde
        public bool RegistroIncompleto;
        public CalidadLectura Lectura = new CalidadLectura();   // qué tan confiable fue la lectura
        public bool EsSimulado;
        public bool EsRegistro;   // se leyó de una lectura guardada, no del auto enchufado
        public string AnioCopia = ""; public bool EsCopia; public int SinCopiar;      // es un auto virtual de los copiados · cuántas cosas se le pidieron que al copiarlo no se habían preguntado
        public string AvisoAdaptador = "";
        public AutoReconocido Auto = new AutoReconocido();
        // Las demás computadoras del auto y los km que guarda cada una
        public string MarcaAuto { get { return ModulosDb.MarcaPara(Auto, Marca); } }      // con la que se le habla: manda la del chasis
        public string FamiliaPreguntada = "";                     // con qué marca se les preguntó: si después se supo que es otra, hay que volver a preguntar
        public string Familia = "";                               // "vw", "ford"... "" = no sabemos cómo preguntarle
        // Con qué se busca el significado de una falla propia: la marca y, en Peugeot, Citroën y DS, también la computadora que la dio (ver CodigosPsa.cs)
        public string FamiliaDe(string tipo)
        {
            if (Familia != "psa") return Familia; PiezaPsa p = tipo == "motor" && MotorPropio != null ? MotorPropio.Pieza : null;
            if (p == null) { var m = Modulos.Find(delegate(ModuloLeido x) { return x.Tipo == tipo; }); if (m != null) p = m.Pieza; } return CodigosPsa.Familia(tipo, p);
        }
        public bool VinDudoso;
        public bool VinEscrito;                                   // lo escribió la persona, de la cédula: el auto no lo dio
        public string Imagen = "";                                // la imagen que le tocó, para el historial
        public List<ModuloLeido> Modulos = new List<ModuloLeido>();
        public ModuloLeido MotorPropio;                           // el motor, en el idioma de la marca (Peugeot, Citroën y los Fiat de línea vieja). null: no se le pudo preguntar así
        public string MotorDicho = "";                                   // qué motor es lo dijo la persona, charlando con Claude
        public bool FaltaMotorPropio;                             // se le puede preguntar, pero con el motor apagado
        public string VinOtro = "";                               // el que dio el auto, si no es el que escribió la persona
        public string VinDe = "";                                 // de dónde salió el chasis, si no lo dio el motor: «lo que se pasan las computadoras», «los frenos»...
        public EscuchaLeida Red;                                  // lo que se oyó en unos segundos mientras se revisaba
        public List<PiezaPsa> PiezasPsa { get { var l = new List<PiezaPsa>(); if (MotorPropio != null) l.Add(MotorPropio.Pieza); foreach (var m in Modulos) l.Add(m.Pieza); l.RemoveAll(delegate(PiezaPsa p) { return p == null || p.Tipo == "caja"; }); return l; } }
        // Quedó algo que solo se lee con el motor apagado y el contacto puesto. En una lectura guardada ya no se puede
        public bool FaltaApagado { get { return !EsRegistro && (FaltaMotorPropio || ModulosPorque == Obd.ApagarloParaLeer || ModulosPorque == Obd.ApagarloParaBuscar || Modulos.Exists(delegate(ModuloLeido m) { return m.FaltoSaludo; })); } }
        public AlLlegar Llegada;                                  // cómo estaba el motor al enchufarlo, apagado. null: estaba en marcha o faltó un dato
        public Arrancada Arrancada;                               // lo que se grabó solo cuando lo arrancaron. null: no lo arrancaron
        public double AceiteQueda = double.NaN;                   // Ford y Chevrolet nuevos: cuánto le queda al aceite, en %, según el auto
        public double KmSinCorte = double.NaN;                    // Toyota, a probar: km desde que le desconectaron la batería. 65.535 es el tope: esos o más
        public MinutoMotor Minuto;                                // un minuto del motor quieto y regulando. null: no se grabó
        public bool IdiomaProbado;                                // ya se probó con otro idioma: no se ofrece de nuevo
        public string IdiomaNota = "";                            // qué pasó al probarlo
        public ModuloLeido Airbag;                                // solo si se tocó el botón
        public readonly List<ErrorModulo> FallasMotor = new List<ErrorModulo>();      // las que el motor guardó con sus km (Volkswagen, Renault y Ford)
        public string ModulosNota = "";                           // a quién no se llega en este auto, aunque lo demás se haya leído
        public string ModulosPorque = "";                         // por qué no se les preguntó
        // Cuando se leyó no se sabía qué auto era: que no haya km no quiere decir que no los informe
        public bool NoSeSabiaQueEra { get { return FamiliaPreguntada.Length == 0 && (ModulosPorque == Obd.NoSeSabeLaMarca || ModulosPorque == Obd.ConexionVieja) && (Auto.Marca.Length + Marca.Length == 0 || Familia.Length > 0); } }
        public readonly List<string> KmSinLeer = new List<string>();      // computadoras que tienen los km pero no llegaron bien
        public bool ModulosFallo;                                 // fue por un problema de la lectura, no por el auto
        public List<KmLeido> Kms = new List<KmLeido>();
        public CambiosDeKm CambiosKm;                             // null: este auto no lo cuenta, o no se sabe preguntarle
        public JuicioKm Km = new JuicioKm();
        public double HorasMotor = double.NaN, HorasRegulando = double.NaN;      // de toda su vida, según el motor. Regulando: en marcha y parado
        public FiltroParticulas Filtro;                           // cada cuánto se limpia solo. null: no lo dice
        public double KmAntes;                                    // la vez anterior que se vio este auto
        public DateTime KmAntesFecha;

        // Cada código una sola vez, con todos los lugares donde apareció
        public List<CodigoJunto> Juntos() { return Juntos(Codigos); }
        // Con los errores del motor recién releídos: lo de las otras computadoras sigue siendo lo de la revisión
        public List<CodigoJunto> Juntos(List<CodigoLeido> delMotor)
        {
            var l = new List<CodigoJunto>();
            foreach (var c in delMotor)
            {
                var j = CodigoJunto.Sumar(l, c.Codigo, c.Info, c.Modulo, c.Como, c.Tipo == "Permanente" ? 3 : c.Tipo == "Pendiente" ? 1 : c.E != null && c.E.Ahora ? 3 : 2, ""); if (c.E != null || c.Tipo != CodigoLeido.DeLaMarca) j.ConEstado = true;
                if (c.Tipo != CodigoLeido.DeLaMarca) j.DeLaNorma = true; j.Casos.Add(new KeyValuePair<string, ErrorModulo>(c.Modulo == "Caja" ? "caja" : "motor", c.E ?? new ErrorModulo { Codigo = c.Codigo, SinEstado = true }));
            }
            var todos = new List<ModuloLeido>(Modulos); if (Airbag != null) todos.Add(Airbag);
            foreach (var m in todos) foreach (var e in m.Errores) CodigoJunto.Sumar(l, e.Codigo, e.Info, m.Nombre, e.Cuando, e.Ahora ? 3 : e.Confirmado ? 2 : 1, TipoDeFalla.Texto(e.TipoFalla)).Casos.Add(new KeyValuePair<string, ErrorModulo>(m.Tipo, e));
            return l;
        }
    }

    public class CodigoJunto
    {
        public string Codigo = "";
        public InfoCodigo Info;
        public List<string> Donde = new List<string>();      // Motor, Frenos (ABS)...
        public List<string> Como = new List<string>();       // Guardado, Pendiente, Permanente, Está pasando ahora...
        public List<string> Clases = new List<string>();     // circuito cortado, sin señal...
        public bool SoloMarca { get { return !DeLaNorma && !ConEstado && Como.Count == 1 && Como[0] == CodigoLeido.DeLaMarca; } }
        public bool DeLaNorma, ConEstado;                    // está en la lista común del motor · el motor dijo cómo está
        public readonly List<KeyValuePair<string, ErrorModulo>> Casos = new List<KeyValuePair<string, ErrorModulo>>();      // en qué computadora, y qué dijo de ella
        public int Grupo { get { return Grupos.De(this); } }
        // Con cuántos km quedó guardada: la primera que lo diga, y la que más km tenga si son varias
        public ErrorModulo ConKm { get { ErrorModulo r = null; foreach (var c in Casos) if (!double.IsNaN(c.Value.Km) && (r == null || c.Value.Km > r.Km)) r = c.Value; return r; } }
        // Lo que va después de «quedó guardado»: si el auto no guardó los km, y si es de antes o de después del arreglo que se anotó
        public string MasTexto(double arreglo) { string a = Grupos.ConArreglo(ConKm, arreglo); return (SinKm ? " · el auto no guardó con cuántos km" : "") + (a.Length > 0 ? " · " + a : ""); }
        public bool SinKm { get { return ConKm == null && Casos.Exists(delegate(KeyValuePair<string, ErrorModulo> c) { return c.Value.SinKm; }); } }
        public int Fuerza;                                   // 3: está pasando o es permanente · 2: guardado · 1: pendiente
        public string Titulo { get { return Info == null ? "" : Info.Titulo + (Clases.Count > 0 ? " (" + string.Join(" / ", Clases.ToArray()) + ")" : ""); } }
        public string DondeTexto { get { return string.Join(", ", Donde.ToArray()); } }
        public string ComoTexto { get { return string.Join(", ", Como.ToArray()); } }

        public static CodigoJunto Sumar(List<CodigoJunto> l, string codigo, InfoCodigo info, string donde, string como, int fuerza, string clase)
        {
            var j = l.Find(delegate(CodigoJunto x) { return x.Codigo == codigo; });
            if (j == null) { j = new CodigoJunto { Codigo = codigo, Info = info ?? CodigosDb.Buscar(codigo) }; l.Add(j); }
            else if (info != null && info.Conocido && !j.Info.Conocido) j.Info = info;
            else if (info != null && info.Conocido && CodigosPsa.EsDe(info.Familia) && CodigosPsa.EsDe(j.Info.Familia) && !j.Donde.Contains(donde) && j.Info.Titulo.IndexOf(info.Titulo, StringComparison.Ordinal) < 0) j.Info = CodigosPsa.LosDos(j.Info, info, donde);
            if (!j.Donde.Contains(donde)) j.Donde.Add(donde);
            if (!j.Como.Contains(como)) j.Como.Add(como);
            if (clase.Length > 0 && !j.Clases.Contains(clase)) j.Clases.Add(clase);
            if (fuerza > j.Fuerza) j.Fuerza = fuerza; return j;
        }
    }

    public partial class Obd : IDisposable
    {
        readonly Elm elm;
        readonly HashSet<int> soportados = new HashSet<int>();
        public readonly Dictionary<string, string> NombreEcu = new Dictionary<string, string>();
        public bool Conectado;
        // Falso: se desenchufó el adaptador, aunque ya lo hayan vuelto a enchufar. Hay que conectar de nuevo
        public bool Enchufado { get { var r = elm.Canal as CanalRegistrado; var s = (r == null ? elm.Canal : r.Dentro) as CanalSerie; return s == null || s.Vivo; } }
        public const string NoContesta = "El adaptador está conectado, pero el auto no contesta. Revisá que el contacto esté puesto (o el motor en marcha) y que la ficha esté bien enchufada. Después tocá «Revisar el auto» de nuevo.";
        public const string Desenchufado = "El adaptador se desenchufó. Enchufalo de nuevo y tocá «Revisar el auto», en Inicio.";
        public string Voltaje = "";
        public bool PosibleClon;
        public string AvisoAdaptador = "";
        public string Chip = "";
        public bool EsVirtual { get { return elm.Canal.EsVirtual; } }
        public bool EsRegistro { get { return elm.Canal.EsRegistro; } }
        public bool EsSimulado { get { return elm.Canal.EsSimulado; } }
        public bool EsCopia { get { var c = elm.Canal as CanalRepetido; return c != null && c.EsCopia; } }
        // Una lectura guardada que no tiene ese pedido: no se sabe qué hubiera contestado el auto
        public bool NoSeGrabo(string pedido) { var c = elm.Canal as CanalRepetido; return c != null && !c.SeGrabo(pedido); }

        public Obd(ICanal canal) { elm = new Elm(canal); }
        public Elm Elm { get { return elm; } }
        public bool Soporta(int pid) { return soportados.Contains(pid); }
        public IEnumerable<int> Soportados { get { return soportados; } }

        // --- Conexión ---------------------------------------------------------------------
        // Si esto sale mal, la app entendería todo mal (inventaría errores): solo vale un número que exista
        int QueProtocolo(ref List<string> r)
        {
            for (int i = 0; i < 3; i++)
            {
                if (i > 0)
                {
                    // Por si el adaptador se reinició justo acá
                    foreach (var c in new[] { "ATE0", "ATL0", "ATS1", "ATH1", "ATAT1" }) elm.Comando(c, 800);
                    var otra = elm.Comando("0100", 9000);
                    if (Contesto(otra)) r = otra;
                }
                string d = elm.ComandoTexto("ATDPN", 800).Trim().ToUpperInvariant();
                if (d.Length == 2 && d[0] == 'A') d = d.Substring(1);
                if (d.Length == 1 && "123456789".IndexOf(d[0]) >= 0) return int.Parse(d, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            }
            // No lo dijo: por la forma de la respuesta se sabe si es CAN, y de cuál
            foreach (var l in r)
            {
                string s = l.Trim().ToUpperInvariant();
                if (System.Text.RegularExpressions.Regex.IsMatch(s, "^7E[89A-F] ?0?[0-9A-F] ?41 ?00")) return 6;
                if (System.Text.RegularExpressions.Regex.IsMatch(s, "^18 ?DA ?F1 ?[0-9A-F]{2} ?0[0-9A-F] ?41 ?00")) return 7;
            }
            return 0;
        }

        public void Conectar(Action<string, int> avisar)
        {
            if (avisar == null) avisar = delegate { };
            avisar("Abriendo el adaptador...", 5);
            elm.Canal.Abrir();
            avisar("Reiniciando el adaptador...", 10);
            elm.Comando("ATZ", 2500);
            Thread.Sleep(300);
            elm.Comando("ATE0", 800);
            elm.Configuracion = null;
            elm.Version = elm.ComandoTexto("ATI", 800);
            avisar("Revisando el adaptador...", 15);
            RevisarAdaptador();
            elm.EcoNormal = elm.VioEco;   // ya se le pidió que no repita: si lo sigue haciendo, es así siempre
            foreach (var c in new[] { "ATL0", "ATS1", "ATH1", "ATAT1", "ATSP0" }) elm.Comando(c, 800);
            Voltaje = elm.ComandoTexto("ATRV", 800);
            if (SoloAdaptador) return; SeBusco = true;
            avisar("Buscando cómo habla este auto (puede tardar hasta 15 segundos)...", 25);
            var desde = System.Diagnostics.Stopwatch.StartNew();
            List<string> r;
            // Con el contacto puesto, un 208 y un C3 contestaron en 0,14 s y un Palio en 5,2. Sin contacto, el adaptador se rinde a los 7: recién ahí se avisa, sin dejar de buscar
            bool buscando = EsperaContacto > 0;
            using (new Timer(delegate { if (buscando) { FaltaContacto = true; avisar(PoneContacto, 25); } }, null, AvisoContacto, Timeout.Infinite)) { r = elm.Comando("0100", 15000); buscando = false; }
            bool ok = Contesto(r);
            if (!ok)
            {
                // Plan B: algunos autos (sobre todo viejos o con adaptadores lentos) no se detectan solos.
                // Se prueba protocolo por protocolo, con la espera más larga que permite el ELM327.
                FaltaContacto = EsperaContacto > 0;
                int[] orden = { 6, 8, 7, 9, 5, 4, 3, 2, 1 };
                for (int i = 0; i < orden.Length && !ok; i++)
                {
                    int pr = orden[i];
                    avisar(FaltaContacto ? PoneContacto : string.Format("El auto no se detectó solo. Probando protocolo {0} de 9: {1}...", i + 1, Elm.NombreProtocolo(pr)), 26 + i * 2);
                    ok = Probar(pr, ref r);
                    if (!ok && FaltaContacto && i > 0 && pr != 5) ok = Probar(6, ref r);      // el que usan casi todos: si recién ponen el contacto, contesta acá
                }
                // Se olvidaron del contacto: se sigue buscando sola, y cuando lo ponen arranca. No se manda nada más que la pregunta de siempre
                while (!ok && desde.Elapsed.TotalSeconds < EsperaContacto)
                {
                    avisar(PoneContacto, 44); Corte.Esperar(1000);
                    elm.Comando("ATSP0", 800); elm.Comando("ATSTFF", 800); r = elm.Comando("0100", 15000); ok = Contesto(r);
                    if (!ok) ok = Probar(6, ref r) || Probar(5, ref r);
                }
                if (!ok) elm.Comando("ATSP0", 800);
                else { espera = "ATST96"; elm.Comando(espera, 800); }   // se deja una espera más larga que la normal: este auto contesta lento
            }
            FaltaContacto = false;
            if (!ok)
            {
                // No contestó en ninguna forma. Casi siempre falta el contacto: pasó en un Palio y en un C3, y conectaron a los pocos segundos. El último «NO DATA» no le dice nada a nadie
                throw new Exception(NoContesta);
            }
            elm.Protocolo = QueProtocolo(ref r);
            elm.ProtocoloTexto = Elm.NombreProtocolo(elm.Protocolo);
            avisar("Viendo qué datos ofrece el auto...", 45);
            LeerMapas(elm.ArmarMensajes(r, "0100"));
            elm.Configuracion = new List<string> { "ATE0", "ATL0", "ATS1", "ATH1", "ATAT1", "ATSP" + elm.Protocolo.ToString("X"), espera };
            Conectado = true;
            avisar("Conectado", 100);
        }

        // Si el auto no contesta, cuántos segundos se lo sigue buscando antes de decir que no. 0: no se espera
        public static int EsperaContacto = 0;      // la ventana lo pone en 240
        public const string PoneContacto = "Poné el contacto. Cuando lo pongas, sigo sola.";
        public static int AvisoContacto = 8000;      // para los adaptadores que tardan más en rendirse
        public bool SoloAdaptador, SeBusco;      // prepara nada más que el adaptador (ver VwViejos.cs) · el adaptador anda y se llegó a buscar el auto
        public volatile bool FaltaContacto;      // el adaptador anda y el auto todavía no contestó
        bool Probar(int protocolo, ref List<string> r)
        {
            elm.Comando("ATSP" + protocolo.ToString("X"), 800); elm.Comando("ATSTFF", 800);
            r = elm.Comando("0100", protocolo <= 5 ? 9000 : 5000); return Contesto(r);
        }

        static bool Contesto(List<string> r)
        {
            foreach (var l in r) if (!Elm.EsError(l) && l.Replace(" ", "").IndexOf("4100", StringComparison.Ordinal) >= 0) return true;
            return false;
        }

        // Los clones baratos del ELM327 no tienen algunos comandos: si faltan, se avisa
        void RevisarAdaptador()
        {
            string sti = elm.ComandoTexto("STI", 800);
            if (sti.IndexOf("STN", StringComparison.OrdinalIgnoreCase) >= 0) { Chip = sti.Trim(); return; }   // chip genuino de OBD Solutions (OBDLink y otros)
            var faltan = new List<string>();
            foreach (var c in new[] { "AT@1", "ATPPS", "ATST32", "ATR1", "ATAT1" })
            {
                string t = elm.ComandoTexto(c, 1200).Trim();
                if (t.Length == 0 || t == "?") faltan.Add(c);
            }
            bool v21 = elm.Version.IndexOf("v2.1", StringComparison.OrdinalIgnoreCase) >= 0;
            if (faltan.Count >= 2 || (faltan.Count >= 1 && v21))
            {
                PosibleClon = true;
                AvisoAdaptador = "Parece un clon barato del ELM327: no tiene " + faltan.Count + " comandos que trae el original (" + string.Join(", ", faltan.ToArray()) + "). Puede fallar con algunos autos o cortar mensajes largos. Si algo no anda, probá con un vLinker FS u OBDLink.";
            }
            else if (faltan.Count == 1 || v21)
                AvisoAdaptador = "El adaptador dice ser «" + elm.Version + "». Muchos clones se presentan así; por ahora contesta bien.";
        }

        readonly List<string> ecus = new List<string>();     // las que contestaron el 0100
        bool mapasIncompletos;                               // no se pudo leer toda la lista de datos que ofrece el auto
        string vinConectado = "";
        public string FamiliaActual = "";   // con qué marca se le está hablando a este auto
        public string ChasisActual = "";    // y su chasis: hay modelos que tienen las computadoras en otros números que los demás de la marca
        public string ChasisEscrito = "";                    // lo escribió la persona, de la cédula, porque este auto no lo da

        void LeerMapas(List<Mensaje> primero)
        {
            soportados.Clear(); NombreEcu.Clear(); ecus.Clear(); EcuMotor = ""; segundaVa = null; calladas.Clear(); FamiliaActual = ChasisActual = "";
            mapasIncompletos = false;
            LeerSoportados(primero, 0x00);
            foreach (var m in primero) if (m.Datos.Length >= 2 && m.Datos[0] == 0x41 && !ecus.Contains(m.Ecu)) { ecus.Add(m.Ecu); NombreEcu[m.Ecu] = AdivinarModulo(m.Ecu); }
            for (int baseP = 0x20; baseP <= 0xC0; baseP += 0x20)
            {
                if (!soportados.Contains(baseP)) break;
                string ped = "01" + baseP.ToString("X2");
                var ms = elm.Pedir(ped, 2000);
                if (ms.Count == 0) { Thread.Sleep(200); ms = elm.Pedir(ped, 3000); }
                if (ms.Count == 0) { mapasIncompletos = true; break; }
                LeerSoportados(ms, baseP);
            }
            ElegirMotor(primero);
        }

        // La computadora del motor: la que nunca puede faltar cuando se leen los errores
        public string EcuMotor { get; private set; }

        // Datos que solo tiene la del motor: mezcla, encendido, aire y sondas. La caja y las demás informan vueltas, velocidad y poco más.
        static readonly int[] SoloDelMotor = { 0x03, 0x06, 0x07, 0x08, 0x09, 0x0A, 0x0B, 0x0E, 0x0F, 0x10, 0x12, 0x13, 0x14, 0x15, 0x16, 0x17, 0x18, 0x19, 0x1A, 0x1B, 0x1D };

        // La dirección sola no alcanza: en autos reales con CAN de 29 bits el motor contesta desde la 10, pero también desde la 01 (VW),
        // la 0E o la 11 (Honda), la 15 (Renault, Nissan) o la 58 (Mercedes). Si la dirección no lo dice, se mira cuál ofrece los datos del motor.
        void ElegirMotor(List<Mensaje> primero)
        {
            string porDatos = "", porDireccion = "";
            int mejor = 0;
            var puntos = new Dictionary<string, int>();
            foreach (var m in primero)
            {
                if (m.Datos.Length < 6 || m.Datos[0] != 0x41 || m.Datos[1] != 0x00) continue;
                int n = 0;
                foreach (int pid in SoloDelMotor) if ((m.Datos[2 + (pid - 1) / 8] & (1 << (7 - (pid - 1) % 8))) != 0) n++;
                puntos[m.Ecu] = n;
                if (n > mejor) { mejor = n; porDatos = m.Ecu; }
            }
            foreach (var e in ecus)
            {
                int n;
                if (AdivinarModulo(e) != "Motor") continue;
                if (porDireccion.Length == 0) porDireccion = e;
                if (puntos.TryGetValue(e, out n) && n > 0) { porDatos = e; break; }
            }
            EcuMotor = porDatos.Length > 0 ? porDatos : porDireccion;   // vacío: no se encontró, y no se toma a otra como si fuera
            if (porDatos.Length == 0) return;
            foreach (var e in ecus) if (e != porDatos && NombreEcu[e] == "Motor") NombreEcu[e] = "Módulo " + e;
            NombreEcu[porDatos] = "Motor";
        }

        void LeerSoportados(List<Mensaje> ms, int baseP)
        {
            foreach (var m in ms)
            {
                if (m.Datos.Length < 6 || m.Datos[0] != 0x41) continue;
                for (int i = 0; i < 32; i++)
                {
                    int byteI = 2 + i / 8;
                    int bit = 7 - (i % 8);
                    if ((m.Datos[byteI] & (1 << bit)) != 0) soportados.Add(baseP + i + 1);
                }
            }
        }

        public string AdivinarModulo(string ecu)
        {
            string e = ecu.ToUpperInvariant();
            if (e == "7E8" || e.EndsWith("F110")) return "Motor";
            if (e == "7E9" || e.EndsWith("F118")) return "Caja";
            if (e == "7EA" || e.EndsWith("F128")) return "Híbrido / otro";
            if (e == "7EB") return "Otro módulo";
            if (!elm.EsCan)
            {
                if (e == "10" || e == "11" || e == "12") return "Motor";
                if (e == "18" || e == "19" || e == "1A") return "Caja";
            }
            return "Módulo " + ecu;
        }

        public string Modulo(string ecu)
        {
            string n;
            if (NombreEcu.TryGetValue(ecu, out n)) return n;
            n = AdivinarModulo(ecu);
            NombreEcu[ecu] = n;
            return n;
        }

        // Quedó hablándole a otra computadora (se cortó justo ahí): antes de pedir cualquier cosa hay que dejarlo como estaba
        public bool AdaptadorSucio;
        public void AsegurarAdaptador()
        {
            if (!AdaptadorSucio) return;
            for (int i = 0; i < 2; i++)
            {
                var conf = elm.Configuracion; elm.Configuracion = null;      // ATD vuelve a prender el eco: no es que se haya reiniciado
                try { if (!elm.EsCan && i > 0) LectorModulos.Callar(elm); else if (!elm.EsCan) elm.Comando("ATPC", 1000); elm.Comando("ATD", 1500); if (conf != null) foreach (var c in conf) elm.Comando(c, 1000); } finally { elm.Configuracion = conf; }
                if (elm.EsCan) elm.Comando("ATCRA", 1000);
                elm.Comando("ATAR", 1000);
                if (elm.EsCan) { if (elm.Es29Bits) { elm.Comando("ATCP18", 1000); elm.Comando("ATSHDB33F1", 1000); } else elm.Comando("ATSH7DF", 1000); }
                if (elm.Pedir("0100", elm.EsCan ? 3000 : 9000).Exists(delegate(Mensaje m) { return EcuMotor.Length == 0 || m.Ecu == EcuMotor; })) { AdaptadorSucio = false; return; }
            }
            throw new Exception("El adaptador quedó trabado. Desconectá, volvé a enchufarlo y conectá de nuevo.");
        }
        public string Espera { get { return espera; } }

        // --- Lecturas ---------------------------------------------------------------------
        public List<ValorPid> LeerPid(int pid)
        {
            var res = new List<ValorPid>();
            AsegurarAdaptador();
            var ms = elm.Pedir("01" + pid.ToString("X2"), 1500);
            if (ms.Count == 0 && Soporta(pid)) { Thread.Sleep(150); ms = elm.Pedir("01" + pid.ToString("X2"), 3000); }   // reintento con más espera
            foreach (var m in ms)
            {
                if (m.Datos.Length < 3 || m.Datos[0] != 0x41 || m.Datos[1] != pid) continue;
                var v = Pids.Decodificar(pid, Elm.Sub(m.Datos, 2, m.Datos.Length - 2), m.Ecu);
                if (v != null) res.Add(v);
            }
            return res;
        }

        public ValorPid LeerPidMotor(int pid)
        {
            var l = LeerPid(pid);
            foreach (var v in l) if (Modulo(v.Ecu) == "Motor") return v;
            return l.Count > 0 ? l[0] : null;
        }

        public byte[] LeerCrudo(string pedido, byte respuesta, int pid)
        {
            foreach (var m in elm.Pedir(pedido, 1500))
                if (m.Datos.Length >= 2 && m.Datos[0] == respuesta && (pid < 0 || m.Datos[1] == pid))
                    return Elm.Sub(m.Datos, pid < 0 ? 1 : 2, m.Datos.Length - (pid < 0 ? 1 : 2));
            return null;
        }

        // Qué sondas lambda tiene: dato 13 (dos filas de cuatro) o 1D (cuatro filas de dos). Se lee dos veces: de esto depende qué dibujo se muestra
        List<string> LeerSondas()
        {
            int pid = Soporta(0x13) ? 0x13 : Soporta(0x1D) ? 0x1D : 0;
            if (pid == 0) return null;
            byte[] a = LeerCrudo(pid == 0x13 ? "0113" : "011D", 0x41, pid), b = LeerCrudo(pid == 0x13 ? "0113" : "011D", 0x41, pid);
            if (a == null || b == null || a.Length == 0 || b.Length == 0 || a[0] != b[0] || a[0] == 0) return null;
            var l = new List<string>(); int por = pid == 0x13 ? 4 : 2;
            for (int i = 0; i < 8; i++) if ((a[0] & (1 << i)) != 0) l.Add("s" + (i / por + 1) + (i % por + 1));
            return l;
        }

        // Junta lo que dicen todas las computadoras. Sin la del motor no vale: null = no se sabe
        public EstadoMonitores LeerMonitores()
        {
            for (int intento = 0; intento < 3; intento++)
            {
                EstadoMonitores todo = null, motor = null;
                foreach (var m in elm.Pedir("0101", intento == 0 ? 1500 : 3000))
                {
                    var e = EstadoMonitores.Desde(Elm.Sub(m.Datos, 2, m.Datos.Length - 2));
                    if (e == null) continue;
                    if (m.Ecu == EcuMotor) motor = e; else if (todo == null) todo = e; else todo.Sumar(e);
                }
                if (motor != null)
                {
                    if (todo != null) motor.Sumar(todo);
                    // Una luz prendida es grave: se pregunta otra vez, y si no dice lo mismo se vuelve a empezar
                    if (motor.LuzFalla && elm.EsCan && intento < 2)
                    {
                        bool otra = false, hubo = false;
                        foreach (var m in elm.Pedir("0101", 3000)) { var e = EstadoMonitores.Desde(Elm.Sub(m.Datos, 2, m.Datos.Length - 2)); if (e != null) { hubo = true; otra |= e.LuzFalla; } }
                        if (hubo && !otra) continue;
                    }
                    return motor;
                }
                Thread.Sleep(150);
            }
            return null;
        }

        string espera = "ATST32";
        // Cómo salió la última lectura de cada tipo de error. Incompleta: algo llegó, pero puede faltar una parte
        class LecturaDeErrores { public Lectura Como = Lectura.Fallo; public bool Incompleta; public string Falta = ""; }
        readonly Dictionary<string, LecturaDeErrores> lecturas = new Dictionary<string, LecturaDeErrores>();
        LecturaDeErrores Salio(string modo) { LecturaDeErrores l; return lecturas.TryGetValue(modo, out l) ? l : new LecturaDeErrores(); }
        public Lectura ComoSalio(string modo) { return Salio(modo).Como; }
        public bool Incompleta(string modo) { return Salio(modo).Incompleta; }

        // Qué no se pudo saber de los errores. Vacío = se leyó todo lo importante.
        // mon: la luz de falla leída DESPUÉS de los errores. Un auto puede no contestar los errores cuando no tiene,
        // pero eso solo vale si sigue contestando y además informa cero.
        public List<string> QueFaltaLeer(EstadoMonitores mon, List<CodigoLeido> codigos)
        {
            var f = new List<string>();
            if (EcuMotor.Length == 0) f.Add("la computadora del motor (no se la encontró)");
            int guardados = 0;
            foreach (var c in codigos) if (c.Tipo == "Guardado") guardados++;
            if (NoSeGrabo("03") || FaltaAlgo("03", mon) || (guardados == 0 && mon != null && mon.CantidadCodigos > 0)) f.Add("las fallas guardadas");
            if (NoSeGrabo("07") || FaltaAlgo("07", mon)) f.Add("las fallas pendientes");
            // Muchos autos no tienen los permanentes: solo cuenta si se cortó, no si dijo que no los tiene
            if (!NoSeGrabo("0A") && lecturas.ContainsKey("0A") && (ComoSalio("0A") == Lectura.Fallo || Incompleta("0A"))) f.Add("las fallas permanentes");
            if (NoSeGrabo("0101") || mon == null) f.Add("la luz de falla");
            return f;
        }

        bool FaltaAlgo(string modo, EstadoMonitores mon)
        {
            var l = Salio(modo);
            return l.Como == Lectura.Fallo || l.Incompleta || (l.Como == Lectura.Nada && mon == null);
        }

        // Modo 03 (guardados), 07 (pendientes), 0A (permanentes)
        public List<CodigoLeido> LeerCodigos(string modo, string tipo)
        {
            AsegurarAdaptador();
            var res = new List<CodigoLeido>();
            var l = new LecturaDeErrores();
            lecturas[modo] = l;
            byte esperado = (byte)(Convert.ToByte(modo, 16) + 0x40);
            var limpias = new HashSet<string>();    // computadoras que contestaron bien
            bool mal = false, negada = false, huboMal = false;
            for (int intento = 0; intento < 3; intento++)
            {
                if (intento == 1)
                {
                    // Puede ser un auto lento: se pregunta de nuevo con la espera más larga que permite el adaptador
                    Thread.Sleep(200);
                    elm.Comando("ATSTFF", 800);
                }
                var ms = elm.Pedir(modo, intento == 0 ? 4000 : 8000);
                var como = elm.UltimaLectura;
                bool malAhora = elm.UltimaDanada || elm.EcusPendientes.Count > 0 || como == Lectura.Fallo;
                huboMal |= malAhora || elm.HuboDano;
                foreach (var m in ms)
                {
                    if (m.Datos.Length < 1 || m.Datos[0] != esperado) continue;
                    int desde = 1;
                    // En CAN el primer byte después del servicio es la cantidad de códigos: si promete más de los que trae, vino cortado
                    if (elm.EsCan && (m.Danado || m.Datos.Length % 2 == 0))
                    {
                        desde = 2;
                        if (m.Datos.Length < 2 || (m.Datos.Length - 2) / 2 < m.Datos[1]) malAhora = true;
                    }
                    for (int i = desde; i + 1 < m.Datos.Length; i += 2)
                    {
                        string c = Pids.Dtc(m.Datos[i], m.Datos[i + 1]);
                        if (c == null) continue;
                        bool repetido = false;
                        foreach (var x in res) if (x.Codigo == c && x.Ecu == m.Ecu) repetido = true;
                        if (repetido) continue;
                        res.Add(new CodigoLeido { Codigo = c, Tipo = tipo, Ecu = m.Ecu, Modulo = Modulo(m.Ecu), Info = CodigosDb.Buscar(c) });
                    }
                    if (!malAhora) limpias.Add(m.Ecu);
                }
                if (elm.UltimaNegada) negada = true;
                if (como == Lectura.Leida) l.Como = Lectura.Leida;
                else if (como == Lectura.Nada && l.Como == Lectura.Fallo) l.Como = Lectura.Nada;
                mal = malAhora && !(limpias.Count > 0 && limpias.Contains(EcuMotor));
                // En CAN la del motor siempre tiene que contestar, aunque sea "ninguno". En los permanentes, no: muchas no los tienen
                // En los autos viejos puede callarse si no tiene errores: si contestó otra y ella no, se insiste, y vale solo si se calló siempre sin nada raro
                bool faltaMotor = l.Como == Lectura.Leida && modo != "0A" && !limpias.Contains(EcuMotor) && (elm.EsCan || huboMal || intento < 2);
                l.Incompleta = l.Como == Lectura.Leida && (mal || faltaMotor);
                if (l.Como == Lectura.Leida && !l.Incompleta) break;
                if (como == Lectura.Nada && !mal && !faltaMotor && intento >= 1 && !(modo == "07" && elm.EsCan && !negada)) break;
            }
            if (l.Como == Lectura.Nada && (mal || (huboMal && !limpias.Contains(EcuMotor)))) l.Como = Lectura.Fallo;
            // En CAN los pendientes se contestan siempre, aunque no haya. Si se calló (y no dijo que no los tiene), no se sabe
            if (l.Como == Lectura.Nada && modo == "07" && elm.EsCan && !negada) l.Como = Lectura.Fallo;
            if (l.Como == Lectura.Leida && !l.Incompleta && res.Count > 0 && elm.EsCan) res = Confirmar(modo, esperado, res, l);
            elm.Comando(espera, 800);
            return res;
        }

        // En CAN el adaptador no manda la cuenta de control: una letra cambiada en el camino daría un código que el auto no tiene.
        // Por eso los errores se leen dos veces. Si no coinciden, una tercera desempata: queda lo que salió igual en dos.
        List<CodigoLeido> Confirmar(string modo, byte esperado, List<CodigoLeido> primera, LecturaDeErrores l)
        {
            var veces = new Dictionary<string, int>();
            var una = new HashSet<string>(); foreach (var c in primera) una.Add(c.Ecu + "|" + c.Codigo);
            foreach (var k in una) veces[k] = 1;
            var dos = LeerLista(modo, esperado) ?? LeerLista(modo, esperado);
            if (dos == null || dos.SetEquals(una)) return primera;      // no contestó otra vez: vale la primera, que llegó sana
            foreach (var k in dos) { int n; veces.TryGetValue(k, out n); veces[k] = n + 1; }
            var tres = LeerLista(modo, esperado);
            if (tres != null) foreach (var k in tres) { int n; veces.TryGetValue(k, out n); veces[k] = n + 1; }
            if (tres == null || !(tres.SetEquals(una) || tres.SetEquals(dos))) l.Incompleta = true;   // las tres distintas: no se puede asegurar
            var r = new List<CodigoLeido>(); string tipo = primera[0].Tipo;
            foreach (var kv in veces)
            {
                if (kv.Value < 2) continue;
                CodigoLeido x = null; foreach (var c in primera) if (c.Ecu + "|" + c.Codigo == kv.Key) x = c;
                if (x == null) { var q = kv.Key.Split('|'); x = new CodigoLeido { Codigo = q[1], Tipo = tipo, Ecu = q[0], Modulo = Modulo(q[0]), Info = CodigosDb.Buscar(q[1]) }; }
                r.Add(x);
            }
            return r;
        }

        HashSet<string> LeerLista(string modo, byte esperado)
        {
            var h = new HashSet<string>(); bool alguna = false;
            foreach (var m in elm.Pedir(modo, 4000))
            {
                if (m.Datos.Length < 2 || m.Datos[0] != esperado) continue;
                alguna = true;
                for (int i = m.Datos.Length % 2 == 0 ? 2 : 1; i + 1 < m.Datos.Length; i += 2) { string c = Pids.Dtc(m.Datos[i], m.Datos[i + 1]); if (c != null) h.Add(m.Ecu + "|" + c); }
            }
            return alguna && !elm.UltimaDanada && elm.EcusPendientes.Count == 0 && elm.UltimaLectura != Lectura.Fallo ? h : null;
        }

        // El chasis también se lee dos veces (con el que se leyó al conectar o en otra revisión ya alcanza)
        string LeerChasis(out bool dudoso)
        {
            dudoso = false;
            string a = LeerTextoModo9(0x02);
            // Si no llegó o llegó cortado se insiste: sin el chasis no se sabe la marca, ni a qué computadoras preguntarles
            for (int i = 0; i < 2 && a.Length != 17 && elm.EsCan && !elm.UltimaNegada; i++) { string otra = LeerTextoModo9(0x02); if (otra.Length > a.Length || otra.Length == 17) a = otra; }
            if (a.Length != 17 || !elm.EsCan || a == vinConectado) return a;
            var vistos = new List<string> { a };
            for (int i = 0; i < 3; i++)
            {
                string b = LeerTextoModo9(0x02);
                if (vistos.Contains(b)) return b;
                if (b.Length == 17) vistos.Add(b);
            }
            dudoso = vistos.Count > 1;
            return a;
        }

        public List<Prueba06> LeerModo06()
        {
            var res = new List<Prueba06>();
            if (!elm.EsCan) return res;   // en K-line el modo 06 tiene otro formato y casi ningún auto lo usa
            var mids = new List<int>();
            for (int b = 0; b <= 0xE0; b += 0x20)
            {
                bool sigue = false;
                foreach (var m in elm.Pedir("06" + b.ToString("X2"), 2000))
                {
                    if (m.Datos.Length < 6 || m.Datos[0] != 0x46 || m.Datos[1] != b) continue;
                    for (int i = 0; i < 32; i++)
                        if ((m.Datos[2 + i / 8] & (1 << (7 - i % 8))) != 0) { int mid = b + i + 1; if (mid % 0x20 != 0 && !mids.Contains(mid)) mids.Add(mid); if (mid == b + 0x20) sigue = true; }
                }
                if (!sigue) break;
            }
            foreach (int mid in mids)
            {
                var a = LeerPruebas(mid);
                if (a.Exists(EsMala))
                {
                    // Una prueba que da mal se pide de nuevo: si no sale igual, una tercera desempata
                    var b = LeerPruebas(mid);
                    if (b.Count > 0 && Firma(b) != Firma(a)) { var c = LeerPruebas(mid); if (c.Count > 0 && (Firma(c) == Firma(b) || !c.Exists(EsMala))) a = c; }
                }
                res.AddRange(a);
            }
            return res;
        }

        static bool EsMala(Prueba06 p) { return !p.Pasa && !p.SinHacer || (p.EsConteoFallas && p.Valor > 0); }
        static string Firma(List<Prueba06> l) { string s = ""; foreach (var p in l) s += p.Tid + ":" + (EsMala(p) ? "mal " : "bien "); return s; }

        List<Prueba06> LeerPruebas(int mid)
        {
            var l = new List<Prueba06>();
            foreach (var m in elm.Pedir("06" + mid.ToString("X2"), 2000)) l.AddRange(Modo06.Desde(m.Datos));
            return l;
        }

        public string LeerTextoModo9(int pid) { return TextoModo9(elm.Pedir("09" + pid.ToString("X2"), 3000), pid); }
        static string TextoModo9(List<Mensaje> ms, int pid)
        {
            foreach (var m in ms)
            {
                if (m.Datos.Length < 3 || m.Datos[0] != 0x49 || m.Datos[1] != pid) continue;
                var sb = new StringBuilder();
                for (int i = 2; i < m.Datos.Length; i++)
                {
                    char ch = (char)m.Datos[i];
                    if (ch >= 32 && ch < 127) sb.Append(ch);
                }
                string s = sb.ToString().Trim();
                if (pid == 0x02 && s.Length > 17) s = s.Substring(s.Length - 17);
                if (pid == 0x02) { s = s.ToUpperInvariant(); if (s.Length > 0 && s.Trim(s[0]).Length == 0) s = ""; }      // todo ceros: no lo tiene cargado
                if (s.Length > 0) return s;
            }
            return "";
        }

        public FotoFalla LeerFoto()
        {
            var d = LeerCrudo("020200", 0x42, 0x02);
            if (d == null || d.Length < 3) return null;
            var f = new FotoFalla { CodigoQueLaProvoco = Pids.Dtc(d[1], d[2]) };
            if (f.CodigoQueLaProvoco == null) return null;
            foreach (int pid in new[] { 0x04, 0x05, 0x06, 0x07, 0x0B, 0x0C, 0x0D, 0x0E, 0x0F, 0x10, 0x11, 0x2F, 0x42, 0x46, 0x5C })
            {
                var r = LeerCrudo("02" + pid.ToString("X2") + "00", 0x42, pid);
                if (r == null || r.Length < 2) continue;
                var v = Pids.Decodificar(pid, Elm.Sub(r, 1, r.Length - 1), "");
                if (v != null) f.Valores.Add(v);
            }
            return f;
        }

        // --- Revisión completa de auto usado ------------------------------------------------
        public Revision Revisar(Action<string, int> avisar, string patente, string kmTablero)
        {
            if (avisar == null) avisar = delegate { };
            var rv = new Revision { Patente = patente ?? "", KmTablero = kmTablero ?? "", Adaptador = elm.Canal.Descripcion + (Chip.Length > 0 ? " · " + Chip : elm.Version.Length > 0 ? " · " + elm.Version : ""), Protocolo = elm.ProtocoloTexto, EsVirtual = EsVirtual, EsRegistro = EsRegistro, EsSimulado = EsSimulado, AvisoAdaptador = AvisoAdaptador };
            var q = Calidad = rv.Lectura = new CalidadLectura();
            try { AsegurarAdaptador(); } catch (Exception ex) { q.Cortar(ex.Message); throw; }
            elm.Pedidos = new List<PedidoHecho>();
            try
            {
                LeerTodo(rv, q, avisar);
            }
            catch (Exception ex) { q.Cortar(ex.Message); throw; }
            finally { elm.Pedidos = null; }

            BuscarChasis(rv, avisar);
            Reconocer(rv);
            // Va después de lo importante y aparte: si algo de esto falla, la revisión del motor ya está hecha y vale igual
            q.Poner("computadoras", "encurso", "");
            try { LeerModulos(rv, avisar); }
            catch (AdaptadorMudo) { rv.ModulosFallo = true; rv.ModulosPorque = "El adaptador dejó de contestar mientras se les preguntaba."; }
            catch (Exception ex) { rv.ModulosFallo = true; rv.ModulosPorque = "Algo falló mientras se les preguntaba (" + ex.Message + ")."; }
            LeerAirbagSolo(rv, avisar); MirarSiAparecio(rv);
            // Ninguno de los anteriores lo dio, pero alguna de las otras computadoras sí
            foreach (var m in rv.Modulos) if (m.Vin.Length == 17 && !m.VinDudoso && rv.Modulos.TrueForAll(delegate(ModuloLeido o) { return o.Vin.Length != 17 || o.Vin == m.Vin; })) { bool sin = rv.Vin.Length == 0; PonerChasisHallado(rv, m.Vin, m.EnTexto); if (sin && !rv.Auto.Reconocido) Reconocer(rv); break; }
            CerrarModulos(rv, q);

            avisar("Armando el resultado...", 99);
            MemoriaKm.Buscar(rv);
            Evaluador.Evaluar(rv);
            q.Terminada = true;
            avisar("Listo", 100);
            return rv;
        }

        // --- Las demás computadoras del auto --------------------------------------------------
        static readonly string[] OrdenModulos = { "frenos", "direccion", "caja", "tablero", "carroceria" };
        static readonly string[] OrdenGm = { "carroceria", "frenos", "direccion", "caja", "tablero" };      // la carrocería la tienen todos: si ella no habla ese idioma, no hace falta insistir
        static readonly string[] OrdenPsa = { "frenos", "direccion", "caja", "carroceria", "tablero" };     // al tablero se le pregunta solo si la carrocería contestó por los mismos contactos

        void LeerModulos(Revision rv, Action<string, int> avisar)
        {
            PreguntarModulos(rv, avisar); if (!rv.RegistroIncompleto && !rv.ModulosFallo) try { LeerDeMarca(rv); } catch (AdaptadorMudo) { throw; } catch (Exception) { }      // son agregados: si no se puede, la revisión vale igual
            // En varias marcas el tablero manda los km solo, sin que nadie se los pida: alcanza con escuchar unos segundos
            if (rv.RegistroIncompleto || rv.ModulosFallo || (HayKmDelTablero(rv) && MensajesDb.IdsAviso(rv.Familia, "500").Count == 0)) return;      // en Peugeot, Citroën y Mazda, por ahí también se oyen luces de falla
            avisar("Escuchando lo que el auto manda solo...", 98);
            EscuchaLeida e = null;
            try { e = EscucharKm(rv.Familia); if (e.Estado == "ok") PonerRed(rv, e); SumarKmDeLaRed(rv, e); }
            catch (AdaptadorMudo) { throw; }
            catch { }      // es un agregado: si no se pudo, la revisión vale igual
            Oyo50 = !elm.EsCan && e != null && e.Estado == "ok"; if (rv.Familia == "fiat" && Oyo50) LeerTablero50(rv, avisar);
        }

        // Lo que se oyó en unos segundos: queda con la revisión, y de ahí sale desde cuándo cuenta el reloj
        // Falso: no se oyó nada, o ya tenía más
        public static bool PonerRed(Revision rv, EscuchaLeida e)
        {
            if (rv == null || e == null || e.Estado != "ok" || rv.Red == e || (rv.Red != null && rv.Red.De == DateTime.MinValue && rv.Red.Distintos > e.Distintos)) return false; rv.Red = e; e.Es(rv); if (e.Familia != "psa") return true;
            foreach (var c in e.Capturas) { double s = RelojPsa.Segundos(c); if (double.IsNaN(s)) continue; rv.CorrienteSeg = s; rv.CorrienteEn = rv.EsRegistro ? DateTime.MinValue : DateTime.Now; break; }
            return true;
        }

        internal bool Oyo50;      // en esta conexión se oyó la red de 50: recién ahí se puede hablar por ella
        public const string ApagarloParaLeer = "El tablero y la carrocería se leen con el motor apagado y el contacto puesto.";
        public const string SigueEnMarcha = "El motor sigue en marcha. Apagalo, dejá el contacto puesto y probá de nuevo.";
        // Fiat con el motor en la línea vieja: se oyó la red de 50, así que por ahí están el tablero y la carrocería
        void LeerTablero50(Revision rv, Action<string, int> avisar)
        {
            var reg = elm.Canal as CanalRepetido; if (reg != null && !reg.SeGrabo("ATCEA85")) return;      // las lecturas de antes no les preguntaban
            if (!EstaApagado()) { rv.ModulosPorque = ApagarloParaLeer; return; }
            var lector = new LectorModulos(this); var leidos = new HashSet<string>(); bool sigue = true;
            try
            {
                foreach (var d in ModulosDb.Linea50)
                {
                    avisar("Preguntándole a otra computadora: " + ModulosDb.Nombre(d.Tipo).ToLowerInvariant() + "...", 98);
                    // Entre una y otra se vuelve a mirar que el motor siga apagado
                    if (!sigue) { if (!lector.Salir()) break; if (!EstaApagado()) { rv.ModulosPorque = ApagarloParaLeer; break; } }
                    sigue = false; lector.MotorApagado = true; var m = lector.Leer50(d);
                    if (lector.AdaptadorNoPuede) return;
                    foreach (var e in m.Errores) e.Info = CodigosDb.Buscar(e.Codigo, "fiat50");
                    rv.Modulos.Add(m); if (!m.Contesto) continue;
                    foreach (var k in ModulosDb.KmDe(rv.Familia)) if (k.Pide == d.Pide) LeerKm(rv, lector, k, leidos);
                    // La cuenta que baja igual que suben los km (ver AutoCopiado.CuentaTexto). Las lecturas de antes no siempre la preguntaban
                    if (d.Tipo == "tablero" && (reg == null || reg.Tiene("2139"))) { bool igual; var x = lector.Dato("2139", d.Contesta, out igual); if (igual) rv.CuentaService = AutoCopiado.Cuenta(x, double.NaN); }
                }
                // Lo que se oye por la red es ese mismo número: con el que dio el tablero alcanza
                var t = rv.Kms.Find(delegate(KmLeido k) { return k.Lugar == "tablero" && !k.Dudoso && !k.Descartado; });
                if (t != null) rv.Kms.RemoveAll(delegate(KmLeido k) { return k.Lugar == "red" && Math.Abs(k.Km - t.Km) <= 2; });
                if (rv.Modulos.Exists(delegate(ModuloLeido m) { return m.Contesto; })) { if (rv.ModulosPorque == ConexionVieja) rv.ModulosPorque = ""; rv.ModulosNota = "Los frenos, la dirección y el airbag de este auto no se leyeron: con esta conexión la app todavía no llega."; }
            }
            finally { if (!lector.Salir()) { rv.ModulosFallo = true; rv.ModulosPorque = "Después de preguntarles, el motor no volvió a contestar. Desconectá y volvé a conectar."; } }
        }

        static bool HayKmDelTablero(Revision rv) { return rv.Kms.Exists(delegate(KmLeido k) { return (k.Lugar == "tablero" || k.Lugar == "red") && !k.Dudoso && !k.Descartado; }); }

        // Suma los km que se oyeron. Es el número del tablero, así que si ya se lo leyó no agrega nada
        public static bool SumarKmDeLaRed(Revision rv, EscuchaLeida e)
        {
            if (e.Estado != "ok" || HayKmDelTablero(rv)) return false;
            e.Es(rv);      // de qué auto es: define qué tan confirmado está
            foreach (var d in e.Km)
            {
                rv.Kms.Add(new KmLeido { Lugar = "red", Ecu = d.Id, Km = d.Valor, Certeza = d.Confirmada ? d.Senal.Certeza : "dudoso", Ficha = d.Senal.Ficha, Nota = d.Senal.Nombre + (d.Confirmada ? "" : ": falta confirmarlo con otro auto") });
                return true;
            }
            return false;
        }

        void PreguntarModulos(Revision rv, Action<string, int> avisar, bool deNuevo = false)
        {
            FamiliaActual = rv.FamiliaPreguntada = rv.Familia = ModulosDb.FamiliaDe(rv.Auto, rv.Marca); ChasisActual = rv.VinDudoso ? "" : rv.Vin;
            // Lo que da la norma, si el auto lo tiene
            if (!double.IsNaN(rv.Odometro) && !deNuevo)
            {
                var o = LeerPidMotor(0xA6);
                rv.Kms.Add(new KmLeido { Lugar = "motor", Ecu = EcuMotor, Km = rv.Odometro, Certeza = "seguro", Ficha = "norma:Kilómetros totales (01A6)", Dudoso = o != null && Math.Abs(o.Valor - rv.Odometro) > 5 });
            }
            if (!deNuevo) { LeerKmDeVida(rv); if (Soporta(0x7F)) LeerHoras(rv); rv.Filtro = LeerFiltro(); LeerSerieMotor(rv); }

            var reg = elm.Canal as CanalRepetido;
            if (reg != null && !reg.Completo) { rv.RegistroIncompleto = true; rv.ModulosFallo = true; rv.ModulosPorque = "Esta lectura está cortada: le falta el final de la revisión."; return; }
            string no = PorQueNoModulos(rv.Familia, rv.Auto.Marca + rv.Marca);
            if (no.Length > 0)
            {
                rv.ModulosPorque = no;
                var ch = rv.Lectura.Paso("chasis");
                if (rv.Familia.Length == 0 && elm.EsCan && ch != null && (ch.Estado == "fallo" || ch.Estado == "dudoso")) { rv.ModulosFallo = true; rv.ModulosPorque = "No llegó el número de chasis, y sin eso no se sabe a qué computadoras preguntarles."; }
                if (no == NoSeSabeSiEstaParado || no == SeMovia) rv.ModulosFallo = true;
                if (!elm.EsCan) LeerMotorViejo(rv, avisar); else if (!deNuevo && (no == NoSeSabeLaMarca || no == MarcaSinLista)) BuscarSinLista(rv, avisar);
                return;
            }

            var lector = new LectorModulos(this);
            var dirs = ModulosDb.De(rv.Familia, ChasisActual); int calladas = 0, hablaron = 0;
            // Chevrolet: las que hablan su idioma se leen sin pedirles nada, así que van con las demás. Las lecturas de antes no les preguntaban
            foreach (var i in IdiomasDb.Siguen(rv.Familia, elm)) if (!i.Saluda && (reg == null || reg.SeGrabo("ATSH" + i.En[0].Pide))) dirs.AddRange(i.En);
            var kms = ModulosDb.KmDe(rv.Familia, ChasisActual).FindAll(delegate(DatoKm k) { return !GuionPuente.Es50(k.Pide); });
            var leidos = new HashSet<string>();
            try
            {
                int hechos = 0, total = OrdenModulos.Length + 1, probadas = 0;
                foreach (var tipo in rv.Familia == "gm" ? OrdenGm : rv.Familia == "psa" ? OrdenPsa : OrdenModulos)
                {
                    avisar("Preguntándole a otra computadora: " + ModulosDb.Nombre(tipo).ToLowerInvariant().Replace("abs", "ABS") + "...", 91 + hechos++ * 7 / total);
                    // Si la marca tiene más de una dirección para la misma, se prueban en orden hasta que conteste una
                    foreach (var d in dirs.FindAll(delegate(DireccionModulo x) { return x.Tipo == tipo && lector.MismaForma(x.Pide); }))
                    {
                    if (rv.Modulos.Exists(delegate(ModuloLeido x) { return x.Tipo == tipo && (x.Contesto || x.Fallo); })) break;
                    if ((d.Idioma.Length > 0 && calladas >= 2 && hablaron == 0) || (d.Nueva && !SeLePregunto(reg, d.Pide)) || PorOtrosContactos(rv, d)) continue;
                    // Entre una y otra se vuelve a mirar que siga parado
                    if (probadas++ > 0 && !SigueParado(rv, lector)) return;
                    lector.MotorApagado = (rv.Familia == "psa" || d.Idioma.Length > 0) && EstaApagado();
                    var m = lector.Leer(d, true); if (d.Idioma.Length > 0) { if (m.Contesto) hablaron++; else calladas++; }
                    // Renault y Nissan: antes de decir que no, se le pregunta como a los más viejos, sin pedirle que abra nada
                    if (m.Estado != "ok" && !m.Fallo && d.Idioma.Length == 0 && !(calladas >= 2 && hablaron == 0))
                    {
                        var otro = IdiomasDb.Siguen(rv.Familia, elm).Find(delegate(Idioma i) { return i.Id == "kwpcan"; }); var en = otro == null ? null : otro.En.Find(delegate(DireccionModulo x) { return x.Tipo == tipo; });
                        if (en != null && (reg == null || reg.SeGrabo(en.Pide + ">17FF00"))) { var m2 = lector.Leer(en, true); if (m2.Contesto) { hablaron++; m2.Vin = m.Vin; m2.VinDudoso = m.VinDudoso; m = m2; } else calladas++; }
                    }
                    if (rv.Familia == "psa" && !m.Contesto && !m.Fallo && !LectorModulos.EsKwp(d.Pide)) m.Detalle = ModulosDb.NoLlega;
                    if (lector.AdaptadorNoPuede) { rv.ModulosPorque = "Este adaptador no puede preguntarle a cada computadora: le faltan comandos (pasa con los clones baratos)."; return; }
                    foreach (var e in m.Errores) e.Info = CodigosDb.Buscar(e.Codigo, m.Idioma.Length > 0 ? m.Idioma : rv.Familia);
                    Anotar(rv, d.Pide, m, m.Idioma.Length > 0 ? "en el idioma de la marca" : d.Otra ? "en otra dirección" : ""); int ya = rv.Modulos.FindIndex(delegate(ModuloLeido x) { return x.Tipo == tipo; });
                    if (ya < 0) rv.Modulos.Add(m); else if (m.Contesto || !rv.Modulos[ya].FaltoSaludo) rv.Modulos[ya] = m;
                    if (m.Contesto) foreach (var k in kms) if (k.Pide == d.Pide && (!m.Kwp || k.Pedido.StartsWith("21", StringComparison.Ordinal))) LeerKm(rv, lector, k, leidos);
                    Detallar(rv, lector, m);
                    if (m.Contesto && tipo == "tablero" && rv.Familia == "renault" && Array.IndexOf(CambiosDeKm.Modelos, rv.Auto.Modelo) >= 0) LeerCambiosKm(rv, lector, d);
                    }
                }
                if (rv.Familia == "psa") { probadas += LeerMotorPropio(rv, lector, dirs, probadas); if (rv.PiezasPsa.Count > 0) Reconocer(rv); }
                if (!LeerLasDemas(rv, lector, dirs, kms, leidos, avisar) || !LeerOtraForma(rv, lector, dirs, kms, leidos, avisar)) return; if (rv.Preguntadas.Count > 0) probadas++;
                avisar("Buscando los km guardados en cada computadora...", 97);
                // Las direcciones donde ya se vio que no hay nadie no se vuelven a llamar
                foreach (var k in kms) if (!dirs.Exists(delegate(DireccionModulo x) { return x.Pide == k.Pide && Array.IndexOf(OrdenModulos, x.Tipo) >= 0; }) && lector.MismaForma(k.Pide) && !Callo(rv, k.Pide)) { probadas++; LeerKm(rv, lector, k, leidos); }
                LeerCodigoMotor(rv, lector);
                if (rv.Familia == "ford" || rv.Familia == "mazda") LeerSegundaLinea(rv, lector, dirs, kms, leidos);
                LeerLasQueContestan(rv, lector, avisar); if (rv.ModulosFallo) return;
                rv.KmSinLeer.RemoveAll(delegate(string x) { return leidos.Contains(x); });
                LeerFallasMotor(rv, lector); SumarKmDeFallas(rv);
                var rep = elm.Canal as CanalRepetido;
                if (rep != null && rep.FaltoDeModulo) { rv.ModulosFallo = true; rv.ModulosPorque = "Esta lectura no tiene todo lo que hay que preguntarles."; }
                if (probadas == 0 && rv.ModulosPorque.Length == 0) rv.ModulosPorque = "Este auto usa otra forma de direcciones y todavía no sabemos preguntarles.";
            }
            finally { if (!lector.Salir()) { rv.ModulosFallo = true; rv.ModulosPorque = "Después de preguntarles, el motor no volvió a contestar. Desconectá y volvé a conectar."; } }
            if (rv.Modulos.Count > 0 && !rv.Modulos.Exists(delegate(ModuloLeido m) { return m.Contesto; }) && rv.ModulosPorque.Length == 0)
                rv.ModulosPorque = "Se les preguntó a las otras computadoras y ninguna contestó" + (rv.Modulos.Exists(delegate(ModuloLeido m) { return m.FaltoSaludo; }) ? ". " + LectorModulos.ApagarElMotor : rv.Familia == "psa" ? ". " + ModulosDb.OtrosContactos : ": este auto puede hablar de otra forma.");
        }

        // Peugeot y Citroën: la lista propia del motor. Devuelve 1 si se le habló
        int LeerMotorPropio(Revision rv, LectorModulos lector, List<DireccionModulo> dirs, int probadas)
        {
            var d = dirs.Find(delegate(DireccionModulo x) { return x.Tipo == "motor" && lector.MismaForma(x.Pide); }); var rep = elm.Canal as CanalRepetido;
            if (d == null || lector.AdaptadorNoPuede || (rep != null && !rep.SeGrabo("ATSH" + d.Pide))) return 0;
            if (probadas > 0) { if (!lector.Salir()) return 0; bool sabe; if (SeMueve(out sabe) || !sabe) return 0; }
            if (!EstaApagado()) { rv.FaltaMotorPropio = rep == null; return 0; }
            lector.MotorApagado = true; var m = lector.LeerMotorPropio(d); if (m == null) return 1;
            rv.MotorProgramado = m.Programada; rv.MotorPropio = m; rv.CajaManual = m.CajaManual; SumarPropias(rv, m, rv.Familia);
            if (m.Arranques > 0 && m.Arranques < 65535 && rv.ArranquesComo != "leido") { rv.Arranques = m.Arranques; rv.ArranquesComo = "leido"; rv.ArranquesDe = "psa"; }
            return 1;
        }
        // Las que ya dio por la norma no se repiten
        void SumarPropias(Revision rv, ModuloLeido m, string familia)
        {
            rv.Codigos.RemoveAll(delegate(CodigoLeido c) { return c.Tipo == CodigoLeido.DeLaMarca; });
            foreach (var e in m.Errores) if (!rv.Codigos.Exists(delegate(CodigoLeido c) { return c.Codigo == e.Codigo; })) rv.Codigos.Add(new CodigoLeido { Codigo = e.Codigo, Tipo = CodigoLeido.DeLaMarca, Ecu = EcuMotor, Modulo = "Motor", Info = CodigosDb.Buscar(e.Codigo, familia), E = e.SinEstado ? null : e });
        }

        // El motor no dio el chasis: se lo busca solo en los otros lugares. Primero, oyendo si las computadoras se lo pasan entre ellas; después, preguntándole al motor de otra forma
        void BuscarChasis(Revision rv, Action<string, int> avisar)
        {
            if (rv.Vin.Length > 0 && !rv.VinEscrito || rv.VinDudoso) return; string v = "", de = "";
            avisar("El motor no dio el chasis: buscándolo en otros lugares...", 91);
            try
            {
                // Peugeot y Citroën: lo mandan en tres pedazos por la red de 500. Solo se escucha
                if (elm.Protocolo == 6) { v = OirChasis(); if (v.Length == 17) de = "lo que se pasan las computadoras"; }
                if (v.Length == 0) { v = ChasisDeOtraForma(); if (v.Length == 17) de = "el motor, preguntándole de otra forma"; }
            }
            catch (AdaptadorMudo) { throw; }
            catch { return; }      // es un agregado: si no se pudo, se lo pide a mano como siempre
            PonerChasisHallado(rv, v, de);
        }
        static void PonerChasisHallado(Revision rv, string v, string de)
        {
            if (v.Length != 17 || (rv.Vin.Length == 17 && !rv.VinEscrito)) return; if (rv.VinEscrito && rv.Vin == v) { rv.VinDe = de; return; }
            if (rv.VinEscrito) { rv.VinOtro = v; rv.VinDe = de; return; }      // la persona escribió otro: queda lo que escribió, y se avisa
            rv.Vin = v; rv.VinDe = de; rv.Marca = Vin.Fabricante(v); rv.AnioModelo = Vin.Anio(v, rv.Protocolo);
            rv.Lectura.Poner("chasis", "ok", "El motor no lo da, pero salió de " + de + ". Comparalo con la cédula.");
        }
        // Lo mismo, cuando se lo oyó después de revisar o viene en una copia: antes quedaba escrito al final del detalle y nadie lo usaba. Verdadero: ahora se sabe
        public static bool ChasisOido(Revision rv, EscuchaLeida e)
        {
            if (rv == null || e == null || rv.VinDudoso || rv.Vin.Length > 0) return false; string v = e.Chasis; if (v.Length != 17) return false;
            PonerChasisHallado(rv, v, "lo que se pasan las computadoras"); Reconocer(rv); return true;
        }
        string ChasisDeOtraForma()
        {
            string pedido = elm.EsCan ? "22F190" : elm.Protocolo == 4 || elm.Protocolo == 5 ? "1A90" : ""; if (pedido.Length == 0 || elm.Es29Bits) return "";
            var rep = elm.Canal as CanalRepetido; if (rep != null && !rep.Tiene(pedido)) return "";      // las lecturas de antes no lo preguntaban
            foreach (var m in elm.Pedir(pedido, 2500)) if (m.Ecu == EcuMotor && !m.Danado && m.Datos.Length > pedido.Length / 2) { string v = LectorModulos.TextoVin(Elm.Sub(m.Datos, pedido.Length / 2, m.Datos.Length - pedido.Length / 2)); if (v.Length == 17) return v; }
            return "";
        }

        // Los contactos 3 y 11 de los Ford y los Mazda: ahí está lo que no contestó por la línea de siempre. En los de antes, el tablero y la carrocería, a 125; en los nuevos, los frenos y la dirección, a 500.
        // A qué velocidad va se sabe escuchando: el adaptador no manda nada, ni avisa que recibió. «»: no pasa nada por ahí, o este adaptador no llega
        string segundaVa;
        public string VelocidadDeLaSegunda()
        {
            if (segundaVa != null) return segundaVa; string v = ""; if (!EsStn || !elm.EsCan) return segundaVa = v;
            foreach (var r in new[] { "3y11-125", "3y11-500" })
            {
                var o = new Oyente(this, true); try { if (o.Entrar(RedAuto.Por(r)) && o.Pasa(900)) v = r.Substring(5); } finally { o.Salir(); }
                if (v.Length > 0) break;
            }
            return segundaVa = v;
        }
        void LeerSegundaLinea(Revision rv, LectorModulos lector, List<DireccionModulo> dirs, List<DatoKm> kms, HashSet<string> leidos)
        {
            var rep = elm.Canal as CanalRepetido; if (rep != null && !rep.SeGrabo("STP53")) return;
            if (!lector.Salir() || lector.AdaptadorNoPuede) return;      // el que llama vuelve a comprobar que el motor conteste, y lo dice
            bool sabe; if (SeMueve(out sabe) || !sabe) return; string va = VelocidadDeLaSegunda(); if (va.Length == 0 || !lector.PasarASegundaLinea(va)) return;
            var orden = new List<string>(OrdenModulos); orden.AddRange(LasDemas.Orden);
            foreach (var tipo in orden)
            {
                int i = rv.Modulos.FindIndex(delegate(ModuloLeido x) { return x.Tipo == tipo; }); if (i >= 0 && rv.Modulos[i].Contesto) continue;
                var d = dirs.Find(delegate(DireccionModulo x) { return x.Tipo == tipo && x.Idioma.Length == 0; }); if (d == null || d.Pide.StartsWith("7E", StringComparison.Ordinal) || (rep != null && !LasDemas.EsDeSiempre(tipo) && !rep.SeGrabo(d.Pide + ">22F190"))) continue;
                var m = lector.Tantear(d); if (!m.Contesto) continue;
                foreach (var e in m.Errores) e.Info = CodigosDb.Buscar(e.Codigo, rv.Familia); Anotar(rv, d.Pide, m, "por los contactos 3 y 11");
                if (i >= 0) rv.Modulos[i] = m; else rv.Modulos.Add(m);
                foreach (var k in kms) if (k.Pide == d.Pide) LeerKm(rv, lector, k, leidos);
                Detallar(rv, lector, m);
            }
            lector.Salir();
        }
        // Con cuántos km apareció cada falla de la computadora con la que se está hablando. Va después de leerle los km: sirven para saber qué número puede ser
        static void Detallar(Revision rv, LectorModulos lector, ModuloLeido m)
        {
            if (!m.Contesto || m.Errores.Count == 0) return; double tope = Kilometros.Anotados(rv.KmTablero);
            foreach (var k in rv.Kms) if (!k.Dudoso && !k.Descartado && k.Lugar != "falla" && !(k.Km <= tope)) tope = k.Km;
            var reg = lector.Canal as CanalRepetido; if (reg != null && reg.Dia != DateTime.MinValue) lector.Hoy = reg.Dia; lector.Detallar(m.Errores, m.Ecu, rv.Familia, tope);
        }

        // La lista propia del motor, pedida como a las demás (19 02). Puede tener guardadas fallas que la lista común (03 y 07) no muestra: en una Ranger 2013 con varias guardadas, la común decía que no había ninguna.
        // En Volkswagen las nombra con números propios: ahí solo interesan los km y la fecha. En Peugeot y Citroën tiene su propio idioma (LeerMotorPropio) y en BMW los números también son otros
        void LeerFallasMotor(Revision rv, LectorModulos lector)
        {
            rv.FallasMotor.Clear(); if (rv.Familia == "psa" || rv.Familia == "bmw") return; string ecu = EcuMotor, pide = DireccionDe(ecu); if (pide.Length == 0) return;
            if (!lector.MismaForma(pide) || !lector.Entrar(pide, ecu)) return;
            var rep = elm.Canal as CanalRepetido; if (rep != null && !rep.Tiene("19020D")) return;
            bool negada, mal; var l = lector.LeerErrores(ecu, out negada, out mal); if (l == null) return;
            var m = new ModuloLeido { Tipo = "motor", Ecu = ecu, Estado = "ok", Errores = l }; Detallar(rv, lector, m); rv.FallasMotor.AddRange(l.FindAll(delegate(ErrorModulo e) { return !double.IsNaN(e.Km); }));
            if (rv.Familia != "vw") { rv.MotorPropio = m; SumarPropias(rv, m, rv.Familia); }
        }

        // El tablero tiene que marcar lo mismo o más que la falla con más km. Las de una computadora que vino de otro auto no cuentan
        static void SumarKmDeFallas(Revision rv)
        {
            ErrorModulo peor = null; string tipo = "", ecu = "";
            foreach (var m in rv.Modulos) if (!Kilometros.OtroChasis(rv, m)) foreach (var e in m.Errores) if (peor == null ? !double.IsNaN(e.Km) : e.Km > peor.Km) { peor = e; tipo = m.Tipo; ecu = m.Ecu; }
            foreach (var e in rv.FallasMotor) if (peor == null || e.Km > peor.Km) { peor = e; tipo = "motor"; ecu = "7E8"; }
            // Ford: se vio en un solo auto. Una sola falla con más km que los del auto no alcanza para decir nada, y con varias es para preguntar, no para acusar
            bool ford = rv.Familia == "ford"; if (ford && peor != null)
            {
                double r = Kilometros.Anotados(rv.KmTablero); foreach (var k in rv.Kms) if (!k.Dudoso && !k.Descartado && !(k.Km <= r)) r = k.Km; var todas = new List<ErrorModulo>(rv.FallasMotor); foreach (var m in rv.Modulos) if (!Kilometros.OtroChasis(rv, m)) todas.AddRange(m.Errores);
                if (!double.IsNaN(r) && todas.FindAll(delegate(ErrorModulo e) { return e.Km > r + 100; }).Count == 1) return;
            }
            if (peor != null) rv.Kms.Add(new KmLeido { Lugar = "falla", De = tipo, Ecu = ecu, Km = peor.Km, Dijo = peor.Km, Fecha = peor.Fecha, Certeza = peor.SinConfirmar || ford ? "dudoso" : "probable", Ficha = "kmfalla:" + rv.Familia, Nota = peor.SinConfirmar ? "Los km que guarda cada falla salen de la base de la marca y falta confirmarlos con un auto" : "" });
        }

        // Por la línea vieja solo se puede hablar con el motor, pero en algunas marcas tiene guardados los km
        void LeerMotorViejo(Revision rv, Action<string, int> avisar)
        {
            var reg = elm.Canal as CanalRepetido;
            var kms = ModulosDb.KmDe(rv.Familia).FindAll(delegate(DatoKm k) { return LectorModulos.MismaForma(elm, k.Pide) && k.Contesta == EcuMotor; });
            if (kms.Count == 0 || (reg != null && !reg.TieneModulos)) return;
            avisar("Preguntándole al motor si tiene guardados los km (puede tardar unos 20 segundos)...", 94);
            var lector = new LectorModulos(this); var leidos = new HashSet<string>(); bool sola = false;
            try
            {
                foreach (var k in kms)
                {
                    LeerKm(rv, lector, k, leidos);
                    if (leidos.Contains(k.Lugar) || lector.DijoQueNo || rv.Kms.Exists(delegate(KmLeido x) { return x.Ficha == k.Id; })) continue;
                    // No dijo nada: hay computadoras que solo contestan si la charla empieza hablándoles a ellas. Alcanza con probarlo una vez
                    if (reg != null && !reg.SeGrabo("ATFI") && !reg.SeGrabo("ATSI")) continue;      // las lecturas de antes no lo probaban
                    if (!sola && !(sola = lector.EntrarSola(k.Pide, k.Contesta))) break;
                    LeerKm(rv, lector, k, leidos);
                }
                // Con la charla empezada con él solo, también da su propia lista de fallas (visto en un Palio, 26/12/2026)
                if (sola && rv.Familia == "fiat" && (reg == null || reg.Tiene("1800FF00")))
                {
                    var l = lector.FallasPropias(EcuMotor, "1800FF00");
                    if (l != null) { rv.MotorPropio = new ModuloLeido { Tipo = "motor", Ecu = EcuMotor, Estado = "ok", Kwp = true, Errores = l }; SumarPropias(rv, rv.MotorPropio, "fiat"); }
                }
                if (rv.Familia == "fiat" && (reg == null || reg.Tiene("1A99"))) rv.MotorProgramado = lector.FechaPropia(EcuMotor);
                rv.KmSinLeer.RemoveAll(delegate(string x) { return leidos.Contains(x); });
            }
            finally { if (!lector.Salir()) { rv.ModulosFallo = true; rv.ModulosPorque = "Después de preguntarle por los km, el motor no volvió a contestar. Desconectá y volvé a conectar."; } }
        }

        // Cuando recién se supo la marca (la eligió la persona, porque el auto no dio su chasis), se les pregunta lo que antes no se podía
        public void VolverAPreguntar(Revision rv, Action<string, int> avisar)
        {
            if (avisar == null) avisar = delegate { };
            AsegurarAdaptador();
            rv.Preguntadas = new List<Preguntada>(); rv.FallasNuevas = new List<string>(); rv.Modulos.Clear(); rv.MotorPropio = null; rv.FaltaMotorPropio = false; rv.KmSinLeer.Clear(); rv.ModulosPorque = rv.ModulosNota = ""; rv.ModulosFallo = false;
            rv.Kms.RemoveAll(delegate(KmLeido k) { return k.Lugar != "red"; }); rv.CambiosKm = null; rv.AceiteQueda = rv.KmSinCorte = double.NaN;      // eran del modelo que se creía
            rv.Lectura.Poner("computadoras", "encurso", "");
            try { LeerModulos(rv, avisar); }
            catch (AdaptadorMudo) { rv.ModulosFallo = true; rv.ModulosPorque = "El adaptador dejó de contestar mientras se les preguntaba."; }
            catch (Exception ex) { rv.ModulosFallo = true; rv.ModulosPorque = "Algo falló mientras se les preguntaba (" + ex.Message + ")."; }
            MirarSiAparecio(rv); CerrarModulos(rv, rv.Lectura);
        }

        // Se revisó con el motor en marcha: ahora está apagado, y se les pregunta a las computadoras que solo contestan así. Lo que ya se había leído queda
        public void LeerApagado(Revision rv, Action<string, int> avisar)
        {
            if (avisar == null) avisar = delegate { };
            if (!elm.EsCan && !EsRegistro) AdaptadorSucio = true; AsegurarAdaptador(); avisar("Mirando si el motor está apagado...", 90); var llave = LlaveVirtual(false);
            try
            {
            ExigirApagado();
            var antes = (Revision)rv.MemberwiseCopia(); antes.Modulos = new List<ModuloLeido>(rv.Modulos); antes.Kms = new List<KmLeido>(rv.Kms); antes.Codigos = new List<CodigoLeido>(rv.Codigos); antes.Lectura = rv.Lectura;
            VolverAPreguntar(rv, avisar); LeerAirbagSolo(rv, avisar, true); Juntar.Conservar(rv, antes); CerrarModulos(rv, rv.Lectura); avisar("Armando el resultado...", 99); Evaluador.Evaluar(rv);
            }
            finally { LlaveVirtual(llave); }
        }

        void LeerCambiosKm(Revision rv, LectorModulos lector, DireccionModulo d)
        {
            var rep = elm.Canal as CanalRepetido; if (rep != null && !rep.Tiene("220208")) return;      // las lecturas de antes no lo preguntaban
            bool igual; var km = lector.Dato("220207", d.Contesta, out igual);
            if (km == null || km.Length != 3) return;      // los tableros más nuevos dan los km en cuatro lugares y no llevan esta cuenta
            var c = new CambiosDeKm(); var x = lector.Dato("220208", d.Contesta, out igual);
            if (x == null || x.Length != 1 || !igual || x[0] == 0xFF) return;
            c.ConAparato = x[0];
            x = lector.Dato("220209", d.Contesta, out igual); if (x != null && x.Length == 1 && igual && x[0] != 0xFF) c.OtraComputadora = x[0];
            if (c.ConAparato > 0) { x = lector.Dato("222605", d.Contesta, out igual); if (x != null && x.Length == 4 && igual && x[0] == 0) { double n = x[1] * 65536 + x[2] * 256 + x[3]; if (n >= 1 && n <= 1500000) c.Antes = n; } }
            rv.CambiosKm = c;
        }

        // De cada lugar alcanza con un dato que haya llegado bien
        static void LeerKm(Revision rv, LectorModulos lector, DatoKm k, HashSet<string> leidos)
        {
            if (leidos.Contains(k.Lugar)) return; var reg = lector.Canal as CanalRepetido; if (reg != null && k.Nuevo && !reg.SeGrabo((k.Pide.Length == 8 ? k.Pide.Substring(2) : k.Pide) + ">" + k.Pedido)) return;      // las lecturas de antes no lo preguntaban
            int anio; int.TryParse(rv.AnioModelo, out anio);
            if (anio > 0 && anio < k.DesdeAnio) return;
            if (!lector.Entrar(k.Pide, k.Contesta)) { if (!lector.AdaptadorNoPuede && !rv.KmSinLeer.Contains(k.Lugar)) rv.KmSinLeer.Add(k.Lugar); return; }
            bool igual, millas; double dijo;
            var d = lector.Dato(k.Pedido, k.Contesta, out igual);
            if (d == null && !lector.DijoQueNo) d = lector.Dato(k.Pedido, k.Contesta, out igual);
            if (d == null) { if (lector.NoLlego && !rv.KmSinLeer.Contains(k.Lugar)) rv.KmSinLeer.Add(k.Lugar); return; }
            double km = k.Leer(d, out dijo, out millas);
            if (double.IsNaN(dijo) || dijo < 1) return;      // cero: hay tableros que contestan siempre cero (Renault y Dacia nuevos). No lo informa
            bool mal = double.IsNaN(km);
            bool nuevo = k.SinConfirmar(d);
            rv.Kms.Add(new KmLeido { Lugar = k.Lugar, Ecu = k.Contesta, Km = mal ? dijo : km, Dijo = dijo, Millas = millas, Dudoso = !igual, Descartado = mal, Certeza = nuevo ? "dudoso" : k.Certeza, Ficha = k.Id, Nota = nuevo ? "Lo da de una forma nueva: falta confirmarla con otro auto" : mal ? "Número que no puede ser: no se tuvo en cuenta" : millas ? "Estaba en millas" : k.Nota });
            if (!mal && igual) leidos.Add(k.Lugar);
        }

        void LeerHoras(Revision rv)
        {
            byte[] x = LeerCrudo("017F", 0x41, 0x7F), y = LeerCrudo("017F", 0x41, 0x7F); double a = Horas(x), b = Horas(y); rv.HorasMotor = Math.Abs(a - b) < 1 ? b : double.NaN;      // si falta una de las dos, tampoco
            a = Regulando(x); b = Regulando(y); rv.HorasRegulando = !double.IsNaN(rv.HorasMotor) && Math.Abs(a - b) < 1 ? b : double.NaN;
        }
        // El primer byte dice qué contadores tiene; los cuatro siguientes, los segundos en marcha de toda la vida
        public static double Horas(byte[] d)
        {
            if (d == null || d.Length < 5 || (d[0] & 1) == 0) return double.NaN;
            double s = ((double)d[1] * 16777216) + d[2] * 65536 + d[3] * 256 + d[4];
            return s >= 4294967295.0 || s < 3600 || s > 3600.0 * 60000 ? double.NaN : s / 3600;
        }
        // De esas, las que estuvo regulando: los cuatro bytes que siguen, si el primero dice que los trae. No pueden ser más que las de marcha
        public static double Regulando(byte[] d)
        {
            if (d == null || d.Length < 9 || (d[0] & 2) == 0) return double.NaN; double h = Horas(d), s = ((double)d[5] * 16777216) + d[6] * 65536 + d[7] * 256 + d[8];
            return double.IsNaN(h) || s < 3600 || s / 3600 > h ? double.NaN : s / 3600;
        }

        // "" = se puede. Nunca se le pregunta a los frenos o a la dirección con el auto andando
        string PorQueNoModulos(string familia, string marca)
        {
            if (elm.Protocolo == 0) return "No se pudo saber cómo habla este auto. Desconectá, volvé a conectar y probá otra vez.";
            if (!elm.EsCan) return ConexionVieja;
            if (familia.Length == 0) return marca.Length == 0 ? NoSeSabeLaMarca : MarcaSinLista;
            if (ModulosDb.De(familia).Count == 0 && ModulosDb.KmDe(familia).Count == 0) return MarcaSinLista;
            var c = elm.Canal as CanalRepetido;
            if (c != null && !c.TieneModulos) return "Esta lectura no tiene esa parte.";
            bool seSabe, anda = SeMueve(out seSabe);
            return anda ? SeMovia : seSabe ? "" : NoSeSabeSiEstaParado;
        }
        public const string ConexionVieja = "El motor de este auto usa una conexión vieja: por ahí solo se le puede preguntar a él.";
        public const string NoSeSabeLaMarca = "Falta saber qué auto es: elegí el modelo y la app le pregunta.";
        const string SeMovia = "El auto se estaba moviendo, y se les pregunta solo con el auto parado.";
        const string NoSeSabeSiEstaParado = "No se pudo saber si el auto estaba parado, y andando no se les pregunta.";

        // Con el contacto puesto y el motor apagado: las vueltas dan cero dos veces
        internal bool EstaApagado() { for (int i = 0; i < 2; i++) { var r = LeerPidMotor(0x0C); if (r == null || r.Valor != 0) return false; } return true; }

        // Un solo número mal leído no puede decir que anda ni que está parado: tiene que salir dos veces
        internal bool SeMueve(out bool seSabe)
        {
            seSabe = true;
            if (!Soporta(0x0D))
            {
                // Sin velocidad, solo se sabe que está parado si el motor está apagado
                var r = LeerPidMotor(0x0C); var r2 = LeerPidMotor(0x0C);
                seSabe = r != null && r2 != null && r.Valor == 0 && r2.Valor == 0;
                return false;
            }
            int si = 0, no = 0;
            for (int i = 0; i < 6 && si < 2 && no < 2; i++) { var v = LeerPidMotor(0x0D); if (v == null) continue; if (v.Valor > 0) si++; else no++; }
            seSabe = si >= 2 || no >= 2;
            return si >= 2;
        }

        static void CerrarModulos(Revision rv, CalidadLectura q)
        {
            int si = 0, raras = 0; var fr = rv.Modulos.Find(delegate(ModuloLeido m) { return m.Tipo == "frenos" && m.Contesto; }) ?? rv.Modulos.Find(delegate(ModuloLeido m) { return m.Tipo == "frenos"; });
            q.PonerParte("frenos", fr == null ? "No se llega" : fr.Estado == "ok" ? "Leído" : fr.FaltoSaludo ? "Se lee con el motor apagado" : fr.Contesto ? "Contesta, sin leer" : "No contestó");
            bool tab = rv.Kms.Exists(delegate(KmLeido k) { return k.Lugar == "tablero" && !k.Descartado; }) || rv.Modulos.Exists(delegate(ModuloLeido m) { return m.Tipo == "tablero" && m.Estado == "ok"; });
            q.PonerParte("tablero", tab ? "Leído" : rv.Modulos.Exists(delegate(ModuloLeido m) { return m.Tipo == "tablero"; }) ? "No contestó" : "No se llega");
            foreach (var m in rv.Modulos) { if (m.Estado == "ok") si++; else if (m.Estado == "nosesabe") raras++; }
            if (si + raras == 0) q.Poner("computadoras", rv.ModulosFallo || rv.Modulos.Exists(delegate(ModuloLeido m) { return m.Fallo; }) ? "dudoso" : "noinforma", rv.ModulosPorque.Length > 0 ? rv.ModulosPorque : "No se pudo hablar con ninguna.");
            else q.Poner("computadoras", rv.ModulosPorque.Length > 0 || rv.KmSinLeer.Count > 0 || rv.Modulos.Exists(delegate(ModuloLeido m) { return m.Fallo; }) ? "dudoso" : "ok", (si == 1 ? "Se leyó una" : "Se leyeron " + si) + (raras > 0 ? " y " + raras + (raras == 1 ? " contestó" : " contestaron") + " algo que no se pudo leer." : ".") + (rv.ModulosPorque.Length > 0 ? " " + rv.ModulosPorque : rv.ModulosNota.Length > 0 ? " " + rv.ModulosNota : ""));
            var n = new List<string>();
            foreach (var k in rv.Kms) if (!k.Descartado && !k.Dudoso) n.Add(k.Nombre.ToLowerInvariant());
            if (n.Count > 0 && q.Paso("km").Estado != "ok") q.Poner("km", "ok", "Los guardan: " + string.Join(", ", n.ToArray()) + ".");
            // No es lo mismo que el auto no los informe a que no se le haya podido preguntar
            else if (n.Count == 0 && q.Paso("km").Estado == "noinforma")
                q.Poner("km", "noinforma", rv.NoSeSabiaQueEra ? (rv.EsRegistro ? "Cuando se guardó no se sabía qué auto era, y no se le pudo preguntar." : "Falta preguntarle: elegí el modelo y la app se los pide.") : rv.Modulos.Count == 0 && rv.ModulosPorque.Length > 0 ? "El motor no los da, y a las demás computadoras no se les pudo preguntar." : "Se le preguntó y no los informa. Es común.");
        }

        // En la revisión el airbag se lee solo si el motor está apagado, el auto parado y se sabe bien a quién preguntarle. Si no, queda el botón para pedirlo
        void LeerAirbagSolo(Revision rv, Action<string, int> avisar, bool apagado = false)
        {
            if (rv.Airbag != null || rv.AirbagNoLlega || rv.ModulosFallo || rv.RegistroIncompleto || (rv.EnMarcha && !apagado) || !rv.Modulos.Exists(delegate(ModuloLeido m) { return m.Contesto; })) return;
            string marca = rv.MarcaAuto; var d = AirbagDe(ModulosDb.Familia(marca)); if (d == null || d.Certeza == "dudoso") return;      // sola, únicamente donde ya se comprobó en autos reales que ese es el airbag
            var rep = elm.Canal as CanalRepetido; if (rep != null && !rep.SeGrabo("ATSH" + (d.Pide.Length > 6 ? d.Pide.Substring(d.Pide.Length - 6) : d.Pide))) return;      // las lecturas de antes no le preguntaban
            try { rv.Airbag = LeerAirbag(marca, avisar); } catch (Exception) { }      // es un agregado: si no se pudo, la revisión vale igual
        }

        // ¿Se sabe por dónde preguntarle al airbag de este auto? Si no, no tiene sentido pedir que apaguen el motor
        public bool PuedeAirbag(Revision rv)
        {
            string f = ModulosDb.Familia(rv.MarcaAuto);      // no le pregunta nada al auto: la ventana lo mira seguido
            var d = AirbagDe(f); return d != null && (d.Idioma.Length == 0 || rv.Modulos.Exists(delegate(ModuloLeido m) { return m.Idioma == d.Idioma; }));      // en un idioma nuevo, solo si alguna ya lo habló
        }
        DireccionModulo AirbagDe(string familia)
        {
            var l = AirbagsDe(familia); return l.Count == 0 ? null : l[0];
        }
        // En el orden en que se prueban: primero las que tienen números como los del motor
        List<DireccionModulo> AirbagsDe(string familia)
        {
            var l = ModulosDb.De(familia, ChasisActual).FindAll(delegate(DireccionModulo x) { return x.Tipo == "airbag" && LectorModulos.MismaForma(elm, x.Pide); });
            if (l.Count == 0 && LasDemas.Mezcla(familia) && (elm.Protocolo == 6 || elm.Protocolo == 7)) l = ModulosDb.De(familia).FindAll(delegate(DireccionModulo x) { return x.Tipo == "airbag" && x.Pide.IndexOf(':') < 0; });
            if (l.Count == 0) foreach (var i in IdiomasDb.Siguen(familia, elm)) if (!i.Saluda && l.Count == 0) l = i.En.FindAll(delegate(DireccionModulo x) { return x.Tipo == "airbag"; });
            return l;
        }
        // Los errores del airbag, con el auto parado y el motor apagado. Solo se lee
        public ModuloLeido LeerAirbag(string marca, Action<string, int> avisar)
        {
            string familia = ModulosDb.Familia(marca), no = PorQueNoModulos(familia, marca ?? "");
            if (no.Length > 0) throw new Exception(no); FamiliaActual = familia;
            var d = AirbagDe(familia);
            if (d == null) throw new Exception("Todavía no sabemos preguntarle al airbag de esta marca.");
            var llave = LlaveVirtual(false);
            try
            {
            var rpm = LeerPidMotor(0x0C);
            if (rpm != null && !(rpm.Valor > 0)) rpm = LeerPidMotor(0x0C);      // dos veces: un solo cero mal leído no alcanza
            if (rpm == null) throw new Exception(NoContestaAhora);
            if (rpm.Valor > 0) throw new Exception(SigueEnMarcha);
            if (avisar != null) avisar("Leyendo las fallas del airbag...", 40);
            var lector = new LectorModulos(this) { MotorApagado = true };
            try
            {
                ModuloLeido m = null; var reg = elm.Canal as CanalRepetido;
                foreach (var x in AirbagsDe(familia))
                {
                    if (m != null && (m.Contesto || (x.Nueva && !SeLePregunto(reg, x.Pide)))) break; if (!lector.MismaForma(x.Pide) && (!lector.Salir() || !lector.PasarAOtraForma())) break;
                    m = lector.Leer(x, true); if (lector.AdaptadorNoPuede) break;
                }
                if (m == null) m = lector.Leer(d, true);
                if (lector.AdaptadorNoPuede) throw new Exception("Este adaptador no puede preguntarle al airbag: le faltan comandos (pasa con los clones baratos).");
                // En los Ford y los Mazda puede estar por los contactos 3 y 11 (un Fusion 2018)
                if (!m.Contesto && (familia == "ford" || familia == "mazda") && (reg == null || reg.SeGrabo("STP53")) && lector.Salir()) { string va = VelocidadDeLaSegunda(); if (va.Length > 0 && lector.PasarASegundaLinea(va)) { var m2 = lector.Leer(d, true); if (m2.Contesto) m = m2; } }
                foreach (var e in m.Errores) e.Info = CodigosDb.Buscar(e.Codigo, m.Idioma.Length > 0 ? m.Idioma : familia);
                return m;
            }
            finally { lector.Salir(); }      // si no se pudo dejar como estaba, queda anotado y lo próximo que se pida lo arregla primero
            }
            finally { LlaveVirtual(llave); }
        }

        // Cómo salió la última revisión, paso por paso (se va llenando mientras lee)
        public CalidadLectura Calidad;

        // La tensión en vivo: si la computadora no la informa, la mide el adaptador
        public ValorPid LeerBateria()
        {
            if (Soporta(0x42)) return LeerPidMotor(0x42);
            double v = MedirBateria();
            if (double.IsNaN(v) || v < 0 || v > 60) return null;
            int mv = (int)Math.Round(v * 1000);
            return Pids.Decodificar(0x42, new[] { (byte)(mv >> 8), (byte)(mv & 255) }, "");
        }

        public string VinLeido { get { return vinConectado; } }     // apenas se lee el chasis, la pantalla puede mostrar qué auto es

        // Se mide en el momento: entre que se conecta y se revisa pueden haber arrancado el motor
        internal double MedirBateria()
        {
            // Un punto que se pierde convierte 14.1 en 141: lo que no puede ser se mide de nuevo y, si sigue igual, no se usa
            for (int i = 0; i < 3; i++)
            {
                string t = elm.ComandoTexto("ATRV", 800);
                double v;
                if (!double.TryParse(t.Replace("V", "").Replace("v", "").Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out v) || Pids.Imposible(0x42, v)) continue;
                Voltaje = t;
                return v;
            }
            return double.NaN;
        }

        void LeerTodo(Revision rv, CalidadLectura q, Action<string, int> avisar)
        {
            q.Poner("conexion", "encurso", "");
            int reiniciosAntes = elm.Reinicios;
            avisar("Leyendo la identificación del auto (VIN)...", 5);
            q.Poner("chasis", "encurso", "");
            int i0 = elm.Pedidos.Count;
            bool vinDudoso;
            rv.Vin = LeerChasis(out vinDudoso);
            if (rv.Vin.Length == 0 && ChasisEscrito.Length == 17) { rv.Vin = ChasisEscrito; rv.VinEscrito = true; }
            if (rv.Vin.Length == 17) { rv.Marca = Vin.Fabricante(rv.Vin); rv.AnioModelo = Vin.Anio(rv.Vin, rv.Protocolo); }
            Cerrar(q, "chasis", i0);
            if ((rv.Vin.Length == 0 || rv.VinEscrito) && q.Paso("chasis").Estado == "ok") q.Poner("chasis", "noinforma", "La computadora del motor lo tiene en blanco. Pasa en muchos autos: miralo en la cédula.");
            // Se pasó el adaptador a otro auto sin desconectar (o la lista quedó a medias): se lee de nuevo qué ofrece este
            if (mapasIncompletos || EcuMotor.Length == 0 || (rv.Vin.Length > 0 && vinConectado.Length > 0 && rv.Vin != vinConectado && !rv.VinEscrito))
            {
                var m0 = elm.Pedir("0100", 5000);
                if (m0.Count > 0) LeerMapas(m0);
                if (EcuMotor.Length == 0) { Thread.Sleep(300); m0 = elm.Pedir("0100", 5000); if (m0.Count > 0) LeerMapas(m0); }
            }
            if (rv.Vin.Length > 0 && !rv.VinEscrito) vinConectado = rv.Vin;
            rv.VinDudoso = vinDudoso;
            if (vinDudoso) q.Poner("chasis", "dudoso", "Llegó distinto cada vez que se preguntó. Comparalo con la cédula.");
            if (rv.Vin.Length > 0 && (rv.Vin.Length != 17 || rv.Vin.IndexOfAny(new[] { 'I', 'O', 'Q', ' ' }) >= 0)) q.Poner("chasis", "dudoso", "Llegó, pero no tiene la forma de un número de chasis. Comparalo con la cédula.");
            var cal = LeerTextoModo9(0x04);
            if (cal.Length > 0) rv.Calibraciones.Add(cal);
            foreach (var kv in NombreEcu) rv.Computadoras.Add(kv.Key + " · " + kv.Value);

            avisar("Leyendo la batería...", 12);
            q.Poner("bateria", "encurso", "");
            i0 = elm.Pedidos.Count;
            rv.TensionBateria = MedirBateria();
            if (double.IsNaN(rv.TensionBateria)) { var v42 = Soporta(0x42) ? LeerPidMotor(0x42) : null; if (v42 != null && !Pids.Imposible(0x42, v42.Valor)) rv.TensionBateria = v42.Valor; }
            if (double.IsNaN(rv.TensionBateria)) q.Poner("bateria", "fallo", "Ni el adaptador ni el auto dieron la tensión.");
            else if (Pids.Imposible(0x42, rv.TensionBateria)) q.Poner("bateria", "dudoso", "La tensión que llegó no puede ser: tomala como mal leída.");
            else Cerrar(q, "bateria", i0);

            if (Soporta(0x1C)) { var d = LeerCrudo("011C", 0x41, 0x1C); if (d != null && d.Length > 0) rv.Norma = Pids.NormaObd(d[0]); }
            if (Soporta(0x51)) { var d = LeerCrudo("0151", 0x41, 0x51); if (d != null && d.Length > 0) rv.Combustible = Pids.TipoCombustible(d[0]); }

            rv.Sondas = LeerSondas();

            avisar("Revisando la luz de falla y los autochequeos...", 20);
            q.Poner("luz", "encurso", "");
            i0 = elm.Pedidos.Count;
            rv.Monitores = LeerMonitores();
            if (rv.Monitores != null && rv.Combustible.Length == 0) rv.Combustible = rv.Monitores.Diesel ? "Diésel" : "Nafta";
            Cerrar(q, "luz", i0);
            if (rv.Monitores == null) q.Poner("luz", "fallo", "No se sabe si está prendida. Miralo en el tablero.");

            avisar("Buscando fallas guardadas...", 32);
            q.Poner("guardados", "encurso", "");
            i0 = elm.Pedidos.Count;
            rv.Codigos.AddRange(LeerCodigos("03", "Guardado"));
            Cerrar(q, "guardados", i0);
            avisar("Buscando fallas pendientes...", 42);
            q.Poner("pendientes", "encurso", "");
            i0 = elm.Pedidos.Count;
            rv.Codigos.AddRange(LeerCodigos("07", "Pendiente"));
            Cerrar(q, "pendientes", i0);
            avisar("Buscando fallas permanentes (no se pueden borrar)...", 52);
            q.Poner("permanentes", "encurso", "");
            i0 = elm.Pedidos.Count;
            rv.Codigos.AddRange(LeerCodigos("0A", "Permanente"));
            Cerrar(q, "permanentes", i0);
            if (q.Paso("permanentes").Estado == "noinforma") q.Poner("permanentes", "noinforma", "Es normal: solo se las exigen a los autos de Estados Unidos, desde 2010.");

            // Se pregunta de nuevo por la luz: si ya no contesta (se cortó el contacto), que no haya errores no quiere decir nada
            bool alguno = ComoSalio("03") != Lectura.Leida || ComoSalio("07") != Lectura.Leida || Incompleta("03") || Incompleta("07");
            var despues = alguno ? LeerMonitores() : rv.Monitores;
            if (rv.Monitores == null && despues != null) { rv.Monitores = despues; q.Poner("luz", "ok", "Costó, pero llegó bien."); }
            rv.FaltaLeer = QueFaltaLeer(despues, rv.Codigos);
            if (rv.Monitores != null && despues == null) rv.FaltaLeer.Remove("la luz de falla");
            int cant = rv.Monitores == null ? 0 : rv.Monitores.CantidadCodigos;
            string parte = "Llegó una parte: puede haber más.";
            if (rv.FaltaLeer.Contains("las fallas guardadas"))
            {
                bool hay = rv.Codigos.Exists(delegate(CodigoLeido c) { return c.Tipo == "Guardado"; });
                q.Poner("guardados", hay ? "dudoso" : "fallo", NoSeGrabo("03") ? "Esta lectura no las tiene." : hay ? parte : cant > 0 ? "El auto avisa que tiene " + cant + ", pero no dijo cuáles." : "No llegaron. Puede haber fallas que no estás viendo.");
            }
            else if (q.Paso("guardados").Estado != "ok") q.Poner("guardados", "ok", ComoSalio("03") == Lectura.Nada ? "El auto no tiene ninguno." : "Costó, pero llegó bien.");
            if (rv.FaltaLeer.Contains("las fallas pendientes"))
            {
                bool hay = rv.Codigos.Exists(delegate(CodigoLeido c) { return c.Tipo == "Pendiente"; });
                q.Poner("pendientes", hay ? "dudoso" : "fallo", NoSeGrabo("07") ? "Esta lectura no las tiene." : hay ? parte : "No llegaron. Puede haber una falla nueva que no estás viendo.");
            }
            if (rv.FaltaLeer.Contains("las fallas permanentes")) q.Poner("permanentes", "fallo", "No llegaron. Sirven para saber si borraron las fallas.");
            rv.RegistroIncompleto = NoSeGrabo("03") || NoSeGrabo("07") || NoSeGrabo("0101");
            if (ComoSalio("07") == Lectura.Nada) rv.NoSoportado.Add("Fallas pendientes");
            if (ComoSalio("0A") == Lectura.Nada) rv.NoSoportado.Add("Fallas permanentes");

            avisar("Leyendo los contadores desde el último borrado...", 62);
            q.Poner("contadores", "encurso", "");
            i0 = elm.Pedidos.Count;
            rv.KmDesdeBorrado = Leer(0x31);
            rv.ArranquesDesdeBorrado = Leer(0x30);
            rv.MinutosDesdeBorrado = Leer(0x4E);
            rv.KmConLuz = Leer(0x21);
            rv.MinutosConLuz = Leer(0x4D);
            Cerrar(q, "contadores", i0);
            if (mapasIncompletos) q.Poner("contadores", "fallo", "El auto no terminó de decir qué datos ofrece: no se sabe si los tiene.");

            avisar("Preguntando cuántas veces arrancó el motor...", 69);
            LeerArranques(rv);

            avisar("Buscando el odómetro (no todos los autos lo informan)...", 72);
            q.Poner("km", "encurso", "");
            i0 = elm.Pedidos.Count;
            rv.Odometro = Leer(0xA6);
            if (double.IsNaN(rv.Odometro))
            {
                // Algunos autos no lo anuncian como soportado pero igual contestan
                var o = LeerPidMotor(0xA6);
                if (o != null) rv.Odometro = o.Valor;
            }
            if (rv.Odometro < 1 || rv.Odometro > 1500000) rv.Odometro = double.NaN;      // cero o todo lleno: no lo tiene cargado
            Cerrar(q, "km", i0);

            avisar("Mirando la foto del momento de la falla...", 80);
            if (Soporta(0x02) || HayGuardados(rv)) { try { rv.Foto = LeerFoto(); } catch (AdaptadorMudo) { throw; } catch { } }

            avisar("Leyendo los resultados de los autochequeos (fallas de encendido, catalizador, sondas)...", 84);
            q.Poner("autochequeos", "encurso", "");
            i0 = elm.Pedidos.Count;
            try { rv.Modo06 = LeerModo06(); Cerrar(q, "autochequeos", i0); }
            catch (AdaptadorMudo) { throw; }
            catch { q.Poner("autochequeos", "fallo", "La respuesta no se pudo entender."); }

            avisar("Leyendo temperatura, mezcla y otros datos...", 90);
            LeerAhora(rv, q); try { LeerAlLlegar(rv); } catch (AdaptadorMudo) { throw; } catch (Exception) { }
            foreach (var n in new[] { new KeyValuePair<int, string>(0x31, "Km desde el borrado"), new KeyValuePair<int, string>(0xA6, "Odómetro"), new KeyValuePair<int, string>(0x21, "Km con la luz de falla"), new KeyValuePair<int, string>(0x30, "Arranques desde el borrado") })
                if (!Soporta(n.Key) && (n.Key != 0xA6 || double.IsNaN(rv.Odometro))) rv.NoSoportado.Add(n.Value);

            // La conexión se juzga al final, por cómo anduvo en toda la revisión
            var tropiezos = new HashSet<string>();
            bool lenta = false;
            foreach (var p in elm.Pedidos) { if (p.Repetida || p.Danada || p.Como == Lectura.Fallo) tropiezos.Add(p.Pedido); lenta |= p.Lenta; }
            if (tropiezos.Count >= 4) q.Poner("conexion", "dudoso", "Con cortes: " + tropiezos.Count + " datos llegaron mal o hubo que pedirlos de nuevo. Los demás también pueden tener errores.");
            else q.Poner("conexion", "ok", (tropiezos.Count > 0 ? "Estable, con algún tropiezo." : lenta ? "Estable, aunque el auto contesta lento." : "Estable.") + (elm.Reinicios > reiniciosAntes ? " El adaptador se reinició (suele pasar al arrancar) y siguió bien." : "") + (PosibleClon ? " Ojo: el adaptador parece un clon barato y puede cortar respuestas largas." : ""));
        }

        static readonly int[] SoloEnMarcha = { 0x04, 0x0B, 0x0F, 0x10, 0x11, 0x0E };
        // Cómo está el motor en este momento: temperatura, vueltas, mezcla, carga...
        void LeerAhora(Revision rv, CalidadLectura q)
        {
            rv.Instantaneos = new List<ValorPid>(); rv.MezclaB1 = rv.MezclaB2 = rv.MezclaFria = double.NaN; rv.MezclaRara = false; rv.MezclaPorque = ""; rv.FaltaLeer.Remove("los datos del motor");
            q.Poner("motor", "encurso", "");
            int i0 = elm.Pedidos.Count;
            var raros = new List<string>();
            foreach (int pid in new[] { 0x05, 0x0C, 0x0D, 0x1F, 0x06, 0x07, 0x08, 0x09, 0x42, 0x2F, 0x5C, 0x46, 0x04, 0x0B, 0x0F, 0x10, 0x11, 0x0E })
            {
                if (!Soporta(pid)) continue;
                // Estos solo dicen algo con el motor en marcha, y las lecturas de antes no los preguntaban
                if (Array.IndexOf(SoloEnMarcha, pid) >= 0 && (!rv.EnMarcha || NoSeGrabo("01" + pid.ToString("X2")))) continue;
                if (pid >= 0x06 && pid <= 0x09 && rv.Instantaneos.Exists(delegate(ValorPid x) { return x.Pid == 0x0C && x.Valor < 300; })) continue;      // con el motor apagado, la mezcla da cualquier cosa
                var v = LeerPidMotor(pid);
                if (v == null) continue;
                if (pid >= 0x06 && pid <= 0x09 && Pids.Imposible(pid, v.Valor)) { rv.MezclaRara = true; continue; }      // hay autos que la dan en otra escala: no se muestra ni se juzga
                // Un motor recalentado es grave: se pregunta de nuevo antes de decirlo
                if (pid == 0x05 && v.Valor > 105) { var otra = LeerPidMotor(pid); if (otra != null && Math.Abs(otra.Valor - v.Valor) > 5) { var tercera = LeerPidMotor(pid); v = tercera ?? otra; } }
                rv.Instantaneos.Add(v);
                if (pid == 0x0C)
                {
                    // La batería se juzga según si el motor está en marcha: se mide junto con las vueltas
                    double b = MedirBateria();
                    if (!double.IsNaN(b)) rv.TensionBateria = b;
                }
                if (Pids.Imposible(pid, v.Valor)) raros.Add(v.Nombre + " (" + v.Texto + ")");
            }
            Cerrar(q, "motor", i0);
            MedirCarga(rv);
            LeerMezcla(rv);
            if (q.Paso("motor").Estado == "fallo") rv.FaltaLeer.Add("los datos del motor");
            if (raros.Count > 0)
            {
                string antes = q.Paso("motor").Estado == "ok" ? "" : q.Paso("motor").Detalle + " ";
                q.Poner("motor", "dudoso", antes + "Valor imposible: " + string.Join(", ", raros.ToArray()) + ". Puede ser el sensor o la lectura.");
            }
        }

        // Si con el motor en marcha dio poco, se mide varias veces y vale la más alta
        void MedirCarga(Revision rv)
        {
            rv.MedidasCarga = 0; if (!rv.EnMarcha || double.IsNaN(rv.TensionBateria)) return; rv.MedidasCarga = 1; if (rv.TensionBateria >= Limites.BateriaMin) return;
            var rep = elm.Canal as CanalRepetido; if (rep != null) { foreach (double x in rep.Cargas) { rv.MedidasCarga++; rv.TensionBateria = Math.Max(rv.TensionBateria, x); } return; }
            for (int i = 0; i < 6 && rv.TensionBateria < Limites.BateriaMin; i++) { if (Virtual == null) Thread.Sleep(900); double b = MedirBateria(); if (double.IsNaN(b)) continue; rv.MedidasCarga++; rv.TensionBateria = Math.Max(rv.TensionBateria, b); }
        }

        public const string SigueApagado = "El motor sigue apagado. Arrancalo, dejalo regulando y probá de nuevo.";
        // Después de revisar en contacto, con el motor recién arrancado: se mide solo lo que cambia. Los frenos, el tablero y el airbag, que se leen con el motor apagado, quedan como estaban
        public void SumarMotor(Revision rv, Action<string, int> avisar)
        {
            if (avisar == null) avisar = delegate { };
            var rep = elm.Canal as CanalRepetido; if (rep != null) rep.IrAlMotorPrendido(); else if (!elm.EsCan) AdaptadorSucio = true;      // en la línea vieja, el arranque suele cortar la charla: se saluda de nuevo
            AsegurarAdaptador(); LlaveVirtual(true);
            var q = rv.Lectura; var antes = (Revision)rv.MemberwiseCopia(); elm.Pedidos = new List<PedidoHecho>();
            try
            {
                avisar("Mirando si el motor está en marcha...", 5);
                int si = 0, no = 0; for (int i = 0; i < 4 && si < 2 && no < 2; i++) { var r = LeerPidMotor(0x0C); if (r != null) { if (r.Valor > 300) si++; else no++; } else if (rep == null) AdaptadorSucio = true; }
                if (si < 2) throw new Exception(no > 0 ? SigueApagado : NoContestaAhora);
                avisar("Buscando si apareció alguna falla...", 20);
                var mon = LeerMonitores(); var l = new List<CodigoLeido>(LeerCodigos("03", "Guardado")); l.AddRange(LeerCodigos("07", "Pendiente"));
                // Solo si llegó todo bien: si no, vale lo de recién
                if (mon != null && QueFaltaLeer(mon, l).Count == 0) { rv.Monitores = mon; l.AddRange(rv.Codigos.FindAll(delegate(CodigoLeido c) { return c.Tipo == "Permanente" || (c.Tipo == CodigoLeido.DeLaMarca && !l.Exists(delegate(CodigoLeido x) { return x.Codigo == c.Codigo; })); })); rv.Codigos = l; }
                avisar("Midiendo la mezcla, la carga y la temperatura...", 50);
                if (!antes.EnMarcha) rv.TensionApagado = antes.TensionBateria;
                LeerAhora(rv, q);
                if (!rv.EnMarcha) throw new Exception(SigueApagado);
                if (rv.Familia == "psa") try { avisar("Oyendo si alguna computadora avisa algo...", 90); var oi = EscucharKm(rv.Familia); if (oi.Estado == "ok" && (rep == null || rep.SeGrabo("STFPA50D,7FF"))) PonerRed(rv, oi); } catch (AdaptadorMudo) { throw; } catch { }      // el aceite, el ABS y la dirección solo dicen algo con el motor en marcha
            }
            catch { rv.VolverA(antes); throw; }
            finally { elm.Pedidos = null; }
            rv.SumoMotor = DateTime.Now;
            avisar("Armando el resultado...", 97); Evaluador.Evaluar(rv);
        }

        // La corrección de mezcla solo dice algo con el motor en marcha, caliente y regulando. Va y viene todo el tiempo: se promedia.
        void LeerMezcla(Revision rv)
        {
            double rpm = double.NaN, temp = double.NaN, seg = double.NaN;
            foreach (var v in rv.Instantaneos) { if (v.Pid == 0x0C) rpm = v.Valor; else if (v.Pid == 0x05) temp = v.Valor; else if (v.Pid == 0x1F) seg = v.Valor; }
            if (rv.Combustible == "Diésel") { rv.MezclaPorque = "En los diésel no se aplica"; return; }
            if (!Soporta(0x06) && !Soporta(0x07)) { rv.MezclaPorque = "El auto no informa la corrección de mezcla"; return; }
            if (double.IsNaN(rpm) || rpm < 300) { rv.MezclaPorque = "Se mide con el motor en marcha"; return; }
            if (rv.MezclaRara) { rv.MezclaPorque = OtraEscala; return; }
            bool frio = double.IsNaN(temp) ? !(seg > 300) : temp < 70;
            if (frio) rv.MezclaPorque = "El motor todavía está frío: revisá de nuevo cuando caliente";
            if (Soporta(0x03))
            {
                var d = LeerCrudo("0103", 0x41, 0x03);      // 2: regulando con la sonda; 16: igual, con una falla
                var rep = elm.Canal as CanalRepetido; if (rep != null && !rep.VioEnMarcha("0103")) d = null;      // en las copias de antes no se preguntó con el motor prendido
                if (d != null && d.Length > 0 && d[0] != 2 && d[0] != 16) { if (!frio) rv.MezclaPorque = "El motor no estaba regulando la mezcla en ese momento"; return; }
                if (frio && d != null && d.Length > 0) rv.MezclaFria = Promedio(0x07, 3);
            }
            if (frio) return;
            rv.MezclaB1 = PromedioMezcla(0x06, 0x07);
            rv.MezclaB2 = PromedioMezcla(0x08, 0x09);
            if (Math.Abs(rv.MezclaB1) > 60 || Math.Abs(rv.MezclaB2) > 60) { rv.MezclaB1 = rv.MezclaB2 = double.NaN; rv.MezclaPorque = OtraEscala; return; }
            if (double.IsNaN(rv.MezclaB1)) rv.MezclaPorque = "No llegó la corrección de mezcla";
        }

        const string OtraEscala = "Este auto la da de una forma que la app todavía no entiende";
        double PromedioMezcla(int corto, int largo)
        {
            double c = Promedio(corto, 6), l = Promedio(largo, 3);
            if (double.IsNaN(c) && double.IsNaN(l)) return double.NaN;
            return (double.IsNaN(c) ? 0 : c) + (double.IsNaN(l) ? 0 : l);
        }

        double Promedio(int pid, int veces)
        {
            if (!Soporta(pid)) return double.NaN;
            var l = new List<double>();
            for (int i = 0; i < veces; i++) { var v = LeerPidMotor(pid); if (v == null) break; l.Add(v.Valor); }
            if (l.Count == 0) return double.NaN;
            // El más alto y el más bajo no se cuentan: uno solo mal leído no puede torcer el resultado
            l.Sort();
            if (l.Count > 2) { l.RemoveAt(l.Count - 1); l.RemoveAt(0); }
            double suma = 0; foreach (double x in l) suma += x;
            return suma / l.Count;
        }

        // Cierra un paso mirando cómo salieron sus pedidos (de cada uno vale el último intento)
        void Cerrar(CalidadLectura q, string id, int desde)
        {
            var ultimos = new Dictionary<string, PedidoHecho>();
            var orden = new List<string>();
            bool costo = false;
            for (int i = desde; i < elm.Pedidos.Count; i++)
            {
                var p = elm.Pedidos[i];
                if (!ultimos.ContainsKey(p.Pedido)) orden.Add(p.Pedido); else if (ultimos[p.Pedido].Como != Lectura.Leida && p.Como == Lectura.Leida) costo = true;
                if (p.Lenta || p.Repetida) costo = true;
                ultimos[p.Pedido] = p;
            }
            var noLlego = new List<string>();
            var danados = new List<string>();
            int leidos = 0, fallos = 0, danos = 0, ajenas = 0;
            foreach (var k in orden)
            {
                var p = ultimos[k];
                string nombre = NombreDe(k);
                int pid = k.Length == 4 && k.StartsWith("01", StringComparison.Ordinal) ? Convert.ToInt32(k.Substring(2), 16) : -1;
                bool prometido = pid >= 0 && Soporta(pid);   // el auto dice que lo tiene
                if (p.Como == Lectura.Fallo || (p.Como == Lectura.Nada && prometido)) { fallos++; if (p.Ajena) ajenas++; if (nombre.Length > 0) noLlego.Add(nombre); }
                else if (p.Como == Lectura.Leida) { leidos++; if (p.Danada) { danos++; if (nombre.Length > 0) danados.Add(nombre); } }
            }
            string det = "";
            if (fallos > 0 && ajenas == fallos && leidos == 0) det = "El auto contestó, pero de una forma que la app no entiende.";
            else if (fallos > 0) det = noLlego.Count > 0 && orden.Count > 1 ? "No llegó: " + string.Join(", ", noLlego.ToArray()) + "." : leidos > 0 ? "Una parte no llegó." : "No llegó.";
            if (danos > 0) det += (det.Length > 0 ? " " : "") + (danados.Count > 0 && orden.Count > 1 ? "Llegó dañado: " + string.Join(", ", danados.ToArray()) + ". Puede estar mal." : "Llegó dañado o incompleto. Puede estar mal.");
            if (fallos > 0) q.Poner(id, leidos > 0 ? "dudoso" : "fallo", det);
            else if (danos > 0) q.Poner(id, "dudoso", det);
            else if (leidos == 0 && id != "bateria") q.Poner(id, "noinforma", "Este auto no lo informa. Es normal, no es una falla.");
            else q.Poner(id, "ok", costo ? "Costó, pero llegó bien." : "");
        }

        static string NombreDe(string pedido)
        {
            DefPid d;
            if (pedido.Length == 4 && pedido.StartsWith("01", StringComparison.Ordinal) && Pids.Tabla.TryGetValue(Convert.ToInt32(pedido.Substring(2), 16), out d)) return d.Nombre.ToLowerInvariant();
            return "";
        }

        public static void Reconocer(Revision rv)
        {
            int cilLeidos = 0;
            foreach (var p6 in rv.Modo06) if (p6.Cilindro > cilLeidos) cilLeidos = p6.Cilindro;
            string comb = rv.Combustible == "Diésel" ? "diesel" : rv.Combustible == "Nafta" ? "nafta" : "";
            try { rv.Auto = Modelos.Reconocer(rv.Vin, rv.Patente, rv.Marca, rv.AnioModelo, comb, cilLeidos, rv.Calibraciones.Count > 0 ? rv.Calibraciones[0] : "", rv.PiezasPsa); } catch { }
            if (rv.AnioCopia.Length > 0 && rv.Auto.Reconocido && rv.Auto.Anio.Length == 0) rv.Auto.Anio = rv.AnioCopia;
            PonerMotorDicho(rv);
        }
        // El motor que dijo la persona charlando con Claude. Vale solo si es uno de los que puede llevar ese modelo: si no, se deja lo que había
        internal static void PonerMotorDicho(Revision rv)
        {
            var a = rv.Auto; if (rv.MotorDicho.Length == 0 || a == null || a.Motor.Length > 0 || !a.MotoresPosibles.Contains(rv.MotorDicho)) return;
            a.Motor = rv.MotorDicho; a.MotoresPosibles.Clear(); a.MotoresPosibles.Add(rv.MotorDicho);
            foreach (var m in Modelos.MotoresDe(a.Marca, a.Modelo)) if (m.Texto == rv.MotorDicho && a.Cilindros == 0 && m.Cilindros > 0) { a.Cilindros = m.Cilindros; a.Disposicion = m.Disposicion; a.ComoCilindros = "según el modelo"; }
        }

        static bool HayGuardados(Revision rv)
        {
            foreach (var c in rv.Codigos) if (c.Tipo == "Guardado") return true;
            return false;
        }

        double Leer(int pid)
        {
            if (!Soporta(pid)) return double.NaN;
            var v = LeerPidMotor(pid);
            return v == null ? double.NaN : v.Valor;
        }

        public void Dispose()
        {
            if (Conectado) elm.Despedirse();
            try { elm.Canal.Dispose(); } catch { }
            Conectado = false;
        }
    }

    // Datos que se sacan del VIN sin internet (fabricante por las 3 primeras letras y año por la letra 10)
    public static class Vin
    {
        static readonly Dictionary<string, string> Wmi = new Dictionary<string, string>
        {
            {"8AW","Volkswagen (Argentina)"},{"9BW","Volkswagen (Brasil)"},{"WVW","Volkswagen"},{"WV1","Volkswagen comerciales"},{"WV2","Volkswagen comerciales"},{"3VW","Volkswagen (México)"},
            {"8AJ","Toyota (Argentina)"},{"9BR","Toyota (Brasil)"},{"JTD","Toyota"},{"JTE","Toyota"},{"JTM","Toyota"},{"JTN","Toyota"},{"MR0","Toyota (Tailandia)"},{"MR2","Toyota (Tailandia)"},{"AHT","Toyota (Sudáfrica)"},
            {"8AP","Fiat (Argentina)"},{"9BD","Fiat (Brasil)"},{"ZFA","Fiat"},{"988","Jeep (Brasil)"},{"1C4","Jeep / Chrysler"},{"ZAC","Jeep (Italia)"},
            {"8AF","Ford (Argentina)"},{"9BF","Ford (Brasil)"},{"WF0","Ford (Alemania)"},{"1FA","Ford"},{"1FT","Ford camionetas"},{"MPB","Ford (Tailandia)"},{"6FP","Ford (Australia)"},
            {"8AG","Chevrolet (Argentina)"},{"9BG","Chevrolet (Brasil)"},{"KL1","Chevrolet (Corea)"},{"3GN","Chevrolet (México)"},{"1G1","Chevrolet"},
            {"8A1","Renault (Argentina)"},{"93Y","Renault (Brasil)"},{"VF1","Renault (Francia)"},{"VF6","Renault camiones"},
            {"8AD","Peugeot (Argentina)"},{"936","Peugeot (Brasil)"},{"VF3","Peugeot (Francia)"},{"8BC","Citroën (Argentina)"},{"935","Citroën (Brasil)"},{"VF7","Citroën (Francia)"},
            {"94D","Nissan (Brasil)"},{"8AN","Nissan (Argentina)"},{"3N1","Nissan (México)"},{"JN1","Nissan"},{"VNV","Nissan (Francia)"},
            {"93H","Honda (Brasil)"},{"JHM","Honda"},{"SHH","Honda (Reino Unido)"},
            {"WBA","BMW"},{"WBS","BMW M"},{"WBX","BMW SUV"},{"WMW","MINI"},{"WDB","Mercedes-Benz"},{"WDD","Mercedes-Benz"},{"WDC","Mercedes-Benz SUV"},{"W1K","Mercedes-Benz"},{"W1N","Mercedes-Benz SUV"},{"8AC","Mercedes-Benz (Argentina)"},
            {"WAU","Audi"},{"WUA","Audi"},{"TRU","Audi (Hungría)"},{"KMH","Hyundai"},{"KNA","Kia"},{"KNB","Kia"},{"9BH","Hyundai (Brasil)"},{"JM1","Mazda"},{"JS3","Suzuki"},{"JMB","Mitsubishi"},{"JA3","Mitsubishi"},
            {"LSV","Volkswagen (China)"},{"LVS","Ford (China)"},{"LJ1","JAC"},{"LB3","Geely"},{"LVV","Chery"},{"LGW","Great Wall / Haval"},{"LS5","Changan"},{"LRW","Tesla (China)"},{"5YJ","Tesla"},
            // Agregados en la 0.9 (lista WMI de Wikibooks, leída el 23/12/2026)
            {"3FA","Ford (México)"},{"3FE","Ford (México)"},{"2FA","Ford"},{"NM0","Ford (Turquía)"},{"VS6","Ford (España)"},{"MAJ","Ford (India)"},
            {"3G1","Chevrolet (México)"},{"3GC","Chevrolet (México)"},{"1GC","Chevrolet"},{"8GG","Chevrolet (Chile)"},
            {"3N8","Nissan (México)"},{"3N6","Nissan (México)"},{"1N4","Nissan"},{"1N6","Nissan"},{"5N1","Nissan"},{"JN8","Nissan"},{"SJN","Nissan (Reino Unido)"},{"MNT","Nissan (Tailandia)"},
            {"4T1","Toyota"},{"5TD","Toyota"},{"5TF","Toyota"},{"3TM","Toyota (México)"},{"2T1","Toyota"},{"SB1","Toyota (Reino Unido)"},{"NMT","Toyota (Turquía)"},{"VNK","Toyota (Francia)"},
            {"1HG","Honda"},{"2HG","Honda"},{"19X","Honda"},{"3HG","Honda (México)"},{"WVG","Volkswagen"},{"1VW","Volkswagen"},{"3VV","Volkswagen (México)"},{"93U","Audi (Brasil)"},
            {"UU1","Dacia"},{"9FB","Renault (Colombia)"},{"8AE","Peugeot (Argentina)"},{"VS7","Citroën (España)"},{"8AK","Suzuki (Argentina)"},{"93X","Mitsubishi (Brasil)"},
            // Agregados en la 0.19 (la misma lista, leída el 25/12/2026)
            {"JF1","Subaru"},{"JF2","Subaru"},{"4S3","Subaru"},{"4S4","Subaru"},{"LSJ","MG"},{"KND","Kia"},{"3KP","Kia / Hyundai (México)"},{"U5Y","Kia (Eslovaquia)"},{"U6Y","Kia (Eslovaquia)"},
            {"MAL","Hyundai (India)"},{"TMA","Hyundai (República Checa)"},{"NLH","Hyundai (Turquía)"},{"MMA","Mitsubishi (Tailandia)"},{"MMB","Mitsubishi (Tailandia)"},{"MMC","Mitsubishi (Tailandia)"},{"JMY","Mitsubishi"},
            {"1C6","RAM / Dodge"},{"3C6","RAM / Dodge (México)"},{"3C4","Dodge / Fiat (México)"},{"3D4","Dodge"},{"1J4","Jeep"},{"1J8","Jeep"},{"98M","BMW (Brasil)"},{"3MW","BMW (México)"},{"WBY","BMW"},
            {"TSM","Suzuki (Hungría)"},{"MA3","Suzuki (India)"},{"1GN","Chevrolet"},{"2GN","Chevrolet"},{"2GC","Chevrolet"},{"1GT","GMC"},{"3GT","GMC"},{"98R","Chery (Brasil)"},{"9UJ","Chery (Uruguay)"},{"LVT","Chery"},
            {"VR1","DS"},{"W1V","Mercedes-Benz"},{"WDF","Mercedes-Benz"},{"VSA","Mercedes-Benz (España)"},{"4JG","Mercedes-Benz SUV"},{"93R","Toyota (Brasil)"},{"JMZ","Mazda"},{"3MZ","Mazda (México)"},{"3MD","Mazda (México)"},{"3MV","Mazda (México)"},
            {"MNA","Ford (Tailandia)"},{"MNB","Ford (Tailandia)"},{"MNC","Ford (Tailandia)"},{"8AT","Iveco (Argentina)"},
            {"YV1","Volvo"},{"SAL","Land Rover"},{"SAJ","Jaguar"},{"ZAR","Alfa Romeo"},{"VSS","SEAT"},{"TMB","Škoda"},{"VR3","Peugeot (nuevo)"},{"VR7","Citroën (nuevo)"},{"9BM","Mercedes-Benz (Brasil)"}
        };

        // Los demás, de la lista que va con la app (fabricantes.tsv)
        static readonly Dictionary<string, string> mas = new Dictionary<string, string>();
        public static int Fabricantes { get { return Wmi.Count + mas.Count; } }
        public static void Cargar(string carpeta)
        {
            mas.Clear(); string f = Path.Combine(carpeta, "fabricantes.tsv"); if (!File.Exists(f)) return;
            foreach (var l in File.ReadAllLines(f, Encoding.UTF8)) { var p = l.Split('\t'); if (p.Length >= 2 && p[0].Length == 3 && !Wmi.ContainsKey(p[0])) mas[p[0]] = p[1]; }
        }

        public static string Fabricante(string vin)
        {
            if (vin == null || vin.Length < 3) return "";
            string n;
            if (Wmi.TryGetValue(vin.Substring(0, 3).ToUpperInvariant(), out n) || mas.TryGetValue(vin.Substring(0, 3).ToUpperInvariant(), out n)) return n;
            if (Wmi.TryGetValue(vin.Substring(0, 2).ToUpperInvariant() + "0", out n)) return n;
            return "";
        }

        public static string Anio(string vin) { return Anio(vin, "", DateTime.Now); }
        // protocolo: cómo habla el motor de este auto, si se sabe. Sirve para no confundir uno de los 90 con uno nuevo
        public static string Anio(string vin, string protocolo) { return Anio(vin, protocolo, DateTime.Now); }
        public static string Anio(string vin, string protocolo, DateTime hoy)
        {
            if (vin == null || vin.Length < 10) return "";
            const string letras = "ABCDEFGHJKLMNPRSTVWXY123456789";
            int i = letras.IndexOf(char.ToUpperInvariant(vin[9]));
            if (i < 0) return "";
            int a = 1980 + i;
            // La letra se repite cada 30 años: la V es 1997 y también 2027. Sin saber más, el último que ya llegó
            while (a + 30 <= hoy.Year) a += 30;
            string p = protocolo ?? "";
            // La red CAN se usa para esto desde los 2000: con ella, uno de los 90 es en realidad el modelo del año que viene. Y por la línea vieja no puede ser casi nuevo
            if (p.IndexOf("CAN", StringComparison.Ordinal) >= 0) { if (a <= 2000 && a + 30 <= hoy.Year + 1) a += 30; }
            else if (p.Length > 0 && p != "Desconocido" && a >= 2024) a -= 30;
            return a.ToString();
        }
    }
}

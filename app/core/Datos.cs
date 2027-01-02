// MCKAY CARSCAN - Datos: base de códigos en español, semáforo de la revisión, historial e informe
// Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE).
// Base de códigos: OBDex (github.com/foerbsnavi/OBDex, CC0 1.0), traducida al español.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace McKayCarScan
{
    public class InfoCodigo
    {
        public string Codigo;
        public string Titulo = "";
        public string Gravedad = "atencion";   // solo se usa en la carrocería de los Fiat viejos: en las demás, el color lo da cómo está la falla en el auto
        public bool ModoEmergencia;
        public string QueEs = "";
        public string Frase = "";               // lo mismo, en una frase sencilla
        public List<string> Causas = new List<string>();
        public List<string> Sintomas = new List<string>();
        public string Mecanico = "";
        public bool Conocido;
        public string Familia = "", Boletines = "", Confirmado = "";   // solo en los códigos propios de una marca
    }

    public static class CodigosDb
    {
        static readonly Dictionary<string, InfoCodigo> tabla = new Dictionary<string, InfoCodigo>(StringComparer.OrdinalIgnoreCase);
        static readonly Dictionary<string, InfoCodigo> marcas = new Dictionary<string, InfoCodigo>(StringComparer.OrdinalIgnoreCase);   // "vw|C101A"
        public static int Cantidad { get { return tabla.Count; } }
        public static int CantidadDeMarca { get { return marcas.Count; } }
        public static int ConDetalle;

        public static void Cargar(string carpeta)
        {
            tabla.Clear(); marcas.Clear();
            ConDetalle = 0;
            string f = Path.Combine(carpeta, "codigos.tsv");
            if (File.Exists(f))
            {
                foreach (var l in File.ReadAllLines(f, Encoding.UTF8))
                {
                    var p = l.Split('\t');
                    if (p.Length < 2 || p[0].StartsWith("#")) continue;
                    var i = new InfoCodigo { Codigo = p[0], Titulo = p[1], Conocido = true };
                    if (p.Length > 2 && p[2].Length > 0) i.Gravedad = p[2];
                    if (p.Length > 4) i.ModoEmergencia = p[4] == "1";
                    tabla[i.Codigo] = i;
                }
            }
            string d = Path.Combine(carpeta, "detalle.tsv");
            if (File.Exists(d))
            {
                foreach (var l in File.ReadAllLines(d, Encoding.UTF8))
                {
                    var p = l.Split('\t');
                    if (p.Length < 5 || p[0].StartsWith("#")) continue;
                    InfoCodigo i;
                    if (!tabla.TryGetValue(p[0], out i)) { i = new InfoCodigo { Codigo = p[0], Conocido = true }; tabla[p[0]] = i; }
                    i.QueEs = p[1];
                    i.Causas = Lista(p[2]);
                    i.Sintomas = Lista(p[3]);
                    i.Mecanico = p[4];
                    ConDetalle++;
                }
            }
            string fr = Path.Combine(carpeta, "frases.tsv");
            if (File.Exists(fr))
                foreach (var l in File.ReadAllLines(fr, Encoding.UTF8))
                {
                    var p = l.Split('\t'); InfoCodigo i;
                    if (p.Length > 1 && !p[0].StartsWith("#", StringComparison.Ordinal) && tabla.TryGetValue(p[0], out i)) i.Frase = p[1];
                }
            CargarMarcas(Path.Combine(carpeta, "codigos-marca.tsv")); CargarMarcas(Path.Combine(carpeta, "codigos-gmlan.tsv")); CargarFiat50(Path.Combine(carpeta, "codigos-fiat50.tsv")); CargarFord(Path.Combine(carpeta, "codigos-ford.tsv")); CodigosPsa.Cargar(Path.Combine(carpeta, "codigos-psa.tsv"));
        }

        // Los de la carrocería de los Fiat que se lee por la red de 50 (Palio, Siena): son otros que los de los Fiat nuevos, y van con su propia familia
        static void CargarFiat50(string f)
        {
            if (!File.Exists(f)) return;
            foreach (var l in File.ReadAllLines(f, Encoding.UTF8))
            {
                var p = l.Split('\t'); if (p.Length < 5 || p[0].StartsWith("#", StringComparison.Ordinal)) continue;
                marcas["fiat50|" + p[0]] = new InfoCodigo { Codigo = p[0], Titulo = p[1], Gravedad = p[2], Frase = p[3], Conocido = true, Familia = "fiat50", Confirmado = p[4],
                    QueEs = (p[4] == "palio" ? "Se vio en un Fiat Palio leído con esta app." : "El significado sale de la carrocería de otro Fiat (el Ducato) que contesta igual: falta confirmarlo en este modelo.") };
            }
        }

        // Los de la carrocería y la red de los Ford de 2011 en adelante (ver CodigosFord)
        static void CargarFord(string f)
        {
            if (!File.Exists(f)) return;
            foreach (var l in File.ReadAllLines(f, Encoding.UTF8))
            {
                var p = l.Split('\t'); if (p.Length < 5 || p[0].StartsWith("#", StringComparison.Ordinal)) continue;
                marcas[CodigosFord.Familia + "|" + p[0]] = new InfoCodigo { Codigo = p[0], Titulo = p[1], Gravedad = p[2], Frase = p[3], Conocido = true, Familia = CodigosFord.Familia, Confirmado = p[4], QueEs = "Es un código propio de Ford. El significado sale de sus manuales de taller." };
            }
        }

        static void CargarMarcas(string f)
        {
            if (!File.Exists(f)) return;
            foreach (var l in File.ReadAllLines(f, Encoding.UTF8))
            {
                var p = l.Split('\t');
                if (p.Length < 7 || p[0].StartsWith("#", StringComparison.Ordinal)) continue;
                marcas[p[0] + "|" + p[1]] = new InfoCodigo { Codigo = p[1], Titulo = p[2], Gravedad = p[3], Conocido = true, Familia = p[0], Confirmado = p[5], Boletines = p[6],
                    QueEs = "Es un código propio de la marca. El significado sale de documentos de la marca para autos vendidos en Estados Unidos." };
            }
        }

        // Primero la norma; si no está, los propios de la marca del auto. Un código propio significa otra cosa en cada marca
        public static InfoCodigo Buscar(string codigo, string familia)
        {
            InfoCodigo i;
            if (PropioDelIdioma(codigo, familia))
            {
                if (marcas.TryGetValue(familia + "|" + codigo, out i) || (familia == "gmlan" && marcas.TryGetValue("gm|" + codigo, out i))) return i;
                i = SinExplicacion(codigo); i.Familia = familia; return i;
            }
            if (familia == "gmlan") familia = "gm";
            // Peugeot, Citroën y DS: depende de qué computadora lo dio (ver CodigosPsa.cs)
            if (CodigosPsa.EsDe(familia)) { if (tabla.TryGetValue(codigo, out i)) return i; i = CodigosPsa.Buscar(codigo, familia) ?? SinExplicacion(codigo); i.Familia = familia; return i; }
            if (!string.IsNullOrEmpty(familia) && !tabla.ContainsKey(codigo) && marcas.TryGetValue(familia + "|" + codigo, out i)) return i;
            return Buscar(codigo);
        }

        // Una falla de chasis o de carrocería leída en el idioma de la marca: el número puede querer decir otra cosa que en la norma. En Chevrolet, C0040 es el sensor de una rueda, y en la norma, el pedal
        // de freno. Si la marca no lo dice, va sin explicación. familia es el idioma (gmlan, kwpcan, lineak, tp20, vwviejo). Los del motor (P) y los de la red (U) son los de siempre
        public static bool PropioDelIdioma(string codigo, string familia) { return (familia == "gmlan" || familia == "kwpcan" || familia == "lineak" || familia == "tp20" || familia == "vwviejo") && codigo.Length > 0 && codigo[0] != 'P' && codigo[0] != 'U'; }
        public static bool EsDeLaNorma(string codigo) { return tabla.ContainsKey(codigo); }
        public static IEnumerable<InfoCodigo> DeMarcas { get { return marcas.Values; } }

        static List<string> Lista(string s)
        {
            var r = new List<string>();
            foreach (var x in s.Split('|')) if (x.Trim().Length > 0) r.Add(x.Trim());
            return r;
        }

        public static InfoCodigo Buscar(string codigo)
        {
            InfoCodigo i;
            return tabla.TryGetValue(codigo, out i) ? i : SinExplicacion(codigo);
        }
        static InfoCodigo SinExplicacion(string codigo)
        {
            var n = new InfoCodigo { Codigo = codigo, Conocido = false };
            char t = codigo.Length > 0 ? codigo[0] : 'P';
            char d1 = codigo.Length > 1 ? codigo[1] : '0';
            if (char.IsDigit(t)) { n.Titulo = "Código propio de Volkswagen"; n.QueEs = "No tenemos la explicación y preferimos no inventarla. Es un número propio de la marca: un mecánico con el escáner de Volkswagen puede decir qué es."; n.Gravedad = "atencion"; return n; }
            bool fabricante = d1 == '1' || (d1 == '2' && t != 'P') || (t == 'P' && d1 == '3' && codigo.Length > 2 && codigo[2] <= '3');
            string sistema = t == 'P' ? "motor o caja" : t == 'C' ? "chasis (frenos, ABS, dirección o suspensión)" : t == 'B' ? "carrocería (airbag, cierre, luces, confort)" : "red de comunicación entre módulos";
            n.Titulo = fabricante
                ? "Código propio del fabricante (" + sistema + ")"
                : "Código de " + sistema + " sin descripción en la base";
            n.QueEs = "No tenemos la explicación y preferimos no inventarla. " + (fabricante ? "Es un código propio de la marca: un mecánico con el escáner de la marca puede decir qué es exactamente." : "Un mecánico con el manual del auto puede decir qué es.");
            n.Gravedad = t == 'B' || t == 'C' ? "problema" : "atencion";
            return n;
        }

        public static IEnumerable<InfoCodigo> Todos { get { return tabla.Values; } }
    }

    // El semáforo: qué tan bien está el auto según lo que se leyó
    public static class Evaluador
    {
        static int Peso(string n) { return n == "problema" ? 3 : n == "atencion" ? 2 : n == "ok" ? 1 : 0; }

        // De qué color va una falla lo dice el auto: roja si tiene la luz prendida o si no se puede borrar; las demás, amarillas
        public static string NivelDe(CodigoLeido c, Revision rv)
        {
            return c.Tipo == "Permanente" || (c.Tipo != "Pendiente" && c.Tipo != CodigoLeido.DeLaMarca && rv != null && rv.Monitores != null && rv.Monitores.LuzFalla) ? "problema" : "atencion";
        }

        public static void Evaluar(Revision rv)
        {
            var h = rv.Hallazgos;
            h.Clear();
            var ci = new CultureInfo("es-AR");

            // 1. Errores
            int guardados = 0, pendientes = 0, permanentes = 0; bool luz = rv.Monitores != null && rv.Monitores.LuzFalla;
            var pistas = PistasDeBorrado(rv, ci);
            if (rv.Familia.Length == 0) rv.Familia = ModulosDb.FamiliaDe(rv.Auto, rv.Marca);
            CodigosPsa.Poner(rv); CodigosFord.Poner(rv); Grupos.Poner(rv);
            foreach (var c in rv.Codigos)
            {
                if (c.Info == null || !c.Info.Conocido || c.Info.Boletines.Length > 0) c.Info = CodigosDb.Buscar(c.Codigo, rv.FamiliaDe(c.Modulo == "Caja" ? "caja" : "motor"));
                if (c.Tipo == "Guardado" || (c.Tipo == CodigoLeido.DeLaMarca && (c.E == null || c.E.Confirmado))) guardados++;
                else if (c.Tipo == CodigoLeido.DeLaMarca) pendientes++;
                else if (c.Tipo == "Pendiente") pendientes++;
                else permanentes++;
            }
            if (rv.FaltaLeer.Count > 0)
                h.Add(new Hallazgo { Nivel = "atencion", Titulo = rv.RegistroIncompleto ? "Esta lectura no tiene la revisión completa" : "No se pudo leer todo lo importante", Detalle = "Faltó leer: " + string.Join(", ", rv.FaltaLeer.ToArray()) + ". " + (rv.RegistroIncompleto ? "Cuando se grabó no se le preguntó al auto. Que acá no aparezcan fallas no quiere decir que no los tenga." : (rv.Codigos.Count == 0 && rv.Monitores != null && rv.Monitores.CantidadCodigos > 0 ? "El auto avisa que tiene fallas (" + rv.Monitores.CantidadCodigos + "), pero no dijo cuáles. " : "") + "Que no aparezcan no quiere decir que el auto no los tenga. Hacé la revisión de nuevo, y si sigue igual guardá el registro.") });
            if (rv.Codigos.Count == 0)
            {
                if (rv.FaltaLeer.Count == 0)
                    h.Add(new Hallazgo { Nivel = rv.PuedeBorrado ? "dato" : "ok", Titulo = SinGuardadas, Detalle = (rv.PuedeBorrado ? rv.BorradoTexto + ": puede que todavía no hayan vuelto a aparecer." : "Le preguntamos al motor y contestó que no tiene ninguna.") + (rv.NoSoportado.Contains("Fallas pendientes") ? " No informa las pendientes (las que vio una sola vez)." : "") + (rv.NoSoportado.Contains("Fallas permanentes") ? " No informa las permanentes, es normal en muchos autos vendidos acá." : "") });
            }
            else
            {
                // Cada código una sola vez, aunque esté guardado, pendiente y permanente
                var del = new List<CodigoJunto>(); var partes = new List<string>();
                foreach (var c in rv.Codigos) CodigoJunto.Sumar(del, c.Codigo, c.Info, c.Modulo, c.Como, 0, "");
                foreach (var c in del) partes.Add(c.Codigo + " (" + c.ComoTexto.ToLowerInvariant() + (c.Info != null && c.Info.Titulo.Length > 0 ? ": " + c.Info.Titulo : "") + ")");
                string det = string.Join(" · ", partes.ToArray());
                if (permanentes > 0 || (guardados > 0 && luz))      // rojo solo si el auto tiene la luz prendida o la falla no se puede borrar
                {
                    var unicos = new HashSet<string>();
                    foreach (var c in rv.Codigos) unicos.Add(c.Codigo);
                    h.Add(new Hallazgo { Nivel = "problema", Titulo = string.Format("Tiene {0}", Cant(unicos.Count, "falla", "fallas")), Detalle = det });
                }
                else if (guardados > 0)
                    h.Add(new Hallazgo { Nivel = "atencion", Titulo = string.Format("{0} guardada{1}", Cant(guardados, "falla", "fallas"), guardados > 1 ? "s" : ""), Detalle = det + (rv.Codigos.Exists(delegate(CodigoLeido c) { return c.Tipo == CodigoLeido.DeLaMarca; }) ? ". " + (guardados == 1 ? "Está" : "Hay") + (guardados == 1 ? "" : " alguna") + " en la lista propia del motor, que la lectura común no muestra." + (rv.Codigos.Exists(delegate(CodigoLeido c) { return c.Tipo == CodigoLeido.DeLaMarca && c.E == null; }) ? " No se sabe si está pasando ahora." : "") + Tanque(rv) : "") });
                else
                    h.Add(new Hallazgo { Nivel = "atencion", Titulo = string.Format("{0} pendiente{1}", Cant(pendientes, "falla", "fallas"), pendientes > 1 ? "s" : ""), Detalle = "Pendiente es la que el auto vio una vez y todavía no confirmó. " + det });
            }
            if (permanentes > 0)
                h.Add(new Hallazgo { Nivel = "problema", Titulo = "Hay fallas permanentes", Detalle = "Una falla permanente no se puede borrar con un escáner: se va solo cuando el auto comprueba que la falla se arregló. Si el resto está limpio, es que borraron las fallas: pudo ser después de un arreglo o para mostrarlo sano. Preguntá." });

            // 2. Luz de falla
            if (rv.Monitores != null && rv.Monitores.LuzFalla)
                h.Add(new Hallazgo { Nivel = "problema", Titulo = "La luz de falla del motor está prendida", Detalle = double.IsNaN(rv.KmConLuz) ? "El auto pide revisión." : rv.KmConLuz >= 65535 ? "El contador de km con la luz prendida está en el máximo." : rv.KmConLuz < 1 ? "Se prendió hace muy poco (todavía no anduvo ni 1 km con la luz prendida)." : string.Format(ci, "Lleva {0:N0} km prendida.", rv.KmConLuz) });
            else if (rv.KmConLuz > 0 && rv.KmConLuz < 65535)
                h.Add(new Hallazgo { Nivel = "atencion", Titulo = "La luz de falla estuvo prendida", Detalle = string.Format(ci, "La última vez que se prendió, el auto anduvo {0:N0} km con la luz de falla prendida.", rv.KmConLuz) });

            // 3. ¿Borraron los errores hace poco? Los límites son los de la inspección de California (ver Limites)
            int incompletos = rv.Monitores == null ? 0 : rv.Monitores.Incompletos;
            if (pistas.Count >= 2)
                h.Add(new Hallazgo { Nivel = "atencion", Titulo = "Parece que borraron las fallas hace poco", Detalle = "Lo que se ve: " + string.Join(", ", pistas.ToArray()) + ". Puede ser porque arreglaron algo o desconectaron la batería, pero también para esconder una falla. Preguntá por qué, y que un mecánico lo ande y lo mire antes de comprar." });
            // Lo único que se ve son las pruebas sin terminar: también pasa al desconectar la batería, y este motor no lleva la cuenta
            else if (rv.BorradoDudoso)
                h.Add(new Hallazgo { Nivel = "atencion", Titulo = "Puede que hayan borrado las fallas hace poco", Detalle = "Lo que se ve: " + pistas[0] + ". Vuelven a empezar cuando se borran las fallas o se desconecta la batería, y se terminan andando." + (double.IsNaN(rv.KmDesdeBorrado) || rv.KmDesdeBorrado >= 65535 ? " Este auto no dice hace cuántos km fue." : "") + " Preguntá si hicieron algo de eso, y por qué." });
            else if (pistas.Count == 1)
                h.Add(new Hallazgo { Nivel = "atencion", Titulo = "Ojo con los contadores", Detalle = "Lo que se ve: " + pistas[0] + ". Solo esto no alcanza para decir que borraron fallas, pero conviene preguntar." });
            // 65.535 es el máximo, pero muchos Renault, Dacia, Jeep y Honda lo ponen siempre: solo, no dice nada
            else if (rv.KmDesdeBorrado >= 65535 && double.IsNaN(rv.ArranquesDesdeBorrado) && double.IsNaN(rv.MinutosDesdeBorrado))
                h.Add(new Hallazgo { Nivel = "info", Titulo = "No se sabe si borraron las fallas", Detalle = "El contador de km desde el último borrado está en el máximo. Puede hacer mucho que no se borran, o que este auto no lleve la cuenta.", Certeza = "sindato", Porque = "Ese contador no sirve en este auto." });
            else if (!double.IsNaN(rv.KmDesdeBorrado))
                h.Add(new Hallazgo { Nivel = "dato", Titulo = "Último borrado de fallas", Detalle = rv.KmDesdeBorrado >= 65535 ? "Los otros contadores no son nuevos. El de km está en el máximo: puede ser que este auto no lo use." : string.Format(ci, "Hace {0:N0} km que no se borran las fallas.", rv.KmDesdeBorrado) });

            if (rv.Monitores != null && rv.Monitores.Lista.Count > 0 && incompletos <= 1 && !rv.PuedeBorrado)
            {
                string cual = ""; foreach (var m in rv.Monitores.Lista) if (!m.Completo && !m.Continuo) cual = m.Nombre.ToLowerInvariant();
                h.Add(new Hallazgo { Nivel = "ok", Titulo = incompletos == 0 ? "Autochequeos completos" : "Autochequeos: falta uno", Detalle = incompletos == 0 ? "El auto terminó todos sus autochequeos de emisiones." : "Terminó todos menos uno: " + cual + ". Uno solo no alcanza para pensar que borraron fallas." });
            }

            // El reloj que cuenta desde que la carrocería se quedó sin corriente. Es un dato para preguntar: puede ser nada más que un cambio de batería
            double dias = rv.Corriente == DateTime.MinValue ? double.NaN : (rv.Fecha - rv.Corriente).TotalDays;
            if (dias <= 90)
                h.Add(new Hallazgo { Nivel = "info", Titulo = "Se quedó sin corriente hasta el " + rv.Corriente.ToString("dd/MM/yyyy", ci), Detalle = "Volvió a tener cerca de las " + rv.Corriente.ToString("HH:mm", ci) + ". Puede ser que le cambiaron o desconectaron la batería. No es una falla: preguntá qué le hicieron ese día.", Certeza = "dudoso", Porque = "Sale de un reloj que el auto manda por la red. Todavía no se comprobó con un auto donde se sepa el día.", Ficha = "red:psa:552" });

            // 4. Kilómetros: lo que guarda cada computadora contra el tablero
            Kilometros.Juzgar(rv);
            string fichaKm = "";
            foreach (var k in rv.Kms) if (!k.Descartado && k.Lugar != "tablero") { fichaKm = k.Ficha; break; }
            h.Add(new Hallazgo { Nivel = rv.Km.Nivel, Titulo = rv.Km.Titulo, Detalle = rv.Km.Detalle + (rv.Km.Avisos.Count > 0 ? " " + string.Join(" ", rv.Km.Avisos.ToArray()) : ""), Certeza = rv.Km.Certeza, Porque = rv.Km.Porque, Ficha = fichaKm });

            if (rv.CambiosKm != null) { var cambios = rv.CambiosKm.Decir(); if (cambios != null) h.Add(cambios); }

            // 4b. Las demás computadoras: errores y chasis
            AgregarModulos(rv, h);

            // El auto avisa por la red que una computadora guarda fallas, y esa no se pudo leer
            if (rv.Red != null) foreach (var d in rv.Red.Datos)
            {
                if (d.Senal.Dato != "diagnostic_memory_state" || !(d.Valor > 0) || d.Cambio) continue; string tipo = d.Id == "788" ? "motor" : d.Id == "78D" ? "frenos" : d.Id == "795" ? "direccion" : d.Id == "792" ? "carroceria" : ""; if (tipo.Length == 0) continue;
                if (tipo == "motor" ? rv.Codigos.Exists(delegate(CodigoLeido c) { return c.Modulo == "Motor"; }) || (rv.MotorPropio != null && rv.MotorPropio.Estado == "ok") : rv.Modulos.Exists(delegate(ModuloLeido m) { return m.Tipo == tipo && m.Estado == "ok"; })) continue;
                h.Add(new Hallazgo { Nivel = "atencion", Titulo = "El auto avisa que hay una falla guardada en " + Kilometros.Articulo(tipo), Detalle = "Lo avisa por la red, pero no se pudo leer cuál es." + (tipo != "carroceria" && !rv.EsRegistro ? " Se lee con el motor apagado y el contacto puesto." : ""), Certeza = "probable", Porque = "Un C3 con una falla guardada avisaba esto mismo, y un 208 sin fallas no.", Ficha = d.Senal.Ficha });
            }

            AvisosRed.Agregar(rv, h);

            // 5. Batería y temperatura
            if (!double.IsNaN(rv.TensionBateria))
            {
                double rpm = Valor(rv, 0x0C);
                bool enMarcha = !double.IsNaN(rpm) && rpm > 300;
                bool noSeSabe = double.IsNaN(rpm);
                double v = rv.TensionBateria;
                string nose = noSeSabe ? "No se sabe si el motor estaba en marcha. " : "";
                if (enMarcha && v < Limites.BateriaMin && !rv.EsCargaSegura) h.Add(new Hallazgo { Nivel = "info", Titulo = string.Format(ci, "Carga sin confirmar ({0:N1} V)", v), Detalle = "Se midió " + (rv.MedidasCarga < 2 ? "una sola vez" : rv.MedidasCarga + " veces") + ": no alcanza para saber si carga bien. Hay autos que bajan la carga a propósito." });
                else if (enMarcha && v < Limites.BateriaMin) h.Add(new Hallazgo { Nivel = "atencion", Titulo = string.Format(ci, "Carga baja con el motor en marcha ({0:N1} V)", v), Detalle = "Se midió " + rv.MedidasCarga + " veces y no pasó de ahí. Es menos de lo que VARTA pide para una batería cargada y quieta (12,4 V): puede que el alternador no esté cargando. Prendé las luces y el aire, y medí de nuevo: si carga, tiene que subir." });
                else if (enMarcha && v > Limites.CargaMax) h.Add(new Hallazgo { Nivel = "atencion", Titulo = string.Format(ci, "Tensión alta ({0:N1} V)", v), Detalle = "Hella pone el máximo en 15 V. Algunos autos nuevos llegan a eso un rato para recargar la batería. Medí de nuevo en unos minutos: si queda fija, que miren el regulador del alternador." });
                else if (enMarcha) h.Add(new Hallazgo { Nivel = "dato", Titulo = string.Format(ci, "Carga del alternador: {0:N1} V", v), Detalle = v < Limites.CargaMin ? "Hella da de 13,7 a 15 V, medido a 2.000 vueltas. Regulando puede dar menos, y algunos autos la bajan a propósito." : "Está dentro de lo que da Hella, de 13,7 a 15 V. Cómo está la batería se ve en la prueba de arranque." });
                // Para leer el auto hay que poner el contacto, y eso ya le baja la tensión: hay registros reales con 11,7 y 12,1 V que no son una falla
                else if (v < Limites.BateriaConContacto) h.Add(new Hallazgo { Nivel = "atencion", Titulo = string.Format(ci, "Batería baja ({0:N1} V)", v), Detalle = nose + "VARTA pide cargarla con menos de 12,4 V en reposo. Con el contacto puesto siempre baja un poco, pero esto es bastante menos: puede estar gastada o descargada. Fijate si arranca con fuerza." });
                else h.Add(new Hallazgo { Nivel = "dato", Titulo = string.Format(ci, "Batería: {0:N1} V", v), Detalle = nose + (v < Limites.BateriaMin ? "VARTA pide cargarla con menos de 12,4 V, pero medida en reposo. Con el contacto puesto siempre baja un poco: arrancá el motor y mirá si sube." : "Es más que los 12,4 V que pide VARTA. Si aguanta el arranque se ve en la prueba de batería.") });
            }
            if (rv.Bateria != null) h.Add(new Hallazgo { Nivel = rv.Bateria.Nivel, Titulo = rv.Bateria.Titulo, Detalle = rv.Bateria.Detalle, Certeza = rv.Bateria.Certeza, Porque = rv.Bateria.Porque, Ficha = "arranque:bateria" });
            if (rv.Llegada != null) rv.Llegada.Sumar(h);
            DeMarca.Sumar(rv, h);
            double temp = Valor(rv, 0x05);
            if (temp >= Limites.AguaCuidado)
                h.Add(new Hallazgo { Nivel = "atencion", Titulo = string.Format(ci, "Motor muy caliente ({0:N0} °C)", temp), Detalle = "Pará el motor y dejalo enfriar, y no abras la tapa del agua en caliente. Hasta cuánto aguanta depende de cada motor: fijate si se prendió la luz de temperatura del tablero. Que revisen el agua, el electroventilador y el termostato antes de seguir." });

            // 6. Autochequeos detallados (modo 06): fallas que todavía no son un código
            AgregarModo06(rv.Modo06, h, ci, rv.Codigos, temp < Limites.AguaCaliente);

            // 7. Lo que dicen los datos: mezcla, termostato
            double rpmM = Valor(rv, 0x0C);
            bool motorEnMarcha = !double.IsNaN(rpmM) && rpmM > 300;
            if (motorEnMarcha)
            {
                AgregarMezcla(h, rv.MezclaB1, "banco 1", ci, rv);      // NaN si no se podía juzgar (motor frío, por ejemplo)
                AgregarMezcla(h, rv.MezclaB2, "banco 2", ci, rv);
                // En frío no alcanza para juzgar: se dice que falta medirlo, y no cambia el resultado
                if (Math.Abs(rv.MezclaFria) > Limites.Mezcla)
                    h.Add(new Hallazgo { Nivel = "info", Titulo = "Combustible: sin medir, el motor está frío", Detalle = string.Format(ci, "En frío la computadora {0} {1:0} % de más. Así no alcanza para saber si está bien: se mide con el motor caliente. Dejalo regulando unos minutos y medí de nuevo. Si tiene GNC, medilo en nafta.", rv.MezclaFria > 0 ? "agrega" : "saca", Math.Abs(rv.MezclaFria)) });
                double seg = Valor(rv, 0x1F);
                if (temp < Limites.AguaCaliente && seg > 900)
                    h.Add(new Hallazgo { Nivel = "info", Titulo = string.Format(ci, "El motor todavía no calentó ({0:N0} °C)", temp), Detalle = string.Format(ci, "Lleva {0:N0} minutos en marcha. Cuánto tarda depende del motor y del frío que haga. Si tarda siempre, preguntá por el termostato.", seg / 60) });
            }

            PonerCerteza(rv);

            // Resultado general: lo peor que apareció
            string peor = "ok";
            foreach (var x in h) if (Peso(x.Nivel) > Peso(peor)) peor = x.Nivel;
            rv.Resultado = peor;
            // Sin nada para mirar, se dice hasta dónde se miró: con el motor apagado, o con computadoras sin leer, no es lo mismo
            string sin = !rv.EnMarcha ? "Sin fallas guardadas: falta medir con el motor prendido" : rv.FaltaApagado ? "Sin fallas en lo que se leyó: faltan las computadoras que se leen con el motor apagado" : !rv.Completo ? "Sin fallas en lo que se leyó: igual conviene que lo vea un mecánico antes de comprar" : "No se encontraron problemas";
            rv.ResultadoTexto = peor == "problema" ? "Tiene problemas: revisalo con un mecánico antes de comprar" : peor == "atencion" ? (rv.RegistroIncompleto ? "No se puede saber: la lectura está incompleta" : rv.FaltaLeer.Count > 0 || SoloFalto(h) ? "No se pudo saber todo: repetí la revisión" : "Hay cosas para preguntar o revisar") : sin;
            // A igual gravedad queda el orden en que se miraron: List.Sort no lo respeta
            var orden = new List<Hallazgo>();
            for (int p = 3; p >= 0; p--) foreach (var x in h) if (Peso(x.Nivel) == p) orden.Add(x);
            h.Clear(); h.AddRange(orden);
        }

        static void AgregarModulos(Revision rv, List<Hallazgo> h)
        {
            var todos = new List<ModuloLeido>(rv.Modulos);
            if (rv.Airbag != null) todos.Add(rv.Airbag);
            if (rv.FallasNuevas.Count > 0)
                h.Add(new Hallazgo { Nivel = "atencion", Titulo = rv.FallasNuevas.Count == 1 ? "El motor anotó una falla mientras la app leía" : "El motor anotó " + rv.FallasNuevas.Count + " fallas mientras la app leía", Detalle = string.Join(", ", rv.FallasNuevas.ToArray()) + ". Antes de preguntarles a las demás computadoras no estaba" + (rv.FallasNuevas.Count == 1 ? "" : "n") + ". Puede ser por haberles preguntado, y no una falla del auto: leelo de nuevo en otro momento, para ver si sigue.", Certeza = "probable", Porque = "Las fallas del motor se leyeron antes y después, dos veces.", Ficha = "norma:Fallas guardadas (modo 03)" });
            int bien = 0; var nombres = new List<string>();
            // La carrocería de un Palio decía «tensión de la batería, está pasando ahora» con 12,5 y 14,3 V medidos: vale lo medido
            foreach (var m in todos) foreach (var e in m.Errores) if (e.Codigo == "B1005" && e.Info != null && e.Info.Familia == "fiat50") e.Paso = rv.TensionBateria >= 12 && rv.TensionBateria <= Limites.CargaMax;
            var fallaron = new List<string>();
            foreach (var m in todos) if (m.Fallo) fallaron.Add("las fallas de " + m.EnTexto);
            foreach (var k in rv.Kms) if (k.Dudoso && !k.Descartado) fallaron.Add("los km de " + Kilometros.Articulo(k.Lugar));
            foreach (var k in rv.KmSinLeer) if (!fallaron.Contains("los km de " + Kilometros.Articulo(k))) fallaron.Add("los km de " + Kilometros.Articulo(k));
            if (rv.ModulosFallo || fallaron.Count > 0)
                h.Add(new Hallazgo { Nivel = "atencion", Titulo = rv.ModulosFallo ? "No se pudo leer el resto de las computadoras" : "Quedó algo sin leer", Detalle = (rv.ModulosFallo ? rv.ModulosPorque : "No llegaron bien: " + string.Join(", ", fallaron.ToArray()).Replace("de el ", "del ") + ".") + " Que no aparezca nada raro ahí no quiere decir que esté bien. Hacé la revisión de nuevo.", Certeza = "sindato", Porque = "Ese dato no llegó." });
            foreach (var m in todos)
            {
                if (m.Estado == "ok" && m.Errores.Count == 0) { bien++; nombres.Add(m.EnTexto); }
                if (m.Errores.Count == 0 || LasDemas.EsVieja(m)) continue;
                bool ahora = false, red = true;
                var l = new List<string>();
                foreach (var e in m.Errores)
                {
                    if (e.Ahora && e.Codigo[0] != 'U') ahora = true;
                    if (e.Codigo[0] != 'U') red = false;
                    if (l.Count < 6) l.Add(e.Texto + (e.Info != null && e.Info.Conocido ? ": " + e.Info.Titulo : "") + " · " + e.Cuando.ToLowerInvariant());
                }
                // Un airbag que no contesta no se puede dar por bueno, y se comprueba fácil mirando una luz
                var ab = m.Errores.Find(delegate(ErrorModulo e) { return e.Codigo == "U1726" && e.Info != null && e.Info.Familia == "fiat50"; });
                if (ab != null) h.Add(new Hallazgo { Nivel = "atencion", Titulo = "Mirá la luz del airbag", Detalle = "La carrocería dice que no puede hablar con la computadora del airbag (U1726, " + ab.Cuando.ToLowerInvariant() + "). " + ab.Info.Frase, Certeza = "dudoso", Porque = "Lo dijo la carrocería, y falta confirmarlo mirando la luz.", Ficha = "marca:fiat50:U1726" });
                bool seguridad = LasDemas.DeSeguridad(m.Tipo);
                h.Add(new Hallazgo { Nivel = (seguridad || m.Tipo == "caja") && ahora ? "problema" : "atencion", Titulo = m.Nombre + ": " + Cant(m.Errores.Count, "falla", "fallas"),
                    Detalle = string.Join(". ", l.ToArray()) + (m.Errores.Count > l.Count ? ". Y " + (m.Errores.Count - l.Count) + " más" : "") + "." + (red ? " Son avisos de comunicación entre computadoras: muchas veces quedan de una batería baja o desconectada." : ahora ? "" : m.Tipo == "frenos" ? " No está pasando ahora, pero con el auto parado algunas fallas del ABS no se ven: andá unas cuadras y fijate si se prende la luz de ABS." : " No está pasando ahora: puede ser algo viejo que nunca se borró."),
                    Certeza = m.Certeza == "dudoso" ? "dudoso" : "probable", Porque = "Lo dio esa computadora y se leyó dos veces igual.", Ficha = m.Ficha });
            }
            // Las fallas viejas de la radio, la cámara o las puertas, todas en un renglón
            var chicas = todos.FindAll(LasDemas.EsVieja);
            if (chicas.Count > 0)
            {
                int n = 0; var cuales = new List<string>(); foreach (var m in chicas) { n += m.Errores.Count; var c = new List<string>(); foreach (var e in m.Errores) if (c.Count < 4 && !c.Contains(e.Codigo)) c.Add(e.Codigo); cuales.Add(m.Nombre + ": " + string.Join(", ", c.ToArray()) + (m.Errores.Count > c.Count ? " y más" : "")); }
                h.Add(new Hallazgo { Nivel = "atencion", Titulo = (n == 1 ? "1 falla vieja" : n + " fallas viejas") + " en " + (chicas.Count == 1 ? chicas[0].EnTexto : "otras " + chicas.Count + " computadoras"), Detalle = string.Join(". ", cuales.ToArray()) + "." + (n == 1 ? " No está pasando ahora." : " No están pasando ahora.") + (chicas.Exists(delegate(ModuloLeido m) { return m.Tipo.StartsWith(LasDemas.Otra, StringComparison.Ordinal); }) ? "" : (n == 1 ? " No es" : " No son") + " del motor, de la caja, de los frenos ni de la dirección."), Certeza = "probable", Porque = "Las dieron esas computadoras, y se leyeron dos veces igual.", Ficha = "norma:Fallas de cada computadora (ISO 14229)" });
            }
            if (bien > 0)
                h.Add(new Hallazgo { Nivel = "ok", Titulo = bien == 1 ? "Otra computadora sin fallas" : bien + " computadoras más, sin fallas", Detalle = "Contestaron que no tienen ninguna: " + string.Join(", ", nombres.ToArray()) + ".", Certeza = "probable", Porque = "Contestaron que no tienen fallas, dos veces.", Ficha = "norma:Fallas de cada computadora (ISO 14229)" });
            if (rv.VinOtro.Length == 17 && rv.VinEscrito && rv.VinOtro != rv.Vin)
                h.Add(new Hallazgo { Nivel = "atencion", Titulo = "El auto dice otro número de chasis", Detalle = "Anotaste " + rv.Vin + ", y el auto dice " + rv.VinOtro + " (salió de " + rv.VinDe + "). Puede ser un error al escribirlo, o una computadora de otro auto. Compará los dos con la cédula y con el grabado.", Certeza = "probable", Porque = "Lo dio el auto.", Ficha = "norma:Número de chasis de cada computadora (22 F190)" });
            var otro = new List<string>();
            foreach (var m in todos) if (Kilometros.OtroChasis(rv, m)) otro.Add(m.EnTexto);
            if (otro.Count > 0 && Kilometros.MotorDeOtro(rv))
                h.Add(new Hallazgo { Nivel = "atencion", Titulo = "El chasis que da el motor no es el de las otras computadoras", Detalle = "Las demás coinciden entre ellas: puede que la cambiada sea la del motor. Compará el número de chasis con la cédula y con el grabado del auto.", Certeza = "probable", Porque = "Cada computadora dio su número de chasis, dos veces igual.", Ficha = "norma:Número de chasis de cada computadora (22 F190)" });
            else if (otro.Count > 0)
                h.Add(new Hallazgo { Nivel = "atencion", Titulo = "Hay una computadora con el chasis de otro auto", Detalle = "No es el de este auto: " + string.Join(", ", otro.ToArray()) + ". Puede ser una pieza usada, puesta después de una rotura o un choque. Preguntá qué pasó, y compará el chasis con la cédula y con el grabado del auto.", Certeza = "probable", Porque = "El número de chasis lo dio esa computadora, dos veces igual.", Ficha = "norma:Número de chasis de cada computadora (22 F190)" });
        }

        public static void AgregarMezcla(List<Hallazgo> h, double total, string banco, CultureInfo ci) { AgregarMezcla(h, total, banco, ci, null); }
        static void AgregarMezcla(List<Hallazgo> h, double total, string banco, CultureInfo ci, Revision rv)
        {
            if (!(Math.Abs(total) > Limites.Mezcla)) return;
            // El rango lo publicó General Motors para sus motores: en otra marca se dice, y no alcanza para decir que está mal
            bool gm = rv != null && ((rv.Auto != null && rv.Auto.Marca == "Chevrolet") || rv.Marca.StartsWith("Chevrolet", StringComparison.Ordinal)), marcada = rv != null && rv.Codigos.Exists(delegate(CodigoLeido c) { return string.CompareOrdinal(c.Codigo, "P0170") >= 0 && string.CompareOrdinal(c.Codigo, "P0175") <= 0; });
            string de = "General Motors da como normal hasta 10 % para cada lado" + (gm ? ". " : ", en sus motores; de esta marca no encontramos el número. ") + (marcada ? "El auto también lo marcó como falla. " : "El auto no lo marcó como falla: preguntáselo al mecánico. ");
            h.Add(new Hallazgo { Nivel = "atencion", Titulo = string.Format(ci, "La computadora {0} nafta ({1:+0;-0} %, {2})", total > 0 ? "agrega" : "saca", total, banco), Detalle = de + (total > 0 ? "Puede ser una entrada de aire (mangueras, juntas), el caudalímetro sucio, poca presión de nafta o inyectores tapados." : "Puede ser un inyector que gotea, presión de nafta alta, una sonda o el caudalímetro que miden mal, o el filtro de aire tapado.") + " Si tiene GNC, pasalo a nafta, andá unos 15 minutos y medí de nuevo." });
        }

        public static bool BorradoViejo(Revision rv) { return (rv.KmDesdeBorrado >= Limites.KmBorrado && rv.KmDesdeBorrado < 65535) || (rv.ArranquesDesdeBorrado >= Limites.Calentadas && rv.BorradoHace.Length == 0); }
        // Lo que hace pensar que borraron los errores hace poco, y desde cuándo. Con menos de esto, en California la inspección no vale: el auto puede no haber terminado de revisarse
        static List<string> PistasDeBorrado(Revision rv, CultureInfo ci)
        {
            var l = new List<string>(); rv.BorradoHace = ""; rv.BorradoDudoso = false;
            if (rv.KmDesdeBorrado < Limites.KmBorrado) { l.Add(string.Format(ci, "hace solo {0:N0} km que se borraron las fallas", rv.KmDesdeBorrado)); rv.BorradoHace = string.Format(ci, "hace {0:N0} km", rv.KmDesdeBorrado); }
            if (rv.ArranquesDesdeBorrado < Limites.Calentadas) { l.Add(string.Format(ci, "el motor se calentó solo {0:N0} {1} desde el borrado", rv.ArranquesDesdeBorrado, rv.ArranquesDesdeBorrado == 1 ? "vez" : "veces")); if (rv.BorradoHace.Length == 0) rv.BorradoHace = "hace poco"; }
            if (rv.MinutosDesdeBorrado < Limites.MinutosBorrado) { l.Add(string.Format(ci, "solo {0:N0} minutos de motor desde el borrado", rv.MinutosDesdeBorrado)); if (rv.BorradoHace.Length == 0) rv.BorradoHace = "hace poco"; }
            // Dos o más sin terminar: con eso la norma de Estados Unidos (40 CFR 51.357) no toma la inspección. Si un contador dice que el borrado fue hace mucho, no son una pista
            int n = rv.Monitores == null ? 0 : rv.Monitores.Incompletos; if (n >= 2 && !BorradoViejo(rv)) { l.Add(string.Format("{0} autochequeos sin terminar", n)); if (l.Count == 1) rv.BorradoDudoso = true; else if (rv.BorradoHace.Length == 0) rv.BorradoHace = "hace poco"; }
            return l;
        }

        // Si el chequeo que no pasa ya tiene su código guardado, cuál es («P0420»); vacío si todavía no lo marcó
        // El calentador de una sonda que dio fuera de límite, pero que el auto no tomó como error
        public static bool SoloFicha(Prueba06 p, List<CodigoLeido> codigos) { return !p.Pasa && !p.EsConteoFallas && p.Mid >= 0x41 && p.Mid <= 0x50 && YaMarcado(p.Mid, codigos).Length == 0; }
        static string YaMarcado(int mid, List<CodigoLeido> codigos)
        {
            string desde, hasta;
            if (mid >= 0x41 && mid <= 0x50)
            {
                if (codigos != null) foreach (var c in codigos) if (Array.IndexOf(new[] { "P0135", "P0141", "P0147", "P0155", "P0161", "P0167" }, c.Codigo) >= 0 || (string.CompareOrdinal(c.Codigo, "P0030") >= 0 && string.CompareOrdinal(c.Codigo, "P0064") <= 0)) return c.Codigo;
                return "";
            }
            if (mid == 0x21) { desde = "P0420"; hasta = "P0424"; } else if (mid == 0x22) { desde = "P0430"; hasta = "P0434"; }
            else if (mid >= 0x01 && mid <= 0x04) { desde = "P0130"; hasta = "P0149"; } else if (mid >= 0x05 && mid <= 0x08) { desde = "P0150"; hasta = "P0169"; }
            else if (mid == 0x31 || mid == 0x32) { desde = "P0400"; hasta = "P0409"; } else if (mid >= 0x39 && mid <= 0x3D) { desde = "P0440"; hasta = "P0459"; }
            else return "";
            if (codigos != null) foreach (var c in codigos) if (string.CompareOrdinal(c.Codigo, desde) >= 0 && string.CompareOrdinal(c.Codigo, hasta) <= 0) return c.Codigo;
            return "";
        }
        public static void AgregarModo06(List<Prueba06> lista, List<Hallazgo> h, CultureInfo ci, List<CodigoLeido> codigos, bool frio = false)
        {
            if (lista == null || lista.Count == 0) return;
            var calienta = new List<int>();
            var cilindros = new SortedDictionary<int, double>();
            var noPasan = new List<string>(); var marcados = new List<string>(); int sinMarcar = 0;
            int sinHacer = 0;
            foreach (var p in lista)
            {
                if (p.SinHacer) { sinHacer++; continue; }
                if (p.EsConteoFallas)
                {
                    if (p.Cilindro > 0 && p.Valor > 0)
                    {
                        double v; cilindros.TryGetValue(p.Cilindro, out v); cilindros[p.Cilindro] = Math.Max(v, p.Valor);
                    }
                    continue;
                }
                if (SoloFicha(p, codigos)) { if (!calienta.Contains(p.Mid)) calienta.Add(p.Mid); continue; }
                if (!p.Pasa && !noPasan.Contains(p.Nombre)) { noPasan.Add(p.Nombre); string ya = YaMarcado(p.Mid, codigos); if (ya.Length == 0) sinMarcar++; else if (!marcados.Contains(ya)) marcados.Add(ya); }
            }
            string cuentas = ""; 
            foreach (var kv in cilindros) cuentas += (cuentas.Length > 0 ? ", " : "") + string.Format(ci, "cilindro {0}: {1:N0}", kv.Key, kv.Value);
            // Cuántas son normales no lo dice ninguna norma: se muestra lo que contó el motor. Si lo tomó como falla, hay un código y eso ya se ve
            if (cuentas.Length > 0 && !Modo06.LoMarco(codigos)) h.Add(new Hallazgo { Nivel = "dato", Titulo = "El motor contó fallas de encendido", Detalle = "Por cilindro: " + cuentas + ". No las marcó como falla. Cuántas son normales depende de cada motor: si un cilindro se despega de los demás, preguntale al mecánico por la bujía, la bobina o el inyector." });
            if (noPasan.Count > 0)
                h.Add(new Hallazgo { Nivel = "atencion", Titulo = noPasan.Count == 1 ? "Un autochequeo no pasa: " + noPasan[0] : noPasan.Count + " autochequeos no pasan", Detalle = "El auto midió y le dio fuera del límite: " + string.Join(", ", noPasan.ToArray()) + "."
                    + (marcados.Count > 0 ? " Coincide con " + (marcados.Count == 1 ? "el código " : "los códigos ") + string.Join(", ", marcados.ToArray()) + "." : "")
                    + (sinMarcar == 0 ? "" : marcados.Count > 0 ? " Lo demás todavía no lo marcó como falla." : " Todavía no lo marcó como falla, pero si sigue así va a aparecer después de algunos días de uso.") });
            // El calentador de la sonda, si el auto no lo marcó como falla, no cambia el resultado: es un dato para el mecánico, con el límite del propio auto. En un 208 dio así en las cuatro lecturas
            int calentadores = calienta.Count;
            if (calentadores > 0)
            {
                var l = new List<string>(); foreach (var p in lista) if (SoloFicha(p, codigos)) { string x = p.Nombre.Replace("Calentador de la s", "S") + string.Format(ci, ": dio {0:0.###} y su límite es de {1:0.###} a {2:0.###}", p.Valor, p.Min, p.Max); if (!l.Contains(x)) l.Add(x); }
                h.Add(new Hallazgo { Nivel = "info", Titulo = CalentadorAfuera, Detalle = "Lo midió el auto y le dio fuera de su propio límite, pero no lo marcó como falla. No sabemos bien qué mide esa prueba, y en un 208 cambió sola en un minuto y medio: es un dato para mostrarle al mecánico, no una falla. " + string.Join(". ", l.ToArray()) + ".", Certeza = "dudoso", Porque = "El número lo dio el auto. Qué quiere decir esa prueba en esta marca no lo encontramos en ninguna fuente." });
            }
            int hechas = lista.Count - sinHacer;
            if (hechas == 0)
                h.Add(new Hallazgo { Nivel = "info", Titulo = "Los autochequeos detallados todavía no se hicieron", Detalle = "El auto informa " + (sinHacer == 1 ? "una prueba" : sinHacer + " pruebas") + ", pero sin resultado. Pasa cuando se borraron las fallas o se desconectó la batería hace poco. No quiere decir que esté bien ni mal: se hacen solos después de unos días de uso." });
            else if (noPasan.Count == 0 && calentadores == 0)
                h.Add(new Hallazgo { Nivel = "ok", Titulo = "Autochequeos detallados bien", Detalle = (hechas == 1 ? "La prueba que hizo el auto da" : string.Format("Las {0} pruebas que hizo el auto (fallas de encendido, catalizador, sondas y otras) dan", hechas)) + " dentro del límite." + (sinHacer > 0 ? " Todavía " + (sinHacer == 1 ? "falta hacer una." : "faltan hacer " + sinHacer + ".") : "") });
        }

        public const string SinGuardadas = "El motor no tiene fallas guardadas";      // habla solo del motor: las otras computadoras pueden tener
        public const string CalentadorAfuera = "Calentador de sonda fuera de su límite";
        // El motor guarda una falla del medidor de nafta: lo que dice el tanque en este momento va al lado, sin decir que está bien
        static string Tanque(Revision rv)
        {
            if (rv.Red == null || !rv.Codigos.Exists(delegate(CodigoLeido c) { return string.CompareOrdinal(c.Codigo, "P0460") >= 0 && string.CompareOrdinal(c.Codigo, "P0464") <= 0; })) return "";
            var d = rv.Red.Datos.Find(delegate(DatoRed x) { return x.Id == "612" && x.Senal.Unidad == "L"; }); return d == null ? "" : " En ese momento el auto decía que tenía " + d.Texto + " de nafta: fijate si coincide con la aguja.";
        }

        // Lo único que hay para avisar es que algo no se pudo leer
        static bool SoloFalto(List<Hallazgo> h) { foreach (var x in h) if (x.Nivel == "atencion" && x.Certeza != "sindato") return false; return h.Exists(delegate(Hallazgo x) { return x.Nivel == "atencion"; }); }

        // Cada resultado dice qué tan seguro es y por qué. Si la lectura de ese dato salió mal, baja
        static void PonerCerteza(Revision rv)
        {
            foreach (var x in rv.Hallazgos)
            {
                if (x.Porque.Length > 0) continue;
                string t = x.Titulo, paso = "", ficha = "norma:Dato de la norma OBD-II";
                x.Certeza = "seguro"; x.Porque = "Lo dio el auto, con un dato que es igual en todas las marcas.";
                if (t.StartsWith("No se pudo leer", StringComparison.Ordinal) || t.StartsWith("Esta lectura", StringComparison.Ordinal)) { x.Certeza = "sindato"; x.Porque = "Ese dato no llegó."; ficha = ""; }
                else if (t == SinGuardadas || t.StartsWith("Tiene ", StringComparison.Ordinal) || t.Contains(" guardada") || t.Contains(" pendiente") || t.StartsWith("Hay fallas perm", StringComparison.Ordinal)) { paso = "guardados"; ficha = "norma:Fallas del motor (modos 03, 07 y 0A)"; if (rv.Codigos.Count > 0) x.Porque = "Lo dio el motor y se leyó dos veces igual."; }
                else if (t.StartsWith("La luz", StringComparison.Ordinal)) { paso = "luz"; ficha = "norma:Luz de falla (01 01)"; }
                else if (t.StartsWith("Parece que borraron", StringComparison.Ordinal)) { x.Certeza = "probable"; x.Porque = "Es lo que sugieren varios contadores juntos, no algo que diga el auto."; ficha = "regla:borrado"; }
                else if (t.StartsWith("Ojo con", StringComparison.Ordinal) || t.StartsWith("Puede que hayan borrado", StringComparison.Ordinal)) { x.Certeza = "dudoso"; x.Porque = "Hay una sola pista."; ficha = "regla:borrado"; }
                else if (t.StartsWith("No hay señales de borrado", StringComparison.Ordinal)) paso = "contadores";
                else if (t.StartsWith("Autochequeos completos", StringComparison.Ordinal)) paso = "luz";
                else if (t.StartsWith("El motor contó", StringComparison.Ordinal)) x.Porque = "Lo contó el motor.";
                else if (t.Contains("Batería") || t.Contains("Carga ") || t.Contains("Tensión")) { paso = "bateria"; x.Certeza = "probable"; x.Porque = "La mide el adaptador, que puede errar unas décimas."; ficha = "regla:bateria"; }
                else if (t.StartsWith("Motor muy caliente", StringComparison.Ordinal)) x.Porque = "Lo dio el motor y se leyó dos veces.";
                else if (t.StartsWith("La computadora agrega", StringComparison.Ordinal) || t.StartsWith("La computadora saca", StringComparison.Ordinal)) { x.Certeza = "probable"; x.Porque = "El número es del motor; la causa puede ser más de una."; ficha = "regla:mezcla"; }
                else if (t.StartsWith("Combustible: sin medir", StringComparison.Ordinal)) { x.Certeza = "sindato"; x.Porque = "Se mide con el motor caliente."; }
                else if (t.Contains("autochequeo") || t.Contains("Autochequeo") || t.Contains("fallas de encendido")) paso = "autochequeos";
                x.Ficha = ficha;
                if (paso.Length == 0) continue;
                var p = rv.Lectura.Paso(paso);
                if (p != null && p.Estado == "dudoso") { x.Certeza = "dudoso"; x.Porque = "Ese dato llegó con errores en la conexión: repetí la revisión."; }
                else if (p != null && p.Estado == "fallo") { x.Certeza = "sindato"; x.Porque = "Ese dato no llegó bien."; }
            }
        }

        static double Valor(Revision rv, int pid)
        {
            foreach (var v in rv.Instantaneos) if (v.Pid == pid) return v.Valor;
            return double.NaN;
        }

        static string Cant(int n, string uno, string varios) { return n + " " + (n == 1 ? uno : varios); }
    }
}

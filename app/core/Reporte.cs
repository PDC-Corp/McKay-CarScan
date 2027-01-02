// MCKAY CARSCAN - El informe por partes: computadoras, historia del motor y cómo está ahora. Lo usan la pantalla, la hoja y los autos virtuales.
// Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE).
// Regla de oro: lo que el auto no da se dice («este motor no lo informa»). No se estima ni se rellena nada.

using System;
using System.Collections.Generic;
using System.Globalization;

namespace McKayCarScan
{
    // Sabe = false: el auto no lo da, o no se pudo leer
    public class Renglon { public string Nombre = "", Valor = "", Nota = "", Nivel = "info", Ficha = "", Tipo = "", Marca = ""; public bool Sabe = true; public double Parte = double.NaN; }      // Parte: en qué lugar de su límite cayó, de 0 a 1
    public class GrupoInforme { public string Id = "", Titulo = "", Pie = ""; public readonly List<Renglon> Filas = new List<Renglon>(); }

    public static class Reporte
    {
        static readonly CultureInfo Es = new CultureInfo("es-AR");
        static string N(double v) { return v.ToString("N0", Es); }
        static double Valor(Revision rv, int pid) { foreach (var v in rv.Instantaneos) if (v.Pid == pid) return v.Valor; return double.NaN; }
        static string Ni(List<string> l) { return l.Count < 2 ? string.Join("", l.ToArray()) : string.Join(", ", l.GetRange(0, l.Count - 1).ToArray()) + " ni " + l[l.Count - 1]; }
        static string Y(List<string> l) { return l.Count < 2 ? string.Join("", l.ToArray()) : string.Join(", ", l.GetRange(0, l.Count - 1).ToArray()) + " y " + l[l.Count - 1]; }
        static string Mayus(string s) { return s.Length == 0 ? s : char.ToUpper(s[0], Es) + s.Substring(1); }

        // Todas las computadoras que puede tener un auto, hayan contestado o no. Un escáner bueno muestra también a las que no llegó
        static readonly string[] Todas = { "motor", "caja", "frenos", "direccion", "airbag", "tablero", "carroceria" };
        public static List<Renglon> Computadoras(Revision rv)
        {
            var r = new List<Renglon>(); var mapa = Resumen.Mapa(rv); var usados = new List<NodoMapa>();
            foreach (var tipo in Todas)
            {
                string nombre = ModulosDb.Nombre(tipo); ModuloLeido m = tipo == "airbag" ? rv.Airbag : null; if (m == null) m = rv.Modulos.Find(delegate(ModuloLeido x) { return x.Tipo == tipo && x.Contesto; }) ?? rv.Modulos.Find(delegate(ModuloLeido x) { return x.Tipo == tipo; });
                var n = mapa.Find(delegate(NodoMapa x) { return !usados.Contains(x) && (m != null && m.Contesto ? x.Direccion == m.Ecu : x.Nombre == nombre); });
                var f = new Renglon { Nombre = nombre, Tipo = tipo }; r.Add(f); if (m != null && m.Contesto && m.Idioma.Length > 0) f.Marca = "Idioma nuevo: " + m.IdiomaNombre;
                if (n != null)
                {
                    usados.Add(n); f.Nivel = n.Nivel; int co = n.Detalle.IndexOf(" · ", StringComparison.Ordinal); f.Valor = co < 0 ? n.Detalle : n.Detalle.Substring(0, co); string resto = co < 0 ? "" : n.Detalle.Substring(co + 3); f.Ficha = m != null ? m.Ficha : "norma:Computadoras que contestan a la norma OBD-II"; var l = new List<string>(); int van = 0;
                    if (m != null) { foreach (var e in m.Errores) if (!l.Contains(e.Codigo)) { if (van++ == 8) { l.Add("y más"); break; } l.Add(e.Codigo); } }
                    else foreach (var c in rv.Codigos) if (c.Ecu == n.Direccion && !l.Contains(c.Codigo)) { if (van++ == 8) { l.Add("y más"); break; } l.Add(c.Codigo); }
                    f.Nota = (string.Join(", ", l.ToArray()) + (l.Count > 0 ? ". " : "") + (m != null && Kilometros.OtroChasis(rv, m) ? "Tiene el chasis de otro auto." : resto.Length > 0 ? Mayus(resto) + "." : "")).Trim(); f.Sabe = m == null || m.Estado == "ok" || n.Nivel != "info"; continue;
                }
                f.Sabe = false;
                if (tipo == "motor") { f.Valor = "No contestó"; f.Nivel = "atencion"; }
                else if (tipo == "caja" && rv.CajaManual) { r.Remove(f); }      // el motor dice que es manual: no tiene computadora, y no falta nada
                else if (tipo == "caja" && (m == null || !m.Fallo)) { f.Valor = m == null && rv.Modulos.Count == 0 ? "No se le preguntó" : "No contestó"; f.Nota = "Si es manual, es lo normal: no tiene computadora."; }
                else if (tipo == "airbag" && m == null && !rv.AirbagNoLlega && rv.Modulos.Count > 0) { f.Valor = rv.EsRegistro ? "No se le preguntó" : "Falta leerlo"; f.Nota = rv.EsRegistro ? "" : "Se lee con el motor apagado y el contacto puesto."; }
                else if (m == null) { f.Valor = "No se llega"; }
                else if (m.Fallo) { f.Valor = "No se pudo leer"; f.Nota = m.Detalle; f.Nivel = "atencion"; }
                else { f.Valor = "No contestó"; f.Nota = m.FaltoSaludo ? LectorModulos.ApagarElMotor : m.Detalle == LectorModulos.OtraEnSuLugar ? m.Detalle : ""; }
                string sola = DiceSola(rv, tipo); if (sola.Length > 0) f.Nota = (f.Nota + " " + sola).Trim();
            }
            // Las que contestaron y no son de las de siempre
            foreach (var n in mapa)
            {
                if (usados.Contains(n)) continue; var m = rv.Modulos.Find(delegate(ModuloLeido x) { return x.Contesto && x.Ecu == n.Direccion; });
                if (m == null) { r.Add(new Renglon { Nombre = n.Nombre, Valor = n.Detalle, Nivel = n.Nivel, Ficha = "norma:Computadoras que contestan a la norma OBD-II" }); continue; }
                int co = n.Detalle.IndexOf(" · ", StringComparison.Ordinal); var l = new List<string>(); foreach (var e in m.Errores) if (!l.Contains(e.Codigo) && l.Count < 8) l.Add(e.Codigo); string resto = co < 0 ? "" : n.Detalle.Substring(co + 3);
                r.Add(new Renglon { Nombre = n.Nombre, Tipo = m.Tipo, Valor = co < 0 ? n.Detalle : n.Detalle.Substring(0, co), Nivel = n.Nivel, Ficha = m.Ficha, Nota = (string.Join(", ", l.ToArray()) + (l.Count > 0 ? ". " : "") + (Kilometros.OtroChasis(rv, m) ? "Tiene el chasis de otro auto." : resto.Length > 0 ? Mayus(resto) + "." : "")).Trim(), Sabe = m.Estado == "ok" });
            }
            // A quién más se le preguntó. Que no contesten no quiere decir nada malo: la mayoría de los autos no las tiene
            var mudas = new List<string>(); foreach (var q in rv.Preguntadas) if (!q.Hablo && !LasDemas.EsDeSiempre(q.Tipo) && !q.Tipo.StartsWith(LasDemas.Otra, StringComparison.Ordinal) && !rv.Modulos.Exists(delegate(ModuloLeido m) { return m.Tipo == q.Tipo && m.Contesto; }) && !mudas.Contains(q.Nombre.ToLowerInvariant())) mudas.Add(q.Nombre.ToLowerInvariant());
            if (mudas.Count > 0) r.Add(new Renglon { Nombre = "Otras a las que se les preguntó", Tipo = "otras", Valor = mudas.Count == 1 ? "1 no contestó" : mudas.Count + " no contestaron", Nota = Mayus(Y(mudas)) + ". Muchos autos no las tienen: no es una falla.", Sabe = false });
            return r;
        }

        // Lo que vale para todas las que no se leyeron, una sola vez
        public static string SobreLasQueNo(Revision rv, List<Renglon> l)
        {
            bool calla = l.Exists(delegate(Renglon f) { return f.Valor == "No contestó" && f.Tipo != "caja"; }), lejos = l.Exists(delegate(Renglon f) { return f.Valor == "No se llega"; });
            if (rv.Modulos.Count == 0) return (rv.IdiomaNota + " " + rv.ModulosPorque).Trim();
            return (rv.IdiomaNota.Length > 0 ? rv.IdiomaNota + " " : "") + (calla ? rv.IdiomaProbado ? "Si una no contesta, puede que este auto no la tenga: no es una falla." : "Si una no contesta, puede que este auto no la tenga o que hable de otra forma: no es una falla." : "") + (lejos ? (calla ? " " : "") + (rv.ModulosNota.Length > 0 || rv.Familia == "psa" ? "A las que dicen «No se llega», con esta conexión la app no puede preguntarles." : "A las que dicen «No se llega», la app todavía no sabe preguntarles en este auto.") : "");
        }

        // Fallas · último borrado · uso · service: lo que se le pregunta a cualquier usado
        public static List<GrupoInforme> Historia(Revision rv)
        {
            var r = new List<GrupoInforme>(); r.Add(Fallas(rv)); r.Add(Borrado(rv)); r.Add(Uso(rv)); r.Add(Service(rv)); var o = Oido(rv); if (o.Filas.Count > 0) r.Add(o); if (rv.EnVivo != null) r.Add(EnVivo(rv.EnVivo)); return r;
        }

        // Lo que se vio en «Datos en vivo»: entre qué valores anduvo cada uno. Sin opinar
        static GrupoInforme EnVivo(ResumenVivo v)
        {
            var g = new GrupoInforme { Id = "vivo", Titulo = "Datos en vivo", Pie = "Lo que se midió en " + v.Dura + "." }; foreach (var u in v.Datos.Values) if (u.Veces >= 3) Poner(g, Vivo.Nombre(u.Pid), ResumenVivo.Valor(u), ResumenVivo.Nota(u), "dato"); return g;
        }
        // Lo que las computadoras se cuentan entre ellas. Solo lo que se comprobó en un auto como este, y los avisos solo si alguno está prendido
        static readonly string[] SeMuestra = { "fuel_level", "fuel_level_display", "fuel_low", "engine_oil_temperature", "outside_air_temperature" };
        static GrupoInforme Oido(Revision rv)
        {
            var g = new GrupoInforme { Id = "red", Titulo = "Lo que se dicen las computadoras" }; if (rv.Red == null || rv.Red.De != DateTime.MinValue) return g;
            foreach (var d in AvisosRed.Prendidos(rv)) Poner(g, d.Nombre + ", a probar", d.Texto, "", "atencion");
            foreach (var d in rv.Red.Datos)
            {
                if (d.Cambio || !d.Confirmada || Array.IndexOf(SeMuestra, d.Senal.Dato) < 0) continue; Poner(g, d.Nombre, d.Texto, "", "dato");
            }
            if (g.Filas.Count > 0) g.Pie = "Se oyó en la red del auto, sin preguntarle nada."; return g;
        }
        // Una computadora que no se pudo leer puede avisar sola que no tiene fallas. En un C3 con una falla en el motor el aviso del motor decía que sí, y en un 208 sano los cuatro decían que no
        static string DiceSola(Revision rv, string tipo)
        {
            string id = tipo == "motor" ? "788" : tipo == "frenos" ? "78D" : tipo == "direccion" ? "795" : tipo == "carroceria" ? "792" : ""; if (id.Length == 0 || rv.Red == null || rv.Red.De != DateTime.MinValue) return "";
            var d = rv.Red.Datos.Find(delegate(DatoRed x) { return x.Id == id && x.Senal.Dato == "diagnostic_memory_state" && !x.Cambio; });
            return d == null ? "" : d.Valor == 0 ? "Avisa por la red que no tiene fallas guardadas (a probar)." : "Avisa por la red que tiene alguna falla guardada (a probar).";
        }

        // Lo que se ve de entrada: sin las listas de fallas, que ya están una por una arriba, y sin lo que este auto no da. Todo junto queda en «Ver el detalle»
        public static List<GrupoInforme> Corta(Revision rv)
        {
            var r = new List<GrupoInforme>(); foreach (var g in Historia(rv)) if (g.Id != "fallas" && g.Id != "vivo" && g.Filas.Count > 0) { if (g.Id != "red") g.Pie = ""; r.Add(g); } return r;
        }
        // Al pie de «Fallas»: la luz si está prendida, los km que anduvo así y la foto del momento
        public static List<Renglon> DeLasFallas(Revision rv) { return Fallas(rv).Filas.FindAll(delegate(Renglon f) { return (f.Nivel == "problema" || f.Nivel == "atencion") && (f.Nombre == "Luz de falla" || f.Nombre == "Foto del momento de la falla" || f.Nombre.EndsWith("con la luz prendida", StringComparison.Ordinal)); }); }
        // Lo que ya está en «Fallas», uno por uno, o en «Kilómetros»: en «También se encontró» no se repite
        public static bool YaEsta(Revision rv, Hallazgo h)
        {
            if (h.Titulo == rv.Km.Titulo) return true; if (rv.Juntos().Count == 0) return false; if (System.Text.RegularExpressions.Regex.IsMatch(h.Titulo, "^\\d+ fallas? viejas? en ")) return true;
            if (System.Text.RegularExpressions.Regex.IsMatch(h.Titulo, "^(Tiene \\d+ fallas?|\\d+ fallas? (guardada|pendiente)s?|Hay fallas permanentes)") || h.Titulo.StartsWith("La luz de falla del motor", StringComparison.Ordinal)) return true;
            var todos = new List<ModuloLeido>(rv.Modulos); if (rv.Airbag != null) todos.Add(rv.Airbag);
            foreach (var m in todos) { if (m.Errores.Count > 0 && h.Titulo.StartsWith(m.Nombre + ": ", StringComparison.Ordinal)) return true; foreach (var e in m.Errores) if (h.Titulo == "Mirá la luz del airbag" && e.Codigo == "U1726") return true; }
            return false;
        }

        static string Lista(Revision rv, string tipo) { return Lista(rv, tipo, false); }
        // Las del último viaje pueden ser las mismas que ya están guardadas: «repetidas», solo esas; si no, solo las nuevas
        static string Lista(Revision rv, string tipo, bool repetidas)
        {
            var l = new List<string>();
            foreach (var c in rv.Codigos)
            {
                bool ya = tipo == "Pendiente" && rv.Codigos.Exists(delegate(CodigoLeido y) { return y.Tipo == "Guardado" && y.Codigo == c.Codigo && y.Modulo == c.Modulo; });
                if (c.Tipo == tipo && ya == repetidas && !l.Contains(c.Codigo)) l.Add(c.Codigo);
            }
            return l.Count > 5 ? string.Join(", ", l.GetRange(0, 5).ToArray()) + " y " + (l.Count - 5) + " más" : string.Join(", ", l.ToArray());
        }
        static void Poner(GrupoInforme g, string nombre, string valor, string nota, string nivel) { g.Filas.Add(new Renglon { Nombre = nombre, Valor = valor, Nota = nota, Nivel = nivel }); }
        // Lo que no da va junto en un renglón, al final
        static void Cerrar(GrupoInforme g, List<string> no, string empieza) { if (no.Count > 0) g.Pie = Mayus(empieza) + Ni(no) + "."; }

        static GrupoInforme Fallas(Revision rv)
        {
            var g = new GrupoInforme { Id = "fallas", Titulo = "Fallas que guardó el motor" }; var no = new List<string>(); bool recien = rv.PuedeBorrado;
            foreach (var x in new[] { new[] { "Guardado", "Guardadas", "las fallas guardadas" }, new[] { "Pendiente", "Vistas una sola vez", "las fallas pendientes" }, new[] { "Permanente", "Permanentes", "las fallas permanentes" } })
            {
                string l = Lista(rv, x[0]), otra = x[0] == "Guardado" ? Lista(rv, "Pendiente", true) : "";
                if (l.Length > 0) { bool grave = rv.Codigos.Exists(delegate(CodigoLeido c) { return c.Tipo == x[0] && Evaluador.NivelDe(c, rv) == "problema"; }); Poner(g, x[1], l, x[0] == "Pendiente" ? "El motor todavía no las confirmó." : x[0] == "Permanente" ? "No se pueden borrar con un escáner." : otra.Length > 0 ? "En el último viaje volvió a ver " + (otra == l ? l.IndexOf(',') > 0 ? "todas" : "la misma" : otra) + "." : "", grave ? "problema" : "atencion"); }
                else if (rv.FaltaLeer.Contains(x[2])) Poner(g, x[1], "No se pudo leer", "", "atencion");
                else if (x[0] == "Permanente" && rv.NoSoportado.Contains("Fallas permanentes")) no.Add("las fallas permanentes (es lo normal acá: solo las exigen en Estados Unidos)");
                else if (x[0] == "Pendiente" && rv.NoSoportado.Contains("Fallas pendientes")) no.Add("las que vio una sola vez");      // no lo informa: no es que no haya
                else Poner(g, x[1], x[0] == "Pendiente" && Lista(rv, "Pendiente", true).Length > 0 ? "Ninguna más" : "Ninguna", x[0] == "Guardado" && recien ? rv.BorradoTexto + "." : "", recien ? "dato" : "ok");
            }
            // La lista propia de la marca: puede tener una falla que la común no muestra. Las listas vacías van en un solo renglón, al final
            if (rv.MotorPropio != null)
            {
                string l = Lista(rv, CodigoLeido.DeLaMarca);
                // La que se pide como a las demás computadoras dice cómo está cada una; la del idioma de la marca, no
                bool dice = !rv.MotorPropio.Errores.Exists(delegate(ErrorModulo e) { return e.SinEstado; }) && !rv.MotorPropio.Kwp; string cual = dice ? "En su propia lista" : "En la lista de la marca";
                if (l.Length > 0) Poner(g, cual, l, "La guarda el motor aparte, y la lectura común no la muestra." + (dice ? "" : " No se sabe si está pasando ahora." + Cuando(rv.MotorPropio)), "atencion");
                else if (rv.MotorPropio.Estado == "ok" && rv.MotorPropio.Errores.Count == 0) Poner(g, cual, "Ninguna", "", recien ? "dato" : "ok");
                else if (rv.MotorPropio.Estado != "ok") Poner(g, cual, "No se pudo leer", "", "info");
            }
            else if (rv.FaltaMotorPropio) Poner(g, "En la lista de la marca", "Falta leerla", "Se lee con el motor apagado y el contacto puesto.", "info");
            var vacias = g.Filas.FindAll(delegate(Renglon f) { return f.Valor == "Ninguna" && f.Nota.Length == 0; });
            if (vacias.Count > 1) { int donde = g.Filas.IndexOf(vacias[0]); var nn = new List<string>(); foreach (var f in vacias) { nn.Add(char.ToLower(f.Nombre[0], Es) + f.Nombre.Substring(1)); g.Filas.Remove(f); } g.Filas.Insert(donde, new Renglon { Nombre = Mayus(Y(nn)), Valor = "Ninguna", Nivel = vacias[0].Nivel }); }
            if (rv.Foto != null)
            {
                var d = new List<string>(); foreach (var p in new[] { 0x0D, 0x0C, 0x05, 0x04 }) { var v = rv.Foto.Valores.Find(delegate(ValorPid x) { return x.Pid == p; }); if (v != null) d.Add(p == 0x0D ? "a " + N(v.Valor) + " km/h" : p == 0x0C ? N(v.Valor) + " vueltas" : p == 0x05 ? "motor a " + N(v.Valor) + " °C" : "exigido al " + N(v.Valor) + " %"); }
                Poner(g, "Foto del momento de la falla", rv.Foto.CodigoQueLaProvoco, Mayus(Y(d)) + (d.Count > 0 ? "." : ""), "atencion");
            }
            else if (rv.Codigos.Count > 0) Poner(g, "Foto del momento de la falla", "No guardó ninguna", "", "info");
            if (rv.Monitores == null) Poner(g, "Luz de falla", "No se pudo leer", "", "atencion"); else Poner(g, "Luz de falla", rv.Monitores.LuzFalla ? "Prendida" : "Apagada", "", rv.Monitores.LuzFalla ? "problema" : recien ? "dato" : "ok");
            if (rv.KmConLuz >= 65535) Poner(g, "Km andados con la luz prendida", "En el máximo", "Ese contador llegó al tope, o este auto no lo usa.", "info");
            else if (!double.IsNaN(rv.KmConLuz)) Poner(g, "Km andados con la luz prendida", N(rv.KmConLuz) + " km", !(rv.KmConLuz > 0) ? "" : "Son los de la última vez que se prendió: si se vuelve a prender, empieza de cero.", rv.KmConLuz > 0 ? rv.Monitores != null && rv.Monitores.LuzFalla ? "problema" : "atencion" : recien ? "dato" : "ok");
            else no.Add("los km andados con la luz prendida");
            if (!double.IsNaN(rv.MinutosConLuz) && rv.MinutosConLuz > 0) Poner(g, "Tiempo con la luz prendida", Tiempo(rv.MinutosConLuz), "", "atencion");
            Cerrar(g, no, "Este motor no informa "); return g;
        }

        // En qué momento apareció, si el motor lo dijo y el código que nombra es el mismo. Sale de la tabla de esos dos motores: todavía no se vio una respuesta de verdad
        static string Cuando(ModuloLeido m)
        {
            var d = m.Condiciones; if (d == null || d.Length != 16 || m.Errores.Count == 0 || m.Pieza == null || (m.Pieza.Computadora != "ME749_EC5" && m.Pieza.Computadora != "V345")) return "";
            if (!m.Errores.Exists(delegate(ErrorModulo e) { return e.Codigo == "P" + d[1].ToString("X2") + d[2].ToString("X2"); })) return "";
            return " Cuando apareció (a probar): motor a " + N(d[6] - 40) + " °C, " + N((d[13] * 256 + d[14]) * 0.25) + " vueltas y " + d[15] + " km/h.";
        }
        static string Tiempo(double min) { return min >= 120 ? N(Math.Round(min / 60)) + " horas" : N(min) + (min == 1 ? " minuto" : " minutos"); }

        // Cuándo fue el último borrado, en un cuadro: el número si el motor lo lleva, y abajo si llama la atención. nivel: el mismo que ya decidió el resultado
        public static string BorradoCorto(Revision rv, out string nivel, out string detalle)
        {
            nivel = "info"; detalle = "Este motor no dice cuándo"; bool km = !double.IsNaN(rv.KmDesdeBorrado) && rv.KmDesdeBorrado < 65535; string hace = km ? "Hace " + N(rv.KmDesdeBorrado) + " km" : "";
            foreach (var h in rv.Hallazgos)
            {
                bool si = h.Titulo.StartsWith("Parece que borraron", StringComparison.Ordinal); if (!si && !h.Titulo.StartsWith("Ojo con los contadores", StringComparison.Ordinal) && !h.Titulo.StartsWith("Puede que hayan borrado", StringComparison.Ordinal)) continue;
                nivel = h.Nivel; detalle = si ? "Parece reciente" : rv.BorradoDudoso ? rv.Monitores.Incompletos + " pruebas sin terminar" : "Puede ser reciente"; return km ? hace : si ? "Reciente" : "Puede ser";
            }
            if (km) { nivel = "dato"; detalle = "Lo cuenta el motor"; return hace; }
            // Que las pruebas estén hechas no dice cuándo las borraron: sin los km, los arranques o el tiempo, no se sabe
            if (rv.ArranquesDesdeBorrado >= Limites.Calentadas || rv.MinutosDesdeBorrado >= Limites.MinutosBorrado) { nivel = "dato"; detalle = rv.ArranquesDesdeBorrado >= Limites.Calentadas ? "El motor se calentó " + (rv.ArranquesDesdeBorrado >= 255 ? "255 veces o más" : N(rv.ArranquesDesdeBorrado) + " veces") : Tiempo(rv.MinutosDesdeBorrado) + " de motor desde entonces"; return "Sin fecha"; }
            int faltan = rv.Monitores == null ? 0 : rv.Monitores.Incompletos; if (faltan >= 2) { nivel = "atencion"; detalle = faltan + " pruebas sin terminar"; }
            return "No se sabe";
        }

        static GrupoInforme Borrado(Revision rv)
        {
            var g = new GrupoInforme { Id = "borrado", Titulo = "Último borrado de fallas" }; var no = new List<string>(); string nv, de; BorradoCorto(rv, out nv, out de); bool recien = rv.PuedeBorrado;
            // Sin nada que llame la atención van solo los números de abajo: que no haya señales no quiere decir que no las hayan borrado
            string hace = de == "Parece reciente" ? "Parece que sí" : de == "Puede ser reciente" || rv.BorradoDudoso ? "Puede ser" : ""; if (hace.Length > 0) Poner(g, "¿Las borraron hace poco?", hace, "", nv);
            if (double.IsNaN(rv.KmDesdeBorrado)) no.Add("cuántos km pasaron"); else if (rv.KmDesdeBorrado >= 65535) Poner(g, "Km desde entonces", "En el máximo", "Puede hacer mucho que no se borran, o que este auto no lleve la cuenta.", "info"); else Poner(g, "Km desde entonces", N(rv.KmDesdeBorrado) + " km", rv.KmDesdeBorrado < Limites.KmBorrado ? "En California la inspección pide 322 km o más." : "", rv.KmDesdeBorrado < Limites.KmBorrado ? "atencion" : "dato");
            if (double.IsNaN(rv.ArranquesDesdeBorrado)) no.Add("cuántas veces se calentó"); else Poner(g, "Veces que arrancó frío y se calentó", rv.ArranquesDesdeBorrado >= 255 ? "255 o más" : N(rv.ArranquesDesdeBorrado), rv.ArranquesDesdeBorrado < Limites.Calentadas ? "En California la inspección pide 15 o más." : "", rv.ArranquesDesdeBorrado < Limites.Calentadas ? "atencion" : "dato");
            if (double.IsNaN(rv.MinutosDesdeBorrado)) no.Add("cuánto tiempo pasó"); else Poner(g, "Tiempo de motor desde entonces", rv.MinutosDesdeBorrado >= 65535 ? "1.092 horas o más" : Tiempo(rv.MinutosDesdeBorrado), "", rv.MinutosDesdeBorrado < Limites.MinutosBorrado ? "atencion" : "dato");
            if (rv.Monitores != null && rv.Monitores.Lista.Count > 0)
            {
                int t = rv.Monitores.Lista.FindAll(delegate(Monitor x) { return !x.Continuo; }).Count, f = rv.Monitores.Incompletos; var l = new List<string>(); foreach (var m in rv.Monitores.Lista) if (!m.Completo && !m.Continuo) l.Add(m.Nombre.ToLowerInvariant().Replace("evap", "EVAP").Replace("dpf", "DPF").Replace("nox / scr", "NOx / SCR").Replace("nmhc", "NMHC"));
                bool viejo = Evaluador.BorradoViejo(rv);
                if (t > 0) Poner(g, "Pruebas que se hace el motor", f == 0 ? "Las " + t + " terminadas" : (t - f) + " de " + t + " terminadas", f == 0 ? "Al borrar las fallas vuelven a empezar. Están todas hechas: si las borraron, después anduvo lo suficiente para hacerlas de nuevo." : (f == 1 ? "Falta: " : "Faltan: ") + Y(l) + "." + (f == 1 ? " Una sola no alcanza para sospechar." : viejo ? " El borrado fue hace mucho: no es por eso." : " Al borrar las fallas vuelven a empezar, y tardan varios días de uso."), f == 0 ? recien ? "dato" : "ok" : f == 1 || viejo ? "dato" : "atencion");
            }
            else no.Add("sus pruebas propias");
            Cerrar(g, no, no.Count == 3 && !no.Contains("sus pruebas propias") ? "Este motor no informa cuándo se borraron: ni " : "Este motor no informa "); if (no.Count == 3 && !no.Contains("sus pruebas propias")) g.Pie = "Este motor no informa cuándo se borraron: no lleva la cuenta de los km, los arranques ni el tiempo.";
            return g;
        }

        internal static GrupoInforme Uso(Revision rv)
        {
            var g = new GrupoInforme { Id = "uso", Titulo = "Uso del motor" }; var no = new List<string>(); double km = rv.Km == null ? double.NaN : rv.Km.Referencia;
            if (rv.CodigoMotor.Length > 0) Poner(g, "Código del motor", rv.CodigoMotor, "Comparalo con la cédula: en estos autos el número de motor empieza con esas letras, o con las tres primeras.", "dato");
            if (rv.SerieMotor.Length > 0) Poner(g, "Número de serie del motor, según su computadora", rv.SerieMotor, "Comparalo con el número de motor de la cédula.", "dato");
            if (double.IsNaN(rv.HorasMotor)) no.Add("las horas de motor"); else Poner(g, "Horas de motor", N(rv.HorasMotor) + " horas", "", "dato");
            if (!double.IsNaN(rv.HorasRegulando) && !double.IsNaN(rv.HorasMotor)) Poner(g, "De esas, regulando", N(rv.HorasRegulando) + " horas", "En marcha y sin moverse: el " + N(rv.HorasRegulando * 100 / rv.HorasMotor) + " % del tiempo.", "dato");
            if (!double.IsNaN(rv.HorasMotor) && rv.HorasMotor >= 100 && km > 1000) Poner(g, "Velocidad promedio de toda su vida", N(km / rv.HorasMotor) + " km/h", "Es una cuenta: km dividido por horas de motor.", "dato");
            if (rv.Filtro != null && rv.Filtro.Cada.Length > 0) Poner(g, "El filtro de partículas se limpia solo cada", rv.Filtro.Cada, rv.Filtro.Nota, "dato");
            if (rv.Filtro != null && rv.Filtro.Limpiando) Poner(g, "El filtro de partículas, cuando se leyó", "Se estaba limpiando", "", "info");
            if (rv.ArranquesComo == "leido") Poner(g, "Arranques en toda su vida", N(rv.Arranques), double.IsNaN(rv.JuicioArranques.KmPor) ? "" : rv.JuicioArranques.KmPor.ToString(rv.JuicioArranques.KmPor < 10 ? "N1" : "N0", Es) + " km por arranque.", "dato"); else no.Add("cuántas veces arrancó");
            if (rv.MotorProgramado != DateTime.MinValue) Poner(g, "Programa del motor cargado el", rv.MotorProgramado.ToString("dd/MM/yyyy", Es), "Es la última vez que lo programaron, según la computadora del motor.", "dato");
            if (rv.Corriente != DateTime.MinValue) Poner(g, "Con corriente, sin cortes, desde", rv.Corriente.ToString("dd/MM/yyyy", Es), "Antes de ese día se quedó sin batería o la desconectaron. A probar: sale de un reloj que el auto manda por la red.", "info");
            if (DeMarca.SirveCorte(rv.KmSinCorte, km)) { Poner(g, "Km desde que le desconectaron la batería, a probar", N(rv.KmSinCorte) + (rv.KmSinCorte >= DeMarca.Tope ? " o más" : ""), rv.KmSinCorte >= DeMarca.Tope ? "Es el tope que cuenta." : rv.KmSinCorte < 500 ? "Fue hace poco: puede ser una batería nueva, o que la sacaron para borrar fallas. Preguntalo." : "", "info"); g.Filas[g.Filas.Count - 1].Ficha = "demarca:corte"; }
            Cerrar(g, no, no.Count == 2 ? "Este motor no informa " : "No informa "); return g;
        }

        static GrupoInforme Service(Revision rv)
        {
            var g = new GrupoInforme { Id = "service", Titulo = "Service" }; double km = rv.Km == null ? double.NaN : rv.Km.Referencia, v = rv.CuentaService;
            if (!double.IsNaN(rv.AceiteQueda)) { Poner(g, "Vida que le queda al aceite, según el auto", N(rv.AceiteQueda) + " %", rv.AceiteQueda < 1 ? "Pide cambiarlo, o nadie lo reinició en el último service." : "Cuenta desde que alguien lo reinició: no prueba que lo hayan cambiado.", "dato"); g.Filas[0].Ficha = "demarca:aceite" + (rv.Familia == "gm" ? ":gm" : ""); }
            if (double.IsNaN(v)) { if (g.Filas.Count == 0) g.Pie = "La app todavía no sabe leer cuándo toca el service en este auto.";
                var s = rv.Red == null ? null : rv.Red.Datos.Find(delegate(DatoRed x) { return x.Senal.Dato == "service_due" && !x.Cambio; }); if (s != null) Poner(g, "Aviso de service, a probar", s.Texto, "Lo manda el auto por la red. Todavía no se comprobó en un auto con el service vencido.", s.Valor > 0 ? "atencion" : "info"); return g;
            }
            Poner(g, "Próximo service, a probar", v < 0 ? "Vencido hace " + N(-v) + " km" : "Faltan " + N(v) + " km", (km > 0 && km + v > 0 ? "Sería a los " + N(km + v) + " km. " : "") + "Es una cuenta del tablero que baja igual que suben los km: falta confirmar que sea la del service.", "info"); g.Filas[g.Filas.Count - 1].Ficha = "service:fiat";
            return g;
        }

        public static Renglon Tension(Revision rv) { return double.IsNaN(rv.TensionBateria) ? null : DeVivo(0x42, rv.TensionBateria, "", new ContextoVivo { Rpm = Valor(rv, 0x0C) }, rv.EsCargaSegura); }

        // Cómo está ahora. En contacto se ve poco: se dice qué falta medir
        public static List<Renglon> Motor(Revision rv)
        {
            var r = new List<Renglon>(); var c = new ContextoVivo { Rpm = Valor(rv, 0x0C), Temp = Valor(rv, 0x05), Vel = Valor(rv, 0x0D), Diesel = rv.Combustible == "Diésel" };
            if (!double.IsNaN(rv.TensionApagado)) r.Add(DeVivo(0x42, rv.TensionApagado, "Batería, antes de arrancar", new ContextoVivo { Rpm = 0, Temp = c.Temp })); if (r.Count > 0) r[0].Tipo = "antes";
            if (!double.IsNaN(rv.TensionBateria)) r.Add(DeVivo(0x42, rv.TensionBateria, c.EnMarcha ? "Carga del alternador" : "Batería", c, rv.EsCargaSegura));
            foreach (int pid in new[] { 0x05, 0x0C })
            { double v = Valor(rv, pid); if (double.IsNaN(v)) continue; r.Add(DeVivo(pid, v, Vivo.Nombre(pid), c)); }
            if (c.EnMarcha && !c.Diesel)
            {
                if (!double.IsNaN(rv.MezclaB1)) r.Add(Mezcla(rv.MezclaB1, double.IsNaN(rv.MezclaB2) ? "Mezcla de aire y nafta" : "Mezcla, primera fila de cilindros")); else if (rv.MezclaPorque.Length > 0) r.Add(new Renglon { Nombre = "Mezcla de aire y nafta", Tipo = "mezcla", Valor = "Sin medir", Nota = rv.MezclaPorque + ".", Sabe = false });
                if (!double.IsNaN(rv.MezclaB2)) r.Add(Mezcla(rv.MezclaB2, "Mezcla, segunda fila de cilindros"));
            }
            // La mariposa, el avance, el aire y la presión del múltiple no dicen nada si no se sabe cuánto es lo de ese motor: quedan en «Ver lo técnico»
            foreach (int pid in new[] { 0x2F, 0x46 })
            { double v = Valor(rv, pid); if (double.IsNaN(v) || Pids.Imposible(pid, v) || (pid == 0x2F && v <= 0)) continue; r.Add(DeVivo(pid, v, Vivo.Nombre(pid), c)); }
            if (rv.Llegada != null && rv.Llegada.Sirve) r.Add(new Renglon { Nombre = "Al enchufarlo, antes de arrancar", Tipo = "llegada", Valor = rv.Llegada.Agua.ToString("N0", Es) + " °C", Nivel = "dato", Nota = "El agua del motor. " + (double.IsNaN(rv.Llegada.Aire) ? "" : "El aire que entra, " + rv.Llegada.Aire.ToString("N0", Es) + " °C. ") + (double.IsNaN(rv.Llegada.Afuera) ? "" : "Afuera, " + rv.Llegada.Afuera.ToString("N0", Es) + " °C. ") + (rv.Llegada.NoEstabaFrio ? "No estaba frío." : ""), Ficha = "llegada:frio" });
            return r;
        }
        static Renglon DeVivo(int pid, double v, string nombre, ContextoVivo c, bool varias = false)
        {
            var e = Vivo.Juzgar(pid, v, varias ? new[] { v, v, v, v, v } : null, c); DefPid d; string u = Pids.Tabla.TryGetValue(pid, out d) ? d.Unidad : ""; bool deci = pid == 0x42;
            return new Renglon { Nombre = nombre, Tipo = pid.ToString("X2"), Valor = (Math.Abs(v) < 0.5 && !deci ? 0 : v).ToString(deci ? "N1" : "N0", Es) + (u.Length > 0 ? " " + u : ""), Nivel = e.Nivel, Nota = e.Nivel == "atencion" ? e.Motivo : pid == 0x42 && e.Palabra == "En rango" ? (c.EnMarcha ? "Hella: de 13,7 a 15 V" : "VARTA: 12,4 V o más") : pid == 0x0C || e.Nivel == "dato" ? "" : e.Palabra };
        }
        static Renglon Mezcla(double v, string nombre)
        {
            double a = Math.Abs(v); string que = v > 0 ? "agrega nafta" : "saca nafta";
            return new Renglon { Nombre = nombre, Tipo = "mezcla", Valor = v.ToString("+0;-0;0", Es) + " %", Nivel = a > Limites.Mezcla ? "atencion" : "dato", Nota = a > Limites.Mezcla ? "Fuera del rango de GM (10 %): " + que + " para compensar." : "En el rango de GM (10 %)" };
        }
        // La sonda y el catalizador al lado del límite que trae el propio auto, sin opinar: si no pasa, ya lo dice «Un autochequeo no pasa»
        public static List<Renglon> Sonda(Revision rv)
        {
            var r = new List<Renglon>(); var l = Modo06.ContraSuLimite(rv.Modo06); bool dos = l.Exists(delegate(Prueba06 p) { return p.Mid == 0x05 || p.Mid == 0x22; });
            foreach (var p in l) r.Add(new Renglon { Nombre = Modo06.NombreCorto(p, dos), Tipo = "limite", Valor = Modo06.Numero(p, p.Valor), Nota = Mayus(Modo06.Tope(p)), Nivel = p.Pasa ? "dato" : "atencion", Parte = p.SinMaximo || !(p.Max > p.Min) ? double.NaN : (p.Valor - p.Min) / (p.Max - p.Min) }); return r;
        }
        public const string DeQuienEsElLimite = "El límite lo trae el propio auto. No dice cuánto les queda.";

        // Los km de hoy, para ubicar algo en la vida del auto. Si no coinciden, no se sabe cuáles son: la línea no se dibuja
        public static double DeHoy(Revision rv) { return rv.Km == null || rv.Km.Resultado == "nocoincide" ? double.NaN : rv.Km.Referencia; }
        // Cerca de qué km borraron las fallas: los de hoy menos los que el motor contó desde entonces. NaN: el auto no guarda ese dato, o los números no cierran
        public static double BorradoEn(Revision rv)
        {
            double km = DeHoy(rv); if (!(km > 0) || !(rv.KmDesdeBorrado >= 0) || rv.KmDesdeBorrado >= 65535 || rv.KmDesdeBorrado > km) return double.NaN; return km - rv.KmDesdeBorrado;
        }
        // Desde qué km está prendida la luz. Solo si está prendida ahora: si no, no se sabe en qué momento fue
        public static double LuzDesde(Revision rv)
        {
            double km = DeHoy(rv); if (rv.Monitores == null || !rv.Monitores.LuzFalla || !(km > 0) || !(rv.KmConLuz > 0) || rv.KmConLuz >= 65535 || rv.KmConLuz > km) return double.NaN; return km - rv.KmConLuz;
        }
        public static string BorradoFrase(Revision rv)
        {
            double b = BorradoEn(rv); if (!double.IsNaN(b)) return "Las fallas se borraron cerca de los " + N(b) + " km: hace " + N(rv.KmDesdeBorrado) + " km.";
            return double.IsNaN(rv.KmDesdeBorrado) && rv.Monitores != null ? "Este auto no guarda a cuántos km le borraron las fallas." : "";
        }

        // Qué falta para que el informe esté completo. "": nada
        public static string FaltaMedir(Revision rv)
        {
            if (rv.EnMarcha) return rv.Combustible != "Diésel" && rv.MezclaPorque.IndexOf("frío", StringComparison.Ordinal) >= 0 ? "frio" : ""; return "apagado";
        }

        // De un auto virtual: la misma historia, con lo que quedó copiado. Lo que no se preguntó queda sin decir
        public static Revision DeCopia(AutoCopiado a)
        {
            var rv = new Revision(); if (a == null) return null; var ya = a.Mejores; string ecu = "";
            foreach (var x in ya.Values) if (x.Pedido == "0101" && x.Caso == Caso.Contesto) { ecu = x.Contesta; break; } if (ecu.Length == 0) return null;
            Func<string, byte[]> dato = delegate(string p) { Intercambio x; return ya.TryGetValue(ecu + "|" + p, out x) && x.Caso == Caso.Contesto ? x.Dato : null; };
            Func<int, double> num = delegate(int pid) { var d = dato("01" + pid.ToString("X2")); if (d == null || d.Length == 0) return double.NaN; var v = Pids.Decodificar(pid, d, ecu); return v == null ? double.NaN : v.Valor; };
            var mon = dato("0101"); if (mon == null || mon.Length < 4) return null; rv.Monitores = EstadoMonitores.Desde(mon); if (rv.Monitores == null) return null;
            rv.KmConLuz = num(0x21); rv.KmDesdeBorrado = num(0x31); rv.ArranquesDesdeBorrado = num(0x30); rv.MinutosDesdeBorrado = num(0x4E); rv.MinutosConLuz = num(0x4D);
            foreach (var t in new[] { "03|Guardado|las fallas guardadas", "07|Pendiente|las fallas pendientes", "0A|Permanente|Fallas permanentes" })
            {
                var q = t.Split('|'); Intercambio x; if (!ya.TryGetValue(ecu + "|" + q[0], out x) || !(x.Caso == Caso.Contesto || x.Copiada)) { if (q[0] == "0A") rv.NoSoportado.Add(q[2]); else rv.FaltaLeer.Add(q[2]); continue; }
                if (x.Caso != Caso.Contesto) { if (q[0] == "0A") rv.NoSoportado.Add(q[2]); continue; }
                foreach (var k in AutosCopiados.CodigosDe(x) ?? new List<string>()) rv.Codigos.Add(new CodigoLeido { Codigo = k, Tipo = q[1], Ecu = ecu, Modulo = "Motor", Info = CodigosDb.Buscar(k, a.Familia) });
            }
            // La lista propia del motor, en el idioma de la marca, y cuántas veces arrancó
            foreach (var q in new[] { "688|17FF00", "10|1800FF00" })
            {
                Intercambio x; if (!ya.TryGetValue(q, out x) || x.Caso != Caso.Contesto) continue; var k = AutosCopiados.CodigosDe(x); if (k == null) continue;
                rv.MotorPropio = new ModuloLeido { Tipo = "motor", Ecu = x.Contesta, Estado = "ok", Kwp = true }; foreach (var z in k) { rv.MotorPropio.Errores.Add(new ErrorModulo { Codigo = z, Info = CodigosDb.Buscar(z, a.Familia) }); if (!rv.Codigos.Exists(delegate(CodigoLeido c) { return c.Codigo == z; })) rv.Codigos.Add(new CodigoLeido { Codigo = z, Tipo = CodigoLeido.DeLaMarca, Ecu = ecu, Modulo = "Motor", Info = CodigosDb.Buscar(z, a.Familia) }); }
                Intercambio i; byte[] d80 = ya.TryGetValue("688|2180", out i) && i.Caso == Caso.Contesto ? i.Dato : null, dFE = ya.TryGetValue("688|21FE", out i) && i.Caso == Caso.Contesto ? i.Dato : null; rv.MotorPropio.Pieza = PiezasPsa.De("motor", d80, dFE); rv.MotorProgramado = PiezasPsa.Programada(rv.MotorPropio.Pieza, dFE);
                if (rv.MotorPropio.Pieza != null && rv.MotorPropio.Pieza.PideArranques.Length > 0 && ya.TryGetValue("688|" + rv.MotorPropio.Pieza.PideArranques, out i) && i.Caso == Caso.Contesto) { int n = PiezasPsa.Arranques(rv.MotorPropio.Pieza, i.Dato); if (n > 0 && n < 65535) { rv.Arranques = n; rv.ArranquesComo = "leido"; rv.ArranquesDe = "psa"; } }
            }
            Intercambio pr; DateTime fe; if (ya.TryGetValue("10|1A99", out pr) && pr.Caso == Caso.Contesto && LectorModulos.FechaBcd(pr.Dato, out fe)) rv.MotorProgramado = fe;
            if (a.Familia == "psa") foreach (var c in rv.Codigos) if (!c.Info.Conocido) c.Info = CodigosDb.Buscar(c.Codigo, CodigosPsa.Familia("motor", rv.MotorPropio == null ? null : rv.MotorPropio.Pieza));
            var u = a.Ultima; if (u != null && !double.IsNaN(u.KmNumero)) rv.Km.Referencia = u.KmNumero; rv.CuentaService = a.CuentaService; Evaluador.Evaluar(rv); if (u != null && !double.IsNaN(u.KmNumero)) rv.Km.Referencia = u.KmNumero;
            return rv;
        }
    }
}

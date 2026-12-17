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
        public string Gravedad = "atencion";   // problema / atencion / info
        public string Dificultad = "";          // fácil / media / difícil
        public bool ModoEmergencia;
        public string QueEs = "";
        public List<string> Causas = new List<string>();
        public List<string> Sintomas = new List<string>();
        public string Mecanico = "";
        public bool Conocido;
    }

    public static class CodigosDb
    {
        static readonly Dictionary<string, InfoCodigo> tabla = new Dictionary<string, InfoCodigo>(StringComparer.OrdinalIgnoreCase);
        public static int Cantidad { get { return tabla.Count; } }
        public static int ConDetalle;

        public static void Cargar(string carpeta)
        {
            tabla.Clear();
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
                    if (p.Length > 3) i.Dificultad = p[3];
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
        }

        static List<string> Lista(string s)
        {
            var r = new List<string>();
            foreach (var x in s.Split('|')) if (x.Trim().Length > 0) r.Add(x.Trim());
            return r;
        }

        public static InfoCodigo Buscar(string codigo)
        {
            InfoCodigo i;
            if (tabla.TryGetValue(codigo, out i)) return i;
            var n = new InfoCodigo { Codigo = codigo, Conocido = false };
            char t = codigo.Length > 0 ? codigo[0] : 'P';
            char d1 = codigo.Length > 1 ? codigo[1] : '0';
            bool fabricante = d1 == '1' || (d1 == '2' && t != 'P') || (t == 'P' && d1 == '3' && codigo.Length > 2 && codigo[2] <= '3');
            string sistema = t == 'P' ? "motor o caja" : t == 'C' ? "chasis (frenos, ABS, dirección o suspensión)" : t == 'B' ? "carrocería (airbag, cierre, luces, confort)" : "red de comunicación entre módulos";
            n.Titulo = fabricante
                ? "Código propio del fabricante (" + sistema + ")"
                : "Código de " + sistema + " sin descripción en la base";
            n.QueEs = "Este código no está en la base de la app. Suele ser un código propio de la marca: un mecánico con el escáner de la marca puede decir qué es exactamente.";
            n.Gravedad = t == 'B' || t == 'C' ? "problema" : "atencion";
            return n;
        }

        public static IEnumerable<InfoCodigo> Todos { get { return tabla.Values; } }
    }

    // El semáforo: qué tan bien está el auto según lo que se leyó
    public static class Evaluador
    {
        static int Peso(string n) { return n == "problema" ? 3 : n == "atencion" ? 2 : n == "ok" ? 1 : 0; }

        public static void Evaluar(Revision rv)
        {
            var h = rv.Hallazgos;
            h.Clear();
            var ci = new CultureInfo("es-AR");

            // 1. Errores
            int guardados = 0, pendientes = 0, permanentes = 0, graves = 0;
            foreach (var c in rv.Codigos)
            {
                if (c.Tipo == "Guardado") guardados++;
                else if (c.Tipo == "Pendiente") pendientes++;
                else permanentes++;
                if (c.Info != null && c.Info.Gravedad == "problema" && c.Tipo != "Pendiente") graves++;
            }
            if (rv.Codigos.Count == 0)
                h.Add(new Hallazgo { Nivel = "ok", Titulo = "Sin errores guardados", Detalle = "Ninguna computadora del auto tiene errores guardados, pendientes ni permanentes." });
            else
            {
                var sb = new StringBuilder();
                foreach (var c in rv.Codigos) sb.AppendFormat("{0} ({1}{2}) · ", c.Codigo, c.Tipo.ToLowerInvariant(), c.Info != null && c.Info.Titulo.Length > 0 ? ": " + c.Info.Titulo : "");
                string det = sb.ToString().TrimEnd(' ', '·');
                if (graves > 0 || permanentes > 0)
                {
                    var unicos = new HashSet<string>();
                    foreach (var c in rv.Codigos) unicos.Add(c.Codigo);
                    h.Add(new Hallazgo { Nivel = "problema", Titulo = string.Format("Tiene {0} de falla", Cant(unicos.Count, "código", "códigos")), Detalle = det });
                }
                else if (guardados > 0)
                    h.Add(new Hallazgo { Nivel = "atencion", Titulo = string.Format("{0} guardado{1}", Cant(guardados, "error", "errores"), guardados > 1 ? "s" : ""), Detalle = det });
                else
                    h.Add(new Hallazgo { Nivel = "atencion", Titulo = string.Format("{0} pendiente{1}", Cant(pendientes, "error", "errores"), pendientes > 1 ? "s" : ""), Detalle = "Un error pendiente es una falla que el auto vio una vez y todavía no confirmó. " + det });
            }
            if (permanentes > 0)
                h.Add(new Hallazgo { Nivel = "problema", Titulo = "Hay errores permanentes", Detalle = "Un error permanente no se puede borrar con un escáner: se va solo cuando el auto comprueba que la falla se arregló. Si el resto está limpio, puede que hayan borrado los errores para mostrarlo sano." });

            // 2. Luz de falla
            if (rv.Monitores != null && rv.Monitores.LuzFalla)
                h.Add(new Hallazgo { Nivel = "problema", Titulo = "La luz de falla del motor está prendida", Detalle = double.IsNaN(rv.KmConLuz) ? "El auto pide revisión." : rv.KmConLuz < 1 ? "Se prendió hace muy poco (todavía no anduvo ni 1 km con la luz prendida)." : string.Format(ci, "Lleva {0:N0} km prendida.", rv.KmConLuz) });
            else if (!double.IsNaN(rv.KmConLuz) && rv.KmConLuz > 0)
                h.Add(new Hallazgo { Nivel = "atencion", Titulo = "La luz de falla estuvo prendida", Detalle = string.Format(ci, "El auto anduvo {0:N0} km con la luz de falla prendida desde el último borrado.", rv.KmConLuz) });

            // 3. ¿Borraron los errores hace poco?
            var pistas = new List<string>();
            if (!double.IsNaN(rv.KmDesdeBorrado) && rv.KmDesdeBorrado < 200) pistas.Add(string.Format(ci, "hace solo {0:N0} km que se borraron los errores", rv.KmDesdeBorrado));
            if (!double.IsNaN(rv.ArranquesDesdeBorrado) && rv.ArranquesDesdeBorrado < 20) pistas.Add(string.Format(ci, "solo {0:N0} arranques en caliente desde el borrado", rv.ArranquesDesdeBorrado));
            if (!double.IsNaN(rv.MinutosDesdeBorrado) && rv.MinutosDesdeBorrado < 300) pistas.Add(string.Format(ci, "solo {0:N0} minutos de motor desde el borrado", rv.MinutosDesdeBorrado));
            int incompletos = rv.Monitores == null ? 0 : rv.Monitores.Incompletos;
            if (incompletos >= 2) pistas.Add(string.Format("{0} autochequeos sin terminar", incompletos));
            if (pistas.Count >= 2 || (pistas.Count == 1 && incompletos >= 3))
                h.Add(new Hallazgo { Nivel = permanentes > 0 ? "problema" : "atencion", Titulo = "Parece que borraron los errores hace poco", Detalle = "Lo que se ve: " + string.Join(", ", pistas.ToArray()) + ". Puede ser porque arreglaron algo o desconectaron la batería, pero también para esconder una falla. Preguntá por qué y, si podés, volvé a revisarlo después de unos días de uso." });
            else if (pistas.Count == 1)
                h.Add(new Hallazgo { Nivel = "atencion", Titulo = "Ojo con los contadores", Detalle = "Lo que se ve: " + pistas[0] + ". Solo esto no alcanza para decir que borraron errores, pero conviene preguntar." });
            else if (!double.IsNaN(rv.KmDesdeBorrado))
                h.Add(new Hallazgo { Nivel = "ok", Titulo = "No hay señales de borrado reciente", Detalle = string.Format(ci, "Hace {0:N0} km que no se borran los errores{1}.", rv.KmDesdeBorrado, rv.KmDesdeBorrado >= 65535 ? " o más (es el máximo que cuenta el auto)" : "") });

            if (rv.Monitores != null && rv.Monitores.Lista.Count > 0 && incompletos <= 1)
                h.Add(new Hallazgo { Nivel = "ok", Titulo = "Autochequeos completos", Detalle = incompletos == 0 ? "El auto terminó todos sus autochequeos de emisiones." : "Solo falta un autochequeo, es normal." });

            // 4. Kilómetros
            if (!double.IsNaN(rv.Odometro))
            {
                double tab;
                if (double.TryParse(rv.KmTablero.Replace(".", "").Replace(",", "").Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out tab) && tab > 0)
                {
                    double dif = Math.Abs(tab - rv.Odometro);
                    if (dif > Math.Max(500, rv.Odometro * 0.01))
                        h.Add(new Hallazgo { Nivel = "problema", Titulo = "Los km no coinciden", Detalle = string.Format(ci, "La computadora del motor dice {0:N0} km y el tablero {1:N0} km ({2:N0} km de diferencia). Puede que hayan tocado el cuentakilómetros o cambiado el tablero.", rv.Odometro, tab, dif) });
                    else
                        h.Add(new Hallazgo { Nivel = "ok", Titulo = "Los km coinciden", Detalle = string.Format(ci, "La computadora del motor dice {0:N0} km, igual que el tablero.", rv.Odometro) });
                }
                else
                    h.Add(new Hallazgo { Nivel = "info", Titulo = string.Format(ci, "Odómetro: {0:N0} km", rv.Odometro), Detalle = "Es lo que guarda la computadora del motor. Comparalo con el tablero (podés escribir los km del tablero al empezar la revisión)." });
            }
            else
                h.Add(new Hallazgo { Nivel = "info", Titulo = "Este auto no informa los km por OBD", Detalle = "Es normal en la mayoría de los autos de acá. Los km reales se pueden comparar entre módulos solo con funciones de cada marca (próximas versiones)." });

            // 5. Batería y temperatura
            if (!double.IsNaN(rv.TensionBateria))
            {
                double rpm = Valor(rv, 0x0C);
                bool enMarcha = !double.IsNaN(rpm) && rpm > 300;
                double v = rv.TensionBateria;
                if (enMarcha && v < 13.0) h.Add(new Hallazgo { Nivel = "problema", Titulo = string.Format(ci, "Carga baja con el motor en marcha ({0:N1} V)", v), Detalle = "Con el motor en marcha tendría que haber entre 13,5 y 14,8 V. Puede ser el alternador o la batería." });
                else if (enMarcha && v > 15.0) h.Add(new Hallazgo { Nivel = "problema", Titulo = string.Format(ci, "Tensión muy alta ({0:N1} V)", v), Detalle = "Puede ser el regulador del alternador." });
                else if (!enMarcha && v < 12.2) h.Add(new Hallazgo { Nivel = "atencion", Titulo = string.Format(ci, "Batería baja ({0:N1} V)", v), Detalle = "Con el motor apagado una batería sana tiene unos 12,6 V. Puede estar gastada o descargada." });
                else h.Add(new Hallazgo { Nivel = "ok", Titulo = string.Format(ci, "Batería bien ({0:N1} V)", v), Detalle = enMarcha ? "El alternador está cargando." : "Medido con el motor apagado." });
            }
            double temp = Valor(rv, 0x05);
            if (!double.IsNaN(temp) && temp >= 110)
                h.Add(new Hallazgo { Nivel = "problema", Titulo = string.Format(ci, "Motor muy caliente ({0:N0} °C)", temp), Detalle = "Lo normal es entre 85 y 105 °C. Revisar refrigerante, electroventilador y termostato antes de seguir." });

            // Resultado general: lo peor que apareció
            string peor = "ok";
            foreach (var x in h) if (Peso(x.Nivel) > Peso(peor)) peor = x.Nivel;
            rv.Resultado = peor;
            rv.ResultadoTexto = peor == "problema" ? "Tiene problemas: revisalo con un mecánico antes de comprar" : peor == "atencion" ? "Hay cosas para preguntar o revisar" : "No se encontraron problemas";
            h.Sort(delegate(Hallazgo a, Hallazgo b) { return Peso(b.Nivel).CompareTo(Peso(a.Nivel)); });
        }

        static double Valor(Revision rv, int pid)
        {
            foreach (var v in rv.Instantaneos) if (v.Pid == pid) return v.Valor;
            return double.NaN;
        }

        static string Cant(int n, string uno, string varios) { return n + " " + (n == 1 ? uno : varios); }
    }
}

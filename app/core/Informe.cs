// MCKAY CARSCAN - Informe e historial: cada revisión queda guardada como una página que se puede imprimir o pasar a PDF
// Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE).

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;

namespace McKayCarScan
{
    public class EntradaHistorial
    {
        public DateTime Fecha;
        public string Patente, Vin, Marca, Anio, Resultado, ResultadoTexto, Archivo, Tipo = "revision";
        public int Codigos;
        public bool EsVirtual, EsRegistro, EsSimulado;
        public string FechaTexto { get { return Fecha.ToString("dd/MM/yyyy HH:mm"); } }
        public string Titulo { get { return (EsRegistro ? (EsSimulado ? "[Registro de auto virtual] " : "[Registro guardado] ") : EsVirtual ? "[Prueba con auto virtual] " : "") + (Tipo == "manejo" ? "Prueba de manejo · " : "") + (Patente.Length > 0 ? Patente : (Vin.Length > 0 ? Vin : "Auto sin identificar")) + (Marca.Length > 0 ? " · " + Marca : "") + (Anio.Length > 0 ? " " + Anio : ""); } }
    }

    public static class Historial
    {
        public static string Carpeta = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "McKayCarScan", "historial");
        static string Indice { get { return Path.Combine(Carpeta, "historial.tsv"); } }

        // Lo de los autos virtuales no va al historial. El informe se arma igual, aparte, para poder verlo o pasarlo a PDF.
        public static bool IncluirVirtuales;      // solo para las pruebas automáticas
        public static string CarpetaPruebas { get { return Carpeta + "-pruebas"; } }
        const int PruebasQueQuedan = 10;
        static bool Aparte(bool simulado) { return simulado && !IncluirVirtuales; }

        static string GuardarAparte(string nombre, string html)
        {
            Directory.CreateDirectory(CarpetaPruebas);
            string ruta = Path.Combine(CarpetaPruebas, nombre);
            File.WriteAllText(ruta, html, new UTF8Encoding(true));
            try
            {
                var viejos = new List<string>(Directory.GetFiles(CarpetaPruebas, "*.html"));
                viejos.Sort(StringComparer.Ordinal);      // el nombre empieza con la fecha
                for (int i = 0; i < viejos.Count - PruebasQueQuedan; i++) if (viejos[i] != ruta) File.Delete(viejos[i]);
            }
            catch { }   // si uno está abierto queda para la próxima
            return ruta;
        }

        static string Limpio(string s) { return (s ?? "").Replace("\t", " ").Replace("\r", " ").Replace("\n", " "); }

        public static string Guardar(Revision rv)
        {
            if (Aparte(rv.EsSimulado)) return GuardarAparte(NombreDe(rv), Informe.Html(rv));
            Directory.CreateDirectory(Carpeta);
            string nombre = NombreDe(rv);
            string ruta = Path.Combine(Carpeta, nombre);
            File.WriteAllText(ruta, Informe.Html(rv), new UTF8Encoding(true));
            File.AppendAllText(Indice, Linea(rv, nombre) + Environment.NewLine, new UTF8Encoding(false));
            return ruta;
        }

        static string Linea(Revision rv, string nombre)
        {
            return string.Join("\t", new[] { rv.Fecha.ToString("o"), Limpio(rv.Patente), Limpio(rv.Vin), Limpio(rv.Marca), Limpio(rv.AnioModelo), rv.Resultado, Limpio(rv.ResultadoTexto), rv.Codigos.Count.ToString(), nombre, rv.EsRegistro ? (rv.EsSimulado ? "3" : "2") : rv.EsVirtual ? "1" : "0", "revision" });
        }

        static string NombreDe(Revision rv) { return rv.Fecha.ToString("yyyyMMdd-HHmmss") + "-" + Seguro(rv.Patente.Length > 0 ? rv.Patente : (rv.Vin.Length > 0 ? rv.Vin : "auto")) + ".html"; }

        // Vuelve a escribir un informe ya guardado (cambió la patente, los km o las notas) sin dejar el anterior duplicado.
        // Primero escribe lo nuevo y al final borra lo viejo: si algo falla en el medio, no se pierde nada.
        public static string Actualizar(Revision rv, string rutaVieja)
        {
            string vieja = string.IsNullOrEmpty(rutaVieja) ? "" : Path.GetFileName(rutaVieja);
            if (vieja.Length == 0) return Guardar(rv);
            if (Aparte(rv.EsSimulado))
            {
                string nueva = GuardarAparte(NombreDe(rv), Informe.Html(rv));
                if (!string.Equals(Path.GetFileName(nueva), vieja, StringComparison.OrdinalIgnoreCase)) { try { File.Delete(Path.Combine(CarpetaPruebas, vieja)); } catch { } }
                return nueva;
            }
            Directory.CreateDirectory(Carpeta);
            string nombre = NombreDe(rv), ruta = Path.Combine(Carpeta, nombre), prov = ruta + ".tmp", indProv = Indice + ".tmp";
            File.WriteAllText(prov, Informe.Html(rv), new UTF8Encoding(true));
            var lineas = new List<string>();
            if (File.Exists(Indice)) foreach (var l in File.ReadAllLines(Indice, Encoding.UTF8)) { var p = l.Split('\t'); if (p.Length < 9 || (p[8] != vieja && p[8] != nombre)) lineas.Add(l); }
            lineas.Add(Linea(rv, nombre));
            File.WriteAllLines(indProv, lineas.ToArray(), new UTF8Encoding(false));
            Cambiar(prov, ruta);
            Cambiar(indProv, Indice);
            if (!string.Equals(nombre, vieja, StringComparison.OrdinalIgnoreCase)) { try { File.Delete(Path.Combine(Carpeta, vieja)); } catch { } }
            return ruta;
        }

        static void Cambiar(string nuevo, string destino)
        {
            if (File.Exists(destino)) File.Replace(nuevo, destino, null); else File.Move(nuevo, destino);
        }

        public static string GuardarManejo(ResultadoManejo r)
        {
            string nombre = r.Fecha.ToString("yyyyMMdd-HHmmss") + "-manejo-" + Seguro(r.Patente.Length > 0 ? r.Patente : "auto") + ".html";
            if (Aparte(r.EsSimulado)) return GuardarAparte(nombre, Informe.HtmlManejo(r));
            Directory.CreateDirectory(Carpeta);
            string ruta = Path.Combine(Carpeta, nombre);
            File.WriteAllText(ruta, Informe.HtmlManejo(r), new UTF8Encoding(true));
            string linea = string.Join("\t", new[] { r.Fecha.ToString("o"), Limpio(r.Patente), "", Limpio(r.Auto), "", r.Resultado, Limpio(r.ResultadoTexto), r.CodigosNuevos.Count.ToString(), nombre, r.EsRegistro ? (r.EsSimulado ? "3" : "2") : r.EsVirtual ? "1" : "0", "manejo" });
            File.AppendAllText(Indice, linea + Environment.NewLine, new UTF8Encoding(false));
            return ruta;
        }

        static string Seguro(string s)
        {
            var sb = new StringBuilder();
            foreach (char c in s) if (char.IsLetterOrDigit(c)) sb.Append(char.ToUpperInvariant(c));
            return sb.Length > 0 ? sb.ToString() : "auto";
        }

        // Agrega al informe la imagen del resumen visual (la arma la ventana)
        public static void AgregarImagen(string ruta, string pngBase64)
        {
            if (string.IsNullOrEmpty(ruta) || !File.Exists(ruta) || string.IsNullOrEmpty(pngBase64)) return;
            string html = File.ReadAllText(ruta, Encoding.UTF8);
            if (html.IndexOf("<!--VISUAL-->", StringComparison.Ordinal) < 0) return;
            html = html.Replace("<!--VISUAL-->", "<img alt=\"Resumen visual\" src=\"data:image/png;base64," + pngBase64 + "\" style=\"width:100%;border-radius:12px;background:#14181C;margin:4px 0 8px\">");
            File.WriteAllText(ruta, html, new UTF8Encoding(true));
        }

        public static List<EntradaHistorial> Leer()
        {
            var r = new List<EntradaHistorial>();
            if (!File.Exists(Indice)) return r;
            foreach (var l in File.ReadAllLines(Indice, Encoding.UTF8))
            {
                var p = l.Split('\t');
                if (p.Length < 9) continue;
                DateTime f;
                if (!DateTime.TryParse(p[0], CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out f)) continue;
                int n; int.TryParse(p[7], out n);
                var e = new EntradaHistorial { Fecha = f, Patente = p[1], Vin = p[2], Marca = p[3], Anio = p[4], Resultado = p[5], ResultadoTexto = p[6], Codigos = n, Archivo = Path.Combine(Carpeta, p[8]), EsVirtual = p.Length > 9 && p[9] != "0", EsRegistro = p.Length > 9 && (p[9] == "2" || p[9] == "3"), EsSimulado = p.Length > 9 && (p[9] == "1" || p[9] == "3"), Tipo = p.Length > 10 ? p[10] : "revision" };
                if (Aparte(e.EsSimulado)) continue;      // las pruebas guardadas por versiones anteriores tampoco se muestran
                if (File.Exists(e.Archivo)) r.Add(e);
            }
            r.Sort(delegate(EntradaHistorial a, EntradaHistorial b) { return b.Fecha.CompareTo(a.Fecha); });
            return r;
        }
    }

    public static class Informe
    {
        static string E(string s) { return System.Net.WebUtility.HtmlEncode(s ?? ""); }
        static string Color(string nivel) { return nivel == "problema" ? "#C62828" : nivel == "atencion" ? "#B26A00" : nivel == "ok" ? "#2E7D32" : "#546E7A"; }
        static string Fondo(string nivel) { return nivel == "problema" ? "#FDECEA" : nivel == "atencion" ? "#FFF4E0" : nivel == "ok" ? "#E8F5E9" : "#ECEFF1"; }

        public static string Html(Revision rv)
        {
            var ci = new CultureInfo("es-AR");
            var sb = new StringBuilder();
            sb.Append("<!DOCTYPE html><html lang=\"es\"><head><meta charset=\"utf-8\"><title>Revisión ").Append(E(rv.Patente.Length > 0 ? rv.Patente : rv.Vin)).Append(" - McKay CarScan</title>");
            sb.Append("<style>body{font-family:'Segoe UI',Arial,sans-serif;color:#1B2026;margin:32px auto;max-width:820px;font-size:14px;line-height:1.45}h1{font-size:24px;margin:0}h2{font-size:16px;margin:26px 0 8px;border-bottom:2px solid #4A9BE8;padding-bottom:4px}.sub{color:#5B6370}.res{border-radius:10px;padding:14px 18px;margin:18px 0;font-size:18px;font-weight:600}.h{border-radius:8px;padding:8px 12px;margin:6px 0}.h b{display:block}table{border-collapse:collapse;width:100%}td,th{text-align:left;padding:6px 8px;border-bottom:1px solid #E2E6EC;vertical-align:top}th{color:#5B6370;font-weight:600;width:38%}.pie{color:#8A93A0;font-size:12px;margin-top:30px}.tag{display:inline-block;border-radius:6px;padding:1px 7px;font-size:12px;font-weight:600}@media print{body{margin:10mm}}</style></head><body>");
            sb.Append("<h1>Revisión de auto usado</h1><div class=\"sub\">McKay CarScan · ").Append(rv.Fecha.ToString("dd/MM/yyyy HH:mm")).Append("</div>");
            if (rv.EsVirtual) sb.Append(rv.EsRegistro ? (rv.EsSimulado ? BannerRegistroVirtual : BannerRegistro) : BannerVirtual);
            if (rv.AvisoAdaptador.Length > 0) sb.Append("<div class=\"h\" style=\"background:#FFF4E0\"><b style=\"color:#B26A00\">Aviso sobre el adaptador</b>").Append(E(rv.AvisoAdaptador)).Append("</div>");
            sb.AppendFormat("<div class=\"res\" style=\"background:{0};color:{1}\">{2}</div>", Fondo(rv.Resultado), Color(rv.Resultado), E(rv.ResultadoTexto));
            HtmlLectura(sb, rv.Lectura);
            sb.Append("<!--VISUAL-->");

            sb.Append("<h2>El auto</h2><table>");
            Fila(sb, "Patente", rv.Patente);
            Fila(sb, "VIN (número de chasis)", rv.Vin.Length > 0 ? rv.Vin : "El auto no lo informa");
            Fila(sb, "Fabricante (según el VIN)", rv.Marca);
            Fila(sb, "Año de modelo (según el VIN)", rv.AnioModelo);
            Fila(sb, "Combustible", rv.Combustible);
            Fila(sb, "Norma OBD", rv.Norma);
            Fila(sb, "Km del tablero (anotados)", rv.KmTablero);
            Fila(sb, "Odómetro de la computadora", double.IsNaN(rv.Odometro) ? "No lo informa" : rv.Odometro.ToString("N0", ci) + " km");
            Fila(sb, "Computadoras que contestaron", string.Join(", ", rv.Computadoras.ToArray()));
            Fila(sb, "Protocolo", rv.Protocolo);
            Fila(sb, "Adaptador", rv.Adaptador);
            sb.Append("</table>");

            sb.Append("<h2>Qué se encontró</h2>");
            foreach (var h in rv.Hallazgos)
                sb.AppendFormat("<div class=\"h\" style=\"background:{0}\"><b style=\"color:{1}\">{2}</b>{3}</div>", Fondo(h.Nivel), Color(h.Nivel), E(h.Titulo), E(h.Detalle));

            sb.Append("<h2>Errores</h2>");
            if (rv.FaltaLeer.Count > 0) sb.Append("<p><b>No se pudo leer: ").Append(E(string.Join(", ", rv.FaltaLeer.ToArray()))).Append(".</b></p>");
            else if (rv.Codigos.Count == 0) sb.Append("<p>El auto no informó errores.</p>");
            foreach (var c in rv.Codigos)
            {
                var i = c.Info ?? CodigosDb.Buscar(c.Codigo);
                sb.AppendFormat("<div class=\"h\" style=\"background:{0}\"><b style=\"color:{1}\">{2} · {3}</b><span class=\"tag\" style=\"background:#fff\">{4} · {5}</span>", Fondo(i.Gravedad), Color(i.Gravedad), E(c.Codigo), E(i.Titulo), E(c.Tipo), E(c.Modulo));
                if (i.QueEs.Length > 0) sb.Append("<div>").Append(E(i.QueEs)).Append("</div>");
                if (i.Causas.Count > 0) sb.Append("<div><i>Causas comunes:</i> ").Append(E(string.Join("; ", i.Causas.ToArray()))).Append("</div>");
                if (i.Mecanico.Length > 0) sb.Append("<div><i>Para el mecánico:</i> ").Append(E(i.Mecanico)).Append("</div>");
                sb.Append("</div>");
            }

            sb.Append("<h2>Contadores</h2><table>");
            Fila(sb, "Km desde el último borrado de errores", Num(rv.KmDesdeBorrado, " km", ci));
            Fila(sb, "Arranques en caliente desde el borrado", Num(rv.ArranquesDesdeBorrado, "", ci));
            Fila(sb, "Minutos de motor desde el borrado", Num(rv.MinutosDesdeBorrado, " min", ci));
            Fila(sb, "Km con la luz de falla prendida", Num(rv.KmConLuz, " km", ci));
            Fila(sb, "Minutos con la luz de falla prendida", Num(rv.MinutosConLuz, " min", ci));
            Fila(sb, "Batería", double.IsNaN(rv.TensionBateria) ? "" : rv.TensionBateria.ToString("N1", ci) + " V");
            foreach (var v in rv.Instantaneos) Fila(sb, v.Nombre, v.Texto);
            sb.Append("</table>");

            if (rv.Monitores != null && rv.Monitores.Lista.Count > 0)
            {
                sb.Append("<h2>Autochequeos de emisiones</h2><table>");
                foreach (var m in rv.Monitores.Lista) Fila(sb, m.Nombre, m.Completo ? "Completo" : "Sin terminar");
                sb.Append("</table>");
            }
            if (rv.Modo06.Count > 0)
            {
                sb.Append("<h2>Autochequeos detallados (modo 06)</h2><table>");
                foreach (var p in rv.Modo06) Fila(sb, p.Nombre, p.Detalle);
                sb.Append("</table>");
            }
            if (rv.Foto != null)
            {
                sb.Append("<h2>Foto del momento de la falla (").Append(E(rv.Foto.CodigoQueLaProvoco)).Append(")</h2><table>");
                foreach (var v in rv.Foto.Valores) Fila(sb, v.Nombre, v.Texto);
                sb.Append("</table>");
            }
            if (rv.Notas.Length > 0) sb.Append("<h2>Notas</h2><p>").Append(E(rv.Notas)).Append("</p>");
            sb.Append("<div class=\"pie\">Este informe muestra lo que las computadoras del auto informan por OBD-II. No reemplaza la revisión de un mecánico: hay fallas (mecánicas, de chapa, de módulos que no se leen por OBD) que no aparecen acá. Hecho con McKay CarScan.</div>");
            sb.Append("</body></html>");
            return sb.ToString();
        }

        public const string BannerVirtual = "<div class=\"res\" style=\"background:#E3F2FD;color:#1565C0;font-size:15px\">PRUEBA CON UN AUTO VIRTUAL: estos datos son simulados, no son de un auto real.</div>";
        public const string BannerRegistro = "<div class=\"res\" style=\"background:#E3F2FD;color:#1565C0;font-size:15px\">REGISTRO GUARDADO: se repitió una grabación, el auto no estaba conectado. El final del número de chasis está tapado con ceros.</div>";
        public const string BannerRegistroVirtual = "<div class=\"res\" style=\"background:#E3F2FD;color:#1565C0;font-size:15px\">REGISTRO GUARDADO DE UN AUTO VIRTUAL: estos datos son simulados, no son de un auto real.</div>";
        const string Estilo = "<style>body{font-family:'Segoe UI',Arial,sans-serif;color:#1B2026;margin:32px auto;max-width:820px;font-size:14px;line-height:1.45}h1{font-size:24px;margin:0}h2{font-size:16px;margin:26px 0 8px;border-bottom:2px solid #4A9BE8;padding-bottom:4px}.sub{color:#5B6370}.res{border-radius:10px;padding:14px 18px;margin:18px 0;font-size:18px;font-weight:600}.h{border-radius:8px;padding:8px 12px;margin:6px 0}.h b{display:block}table{border-collapse:collapse;width:100%}td,th{text-align:left;padding:6px 8px;border-bottom:1px solid #E2E6EC;vertical-align:top}th{color:#5B6370;font-weight:600;width:38%}.pie{color:#8A93A0;font-size:12px;margin-top:30px}@media print{body{margin:10mm}}</style>";

        static void HtmlLectura(StringBuilder sb, CalidadLectura q)
        {
            if (!q.Terminada) return;
            sb.AppendFormat("<h2>Qué tan confiable fue la lectura</h2><div class=\"h\" style=\"background:{0}\"><b style=\"color:{1}\">{2}</b>{3} {4}</div><table>", Fondo(q.Nivel), Color(q.Nivel), E(q.Titulo), E(q.Texto), E(q.QueHacer));
            foreach (var p in q.Ordenados)
            {
                string que = p.Estado == "ok" ? "Bien" : p.Estado == "noinforma" ? "No lo informa" : p.Estado == "dudoso" ? "Dudoso" : "Falló";
                string nivel = p.Estado == "ok" ? "ok" : p.Estado == "noinforma" ? "info" : p.Estado == "dudoso" ? "atencion" : "problema";
                sb.AppendFormat("<tr><th>{0}{1}</th><td><b style=\"color:{2}\">{3}</b> {4}</td></tr>", E(p.Nombre), p.Importante && (p.Estado == "fallo" || p.Estado == "dudoso") ? " (importante)" : "", Color(nivel), que, E(p.Detalle));
            }
            sb.Append("</table>");
        }

        public static string HtmlManejo(ResultadoManejo r)
        {
            var ci = new CultureInfo("es-AR");
            var sb = new StringBuilder();
            sb.Append("<!DOCTYPE html><html lang=\"es\"><head><meta charset=\"utf-8\"><title>Prueba de manejo - McKay CarScan</title>").Append(Estilo).Append("</head><body>");
            sb.Append("<h1>Prueba de manejo</h1><div class=\"sub\">McKay CarScan · ").Append(r.Fecha.ToString("dd/MM/yyyy HH:mm")).Append(r.Patente.Length > 0 ? " · " + E(r.Patente) : "").Append(r.Auto.Length > 0 ? " · " + E(r.Auto) : "").Append("</div>");
            if (r.EsVirtual) sb.Append(r.EsRegistro ? (r.EsSimulado ? BannerRegistroVirtual : BannerRegistro) : BannerVirtual);
            sb.AppendFormat("<div class=\"res\" style=\"background:{0};color:{1}\">{2}</div>", Fondo(r.Resultado), Color(r.Resultado), E(r.ResultadoTexto));
            sb.Append("<!--VISUAL-->");
            sb.Append("<h2>El recorrido</h2><table>");
            Fila(sb, "Duración", r.Minutos.ToString("N1", ci) + " min");
            Fila(sb, "Distancia aproximada", r.KmAprox.ToString("N1", ci) + " km");
            Fila(sb, "Velocidad máxima", r.VelMax.ToString("N0", ci) + " km/h");
            Fila(sb, "Vueltas máximas", r.RpmMax.ToString("N0", ci) + " rpm");
            Fila(sb, "Temperatura máxima del motor", double.IsNaN(r.TempMax) ? "" : r.TempMax.ToString("N0", ci) + " °C");
            Fila(sb, "Tensión de carga", double.IsNaN(r.VoltMin) ? "" : r.VoltMin.ToString("N1", ci) + " a " + r.VoltMax.ToString("N1", ci) + " V");
            Fila(sb, "Corrección de mezcla promedio", double.IsNaN(r.MezclaProm) ? "" : r.MezclaProm.ToString("+0.0;-0.0", ci) + " %");
            Fila(sb, "Lecturas grabadas", r.Muestras.ToString("N0", ci));
            sb.Append("</table><h2>Qué se encontró</h2>");
            foreach (var h in r.Hallazgos)
                sb.AppendFormat("<div class=\"h\" style=\"background:{0}\"><b style=\"color:{1}\">{2}</b>{3}</div>", Fondo(h.Nivel), Color(h.Nivel), E(h.Titulo), E(h.Detalle));
            if (r.Modo06.Count > 0)
            {
                sb.Append("<h2>Autochequeos detallados (modo 06)</h2><table>");
                foreach (var p in r.Modo06) Fila(sb, p.Nombre, p.Detalle);
                sb.Append("</table>");
            }
            sb.Append("<div class=\"pie\">Hecho con McKay CarScan. Lo que muestra es lo que la computadora del motor informa por OBD-II; no reemplaza la revisión de un mecánico.</div></body></html>");
            return sb.ToString();
        }

        static string Num(double v, string unidad, CultureInfo ci) { return double.IsNaN(v) ? "El auto no lo informa" : v.ToString("N0", ci) + unidad; }

        static void Fila(StringBuilder sb, string a, string b)
        {
            if (string.IsNullOrEmpty(b)) return;
            sb.Append("<tr><th>").Append(E(a)).Append("</th><td>").Append(E(b)).Append("</td></tr>");
        }
    }

    // Trabajo en segundo plano: la ventana pregunta cada tanto cómo va (así no se congela)
    public class Tarea
    {
        public volatile string Paso = "";
        public volatile int Porcentaje;
        public volatile bool Terminada;
        public volatile bool Cancelada;
        public object Resultado;
        public string Error;
        Thread hilo;

        public delegate object Trabajo(Tarea t);

        public static Tarea Iniciar(Trabajo trabajo)
        {
            var t = new Tarea();
            t.hilo = new Thread(delegate()
            {
                try { t.Resultado = trabajo(t); }
                catch (Exception ex) { t.Error = ex.Message; }
                finally { t.Terminada = true; }
            });
            t.hilo.IsBackground = true;
            t.hilo.Start();
            return t;
        }

        public void Avisar(string paso, int pct) { Paso = paso; Porcentaje = pct; }
        public void Esperar(int ms) { if (hilo != null) hilo.Join(ms); }
    }

    // Mientras se lee o se graba, Windows no apaga la pantalla ni suspende la compu sola.
    // Vale para el hilo que lo pide y se termina con él. Cerrar la tapa la suspende igual.
    public static class Energia
    {
        [System.Runtime.InteropServices.DllImport("kernel32.dll")]
        static extern uint SetThreadExecutionState(uint estado);
        const uint Continuo = 0x80000000, Sistema = 1, Pantalla = 2;
        public static bool NoSuspender()
        {
            try { return SetThreadExecutionState(Continuo | Sistema | Pantalla) != 0; } catch { return false; }
        }
    }

    // Lo que la ventana llama: une todo en pasos simples
    public partial class Sesion
    {
        public Obd Obd;
        public Revision Ultima;
        public string UltimoInforme = "";
        public readonly Dictionary<int, ValorPid> EnVivo = new Dictionary<int, ValorPid>();
        public readonly Dictionary<int, List<double>> Historia = new Dictionary<int, List<double>>();
        public List<int> PidsEnVivo = new List<int>();

        public readonly Registrador Registrador = new Registrador();

        // Guarda toda la conversación con el adaptador en la carpeta (el Escritorio) y devuelve el archivo
        public string GuardarRegistro(string carpeta)
        {
            if (Registrador.Vacio) throw new Exception("Todavía no hay nada para guardar: primero tocá Conectar.");
            string ruta = Path.Combine(carpeta, "McKay-CarScan registro " + DateTime.Now.ToString("yyyy-MM-dd HHmmss", CultureInfo.InvariantCulture) + ".txt");
            Registrador.Guardar(ruta);
            return ruta;
        }

        public Tarea Conectar(string modo, string destino)
        {
            Desconectar();
            Ultima = null; UltimoInforme = "";      // lo que siga es de otro auto hasta que se lo lea
            Modelos.OlvidarElegidosDeRegistro();
            if (modo == "registro")
            {
                // Repetir un registro no se vuelve a grabar: no pisa lo que haya del auto real
                return Tarea.Iniciar(delegate(Tarea t) { return ConectarCanal(t, modo, destino); });
            }
            return Tarea.Iniciar(delegate(Tarea t)
            {
                Registrador.EmpezarConexion(modo == "virtual" ? "auto virtual " + destino : modo == "wifi" ? "WiFi" : string.IsNullOrEmpty(destino) ? "USB o Bluetooth, buscando el puerto" : "puerto " + destino, modo == "virtual");
                try { return ConectarCanal(t, modo, destino); }
                catch (Exception ex) { Registrador.Nota("NO CONECTÓ: " + ex.Message); CopiarRegistro(); throw; }
            });
        }

        Obd ConectarCanal(Tarea t, string modo, string destino)
        {
            ICanal canal;
            string puertoCom = ""; int velocidad = 0;
            if (modo == "virtual") canal = new CanalVirtual(AutoVirtual.Crear(destino));
            else if (modo == "registro") canal = new CanalRepetido(destino);
            else if (modo == "wifi")
            {
                string host = "192.168.0.10"; int puerto = 35000;
                if (!string.IsNullOrEmpty(destino))
                {
                    var p = destino.Split(':');
                    host = p[0].Trim();
                    if (p.Length > 1) int.TryParse(p[1], out puerto);
                }
                canal = new CanalTcp(host, puerto);
            }
            else
            {
                // "" = buscarlo solo · "COM3" = ese puerto, a cualquier velocidad · "COM3@38400" = tal cual
                var p = (destino ?? "").Split('@');
                if (p.Length > 1 && int.TryParse(p[1], out velocidad) && velocidad > 0) { puertoCom = p[0]; canal = new CanalSerie(puertoCom, velocidad); }
                else
                {
                    var puertos = PuertoCom.Listar();
                    if (p[0].Length > 0) puertos.RemoveAll(delegate(PuertoCom x) { return x.Nombre != p[0]; });
                    t.Avisar("Buscando el adaptador en los puertos USB y Bluetooth...", 3);
                    string antes; int vAntes;
                    AdaptadorRecordado.Leer(out antes, out vAntes);
                    var b = new Buscador(delegate(string s) { t.Avisar(s, 3); }, Registrador, null);
                    canal = b.Buscar(puertos, antes, vAntes);
                    if (canal == null) throw new Exception(b.PorQueNo(puertos));
                    puertoCom = b.Puerto; velocidad = b.Velocidad;
                    AdaptadorRecordado.Guardar(puertoCom, velocidad);   // aunque el auto después no conteste, el adaptador es este
                }
            }
            var o = new Obd(modo == "registro" ? canal : new CanalRegistrado(canal, Registrador));
            try { o.Conectar(delegate(string s, int p) { t.Avisar(s, p); }); }
            catch { o.Dispose(); throw; }
            if (modo != "registro") Registrador.Conectado(o.Elm.ProtocoloTexto + " · " + (o.Chip.Length > 0 ? o.Chip : o.Elm.Version));
            if (puertoCom.Length > 0) AdaptadorRecordado.Guardar(puertoCom, velocidad);
            Obd = o;
            return o;
        }

        public Tarea Revisar(string patente, string km, string notas)
        {
            return Tarea.Iniciar(delegate(Tarea t)
            {
                if (Obd == null) throw new Exception("Primero conectá el adaptador.");
                Energia.NoSuspender();
                lock (this)
                {
                    Ultima = null; UltimoInforme = "";
                    Revision rv;
                    try { rv = Obd.Revisar(delegate(string s, int p) { t.Avisar(s, p); }, patente, km); }
                    catch (Exception ex) { if (!Obd.EsRegistro) { Registrador.Nota("LA REVISIÓN SE CORTÓ: " + ex.Message); CopiarRegistro(); } throw; }
                    rv.Notas = notas ?? "";
                    Ultima = rv;
                    var cods = new List<string>();
                    foreach (var c in rv.Codigos) cods.Add(c.Codigo + "/" + c.Tipo);
                    if (!rv.EsRegistro) Registrador.Nota("Revisión terminada: " + rv.Resultado + " · códigos: " + (cods.Count == 0 ? "ninguno" : string.Join(" ", cods.ToArray())) + " · lectura: " + rv.Lectura.Titulo);
                    if (!rv.EsRegistro) CopiarRegistro();
                    if (!rv.EsRegistro) AnotarFichas(rv);
                    try { UltimoInforme = Historial.Guardar(rv); } catch { UltimoInforme = ""; }
                    MemoriaKm.Guardar(rv);
                    return rv;
                }
            });
        }

        // Agrega la patente, los km y las notas a la revisión que ya está hecha: no le vuelve a preguntar nada al auto
        // Devuelve "" o por qué no se pudo guardar el informe.
        public string Completar(string patente, string km, string notas)
        {
            var rv = Ultima;
            if (rv == null) return "";
            rv.Patente = patente ?? ""; rv.KmTablero = km ?? ""; rv.Notas = notas ?? "";
            Modelos.PasarAPatente(rv.Vin, rv.Patente);
            McKayCarScan.Obd.Reconocer(rv);
            MemoriaKm.Buscar(rv);
            Evaluador.Evaluar(rv);
            MemoriaKm.Guardar(rv);
            try { UltimoInforme = Historial.Actualizar(rv, UltimoInforme); return ""; }
            catch (Exception ex) { return ex.Message; }
        }

        // Deja anotado en el registro de dónde salió cada cosa: si una fuente resulta falsa, se sabe en qué revisiones se usó
        void AnotarFichas(Revision rv)
        {
            var ids = new List<string>();
            foreach (var c in rv.Juntos()) { string id = Fichas.DeCodigo(c.Codigo, rv.Familia).Id; if (!ids.Contains(id)) ids.Add(id); }
            foreach (var k in rv.Kms) if (!ids.Contains(k.Ficha)) ids.Add(k.Ficha);
            foreach (var m in rv.Modulos) if (m.Contesto && !ids.Contains(m.Ficha)) ids.Add(m.Ficha);
            if (ids.Count > 0) Registrador.Nota("Fichas usadas: " + string.Join(" | ", ids.ToArray()));
        }

        // Lee los errores del airbag y los suma a la revisión que ya está hecha. Es un botón aparte y solo lee
        public Tarea LeerAirbag()
        {
            return Tarea.Iniciar(delegate(Tarea t)
            {
                if (Obd == null) throw new Exception("Primero conectá el adaptador.");
                var rv = Ultima;
                if (rv == null) throw new Exception("Primero hacé la revisión.");
                lock (this)
                {
                    var m = Obd.LeerAirbag(rv.Auto.Marca.Length > 0 ? rv.Auto.Marca : rv.Marca, delegate(string s, int p) { t.Avisar(s, p); });
                    rv.Airbag = m;
                    if (!rv.EsRegistro) Registrador.Nota("Airbag: " + m.Estado + " · " + m.Detalle);
                    Evaluador.Evaluar(rv);
                    try { UltimoInforme = Historial.Actualizar(rv, UltimoInforme); } catch { }
                    if (!rv.EsRegistro) CopiarRegistro();
                    return m;
                }
            });
        }

        // Lo que no se pudo leer la última vez que se pidieron solo los errores
        public string FaltoLeer = "";

        public Tarea LeerCodigos()
        {
            return Tarea.Iniciar(delegate(Tarea t)
            {
                if (Obd == null) throw new Exception("Primero conectá el adaptador.");
                lock (this)
                {
                    if (Obd.NoSeGrabo("03") || Obd.NoSeGrabo("07")) throw new Exception("Este registro no tiene la lectura de errores: cuando se grabó no se le preguntó al auto.");
                    var l = new List<CodigoLeido>();
                    t.Avisar("Buscando errores guardados...", 20);
                    l.AddRange(Obd.LeerCodigos("03", "Guardado"));
                    t.Avisar("Buscando errores pendientes...", 55);
                    l.AddRange(Obd.LeerCodigos("07", "Pendiente"));
                    t.Avisar("Buscando errores permanentes...", 85);
                    l.AddRange(Obd.LeerCodigos("0A", "Permanente"));
                    if (Ultima != null) foreach (var c in l) if (!c.Info.Conocido) c.Info = CodigosDb.Buscar(c.Codigo, Ultima.Familia);
                    var falta = Obd.QueFaltaLeer(Obd.LeerMonitores(), l);
                    FaltoLeer = string.Join(", ", falta.ToArray());
                    if (l.Count == 0 && falta.Count > 0) throw new Exception("No se pudo leer: " + FaltoLeer + ". Que no aparezcan no quiere decir que el auto no los tenga. Probá de nuevo.");
                    return l;
                }
            });
        }

        // --- Copia automática del registro, por si se cierra la app sin guardarlo (solo adaptadores de verdad)
        public static string CarpetaCopias = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "McKayCarScan", "registros");
        public const int CopiasQueQuedan = 20;
        DateTime ultimaCopia = DateTime.MinValue;

        public string CopiarRegistro()
        {
            try
            {
                if (!Registrador.HayReal) return "";
                Directory.CreateDirectory(CarpetaCopias);
                string ruta = Path.Combine(CarpetaCopias, "copia " + Registrador.Inicio.ToString("yyyy-MM-dd HHmmss", CultureInfo.InvariantCulture) + ".txt");
                Registrador.Copiar(ruta);
                ultimaCopia = DateTime.UtcNow;
                var viejas = new List<string>(Directory.GetFiles(CarpetaCopias, "copia *.txt"));
                viejas.Sort(StringComparer.Ordinal);
                for (int i = 0; i < viejas.Count - CopiasQueQuedan; i++) File.Delete(viejas[i]);
                return ruta;
            }
            catch { return ""; }   // una copia que no se pudo hacer no tiene que cortar la lectura
        }
        void CopiarCadaTanto() { if ((DateTime.UtcNow - ultimaCopia).TotalMinutes >= 2) CopiarRegistro(); }

        public string Registro()
        {
            return Registrador.Texto(2000);
        }

        public static List<InfoCodigo> Buscar(string texto, int max)
        {
            var r = new List<InfoCodigo>();
            if (string.IsNullOrEmpty(texto)) return r;
            string t = texto.Trim();
            foreach (var i in CodigosDb.Todos)
            {
                if (i.Codigo.StartsWith(t, StringComparison.OrdinalIgnoreCase) || i.Titulo.IndexOf(t, StringComparison.CurrentCultureIgnoreCase) >= 0) r.Add(i);
                if (r.Count >= max) break;
            }
            r.Sort(delegate(InfoCodigo a, InfoCodigo b) { return string.CompareOrdinal(a.Codigo, b.Codigo); });
            return r;
        }

        // Datos en vivo: lee los PIDs elegidos una y otra vez hasta que se cancele
        public Tarea EnVivoIniciar()
        {
            EmpezarVivo();
            return Tarea.Iniciar(delegate(Tarea t)
            {
                if (Obd == null) throw new Exception("Primero conectá el adaptador.");
                Energia.NoSuspender();
                while (!t.Cancelada)
                {
                    var lista = new List<int>(PidsEnVivo);
                    if (lista.Count == 0) { Thread.Sleep(200); continue; }
                    foreach (int pid in lista)
                    {
                        if (t.Cancelada) break;
                        ValorPid v;
                        lock (this) { v = Obd.LeerPidMotor(pid); }
                        AnotarVivo(pid, v);
                    }
                    CopiarCadaTanto();
                }
                return null;
            });
        }

        readonly Dictionary<int, int> fallasSeguidas = new Dictionary<int, int>();
        DateTime ultimaRespuesta = DateTime.UtcNow;
        bool perdido;

        void EmpezarVivo() { lock (EnVivo) { EnVivo.Clear(); fallasSeguidas.Clear(); ultimaRespuesta = DateTime.UtcNow; perdido = false; } }
        public void MarcarPerdido() { lock (EnVivo) perdido = true; }

        void AnotarVivo(int pid, ValorPid v)
        {
            lock (EnVivo)
            {
                if (v == null) { int n; fallasSeguidas.TryGetValue(pid, out n); fallasSeguidas[pid] = n + 1; return; }
                fallasSeguidas[pid] = 0;
                ultimaRespuesta = DateTime.UtcNow;
                EnVivo[pid] = v;
                List<double> h;
                if (!Historia.TryGetValue(pid, out h)) { h = new List<double>(); Historia[pid] = h; }
                h.Add(v.Valor);
                if (h.Count > 240) h.RemoveAt(0);
            }
        }

        // El último valor ya no vale: no llegó dos veces seguidas, o el auto lleva 8 segundos sin contestar nada
        public bool SinDato(int pid, bool leyendo)
        {
            lock (EnVivo)
            {
                int n; fallasSeguidas.TryGetValue(pid, out n);
                return perdido || n >= 2 || (leyendo && (DateTime.UtcNow - ultimaRespuesta).TotalSeconds > 8);
            }
        }

        public List<double> HistoriaDe(int pid)
        {
            lock (EnVivo)
            {
                List<double> h;
                return Historia.TryGetValue(pid, out h) ? new List<double>(h) : new List<double>();
            }
        }

        public ValorPid ValorDe(int pid)
        {
            lock (EnVivo) { ValorPid v; return EnVivo.TryGetValue(pid, out v) ? v : null; }
        }

        public void Desconectar()
        {
            if (Obd != null)
            {
                bool real = !Obd.EsVirtual;
                try { Obd.Dispose(); } catch { }
                if (real) CopiarRegistro();
            }
            Obd = null;
            lock (EnVivo) { EnVivo.Clear(); Historia.Clear(); }
        }

        public static PuertoCom[] Puertos() { return PuertoCom.Listar().ToArray(); }
    }
}

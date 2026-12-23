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
        public string Imagen = "", Km = "", Modelo = "", KmResultado = "";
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

        // Si el último renglón quedó cortado (se apagó la compu), lo nuevo no se le pega
        static void Agregar(string linea)
        {
            string antes = "";
            if (File.Exists(Indice))
                using (var f = new FileStream(Indice, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                    if (f.Length > 0) { f.Seek(-1, SeekOrigin.End); if (f.ReadByte() != 10) antes = Environment.NewLine; }
            File.AppendAllText(Indice, antes + linea + Environment.NewLine, new UTF8Encoding(false));
        }

        static string Limpio(string s) { return (s ?? "").Replace("\t", " ").Replace("\r", " ").Replace("\n", " "); }

        public static string Guardar(Revision rv)
        {
            if (Aparte(rv.EsSimulado)) return GuardarAparte(NombreDe(rv), Informe.Html(rv));
            Directory.CreateDirectory(Carpeta);
            while (File.Exists(Path.Combine(Carpeta, NombreDe(rv)))) rv.Fecha = rv.Fecha.AddSeconds(1);      // dos en el mismo segundo no se pisan
            string nombre = NombreDe(rv);
            string ruta = Path.Combine(Carpeta, nombre);
            File.WriteAllText(ruta, Informe.Html(rv), new UTF8Encoding(true));
            Agregar(Linea(rv, nombre));
            return ruta;
        }

        public static Func<Revision, string> ImagenDe;      // la pone Imagenes.cs
        static string Linea(Revision rv, string nombre)
        {
            if (ImagenDe != null) { try { rv.Imagen = ImagenDe(rv); } catch { } }
            return string.Join("\t", new[] { rv.Fecha.ToString("o"), Limpio(rv.Patente), Limpio(rv.Vin), Limpio(rv.Marca), Limpio(rv.AnioModelo), rv.Resultado, Limpio(rv.ResultadoTexto), rv.Juntos().Count.ToString(), nombre, rv.EsRegistro ? (rv.EsSimulado ? "3" : "2") : rv.EsVirtual ? "1" : "0", "revision", Limpio(rv.Imagen), double.IsNaN(rv.Km.Referencia) ? "" : rv.Km.Referencia.ToString("0", CultureInfo.InvariantCulture), Limpio(rv.Auto.Reconocido ? rv.Auto.Titulo : ""), rv.Km.Resultado });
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
            Agregar(linea);
            return ruta;
        }

        static string Seguro(string s)
        {
            var sb = new StringBuilder();
            foreach (char c in s) if (char.IsLetterOrDigit(c)) sb.Append(char.ToUpperInvariant(c));
            return sb.Length > 0 ? sb.ToString() : "auto";
        }

        // Agrega al informe la imagen del resumen visual (la arma la ventana)
        public static void AgregarImagen(string ruta, string pngBase64) { AgregarImagen(ruta, pngBase64, null, null, 0); }
        // Al lado del auto, debajo de los km, van chicas hasta tres piezas de las que avisó falla: la imagen de cada una y su nombre
        public static void AgregarImagen(string ruta, string pngBase64, string[] piezas, string[] nombres, int faltan)
        {
            if (string.IsNullOrEmpty(ruta) || !File.Exists(ruta) || string.IsNullOrEmpty(pngBase64)) return;
            string html = File.ReadAllText(ruta, Encoding.UTF8);
            if (html.IndexOf("<!--VISUAL-->", StringComparison.Ordinal) < 0) return;
            html = html.Replace("<!--VISUAL-->", "<img alt=\"Resumen visual\" src=\"data:image/png;base64," + pngBase64 + "\" style=\"width:100%;border-radius:12px;background:#14181C\">");
            if (piezas != null && piezas.Length > 0 && html.IndexOf("<!--PIEZAS-->", StringComparison.Ordinal) >= 0)
            {
                var sb = new StringBuilder("<div class=\"pz\">");
                for (int i = 0; i < piezas.Length; i++) sb.Append("<div><img alt=\"\" src=\"data:image/png;base64,").Append(piezas[i]).Append("\">").Append(System.Net.WebUtility.HtmlEncode(nombres[i])).Append("</div>");
                sb.Append("</div>");
                sb.Append("<div class=\"pzp\">Piezas que nombró el auto").Append(faltan > 0 ? " (hay " + faltan + " más en la app)" : "").Append(". Dibujos de ejemplo.</div>");
                html = html.Replace("<!--PIEZAS-->", sb.ToString());
            }
            File.WriteAllText(ruta, html, new UTF8Encoding(true));
        }

        public static List<EntradaHistorial> Leer()
        {
            var r = new List<EntradaHistorial>();
            if (!File.Exists(Indice)) return r;
            string[] ls;
            try { ls = File.ReadAllLines(Indice, Encoding.UTF8); }
            catch (IOException) { System.Threading.Thread.Sleep(300); try { ls = File.ReadAllLines(Indice, Encoding.UTF8); } catch (IOException) { return r; } }
            foreach (var l in ls)
            {
                var p = l.Split('\t');
                if (p.Length < 9) continue;
                DateTime f;
                if (!DateTime.TryParse(p[0], CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out f)) continue;
                int n; int.TryParse(p[7], out n);
                var e = new EntradaHistorial { Fecha = f, Patente = p[1], Vin = p[2], Marca = p[3], Anio = p[4], Resultado = p[5], ResultadoTexto = p[6], Codigos = n, Archivo = Path.Combine(Carpeta, p[8]), EsVirtual = p.Length > 9 && p[9] != "0", EsRegistro = p.Length > 9 && (p[9] == "2" || p[9] == "3"), EsSimulado = p.Length > 9 && (p[9] == "1" || p[9] == "3"), Tipo = p.Length > 10 ? p[10] : "revision" };
                if (p.Length > 14) { e.Imagen = p[11]; e.Km = p[12]; e.Modelo = p[13]; e.KmResultado = p[14]; }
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

        // El informe: una sola hoja, para llevar o mandar. Lo técnico queda en la ficha de la app
        const string EstiloHoja = "<style>@page{size:A4;margin:11mm 12mm}*{box-sizing:border-box}body{font-family:'Segoe UI',Arial,sans-serif;color:#1B2026;margin:22px auto;max-width:780px;font-size:14.5px;line-height:1.38}h1{font-size:25px;margin:2px 0 3px;line-height:1.15}h2{font-size:15.5px;margin:15px 0 6px}.sub{color:#56606C;font-size:13.5px}.cab{display:flex;justify-content:space-between;gap:18px}.qr{width:128px;text-align:center;font-size:11.5px;color:#56606C;line-height:1.2;flex:none}.qr svg{width:128px;height:128px;display:block}.res{border-radius:12px;padding:12px 16px;margin:10px 0;font-size:20px;font-weight:700}.res small{display:block;font-size:13.5px;font-weight:400;color:#3A434D;margin-top:2px}.t4{display:flex;gap:8px}.t4>div{flex:1;border-radius:10px;padding:8px 11px;font-size:12.5px;color:#3A434D}.t4 b{display:block;font-size:15.5px;line-height:1.2}.dos{display:flex;gap:14px;align-items:flex-start;margin-top:10px}.dos>*{flex:1.15;min-width:0}.dos>*:first-child{flex:1}.pz{display:flex;gap:7px;margin-top:9px}.pz>div{flex:1;max-width:33%;font-size:11.5px;line-height:1.2;text-align:center;color:#3A434D}.pz img{display:block;width:100%;border-radius:8px;margin-bottom:3px;background:#15191D}.pzp{font-size:11px;color:#7C8591;margin-top:3px}table{border-collapse:collapse;width:100%}td,th{text-align:left;padding:4px 7px;border-bottom:1px solid #E2E6EC;vertical-align:top;font-size:13.5px}th{color:#56606C;font-weight:600}ul{margin:0;padding-left:19px}li{margin:2px 0}.av{border-radius:8px;padding:6px 11px;margin:7px 0;font-size:13px}.pie{color:#7C8591;font-size:11.5px;margin-top:12px;border-top:1px solid #E2E6EC;padding-top:6px}@media print{body{margin:0;max-width:none;font-size:13.6px;line-height:1.32}h2{margin:11px 0 4px}td,th{padding:3px 6px;font-size:13px}.res{font-size:18px;padding:9px 13px;margin:8px 0}.pie{margin-top:8px}}</style>";

        static string Titulo(Revision rv) { return rv.Auto.Reconocido ? rv.Auto.Titulo : rv.Marca.Length > 0 ? (rv.Marca + " " + rv.AnioModelo).Trim() : "Auto sin identificar"; }
        static string CortoErrores(Revision rv, out string nivel)
        {
            var j = rv.Juntos(); nivel = "ok";
            if (rv.FaltaLeer.Count > 0 && j.Count == 0) { nivel = "atencion"; return "No se pudo saber"; }
            foreach (var h in rv.Hallazgos) if (h.Nivel == "problema" && (h.Titulo.StartsWith("Tiene ", StringComparison.Ordinal) || h.Titulo.Contains(": "))) nivel = "problema";
            if (j.Count > 0 && nivel == "ok") nivel = "atencion";
            return j.Count == 0 ? "Sin fallas" : j.Count == 1 ? "1 falla" : j.Count + " fallas";
        }

        // Los cuatro cuadros de arriba: los usan el informe y la pantalla del resultado
        public static List<string[]> Cuadros(Revision rv)
        {
            var ci = new CultureInfo("es-AR"); string nv;
            var l = new List<string[]>();      // id, título, valor, nivel, detalle
            string e = CortoErrores(rv, out nv);
            l.Add(new[] { "errores", "Fallas", e, nv, rv.FaltaLeer.Count > 0 ? "Quedó algo sin leer" : "Motor" + (rv.Modulos.Exists(delegate(ModuloLeido m) { return m.Estado == "ok"; }) ? " y otras" : "") });
            l.Add(new[] { "km", "Kilómetros", rv.Km.Resultado == "nosesabe" ? "No se sabe" : rv.Km.Corto, rv.Km.Nivel, double.IsNaN(rv.Km.Referencia) ? "El auto no los informa" : rv.Km.Referencia.ToString("N0", ci) + " km" });
            var todas = new List<ModuloLeido>(rv.Modulos); if (rv.Airbag != null) todas.Add(rv.Airbag);
            int si = 0, mal = 0; foreach (var m in todas) { if (m.Estado == "ok") si++; if (m.Errores.Count > 0 || Kilometros.OtroChasis(rv, m)) mal++; }
            bool grave = rv.Hallazgos.Exists(delegate(Hallazgo h) { return h.Nivel == "problema" && (h.Titulo.StartsWith("Frenos", StringComparison.Ordinal) || h.Titulo.StartsWith("Dirección", StringComparison.Ordinal) || h.Titulo.StartsWith("Airbag", StringComparison.Ordinal)); });
            l.Add(new[] { "computadoras", "Frenos y otras", si == 0 ? "No se leen" : mal == 0 ? "Bien" : grave ? "Con problemas" : "Para revisar", si == 0 ? "info" : grave ? "problema" : mal > 0 ? "atencion" : "ok", si == 0 ? "En este auto" : si + (si == 1 ? " computadora leída" : " computadoras leídas") });
            l.Add(new[] { "luz", "Luz de falla", rv.Monitores == null ? "No se sabe" : rv.Monitores.LuzFalla ? "Prendida" : "Apagada", rv.Monitores == null ? "atencion" : rv.Monitores.LuzFalla ? "problema" : "ok", double.IsNaN(rv.TensionBateria) ? "Del motor" : "Batería " + rv.TensionBateria.ToString("N1", ci) + " V" });
            return l;
        }

        // Lo que hay que mirar o preguntar, en pocas palabras y sin repetir
        public static List<string> QueRevisar(Revision rv)
        {
            var l = new List<string>();
            int tope = rv.Juntos().Count > 4 || rv.Notas.Length > 0 ? 5 : 6;      // para que entre en una hoja
            Action<string> mas = delegate(string s) { if (s.Length > 0 && !l.Contains(s) && l.Count < tope) l.Add(s); };
            foreach (var h in rv.Hallazgos)
            {
                if (h.Nivel != "problema" && h.Nivel != "atencion") continue;
                string t = h.Titulo;
                if (t == "Los km no coinciden" || t == "El auto volvió con menos km") mas("Kilómetros: pedí las facturas de service y la VTV, y que te expliquen la diferencia.");
                else if (t.StartsWith("Una computadora", StringComparison.Ordinal) || t.StartsWith("Hay computadoras", StringComparison.Ordinal) || t.StartsWith("Las computadoras", StringComparison.Ordinal)) mas("Preguntá si cambiaron alguna computadora o el tablero, y por qué.");
                else if (t.StartsWith("Hay una computadora con el chasis", StringComparison.Ordinal)) mas("Tiene una computadora de otro auto: preguntá cuándo y por qué la cambiaron, y compará el chasis con la cédula y con el grabado.");
                else if (t.StartsWith("El chasis que da el motor", StringComparison.Ordinal)) mas("Compará el número de chasis con la cédula y con el grabado del auto.");
                else if (t.StartsWith("Parece que borraron", StringComparison.Ordinal)) mas("Parece que borraron los errores o desconectaron la batería: volvé a revisarlo después de unos días de uso.");
                else if (t.StartsWith("Ojo con", StringComparison.Ordinal)) mas("Los contadores del motor son nuevos: preguntá si le cambiaron la batería o borraron errores.");
                else if (t.StartsWith("Hay errores perm", StringComparison.Ordinal)) mas("Tiene errores permanentes: borrarlos no alcanza, hay que arreglar la falla.");
                else if (t.StartsWith("Motor recalentado", StringComparison.Ordinal)) mas("Está recalentado: no lo andes. Pará el motor, dejalo enfriar y no abras la tapa del agua en caliente.");
                else if (t.StartsWith("Motor muy", StringComparison.Ordinal)) mas("Temperatura: que un mecánico mire el agua, el electroventilador y el termostato antes de andar.");
                else if (t.StartsWith("El motor no llega", StringComparison.Ordinal)) mas("Que miren el termostato.");
                else if (t.StartsWith("Carga", StringComparison.Ordinal) || t.StartsWith("Tensión", StringComparison.Ordinal)) mas("Que midan el alternador y la batería.");
                else if (t.StartsWith("Batería", StringComparison.Ordinal)) mas("Que prueben la batería.");
                else if (rv.Bateria != null && t == rv.Bateria.Titulo) mas("Que prueben la batería y los cables: al arrancar la tensión bajó de más.");
                else if (t == "Muchos arranques para esos km") mas("Son muchos arranques para esos km: pedí las facturas de service y la VTV.");
                else if (t.StartsWith("Hay fallas de encendido", StringComparison.Ordinal)) mas("Fallas de encendido: que miren bujías, bobinas e inyectores.");
                else if (t.StartsWith("La computadora agrega", StringComparison.Ordinal) || t.StartsWith("La computadora saca", StringComparison.Ordinal)) mas("Mezcla: que busquen entradas de aire y midan la presión de combustible. Si tiene GNC, probalo primero en nafta.");
                else if (t.StartsWith("No se pudo leer", StringComparison.Ordinal) || t.StartsWith("Quedó algo", StringComparison.Ordinal)) mas("Repetí la revisión: quedaron cosas sin leer.");
                else if (t.StartsWith("Caja:", StringComparison.Ordinal)) mas("Caja: que la revise un especialista en cajas antes de comprar.");
                else if (t.StartsWith("Motor:", StringComparison.Ordinal) || t.StartsWith("Tablero:", StringComparison.Ordinal) || t.StartsWith("Carrocería:", StringComparison.Ordinal)) mas(t.Substring(0, t.IndexOf(':')) + ": que un taller lea esos errores y diga qué son.");
                else if (t.StartsWith("La luz de falla", StringComparison.Ordinal)) mas(t.Contains("estuvo") ? "La luz de falla estuvo prendida: preguntá qué le arreglaron." : "Tiene la luz de falla prendida: que un taller vea por qué antes de comprar.");
                else if (t.Contains("no pasa")) mas("Hay chequeos del auto que dan mal: que un taller los mire aunque la luz esté apagada.");
                else if (t.StartsWith("¿El tablero", StringComparison.Ordinal)) mas("Mirá si el tablero dice «km» o «mi».");
                else if (t == rv.Km.Titulo) mas("Mirá de nuevo el tablero y compará los km con las facturas de service y la VTV.");
                else if (t.StartsWith("Airbag", StringComparison.Ordinal)) mas("Airbag: que lo revise un especialista antes de comprar.");
                else if (t.StartsWith("Frenos", StringComparison.Ordinal) || t.StartsWith("Dirección", StringComparison.Ordinal)) mas(t.Substring(0, t.IndexOf(':')) + ": que un taller lea y revise ese sistema.");
            }
            foreach (var c in rv.Juntos()) if (c.Info != null && c.Info.Causas.Count > 0) mas(c.Codigo + ": " + SinParentesis(c.Info.Causas[0]) + (c.Info.Causas.Count > 1 ? " o " + SinParentesis(c.Info.Causas[1]) : "") + ".");
            if (l.Count == 0) mas("Probalo en la calle, en frío y en caliente, y que un mecánico lo mire en la fosa.");
            return l;
        }
        static string SinParentesis(string s) { return System.Text.RegularExpressions.Regex.Replace(Minuscula(s), @"\s*\([^)]*\)?", ""); }
        static string Minuscula(string s) { return s.Length > 1 && char.IsUpper(s[0]) && !char.IsUpper(s[1]) ? char.ToLower(s[0]) + s.Substring(1).TrimEnd('.') : s.TrimEnd('.'); }

        // Lo que lleva el QR: texto común, se lee con la cámara y sin internet. No lleva el chasis
        public static string TextoQr(Revision rv)
        {
            var ci = new CultureInfo("es-AR");
            var sb = new StringBuilder();
            sb.Append("McKay CarScan - ").Append(rv.Fecha.ToString("dd/MM/yyyy")).Append('\n');
            if (rv.EsVirtual) sb.Append(rv.EsRegistro ? "REGISTRO GUARDADO\n" : "PRUEBA: AUTO VIRTUAL\n");
            sb.Append(Titulo(rv)).Append(rv.Patente.Length > 0 ? " - " + rv.Patente : "").Append('\n');
            sb.Append("Resultado: ").Append(rv.ResultadoTexto).Append('\n');
            sb.Append("Km: ").Append(double.IsNaN(rv.Km.Referencia) ? "no los informa" : rv.Km.Referencia.ToString("N0", ci) + " (" + rv.Km.Corto.ToLowerInvariant() + ")").Append('\n');
            var j = rv.Juntos();
            if (j.Count == 0) sb.Append(rv.FaltaLeer.Count > 0 ? "Fallas: no se pudieron leer" : "Fallas: ninguna");
            else
            {
                sb.Append("Fallas:");
                for (int i = 0; i < j.Count && i < 6; i++) { string t = j[i].Info != null ? j[i].Info.Titulo : ""; sb.Append('\n').Append(j[i].Codigo).Append(' ').Append(t.Length > 34 ? t.Substring(0, 32).TrimEnd() + "..." : t); }
                if (j.Count > 6) sb.Append("\ny ").Append(j.Count - 6).Append(" mas");
            }
            return sb.ToString();
        }

        public static string Html(Revision rv)
        {
            var ci = new CultureInfo("es-AR");
            var sb = new StringBuilder();
            sb.Append("<!DOCTYPE html><html lang=\"es\"><head><meta charset=\"utf-8\"><title>Revisión ").Append(E(rv.Patente.Length > 0 ? rv.Patente : Titulo(rv))).Append(" - McKay CarScan</title>").Append(EstiloHoja).Append("</head><body>");
            sb.Append("<div class=\"cab\"><div><div class=\"sub\">Revisión de auto usado · ").Append(rv.Fecha.ToString("dd/MM/yyyy HH:mm")).Append("</div><h1>").Append(E(Titulo(rv))).Append("</h1><div class=\"sub\">");
            var datos = new List<string>();
            if (rv.Patente.Length > 0) datos.Add("<b>" + E(rv.Patente) + "</b>");
            if (rv.Auto.Motor.Length > 0) datos.Add(E(rv.Auto.Motor)); else if (rv.Combustible.Length > 0) datos.Add(E(rv.Combustible));
            datos.Add("Chasis: " + (rv.Vin.Length > 0 ? E(rv.Vin) : "el auto no lo informa"));
            sb.Append(string.Join(" · ", datos.ToArray())).Append("</div>");
            if (rv.EsVirtual) sb.Append(rv.EsRegistro ? (rv.EsSimulado ? BannerRegistroVirtual : BannerRegistro) : BannerVirtual);
            sb.AppendFormat("<div class=\"res\" style=\"background:{0};color:{1}\">{2}</div></div>", Fondo(rv.Resultado), Color(rv.Resultado), E(rv.ResultadoTexto));
            string qr = ""; try { qr = new Qr(TextoQr(rv)).Svg(); } catch { }
            if (qr.Length > 0) sb.Append("<div class=\"qr\">").Append(qr).Append("Escaneá para llevarte el resumen</div>");
            sb.Append("</div><div class=\"t4\">");
            foreach (var c in Cuadros(rv)) sb.AppendFormat("<div style=\"background:{0}\">{1}<b style=\"color:{2}\">{3}</b>{4}</div>", Fondo(c[3]), E(c[1]), Color(c[3]), E(c[2]), E(c[4]));
            sb.Append("</div><div class=\"dos\"><div><!--VISUAL--></div>");

            sb.Append("<div><h2 style=\"margin-top:0\">Kilómetros</h2><div>").Append(E(rv.Km.Titulo)).Append(rv.Km.Titulo.EndsWith("?", StringComparison.Ordinal) ? " " : ". ").Append(E(Oraciones(rv.Km.Detalle, 430))).Append("</div>");
            for (int i = 0; i < rv.Km.Avisos.Count && i < 2; i++) if (!rv.Km.Detalle.Contains(rv.Km.Avisos[i])) sb.Append("<div style=\"margin-top:3px\">• ").Append(E(Corta(rv.Km.Avisos[i], 190))).Append("</div>");
            var lugares = new List<string>();
            sb.Append("<table style=\"margin-top:5px\">");
            if (rv.KmTablero.Length > 0) { double an = Kilometros.Anotados(rv.KmTablero); Fila(sb, "Tablero (anotado)", double.IsNaN(an) ? rv.KmTablero : an.ToString("N0", ci) + " km"); }
            if (rv.ArranquesComo == "leido") Fila(sb, "Arranques del motor", rv.Arranques.ToString("N0", ci) + (double.IsNaN(rv.JuicioArranques.KmPor) ? "" : " (" + rv.JuicioArranques.KmPor.ToString(rv.JuicioArranques.KmPor < 10 ? "N1" : "N0", ci) + " km cada uno)"));
            foreach (var k in rv.Kms) { if (k.Descartado || lugares.Contains(k.Lugar) || lugares.Count >= 6) continue; lugares.Add(k.Lugar); Fila(sb, k.Nombre, k.Km.ToString("N0", ci) + " km" + (k.Dudoso ? " (dudoso)" : k.Contra == "mas" ? " (más)" : k.Contra == "menos" ? " (menos)" : "")); }
            var j = rv.Juntos();
            // Con muchas fallas y muchos km no entran en la hoja: primero va lo escrito
            sb.Append("</table>").Append(Math.Min(j.Count, 9) + lugares.Count <= 7 ? "<!--PIEZAS-->" : "").Append("</div></div>");

            sb.Append("<h2>Fallas</h2>");
            if (j.Count == 0) sb.Append(rv.FaltaLeer.Count > 0 ? "<b>No se pudo leer: " + E(string.Join(", ", rv.FaltaLeer.ToArray())) + ".</b>" : "Las computadoras que contestaron no tienen fallas guardadas.");
            else
            {
                sb.Append("<table><tr><th style=\"width:64px\">Código</th><th>Qué significa</th><th style=\"width:132px\">Dónde</th><th style=\"width:112px\">Cómo está</th></tr>");
                int tope = rv.Bateria != null ? 8 : 9;      // para que siga entrando en una hoja
                for (int i = 0; i < j.Count && i < tope; i++)
                {
                    var c = j[i]; string g = c.Info == null ? "atencion" : c.Info.Gravedad;
                    sb.AppendFormat("<tr><td><b style=\"color:{0}\">{1}</b></td><td>{2}</td><td>{3}</td><td>{4}</td></tr>", Color(g), E(c.Codigo), E(Corta(c.Titulo, 105)), E(c.DondeTexto), E(c.ComoTexto));
                }
                if (j.Count > tope) sb.Append("<tr><td></td><td colspan=\"3\">Y ").Append(j.Count - tope).Append(" más: están en la app.</td></tr>");
                sb.Append("</table>");
            }
            if (rv.Bateria != null) sb.Append("<div style=\"margin-top:6px\"><b>Batería al arrancar:</b> ").Append(E(rv.Bateria.Titulo)).Append(".</div>");
            sb.Append("<h2>Qué revisar o preguntar</h2><ul>");
            foreach (var x in QueRevisar(rv)) sb.Append("<li>").Append(E(x)).Append("</li>");
            sb.Append("</ul>");
            DelModelo(sb, rv, j.Count);
            var q = rv.Lectura;
            if (q.Terminada && q.Nivel != "ok") sb.AppendFormat("<div class=\"av\" style=\"background:{0}\"><b style=\"color:{1}\">{2}.</b> {3}</div>", Fondo(q.Nivel), Color(q.Nivel), E(q.Titulo), E(q.Texto));
            if (rv.AvisoAdaptador.Length > 0) sb.Append("<div class=\"av\" style=\"background:#FFF4E0\"><b style=\"color:#B26A00\">Sobre el adaptador.</b> ").Append(E(Corta(rv.AvisoAdaptador, 190))).Append("</div>");
            if (rv.Notas.Length > 0) sb.Append("<h2>Notas</h2><div>").Append(E(Corta(rv.Notas, 260))).Append("</div>");
            sb.Append("<div class=\"pie\">").Append(q.Terminada && q.Nivel == "ok" ? "Lectura perfecta: se leyó todo lo que este auto informa. " : "").Append("Muestra lo que informan las computadoras del auto. No reemplaza a un mecánico: los golpes, el desgaste y lo que no tiene sensor no aparecen acá. McKay CarScan.</div></body></html>");
            return sb.ToString();
        }
        // Campañas de la marca y mala fama: pocas líneas, y se dice que no salieron de la lectura
        static void DelModelo(StringBuilder sb, Revision rv, int fallas)
        {
            var c = Avisos.DeCampanas(rv); var f = Avisos.DeFama(rv);
            if (c.Count + f.Count == 0) return;
            int tope = fallas > 6 ? 2 : 3, deFama = Math.Min(f.Count, c.Count == 0 ? tope : 1), deMarca = Math.Min(c.Count, tope - deFama);
            sb.Append("<h2>Del modelo (no salió de la lectura)</h2><ul>");
            for (int i = 0; i < deMarca; i++) sb.Append("<li>Revisión de la marca: <b>").Append(E(c[i].Titulo)).Append(".</b> ").Append(E(c[i].Condicion.Length > 0 ? c[i].Condicion + " " : "")).Append("Puede estar incluido: confirmalo con el chasis en la marca.</li>");
            for (int i = 0; i < deFama; i++) sb.Append("<li>Mala fama: <b>").Append(E(f[i].Titulo)).Append(".</b> ").Append(E(f[i].Condicion)).Append("</li>");
            int mas = c.Count + f.Count - deMarca - deFama;
            if (mas > 0) sb.Append("<li>").Append(mas == 1 ? "Hay 1 aviso más" : "Hay " + mas + " avisos más").Append(" en la app.</li>");
            sb.Append("</ul>");
        }
        // Corta solo al final de una oración: una frase a medias puede decir lo contrario
        static string Oraciones(string s, int n)
        {
            if (s.Length <= n) return s;
            int i = s.LastIndexOf(". ", n - 1, StringComparison.Ordinal);
            return i > 0 ? s.Substring(0, i + 1) : Corta(s, n);
        }
        static string Corta(string s, int n) { if (s.Length <= n) return s; int i = s.LastIndexOf(' ', n - 1); return s.Substring(0, i > n / 2 ? i : n - 1).TrimEnd(',', '.', ' ', ':') + "..."; }

        public const string BannerVirtual = "<div class=\"res\" style=\"background:#E3F2FD;color:#1565C0;font-size:13.5px;padding:7px 12px\">PRUEBA CON UN AUTO VIRTUAL: estos datos son simulados, no son de un auto real.</div>";
        public const string BannerRegistro = "<div class=\"res\" style=\"background:#E3F2FD;color:#1565C0;font-size:13.5px;padding:7px 12px\">REGISTRO GUARDADO: se repitió una grabación, el auto no estaba conectado. El final del número de chasis está tapado con ceros.</div>";
        public const string BannerRegistroVirtual = "<div class=\"res\" style=\"background:#E3F2FD;color:#1565C0;font-size:13.5px;padding:7px 12px\">REGISTRO GUARDADO DE UN AUTO VIRTUAL: estos datos son simulados, no son de un auto real.</div>";
        const string Estilo = "<style>body{font-family:'Segoe UI',Arial,sans-serif;color:#1B2026;margin:32px auto;max-width:820px;font-size:14px;line-height:1.45}h1{font-size:24px;margin:0}h2{font-size:16px;margin:26px 0 8px;border-bottom:2px solid #4A9BE8;padding-bottom:4px}.sub{color:#5B6370}.res{border-radius:10px;padding:14px 18px;margin:18px 0;font-size:18px;font-weight:600}.h{border-radius:8px;padding:8px 12px;margin:6px 0}.h b{display:block}table{border-collapse:collapse;width:100%}td,th{text-align:left;padding:6px 8px;border-bottom:1px solid #E2E6EC;vertical-align:top}th{color:#5B6370;font-weight:600;width:38%}.pie{color:#8A93A0;font-size:12px;margin-top:30px}@media print{body{margin:10mm}}</style>";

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
            Ultima = null; UltimoInforme = ""; Bateria = null;      // lo que siga es de otro auto hasta que se lo lea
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
                    if (Bateria != null) { rv.Bateria = Bateria; Evaluador.Evaluar(rv); }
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
                        lock (this) { v = pid == Vivo.Bateria ? Obd.LeerBateria() : Obd.LeerPidMotor(pid); }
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

        public ContextoVivo Contexto()
        {
            var c = new ContextoVivo { Diesel = Ultima != null && Ultima.Combustible.StartsWith("Diésel", StringComparison.Ordinal) };
            var v = ValorDe(0x0C); if (v != null && !SinDato(0x0C, true)) c.Rpm = v.Valor;
            v = ValorDe(0x05); if (v != null && !SinDato(0x05, true)) c.Temp = v.Valor;
            v = ValorDe(0x0D); if (v != null && !SinDato(0x0D, true)) c.Vel = v.Valor;
            return c;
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

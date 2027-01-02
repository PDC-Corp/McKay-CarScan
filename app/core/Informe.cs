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
        public string Imagen = "", Km = "", Modelo = "", KmResultado = "", Usa = "", KmTablero = "", Notas = "", Arreglo = "", ArregloKm = "", MotorNumero = "", Fallas = "";      // Fallas: «3 para mirar». Las de antes de la 0.42 no lo tienen
        public bool SabeKm;      // si se guardó lo que anotó la persona. En las muy viejas no se sabe de quién era el número
        // De quién son los km de este renglón: si los leyó la app o los anotó la persona (ver Kilometros.DeQuien)
        public string KmDeQuien { get { return Km.Length == 0 || !SabeKm ? "" : Kilometros.DeQuien(!double.IsNaN(Kilometros.Anotados(KmTablero)), KmResultado); } }
        // La lectura entera, guardada al lado del informe. Las de antes de la 0.15.8 no la tienen
        public string Lectura { get { return Path.ChangeExtension(Archivo, ".txt"); } }
        public bool HayLectura { get { return Tipo != "manejo" && File.Exists(Lectura); } }
        public bool Completo { get { return ResultadoTexto.StartsWith("No se encontraron problemas", StringComparison.Ordinal) && Version29; } }
        public bool Version29;      // la hizo la 0.29 o una más nueva: antes decía eso mismo aunque faltara medir
        public bool EsVirtual, EsRegistro, EsSimulado;
        public string FechaTexto { get { return Fecha.ToString("dd/MM/yyyy HH:mm"); } }
        public string Titulo { get { return (EsRegistro ? (EsSimulado ? "[Lectura de auto virtual] " : "[Lectura guardada] ") : EsVirtual ? "[Prueba con auto virtual] " : "") + (Tipo == "manejo" ? "Prueba de manejo · " : "") + (Patente.Length > 0 ? Patente : (Vin.Length > 0 ? Vin : "Auto sin identificar")) + (Marca.Length > 0 ? " · " + Marca : "") + (Anio.Length > 0 ? " " + Anio : ""); } }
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
            return string.Join("\t", new[] { rv.Fecha.ToString("o"), Limpio(rv.Patente), Limpio(rv.Vin), Limpio(rv.Marca), Limpio(rv.AnioModelo), rv.Resultado, Limpio(rv.ResultadoTexto), rv.Juntos().Count.ToString(), nombre, rv.EsRegistro ? (rv.EsSimulado ? "3" : "2") : rv.EsVirtual ? "1" : "0", "revision", Limpio(rv.Imagen), double.IsNaN(rv.Km.Referencia) ? "" : rv.Km.Referencia.ToString("0", CultureInfo.InvariantCulture), Limpio(rv.Auto.Reconocido ? rv.Auto.Titulo : ""), rv.Km.Resultado, Limpio(rv.Usa), Limpio(rv.KmTablero), Limpio(rv.Notas), "1", Limpio(rv.Arreglo), Limpio(rv.ArregloKm), Limpio(rv.MotorNumero), Grupos.Corto(rv.Juntos()) });      // el último: la app ya dice si faltó medir algo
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
            if (!string.Equals(nombre, vieja, StringComparison.OrdinalIgnoreCase)) {
                try { File.Delete(Path.Combine(Carpeta, vieja)); } catch { }
                try { string a = Path.ChangeExtension(Path.Combine(Carpeta, vieja), ".txt"), b = Path.ChangeExtension(ruta, ".txt"); if (File.Exists(a) && !File.Exists(b)) File.Move(a, b); } catch { }
            }
            return ruta;
        }

        // Saca un auto del historial: el renglón, el informe y la lectura. Nada más que eso
        public static bool Borrar(string archivo)
        {
            string nombre = Path.GetFileName(archivo ?? "");
            if (nombre.Length == 0 || !File.Exists(Indice)) return false;
            var lineas = new List<string>(); bool estaba = false;
            foreach (var l in File.ReadAllLines(Indice, Encoding.UTF8)) { var p = l.Split('\t'); if (p.Length >= 9 && p[8] == nombre) estaba = true; else lineas.Add(l); }
            if (!estaba) return false;
            string prov = Indice + ".tmp"; File.WriteAllLines(prov, lineas.ToArray(), new UTF8Encoding(false)); Cambiar(prov, Indice);
            string ruta = Path.Combine(Carpeta, nombre);
            foreach (var f in new[] { ruta, Path.ChangeExtension(ruta, ".txt") }) try { File.Delete(f); } catch { }
            return true;
        }

        // Una copia de la lectura para mandar: va sin la patente y con el final del chasis tapado (así se guarda siempre)
        public static string ParaMandar(EntradaHistorial e, string carpeta)
        {
            if (!e.HayLectura) throw new Exception("De este auto no se guardó la lectura, solo el informe.");
            // Si ya está en la carpeta (la de ese auto a esa hora), es esa
            if (Directory.Exists(carpeta)) foreach (var f in Directory.GetFiles(carpeta, "*.txt")) { var x = Lecturas.Leer(f); if (x != null && x.Fecha.ToString("yyyyMMddHHmm") == e.Fecha.ToString("yyyyMMddHHmm")) return f; }
            Directory.CreateDirectory(carpeta);
            string ruta = Lecturas.RutaPara(carpeta, Lecturas.NombrePara(e.Modelo.Length > 0 ? e.Modelo : (e.Marca + " " + e.Anio).Trim(), e.Fecha, e.EsVirtual), "");
            File.Copy(e.Lectura, ruta, false); return ruta;
        }

        static void Cambiar(string nuevo, string destino)
        {
            if (File.Exists(destino)) File.Replace(nuevo, destino, null); else File.Move(nuevo, destino);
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
            html = html.Replace("<!--VISUAL-->", "<img alt=\"Resumen visual\" src=\"data:image/png;base64," + pngBase64 + "\">");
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
                if (p.Length > 17) { e.Usa = p[15]; e.KmTablero = p[16]; e.Notas = p[17]; e.SabeKm = true; }
                e.Version29 = p.Length > 18 && p[18] == "1"; if (p.Length > 21) { e.Arreglo = p[19]; e.ArregloKm = p[20]; e.MotorNumero = p[21]; } if (p.Length > 22) e.Fallas = p[22];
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
        static string Color(string nivel) { return nivel == "problema" ? "#C9281C" : nivel == "atencion" ? "#A66300" : nivel == "ok" ? "#137A57" : nivel == "dato" ? "#141B20" : "#46545E"; }

        // El informe: una sola hoja, blanca, para llevar o mandar. Lo técnico queda en la ficha de la app.
        // Al imprimir, lo escrito ocupa lo suyo y el auto se queda con el lugar que sobra: así entra siempre en una hoja
        const string EstiloHoja = "@page{size:A4;margin:10mm 12mm}*{box-sizing:border-box;-webkit-print-color-adjust:exact;print-color-adjust:exact}body{font-family:'Saira CarScan','Segoe UI',Arial,sans-serif;color:#141B20;background:#fff;margin:26px auto;max-width:800px;font-size:15px;line-height:1.4}b{font-weight:600}h1{font-size:29px;font-weight:600;line-height:1.1;margin:0 0 3px}h2{font-size:16px;font-weight:600;margin:16px 0 5px}.sub{color:#56646E;font-size:14px}.marca{display:flex;align-items:center;gap:11px;border-bottom:1px solid #D9E0E4;padding-bottom:9px;margin-bottom:12px}.marca img{height:36px}.marca b{font-size:16px}.marca span{color:#56646E;font-size:14px;margin-left:auto}.cab{display:flex;justify-content:space-between;gap:20px}.qr{width:112px;text-align:center;font-size:11px;color:#56646E;line-height:1.2;flex:none}.qr svg{width:112px;height:112px;display:block;margin-bottom:2px}.res{border-left:4px solid;padding:0 0 1px 12px;margin:10px 0 0;font-size:22px;font-weight:600;line-height:1.2}.res small{display:block;font-size:14.5px;font-weight:400;color:#2E3A42;margin-top:2px}.pru{color:#8A5200;font-size:13.5px;font-weight:600;margin:4px 0 0}.auto{background:#05080B;border-radius:9px;margin:13px 0 12px;overflow:hidden}.auto:empty{display:none}.auto img{display:block;width:100%}.t4{display:flex;gap:18px}.t4>div{flex:1;font-size:13px;line-height:1.3;color:#56646E;min-width:0}.t4 b{display:block;font-size:18.5px;line-height:1.25}.dos{display:flex;gap:26px;align-items:flex-start;border-top:1px solid #D9E0E4;margin-top:11px}.dos>*{flex:1.15;min-width:0}.dos>*+*{flex:1}table{border-collapse:collapse;width:100%}td,th{text-align:left;padding:4px 10px 4px 0;border-bottom:1px solid #E1E7EA;vertical-align:top;font-size:14px}th{color:#56646E;font-weight:400}ul{margin:0;padding-left:18px}li{margin:2px 0}.av{border-left:3px solid;padding:0 0 0 11px;margin:9px 0;font-size:14px}.h{border-top:1px solid #E1E7EA;padding:7px 0;break-inside:avoid}.h b{display:block}.otra{margin-top:46px}.dd{display:flex;gap:30px;align-items:flex-start}.dd>*{flex:1;min-width:0}h3{font-size:14.5px;font-weight:600;margin:10px 0 2px}.rn{border-bottom:1px solid #E1E7EA;padding:3px 0;break-inside:avoid;font-size:13.5px}.rn>div:first-child{display:flex;justify-content:space-between;gap:14px}.rn b{text-align:right}.nt{color:#56646E;font-size:12.5px;font-weight:400;line-height:1.3}.mk{font-style:normal;font-size:11.5px;color:#2E3A42;border:1px solid #9AA7AF;border-radius:4px;padding:0 5px;margin-left:7px;white-space:nowrap}.mi{display:flex;gap:18px;margin-top:4px}.mi>div{flex:1;min-width:0;font-size:12.5px;line-height:1.3;color:#56646E}.mi b{display:block;color:#141B20;font-size:13px}.mi svg{display:block;width:100%;height:52px;margin-top:3px;background:#F2F5F6;border-radius:4px}.pie{color:#6B7982;font-size:12px;margin-top:14px;border-top:1px solid #D9E0E4;padding-top:6px}@media print{.otra{break-before:page;margin-top:0}.rn{padding:2.2px 0;font-size:13px}body{margin:0;max-width:none;font-size:13.8px;line-height:1.32}h1{font-size:27px}h2{margin:11px 0 3px;font-size:15px}td,th{padding:2.5px 9px 2.5px 0;font-size:13.2px}.res{font-size:20px;margin-top:8px}.marca{margin-bottom:9px;padding-bottom:7px}.t4 b{font-size:17px}.dos{margin-top:9px}.pie{margin-top:9px}.una{height:276.5mm;display:flex;flex-direction:column}.una>*{flex:none}.una>.auto{flex:0 1 auto;min-height:27mm;margin:10px 0 9px}.una>.auto img{height:100%;object-fit:contain}.una>.pie{margin-top:auto}.una>:nth-last-child(2){margin-bottom:8px}.ll .rn{padding:1.3px 0}.ll h2{margin:8px 0 2px}.ll h3{margin:6px 0 1px}}";

        // La letra y el logo van adentro de la página, así el informe se ve igual en cualquier lado. Si faltan los archivos, va sin ellos
        public static string Carpeta = "";
        static string cabeza;
        static string B64(string archivo) { try { string f = Path.Combine(Carpeta, archivo); return Carpeta.Length > 0 && File.Exists(f) ? Convert.ToBase64String(File.ReadAllBytes(f)) : ""; } catch { return ""; } }
        static string Pagina(string titulo, string que, string clase)
        {
            if (cabeza == null)
            {
                var e = new StringBuilder("<style>");
                foreach (var l in new[] { "Regular|400", "SemiBold|600" }) { var q = l.Split('|'); string b = B64(Path.Combine("letra", "Saira-" + q[0] + ".ttf")); if (b.Length > 0) e.Append("@font-face{font-family:'Saira CarScan';font-weight:").Append(q[1]).Append(";src:url(data:font/ttf;base64,").Append(b).Append(") format('truetype')}"); }
                cabeza = e.Append(EstiloHoja).Append("</style>").ToString();
            }
            string logo = B64(Path.Combine("logo", "informe.png"));
            return "<!DOCTYPE html><html lang=\"es\"><head><meta charset=\"utf-8\"><title>" + E(titulo) + " - McKay CarScan</title>" + cabeza + "</head><body><div class=\"" + clase + "\"><div class=\"marca\">" + (logo.Length > 0 ? "<img alt=\"\" src=\"data:image/png;base64," + logo + "\">" : "") + "<b>McKay CarScan</b><span>" + E(que) + "</span></div>";
        }
        // «Tiene problemas: revisalo con un mecánico antes de comprar»: lo primero va grande y el consejo, abajo
        static string Veredicto(string nivel, string texto)
        {
            int k = texto.IndexOf(": ", StringComparison.Ordinal);
            return "<div class=\"res\" style=\"color:" + Color(nivel) + "\">" + E(k > 0 ? texto.Substring(0, k) : texto) + (k > 0 ? "<small>" + E(char.ToUpper(texto[k + 2]) + texto.Substring(k + 3)) + ".</small>" : nivel == "ok" ? "<small>Igual conviene que lo vea un mecánico antes de comprar.</small>" : "") + "</div>";
        }
        // Las fallas para el informe: primero las más graves, que si no entran todas no puede faltar una de esas
        static List<CodigoJunto> Fallas(Revision rv, Dictionary<string, string> nivel)
        {
            var r = new List<CodigoJunto>(); foreach (int g in Grupos.Orden) foreach (var n in new[] { "problema", "atencion", "" }) foreach (var c in rv.Juntos()) if (c.Grupo == g) { string x; if (!nivel.TryGetValue(c.Codigo, out x)) x = ""; if (x == n) r.Add(c); }
            return r;
        }
        static string OtrasDeAntes(List<CodigoJunto> j, int desde) { int n = 0; for (int i = desde; i < j.Count; i++) if (j[i].Grupo == Grupos.DeAntes) n++; return n == 0 || n == j.Count - desde && desde == 0 ? "" : n == j.Count - desde ? ", de las guardadas de antes" : " (" + n + (n == 1 ? " guardada" : " guardadas") + " de antes)"; }
        // Cuánto entra en la hoja, contado en renglones. La hoja mide 1486 de alto cuando el ancho es 1000 (son las medidas de la imagen del auto)
        class Hoja { public int Codigos, Revisar; public double Libre; public bool Frases = true, ModeloAtras, RevisarAtras; }
        static int Renglones(string s, int letras) { return 1 + s.Length / letras; }
        // La misma falla puede estar en muchas computadoras a la vez: en la hoja se nombran dos. Cuál tiene cada una está en «Computadoras», atrás
        internal static string Donde(List<string> l) { return l.Count < 4 ? string.Join(", ", l.ToArray()) : l[0] + ", " + l[1] + " y " + (l.Count - 2) + " más"; }
        // «Cómo está» va más ancha cuando dice con cuántos km quedó guardada
        static string Como(CodigoJunto c, Revision rv) { return c.ComoTexto + c.MasTexto(rv.KmArreglo); }
        static bool ComoLargo(List<CodigoJunto> j, Revision rv) { return j.Exists(delegate(CodigoJunto c) { return Como(c, rv).Length > 42; }); }
        static Hoja Medir(Revision rv)
        {
            var j = Fallas(rv, McKayCarScan.Piezas.Niveles(rv)); var que = QueRevisar(rv); var lugares = new List<string>(); foreach (var k in rv.Kms) if (!k.Descartado && !lugares.Contains(k.Lugar) && lugares.Count < 6) lugares.Add(k.Lugar);
            var h = new Hoja { Codigos = rv.Bateria != null ? 8 : 9, Revisar = que.Count };
            int filas = lugares.Count + (rv.KmTablero.Length > 0 ? 1 : 0) + (rv.ArranquesComo == "leido" ? 1 : 0), aviso = (Math.Min(2, rv.Km.Avisos.Count) + (double.IsNaN(Reporte.BorradoEn(rv)) ? 0 : 1)) * 27, modelo = Math.Min(3, Avisos.DeCampanas(rv).Count + Avisos.DeFama(rv).Count);
            int minimo = Math.Min(7, Grupos.Cuantas(j, Grupos.Mirar));      // lo que hay que mirar antes de comprar va siempre: se acorta lo demás
            bool largo = ComoLargo(j, rv); string km = rv.Km.Titulo + ". " + Oraciones(rv.Km.Detalle, 430);
            double fijo = 440 + (rv.SinRevisarTexto.Length > 0 ? 28 : 0) + (rv.EsVirtual ? 22 : 0) + (rv.Bateria != null ? 34 : 0) + (rv.Notas.Length > 0 ? 45 + Renglones(Corta(rv.Notas, 260), 104) * 27 : 0) + (rv.Lectura.Terminada && rv.Lectura.Nivel != "ok" ? 70 : 0) + (rv.AvisoAdaptador.Length > 0 ? 70 : 0);
            for (; ; )
            {
                double w = fijo + (modelo > 0 && !h.ModeloAtras ? 50 + modelo * 40 : 0) + (filas > 0 ? 20 + Math.Max(35 + Renglones(km, 52) * 27 + aviso * 2, filas * 33) : 45 + Renglones(km, 104) * 27 + aviso);
                w += j.Count == 0 ? 75 : 85; { int ant = 0; if (j.Count > 0 && j.Exists(delegate(CodigoJunto x) { return x.Grupo != j[0].Grupo; })) for (int i = 0; i < j.Count && i < h.Codigos; i++) if (j[i].Grupo != ant) { ant = j[i].Grupo; w += 34; } } for (int i = 0; i < j.Count && i < h.Codigos; i++) w += 7 + Math.Max(26 * Renglones(Corta(j[i].Titulo, 105), largo ? 39 : 61) + (h.Frases && j[i].Info != null && j[i].Info.Frase.Length > 0 ? largo ? 23 * Renglones(j[i].Info.Frase, 42) : 23 : 0), 26 * Math.Max(Renglones(Donde(j[i].Donde), 13), Renglones(Como(j[i], rv), largo ? 41 : 22))); if (j.Count > h.Codigos) w += 33;
                if (!h.RevisarAtras) w += 45 + (que.Count > h.Revisar ? 27 : 0); for (int i = 0; !h.RevisarAtras && i < que.Count && i < h.Revisar; i++) w += 27 * Renglones(que[i], 102);
                h.Libre = 1486 - w; if (h.Libre >= 400) return h;
                // Para que el auto se vea bien, lo del modelo y qué preguntar pasan a la segunda hoja
                if (modelo > 0 && !h.ModeloAtras) { h.ModeloAtras = true; continue; } if (!h.RevisarAtras) { h.RevisarAtras = true; continue; } if (h.Libre >= 190) return h;
                // Si igual no entra: primero se van las frases sencillas (están en la app). Después se acortan las listas, y se dice que el resto está en la app
                if (h.Frases) h.Frases = false; else if (h.Codigos > Math.Max(6, minimo) && j.Count > Math.Max(6, minimo)) h.Codigos = Math.Min(h.Codigos, j.Count) - 1; else if (h.Revisar > 4) h.Revisar--; else if (h.Codigos > Math.Max(4, minimo) && j.Count > Math.Max(4, minimo)) h.Codigos = Math.Min(h.Codigos, j.Count) - 1; else return h;
            }
        }
        // El alto del auto, sobre 1000 de ancho: se queda con lo que sobra de la hoja
        public static int AltoAuto(Revision rv) { return (int)Math.Max(225, Math.Min(580, Medir(rv).Libre)); }

        static string Titulo(Revision rv) { return rv.Auto.Reconocido ? rv.Auto.Titulo : rv.Marca.Length > 0 ? (rv.Marca + " " + rv.AnioModelo).Trim() : "Auto sin identificar"; }
        static string CortoErrores(Revision rv, out string nivel)
        {
            var j = rv.Juntos(); nivel = "ok";
            if (rv.FaltaLeer.Count > 0 && j.Count == 0) { nivel = "atencion"; return "No se pudo saber"; }
            foreach (var h in rv.Hallazgos) if (h.Nivel == "problema" && (h.Titulo.StartsWith("Tiene ", StringComparison.Ordinal) || h.Titulo.Contains(": "))) nivel = "problema";
            if (j.Count > 0 && nivel == "ok") nivel = "atencion";
            // El número que se ve primero es el de lo que conviene mirar antes de comprar. Cuántas son en total va abajo
            if (nivel == "atencion" && j.Count > 0 && Grupos.Cuantas(j, Grupos.DeAntes) == j.Count) nivel = "dato"; return Grupos.Corto(j);
        }

        // Los cuadros de arriba. La hoja y el Inicio usan los cuatro primeros; la pantalla del informe, todos
        public static List<string[]> Cuadros(Revision rv)
        {
            var ci = new CultureInfo("es-AR"); string nv;
            var l = new List<string[]>();      // id, título, valor, nivel, detalle
            string e = CortoErrores(rv, out nv);
            // Los km van primero: es lo que más cuesta saber de un usado
            // El número va grande y lo que se sabe de él, abajo
            bool hay = !double.IsNaN(rv.Km.Referencia), solo = rv.Km.Resultado == "nosesabe", dijo = rv.Kms.Exists(delegate(KmLeido k) { return !k.Descartado; });
            l.Add(new[] { "km", "Kilómetros", hay ? rv.Km.Referencia.ToString("N0", ci) + " km" : "No se sabe", solo ? hay && dijo ? "dato" : "info" : rv.Km.Nivel == "info" ? "dato" : rv.Km.Nivel,
                !hay ? (rv.NoSeSabiaQueEra ? "Falta preguntarle" : "Ninguna computadora los dio") : !solo ? rv.Km.Resultado == "coincide" ? Kilometros.Mayus1(Kilometros.DeQuien(rv)) + (rv.Km.Linea.IndexOf(',') > 0 ? rv.Km.Linea.Substring(rv.Km.Linea.IndexOf(',')) : "") : rv.Km.Linea : rv.Kms.FindAll(delegate(KmLeido k) { return !k.Descartado; }).Count > 1 ? "Falta anotar los del tablero" : dijo ? "Leídos del auto, de una sola computadora" : "Anotados por vos" });
            bool recien = rv.PuedeBorrado; if (recien && nv == "ok") nv = "dato";      // recién borradas: que no haya no quiere decir que esté bien
            l.Add(new[] { "errores", "Fallas", e, nv, recien && rv.Juntos().Count == 0 ? rv.BorradoTexto : rv.FaltaLeer.Count > 0 ? "Quedó algo sin leer" : DondeFallas(rv) });
            l.Add(Frenos(rv));
            l.Add(new[] { "luz", "Luz de falla", rv.Monitores == null ? "No se sabe" : rv.Monitores.LuzFalla ? "Prendida" : "Apagada", rv.Monitores == null ? "atencion" : rv.Monitores.LuzFalla ? "problema" : recien ? "dato" : "ok", rv.Monitores != null && rv.Monitores.LuzFalla && rv.KmConLuz > 0 && rv.KmConLuz < 65535 ? "Hace " + rv.KmConLuz.ToString("N0", ci) + " km" : "Del motor" });
            string de, b = Reporte.BorradoCorto(rv, out nv, out de); l.Add(new[] { "borrado", "Borrado de fallas", b, nv, de });
            if (recien) { var x = l[l.Count - 1]; l.RemoveAt(l.Count - 1); l.Insert(1, x); }      // si parece que las borraron, va al lado de los km
            var v = Reporte.Tension(rv); if (v != null) l.Add(new[] { "bateria", rv.EnMarcha ? "Carga" : "Batería", v.Valor, v.Nivel, rv.EnMarcha ? "Con el motor en marcha" : "Con el motor apagado" }); else l.Add(new[] { "bateria", "Batería", "No se sabe", "info", "No llegó la tensión" });
            return l;
        }

        // Solo los frenos: antes este cuadro hablaba por cualquier computadora que hubiera contestado, y podía decir «Sin fallas» sin haberlos leído
        static string[] Frenos(Revision rv)
        {
            var m = rv.Modulos.Find(delegate(ModuloLeido x) { return x.Tipo == "frenos"; }); string valor, nivel, de;
            if (m != null && m.Errores.Count > 0) { var h = rv.Hallazgos.Find(delegate(Hallazgo x) { return x.Titulo.StartsWith(m.Nombre + ": ", StringComparison.Ordinal); }); bool antes = m.Errores.TrueForAll(delegate(ErrorModulo x) { var q = rv.Juntos().Find(delegate(CodigoJunto y) { return y.Codigo == x.Codigo; }); return q != null && q.Grupo == Grupos.DeAntes; }); valor = antes ? m.Errores.Count + " de antes" : m.Errores.Count == 1 ? "1 falla" : m.Errores.Count + " fallas"; nivel = antes ? "dato" : h == null ? "atencion" : h.Nivel; de = "En su computadora"; }
            else if (m != null && m.Estado == "ok" && Kilometros.OtroChasis(rv, m)) { valor = "Para revisar"; nivel = "atencion"; de = "Su computadora es de otro auto"; }
            else if (AvisosRed.Prendidos(rv).Exists(delegate(DatoRed x) { return AvisosRed.De(x) == "frenos"; })) { valor = "Para mirar"; nivel = "atencion"; de = "El auto avisa algo"; }
            else if (m != null && m.Estado == "ok") { valor = "Sin fallas"; nivel = "ok"; de = "En su computadora"; }
            else if (m != null && m.FaltoSaludo || m == null && rv.FaltaApagado) { valor = "Falta leer"; nivel = "info"; de = "Con el motor apagado"; }
            else { valor = "No se leyeron"; nivel = "info"; de = m == null ? "No se llega a su computadora" : m.Contesto ? "Contesta, pero no se pudo leer" : "No contestaron"; }
            return new[] { "computadoras", "Frenos", valor, nivel, de };
        }
        // En qué computadoras están las fallas. Sin ninguna, en cuáles se miró
        static string DondeFallas(Revision rv)
        {
            var l = new List<string>(); var j = rv.Juntos(); var todas = new List<ModuloLeido>(rv.Modulos); if (rv.Airbag != null) todas.Add(rv.Airbag);
            if (j.Count > 0) { foreach (var c in j) foreach (var d in c.Donde) if (!l.Contains(d)) l.Add(d); }
            else { l.Add("Motor"); foreach (var m in todas) if (m.Estado == "ok" && !l.Contains(m.Nombre)) l.Add(m.Nombre); }
            if (l.Count > 2) return "En " + l.Count + " computadoras";
            for (int k = 0; k < l.Count; k++) { int p = l[k].IndexOf(" (", StringComparison.Ordinal); if (p > 0) l[k] = l[k].Substring(0, p); if (k > 0) l[k] = l[k].ToLowerInvariant(); } return string.Join(" y ", l.ToArray());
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
                // Las que no son de siempre, antes que nada: «Batería híbrida» y «Cargador» no son la batería ni la carga
                var mo = rv.Modulos.Find(delegate(ModuloLeido m) { return m.Errores.Count > 0 && !LasDemas.EsDeSiempre(m.Tipo) && t.StartsWith(m.Nombre + ": ", StringComparison.Ordinal); });
                if (mo != null) { mas(mo.Nombre + (mo.Tipo.StartsWith(LasDemas.Otra, StringComparison.Ordinal) ? ": que un mecánico lea esas fallas y diga qué son." : LasDemas.DeComodidad(mo.Tipo) ? ": probá que ande, y que un mecánico lea esas fallas." : ": que un mecánico lea y revise ese sistema antes de comprar.")); continue; }
                if (t == "Los km no coinciden" || t == "El auto volvió con menos km") mas("Kilómetros: no coinciden. Pedí que te expliquen la diferencia.");
                else if (t.StartsWith("Una computadora", StringComparison.Ordinal) || t.StartsWith("Hay computadoras", StringComparison.Ordinal) || t.StartsWith("Las computadoras", StringComparison.Ordinal)) mas("Preguntá si cambiaron alguna computadora o el tablero, y por qué.");
                else if (t.StartsWith("Hay una computadora con el chasis", StringComparison.Ordinal)) mas("Tiene una computadora de otro auto: preguntá cuándo y por qué la cambiaron, y compará el chasis con la cédula y con el grabado.");
                else if (AvisosRed.Tarjeta(t).Length > 0) mas(t + " (a probar): que lo miren.");
                else if (t.StartsWith("El chasis que da el motor", StringComparison.Ordinal)) mas("Compará el número de chasis con la cédula y con el grabado del auto.");
                else if (t.StartsWith("Parece que borraron", StringComparison.Ordinal)) mas("Parece que borraron las fallas o desconectaron la batería: preguntá por qué, y que un mecánico lo ande y lo mire antes de comprar.");
                else if (t.StartsWith("Puede que hayan borrado", StringComparison.Ordinal)) mas("Puede que hayan borrado las fallas: preguntá si lo hicieron o si desconectaron la batería, y por qué.");
                else if (t.StartsWith("Ojo con", StringComparison.Ordinal)) mas("Los contadores del motor son nuevos: preguntá si le cambiaron la batería o borraron fallas.");
                else if (t.StartsWith("Hay fallas perm", StringComparison.Ordinal)) mas("Tiene fallas permanentes: borrarlas no alcanza, hay que arreglar la falla.");
                else if (t.StartsWith("Motor muy", StringComparison.Ordinal)) mas("Estaba muy caliente: que un mecánico mire el agua, el electroventilador y el termostato antes de andar. No abras la tapa del agua en caliente.");
                else if (t.StartsWith("Carga", StringComparison.Ordinal) || t.StartsWith("Tensión", StringComparison.Ordinal)) mas("Que midan el alternador y la batería.");
                else if (t.StartsWith("Batería", StringComparison.Ordinal)) mas("Que prueben la batería.");
                else if (rv.Bateria != null && t == rv.Bateria.Titulo) mas("Que prueben la batería y los cables: al arrancar la tensión bajó de más.");
                else if (t.StartsWith("La computadora agrega", StringComparison.Ordinal) || t.StartsWith("La computadora saca", StringComparison.Ordinal)) mas("Mezcla: que busquen entradas de aire y midan la presión de combustible. Si tiene GNC, probalo primero en nafta.");
                else if (t.StartsWith("No se pudo leer", StringComparison.Ordinal) || t.StartsWith("Quedó algo", StringComparison.Ordinal)) mas("Repetí la revisión: quedaron cosas sin leer.");
                else if (t.StartsWith("Caja:", StringComparison.Ordinal)) mas("Caja: que la revise un especialista en cajas antes de comprar.");
                else if (t.StartsWith("Motor:", StringComparison.Ordinal) || t.StartsWith("Tablero:", StringComparison.Ordinal) || t.StartsWith("Carrocería:", StringComparison.Ordinal)) mas(t.Substring(0, t.IndexOf(':')) + ": que un mecánico lea esas fallas y diga qué son.");
                else if (t.StartsWith("La luz de falla", StringComparison.Ordinal)) mas(t.Contains("estuvo") ? "La luz de falla estuvo prendida: preguntá qué le arreglaron." : "Tiene la luz de falla prendida: que un mecánico vea por qué antes de comprar.");
                else if (t.Contains("no pasa")) mas("Hay chequeos del auto que dan mal: que un mecánico los mire" + (rv.Monitores != null && rv.Monitores.LuzFalla ? "." : ", aunque la luz esté apagada."));
                else if (t.StartsWith("¿El tablero", StringComparison.Ordinal)) mas("Mirá si el tablero dice «km» o «mi».");
                else if (t == rv.Km.Titulo) mas("Mirá de nuevo los km del tablero y preguntá por la diferencia.");
                else if (t.StartsWith("Airbag", StringComparison.Ordinal)) mas("Airbag: que lo revise un especialista antes de comprar.");
                else if (t.StartsWith("Frenos", StringComparison.Ordinal) || t.StartsWith("Dirección", StringComparison.Ordinal)) mas(t.Substring(0, t.IndexOf(':')) + ": que un mecánico lea y revise ese sistema.");
            }
            foreach (var c in rv.Juntos()) if (c.Grupo != Grupos.DeAntes && c.Info != null && c.Info.Causas.Count > 0) mas(c.Codigo + ": puede ser " + SinParentesis(c.Info.Causas[0]) + (c.Info.Causas.Count > 1 ? " o " + SinParentesis(c.Info.Causas[1]) : "") + ".");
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
            if (rv.EsVirtual) sb.Append(rv.EsRegistro ? "LECTURA GUARDADA\n" : "PRUEBA: AUTO VIRTUAL\n");
            sb.Append(Titulo(rv)).Append(rv.Patente.Length > 0 ? " - " + rv.Patente : "").Append('\n');
            sb.Append("Resultado: ").Append(rv.ResultadoTexto).Append('\n');
            sb.Append("Km: ").Append(double.IsNaN(rv.Km.Referencia) ? (rv.NoSeSabiaQueEra ? "falta preguntarle" : "no los informa") : rv.Km.Referencia.ToString("N0", ci) + " (" + (rv.Km.Resultado == "nosesabe" ? Cuadros(rv)[0][4].ToLowerInvariant() : rv.Km.Linea.Length > 0 ? rv.Km.Linea.Substring(0, 1).ToLowerInvariant() + rv.Km.Linea.Substring(1) : rv.Km.Corto.ToLowerInvariant()) + ")").Append('\n');
            var j = rv.Juntos();
            if (j.Count == 0) sb.Append(rv.FaltaLeer.Count > 0 ? "Fallas: no se pudieron leer" : "Fallas: ninguna" + (rv.PuedeBorrado ? ". " + rv.BorradoTexto : ""));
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
            var sb = new StringBuilder(Pagina("Revisión " + (rv.Patente.Length > 0 ? rv.Patente : Titulo(rv)), "Revisión de auto usado · " + rv.Fecha.ToString("dd/MM/yyyy HH:mm"), "una"));
            sb.Append("<div class=\"cab\"><div><h1>").Append(E(Titulo(rv))).Append("</h1><div class=\"sub\">");
            var datos = new List<string>();
            if (rv.Patente.Length > 0) datos.Add("<b>" + E(rv.Patente) + "</b>");
            if (rv.Auto.Motor.Length > 0) datos.Add(E(rv.Auto.Motor)); else if (rv.Combustible.Length > 0) datos.Add(E(rv.Combustible));
            if (rv.Usa.Length > 0) datos.Add("Usa: " + E(rv.Usa.ToLowerInvariant()));
            datos.Add("Chasis: " + (rv.Vin.Length > 0 ? E(rv.Vin) + (rv.VinEscrito ? " (de la cédula: el auto no lo informa)" : "") : "el auto no lo informa"));
            if (rv.MotorNumero.Length > 0) datos.Add("Motor N.º " + E(rv.MotorNumero) + " (anotado)"); else if (rv.SerieMotor.Length > 0) datos.Add("Motor N.º " + E(rv.SerieMotor));
            if (rv.ArregloTexto.Length > 0) datos.Add(E(rv.ArregloTexto));
            sb.Append(string.Join(" · ", datos.ToArray())).Append("</div>");
            if (rv.EsVirtual) sb.Append(rv.EsRegistro ? (rv.EsSimulado ? BannerRegistroVirtual : BannerRegistro) : BannerVirtual);
            sb.Append(Veredicto(rv.Resultado == "ok" && !rv.Completo ? "info" : rv.Resultado, rv.ResultadoTexto)).Append(rv.SinRevisarTexto.Length > 0 ? "<div class=\"sub\" style=\"margin-top:4px\">" + E(rv.SinRevisarTexto) + "</div>" : "").Append("</div>");
            string qr = ""; try { qr = new Qr(TextoQr(rv)).Svg(); } catch { }
            if (qr.Length > 0) sb.Append("<div class=\"qr\">").Append(qr).Append("Escaneá el resumen</div>");
            sb.Append("</div><div class=\"auto\"><!--VISUAL--></div><div class=\"t4\">");
            foreach (var c in Cuadros(rv).GetRange(0, 4)) sb.AppendFormat("<div>{0}<b style=\"color:{1}\">{2}</b>{3}</div>", E(c[1]), Color(c[3]), E(c[2]), E(c[4]));
            sb.Append("</div>");

            var nivel = McKayCarScan.Piezas.Niveles(rv); var j = Fallas(rv, nivel); var lugares = new List<string>(); var hoja = Medir(rv);
            sb.Append("<div class=\"dos\"><div><h2>Kilómetros</h2><div>").Append(E(rv.Km.Titulo)).Append(rv.Km.Titulo.EndsWith("?", StringComparison.Ordinal) ? " " : ". ").Append(E(Oraciones(rv.Km.Detalle, 430))).Append("</div>");
            for (int i = 0; i < rv.Km.Avisos.Count && i < 2; i++) if (!rv.Km.Detalle.Contains(rv.Km.Avisos[i])) sb.Append("<div style=\"margin-top:3px\">• ").Append(E(Corta(rv.Km.Avisos[i], 190))).Append("</div>");
            string bo = Reporte.BorradoFrase(rv); if (!double.IsNaN(Reporte.BorradoEn(rv))) sb.Append("<div style=\"margin-top:3px\">• ").Append(E(bo)).Append("</div>");
            var tabla = new StringBuilder();
            if (rv.KmTablero.Length > 0) { double an = Kilometros.Anotados(rv.KmTablero); Fila(tabla, "Tablero (anotado por vos)", double.IsNaN(an) ? rv.KmTablero : an.ToString("N0", ci) + " km"); }
            if (rv.ArranquesComo == "leido") Fila(tabla, "Arranques del motor", rv.Arranques.ToString("N0", ci) + (double.IsNaN(rv.JuicioArranques.KmPor) ? "" : " (" + rv.JuicioArranques.KmPor.ToString(rv.JuicioArranques.KmPor < 10 ? "N1" : "N0", ci) + " km cada uno)"));
            foreach (var k in rv.Kms) { if (k.Descartado || lugares.Contains(k.Lugar) || lugares.Count >= 6) continue; lugares.Add(k.Lugar); Fila(tabla, k.Nombre, k.Km.ToString("N0", ci) + " km" + (k.Dudoso ? " (dudoso)" : k.Contra == "mas" ? " (más)" : k.Contra == "menos" ? " (menos)" : k.Contra == "antes" ? " (de antes)" : "")); }
            string t = tabla.Length > 0 ? "<table style=\"margin-top:11px\">" + tabla + "</table>" : "";
            sb.Append("</div>" + (t.Length > 0 ? "<div>" + t + "</div>" : "") + "</div>");

            sb.Append("<div><h2>Fallas</h2>");
            if (j.Count == 0) sb.Append(rv.FaltaLeer.Count > 0 ? "<b>No se pudo leer: " + E(string.Join(", ", rv.FaltaLeer.ToArray())) + ".</b>" : "Las computadoras que contestaron no tienen fallas guardadas.");
            else
            {
                sb.Append("<table><tr><th style=\"width:62px\">Código</th><th>Qué significa</th><th style=\"width:112px\">Dónde</th><th style=\"width:" + (ComoLargo(j, rv) ? 270 : 148) + "px\">Cómo está</th></tr>");
                int tope = hoja.Codigos;
                int grupo = 0; bool varios = j.Exists(delegate(CodigoJunto x) { return x.Grupo != j[0].Grupo; });
                for (int i = 0; i < j.Count && i < tope; i++)
                {
                    if (varios && j[i].Grupo != grupo) { grupo = j[i].Grupo; sb.Append("<tr><td colspan=\"4\" style=\"padding-top:7px\"><b>").Append(E(Grupos.Titulo(grupo))).Append("</b></td></tr>"); }
                    var c = j[i]; string g; if (!nivel.TryGetValue(c.Codigo, out g)) g = "atencion";
                    sb.AppendFormat("<tr><td><b style=\"color:{0}\">{1}</b></td><td>{2}</td><td>{3}</td><td>{4}</td></tr>", Color(g), E(c.Codigo), E(Corta(c.Titulo, 105)) + (hoja.Frases && c.Info != null && c.Info.Frase.Length > 0 ? "<div style=\"color:#56646E;font-size:13px\">" + E(c.Info.Frase) + "</div>" : ""), E(Donde(c.Donde)), E(Como(c, rv)));
                }
                if (j.Count > tope) sb.Append("<tr><td></td><td colspan=\"3\">Y ").Append(j.Count - tope).Append(" más").Append(OtrasDeAntes(j, tope)).Append(": están en la app.</td></tr>");
                sb.Append("</table>");
            }
            if (rv.Bateria != null) sb.Append("<div style=\"margin-top:6px\"><b>Batería al arrancar:</b> ").Append(E(rv.Bateria.Titulo)).Append(".</div>");
            sb.Append("</div>");
            // Lo que no entra adelante sin achicar el auto pasa arriba de la segunda hoja
            var atras = new StringBuilder(); var va = hoja.RevisarAtras ? atras : sb; va.Append("<div><h2>Qué revisar o preguntar</h2><ul>");
            var que = QueRevisar(rv); for (int i = 0; i < que.Count && i < hoja.Revisar; i++) va.Append("<li>").Append(E(que[i])).Append("</li>");
            if (que.Count > hoja.Revisar) va.Append("<li>Y ").Append(que.Count - hoja.Revisar).Append(" más: ").Append(que.Count - hoja.Revisar == 1 ? "está" : "están").Append(" en la app.</li>");
            va.Append("</ul></div>");
            DelModelo(hoja.ModeloAtras ? atras : sb, rv, j.Count);
            var q = rv.Lectura;
            if (q.Terminada && q.Nivel != "ok") sb.AppendFormat("<div class=\"av\" style=\"border-color:{0}\"><b style=\"color:{0}\">{1}.</b> {2}</div>", Color(q.Nivel), E(q.Titulo), E(q.Texto));
            if (rv.AvisoAdaptador.Length > 0) sb.AppendFormat("<div class=\"av\" style=\"border-color:{0}\"><b style=\"color:{0}\">Sobre el adaptador.</b> {1}</div>", Color("atencion"), E(Corta(rv.AvisoAdaptador, 190)));
            if (rv.Notas.Length > 0) sb.Append("<div><h2>Notas</h2>").Append(E(Corta(rv.Notas, 260))).Append("</div>");
            sb.Append("<div class=\"pie\">").Append(q.Terminada && q.Nivel == "ok" ? "Se leyó todo lo que este auto da. " : "").Append("Muestra lo que informan las computadoras del auto. No reemplaza a un mecánico: los golpes, el desgaste y lo que no tiene sensor no aparecen acá.</div></div>");
            Detalle(sb, rv, atras.ToString(), hoja.RevisarAtras); sb.Append("</body></html>");
            return sb.ToString();
        }

        // La segunda hoja: todas las computadoras, la historia del motor y cómo estaba al medirlo. Es lo mismo que se ve en la app
        static void Detalle(StringBuilder sb, Revision rv, string primero, bool cargada)
        {
            sb.Append("<div class=\"una otra" + (cargada && rv.Minuto != null ? " ll" : "") + "\"><div class=\"marca\"><b>El detalle</b><span>").Append(E(Titulo(rv) + (rv.Patente.Length > 0 ? " · " + rv.Patente : "") + " · " + rv.Fecha.ToString("dd/MM/yyyy HH:mm"))).Append("</span></div>").Append(primero);
            var l = Reporte.Computadoras(rv); string so = Reporte.SobreLasQueNo(rv, l); int medio = (l.Count + 1) / 2;
            sb.Append("<h2>Computadoras</h2><div class=\"dd\"><div>"); for (int i = 0; i < l.Count; i++) { if (i == medio) sb.Append("</div><div>"); Dato(sb, l[i]); } sb.Append("</div></div>"); if (so.Length > 0) sb.Append("<div class=\"nt\">").Append(E(so)).Append("</div>");
            var h = Reporte.Historia(rv); sb.Append("<h2>Historia del motor</h2><div class=\"dd\"><div>"); Grupo(sb, h[0]); Grupo(sb, h[2]); sb.Append("</div><div>"); Grupo(sb, h[1]); Grupo(sb, h[3]); var red = h.Find(delegate(GrupoInforme g) { return g.Id == "red"; }); if (red != null) Grupo(sb, red); else if (rv.EnVivo != null) sb.Append("<div class=\"nt\" style=\"margin-top:6px\"><b>Datos en vivo, ").Append(E(rv.EnVivo.Dura)).Append(".</b> ").Append(E(rv.EnVivo.Corto)).Append("</div>"); /* en la columna que queda más corta: la hoja son dos carillas */ sb.Append("</div></div>");
            var m = Reporte.Motor(rv); m.AddRange(Reporte.Sonda(rv)); medio = (m.Count + 1) / 2;
            if (m.Count > 0) { sb.Append("<h2>El motor al medirlo</h2><div class=\"dd\"><div>"); for (int i = 0; i < m.Count; i++) { if (i == medio) sb.Append("</div><div>"); Dato(sb, m[i]); } sb.Append("</div></div>"); string f = Reporte.FaltaMedir(rv); if (f.Length > 0) sb.Append("<div class=\"nt\">").Append(f == "frio" ? "El motor estaba frío: así no se puede juzgar la mezcla." : "Se leyó con el motor apagado: la mezcla y la carga no se midieron.").Append("</div>"); }
            if (rv.Minuto != null && !cargada) Minuto(sb, rv.Minuto); else if (rv.Minuto != null) sb.Append("<div class=\"nt\" style=\"margin-top:4px\"><b>Un minuto del motor, quieto y regulando.</b> ").Append(E(rv.Minuto.Resumen)).Append(".</div>");      // con mucho para preguntar arriba, las líneas no entran: están en la app
            if (rv.Arrancada != null) sb.Append("<div class=\"nt\" style=\"margin-top:6px\"><b>Cómo arrancó, los primeros ").Append(rv.Arrancada.Motor.Dura.ToString("0", CultureInfo.InvariantCulture)).Append(" segundos.</b> ").Append(E(rv.Arrancada.Resumen)).Append(". Es lo que hizo; no dice si está bien o mal.</div>");
            var no = rv.Lectura.Pasos.FindAll(delegate(PasoLectura p) { return p.Estado == "noinforma" || p.Estado == "fallo"; });
            if (rv.Lectura.Terminada && no.Count > 0 && primero.Length < 500 && rv.Minuto == null) {      // si arriba ya va qué preguntar, o va el minuto, no entra; lo que faltó está en la primera hoja
                sb.Append("<h2>Qué no se pudo saber</h2><ul>"); foreach (var p in no) sb.Append("<li><b>").Append(E(p.Nombre)).Append(".</b> ").Append(E(Corta(p.Detalle.Length > 0 ? p.Detalle : "Este auto no lo informa.", 170))).Append("</li>"); sb.Append("</ul>"); }
            sb.Append("</div>");
        }
        static void Dato(StringBuilder sb, Renglon f) { sb.Append("<div class=\"rn\"><div><span>").Append(E(f.Nombre)).Append(f.Marca.Length > 0 ? "<i class=\"mk\">" + E(f.Marca) + "</i>" : "").Append("</span><b").Append(!f.Sabe ? " style=\"color:#6B7982;font-weight:400\"" : f.Nivel == "info" ? "" : " style=\"color:" + Color(f.Nivel) + "\"").Append(">").Append(E(f.Valor)).Append("</b></div>").Append(f.Nota.Length > 0 && f.Nota != "Normal" ? "<div class=\"nt\">" + E(f.Nota) + "</div>" : "").Append("</div>"); }
        // Las mismas líneas que en la pantalla: sin colores de bien o mal, porque no hay con qué compararlas
        static void Minuto(StringBuilder sb, MinutoMotor m)
        {
            var ci = CultureInfo.InvariantCulture; sb.Append("<h2>Un minuto del motor</h2><div class=\"nt\">Quieto y regulando, durante ").Append(m.Dura.ToString("0", ci)).Append(" segundos. Es lo que hizo; no dice si está bien o mal.</div><div class=\"mi\">");
            foreach (var s in m.Series)
            {
                var e = GraficoMinuto.Escala(s); Func<double, string> y = delegate(double v) { return (2 + 48 * (1 - (v - e[0]) / (e[1] - e[0]))).ToString("0.#", ci); }; var p = new StringBuilder();
                foreach (var q in s.Puntos) p.Append(p.Length > 0 ? " " : "").Append((Math.Max(0, Math.Min(1, q.Key / Math.Max(1, m.Dura))) * 200).ToString("0.#", ci)).Append(',').Append(y(q.Value));
                sb.Append("<div>").Append(E(s.Nombre)).Append("<b>").Append(E(s.Texto)).Append("</b><svg viewBox=\"0 0 200 52\" preserveAspectRatio=\"none\">").Append(s.Id == "mezcla" ? "<line x1=\"0\" x2=\"200\" y1=\"" + y(0) + "\" y2=\"" + y(0) + "\" stroke=\"#9AA7AF\" stroke-width=\"1\" vector-effect=\"non-scaling-stroke\"/>" : "")
                    .Append("<polyline points=\"").Append(p).Append("\" fill=\"none\" stroke=\"#141B20\" stroke-width=\"1.6\" stroke-linejoin=\"round\" vector-effect=\"non-scaling-stroke\"/></svg></div>");
            }
            sb.Append("</div>");
        }
        static void Grupo(StringBuilder sb, GrupoInforme g)
        {
            sb.Append("<h3>").Append(E(g.Titulo)).Append("</h3>"); foreach (var f in g.Filas) Dato(sb, f); if (g.Pie.Length > 0) sb.Append("<div class=\"nt\" style=\"margin-top:4px\">").Append(E(g.Pie)).Append("</div>");
        }
        // Campañas de la marca y mala fama: pocas líneas, y se dice que no salieron de la lectura
        static void DelModelo(StringBuilder sb, Revision rv, int fallas)
        {
            var c = Avisos.DeCampanas(rv); var f = Avisos.DeFama(rv);
            if (c.Count + f.Count == 0) return;
            int tope = fallas > 6 ? 2 : 3, deFama = Math.Min(f.Count, c.Count == 0 ? tope : 1), deMarca = Math.Min(c.Count, tope - deFama);
            sb.Append("<div><h2>Del modelo (no salió de la lectura)</h2><ul>");
            for (int i = 0; i < deMarca; i++) sb.Append("<li>Revisión de la marca: <b>").Append(E(c[i].Titulo)).Append(".</b> ").Append(E(c[i].Condicion.Length > 0 ? c[i].Condicion + " " : "")).Append("Puede estar incluido: confirmalo con el chasis en la marca.</li>");
            for (int i = 0; i < deFama; i++) sb.Append("<li>Mala fama: <b>").Append(E(f[i].Titulo)).Append(".</b> ").Append(E(f[i].Condicion)).Append("</li>");
            int mas = c.Count + f.Count - deMarca - deFama;
            if (mas > 0) sb.Append("<li>").Append(mas == 1 ? "Hay 1 aviso más" : "Hay " + mas + " avisos más").Append(" en la app.</li>");
            sb.Append("</ul></div>");
        }
        // Corta solo al final de una oración: una frase a medias puede decir lo contrario
        static string Oraciones(string s, int n)
        {
            if (s.Length <= n) return s;
            int i = s.LastIndexOf(". ", n - 1, StringComparison.Ordinal);
            return i > 0 ? s.Substring(0, i + 1) : Corta(s, n);
        }
        static string Corta(string s, int n) { if (s.Length <= n) return s; int i = s.LastIndexOf(' ', n - 1); return s.Substring(0, i > n / 2 ? i : n - 1).TrimEnd(',', '.', ' ', ':') + "..."; }

        public const string BannerVirtual = "<div class=\"pru\">PRUEBA CON UN AUTO VIRTUAL: estos datos son simulados, no son de un auto real.</div>";
        public const string BannerRegistro = "<div class=\"pru\">LECTURA GUARDADA: se repitió una grabación, el auto no estaba conectado. El final del número de chasis está tapado con ceros.</div>";
        public const string BannerRegistroVirtual = "<div class=\"pru\">LECTURA GUARDADA DE UN AUTO VIRTUAL: estos datos son simulados, no son de un auto real.</div>";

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
        public volatile bool FaltaContacto;      // conectando: el adaptador anda y el auto no contesta. La ventana lo dice, y no hay que tocar nada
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
        public static void Soltar() { try { SetThreadExecutionState(Continuo); } catch { } }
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

        void ExigirAdaptador()
        {
            CharlaCeder(); CerrarVigia();
            if (Obd == null) throw new Exception("Primero conectá el adaptador.");
            if (!Obd.Enchufado) throw new Exception(McKayCarScan.Obd.Desenchufado);
        }

        // Guarda toda la conversación con el adaptador en la carpeta de lecturas y devuelve el archivo.
        // Hay uno solo por auto: el de la revisión se guarda solo, y cuando se lee todo o se anotan los km se escribe el mismo de nuevo
        string lecturaRuta = "", lecturaVin = ""; DateTime lecturaInicio, lecturaFecha;
        public string LecturaRuta { get { return lecturaRuta; } }
        public string GuardarRegistro(string carpeta)
        {
            if (Registrador.Vacio) throw new Exception("Todavía no hay nada para guardar: primero tocá «Revisar el auto».");
            return GuardarEn(carpeta, true);
        }
        string GuardarEn(string carpeta, bool porPedido)
        {
            var rv = Ultima; string vin = rv == null ? "" : rv.Vin;
            bool misma = lecturaRuta.Length > 0 && lecturaInicio == Registrador.Inicio && (lecturaVin.Length == 0 || vin.Length == 0 || lecturaVin == vin) && string.Equals(Path.GetDirectoryName(lecturaRuta), carpeta.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase);
            if (!misma) { lecturaFecha = rv == null ? DateTime.Now : rv.Fecha; lecturaVin = ""; }
            string auto = rv == null ? "" : rv.Auto.Reconocido ? rv.Auto.Titulo : (rv.Marca + " " + rv.AnioModelo).Trim();
            Directory.CreateDirectory(carpeta);
            string ruta = Lecturas.RutaPara(carpeta, Lecturas.NombrePara(auto, lecturaFecha, rv != null ? rv.EsSimulado : !Registrador.HayReal), misma ? lecturaRuta : "");
            if (rv != null) Registrador.Resumen = ResumenDe(rv, Completa, Escucha, Aprendido);
            if (porPedido) Registrador.Guardar(ruta); else Registrador.Copiar(ruta);
            if (misma && !string.Equals(ruta, lecturaRuta, StringComparison.OrdinalIgnoreCase)) try { File.Delete(lecturaRuta); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            lecturaRuta = ruta; lecturaInicio = Registrador.Inicio; if (vin.Length > 0) lecturaVin = vin;
            return ruta;
        }
        // Lo último que no se pudo guardar solo, y por qué. La ventana lo dice una vez: si no, parecería que quedó guardado
        string malGuardado = "";
        void NoGuardo(Exception ex) { malGuardado = ex.Message; }
        public string SacarMalGuardado() { string m = malGuardado; malGuardado = ""; return m; }

        // Sola, sin que la pidan: nada más que las de autos de verdad. Si no se puede, queda igual la copia de respaldo
        void GuardarSola()
        {
            GuardarMemoria();
            bool yaEsta = lecturaRuta.Length > 0 && lecturaInicio == Registrador.Inicio;      // la de un auto virtual, solo si la guardaron a mano
            if (Registrador.Vacio || !(Registrador.HayReal || yaEsta) || (Obd != null && Obd.EsRegistro)) return;
            try { GuardarEn(yaEsta ? Path.GetDirectoryName(lecturaRuta) : Lecturas.Carpeta, false); } catch (Exception ex) { NoGuardo(ex); }
        }

        public Tarea Conectar(string modo, string destino)
        {
            Desconectar();
            if (modo != "registro") { Biblioteca = null; if (lecturaEnBiblioteca) { Registrador.Limpiar(); lecturaEnBiblioteca = false; } }      // lo del auto anterior ya quedó con él
            else RutaRegistro = destino;
            Ultima = null; UltimoInforme = ""; Bateria = null; Completa = null; OlvidarEscucha();      // lo que siga es de otro auto hasta que se lo lea
            Modelos.OlvidarElegidosDeRegistro();
            if (modo == "registro")
            {
                // Repetir un registro no se vuelve a grabar: no pisa lo que haya del auto real
                return Tarea.Iniciar(delegate(Tarea t) { return ConectarCanal(t, modo, destino); });
            }
            return Tarea.Iniciar(delegate(Tarea t)
            {
                Conectando = true;
                Registrador.EmpezarConexion(modo == "virtual" ? "auto virtual " + destino : modo == "wifi" ? "WiFi" : string.IsNullOrEmpty(destino) ? "USB o Bluetooth, buscando el puerto" : "puerto " + destino, modo == "virtual");
                Corte.Mirar(delegate { return t.Cancelada; });
                try { return ConectarCanal(t, modo, destino); }
                catch (Exception ex) { Corte.Soltar(); Registrador.Nota("NO CONECTÓ: " + ex.Message); CopiarRegistro(); throw; }
                finally { Conectando = false; }
            });
        }

        volatile bool Conectando;
        // El adaptador anda, el auto no contestó, y con este adaptador se puede probar como Volkswagen viejo
        public bool PuedeVwMudo { get; private set; }
        string modoDe = "", destinoDe = "";
        // Lo pidió la persona, después de que el auto no contestara (ver VwViejos.cs)
        public Tarea LeerVwMudo()
        {
            return Tarea.Iniciar(delegate(Tarea t)
            {
                Energia.NoSuspender();
                lock (this)
                {
                    Registrador.EmpezarConexion("Volkswagen viejo, porque la persona lo pidió", modoDe == "virtual"); Corte.Mirar(delegate { return t.Cancelada; }); string p; int v; var o = new Obd(new CanalRegistrado(HacerCanal(t, modoDe, destinoDe, out p, out v), Registrador));
                    try { var r = o.LeerVwMudo(delegate(string s, int n) { t.Avisar(s, n); }); if (t.Cancelada) throw new Cortado(); if (r.Vin.Length == 17) Registrador.Conocer(r.Vin); Registrador.Nota("Leído como Volkswagen viejo: " + (r.Hablo ? "contestó" : "no contestó")); return r; }
                    catch (Exception ex) { Registrador.Nota("NO SE PUDO: " + ex.Message); throw; }
                    finally { Corte.Soltar(); o.Dispose(); CopiarRegistro(); GuardarSola(); }
                }
            });
        }
        Obd ConectarCanal(Tarea t, string modo, string destino)
        {
            string puertoCom; int velocidad; PuedeVwMudo = false; modoDe = modo; destinoDe = destino; ICanal canal = HacerCanal(t, modo, destino, out puertoCom, out velocidad);
            var o = new Obd(modo == "registro" ? canal : new CanalRegistrado(canal, Registrador));
            try { o.Conectar(delegate(string s, int p) { t.Avisar(s, p); t.FaltaContacto = o.FaltaContacto; }); if (t.Cancelada) throw new Cortado(); }
            catch (Cortado) { Corte.Soltar(); PuedeVwMudo = o.SeBusco && !o.Conectado && o.EsStn; o.Dispose(); throw; }      // lo cortó la persona: no hay nada para guardar
            catch { PuedeVwMudo = modo != "registro" && o.SeBusco && o.EsStn; o.Dispose(); if (modo != "registro") GuardarSola(); throw; }      // el adaptador anda y el auto no contestó: también sirve para saber qué pasó
            if (modo != "registro") Registrador.Conectado(o.Elm.ProtocoloTexto + " · " + (o.Chip.Length > 0 ? o.Chip : o.Elm.Version));
            if (puertoCom.Length > 0) AdaptadorRecordado.Guardar(puertoCom, velocidad);
            Obd = o;
            return o;
        }
        ICanal HacerCanal(Tarea t, string modo, string destino, out string puertoCom, out int velocidad)
        {
            ICanal canal; puertoCom = ""; velocidad = 0;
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
            return canal;
        }

        public Tarea Revisar(string patente, string km, string notas)
        {
            return Tarea.Iniciar(delegate(Tarea t)
            {
                ExigirAdaptador();
                Energia.NoSuspender();
                lock (this)
                {
                    string vinAntes = Ultima == null ? "" : Ultima.Vin;
                    Ultima = null; UltimoInforme = "";
                    var copia = Obd.EsCopia ? (CanalRepetido)Obd.Elm.Canal : null; var deQuien = copia == null ? null : AutoCopiado.Leer(Path.GetDirectoryName(copia.Copia));      // un auto virtual: se sabe cuál es, es de cuando se copió, y no va al Historial
                    if (deQuien != null && deQuien.Modelo.Length > 0) Modelos.ElegirDeCopia(deQuien.Marca, deQuien.Modelo, deQuien.Motor, deQuien.Forma);
                    Revision rv;
                    Corte.Mirar(delegate { return t.Cancelada; });
                    // Adentro se perdonan errores sueltos: si se cortó, lo que devuelva no sirve
                    try { rv = Obd.Revisar(delegate(string s, int p) { t.Avisar(s, p); }, patente, km); if (t.Cancelada) throw new Cortado(); Corte.Soltar(); }
                    catch (Cortado) { Corte.Soltar(); if (!Obd.EsRegistro) { Registrador.Nota("LA CORTÓ LA PERSONA"); CopiarRegistro(); } throw; }
                    catch (Exception ex) { if (!Obd.EsRegistro) { Registrador.Nota("LA REVISIÓN SE CORTÓ: " + ex.Message); CopiarRegistro(); GuardarSola(); } throw; }
                    rv.Notas = notas ?? ""; LoDelArranque(Obd, rv);
                    var b = Obd.EsRegistro ? Biblioteca : null;
                    if (b != null)
                    {
                        // Sigue siendo la revisión de ese día: con su chasis entero, su fecha y su informe
                        rv.DeBiblioteca = true; rv.EsVirtual = b.EsVirtual; rv.EsRegistro = b.EsRegistro; rv.Fecha = b.Fecha; rv.Usa = b.Usa; rv.Arreglo = b.Arreglo; rv.ArregloKm = b.ArregloKm; rv.MotorNumero = b.MotorNumero;
                        if (b.Vin.Length == 17 && rv.Vin.Length == 17 && b.Vin.Substring(0, 10) == rv.Vin.Substring(0, 10)) { string tapado = rv.Vin; rv.Vin = b.Vin; foreach (var m in rv.Modulos) if (m.Vin == tapado) m.Vin = b.Vin; McKayCarScan.Obd.Reconocer(rv); }
                        rv.Juntadas = SumarOtras(rv, b, delegate(string s, int p) { t.Avisar(s, p); }); Evaluador.Evaluar(rv);
                    }
                    else if (Obd.EsRegistro) { var x = Lecturas.Leer(RutaRegistro); if (x != null && x.Revisada) { rv.Fecha = x.Fecha; Evaluador.Evaluar(rv); } }      // es de ese día, no de hoy
                    if (copia != null) { rv.DeBiblioteca = rv.EsCopia = true; rv.SinCopiar = copia.SinEvidencia.Count; DeQuienEs(rv, deQuien); var acta = CopiaAuto.Leer(copia.Copia); if (acta != null) rv.Fecha = acta.Fecha; Evaluador.Evaluar(rv); }
                    // Una lectura donde después se probó otro idioma, o que siguió con el motor prendido: se ve como quedó
                    ComoQuedo(Obd, rv, delegate(string s, int p) { t.Avisar(s, p); });
                    if (Bateria != null) { rv.Bateria = Bateria; rv.Pruebas.Add("batería al arrancar"); Evaluador.Evaluar(rv); }
                    if (!Obd.EsRegistro) { Registrador.Conocer(rv.Vin); foreach (var m in rv.Modulos) Registrador.Conocer(m.Vin); if (rv.Llegada != null) Registrador.Nota("LLEGADA: " + rv.Llegada.ATexto()); }
                    if (vinAntes.Length > 0 && vinAntes != rv.Vin) OlvidarEscucha();      // pasaron el adaptador a otro auto
                    // Una copia o una lectura donde se escuchó todo: lo que se dijeron las computadoras también es del informe
                    if (Escucha == null) Escucha = OirLoGuardado(Obd, rv);
                    if (Escucha != null) { Escucha.Familia = rv.Familia; Escucha.Es(rv); if (LoOido(rv, Escucha)) Evaluador.Evaluar(rv); }
                    if (!Obd.EsRegistro) SumarLoDeAntes(rv);
                    Ultima = rv;
                    var cods = new List<string>();
                    foreach (var c in rv.Codigos) cods.Add(c.Codigo + "/" + c.Tipo);
                    if (!Obd.EsRegistro) Registrador.Nota("Revisión terminada: " + rv.Resultado + " · códigos: " + (cods.Count == 0 ? "ninguno" : string.Join(" ", cods.ToArray())) + " · lectura: " + rv.Lectura.Titulo);
                    Completa = null;
                    if (!Obd.EsRegistro) { AnotarFichas(rv); Registrador.Resumen = ResumenDe(rv, null, Escucha, Aprendido); CopiarRegistro(); }
                    if (b != null) { UltimoInforme = b.Archivo; return rv; }
                    if (copia != null) { AutosCopiados.Corregir(deQuien, rv); return rv; }
                    try { UltimoInforme = Historial.Guardar(rv); } catch (Exception ex) { UltimoInforme = ""; NoGuardo(ex); }
                    GuardarLectura(rv);
                    MemoriaKm.Guardar(rv);
                    return rv;
                }
            });
        }

        // Una lectura guardada o una copia se ve como quedó al final: con el otro idioma que se probó, lo del motor prendido y el minuto que se grabó. Lo usa también la Memoria (Ordenar.cs)
        internal static void ComoQuedo(Obd o, Revision rv, Action<string, int> avisar)
        {
            var gr = o.Elm.Canal as CanalRepetido; if (gr == null) return;
            if (gr.HayOtroIdioma) try { o.ProbarIdioma(rv, avisar); } catch (Exception) { }
            if (gr.HayMotorPrendido && !rv.EnMarcha) try { o.SumarMotor(rv, avisar); } catch (Exception) { }
            if (gr.Minuto.Length > 0) rv.Minuto = MinutoMotor.De(gr.Minuto); if (gr.EnVivo.Length > 0) rv.EnVivo = ResumenVivo.De(gr.EnVivo);
            if (gr.Dijo.Length > 0) { foreach (var x in gr.Dijo.Split(';')) { int i = x.IndexOf('='); if (i <= 0) continue; if (x.StartsWith("motor=", StringComparison.Ordinal)) rv.MotorDicho = x.Substring(i + 1); else if (x == "caja=manual") rv.CajaManual = true; } Obd.PonerMotorDicho(rv); }
        }
        // Cómo estaba al enchufarlo y lo que se grabó al arrancar. Va antes de juntarla con las otras del mismo día: de la llegada vale la primera
        internal static void LoDelArranque(Obd o, Revision rv)
        {
            var gr = o.Elm.Canal as CanalRepetido; if (gr == null) return; if (gr.Llegada.Length > 0) rv.Llegada = AlLlegar.De(gr.Llegada); if (gr.HayMotorPrendido && rv.SumoMotor == DateTime.MinValue) rv.SumoMotor = rv.Fecha;
            var a = gr.Arranque.Length > 0 ? Arrancada.De(gr.Arranque) : null; if (a != null) { if (a.Sirve) rv.Arrancada = a; if (rv.Bateria == null && a.Bateria != null) { rv.Bateria = a.Bateria; rv.Pruebas.Add("batería al arrancar"); } }
            if (rv.Llegada != null || a != null) Evaluador.Evaluar(rv);
        }
        // Si se escuchó todo, lo que se dijeron las computadoras. null: no se escuchó
        internal static EscuchaLeida OirLoGuardado(Obd o, Revision rv)
        {
            var gr = o.Elm.Canal as CanalRepetido; if (gr == null || !gr.TieneEscuchaEntera) return null;
            try { var oi = o.Escuchar(rv.Familia, null, null); return oi.Estado == "ok" ? oi : null; } catch (Exception) { return null; }
        }
        // Lo que se sabe del auto copiado y no está en su lectura
        internal static void DeQuienEs(Revision rv, AutoCopiado a)
        {
            if (a == null) return; rv.AnioCopia = a.Anio; rv.CuentaService = a.CuentaService; if (rv.MotorProgramado == DateTime.MinValue) { var de = Reporte.DeCopia(a); if (de != null) rv.MotorProgramado = de.MotorProgramado; }
            McKayCarScan.Obd.Reconocer(rv); if (a.Usa.Length > 0) rv.Usa = a.Usa;
        }

        // Ya se revisó en contacto y ahora el motor está en marcha: se mide lo que falta y se suma a la misma revisión
        public Tarea SumarMotor()
        {
            return Tarea.Iniciar(delegate(Tarea t)
            {
                ExigirAdaptador(); Energia.NoSuspender(); var rv = Ultima; if (rv == null) throw new Exception("Primero revisá el auto.");
                lock (this)
                {
                    Obd.EsperarContacto(delegate(string s, int p) { t.Avisar(s, p); t.FaltaContacto = Obd.FaltaContacto; }, delegate { return t.Cancelada; }); t.FaltaContacto = false;
                    Obd.SumarMotor(rv, delegate(string s, int p) { t.Avisar(s, p); });
                    if (!Obd.EsRegistro) { Registrador.Nota("Se sumó lo del motor prendido: " + rv.Resultado); AnotarFichas(rv); Registrador.Resumen = ResumenDe(rv, Completa, Escucha, Aprendido); CopiarRegistro(); }
                    try { UltimoInforme = Historial.Actualizar(rv, UltimoInforme); GuardarLectura(rv); } catch (Exception ex) { NoGuardo(ex); }
                    return rv;
                }
            });
        }

        // Agrega la patente, los km y las notas a la revisión que ya está hecha: no le vuelve a preguntar nada al auto
        // Devuelve "" o por qué no se pudo guardar el informe.
        public string Completar(string patente, string km, string notas) { return Completar(patente, km, notas, Ultima == null ? "" : Ultima.Usa); }
        public string Completar(string patente, string km, string notas, string usa) { var u = Ultima; return Completar(patente, km, notas, usa, u == null ? "" : u.Arreglo, u == null ? "" : u.ArregloKm, u == null ? "" : u.MotorNumero); }
        public string Completar(string patente, string km, string notas, string usa, string arreglo, string arregloKm, string motorNumero)
        {
            var rv = Ultima;
            if (rv == null) return "";
            rv.Arreglo = (arreglo ?? "").Trim(); rv.ArregloKm = (arregloKm ?? "").Trim(); rv.MotorNumero = (motorNumero ?? "").Trim().ToUpperInvariant();
            rv.Usa = usa ?? "";
            rv.Patente = patente ?? ""; rv.KmTablero = km ?? ""; rv.Notas = notas ?? "";
            Modelos.PasarAPatente(rv.Vin, rv.Patente);
            McKayCarScan.Obd.Reconocer(rv);
            MemoriaKm.Buscar(rv);
            Evaluador.Evaluar(rv);
            MemoriaKm.Guardar(rv); if (rv.EsCopia) return "";
            try { UltimoInforme = Historial.Actualizar(rv, UltimoInforme); GuardarLectura(rv); if (rv.EsSimulado) GuardarSola(); return ""; }
            catch (Exception ex) { return ex.Message; }
        }

        // El auto no dio su chasis y la persona lo escribió, mirando la cédula. Nunca pisa el que dio el auto
        public bool PonerChasis(string escrito)
        {
            var rv = Ultima; string v = LimpiarChasis(escrito);
            if (rv == null || v.Length != 17 || (rv.Vin.Length == 17 && !rv.VinEscrito && !rv.VinDudoso)) return false;
            Registrador.Conocer(v);
            if (Obd != null) Obd.ChasisEscrito = v;      // si se revisa de nuevo sin desconectar, sigue siendo este auto
            rv.Vin = v; rv.VinEscrito = true; rv.VinDudoso = false; rv.Marca = Vin.Fabricante(v); rv.AnioModelo = Vin.Anio(v, rv.Protocolo);
            return true;
        }
        // En un chasis no hay I, O ni Q: si aparecen, es un 1 o un 0 mal leído. Vacío: no tiene la forma de un chasis
        public static string LimpiarChasis(string s)
        {
            var b = new StringBuilder();
            foreach (char c in (s ?? "").ToUpperInvariant()) { char x = c == 'O' || c == 'Q' ? '0' : c == 'I' ? '1' : c; if ((x >= 'A' && x <= 'Z') || (x >= '0' && x <= '9')) b.Append(x); }
            return b.ToString();
        }

        // El auto no dio su chasis y la persona dijo qué es: ahora sí se sabe a qué computadoras preguntarles
        public bool FaltaPreguntar { get { var rv = Ultima; return rv != null && Obd != null && !Obd.EsRegistro && !rv.DeBiblioteca && (FamiliaDelAuto.Length > 0 || rv.Auto.Marca.Length > 0) && rv.FamiliaPreguntada != FamiliaDelAuto; } }
        public Tarea PreguntarAhora()
        {
            return Tarea.Iniciar(delegate(Tarea t)
            {
                ExigirAdaptador();
                var rv = Ultima; if (rv == null) throw new Exception("Primero hacé la revisión.");
                Energia.NoSuspender();
                lock (this)
                {
                    Registrador.Nota("Ahora se sabe qué auto es: se les pregunta a las otras computadoras");
                    Obd.VolverAPreguntar(rv, delegate(string s, int p) { t.Avisar(s, Math.Max(5, (p - 90) * 9)); });
                    if (Escucha != null) { Escucha.Familia = rv.Familia; Escucha.Es(rv); McKayCarScan.Obd.SumarKmDeLaRed(rv, Escucha); }
                    MemoriaKm.Buscar(rv); Evaluador.Evaluar(rv); MemoriaKm.Guardar(rv);
                    AnotarFichas(rv); Registrador.Resumen = ResumenDe(rv, Completa, Escucha, Aprendido); CopiarRegistro();
                    try { UltimoInforme = Historial.Actualizar(rv, UltimoInforme); GuardarLectura(rv); } catch (Exception ex) { NoGuardo(ex); }
                    return rv;
                }
            });
        }

        // Se pasa a otro auto: no queda nada del anterior en memoria (su informe y su lectura ya están en el Historial)
        public void OlvidarAuto() { Ultima = null; UltimoInforme = ""; Bateria = null; Completa = null; OlvidarEscucha(); Biblioteca = null; if (lecturaEnBiblioteca) { Registrador.Limpiar(); lecturaEnBiblioteca = false; } }

        // La biblioteca: al lado de cada informe queda la lectura entera, para volver a verla sin el auto o mandarla
        public EntradaHistorial Biblioteca;      // la que se está volviendo a ver
        bool lecturaEnBiblioteca;
        void GuardarLectura(Revision rv)
        {
            if (rv == null || UltimoInforme.Length == 0 || rv.DeBiblioteca || (rv.EsSimulado && !Historial.IncluirVirtuales)) return;
            try
            {
                string ruta = Path.ChangeExtension(UltimoInforme, ".txt");
                if (Obd != null && Obd.EsRegistro) { if (File.Exists(RutaRegistro)) File.Copy(RutaRegistro, ruta, true); return; }
                if (Registrador.Vacio) return;
                Registrador.Resumen = ResumenDe(rv, Completa, Escucha, Aprendido);
                Registrador.Copiar(ruta); lecturaEnBiblioteca = true; GuardarSola();
            }
            catch { }   // el informe ya quedó; la lectura es un agregado
        }
        string RutaRegistro = "";

        // Deja anotado en el registro de dónde salió cada cosa: si una fuente resulta falsa, se sabe en qué revisiones se usó
        void AnotarFichas(Revision rv)
        {
            var ids = new List<string>();
            foreach (var c in rv.Juntos()) { string id = Fichas.DeCodigo(c.Codigo, Piezas.Familia(c, rv)).Id; if (!ids.Contains(id)) ids.Add(id); }
            foreach (var k in rv.Kms) if (!ids.Contains(k.Ficha)) ids.Add(k.Ficha);
            foreach (var m in rv.Modulos) if (m.Contesto && !ids.Contains(m.Ficha)) ids.Add(m.Ficha);
            if (ids.Count > 0) Registrador.Nota("Fichas usadas: " + string.Join(" | ", ids.ToArray()));
        }

        // Lee los errores del airbag y los suma a la revisión que ya está hecha. Es un botón aparte y solo lee
        public Tarea LeerAirbag()
        {
            return Tarea.Iniciar(delegate(Tarea t)
            {
                ExigirAdaptador();
                var rv = Ultima;
                if (rv == null) throw new Exception("Primero hacé la revisión.");
                lock (this)
                {
                    Obd.EsperarContacto(delegate(string s, int p) { t.Avisar(s, p); t.FaltaContacto = Obd.FaltaContacto; }, delegate { return t.Cancelada; }); t.FaltaContacto = false;
                    if (Obd.ChasisActual.Length == 0 && !rv.VinDudoso) Obd.ChasisActual = rv.Vin;      // se volvió a conectar después de revisar
                    var m = Obd.LeerAirbag(rv.MarcaAuto, delegate(string s, int p) { t.Avisar(s, p); });
                    rv.Airbag = m;
                    if (!Obd.EsRegistro) Registrador.Nota("Airbag: " + m.Estado + " · " + m.Detalle);
                    Evaluador.Evaluar(rv);
                    try { UltimoInforme = Historial.Actualizar(rv, UltimoInforme); GuardarLectura(rv); } catch (Exception ex) { NoGuardo(ex); }
                    if (!Obd.EsRegistro) CopiarRegistro();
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
                ExigirAdaptador();
                lock (this)
                {
                    if (Obd.NoSeGrabo("03") || Obd.NoSeGrabo("07")) throw new Exception("Esta lectura no tiene las fallas: cuando se grabó no se le preguntó al auto.");
                    var l = new List<CodigoLeido>();
                    t.Avisar("Buscando fallas guardadas...", 20);
                    l.AddRange(Obd.LeerCodigos("03", "Guardado"));
                    t.Avisar("Buscando fallas pendientes...", 55);
                    l.AddRange(Obd.LeerCodigos("07", "Pendiente"));
                    t.Avisar("Buscando fallas permanentes...", 85);
                    l.AddRange(Obd.LeerCodigos("0A", "Permanente"));
                    if (Ultima != null) foreach (var c in l) if (!c.Info.Conocido) c.Info = CodigosDb.Buscar(c.Codigo, Ultima.FamiliaDe(c.Modulo == "Caja" ? "caja" : "motor"));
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

        public static int Encontrados;      // cuántos había en total en la última búsqueda, aunque se muestren menos
        // Sin mirar acentos ni mayúsculas: «inyeccion» encuentra «inyección»
        public static List<InfoCodigo> Buscar(string texto, int max)
        {
            var r = new List<InfoCodigo>(); Encontrados = 0;
            if (string.IsNullOrEmpty(texto)) return r;
            string t = Muestrario.Llano(texto.Trim());
            foreach (var i in CodigosDb.Todos)
            {
                if (i.Codigo.StartsWith(t, StringComparison.OrdinalIgnoreCase) || Muestrario.Llano(i.Titulo).IndexOf(t, StringComparison.OrdinalIgnoreCase) >= 0) r.Add(i);
            }
            r.Sort(delegate(InfoCodigo a, InfoCodigo b) { return string.CompareOrdinal(a.Codigo, b.Codigo); });
            Encontrados = r.Count; if (r.Count > max) r.RemoveRange(max, r.Count - max);
            return r;
        }

        // Datos en vivo: lee los PIDs elegidos una y otra vez hasta que se cancele
        public Tarea EnVivoIniciar()
        {
            EmpezarVivo();
            return Tarea.Iniciar(delegate(Tarea t)
            {
                ExigirAdaptador();
                Energia.NoSuspender();
                var resumen = new ResumenVivo(); var reloj = System.Diagnostics.Stopwatch.StartNew();
                try {
                while (!t.Cancelada)
                {
                    var lista = new List<int>(PidsEnVivo);
                    if (lista.Count == 0) { Thread.Sleep(200); continue; }
                    foreach (int pid in lista)
                    {
                        if (t.Cancelada) break;
                        ValorPid v; if (Claude.Espera) Thread.Sleep(40);      // que Claude pueda agarrar su turno
                        lock (this) { v = pid == Vivo.Bateria ? Obd.LeerBateria() : Obd.LeerPidMotor(pid); }
                        AnotarVivo(pid, v); if (v != null) resumen.Sumar(pid, v.Valor);
                    }
                    CopiarCadaTanto();
                }
                }
                finally { resumen.Segundos = reloj.Elapsed.TotalSeconds; GuardarVivo(resumen); }
                return null;
            });
        }

        // Al terminar, lo que se vio queda con la revisión de ese auto: en la lectura, en el informe y en la Memoria
        void GuardarVivo(ResumenVivo v)
        {
            var rv = Ultima; if (!v.Sirve || rv == null || Obd == null || Obd.EsRegistro) return;
            try { rv.EnVivo = v; Registrador.Nota("EN VIVO: " + v.ATexto()); Registrador.Resumen = ResumenDe(rv, Completa, Escucha, Aprendido); CopiarRegistro(); GuardarLectura(rv); } catch (Exception) { }      // es un agregado: los datos ya se vieron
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
                return perdido || n >= 2 || (leyendo && !Claude.ConElAuto && (DateTime.UtcNow - ultimaRespuesta).TotalSeconds > 8);      // si Claude está preguntando, se retoma después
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
                CerrarVigia();
                if (Claude.ConElAuto) { CharlaCeder(); if (System.Threading.Monitor.TryEnter(this, 4000)) System.Threading.Monitor.Exit(this); }      // Claude le estaba preguntando algo: que termine esa y suelte
                bool real = !Obd.EsVirtual;
                if (real && !Obd.EsRegistro && lecturaRuta.Length > 0 && lecturaInicio == Registrador.Inicio && Registrador.HayNuevo) GuardarSola();      // lo último que se le preguntó también queda
                try { Obd.Dispose(); } catch { }
                if (real) CopiarRegistro();
            }
            Obd = null;
            lock (EnVivo) { EnVivo.Clear(); Historia.Clear(); }
        }

        public static PuertoCom[] Puertos() { return PuertoCom.Listar().ToArray(); }
    }
}

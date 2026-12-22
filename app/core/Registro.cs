// MCKAY CARSCAN - Registro: graba toda la conversación con el adaptador, la guarda en un archivo y la puede repetir
// Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE).
//
// El archivo es texto simple. Las líneas que empiezan con # son notas. Las demás son:
//   <segundos desde que empezó>  <signo>  <texto tal cual, con \r \n y \xNN para lo que no se ve>
//   >  lo que mandó la app          <  lo que contestó el adaptador (terminó bien, con el '>')
//   <! contestó pero no terminó     ~  llegó tarde y la app lo descartó

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace McKayCarScan
{
    public class Registrador
    {
        class Linea { public double Seg; public string Signo; public string Texto; }

        public const string Encabezado = "# McKay CarScan - registro del adaptador (formato 1)";
        public const string MarcaConexion = "# === CONEXION ";
        public const string MarcaConectado = "# CONECTADO ";
        const int Maximo = 400000;      // varias horas de datos en vivo
        const int SeGuardaDelInicio = 50000;

        public static string Version = "";
        readonly object traba = new object();
        readonly List<Linea> lineas = new List<Linea>();
        readonly Stopwatch reloj = new Stopwatch();
        int conexiones;
        bool hayNuevo;      // hay algo que todavía no se guardó en un archivo
        bool guardado;

        void Agregar(string signo, string texto)
        {
            lock (traba)
            {
                if (!reloj.IsRunning) reloj.Start();
                lineas.Add(new Linea { Seg = reloj.Elapsed.TotalSeconds, Signo = signo, Texto = texto });
                if (lineas.Count > Maximo) Achicar();
            }
        }

        // Si se hace enorme, se saca un pedazo del medio: el principio (la conexión) y lo último siempre quedan
        void Achicar()
        {
            int hasta = SeGuardaDelInicio + Maximo / 4, sacadas = 0;
            var quedan = new List<Linea>(lineas.Count);
            for (int i = 0; i < lineas.Count; i++)
            {
                var l = lineas[i];
                if (i >= SeGuardaDelInicio && i < hasta && l.Signo != "#") { sacadas++; continue; }
                quedan.Add(l);
                if (i == hasta) quedan.Add(new Linea { Seg = l.Seg, Signo = "#", Texto = "# (se sacaron " + sacadas + " líneas del medio porque la grabación era muy larga)" });
            }
            lineas.Clear();
            lineas.AddRange(quedan);
        }

        public bool Vacio { get { lock (traba) return conexiones == 0; } }

        // Empieza una conexión. Los intentos se acumulan hasta que se guarda el archivo; después se arranca de cero.
        public void EmpezarConexion(string como, bool simulada)
        {
            lock (traba)
            {
                if (guardado && !hayNuevo) { lineas.Clear(); conexiones = 0; reloj.Reset(); }
                conexiones++;
                hayNuevo = true;
                Agregar("#", MarcaConexion + conexiones + " === " + (simulada ? "SIMULADA" : "REAL") + " · " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) + " · " + UnaLinea(como));
            }
        }

        public void Conectado(string detalle) { Agregar("#", MarcaConectado + UnaLinea(detalle)); }
        public void Nota(string texto) { Agregar("#", "# " + UnaLinea(texto)); }
        public void Enviado(string texto)
        {
            lock (traba) { if (texto.Trim() != "ATPC") hayNuevo = true; Agregar(">", texto); }
        }
        public void Recibido(string texto, bool termino) { Agregar(termino ? "<" : "<!", texto); }
        public void Descartado(string texto) { if (!string.IsNullOrEmpty(texto)) Agregar("~", texto); }

        static string UnaLinea(string s) { return (s ?? "").Replace("\r", " ").Replace("\n", " ").Trim(); }

        // Arma el texto, con el número de chasis tapado. ultimas > 0: solo esa cantidad de líneas del final.
        public string Texto(int ultimas)
        {
            List<Linea> copia;
            lock (traba) copia = new List<Linea>(lineas);
            var sb = new StringBuilder();
            int desde = ultimas > 0 ? Math.Max(0, copia.Count - ultimas) : 0;
            string cmd = "";
            int sospecha = 0;   // el pedido del chasis quedó cortado: puede terminar de llegar en los pedidos siguientes
            for (int i = 0; i < copia.Count; i++)
            {
                var l = copia[i];
                if (l.Signo == "#") { if (i >= desde) sb.Append(l.Texto).Append("\r\n"); continue; }
                string t = l.Texto;
                if (l.Signo == ">")
                {
                    cmd = t.Replace(" ", "").Trim().ToUpperInvariant();
                    if (sospecha > 0) sospecha--;
                }
                else
                {
                    bool esChasis = cmd.StartsWith("0902", StringComparison.Ordinal);
                    if (esChasis || sospecha > 0 || Chasis.Aparece(t)) t = Chasis.Tapar(t);
                    if (esChasis && l.Signo == "<!") sospecha = 5;
                }
                if (i < desde) continue;
                sb.Append(l.Seg.ToString("0.000", CultureInfo.InvariantCulture).PadLeft(9)).Append("  ").Append(l.Signo.PadRight(2)).Append("  ").Append(Escapar(t)).Append("\r\n");
            }
            return sb.ToString();
        }

        public void Guardar(string ruta)
        {
            int n;
            lock (traba) { n = lineas.Count; hayNuevo = false; }
            try
            {
                var sb = new StringBuilder();
                sb.Append(Encabezado).Append("\r\n");
                sb.Append("# Versión de la app: ").Append(Version).Append(" · ").Append(Environment.OSVersion.VersionString).Append("\r\n");
                sb.Append("# Guardado: ").Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)).Append("\r\n");
                sb.Append("# Los últimos 7 lugares del número de chasis están tapados con ceros. La patente no se guarda acá.\r\n");
                sb.Append(Texto(0));
                File.WriteAllText(ruta, sb.ToString(), new UTF8Encoding(true));
            }
            catch { lock (traba) hayNuevo = true; throw; }
            lock (traba) guardado = true;
        }

        public static string Escapar(string s)
        {
            var sb = new StringBuilder(s.Length + 16);
            foreach (char c in s)
            {
                if (c == '\r') sb.Append("\\r");
                else if (c == '\n') sb.Append("\\n");
                else if (c == '\\') sb.Append("\\\\");
                else if (c < 32 || c > 126) sb.Append("\\x").Append(((int)c & 255).ToString("X2"));
                else sb.Append(c);
            }
            return sb.ToString();
        }

        public static string Desescapar(string s)
        {
            var sb = new StringBuilder(s.Length);
            for (int i = 0; i < s.Length; i++)
            {
                if (s[i] != '\\' || i + 1 >= s.Length) { sb.Append(s[i]); continue; }
                char c = s[++i];
                int n;
                if (c == 'r') sb.Append('\r');
                else if (c == 'n') sb.Append('\n');
                else if (c == 'x' && i + 2 < s.Length && int.TryParse(s.Substring(i + 1, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out n)) { sb.Append((char)n); i += 2; }
                else sb.Append(c);
            }
            return sb.ToString();
        }
    }

    // Tapa con ceros los últimos 7 lugares del número de chasis dentro de lo que contestó el auto.
    // Los 10 primeros (fabricante, modelo y año) quedan, porque sirven para reconocer el auto.
    // Ante la duda tapa de más: el archivo puede terminar en un lugar público.
    public static class Chasis
    {
        static readonly Regex Tramo = new Regex("[0-9A-Fa-f][0-9A-Fa-f :]*[0-9A-Fa-f]");
        static readonly Regex Suelto = new Regex("(?<![A-Za-z0-9])[A-HJ-NPR-Za-hj-npr-z0-9]{17}(?![A-Za-z0-9])");

        static string Compacto(string s)
        {
            var sb = new StringBuilder();
            foreach (char c in s) if (Uri.IsHexDigit(c)) sb.Append(char.ToUpperInvariant(c));
            return sb.ToString();
        }

        // ¿Hay una respuesta de número de chasis (49 02) aunque se haya pedido otra cosa?
        public static bool Aparece(string texto)
        {
            foreach (var linea in texto.Split('\r', '\n'))
                foreach (Match m in Tramo.Matches(linea))
                {
                    string h = Compacto(SinIndice(m.Value));
                    foreach (int p in new[] { 0, 4, 6, 7, 12 })
                        if (h.Length > p + 4 && string.CompareOrdinal(h, p, "4902", 0, 4) == 0 && (p != 0 || h.Length >= 8)) return true;
                }
            return false;
        }

        static string SinIndice(string s) { int p = s.IndexOf(':'); return p >= 0 ? s.Substring(p + 1) : s; }

        public static string Tapar(string texto)
        {
            bool conRelleno = RellenoViejo.IsMatch(texto);
            var sb = new StringBuilder();
            int ini = 0;
            for (int i = 0; i <= texto.Length; i++)
            {
                if (i < texto.Length && texto[i] != '\r' && texto[i] != '\n') continue;
                sb.Append(TaparLinea(texto.Substring(ini, i - ini), conRelleno));
                if (i < texto.Length) sb.Append(texto[i]);
                ini = i + 1;
            }
            return sb.ToString();
        }

        static string TaparLinea(string linea, bool conRelleno)
        {
            foreach (char c in linea)
                if (c < 32 || c > 126)
                {
                    // Línea con basura en el medio: no se puede saber dónde está cada cosa, se tapa casi todo
                    var r = linea.ToCharArray();
                    int n = linea.IndexOf(':') >= 0 ? 2 : 0;
                    for (int i = 0; i < r.Length; i++) if (Uri.IsHexDigit(r[i]) && ++n > 3) r[i] = '0';
                    return new string(r);
                }
            linea = Suelto.Replace(linea, delegate(Match m)
            {
                foreach (char c in m.Value) if (!Uri.IsHexDigit(c)) return m.Value.Substring(0, 10) + "0000000";
                return m.Value;
            });
            return Tramo.Replace(linea, delegate(Match m) { return TaparTramo(m.Value, conRelleno); });
        }

        static bool EsLetra(int b) { return (b >= 0x30 && b <= 0x39) || (b >= 0x41 && b <= 0x5A) || (b >= 0x61 && b <= 0x7A); }

        static string TaparTramo(string s, bool conRelleno)
        {
            var c = s.ToCharArray();
            var pos = new List<int>();     // dónde está cada cifra
            int dosPuntos = s.IndexOf(':');
            for (int i = dosPuntos + 1; i < c.Length; i++) if (Uri.IsHexDigit(c[i])) pos.Add(i);
            if (dosPuntos >= 0)
            {
                // "2: 35 30 ..." (sin cabecera, con número de renglón)
                int ren;
                if (!int.TryParse(s.Substring(0, dosPuntos).Trim(), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out ren) || ren >= 2) TaparDesde(c, pos, 0, 0);
                return new string(c);
            }
            if (pos.Count < 4) return s;
            string h = Compacto(s);
            string primero = s.TrimStart().Split(' ')[0];
            // Cabecera de 3 cifras (CAN de 11 bits)
            bool can11 = primero.Length == 3 || (h[0] == '7' && h[1] == 'E' && h[2] >= '8') || (primero.Length > 3 && h[0] == '7' && h.Length % 2 == 1);
            int cab = can11 ? 3 : (h.StartsWith("18DA", StringComparison.Ordinal) ? 8 : -1);
            int nb = pos.Count / 2;
            if (cab < 0)
            {
                if (nb >= 5 && Byte(h, 6) == 0x49 && Byte(h, 8) == 0x02) { TaparViejo(c, pos, h, 3, conRelleno); return new string(c); }   // K-line / J1850 con cabecera
                if (nb >= 3 && Byte(h, 0) == 0x49 && Byte(h, 2) == 0x02 && nb <= 7) { TaparViejo(c, pos, h, 0, conRelleno); return new string(c); }
                cab = 0;   // CAN sin cabecera
            }
            int datos = (pos.Count - cab + 1) / 2;
            if (datos >= 1 && datos <= 8)
            {
                int tipo = Uri.FromHex(h[cab]);
                int num = cab + 1 < h.Length ? Uri.FromHex(h[cab + 1]) : 2;
                if (tipo == 2) { if (num != 1) TaparDesde(c, pos, cab + 2, 0); return new string(c); }
                if (cab > 0 && (tipo == 0 || tipo == 3)) return s;
                if (tipo == 1 && Byte(h, cab + 4) == 0x49) return s;
            }
            // Forma desconocida: después de "49 02" se dejan 3 letras; si no aparece, se tapan todas
            int m = h.IndexOf("4902", StringComparison.Ordinal);
            if (m >= 0) TaparDesde(c, pos, m + 4, 3);
            else if (pos.Count % 2 == 1) { for (int i = 5; i < pos.Count; i++) c[pos[i]] = '0'; }
            else TaparDesde(c, pos, cab, 0);
            return new string(c);
        }

        static int Byte(string h, int p)
        {
            return p + 1 < h.Length ? Uri.FromHex(h[p]) * 16 + Uri.FromHex(h[p + 1]) : -1;
        }

        static void TaparDesde(char[] c, List<int> pos, int desde, int dejar)
        {
            for (int i = desde; i < pos.Count; i += 2)
            {
                if (i + 1 >= pos.Count) { c[pos[i]] = '0'; break; }   // quedó cortado por la mitad
                int b = Uri.FromHex(c[pos[i]]) * 16 + Uri.FromHex(c[pos[i + 1]]);
                if (!EsLetra(b)) continue;
                if (dejar > 0) { dejar--; continue; }
                c[pos[i]] = '3'; c[pos[i + 1]] = '0';
            }
        }

        // K-line / J1850: 5 renglones de 4 letras. Lo normal es que el primero traiga 3 vacías adelante, pero no siempre.
        // Se tapa desde la letra 11 del chasis; si no se ve el relleno, se cuenta como si no estuviera (tapa de más).
        static readonly Regex RellenoViejo = new Regex("49 ?02 ?01 ?(00|FF|20) ?(00|FF|20) ?(00|FF|20)", RegexOptions.IgnoreCase);
        static void TaparViejo(char[] c, List<int> pos, string h, int cab, bool conRelleno)
        {
            int ren = Byte(h, cab * 2 + 4);
            bool largoNormal = pos.Count <= (cab + 8) * 2;
            int seDejan = ren >= 1 && ren <= 5 && largoNormal ? Math.Max(0, Math.Min(4, 10 + (conRelleno ? 3 : 0) - (ren - 1) * 4)) : 0;
            if (seDejan == 4) return;
            int desde = (cab + 3 + seDejan) * 2;
            bool completa = cab > 0 && pos.Count == (cab + 8) * 2;
            if (!completa) { TaparDesde(c, pos, desde, 0); return; }
            int fin = pos.Count - 2;
            int antes = 0, despues = 0;
            for (int i = 0; i < fin; i += 2) antes += Byte(h, i);
            bool sana = (antes & 255) == Byte(h, fin);
            TaparDesde(c, pos.GetRange(0, fin), desde, 0);
            // La suma de control se rehace, para que no delate lo tapado y la trama siga siendo válida
            for (int i = 0; i < fin; i += 2) despues += Uri.FromHex(c[pos[i]]) * 16 + Uri.FromHex(c[pos[i + 1]]);
            string x = ((despues + (sana ? 0 : 1)) & 255).ToString("X2");
            c[pos[fin]] = x[0]; c[pos[fin + 1]] = x[1];
        }
    }

    // Se pone delante de cualquier canal y anota todo lo que pasa, sin cambiar nada
    public class CanalRegistrado : ICanal
    {
        readonly ICanal canal;
        readonly Registrador reg;
        public CanalRegistrado(ICanal canal, Registrador reg) { this.canal = canal; this.reg = reg; }
        public string Descripcion { get { return canal.Descripcion; } }
        public bool EsVirtual { get { return canal.EsVirtual; } }
        public bool EsRegistro { get { return canal.EsRegistro; } }
        public bool Termino { get { return canal.Termino; } }

        string Nombre { get { return EsRegistro ? "registro guardado" : Descripcion; } }   // el nombre del archivo puede tener la patente

        public void Abrir()
        {
            try { canal.Abrir(); }
            catch (Exception ex) { reg.Nota("ERROR al abrir " + Nombre + ": " + ex.Message); throw; }
            reg.Nota("Abierto: " + Nombre);
        }
        public void Escribir(string texto)
        {
            reg.Enviado(texto);
            try { canal.Escribir(texto); }
            catch (Exception ex) { reg.Nota("ERROR al mandar: " + ex.Message); throw; }
        }
        public string LeerHastaPrompt(int milisegundos)
        {
            string r;
            try { r = canal.LeerHastaPrompt(milisegundos); }
            catch (Exception ex) { reg.Nota("ERROR al leer: " + ex.Message); throw; }
            reg.Recibido(r, canal.Termino);
            return r;
        }
        public string Vaciar()
        {
            string r = canal.Vaciar();
            reg.Descartado(r);
            return r;
        }
        public void Dispose() { canal.Dispose(); }
    }

    // Un registro guardado, listo para repetirse como si el auto estuviera enchufado
    public class CanalRepetido : ICanal
    {
        class Respuesta { public string Texto = ""; public bool Termino; }

        readonly Dictionary<string, List<Respuesta>> porEstado = new Dictionary<string, List<Respuesta>>();   // "protocolo|pedido"
        readonly Dictionary<string, List<Respuesta>> porPedido = new Dictionary<string, List<Respuesta>>();
        readonly Dictionary<string, int> van = new Dictionary<string, int>();
        readonly string nombre;
        string protocolo = "";
        Respuesta pendiente;

        public string Descripcion { get { return "Registro guardado: " + nombre; } }
        public bool EsVirtual { get { return true; } }
        public bool EsRegistro { get { return true; } }
        public bool Termino { get; private set; }

        public CanalRepetido(string ruta)
        {
            nombre = Path.GetFileNameWithoutExtension(ruta);
            string[] ls = File.ReadAllLines(ruta, Encoding.UTF8);
            if (ls.Length == 0 || !ls[0].StartsWith("# McKay CarScan - registro del adaptador", StringComparison.Ordinal))
                throw new Exception("Ese archivo no es un registro de McKay CarScan.");
            if (!ls[0].Contains("(formato 1)")) throw new Exception("Ese registro es de una versión más nueva de la app. Actualizala para poder abrirlo.");
            Cargar(ElegirConexion(ls));
            if (porPedido.Count == 0) throw new Exception("Ese registro no tiene ninguna conversación con el adaptador para repetir.");
        }

        // Un archivo puede tener varios intentos: se usa el último que conectó (primero los de autos reales) o, si ninguno, el último que habló
        static List<string> ElegirConexion(string[] ls)
        {
            List<string> mejor = null, actual = null;
            int puntosMejor = -1, puntos = 0;
            for (int i = 1; i <= ls.Length; i++)
            {
                bool marca = i < ls.Length && ls[i].StartsWith(Registrador.MarcaConexion, StringComparison.Ordinal);
                if ((marca || i == ls.Length) && actual != null && puntos >= puntosMejor) { mejor = actual; puntosMejor = puntos; }
                if (i == ls.Length) break;
                if (marca) { actual = new List<string>(); puntos = ls[i].Contains("=== REAL") ? 1 : 0; continue; }
                if (actual == null) continue;
                if (ls[i].StartsWith(Registrador.MarcaConectado, StringComparison.Ordinal)) puntos |= 4;
                string signo, texto; double seg;
                if (Partir(ls[i], out seg, out signo, out texto) && signo == ">" && texto.Trim() == "ATZ") puntos |= 2;
                actual.Add(ls[i]);
            }
            return mejor ?? new List<string>();
        }

        static bool Partir(string l, out double seg, out string signo, out string texto)
        {
            signo = ""; texto = ""; seg = 0;
            if (l.Length == 0 || l[0] == '#') return false;
            string s = l.TrimStart();
            int e = s.IndexOf(' ');
            if (e < 0 || !double.TryParse(s.Substring(0, e), NumberStyles.Float, CultureInfo.InvariantCulture, out seg)) return false;
            s = s.Substring(e + 1).TrimStart();
            foreach (var x in new[] { "<!", "<", ">", "~" })
                if (s.StartsWith(x, StringComparison.Ordinal))
                {
                    signo = x;
                    int desde = Math.Min(s.Length, 4);   // el signo ocupa 2 lugares y van 2 espacios
                    texto = Registrador.Desescapar(s.Substring(desde));
                    return true;
                }
            return false;
        }

        static string Limpio(string cmd) { return cmd.Replace(" ", "").Replace("\r", "").Replace("\n", "").ToUpperInvariant(); }

        static void Sumar(Dictionary<string, List<Respuesta>> d, string k, Respuesta r)
        {
            List<Respuesta> l;
            if (!d.TryGetValue(k, out l)) { l = new List<Respuesta>(); d[k] = l; }
            l.Add(r);
        }

        void Cargar(List<string> ls)
        {
            bool empezo = false;   // lo anterior al ATZ es la búsqueda del adaptador
            string prot = "";
            Respuesta r = null;
            foreach (var l in ls)
            {
                string signo, texto; double seg;
                if (!Partir(l, out seg, out signo, out texto)) continue;
                if (signo == ">")
                {
                    string c = Limpio(texto);
                    r = null;
                    if (c == "ATZ") { empezo = true; prot = ""; }
                    if (!empezo) continue;
                    if (c.StartsWith("ATSP", StringComparison.Ordinal)) prot = c;
                    r = new Respuesta();
                    Sumar(porEstado, prot + "|" + c, r);
                    Sumar(porPedido, c, r);
                }
                else if (signo[0] == '<' && r != null) { r.Texto = texto; r.Termino = signo == "<"; r = null; }
            }
        }

        public void Abrir() { }

        public void Escribir(string texto)
        {
            string c = Limpio(texto);
            Thread.Sleep(8);
            if (c == "ATZ") { van.Clear(); protocolo = ""; }   // conexión nueva: se repite desde el principio
            if (c.StartsWith("ATSP", StringComparison.Ordinal)) protocolo = c;
            string k = protocolo + "|" + c;
            List<Respuesta> l;
            if (!porEstado.TryGetValue(k, out l) && !porPedido.TryGetValue(c, out l)) { pendiente = SinGrabar(c); return; }
            int n;
            van.TryGetValue(k, out n);
            van[k] = n + 1;
            if (n >= l.Count)
            {
                // Se acabó lo grabado: los datos en vivo vuelven a empezar y lo demás repite la última respuesta
                bool enVivo = c.Length == 4 && c.StartsWith("01", StringComparison.Ordinal) && c != "0100";
                n = enVivo ? n % l.Count : l.Count - 1;
            }
            pendiente = l[n];
        }

        // Algo que no se preguntó cuando se grabó: no se inventa ningún dato
        static Respuesta SinGrabar(string c)
        {
            string t = c == "ATRV" || c == "ATDPN" || c == "ATDP" || c == "ATI" ? "\r\r" : c.StartsWith("AT", StringComparison.Ordinal) ? "OK\r\r" : c.StartsWith("ST", StringComparison.Ordinal) ? "?\r\r" : "NO DATA\r\r";
            return new Respuesta { Texto = t, Termino = true };
        }

        public string LeerHastaPrompt(int milisegundos)
        {
            var r = pendiente;
            pendiente = null;
            Termino = r != null && r.Termino;
            return r == null ? "" : r.Texto;
        }
        public string Vaciar() { pendiente = null; return ""; }
        public void Dispose() { }
    }
}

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
        const int SeGuardaDelInicio = 3000;   // de cada conexión
        int limite = Maximo;

        public static string Version = "";
        public string Resumen = "";      // lo que la app entendió, para el principio del archivo. Cada renglón empieza con «# |»
        readonly object traba = new object();
        readonly List<Linea> lineas = new List<Linea>();
        readonly Stopwatch reloj = new Stopwatch();
        int conexiones;
        bool hayNuevo;      // hay algo que todavía no se guardó en un archivo
        bool guardado;
        bool hayReal;
        DateTime inicio = DateTime.Now;

        void Agregar(string signo, string texto)
        {
            lock (traba)
            {
                if (!reloj.IsRunning) reloj.Start();
                lineas.Add(new Linea { Seg = reloj.Elapsed.TotalSeconds, Signo = signo, Texto = texto });
                if (lineas.Count > limite) Achicar();
            }
        }

        // Si se hace enorme se sacan datos en vivo viejos (01xx). El principio de cada conexión, las revisiones y lo último siempre quedan.
        void Achicar()
        {
            var quedan = new List<Linea>(lineas.Count);
            int sacadas = 0, desdeConexion = 0;
            bool enVivo = false;
            for (int i = 0; i < lineas.Count; i++)
            {
                var l = lineas[i];
                desdeConexion++;
                if (l.Signo == "#" && l.Texto.StartsWith(MarcaConexion, StringComparison.Ordinal)) desdeConexion = 0;
                if (l.Signo == ">") enVivo = l.Texto.StartsWith("01", StringComparison.Ordinal) && desdeConexion > SeGuardaDelInicio && sacadas < Maximo / 4 && i < lineas.Count - 1000;
                if (enVivo && l.Signo != "#") { sacadas++; continue; }
                quedan.Add(l);
            }
            quedan.Add(new Linea { Seg = 0, Signo = "#", Texto = "# (se sacaron " + sacadas + " líneas viejas de datos en vivo porque la grabación era muy larga)" });
            lineas.Clear();
            lineas.AddRange(quedan);
            limite = Math.Max(Maximo, lineas.Count + Maximo / 10);
        }

        public bool Vacio { get { lock (traba) return conexiones == 0; } }
        public bool HayReal { get { lock (traba) return hayReal; } }     // hay alguna conexión con un adaptador de verdad
        public DateTime Inicio { get { lock (traba) return inicio; } }
        public bool HayNuevo { get { lock (traba) return hayNuevo; } }

        // Empieza una conexión. Los intentos se acumulan hasta que se guarda el archivo; después se arranca de cero.
        public void EmpezarConexion(string como, bool simulada)
        {
            lock (traba)
            {
                if (guardado && !hayNuevo) { chasis.Clear(); lineas.Clear(); conexiones = 0; reloj.Reset(); hayReal = false; }
                if (conexiones == 0) inicio = DateTime.Now;
                if (!simulada) hayReal = true;
                conexiones++;
                Resumen = "";      // era del auto de antes
                hayNuevo = true;
                Agregar("#", MarcaConexion + conexiones + " === " + (simulada ? "SIMULADA" : "REAL") + " · " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) + " · " + UnaLinea(como));
            }
        }

        // El auto de antes ya quedó guardado con su informe: se empieza de cero
        public void Limpiar() { lock (traba) { chasis.Clear(); lineas.Clear(); conexiones = 0; reloj.Reset(); hayReal = false; hayNuevo = false; guardado = false; Resumen = ""; } }

        public void Conectado(string detalle) { Agregar("#", MarcaConectado + UnaLinea(detalle)); }
        public void Nota(string texto) { Agregar("#", "# " + UnaLinea(texto)); }
        public void Enviado(string texto)
        {
            lock (traba) { if (texto.Trim() != "ATPC") hayNuevo = true; Agregar(">", texto); }
        }
        public void Recibido(string texto, bool termino)
        {
            // Al esperar de a pedacitos (Elm.Suelta) no llega nada muchas veces seguidas: con anotarlo una vez alcanza
            if (!termino && texto.Length == 0) lock (traba) { int n = lineas.Count; if (n > 0 && lineas[n - 1].Signo == "<!" && lineas[n - 1].Texto.Length == 0) return; }
            Agregar(termino ? "<" : "<!", texto);
        }
        public void Descartado(string texto) { if (!string.IsNullOrEmpty(texto)) Agregar("~", texto); }

        // Los chasis que se saben de este auto: se tapan aunque vengan en un dato que no es el del chasis
        readonly HashSet<string> chasis = new HashSet<string>();
        public void Conocer(string vin) { if (vin != null && vin.Length == 17 && !vin.EndsWith("0000000", StringComparison.Ordinal)) lock (traba) chasis.Add(vin.ToUpperInvariant()); }

        // Al preguntar de todo, el chasis puede aparecer en cualquier dato (en un Fiat viejo, en el 1A 90). Lo que contestó cada pedido se junta, se tapa y se vuelve a separar igual
        void TaparEnCualquierDato(List<Linea> l)
        {
            string cmd = ""; var junta = new List<int>(); List<string> vins; lock (traba) vins = new List<string>(chasis);
            for (int i = 0; i <= l.Count; i++)
            {
                if (i < l.Count && l[i].Signo[0] == '<') { junta.Add(i); continue; }
                if (junta.Count > 0 && cmd.Length >= 4 && !cmd.StartsWith("AT", StringComparison.Ordinal) && !cmd.StartsWith("ST", StringComparison.Ordinal) && !cmd.StartsWith("0902", StringComparison.Ordinal) && !cmd.StartsWith("22F190", StringComparison.Ordinal))
                {
                    var sb = new StringBuilder(); foreach (int j in junta) sb.Append(l[j].Texto);
                    string antes = sb.ToString(), ya = cmd.StartsWith("090D", StringComparison.Ordinal) ? Chasis.TaparSerie(antes) : Chasis.TaparDatos(antes, vins);
                    if (ya != antes) { int p = 0; foreach (int j in junta) { int n = l[j].Texto.Length; l[j] = new Linea { Seg = l[j].Seg, Signo = l[j].Signo, Texto = ya.Substring(p, n) }; p += n; } }
                }
                junta.Clear();
                if (i < l.Count && l[i].Signo == ">") cmd = l[i].Texto.Replace(" ", "").Trim().ToUpperInvariant();
            }
        }

        // En los Volkswagen viejos todo llega de a un byte (ver VwViejos.cs), y el tablero puede decir el chasis y el número del inmovilizador cuando se presenta.
        // Se sigue la charla como la siguió la app, se juntan las letras y se tapan desde donde empiezan los últimos 7 lugares del chasis. Lo que se confirma de cada letra también, así se puede volver a abrir
        static void TaparDeAUno(List<Linea> l)
        {
            for (int i = 0; i < l.Count; i++)
            {
                if (l[i].Signo != ">" || !l[i].Texto.StartsWith("ATIIA", StringComparison.Ordinal)) continue;
                int largo = 0x0F, pos = 0, mio = 0, bloque = 0, titulo = -1, j = i + 1; var letras = new List<int[]>(); var sb = new StringBuilder(); int ultima = -1;      // renglón que llegó, renglón que lo confirma, bloque
                for (; j < l.Count && titulo != 9; j++)
                {
                    if (l[j].Signo != ">") continue; string c = l[j].Texto.Replace(" ", "").Trim(); if (c.StartsWith("ATIIA", StringComparison.Ordinal) || c == "ATPC") break;
                    if (c.Length < 12 || !c.StartsWith("STPXD:", StringComparison.Ordinal) || c.IndexOf(",R:1,", StringComparison.Ordinal) != 8) continue;
                    if (ultima >= 0) { letras[ultima][1] = j; ultima = -1; }
                    string t = ""; int en = -1; for (int k = j + 1; k < l.Count && l[k].Signo[0] == '<'; k++) { if (en < 0 && l[k].Texto.Trim().Length > 0) en = k; t += l[k].Texto; } t = t.Trim('\r', '\n', ' ', '>'); var b = Elm.Hex(t); if (b == null || b.Length != 1) break; int v = b[0];
                    if (mio > 0) { if (--mio == 0) { largo = v; pos = 0; bloque++; titulo = -1; } continue; }
                    if (pos == 0 && bloque == 0 && v == largo) continue;
                    if (pos == 1) { if (v == largo) { pos = 0; continue; } titulo = v; }
                    if (pos >= 2 && pos < largo - 1 && titulo == 0xF6) { ultima = letras.Count; letras.Add(new[] { en, -1, bloque }); sb.Append((char)(v & 0x7F)); }
                    if (pos == largo - 1) { mio = 4; titulo = titulo == 9 ? 9 : -1; } pos++;
                }
                var m = System.Text.RegularExpressions.Regex.Match(sb.ToString(), "[A-HJ-NPR-Z0-9]{17}"); int desde = m.Success ? m.Index + 10 : letras.FindIndex(delegate(int[] x) { return x[2] >= 4; });      // sin un chasis a la vista, igual se tapa lo que viene después de los cuatro bloques de la pieza
                for (int k = desde; desde >= 0 && k < letras.Count; k++)
                {
                    // Los 7 del chasis, con ceros; lo que venía después, en blanco
                    var x = letras[k]; if (x[0] < 0) continue; bool cero = m.Success && k < m.Index + 17; for (int q = x[0]; q < l.Count && l[q].Signo[0] == '<'; q++) l[q] = new Linea { Seg = l[q].Seg, Signo = l[q].Signo, Texto = q == x[0] ? (cero ? "30 \r\r" : "20 \r\r") : "" };
                    if (x[1] >= 0) { string s = l[x[1]].Texto; int p = s.IndexOf("D:", StringComparison.Ordinal); if (p >= 0) l[x[1]] = new Linea { Seg = l[x[1]].Seg, Signo = ">", Texto = s.Substring(0, p + 2) + (cero ? "CF" : "DF") + s.Substring(p + 4) }; }
                }
                i = j - 1;
            }
        }

        static string UnaLinea(string s) { return (s ?? "").Replace("\r", " ").Replace("\n", " ").Trim(); }

        // Arma el texto, con el número de chasis tapado. ultimas > 0: solo esa cantidad de líneas del final.
        public string Texto(int ultimas)
        {
            List<Linea> copia;
            lock (traba) copia = new List<Linea>(lineas);
            var sb = new StringBuilder();
            int desde = ultimas > 0 ? Math.Max(0, copia.Count - ultimas) : 0;
            if (desde > 200) { copia.RemoveRange(0, desde - 200); desde = 200; }   // unas líneas de más, para saber en qué venía
            TaparEnCualquierDato(copia); TaparDeAUno(copia);
            string cmd = "";
            bool deModulo = false, escucha = false, cortado = false;      // escucha: son mensajes crudos de la red, con otra forma
            int sospecha = 0;   // el chasis no llegó entero: puede terminar de llegar en los pedidos siguientes
            for (int i = 0; i < copia.Count; i++)
            {
                var l = copia[i];
                if (l.Signo == "#") { if (i >= desde) sb.Append(l.Texto).Append("\r\n"); continue; }
                string t = l.Texto;
                if (l.Signo == ">")
                {
                    cmd = t.Replace(" ", "").Trim().ToUpperInvariant();
                    if (cmd.Length > 0) { escucha = Chasis.EsEscucha(cmd); cortado = false; }
                    if (sospecha > 0) sospecha--;
                }
                else if (escucha)
                {
                    // Un renglón partido justo al frenar queda en dos pedazos, y así no se puede ver si trae el chasis: ese no se guarda
                    if (cortado) { int f = t.IndexOf('\r'); t = f < 0 ? "" : t.Substring(f); }
                    cortado = l.Signo == "<!" && t.Length > 0 && !t.EndsWith("\r", StringComparison.Ordinal);
                    if (cortado) t = t.Substring(0, t.LastIndexOf('\r') + 1) + "(cortado)";
                    t = Chasis.TaparRed(t);
                }
                else
                {
                    bool esChasis = cmd.StartsWith("0902", StringComparison.Ordinal);
                    bool aparece = Chasis.Aparece(t), modulo = Chasis.DeModulo(cmd, t);
                    if (modulo) deModulo = true;
                    else if (esChasis || aparece || sospecha == 0) deModulo = false;
                    if (esChasis || aparece || modulo || sospecha > 0)
                    {
                        bool completo;
                        t = deModulo ? Chasis.TaparModulo(t, out completo) : Chasis.Tapar(t, out completo);
                        aparece |= modulo;
                        if ((esChasis || aparece) && (!completo || l.Signo == "<!")) sospecha = 6;
                    }
                }
                if (i < desde) continue;
                sb.Append(l.Seg.ToString("0.000", CultureInfo.InvariantCulture).PadLeft(9)).Append("  ").Append(l.Signo.PadRight(2)).Append("  ").Append(Escapar(t)).Append("\r\n");
            }
            return sb.ToString();
        }

        public void Guardar(string ruta)
        {
            lock (traba) hayNuevo = false;
            try { Copiar(ruta); }
            catch { lock (traba) hayNuevo = true; throw; }
            lock (traba) guardado = true;
        }

        // Escribe el archivo sin darlo por guardado
        public void Copiar(string ruta)
        {
            var sb = new StringBuilder();
            sb.Append(Encabezado).Append("\r\n");
            sb.Append("# Versión de la app: ").Append(Version).Append(" · ").Append(Environment.OSVersion.VersionString).Append("\r\n");
            sb.Append("# Guardado: ").Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)).Append("\r\n");
            sb.Append("# Los últimos 7 lugares del número de chasis están tapados con ceros. La patente no se guarda acá.\r\n");
            sb.Append(Resumen);
            sb.Append(Texto(0));
            File.WriteAllText(ruta, sb.ToString(), new UTF8Encoding(true));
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

    // Tapa los últimos 7 lugares del número de chasis dentro de lo que contestó el auto.
    // Los 10 primeros (fabricante, modelo y año) quedan solo si la respuesta llegó entera, en orden y con una forma conocida.
    // Si algo está cortado, dañado o no se entiende, se tapa todo: el archivo puede terminar en un lugar público.
    public static class Chasis
    {
        static readonly Regex Can11 = new Regex("^ *(7E[89A-F])((?: ?[0-9A-F]{2}){1,8}) *$");
        static readonly Regex Can29 = new Regex("^ *(18 ?DA ?F1 ?[0-9A-F]{2})((?: ?[0-9A-F]{2}){1,8}) *$");
        static readonly Regex Viejo = new Regex("^ *[0-9A-F]{2}(?: ?[0-9A-F]{2}){4,11} *$");
        static readonly Regex Inofensiva = new Regex("^(?:[^0-9]*|ELM327 V[0-9][.][0-9][A-Z]?|0902)$");

        // Por computadora: qué tiene que venir ahora
        class Estado { public int Sigue = -1; public bool Otro; public bool Corrido; public bool Relleno; }

        static string Compacto(string s) { return s.Replace(" ", "").ToUpperInvariant(); }
        static int Byte(string h, int p) { return p + 1 < h.Length ? Uri.FromHex(h[p]) * 16 + Uri.FromHex(h[p + 1]) : -1; }

        // ¿Hay una respuesta de número de chasis (49 02) aunque se haya pedido otra cosa?
        public static bool Aparece(string texto)
        {
            foreach (var linea in texto.Split('\r', '\n'))
            {
                string h = Compacto(linea);
                if (h.IndexOf("4902", StringComparison.Ordinal) < 0) continue;
                bool can = h.StartsWith("7E", StringComparison.Ordinal);
                if (En(h, 7) && can && h[3] == '1') return true;
                if (En(h, 12) && h.StartsWith("18DA", StringComparison.Ordinal) && h[8] == '1') return true;
                if (En(h, 6) && !can) return true;
                if (En(h, 4) && h[0] == '1') return true;
                if (En(h, 0) && h.Length > 6) return true;
                if (h.StartsWith("0:4902", StringComparison.Ordinal)) return true;
            }
            return false;
        }
        static bool En(string h, int p) { return h.Length >= p + 4 && string.CompareOrdinal(h, p, "4902", 0, 4) == 0; }

        public static string Tapar(string texto) { bool c; return Tapar(texto, out c); }

        // Lo que se oye en la red: ahí el chasis puede ir en pedazos, como letras, adentro de un mensaje cualquiera (en Peugeot, el 4B2).
        // Donde haya cuatro números escritos como letras, uno al lado del otro, se tapan. Si son ocho lugares, el primero es el año y queda.
        public static bool EsEscucha(string cmd) { return cmd == "STM" || cmd == "STMA" || cmd == "ATMA"; }
        public static string TaparRed(string texto)
        {
            var ls = texto.Split('\r');
            for (int i = 0; i < ls.Length; i++)
            {
                var c = ls[i].ToCharArray(); var pos = new List<int>(); bool otra = false;
                for (int k = 0; k < c.Length; k++) if (Uri.IsHexDigit(c[k])) pos.Add(k); else if (c[k] != ' ') otra = true;
                int cab = pos.Count % 2 == 1 ? 3 : 8;      // número corto (3 cifras) o largo (8)
                if (otra || pos.Count <= cab) continue;
                for (int k = cab; k + 1 < pos.Count; )
                {
                    int n = 0, cifras = 0;
                    while (k + n * 2 + 1 < pos.Count) { int b = Uri.FromHex(c[pos[k + n * 2]]) * 16 + Uri.FromHex(c[pos[k + n * 2 + 1]]); bool cifra = b >= 0x30 && b <= 0x39; if (!cifra && !(b >= 0x41 && b <= 0x5A)) break; if (cifra) cifras++; n++; }
                    if (cifras >= 4) for (int j = n == 8 ? 1 : 0; j < n; j++) { c[pos[k + j * 2]] = '3'; c[pos[k + j * 2 + 1]] = '0'; }
                    k += Math.Max(1, n) * 2;
                }
                ls[i] = new string(c);
            }
            return string.Join("\r", ls);
        }

        // Un chasis en el medio de cualquier respuesta. Se arma lo que dijo cada computadora, se busca y se tapan los últimos 7 lugares donde estén. El texto queda del mismo largo
        static readonly Regex EnRed = new Regex("^ *([0-9A-F]{3}|1[0-9A-F] ?[0-9A-F]{2} ?[0-9A-F]{2} ?[0-9A-F]{2})((?: ?[0-9A-F]{2}){1,8}) *$");
        static readonly Regex SoloBytes = new Regex("^ *[0-9A-F]{2}(?: ?[0-9A-F]{2})+ *$");
        class Hilo { public readonly List<byte> D = new List<byte>(); public readonly List<int[]> Donde = new List<int[]>(); }
        public static string TaparDatos(string texto, List<string> vins) { return TaparCon(texto, delegate(byte[] d) { return Lugares(d, vins); }); }
        // El número de serie del motor (09 0D) está en la cédula, igual que el chasis: quedan las primeras cuatro letras y nada más
        public static string TaparSerie(string texto) { return TaparCon(texto, delegate(byte[] d) { var r = new List<int>(); int n = 0; for (int i = 3; i < d.Length; i++) if (Alfanumerico(d[i]) && ++n > 4) r.Add(i); return r; }); }
        static string TaparCon(string texto, Func<byte[], List<int>> cuales)
        {
            var ls = texto.Split('\r'); var c = new char[ls.Length][]; var hilos = new List<Hilo>(); var de = new Dictionary<string, Hilo>(); var viejos = new List<int>();
            for (int i = 0; i < ls.Length; i++)
            {
                c[i] = ls[i].ToCharArray(); string may = ls[i].ToUpperInvariant(); var m = EnRed.Match(may);
                if (!m.Success && !SoloBytes.IsMatch(may)) continue;
                var pos = new List<int>(); for (int k = m.Success ? m.Groups[2].Index : 0; k < may.Length; k++) if (Uri.IsHexDigit(may[k])) pos.Add(k);
                var b = new byte[pos.Count / 2]; for (int k = 0; k < b.Length; k++) b[k] = (byte)(Uri.FromHex(may[pos[k * 2]]) * 16 + Uri.FromHex(may[pos[k * 2 + 1]]));
                int desde = 0; Hilo h;
                if (m.Success)
                {
                    if (b.Length > 2 && b[0] == 0xF1 && b[1] >> 4 <= 2) desde = 1;      // el primer byte dice para quién es
                    string ecu = Compacto(m.Groups[1].Value); int tipo = b[desde] >> 4;
                    if (tipo == 2 && de.TryGetValue(ecu, out h)) desde++;
                    else { h = new Hilo(); de[ecu] = h; hilos.Add(h); desde += tipo == 1 ? 2 : 1; }
                }
                else { h = new Hilo(); hilos.Add(h); viejos.Add(i); }
                for (int k = desde; k < b.Length; k++) { h.D.Add(b[k]); h.Donde.Add(new[] { i, pos[k * 2], pos[k * 2 + 1] }); }
            }
            bool algo = false;
            foreach (var h in hilos) foreach (int k in cuales(h.D.ToArray())) { var p = h.Donde[k]; c[p[0]][p[1]] = '3'; c[p[0]][p[2]] = '0'; algo = true; }
            if (!algo) return texto;
            for (int i = 0; i < ls.Length; i++)
            {
                string antes = ls[i]; ls[i] = new string(c[i]);
                if (ls[i] != antes && viejos.Contains(i)) ls[i] = ConSuma(antes, ls[i]);
            }
            return string.Join("\r", ls);
        }
        // En la línea vieja el último número es la suma de los demás: si cerraba, tiene que seguir cerrando
        static string ConSuma(string antes, string ya)
        {
            string a = Compacto(antes), b = Compacto(ya); int sa = 0, sb = 0; for (int k = 0; k + 3 < a.Length; k += 2) { sa += Byte(a, k); sb += Byte(b, k); }
            if ((sa & 255) != Byte(a, a.Length - 2)) return ya;
            var c = ya.ToCharArray(); string s = (sb & 255).ToString("X2"); int q = 1; for (int k = c.Length - 1; k >= 0 && q >= 0; k--) if (Uri.IsHexDigit(c[k])) c[k] = s[q--];
            return new string(c);
        }
        // Qué lugares hay que tapar: los últimos 7 de algo con forma de chasis, y cualquier pedazo del final de uno conocido
        public static List<int> Lugares(byte[] d, List<string> vins)
        {
            var r = new List<int>();
            for (int i = 0; i + 17 <= d.Length; i++)
            {
                int letras = 0; bool ok = true;
                for (int k = 0; k < 17 && ok; k++) { byte x = d[i + k]; bool cifra = x >= '0' && x <= '9', letra = x >= 'A' && x <= 'Z' && x != 'I' && x != 'O' && x != 'Q'; if (letra) letras++; ok = cifra || (letra && k < 13); }
                if (!ok || letras < 2) continue;
                string v = Encoding.ASCII.GetString(d, i, 17); bool sola = (i == 0 || !Alfanumerico(d[i - 1])) && (i + 17 == d.Length || !Alfanumerico(d[i + 17]));
                if (sola || Vin.Fabricante(v).Length > 0) for (int k = 10; k < 17; k++) if (!r.Contains(i + k)) r.Add(i + k);
            }
            foreach (var v in vins)
                for (int i = 0; i + 5 <= d.Length; i++)
                    for (int s = 10; s + 5 <= 17; s++)
                    {
                        int n = 0; while (s + n < 17 && i + n < d.Length && d[i + n] == v[s + n]) n++;
                        if (n >= 5) for (int k = 0; k < n; k++) if (!r.Contains(i + k)) r.Add(i + k);
                    }
            return r;
        }
        static bool Alfanumerico(byte b) { return (b >= '0' && b <= '9') || (b >= 'A' && b <= 'Z') || (b >= 'a' && b <= 'z'); }
        public static byte[] TaparBytes(byte[] d, List<string> vins) { var r = (byte[])d.Clone(); foreach (int i in Lugares(d, vins)) r[i] = 0x30; return r; }

        // Las demás computadoras dan el chasis con otro pedido (22 F1 90) y desde cualquier dirección.
        static readonly Regex CanCualquiera = new Regex("^ *([0-9A-F]{3}|18 ?DA ?F1 ?[0-9A-F]{2})((?: ?[0-9A-F]{2}){1,8}) *$");
        public static bool DeModulo(string cmd, string texto) { return cmd.StartsWith("22F190", StringComparison.Ordinal) || Compacto(texto).IndexOf("62F190", StringComparison.Ordinal) >= 0; }

        static bool Relleno(string d) { for (int i = 2; i + 1 < d.Length; i += 2) { int b = Byte(d, i); if (b != 0 && b != 0xFF && b != 0xAA && b != 0x55 && b != 0x20) return false; } return true; }
        static readonly int[] DePsa = { 0x80, 0xFE, 0xCF, 0xA0, 0x87 };
        // Queda lo mismo que en el otro caso: los 10 primeros lugares, y solo si llegó entero y en orden. Lo demás se tapa.
        public static string TaparModulo(string texto, out bool completo)
        {
            string bmw = TaparExtendido(texto, out completo); if (bmw != null) return bmw;
            var va = new Dictionary<string, int>();      // por computadora: 1 = sigue el segundo pedazo, 2 = el tercero, -1 = se perdió el orden
            var otros = new Dictionary<string, int[]>();
            bool raro = false; int enteros = 0;
            var ls = texto.Split('\r');
            for (int i = 0; i < ls.Length; i++)
            {
                string may = ls[i].ToUpperInvariant();
                if (Inofensiva.IsMatch(may.Trim()) || may.Trim() == "22F190") continue;
                var m = CanCualquiera.Match(may);
                string d = m.Success ? Compacto(m.Groups[2].Value) : "";
                int nb = d.Length / 2, desde = m.Success ? m.Groups[2].Index : 0;
                string ecu = m.Success ? Compacto(m.Groups[1].Value) : "";
                int sigue; va.TryGetValue(ecu, out sigue);
                if (nb >= 2 && d[0] == '0' && Byte(d, 0) >= 1 && Byte(d, 0) <= 7 && Byte(d, 0) < nb && (Byte(d, 2) == 0x7F || (Byte(d, 2) >= 0x41 && Byte(d, 2) <= 0x4A) || Byte(d, 2) == 0x59 || Byte(d, 2) == 0x61 || Byte(d, 2) == 0x57 || Byte(d, 2) == 0xC1 || Byte(d, 2) == 0xC2)) continue;   // corto: no puede traer un chasis
                // La lista de errores (59 02) también es larga: si el largo cierra, se deja, y también lo que le sigue en orden
                int largo = nb == 8 && d[0] == '1' ? (Byte(d, 0) & 15) * 256 + Byte(d, 2) : 0;
                if (largo > 7 && !raro && sigue == 0 && Byte(d, 4) == 0x59 && Byte(d, 6) == 0x02 && (largo - 3) % 4 == 0) { otros[ecu] = new[] { 1, largo - 6 }; continue; }
                // Los Peugeot y Citroën de antes: los errores (57) y los datos que no traen el chasis (61: pieza, programa, última programación, momento de un error)
                if (largo > 7 && !raro && sigue == 0 && (Byte(d, 4) == 0x57 ? (largo - 2) % 3 == 0 : Byte(d, 4) == 0x61 && Array.IndexOf(DePsa, Byte(d, 6)) >= 0)) { otros[ecu] = new[] { 1, largo - 6 }; continue; }
                int[] o;
                if (nb >= 2 && !raro && d[0] == '2' && otros.TryGetValue(ecu, out o) && o[1] > 0 && (Byte(d, 0) & 15) == (o[0] & 15)) { o[0]++; o[1] -= 7; continue; }
                // En Ford viene con ceros de relleno: 27 lugares en vez de 20. El chasis son los primeros 17; del relleno no se ve nada raro porque también se controla
                int l9 = nb == 8 && d[0] == '1' && d.IndexOf("62F190", StringComparison.Ordinal) == 4 ? (Byte(d, 0) & 15) * 256 + Byte(d, 2) : 0;
                if (!raro && sigue == 0 && l9 >= 20 && l9 <= 32) { va[ecu] = 1; continue; }
                if (nb == 8 && !raro && sigue == 1 && Byte(d, 0) == 0x21) { va[ecu] = 2; continue; }
                if (nb == 8 && !raro && sigue == 2 && Byte(d, 0) == 0x22) { va[ecu] = 3; enteros++; ls[i] = TaparHex(ls[i], desde, 1); continue; }
                if (!raro && sigue == 3 && nb >= 2 && (Byte(d, 0) == 0x23 || Byte(d, 0) == 0x24) && Relleno(d)) continue;      // solo relleno
                raro = true;
                var c = ls[i].ToCharArray();
                int n = 0, quedan = m.Success ? ecu.Length : 0;
                for (int k = 0; k < c.Length; k++) if (Uri.IsHexDigit(c[k]) && ++n > quedan) c[k] = '0';
                ls[i] = new string(c);
            }
            completo = enteros > 0 && !raro;
            foreach (var x in va.Values) if (x != 3) completo = false;
            if (!completo && !raro && va.Count > 0)
            {
                // Se cortó antes de terminar: lo que ya se había dejado a la vista también se tapa
                for (int i = 0; i < ls.Length; i++) { string s = Compacto(ls[i]); if (s.IndexOf("62F190", StringComparison.Ordinal) >= 0 || CanCualquiera.IsMatch(ls[i].ToUpperInvariant())) { var c = ls[i].ToCharArray(); int n = 0, quedan = s.StartsWith("18DA", StringComparison.Ordinal) ? 8 : 3; for (int k = 0; k < c.Length; k++) if (Uri.IsHexDigit(c[k]) && ++n > quedan) c[k] = '0'; ls[i] = new string(c); } }
            }
            return string.Join("\r", ls);
        }

        // En BMW, y en la red de 50 de los Fiat, cada pedazo empieza con F1. Si los mensajes llegaron enteros, se tapa el chasis o se dejan como están. null: no es de esos, o falta algo y hay que tapar todo
        static readonly Regex DeBmw = new Regex("^ *((?:6[0-9A-F]|7[CD])[0-9A-F]) F1((?: [0-9A-F]{2}){1,7}) *$");
        static string TaparExtendido(string texto, out bool completo)
        {
            completo = false; var arma = new Dictionary<string, List<byte>>(); var largo = new Dictionary<string, int>(); bool hay = false;
            foreach (var l in texto.ToUpperInvariant().Split('\r'))
            {
                if (l.Trim().Length == 0 || Inofensiva.IsMatch(l.Trim())) continue;
                var m = DeBmw.Match(l); if (!m.Success) return null;
                string ecu = m.Groups[1].Value; byte[] d = Elm.Hex(m.Groups[2].Value); int tipo = d[0] >> 4; hay = true; List<byte> x;
                if (tipo == 0) { if (d[0] == 0 || d[0] > d.Length - 1 || arma.ContainsKey(ecu)) return null; arma[ecu] = new List<byte>(Elm.Sub(d, 1, d[0])); largo[ecu] = d[0]; }
                else if (tipo == 1 && d.Length == 7 && !arma.ContainsKey(ecu)) { largo[ecu] = (d[0] & 15) * 256 + d[1]; arma[ecu] = new List<byte>(Elm.Sub(d, 2, 5)); }
                else if (tipo == 2 && arma.TryGetValue(ecu, out x) && x.Count < largo[ecu] && (d[0] & 15) == ((x.Count - 5) / 6 + 1 & 15)) x.AddRange(Elm.Sub(d, 1, d.Length - 1));
                else return null;
            }
            if (!hay) return null;
            foreach (var x in arma) if (x.Value.Count < largo[x.Key]) return null;
            string ya = TaparDatos(texto, new List<string>()); completo = ya != texto;
            if (!completo) foreach (var x in arma.Values) if (x.Count > 3 && x[0] == 0x62 && x[1] == 0xF1 && x[2] == 0x90) return null;      // dijo el chasis y no tiene la forma de siempre
            return ya;
        }

        // completo: llegó al menos un número de chasis entero y no quedó ninguno por la mitad
        public static string Tapar(string texto, out bool completo)
        {
            var estados = new Dictionary<string, Estado>();
            int enteros = 0;
            bool raro = false;
            var sb = new StringBuilder();
            int ini = 0;
            for (int i = 0; i <= texto.Length; i++)
            {
                if (i < texto.Length && texto[i] != '\r' && texto[i] != '\n') continue;
                sb.Append(TaparLinea(texto.Substring(ini, i - ini), estados, ref enteros, ref raro));
                if (i < texto.Length) sb.Append(texto[i]);
                ini = i + 1;
            }
            completo = enteros > 0 && !raro;
            foreach (var e in estados.Values) if (!e.Otro && e.Sigue > 0) completo = false;
            return sb.ToString();
        }

        static string TaparLinea(string linea, Dictionary<string, Estado> estados, ref int enteros, ref bool raro)
        {
            string may = linea.ToUpperInvariant();
            if (Inofensiva.IsMatch(may.Trim())) return linea;
            var m = Can11.Match(may);
            if (!m.Success) m = Can29.Match(may);
            if (m.Success)
            {
                string r = TaparCan(linea, m, estados, ref enteros, raro);
                if (r != null) return r;
            }
            else if (Viejo.IsMatch(may) && !DeCan(may))
            {
                string r = TaparViejo(linea, Compacto(may), estados, ref enteros, raro);
                if (r != null) return r;
            }
            // No se entiende: a lo sumo queda el principio de la cabecera (para ver de quién era) y se tapa el resto
            raro = true;
            int quedan = DeCan(may) ? 3 : 0;
            var c = linea.ToCharArray();
            int n = 0;
            for (int i = 0; i < c.Length; i++) if (Uri.IsHexDigit(c[i]) && ++n > quedan) c[i] = '0';
            return new string(c);
        }

        static bool DeCan(string may) { string h = Compacto(may); return h.StartsWith("7E", StringComparison.Ordinal) || h.StartsWith("18D", StringComparison.Ordinal); }

        static Estado De(Dictionary<string, Estado> d, string ecu)
        {
            Estado e;
            if (!d.TryGetValue(ecu, out e)) { e = new Estado(); d[ecu] = e; }
            return e;
        }

        static bool EsServicio(int s) { return (s >= 0x41 && s <= 0x4A) || s == 0x7F; }

        // Un mensaje largo que seguro NO es el chasis: el servicio y el largo tienen que cerrar entre sí
        static bool OtroMensaje(int serv, int pid, int largo)
        {
            if (serv == 0x43 || serv == 0x47 || serv == 0x4A) return largo == 2 + 2 * pid;
            if (serv == 0x46) return (largo - 1) % 9 == 0;
            if (serv != 0x49) return false;
            if (pid == 0x04) return (largo - 3) % 16 == 0;
            if (pid == 0x06) return (largo - 3) % 4 == 0;
            return pid == 0x0A && largo == 23;
        }

        static string TaparCan(string linea, Match m, Dictionary<string, Estado> estados, ref int enteros, bool raro)
        {
            string d = Compacto(m.Groups[2].Value);
            int desde = m.Groups[2].Index, nb = d.Length / 2, tipo = Uri.FromHex(d[0]), num = Uri.FromHex(d[1]);
            var e = De(estados, Compacto(m.Groups[1].Value));
            if (tipo == 0)
            {
                // Mensaje corto: se deja solo si el largo cierra y lo que sobra es relleno parejo
                if (num < 1 || num > 7 || num + 1 > nb || !EsServicio(Byte(d, 2))) return null;
                for (int i = num + 1; i < nb; i++)
                {
                    int x = Byte(d, i * 2);
                    if (x != Byte(d, (num + 1) * 2) || (x != 0 && x != 0x55 && x != 0xAA && x != 0xCC && x != 0xFF)) return null;
                }
                return linea;
            }
            if (tipo == 1 && nb == 8)
            {
                int largo = num * 256 + Byte(d, 2), serv = Byte(d, 4), pid = Byte(d, 6);
                e.Otro = e.Sigue == -1 && OtroMensaje(serv, pid, largo);
                bool chasis = !e.Otro && e.Sigue == -1 && serv == 0x49 && pid == 0x02;
                e.Corrido = Byte(d, 8) != 0x01;      // sin el "01" adelante, el chasis viene un lugar corrido
                e.Sigue = e.Otro || chasis ? 1 : -2;
                return e.Sigue == 1 ? linea : null;
            }
            if (tipo != 2) return null;
            if (raro) { e.Otro = false; e.Sigue = -2; }   // algo de esta respuesta llegó dañado: no se confía en el orden
            if (e.Otro) return linea;
            if (e.Sigue == 1 && num == 1 && nb == 8) { e.Sigue = 2; return e.Corrido ? TaparHex(linea, desde, 7) : linea; }
            if (e.Sigue == 2 && num == 2 && nb == 8) { e.Sigue = 0; enteros++; }
            else e.Sigue = -2;
            return TaparHex(linea, desde, 1);
        }

        // Tapa todo menos el relleno, desde el byte "salto" de la parte que empieza en "desde"
        static string TaparHex(string linea, int desde, int salto)
        {
            var c = linea.ToCharArray();
            var pos = new List<int>();
            for (int i = desde; i < c.Length; i++) if (Uri.IsHexDigit(c[i])) pos.Add(i);
            for (int i = salto * 2; i + 1 < pos.Count; i += 2)
            {
                int b = Uri.FromHex(c[pos[i]]) * 16 + Uri.FromHex(c[pos[i + 1]]);
                if (b != 0 && b != 0xAA && b != 0xCC && b != 0xFF) { c[pos[i]] = '3'; c[pos[i + 1]] = '0'; }
            }
            return new string(c);
        }

        // K-line / J1850: cabecera de 3 + 49 02 + número de renglón + 4 letras + suma de control.
        // Lo normal es que el primer renglón traiga 3 vacías adelante, pero no siempre.
        static string TaparViejo(string linea, string h, Dictionary<string, Estado> estados, ref int enteros, bool raro)
        {
            int nb = h.Length / 2, suma = 0;
            for (int i = 0; i < nb - 1; i++) suma += Byte(h, i * 2);
            if ((suma & 255) != Byte(h, h.Length - 2)) return null;
            if (!EsServicio(Byte(h, 6))) return null;
            if (Byte(h, 6) != 0x49 || Byte(h, 8) != 0x02) return raro || estados.Count > 0 ? null : linea;
            var e = De(estados, "K" + h.Substring(4, 2));
            if (raro) e.Sigue = -2;
            int ren = Byte(h, 10);
            if (nb != 11) { e.Sigue = -2; return null; }
            if (ren == 1 && e.Sigue == -1)
            {
                e.Relleno = true;
                for (int i = 6; i <= 8; i++) { int x = Byte(h, i * 2); if (x != 0 && x != 0xFF && x != 0x20) e.Relleno = false; }
                e.Sigue = 1;
            }
            int dejar = 0;
            if (e.Sigue == ren && ren >= 1 && ren <= 5)
            {
                dejar = Math.Max(0, Math.Min(4, 10 + (e.Relleno ? 3 : 0) - (ren - 1) * 4));
                e.Sigue = ren == 5 ? 0 : ren + 1;
                if (ren == 5) enteros++;
            }
            else e.Sigue = -2;
            if (dejar == 4) return linea;
            // Se tapa y se rehace la suma de control, para que no delate lo tapado y el renglón siga siendo válido
            int fin = linea.TrimEnd().Length - 2;
            string t = TaparHex(linea.Substring(0, fin), 0, 6 + dejar);
            string hh = Compacto(t);
            int nueva = 0;
            for (int i = 0; i < nb - 1; i++) nueva += Byte(hh, i * 2);
            return t + (nueva & 255).ToString("X2") + linea.Substring(fin + 2);
        }
    }

    // Se pone delante de cualquier canal y anota todo lo que pasa, sin cambiar nada
    public class CanalRegistrado : ICanal
    {
        readonly ICanal canal;
        readonly Registrador reg;
        public CanalRegistrado(ICanal canal, Registrador reg) { this.canal = canal; this.reg = reg; }
        public ICanal Dentro { get { return canal; } }
        public bool Callado;      // no anotar: mientras se mira la tensión esperando un arranque serían miles de renglones iguales (ver AlArrancar.cs)
        public string Descripcion { get { return canal.Descripcion; } }
        public bool EsVirtual { get { return canal.EsVirtual; } }
        public bool EsRegistro { get { return canal.EsRegistro; } }
        public bool Termino { get { return canal.Termino; } }
        public bool EsSimulado { get { return canal.EsSimulado; } }

        string Nombre { get { return Descripcion; } }

        public void Abrir()
        {
            try { canal.Abrir(); }
            catch (Exception ex) { reg.Nota("ERROR al abrir " + Nombre + ": " + ex.Message); throw; }
            reg.Nota("Abierto: " + Nombre);
        }
        public void Escribir(string texto)
        {
            if (!Callado) reg.Enviado(texto);
            try { canal.Escribir(texto); }
            catch (Exception ex) { reg.Nota("ERROR al mandar: " + ex.Message); throw; }
        }
        public string LeerHastaPrompt(int milisegundos)
        {
            string r;
            try { r = canal.LeerHastaPrompt(milisegundos); }
            catch (Exception ex) { reg.Nota("ERROR al leer: " + ex.Message); throw; }
            if (!Callado) reg.Recibido(r, canal.Termino);
            return r;
        }
        public string Vaciar()
        {
            string r = canal.Vaciar();
            if (!Callado) reg.Descartado(r);
            return r;
        }
        public void Dispose() { canal.Dispose(); }
    }

    // Una lectura guardada, lista para repetirse como si el auto estuviera enchufado
    public class CanalRepetido : ICanal
    {
        class Respuesta { public string Texto = ""; public bool Termino; }

        readonly Dictionary<string, List<Respuesta>> porEstado = new Dictionary<string, List<Respuesta>>();   // "protocolo|pedido"
        readonly Dictionary<string, List<Respuesta>> porPedido = new Dictionary<string, List<Respuesta>>();
        readonly Dictionary<string, int> van = new Dictionary<string, int>();
        readonly string nombre;
        string protocolo = "";
        Respuesta pendiente;

        public string Descripcion { get { return (EsCopia ? "Auto virtual: " : "Lectura guardada: ") + nombre; } }
        public bool EsVirtual { get { return true; } }
        public bool EsRegistro { get { return true; } }
        public bool Termino { get; private set; }
        public bool EsSimulado { get; private set; }

        // ¿Se le preguntó esto al auto cuando se grabó? Si no, que no conteste no quiere decir que esté bien
        public bool SeGrabo(string pedido) { return porPedido.ContainsKey(pedido); }
        // Lo mismo, a la computadora con la que se está hablando ahora
        public bool Tiene(string pedido) { return porPedido.ContainsKey(Clave(pedido, cabecera, oido)); }
        public bool Completo { get; private set; }         // llega hasta el final de la revisión
        public bool FaltoDeModulo { get; private set; }    // se pidió algo de otra computadora que al grabar no se había preguntado
        public bool TieneModulos { get; private set; }     // se les preguntó también a las otras computadoras
        public bool TieneEscucha { get; private set; }     // se escuchó la red
        public bool HayOtroIdioma { get; private set; }    // la persona pidió probar otro idioma (ver Idiomas.cs)
        public string EnVivo = "", Dijo = "";              // el resumen de «Datos en vivo» (ver EnVivo.cs) · lo que la persona contestó del auto, charlando con Claude
        public string Minuto = "";                         // lo que se grabó del motor quieto y regulando (ver Minuto.cs)
        public DateTime Dia = DateTime.MinValue;           // cuándo se guardó. MinValue: no lo dice
        public string Llegada = "", Arranque = "";         // el agua y el aire al enchufarlo, y lo que se grabó al arrancar (ver AlArrancar.cs)
        public bool TieneEscuchaEntera { get; private set; }     // y entera, no solo los mensajes de los km

        // El mismo pedido vale distinto según a qué computadora se le esté hablando
        static string A(string c, string cabecera) { return cabecera.Length == 0 || c.StartsWith("AT", StringComparison.Ordinal) ? c : cabecera + ">" + c; }
        static string Cabecera(string c, string actual)
        {
            if (c == "ATZ" || c == "ATD" || c == "ATWS") return "";
            if (c.StartsWith("ATCEA", StringComparison.Ordinal)) { string a = actual.Split(':')[0]; return a.Length > 0 && c.Length > 5 ? a + ":" + c.Substring(5) : a; }      // detrás del mismo número hay varias (BMW, Fiat, Toyota)
            if (!c.StartsWith("ATSH", StringComparison.Ordinal)) return actual;
            string h = c.Substring(4);
            return h == "7DF" || h == "DB33F1" ? "" : h;
        }
        string cabecera = "";
        // Al escuchar, lo que se oye depende de la línea elegida y del filtro puesto
        static string Oido(string c, string actual)
        {
            if (c == "ATZ" || c == "ATD" || c == "ATWS" || c.StartsWith("ATSP", StringComparison.Ordinal)) return "";
            if (c.StartsWith("STP3", StringComparison.Ordinal) || c.StartsWith("STP5", StringComparison.Ordinal) || c.StartsWith("ATTP", StringComparison.Ordinal)) return c + "/";
            if (c.StartsWith("STPBR", StringComparison.Ordinal)) return actual.Split('/')[0] + "," + c + "/";
            if (c == "STFAC" || c == "ATAR") return actual.Split('/')[0] + "/";
            if (c.StartsWith("ATCFC", StringComparison.Ordinal)) return actual;
            if (c.StartsWith("ATCF", StringComparison.Ordinal)) return actual.Split('/')[0] + "/" + c;
            return c.StartsWith("STFPA", StringComparison.Ordinal) || c.StartsWith("ATCM", StringComparison.Ordinal) ? actual + c : actual;
        }
        static string Clave(string c, string cab, string oido) { return Chasis.EsEscucha(c) ? oido + "~" + c : A(c, cab); }
        string oido = "";

        // Lo que se pidió y no está en la grabación, en orden: de eso no se sabe qué habría contestado el auto
        public readonly List<string> SinEvidencia = new List<string>();
        public bool EsCopia { get; private set; }          // es un auto virtual: la copia de uno que se copió entero, y no una lectura suelta
        public string Copia { get; private set; }
        public bool FaltoRecien { get; private set; }      // lo último que se pidió no estaba
        // Una copia puede tener más de una lectura (si se cortó y se siguió). Manda la más nueva con la revisión entera; de las otras sale solo lo que esa no preguntó
        static string Principal(string ruta, List<string> otras)
        {
            if (!Directory.Exists(ruta)) return ruta; var l = new List<string>(Directory.GetFiles(ruta, "lectura*.txt")); if (l.Count == 0) throw new Exception("Esa copia no tiene ninguna lectura.");
            l.Sort(delegate(string a, string b) { return a.Length != b.Length ? b.Length.CompareTo(a.Length) : string.CompareOrdinal(b, a); });
            string cual = l.Find(delegate(string f) { return File.ReadAllText(f, Encoding.UTF8).Contains("\n# Revisión terminada"); }) ?? l[0]; l.Remove(cual); otras.AddRange(l); return cual;
        }
        public CanalRepetido(string ruta)
        {
            EsCopia = Directory.Exists(ruta); Copia = EsCopia ? ruta : ""; var otras = new List<string>(); string carpeta = Directory.Exists(ruta) ? Path.GetFileName(Path.GetDirectoryName(ruta)) + ", copia del " + Path.GetFileName(ruta) : ""; ruta = Principal(ruta, otras);
            nombre = carpeta.Length > 0 ? carpeta : Path.GetFileNameWithoutExtension(ruta); Abrir(ruta);
            foreach (var o in otras)
            {
                CanalRepetido x; try { x = new CanalRepetido(o); } catch (Exception) { continue; }
                foreach (var k in x.porPedido) if (!porPedido.ContainsKey(k.Key) && k.Key.IndexOf('~') < 0 && !k.Key.StartsWith("AT", StringComparison.Ordinal) && !k.Key.StartsWith("ST", StringComparison.Ordinal)) porPedido[k.Key] = k.Value;
            }
        }
        void Abrir(string ruta)
        {
            string[] ls = File.ReadAllLines(ruta, Encoding.UTF8);
            if (ls.Length == 0 || !ls[0].StartsWith("# McKay CarScan - registro del adaptador", StringComparison.Ordinal))
                throw new Exception("Ese archivo no es una lectura de McKay CarScan.");
            if (!ls[0].Contains("(formato 1)")) throw new Exception("Esa lectura es de una versión más nueva de la app. Actualizala para poder abrirla.");
            for (int i = 1; i < ls.Length && i < 8; i++) { DateTime d; if (ls[i].StartsWith("# Guardado: ", StringComparison.Ordinal) && DateTime.TryParseExact(ls[i].Substring(12).Trim(), "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out d)) Dia = d; }
            Cargar(ElegirConexion(ls));
            if (porPedido.Count == 0) throw new Exception("Esa lectura no tiene ninguna conversación con el adaptador para repetir.");
        }

        // Un archivo puede tener varios intentos. Primero van los de adaptadores reales (aunque el auto no haya contestado);
        // entre esos, el que conectó, después el que tiene la revisión y por último el más nuevo.
        List<string> ElegirConexion(string[] ls)
        {
            List<string> mejor = null, actual = null;
            int puntosMejor = -1, puntos = 0;
            bool real = false;
            for (int i = 1; i <= ls.Length; i++)
            {
                bool marca = i < ls.Length && ls[i].StartsWith(Registrador.MarcaConexion, StringComparison.Ordinal);
                if ((marca || i == ls.Length) && actual != null && puntos >= puntosMejor) { mejor = actual; puntosMejor = puntos; EsSimulado = !real; }
                if (i == ls.Length) break;
                if (marca) { actual = new List<string>(); puntos = 0; real = ls[i].Contains("=== REAL"); continue; }
                if (actual == null) continue;
                if (ls[i].StartsWith(Registrador.MarcaConectado, StringComparison.Ordinal)) puntos |= 8;
                string signo, texto; double seg;
                if (Partir(ls[i], out seg, out signo, out texto) && signo == ">")
                {
                    if (texto.Trim() == "ATZ") puntos |= real ? 16 | 2 : 2;
                    if (texto.Trim() == "03") puntos |= 4;
                }
                actual.Add(ls[i]);
            }
            return mejor ?? new List<string>();
        }

        internal static bool Partir(string l, out double seg, out string signo, out string texto)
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

        // Si después de la revisión se arrancó el motor, desde qué respuesta de cada pregunta es con el motor en marcha
        Dictionary<string, int> marcha; bool enMarcha;
        public bool HayMotorPrendido { get { return marcha != null; } }
        public void IrAlMotorPrendido() { if (marcha == null || enMarcha) return; enMarcha = true; foreach (var k in porEstado) { int n; marcha.TryGetValue(k.Key, out n); if (n < k.Value.Count) van[k.Key] = marcha[k.Key] = Math.Max(n, k.Value.Count - 8); } }      // lo último que se midió: con el motor más caliente
        // ¿Se preguntó esto con el motor en marcha? Fuera de esa parte no importa: siempre sí
        public bool VioEnMarcha(string pedido) { if (!enMarcha) return true; foreach (var k in porEstado) { int n; marcha.TryGetValue(k.Key, out n); if (k.Key.EndsWith("|" + pedido, StringComparison.Ordinal) && k.Value.Count > n) return true; } return false; }
        // La tensión, cada vez que se midió con el motor en marcha
        public readonly List<double> Cargas = new List<double>(); bool gira;
        void AnotarCarga(string clave, string t)
        {
            if (clave.EndsWith("|010C", StringComparison.Ordinal)) { if (t.IndexOf("41", StringComparison.Ordinal) >= 0) gira = Gira(t); return; }
            double v; if (gira && clave.EndsWith("|ATRV", StringComparison.Ordinal) && double.TryParse(t.Replace("V", "").Trim('\r', '\n', ' ', '>'), NumberStyles.Float, CultureInfo.InvariantCulture, out v) && !Pids.Imposible(0x42, v)) Cargas.Add(v);
        }
        static bool Gira(string t) { var m = System.Text.RegularExpressions.Regex.Match(t, "41 ?0C ?([0-9A-F]{2}) ?([0-9A-F]{2})"); return m.Success && (Convert.ToInt32(m.Groups[1].Value, 16) * 256 + Convert.ToInt32(m.Groups[2].Value, 16)) / 4 > 300; }

        static void Sumar(Dictionary<string, List<Respuesta>> d, string k, Respuesta r)
        {
            List<Respuesta> l;
            if (!d.TryGetValue(k, out l)) { l = new List<Respuesta>(); d[k] = l; }
            l.Add(r);
        }

        void Cargar(List<string> ls)
        {
            bool empezo = false;   // lo anterior al ATZ es la búsqueda del adaptador
            string prot = "", cab = "", oye = "", clave = ""; bool apagado = false, arranca = false;
            Respuesta r = null;
            foreach (var l in ls)
            {
                string signo, texto; double seg;
                Completo |= l.Contains("# Revisión terminada"); TieneEscuchaEntera |= l.Contains("# ESCUCHAR: empieza"); HayOtroIdioma |= l.Contains("# Se probó otro idioma: "); int im = l.IndexOf("# MINUTO: ", StringComparison.Ordinal); if (im >= 0) Minuto = l.Substring(im + 10);
                im = l.IndexOf("# EN VIVO: ", StringComparison.Ordinal); if (im >= 0) EnVivo = l.Substring(im + 11).Trim(); im = l.IndexOf("# DIJO: ", StringComparison.Ordinal); if (im >= 0) Dijo = (Dijo.Length > 0 ? Dijo + ";" : "") + l.Substring(im + 8).Trim();
                im = l.IndexOf("# LLEGADA: ", StringComparison.Ordinal); if (im >= 0 && Llegada.Length == 0) Llegada = l.Substring(im + 11); im = l.IndexOf("# ARRANQUE: ", StringComparison.Ordinal); if (im >= 0) Arranque = l.Substring(im + 12);      // de la llegada vale la primera: después ya lo pudieron usar
                if (l.Contains(Arrancada.Empieza)) { arranca = true; r = null; } else if (l.Contains(Arrancada.Termina) || l.Contains(Registrador.MarcaConexion)) { arranca = false; r = null; }
                if (!Partir(l, out seg, out signo, out texto)) continue;
                if (signo == ">")
                {
                    string c = Limpio(texto);
                    r = null;
                    if (c == "ATZ") { empezo = true; prot = ""; }
                    if (!empezo) continue;
                    if (c.StartsWith("ATSP", StringComparison.Ordinal) || c == "STP53" || c == "STP33") prot = c;
                    cab = Cabecera(c, cab); oye = Oido(c, oye);
                    TieneModulos |= cab.Length > 0; TieneEscucha |= Chasis.EsEscucha(c);
                    if (arranca && !c.StartsWith("AT", StringComparison.Ordinal) && !c.StartsWith("ST", StringComparison.Ordinal)) continue;      // lo que se grabó solo al arrancar está en su renglón (ver AlArrancar.cs)
                    c = Clave(c, cab, oye);
                    r = new Respuesta();
                    clave = prot + "|" + c; Sumar(porEstado, clave, r);
                    Sumar(porPedido, c, r);
                }
                else if (signo[0] == '<' && r != null)
                {
                    r.Texto += texto; r.Termino |= signo == "<";      // una respuesta lenta puede venir en partes
                    if (signo == "<") AnotarCarga(clave, r.Texto);
                    if (marcha != null || !clave.EndsWith("|010C", StringComparison.Ordinal) || r.Texto.IndexOf("41", StringComparison.Ordinal) < 0) continue;
                    // Se revisó con el motor apagado y después se lo arrancó
                    if (!Gira(r.Texto)) { apagado = true; continue; }
                    if (!Completo) { apagado = false; continue; } if (!apagado) continue;
                    marcha = new Dictionary<string, int>(); foreach (var k in porEstado) marcha[k.Key] = k.Value.Count; marcha[clave]--;
                }
            }
        }

        public void Abrir() { }

        public void Escribir(string texto)
        {
            string c = Limpio(texto); FaltoRecien = false;
            Thread.Sleep(8);
            cabecera = Cabecera(c, cabecera); oido = Oido(c, oido);
            c = Clave(c, cabecera, oido);
            if (c == "ATZ") { van.Clear(); protocolo = ""; enMarcha = false; }   // conexión nueva: se repite desde el principio
            if (c.StartsWith("ATSP", StringComparison.Ordinal) || c == "STP53" || c == "STP33") protocolo = c;
            string k = protocolo + "|" + c;
            List<Respuesta> l;
            if (!porEstado.TryGetValue(k, out l) && !porPedido.TryGetValue(c, out l)) { FaltoDeModulo |= c.IndexOf('>') > 0; pendiente = SinGrabar(c); return; }
            int n;
            van.TryGetValue(k, out n);
            van[k] = n + 1;
            if (n >= l.Count)
            {
                // Se acabó lo grabado: los datos en vivo vuelven a empezar y lo demás repite la última respuesta
                bool enVivo = c.Length == 4 && c.StartsWith("01", StringComparison.Ordinal) && c != "0100";
                int desde = 0; if (enMarcha) { marcha.TryGetValue(k, out desde); if (desde >= l.Count) desde = 0; }
                n = enVivo ? desde + (n - desde) % (l.Count - desde) : l.Count - 1;
            }
            pendiente = l[n];
        }

        // Algo que no se preguntó cuando se grabó: no se inventa ningún dato
        Respuesta SinGrabar(string c)
        {
            int marca = c.IndexOf('~'); if (marca >= 0) c = c.Substring(marca + 1);
            if (TieneEscucha && Oyente.SoloEscucha(c)) return new Respuesta { Texto = Chasis.EsEscucha(c) ? "STOPPED\r\r" : "OK\r\r", Termino = true };
            string q = c.Substring(c.IndexOf('>') + 1); if (!q.StartsWith("AT", StringComparison.Ordinal) && !q.StartsWith("ST", StringComparison.Ordinal)) { FaltoRecien = true; if (!SinEvidencia.Contains(c)) SinEvidencia.Add(c); }
            string t = c == "ATRV" || c == "ATDPN" || c == "ATDP" ? "\r\r" : c == "ATI" ? "?\r\r" : c.StartsWith("AT", StringComparison.Ordinal) ? "OK\r\r" : c.StartsWith("ST", StringComparison.Ordinal) ? "?\r\r" : "NO DATA\r\r";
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

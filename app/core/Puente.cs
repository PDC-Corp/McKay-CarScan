// MCKAY CARSCAN - Aprender con Claude: le hace al auto las preguntas que llegan escritas y deja escritas las respuestas
// Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE).
//
// SOLO LEE. Las preguntas pueden venir de afuera (las escribe Claude, o una persona), así que acá no se confía en nadie:
// se controla cada una contra la lista de lo que se puede preguntar, antes de tocar el auto. Lo que no está en la lista no se manda.
//   A la norma (a todas a la vez): 01, 02, 03, 06, 07, 09, 0A.
//   A una computadora: leer un dato (22, 21), sus datos de fábrica (1A), sus errores (19 02; en las viejas, 18 0x FF 00) y el detalle de uno (19 04, 19 06).
// No existe forma de pedir por acá que borre (04, 14), escriba (2E, 3B, 3D), mueva piezas (2F, 30, 31, 08), reinicie (11), abra sesiones de taller (10, 27) ni mandarle comandos al adaptador.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace McKayCarScan
{
    // Un renglón del pedido, ya controlado
    public class OrdenPuente
    {
        public int Linea;
        public string Tipo = "", Texto = "";       // motor, a, pregunta, rango, repetir, escuchar, ford2, voltaje, esperar, decir, listo, preguntar, probar, paso, nota, app, direcciones, km
        public string Pide = "", Contesta = "", Red = "", Dibujo = "";
        public string[] Opciones = new string[0];  // entre qué puede elegir la persona
        public int Paso, De;                       // en qué etapa va
        public bool Sola;                          // empezar la charla hablándole a ella: en la línea vieja, y en las de Peugeot y Citroën que hablan el idioma más viejo
        public readonly List<string> Pedidos = new List<string>(), Ids = new List<string>();
        public int Veces = 1;
        public double Segundos, Km;
        public bool Cada;                          // Cada: lo mismo, a cada computadora que contestó al buscarlas
    }

    // Lee lo que hay que preguntar. Si un renglón está mal, no se corre nada: primero se arregla
    public class GuionPuente
    {
        public const int MaxRenglones = 500, MaxPedidos = 12000, MaxRango = 1024;
        public readonly List<OrdenPuente> Ordenes = new List<OrdenPuente>();
        public readonly List<string> Mal = new List<string>();
        public int Pedidos;                        // cuántas preguntas son en total

        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        static bool Hex(string s) { if (s.Length == 0) return false; foreach (char c in s) if (!Uri.IsHexDigit(c)) return false; return true; }

        // Lo que se le puede preguntar a todas a la vez, según la norma. No entran 04 (borra), 05 ni 08 (mueve cosas)
        public static bool DeLaNorma(string p)
        {
            if (p == null || !Hex(p)) return false;
            string s = p.Length >= 2 ? p.Substring(0, 2) : "";
            if (s == "03" || s == "07" || s == "0A") return p.Length == 2;
            if (s == "01" || s == "06" || s == "09") return p.Length == 4;
            return s == "02" && p.Length == 6;
        }
        public static bool SePuede(string p) { return DeLaNorma(p) || (LectorModulos.SoloLee(p) && p != "1901FF"); }      // esa se les hace a todas juntas: la manda solo la app, con el motor apagado (LasDemas.cs)

        static readonly Regex Corta = new Regex("^7[0-9A-F]{2}$"), Contesta11 = new Regex("^[67][0-9A-F]{2}$");
        static readonly Regex Fiat50 = new Regex("^7B0:([0-9A-F]{2})$"), Contesta50 = new Regex("^7[CD][0-9A-F]:F1$");
        // Las que se conocen de la red de 50 de Fiat, por programas de otros autos con la misma red. En el Palio falta verlas contestar
        public static readonly string[][] De50 = { new[] { "7B0:85", "7C3:F1", "Tablero" }, new[] { "7B0:04", "7C0:F1", "Carrocería" } };
        public static bool Es50(string pide) { return Fiat50.IsMatch(pide); }
        static readonly Regex Larga = new Regex("^(18DA|14DA)([0-9A-F]{2})F1$"), Bmw = new Regex("^6F1:([0-9A-F]{2})$"), Vieja = new Regex("^81([0-9A-F]{2})F1$");

        // Con qué número contesta, si no lo dicen. "": hay que decirlo
        // familia: la misma dirección contesta distinto en cada marca. Sin saberla, la de las computadoras de siempre
        public static string ConQueContesta(string pide, string familia = "")
        {
            var mejor = ModulosDb.Mejor(delegate(DireccionModulo d) { return d.Pide == pide; }, familia); if (mejor != null) return mejor.Contesta;
            foreach (var d in De50) if (d[0] == pide) return d[1];
            Match m = Larga.Match(pide); if (m.Success) return m.Groups[1].Value + "F1" + m.Groups[2].Value;
            m = Bmw.Match(pide); if (m.Success) return "6" + m.Groups[1].Value + ":F1";
            m = Vieja.Match(pide); if (m.Success) return m.Groups[1].Value;
            if (pide.Length == 3 && string.CompareOrdinal(pide, "7E0") >= 0 && string.CompareOrdinal(pide, "7E7") <= 0) return "7E" + "89ABCDEF"[pide[2] - '0'];
            return "";
        }

        // A qué números se puede llamar: los que ya se conocen y los que la norma deja para preguntar. "": se puede
        public static string PorQueNo(string pide, string contesta)
        {
            foreach (var d in ModulosDb.Todas) if (d.Pide == pide && d.Contesta == contesta) return "";
            foreach (var d in ModulosDb.Kms) if (d.Pide == pide && d.Contesta == contesta) return "";
            if (Es50(pide)) return pide == "7B0:F1" ? "F1 somos nosotros" : Contesta50.IsMatch(contesta) ? "" : "no puede contestar con " + contesta;
            if (Corta.IsMatch(pide))
            {
                if (pide == "7DF") return "7DF es para hablarles a todas: usá «a motor»";
                if (string.CompareOrdinal(pide, "7E8") >= 0 && string.CompareOrdinal(pide, "7EF") <= 0) return pide + " es para contestar, no para preguntar";
                return Contesta11.IsMatch(contesta) && contesta != pide ? "" : "no puede contestar con " + contesta;
            }
            if (Larga.IsMatch(pide) || Bmw.IsMatch(pide) || Vieja.IsMatch(pide)) { string c = ConQueContesta(pide); return c == contesta ? "" : "tendría que contestar con " + c; }
            return "a " + pide + " no se le puede hablar: no es un número de diagnóstico conocido";
        }

        public const int LargoDecir = 700;
        static string Corto(string s) { return Hasta(s, 300); }
        // Lo que no entra se corta donde termina una frase, y nunca en la mitad de una palabra
        public static string Hasta(string s, int largo)
        {
            if (s.Length <= largo) return s; string r = s.Substring(0, largo); int k = Math.Max(r.LastIndexOf(". ", StringComparison.Ordinal), Math.Max(r.LastIndexOf("? ", StringComparison.Ordinal), r.LastIndexOf("! ", StringComparison.Ordinal)));
            if (k > largo / 2) return r.Substring(0, k + 1); k = r.LastIndexOf(' '); return (k > largo / 2 ? r.Substring(0, k) : r).TrimEnd(',', ';', ':', ' ') + "...";
        }
        static string Pasos() { var l = new List<string>(); foreach (var x in PasoAuto.Lista) l.Add(x.Id); return string.Join(", ", l.ToArray()); }
        static string SinTildes(string s) { return s.ToLowerInvariant().Replace('á', 'a').Replace('é', 'e').Replace('í', 'i').Replace('ó', 'o').Replace('ú', 'u'); }

        // ¿Hace falta el auto? Si es solo para hablar con la persona, no
        public bool ParaElAuto
        {
            get
            {
                return Ordenes.Exists(delegate(OrdenPuente o)
                {
                    if (o.Tipo == "listo") { var p = PasoAuto.Por(o.Dibujo); return p != null && p.Solo; }
                    return Array.IndexOf(new[] { "decir", "paso", "preguntar", "leido", "cerrar", "nota", "app", "esperar", "km" }, o.Tipo) < 0;
                });
            }
        }

        int largo = 300;                           // hasta cuántas letras en cada «decir»
        string familia = "";                       // la del auto, para saber con qué contesta cada una
        public static GuionPuente Leer(string texto) { return Leer(texto, LargoDecir); }
        public static GuionPuente Leer(string texto, int largoDecir, string familia = "")
        {
            var g = new GuionPuente { largo = largoDecir }; bool deUna = false;      // si se le está hablando a una computadora sola
            var ls = (texto ?? "").Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
            for (int i = 0; i < ls.Length; i++)
            {
                string l = ls[i].Replace('\uFEFF', ' ').Replace('\u00A0', ' ').Trim();
                if (l.Length == 0 || l[0] == '#' || l.StartsWith("```", StringComparison.Ordinal)) continue;
                if (g.Ordenes.Count >= MaxRenglones) { g.Mal.Add("Son más de " + MaxRenglones + " renglones: partilo en varios."); break; }
                var o = new OrdenPuente { Linea = i + 1, Texto = l }; string mal;
                try { mal = g.Renglon(o, l, ref deUna); } catch (FormatException) { mal = "hay un número que no se entiende"; } catch (OverflowException) { mal = "hay un número que no se entiende"; }
                if (mal.Length > 0) { if (g.Mal.Count < 30) g.Mal.Add("Renglón " + (i + 1) + " «" + (l.Length > 60 ? l.Substring(0, 60) + "…" : l) + "»: " + mal + "."); }
                else if (o.Tipo.Length > 0) g.Ordenes.Add(o);
            }
            if (g.Pedidos > MaxPedidos) g.Mal.Add("Son " + g.Pedidos + " preguntas: el máximo es " + MaxPedidos + ". Partilo en varios.");
            if (g.Ordenes.Count == 0 && g.Mal.Count == 0) g.Mal.Add("No hay ninguna pregunta.");
            return g;
        }

        string Preguntas(OrdenPuente o, string[] p, int desde, bool deUna)
        {
            if (desde >= p.Length) return "falta la pregunta";
            for (int k = desde; k < p.Length; k++)
            {
                string x = p[k].ToUpperInvariant();
                if (!SePuede(x)) return "«" + p[k] + "» no es una pregunta de solo lectura";
                if (deUna && !LectorModulos.SoloLee(x)) return x + " se le pregunta a todas: poné antes «a motor»";
                o.Pedidos.Add(x);
            }
            return "";
        }

        string Renglon(OrdenPuente o, string l, ref bool deUna)
        {
            var p = l.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries); string cual = SinTildes(p[0]), resto = l.Substring(p[0].Length).Trim(), mal;
            // «? 22F190», o el número solo
            if (cual[0] == '?' && cual.Length > 1) { cual = "?"; p = ("? " + l.Substring(1)).Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries); }
            if (cual == "?" || (SePuede(p[0].ToUpperInvariant()) && cual != "a"))
            {
                o.Tipo = "pregunta"; mal = Preguntas(o, p, cual == "?" ? 1 : 0, deUna); Pedidos += o.Pedidos.Count; return mal;
            }
            switch (cual)
            {
                case "cada":
                    if (resto.Length == 0) return "falta qué preguntarle a cada una";
                    if (SinTildes(resto).StartsWith("cada", StringComparison.Ordinal)) return "«cada» va una sola vez";
                    bool sola = true; int van = Pedidos; mal = Renglon(o, resto, ref sola); if (mal.Length > 0) return mal;
                    if (o.Tipo != "pregunta" && o.Tipo != "rango") return "va así: cada 22F187 22F195, o cada rango 22F180 22F19F";
                    o.Cada = true; Pedidos += (Pedidos - van) * 5; return "";
                case "a":
                    if (p.Length < 2) return "falta a quién";
                    string q = SinTildes(p[1]);
                    if (q == "motor" || q == "todas" || q == "todos") { o.Tipo = "motor"; deUna = false; return ""; }
                    o.Tipo = "a"; o.Pide = p[1].ToUpperInvariant(); int hay = p.Length; for (int k = 2; k < hay; k++) if (p[k][0] == '#') hay = k;
                    if (hay > 2 && SinTildes(p[hay - 1]) == "sola") { o.Sola = true; hay--; }
                    o.Contesta = hay > 2 ? p[2].ToUpperInvariant() : ConQueContesta(o.Pide, familia);
                    if (o.Contesta.Length == 0) return "falta con qué número contesta";
                    if (o.Sola && !Vieja.IsMatch(o.Pide) && !LectorModulos.EsKwp(o.Pide) && !LectorModulos.SeAbre(o.Pide)) return "«sola» es para la línea vieja (a 8110F1 sola), para el motor, la caja, los frenos y la dirección de Peugeot y Citroën (a 6B5 sola), y para el tablero y la carrocería de los Fiat (a 7B0:85 sola)";
                    deUna = true; return PorQueNo(o.Pide, o.Contesta);
                case "rango":
                    if (p.Length != 3) return "va así: rango 22F100 22F1FF";
                    string a = p[1].ToUpperInvariant(), b = p[2].ToUpperInvariant();
                    if (a.Length != b.Length || !SePuede(a) || !SePuede(b) || a.Substring(0, 2) != b.Substring(0, 2) || (a.Length != 4 && a.Substring(0, 2) != "22")) return "no es un rango de solo lectura";
                    if (deUna && !LectorModulos.SoloLee(a)) return a + " se le pregunta a todas: poné antes «a motor»";
                    int x = int.Parse(a, NumberStyles.HexNumber, Inv), y = int.Parse(b, NumberStyles.HexNumber, Inv);
                    if (y < x) return "está al revés";
                    if (y - x + 1 > MaxRango) return "son " + (y - x + 1) + ": el máximo por renglón es " + MaxRango;
                    for (int n = x; n <= y; n++) o.Pedidos.Add(n.ToString("X" + a.Length));
                    o.Tipo = "rango"; Pedidos += o.Pedidos.Count; return "";
                case "repetir":
                    if (p.Length < 4) return "va así: repetir 20 0.5 010C 010D (veces, segundos entre vuelta y vuelta, preguntas)";
                    o.Tipo = "repetir"; o.Veces = int.Parse(p[1], Inv); o.Segundos = double.Parse(p[2].Replace(',', '.'), Inv);
                    if (o.Veces < 1 || o.Veces > 300 || !(o.Segundos >= 0 && o.Segundos <= 30)) return "hasta 300 veces, y hasta 30 segundos entre una y otra";
                    mal = Preguntas(o, p, 3, deUna); Pedidos += o.Pedidos.Count * o.Veces; return mal;
                case "escuchar":
                    o.Tipo = "escuchar"; if (p.Length == 1) return "";
                    o.Red = p[1].ToLowerInvariant(); var r = RedAuto.Por(o.Red); if (r == null) return "no conozco esa línea: 500, 500x, 250, 250x, 125, 50 o 50x";
                    if (p.Length == 3 && double.Parse(p[2].Replace(',', '.'), Inv) > 0 && o.Red == "500") { o.Red = ""; return ""; }      // sin mensajes: la línea entera
                    if (p.Length < 4) return "va así: escuchar 500 10 412 4D2 (línea, segundos, mensajes). Para oír la línea entera: escuchar, sin nada más";
                    o.Segundos = double.Parse(p[2].Replace(',', '.'), Inv); if (!(o.Segundos >= 1 && o.Segundos <= 60)) return "de 1 a 60 segundos";
                    for (int k = 3; k < p.Length; k++) { string id = p[k].ToUpperInvariant(); if (!Hex(id) || id.Length != (r.Largos ? 8 : 3)) return "«" + p[k] + "» no es un número de mensaje de esa línea"; o.Ids.Add(id); }
                    return o.Ids.Count > 16 ? "hasta 16 mensajes por vez" : "";
                case "linea":
                    if (p.Length == 2 && SinTildes(p[1]) == "ford2") { o.Tipo = "ford2"; deUna = true; return ""; }
                    return "solo se puede «linea ford2» (y se vuelve con «a motor»)";
                case "voltaje": case "app": o.Tipo = cual; return "";
                case "comparar":
                    o.Tipo = cual; o.Veces = p.Length > 1 ? int.Parse(p[1], Inv) : 10; if (p.Length > 2 || o.Veces < 5 || o.Veces > 40) return "va así: comparar 10 (de 5 a 40 vueltas)";
                    Pedidos += o.Veces * 16; return "";
                case "cerrar": case "leido": o.Tipo = cual; return p.Length > 1 ? "va solo: " + cual : "";
                case "terminar": if (SinTildes(resto) != "si no se oye") return "va así: terminar si no se oye"; o.Tipo = cual; return "";
                case "direcciones":
                    // Hasta la 0.40 había también «direcciones todas», que llamaba a los 256 números. Se sacó: entre esos hay algunos que los autos usan para otra cosa (ver NoTocar.cs)
                    o.Tipo = cual; Pedidos += 20; return p.Length > 1 ? "va sola: «direcciones». Busca las computadoras que se conocen de esta marca; a los números que no se conocen ya no se los llama" : "";
                case "esperar":
                    if (p.Length != 2) return "falta cuántos segundos";
                    o.Tipo = cual; o.Segundos = double.Parse(p[1].Replace(',', '.'), Inv); return o.Segundos >= 0 && o.Segundos <= 120 ? "" : "hasta 120 segundos";
                case "km":
                    if (p.Length != 2) return "falta el número de km";
                    o.Tipo = cual; o.Km = double.Parse(p[1].Replace(".", "").Replace(",", ""), Inv); return o.Km >= 1000 && o.Km < 1500000 ? "" : "tiene que ser el número que marca el tablero, desde 1.000";
                case "decir": case "listo": case "nota":
                    o.Tipo = cual; o.Texto = cual == "decir" ? Hasta(resto, largo) : Corto(resto); if (cual == "listo") { var pa = PasoAuto.DeTexto(resto); if (pa != null) o.Dibujo = pa.Id; }
                    return resto.Length == 0 ? "falta el texto" : "";
                case "pedir":
                    var pp = p.Length > 1 ? PasoAuto.Por(PasoAuto.Llano(p[1])) : null; if (pp == null) return "va así: pedir puerta, o pedir puerta y el texto. Las que hay: " + Pasos();
                    o.Tipo = "listo"; o.Dibujo = pp.Id; string dice = resto.Substring(p[1].Length).Trim(); o.Texto = dice.Length > 0 ? Corto(dice) : pp.Hacer; return "";
                case "probar":
                    var pr = p.Length > 1 ? PasoAuto.Por(PasoAuto.Llano(p[1])) : null; if (pr == null || pr.Soltar.Length == 0) return "va así: probar freno. Las que hay: " + Pasos();
                    o.Tipo = "probar"; o.Dibujo = pr.Id; string que = resto.Substring(p[1].Length).Trim(); o.Texto = que.Length > 0 ? Corto(que) : pr.Hacer; return pr.Id == "otra" && que.Length == 0 ? "falta decir qué hay que hacer" : "";
                case "preguntar":
                    var ops = resto.Split('|'); if (ops[0].Trim().Length == 0) return "va así: preguntar ¿Se prendió alguna luz? | Sí | No";
                    o.Tipo = cual; o.Texto = Corto(ops[0].Trim()); var li = new List<string>(); for (int k = 1; k < ops.Length; k++) { string op = ops[k].Trim(); if (op.Length > 0) li.Add(op.Length > 40 ? op.Substring(0, 40) : op); }
                    if (li.Count > 6) return "hasta 6 respuestas para elegir"; o.Opciones = li.ToArray(); return "";
                case "paso":
                    var mp = Regex.Match(SinTildes(l), "^paso +([0-9]{1,2}) +de +([0-9]{1,2})\\b"); if (!mp.Success) return "va así: paso 2 de 5 Buscar los km";
                    o.Tipo = cual; o.Paso = int.Parse(mp.Groups[1].Value, Inv); o.De = int.Parse(mp.Groups[2].Value, Inv); o.Texto = Corto(l.Substring(mp.Length).Trim(' ', ':', '·', '-')); return o.Paso >= 1 && o.Paso <= o.De ? o.Texto.Length > 0 ? "" : "falta el nombre de la etapa" : "ese número de etapa no puede ser";
                case "fin": return "";
            }
            return "no entiendo ese renglón";
        }
    }

    // Busca el número que marca el tablero adentro de una respuesta que todavía no se sabe leer
    public static class BuscaKm
    {
        static readonly double[] Por = { 1, 10, 100, 1000 };
        public static List<string> En(byte[] d, int desde, double km)
        {
            var r = new List<string>(); if (!(km >= 1000)) return r;
            // En 20 bits, como los manda el tablero del Palio: dos bytes y medio, con otra cosa en la mitad que sobra
            for (int i = desde; i + 3 <= d.Length; i++)
            {
                int a = (d[i] & 15) << 16 | d[i + 1] << 8 | d[i + 2], b = d[i] << 12 | d[i + 1] << 4 | d[i + 2] >> 4;
                string lugar = " (bytes " + (i - desde + 1) + " a " + (i - desde + 3) + ", ";
                if (d[i] >> 4 != 0 && Math.Abs(a - km) <= 5) r.Add("PUEDEN SER LOS KM: " + a + lugar + "los 20 bits de abajo)");
                if ((d[i + 2] & 15) != 0 && Math.Abs(b - km) <= 5) r.Add("PUEDEN SER LOS KM: " + b + lugar + "los 20 bits de arriba)");
            }
            for (int n = 4; n >= 2; n--)
                for (int i = desde; i + n <= d.Length; i++)
                    for (int alReves = 0; alReves < 2; alReves++)
                    {
                        double v = 0; for (int k = 0; k < n; k++) v = v * 256 + d[alReves == 1 ? i + n - 1 - k : i + k];
                        if (n != 3 && d[alReves == 1 ? i + n - 1 : i] == 0) continue;      // con un byte menos es el mismo número
                        string donde = " (bytes " + (i - desde + 1) + " a " + (i - desde + n) + ", " + (alReves == 1 ? "al revés" : "al derecho");
                        if (n == 2) { if (km >= 10000 && alReves == 0 && Math.Abs(v * 10 - km) <= 10) r.Add("quizás los km, de a 10" + donde + "; con dos bytes puede ser casualidad)"); continue; }
                        foreach (double x in Por)
                        {
                            double cerca = x >= 100 ? 2 : 20;      // con números tan grandes, más margen sería casualidad
                            if (Math.Abs(v / x - km) <= cerca) { r.Add("PUEDEN SER LOS KM: " + (v / x).ToString("0.###", CultureInfo.InvariantCulture) + donde + (x == 1 ? ")" : ", dividido " + x + ")")); break; }
                            if (x < 100 && Math.Abs(v / x * 1.609344 - km) <= 20) { r.Add("PUEDEN SER LOS KM, en millas: " + (v / x).ToString("0.###", CultureInfo.InvariantCulture) + donde + (x == 1 ? ")" : ", dividido " + x + ")")); break; }
                        }
                    }
            return r;
        }
    }

    // La pantalla mira esto mientras se pregunta
    public class EstadoPuente
    {
        readonly List<string> nuevos = new List<string>(); int total;
        public volatile string Haciendo = "", Dice = "", Pide = "", Carpeta = "", Corte = "";      // Pide: algo que tiene que hacer la persona, y avisar con «Listo»
        public volatile string Dicho = "", Dibujo = "", Contesto = "", Etapa = "", Llave = "";                 // Dicho: lo último que dijo Claude sin pedir nada · Dibujo: el del paso · Contesto: lo que eligió · Llave: apagada, contacto o marcha
        public volatile bool Sola, Soltar, Libre;   // Sola: la app se da cuenta sin que toque «Listo» · Soltar: el dibujo de dejar de hacerlo · Libre: la respuesta se escribe
        public volatile int Paso, De;
        public string[] Opciones = new string[0];
        public DateTime Empezo = DateTime.UtcNow, Contestada = DateTime.MinValue;      // cuándo salió la última respuesta
        public const int Tope = 30;                 // a los cuántos minutos conviene terminar
        public int Van { get { return (int)(DateTime.UtcNow - Empezo).TotalMinutes; } }

        readonly List<MensajePuente> charla = new List<MensajePuente>(); int sinLeer, numero;
        // Lo que marcó la persona en algo que dijo Claude. Si no era eso, se le avisa: así puede corregirse
        public void Votar(int n, bool sirvio)
        {
            MensajePuente m; lock (charla) m = charla.Find(delegate(MensajePuente x) { return x.N == n; }); if (m == null || m.Quien != "Claude" || m.Voto == (sirvio ? 1 : -1)) return; m.Voto = sirvio ? 1 : -1;
            if (sirvio) Vuelta++; else Hablar("Vos", "No era eso: «" + (m.Texto.Length > 70 ? m.Texto.Substring(0, 70).TrimEnd() + "…" : m.Texto) + "»", true);
        }
        public void Dichos() { lock (charla) if (charla.Count > 0) charla[charla.Count - 1].Dicho = true; }
        public volatile int Vuelta;                 // cambia cada vez que hay algo nuevo en la charla
        public void Hablar(string quien, string texto) { Hablar(quien, texto, false); }
        public void Hablar(string quien, string texto, bool suelto)
        {
            texto = (texto ?? "").Trim(); if (texto.StartsWith("Claude:", StringComparison.OrdinalIgnoreCase)) texto = texto.Substring(7).Trim(); if (texto.Length == 0) return;
            if (quien != "Vos") texto = char.ToUpper(texto[0], new CultureInfo("es-AR")) + texto.Substring(1);
            lock (charla) { charla.Add(new MensajePuente { N = ++numero, Quien = quien, Texto = texto, Hora = DateTime.Now, Suelto = suelto }); if (charla.Count > 300) { charla.RemoveAt(0); if (sinLeer > 0) sinLeer--; } }
            Vuelta++;
        }
        public MensajePuente[] Charla { get { lock (charla) return charla.ToArray(); } }
        // Lo que escribió la persona y todavía no salió en ninguna respuesta
        public List<MensajePuente> Escrito(bool yaLoLee)
        {
            var r = new List<MensajePuente>(); lock (charla) { for (int i = sinLeer; i < charla.Count; i++) if (charla[i].Quien == "Vos") r.Add(charla[i]); if (yaLoLee) { sinLeer = charla.Count; foreach (var m in r) m.Entregado = true; } }
            return r;
        }
        // Claude ya lo vio: mandó algo después de recibirlo, o lo dijo con «leido»
        public void Leido() { bool algo = false; lock (charla) foreach (var m in charla) if (m.Entregado && !m.Leido) algo = m.Leido = true; if (algo) Vuelta++; }
        // Lo primero que la persona escribió por su cuenta y nadie leyó. null: está todo leído
        public MensajePuente SinLeer { get { lock (charla) return charla.Find(delegate(MensajePuente m) { return m.Suelto && !m.Leido; }); } }
        public string TextoSinLeer { get { lock (charla) return string.Join("\r\n", charla.FindAll(delegate(MensajePuente m) { return m.Suelto && !m.Leido; }).ConvertAll(delegate(MensajePuente m) { return m.Texto; }).ToArray()); } }
        public const int SegundosSinLeer = 20;
        public volatile bool Final;                 // Claude ya se despidió: después de eso no mira más
        public volatile bool Cerrando, Cerrar;      // Cerrando: se le está preguntando si quiere algo más · Cerrar: dijo que no
        // «Ya está, tocá Terminar»: con eso Claude da por terminado y deja de mirar la carpeta
        public static bool SeDespide(string t) { return Regex.IsMatch(PasoAuto.Llano(t ?? ""), "\\btoca\\W+terminar\\b"); }
        public void Pedir(string texto, string dibujo, bool soltar, bool sola, string[] opciones) { Dibujo = dibujo ?? ""; Soltar = soltar; Sola = sola; Opciones = opciones ?? new string[0]; Libre = opciones != null && opciones.Length == 0; Contesto = ""; Dicho = ""; Pide = texto; Vuelta++; }
        public void Contestar(string que) { Contesto = que; Pide = ""; Opciones = new string[0]; Libre = false; Vuelta++; }      // ya contestó: no quedan botones de esa pregunta
        public volatile int Hechas, Respuestas, Minutos;
        public volatile bool Trabajando, Prendido;
        public string Tension = "", Ultima = "";      // Ultima: el archivo con la última respuesta
        public void Anotar(string s) { lock (nuevos) { if (total++ < 200000) nuevos.Add(s); if (nuevos.Count > 3000) nuevos.RemoveRange(0, 1000); } }
        public string[] Nuevos() { lock (nuevos) { var r = nuevos.ToArray(); nuevos.Clear(); return r; } }
        public void Listo() { Pide = ""; Vuelta++; }

        // Un renglón de la respuesta, dicho para una persona. "": no hace falta mostrarlo
        public static string Humano(string l)
        {
            if (l.StartsWith("# ", StringComparison.Ordinal)) return "—— " + l.Substring(2).Replace(".txt", "") + " ——";
            var p = l.Split(new[] { " | " }, StringSplitOptions.None); for (int i = 0; i < p.Length; i++) p[i] = p[i].Trim(' ', '|'); Func<int, string> c = delegate(int i) { return i < p.Length ? p[i] : ""; };
            switch (p[0])
            {
                case "?": return c(2).StartsWith("si", StringComparison.Ordinal) ? c(1) + "   " + (c(5).Length > 0 ? c(5) : "contestó " + (c(4).Length > 48 ? c(4).Substring(0, 48) + "…" : c(4))) : c(1) + "   " + c(5);
                case "A": return "Le hablo " + (c(1) == "motor" ? "al motor, por la norma" : c(2).Length == 0 ? "por la " + c(1) : "a " + c(1) + (c(3).Length > 0 ? " (" + c(3) + ")" : ""));
                case "D": return c(1) + (c(4).Length > 0 ? " (" + c(4) + ")" : "") + "   " + c(3) + (c(3) == "está" || c(5).Length == 0 ? "" : ": " + c(5));
                case "R": return c(1) + "   " + c(2) + ", " + c(3) + (c(6).Length > 0 ? " · " + c(6) : "");
                case "E": return "Se oyó la línea de " + c(1) + ": " + c(2);
                case "=": return "   " + c(3) + ": " + c(4) + (c(5) == "confirmado" ? "" : " (a probar)");
                case "V": return "Batería: " + c(1) + " V" + (c(2).Length > 0 ? ", " + c(2) : "");
                case "K": return "Busco " + c(1) + " km en todo lo que conteste";
                case "N": return c(1).Length == 0 ? "" : char.ToUpper(c(1)[0], new CultureInfo("es-AR")) + c(1).Substring(1);
                case "P": return "";
                case "C": return "   " + c(1) + (c(2) == "confirmado" ? "" : " (a probar)");
                case "M": return "   el mensaje " + c(1) + ", " + c(2) + ", se mueve igual que: " + c(3) + " (a probar)";
                case "B": return "   cambió el mensaje " + c(2) + ", byte " + c(3) + ": " + c(4) + " → " + c(5);
                case "X": return "No se pudo: " + string.Join(", ", p, 1, p.Length - 1);
            }
            return "";
        }
    }

    // Preguntas ya preparadas, para cuando no hay internet: app\datos\guiones
    public class GuionPreparado
    {
        public string Archivo { get; set; }
        public string Nombre { get; set; }       // propiedades: la lista de la pantalla no ve los campos sueltos
        public string Detalle { get; set; }
        public string Para = "", Texto = "";
        public GuionPreparado() { Archivo = Nombre = Detalle = ""; }
        public static List<GuionPreparado> Todos(string carpeta)
        {
            var r = new List<GuionPreparado>(); if (!Directory.Exists(carpeta)) return r;
            var fs = Directory.GetFiles(carpeta, "*.txt"); Array.Sort(fs, StringComparer.OrdinalIgnoreCase);
            foreach (var f in fs)
            {
                var g = new GuionPreparado { Archivo = Path.GetFileNameWithoutExtension(f), Texto = File.ReadAllText(f, Encoding.UTF8) };
                foreach (var l in g.Texto.Replace("\r", "").Split('\n'))
                {
                    if (l.StartsWith("# nombre:", StringComparison.Ordinal)) g.Nombre = l.Substring(9).Trim();
                    else if (l.StartsWith("# detalle:", StringComparison.Ordinal)) g.Detalle = l.Substring(10).Trim();
                    else if (l.StartsWith("# para:", StringComparison.Ordinal)) g.Para = l.Substring(7).Trim();
                }
                if (g.Nombre.Length > 0) r.Add(g);
            }
            return r;
        }
        // todas · can · vieja (la línea K), o una marca con cualquiera de las dos: «fiat vieja»
        public bool Sirve(string familia, bool esCan)
        {
            foreach (var x in Para.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)) if (x == "can" ? !esCan : x == "vieja" ? esCan : x != "todas" && x != familia) return false;
            return true;
        }
    }

    // Se frena todo: el auto se mueve, la batería está baja, no se sabe si está parado...
    public class FrenoPuente : Exception { public FrenoPuente(string s) : base(s) { } }

    // Le hace las preguntas al auto, de a una, y va escribiendo qué contestó
    public class CorredorPuente
    {
        public const double Baja = 11.7, Floja = 12.0;
        public const int CadaCuanto = 15, MinutosApagado = 30;
        class Cortado : Exception { }
        class Terminado : Exception { }
        bool noSeOyo;                               // la última vez que se escuchó

        readonly Obd obd; readonly Elm elm; readonly LectorModulos lector;
        public Revision Rv; public string Familia = "", Resumen = "";
        public Func<bool> Cortar; public Func<string> PorQueCorto; public Action<string, int> Avisar; public Action<string> Escribir;
        public EstadoPuente Estado = new EstadoPuente();
        EscuchaLeida escucha;                       // lo último que se escuchó entero, acá o antes
        public EscuchaLeida Escucha { get { return escucha; } set { escucha = value; if (value != null) foreach (var c in value.Capturas) foreach (var m in c.Mensajes.Values) oidos.Add(m.Id); } }
        readonly HashSet<string> oidos = new HashSet<string>();      // números que usa el auto para hablar solo: a esos no se les pregunta
        // Por qué no se le habla a un número. "": se puede. A los cortos, solo si se sabe que en esta marca son de una computadora, o si ya contestó: uno que no está en la lista puede ser un mensaje del auto
        string PorQueNoSeLeHabla(string p)
        {
            if (p.Length == 0 || !elm.EsCan || vivas.ContainsKey(p)) return ""; if (oidos.Contains(p)) return "ese número lo usa el auto para hablar solo: no se le pregunta"; if (p.Length != 3) return "";
            string no = NoTocar.PorQue(Familia, p); if (no.Length > 0 || (string.CompareOrdinal(p, "7E0") >= 0 && string.CompareOrdinal(p, "7E7") <= 0)) return no;
            if (ModulosDb.De(Familia, obd.ChasisActual).Exists(delegate(DireccionModulo d) { return d.Pide == p; }) || ModulosDb.KmDe(Familia, obd.ChasisActual).Exists(delegate(DatoKm k) { return k.Pide == p; }) || IdiomasDb.Habla(Familia, p)) return "";
            return "no está en la lista de esta marca: puede ser un número que el auto usa para otra cosa, y no se le habla";
        }
        public readonly List<string> Vins = new List<string>();
        string pide = "", contesta = ""; bool adentro, ford2, sola; double km;
        bool? enMarcha; double tension = double.NaN;
        DateTime miro = DateTime.MinValue; double apagado;
        public double Tension { get { return tension; } }
        public bool? EnMarcha { get { return enMarcha; } }

        public bool SinAuto;                        // solo para hablar con la persona: no toca el adaptador
        public bool Siempre;                        // la charla de todos los días: «cerrar» no cierra nada
        public CorredorPuente(Obd obd) { this.obd = obd; if (obd == null) return; elm = obd.Elm; lector = new LectorModulos(obd); }
        readonly List<string[]> presentes = new List<string[]>(); bool buscadas;      // las que contestaron: a quién, con qué número y qué es
        public double Km { get { return km; } set { km = value; } }

        static readonly CultureInfo Ci = new CultureInfo("es-AR"), Inv = CultureInfo.InvariantCulture;
        static string Hx(byte[] d) { return BitConverter.ToString(d).Replace("-", ""); }
        string Tapado(byte[] d) { return Hx(Chasis.TaparBytes(d, Vins)); }
        void R(string tipo, params string[] c) { var s = new StringBuilder(tipo); foreach (var x in c) s.Append(" | ").Append((x ?? "").Replace('|', '/').Replace('\r', ' ').Replace('\n', ' ')); string l = s.ToString(); if (Escribir != null) Escribir(l); Estado.Anotar(l); }
        void Ver(string s, int p) { iba = p; Estado.Haciendo = s; if (Avisar != null) Avisar(s, p); }
        int iba;
        void VerCorte() { if (Cortar != null && Cortar()) throw new Cortado(); }

        // Antes de cada pedido y cada 15 segundos: que el auto esté parado y que la batería aguante
        public void Cuidar(bool ya)
        {
            VerCorte(); if (SinAuto) return;
            double pasaron = (DateTime.UtcNow - miro).TotalSeconds;
            // Hablándole al motor solo por la línea vieja, ir y volver lleva más de 10 segundos de silencio: con el motor apagado se mira cada un minuto
            if (!ya && pasaron < (sola && adentro && !elm.EsCan && enMarcha == false ? Math.Max(60, CadaCuanto) : CadaCuanto)) return;
            bool estaba = adentro; if (estaba) Afuera();
            bool sabe, anda = Moviendose(out sabe);
            // Al apagar el motor es común girar la llave de más y que se corte todo. No se pierde nada: se espera a que vuelva el contacto
            if (!anda && !sabe && EsperarContacto()) anda = Moviendose(out sabe);
            if (anda) throw new FrenoPuente("El auto se está moviendo. Pará y empezá de nuevo.");
            if (!sabe) throw new FrenoPuente("No se pudo saber si el auto está parado. Fijate que el contacto esté puesto y empezá de nuevo.");
            var rpm = obd.LeerPidMotor(0x0C); bool? antes = enMarcha; enMarcha = rpm == null ? (bool?)null : rpm.Valor > 0; Estado.Llave = enMarcha == null ? "" : enMarcha == true ? "marcha" : "contacto";
            if (enMarcha == true) apagado = 0; else if (antes != true && miro != DateTime.MinValue) apagado += Math.Min(pasaron, 120);
            tension = obd.MedirBateria(); if (!double.IsNaN(tension)) Estado.Tension = tension.ToString("0.0", Ci) + " V";
            Estado.Minutos = (int)(apagado / 60); miro = DateTime.UtcNow;
            if (enMarcha != true && tension < Baja) throw new FrenoPuente("La batería está baja (" + tension.ToString("0.0", Ci) + " V). Se cortó para que el auto pueda arrancar: ponelo en marcha un rato.");
            if (apagado >= MinutosApagado * 60) throw new FrenoPuente("Van " + MinutosApagado + " minutos con el motor apagado. Se cortó para cuidar la batería: ponelo en marcha un rato y empezá de nuevo.");
            if (estaba && !Adentro()) throw new FrenoPuente(sinSaludo.Length > 0 && enMarcha == true ? "Se prendió el motor, y a esta computadora se le pregunta con el motor apagado. Apagalo, dejá el contacto puesto y empezá de nuevo." : sinSaludo.Length > 0 ? "La computadora dejó de contestar. Fijate que el contacto esté puesto y empezá de nuevo." : "El adaptador no contestó bien. Fijate que esté bien enchufado y empezá de nuevo.");
            // Volver a la charla con el motor solo lleva 7 segundos de silencio (medido en el Palio): los 15 se cuentan desde que se puede preguntar
            if (estaba && enMarcha == true) miro = DateTime.UtcNow;
        }
        bool Moviendose(out bool sabe) { try { return obd.SeMueve(out sabe); } catch (AdaptadorMudo) { throw; } catch (Exception) { sabe = false; return false; } }

        // Cómo está la llave: 1 en marcha, 0 contacto puesto, -1 el auto no contesta
        int Llave()
        {
            for (int i = 0; i < 2; i++)
            {
                try
                {
                    if (i == 1) { if (elm.EsCan) break; elm.Comando("ATPC", 1000); }      // en la línea vieja, si se cortó el contacto hay que saludar de nuevo
                    var r = obd.LeerPidMotor(0x0C); if (r != null) { Estado.Llave = r.Valor > 300 ? "marcha" : "contacto"; return r.Valor > 300 ? 1 : 0; }
                }
                catch (AdaptadorMudo) { throw; }
                catch (Exception) { }
            }
            Estado.Llave = "apagada"; return -1;
        }
        // Falso: no volvió en 5 minutos
        bool EsperarContacto()
        {
            if (Llave() >= 0) return true;
            string p = Estado.Pide, d = Estado.Dibujo; bool s = Estado.Soltar, so = Estado.Sola; var o = Estado.Libre || Estado.Opciones.Length > 0 ? Estado.Opciones : null;
            Estado.Hablar("App", "El auto dejó de contestar: parece que se cortó el contacto. Girá la llave hasta contacto, sin arrancar, y sigue solo.");
            Estado.Pedir("Girá la llave hasta contacto, sin arrancar. La app sigue sola.", "contacto", false, true, null); Ver("Esperando que vuelva el contacto...", 0);
            var hasta = DateTime.UtcNow.AddMinutes(5); bool volvio = false; int seguidas = 0;
            while (!volvio && DateTime.UtcNow < hasta) { VerCorte(); seguidas = Llave() >= 0 ? seguidas + 1 : 0; volvio = seguidas >= 2; Dormir(0.6); }
            Estado.Pedir(p, d, s, so, o); R("N", volvio ? "se cortó el contacto y volvió" : "se cortó el contacto y no volvió en 5 minutos"); return volvio;
        }

        // Mientras espera otra pregunta no le habla al auto: solo mira la batería con el adaptador
        public void CuidarEsperando()
        {
            if (SinAuto) return;
            double pasaron = (DateTime.UtcNow - miro).TotalSeconds; if (pasaron < CadaCuanto) return;
            tension = obd.MedirBateria(); if (!double.IsNaN(tension)) Estado.Tension = tension.ToString("0.0", Ci) + " V";
            if (enMarcha != true) apagado += Math.Min(pasaron, 120); Estado.Minutos = (int)(apagado / 60); miro = DateTime.UtcNow;
            if (tension < Baja) throw new FrenoPuente("La batería está baja (" + tension.ToString("0.0", Ci) + " V). Se cortó para que el auto pueda arrancar: ponelo en marcha un rato.");
            if (apagado >= MinutosApagado * 60) throw new FrenoPuente("Van " + MinutosApagado + " minutos con el motor apagado. Se cortó para cuidar la batería: ponelo en marcha un rato y empezá de nuevo.");
        }

        string sinSaludo = ""; readonly HashSet<string> dichas = new HashSet<string>();      // por qué no se la pudo saludar · de cuáles ya se anotó
        // Entra a la computadora elegida. Falso: no se pudo
        bool Adentro()
        {
            if (adentro) return true; lector.Familia = Familia;
            if (ford2 && (obd.VelocidadDeLaSegunda().Length == 0 || !lector.PasarASegundaLinea(obd.VelocidadDeLaSegunda()))) return false;
            if (GuionPuente.Es50(pide) && !lector.PasarALinea50()) { lector.Salir(); return false; }
            bool abrir = sola && GuionPuente.Es50(pide);      // está en la red de 50, aunque el motor vaya por la línea vieja
            if (sola && !abrir && !elm.EsCan) Ver("Saludando solo a esa computadora: hay que esperar callado unos segundos...", iba);
            if (sola && !abrir && !elm.EsCan ? !lector.EntrarSola(pide, contesta) : !lector.Entrar(pide, contesta)) { lector.Salir(); return false; }
            if (abrir)
            {
                lector.MotorApagado = Familia == "fiat" && enMarcha == false;
                if (!(vivas.ContainsKey(pide) ? lector.AbrirCharla(vivas[pide]) : lector.AbrirCharla("1A80", "2121"))) { sinSaludo = lector.MotorApagado ? "no contestó, tampoco pidiéndole abrir la charla" : "se le pide abrir la charla solo con el motor apagado y el contacto puesto"; lector.Salir(); return false; }
                if (dichas.Add(pide)) R("N", ComoAbrio());
            }
            else if (sola && elm.EsCan)
            {
                lector.MotorApagado = Familia == "psa" && enMarcha == false;
                if (!lector.Saludar() && !elm.UltimaNegada) { sinSaludo = lector.MotorApagado ? "no contestó al saludo" : Familia != "psa" ? "ese saludo es para Peugeot y Citroën" : "se la saluda solo con el motor apagado y el contacto puesto"; lector.Salir(); return false; }
                if (dichas.Add(pide)) R("N", "saludó" + (lector.Presentacion.Length > 0 ? ": " + lector.Presentacion : ", y dijo que no hacía falta"));
            }
            adentro = true; return true;
        }
        string ComoAbrio() { return !lector.Pidio ? "contestó sin abrirle la charla" : "no contestaba: se le pidió abrir la charla, y " + (lector.Abierta ? "la abrió: " + lector.Presentacion : "dijo que no: " + Motivo(elm.UltimoMotivo)); }
        void Afuera()
        {
            if (!adentro) return;
            adentro = false; if (!lector.Salir()) obd.AsegurarAdaptador();
        }

        // ¿Es el airbag? Con las tablas de esta marca; si no se sabe la marca o ese número no está, con las de todas
        bool EsAirbag(string p)
        {
            if (GuionPuente.Es50(p)) return (p == pide && contesta == "7DA:F1") || presentes.Exists(delegate(string[] x) { return x[0] == p && x[1] == "7DA:F1"; });
            bool esta = false, es = false, otra = false;
            foreach (var d in ModulosDb.Todas) if (d.Pide == p) { if (d.Familia == Familia) { esta = true; es |= d.Tipo == "airbag"; } else otra |= d.Tipo == "airbag"; }
            return esta ? es : otra;
        }
        static bool Tranquila(string p) { return p.StartsWith("22F1", StringComparison.Ordinal) || p.StartsWith("1A", StringComparison.Ordinal) || p.StartsWith("19", StringComparison.Ordinal) || p.StartsWith("18", StringComparison.Ordinal); }

        static string Motivo(int m)
        {
            switch (m)
            {
                case 0x10: return "dijo que no";
                case 0x11: return "no acepta esa clase de pregunta";
                case 0x12: case 0x31: return "no tiene ese dato";
                case 0x13: return "la pregunta tiene otro largo";
                case 0x21: return "está ocupada";
                case 0x22: return "ahora no puede: falta alguna condición";
                case 0x33: return "pide una clave";
                case 0x78: return "dijo «esperá» y no llegó a contestar";
                case 0x7E: case 0x7F: return "solo lo contesta en modo taller, y esta app no lo abre";
            }
            return "dijo que no (" + m.ToString("X2") + ")";
        }

        static readonly string[] Conocidos = { "F187|número de pieza", "F188|número de programa", "F189|versión de programa", "F18A|quién la hizo", "F18B|fecha de fabricación", "F18C|número de serie", "F190|chasis", "F191|número de pieza electrónica", "F192|pieza del fabricante", "F193|versión de la pieza", "F194|programa del fabricante", "F195|versión de programa del fabricante", "F197|nombre", "F199|fecha de programación", "F19E|archivo de datos" };

        static string Letras(byte[] d, int desde)
        {
            int buenas = 0, hay = d.Length - desde; while (hay > 0 && (d[desde + hay - 1] == 0 || d[desde + hay - 1] == 0xFF || d[desde + hay - 1] == 0x20)) hay--;
            var sb = new StringBuilder(); for (int i = desde; i < desde + hay; i++) { bool b = d[i] >= 0x20 && d[i] < 0x7F; if (b) buenas++; sb.Append(b ? (char)d[i] : '.'); }
            return buenas >= 4 && buenas * 4 >= hay * 3 ? "«" + sb.ToString().Trim() + "»" : "";
        }

        // Lo que se sabe de esos datos, por PSA-RE. Falta verlo en un auto: la cuenta de los km de la programación (por 0,064) es de ahí
        static string DePsa(string pedido, byte[] d)
        {
            string x = BitConverter.ToString(d).Replace("-", "");
            if (pedido == "2180" && d.Length >= 7) return "número de pieza " + x.Substring(4, 10) + " (a probar)";
            if (pedido == "21FE" && d.Length >= 26) return "programa 98" + x.Substring(46, 6) + "80 (a probar)";
            if (pedido == "21CF" && d.Length >= 14)
            {
                int n = d[9] * 65536 + d[10] * 256 + d[11]; if (n == 0 || n == 0xFFFFFF) return "la última vez que la programaron: sin km anotados (a probar)";
                return "la última vez que la programaron: fecha " + x.Substring(12, 6) + ", " + (n * 0.064).ToString("N0", Ci) + " km, o " + n.ToString("N0", Ci) + " si no lleva la cuenta (a probar)";
            }
            return pedido.StartsWith("2187", StringComparison.Ordinal) && d.Length >= 5 ? "en qué momento apareció la falla " + Pids.Dtc(d[3], d[4]) + " (a probar)" : "";
        }

        // Qué quiere decir, si la app lo sabe. Así se ve qué lee bien, qué lee mal y qué no lee
        public string Entiende(string pedido, byte[] d)
        {
            var l = new List<string>(); string s = pedido.Substring(0, 2); int salta = Math.Min(pedido.Length / 2, d.Length);
            byte[] t = Chasis.TaparBytes(d, Vins);
            if (s == "01" && d.Length > 2)
            {
                int pid = d[1];
                if (pid % 0x20 == 0) { var tiene = new List<string>(); for (int i = 0; i < 32 && 2 + i / 8 < d.Length; i++) if ((d[2 + i / 8] & (1 << (7 - i % 8))) != 0) tiene.Add((pid + i + 1).ToString("X2")); l.Add("ofrece " + string.Join(" ", tiene.ToArray())); }
                else { var v = Pids.Decodificar(pid, Elm.Sub(d, 2, d.Length - 2), ""); if (v != null) l.Add(v.Nombre + ": " + v.Texto + (Pids.Imposible(pid, v.Valor) ? " (imposible)" : "")); }
            }
            else if (s == "03" || s == "07" || s == "0A")
            {
                var c = new List<string>(); for (int i = elm.EsCan ? 2 : 1; i + 1 < d.Length; i += 2) if (d[i] != 0 || d[i + 1] != 0) c.Add(Pids.Dtc(d[i], d[i + 1]));
                l.Add(c.Count == 0 ? "sin fallas" : string.Join(" ", c.ToArray()));
            }
            else if ((s == "18" || s == "17") && d.Length >= 2)
            {
                var c = new List<string>(); for (int i = 2; i + 2 < d.Length; i += 3) c.Add(Pids.Dtc(d[i], d[i + 1]) + " (" + d[i + 2].ToString("X2") + ")");
                l.Add(c.Count == 0 ? "sin fallas" : string.Join(" ", c.ToArray()));
            }
            else if (pedido.StartsWith("1902", StringComparison.Ordinal) && d.Length >= 3)
            {
                var c = new List<string>(); for (int i = 3; i + 3 < d.Length; i += 4) c.Add(Pids.Dtc(d[i], d[i + 1]) + "-" + d[i + 2].ToString("X2") + " (" + d[i + 3].ToString("X2") + ")");
                l.Add(c.Count == 0 ? "sin fallas" : string.Join(" ", c.ToArray()));
            }
            else
            {
                if (s == "22") foreach (var x in Conocidos) if (x.StartsWith(pedido.Substring(2) + "|", StringComparison.Ordinal)) l.Add(x.Substring(5));
                string a = s == "02" || s == "06" ? "" : Letras(t, salta); if (a.Length > 0) l.Add(a);
                if (s == "21" && Familia == "psa" && LectorModulos.EsKwp(pide)) { string q = DePsa(pedido, d); if (q.Length > 0) l.Add(q); }
            }
            if (d.Length > salta)
            {
                byte[] dato = Elm.Sub(d, salta, d.Length - salta);
                foreach (var k in ModulosDb.KmDe(Familia, obd.ChasisActual))
                {
                    if (k.Pedido != pedido || (pide.Length > 0 ? k.Pide != pide : k.Contesta != obd.EcuMotor)) continue;
                    double crudo; bool millas; double n = k.Leer(dato, out crudo, out millas);
                    l.Add(double.IsNaN(n) ? "la app esperaba acá los km (" + k.Lugar + ") y no los pudo leer" : "la app lo lee como " + n.ToString("N0", Ci) + " km (" + k.Lugar + ", " + k.Certeza + ")");
                }
                l.AddRange(BuscaKm.En(dato, 0, km));
            }
            return string.Join(" · ", l.ToArray());
        }

        // Las llaves del auto: en la carrocería de los Fiat, 21A3 es el código del inmovilizador y 21A4 los controles remotos (PSA-RE). No hacen falta para nada de esto, y las respuestas se guardan: no se preguntan
        bool DeLasLlaves(string p) { return pide == "7B0:04" && (p == "21A3" || p == "21A4"); }

        // Una pregunta. Devuelve: si · no · espera · nada · mal · llaves
        string Uno(string p, bool callada, out int motivo) { return Uno(p, callada, false, out motivo); }
        string Uno(string p, bool callada, bool muda, out int motivo)
        {
            motivo = 0; VerCorte(); if (DeLasLlaves(p)) { if (!callada) R("?", p, "no se pregunta", "", "", "son datos de las llaves del auto"); return "llaves"; }
            Estado.Hechas++;
            if (pide.Length > 0 && !adentro) throw new InvalidOperationException("Se perdió a quién se le estaba hablando.");
            var ms = pide.Length > 0 ? lector.Pedir(p, contesta) : elm.Pedir(p, elm.EsCan ? 2500 : 4000);
            if (!muda) foreach (var m in ms) R("?", p, "si" + (m.Danado || elm.UltimaDanada ? " dañada" : ""), m.Ecu, Tapado(m.Datos), Entiende(p, m.Datos));
            string como = ms.Count > 0 ? (elm.UltimaDanada ? "mal" : "si") : elm.UltimaNegada ? "no" : elm.EcusPendientes.Count > 0 ? "espera" : elm.UltimaLectura == Lectura.Nada ? "nada" : "mal";
            if ((como == "si" || como == "no") && pide.Length > 0 && !vivas.ContainsKey(pide)) vivas[pide] = p;
            if (ms.Count > 0) return como;
            if (elm.NoSeSabe) { if (!callada) R("?", p, "no se sabe", "", "", "al copiar el auto no se le preguntó"); return "nose"; }
            motivo = como == "no" || como == "espera" ? elm.UltimoMotivo : 0;
            if (!callada) R("?", p, como + (motivo > 0 ? " " + motivo.ToString("X2") : ""), "", "", como == "nada" ? "no contestó" : como == "mal" ? "no llegó bien" : Motivo(motivo));
            return como;
        }

        public bool UnaVez; string noHay = "";      // al copiar: a la que no contestó al saludo no se la saluda de nuevo por cada tanda de preguntas
        bool Lista()
        {
            if (pide.Length == 0) { obd.AsegurarAdaptador(); return true; }
            if (UnaVez && noHay == pide) return false;
            sinSaludo = ""; if (Adentro()) return true; if (sinSaludo.Length > 0) noHay = pide;
            R("X", pide, sinSaludo.Length > 0 ? sinSaludo : lector.AdaptadorNoPuede ? "este adaptador no puede hablarle a una computadora sola" : !LectorModulos.MismaForma(elm, pide) ? "este auto no usa números de esa forma" : ford2 ? "no se pudo pasar a la segunda línea de Ford" : "el adaptador no contestó bien");
            return false;
        }

        // De un rango, lo que no tiene va todo junto: si no, no se puede leer
        // A los frenos y la dirección de Peugeot y Citroën, de a muchas, solo desde 2180: es donde tienen los datos (visto en un 208 de 2016)
        bool Mejor2180(string p) { return (pide == "6AD" || pide == "6B5") && p.Length == 4 && string.CompareOrdinal(p, "2100") >= 0 && string.CompareOrdinal(p, "2180") < 0; }
        void Rango(OrdenPuente o, int va, int de)
        {
            int si = 0, seguidas = 0, mal = 0, no = 0, nada = 0, llaves = 0, nose = 0, bajas = 0; var porMotivo = new SortedDictionary<int, int>(); var malas = new List<string>(); string corte = ""; int k = 0;
            // Con qué saber si sigue ahí cuando se queda callada. Vacío: todavía no contestó nada
            string viva = pide.Length == 0 ? "0100" : vivas.ContainsKey(pide) ? vivas[pide] : "";
            for (; k < o.Pedidos.Count; k++)
            {
                Cuidar(false); string p = o.Pedidos[k]; int motivo; if (Mejor2180(p)) { bajas++; continue; }
                if (k % 8 == 0) Ver("Preguntando " + p + " (" + (k + 1) + " de " + o.Pedidos.Count + ")...", Avance(va, de, k, o.Pedidos.Count));
                string c = Uno(p, true, out motivo); if (c == "llaves") { llaves++; continue; } if (c == "nose") { nose++; continue; }
                if (c == "si") { si++; seguidas = 0; if (viva.Length == 0) viva = p; continue; }
                if (c == "no" || c == "espera") { no++; seguidas = 0; if (viva.Length == 0) viva = p; int x; if (motivo == 0x11 && no == 12 && k == 11) { porMotivo[motivo] = 12; corte = Motivo(motivo); k++; break; } porMotivo.TryGetValue(motivo, out x); porMotivo[motivo] = x + 1; if (motivo != 0x31 && motivo != 0x12 && motivo != 0x11 && malas.Count < 40) malas.Add(p + " (" + motivo.ToString("X2") + ")"); if (si == 0 && motivo == 0x11 && no >= 4 && porMotivo.Count == 1) { corte = "no acepta esa clase de pregunta"; k++; break; } continue; }
                if (c == "mal") { mal++; if (malas.Count < 40) malas.Add(p); } else nada++;
                if (++seguidas < (viva.Length == 0 ? 4 : 10)) continue;
                // Se quedó callada: ¿sigue ahí? Hay computadoras que, a lo que no tienen, no contestan nada
                if (viva.Length > 0) { string v = Uno(viva, true, true, out motivo); if (v == "si" || v == "no" || v == "espera") { seguidas = 0; continue; } }
                corte = viva.Length == 0 ? "no contesta" : "dejó de contestar"; k++; break;
            }
            var t = new List<string>(); foreach (var x in porMotivo) t.Add(x.Value + " " + Motivo(x.Key) + " (" + x.Key.ToString("X2") + ")");
            R("R", o.Pedidos[0] + "-" + o.Pedidos[o.Pedidos.Count - 1], "se preguntaron " + (k - llaves - nose - bajas), si + " contestó", string.Join(", ", t.ToArray()), nada + " sin respuesta, " + mal + " no llegaron bien" + (malas.Count > 0 ? ": " + string.Join(" ", malas.ToArray()) : "") + (bajas > 0 ? " · " + bajas + " no se preguntan: en un 208, con las de abajo de 2180 la dirección dejó de contestar unos minutos" : "") + (llaves > 0 ? " · 21A3 y 21A4 no se preguntan: son las llaves" : "") + (nose > 0 ? " · de " + nose + " no se sabe: al copiar el auto no se preguntaron" : ""), corte);
        }

        static int Avance(int va, int de, int k, int n) { return Math.Min(99, (int)((va + (n == 0 ? 0 : (double)k / n)) * 100 / Math.Max(1, de))); }

        // Corre todo. Devuelve por qué se cortó, o "" si llegó al final
        public string Correr(GuionPuente g)
        {
            string corte = ""; Estado.Trabajando = true; var ya = 0;
            try
            {
                Cuidar(true);
                if (!double.IsNaN(tension)) R("V", tension.ToString("0.0", Inv), enMarcha == null ? "no se sabe si el motor está en marcha" : enMarcha == true ? "motor en marcha" : "motor apagado");
                if (enMarcha != true && tension < Floja) R("N", "la batería está floja: convendría ponerlo en marcha un rato");
                foreach (var o in g.Ordenes) { Cuidar(false); Una(o, ya++, g.Ordenes.Count); }
            }
            catch (Terminado) { }
            catch (Cortado) { corte = PorQueCorto == null ? "lo cortó la persona" : PorQueCorto(); }
            catch (FrenoPuente ex) { corte = ex.Message; Estado.Corte = ex.Message; }
            catch (AdaptadorMudo ex) { corte = ex.Message; Estado.Corte = ex.Message; }
            catch (Exception ex) { corte = ex.Message; Estado.Corte = ex.Message; }
            finally
            {
                Estado.Pide = ""; Estado.Trabajando = false; Estado.Vuelta++;
                try { Afuera(); ford2 = sola = false; pide = contesta = ""; if (!SinAuto) obd.AsegurarAdaptador(); } catch (Exception ex) { if (corte.Length == 0) corte = ex.Message; Estado.Corte = ex.Message; }
            }
            if (corte.Length > 0) R("X", "se cortó", corte);
            return corte;
        }

        void Una(OrdenPuente o, int va, int de)
        {
            int motivo;
            if (o.Cada)
            {
                string p0 = pide, c0 = contesta; bool f0 = ford2, s0 = sola; if (!buscadas) Conocidas(va, de);
                if (presentes.Count == 0) R("X", "cada", "no contestó ninguna computadora");
                var una = new OrdenPuente { Tipo = o.Tipo, Linea = o.Linea, Texto = o.Texto }; una.Pedidos.AddRange(o.Pedidos);
                foreach (var x in presentes)
                {
                    if (EsAirbag(x[0]) && (o.Tipo != "pregunta" || o.Pedidos.Exists(delegate(string y) { return !Tranquila(y); }))) continue;
                    Afuera(); ford2 = porLaSegunda.Contains(x[0]); pide = x[0]; contesta = x[1]; sola = solas.Contains(pide); R("A", pide, contesta, x[2]); Una(una, va, de);
                }
                Afuera(); pide = p0; contesta = c0; ford2 = f0; sola = s0; return;
            }
            switch (o.Tipo)
            {
                case "motor": Afuera(); ford2 = sola = false; pide = contesta = ""; R("A", "motor"); return;
                case "a":
                    Afuera(); if (pide != o.Pide) noHay = ""; pide = o.Pide; contesta = o.Contesta; sola = o.Sola; string tipo = "";
                    foreach (var d in GuionPuente.De50) if (d[0] == pide && d[1] == contesta) tipo = d[2] + ", por la red de 50 (a probar)";
                    foreach (var d in ModulosDb.Todas) if (d.Pide == pide && d.Familia == Familia && tipo.Length == 0) tipo = ModulosDb.Nombre(d.Tipo);
                    R("A", pide, contesta, tipo.Length > 0 ? tipo : pide == "7E0" || pide == "18DA10F1" ? "Motor, según la norma" : "no está en la lista de esta marca", sola ? "se empieza la charla con ella" : ""); return;
                case "ford2":
                    Afuera(); if (Familia != "ford" && Familia != "mazda") { R("X", "linea ford2", "es solo para los Ford y los Mazda"); return; }
                    ford2 = true; R("A", "segunda línea de Ford"); return;
                case "pregunta": case "rango": case "repetir":
                    string nose = PorQueNoSeLeHabla(pide); if (nose.Length > 0) { R("X", pide, nose); return; }
                    if (pide.Length == 0 && ford2) { R("X", "linea ford2", "falta a quién: «a 720 728»"); return; }
                    if (pide.Length > 0 && EsAirbag(pide))
                    {
                        if (enMarcha != false) { R("X", pide, "es el airbag: solo con el motor apagado"); return; }
                        if (o.Tipo != "pregunta" || o.Pedidos.Exists(delegate(string x) { return !Tranquila(x); })) { R("X", pide, "es el airbag: solo se le pregunta quién es (22F1xx, 1Axx) y sus fallas (19), de a una"); return; }
                    }
                    if (GuionPuente.Es50(pide) && !Puede50()) return;
                    if (!Lista()) return;
                    if (o.Tipo == "rango") { Rango(o, va, de); return; }
                    for (int v = 0; v < o.Veces; v++)
                    {
                        if (o.Tipo == "repetir") { R("T", (v + 1).ToString(Inv), DateTime.Now.ToString("HH:mm:ss.f", Inv)); Ver("Repitiendo (" + (v + 1) + " de " + o.Veces + ")...", Avance(va, de, v, o.Veces)); }
                        foreach (var p in o.Pedidos) { Cuidar(false); if (o.Tipo == "pregunta") Ver("Preguntando " + p + "...", Avance(va, de, 0, 1)); Uno(p, false, out motivo); }
                        if (v + 1 < o.Veces) Dormir(o.Segundos);
                    }
                    return;
                case "escuchar": Escuchar(o, va, de); return;
                case "voltaje": tension = obd.MedirBateria(); R("V", double.IsNaN(tension) ? "" : tension.ToString("0.0", Inv), double.IsNaN(tension) ? "el adaptador no lo dijo" : ""); return;
                case "esperar": Ver("Esperando " + o.Segundos.ToString("0.#", Ci) + " segundos...", Avance(va, de, 0, 1)); Dormir(o.Segundos); return;
                case "km": km = o.Km; R("K", km.ToString("0", Inv), "se busca ese número en todo lo que conteste"); return;
                case "nota": R("N", o.Texto); return;
                case "terminar": if (noSeOyo) { R("N", "por estos contactos no se oye nada: no tiene sentido seguir"); throw new Terminado(); } return;
                case "decir": Estado.Dice = Estado.Dicho = o.Texto; Estado.Hablar("Claude", o.Texto); Estado.Dichos(); if (EstadoPuente.SeDespide(o.Texto)) Estado.Final = true; R("N", "se le dijo a la persona: " + o.Texto); return;
                case "listo": Listo(o, va, de); return;
                case "preguntar": Preguntar(o, va, de); return;
                case "leido": Estado.Leido(); return;
                case "cerrar": Cerrar(va, de); return;
                case "probar": Probar(o, va, de); return;
                case "comparar": Comparar(o, va, de); return;
                case "paso": Estado.Paso = o.Paso; Estado.De = o.De; Estado.Etapa = o.Texto; Estado.Vuelta++; R("N", "etapa " + o.Paso + " de " + o.De + ": " + o.Texto); return;
                case "app": foreach (var l in Resumen.Replace("\r", "").Split('\n')) if (l.Length > 0) R("I", l.TrimStart('#', ' ', '|')); if (Resumen.Length == 0) R("I", "todavía no se hizo la revisión"); return;
                case "direcciones": Conocidas(va, de); return;
            }
        }

        void Dormir(double seg)
        {
            var hasta = DateTime.UtcNow.AddSeconds(seg);
            while (DateTime.UtcNow < hasta) { VerCorte(); Thread.Sleep(Math.Max(1, Math.Min(100, (int)(hasta - DateTime.UtcNow).TotalMilliseconds))); }
        }

        // Le pide algo a la persona y espera que toque «Listo»
        void Listo(OrdenPuente o, int va, int de)
        {
            string como = Esperar(o.Texto, o.Dibujo, false, null, va, de);
            R("N", "se le pidió: " + o.Texto + " · " + (como.Length == 0 ? "no tocó «Listo» en 4 minutos" : como == "listo" ? "tocó «Listo»" : "la app lo vio sola: " + como));
            if (como.Length > 0) Cuidar(true);      // pudo haber prendido el motor
        }

        // Muestra el paso y espera. Devuelve "" si tardó de más, "listo", o qué vio la app sola
        string Esperar(string texto, string dibujo, bool soltar, string[] opciones, int va, int de)
        {
            Afuera(); var p = PasoAuto.Por(dibujo); bool solo = !soltar && p != null && p.Solo && opciones == null; string vio = "";
            Estado.Hablar("Claude", texto); Estado.Pedir(texto, dibujo, soltar, solo, opciones); Ver(solo ? "Esperando: la app se da cuenta sola..." : opciones != null ? "Esperando tu respuesta..." : "Esperando que toques «Listo»...", Avance(va, de, 0, 1));
            var hasta = DateTime.UtcNow.AddMinutes(4); var mirar = DateTime.UtcNow.AddSeconds(1.5); int bien = 0; bool aviso = false;
            while (Estado.Pide.Length > 0 && DateTime.UtcNow < hasta)
            {
                VerCorte();
                if (!solo) CuidarEsperando();
                else if (DateTime.UtcNow >= mirar)
                {
                    int ll = Llave(); bool ok = p.Id == "marcha" ? ll == 1 : ll == 0; bien = ok ? bien + 1 : 0;
                    if (bien >= 2) { vio = ll == 1 ? "motor en marcha" : "contacto puesto y motor apagado"; break; }
                    if (ll < 0 && p.Id == "apagar" && !aviso) { aviso = true; Estado.Pedir("Se cortó también el contacto. Volvé a girar la llave hasta contacto, sin arrancar.", "contacto", false, true, null); }
                    if (ll < 0) enMarcha = null;
                    mirar = DateTime.UtcNow.AddSeconds(bien > 0 ? 0.7 : 1.5); CuidarEsperando();
                }
                Thread.Sleep(80);
            }
            bool tardo = Estado.Pide.Length > 0 && vio.Length == 0; Estado.Listo(); Estado.Dice = "";
            return tardo ? "" : vio.Length > 0 ? vio : "listo";
        }

        void Preguntar(OrdenPuente o, int va, int de)
        {
            string como = Esperar(o.Texto, "", false, o.Opciones, va, de), dijo = Estado.Contesto; if (como.Length > 0 && dijo.Length > 0) Estado.Hablar("Vos", dijo);
            if (como.Length > 0 && Juntar.DeLoQueDijo(Rv, o.Texto, dijo)) { SeSupoAlgo = true; if (Anota != null) Anota("DIJO: " + (Rv.MotorDicho.Length > 0 ? "motor=" + Rv.MotorDicho.Replace(';', ',') : "") + (Rv.MotorDicho.Length > 0 && Rv.CajaManual ? ";" : "") + (Rv.CajaManual ? "caja=manual" : "")); }
            R("N", "se le preguntó: " + o.Texto + " · " + (como.Length == 0 ? "no contestó en 4 minutos" : "contestó: " + (dijo.Length == 0 ? "(nada)" : dijo)));
            Estado.Escrito(true);      // esa respuesta ya quedó acá
        }

        // Antes de despedirse: ¿quiere algo más? Si escribe, sale en la respuesta y Claude tiene que contestarle. Si no, la app cierra sola
        void Cerrar(int va, int de)
        {
            if (Siempre) { Estado.Final = true; R("N", "la charla queda abierta: la persona puede escribir cuando quiera"); return; }
            string como, dijo; Estado.Cerrando = true;
            try
            {
                como = Esperar("¿Querés preguntarle algo más a Claude antes de terminar?", "", false, new[] { SiAlgo, NoNada }, va, de); dijo = como.Length > 0 ? Estado.Contesto : "";
                if (dijo == SiAlgo) { Estado.Hablar("Vos", dijo); Estado.Escrito(true); como = Esperar("Escribile acá abajo lo que quieras preguntarle.", "", false, new string[0], va, de); dijo = como.Length > 0 ? Estado.Contesto : ""; }
            }
            finally { Estado.Cerrando = false; }
            if (dijo.Length == 0) { Estado.Final = true; R("N", "se le preguntó si quería algo más y no contestó en 4 minutos"); return; }
            Estado.Hablar("Vos", dijo, dijo != NoNada); Estado.Escrito(true);
            if (dijo == NoNada) { Estado.Cerrar = true; R("N", "no quiere preguntar nada más: la app ya se cerró sola"); return; }
            R("P", "la persona escribió", DateTime.Now.ToString("HH:mm:ss", Inv), dijo.Replace('|', '/').Replace('\r', ' ').Replace('\n', ' ')); R("N", "está esperando que le contestes: mandá «leido» y «decir» con la respuesta, y después «cerrar» otra vez");
        }
        const string SiAlgo = "Sí", NoNada = "No, terminamos";

        // Escucha antes, mientras lo hace y después de dejar de hacerlo, y se queda con lo que fue y volvió
        void Probar(OrdenPuente o, int va, int de)
        {
            Afuera(); var p = PasoAuto.Por(o.Dibujo); string nombre = p.Id == "otra" ? o.Texto : p.Nombre;
            if (Escucha == null || Escucha.Principal == null) { R("N", "primero se escucha todo, para saber qué manda el auto"); Escuchar(new OrdenPuente { Tipo = "escuchar" }, va, de); }
            if (Escucha == null || Escucha.Principal == null) { R("X", "probar " + p.Id, "por estos contactos no se oye nada"); return; }
            var ap = new Aprendizaje { Accion = new AccionAuto { Id = p.Id, Nombre = nombre, Datos = p.Datos }, Familia = Familia };
            for (int i = 0; i < 3; i++)
            {
                if (i > 0 && Esperar(i == 1 ? o.Texto : p.Soltar, p.Id, i == 2, null, va, de).Length == 0) { R("X", "probar " + p.Id, "la persona no llegó a hacerlo"); return; }
                string que = i == 0 ? "Escuchando antes de empezar..." : i == 1 ? "Escuchando. Dejalo así..." : "Escuchando una vez más...";
                Ver(que, Avance(va, de, i, 3)); ap.Pasos[i] = obd.EscucharPaso(Escucha.Principal, Cortar, delegate(string s, int n) { Ver(que, Avance(va, de, i * 100 + n, 300)); }); VerCorte();
            }
            Estado.Hechas++; ap.Comparar(); R("N", "se probó: " + nombre + " · " + (ap.Cambios.Count == 0 ? "no cambió nada que después volviera" : ap.Cambios.Count + " cambios"));
            foreach (var t in ap.Traducidos) R("C", t, ap.Acerto ? "confirmado" : "a probar");
            int van = 0; foreach (var c in ap.Cambios) { if (van++ == 12) { R("N", "y " + (ap.Cambios.Count - 12) + " más"); break; } R("B", p.Id, c.Id, c.Byte.ToString(Inv), c.Antes.ToString("X2"), c.Durante.ToString("X2"), "bits " + c.Cuales.ToString("X2")); }
            Cuidar(true);
        }

        // Lee varias veces lo que da la norma y lo que pasa por la red, y busca qué mensajes se mueven igual: así aparecen solas las vueltas, la temperatura o el acelerador.
        // La idea es de los programas que descifran redes comparando con lo ya conocido; las cuentas están hechas acá
        static readonly int[] ParaComparar = { 0x0C, 0x0D, 0x05, 0x04, 0x11, 0x0B, 0x0F, 0x10 };
        static readonly double[] CuantoMueve = { 400, 8, 5, 8, 4, 6, 4, 2 };      // con menos que esto no alcanza para comparar
        void Comparar(OrdenPuente o, int va, int de)
        {
            Afuera(); if (Escucha == null || Escucha.Principal == null) Escuchar(new OrdenPuente { Tipo = "escuchar" }, va, de);
            if (Escucha == null || Escucha.Principal == null) { R("X", "comparar", "por estos contactos no se oye nada"); return; }
            var pids = new List<int>(); foreach (int x in ParaComparar) if (obd.Soporta(x)) pids.Add(x);
            var norma = new List<double[]>(); var red = new List<CapturaRed>();
            for (int v = 0; v < o.Veces; v++)
            {
                Cuidar(false); Ver("Comparando (" + (v + 1) + " de " + o.Veces + ")...", Avance(va, de, v, o.Veces));
                double[] a = Medir(pids); var c = obd.EscucharPaso(Escucha.Principal, Cortar, null); VerCorte(); double[] b = Medir(pids);
                for (int i = 0; i < a.Length; i++) a[i] = double.IsNaN(a[i]) ? b[i] : double.IsNaN(b[i]) ? a[i] : (a[i] + b[i]) / 2;      // se midió antes y después de escuchar
                norma.Add(a); red.Add(c); Estado.Hechas += pids.Count * 2;
            }
            int hallo = 0;
            for (int i = 0; i < pids.Count; i++)
            {
                var y = new double[norma.Count]; for (int v = 0; v < y.Length; v++) y[v] = norma[v][i]; string nombre = Pids.Tabla[pids[i]].Nombre;
                double min = double.MaxValue, max = double.MinValue; foreach (double q in y) if (!double.IsNaN(q)) { min = Math.Min(min, q); max = Math.Max(max, q); }
                if (!(max - min >= CuantoMueve[Array.IndexOf(ParaComparar, pids[i])])) { R("N", nombre + ": casi no cambió, no se puede comparar"); continue; }
                var l = Parecidos(y, red); int van = 0; foreach (var x in l) { if (van++ == 4) break; hallo++; R("M", x[0], x[1], nombre, x[2], x[3], Escucha.Familia.Length > 0 && MensajesDb.De(Familia, Escucha.Principal.Red).Exists(delegate(SenalRed s) { return s.Id == x[0]; }) ? "ese mensaje ya se conoce" : ""); }
                if (l.Count == 0) R("N", nombre + ": ningún mensaje se movió igual");
            }
            R("N", "se comparó " + o.Veces + " veces: " + hallo + " parecidos"); Cuidar(true);
        }
        double[] Medir(List<int> pids) { var r = new double[pids.Count]; for (int i = 0; i < r.Length; i++) { VerCorte(); var v = obd.LeerPidMotor(pids[i]); r[i] = v == null ? double.NaN : v.Valor; } return r; }

        // Los lugares de los mensajes que siguen a esos valores: id, dónde, la cuenta y qué tan parecido. Del más parecido al menos
        public static List<string[]> Parecidos(double[] y, List<CapturaRed> red)
        {
            var r = new List<KeyValuePair<double, string[]>>(); if (red.Count == 0) return new List<string[]>();
            foreach (var id in new List<string>(red[0].Mensajes.Keys))
            {
                int largo = red[0].Mensajes[id].Largo; if (red.Exists(delegate(CapturaRed c) { var m = c.De(id); return m == null || m.Largo != largo; })) continue;
                var mejor = new KeyValuePair<double, string[]>(0, null);
                for (int n = 1; n <= 2; n++) for (int i = 0; i + n <= largo; i++) for (int alReves = 0; alReves < n; alReves++)
                {
                    var xs = new List<double>(); var ys = new List<double>(); var distintos = new HashSet<double>(); double suma = 0;
                    for (int v = 0; v < y.Length; v++)
                    {
                        if (double.IsNaN(y[v])) continue; var m = red[v].De(id); double p = Numero(m.Primero, i, n, alReves), u = Numero(m.Ultimo, i, n, alReves); suma += Math.Abs(p - u);
                        xs.Add((p + u) / 2); ys.Add(y[v]); distintos.Add((p + u) / 2);
                    }
                    if (xs.Count < 5 || distintos.Count < 4) continue;
                    double mx = 0, my = 0; for (int k = 0; k < xs.Count; k++) { mx += xs[k] / xs.Count; my += ys[k] / xs.Count; }
                    double sxy = 0, sxx = 0, syy = 0; for (int k = 0; k < xs.Count; k++) { sxy += (xs[k] - mx) * (ys[k] - my); sxx += (xs[k] - mx) * (xs[k] - mx); syy += (ys[k] - my) * (ys[k] - my); }
                    if (sxx == 0 || syy == 0) continue; double pareja = sxy / Math.Sqrt(sxx * syy), por = sxy / sxx, mas = my - por * mx;
                    if (Math.Abs(pareja) < 0.985 || (n == 2 && Math.Abs(pareja) <= mejor.Key + 0.0005 && 1 - pareja * pareja >= 0.2 * (1 - mejor.Key * mejor.Key))) continue;      // con dos bytes tiene que ser mejor que con uno solo: errar bastante menos
                    if (Math.Abs(pareja) > mejor.Key) mejor = new KeyValuePair<double, string[]>(Math.Abs(pareja), new[] { id, n == 1 ? "byte " + (i + 1) : "bytes " + (i + 1) + " y " + (i + 2) + (alReves == 1 ? ", al revés" : ""), "×" + por.ToString("0.#####", Inv) + (mas < 0 ? " −" : " +") + Math.Abs(mas).ToString("0.##", Inv), "parecido " + (pareja * 100).ToString("0.0", Inv) + " %" });
                }
                if (mejor.Value != null) r.Add(mejor);
            }
            r.Sort(delegate(KeyValuePair<double, string[]> a, KeyValuePair<double, string[]> b) { return b.Key.CompareTo(a.Key); });
            var s = new List<string[]>(); foreach (var x in r) s.Add(x.Value); return s;
        }
        static double Numero(byte[] d, int i, int n, int alReves) { return n == 1 ? d[i] : alReves == 1 ? d[i + 1] * 256 + d[i] : d[i] * 256 + d[i + 1]; }

        readonly HashSet<string> solas = new HashSet<string>();      // en la línea vieja, las que contestaron al empezar la charla con ellas

        // A la red de 50 se le habla nada más que si en esta conexión se la oyó, y con el motor apagado
        bool Puede50()
        {
            if (Familia != "fiat") { R("X", pide, "esa red es de los Fiat"); return false; }
            if (enMarcha != false) { R("X", pide, "por la red de 50 se pregunta solo con el motor apagado y el contacto puesto"); return false; }
            if (oyo50 == null)
            {
                Afuera(); obd.AsegurarAdaptador(); var y = new Oyente(obd) { Cortar = Cortar }; oyo50 = false;
                try { if (y.Entrar(RedAuto.Por("50"))) { var c = y.Todo(1500, null, null); oyo50 = c.Mensajes.Count >= 3 && c.Raras * 10 <= c.Total; } }
                finally { y.Salir(); }
                R("N", oyo50 == true ? "se oye la red de 50: se le puede preguntar" : "no se oye la red de 50: no se le pregunta");
            }
            if (oyo50 != true) { R("X", pide, "por 6 y 14 no se oyó la red de 50"); return false; }
            return true;
        }
        bool? oyo50;
        public Action<string> Anota;      // para dejarlo escrito en la lectura
        public bool SeSupoAlgo;      // la persona contestó algo del auto que va en el informe

        // A las computadoras que se conocen de esta marca, y a las que la norma reserva
        void Conocidas(int va, int de)
        {
            Afuera(); if (!elm.EsCan) { ConocidasViejas(va, de); return; }
            // Primero se escucha: a un número que el auto usa para hablar solo no se le pregunta nada. Los de avisar una falla salen solo cuando hay una, y por eso además está NoTocar
            if (!elm.Es29Bits && Escucha == null) { R("N", "primero se escucha, para saber qué números usa el auto para hablar solo"); Escuchar(new OrdenPuente { Tipo = "escuchar" }, va, de); }
            string p0 = pide, c0 = contesta; bool f0 = ford2; var l = new List<string[]>(); buscadas = true;      // después de «linea ford2» se buscan por los contactos 3 y 11
            foreach (var d in ModulosDb.De(Familia, obd.ChasisActual)) if (LectorModulos.MismaForma(elm, d.Pide) && !l.Exists(delegate(string[] x) { return x[0] == d.Pide; })) l.Add(new[] { d.Pide, d.Contesta, ModulosDb.Nombre(d.Tipo), d.Tipo });
            if (ford2) { l.RemoveAll(delegate(string[] x) { return x[0].StartsWith("7E", StringComparison.Ordinal) || vivas.ContainsKey(x[0]); }); R("A", "segunda línea de Ford"); }
            else if (elm.EsCan && !elm.Es29Bits) for (int i = 0; i < 8; i++) { string x = "7E" + i; if (!l.Exists(delegate(string[] y) { return y[0] == x; })) l.Add(new[] { x, GuionPuente.ConQueContesta(x), i == 0 ? "Motor" : i == 1 ? "suele ser la caja" : "", "" }); }
            int listas = l.Count;
            for (int i = 0; i < l.Count; i++)
            {
                Cuidar(false); var d = l[i]; pide = d[0]; contesta = d[1]; Ver("Buscando computadoras (" + Math.Min(i + 1, listas) + " de " + listas + ")...", Avance(va, de, i, l.Count));
                string nose = PorQueNoSeLeHabla(pide); if (nose.Length > 0) { R("D", pide, contesta, "no se le preguntó", d[2], nose); continue; }
                // Peugeot y Citroën: las 7xx salen por 6 y 14 solo en los nuevos. Si la carrocería no contestó por ahí, las demás tampoco están
                if (Familia == "psa" && pide[0] == '7' && pide[1] != 'E' && pide != "752" && !vivas.ContainsKey("752")) { R("D", pide, contesta, "no se le preguntó", d[2], "va por otros contactos del enchufe, como la carrocería, que no contestó"); continue; }
                if (EsAirbag(pide) && enMarcha != false) { R("D", pide, contesta, "no se le preguntó", d[2], "solo con el motor apagado"); continue; }
                if (!Lista()) { if (lector.AdaptadorNoPuede) break; continue; }
                Estado.Hechas++; string como = "22F190"; var ms = lector.Pedir(como, contesta); bool esta = ms.Count > 0 || elm.UltimaNegada || elm.EcusPendientes.Count > 0;
                if (ms.Count == 0 && Familia == "psa" && LectorModulos.EsKwp(pide))
                {
                    // En los Peugeot y Citroën de antes, estas hablan otro idioma: se prueba así, y si no, saludándola. Hay motores que dicen que no a todo hasta que se los saluda
                    como = "2180"; ms = lector.Pedir(como, contesta); esta |= ms.Count > 0 || elm.UltimaNegada; lector.MotorApagado = enMarcha == false;
                    if (ms.Count == 0 && lector.Saludar()) { esta = true; solas.Add(pide); ms = lector.Pedir(como, contesta); }
                }
                if (esta) { Esta(d[0], d[1], d[2]); vivas[pide] = como; if (ford2) porLaSegunda.Add(pide); }
                // Recién apagado el motor alguna tarda en contestar (los frenos de una Ranger): a las que tienen todos los autos se les pregunta otra vez al final
                else if (i < listas && LasDemas.EsDeSiempre(d[3]) && elm.UltimaLectura == Lectura.Nada && Familia != "psa") { l.Add(d); Afuera(); continue; }
                R("D", pide, contesta, esta ? "está" : elm.UltimaLectura == Lectura.Nada ? "no contesta" : "no llegó bien", d[2], ms.Count > 0 ? Tapado(ms[0].Datos) + " " + Letras(Chasis.TaparBytes(ms[0].Datos, Vins), como.Length / 2) + (como == "2180" ? " · " + DePsa(como, ms[0].Datos) : "") + (solas.Contains(pide) ? " · contesta después de saludarla: «a " + pide + " sola»" : "") : esta ? Motivo(elm.UltimoMotivo) : "");
                Afuera();
            }
            Afuera(); pide = p0; contesta = c0; ford2 = f0;
        }

        // En la línea vieja se saluda a cada una por separado, en los números que la norma reserva. Y en los Fiat, a las de la red de 50
        static readonly string[][] Viejas = { new[] { "10", "Motor" }, new[] { "11", "Motor" }, new[] { "18", "Caja" }, new[] { "28", "Frenos (ABS)" }, new[] { "29", "Frenos (ABS)" }, new[] { "30", "Dirección" }, new[] { "40", "Carrocería" }, new[] { "60", "Tablero" } };
        void ConocidasViejas(int va, int de)
        {
            string p0 = pide, c0 = contesta; bool s0 = sola; buscadas = true; int i = 0;
            if (elm.Protocolo == 4 || elm.Protocolo == 5) foreach (var x in Viejas)
            {
                VerCorte(); string p = "81" + x[0] + "F1"; Ver("Saludando a cada computadora (" + ++i + " de " + Viejas.Length + ")...", Avance(va, de, i, Viejas.Length + 2)); Estado.Hechas++;
                bool esta = lector.EntrarSola(p, x[0]); string dio = "";
                if (esta) { var ms = lector.Pedir("1A80", x[0]); dio = ms.Count > 0 ? Tapado(ms[0].Datos) + " " + Letras(Chasis.TaparBytes(ms[0].Datos, Vins), 2) : elm.UltimaNegada ? Motivo(elm.UltimoMotivo) : "saludó, pero a 1A80 no contestó"; if (lector.Claves.Length > 0) dio += " · se presentó con " + lector.Claves; }
                R("D", p, x[0], esta ? "está" : "no contesta", x[1], dio); if (esta) { solas.Add(p); Esta(p, x[0], x[1]); vivas[p] = "1A80"; }
            }
            if (!lector.Salir()) obd.AsegurarAdaptador(); Cuidar(false);      // recién al final se vuelve con el motor: cada vuelta lleva varios segundos callados
            if (Familia == "fiat")
            {
                pide = GuionPuente.De50[0][0];
                if (Puede50()) foreach (var x in GuionPuente.De50)
                {
                    Cuidar(false); pide = x[0]; contesta = x[1]; sola = false; Ver("Buscando el tablero y la carrocería...", Avance(va, de, i, Viejas.Length + 2)); if (!Lista()) continue;
                    Estado.Hechas++; var ms = lector.Pedir("1A80", contesta); bool esta = ms.Count > 0 || elm.UltimaNegada || elm.EcusPendientes.Count > 0; string como = "1A80";
                    lector.MotorApagado = enMarcha == false;
                    if (!esta && lector.AbrirCharla("2121"))
                    {
                        esta = true; if (lector.Pidio) { solas.Add(pide); if (dichas.Add(pide)) R("N", pide + ": " + ComoAbrio()); }
                        ms = lector.Pedir("1A80", contesta); if (ms.Count == 0 && !elm.UltimaNegada) como = "2121";
                    }
                    R("D", pide, contesta, esta ? "está" : elm.UltimaLectura == Lectura.Nada ? "no contesta" : "no llegó bien", x[2], ms.Count > 0 ? Tapado(ms[0].Datos) + " " + Letras(Chasis.TaparBytes(ms[0].Datos, Vins), 2) : !esta ? "" : como == "1A80" ? Motivo(elm.UltimoMotivo) : "a 1A80 no contestó");
                    if (esta) { Esta(pide, contesta, x[2]); vivas[pide] = como; } Afuera();
                }
            }
            Afuera(); pide = p0; contesta = c0; sola = s0;
        }

        readonly HashSet<string> porLaSegunda = new HashSet<string>();      // las que contestaron por los contactos 3 y 11
        readonly Dictionary<string, string> vivas = new Dictionary<string, string>();      // de cada una, algo que ya contestó
        void Esta(string p, string c, string que) { vivas[p] = "22F190"; if (!presentes.Exists(delegate(string[] x) { return x[0] == p; })) presentes.Add(new[] { p, c, que }); }

        static int AnioDe(Revision rv) { int n = 0; if (rv != null) int.TryParse(rv.Auto.Anio.Length > 0 ? rv.Auto.Anio : rv.AnioModelo, out n); return n; }
        void Escuchar(OrdenPuente o, int va, int de)
        {
            Afuera(); var caps = new List<CapturaRed>(); string mal = "";
            if (o.Ids.Count == 0 && ford2)
            {
                string red = "3y11-" + obd.VelocidadDeLaSegunda(); var rd = RedAuto.Por(red); Ver("Escuchando por los contactos 3 y 11...", Avance(va, de, 0, 1));
                if (rd == null) mal = "por los contactos 3 y 11 no se oye nada"; else { var y = new Oyente(obd, true) { Cortar = Cortar }; try { if (!y.Entrar(rd)) mal = "este adaptador no puede escuchar esa línea"; else { var cp = y.Todo(Oyente.PorTanda, null, delegate(int i, int n) { Ver("Escuchando por los contactos 3 y 11...", Avance(va, de, i, n)); }); caps.Add(cp); if (cp.Mensajes.Count == 0) mal = "no se oyó ninguno"; } } finally { string s = y.Salir(); if (s.Length > 0) mal = s; } VerCorte(); }
            }
            else if (o.Ids.Count == 0)
            {
                var e = obd.Escuchar(Familia, Cortar, delegate(string s, int n) { Ver(s, Avance(va, de, n, 100)); });
                VerCorte(); if (e.Estado == "ok" || Escucha == null) Escucha = e; if (Rv != null) e.Es(Rv); caps.AddRange(e.Capturas); if (e.Estado != "ok" || e.Porque.Length > 0) mal = e.Titulo + (e.Porque.Length > 0 ? ". " + e.Porque : "");
            }
            else
            {
                obd.AsegurarAdaptador(); var y = new Oyente(obd) { Cortar = Cortar }; Ver("Escuchando " + string.Join(" ", o.Ids.ToArray()) + "...", Avance(va, de, 0, 1));
                try { if (!y.Entrar(RedAuto.Por(o.Red))) mal = "este adaptador no puede escuchar esa línea"; else { var c = y.Estos(o.Ids, (int)(o.Segundos * 1000)); caps.Add(c); if (c.Mensajes.Count == 0) mal = "no se oyó ninguno"; } }
                finally { string s = y.Salir(); if (s.Length > 0) mal = s; }
            }
            foreach (var c in caps)
            {
                R("E", c.Red, c.Mensajes.Count + " mensajes distintos", c.Total + " en total", c.Segundos.ToString("0.0", Inv) + " s", c.Llenos > 0 ? "el adaptador se llenó " + c.Llenos + " veces" : "");
                foreach (var m in c.Mensajes.Values)
                {
                    oidos.Add(m.Id); if (m.Ultimo == null) continue;
                    var bits = new byte[m.Largo]; for (int i = 0; i < m.Largo; i++) bits[i] = (byte)~m.Fijos(i);
                    bool chasis = Familia == "psa" && m.Id == "4B2"; string a = chasis ? "(parte del chasis)" : Tapado(m.Primero), b = chasis ? "(parte del chasis)" : Tapado(m.Ultimo);
                    R("L", c.Red, m.Id, m.Veces.ToString(Inv), m.Largo.ToString(Inv), a, b, (m.HayMas ? "más de " : "") + m.Valores.Count, Hx(bits), chasis ? "" : string.Join(" · ", BuscaKm.En(m.Ultimo, 0, km).ToArray()));
                }
                foreach (var d in MensajesDb.Traducir(c, Familia, Rv == null ? "" : Rv.Auto.Modelo, AnioDe(Rv))) R("=", c.Red, d.Id, d.Nombre, d.Texto, d.Confirmada ? "confirmado" : "a probar");
            }
            noSeOyo = !caps.Exists(delegate(CapturaRed c) { return c.Mensajes.Count > 0; });
            if (mal.Length > 0) R("X", "escuchar", mal);
            Cuidar(true);
        }
    }

    // La carpeta por donde se pasan las preguntas y las respuestas. El que pregunta deja un archivo en «pedidos»; la app deja otro con el mismo nombre en «respuestas»
    public class BuzonPuente
    {
        public static string Carpeta = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "McKay CarScan", "Puente");
        public static string Donde { get { return "Documentos, McKay CarScan, Puente"; } }
        static readonly UTF8Encoding Utf = new UTF8Encoding(true);
        static readonly Regex Nombre = new Regex(@"^[0-9A-Za-z][0-9A-Za-z_\-]{0,39}\.txt$");
        const int MaxLetras = 200000;

        public readonly string Base;
        readonly Dictionary<string, string> hechos = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase), quietos = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        public BuzonPuente(string carpeta) { Base = carpeta; }
        string En(string sub, string n) { return Path.Combine(Path.Combine(Base, sub), n); }

        // Guarda lo de la vez pasada aparte. Lo que quedó sin contestar de hoy se deja: puede que las preguntas ya estén esperando
        public void Empezar(string leeme)
        {
            foreach (var d in new[] { "pedidos", "respuestas", "hechos" }) Directory.CreateDirectory(Path.Combine(Base, d));
            var mover = new List<string[]>();
            foreach (var f in Directory.GetFiles(Path.Combine(Base, "respuestas"))) mover.Add(new[] { f, "respuestas" });
            foreach (var f in Directory.GetFiles(Path.Combine(Base, "pedidos"))) if (File.Exists(En("respuestas", Path.GetFileName(f))) || (DateTime.Now - File.GetLastWriteTime(f)).TotalHours > 12) mover.Add(new[] { f, "pedidos" });
            if (mover.Count > 0)
            {
                string b = Path.Combine(Path.Combine(Base, "hechos"), DateTime.Now.ToString("yyyy-MM-dd HH.mm.ss", CultureInfo.InvariantCulture)), a = b;
                for (int i = 2; Directory.Exists(a); i++) a = b + " (" + i + ")";      // dos veces en el mismo segundo: cada una en la suya
                foreach (var m in mover) try { Directory.CreateDirectory(Path.Combine(a, m[1])); File.Move(m[0], Path.Combine(Path.Combine(a, m[1]), Path.GetFileName(m[0]))); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            }
            if (!string.IsNullOrEmpty(leeme)) Escribir(Path.Combine(Base, "LEEME.txt"), leeme);
        }

        // Se escribe al costado y se le cambia el nombre: el que lee nunca lo encuentra por la mitad
        static bool Escribir(string ruta, string texto)
        {
            string t = ruta + ".tmp";
            for (int i = 0; i < 4; i++)
            {
                try { File.WriteAllText(t, texto, Utf); if (File.Exists(ruta)) File.Delete(ruta); File.Move(t, ruta); return true; }
                catch (IOException) { } catch (UnauthorizedAccessException) { }
                Thread.Sleep(60);
            }
            return false;
        }

        // El próximo pedido sin contestar, o null. Se espera a que el archivo deje de crecer
        public string Siguiente(out string texto)
        {
            texto = "";
            string[] fs; try { fs = Directory.GetFiles(Path.Combine(Base, "pedidos"), "*.txt"); } catch (IOException) { return null; } catch (UnauthorizedAccessException) { return null; }
            Array.Sort(fs, StringComparer.OrdinalIgnoreCase);
            foreach (var f in fs)
            {
                string n = Path.GetFileName(f), sello, antes; if (!Nombre.IsMatch(n)) continue;
                try
                {
                    var i = new FileInfo(f); sello = i.Length + "/" + i.LastWriteTimeUtc.Ticks;
                    if (hechos.TryGetValue(n, out antes) && antes == sello) continue;
                    if (!quietos.TryGetValue(n, out antes) || antes != sello) { quietos[n] = sello; return null; }      // recién llega: se mira de nuevo en un rato
                    if (i.Length > MaxLetras) { hechos[n] = sello; Responder(n, "X | no se corrió | el archivo es demasiado largo\r\n"); continue; }
                    texto = File.ReadAllText(f, Encoding.UTF8); hechos[n] = sello; return n;
                }
                catch (IOException) { return null; } catch (UnauthorizedAccessException) { return null; }
            }
            return null;
        }

        // Lo que se pega a mano, y las preguntas ya preparadas, entran por el mismo lugar
        public string Dejar(string comienzo, string texto)
        {
            try { Directory.CreateDirectory(Path.Combine(Base, "pedidos")); } catch (IOException) { return ""; } catch (UnauthorizedAccessException) { return ""; }
            for (int i = 1; i < 1000; i++) { string n = comienzo + "-" + i.ToString("000", CultureInfo.InvariantCulture) + ".txt"; if (File.Exists(En("pedidos", n)) || File.Exists(En("respuestas", n))) continue; return Escribir(En("pedidos", n), texto.Replace("\r\n", "\n").Replace("\n", "\r\n")) ? n : ""; }
            return "";
        }

        public string Responder(string n, string texto) { string r = En("respuestas", n); Escribir(r, texto); try { File.Delete(r.Substring(0, r.Length - 4) + ".parcial"); } catch (IOException) { } catch (UnauthorizedAccessException) { } return r; }
        public void Parcial(string n, string texto) { try { File.WriteAllText(En("respuestas", Path.GetFileNameWithoutExtension(n) + ".parcial"), texto, Utf); } catch (IOException) { } catch (UnauthorizedAccessException) { } }
        public void Estado(string texto) { Escribir(Path.Combine(Base, "estado.txt"), texto); }
        public bool Informe(string texto) { return Escribir(Path.Combine(Base, "informe.txt"), texto); }
    }

    public partial class Sesion
    {
        public EstadoPuente Puente = new EstadoPuente();
        BuzonPuente buzon;
        public const int MinutosSinPreguntas = 15;

        // Deja un pedido para el puente que está abierto. Devuelve "" o por qué no se puede. El nombre que le tocó queda en PuenteDejado
        public string PuenteDejado = "";
        public string PuenteDejar(string comienzo, string texto)
        {
            var g = GuionPuente.Leer(texto, GuionPuente.LargoDecir, FamiliaDelAuto); if (g.Mal.Count > 0) return string.Join("\n", g.Mal.ToArray());
            if (buzon == null || !Puente.Prendido) return "Primero tocá «Empezar».";
            PuenteDejado = buzon.Dejar(comienzo, texto); return PuenteDejado.Length > 0 ? "" : "No se pudo escribir en la carpeta.";
        }

        // Lo que la persona escribe en la app. Si hay una pregunta abierta esperando, es la respuesta. Claude lo ve en estado.txt y en la próxima respuesta
        public void PuenteEscribir(string texto)
        {
            texto = (texto ?? "").Trim(); if (texto.Length == 0) return; if (texto.Length > 500) texto = texto.Substring(0, 500);
            var st = Puente; if (st.Pide.Length > 0 && (st.Libre || st.Cerrando)) { st.Contestar(texto); return; }
            st.Hablar("Vos", texto, true); Registrador.Nota("PUENTE: escribió la persona");
        }

        public List<GuionPreparado> GuionesPara(string carpeta) { return GuionPreparado.Todos(carpeta).FindAll(delegate(GuionPreparado g) { return Obd != null && g.Sirve(FamiliaDelAuto, Obd.Elm.EsCan); }); }

        static string ProtocoloCorto(Elm e) { return e.EsCan ? "CAN, números " + (e.Es29Bits ? "largos" : "cortos") : "línea vieja (K)"; }

        // Abre el puente: espera preguntas en la carpeta y se las hace al auto, hasta que la persona lo corta
        public Tarea PuenteAbrir(string carpeta, string leeme)
        {
            var st = new EstadoPuente { Carpeta = carpeta }; Puente = st; var bz = new BuzonPuente(carpeta); buzon = bz;
            return Tarea.Iniciar(delegate(Tarea t)
            {
                ExigirAdaptador(); CharlaCerrar(8000);      // las dos usan la misma carpeta: queda una sola
                if (Obd.EsRegistro) throw new Exception("Esto es una lectura guardada: para preguntarle cosas hace falta el auto enchufado.");
                Energia.NoSuspender();
                lock (this)
                {
                    var rv = Ultima; var virt = Obd.Elm.Canal is CanalRegistrado ? ((CanalRegistrado)Obd.Elm.Canal).Dentro as CanalVirtual : null;
                    bool quieto = virt != null && virt.Auto.Quieto; if (virt != null) virt.Auto.Quieto = true;      // el auto virtual no arranca solo en el medio
                    var c = NuevoCorredor(st, rv);
                    var guarda = new CharlaEnMemoria(st); var latido = DateTime.MinValue; string ahora = "", ultimo = ""; StringBuilder sb = null; int pct = 0;
                    Action<bool> latir = delegate(bool ya)
                    {
                        if (!ya && (DateTime.UtcNow - latido).TotalSeconds < 2) return; latido = DateTime.UtcNow;
                        bz.Estado(EstadoTexto(c, rv, ahora, pct, ultimo, st)); guarda.Mirar(this, false); if (sb != null && ahora.Length > 0) bz.Parcial(ahora, sb.ToString());
                    };
                    c.Cortar = delegate { latir(false); return t.Cancelada; };
                    c.Avisar = delegate(string s, int p) { pct = p; t.Avisar(s, p); latir(false); };
                    c.Escribir = delegate(string l) { if (sb != null) sb.Append(l).Append("\r\n"); };
                    try
                    {
                        bz.Empezar(leeme); st.Prendido = true; st.Empezo = DateTime.UtcNow; Registrador.Nota("PUENTE: abierto");
                        t.Avisar("Mirando que el auto esté parado...", 0); c.Cuidar(true);
                        var ultima = DateTime.UtcNow;
                        while (!t.Cancelada)
                        {
                            st.Haciendo = ""; string texto, n = bz.Siguiente(out texto);
                            if (n == null)
                            {
                                c.CuidarEsperando(); latir(false); t.Avisar("Esperando preguntas...", 0);
                                if ((DateTime.UtcNow - ultima).TotalMinutes >= MinutosSinPreguntas) throw new FrenoPuente("Pasaron " + MinutosSinPreguntas + " minutos sin preguntas nuevas. Se cortó para no gastar la batería.");
                                Thread.Sleep(250); continue;
                            }
                            if (n != PuenteDejado) { st.Leido(); st.Final = false; }      // si manda algo, es que está mirando. Lo pegado a mano y las listas no son de Claude
                            ahora = n; pct = 0; sb = new StringBuilder(); var reloj = System.Diagnostics.Stopwatch.StartNew(); int antes = st.Hechas;
                            sb.Append("# McKay CarScan " + Registrador.Version + " · respuestas a " + n + "\r\n# auto | " + AutoTexto(rv) + "\r\n# marca | " + c.Familia + "\r\n# chasis | " + (rv != null && rv.Vin.Length == 17 ? rv.Vin.Substring(0, 10) + "0000000" : "") + "\r\n# línea | " + ProtocoloCorto(Obd.Elm) + " · " + Obd.Elm.ProtocoloTexto + "\r\n# empezó | " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) + (rv != null && rv.EsSimulado || virt != null ? "\r\n# AUTO VIRTUAL: datos simulados" : "") + "\r\n");
                            Action anotar = delegate { foreach (var m in st.Escrito(true)) sb.Append("P | la persona escribió | " + m.Hora.ToString("HH:mm:ss", CultureInfo.InvariantCulture) + " | " + m.Texto.Replace('|', '/').Replace('\r', ' ').Replace('\n', ' ') + "\r\n"); };
                            anotar();
                            Registrador.Nota("PUENTE: " + n); st.Anotar("# " + n); string corte;
                            var g = GuionPuente.Leer(texto, GuionPuente.LargoDecir, c.Familia);
                            if (g.Mal.Count > 0) { corte = "no se corrió"; foreach (var m in g.Mal) { sb.Append("X | no se corrió | " + m + "\r\n"); st.Anotar("X | " + m); } }
                            else corte = c.Correr(g);
                            anotar(); sb.Append("# terminó | " + DateTime.Now.ToString("HH:mm:ss", CultureInfo.InvariantCulture) + " | " + (corte.Length == 0 ? "bien" : corte) + " | " + (st.Hechas - antes) + " preguntas en " + (int)reloj.Elapsed.TotalSeconds + " s\r\n");
                            string dijo = sb.ToString(); st.Ultima = bz.Responder(n, dijo); PreguntasAMemoria(n, texto, dijo); ultimo = n; ahora = ""; sb = null; st.Respuestas++; ultima = DateTime.UtcNow; st.Dice = ""; st.Contestada = DateTime.UtcNow; st.Vuelta++;
                            if (c.Escucha != null && c.Escucha != Escucha) { Escucha = c.Escucha; AnotarOido(Escucha); }
                            SumarDeLaCharla(c, st.Empezo.ToLocalTime()); CopiarRegistro(); GuardarLectura(Ultima); GuardarSola(); CharlaALaCopia(false); latir(true);
                            if (st.Corte.Length > 0) throw new FrenoPuente(st.Corte);
                            if (st.Cerrar) break;
                        }
                    }
                    catch (FrenoPuente ex) { st.Corte = ex.Message; }
                    finally
                    {
                        st.Prendido = false; st.Trabajando = false; st.Haciendo = ""; st.Pide = ""; Registrador.Nota("PUENTE: cerrado" + (st.Corte.Length > 0 ? " · " + st.Corte : ""));
                        try { latir(true); } catch (Exception) { }
                        if (virt != null) virt.Auto.Quieto = quieto;
                        CopiarRegistro(); GuardarLectura(Ultima); GuardarSola(); CharlaALaCopia(true); guarda.Mirar(this, true);
                    }
                    return st;
                }
            });
        }

        static string AutoTexto(Revision rv) { return rv == null ? "sin revisar" : rv.Auto.Reconocido ? rv.Auto.Titulo : (rv.Marca + " " + rv.AnioModelo).Trim() + " (modelo sin reconocer)"; }

        string EstadoTexto(CorredorPuente c, Revision rv, string ahora, int pct, string ultimo, EstadoPuente st)
        {
            var ci = CultureInfo.InvariantCulture; var s = new StringBuilder(); Action<string, string> r = delegate(string a, string b) { s.Append(a).Append(": ").Append(b).Append("\r\n"); };
            r("app", "McKay CarScan " + Registrador.Version); r("hora", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", ci));
            r("puente", !st.Prendido ? "cerrado" + (st.Corte.Length > 0 ? " · " + st.Corte : "") : ahora.Length > 0 ? "preguntando " + ahora + " (" + pct + "%) · " + st.Haciendo : "abierto, esperando preguntas");
            r("auto", AutoTexto(rv) + (rv != null && rv.EsSimulado ? " · AUTO VIRTUAL" : "")); r("marca", c.Familia); r("chasis", rv != null && rv.Vin.Length == 17 ? rv.Vin.Substring(0, 10) + "0000000" : "");
            r("línea", ProtocoloCorto(Obd.Elm) + " · " + Obd.Elm.ProtocoloTexto); r("adaptador", Obd.Chip.Length > 0 ? Obd.Chip : Obd.Elm.Version);
            r("voltaje", double.IsNaN(c.Tension) ? "" : c.Tension.ToString("0.0", ci)); r("motor", c.EnMarcha == null ? "no se sabe" : c.EnMarcha == true ? "en marcha" : "apagado"); r("minutos con el motor apagado", st.Minutos + " de " + CorredorPuente.MinutosApagado);
            r("km que marca el tablero", rv != null && rv.KmTablero.Length > 0 ? rv.KmTablero + " (los anotó la persona)" : "la persona no los anotó"); r("última respuesta", ultimo); if (st.Pide.Length > 0) r("esperando a la persona", st.Pide);
            if (st.De > 0) r("etapa", st.Paso + " de " + st.De + " · " + st.Etapa);
            r("minutos desde que se empezó", st.Van + " de " + EstadoPuente.Tope + (st.Van >= EstadoPuente.Tope - 5 ? " · hay que ir terminando" : ""));
            foreach (var m in st.Escrito(false)) r("la persona escribió (" + m.Hora.ToString("HH:mm:ss", ci) + ")", m.Texto.Replace('\r', ' ').Replace('\n', ' '));
            return s.ToString();
        }
    }
}

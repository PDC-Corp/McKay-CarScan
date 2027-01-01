// MCKAY CARSCAN - Idiomas: qué hacer cuando una computadora no contesta de la forma de siempre. SOLO LEE.
// Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE).
// El orden está en app\datos\idiomas.tsv, separado por marca. Las reglas:
//  1. Primero, siempre, el idioma de la norma. El otro se prueba solo con las computadoras que no contestaron, y solo el de esa marca.
//  2. Los que se leen sin pedir nada (Chevrolet) van solos. Los que necesitan que se les abra la charla, solo si la persona toca el botón, con el motor apagado y el auto quieto.
//  3. Dos intentos como mucho. Si dos computadoras no dicen nada, ese auto no habla ese idioma y no se sigue.
//  4. Si se niega (22) o pide clave (27, 33), no se insiste. La charla que se abre, se cierra. Al airbag nunca se le abre.
//  5. Se miran las fallas del motor antes y después: si quedó guardada una nueva, se dice.
// De dónde sale cada idioma: Caruspex (MIT, github.com/SenseiIssei/Caruspex), gocan (MIT, github.com/roffe/gocan), DDT4All (GPL-3.0) y opendbc (MIT). Ver ATRIBUCIONES.txt.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace McKayCarScan
{
    public class Idioma
    {
        public string Familia, Id, Nombre, ValeEn, Estado, Fuentes;
        public int Turno;
        public bool Saluda;            // sin abrirle la charla, puede no contestar
        public bool Nuevo { get { return Estado == "a probar"; } }
        public string Cartel { get { return "Idioma nuevo: " + Nombre; } }
        public readonly List<DireccionModulo> En = new List<DireccionModulo>();
        public bool Vale(Elm elm) { return ValeEn == "siempre" || (ValeEn == "can11" ? elm.Protocolo == 6 : ValeEn == "contacto7" ? elm.Protocolo >= 3 && elm.Protocolo <= 6 : elm.Protocolo == 4 || elm.Protocolo == 5); }
        public bool PideStn { get { return Id == "vwviejo"; } }      // hay que mandar de a un byte: los ELM327 y los clones no pueden
    }

    public static class IdiomasDb
    {
        static readonly List<Idioma> todos = new List<Idioma>();
        public static List<Idioma> Todos { get { return todos; } }
        public static void Cargar(string carpeta)
        {
            todos.Clear(); string f = Path.Combine(carpeta, "idiomas.tsv"); if (!File.Exists(f)) return;
            foreach (var l in File.ReadAllLines(f, Encoding.UTF8))
            {
                var p = l.Split('\t'); if (l.StartsWith("#", StringComparison.Ordinal)) continue;
                if (p[0] == "orden" && p.Length >= 9) todos.Add(new Idioma { Familia = p[1], Turno = int.Parse(p[2], CultureInfo.InvariantCulture), Id = p[3], Nombre = p[4], ValeEn = p[5], Saluda = p[6] == "si", Estado = p[7], Fuentes = p[8] });
                else if (p[0] == "en" && p.Length >= 7) { var i = Uno(p[1], p[2]); if (i != null) i.En.Add(new DireccionModulo { Familia = p[1], Idioma = p[2], Tipo = p[3], Pide = p[4], Contesta = p[5], Certeza = "dudoso", Fuentes = p[6] }); }
            }
            todos.Sort(delegate(Idioma a, Idioma b) { int c = string.CompareOrdinal(a.Familia, b.Familia); return c != 0 ? c : a.Turno.CompareTo(b.Turno); });
        }
        public static Idioma Uno(string familia, string id) { return todos.Find(delegate(Idioma i) { return i.Familia == familia && i.Id == id; }); }
        // Los que vienen después del de la norma, en orden, para la forma en que está conectado este auto
        public static List<Idioma> Siguen(string familia, Elm elm) { return todos.FindAll(delegate(Idioma i) { return i.Familia == familia && i.Nuevo && i.Vale(elm); }); }
        public static bool Habla(string familia, string pide) { return todos.Exists(delegate(Idioma i) { return i.Familia == familia && i.En.Exists(delegate(DireccionModulo d) { return d.Pide == pide; }); }); }      // ¿es de una computadora de esa marca, en otro idioma?
        public static DireccionModulo Direccion(string ficha) { foreach (var i in todos) { var d = i.En.Find(delegate(DireccionModulo x) { return x.Id == ficha; }); if (d != null) return d; } return null; }
    }

    public partial class LectorModulos
    {
        // Lo puso la persona, tocando el botón. Sin esto no se le abre la charla a nadie
        public bool Permiso;
        public const string OtroIdioma = "Está, pero habla otro idioma.", OtraEnSuLugar = "En ese lugar contesta otra computadora.";

        static ModuloLeido Empezar(DireccionModulo d) { return new ModuloLeido { Tipo = d.Tipo, Ecu = d.Contesta, Certeza = d.Certeza, Ficha = d.Id, Estado = "nocontesta", Detalle = "No contesta: puede que este auto no la tenga o que hable de otra forma." }; }
        ModuloLeido NoSePudo(ModuloLeido r) { r.Estado = "noleido"; r.Fallo = !AdaptadorNoPuede; r.Detalle = AdaptadorNoPuede ? "Este adaptador no puede preguntarle a cada computadora." : "No se le pudo preguntar: el adaptador no contestó bien."; return r; }
        static ModuloLeido Con(ModuloLeido r, DireccionModulo d, List<ErrorModulo> l)
        {
            var i = IdiomasDb.Uno(d.Familia, d.Idioma); r.Idioma = d.Idioma; r.IdiomaNombre = i == null ? "" : i.Nombre; r.Estado = l == null ? "nosesabe" : "ok"; r.Errores = l ?? new List<ErrorModulo>();
            r.Detalle = l == null ? OtroIdioma : l.Count == 0 ? "Sin fallas" : l.Count == 1 ? "1 falla" : l.Count + " fallas"; return r;
        }

        ModuloLeido LeerIdioma(DireccionModulo d)
        {
            switch (d.Idioma) { case "gmlan": return LeerGm(d); case "kwpcan": return LeerKwpCan(d); case "lineak": return LeerLineaK(d); case "tp20": return LeerTp20(d); case "vwviejo": return LeerVwViejo(d); }
            return Empezar(d);
        }

        // --- Abrir y cerrar la charla ---------------------------------------------------------------------------------
        // Qué se le manda a cada una para que conteste. No lee ni cambia nada, pero no es una lectura: por eso no pasa por SoloLee, y sale de acá y de ningún otro lado
        static string ConQueAbre(DireccionModulo d) { return d.Idioma == "kwpcan" ? (d.Familia == "nissan" ? "1081" : "10C0") : d.Idioma == "lineak" ? "10C0" : d.Idioma == "tp20" || d.Idioma == "vwviejo" ? "1089" : ""; }
        bool PuedeAbrir(DireccionModulo d) { return Permiso && MotorApagado && d.Tipo != "airbag" && ConQueAbre(d).Length > 0; }
        bool Abrir(DireccionModulo d) { if (!PuedeAbrir(d)) return false; string yo = quien; Pidio = true; return elm.Pedir(ConQueAbre(d), 1500).Exists(delegate(Mensaje m) { return m.Ecu == yo && !m.Danado; }); }
        // La de siempre, en la que estaba al poner el contacto
        void Cerrar() { elm.Pedir("1081", 800); }

        // --- Chevrolet (GMLAN, GMW3110) ---------------------------------------------------------------------------------
        // No necesita ninguna charla. La computadora dice qué es (1A B0), su chasis (1A 90) y sus fallas (A9 81): cada falla viene sola, en un número al lado del suyo (641 -> 541), y una vacía avisa que terminó
        static string EsGm(byte n) { switch (n) { case 0x28: return "frenos"; case 0x30: case 0x31: return "direccion"; case 0x40: return "carroceria"; case 0x58: return "airbag"; case 0x60: return "tablero"; } return ""; }
        ModuloLeido LeerGm(DireccionModulo d)
        {
            var r = Empezar(d); if (!Entrar(d.Pide, d.Contesta)) return NoSePudo(r); bool igual, hablo = false; byte[] dijo = null, v = null; bool seguro = false;
            for (int vez = 0; vez < 2 && !hablo; vez++)
            {
                dijo = Dato("1AB0", d.Contesta, out seguro); hablo = dijo != null || elm.UltimaNegada || elm.EcusPendientes.Count > 0;
                v = Dato("1A90", d.Contesta, out igual); hablo |= v != null || elm.UltimaNegada || elm.EcusPendientes.Count > 0; if (v != null) { r.Vin = TextoVin(v); r.VinDudoso = !igual; }
            }
            if (!hablo) return r;
            string es = dijo != null && seguro && dijo.Length == 1 ? EsGm(dijo[0]) : "";
            // Dice que es otra: no se la llama con un nombre que no es, ni se le sigue preguntando
            if (dijo == null ? d.Tipo == "direccion" : es != d.Tipo) { Con(r, d, null); r.Estado = "nocontesta"; r.Vin = ""; r.Detalle = OtraEnSuLugar; r.Idioma = ""; return r; }
            bool ocupada; var l = FallasGm(d, out ocupada); Con(r, d, l);
            if (l == null && ocupada && !MotorApagado) { r.FaltoSaludo = true; r.Detalle = "Contesta, pero con el motor apagado."; }
            return r;
        }

        // null: no llegó la lista entera. ocupada: dijo que ahora no puede (22), que en estas pasa con el motor en marcha
        List<ErrorModulo> FallasGm(DireccionModulo d, out bool ocupada)
        {
            ocupada = false; string lista = "5" + d.Contesta.Substring(1); var como = elm.Configuracion; elm.Configuracion = null; int no = 0; List<ErrorModulo> a = null, bien = null; bool puede = true;
            try
            {
                foreach (var c in new[] { "ATCAF0", "ATCRA" + lista, "ATAT0", "ATST7D" }) if (!Ok(c, ref no) && !Ok(c, ref no)) { puede = false; break; }
                if (obd.EsStn) Ok("STFPA" + lista + ",7FF", ref no);      // los chips STN (el vLinker FS) tiran las tramas sueltas que no están en sus filtros
                for (int vez = 0; vez < 3 && puede && bien == null; vez++)
                {
                    bool fin; var b = ListaGm(elm.Comando("03A9811200000000", 10000), lista, out fin); if (!fin) { if (b.Count == 0) break; continue; }
                    if (a != null && Mismos(a, b)) bien = b; a = b;
                }
            }
            finally { if (obd.EsStn) elm.Comando("STFAC", 1000); foreach (var c in new[] { "ATCAF1", "ATAT1", obd.Espera, "ATCRA" + d.Contesta }) elm.Comando(c, 1000); elm.Configuracion = como; }
            if (bien == null && puede) { Pedir("A98112", d.Contesta); ocupada = elm.UltimoMotivo == 0x22; }      // por qué no: eso lo dice en su número de siempre
            return bien;
        }

        // Cada renglón: «543 81 40 35 5A 10 00 00 00»: C0035, clase 5A, guardada (10). «543 81 00 00 00 ..» es el final
        public static List<ErrorModulo> ListaGm(List<string> lineas, string id, out bool fin)
        {
            var l = new List<ErrorModulo>(); fin = false;
            foreach (var x in lineas)
            {
                int p = x.IndexOf(' '); if (p != 3 || !x.StartsWith(id, StringComparison.OrdinalIgnoreCase)) continue; var b = Elm.Hex(x.Substring(4)); if (b == null || b.Length < 4 || b[0] != 0x81) continue;
                if (b[1] == 0 && b[2] == 0 && b[3] == 0) { fin = true; break; }
                if (b.Length < 5 || (b[4] & 0x12) == 0) continue;      // ni ahora (02) ni guardada (10): es una de las que puede tener, no una que tenga
                string c = Pids.Dtc(b[1], b[2]); if (c == null) continue;
                var e = new ErrorModulo { Codigo = c, TipoFalla = ClaseGm(b[3]), Estado = ((b[4] & 0x02) != 0 ? 0x01 : 0) | ((b[4] & 0x10) != 0 ? 0x08 : 0) }; if (!l.Exists(delegate(ErrorModulo y) { return y.Clave == e.Clave; })) l.Add(e);
            }
            return l;
        }
        // Las clases de falla de GM que quieren decir lo mismo que una de la norma (Caruspex, gmlan.rs). Las demás no se traducen: el mismo número es otra cosa
        static int ClaseGm(byte g) { int[] a = { 0, 0x12, 0x11, 0x16, 0x13, 0x15, 0x14, 0x17, 0x29, 0, 0, 0x19, 0x18, 0x1B, 0x1A }; return g < a.Length ? a[g] : g == 0x31 ? 0x41 : g == 0x32 ? 0x42 : 0; }

        // --- Renault y Nissan (KWP por la misma red, en las mismas direcciones) -------------------------------------------
        // Primero sin abrir nada. Si dice que no o se calla, y la persona lo permitió, se le abre la charla y se pregunta de nuevo
        ModuloLeido LeerKwpCan(DireccionModulo d)
        {
            var r = Empezar(d); if (!Entrar(d.Pide, d.Contesta)) return NoSePudo(r);
            return LeerKwpComo(r, d);
        }
        ModuloLeido LeerKwpComo(ModuloLeido r, DireccionModulo d)
        {
            bool hablo = false, abrio = false, igual, negada = false, mal = false; List<ErrorModulo> l = null;
            for (int vez = 0; vez < 2 && l == null; vez++)
            {
                if (vez == 1) { if (!(abrio = Abrir(d))) { hablo |= elm.UltimaNegada; break; } hablo = true; }
                var x = Dato(d.Familia == "nissan" ? "2183" : "2180", d.Contesta, out igual); hablo |= x != null || elm.UltimaNegada || elm.EcusPendientes.Count > 0;
                l = LeerErrores(d.Contesta, "17FF00", out negada, out mal); hablo |= l != null || negada || elm.EcusPendientes.Count > 0;
            }
            if (abrio) Cerrar();
            if (!hablo) return r; Con(r, d, l); if (l == null && mal && !negada) { r.Fallo = true; r.Detalle = "Contesta, pero las fallas no llegaron bien."; } return r;
        }

        // --- Renault viejos, por el contacto 7 ---------------------------------------------------------------------------
        // Se corta la charla con el motor y se la empieza con ella. Hay dos maneras de empezarla: primero la que usa el motor de este auto, y si no, la otra
        ModuloLeido LeerLineaK(DireccionModulo d)
        {
            var r = Empezar(d); if (!PuedeAbrir(d) || elm.EsCan) return r; int era = elm.Protocolo;
            try
            {
                bool dio = EntrarSola(d.Pide, d.Contesta); if (!dio) { elm.Protocolo = era == 4 ? 5 : 4; dio = EntrarSola(d.Pide, d.Contesta); } if (!dio) return AdaptadorNoPuede ? NoSePudo(r) : r;
                return LeerKwpComo(r, d);
            }
            finally { elm.Protocolo = era; }
        }

        // --- Volkswagen (TP 2.0) -----------------------------------------------------------------------------------------
        // Antes de preguntar hay que pedirle un canal: ella dice por qué números van a hablar. Cada pedazo largo hay que confirmárselo enseguida (B y el número del que sigue), si no lo repite
        int suNumero, elNuestro, canalPide; bool canal;
        const string Parametros = "0F8AFF32FF";
        // Los renglones que llegaron de quien se está escuchando, ya en bytes
        static List<byte[]> Sueltas(string r)
        {
            var l = new List<byte[]>(); foreach (var x in r.Replace("\n", "\r").Split('\r')) { string s = x.Trim(); if (s.Length < 6 || s[3] != ' ') continue; var b = Elm.Hex(s.Substring(4)); if (b != null && b.Length > 0) l.Add(b); } return l;
        }
        // Ya hay algo que contestarle: es el último pedazo, pide que se lo confirmen, pregunta si seguimos o cierra
        static bool Alcanza(string r) { int f = r.LastIndexOf('\r'); return f >= 0 && Sueltas(r.Substring(0, f)).Exists(delegate(byte[] b) { return b[0] < 0x20 || (b[0] >> 4) == 3 || b[0] == 0xA3 || b[0] == 0xA8; }); }
        static bool Algo(string r) { int f = r.LastIndexOf('\r'); return f >= 0 && Sueltas(r.Substring(0, f)).Count > 0; }

        bool AbrirCanal(int cual)
        {
            canal = false; Recordar(); elm.Extendida = false; elm.Configuracion = null; suelto = true; int no = 0;
            foreach (var c in new[] { "ATPBC001", "ATSPB", "ATCAF0", "ATAT0", "ATSTFF", "ATSH200", "ATCRA" + (0x200 + cual).ToString("X3") }) if (!Ok(c, ref no) && !Ok(c, ref no)) { AdaptadorNoPuede = no >= 2 && !entroUnaVez; return false; }
            if (obd.EsStn) foreach (var f in new[] { (0x200 + cual).ToString("X3"), "300" }) Ok("STFPA" + f + ",7FF", ref no);      // el 300 es el número por el que le pedimos que conteste
            for (int vez = 0; vez < 2 && !canal; vez++)
            {
                var d = Sueltas(elm.Suelta(cual.ToString("X2") + "C00010000301", 600, Algo)).Find(delegate(byte[] b) { return b.Length >= 6 && b[1] >= 0xD0 && b[1] <= 0xD8; });
                if (d == null) continue; if (d[1] != 0xD0 || (d[3] & 0x10) != 0 || (d[5] & 0x10) != 0) return false;      // D6 a D8: dice que no
                canalPide = d[4] | (d[5] & 7) << 8; int ella = d[2] | (d[3] & 7) << 8;
                if (!Ok("ATSH" + canalPide.ToString("X3"), ref no) || !Ok("ATCRA" + ella.ToString("X3"), ref no)) return false; if (obd.EsStn && ella != 0x300) Ok("STFPA" + ella.ToString("X3") + ",7FF", ref no);
                canal = Sueltas(elm.Suelta("A0" + Parametros, 600, Algo)).Exists(delegate(byte[] b) { return b[0] == 0xA1; }); suNumero = elNuestro = 0;
                if (!canal) { elm.Suelta("A8", 100, Algo); return false; }
            }
            return canal;
        }
        void CerrarCanal() { if (!canal) return; canal = false; elm.Suelta("A8", 200, Algo); }

        // Un pedido entero por el canal. null: no contestó, o se cortó a la mitad
        byte[] PorCanal(string pedido, bool abre)
        {
            if (!canal || (!SoloLee(pedido) && !(abre && Permiso && MotorApagado && pedido == "1089"))) return null;
            string manda = "1" + elNuestro.ToString("X1") + (pedido.Length / 2).ToString("X4") + pedido; elNuestro = (elNuestro + 1) & 15; var junta = new List<byte>(); int espera = 1500; var reloj = System.Diagnostics.Stopwatch.StartNew();
            for (int i = 0; i < 60 && reloj.ElapsedMilliseconds < 12000; i++)
            {
                bool debe = false, todo = false; string sigue = "";
                foreach (var b in Sueltas(elm.Suelta(manda, espera, Alcanza)))
                {
                    if (b[0] == 0xA8) { canal = false; return null; }
                    if (b[0] == 0xA3) { sigue = "A1" + Parametros; continue; }
                    int que = b[0] >> 4; if (que > 3) continue;
                    debe |= que <= 1; if ((b[0] & 15) != suNumero) continue;      // uno repetido: se confirma otra vez, pero no se suma
                    suNumero = (suNumero + 1) & 15; for (int k = 1; k < b.Length; k++) junta.Add(b[k]); todo |= (que & 1) == 1;
                }
                if (debe) sigue = "B" + suNumero.ToString("X1");
                if (sigue.Length == 0 && !todo) return null;
                manda = sigue; if (!todo) continue;
                int largo = junta.Count < 2 ? 0 : junta[0] << 8 | junta[1]; if (largo == 0 || junta.Count - 2 < largo) { if (manda.Length > 0) elm.Suelta(manda, 30, null); return null; }
                var d = Elm.Sub(junta.ToArray(), 2, largo);
                if (d.Length > 2 && d[0] == 0x7F && d[2] == 0x78 && manda.Length > 0) { junta.Clear(); espera = 5000; continue; }      // «esperá, estoy en eso»
                if (manda.Length > 0) elm.Suelta(manda, 30, null); return d;
            }
            return null;
        }

        public double KmCanal = double.NaN;      // los del tablero, si los dijo
        ModuloLeido LeerTp20(DireccionModulo d)
        {
            KmCanal = double.NaN; Pidio = false; var r = Empezar(d); if (!PuedeAbrir(d) || elm.Protocolo != 6) return r;
            if (!AbrirCanal(Convert.ToInt32(d.Pide.Substring(4), 16))) return AdaptadorNoPuede ? NoSePudo(r) : r;
            List<ErrorModulo> l = null, a = null; bool roto = false;
            try
            {
                for (int vez = 0; vez < 4 && l == null && canal; vez++)
                {
                    var x = PorCanal("1802FF00", false); if (x == null) { roto = true; break; }
                    if (x[0] == 0x7F) { if (Pidio || x.Length < 3 || x[2] == 0x22 || x[2] == 0x33) break; Pidio = true; var s = PorCanal("1089", true); if (s == null || s[0] != 0x50) break; continue; }
                    var b = FallasVw(x); if (b != null && a != null && Mismos(a, b)) l = b; a = b;
                }
                if (d.Tipo == "tablero" && canal) { double k = KmVw(PorCanal("2102", false)); if (k > 0 && k == KmVw(PorCanal("2102", false))) KmCanal = k; }
            }
            finally { CerrarCanal(); Pidio = false; }
            Con(r, d, l); if (l == null && roto) { r.Fallo = true; r.Detalle = "Contesta, pero las fallas no llegaron bien."; } return r;
        }

        // 58, cuántas, y de a tres: número (2) y estado. Los números de Volkswagen se escriben con cinco cifras; desde 16384 son los P de siempre, corridos (16500 es P0116)
        public static List<ErrorModulo> FallasVw(byte[] d)
        {
            if (d == null || d.Length < 2 || d[0] != 0x58 || d.Length < 2 + 3 * d[1]) return null; var l = new List<ErrorModulo>();
            for (int i = 0; i < d[1]; i++)
            {
                int n = d[2 + i * 3] << 8 | d[3 + i * 3], e = d[4 + i * 3] >> 5 & 3; if (n == 0 || n == 0xFFFF) continue;
                var x = new ErrorModulo { Codigo = CodigoVw(n), Estado = e == 3 ? 0x09 : e == 2 ? 0x04 : 0x08 };
                if (!l.Exists(delegate(ErrorModulo y) { return y.Clave == x.Clave; })) l.Add(x);
            }
            return l;
        }
        internal static string CodigoVw(int n) { int p = n - 16384; return p >= 0 && p < 4096 && p % 1024 < 1000 ? "P" + p / 1024 + (p % 1024).ToString("000", CultureInfo.InvariantCulture) : n.ToString("00000", CultureInfo.InvariantCulture); }
        // El tablero, grupo 2: cada dato viene con un número que dice qué es. 24 quiere decir kilómetros, de a 10
        public static double KmVw(byte[] d)
        {
            if (d == null || d.Length < 5 || d[0] != 0x61 || d[1] != 0x02 || d[2] != 0x24) return double.NaN; double k = d[3] * 2560.0 + d[4] * 10.0; return k >= 10 && k < 655000 ? k : double.NaN;
        }
    }

    public partial class Obd
    {
        // La marca tiene otro idioma, y el tablero o los frenos no contestaron: vale la pena ofrecerlo. Si la que falta es otra, lo más probable es que ese auto no la tenga
        public static bool OfrecerEnVirtual;      // para las pruebas: los autos virtuales no hablan otro idioma
        public Idioma FaltaProbar(Revision rv)
        {
            return EsRegistro || (elm.Canal.EsVirtual && !OfrecerEnVirtual) || (rv != null && rv.EsRegistro) ? null : CualProbar(rv);
        }
        Idioma CualProbar(Revision rv)
        {
            if (rv == null || rv.IdiomaProbado || rv.ModulosFallo || rv.Familia.Length == 0) return null;
            var l = ParaProbar(rv); return l.Count > 0 && FaltanLasDos(rv, l[0]) ? l[0] : null;
        }
        static bool FaltanLasDos(Revision rv, Idioma i) { return i.En.Exists(delegate(DireccionModulo d) { return (d.Tipo == "tablero" || d.Tipo == "frenos") && !rv.Modulos.Exists(delegate(ModuloLeido m) { return m.Tipo == d.Tipo && m.Estado == "ok"; }); }); }
        // Los que se pueden probar en este auto, en orden. Las lecturas de antes no tienen el de los Volkswagen viejos: la primera a la que se despierta es el tablero (97)
        List<Idioma> ParaProbar(Revision rv)
        {
            var reg = elm.Canal as CanalRepetido; return IdiomasDb.Siguen(rv.Familia, elm).FindAll(delegate(Idioma i) { return i.Saluda && (!i.PideStn || (EsStn && (reg == null || reg.SeGrabo("ATIIA97")))); });
        }

        // Lo tocó la persona. Con el motor apagado y el auto quieto; a las que ya contestaron bien no se las molesta
        public void ProbarIdioma(Revision rv, Action<string, int> avisar)
        {
            if (avisar == null) avisar = delegate { };
            var idioma = EsRegistro ? CualProbar(rv) : FaltaProbar(rv); if (idioma == null) throw new Exception("En este auto no hay otro idioma para probar.");
            AsegurarAdaptador(); avisar("Mirando si el motor está apagado...", 5); var llave = LlaveVirtual(false);
            try
            {
                bool sabe = true; if (!EsRegistro) ExigirApagado(); if (!EsRegistro && (SeMueve(out sabe) || !sabe)) throw new Exception(sabe ? SeMovia : NoSeSabeSiEstaParado);
                var antes = FallasDelMotor(); var lector = new LectorModulos(this); int contestaron = 0, n = 0; var todos = ParaProbar(rv); var nombres = new List<string>(); rv.IdiomaProbado = true; rv.IdiomaNota = "";
                try
                {
                    // Si esa marca tiene más de uno, el que sigue se prueba con las que todavía faltan (un Audi de 2007 habla uno con el motor y otro con el tablero)
                    foreach (var otro in todos)
                    {
                    int calladas = 0, hablaron = 0; if (rv.IdiomaNota.Length > 0 || !FaltanLasDos(rv, otro)) continue; nombres.Add(otro.Nombre);
                    foreach (var d in otro.En)
                    {
                        avisar("Probando en otro idioma: " + ModulosDb.Nombre(d.Tipo).ToLowerInvariant().Replace("abs", "ABS") + "...", 10 + 70 * n++ / (idioma.En.Count * todos.Count));
                        var ya = rv.Modulos.Find(delegate(ModuloLeido m) { return m.Tipo == d.Tipo; }); if (ya != null && ya.Estado == "ok") continue;
                        if (calladas >= 2 && hablaron == 0) break;
                        if (n > 1) { if (!lector.Salir()) break; if (!EsRegistro && !EstaApagado()) { rv.IdiomaNota = SigueEnMarcha; break; } }
                        lector.MotorApagado = lector.Permiso = true; var x = lector.Leer(d, true); if (lector.AdaptadorNoPuede) { rv.IdiomaNota = "Este adaptador no puede hablar ese idioma."; break; }
                        if (!x.Contesto) { calladas++; continue; }
                        contestaron++; hablaron++; foreach (var e in x.Errores) e.Info = CodigosDb.Buscar(e.Codigo, x.Idioma);
                        if (ya != null) rv.Modulos.Remove(ya); rv.Modulos.Add(x);
                        if (!double.IsNaN(lector.KmCanal) && !HayKmDelTablero(rv)) rv.Kms.Add(new KmLeido { Lugar = "tablero", Ecu = d.Contesta, Km = lector.KmCanal, Dijo = lector.KmCanal, Certeza = "dudoso", Ficha = d.Id, Nota = "Lo da de a 10 km, y falta confirmarlo con otro auto" });
                        lector.KmCanal = double.NaN;
                        if (x.Vin.Length == 17 && !x.VinDudoso) { PonerChasisHallado(rv, x.Vin, "la computadora " + (d.Tipo == "tablero" ? "del tablero" : "de otra parte del auto")); Reconocer(rv); }
                    }
                    }
                }
                finally { if (!lector.Salir()) { rv.ModulosFallo = true; rv.ModulosPorque = "Después de preguntarles, el motor no volvió a contestar. Desconectá y volvé a conectar."; } }
                avisar("Mirando que no haya quedado nada...", 90); var nuevas = FallasDelMotor(); nuevas.RemoveAll(antes.Contains);
                if (rv.IdiomaNota.Length == 0 && contestaron == 0) rv.IdiomaNota = "Se probó otro idioma (" + string.Join(" y ", nombres.ToArray()) + ") y tampoco contestaron.";
                if (nuevas.Count > 0) rv.IdiomaNota = (rv.IdiomaNota + " Al preguntarles, el motor guardó " + string.Join(", ", nuevas.ToArray()) + ". Puede ser por haberles preguntado, y no una falla del auto.").Trim();
                if (contestaron > 0) { rv.ModulosPorque = ""; } CerrarModulos(rv, rv.Lectura); avisar("Armando el resultado...", 97); Evaluador.Evaluar(rv);
            }
            finally { LlaveVirtual(llave); }
        }
        List<string> FallasDelMotor()
        {
            var l = new List<string>(); foreach (var modo in new[] { "03", "07" }) { LecturaDeErrores era; bool habia = lecturas.TryGetValue(modo, out era); foreach (var c in LeerCodigos(modo, "")) if (!l.Contains(c.Codigo)) l.Add(c.Codigo); if (habia) lecturas[modo] = era; } return l;      // cómo salió la revisión no cambia
        }
    }
}

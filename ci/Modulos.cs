// MCKAY CARSCAN - Pruebas de las computadoras del auto y de los km. No va en la app.
// Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE).

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace McKayCarScan
{
    public static class PruebaModulos
    {
        // Pasa por la app las respuestas de km que dieron autos reales (ci/datos/obdb-km.tsv) y compara con lo que tenía que dar
        public static string KmReales(string ruta)
        {
            int bien = 0, mal = 0, descartados = 0, raros = 0; string ejemplo = "";
            foreach (var l in File.ReadAllLines(ruta, Encoding.UTF8))
            {
                var p = l.Split('\t');
                if (p.Length < 7 || l.StartsWith("#", StringComparison.Ordinal)) continue;
                DatoKm k = null;
                foreach (var x in ModulosDb.KmDe(p[0])) if (x.Lugar == p[1] && x.Pedido == p[2] && p[5].StartsWith(x.Contesta.Split(':')[0], StringComparison.OrdinalIgnoreCase)) k = x;
                if (k == null) { raros++; continue; }
                var lineas = new List<string>();
                foreach (var t in p[5].Split(new[] { " / " }, StringSplitOptions.RemoveEmptyEntries))
                {
                    int cab = k.Contesta.Length; var sb = new StringBuilder(cab == 8 ? "" : t.Substring(0, 3));
                    for (int i = cab == 8 ? 0 : 3; i + 1 < t.Length; i += 2) { if (sb.Length > 0) sb.Append(' '); sb.Append(t.Substring(i, 2)); }
                    lineas.Add(sb.ToString());
                }
                var e = new Elm(null) { Protocolo = k.Contesta.Length == 8 ? 7 : 6, Extendida = k.Contesta.IndexOf(':') > 0 };
                var ms = e.ArmarMensajes(lineas, k.Pedido);
                int s = k.Pedido.Length / 2;
                if (ms.Count != 1 || ms[0].Datos.Length <= s) { raros++; continue; }
                double dijo, espera = double.Parse(p[6], CultureInfo.InvariantCulture); bool millas;
                double v = k.Leer(Elm.Sub(ms[0].Datos, s, ms[0].Datos.Length - s), out dijo, out millas);
                if (double.IsNaN(v)) { descartados++; continue; }
                if (millas) espera *= 1.609344;
                if (Math.Abs(v - espera) <= Math.Max(1.5, espera * 0.0002)) bien++; else { mal++; if (ejemplo.Length == 0) ejemplo = l + " -> " + v; }
            }
            return string.Format(CultureInfo.InvariantCulture, "bien {0} mal {1} descartados {2} raros {3} {4}", bien, mal, descartados, raros, ejemplo).Trim();
        }

        // Anota todo lo que se le manda al auto: sirve para comprobar que la app solo lee
        // Un Ford con los km que se le pongan a cada computadora (-1: no los da)
        static AutoVirtual Ford(long motor, long frenos, long tablero)
        {
            var a = AutoVirtual.Crear("focus"); a.Ecus[0].Pids.Remove(0x7F); a.Modulos.Clear();
            string v = a.Ecus[0].Vin; ModuloVirtual m;
            m = a.Modulo("7E0", "7E8", v); if (motor >= 0) m.Km("22DD01", 3, motor);
            m = a.Modulo("760", "768", v); if (frenos >= 0) m.Km("22DD01", 3, frenos);
            m = a.Modulo("720", "728", v); if (tablero >= 0) m.Km("22404C", 3, tablero * 10);
            return a;
        }
        static Revision Leer(AutoVirtual a, string km, Func<string, string, string> cambia)
        {
            a.DemoraMs = 0;
            var o = new Obd(new CanalEspia(a) { Cambia = cambia }); o.Conectar(null);
            return o.Revisar(null, "", km);
        }
        static void Ver(List<string> mal, string que, Revision rv, string resultado, string km)
        {
            if (rv.Resultado != resultado || (km.Length > 0 && rv.Km.Resultado != km)) mal.Add(que + " (dio " + rv.Resultado + ", " + rv.Km.Resultado + ")");
        }

        // Casos que alguna vez dieron mal: cosas que no llegan, números que no pueden ser y km que no cuadran. Vacío = todo bien
        public static string Casos()
        {
            var mal = new List<string>(); int n = 0;
            Ver(mal, "auto sin nada raro", Leer(Ford(87420, 87420, 87420), "", null), "ok", "coincide");
            Ver(mal, "no llegan los km del motor", Leer(Ford(150000, -1, 60000), "", delegate(string p, string r) { return p == "22DD01" ? "CAN ERROR\r\r>" : r; }), "atencion", "nosesabe");
            Ver(mal, "un comando del adaptador se pierde dos veces", Leer(Ford(150000, 150000, 60000), "", delegate(string p, string r) { return p == "ATCRA728" && n++ < 2 ? "\r\r>" : r; }), "problema", "nocoincide");
            bool ya = false; int k = 0; var a = AutoVirtual.Crear("sano"); a.Modulos.Find(delegate(ModuloVirtual m) { return m.Pide == "712"; }).Error("C0051-31-09");
            Ver(mal, "el motor deja de contestar en el medio", Leer(a, "", delegate(string p, string r) { if (p == "ATCRA77D") ya = true; return ya && p == "0100" && k++ < 3 ? "NO DATA\r\r>" : r; }), "atencion", "");
            Ver(mal, "anotar los km no baja la alarma", Leer(Ford(100000, -1, 85000), "85000", null), "problema", "nocoincide");
            Ver(mal, "tablero en cero", Leer(Ford(92186, 92186, 0), "0", null), "problema", "nocoincide");
            Ver(mal, "un 38 % menos no se toma como millas sin avisar", Leer(Ford(148000, 148000, -1), "92000", null), "atencion", "revisar");
            a = Ford(40000, -1, -1); a.Ecus[0].Pids[0x31] = new byte[] { 0xEA, 0x60 };
            Ver(mal, "más km desde el borrado que los que tiene", Leer(a, "", null), "atencion", "revisar");
            a = Ford(87420, -1, 87420); a.Ecus[0].Pids[0xA6] = new byte[] { 255, 255, 255, 255 };
            Ver(mal, "km de la norma sin cargar", Leer(a, "", null), "ok", "coincide");
            a = Ford(40000, -1, 40000); a.Ecus[0].Pids[0x31] = new byte[] { 255, 255 }; a.Ecus[0].Pids.Remove(0x30); a.Ecus[0].Pids.Remove(0x4E);
            var lleno = Leer(a, "", null); Ver(mal, "contador de km que el auto no usa", lleno, "ok", "coincide");
            if (!lleno.Hallazgos.Exists(delegate(Hallazgo x) { return x.Titulo == "No se sabe si borraron las fallas"; })) mal.Add("contador lleno: dice que no hay señales de borrado");
            Ver(mal, "tablero que contesta siempre cero", Leer(Ford(40000, -1, 0), "40000", null), "ok", "coincide");
            // La forma nueva, con un lugar de más: en VW se cree; en Renault se dice que falta confirmar
            foreach (var x in new[] { "vw|motor|22295A|00020B2B|133931|False", "renault|tablero|220207|0000E069|57449|True", "renault|tablero|220207|00000000||True" })
            {
                var p = x.Split('|'); var dk = ModulosDb.KmDe(p[0]).Find(delegate(DatoKm y) { return y.Lugar == p[1] && y.Pedido == p[2]; });
                var b = new byte[4]; for (int i = 0; i < 4; i++) b[i] = Convert.ToByte(p[3].Substring(i * 2, 2), 16);
                double dijo; bool mi; double v = dk.Leer(b, out dijo, out mi);
                if ((double.IsNaN(v) ? "" : v.ToString("0", CultureInfo.InvariantCulture)) != p[4] || dk.SinConfirmar(b).ToString() != p[5]) mal.Add("km con un lugar de más: " + x + " -> " + v);
            }
            a = AutoVirtual.Crear("sano"); a.Voltaje = "141V";
            Ver(mal, "batería de 141 V", Leer(a, "", null), "ok", "coincide");
            foreach (var m in new[] { "?\r\r>", "A\r\r>", "" })
            {
                string d = m; var rv = Leer(AutoVirtual.Crear("fallas"), "", delegate(string p, string r) { return p == "ATDPN" ? d : r; });
                var cods = new List<string>(); foreach (var c in rv.Codigos) if (!cods.Contains(c.Codigo)) cods.Add(c.Codigo); cods.Sort(StringComparer.Ordinal);
                if (string.Join(" ", cods.ToArray()) != "P0171 P0300 P0420") mal.Add("sin saber el protocolo inventa códigos: " + string.Join(" ", cods.ToArray()));
            }
            foreach (var x in new[] { "87420|87420", "87.420 km|87420", "87 mil|87000", "87,4 mil|87400", "0|0", "87k|", "87.420,5|", "ochenta mil|", "1e5|", "|" })
            {
                var p = x.Split('|'); double v = Kilometros.Anotados(p[0]);
                if ((double.IsNaN(v) ? "" : v.ToString("0", CultureInfo.InvariantCulture)) != p[1]) mal.Add("km anotados «" + p[0] + "» -> " + v);
            }
            return string.Join("; ", mal.ToArray());
        }

        public class CanalEspia : ICanal
        {
            readonly AutoVirtual a; string cola = "";
            public readonly List<string> Mandado = new List<string>();
            public CanalEspia(string id) { a = AutoVirtual.Crear(id); }
            public CanalEspia(AutoVirtual auto) { a = auto; }
            public Func<string, string, string> Cambia;      // (pedido, lo que iba a contestar) -> lo que contesta
            public AutoVirtual Auto { get { return a; } }
            public string Descripcion { get { return "espía"; } }
            public bool Termino { get { return true; } }
            public bool EsVirtual { get { return false; } }
            public bool EsRegistro { get { return false; } }
            public bool EsSimulado { get { return true; } }
            public void Abrir() { }
            public void Dispose() { }
            public string Vaciar() { cola = ""; return ""; }
            public void Escribir(string t) { Mandado.Add(t.Trim()); cola = a.Responder(t.Trim()); if (Cambia != null) cola = Cambia(t.Trim(), cola); }
            public string LeerHastaPrompt(int ms) { var s = cola; cola = ""; return s.TrimEnd('>'); }
        }

        // Lo que se le mandó al auto y no es solo leer. Vacío = la app no puede haber cambiado nada
        public static string NoEsLeer(List<string> mandado)
        {
            var r = new List<string>();
            foreach (var c in mandado)
            {
                if (c.StartsWith("AT", StringComparison.Ordinal) || c.StartsWith("ST", StringComparison.Ordinal) || c.Length < 2 || c == "(espacio)") continue;
                string s = c.Substring(0, 2);
                if (c != "1381" && Array.IndexOf(new[] { "01", "02", "03", "06", "07", "09", "0A", "17", "18", "19", "1A", "21", "22", "A9" }, s) < 0) r.Add(c);      // 13 81: Toyota, leer códigos
            }
            return string.Join(" ", r.ToArray());
        }
    }
}

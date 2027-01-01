// MCKAY CARSCAN - Pruebas de los idiomas nuevos. No va en la app.
// Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE).
using System;
using System.Collections.Generic;
using System.Text;

namespace McKayCarScan
{
    public static class PruebaIdiomas
    {
        const string Chasis = "9BWZZZ1KZ9P500123";

        // Una computadora de Volkswagen que habla TP 2.0. Los números son los del ABS de un Audi A4 leído con un vLinker FS (Caruspex, issue 93)
        public class Tp20
        {
            public int Dir = 3, Nuestro = 0x4A3; public byte[] Fallas = { 0x58, 0x02, 0x02, 0x14, 0x22, 0x12, 0x05, 0x24 }; public bool PideAbrir = true, Espera, Niega, Repite; public byte[] Grupo2;
            public int Abierto, Cerrado, Sesiones; public readonly List<string> Mal = new List<string>();
            bool canal, sesion; int suyo, mio; string cab = "", filtro = "", red = ""; List<byte[]> cola = new List<byte[]>(); int van;
            static string H(byte[] b) { return BitConverter.ToString(b).Replace("-", " "); }
            public string Contestar(string c, string r)
            {
                if (c.StartsWith("ATSH", StringComparison.Ordinal)) cab = c.Substring(4); if (c.StartsWith("ATCRA", StringComparison.Ordinal)) filtro = c.Substring(5); if (c.StartsWith("ATSP", StringComparison.Ordinal)) red = c; if (c == "ATD") red = "";
                if (red != "ATSPB" || c.StartsWith("AT", StringComparison.Ordinal)) return c == "ATPBC001" || c == "ATSPB" ? "OK\r\r>" : r;
                var p = Elm.Hex(c);
                if (cab == "200") { if (p.Length != 7 || p[1] != 0xC0) Mal.Add("pedido de canal: " + c); if (p[0] != Dir || filtro != (0x200 + Dir).ToString("X3")) return "NO DATA\r\r>"; if (Niega) return filtro + " 00 D8 00 10 00 10 01\r\r>"; canal = true; suyo = mio = 0; Abierto++; return filtro + " 00 D0 00 03 " + (Nuestro & 255).ToString("X2") + " " + (Nuestro >> 8).ToString("X2") + " 01\r\r>"; }
                if (!canal || cab != Nuestro.ToString("X3") || filtro != "300") { Mal.Add("habló sin canal: " + c); return "NO DATA\r\r>"; }
                if (p[0] == 0xA0) return "300 A1 0F 8A FF 4A FF\r\r>"; if (p[0] == 0xA8) { canal = sesion = false; Cerrado++; return "300 A8\r\r>"; }
                if (p[0] >> 4 == 0xB) { if ((p[0] & 15) != (suyo & 15)) Mal.Add("confirmó " + c + " y tocaba B" + (suyo & 15).ToString("X")); return Sigue(""); }
                if (p[0] >> 4 != 1 || (p[0] & 15) != mio) { Mal.Add("trama rara: " + c); return "NO DATA\r\r>"; }
                mio = (mio + 1) & 15; int largo = p[1] << 8 | p[2]; if (p.Length != 3 + largo) Mal.Add("largo: " + c); var q = Elm.Sub(p, 3, p.Length - 3); string que = BitConverter.ToString(q).Replace("-", "");
                if (que == "1089") { sesion = true; Sesiones++; Pone(new byte[] { 0x50, 0x89 }); }
                else if (que == "1802FF00") { if (PideAbrir && !sesion) Pone(new byte[] { 0x7F, 0x18, 0x80 }); else { if (Espera) Pone(new byte[] { 0x7F, 0x18, 0x78 }); Pone(Fallas); } }
                else if (que == "2102" && Grupo2 != null) Pone(Grupo2);
                else { Mal.Add("le mandó " + que); Pone(new byte[] { 0x7F, q[0], 0x11 }); }
                return Sigue("300 B" + mio.ToString("X1") + "\r");
            }
            void Pone(byte[] d) { cola.Add(d); }
            // Un mensaje, partido de a siete. El último pide que se lo confirmen
            string Sigue(string antes)
            {
                if (cola.Count == 0) return antes.Length > 0 ? antes + "\r>" : "NO DATA\r\r>"; var d = cola[0]; cola.RemoveAt(0); var b = new List<byte> { (byte)(d.Length >> 8), (byte)d.Length }; b.AddRange(d); var sb = new StringBuilder(antes);
                for (int i = 0; i < b.Count; i += 7) { bool fin = i + 7 >= b.Count; var x = new List<byte> { (byte)((fin ? 0x10 : 0x20) | (suyo & 15)) }; x.AddRange(b.GetRange(i, Math.Min(7, b.Count - i))); string l = "300 " + H(x.ToArray()) + "\r"; sb.Append(l); if (Repite && !fin) sb.Append(l); suyo = (suyo + 1) & 15; }
                van++; return sb + "\r>";
            }
        }

        // Un Renault de los de la norma por la red, con computadoras que solo hablan KWP. abre: qué hay que mandarle. Vacío: contesta sin nada
        public class Kwp
        {
            public string Abre = "10C0", Fallas = "57 01 50 35 4D", Quien = "2180"; public bool Calla; public int Abierto, Cerrado; bool sesion; string cab = ""; public string Pide = "740", Contesta = "760";
            public string Contestar(string c, string r)
            {
                if (c.StartsWith("ATSH", StringComparison.Ordinal)) cab = c.Substring(4); if (cab != Pide || c.StartsWith("AT", StringComparison.Ordinal)) return r;
                bool puede = Abre.Length == 0 || sesion;
                if (c == Abre) { sesion = true; Abierto++; return Una("50 " + Abre.Substring(2)); } if (c == "1081") { if (sesion) Cerrado++; sesion = false; return Una("50 81"); }
                if (puede && c == "17FF00") return Una(Fallas); if (puede && c == Quien) return Una("61 " + Quien.Substring(2) + " 30 36");
                return Calla && !sesion ? "NO DATA\r\r>" : Una("7F " + c.Substring(0, 2) + (c.StartsWith("1", StringComparison.Ordinal) && !puede ? " 80" : " 11"));
            }
            string Una(string s) { return Contesta + " " + s.Split(' ').Length.ToString("X2") + " " + s + "\r\r>"; }
        }

        // Volkswagen viejos: una computadora en el contacto 7 que se despierta a 5 bits por segundo. De a un byte (KWP1281) o con mensajes enteros (KWP2000)
        public class Viejo
        {
            public int Dir = 0x17, Baudios = 9600; public bool Entero, Juntos = true, Repite, Corta; public byte OtroNumero = 0x61;
            public byte[] Fallas = { 0x02, 0x14, 0x9E, 0x40, 0x74, 0x23 }, Grupo = { 0x24, 0x22, 0x26, 0x13, 0x10, 0x20 }, Titulos;
            public string[] Quien = { "5Z0920801A  ", "KOMBIINSTR. ", "VDO V03     ", "\0", "9BWCA05W07T0", "12345     VW", "Z7Z0D9296273" };
            public int Despertada, Cerrada; public readonly List<string> Mal = new List<string>(), Bloques = new List<string>();
            readonly Dictionary<string, string> como = new Dictionary<string, string>(); string linea = ""; int pone, cta; bool viva, sesion, dioTitulos, repitio; List<byte> manda, junta = new List<byte>(); int van; List<KeyValuePair<int, byte[]>> cola = new List<KeyValuePair<int, byte[]>>();
            static string V(string k, string c) { return c.Substring(k.Length); }
            public bool Entera() { foreach (var x in new[] { "STPCB=1", "STIAT=1", "STPTRQ=56", "STIP1X=20", "STIP4=5", "ATIIA=33" }) { string v; if (como.TryGetValue(x.Split('=')[0], out v) && v != x.Split('=')[1]) return false; } return linea.StartsWith("ATSP", StringComparison.Ordinal); }
            public string Contestar(string c, string r)
            {
                if (c.IndexOf('|') >= 0) { if (!Juntos) return "?\r\r>"; string t = ""; foreach (var x in c.Split('|')) t += Contestar(x, "OK\r\r>").Replace("\r>", ""); return t + "\r>"; }
                if (c.StartsWith("ATSP", StringComparison.Ordinal) || c == "STP21" || c == "STP22") linea = c;
                foreach (var k in new[] { "STPCB", "STIAT", "STPTRQ", "STIP1X", "STIP4", "STPBR", "ATIIA" }) if (c.StartsWith(k, StringComparison.Ordinal)) { como[k] = V(k, c); return "OK\r\r>"; }
                if (c == "ATPC") { viva = sesion = false; return "OK\r\r>"; } if (c == "STP21" || c == "STP22") return "OK\r\r>";
                if (c == "ATSI") { viva = false; if (linea != "STP22" || como["ATIIA"] != ((Dir == 0x17 || Dir == 0x03 || Dir == 0x09 || Dir == 0x44) ? (Dir | 0x80).ToString("X2") : Dir.ToString("X2")) || como["STPBR"] != Baudios.ToString()) return "BUS INIT: ...ERROR\r\r>"; viva = true; dioTitulos = repitio = false; Despertada++; cta = 0; cola.Clear(); foreach (var q in Quien) cola.Add(new KeyValuePair<int, byte[]>(0xF6, q == "\0" ? new byte[] { 0, 0x50, 4, 0xD4 - 0x40, 1 } : Encoding.ASCII.GetBytes(q))); manda = null; junta.Clear(); return "BUS INIT: ...OK\r\r>"; }
                if (c == "ATKW") return Entero ? "1:6B 2:8F\r\r>" : "1:01 2:8A\r\r>";
                if (!c.StartsWith("STPX", StringComparison.Ordinal)) return r; if (linea != "STP21" || !viva || como["STPCB"] != "0") { Mal.Add("habló sin despertarla: " + c); return "NO DATA\r\r>"; }
                string h = c.Substring(c.IndexOf("D:", StringComparison.Ordinal) + 2); h = h.Substring(0, h.IndexOf(',')); var b = Elm.Hex(h); if (Entero) return Mensaje(b); if (b.Length != 1) { Mal.Add("mandó más de un byte: " + c); return "NO DATA\r\r>"; }
                int v = Uno(b[0]); return v < 0 ? "NO DATA\r\r>" : v.ToString("X2") + " \r\r>";
            }
            // El bloque que le toca mandar. El primer largo ya lo tomó el adaptador
            void Arma() { var x = cola[0]; cola.RemoveAt(0); cta = (cta + 1) & 255; manda = new List<byte> { (byte)(x.Value.Length + 3), (byte)cta, (byte)x.Key }; manda.AddRange(x.Value); manda.Add(3); van = 0; }
            int Uno(byte v)
            {
                if (manda == null && junta.Count == 0 && Bloques.Count == pone && cola.Count > 0 && cta == 0) Arma();
                if (manda != null)
                {
                    if (v != (byte)~manda[van]) { Mal.Add("confirmó " + v.ToString("X2") + " y tocaba " + ((byte)~manda[van]).ToString("X2")); viva = false; return -1; }
                    if (Corta && Bloques.Contains("07") && van == 4) { viva = false; return -1; }
                    if (Repite && !repitio && van == 1) { repitio = true; van = 0; return manda[0]; }      // arranca el bloque de nuevo
                    int da = manda[++van]; if (van == manda.Count - 1) manda = null; return da;
                }
                junta.Add(v); if (junta.Count < junta[0] + 1) return (byte)~v; if (v != 3) Mal.Add("no terminó el bloque"); var p = junta.ToArray(); junta.Clear();
                if (p[1] != (byte)(cta + 1)) Mal.Add("número de bloque " + p[1] + " y tocaba " + (cta + 1)); cta = p[1]; string t = p[2].ToString("X2"); if (t != "09") Bloques.Add(t); pone = Bloques.Count;
                if (t == "06") { viva = false; Cerrada++; return -1; }
                if (t == "07") { cola.Clear(); cola.Add(new KeyValuePair<int, byte[]>(0xFC, Fallas)); }
                else if (t == "29") { if (p.Length != 5 || p[3] != 2) Mal.Add("grupo " + p[3]); cola.Clear(); if (Titulos != null && !dioTitulos) { dioTitulos = true; cola.Add(new KeyValuePair<int, byte[]>(0x02, Titulos)); } else cola.Add(new KeyValuePair<int, byte[]>(Titulos != null ? 0xF4 : 0xE7, Grupo)); dioTitulos &= Titulos != null; }
                else if (t != "09") Mal.Add("le mandó el bloque " + t);
                if (cola.Count == 0) cola.Add(new KeyValuePair<int, byte[]>(9, new byte[0])); Arma(); return manda[0];
            }
            string Mensaje(byte[] m)
            {
                int s = 0; for (int i = 0; i < m.Length - 1; i++) s += m[i]; if ((byte)s != m[m.Length - 1] || m[0] != 0x80 + m.Length - 4 || m[2] != 0xF1) Mal.Add("mensaje mal armado"); if (m[1] != OtroNumero) return "NO DATA\r\r>";
                string q = BitConverter.ToString(m, 3, m.Length - 4).Replace("-", ""); byte[] d;
                if (q == "1089") { sesion = true; d = new byte[] { 0x50, 0x89 }; } else if (q == "82") { viva = false; Cerrada++; d = new byte[] { 0xC2 }; }
                else if (q == "1802FF00" && sesion) { var l = new List<byte> { 0x58, (byte)(Fallas.Length / 3) }; l.AddRange(Fallas); d = l.ToArray(); }
                else if (q == "2102" && sesion) { var l = new List<byte> { 0x61, 0x02 }; l.AddRange(Grupo); d = l.ToArray(); }
                else { Mal.Add("le mandó " + q); d = new byte[] { 0x7F, m[3], 0x11 }; }
                string antes = q == "1802FF00" ? Arma(new byte[] { 0x7F, 0x18, 0x78 }) : ""; return antes + Arma(d) + "\r>";
            }
            string Arma(byte[] d) { var l = new List<byte> { (byte)(0x80 + d.Length), 0xF1, OtroNumero }; l.AddRange(d); int s = 0; foreach (var x in l) s += x; l.Add((byte)s); return BitConverter.ToString(l.ToArray()).Replace("-", " ") + " \r"; }
        }

        static Revision Leer(AutoVirtual a, Func<string, string, string> cambia, out PruebaModulos.CanalEspia canal, out Obd o)
        {
            a.DemoraMs = 0; canal = new PruebaModulos.CanalEspia(a) { Cambia = cambia }; o = new Obd(canal); o.Conectar(null); return o.Revisar(null, "", "");
        }
        // Queda grabado, y al abrirlo sin el auto se ve lo mismo
        static string Repite(AutoVirtual a, Func<string, string, string> cambia, string tipo, bool otro)
        {
            a.DemoraMs = 0; var reg = new Registrador(); reg.EmpezarConexion("prueba", false); var o = new Obd(new CanalRegistrado(new PruebaModulos.CanalEspia(a) { Cambia = cambia }, reg)); o.Conectar(null); reg.Conectado("prueba"); var rv = o.Revisar(null, "", ""); reg.Nota("Revisión terminada: x"); if (otro) { o.ProbarIdioma(rv, null); reg.Nota("Se probó otro idioma: x"); }
            string f = System.IO.Path.GetTempFileName(); foreach (var m in rv.Modulos) reg.Conocer(m.Vin); reg.Guardar(f); string texto = System.IO.File.ReadAllText(f), fin = rv.Vin.Substring(10), crudo = texto.Replace(" ", ""); var c = new CanalRepetido(f); var r = new Obd(c); r.Conectar(null); var v = r.Revisar(null, "", ""); if (c.HayOtroIdioma != otro) return "no se sabe que se probó"; if (otro) r.ProbarIdioma(v, null); System.IO.File.Delete(f);
            string antes = Cods(De(rv, tipo)), ahora = Cods(De(v, tipo)); if (antes != ahora) return "era " + antes + " y quedó " + ahora; if (c.SinEvidencia.Count > 0) return "preguntó algo que no estaba: " + c.SinEvidencia[0];
            if (tipo == "tablero" && De(v, tipo).Vin != "9BWCA05W070000000") return "chasis del tablero: " + De(v, tipo).Vin; string hex = BitConverter.ToString(Encoding.ASCII.GetBytes(fin.Substring(3))).Replace("-", ""); return texto.Contains(fin) || crudo.Contains(hex) ? "quedó a la vista el chasis" : "";
        }
        static ModuloLeido De(Revision rv, string tipo) { return rv.Modulos.Find(delegate(ModuloLeido m) { return m.Tipo == tipo; }); }
        static string Cods(ModuloLeido m) { if (m == null) return "no está"; var l = new List<string>(); foreach (var e in m.Errores) l.Add(e.Codigo + (e.Ahora ? "!" : "")); return m.Estado + "/" + m.Idioma + "/" + string.Join(" ", l.ToArray()); }
        static bool Mando(PruebaModulos.CanalEspia c, params string[] que) { return c.Mandado.Exists(delegate(string s) { return Array.IndexOf(que, s) >= 0; }); }
        static AutoVirtual Uno(string vin) { var a = AutoVirtual.Crear("sano"); a.Modulos.Clear(); a.Red.Clear(); a.Ecus[0].Vin = vin; a.Ecus[0].Pids.Remove(0xA6); return a; }

        public static string Casos()
        {
            var mal = new List<string>(); PruebaModulos.CanalEspia c; Obd o; Revision rv;
            // --- La tabla y el código dicen lo mismo
            foreach (var f in new[] { "gm:norma,gmlan", "renault:norma,kwpcan,lineak", "nissan:norma,kwpcan", "vw:norma,tp20,vwviejo", "psa:norma,kwp", "fiat:norma,linea50", "ford:norma,ford2" })
            {
                var l = new List<string>(); foreach (var i in IdiomasDb.Todos) if (i.Familia == f.Split(':')[0]) l.Add(i.Id); if (string.Join(",", l.ToArray()) != f.Split(':')[1]) mal.Add("orden de " + f + ": " + string.Join(",", l.ToArray()));
            }
            foreach (var i in IdiomasDb.Todos) { if (i.Nuevo != (i.En.Count > 0)) mal.Add(i.Familia + " " + i.Id + ": sin computadoras"); if (i.Saluda && i.En.Exists(delegate(DireccionModulo d) { return d.Tipo == "airbag"; })) mal.Add("al airbag no se le abre la charla: " + i.Id); }
            foreach (var x in new[] { "1089", "10C0", "1081", "14FF00", "04", "A98212", "A981FF", "2E0101", "3E", "81", "2F0101" }) if (LectorModulos.SoloLee(x)) mal.Add("SoloLee deja pasar " + x);

            // --- Chevrolet
            var a = AutoVirtual.Crear("cruze"); rv = Leer(a, null, out c, out o); var m = De(rv, "frenos");
            if (Cods(m) != "ok/gmlan/C0035" || m.Vin != rv.Vin || m.IdiomaNombre != "Chevrolet") mal.Add("Chevrolet, frenos: " + Cods(m)); foreach (var t in new[] { "carroceria", "direccion", "tablero" }) if (Cods(De(rv, t)) != "ok/gmlan/") mal.Add("Chevrolet, " + t + ": " + Cods(De(rv, t)));
            if (rv.Airbag != null) mal.Add("Chevrolet: leyó el airbag solo"); if (!o.PuedeAirbag(rv)) mal.Add("Chevrolet: no ofrece el airbag"); if (o.FaltaProbar(rv) != null) mal.Add("Chevrolet: ofrece otro idioma"); string no = PruebaModulos.NoEsLeer(c.Mandado); if (no.Length > 0) mal.Add("Chevrolet, no es leer: " + no);
            a.Motor(false); rv.Airbag = o.LeerAirbag("Chevrolet", null); if (Cods(rv.Airbag) != "ok/gmlan/") mal.Add("Chevrolet, airbag: " + Cods(rv.Airbag)); if (o.LeerPidMotor(0x05) == null) mal.Add("Chevrolet: después el motor no contesta");
            foreach (bool stn in new[] { false, true }) { a = AutoVirtual.Crear("cruze"); a.Stn = stn; string rep = Repite(a, null, "frenos", false); if (rep.Length > 0) mal.Add("Chevrolet guardado: " + rep); }
            { var t = new Tp20(); a = Uno(Chasis); a.Motor(false); string rep = Repite(a, t.Contestar, "frenos", true); if (rep.Length > 0) mal.Add("VW guardado: " + rep); var k = new Kwp(); a = Uno("93YBSR7RHEJ123456"); a.Motor(false); rep = Repite(a, k.Contestar, "frenos", true); if (rep.Length > 0) mal.Add("Renault guardado: " + rep); }
            // No hay nadie en ese idioma: dos llamadas y se deja
            a = AutoVirtual.Crear("cruze"); a.Modulos.RemoveAll(delegate(ModuloVirtual x) { return x.Gm; }); rv = Leer(a, null, out c, out o); if (Mando(c, "ATSH242") || Mando(c, "ATSH24C") || !Mando(c, "ATSH241") || rv.Modulos.Exists(delegate(ModuloLeido x) { return x.Idioma.Length > 0; }) || o.PuedeAirbag(rv)) mal.Add("Chevrolet mudo: insiste");
            // Dice que es otra · con el motor en marcha no puede · la lista se corta sin el final · la tabla entera no son fallas
            a = AutoVirtual.Crear("cruze"); a.Modulos.Find(delegate(ModuloVirtual x) { return x.Pide == "242"; }).Cargar("1AB0=58"); rv = Leer(a, null, out c, out o); if (De(rv, "direccion").Contesto || c.Mandado.IndexOf("ATCRA542") >= 0) mal.Add("Chevrolet: le preguntó las fallas a una que dice ser el airbag");
            a = AutoVirtual.Crear("cruze"); a.Modulos.Find(delegate(ModuloVirtual x) { return x.Pide == "243"; }).Ocupada = true; a.Motor(true); rv = Leer(a, null, out c, out o); if (!De(rv, "frenos").FaltoSaludo || De(rv, "frenos").Estado == "ok") mal.Add("Chevrolet ocupado: " + Cods(De(rv, "frenos")));
            // Cada código dice lo que dice General Motors, y lo que no se sabe va sin explicación: ni la rueda que no es, ni la pieza que no es
            foreach (var x in new[] { "C0035|gmlan|delantera izquierda", "C0040|gmlan|delantera derecha", "C0045|gmlan|trasera izquierda", "C0050|gmlan|trasera derecha", "C0398|gmlan|caja de transferencia", "C0460|gmlan|", "B1015|gmlan|", "C0040|kwpcan|", "00532|tp20|", "C0040|gm|pedal de freno", "P0420|gmlan|catalizador", "P0116|tp20|temperatura", "U0100|gmlan|comunicaci" })
            {
                var p = x.Split('|'); var io = CodigosDb.Buscar(p[0], p[1]); if (p[2].Length > 0 ? !io.Conocido || io.Titulo.ToLowerInvariant().IndexOf(p[2], StringComparison.Ordinal) < 0 : io.Conocido || io.Familia != p[1] || Piezas.DeCodigo(p[0], p[1]) != null || Fichas.DeCodigo(p[0], io.Familia).Certeza != "sindato") mal.Add("código " + x + ": " + io.Titulo);
            }
            if (Fichas.DeCodigo("C0040", "gmlan").Fuentes.Count == 0 || Fichas.De("computadora:gm:frenos:gmlan").Fuentes.Count < 4 || Fichas.De("computadora:gm:frenos:gmlan").Porque.IndexOf("Idioma nuevo", StringComparison.Ordinal) != 0) mal.Add("Chevrolet: no dice de dónde sale"); foreach (var i in IdiomasDb.Todos) foreach (var d in i.En) if (Fichas.De(d.Id).Fuentes.Count == 0) mal.Add("sin fuente: " + d.Id);
            rv = Leer(AutoVirtual.Crear("cruze"), delegate(string p, string r) { return p == "03A9811200000000" ? r.Replace("543 81 00 00 00 13 00 00 00\r", "") : r; }, out c, out o); if (De(rv, "frenos").Estado == "ok") mal.Add("Chevrolet: tomó por entera una lista cortada");
            bool fin; var li = LectorModulos.ListaGm(new List<string> { "543 81 40 35 5A 01 00 00 00", "543 81 40 40 02 12 00 00 00", "541 81 90 00 01 10 00 00 00", "543 81 00 00 00 13" }, "543", out fin); if (!fin || li.Count != 1 || li[0].Codigo != "C0040" || li[0].TipoFalla != 0x11 || !li[0].Ahora) mal.Add("Chevrolet: la lista se lee mal");

            // --- Renault: primero sin abrir nada; con permiso, se abre y se cierra
            foreach (bool calla in new[] { false, true })
            {
                var k = new Kwp { Calla = calla }; a = Uno("93YBSR7RHEJ123456"); a.Motor(false); rv = Leer(a, k.Contestar, out c, out o); m = De(rv, "frenos"); string q = "Renault" + (calla ? " callado" : "") + ": ";
                if (rv.Familia != "renault") { mal.Add(q + "familia " + rv.Familia); break; }
                if (m.Estado == "ok" || Mando(c, "10C0", "1081") || k.Abierto > 0) mal.Add(q + "abrió la charla sin permiso (" + Cods(m) + ")"); if (!calla && (m.Estado != "nosesabe" || m.Detalle != LectorModulos.OtroIdioma)) mal.Add(q + "no dice que habla otro idioma: " + m.Estado + ", " + m.Detalle);
                if (o.FaltaProbar(rv) == null) { mal.Add(q + "no lo ofrece"); continue; }
                c.Mandado.Clear(); o.ProbarIdioma(rv, null); m = De(rv, "frenos"); if (Cods(m) != "ok/kwpcan/C1035" || k.Abierto < 1 || k.Cerrado != k.Abierto) mal.Add(q + Cods(m) + ", abrió " + k.Abierto + " y cerró " + k.Cerrado);
                if (o.FaltaProbar(rv) != null) mal.Add(q + "lo ofrece de nuevo"); if (Mando(c, "ATSH752")) mal.Add(q + "le habló al airbag");
                foreach (var s in c.Mandado) if (!s.StartsWith("AT", StringComparison.Ordinal) && !s.StartsWith("01", StringComparison.Ordinal) && Array.IndexOf(new[] { "03", "07", "10C0", "1081", "2180", "17FF00", "" }, s) < 0) mal.Add(q + "le mandó " + s); if (o.LeerPidMotor(0x05) == null) mal.Add(q + "después el motor no contesta");
            }
            // El que contesta sin abrir nada se lee en la revisión, solo
            { var k = new Kwp { Abre = "" }; rv = Leer(Uno("93YBSR7RHEJ123456"), k.Contestar, out c, out o); if (Cods(De(rv, "frenos")) != "ok/kwpcan/C1035" || PruebaModulos.NoEsLeer(c.Mandado).Length > 0) mal.Add("Renault sin charla: " + Cods(De(rv, "frenos")) + " " + PruebaModulos.NoEsLeer(c.Mandado)); }
            // Con el motor en marcha no se prueba nada
            { var k = new Kwp(); a = Uno("93YBSR7RHEJ123456"); rv = Leer(a, k.Contestar, out c, out o); a.Motor(true); try { o.ProbarIdioma(rv, null); mal.Add("Renault: probó con el motor en marcha"); } catch (Exception ex) { if (ex.Message != Obd.SigueEnMarcha) mal.Add("Renault en marcha: " + ex.Message); } if (k.Abierto > 0) mal.Add("Renault: abrió con el motor en marcha"); }

            // --- Volkswagen
            foreach (var caso in new[] { "normal", "sin abrir", "espera", "se niega", "repite", "ninguna", "tablero" })
            {
                var t = new Tp20(); if (caso == "sin abrir") t.PideAbrir = false; t.Espera = caso == "espera"; t.Niega = caso == "se niega"; t.Repite = caso == "repite"; if (caso == "ninguna") t.Fallas = new byte[] { 0x58, 0x00 };
                if (caso == "tablero") { t.Dir = 0x17; t.Fallas = new byte[] { 0x58, 0x01, 0x40, 0x74, 0x60 }; t.Grupo2 = new byte[] { 0x61, 0x02, 0x24, 0x22, 0x26, 0x13, 0x10, 0x20, 0x31, 0x01, 0x02, 0x05, 0x0A, 0x80 }; }
                a = Uno(Chasis); a.Motor(false); rv = Leer(a, t.Contestar, out c, out o); if (Mando(c, "ATSPB") || t.Abierto > 0) mal.Add("VW " + caso + ": lo probó solo"); if (o.FaltaProbar(rv) == null) { mal.Add("VW " + caso + ": no lo ofrece (" + rv.Familia + ")"); continue; }
                o.ProbarIdioma(rv, null); m = De(rv, caso == "tablero" ? "tablero" : "frenos"); string da = Cods(m), va = caso == "se niega" ? "nocontesta//" : caso == "ninguna" ? "ok/tp20/" : caso == "tablero" ? "ok/tp20/P0116!" : "ok/tp20/00532 04613";
                if (da != va) mal.Add("VW " + caso + ": " + da); if (t.Mal.Count > 0) mal.Add("VW " + caso + ": " + string.Join(" | ", t.Mal.ToArray())); if (t.Cerrado != t.Abierto) mal.Add("VW " + caso + ": abrió " + t.Abierto + " y cerró " + t.Cerrado); if (caso == "sin abrir" && t.Sesiones > 0) mal.Add("VW: abrió sin hacer falta"); if (o.LeerPidMotor(0x05) == null) mal.Add("VW " + caso + ": después el motor no contesta");
                if (caso == "tablero") { var km = rv.Kms.Find(delegate(KmLeido x) { return x.Lugar == "tablero"; }); if (km == null || km.Km != 87420 || km.Certeza != "dudoso") mal.Add("VW, km del tablero: " + (km == null ? "no están" : km.Km.ToString())); }
            }
            // --- Volkswagen viejos, por el contacto 7. El motor también habla por ahí, o por la red (un Audi de 2007)
            foreach (var caso in new[] { "de a uno", "separados", "titulos", "arranca de nuevo", "se corta", "enteros", "por la red", "rápida", "nadie", "sin chip" })
            {
                var t = new Viejo { Juntos = caso != "separados", Repite = caso == "arranca de nuevo", Corta = caso == "se corta", Entero = caso == "enteros" }; if (caso == "rápida") t.Baudios = 10400; if (caso == "nadie") t.Baudios = 1;
                if (caso == "titulos") { t.Titulos = new byte[] { 0x24, 0x22, 0, 0x13, 0x10, 0 }; t.Grupo = new byte[] { 0x26, 0x20 }; } if (t.Entero) t.Fallas = new byte[] { 0x02, 0x14, 0x22, 0x40, 0x74, 0x60 };
                string q = "VW viejo, " + caso + ": "; a = AutoVirtual.Crear(caso == "por la red" ? "sano" : "viejo"); a.Modulos.Clear(); a.Red.Clear(); a.Stn = caso != "sin chip"; a.Ecus[0].Vin = ""; a.Motor(false); a.DemoraMs = 0;
                c = new PruebaModulos.CanalEspia(a) { Cambia = t.Contestar }; o = new Obd(c); o.Conectar(null); o.ChasisEscrito = Chasis; rv = o.Revisar(null, "", ""); if (t.Despertada > 0) mal.Add(q + "la despertó solo"); var of = o.FaltaProbar(rv);
                if (caso == "sin chip") { if (of != null) mal.Add(q + "lo ofrece"); continue; } if (of == null || (caso != "por la red" && of.Id != "vwviejo")) { mal.Add(q + "no lo ofrece (" + rv.Familia + ", " + rv.Protocolo + ")"); continue; }
                c.Mandado.Clear(); o.ProbarIdioma(rv, null); m = De(rv, "tablero"); string da = Cods(m), va = caso == "nadie" ? "no está" : caso == "se corta" ? "nosesabe/vwviejo/" : "ok/vwviejo/00532 P0116!";
                if (da != va && !(caso == "nadie" && !m.Contesto)) mal.Add(q + da); if (t.Mal.Count > 0) mal.Add(q + string.Join(" | ", t.Mal.ToArray())); if (caso != "se corta" && t.Cerrada != t.Despertada) mal.Add(q + "despertó " + t.Despertada + " y cerró " + t.Cerrada);
                if (!t.Entera()) mal.Add(q + "no dejó el adaptador como estaba"); if (o.LeerPidMotor(0x05) == null) mal.Add(q + "después el motor no contesta"); if (Mando(c, "ATIIA15", "ATIIA95", "ATIIA25")) mal.Add(q + "le habló al airbag o al inmovilizador");
                foreach (var b in t.Bloques) if (b != "07" && b != "29" && b != "06") mal.Add(q + "bloque " + b); if (caso == "nadie" || caso == "se corta") continue;
                var km = rv.Kms.Find(delegate(KmLeido x) { return x.Lugar == "tablero"; }); if (km == null || km.Km != 87420 || km.Certeza != "dudoso") mal.Add(q + "km " + (km == null ? "no están" : km.Km.ToString()));
                if (!t.Entero && (m.Vin != "9BWCA05W07T012345" || rv.VinOtro != m.Vin)) mal.Add(q + "chasis del tablero «" + m.Vin + "»");
            }
            { var t = new Viejo(); a = AutoVirtual.Crear("viejo"); a.Modulos.Clear(); a.Red.Clear(); a.Stn = true; a.Ecus[0].Vin = Chasis; a.Motor(false); string rep = Repite(a, t.Contestar, "tablero", true); if (rep.Length > 0) mal.Add("VW viejo guardado: " + rep); }
            // El que no contesta de ninguna otra forma: se le leen los km, las fallas y el chasis sin haber conectado con el motor
            foreach (var caso in new[] { "contesta", "nadie", "en marcha", "sin chip" })
            {
                var t = new Viejo(); if (caso == "nadie") t.Baudios = 1; a = AutoVirtual.Crear("viejo"); a.Stn = caso != "sin chip"; a.DemoraMs = 0;
                c = new PruebaModulos.CanalEspia(a) { Cambia = delegate(string p, string r) { return p == "ATRV" ? (caso == "en marcha" ? "14.1V" : "12.3V") + "\r\r>" : t.Contestar(p, p == "0100" ? "UNABLE TO CONNECT\r\r>" : r); } }; o = new Obd(c); string x = "";
                try { x = o.LeerVwMudo(null).Texto(); } catch (Exception ex) { x = ex.Message; } if (Mando(c, "0100")) mal.Add("VW mudo, " + caso + ": le preguntó al motor de la forma de siempre"); if (t.Mal.Count > 0) mal.Add("VW mudo: " + string.Join(" | ", t.Mal.ToArray())); if (t.Despertada != t.Cerrada || !t.Entera()) mal.Add("VW mudo, " + caso + ": no cerró o no dejó el adaptador como estaba");
                bool va = caso == "contesta" ? x.Contains("87.420") && x.Contains("9BWCA05W07T012345") && x.Contains("P0116") && x.Contains("Motor: no contestó") : caso == "nadie" ? x.StartsWith("Tampoco", StringComparison.Ordinal) : caso == "en marcha" ? x == Obd.SigueEnMarcha : x.Contains("vLinker"); if (!va) mal.Add("VW mudo, " + caso + ": " + x);
            }
            // Km de toda la vida: el motor dice si lo tiene
            foreach (var x in new[] { "4917000003E8000F424000002710000C3500|100000", "491701000003E8000F424000002710000C3500|100000", "4917000F4241000F424000002710000C3500|", "4917000003E8FFFFFFFF00002710000C3500|", "4917000003E8000F42400000000100000001|", "4917000F4240|", "4917000003E8000F424000002710FFFFFFFF|100000" })
            { double k = Obd.KmDeVida(Elm.Hex(x.Split('|')[0])); if (x.Split('|')[1].Length == 0 ? !double.IsNaN(k) : k != double.Parse(x.Split('|')[1])) mal.Add("km de vida " + x + ": " + k); }
            if (!Obd.Ofrece09(Elm.Hex("490000000200"), 0x17) || Obd.Ofrece09(Elm.Hex("4900FFFFFDFF"), 0x17) || !Obd.Ofrece09(Elm.Hex("49000100000200"), 0x17)) mal.Add("lista del servicio 09");
            foreach (var marca in new[] { "100000", "60000" })
            {
                a = Uno(Chasis); a.Motor(false); c = new PruebaModulos.CanalEspia(a) { Cambia = delegate(string p, string r) { return p == "0900" ? "7E8 06 49 00 55 40 02 00\r\r>" : p == "0917" ? "7E8 10 12 49 17 00 00 03 E8\r7E8 21 00 0F 42 40 00 00 27\r7E8 22 10 00 0C 35 00 00 00\r\r>" : r; } }; o = new Obd(c); o.Conectar(null); rv = o.Revisar(null, "", marca);
                var k = rv.Kms.Find(delegate(KmLeido x) { return x.Lugar == "devida"; }); if (k == null || k.Km != 100000 || k.Certeza != "dudoso") mal.Add("km de vida: no los sumó"); else if (marca == "100000" ? rv.Km.Nivel == "ok" || k.Contra == "mas" : k.Contra != "mas" || rv.Km.Nivel == "problema") mal.Add("km de vida con " + marca + ": " + rv.Km.Nivel + ", " + rv.Km.Titulo);
            }
            // El año: la misma letra es de los 90 y de treinta años después
            foreach (var x in new[] { "V||2026|1997", "W||2027|1998", "V||2027|2027", "V|ISO 15765-4 CAN (11 bits, 500 kbps)|2026|2027", "V|ISO 9141-2 (K-line)|2027|1997", "T|ISO 9141-2 (K-line)|2026|1996", "H|ISO 14230-4 KWP2000 (K-line, inicio rápido)|2026|2017", "G|ISO 15765-4 CAN (11 bits, 500 kbps)|2026|2016", "W|ISO 15765-4 CAN (11 bits, 500 kbps)|2026|1998", "9||2026|2009", "T||2026|2026", "Y||2026|2000", "Z||2026|" })
            { var p = x.Split('|'); string an = Vin.Anio("9BWZZZ1KZ" + p[0] + "P500123", p[1], new DateTime(int.Parse(p[2]), 12, 31)); if (an != p[3]) mal.Add("año " + x + ": " + an); }
            foreach (byte b in new byte[] { 0x04, 0x05, 0x0C, 0x21, 0x22, 0x28, 0x2A, 0x2B, 0x10, 0x03, 0x0B, 0x18, 0x19 }) if (LectorModulos.BloqueSoloLee(b)) mal.Add("deja pasar el bloque " + b.ToString("X2"));
            foreach (var x in new[] { "5Z0920801A  KOMBIINSTR. |", "WVWKG61JX4D132003 VWZ7Z0D9296273|WVWKG61JX4D132003", "XX9BWCA05W07T012345VWZ7Z0|9BWCA05W07T012345", "8AFAR22N9HJ000353 |", "9BWCA05W07T0123456|" }) if (LectorModulos.ChasisDe(x.Split('|')[0]) != x.Split('|')[1]) mal.Add("chasis de «" + x + "»");
            // --- Un minuto del motor
            double seg = Obd.SegundosMinuto; Obd.SegundosMinuto = 2;
            try
            {
                a = AutoVirtual.Crear("sano"); a.Motor(true); rv = Leer(a, null, out c, out o); a.Motor(true); c.Mandado.Clear(); var mi = o.GrabarMinuto(rv, null, null); string ids = ""; foreach (var s in mi.Series) ids += s.Id + " "; if (ids != "rpm temp carga mezcla ") mal.Add("minuto: " + ids); if (PruebaModulos.NoEsLeer(c.Mandado).Length > 0) mal.Add("minuto: no es leer");
                var v2 = MinutoMotor.De(mi.ATexto()); if (v2 == null || v2.Series.Count != mi.Series.Count || v2.Series[0].Puntos.Count != mi.Series[0].Puntos.Count || v2.Series[0].Texto != mi.Series[0].Texto) mal.Add("minuto: no vuelve igual"); if (mi.Series[0].Puntos.Count < 20) mal.Add("minuto: pocos puntos, " + mi.Series[0].Puntos.Count);
                a.Motor(false); try { o.GrabarMinuto(rv, null, null); mal.Add("minuto: grabó con el motor apagado"); } catch (Exception ex) { if (ex.Message != Obd.SigueApagado) mal.Add("minuto apagado: " + ex.Message); }
                a = AutoVirtual.Crear("sano"); a.Motor(true); int n = 0; bool c2 = false; rv = Leer(a, delegate(string p, string r) { return p == "010D" && ++n > 0 && c2 ? "7E8 03 41 0D 14\r\r>" : r; }, out c, out o); c2 = true; try { o.GrabarMinuto(rv, null, null); mal.Add("minuto: grabó andando"); } catch (Exception ex) { if (ex.Message != Obd.SeMovioGrabando) mal.Add("minuto andando: " + ex.Message); }
                foreach (var x in new[] { "", "hola", "2026-12-30 14:20;60", "2026-12-30 14:20;60;rpm=", "2026-12-30 14:20;60;nada=1:2" }) if (MinutoMotor.De(x) != null) mal.Add("minuto: tomó por bueno «" + x + "»");
            }
            finally { Obd.SegundosMinuto = seg; }
            return string.Join("; ", mal.ToArray());
        }
    }
}

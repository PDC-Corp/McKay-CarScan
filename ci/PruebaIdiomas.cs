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
            string hex = BitConverter.ToString(Encoding.ASCII.GetBytes(fin.Substring(3))).Replace("-", ""); return texto.Contains(fin) || crudo.Contains(hex) ? "quedó a la vista el chasis" : "";
        }
        static ModuloLeido De(Revision rv, string tipo) { return rv.Modulos.Find(delegate(ModuloLeido m) { return m.Tipo == tipo; }); }
        static string Cods(ModuloLeido m) { if (m == null) return "no está"; var l = new List<string>(); foreach (var e in m.Errores) l.Add(e.Codigo + (e.Ahora ? "!" : "")); return m.Estado + "/" + m.Idioma + "/" + string.Join(" ", l.ToArray()); }
        static bool Mando(PruebaModulos.CanalEspia c, params string[] que) { return c.Mandado.Exists(delegate(string s) { return Array.IndexOf(que, s) >= 0; }); }
        static AutoVirtual Uno(string vin) { var a = AutoVirtual.Crear("sano"); a.Modulos.Clear(); a.Red.Clear(); a.Ecus[0].Vin = vin; a.Ecus[0].Pids.Remove(0xA6); return a; }

        public static string Casos()
        {
            var mal = new List<string>(); PruebaModulos.CanalEspia c; Obd o; Revision rv;
            // --- La tabla y el código dicen lo mismo
            foreach (var f in new[] { "gm:norma,gmlan", "renault:norma,kwpcan,lineak", "nissan:norma,kwpcan", "vw:norma,tp20", "psa:norma,kwp", "fiat:norma,linea50", "ford:norma,ford2" })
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

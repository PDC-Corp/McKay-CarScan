// MCKAY CARSCAN - Lectura completa: le pregunta al auto todo lo que se puede LEER, para guardarlo en un archivo y mirarlo después
// Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE).
//
// La revisión pregunta lo que hace falta para decidir. Esto pregunta todo lo demás que el auto dice tener, y anota qué no contestó.
// SOLO LEE: servicios 01, 02, 03, 06, 07, 09, 0A de la norma y 19 02, 19 04, 19 06 y 22 a cada computadora. El airbag no entra: tiene su botón.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;

namespace McKayCarScan
{
    // Cómo salió cada parte. ok · parcial (faltó algo) · fallo (no se pudo leer) · nocontesta (se le habló y se quedó callada) · notiene (el auto no lo da: es normal)
    public class ParteLeida
    {
        public string Nombre = "", Estado = "ok", Detalle = "";
        public int Pedidos, Bien;
        public readonly List<string> Falto = new List<string>();
    }

    public class LecturaCompleta
    {
        public readonly List<ParteLeida> Partes = new List<ParteLeida>();
        public string Archivo = "";
        public EscuchaLeida Escucha;         // lo que se oyó en la red, si se llegó a escuchar
        public string Corte = "";            // por qué se cortó. "" = llegó al final
        public bool LaCortaron;              // la cortó la persona
        public int Pedidos, Bien, Reinicios, Danadas;
        public double Segundos;

        public List<ParteLeida> Mal { get { return Partes.FindAll(delegate(ParteLeida p) { return p.Estado == "fallo" || p.Estado == "parcial"; }); } }
        public List<ParteLeida> Calladas { get { return Partes.FindAll(delegate(ParteLeida p) { return p.Estado == "nocontesta"; }); } }
        static string Nombres(List<ParteLeida> l) { var s = new List<string>(); foreach (var p in l) s.Add(p.Nombre); return string.Join(", ", s.ToArray()); }
        // Las que no contestaron pueden ser veinte: se nombran las primeras, que son las de siempre
        static string Primeras(List<ParteLeida> l) { return l.Count <= 7 ? Nombres(l) : Nombres(l.GetRange(0, 5)) + " y " + (l.Count - 5) + " más"; }
        // En una frase, qué falló y con qué no se pudo hablar
        public string Texto
        {
            get
            {
                var s = new StringBuilder();
                if (Corte.Length > 0) s.Append(Corte);
                var no = Mal.FindAll(delegate(ParteLeida p) { return p.Estado == "fallo"; }); var medio = Mal.FindAll(delegate(ParteLeida p) { return p.Estado == "parcial"; });
                if (no.Count > 0) s.Append(s.Length > 0 ? " " : "").Append("No se pudo leer: " + Nombres(no) + ".");
                if (medio.Count > 0) s.Append(s.Length > 0 ? " " : "").Append("Faltó algo en: " + Nombres(medio) + ".");
                if (Calladas.Count > 0) s.Append(s.Length > 0 ? " " : "").Append("No contestaron: " + Primeras(Calladas) + ". No es una falla: puede que este auto no las tenga.");
                if (Reinicios > 0) s.Append(s.Length > 0 ? " " : "").Append("El adaptador se reinició " + (Reinicios == 1 ? "una vez" : Reinicios + " veces") + ": fijate que esté bien enchufado.");
                return s.Length > 0 ? s.ToString() : "El auto contestó todo lo que se le preguntó.";
            }
        }
        // ok · atencion · problema
        public string Nivel { get { return Corte.Length > 0 && !LaCortaron ? "problema" : LaCortaron || Mal.Count > 0 ? "atencion" : "ok"; } }
        public string Titulo
        {
            get
            {
                if (LaCortaron) return "La cortaste antes de que termine";
                if (Corte.Length > 0) return "Se cortó la comunicación";
                int n = Mal.Count;
                return n == 0 ? (Calladas.Count == 0 ? "Se leyó todo" : "Se leyó todo lo que el auto contestó") : Mal.Exists(delegate(ParteLeida p) { return p.Estado == "fallo"; }) ? (n == 1 ? "Se leyó, pero una parte falló" : "Se leyó, pero fallaron " + n + " partes") : n == 1 ? "Se leyó, pero faltó algo en una parte" : "Se leyó, pero faltó algo en " + n + " partes";
            }
        }
    }

    public partial class Obd
    {
        // Lo que se le pregunta a cada computadora sobre ella misma (norma ISO 14229: pieza, programa, proveedor, serie)
        static readonly string[] Identidad = { "22F190", "22F187", "22F188", "22F189", "22F18A", "22F18B", "22F18C", "22F191", "22F192", "22F193", "22F194", "22F195", "22F197", "22F19E" };
        // Lo que se graba en marcha, si el auto lo tiene
        static readonly int[] Movido = { 0x0C, 0x0D, 0x05, 0x04, 0x06, 0x07, 0x08, 0x09, 0x0B, 0x0E, 0x0F, 0x10, 0x11, 0x14, 0x15, 0x24, 0x34, 0x23, 0x42, 0x44, 0x5C, 0x2F };
        const int ErroresConDetalle = 12;    // por computadora

        LecturaCompleta lc;
        Func<bool> cortar;
        class Cortada : Exception { }

        // Un pedido: cuenta si llegó bien. true = contestó (aunque sea que no lo tiene)
        List<Mensaje> Preguntar(ParteLeida p, string pedido, string nombre, bool tieneQueEstar, LectorModulos lector, string contesta)
        {
            if (cortar != null && cortar()) throw new Cortada();
            var ms = lector == null ? elm.Pedir(pedido, 2500) : lector.Pedir(pedido, contesta);
            bool mal = ms.Count == 0 ? elm.UltimaLectura == Lectura.Fallo && !elm.UltimaNegada : elm.UltimaDanada;
            if (tieneQueEstar && ms.Count == 0 && !elm.UltimaNegada) mal = true;
            if (mal)
            {
                // Una segunda oportunidad, con calma
                Thread.Sleep(150);
                var otra = lector == null ? elm.Pedir(pedido, 5000) : lector.Pedir(pedido, contesta);
                if (otra.Count > 0) ms = otra;
                mal = otra.Count == 0 ? (tieneQueEstar || elm.UltimaLectura == Lectura.Fallo) && !elm.UltimaNegada : elm.UltimaDanada;
            }
            p.Pedidos++; lc.Pedidos++;
            if (mal) { p.Falto.Add(nombre); if (ms.Count > 0) lc.Danadas++; } else { p.Bien++; lc.Bien++; }
            return ms;
        }

        ParteLeida Parte(string nombre) { var p = new ParteLeida { Nombre = nombre }; lc.Partes.Add(p); return p; }

        static string Lista(List<string> l, int max)
        {
            var sin = new List<string>(); foreach (var x in l) if (!sin.Contains(x)) sin.Add(x);
            return sin.Count <= max ? string.Join(", ", sin.ToArray()) : string.Join(", ", sin.GetRange(0, max).ToArray()) + " y " + (sin.Count - max) + " más";
        }

        // Cierra una parte con lo que faltó. bien: qué decir si salió todo
        static void Cerrar(ParteLeida p, string bien)
        {
            if (p.Falto.Count == 0) { p.Estado = "ok"; p.Detalle = bien; }
            else { p.Estado = p.Bien == 0 ? "fallo" : "parcial"; p.Detalle = (p.Bien == 0 ? "No contestó: " : "No llegó bien: ") + Lista(p.Falto, 5) + "."; }
        }

        static string NombrePid(int pid)
        {
            DefPid d; return Pids.Tabla.TryGetValue(pid, out d) ? d.Nombre : "dato " + pid.ToString("X2");
        }

        // De un mapa de 32 lugares, cuáles tiene
        static void DelMapa(byte[] d, int desde, int baseN, List<int> tiene)
        {
            for (int i = 0; i < 32 && desde + i / 8 < d.Length; i++) if ((d[desde + i / 8] & (1 << (7 - i % 8))) != 0 && !tiene.Contains(baseN + i + 1)) tiene.Add(baseN + i + 1);
        }

        public LecturaCompleta LeerCompleta(string marca, int segundosEnVivo, Func<bool> seCorta, Action<string, int> avisar, Action<string> nota)
        {
            if (avisar == null) avisar = delegate { };
            if (nota == null) nota = delegate { };
            lc = new LecturaCompleta(); cortar = seCorta;
            var reloj = System.Diagnostics.Stopwatch.StartNew();
            int reinicios = elm.Reinicios;
            nota("LECTURA COMPLETA: empieza");
            try
            {
                AsegurarAdaptador();
                CompletaDatos(avisar);
                CompletaErrores(avisar);
                CompletaFoto(avisar);
                CompletaPruebas(avisar);
                CompletaIdentidad(avisar);
                CompletaComputadoras(marca, avisar);
                CompletaEnVivo(segundosEnVivo, avisar);
                CompletaEscucha(marca, avisar, nota);
            }
            catch (Cortada) { lc.LaCortaron = true; lc.Corte = "La cortaste vos. Lo que se había leído quedó guardado."; }
            catch (AdaptadorMudo ex) { lc.Corte = ex.Message; }
            catch (Exception ex) { lc.Corte = ex.Message; }
            lc.Reinicios = elm.Reinicios - reinicios;
            // La parte que se estaba leyendo cuando se cortó
            if (lc.Corte.Length > 0 && lc.Partes.Count > 0) { var u = lc.Partes[lc.Partes.Count - 1]; if (u.Detalle.Length == 0) { u.Estado = u.Bien == 0 && !lc.LaCortaron ? "fallo" : "parcial"; u.Detalle = "Se cortó acá. Lo que sigue no se leyó."; } }
            lc.Segundos = reloj.Elapsed.TotalSeconds;
            foreach (var p in lc.Partes) nota("Parte: " + p.Nombre + " · " + p.Estado + " · " + p.Bien + " de " + p.Pedidos + " · " + p.Detalle + (p.Falto.Count > 0 ? " · faltó: " + string.Join(", ", p.Falto.ToArray()) : ""));
            nota((lc.Corte.Length > 0 ? "LECTURA COMPLETA CORTADA: " + lc.Corte : "LECTURA COMPLETA: terminó") + " · " + lc.Bien + " de " + lc.Pedidos + " pedidos · el adaptador se reinició " + lc.Reinicios + " veces · " + lc.Segundos.ToString("0", CultureInfo.InvariantCulture) + " s");
            var r = lc; lc = null; cortar = null; return r;
        }

        void CompletaDatos(Action<string, int> avisar)
        {
            var p = Parte("Datos del motor");
            var pids = new List<int>(); foreach (int x in soportados) if (x % 0x20 != 0) pids.Add(x);
            pids.Sort(); pids.Insert(0, 0);
            for (int b = 0x20; b <= 0xC0; b += 0x20) if (soportados.Contains(b)) pids.Add(b);
            for (int i = 0; i < pids.Count; i++)
            {
                avisar("Leyendo todos los datos del motor (" + (i + 1) + " de " + pids.Count + ")...", 1 + i * 19 / pids.Count);
                // El 02 solo contesta si hay una foto de la falla guardada
                Preguntar(p, "01" + pids[i].ToString("X2"), pids[i] % 0x20 == 0 ? "la lista de datos" : NombrePid(pids[i]), pids[i] != 0x02, null, "");
            }
            if (mapasIncompletos) p.Falto.Add("parte de la lista de datos que ofrece el auto");
            Cerrar(p, "Los " + p.Bien + " que ofrece este auto.");
        }

        void CompletaErrores(Action<string, int> avisar)
        {
            var p = Parte("Fallas del motor");
            string[][] q = { new[] { "0101", "la luz de falla" }, new[] { "03", "las guardadas" }, new[] { "07", "las pendientes" }, new[] { "0A", "las permanentes" } };
            for (int i = 0; i < q.Length; i++)
            {
                avisar("Leyendo las fallas otra vez, para comparar...", 21 + i);
                // En los autos viejos el que no tiene errores puede callarse, y los permanentes muchos no los tienen
                var ms = Preguntar(p, q[i][0], q[i][1], i == 0 || elm.EsCan && i < 3, null, "");
                if (ms.Count == 0 && i == 3 && !p.Falto.Contains(q[i][1])) p.Detalle = " Las permanentes no las tiene (es común).";
            }
            string extra = p.Detalle; Cerrar(p, "La luz de falla y las listas de fallas." + extra);
        }

        void CompletaFoto(Action<string, int> avisar)
        {
            var p = Parte("Foto del momento de la falla");
            avisar("Buscando la foto del momento de la falla...", 26);
            var tiene = new List<int>(); bool vacia = false;
            foreach (var m in Preguntar(p, "020200", "el código que la provocó", false, null, "")) if (m.Datos.Length >= 5) { if (m.Datos[3] != 0 || m.Datos[4] != 0) tiene.Add(0x02); else vacia = true; }
            // Sin código que la provoque no hay foto, aunque el auto diga qué datos guardaría
            for (int b = 0; b <= 0xC0 && (!vacia || tiene.Contains(0x02)); b += 0x20)
            {
                int antes = tiene.Count;
                foreach (var m in Preguntar(p, "02" + b.ToString("X2") + "00", "la lista", false, null, "")) if (m.Datos.Length >= 7) DelMapa(m.Datos, 3, b, tiene);
                if (tiene.Count == antes || !tiene.Contains(b + 0x20)) break;
            }
            tiene.Remove(0x02); tiene.RemoveAll(delegate(int x) { return x % 0x20 == 0; }); tiene.Sort();
            for (int i = 0; i < tiene.Count; i++)
            {
                avisar("Leyendo la foto del momento de la falla (" + (i + 1) + " de " + tiene.Count + ")...", 26 + i * 6 / tiene.Count);
                Preguntar(p, "02" + tiene[i].ToString("X2") + "00", NombrePid(tiene[i]), false, null, "");
            }
            Cerrar(p, tiene.Count == 0 ? "No tiene ninguna guardada: es lo normal si no hay fallas." : "Con " + tiene.Count + " datos de ese momento.");
            if (p.Falto.Count == 0 && tiene.Count == 0) p.Estado = "notiene";
        }

        void CompletaPruebas(Action<string, int> avisar)
        {
            var p = Parte("Autochequeos del motor");
            var tiene = new List<int>(); int leidas = 0;
            for (int b = 0; b <= 0xE0; b += 0x20)
            {
                avisar("Leyendo los autochequeos...", 33);
                // En CAN: 46 00 y el mapa. En los viejos: 46 00 FF y el mapa
                foreach (var m in Preguntar(p, "06" + b.ToString("X2"), "la lista", false, null, "")) if (m.Datos.Length >= 6) DelMapa(m.Datos, m.Datos.Length >= 7 && !elm.EsCan ? 3 : 2, b, tiene);
                if (!tiene.Contains(b + 0x20)) break;
            }
            tiene.RemoveAll(delegate(int x) { return x % 0x20 == 0; }); tiene.Sort();
            for (int i = 0; i < tiene.Count; i++)
            {
                avisar("Leyendo los autochequeos (" + (i + 1) + " de " + tiene.Count + ")...", 33 + i * 12 / tiene.Count);
                if (Preguntar(p, "06" + tiene[i].ToString("X2"), "el " + tiene[i].ToString("X2"), false, null, "").Count > 0) leidas++;
            }
            Cerrar(p, tiene.Count == 0 ? "Este auto no los informa." : "Leídos " + leidas + " de " + tiene.Count + ".");
            if (p.Falto.Count == 0 && tiene.Count == 0) p.Estado = "notiene";
        }

        void CompletaIdentidad(Action<string, int> avisar)
        {
            var p = Parte("Identificación del auto");
            avisar("Leyendo la identificación del auto...", 46);
            var tiene = new List<int>();
            foreach (var m in Preguntar(p, "0900", "la lista", false, null, "")) if (m.Datos.Length >= 6) DelMapa(m.Datos, m.Datos.Length >= 7 && !elm.EsCan ? 3 : 2, 0, tiene);
            if (!tiene.Contains(0x02)) tiene.Add(0x02);
            tiene.RemoveAll(delegate(int x) { return x % 0x20 == 0; }); tiene.Sort();
            bool chasis = false, blanco = false;
            for (int i = 0; i < tiene.Count; i++)
            {
                avisar("Leyendo la identificación del auto (" + (i + 1) + " de " + tiene.Count + ")...", 46 + i * 5 / tiene.Count);
                string n = tiene[i] == 0x02 ? "el número de chasis" : tiene[i] == 0x04 ? "la versión del programa" : tiene[i] == 0x06 ? "la verificación del programa" : tiene[i] == 0x08 || tiene[i] == 0x0B ? "los contadores de uso" : "el dato " + tiene[i].ToString("X2");
                var hubo = Preguntar(p, "09" + tiene[i].ToString("X2"), n, false, null, "");
                if (tiene[i] == 0x02) { chasis = TextoModo9(hubo, 0x02).Length > 0; blanco = hubo.Count > 0 && !chasis; }
            }
            Cerrar(p, chasis ? "Número de chasis, programa del motor y contadores." : blanco ? "Programa del motor y contadores. El número de chasis está en blanco: la computadora no lo tiene cargado." : "El auto no informa el número de chasis por acá: pasa en autos viejos.");
        }

        class AQuien { public string Nombre, Pide, Contesta; public bool DeLaMarca; }

        // La dirección para hablarle a una que contestó sola: 7E8 -> 7E0 · 18DAF110 -> 18DA10F1
        static string DireccionDe(string ecu)
        {
            if (ecu.Length == 3 && ecu.StartsWith("7E", StringComparison.Ordinal)) { int n = Uri.IsHexDigit(ecu[2]) ? Uri.FromHex(ecu[2]) : 0; return n >= 8 ? "7E" + (n - 8).ToString("X") : ""; }
            return ecu.Length == 8 && ecu.StartsWith("18DAF1", StringComparison.Ordinal) ? "18DA" + ecu.Substring(6) + "F1" : "";
        }

        void CompletaComputadoras(string marca, Action<string, int> avisar)
        {
            string familia = FamiliaActual = ModulosDb.Familia(marca);
            if (elm.Protocolo == 0 || !elm.EsCan)
            {
                CompletaMotorViejo(familia, avisar);
                if (elm.Protocolo != 0 && familia == "fiat" && CompletaLinea50(avisar)) return;
                var v = Parte("Las demás computadoras"); v.Estado = elm.Protocolo == 0 ? "fallo" : "notiene";
                v.Detalle = elm.Protocolo == 0 ? "No se pudo saber cómo habla este auto." : Obd.ConexionVieja; return;
            }
            var l = new List<AQuien>();
            foreach (var e in ecus) { string d = DireccionDe(e); if (d.Length > 0) { string n = Modulo(e); l.Add(new AQuien { Nombre = n == "Motor" ? "Computadora del motor" : n == "Caja" ? "Computadora de la caja" : n, Pide = d, Contesta = e }); } }
            foreach (var d in ModulosDb.De(familia, ChasisActual))
                if (d.Tipo != "airbag" && LectorModulos.MismaForma(elm, d.Pide) && !NoEsta(familia, d) && !l.Exists(delegate(AQuien x) { return x.Pide == d.Pide; })) l.Add(new AQuien { Nombre = d.Tipo == "motor" ? "Lo que guarda la computadora del motor" : ModulosDb.Nombre(d.Tipo), Pide = d.Pide, Contesta = d.Contesta, DeLaMarca = true });
            if (familia.Length == 0 || ModulosDb.De(familia).Count == 0)
            {
                var s = Parte("Frenos, dirección y tablero"); s.Estado = "notiene"; s.Detalle = familia.Length == 0 ? "No se sabe la marca, y sin eso no se sabe dónde preguntarles." : "Todavía no sabemos dónde contestan en esta marca.";
            }
            var lector = new LectorModulos(this); var mudas = new List<KeyValuePair<ParteLeida, AQuien>>();
            ParteLeida p = null;
            try
            {
                for (int i = 0; i < l.Count; i++)
                {
                    var a = l[i];
                    p = Parte(a.Nombre);
                    avisar("Preguntándole a otra computadora: " + a.Nombre.ToLowerInvariant().Replace("abs", "ABS") + "...", 52 + i * 26 / l.Count);
                    // Nunca con el auto andando. Se mira antes de cada una
                    if (i > 0 && !lector.Salir()) throw new Exception("Después de preguntarle a otra computadora, el motor dejó de contestar. Desconectá, volvé a conectar y probá de nuevo.");
                    bool sabe, anda = SeMueve(out sabe);
                    if (anda || !sabe) { p.Estado = "fallo"; p.Detalle = anda ? SeMovia : NoSeSabeSiEstaParado; break; }
                    lector.MotorApagado = familia == "psa" && LectorModulos.EsKwp(a.Pide) && EstaApagado(); LeerUna(p, a, lector, familia);
                    if (lector.AdaptadorNoPuede) { p.Estado = "fallo"; p.Detalle = "Este adaptador no puede preguntarle a cada computadora: le faltan comandos."; break; }
                    if (p.Estado == "nocontesta") mudas.Add(new KeyValuePair<ParteLeida, AQuien>(p, a));
                }
                // En los Ford y los Mazda, las que no contestaron pueden estar por los contactos 3 y 11, igual que al revisar
                var reg = elm.Canal as CanalRepetido; if ((familia == "ford" || familia == "mazda") && mudas.Count > 0 && !lector.AdaptadorNoPuede && (reg == null || reg.SeGrabo("STP53")) && lector.Salir())
                {
                    string va = VelocidadDeLaSegunda();
                    for (int i = 0; va.Length > 0 && i < mudas.Count; i++)
                    {
                        p = mudas[i].Key; var a = mudas[i].Value; if (a.Pide.StartsWith("7E", StringComparison.Ordinal)) continue;
                        avisar("Preguntándole por otros contactos: " + a.Nombre.ToLowerInvariant().Replace("abs", "ABS") + "...", 78); if (!lector.Salir()) break; bool sabe; if (SeMueve(out sabe) || !sabe) break;
                        if (!lector.PasarASegundaLinea(va)) break; p.Falto.Clear(); LeerUna(p, a, lector, familia);
                    }
                }
            }
            finally { if (!lector.Salir() && lc.Corte.Length == 0 && p != null) { p.Estado = "parcial"; p.Detalle = "Después de preguntarle, el motor no volvió a contestar. Desconectá y volvé a conectar."; } }
        }

        // El tablero y la carrocería de los Fiat, por la red de 50. Falso: no se les puede preguntar. Lo que se les pide es lo que contestaron en un Palio 2017; lo de las llaves (21A3 y 21A4), nunca
        static readonly Dictionary<string, string> De50 = new Dictionary<string, string> {
            { "7B0:85", "0B 0C 21 23 24 25 26 27 28 29 2A 2B 2C 2D 2E 30 31 32 33 34 38 39 3B 3C 3D 82 83" },
            { "7B0:04", "0B 23 26 27 2A 2B 2D 30 31 32 33 34 35 36 39 3A 3B 3C 3E 82 A1 A2 AA C0 C1 C2 C3 C7" } };
        bool CompletaLinea50(Action<string, int> avisar)
        {
            var reg = elm.Canal as CanalRepetido; if (reg != null ? !reg.SeGrabo("ATCEA85") : !Oyo50) return false;
            var lector = new LectorModulos(this); ParteLeida p = null; int n = 0;
            try
            {
                foreach (var d in ModulosDb.Linea50)
                {
                    if (n++ > 0 && !lector.Salir()) throw new Exception("Después de preguntarle al tablero, el motor dejó de contestar. Desconectá, volvé a conectar y probá de nuevo.");
                    p = Parte(ModulosDb.Nombre(d.Tipo)); avisar("Preguntándole a otra computadora: " + p.Nombre.ToLowerInvariant() + "...", 70 + n * 4);
                    if (!EstaApagado()) { p.Estado = "notiene"; p.Detalle = ApagarloParaLeer; continue; }
                    lector.MotorApagado = true;
                    if (!lector.PasarALinea50() || !lector.Entrar(d.Pide, d.Contesta)) { p.Estado = "fallo"; p.Detalle = "No se le pudo preguntar: el adaptador no contestó bien."; continue; }
                    if (!lector.AbrirCharla("1A80", d.Tipo == "tablero" ? "2121" : "2123")) { p.Estado = "nocontesta"; p.Detalle = "Puede que este auto hable de otra forma."; continue; }
                    int errores = -1, datos = 0; foreach (var m in Preguntar(p, "1800FF00", "sus fallas", false, lector, d.Contesta)) { var l = LectorModulos.ErroresKwp(m.Datos); if (l != null) errores = l.Count; }
                    var q = new List<string>(); for (int i = 0x80; i <= 0x9F; i++) if (i != 0x90) q.Add("1A" + i.ToString("X2")); foreach (var x in De50[d.Pide].Split(' ')) q.Add("21" + x);
                    foreach (var x in q) if (Preguntar(p, x, x == "2121" && d.Tipo == "tablero" ? "los km" : "el dato " + x, false, lector, d.Contesta).Count > 0) datos++;
                    p.Falto.RemoveAll(delegate(string x) { return x.StartsWith("el dato ", StringComparison.Ordinal); });      // no se sabe cuáles tiene: que no los dé es normal
                    Cerrar(p, "Dio " + datos + " datos." + (errores < 0 ? " Las fallas no llegaron." : errores == 0 ? " Sin fallas." : errores == 1 ? " Tiene 1 falla." : " Tiene " + errores + " fallas."));
                }
                var v = Parte("Frenos, dirección y airbag"); v.Estado = "notiene"; v.Detalle = "En este auto, con esta conexión la app todavía no llega a ellos.";
                return true;
            }
            finally { if (!lector.Salir() && lc.Corte.Length == 0 && p != null) { p.Estado = "parcial"; p.Detalle = "Después de preguntarle, el motor no volvió a contestar. Desconectá y volvé a conectar."; } }
        }

        // Por la línea vieja: lo que el motor sabe de sí mismo (norma ISO 14230: 1A, quién es; 21, sus datos). Solo donde se sabe que guarda algo
        void CompletaMotorViejo(string familia, Action<string, int> avisar)
        {
            var kms = ModulosDb.KmDe(familia).FindAll(delegate(DatoKm k) { return LectorModulos.MismaForma(elm, k.Pide) && k.Contesta == EcuMotor; });
            if (kms.Count == 0) return;
            var p = Parte("Lo que guarda la computadora del motor");
            var lector = new LectorModulos(this); int datos = 0; bool hablo = false;
            try
            {
                if (!lector.Entrar(kms[0].Pide, kms[0].Contesta)) { p.Estado = "fallo"; p.Detalle = "No se le pudo preguntar: el adaptador no contestó bien."; return; }
                var q = new List<string>(); foreach (var k in kms) q.Add(k.Pedido);
                q.AddRange(new[] { "210B", "210C", "1A80" }); for (int i = 0x81; i <= 0x9F; i++) q.Add("1A" + i.ToString("X2"));
                for (int i = 0; i < q.Count; i++)
                {
                    avisar("Preguntándole al motor qué tiene guardado (" + (i + 1) + " de " + q.Count + ")...", 52 + i * 26 / q.Count);
                    // Si no dijo nada, se empieza la charla de nuevo hablándole a ella sola. Las lecturas de antes no lo probaban
                    if (i == 1 && !hablo) { var reg = elm.Canal as CanalRepetido; if (reg != null && !reg.SeGrabo("ATFI") && !reg.SeGrabo("ATSI")) break; if (!lector.EntrarSola(kms[0].Pide, kms[0].Contesta)) break; i = 0; }
                    if (i == 0 && lector.Claves.Length > 0) p.Falto.Clear();
                    if (Preguntar(p, q[i], i < kms.Count ? "los km" : "el dato " + q[i], false, lector, kms[0].Contesta).Count > 0) datos++;
                    hablo |= datos > 0 || elm.UltimaNegada;
                    if (i == 3 && !hablo) break;
                }
                p.Falto.RemoveAll(delegate(string x) { return x.StartsWith("el dato ", StringComparison.Ordinal); });      // de esos no se sabe cuáles tiene: que no los dé es normal
                if (!hablo) { p.Estado = "notiene"; p.Detalle = "Contesta lo que pide la norma, pero no lo que le preguntaría un taller."; }
                else if (datos == 0) { p.Estado = "notiene"; p.Detalle = "Contesta, pero no da ninguno de esos datos."; }
                else Cerrar(p, datos == 1 ? "Dio un dato." : "Dio " + datos + " datos.");
            }
            finally { if (!lector.Salir() && lc.Corte.Length == 0) { p.Estado = "parcial"; p.Detalle = "Después de preguntarle, el motor no volvió a contestar. Desconectá y volvé a conectar."; } }
        }

        void LeerUna(ParteLeida p, AQuien a, LectorModulos lector, string familia)
        {
            if (!lector.Entrar(a.Pide, a.Contesta)) { p.Estado = "fallo"; p.Detalle = "No se le pudo preguntar: el adaptador no contestó bien."; return; }
            bool hablo = false; int datos = 0, errores = -1;
            for (int i = 0; i < Identidad.Length; i++)
            {
                var ms = Preguntar(p, Identidad[i], Identidad[i] == "22F190" ? "su número de chasis" : "su identificación " + Identidad[i].Substring(2), false, lector, a.Contesta);
                hablo |= ms.Count > 0 || elm.UltimaNegada || elm.EcusPendientes.Count > 0; if (ms.Count > 0) datos++;
                // Tres al hilo sin una palabra: no está, o habla de otra forma
                if (i == 2 && !hablo) break;
            }
            // También si a la forma nueva dijo que no: el motor de un C3 hablaba solo la de la marca
            if ((!hablo || (datos == 0 && p.Falto.Count == 0)) && familia == "psa" && LectorModulos.EsKwp(a.Pide) && LeerUnaKwp(p, a, lector)) return;
            foreach (var pedido in familia == "psa" ? new[] { "1902FF", "19020D", "190209" } : new[] { "1902FF", "19020D" })
            {
                foreach (var m in Preguntar(p, pedido, "sus fallas", false, lector, a.Contesta))
                {
                    hablo = true;
                    if (m.Danado || m.Datos.Length < 3 || (m.Datos.Length - 3) % 4 != 0) continue;
                    errores = 0; for (int i = 3; i + 3 < m.Datos.Length; i += 4) if ((m.Datos[i + 3] & 0x0D) != 0) errores++;
                    if (pedido == "1902FF")
                    {
                        // De cada error, en qué momento apareció y cuántas veces. Primero los que están pasando o quedaron guardados
                        var ids = new List<string>();
                        foreach (int cuales in new[] { 0x0D, 0xFF }) for (int i = 3; i + 3 < m.Datos.Length; i += 4) { string id = m.Datos[i].ToString("X2") + m.Datos[i + 1].ToString("X2") + m.Datos[i + 2].ToString("X2"); if ((m.Datos[i + 3] & cuales) != 0 && id != "000000" && !ids.Contains(id) && ids.Count < ErroresConDetalle && (cuales == 0x0D || ids.Count < 4)) ids.Add(id); }
                        foreach (var id in ids) foreach (var sub in new[] { "1906", "1904" }) Preguntar(p, sub + id + "FF", "el detalle de un error", false, lector, a.Contesta);
                    }
                }
                hablo |= elm.UltimaNegada;
                if (!hablo) break;
            }
            foreach (var k in ModulosDb.KmDe(familia)) if (k.Pide == a.Pide && hablo) { if (Preguntar(p, k.Pedido, "los km", false, lector, a.Contesta).Count > 0) datos++; }
            // Los tableros de Renault cuentan cuántas veces les cambiaron los km y qué decían antes. Se guarda aunque en algunos modelos sea otra cosa
            if (hablo && familia == "renault" && a.Contesta == "763") foreach (var pedido in new[] { "220208", "220209", "222604", "222605" }) if (Preguntar(p, pedido, "el dato " + pedido, false, lector, a.Contesta).Count > 0) datos++;
            if (!hablo)
            {
                bool roto = p.Falto.Count > 0;      // llegó algo que no se entendió, o la conexión dio error: no es lo mismo que el silencio
                p.Estado = roto ? "fallo" : a.DeLaMarca ? "nocontesta" : "notiene";
                p.Detalle = roto ? "No se pudo comunicar: lo que llegó no se entendió." : a.DeLaMarca ? familia == "psa" ? LectorModulos.EsKwp(a.Pide) ? lector.MotorApagado ? "Puede que este auto no la tenga, o que hable de otra forma." : "No contestó. " + LectorModulos.ApagarElMotor : ModulosDb.NoLlega : "Puede que este auto no la tenga, o que hable de otra forma." : "Contesta en general, pero no cuando se le habla a ella sola: hay autos que no lo permiten.";
                return;
            }
            Cerrar(p, "Contestó." + (errores < 0 ? " Las fallas no sabe darlas de esta forma." : errores == 0 ? " Sin fallas." : errores == 1 ? " Tiene 1 falla." : " Tiene " + errores + " fallas."));
        }

        // Peugeot y Citroën hasta cerca de 2017: 21 80 y 21 FE, quién es; 17 FF 00, sus errores; 21 87, con cuántos km apareció cada uno; 21 CF, la última vez que la programaron
        bool LeerUnaKwp(ParteLeida p, AQuien a, LectorModulos lector)
        {
            var rep = elm.Canal as CanalRepetido; if (rep != null && !rep.Tiene("2180")) return false;
            bool hablo = false, dijoNo = false; int errores = -1;
            for (int vuelta = 0; vuelta < 2 && !hablo; vuelta++)
            {
                if (vuelta == 1 && !((rep == null || rep.Tiene("81")) && lector.Saludar()) && !elm.UltimaNegada) { if (dijoNo) break; return false; }
                foreach (var pedido in new[] { "2180", "21FE" })
                {
                    bool dio = Preguntar(p, pedido, "su identificación " + pedido.Substring(2), false, lector, a.Contesta).Count > 0; dijoNo |= elm.UltimaNegada;
                    hablo |= dio || (vuelta == 1 && elm.UltimaNegada); if (!hablo) break;      // un «no» antes del saludo no cuenta: hay computadoras que recién contestan después
                }
            }
            hablo |= dijoNo;
            if (!hablo) return false;
            foreach (var m in Preguntar(p, "17FF00", "sus fallas", false, lector, a.Contesta)) { var l = LectorModulos.ErroresKwp(m.Datos); if (l != null) errores = l.Count; }
            var mas = new List<string>(); if (errores > 0) { mas.Add("2187"); for (int i = 1; i <= Math.Min(errores, 4); i++) mas.Add("2187" + i.ToString("X2")); }
            mas.Add("21A0"); if (a.Pide == "6A8") mas.Add("21CF");
            foreach (var pedido in mas) Preguntar(p, pedido, "el dato " + pedido, false, lector, a.Contesta);
            p.Falto.RemoveAll(delegate(string x) { return x.StartsWith("el dato ", StringComparison.Ordinal); });      // no se sabe cuáles tiene: que no los dé es normal
            Cerrar(p, "Contestó." + (errores < 0 ? " Las fallas no sabe darlas de esta forma." : errores == 0 ? " Sin fallas." : errores == 1 ? " Tiene 1 falla." : " Tiene " + errores + " fallas."));
            return true;
        }

        void CompletaEnVivo(int segundos, Action<string, int> avisar)
        {
            var p = Parte("Un rato de datos en vivo");
            var l = new List<int>(); foreach (int x in Movido) if (Soporta(x)) l.Add(x);
            if (l.Count == 0) { p.Estado = "notiene"; p.Detalle = "Este auto no ofrece datos para seguir en vivo."; return; }
            var reloj = System.Diagnostics.Stopwatch.StartNew();
            int vueltas = 0;
            while (reloj.Elapsed.TotalSeconds < segundos)
            {
                foreach (int x in l) Preguntar(p, "01" + x.ToString("X2"), NombrePid(x), true, null, "");
                vueltas++;
                int falta = Math.Max(0, segundos - (int)reloj.Elapsed.TotalSeconds);
                avisar("Grabando un rato de datos en vivo: faltan " + falta + " segundos...", 79 + Math.Min(19, (int)(reloj.Elapsed.TotalSeconds * 19 / segundos)));
            }
            elm.ComandoTexto("ATRV", 800);
            Cerrar(p, l.Count + " datos, " + vueltas + " veces cada uno.");
        }
    }

    public partial class Obd
    {
        // Lo último: escuchar lo que las computadoras se dicen entre ellas. No le pregunta nada al auto
        void CompletaEscucha(string marca, Action<string, int> avisar, Action<string> nota)
        {
            var p = Parte("Lo que las computadoras se dicen entre ellas");
            nota("ESCUCHAR: empieza");
            var e = Escuchar(ModulosDb.Familia(marca), cortar, delegate(string s, int n) { avisar(s, 98); });
            lc.Escucha = e; p.Pedidos = 1; lc.Pedidos++;
            if (cortar != null && cortar()) throw new Cortada();
            if (e.Estado == "ok" || e.Estado == "silencio" || e.Estado == "nopuede" || e.Estado == "notiene") { p.Bien = 1; lc.Bien++; }
            p.Estado = e.Estado == "ok" ? "ok" : e.Estado == "fallo" ? "fallo" : "notiene";
            p.Detalle = e.Titulo + "." + (e.Porque.Length > 0 ? " " + e.Porque : "");
            if (e.Estado == "ok" && e.Porque.Length > 0) p.Estado = "parcial";
        }
    }

    public partial class Sesion
    {
        public LecturaCompleta Completa;
        public int SegundosEnVivo = 45;

        // Lee todo, lo guarda en la carpeta y comprueba que el archivo se pueda volver a abrir. Si se corta, guarda lo que haya
        public Tarea LeerCompletaYGuardar(string carpeta)
        {
            return Tarea.Iniciar(delegate(Tarea t)
            {
                ExigirAdaptador();
                if (Obd.EsRegistro) throw new Exception("Esto es una lectura guardada: para leer todo hace falta el auto enchufado.");
                Energia.NoSuspender();
                lock (this)
                {
                    var rv = Ultima; Completa = null;
                    string marca = rv == null ? "" : rv.MarcaAuto;
                    var c = Obd.LeerCompleta(marca, SegundosEnVivo, delegate { return t.Cancelada; }, delegate(string s, int p) { t.Avisar(s, p); }, Registrador.Nota);
                    t.Avisar("Guardando el archivo...", 99);
                    Completa = c;
                    if (c.Escucha != null) { Escucha = c.Escucha; Aprende = null; SumarKmOidos(rv, c.Escucha); if (c.Escucha.Estado == "ok") AnotarOido(c.Escucha); }
                    Registrador.Resumen = ResumenDe(rv, c, Escucha, Aprendido);
                    CopiarRegistro();      // primero la copia de respaldo: si la carpeta falla, igual queda
                    try { c.Archivo = GuardarRegistro(carpeta); }
                    catch (Exception ex) { c.Partes.Add(new ParteLeida { Nombre = "El archivo", Estado = "fallo", Detalle = "Se leyó, pero no se pudo guardar en Documentos: " + ex.Message + (Registrador.HayReal ? " Igual quedó una copia: está en Ajustes, «Copias automáticas»." : "") }); return c; }
                    ComprobarArchivo(c); GuardarLectura(rv);
                    return c;
                }
            });
        }

        // Se abre como lo va a abrir la persona. Si algo no quedó, se dice
        static void ComprobarArchivo(LecturaCompleta c)
        {
            var p = new ParteLeida { Nombre = "El archivo", Pedidos = 1 };
            try
            {
                var r = new CanalRepetido(c.Archivo);
                if (!r.SeGrabo("0100")) throw new Exception("no tiene la conversación con el auto");
                if (r.Completo) { p.Bien = 1; p.Detalle = "Se guardó y se comprobó que se puede volver a abrir."; }
                else { p.Estado = "parcial"; p.Detalle = "Se guardó, pero sin la revisión del auto: tocá «Revisar de nuevo» y volvé a guardar."; }
            }
            catch (Exception ex) { p.Estado = "fallo"; p.Detalle = "Se guardó, pero no se pudo volver a abrir (" + ex.Message + "). Probá de nuevo."; }
            c.Partes.Add(p);
        }

        // Si en la nota escribió la patente, en el archivo no va
        static string SinPatente(string s, string patente)
        {
            string p = System.Text.RegularExpressions.Regex.Replace(patente ?? "", "[^A-Za-z0-9]", ""); if (p.Length < 5) return s;
            var b = new StringBuilder(); foreach (char x in p) b.Append(b.Length > 0 ? "[\\s.-]*" : "").Append(x);
            return System.Text.RegularExpressions.Regex.Replace(s, b.ToString(), "(patente)", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        }

        // Lo que la app entendió, para poder compararlo con lo que contestó el auto. Sin la patente ni el final del chasis
        public static string ResumenDe(Revision rv, LecturaCompleta c) { return ResumenDe(rv, c, null, null); }
        public static string ResumenDe(Revision rv, LecturaCompleta c, EscuchaLeida e, List<string> aprendido)
        {
            var ci = new CultureInfo("es-AR"); var sb = new StringBuilder();
            Action<string> r = delegate(string s) { sb.Append("# | ").Append((s ?? "").Replace("\r", " ").Replace("\n", " ")).Append("\r\n"); };
            r("LO QUE LA APP ENTENDIÓ (más abajo, línea por línea, está lo que contestó el auto)");
            if (rv == null) r("No se llegó a hacer la revisión.");
            else
            {
                r("Fecha: " + rv.Fecha.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) + (rv.EsSimulado ? " · AUTO VIRTUAL, datos simulados" : ""));
                r("Auto: " + (rv.Auto.Reconocido ? rv.Auto.Titulo : (rv.Marca + " " + rv.AnioModelo).Trim() + " (modelo sin reconocer)"));
                r("Chasis: " + (rv.Vin.Length == 17 ? rv.Vin.Substring(0, 10) + "0000000" : rv.Vin.Length > 0 ? "llegó incompleto" : "no llegó") + (rv.VinEscrito ? " (lo escribió la persona: el auto no lo dio)" : "") + (rv.VinDudoso ? " (dudoso)" : "") + (rv.VinDe.Length > 0 ? " (salió de " + rv.VinDe + ")" : ""));
                r("Modelo y motor: " + (rv.Auto.Reconocido ? rv.Auto.Marca + " " + rv.Auto.Modelo + " (" + (rv.Auto.Como == "elegido por vos" ? "lo confirmó la persona" : rv.Auto.Como == "por el VIN" ? "por el chasis" : rv.Auto.Como.StartsWith("por el programa", StringComparison.Ordinal) ? "por el programa del motor, sin confirmar" : rv.Auto.Como.StartsWith("por sus comp", StringComparison.Ordinal) ? "por el número de pieza de sus computadoras, sin confirmar" : "por el chasis, sin confirmar") + ")" : "sin confirmar") + " · motor: " + (rv.Auto.Motor.Length > 0 ? rv.Auto.Motor + (rv.Auto.MotorComo.Length > 0 ? " (" + rv.Auto.MotorComo + ")" : "") : rv.Auto.MotoresPosibles.Count > 0 ? "sin confirmar, puede ser " + string.Join(" / ", rv.Auto.MotoresPosibles.ToArray()) : "sin confirmar"));
                r("Usa (lo dice la persona): " + (rv.Usa.Length > 0 ? rv.Usa : "no lo dijo"));
                r("Km del tablero (los anota la persona): " + (rv.KmTablero.Length > 0 ? rv.KmTablero : "no los anotó"));
                r("Motor al leer: " + rv.MotorAlLeer);
                r("Qué se probó: revisión" + (c != null ? ", lectura completa" : "") + (rv.Airbag != null ? ", airbag" : "") + (rv.Pruebas.Count > 0 ? ", " + string.Join(", ", rv.Pruebas.ToArray()) : ""));
                r("Nota de la persona: " + (rv.Notas.Length > 0 ? SinPatente(rv.Notas, rv.Patente) : "ninguna"));
                r("Combustible: " + rv.Combustible + " · Protocolo: " + rv.Protocolo + " · Adaptador: " + rv.Adaptador);
                r("Resultado: " + rv.ResultadoTexto + " · Lectura: " + rv.Lectura.Titulo);
                foreach (var x in rv.Lectura.Ordenados) r("  " + x.Nombre + ": " + x.Estado + (x.Detalle.Length > 0 ? " · " + x.Detalle : ""));
                if (!double.IsNaN(rv.TensionBateria)) r("Batería: " + rv.TensionBateria.ToString("0.0", ci) + " V");
                foreach (var k in rv.Kms) r("Km en " + k.Nombre + ": " + k.Km.ToString("N0", ci) + (k.Dudoso ? " (dudoso)" : "") + (k.Descartado ? " (descartado)" : "") + " · " + k.Ficha);
                if (rv.CambiosKm != null) r("Cambios de km que cuenta el tablero: con un aparato " + rv.CambiosKm.ConAparato + ", otra computadora " + rv.CambiosKm.OtraComputadora + ", antes " + rv.CambiosKm.Antes.ToString("0", CultureInfo.InvariantCulture));
                if (rv.KmSinLeer.Count > 0) r("Km que no llegaron: " + string.Join(", ", rv.KmSinLeer.ToArray()));
                foreach (var x in rv.Juntos()) r("Error " + x.Codigo + " · " + x.DondeTexto + " · " + x.ComoTexto + x.MasTexto(rv.KmArreglo) + " · " + x.Titulo + " · [" + Grupos.Titulo(x.Grupo) + "]");
                foreach (var m in rv.Modulos) r("Computadora " + m.Nombre + ": " + m.Estado + " · " + m.Detalle + (m.Idioma.Length > 0 ? " · IDIOMA NUEVO: " + m.Idioma + " (" + m.IdiomaNombre + "), a probar" : ""));
                if (rv.MotorPropio != null) r("Motor, en el idioma de la marca: " + rv.MotorPropio.Estado + " · " + rv.MotorPropio.Errores.Count + " en su lista propia" + (rv.MotorPropio.Pieza != null ? " · " + rv.MotorPropio.Pieza.Computadora : "") + (rv.CajaManual ? " · caja manual" : ""));
                if (rv.Airbag != null) r("Computadora Airbag: " + rv.Airbag.Estado + " · " + rv.Airbag.Detalle); else if (!rv.AirbagNoLlega && rv.Modulos.Count > 0) r("Computadora Airbag: " + (rv.EsRegistro ? "no se le preguntó" : "falta leerla · se lee con el motor apagado y el contacto puesto"));
                if (rv.IdiomaNota.Length > 0) r("Otro idioma: " + rv.IdiomaNota);
                if (rv.ModulosPorque.Length > 0) r("Otras computadoras: " + rv.ModulosPorque);
                foreach (bool si in new[] { true, false }) { var q = rv.Preguntadas.FindAll(delegate(Preguntada x) { return x.Hablo == si; }); if (q.Count > 0) r((si ? "Se les preguntó y contestaron (" : "Se les preguntó y no contestaron (") + q.Count + "): " + string.Join(" · ", q.ConvertAll(delegate(Preguntada x) { return x.Nombre + " " + x.Pide + (x.Como == "contesto" ? ", sin dar sus fallas" : x.Como == "nose" ? ", no se pudo" : "") + (x.Por.Length > 0 ? ", " + x.Por : ""); }).ToArray())); }
                if (rv.FallasNuevas.Count > 0) r("EL MOTOR ANOTÓ MIENTRAS SE LEÍA: " + string.Join(", ", rv.FallasNuevas.ToArray()) + " (antes de preguntarles a las demás no estaba)"); else if (rv.Modulos.Count > 0 && !rv.EsRegistro) r("Fallas del motor antes y después de preguntarles a las demás: las mismas");
                if (rv.CodigoMotor.Length > 0) r("Código del motor: " + rv.CodigoMotor); if (rv.SerieMotor.Length > 0) r("Número de serie del motor: lo dio, termina en " + rv.SerieMotor.Substring(rv.SerieMotor.Length - 3));
                foreach (var v in rv.Instantaneos) r("Dato: " + v.Nombre + " = " + (string.IsNullOrEmpty(v.Texto) ? v.Valor.ToString("0.##", ci) + " " + v.Unidad : v.Texto));
                if (rv.Arreglo.Length + rv.ArregloKm.Length > 0) r("Arreglo grande (lo anotó la persona): " + SinPatente(rv.Arreglo, rv.Patente) + (rv.ArregloKm.Length > 0 ? " · a los " + rv.ArregloKm + " km" : ""));
                if (rv.MotorDicho.Length > 0) r("Motor (lo dijo la persona, charlando con Claude): " + rv.MotorDicho);
                if (rv.EnVivo != null) r("Datos en vivo, " + rv.EnVivo.Dura + ": " + rv.EnVivo.Resumen);
                if (rv.Minuto != null) r("Un minuto del motor, quieto y regulando (" + rv.Minuto.Dura.ToString("0", ci) + " s): " + rv.Minuto.Resumen);
                if (rv.Llegada != null) r("Al enchufarlo, con el motor apagado: " + (rv.Llegada.Sirve ? rv.Llegada.Numeros : "faltó un dato") + (rv.Llegada.NoEstabaFrio ? " · no estaba frío" : "") + (rv.Llegada.AfueraMal ? " · la temperatura de afuera marca -40" : ""));
                if (rv.Arrancada != null) r("Al arrancar, los primeros " + rv.Arrancada.Motor.Dura.ToString("0", ci) + " s: " + rv.Arrancada.Resumen);
                if (!double.IsNaN(rv.HorasMotor)) r("Horas de motor: " + rv.HorasMotor.ToString("N0", ci) + (double.IsNaN(rv.HorasRegulando) ? "" : " · de esas, regulando: " + rv.HorasRegulando.ToString("N0", ci)));
                if (rv.Filtro != null) r("Filtro de partículas: " + (rv.Filtro.Cada.Length > 0 ? "se limpia solo cada " + rv.Filtro.Cada + " en promedio" + (rv.Filtro.Km > 0 && rv.Filtro.Minutos > 0 ? " (" + rv.Filtro.Minutos + " minutos)" : "") : "") + (rv.Filtro.Limpiando ? " · se estaba limpiando" : ""));
                if (!double.IsNaN(rv.AceiteQueda)) r("Vida que le queda al aceite, según el auto: " + rv.AceiteQueda.ToString("0", ci) + " %");
                if (!double.IsNaN(rv.KmSinCorte)) r("Km desde que le desconectaron la batería (a probar): " + rv.KmSinCorte.ToString("N0", ci) + (rv.KmSinCorte >= DeMarca.Tope ? " o más: es el tope" : ""));
                if (rv.JuicioArranques.Titulo.Length > 0) r("Arranques: " + rv.JuicioArranques.Titulo);
            }
            if (rv != null && rv.Corriente != DateTime.MinValue) r("Con corriente, sin cortes, desde (a probar): " + rv.Corriente.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture));
            if (c != null)
            {
                r("LECTURA COMPLETA: " + c.Titulo + (c.Corte.Length > 0 ? " · " + c.Corte : "") + " · " + c.Bien + " de " + c.Pedidos + " pedidos bien · " + c.Danadas + " respuestas dañadas · el adaptador se reinició " + c.Reinicios + " veces");
                foreach (var p in c.Partes) r("  " + p.Nombre + ": " + p.Estado + " · " + p.Detalle);
            }
            if (e != null && e.Estado != "noleida")
            {
                e.Es(rv);
                r("SE ESCUCHÓ AL AUTO: " + e.Titulo + (e.Porque.Length > 0 ? " · " + e.Porque : ""));
                foreach (var x in e.Capturas) r("  Línea de " + x.Red + ": " + x.Mensajes.Count + " mensajes distintos, " + x.Total + " en total" + (x.Llenos > 0 ? " · el adaptador se llenó " + x.Llenos + " veces" : ""));
                foreach (var d in e.Datos) r("  " + d.Id + " " + d.Nombre + ": " + d.Texto + (d.Avisa ? " (AVISA)" : "") + (d.Confirmada ? "" : " · a probar"));
                if (e.Chasis.Length == 17) r("  Chasis que se pasan entre ellas: " + e.Chasis.Substring(0, 10) + "0000000");
            }
            if (aprendido != null) foreach (var x in aprendido) r("APRENDIDO: " + x);
            return sb.ToString();
        }
    }
}

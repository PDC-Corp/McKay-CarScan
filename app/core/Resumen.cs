// MCKAY CARSCAN - Resumen visual: qué zona del auto, qué luz del tablero y qué computadora pintar de cada color.
// Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE).
// Regla de oro: solo se pinta lo que el auto informó. Lo que no se puede leer por OBD estándar queda en gris con "?".

using System;
using System.Collections.Generic;
using System.Globalization;

namespace McKayCarScan
{
    public class ZonaAuto
    {
        public string Id;          // motor, escape, caja, frenos, airbag, bateria, tanque, red
        public string Nombre;
        public string Nivel;       // problema / atencion / ok / info (info = no se puede leer, o el auto todavía no lo chequeó)
        public string Detalle;
        public bool SinChequear;   // no hay errores, pero el auto todavía no terminó de revisar esa parte
    }

    public class Luz
    {
        public string Id;          // motor, temperatura, bateria, aceite, abs, airbag, freno
        public string Nombre;
        public string Estado;      // encendida / apagada / desconocida
        public string Fuente;      // "Leída del auto" / "Calculada" / "No se lee por OBD estándar"
        public string Detalle;
        public string Nivel;       // color si está encendida: problema / atencion
    }

    public class NodoMapa
    {
        public string Nombre, Direccion, Nivel, Detalle;
        public bool Consultado;    // false = no se consulta por OBD estándar (se dibuja en gris punteado)
    }

    public static class Resumen
    {
        static int Peso(string n) { return n == "problema" ? 3 : n == "atencion" ? 2 : n == "ok" ? 1 : 0; }

        static void Subir(Dictionary<string, ZonaAuto> z, string id, string nivel, string detalle)
        {
            var x = z[id];
            if (Peso(nivel) > Peso(x.Nivel)) { x.Nivel = nivel; x.Detalle = detalle; x.SinChequear = false; }
            else if (Peso(nivel) == Peso(x.Nivel) && nivel != "info" && detalle.Length > 0 && x.Detalle.IndexOf(detalle, StringComparison.Ordinal) < 0)
                x.Detalle = x.Detalle.Length > 0 ? x.Detalle + " · " + detalle : detalle;
        }

        // Zona del auto según el código de falla (SAE J2012)
        public static string ZonaDeCodigo(string c)
        {
            if (string.IsNullOrEmpty(c) || c.Length < 5) return "motor";
            char t = c[0];
            if (t == 'C') return "frenos";
            if (t == 'B') return "airbag";
            if (t == 'U') return "red";
            int n;
            if (!int.TryParse(c.Substring(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out n)) return "motor";
            if (c[1] == '0')
            {
                if ((n >= 0x0130 && n <= 0x0167) || (n >= 0x0420 && n <= 0x0439)) return "escape";     // sondas lambda y catalizador
                if (n >= 0x0440 && n <= 0x0469) return "tanque";                                       // EVAP
                if (n >= 0x0560 && n <= 0x0563) return "bateria";                                      // tensión del sistema
                if (n >= 0x0620 && n <= 0x0625) return "bateria";                                      // alternador
                if (n >= 0x0700 && n <= 0x0999) return "caja";
                return "motor";
            }
            if (c[1] == '2')
            {
                if ((n >= 0x2002 && n <= 0x2005) || (n >= 0x2452 && n <= 0x2459) || (n >= 0x2A00 && n <= 0x2A07) || (n >= 0x2195 && n <= 0x2198) || (n >= 0x2270 && n <= 0x2273)) return "escape";
                if (n >= 0x2700 && n <= 0x2799) return "caja";
                if (n >= 0x2400 && n <= 0x2422) return "tanque";
                return "motor";
            }
            return "motor";
        }

        // Sin errores solo es "bien" si el auto ya terminó de revisar esa parte. Después de un borrado no hay errores porque todavía no miró.
        static void SegunChequeos(ZonaAuto z, EstadoMonitores mon, string bien, params string[] nombres)
        {
            var faltan = new List<string>();
            int tiene = 0;
            if (mon != null)
                foreach (var m in mon.Lista)
                    if (Array.IndexOf(nombres, m.Nombre) >= 0) { tiene++; if (!m.Completo) faltan.Add(m.Nombre.ToLowerInvariant().Replace("evap", "EVAP").Replace("nox / scr", "NOx / SCR").Replace("dpf", "DPF").Replace("nmhc", "NMHC")); }
            if (tiene > 0 && faltan.Count == 0) { z.Nivel = "ok"; z.Detalle = bien; return; }
            z.SinChequear = true;
            z.Detalle = "No hay errores, pero " + (tiene == 0 ? "este auto no informa si lo chequeó" : "el auto todavía no terminó de chequear: " + string.Join(", ", faltan.ToArray()));
        }

        public static List<ZonaAuto> Zonas(Revision rv)
        {
            var z = new Dictionary<string, ZonaAuto>();
            string[][] base0 = {
                new[] { "motor", "Motor" }, new[] { "escape", "Escape y catalizador" }, new[] { "caja", "Caja" },
                new[] { "tanque", "Tanque y vapores (EVAP)" }, new[] { "bateria", "Batería y carga" }, new[] { "frenos", "Frenos / ABS" },
                new[] { "airbag", "Airbag y carrocería" }, new[] { "red", "Comunicación entre módulos" } };
            foreach (var b in base0) z[b[0]] = new ZonaAuto { Id = b[0], Nombre = b[1], Nivel = "info", Detalle = "" };

            bool hayMotor = rv.Computadoras.Exists(delegate(string s) { return s.EndsWith("Motor"); }) || rv.Monitores != null;
            bool hayCaja = rv.Computadoras.Exists(delegate(string s) { return s.EndsWith("Caja"); });
            bool falta = rv.FaltaLeer.Count > 0;   // sin haber leído los errores no se pinta nada de verde
            if (falta) foreach (var id in new[] { "motor", "escape", "tanque", "red" }) z[id].Detalle = "No se pudieron leer todos los errores";
            if (hayMotor && !falta)
            {
                SegunChequeos(z["motor"], rv.Monitores, "La computadora del motor contestó sin errores", "Fallas de encendido", "Sistema de combustible", "Componentes");
                SegunChequeos(z["escape"], rv.Monitores, "Sin errores de sondas ni catalizador", "Catalizador", "Catalizador calefaccionado", "Sensores de oxígeno", "Calentador de los sensores de oxígeno", "Catalizador NMHC", "NOx / SCR (urea)", "Sensor de gases de escape", "Filtro de partículas (DPF)");
                if (rv.Monitores != null && rv.Monitores.Diesel) z["tanque"].Detalle = "Los diésel no suelen tener este sistema";
                else SegunChequeos(z["tanque"], rv.Monitores, "Sin errores de EVAP", "Sistema de evaporación (EVAP)");
                Subir(z, "red", "ok", "Sin errores de comunicación");
            }
            if (hayCaja && !falta) Subir(z, "caja", "ok", "La computadora de la caja contestó sin errores");
            z["frenos"].Detalle = "El ABS no se lee por OBD estándar (próximamente, con funciones por marca)";
            z["airbag"].Detalle = "El airbag no se lee por OBD estándar (próximamente, con funciones por marca)";
            if (hayCaja && falta) z["caja"].Detalle = "No se pudieron leer todos los errores";
            if (!hayCaja) z["caja"].Detalle = "La caja no contestó por OBD estándar (en muchos autos manuales no tiene computadora)";

            foreach (var c in rv.Codigos)
            {
                string zona = c.Modulo == "Caja" ? "caja" : ZonaDeCodigo(c.Codigo);
                string grav = c.Tipo == "Pendiente" ? "atencion" : (c.Info != null && c.Info.Gravedad == "problema") || c.Tipo == "Permanente" ? "problema" : "atencion";
                string que = c.Codigo + (c.Info != null && c.Info.Titulo.Length > 0 ? " " + c.Info.Titulo : "");
                Subir(z, zona, grav, que);
                if (zona != "red" && ZonaDeCodigo(c.Codigo) == "red") Subir(z, "red", grav, que);   // lo informa la caja, pero es de comunicación
            }
            if (rv.Monitores != null && rv.Monitores.LuzFalla) Subir(z, "motor", "problema", "Luz de falla prendida");
            foreach (var p in rv.Modo06)
            {
                if (p.SinHacer) continue;
                if (p.EsConteoFallas) { if (p.Cilindro > 0 && p.Valor > 0) Subir(z, "motor", p.Valor >= 10 ? "problema" : "atencion", "Fallas de encendido en el cilindro " + p.Cilindro); continue; }
                if (p.Pasa) continue;
                string zona = (p.Mid >= 0x01 && p.Mid <= 0x10) || (p.Mid >= 0x21 && p.Mid <= 0x24) || (p.Mid >= 0x41 && p.Mid <= 0x50) || p.Mid == 0xB0 || p.Mid == 0xB1 || (p.Mid >= 0x90 && p.Mid <= 0x99) ? "escape" : (p.Mid >= 0x39 && p.Mid <= 0x3D) ? "tanque" : "motor";
                Subir(z, zona, "atencion", p.Nombre + " no pasa su autochequeo");
            }
            foreach (var h in rv.Hallazgos)
            {
                if (h.Titulo.StartsWith("La computadora agrega") || h.Titulo.StartsWith("La computadora saca") || h.Titulo.StartsWith("El motor no llega") || h.Titulo.StartsWith("Motor muy caliente"))
                    Subir(z, "motor", h.Nivel, h.Titulo);
                if (h.Titulo.StartsWith("Carga baja") || h.Titulo.StartsWith("Carga justa") || h.Titulo.StartsWith("Tensión muy alta") || h.Titulo.StartsWith("Batería baja"))
                    Subir(z, "bateria", h.Nivel, h.Titulo);
                if (h.Titulo.StartsWith("Batería bien")) Subir(z, "bateria", "ok", h.Titulo);
            }
            var r = new List<ZonaAuto>(z.Values);
            return r;
        }

        // Tablero: solo la luz del motor se lee de verdad. Temperatura y carga se calculan con los datos. El resto no se puede saber.
        public static List<Luz> Luces(Revision rv)
        {
            var ci = new CultureInfo("es-AR");
            var l = new List<Luz>();
            if (rv.Monitores != null)
                l.Add(new Luz { Id = "motor", Nombre = "Motor (check engine)", Estado = rv.Monitores.LuzFalla ? "encendida" : "apagada", Fuente = "Leída del auto", Nivel = "atencion", Detalle = rv.Monitores.LuzFalla ? "La computadora del motor la tiene prendida" : "La computadora del motor la tiene apagada" });
            else
                l.Add(new Luz { Id = "motor", Nombre = "Motor (check engine)", Estado = "desconocida", Fuente = "No contestó", Detalle = "El auto no informó el estado" });

            double temp = Valor(rv, 0x05);
            if (double.IsNaN(temp)) l.Add(Desconocida("temperatura", "Temperatura", "El auto no informó la temperatura"));
            else l.Add(new Luz { Id = "temperatura", Nombre = "Temperatura", Estado = temp >= 110 ? "encendida" : "apagada", Fuente = "Calculada", Nivel = "problema", Detalle = string.Format(ci, "Según la temperatura que informa el motor ({0:N0} °C)", temp) });

            double rpm = Valor(rv, 0x0C);
            bool enMarcha = !double.IsNaN(rpm) && rpm > 300;
            if (double.IsNaN(rv.TensionBateria) || !enMarcha) l.Add(Desconocida("bateria", "Batería / carga", enMarcha ? "No hay dato de tensión" : "Con el motor apagado no se puede saber si carga"));
            else
            {
                bool mal = rv.TensionBateria < 12.4 || rv.TensionBateria > 15.0;
                l.Add(new Luz { Id = "bateria", Nombre = "Batería / carga", Estado = mal ? "encendida" : "apagada", Fuente = "Calculada", Nivel = "problema", Detalle = string.Format(ci, "Según la tensión con el motor en marcha ({0:N1} V)", rv.TensionBateria) });
            }
            l.Add(Desconocida("aceite", "Presión de aceite", "No se lee por OBD estándar"));
            l.Add(Desconocida("abs", "ABS", "No se lee por OBD estándar"));
            l.Add(Desconocida("airbag", "Airbag", "No se lee por OBD estándar"));
            l.Add(Desconocida("freno", "Freno / líquido", "No se lee por OBD estándar"));
            return l;
        }

        static Luz Desconocida(string id, string nombre, string detalle)
        {
            return new Luz { Id = id, Nombre = nombre, Estado = "desconocida", Fuente = "por OBD estándar", Detalle = detalle, Nivel = "info" };
        }

        public static List<NodoMapa> Mapa(Revision rv)
        {
            var l = new List<NodoMapa>();
            foreach (var comp in rv.Computadoras)
            {
                var p = comp.Split(new[] { " · " }, StringSplitOptions.None);
                string dir = p[0], nombre = p.Length > 1 ? p[1] : p[0];
                bool falta = rv.FaltaLeer.Count > 0;
                string nivel = falta ? "info" : "ok"; int n = 0;
                foreach (var c in rv.Codigos)
                    if (c.Ecu == dir) { n++; string g = c.Tipo == "Pendiente" ? "atencion" : (c.Info != null && c.Info.Gravedad == "problema") || c.Tipo == "Permanente" ? "problema" : "atencion"; if (Peso(g) > Peso(nivel)) nivel = g; }
                if (nombre == "Motor" && rv.Monitores != null && rv.Monitores.LuzFalla) nivel = "problema";
                l.Add(new NodoMapa { Nombre = nombre, Direccion = dir, Nivel = nivel, Consultado = true, Detalle = n == 0 ? (falta ? "No se pudo leer" : "Sin errores") : n + (n == 1 ? " error" : " errores") });
            }
            foreach (var x in new[] { "ABS / frenos", "Airbag", "Tablero", "Carrocería" })
                l.Add(new NodoMapa { Nombre = x, Direccion = "", Nivel = "info", Consultado = false, Detalle = "No se consulta por OBD estándar" });
            return l;
        }

        public static Dictionary<int, double> FallasPorCilindro(List<Prueba06> m06, out int cilindros)
        {
            var d = new Dictionary<int, double>();
            cilindros = 0;
            foreach (var p in m06)
            {
                if (!p.EsConteoFallas || p.Cilindro <= 0) continue;
                cilindros = Math.Max(cilindros, p.Cilindro);
                if (p.SinHacer) continue;
                double v; d.TryGetValue(p.Cilindro, out v);
                if (p.Tid == 0x0C || !d.ContainsKey(p.Cilindro)) d[p.Cilindro] = p.Tid == 0x0C ? p.Valor : Math.Max(v, p.Valor);
            }
            return d;
        }

        // Carrocería para el dibujo: pickup/hatchback/auto. Se adivina por el auto virtual o por modelos conocidos; si no, "auto".
        public static string Carroceria(Revision rv, string nombreAutoVirtual)
        {
            if (rv.Auto != null && rv.Auto.Reconocido && rv.Auto.Carroceria.Length > 0) return rv.Auto.Carroceria;
            string s = ((nombreAutoVirtual ?? "") + " " + rv.Marca).ToLowerInvariant();
            foreach (var k in new[] { "saveiro", "strada", "oroch", "montana" }) if (s.Contains(k)) return "pickupchica";
            foreach (var k in new[] { "kangoo", "partner", "berlingo", "fiorino" }) if (s.Contains(k)) return "utilitario";
            foreach (var k in new[] { "hilux", "ranger", "amarok", "s10", "frontier", "toro", "saveiro", "strada", "oroch", "navara", "l200", "maverick", "montana" }) if (s.Contains(k)) return "pickup";
            foreach (var k in new[] { "gol", "palio", "206", "208", "clio", "sandero", "onix", "etios", "fiesta", "corsa", "uno" }) if (s.Contains(k)) return "hatchback";
            return "auto";
        }

        static double Valor(Revision rv, int pid)
        {
            foreach (var v in rv.Instantaneos) if (v.Pid == pid) return v.Valor;
            return double.NaN;
        }
    }
}

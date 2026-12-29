// MCKAY CARSCAN - Resumen visual: qué zona del auto, qué luz del tablero y qué computadora pintar de cada color.
// Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE).
// Regla de oro: solo se pinta lo que el auto informó. Lo que no se puede leer por OBD estándar queda en gris con "?".

using System;
using System.Collections.Generic;
using System.Globalization;

namespace McKayCarScan
{
    public class Motivo { public string Nivel, Texto; }      // cada cosa que falla en una zona, suelta
    public class ZonaAuto
    {
        public List<Motivo> Motivos = new List<Motivo>();
        public string Id;          // motor, escape, caja, frenos, airbag, bateria, tanque, red
        public string Nombre;
        public string Nivel;       // problema / atencion / ok / info (info = no se puede leer, o el auto todavía no lo chequeó)
        public string Detalle;
        public bool SinChequear;   // no hay errores, pero el auto todavía no terminó de revisar esa parte
    }

    public class Luz
    {
        public string Id;          // motor, temperatura, bateria
        public string Nombre;
        public string Estado;      // encendida / apagada / desconocida
        public string Fuente;      // "Leída del auto" / "No contestó"
        public string Detalle;
        public string Nivel;       // color si está encendida: problema / atencion
        public string Valor = "";  // si es un dato leído y no una luz: "88 °C"
    }

    public class NodoMapa
    {
        public string Nombre, Direccion, Nivel, Detalle;
    }

    public static class Resumen
    {
        static int Peso(string n) { return n == "problema" ? 3 : n == "atencion" ? 2 : n == "ok" ? 1 : 0; }

        static void Subir(Dictionary<string, ZonaAuto> z, string id, string nivel, string detalle)
        {
            var x = z[id];
            if (Peso(nivel) > 1 && !x.Motivos.Exists(delegate(Motivo m) { return m.Texto == detalle; })) x.Motivos.Add(new Motivo { Nivel = nivel, Texto = detalle });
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
            // «Componentes» se controla todo el tiempo mientras anda. En un Palio 2017 no figuró como terminado en ninguna de las cinco lecturas: solo ese no es algo pendiente
            if (tiene > 1 && faltan.Count == 1 && faltan[0] == "componentes") faltan.Clear();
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
                // Solo se le pregunta al motor y a la caja: que ellos no se quejen no alcanza para decir que todo se comunica bien
                z["red"].SinChequear = true;
                z["red"].Detalle = "El motor" + (hayCaja ? " y la caja no informan" : " no informa") + " errores de comunicación";
            }
            if (hayCaja && !falta) Subir(z, "caja", "ok", "La computadora de la caja contestó sin errores");
            z["frenos"].Detalle = rv.ModulosPorque.Length > 0 ? rv.ModulosPorque : rv.ModulosNota.Length > 0 ? rv.ModulosNota : "La computadora de los frenos no contestó";
            z["airbag"].Detalle = rv.AirbagNoLlega ? "No se pudo leer: mirá su luz al poner el contacto. Tiene que prender unos segundos y apagarse" : "El airbag se lee aparte, con el motor apagado: tocá «Leer el airbag» en Computadoras";
            z["airbag"].SinChequear = true;
            // Las demás computadoras, si se les pudo preguntar. La dirección va con los frenos: son lo que hace falta para doblar y parar
            var otras = new List<ModuloLeido>(rv.Modulos); if (rv.Airbag != null) otras.Add(rv.Airbag);
            foreach (var m in otras)
            {
                string zm = m.Tipo == "frenos" || m.Tipo == "direccion" ? "frenos" : m.Tipo == "airbag" ? "airbag" : m.Tipo == "caja" ? "caja" : "red";
                if (m.Estado == "ok" && m.Errores.Count == 0 && m.Tipo != "tablero" && m.Tipo != "carroceria") Subir(z, zm, "ok", m.Nombre + ": contestó sin errores");
                if (m.Estado == "nosesabe" && z[zm].Nivel == "info" && zm != "red") { z[zm].Detalle = m.Nombre + ": " + m.Detalle; z[zm].SinChequear = true; }
                foreach (var e in m.Errores)
                {
                    string n = e.Ahora && (m.Tipo == "frenos" || m.Tipo == "direccion" || m.Tipo == "airbag") && e.Codigo[0] != 'U' ? "problema" : "atencion";
                    Subir(z, e.Codigo[0] == 'U' ? "red" : zm, n, m.Nombre + ": " + e.Codigo + (e.Info != null && e.Info.Conocido ? " " + e.Info.Titulo : ""));
                }
            }
            if (hayCaja && falta) z["caja"].Detalle = "No se pudieron leer todos los errores";
            if (!hayCaja && z["caja"].Nivel == "info" && !z["caja"].SinChequear) z["caja"].Detalle = "La caja no contestó por OBD estándar (en muchos autos manuales no tiene computadora)";

            foreach (var c in rv.Codigos)
            {
                string zona = c.Modulo == "Caja" ? "caja" : ZonaDeCodigo(c.Codigo);
                string grav = c.Tipo == "Pendiente" || c.Tipo == CodigoLeido.DeLaMarca ? "atencion" : (c.Info != null && c.Info.Gravedad == "problema") || c.Tipo == "Permanente" ? "problema" : "atencion";
                string que = c.Codigo + (c.Info != null && c.Info.Titulo.Length > 0 ? " " + c.Info.Titulo : "");
                Subir(z, zona, grav, que);
                if (zona != "red" && ZonaDeCodigo(c.Codigo) == "red") Subir(z, "red", grav, que);   // lo informa la caja, pero es de comunicación
            }
            if (rv.Monitores != null && rv.Monitores.LuzFalla) Subir(z, "motor", "problema", "Luz de falla prendida");
            foreach (var p in rv.Modo06)
            {
                if (p.SinHacer) continue;
                if (p.EsConteoFallas) { if (p.Cilindro > 0 && !p.Pasa) Subir(z, "motor", Modo06.NivelFallas(p.Tid == 0x0B ? p.Valor : 0, p.Tid == 0x0C ? p.Valor : 0), "Fallas de encendido en el cilindro " + p.Cilindro); continue; }
                if (p.Pasa || Evaluador.SoloFicha(p, rv.Codigos)) continue;
                string zona = (p.Mid >= 0x01 && p.Mid <= 0x10) || (p.Mid >= 0x21 && p.Mid <= 0x24) || (p.Mid >= 0x41 && p.Mid <= 0x50) || p.Mid == 0xB0 || p.Mid == 0xB1 || (p.Mid >= 0x90 && p.Mid <= 0x99) ? "escape" : (p.Mid >= 0x39 && p.Mid <= 0x3D) ? "tanque" : "motor";
                Subir(z, zona, "atencion", p.Nombre + " no pasa su autochequeo");
            }
            foreach (var h in rv.Hallazgos)
            {
                if (h.Titulo.StartsWith("La computadora agrega") || h.Titulo.StartsWith("La computadora saca") || h.Titulo.StartsWith("El motor no llega") || h.Titulo.StartsWith("Motor muy caliente") || h.Titulo.StartsWith("Motor recalentado"))
                    Subir(z, "motor", h.Nivel, h.Titulo);
                if (h.Titulo.StartsWith("Carga baja") || h.Titulo.StartsWith("Carga justa") || h.Titulo.StartsWith("Tensión") || h.Titulo.StartsWith("Batería baja"))
                    Subir(z, "bateria", h.Nivel, h.Titulo);
                if (h.Titulo.StartsWith("Batería algo baja")) { z["bateria"].SinChequear = true; z["bateria"].Detalle = h.Titulo + ". " + h.Detalle; }
                if (h.Titulo.StartsWith("Carga sin confirmar")) { z["bateria"].SinChequear = true; z["bateria"].Detalle = h.Titulo + ". " + h.Detalle; }
                if (h.Titulo.StartsWith("Batería con buena") || h.Titulo.StartsWith("Carga normal")) Subir(z, "bateria", "ok", h.Titulo);
                if (h.Titulo == Evaluador.CalentadorAfuera && z["escape"].Nivel == "ok") { z["escape"].Nivel = "info"; z["escape"].SinChequear = true; z["escape"].Detalle = h.Titulo + ". " + h.Detalle; }
            }
            if (rv.Bateria != null && rv.Bateria.Nivel != "info") Subir(z, "bateria", rv.Bateria.Nivel, rv.Bateria.Titulo);
            var r = new List<ZonaAuto>(z.Values);
            return r;
        }

        // Solo lo que se leyó de verdad: la luz del motor, la temperatura y la tensión. Lo que no se puede leer no se dibuja.
        public static List<Luz> Luces(Revision rv)
        {
            var ci = new CultureInfo("es-AR");
            var l = new List<Luz>();
            if (rv.Monitores != null)
                l.Add(new Luz { Id = "motor", Nombre = "Luz del motor", Estado = rv.Monitores.LuzFalla ? "encendida" : "apagada", Fuente = "Leída del auto", Nivel = "problema", Detalle = rv.Monitores.LuzFalla ? "La computadora del motor la tiene prendida" : "La computadora del motor la tiene apagada" });
            else
                l.Add(new Luz { Id = "motor", Nombre = "Luz del motor", Estado = "desconocida", Fuente = "No contestó", Nivel = "info", Detalle = "El auto no informó el estado" });

            double temp = Valor(rv, 0x05);
            if (!double.IsNaN(temp)) l.Add(new Luz { Id = "temperatura", Nombre = "Temperatura", Estado = temp >= Limites.TempMala ? "encendida" : "apagada", Valor = string.Format(ci, "{0:N0} °C", temp), Fuente = "Leída del auto", Nivel = "problema", Detalle = "Con el motor caliente, lo común es entre 80 y 105 °C" });

            double rpm = Valor(rv, 0x0C), v = rv.TensionBateria;
            bool enMarcha = !double.IsNaN(rpm) && rpm > 300;
            if (!double.IsNaN(v)) l.Add(new Luz { Id = "bateria", Nombre = "Batería", Estado = (enMarcha ? v < Limites.CargaMala || v > Limites.CargaMuyAlta : v < 11.5) ? "encendida" : "apagada", Valor = string.Format(ci, "{0:N1} V", v), Fuente = enMarcha ? "Con el motor en marcha" : "Con el motor apagado", Nivel = "problema", Detalle = enMarcha ? "En marcha, lo común es entre 13,5 y 14,8 V" : "Con el contacto puesto, menos de 11,5 V es poco" });
            return l;
        }

        public static List<NodoMapa> Mapa(Revision rv)
        {
            var l = new List<NodoMapa>();
            foreach (var comp in rv.Computadoras)
            {
                var p = comp.Split(new[] { " · " }, StringSplitOptions.None);
                string dir = p[0], nombre = p.Length > 1 ? p[1] : p[0];
                bool falta = rv.FaltaLeer.Count > 0;
                string nivel = falta ? "info" : "ok"; var vistos = new List<string>();
                foreach (var c in rv.Codigos)
                    if (c.Ecu == dir) { if (!vistos.Contains(c.Codigo)) vistos.Add(c.Codigo); string g = c.Tipo == "Pendiente" || c.Tipo == CodigoLeido.DeLaMarca ? "atencion" : (c.Info != null && c.Info.Gravedad == "problema") || c.Tipo == "Permanente" ? "problema" : "atencion"; if (Peso(g) > Peso(nivel)) nivel = g; }
                int n = vistos.Count;      // guardado y permanente es uno solo
                if (nombre == "Motor" && rv.Monitores != null && rv.Monitores.LuzFalla) nivel = "problema";
                l.Add(new NodoMapa { Nombre = nombre, Direccion = dir, Nivel = nivel, Detalle = n == 0 ? (falta ? "No se pudo leer" : "Sin errores") : n + (n == 1 ? " error" : " errores") });
            }
            var otras = new List<ModuloLeido>(rv.Modulos); if (rv.Airbag != null) otras.Add(rv.Airbag);
            foreach (var m in otras)
            {
                if (!m.Contesto) continue;
                var ya = l.Find(delegate(NodoMapa x) { return x.Direccion == m.Ecu; });
                if (ya != null)
                {
                    // Ya había contestado por la norma (la caja): se le suman los errores que dio aparte
                    int mas = 0; string peor = ya.Nivel;
                    foreach (var e in m.Errores)
                    {
                        if (rv.Codigos.Exists(delegate(CodigoLeido c) { return c.Ecu == m.Ecu && c.Codigo == e.Codigo; })) continue;
                        mas++; string g = e.Ahora && e.Codigo[0] != 'U' ? "problema" : "atencion"; if (Peso(g) > Peso(peor)) peor = g;
                    }
                    if (mas > 0) { int n0 = 0; var vistos = new List<string>(); foreach (var c in rv.Codigos) if (c.Ecu == m.Ecu && !vistos.Contains(c.Codigo)) { vistos.Add(c.Codigo); n0++; } ya.Nivel = peor; ya.Detalle = (n0 + mas) + (n0 + mas == 1 ? " error" : " errores"); }
                    continue;
                }
                // Una lamparita quemada está pasando ahora, pero no es lo mismo que los frenos: donde se sabe qué tan grave es, vale eso
                string nv = m.Estado != "ok" ? "info" : m.Errores.Count == 0 ? "ok" : m.Errores.Exists(delegate(ErrorModulo e) { return e.Ahora && (e.Info != null && e.Info.Familia == "fiat50" ? e.Info.Gravedad == "problema" : e.Codigo[0] != 'U'); }) ? "problema" : "atencion";
                bool ajena = Kilometros.OtroChasis(rv, m); if (ajena && nv != "problema") nv = "atencion";
                l.Add(new NodoMapa { Nombre = m.Nombre, Direccion = m.Ecu, Nivel = nv, Detalle = ajena ? (m.Errores.Count > 0 ? m.Detalle + " · es de otro auto" : "Es de otro auto") : m.Estado != "ok" ? "Contesta, sin leer" : m.Detalle + (m.Nota.Length > 0 ? " · " + char.ToLowerInvariant(m.Nota[0]) + m.Nota.Substring(1) : "") });
            }
            return l;
        }

        // Mientras lee: qué partes del auto ya contestaron. Azul = leído, no quiere decir que esté bien
        public static List<ZonaAuto> ZonasLeyendo(CalidadLectura q)
        {
            var l = new List<ZonaAuto>();
            foreach (var x in new[] { new[] { "red", "Conexión", "conexion,chasis" }, new[] { "bateria", "Batería", "bateria" }, new[] { "motor", "Motor", "luz,guardados,pendientes,permanentes" }, new[] { "escape", "Autochequeos", "contadores,km,autochequeos,motor" }, new[] { "frenos", "Frenos y otras", "computadoras" } })
            {
                int listos = 0, mal = 0, total = 0; bool ahora = false;
                foreach (var id in x[2].Split(','))
                {
                    var p = q.Paso(id); total++;
                    if (p.Estado == "encurso" && id != "conexion") ahora = true;
                    if (p.Estado == "ok" || p.Estado == "noinforma" || p.Estado == "dudoso" || id == "conexion") listos++;
                    if (p.Estado == "fallo") mal++;
                }
                if (listos + mal == 0 && !ahora) continue;
                bool fin = listos + mal == total && !ahora;
                l.Add(new ZonaAuto { Id = x[0], Nombre = x[1] + (fin ? "" : "..."), Nivel = fin ? "leido" : "leyendo", Detalle = fin ? "Ya se leyó" : "Leyendo" });
            }
            return l;
        }

        // El color de cada cilindro: cuenta el promedio (si se repite) y el último recorrido
        public static Dictionary<int, string> NivelPorCilindro(List<Prueba06> m06)
        {
            var d = new Dictionary<int, string>();
            foreach (var p in m06)
            {
                if (!p.EsConteoFallas || p.Cilindro <= 0 || p.SinHacer) continue;
                string n = Modo06.NivelFallas(p.Tid == 0x0B ? p.Valor : 0, p.Tid == 0x0C ? p.Valor : 0), antes;
                if (!d.TryGetValue(p.Cilindro, out antes) || Peso(n) > Peso(antes)) d[p.Cilindro] = n;
            }
            return d;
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

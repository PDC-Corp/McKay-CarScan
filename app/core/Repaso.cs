// MCKAY CARSCAN - Repaso: lo que dijo el auto, repartido en las tarjetas que van abajo del dibujo (ver Escenario.cs) y en qué orden conviene mirarlo.
// Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE).
// Regla: una tarjeta lleva color solo con lo que contestó el auto. Lo que no se pudo leer va en gris y lo dice; nunca en verde.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;

namespace McKayCarScan
{
    // Algo para mirar: una falla, un valor raro o los km que no coinciden
    public class Cosa
    {
        public string Nivel = "", Titulo = "", Sub = "", Texto = "", Mecanico = "", Codigo = "";
        internal string Frase = "";                             // la explicación, sin los km
        public string Ir = "", IrTexto = "";                    // a dónde lleva el renglón de abajo
        public string Imagen = "", EnPantalla = ""; public List<ParteVista> Partes; public bool Apagada;
        public int Grupo = Grupos.Mirar; public string Tema = ""; public List<string> Codigos = new List<string>(); public List<CodigoJunto> Juntas = new List<CodigoJunto>();      // en qué grupo va (ver Grupos.cs) · si junta varias fallas de lo mismo, cuáles
        public Revision Km;                                     // con los km de cada computadora, en barras
        public string Rueda = "";                               // «delantera izquierda»: si el auto dijo cuál es
        public Tarjeta De;
    }

    public class Tarjeta
    {
        public string Id = "", Nombre = "", Estado = "";
        public string Nivel = "info";                           // problema / atencion / ok / dato (se midió, y no se opina) / info (no se sabe) / leyendo / leido
        public bool Fija = true;                                // las fijas están siempre; las otras, solo si hay algo para decir
        public List<Cosa> Cosas = new List<Cosa>();             // lo que hay para mirar
        public Cosa Bien = new Cosa();                          // lo que se cuenta al tocarla, si no hay nada para mirar
        public Cosa Primera { get { return Cosas.Count > 0 ? Cosas[0] : Bien; } }
    }

    public class Repaso
    {
        public List<Tarjeta> Tarjetas = new List<Tarjeta>();
        public List<Cosa> Cosas = new List<Cosa>();             // todas, de la más importante a la menos
        public List<string[]> Pasos = new List<string[]>();     // mientras lee: nombre y estado (listo, ahora, falta, mal)
        public string Modo = "resultado";                       // antes / leyendo / resultado
        public string Titulo = "";                              // «3 cosas para mirar»; vacío: no hay ninguna
        public string Tambien = "";                             // «Además hay 2 cosas para mirar.», cuando el título son los km
        public Tarjeta Buscar(string id) { return Tarjetas.Find(delegate(Tarjeta t) { return t.Id == id; }); }

        static readonly CultureInfo Es = CultureInfo.GetCultureInfo("es-AR");
        static int Peso(string n) { return n == "problema" ? 3 : n == "atencion" ? 2 : n == "ok" ? 1 : 0; }

        static readonly string[][] Fijas = { new[] { "refrigeracion", "Refrigeración", "refrigeracion" }, new[] { "motor", "Motor", "motor-l4" }, new[] { "bateria", "Batería", "bateria" }, new[] { "frenos", "Frenos", "freno" }, new[] { "tablero", "Km del tablero", "tablero" }, new[] { "escape", "Escape", "escape2" }, new[] { "tanque", "Tanque", "tanque" } };
        static readonly string[][] Otras = { new[] { "direccion", "Dirección", "direccion" }, new[] { "caja", "Caja", "caja" }, new[] { "airbag", "Airbag", "airbag" }, new[] { "luces", "Luces", "optica" }, new[] { "carroceria", "Carrocería", "ecu" }, new[] { "red", "Computadoras", "red" } };
        // En qué tarjeta va cada pieza; la que no está acá es del motor
        static readonly Dictionary<string, string> DePieza = new Dictionary<string, string>
        {
            { "refrigeracion", "refrigeracion" }, { "bateria", "bateria" }, { "alternador", "bateria" }, { "abs", "frenos" }, { "freno", "frenos" }, { "tablero", "tablero" }, { "tanque", "tanque" },
            { "escape", "escape" }, { "sonda", "escape" }, { "catalizador", "escape" }, { "dpf", "escape" }, { "scr", "escape" }, { "caja", "caja" }, { "direccion", "direccion" }, { "airbag", "airbag" },
            { "puerta", "carroceria" }, { "aire", "carroceria" }, { "eje", "carroceria" }, { "red", "red" },
            { "optica", "luces" }, { "antiniebla", "luces" }, { "farotrasero", "luces" }, { "luzpatente", "luces" }
        };

        static Repaso Vacio(string modo)
        {
            var r = new Repaso { Modo = modo };
            foreach (var f in Fijas) r.Tarjetas.Add(new Tarjeta { Id = f[0], Nombre = f[1], Bien = new Cosa { Titulo = f[1], Imagen = f[2] } });
            return r;
        }
        Tarjeta Traer(string id)
        {
            var t = Buscar(id); if (t != null) return t;
            foreach (var o in Otras) if (o[0] == id) { Tarjetas.Add(t = new Tarjeta { Id = id, Nombre = o[1], Fija = false, Bien = new Cosa { Titulo = o[1], Imagen = o[2] } }); return t; }
            return Buscar("motor");
        }

        // ---- Antes de leer: todo en gris ---------------------------------------------------------------------------
        public static Repaso Antes()
        {
            var r = Vacio("antes"); foreach (var t in r.Tarjetas) { t.Estado = "Falta leer"; t.Bien.Apagada = true; } return r;
        }

        // ---- Mientras lee: qué parte se está leyendo. «Leído» no quiere decir que esté bien: eso se sabe al final ----
        static readonly string[][] DePaso = { new[] { "bateria", "bateria", "bateria" }, new[] { "motor", "luz,guardados,pendientes,permanentes", "luz,guardados,pendientes" }, new[] { "tanque", "contadores", "contadores" }, new[] { "escape", "km,autochequeos", "autochequeos" }, new[] { "refrigeracion", "motor", "motor" }, new[] { "frenos", "computadoras", "@frenos" }, new[] { "tablero", "computadoras", "@tablero" } };
        static readonly string[][] Renglones = { new[] { "Conexión y chasis", "conexion,chasis" }, new[] { "Batería", "bateria" }, new[] { "Fallas del motor", "luz,guardados,pendientes,permanentes" }, new[] { "Contadores y autochequeos", "contadores,km,autochequeos" }, new[] { "Temperatura y sensores", "motor" }, new[] { "Frenos, tablero y otras", "computadoras" } };
        static string Como(CalidadLectura q, string ids)
        {
            int listos = 0, total = 0, mal = 0; bool ahora = false;
            foreach (var id in ids.Split(','))
            {
                var p = q == null ? null : q.Paso(id); total++; if (p == null) continue;
                if (p.Estado == "encurso" && !(id == "conexion" && q.Paso("chasis").Estado != "pendiente")) ahora = true; else if (p.Estado == "fallo") mal++; else if (p.Estado != "pendiente") listos++;
            }
            return listos + mal == total ? (mal == total ? "mal" : "listo") : ahora || listos + mal > 0 ? "ahora" : "falta";
        }
        public static Repaso Leyendo(CalidadLectura q)
        {
            var r = Vacio("leyendo"); foreach (var x in Renglones) r.Pasos.Add(new[] { x[0], Como(q, x[1]) });
            foreach (var x in DePaso)
            {
                var t = r.Buscar(x[0]); string c = Como(q, x[1]);
                // «Leído» solo si llegó un dato. Terminar de preguntar no alcanza: en un C3 decía «Leído» en los frenos y en el tablero, y no habían contestado
                string que = c == "listo" ? QueDio(q, x[2]) : "";
                t.Nivel = c == "listo" ? (que == "Leído" ? "leido" : "info") : c == "ahora" ? "leyendo" : "info"; t.Estado = c == "listo" ? que : c == "ahora" ? "Leyendo..." : c == "mal" ? "No se pudo leer" : "Falta leer"; t.Bien.Apagada = t.Nivel == "info";
            }
            return r;
        }
        static string QueDio(CalidadLectura q, string ids)
        {
            if (ids[0] == '@') { string p = q.Parte(ids.Substring(1)); return p.Length > 0 ? p : "No contestó"; }
            foreach (var id in ids.Split(',')) { var p = q.Paso(id); if (p != null && (p.Estado == "ok" || p.Estado == "dudoso")) return "Leído"; } return "No lo informa";
        }
        // La que se está leyendo; mientras se conecta, ninguna
        public Tarjeta Ahora { get { return Tarjetas.Find(delegate(Tarjeta t) { return t.Nivel == "leyendo"; }); } }

        // ---- El resultado --------------------------------------------------------------------------------------------
        public static Repaso De(Revision rv)
        {
            var r = Vacio("resultado"); var piezas = Piezas.Ver(rv); var niveles = Piezas.Niveles(rv); var zonas = Resumen.Zonas(rv); var usadas = new List<PiezaVista>();
            string motor = Piezas.MotorDe(rv), escape = Piezas.EscapeDe(rv);
            r.Buscar("motor").Bien.Imagen = motor.Length > 0 ? motor : "ecu";       // no se sabe qué motor es: en vez de inventar uno, su computadora
            if (escape.Length > 0) r.Buscar("escape").Bien.Imagen = escape;
            // 1. Los códigos, cada uno una sola vez. Las guardadas de antes no van en el dibujo: están en la lista, con sus km
            var juntos = rv.Juntos(); var deAntes = new List<KeyValuePair<string, CodigoJunto>>();
            foreach (var j in juntos)
            {
                PiezaVista p = piezas.Find(delegate(PiezaVista x) { return x.Codigos.Contains(j.Codigo); }); string n; if (!niveles.TryGetValue(j.Codigo, out n)) n = "atencion"; if (p != null) usadas.Add(p);
                var c = new Cosa { Nivel = n, Codigo = j.Codigo, Ir = "cod|" + j.Codigo, IrTexto = j.Info != null && j.Info.Causas.Count > 0 ? "Ver causas y síntomas" : "Ver el código" };
                c.Titulo = p != null && p.Codigos.Count == 1 ? NombreDe(p) : p != null ? DeParte(p, j.Codigo, Piezas.Familia(j, rv)) : j.Info != null && j.Info.Conocido ? j.Info.Titulo : "Falla propia de la marca";
                c.Sub = (n == "problema" ? "Importante" : "Para atender") + ", código " + j.Codigo + (j.Fuerza == 1 ? " (pendiente)" : j.SoloMarca ? " (guardado)" : "");
                c.Texto = j.Info == null || !j.Info.Conocido ? DeQuien(rv, j) + "La app no tiene la explicación de este código. Anotalo para el mecánico." : j.Info.Frase.Length > 0 ? j.Info.Frase : j.Info.QueEs.Length > 0 ? Frases(j.Info.QueEs, 190) : j.Info.Titulo;
                if (j.SoloMarca && j.Codigo == "P0460" && rv.Familia == "psa") c.Texto = "Al motor no le llega bien el nivel de nafta. Puede ser el medidor del tanque, el cable o el dato que le pasa otra computadora.";      // así la llama la tabla de ese motor
                if (j.SoloMarca) c.Texto += " La guarda el motor en su propia lista: no se sabe si está pasando ahora.";
                c.Mecanico = j.Info == null ? "" : Frases(j.Info.Mecanico, 190);
                var rueda = j.Info == null ? Match.Empty : Regex.Match(j.Info.Titulo, "rueda (delantera|trasera) (izquierda|derecha)"); if (rueda.Success) { c.Rueda = rueda.Value.Substring(6); if (c.Rueda.EndsWith("derecha", StringComparison.Ordinal)) c.Texto += " Está del otro lado del que se ve."; }
                c.Grupo = j.Grupo; c.Tema = Grupos.Tema(j); c.Codigos.Add(j.Codigo); c.Juntas.Add(j); c.Frase = Punto(c.Texto); if (!j.SoloMarca) c.Texto = (Punto(c.Texto) + " " + Cuando(j)).Trim();
                string va = p != null ? TarjetaDe(p.Id) : DeLugar(j); if (c.Grupo == Grupos.DeAntes) { deAntes.Add(new KeyValuePair<string, CodigoJunto>(va, j)); continue; }
                if (va == "luces") { c.Rueda = p != null && (p.Id == "farotrasero" || p.Id == "luzpatente") || p == null && Atras.IsMatch(j.Info.Titulo) ? "atras" : "adelante"; c.Titulo = Prolijo(j.Info.Titulo); }      // el código dice cuál es y de qué lado
                r.Sumar(va, c, p); if (va == "luces" && p == null && c.Rueda == "atras") c.Imagen = "farotrasero";
            }
            // 2. Los avisos que no son un código: cada uno en su lugar, y si no tiene uno, en «Computadoras»
            foreach (var h in rv.Hallazgos)
            {
                if (Peso(h.Nivel) < 2 || h.Titulo == rv.Km.Titulo) continue; string t = h.Titulo;
                if (Regex.IsMatch(t, "^(Tiene \\d+ fallas?|\\d+ fallas? (guardada|pendiente)s?|Hay fallas permanentes|No se pudo leer|Quedó algo sin leer|Esta lectura no tiene|La luz de falla estuvo|Hay fallas de encendido|Un autochequeo no pasa|\\d+ autochequeos no pasan)")) continue;
                if (rv.Modulos.Exists(delegate(ModuloLeido m) { return m.Errores.Count > 0 && t.StartsWith(m.Nombre + ": ", StringComparison.Ordinal); }) || rv.Airbag != null && t.StartsWith(rv.Airbag.Nombre + ": ", StringComparison.Ordinal)) continue;      // ya están, uno por uno
                if (r.Tarjetas.Exists(delegate(Tarjeta x) { return x.Cosas.Exists(delegate(Cosa c) { return c.Codigo.Length > 0 && h.Detalle.IndexOf("(" + c.Codigo, StringComparison.Ordinal) >= 0; }); })) continue;      // habla de un código que ya está
                bool luz = t.StartsWith("La luz de falla del motor", StringComparison.Ordinal); if (luz && r.Buscar("motor").Cosas.Count + r.Buscar("escape").Cosas.Count + r.Buscar("tanque").Cosas.Count > 0) continue;
                string aviso = AvisosRed.Tarjeta(t), id = aviso.Length > 0 ? aviso : luz || Empieza(t, "La computadora agrega", "La computadora saca") ? "motor" : Empieza(t, "Motor muy caliente") ? "refrigeracion" : Empieza(t, "Carga ", "Tensión", "Batería") || rv.Bateria != null && t == rv.Bateria.Titulo ? "bateria" : Empieza(t, "Al tablero", "El tablero") ? "tablero" : t.IndexOf("airbag", StringComparison.Ordinal) >= 0 ? "airbag" : "red";
                PiezaVista p = id == "motor" ? null : piezas.Find(delegate(PiezaVista x) { return x.Id == id && Peso(x.Nivel) > 1; }); if (p != null) usadas.Add(p);
                r.Sumar(id, new Cosa { Nivel = h.Nivel, Titulo = Corto(t), Sub = h.Nivel == "problema" ? "Importante" : "Para atender", Texto = (Corto(t) != t ? t + ". " : "") + Frases(h.Detalle, 260), Ir = "sec|cdHallazgos", IrTexto = "Verlo en el informe", Rueda = id == "luces" ? "adelante" : "" }, p);
            }
            // 3. Las piezas que fallan sin un código: un autochequeo que no pasa, las fallas de encendido de un cilindro
            foreach (var p in piezas) if (Peso(p.Nivel) > 1 && !usadas.Contains(p) && p.Id != "tablero") { r.Sumar(TarjetaDe(p.Id), new Cosa { Nivel = p.Nivel, Titulo = NombreDe(p), Sub = p.Nivel == "problema" ? "Importante" : "Para atender", Texto = p.Dice.Count > 0 ? Punto(p.Dice[0]) : "", Ir = "sec|cdPiezas", IrTexto = "Verlo en el informe" }, p); }
            foreach (var z in zonas) foreach (var m in z.Motivos)
                if (m.Texto.EndsWith(" no pasa su autochequeo", StringComparison.Ordinal)) { string que = m.Texto.Substring(0, m.Texto.Length - 23); if (!piezas.Exists(delegate(PiezaVista x) { return x.Dice.Exists(delegate(string s) { return s.IndexOf(que, StringComparison.Ordinal) >= 0; }); })) r.Sumar(z.Id, new Cosa { Nivel = m.Nivel, Titulo = "Autochequeo que no pasa", Sub = "Para atender", Texto = "El auto midió esto y le dio fuera de lo normal: " + que + ".", Ir = "sec|cdHallazgos", IrTexto = "Verlo en el informe" }, null); }
            r.Kilometros(rv);
            r.LoDemas(rv, zonas); r.DeAntes(deAntes);
            foreach (var t in r.Tarjetas)
            {
                if (t.Cosas.Count == 0) continue;
                Ordenar(t.Cosas); t.Nivel = t.Cosas[0].Nivel; if (t.Id == "tablero" && t.Cosas[0].Km == null) t.Nombre = "Tablero";
                if (t.Id != "tablero" || t.Cosas[0].Km == null) { int n = 0; foreach (var c in t.Cosas) n += Math.Max(1, c.Codigos.Count); t.Estado = n > 1 ? n + (t.Cosas.TrueForAll(delegate(Cosa c) { return c.Codigo.Length > 0; }) ? " fallas" : " cosas") : t.Cosas[0].Codigo.Length > 0 ? "1 falla" : "Para mirar"; }
                // La carrocería avisa que no puede hablar con el airbag: no es una falla que haya guardado el airbag
                if (t.Id == "airbag" && t.Cosas.Count == 1 && t.Cosas[0].Codigo == "U1726") { bool ya = rv.Modulos.Exists(delegate(ModuloLeido m) { return m.Errores.Exists(delegate(ErrorModulo e) { return e.Codigo == "U1726" && e.Ahora; }); }); t.Estado = ya ? "No se comunica" : "No se comunicó"; }
                r.Cosas.AddRange(t.Cosas);
            }
            Ordenar(r.Cosas); var km = r.Cosas.Find(delegate(Cosa c) { return c.Km != null; }); if (km != null) { r.Cosas.Remove(km); r.Cosas.Insert(0, km); }     // los km, siempre primero
            // En el título va solo lo que conviene mirar antes de comprar. Si no hay nada de eso, lo que sigue, dicho como lo que es
            int q = r.Del(Grupos.Mirar) - (km != null ? 1 : 0), sin = r.Del(Grupos.SinExplicar), arreglar = r.Del(Grupos.Arreglar), antes = deAntes.Count, grupo = q > 0 || km != null ? Grupos.Mirar : sin > 0 ? Grupos.SinExplicar : arreglar > 0 ? Grupos.Arreglar : antes > 0 ? Grupos.DeAntes : 0;
            string cuantas = q == 1 ? "1 cosa" : q + " cosas";
            r.Titulo = km != null ? (rv.Km.Resultado == "nocoincide" ? "Los km no coinciden" : rv.Km.Titulo) : grupo == Grupos.Mirar ? cuantas + " para mirar" : grupo == Grupos.SinExplicar ? (sin == 1 ? "1 falla sin explicación" : sin + " fallas sin explicación") : grupo == Grupos.Arreglar ? (arreglar == 1 ? "1 cosa para arreglar" : arreglar + " cosas para arreglar") : grupo == Grupos.DeAntes ? (antes == 1 ? "1 falla guardada de antes" : antes + " fallas guardadas de antes") : "";
            r.Tambien = (km != null && q > 0 ? "Además hay " + cuantas + " para mirar. " : "") + Grupos.Resto(juntos, grupo); r.Tambien = r.Tambien.Trim();
            return r;
        }
        int Del(int grupo) { return Cosas.FindAll(delegate(Cosa c) { return c.Grupo == grupo; }).Count; }
        // «2 de 3 para mirar»: en su grupo
        public string Donde(Cosa c)
        {
            var l = Cosas.FindAll(delegate(Cosa x) { return x.Grupo == c.Grupo; }); string que = c.Grupo == Grupos.Arreglar ? " para arreglar" : c.Grupo == Grupos.SinExplicar ? " sin explicación" : " para mirar";
            return l.Count == 1 ? c.Grupo == Grupos.Arreglar ? "Para arreglar, con menos apuro" : c.Grupo == Grupos.SinExplicar ? "Sin explicación en la app" : "Lo que hay para mirar" : (l.IndexOf(c) + 1) + " de " + l.Count + que;
        }
        // Con cuántos km quedó guardada y si volvió. Si no se sabe ninguna de las dos cosas, nada
        static string Cuando(CodigoJunto j)
        {
            var e = j.ConKm; bool volvio = j.Casos.Exists(delegate(KeyValuePair<string, ErrorModulo> c) { return c.Value.Volvio; }), ahora = j.Casos.Exists(delegate(KeyValuePair<string, ErrorModulo> c) { return c.Value.Ahora; });
            return e == null ? j.SinKm ? "El auto no guardó con cuántos km apareció." : "" : !e.Confirmado ? "Apareció " + e.Detalle + (ahora ? ", y está pasando ahora." : ". El auto todavía no la confirmó.") : "Quedó guardada " + e.Detalle + (ahora ? ", y está pasando ahora." : volvio ? ", y volvió a aparecer hace poco." : ".");
        }
        // Dos, cada una con lo suyo; más, entre qué km aparecieron. La explicación va una sola vez
        static string DeVarias(Cosa c)
        {
            var s = new List<string>(); double min = double.NaN, max = double.NaN;
            foreach (var j in c.Juntas)
            {
                string k = Cuando(j); var e = j.ConKm; if (e != null) { if (!(min <= e.Km)) min = e.Km; if (!(max >= e.Km)) max = e.Km; }
                s.Add(Prolijo(j.Info.Titulo) + (k.Length > 0 ? ": " + char.ToLower(k[0], Es) + k.Substring(1) : "."));
            }
            bool dice = c.Frase.Length > 0 && !c.Juntas.Exists(delegate(CodigoJunto j) { return Punto(j.Info.Titulo) == c.Frase; }); string frase = dice ? c.Frase : "";
            if (s.Count <= 2) return string.Join(" ", s.ToArray()) + (dice ? " " + frase : "");
            return (frase + (double.IsNaN(min) ? "" : " Aparecieron " + (max - min < 1 ? "a los " + max.ToString("N0", Es) : "entre los " + min.ToString("N0", Es) + " y los " + max.ToString("N0", Es)) + " km.")).Trim();
        }
        // La parte que solo tiene fallas guardadas de antes: ni verde ni amarilla, y lo dice
        void DeAntes(List<KeyValuePair<string, CodigoJunto>> l)
        {
            foreach (var t in Tarjetas)
            {
                var suyas = new List<string>(); foreach (var x in l) if (x.Key == t.Id) suyas.Add(x.Value.Codigo); if (suyas.Count == 0) continue;
                string dice = (t.Id == "tablero" ? "La computadora del tablero" : t.Id == "red" ? "El auto" : "Su computadora") + (suyas.Count == 1 ? " tiene una falla guardada de antes" : " tiene " + suyas.Count + " fallas guardadas de antes") + " (" + (suyas.Count > 4 ? string.Join(", ", suyas.GetRange(0, 4).ToArray()) + " y más" : string.Join(", ", suyas.ToArray())) + "): cuando se leyó no estaba" + (suyas.Count == 1 ? "" : "n") + " volviendo a aparecer.";
                if (t.Cosas.Count > 0) continue;
                if (t.Id == "tablero") { t.Bien.Texto = (Punto(t.Bien.Texto) + " " + dice).Trim(); continue; }
                t.Nivel = "dato"; t.Estado = suyas.Count + " de antes"; Contar(t, dice);
            }
        }
        void Sumar(string tarjeta, Cosa c, PiezaVista p)
        {
            var t = Traer(tarjeta); c.De = t;
            // Dos fallas de lo mismo son una sola cosa para mirar
            var ya = c.Tema.Length == 0 ? null : t.Cosas.Find(delegate(Cosa x) { return x.Tema == c.Tema && x.Grupo == c.Grupo; });
            if (ya != null)
            {
                ya.Codigos.Add(c.Codigo); ya.Juntas.AddRange(c.Juntas); ya.Titulo = c.Tema; if (Peso(c.Nivel) > Peso(ya.Nivel)) ya.Nivel = c.Nivel;
                ya.Sub = (ya.Nivel == "problema" ? "Importante" : "Para atender") + ", códigos " + string.Join(", ", ya.Codigos.GetRange(0, ya.Codigos.Count - 1).ToArray()) + " y " + c.Codigo;
                ya.Texto = DeVarias(ya); return;
            }
            if (p != null && p.HayImagen) { c.Imagen = p.Imagen; c.Partes = p.Partes; c.EnPantalla = p.EnPantalla; } else c.Imagen = t.Bien.Imagen;
            t.Cosas.Add(c);
        }
        // Primero por grupo (ver Grupos.cs). A igual importancia, primero los códigos y después el orden en que vinieron: List.Sort no lo respeta
        static void Ordenar(List<Cosa> l) { var o = new List<Cosa>(); foreach (int g in Grupos.Orden) for (int n = 3; n >= 0; n--) foreach (bool cod in new[] { true, false }) foreach (var c in l) if (c.Grupo == g && Peso(c.Nivel) == n && c.Codigo.Length > 0 == cod) o.Add(c); l.Clear(); l.AddRange(o); }

        void Kilometros(Revision rv)
        {
            var t = Buscar("tablero"); var k = rv.Km; bool hay = rv.Kms.Exists(delegate(KmLeido x) { return !x.Descartado; }); string pantalla = "";
            double a = McKayCarScan.Kilometros.Anotados(rv.KmTablero); if (!double.IsNaN(a)) pantalla = a.ToString("N0", Es); else foreach (var x in rv.Kms) if (x.Lugar == "tablero" && !x.Descartado && !x.Dudoso) pantalla = x.Km.ToString("N0", Es);
            t.Estado = k.Resultado != "nosesabe" ? k.Corto : pantalla.Length > 0 ? pantalla + " km" : !double.IsNaN(k.Referencia) ? k.Referencia.ToString("N0", Es) + " km" : "No se sabe"; t.Nivel = Peso(k.Nivel) > 0 ? k.Nivel : hay ? "dato" : "info";      // lo que se anotó a mano no lo dijo el auto
            string quien = McKayCarScan.Kilometros.DeQuien(rv); if (!hay && !double.IsNaN(a)) t.Estado = pantalla + ", anotados";
            var c = new Cosa { Nivel = k.Nivel, Titulo = "Kilómetros", Sub = k.Titulo + (quien.Length > 0 && pantalla.Length > 0 ? ". " + pantalla + " km, " + quien : ""), Texto = Frases(k.Detalle, 330), EnPantalla = pantalla, Km = hay ? rv : null, Ir = "sec|cdKmInforme", IrTexto = "Ver más de los km", Imagen = "tablero", Apagada = !hay && pantalla.Length == 0 };
            if (Peso(k.Nivel) < 2) { t.Bien = c; return; }
            c.Km = rv; c.De = t; c.Partes = new List<ParteVista> { new ParteVista { Id = "todo", Nivel = k.Nivel } }; t.Cosas.Add(c);
        }

        // Lo que no tiene nada para mirar: qué contestó, qué falta chequear y qué no se pudo leer
        void LoDemas(Revision rv, List<ZonaAuto> zonas)
        {
            foreach (var x in new[] { "motor", "escape", "tanque", "caja", "airbag" })
            {
                var z = zonas.Find(delegate(ZonaAuto y) { return y.Id == x; }); if (z == null || Buscar(x) == null && z.Nivel != "ok") continue; var t = Traer(x); if (t.Cosas.Count > 0) continue;
                bool luz = Peso(z.Nivel) > 1, recien = rv.PuedeBorrado && z.Nivel == "ok" && x != "caja" && x != "airbag";      // lo único que tiene es la luz prendida, por algo que ya está en otra tarjeta
                t.Nivel = recien ? "dato" : z.Nivel == "ok" ? "ok" : "info"; t.Estado = z.Nivel == "ok" ? x == "airbag" ? "Sin avisos" : "Sin fallas" : luz ? "Luz prendida" : z.Detalle.StartsWith(Evaluador.CalentadorAfuera, StringComparison.Ordinal) ? "Un dato afuera" : x == "caja" && rv.CajaManual ? "Es manual" : z.SinChequear ? "Sin chequear" : z.Detalle.StartsWith("Los diésel", StringComparison.Ordinal) ? "No lo mide" : "No se pudo leer";
                // Las fallas que guardó están en otra tarjeta: no se dice que su computadora no tiene ninguna
                bool deOtra = x == "motor" && z.Nivel == "ok" && rv.Codigos.Exists(delegate(CodigoLeido c) { return c.Modulo == "Motor"; }); if (deOtra) t.Estado = "Nada del motor";
                Contar(t, deOtra ? "Lo que guardó su computadora es de otra parte del auto: está en su tarjeta." : luz ? "La luz de falla del tablero está prendida por lo que se ve en otra tarjeta." : recien ? "No hay fallas. " + rv.BorradoTexto + ": puede que todavía no hayan vuelto a aparecer." : z.Detalle.Length > 0 ? z.Detalle : "El auto no contestó por esta parte. No quiere decir que esté mal.");
            }
            foreach (var x in new[] { "frenos", "direccion" })
            {
                var m = rv.Modulos.Find(delegate(ModuloLeido y) { return y.Tipo == x; }); bool bien = m != null && m.Estado == "ok" && m.Errores.Count == 0; if (x == "direccion" && !bien) continue; var t = Traer(x); if (t.Cosas.Count > 0) continue;
                t.Nivel = bien ? "ok" : "info"; t.Estado = bien ? "Sin avisos" : m != null && m.FaltoSaludo ? "Falta leer" : m != null && m.Contesto ? "Contesta, sin leer" : m != null && m.Estado == "nocontesta" ? "No contestó" : "No se pudo leer";
                var z = zonas.Find(delegate(ZonaAuto y) { return y.Id == "frenos"; }); Contar(t, bien ? "Su computadora contestó que no tiene fallas." + (x == "frenos" ? " No mide las pastillas, los discos ni el líquido: hacelos mirar." : "") : m != null && m.FaltoSaludo ? LectorModulos.ApagarElMotor : (z != null && z.Nivel == "info" && z.Detalle.Length > 0 ? Punto(z.Detalle) : "Su computadora no contestó.") + " No quiere decir que estén mal: probalos.");
            }
            var agua = Buscar("refrigeracion"); double temp = double.NaN; foreach (var v in rv.Instantaneos) if (v.Pid == 0x05) temp = v.Valor;
            if (agua.Cosas.Count == 0)
            {
                var e = Vivo.Juzgar(0x05, temp, null, new ContextoVivo { Temp = temp, Rpm = rv.EnMarcha ? 800 : 0 }); agua.Nivel = double.IsNaN(temp) ? "info" : e.Nivel;
                agua.Estado = double.IsNaN(temp) ? "No se midió" : temp.ToString("N0", Es) + " °C" + (temp < Limites.AguaCaliente ? ", frío" : ""); Contar(agua, double.IsNaN(temp) ? "El auto no informó la temperatura del motor." : temp < Limites.AguaCaliente ? "El motor todavía no calentó: así no se puede saber cómo trabaja la refrigeración." : e.Motivo);
            }
            var bat = Buscar("bateria"); if (bat.Cosas.Count == 0)
            {
                var z = zonas.Find(delegate(ZonaAuto y) { return y.Id == "bateria"; }); double v = rv.TensionBateria; bat.Nivel = double.IsNaN(v) ? "info" : z != null && z.Nivel == "dato" ? "dato" : "info";
                bat.Estado = double.IsNaN(v) ? "No se midió" : v.ToString("N1", Es) + " V";
                var h = rv.Hallazgos.Find(delegate(Hallazgo y) { return (y.Titulo.StartsWith("Batería", StringComparison.Ordinal) || y.Titulo.StartsWith("Carga", StringComparison.Ordinal)) && !rv.Modulos.Exists(delegate(ModuloLeido m) { return y.Titulo.StartsWith(m.Nombre, StringComparison.Ordinal); }); }); Contar(bat, h != null ? Frases(h.Titulo + ". " + h.Detalle, 260) : double.IsNaN(v) ? "El auto no informó la tensión." : "Se midió " + v.ToString("N1", Es) + " V.");
            }
        }
        static void Contar(Tarjeta t, string texto) { t.Bien.Nivel = t.Nivel; t.Bien.Sub = t.Estado; t.Bien.Texto = Punto(texto); t.Bien.Apagada = t.Nivel == "info" && t.Estado.StartsWith("No ", StringComparison.Ordinal); }

        // ---- Nombres --------------------------------------------------------------------------------------------------
        static bool Empieza(string t, params string[] con) { foreach (var c in con) if (t.StartsWith(c, StringComparison.Ordinal)) return true; return false; }
        public static string TarjetaDe(string pieza) { string t; return DePieza.TryGetValue(pieza, out t) ? t : "motor"; }
        // Las luces de afuera: las nombra el título del código. Las de adentro, el baúl y las puertas quedan en «Carrocería»
        static readonly Regex Luces = new Regex("^(Circuito de (la )?)?(Tercera luz|Luz|Luces|Faro) (?!de techo|del baúl|de las puertas|interior|de falla|indicadora|del alternador|de regener|de toma)", RegexOptions.IgnoreCase), Atras = new Regex("freno|tras|patente", RegexOptions.IgnoreCase);
        static string Prolijo(string t) { t = Regex.Replace(t, "^(Circuito|Control) de(l| la| las| los)? ", "").Replace("/abierto", ""); return char.ToUpper(t[0], Es) + t.Substring(1); }
        // De un código sin explicación, por lo menos en qué computadora está
        static string DeQuien(Revision rv, CodigoJunto j)
        {
            var l = new List<string>(); foreach (var m in rv.Modulos) if (m.Errores.Exists(delegate(ErrorModulo e) { return e.Codigo == j.Codigo; })) l.Add(m.Nombre); if (rv.Airbag != null && rv.Airbag.Errores.Exists(delegate(ErrorModulo e) { return e.Codigo == j.Codigo; })) l.Add("Airbag");
            return l.Count == 0 ? "" : "Está en: " + (l.Count < 4 ? string.Join(", ", l.ToArray()) : l[0] + ", " + l[1] + " y " + (l.Count - 2) + " más") + ". ";
        }
        static string DeLugar(CodigoJunto j)
        {
            if (j.Info != null && (j.Codigo[0] == 'B' || j.Codigo[0] == 'C') && Luces.IsMatch(j.Info.Titulo)) return "luces";
            // Si el código no está en ninguna lista, su título es general («carrocería (airbag, cierre, luces...)»): que diga airbag no quiere decir que sea del airbag
            if (j.Info != null && j.Info.Conocido && j.Info.Titulo.IndexOf("airbag", StringComparison.OrdinalIgnoreCase) >= 0) return "airbag";
            string d = j.Donde.Count > 0 ? j.Donde[0].ToLowerInvariant() : "motor";
            if (d.StartsWith("motor", StringComparison.Ordinal) || d.StartsWith("caja", StringComparison.Ordinal)) { string z = Resumen.ZonaDeCodigo(j.Codigo); if (z == "airbag") z = "carroceria"; return z == "motor" && d.StartsWith("caja", StringComparison.Ordinal) ? "caja" : z; }
            return d.IndexOf("abs", StringComparison.Ordinal) >= 0 || d.StartsWith("freno", StringComparison.Ordinal) ? "frenos" : d.StartsWith("direcc", StringComparison.Ordinal) ? "direccion" : d.StartsWith("tablero", StringComparison.Ordinal) ? "tablero" : d.StartsWith("airbag", StringComparison.Ordinal) ? "airbag" : d.StartsWith("carrocer", StringComparison.Ordinal) ? "carroceria" : LasDemas.Tarjeta(d);
        }
        // «Sensor», «Bomba», «Válvula»: solos no dicen de qué
        static readonly string[] Sueltas = { "Sensor", "Bomba", "Válvula", "Filtro", "Enfriador", "Catalizador", "Múltiple", "Sensor de presión", "Control de presión" };
        public static string NombreDe(PiezaVista p)
        {
            string d = p.Donde; if (d.Length == 0 || d.IndexOf(',') >= 0) return p.Id == "motor" ? "Motor" : p.Titulo;
            if (d.StartsWith("Cilindro", StringComparison.Ordinal)) return "Motor, " + d.ToLowerInvariant();
            return ConPieza(p, d);
        }
        static string ConPieza(PiezaVista p, string d)
        {
            if (Array.IndexOf(Sueltas, d) >= 0 && p.Id != "escape") return p.Titulo + ", " + d.ToLowerInvariant();
            return d.Split(new[] { " (antes", " (despu" }, StringSplitOptions.None)[0];
        }
        // Con varios códigos en la misma pieza, el nombre de la parte de la que habla cada uno
        static string DeParte(PiezaVista p, string codigo, string familia)
        {
            var q = Piezas.DeCodigo(codigo, familia); if (q == null) return p.Titulo; if (p.Id == "red" && q[1] == "computadora") { var i = CodigosDb.Buscar(codigo, familia); if (i.Conocido && i.Titulo.IndexOf(" con ", StringComparison.Ordinal) > 0) return Piezas.LaQueNoContesta(i.Titulo); } var m = Regex.Match(q[1], "^cil(\\d+)$"); if (p.Id == "motor") return m.Success ? "Motor, cilindro " + m.Groups[1].Value : "Motor";
            var x = p.Partes.Find(delegate(ParteVista y) { return y.Id == q[1]; }); return x == null || x.Nombre.Length == 0 ? p.Titulo : ConPieza(p, x.Nombre);
        }
        // Las primeras oraciones que entran; siempre enteras
        public static string Frases(string s, int hasta)
        {
            s = s.Trim(); if (s.Length <= hasta) return Punto(s); int k = -1;
            foreach (Match m in Regex.Matches(s, "[.!?](?= [A-ZÁÉÍÓÚÑ¿¡])")) { if (k > 0 && m.Index + 1 > hasta) break; k = m.Index + 1; }
            return k > 0 ? s.Substring(0, k) : Punto(s);
        }
        static string Punto(string s) { s = s.Trim(); return s.Length == 0 || ".!?".IndexOf(s[s.Length - 1]) >= 0 ? s : s + "."; }
        // «La computadora agrega mucho combustible (+34 %, banco 1)» -> sin el paréntesis: va en el texto
        static string Corto(string t) { int k = t.IndexOf(" (", StringComparison.Ordinal); return k > 0 && t.EndsWith(")", StringComparison.Ordinal) ? t.Substring(0, k) : t; }
    }
}

// MCKAY CARSCAN - Fuentes: de dónde sale cada código y cada dato, con qué se confirmó y qué tan seguro es
// Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE).
// Regla: un código o una dirección entra a la app solo si es de la norma, o si lo dicen dos fuentes que no se copian entre sí.
// Si alguna fuente resulta falsa, con el número de ficha (queda anotado en cada registro) se sabe todo lo que vino de ahí.

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace McKayCarScan
{
    public class Fuente { public string Id, Nombre, Enlace, Version, Fecha, Licencia, Que; }

    public class Ficha
    {
        public string Id = "";
        public string Titulo = "";
        public string Certeza = "";                  // seguro / probable / dudoso / sindato
        public string Porque = "";
        public List<Fuente> Fuentes = new List<Fuente>();
        public string CertezaTexto { get { return Certezas.Texto(Certeza); } }
    }

    public static class Certezas
    {
        public static string Texto(string c) { return c == "seguro" ? "Seguro" : c == "probable" ? "Probable" : c == "dudoso" ? "Dudoso" : "Sin dato"; }
        static int Peso(string c) { return c == "seguro" ? 3 : c == "probable" ? 2 : c == "dudoso" ? 1 : 0; }
        public static string Menor(string a, string b) { return Peso(a) <= Peso(b) ? a : b; }
    }

    public static class Fichas
    {
        static readonly Dictionary<string, Fuente> fuentes = new Dictionary<string, Fuente>();
        static readonly Dictionary<string, int> origen = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        public static int CantidadFuentes { get { return fuentes.Count; } }
        public static int CantidadCodigos { get { return origen.Count; } }
        public static IEnumerable<Fuente> Todas { get { return fuentes.Values; } }

        public static void Cargar(string carpeta)
        {
            fuentes.Clear(); origen.Clear();
            string f = Path.Combine(carpeta, "fuentes.tsv");
            if (File.Exists(f))
                foreach (var l in File.ReadAllLines(f, Encoding.UTF8))
                {
                    var p = l.Split('\t');
                    if (p.Length < 7 || l.StartsWith("#", StringComparison.Ordinal)) continue;
                    fuentes[p[0]] = new Fuente { Id = p[0], Nombre = p[1], Enlace = p[2], Version = p[3], Fecha = p[4], Licencia = p[5], Que = p[6] };
                }
            f = Path.Combine(carpeta, "codigos-origen.tsv");
            if (File.Exists(f))
                foreach (var l in File.ReadAllLines(f, Encoding.UTF8))
                {
                    var p = l.Split('\t');
                    int n;
                    if (p.Length < 2 || l.StartsWith("#", StringComparison.Ordinal) || !int.TryParse(p[0], out n)) continue;
                    foreach (var c in p[1].Split(' ')) origen[c] = n;
                }
        }

        static void Sumar(Ficha f, params string[] ids)
        {
            foreach (var id in ids) { Fuente x; if (id.Length > 0 && fuentes.TryGetValue(id, out x) && !f.Fuentes.Contains(x)) f.Fuentes.Add(x); }
        }

        // La ficha de lo que dice un código. familia: la marca del auto ("vw", "ford"...), para los códigos propios
        public static Ficha DeCodigo(string codigo, string familia)
        {
            var i = CodigosDb.Buscar(codigo, familia);
            var f = new Ficha { Titulo = codigo + (i.Conocido ? " · " + i.Titulo : "") };
            if (i.Boletines.Length > 0)
            {
                f.Id = "marca:" + i.Familia + ":" + codigo; f.Certeza = "probable";
                bool gm = i.Boletines.IndexOf("GM-", StringComparison.Ordinal) >= 0, lista = i.Confirmado == "marca+lista";
                f.Porque = (lista ? "Lo dice un documento de la propia marca y, aparte, otra lista que dice lo mismo" : "Lo dicen dos documentos distintos de la propia marca") + " (" + i.Boletines.Replace(" ", ", ") + "). Son de autos vendidos en Estados Unidos, por eso no llega a «seguro».";
                Sumar(f, "caruspex", gm ? "gmobd" : "", i.Boletines.Replace("GM-", "").Length == i.Boletines.Length || i.Boletines.IndexOf(' ') > 0 ? "nhtsa" : "", lista ? "dtc-database" : "");
                return f;
            }
            if (i.Conocido && CodigosPsa.EsDe(i.Familia))
            {
                bool deEsa = i.Confirmado == "computadora"; f.Id = "marca:" + i.Familia + ":" + codigo; f.Certeza = deEsa ? "probable" : "dudoso";
                f.Porque = deEsa ? "Lo dice la lista de esa misma computadora, que la app reconoce por su número de pieza. Es una sola fuente, por eso no llega a «seguro»." : "No se pudo saber qué computadora es la de este auto. Dos listas o más de Peugeot y Citroën tienen este código, y todas dicen lo mismo.";
                Sumar(f, "psa-re"); return f;
            }
            if (!i.Conocido)
            {
                f.Id = "desconocido:" + codigo; f.Certeza = "sindato";
                f.Porque = CodigosPsa.Depende(codigo, i.Familia) ? "En Peugeot y Citroën este número quiere decir otra cosa según la computadora, y no se pudo saber cuál es la de este auto: preferimos no inventar." : CodigosDb.PropioDelIdioma(codigo, i.Familia) ? "La computadora lo dijo en el idioma de la marca, y ahí el mismo número puede ser otra cosa que en la norma. No encontramos dos documentos de la marca que lo expliquen: preferimos no inventar." : "No está en la norma y no encontramos dos fuentes que digan lo mismo. Preferimos no inventar: el código lo dio el auto, pero no sabemos qué quiere decir.";
                return f;
            }
            if (i.Familia == "fiat50")
            {
                bool palio = i.Confirmado == "palio", patente = codigo == "B1015";
                f.Id = "marca:fiat50:" + codigo; f.Certeza = patente ? "probable" : "dudoso";
                f.Porque = patente ? "No está en ninguna lista que hayamos encontrado: lo dio un Fiat Palio 2017, y tenía quemada una lamparita de la patente." : "Es el significado que tiene en la carrocería del Ducato, que contesta en la misma dirección y de la misma forma." + (palio ? " Lo dio un Fiat Palio 2017 leído con la app, pero falta comprobar qué lo causó." : " Falta verlo en un auto de estos.");
                Sumar(f, patente ? "" : "psa-re", palio ? "lecturas" : ""); return f;
            }
            if (i.Familia == CodigosFord.Familia)
            {
                f.Id = "marca:" + i.Familia + ":" + codigo; f.Certeza = "probable";
                f.Porque = "Así la nombra el manual de taller de Ford de " + i.Confirmado.Split('+')[0] + (i.Confirmado.IndexOf("informe", StringComparison.Ordinal) >= 0 ? ", y los informes de otras dos Ranger leídas con escáner" : "") + ". Vale para los Ford de 2011 en adelante: en los de antes, el mismo número puede ser otra cosa.";
                Sumar(f, "ford-taller", i.Confirmado.IndexOf("informe", StringComparison.Ordinal) >= 0 ? "dekra-ranger" : ""); return f;
            }
            int n; origen.TryGetValue(codigo, out n);
            f.Id = "codigo:" + codigo;
            f.Certeza = n == 3 ? "seguro" : n == 2 ? "probable" : "dudoso";
            f.Porque = n == 3 ? "Es un código de la norma, igual en todas las marcas, y lo confirmaron otras fuentes." : n == 2 ? "Es un código de la norma, igual en todas las marcas. Otra lista dice lo mismo." : "Lo encontramos en una sola lista. Confirmalo con el manual del auto.";
            if (i.Causas.Count > 0) f.Porque += " Eso vale para lo que significa. Lo que puede ser y lo que se puede notar lo escribimos nosotros, en general y para cualquier auto: es una guía para preguntar.";
            Sumar(f, "obdex", "norma", n >= 2 ? "dtc-database" : "", n == 3 ? "caruspex" : "");
            return f;
        }

        // La ficha de una computadora, de un dato de km o de algo de la norma
        public static Ficha De(string id)
        {
            if (id == null) id = "";
            var p = id.Split(':');
            var f = new Ficha { Id = id };
            if (p[0] == "codigo" && p.Length > 1) return DeCodigo(p[1], "");
            if (p[0] == "marca" && p.Length > 2) return DeCodigo(p[2], p[1]);
            if (p[0] == "desconocido" && p.Length > 1) return DeCodigo(p[1], "");
            if (p[0] == "computadora")
            {
                var d = ModulosDb.DireccionPorId(id);
                if (d == null) return f;
                f.Titulo = ModulosDb.Nombre(d.Tipo) + ": dónde contesta (" + d.Pide + ")"; f.Certeza = d.Certeza;
                f.Porque = d.Autos >= 3 ? "Contestó ahí en " + d.Autos + " modelos y años de autos reales de la marca." : d.Autos > 0 ? "Contestó ahí en muy pocos autos reales grabados." : "Lo dicen otros programas, pero no encontramos ningún auto real grabado.";
                if (d.Chasis.Length > 0) f.Porque = "Este modelo tiene las computadoras en otros números que los demás de la marca, y la app lo reconoce por el chasis. Contestó ahí en un solo auto de verdad: tomalo como a probar.";
                if (d.Idioma.Length > 0) { var i = IdiomasDb.Uno(d.Familia, d.Idioma); f.Porque = "Idioma nuevo (" + (i == null ? d.Familia : i.Nombre) + "): está publicado y otros lo probaron en autos de verdad. Esta app todavía no leyó ninguno así: tomalo como a probar."; }
                Sumar(f, d.Fuentes.Split(' ')); if (d.Idioma.Length > 0) { if (d.Idioma == "gmlan") Sumar(f, "gmw3110", "gocan", "caruspex"); return f; } Sumar(f, "uds");
                return f;
            }
            if (p[0] == "km")
            {
                var d = ModulosDb.KmPorId(id);
                if (d == null) return f;
                f.Titulo = "Km guardados en " + ModulosDb.Nombre(d.Lugar).ToLowerInvariant() + " (" + d.Pedido + ")"; f.Certeza = d.Certeza;
                f.Porque = (d.Autos > 0 ? "Lo contestaron así " + d.Autos + " modelos y años de autos reales de la marca." : d.Confirmados.Length > 0 ? "Lo contestó así algún auto real de la marca (" + d.Confirmados.Replace(":", " ").Replace(";", ", ") + "), pero falta verlo en más." : "Sale de una base de datos: todavía no vimos a ningún auto contestarlo.") + (d.Nota.Length > 0 ? " " + d.Nota + "." : "");
                Sumar(f, d.Fuentes.Split(' ')); Sumar(f, "uds");
                return f;
            }
            if (p[0] == "red")
            {
                // Lo que el auto manda solo, sin que se le pregunte
                if (id == "red:psa:552")
                {
                    f.Titulo = "El reloj del auto (mensaje 552 de la red)"; f.Certeza = "dudoso";
                    f.Porque = "La carrocería de los Peugeot y Citroën manda por la red cuánto tiempo pasó desde que su reloj arrancó de cero. Se vio en un Peugeot 208 de 2016: seguía contando con el auto dormido. Que arranque de cero al quedarse sin corriente falta comprobarlo, con un auto donde se sepa el día.";
                    Sumar(f, "lecturas"); return f;
                }
                var s = MensajesDb.PorFicha(id);
                if (s == null) return f;
                f.Titulo = s.Nombre + " (mensaje " + s.Id + " de la red del auto)"; f.Certeza = s.Certeza;
                f.Porque = "No se le preguntó a nadie: es un mensaje que las computadoras se mandan entre ellas y la app escuchó. " + (s.Visto.Length > 0 ? "Se vio así en: " + s.Visto + "." : "Sale de una base de datos: todavía no lo vimos en un auto.");
                Sumar(f, s.Fuentes.Split(' '));
                return f;
            }
            if (p[0] == "cambioskm")
            {
                f.Titulo = "Veces que le cambiaron los km al tablero (220208)"; f.Certeza = "dudoso";
                f.Porque = "Lo dice la base de computadoras de Renault para Logan, Sandero, Duster, Kangoo, Kwid y Captur. Todavía no lo vimos en un auto. Que no sea cero no prueba una trampa: también cuenta si cambiaron el tablero.";
                Sumar(f, "ecudocs", "uds");
                return f;
            }
            if (p[0] == "llegada")
            {
                bool frio = p.Length > 1 && p[1] == "frio"; f.Certeza = frio ? "probable" : "dudoso"; f.Titulo = frio ? "El agua y el aire antes de arrancar (0105, 010F y 0146)" : "La temperatura de afuera (0146)";
                f.Porque = frio ? "Son datos de la norma. California toma como arranque en frío el agua hasta 15 °C por encima del aire; la app avisa recién pasado eso y con más de 40 °C. Debajo del capó el aire también se calienta: por eso, si no llega, no dice que estuviera frío." : "Es un dato de la norma. -40 °C es lo que da cuando no le llega nada del sensor: puede estar desconectado, o el auto no tenerlo.";
                if (frio) Sumar(f, "carb-frio"); Sumar(f, "norma"); return f;
            }
            if (p[0] == "demarca" && p.Length > 2 && p[2] == "gm")
            {
                f.Certeza = "probable"; f.Titulo = "Cuánto le queda al aceite (22 4DC0 del motor)";
                f.Porque = "En un Onix 2022 dio 85 %, igual que el tablero, y lo contestaron otros 31 Chevrolet y GMC nuevos de diez modelos. Es la cuenta del propio auto desde que alguien la reinició: no prueba que hayan cambiado el aceite.";
                Sumar(f, "obd2-scanner", "obdb", "uds"); return f;
            }
            if (p[0] == "demarca")
            {
                bool ac = p.Length > 1 && p[1] == "aceite"; f.Certeza = ac ? "probable" : "dudoso"; f.Titulo = ac ? "Cuánto le queda al aceite (22 054B del motor)" : "Km desde que se desconectó la batería (22 106C del motor)";
                f.Porque = ac ? "Lo contestaron autos reales de doce modelos de Ford, y dueños de Escape y Focus usan el mismo número. Es la cuenta del propio auto desde que alguien la reinició: no prueba que hayan cambiado el aceite." : "Que el motor lleva esta cuenta lo dice un manual de taller de Toyota. Con qué número se pide sale de una sola base de autos reales, y falta verlo en un auto acá.";
                if (ac) Sumar(f, "obdb", "fordescape"); else Sumar(f, "toyotadatos", "obdb"); Sumar(f, "uds"); return f;
            }
            if (p[0] == "service")
            {
                f.Titulo = "Lo que falta para el service (2139 del tablero)"; f.Certeza = "dudoso";
                f.Porque = "Se vio en un solo auto, un Fiat Palio de 2017: entre dos copias anduvo 29 km y esta cuenta bajó 29. Falta compararla con lo que muestra el tablero al poner el contacto.";
                return f;
            }
            if (p[0] == "kmfalla")
            {
                bool vw = p.Length > 1 && p[1] == "vw"; if (p.Length > 1 && p[1] == "ford")
                {
                    f.Titulo = "Km con los que quedó guardada una falla (19 04)"; f.Certeza = "probable";
                    f.Porque = "Los Ford guardan, junto con cada falla, los km y el reloj del auto. Son el mismo dato que se les pide suelto, y el programa FORScan también los muestra. Se comprobó en una Ranger 2013: once fallas de cuatro computadoras, todas en orden y ninguna con más km que el tablero. La fecha es una cuenta con ese reloj: puede errar, sobre todo si le desconectaron la batería. Son los km de cuando quedó guardada, no los de la última vez.";
                    Sumar(f, "lecturas", "ford-foro", "uds"); return f;
                }
                f.Titulo = "Km con los que quedó guardada una falla (19 06)"; f.Certeza = vw ? "probable" : "dudoso";
                f.Porque = (vw ? "Las computadoras de Volkswagen, Audi, Seat y Skoda anotan los km y la fecha junto con cada falla. Lo dicen dos programas abiertos, y uno trae dos respuestas de una Touran de 2011 que tienen sentido. " : "La base de computadoras de Renault dice que anotan los km junto con cada falla. Todavía no lo vimos en un auto. ") + "La fecha sale del reloj del auto, que puede estar mal. Si la computadora vino de otro auto, puede traer fallas de ese otro.";
                if (vw) Sumar(f, "ediabaslib", "odis", "uds"); else Sumar(f, "ecudocs", "uds");
                return f;
            }
            if (p[0] == "norma09")
            {
                f.Titulo = p.Length > 1 ? p[1] : "Dato de la norma"; f.Certeza = "dudoso";
                f.Porque = "En Europa es obligatorio desde 2021 que el motor cuente los km de toda su vida. La ley no dice cómo escribir el número, y cómo leerlo se comprobó en un solo auto: por eso la app no lo usa para confirmar los km, solo para avisar si marca de más.";
                Sumar(f, "caruspex"); return f;
            }
            if (p[0] == "norma")
            {
                f.Titulo = p.Length > 1 ? p[1] : "Dato de la norma"; f.Certeza = "seguro";
                f.Porque = "Es un dato de la norma: todos los autos con OBD-II que lo informan lo dan de la misma forma.";
                Sumar(f, "norma");
                return f;
            }
            if (p[0] == "arranque")
            {
                bool bat = p.Length > 1 && p[1] == "bateria";
                f.Titulo = bat ? "Batería al arrancar" : "Arranques del motor (09 08)"; f.Certeza = "probable";
                f.Porque = bat ? "La tensión la mide el adaptador, que puede errar unas décimas. El mínimo de 9,6 V mientras gira el burro es de una hoja técnica de Bosch. Con frío baja un poco: 9,4 V a 10 °C."
                    : "El dato es de la norma y lo da la computadora del motor. La ley de California obliga a no borrarlo al borrar las fallas; vuelve a cero si reprograman la computadora y, en autos de antes de 2019, puede perderse al desconectar la batería. Acá nadie lo exige: muchos autos no lo informan. Los km por arranque son una cuenta: no se sabe cuánto es lo normal, por eso la app no opina.";
                Sumar(f, bat ? "bosch" : "norma", bat ? "" : "carb");
                return f;
            }
            if (p[0] == "regla" && p.Length > 1 && p[1] == "bateria")
            {
                f.Titulo = "Con qué se compara la tensión"; f.Certeza = "probable";
                f.Porque = "VARTA pide cargar una batería que en reposo tiene menos de 12,4 V. Hella da de 13,7 a 15 V para el alternador, a 2.000 vueltas y con las luces prendidas. Son valores generales, no de este auto: por eso, si se sale, la app avisa en amarillo y no dice que esté mal.";
                Sumar(f, "varta", "hella"); return f;
            }
            if (p[0] == "regla" && p.Length > 1 && p[1] == "mezcla")
            {
                f.Titulo = "Con qué se compara la mezcla"; f.Certeza = "probable";
                f.Porque = "Lo que corrige es un dato de la norma. El rango de -10 a +10 % lo da General Motors en un boletín para sus motores. De las demás marcas no encontramos el número: si el auto no lo marcó como falla, es para preguntar.";
                Sumar(f, "norma", "gm-mezcla"); return f;
            }
            if (p[0] == "regla" && p.Length > 1 && p[1] == "borrado")
            {
                f.Titulo = "Cómo se sabe si las borraron hace poco"; f.Certeza = "probable";
                f.Porque = "Los contadores los da el motor. Los límites son los de las inspecciones de Estados Unidos: 15 calentadas y 200 millas (322 km) desde el borrado, o 400 minutos de motor, y no más de una prueba sin terminar. Allá los usan para saber si el auto ya tuvo tiempo de revisarse. No prueban que alguien quiso esconder algo.";
                Sumar(f, "norma", "california", "epa"); return f;
            }
            f.Titulo = "Regla de la app"; f.Certeza = "probable";
            f.Porque = "Es una cuenta o una comparación que hace la app con lo que dio el auto, no un dato que haya dado el auto.";
            return f;
        }
    }
}

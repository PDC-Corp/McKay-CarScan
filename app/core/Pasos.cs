// MCKAY CARSCAN - Las cosas que se le pueden pedir a la persona en «Aprender con Claude», cada una con su dibujo
// Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE).

using System;
using System.Collections.Generic;
using System.Globalization;

namespace McKayCarScan
{
    public class PasoAuto
    {
        public string Id, Nombre, Hacer, Soltar = "", Palabras = "";     // Palabras: para reconocerlo en un texto escrito a mano (separadas con «|», y «+» si tienen que estar las dos)
        public string[] Datos = new string[0];                            // cómo se llama en el diccionario de mensajes
        static PasoAuto P(string id, string nombre, string hacer, string soltar, string palabras, params string[] datos) { return new PasoAuto { Id = id, Nombre = nombre, Hacer = hacer, Soltar = soltar, Palabras = palabras, Datos = datos }; }

        // El orden importa: al leer un texto gana el primero que coincide
        public static readonly PasoAuto[] Lista =
        {
            P("apagar", "Apagar el motor y dejar el contacto", "Apagá el motor y dejá el contacto puesto: girá la llave para atrás hasta que se apague y volvé a girarla hasta contacto, sin arrancar.", "", "apaga+motor"),
            P("marcha", "Poner el motor en marcha", "En punto muerto, con freno de mano y al aire libre: arrancá el motor y dejalo regulando.", "", "arranca+motor|pone+en marcha|motor en marcha"),
            P("vueltas", "Acelerar a 2.500 vueltas", "En punto muerto y con freno de mano: acelerá suave hasta unas 2.500 vueltas y mantenelo ahí.", "Soltá el acelerador.", "2.500|2500|acelera+vueltas", "engine_speed", "rpm"),
            P("freno-de-mano", "El freno de mano", "Pisá el freno y cambiá el freno de mano: si está puesto, sacalo; si no, ponelo.", "Volvé a dejar el freno de mano como estaba.", "freno de mano", "parking_brake_switch"),
            P("balizas", "Las balizas", "Prendé las balizas.", "Apagá las balizas.", "baliza", "left_indicator_request", "right_indicator_request"),
            P("giro-izquierdo", "El giro izquierdo", "Poné el giro izquierdo.", "Sacá el giro.", "giro izq|giro a la izq|guino izq", "left_indicator_request"),
            P("giro-derecho", "El giro derecho", "Poné el giro derecho.", "Sacá el giro.", "giro der|giro a la der|guino der", "right_indicator_request"),
            P("altas", "Las luces altas", "Prendé las luces altas.", "Apagá las altas.", "luces altas|las altas", "high_beam_state"),
            P("bajas", "Las luces bajas", "Prendé las luces bajas.", "Apagá las luces.", "luces bajas|las bajas", "low_beam_state"),
            P("posicion", "Las luces de posición", "Prendé las luces de posición.", "Apagá las luces.", "posicion", "luces_posicion"),
            P("puerta-acompanante", "La puerta del acompañante", "Abrí la puerta del acompañante y dejala abierta.", "Cerrá la puerta.", "puerta del acompanante", "passenger_door"),
            P("puerta-atras", "Una puerta de atrás", "Abrí la puerta de atrás del lado del conductor y dejala abierta.", "Cerrá la puerta.", "puerta de atras|puerta trasera", "rear_left_door"),
            P("puerta", "La puerta del conductor", "Abrí la puerta del conductor y dejala abierta.", "Cerrá la puerta.", "abri+puerta", "driver_door"),
            P("baul", "El baúl", "Abrí el baúl.", "Cerrá el baúl.", "baul", "trunk_state"),
            P("capot", "El capot", "Abrí el capot.", "Cerrá el capot.", "capot"),
            P("cinturon", "El cinturón del conductor", "Abrochate el cinturón.", "Desabrochá el cinturón.", "cinturon", "belt_buckle_driver"),
            P("embrague", "El pedal de embrague", "Pisá el embrague a fondo y mantenelo pisado.", "Soltá el embrague.", "embrague", "cmm_clutch_pedal_switch"),
            P("freno", "El pedal de freno", "Pisá el pedal de freno y mantenelo pisado.", "Soltá el freno.", "pisa+freno|pedal de freno", "brake_pedal_switch"),
            P("reversa", "La marcha atrás", "Con el motor apagado, pisá el embrague y poné la marcha atrás.", "Volvé a punto muerto.", "marcha atras|reversa", "reverse_gear_manual_gearbox"),
            P("volante", "El volante", "Girá el volante media vuelta a la izquierda y dejalo ahí.", "Volvé a poner el volante derecho.", "volante", "steering_wheel_angle"),
            P("aire", "El aire acondicionado", "Prendé el aire acondicionado.", "Apagá el aire.", "aire acondicionado"),
            P("contacto", "Poner el contacto", "Girá la llave hasta contacto, sin arrancar: se prenden las luces del tablero.", "", "contacto"),
            P("tablero", "Mirar el tablero", "Mirá el tablero.", "", "tablero|velocimetro"),
            P("esperar", "Esperar", "No toques nada.", "", "no toques|espera"),
            P("otra", "Otra cosa", "Hacé lo que quieras probar y dejalo así.", "Volvé a dejarlo como estaba.", "")
        };
        public static PasoAuto Por(string id) { foreach (var p in Lista) if (p.Id == id) return p; return null; }
        // De los que la app se da cuenta sola, mirando el motor
        public bool Solo { get { return Id == "contacto" || Id == "apagar" || Id == "marcha"; } }

        public static string Llano(string s) { var sb = new System.Text.StringBuilder(); foreach (char c in (s ?? "").ToLowerInvariant().Normalize(System.Text.NormalizationForm.FormD)) if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) sb.Append(c); return sb.ToString(); }
        // Qué dibujo le corresponde a un texto escrito a mano. null: ninguno
        public static PasoAuto DeTexto(string texto)
        {
            string t = Llano(texto);
            foreach (var p in Lista) if (p.Palabras.Length > 0) foreach (var x in p.Palabras.Split('|')) if (Array.TrueForAll(x.Split('+'), delegate(string y) { return t.IndexOf(y, StringComparison.Ordinal) >= 0; })) return p;
            return null;
        }
    }

    // Lo que se dicen Claude y la persona adentro de la app
    public class MensajePuente
    {
        public bool Suelto, Entregado, Leido;      // Suelto: lo escribió por su cuenta · Entregado: ya salió en una respuesta · Leido: después de eso, Claude mandó algo o dijo que lo leyó
        public string Quien { get; set; }       // Claude · Vos · App
        public string Texto { get; set; }
        public DateTime Hora;
        public int N;                           // en qué orden vino
        public bool Dicho;                      // lo que dijo Claude por su cuenta: se puede marcar si sirvió
        public volatile int Voto;               // 1 sirvió · -1 no era eso
        public string Cuando { get { return Hora.ToString("HH:mm", CultureInfo.InvariantCulture); } }
    }
}

// MCKAY CARSCAN - Kilómetros: comparar los km que guarda cada computadora y decir si coinciden
// Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE).
// Nunca dice "km confirmados": que todo coincida no prueba que nadie los haya tocado (hay equipos que cambian todas las computadoras).

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace McKayCarScan
{
    public class KmLeido
    {
        public string Lugar = "", Ecu = "", Ficha = "", Certeza = "probable";
        public string Nombre { get { return Lugar == "falla" && De.Length > 0 ? ModulosDb.Nombre(De).Replace(" (ABS)", "") + " (falla guardada)" : ModulosDb.Nombre(Lugar); } }
        public string De = "";               // «falla»: qué computadora la guardó
        public DateTime? Fecha;              // «falla»: qué día
        // No dice cuántos km tiene el auto, sino cuántos tenía en un momento: el tablero tiene que marcar eso o más
        public bool EsDeAntes { get { return Lugar == "ultimouso" || Lugar == "ultimoservice" || Lugar == "falla" || Lugar == "devida"; } }
        public string Computadora { get { return Lugar == "ultimouso" ? "frenos" : Lugar == "ultimoservice" ? "tablero" : Lugar == "devida" ? "motor" : Lugar == "falla" ? De : Lugar; } }
        public double Km = double.NaN;
        public double Original = double.NaN; public bool MillasDelAuto;      // como se leyó: se vuelve a esto cada vez que se compara
        public double Dijo = double.NaN;     // el número tal como lo dio, si hubo que descartarlo o convertirlo
        public bool Millas;                  // vino en millas y se pasó a km
        public bool Dudoso;                  // cada vez que se le preguntó dijo otra cosa
        public bool Descartado;
        public string Nota = "";
        public string Contra = "";           // cómo quedó: igual / mas / menos / "" (no se comparó)
    }

    // Cuántas veces le cambiaron los km al tablero. Lo cuentan algunos Renault (ecudocs.com, base de computadoras de la marca)
    public class CambiosDeKm
    {
        public int ConAparato = -1, OtraComputadora = -1;      // -1: no lo dijo
        public double Antes = double.NaN;                      // lo que decía el tablero antes del último cambio
        // Solo en estos: en los demás Renault el mismo pedido contesta otra cosa
        public static readonly string[] Modelos = { "Logan", "Sandero", "Sandero Stepway", "Stepway", "Duster", "Duster Oroch", "Oroch", "Kangoo", "Kwid", "Captur", "Dokker" };

        public Hallazgo Decir()
        {
            var ci = new CultureInfo("es-AR");
            if (ConAparato < 0) return null;
            if (ConAparato == 0) return new Hallazgo { Nivel = "info", Titulo = "El tablero dice que nunca le cambiaron los km", Detalle = "Este Renault lleva la cuenta de las veces que se los cambian con un aparato, y está en cero. Es buena señal, pero falta confirmarlo con otros autos.", Certeza = "dudoso", Porque = "Lo contesta el tablero, pero todavía no lo comparamos con un auto del que se sepa la historia.", Ficha = "cambioskm" };
            return new Hallazgo { Nivel = "atencion", Titulo = "Al tablero le cambiaron los km " + (ConAparato == 1 ? "una vez" : ConAparato + " veces"), Detalle = "Lo cuenta el propio tablero: fue con un aparato de diagnóstico." + (double.IsNaN(Antes) ? "" : " Antes del último cambio decía " + Antes.ToString("N0", ci) + " km.") + " Puede ser porque pusieron otro tablero o porque bajaron los km: pedí que te lo expliquen. Falta confirmarlo con otros autos.", Certeza = "dudoso", Porque = "Lo contesta el tablero, pero todavía no lo comparamos con un auto del que se sepa la historia.", Ficha = "cambioskm" };
        }
    }

    public class JuicioKm
    {
        // coincide · parecidos (hasta 3 % de diferencia: ni acusa ni confirma) · nocoincide (sospechoso) · revisar · nosesabe
        public string Resultado = "nosesabe";
        public string Nivel = "info";
        public string Titulo = "", Detalle = "", Certeza = "sindato", Porque = "";
        public double Referencia = double.NaN;      // contra qué se comparó
        public string DelTablero = "";              // "anotado", "leido" o "" (lo que se sabe salió de otra computadora)
        public double Diferencia = double.NaN;      // con la que más se aleja, cuando coinciden o se parecen
        public double Otro = double.NaN;            // lo que tiene guardado la que no coincide
        public bool EnMillas;                       // lo anotado parece estar en millas
        public string DeDonde = "";                 // "el tablero que anotaste", "el tablero"
        // Abajo del número, en el cuadro de los km
        public string Linea
        {
            get
            {
                var ci = new CultureInfo("es-AR"); string dif = Diferencia >= 1 ? Diferencia.ToString("N0", ci) + " km de diferencia" : "";
                return Resultado == "coincide" ? "Coinciden" + (dif.Length > 0 && Diferencia <= Kilometros.Justo ? ", " + dif : "") : Resultado == "parecidos" ? dif : Resultado == "nocoincide" && !double.IsNaN(Otro) ? "No coinciden: hay " + Otro.ToString("N0", ci) : Corto;
            }
        }
        public List<string> Avisos = new List<string>();     // otras cosas que llaman la atención
        public string Corto { get { return Resultado == "coincide" ? "Coinciden" : Resultado == "nocoincide" ? "No coinciden" : Resultado == "parecidos" ? "Parecidos" : Resultado == "revisar" ? "Para revisar" : "No se puede saber"; } }
    }

    public static class Kilometros
    {
        const double Milla = 1.609344;
        // Desde cuánto se sospecha: cada computadora cuenta por su lado, y para no acusar a nadie de más se deja aire
        public static double Margen(double km) { return Math.Max(500, km * 0.03); }
        // Hasta acá es el mismo número: la que guarda con menos detalle lo hace de a 26 km. Con más diferencia no se dice que coinciden
        public const double Justo = 100;
        static CultureInfo ci = new CultureInfo("es-AR");
        static string N(double k) { return k.ToString("N0", ci) + " km"; }

        // "87420", "87.420", "87.420 km", "87 mil", "87,4 mil". Cualquier otra cosa no se adivina: NaN
        public static double Anotados(string s)
        {
            string x = System.Text.RegularExpressions.Regex.Replace((s ?? "").Trim().ToLowerInvariant(), @"\s*(kms?|kil[oó]metros)\.?$", "");
            double n = double.NaN;
            var mil = System.Text.RegularExpressions.Regex.Match(x, @"^([0-9]{1,3})(?:[.,]([0-9]))? ?mil$");
            if (mil.Success) n = int.Parse(mil.Groups[1].Value, CultureInfo.InvariantCulture) * 1000 + (mil.Groups[2].Length > 0 ? (mil.Groups[2].Value[0] - '0') * 100 : 0);
            else if (System.Text.RegularExpressions.Regex.IsMatch(x, @"^([0-9]{1,9}|[0-9]{1,3}([., ][0-9]{3})+)$")) n = double.Parse(System.Text.RegularExpressions.Regex.Replace(x, "[^0-9]", ""), CultureInfo.InvariantCulture);
            return n <= 2000000 ? n : double.NaN;
        }

        // De quién es el número de km que se muestra. Siempre con las mismas palabras, en toda la app: que un número anotado no parezca leído
        public const string Leidos = "leídos del auto", Anotado = "anotados por vos", AnotadoIgual = "anotados por vos, y el auto dice lo mismo", AnotadoOtro = "anotados por vos: el auto dice otra cosa";
        public static string DeQuien(bool anotado, string resultado) { return !anotado ? Leidos : resultado == "coincide" ? AnotadoIgual : resultado == "nocoincide" ? AnotadoOtro : Anotado; }
        public static string DeQuien(Revision rv) { return double.IsNaN(rv.Km.Referencia) ? "" : DeQuien(rv.Km.DelTablero == "anotado", rv.Km.Resultado); }
        internal static string Mayus1(string s) { return s.Length == 0 ? s : char.ToUpper(s[0]) + s.Substring(1); }
        static bool Copian(string familia) { return familia == "ford" || familia == "mazda" || familia == "volvo" || familia == "landrover"; }
        static bool DelTablero(KmLeido k) { return k.Lugar == "tablero" || k.Lugar == "red"; }
        static string DiceElTablero(KmLeido t) { return t.Lugar == "red" ? "por la red del auto pasan " : "la computadora del tablero dice "; }
        static int Orden(string contra) { return contra == "mas" ? 2 : contra == "menos" ? 1 : 0; }
        static bool Igual(double a, double b) { return Math.Abs(a - b) <= Margen(Math.Max(a, b)); }
        // Un número es el otro pasado de millas a km (con medio por ciento de diferencia)
        static bool EsMilla(double millas, double km) { return km > 3000 && Math.Abs(millas * Milla / km - 1) < 0.005; }

        public static void Juzgar(Revision rv)
        {
            var j = rv.Km = new JuicioKm();
            double anotado = Anotados(rv.KmTablero);
            var lecturas = new List<KmLeido>();
            foreach (var k in rv.Kms)
            {
                if (double.IsNaN(k.Original)) { k.Original = k.Km; k.MillasDelAuto = k.Millas; }
                else if (k.Millas && !k.MillasDelAuto) { k.Km = k.Original; k.Millas = false; k.Nota = ""; }
            }
            foreach (var k in rv.Kms) { k.Contra = ""; if (!k.Descartado) lecturas.Add(k); }
            // Lo que el auto manda solo por la red es ese mismo número: sirve para comparar, pero no confirma nada
            var tablero = lecturas.Find(delegate(KmLeido k) { return k.Lugar == "tablero" && !k.Dudoso; }) ?? lecturas.Find(delegate(KmLeido k) { return k.Lugar == "red" && !k.Dudoso; });
            bool porRed = tablero != null && tablero.Lugar == "red";

            // 1. Contra qué se compara: lo que se ve en el tablero manda
            double r = !double.IsNaN(anotado) ? anotado : tablero != null ? tablero.Km : double.NaN;
            bool anotadoEnMillas = false;
            if (!double.IsNaN(anotado))
            {
                int enMillas = 0, enKm = 0;
                foreach (var k in lecturas) if (!k.EsDeAntes && !k.Dudoso) { if (Igual(k.Km, anotado)) enKm++; else if (EsMilla(anotado, k.Km)) enMillas++; }
                if (enMillas > 0 && enKm == 0) { anotadoEnMillas = true; r = anotado * Milla; }
            }
            j.Referencia = r; j.EnMillas = anotadoEnMillas;
            j.DelTablero = !double.IsNaN(anotado) ? "anotado" : tablero != null && !(porRed && tablero.Certeza == "dudoso") ? "leido" : "";
            j.DeDonde = !double.IsNaN(anotado) ? "los km del tablero que anotaste" : tablero == null ? "" : porRed ? "lo que manda el auto por su red" : "lo que dice el tablero";

            // 2. Lo que dijo cada lugar (de cada uno vale una sola lectura)
            var igual = new List<KmLeido>(); var mas = new List<KmLeido>(); var menos = new List<KmLeido>();
            var porLugar = new Dictionary<string, KmLeido>();
            foreach (var k in lecturas)
            {
                if (k.Dudoso || double.IsNaN(r)) continue;
                if (k == tablero && double.IsNaN(anotado)) { k.Contra = "igual"; continue; }      // es la referencia
                if (k.EsDeAntes) { if (k.Km > r + Margen(r)) { k.Contra = "mas"; mas.Add(k); } else k.Contra = "antes"; continue; }      // un km de hace tiempo no confirma los de hoy
                if (!Igual(k.Km, r) && EsMilla(k.Km, r) && !k.Millas) { k.Dijo = k.Km; k.Km *= Milla; k.Millas = true; k.Nota = "Estaba en millas"; }
                k.Contra = Igual(k.Km, r) ? (Math.Abs(k.Km - r) <= Justo ? "igual" : "casi") : k.Km > r ? "mas" : "menos";
                // Si el mismo lugar dio dos números, vale el que más llama la atención
                KmLeido otro;
                if (!porLugar.TryGetValue(k.Lugar, out otro) || Orden(k.Contra) > Orden(otro.Contra)) porLugar[k.Lugar] = k;
            }
            foreach (var k in lecturas) if (porLugar.ContainsKey(k.Lugar) && porLugar[k.Lugar] == k) (k.Contra == "igual" || k.Contra == "casi" ? igual : k.Contra == "mas" ? mas : menos).Add(k);

            // 3. Cuentas que no pueden dar: el motor contó más km desde el último borrado que los que tiene el auto
            string imposible = "";
            if (!double.IsNaN(r))
            {
                if (rv.KmDesdeBorrado > r + Margen(r) && rv.KmDesdeBorrado < 65535) imposible = "El motor dice que anduvo " + N(rv.KmDesdeBorrado) + " desde el último borrado de fallas: son más km que los que tiene el auto.";
                else if (rv.KmConLuz > r + Margen(r) && rv.KmConLuz < 65535) imposible = "El motor dice que anduvo " + N(rv.KmConLuz) + " con la luz de falla prendida: son más km que los que tiene el auto.";
            }

            if (double.IsNaN(r)) SinTablero(rv, j, lecturas);
            else if (mas.Count > 0 || imposible.Length > 0)
            {
                double max = 0; KmLeido peor = null;
                // La misma computadora no cuenta dos veces: vale su contador y, si no, lo que más km tenga
                mas.RemoveAll(delegate(KmLeido k) { return k.EsDeAntes && mas.Exists(delegate(KmLeido o) { return o != k && o.Computadora == k.Computadora && (!o.EsDeAntes || o.Km > k.Km || (o.Km == k.Km && o.Lugar == "ultimouso")); }); });
                foreach (var k in mas) if (k.Km > max) { max = k.Km; peor = k; }
                if (peor != null) j.Otro = max;
                bool otroAuto = mas.Count == 1 && imposible.Length == 0 && ChasisDeOtro(rv, peor.Computadora);
                // En Ford los frenos, la dirección y la carrocería pueden copiar el número del tablero: que coincidan no lo confirma. Mazda, Volvo y Land Rover los guardan con el mismo pedido que Ford
                bool confirma = igual.Exists(delegate(KmLeido k) { return !DelTablero(k) && (!Copian(rv.Familia) || k.Lugar == "motor" || k.Lugar == "caja"); });
                bool mucho = imposible.Length > 0 || mas.Count >= 2 || max - r > Math.Min(15000, Math.Max(r, 1) * 0.2) || !confirma;
                // Si el número del tablero no está confirmado, no alcanza para acusar: hay que anotar lo que se ve
                if (double.IsNaN(anotado) && tablero != null && tablero.Certeza == "dudoso") mucho = false;
                // Lo mismo si el que marca de más es un dato que todavía no se confirmó en esta marca
                if (imposible.Length == 0 && mas.TrueForAll(delegate(KmLeido k) { return k.Certeza == "dudoso"; })) mucho = false;
                string quien = peor == null ? "" : mas.Count == 1 ? (peor.Lugar == "falla" ? FallaCon(peor) : "La computadora " + Del(peor.Lugar) + " tiene guardados " + N(max)) : mas.Count + " computadoras tienen guardados más km (hasta " + N(max) + ")";
                string dif = peor == null ? imposible : quien + " y " + j.DeDonde + " " + (double.IsNaN(anotado) ? "es " : "son ") + N(r) + ": " + N(max - r) + " de diferencia." + (imposible.Length > 0 ? " " + imposible : "");
                if (otroAuto)
                {
                    Poner(j, "revisar", "atencion", "Una computadora es de otro auto y tiene otros km", dif + " Esa computadora tiene el chasis de otro auto: es lógico que marque otra cosa. Preguntá cuándo y por qué la cambiaron.", "probable", "El chasis de esa computadora no es el del auto.");
                }
                else if (mucho)
                    Poner(j, "nocoincide", "problema", "Los km no coinciden", dif + " Puede ser que hayan bajado los km del tablero, o que hayan puesto una computadora o un tablero de otro auto. Pedí que te lo expliquen antes de comprar.", mas.Count >= 2 || imposible.Length > 0 ? "probable" : Certeza(rv, mas, menos), mas.Count >= 2 ? "Lo dicen " + mas.Count + " computadoras distintas." : imposible.Length > 0 ? "Sale de una cuenta con datos que dio el auto." : "Lo dice una sola computadora, leída dos veces.");
                else
                    Poner(j, "revisar", "atencion", "Una computadora tiene más km", dif + (confirma ? " Las otras coinciden con el tablero." : " Anotá lo que marca el tablero para estar seguro.") + " Puede ser una pieza cambiada, o que hayan bajado los km: preguntalo.", "dudoso", "Lo dice una sola computadora y las otras no.");
            }
            else if (tablero != null && !double.IsNaN(anotado) && !anotadoEnMillas && !Igual(tablero.Km, anotado))
                Poner(j, "revisar", "atencion", "Lo que anotaste no es lo que dice el tablero", "Anotaste " + N(anotado) + ", pero " + DiceElTablero(tablero) + N(tablero.Km) + ". Fijate si lo escribiste bien. Si está bien, puede que hayan cambiado o tocado el tablero.", tablero.Certeza, tablero.Certeza == "dudoso" ? tablero.Nota + "." : porRed ? "Lo manda el auto solo, siempre igual." : "Lo dio la computadora del tablero, dos veces igual.");
            else if (anotadoEnMillas)
                Poner(j, "revisar", "atencion", "¿El tablero está en millas?", "Anotaste " + N(anotado).Replace(" km", "") + " y el auto tiene guardados " + N(r) + ". Da justo si el tablero marca millas. Si marca km, no coinciden: pueden haberlos bajado.", "dudoso", "Sale de una cuenta: falta que mires si el tablero dice «km» o «mi».");
            else if (igual.Exists(delegate(KmLeido k) { return !DelTablero(k); }))
            {
                igual.RemoveAll(DelTablero);      // el tablero no se confirma a sí mismo
                var casi = igual.FindAll(delegate(KmLeido x) { return x.Contra == "casi"; }); string otras = "";
                foreach (var x in casi) otras += (otras.Length > 0 ? "; " : "") + Articulo(x.Lugar) + (Uno(new List<KmLeido> { x }) ? " tiene " : " tienen ") + N(x.Km) + ", " + N(Math.Abs(x.Km - r)) + (x.Km > r ? " más" : " menos");
                foreach (var x in igual) j.Diferencia = double.IsNaN(j.Diferencia) ? Math.Abs(x.Km - r) : Math.Max(j.Diferencia, Math.Abs(x.Km - r));
                if (casi.Count == igual.Count)
                    Poner(j, "parecidos", "info", "Los km se parecen, pero no son iguales", char.ToUpper(j.DeDonde[0]) + j.DeDonde.Substring(1) + (double.IsNaN(anotado) ? " es " : " son ") + N(r) + ", y " + otras + ". Puede ser que cada computadora cuente a su manera, o una pieza cambiada. No alcanza para decir que los tocaron, ni para confirmarlos.", igual.Count >= 2 ? "probable" : Certeza(rv, igual, menos), "Ninguna computadora tiene justo el número del tablero.");
                else
                {
                igual.RemoveAll(casi.Contains);
                string donde = Lista(igual);
                Poner(j, "coincide", "ok", "Los km coinciden", char.ToUpper(donde[0]) + donde.Substring(1) + (Uno(igual) ? " dice" : " dicen") + " lo mismo que el tablero (" + N(r) + (Lejos(igual, r) >= 1 ? ", con hasta " + N(Lejos(igual, r)) + " de diferencia" : "") + ")." + (otras.Length > 0 ? " En cambio " + otras + ": puede contar a su manera, o ser una pieza cambiada." : "") + (menos.Count > 0 ? " " + Mayus(Lista(menos)) + (Uno(menos) ? " marca" : " marcan") + " menos: puede ser una pieza cambiada." : "") + " No prueba que nadie los haya tocado, pero es buena señal.",
                    igual.Count >= 2 ? "probable" : Certeza(rv, igual, menos), igual.Count >= 2 ? "Lo dicen " + igual.Count + " computadoras, además del tablero." : "Lo dice una sola computadora además del tablero." + (rv.Familia == "ford" && igual[0].Lugar != "motor" ? " En Ford algunas copian los km del tablero." : ""));
                if (Copian(rv.Familia) && !igual.Exists(delegate(KmLeido k) { return k.Lugar == "motor" || k.Lugar == "caja"; })) j.Certeza = "dudoso";
                }
            }
            else if (menos.Count > 0)
                Poner(j, "revisar", "atencion", "Hay computadoras con menos km que el tablero", Mayus(Lista(menos)) + (Uno(menos) ? " tiene guardados " : " tienen guardados hasta ") + N(Max(menos)) + " y " + j.DeDonde + " " + (double.IsNaN(anotado) ? "es " : "son ") + N(r) + ". Puede ser una pieza cambiada. No indica que hayan bajado los km, pero tampoco sirve para confirmarlos.", "dudoso", "Ninguna computadora coincide con el tablero.");
            else SoloTablero(rv, j, tablero, anotado);

            if (rv.KmTablero.Trim().Length > 0 && double.IsNaN(anotado)) j.Avisos.Add("No se entendió lo que anotaste en km: escribí solo el número.");
            // Lo que todavía no se confirmó en esta marca, con lo que hay que tener en cuenta
            foreach (var k in lecturas) if (k.Certeza == "dudoso" && k.Nota.Length > 0 && k.Lugar != "red") j.Avisos.Add(k.Nombre + ", a probar: " + char.ToLowerInvariant(k.Nota[0]) + k.Nota.Substring(1) + ".");
            if (rv.KmSinLeer.Count > 0) j.Avisos.Add("No llegaron bien los km " + ListaLugares(rv.KmSinLeer) + ": repetí la revisión.");
            if (anotadoEnMillas && j.Resultado != "revisar") j.Avisos.Add("Se tomó como si el tablero estuviera en millas. Mirá si dice «km» o «mi».");
            if (tablero != null && !double.IsNaN(anotado) && !Igual(tablero.Km, anotado) && !anotadoEnMillas && j.Resultado != "revisar")
                j.Avisos.Add("Anotaste " + N(anotado) + ", pero " + DiceElTablero(tablero) + N(tablero.Km) + ". Fijate si lo escribiste bien.");
            foreach (var k in rv.Kms) if (k.Dudoso && !k.Descartado) { j.Avisos.Add("La computadora " + Del(k.Lugar) + " dijo un número distinto cada vez: no se tuvo en cuenta."); break; }

            // 4. Arranques: la cuenta se muestra aparte y no opina. Las horas de motor, igual: cuánto es poco o mucho no lo dice nadie
            rv.JuicioArranques = Arranques.Juzgar(rv);

            // 5. La misma patente o el mismo chasis, la vez anterior
            if (rv.KmAntes > 0 && !double.IsNaN(r) && r < rv.KmAntes - 10)
            {
                string t = "El " + rv.KmAntesFecha.ToString("dd/MM/yyyy") + " este auto tenía " + N(rv.KmAntes) + " y ahora tiene " + N(r) + ".";
                if (rv.KmAntes - r > Math.Max(100, rv.KmAntes * 0.002))
                    Poner(j, "nocoincide", "problema", "El auto volvió con menos km", t + " Los km no bajan solos. Fijate si anotaste bien, ahora y la vez anterior; si está bien, puede que hayan cambiado o tocado el tablero.", double.IsNaN(anotado) ? "seguro" : "probable", double.IsNaN(anotado) ? "Las dos veces lo leyó la app." : "Compara lo que se anotó las dos veces.");
                else j.Avisos.Add(t + " Es una diferencia chica: puede ser un error al anotar.");
            }
        }

        static int Peso(JuicioKm j) { return j.Nivel == "problema" ? 3 : j.Nivel == "atencion" ? 2 : j.Nivel == "info" ? 1 : 0; }
        static bool Uno(List<KmLeido> l) { string s = Lista(l); return !s.StartsWith("los ", StringComparison.Ordinal) && s.IndexOf(" y ", StringComparison.Ordinal) < 0; }
        static string ListaLugares(List<string> l) { var k = new List<KmLeido>(); foreach (var x in l) k.Add(new KmLeido { Lugar = x }); return System.Text.RegularExpressions.Regex.Replace("de " + Lista(k).Replace(", ", ", de ").Replace(" y ", " y de "), @"\bde el\b", "del"); }
        static void Poner(JuicioKm j, string res, string nivel, string titulo, string detalle, string certeza, string porque) { j.Resultado = res; j.Nivel = nivel; j.Titulo = titulo; j.Detalle = detalle; j.Certeza = certeza; j.Porque = porque; }
        static string Mayus(string s) { return s.Length > 0 ? char.ToUpper(s[0]) + s.Substring(1) : s; }
        static string Del(string lugar) { string a = Articulo(lugar); return a.StartsWith("el ", StringComparison.Ordinal) ? "del " + a.Substring(3) : "de " + a; }
        public static string Articulo(string lugar)
        {
            switch (lugar)
            {
                case "motor": case "devida": return "el motor"; case "tablero": return "el tablero"; case "airbag": return "el airbag"; case "hibrido": return "el sistema híbrido";
                case "falla": return "una falla guardada";
                case "frenos": case "ultimouso": return "los frenos"; case "direccion": return "la dirección"; case "caja": return "la caja"; case "carroceria": return "la carrocería";
                case "bateriahibrida": return "la batería híbrida"; case "red": return "la red del auto"; default: return LasDemas.Articulo(lugar);
            }
        }
        // "La computadora de los frenos guardó una falla con 142.234 km, el 28/07/2018,"
        static string FallaCon(KmLeido k) { return "La computadora " + Del(k.De) + " guardó una falla con " + N(k.Km) + (k.Fecha == null ? "" : ", el " + k.Fecha.Value.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture) + ","); }
        static string Lista(List<KmLeido> l)
        {
            var n = new List<string>();
            foreach (var k in l) if (!n.Contains(Articulo(k.Lugar))) n.Add(Articulo(k.Lugar));
            string s = "";
            for (int i = 0; i < n.Count; i++) s += (i == 0 ? "" : i == n.Count - 1 ? " y " : ", ") + n[i];
            return s;
        }
        static double Lejos(List<KmLeido> l, double r) { double m = 0; foreach (var k in l) m = Math.Max(m, Math.Abs(k.Km - r)); return m; }
        static double Max(List<KmLeido> l) { double m = double.NaN; foreach (var k in l) if (!k.Dudoso && !(k.Km <= m)) m = k.Km; return m; }
        static string Certeza(Revision rv, List<KmLeido> a, List<KmLeido> menos)
        {
            string c = "probable";
            foreach (var k in a) c = Certezas.Menor(c, k.Certeza);
            return menos.Count > a.Count ? "dudoso" : c;
        }

        static bool ChasisDeOtro(Revision rv, string lugar)
        {
            foreach (var m in rv.Modulos) if (m.Tipo == lugar && OtroChasis(rv, m)) return true;
            return false;
        }
        // Dos o más computadoras tienen el mismo chasis y el motor da otro: lo más probable es que la cambiada sea la del motor
        public static bool MotorDeOtro(Revision rv)
        {
            foreach (var a in rv.Modulos)
            {
                if (!OtroChasis(rv, a)) continue;
                int n = 0; foreach (var b in rv.Modulos) { if (b.Vin == a.Vin && !b.VinDudoso) n++; else if (b.Vin == rv.Vin) n--; }
                if (n >= 2) return true;
            }
            return false;
        }
        public static bool OtroChasis(Revision rv, ModuloLeido m) { return m.Vin.Length == 17 && rv.Vin.Length == 17 && !m.VinDudoso && !rv.VinDudoso && !rv.VinEscrito && m.Vin != rv.Vin; }

        // No se sabe qué marca el tablero: se comparan entre ellas
        static void SinTablero(Revision rv, JuicioKm j, List<KmLeido> l)
        {
            var v = l.FindAll(delegate(KmLeido k) { return !k.Dudoso && !k.EsDeAntes; });
            if (v.Count == 0) { Nada(rv, j); return; }
            double max = Max(v), min = max;
            var lugares = new HashSet<string>();
            foreach (var k in v) { if (k.Km < min) min = k.Km; lugares.Add(k.Lugar); }
            if (!Igual(max, min) && EsMilla(min, max)) { foreach (var k in v) if (EsMilla(k.Km, max)) { k.Dijo = k.Km; k.Km *= Milla; k.Millas = true; k.Nota = "Estaba en millas"; } min = max; }
            j.Referencia = max;
            if (!Igual(max, min))
            {
                foreach (var k in v) k.Contra = Igual(k.Km, max) ? "igual" : "menos";
                Poner(j, "revisar", "atencion", "Las computadoras no tienen los mismos km", "La que más tiene dice " + N(max) + " y la que menos, " + N(min) + ". El tablero tendría que marcar cerca de " + N(max) + ": si marca bastante menos, desconfiá.", "probable", "Lo dicen las computadoras del auto; falta compararlo con el tablero.");
                return;
            }
            foreach (var k in v) k.Contra = max - k.Km <= Justo ? "igual" : "casi";
            string raro = "";
            foreach (var k in l) if (k.EsDeAntes && !k.Dudoso && k.Km > max + Margen(max)) { k.Contra = "mas"; if (raro.Length == 0 && k.Certeza != "dudoso") raro = k.Lugar == "falla" ? FallaCon(k).TrimEnd(',') : "Los frenos anotaron " + N(k.Km) + " la última vez que se limpiaron solos"; }
            if (raro.Length == 0 && rv.KmDesdeBorrado > max + Margen(max) && rv.KmDesdeBorrado < 65535) raro = "El motor dice que anduvo " + N(rv.KmDesdeBorrado) + " desde el último borrado de fallas";
            if (raro.Length == 0 && rv.KmConLuz > max + Margen(max) && rv.KmConLuz < 65535) raro = "El motor dice que anduvo " + N(rv.KmConLuz) + " con la luz de falla prendida";
            if (raro.Length == 0 && rv.KmAntes > max + Margen(max)) raro = "El " + rv.KmAntesFecha.ToString("dd/MM/yyyy") + " el tablero de este auto marcaba " + N(rv.KmAntes);
            if (raro.Length > 0)
            {
                Poner(j, "revisar", "atencion", "Hay algo que no cuadra en los km", raro + ", y " + Lista(v) + (Uno(v) ? " tiene" : " tienen") + " guardados " + N(max) + ". Puede ser una pieza cambiada o km tocados. Anotá los km del tablero para comparar.", "probable", "Sale de comparar datos que dio el auto; falta el tablero.");
                return;
            }
            if (max - min > Justo) Poner(j, "nosesabe", "info", "El auto tiene guardados entre " + N(min).Replace(" km", "") + " y " + N(max), "Las computadoras no tienen justo el mismo número: " + N(max - min) + " de diferencia entre la que más tiene y la que menos. Puede ser que cada una cuente a su manera, o una pieza cambiada. Anotá los km del tablero para comparar.", "probable", "Falta anotar los km del tablero para comparar.");
            else Poner(j, "nosesabe", "info", "El auto tiene guardados " + N(max), "Lo " + (Uno(v) ? "dice " : "dicen ") + Lista(v) + ". Anotá los km del tablero para saber si coinciden.", v.Count > 1 ? "probable" : v[0].Certeza, "Falta anotar los km del tablero para comparar.");
        }

        static void SoloTablero(Revision rv, JuicioKm j, KmLeido tablero, double anotado)
        {
            // En estos Fiat ya se le preguntó al motor y a la carrocería: el número está nada más que en el tablero (Palio 2017, buscado en 247 datos)
            if (tablero != null && tablero.Lugar == "tablero" && tablero.Ecu == "7C3:F1")
                Poner(j, "nosesabe", "info", "Los km están guardados solo en el tablero", "El tablero tiene guardados " + N(tablero.Km) + (double.IsNaN(anotado) ? ". Eso solo no prueba" : Math.Abs(tablero.Km - anotado) <= 5 ? ", igual que lo que muestra. Que coincidan no prueba" : ", y anotaste " + N(anotado) + ". Eso no prueba") + " que sean los reales: es la misma computadora la que los guarda y la que los muestra. En este modelo no encontramos otra que los tenga.", "sindato", "Hacen falta por lo menos dos computadoras, y en este auto los km salen todos de una.");
            else if (tablero != null)
                Poner(j, "nosesabe", "info", tablero.Lugar == "red" ? "El auto manda sus km: " + N(tablero.Km) : "Solo se leyeron los km del tablero", (tablero.Lugar == "red" ? "Es el número del tablero, que pasa solo por la red del auto: " : "El tablero dice ") + N(tablero.Km) + (double.IsNaN(anotado) ? "" : Math.Abs(tablero.Km - anotado) <= Justo ? ", como anotaste" : ", y anotaste " + N(anotado)) + ". " + (rv.KmSinLeer.Count > 0 ? "Los " + ListaLugares(rv.KmSinLeer) + " no llegaron bien" : "Ninguna otra computadora los informó") + ", así que no hay con qué compararlos.", "sindato", "Hacen falta por lo menos dos computadoras.");
            else Nada(rv, j);
        }

        static void Nada(Revision rv, JuicioKm j)
        {
            var uso = rv.Kms.Find(delegate(KmLeido k) { return k.Lugar == "ultimouso" && !k.Dudoso && !k.Descartado; });
            var fa = rv.Kms.Find(delegate(KmLeido k) { return k.Lugar == "falla" && !k.Descartado; });
            if (fa != null && (uso == null || fa.Km > uso.Km)) { Poner(j, "nosesabe", "info", "El auto tiene más de " + N(fa.Km), FallaCon(fa).TrimEnd(',') + ". El tablero tiene que marcar eso o más: anotalo para comparar.", fa.Certeza, "Falta anotar los km del tablero para comparar."); return; }
            if (uso != null) { Poner(j, "nosesabe", "info", "El auto tiene más de " + N(uso.Km), "Los frenos anotaron " + N(uso.Km) + " la última vez que se limpiaron solos. El tablero tiene que marcar eso o más: anotalo para comparar.", "probable", "Falta anotar los km del tablero para comparar."); return; }
            string por = rv.ModulosPorque.Length > 0 ? rv.ModulosPorque : "Se les preguntó a las computadoras que conocemos y ninguna los dio.";
            // Todavía no se le preguntó a nadie: no se puede decir que el auto no los informe
            if (rv.NoSeSabiaQueEra) { string q = rv.EsRegistro ? "Cuando se guardó esta lectura no se sabía qué auto era, y sin eso la app no sabe cómo preguntárselos." : Obd.NoSeSabeLaMarca; Poner(j, "nosesabe", "info", "Falta preguntarle los km", rv.EsRegistro ? q : q + " Mientras tanto, mirá el tablero.", "sindato", q); return; }
            Poner(j, "nosesabe", "info", "Ninguna computadora dio los km", por + " Es común. Preguntalos y mirá el tablero.", "sindato", por);
        }
    }

    // La última vez que se vio cada auto y con cuántos km. Queda solo en esta compu
    public static class MemoriaKm
    {
        public static string Archivo = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "McKayCarScan", "km.tsv");
        static string Clave(string s) { var b = new StringBuilder(); foreach (char c in (s ?? "").ToUpperInvariant()) if (char.IsLetterOrDigit(c)) b.Append(c); return b.ToString(); }
        // "SINPATENTE" o "GRIS" no sirven para saber si es el mismo auto
        static bool EsPatente(string p) { int l = 0, n = 0; foreach (char c in p) if (c >= '0' && c <= '9') n++; else l++; return p.Length >= 6 && p.Length <= 8 && l >= 2 && n >= 3; }
        static bool Tapado(string v) { return v.EndsWith("0000000", StringComparison.Ordinal); }

        // Busca la vez anterior (la que tenía más km) y la deja en la revisión
        public static void Buscar(Revision rv)
        {
            rv.KmAntes = 0;
            if (rv.DeBiblioteca || (rv.EsVirtual && !Historial.IncluirVirtuales)) return;
            try
            {
                string v = Clave(rv.Vin), p = Clave(rv.Patente);
                if (v.Length != 17 || Tapado(v)) v = "";
                if ((v.Length == 0 && !EsPatente(p)) || !File.Exists(Archivo)) return;
                foreach (var l in File.ReadAllLines(Archivo, Encoding.UTF8))
                {
                    var c = l.Split('\t');
                    DateTime f; double km;
                    if (c.Length < 5 || c[4].Length == 0 || !DateTime.TryParse(c[0], CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out f) || !double.TryParse(c[3], NumberStyles.Float, CultureInfo.InvariantCulture, out km)) continue;
                    if (Math.Abs((f - rv.Fecha).TotalSeconds) < 1) continue;                       // es esta misma revisión, guardada recién
                    // Con los dos chasis a la vista manda el chasis: la patente se puede escribir mal
                    bool mismo = v.Length > 0 && c[1].Length > 0 ? c[1] == v : EsPatente(p) && c[2] == p;
                    if (mismo && f < rv.Fecha && km > rv.KmAntes) { rv.KmAntes = km; rv.KmAntesFecha = f; }
                }
            }
            catch { }
        }

        public static void Guardar(Revision rv)
        {
            if (rv.DeBiblioteca || (rv.EsVirtual && !Historial.IncluirVirtuales)) return;
            try
            {
                // Solo lo que marcaba el tablero: lo que guarda otra computadora no sirve para decir después que el auto volvió con menos
                double km = rv.Km.DelTablero.Length > 0 && !rv.Km.EnMillas ? rv.Km.Referencia : double.NaN;
                string v = Clave(rv.Vin), p = Clave(rv.Patente);
                if (v.Length != 17 || Tapado(v)) v = "";
                bool anotar = !double.IsNaN(km) && (v.Length > 0 || EsPatente(p));
                if (!anotar && !File.Exists(Archivo)) return;
                Directory.CreateDirectory(Path.GetDirectoryName(Archivo));
                string f = rv.Fecha.ToString("o");
                var ls = new List<string>();
                if (File.Exists(Archivo)) foreach (var l in File.ReadAllLines(Archivo, Encoding.UTF8)) if (!l.StartsWith(f + "\t", StringComparison.Ordinal)) ls.Add(l);
                if (anotar) ls.Add(string.Join("\t", new[] { f, v, p, km.ToString("0", CultureInfo.InvariantCulture), rv.Km.DelTablero }));
                string prov = Archivo + ".tmp";
                File.WriteAllLines(prov, ls.ToArray(), new UTF8Encoding(false));
                if (File.Exists(Archivo)) File.Replace(prov, Archivo, null); else File.Move(prov, Archivo);
            }
            catch { }
        }
    }
}

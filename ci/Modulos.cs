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
                foreach (var x in ModulosDb.KmDe(p[0])) if (x.Lugar == p[1] && x.Pedido == p[2] && p[5].StartsWith(x.Contesta, StringComparison.OrdinalIgnoreCase)) k = x;
                if (k == null) { raros++; continue; }
                var lineas = new List<string>();
                foreach (var t in p[5].Split(new[] { " / " }, StringSplitOptions.RemoveEmptyEntries))
                {
                    int cab = k.Contesta.Length; var sb = new StringBuilder(cab == 8 ? "" : t.Substring(0, 3));
                    for (int i = cab == 8 ? 0 : 3; i + 1 < t.Length; i += 2) { if (sb.Length > 0) sb.Append(' '); sb.Append(t.Substring(i, 2)); }
                    lineas.Add(sb.ToString());
                }
                var e = new Elm(null) { Protocolo = k.Contesta.Length == 8 ? 7 : 6 };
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
        public class CanalEspia : ICanal
        {
            readonly AutoVirtual a; string cola = "";
            public readonly List<string> Mandado = new List<string>();
            public CanalEspia(string id) { a = AutoVirtual.Crear(id); }
            public AutoVirtual Auto { get { return a; } }
            public string Descripcion { get { return "espía"; } }
            public bool Termino { get { return true; } }
            public bool EsVirtual { get { return false; } }
            public bool EsRegistro { get { return false; } }
            public bool EsSimulado { get { return true; } }
            public void Abrir() { }
            public void Dispose() { }
            public string Vaciar() { cola = ""; return ""; }
            public void Escribir(string t) { Mandado.Add(t.Trim()); cola = a.Responder(t.Trim()); }
            public string LeerHastaPrompt(int ms) { var s = cola; cola = ""; return s.TrimEnd('>'); }
        }

        // Lo que se le mandó al auto y no es solo leer. Vacío = la app no puede haber cambiado nada
        public static string NoEsLeer(List<string> mandado)
        {
            var r = new List<string>();
            foreach (var c in mandado)
            {
                if (c.StartsWith("AT", StringComparison.Ordinal) || c.StartsWith("ST", StringComparison.Ordinal) || c.Length < 2) continue;
                string s = c.Substring(0, 2);
                if (Array.IndexOf(new[] { "01", "02", "03", "06", "07", "09", "0A", "19", "21", "22" }, s) < 0) r.Add(c);
            }
            return string.Join(" ", r.ToArray());
        }
    }
}

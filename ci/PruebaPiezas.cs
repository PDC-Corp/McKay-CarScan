// MCKAY CARSCAN - Prueba de las piezas: código por código, lo que se prende tiene que ser justo lo que dijo el auto.
// Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE). Solo para las pruebas: no va en la app.
using System;
using System.Collections.Generic;
using System.IO;

namespace McKayCarScan
{
    public static class PruebaPiezas
    {
        public static int ConDibujo, SinDibujo, SinPieza;
        public static Revision Con(string codigos, string marca, int cil, string disp, string comb, string sondas) { return Con(codigos, marca, cil, disp, comb, sondas, ""); }
        public static Revision Con(string codigos, string marca, int cil, string disp, string comb, string sondas, string motor)
        {
            var rv = new Revision { Marca = marca, Combustible = comb };
            rv.Auto.Marca = marca; rv.Auto.Modelo = "x"; rv.Auto.Cilindros = cil; rv.Auto.Disposicion = disp; rv.Auto.Motor = motor;
            if (sondas != "") rv.Sondas = new List<string>(sondas.Split(' '));
            foreach (var c in codigos.Split(' ')) rv.Codigos.Add(new CodigoLeido { Codigo = c, Tipo = "Guardado", Ecu = "7E8", Modulo = "Motor", Info = CodigosDb.Buscar(c) });
            rv.Monitores = new EstadoMonitores();
            return rv;
        }
        // "pieza | imagen o por qué no hay | partes prendidas"
        public static string Resumir(Revision rv)
        {
            var l = new List<string>(); List<string> su;
            foreach (var v in Piezas.Ver(rv, out su))
            {
                if (v.Nivel == "ok") continue;
                var p = new List<string>(); foreach (var x in v.Partes) if (x.Falla) p.Add(x.Id);
                l.Add(v.Id + "|" + (v.HayImagen ? v.Imagen : "-") + "|" + string.Join(",", p.ToArray()));
            }
            foreach (var s in su) l.Add("suelto|" + s.Split(' ')[0]);
            return string.Join(" ", l.ToArray());
        }
        // Todos los códigos, uno por uno, en cinco autos distintos. Devuelve los que salieron mal
        public static List<string> Todos()
        {
            var malos = new List<string>(); ConDibujo = SinDibujo = SinPieza = 0;
            var autos = new[] { new[] { "Fiat", "4", "linea", "Nafta", "s11 s12" }, new[] { "Toyota", "4", "linea", "Diésel", "" }, new[] { "Ford", "6", "V", "Nafta", "s11 s12 s21 s22" }, new[] { "", "0", "", "", "" }, new[] { "Fiat", "2", "linea", "Nafta", "s11" } };
            foreach (var c in new List<string>(Piezas.Codigos))
            {
                if (c.IndexOf('|') >= 0) continue;
                foreach (var b in autos)
                {
                    List<string> su; var l = Piezas.Ver(Con(c, b[0], int.Parse(b[1]), b[2], b[3], b[4]), out su); var q = Piezas.DeCodigo(c, "");
                    if (l.Count != 1 || su.Count != 0) { malos.Add(c + ": " + l.Count + " tarjetas"); continue; }
                    var v = l[0]; bool ok = v.Codigos.Contains(c) && v.Dice.Count == 1; int pr = 0;
                    var capas = v.HayImagen ? new List<string>(File.ReadAllLines(Path.Combine(Piezas.Carpeta, v.Imagen + ".txt"))) : new List<string>();
                    foreach (var p in v.Partes)
                    {
                        if (p.Nivel.Length == 0) continue;
                        pr++; if (!p.Falla) ok = false;                                                   // un código solo no puede dejar nada en verde
                        if (v.HayImagen && !capas.Exists(delegate(string t) { return t.StartsWith(p.Id + " ", StringComparison.Ordinal); })) ok = false;
                    }
                    if (v.HayImagen)
                    {
                        ConDibujo++;
                        bool escape = v.Id == "escape" && (q[0] == "sonda" || q[0] == "catalizador"), iny = v.Id == "inyector" && q[0] == "inyeccion";
                        if (pr == 0 || (q[1] != "*" && pr != 1) || (q[0] != v.Id && !escape && !iny)) ok = false;
                    }
                    else { SinDibujo++; if (v.SinImagen.Length == 0) ok = false; }
                    if (!ok) malos.Add(c + " en " + b[0] + " " + b[1] + b[2] + ": " + v.Id + " " + v.Imagen + ", " + pr + " partes. " + v.SinImagen);
                }
            }
            // Los códigos que no señalan una pieza: ninguna tarjeta, y el código a la vista en la lista de abajo
            foreach (var i in CodigosDb.Todos)
            {
                if (Piezas.DeCodigo(i.Codigo, "") != null) continue;
                SinPieza++; List<string> su;
                var l = Piezas.Ver(Con(i.Codigo, "Fiat", 4, "linea", "Nafta", "s11 s12"), out su);
                if (l.Count != 0 || su.Count != 1 || !su[0].StartsWith(i.Codigo, StringComparison.Ordinal)) malos.Add(i.Codigo + ": no señala una pieza y muestra " + l.Count);
            }
            return malos;
        }
    }
}

// Laboratorio: le hace preguntas a la copia de un auto, sin el auto. Usa el mismo motor y el mismo control que la app.
// Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE).
// Lo que no se preguntó al copiar sale como «no se sabe»: acá no se inventa ninguna respuesta. Cómo se usa: LEEME.md, al lado.
using System;
using System.IO;
using McKayCarScan;

static class Laboratorio
{
    static int Main(string[] a)
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        if (a.Length < 3) { Console.WriteLine("laboratorio <carpeta app/datos> <carpeta del auto virtual> resumen | comparar | datos | preguntar <guion.txt>"); return 1; }
        string d = a[0]; CodigosDb.Cargar(d); ModulosDb.Cargar(d); MensajesDb.Cargar(d); Modelos.Cargar(d); Fichas.Cargar(d); Piezas.Cargar(d); PlanCopia.Cargar(d);
        var x = AutoCopiado.Leer(a[1]); if (x == null || x.Copias.Count == 0) { Console.WriteLine("Ahí no hay un auto copiado (falta auto.txt o la copia con su acta.txt)."); return 1; }
        switch (a[2])
        {
            case "resumen":
                Console.WriteLine(x.Titulo + " · " + x.PorcentajeTexto); foreach (var c in x.Compus) Console.WriteLine("- " + c.Nombre + ": " + c.Titulo + ". " + c.Detalle + (c.Pieza.Length > 0 ? " Pieza " + c.Pieza + "." : "") + (c.Programa.Length > 0 ? " Programa " + c.Programa + "." : "") + (c.Codigos.Count > 0 ? " Errores: " + string.Join(", ", c.Codigos.ToArray()) + "." : ""));
                Console.WriteLine(x.FechasTexto); foreach (var p in x.Pendientes) Console.WriteLine("* " + p); return 0;
            case "comparar":
                for (int i = 0; i + 1 < x.Copias.Count; i++) { var q = AutosCopiados.Comparar(x.Copias[i + 1], x.Copias[i]); Console.WriteLine(q.A.Nombre + " y " + q.B.Nombre + ": " + q.Texto); foreach (var c in q.Cambios) Console.WriteLine("  " + c.Compu + " " + c.Pregunta + ": " + c.Antes + " -> " + c.Despues + "  " + c.Que); }
                return 0;
            case "datos": Console.Write(AutosCopiados.Planilla(x.ParaUsar ?? x.Ultima, true)); return 0;
            case "preguntar":
                if (a.Length < 4) return 1; var u = x.ParaUsar; if (u == null) { Console.WriteLine("Ninguna copia tiene la revisión entera."); return 1; }
                using (var o = new Obd(new CanalRepetido(u.Carpeta)))
                {
                    o.Conectar(null); var g = GuionPuente.Leer(File.ReadAllText(a[3])); if (g.Mal.Count > 0) { foreach (var m in g.Mal) Console.WriteLine(m); return 1; }
                    var co = new CorredorPuente(o) { Familia = x.Familia, Escribir = Console.WriteLine }; double km = u.KmNumero; if (km >= 1000) co.Km = km; string corte = co.Correr(g); if (corte.Length > 0) Console.WriteLine("Se cortó: " + corte);
                }
                return 0;
        }
        return 1;
    }
}

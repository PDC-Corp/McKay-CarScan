// MCKAY CARSCAN - Autorrevisión: al abrir, la app comprueba que sus propias cuentas y listas estén bien
// Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE).

using System;
using System.Collections.Generic;
using System.IO;

namespace McKayCarScan
{
    public class PuntoRevisado { public string Nombre, Detalle = ""; public bool Bien; }

    public static class Autorrevision
    {
        public static Tarea.Trabajo Trabajo { get { return delegate(Tarea t) { return Hacer(); }; } }

        // Tarda menos de dos segundos y no toca nada del auto ni del historial
        public static List<PuntoRevisado> Hacer()
        {
            var r = new List<PuntoRevisado>();
            Modelos.SinElegidos = true;
            try { Controles(r); } finally { Modelos.SinElegidos = false; }
            return r;
        }

        static void Controles(List<PuntoRevisado> r)
        {
            Probar(r, "Listas de códigos", delegate
            {
                if (CodigosDb.Cantidad < 9500 || CodigosDb.ConDetalle < 190 || CodigosDb.CantidadDeMarca < 700 || CodigosPsa.Cantidad < 1400) return "falta una parte (" + CodigosDb.Cantidad + ", " + CodigosDb.ConDetalle + ", " + CodigosDb.CantidadDeMarca + ")";
                var i = CodigosDb.Buscar("P0420"); return i.Conocido && i.Titulo.IndexOf("catalizador", StringComparison.OrdinalIgnoreCase) >= 0 ? "" : "P0420 no dice lo que tiene que decir";
            });
            Probar(r, "De dónde sale cada código", delegate { return Fichas.CantidadFuentes >= 10 && Fichas.CantidadCodigos >= CodigosDb.Cantidad && Fichas.DeCodigo("P0420", "").Fuentes.Count >= 2 ? "" : "falta una parte"; });
            Probar(r, "Computadoras de cada marca", delegate { return ModulosDb.Direcciones >= 320 && ModulosDb.DatosKm >= 79 && MensajesDb.Cantidad >= 115 && DeMarca.Todos.Count >= 20 && PiezasPsa.Cantidad >= 12000 ? "" : "falta una parte (" + ModulosDb.Direcciones + ", " + ModulosDb.DatosKm + ", " + MensajesDb.Cantidad + ", " + DeMarca.Todos.Count + ", " + PiezasPsa.Cantidad + ")"; });
            Probar(r, "Modelos de autos", delegate { return Modelos.CantidadModelos > 40 ? "" : "falta una parte"; });
            Probar(r, "Imágenes de los autos", delegate { return Imagenes.Todas.Count >= 37 && Imagenes.Simbolo != null ? "" : "falta una parte (" + Imagenes.Todas.Count + ", " + (Imagenes.Simbolo != null) + ")"; });
            Probar(r, "Imágenes de las piezas", delegate
            {
                if (Piezas.Cantidad < 4000 || Piezas.Imagenes < 49 || Muestrario.Todas.Count != Piezas.Imagenes) return "falta una parte (" + Piezas.Cantidad + ", " + Piezas.Imagenes + ")";
                var p = Piezas.DeCodigo("P0420", ""); return p != null && p[0] == "catalizador" && p[1] == "c1" ? "" : "P0420 no señala el catalizador";
            });
            Probar(r, "Mala fama", delegate { int n = 0; foreach (var x in MalaFama.Todos) if (x.Motor.Length > 0) n++; return n >= 86 ? "" : "falta una parte (" + n + ")"; });
            Probar(r, "Campañas de las marcas", delegate
            {
                if (Avisos.Campanas.Count < 69) return "falta una parte (" + Avisos.Campanas.Count + ")";
                var c = new List<Campana>(Avisos.Campanas).Find(delegate(Campana x) { return x.Id == "vw-takata-gol"; });
                return c != null && Avisos.EnRango(c, "9BWAB45U8FT012345") && !Avisos.EnRango(c, "9BWAB45U8FT093603") ? "" : "no compara bien el chasis";
            });
            Probar(r, "Las cuentas", delegate
            {
                var v = Pids.Decodificar(0x0C, new byte[] { 0x1A, 0xF8 }, ""); if (v == null || v.Valor != 1726) return "las vueltas del motor";
                v = Pids.Decodificar(0x05, new byte[] { 0x7B }, ""); if (v == null || v.Valor != 83) return "la temperatura";
                if (Pids.Dtc(0x04, 0x20) != "P0420" || Pids.Dtc(0xC1, 0x21) != "U0121" || Pids.Dtc(0x40, 0x34) != "C0034") return "los códigos de falla";
                var k = ModulosDb.KmPorId("km:ford:motor:22DD01:7E0"); double d; bool m;
                if (k == null || k.Leer(new byte[] { 0x01, 0x68, 0x1A }, out d, out m) != 92186) return "los kilómetros";
                return new Qr("McKay").Lado == 21 ? "" : "el código QR";
            });
            Probar(r, "Leer un auto de prueba", delegate
            {
                foreach (var caso in new[] { "fallas:problema:3", "sano:ok:0", "fiesta:problema:1" })
                {
                    var p = caso.Split(':');
                    var a = AutoVirtual.Crear(p[0]); a.DemoraMs = 0;
                    var o = new Obd(new CanalVirtual(a));
                    o.Conectar(null);
                    var rv = o.Revisar(null, "", "");
                    if (rv.Resultado != p[1] || rv.Juntos().Count.ToString() != p[2]) return "«" + p[0] + "» dio " + rv.Resultado + " con " + rv.Juntos().Count + " códigos";
                }
                return "";
            });
            Probar(r, "Guardar en esta compu", delegate
            {
                string c = Path.GetDirectoryName(MemoriaKm.Archivo), f = Path.Combine(c, "prueba-" + Guid.NewGuid().ToString("N") + ".tmp");
                Directory.CreateDirectory(c); File.WriteAllText(f, "ok"); string t = File.ReadAllText(f); File.Delete(f);
                return t == "ok" ? "" : "no se pudo escribir en la carpeta de la app";
            });
        }

        static void Probar(List<PuntoRevisado> r, string nombre, Func<string> f)
        {
            string mal;
            try { mal = f(); } catch (Exception ex) { mal = ex.Message; }
            r.Add(new PuntoRevisado { Nombre = nombre, Bien = mal.Length == 0, Detalle = mal });
        }

        public static string Resumen(List<PuntoRevisado> r)
        {
            var mal = r.FindAll(delegate(PuntoRevisado p) { return !p.Bien; });
            if (mal.Count == 0) return "La app se revisó sola al abrir: está todo bien (" + r.Count + " controles).";
            var n = new List<string>(); foreach (var p in mal) n.Add(p.Nombre + ": " + p.Detalle);
            return "La app se revisó sola y algo no está bien. " + string.Join(". ", n.ToArray()) + ". Bajala de nuevo antes de usarla.";
        }
    }
}

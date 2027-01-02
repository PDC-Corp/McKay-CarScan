// MCKAY CARSCAN - Prueba del informe por partes: computadoras, historia del motor, el airbag solo y sumar lo del motor prendido.
// Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE). Solo para las pruebas: no va en la app.
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;

namespace McKayCarScan
{
    public static class PruebaReporte
    {
        static readonly List<string> mal = new List<string>();
        static void Que(bool si, string que) { if (!si) mal.Add(que); }
        static Renglon De(List<Renglon> l, string nombre) { return l.Find(delegate(Renglon f) { return f.Nombre == nombre; }) ?? new Renglon { Valor = "NO ESTÁ" }; }
        static GrupoInforme Grupo(Revision rv, string id) { return Reporte.Historia(rv).Find(delegate(GrupoInforme g) { return g.Id == id; }); }
        static object Esperar(Tarea t) { for (int i = 0; i < 3000 && !t.Terminada; i++) Thread.Sleep(20); if (t.Error != null && t.Error.Length > 0) mal.Add(t.Error); return t.Resultado; }

        public static string Todo(string carpeta)
        {
            mal.Clear(); Directory.CreateDirectory(carpeta);
            // Con el motor apagado: el airbag se lee solo. Después se arranca, y lo que se leyó en contacto queda
            var a = AutoVirtual.Crear("sano"); a.DemoraMs = 0; a.Quieto = true; var rpm = a.Ecus[0].Pids[0x0C]; a.Ecus[0].Pids[0x0C] = new byte[] { 0, 0 };
            using (var o = new Obd(new CanalVirtual(a)))
            {
                o.Conectar(null); var rv = o.Revisar(null, "", "");
                Que(rv.Airbag != null && rv.Airbag.Estado == "ok" && !rv.EnMarcha, "airbag solo con el motor apagado"); Que(Reporte.FaltaMedir(rv) == "apagado", "falta el motor prendido");
                var todas = Reporte.Computadoras(rv); Que(todas.FindAll(delegate(Renglon y) { return LasDemas.EsDeSiempre(y.Tipo); }).Count == 7 && todas.Count == 8 && De(todas, "Airbag").Sabe, "las siete computadoras"); var mudas = De(todas, "Otras a las que se les preguntó"); Que(mudas != null && !mudas.Sabe && mudas.Nota.IndexOf("Muchos autos no las tienen", StringComparison.Ordinal) > 0, "a quién más se le preguntó");
                a.Obedece = false; int mods = rv.Modulos.Count, datos = rv.Instantaneos.Count; string dijo = ""; try { o.SumarMotor(rv, null); } catch (Exception ex) { dijo = ex.Message; }
                Que(dijo == Obd.SigueApagado && rv.Instantaneos.Count == datos && rv.SumoMotor == DateTime.MinValue, "si sigue apagado lo dice y no pierde nada: " + dijo);
                a.Ecus[0].Pids[0x0C] = rpm; o.SumarMotor(rv, null);
                Que(rv.EnMarcha && rv.Modulos.Count == mods && rv.Airbag != null && !double.IsNaN(rv.MezclaB1) && !double.IsNaN(rv.TensionApagado) && rv.SumoMotor > DateTime.MinValue && Reporte.FaltaMedir(rv) == "", "suma lo del motor prendido");
                Que(Reporte.Motor(rv).Exists(delegate(Renglon f) { return f.Nombre == "Batería, antes de arrancar"; }) && Reporte.Motor(rv).Exists(delegate(Renglon f) { return f.Nombre == "Carga del alternador"; }), "la batería antes y después");
            }
            // En la línea vieja, al arrancar hay que saludar de nuevo. El tablero y la carrocería, que se leyeron en contacto, quedan
            a = AutoVirtual.Crear("palio"); a.DemoraMs = 0; a.Quieto = true; rpm = a.Ecus[0].Pids[0x0C]; a.Ecus[0].Pids[0x0C] = new byte[] { 0, 0 };
            using (var o = new Obd(new CanalVirtual(a)))
            {
                o.Conectar(null); var rv = o.Revisar(null, "", ""); int m1 = rv.Modulos.FindAll(delegate(ModuloLeido m) { return m.Contesto; }).Count, k1 = rv.Kms.Count; if (!(Pids.Decodificar(0x0C, rpm, "").Valor > 300)) rpm = new byte[] { 0x0D, 0xAC };
                a.Ecus[0].Pids[0x0C] = rpm; o.SumarMotor(rv, null); Que(rv.EnMarcha && m1 == 2 && rv.Modulos.FindAll(delegate(ModuloLeido m) { return m.Contesto; }).Count == 2 && rv.Kms.Count == k1 && k1 > 0 && !o.AdaptadorSucio, "Palio: suma lo del motor y no pierde el tablero (" + m1 + ", " + k1 + ")");
            }
            // Con el motor en marcha el airbag no se toca
            Revision x = PruebaArranque.Leer("sano", -1, "", ""); Que(x.EnMarcha && x.Airbag == null && De(Reporte.Computadoras(x), "Airbag").Valor == "Falta leerlo", "en marcha no lee el airbag");
            x = PruebaArranque.Leer("fallas", -1, "", ""); var g = Grupo(x, "fallas");
            Que(De(g.Filas, "Guardadas").Valor == "P0420, P0171" && De(g.Filas, "Vistas una sola vez").Valor == "P0300" && De(g.Filas, "Foto del momento de la falla").Nota.IndexOf("78 km/h", StringComparison.Ordinal) > 0 && De(g.Filas, "Km andados con la luz prendida").Valor == "860 km", "las fallas guardadas");
            Que(De(Grupo(x, "borrado").Filas, "Km desde entonces").Valor == "9.120 km" && Grupo(x, "uso").Pie == "No informa las horas de motor.", "el borrado y el uso");
            string nv, de; x = PruebaArranque.Leer("borrado", -1, "", ""); Que(Reporte.BorradoCorto(x, out nv, out de) == "Hace 14 km" && nv == "atencion" && de == "Parece reciente", "borrado hace poco");
            // Un motor que no lleva la cuenta: no se inventa nada
            var v = new Revision(); v.Monitores = EstadoMonitores.Desde(new byte[] { 0, 7, 0x61, 0 }); g = Grupo(v, "borrado"); Que(g.Filas.Count == 1 && g.Pie.IndexOf("no lleva la cuenta", StringComparison.Ordinal) > 0 && g.Filas[0].Valor == "Las 3 terminadas", "lo que no informa: " + g.Filas.Count + " " + g.Pie);
            Que(Grupo(v, "uso").Filas.Count == 0 && Grupo(v, "service").Filas.Count == 0 && Grupo(v, "service").Pie.Length > 0, "sin uso ni service");
            v.HorasMotor = 2000; v.Km.Referencia = 100000; v.CuentaService = -500; Que(De(Grupo(v, "uso").Filas, "Velocidad promedio de toda su vida").Valor == "50 km/h" && Grupo(v, "service").Filas[0].Valor == "Vencido hace 500 km", "horas y service");
            Que(double.IsNaN(AutoCopiado.Cuenta(new byte[] { 0, 0 }, 1000)) && double.IsNaN(AutoCopiado.Cuenta(new byte[] { 0xFF, 0xFF }, 1000)) && double.IsNaN(AutoCopiado.Cuenta(new byte[] { 0x80, 0 }, 1000)) && AutoCopiado.Cuenta(new byte[] { 0xFF, 0x9C }, 1000) == -100, "la cuenta del service");
            // Una lectura que siguió con el motor prendido: al abrirla se ve como quedó. Y después de arrancar solo se preguntan datos y fallas
            var s = new Sesion(); string era = Historial.Carpeta; Historial.Carpeta = Path.Combine(carpeta, "historial"); Sesion.CarpetaCopias = Path.Combine(carpeta, "copias");
            try
            {
                Esperar(s.Conectar("virtual", "sano")); a = ((CanalVirtual)((CanalRegistrado)s.Obd.Elm.Canal).Dentro).Auto; a.DemoraMs = 0; a.Quieto = true; rpm = a.Ecus[0].Pids[0x0C]; a.Ecus[0].Pids[0x0C] = new byte[] { 0, 0 };
                var r1 = (Revision)Esperar(s.Revisar("", "", "")); a.Ecus[0].Pids[0x0C] = rpm; var r2 = (Revision)Esperar(s.SumarMotor()); string f = Path.Combine(carpeta, "lectura.txt"); s.Registrador.Copiar(f); s.Desconectar();
                string t = File.ReadAllText(f); int i0 = t.IndexOf("# Revisión terminada", StringComparison.Ordinal); foreach (var l in t.Substring(Math.Max(0, i0)).Split('\n')) { double seg; string signo, tx; if (!CanalRepetido.Partir(l.TrimEnd('\r'), out seg, out signo, out tx) || signo != ">") continue; string c = tx.Trim(); if (!c.StartsWith("AT", StringComparison.Ordinal) && !c.StartsWith("01", StringComparison.Ordinal) && c != "03" && c != "07") Que(false, "con el motor prendido preguntó " + c); }
                Esperar(s.Conectar("registro", f)); var r3 = (Revision)Esperar(s.Revisar("", "", "")); s.Desconectar();
                Que(i0 > 0 && r1 != null && r2 != null && r3 != null && r3.EnMarcha && r3.Airbag != null && r3.Modulos.Count == r1.Modulos.Count && !double.IsNaN(r3.MezclaB1), "abrir la lectura con el motor sumado");
                string h = Informe.Html(r3); Que(h.IndexOf("Historia del motor", StringComparison.Ordinal) > 0 && h.IndexOf("El motor al medirlo", StringComparison.Ordinal) > 0, "la segunda hoja");
            }
            finally { Historial.Carpeta = era; }
            return string.Join(" / ", mal.ToArray());
        }
    }
}

// MCKAY CARSCAN - Prueba de manejo: graba los datos del motor mientras se maneja y después dice qué vio raro
// Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE).

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Threading;

namespace McKayCarScan
{
    public class Muestra
    {
        public double Segundos;
        public Dictionary<int, double> Valores = new Dictionary<int, double>();
        public double V(int pid) { double v; return Valores.TryGetValue(pid, out v) ? v : double.NaN; }
    }

    public class Grabacion
    {
        public DateTime Inicio = DateTime.Now;
        public List<Muestra> Muestras = new List<Muestra>();
        public bool EsVirtual, EsRegistro, EsSimulado;
        public string Auto = "";
        public string Patente = "";
        public int Cantidad { get { lock (Muestras) return Muestras.Count; } }
        public double Segundos { get { lock (Muestras) return Muestras.Count == 0 ? 0 : Muestras[Muestras.Count - 1].Segundos; } }
    }

    public class ResultadoManejo
    {
        public DateTime Fecha = DateTime.Now;
        public string Patente = "", Auto = "";
        public bool EsVirtual, EsRegistro, EsSimulado;
        public double Minutos, KmAprox, VelMax, RpmMax, TempMax = double.NaN, TempFinal = double.NaN, VoltMin = double.NaN, VoltMax = double.NaN, MezclaProm = double.NaN;
        public int Muestras;
        public List<CodigoLeido> CodigosNuevos = new List<CodigoLeido>();
        public List<Prueba06> Modo06 = new List<Prueba06>();
        public List<Hallazgo> Hallazgos = new List<Hallazgo>();
        public string Resultado = "ok";
        public string ResultadoTexto = "";
    }

    public static class AnalizadorManejo
    {
        public static readonly int[] PidsGrabados = { 0x0C, 0x0D, 0x05, 0x04, 0x06, 0x07, 0x08, 0x09, 0x42, 0x11, 0x0F, 0x10, 0x5C };

        static int Peso(string n) { return n == "problema" ? 3 : n == "atencion" ? 2 : n == "ok" ? 1 : 0; }

        public static ResultadoManejo Analizar(Grabacion g, List<CodigoLeido> codigos, List<Prueba06> m06, bool erroresLeidos)
        {
            var ci = new CultureInfo("es-AR");
            var r = new ResultadoManejo { Patente = g.Patente, Auto = g.Auto, EsVirtual = g.EsVirtual, EsRegistro = g.EsRegistro, EsSimulado = g.EsSimulado, Modo06 = m06 ?? new List<Prueba06>() };
            List<Muestra> ms;
            lock (g.Muestras) ms = new List<Muestra>(g.Muestras);
            r.Muestras = ms.Count;
            var h = r.Hallazgos;
            r.Minutos = ms.Count > 0 ? ms[ms.Count - 1].Segundos / 60 : 0;

            double km = 0, mezSum = 0; int mezN = 0;
            var rpmRalenti = new List<double>();
            var volts = new List<double>(); var voltsEnOrden = new List<double>();
            for (int i = 0; i < ms.Count; i++)
            {
                var m = ms[i];
                double vel = m.V(0x0D), rpm = m.V(0x0C), t = m.V(0x05), volt = m.V(0x42);
                if (!double.IsNaN(vel)) { r.VelMax = Math.Max(r.VelMax, vel); if (i > 0) km += vel * (m.Segundos - ms[i - 1].Segundos) / 3600; }
                if (!double.IsNaN(rpm)) r.RpmMax = Math.Max(r.RpmMax, rpm);
                if (!double.IsNaN(t)) { r.TempMax = double.IsNaN(r.TempMax) ? t : Math.Max(r.TempMax, t); r.TempFinal = t; }
                bool enMarcha = !double.IsNaN(rpm) && rpm > 400;
                if (enMarcha && !double.IsNaN(volt)) { volts.Add(volt); voltsEnOrden.Add(volt); }
                // Con el motor frío la corrección no dice nada. Si no se sabe la temperatura, se esperan 5 minutos
                if (enMarcha && (double.IsNaN(t) ? m.Segundos > 300 : t >= 70))
                {
                    double s = m.V(0x06), l = m.V(0x07);
                    if (!double.IsNaN(s) || !double.IsNaN(l)) { mezSum += (double.IsNaN(s) ? 0 : s) + (double.IsNaN(l) ? 0 : l); mezN++; }
                }
                // En frío gira más rápido y va bajando solo, y los acelerones en punto muerto no son ralentí
                if (enMarcha && !double.IsNaN(vel) && vel < 1 && rpm < 1800 && (double.IsNaN(t) ? m.Segundos > 300 : t >= 70)) rpmRalenti.Add(rpm);
            }
            r.KmAprox = km;
            if (volts.Count > 0)
            {
                // Una lectura suelta (un arranque, una parada) no dice nada: se dejan afuera el 10 % más bajo y el 10 % más alto
                volts.Sort();
                int borde = volts.Count >= 5 ? Math.Max(1, volts.Count / 10) : 0;
                r.VoltMin = volts[borde]; r.VoltMax = volts[volts.Count - 1 - borde];
            }
            if (mezN > 0) r.MezclaProm = mezSum / mezN;

            // Temperatura
            if (r.TempMax >= Limites.TempMala)
                h.Add(new Hallazgo { Nivel = "problema", Titulo = string.Format(ci, "El motor se recalentó ({0:N0} °C)", r.TempMax), Detalle = "En caliente, lo común es entre 80 y 105 °C, y algunos motores llegan a 110. Revisar refrigerante, electroventilador, bomba de agua y termostato. Un motor que recalienta puede tener la junta de tapa dañada." });
            else if (r.TempMax >= Limites.TempAlta)
                h.Add(new Hallazgo { Nivel = "atencion", Titulo = string.Format(ci, "El motor llegó a {0:N0} °C", r.TempMax), Detalle = "Es más que lo común, aunque algunos motores llegan cerca. Fijate que el electroventilador prenda y que no le falte refrigerante." });
            else if (!double.IsNaN(r.TempFinal) && r.Minutos >= 10 && r.TempFinal < 70)
                h.Add(new Hallazgo { Nivel = "atencion", Titulo = string.Format(ci, "El motor no llegó a temperatura ({0:N0} °C)", r.TempFinal), Detalle = string.Format(ci, "Después de {0:N0} minutos de manejo sigue frío. Suele ser el termostato trabado abierto.", r.Minutos) });
            else if (!double.IsNaN(r.TempMax) && r.Minutos >= 5)
                h.Add(new Hallazgo { Nivel = "ok", Titulo = string.Format(ci, "Temperatura bien (máxima {0:N0} °C)", r.TempMax), Detalle = "El motor no se calentó de más." });

            // Carga
            if (!double.IsNaN(r.VoltMin))
            {
                // Un alternador inteligente sube y baja; uno que falla en caliente baja y no vuelve: hay que mirar el final del recorrido
                int altas = 0; for (int i = voltsEnOrden.Count * 2 / 3; i < voltsEnOrden.Count; i++) if (voltsEnOrden[i] >= 13.5) altas++;
                bool variaBien = r.VoltMin >= Limites.CargaMala && r.VoltMin < Limites.CargaJusta && r.VoltMax >= 13.8 && r.VoltMax <= Limites.CargaMuyAlta;
                if (variaBien && altas < 2) h.Add(new Hallazgo { Nivel = "atencion", Titulo = string.Format(ci, "Dejó de cargar en el camino ({0:N1} V)", r.VoltMin), Detalle = "Empezó cargando bien y al final ya no. Puede ser el alternador en caliente o la correa: que lo midan." });
                else if (variaBien) h.Add(new Hallazgo { Nivel = "ok", Titulo = string.Format(ci, "Carga bien ({0:N1} a {1:N1} V)", r.VoltMin, r.VoltMax), Detalle = "El alternador carga y afloja según lo que hace falta: es lo normal en autos nuevos." });
                else if (r.VoltMin >= Limites.CargaMala && r.VoltMin < Limites.CargaJusta) h.Add(new Hallazgo { Nivel = "atencion", Titulo = string.Format(ci, "Carga justa ({0:N1} V)", r.VoltMin), Detalle = "Lo común es entre 13,5 y 14,8 V. Algunos autos nuevos bajan la carga a propósito cuando la batería está llena. Conviene medirla con las luces y el aire prendidos." });
                else if (r.VoltMin < Limites.CargaMala) h.Add(new Hallazgo { Nivel = "problema", Titulo = string.Format(ci, "El alternador cargó poco (bajó a {0:N1} V)", r.VoltMin), Detalle = "Con el motor en marcha tendría que haber entre 13,5 y 14,8 V. Revisar alternador, correa y batería." });
                else if (r.VoltMax > Limites.CargaMuyAlta) h.Add(new Hallazgo { Nivel = "problema", Titulo = string.Format(ci, "Tensión de carga muy alta ({0:N1} V)", r.VoltMax), Detalle = "Puede ser el regulador del alternador; daña la batería." });
                else h.Add(new Hallazgo { Nivel = "ok", Titulo = string.Format(ci, "Carga bien ({0:N1} a {1:N1} V)", r.VoltMin, r.VoltMax), Detalle = "El alternador cargó normal durante la prueba." });
            }

            // Mezcla
            int antes = h.Count;
            Evaluador.AgregarMezcla(h, r.MezclaProm, "promedio del recorrido", ci);
            if (h.Count == antes && !double.IsNaN(r.MezclaProm))
                h.Add(new Hallazgo { Nivel = "ok", Titulo = string.Format(ci, "Mezcla bien ({0:+0;-0} % de corrección promedio)", r.MezclaProm), Detalle = "La computadora casi no tuvo que corregir el combustible." });

            // Ralentí
            if (rpmRalenti.Count >= 6)
            {
                double prom = 0; foreach (var x in rpmRalenti) prom += x; prom /= rpmRalenti.Count;
                double suma2 = 0; foreach (var x in rpmRalenti) suma2 += (x - prom) * (x - prom);
                double desv = Math.Sqrt(suma2 / rpmRalenti.Count);
                if (desv > 80) h.Add(new Hallazgo { Nivel = "atencion", Titulo = string.Format(ci, "Ralentí inestable (varía ±{0:N0} rpm)", desv), Detalle = "En parado las vueltas suben y bajan. Puede ser cuerpo de mariposa sucio, entrada de aire, bujías o bobinas." });
                else if (prom > 1100) h.Add(new Hallazgo { Nivel = "atencion", Titulo = string.Format(ci, "Ralentí alto ({0:N0} rpm)", prom), Detalle = "Con el motor caliente debería estar entre 650 y 950 rpm. Puede haber una entrada de aire o el motor seguía frío." });
            }

            // Códigos y autochequeos después de manejar
            if (codigos != null && codigos.Count > 0)
            {
                r.CodigosNuevos = codigos;
                var sb = new StringBuilder();
                foreach (var c in codigos) sb.AppendFormat("{0} ({1}: {2}) · ", c.Codigo, c.Tipo.ToLowerInvariant(), c.Info != null ? c.Info.Titulo : "");
                h.Add(new Hallazgo { Nivel = "problema", Titulo = "Después de manejar el auto tiene errores", Detalle = sb.ToString().TrimEnd(' ', '·') });
            }
            else if (!erroresLeidos) h.Add(new Hallazgo { Nivel = "atencion", Titulo = "No se pudieron leer los errores al terminar", Detalle = "No se sabe si apareció alguno al manejar. Volvé a conectar y leelos desde «Códigos de falla»." });
            else h.Add(new Hallazgo { Nivel = "ok", Titulo = "No aparecieron errores al manejar", Detalle = "Al terminar no hay errores guardados ni pendientes." });
            Evaluador.AgregarModo06(r.Modo06, h, ci, codigos);

            string peor = "ok";
            foreach (var x in h) if (Peso(x.Nivel) > Peso(peor)) peor = x.Nivel;
            // Unos segundos, o parado en el lugar, no alcanza para decir que salió bien
            bool corta = r.Minutos < 5 || ms.Exists(delegate(Muestra m) { return !double.IsNaN(m.V(0x0D)); }) && r.KmAprox < 1;
            if (corta)
            {
                h.Add(new Hallazgo { Nivel = "atencion", Titulo = "La prueba fue muy corta", Detalle = "Para sacar conclusiones hay que manejarlo al menos 10 minutos, con el motor caliente. Lo que salió bien puede ser porque no llegó a pasar." });
                if (peor == "ok") { r.Resultado = "atencion"; r.ResultadoTexto = "La prueba fue muy corta: no alcanza para saber"; }
            }
            if (r.ResultadoTexto.Length == 0) r.Resultado = peor;
            if (r.ResultadoTexto.Length == 0) r.ResultadoTexto = peor == "problema" ? "En la prueba de manejo aparecieron problemas" : peor == "atencion" ? "En la prueba de manejo hay cosas para revisar" : "La prueba de manejo salió bien";
            h.Sort(delegate(Hallazgo a, Hallazgo b) { return Peso(b.Nivel).CompareTo(Peso(a.Nivel)); });
            return r;
        }
    }

    public partial class Sesion
    {
        public Grabacion Manejo;
        public ResultadoManejo UltimoManejo;
        public string UltimoInformeManejo = "";

        // Graba los datos del motor una y otra vez hasta que se cancele (también actualiza los datos en vivo)
        public Tarea ManejoIniciar(string patente)
        {
            if (Obd == null) throw new Exception("Primero conectá el adaptador.");
            var g = new Grabacion { EsVirtual = Obd.EsVirtual, EsRegistro = Obd.EsRegistro, EsSimulado = Obd.EsSimulado, Patente = patente ?? "", Auto = Ultima != null ? Ultima.Auto.Reconocido ? Ultima.Auto.Titulo : (Ultima.Marca + " " + Ultima.AnioModelo).Trim() : "" };
            Manejo = g;
            var pids = new List<int>();
            foreach (int p in AnalizadorManejo.PidsGrabados) if (Obd.Soporta(p)) pids.Add(p);
            var reloj = System.Diagnostics.Stopwatch.StartNew();
            EmpezarVivo();
            return Tarea.Iniciar(delegate(Tarea t)
            {
                Energia.NoSuspender();
                try { while (!t.Cancelada)
                {
                    var m = new Muestra();
                    foreach (int pid in pids)
                    {
                        if (t.Cancelada) break;
                        ValorPid v;
                        lock (this) { v = Obd.LeerPidMotor(pid); }
                        AnotarVivo(pid, v);
                        if (v != null) m.Valores[pid] = v.Valor;
                    }
                    CopiarCadaTanto();
                    m.Segundos = reloj.Elapsed.TotalSeconds;
                    if (m.Valores.Count > 0) lock (g.Muestras) g.Muestras.Add(m);
                    t.Avisar(string.Format("Grabando: {0:N0} min {1:00} s · {2} lecturas", Math.Floor(m.Segundos / 60), m.Segundos % 60, g.Cantidad), 0);
                    if (pids.Count == 0) Thread.Sleep(500);
                } }
                catch (AdaptadorMudo) { MarcarPerdido(); t.Avisar("El adaptador dejó de contestar. Lo grabado hasta acá no se pierde: tocá «Terminar y analizar».", 0); }
                return g;
            });
        }

        public Tarea ManejoTerminar()
        {
            var g = Manejo;
            return Tarea.Iniciar(delegate(Tarea t)
            {
                if (g == null || Obd == null) throw new Exception("No hay ninguna grabación.");
                if (Obd.NoSeGrabo("03") || Obd.NoSeGrabo("07")) throw new Exception("Esta lectura no tiene los errores: no se puede analizar el recorrido.");
                lock (this)
                {
                    t.Avisar("Buscando errores que hayan aparecido al manejar...", 30);
                    var cods = new List<CodigoLeido>();
                    bool leidos = false;
                    try
                    {
                        cods.AddRange(Obd.LeerCodigos("03", "Guardado"));
                        cods.AddRange(Obd.LeerCodigos("07", "Pendiente"));
                        leidos = Obd.QueFaltaLeer(Obd.LeerMonitores(), cods).Count == 0;
                    }
                    catch (AdaptadorMudo) { }   // se analiza igual lo que se grabó
                    t.Avisar("Leyendo los autochequeos (fallas de encendido, catalizador)...", 60);
                    List<Prueba06> m06;
                    try { m06 = Obd.LeerModo06(); } catch { m06 = new List<Prueba06>(); }
                    t.Avisar("Analizando el recorrido...", 90);
                    var r = AnalizadorManejo.Analizar(g, cods, m06, leidos);
                    UltimoManejo = r;
                    try { UltimoInformeManejo = Historial.GuardarManejo(r); } catch { UltimoInformeManejo = ""; }
                    if (Ultima != null) { Ultima.Pruebas.RemoveAll(delegate(string x) { return x.StartsWith("prueba de manejo", StringComparison.Ordinal); }); Ultima.Pruebas.Add("prueba de manejo de " + Math.Round(r.Minutos).ToString("0") + " minutos"); GuardarLectura(Ultima); }
                    if (!Obd.EsVirtual) CopiarRegistro();
                    return r;
                }
            });
        }
    }
}

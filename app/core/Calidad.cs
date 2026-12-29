// MCKAY CARSCAN - Calidad: qué tan confiable fue la lectura (no dice cómo está el auto: eso es el semáforo de Datos.cs)
// Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE).

using System;
using System.Collections.Generic;

namespace McKayCarScan
{
    public class PasoLectura
    {
        public string Id, Nombre;
        public bool Importante;          // sin esto la revisión no sirve para decidir
        // pendiente / encurso / ok / dudoso (llegó, pero puede estar mal) / fallo (no llegó) / noinforma (el auto no lo da: es normal)
        public string Estado = "pendiente";
        public string Detalle = "";
        public PasoLectura Copia() { return (PasoLectura)MemberwiseClone(); }
    }

    public class CalidadLectura
    {
        readonly List<PasoLectura> pasos = new List<PasoLectura>();
        public bool Terminada;
        public string Corte = "";        // por qué se cortó, si se cortó

        public CalidadLectura()
        {
            Agregar("conexion", "Conexión con el auto", true);
            Agregar("chasis", "Número de chasis", false);
            Agregar("bateria", "Batería", false);
            Agregar("luz", "Luz de falla", true);
            Agregar("guardados", "Errores guardados", true);
            Agregar("pendientes", "Errores pendientes", true);
            Agregar("permanentes", "Errores permanentes", false);
            Agregar("contadores", "Contadores desde el último borrado", false);
            Agregar("km", "Km de la computadora", false);
            Agregar("autochequeos", "Autochequeos del motor", false);
            Agregar("motor", "Temperatura, vueltas y otros datos", false);
            Agregar("computadoras", "Frenos, dirección, caja y tablero", false);
        }

        void Agregar(string id, string nombre, bool importante) { pasos.Add(new PasoLectura { Id = id, Nombre = nombre, Importante = importante }); }

        // Copia, para que la ventana la mire mientras la revisión sigue
        public List<PasoLectura> Pasos { get { lock (pasos) { var l = new List<PasoLectura>(); foreach (var p in pasos) l.Add(p.Copia()); return l; } } }
        public PasoLectura Paso(string id) { foreach (var p in Pasos) if (p.Id == id) return p; return null; }

        public void Poner(string id, string estado, string detalle)
        {
            lock (pasos) foreach (var p in pasos) if (p.Id == id) { p.Estado = estado; p.Detalle = detalle ?? ""; }
        }

        // Los frenos y el tablero se preguntan en el mismo paso: qué pasó con cada uno
        readonly Dictionary<string, string> partes = new Dictionary<string, string>();
        public void PonerParte(string id, string que) { lock (pasos) partes[id] = que; }
        public string Parte(string id) { string x; lock (pasos) return partes.TryGetValue(id, out x) ? x : ""; }

        // La revisión se cortó: lo que se estaba leyendo falló y lo que faltaba no se leyó
        public void Cortar(string motivo)
        {
            lock (pasos)
                foreach (var p in pasos)
                {
                    if (p.Estado == "encurso") { p.Estado = "fallo"; p.Detalle = "Acá se cortó."; }
                    else if (p.Estado == "pendiente") { p.Estado = "fallo"; p.Detalle = "No se llegó a leer."; }
                }
            Corte = motivo;
            Terminada = true;
        }

        public int Cuantos(string estado) { int n = 0; foreach (var p in Pasos) if (p.Estado == estado) n++; return n; }

        static bool Mal(PasoLectura p) { return p.Estado == "fallo" || p.Estado == "dudoso"; }

        // ok = completa · atencion = incompleta · problema = no confiable · info = todavía leyendo
        public string Nivel
        {
            get
            {
                if (!Terminada) return "info";
                if (Corte.Length > 0) return "problema";
                bool algo = false;
                foreach (var p in Pasos)
                {
                    if ((p.Id == "guardados" || p.Id == "luz") && p.Estado == "fallo") return "problema";
                    if (Mal(p)) algo = true;
                }
                return algo ? "atencion" : "ok";
            }
        }

        public string Titulo
        {
            get
            {
                string n = Nivel;
                return n == "info" ? "Leyendo el auto..." : n == "ok" ? "Se leyó todo lo que este auto da" : n == "atencion" ? "Lectura incompleta" : Corte.Length > 0 ? "La lectura se cortó" : "Lectura no confiable";
            }
        }

        public string Texto
        {
            get
            {
                string n = Nivel;
                if (n == "info") return "Se va marcando lo que se lee bien y lo que falla.";
                if (n == "ok") return "Conectó bien y no falló nada.";
                if (n == "problema") return Corte.Length > 0 ? "El resultado está incompleto. No decidas la compra con esta lectura." : "No se pudo leer lo más importante. No decidas la compra con esta lectura.";
                int mal = 0, imp = 0;
                foreach (var p in Pasos) if (Mal(p)) { mal++; if (p.Importante) imp++; }
                return (mal == 1 ? "Falló una cosa" : "Fallaron " + mal + " cosas") + (imp == 0 ? ", ninguna de las más importantes." : imp == 1 ? (mal == 1 ? ", y es importante." : ", una es importante.") : ", " + imp + " son importantes.");
            }
        }

        public string QueHacer
        {
            get
            {
                string n = Nivel;
                if (n == "ok" || n == "info") return "";
                if (n == "problema") return "Fijate que la ficha esté bien enchufada y el contacto puesto, volvé a conectar y repetí la revisión. Si pasa de nuevo, guardá el archivo desde Inicio y mandalo: ahí se ve qué falló.";
                return "Repetí la revisión para ver si esta vez sale completa. Si vuelve a fallar lo mismo, tocá «Copiar el auto».";
            }
        }

        // Lo que hay que mirar primero va arriba: fallos importantes, otros fallos, dudosos, bien y lo que el auto no informa
        public List<PasoLectura> Ordenados
        {
            get
            {
                var l = Pasos;
                if (!Terminada) return l;
                var r = new List<PasoLectura>();
                foreach (var f in new Predicate<PasoLectura>[] {
                    delegate(PasoLectura p) { return p.Estado == "fallo" && p.Importante; }, delegate(PasoLectura p) { return p.Estado == "dudoso" && p.Importante; },
                    delegate(PasoLectura p) { return p.Estado == "fallo" && !p.Importante; }, delegate(PasoLectura p) { return p.Estado == "dudoso" && !p.Importante; },
                    delegate(PasoLectura p) { return p.Estado == "ok"; }, delegate(PasoLectura p) { return p.Estado == "noinforma"; } })
                    r.AddRange(l.FindAll(f));
                return r;
            }
        }
    }

    // Lo que pasó con cada pedido al auto durante la revisión
    public class PedidoHecho
    {
        public string Pedido;
        public Lectura Como;
        public bool Danada;      // lo que se usó llegó dañado o incompleto
        public bool Repetida;    // hubo que pedirlo de nuevo
        public bool Ajena;       // contestó, pero otra cosa o con una forma que la app no entiende
        public bool Lenta;       // tardó más de lo normal
    }
}

// MCKAY CARSCAN - Puertos de mentira para las pruebas automáticas (no va dentro de la app)
// Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE).

using System;
using System.Collections.Generic;
using System.IO.Ports;
using System.Text;
using System.Threading;

namespace McKayCarScan
{
    // Una compu de mentira con varios puertos: dice qué se probó y cuánto se esperó, sin esperar de verdad
    public class CompuFalsa
    {
        public string Adaptador = "";       // en qué puerto está
        public int Velocidad;               // a qué velocidad contesta (0 = cualquiera)
        public bool Lento;                  // tarda más de lo que espera la pasada rápida
        public bool Interrumpido;           // el primer ATI contesta STOPPED
        public string Ocupado = "", Roto = "";
        public List<string> Pruebas = new List<string>();
        public int Espera;
        public int Abiertos;
        public ICanal Crear(string p, int b) { return new Canal { C = this, P = p, B = b }; }
        public ICanal Buscar(Buscador[] quedo, string anterior, int bAnterior, params string[] puertos)
        {
            var l = new List<PuertoCom>();
            foreach (var x in puertos) { var a = x.Split('|'); l.Add(new PuertoCom { Nombre = a[0], Dispositivo = a[1], Tipo = PuertoCom.TipoDe(a[1]) }); }
            PuertoCom.Ordenar(l);
            var r = new Registrador();
            r.EmpezarConexion("prueba", true);
            quedo[0] = new Buscador(null, r, Crear);
            return quedo[0].Buscar(l, anterior, bAnterior);
        }

        class Canal : ICanal
        {
            public CompuFalsa C; public string P; public int B;
            string pide = ""; bool abierto;
            public string Descripcion { get { return P; } }
            public bool Termino { get; private set; }
            public bool EsVirtual { get { return false; } }
            public bool EsRegistro { get { return false; } }
            public bool EsSimulado { get { return true; } }
            public void Abrir()
            {
                C.Pruebas.Add(P + "@" + B);
                if (P == C.Ocupado) throw new UnauthorizedAccessException("Acceso denegado");
                if (P == C.Roto) throw new System.IO.IOException("No funciona");
                abierto = true; C.Abiertos++;
            }
            public void Escribir(string t) { pide = t.Trim(); }
            public string LeerHastaPrompt(int ms)
            {
                Termino = false;
                if (P != C.Adaptador || (C.Velocidad != 0 && B != C.Velocidad) || (C.Lento && ms < 1000)) { C.Espera += ms; return P == C.Adaptador && C.Velocidad != 0 && B != C.Velocidad ? "\0\xF8" : ""; }
                Termino = true;
                if (pide != "ATI") return "\r";
                if (C.Interrumpido) { C.Interrumpido = false; return "STOPPED\r\r"; }
                return "ELM327 v1.5\r\r";
            }
            public string Vaciar() { return ""; }
            public void Dispose() { if (abierto) { abierto = false; C.Abiertos--; } }
        }
    }

    // Un adaptador de mentira enchufado en la otra punta de un cable virtual entre dos puertos COM de verdad
    public class ElmEnPuerto : IDisposable
    {
        readonly SerialPort sp;
        readonly AutoVirtual auto;
        volatile bool seguir = true;
        public ElmEnPuerto(string puerto, string idAuto)
        {
            auto = AutoVirtual.Crear(idAuto);
            sp = new SerialPort(puerto, 115200) { ReadTimeout = 200, WriteTimeout = 2000 };
            sp.Open();
            var h = new Thread(Atender) { IsBackground = true };
            h.Start();
        }
        void Atender()
        {
            var sb = new StringBuilder();
            while (seguir)
            {
                try
                {
                    int c = sp.ReadChar();
                    if (c != 13) { sb.Append((char)c); continue; }
                    string r = auto.Responder(sb.ToString());
                    sb.Clear();
                    sp.Write(r);
                }
                catch (TimeoutException) { }
                catch { return; }
            }
        }
        public void Dispose() { seguir = false; try { sp.Close(); } catch { } }
    }
}

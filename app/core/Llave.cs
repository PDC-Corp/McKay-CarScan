// MCKAY CARSCAN - Llave: después de conectar, apagar o arrancar el motor pasa por la llave, y puede quedar afuera
// Sin contacto el auto no contesta nada. Antes eso se tomaba como «el motor sigue en marcha» o «el adaptador quedó trabado»: ahora se pide el contacto y se sigue probando sola.
// A los autos virtuales los apaga y los prende la app: nadie puede girarles la llave.
using System;
using System.Diagnostics;

namespace McKayCarScan
{
    public partial class Obd
    {
        public static int EsperaLlave = 0;      // cuántos segundos se espera el contacto con el auto ya conectado. La ventana lo pone en 90; 0: no se espera
        public const string NoContestaAhora = "El auto no contesta. Fijate que el contacto esté puesto y probá de nuevo.";

        // ¿Contesta algo? Solo se le hace la pregunta de siempre
        bool Contesta()
        {
            if (elm.EsCan && !AdaptadorSucio && elm.Pedir("0100", 1500).Count > 0) return true;
            AdaptadorSucio = true;
            try { AsegurarAdaptador(); return true; } catch (AdaptadorMudo) { throw; } catch (Exception) { return false; }      // en la línea vieja hay que saludar de nuevo
        }
        public void EsperarContacto(Action<string, int> avisar, Func<bool> cortar)
        {
            if (elm.Canal is CanalRepetido) return; var desde = Stopwatch.StartNew(); if (avisar == null) avisar = delegate { };
            try
            {
                while (!Contesta())
                {
                    if (cortar != null && cortar()) throw new Cortado(); if (desde.Elapsed.TotalSeconds >= EsperaLlave) throw new Exception(NoContestaAhora);
                    FaltaContacto = true; avisar(PoneContacto, 5); System.Threading.Thread.Sleep(1000); if (cortar != null && cortar()) throw new Cortado();
                }
            }
            finally { FaltaContacto = false; }
            avisar("Mirando el motor...", 5);
        }

        // Con el motor apagado de verdad. Que no conteste no quiere decir que ande
        void ExigirApagado()
        {
            for (int i = 0; i < 2; i++) { var r = LeerPidMotor(0x0C); if (r == null) r = LeerPidMotor(0x0C); if (r == null) throw new Exception(NoContestaAhora); if (r.Valor != 0) throw new Exception(SigueEnMarcha); }
        }

        // true: prendido · false: apagado · null: como estaba. Con un auto de verdad no hace nada
        bool? LlaveVirtual(bool? prendido) { var v = Virtual; return v == null ? null : v.Motor(prendido); }
    }
}

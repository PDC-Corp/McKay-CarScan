// MCKAY CARSCAN - NoTocar: los números a los que la app no les habla nunca, porque ese auto los usa para que sus computadoras se avisen cosas entre ellas.
// Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE).
// Todo lo que va a una computadora sola pasa por LectorModulos.Entrar, y ahí se mira esta lista. Está escrita acá, y no en un archivo de datos, para que no pueda faltar.
// Son hechos sueltos (un número y para qué lo usa el auto). Salen de los mensajes publicados por PSA-RE (Apache 2.0, b4f092cd, buses/*/HS.IS: la red de los contactos 6 y 14)
// y por opendbc (MIT, 96c175e, opendbc/dbc). Lo que está ahí como pregunta o respuesta de diagnóstico no va en esta lista.
// Por qué importa: en un Opel Mokka-e de 2023, llamar de corrido a números así dejó dos fallas guardadas, con la hora de la búsqueda (EscoEvObdScanner, MIT, 722f12c, cars/stellantis-ecmp.json).

using System;

namespace McKayCarScan
{
    public static class NoTocar
    {
        const string Fallas = "avisar fallas de una computadora a otra", Volante = "calibrar el sensor del volante", Otra = "que sus computadoras hablen entre ellas";
        static readonly string[][] lista =
        {
            // FAULT_LOG_*: cada computadora le avisa a la carrocería la falla que acaba de guardar
            new[] { "psa", Fallas, "762 766 767 768 769 76A 76D 76F 770 771 772 773 774 775 776 777 778 77B 77C 77D" },
            // STEERING_WHEEL_CALIBRATION. Nuestras preguntas empiezan con 03, y un 3 en ese lugar quiere decir «calibrar»
            new[] { "psa", Volante, "7C0" },
            // CONTEXT, *_SUPERVISION y otros. El 7E2 se oyó en un Citroën C3 de verdad
            new[] { "psa", Otra, "60F 612 633 652 705 71E 72B 782 787 788 789 78A 78C 78D 78F 790 791 792 793 795 796 797 798 79B 79D 7A0 7E2 7F2" },
            // CAL_SAS11 y SAS_Calibration
            new[] { "hyundai", Volante, "7C0" },
            // LWS_Kalibrierung y Lenkwinkel_Init. El 712 (PSG_3, del estacionamiento automático) no va: también es el número de diagnóstico de la dirección, y es el que usa la marca
            new[] { "vw", Volante, "7C0 7C2" },
            new[] { "vw", Otra, "700 704" },
            // DTC_Triggered_*, de un Cadillac CT6: no se sabe si en un Chevrolet de acá salen por el enchufe
            new[] { "gm", Fallas, "77B 780 781 782 783 784 785 786 787 788 789 78A" },
            new[] { "gm", Otra, "741 743 778 7F0 7F2" },
            new[] { "fiat", Otra, "73E 749" },
        };

        // Para qué usa ese número un auto de esa marca. "": que se sepa, para nada. Sin saber la marca valen las listas de todas
        // Los números largos (18DAxxF1, 14DAxxF1) y los de dos partes (6F1:60, 750:40, 7B0:85) están reservados para preguntar: no pueden ser un mensaje del auto
        public static string Para(string familia, string pide)
        {
            if (string.IsNullOrEmpty(pide) || pide.Length != 3) return "";
            bool nose = string.IsNullOrEmpty(familia); if (nose && string.CompareOrdinal(pide, "7E0") >= 0 && string.CompareOrdinal(pide, "7E7") <= 0) return "";      // los que la norma guarda para preguntarle al motor y a la caja
            foreach (var x in lista) if ((nose || x[0] == familia) && (" " + x[2] + " ").IndexOf(" " + pide + " ", StringComparison.Ordinal) >= 0) return x[1];
            return "";
        }
        public static string PorQue(string familia, string pide) { string p = Para(familia, pide); return p.Length == 0 ? "" : "ese número lo usa el auto para " + p + ": no se le habla"; }
    }
}

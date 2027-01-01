// MCKAY CARSCAN - Enchufe: los 16 contactos del enchufe del auto, con los nombres de la norma (SAE J1962 / ISO 15031-3).
// Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE).
// Es uno solo para todos: lo que cada marca hace con los contactos libres cambia por modelo y por año, y eso no se dibuja.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace McKayCarScan
{
    public class Contacto { public string Cuales { get; set; } public string Nombre { get; set; } public string Nota { get; set; } }

    public class EnchufeObd : FrameworkElement
    {
        // Lo que usa la app con el vLinker FS. El 3 y el 11, solo en los Ford y los Mazda que tienen ahí su segunda red
        public static readonly int[] Usa = { 3, 4, 5, 6, 7, 11, 14, 16 };
        public static List<Contacto> Nombres()
        {
            return new List<Contacto> {
                new Contacto { Cuales = "6 y 14", Nombre = "Red principal (CAN)", Nota = "El 6 es CAN alta y el 14, CAN baja. Es por donde hablan casi todos los autos de hoy." },
                new Contacto { Cuales = "7 y 15", Nombre = "Líneas K y L", Nota = "Autos más viejos." },
                new Contacto { Cuales = "2 y 10", Nombre = "J1850, positivo y negativo", Nota = "Más viejos, sobre todo de Estados Unidos." },
                new Contacto { Cuales = "4 y 5", Nombre = "Masa", Nota = "El 4 es la del chasis y el 5, la de la señal." },
                new Contacto { Cuales = "16", Nombre = "Batería", Nota = "Tiene corriente aunque saques la llave." },
                new Contacto { Cuales = "1, 3, 8, 9, 11, 12 y 13", Nombre = "Los usa cada marca", Nota = "La norma los deja libres: cambian por modelo y por año." } };
        }
        // Mirando el enchufe del auto de frente: arriba del 1 al 8, abajo del 9 al 16
        public static Point Lugar(int n) { int c = (n - 1) % 8; return n <= 8 ? new Point(44 + c * 36, 46) : new Point(44 + c * 36, 96); }
        public EnchufeObd() { Width = 340; Height = 150; HorizontalAlignment = HorizontalAlignment.Left; SnapsToDevicePixels = true; System.Windows.Automation.AutomationProperties.SetName(this, "Dibujo del enchufe del auto, de frente: arriba los contactos del 1 al 8, abajo del 9 al 16"); }
        protected override void OnRender(DrawingContext dc)
        {
            var g = new StreamGeometry(); using (var c = g.Open()) { c.BeginFigure(new Point(14, 4), true, true); c.PolyLineTo(new[] { new Point(326, 4), new Point(336, 14), new Point(316, 136), new Point(306, 146), new Point(34, 146), new Point(24, 136), new Point(4, 14) }, true, true); }
            dc.DrawGeometry(Paleta.P(Paleta.Tarjeta), new Pen(Paleta.P(Paleta.Mudo), 1.6) { LineJoin = PenLineJoin.Round }, g);
            dc.DrawLine(new Pen(Paleta.P(Paleta.Suave, 0.7), 1), new Point(30, 71), new Point(310, 71));
            for (int n = 1; n <= 16; n++)
            {
                var p = Lugar(n); bool usa = Array.IndexOf(Usa, n) >= 0; var r = new Rect(p.X - 7, p.Y - 11, 14, 22);
                dc.DrawRoundedRectangle(usa ? Paleta.P(Paleta.Texto) : Paleta.P(Paleta.Pista), new Pen(Paleta.P(usa ? Paleta.Texto : Paleta.Suave), 1.2), r, 3, 3);
                var t = Paleta.T(n.ToString(CultureInfo.InvariantCulture), 13, usa ? Paleta.Texto : Paleta.Mudo, usa); dc.DrawText(t, new Point(p.X - t.Width / 2, n <= 8 ? p.Y - 31 : p.Y + 13));
            }
        }
    }
}

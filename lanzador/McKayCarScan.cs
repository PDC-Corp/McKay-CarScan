// MCKAY CARSCAN - "McKay CarScan.exe": abre la app sin ninguna consola y, mientras se prepara, muestra la pantalla de carga
// Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE).
//
// Va al lado de McKayCarScan.ps1. Arranca PowerShell 5.1 (el que trae Windows) sin ventana propia,
// en modo STA (WPF lo necesita), y si la app se cierra con un error lo muestra en un cartel.
//
// Se compila con el csc del .NET Framework 4 que trae Windows 10 y 11:
//   csc /target:winexe /win32icon:app\McKayCarScan.ico /r:System.Windows.Forms.dll /r:System.Drawing.dll "/out:app\McKay CarScan.exe" lanzador\McKayCarScan.cs

using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

[assembly: System.Reflection.AssemblyTitle("McKay CarScan")]
[assembly: System.Reflection.AssemblyProduct("McKay CarScan")]
[assembly: System.Reflection.AssemblyDescription("Escáner OBD2 para revisar autos usados")]
[assembly: System.Reflection.AssemblyCompany("PDC")]
[assembly: System.Reflection.AssemblyCopyright("Copyright (c) 2026 PDC. Licencia GPL-3.0")]

namespace McKayCarScan
{
    // La pantalla de carga: el faro del auto, el logo que se prende y una barra. Se va cuando aparece la ventana de la app
    class Carga : Form
    {
        readonly Process app; readonly Stopwatch reloj = Stopwatch.StartNew(); readonly System.Windows.Forms.Timer tic = new System.Windows.Forms.Timer { Interval = 40 };
        readonly Image fondo, apagado, prendido; readonly PrivateFontCollection letras = new PrivateFontCollection(); readonly Font titulo, chica; readonly float e;
        double lleno; int vueltas;

        static Image Abrir(string f) { try { return File.Exists(f) ? Image.FromFile(f) : null; } catch (Exception) { return null; } }

        public Carga(Process p, string carpeta)
        {
            app = p; string ui = Path.Combine(carpeta, "ui");
            using (var g = Graphics.FromHwnd(IntPtr.Zero)) e = Math.Max(1f, g.DpiX / 96f);
            fondo = Abrir(Path.Combine(ui, @"logo\fondo-faro.jpg")); apagado = Abrir(Path.Combine(ui, @"logo\apagado.png")); prendido = Abrir(Path.Combine(ui, @"logo\blanco.png"));
            FontFamily ft = null, fc = null;
            try { letras.AddFontFile(Path.Combine(ui, @"letra\Saira-Regular.ttf")); letras.AddFontFile(Path.Combine(ui, @"letra\Saira-Titulo.ttf")); foreach (var f in letras.Families) if (f.Name.IndexOf("Titulo") >= 0) ft = f; else fc = f; } catch (Exception) { }
            titulo = Letra(ft ?? fc, 30 * e, ft == null); chica = Letra(fc, 15.5f * e, false);
            Text = "Preparando McKay CarScan"; FormBorderStyle = FormBorderStyle.None; StartPosition = FormStartPosition.Manual; ShowInTaskbar = false; BackColor = Color.FromArgb(5, 8, 11);
            AutoScaleMode = AutoScaleMode.None; ClientSize = new Size((int)(800 * e), (int)(450 * e)); DoubleBuffered = true;
            var z = Screen.PrimaryScreen.WorkingArea; Location = new Point(z.X + (z.Width - Width) / 2, z.Y + (z.Height - Height) / 2);      // en el medio, sin contar la barra de tareas
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            tic.Tick += Tic; tic.Start();
        }
        static Font Letra(FontFamily f, float px, bool negrita)
        {
            try { if (f != null) foreach (var s in new[] { negrita ? FontStyle.Bold : FontStyle.Regular, FontStyle.Regular, FontStyle.Bold }) if (f.IsStyleAvailable(s)) return new Font(f, px, s, GraphicsUnit.Pixel); } catch (Exception) { }
            return new Font("Segoe UI", px, negrita ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel);
        }

        void Tic(object o, EventArgs a)
        {
            // La barra avanza rápido al principio y cada vez más despacio: no promete cuánto falta
            lleno = 1 - Math.Exp(-reloj.Elapsed.TotalSeconds / 5); Invalidate();
            if (++vueltas % 4 != 0) return;
            bool fin = app.HasExited;
            if (!fin) try { app.Refresh(); if (app.MainWindowHandle != IntPtr.Zero && app.MainWindowTitle == "McKay CarScan") { Lanzador.SetForegroundWindow(app.MainWindowHandle); fin = true; } } catch (Exception) { fin = true; }
            if (fin || reloj.Elapsed.TotalSeconds > 120) { tic.Stop(); Close(); }
        }

        protected override void OnPaint(PaintEventArgs a)
        {
            var g = a.Graphics; g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            if (fondo != null) g.DrawImage(fondo, ClientRectangle);
            float x = 52 * e, w = g.MeasureString("McKay CarScan", titulo, 1000, StringFormat.GenericTypographic).Width;      // la barra mide lo mismo que el nombre
            // Los faros: apagados un momento y después se prenden
            double s = reloj.Elapsed.TotalSeconds, luz = Math.Max(0, Math.Min(1, (s - 0.7) / 0.35));
            var marco = new RectangleF(x - 4 * e, 122 * e, 132 * e, apagado == null ? 90 * e : 132 * e * apagado.Height / apagado.Width);
            if (apagado != null && luz < 1) g.DrawImage(apagado, marco);
            if (prendido != null && luz > 0)
                using (var at = new System.Drawing.Imaging.ImageAttributes())
                {
                    at.SetColorMatrix(new System.Drawing.Imaging.ColorMatrix { Matrix33 = (float)luz });
                    g.DrawImage(prendido, new[] { new PointF(marco.Left, marco.Top), new PointF(marco.Right, marco.Top), new PointF(marco.Left, marco.Bottom) }, new RectangleF(0, 0, prendido.Width, prendido.Height), GraphicsUnit.Pixel, at);
                }
            using (var b = new SolidBrush(Color.FromArgb(230, 239, 243))) g.DrawString("McKay CarScan", titulo, b, x - 5 * e, 232 * e);
            using (var b = new SolidBrush(Color.FromArgb(159, 176, 186))) g.DrawString("Preparando todo", chica, b, x - 3 * e, 276 * e);
            using (var b = new SolidBrush(Color.FromArgb(42, 54, 62))) g.FillRectangle(b, x, 312 * e, w, 2.4f * e);
            using (var b = new SolidBrush(Color.FromArgb(230, 239, 243))) g.FillRectangle(b, x, 312 * e, (float)(w * lleno), 2.4f * e);
            using (var l = new Pen(Color.FromArgb(29, 40, 48))) g.DrawRectangle(l, 0, 0, ClientSize.Width - 1, ClientSize.Height - 1);
        }
    }

    static class Lanzador
    {
        [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
        [DllImport("user32.dll")] internal static extern bool SetForegroundWindow(IntPtr h);

        [STAThread]
        static int Main(string[] args)
        {
            string aqui = AppDomain.CurrentDomain.BaseDirectory;
            string script = Path.Combine(aqui, "McKayCarScan.ps1");
            if (!File.Exists(script))
            {
                MessageBox.Show("No encuentro McKayCarScan.ps1 al lado de este programa.\n\nDescomprimí el .zip completo en una carpeta y abrí «McKay CarScan.exe» desde ahí.", "McKay CarScan", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return 1;
            }
            string ps = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), @"WindowsPowerShell\v1.0\powershell.exe");
            string log = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"McKayCarScan\ultimo-error.txt");
            try { Directory.CreateDirectory(Path.GetDirectoryName(log)); } catch { }
            var psi = new ProcessStartInfo(ps, "-NoProfile -ExecutionPolicy Bypass -Sta -WindowStyle Hidden -File \"" + script + "\"")
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardError = true,
                WorkingDirectory = aqui
            };
            try
            {
                using (var p = Process.Start(psi))
                {
                    string err = "";
                    var lee = new Thread(delegate() { try { err = p.StandardError.ReadToEnd(); } catch (Exception) { } }) { IsBackground = true }; lee.Start();
                    // Si la pantalla de carga falla por lo que sea, la app se abre igual
                    try { SetProcessDPIAware(); Application.EnableVisualStyles(); using (var c = new Carga(p, aqui)) Application.Run(c); } catch (Exception) { }
                    p.WaitForExit(); lee.Join(5000);
                    if (p.ExitCode != 0 && err.Trim().Length > 0)
                    {
                        try { File.WriteAllText(log, DateTime.Now + Environment.NewLine + err); } catch { }
                        MessageBox.Show("McKay CarScan se cerró por un error:\n\n" + (err.Length > 1200 ? err.Substring(0, 1200) + "..." : err) + "\n\nSe guardó el detalle en:\n" + log, "McKay CarScan", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                    return p.ExitCode;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("No pude abrir McKay CarScan: " + ex.Message, "McKay CarScan", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return 1;
            }
        }
    }
}

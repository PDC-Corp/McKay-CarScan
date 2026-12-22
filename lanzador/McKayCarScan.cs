// MCKAY CARSCAN - "McKay CarScan.exe": abre la app sin ninguna consola
// Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE).
//
// Va al lado de McKayCarScan.ps1. Arranca PowerShell 5.1 (el que trae Windows) sin ventana propia,
// en modo STA (WPF lo necesita), y si la app se cierra con un error lo muestra en un cartel.
//
// Se compila con el csc del .NET Framework 4 que trae Windows 10 y 11:
//   csc /target:winexe /win32icon:app\McKayCarScan.ico /r:System.Windows.Forms.dll "/out:app\McKay CarScan.exe" lanzador\McKayCarScan.cs

using System;
using System.Diagnostics;
using System.IO;
using System.Windows.Forms;

[assembly: System.Reflection.AssemblyTitle("McKay CarScan")]
[assembly: System.Reflection.AssemblyProduct("McKay CarScan")]
[assembly: System.Reflection.AssemblyDescription("Escáner OBD2 para revisar autos usados")]
[assembly: System.Reflection.AssemblyCompany("PDC")]
[assembly: System.Reflection.AssemblyCopyright("Copyright (c) 2026 PDC. Licencia GPL-3.0")]

namespace McKayCarScan
{
    static class Lanzador
    {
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
                    string err = p.StandardError.ReadToEnd();
                    p.WaitForExit();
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

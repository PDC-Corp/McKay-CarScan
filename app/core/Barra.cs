// MCKAY CARSCAN - Barra de tareas: que Windows la muestre como McKay CarScan y no como PowerShell
// Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE).
// La app corre adentro de powershell.exe: si no se le dice nada, Windows le pone el ícono y el nombre de PowerShell.
// Si algo de esto falla no pasa nada: la app anda igual, con el otro ícono.

using System;
using System.Runtime.InteropServices;

namespace McKayCarScan
{
    public static class BarraDeTareas
    {
        public const string Id = "PDC.McKayCarScan";

        [DllImport("shell32.dll")] static extern int SetCurrentProcessExplicitAppUserModelID([MarshalAs(UnmanagedType.LPWStr)] string id);
        [DllImport("shell32.dll")] static extern int GetCurrentProcessExplicitAppUserModelID(out IntPtr id);
        [DllImport("shell32.dll")] static extern int SHGetPropertyStoreForWindow(IntPtr ventana, ref Guid cual, [MarshalAs(UnmanagedType.Interface)] out IPropertyStore s);
        [DllImport("ole32.dll")] static extern int PropVariantClear(ref Valor v);

        [StructLayout(LayoutKind.Sequential, Pack = 4)] struct Clave { public Guid Grupo; public uint Numero; }
        [StructLayout(LayoutKind.Sequential)] struct Valor { public ushort Tipo; ushort a, b, c; public IntPtr Dato; IntPtr d; }

        [ComImport, Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IPropertyStore
        {
            [PreserveSig] int GetCount(out uint n);
            [PreserveSig] int GetAt(uint i, out Clave k);
            [PreserveSig] int GetValue(ref Clave k, out Valor v);
            [PreserveSig] int SetValue(ref Clave k, ref Valor v);
            [PreserveSig] int Commit();
        }

        static readonly Guid Grupo = new Guid("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3");      // System.AppUserModel
        const uint Relanzar = 2, Icono = 3, Nombre = 4, Identidad = 5;
        const ushort Vacio = 0, Texto = 31;

        // Antes de mostrar ninguna ventana
        public static bool Identificar() { try { return SetCurrentProcessExplicitAppUserModelID(Id) == 0; } catch { return false; } }
        public static string QuienSoy()
        {
            IntPtr p = IntPtr.Zero;
            try { return GetCurrentProcessExplicitAppUserModelID(out p) == 0 ? Marshal.PtrToStringUni(p) : ""; }
            catch { return ""; }
            finally { if (p != IntPtr.Zero) Marshal.FreeCoTaskMem(p); }
        }

        // Si la persona la ancla a la barra, que al tocarla abra «McKay CarScan.exe»
        public static bool Poner(IntPtr ventana, string exe) { return Cambiar(ventana, new[] { "\"" + exe + "\"", exe + ",0", "McKay CarScan", Id }); }
        public static bool Sacar(IntPtr ventana) { return Cambiar(ventana, new string[4]); }      // Windows pide sacarlos antes de cerrar

        static bool Cambiar(IntPtr ventana, string[] que)
        {
            IPropertyStore s = null;
            try
            {
                Guid cual = typeof(IPropertyStore).GUID;
                if (SHGetPropertyStoreForWindow(ventana, ref cual, out s) != 0 || s == null) return false;
                bool bien = true; var orden = new[] { Relanzar, Icono, Nombre, Identidad };
                for (int i = 0; i < orden.Length; i++)
                {
                    var k = new Clave { Grupo = Grupo, Numero = orden[i] };
                    var v = new Valor { Tipo = que[i] == null ? Vacio : Texto, Dato = que[i] == null ? IntPtr.Zero : Marshal.StringToCoTaskMemUni(que[i]) };
                    try { bien &= s.SetValue(ref k, ref v) == 0; } finally { PropVariantClear(ref v); }
                }
                s.Commit();
                return bien;
            }
            catch { return false; }
            finally { if (s != null) Marshal.ReleaseComObject(s); }
        }

        public static string Leer(IntPtr ventana, int numero)
        {
            IPropertyStore s = null;
            try
            {
                Guid cual = typeof(IPropertyStore).GUID;
                if (SHGetPropertyStoreForWindow(ventana, ref cual, out s) != 0 || s == null) return "";
                var k = new Clave { Grupo = Grupo, Numero = (uint)numero }; Valor v;
                if (s.GetValue(ref k, out v) != 0) return "";
                try { return v.Tipo == Texto ? Marshal.PtrToStringUni(v.Dato) : ""; } finally { PropVariantClear(ref v); }
            }
            catch { return ""; }
            finally { if (s != null) Marshal.ReleaseComObject(s); }
        }
    }
}

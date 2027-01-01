#requires -version 5.1
# MCKAY CARSCAN - Se corta el puerto COM mientras la app habla (como al desenchufar el USB) y se mira que no se cierre sola
# Copyright (c) 2026 PDC. Licencia GPL-3.0. Lo llama ci\Probar.ps1 en otro proceso: si algo lo cierra de golpe, se ve en el código de salida.
param([string]$Puerto = 'COM21', [string]$Dll = '', [int]$Justo = 0)      # Dll: la app ya compilada, para repetirla muchas veces (ci\Desenchufes.ps1). Justo: escribir en el mismo instante en que se corta, antes de que .NET se dé cuenta
$app = Join-Path (Split-Path $PSScriptRoot -Parent) 'app'
Add-Type -AssemblyName PresentationFramework, PresentationCore, WindowsBase, System.Xaml, System.IO.Compression
$refs = @('System.dll', [System.Windows.Window].Assembly.Location, [System.Windows.Media.Brush].Assembly.Location, [System.Windows.DependencyObject].Assembly.Location, [System.Xaml.XamlSchemaContext].Assembly.Location, [System.IO.Compression.ZipArchive].Assembly.Location)
if ($Dll) { Add-Type -Path $Dll } else { Add-Type -Path @(Get-ChildItem (Join-Path $app 'core\*.cs') | ForEach-Object FullName) -ReferencedAssemblies $refs -IgnoreWarnings }
# Se corta y en el mismo número queda algo nuestro: si no, Windows se lo da a cualquier archivo y al cerrar el puerto se cerraría eso otro
Add-Type -Name K -Namespace P -MemberDefinition @'
[DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
[DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr CreateEvent(IntPtr a, bool m, bool i, string n);
public static string Cortar(IntPtr h) { if (!CloseHandle(h)) return ""; for (int i = 0; i < 5000; i++) if (CreateEvent(IntPtr.Zero, true, false, null) == h) return "True"; return "True, sin tapar,"; }
public static string CortarJusto(IntPtr h, object canal, int como)
{
    var m = canal.GetType().GetMethod("Escribir"); var a = new object[] { "ATI\r" }; string r = como == 1 ? Cortar(h) : CloseHandle(h) ? "True" : "", e = "";
    try { m.Invoke(canal, a); } catch (System.Reflection.TargetInvocationException x) { e = x.InnerException.Message; }
    if (como == 2) for (int i = 0; i < 5000; i++) if (CreateEvent(IntPtr.Zero, true, false, null) == h) break;
    return r + "|" + e;
}
'@
$c = New-Object McKayCarScan.CanalSerie($Puerto, 115200)
$c.Abrir()
# Windows no deja sacar el puerto virtual mientras se usa: se lo corta por debajo, como si ya no estuviera
$fl = [McKayCarScan.CanalSerie].GetField('sp', 'Instance,NonPublic').GetValue($c).BaseStream
$mango = $fl.GetType().GetField('_handle', 'Instance,NonPublic').GetValue($fl).DangerousGetHandle(); $fl = $null
$n = 0; $err = ''; $cortado = $false; $fin = (Get-Date).AddSeconds(8); $corte = (Get-Date).AddSeconds(2)
while ((Get-Date) -lt $fin -and -not $err) {
    if (-not $cortado -and (Get-Date) -gt $corte) { if ($Justo) { $z = [P.K]::CortarJusto($mango, $c, $Justo).Split('|'); $cortado = $z[0]; $err = $z[1]; if ($err) { continue } } else { $cortado = [P.K]::Cortar($mango) } }
    try { $c.Escribir("ATI`r"); if ($c.LeerHastaPrompt(500)) { $n++ } } catch { $err = $_.Exception.GetBaseException().Message }
}
Write-Host "CONTESTADOS $n CORTADO $cortado ERROR $err"
Write-Host 'VA A CERRAR'; $c.Dispose(); $c = $null; Write-Host 'CERRADO'
foreach ($i in 1..5) { [GC]::Collect(); [GC]::WaitForPendingFinalizers(); Start-Sleep -Milliseconds 400 }
Write-Host 'SIGUE VIVA'
$c = New-Object McKayCarScan.CanalSerie($Puerto, 115200)
$c.Abrir(); $c.Escribir("ATI`r"); if ($c.LeerHastaPrompt(1500)) { Write-Host 'VUELVE A CONECTAR' }; $c.Dispose()
exit 0

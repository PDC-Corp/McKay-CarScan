#requires -version 5.1
# MCKAY CARSCAN - Se corta el puerto COM mientras la app habla (como al desenchufar el USB) y se mira que no se cierre sola
# Copyright (c) 2026 PDC. Licencia GPL-3.0. Lo llama ci\Probar.ps1 en otro proceso: si algo lo cierra de golpe, se ve en el código de salida.
param([string]$Puerto = 'COM21')
$app = Join-Path (Split-Path $PSScriptRoot -Parent) 'app'
Add-Type -AssemblyName PresentationFramework, PresentationCore, WindowsBase, System.Xaml
$refs = @('System.dll', [System.Windows.Window].Assembly.Location, [System.Windows.Media.Brush].Assembly.Location, [System.Windows.DependencyObject].Assembly.Location, [System.Xaml.XamlSchemaContext].Assembly.Location)
Add-Type -Path @(Get-ChildItem (Join-Path $app 'core\*.cs') | ForEach-Object FullName) -ReferencedAssemblies $refs -IgnoreWarnings
Add-Type -Name K -Namespace P -MemberDefinition '[DllImport("kernel32.dll", SetLastError = true)] public static extern bool CloseHandle(IntPtr h);'
$c = New-Object McKayCarScan.CanalSerie($Puerto, 115200)
$c.Abrir()
# Windows no deja sacar el puerto virtual mientras se usa: se lo corta por debajo, como si ya no estuviera
$fl = [McKayCarScan.CanalSerie].GetField('sp', 'Instance,NonPublic').GetValue($c).BaseStream
$mango = $fl.GetType().GetField('_handle', 'Instance,NonPublic').GetValue($fl).DangerousGetHandle(); $fl = $null
$n = 0; $err = ''; $cortado = $false; $fin = (Get-Date).AddSeconds(8); $corte = (Get-Date).AddSeconds(2)
while ((Get-Date) -lt $fin -and -not $err) {
    if (-not $cortado -and (Get-Date) -gt $corte) { $cortado = [P.K]::CloseHandle($mango) }
    try { $c.Escribir("ATI`r"); if ($c.LeerHastaPrompt(500)) { $n++ } } catch { $err = $_.Exception.GetBaseException().Message }
}
Write-Host "CONTESTADOS $n CORTADO $cortado ERROR $err"
$c.Dispose(); $c = $null
foreach ($i in 1..5) { [GC]::Collect(); [GC]::WaitForPendingFinalizers(); Start-Sleep -Milliseconds 400 }
Write-Host 'SIGUE VIVA'
$c = New-Object McKayCarScan.CanalSerie($Puerto, 115200)
$c.Abrir(); $c.Escribir("ATI`r"); if ($c.LeerHastaPrompt(1500)) { Write-Host 'VUELVE A CONECTAR' }; $c.Dispose()
exit 0

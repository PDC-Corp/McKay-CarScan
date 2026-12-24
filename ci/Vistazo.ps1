# MCKAY CARSCAN - Un vistazo rápido al diseño: arma el paquete, compila y saca capturas de cada pantalla, sin correr todas las pruebas
# Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE).
# En GitHub corre cuando el mensaje del cambio dice [vistazo]. En una compu con Windows: powershell -File ci\Vistazo.ps1
$ErrorActionPreference = 'Stop'
$raiz = Split-Path $PSScriptRoot -Parent; $app = Join-Path $raiz 'app'; $dist = Join-Path $raiz 'dist'
New-Item -ItemType Directory (Join-Path $dist 'capturas') -Force | Out-Null
$paquete = Join-Path $dist 'McKay CarScan'; if (-not (Test-Path $paquete)) { Copy-Item $app $paquete -Recurse }
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
& $csc /nologo /target:winexe "/win32icon:$app\McKayCarScan.ico" /r:System.Windows.Forms.dll /r:System.Drawing.dll "/out:$paquete\McKay CarScan.exe" "$raiz\lanzador\McKayCarScan.cs"
if ($LASTEXITCODE) { exit 1 }
$env:CARSCAN_CAPTURAS = Join-Path $dist 'capturas'; $env:CARSCAN_VISTAZO = Join-Path $PSScriptRoot 'Escenas.ps1'
$p = Start-Process powershell.exe -ArgumentList "-NoProfile -ExecutionPolicy Bypass -Sta -File `"$paquete\McKayCarScan.ps1`" -Prueba" -NoNewWindow -PassThru -Wait
Write-Host "La ventana salió con $($p.ExitCode)"
# La pantalla de carga, como se ve al abrir la app
Add-Type -AssemblyName System.Drawing, System.Windows.Forms
$exe = Start-Process -FilePath (Join-Path $paquete 'McKay CarScan.exe') -PassThru
foreach ($n in 1..3) {
    Start-Sleep -Milliseconds 1100
    $z = [System.Windows.Forms.Screen]::PrimaryScreen.Bounds; $b = New-Object System.Drawing.Bitmap $z.Width, $z.Height; $g = [System.Drawing.Graphics]::FromImage($b); $g.CopyFromScreen(0, 0, 0, 0, $b.Size); $g.Dispose(); $b.Save((Join-Path $dist "capturas\carga-$n.png")); $b.Dispose()
}
& taskkill.exe /PID $exe.Id /T /F | Out-Null
exit $p.ExitCode

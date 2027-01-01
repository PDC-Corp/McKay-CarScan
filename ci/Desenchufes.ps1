#requires -version 5.1
# MCKAY CARSCAN - Repite muchas veces la prueba del desenchufe (ci\Desenchufe.ps1) y, si una sale mal, muestra qué anotó Windows
# Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE).
# En GitHub corre cuando el mensaje del cambio dice [desenchufe]. Las primeras compilan todo, como en la prueba completa; las demás usan lo ya compilado, y escriben justo cuando se corta: así se cerraba 6 de 40 veces antes de la 0.40.
param([int]$Compilando = 3, [int]$Veces = 85)
$ErrorActionPreference = 'Stop'
$app = Join-Path (Split-Path $PSScriptRoot -Parent) 'app'; $dll = Join-Path $env:TEMP 'carscan-desenchufes.dll'
Add-Type -AssemblyName PresentationFramework, PresentationCore, WindowsBase, System.Xaml, System.IO.Compression
$refs = @('System.dll', [System.Windows.Window].Assembly.Location, [System.Windows.Media.Brush].Assembly.Location, [System.Windows.DependencyObject].Assembly.Location, [System.Xaml.XamlSchemaContext].Assembly.Location, [System.IO.Compression.ZipArchive].Assembly.Location)
Add-Type -Path (@(Get-ChildItem (Join-Path $app 'core\*.cs') | ForEach-Object FullName) + (Join-Path $PSScriptRoot 'Falsos.cs')) -ReferencedAssemblies $refs -IgnoreWarnings -OutputAssembly $dll -OutputType Library
Add-Type -Path $dll
[McKayCarScan.CodigosDb]::Cargar((Join-Path $app 'datos'))
$ErrorActionPreference = 'Continue'
& (Join-Path $PSScriptRoot 'CableVirtual.ps1') | Out-Host
$elm = New-Object McKayCarScan.ElmEnPuerto('COM22', 'fallas')
$mal = 0
foreach ($vez in 1..$Veces) {
    $sal = Join-Path $env:TEMP "carscan-desenchufes-$vez.txt"; $desde = Get-Date; $con = if ($vez -gt $Compilando) { " -Dll `"$dll`" -Justo 2" } else { '' }
    $p = Start-Process powershell.exe -ArgumentList "-NoProfile -ExecutionPolicy Bypass -Sta -File `"$(Join-Path $PSScriptRoot 'Desenchufe.ps1')`"$con" -RedirectStandardOutput $sal -RedirectStandardError "$sal.err" -PassThru
    $mango = $p.Handle; if (-not $p.WaitForExit(120000)) { $p.Kill() }
    $dijo = (Get-Content $sal, "$sal.err" -ErrorAction SilentlyContinue) -join ' '
    $bien = $p.ExitCode -eq 0 -and $dijo -match 'CONTESTADOS [1-9]\d* CORTADO True ERROR \S' -and $dijo -match 'SIGUE VIVA.*VUELVE A CONECTAR'
    Write-Host "$(if ($bien) { '  OK ' } else { '  MAL' }) vez $vez, salida $($p.ExitCode), $([int]((Get-Date) - $desde).TotalSeconds) s: $dijo"
    if ($bien) { continue }
    $mal++; Start-Sleep 3
    Get-WinEvent -FilterHashtable @{ LogName = 'Application'; StartTime = $desde } -ErrorAction SilentlyContinue | ForEach-Object { Write-Host "      [$($_.ProviderName) $($_.Id)] $($_.Message)" }
}
$elm.Dispose(); Write-Host "== $mal de $Veces salieron mal"
exit ([int]($mal -gt 0))

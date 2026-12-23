#requires -version 5.1
# MCKAY CARSCAN - Desenchufa de verdad (apaga el puerto en Windows) mientras la app habla, y mira que no se cierre sola
# Copyright (c) 2026 PDC. Licencia GPL-3.0. Solo para la máquina descartable de las pruebas.
param([string]$Rol = '')
if (-not $env:GITHUB_ACTIONS) { Write-Host 'Solo para GitHub Actions'; return }
$app = Join-Path (Split-Path $PSScriptRoot -Parent) 'app'
if ($Rol -eq 'app') {
    # Otro proceso, como el de la app: si algo lo cierra de golpe, se ve en el código de salida
    Add-Type -AssemblyName PresentationFramework, PresentationCore, WindowsBase, System.Xaml
    $refs = @('System.dll', [System.Windows.Window].Assembly.Location, [System.Windows.Media.Brush].Assembly.Location, [System.Windows.DependencyObject].Assembly.Location, [System.Xaml.XamlSchemaContext].Assembly.Location)
    Add-Type -Path @(Get-ChildItem (Join-Path $app 'core\*.cs') | ForEach-Object FullName) -ReferencedAssemblies $refs -IgnoreWarnings
    $c = New-Object McKayCarScan.CanalSerie('COM21', 115200)
    $c.Abrir(); Write-Host 'ABIERTO'
    $sp = [McKayCarScan.CanalSerie].GetField('sp', 'Instance,NonPublic').GetValue($c)
    $n = 0; $err = ''
    $fin = (Get-Date).AddSeconds(25)
    while ((Get-Date) -lt $fin) { try { $c.Escribir("ATI`r"); [void]$c.LeerHastaPrompt(300); $n++ } catch { $err = $_.Exception.GetBaseException().GetType().Name + ': ' + $_.Exception.GetBaseException().Message; break } }
    Write-Host "PEDIDOS $n ERROR $err"
    Write-Host "VIGILANTE FRENADO $([McKayCarScan.CanalSerie]::FrenarVigilante($sp))"; $sp = $null
    $sw = [Diagnostics.Stopwatch]::StartNew(); $c.Dispose(); $c = $null
    Write-Host "CERRADO en $($sw.ElapsedMilliseconds) ms"
    foreach ($i in 1..6) { [GC]::Collect(); [GC]::WaitForPendingFinalizers(); Start-Sleep -Milliseconds 500 }
    Write-Host 'SIGUE VIVA'
    Start-Sleep 12
    $c = New-Object McKayCarScan.CanalSerie('COM21', 115200)
    try { $c.Abrir(); Write-Host 'REABRE'; $c.Dispose() } catch { Write-Host "NO REABRE $($_.Exception.GetBaseException().Message)" }
    exit 0
}
$ErrorActionPreference = 'Continue'
& (Join-Path $PSScriptRoot 'CableVirtual.ps1') | Out-Host
Get-PnpDevice -PresentOnly -ErrorAction SilentlyContinue | Where-Object { $_.InstanceId -like '*COM0COM*' -or $_.FriendlyName -like '*com0com*' } | Format-Table Status, Class, FriendlyName, InstanceId -AutoSize | Out-String -Width 200 | Write-Host
foreach ($modo in 'apagar', 'sacar', 'todo') {
    Write-Host "===== $modo"
    $sal = Join-Path $env:TEMP "d-$modo.txt"
    $p = Start-Process powershell.exe -ArgumentList "-NoProfile -ExecutionPolicy Bypass -Sta -File `"$PSCommandPath`" -Rol app" -RedirectStandardOutput $sal -RedirectStandardError "$sal.err" -PassThru
    $h = $p.Handle
    $fin = (Get-Date).AddSeconds(90); while ((Get-Date) -lt $fin -and -not ((Get-Content $sal -ErrorAction SilentlyContinue) -match 'ABIERTO')) { Start-Sleep -Milliseconds 300 }
    Start-Sleep 3
    $dev = Get-PnpDevice -PresentOnly | Where-Object { $_.InstanceId -like $(if ($modo -eq 'todo') { 'ROOT\COM0COM*' } else { '*CNCA0*' }) } | Select-Object -First 1
    Write-Host "Dispositivo: $($dev.InstanceId)"
    if ($modo -eq 'apagar') { & pnputil.exe /disable-device "$($dev.InstanceId)" /force | Out-Host } else { & pnputil.exe /remove-device "$($dev.InstanceId)" /force | Out-Host }
    Start-Sleep 8
    if ($modo -eq 'apagar') { & pnputil.exe /enable-device "$($dev.InstanceId)" | Out-Host } else { & pnputil.exe /scan-devices | Out-Host }
    if (-not $p.WaitForExit(90000)) { Write-Host 'COLGADA'; $p.Kill() }
    Write-Host "Código de salida: $($p.ExitCode)"
    Get-Content $sal, "$sal.err" -ErrorAction SilentlyContinue | ForEach-Object { Write-Host "   | $_" }
    Get-WinEvent -FilterHashtable @{ LogName = 'Application'; StartTime = (Get-Date).AddMinutes(-3) } -ErrorAction SilentlyContinue | Where-Object { $_.ProviderName -in '.NET Runtime', 'Application Error' } | Select-Object -First 2 | ForEach-Object { Write-Host "   EVENTO $($_.ProviderName): $($_.Message.Substring(0, [Math]::Min(900, $_.Message.Length)))" }
}

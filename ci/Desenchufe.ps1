#requires -version 5.1
# MCKAY CARSCAN - Desenchufa de verdad (apaga el puerto en Windows) mientras la app habla, y mira que no se cierre sola
# Copyright (c) 2026 PDC. Licencia GPL-3.0. Solo para la máquina descartable de las pruebas.
param([string]$Rol = '')
if (-not $env:GITHUB_ACTIONS) { Write-Host 'Solo para GitHub Actions'; return }
$app = Join-Path (Split-Path $PSScriptRoot -Parent) 'app'
if ($Rol -eq 'elm') {
    # La otra punta del cable: un adaptador que contesta siempre lo mismo
    $s = New-Object System.IO.Ports.SerialPort 'COM22', 115200; $s.ReadTimeout = 100; $s.WriteTimeout = 500; $s.Open()
    while ($true) { try { if ($s.ReadExisting().Contains("`r")) { $s.Write("ELM327 v1.5`r`r>") } else { Start-Sleep -Milliseconds 5 } } catch { Start-Sleep -Milliseconds 200; try { if (-not $s.IsOpen) { $s.Open() } } catch { } } }
}
if ($Rol -in 'app', 'viejo') {
    # Otro proceso, como el de la app: si algo lo cierra de golpe, se ve en el código de salida
    Add-Type -AssemblyName PresentationFramework, PresentationCore, WindowsBase, System.Xaml
    $refs = @('System.dll', [System.Windows.Window].Assembly.Location, [System.Windows.Media.Brush].Assembly.Location, [System.Windows.DependencyObject].Assembly.Location, [System.Xaml.XamlSchemaContext].Assembly.Location)
    Add-Type -Path @(Get-ChildItem (Join-Path $app 'core\*.cs') | ForEach-Object FullName) -ReferencedAssemblies $refs -IgnoreWarnings
    $campo = [McKayCarScan.CanalSerie].GetField('roto', 'Instance,NonPublic'); $campoSp = [McKayCarScan.CanalSerie].GetField('sp', 'Instance,NonPublic')
    $c = New-Object McKayCarScan.CanalSerie('COM21', 115200)
    $c.Abrir()
    if ($Rol -eq 'viejo') { [GC]::ReRegisterForFinalize($campoSp.GetValue($c).BaseStream) }
    Write-Host 'ABIERTO'
    $n = 0; $err = ''
    # Windows no deja sacar el puerto virtual mientras se usa: se le corta el puerto por debajo, como si ya no estuviera
    Add-Type -Name K -Namespace P -MemberDefinition '[DllImport("kernel32.dll", SetLastError = true)] public static extern bool CloseHandle(IntPtr h);'
    $fl = $campoSp.GetValue($c).BaseStream; $mango = $fl.GetType().GetField('_handle', 'Instance,NonPublic').GetValue($fl).DangerousGetHandle(); $fl = $null
    $fin = (Get-Date).AddSeconds(10); $corte = (Get-Date).AddSeconds(3); $cortado = $false
    while ((Get-Date) -lt $fin) { if (-not $cortado -and (Get-Date) -gt $corte) { $cortado = $true; Write-Host "CORTADO $([P.K]::CloseHandle($mango))" }; try { $c.Escribir("ATI`r"); $r = $c.LeerHastaPrompt(300); if ($r -like 'ELM327*') { $n++ } } catch { $err = $_.Exception.GetBaseException().GetType().Name + ': ' + $_.Exception.GetBaseException().Message; break } }
    Write-Host "CONTESTADOS $n ERROR $err"
    if ($Rol -eq 'viejo') { $campo.SetValue($c, $false) } else { Write-Host "ROTO $($campo.GetValue($c))" }
    $sw = [Diagnostics.Stopwatch]::StartNew(); $c.Dispose(); $c = $null
    Write-Host "CERRADO en $($sw.ElapsedMilliseconds) ms"
    foreach ($i in 1..6) { [GC]::Collect(); [GC]::WaitForPendingFinalizers(); Start-Sleep -Milliseconds 500 }
    Write-Host 'SIGUE VIVA'
    Start-Sleep 12
    $c = New-Object McKayCarScan.CanalSerie('COM21', 115200)
    try { $c.Abrir(); $c.Escribir("ATI`r"); Write-Host "REABRE $($c.LeerHastaPrompt(1000).Trim())"; $c.Dispose() } catch { Write-Host "NO REABRE $($_.Exception.GetBaseException().Message)" }
    exit 0
}
$ErrorActionPreference = 'Continue'
& (Join-Path $PSScriptRoot 'CableVirtual.ps1') | Out-Host
$elm = Start-Process powershell.exe -ArgumentList "-NoProfile -ExecutionPolicy Bypass -File `"$PSCommandPath`" -Rol elm" -PassThru
foreach ($que in 'viejo', 'app') { foreach ($modo in 1, 2, 3) {
    Write-Host "===== $que $modo"
    $sal = Join-Path $env:TEMP "d-$que-$modo.txt"
    $desde = Get-Date
    $p = Start-Process powershell.exe -ArgumentList "-NoProfile -ExecutionPolicy Bypass -Sta -File `"$PSCommandPath`" -Rol $que" -RedirectStandardOutput $sal -RedirectStandardError "$sal.err" -PassThru
    $h = $p.Handle
    $fin = (Get-Date).AddSeconds(90); while ((Get-Date) -lt $fin -and -not ((Get-Content $sal -ErrorAction SilentlyContinue) -match 'ABIERTO')) { Start-Sleep -Milliseconds 300 }
    if (-not $p.WaitForExit(90000)) { Write-Host 'COLGADA'; $p.Kill() }
    Write-Host "Código de salida: $($p.ExitCode)"
    Get-Content $sal, "$sal.err" -ErrorAction SilentlyContinue | ForEach-Object { Write-Host "   | $_" }
    Get-WinEvent -FilterHashtable @{ LogName = 'Application'; StartTime = $desde } -ErrorAction SilentlyContinue | Where-Object { $_.ProviderName -in '.NET Runtime', 'Application Error' } | Select-Object -First 2 | ForEach-Object { Write-Host "   EVENTO $($_.ProviderName): $($_.Message.Substring(0, [Math]::Min(700, $_.Message.Length)))" }
} }
$elm.Kill()

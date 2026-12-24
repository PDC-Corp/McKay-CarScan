#requires -version 5.1
<#
    MCKAY CARSCAN - pone la versión nueva en lugar de la anterior
    -------------------------------------------------------------
    Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE).
    Lo llama la app cuando se toca «Actualizar». Corre aparte, con la app cerrada.
    Solo toca los archivos de la app (los de archivos.txt): lo que haya de más en la carpeta queda como está.
    Antes de cambiar nada guarda una copia. Si algo falla, vuelve a poner todo como estaba.
#>
param([string]$Destino, [string]$Nueva, [string]$Respaldo, [string]$Aviso, [string]$Esperar = '', [int]$Espera = 60, [switch]$Abrir)
$ErrorActionPreference = 'Stop'

function Get-Lista([string]$Carpeta) {
    $r = [ordered]@{}
    foreach ($l in [IO.File]::ReadAllLines((Join-Path $Carpeta 'archivos.txt'), [Text.Encoding]::UTF8)) {
        $p = $l.Split("`t"); if ($p.Count -ne 2) { continue }
        if ($p[1] -match '(^|/)\.\.?(/|$)' -or $p[1] -match '^/|:') { throw 'la lista de archivos no se entiende' }
        $r[$p[1]] = $p[0]
    }
    if (-not $r.Count) { throw 'la lista de archivos está vacía' }
    $r
}
function Get-Huella([string]$Archivo) { (Get-FileHash -LiteralPath $Archivo -Algorithm SHA256).Hash.ToLowerInvariant() }
# El antivirus puede tener un archivo abierto un momento: se prueba varias veces
function Invoke-Insistir([string]$Cual, [scriptblock]$Que) {
    for ($i = 1; ; $i++) {
        try { & $Que; return } catch {
            if ($i -lt 8) { Start-Sleep -Milliseconds 350; continue }
            $e = $_.Exception; while ($e -is [System.Management.Automation.RuntimeException] -and $e.InnerException) { $e = $e.InnerException }
            $n = [IO.Path]::GetFileName($Cual)
            if ($e -is [UnauthorizedAccessException]) { throw "Windows no dejó cambiar el archivo $n" }
            if ($e -is [IO.IOException] -and ($e.HResult -band 0xFFFF) -in 32, 33) { throw "otro programa está usando el archivo $n" }
            if ($e -is [IO.IOException] -and ($e.HResult -band 0xFFFF) -in 39, 112) { throw 'no hay lugar en el disco' }
            throw
        }
    }
}
function Copy-Uno([string]$De, [string]$A) {
    [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($A))
    Invoke-Insistir $A { [IO.File]::Copy($De, $A, $true) }
}
function Remove-Uno([string]$Cual) { if ([IO.File]::Exists($Cual)) { Invoke-Insistir $Cual { [IO.File]::Delete($Cual) } } }

$mal = ''; $antes = ''; $ahora = ''; $toco = $false
try {
    # Esperar a que la app se cierre del todo
    $hasta = (Get-Date).AddSeconds($Espera)
    foreach ($n in $Esperar.Split(',') | Where-Object { $_ -match '^\d+$' }) {
        while ((Get-Process -Id ([int]$n) -ErrorAction SilentlyContinue) -and (Get-Date) -lt $hasta) { Start-Sleep -Milliseconds 200 }
        if (Get-Process -Id ([int]$n) -ErrorAction SilentlyContinue) { throw 'la app no se terminó de cerrar' }
    }
    $antes = [IO.File]::ReadAllText((Join-Path $Destino 'version.txt')).Trim(); $ahora = [IO.File]::ReadAllText((Join-Path $Nueva 'version.txt')).Trim()
    $viejos = Get-Lista $Destino; $nuevos = Get-Lista $Nueva
    # La copia de lo que hay, entera, antes de tocar nada
    if ([IO.Directory]::Exists($Respaldo)) { [IO.Directory]::Delete($Respaldo, $true) }
    $guardados = @(foreach ($r in @($viejos.Keys) + @($nuevos.Keys) + 'archivos.txt' | Select-Object -Unique) { if ([IO.File]::Exists((Join-Path $Destino $r))) { Copy-Uno (Join-Path $Destino $r) (Join-Path $Respaldo $r); $r } })
    $toco = $true
    foreach ($r in $nuevos.Keys) { $a = Join-Path $Destino $r; if (-not [IO.File]::Exists($a) -or (Get-Huella $a) -ne $nuevos[$r]) { Copy-Uno (Join-Path $Nueva $r) $a } }
    foreach ($r in $viejos.Keys) { if (-not $nuevos.Contains($r)) { Remove-Uno (Join-Path $Destino $r) } }
    Copy-Uno (Join-Path $Nueva 'archivos.txt') (Join-Path $Destino 'archivos.txt')
    foreach ($r in $nuevos.Keys) { if ((Get-Huella (Join-Path $Destino $r)) -ne $nuevos[$r]) { throw "no quedó bien $r" } }
} catch {
    $mal = "$($_.Exception.InnerException.Message)"; if (-not $mal) { $mal = "$($_.Exception.Message)" }
    if ($toco) {
        $sueltos = 0
        foreach ($r in @($nuevos.Keys)) { if ($guardados -notcontains $r) { try { Remove-Uno (Join-Path $Destino $r) } catch { $sueltos++ } } }
        foreach ($r in $guardados) { try { if (-not [IO.File]::Exists((Join-Path $Destino $r)) -or (Get-Huella (Join-Path $Destino $r)) -ne (Get-Huella (Join-Path $Respaldo $r))) { Copy-Uno (Join-Path $Respaldo $r) (Join-Path $Destino $r) } } catch { $sueltos++ } }
        if ($sueltos) { $mal += " (y $sueltos archivos no se pudieron volver atrás: la copia está en $Respaldo)" }
    }
}
$mal = ($mal -replace '\s+', ' ').Trim().TrimEnd('.')
[IO.File]::WriteAllText($Aviso, $(if ($mal) { "mal`t$antes`t$ahora`t$mal" } else { "bien`t$antes`t$ahora`t" }), (New-Object Text.UTF8Encoding($false)))
try { [IO.Directory]::Delete($Nueva, $true) } catch { }
if ($Abrir) { Start-Process -FilePath (Join-Path $Destino 'McKay CarScan.exe') -WorkingDirectory $Destino }
exit $(if ($mal) { 1 } else { 0 })

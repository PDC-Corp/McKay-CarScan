# MCKAY CARSCAN - Los dos archivos que hacen falta para que la app se actualice sola
# Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE). No va en el .zip.

function Get-HuellaDe([string]$Archivo) { (Get-FileHash -LiteralPath $Archivo -Algorithm SHA256).Hash.ToLowerInvariant() }
# archivos.txt, adentro del paquete: qué archivos son de la app y cómo tienen que ser. Lo que no está acá, el instalador no lo toca
function Write-Lista([string]$Paquete) {
    $raizP = (Get-Item -LiteralPath $Paquete).FullName.TrimEnd('\')
    $l = @(Get-ChildItem -LiteralPath $raizP -Recurse -File | Where-Object { $_.Name -ne 'archivos.txt' -and $_.FullName -notlike '*\autos-ci\*' } | ForEach-Object { "$(Get-HuellaDe $_.FullName)`t$($_.FullName.Substring($raizP.Length + 1).Replace('\', '/'))" } | Sort-Object { $_.Split("`t")[1] })
    [IO.File]::WriteAllText((Join-Path $raizP 'archivos.txt'), ($l -join "`n") + "`n", (New-Object Text.UTF8Encoding($false)))
}
# actualizacion.txt, al lado del .zip en GitHub: qué versión es, cuánto pesa, su huella y qué trae
function Write-AvisoDeVersion([string]$Zip, [string]$Version, [string[]]$Novedades, [string]$Salida) {
    $l = @('McKay CarScan', "version`t$Version", "zip`t$([IO.Path]::GetFileName($Zip))", "tamano`t$((Get-Item -LiteralPath $Zip).Length)", "sha256`t$(Get-HuellaDe $Zip)") + @($Novedades | ForEach-Object { "novedad`t$_" })
    [IO.File]::WriteAllText($Salida, ($l -join "`n") + "`n", (New-Object Text.UTF8Encoding($false)))
}
# NOVEDADES.txt: la primera línea es la versión; después, una novedad por línea
function Get-Novedades([string]$Archivo, [string]$Version) {
    $l = @([IO.File]::ReadAllLines($Archivo, [Text.Encoding]::UTF8) | Where-Object { $_.Trim() })
    if ($l[0].Trim() -ne $Version) { throw "NOVEDADES.txt es de la $($l[0]) y la app es la $Version" }
    @($l | Select-Object -Skip 1 | ForEach-Object { $_.Trim().TrimStart('-', ' ') })
}

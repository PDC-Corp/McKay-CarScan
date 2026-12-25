# MCKAY CARSCAN - Prueba de actualizar la app, con un servidor en la misma compu en lugar de GitHub
# Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE). La llama Probar.ps1; no va en el .zip.
$AC = [McKayCarScan.Actualizador]
$srv = Join-Path $dist 'servidor'; Remove-Item $srv -Recurse -Force -ErrorAction SilentlyContinue
New-Item -ItemType Directory (Join-Path $srv 'latest\download'), (Join-Path $srv 'download\v99.0.0') -Force | Out-Null
# La «versión nueva»: la misma, con otro número y un archivo más
$obra = Join-Path $env:TEMP 'carscan-nueva'; Remove-Item $obra -Recurse -Force -ErrorAction SilentlyContinue
$np = Join-Path $obra 'McKay CarScan'; New-Item -ItemType Directory $obra -Force | Out-Null; Copy-Item $paquete $np -Recurse
[IO.File]::WriteAllText((Join-Path $np 'version.txt'), '99.0.0'); [IO.File]::WriteAllText((Join-Path $np 'datos\recien-llegado.txt'), 'nuevo'); Write-Lista $np
$nz = Join-Path $srv 'download\v99.0.0\McKay-CarScan-99.0.0.zip'; Compress-Archive -Path $np -DestinationPath $nz -Force
$avisoSrv = Join-Path $srv 'latest\download\actualizacion.txt'
Write-AvisoDeVersion $nz '99.0.0' @('Una novedad de prueba, con ñ y tildes: avisó', 'Otra más') $avisoSrv
$avisoBueno = [IO.File]::ReadAllText($avisoSrv); $zipBueno = [IO.File]::ReadAllBytes($nz)
$esc0 = New-Object System.Net.Sockets.TcpListener ([Net.IPAddress]::Loopback), 0; $esc0.Start(); $puerto = $esc0.LocalEndpoint.Port; $esc0.Stop()
$script:Servidor = Start-Process python -ArgumentList "-m http.server $puerto --bind 127.0.0.1 --directory `"$srv`"" -WindowStyle Hidden -PassThru
for ($i = 0; $i -lt 40; $i++) { try { (New-Object System.Net.Sockets.TcpClient).Connect('127.0.0.1', $puerto); break } catch { Start-Sleep -Milliseconds 250 } }
$env:CARSCAN_ACTUALIZAR = "http://127.0.0.1:$puerto/"

function Invoke-Buscar([string]$Actual) { $t = $AC::Buscar($Actual); $t.Esperar(60000); $t }
$cAct = Join-Path $env:TEMP 'carscan actualización (ñ)'; Remove-Item -LiteralPath $cAct -Recurse -Force -ErrorAction SilentlyContinue
Test-Que ($AC::Publicadas -eq 'https://github.com/PDC-Corp/McKay-CarScan/releases/' -and $AC::Base -eq $AC::Publicadas) 'La app busca solo en las versiones publicadas de su GitHub'
$AC::Base = $env:CARSCAN_ACTUALIZAR
$t = Invoke-Buscar '0.14.0'; $VNueva = $t.Resultado
Test-Que (-not $t.Error -and $VNueva.EsNueva -and $VNueva.Numero -eq '99.0.0' -and $VNueva.Novedades.Count -eq 2 -and $VNueva.Novedades[0] -like '*ñ y tildes: avisó') "Encuentra la versión nueva: $($VNueva.Numero), $($VNueva.Pesa). $($t.Error)"
foreach ($x in '99.0.0', '99.0.1', '100.0.0') { Test-Que (-not (Invoke-Buscar $x).Resultado.EsNueva) "Con la $x no ofrece bajar la 99.0.0" }
Test-Que ((Invoke-Buscar '98.12.0').Resultado.EsNueva) 'Compara los números de versión como números'
foreach ($x in @('<html>', 'no se entiende'), @($avisoBueno.Replace('99.0.0.zip', '..\malo.zip'), 'incompleto'), @(($avisoBueno -replace 'sha256\t\w+', "sha256`tabc"), 'incompleto'), @(($avisoBueno -replace 'version\t99.0.0', "version`tmañana"), 'incompleto')) {
    [IO.File]::WriteAllText($avisoSrv, $x[0]); $t = Invoke-Buscar '0.14.0'; Test-Que ($t.Error -like "*$($x[1])*") "Un aviso roto no se usa: $($t.Error)"
}
[IO.File]::WriteAllText($avisoSrv, $avisoBueno)
$AC::Base = $env:CARSCAN_ACTUALIZAR + 'nada/'; $t = Invoke-Buscar '0.14.0'; Test-Que (-not $t.Error -and $null -eq $t.Resultado) 'Si no hay ninguna publicada, lo dice y no es un error'
$AC::Base = 'http://127.0.0.1:9/'; $t = Invoke-Buscar '0.14.0'; Test-Que ($t.Error -like '*internet*') "Sin conexión: $($t.Error)"
foreach ($x in 'http://github.com/PDC-Corp/McKay-CarScan/releases/', 'https://github.com.ejemplo.com/', 'https://ejemplo.com/') { $AC::Base = $x; $t = Invoke-Buscar '0.14.0'; Test-Que ($t.Error -like '*no es de GitHub*') "No baja de $x" }
$AC::Base = $env:CARSCAN_ACTUALIZAR

function Invoke-Bajar { $t = $AC::Bajar($VNueva, $cAct); $t.Esperar(180000); $t }
$t = Invoke-Bajar; Test-Que (-not $t.Error -and $AC::Controlar([string]$t.Resultado, '99.0.0') -eq '' -and -not (Test-Path -LiteralPath (Join-Path $cAct 'nueva.zip'))) "Baja, comprueba y descomprime $($t.Error)"
$b = [byte[]]$zipBueno.Clone(); $b[[int]($b.Length / 2)] = $b[[int]($b.Length / 2)] -bxor 255; [IO.File]::WriteAllBytes($nz, $b)
$t = Invoke-Bajar; Test-Que ($t.Error -like '*dañada*' -and -not (Test-Path -LiteralPath (Join-Path $cAct 'nueva'))) "Un solo byte cambiado: $($t.Error)"
[IO.File]::WriteAllBytes($nz, [byte[]]($zipBueno[0..99999])); $t = Invoke-Bajar; Test-Que ($t.Error -like '*se cortó*') "Cortada: $($t.Error)"
[IO.File]::WriteAllBytes($nz, $zipBueno); $fs = [IO.File]::Open($nz, 'Append'); $fs.Write($zipBueno, 0, 100); $fs.Dispose(); $t = Invoke-Bajar; Test-Que ($t.Error -like '*no es la que tenía que ser*') "Más larga: $($t.Error)"
for ($i = 0; (Test-Path $nz) -and $i -lt 40; $i++) { try { Remove-Item $nz -ErrorAction Stop } catch { Start-Sleep -Milliseconds 250 } }   # el servidor de la prueba a veces todavía lo tiene abierto
$t = Invoke-Bajar; Test-Que ($t.Error -like '*ya no está*') "La sacaron: $($t.Error)"
# Un .zip con la huella bien pero con algo raro adentro
Add-Type -AssemblyName System.IO.Compression.FileSystem
foreach ($x in @('McKay CarScan/../../afuera.txt', 'dañada'), @('otra carpeta/a.txt', 'dañada'), @('McKay CarScan/C:/a.txt', 'dañada'), @('McKay CarScan/version.txt', 'archivos.txt')) {
    $m = Join-Path $env:TEMP 'carscan-malo.zip'; Remove-Item $m -ErrorAction SilentlyContinue
    $z = [IO.Compression.ZipFile]::Open($m, 'Create'); $w = New-Object IO.StreamWriter $z.CreateEntry($x[0]).Open(); $w.Write('x'); $w.Dispose(); $z.Dispose()
    Copy-Item $m $nz -Force; $vm = New-Object McKayCarScan.VersionNueva; $vm.Numero = '99.0.0'; $vm.Zip = $VNueva.Zip; $vm.Sha256 = $AC::Huella($m); $vm.Tamano = (Get-Item $m).Length
    $t = $AC::Bajar($vm, $cAct); $t.Esperar(60000); Test-Que ($t.Error -like "*$($x[1])*" -and -not (Test-Path -LiteralPath (Join-Path $env:TEMP 'afuera.txt')) -and -not (Test-Path -LiteralPath (Join-Path $cAct 'nueva'))) "Con «$($x[0])» adentro: $($t.Error)"
}
[IO.File]::WriteAllBytes($nz, $zipBueno)

Write-Host '      El instalador'
function New-Instalada([string]$Donde) {
    Remove-Item -LiteralPath $Donde -Recurse -Force -ErrorAction SilentlyContinue; Copy-Item -LiteralPath $paquete $Donde -Recurse
    [IO.File]::WriteAllText((Join-Path $Donde 'core\Viejo.cs'), '// de una versión anterior'); Write-Lista $Donde
    New-Item -ItemType Directory (Join-Path $Donde 'datos\autos-ci') -Force | Out-Null
    [IO.File]::WriteAllText((Join-Path $Donde 'datos\autos-ci\ci-foto.jpg'), 'foto'); [IO.File]::WriteAllText((Join-Path $Donde 'mis notas.txt'), 'mío')
}
function Get-Mapa([string]$Donde) { $m = @{}; Get-ChildItem -LiteralPath $Donde -Recurse -File | ForEach-Object { $m[$_.FullName.Substring($Donde.Length)] = Get-HuellaDe $_.FullName }; $m }
function Test-Iguales($a, $b) { $a.Count -eq $b.Count -and -not @($a.Keys | Where-Object { $a[$_] -ne $b[$_] }).Count }
function Invoke-Instalar([string]$Donde, [string]$Mas = '') {
    $n = Join-Path $cAct 'nueva'; if (-not (Test-Path -LiteralPath $n)) { [void](Invoke-Bajar) }
    $av = Join-Path $cAct 'aviso.txt'; Remove-Item -LiteralPath $av -ErrorAction SilentlyContinue; Copy-Item -LiteralPath (Join-Path $n 'Instalar.ps1') (Join-Path $cAct 'Instalar.ps1') -Force
    $p = Start-Process powershell.exe -ArgumentList "-NoProfile -ExecutionPolicy Bypass -File `"$cAct\Instalar.ps1`" -Destino `"$Donde`" -Nueva `"$n`" -Respaldo `"$cAct\anterior`" -Aviso `"$av`" $Mas" -WindowStyle Hidden -PassThru -Wait
    [pscustomobject]@{ Codigo = $p.ExitCode; Aviso = $(if (Test-Path -LiteralPath $av) { [IO.File]::ReadAllText($av) } else { '' }) }
}
$inst = Join-Path $env:TEMP 'Mi app (ñ)\McKay CarScan'; New-Item -ItemType Directory (Split-Path $inst) -Force | Out-Null
New-Instalada $inst; $r = Invoke-Instalar $inst
Test-Que ($r.Codigo -eq 0 -and $r.Aviso.StartsWith("bien`t$version`t99.0.0") -and $AC::Controlar($inst, '99.0.0') -eq '') "Instala: $($r.Aviso)"
Test-Que ((Test-Path -LiteralPath (Join-Path $inst 'datos\recien-llegado.txt')) -and -not (Test-Path -LiteralPath (Join-Path $inst 'core\Viejo.cs'))) 'Pone los archivos nuevos y saca los que ya no van'
Test-Que ([IO.File]::ReadAllText((Join-Path $inst 'datos\autos-ci\ci-foto.jpg')) -eq 'foto' -and [IO.File]::ReadAllText((Join-Path $inst 'mis notas.txt')) -eq 'mío') 'Las fotos de Carimagery y lo que haya puesto la persona quedan como estaban'
Test-Que ($AC::PorQueNo($inst) -eq '' -and $AC::PorQueNo($env:TEMP) -like '*no se puede actualizar sola*') 'Sabe si una copia se puede actualizar sola'
# Un archivo trabado a mitad de camino: todo tiene que volver a como estaba
foreach ($trabado in 'version.txt', 'datos\fama.tsv', 'core\Viejo.cs') {
    New-Instalada $inst; if ($trabado -eq 'datos\fama.tsv') { [IO.File]::WriteAllText((Join-Path $inst $trabado), 'otra'); Write-Lista $inst }
    $antesM = Get-Mapa $inst; $h = [IO.File]::Open((Join-Path $inst $trabado), 'Open', 'Read', 'Read')
    try { $r = Invoke-Instalar $inst } finally { $h.Dispose() }
    Test-Que ($r.Codigo -eq 1 -and $r.Aviso -like "mal*otro programa está usando el archivo $(Split-Path $trabado -Leaf)*" -and (Test-Iguales $antesM (Get-Mapa $inst))) "Con $trabado trabado no cambia nada: $($r.Aviso.Split("`t")[-1])"
}
# Si la app no se cierra, no toca nada; si tarda un poco, espera
New-Instalada $inst; $antesM = Get-Mapa $inst; $otro = Start-Process powershell.exe -ArgumentList '-NoProfile -Command Start-Sleep 60' -WindowStyle Hidden -PassThru
$r = Invoke-Instalar $inst "-Esperar $($otro.Id) -Espera 3"; Test-Que ($r.Aviso -like '*no se terminó de cerrar*' -and (Test-Iguales $antesM (Get-Mapa $inst))) "La app sigue abierta: $($r.Aviso.Split("`t")[-1])"
Stop-Process -Id $otro.Id -Force
$otro = Start-Process powershell.exe -ArgumentList '-NoProfile -Command Start-Sleep 4' -WindowStyle Hidden -PassThru
$r = Invoke-Instalar $inst "-Esperar $($otro.Id)"; Test-Que ($otro.HasExited -and $r.Codigo -eq 0) 'Espera a que la app se cierre y después instala'
$AC::Base = $AC::Publicadas

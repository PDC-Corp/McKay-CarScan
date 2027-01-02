#requires -version 5.1
# MCKAY CARSCAN - Pruebas automáticas (corren en un Windows real de GitHub Actions)
# Copyright (c) 2026 PDC. Licencia GPL-3.0.
#  1. Sintaxis y codificación de los archivos
#  2. Compila el motor en C# 5 (igual que en la PC de la persona)
#  3. El motor contra ELM327-emulator (un simulador independiente del adaptador)
#  4. Compila el lanzador .exe
#  5. Abre la ventana y la recorre entera con los autos virtuales (con capturas)
#  6. Arma el .zip para pasar

$ErrorActionPreference = 'Stop'
$raiz = Split-Path $PSScriptRoot -Parent
$app = Join-Path $raiz 'app'
$dist = Join-Path $raiz 'dist'
$fallas = New-Object System.Collections.Generic.List[string]
function Test-Que([bool]$Cond, [string]$Que) { if ($Cond) { Write-Host "   OK  $Que" } else { Write-Host "::error::$Que"; $fallas.Add($Que) } }
Remove-Item $dist -Recurse -Force -ErrorAction SilentlyContinue
New-Item -ItemType Directory $dist -Force | Out-Null

Write-Host '== 1. Sintaxis y codificación'
foreach ($f in Get-ChildItem $raiz -Recurse -Include '*.ps1' | Where-Object { $_.FullName -notmatch '\\dist\\' }) {
    $err = $null
    [void][System.Management.Automation.Language.Parser]::ParseFile($f.FullName, [ref]$null, [ref]$err)
    Test-Que (-not $err) "Sintaxis de $($f.Name) $(if ($err) { $err[0].Message + ' línea ' + $err[0].Extent.StartLineNumber })"
}
foreach ($f in Get-ChildItem $raiz -Recurse -Include '*.ps1', '*.cs', '*.xaml' | Where-Object { $_.FullName -notmatch '\\dist\\' }) {
    $b = [IO.File]::ReadAllBytes($f.FullName)
    $bom = $b.Length -ge 3 -and $b[0] -eq 0xEF -and $b[1] -eq 0xBB -and $b[2] -eq 0xBF
    $texto = [Text.Encoding]::UTF8.GetString($b)
    $lf = ([regex]::Matches($texto, "(?<!`r)`n")).Count
    Test-Que ($bom -and $lf -eq 0) "$($f.Name): UTF-8 con BOM y saltos CRLF"
}

Write-Host '== 2. Motor en C# 5'
$fuentes = @(Get-ChildItem (Join-Path $app 'core') -Filter '*.cs' | ForEach-Object FullName) + (Join-Path $PSScriptRoot 'Falsos.cs') + (Join-Path $PSScriptRoot 'Modulos.cs') + (Join-Path $PSScriptRoot 'PruebaPiezas.cs') + (Join-Path $PSScriptRoot 'PruebaArranque.cs') + (Join-Path $PSScriptRoot 'PruebaAlArrancar.cs') + (Join-Path $PSScriptRoot 'PruebaMarcas.cs') + (Join-Path $PSScriptRoot 'PruebaAvisos.cs') + (Join-Path $PSScriptRoot 'PruebaEscucha.cs') + (Join-Path $PSScriptRoot 'PruebaLetra.cs') + (Join-Path $PSScriptRoot 'PruebaPuente.cs') + (Join-Path $PSScriptRoot 'PruebaCopia.cs') + (Join-Path $PSScriptRoot 'PruebaReporte.cs') + (Join-Path $PSScriptRoot 'PruebaVisita.cs') + (Join-Path $PSScriptRoot 'PruebaInforme.cs') + (Join-Path $PSScriptRoot 'PruebaIdiomas.cs') + (Join-Path $PSScriptRoot 'PruebaOrden.cs') + (Join-Path $PSScriptRoot 'PruebaNuevos.cs') + (Join-Path $PSScriptRoot 'PruebaFallas.cs')
Add-Type -AssemblyName PresentationFramework, PresentationCore, WindowsBase, System.Xaml, System.IO.Compression
$refs = @('System.dll', [System.Windows.Window].Assembly.Location, [System.Windows.Media.Brush].Assembly.Location, [System.Windows.DependencyObject].Assembly.Location, [System.Xaml.XamlSchemaContext].Assembly.Location, [System.IO.Compression.ZipArchive].Assembly.Location)
try { Add-Type -Path $fuentes -ReferencedAssemblies $refs -IgnoreWarnings; Test-Que $true 'Compila el motor' }
catch { Test-Que $false "Compila el motor: $($_.Exception.Message)" }
[McKayCarScan.CodigosDb]::Cargar((Join-Path $app 'datos'))
Test-Que ([McKayCarScan.CodigosDb]::Cantidad -gt 9000) "Carga la base de códigos ($([McKayCarScan.CodigosDb]::Cantidad))"
$iconos = 0; $sinIcono = [McKayCarScan.PruebaLetra]::Faltan($app, [ref]$iconos); Test-Que ($iconos -ge 30 -and -not $sinIcono) "Todos los íconos que usa la app están en su letra ($iconos) $sinIcono"

[McKayCarScan.ModulosDb]::Cargar((Join-Path $app 'datos')); [McKayCarScan.MensajesDb]::Cargar((Join-Path $app 'datos')); [McKayCarScan.Fichas]::Cargar((Join-Path $app 'datos')); [McKayCarScan.PlanCopia]::Cargar((Join-Path $app 'datos')); [McKayCarScan.Piezas]::Cargar((Join-Path $app 'datos')); [McKayCarScan.Muestrario]::Cargar((Join-Path $app 'datos'))

Write-Host '== 2b. Reconocer el modelo'
[McKayCarScan.Modelos]::Cargar((Join-Path $app 'datos'))
[McKayCarScan.Modelos]::ArchivoElegidos = Join-Path $env:TEMP 'carscan-prueba-autos.tsv'
Remove-Item ([McKayCarScan.Modelos]::ArchivoElegidos) -ErrorAction SilentlyContinue
Test-Que ([McKayCarScan.Modelos]::CantidadModelos -gt 40) "Carga la tabla de modelos ($([McKayCarScan.Modelos]::CantidadModelos) modelos)"
foreach ($m in 'Ranger', 'Hilux', 'Amarok', 'Gol', 'C3', 'Corolla', 'Etios', '208') {
    $marcas = [McKayCarScan.Modelos]::Marcas() | Where-Object { [McKayCarScan.Modelos]::ModelosDe($_) -contains $m }
    Test-Que (@($marcas).Count -ge 1) "Conoce el $m"
}
$sin = @('Alfa Romeo', 'Chrysler', 'Daewoo', 'Daihatsu', 'Isuzu', 'Land Rover', 'Lexus', 'Mazda', 'Opel', 'Rover', 'Smart', 'SsangYong', 'Volvo' | Where-Object { @([McKayCarScan.Modelos]::ModelosDe($_)).Count -lt 2 -or -not [McKayCarScan.Modelos]::SoloNombre($_) })
Test-Que ($sin.Count -eq 0) "Las trece marcas que se sumaron se pueden elegir a mano $($sin -join ', ')"
$malDibujo = @(foreach ($ma in [McKayCarScan.Modelos]::Marcas()) { foreach ($mo in [McKayCarScan.Modelos]::ModelosDe($ma)) { foreach ($x in [McKayCarScan.Modelos]::MotoresDe($ma, $mo)) {
    $falta = ''; $im = [McKayCarScan.Piezas]::ImagenDeMotor($x.Cilindros, $x.Disposicion, $x.Combustible -like 'di*', $ma, [ref]$falta)
    if (-not $im) { if ($falta -notlike 'Todavía falta la imagen de un motor*') { "$ma $mo $($x.Nombre): $falta" } } elseif ($im -ne "motor-$(if ($x.Disposicion -eq 'V') { 'v' } else { 'l' })$($x.Cilindros)$(if ($x.Combustible -like 'di*') { '-diesel' })") { "$ma $mo $($x.Nombre): $falta" } } } })
Test-Que ($malDibujo.Count -eq 0) "Cada motor de la lista tiene la imagen de ese motor, o dice que falta: nunca otra $($malDibujo -join ', ')"
Write-Host '== 2b1. Qué falla, pieza por pieza'
$dp = Join-Path $app 'datos\piezas'; $malasP = @(); $capasP = 0
foreach ($f in Get-ChildItem $dp -Filter '*.txt') {
    if (-not (Test-Path (Join-Path $dp "$($f.BaseName).jpg"))) { $malasP += "$($f.BaseName): sin base" }
    $l = [IO.File]::ReadAllLines($f.FullName); $tam = $l[0].Split(' '); if ($tam[0] -ne 'tam' -or -not ($l -like 'vista *')) { $malasP += "$($f.BaseName): sin medidas" }
    foreach ($x in $l) { if ($x -notmatch '^(\S+) ([var]) (\d+) (\d+) (\d+) (\d+) ') { continue }
        $capasP++; if (-not (Test-Path (Join-Path $dp "$($f.BaseName)-$($Matches[1])-$($Matches[2]).png")) -or [int]$Matches[3] + [int]$Matches[5] -gt [int]$tam[1] -or [int]$Matches[4] + [int]$Matches[6] -gt [int]$tam[2]) { $malasP += "$($f.BaseName)-$($Matches[1])-$($Matches[2])" } }
}
Test-Que ($malasP.Count -eq 0 -and $capasP -gt 250) "Las $(@(Get-ChildItem $dp -Filter '*.jpg').Count) imágenes están enteras ($capasP partes de color) $($malasP -join ', ')"
$sinIm = @(foreach ($l in [IO.File]::ReadAllLines((Join-Path $app 'datos\piezas.tsv'))) { $q = $l.Split("`t"); if ($q.Count -ge 3 -and -not $l.StartsWith('#') -and $q[1] -notin 'motor', 'sonda', 'catalizador', 'inyeccion') { $t = Join-Path $dp "$($q[1]).txt"; if (-not (Test-Path $t)) { $l } elseif ($q[2] -ne '*') { $lt = [IO.File]::ReadAllLines($t); foreach ($pa in $q[2].Split('+')) { if (-not ($lt -like "$pa *")) { $l } } } } }) | Select-Object -Unique
Test-Que (@($sinIm).Count -eq 0) "Cada pieza de la tabla tiene su imagen con esa parte $(@($sinIm | Select-Object -First 5) -join ' / ')"
$malos = [McKayCarScan.PruebaPiezas]::Todos()
Test-Que ($malos.Count -eq 0 -and [McKayCarScan.PruebaPiezas]::ConDibujo -gt 20000) "Código por código en cinco autos: $([McKayCarScan.PruebaPiezas]::ConDibujo) con su pieza justa, $([McKayCarScan.PruebaPiezas]::SinDibujo) dicen que falta la imagen y $([McKayCarScan.PruebaPiezas]::SinPieza) códigos no señalan ninguna $(@($malos | Select-Object -First 5) -join ' / ')"
foreach ($c in @(@('P0302', 'Fiat', 4, 'linea', 'Nafta', 's11 s12', 'motor|motor-l4|cil2'), @('P0302', 'Fiat', 2, 'linea', 'Nafta', '', 'motor|-|cil2'), @('P0300', 'Fiat', 4, 'linea', 'Nafta', '', 'motor|-|'), @('P0305', 'Fiat', 4, 'linea', 'Nafta', '', 'motor|-|'), @('P0301', 'Subaru', 4, '', 'Nafta', '', 'motor|-|cil1'),
        @('P0304', 'Toyota', 6, 'V', 'Nafta', '', 'motor|motor-v6|b2'), @('P0304', 'Ford', 6, 'V', 'Diésel', '', 'motor|motor-v6-diesel|b1'), @('P0301', 'Volkswagen', 3, 'linea', 'Diésel', '', 'motor|-|cil1'), @('P0420', 'Fiat', 4, 'linea', 'Nafta', 's11 s12', 'escape|escape2|c1'), @('P0141', 'Fiat', 4, 'linea', 'Nafta', 's11 s12 s13', 'escape|escape3|s12'),
        @('P0130', 'Fiat', 4, 'linea', 'Nafta', '', 'sonda|sonda|todo'), @('P0161', 'Toyota', 6, 'V', 'Nafta', 's11 s12 s21 s22', 'escape|escape4|s22'), @('P0203', 'Fiat', 3, 'linea', 'Nafta', '', 'inyeccion|inyeccion3|iny3'), @('P0203', 'Honda', 6, 'V', 'Nafta', '', 'inyector|inyector|todo'), @('P0171', 'Fiat', 4, 'linea', 'Nafta', '', 'suelto|P0171'), @('P2452', 'Fiat', 4, 'linea', 'Diésel', '', 'dpf|dpf|sensor'), @('P2463', 'Fiat', 4, 'linea', 'Diésel', '', 'dpf|dpf|filtro'), @('P2578', 'Fiat', 4, 'linea', 'Nafta', '', 'suelto|P2578'),
        @('P0301', 'Renault', 4, 'linea', 'Nafta', '', 'motor|motor-l4|cil4', '1.6 16v (K4M)'), @('P0301', 'Renault', 4, 'linea', 'Nafta', '', 'motor|-|cil1', '1.6 16v SCe (H4M)'), @('P0302', 'Peugeot', 3, 'linea', 'Nafta', '', 'motor|-|cil2', '1.2 PureTech (EB2)'), @('P0301', 'Peugeot', 4, 'linea', 'Diésel', '', 'motor|motor-l4-diesel|cil4', '1.6 HDi (DV6)'),
        @('P0302', 'Citroën', 4, 'linea', 'Nafta', '', 'motor|-|cil2', ''), @('P0204', 'Renault', 4, 'linea', 'Diésel', '', 'inyeccion|inyeccion4|iny1', '1.5 dCi (K9K)'), @('P0204 P0190', 'Peugeot', 4, 'linea', 'Nafta', '', 'inyector|inyector|todo inyeccion|inyeccion4|riel', '1.6 THP (Prince)'), @('P0301', 'Ford', 4, 'linea', 'Diésel', '', 'motor|-|cil1', '1.4 TDCi (PSA DV4)'))) {
    $r = [McKayCarScan.PruebaPiezas]::Resumir([McKayCarScan.PruebaPiezas]::Con($c[0], $c[1], $c[2], $c[3], $c[4], $c[5], [string]$c[7])); Test-Que ($r -eq $c[6]) "$($c[0]) en $($c[1]) $($c[7]) de $($c[2]) $($c[3]) $($c[4]): $r"
}
foreach ($c in @(@('9BRBD48E2C2512345', 'Corolla', 'sedan'), @('8AJHA8CD8K2600123', 'Hilux', 'pickup'), @('8AJYZ59G803067934', 'SW4', 'suv'), @('9BRK29BT3F0056501', 'Etios', 'hatchback'), @('9BRB29BT7H2161145', 'Etios', 'sedan'), @('9BWAL5BZ0KP000000', 'Polo', 'hatchback'))) {
    $a = [McKayCarScan.Modelos]::Reconocer($c[0], '', '', '', '', 0)
    Test-Que ($a.Modelo -eq $c[1] -and $a.Carroceria -eq $c[2] -and $a.Como -eq 'por el VIN') "VIN $($c[0]) -> $($a.Titulo) ($($a.Carroceria))"
}
$a = [McKayCarScan.Modelos]::Reconocer('9BD99940T95301234', '', 'Fiat', '2009', 'nafta', 0)
Test-Que (-not $a.Reconocido) 'Un VIN que no conoce no inventa el modelo'
$a = [McKayCarScan.Modelos]::Reconocer('8AJHA8CD8K2600123', '', 'Toyota', '2019', 'diesel', 4)
Test-Que ($a.MotoresPosibles.Count -eq 2 -and $a.Cilindros -eq 4) "Hilux 2019 diésel: $(@($a.MotoresPosibles) -join ' / ')"
# Ranger 2013-2022 diésel: el motor informa 5 cilindros -> es la 3.2
$a = [McKayCarScan.Modelos]::Reconocer('', 'AB123CD', 'Ford', '2018', 'diesel', 0)
Test-Que (-not $a.Reconocido) 'Sin VIN ni elección no inventa el modelo'
[McKayCarScan.Modelos]::Elegir('', 'AB123CD', 'Ford', 'Ranger', '', 'pickup')
$a = [McKayCarScan.Modelos]::Reconocer('', 'AB 123 CD', 'Ford', '2018', 'diesel', 5)
Test-Que ($a.Reconocido -and $a.Como -eq 'elegido por vos' -and $a.Cilindros -eq 5 -and $a.Motor -like '3.2*') "Recuerda el modelo por la patente y deduce el motor: $($a.Titulo) · $($a.Motor)"
[McKayCarScan.Modelos]::Elegir('', 'AC111AA', 'Volkswagen', 'Amarok', '', 'pickup')
$a = [McKayCarScan.Modelos]::Reconocer('', 'AC111AA', '', '2020', 'diesel', 6)
Test-Que ($a.Cilindros -eq 6 -and $a.EnV) "Amarok de 6 cilindros es V6: $($a.Motor)"
[McKayCarScan.Modelos]::Elegir('', 'AD222BB', 'Peugeot', '208', '', 'hatchback')
$a = [McKayCarScan.Modelos]::Reconocer('', 'AD222BB', '', '2022', 'nafta', 0)
Test-Que ($a.MotoresPosibles.Count -ge 2 -and -not $a.Motor) "208 2022 sin datos del motor: no elige uno al azar ($(@($a.MotoresPosibles) -join ' / '))"
[McKayCarScan.Modelos]::Elegir('', 'AE333CC', 'Volkswagen', 'Saveiro', '', '')
$a = [McKayCarScan.Modelos]::Reconocer('', 'AE333CC', '', '2015', 'nafta', 0)
Test-Que ($a.Carroceria -eq 'pickupchica') "La Saveiro se dibuja como pickup chica ($($a.Carroceria))"
$a = [McKayCarScan.Modelos]::Reconocer('9BWAB45U8FT012345', '', '', '2015', 'nafta', 0)
Test-Que ($a.Carroceria -eq 'hatchback') "El Gol Trend se dibuja como hatchback ($($a.Carroceria))"
Write-Host '== 2b2. Imágenes de los autos'
[McKayCarScan.Imagenes]::Cargar((Join-Path $app 'datos'))
$ims = @([McKayCarScan.Imagenes]::Todas)
Test-Que ($ims.Count -eq 37) "Hay $($ims.Count) autos con imagen"
$zonasTodas = 'motor', 'bateria', 'airbag', 'red', 'caja', 'escape', 'tanque', 'frenos'
$malas = @(foreach ($i in $ims) { if ($null -eq [McKayCarScan.Imagenes]::Foto($i.Id)) { "$($i.Id): no abre" }; foreach ($z in $zonasTodas) { if (-not $i.Puntos.ContainsKey($z)) { "$($i.Id): falta $z" } } })
Test-Que ($malas.Count -eq 0) "Todas abren y tienen los puntos de cada zona $($malas -join ', ')"
$sinImagen = @(foreach ($ma in [McKayCarScan.Modelos]::Marcas()) { foreach ($mo in [McKayCarScan.Modelos]::ModelosDe($ma)) { foreach ($x in [McKayCarScan.Modelos]::MotoresDe($ma, $mo)) {
    foreach ($an in 0, 2006, 2015, 2024) { $id = [McKayCarScan.Imagenes]::DelModelo($ma, $mo, $an, $x.Carroceria); if (-not $id -or -not [McKayCarScan.Imagenes]::Buscar($id)) { "$ma $mo $an" } } } } })
Test-Que ($sinImagen.Count -eq 0) "Todos los modelos de la lista tienen su imagen $(@($sinImagen | Select-Object -Unique) -join ', ')"
foreach ($c in @(@('Toyota', 'Hilux', 2019, 'pickup', 'pickup-mediana-doble'), @('Toyota', 'SW4', 2020, 'suv', 'suv-grande'), @('Volkswagen', 'Vento', 2021, 'sedan', 'sedan-vento'), @('Volkswagen', 'Vento', 2012, 'sedan', 'sin-modelo'), @('Ford', 'EcoSport', 2018, 'suv', 'suv-chica'), @('Fiat', 'Strada', 2012, 'pickupchica', 'sin-modelo'), @('Toyota', 'Etios', 2016, 'sedan', 'sedan-etios'), @('Volkswagen', 'Golf', 2018, 'hatchback', 'sin-modelo'), @('Ford', 'Ranger', 2024, 'pickup', 'pickup-ranger'), @('Ford', 'Ranger', 2015, 'pickup', 'sin-modelo'), @('Chevrolet', 'Tracker', 2016, 'suv', 'sin-modelo'), @('Chevrolet', 'Tracker', 2022, 'suv', 'suv-tracker'), @('Ford', 'Ka', 2010, 'hatchback', 'sin-modelo'), @('Toyota', 'Corolla', 2006, 'sedan', 'sedan-corolla'), @('Toyota', 'Corolla', 2012, 'sedan', 'sedan-corolla'), @('Toyota', 'Corolla', 2018, 'sedan', 'sedan-mediano'), @('Ford', 'Ka', 2018, 'hatchback', 'auto5-ka'), @('Chevrolet', 'Corsa', 2008, 'hatchback', 'sin-modelo'), @('Renault', 'Sandero', 2018, 'hatchback', 'sin-modelo'))) {
    Test-Que ([McKayCarScan.Imagenes]::DelModelo($c[0], $c[1], $c[2], $c[3]) -eq $c[4]) "$($c[1]) $($c[2]) $($c[3]) -> $($c[4])"
}
[McKayCarScan.Modelos]::Elegir('', 'AF444DD', 'Toyota', 'Hilux', '', 'pickup', 'pickup-mediana-simple')
$a = [McKayCarScan.Modelos]::Reconocer('', 'AF444DD', '', '2019', 'diesel', 0)
Test-Que ([McKayCarScan.Imagenes]::De($a, 'pickup') -eq 'pickup-mediana-simple' -and $a.Carroceria -eq 'pickup') 'Recuerda la cabina simple elegida a mano'
$a = [McKayCarScan.Modelos]::Reconocer('', '', '', '', '', 0)
Test-Que ([McKayCarScan.Imagenes]::De($a, 'auto') -eq 'sin-modelo' -and $null -ne [McKayCarScan.Imagenes]::Foto('sin-modelo') -and $null -ne [McKayCarScan.Imagenes]::Miniatura('sin-modelo')) 'Sin saber el modelo muestra el símbolo de la app, no un auto de otra marca'
$atrib = [IO.File]::ReadAllText((Join-Path $raiz 'ATRIBUCIONES.txt'))
$sinCredito = @(foreach ($i in $ims) { if (-not $atrib.Contains($i.Enlace) -or -not $atrib.Contains($i.Autor)) { $i.Id } })
Test-Que ($sinCredito.Count -eq 0) "Cada imagen tiene su crédito en ATRIBUCIONES.txt $($sinCredito -join ', ')"
# Las de carimageryapi.com no están en el repositorio: se prueban con imágenes de relleno
function New-Relleno($Datos) {
    Add-Type -AssemblyName System.Drawing
    $d = Join-Path $Datos 'autos-ci'; New-Item -ItemType Directory $d -Force | Out-Null
    $b = New-Object System.Drawing.Bitmap 320, 180; $g = [System.Drawing.Graphics]::FromImage($b); $g.Clear([System.Drawing.Color]::FromArgb(255, 0, 255)); $g.Dispose()
    $m = New-Object System.Drawing.Bitmap 320, 180; $g = [System.Drawing.Graphics]::FromImage($m); $g.Clear([System.Drawing.Color]::Black); $g.FillRectangle([System.Drawing.Brushes]::White, 32, 40, 256, 100); $g.Dispose(); $rec = Join-Path $d 'recorte.png'; $m.Save($rec, [System.Drawing.Imaging.ImageFormat]::Png); $m.Dispose()
    foreach ($l in [IO.File]::ReadAllLines((Join-Path $Datos 'autos-ci.tsv'))) { if (-not $l.StartsWith('#') -and $l.Contains("`t")) { $n = Join-Path $d $l.Split("`t")[0]; $b.Save("$n.jpg", [System.Drawing.Imaging.ImageFormat]::Jpeg); Copy-Item $rec "$n-m.png" } }
    $b.Dispose(); Remove-Item $rec
}
Test-Que (-not (Test-Path (Join-Path $app 'datos\autos-ci'))) 'Las imágenes de Carimagery no están en el repositorio'
Test-Que (@($ims | Where-Object { $_.Aparte }).Count -eq 0) 'Sin esas imágenes, la app usa las propias'
# El garage: de cada auto se sabe dónde están las ruedas y dónde pisa, y los propios se arman enteros
[McKayCarScan.MedidasAuto]::Cargar((Join-Path $app 'datos')); $medidas = @{}; foreach ($l in [IO.File]::ReadAllLines((Join-Path $app 'datos\garage.tsv'))) { if (-not $l.StartsWith('#') -and $l.Contains("`t")) { $medidas[$l.Split("`t")[0]] = 1 } }
$propias = @($ims) + @([McKayCarScan.Imagenes]::Simbolo); $sinMedir = @($propias | Where-Object { -not [McKayCarScan.MedidasAuto]::De($_) } | ForEach-Object { $_.Id }) + @([IO.File]::ReadAllLines((Join-Path $app 'datos\autos-ci.tsv')) | Where-Object { -not $_.StartsWith('#') -and $_.Contains("`t") -and -not $medidas.ContainsKey($_.Split("`t")[0]) } | ForEach-Object { $_.Split("`t")[0] })
Test-Que ($sinMedir.Count -eq 0 -and [McKayCarScan.MedidasAuto]::Cantidad -eq 625) "Están las medidas de los $([McKayCarScan.MedidasAuto]::Cantidad) autos para el garage $($sinMedir -join ', ')"
$mal = @(foreach ($i in $propias) { $m = [McKayCarScan.MedidasAuto]::De($i); if ($m.Ruedas[0][1] -ge $m.Apoyos[1].Y -or $m.Ruedas[1][1] -ge $m.Apoyos[2].Y -or $m.Ruedas[1][0] -le $m.Ruedas[0][0] -or $m.Hasta -le $m.Desde -or $m.Metros -lt 2.5 -or $m.Metros -gt 9) { "$($i.Id): medidas" }; $x = [McKayCarScan.AutoEnGarage]::Armar($i); if ($null -eq $x -or $x.Ruedas.Count -ne $(if ($i.Id -eq 'sin-modelo') { 0 } else { 2 })) { "$($i.Id): no se arma" } })
Test-Que ($mal.Count -eq 0) "Los $($propias.Count) propios se arman en el garage $($mal -join ', ')"
foreach ($f in 'ga.jpg', 'g0.jpg', 'g1.jpg', 'g2.jpg', 'g3.jpg', 'g4.jpg', 'gn.png', 'pa.png', 'hu.png', 'portada\ca.png', 'portada\ru.png', 'portada\pi.png', 'portada\lu.png', 'portada\ll0.png', 'portada\ll1.png', 'portada\ruedas.txt') { if (-not (Test-Path (Join-Path $app "ui\garage\$f"))) { Test-Que $false "Falta $f del garage" } }
$conCi = Join-Path $env:TEMP 'carscan-datos-ci'; Remove-Item $conCi -Recurse -Force -ErrorAction SilentlyContinue; Copy-Item (Join-Path $app 'datos') $conCi -Recurse; New-Relleno $conCi
[McKayCarScan.Imagenes]::Cargar($conCi)
$cis = @([McKayCarScan.Imagenes]::Todas | Where-Object { $_.Aparte })
Test-Que ($cis.Count -eq 587 -and [McKayCarScan.Imagenes]::Todas.Count -eq 624) "Con ellas hay $($cis.Count) autos más"
$visibles = @([McKayCarScan.Imagenes]::Visibles); $deAntes = @([McKayCarScan.Imagenes]::Todas | Where-Object { -not $_.Aparte })
Test-Que ($visibles.Count -eq 587 -and -not @($visibles | Where-Object { -not $_.Aparte }).Count -and $deAntes.Count -eq 37 -and -not @($deAntes | Where-Object { -not $_.Oculta -or $_.Archivo -notlike '*\autos-ci\ci-*' -or $_.Autor -ne 'Carimagery' }).Count) "Las 37 de antes no se ven más: en su lugar va una de Carimagery"
Test-Que (([McKayCarScan.Imagenes]::Buscar('ci-renault-scenic-2008')).AniosTexto -eq 'Alrededor de 2008') "Si no se comprobaron los años de esa forma, lo dice: Scénic, $(([McKayCarScan.Imagenes]::Buscar('ci-renault-scenic-2008')).AniosTexto)"
$malas = @(foreach ($i in $cis) { foreach ($z in $zonasTodas) { if (-not $i.Puntos.ContainsKey($z) -or $i.Puntos[$z].X -lt 0.05 -or $i.Puntos[$z].X -gt 0.95 -or $i.Puntos[$z].Y -lt 0.1 -or $i.Puntos[$z].Y -gt 0.9) { "$($i.Id): $z" } } })
Test-Que ($malas.Count -eq 0) "Todas tienen los puntos de cada zona dentro de la imagen $($malas -join ', ')"
$raras = @(foreach ($i in [McKayCarScan.Imagenes]::Todas) { if (-not $i.EsMarca -or -not $i.EsModelo -or $i.EsHasta -lt $i.EsDesde) { $i.Id } })
Test-Que ($raras.Count -eq 0) "De cada imagen se sabe qué auto es $($raras -join ', ')"
foreach ($c in @(@('ci-volkswagen-gol-trend-2015', 'Volkswagen', 'Gol Trend', 2014, 'hatchback', 'exacto'), @('ci-volkswagen-gol-trend-2015', 'Volkswagen', 'Gol Trend', 0, 'hatchback', 'exacto'), @('ci-ford-ranger-2014', 'Ford', 'Ranger', 2008, 'pickup', 'version'), @('ci-ford-focus-2017', 'Ford', 'Focus', 2017, 'sedan', 'version'), @('auto5-chico', 'Volkswagen', 'Gol Trend', 2015, 'hatchback', 'parecido'), @('utilitario-chico', 'Renault', 'Kangoo', 2012, 'utilitario', 'exacto'), @('utilitario-chico', 'Renault', 'Kangoo', 2020, 'utilitario', 'version'), @('auto5-chico', '', '', 0, '', ''))) {
    $q = [McKayCarScan.Imagenes]::Parecido($c[0], $c[1], $c[2], $c[3], $c[4]); Test-Que ($q -eq $c[5]) "$($c[0]) para $($c[1]) $($c[2]) $($c[3]): «$q»"
}
$g = @([McKayCarScan.Catalogo]::Grupos('golf', '')); Test-Que ($g.Count -eq 1 -and $g[0].Autos.Count -eq 4) "Golf: $($g[0].Cuenta)"
Test-Que (@([McKayCarScan.Catalogo]::Grupos('CITROEN', '')).Count -ge 2) 'Busca sin importar tildes ni mayúsculas'
$cuales = @{ exacto = 0; version = 0; parecido = 0; simbolo = 0 }; $detalle = New-Object System.Collections.Generic.List[string]
foreach ($ma in [McKayCarScan.Modelos]::Marcas()) { foreach ($mo in [McKayCarScan.Modelos]::ModelosDe($ma)) {
    $vistos = @{}
    foreach ($x in [McKayCarScan.Modelos]::MotoresDe($ma, $mo)) { $r = $x.Anios.Split('-'); foreach ($an in ([Math]::Max(2005, [int]$r[0]))..([int]$r[-1])) {
        $k = "$($x.Carroceria)|$an"; if ($vistos.ContainsKey($k)) { continue }; $vistos[$k] = 1
        $id = [McKayCarScan.Imagenes]::DelModelo($ma, $mo, $an, $x.Carroceria); $q = [McKayCarScan.Imagenes]::Parecido($id, $ma, $mo, $an, $x.Carroceria)
        $cuales[$q]++; if ($q -ne 'exacto') { $detalle.Add("$ma $mo $an $($x.Carroceria): $q ($id)") }
    } }
} }
Write-Host "   Modelo por modelo y año: $($cuales.exacto) con su imagen, $($cuales.version) con otra versión, $($cuales.simbolo) sin imagen y $($cuales.parecido) con otro auto"
$detalle | ForEach-Object { Write-Host "   DETALLE $_" }
Test-Que ($cuales.exacto -gt 1500 -and $cuales.simbolo -lt 20 -and $cuales.parecido -eq 0) 'La mayoría muestra su propia imagen, y ninguno la de otro auto'
$usadas = @{}; $sinImagen = @(foreach ($ma in [McKayCarScan.Modelos]::Marcas()) { foreach ($mo in [McKayCarScan.Modelos]::ModelosDe($ma)) { foreach ($x in @([McKayCarScan.Modelos]::MotoresDe($ma, $mo)) + @([pscustomobject]@{ Carroceria = [McKayCarScan.Modelos]::CarroceriaDe($ma, $mo) })) {
    foreach ($an in @(0) + 2001..2026) { $id = [McKayCarScan.Imagenes]::DelModelo($ma, $mo, $an, $x.Carroceria); if ($id) { $usadas[$id] = 1 }; if (-not $id -or -not [McKayCarScan.Imagenes]::Buscar($id)) { "$ma $mo $an" } } } } })
Test-Que ($sinImagen.Count -eq 0) "Todos los modelos siguen teniendo imagen $(@($sinImagen | Select-Object -Unique) -join ', ')"
$otraForma = 'rural', 'Weekend', 'SW', 'con baúl', '3 puertas', 'cabina simple', 'cabina doble', 'paquete M', 'híbrida', 'otra generación'      # se ven en «Autos»: el año no alcanza para saber que es una de esas
$sinUsar = @($cis | Where-Object { $_.EsDesde -ge 1900 -and $_.EsNota -notin $otraForma -and $_.EsAnios -notlike '~*' -and -not $usadas.ContainsKey($_.Id) } | ForEach-Object { $_.Id })
Test-Que ($sinUsar.Count -eq 0) "Todas las nuevas se usan en algún modelo $($sinUsar -join ', ')"
$soloGaleria = @($cis | Where-Object { $_.EsAnios -like '~*' }); $noEstan = @($cis | Where-Object { [McKayCarScan.Modelos]::ModelosDe($_.EsMarca) -notcontains $_.EsModelo } | ForEach-Object { $_.Id })
Test-Que ($soloGaleria.Count -eq 17 -and $noEstan.Count -eq 0) "De $($soloGaleria.Count) no se pueden asegurar los años, y todos los modelos que tienen imagen se pueden elegir a mano $($noEstan -join ', ')"
foreach ($c in @(@('Volkswagen', 'Gol Trend', 2011, 'hatchback', 'ci-volkswagen-gol-trend-2010'), @('Volkswagen', 'Gol Trend', 2019, 'hatchback', 'ci-volkswagen-gol-trend-2020'), @('Volkswagen', 'Gol', 2009, 'hatchback', 'ci-volkswagen-gol-2007'), @('Volkswagen', 'Gol', 2006, 'hatchback', 'ci-volkswagen-gol-2003'), @('Toyota', 'Hilux', 2007, 'pickup', 'ci-toyota-hilux-2003'), @('Fiat', 'Pulse', 2025, 'suv', 'ci-fiat-pulse-2025'), @('Fiat', 'Fastback', 2025, 'suv', 'ci-fiat-fastback-2025'), @('Chevrolet', 'Onix Plus', 2024, 'sedan', 'ci-chevrolet-onix-plus-2025'), @('Toyota', 'Hilux', 2013, 'pickup', 'ci-toyota-hilux-2010'), @('Toyota', 'Hilux', 0, 'pickup', 'ci-toyota-hilux-2018'), @('Ford', 'EcoSport', 2009, 'suv', 'ci-ford-ecosport-2008'), @('Chevrolet', 'Onix Plus', 2022, 'sedan', 'ci-chevrolet-onix-2021'), @('Fiat', 'Siena', 2015, 'sedan', 'ci-fiat-grand-siena-2014'), @('Renault', 'Kangoo', 2020, 'utilitario', 'ci-renault-kangoo-2019'), @('Volkswagen', 'Vento', 2021, 'sedan', 'ci-volkswagen-vento-2020'), @('Ford', 'Ka', 2010, 'hatchback', 'ci-ford-ka-2010'), @('Ford', 'Ranger', 2008, 'pickup', 'ci-ford-ranger-argentina-2010'), @('Volkswagen', 'Golf', 2016, 'hatchback', 'ci-volkswagen-golf-2014'), @('Volkswagen', 'Golf', 2019, 'hatchback', 'ci-volkswagen-golf-2017'), @('Volkswagen', 'Golf', 2006, 'hatchback', 'ci-volkswagen-golf-2002'), @('BMW', 'Serie 3', 2015, 'sedan', 'ci-bmw-serie-3-2012'), @('BMW', 'Serie 3', 2017, 'sedan', 'ci-bmw-serie-3-2014'), @('Fiat', 'Argo', 2020, 'hatchback', 'ci-fiat-argo-2019'), @('Citroën', 'C3', 2015, 'hatchback', 'ci-citroen-c3-2013'), @('Peugeot', '208', 2025, 'hatchback', 'ci-peugeot-208-2025'), @('Honda', 'Civic', 2014, 'sedan', 'ci-honda-civic-2014'), @('Chevrolet', 'S10', 2018, 'pickup', 'ci-chevrolet-s10-2019'), @('Ford', 'Ka sedán', 2017, 'sedan', 'ci-ford-ka-5-puertas-2016'), @('Peugeot', '207', 2011, 'hatchback', 'ci-peugeot-207-sedan-2010'), @('Volkswagen', 'Polo', 2008, 'sedan', 'sin-modelo'), @('Volkswagen', 'Nivus', 2022, 'suv', 'ci-volkswagen-nivus-2022'), @('Nissan', 'Kicks', 2026, 'suv', 'ci-nissan-kicks-2025'), @('Volkswagen', 'Suran', 2012, 'hatchback', 'ci-volkswagen-suran-2012'), @('Volkswagen', 'Voyage', 2014, 'sedan', 'ci-volkswagen-voyage-2015'), @('Chevrolet', 'Tracker', 2024, 'suv', 'ci-chevrolet-tracker-2021'), @('Chevrolet', 'Tracker', 2026, 'suv', 'ci-chevrolet-tracker-2025'), @('Renault', 'Oroch', 2024, 'pickupchica', 'ci-renault-oroch-2023'))) {
    $id = [McKayCarScan.Imagenes]::DelModelo($c[0], $c[1], $c[2], $c[3]); Test-Que ($id -eq $c[4]) "Con Carimagery: $($c[1]) $($c[2]) -> $id"
}
foreach ($c in @(@('Renault', 'Sandero', 2017, 'hatchback'), @('Renault', 'Stepway', 2017, 'hatchback'), @('Jeep', 'Renegade', 2023, 'suv'), @('Ford', 'Territory', 2021, 'suv'), @('Ford', 'Ka', 2017, 'hatchback'), @('Volkswagen', 'up!', 2015, 'hatchback'), @('Renault', 'Duster', 2025, 'suv'), @('Toyota', 'Corolla', 2021, 'sedan'), @('Toyota', 'Hilux', 2019, 'pickup'), @('Peugeot', '207', 2011, 'sedan'), @('Citroën', 'Berlingo', 2026, 'utilitario'))) {
    $id = [McKayCarScan.Imagenes]::DelModelo($c[0], $c[1], $c[2], $c[3]); Test-Que ([McKayCarScan.Imagenes]::Parecido($id, $c[0], $c[1], $c[2], $c[3]) -eq 'exacto') "Ahora tiene la foto de esa forma: $($c[1]) $($c[2]) ($id)"
}
foreach ($c in @(@('Citroën', 'Berlingo', 2008, 'utilitario'), @('Peugeot', 'Partner', 2008, 'utilitario'), @('Peugeot', '308', 2018, 'hatchback'), @('Toyota', 'Corolla', 2015, 'sedan'), @('Toyota', 'Corolla', 2025, 'sedan'), @('Ford', 'Ranger', 2010, 'pickup'), @('Volkswagen', 'Amarok', 2025, 'pickup'), @('Volkswagen', 'Golf', 2010, 'hatchback'), @('Fiat', 'Toro', 2026, 'pickup'))) {
    $id = [McKayCarScan.Imagenes]::DelModelo($c[0], $c[1], $c[2], $c[3]); Test-Que ([McKayCarScan.Imagenes]::Parecido($id, $c[0], $c[1], $c[2], $c[3]) -eq 'version') "Si la foto no es de esa forma, lo dice: $($c[1]) $($c[2])"
}
Remove-Item (Join-Path $conCi 'autos-ci\ci-toyota-hilux-2018.jpg'); [McKayCarScan.Imagenes]::Cargar($conCi)
Test-Que ([McKayCarScan.Imagenes]::DelModelo('Toyota', 'Hilux', 2018, 'pickup') -eq 'pickup-mediana-doble') 'Si falta una imagen nueva, usa la propia'
Write-Host '== 2b3. Listado de ARCA'
[McKayCarScan.Catalogo]::CargarArca((Join-Path $app 'datos\arca.tsv'))
Test-Que ([McKayCarScan.Catalogo]::CantidadArca -eq 11936) "Carga las $([McKayCarScan.Catalogo]::CantidadArca) versiones"
Test-Que (Test-Path (Join-Path $app 'datos\Autos y camionetas Argentina 2025.xlsx')) 'Está el Excel completo'
$b = [McKayCarScan.Catalogo]::Buscar('acura mdx 3.5', '', '', 2003, ''); Test-Que ($b.Count -eq 1 -and $b[0].Valor -eq 5882500 -and $b[0].AnioValor -eq 2003) "Valor de un año: $($b[0].Version) 2003, $($b[0].ValorTexto)"
$b = [McKayCarScan.Catalogo]::Buscar('acura mdx 3.5', '', '', 0, ''); Test-Que ($b[0].AnioValor -eq 2003) 'Sin elegir el año muestra el valor más nuevo que hay'
$b = [McKayCarScan.Catalogo]::Buscar('agile', 'Chevrolet', '', 2012, ''); Test-Que ($b.Count -ge 5 -and -not @($b | Where-Object { $_.Desde -gt 2012 -or $_.Hasta -lt 2012 }).Count) "Agile de 2012: $($b.Count) versiones"
Test-Que ([McKayCarScan.Catalogo]::Buscar('agile', 'Fiat', '', 0, '').Count -eq 0) 'No mezcla marcas'
Remove-Item $conCi -Recurse -Force; [McKayCarScan.Imagenes]::Cargar((Join-Path $app 'datos')); [McKayCarScan.MalaFama]::Cargar((Join-Path $app 'datos'))
Write-Host '== 2b3b. Campañas de las marcas y mala fama del auto revisado'
[McKayCarScan.KmModelos]::Cargar((Join-Path $app 'datos')); $km = @([McKayCarScan.KmModelos]::Todos)
$sinModelo = @($km | Where-Object { $q = $_; -not @([McKayCarScan.Imagenes]::Visibles | Where-Object { $_.EsMarca -eq $q.Marca -and $_.EsModelo -eq $q.Modelo }).Count -and -not @([McKayCarScan.Modelos]::ModelosDe($q.Marca) | Where-Object { $_ -eq $q.Modelo }).Count } | ForEach-Object { "$($_.Marca) $($_.Modelo)" } | Select-Object -Unique)
Test-Que ($km.Count -eq 215 -and -not @($km | Where-Object { $_.Titulo -eq 'No se sabe' -or -not $_.Texto -or -not $_.Fuente -or ($_.Estado -in 'si', 'aveces' -and (-not $_.Si.Count -or -not $_.Cuales)) -or ($_.Estado -eq 'aveces' -and -not $_.No.Count) -or ($_.Estado -eq 'si' -and $_.No.Count) }).Count) "En qué modelos se pueden comparar los km: $($km.Count) renglones, cada uno con su fuente"
Test-Que ($sinModelo.Count -le 25) "Los que no están en la lista de autos: $($sinModelo -join ', ')"
$h = @([McKayCarScan.KmModelos]::De('Toyota', 'Hilux', 2016, 2018)); $g = @([McKayCarScan.KmModelos]::De('Volkswagen', 'Gol Trend', 2009, 2012)); $p = @([McKayCarScan.KmModelos]::De('Fiat', 'Palio', 2012, 2017)); $f = @([McKayCarScan.KmModelos]::De('BMW', 'X6', 2008, 2014))
Test-Que ($h.Count -eq 1 -and $h[0].Titulo -eq 'Es probable que sí' -and $h[0].Texto -eq 'Los dio el motor, en los de 2018 y 2020 a 2025.' -and $g.Count -eq 1 -and $g[0].Titulo -eq 'No se sabe' -and $p[0].Titulo -eq 'No hay con qué compararlos' -and $f.Count -eq 2 -and $f[1].Texto -like 'De los otros años*') "Antes de ir a ver un auto dice si se van a poder comparar: $($h[0].Texto)"
[McKayCarScan.Avisos]::Cargar((Join-Path $app 'datos')); $camp = @([McKayCarScan.Avisos]::Campanas)
Test-Que ($camp.Count -eq 172 -and @($camp | Where-Object { $_.Rangos.Count }).Count -eq 119) "Carga $($camp.Count) campañas, $(@($camp | Where-Object { $_.Rangos.Count }).Count) con números de chasis"
$casos = 0; $av = [McKayCarScan.PruebaAvisos]::Todos([ref]$casos); Test-Que ($av.Count -eq 0 -and $casos -ge 35) "Avisa cuando corresponde y calla cuando no, en $casos autos y en los límites de cada rango $($av -join ' / ')"
$gu = [McKayCarScan.PruebaAvisos]::Guardados(); Test-Que ($gu.Count -eq 0) "Avisa si a un auto ya revisado le salió un llamado, una sola vez, y conoce $([McKayCarScan.Avisos]::Consultas.Count) páginas para consultar $($gu -join ' / ')"
foreach ($f in 'sedan', 'hatchback', 'suv', 'pickup', 'pickupchica', 'utilitario') { Test-Que (Test-Path (Join-Path $app "datos\dibujos\$f.txt")) "Existe el dibujo $f" }
Remove-Item ([McKayCarScan.Modelos]::ArchivoElegidos) -ErrorAction SilentlyContinue

Write-Host '== 2b4. Arranques del motor y batería al arrancar'
$pa = [McKayCarScan.PruebaArranque]::Todos(); Test-Que ($pa.Count -eq 0) "Leer el contador, compararlo con los km y medir el arranque $($pa -join ' / ')"
Test-Que ([McKayCarScan.Fichas]::De('arranque:contador').Fuentes.Count -eq 2 -and [McKayCarScan.Fichas]::De('arranque:bateria').Fuentes.Count -eq 1) 'Los dos dicen de dónde salen'
$x = [McKayCarScan.Fichas]::De('red:psa:552'); Test-Que ($x.Titulo -and $x.Certeza -eq 'dudoso' -and $x.Fuentes.Count -eq 1) "El reloj de los Peugeot y Citroën tiene su ficha: $($x.Titulo)"

Write-Host '== 2c. El número de chasis sale tapado del registro'
# El chasis de prueba es 9BWAB45U8FT987654: no puede quedar nada de T987654
$cr = [string][char]13
$formas = [ordered]@{
    'CAN de 11 bits'  = "7E8 10 14 49 02 01 39 42 57${cr}7E8 21 41 42 34 35 55 38 46${cr}7E8 22 54 39 38 37 36 35 34$cr"
    'CAN de 29 bits'  = "18 DA F1 10 10 14 49 02 01 39 42 57${cr}18 DA F1 10 21 41 42 34 35 55 38 46${cr}18 DA F1 10 22 54 39 38 37 36 35 34$cr"
    'CAN sin espacios' = "7E81014490201394257${cr}7E82141423435553846${cr}7E82254393837363534$cr"
    'K-line'          = "48 6B 10 49 02 01 00 00 00 39 48${cr}48 6B 10 49 02 02 42 57 41 42 2C${cr}48 6B 10 49 02 03 34 35 55 38 07${cr}48 6B 10 49 02 04 46 54 39 38 1D${cr}48 6B 10 49 02 05 37 36 35 34 E9$cr"
}
$colas = '5439', '3938', '3837', '3736', '3635', '3534'
function Get-Fuga([string]$t) { $j = ($t -replace '[^0-9A-Fa-f]', '').ToUpper(); @($colas | Where-Object { $j.Contains($_) }) -join ' ' }
foreach ($n in $formas.Keys) {
    $entero = $false
    $t = [McKayCarScan.Chasis]::Tapar($formas[$n], [ref]$entero)
    Test-Que ($entero -and $t.Length -eq $formas[$n].Length -and -not (Get-Fuga $t) -and ($t -replace ' ', '').Contains('34355538')) "Tapa solo el final del chasis: $n"
    # Respuestas dañadas: se cambia, se saca o se mete un carácter en cada lugar
    $malas = 0; $f = $formas[$n]
    for ($i = 0; $i -lt $f.Length; $i++) {
        $pruebas = @($f.Remove($i, 1), $f.Insert($i, '?'), $f.Insert($i, [string][char]0), $f.Substring(0, $i)) + @(foreach ($h in '0', '1', '2', '3', '9') { $f.Remove($i, 1).Insert($i, $h) })
        foreach ($p in $pruebas) { if (([regex]::Matches((Get-Fuga ([McKayCarScan.Chasis]::Tapar($p))), '\S+')).Count -gt 0) { $malas++; if ($malas -le 3) { Write-Host "      se ve: $(([McKayCarScan.Chasis]::Tapar($p)) -replace $cr, ' / ')" } } }
    }
    Test-Que ($malas -eq 0) "Con la respuesta dañada tampoco se ve el final: $n ($malas)"
}
Test-Que (-not (Get-Fuga ([McKayCarScan.Chasis]::Tapar("014${cr}0: 49 02 01 39 42 57${cr}1: 41 42 34 35 55 38 46${cr}2: 54 39 38 37 36 35 34$cr")))) 'Tapa el chasis: sin cabecera'
Test-Que (-not [McKayCarScan.Chasis]::Aparece("48 6B 10 41 0C 49 02 5B$cr")) 'No confunde las RPM con el chasis'
$reg = New-Object McKayCarScan.Registrador
$reg.EmpezarConexion('prueba', $false)
$reg.Enviado("0902$cr"); $reg.Recibido("NO DATA$cr", $true)
$reg.Descartado("7E8 10 14 49 02 01 39 42 57${cr}7E8 21 41 42 34 35 55 38 46$cr")
$reg.Enviado("0904$cr"); $reg.Recibido("7E8 22 54 39 38 37 36 35 34$cr", $true)
$reg.Enviado("0101$cr"); $reg.Recibido("48 6B 10 41 01 81 07 65 00 F2$cr", $true)
$t = $reg.Texto(0)
Test-Que (-not $t.Contains('38 37 36') -and $t.Contains('7E8 22 30 30')) 'Tapa el chasis que llega tarde y en pedazos'
Test-Que ($t.Contains('48 6B 10 41 01 81 07 65 00 F2')) 'No toca las otras respuestas'
# Las demás computadoras dan el chasis con otro pedido (22 F1 90)
$formas = [ordered]@{
    'frenos, 11 bits' = "768 10 14 62 F1 90 39 42 57${cr}768 21 41 42 34 35 55 38 46${cr}768 22 54 39 38 37 36 35 34$cr"
    'frenos, 29 bits' = "18 DA F1 28 10 14 62 F1 90 39 42 57${cr}18 DA F1 28 21 41 42 34 35 55 38 46${cr}18 DA F1 28 22 54 39 38 37 36 35 34$cr"
}
foreach ($n in $formas.Keys) {
    $entero = $false; $f = $formas[$n]; $t = [McKayCarScan.Chasis]::TaparModulo($f, [ref]$entero)
    Test-Que ($entero -and $t.Length -eq $f.Length -and -not (Get-Fuga $t) -and ($t -replace ' ', '').Contains('34355538')) "Tapa el final del chasis en otra computadora: $n"
    $malas = 0
    for ($i = 0; $i -lt $f.Length; $i++) {
        $pruebas = @($f.Remove($i, 1), $f.Insert($i, '?'), $f.Substring(0, $i)) + @(foreach ($h in '0', '1', '2', '3', '9') { $f.Remove($i, 1).Insert($i, $h) })
        foreach ($p in $pruebas) { $x = $false; $q = [McKayCarScan.Chasis]::TaparModulo($p, [ref]$x); if (([regex]::Matches((Get-Fuga $q), '\S+')).Count -gt 0) { $malas++; if ($malas -le 3) { Write-Host "      se ve: $($q -replace $cr, ' / ')" } } }
    }
    Test-Que ($malas -eq 0) "Y con la respuesta dañada tampoco se ve: $n ($malas)"
}
# Un archivo con varios intentos
$s1 = New-Object McKayCarScan.Sesion
$s1.Conectar('virtual', 'fallas').Esperar(60000); $s1.Revisar('', '', '').Esperar(60000); $s1.Conectar('virtual', 'fallas').Esperar(60000)
$a1 = $s1.GuardarRegistro($env:TEMP); $s1.Desconectar()
$s2 = New-Object McKayCarScan.Sesion
$s2.Conectar('registro', $a1).Esperar(60000); $r2 = $s2.Revisar('', '', ''); $r2.Esperar(60000)
Test-Que ($r2.Resultado.Resultado -eq 'problema') 'Con varias conexiones usa la que tiene la revisión'
Start-Sleep -Milliseconds 1100
$s1 = New-Object McKayCarScan.Sesion
$s1.Conectar('virtual', 'fallas').Esperar(60000); $a2 = $s1.GuardarRegistro($env:TEMP); $s1.Desconectar()
$s2.Conectar('registro', $a2).Esperar(60000); $r2 = $s2.Revisar('', '', ''); $r2.Esperar(60000); $lc = $s2.LeerCodigos(); $lc.Esperar(60000)
Test-Que ($r2.Resultado.Resultado -eq 'atencion' -and $lc.Error) "Un registro sin la revisión nunca da verde ($($r2.Resultado.ResultadoTexto))"
Start-Sleep -Milliseconds 1100
$s1 = New-Object McKayCarScan.Sesion
$s1.Conectar('virtual', 'sinrespuesta').Esperar(60000); $s1.Conectar('virtual', 'sano').Esperar(60000); $a3 = $s1.GuardarRegistro($env:TEMP); $s1.Desconectar()
[IO.File]::WriteAllText($a3, [IO.File]::ReadAllText($a3).Replace('CONEXION 1 === SIMULADA', 'CONEXION 1 === REAL'), (New-Object Text.UTF8Encoding($true)))
$t3 = $s2.Conectar('registro', $a3); $t3.Esperar(60000)
Test-Que ($t3.Error -like '*el auto no contesta*') 'Un auto real que no contestó no se reemplaza por uno virtual'
Remove-Item $a1, $a2, $a3 -ErrorAction SilentlyContinue

Write-Host '== 2d. Kilómetros y las demás computadoras'
Test-Que ([McKayCarScan.ModulosDb]::Direcciones -ge 314 -and [McKayCarScan.ModulosDb]::DatosKm -ge 75 -and [McKayCarScan.Vin]::Fabricantes -ge 670 -and [McKayCarScan.Fichas]::CantidadFuentes -ge 10) "Carga $([McKayCarScan.ModulosDb]::Direcciones) direcciones, $([McKayCarScan.ModulosDb]::DatosKm) datos de km y $([McKayCarScan.Fichas]::CantidadFuentes) fuentes"
$k = [McKayCarScan.PruebaModulos]::KmReales((Join-Path $PSScriptRoot 'datos\obdb-km.tsv'))
Test-Que ($k -match '^bien (\d+) mal 0 ' -and [int]$Matches[1] -gt 9300) "Km que contestaron autos reales: $k"
$marcas = [McKayCarScan.PruebaMarcas]::Todo(); Test-Que ($marcas -eq '') "Las 38 marcas: se les pregunta a todas las computadoras que se conocen, con las otras direcciones si no contestan, y nunca se manda otra cosa que leer. $marcas"; Write-Host "       $([McKayCarScan.PruebaMarcas]::Tardo | Where-Object { $_ -notlike '*pedidos*' })"
$malo = @('14FFFFFF', '2EF190', '310101', '1003', '1101', '2701', '3E00', '190203', '04', '22F19', 'ATZ', '', '2F0101', '19020D00') | Where-Object { [McKayCarScan.LectorModulos]::SoloLee($_) -and $_ -ne '190203' }
Test-Que ($malo.Count -eq 0 -and [McKayCarScan.LectorModulos]::SoloLee('22F190') -and [McKayCarScan.LectorModulos]::SoloLee('19020D') -and [McKayCarScan.LectorModulos]::SoloLee('2128') -and [McKayCarScan.LectorModulos]::SoloLee('1906C04409FF') -and -not [McKayCarScan.LectorModulos]::SoloLee('2F0101000000') -and -not [McKayCarScan.LectorModulos]::SoloLee('14C0440900FF')) "Solo deja pasar pedidos de lectura $malo"
function Read-Auto([string]$Id, [string]$Km = '') { $c = New-Object McKayCarScan.PruebaModulos+CanalEspia $Id; $o = New-Object McKayCarScan.Obd $c; $o.Conectar($null); $rv = $o.Revisar($null, '', $Km); [pscustomobject]@{ C = $c; O = $o; R = $rv } }
foreach ($id in 'sano', 'fiesta', 'usada', 'focus', 'viejo', 'fallas') {
    $x = Read-Auto $id; if ($id -eq 'usada') { [void]$x.O.LeerAirbag('Volkswagen', $null) }; $lc = $x.O.LeerCompleta($x.R.Marca, 1, $null, $null, $null); Test-Que ($lc.Corte -eq '' -and $lc.Mal.Count -eq 0 -and $lc.Pedidos -gt 40) "$($id): lectura completa, $($lc.Titulo) ($($lc.Bien) de $($lc.Pedidos)). $($lc.Texto)";
    Test-Que ([McKayCarScan.PruebaModulos]::NoEsLeer($x.C.Mandado) -eq '' -and $x.R.Lectura.Paso('conexion').Estado -eq 'ok' -and $null -ne $x.O.LeerPidMotor(5)) "$($id): solo se mandan pedidos de lectura ($($x.C.Mandado.Count)), y después el motor sigue contestando"
}
foreach ($c in @('fiesta', '', 'nocoincide', 'problema'), @('fiesta', '45.377', 'nocoincide', 'problema'), @('fiesta', '92000', 'revisar', 'atencion'), @('focus', '235804', 'coincide', 'ok'), @('focus', '120000', 'nocoincide', 'problema'), @('galaxy', '22768', 'revisar', 'atencion'), @('galaxy', '36640', 'coincide', 'ok'), @('sano', '', 'coincide', 'ok'), @('sano', '40.000', 'nocoincide', 'problema'), @('usada', '98150', 'revisar', 'problema'), @('borrado', '98000', 'nocoincide', 'problema'), @('viejo', '100000', 'nosesabe', 'problema'), @('versa', '', 'nosesabe', 'problema')) {
    $rv = (Read-Auto $c[0] $c[1]).R
    Test-Que ($rv.Km.Resultado -eq $c[2] -and $rv.Resultado -eq $c[3]) "Km de «$($c[0])» con $(if ($c[1]) { $c[1] } else { 'nada' }) anotado: $($rv.Km.Corto) · $($rv.Km.Titulo)"
}
# Las tarjetas de «Revisar el auto»: lo que no se pudo leer nunca va en verde, y lo que hay para mirar está en el orden en que importa
foreach ($id in 'sano', 'fiesta', 'usada', 'focus', 'viejo', 'fallas', 'versa', 'parcial', 'noconfiable', 'piezas', 'c3', 'palio', '208') {
    $rv = (Read-Auto $id).R; if (-not $rv) { Test-Que $false "Tarjetas de «$id»: no se pudo revisar"; continue }
    $re = [McKayCarScan.Repaso]::De($rv); $peso = @{ problema = 3; atencion = 2; ok = 1; dato = 1; info = 0 }; $mal = @()
    if (@($re.Tarjetas | Where-Object { $_.Fija }).Count -ne 7) { $mal += 'faltan tarjetas' }
    foreach ($t in $re.Tarjetas) {
        if (-not $t.Nombre -or -not $t.Estado) { $mal += "$($t.Id) sin texto" }
        $peor = 0; foreach ($c in $t.Cosas) { $peor = [Math]::Max($peor, $peso[$c.Nivel]) }; if ($t.Cosas.Count -and $peso[$t.Nivel] -ne $peor) { $mal += "$($t.Id) no tiene el color de lo peor" }
        if (-not $t.Cosas.Count -and $peso[$t.Nivel] -gt 1) { $mal += "$($t.Id) avisa y no dice qué" }
        if ($rv.FaltaLeer.Count -and $t.Nivel -eq 'ok' -and $t.Id -notin 'bateria', 'refrigeracion', 'frenos', 'tablero') { $mal += "$($t.Id) en verde sin haber leído todo" }
    }
    foreach ($c in $re.Cosas) { if (-not $c.Titulo -or -not $c.Texto -or $peso[$c.Nivel] -lt 2) { $mal += "sin explicar: $($c.Titulo)" } }
    $f = @($rv.Modulos | Where-Object { $_.Tipo -eq 'frenos' -and $_.Estado -eq 'ok' }).Count; if (-not $f -and $re.Buscar('frenos').Nivel -eq 'ok') { $mal += 'frenos en verde sin leerlos' }
    $o = @($re.Cosas | Where-Object { -not $_.Km } | ForEach-Object { $peso[$_.Nivel] }); for ($i = 1; $i -lt $o.Count; $i++) { if ($o[$i] -gt $o[$i - 1]) { $mal += 'desordenadas'; break } }
    if ($rv.Km.Resultado -eq 'nocoincide' -and -not $re.Cosas[0].Km) { $mal += 'los km no van primero' }
    if (-not [double]::IsNaN($rv.Km.Referencia) -and $re.Buscar('tablero').Estado -eq 'No se sabe') { $mal += 'tiene los km y dice que no se saben' }
    if ($rv.Resultado -eq 'ok' -and $re.Cosas.Count) { $mal += 'auto sano con cosas para mirar' }
    Test-Que ($mal.Count -eq 0) "Tarjetas de «$id»: $($re.Titulo) $(@($re.Cosas | ForEach-Object Titulo) -join ', ') $(if ($mal) { '-> ' + ($mal -join '; ') })"
}
$re = [McKayCarScan.Repaso]::Antes(); Test-Que ($re.Tarjetas.Count -eq 7 -and @($re.Tarjetas | Where-Object { $_.Nivel -ne 'info' -or $_.Estado -ne 'Falta leer' }).Count -eq 0) 'Antes de leer, las siete tarjetas en gris'
$casos = [McKayCarScan.PruebaModulos]::Casos(); Test-Que ($casos -eq '') "Lo que no llega, lo que no puede ser y lo que no cuadra nunca da verde ni alarma falsa $casos"
$rv = (Read-Auto 'galaxy' '22768').R; Test-Que ($rv.Km.Titulo -like '*en millas*') 'Se da cuenta de que el tablero puede estar en millas, y lo pregunta'
$rv = (Read-Auto 'usada').R
Test-Que (@($rv.Hallazgos | Where-Object { $_.Titulo -like '*chasis de otro auto*' }).Count -eq 1 -and @($rv.Hallazgos | Where-Object { $_.Titulo -eq 'Frenos (ABS): 2 fallas' -and $_.Nivel -eq 'problema' }).Count -eq 1) 'Ve las fallas de los frenos y que son de otro auto'
$o = (Read-Auto 'sano').O; $er = ''; try { [void]$o.LeerAirbag('Volkswagen', $null) } catch { $er = $_.Exception.InnerException.Message }
Test-Que ($er -like 'El motor sigue en marcha*') "No lee el airbag con el motor en marcha: $er"
# El auto que vuelve con menos km
[McKayCarScan.MemoriaKm]::Archivo = Join-Path $env:TEMP 'carscan-km.tsv'; Remove-Item ([McKayCarScan.MemoriaKm]::Archivo) -ErrorAction SilentlyContinue
[McKayCarScan.Historial]::IncluirVirtuales = $true
$rv = (Read-Auto 'focus' '235.804').R; $rv.Patente = 'AAA111'; $rv.Fecha = (Get-Date).AddDays(-30); [McKayCarScan.MemoriaKm]::Guardar($rv)
$rv = (Read-Auto 'focus' '180.000').R
Test-Que ($rv.Km.Titulo -eq 'El auto volvió con menos km' -and $rv.Km.Resultado -eq 'nocoincide') "Avisa si vuelve con menos km: $($rv.Km.Detalle)"
$rv = (Read-Auto 'focus' '235.880').R; Test-Que ($rv.Km.Resultado -eq 'coincide') 'Y si vuelve con más, está bien'
$rv = (Read-Auto 'focus' '236.500').R; Test-Que ($rv.Km.Resultado -eq 'parecidos' -and $rv.Km.Linea -like '69* km de diferencia') "Con casi 700 km de diferencia no dice que coinciden: $($rv.Km.Linea)"
[McKayCarScan.Historial]::IncluirVirtuales = $false; [McKayCarScan.MemoriaKm]::Archivo = Join-Path $env:TEMP 'carscan-km2.tsv'
Test-Que ([math]::Round([McKayCarScan.Obd]::Horas([byte[]](1, 0, 0x36, 0xEE, 0x80, 0, 0, 0, 0))) -eq 1000 -and [double]::IsNaN([McKayCarScan.Obd]::Horas([byte[]](0, 0, 0x36, 0xEE, 0x80))) -and [double]::IsNaN([McKayCarScan.Obd]::Horas([byte[]](1, 255, 255, 255, 255)))) 'Horas de motor: hace la cuenta y descarta lo que no es un dato'
# El registro guarda y repite también esta parte, con el chasis tapado
Start-Sleep -Milliseconds 1100
$s1 = New-Object McKayCarScan.Sesion; $s1.Conectar('virtual', 'usada').Esperar(60000); $r1 = $s1.Revisar('', '98150', ''); $r1.Esperar(60000); $a1 = $s1.GuardarRegistro($env:TEMP); $s1.Desconectar()
$tx = [IO.File]::ReadAllText($a1); Test-Que (-not ($tx -replace ' ', '').Contains('54303534333231') -and -not ($tx -replace ' ', '').Contains('54303938373635') -and $tx -match 'Fichas usadas: .*marca|Fichas usadas: .*km:vw') 'El registro tapa el chasis de todas las computadoras y anota qué fichas se usaron'
$s2 = New-Object McKayCarScan.Sesion; $s2.Conectar('registro', $a1).Esperar(60000); $r2 = $s2.Revisar('', '98150', ''); $r2.Esperar(60000)
$fm = { param($r) (@($r.Kms | ForEach-Object { "$($_.Lugar)=$($_.Km)" }) + @($r.Modulos | ForEach-Object { "$($_.Tipo):$($_.Estado):$($_.Errores.Count)" }) + $r.Km.Resultado) -join ' ' }
Test-Que ((& $fm $r1.Resultado) -eq (& $fm $r2.Resultado)) "Repetir el registro da lo mismo: $(& $fm $r2.Resultado)"
Remove-Item $a1 -ErrorAction SilentlyContinue

Write-Host '== 2d2. Escuchar al auto, aprender, Fiat viejos y las marcas que se hablan distinto'
[McKayCarScan.PruebaEscucha]::Datos = Join-Path $PSScriptRoot 'datos'; $esc = [McKayCarScan.PruebaEscucha]::Todo((Join-Path $env:TEMP 'carscan-escucha')); Test-Que ($esc -eq '' -and [McKayCarScan.MensajesDb]::Cantidad -ge 70) "Escucha y traduce sin mandarle nada al auto, aprende, guarda con el chasis tapado, y el adaptador queda como estaba ($([McKayCarScan.MensajesDb]::Cantidad) datos) $esc"
Remove-Item (Join-Path $env:TEMP 'carscan-escucha') -Recurse -Force -ErrorAction SilentlyContinue

Write-Host '== 2d3. Aprender con Claude: solo pasan preguntas de lectura, y lo que contesta está bien'
[McKayCarScan.PruebaPuente]::Carpeta = Join-Path $app 'datos'; $pue = [McKayCarScan.PruebaPuente]::Todo((Join-Path $env:TEMP 'carscan-puente')); Test-Que ($pue -eq '') "Nada que borre, escriba o mueva puede pasar por ahí (lo prohibido, miles de pedidos al azar, el airbag, la batería y el auto andando), y las listas preparadas andan $pue"
Remove-Item (Join-Path $env:TEMP 'carscan-puente') -Recurse -Force -ErrorAction SilentlyContinue

Write-Host '== 2d4. Autos virtuales: la copia solo lee, no inventa nada y las cuentas están bien'
$rep = [McKayCarScan.PruebaReporte]::Todo((Join-Path $env:TEMP 'carscan-reporte')); Test-Que ($rep -eq '') "El informe por partes, el airbag solo y lo del motor prendido $rep"
$inf = [McKayCarScan.PruebaInforme]::Todo(); Test-Que ($inf -eq '') "Cada cuadro habla de lo suyo, los avisos de la red llegan al informe y nada se repite $inf"
$idi = [McKayCarScan.PruebaIdiomas]::Casos(); Test-Que ($idi -eq '') "Idiomas nuevos: el orden de cada marca, sin permiso no se abre ninguna charla, lo que se abre se cierra y nunca al airbag; y un minuto del motor $idi"
$ord = [McKayCarScan.PruebaOrden]::Todo((Join-Path $PSScriptRoot 'datos'), (Join-Path $env:TEMP 'McKay-orden')); Test-Que ($ord -eq '') "La Memoria se pone al día sola sin tocar las lecturas, y la copia de seguridad se guarda, se comprueba y se recupera sin pisar nada $ord"
$vis = [McKayCarScan.PruebaVisita]::Todo((Join-Path $env:TEMP 'carscan-visita'), $app); Test-Que ($vis -eq '') "Sin dato no hay verde, el chasis lo busca sola, y en una visita no se pierde nada $vis"
$arr = [McKayCarScan.PruebaAlArrancar]::Todo((Join-Path $env:TEMP 'carscan-arranque')); Test-Que ($arr -eq '') "Cómo estaba al enchufarlo, el arranque que se graba solo y lo de Ford y Toyota, también cuando algo sale mal $arr"
$cop = [McKayCarScan.PruebaCopia]::Todo((Join-Path $env:TEMP 'carscan-copia')); Test-Que ($cop -eq '') "Copiar un auto, cortarlo y seguirlo, usar la copia, compararla y compartirla sin datos de la persona $cop"
$fal = [McKayCarScan.PruebaFallas]::Todo((Join-Path $env:TEMP 'carscan-fallas')); Test-Que ($fal -eq '') "Las fallas en tres grupos, con sus km en los Ford, de quién son los km, los arreglos anotados y el resumen de «Datos en vivo» $fal"
$nue = [McKayCarScan.PruebaNuevos]::Todo(); Test-Que ($nue -eq '' -and [McKayCarScan.CodigosPsa]::Cantidad -ge 1400) "Los $([McKayCarScan.CodigosPsa]::Cantidad) códigos de Peugeot y Citroën según qué computadora los dio, el Onix nuevo, el filtro de partículas, las horas regulando, la luz del ABS de los Mazda y los autos que se reconocen por el chasis $nue"

Write-Host '== 2e. De dónde sale cada código, y el QR'
$sinF = @([McKayCarScan.CodigosDb]::Todos | Where-Object { [McKayCarScan.Fichas]::DeCodigo($_.Codigo, '').Fuentes.Count -eq 0 }).Count
Test-Que ($sinF -eq 0 -and [McKayCarScan.Fichas]::CantidadCodigos -ge [McKayCarScan.CodigosDb]::Cantidad) "Todos los códigos tienen su ficha ($sinF sin)"
$malM = @([McKayCarScan.CodigosDb]::DeMarcas | Where-Object { $_.Confirmado -eq 'marca' -and @($_.Boletines -split ' ').Count -lt 2 }).Count
Test-Que ([McKayCarScan.CodigosDb]::CantidadDeMarca -gt 700 -and $malM -eq 0) "Los $([McKayCarScan.CodigosDb]::CantidadDeMarca) códigos de marca tienen dos fuentes ($malM sin)"
Test-Que ([McKayCarScan.CodigosDb]::Buscar('C100C', 'vw').Conocido -and -not [McKayCarScan.CodigosDb]::Buscar('C100C', 'ford').Conocido) 'Un código propio de Volkswagen no se le pone a un Ford'
$d = [McKayCarScan.CodigosDb]::Buscar('P1ZZZ', 'vw'); Test-Que (-not $d.Conocido -and [McKayCarScan.Fichas]::DeCodigo('C1FFF', 'renault').Certeza -eq 'sindato') "Si no lo sabe, lo dice: $($d.QueEs)"
$rv = (Read-Auto 'usada' '98150').R; $q = New-Object McKayCarScan.Qr ([McKayCarScan.Informe]::TextoQr($rv))
Test-Que ($q.Version -ge 5 -and $q.Version -le 20 -and -not ([McKayCarScan.Informe]::TextoQr($rv)).Contains($rv.Vin)) "El QR lleva el resumen y no el chasis (tamaño $($q.Version))"
$sha = [Security.Cryptography.SHA256]::Create(); $h = [BitConverter]::ToString($sha.ComputeHash([Text.Encoding]::ASCII.GetBytes((New-Object McKayCarScan.Qr('McKay CarScan 0.9 - prueba', 3)).Renglones()))).Replace('-', '').Substring(0, 16)
Test-Que ($h -eq 'AF2932C0367FC39C') "El QR sale igual al que se comprobó con otros programas ($h)"
$ar = @([McKayCarScan.Autorrevision]::Hacer()); Test-Que (@($ar | Where-Object { -not $_.Bien }).Count -eq 0) "$([McKayCarScan.Autorrevision]::Resumen($ar))"

Write-Host '== 2d. Buscar el adaptador'
$q = New-Object 'McKayCarScan.Buscador[]' 1
$bt = 'COM3|\Device\BthModem0', 'COM4|\Device\BthModem1'; $placa = 'COM1|\Device\Serial0'; $usb = 'COM7|\Device\VCP0'
$c = New-Object McKayCarScan.CompuFalsa; $c.Adaptador = 'COM7'; $c.Velocidad = 115200
$r = $c.Buscar($q, '', 0, ($bt + $placa + $usb))
Test-Que ($r -and $c.Pruebas.Count -eq 1 -and $c.Pruebas[0] -eq 'COM7@115200' -and $c.Espera -eq 0) "Un vLinker por USB se encuentra en el primer intento ($($c.Pruebas -join ' '))"
$c = New-Object McKayCarScan.CompuFalsa; $c.Adaptador = 'COM7'; $c.Velocidad = 38400
$r = $c.Buscar($q, '', 0, ($bt + $placa + $usb))
Test-Que ($r -and $q[0].Velocidad -eq 38400 -and $c.Espera -lt 1500 -and $c.Abiertos -eq 1) "Un ELM327 común: segundo intento ($($c.Pruebas -join ' '), $($c.Espera) ms) y no deja otros puertos abiertos"
$c = New-Object McKayCarScan.CompuFalsa; $c.Adaptador = 'COM4'
$r = $c.Buscar($q, 'COM4', 38400, ($bt + $placa + $usb))
Test-Que ($r -and $c.Pruebas.Count -eq 1) "Empieza por el que anduvo la última vez ($($c.Pruebas -join ' '))"
$c = New-Object McKayCarScan.CompuFalsa; $c.Adaptador = 'COM4'
$r = $c.Buscar($q, 'COM9', 115200, ($bt + $placa + $usb))
Test-Que ($r -and $q[0].Puerto -eq 'COM4' -and @($c.Pruebas | Where-Object { $_ -like 'COM3*' }).Count -eq 1) "Bluetooth: un solo intento por puerto, y al final ($($c.Pruebas -join ' '))"
$c = New-Object McKayCarScan.CompuFalsa; $c.Adaptador = 'COM7'; $c.Velocidad = 230400; $c.Lento = $true
$r = $c.Buscar($q, '', 0, @($usb))
Test-Que ($r -and $q[0].Velocidad -eq 230400) 'Un adaptador lento se encuentra en la segunda pasada'
$c = New-Object McKayCarScan.CompuFalsa; $c.Adaptador = 'COM7'; $c.Velocidad = 115200; $c.Interrumpido = $true
$r = $c.Buscar($q, '', 0, @($usb))
Test-Que ($r -and $c.Pruebas.Count -eq 1) 'Si quedó un pedido por la mitad, vuelve a preguntar'
$c = New-Object McKayCarScan.CompuFalsa; $c.Ocupado = 'COM7'; $c.Roto = 'COM1'
$r = $c.Buscar($q, '', 0, @($usb, $placa))
$l = New-Object 'System.Collections.Generic.List[McKayCarScan.PuertoCom]'; $l.Add((New-Object McKayCarScan.PuertoCom))
Test-Que (-not $r -and $c.Pruebas.Count -eq 2 -and $q[0].PorQueNo($l) -like 'Otro programa*COM7*') "Los que no se abren se saltean enseguida, y avisa: $($q[0].PorQueNo($l))"
$c = New-Object McKayCarScan.CompuFalsa
$r = $c.Buscar($q, '', 0, @())
Test-Que (-not $r -and $q[0].PorQueNo((New-Object 'System.Collections.Generic.List[McKayCarScan.PuertoCom]')) -like 'Windows no ve*driver*') 'Sin puertos: avisa que falta el driver'
$sin = New-Object 'System.Collections.Generic.List[McKayCarScan.PuertoCom]'; $US = [McKayCarScan.UsbSinPuerto]; $US::Fingido = 'VID_0403&PID_6015'
$m1 = $q[0].PorQueNo($sin); $e1 = $US::Ultimo.Enlace; $pu = New-Object McKayCarScan.PuertoCom; $pu.Nombre = 'COM3'; $pu.Tipo = 'Usb'; $con = New-Object 'System.Collections.Generic.List[McKayCarScan.PuertoCom]'; $con.Add($pu); $m2 = $q[0].PorQueNo($con); $US::Fingido = 'VID_046D&PID_C52B'; $m3 = $q[0].PorQueNo($sin); $US::Fingido = ''
Test-Que ($m1 -like 'Windows ve el adaptador, pero le falta el driver*FTDI*' -and $e1 -eq 'https://ftdichip.com/drivers/vcp-drivers/' -and $m2 -notlike '*falta el driver*' -and $m3 -like 'Windows no ve*') "Si Windows ve el USB sin puerto, lo dice y da el enlace; si no, no: $m1"

Write-Host '== 2e. Un puerto COM de verdad'
[McKayCarScan.AdaptadorRecordado]::Archivo = Join-Path $env:TEMP 'carscan-prueba-adaptador.txt'
Remove-Item ([McKayCarScan.AdaptadorRecordado]::Archivo) -ErrorAction SilentlyContinue
$ErrorActionPreference = 'Continue'
& (Join-Path $PSScriptRoot 'CableVirtual.ps1') | Out-Host
$ErrorActionPreference = 'Stop'
$pc = @([McKayCarScan.PuertoCom]::Listar())
Write-Host "      Puertos: $(@($pc | ForEach-Object { "$($_.Nombre) $($_.TipoTexto) $($_.Dispositivo)" }) -join ' / ')"
if (@($pc | Where-Object { $_.Nombre -in 'COM21', 'COM22' }).Count -eq 2) {
    $elm = New-Object McKayCarScan.ElmEnPuerto('COM22', 'fallas')
    $ses = New-Object McKayCarScan.Sesion
    foreach ($vez in 'primera', 'segunda') {
        $sw = [Diagnostics.Stopwatch]::StartNew()
        $t = $ses.Conectar('serie', ''); $t.Esperar(120000)
        Test-Que ($t.Terminada -and -not $t.Error -and -not $ses.Obd.EsVirtual) "Con buscarlo solo encuentra el adaptador y se conecta por un puerto COM, $vez vez ($([math]::Round($sw.Elapsed.TotalSeconds, 1)) s) $($t.Error)"
        if (-not $t.Error) { $r = $ses.Revisar('', '', ''); $r.Esperar(120000); Test-Que ($r.Resultado.Resultado -eq 'problema' -and $r.Resultado.Codigos.Count -eq 4) "Revisa el auto por el puerto COM $($r.Error)" }
        $ses.Desconectar()
    }
    Test-Que ((Get-Content ([McKayCarScan.AdaptadorRecordado]::Archivo)) -eq 'COM21@115200') 'Recuerda el puerto y la velocidad'
    $t = $ses.Conectar('serie', 'COM21@38400'); $t.Esperar(60000); Test-Que (-not $t.Error) "Eligiendo el puerto y la velocidad a mano $($t.Error)"; $ses.Desconectar()
    $t = $ses.Conectar('serie', 'COM21@'); $t.Esperar(60000); Test-Que (-not $t.Error) "Eligiendo el puerto con velocidad automática $($t.Error)"; $ses.Desconectar()
    # Tres veces, porque antes de la 0.9.2 se cerraba la app de golpe. Las dos últimas, escribiendo justo cuando se corta: así se cerraba 15 de cada 100 veces hasta la 0.40 (ci\Desenchufes.ps1)
    foreach ($vez in 1..3) {
        $sal = Join-Path $env:TEMP "carscan-desenchufe-$vez.txt"
        $p = Start-Process powershell.exe -ArgumentList "-NoProfile -ExecutionPolicy Bypass -Sta -File `"$(Join-Path $PSScriptRoot 'Desenchufe.ps1')`"$(if ($vez -gt 1) { ' -Justo 2' })" -RedirectStandardOutput $sal -RedirectStandardError "$sal.err" -PassThru
        $mango = $p.Handle
        if (-not $p.WaitForExit(120000)) { $p.Kill() }
        $dijo = (Get-Content $sal, "$sal.err" -ErrorAction SilentlyContinue) -join ' '
        Test-Que ($p.ExitCode -eq 0 -and $dijo -match 'CONTESTADOS [1-9]\d* CORTADO True ERROR \S' -and $dijo -match 'SIGUE VIVA.*VUELVE A CONECTAR') "Si se desenchufa mientras lee, avisa, no se cierra y se puede volver a conectar, vez $vez (salida $($p.ExitCode): $dijo)"
    }
    $otro = New-Object System.IO.Ports.SerialPort 'COM21'; $otro.Open()
    $t = $ses.Conectar('serie', ''); $t.Esperar(120000)
    Test-Que ($t.Error -like 'Otro programa está usando*COM21*') "Avisa si otro programa usa el puerto: $($t.Error)"
    $otro.Close(); $elm.Dispose()
} else { Write-Host '::warning::No se pudo armar el cable virtual: el puerto COM real no se probó' }

Write-Host '== 2f. Autos que contestan tarde o no contestan'
function Test-Lento([string]$Auto, [bool]$Interrumpe, [hashtable]$Demoras, [hashtable]$Fijas, [string]$Mudo, $Reg) {
    $c = New-Object McKayCarScan.CanalLento($Auto, $Interrumpe)
    if ($Demoras) { foreach ($k in $Demoras.Keys) { $c.Demoras[$k] = $Demoras[$k] } }
    if ($Fijas) { foreach ($k in $Fijas.Keys) { $c.Fijas[$k] = $Fijas[$k] + "`r`r>" } }
    $c.MudoDesde = $Mudo
    $canal = if ($Reg) { $Reg.EmpezarConexion('auto lento', $false); New-Object McKayCarScan.CanalRegistrado($c, $Reg) } else { $c }
    $o = New-Object McKayCarScan.Obd($canal)
    try { $o.Conectar($null); if ($Reg) { $Reg.Conectado('prueba') }; $o.Revisar($null, '', '') } catch { $e = $_.Exception; while ($e.InnerException) { $e = $e.InnerException }; $e.Message } finally { $o.Dispose() }
}
foreach ($auto in 'fallas', 'viejo') { foreach ($corta in $false, $true) { foreach ($ms in 3300, 9500) {
    $reg = New-Object McKayCarScan.Registrador
    $rv = Test-Lento $auto $corta @{ '0902' = $ms } $null '' $reg
    $n = if ($auto -eq 'fallas') { 4 } else { 1 }
    $modo = if ($corta) { 'el adaptador corta' } else { 'el adaptador contesta en fila' }
    Test-Que ($rv.Resultado -eq 'problema' -and $rv.Codigos.Count -eq $n -and $rv.FaltaLeer.Count -eq 0) "Si el chasis tarda $($ms / 1000) s ($modo), igual lee las fallas de «$auto» ($($rv.Codigos.Count))"
    if ($ms -eq 9500) {
        $arch = Join-Path $env:TEMP 'carscan-lento.txt'; $reg.Guardar($arch)
        $s2 = New-Object McKayCarScan.Sesion; $s2.Conectar('registro', $arch).Esperar(60000); $r2 = $s2.Revisar('', '', ''); $r2.Esperar(60000)
        Test-Que (-not $r2.Error -and $r2.Resultado.Codigos.Count -eq $n) "El registro de ese auto lento se repite igual $($r2.Error)"
        Remove-Item $arch
    }
} } }
$rv = Test-Lento 'fallas' $true @{ '03' = 9000 } $null ''
Test-Que ($rv.Codigos.Count -eq 4) 'Si lo que tarda es la lista de fallas, la vuelve a pedir'
$rv = Test-Lento 'sano' $true $null @{ '03' = 'CAN ERROR' } ''
Test-Que ($rv.Resultado -eq 'atencion' -and $rv.ResultadoTexto -like 'No se pudo saber*') "Si no pudo leer las fallas no da verde: $($rv.ResultadoTexto)"
$rv = Test-Lento 'sano' $true $null @{ '03' = 'NO DATA'; '07' = 'NO DATA'; '0A' = 'NO DATA'; '0101' = '7E8 06 41 01 02 07 65 00' } ''
Test-Que ($rv.Resultado -eq 'atencion' -and $rv.FaltaLeer -contains 'las fallas guardadas') "Si el auto avisa que tiene 2 fallas y no dice cuáles, no da verde: $($rv.Hallazgos[0].Detalle)"
Test-Que (@([McKayCarScan.Resumen]::Zonas($rv) | Where-Object { $_.Nivel -eq 'ok' -and $_.Id -notin 'bateria', 'frenos' }).Count -eq 0) 'Tampoco pinta de verde las zonas del motor (los frenos sí: los leyó aparte)'
$rv = Test-Lento 'viejo' $true $null @{ '03' = 'NO DATA'; '07' = 'NO DATA'; '0A' = 'NO DATA'; '0101' = '48 6B 10 41 01 00 07 25 00 31' } ''
Test-Que ($rv.Resultado -eq 'ok' -and $rv.FaltaLeer.Count -eq 0) 'Un auto viejo sin fallas, que no contesta porque no tiene, sigue dando verde'
$e = Test-Lento 'fallas' $true $null $null '03'
Test-Que ($e -is [string] -and $e -like 'El adaptador dejó de contestar*') "Si el adaptador se muere en el medio, corta y avisa: $e"

Write-Host '== 2g. Qué tan confiable fue la lectura'
$rv = Test-Lento 'fallas' $true $null $null ''
Test-Que ($rv.Lectura.Nivel -eq 'ok' -and $rv.Resultado -eq 'problema') 'Un auto con fallas puede tener una lectura perfecta: son dos cosas distintas'
$rv = Test-Lento 'viejo' $true $null $null ''
Test-Que ($rv.Lectura.Nivel -eq 'ok') "Un auto viejo que informa poco también ($($rv.Lectura.Cuantos('noinforma')) cosas no las informa)"
$rv = Test-Lento 'sano' $true @{ '0902' = 3300 } $null ''
Test-Que ($rv.Lectura.Nivel -eq 'ok' -and $rv.Lectura.Paso('conexion').Detalle -like '*lento*') "Lento pero completo: $($rv.Lectura.Paso('conexion').Detalle)"
$rv = Test-Lento 'sano' $true $null @{ '0105' = '7E8 03 41 05 00' } ''
Test-Que ($rv.Lectura.Nivel -eq 'atencion' -and $rv.Lectura.Paso('motor').Detalle -like 'Valor imposible*') "Un valor que no puede ser: $($rv.Lectura.Paso('motor').Detalle)"
$rv = Test-Lento 'sano' $true $null @{ '0902' = "7E8 10 14 49 02 01 39 42 57`r7E8 22 46 54 30 31 32 33 34" } ''
Test-Que ($rv.Lectura.Paso('chasis').Estado -eq 'dudoso') "Al chasis le falta un pedazo: $($rv.Lectura.Paso('chasis').Detalle)"
$rv = Test-Lento 'viejo' $true $null @{ '0105' = '48 6B 10 41 05 7D 00' } ''
Test-Que ($rv.Lectura.Nivel -eq 'atencion' -and @($rv.Instantaneos | Where-Object { $_.Pid -eq 5 }).Count -eq 0) "Si en un auto viejo la cuenta de control no cierra, no usa el dato: $($rv.Lectura.Paso('motor').Detalle)"
$c = New-Object McKayCarScan.CanalLento('fallas', $true); $c.MudoDesde = '07'
$o = New-Object McKayCarScan.Obd($c); $o.Conectar($null); try { [void]$o.Revisar($null, '', '') } catch {}
Test-Que ($o.Calidad.Nivel -eq 'problema' -and $o.Calidad.Titulo -eq 'La lectura se cortó' -and $o.Calidad.Paso('guardados').Estado -eq 'ok' -and $o.Calidad.Paso('pendientes').Detalle -eq 'Acá se cortó.' -and $o.Calidad.Paso('motor').Estado -eq 'fallo') 'Si se corta en el medio, dice hasta dónde llegó'

$rv = Test-Lento 'sano' $true $null @{ '0105' = 'CAN ERROR'; '010C' = 'CAN ERROR'; '010D' = 'CAN ERROR'; '0142' = 'CAN ERROR' } ''
Test-Que ($rv.Lectura.Paso('conexion').Estado -eq 'dudoso') "Con muchos cortes, avisa que lo demás también puede estar mal: $($rv.Lectura.Paso('conexion').Detalle)"

$rv = Test-Lento 'sano' $true $null @{ '0600' = '7E8 05 46 C0 00 00 01' } ''
Test-Que ($rv.Lectura.Paso('autochequeos').Detalle -like '*no entiende*') "Si contesta raro lo dice así: $($rv.Lectura.Paso('autochequeos').Detalle)"

Write-Host '== 2h. Arrancar el motor con la app conectada'
$c = New-Object McKayCarScan.CanalArranque('sano'); $o = New-Object McKayCarScan.Obd($c); $o.Conectar($null)
$c.Tension = '14.1V'; $rv = $o.Revisar($null, '', '')
Test-Que ($rv.TensionBateria -eq 14.1 -and $rv.Resultado -eq 'ok') "Mide la batería de nuevo al revisar ($($rv.TensionBateria) V, $($rv.ResultadoTexto))"
$c.Tension = '12.7V'; $rv = $o.Revisar($null, '', '')
Test-Que ($rv.Resultado -eq 'ok' -and @($rv.Hallazgos | Where-Object { $_.Titulo -like 'Carga del alternador*' -and $_.Nivel -eq 'dato' }).Count -eq 1) 'Con 12,7 V regulando muestra el número y no opina (hay autos nuevos que cargan así)'
$c.Tension = '11.8V'; $rv = $o.Revisar($null, '', '')
Test-Que ($rv.Resultado -eq 'atencion' -and @($rv.Hallazgos | Where-Object { $_.Titulo -like 'Carga baja*' -and $_.Detalle -like '*VARTA*' }).Count -eq 1) 'Si de verdad no carga con el motor en marcha, lo avisa y dice de dónde sale el límite'
foreach ($auto in 'fallas', 'viejo', 'sano') { foreach ($aviso in $true, $false) { foreach ($en in '0902', '0101', '03', '010C') {
    $c = New-Object McKayCarScan.CanalArranque($auto); $c.ConAviso = $aviso; $c.Tension = '14.1V'
    $o = New-Object McKayCarScan.Obd($c); $o.Conectar($null); $c.ReiniciaEn = $en
    $rv = $o.Revisar($null, '', '')
    $n = switch ($auto) { 'fallas' { 4 } 'viejo' { 1 } default { 0 } }
    Test-Que ($rv.Lectura.Nivel -eq 'ok' -and $rv.Codigos.Count -eq $n -and $rv.Vin.Length -eq 17 -and $o.Elm.Reinicios -eq 1 -and $c.ConCabeceras) "El adaptador se reinicia en $en ($auto$(if (-not $aviso) { ', sin avisar' })) y sigue bien"
} } }
$c = New-Object McKayCarScan.CanalArranque('fallas'); $c.Tension = '14.1V'; $o = New-Object McKayCarScan.Obd($c); $o.Conectar($null); $c.CortaEn = '0902'
$rv = $o.Revisar($null, '', '')
Test-Que ($rv.Vin.Length -eq 17 -and $rv.Lectura.Nivel -eq 'ok') 'Si el auto se corta un momento al arrancar, espera y sigue'

Write-Host '== 2i. No suspender, datos que dejan de llegar y copias'
Test-Que ([McKayCarScan.Energia]::NoSuspender()) 'Windows acepta el pedido de no suspender'

Write-Host '== 2j. La ventana siempre entra en la pantalla'
function New-Area($x, $y, $w, $h) { New-Object System.Windows.Rect($x, $y, $w, $h) }
$casos = @(
    @('Full HD', $null, @(, @(0, 0, 1920, 1040))), @('1366x768', $null, @(, @(0, 0, 1366, 728))), @('1366x768 al 125 %', $null, @(, @(0, 0, 1093, 574))),
    @('1366x768 al 150 %', $null, @(, @(0, 0, 911, 480))), @('barra de tareas arriba', $null, @(, @(0, 40, 1366, 728))),
    @('guardada fuera de la pantalla', @(3000, 200, 1240, 760), @(, @(0, 0, 1366, 728))), @('guardada con la X tapada', @(100, -60, 1240, 760), @(, @(0, 0, 1920, 1040))),
    @('guardada más grande que la pantalla', @(0, 0, 2400, 1300), @(, @(0, 0, 1366, 728))), @('en el segundo monitor', @(2000, 100, 1200, 700), @(@(0, 0, 1920, 1040), @(1920, 0, 1920, 1080))))
foreach ($k in $casos) {
    $areas = New-Object 'System.Collections.Generic.List[System.Windows.Rect]'; foreach ($a in $k[2]) { $areas.Add((New-Area $a[0] $a[1] $a[2] $a[3])) }
    $g = if ($k[1]) { New-Area $k[1][0] $k[1][1] $k[1][2] $k[1][3] } else { $null }
    $r = [McKayCarScan.Ubicacion]::Calcular($g, $areas)
    Test-Que (@($areas | Where-Object { $_.Contains($r) }).Count -eq 1) "Ventana: $($k[0]) ($r)"
}
$r = [McKayCarScan.Ubicacion]::Calcular((New-Area 2000 100 1200 700), $areas)
Test-Que ($r.X -eq 2000 -and $r.Y -eq 100 -and $r.Width -eq 1200) 'Recuerda el lugar y el tamaño si entran'
$f = Join-Path $env:TEMP 'carscan-ventana.txt'; $m = $false
[McKayCarScan.Ubicacion]::Guardar($f, $r, $true); $v = [McKayCarScan.Ubicacion]::Leer($f, [ref]$m); Test-Que ($v -eq $r -and $m) 'Guarda y lee cómo quedó la ventana'
Set-Content $f 'cualquier cosa'; Test-Que ($null -eq [McKayCarScan.Ubicacion]::Leer($f, [ref]$m)) 'Si ese archivo está roto, abre centrada'
Remove-Item $f

Write-Host '== 2k. Nunca verde sin haber leído de verdad'
function Test-Caso([string]$Que, [string]$Auto, [scriptblock]$Prep, [scriptblock]$Bien) {
    $c = New-Object McKayCarScan.CanalLento($Auto, $true); & $Prep $c
    $o = New-Object McKayCarScan.Obd($c); $o.Conectar($null)
    $rv = $o.Revisar($null, '', ''); $o.Dispose()
    Test-Que ($rv.Resultado -ne 'ok' -and $rv.Lectura.Nivel -ne 'ok' -and (& $Bien $rv)) "$Que ($($rv.ResultadoTexto) · $($rv.Lectura.Titulo) · falta: $($rv.FaltaLeer -join ', '))"
}
$cr = "`r"
Test-Caso 'La caja contesta primero y bien, pero el motor tiene la luz prendida' 'sano' { param($c) $c.Fijas['0101'] = "7E9 06 41 01 00 04 00 00${cr}7E8 06 41 01 82 07 65 00$cr$cr>"; $c.Fijas['03'] = "7E9 02 43 00${cr}7E8 03 7F 03 78$cr$cr>" } { param($r) $r.Monitores.LuzFalla -and $r.Monitores.CantidadCodigos -eq 2 -and $r.Resultado -eq 'problema' }
Test-Caso 'La caja contesta y al motor se le corta la respuesta' 'sano' { param($c) $c.Fijas['03'] = "7E9 02 43 00${cr}BUFFER FULL$cr$cr>" } { param($r) $r.FaltaLeer -contains 'las fallas guardadas' }
Test-Caso 'El motor dice «esperá» y nunca contesta' 'sano' { param($c) $c.Fijas['07'] = "7E8 03 7F 07 78$cr$cr>" } { param($r) $r.FaltaLeer -contains 'las fallas pendientes' }
Test-Caso 'Cortan el contacto en la mitad' 'sano' { param($c) $c.ApagadoDesde = '03' } { param($r) $r.FaltaLeer.Count -ge 2 }
Test-Caso 'La luz de falla llega cortada' 'sano' { param($c) $c.Fijas['0101'] = "7E8 06 41 01 82$cr$cr>" } { param($r) $null -eq $r.Monitores }
Test-Caso 'Anuncia una falla y no dice cuál' 'sano' { param($c) $c.Fijas['07'] = "7E8 04 47 01$cr$cr>" } { param($r) $r.FaltaLeer -contains 'las fallas pendientes' }
Test-Caso 'Una falla llega junto con basura y después no contesta más' 'sano' { param($c) $c.Fijas['07'] = "NO DATA$cr$cr>"; $c.Secuencia('07', "7E8 04 47 01 03 01${cr}7E9 04 47 <DATA ERROR") } { param($r) @($r.Codigos | Where-Object { $_.Codigo -eq 'P0301' }).Count -eq 1 }
Test-Caso 'Los permanentes se cortan' 'sano' { param($c) $c.Fijas['0A'] = "CAN ERROR$cr$cr>" } { param($r) $r.FaltaLeer -contains 'las fallas permanentes' }
Test-Caso 'Falta un pedazo en el medio de una lista larga: no inventa códigos' 'fallas' { param($c) $c.Fijas['03'] = "7E8 10 14 43 09 01 71 04 20${cr}7E8 22 31 04 20 03 A1 B2 C3${cr}7E8 23 01 02 03 04 05 06 07$cr$cr>" } { param($r) @($r.Codigos | Where-Object { $_.Tipo -eq 'Guardado' }).Count -eq 2 -and $r.FaltaLeer -contains 'las fallas guardadas' }
Test-Caso 'Los pendientes no contestan nunca' 'sano' { param($c) $c.Fijas['07'] = "NO DATA$cr$cr>" } { param($r) $r.FaltaLeer -contains 'las fallas pendientes' }
Test-Caso 'Una lista larga cortada no corre los bytes' 'sano' { param($c) $c.Fijas['07'] = "7E8 10 0E 47 06 03 01 03 02${cr}7E8 21 03 03 03 04 03 05 03${cr}BUFFER FULL$cr$cr>" } { param($r) (@($r.Codigos | ForEach-Object Codigo) -join ' ') -eq 'P0301 P0302 P0303 P0304 P0305' }
Test-Caso 'Un pedazo del medio llega más corto' 'sano' { param($c) $c.Fijas['07'] = "7E8 10 0E 47 06 03 01 03 02${cr}7E8 21 03 03 03 04${cr}7E8 22 06 00 00 00 00 00 00$cr$cr>" } { param($r) (@($r.Codigos | ForEach-Object Codigo) -join ' ') -eq 'P0301 P0302 P0303 P0304' }
Test-Caso 'Se pierde una cifra en el medio' 'sano' { param($c) $c.Fijas['07'] = "7E8 04 47 1 03 01$cr$cr>" } { param($r) $r.Codigos.Count -eq 0 -and $r.FaltaLeer -contains 'las fallas pendientes' }
# Auto viejo con caja automática: la caja dice que no tiene errores y la respuesta del motor se pierde
function Test-ViejoConCaja([string[]]$Respuestas) {
    $c = New-Object McKayCarScan.CanalLento('viejo', $true)
    $c.Fijas['0100'] = "48 6B 18 41 00 98 18 00 00 BC${cr}48 6B 10 41 00 98 1A 80 10 46$cr$cr>"
    $c.Fijas['0101'] = "48 6B 18 41 01 00 04 00 00 11${cr}48 6B 10 41 01 00 07 25 00 31$cr$cr>"
    $c.Fijas['03'] = "48 6B 18 43 00 00 00 00 00 00 0E${cr}48 6B 10 43 00 00 00 00 00 00 06$cr$cr>"
    $c.Fijas['07'] = "$($Respuestas[-1])$cr$cr>"
    if ($Respuestas.Count -gt 1) { $c.Secuencia('07', [string[]]$Respuestas[0..($Respuestas.Count - 2)]) }
    $o = New-Object McKayCarScan.Obd($c); $o.Conectar($null); $o.Revisar($null, '', ''); $o.Dispose()
}
$sinCaja = '48 6B 18 47 00 00 00 00 00 00 12'; $conP0301 = '48 6B 10 47 03 01 00 00 00 00 0E'
$rv = Test-ViejoConCaja $sinCaja, "$sinCaja$cr$conP0301"
Test-Que (@($rv.Codigos | Where-Object { $_.Codigo -eq 'P0301' -and $_.Modulo -eq 'Motor' }).Count -eq 1) 'Auto viejo: si contestó solo la caja, insiste y encuentra el error del motor'
$rv = Test-ViejoConCaja "$sinCaja${cr}48 6B 10 47 <DATA ERROR", $sinCaja
Test-Que ($rv.Resultado -ne 'ok' -and $rv.FaltaLeer -contains 'las fallas pendientes') "Auto viejo: si la respuesta del motor llegó dañada y después se calló, no da verde ($($rv.ResultadoTexto))"
$rv = Test-ViejoConCaja $sinCaja
Test-Que ($rv.Lectura.Nivel -eq 'ok' -and $rv.FaltaLeer.Count -eq 0) 'Auto viejo: si el motor se calla siempre, es que no tiene (la norma lo permite)'
# Al conectar contesta la caja y el motor no (o llega cortado): la caja no puede pasar por el motor
$soloCaja = '7E9 06 41 00 98 18 80 13'
foreach ($x in $soloCaja, "$soloCaja${cr}7E8 06 41 00 BE <DATA ERROR") {
    Test-Caso 'Nunca aparece la computadora del motor' 'sano' { param($c) $c.Fijas['0100'] = "$x$cr$cr>"; $c.Fijas['0101'] = "7E9 06 41 01 00 04 00 00$cr$cr>"; foreach ($m in '43', '47', '4A') { $c.Fijas[@{ '43' = '03'; '47' = '07'; '4A' = '0A' }[$m]] = "7E9 02 $m 00$cr$cr>" } } { param($r) @($r.FaltaLeer | Where-Object { $_ -like 'la computadora del motor*' }).Count -eq 1 }
}
$c = New-Object McKayCarScan.CanalLento('fallas', $true); $c.Secuencia('0100', $soloCaja)
$o = New-Object McKayCarScan.Obd($c); $o.Conectar($null); $antes = $o.EcuMotor; $rv = $o.Revisar($null, '', '')
Test-Que ($antes -eq '' -and $o.EcuMotor -eq '7E8' -and $rv.Lectura.Nivel -eq 'ok' -and $rv.Codigos.Count -eq 4) 'Si el motor aparece un poco después de conectar, lo encuentra y lee todo'
$c = New-Object McKayCarScan.CanalLento('sano', $true); $c.Fijas['07'] = "7E8 03 7F 07 11$cr$cr>"
$o = New-Object McKayCarScan.Obd($c); $o.Conectar($null); $rv = $o.Revisar($null, '', '')
Test-Que ($rv.Resultado -eq 'ok' -and $rv.NoSoportado -contains 'Fallas pendientes') 'Si dice claramente que no los tiene, no es una falla'
$c = New-Object McKayCarScan.CanalLento('sano', $true); $c.Secuencia('07', '7E8 03 7F 07 78', '7E8 03 7F 07 21')
$o = New-Object McKayCarScan.Obd($c); $o.Conectar($null); $rv = $o.Revisar($null, '', '')
Test-Que ($rv.Resultado -eq 'ok' -and $rv.Lectura.Nivel -eq 'ok') 'Si pide que espere y después contesta, da verde como corresponde'

# En CAN el adaptador no manda la cuenta de control: una letra cambiada da un dato falso con buena pinta. Lo importante se lee dos veces.
$c = New-Object McKayCarScan.CanalLento('sano', $true); $c.Secuencia('07', '7E8 04 47 01 03 01')
$o = New-Object McKayCarScan.Obd($c); $o.Conectar($null); $rv = $o.Revisar($null, '', '')
Test-Que ($rv.Resultado -eq 'ok' -and $rv.Codigos.Count -eq 0) 'Una falla que aparece una sola vez y no se repite, no se muestra'
$leidas = 0; $mal = [McKayCarScan.CanalSucio]::Simular(60, 0.05, [ref]$leidas)
$mal | Select-Object -First 10 | ForEach-Object { Write-Host "      $_" }
Test-Que ($mal.Count -eq 0 -and $leidas -gt 200) "Con lecturas dañadas no inventa nada ni da verde de más ($leidas revisiones, $($mal.Count) mal)"

Write-Host '== 2l. Lo de un auto no pasa a otro'
$carpetaAntes = [McKayCarScan.Historial]::Carpeta; [McKayCarScan.Historial]::Carpeta = Join-Path $env:TEMP 'carscan-historial'
Remove-Item ([McKayCarScan.Historial]::Carpeta), ([McKayCarScan.Historial]::CarpetaPruebas) -Recurse -Force -ErrorAction SilentlyContinue
$s1 = New-Object McKayCarScan.Sesion
$s1.Conectar('virtual', 'sano').Esperar(60000); $s1.Revisar('VIR111', '', '').Esperar(60000); $inf1 = $s1.UltimoInforme
$mal = $s1.Completar('VIR222', '', ''); $inf2 = $s1.UltimoInforme
Test-Que (-not $mal -and $inf1 -ne $inf2 -and -not (Test-Path $inf1) -and (Get-Content $inf2 -Raw -Encoding UTF8) -match 'VIR222' -and [McKayCarScan.Historial]::Leer().Count -eq 0 -and -not (Test-Path ([McKayCarScan.Historial]::Carpeta))) 'Un auto virtual tiene informe, pero no va al historial'
1..12 | ForEach-Object { [IO.File]::WriteAllText((Join-Path ([McKayCarScan.Historial]::CarpetaPruebas) "20200101-0000$('{0:00}' -f $_)-X.html"), 'x') }
$s1.Revisar('VIR333', '', '').Esperar(60000)
Test-Que (@(Get-ChildItem ([McKayCarScan.Historial]::CarpetaPruebas)).Count -eq 10 -and (Test-Path $s1.UltimoInforme)) 'De las pruebas quedan solo los últimos 10 informes'
[McKayCarScan.Historial]::IncluirVirtuales = $true      # de acá en más se usan como si fueran autos de verdad
$s1.Conectar('virtual', 'viejo').Esperar(60000); $s1.Revisar('AAA111', '', '').Esperar(60000)
$viejo = $s1.UltimoInforme
$f = [IO.File]::Open((Join-Path ([McKayCarScan.Historial]::Carpeta) 'historial.tsv'), 'Open', 'Read', 'None')
$mal = $s1.Completar('BBB222', '', ''); $f.Close()
Test-Que ($mal -and (Test-Path $viejo) -and [McKayCarScan.Historial]::Leer().Count -eq 1) 'Si no se puede guardar, avisa y no pierde el informe anterior'
$mal = $s1.Completar('BBB222', '', '')
Test-Que (-not $mal -and [McKayCarScan.Historial]::Leer().Count -eq 1 -and [McKayCarScan.Historial]::Leer()[0].Patente -eq 'BBB222') 'Después lo guarda, sin duplicar'
$s1.Desconectar()
[McKayCarScan.Historial]::IncluirVirtuales = $false
Test-Que ([McKayCarScan.Historial]::Leer().Count -eq 0) 'Las pruebas que guardaron las versiones anteriores tampoco se muestran'
Remove-Item ([McKayCarScan.Historial]::CarpetaPruebas) -Recurse -Force -ErrorAction SilentlyContinue
[McKayCarScan.Historial]::Carpeta = $carpetaAntes
[McKayCarScan.Modelos]::Elegir('', '', 'Volkswagen', 'Gol', '', 'hatchback')
Test-Que ([McKayCarScan.Modelos]::Reconocer('', '', '', '', '', 0).Modelo -eq 'Gol') 'Se puede elegir el modelo de un auto sin chasis ni patente'
[McKayCarScan.Modelos]::PasarAPatente('', 'ZZZ999'); Test-Que ([McKayCarScan.Modelos]::Reconocer('', 'ZZZ999', '', '', '', 0).Modelo -eq 'Gol' -and -not [McKayCarScan.Modelos]::Reconocer('', '', '', '', '', 0).Reconocido) 'Y si después se escribe la patente, queda recordado con ella'

Write-Host '== 2m. Autos reales'
# Respuestas de autos reales publicadas por OBDb: la app tiene que calcular lo mismo en todas
$bien = 0; $cuantos = 0; $modelos = 0
$mal = [McKayCarScan.CanalLecturas]::Comparar((Join-Path $PSScriptRoot 'datos\obdb-lecturas.tsv'), [ref]$bien, [ref]$cuantos, [ref]$modelos)
$mal | Select-Object -First 10 | ForEach-Object { Write-Host "      $_" }
Test-Que ($mal.Count -eq 0 -and $bien -gt 9000 -and $cuantos -ge 35) "Lee bien $bien respuestas de autos reales ($cuantos datos distintos, $modelos combinaciones de modelo y año, $($mal.Count) mal)"
# La computadora del motor no siempre está en la dirección de siempre. Las direcciones y el 0101 son de autos reales; las listas del 0100 están armadas a mano.
$caja = '06 41 00 98 18 80 13'; $motor = '06 41 00 BE 3E A8 13'
foreach ($x in @('Honda City / Fit', '0E', @('02', '01', '06')), @('Honda CR-V', '11', @('1D')), @('VW Golf', '01', @('03', '02', '04')), @('Renault Clio / Nissan Kicks', '15', @('18')), @('Fiat / Jeep', '10', @('18'))) {
    $c = New-Object McKayCarScan.CanalLecturas("18DAF1$($x[1])")
    $c.Mapa = ((@($x[2] | ForEach-Object { "18 DA F1 $_ $caja" }) + "18 DA F1 $($x[1]) $motor") -join $cr)
    $c.Pedido = '0101'; $c.Respuesta = ((@($x[2] | ForEach-Object { "18 DA F1 $_ 06 41 01 00 04 00 00" }) + "18 DA F1 $($x[1]) 06 41 01 81 07 E5 00") -join $cr)
    $o = New-Object McKayCarScan.Obd($c); $o.Conectar($null); $m = $o.LeerMonitores()
    Test-Que ($o.EcuMotor -eq "18DAF1$($x[1])" -and $o.Modulo($o.EcuMotor) -eq 'Motor' -and $o.Modulo("18DAF1$($x[2][0])") -ne 'Motor' -and $m.LuzFalla -and $m.CantidadCodigos -eq 1) "Encuentra la computadora del motor: $($x[0]) ($($o.EcuMotor))"
    $c.Respuesta = "18 DA F1 $($x[2][0]) 06 41 01 00 04 00 00"
    Test-Que ($null -eq $o.LeerMonitores()) "Si el motor no contesta, no toma a otra computadora como si fuera él: $($x[0])"
}
$c = New-Object McKayCarScan.CanalLecturas('7E8'); $c.Protocolo = 3; $c.Mapa = '48 6B 13 41 00 BE 1F B8 11 AD'
$o = New-Object McKayCarScan.Obd($c); $o.Conectar($null)
Test-Que ($o.EcuMotor -eq '13' -and $o.Modulo('13') -eq 'Motor') 'Volvo V40 2003 por ISO 9141 (respuesta real): el motor está en la 13'
# Nissan Versa 2012: el auto real más completo que hay publicado
$c = New-Object McKayCarScan.CanalLento('versa', $true)
$o = New-Object McKayCarScan.Obd($c); $o.Conectar($null); $rv = $o.Revisar($null, '', '')
$firma = @($rv.Codigos | ForEach-Object { "$($_.Codigo)/$($_.Tipo)/$($_.Modulo)" } | Sort-Object) -join ' '
Test-Que ($firma -eq 'P0102/Permanente/Motor P0113/Permanente/Motor P0444/Guardado/Motor P0444/Pendiente/Motor P0444/Permanente/Motor P0603/Permanente/Motor U0073/Permanente/Caja U0100/Permanente/Caja') "Versa: lee todos los códigos del motor y de la caja ($firma)"
Test-Que ($rv.Resultado -eq 'problema' -and $rv.Monitores.LuzFalla -and $rv.Lectura.Nivel -eq 'ok' -and $rv.Foto.CodigoQueLaProvoco -eq 'P0444') "Versa: $($rv.ResultadoTexto) · $($rv.Lectura.Titulo)"
$dato = { param($pid_) @($rv.Instantaneos | Where-Object Pid -eq $pid_)[0].Valor }
Test-Que ((& $dato 0x05) -eq 50 -and (& $dato 0x0C) -eq 900 -and (& $dato 0x42) -eq 14.4) 'Versa: los datos son los del motor, no los de la caja'
Test-Que (@($rv.Hallazgos | Where-Object { $_.Titulo -like 'Autochequeos detallados bien*' }).Count -eq 0 -and @($rv.Hallazgos | Where-Object { $_.Titulo -like '*todavía no se hicieron' -and $_.Nivel -eq 'info' }).Count -eq 1) 'Versa: los autochequeos que no se hicieron no cuentan como que dieron bien'
$zo = [McKayCarScan.Resumen]::Zonas($rv)
Test-Que (@($zo | Where-Object { $_.Id -eq 'red' })[0].Nivel -eq 'problema' -and @($zo | Where-Object { $_.Id -eq 'caja' })[0].Nivel -eq 'problema') 'Versa: una falla de comunicación que informa la caja también marca la comunicación entre módulos'
$esc = @($zo | Where-Object { $_.Id -eq 'escape' })[0]
Test-Que ($esc.Nivel -eq 'info' -and $esc.SinChequear -and $esc.Detalle -like '*catalizador*sensores de ox*') "Versa: el escape no sale en verde ($($esc.Detalle))"
foreach ($x in @('sano', 'escape', 'ok', 'Sin fallas*'), @('sano', 'tanque', 'ok', 'Sin fallas*'), @('sano', 'motor', 'ok', '*sin fallas*'), @('borrado', 'escape', 'info', '*todavía no terminó*'), @('borrado', 'tanque', 'info', 'Los diésel*'), @('fallas', 'escape', 'problema', '*P0420*')) {
    $z1 = @([McKayCarScan.Resumen]::Zonas((Test-Lento $x[0] $true $null $null '')) | Where-Object { $_.Id -eq $x[1] })[0]
    Test-Que ($z1.Nivel -eq $x[2] -and $z1.Detalle -like $x[3]) "Zona $($x[1]) del auto «$($x[0])»: $($z1.Nivel) · $($z1.Detalle)"
}
$z1 = @([McKayCarScan.Resumen]::Zonas((Test-Lento 'sano' $true $null @{ '0101' = '7E8 06 41 01 00 77 65 00' } '')) | Where-Object { $_.Id -eq 'motor' })[0]
Test-Que ($z1.Nivel -eq 'info' -and $z1.SinChequear) "El motor tampoco sale en verde si no terminó sus chequeos: $($z1.Detalle)"
$z1 = @([McKayCarScan.Resumen]::Zonas((Test-Lento 'sano' $true $null @{ '0101' = '7E8 06 41 01 00 07 61 00' } '')) | Where-Object { $_.Id -eq 'tanque' })[0]
Test-Que ($z1.SinChequear -and $z1.Detalle -like '*no informa si lo chequeó') "Si el auto no tiene ese chequeo, lo dice: $($z1.Detalle)"
# Lo mismo con las fallas de encendido por cilindro
$h = '7E8 10 0A 46 A2 0C 24 00 00', '7E8 21 00 00 00 00 00 00 00' -join $cr
$rv = Test-Lento 'sano' $true $null @{ '06A2' = $h } ''
$cil = 0; $fc = [McKayCarScan.Resumen]::FallasPorCilindro($rv.Modo06, [ref]$cil)
Test-Que (-not $fc.ContainsKey(1) -and $fc.ContainsKey(2) -and $fc[2] -eq 0 -and $cil -eq 4) 'Un cilindro sin medir no se muestra como «0 fallas»'
Test-Que (@($rv.Hallazgos | Where-Object { $_.Titulo -eq 'Autochequeos detallados bien' -and $_.Detalle -like '*falta hacer una*' }).Count -eq 1) 'Si falta alguno, lo dice'

Write-Host '== 3. Motor contra ELM327-emulator'
# El paquete de PyPI no se arma en Windows: se usa el código fuente directo de GitHub
$ErrorActionPreference = 'Continue'
& python -m pip install --quiet pyyaml obd pyserial 2>&1 | Out-Host
$emuDir = Join-Path $env:TEMP 'ELM327-emulator'
if (-not (Test-Path $emuDir)) { & git clone --quiet --depth 1 https://github.com/Ircama/ELM327-emulator $emuDir 2>&1 | Out-Host }
$env:PYTHONPATH = $emuDir
$ErrorActionPreference = 'Stop'
$puerto = 35100
[McKayCarScan.Sesion]::CarpetaCopias = Join-Path $env:TEMP 'carscan-copias'
Remove-Item ([McKayCarScan.Sesion]::CarpetaCopias) -Recurse -Force -ErrorAction SilentlyContinue
$lecRaiz = Join-Path $env:TEMP 'carscan-lec'; [McKayCarScan.Lecturas]::Carpeta = Join-Path $lecRaiz 'Lecturas'; Remove-Item $lecRaiz -Recurse -Force -ErrorAction SilentlyContinue
foreach ($esc in 'sano', 'fallas') {
    $puerto++
    $psi = New-Object System.Diagnostics.ProcessStartInfo('python', "`"$PSScriptRoot\auto_emulador.py`" $esc $puerto")
    $psi.UseShellExecute = $false; $psi.RedirectStandardInput = $true; $psi.RedirectStandardOutput = $true; $psi.CreateNoWindow = $true
    $emu = [System.Diagnostics.Process]::Start($psi)
    $listo = $false
    for ($i = 0; $i -lt 60 -and -not $listo; $i++) { Start-Sleep -Milliseconds 500; try { $c = New-Object Net.Sockets.TcpClient('127.0.0.1', $puerto); $c.Close(); $listo = $true } catch {} }
    Test-Que $listo "Arranca el emulador ($esc)"
    if (-not $listo) { try { $emu.Kill() } catch {}; continue }
    $ses = New-Object McKayCarScan.Sesion
    $t = $ses.Conectar('wifi', "127.0.0.1:$puerto"); $t.Esperar(60000)
    Test-Que (-not $t.Error) "Se conecta al emulador ($esc) $($t.Error)"
    if (-not $t.Error) {
        $r = $ses.Revisar('PRUEBA', '', ''); $r.Esperar(120000)
        Test-Que (-not $r.Error) "Revisa el auto del emulador ($esc) $($r.Error)"
        $rv = $r.Resultado
        if ($rv) {
            Write-Host "      VIN $($rv.Vin) · $($rv.Protocolo) · resultado $($rv.Resultado) · códigos: $((@($rv.Codigos) | ForEach-Object { "$($_.Codigo)/$($_.Tipo)" }) -join ' ')"
            Write-Host "      Lectura: $($rv.Lectura.Titulo) · $((@($rv.Lectura.Pasos) | Where-Object { $_.Estado -notin 'ok', 'noinforma' } | ForEach-Object { "$($_.Nombre): $($_.Estado) $($_.Detalle)" }) -join ' / ')"
            Test-Que ($rv.Vin.Length -eq 17) 'Lee el VIN por CAN (varias tramas)'
            Test-Que ($ses.Obd.Elm.EsCan) 'Detecta CAN'
            if ($esc -eq 'sano') { Test-Que ($rv.Codigos.Count -eq 0) 'Sin códigos en el auto sano' }
            else {
                $g = @($rv.Codigos | Where-Object Tipo -eq 'Guardado' | ForEach-Object Codigo)
                Test-Que (($g -contains 'P0420') -and ($g -contains 'P0171') -and ($g -contains 'P0301')) 'Lee P0420, P0171 y P0301 guardados'
                Test-Que (@($rv.Codigos | Where-Object { $_.Tipo -eq 'Pendiente' -and $_.Codigo -eq 'P0300' }).Count -eq 1) 'Lee P0300 pendiente'
                Test-Que (@($rv.Codigos | Where-Object { $_.Tipo -eq 'Permanente' -and $_.Codigo -eq 'P0420' }).Count -eq 1) 'Lee P0420 permanente'
                Test-Que ($rv.Resultado -eq 'problema') 'El semáforo da rojo'
                Test-Que ($rv.Monitores.LuzFalla) 'Ve la luz de falla prendida'
            }
        }
        # El registro de una conexión por red: se guarda, se vuelve a abrir y tiene que dar lo mismo
        $copias = @(Get-ChildItem ([McKayCarScan.Sesion]::CarpetaCopias) -ErrorAction SilentlyContinue)
        $cola = -join ($rv.Vin.Substring(12).ToCharArray() | ForEach-Object { '{0:X2}' -f [int]$_ })
        Test-Que ($copias.Count -ge 1 -and (Get-Content $copias[-1].FullName -Raw -Encoding UTF8) -match 'Revisión terminada') "Después de revisar queda una copia automática ($($copias.Count))"
        Test-Que (-not ((Get-Content $copias[-1].FullName -Raw -Encoding UTF8) -replace ' ', '').Contains($cola)) 'La copia también lleva el chasis tapado'
        # La lectura queda sola en la carpeta, sin tocar nada; al leer todo y al anotar los km se escribe la misma
        $lec = @([McKayCarScan.Lecturas]::Todas()); $suya = $ses.LecturaRuta; $x = [McKayCarScan.Lecturas]::Leer($suya)
        Test-Que ($lec.Count -eq $(if ($esc -eq 'sano') { 1 } else { 2 }) -and $x -and $x.Revisada -and -not $x.EsVirtual -and -not $x.EsCompleta -and $x.Km -eq '' -and [IO.Path]::GetFileName($suya) -match '^\d{4}-\d\d-\d\d \d\d\.\d\d .+\.txt$') "La lectura de un auto de verdad queda sola en la carpeta: $([IO.Path]::GetFileName($suya))"
        if ($esc -eq 'sano') {
            $ses.SegundosEnVivo = 2; $tc = $ses.LeerCompletaYGuardar([McKayCarScan.Lecturas]::Carpeta); $tc.Esperar(240000)
            $x = [McKayCarScan.Lecturas]::Leer($ses.LecturaRuta); Test-Que (-not $tc.Error -and $x.EsCompleta -and @([McKayCarScan.Lecturas]::Todas()).Count -eq 1) "Al leer todo queda la misma, completa: $($x.Completa) $($tc.Error)"
            [void]$ses.Completar('AA111AA', '123.456', 'nota de prueba', 'Nafta y GNC'); $x = [McKayCarScan.Lecturas]::Leer($ses.LecturaRuta)
            Test-Que ($x.Km -eq '123.456' -and $x.Usa -eq 'Nafta y GNC' -and $x.Nota -eq 'nota de prueba' -and $x.EsCompleta -and @([McKayCarScan.Lecturas]::Todas()).Count -eq 1 -and -not (Get-Content -LiteralPath $ses.LecturaRuta -Raw -Encoding UTF8).Contains('AA111AA')) 'Los km y la nota entran en la misma, sin la patente'
        }
        $arch = $ses.GuardarRegistro($env:TEMP)
        # Datos en vivo de un adaptador que deja de contestar
        $ses.PidsEnVivo = New-Object 'System.Collections.Generic.List[int]'; $ses.PidsEnVivo.Add(0x0C); $tv = $ses.EnVivoIniciar(); Start-Sleep 2
        Test-Que ($ses.ValorDe(0x0C) -and -not $ses.SinDato(0x0C, $true)) "Lee datos en vivo ($($ses.ValorDe(0x0C).Texto))"
        try { $emu.Kill() } catch {}
        Start-Sleep 10
        Test-Que ($ses.SinDato(0x0C, $true)) 'Si el adaptador deja de contestar, el dato pasa a «sin datos»'
        $tv.Cancelada = $true; $tv.Esperar(20000)
        $ses.Desconectar()
        $ses2 = New-Object McKayCarScan.Sesion
        $t2 = $ses2.Conectar('registro', $arch); $t2.Esperar(60000)
        Test-Que (-not $t2.Error) "Abre el registro del emulador ($esc) $($t2.Error)"
        if (-not $t2.Error) {
            $r2 = $ses2.Revisar('', '', ''); $r2.Esperar(120000); $rv2 = $r2.Resultado
            $l1 = @($rv.Codigos | ForEach-Object { "$($_.Codigo)/$($_.Tipo)" }) -join ' '; $l2 = @($rv2.Codigos | ForEach-Object { "$($_.Codigo)/$($_.Tipo)" }) -join ' '
            Test-Que ($l1 -eq $l2 -and $rv.Resultado -eq $rv2.Resultado -and $rv.Protocolo -eq $rv2.Protocolo -and $rv.Modo06.Count -eq $rv2.Modo06.Count) "El registro repetido da la misma revisión ($esc · $($rv2.Resultado) $l2)"
            Test-Que ($rv2.EsRegistro -and -not $rv2.EsSimulado -and -not $rv.EsVirtual -and $rv2.Vin -eq ($rv.Vin.Substring(0, 10) + '0000000')) "El chasis sale tapado ($($rv2.Vin))"
        }
        $ses2.Desconectar()
        Remove-Item $arch -ErrorAction SilentlyContinue
    }
    try { $emu.Kill() } catch {}
}
Add-Type -AssemblyName System.IO.Compression.FileSystem
$n = 0; $zip = [McKayCarScan.Lecturas]::Juntar($lecRaiz, [ref]$n); $za = [IO.Compression.ZipFile]::OpenRead($zip); $den = @($za.Entries | ForEach-Object FullName); $za.Dispose()
Test-Que ($n -eq 2 -and $den.Count -eq 3 -and $den[0] -eq 'LISTA.txt') "Las lecturas, juntas en un archivo para pasar: $($den -join ' · ')"
Remove-Item $lecRaiz -Recurse -Force -ErrorAction SilentlyContinue

Write-Host '== 4. Lanzador .exe'
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$paquete = Join-Path $dist 'McKay CarScan'
Copy-Item $app $paquete -Recurse
Copy-Item (Join-Path $raiz 'LICENSE') $paquete
Copy-Item (Join-Path $raiz 'LEEME.txt') $paquete
Copy-Item (Join-Path $raiz 'ATRIBUCIONES.txt') $paquete
$salida = & $csc /nologo /target:winexe "/win32icon:$app\McKayCarScan.ico" /r:System.Windows.Forms.dll /r:System.Drawing.dll "/out:$paquete\McKay CarScan.exe" "$raiz\lanzador\McKayCarScan.cs" 2>&1
Test-Que ($LASTEXITCODE -eq 0 -and (Test-Path "$paquete\McKay CarScan.exe")) "Compila el lanzador $salida"

Write-Host '== 4b. Actualizar la app'
. (Join-Path $PSScriptRoot 'Version.ps1')
Write-Lista $paquete
$version = (Get-Content (Join-Path $app 'version.txt') -Raw).Trim()
Test-Que ([McKayCarScan.Actualizador]::Controlar($paquete, $version) -eq '') "El paquete lleva la lista de sus archivos ($(@(Get-Content (Join-Path $paquete 'archivos.txt')).Count))"
$novedades = @(Get-Novedades (Join-Path $raiz 'NOVEDADES.txt') $version); Test-Que ($novedades.Count -gt 0) "Las novedades son de la $version ($($novedades.Count))"
. (Join-Path $PSScriptRoot 'ProbarActualizar.ps1')

Write-Host '== 2n. Falsas alarmas'
# Un auto real sano, grabado entero: informa 5, 1, 1, 1, 2 y 3 fallas de encendido sueltas
$honda = Join-Path $PSScriptRoot 'datos\honda-odyssey-2023.tsv'
$c = New-Object McKayCarScan.CanalGrabado($honda)
$o = New-Object McKayCarScan.Obd($c); $o.Conectar($null); $rv = $o.Revisar($null, '', '')
$cil = 0; $fc = [McKayCarScan.Resumen]::FallasPorCilindro($rv.Modo06, [ref]$cil)
Test-Que ($rv.Vin.StartsWith('5FNRL6H8') -and $rv.Odometro -eq 43830 -and $cil -eq 6 -and (@(1..6 | ForEach-Object { $fc[$_] }) -join ' ') -eq '5 1 1 1 2 3') "Honda Odyssey 2023 real: lee chasis, $($rv.Odometro) km y las fallas de los $cil cilindros"
Test-Que (@($rv.Hallazgos | Where-Object { $_.Titulo -like 'Hay fallas de encendido*' }).Count -eq 0) 'Honda: unas pocas fallas sueltas no dan alarma'
Test-Que (@($rv.Hallazgos | Where-Object { $_.Titulo -eq 'El motor contó fallas de encendido' -and $_.Nivel -eq 'dato' -and $_.Detalle -like '*1: 5*No las marcó como falla*' }).Count -eq 1) 'Honda: igual cuenta cuántas hubo'
Test-Que (@([McKayCarScan.Resumen]::NivelPorCilindro($rv).Values | Where-Object { $_ -ne 'dato' }).Count -eq 0) 'Honda: en el dibujo van en blanco, ni bien ni mal: el motor las contó y no las marcó'
Test-Que ($rv.FaltaLeer -contains 'la luz de falla' -and $rv.Resultado -ne 'ok') 'Honda: como no se grabó la luz de falla, no da verde'
Test-Que (@([McKayCarScan.Modo06].GetMethods() | Where-Object Name -eq 'NivelFallas').Count -eq 0) 'Cuántas fallas de encendido son muchas lo dice el motor, no la app'
# Mezcla: el auto «fallas» la tiene mal, pero en frío no se puede juzgar
$mezcla = { param($r) @($r.Hallazgos | Where-Object { $_.Titulo -like 'La computadora * nafta (*' -or $_.Titulo -like 'La computadora * gasoil (*' }).Count }
$rv = Test-Lento 'fallas' $true $null $null ''
Test-Que ((& $mezcla $rv) -eq 1 -and [math]::Abs($rv.MezclaB1 - 33) -lt 5) "Con el motor caliente avisa la mezcla ($([math]::Round($rv.MezclaB1)) %)"
$rv = Test-Lento 'fallas' $true $null @{ '0105' = '7E8 03 41 05 50' } ''
Test-Que ((& $mezcla $rv) -eq 0 -and $rv.MezclaPorque -like '*frío*') "A 40 °C no: $($rv.MezclaPorque)"
$rv = Test-Lento 'fallas' $true $null @{ '010C' = '7E8 04 41 0C 00 00' } ''
Test-Que ((& $mezcla $rv) -eq 0 -and $rv.MezclaPorque -like '*en marcha*') "Con el motor apagado tampoco: $($rv.MezclaPorque)"
# El primer auto real leído con el adaptador del dueño: un Peugeot 208 de 2016, con el motor frío (25 °C). El chasis está tapado
$o = New-Object McKayCarScan.Obd(New-Object McKayCarScan.CanalRepetido((Join-Path $PSScriptRoot 'datos\peugeot-208-2016.txt'))); $o.Conectar($null); $rv = $o.Revisar($null, '', '')
Test-Que ($rv.Auto.Modelo -eq '208' -and $rv.Auto.Como -eq 'por el VIN' -and $rv.AnioModelo -eq '2016') "Peugeot real: reconoce $($rv.Auto.Marca) $($rv.Auto.Modelo) $($rv.AnioModelo) ($($rv.Auto.Como))"
Test-Que ($rv.MezclaFria -gt 19 -and $rv.MezclaFria -lt 23 -and (& $mezcla $rv) -eq 0 -and $rv.Resultado -eq 'ok' -and @($rv.Hallazgos | Where-Object { $_.Titulo -like 'Combustible: sin medir*' -and $_.Nivel -eq 'info' -and $_.Detalle -like '*con el motor caliente*' }).Count -eq 1) 'Peugeot real: en frío dice que la mezcla quedó sin medir, sin alarma'
Test-Que ($rv.ModulosPorque -like '*otros contactos del enchufe*' -and @($rv.Hallazgos | Where-Object { $_.Titulo -like 'Ninguna computadora dio los km*' -and $_.Detalle -like '*otros contactos*' }).Count -eq 1) 'Peugeot real: explica por qué no salen los km'
$lc = $o.LeerCompleta('Peugeot', 0, $null, $null, $null); $pf = @($lc.Partes | Where-Object { $_.Nombre -like 'Foto*' })[0]
Test-Que ($pf.Estado -eq 'notiene' -and $pf.Detalle -like 'No tiene ninguna guardada*') "Peugeot real: sin fallas no hay foto ($($pf.Detalle))"
Test-Que (@($rv.Hallazgos | Where-Object { $_.Titulo -like 'Calentador de sonda*' -and $_.Nivel -eq 'info' -and $_.Detalle -like '*su límite es de*' }).Count -eq 1 -and $rv.Resultado -eq 'ok' -and @($rv.Hallazgos | Where-Object { $_.Titulo -like '*no pasa*' }).Count -eq 0 -and @($rv.Modo06 | Where-Object { [McKayCarScan.Evaluador]::SoloFicha($_, $rv.Codigos) }).Count -gt 0) 'Peugeot real: el calentador de la sonda es un dato para el mecánico, no una falla'
Test-Que (($rv.SinRevisar -join ' ') -eq 'km frenos' -and $rv.SinRevisarTexto -like 'No se pudo revisar: km y frenos.*airbag*') "Peugeot real: $($rv.SinRevisarTexto)"
$rv.Usa = 'Nafta'; $rv.Notas = 'es el AA 123 BB del vecino'; $rv.Patente = 'AA123BB'; $res = [McKayCarScan.Sesion]::ResumenDe($rv, $null)
Test-Que ($res -match 'Modelo y motor: Peugeot 208' -and $res -match 'Usa \(lo dice la persona\): Nafta' -and $res -match 'Motor al leer: en marcha, frío' -and $res -match 'es el \(patente\) del vecino' -and $res -notmatch 'AUTO VIRTUAL') 'El archivo lleva el modelo, qué usa, cómo estaba el motor y la nota, sin la patente'
# Cada código con explicación tiene su frase sencilla
$sinFrase = @([McKayCarScan.CodigosDb]::Todos | Where-Object { $_.QueEs -and $_.Conocido -and -not $_.Frase } | ForEach-Object { $_.Codigo }); Test-Que ($sinFrase.Count -eq 0) "Todos los que tienen explicación llevan una frase sencilla $($sinFrase -join ' ')"
# El modelo por el principio del chasis: de avisos oficiales. Las siete últimas son inventadas
foreach ($x in @('9BWDB45U0FT000001', '2015', 'Voyage', 'por el VIN'), @('9BWLB45U0EP000001', '2014', 'Saveiro', 'por el VIN'), @('8AWPB45Z0DA000001', '2013', 'Suran', 'por el VIN'), @('3VWCP6AU0HM000001', '2017', 'Golf', 'por el VIN'), @('93YHSRA95LJ000001', '2020', 'Duster', 'por el VIN'), @('93Y9SR5A3LJ000001', '2020', 'Oroch', 'por el VIN'), @('93YRBB000NJ000001', '2022', 'Kwid', 'por el VIN'), @('8A15SRYE5LL000001', '2020', 'Sandero', 'por el VIN'), @('8A15SRYEGLL000001', '2020', 'Stepway', 'por el VIN'), @('8A14SRYE5LL000001', '2020', 'Logan', 'por el VIN'), @('8A14SRYE5GL000001', '2016', 'Logan', 'por el VIN (probable)'), @('936CLNFN0FB000001', '2015', '208', 'por el VIN (probable)')) {
    $a = [McKayCarScan.Modelos]::Reconocer($x[0], '', '', $x[1], '', 0); Test-Que ($a.Modelo -eq $x[2] -and $a.Como -eq $x[3]) "Chasis $($x[0].Substring(0, 9)): $($a.Modelo) $($x[1]) ($($a.Como))"
}
# Los que se reconocen por el principio del chasis (herramientas/autos/chasis.py). Acá solo va el principio: lo demás son ceros
$mal = @(foreach ($x in '8AGSB19N000000000,2005,Corsa;8AGSC195000000000,2012,Classic;9BGRG485000000000,2012,Celta;9BGKS48T000000000,2015,Onix;9BGKL69T000000000,2015,Prisma;9BGJB696000000000,,Cobalt;9BGJB756000000000,,Spin;KL1PJ5D5000000000,,Cruze;3GNCJ8CE000000000,2015,Tracker;3G1TA5AF000000000,,Aveo;9BGAH690000000000,2008,Vectra;9BGTT480000000000,2008,Astra;9BG13800000000000,,S10;9BG11600000000000,2008,Blazer;9BGRS08Z000000000,2006,Fun;9BGEA48A000000000,2021,Onix;9BGEB69H000000000,2021,Onix Plus;9BGEP76B000000000,2021,Tracker;8AGCN48X000000000,,Agile;9BGXH750000000000,2008,Meriva;9BGXL800000000000,,Montana;9BD17100000000000,,Palio;9BD17200000000000,,Siena;9BD15800000000000,,Uno;9BD11800000000000,,Punto;9BD13500000000000,,Idea;9BD27800000000000,,Strada;9BD11000000000000,,Linea;93W24400000000000,,Ducato;98867500000000000,,Compass;98822600000000000,,Toro;98861100000000000,,Renegade;8AFAR200000000000,2010,Ranger;9BFZE100000000000,,EcoSport;8AFAZZFH000000000,,Focus;9BFZF160000000000,,Fiesta;9BFBSZGDA00000000,,Ka;WF0APXGBB00000000,2010,Mondeo;WF0LXXBDV00000000,2010,Transit;8AFETNL2000000000,2008,F-100;8AD2A000000000000,2008,206;9362NN6A000000000,,207;936CL000000000000,,208;8AD3C000000000000,2008,307;8AD4C000000000000,,308;8AD4D000000000000,,408;VF38D000000000000,,508;VF30U000000000000,,3008;8AE5B000000000000,,Partner;93623200000000000,2008,Boxer;VF3XS000000000000,,Expert;935FL000000000000,,C3;935SU000000000000,,C3 Aircross;8BCLC000000000000,,C4;8BCMF000000000000,,Berlingo;935CH000000000000,2008,Xsara Picasso;VF7SA000000000000,,3;8A1CB200000000000,2010,Clio;8A1FC000000000000,,Kangoo;93YLSR00000000000,,Logan;93YBSR00000000000,,Sandero;93YHSR00000000000,,Duster;8A1BA100000000000,2008,Mégane;8A1LZB00000000000,,Fluence;93YRHA00000000000,,Captur;8C3GM253000000000,,City;93HFA163000000000,,Civic;93HGE684000000000,,Fit;94DFCUK1300000000,,March;3N1BC11A000000000,2010,Tiida;MNTVCUD4000000000,2010,Frontier;KNAFW412000000000,,Cerato;KMHDC51C000000000,2010,i30;3D4PG6FD000000000,2010,Journey;94DFCAP1500000000,2020,Kicks;94DBCAN1700000000,,Versa;93HRV183000000000,2024,HR-V;9BHGA811000000000,2022,Creta;9BWCB05W000000000,,Gol;9BWAB45U000000000,,Gol Trend;9BWDB45U000000000,,Voyage;9BWLB45U000000000,,Saveiro;9BWAB05Z000000000,,Fox;8AWPB05Z000000000,,Suran;3VWSB49M000000000,2010,Bora;9BWCA41J000000000,,Golf;9BWAG412000000000,,up!;8AWDB42H000000000,,Amarok;WVGSB65N000000000,,Tiguan;3VWCB21C000000000,2008,New Beetle;WVWJD83C000000000,,Passat;9BWAB09N000000000,,Polo;9BRBA42E000000000,,Corolla;8AC90600000000000,,Sprinter;WDDFH330000000000,,Clase B;93XJNKB8T00000000,,L200;WBAVL300000000000,,X1;WBAUA000000000000,2008,Serie 1;WAUAXA8X000000000,,A1;WAUBFC8K000000000,,A4;WAUHA28P000000000,,A3'.Split(';')) {
    $q = $x.Split(','); $a = [McKayCarScan.Modelos]::Reconocer($q[0], '', '', $q[1], '', 0); if ($a.Modelo -ne $q[2] -or $a.Como -notlike 'por el VIN*') { "$($q[0].TrimEnd('0')) -> $($a.Titulo)" } })
Test-Que ($mal.Count -eq 0) "Reconoce los modelos más vistos por el principio del chasis $($mal -join ', ')"
# Batería con el contacto puesto y el motor apagado
foreach ($x in @('12.4V', 'dato'), @('12.1V', 'dato'), @('11.7V', 'dato'), @('11.3V', 'atencion')) {
    $rv = Test-Lento 'sano' $true $null @{ 'ATRV' = $x[0]; '0142' = 'NO DATA'; '010C' = '7E8 04 41 0C 00 00' } ''
    $h = @($rv.Hallazgos | Where-Object { $_.Titulo -like 'Batería*' })
    Test-Que ($h.Count -eq 1 -and $h[0].Nivel -eq $x[1]) "Contacto puesto, $($x[0]) -> $($h[0].Titulo) ($($h[0].Nivel))"
}
# Unidades de la norma: valor crudo 1000 (o -1000 con signo)
foreach ($x in @(0x14, '1000 ohm'), @(0x16, '60 °C'), @(0x17, '10 kPa'), @(0x0B, '1 V'), @(0x96, '-100 °C'), @(0xFD, '-1 kPa'), @(0x7F, '1000')) {
    $n = if ($x[0] -ge 0x80) { 0xFC, 0x18 } else { 0x03, 0xE8 }
    $p6 = [McKayCarScan.Modo06]::Desde([byte[]](0x46, 0x21, 0x80, $x[0], $n[0], $n[1], 0, 0, 0xFF, 0xFF))[0]
    Test-Que ($p6.Detalle -like "*: $($x[1]), límite*" -or $p6.Detalle -like "*: $($x[1] -replace '(\d)(\d{3})', '$1.$2'), límite*") ("Unidad {0:X2}: {1}" -f $x[0], $p6.Detalle)
}

Write-Host '== 5. Ventana con autos virtuales'
$env:CARSCAN_CAPTURAS = Join-Path $dist 'capturas'; $env:CARSCAN_PRUEBAS = Join-Path $PSScriptRoot 'Pantallas.ps1'; $env:CARSCAN_ROMPER = Join-Path $PSScriptRoot 'Romper.ps1'; $env:CARSCAN_SEMILLA = '11'
$p = Start-Process powershell.exe -ArgumentList "-NoProfile -ExecutionPolicy Bypass -Sta -File `"$paquete\McKayCarScan.ps1`" -Prueba" -NoNewWindow -PassThru -Wait
Test-Que ($p.ExitCode -eq 0) "La prueba de la ventana termina bien (código $($p.ExitCode))"
Write-Host '== 5b. La misma ventana con las imágenes de Carimagery (de relleno)'
$paqueteCi = Join-Path $env:TEMP 'McKay CarScan ci'; Remove-Item $paqueteCi -Recurse -Force -ErrorAction SilentlyContinue; Copy-Item $paquete $paqueteCi -Recurse; New-Relleno (Join-Path $paqueteCi 'datos')
Remove-Item (Join-Path $env:LOCALAPPDATA 'McKayCarScan') -Recurse -Force -ErrorAction SilentlyContinue
$env:CARSCAN_CAPTURAS = Join-Path $dist 'capturas-ci'; $env:CARSCAN_SEMILLA = '29'
$p = Start-Process powershell.exe -ArgumentList "-NoProfile -ExecutionPolicy Bypass -Sta -File `"$paqueteCi\McKayCarScan.ps1`" -Prueba" -NoNewWindow -PassThru -Wait
Test-Que ($p.ExitCode -eq 0) "La prueba de la ventana con esas imágenes termina bien (código $($p.ExitCode))"
foreach ($n in '6b-hilux-elegida', '6j-ci', '20', '22', '6a-') { Get-ChildItem $env:CARSCAN_CAPTURAS -Filter "$n*.png" | ForEach-Object { Copy-Item $_.FullName (Join-Path $dist "capturas\ci-$($_.Name)") } }
# La app no deja nada de las pruebas dentro del paquete
Remove-Item (Join-Path $env:LOCALAPPDATA 'McKayCarScan\historial'), (Join-Path $env:LOCALAPPDATA 'McKayCarScan\historial-pruebas') -Recurse -Force -ErrorAction SilentlyContinue

Write-Host '== 6. Zip'
$version = (Get-Content (Join-Path $app 'version.txt') -Raw).Trim()
$zip = Join-Path $dist "McKay-CarScan-$version.zip"
Compress-Archive -Path $paquete -DestinationPath $zip -Force
Test-Que (-not (Get-ChildItem $paquete -Recurse -Include 'obdb*', 'honda*')) 'Las lecturas de autos reales no van dentro de la app'
Write-AvisoDeVersion $zip $version $novedades (Join-Path $dist 'actualizacion.txt')
Test-Que ([McKayCarScan.Actualizador]::Controlar($paquete, $version) -eq '') 'Las pruebas no cambiaron nada adentro del paquete'
Test-Que (Test-Path $zip) "Arma $([IO.Path]::GetFileName($zip)) ($([math]::Round((Get-Item $zip).Length / 1MB, 1)) MB)"

Write-Host '== 7. Como lo abre una persona: .zip recién bajado, doble clic en el .exe y recorrer el menú'
Remove-Item (Join-Path $env:LOCALAPPDATA 'McKayCarScan') -Recurse -Force -ErrorAction SilentlyContinue    # como si nunca se hubiera usado
$casa = Join-Path $env:TEMP 'Mis descargas (ñ)'; Remove-Item -LiteralPath $casa -Recurse -Force -ErrorAction SilentlyContinue
Expand-Archive -LiteralPath $zip -DestinationPath $casa
$suya = Join-Path $casa (Split-Path $paquete -Leaf); New-Relleno (Join-Path $suya 'datos')
Get-ChildItem -LiteralPath $suya -Recurse -File | ForEach-Object { Set-Content -LiteralPath $_.FullName -Stream 'Zone.Identifier' -Value "[ZoneTransfer]`r`nZoneId=3" }    # la marca de «bajado de internet»
Unblock-File -LiteralPath (Join-Path $suya 'McKay CarScan.exe')      # el cartel de Windows que se acepta con «Ejecutar de todas formas»
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes, System.Drawing, System.Windows.Forms
function Save-Pantalla([string]$Nombre) {
    $z = [System.Windows.Forms.Screen]::PrimaryScreen.Bounds; $b = New-Object System.Drawing.Bitmap $z.Width, $z.Height
    $g = [System.Drawing.Graphics]::FromImage($b); $g.CopyFromScreen(0, 0, 0, 0, $b.Size); $g.Dispose(); $b.Save((Join-Path $dist "capturas\$Nombre.png")); $b.Dispose()
}
$UA = [System.Windows.Automation.AutomationElement]
$exe = Start-Process -FilePath (Join-Path $suya 'McKay CarScan.exe') -PassThru
$reloj = [Diagnostics.Stopwatch]::StartNew(); $v = $null
Start-Sleep -Milliseconds 1800; Save-Pantalla '23-0-cargando'
while (-not $v -and $reloj.Elapsed.TotalSeconds -lt 120) {
    Start-Sleep -Milliseconds 500
    $v = $UA::RootElement.FindFirst('Children', (New-Object System.Windows.Automation.PropertyCondition $UA::NameProperty, 'McKay CarScan'))
}
Test-Que ($null -ne $v) "Se abre con doble clic ($([math]::Round($reloj.Elapsed.TotalSeconds)) segundos la primera vez)"
if ($v) {
    $quien = [McKayCarScan.BarraDeTareas]::Leer([IntPtr]$v.Current.NativeWindowHandle, 5); Write-Host "      La ventana dice que es: $quien"; Test-Que ($quien -eq 'PDC.McKayCarScan') 'La barra de tareas la ve como McKay CarScan y no como PowerShell'
    function Get-Pieza([string]$Id) { $v.FindFirst('Descendants', (New-Object System.Windows.Automation.PropertyCondition $UA::AutomationIdProperty, $Id)) }
    Start-Sleep -Seconds 3; $visto = @()
    foreach ($n in 'navInicio', 'navRevisar', 'navCopiar', 'navHistorial', 'btnMas', 'navErrores', 'navVivo', 'navAutos', 'navPiezas', 'navFama', 'navAjustes') {
        $e = Get-Pieza $n; if ($e -and $n -eq 'btnMas') { $e.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke(); Start-Sleep -Milliseconds 800; continue }
        if ($e) { $e.GetCurrentPattern([System.Windows.Automation.SelectionItemPattern]::Pattern).Select(); Start-Sleep -Milliseconds 2500; if (-not $exe.HasExited) { $visto += $n }; if ($n -in 'navInicio', 'navAutos', 'navPiezas') { Save-Pantalla "23-abierta-$n" } }
        else { Write-Host "      no está $n" }
    }
    Test-Que ($visto.Count -eq 10 -and -not $exe.HasExited) "Se recorre todo el menú sin que se cierre ($($visto.Count) de 10)"
    try { $v.GetCurrentPattern([System.Windows.Automation.WindowPattern]::Pattern).Close() } catch { Write-Host "      $_" }
    [void]$exe.WaitForExit(15000)
    Test-Que ($exe.HasExited -and $exe.ExitCode -eq 0 -and -not (Test-Path (Join-Path $env:LOCALAPPDATA 'McKayCarScan\ultimo-error.txt'))) 'Se cierra bien y sin fallas'
}
if (-not $exe.HasExited) { Save-Pantalla '23-no-cerro'; & taskkill.exe /PID $exe.Id /T /F | Out-Null }

Write-Host '== 8. Después de actualizar, la app se abre sola y dice cómo salió'
$AC::Base = $env:CARSCAN_ACTUALIZAR; New-Instalada $inst
if (-not (Test-Path -LiteralPath (Join-Path $cAct 'nueva'))) { [void](Invoke-Bajar) }
$ds = Join-Path $env:LOCALAPPDATA 'McKayCarScan'; New-Item -ItemType Directory $ds -Force | Out-Null
$p = Start-Process powershell.exe -ArgumentList "-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File `"$cAct\Instalar.ps1`" -Destino `"$inst`" -Nueva `"$cAct\nueva`" -Respaldo `"$cAct\anterior`" -Aviso `"$ds\actualizacion.txt`" -Abrir" -WindowStyle Hidden -PassThru
$reloj = [Diagnostics.Stopwatch]::StartNew(); $v2 = $null
while (-not $v2 -and $reloj.Elapsed.TotalSeconds -lt 150) { Start-Sleep -Milliseconds 500; $v2 = $UA::RootElement.FindFirst('Children', (New-Object System.Windows.Automation.PropertyCondition $UA::NameProperty, 'McKay CarScan')) }
Test-Que ($null -ne $v2) "La versión nueva se abre sola ($([math]::Round($reloj.Elapsed.TotalSeconds)) segundos)"
if ($v2) {
    Start-Sleep -Seconds 4; $e = $v2.FindFirst('Descendants', (New-Object System.Windows.Automation.PropertyCondition $UA::AutomationIdProperty, 'txtActualizar')); Save-Pantalla '33-recien-actualizada'
    Test-Que ($e -and $e.Current.Name -eq "Listo: se actualizó de la $version a la 99.0.0.") "Y lo cuenta: $(if ($e) { $e.Current.Name })"
    try { $v2.GetCurrentPattern([System.Windows.Automation.WindowPattern]::Pattern).Close() } catch { Write-Host "      $_" }
    Start-Sleep -Seconds 4
}
Get-Process -Name 'McKay CarScan' -ErrorAction SilentlyContinue | ForEach-Object { & taskkill.exe /PID $_.Id /T /F | Out-Null }
if ($script:Servidor -and -not $script:Servidor.HasExited) { Stop-Process -Id $script:Servidor.Id -Force }

if ($fallas.Count) { Write-Host "FALLARON $($fallas.Count) pruebas"; exit 1 }
Write-Host 'Todas las pruebas pasaron.'
exit 0

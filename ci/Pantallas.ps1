# MCKAY CARSCAN - Pruebas de la ventana: recorren toda la app con autos virtuales, como lo haría una persona, y sacan capturas
# Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE).
# No va en el .zip. Las corre la app misma con -Prueba (variable CARSCAN_PRUEBAS), así usan la ventana y las funciones de verdad.
# Lo pone en marcha ci\Probar.ps1. Con CARSCAN_VISTAZO, en vez de las pruebas, saca solo las pantallas de ese archivo (ci\Escenas.ps1).

$Fallas = New-Object System.Collections.Generic.List[string]
$Capturas = if ($env:CARSCAN_CAPTURAS) { $env:CARSCAN_CAPTURAS } else { Join-Path $env:TEMP 'carscan-capturas' }
New-Item -ItemType Directory $Capturas -Force | Out-Null
function Wait-Ui([int]$Ms) {
    $fin = (Get-Date).AddMilliseconds($Ms)
    do {
        $frame = New-Object System.Windows.Threading.DispatcherFrame
        [void][System.Windows.Threading.Dispatcher]::CurrentDispatcher.BeginInvoke([System.Windows.Threading.DispatcherPriority]::Background, [System.Windows.Threading.DispatcherOperationCallback] { param($f) $f.Continue = $false; $null }, $frame)
        [System.Windows.Threading.Dispatcher]::PushFrame($frame)
        Start-Sleep -Milliseconds 15
    } while ((Get-Date) -lt $fin)
}
function Wait-Tarea([int]$Seg = 90) { $fin = (Get-Date).AddSeconds($Seg); Wait-Ui 200; while ($script:Tarea -and (Get-Date) -lt $fin) { Wait-Ui 100 }; Wait-Ui 300 }
function Invoke-Clic($b) { $b.RaiseEvent((New-Object System.Windows.RoutedEventArgs([System.Windows.Controls.Primitives.ButtonBase]::ClickEvent))) }
function Test-Que([bool]$Cond, [string]$Que) { if ($Cond) { Write-Host "  OK  $Que" } else { Write-Host "  MAL $Que"; $Fallas.Add($Que) } }
function Save-Captura([string]$Nombre) {
    if (-not $script:SinEspera) { Wait-Ui 400 }
    $el = $Win.Content
    $rtb = New-Object System.Windows.Media.Imaging.RenderTargetBitmap([int]$el.ActualWidth, [int]$el.ActualHeight, 96, 96, [System.Windows.Media.PixelFormats]::Pbgra32)
    $rtb.Render($el)
    $enc = New-Object System.Windows.Media.Imaging.PngBitmapEncoder
    $enc.Frames.Add([System.Windows.Media.Imaging.BitmapFrame]::Create($rtb))
    $fs = [IO.File]::Create((Join-Path $Capturas "$Nombre.png")); $enc.Save($fs); $fs.Close()
    Write-Host "  (captura $Nombre)"
}
# Espera a que el auto leído esté armado y parado en el garage
function Wait-Garage { for ($i = 0; $i -lt 100 -and $ui.gaFondo.Preparando; $i++) { Wait-Ui 50 }; $ui.gaFondo.AutoEn(1); Wait-Ui 100 }
# «Ver lo técnico», abierto
function Open-Tecnico { if ($ui.spTecnico.Visibility -ne 'Visible') { Invoke-Clic $ui.btnTecnico; Wait-Ui 150 } }
# La lectura completa, como la hace «Copiar el auto»: pregunta todo y lo guarda
function Read-Completo { $t = $Ses.LeerCompletaYGuardar($script:CarpetaRegistros); $t.Esperar(150000); if ($t.Error) { Write-Host "  (no se pudo: $($t.Error))" }; $t.Resultado }
# Dónde empieza el auto (el paragolpes de adelante), en la ventana
function Get-FrenteAuto { $ui.gaFondo.EnPantalla(524, 0).X }
function Get-BordeDerecho($El) { $El.TranslatePoint((New-Object System.Windows.Point $El.ActualWidth, 0), $Win.Content).X }
# Cuántas imágenes hay de verdad adentro de una parte de la ventana
function Measure-Imagenes($El) {
    $n = 0; if ($El -is [System.Windows.Controls.Image] -or ($El -is [McKayCarScan.AutoVivo] -and [McKayCarScan.Imagenes]::Miniatura($El.Auto))) { $n++ }
    for ($i = 0; $i -lt [System.Windows.Media.VisualTreeHelper]::GetChildrenCount($El); $i++) { $n += Measure-Imagenes ([System.Windows.Media.VisualTreeHelper]::GetChild($El, $i)) }
    $n
}
# Cada imagen, parte por parte y color por color: se tiene que prender esa y ninguna otra
function Test-Capas {
    $dir = Join-Path $AppDir 'datos\piezas'; $malas = @(); $veces = 0; $hoja = $null; $enHoja = 0; $numHoja = 0
    foreach ($f in (Get-ChildItem $dir -Filter '*.txt' | Sort-Object Name)) {
        $id = $f.BaseName; $partes = @([IO.File]::ReadAllLines($f.FullName) | Where-Object { $_ -match '^\S+ [var] ' } | ForEach-Object { $_.Split(' ')[0] } | Select-Object -Unique)
        foreach ($p in $partes) { foreach ($n in @('problema', 'r'), @('atencion', 'a'), @('ok', 'v')) {
            $v = New-Object McKayCarScan.PiezaVista; $v.Id = $id; $v.Titulo = $id; $v.Imagen = $id; $v.Nivel = $n[0]
            foreach ($q in $partes) { $x = New-Object McKayCarScan.ParteVista; $x.Id = $q; $x.Nombre = $q; if ($q -eq $p) { $x.Nivel = $n[0] }; $v.Partes.Add($x) }
            $d = [McKayCarScan.Dibujos]::Pieza($v); $veces++
            if ($null -eq $d -or ([McKayCarScan.Dibujos]::Prendidas -join ' ') -ne "$($p):$($n[1])") { $malas += "$id/$p/$($n[1])" }
        } }
        # Hojas para mirar: cada pieza con su primera parte fallando y el resto bien
        $v = New-Object McKayCarScan.PiezaVista; $v.Id = $id; $v.Titulo = $id; $v.Imagen = $id; $v.Nivel = 'problema'; $k = 0
        foreach ($q in $partes) { $x = New-Object McKayCarScan.ParteVista; $x.Id = $q; $x.Nombre = $q; $x.Nivel = $(if ($k -eq 0) { 'problema' } elseif ($k -eq 1) { 'atencion' } else { 'ok' }); $v.Partes.Add($x); $k++ }
        if (-not $hoja) { $hoja = New-Object System.Windows.Controls.WrapPanel; $hoja.Width = 1500; $enHoja = 0 }
        $b = New-Object System.Windows.Controls.StackPanel; $b.Width = 375; $t = New-Object System.Windows.Controls.TextBlock; $t.Text = $id; $t.Foreground = New-Pincel '#FFFFFF'; $t.FontSize = 18; $t.Margin = 6; [void]$b.Children.Add($t)
        $cc = New-Object System.Windows.Controls.ContentControl; $cc.Content = [McKayCarScan.Dibujos]::Pieza($v); $cc.Margin = 6; [void]$b.Children.Add($cc); [void]$hoja.Children.Add($b); $enHoja++
        if ($enHoja -eq 12) { $numHoja++; Save-Hoja $hoja "21-todas-las-piezas-$numHoja"; $hoja = $null }
    }
    if ($hoja) { $numHoja++; Save-Hoja $hoja "21-todas-las-piezas-$numHoja" }
    Test-Que ($veces -gt 250 -and $malas.Count -eq 0) "Cada parte de cada imagen se prende sola ($veces pruebas) $($malas -join ', ')"
}
function Save-Hoja($Hoja, [string]$Nombre) {
    $Hoja.Measure((New-Object System.Windows.Size(1500, 6000))); $Hoja.Arrange((New-Object System.Windows.Rect(0, 0, 1500, $Hoja.DesiredSize.Height)))
    $x = ConvertTo-Png64 $Hoja; if ($x) { [IO.File]::WriteAllBytes((Join-Path $Capturas "$Nombre.png"), [Convert]::FromBase64String($x)); Write-Host "  (captura $Nombre)" }
}
function Wait-Puente([scriptblock]$Que, [int]$Seg = 20) { $r = [Diagnostics.Stopwatch]::StartNew(); while (-not (& $Que) -and $r.Elapsed.TotalSeconds -lt $Seg) { Wait-Ui 60 }; Wait-Ui 350 }
function Get-Respuesta([string]$N) { $f = Join-Path $CarpetaPuente "respuestas\$N"; Wait-Puente { Test-Path -LiteralPath $f }; if (Test-Path -LiteralPath $f) { [IO.File]::ReadAllText($f) } else { '' } }
function Send-Escape {
    $e = New-Object System.Windows.Input.KeyEventArgs([System.Windows.Input.Keyboard]::PrimaryDevice, [System.Windows.PresentationSource]::FromVisual($Win), 0, [System.Windows.Input.Key]::Escape); $e.RoutedEvent = [System.Windows.Input.Keyboard]::PreviewKeyDownEvent
    $Win.RaiseEvent($e); Wait-Ui 100
}
function Connect-Virtual([string]$Id, [switch]$EnInicio) {
    Show-Pagina 'navInicio'
    Invoke-Cargar 'prueba' $Id
    Wait-Tarea 60
    if ($EnInicio -and $ui.navRevisar.IsChecked) { Show-Pagina 'navInicio'; Wait-Ui 100 } elseif (-not $EnInicio -and $Ses.Obd -and $ui.navInicio.IsChecked) { Show-Pagina 'navRevisar'; Wait-Ui 100 }
}
function Invoke-Revision([string]$Patente, [string]$Km) {
    Show-Pagina 'navRevisar'
    $ui.txtPatente.Text = $Patente; $ui.txtKm.Text = $Km
    Invoke-Clic $ui.btnRevisar
    Wait-Tarea 120
    $script:Revision
}

[McKayCarScan.Modelos]::ArchivoElegidos = Join-Path $Capturas 'autos-elegidos-prueba.tsv'
[McKayCarScan.Lecturas]::Carpeta = Join-Path $Capturas 'McKay CarScan\Lecturas'; $script:CarpetaRegistros = [McKayCarScan.Lecturas]::Carpeta; $script:EscritorioDe = Join-Path $Capturas 'escritorio'; $LecturasTraidas = Join-Path $Capturas 'lecturas-traidas.txt'
Remove-Item (Join-Path $Capturas 'McKay CarScan'), $script:EscritorioDe, $LecturasTraidas -Recurse -Force -ErrorAction SilentlyContinue
[McKayCarScan.Sesion]::CarpetaCopias = Join-Path $Capturas 'copias'
$CarpetaPuente = Join-Path $Capturas 'McKay CarScan\Puente'
[McKayCarScan.Memoria]::Carpeta = Join-Path $Capturas 'McKay CarScan\Memoria'; $MemoriaTraida = Join-Path $Capturas 'memoria-traida.txt'
[McKayCarScan.AutosCopiados]::Carpeta = Join-Path $Capturas 'McKay CarScan\Autos virtuales'; [McKayCarScan.AutosCopiados]::ArchivoClave = Join-Path $Capturas 'huella.key'; $VirtualesTraidos = Join-Path $Capturas 'virtuales-traidos.txt'; Remove-Item $VirtualesTraidos -Force -ErrorAction SilentlyContinue
[McKayCarScan.Historial]::Carpeta = Join-Path $Capturas 'historial'
Remove-Item ([McKayCarScan.Historial]::Carpeta), ([McKayCarScan.Historial]::CarpetaPruebas) -Recurse -Force -ErrorAction SilentlyContinue
Remove-Item ([McKayCarScan.Modelos]::ArchivoElegidos) -ErrorAction SilentlyContinue
$Win.Left = 0; $Win.Top = 0; $Win.Width = 1240; $Win.Height = 760
Start-Autorrevision
$Win.Show()
Wait-Ui 1700
if ($env:CARSCAN_VISTAZO) { . $env:CARSCAN_VISTAZO; $Win.Close(); $SalePruebas = 0; return }      # solo capturas, para mirar el diseño (ci\Vistazo.ps1)
try {
    Write-Host "Base de códigos: $([McKayCarScan.CodigosDb]::Cantidad) ($([McKayCarScan.CodigosDb]::ConDetalle) con explicación)"
    Test-Que ([McKayCarScan.CodigosDb]::Cantidad -gt 9000) 'La base tiene más de 9000 códigos'
    Test-Que ([McKayCarScan.CodigosDb]::ConDetalle -ge 190) 'Hay explicación completa para los códigos más comunes'
    $p420 = [McKayCarScan.CodigosDb]::Buscar('P0420')
    Test-Que ($p420.Conocido -and $p420.Titulo -match 'atalizador') "P0420 en español: $($p420.Titulo)"
    Save-Captura '0-inicio'
    Test-Que ($ui.spMas.Visibility -eq 'Collapsed' -and $ui.btnConectar.IsVisible -and $ui.btnCopiarInicio.IsVisible) 'Al abrir: dos botones, y las herramientas guardadas'
    $l0 = $ui.rlMenu.LuzEn; Show-Pagina 'navHistorial'; Wait-Ui 400; $l1 = $ui.rlMenu.LuzEn; Show-Pagina 'navAjustes'; Wait-Ui 100; $l2 = $ui.rlMenu.Prendida; Show-Pagina 'navInicio'; Wait-Ui 400
    Test-Que ($l1 -gt $l0 -and -not $l2 -and $ui.rlMenu.Prendida -and $ui.rlMenu.LuzEn -eq $l0) "La luz del menú va con la pantalla elegida ($l0, $l1)"
    Invoke-Clic $ui.btnMas; Test-Que ($ui.navVivo.IsVisible -and -not $ui.navOir.IsVisible -and -not $ui.navPuente.IsVisible) '«Más herramientas» se abre, sin «Escuchar al auto» ni «Aprender con Claude»'; Save-Captura '0c-mas-herramientas'; Invoke-Clic $ui.btnMas; Show-Pagina 'navVivo'; Test-Que ($ui.navVivo.IsVisible) 'Y se abre sola si se entra a una de ellas'; Show-Pagina 'navInicio'; Test-Que ($ui.spMas.Visibility -eq 'Collapsed') 'Al salir se guarda sola'
    Invoke-Clic $ui.btnAdaptador; Test-Que ($ui.bxAdaptador.IsVisible -and $ui.rbAuto.IsChecked -and $ui.txtBtnAdaptador.Text -eq 'Adaptador') '«Adaptador» abre su cuadro: de entrada, lo busca solo'; Save-Captura '0b-adaptador'
    $ui.rbPuerto.IsChecked = $true
    Test-Que ($ui.cbBaudios.SelectedItem -eq 'Automática' -and @($ui.cbPuerto.Items | Where-Object { $_.Tag -notmatch '^COM\d+$' }).Count -eq 0) "Lista los puertos: $(@($ui.cbPuerto.Items | ForEach-Object { $_.Content }) -join ', ')"
    Save-Captura '0b-elegir-puerto'
    $ui.rbWifi.IsChecked = $true; Test-Que ($ui.spWifi.IsVisible -and -not $ui.spPuerto.IsVisible -and $ui.txtBtnAdaptador.Text -eq 'Adaptador: WiFi') "El botón dice con qué se conecta: $($ui.txtBtnAdaptador.Text)"
    Invoke-Clic $ui.btnAyuda; Test-Que ($ui.bxAyuda.IsVisible -and -not $ui.bxAdaptador.IsVisible) 'La ayuda cierra el otro cuadro'; Save-Captura '0b-ayuda'
    Send-Escape; Test-Que (-not $ui.bxAyuda.IsVisible) 'Y se cierra con Escape'
    $ui.rbAuto.IsChecked = $true; Test-Que ($ui.txtBtnAdaptador.Text -eq 'Adaptador' -and $ui.txtSinAutos.IsVisible -and -not $ui.btnVerTodos.IsVisible) 'Sin ninguno revisado, «Tus autos» dice qué va a haber ahí'
    Invoke-Clic $ui.btnCargarVirtual; Wait-Ui 200; $l = @($ui.icElegirPrueba.ItemsSource); Test-Que ($ui.bxElegirAuto.IsVisible -and $l.Count -eq 8 -and $ui.txtElegirSinMios.IsVisible -and @($l | Where-Object { $_.Foto -and $_.Titulo -match ' \d{4}$' -and $_.Pie -and $_.Tiene }).Count -eq 8 -and $l[1].Tiene -like 'Tiene 3 fallas:*P0420*Luz de falla prendida') "Para elegir hay 7 de prueba, con su foto y qué tiene cada uno: $(@($l | ForEach-Object Titulo) -join ', ')"; Save-Captura '0d-elegir-auto'
    Send-Escape; Test-Que (-not $ui.bxElegirAuto.IsVisible -and -not $script:Tarea) 'Con Escape se cierra sin cargar nada'

    Write-Host '--- Auto con fallas (Corolla)'
    Connect-Virtual 'fallas'
    Test-Que ([bool]$Ses.Obd) 'Se conecta al auto virtual'
    Test-Que ($ui.navRevisar.IsChecked -and $script:Revision -and $ui.spResultado.Visibility -eq 'Visible' -and $ui.spRevisar.Children[0].Name -eq 'spResultado' -and $script:Revision.Codigos.Count -eq 4) 'Al conectar revisa solo y muestra el resultado'
    Test-Que ($ui.txtRevisarBtn.Text -eq 'Revisar de nuevo' -and $ui.txtRevPaso.Text -like 'Revisado a las*') "El botón cambia: $($ui.txtRevPaso.Text)"
    Test-Que (@([McKayCarScan.Historial]::Leer()).Count -eq 0 -and (Test-Path $Ses.UltimoInforme)) 'El auto virtual no queda en el historial, pero el informe se puede abrir'
    $antes = $Ses.UltimoInforme; $cuantos = @([McKayCarScan.Historial]::Leer()).Count; $pedidos = $Ses.Registrador.Texto(0).Length
    $ui.txtPatente.Text = 'AB999ZZ'; $ui.txtKm.Text = '150.000'; $ui.txtNotas.Text = 'Prueba de notas'
    Test-Que ($ui.btnGuardarDatos.Visibility -eq 'Visible') 'Al escribir la patente ofrece agregarla al informe'
    Save-Captura '1c-agregar-datos'
    Invoke-Clic $ui.btnGuardarDatos
    $h = Get-Content $Ses.UltimoInforme -Raw -Encoding UTF8
    Test-Que ($h -match 'AB999ZZ' -and $h -match 'Prueba de notas' -and $h -match 'data:image/png;base64' -and $script:Revision.Patente -eq 'AB999ZZ') 'El informe queda con la patente, las notas y la imagen'
    Test-Que (@([McKayCarScan.Historial]::Leer()).Count -eq $cuantos -and -not (Test-Path $antes) -and $ui.btnGuardarDatos.Visibility -eq 'Collapsed') 'No duplica la revisión en el historial'
    Test-Que ($Ses.Registrador.Texto(0).Length -eq $pedidos) 'No le vuelve a preguntar nada al auto'
    Connect-Virtual 'fallas'
    Test-Que ($ui.txtPatente.Text -eq 'AB999ZZ' -and $script:Revision.Patente -eq 'AB999ZZ') 'Si se reconecta al mismo auto, conserva la patente'
    Connect-Virtual 'sano'
    Test-Que ($ui.txtPatente.Text -eq '' -and $script:Revision.Patente -eq '' -and $script:Revision.Notas -eq '') 'Si es otro auto, no le pone la patente del anterior'
    $ui.txtPatente.Text = 'AA111BB'; Invoke-Clic $ui.btnGuardarDatos; $ui.txtPatente.Text = 'AC333DD'
    Connect-Virtual 'fallas'
    Test-Que ($script:Revision.Patente -eq 'AC333DD') 'Si la patente se escribe antes de conectar, la usa'
    $ui.txtKm.Text = '80000'; Invoke-Clic $ui.btnGuardarDatos
    Invoke-Clic $ui.btnDesconectar; Wait-Ui 200
    $informeA = $Ses.UltimoInforme
    $ui.txtPatente.Text = 'AD444EE'
    Test-Que ($ui.btnGuardarDatos.Content -like 'Agregar al informe del *Corolla*') "Desconectado, el botón dice a qué auto se lo agrega: $($ui.btnGuardarDatos.Content)"
    Save-Datos $false
    Test-Que ((Test-Path $informeA) -and $script:Revision.Patente -eq 'AC333DD') 'Escribir la patente del próximo auto no cambia el informe del anterior'
    Connect-Virtual 'sinrespuesta'
    Test-Que (-not $script:Revision -and @($ui.lstCodigos.ItemsSource).Count -eq 0 -and -not $ui.icFicha.ItemsSource -and $ui.txtSinCodigos.Text -notlike 'El auto no informó*') 'Si el auto nuevo no contesta, no quedan a la vista los datos del anterior'
    Connect-Virtual 'sano'
    Test-Que ($script:Revision.Patente -eq 'AD444EE' -and $script:Revision.KmTablero -eq '' -and $ui.txtKm.Text -eq '') 'Al auto nuevo le pone su patente, pero no los km del anterior'
    $obdSano = $Ses.Obd
    # El adaptador pasó a otro auto sin desconectar, y la primera revisión falla
    $c = New-Object McKayCarScan.CanalVirtual([McKayCarScan.AutoVirtual]::Crear('fallas'))
    $ui.txtKm.Text = '120000'; Invoke-Clic $ui.btnGuardarDatos
    $Ses.Obd = $null
    Start-Revision
    Test-Que ($ui.bxRevError.Visibility -eq 'Visible') 'Sin conexión, la revisión avisa'
    $otro = New-Object McKayCarScan.Obd($c); $otro.Conectar($null); $Ses.Obd = $otro
    Start-Revision; Wait-Tarea 60
    Test-Que ($script:Revision.Vin -eq '9BRBD48E2C2512345' -and $script:Revision.Patente -eq '' -and $script:Revision.KmTablero -eq '' -and $ui.txtPatente.Text -eq '') 'Si el chasis es otro, no usa la patente ni los km del auto anterior aunque no se haya vuelto a conectar'
    Show-Pagina 'navInicio'
    Test-Que ($ui.txtIrRevisar.Text -eq 'Ver el resultado') 'Desde Inicio se puede volver al resultado'
    Wait-Garage; Test-Que ($ui.gaFondo.Visibility -eq 'Visible' -and $ui.bdLiso.Visibility -eq 'Collapsed' -and $ui.gaFondo.Muestra -eq $ui.gaFondo.Auto.Id -and $ui.gaFondo.Auto.Id -eq (Get-Forma $script:Revision)) "En Inicio se ve el auto conectado, en el garage ($($ui.gaFondo.Muestra))"
    Test-Que ($ui.spInicioLee.Visibility -ne 'Visible' -and $ui.icInicioCuadros.Visibility -eq 'Visible' -and @($ui.icInicioCuadros.ItemsSource).Count -eq 4 -and (Get-BordeDerecho $ui.bxInicioRes) -le (Get-FrenteAuto) + 90) "Con el resumen, y el texto a la izquierda del auto ($([int](Get-BordeDerecho $ui.bxInicioRes)) y $([int](Get-FrenteAuto)))"
    Save-Captura '1-conectado'
    $rv = Invoke-Revision 'AB123CD' ''
    Test-Que ($rv -and $rv.Resultado -eq 'problema') "Resultado rojo ($($rv.Resultado))"
    Test-Que (@($rv.Codigos | Where-Object { $_.Codigo -eq 'P0420' }).Count -eq 2) 'Lee P0420 guardado y permanente'
    Test-Que (@($rv.Codigos | Where-Object { $_.Codigo -eq 'P0300' -and $_.Tipo -eq 'Pendiente' }).Count -eq 1) 'Lee P0300 pendiente'
    Test-Que ($rv.Vin -eq '9BRBD48E2C2512345') 'Lee el VIN'
    Test-Que ($rv.Auto.Modelo -eq 'Corolla' -and $rv.Auto.Como -eq 'por el VIN' -and $ui.txtModelo.Text -like 'Toyota Corolla*') "Reconoce el modelo por el VIN: $($ui.txtModelo.Text) · $($ui.txtModeloComo.Text)"
    Test-Que ($rv.Foto -and $rv.Foto.CodigoQueLaProvoco -eq 'P0171') 'Lee la foto del momento de la falla'
    Test-Que (@($ui.icHallazgos.ItemsSource).Count -eq 2 -and @($ui.icHallazgos.ItemsSource | Where-Object { -not $_.Certeza -or $_.Titulo -like 'Tiene *' }).Count -eq 0 -and $ui.txtHallazgos.Text -eq 'También se encontró') "Aparte de las fallas, lo demás que encontró, y qué tan seguro es: $(@($ui.icHallazgos.ItemsSource | ForEach-Object Titulo) -join ' · ')"
    Test-Que (@($ui.icCuadros.ItemsSource).Count -eq 6 -and @($ui.icCuadros.ItemsSource)[0].Titulo -eq 'Kilómetros' -and @($ui.icCuadros.ItemsSource)[1].Valor -eq '3 fallas' -and @($ui.icCuadros.ItemsSource)[4].Valor -eq 'Hace 9.120 km' -and @($ui.icCuadros.ItemsSource)[5].Valor -eq '14,1 V') "Los cuadros de arriba: $(@($ui.icCuadros.ItemsSource | ForEach-Object { "$($_.Titulo): $($_.Valor)" }) -join ' · ')"
    Test-Que ($Ses.UltimoInforme -and (Test-Path $Ses.UltimoInforme)) 'Guarda el informe'
    Save-Captura '2-revision'
    # El informe entero, en una sola pantalla
    $h = @($ui.icHistoria.ItemsSource); $co = @($ui.icCompuInf.ItemsSource)
    Test-Que (@($ui.icFallas.ItemsSource).Count -eq 1 -and $ui.icFallas.ItemsSource[0].VerParte -eq 'Collapsed' -and $ui.icFallas.ItemsSource[0].Filas.Count -eq 3 -and $ui.icFallas.ItemsSource[0].Filas[0].Codigo -eq 'P0420' -and $ui.txtCompuInf.Text -like 'Se leyó 1 de 7, y una tiene algo para revisar*' -and $co.Count -eq 7 -and $co[0].Valor -eq '3 fallas' -and $h.Count -eq 2 -and @($ui.icFallasLuz.ItemsSource | Where-Object { $_.Nombre -eq 'Foto del momento de la falla' -and $_.Valor -eq 'P0171' }).Count -eq 1 -and $h[0].Filas[0].Valor -like '9.120*' -and @($ui.icHistoriaTodo.ItemsSource).Count -eq 4 -and @($ui.icMotorInf.ItemsSource).Count -ge 3) "Fallas, computadoras, historia y motor, todo junto. $($ui.txtCompuInf.Text)"
    Test-Que ($ui.spSumar.Visibility -eq 'Collapsed' -and $ui.txtTira.Text -like 'Falta el airbag*' -and $ui.btnTira.Content -eq 'Leer el airbag' -and $ui.btnCopiarEste.Visibility -eq 'Visible' -and ($Win.ActualWidth -lt 1200 -or -not $ui.cbResultado.Apilada)) "Con el motor en marcha dice que falta el airbag, y ofrece copiarlo: $($ui.txtTira.Text)"
    # El orden: fallas, lo demás, km e historia, motor, modelo. Lo otro queda en «Ver el detalle»
    $y = @(foreach ($x in 'cdFallas', 'cdHallazgos', 'cdKmInforme', 'cdHistoria', 'cdMotorInforme', 'spSonda', 'cdFicha', 'cdAvisos', 'btnTecnico') { $ui[$x].TransformToAncestor($ui.spRevisar).Transform((New-Object System.Windows.Point 0, 0)).Y })
    Test-Que ((($y | Sort-Object) -join ' ') -eq ($y -join ' ') -and -not $ui.cdCompuInforme.IsVisible -and $ui.cdFicha.IsVisible) "El informe va en orden, y el detalle queda cerrado ($(@($y | ForEach-Object { [int]$_ }) -join ', '))"
    Test-Que ($ui.btnLlamado.IsVisible -and $ui.txtLlamado.Text -like 'La marca llamó a revisar este modelo: airbag Takata*' -and @($ui.icSonda.ItemsSource).Count -eq 1 -and $ui.icSonda.ItemsSource[0].Nota -eq 'Máximo 450') "Arriba, el llamado de la marca. Y el catalizador contra su límite: $($ui.icSonda.ItemsSource[0].Valor), $($ui.icSonda.ItemsSource[0].Nota)"
    Invoke-Clic $ui.btnLlamado; Wait-Ui 100; Test-Que ($ui.pgRevisar.VerticalOffset -gt 600) 'Tocarlo lleva al aviso'
    Show-Seccion 'cdCompuInforme'; Test-Que ($ui.spTecnico.IsVisible -and $ui.cdCompuInforme.IsVisible -and $ui.btnTecnico.Content -eq 'Ocultar el detalle') 'Si algo está en el detalle, se abre solo'; Set-Detalle $false
    foreach ($x in @('cdFallas', '2c-informe-fallas'), @('cdCompuInforme', '2d-informe-computadoras'), @('cdHistoria', '2e-informe-historia'), @('cdMotorInforme', '2f-informe-motor')) { Show-Seccion $x[0]; Save-Captura $x[1] }
    Test-Que ($ui.pgRevisar.VerticalOffset -gt 800) 'Los cuadros de arriba llevan a su parte'
    Show-CodigoDeLaRevision 'P0171'; Test-Que ($ui.navErrores.IsChecked -and $ui.lstCodigos.SelectedItem.Codigo -eq 'P0171') 'Tocar una falla abre su explicación'; $ui.lstCodigos.SelectedIndex = -1
    Show-Pagina 'navErrores'
    Test-Que (@($ui.lstCodigos.ItemsSource).Count -eq 3 -and @($ui.lstCodigos.ItemsSource)[0].Sub -eq 'Motor · guardado, permanente') "Lista los 3 códigos sin repetir: $(@($ui.lstCodigos.ItemsSource)[0].Sub)"
    Wait-Garage; Test-Que ($ui.lstCodigos.SelectedIndex -eq -1 -and $ui.svDetalle.Visibility -eq 'Collapsed' -and $ui.gaFondo.Rotulos.Cuantos -eq 2 -and $ui.gaFondo.Rotulos.Dibujados -eq 2 -and @($ui.gaFondo.Rotulos.Textos)[0] -match 'P0171 y P0300|P0420') "Primero se ve el auto con las fallas marcadas: $(@($ui.gaFondo.Rotulos.Textos) -join ' · ')"
    Save-Captura '3a-errores-en-el-auto'
    $ui.lstCodigos.SelectedIndex = 0; Wait-Ui 300
    Test-Que ($ui.svDetalle.Visibility -eq 'Visible' -and $ui.btnDetFicha.Visibility -eq 'Visible') 'Al tocar una se abre, y tiene su «¿De dónde sale?»'
    Test-Que ($ui.txtDetTitulo.Text -like 'Eficiencia del sistema del catalizador*' -and $ui.gaFondo.Velo -gt 0.9) "Muestra el detalle, con el fondo oscurecido: $($ui.txtDetTitulo.Text)"
    Test-Que ($ui.bxDetMecanico.Visibility -eq 'Visible') 'Dice qué decirle al mecánico'
    Save-Captura '3-errores'
    Invoke-Clic $ui.btnDetFicha; Wait-Ui 200
    Test-Que ($ui.bxFicha.Visibility -eq 'Visible' -and $ui.txtFichaTitulo.Text -like 'P0420*' -and @($ui.icFichaFuentes.ItemsSource).Count -ge 2) "La ficha dice de dónde sale: $($ui.txtFichaCerteza.Text). $($ui.txtFichaPorque.Text)"
    Save-Captura '3b-de-donde-sale'
    Invoke-Clic $ui.btnFichaCerrar
    Test-Que ($ui.bxFicha.Visibility -eq 'Collapsed') 'La ficha se cierra'
    Show-Ficha 'red:nada:000'; Test-Que ($ui.bxFicha.Visibility -eq 'Visible' -and $ui.txtFichaTitulo.Text -eq 'De esto no hay ficha') 'Una ficha que falta no rompe nada'; Invoke-Clic $ui.btnFichaCerrar
    Invoke-Clic $ui.btnErrEnAuto; Wait-Ui 300; Test-Que ($ui.svDetalle.Visibility -eq 'Collapsed' -and $ui.gaFondo.Velo -eq 0 -and $ui.lstCodigos.SelectedIndex -eq -1) '«Ver en el auto» vuelve al auto con las fallas marcadas'
    $ui.lstCodigos.SelectedIndex = 0; Wait-Ui 200
    Show-Pagina 'navVivo'
    Invoke-Clic $ui.btnVivo
    Wait-Ui 2500
    Test-Que ((@($script:Tiles.Keys | Sort-Object) -join ' ') -eq '5 7 12 66') "«Lo importante» son cuatro: $(@($script:Tiles.Keys | ForEach-Object { [McKayCarScan.Vivo]::Nombre($_) }) -join ', ')"
    $rpm = $Ses.ValorDe(0x0C)
    Test-Que ([bool]$rpm -and $rpm.Valor -gt 300) "Lee las RPM en vivo ($($rpm.Texto))"
    Test-Que (@($script:Tiles.Values | Where-Object { $_.Grafico.Puntos -ge 2 }).Count -eq 4) 'Cada dato tiene su gráfico'
    Test-Que ($script:Tiles[0x07].ChipT.Text -eq 'Fuera de rango' -and $script:Tiles[0x42].ChipT.Text -eq 'En rango' -and -not @($script:Tiles.Values | Where-Object { $_.ChipT.Text -in 'Normal', 'Raro', 'Mal', 'Bien' }).Count) "Compara solo con lo que tiene fuente, y no dice «normal»: $(@($script:Tiles.Keys | ForEach-Object { "$([McKayCarScan.Vivo]::Nombre($_)): $($script:Tiles[$_].ChipT.Text)" }) -join ' · ')"
    $Ses.MarcarPerdido()
    Wait-Ui 900
    Test-Que (@($script:Tiles.Values | Where-Object { $_.Unidad.Text -eq 'sin datos' -and $_.Valor.Text -eq '—' }).Count -eq $script:Tiles.Count) 'Si dejan de llegar los datos, no deja el último valor clavado'
    Save-Captura '4d-sin-datos'
    Invoke-Clic $ui.btnVivo; Invoke-Clic $ui.btnVivo
    Wait-Ui 3500
    Test-Que ($script:Tiles[0x0C].Valor.Text -ne '—') 'Al empezar de nuevo vuelve a mostrar los valores'
    Save-Captura '4-en-vivo'
    foreach ($x in 'tabVivoMezcla', 'tabVivoAire', 'tabVivoTodo') { $ui[$x].IsChecked = $true; Wait-Ui 1800; Test-Que ($script:Tiles.Count -ge 1 -and @($script:Tiles.Values | Where-Object { $_.Grafico.Puntos -ge 1 }).Count -ge 1) "$($ui[$x].Content): $($script:Tiles.Count) datos"; Save-Captura "4-$x" }
    $ui.tabVivoImportante.IsChecked = $true
    Invoke-Clic $ui.btnVivo
    Show-Pagina 'navRevisar'
    Test-Que (@($ui.icFicha.ItemsSource | Where-Object { $_.Valor -eq '9BRBD48E2C2512345' }).Count -eq 1) 'Los datos del auto muestran el VIN'
    $ui.cdFicha.BringIntoView(); Save-Captura '5-ficha'; $ui.pgRevisar.ScrollToHome()
    Wait-Ui 400
    $va = $ui.ccAuto.Content; $re = $script:Repaso; Test-Que ($va -is [McKayCarScan.Escenario] -and $re.Modo -eq 'resultado' -and @($re.Tarjetas | Where-Object { $_.Fija }).Count -eq 7 -and @($va.Textos).Count -ge 5 -and -not @($re.Tarjetas | Where-Object { $_.Cosas.Count -and "$($_.Nombre): $($_.Estado)" -notin @($va.Textos) }).Count) "El auto con sus tarjetas; si no entran todas, sale una gris: $(@($va.Textos) -join ' · ')"
    Test-Que ($re.Buscar('motor').Nivel -eq 'problema') "El motor sale en rojo: $($re.Buscar('motor').Estado)"
    Test-Que ($re.Buscar('frenos').Nivel -eq 'info') "Frenos en gris si no contestó: $($re.Buscar('frenos').Estado)"
    Test-Que ($ui.ccTablero.Content -ne $null -and $ui.ccTablero.Content.Children.Count -eq 2) 'Muestra solo lo que se lee: temperatura y batería'
    $luces = [McKayCarScan.Resumen]::Luces($rv)
    Test-Que (@($luces | Where-Object { $_.Valor }).Count -eq 2 -and $luces.Count -eq 2) "Los valores leídos ($(@($luces | ForEach-Object Valor) -join ' '))"
    Test-Que (-not $re.Buscar('red') -or $re.Buscar('red').Nivel -ne 'ok') 'La comunicación entre computadoras no sale en verde si no se les preguntó a todas'
    $pz = @($ui.icPiezas.ItemsSource)
    Test-Que ($pz.Count -eq 2 -and (@($pz | ForEach-Object Titulo | Sort-Object) -join ', ') -eq 'Escape, Motor de 4 cilindros' -and @($pz | Where-Object { $_.VerDibujo -ne 'Visible' }).Count -eq 0) "Piezas del Corolla: $(@($pz | ForEach-Object { "$($_.Titulo) ($($_.Donde))" }) -join ', ')"
    $m1 = @($pz | Where-Object { $_.Titulo -like 'Motor*' })[0]; $e1 = @($pz | Where-Object { $_.Titulo -eq 'Escape' })[0]
    Test-Que ($m1.Donde -eq 'Cilindro 2' -and $m1.VerBarras -eq 'Visible' -and $m1.Dice -like '*P0300*' -and $e1.Donde -eq 'Catalizador' -and $e1.Codigo -eq 'codigo|P0420') "Marca solo el cilindro 2 y el catalizador: $($m1.Dice -replace "`n", ' / ')"
    Test-Que ($ui.bxPiezasSueltos.Visibility -eq 'Visible' -and $ui.txtPiezasSueltos.Text -like '*P0171*') 'El P0171 no señala una pieza: lo dice aparte y no pone un dibujo'
    Open-Tecnico; Test-Que ((Measure-Imagenes $ui.icPiezas) -ge 2) "Las imágenes están en la pantalla ($(Measure-Imagenes $ui.icPiezas))"
    Invoke-Clic $ui.btnPiezasBien; Wait-Ui 300
    Test-Que ($ui.icPiezasBien.Visibility -eq 'Visible' -and @($ui.icPiezasBien.ItemsSource).Count -eq $script:PiezasBuenas.Count -and $script:PiezasBuenas.Count -ge 1) "Las que dieron bien se abren aparte: $(@($script:PiezasBuenas | ForEach-Object Titulo) -join ', ')"
    $ui.icPiezasBien.BringIntoView(); Save-Captura '2e-piezas-bien'
    Invoke-Clic $ui.btnPiezasBien
    Show-CodigoDeLaRevision 'P0300'; Wait-Ui 200
    Test-Que ($ui.lstCodigos.SelectedItem.Codigo -eq 'P0300' -and $ui.pgErrores.Visibility -eq 'Visible') 'Desde la pieza se llega al código'
    Show-Pagina 'navRevisar'; Wait-Ui 200
    Test-Que ($va.Lineas -eq @($re.Tarjetas | Where-Object { $_.Nivel -in 'problema', 'atencion' }).Count -and $va.Viendo -and $va.Viendo.Titulo -eq $re.Cosas[0].Titulo) "Una línea por cada tarjeta con algo ($($va.Lineas)), y abre lo más importante: $($va.Viendo.Titulo)"
    $mal = @(); $todas = 0; foreach ($t in @($re.Tarjetas | Where-Object { $_.Cosas.Count })) { if ($va.Elegida -ne $t.Id) { $va.Elegir($t.Id) }; $vistas = @(); foreach ($i in 1..$t.Cosas.Count) { $vistas += $t.Cosas.IndexOf($va.Viendo); $va.Mover(1); if ($va.Elegida -ne $t.Id) { $mal += "de $($t.Id) pasó a $($va.Elegida)" } }; $todas += $vistas.Count; if (@($vistas | Select-Object -Unique).Count -ne $t.Cosas.Count -or $vistas -contains -1 -or $t.Cosas.IndexOf($va.Viendo) -ne $vistas[0]) { $mal += "$($t.Id): $($vistas -join ' ')" } }; Test-Que (-not $mal.Count -and $todas -eq $re.Cosas.Count) "Las flechas recorren la parte elegida y no pasan solas a otra; entre todas las partes se ven las $($re.Cosas.Count) $($mal -join ', ')"
    $va.Elegir('bateria'); Wait-Ui 100; Test-Que ($va.Elegida -eq 'bateria' -and $va.Viendo.Texto -and $va.Lineas -eq @($re.Tarjetas | Where-Object { $_.Nivel -in 'problema', 'atencion' }).Count + 1) "Lo que está bien no lleva línea hasta que se toca: $($va.Viendo.Titulo). $($va.Viendo.Texto)"; Save-Captura '2a-lo-que-esta-bien'; $va.Elegir('motor'); Wait-Ui 100
    # En ningún auto el punto cae afuera del dibujo
    $afuera = @(foreach ($x in [McKayCarScan.Imagenes]::Todas) { $k = [McKayCarScan.Imagenes]::Contorno($x.Id).Cuerpo; foreach ($q in 'refrigeracion', 'motor', 'bateria', 'frenos', 'tablero', 'escape', 'tanque', 'direccion', 'caja', 'airbag', 'carroceria', 'red') { $z = [McKayCarScan.Lugares]::De($x, $q); if ($z.X -lt $k.X -or $z.X -gt $k.X + $k.Width -or $z.Y -lt $k.Y -or $z.Y -gt $k.Y + $k.Height) { "$($x.Id) $q" } } })
    Test-Que ($afuera.Count -eq 0) "En los $([McKayCarScan.Imagenes]::Todas.Count) autos las líneas llegan al auto $(@($afuera | Select-Object -First 8) -join ', ')"
    Test-Que ((Get-Content $Ses.UltimoInforme -Raw -Encoding UTF8) -match 'data:image/png;base64') 'El informe lleva la imagen del resumen'
    $ui.pgRevisar.ScrollToVerticalOffset(300)
    Save-Captura '2b-resumen-visual'
    Open-Tecnico; $ui.cdPiezas.BringIntoView(); Save-Captura '2c-piezas'
    $ui.bxPiezasSueltos.BringIntoView(); Save-Captura '2c2-piezas-abajo'
    $ui.ccMezcla.BringIntoView(); Save-Captura '2d-mezcla'
    Test-Que ($ui.cdBien.IsVisible -and @($ui.icBien.ItemsSource).Count -gt 0) "Lo que está bien queda en el detalle ($(@($ui.icBien.ItemsSource).Count))"
    $ui.pgRevisar.ScrollToVerticalOffset(0)
    Test-Que ($ui.spTecnico.Visibility -eq 'Visible' -and $ui.btnTecnico.Content -eq 'Ocultar el detalle') 'El detalle se abre cuando se pide'
    Test-Que (@($ui.icModo06.ItemsSource).Count -ge 10) "La ficha muestra los autochequeos del modo 06 ($(@($ui.icModo06.ItemsSource).Count))"
    Test-Que (@($rv.Hallazgos | Where-Object { $_.Titulo -eq 'El motor contó fallas de encendido' }).Count -eq 0 -and [McKayCarScan.Resumen]::NivelPorCilindro($rv)[2] -eq 'atencion') 'Las fallas de encendido del cilindro 2 ya las marcó el motor con su código: no se repiten'
    Test-Que (@($rv.Hallazgos | Where-Object { $_.Titulo -like 'Un autochequeo no pasa*' }).Count -eq 1) 'Ve que el catalizador no pasa (modo 06)'
    Test-Que (@($rv.Hallazgos | Where-Object { $_.Titulo -like 'La computadora agrega nafta (*' }).Count -ge 1) 'Detecta la mezcla pobre'
    Test-Que ($rv.EsVirtual -and $ui.bxModoPrueba.Visibility -eq 'Visible' -and $ui.txtResSub.Text -like 'AUTO VIRTUAL*') 'Muestra bien claro que es un auto virtual'
    Test-Que ((Get-Content $Ses.UltimoInforme -Raw -Encoding UTF8) -match 'PRUEBA CON UN AUTO VIRTUAL') 'El informe dice que es un auto virtual'
    $ui.txtModo06.BringIntoView(); Save-Captura '5b-ficha-modo06'
    Invoke-Clic $ui.btnTecnico; Test-Que ($ui.spTecnico.Visibility -eq 'Collapsed') 'Y se vuelve a guardar'

    Write-Host '--- Cuántas veces arrancó el motor (Corolla)'
    Test-Que ($rv.Arranques -eq 21480 -and $ui.cdArranques.Visibility -eq 'Visible' -and $ui.txtArrTitulo.Text -eq 'El motor arrancó 21.480 veces' -and $ui.txtArrDetalle.Text -like 'Anotá los km*') "$($ui.txtArrTitulo.Text). $($ui.txtArrDetalle.Text)"
    $ui.txtKm.Text = '141.000'; Invoke-Clic $ui.btnGuardarDatos
    Test-Que ($ui.txtArrDetalle.Text -like 'Con 141.000 km, da 6,6 km por cada arranque*' -and (Get-Content $Ses.UltimoInforme -Raw -Encoding UTF8) -match 'Arranques del motor</th><td>21.480 \(6,6 km cada uno\)') "Con los km compara: $($ui.txtArrDetalle.Text)"
    $ui.cdArranques.BringIntoView(); Save-Captura '27-arranques'
    Invoke-Clic $ui.btnArrFicha; Wait-Ui 200; Test-Que ($ui.bxFicha.Visibility -eq 'Visible' -and @($ui.icFichaFuentes.ItemsSource).Count -eq 2) 'Dice de dónde sale el contador'; Save-Captura '27b-arranques-ficha'; Invoke-Clic $ui.btnFichaCerrar
    # Pocos km para tantos arranques
    $guardado = $rv.Arranques; $rv.Arranques = 88000; [McKayCarScan.Evaluador]::Evaluar($rv); Show-Informe $rv
    Test-Que ($rv.Km.Resultado -eq 'nosesabe' -and $rv.Km.Nivel -eq 'info' -and $rv.JuicioArranques.Nivel -eq 'info' -and $ui.txtKmInfTitulo.Text -eq $rv.Km.Titulo) "Muchos arranques: se muestra la cuenta y no cambia lo que se dice de los km. $($rv.Km.Titulo)"
    Save-Captura '27c-muchos-arranques'
    $rv.Arranques = $guardado; $rv.ArranquesComo = 'noinforma'; [McKayCarScan.Evaluador]::Evaluar($rv); Show-Informe $rv
    $uso = @($ui.icHistoriaTodo.ItemsSource | Where-Object { $_.Titulo -like 'Uso*' })[0]; Test-Que ($ui.cdArranques.Visibility -eq 'Collapsed' -and $uso.Pie -like '*cuántas veces arrancó*' -and -not @($ui.icHistoria.ItemsSource | Where-Object { $_.Pie -like '*no informa*' }).Count) "Lo que no informa lo dice en el detalle, y no arriba: $($uso.Pie)"
    $rv.ArranquesComo = 'leido'; [McKayCarScan.Evaluador]::Evaluar($rv); Show-Informe $rv

    Write-Host '--- Batería al arrancar (Corolla)'
    Show-Pagina 'navVivo'
    Invoke-Clic $ui.btnBateria; Wait-Ui 200
    Test-Que ($ui.bxBateria.Visibility -eq 'Visible' -and $ui.txtBatTexto.Text -like 'Con el motor apagado*' -and $ui.ugBateria.Visibility -eq 'Collapsed') 'Explica cómo se hace antes de empezar'
    Save-Captura '28-bateria-antes'
    Invoke-Clic $ui.btnBatEmpezar
    $ahora = $false; for ($i = 0; $i -lt 120 -and $script:Tarea -and -not $ahora; $i++) { Wait-Ui 50; $ahora = $ui.txtBatPaso.Text -like '¡Ahora!*' }
    Test-Que ($ahora -and $ui.btnBatEmpezar.Content -eq 'Cancelar' -and $ui.btnBatEmpezar.IsEnabled -and -not $ui.btnVivo.IsEnabled) "Avisa cuándo dar arranque: $($ui.txtBatPaso.Text)"
    Wait-Ui 900; $script:SinEspera = $true; Save-Captura '28b-bateria-ahora'; $script:SinEspera = $false
    Wait-Tarea 60
    $b = $Ses.Bateria
    Test-Que ($b -and $b.Nivel -eq 'atencion' -and $b.Sostenida -lt 9.6 -and $b.LecturasAbajo -ge 5 -and $b.EnMarcha -and $ui.txtBatTitulo.Text -like '*cae mucho*' -and $GraficoBateria.Puntos -gt 20) "$($ui.txtBatTitulo.Text). $($ui.txtBatTexto.Text -replace "`n", ' / ')"
    Test-Que ($ui.ugBateria.Visibility -eq 'Visible' -and $ui.txtBatAntes.Text -eq '12,3 V' -and $ui.btnBatEmpezar.Content -eq 'Repetir la prueba') "Antes $($ui.txtBatAntes.Text), arrancando $($ui.txtBatAbajo.Text), después $($ui.txtBatDespues.Text)"
    Test-Que (@($script:Revision.Hallazgos | Where-Object { $_.Titulo -eq $b.Titulo }).Count -eq 1 -and (Get-Content $Ses.UltimoInforme -Raw -Encoding UTF8) -match 'Batería al arrancar:</b> La bater.{1,8}a cae mucho') 'Queda en el resultado y en el informe'
    Save-Captura '28c-bateria-resultado'
    Invoke-Clic $ui.btnBatEmpezar; Wait-Ui 700; Invoke-Clic $ui.btnBatEmpezar; Wait-Tarea 20
    Test-Que ($ui.txtBatTexto.Text -like 'Prueba cancelada*' -and $ui.btnBatEmpezar.IsEnabled -and $ui.btnVivo.IsEnabled) 'Se puede cancelar'
    Invoke-Clic $ui.btnBatCerrar; Test-Que ($ui.bxBateria.Visibility -eq 'Collapsed') 'Y cerrar'

    Show-Pagina 'navRevisar'
    $pdf = Join-Path $Capturas 'informe-de-prueba.pdf'
    Test-Que (Save-Pdf $Ses.UltimoInforme $pdf) 'Arma el PDF del informe con Edge'
    $hojas = [regex]::Matches([Text.Encoding]::GetEncoding(28591).GetString([IO.File]::ReadAllBytes($pdf)), '/Type\s*/Page[^s]').Count
    Test-Que ($hojas -eq 2 -and (Get-Content $Ses.UltimoInforme -Raw -Encoding UTF8) -match 'Historia del motor') "El informe: una hoja con el resumen y otra con el detalle ($hojas)"

    Write-Host '--- Fallas recién borradas y km que no coinciden (Hilux)'
    Connect-Virtual 'borrado'
    $rv = Invoke-Revision 'AC456EF' '98000'
    Test-Que (@($rv.Hallazgos | Where-Object { $_.Titulo -eq 'Parece que borraron las fallas hace poco' }).Count -eq 1) 'Detecta el borrado reciente'
    Test-Que (@($rv.Hallazgos | Where-Object { $_.Titulo -eq 'Los km no coinciden' }).Count -eq 1) 'Detecta que los km no coinciden'
    Test-Que ($rv.Combustible -eq 'Diésel') 'Reconoce que es diésel'
    Test-Que ($rv.Computadoras.Count -eq 2) 'Ve motor y caja'
    Save-Captura '6-borrado'
    Show-Pagina 'navRevisar'
    Invoke-Clic $ui.btnElegirModelo
    Wait-Ui 300
    Test-Que ($ui.bxElegir.Visibility -eq 'Visible' -and $ui.cbMarca.Items.Count -ge 10) "Abre el selector de modelo ($($ui.cbMarca.Items.Count) marcas)"
    $ui.cbMarca.SelectedItem = 'Toyota'; Wait-Ui 100
    $ui.cbModelo.SelectedItem = 'Hilux'; Wait-Ui 100
    foreach ($it in $ui.cbMotorModelo.Items) { if ($it.Tag -and $it.Tag.Nombre -like '2.8*') { $ui.cbMotorModelo.SelectedItem = $it } }
    Save-Captura '6a-elegir-modelo'
    Invoke-Clic $ui.btnGuardarModelo
    Wait-Ui 400
    $rv = $script:Revision
    Test-Que ($rv.Auto.Modelo -eq 'Hilux' -and $rv.Auto.Como -eq 'elegido por vos') "Queda elegido: $($ui.txtModelo.Text) · $($ui.txtModeloComo.Text)"
    $pz = @([McKayCarScan.Piezas]::Ver($rv) | Where-Object { $_.Nivel -ne 'ok' })
    Test-Que ($rv.Auto.Cilindros -eq 4 -and $pz.Count -eq 1 -and $pz[0].Imagen -eq 'tablero' -and $pz[0].EnPantalla -eq '98.000' -and $pz[0].Dice[0] -like 'Los km no coinciden.*148.250*98.000*' -and @($ui.icPiezas.ItemsSource).Count -eq 1) "Los km que no coinciden van con el tablero, con los km que se anotaron: $($pz[0].EnPantalla)"
    Test-Que ($ui.ccMezcla.Content -is [System.Windows.Controls.TextBlock] -and $ui.ccMezcla.Content.Text -eq 'En los diésel no se aplica.') "Sin dato de mezcla no pone la barra: $($ui.ccMezcla.Content.Text)"
    Open-Tecnico; $ui.cdPiezas.BringIntoView(); Save-Captura '6b2-tablero-km'
    Test-Que (@($script:PiezasBuenas | Where-Object { $_.Id -eq 'motor' -and $_.Imagen -eq 'motor-l4-diesel' }).Count -eq 1 -and @($script:PiezasBuenas | Where-Object { $_.Id -eq 'escape' }).Count -eq 0) "Lo que dio por bueno la Hilux: $(@($script:PiezasBuenas | ForEach-Object { "$($_.Titulo) [$($_.Imagen)]" }) -join ', ')"
    Test-Que ([McKayCarScan.Resumen]::Carroceria($rv, '') -eq 'pickup') 'La Hilux se dibuja como pickup'
    $ci = [bool]@([McKayCarScan.Imagenes]::Todas | Where-Object { $_.Aparte }).Count
    Test-Que ($(if ($ci) { (Get-Forma $rv) -eq 'ci-toyota-hilux-2019' -and $ui.txtCualEs.Text -like 'Es este modelo: Toyota Hilux 2019*' } else { (Get-Forma $rv) -eq 'pickup-mediana-doble' -and $ui.txtCualEs.Text -like 'Es el mismo modelo, pero otra versión: *Hilux 2021*' })) "La Hilux lleva su imagen: $($ui.txtCualEs.Text)"
    $ui.pgRevisar.ScrollToVerticalOffset(0)
    Save-Captura '6b-hilux-elegida'
    Invoke-Clic $ui.btnElegirModelo
    foreach ($i in $ui.cbForma.Items) { if ($i.Tag -eq 'pickup-mediana-simple') { $ui.cbForma.SelectedItem = $i } }
    Wait-Ui 300
    Test-Que ($null -ne $ui.imgElegir.Source) 'Al elegir muestra cómo es el auto'
    $ui.bxElegir.BringIntoView(); Save-Captura '6h-elegir-forma'
    $ui.cbForma.IsDropDownOpen = $true; Wait-Ui 500; Test-Que $ui.cbForma.IsDropDownOpen 'La lista de formas se abre'; $ui.cbForma.IsDropDownOpen = $false; Wait-Ui 200
    Invoke-Clic $ui.btnGuardarModelo
    Wait-Ui 400
    $rv = $script:Revision
    Test-Que ((Get-Forma $rv) -eq 'pickup-mediana-simple' -and $rv.Auto.Modelo -eq 'Hilux') 'Se puede elegir la cabina simple a mano'
    $ui.pgRevisar.ScrollToVerticalOffset(330)
    Save-Captura '6i-cabina-simple'
    $rv2 = Invoke-Revision 'AC456EF' '98000'
    Test-Que ($rv2.Auto.Modelo -eq 'Hilux') 'La próxima vez la reconoce sola por el VIN'
    # Motores especiales: si está la imagen de ESE motor, se muestra; si no, se dice que falta
    $casos = @(@('6c-motor-v6', 'P0302 P0305', 'Toyota', 6, 'V', 'Nafta', 'motor-v6', 'a1b1,a2b2'), @('6c2-motor-v6-diesel', 'P0204 P0304', 'Volkswagen', 6, 'V', 'Diésel', 'motor-v6-diesel', ''), @('6d-motor-5', 'P0305', 'Ford', 5, 'linea', 'Diésel', 'motor-l5-diesel', ''),
        @('6d2-motor-3', 'P0301 P0202', 'Volkswagen', 3, 'linea', 'Nafta', 'motor-l3', ''), @('6d3-motor-de-2', 'P0302 P0201', 'Fiat', 2, 'linea', 'Nafta', '', '*falta la imagen de un motor de 2 cilindros*'), @('', 'P0301', 'Subaru', 4, '', 'Nafta', '', '*falta la imagen de un motor bóxer*'),
        @('6d4-v6-honda', 'P0304', 'Honda', 6, 'V', 'Nafta', '', '*cada marca numera*'), @('', 'P0305', 'Fiat', 4, 'linea', 'Nafta', '', '*cilindro 5*4 cilindros*'), @('6d5-v8', 'P0301', 'Ford', 8, 'V', 'Nafta', '', '*falta la imagen de un motor de 8 cilindros en V*'))
    foreach ($c in $casos) {
        $x = New-Object McKayCarScan.Revision; $x.Marca = $c[2]; $x.Combustible = $c[5]; $x.Auto.Marca = $c[2]; $x.Auto.Modelo = 'x'; $x.Auto.Cilindros = $c[3]; $x.Auto.Disposicion = $c[4]
        foreach ($k in $c[1].Split(' ')) { $l = New-Object McKayCarScan.CodigoLeido; $l.Codigo = $k; $l.Tipo = 'Guardado'; $l.Ecu = '7E8'; $l.Modulo = 'Motor'; $l.Info = [McKayCarScan.CodigosDb]::Buscar($k); $x.Codigos.Add($l) }
        Show-Piezas $x
        $m = @([McKayCarScan.Piezas]::Ver($x) | Where-Object { $_.Id -eq 'motor' })[0]; $t = @($ui.icPiezas.ItemsSource | Where-Object { $_.Titulo -like 'Motor*' })[0]
        if ($c[6]) { Test-Que ($m.Imagen -eq $c[6] -and $t.VerDibujo -eq 'Visible' -and $t.VerSin -eq 'Collapsed') "$($c[2]) de $($c[3]) $($c[4]) $($c[5]): $($m.Imagen), $($m.Donde)" }
        else { Test-Que (-not $m.HayImagen -and $t.VerDibujo -eq 'Collapsed' -and $null -eq $t.Dibujo -and $t.Sin -like $c[7]) "$($c[2]) de $($c[3]) $($c[4]): sin dibujo. $($t.Sin)" }
        if ($c[0]) { Open-Tecnico; $ui.cdPiezas.BringIntoView(); Save-Captura $c[0] }
    }
    Test-Capas
    Show-Piezas $rv2
    $ui.pgRevisar.ScrollToVerticalOffset(330)
    $todas = foreach ($e in @('motor', 'problema'), @('bateria', 'ok'), @('airbag', 'ok'), @('red', 'atencion'), @('caja', 'ok'), @('escape', 'atencion'), @('tanque', 'ok'), @('frenos', 'problema')) { $z = New-Object McKayCarScan.ZonaAuto; $z.Id = $e[0]; $z.Nivel = $e[1]; $z.Nombre = $e[0].Substring(0, 1).ToUpper() + $e[0].Substring(1); $z.Detalle = 'prueba'; $z }
    $zz = New-Object 'System.Collections.Generic.List[McKayCarScan.ZonaAuto]'; foreach ($z in $todas) { $zz.Add($z) }
    foreach ($tipo in 'pickup-ranger', 'auto5-palio', 'suv-mediana', 'sedan-chico') {
        [void](Show-Escenario $tipo $script:Repaso)
        Save-Captura "6g-forma-$tipo"
    }
    foreach ($x in @([McKayCarScan.Imagenes]::Todas | Where-Object { $_.Id -in 'ci-volkswagen-gol-trend-2015', 'ci-ford-ecosport-2008', 'ci-fiat-cronos-2021' })) { [void](Show-Escenario $x.Id $script:Repaso); Save-Captura "6j-$($x.Id)" }
    $ui.ccAuto.Content = [McKayCarScan.Dibujos]::Auto('suv', $zz)      # sin imagen: queda el plano
    Save-Captura '6e-plano-suv'; Show-Revision $script:Revision
    $ui.pgRevisar.ScrollToVerticalOffset(0)

    Write-Host '--- Auto viejo por K-line (Palio)'
    Connect-Virtual 'viejo'
    $rv = Invoke-Revision '' ''
    Test-Que ($Ses.Obd.Elm.Protocolo -eq 5) 'Habla K-line (KWP2000)'
    Test-Que (@($rv.Codigos | Where-Object { $_.Codigo -eq 'P0130' }).Count -eq 1) 'Lee P0130 por K-line'
    Test-Que ($rv.FaltaLeer.Count -eq 0) "Se leyó todo lo importante $($rv.FaltaLeer -join ', ')"
    Test-Que ($rv.Vin -eq '9BD17140T95301234') 'Lee el VIN por K-line'
    Test-Que ($rv.Auto.Modelo -eq 'Palio' -and $ui.bxParece.Visibility -eq 'Visible' -and $ui.txtParece.Text -like 'Parece un *Palio*¿es este?') "El Palio lo reconoce por el principio del chasis, y pregunta: $($ui.txtParece.Text)"
    # Con un chasis que no conoce
    $rv.Vin = '9BD99940T95301234'; [void]$Ses.Completar('', '', ''); Show-Revision $rv; Wait-Ui 200
    Test-Que (-not $rv.Auto.Reconocido -and $ui.bxParece.Visibility -ne 'Visible' -and $ui.btnElegirModelo.Content -eq 'Elegir el modelo') "Un chasis que no conoce: pide elegir el modelo ($($ui.txtModeloComo.Text))"
    Test-Que ((Get-Forma $rv) -eq 'sin-modelo' -and $ui.ccAuto.Content.Lineas -eq 0 -and $ui.txtCualEs.Text -like 'Todavía no sé*') "Sin saber qué auto es no muestra uno de otra marca: $($ui.txtCualEs.Text)"
    $ui.ccAuto.BringIntoView(); Save-Captura '6f1-simbolo'; $ui.pgRevisar.ScrollToHome()
    $so = @($ui.icPiezas.ItemsSource)[0]
    Test-Que ($so.Titulo -like 'Sonda*' -and $so.VerDibujo -eq 'Visible' -and @([McKayCarScan.Piezas]::Ver($rv))[0].Imagen -eq 'sonda') "Si el auto no dice cuántas sondas tiene, la sonda va sola: $($so.Titulo)"
    Save-Captura '6f-sin-reconocer'
    # Un modelo del que no hay imagen: el símbolo de la app, nunca otro auto
    $sinFotoPropia = @(if ($ci) { , @('Volkswagen', 'Polo', '') } else { @('Fiat', 'Pulse', 'suv'), @('Fiat', 'Mobi', 'hatchback'), @('Ford', 'Maverick', 'pickup'), @('Renault', 'Oroch', 'pickupchica'), @('Volkswagen', 'Virtus', '') })
    foreach ($c in $sinFotoPropia) {
        $m = @([McKayCarScan.Modelos]::MotoresDe($c[0], $c[1]))[0]; Save-Modelo $c[0] $c[1] $m; Wait-Tarea 40; Wait-Ui 200
        $f = Get-Forma $script:Revision
        Test-Que ($f -eq 'sin-modelo' -and $ui.txtCualEs.Text -eq 'Todavía no tengo la imagen de este modelo' -and $null -ne [McKayCarScan.Imagenes]::Foto($f)) "$($c[0]) $($c[1]): $f. $($ui.txtCualEs.Text)"
        if ($c[1] -in 'Pulse', 'Maverick') { $ui.ccAuto.BringIntoView(); Save-Captura "6f3-simbolo-$($c[1])" }
    }
    Invoke-Clic $ui.btnElegirModelo; $ui.cbMarca.SelectedItem = 'Ford'; Wait-Ui 200; Test-Que ($null -eq $ui.cbModelo.SelectedItem -and -not $ui.btnGuardarModelo.IsEnabled) 'No propone un modelo: hasta que no se elige uno, no se puede guardar'
    Invoke-Clic $ui.btnElegirModelo; $ui.cbMarca.SelectedItem = 'Fiat'; $ui.cbModelo.SelectedItem = 'Pulse'; Wait-Ui 200
    Test-Que ($ui.txtElegirEs.Text -like $(if ($ci) { '*Fiat Pulse 2022*' } else { 'Todavía no tengo la imagen*' }) -and $null -ne $ui.imgElegir.Source) "Al elegir el modelo también lo dice: $($ui.txtElegirEs.Text)"
    foreach ($i in $ui.cbForma.Items) { if ($i.Tag -eq 'suv-mediana') { $ui.cbForma.SelectedItem = $i } }; Wait-Ui 100
    Test-Que ($ui.txtElegirEs.Text -like 'La elegiste vos: la imagen es de un Jeep Compass*') "Y si se elige otra a mano: $($ui.txtElegirEs.Text)"
    Invoke-Clic $ui.btnCancelarModelo; $ui.pgRevisar.ScrollToHome()
    Open-Tecnico; $ui.cdPiezas.BringIntoView(); Save-Captura '6f2-sonda-sola'

    Write-Host '--- Kilómetros y computadoras (Fiesta y Focus de casos reales, y un Gol con frenos de otro auto)'
    Connect-Virtual 'fiesta'
    $antes = @($ui.lstCodigos.ItemsSource | ForEach-Object { "$($_.Codigo) $($_.Nivel)" }) -join ','; Show-Pagina 'navErrores'; Invoke-Clic $ui.btnLeerErrores; Wait-Tarea 40
    Test-Que ($antes -like '*C0034*' -and (@($ui.lstCodigos.ItemsSource | ForEach-Object { "$($_.Codigo) $($_.Nivel)" }) -join ',') -eq $antes) "Al volver a leer el motor no se pierden las fallas de las otras computadoras ni cambian de color: $antes"
    $rv = $script:Revision
    Test-Que ($rv.Km.Resultado -eq 'nocoincide' -and $rv.Resultado -eq 'problema') "Fiesta: $($rv.Km.Titulo). $($rv.Km.Detalle)"
    Save-Captura '23-fiesta'
    $re = $script:Repaso; Test-Que ($ui.txtResTitulo.Text -eq 'Los km no coinciden' -and $re.Cosas[0].Km -and $ui.ccAuto.Content.Elegida -eq 'tablero') "Si los km no coinciden, son el título y lo primero que se ve: $($ui.txtResTitulo.Text). $($re.Tambien)"
    Show-Seccion 'cdKmInforme'; Test-Que ($ui.txtKmInfTitulo.Text -eq 'Los km no coinciden' -and $ui.btnKmInfAnotar.Visibility -eq 'Visible' -and $ui.ccKmInf.Content -and @($ui.icKmFichas.ItemsSource).Count -eq 3) 'El informe muestra los tres lugares, con sus barras'
    Save-Captura '24-km-no-coinciden'
    Show-Seccion 'cdCompuInforme'; $co = @($ui.icCompuInf.ItemsSource); Test-Que ($co.Count -ge 7 -and $ui.txtCompuInf.Text -like 'Se leyeron 5 de 7, y una tiene*' -and @($co | Where-Object { $_.VerFicha -eq 'Visible' }).Count -ge 4 -and @($co | Where-Object { $_.Nota -like '*C0034 · *' }).Count -eq 1) "Computadoras: $(@($co | ForEach-Object { "$($_.Nombre) $($_.Valor)" }) -join ' · ')"
    Save-Captura '25-computadoras'
    $Ses.Obd.Elm.Canal.Dentro.Auto.Obedece = $false; Invoke-Clic $ui.btnAirbag; Wait-Tarea 30
    Test-Que ($ui.txtAirbag.IsVisible -and $ui.txtAirbag.Text -like 'El motor sigue en marcha*') "El airbag no se lee con el motor en marcha: $($ui.txtAirbag.Text)"
    Connect-Virtual 'focus'; $ui.txtKm.Text = '235.800'; Invoke-Clic $ui.btnGuardarDatos
    Test-Que ($script:Revision.Km.Resultado -eq 'coincide') "Focus: $($script:Revision.Km.Detalle)"
    Show-Seccion 'cdKmInforme'; Save-Captura '24b-km-coinciden'
    Connect-Virtual 'usada'
    Invoke-Clic $ui.btnAirbag; Wait-Tarea 30; $ab = @($ui.icCompuInf.ItemsSource | Where-Object { $_.Nombre -eq 'Airbag' })[0]
    Test-Que ($script:Revision.Airbag -and $script:Revision.Airbag.Errores.Count -eq 1 -and $ab.Valor -eq '1 falla' -and $ab.Nota -like 'B1000 · *') "Con el motor apagado lee el airbag: $($ab.Valor). $($ab.Nota)"
    Test-Que ((Get-Content $Ses.UltimoInforme -Raw -Encoding UTF8) -match 'B1000') 'El error del airbag queda en el informe'
    $fr = @($ui.icCompuInf.ItemsSource | Where-Object { $_.Nombre -like 'Frenos*' })[0]; Test-Que ($fr.Nota -like '*Tiene el chasis de otro auto*') "Frenos de otro auto: $($fr.Nota -replace "`n", ' / ')"; Show-Seccion 'cdCompuInforme'; Save-Captura '25b-frenos-de-otro-auto'
    Show-Pagina 'navRevisar'; $ui.pgRevisar.ScrollToHome(); Save-Captura '25c-resultado-usada'

    Write-Host '--- Auto que no se detecta solo, con adaptador trucho (206)'
    Connect-Virtual 'manoso'
    Test-Que ([bool]$Ses.Obd) "Se conecta probando protocolo por protocolo $($ui.txtConError.Text)"
    Test-Que ($Ses.Obd -and $Ses.Obd.Elm.Protocolo -eq 3) 'Encuentra ISO 9141-2'
    Test-Que ($Ses.Obd -and $Ses.Obd.PosibleClon -and $ui.txtConAviso.Visibility -eq 'Visible') 'Avisa que el adaptador es un clon'
    Save-Captura '1b-clon'
    $rv = Invoke-Revision 'AD789GH' ''
    Test-Que ($rv -and $rv.Vin -eq '8AD2AKFWU8G012345') 'Revisa el 206 por ISO 9141'

    Write-Host '--- Auto sano (Gol Trend)'
    Connect-Virtual 'sano'
    $rv = Invoke-Revision 'AA000AA' ''
    Test-Que ($rv.Resultado -eq 'ok') "Resultado verde ($($rv.Resultado))"
    Test-Que (@($ui.icPiezas.ItemsSource).Count -eq 0 -and $ui.txtPiezas.Text -eq 'El auto no avisó fallas en ninguna pieza.' -and $ui.wpPiezasRef.Visibility -eq 'Collapsed' -and $ui.bxPiezasSueltos.Visibility -eq 'Collapsed') "Sin fallas no pone ningún dibujo: $($ui.txtPiezas.Text) $($ui.btnPiezasBien.Content)"
    Open-Tecnico; $ui.cdPiezas.BringIntoView(); Save-Captura '7b-sano-piezas'; Invoke-Clic $ui.btnPiezasBien; Wait-Ui 300; $ui.icPiezasBien.BringIntoView(); Save-Captura '7c-sano-piezas-bien'; $ui.pgRevisar.ScrollToHome()
    Save-Captura '7-sano'

    Write-Host '--- Datos de un auto real (Versa)'
    Connect-Virtual 'versa'
    $rv = Invoke-Revision '' ''
    Test-Que ($rv.Resultado -eq 'problema' -and $rv.Lectura.Nivel -eq 'ok') "Revisa el Versa ($($rv.ResultadoTexto))"
    Test-Que (@($ui.icModo06.ItemsSource | Where-Object { $_.Icono -eq $Nivel.ok.Icono }).Count -eq 0 -and @($ui.icModo06.ItemsSource).Count -eq 12) 'La ficha no pone en verde los autochequeos sin hacer'
    Save-Captura '19-versa'
    Test-Que ($script:Repaso.Buscar('escape').Nivel -eq 'info') "El escape no sale en verde si el auto no terminó de chequearlo: $($script:Repaso.Buscar('escape').Estado)"
    $ui.pgRevisar.ScrollToVerticalOffset(700)
    Save-Captura '19b-versa-abajo'
    $ui.pgRevisar.ScrollToHome()

    Write-Host '--- Un auto con muchas fallas juntas (Vento)'
    Connect-Virtual 'piezas'; Show-Pagina 'navRevisar'; $rv = $script:Revision
    $pz = @($ui.icPiezas.ItemsSource)
    Test-Que ($pz.Count -eq 10 -and @($pz | Where-Object { $_.VerDibujo -ne 'Visible' }).Count -eq 0) "Vento: $(@($pz | ForEach-Object { "$($_.Titulo): $($_.Donde)" }) -join ' · ')"
    $ref = @([McKayCarScan.Piezas]::Ver($rv) | Where-Object { $_.Id -eq 'refrigeracion' })[0]
    Test-Que (@($ref.Partes | Where-Object { $_.Nivel -eq 'ok' }).Count -eq 0) 'Con el sensor de temperatura en falla, no dice que el agua está bien'
    Open-Tecnico; $n = 0; foreach ($p in $pz) { $c = $ui.icPiezas.ItemContainerGenerator.ContainerFromItem($p); $c.BringIntoView(); $n++; if ($n % 2) { Save-Captura "20-piezas-$('{0:00}' -f $n)" } }
    # El peor caso: con los km anotados y la prueba de la batería también tiene que entrar en una hoja
    $rv.Bateria = $b; [void]$Ses.Completar('AB123CD', '104000', ''); Show-Revision $rv
    $pdf = Join-Path $Capturas 'informe-con-piezas.pdf'
    Test-Que (Save-Pdf $Ses.UltimoInforme $pdf) 'Arma el PDF del informe del Vento'
    $hojas = [regex]::Matches([Text.Encoding]::GetEncoding(28591).GetString([IO.File]::ReadAllBytes($pdf)), '/Type\s*/Page[^s]').Count
    Test-Que ($hojas -eq 2 -and (Get-Content $Ses.UltimoInforme -Raw -Encoding UTF8) -match 'Batería al arrancar') "Con 10 fallas, los km y la batería, el informe sigue en sus dos hojas ($hojas)"

    Write-Host '--- Contacto apagado'
    Connect-Virtual 'sinrespuesta'
    Test-Que (-not $Ses.Obd -and $ui.bxConError.Visibility -eq 'Visible') "Avisa que el auto no contesta: $($ui.txtConError.Text)"
    Save-Captura '8-sin-respuesta'

    Write-Host '--- Dos botones, los dos pasos, ¿es este? y otro auto'
    $ui.pgInicio.ScrollToHome()
    Test-Que ($ui.btnConectar.Visibility -eq 'Visible' -and $ui.btnCopiarInicio.Visibility -eq 'Visible' -and $ui.spInicioArriba.Visibility -eq 'Visible' -and $ui.btnCortar.Visibility -eq 'Collapsed' -and -not $ui.txtTira.Text -and -not $ui.txtAutoSub.IsVisible -and -not $ui.elAutoPunto.IsVisible -and -not $ui.bxModoPrueba.IsVisible) "Inicio tiene dos botones: revisar y copiar, y lo de enchufar se dice una sola vez: $($ui.txtInicioTexto.Text)"
    Show-Pagina 'navHistorial'; Test-Que ($ui.txtAutoSub.IsVisible -and $ui.txtAutoSub.Text -like 'Enchufá*') 'En las demás pantallas lo dice el recuadro de la izquierda'; Show-Pagina 'navInicio'

    Save-Captura '1c-inicio-un-boton'
    Write-Host '--- Se olvidaron de poner el contacto, y cortar'
    [McKayCarScan.Obd]::EsperaContacto = 60; $av0 = [McKayCarScan.Obd]::AvisoContacto; [McKayCarScan.Obd]::AvisoContacto = 300
    try {
        Invoke-Cargar 'prueba' 'sinrespuesta'; for ($i = 0; $i -lt 300 -and $ui.txtInicioTitulo.Text -ne 'Poné el contacto'; $i++) { Wait-Ui 40 }
        Test-Que ($script:Tarea -and $ui.txtInicioTitulo.Text -eq 'Poné el contacto' -and $ui.txtTira.Text -like 'Poné el contacto*' -and $ui.btnCortar.IsVisible -and $ui.btnCortar.IsEnabled -and -not $ui.btnConectar.IsEnabled) "Si falta el contacto lo dice y sigue buscando: $($ui.txtInicioTexto.Text)"
        $script:SinEspera = $true; Save-Captura '1e-pone-el-contacto'; $script:SinEspera = $false
        Invoke-Clic $ui.btnCortar; Wait-Tarea 20; Test-Que ($ui.bxConError.IsVisible -and $ui.btnVwMudo.IsVisible -and $ui.txtConPaso.Text -like 'Cortado*' -and $ui.txtInicioTitulo.Text -eq $InicioTitulo -and -not $ui.btnCortar.IsVisible -and $ui.btnConectar.IsEnabled -and -not $Ses.Obd) "«Cortar» para enseguida: $($ui.txtConPaso.Text)"
        # Puede ser un Volkswagen viejo: se ofrece probar, se cuenta qué se va a hacer, y si tampoco contesta lo dice
        Save-Captura '1f-volkswagen-viejo'; Invoke-Clic $ui.btnVwMudo; Wait-Tarea 40; Test-Que ($ui.bxVwMudo.IsVisible -and -not $ui.bxConError.IsVisible -and $ui.txtVwMudo.Text -like 'Tampoco contestó*' -and -not $Ses.Obd -and $ui.btnConectar.IsEnabled) "Se probó como Volkswagen viejo: $($ui.txtVwMudo.Text)"
        $vm = New-Object McKayCarScan.VwMudo; $vm.Km = 187420; $vm.Vin = '9BWCA05W07T012345'; foreach ($q in 'tablero', 'motor', 'frenos') { $mm = New-Object McKayCarScan.ModuloLeido; $mm.Tipo = $q; $mm.Estado = if ($q -eq 'frenos') { 'nocontesta' } else { 'ok' }; if ($q -eq 'motor') { $ee = New-Object McKayCarScan.ErrorModulo; $ee.Codigo = 'P0116'; $ee.Estado = 9; $ee.Info = [McKayCarScan.CodigosDb]::Buscar('P0116', 'vwviejo'); $mm.Errores.Add($ee) }; $vm.Modulos.Add($mm) }
        $ui.txtVwMudo.Text = $vm.Texto(); Test-Que ($vm.Texto() -like '*187.420*' -and $vm.Texto() -like '*P0116 (*está ahora*' -and $vm.Texto() -like '*Frenos (ABS): no contestó*') 'Cuenta lo que se leyó'; Save-Captura '1g-volkswagen-viejo-leido'
        Invoke-Cargar 'prueba' 'fallas'; for ($i = 0; $i -lt 300 -and -not ($script:Tarea -and $script:Tarea.Lectura); $i++) { Wait-Ui 20 }; $iba = [bool]$script:Tarea; Send-Escape; Wait-Tarea 20
        Test-Que ($iba -and -not $ui.bxVwMudo.IsVisible -and -not $script:Revision -and -not $Ses.Obd -and $ui.navInicio.IsChecked -and $ui.txtConPaso.Text -like 'Cortado*' -and $ui.btnConectar.IsEnabled) 'Con Escape corta también mientras lee, y queda como si no se hubiera tocado nada'
        Connect-Virtual 'sano'; Test-Que ($script:Revision -and $script:Revision.Resultado -eq 'ok') 'Después de cortar se revisa igual'; Invoke-Clic $ui.btnDesconectar; Show-Pagina 'navInicio'
    } finally { [McKayCarScan.Obd]::EsperaContacto = 0; [McKayCarScan.Obd]::AvisoContacto = $av0 }
    $eleg = if (Test-Path ([McKayCarScan.Modelos]::ArchivoElegidos)) { [IO.File]::ReadAllText([McKayCarScan.Modelos]::ArchivoElegidos) } else { '' }
    Connect-Virtual 'sano'; $rvP = Invoke-Revision 'AA000AA' '80000'; $ui.pgRevisar.ScrollToHome()
    Test-Que ($ui.bxTira.Visibility -eq 'Visible' -and $ui.icPaso1.Text -eq [string][char]0x2713 -and $ui.txtTira.Text -like $(if ($rvP.EnMarcha) { 'Falta el airbag*' } else { 'Falta: arrancá el motor*' })) "La tira marca lo hecho y dice qué falta: $($ui.txtTira.Text)"
    Test-Que ((($ui.bxParece.Visibility -eq 'Visible') -eq ($rvP.Auto.Como -like '*probable*')) -and $ui.txtResSin.Text -like '*airbag*') "Pregunta solo si el modelo no es seguro ($($rvP.Auto.Como)). $($ui.txtResSin.Text)"
    $rvP.Auto.Como = 'por el VIN (probable)'; Show-Modelo $rvP; Wait-Ui 200
    Test-Que ($ui.bxParece.Visibility -eq 'Visible' -and $ui.txtParece.Text -like 'Parece un *¿es este?') "Si no es seguro, pregunta: $($ui.txtParece.Text)"
    $ui.bxParece.BringIntoView(); Save-Captura '6k-es-este'
    Invoke-Clic $ui.btnPareceSi; Wait-Ui 300
    Test-Que ($script:Revision.Auto.Como -eq 'elegido por vos' -and $script:Revision.Auto.Modelo -eq $rvP.Auto.Modelo -and $ui.bxParece.Visibility -eq 'Collapsed') "Con «Sí» queda confirmado: $($ui.txtModelo.Text)"
    if ($ui.bxElegir.Visibility -eq 'Visible') { Test-Que ($ui.cbMotorModelo.Items.Count -gt 1 -and -not $ui.cbMotorModelo.SelectedItem.Tag) "Y pregunta el motor, sin elegir ninguno ($($ui.cbMotorModelo.Items.Count - 1))"; Save-Captura '6l-elegir-motor'; Invoke-Clic $ui.btnCancelarModelo }
    $ui.cbUsa.SelectedItem = 'Nafta y GNC'; Save-Datos $false; Test-Que ($script:Revision.Usa -eq 'Nafta y GNC' -and (Get-Content $Ses.UltimoInforme -Raw -Encoding UTF8) -match 'Usa: nafta y gnc') 'Lo que usa el auto va al informe'
    [IO.File]::WriteAllText([McKayCarScan.Modelos]::ArchivoElegidos, $eleg)
    Show-Pagina 'navInicio'; Invoke-Clic $ui.btnOtroAuto; Wait-Ui 300
    Test-Que (-not $Ses.Obd -and -not $script:Revision -and -not $Ses.Ultima -and -not $ui.txtKm.Text -and -not $ui.txtPatente.Text -and $ui.cbUsa.SelectedIndex -eq 0 -and $ui.spResultado.Visibility -eq 'Collapsed' -and -not $ui.txtNavFallas.Text -and $ui.btnConectar.Visibility -eq 'Visible') "«Conectar otro auto» limpia todo: $($ui.txtConPaso.Text)"
    Save-Captura '1e-otro-auto'
    # Primero en contacto y después con el motor prendido: se suma al mismo informe, sin perder lo que se lee con el motor apagado
    Connect-Virtual 'sano'; $av = $Ses.Obd.Elm.Canal.Dentro.Auto; $rpmDe = $av.Ecus[0].Pids[0x0C]; $av.Quieto = $true; $av.Obedece = $false; $av.Ecus[0].Pids[0x0C] = [byte[]](0, 0)
    $Ses.OlvidarLoDeHoy(); $rvS = Invoke-Revision '' ''; Test-Que (-not $rvS.EnMarcha -and $rvS.Airbag.Estado -eq 'ok' -and $ui.spSumar.Visibility -eq 'Visible' -and $ui.btnTira.Content -eq 'Ya lo arranqué' -and $ui.spAirbagInf.Visibility -eq 'Collapsed') "En contacto lee solo el airbag y pide arrancar: $($ui.txtTira.Text)"
    Show-Seccion 'cdMotorInforme'; Save-Captura '1f-falta-el-motor'; Invoke-Clic $ui.btnTira; Wait-Tarea 30; Test-Que ($ui.txtSumarMal.Text -like 'El motor sigue apagado*' -and $script:Revision.Instantaneos.Count -eq $rvS.Instantaneos.Count) "Si no se arrancó, lo dice: $($ui.txtSumarMal.Text)"
    $av.Ecus[0].Pids[0x0C] = $rpmDe; Invoke-Clic $ui.btnSumarMotor; Wait-Tarea 30; Test-Que ($script:Revision.EnMarcha -and $script:Revision.Airbag.Estado -eq 'ok' -and $script:Revision.Modulos.Count -eq 5 -and $ui.spSumar.Visibility -eq 'Collapsed' -and $ui.txtTira.Text -like 'Listo*' -and (Get-Content $Ses.UltimoInforme -Raw -Encoding UTF8) -match 'antes de arrancar') "Con el motor prendido suma lo que faltaba. $($ui.txtTira.Text)"; Save-Captura '1g-motor-sumado'

    Write-Host '--- Qué tan confiable fue la lectura'
    Connect-Virtual 'sano'
    $rv = Invoke-Revision 'AA000AA' ''
    Test-Que ($rv.Lectura.Nivel -eq 'ok' -and $ui.txtLecturaTitulo.Text -eq 'Se leyó todo lo que este auto da' -and $ui.icLectura.Visibility -eq 'Collapsed') "Auto sano: $($ui.txtLecturaTitulo.Text). $($ui.txtLecturaTexto.Text)"
    Test-Que (@($rv.Lectura.Pasos | Where-Object { $_.Id -eq 'km' })[0].Estado -eq 'ok') "Los km: $(@($rv.Lectura.Pasos | Where-Object { $_.Id -eq 'km' })[0].Detalle)"
    Invoke-Clic $ui.btnLecturaDetalle
    Test-Que ($ui.icLectura.Visibility -eq 'Visible' -and @($ui.icLectura.ItemsSource).Count -eq 12) 'Se puede abrir el detalle'
    $ui.bxLectura.BringIntoView()
    Save-Captura '15-lectura-perfecta'
    Connect-Virtual 'parcial'
    Show-Pagina 'navRevisar'
    $ui.txtPatente.Text = 'AB111AB'; $ui.txtKm.Text = ''
    $ui.pgRevisar.ScrollToHome()
    Invoke-Clic $ui.btnRevisar
    $vio = $false
    for ($i = 0; $i -lt 200 -and $script:Tarea -and -not $vio; $i++) { Wait-Ui 20; if ($ui.txtLecturaTitulo.Text -eq 'Leyendo el auto...' -and $ui.bxLectura.Visibility -eq 'Visible') { $vio = $true } }
    Test-Que ($vio -and @($ui.icLectura.ItemsSource).Count -eq 12 -and $ui.spLeyendoTitulo.Visibility -eq 'Visible' -and $ui.ccAuto.Content.Datos.Modo -eq 'leyendo' -and $script:LogoActual -eq 'celeste') "Mientras lee es la misma pantalla, y las tarjetas se van prendiendo: $(@($ui.ccAuto.Content.Textos) -join ' · ')"
    Test-Que ($ui.bxTablero.Visibility -eq 'Visible' -and $ui.txtTablero.Text -eq '¿Cuántos km marca el tablero?' -and $ui.btnTablero.Visibility -eq 'Collapsed' -and $ui.spRevisar.Children[2].Name -eq 'bxTablero' -and -not $ui.spRevisar.Children.Contains($ui.cdDatos) -and $ui.txtPatenteLee.Text -eq 'AB111AB') 'Mientras lee pide los km del tablero, y la patente que ya se había escrito está puesta'
    $ui.txtKmLee.Text = '98.300'
    if ($vio) { Wait-Ui 700; $script:SinEspera = $true; Save-Captura '16-leyendo'; $script:SinEspera = $false }
    Wait-Tarea 60
    $rv = $script:Revision
    Test-Que ($rv.KmTablero -eq '98.300' -and $rv.Patente -eq 'AB111AB' -and $ui.txtKm.Text -eq '98.300' -and $ui.bxTablero.Visibility -eq 'Collapsed') 'Los km que se escribieron mientras leía entran solos en el informe'
    $ui.txtKm.Text = ''; Invoke-Clic $ui.btnGuardarDatos; Test-Que ($ui.bxTablero.Visibility -eq 'Visible' -and $ui.txtTablero.Text -eq 'Falta anotar los km del tablero' -and $ui.btnTablero.Visibility -eq 'Visible' -and -not $ui.btnTablero.IsEnabled -and $ui.spRevisar.Children[1].Name -eq 'bxTablero') "Sin los km, los pide arriba del informe: $($ui.txtTableroSub.Text)"
    $ui.pgRevisar.ScrollToHome(); Save-Captura '16b-faltan-los-km'
    $script:EscribeTablero = $true; $ui.txtKmLee.Text = '98.3'; Test-Que ($ui.btnTablero.IsEnabled -and $script:Revision.KmTablero -eq '') 'Un número a medio escribir no se guarda solo'
    $ui.txtKmLee.Text = '98.300'; Invoke-Clic $ui.btnTablero; Test-Que ($script:Revision.KmTablero -eq '98.300' -and $ui.bxTablero.Visibility -eq 'Collapsed') 'Al tocar «Agregar», entran y el pedido se va'; $rv = $script:Revision
    Test-Que ($rv.Lectura.Nivel -eq 'atencion' -and $ui.icLectura.Visibility -eq 'Visible') "Con fallas: $($ui.txtLecturaTitulo.Text). $($ui.txtLecturaTexto.Text)"
    Test-Que (@($ui.icLectura.ItemsSource)[0].Nombre -eq 'Importante · Fallas pendientes') "Lo importante va primero: $(@($ui.icLectura.ItemsSource)[0].Nombre)$(@($ui.icLectura.ItemsSource)[0].Detalle)"
    Test-Que ($rv.Lectura.Paso('motor').Estado -eq 'dudoso' -and $rv.Lectura.Paso('motor').Detalle -like '*temperatura del refrigerante*') "Dice qué dato no llegó: $($rv.Lectura.Paso('motor').Detalle)"
    Test-Que ((Get-Content $Ses.UltimoInforme -Raw -Encoding UTF8) -match 'Lectura incompleta') 'El informe también lo dice'
    $ui.bxLectura.BringIntoView()
    Save-Captura '17-lectura-con-fallas'
    Connect-Virtual 'noconfiable'
    $rv = Invoke-Revision 'AC222AC' ''
    Test-Que ($rv.Lectura.Nivel -eq 'problema' -and $ui.txtLecturaTitulo.Text -eq 'Lectura no confiable') "No confiable: $($ui.txtLecturaTexto.Text)"
    Test-Que ($rv.Resultado -ne 'ok') "El auto tampoco sale verde: $($rv.ResultadoTexto)"
    $ui.bxLectura.BringIntoView()
    Save-Captura '18-lectura-no-confiable'
    $ui.pgRevisar.ScrollToHome()

    Write-Host '--- Guardar el registro y volver a abrirlo'
    Test-Que ($ui.bxRegistro.Visibility -eq 'Collapsed') 'Con el auto conectado, guardar la lectura suelta no está en Inicio'
    Connect-Virtual 'sinrespuesta'; Show-Pagina 'navInicio'
    Test-Que ($ui.bxRegistro.Visibility -eq 'Visible') 'Ofrece guardar el registro aunque el auto no haya contestado'
    Invoke-Clic $ui.btnRegistroGuardar
    $regFalla = $script:RegistroGuardado
    Test-Que ((Test-Path $regFalla) -and (Get-Content $regFalla -Raw -Encoding UTF8) -match 'NO CONECT') "Guarda el registro de una conexión que falló: $($ui.txtRegistroEstado.Text)"
    Connect-Virtual 'fallas'
    $rvA = Invoke-Revision 'AB123CD' ''
    Show-Pagina 'navInicio'
    Invoke-Clic $ui.btnRegistroGuardar
    $reg = $script:RegistroGuardado
    Test-Que ($ui.bxGuardado.Visibility -eq 'Visible' -and $ui.txtGuardado.Text -like 'Quedó en Historial*' -and $ui.btnRegistroMostrar.Visibility -eq 'Visible') "Dice bien grande que ya está guardado: $($ui.txtGuardado.Text)"
    $ui.bxRegistro.BringIntoView(); Save-Captura '12a-ya-guardado'
    Invoke-Clic $ui.btnRegistroGuardar; Test-Que ($ui.bxOtraVez.Visibility -eq 'Visible' -and $ui.txtOtraVez.Text -like 'Ya guardaste este auto a las*' -and $script:RegistroGuardado -eq $reg) "Si se toca de nuevo, pregunta: $($ui.txtOtraVez.Text)"; Invoke-Clic $ui.btnOtraVezNo; Test-Que ($ui.bxOtraVez.Visibility -eq 'Collapsed') 'Con «No» no guarda otra vez'
    $txt = Get-Content $reg -Raw -Encoding UTF8
    Test-Que ($txt -match "Versión de la app: $([regex]::Escape($Version))" -and $txt -match '# CONECTADO' -and $txt -match '>   0902' -and $txt -match 'Revisión terminada: problema') 'El registro tiene la versión, la conexión y la revisión'
    Test-Que (-not $txt.Contains('AB123CD') -and -not ($txt -replace ' ', '').Contains('3132333435') -and -not $txt.Contains('12345')) 'El registro no tiene la patente ni el final del chasis'
    Show-Pagina 'navErrores'; Invoke-Clic $ui.btnLeerErrores; Wait-Tarea 30; Show-Pagina 'navInicio'
    Test-Que ($ui.btnRegistroMostrar.Visibility -eq 'Collapsed' -and $ui.bxGuardado.Visibility -eq 'Collapsed') 'Si hay algo nuevo sin guardar, no dice que ya está guardado'
    Test-Que ([regex]::Matches($txt, '=== CONEXION').Count -eq 1) 'Después de guardar, la grabación nueva arranca de cero'
    # La lectura completa: pregunta todo, lo guarda, y dice qué falló y qué no contestó
    $Ses.SegundosEnVivo = 3
    Connect-Virtual 'usada'; $rvU = Invoke-Revision 'AB123CD' '98150'; $cc = Read-Completo; $regC = $cc.Archivo; $txC = Get-Content $regC -Raw -Encoding UTF8
    Test-Que ($cc.Corte -eq '' -and $cc.Mal.Count -eq 0 -and $cc.Pedidos -gt 120 -and $cc.Calladas.Count -gt 0) "Lectura completa: $($cc.Titulo) · $($cc.Texto) ($($cc.Bien) de $($cc.Pedidos))"
    Test-Que ($txC -match '# \| Error C0044' -and $txC -match 'LECTURA COMPLETA: terminó' -and $txC -match '>   1906C04409FF|>   1906' -and -not $txC.Contains('AB123CD') -and [IO.Path]::GetFileName($regC) -like '*Gol Trend*') "El archivo lleva el resumen, todo lo que contestó y el nombre del auto: $([IO.Path]::GetFileName($regC))"
    # Con respuestas que faltan, las nombra
    Connect-Virtual 'parcial'; $cc = Read-Completo; Test-Que ($cc.Nivel -eq 'atencion' -and $cc.Texto -like 'Faltó algo en: Datos del motor*') "Si algo no llega, lo dice: $($cc.Texto)"
    # Se abre sin el auto y da lo mismo
    Start-Todo $false @('registro', $regC); Wait-Tarea 60; $rvV = Invoke-Revision '' '98150'
    Test-Que ($rvV.EsRegistro -and $rvV.Resultado -eq $rvU.Resultado -and $rvV.Kms.Count -eq $rvU.Kms.Count -and $rvV.Modulos.Count -eq $rvU.Modulos.Count) 'La lectura completa se abre sin el auto y da el mismo resultado'
    Show-Pagina 'navInicio'; $ui.pgInicio.ScrollToHome()
    Start-Todo $false @('registro', $reg)
    Wait-Tarea 60
    Test-Que ($Ses.Obd -and $Ses.Obd.EsRegistro -and $Ses.Obd.EsSimulado -and $ui.txtModoPrueba.Text -eq 'LECTURA DE AUTO VIRTUAL') "Abre la lectura guardada $($ui.txtConError.Text)"
    Save-Captura '13-registro-abierto'
    $rvB = Invoke-Revision 'AB123CD' ''
    $firma = { param($r) (@($r.Codigos | ForEach-Object { "$($_.Codigo)/$($_.Tipo)" }) + @($r.Hallazgos | ForEach-Object { $_.Titulo }) + $r.Resultado + $r.Protocolo + $r.Modo06.Count) -join '|' }
    Test-Que ((& $firma $rvA) -eq (& $firma $rvB)) 'Al repetirlo da la misma revisión que el original'
    Test-Que ($rvB.Vin -eq '9BRBD48E2C0000000' -and $rvB.Auto.Modelo -eq 'Corolla') "Igual reconoce el modelo con el chasis tapado ($($rvB.Vin))"
    Test-Que ((Get-Content $Ses.UltimoInforme -Raw -Encoding UTF8) -match 'LECTURA GUARDADA DE UN AUTO VIRTUAL' -and $ui.txtResSub.Text -like 'LECTURA DE AUTO VIRTUAL*') 'El informe dice que es el registro de un auto virtual'
    Show-Pagina 'navOir'; Test-Que ($ui.btnOir.Visibility -eq 'Collapsed' -and $ui.txtOirSub.Text -like 'Esta lectura se guardó sin escuchar*') "Una lectura sin esa parte no ofrece escuchar: $($ui.txtOirSub.Text)"; Show-Pagina 'navRevisar'
    Save-Captura '14-registro-revision'
    Show-Pagina 'navInicio'
    Start-Todo $false @('registro', (Join-Path $AppDir 'version.txt'))
    Wait-Tarea 30
    Test-Que ($ui.txtConError.Text -like '*no es una lectura de McKay CarScan*') 'Avisa si el archivo no es un registro'

    Write-Host '--- Rueda del mouse y pantallas chicas'
    function Send-Rueda([int]$Delta, [int]$Veces, $En) {
        for ($i = 0; $i -lt $Veces; $i++) {
            $e = New-Object System.Windows.Input.MouseWheelEventArgs([System.Windows.Input.Mouse]::PrimaryDevice, 0, $Delta)
            $e.RoutedEvent = [System.Windows.UIElement]::PreviewMouseWheelEvent
            $En.RaiseEvent($e)
        }
        Wait-Ui 900
    }
    Connect-Virtual 'fallas'
    $ui.pgRevisar.ScrollToHome(); Wait-Ui 300
    Send-Rueda -120 1 $ui.txtResTitulo
    $uno = $ui.pgRevisar.VerticalOffset
    Test-Que ([Math]::Abs($uno - 48) -lt 2) "Un paso de una rueda común mueve lo de siempre ($uno)"
    $ui.pgRevisar.ScrollToHome(); Wait-Ui 300
    Send-Rueda -10 12 $ui.txtResTitulo
    $fino = $ui.pgRevisar.VerticalOffset
    Test-Que ([Math]::Abs($fino - 48) -lt 3) "El mismo giro en 12 pedacitos mueve lo mismo, no 12 veces más ($fino)"
    Send-Rueda 120 3 $ui.txtResTitulo
    Test-Que ($ui.pgRevisar.VerticalOffset -eq 0) 'Hacia arriba llega al principio y no se pasa'
    $areas = New-Object 'System.Collections.Generic.List[System.Windows.Rect]'; $areas.Add((New-Object System.Windows.Rect(0, 0, 1093, 574)))
    Set-Ubicacion $null $areas
    Wait-Ui 500
    Test-Que ($Win.ActualWidth -le 1093 -and $Win.ActualHeight -le 574 -and $Win.Top -ge 0 -and $Win.Left -ge 0) "En una notebook de 1366x768 al 125 % entra entera ($($Win.ActualWidth) x $($Win.ActualHeight))"
    Save-Captura '19-pantalla-chica'
    Show-Pagina 'navInicio'; Save-Captura '19b-pantalla-chica-inicio'
    foreach ($an in 1000, 930, 860) { $Win.Width = $an; Wait-Ui 300; $der = Get-BordeDerecho $ui.btnConectar; Test-Que ($ui.gaFondo.Velo -ge 0.5 -or $der -le (Get-FrenteAuto) + 40) "Con la ventana de $an, el texto de Inicio se lee: o termina antes del auto o el fondo está oscurecido ($([int]$der), $([int](Get-FrenteAuto)) y $($ui.gaFondo.Velo))" }
    $Win.Width = 1093; Wait-Ui 200
    Show-Pagina 'navVivo'; Save-Captura '19c-pantalla-chica-vivo'
    $areas[0] = New-Object System.Windows.Rect(0, 0, 911, 480)
    Set-Ubicacion $null $areas
    Show-Pagina 'navRevisar'; Wait-Ui 400
    Test-Que ($Win.ActualWidth -le 911 -and $Win.ActualHeight -le 480) "Y al 150 % también ($($Win.ActualWidth) x $($Win.ActualHeight))"
    Save-Captura '19d-pantalla-muy-chica'
    Show-Pagina 'navVivo'; Save-Captura '19e-pantalla-muy-chica-vivo'
    $Win.MinWidth = 600; $Win.Width = 1240; $Win.Height = 760; $Win.Left = 0; $Win.Top = 0
    Wait-Ui 300

    Write-Host '--- Buscador y otras pantallas'
    Find-Codigo 'inyeccion'; Test-Que ($ui.lstCodigos.Items.Count -gt 50 -and $ui.txtErrSub.Text -like '*los primeros 80 de*') "Busca sin mirar los acentos: $($ui.txtErrSub.Text)"
    Find-Codigo 'xyzxyz'; Test-Que ($ui.ccErrVacio.Visibility -eq 'Visible' -and $ui.svDetalle.Visibility -eq 'Collapsed' -and $ui.ccErrVacio.Tag -eq 'Sin resultados') 'Si no encuentra nada, no deja a la vista el código anterior'
    Find-Codigo 'C1301'; $q = @($ui.lstCodigos.ItemsSource); Test-Que ($q.Count -eq 2 -and $q[0].Sub -like '*Peugeot, Citroën, DS (computadora de los frenos)*' -and $q[0].Titulo -ne $q[1].Titulo) "De un código propio de Peugeot dice todo lo que puede querer decir, una vez cada cosa: $(@($q | ForEach-Object { $_.Titulo }) -join ' / ')"; Save-Captura '11c-codigo-peugeot'
    Find-Codigo 'P0301'
    Wait-Ui 300
    Test-Que ($ui.txtDetCodigo.Text -eq 'P0301') 'El buscador encuentra P0301'
    Save-Captura '9-buscador'
    Show-Pagina 'navHistorial'
    Wait-Ui 300
    Test-Que (@($ui.lstHistorial.ItemsSource).Count -eq 0 -and $ui.txtHistVacio.Visibility -eq 'Visible') 'Después de probar con todos los autos virtuales, el historial sigue vacío'
    Save-Captura '10b-historial-vacio'
    # Para ver la lista llena se guardan dos como si fueran de autos de verdad
    [McKayCarScan.Historial]::IncluirVirtuales = $true
    foreach ($x in 'fallas', 'sano') { Connect-Virtual $x }
    Show-Pagina 'navHistorial'; Wait-Ui 300
    Test-Que (@($ui.lstHistorial.ItemsSource).Count -eq 2 -and @($ui.lstHistorial.ItemsSource | Where-Object { $_.Abrir -like 'informe|*.html' -and (Test-Path $_.Archivo) }).Count -eq 2) 'El historial guarda las revisiones, cada una con su informe'
    Save-Captura '10-historial'
    $t0 = @($ui.lstHistorial.ItemsSource); Test-Que (@($t0 | Where-Object { $_.Nombre -and $_.Cuando -match '^(Hoy|Ayer), ' -and $_.Salio -and $_.KmCorto -and $_.Foto -and $_.Ver -like 'bib|ver|*' }).Count -eq 2 -and @($t0 | Where-Object { $_.Salio -like 'Sin fallas*' }).Count -eq 1) "Cada tarjeta dice qué auto es, cuándo, cómo salió y los km: $(@($t0 | ForEach-Object { "$($_.Nombre), $($_.Cuando), $($_.Salio), km $($_.KmCorto)" }) -join ' / ')"
    $tg = $null; $cola = New-Object System.Collections.Queue; $cola.Enqueue($ui.lstHistorial); while ($cola.Count -and -not $tg) { $z = $cola.Dequeue(); if ($z -is [System.Windows.Controls.Primitives.ToggleButton]) { $tg = $z }; for ($i = 0; $i -lt [System.Windows.Media.VisualTreeHelper]::GetChildrenCount($z); $i++) { $cola.Enqueue([System.Windows.Media.VisualTreeHelper]::GetChild($z, $i)) } }
    $tg.IsChecked = $true; Wait-Ui 300; $mn = @([System.Windows.LogicalTreeHelper]::GetChildren($tg.Parent) | Where-Object { $_ -is [System.Windows.Controls.Primitives.Popup] })[0]; $op = @($mn.Child.Child.Children | Where-Object { $_.Visibility -eq 'Visible' })
    Test-Que ($mn.IsOpen -and (@($op | ForEach-Object Content) -join ', ') -eq 'Preguntarle a Claude, Anotar qué era al final, Abrir la hoja, Archivo para mandar, Borrar') "Los tres puntitos abren lo demás: $(@($op | ForEach-Object Content) -join ', ')"
    Invoke-Clic $op[4]; Wait-Ui 200; Test-Que (-not $mn.IsOpen -and @($ui.lstHistorial.ItemsSource | Where-Object { $_.VerBorrar -eq 'Visible' }).Count -eq 1) 'Al tocar uno el menú se cierra; «Borrar» pregunta'; Invoke-Biblioteca 'no' ''
    # Los de antes, sin la lectura al lado, y las pruebas de manejo viejas: se abre su informe
    $e1 = New-Object McKayCarScan.EntradaHistorial; $e1.Fecha = (Get-Date).AddDays(-1); $e1.Patente = ''; $e1.Vin = ''; $e1.Marca = 'Toyota'; $e1.Anio = '2012'; $e1.Resultado = 'atencion'; $e1.ResultadoTexto = 'x'; $e1.Archivo = 'C:\no\esta.html'; $e1.Tipo = 'manejo'; $fm = ConvertTo-FilaHistorial $e1; $e1.Tipo = 'revision'; $fr = ConvertTo-FilaHistorial $e1
    Test-Que ($fm.Salio -eq 'Prueba de manejo' -and $fm.Ver -like 'informe|*' -and $fm.VerLectura -eq 'Collapsed' -and $fr.Ver -like 'informe|*' -and $fr.Salio -eq 'Para revisar' -and $fr.KmCorto -eq 'no se pudieron leer' -and $fr.Cuando -like 'Ayer, *') "Las de versiones viejas siguen abriendo: $($fm.Nombre), $($fm.Salio), $($fr.Cuando)"
    $h0 = @($ui.lstHistorial.ItemsSource | Where-Object { $_.Corto -eq 'Tiene problemas' })[0]; $e0 = @([McKayCarScan.Historial]::Leer() | Where-Object { $_.Archivo -eq $h0.Archivo })[0]
    Test-Que ($e0.HayLectura -and $h0.HayLectura) 'Al lado de cada informe queda la lectura entera'
    $escAntes = $script:CarpetaRegistros; $script:CarpetaRegistros = Join-Path $env:TEMP 'carscan-mandar'; New-Item -ItemType Directory $script:CarpetaRegistros -Force | Out-Null
    Invoke-Biblioteca 'mandar' $h0.Archivo; $fm = @(Get-ChildItem $script:CarpetaRegistros -Filter '*.txt')[0]
    Test-Que ($fm -and $ui.txtHistAviso.Text -like 'Está en Documentos*' -and -not ((Get-Content $fm.FullName -Raw -Encoding UTF8) -replace ' ', '').Contains($e0.Vin)) "Archivo para mandar, con el chasis tapado: $($fm.Name)"
    Remove-Item $script:CarpetaRegistros -Recurse -Force; $script:CarpetaRegistros = $escAntes
    Invoke-Biblioteca 'ver' $h0.Archivo; Wait-Tarea 60; Wait-Tarea 60; $rvH = $script:Revision
    Test-Que ($rvH.DeBiblioteca -and $rvH.Resultado -eq $e0.Resultado -and $rvH.Juntos().Count -eq $e0.Codigos -and $rvH.Vin -eq $e0.Vin -and $Ses.UltimoInforme -eq $e0.Archivo -and @([McKayCarScan.Historial]::Leer()).Count -eq 2 -and $ui.bxTira.Visibility -eq 'Collapsed') "Ver de nuevo un auto guardado: el mismo resultado, sin guardarlo otra vez ($($rvH.Resultado), $($rvH.Juntos().Count) fallas)"
    Save-Captura '10d-ver-de-nuevo'
    Show-Pagina 'navHistorial'; Wait-Ui 200; Invoke-Biblioteca 'borrar' $h0.Archivo; Wait-Ui 200
    Test-Que (@($ui.lstHistorial.ItemsSource | Where-Object { $_.VerBorrar -eq 'Visible' }).Count -eq 1 -and @([McKayCarScan.Historial]::Leer()).Count -eq 2) 'Antes de borrar pregunta'; Save-Captura '10e-borrar'
    Invoke-Biblioteca 'no' ''; Test-Que (@($ui.lstHistorial.ItemsSource | Where-Object { $_.VerBorrar -eq 'Visible' }).Count -eq 0) 'Con «No» queda como estaba'
    # Otra lectura del mismo auto: sigue siendo un solo cuadrado, y adentro están las dos
    Connect-Virtual 'sano'; Show-Pagina 'navHistorial'; Wait-Ui 300; $g = @($ui.lstHistorial.ItemsSource | Where-Object { $_.VecesTexto -eq '2 lecturas' }); Test-Que (@($ui.lstHistorial.ItemsSource).Count -eq 2 -and $g.Count -eq 1 -and $g[0].VerLista -eq 'Visible' -and $g[0].VerUna -eq 'Collapsed' -and $ui.txtHistSub.Text -like '2 autos, con 3 lecturas*') "Un solo cuadrado por auto: $($ui.txtHistSub.Text)"; Save-Captura '10f-un-auto'
    Invoke-Biblioteca 'lista' $g[0].Lista.Split('|')[2]; Wait-Ui 300; Test-Que ($ui.spHistUno.Visibility -eq 'Visible' -and $ui.txtHistUno.Text -like '*sus 2 lecturas' -and @($ui.lstHistorial.ItemsSource | Where-Object { $_.VerUna -eq 'Visible' -and $_.VerSacar -eq 'Visible' }).Count -eq 2) "Sus lecturas: $($ui.txtHistUno.Text)"; Save-Captura '10g-sus-lecturas'
    $g2 = @($ui.lstHistorial.ItemsSource)[0].Archivo; Invoke-Clic $ui.btnHistTodos; Wait-Ui 200; Test-Que ($ui.spHistUno.Visibility -eq 'Collapsed' -and @($ui.lstHistorial.ItemsSource).Count -eq 2) 'Vuelve a todos'
    Invoke-Biblioteca 'ver' $g2; Wait-Tarea 60; Wait-Tarea 60; Test-Que ($script:Revision.DeBiblioteca -and $Ses.UltimoInforme -eq $g2) 'Al abrir una se miran también las otras'; Invoke-Clic $ui.btnDesconectar; [void][McKayCarScan.Historial]::Borrar($g2); Show-Pagina 'navHistorial'; Update-Historial
    $copia = Join-Path $env:TEMP 'carscan-hist'; Remove-Item $copia -Recurse -Force -ErrorAction SilentlyContinue; Copy-Item ([McKayCarScan.Historial]::Carpeta) $copia -Recurse
    Invoke-Biblioteca 'si' $h0.Archivo; Test-Que (@([McKayCarScan.Historial]::Leer()).Count -eq 1 -and -not (Test-Path $h0.Archivo) -and -not (Test-Path $e0.Lectura) -and @($ui.lstHistorial.ItemsSource).Count -eq 1) 'Borrar saca ese auto y ningún otro'
    Copy-Item (Join-Path $copia '*') ([McKayCarScan.Historial]::Carpeta) -Force; Connect-Virtual 'sano'
    [void](Get-ChildItem ([McKayCarScan.Historial]::Carpeta) -Filter '*.html' | Sort-Object LastWriteTime | Select-Object -Last 1 | ForEach-Object { [McKayCarScan.Historial]::Borrar($_.FullName) }); Update-Historial
    Invoke-Clic $ui.btnDesconectar; Show-Pagina 'navInicio'; Wait-Ui 200; $l = @($ui.icUltimos.ItemsSource); Test-Que ($l.Count -eq 2 -and $ui.spUltimos.Visibility -eq 'Visible' -and $ui.btnVerTodos.IsVisible -and @($l | Where-Object { $_.Foto -and $_.KmMio -and $_.VerTexto -eq 'Ver informe' -and $_.Ver -like 'bib|ver|*' -and $_.VerUsar -eq 'Collapsed' }).Count -eq 2) "En Inicio están «Tus autos», y su informe se abre acá adentro: $(@($l | ForEach-Object { "$($_.Nombre), $($_.KmMio), $($_.Salio)" }) -join ' / ')"; Save-Captura '10c-tus-autos'
    Invoke-Biblioteca 'ver' $l[0].Ver.Split('|')[2]; Wait-Tarea 60; Wait-Tarea 60; Test-Que ($script:Revision.DeBiblioteca -and $ui.navRevisar.IsChecked) '«Ver informe» lo muestra en la app'; Invoke-Clic $ui.btnDesconectar; Show-Pagina 'navInicio'
    Write-Host '--- Autos: imágenes y listado de ARCA'
    $sw = [Diagnostics.Stopwatch]::StartNew(); Show-Pagina 'navPiezas'; $Win.Dispatcher.Invoke([Action]{}, [System.Windows.Threading.DispatcherPriority]::Loaded); $ms = $sw.ElapsedMilliseconds
    $grupos = @($ui.spGrupos.Children); $mu = @()
    foreach ($g in $grupos) { $g.IsChecked = $true; Wait-Ui 60; $mu += @($ui.icMuestra.ItemsSource) }
    Test-Que ($mu.Count -eq 54 -and @($mu | ForEach-Object Id | Select-Object -Unique).Count -eq 54 -and @($mu | Where-Object { -not $_.Foto }).Count -eq 0) "La pantalla Piezas muestra las $($mu.Count), en $($grupos.Count) grupos ($ms ms)"
    $grupos[0].IsChecked = $true; Wait-Ui 200; Test-Que ((Measure-Imagenes $ui.icMuestra) -eq @($ui.icMuestra.ItemsSource).Count) 'Y se dibujan'
    Save-Captura '26-piezas'
    $ui.txtMuestraBuscar.Text = 'valvula'; Wait-Ui 200; Test-Que (@($ui.icMuestra.ItemsSource).Count -in 2..8 -and @($grupos | Where-Object { $_.IsChecked }).Count -eq 0) "Buscar «valvula»: $($ui.txtMuestraSub.Text)"; $ui.txtMuestraBuscar.Text = 'zzz'; Wait-Ui 100; Test-Que ($ui.txtMuestraSub.Text -like 'No hay*') 'Si no está, lo dice'; $ui.txtMuestraBuscar.Text = 'turbo'; Wait-Ui 300
    $bt = $null; $cola = New-Object System.Collections.Queue; $cola.Enqueue($ui.icMuestra); while ($cola.Count -and -not $bt) { $z = $cola.Dequeue(); if ($z -is [System.Windows.Controls.Button] -and $z.Tag -eq 'pieza|turbo') { $bt = $z }; for ($i = 0; $i -lt [System.Windows.Media.VisualTreeHelper]::GetChildrenCount($z); $i++) { $cola.Enqueue([System.Windows.Media.VisualTreeHelper]::GetChild($z, $i)) } }
    Invoke-Clic $bt; Wait-Ui 200
    Test-Que ([McKayCarScan.Muestrario]::Codigos('correa', '').Count -gt 0 -and $ui.txtPiezaTitulo.Text -eq 'Turbo' -and $ui.wpPiezaPartes.Children.Count -eq 4 -and ([McKayCarScan.Dibujos]::Prendidas -join ' ') -eq 'turbo:r' -and $ui.txtPiezaCod.Text -like '*P0299*') "Al tocar el turbo se ve grande: $($ui.txtPiezaCodTit.Text) $($ui.txtPiezaCod.Text -replace "`n", ' / ')"
    $ui.txtMuestraBuscar.Text = ''; Wait-Ui 200; Test-Que ($script:MuestraGrupo -eq 'Entrada de aire' -or $script:PiezaGrande) "Al borrar lo escrito vuelve a los grupos: $($script:MuestraGrupo)"
    Show-PiezaGrande 'turbo'; Wait-Ui 100; Test-Que (@($ui.icMuestra.ItemsSource | Where-Object { $_.Elegida }).Count -eq 1 -and @($ui.icMuestra.ItemsSource | Where-Object { $_.Elegida })[0].Id -eq 'turbo') 'En la lista queda marcada la que se está viendo'
    $marca = { @(foreach ($i in 0..($ui.icMuestra.Items.Count - 1)) { $b = [System.Windows.Media.VisualTreeHelper]::GetChild($ui.icMuestra.ItemContainerGenerator.ContainerFromIndex($i), 0); if ($b.Template.FindName('t_bd', $b).BorderBrush.Color.A -gt 0) { $b.DataContext.Id } }) -join ',' }
    Show-PiezaGrande 'optica'; Wait-Ui 200; $m1 = & $marca; Show-PiezaGrande 'farotrasero'; Wait-Ui 200; $m2 = & $marca; Test-Que ($m1 -eq 'optica' -and $m2 -eq 'farotrasero') "Y el marco pasa de una a otra: $m1, $m2"; Save-Captura '26g-pieza-faro-trasero'; Show-PiezaGrande 'turbo'; Wait-Ui 100
    Save-Captura '26d-pieza-turbo'
    $ui.wpPiezaPartes.Children[1].IsChecked = $true; $ui.tabPiezaA.IsChecked = $true; Test-Que (([McKayCarScan.Dibujos]::Prendidas -join ' ') -eq 'valvula:a') 'Se prende la parte y el color que uno elige'
    $ui.wpPiezaPartes.Children[3].IsChecked = $true; $ui.tabPiezaV.IsChecked = $true; Test-Que ([McKayCarScan.Dibujos]::Prendidas.Count -eq 3) 'Y todas juntas'
    $ui.tabPiezaG.IsChecked = $true; Test-Que ([McKayCarScan.Dibujos]::Prendidas.Count -eq 0) 'Y apagada'
    $ui.tabPiezaR.IsChecked = $true
    $malP = @(); $visto = @(); Show-PiezaGrande 'motor-l3'; foreach ($i in 1..54) { $visto += $script:PiezaGrande; if (-not $ui.ccPieza.Content -or -not $ui.txtPiezaQue.Text -or [McKayCarScan.Dibujos]::Prendidas.Count -ne 1) { $malP += $script:PiezaGrande }; Invoke-Clic $ui.btnPiezaSigue }
    Test-Que ($malP.Count -eq 0 -and @($visto | Select-Object -Unique).Count -eq 54 -and $script:PiezaGrande -eq 'motor-l3') "Con «Siguiente» se recorren las 54 $($malP -join ', ')"
    Show-PiezaGrande 'motor-l4'; Test-Que ($ui.wpPiezaPartes.Children.Count -eq 5) 'El motor de 4 cilindros tiene sus cuatro partes: el block solo se usa en Mala fama'
    Show-PiezaGrande 'escape4'; Save-Captura '26e-pieza-escape4'; $ui.tabPiezaV.IsChecked = $true; Show-PiezaGrande 'motor-v6'; Save-Captura '26f-pieza-v6'; $ui.tabPiezaR.IsChecked = $true
    Write-Host '--- Mala fama'
    $sw = [Diagnostics.Stopwatch]::StartNew(); Show-Pagina 'navFama'; $Win.Dispatcher.Invoke([Action]{}, [System.Windows.Threading.DispatcherPriority]::Loaded); $ms = $sw.ElapsedMilliseconds
    function Wait-Cartas { for ($i = 0; $i -lt 100 -and $script:FamaFaltan.Count; $i++) { Wait-Ui 60 }; Wait-Ui 100 }
    Wait-Cartas
    $fa = @([McKayCarScan.MalaFama]::Todos); $en = @($ui.icFama.ItemsSource)
    Test-Que ($fa.Count -eq 121 -and $en.Count -eq 121 -and (Measure-Imagenes $ui.icFama) -eq 121 -and $ms -lt 1500) "La pantalla Mala fama muestra las $($en.Count) tarjetas ($ms ms): $($ui.txtFamaSub.Text)"
    $malF = @(foreach ($x in $fa) { $f = $x.Falla; if (-not $f.Corta -or -not $f.Falla -or -not $f.Mirar -or -not $f.Quien -or -not $f.Enlaces.Count -or @($f.Enlaces | Where-Object { $_ -notmatch '^https://' }).Count -or $f.Tipo -notin 'correa', 'caja', 'motor', 'otros' -or $x.Desde -gt $x.Hasta) { $x.Id } })
    Test-Que ($malF.Count -eq 0) "Todas dicen qué falla, qué mirar, quién lo cuenta y dónde leerlo $($malF -join ', ')"
    $otroAuto = @(foreach ($x in $fa) { $im = [McKayCarScan.Imagenes]::Buscar($x.Imagen); if (-not [McKayCarScan.Imagenes]::EsSimbolo($x.Imagen) -and ($im.EsMarca -ne $x.Marca -or $im.EsModelo -ne $x.Modelo -or (($im.EsDesde -gt $x.Hasta -or $im.EsHasta -lt $x.Desde) -ne $x.OtrosAnios))) { $x.Id } })
    Test-Que ($otroAuto.Count -eq 0) "Ninguna muestra la imagen de otro auto, y si es de otros años lo dice ($(@($fa | Where-Object { [McKayCarScan.Imagenes]::EsSimbolo($_.Imagen) }).Count) sin imagen) $($otroAuto -join ', ')"
    $sinElegir = @(foreach ($x in $fa) { if (-not @([McKayCarScan.Modelos]::MotoresDe($x.Marca, $x.Modelo)).Count) { $x.Titulo } })
    Test-Que ($sinElegir.Count -eq 0) "Todos se pueden elegir en la app $($sinElegir -join ', ')"
    Test-Que ($en[0].Falla.DeAca -and -not $en[120].Falla.DeAca -and @($en | Where-Object { -not $_.Falla.DeAca }).Count -eq 19) "Primero las marcas con casos de acá; las otras lo dicen ($($en[0].Titulo) … $($en[120].Titulo))"
    $sinParte = @(foreach ($f in @($fa | ForEach-Object Falla)) { if ($f.Imagen) { $r = Get-Content (Join-Path ([McKayCarScan.Piezas]::Carpeta) "$($f.Imagen).txt"); foreach ($q in $f.Parte.Split(',')) { if ($q -and -not @($r | Where-Object { $_.StartsWith("$q a ") }).Count) { "$($f.Id): $q" } } } })
    Test-Que ($sinParte.Count -eq 0) "Cada parte que prende una falla está dibujada $($sinParte -join ', ')"
    Save-Captura '30-fama'; $ui.svFamaLista.ScrollToVerticalOffset(900); Save-Captura '30b-fama-abajo'; $ui.svFamaLista.ScrollToTop()
    foreach ($c in @('suran', 3), @('peugeot 2008', 1), @('focus 2015', 1), @('focus 2009', 0), @('correa', 13), @('citroën', 14), @('citroen', 14), @('mini', 1), @('307', 3), @('block', 7), @('termostato', 5)) {
        $ui.txtFamaBuscar.Text = $c[0]; Wait-Cartas; $n = @($ui.icFama.ItemsSource).Count
        Test-Que ($n -eq $c[1]) "Buscar «$($c[0])»: $n · $($ui.txtFamaSub.Text)"
    }
    $ui.txtFamaBuscar.Text = ''; $ui.cbFamaMarca.SelectedItem = 'Ford'; $ui.tabFamaCaja.IsChecked = $true; Wait-Cartas
    $en = @($ui.icFama.ItemsSource)
    Test-Que ($en.Count -eq 3 -and -not @($en | Where-Object { $_.Marca -ne 'Ford' -or $_.Falla.Tipo -ne 'caja' }).Count -and $ui.btnFamaLimpiar.Visibility -eq 'Visible') "Ford y caja: $(@($en | ForEach-Object Titulo) -join ', ')"
    Save-Captura '30c-fama-ford-caja'
    Invoke-Clic $ui.btnFamaLimpiar; Wait-Cartas; Test-Que (@($ui.icFama.ItemsSource).Count -eq 121 -and $ui.btnFamaLimpiar.Visibility -eq 'Collapsed') 'Quitar filtros vuelve a mostrar todas'
    $bt = $null; $cola = New-Object System.Collections.Queue; $cola.Enqueue($ui.icFama); while ($cola.Count -and -not $bt) { $z = $cola.Dequeue(); if ($z -is [System.Windows.Controls.Button] -and $z.Tag -eq 'fama|thp|Peugeot|208') { $bt = $z }; for ($i = 0; $i -lt [System.Windows.Media.VisualTreeHelper]::GetChildrenCount($z); $i++) { $cola.Enqueue([System.Windows.Media.VisualTreeHelper]::GetChild($z, $i)) } }
    Invoke-Clic $bt; Wait-Ui 200
    Test-Que ($ui.svFama.Visibility -eq 'Visible' -and $ui.gdFamaLista.Visibility -eq 'Collapsed' -and $ui.txtFamaTitulo.Text -eq 'Peugeot 208' -and $ui.txtFamaSolo.Text -like 'El problema es de: *' -and $ui.txtFamaSoloPie.Text -like '*es de esa versión, no de las otras*' -and @($ui.icFamaEnlaces.ItemsSource).Count -eq 2 -and @($ui.icFamaOtras.ItemsSource).Count -eq 5) "Al tocar el 208 se abre: $($ui.txtFamaPie.Text) · $($ui.txtFamaCorta.Text) · también $(@($ui.icFamaOtras.ItemsSource)[0].Texto)"
    Save-Captura '30d-fama-208'; $ui.svFama.ScrollToEnd(); Save-Captura '30e-fama-208-abajo'
    $visto = @(); foreach ($i in 1..121) { $visto += $script:FamaGrande; if (-not $ui.avFama.Auto -or -not $ui.avFama.Zona -or -not $ui.txtFamaMirar.Text) { $malF += $script:FamaGrande }; Invoke-Clic $ui.btnFamaSigue }
    Test-Que ($malF.Count -eq 0 -and @($visto | Select-Object -Unique).Count -eq 121 -and $script:FamaGrande -eq 'thp|Peugeot|208') "Con «Siguiente» se recorren las 121 $($malF -join ', ')"
    Test-Que (-not @([McKayCarScan.MalaFama]::Todos | Where-Object { -not $_.Zona }).Count -and @([McKayCarScan.MalaFama]::Todos | Where-Object { $_.Imagen -and $_.OtrosAnios -and -not [McKayCarScan.Imagenes]::EsSimbolo($_.Imagen) -and [McKayCarScan.Imagenes]::Buscar($_.Imagen).EsModelo -ne $_.Modelo }).Count -eq 0) "Cada falla marca una parte del auto; si la foto es de otros años, es del mismo modelo ($(@([McKayCarScan.MalaFama]::Todos | Where-Object { [McKayCarScan.Imagenes]::EsSimbolo($_.Imagen) }).Count) sin imagen)"
    Show-FamaGrande 'kuga|Ford|Kuga'; Wait-Ui 600; Test-Que ($ui.avFama.Barrido -eq 1 -and $ui.avFama.Traza -eq 1 -and $ui.avFama.Sale -in 'derecha', 'abajo') "El holograma con su línea hacia el panel ($($ui.avFama.Sale))"; Save-Captura '30f-fama-kuga'
    $k = 0; foreach ($x in 'direccion|Peugeot|307', 'direccion|Citroën|C4', 'correa-ds|DS|3', 'mini|Mini|Cooper S', 'correa-seca-208|Peugeot|208', 'dpf-toyota|Toyota|Hilux', 'amarok-iny|Volkswagen|Amarok', 'caja-duster|Renault|Duster', 'embrague-prisma|Chevrolet|Prisma', 'agua-suran|Volkswagen|Suran', 'tapones-fiesta|Ford|Fiesta', 'agua-spin|Chevrolet|Spin', 'agua-tracker|Chevrolet|Tracker', 'agua-ecosport|Ford|EcoSport', 'airbag-fiat|Fiat|Palio', 'abs-408|Peugeot|408', 'direccion-c3|Citroën|C3', 'agua-208|Peugeot|208', 'block-208|Peugeot|208', 'block-14|Peugeot|207', 'block-14|Citroën|C3', 'enfriador-psa|Peugeot|Partner', 'enfriador-cruze|Chevrolet|Cruze', 'piso-207|Peugeot|207', 'airbag-207|Peugeot|207', 'gnc-etios|Toyota|Etios') { $k++; Show-FamaGrande $x; Test-Que ($script:FamaGrande -eq $x -and $ui.txtFamaMirar.Text) "$($ui.txtFamaTitulo.Text): $($ui.txtFamaPie.Text) · $($ui.txtFamaCorta.Text)"; Save-Captura "30g$k-fama-nuevo" }
    Invoke-Clic $ui.btnFamaVolver; Test-Que ($ui.svFama.Visibility -eq 'Collapsed' -and $ui.gdFamaLista.Visibility -eq 'Visible') 'Vuelve a la lista'
    $sw = [Diagnostics.Stopwatch]::StartNew(); Show-Pagina 'navAutos'; $Win.Dispatcher.Invoke([Action]{}, [System.Windows.Threading.DispatcherPriority]::Loaded); $ms = $sw.ElapsedMilliseconds
    Test-Que ($ms -lt 1500) "La pantalla Autos aparece en $ms milésimas"
    for ($i = 0; $i -lt 200 -and $script:CartasFaltan.Count; $i++) { Wait-Ui 60 }; Wait-Ui 500
    # Las fotos de relleno de las pruebas no traen las líneas: con esas se ve la foto y nada más
    $conLineas = [bool]@(Get-ChildItem (Join-Path $AppDir 'datos\autos-ci') -Filter '*-d.jpg' -ErrorAction SilentlyContinue | Select-Object -First 1).Count; function Test-Lineas($Id) { $conLineas -or [McKayCarScan.Imagenes]::Buscar($Id).Archivo -notlike '*\autos-ci\*' }
    $sinFoto = @(foreach ($x in $ui.icAutos.ItemsSource) { if (-not [McKayCarScan.Imagenes]::Miniatura($x.Id) -or ((Test-Lineas $x.Id) -and -not [McKayCarScan.Imagenes]::DentroChica($x.Id))) { $x.Id } })
    Test-Que ($sinFoto.Count -eq 0) "En la galería están todas las imágenes, la foto y el holograma $($sinFoto -join ', ')"
    # Además de estar, se tienen que dibujar: se miran los píxeles de las primeras tarjetas
    $rtb = New-Object System.Windows.Media.Imaging.RenderTargetBitmap(500, 200, 96, 96, [System.Windows.Media.PixelFormats]::Pbgra32)
    $dv = New-Object System.Windows.Media.DrawingVisual; $dc = $dv.RenderOpen(); $vb = New-Object System.Windows.Media.VisualBrush $ui.icAutos; $vb.Stretch = 'None'; $vb.AlignmentX = 'Left'; $vb.AlignmentY = 'Top'
    $dc.DrawRectangle($vb, $null, (New-Object System.Windows.Rect(0, 0, 500, 200))); $dc.Close(); $rtb.Render($dv)
    $px = New-Object byte[] (500 * 200 * 4); $rtb.CopyPixels($px, 2000, 0); $tonos = @{}; for ($i = 40 * 2000; $i -lt 150 * 2000; $i += 28) { $tonos[("{0},{1},{2}" -f ($px[$i] -shr 3), ($px[$i + 1] -shr 3), ($px[$i + 2] -shr 3))] = 1 }
    Test-Que ($(if (@([McKayCarScan.Imagenes]::Todas | Where-Object { $_.Aparte }).Count) { $true } else { $tonos.Count -gt 30 })) "Y se dibujan ($($tonos.Count) colores distintos)"
    $total = @($ui.icAutos.ItemsSource).Count
    Test-Que ($total -eq [McKayCarScan.Imagenes]::Visibles.Count -and ($total -eq 37 -or -not @($ui.icAutos.ItemsSource | Where-Object { $_.Id -notlike 'ci-*' }).Count) -and $ui.txtAutosSub.Text -like "$total autos.*") "La galería muestra todas las imágenes: $($ui.txtAutosSub.Text)"
    Test-Que ($(if (@([McKayCarScan.Imagenes]::Todas | Where-Object { $_.Aparte }).Count) { $ui.txtSinImagen.Text -like '*(1), se muestra el símbolo de la app: Volkswagen Polo Classic.' } else { $ui.txtSinImagen.Text -like 'Todavía sin imagen*' })) "Modelos sin ninguna imagen: «$($ui.txtSinImagen.Text)»"
    $ui.svFotos.ScrollToVerticalOffset(0); Save-Captura '20-autos'
    $ui.svFotos.ScrollToVerticalOffset(1500); Save-Captura '20a-autos-abajo'; $ui.svFotos.ScrollToVerticalOffset(0)
    $ui.txtAutosBuscar.Text = 'hilux'; Wait-Ui 700
    $gh = @($ui.icAutos.ItemsSource)
    Test-Que ($gh.Count -ge 2 -and -not @($gh | Where-Object { $_.Titulo -ne 'Toyota Hilux' }).Count) "Buscar «hilux» deja solo la Hilux: $(@($gh | ForEach-Object Pie) -join ', ')"
    Save-Captura '20b-autos-hilux'
    Show-AutoGrande $gh[0].Id; Wait-Ui 200
    Test-Que ($ui.svAuto.Visibility -eq 'Visible' -and $ui.txtAutoTitulo.Text -eq 'Toyota Hilux' -and $ui.avAuto.Auto -eq $gh[0].Id -and -not $ui.avAuto.Encima -and $ui.txtAutoMotores.Text -match 'cilindros') "Al tocar uno se abre: $($ui.txtAutoPie.Text) · $($ui.txtAutoMotores.Text -replace "`n", ' / ')"
    Test-Que (@($ui.icAutoKm.ItemsSource).Count -eq 1 -and @($ui.icAutoKm.ItemsSource)[0].Titulo -eq 'Es probable que no' -and $ui.txtAutoKm.Visibility -eq 'Visible') "Antes de ir a verlo, dice si se pueden comparar los km: $(@($ui.icAutoKm.ItemsSource)[0].Titulo). $(@($ui.icAutoKm.ItemsSource)[0].Texto)"
    Save-Captura '20c-auto-foto'; $ui.tabAutoDentro.IsChecked = $true; Wait-Ui 700; Test-Que ($ui.avAuto.Barrido -eq 1) 'Y se ve el holograma'; Save-Captura '20d-auto-holograma'
    Invoke-Clic $ui.btnAutoSigue; Test-Que ($script:AutoGrande -eq $gh[1].Id) 'Pasa al siguiente'
    $malA = @(foreach ($x in [McKayCarScan.Imagenes]::Todas) { Show-AutoGrande $x.Id; if ($ui.avAuto.Auto -ne $x.Id -or ((Test-Lineas $x.Id) -and -not [McKayCarScan.Imagenes]::Dentro($x.Id)) -or -not $ui.txtAutoMotores.Text -or -not @($ui.icAutoKm.ItemsSource)[0].Texto) { $x.Id } }); Test-Que ($malA.Count -eq 0) "Todos los autos tienen su holograma $($malA -join ', ')"
    $ui.tabAutoFoto.IsChecked = $true; Invoke-Clic $ui.btnAutoVolver; Test-Que ($ui.svAuto.Visibility -eq 'Collapsed' -and $ui.gdAutosLista.Visibility -eq 'Visible') 'Y vuelve a la grilla'
    $ui.tabArca.IsChecked = $true; Wait-Ui 700
    Test-Que ($ui.ccArca.Visibility -eq 'Visible' -and $ui.svFotos.Visibility -eq 'Collapsed' -and @($ui.dgArca.ItemsSource).Count -gt 50) "En el listado, «hilux»: $($ui.txtAutosSub.Text)"
    Save-Captura '21-arca-hilux'
    Invoke-Clic $ui.btnAutosLimpiar; Wait-Ui 500
    Test-Que (@($ui.dgArca.ItemsSource).Count -eq 11936 -and $ui.btnAutosLimpiar.Visibility -eq 'Collapsed') "Sin filtros: $($ui.txtAutosSub.Text)"
    $ui.cbAutosMarca.SelectedItem = 'Volkswagen'; Wait-Ui 200
    Test-Que ($ui.cbArcaModelo.IsEnabled -and $ui.cbArcaModelo.Items.Contains('GOLF')) 'Al elegir la marca se pueden elegir sus modelos'
    $ui.cbArcaModelo.SelectedItem = 'GOLF'; $ui.cbArcaAnio.SelectedItem = '2015'; Wait-Ui 300
    $lg = @($ui.dgArca.ItemsSource)
    Test-Que ($lg.Count -gt 3 -and -not @($lg | Where-Object { $_.Marca -ne 'Volkswagen' -or $_.Modelo -ne 'GOLF' -or $_.Desde -gt 2015 -or $_.Hasta -lt 2015 }).Count) "Golf de 2015: $($ui.txtAutosSub.Text)"
    $col = @($ui.dgArca.Columns | Where-Object { $_.SortMemberPath -eq 'Valor' })[0]
    $ui.dgArca.Items.SortDescriptions.Add((New-Object System.ComponentModel.SortDescription 'Valor', 'Descending')); $col.SortDirection = 'Descending'; Wait-Ui 200
    Test-Que ($ui.dgArca.Items[0].Valor -ge $ui.dgArca.Items[1].Valor -and $ui.dgArca.Items[0].Valor -gt 0) "Ordena por valor: $($ui.dgArca.Items[0].Version) $($ui.dgArca.Items[0].ValorTexto)"
    Save-Captura '21b-arca-golf-2015'
    $ui.txtAutosBuscar.Text = 'gti'; Wait-Ui 700
    Test-Que ($ui.dgArca.Items.SortDescriptions.Count -eq 1 -and @($ui.dgArca.ItemsSource).Count -ge 1) 'Al filtrar conserva el orden'
    $ui.txtAutosBuscar.Text = 'zzz'; Wait-Ui 700
    Test-Que ($ui.txtArcaVacio.Visibility -eq 'Visible') 'Si no hay nada, lo dice'
    $ui.tabFotos.IsChecked = $true; Wait-Ui 300; Invoke-Clic $ui.btnAutosLimpiar; Wait-Ui 300
    Wait-Ui 2500; Test-Que (@($ui.icAutos.ItemsSource).Count -gt 20) 'Vuelve a la galería completa'
    Show-Pagina 'navAjustes'
    Test-Que ($ui.txtAutorrevision.Text -like '*está todo bien*' -and $ui.bxAuto.Visibility -eq 'Collapsed') "$($ui.txtAutorrevision.Text)"
    Save-Captura '11-ajustes'
    Test-Que ($ui.bxLicencias.Visibility -eq 'Collapsed' -and -not $ui.btnPagina.IsEnabled -and -not $ui.btnPrivacidad.IsEnabled -and $ui.txtCreditos.Text -like '*2026 PDC. Gratuito y hecho para ayudar*') 'Los créditos son una sola caja, y las licencias están atrás de un botón'
    $ui.cdCreditos.BringIntoView(); Save-Captura '11c-creditos'
    Invoke-Clic $ui.btnLicencias; Wait-Ui 300; Save-Captura '11d-licencias'
    $ci = [bool]@([McKayCarScan.Imagenes]::Visibles | Where-Object { $_.Aparte }).Count; $te = $ui.txtTerceros.Text
    Test-Que ($ui.bxLicencias.Visibility -eq 'Visible' -and $ui.txtLicenciasSub.Text -like "Versión $Version · * PDC · Licencia GPL-3.0" -and $ui.imgLicencias.Source -and $te -like 'OBDb, OBDex, *Wikibooks*, Saira, Lucide.') "Y se abren en una ventana: $te"
    Test-Que ($te.Contains('Carimagery') -eq $ci -and $te.Contains('Sketchfab') -ne $ci -and $te -notmatch 'ARCA|dtc-database|obd2-reader|ELM327-emulator|python-OBD') 'Solo lo que hay adentro de esta copia'
    $at = [IO.File]::ReadAllText((Get-Texto 'ATRIBUCIONES.txt')); Test-Que (-not @($te.TrimEnd('.') -split ', ' | Where-Object { $at -notlike "*$_*" }).Count) 'Y cada uno está en los créditos, con su licencia'
    Invoke-Clic $ui.btnLicenciasCerrar; Wait-Ui 100; Test-Que ($ui.bxLicencias.Visibility -eq 'Collapsed') 'Y se cierra'
    Test-Que ((Get-Texto 'LICENSE') -and (Get-Texto 'ATRIBUCIONES.txt')) 'Encuentra la licencia y los créditos completos'
    $ui.pgAjustes.ScrollToVerticalOffset(520); Save-Captura '11b-ajustes-creditos'
    Test-Que ($ui.spRegTexto.Visibility -eq 'Collapsed') 'Lo técnico está escondido'
    Invoke-Clic $ui.btnRegistroVer; Wait-Ui 200; Test-Que ($ui.spRegTexto.Visibility -eq 'Visible' -and $ui.txtRegistro.Text.Length -gt 200) 'Y se abre con un botón'
    $ui.pgAjustes.ScrollToEnd(); Save-Captura '11c-ajustes-registro'; Invoke-Clic $ui.btnRegistroVer; $ui.pgAjustes.ScrollToHome()
    Write-Host '--- Actualizar la app'
    function Wait-Actualizar { for ($i = 0; $i -lt 1200 -and $script:TareaActualizar; $i++) { Wait-Ui 100 } }
    if ($env:CARSCAN_ACTUALIZAR) {
        Invoke-Clic $ui.btnActualizar; Wait-Actualizar
        Test-Que ($ui.txtActualizar.Text -like 'Hay una versión nueva: la 99.0.0*' -and $ui.btnActualizarYa.Visibility -eq 'Visible' -and $ui.txtNovedades.Text -like '• Una novedad*') "Encuentra la versión nueva: $($ui.txtActualizar.Text)"
        Save-Captura '32-actualizar-hay'
        $script:Tarea = @{ T = [pscustomobject]@{ Paso = ''; Porcentaje = 0; Terminada = $false }; Paso = $ui.txtRevPaso; Barra = $ui.pbRev; Fin = { } }
        Invoke-Clic $ui.btnActualizarYa; Test-Que (-not $script:TareaActualizar -and $ui.txtActualizar.Text -like '*está leyendo el auto*') 'Mientras lee un auto no actualiza'
        $script:Tarea = $null
        Invoke-Clic $ui.btnActualizarYa; Wait-Ui 150; Save-Captura '32b-actualizar-bajando'; Wait-Actualizar
        Test-Que ($script:InstalarPedido -like '*Instalar.ps1*-Destino*-Abrir' -and (Test-Path (Join-Path $CarpetaActualizar 'nueva\version.txt')) -and $ui.txtActualizar.Text -like 'Instalando la 99.0.0*') "La baja y queda lista: $($ui.txtActualizar.Text)"
        Remove-Item $CarpetaActualizar -Recurse -Force
        $b0 = [McKayCarScan.Actualizador]::Base
        [McKayCarScan.Actualizador]::Base = $b0 + 'nada/'; Invoke-Clic $ui.btnActualizar; Wait-Actualizar
        Test-Que ($ui.txtActualizar.Text -like 'Todavía no hay ninguna versión publicada*' -and $ui.btnActualizarYa.Visibility -eq 'Collapsed') $ui.txtActualizar.Text
        [McKayCarScan.Actualizador]::Base = 'http://127.0.0.1:9/'; Invoke-Clic $ui.btnActualizar; Wait-Actualizar
        Test-Que ($ui.txtActualizar.Text -like '*Fijate si hay internet*') "Sin internet: $($ui.txtActualizar.Text)"; Save-Captura '32c-actualizar-sin-internet'
        [McKayCarScan.Actualizador]::Base = $b0
    } else { Write-Host '  (sin servidor de prueba)' }
    [IO.File]::WriteAllText($AvisoActualizar, "mal`t$Version`t99.0.0`tel acceso a un archivo está negado"); Show-ResultadoActualizar
    Test-Que ($ui.txtActualizar.Text -like 'No se pudo actualizar: el acceso*quedó como estaba.' -and -not (Test-Path $AvisoActualizar)) $ui.txtActualizar.Text
    [IO.File]::WriteAllText($AvisoActualizar, "bien`t0.1.0`t$Version`t"); Show-ResultadoActualizar; Test-Que ($ui.txtActualizar.Text -eq "Listo: se actualizó de la 0.1.0 a la $Version.") $ui.txtActualizar.Text
    Write-Host '--- Un cartel de ayuda abierto no frena la app'
    $script:tics = 0; $cuenta = [EventHandler] { $script:tics++ }; $Reloj.Add_Tick($cuenta); $dura = [System.Windows.Controls.ToolTipService]::GetShowDuration($ui.btnPdf)
    $ca = New-Object System.Windows.Threading.DispatcherTimer; $ca.Interval = [TimeSpan]::FromMilliseconds($dura); Start-Sleep -Milliseconds 250; $ca.Start(); $script:tics = 0; Wait-Ui 1500; $ca.Stop(); $Reloj.Remove_Tick($cuenta)
    Test-Que ($dura -le 60000 -and $script:tics -ge 3) "Con un cartel abierto el reloj sigue andando ($($script:tics) veces en 1,5 s; el cartel dura $($dura / 1000) s)"
    Write-Host '--- La barra de tareas y los avisos de error'
    $hw = (New-Object System.Windows.Interop.WindowInteropHelper $Win).Handle
    Test-Que ([McKayCarScan.BarraDeTareas]::QuienSoy() -eq 'PDC.McKayCarScan' -and $null -ne $Win.Icon) "Windows la conoce como $([McKayCarScan.BarraDeTareas]::QuienSoy())"
    if (Test-Path $ExeApp) { Test-Que ([McKayCarScan.BarraDeTareas]::Leer($hw, 2) -like '*McKay CarScan.exe"' -and [McKayCarScan.BarraDeTareas]::Leer($hw, 4) -eq 'McKay CarScan' -and [McKayCarScan.BarraDeTareas]::Leer($hw, 5) -eq 'PDC.McKayCarScan') "Si se ancla, abre $([McKayCarScan.BarraDeTareas]::Leer($hw, 2))" }
    try { throw 'Error de prueba' } catch { Show-ErrorApp $_ }
    Test-Que ($ui.bxErrorApp.Visibility -eq 'Visible' -and (Get-Content $ArchivoErrores -Raw -Encoding UTF8) -match 'Error de prueba') 'Si algo falla, avisa y lo deja anotado sin cerrarse'
    Save-Captura '29-aviso-de-error'; Invoke-Clic $ui.btnErrorCerrar; Test-Que ($ui.bxErrorApp.Visibility -eq 'Collapsed') 'El aviso se cierra'
    Remove-Item $ArchivoErrores -ErrorAction SilentlyContinue
    Write-Host '--- Avisos del modelo: campañas de la marca y mala fama'
    Connect-Virtual 'sano'; Show-Pagina 'navRevisar'; $ui.pgRevisar.ScrollToHome(); Wait-Ui 200
    $a1 = @($ui.icCampanas.ItemsSource)
    Test-Que ($ui.cdAvisos.Visibility -eq 'Visible' -and $a1.Count -eq 1 -and $a1[0].Id -eq 'vw-takata-gol' -and -not $a1[0].Condicion -and $ui.spFamaAuto.Visibility -eq 'Collapsed') "El chasis del Gol está en una campaña: $($a1[0].Titulo). $($a1[0].Porque)"
    Test-Que ($script:Revision.Resultado -eq 'ok' -and -not @($script:Revision.Hallazgos | Where-Object { $_.Titulo -like '*Takata*' }).Count) 'El aviso no cambia el semáforo'
    Test-Que ((Get-Content $Ses.UltimoInforme -Raw -Encoding UTF8) -match 'no sali.{1,8} de la lectura') 'El aviso queda en el informe, y dice que no salió de la lectura'
    Save-Captura '31-avisos-gol'; $ui.cdAvisos.BringIntoView(); Save-Captura '31b-avisos-gol-cartel'
    $rv = $script:Revision; $rv.Vin = '9BFZH55L3K8211900'; $rv.Marca = 'Ford (Brasil)'; $rv.AnioModelo = '2019'
    $m = @([McKayCarScan.Modelos]::MotoresDe('Ford', 'Ka') | Where-Object { $_.Nombre -like '*Dragon*' })[0]; Save-Modelo 'Ford' 'Ka' $m; Wait-Tarea 40; Wait-Ui 300
    Test-Que (@($ui.icCampanas.ItemsSource).Count -eq 2 -and @($ui.icFamaAuto.ItemsSource).Count -eq 1 -and -not @($ui.icFamaAuto.ItemsSource)[0].Condicion) "Un Ka 2019 de 3 cilindros: $(@(@($ui.icCampanas.ItemsSource) + @($ui.icFamaAuto.ItemsSource) | ForEach-Object Titulo) -join ', ')"
    $ui.cdAvisos.BringIntoView(); Save-Captura '31c-avisos-ka'
    $bt = $null; $cola = New-Object System.Collections.Queue; $cola.Enqueue($ui.icFamaAuto); while ($cola.Count -and -not $bt) { $z = $cola.Dequeue(); if ($z -is [System.Windows.Controls.Button] -and $z.Tag -eq 'fama|correa-ka|Ford|Ka') { $bt = $z }; for ($i = 0; $i -lt [System.Windows.Media.VisualTreeHelper]::GetChildrenCount($z); $i++) { $cola.Enqueue([System.Windows.Media.VisualTreeHelper]::GetChild($z, $i)) } }
    Invoke-Clic $bt; Wait-Ui 200
    Test-Que ($ui.navFama.IsChecked -and $ui.svFama.Visibility -eq 'Visible' -and $ui.txtFamaTitulo.Text -eq 'Ford Ka' -and $ui.txtFamaVolver.Text -eq 'Volver al auto') 'Desde el aviso se abre qué mirar'
    Invoke-Clic $ui.btnFamaVolver; Wait-Ui 100; Test-Que ($ui.navRevisar.IsChecked -and $ui.txtFamaVolver.Text -eq 'Volver a todos') 'Y el botón vuelve al auto'
    $m = @([McKayCarScan.Modelos]::MotoresDe('Ford', 'Ka') | Where-Object { $_.Nombre -like '*Sigma*' })[0]; Save-Modelo 'Ford' 'Ka' $m; Wait-Tarea 40; Wait-Ui 200
    Test-Que ($ui.spFamaAuto.Visibility -eq 'Collapsed') 'Con el motor de 4 cilindros no avisa la correa'
    $rv.Vin = ''; $rv.Marca = ''; $rv.AnioModelo = '2019'; $rv.Combustible = 'Diésel'; $rv.Patente = 'AD123EF'; Save-Modelo 'Ford' 'Ranger' $null; Wait-Tarea 40; Wait-Ui 300
    $v = @($ui.icCampanas.ItemsSource); $f = @($ui.icFamaAuto.ItemsSource)
    Test-Que ($v.Count -eq 2 -and $script:AvisosCampana.Count -ge 2 -and $f.Count -eq 2 -and @($f | Where-Object { $_.Condicion -like 'El problema es de: *' }).Count -eq 2 -and $v[0].Porque -like '*no dijo su chasis*') "Una Ranger sin chasis y sin saber el motor: $(@($v + $f | ForEach-Object { "$($_.Titulo) ($($_.Condicion))" }) -join ', ')"
    $ui.cdAvisos.BringIntoView(); Save-Captura '31d-avisos-ranger'
    $rv.AnioModelo = ''; Save-Modelo 'Chevrolet' 'Tracker' $null; Wait-Tarea 40; Wait-Ui 300; $n = @($ui.icCampanas.ItemsSource).Count
    if ($ui.btnCampanasMas.Visibility -eq 'Visible') { Invoke-Clic $ui.btnCampanasMas; Wait-Ui 100 }
    Test-Que ($n -eq 2 -and @($ui.icCampanas.ItemsSource).Count -eq $script:AvisosCampana.Count) "Con varias muestra dos y el resto con un botón ($n de $($script:AvisosCampana.Count))"
    $pdf = Join-Path $Capturas 'informe-con-avisos.pdf'; [void](Save-Pdf $Ses.UltimoInforme $pdf)
    $hojas = [regex]::Matches([Text.Encoding]::GetEncoding(28591).GetString([IO.File]::ReadAllBytes($pdf)), '/Type\s*/Page[^s]').Count
    Test-Que ($hojas -eq 2) "El informe con los avisos sigue entrando en dos hojas ($hojas)"
    Save-Modelo 'Renault' 'Clio' $null; Wait-Tarea 40; Wait-Ui 200; Test-Que ($ui.cdAvisos.Visibility -eq 'Visible' -and -not $ui.icCampanas.ItemsSource -and $ui.txtAvisos.Text -eq 'Llamados de la marca' -and $ui.txtCampanasSub.Text -like '*no los tiene todos*' -and $ui.btnConsulta.Content -eq 'Consultar este auto en Renault') "Un auto sin avisos cargados lo dice y ofrece la página de la marca: $($ui.txtCampanasSub.Text)"
    Invoke-Clic $ui.btnConsulta; Wait-Ui 100; Test-Que ($script:ConsultaAbrio -eq 'https://www.renault.com.ar/recall.html' -and $ui.txtConsulta.Text -like '*está en la cédula*') "Sin el chasis, dice dónde está: $($ui.txtConsulta.Text)"
    $ui.cdAvisos.BringIntoView(); Save-Captura '31e-consultar'
    Save-Modelo 'Suzuki' 'Swift' $null; Wait-Tarea 40; Wait-Ui 200; Test-Que ($ui.cdAvisos.Visibility -eq 'Collapsed') 'Si no hay avisos ni página de esa marca, no muestra el cartel'
    $rv.Vin = '9BD196271G2300123'; $rv.AnioModelo = '2016'; Save-Modelo 'Fiat' 'Palio' $null; Wait-Tarea 40; Wait-Ui 200; Invoke-Clic $ui.btnConsulta; Wait-Ui 100
    Test-Que ($script:ConsultaAbrio -like 'https://www.fiat.com.ar/*' -and $script:ConsultaAbrio -notlike '*9BD*' -and $ui.txtConsulta.Text -like '*ya está copiado*' -and [System.Windows.Clipboard]::GetText() -eq '9BD196271G2300123' -and $ui.icCampanas.ItemsSource[0].VerBoton2 -eq 'Collapsed') "Con el chasis, lo copia y abre la página: $($ui.txtConsulta.Text)"
    $rv.Vin = ''; Save-Modelo 'Citroën' 'C3' $null; Wait-Tarea 40; Wait-Ui 200; Test-Que ($ui.btnConsulta.Tag -eq 'consulta|https://www.citroen.com.ar/citroen-argentina/postventa/recall.html' -and -not @($ui.icCampanas.ItemsSource | Where-Object { $_.Ir2 }).Count) 'La página de Citroën sirve para cualquier llamado: un solo botón, abajo'
    & { $Prueba = $false; $m = $rv.Auto; $rv.Auto = $null; $bien = $true; try { try { Show-Avisos $rv; $bien = $false } catch { }; $rv.Auto = $m; function Show-Avisos { throw 'roto' }; Show-Visual $rv } catch { $bien = $false }; Test-Que ($bien -and $ui.cdAvisos.Visibility -eq 'Collapsed' -and $ui.bxErrorApp.Visibility -eq 'Visible') 'Si fallan los avisos, el informe sale igual' }; Invoke-Clic $ui.btnErrorCerrar
    Write-Host '--- Llamados que salieron después de revisar un auto'
    $ll = New-Object 'System.Collections.Generic.List[McKayCarScan.AutoHistorial]'
    foreach ($d in @('llamado-a.html', '2026-12-20', '8AP359AFDSU425000', 'Fiat Cronos 2025', '2025'), @('llamado-b.html', '2026-12-12', '', 'Honda City 2012', '2012')) { $a = New-Object McKayCarScan.AutoHistorial; $a.Veces.Add((New-Object McKayCarScan.EntradaHistorial -Property @{ Archivo = (Join-Path ([McKayCarScan.Historial]::Carpeta) $d[0]); Fecha = [datetime]$d[1]; Vin = $d[2]; Modelo = $d[3]; Anio = $d[4]; Patente = ''; Marca = ''; Resultado = 'ok'; ResultadoTexto = '' })); $ll.Add($a) }
    Invoke-Clic $ui.btnDesconectar; Show-Pagina 'navInicio'; Wait-Ui 200; Test-Que ($ui.icLlamados.Visibility -eq 'Collapsed') 'Si no salió nada para los autos guardados, Inicio no dice nada'
    & { $Prueba = $false; $bien = $true; try { Update-Llamados @('roto') } catch { $bien = $false }; Test-Que ($bien -and $ui.icLlamados.Visibility -eq 'Collapsed') 'Con el historial roto, Inicio abre igual' }
    $cop = Join-Path $Datos 'ultima-copia.txt'; Remove-Item $cop, $ArchivoCopiaNo -ErrorAction SilentlyContinue; Update-CopiaFalta $ll; $x = $ui.txtCopiaFalta.Text; $a = $ui.cdCopiaFalta.Visibility; $ui.cdCopiaFalta.BringIntoView(); Save-Captura '31g-copia-falta'
    [IO.File]::WriteAllText($cop, '15/12/2026 10:00, en C:\copia.zip'); Update-CopiaFalta $ll; $y = $ui.txtCopiaFalta.Text; Invoke-Clic $ui.btnCopiaNo; $z = $ui.cdCopiaFalta.Visibility; Update-CopiaFalta $ll; $z2 = $ui.cdCopiaFalta.Visibility; Remove-Item $ArchivoCopiaNo; Update-CopiaFalta $ll; $z3 = $ui.cdCopiaFalta.Visibility
    [IO.File]::WriteAllText($cop, '21/12/2026 10:00, en C:\copia.zip'); Update-CopiaFalta $ll; $z4 = $ui.cdCopiaFalta.Visibility; [IO.File]::WriteAllText($cop, 'roto'); Update-CopiaFalta $ll; $z5 = $ui.cdCopiaFalta.Visibility; Remove-Item $cop
    Test-Que ($x -like 'Todavía no hiciste ninguna copia*2 autos*' -and $a -eq 'Visible' -and $y -eq 'Hay un auto sin copia de seguridad' -and $z -eq 'Collapsed' -and $z2 -eq 'Collapsed' -and $z3 -eq 'Visible' -and $z4 -eq 'Collapsed' -and $z5 -eq 'Visible') "Avisa si hay autos sin copia, «Ahora no» lo calla y con la copia hecha no molesta: $x · $y"
    Update-CopiaFalta $null; Test-Que ($ui.cdCopiaFalta.Visibility -eq 'Collapsed') 'Sin autos guardados no pide ninguna copia'
    Update-Llamados $ll; Wait-Ui 300; $x = @($ui.icLlamados.ItemsSource); Test-Que ($x.Count -eq 2 -and $ui.icLlamados.IsVisible -and $x[0].Titulo -like '*Fiat Cronos que revisaste el 20/12/2026' -and $x[0].Texto -like '*Puede tocarle o no*') "Avisa en Inicio: $($x[0].Titulo). $($x[0].Texto)"
    $ui.icLlamados.BringIntoView(); Wait-Ui 100; Save-Captura '31f-llamado-nuevo'
    Invoke-Llamado 'listo' 'llamado-a.html'; Update-Llamados $ll; Wait-Ui 100; Test-Que (@($ui.icLlamados.ItemsSource).Count -eq 1) 'Con «Listo» no lo muestra más'
    Remove-Item (Join-Path ([McKayCarScan.Historial]::Carpeta) 'llamados-vistos.tsv') -ErrorAction SilentlyContinue; Update-Ultimos
    Write-Host '--- Ventana ancha'
    # La pantalla de las pruebas es angosta: se achica todo a 2/3 y así el contenido se acomoda como en una pantalla de 1.560
    function Save-CapturaAncha([string]$Nombre) {
        $el = $Win.Content; $e = 1 / $esc; $W = [int]($el.ActualWidth); $H = [int]($el.ActualHeight)
        $rtb = New-Object System.Windows.Media.Imaging.RenderTargetBitmap($W, $H, (96 * $e), (96 * $e), [System.Windows.Media.PixelFormats]::Pbgra32); $rtb.Render($Win)
        $enc = New-Object System.Windows.Media.Imaging.PngBitmapEncoder; $enc.Frames.Add([System.Windows.Media.Imaging.BitmapFrame]::Create($rtb))
        $fs = [IO.File]::Create((Join-Path $Capturas "$Nombre.png")); $enc.Save($fs); $fs.Close(); Write-Host "  (captura $Nombre)"
    }
    $esc = 0.667; $Win.Content.LayoutTransform = New-Object System.Windows.Media.ScaleTransform $esc, $esc; $Win.UpdateLayout()
    Connect-Virtual 'fallas'; Show-Pagina 'navRevisar'; Wait-Ui 500
    $ui.pgRevisar.ScrollToVerticalOffset(0); $Win.UpdateLayout(); Save-CapturaAncha '22-ancha-arriba'
    Test-Que ($ui.ccAuto.Content.PanelAlLado -and $ui.ccAuto.ActualHeight -gt 450) "Con lugar, la pieza va al costado y el auto más grande ($([int]$ui.ccAuto.ActualWidth) x $([int]$ui.ccAuto.ActualHeight))"
    $ui.pgRevisar.ScrollToVerticalOffset(330); Wait-Ui 200; Save-CapturaAncha '22b-ancha-auto'
    Show-Pagina 'navVivo'; Invoke-Clic $ui.btnVivo; Wait-Ui 5000; Save-CapturaAncha '22f-ancha-vivo'; Invoke-Clic $ui.btnVivo
    Show-Pagina 'navRevisar'; Start-Revision; for ($i = 0; $i -lt 60 -and $script:Tarea -and $script:Tarea.T.Porcentaje -lt 85; $i++) { Wait-Ui 60 }; Save-CapturaAncha '22g-ancha-leyendo'; Wait-Tarea 60
    Show-Pagina 'navErrores'; Wait-Ui 300; Save-CapturaAncha '22m-ancha-errores'; Show-Seccion 'cdKmInforme'; Wait-Ui 300; Save-CapturaAncha '22h-ancha-km'; Show-Pagina 'navHistorial'; Wait-Ui 300; Save-CapturaAncha '22i-ancha-historial'
    Show-Pagina 'navAutos'; Wait-Ui 400; Save-CapturaAncha '22c-ancha-autos'; Show-Pagina 'navPiezas'; Wait-Ui 400; Save-CapturaAncha '22j-ancha-piezas'; Show-Pagina 'navFama'; Wait-Ui 400; Save-CapturaAncha '22k-ancha-fama'; Show-FamaGrande 'correa-208|Peugeot|208'; Wait-Ui 200; Save-CapturaAncha '22l-ancha-fama-208'; Hide-FamaGrande
    Show-Pagina 'navInicio'; Wait-Ui 300; Test-Que ($ui.txtInicioTitulo.Text -eq 'Toyota Corolla 2012') "En Inicio se ve el auto conectado: $($ui.txtInicioTitulo.Text)"; Save-CapturaAncha '22d-ancha-inicio'
    $Win.Content.LayoutTransform = [System.Windows.Media.Transform]::Identity; $Win.UpdateLayout(); Show-Pagina 'navRevisar'; Wait-Ui 500
    $Win.MinWidth = 600; $Win.Width = 820; Wait-Ui 500
    Test-Que (-not $ui.ccAuto.Content.PanelAlLado) 'Con la ventana angosta, la pieza pasa abajo del auto'
    Save-Captura '22e-angosta'; $Win.Width = 1240; Wait-Ui 300

    Write-Host '--- Lecturas para pasar'
    New-Item -ItemType Directory $script:EscritorioDe -Force | Out-Null; Remove-Item $LecturasTraidas, ([McKayCarScan.Lecturas]::Carpeta) -Recurse -Force -ErrorAction SilentlyContinue
    $una = "# McKay CarScan - registro del adaptador (formato 1)`r`n# Versión de la app: 0.15.2 · Windows`r`n# | Fecha: 2026-12-24 11:03`r`n# | Auto: Peugeot 208 2016`r`n# | Km del tablero (los anota la persona): 87.450`r`n# | Resultado: No se encontraron problemas · Lectura: Lectura perfecta`r`n# | LECTURA COMPLETA: Se leyó todo lo que el auto contestó · 969 de 969`r`n# === CONEXION 1 === REAL · 2026-12-24 11:03:37 · USB`r`n    0.152  >   ATZ\r`r`n"
    [IO.File]::WriteAllText((Join-Path $script:EscritorioDe 'McKay-CarScan lectura 2026-12-24 110604.txt'), $una, (New-Object Text.UTF8Encoding $true)); [IO.File]::WriteAllText((Join-Path $script:EscritorioDe 'McKay-CarScan lectura otra cosa.txt'), 'nada')
    $ui.tabHistLecturas.IsChecked = $true; Show-Pagina 'navHistorial'; Wait-Ui 200; $l = @($ui.lstLecturas.ItemsSource)
    $de = @($l | Where-Object { $_.Nombre -eq '2026-12-24 11.03 Peugeot 208 2016.txt' })
    Test-Que ($de.Count -eq 1 -and $de[0].Estado -eq 'Lectura completa' -and $de[0].Km -eq 'Tablero: 87.450 km, anotados por vos' -and $ui.txtHistAviso.Text -like 'Traje*' -and (Test-Path (Join-Path $script:EscritorioDe 'McKay-CarScan lectura 2026-12-24 110604.txt'))) "Las que estaban sueltas en el Escritorio se copian a la carpeta: $($ui.txtHistAviso.Text)"
    $cuantas = $l.Count; Show-Pagina 'navInicio'; Show-Pagina 'navHistorial'; Test-Que (@($ui.lstLecturas.ItemsSource).Count -eq $cuantas -and $ui.spLecBotones.Visibility -eq 'Visible' -and $ui.cdHist.Visibility -eq 'Collapsed') 'Y no se copian dos veces'
    $Ses.SegundosEnVivo = 2; Connect-Virtual 'usada'; $rl = (Read-Completo).Archivo
    Test-Que ((Split-Path $rl -Leaf) -like '* - AUTO VIRTUAL.txt' -and (Split-Path $rl -Parent) -eq [McKayCarScan.Lecturas]::Carpeta) "La lectura completa va a esa carpeta: $(Split-Path $rl -Leaf)"
    $ui.txtKm.Text = '98.300'; Invoke-Clic $ui.btnGuardarDatos; Test-Que ([McKayCarScan.Lecturas]::Leer($rl).Km -eq '98.300' -and [McKayCarScan.Lecturas]::Leer($rl).EsCompleta) 'Los km que se anotan después entran en la misma lectura'
    Invoke-Clic $ui.btnVerLecturas; Wait-Ui 200; $v = @($ui.lstLecturas.ItemsSource | Where-Object { $_.Nombre -eq (Split-Path $rl -Leaf) }); Test-Que ($ui.navHistorial.IsChecked -and $v.Count -eq 1 -and $v[0].Estado -eq 'Auto virtual') 'Desde ahí se ven todas'; Save-Captura '32-lecturas'
    Invoke-Clic $ui.btnLecJuntar; $n = 0; Test-Que ((Test-Path $script:Juntado) -and (Split-Path $script:Juntado -Leaf) -like 'Lecturas para pasar *.zip' -and $ui.txtHistAviso.Text -like 'Listo*Adjuntá ese archivo.') "Todas en un archivo, sin las virtuales: $($ui.txtHistAviso.Text)"; Save-Captura '32b-lecturas-juntas'
    Invoke-Lectura 'borrar' $v[0].Nombre; Test-Que ((Test-Path -LiteralPath $rl) -and @($ui.lstLecturas.ItemsSource | Where-Object { $_.VerBorrar -eq 'Visible' }).Count -eq 1) 'Antes de borrar pregunta'
    Invoke-Lectura 'si' $v[0].Nombre; Test-Que (-not (Test-Path -LiteralPath $rl) -and @($ui.lstLecturas.ItemsSource).Count -eq $cuantas) 'Y borra solo esa'
    Test-Que (-not [McKayCarScan.Lecturas]::Borrar('..\..\historial.tsv')) 'No borra nada de otra carpeta'
    $ui.tabHistAutos.IsChecked = $true; Test-Que ($ui.cdLec.Visibility -eq 'Collapsed' -and $ui.spLecBotones.Visibility -eq 'Collapsed') 'Y se vuelve a los autos revisados'

    Write-Host '--- Escuchar al auto, enseñarle, y lo que hay que saber antes de leer todo'
    Connect-Virtual 'c3'; [void](Invoke-Revision '' ''); Show-Pagina 'navOir'
    Test-Que ($ui.btnOir.Visibility -eq 'Visible' -and $ui.btnOir.Content -eq 'Escuchar' -and $ui.cdOirDatos.Visibility -eq 'Collapsed' -and $ui.cdAprender.Visibility -eq 'Collapsed') "Antes de escuchar: $($ui.txtOirSub.Text)"
    Invoke-Clic $ui.btnOir; Test-Que ($ui.btnOirCortar.Visibility -eq 'Visible' -and $ui.btnOir.Visibility -eq 'Collapsed') 'Mientras escucha se puede cortar'; Wait-Tarea 90; Wait-Ui 200
    $o = @($ui.icOir.ItemsSource)
    Test-Que ($Ses.Escucha.Estado -eq 'ok' -and $o.Count -ge 20 -and @($o | Where-Object { $_.Pie -like '*a?probar*' }).Count -ge 3 -and $ui.txtOirChasis.Text -like '*es el mismo*' -and $ui.cdAprender.Visibility -eq 'Visible') "Lo que se oyó: $($ui.txtOirSub.Text) $($o.Count) datos · $($o[0].Nombre) $($o[0].Valor)"
    Test-Que (@($o | Where-Object { -not $_.Nombre -or -not $_.Valor -or -not $_.Ficha }).Count -eq 0) 'Cada dato dice qué es, cuánto vale y de dónde sale'
    $ui.pgOir.ScrollToHome(); Wait-Garage; Save-Captura '33-escuchar'; $ui.cdOirDatos.BringIntoView(); Save-Captura '33b-lo-que-dijo'
    foreach ($i in $ui.cbAprender.Items) { if ($i.Tag -eq 'freno') { $ui.cbAprender.SelectedItem = $i } }
    foreach ($n in 'Ya lo hice', 'Listo', 'Probar otra vez') { Invoke-Clic $ui.btnAprender; Wait-Tarea 40; Test-Que ($ui.btnAprender.Content -eq $n) "Enseñarle el freno: $($ui.btnAprender.Content) · $($ui.txtAprenderHacer.Text)" }
    Test-Que ($Ses.Aprende.Completo -and $Ses.Aprende.Acerto -and $Ses.Aprendido.Count -eq 1 -and $ui.spAprendio.Visibility -eq 'Visible') "Aprendió: $($ui.txtAprendioTitulo.Text) $($ui.txtAprendioDetalle.Text) · $($ui.txtAprendioCambios.Text -replace "`n", ' · ')"
    $ui.cdAprender.BringIntoView(); Save-Captura '33c-aprendio'
    Connect-Virtual 'cruze'; Test-Que (@($script:Revision.Kms | Where-Object { $_.Lugar -eq 'red' }).Count -eq 1 -and $script:Revision.Km.Titulo -like 'El auto manda sus km*') "Si los km pasan solos por la red, los toma de ahí al revisar: $($script:Revision.Km.Titulo)"
    # Los idiomas nuevos se reconocen: el cartel, la rueda que dice General Motors y de dónde sale
    Show-Seccion 'cdCompuInforme'; $x = @($ui.icCompuInf.ItemsSource); $fr = @($x | Where-Object { $_.Nombre -like 'Frenos*' })[0]; Test-Que (@($x | Where-Object { $_.VerMarca -eq 'Visible' -and $_.Marca -eq 'Idioma nuevo: Chevrolet' }).Count -ge 4 -and $fr.Nota -like '*C0035 · Sensor de velocidad de la rueda delantera izquierda*') "Chevrolet en su idioma: $($fr.Marca), $($fr.Nota -replace "`n", ' / ')"; Save-Captura '25f-idioma-nuevo'
    Test-Que (@($x | Where-Object { $_.Nombre -eq 'Motor' })[0].VerMarca -eq 'Collapsed') 'El que contesta como siempre no lleva cartel'
    # Un minuto del motor
    [McKayCarScan.Obd]::SegundosMinuto = 3; Start-SumarMotor; Wait-Tarea 40; $rv = $script:Revision; Show-Seccion 'cdMotorInforme'; Test-Que ($rv.EnMarcha -and $ui.spMinuto.IsVisible -and $ui.btnMinuto.IsVisible -and -not $rv.Minuto) "Con el motor en marcha se puede grabar un minuto ($($ui.txtSumarMal.Text))"
    Start-Minuto; Wait-Tarea 40; Test-Que ($script:Revision.Minuto -and $ui.grMinuto.Children.Count -eq $script:Revision.Minuto.Series.Count -and $ui.grMinuto.Children.Count -ge 3) "Un minuto del motor: $($script:Revision.Minuto.Resumen) $($ui.txtMinutoMal.Text)"; $ui.spMinuto.BringIntoView(); Wait-Ui 200; Save-Captura '25g-minuto'
    # Vuelve a verse sin el auto
    $g = $script:Revision.Minuto.Resumen; $t = $Ses.Registrador.Texto(0); Test-Que ($t -like '*# MINUTO: *' -and $Ses.Registrador.Resumen -like '*IDIOMA NUEVO: gmlan*' -and $Ses.Registrador.Resumen -like '*Un minuto del motor*' -and [McKayCarScan.MinutoMotor]::De([regex]::Match($t, '# MINUTO: (.+)').Groups[1].Value).Resumen -eq $g) 'El minuto y el idioma quedan en la lectura guardada'
    [McKayCarScan.Obd]::SegundosMinuto = 60
    # El arranque: si lo arrancan se graba solo, y si no, no pide nada
    $dur = [McKayCarScan.Obd]::SegundosArranque; Connect-Virtual 'sano'; $a = $Ses.Obd.Elm.Canal.Dentro.Auto; $a.Obedece = $false; $a.DemoraMs = 1; $a.Quieto = $true; $a.Voltaje = '12.4V'; $a.VoltReposo = 12.4; $m = $a.Ecus[0]; $m.Pids[12] = [byte[]](0, 0); $m.Pids[13] = [byte[]](0); [void]$m.Pids.Remove(31)
    $antes = $Ses.VigiaEstado; [McKayCarScan.Sesion]::VigilarVirtuales = $true; [McKayCarScan.Obd]::SegundosArranque = 8; Show-Pagina 'navRevisar'; Invoke-Clic $ui.btnRevisar; Wait-Tarea 60; Wait-Puente { $Ses.VigiaEstado -eq 'mira' } 10
    Test-Que ($antes -eq '' -and $Ses.VigiaEstado -eq 'mira' -and -not $script:Tarea -and -not $ui.spArranque.IsVisible) "Mira si lo arrancan, sin trabar nada ($($Ses.VigiaEstado))"
    $ui.txtKm.Text = '87'; [void]$ui.txtKm.Focus(); $a.EmpezarArranque(); $m.Pids[12] = [byte[]](13, 72); $a.Voltaje = '14.1V'; Wait-Puente { $Ses.VigiaEstado -eq 'graba' } 20
    Test-Que ($ui.txtTira.Text -like 'Arrancó: se está grabando solo*' -and $ui.txtKm.Text -eq '87' -and -not $script:Tarea) "Se da cuenta sola y lo dice: $($ui.txtTira.Text)"; Save-Captura '25h-arranco'; $ui.txtKm.Text = ''
    Wait-Puente { $script:Revision.Arrancada -and -not $script:Tarea } 40; Show-Seccion 'cdMotorInforme'; $w = $script:Revision.Arrancada
    Test-Que ($w -and $w.Fin -eq '' -and $script:Revision.EnMarcha -and $script:Revision.Bateria -and $ui.spArranque.IsVisible -and $ui.grArranque.Children.Count -eq $w.Motor.Series.Count -and $ui.txtArranque.Text -like 'Se grabó solo*') "Así arrancó: $($w.Resumen) · $($ui.txtRevPaso.Text)"; $ui.spArranque.BringIntoView(); Wait-Ui 200; Save-Captura '25i-asi-arranco'
    Test-Que ($Ses.Registrador.Resumen -like '*Al arrancar, los primeros*' -and [IO.File]::ReadAllText($Ses.UltimoInforme) -like '*Cómo arrancó, los primeros*' -and $ui.txtTira.Text -notlike '*grabá un minuto*') 'Queda en el informe y en la lectura'
    [McKayCarScan.Sesion]::VigilarVirtuales = $false; [McKayCarScan.Obd]::SegundosArranque = $dur
    # El enchufe, en Ajustes: cerrado hasta que lo piden, y con los 16 contactos nombrados una vez
    Show-Pagina 'navAjustes'; Test-Que ($ui.spEnchufe.Visibility -eq 'Collapsed') 'El enchufe no aparece si no lo piden'; Invoke-Clic $ui.btnEnchufe; $ui.cdEnchufe.BringIntoView(); Wait-Ui 300
    $nums = @([regex]::Matches((@($ui.icEnchufe.ItemsSource | ForEach-Object Cuales) -join ' '), '\d+') | ForEach-Object { [int]$_.Value } | Sort-Object); Test-Que ($ui.spEnchufe.IsVisible -and ($nums -join ',') -eq ((1..16) -join ',')) "Están los 16 contactos ($($nums -join ','))"; Save-Captura '11d-enchufe'; Invoke-Clic $ui.btnEnchufe; $ui.pgAjustes.ScrollToHome(); Show-Pagina 'navRevisar'
    # Otro idioma: se ofrece, se explica, y con «Ahora no» no insiste
    [McKayCarScan.Obd]::OfrecerEnVirtual = $true; Connect-Virtual 'sano'; $av = $Ses.Obd.Elm.Canal.Dentro.Auto; $av.Modulos.RemoveAll([Predicate[McKayCarScan.ModuloVirtual]] { param($m) $m.Pide -in '713', '714', '715' }) | Out-Null; $Ses.OlvidarLoDeHoy(); $null = Invoke-Revision '' ''
    Show-Seccion 'cdFallas'; Test-Que ($ui.spIdioma.IsVisible -and $ui.txtIdiomaQue.Text -like '*Los Volkswagen de algunos años*' -and $ui.txtIdiomaQue.Text -like '*no borra ni cambia nada*') "Ofrece otro idioma y lo explica: $($ui.txtIdiomaQue.Text)"; $ui.spIdioma.BringIntoView(); Wait-Ui 200; Save-Captura '25h-otro-idioma'
    Invoke-Clic $ui.btnIdioma; Wait-Tarea 40; Test-Que (-not $ui.spIdioma.IsVisible -and $script:Revision.IdiomaNota -like 'Se probó otro idioma*') "Lo prueba una sola vez: $($script:Revision.IdiomaNota) $($ui.txtIdiomaMal.Text)"
    $null = Invoke-Revision '' ''; Show-Seccion 'cdFallas'; $o1 = $ui.spIdioma.IsVisible; Invoke-Clic $ui.btnIdiomaNo; Test-Que ($o1 -and -not $ui.spIdioma.IsVisible -and $ui.txtTira.Text -notlike '*otro idioma*') 'Con «Ahora no», no insiste'
    [McKayCarScan.Obd]::OfrecerEnVirtual = $false
    Write-Host '--- Las fallas en grupos, de quién son los km y los datos para copiar'
    # Una Ranger inventada: el tablero por los contactos 3 y 11, y fallas de ahora y de antes con sus km
    $a = [McKayCarScan.AutoVirtual]::Crear('fiesta'); $a.DemoraMs = 0; $a.Stn = $true; $a.Ecus[0].Vin = $vr = '8AFAR21L0DJ123456'; $a.Modulos.Clear(); $a.SegundaVa = 125; [void]$a.Manda('ms125', '433', 100, 1, 2, 3, 4)
    function Add-Falla($m, [string]$e, [int]$km) { [void]$m.Errores.Add($e); $g = $e.Split('-'); $k = [McKayCarScan.AutoVirtual]::DtcBytes($g[0]); $m.Datos["1904$('{0:X2}{1:X2}' -f [int]$k[0], [int]$k[1])$($g[1])FF"] = [byte[]](1, 2, 0xDD, 0, 0, 0, 0, 0, 0xDD, 1, ($km -shr 16), (($km -shr 8) -band 255), ($km -band 255)) }
    $m = $a.Modulo('7E0', '7E8', $vr).Km('22DD01', 3, 150000); Add-Falla $m 'P0675-00-08' 149900; Add-Falla $m 'P0192-00-08' 0
    $m = $a.Modulo('726', '72E', $vr).Km('22DD01', 3, 150000); Add-Falla $m 'C111A-15-0C' 120000; Add-Falla $m 'B1D00-15-0C' 110000; Add-Falla $m 'B1287-15-08' 149800
    $m = $a.Modulo('720', '728', $vr).Km('22DD01', 3, 150000); $m.Segunda = $true; Add-Falla $m 'U0257-00-08' 100007
    Connect-Virtual 'sano'; $o = New-Object McKayCarScan.Obd((New-Object McKayCarScan.CanalVirtual $a)); $o.Conectar($null); $Ses.Obd = $o; Start-Revision; Wait-Tarea 90; Show-Pagina 'navRevisar'; Wait-Ui 500
    $n = @{}; foreach ($g in 1..4) { $n[$g] = (@($ui[$(if ($g -eq 1) { 'icFallas' } else { "icFallas$g" })].ItemsSource | ForEach-Object { $_.Filas } | ForEach-Object { $_.Codigo }) | Sort-Object) -join ' ' }
    Test-Que ($n[1] -eq 'C111A P0192 P0675' -and $n[2] -eq 'B1D00' -and $n[3] -eq 'B1287 U0257' -and -not $n[4] -and $ui.spFallas4.Visibility -eq 'Collapsed' -and $ui.txtFallas1.Text -eq 'Para mirar antes de comprar') "Cada falla en su grupo: $($n[1]) / $($n[2]) / $($n[3]) / $($n[4])"
    Test-Que ($ui.icFallas3.Visibility -eq 'Collapsed' -and $ui.btnFallasAntes.Content -eq 'Ver las 2') "Las guardadas de antes entran cerradas: $($ui.btnFallasAntes.Content)"; Invoke-Clic $ui.btnFallasAntes; Test-Que ($ui.icFallas3.Visibility -eq 'Visible' -and $ui.btnFallasAntes.Content -eq 'Ocultarlas') 'Y se pueden abrir'
    Test-Que ($ui.txtNavFallas.Text -eq '3' -and @($ui.icCuadros.ItemsSource)[1].Valor -eq '3 para mirar' -and $ui.txtResTitulo.Text -eq '3 fallas para mirar') "El título, el cuadro y el menú cuentan lo mismo: $($ui.txtNavFallas.Text), $(@($ui.icCuadros.ItemsSource)[1].Valor), $($ui.txtResTitulo.Text)"
    $x = @($ui.icFallas.ItemsSource | Where-Object { $_.VerParte -eq 'Visible' } | ForEach-Object { $_.TituloParte }) -join ' / '; Test-Que ($x -eq 'Motor: 2 fallas / Carrocería: 1 falla') "En cada grupo van separadas por parte, primero el motor: $x"
    $f = @($ui.icFallas.ItemsSource | ForEach-Object { $_.Filas }); Test-Que (($f | Where-Object Codigo -eq 'P0675').Sub -like 'Motor · quedó guardado a los 149.900 km*' -and ($f | Where-Object Codigo -eq 'P0192').Sub -like '*el auto no guardó con cuántos km') "Cada una dice a qué km, y si no lo guardó, también: $(($f | Where-Object Codigo -eq 'P0675').Sub) / $(($f | Where-Object Codigo -eq 'P0192').Sub)"
    $x = @($ui.icCuadros.ItemsSource)[0].Detalle; $ui.txtKm.Text = '150000'; $ui.txtArreglo.Text = 'motor hecho'; $ui.txtArregloKm.Text = '149.000'; $ui.txtMotorNumero.Text = 'abc123'; Invoke-Clic $ui.btnGuardarDatos; Wait-Ui 200; $f = @($ui.icFallas.ItemsSource | ForEach-Object { $_.Filas })
    Test-Que ($x -like 'Leídos del auto*' -and @($ui.icCuadros.ItemsSource)[0].Detalle -eq 'Anotados por vos, y el auto dice lo mismo') "De quién son los km, antes y después de anotarlos: $x / $(@($ui.icCuadros.ItemsSource)[0].Detalle)"
    Test-Que (($f | Where-Object Codigo -eq 'P0675').Sub -like '*después del arreglo' -and ($f | Where-Object Codigo -eq 'C111A').Sub -like '*antes del arreglo' -and $ui.txtFallas.Text -like '*motor hecho, a los 149.000 km.') "Con el arreglo anotado, dice cuál es de antes y cuál de después: $(($f | Where-Object Codigo -eq 'C111A').Sub)"
    $d = @{}; foreach ($q in $ui.icFicha.ItemsSource) { $d[$q.Nombre] = $q }; Test-Que ($d['Número de chasis'].Copiar -eq "copiar|$vr" -and $d['Número de motor'].Valor -eq 'ABC123' -and $d['Número de motor'].De -like 'Lo anotaste vos*' -and $d['Patente'].VerCopiar -eq 'Collapsed' -and $ui.cdFicha.IsVisible) 'Los datos del auto están a la vista, dicen de dónde salen y lo que no se sabe no lleva «Copiar»'
    Test-Que ($ui.btnCopiarFicha.Tag -like "copiar|*Número de chasis: $vr*Número de motor: ABC123*" -and $ui.btnCopiarFicha.Tag -notlike '*Patente*') '«Copiar todo» lleva solo lo que se sabe'; Invoke-Clic $ui.btnCopiarFicha; $x = [string]$ui.btnCopiarFicha.Content; Wait-Ui 2200; Test-Que ($x -in 'Copiado', 'No se pudo' -and $ui.btnCopiarFicha.Content -eq 'Copiar todo') "El botón avisa y vuelve: $x"
    Show-Seccion 'cdFallas'; Save-Captura '38a-grupos'; Show-Seccion 'cdFicha'; Save-Captura '38b-datos-para-copiar'
    Show-Pagina 'navErrores'; Wait-Ui 300; $x = (@($ui.lstCodigos.ItemsSource) | ForEach-Object { $_.Codigo }) -join ' '; $t = @($ui.gaFondo.Rotulos.Textos) -join ' / '; Test-Que ($x -match 'P0675' -and $x -notmatch 'B1287|U0257' -and $ui.btnErrAntes.Content -eq 'Ver las 2 guardadas de antes' -and $t -notmatch 'U0257' -and $ui.txtErrSub.Text -like '3 fallas para mirar antes de comprar. Además hay una falla para arreglar con menos apuro y 2 guardadas de antes.*') "La lista de «Fallas» igual, con las de antes cerradas: $x · $t · $($ui.txtErrSub.Text)"; Save-Captura '38c-fallas'
    Invoke-Clic $ui.btnErrAntes; Wait-Ui 200; Test-Que (@($ui.lstCodigos.ItemsSource).Count -eq 6 -and @($ui.lstCodigos.ItemsSource | Where-Object { $_.VerGrupo -eq 'Visible' }).Count -eq 3 -and @($ui.lstCodigos.ItemsSource | Where-Object { $_.VerParte -eq 'Visible' }).Count -eq 5) 'Al abrirlas están todas, con un título por grupo y por parte'; Invoke-Clic $ui.btnErrAntes; Wait-Ui 100; Test-Que (@($ui.lstCodigos.ItemsSource).Count -eq 4) 'Y se vuelven a cerrar'
    Show-CodigoDeLaRevision 'U0257'; Test-Que ($ui.lstCodigos.SelectedItem.Codigo -eq 'U0257') 'Tocar una de las guardadas de antes también abre su explicación'
    Find-Codigo 'P0420'; Test-Que ($ui.btnErrAntes.Visibility -eq 'Collapsed' -and $ui.lstCodigos.SelectedItem.VerGrupo -eq 'Collapsed') 'En una búsqueda no hay grupos'; Invoke-Clic $ui.btnErrDelAuto
    # En una copia o una lectura para compartir el chasis va tapado: no se copia
    $v0 = $script:Revision.Vin; $script:Revision.Vin = $v0.Substring(0, 10) + '0000000'; Update-Ficha $script:Revision; $q = @($ui.icFicha.ItemsSource | Where-Object { $_.Nombre -eq 'Número de chasis' })[0]; Test-Que ($q.VerCopiar -eq 'Collapsed' -and $q.Valor -notlike '*0000000' -and $ui.btnCopiarFicha.Tag -notlike '*chasis*') "Un chasis tapado no se puede copiar: $($q.Valor)"; $script:Revision.Vin = $v0
    # Los datos en vivo quedan resumidos en el informe
    Show-Pagina 'navVivo'; Invoke-Clic $ui.btnVivo; for ($i = 0; $i -lt 60 -and -not ($script:TareaVivo -and $Ses.Historia.Count -and @($Ses.Historia.Values | Where-Object { $_.Count -ge 4 }).Count); $i++) { Wait-Ui 200 }; Invoke-Clic $ui.btnVivo; Wait-Ui 300
    $g = @([McKayCarScan.Reporte]::Historia($script:Revision) | Where-Object { $_.Id -eq 'vivo' })[0]; Test-Que ($script:Revision.EnVivo -and $g -and $g.Filas.Count -ge 1) "Los datos en vivo quedan en el informe: $(if ($g) { "$($g.Pie) $($g.Filas[0].Nombre): $($g.Filas[0].Valor). $($g.Filas[0].Nota)" })"
    # El auto siguiente no se lleva nada de este
    Connect-Virtual 'sano'; Test-Que (-not $ui.txtArreglo.Text -and -not $ui.txtArregloKm.Text -and -not $ui.txtMotorNumero.Text -and -not $script:Revision.Arreglo -and -not $script:Revision.EnVivo -and $ui.txtFallas.Text -notlike '*arreglo*' -and $ui.spFallas1.Visibility -eq 'Collapsed' -and $ui.btnErrAntes.Visibility -eq 'Collapsed') 'El auto siguiente no hereda el arreglo, el número de motor ni los datos en vivo'

    Write-Host '--- Aprender con Claude'
    Remove-Item -LiteralPath $CarpetaPuente -Recurse -Force -ErrorAction SilentlyContinue
    Invoke-Clic $ui.btnDesconectar; Show-Pagina 'navPuente'; Test-Que ($ui.btnPuConectar.Visibility -eq 'Visible' -and $ui.btnPu.Visibility -eq 'Collapsed' -and $ui.cdPuListas.Visibility -eq 'Collapsed' -and $ui.cdPuVivo.Visibility -eq 'Collapsed' -and $ui.cdPuDice.Visibility -eq 'Collapsed' -and $ui.bxTira.Visibility -eq 'Collapsed' -and @($ui.icPuPasos.ItemsSource)[0].Letra -eq $Pal.INK) 'Sin conectar solo ofrece ir a conectar, y muestra los pasos con el primero marcado'
    Connect-Virtual 'fiesta'; Show-Pagina 'navPuente'; Test-Que ($ui.btnPu.Visibility -eq 'Visible' -and $ui.cdPuDice.Visibility -eq 'Collapsed' -and $ui.cdPuClaude.Visibility -eq 'Collapsed' -and @($ui.cbPuLista.ItemsSource).Count -ge 3 -and -not ((@($ui.cbPuLista.ItemsSource) | Out-String) -match 'que no conocemos') -and $ui.txtPuLista.Text) "Conectado se puede empezar, y hay $(@($ui.cbPuLista.ItemsSource).Count) listas para este auto"
    Test-Que ($ui.spPuKm.Visibility -eq 'Visible' -and @($ui.icPuPasos.ItemsSource)[1].VerHecho -eq 'Visible' -and @($ui.icPuPasos.ItemsSource)[2].Letra -eq $Pal.INK) 'Ya está revisado: el paso que sigue es anotar los km, ahí mismo'
    $ui.txtPuKm.Text = 'no sé'; Invoke-Clic $ui.btnPuKm; $x = $ui.spPuKm.Visibility; $ui.txtPuKm.Text = '45.400'; Invoke-Clic $ui.btnPuKm; Wait-Ui 100
    Test-Que ($x -eq 'Visible' -and $ui.spPuKm.Visibility -eq 'Collapsed' -and $script:Revision.KmTablero -eq '45.400' -and $ui.txtKm.Text -eq '45.400' -and @($ui.icPuPasos.ItemsSource)[2].Nombre -eq 'Km del tablero: 45.400, anotados por vos' -and @($ui.icPuPasos2.ItemsSource)[0].Letra -eq $Pal.INK) "Los km se anotan ahí: $(@($ui.icPuPasos.ItemsSource)[2].Nombre)"
    Save-Captura '35-aprender-con-claude'
    Invoke-Clic $ui.btnPu; Wait-Puente { $Ses.Puente.Prendido }
    Test-Que ($script:PuAbierta -and $ui.btnPuCortar.Visibility -eq 'Visible' -and $ui.cdPuClaude.Visibility -eq 'Visible' -and $ui.elNavPuente.Visibility -eq 'Visible' -and -not $ui.btnRevisar.IsEnabled -and (Test-Path (Join-Path $CarpetaPuente 'LEEME.txt')) -and (Test-Path (Join-Path $CarpetaPuente 'estado.txt'))) 'Al empezar abre la carpeta, con las instrucciones y el estado, y mientras tanto no se puede revisar'
    $m = Get-MensajePuente; Test-Que ($m -like '*Ford Fiesta 2013*' -and $m -like "*$CarpetaPuente*" -and $m -like '*LEEME.txt*' -and $m -like '*EMPEZAR ACÁ*' -and $m -notmatch '3FADP4BJ2D') 'El mensaje para Claude dice qué auto es y dónde está la carpeta, sin el chasis'
    Invoke-Clic $ui.btnPuAbrir; Test-Que ($script:PuAbrio -like 'claude://claude.ai/*') "Abre el programa de Claude, no internet: $($script:PuAbrio) · $($ui.txtPuCopiado.Text)"
    Test-Que ((Get-AvisoClaude $true $true) -eq '' -and (Get-AvisoClaude $true $false) -like 'Claude estaba cerrado*' -and (Get-AvisoClaude $false $false) -like '*no encontré el programa*') 'Si Claude está cerrado o no está instalado, lo dice'; Save-Captura '35b-abierto'
    $habia = Get-Chat; Invoke-Clic $ui.btnPuCual; $ui.txtPuChat.Text = 'https://otra.pagina/chat/01a25ffd-0000-7192-91d2-000000000001'; Invoke-Clic $ui.btnPuChat; $x = $ui.txtPuCualAyuda.Text; $ui.txtPuChat.Text = 'https://claude.ai/project/01A25FFD-0000-7192-91d2-000000000001?algo=1'; Invoke-Clic $ui.btnPuChat; [void](Open-Claude)
    Test-Que ($x -like 'Ese enlace no es*' -and $script:PuAbrio -match '^claude://claude\.ai/project/01a25ffd-0000-7192-91d2-000000000001$') "Y guarda qué chat abrir, solo si es de Claude: $($script:PuAbrio)"
    $ui.txtPuChat.Text = ''; Invoke-Clic $ui.btnPuChat; [void](Open-Claude); Test-Que (-not (Test-Path -LiteralPath $ArchivoChat) -and $script:PuAbrio -eq 'claude://claude.ai/new') 'Vacío, lo olvida y abre un chat nuevo'; if ($habia) { [IO.File]::WriteAllText($ArchivoChat, $habia) }; Invoke-Clic $ui.btnPuCual
    [IO.File]::WriteAllText((Join-Path $CarpetaPuente 'pedidos\001.txt'), "direcciones`r`na 720 728`r`n? 22F190 22F187 1902FF`r`nrango 22F180 22F19F`r`nlisto Prendé las luces bajas`r`na motor`r`n? 010C 0105 03")
    Wait-Puente { $ui.btnPuListo.Visibility -eq 'Visible' }; Test-Que ($ui.cdPuDice.Visibility -eq 'Visible' -and $ui.txtPuDice.Text -eq 'Prendé las luces bajas') "Si pide algo se ve grande, con el botón «Listo»: $($ui.txtPuDice.Text)"; Save-Captura '35c-pide-algo'
    Invoke-Clic $ui.btnPuListo; $r = Get-Respuesta '001.txt'
    Test-Que ($r -match '\? \| 22F190 \| si \| 728 \|' -and $r -match '\? \| 010C \| si' -and $r -notmatch '3FADP4BJ2D[0-9A-Z]*[1-9]' -and $ui.btnPuListo.Visibility -eq 'Collapsed') 'Las preguntas de la carpeta se le hacen al auto y la respuesta queda ahí, con el chasis tapado'
    Test-Que ($ui.txtPuVivo.Text -match 'Le hablo a 720 \(Tablero\)' -and $ui.txtPuVivo.Text -match 'Vueltas del motor' -and $ui.txtPuCuenta.Text -match '^Van \d+ de 30 minutos · batería .* · \d+ preguntas$') "Se va viendo todo: $($ui.txtPuCuenta.Text)"; $ui.pgPuente.ScrollToHome(); Save-Captura '35d-lo-que-contesto'
    # La charla: lo que dice Claude, las etapas, las preguntas con botones, y lo que se le escribe
    [IO.File]::WriteAllText((Join-Path $CarpetaPuente 'pedidos\002.txt'), "decir Claude: vamos bien`r`npaso 2 de 3 Preguntas`r`npreguntar ¿Se prendió algo? | Sí | No`r`npreguntar ¿Qué viste?`r`n? 0105")
    Wait-Puente { $ui.spPuOpciones.Children.Count -eq 2 }; Test-Que ($ui.txtPuEtapa.Text -eq 'Etapa 2 de 3 · Preguntas' -and $ui.ugPuEtapas.Children.Count -eq 3 -and $ui.txtPuDice.Text -eq '¿Se prendió algo?' -and $ui.btnPuListo.Visibility -eq 'Collapsed' -and $ui.cdPuClaude.Visibility -eq 'Collapsed') "Claude pregunta y se contesta con un botón: $($ui.txtPuEtapa.Text)"; Save-Captura '35d2-pregunta'
    Invoke-Clic $ui.spPuOpciones.Children[1]; Wait-Puente { $Ses.Puente.Libre }; $x = $ui.txtPuDicePie.Text; $ui.txtPuEscribir.Text = 'la luz del freno'; Invoke-Clic $ui.btnPuMandar; $r = Get-Respuesta '002.txt'
    Test-Que ($r -match 'contestó: No' -and $r -match 'contestó: la luz del freno' -and $x -like 'Escribí la respuesta*' -and $ui.txtPuEscribir.Text -eq '') 'O escribiendo, sin ir al chat'
    $ui.txtPuEscribir.Text = '¿falta mucho?'; Invoke-Clic $ui.btnPuMandar; Wait-Puente { [IO.File]::ReadAllText((Join-Path $CarpetaPuente 'estado.txt')) -match '¿falta mucho\?' }
    $c = @($ui.icPuCharla.ItemsSource); Test-Que ([IO.File]::ReadAllText((Join-Path $CarpetaPuente 'estado.txt')) -match 'la persona escribió \(.*\): ¿falta mucho\?' -and $c.Count -ge 6 -and $c[-1].Lado -eq 'Right' -and @($c | Where-Object { $_.Texto -eq 'Vamos bien' -and $_.Lado -eq 'Left' }).Count -eq 1) "La charla queda a la vista, y Claude ve lo que se le escribe ($($c.Count) mensajes)"
    # Si nadie lo lee, se avisa enseguida. Y cuando Claude lo lee, se ve
    $script:PuVio = -1; $Ses.Puente.SinLeer.Hora = (Get-Date).AddSeconds(-25); Update-PuenteVivo; Wait-Ui 100; $x = $ui.txtPuSinLeer.Text; Test-Que ($c[-1].Quien -like '* · enviado' -and $ui.spPuSinLeer.Visibility -eq 'Visible' -and $x -like 'Todavía no lo leyó*') "Dice si lo leyó o no: $($c[-1].Quien) · $x"; $ui.pgPuente.ScrollToEnd(); Save-Captura '35d3-sin-leer'
    Invoke-Clic $ui.btnPuCopiarMio; Test-Que ($script:PuAbrio -like '*claude.ai*') 'Y lo copia para mandarlo en el chat'
    [IO.File]::WriteAllText((Join-Path $CarpetaPuente 'pedidos\003.txt'), "leido`r`ndecir Falta poco. Ya está, tocá Terminar"); $r = Get-Respuesta '003.txt'; Wait-Ui 400; $c = @($ui.icPuCharla.ItemsSource)
    Test-Que ($r -match '¿falta mucho\?' -and @($c | Where-Object { $_.Texto -eq '¿falta mucho?' -and $_.Quien -like '* · leído' }).Count -eq 1 -and $ui.spPuSinLeer.Visibility -eq 'Collapsed') 'Cuando Claude lo lee, dice «leído»'
    $ui.txtPuEscribir.Text = 'otra cosa'; Invoke-Clic $ui.btnPuMandar; Wait-Ui 100; Test-Que ($ui.spPuSinLeer.Visibility -eq 'Visible' -and $ui.txtPuSinLeer.Text -like 'Claude ya se despidió*' -and $ui.txtPuDiceQue.Text -eq 'Claude terminó') "Si ya se despidió, avisa en el momento: $($ui.txtPuSinLeer.Text)"; $ui.pgPuente.ScrollToHome(); Save-Captura '35d4-se-despidio'
    Invoke-Clic $ui.btnPuVerPegar; Test-Que ($ui.cdPuPegar.Visibility -eq 'Visible') 'Si Claude no ve la carpeta, se pueden pegar las preguntas'
    foreach ($x in '? 14FFFFFF', "a 720 728`n? 2EF190", '? 04', '', 'hola') { $ui.txtPuPegar.Text = $x; Invoke-Clic $ui.btnPuPegar; Test-Que ($ui.txtPuPegarMal.Visibility -eq 'Visible' -and $ui.txtPuPegar.Text -eq $x) "Lo que no es de lectura no pasa («$($x -replace "`n", ' / ')»): $($ui.txtPuPegarMal.Text)" }
    $ui.cdPuPegar.BringIntoView(); Save-Captura '35e-no-pasa'
    $ui.txtPuPegar.Text = "```````n? 0104`n``````"; Invoke-Clic $ui.btnPuPegar; $r = Get-Respuesta 'pegado-001.txt'; Test-Que ($r -match '\? \| 0104 \| si' -and $ui.txtPuPegar.Text -eq '' -and $ui.txtPuPegarMal.Visibility -eq 'Collapsed') 'Y las preguntas pegadas a mano también se hacen'
    Invoke-Clic $ui.btnPuRespuesta; Test-Que ($ui.txtPuRespuesta.Visibility -eq 'Visible') "Copiar la respuesta: $($ui.txtPuRespuesta.Text)"
    Show-Pagina 'navErrores'; Show-Pagina 'navPuente'; Invoke-Clic $ui.btnPuCortar; Wait-Tarea 30; Test-Que (-not $script:PuAbierta -and $ui.btnPu.Visibility -eq 'Visible' -and $ui.elNavPuente.Visibility -eq 'Collapsed' -and $ui.cdPuVivo.Visibility -eq 'Visible' -and $ui.btnRevisar.IsEnabled -and -not $script:PuMal) 'Se corta con un botón, y queda a la vista lo que se preguntó'
    $x = @($ui.icPuPasos2.ItemsSource); $ui.pgPuente.ScrollToHome(); Save-Captura '35g-sin-terminar'
    Test-Que ($x[0].VerHecho -eq 'Visible' -and $x[1].VerHecho -eq 'Collapsed' -and $x[1].Nombre -eq 'Quedó sin terminar' -and $x[1].Pie -like 'Llegó a la etapa 2 de 3*' -and $ui.btnPu.Content -eq 'Seguir') "Si se corta antes del final lo dice, y se puede seguir: $($x[1].Pie)"
    # Claude pregunta antes de despedirse. Si no hay nada más, la app cierra sola y queda todo tildado
    Invoke-Clic $ui.btnPu; Wait-Puente { $Ses.Puente.Prendido }; [IO.File]::WriteAllText((Join-Path $CarpetaPuente 'pedidos\001.txt'), "paso 1 de 1 Una sola`r`n? 010C`r`ncerrar"); Wait-Puente { $ui.spPuOpciones.Children.Count -eq 2 }; $x = $ui.txtPuDice.Text; $ui.pgPuente.ScrollToHome(); Save-Captura '35d5-algo-mas'
    Invoke-Clic $ui.spPuOpciones.Children[1]; Wait-Tarea 30; $y = @($ui.icPuPasos2.ItemsSource); Test-Que ($x -like '*algo más a Claude antes de terminar*' -and -not $script:PuAbierta -and -not $script:PuMal -and $y[1].Nombre -like 'Terminado a las *') "Antes de terminar pregunta si querés algo más, y cierra sola: $x"
    foreach ($g in $ui.cbPuLista.ItemsSource) { if ($g.Archivo -like '1-*') { $ui.cbPuLista.SelectedItem = $g } }; Invoke-Clic $ui.btnPuLista; $r = Get-Respuesta '1-conocer-001.txt'; Test-Que ($r -match 'D \| 720 \| 728 \| está' -and $r -match 'I \| Auto: Ford Fiesta 2013') 'Sin internet: la lista preparada se hace sola'
    Invoke-Clic $ui.btnPuCortar; Wait-Tarea 30; $ui.cdPuListas.BringIntoView(); Save-Captura '35f-listas'; $ui.pgPuente.ScrollToHome(); Wait-Ui 200; Save-Captura '35h-terminado'
    $x = @($ui.icPuPasos.ItemsSource) + @($ui.icPuPasos2.ItemsSource); Test-Que ($x.Count -eq 5 -and @($x | Where-Object { $_.VerHecho -ne 'Visible' -or $_.VerPie -eq 'Visible' }).Count -eq 0 -and $x[4].Nombre -like 'Terminado a las *' -and $ui.btnPu.Content -eq 'Hacer otra lectura' -and $ui.txtPuSub.Text -like 'Listo, ya está hecho*') "Al terminar quedan los cinco pasos tildados: $(@($x | ForEach-Object { $_.Nombre }) -join ' / ')"
     Test-Que ([bool]@(Get-ChildItem (Join-Path $CarpetaPuente 'hechos') -Recurse -File).Count) 'Lo de la vez anterior queda guardado aparte'
    [void](Invoke-Revision '' ''); Test-Que ($script:Revision.Auto.Titulo -eq 'Ford Fiesta 2013' -and $script:Revision.Lectura.Corte -eq '') 'Después se puede revisar como siempre'
    # Desenchufaron el adaptador: no deja empezar, lo dice y ofrece conectar
    $Ses.Desconectar(); $Ses.Obd = New-Object McKayCarScan.Obd (New-Object McKayCarScan.CanalSerie 'COM99', 115200); $Ses.Obd.Conectado = $true; Show-Pagina 'navPuente'; $x = $ui.btnPu.Visibility; Invoke-Clic $ui.btnPu; Wait-Ui 200
    Test-Que ($x -eq 'Visible' -and -not $script:PuAbierta -and -not $Ses.Obd -and $ui.txtPuMal.Text -like 'El adaptador se desenchufó*' -and $ui.btnPuConectar.Visibility -eq 'Visible' -and $ui.btnPu.Visibility -eq 'Collapsed') "Con el adaptador desenchufado no empieza: $($ui.txtPuMal.Text)"
    # Un Citroën: el motor, los frenos y la dirección contestan en su idioma
    Connect-Virtual 'c3'; Show-Seccion 'cdCompuInforme'; $x = @($script:Revision.Modulos | Where-Object { $_.Kwp -and $_.Estado -eq 'ok' }); Test-Que ($x.Count -eq 2) "Citroën: contestan $(@($x | ForEach-Object { $_.Nombre }) -join ' y ')"; Save-Captura '25d-citroen-computadoras'
    Show-Pagina 'navPuente'; Test-Que (@($ui.cbPuLista.ItemsSource | Where-Object { $_.Archivo -like '7-*' }).Count -eq 1) 'Y tiene su lista de preguntas'
    Write-Host '--- Preguntarle a Claude: la charla al costado'
    function Send-DeClaude([string]$N, [string]$Texto) { [IO.File]::WriteAllText((Join-Path $CarpetaPuente "pedidos\$N"), $Texto) }
    Invoke-Clic $ui.btnDesconectar; Wait-Ui 200; $x = @(foreach ($n in $Navs) { Show-Pagina $n; Wait-Ui 30; if (-not $ui.btnClaude.IsVisible -or -not $ui.btnClaude.IsEnabled) { $n } }); Test-Que ($x.Count -eq 0 -and -not (Test-Claude)) "El botón está en todas las pantallas $x"
    Show-Pagina 'navInicio'; $antes = $ui.gdPaginas.ActualWidth; Invoke-Clic $ui.btnClaude; Wait-Puente { $Ses.Claude.Estado.Prendido }; $w = $Win.Content.ActualWidth
    Test-Que ((Test-Claude) -and $ui.pgInicio.IsVisible -and $(if ($w -ge 996) { $ui.gdPaginas.ActualWidth -lt $antes - 300 } else { $script:ClTapa })) "Se abre al costado, sin cambiar de pantalla (ventana de $([int]$w))"
    $x = Get-LeemeCharla; Test-Que ($x -like '*QUEDATE ATENTO*' -and $x -like '*SOLO SE LEE*' -and $x -like '*avisa que dejás de mirar*' -and $x -notlike '*15 sin preguntas*' -and $x -notlike '*QUÉ SE BUSCA*') 'Las instrucciones para Claude son las de la charla'
    Test-Que ($ui.txtClSobre.Text -match '^Sin ningún auto|ya no está enchufado$' -and $ui.txtClNada.IsVisible -and $ui.spClIdeas.Children.Count -ge 2 -and -not $ui.cdClPaso.IsVisible -and -not $ui.cdClPide.IsVisible -and -not $ui.cdClAuto.IsVisible) "Sin el auto enchufado también se puede: $($ui.txtClSobre.Text)"
    Invoke-Clic $ui.spClIdeas.Children[0]; Test-Que ($ui.txtClEscribir.Text -eq $ui.spClIdeas.Children[0].Content -and $Ses.Claude.Estado.Charla.Count -eq 0 -and -not $ui.txtClEscribirPh.IsVisible) 'Las preguntas para arrancar se escriben, no se mandan solas'; Save-Captura '36a-claude'
    $ui.txtClEscribir.Text = '   '; Invoke-Clic $ui.btnClMandar; Test-Que ($Ses.Claude.Estado.Charla.Count -eq 0) 'Vacío no manda nada'
    Connect-Virtual 'fiesta'; $vin = $Ses.Ultima.Vin; Wait-Ui 1200; $inf = $Ses.Claude.Informe; Test-Que ($ui.txtClSobre.Text -like 'Ford Fiesta 2013*' -and $Ses.Claude.Abierta -and $inf -like '*KILÓMETROS*' -and $inf -like '*Ford Fiesta*') "Al leer un auto, la charla pasa a ser de ese: $($ui.txtClSobre.Text)"
    Test-Que ($vin.Length -eq 17 -and -not $inf.Contains($vin.Substring(10)) -and $inf.Contains($vin.Substring(0, 10))) 'Lo que recibe Claude va con el chasis tapado'
    $script:PuAbrio = ''; $ui.txtClEscribir.Text = '¿Por qué no coinciden los km?'; Invoke-Clic $ui.btnClMandar; Wait-Ui 300; $m = Get-MensajeCharla $Ses.Claude.Estado.TextoSinLeer
    Test-Que ($script:PuAbrio -like '*claude*' -and $ui.cdClPaso.IsVisible -and $ui.txtClPaso.Text -eq 'Falta un paso' -and $ui.txtClEstado.Text -like 'Falta mandarle*' -and $ui.txtClEscribir.Text -eq '' -and -not $ui.txtClNada.IsVisible) "La primera vez abre Claude y dice qué falta: $($ui.txtClPasoPie.Text)"
    Test-Que ($m -like '*Mi pregunta: ¿Por qué no coinciden los km?*' -and $m -like "*$CarpetaPuente*" -and $m -like '*informe.txt*' -and $m -like '*Los km no coinciden*' -and -not $m.Contains($vin.Substring(10))) 'El mensaje para pegar lleva la pregunta, el auto y la carpeta'; Save-Captura '36b-falta-pegar'
    $script:PuAbrio = ''; $ui.txtClEscribir.Text = 'y otra cosa'; Invoke-Clic $ui.btnClMandar; Wait-Ui 100; $x = $script:PuAbrio; Invoke-Clic $ui.btnClAbrir; Test-Que ($x -eq '' -and $script:PuAbrio -like '*claude*') 'Después no abre Claude cada vez: solo si se lo pide'
    [IO.File]::WriteAllText((Join-Path $CarpetaPuente 'atento.txt'), 'x'); Wait-Puente { $Ses.Claude.Atento }; Test-Que ($ui.txtClEstado.Text -eq 'Claude está mirando' -and -not $ui.cdClPaso.IsVisible) 'Se sabe si Claude está mirando'
    Send-DeClaude '001.txt' "leido`r`ndecir La computadora del motor guarda más km que el tablero.`r`npreguntar ¿El dueño dijo algo de eso? | Sí | No"; Wait-Puente { $ui.spClOpciones.Children.Count -eq 2 }; $c = @($ui.icClCharla.ItemsSource)
    Test-Que ($ui.cdClPide.IsVisible -and $ui.txtClPide.Text -eq '¿El dueño dijo algo de eso?' -and $c[-1].Texto -like 'La computadora del motor*' -and $c[0].Quien -like '*leído' -and -not $ui.bdClDibujo.IsVisible -and -not $ui.btnClListo.IsVisible) 'Contesta y pregunta acá mismo, sin repetirla'; Save-Captura '36c-pregunta'
    Invoke-Clic $ui.spClOpciones.Children[1]; $r = Get-Respuesta '001.txt'; Test-Que ($r -match 'contestó: No' -and $r -match '\| ¿Por qué no coinciden' -and -not $ui.cdClPide.IsVisible) 'La respuesta le llega a Claude'
    Send-DeClaude '002.txt' 'pedir capot'; Wait-Puente { $ui.btnClListo.IsVisible }; $x = $ui.bdClDibujo.IsVisible; Invoke-Clic $ui.btnClListo; $r = Get-Respuesta '002.txt'; Test-Que ($x -and $r -match 'tocó «Listo»') 'Lo que pide se ve con su dibujo'
    # Con el auto: le pregunta, y si la persona quiere usar la app, la app va primero
    Send-DeClaude '003.txt' "a 720 728`r`n? 22F190`r`na motor`r`n? 010C 0105"; $r = Get-Respuesta '003.txt'; Test-Que ($r -match '\? \| 010C \| si' -and $r -match '\? \| 22F190 \| si' -and -not $r.Contains($vin.Substring(10))) 'Le puede preguntar más cosas al auto, con el informe a la vista'
    Send-DeClaude '004.txt' 'repetir 300 1 010C'; Wait-Puente { $ui.cdClAuto.IsVisible -and $Ses.Claude.ConElAuto }; $x = $ui.txtClAuto.Text; Save-Captura '36d-con-el-auto'; Test-Que ($x -eq 'Le está preguntando al auto' -and $ui.btnClCortar.IsVisible -and -not $script:Tarea) 'Mientras le pregunta, se ve y se puede cortar'
    Show-Pagina 'navRevisar'; Start-Revision; Wait-Tarea 60; $r = Get-Respuesta '004.txt'; Test-Que ($script:Revision -and $script:Revision.Auto.Titulo -like 'Ford Fiesta*' -and $r -match 'empezó otra cosa en la app' -and $Ses.Claude.Abierta) 'Si revisás el auto, la app va primero y a Claude se le avisa'
    Send-DeClaude '005.txt' 'repetir 300 1 010C'; Wait-Puente { $Ses.Claude.ConElAuto }; Invoke-Clic $ui.btnClCortar; $r = Get-Respuesta '005.txt'; Test-Que ($r -match 'lo cortó la persona' -and -not $ui.cdClAuto.IsVisible) 'Y se corta con el botón'
    Send-DeClaude '006.txt' "? 04`r`n? 2F0101"; $r = Get-Respuesta '006.txt'; Test-Que ($r -match 'no se corrió') 'Por acá tampoco pasa nada que borre o mueva algo'
    # Escondida: sigue andando, y un punto avisa
    Invoke-Clic $ui.btnClEsconder; Send-DeClaude '007.txt' 'decir Pedile la factura del service'; [void](Get-Respuesta '007.txt'); $x = $ui.elClaudeBtn.IsVisible; Invoke-Clic $ui.btnClaude; Wait-Ui 200; Test-Que ($x -and -not $ui.elClaudeBtn.IsVisible -and @($ui.icClCharla.ItemsSource)[-1].Texto -like 'Pedile la factura*') 'Escondida sigue abierta, y un punto avisa que contestó'
    Invoke-Clic $ui.btnClMas; Invoke-Clic $ui.btnClVer; Invoke-Clic $ui.btnClTodo; Test-Que ((Test-Path -LiteralPath (Join-Path $CarpetaPuente 'informe.txt')) -and $script:ClTodo -like '*KILÓMETROS*' -and -not $script:ClTodo.Contains($vin.Substring(10))) "Si no ve la carpeta, se copia todo: $($ui.txtClMasAviso.Text)"
    $habia = Get-Chat; Invoke-Clic $ui.btnClCual; $ui.txtClChat.Text = 'https://otra.pagina/x'; Invoke-Clic $ui.btnClChat; $x = $ui.txtClCualAyuda.Text; $ui.txtClChat.Text = 'https://claude.ai/chat/01a25ffd-0000-7192-91d2-000000000002'; Invoke-Clic $ui.btnClChat; $y = Get-Chat; $ui.txtClChat.Text = ''; Invoke-Clic $ui.btnClChat; if ($habia) { [IO.File]::WriteAllText($ArchivoChat, $habia) }
    Test-Que ($x -like 'Ese enlace no es*' -and $y -like '*claude.ai/chat/01a25ffd*' -and ($habia -or -not (Get-Chat))) 'Se puede elegir qué chat se abre'; Save-Captura '36e-opciones'; Invoke-Clic $ui.btnClMas
    # Con la ventana chica va por arriba, y con lugar, al costado
    $aw = $Win.Width; $mw = $Win.MinWidth; $Win.MinWidth = 600; $Win.Width = 1000; Wait-Ui 400; $x = [System.Windows.Controls.Grid]::GetColumn($ui.gdClaude); $p = $ui.gdPaginas.ActualWidth; $y = Get-BordeDerecho $ui.btnClMandar; Test-Que ($x -eq 2 -and $p -ge 400 -and $p -lt 500 -and $y -le $Win.Content.ActualWidth -and $ui.txtClaudeBtn.Text -eq 'Claude') "Con la ventana angosta, la pantalla se achica y no queda tapada ($([int]$p))"; Save-Captura '36g-angosta'
    $Win.Width = 760; Wait-Ui 400; Test-Que ([System.Windows.Controls.Grid]::GetColumn($ui.gdClaude) -eq 1 -and [Math]::Abs($ui.gdClaude.ActualWidth - $ui.gdPaginas.ActualWidth) -lt 60 -and (Get-BordeDerecho $ui.btnClEsconder) -le $Win.Content.ActualWidth) "Y si no hay lugar, el panel ocupa todo ($([int]$ui.gdClaude.ActualWidth))"; $Win.Width = $aw; $Win.MinWidth = $mw; Wait-Ui 300
    # Sobre algo guardado, sin el auto
    Invoke-Clic $ui.btnClEsconder; $x = [McKayCarScan.Historial]::IncluirVirtuales; [McKayCarScan.Historial]::IncluirVirtuales = $true; Connect-Virtual 'fiesta'; Invoke-Clic $ui.btnDesconectar; Wait-Ui 300; [McKayCarScan.Historial]::IncluirVirtuales = $x; $l = @([McKayCarScan.Historial]::Leer() | Where-Object { $_.HayLectura })
    if ($l.Count) { Invoke-Biblioteca 'claude' $l[0].Archivo; Wait-Tarea 60; Wait-Ui 1300; Test-Que ((Test-Claude) -and $ui.txtClSobre.Text -like '*lectura guardada*' -and $Ses.Claude.Informe -like '*lectura guardada*') "Desde el Historial: $($ui.txtClSobre.Text)"
        Send-DeClaude '008.txt' '? 010C'; $r = Get-Respuesta '008.txt'; Test-Que ($r -match 'es una lectura guardada') 'Y sin el auto, Claude contesta con lo que se leyó'; Save-Captura '36f-guardada' } else { Test-Que $false 'No hay ninguna lectura guardada para probar' }
    Connect-Virtual 'sano'; Wait-Ui 700; Test-Que (@($ui.icClCharla.ItemsSource)[-1].Texto -like 'Ahora es otro auto: Volkswagen Gol*' -and $Ses.Claude.Informe -like '*Volkswagen Gol*' -and $Ses.Claude.Informe -notlike '*Ford Fiesta*') 'Con otro auto, queda anotado en la charla y el informe es el nuevo'
    # «Aprender con Claude» usa la misma carpeta: queda una sola abierta
    Connect-Virtual 'fiesta'; Show-Pagina 'navPuente'; Invoke-Clic $ui.btnPu; Wait-Puente { $Ses.Puente.Prendido }; $x = -not (Test-Claude) -and -not $Ses.Claude.Abierta; Show-Pagina 'navRevisar'; Invoke-Clic $ui.btnClaude; Test-Que ($x -and $ui.navPuente.IsChecked -and -not (Test-Claude)) 'Con «Aprender con Claude» abierto, el botón lleva ahí'
    Invoke-Clic $ui.btnPuCortar; Wait-Tarea 30; Invoke-Clic $ui.btnClaude; Wait-Puente { $Ses.Claude.Estado.Prendido }; Test-Que ((Test-Claude) -and $Ses.Claude.Abierta) 'Y al terminar se puede volver a abrir'; Invoke-Clic $ui.btnClEsconder; $Ses.CharlaCerrar(5000); Test-Que (-not $Ses.Claude.Abierta) 'Al cerrar, suelta la carpeta'; Invoke-Clic $ui.btnDesconectar
    # Un auto con el chasis en blanco: se puede escribir el de la cédula
    $Ses.SegundosEnVivo = 2; Connect-Virtual 'palio-km'
    Test-Que ($script:Revision.Lectura.Paso('chasis').Estado -eq 'noinforma' -and $script:Revision.Km.Titulo -eq 'Falta preguntarle los km') "Con el chasis en blanco lo dice: $($script:Revision.Lectura.Paso('chasis').Detalle)"
    Invoke-Clic $ui.btnElegirModelo; Wait-Ui 200; Test-Que ($ui.navRevisar.IsChecked -and $ui.bxElegir.Visibility -eq 'Visible' -and $ui.spChasisEscrito.Visibility -eq 'Visible') 'Al elegir el modelo se puede escribir el chasis'
    $ui.txtChasis.Text = '9BD 196'; $x = $ui.txtChasisEs.Text; $ui.txtChasis.Text = '9BD196270HI123456'; Wait-Ui 200
    Test-Que ($x -eq 'Van 6 de 17.' -and $ui.cbMarca.SelectedItem -eq 'Fiat' -and $ui.cbModelo.SelectedItem -eq 'Palio' -and $ui.txtChasisEs.Text -like 'Es un Fiat Palio 2017*' -and $ui.btnGuardarModelo.IsEnabled) "Con el chasis de la cédula sabe cuál es: $($ui.txtChasisEs.Text)"; Save-Captura '34b-chasis-de-la-cedula'
    Invoke-Clic $ui.btnGuardarModelo; Wait-Ui 200; Wait-Tarea 40; Wait-Ui 200
    Test-Que ($script:Revision.VinEscrito -and $script:Revision.Vin -eq '9BD196270H1123456' -and @($script:Revision.Kms | Where-Object { $_.Lugar -eq 'motor' -and [Math]::Floor($_.Km) -eq 156620 }).Count -eq 1 -and @($script:Revision.Kms | Where-Object { $_.Lugar -eq 'tablero' -and $_.Km -eq 156635 }).Count -eq 1) "Y ahí le pregunta los km al motor y al tablero: $($script:Revision.Km.Titulo)"
    $ui.txtKm.Text = '156.640'; Invoke-Clic $ui.btnGuardarDatos; $txt = Get-Content (Read-Completo).Archivo -Raw -Encoding UTF8
    Test-Que ($txt -match 'Km del tablero \(los anota la persona\): 156\.640' -and $txt -match 'Chasis: 9BD196270H0000000 \(lo escribió la persona' -and -not $txt.Contains('1123456') -and $script:Revision.Km.Resultado -eq 'coincide') "Y quedan en el archivo, con el chasis tapado: $($script:Revision.Km.Titulo)"
    # Un Palio como el que se leyó: no da su chasis y se reconoce por el programa del motor. El tablero y la carrocería contestan cuando se les abre la charla
    Connect-Virtual 'palio'; Test-Que ($script:Revision.Auto.Titulo -eq 'Fiat Palio' -and $ui.bxParece.Visibility -eq 'Visible' -and $ui.txtParece.Text -eq 'Parece un Fiat Palio, ¿es este?' -and $ui.txtModeloComo.Text -like 'El auto no da su chasis*') "Sin chasis lo reconoce por el programa del motor: $($ui.txtModeloComo.Text)"; Save-Captura '34c-palio-revisar'
    Show-Seccion 'cdCompuInforme'; $x = @($ui.icCompuInf.ItemsSource | Where-Object { $_.VerFicha -eq 'Visible' }); Test-Que ($x.Count -eq 3 -and @($x | Where-Object { $_.Nombre -eq 'Carrocería' -and $_.Nota -like '*B1015 · Luz de la patente*' -and $_.Nota -like '*Programada el*' -and $_.Valor -eq '3 fallas' }).Count -eq 1) "Palio: contestan $(@($x | ForEach-Object { $_.Nombre }) -join ', ')"; Save-Captura '25e-palio-computadoras'
    Show-Seccion 'cdKmInforme'; Test-Que ($script:Revision.Km.Titulo -eq 'Los km están guardados solo en el tablero') "Palio: $($script:Revision.Km.Detalle)"; Save-Captura '25f-palio-km'
    Find-Codigo 'U1726'; Test-Que (@($ui.lstCodigos.ItemsSource | Where-Object { $_.Codigo -eq 'U1726' }).Count -eq 1) 'El código del airbag tiene explicación'; Save-Captura '25g-codigo-airbag'
    Connect-Virtual 'palio-km'
    Show-Pagina 'navVivo'; Invoke-Clic $ui.btnVivo; Wait-Ui 2500; $me = @($script:Tiles.Keys | Where-Object { $_ -in 6, 7 }); Invoke-Clic $ui.btnVivo
    Test-Que ($me.Count -ge 1 -and @($me | Where-Object { $script:Tiles[$_].Valor.Text -ne '—' }).Count -eq 0) "Con el motor apagado no muestra números de la mezcla ($($me -join ', '))"

    Write-Host '--- La Memoria'
    Connect-Virtual 'fiesta'; Show-Pagina 'navRevisar'; Wait-Ui 1000; Test-Que (-not $ui.cdAlFinal.IsVisible) 'Los autos de prueba no van a la Memoria'
    $x = [McKayCarScan.Historial]::IncluirVirtuales; [McKayCarScan.Historial]::IncluirVirtuales = [McKayCarScan.Memoria]::IncluirVirtuales = $true; $me = [McKayCarScan.Memoria]::Carpeta; Remove-Item -LiteralPath $me -Recurse -Force -ErrorAction SilentlyContinue
    Invoke-Clic $ui.btnDesconectar; Connect-Virtual 'fiesta'; Show-Pagina 'navRevisar'; Wait-Ui 1200; $v = @([McKayCarScan.Memoria]::Todas()); $vin = $Ses.Ultima.Vin
    Test-Que ($v.Count -eq 1 -and $v[0].Donde -like 'Ford Fiesta 2013\*' -and (Test-Path -LiteralPath (Join-Path $v[0].Carpeta 'informe.txt')) -and (Test-Path -LiteralPath (Join-Path $v[0].Carpeta 'lectura.txt')) -and (Test-Path -LiteralPath (Join-Path $me 'indice.csv')) -and $ui.cdAlFinal.IsVisible) "Al leer un auto se guarda solo: $($v[0].Donde)"
    Invoke-Clic $ui.btnClaude; Wait-Puente { $Ses.Claude.Estado.Prendido }; $ui.txtClEscribir.Text = '¿Qué es lo más importante?'; $script:ClFui = $true; Invoke-Clic $ui.btnClMandar; Send-DeClaude 'm1.txt' "leido`r`ndecir Los km no coinciden.`r`ndecir Preguntale al dueño por qué."; [void](Get-Respuesta 'm1.txt'); Wait-Ui 500; $c = @($ui.icClCharla.ItemsSource)
    Test-Que ($c[-1].VerVoto -eq 'Visible' -and $c[-2].VerVoto -eq 'Collapsed' -and $c[0].VerVoto -eq 'Collapsed') 'Lo que dice Claude se puede marcar, una vez por respuesta'
    $b = New-Object System.Windows.Controls.Button; $b.Tag = $c[-1].VotoSi; [void]$ui.spClMas.Children.Add($b); Invoke-Clic $b; $ui.spClMas.Children.Remove($b); Wait-Ui 300; Save-Captura '37a-sirvio'; Test-Que (@($Ses.Claude.Estado.Charla)[-1].Voto -eq 1 -and @($ui.icClCharla.ItemsSource)[-1].TintaSi -eq $Pal.OK) '«Sirvió» queda marcado'
    $b = New-Object System.Windows.Controls.Button; $b.Tag = $c[-1].VotoNo; [void]$ui.spClMas.Children.Add($b); Invoke-Clic $b; $ui.spClMas.Children.Remove($b); Wait-Ui 300; Test-Que (@($Ses.Claude.Estado.Charla)[-1].Texto -like 'No era eso: *' -and $Ses.Claude.Estado.SinLeer) '«No era eso» se le avisa a Claude'
    Wait-Puente { [McKayCarScan.Memoria]::Leer($v[0].Carpeta).Charlas[3] -eq 1 }; $t = [IO.File]::ReadAllText(@(Get-ChildItem $v[0].Carpeta -Filter 'charla *.txt')[0].FullName); Test-Que ($t -like '*¿Qué es lo más importante?*' -and $t -like '*NO ERA ESO*' -and -not $t.Contains($vin.Substring(10))) 'La charla entera queda con ese auto'; Hide-Claude
    $ui.txtAlFinal.Text = 'habían cambiado la computadora'; Invoke-Clic $ui.btnAlFinal; Show-Seccion 'cdAlFinal'; Save-Captura '37b-al-final'; Test-Que ($ui.txtAlFinalAviso.Text -like 'Guardado*' -and $Ses.AlFinal -eq 'habían cambiado la computadora' -and [IO.File]::ReadAllText((Join-Path $me 'indice.csv')) -like '*habían cambiado la computadora*') 'Se anota qué era al final, y va al índice'
    Invoke-Clic $ui.btnDesconectar; Wait-Ui 300; $e = @([McKayCarScan.Historial]::Leer() | Where-Object { $_.HayLectura -and $_.Modelo -like 'Ford Fiesta*' })[0]; $ui.txtAlFinal.Text = ''; Invoke-Biblioteca 'final' $e.Archivo; Wait-Tarea 60; Wait-Ui 1500; Test-Que ($ui.navRevisar.IsChecked -and $ui.txtAlFinal.Text -eq 'habían cambiado la computadora' -and $ui.pgRevisar.VerticalOffset -gt 300) "Desde el Historial se vuelve a esa vez: $($ui.txtAlFinal.Text)"
    Connect-Virtual 'fiesta'; Wait-Ui 1200; Update-InformeClaude; Test-Que ($Ses.Claude.Informe -like '*AL FINAL ERA: habían cambiado la computadora*' -and $ui.txtAlFinal.Text -eq '') 'La vez siguiente, Claude ve lo que se anotó la anterior'
    Show-Pagina 'navAjustes'; Wait-Ui 200; $ui.cdMemoria.BringIntoView(); Save-Captura '37c-memoria'; Test-Que ($ui.txtMemoria.Text -like '1 auto · 2 veces · 1 con lo que era al final*') "En Ajustes dice cuánto hay: $($ui.txtMemoria.Text)"; Invoke-Clic $ui.btnMemoria; Invoke-Clic $ui.btnHistMemoria
    $Ses.CharlaCerrar(3000); [McKayCarScan.Historial]::IncluirVirtuales = $x; [McKayCarScan.Memoria]::IncluirVirtuales = $false; Invoke-Clic $ui.btnDesconectar
    Write-Host '--- Copia de seguridad'
    $ArchivoRespaldo = Join-Path $Capturas 'ultima-copia.txt'; $zi = Join-Path $Capturas 'copia-de-todo.zip'; Remove-Item $ArchivoRespaldo, $zi -ErrorAction SilentlyContinue; $ma = [McKayCarScan.MemoriaKm]::Archivo; [McKayCarScan.MemoriaKm]::Archivo = Join-Path $Capturas 'km.tsv'
    $le = Join-Path ([McKayCarScan.Lecturas]::Carpeta) '2026-01-02 10.00 Para la copia.txt'; New-Item -ItemType Directory (Split-Path $le) -Force | Out-Null; [IO.File]::WriteAllText($le, 'una lectura')
    Show-Pagina 'navInicio'; Show-Pagina 'navAjustes'; Wait-Ui 200; Test-Que ($ui.txtRespaldo.Text -like 'Hoy hay: *lectura*Todavía no hiciste ninguna copia.' -and $ui.btnRespaldo.IsEnabled -and $ui.btnRecuperar.IsEnabled -and -not $ui.wpRecuperar.IsVisible) "Dice qué hay para guardar: $($ui.txtRespaldo.Text)"
    Start-Respaldo $zi; $x = $ui.btnRespaldo.IsEnabled; Wait-Tarea 60; $ui.cdRespaldo.BringIntoView(); Test-Que (-not $x -and (Test-Path $zi) -and $ui.txtRespaldoFin.Text -like 'Listo: la copia está guardada y comprobada*' -and $ui.txtRespaldo.Text -like '*Última copia: *' -and $ui.btnRespaldo.IsEnabled) "Guarda todo en un archivo: $($ui.txtRespaldoFin.Text)"; Save-Captura '37d-copia-de-todo'
    Remove-Item -LiteralPath $le; $an = [IO.File]::ReadAllText((Join-Path ([McKayCarScan.Historial]::Carpeta) 'historial.tsv')); Show-Recuperar $zi; Wait-Ui 150; $ui.cdRespaldo.BringIntoView(); Test-Que ($ui.wpRecuperar.IsVisible -and $ui.txtRespaldoFin.Text -like 'Es la copia del *No se borra ni se cambia nada*') "Antes de recuperar dice qué trae: $($ui.txtRespaldoFin.Text)"; Save-Captura '37e-recuperar'
    Invoke-Clic $ui.btnRecuperarNo; Test-Que (-not $ui.wpRecuperar.IsVisible -and -not (Test-Path -LiteralPath $le)) 'Con «No», no toca nada'; Show-Recuperar $zi; Invoke-Clic $ui.btnRecuperarSi; Wait-Tarea 60
    Test-Que ((Test-Path -LiteralPath $le) -and [IO.File]::ReadAllText($le) -eq 'una lectura' -and $ui.txtRespaldoFin.Text -like 'Listo: ya está todo*' -and [IO.File]::ReadAllText((Join-Path ([McKayCarScan.Historial]::Carpeta) 'historial.tsv')) -eq $an) "Vuelve lo que faltaba, y lo demás queda igual: $($ui.txtRespaldoFin.Text)"
    Show-Recuperar $zi; Invoke-Clic $ui.btnRecuperarSi; Wait-Tarea 60; $x = $ui.txtRespaldoFin.Text; Show-Recuperar $le; Test-Que ($x -like 'No hacía falta*' -and $ui.txtRespaldoFin.Text -like 'Ese archivo no es una copia*No se tocó nada.' -and -not $ui.wpRecuperar.IsVisible) "La segunda vez no suma nada, y otro archivo no sirve: $($ui.txtRespaldoFin.Text)"
    Remove-Item -LiteralPath $le; Show-RespaldoFin ''; [McKayCarScan.MemoriaKm]::Archivo = $ma
    # Windows ve el adaptador y no le dio un puerto. Solo donde no hay ningún puerto: si hay, los prueba de verdad
    if (@([McKayCarScan.Sesion]::Puertos()).Count -eq 0) {
        [McKayCarScan.UsbSinPuerto]::Fingido = 'VID_0403&PID_6015'; Show-Pagina 'navInicio'; Start-Conexion 'usb' ''; Wait-Tarea 40; Test-Que ($ui.txtConError.Text -like 'Windows ve el adaptador, pero le falta el driver*' -and $ui.btnDriver.IsVisible) "Dice que falta el driver y da la página: $($ui.txtConError.Text)"; Save-Captura '37f-driver'
        [McKayCarScan.UsbSinPuerto]::Fingido = 'VID_046D&PID_C52B'; Start-Conexion 'usb' ''; Wait-Tarea 40; Test-Que ($ui.txtConError.Text -like 'Windows no ve ningún adaptador*' -and -not $ui.btnDriver.IsVisible) 'Si no es eso, no ofrece el driver'; [McKayCarScan.UsbSinPuerto]::Fingido = ''; $ui.bxConError.Visibility = 'Collapsed'
    }

    Write-Host '--- Autos virtuales'
    Invoke-Clic $ui.btnDesconectar; Show-Pagina 'navCopiar'; Wait-Ui 400
    $fin = (Get-Date).AddSeconds(60); while ($script:ViTrayendo -and (Get-Date) -lt $fin) { Wait-Ui 100 }      # si había lecturas de autos de verdad, las usa
    foreach ($a in @([McKayCarScan.AutosCopiados]::Todos())) { [void][McKayCarScan.AutosCopiados]::Borrar($a.Id) }; Update-Virtuales; Wait-Ui 200
    Test-Que ($ui.svVirt.Visibility -eq 'Visible' -and $ui.svFotos.Visibility -eq 'Collapsed' -and $ui.dpAutosFiltros.Visibility -eq 'Collapsed' -and $ui.ccViVacio.Visibility -eq 'Visible') '«Copiar el auto», sin ninguno copiado'
    Invoke-Clic $ui.btnViAnotar; $ui.cbViMarca.SelectedItem = 'Citroën'; Wait-Ui 100; $ui.cbViModelo.SelectedItem = 'C3'; $ui.txtViAnio.Text = '16'; Invoke-Clic $ui.btnViGuardar; Test-Que ($ui.txtViAviso.Text -like '*cuatro números*') 'Un año mal escrito no pasa'
    $ui.txtViAnio.Text = '2016'; Invoke-Clic $ui.btnViGuardar; Wait-Ui 200; $l = @($ui.icVirt.ItemsSource); Test-Que ($l.Count -eq 1 -and $l[0].Titulo -eq 'Citroën C3 2016' -and $l[0].Pie -eq 'Sin copiar todavía' -and $l[0].PctTexto -eq '') "Anotar uno para después: $($l[0].Titulo), $($l[0].Pie)"
    Invoke-Clic $ui.btnViCopiar; Test-Que ($ui.svCopiar.Visibility -eq 'Visible' -and $ui.svVirt.IsVisible -eq $false -and $ui.btnCoConectar.Visibility -eq 'Visible' -and $ui.btnCoEmpezar.Visibility -eq 'Collapsed') 'Sin conectar, manda a conectar'
    Start-Todo $true @('virtual', 'c3'); Wait-Tarea 60; Wait-Tarea 60; Wait-Ui 300; Test-Que ($ui.navCopiar.IsChecked -and $ui.svCopiar.IsVisible -and @($ui.icCoPasos.ItemsSource)[1].VerHecho -eq 'Visible' -and $ui.spCoDatos.IsVisible) 'Después de conectar vuelve sola a copiar, con los dos primeros pasos hechos'; $r = @($ui.spCoCual.Children | Where-Object { $_ -is [System.Windows.Controls.RadioButton] })
    Test-Que ($r.Count -eq 2 -and $r[0].Content -like 'Citro?n C3 2016*sin copiar*' -and -not $r[0].IsChecked -and $ui.spCoNombre.Visibility -eq 'Collapsed') "Pregunta si es alguno de los que ya están: $($r[0].Content)"
    Invoke-Clic $ui.btnCoEmpezar; Test-Que (-not $script:CoAbierta -and $ui.txtCoMal.Text -like 'Decime si es*') 'Sin elegir no arranca: así no se mezclan dos autos'; Save-Captura '35-copiar-antes'
    $r[0].IsChecked = $true; $ui.txtCoKm.Text = '84.200'; $ui.cbCoNafta.SelectedIndex = 3; $Ses.SegundosAlCopiar = 1; Invoke-Clic $ui.btnCoEmpezar; Wait-Ui 900
    Test-Que ($script:CoAbierta -and $ui.btnCoCortar.Visibility -eq 'Visible' -and $ui.hoCo.Copiando -and $ui.btnCoVolver.Visibility -eq 'Collapsed' -and -not $ui.btnRevisar.IsEnabled) 'Copiando: se puede cortar, y no deja hacer otra cosa a la vez'
    $fin = (Get-Date).AddSeconds(120); while ($script:CoAbierta -and -not $Ses.Copiando.Puente.Pide -and (Get-Date) -lt $fin) { Wait-Ui 60 }; Wait-Ui 350
    Test-Que ($ui.cdCoPide.Visibility -eq 'Visible' -and $ui.txtCoPide.Text -like '*arrancá el motor*' -and $ui.btnCoSaltear.Visibility -eq 'Visible' -and @($ui.icCoCompus.ItemsSource).Count -ge 4 -and $Ses.Copiando.Porcentaje -gt 40) "Pide arrancar, con $([int]$Ses.Copiando.Porcentaje) % copiado: $($ui.txtCoPide.Text)"; Save-Captura '35b-copiando'
    $fin = (Get-Date).AddSeconds(120); while ($script:CoAbierta -and (Get-Date) -lt $fin) { Wait-Ui 60 }; Wait-Ui 1200
    Test-Que ($script:CoFin.Termino -and $ui.txtCoTitulo.Text -like 'Listo*' -and $ui.txtCoSub.Text -like '*50 %*las mismas antes y después*' -and $ui.btnCoVer.IsVisible -and $ui.btnCoAprender.IsVisible) "Al terminar: $($ui.txtCoTitulo.Text). $($ui.txtCoSub.Text)"; Save-Captura '35c-copiado'
    Invoke-Clic $ui.btnCoAprender; Test-Que ($ui.navPuente.IsChecked -and $ui.navPuente.IsVisible -and $ui.btnPu.IsVisible) 'Al terminar de copiar se puede seguir con «Aprender con Claude»'; Show-Pagina 'navAjustes'; Test-Que (-not $ui.navPuente.IsVisible) 'Y al salir no queda en el menú'; Invoke-Clic $ui.btnIrOir; Test-Que ($ui.navOir.IsChecked -and $ui.navOir.IsVisible) '«Escuchar al auto» se abre desde Ajustes'; Show-Pagina 'navCopiar'
    Invoke-Clic $ui.btnCoVer; Wait-Ui 1200; $f = @($ui.icViCompus.ItemsSource); $d = @($ui.icViDatos.ItemsSource)
    Test-Que ($ui.txtViTitulo.Text -eq 'Citroën C3 2016' -and $ui.txtViSub.Text -like '*inventado*' -and $f.Count -eq 5 -and $f[-1].Nombre -eq 'Tablero, carrocería y airbag' -and @($d | Where-Object { $_.Nombre -eq 'Km' -and $_.Valor -like '84.200 km*' }).Count -eq 1 -and $ui.hoVi.Porcentaje -gt 40) "El auto virtual: $($ui.txtViSub.Text) · $(@($f | ForEach-Object Nombre) -join ' / ')"; Save-Captura '35d-virtual'
    Invoke-Clic $ui.btnViClaude; Invoke-Clic $ui.btnViArmar; Wait-Ui 200; Test-Que ((Test-Path -LiteralPath $script:ViArmado) -and $ui.txtViLleva.Text -like '*No lleva*' -and $ui.btnViMensaje.Visibility -eq 'Visible' -and (Get-MensajeVirtual ([McKayCarScan.AutosCopiados]::Buscar($script:ViAuto))) -like '*datos.tsv*') "Dejárselo a Claude: $($ui.txtViArmado.Text)"
    Invoke-Clic $ui.btnViNombre; $ui.txtViNombre.Text = 'El C3 rojo'; Invoke-Clic $ui.btnViNombreSi; Wait-Ui 200; Test-Que ($ui.txtViTitulo.Text -eq 'El C3 rojo' -and $script:ViAuto -eq 'El C3 rojo') 'Se le cambia el nombre, y también a su carpeta'
    Invoke-Clic $ui.btnViUsar; Wait-Tarea 60; Wait-Tarea 60; Wait-Ui 300; $rvC = $script:Revision
    Test-Que ($Ses.Obd.EsCopia -and $rvC.EsCopia -and $rvC.Auto.Titulo -eq 'Citroën C3 2016' -and $rvC.KmTablero -eq '84.200' -and $ui.btnVerInforme.Visibility -eq 'Collapsed' -and $ui.navRevisar.IsChecked) "Se usa como si estuviera enchufado: $($rvC.Auto.Titulo), $($rvC.KmTablero) km"; Save-Captura '35e-usado'
    # El mismo auto, revisado y copiado: en Inicio se puede usar, y está primero para elegir
    $iv = [McKayCarScan.Historial]::IncluirVirtuales; [McKayCarScan.Historial]::IncluirVirtuales = $true; Connect-Virtual 'c3'; Invoke-Clic $ui.btnDesconectar; Show-Pagina 'navInicio'; Wait-Ui 300; $m = @($ui.icUltimos.ItemsSource)[0]
    Test-Que ($m.VerUsar -eq 'Visible' -and $m.Usar -eq 'vi|usar|El C3 rojo|' -and $m.VerTexto -eq 'Ver informe') "En «Tus autos», el que está copiado se puede usar: $($m.Nombre), $($m.KmMio)"; Save-Captura '35e2-usarlo'
    Invoke-Clic $ui.btnCargarVirtual; Wait-Ui 200; $m = @($ui.icElegirMios.ItemsSource); Test-Que ($m.Count -eq 1 -and $m[0].Titulo -eq 'El C3 rojo' -and $m[0].Foto -and -not $ui.txtElegirSinMios.IsVisible) "Para elegir, primero los que copiaste: $($m[0].Titulo), $($m[0].Pie)"; Save-Captura '35e3-elegir'
    [void][McKayCarScan.Historial]::Borrar(@([McKayCarScan.Historial]::Leer())[0].Archivo); [McKayCarScan.Historial]::IncluirVirtuales = $iv
    Invoke-Cargar 'copia' 'El C3 rojo'; Wait-Tarea 60; Wait-Tarea 60; Wait-Ui 300; Test-Que ($Ses.Obd.EsCopia -and $script:Revision.EsCopia -and -not $ui.bxElegirAuto.IsVisible) 'Al tocarlo se carga'
    Show-Pagina 'navAutos'; Wait-Ui 300; Test-Que ($ui.svFotos.IsVisible -and $ui.spAutosTabs.IsVisible) 'En «Autos» siguen las imágenes'; Show-Pagina 'navCopiar'; Wait-Ui 200; Test-Que ($ui.svViAuto.Visibility -eq 'Visible' -and @($ui.icViHistoria.ItemsSource).Count -eq 4) 'Al volver sigue en el mismo auto, con la historia del motor'; Invoke-Clic $ui.btnViOtra; Test-Que ($ui.txtCoMal.Text -like '*lectura guardada abierta*') 'Copiar una copia no se puede'
    Invoke-Clic $ui.btnCoVolver; Show-Virtual 'El C3 rojo'; Invoke-Clic $ui.btnViBorrar; Invoke-Clic $ui.btnViBorrarSi; Wait-Ui 200; Test-Que (-not @([McKayCarScan.AutosCopiados]::Todos()).Count -and $ui.svVirt.IsVisible) 'Se puede borrar'
    Show-Pagina 'navAutos'; $ui.tabVirtuales.IsChecked = $true; Wait-Ui 200; Test-Que ($ui.svVirt.IsVisible) 'Los copiados también están en la pestaña de «Autos»'; $ui.tabFotos.IsChecked = $true; Wait-Ui 300; Test-Que ($ui.svFotos.Visibility -eq 'Visible' -and $ui.dpAutosFiltros.Visibility -eq 'Visible') 'Las imágenes siguen como estaban'; Invoke-Clic $ui.btnDesconectar
    Write-Host '--- El garage y la entrada'
    Test-Que ($ui.gaFondo.HayFondo -and $ui.gaFondo.HayCamioneta) 'Están el garage y la camioneta'
    Test-Que ([McKayCarScan.MedidasAuto]::Cantidad -ge 625) "Medidas de cada auto para pararlo en el piso ($([McKayCarScan.MedidasAuto]::Cantidad))"
    Connect-Virtual 'sano' -EnInicio; Wait-Garage; Test-Que ($ui.navInicio.IsChecked -and $script:Revision.Resultado -eq 'ok' -and $ui.txtIrRevisar.Text -eq 'Ver el resultado') 'En Inicio queda el auto en el garage, con el resumen'; Save-Captura '26-garage-conectado'
    foreach ($n in 'navErrores', 'navOir', 'navPuente', 'navVivo') { Show-Pagina $n; Wait-Ui 150; Test-Que ($ui.gaFondo.Visibility -eq 'Visible' -and $ui.bdLiso.Visibility -eq 'Collapsed' -and $ui.gaFondo.Muestra -eq $ui.gaFondo.Auto.Id) "El mismo garage y el mismo auto: $n" }
    foreach ($n in 'navRevisar', 'navCopiar', 'navHistorial', 'navAutos', 'navPiezas', 'navFama', 'navAjustes') { Show-Pagina $n; Wait-Ui 150; Test-Que ($ui.gaFondo.Visibility -eq 'Hidden' -and $ui.bdLiso.Visibility -eq 'Visible') "Sobre fondo liso: $n" }
    Invoke-Clic $ui.btnDesconectar; Show-Pagina 'navInicio'; Wait-Ui 300; Test-Que ($ui.gaFondo.Muestra -eq 'camioneta' -and $ui.txtConPaso.Text -eq 'Desconectado.') 'Al desconectar vuelve la camioneta'
    foreach ($n in 'navOir', 'navErrores') { Show-Pagina $n; Wait-Ui 100; Test-Que ($ui.gaFondo.Muestra -eq $ui.gaFondo.Auto.Id) "Y en $n sigue el auto que se leyó" }
    Show-Pagina 'navInicio'; Test-Que (Set-Entrada) 'Arranca la entrada'
    Test-Que ($ui.gaFondo.Entrando -and $ui.gdMenu.Opacity -eq 0 -and $ui.bdBarra.Opacity -eq 0 -and $ui.spInicioArriba.Opacity -eq 0 -and $ui.bdSaltear.Visibility -eq 'Visible') 'Al principio está solo el garage'
    $an = $Win.Width; $Win.Width = $an - 40; Update-Garage; Wait-Ui 200; Test-Que ($ui.gaFondo.Entrando -and $ui.gdMenu.Opacity -eq 0) 'Aunque la ventana se acomode al abrir, la entrada sigue'; $Win.Width = $an; Wait-Ui 200
    $script:SinEspera = $true; foreach ($t in 700, 1700, 2750, 3950, 4500) { $ui.gaFondo.Cuadro($t, $true); Wait-Ui 60; Save-Captura "27-entrada-$t" }; $script:SinEspera = $false
    $ui.gaFondo.Saltear(); Test-Que (-not $ui.gaFondo.Entrando -and $ui.gdMenu.Opacity -eq 1 -and $ui.spMarca.Opacity -eq 1 -and $ui.bdBarra.Opacity -eq 1 -and $ui.spInicioArriba.Opacity -eq 1 -and $ui.bdSaltear.Visibility -eq 'Collapsed' -and $ui.pgInicio.VerticalScrollBarVisibility -eq 'Auto' -and @($ui.spInicioTexto.Children | Where-Object { $_.Visibility -eq 'Visible' -and $_.Opacity -ne 1 }).Count -eq 0) 'Al terminar queda la app entera'
    Save-Captura '27-entrada-fin'
    [void](Set-Entrada); $r = [Diagnostics.Stopwatch]::StartNew(); $ui.gaFondo.Andar(); while ($ui.gaFondo.Entrando -and $r.ElapsedMilliseconds -lt 9000) { Wait-Ui 20 }; Test-Que (-not $ui.gaFondo.Entrando -and $ui.gdMenu.Opacity -eq 1 -and $r.ElapsedMilliseconds -lt 7500) "La entrada termina sola ($($ui.gaFondo.ComoFue))"
    foreach ($q in 'clic', 'tecla') {
        [void](Set-Entrada); if ($q -eq 'clic') { $a = New-Object System.Windows.Input.MouseButtonEventArgs([System.Windows.Input.Mouse]::PrimaryDevice, 0, [System.Windows.Input.MouseButton]::Left); $a.RoutedEvent = [System.Windows.UIElement]::MouseLeftButtonDownEvent; $ui.bdSaltear.RaiseEvent($a) }
        else { $a = New-Object System.Windows.Input.KeyEventArgs([System.Windows.Input.Keyboard]::PrimaryDevice, [System.Windows.PresentationSource]::FromVisual($Win), 0, [System.Windows.Input.Key]::Space); $a.RoutedEvent = [System.Windows.UIElement]::PreviewKeyDownEvent; $Win.RaiseEvent($a) }
        Test-Que (-not $ui.gaFondo.Entrando -and $ui.gdMenu.Opacity -eq 1) "Se saltea con: $q"
    }
    Test-Que ((Get-KmTexto ('9' * 60)) -eq '' -and (Get-KmTexto '120.926') -eq '120.926 km' -and (Get-KmTexto 'no sé') -eq '') 'Un número de km imposible no rompe la pantalla de las copias'
    # Elegir qué auto entra. Acá puede haber uno solo: se arma una lista de prueba con dos carpetas iguales
    $dp = Join-Path $env:TEMP 'carscan-entradas'; Remove-Item -LiteralPath $dp -Recurse -Force -ErrorAction SilentlyContinue; $de = [McKayCarScan.Garage]::Entra($AppDir, ''); $antesE = [McKayCarScan.Garage]::Elegido
    foreach ($n in 'uno', 'dos') { [void][IO.Directory]::CreateDirectory("$dp\datos\$n"); Get-ChildItem -LiteralPath $de.Carpeta -File | Copy-Item -Destination "$dp\datos\$n" }
    [IO.File]::WriteAllText("$dp\datos\entradas.tsv", "# prueba`nuno`tEl primero`tdatos\uno`ndos`tEl segundo`tdatos\dos`nfalta`tNo está`tdatos\tres`n")
    Test-Que ((@([McKayCarScan.Garage]::Entradas($dp) | ForEach-Object { $_.Nombre }) -join ', ') -eq 'El primero, El segundo' -and [McKayCarScan.Garage]::Entra($dp, 'dos').Id -eq 'dos' -and [McKayCarScan.Garage]::Entra($dp, 'falta').Id -eq 'uno') 'Se ofrecen solo los autos que están, y si el elegido falta entra el primero'
    Show-Pagina 'navInicio'; Wait-Ui 100; Test-Que ($ui.gaFondo.CambiarEntrada($dp, 'dos') -and [McKayCarScan.Garage]::Elegido -eq 'dos' -and $ui.gaFondo.HayCamioneta -and $ui.gaFondo.Muestra -eq 'camioneta' -and -not $ui.gaFondo.CambiarEntrada($dp, 'falta')) 'Se cambia sin cerrar la app'
    Show-Pagina 'navAjustes'; Wait-Ui 100; $ui.cdEntrada.BringIntoView(); Wait-Ui 200; Save-Captura '11f-entrada'; Test-Que ($ui.btnVerEntrada.IsEnabled -and ($ui.wpEntradas.Visibility -eq 'Visible') -eq ($Entradas.Count -gt 1)) "Está en Ajustes ($($Entradas.Count) para elegir)"
    Invoke-Clic $ui.btnVerEntrada; Wait-Ui 200; Test-Que ($ui.gaFondo.Entrando -and $ui.navInicio.IsChecked) '«Ver cómo entra» la muestra de nuevo'; $ui.gaFondo.Saltear(); Test-Que ($ui.gaFondo.CambiarEntrada($AppDir, $antesE)) 'Y vuelve la de antes'; Remove-Item -LiteralPath $dp -Recurse -Force -ErrorAction SilentlyContinue
    $tenia = Test-Path $SinEntrada; $ui.chkEntrada.IsChecked = $false; Invoke-Clic $ui.chkEntrada; Test-Que (Test-Path $SinEntrada) 'En Ajustes se puede sacar la entrada'
    $ui.chkEntrada.IsChecked = $true; Invoke-Clic $ui.chkEntrada; Test-Que (-not (Test-Path $SinEntrada)) 'Y volver a ponerla'; if ($tenia) { [IO.File]::WriteAllText($SinEntrada, '') }
    if ($env:CARSCAN_ROMPER) { . $env:CARSCAN_ROMPER }
} catch {
    $Fallas.Add("Error inesperado: $($_.Exception.Message) $($_.InvocationInfo.PositionMessage)")
    Write-Host $_
}
$Win.Close()
if ($Fallas.Count) { Write-Host "FALLARON $($Fallas.Count) pruebas:"; $Fallas | ForEach-Object { Write-Host " - $_" }; return }
Write-Host 'Todas las pruebas de la ventana pasaron.'
$SalePruebas = 0

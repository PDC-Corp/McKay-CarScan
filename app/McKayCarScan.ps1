#requires -version 5.1
<#
    MCKAY CARSCAN - aplicación principal
    ------------------------------------
    Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE).
    Escáner OBD2 para Windows pensado para revisar autos usados antes de comprarlos.
    La ventana está hecha en WPF (como McKay System) y la parte que habla con el auto
    está en C# (carpeta core), que se compila la primera vez y queda guardada.

    -Prueba: abre la ventana, la recorre entera con autos virtuales, saca capturas
             y sale con código 0 si todo anduvo (lo usan las pruebas automáticas).
#>
param([switch]$Prueba)

$AppDir = $PSScriptRoot
$Version = (Get-Content (Join-Path $AppDir 'version.txt') -Raw -Encoding UTF8).Trim()
$Datos = Join-Path $env:LOCALAPPDATA 'McKayCarScan'
New-Item -ItemType Directory -Path $Datos -Force | Out-Null
Add-Type -AssemblyName PresentationFramework, PresentationCore, WindowsBase, System.Xaml, System.Windows.Forms, System.IO.Compression

# --- Motor en C#: se compila una sola vez por versión y queda en %LOCALAPPDATA%\McKayCarScan\cache --------
function Import-Motor {
    if ('McKayCarScan.Sesion' -as [type]) { return }
    $fuentes = @(Get-ChildItem (Join-Path $AppDir 'core') -Filter '*.cs' | Sort-Object Name)
    $sha = [Security.Cryptography.SHA256]::Create()
    $sb = New-Object System.Text.StringBuilder
    foreach ($f in $fuentes) { [void]$sb.Append([IO.File]::ReadAllText($f.FullName)) }
    $hash = ([BitConverter]::ToString($sha.ComputeHash([Text.Encoding]::UTF8.GetBytes($sb.ToString()))) -replace '-', '').Substring(0, 16)
    $cache = Join-Path $Datos 'cache'
    New-Item -ItemType Directory -Path $cache -Force | Out-Null
    $dll = Join-Path $cache "motor-$hash.dll"
    if (-not (Test-Path $dll)) {
        Get-ChildItem $cache -Filter 'motor-*.dll' -ErrorAction SilentlyContinue | Remove-Item -Force -ErrorAction SilentlyContinue
        # Los dibujos usan WPF: se le pasan al compilador las librerías de WPF que ya cargó la app
        $refs = @('System.dll', [System.Windows.Window].Assembly.Location, [System.Windows.Media.Brush].Assembly.Location, [System.Windows.DependencyObject].Assembly.Location, [System.Xaml.XamlSchemaContext].Assembly.Location, [System.IO.Compression.ZipArchive].Assembly.Location)
        Add-Type -Path $fuentes.FullName -OutputAssembly $dll -OutputType Library -ReferencedAssemblies $refs -IgnoreWarnings -ErrorAction Stop
    }
    Add-Type -Path $dll
}
Import-Motor
[void][McKayCarScan.BarraDeTareas]::Identificar()      # antes de abrir la ventana: así la barra de tareas no muestra PowerShell
[McKayCarScan.CodigosDb]::Cargar((Join-Path $AppDir 'datos'))
[McKayCarScan.Dibujos]::Carpeta = Join-Path $AppDir 'datos\dibujos'
[McKayCarScan.Modelos]::Cargar((Join-Path $AppDir 'datos'))
[McKayCarScan.Imagenes]::Cargar((Join-Path $AppDir 'datos'))
[McKayCarScan.ModulosDb]::Cargar((Join-Path $AppDir 'datos'))
[McKayCarScan.Fichas]::Cargar((Join-Path $AppDir 'datos'))
[McKayCarScan.Piezas]::Cargar((Join-Path $AppDir 'datos')); [McKayCarScan.Muestrario]::Cargar((Join-Path $AppDir 'datos')); [McKayCarScan.MalaFama]::Cargar((Join-Path $AppDir 'datos')); [McKayCarScan.Avisos]::Cargar((Join-Path $AppDir 'datos'))

# --- Colores: vidriera oscura (fondo casi negro, tarjetas apenas más claras) ---------------------------------
# Verde = bien · ámbar = revisar · rojo = problema · gris = info; el azul es solo para botones y lo seleccionado.
$Pal = @{
    BG = '#0B0F12'; SUR = '#0B0F12'; SRF = '#151A1F'; INK = '#EEF2F5'; INK2 = '#CBD3DA'; MUTE = '#A3AEB8'; SOFT = '#8D98A3'
    LINE = '#232B33'; LINE2 = '#1F262D'; HOV = '#1D242B'; BORD = '#3A444E'; BTNH = '#212932'; NAVH = '#141A1F'; NAVP = '#1C242C'
    ACC = '#4A9BE8'; ACCH = '#66ADF0'; ACCP = '#3A82CC'; ACCT = '#12222F'; ACCB = '#27506F'
    OK = '#3CC48E'; OKT = '#14251F'; WARN = '#E5A84A'; WARNT = '#2E2517'; BAD = '#F2756A'; BADT = '#3A2023'; GRAYT = '#212932'
    INFO = '#A9B4C0'; INFOT = '#1F262D'
    TRACK = '#252D35'; CHK = '#6A7581'; THUMB = '#36414B'; THUMBH = '#4A5661'; ROWH = '#1A2026'; CHIP = '#212932'
    SHD = '#000000'; BARRA = '#0B0F12'
}
$Nivel = @{
    problema = @{ Fondo = $Pal.BADT; Tinta = $Pal.BAD; Icono = [string][char]0xEA39 }
    atencion = @{ Fondo = $Pal.WARNT; Tinta = $Pal.WARN; Icono = [string][char]0xE7BA }
    ok       = @{ Fondo = $Pal.OKT; Tinta = $Pal.OK; Icono = [string][char]0xE73E }
    info     = @{ Fondo = $Pal.INFOT; Tinta = $Pal.INFO; Icono = [string][char]0xE946 }
}
function Get-Nivel([string]$n) { if ($Nivel.ContainsKey($n)) { $Nivel[$n] } else { $Nivel.info } }
function New-Pincel([string]$hex) { New-Object System.Windows.Media.SolidColorBrush ([System.Windows.Media.ColorConverter]::ConvertFromString($hex)) }

# --- Ventana -----------------------------------------------------------------------------------------------
$xaml = [IO.File]::ReadAllText((Join-Path $AppDir 'ui\Ventana.xaml'), [Text.Encoding]::UTF8)
$xaml = $xaml.Replace('{{ESTILOS}}', [IO.File]::ReadAllText((Join-Path $AppDir 'ui\Estilos.xaml'), [Text.Encoding]::UTF8))
foreach ($k in $Pal.Keys) { $xaml = $xaml.Replace("{{$k}}", $Pal[$k]) }
$Win = [Windows.Markup.XamlReader]::Parse($xaml)
$ui = @{}
foreach ($m in [regex]::Matches($xaml, 'x:Name="([^"]+)"')) { $n = $m.Groups[1].Value; if (-not $ui.ContainsKey($n)) { $ui[$n] = $Win.FindName($n) } }

function Get-Imagen([string]$Ruta) { [System.Windows.Media.Imaging.BitmapFrame]::Create((New-Object System.Uri($Ruta)), [System.Windows.Media.Imaging.BitmapCreateOptions]::None, [System.Windows.Media.Imaging.BitmapCacheOption]::OnLoad) }
try {
    $ico = Join-Path $AppDir 'McKayCarScan.ico'
    if (Test-Path $ico) { $Win.Icon = Get-Imagen $ico }
    $logo = Join-Path $AppDir 'logo.png'
    if (Test-Path $logo) { $ui.imgLogoBarra.Source = Get-Imagen $logo }
} catch {}
# Si se ancla a la barra de tareas, que abra «McKay CarScan.exe» y no PowerShell
$ExeApp = Join-Path $AppDir 'McKay CarScan.exe'
$Win.Add_SourceInitialized({ if (Test-Path $ExeApp) { [void][McKayCarScan.BarraDeTareas]::Poner((New-Object System.Windows.Interop.WindowInteropHelper $Win).Handle, $ExeApp) } })
# Auto de la pantalla de inicio: se esconde si la ventana es angosta
function Set-FotoInicio([string]$Id) {
    $f = [McKayCarScan.Imagenes]::Foto($Id)
    if (-not $f) { return }
    $br = New-Object System.Windows.Media.ImageBrush $f; $br.Stretch = 'UniformToFill'
    [System.Windows.Media.RenderOptions]::SetBitmapScalingMode($br, 'HighQuality')
    $ui.imgInicio.Background = $br
}
$InicioTitulo = $ui.txtInicioTitulo.Text; $InicioTexto = $ui.txtInicioTexto.Text
Set-FotoInicio 'pickup-mediana-doble'
function Update-Portada {
    if ($ui.pgInicio.ActualWidth -le 0) { return }      # la pantalla está escondida: no se sabe cuánto lugar hay
    $con = $ui.pgInicio.ActualWidth -ge 750
    $ui.imgInicio.Visibility = if ($con) { 'Visible' } else { 'Collapsed' }
    # Con poco lugar el texto se angosta, para no quedar arriba del auto (que empieza un poco después del borde de la imagen)
    $ui.spInicioTexto.MaxWidth = if ($con) { [Math]::Max(240, [Math]::Min(350, $ui.pgInicio.ActualWidth - 56 - $ui.imgInicio.ActualWidth)) } else { 520 }
}
$ui.pgInicio.Add_SizeChanged({ Update-Portada })
# La foto conserva su forma aunque el cartel crezca: así nunca sale cortada
$ui.imgInicio.Add_SizeChanged({ param($s, $e) if ($e.HeightChanged) { $ui.imgInicio.Width = [Math]::Min(460, $ui.imgInicio.ActualHeight * 16 / 9) }; Update-Portada })

$es = New-Object System.Globalization.CultureInfo('es-AR')
$ui.txtFechaHoy.Text = (Get-Date).ToString("dddd d 'de' MMMM", $es)
$ui.txtVersion.Text = "Versión $Version · Base de códigos: $([McKayCarScan.CodigosDb]::Cantidad.ToString('N0', $es)) códigos en español ($([McKayCarScan.CodigosDb]::ConDetalle) con explicación completa) y $([McKayCarScan.CodigosDb]::CantidadDeMarca) propios de marcas · Datos en $Datos"

[McKayCarScan.Registrador]::Version = $Version
$Ses = New-Object McKayCarScan.Sesion
$script:Tarea = $null        # la tarea que está corriendo (conectar, revisar o leer errores)
$script:TareaVivo = $null    # los datos en vivo
$script:TareaManejo = $null  # la prueba de manejo que se está grabando
$script:Revision = $null
$script:CodigosLeidos = @()

# --- Barra de título ----------------------------------------------------------------------------------------
$ui.btnMin.Add_Click({ $Win.WindowState = 'Minimized' })
$ui.btnMax.Add_Click({ if ($Win.WindowState -eq 'Maximized') { $Win.WindowState = 'Normal' } else { $Win.WindowState = 'Maximized' } })
$ui.btnCerrar.Add_Click({ $Win.Close() })
$Win.Add_StateChanged({
    $ui.txtMaxIco.Text = if ($Win.WindowState -eq 'Maximized') { [string][char]0xE923 } else { [string][char]0xE922 }
    # Maximizada con WindowChrome se sale unos píxeles de la pantalla: se compensa con un margen
    $Win.Content.Margin = if ($Win.WindowState -eq 'Maximized') { '7' } else { '0' }
})

# --- Menú lateral -------------------------------------------------------------------------------------------
$Paginas = 'pgInicio', 'pgRevisar', 'pgErrores', 'pgKm', 'pgCompu', 'pgVivo', 'pgInfo', 'pgHistorial', 'pgAutos', 'pgPiezas', 'pgFama', 'pgAjustes'
$Navs = 'navInicio', 'navRevisar', 'navErrores', 'navKm', 'navCompu', 'navVivo', 'navInfo', 'navHistorial', 'navAutos', 'navPiezas', 'navFama', 'navAjustes'
foreach ($n in $Navs) {
    $ui[$n].Add_Checked({
        param($s)
        foreach ($p in $Paginas) { $ui[$p].Visibility = if ($p -eq $s.Tag) { 'Visible' } else { 'Collapsed' } }
        switch ($s.Tag) {
            'pgInicio' { if ($ui.btnRegistroMostrar.Visibility -eq 'Visible' -and $Ses.Registrador.HayNuevo) { Reset-TarjetaRegistro }; Update-Ultimos }
            'pgKm' { Show-Km $script:Revision }
            'pgCompu' { Show-Compu $script:Revision }
            'pgHistorial' { Update-Historial }
            'pgPiezas' { if (-not $ui.icMuestra.ItemsSource) { Update-Muestra } }
            'pgFama' { if (-not $ui.icFama.ItemsSource) { Update-Fama } }
            'pgAutos' { if (-not $ui.icAutos.ItemsSource -and -not $script:ArcaLista) { Update-PestanaAutos } }
            'pgVivo' { Update-ListaVivo }
            'pgAjustes' { if ($ui.spRegTexto.Visibility -eq 'Visible') { $ui.txtRegistro.Text = $Ses.Registro(); $ui.txtRegistro.ScrollToEnd() } }
        }
    })
}
function Show-Pagina([string]$Nav) { $ui[$Nav].IsChecked = $true }
$ui.btnEstadoAuto.Add_Click({ Show-Pagina 'navInicio' })
# Botones que están adentro de las listas: su Tag dice qué hacen («ir|navKm» lleva a una pantalla; si no, es una ficha de origen o una página)
$Win.AddHandler([System.Windows.Controls.Primitives.ButtonBase]::ClickEvent, [System.Windows.RoutedEventHandler] {
    param($s, $e)
    $q = $e.OriginalSource
    if ($q -isnot [System.Windows.Controls.Button] -or $q -is [System.Windows.Controls.Primitives.ToggleButton] -or $q.Tag -isnot [string] -or -not $q.Tag) { return }
    if ($q.Tag.StartsWith('ir|')) { Show-Pagina $q.Tag.Substring(3) } elseif ($q.Tag.StartsWith('pieza|')) { Show-PiezaGrande $q.Tag.Substring(6) } elseif ($q.Tag.StartsWith('fama|')) { if (-not $ui.navFama.IsChecked) { $id = $q.Tag.Substring(5); Show-Pagina 'navFama'; Show-FamaGrande $id; Set-VolverAlAuto $true } else { Show-FamaGrande $q.Tag.Substring(5) } } elseif ($q.Tag.StartsWith('codigo|')) { Show-CodigoDeLaRevision $q.Tag.Substring(7) } elseif ($q.Tag -match '^https://') { Start-Process $q.Tag } else { Show-Ficha $q.Tag }
})
# --- ¿De dónde sale? -----------------------------------------------------------------------------------------
$TintaCerteza = @{ seguro = $Pal.OK; probable = '#8FC1F2'; dudoso = $Pal.WARN; sindato = $Pal.MUTE }
$FondoCerteza = @{ seguro = $Pal.OKT; probable = $Pal.ACCT; dudoso = $Pal.WARNT; sindato = $Pal.INFOT }
function Show-Ficha([string]$Id) {
    $f = [McKayCarScan.Fichas]::De($Id)
    $ui.txtFichaTitulo.Text = $f.Titulo
    $ui.txtFichaCerteza.Text = $f.CertezaTexto; $ui.txtFichaCerteza.Foreground = New-Pincel $TintaCerteza[$f.Certeza]
    $ui.bxFichaCerteza.Background = New-Pincel $FondoCerteza[$f.Certeza]
    $ui.txtFichaPorque.Text = $f.Porque
    $ui.icFichaFuentes.ItemsSource = @(foreach ($x in $f.Fuentes) {
        $c = @($(if ($x.Fecha) { "Leído el $(([datetime]$x.Fecha).ToString('dd/MM/yyyy'))" }), $(if ($x.Version) { "versión $($x.Version)" }), $x.Licencia) | Where-Object { $_ }
        [pscustomobject]@{ Nombre = $x.Nombre; Que = $x.Que; Cuando = $c -join ' · '; Enlace = $x.Enlace }
    })
    $ui.txtFichaId.Text = "Ficha $($f.Id)"
    $ui.bxFicha.Visibility = 'Visible'
}
$ui.btnFichaCerrar.Add_Click({ $ui.bxFicha.Visibility = 'Collapsed' })
$ui.bxFicha.Add_MouseLeftButtonDown({ param($s, $e) if ([object]::ReferenceEquals($e.OriginalSource, $ui.bxFicha)) { $ui.bxFicha.Visibility = 'Collapsed' } })

# --- Tareas en segundo plano: un reloj pregunta cómo van y actualiza la ventana ------------------------------
function Start-Tarea { param($Tarea, $TxtPaso, $Barra, [scriptblock]$AlTerminar)
    $script:Tarea = @{ T = $Tarea; Paso = $TxtPaso; Barra = $Barra; Fin = $AlTerminar }
    $Barra.Visibility = 'Visible'; $Barra.Value = 0
    Set-Ocupado $true
}
function Set-Ocupado([bool]$Si) {
    foreach ($b in 'btnConectar', 'btnRevisar', 'btnLeerErrores', 'btnDesconectar', 'btnVivo', 'btnGrabar', 'btnElegirModelo', 'btnAirbag', 'btnOtroAuto', 'btnBatEmpezar') { $ui[$b].IsEnabled = -not $Si -and (-not $script:TareaManejo -or $b -eq 'btnGrabar') }
}
$Reloj = New-Object System.Windows.Threading.DispatcherTimer
$Reloj.Interval = [TimeSpan]::FromMilliseconds(120)
$Reloj.Add_Tick({
    $t = $script:Tarea
    if (-not $t) { return }
    $t.Paso.Text = $t.T.Paso
    if ($t.Lectura -and $Ses.Obd -and $Ses.Obd.Calidad -and -not [object]::ReferenceEquals($Ses.Obd.Calidad, $t.Anterior)) { Show-Lectura $Ses.Obd.Calidad; if (-not $t.T.Terminada) { Show-Leyendo $Ses.Obd.Calidad } }
    $t.Barra.Value = $t.T.Porcentaje
    if ($t.Bateria) { Show-BateriaMidiendo $t.T }
    if ($t.T.Terminada) {
        $script:Tarea = $null
        $t.Barra.Visibility = 'Collapsed'
        if ($t.Lectura) { Hide-Leyendo }
        Set-Ocupado $false
        try { & $t.Fin $t.T } catch { $t.Paso.Text = "Algo falló al mostrar el resultado: $($_.Exception.Message)" }
    }
})
$Reloj.Start()

# --- Inicio y conexión --------------------------------------------------------------------------------------
[void]$ui.cbBaudios.Items.Add('Automática')
foreach ($b in 115200, 38400, 500000, 9600, 230400, 57600) { [void]$ui.cbBaudios.Items.Add("$b bps") }
$ui.cbBaudios.SelectedIndex = 0
function Update-Puertos {
    $ui.cbPuerto.Items.Clear()
    foreach ($p in [McKayCarScan.Sesion]::Puertos()) {
        $it = New-Object System.Windows.Controls.ComboBoxItem; $it.Content = $p.Texto; $it.Tag = $p.Nombre; [void]$ui.cbPuerto.Items.Add($it)
    }
    if ($ui.cbPuerto.Items.Count -gt 0) { $ui.cbPuerto.SelectedIndex = 0 }
}
Update-Puertos
foreach ($a in [McKayCarScan.AutoVirtual]::Lista) {
    $item = New-Object System.Windows.Controls.ComboBoxItem
    $item.Content = $a[1]; $item.Tag = $a[0]
    [void]$ui.cbVirtual.Items.Add($item)
}
$ui.cbVirtual.SelectedIndex = 0
$ui.btnRefrescarPuertos.Add_Click({ Update-Puertos })
$cambioModo = {
    $ui.spPuerto.Visibility = if ($ui.rbPuerto.IsChecked) { 'Visible' } else { 'Collapsed' }
    $ui.spWifi.Visibility = if ($ui.rbWifi.IsChecked) { 'Visible' } else { 'Collapsed' }
    $ui.spVirtual.Visibility = if ($ui.rbVirtual.IsChecked) { 'Visible' } else { 'Collapsed' }
    $ui.spRegistro.Visibility = if ($ui.rbRegistro.IsChecked) { 'Visible' } else { 'Collapsed' }
}
foreach ($r in 'rbAuto', 'rbPuerto', 'rbWifi', 'rbVirtual', 'rbRegistro') { $ui[$r].Add_Checked($cambioModo) }

function Update-EstadoAuto {
    $o = $Ses.Obd
    if ($o -and $o.Conectado) {
        $nombre = if ($script:Revision -and $script:Revision.Auto.Reconocido) { $script:Revision.Auto.Titulo } elseif ($script:Revision -and $script:Revision.Marca) { "$($script:Revision.Marca) $($script:Revision.AnioModelo)".Trim() } else { 'Auto conectado' }
        $ui.txtAutoNombre.Text = $nombre
        if ($o.EsVirtual) {
            if ($o.EsRegistro -and $nombre -eq 'Auto conectado') { $ui.txtAutoNombre.Text = 'Registro guardado' }
            $ui.txtAutoSub.Text = if ($o.EsRegistro -and $o.EsSimulado) { 'Es de un auto virtual' } elseif ($o.EsRegistro) { 'No es en vivo' } else { 'Auto virtual (no es real)' }
            $ui.txtModoPrueba.Text = if ($o.EsRegistro -and $o.EsSimulado) { 'REGISTRO DE AUTO VIRTUAL' } elseif ($o.EsRegistro) { 'REGISTRO GUARDADO' } else { 'AUTO VIRTUAL (prueba)' }
            $ui.txtConVirtual.Text = if ($o.EsRegistro -and $o.EsSimulado) { 'Es el registro guardado de un auto virtual: los datos son simulados.' } elseif ($o.EsRegistro) { 'Es la repetición de un registro guardado: los datos son de cuando se grabó, no de ahora.' } else { 'Es un auto virtual: sirve para probar la app, los datos son simulados. Para un auto de verdad elegí USB, el puerto o WiFi.' }
            $ui.bdAutoIco.Background = New-Pincel $Pal.WARNT
            $ui.txtAutoIco.Foreground = New-Pincel $Pal.WARN
        } else {
            $ui.txtAutoSub.Text = $o.Elm.Canal.Descripcion
            $ui.bdAutoIco.Background = New-Pincel $Pal.OKT
            $ui.txtAutoIco.Foreground = New-Pincel $Pal.OK
        }
        $ui.txtConTitulo.Text = if ($o.EsRegistro) { 'Registro abierto' } else { 'Conectado con el auto' }
        $ui.bxModoPrueba.Visibility = if ($o.EsVirtual) { 'Visible' } else { 'Collapsed' }
        $ui.txtConVirtual.Visibility = if ($o.EsVirtual) { 'Visible' } else { 'Collapsed' }
        $ui.txtConAviso.Text = $o.AvisoAdaptador
        $ui.txtConAviso.Visibility = if ($o.AvisoAdaptador) { 'Visible' } else { 'Collapsed' }
        $ui.bxConectado.Visibility = 'Visible'
        $ui.btnDesconectar.Visibility = 'Visible'
        # Con el auto conectado, Inicio es un resumen: lo de conectar queda guardado hasta que se pida
        $ui.cdConexion.Visibility = if ($script:OtroAuto) { 'Visible' } else { 'Collapsed' }
        $ui.cdAntes.Visibility = 'Collapsed'; $ui.txtInicioLee.Visibility = 'Collapsed'; $ui.wpInicioBotones.Visibility = 'Visible'
        $rvI = $script:Revision
        $ui.bxInicioRes.Visibility = if ($rvI) { 'Visible' } else { 'Collapsed' }
        $ui.icInicioCuadros.Visibility = if ($rvI) { 'Visible' } else { 'Collapsed' }
        if ($rvI) { $nI = Get-Nivel $rvI.Resultado; $ui.bxInicioRes.Background = New-Pincel $nI.Fondo; $ui.txtInicioRes.Foreground = New-Pincel $nI.Tinta; $ui.txtInicioResIco.Foreground = New-Pincel $nI.Tinta; $ui.txtInicioResIco.Text = $nI.Icono; $ui.txtInicioRes.Text = $rvI.ResultadoTexto; $ui.icInicioCuadros.ItemsSource = Get-Cuadros $rvI }
        $ui.txtAdaptador.Text = "Adaptador: $(if ($o.EsVirtual) { 'ninguno, es una prueba.' } elseif ($o.AvisoAdaptador) { $o.AvisoAdaptador } else { 'contesta bien.' })"
        $mods = @($o.NombreEcu.GetEnumerator() | ForEach-Object { "$($_.Value) ($($_.Key))" }) -join ', '
        $chip = if ($o.Chip) { $o.Chip } else { $o.Elm.Version }
        $ui.txtInicioTitulo.Text = if ($o.EsRegistro) { 'Registro abierto' } elseif ($script:Revision -and $script:Revision.Auto.Reconocido) { $script:Revision.Auto.Titulo } else { 'Auto conectado' }
        $ui.txtInicioTexto.Text = if ($o.EsRegistro) { 'Es un registro guardado: el auto no está enchufado.' } elseif ($script:Revision) { "Revisado a las $($script:Revision.Fecha.ToString('HH:mm')).$(if ($script:Revision.Patente) { " Patente $($script:Revision.Patente)." })" } else { 'El auto está conectado.' }
        if ($script:Revision -and $script:Revision.Auto.Reconocido) { Set-FotoInicio (Get-Forma $script:Revision) }
        $ui.txtConDetalle.Text = "Adaptador: $($o.Elm.Canal.Descripcion) · $chip`nProtocolo: $($o.Elm.ProtocoloTexto)`nComputadoras que contestaron: $mods`nBatería: $($o.Voltaje)"
    } else {
        $ui.txtInicioTitulo.Text = $InicioTitulo; $ui.txtInicioTexto.Text = $InicioTexto; Set-FotoInicio 'pickup-mediana-doble'
        $ui.txtAutoNombre.Text = 'Sin conectar'
        $ui.txtAutoSub.Text = 'Enchufá el adaptador'
        $ui.bdAutoIco.Background = New-Pincel $Pal.GRAYT
        $ui.txtAutoIco.Foreground = New-Pincel $Pal.MUTE
        $script:OtroAuto = $false
        $ui.cdConexion.Visibility = 'Visible'; $ui.cdAntes.Visibility = 'Visible'; $ui.txtInicioLee.Visibility = 'Visible'
        foreach ($x in 'wpInicioBotones', 'bxInicioRes', 'icInicioCuadros') { $ui[$x].Visibility = 'Collapsed' }
        $ui.txtAdaptador.Text = 'Adaptador: no hay ninguno conectado.'
        $ui.bxConectado.Visibility = 'Collapsed'
        $ui.btnDesconectar.Visibility = 'Collapsed'
        $ui.bxModoPrueba.Visibility = 'Collapsed'
    }
}

$script:OtroAuto = $false
$ui.btnOtroAuto.Add_Click({ $script:OtroAuto = $true; $ui.cdConexion.Visibility = 'Visible'; $ui.cdConexion.BringIntoView() })
$ui.btnConTecnico.Add_Click({ $si = $ui.txtConDetalle.Visibility -eq 'Collapsed'; $ui.txtConDetalle.Visibility = if ($si) { 'Visible' } else { 'Collapsed' }; $ui.btnConTecnico.Content = if ($si) { 'Ocultar lo técnico' } else { 'Ver lo técnico' } })
$ui.btnConectar.Add_Click({
    Stop-Vivo
    $script:OtroAuto = $false
    $ui.bxConError.Visibility = 'Collapsed'
    if ($ui.rbRegistro.IsChecked) {
        if (-not $script:RegistroElegido) { $ui.txtConError.Text = 'Primero elegí el archivo del registro.'; $ui.bxConError.Visibility = 'Visible'; return }
        $modo = 'registro'; $destino = $script:RegistroElegido
    }
    elseif ($ui.rbVirtual.IsChecked) { $modo = 'virtual'; $destino = [string]$ui.cbVirtual.SelectedItem.Tag }
    elseif ($ui.rbWifi.IsChecked) { $modo = 'wifi'; $destino = $ui.txtWifi.Text }
    elseif ($ui.rbPuerto.IsChecked) {
        if (-not $ui.cbPuerto.SelectedItem) { $ui.txtConError.Text = 'No hay puertos COM. Enchufá el adaptador y tocá «Actualizar la lista».'; $ui.bxConError.Visibility = 'Visible'; return }
        $modo = 'serie'; $destino = "$($ui.cbPuerto.SelectedItem.Tag)@$(([string]$ui.cbBaudios.SelectedItem) -replace '\D', '')"
    }
    else { $modo = 'serie'; $destino = '' }
    $script:Revision = $null
    Clear-Auto
    Show-Lectura $null; $ui.txtRevPaso.Text = ''; $ui.bxRevError.Visibility = 'Collapsed'
    Update-EstadoAuto
    Start-Tarea ($Ses.Conectar($modo, $destino)) $ui.txtConPaso $ui.pbCon {
        param($t)
        if ($t.Error) {
            $ui.txtConPaso.Text = ''
            $ui.txtConError.Text = $t.Error
            $ui.bxConError.Visibility = 'Visible'
        } else {
            $ui.txtConPaso.Text = 'Conectado.'
        }
        Update-EstadoAuto
        Reset-TarjetaRegistro
        # Conectar y revisar es un solo paso: el resultado aparece solo
        if (-not $t.Error) { Show-Pagina 'navRevisar'; Start-Revision }
    }
})
$ui.btnDesconectar.Add_Click({ Stop-Vivo; $Ses.Desconectar(); $ui.txtConPaso.Text = 'Desconectado.'; Update-EstadoAuto; Update-BotonesRevision })
$ui.btnIrRevisar.Add_Click({ Show-Pagina 'navRevisar' })

# --- Registro para revisar: guardar toda la conversación con el adaptador, o abrir una guardada --------------
$script:RegistroElegido = ''
$script:RegistroGuardado = ''
$script:CarpetaRegistros = [Environment]::GetFolderPath('Desktop')
$TextoRegistro = $ui.txtRegistroEstado.Text
function Reset-TarjetaRegistro {
    $ui.bxRegistro.Visibility = if ($Ses.Registrador.Vacio -or ($Ses.Obd -and $Ses.Obd.EsRegistro)) { 'Collapsed' } else { 'Visible' }
    $ui.txtRegistroEstado.Text = $TextoRegistro
    $ui.btnRegistroMostrar.Visibility = 'Collapsed'
}
function Set-RegistroElegido([string]$Ruta) {
    $script:RegistroElegido = $Ruta
    $ui.txtRegistroElegido.Text = [IO.Path]::GetFileName($Ruta)
}
function Show-Dialogo($Dialogo) { $Dialogo.ShowDialog($Win) }
$ui.btnElegirRegistro.Add_Click({
    $d = New-Object Microsoft.Win32.OpenFileDialog
    $d.Title = 'Elegí el registro'; $d.Filter = 'Registros de McKay CarScan (*.txt)|*.txt'; $d.InitialDirectory = $script:CarpetaRegistros
    if (Show-Dialogo $d) { Set-RegistroElegido $d.FileName }
})
$ui.btnRegistroGuardar.Add_Click({
    try {
        $script:RegistroGuardado = $Ses.GuardarRegistro($script:CarpetaRegistros)
        $ui.txtRegistroEstado.Text = "Listo, quedó en el Escritorio: $([IO.Path]::GetFileName($script:RegistroGuardado))"
        $ui.btnRegistroMostrar.Visibility = 'Visible'
    } catch {
        $m = $_.Exception; while ($m.InnerException) { $m = $m.InnerException }
        $ui.txtRegistroEstado.Text = "No se pudo guardar: $($m.Message)"
        $ui.btnRegistroMostrar.Visibility = 'Collapsed'
    }
})
$ui.btnRegistroMostrar.Add_Click({ if (Test-Path -LiteralPath $script:RegistroGuardado) { Start-Process explorer.exe "/select,`"$($script:RegistroGuardado)`"" } })

# --- Qué tan confiable fue la lectura ------------------------------------------------------------------------
$script:LecturaFirma = ''
$script:LecturaAbierta = $true
$IconoPaso = @{ ok = [string][char]0xE73E; dudoso = [string][char]0xE7BA; fallo = [string][char]0xE711; noinforma = [string][char]0xE738; encurso = [string][char]0xE768; pendiente = [string][char]0xE712 }
$TintaPaso = @{ ok = $Pal.OK; dudoso = $Pal.WARN; fallo = $Pal.BAD; noinforma = $Pal.MUTE; encurso = $Pal.ACC; pendiente = $Pal.SOFT }
function Show-Lectura($q) {
    if (-not $q) { $ui.bxLectura.Visibility = 'Collapsed'; $script:LecturaFirma = ''; return }
    $pasos = @($q.Ordenados)
    $firma = "$($q.Nivel)|$($q.Corte)|$($script:LecturaAbierta)|" + (@($pasos | ForEach-Object { "$($_.Id)=$($_.Estado)$($_.Detalle)" }) -join ';')
    if ($firma -eq $script:LecturaFirma) { return }
    $script:LecturaFirma = $firma
    $n = Get-Nivel $q.Nivel
    $ui.bxLectura.Visibility = 'Visible'
    $ui.bdLectura.Background = New-Pincel $n.Fondo
    $ui.txtLecturaIco.Text = $n.Icono; $ui.txtLecturaIco.Foreground = New-Pincel $n.Tinta
    $ui.txtLecturaTitulo.Text = $q.Titulo; $ui.txtLecturaTitulo.Foreground = New-Pincel $n.Tinta
    $ui.txtLecturaTexto.Text = $q.Texto
    $ui.txtLecturaHacer.Text = "Qué hacer: $($q.QueHacer)"
    $ui.txtLecturaHacer.Visibility = if ($q.QueHacer) { 'Visible' } else { 'Collapsed' }
    $ui.icLectura.ItemsSource = @(foreach ($p in $pasos) {
        $mal = $p.Estado -eq 'fallo' -or $p.Estado -eq 'dudoso'
        [pscustomobject]@{ Icono = $IconoPaso[$p.Estado]; Tinta = $TintaPaso[$p.Estado]; Letra = $(if ($p.Estado -in 'noinforma', 'pendiente') { $Pal.MUTE } else { $Pal.INK })
            Nombre = $(if ($mal -and $p.Importante) { "Importante · $($p.Nombre)" } else { $p.Nombre }); Detalle = $(if ($p.Detalle) { ": $($p.Detalle)" } else { '' }) }
    })
    $ui.icLectura.Visibility = if ($script:LecturaAbierta) { 'Visible' } else { 'Collapsed' }
    $ui.btnLecturaDetalle.Content = if ($script:LecturaAbierta) { 'Ocultar el detalle' } else { 'Ver el detalle' }
    $ui.btnLecturaDetalle.Visibility = if ($q.Terminada) { 'Visible' } else { 'Collapsed' }
}
$ui.btnLecturaDetalle.Add_Click({ $script:LecturaAbierta = -not $script:LecturaAbierta; if ($script:LecturaActual) { Show-Lectura $script:LecturaActual } })
# Mientras lee: el auto con las partes que ya contestaron. Apenas llega el chasis, se muestra qué auto es
$script:LeyendoFirma = ''; $script:LeyendoVin = ''; $script:LeyendoForma = ''
function Show-Leyendo($q) {
    $zonas = [McKayCarScan.Resumen]::ZonasLeyendo($q)
    $vin = [string]$Ses.Obd.VinLeido
    if ($ui.spLeyendo.Visibility -ne 'Visible') { $ui.spLeyendo.Visibility = 'Visible'; $script:LeyendoFirma = ''; $script:LeyendoVin = '-'; Set-Orden 'leyendo' }
    if ($vin -ne $script:LeyendoVin) {
        $script:LeyendoVin = $vin
        $a = if ($vin.Length -eq 17) { [McKayCarScan.Modelos]::Reconocer($vin, '', [McKayCarScan.Vin]::Fabricante($vin), [McKayCarScan.Vin]::Anio($vin), '', 0) } else { New-Object McKayCarScan.AutoReconocido }
        $script:LeyendoForma = [McKayCarScan.Imagenes]::De($a, 'auto')
        $ui.txtLeyendoAuto.Text = if ($a.Reconocido -or $a.Marca) { $a.Titulo } else { 'Viendo qué auto es...' }
    }
    $firma = "$($script:LeyendoForma)|" + (@($zonas | ForEach-Object { "$($_.Id)$($_.Nivel)" }) -join ',')
    if ($firma -eq $script:LeyendoFirma) { return }
    $script:LeyendoFirma = $firma
    $ui.ccLeyendo.Content = [McKayCarScan.Dibujos]::Auto($script:LeyendoForma, $zonas, $(if ($ui.bxLectura.ActualWidth -lt 1000) { 1.5 } else { 1.1 }))
    Set-AnchoLeyendo
}
function Set-AnchoLeyendo {
    $w = $ui.bxLectura.ActualWidth
    if ($w -lt 50 -or $ui.spLeyendo.Visibility -ne 'Visible') { return }
    $ui.colLeyendo.Width = New-Object System.Windows.GridLength ([Math]::Floor([Math]::Min($w * 0.6, 760)))
    $ui.ccLeyendo.Height = ([Math]::Min($w * 0.6, 760) - 40) * 0.5625
}
$ui.bxLectura.Add_SizeChanged({ Set-AnchoLeyendo })
function Hide-Leyendo {
    $ui.spLeyendo.Visibility = 'Collapsed'; $ui.ccLeyendo.Content = $null; $ui.colLeyendo.Width = '0'
    Set-Orden $(if ($script:Revision -or ($Ses.Ultima)) { 'resultado' } else { 'vacio' })
}
# El orden de la pantalla: leyendo, la lectura primero; con el resultado, el resultado primero y los datos para anotar después
function Set-Orden([string]$Como) {
    $o = switch ($Como) { 'leyendo' { 'spRevTitulo', 'bxLectura', 'cdDatos', 'spResultado', 'spVisual' } 'resultado' { 'spResultado', 'cdDatos', 'spVisual', 'bxLectura', 'spRevTitulo' } default { 'spRevTitulo', 'spResultado', 'cdDatos', 'bxLectura', 'spVisual' } }
    if ($script:OrdenActual -eq $Como) { return }
    $script:OrdenActual = $Como
    $foco = [System.Windows.Input.Keyboard]::FocusedElement     # si justo está escribiendo la patente, no se le corta
    $ui.spRevisar.Children.Clear()
    foreach ($n in $o) { [void]$ui.spRevisar.Children.Add($ui[$n]) }
    $ui.spRevTitulo.Visibility = if ($Como -eq 'resultado') { 'Collapsed' } else { 'Visible' }
    $ui.bxLectura.Margin = if ($Como -eq 'resultado') { '0,16,0,0' } else { '0,0,0,16' }
    if ($foco -is [System.Windows.Controls.TextBox] -and $foco.Name -in 'txtPatente', 'txtKm', 'txtNotas') { $ui.spRevisar.UpdateLayout(); [void]$foco.Focus() }
}
$script:OrdenActual = 'vacio'
# Al terminar: si salió todo bien queda cerrado; si algo falló, abierto
function Complete-Lectura($q) { $script:LecturaActual = $q; $script:LecturaAbierta = -not $q -or $q.Nivel -ne 'ok'; Show-Lectura $q }

# --- Revisar auto usado -------------------------------------------------------------------------------------
function Get-Cuadros($rv) {
    $ir = @{ errores = 'ir|navErrores'; km = 'ir|navKm'; computadoras = 'ir|navCompu'; luz = 'ir|navVivo' }
    , @(foreach ($c in [McKayCarScan.Informe]::Cuadros($rv)) { $n = Get-Nivel $c[3]; [pscustomobject]@{ Titulo = $c[1]; Valor = $c[2]; Detalle = $c[4]; Fondo = $n.Fondo; Tinta = $n.Tinta; Ir = $ir[$c[0]] } })
}
function ConvertTo-Fila($h) {
    $n = Get-Nivel $h.Nivel
    [pscustomobject]@{ Titulo = $h.Titulo; Detalle = $h.Detalle; Fondo = $n.Fondo; Tinta = $n.Tinta; Icono = $n.Icono; Certeza = $h.CertezaTexto; TintaCerteza = $TintaCerteza[$h.Certeza]; Porque = $h.Porque
        Ficha = $h.Ficha; VerCerteza = $(if ($h.Porque) { 'Visible' } else { 'Collapsed' }); VerFicha = $(if ($h.Ficha) { 'Visible' } else { 'Collapsed' }) }
}
$script:BienAbierto = $false
function Show-Bien { $n = @($ui.icBien.ItemsSource).Count; $ui.icBien.Visibility = if ($script:BienAbierto) { 'Visible' } else { 'Collapsed' }; $ui.btnBien.Content = if ($script:BienAbierto) { 'Ocultar lo que está bien' } else { "Ver lo que está bien ($n)" }; $ui.btnBien.Visibility = if ($n) { 'Visible' } else { 'Collapsed' } }
$ui.btnBien.Add_Click({ $script:BienAbierto = -not $script:BienAbierto; Show-Bien })
function Show-Resultado($rv) {
    $nv = Get-Nivel $rv.Resultado
    $ui.spResultado.Visibility = 'Visible'
    $ui.bdResultado.Background = New-Pincel $nv.Fondo
    $ui.txtResIco.Text = $nv.Icono; $ui.txtResIco.Foreground = New-Pincel $nv.Tinta
    $ui.txtResTitulo.Text = $rv.ResultadoTexto
    $ui.txtResTitulo.Foreground = New-Pincel $nv.Tinta
    $auto = @($(if ($rv.Auto.Reconocido) { $rv.Auto.Titulo } else { "$($rv.Marca) $($rv.AnioModelo)".Trim() }), $rv.Patente) | Where-Object { $_ }
    $pre = @(if ($rv.EsRegistro) { if ($rv.EsSimulado) { 'REGISTRO DE AUTO VIRTUAL' } else { 'REGISTRO GUARDADO' } } elseif ($rv.EsVirtual) { 'AUTO VIRTUAL (prueba)' })
    $ui.txtResSub.Text = (@($pre) + @($auto) + $rv.Fecha.ToString('dd/MM/yyyy HH:mm')) -join ' · '
    $ui.icCuadros.ItemsSource = Get-Cuadros $rv
    # Primero lo que hay que mirar; lo que está bien queda junto, atrás de un botón
    $malos = @($rv.Hallazgos | Where-Object { $_.Nivel -ne 'ok' }); $bien = @($rv.Hallazgos | Where-Object { $_.Nivel -eq 'ok' })
    $ui.txtHallazgos.Text = if ($rv.Resultado -eq 'ok') { 'Está todo bien' } else { 'Qué se encontró' }
    $ui.icHallazgos.ItemsSource = @(foreach ($h in $malos) { ConvertTo-Fila $h })
    $ui.icBien.ItemsSource = @(foreach ($h in $bien) { ConvertTo-Fila $h })
    $script:BienAbierto = $rv.Resultado -eq 'ok'
    Show-Bien
}
# --- Kilómetros y computadoras ---------------------------------------------------------------------------------
function Show-Km($rv) {
    $k = if ($rv) { $rv.Km } else { $null }
    $n = Get-Nivel $(if ($k) { $k.Nivel } else { 'info' })
    $ui.bdKm.Background = New-Pincel $n.Fondo; $ui.txtKmIco.Text = $n.Icono; $ui.txtKmIco.Foreground = New-Pincel $n.Tinta; $ui.txtKmTitulo.Foreground = New-Pincel $n.Tinta
    $ui.txtKmTitulo.Text = if ($k) { $k.Titulo } else { 'Todavía no hay ningún auto leído' }
    $ui.txtKmDetalle.Text = if ($k) { $k.Detalle } else { 'Conectá el adaptador: al terminar la revisión, acá se ven los km que guarda cada computadora.' }
    $ui.bxKmCerteza.Visibility = if ($k -and $k.Porque) { 'Visible' } else { 'Collapsed' }
    if ($k) { $ui.txtKmCerteza.Text = "$([McKayCarScan.Certezas]::Texto($k.Certeza)): $($k.Porque)"; $ui.txtKmCerteza.Foreground = New-Pincel $TintaCerteza[$k.Certeza] }
    $ui.btnKmAnotar.Visibility = if ($rv -and -not $rv.KmTablero) { 'Visible' } else { 'Collapsed' }
    $hay = $rv -and @($rv.Kms | Where-Object { -not $_.Descartado }).Count
    $ui.cdKm.Visibility = if ($hay) { 'Visible' } else { 'Collapsed' }
    $ui.ccKm.Content = if ($hay) { [McKayCarScan.Dibujos]::BarrasKm($rv) } else { $null }
    $ui.txtKmLinea.Visibility = if ($k -and $k.DeDonde) { 'Visible' } else { 'Collapsed' }
    $ui.icKmFichas.ItemsSource = @(if ($hay) { foreach ($x in $rv.Kms) { if (-not $x.Descartado) { [pscustomobject]@{ Texto = "$($x.Nombre): ¿de dónde sale?"; Ficha = $x.Ficha } } } })
    $j = if ($rv) { $rv.JuicioArranques } else { $null }
    $ui.cdArranques.Visibility = if ($j -and $j.Estado) { 'Visible' } else { 'Collapsed' }
    if ($j -and $j.Estado) {
        $ui.txtArrTitulo.Text = $j.Titulo; $ui.txtArrDetalle.Text = $j.Detalle
        $ui.txtArrTitulo.Foreground = New-Pincel $(if ($j.Nivel -eq 'atencion') { $Pal.WARN } else { $Pal.INK })
        $ui.ccArranques.Content = if ([double]::IsNaN($j.KmPor)) { $null } else { $x = New-Object McKayCarScan.ReglaArranques; $x.Poner($j.KmPor); $x }
        $ui.ccArranques.Visibility = if ($ui.ccArranques.Content) { 'Visible' } else { 'Collapsed' }
        $ui.btnArrFicha.Visibility = if ($j.Estado -eq 'leido') { 'Visible' } else { 'Collapsed' }
    }
    $ui.cdKmAvisos.Visibility = if ($k -and $k.Avisos.Count) { 'Visible' } else { 'Collapsed' }
    $ui.txtKmAvisos.Text = if ($k) { (@($k.Avisos) | ForEach-Object { "• $_" }) -join "`n" } else { '' }
}
$ui.btnKmAnotar.Add_Click({ Show-Pagina 'navRevisar'; $ui.cdDatos.BringIntoView(); [void]$ui.txtKm.Focus() })
function Show-Compu($rv) {
    $ui.txtCompuSub.Text = if ($rv) { 'A quién se le preguntó y qué contestó. La app solo lee: no borra ni cambia nada.' } else { 'Conectá el adaptador: al terminar la revisión, acá se ve qué contestó cada una.' }
    $filas = @(); $no = @()
    if ($rv) {
        foreach ($x in [McKayCarScan.Resumen]::Mapa($rv)) {
            $m = @(@($rv.Modulos) + @($rv.Airbag) | Where-Object { $_ -and $_.Ecu -eq $x.Direccion })[0]
            $n = Get-Nivel $x.Nivel
            $l = @(); if ($m) { foreach ($e in $m.Errores) { $l += "$($e.Codigo) · $(if ($e.Info.Conocido) { $e.Info.Titulo } else { 'propio de la marca, sin explicación' })$(if ([McKayCarScan.TipoDeFalla]::Texto($e.TipoFalla)) { ' (' + [McKayCarScan.TipoDeFalla]::Texto($e.TipoFalla) + ')' }) · $($e.Cuando.ToLower())" }
                if ([McKayCarScan.Kilometros]::OtroChasis($rv, $m)) { $l += 'Tiene el chasis de otro auto.'; if ($x.Nivel -ne 'problema') { $n = $Nivel.atencion } } }
            $filas += [pscustomobject]@{ Nombre = $x.Nombre; Estado = $x.Detalle; Detalle = $l -join "`n"; VerDetalle = $(if ($l.Count) { 'Visible' } else { 'Collapsed' }); Fondo = $n.Fondo; Tinta = $n.Tinta; Icono = $n.Icono; Ficha = $(if ($m) { $m.Ficha } else { 'norma:Computadoras que contestan a la norma OBD-II' }); VerFicha = 'Visible' }
        }
        $no = @($rv.Modulos | Where-Object { $_.Estado -eq 'nocontesta' } | ForEach-Object { $_.Nombre.ToLower() -replace 'abs', 'ABS' })
    }
    $ui.icCompu.ItemsSource = $filas
    $ui.txtCompuNo.Text = (@($(if ($rv -and $rv.ModulosPorque) { $rv.ModulosPorque }), $(if ($no.Count) { "No contestaron: $($no -join ', '). Puede que este auto no las tenga o que hablen de otra forma: no es una falla." })) | Where-Object { $_ }) -join ' '
    $ui.txtCompuNo.Visibility = if ($ui.txtCompuNo.Text) { 'Visible' } else { 'Collapsed' }
    $ui.cdMapa.Visibility = if ($rv) { 'Visible' } else { 'Collapsed' }
    $ui.btnAirbag.IsEnabled = [bool]($rv -and $Ses.Obd -and -not $script:Tarea -and -not $script:TareaManejo)
    $ui.btnAirbag.Content = if ($rv -and $rv.Airbag) { 'Leer de nuevo' } else { 'Leer el airbag' }
    if ($rv -and $rv.Airbag) { Set-TextoAirbag "$($rv.Airbag.Detalle)$(if ($rv.Airbag.Errores.Count) { ': ' + (@($rv.Airbag.Errores | ForEach-Object { $_.Codigo + $(if ($_.Info.Conocido) { ' ' + $_.Info.Titulo }) }) -join ', ') })." $(if ($rv.Airbag.Estado -ne 'ok') { 'info' } elseif ($rv.Airbag.Errores.Count) { 'problema' } else { 'ok' }) }
    elseif (-not $script:AirbagMal) { $ui.txtAirbag.Visibility = 'Collapsed' }
}
function Set-TextoAirbag([string]$Texto, [string]$N) { $ui.txtAirbag.Text = $Texto; $ui.txtAirbag.Foreground = New-Pincel (Get-Nivel $N).Tinta; $ui.txtAirbag.Visibility = 'Visible' }
$script:AirbagMal = $false
$ui.btnAirbag.Add_Click({
    if (-not $Ses.Obd -or -not $script:Revision -or $script:Tarea -or $script:TareaManejo) { return }
    Stop-Vivo
    $script:AirbagMal = $false
    Set-TextoAirbag 'Leyendo...' 'info'
    Start-Tarea ($Ses.LeerAirbag()) $ui.txtAirbag $ui.pbAirbag {
        param($t)
        if ($t.Error) { $script:AirbagMal = $true; Set-TextoAirbag $t.Error 'atencion'; return }
        Show-Revision $Ses.Ultima
    }
})
# Dónde va «Qué se encontró»: a la derecha del auto si hay lugar; si no, arriba. $SoloAuto: sin la lista, para la imagen del informe
$script:AnchoLado = 860
function Set-Diseno([bool]$SoloAuto = $false) {
    $w = $ui.gdAuto.ActualWidth
    if ($w -lt 50) { return }
    $lado = -not $SoloAuto -and $w -ge $script:AnchoLado
    $c = $ui.gdAuto.ColumnDefinitions; $f = $ui.gdAuto.RowDefinitions
    $c[0].Width = if ($lado) { '1.5*' } else { '*' }; $c[1].Width = if ($lado) { '16' } else { '0' }; $c[2].Width = if ($lado) { '*' } else { '0' }
    $f[1].Height = if ($lado -or $SoloAuto) { '0' } else { '16' }
    $ui.cdHallazgos.Visibility = if ($SoloAuto) { 'Collapsed' } else { 'Visible' }
    [System.Windows.Controls.Grid]::SetColumn($ui.cdHallazgos, $(if ($lado) { 2 } else { 0 }))
    [System.Windows.Controls.Grid]::SetRow($ui.cdAuto, $(if ($lado) { 0 } else { 2 }))
    $ancho = if ($lado) { ($w - 16) * 0.6 } else { $w }
    $ui.ccAuto.Height = [Math]::Min(430, [Math]::Max(230, $ancho * 0.5625))
}
$ui.gdAuto.Add_SizeChanged({ param($s, $e) if ($e.WidthChanged) { Set-Diseno } })
# Resumen visual: dibujo del auto con zonas, tablero, mezcla, las piezas que fallan y mapa de computadoras
function Get-Carroceria($rv) { [McKayCarScan.Resumen]::Carroceria($rv, $rv.Adaptador) }
# Imagen del auto: la del modelo reconocido o, si no está, una silueta de la misma forma. Nunca la de otro auto
function Get-Forma($rv) { [McKayCarScan.Imagenes]::De($rv.Auto, (Get-Carroceria $rv)) }
# Dice con todas las letras si la imagen es de ese modelo, de otra versión, una silueta, o la que eligió la persona
function Get-CualEs([string]$Id, [string]$Marca, [string]$Modelo, [int]$Anio, [string]$Carr) {
    $im = [McKayCarScan.Imagenes]::Buscar($Id)
    if (-not $im) { return $null }
    $nota = if ($im.EsNota -and $im.Modelo -notlike "*$($im.EsNota)*") { " ($($im.EsNota))" } else { '' }
    $es = if ($im.EsMarca) { "$($im.EsMarca) $($im.EsModelo)" } else { $im.Modelo }
    switch ([McKayCarScan.Imagenes]::Parecido($Id, $Marca, $Modelo, $Anio, $Carr)) {
        'exacto' { [pscustomobject]@{ Nivel = 'ok'; Icono = [string][char]0xE73E; Texto = "Es este modelo: $($im.Modelo)$nota" } }
        'version' { [pscustomobject]@{ Nivel = 'atencion'; Icono = [string][char]0xE946; Texto = "Es el mismo modelo, pero otra versión: $($im.Modelo)$nota" } }
        'parecido' { [pscustomobject]@{ Nivel = 'atencion'; Icono = [string][char]0xE946; Texto = "La elegiste vos: la imagen es de un $es, no de este modelo" } }
        'silueta' { [pscustomobject]@{ Nivel = 'info'; Icono = [string][char]0xE946; Texto = "Todavía no tengo la imagen de este modelo: es una silueta $($im.Etiqueta)" } }
        default { [pscustomobject]@{ Nivel = 'info'; Icono = [string][char]0xE946; Texto = 'Todavía no sé qué modelo es: elegilo y te muestro su imagen' } }
    }
}
function Show-Forma($rv, $zonas) {
    $id = Get-Forma $rv
    $ui.ccAuto.Content = [McKayCarScan.Dibujos]::Auto($id, $zonas)
    $im = [McKayCarScan.Imagenes]::Buscar($id)
    $anio = 0; [void][int]::TryParse([string]$rv.Auto.Anio, [ref]$anio)
    $q = Get-CualEs $id $rv.Auto.Marca $rv.Auto.Modelo $anio $rv.Auto.Carroceria
    $ui.bxCualEs.Visibility = if ($q) { 'Visible' } else { 'Collapsed' }
    if ($q) { $n = Get-Nivel $q.Nivel; $ui.bxCualEs.Background = $n.Fondo; $ui.txtCualEsIco.Foreground = $n.Tinta; $ui.txtCualEsIco.Text = $q.Icono; $ui.txtCualEs.Text = $q.Texto }
    $ui.txtImagenDe.Text = $(if ($id -eq 'sin-modelo' -and -not $rv.Auto.Reconocido) { 'Es una silueta cualquiera: falta saber qué auto es. ' } elseif ([McKayCarScan.Imagenes]::EsSilueta($id)) { 'Es una silueta: falta la imagen de este modelo. ' } elseif ($im) { 'La imagen es una ilustración, no es una foto de este auto. ' } else { 'Dibujo genérico. ' }) + 'Cada punto toma su color de lo que informó el auto; lo que no se puede leer no lleva punto. Pasá el mouse para ver el detalle.'
}
# Modelo reconocido: qué auto es, qué motor tiene y cómo se supo
function Show-Modelo($rv) {
    $a = $rv.Auto
    $ui.txtModelo.Text = $a.Titulo
    $partes = @()
    if ($a.Reconocido) {
        $partes += $(if ($a.Como -eq 'por el VIN') { 'Reconocido por el VIN' } elseif ($a.Como -like 'por el VIN*') { 'Reconocido por el VIN, pero no es seguro: si no es este, cambialo' } else { 'Modelo elegido por vos' })
        if ($a.Motor) { $partes += "Motor $($a.Motor)" }
        elseif ($a.MotoresPosibles.Count -gt 1) { $partes += "Motor: puede ser $(@($a.MotoresPosibles) -join ' o ')" }
        if ($a.Cilindros -gt 0 -and -not $a.Motor -and $a.MotoresPosibles.Count -le 1) { $partes += "$($a.Cilindros) cilindros ($($a.ComoCilindros))" }
        $ui.btnElegirModelo.Content = 'Cambiar el modelo'
        $ui.btnElegirModelo.Style = $Win.FindResource('BtnSm')
    } else {
        $partes += $(if ($rv.Vin) { "No conozco este VIN todavía: elegí el modelo una vez y lo recuerdo" } else { "El auto no informa su VIN: elegí el modelo una vez y lo recuerdo (por la patente)" })
        if ($a.Cilindros -gt 0) { $partes += "$($a.Cilindros) cilindros ($($a.ComoCilindros))" }
        $ui.btnElegirModelo.Content = 'Elegir el modelo'
        $ui.btnElegirModelo.Style = $Win.FindResource('BtnAcc')
    }
    $ui.txtModeloComo.Text = $partes -join ' · '
}
function Update-ListaModelos {
    $ui.cbModelo.Items.Clear(); $ui.cbMotorModelo.Items.Clear()
    if (-not $ui.cbMarca.SelectedItem) { return }
    foreach ($m in [McKayCarScan.Modelos]::ModelosDe([string]$ui.cbMarca.SelectedItem)) { [void]$ui.cbModelo.Items.Add($m) }
    if ($ui.cbModelo.Items.Count) { $ui.cbModelo.SelectedIndex = 0 }
}
function Update-ListaMotores {
    $ui.cbMotorModelo.Items.Clear()
    if (-not $ui.cbModelo.SelectedItem) { return }
    $todos = @([McKayCarScan.Modelos]::MotoresDe([string]$ui.cbMarca.SelectedItem, [string]$ui.cbModelo.SelectedItem))
    $anio = 0; if ($script:Revision) { [void][int]::TryParse($script:Revision.AnioModelo, [ref]$anio) }
    $delAnio = @($todos | Where-Object { [McKayCarScan.Modelos]::AnioEn($_.Anios, $anio) })
    if ($delAnio.Count) { $todos = $delAnio }
    foreach ($m in $todos) {
        $it = New-Object System.Windows.Controls.ComboBoxItem; $it.Content = "$($m.Texto) ($($m.Anios))"; $it.Tag = $m; [void]$ui.cbMotorModelo.Items.Add($it)
    }
    $it = New-Object System.Windows.Controls.ComboBoxItem; $it.Content = 'No sé cuál motor tiene'; $it.Tag = $null; [void]$ui.cbMotorModelo.Items.Add($it)
    $ui.cbMotorModelo.SelectedIndex = 0
}
# Vista previa de la imagen que le toca a lo elegido (o la forma elegida a mano)
function Update-VistaPrevia {
    $f = $ui.cbForma.SelectedItem
    $id = if ($f -and $f.Tag) { [string]$f.Tag } elseif ($ui.cbModelo.SelectedItem) {
        $m = if ($ui.cbMotorModelo.SelectedItem) { $ui.cbMotorModelo.SelectedItem.Tag } else { $null }
        if (-not $m) { $m = @([McKayCarScan.Modelos]::MotoresDe([string]$ui.cbMarca.SelectedItem, [string]$ui.cbModelo.SelectedItem)) | Select-Object -First 1 }
        $anio = 0; if ($script:Revision) { [void][int]::TryParse($script:Revision.AnioModelo, [ref]$anio) }
        $x = [McKayCarScan.Imagenes]::DelModelo([string]$ui.cbMarca.SelectedItem, [string]$ui.cbModelo.SelectedItem, $anio, $(if ($m) { $m.Carroceria } else { '' }))
        if ($x) { $x } elseif ($m) { [McKayCarScan.Imagenes]::Silueta($m.Carroceria) } else { '' }
    } else { '' }
    $ui.imgElegir.Source = if ($id) { [McKayCarScan.Imagenes]::Foto($id) } else { $null }
    $q = if ($id -and $ui.cbModelo.SelectedItem) { Get-CualEs $id ([string]$ui.cbMarca.SelectedItem) ([string]$ui.cbModelo.SelectedItem) $(if ($script:Revision) { $x0 = 0; [void][int]::TryParse($script:Revision.AnioModelo, [ref]$x0); $x0 } else { 0 }) $(if ($ui.cbMotorModelo.SelectedItem -and $ui.cbMotorModelo.SelectedItem.Tag) { $ui.cbMotorModelo.SelectedItem.Tag.Carroceria } else { '' }) } else { $null }
    $ui.txtElegirEs.Text = if ($q) { $q.Texto } else { '' }
    if ($q) { $ui.txtElegirEs.Foreground = (Get-Nivel $q.Nivel).Tinta }
}
$it = New-Object System.Windows.Controls.ComboBoxItem; $it.Content = 'Automática, según el modelo'; $it.Tag = ''; [void]$ui.cbForma.Items.Add($it)
foreach ($x in @([McKayCarScan.Imagenes]::Todas | Where-Object { -not $_.Aparte })) { $it = New-Object System.Windows.Controls.ComboBoxItem; $it.Content = $x.Etiqueta; $it.Tag = $x.Id; [void]$ui.cbForma.Items.Add($it) }
$ui.cbForma.SelectedIndex = 0
$ui.cbMarca.Add_SelectionChanged({ Update-ListaModelos })
$ui.cbModelo.Add_SelectionChanged({ $ui.cbForma.SelectedIndex = 0; Update-ListaMotores; Update-VistaPrevia })
$ui.cbMotorModelo.Add_SelectionChanged({ Update-VistaPrevia })
$ui.cbForma.Add_SelectionChanged({ Update-VistaPrevia })
$ui.btnElegirModelo.Add_Click({
    if ($ui.cbMarca.Items.Count -eq 0) { foreach ($m in [McKayCarScan.Modelos]::Marcas()) { [void]$ui.cbMarca.Items.Add($m) } }
    $rv = $script:Revision
    if ($rv -and $rv.Auto.Marca) { foreach ($m in $ui.cbMarca.Items) { if ($rv.Auto.Marca -like "*$m*" -or $m -like "*$($rv.Auto.Marca.Split(' ')[0])*") { $ui.cbMarca.SelectedItem = $m; break } } }
    if (-not $ui.cbMarca.SelectedItem -and $ui.cbMarca.Items.Count) { $ui.cbMarca.SelectedIndex = 0 }
    if ($rv -and $rv.Auto.Modelo) { $ui.cbModelo.SelectedItem = $rv.Auto.Modelo }
    $ui.cbForma.SelectedIndex = 0
    if ($rv -and $rv.Auto.Forma) { foreach ($i in $ui.cbForma.Items) { if ($i.Tag -eq $rv.Auto.Forma) { $ui.cbForma.SelectedItem = $i } } }
    Update-VistaPrevia
    $ui.bxElegir.Visibility = 'Visible'
})
$ui.btnCancelarModelo.Add_Click({ $ui.bxElegir.Visibility = 'Collapsed' })
function Save-Modelo([string]$Marca, [string]$Modelo, $Motor, [string]$Forma = '') {
    $rv = $script:Revision
    if (-not $rv -or $script:Tarea) { return }
    $motorTxt = if ($Motor) { $Motor.Texto } else { '' }
    $carr = if ($Motor) { $Motor.Carroceria } else { $m0 = @([McKayCarScan.Modelos]::MotoresDe($Marca, $Modelo)); if ($m0.Count) { $m0[0].Carroceria } else { 'sedan' } }
    Save-Datos $false      # si la patente está escrita y sin agregar, el modelo se recuerda con ella
    [McKayCarScan.Modelos]::Elegir($rv.Vin, $rv.Patente, $Marca, $Modelo, $motorTxt, $carr, $Forma)
    $ui.bxElegir.Visibility = 'Collapsed'
    $mal = $Ses.Completar($rv.Patente, $rv.KmTablero, $rv.Notas)      # el informe también queda con el modelo
    Show-Revision $rv
    if ($mal) { $ui.txtRevPaso.Text = "Se ve en pantalla, pero no se pudo guardar el informe: $mal" }
}
$ui.btnGuardarModelo.Add_Click({
    if (-not $ui.cbMarca.SelectedItem -or -not $ui.cbModelo.SelectedItem) { return }
    Save-Modelo ([string]$ui.cbMarca.SelectedItem) ([string]$ui.cbModelo.SelectedItem) $ui.cbMotorModelo.SelectedItem.Tag ([string]$ui.cbForma.SelectedItem.Tag)
})
function ConvertTo-Png64($Elemento) {
    try {
        $Elemento.UpdateLayout()
        $w = [int][Math]::Ceiling($Elemento.ActualWidth); $h = [int][Math]::Ceiling($Elemento.ActualHeight)
        if ($w -lt 10 -or $h -lt 10) { return $null }
        # Se dibuja a través de un VisualBrush para que no salga corrido (el elemento no está en la esquina de la ventana)
        $dv = New-Object System.Windows.Media.DrawingVisual
        $dc = $dv.RenderOpen()
        $dc.DrawRectangle((New-Pincel $Pal.SUR), $null, (New-Object System.Windows.Rect(0, 0, $w, $h)))
        $dc.DrawRectangle((New-Object System.Windows.Media.VisualBrush($Elemento)), $null, (New-Object System.Windows.Rect(0, 0, $w, $h)))
        $dc.Close()
        $rtb = New-Object System.Windows.Media.Imaging.RenderTargetBitmap($w, $h, 96, 96, [System.Windows.Media.PixelFormats]::Pbgra32)
        $rtb.Render($dv)
        $enc = New-Object System.Windows.Media.Imaging.PngBitmapEncoder
        $enc.Frames.Add([System.Windows.Media.Imaging.BitmapFrame]::Create($rtb))
        $ms = New-Object System.IO.MemoryStream; $enc.Save($ms)
        [Convert]::ToBase64String($ms.ToArray())
    } catch { $null }
}
# Qué falla, pieza por pieza. Regla: solo se prende lo que el auto nombró; sin nada para señalar, no hay dibujo
$script:PiezasBienAbierto = $false
function ConvertTo-Pieza($p, $rv, [double]$Letra) {
    $n = Get-Nivel $p.Nivel
    $dib = [McKayCarScan.Dibujos]::Pieza($p, $Letra)
    $barras = $null
    if ($p.Id -eq 'motor') {
        $cil = 0; $f = [McKayCarScan.Resumen]::FallasPorCilindro($rv.Modo06, [ref]$cil)
        if ($f.Count) { $barras = [McKayCarScan.Dibujos]::BarrasCilindros([Math]::Max($cil, $rv.Auto.Cilindros), $f, [McKayCarScan.Resumen]::NivelPorCilindro($rv.Modo06)) }
    }
    $donde = if ($p.Nivel -ne 'ok') { $p.Donde } else { '' }
    [pscustomobject]@{ Titulo = $p.Titulo; Estado = $(switch ($p.Nivel) { 'problema' { if ($p.Id -eq 'tablero') { 'No coinciden' } else { 'Falla' } } 'atencion' { 'Revisar' } default { 'Bien' } }); Fondo = $n.Fondo; Tinta = $n.Tinta
        Dibujo = $dib; VerDibujo = $(if ($dib) { 'Visible' } else { 'Collapsed' }); Sin = $p.SinImagen; VerSin = $(if ($dib) { 'Collapsed' } else { 'Visible' }); Ancho = $(if ($ui.cdPiezas.ActualWidth -gt 0 -and $ui.cdPiezas.ActualWidth -lt 760) { '0.9*' } elseif ($dib) { '1.05*' } else { '0.8*' })
        Donde = $donde; VerDonde = $(if ($donde) { 'Visible' } else { 'Collapsed' }); Dice = (@($p.Dice) -join "`n"); Nota = $p.Nota; VerNota = $(if ($p.Nota) { 'Visible' } else { 'Collapsed' })
        Barras = $barras; VerBarras = $(if ($barras) { 'Visible' } else { 'Collapsed' }); Codigo = $(if ($p.Codigos.Count) { 'codigo|' + $p.Codigos[0] } else { '' }); Boton = $(if ($p.Codigos.Count) { "Qué es $($p.Codigos[0]) y qué decirle al mecánico" } else { '' }); VerBoton = $(if ($p.Codigos.Count) { 'Visible' } else { 'Collapsed' }) }
}
function Show-PiezasBien {
    $n = $script:PiezasBuenas.Count
    $ui.btnPiezasBien.Visibility = if ($n) { 'Visible' } else { 'Collapsed' }
    $ui.icPiezasBien.Visibility = if ($n -and $script:PiezasBienAbierto) { 'Visible' } else { 'Collapsed' }
    $ui.btnPiezasBien.Content = if ($script:PiezasBienAbierto) { 'Ocultar las que dieron bien' } elseif ($n -eq 1) { 'Ver la que el auto controló y dio bien' } else { "Ver las $n que el auto controló y dieron bien" }
    # Se arman recién cuando se piden
    $ui.icPiezasBien.ItemsSource = $null
    if ($script:PiezasBienAbierto) { $ui.icPiezasBien.ItemsSource = @(foreach ($p in $script:PiezasBuenas) { ConvertTo-Pieza $p $script:PiezasDe 1.9 }) }
}
$script:PiezasBuenas = @(); $script:PiezasDe = $null
$ui.btnPiezasBien.Add_Click({ $script:PiezasBienAbierto = -not $script:PiezasBienAbierto; Show-PiezasBien })
function Show-Piezas($rv) {
    $sueltos = $null
    $todas = @([McKayCarScan.Piezas]::Ver($rv, [ref]$sueltos))
    $mal = @($todas | Where-Object { $_.Nivel -ne 'ok' })
    $script:PiezasBuenas = @($todas | Where-Object { $_.Nivel -eq 'ok' }); $script:PiezasDe = $rv; $script:PiezasBienAbierto = $false
    $falto = $rv.FaltaLeer.Count -gt 0
    $ui.txtPiezas.Text = if ($mal.Count) { 'Acá sale solo lo que avisó el auto. Lo que se prende es la parte que él nombró: es para revisar, no quiere decir que haya que cambiarla.' + $(if ($falto) { " Ojo: no se pudo leer todo ($($rv.FaltaLeer -join ', ')), puede haber más." }) }
        elseif ($falto) { "No se puede decir que esté todo bien: faltó leer $($rv.FaltaLeer -join ', ')." }
        elseif ($sueltos.Count) { 'El auto avisó algo, pero no señala ninguna pieza de las que tengo dibujadas.' }
        else { 'El auto no avisó fallas en ninguna pieza.' }
    $ui.wpPiezasRef.Visibility = if (@($mal | Where-Object { $_.HayImagen }).Count) { 'Visible' } else { 'Collapsed' }
    $ui.icPiezas.ItemsSource = @(foreach ($p in $mal) { ConvertTo-Pieza $p $rv 1.5 })
    $ui.bxPiezasSueltos.Visibility = if ($sueltos.Count) { 'Visible' } else { 'Collapsed' }
    $ui.txtPiezasSueltos.Text = (@($sueltos) | ForEach-Object { "• $_" }) -join "`n"
    $ui.txtPiezasPie.Text = 'Los dibujos son de ejemplo: la pieza de este auto puede tener otra forma.'
    $ui.txtPiezasPie.Visibility = if (@($todas | Where-Object { $_.HayImagen }).Count) { 'Visible' } else { 'Collapsed' }
    Show-PiezasBien
}
# Avisos del modelo: campañas de la marca por el chasis y mala fama. Aparte de lo leído: no tocan el resultado
$script:CampanasAbierto = $false; $script:FamaAutoAbierto = $false
function ConvertTo-Aviso($a) {
    $esCampana = $a.Tipo -eq 'campana'
    [pscustomobject]@{ Id = $a.Id; Titulo = $a.Titulo; Texto = $a.Texto; Condicion = $a.Condicion; VerCondicion = $(if ($a.Condicion) { 'Visible' } else { 'Collapsed' })
        Porque = $a.Porque; Quien = $a.Quien; VerPorque = $(if ($esCampana) { 'Visible' } else { 'Collapsed' }); Boton = $a.Boton; Ir = $a.Ir; Boton2 = $a.Boton2; Ir2 = $a.Ir2; VerBoton2 = $(if ($a.Boton2) { 'Visible' } else { 'Collapsed' }) }
}
function Show-ListaDeAvisos($Lista, [bool]$Abierto, [string]$Donde, [string]$Boton) {
    $l = @($Lista); $n = if ($Abierto -or $l.Count -le 2) { $l.Count } else { 2 }
    $ui[$Donde].ItemsSource = @($l | Select-Object -First $n | ForEach-Object { ConvertTo-Aviso $_ })
    $ui[$Boton].Visibility = if ($l.Count -gt 2) { 'Visible' } else { 'Collapsed' }
    $ui[$Boton].Content = if ($Abierto) { 'Ver menos' } elseif ($l.Count -eq 3) { 'Ver 1 más' } else { "Ver $($l.Count - 2) más" }
}
function Show-Avisos($rv) {
    $script:AvisosCampana = @([McKayCarScan.Avisos]::DeCampanas($rv)); $script:AvisosFama = @([McKayCarScan.Avisos]::DeFama($rv))
    $c = $script:AvisosCampana.Count; $f = $script:AvisosFama.Count
    $ui.cdAvisos.Visibility = if ($c + $f) { 'Visible' } else { 'Collapsed' }
    $ui.txtAvisos.Text = if ($rv.Auto.Reconocido) { "Ojo con el modelo: $($rv.Auto.Titulo)" } else { 'Ojo con este auto' }
    $ui.spCampanas.Visibility = if ($c) { 'Visible' } else { 'Collapsed' }; $ui.spFamaAuto.Visibility = if ($f) { 'Visible' } else { 'Collapsed' }
    $ui.colCampanas.Width = if ($c) { '*' } else { '0' }; $ui.colFama.Width = if ($f) { '*' } else { '0' }; $ui.colAvisosMedio.Width = if ($c -and $f) { '28' } else { '0' }
    Show-ListaDeAvisos $script:AvisosCampana $script:CampanasAbierto 'icCampanas' 'btnCampanasMas'
    Show-ListaDeAvisos $script:AvisosFama $script:FamaAutoAbierto 'icFamaAuto' 'btnFamaAutoMas'
}
$ui.btnCampanasMas.Add_Click({ $script:CampanasAbierto = -not $script:CampanasAbierto; Show-Avisos $script:Revision })
$ui.btnFamaAutoMas.Add_Click({ $script:FamaAutoAbierto = -not $script:FamaAutoAbierto; Show-Avisos $script:Revision })
function Show-Visual($rv) {
    Show-Modelo $rv
    $script:CampanasAbierto = $false; $script:FamaAutoAbierto = $false
    Show-Avisos $rv
    $zonas = [McKayCarScan.Resumen]::Zonas($rv)
    Show-Forma $rv $zonas
    $orden = @{ problema = 0; atencion = 1; ok = 2; info = 3 }
    $ui.icZonas.ItemsSource = @(foreach ($z in ($zonas | Sort-Object { $orden[$_.Nivel] })) {
        $n = Get-Nivel $z.Nivel
        $estado = switch ($z.Nivel) { 'problema' { 'problema' } 'atencion' { 'revisar' } 'ok' { 'bien' } default { if ($z.SinChequear) { 'sin chequear' } else { 'no se lee' } } }
        [pscustomobject]@{ Nombre = "$($z.Nombre): $estado"; Detalle = $z.Detalle; Fondo = $n.Fondo; Tinta = $n.Tinta }
    })
    $ui.ccTablero.Content = [McKayCarScan.Dibujos]::Tablero([McKayCarScan.Resumen]::Luces($rv))
    $ui.ccMezcla.Content = [McKayCarScan.Dibujos]::Mezcla($rv.MezclaB1, $rv.MezclaPorque)
    Show-Piezas $rv
    $ui.ccMapa.Content = [McKayCarScan.Dibujos]::Mapa($rv.Protocolo, [McKayCarScan.Resumen]::Mapa($rv))
}


# La imagen del informe se arma aparte, siempre del mismo tamaño, sin depender de la ventana
function Get-ImagenInforme($rv) {
    $v = [McKayCarScan.Dibujos]::Auto((Get-Forma $rv), [McKayCarScan.Resumen]::Zonas($rv), 1.35)
    $v.Width = 800; $v.Height = 450
    $v.Measure((New-Object System.Windows.Size(800, 450))); $v.Arrange((New-Object System.Windows.Rect(0, 0, 800, 450)))
    ConvertTo-Png64 $v
}
# Las piezas que avisó, para el informe: hasta tres, las más graves primero. Todas del mismo tamaño
function Get-PiezasInforme($rv) {
    $l = @([McKayCarScan.Piezas]::Ver($rv) | Where-Object { $_.Nivel -ne 'ok' -and $_.HayImagen })
    $png = @(); $nombre = @()
    foreach ($p in $l) {
        if ($png.Count -ge 3) { break }
        $d = [McKayCarScan.Dibujos]::Pieza($p, 1.6)
        if (-not $d) { continue }
        $b = New-Object System.Windows.Controls.Border; $b.Background = New-Pincel '#15191D'; $b.Padding = 6; $b.Width = 420; $b.Height = 320; $b.Child = $d
        $b.Measure((New-Object System.Windows.Size(420, 320))); $b.Arrange((New-Object System.Windows.Rect(0, 0, 420, 320)))
        $x = ConvertTo-Png64 $b
        if ($x) { $png += $x; $nombre += $(if ($p.Donde -and $p.Donde -notlike '*, *') { $p.Donde } else { $p.Titulo }) }
    }
    [pscustomobject]@{ Png = [string[]]$png; Nombres = [string[]]$nombre; Faltan = [Math]::Max(0, $l.Count - $png.Count) }
}
# Muestra una revisión en todas las pantallas y le pone la imagen al informe
function Show-Revision($rv) {
    $script:Revision = $rv
    if (-not $script:Tarea) { Set-Orden 'resultado' }
    Show-Resultado $rv
    Show-Visual $rv
    # En el informe van el auto con sus puntos y, chicas, las piezas que avisó
    $png = Get-ImagenInforme $rv
    if ($png) { $pz = Get-PiezasInforme $rv; [McKayCarScan.Historial]::AgregarImagen($Ses.UltimoInforme, $png, $pz.Png, $pz.Nombres, $pz.Faltan) }
    Set-Codigos $rv.Codigos
    if ($ui.navKm.IsChecked) { Show-Km $rv }
    if ($ui.navCompu.IsChecked) { Show-Compu $rv }
    Update-Ficha $rv
    Update-EstadoAuto
    Update-BotonesRevision
}
# Los datos que escribe la persona: se pueden poner antes o después de leer el auto.
# De cada casillero se sabe si lo escrito es nuevo o ya se usó en una revisión: lo ya usado es de ESE auto y no pasa a otro.
$Casilleros = 'txtPatente', 'txtKm', 'txtNotas'
$script:Editado = @{ txtPatente = $false; txtKm = $false; txtNotas = $false }
$script:HuboRevision = $false; $script:VinDeLosDatos = ''; $script:ConexionDeLosDatos = $null
$script:LlenandoYo = $false
function Set-Casillero([string]$Nombre, [string]$Texto) { $script:LlenandoYo = $true; try { $ui[$Nombre].Text = $Texto } finally { $script:LlenandoYo = $false } }
function Get-Datos { [pscustomobject]@{ Patente = $ui.txtPatente.Text.Trim(); Km = $ui.txtKm.Text.Trim(); Notas = $ui.txtNotas.Text.Trim() } }
# Solo lo que se escribió después de la última revisión
function Get-DatosNuevos {
    $v = @{}; foreach ($c in $Casilleros) { $v[$c] = if (-not $script:HuboRevision -or $script:Editado[$c]) { $ui[$c].Text.Trim() } else { '' } }
    [pscustomobject]@{ Patente = $v.txtPatente; Km = $v.txtKm; Notas = $v.txtNotas }
}
function Set-DatosUsados($rv) {
    foreach ($c in $Casilleros) { $script:Editado[$c] = $false }
    $script:HuboRevision = $true; $script:VinDeLosDatos = [string]$rv.Vin; $script:ConexionDeLosDatos = $Ses.Obd
}
function Test-DatosNuevos { $d = Get-Datos; $rv = $script:Revision; [bool]($rv -and ($rv.Patente -ne $d.Patente -or $rv.KmTablero -ne $d.Km -or $rv.Notas -ne $d.Notas)) }
function Update-BotonesRevision {
    $conectado = [bool]($Ses.Obd -and $Ses.Obd.Conectado)
    $ui.btnGuardarDatos.Visibility = if ((Test-DatosNuevos) -and -not $script:Tarea) { 'Visible' } else { 'Collapsed' }
    # Sin conexión puede que ya estés anotando el próximo auto: el botón dice a cuál se lo agrega
    $ui.btnGuardarDatos.Content = if ($conectado -or -not $script:Revision) { 'Agregar al informe' } else { "Agregar al informe del $(if ($script:Revision.Auto.Reconocido) { $script:Revision.Auto.Titulo } elseif ($script:Revision.Marca) { "$($script:Revision.Marca) $($script:Revision.AnioModelo)".Trim() } else { 'último auto' })" }
    $ui.txtRevisarBtn.Text = if ($script:Revision) { 'Revisar de nuevo' } else { 'Empezar la revisión' }
    $ui.txtRevSub.Visibility = if ($script:Revision) { 'Collapsed' } else { 'Visible' }
    $ui.txtIrRevisar.Text = if ($script:Revision) { 'Ver el resultado' } else { 'Revisar este auto' }
}
# $APedido: tocaron el botón. Lo automático (Enter, Ver informe, PDF) solo vale con el auto conectado
function Save-Datos([bool]$APedido) {
    if ($script:Tarea -or -not (Test-DatosNuevos)) { return }
    if (-not $APedido -and -not ($Ses.Obd -and $Ses.Obd.Conectado)) { return }
    $d = Get-Datos
    $mal = $Ses.Completar($d.Patente, $d.Km, $d.Notas)
    foreach ($c in $Casilleros) { $script:Editado[$c] = $false }
    Show-Revision $Ses.Ultima
    $ui.txtRevPaso.Text = if ($mal) { "Se ve en pantalla, pero no se pudo guardar el informe: $mal" } else { 'Listo, se agregó al informe.' }
}
# Borra lo que se ve del auto anterior en todas las pantallas
function Clear-Auto {
    $script:Revision = $null; $script:LecturaActual = $null
    $ui.spResultado.Visibility = 'Collapsed'; $ui.bxElegir.Visibility = 'Collapsed'; $ui.bxManejo.Visibility = 'Collapsed'; Reset-Bateria
    Set-Codigos @()
    $ui.txtSinCodigos.Text = 'Todavía no se leyeron los errores de este auto.'
    foreach ($l in 'icPiezas', 'icPiezasBien', 'icFicha', 'icContadores', 'icTecnico', 'icSensores', 'icModo06', 'icMonitores') { $ui[$l].ItemsSource = $null }
    $ui.txtModo06.Text = 'Se completa al revisar el auto.'; $ui.txtFichaAuto.Text = ''; $ui.imgFicha.Source = $null; $ui.btnTecnico.Visibility = 'Collapsed'
    $script:AirbagMal = $false; $ui.txtAirbag.Visibility = 'Collapsed'
    if (-not $script:Tarea) { Set-Orden 'vacio' }
    if ($ui.navKm.IsChecked) { Show-Km $null }; if ($ui.navCompu.IsChecked) { Show-Compu $null }
    Update-BotonesRevision
}
foreach ($c in $Casilleros) {
    $ui[$c].Add_TextChanged({ param($s) if (-not $script:LlenandoYo) { $script:Editado[$s.Name] = $true }; Update-BotonesRevision })
    $ui[$c].Add_KeyDown({ param($s, $e) if ($e.Key -eq 'Return') { Save-Datos $false } })
}
$ui.btnGuardarDatos.Add_Click({ Save-Datos $true })

# Lo que ya se usó en otra revisión no se le pone a este auto hasta saber que es el mismo (por el chasis)
function Start-Revision {
    $ui.bxRevError.Visibility = 'Collapsed'
    if (-not $Ses.Obd) { $ui.txtRevError.Text = 'Primero conectá el adaptador en «Inicio y conexión».'; $ui.bxRevError.Visibility = 'Visible'; return }
    Stop-Vivo
    $d = Get-DatosNuevos
    Clear-Auto     # lo que se ve es siempre de esta lectura, no de la anterior
    $script:LecturaAbierta = $true; Show-Lectura $null
    $anterior = $Ses.Obd.Calidad
    Start-Tarea ($Ses.Revisar($d.Patente, $d.Km, $d.Notas)) $ui.txtRevPaso $ui.pbRev {
        param($t)
        if ($t.Error -and $Ses.Obd -and $Ses.Obd.Calidad -and $Ses.Obd.Calidad.Corte) { Complete-Lectura $Ses.Obd.Calidad }
        if ($t.Error) { $ui.txtRevPaso.Text = ''; $ui.txtRevError.Text = $t.Error; $ui.bxRevError.Visibility = 'Visible'; Clear-Auto; $ui.txtSinCodigos.Text = 'No se pudieron leer los errores.'; return }
        $rv = $t.Resultado
        if ($script:HuboRevision) {
            # El mismo auto: mismo chasis. Si no informa el chasis, se cree que es el mismo solo si no se volvió a conectar
            $mismo = if ($rv.Vin -or $script:VinDeLosDatos) { $rv.Vin -eq $script:VinDeLosDatos } else { [object]::ReferenceEquals($Ses.Obd, $script:ConexionDeLosDatos) }
            if (-not $mismo) { foreach ($c in $Casilleros) { if (-not $script:Editado[$c]) { Set-Casillero $c '' } } }
        }
        Complete-Lectura $rv.Lectura
        Show-Revision $rv
        Save-Datos $false      # lo que se escribió mientras leía (o si es el mismo auto de antes)
        Set-DatosUsados $rv
        $rpm = @($rv.Instantaneos | Where-Object { $_.Pid -eq 0x0C })
        $ui.txtRevPaso.Text = "Revisado a las $($rv.Fecha.ToString('HH:mm'))" + $(if (-not $rpm.Count) { '.' } elseif ($rpm[0].Valor -gt 300) { ' con el motor en marcha.' } else { ' con el motor apagado. Si lo arrancás, tocá «Revisar de nuevo».' })
    }
    $script:Tarea.Lectura = $true; $script:Tarea.Anterior = $anterior
    $ui.pgRevisar.ScrollToHome()
    Update-BotonesRevision
}
$ui.btnRevisar.Add_Click({ Start-Revision })
$ui.btnVerInforme.Add_Click({ Save-Datos $false; if ($Ses.UltimoInforme -and (Test-Path $Ses.UltimoInforme)) { Start-Process $Ses.UltimoInforme } })
$ui.btnPdf.Add_Click({
    Save-Datos $false
    if (-not ($Ses.UltimoInforme -and (Test-Path $Ses.UltimoInforme))) { return }
    $dlg = New-Object Microsoft.Win32.SaveFileDialog
    $dlg.Filter = 'PDF (*.pdf)|*.pdf'
    $nombre = if ($script:Revision.Patente) { $script:Revision.Patente } else { 'auto' }
    $dlg.FileName = "Revision-$nombre-$((Get-Date).ToString('yyyy-MM-dd')).pdf"
    $dlg.InitialDirectory = [Environment]::GetFolderPath('MyDocuments')
    if (Show-Dialogo $dlg) {
        $ok = Save-Pdf $Ses.UltimoInforme $dlg.FileName
        $ui.txtRevPaso.Text = if ($ok) { "PDF guardado en $($dlg.FileName)" } else { 'No pude armar el PDF con Edge. Se abre el informe: imprimilo y elegí «Microsoft Print to PDF».' }
        if ($ok) { Start-Process explorer.exe "/select,`"$($dlg.FileName)`"" } else { Start-Process $Ses.UltimoInforme }
    }
})
# El PDF lo arma Microsoft Edge (viene con Windows 11) imprimiendo el informe sin abrir ninguna ventana
function Save-Pdf([string]$Html, [string]$Pdf) {
    $edge = @("${env:ProgramFiles(x86)}\Microsoft\Edge\Application\msedge.exe", "$env:ProgramFiles\Microsoft\Edge\Application\msedge.exe") | Where-Object { Test-Path $_ } | Select-Object -First 1
    if (-not $edge) { return $false }
    if (Test-Path $Pdf) { Remove-Item $Pdf -Force -ErrorAction SilentlyContinue }
    $perfil = Join-Path $env:TEMP 'McKayCarScan-edge'
    $url = ([Uri]$Html).AbsoluteUri
    $p = Start-Process $edge -ArgumentList "--headless=new --disable-gpu --no-first-run --user-data-dir=`"$perfil`" --no-pdf-header-footer --print-to-pdf=`"$Pdf`" `"$url`"" -WindowStyle Hidden -PassThru
    $null = $p.WaitForExit(45000)
    return (Test-Path $Pdf)
}

# --- Códigos de falla ---------------------------------------------------------------------------------------
# De la pieza al código: abre «Códigos de falla» parado en ese
function Show-CodigoDeLaRevision([string]$Codigo) {
    if (-not $script:Revision) { return }
    Show-Pagina 'navErrores'
    Set-Codigos $script:Revision.Codigos
    foreach ($x in $ui.lstCodigos.Items) { if ($x.Codigo -eq $Codigo) { $ui.lstCodigos.SelectedItem = $x; $ui.lstCodigos.ScrollIntoView($x) } }
}
function ConvertTo-FilaCodigo($info, [string]$sub) {
    $n = Get-Nivel $info.Gravedad
    [pscustomobject]@{ Codigo = $info.Codigo; Titulo = $info.Titulo; Sub = $sub; Fondo = $n.Fondo; Tinta = $n.Tinta; Info = $info }
}
function Set-Codigos($codigos) {
    $script:CodigosLeidos = @($codigos)
    $rv = $script:Revision
    $deLaRevision = $rv -and [object]::ReferenceEquals($codigos, $rv.Codigos)
    # Cada código aparece una sola vez, con todos los lugares y las formas en que estaba guardado
    $juntos = if ($deLaRevision) { $rv.Juntos() } else { $l = New-Object 'System.Collections.Generic.List[McKayCarScan.CodigoJunto]'; foreach ($c in $codigos) { [McKayCarScan.CodigoJunto]::Sumar($l, $c.Codigo, $c.Info, $c.Modulo, $c.Tipo, 0, '') }; $l }
    $filas = @(foreach ($c in $juntos) { $f = ConvertTo-FilaCodigo $c.Info "$($c.DondeTexto) · $($c.ComoTexto.ToLower())"; if ($c.Clases.Count) { $f.Titulo = $c.Titulo }; $f })
    $ui.lstCodigos.ItemsSource = $filas
    $ui.txtSinCodigos.Visibility = if ($filas.Count) { 'Collapsed' } else { 'Visible' }
    $ui.txtSinCodigos.Text = if ($Ses.Obd) { $(if ($rv -and $rv.FaltaLeer.Count -and $deLaRevision) { "No se pudo leer: $($rv.FaltaLeer -join ', '). Que no aparezcan no quiere decir que el auto no los tenga." } else { 'El auto no informó fallas.' }) } else { 'Todavía no se leyeron fallas.' }
    $ui.txtErrSub.Text = if ($filas.Count) { "$($filas.Count) $(if ($filas.Count -eq 1) { 'código encontrado' } else { 'códigos encontrados' }). Tocá uno para ver qué es y qué decirle al mecánico." } else { 'Las fallas que guardaron las computadoras del auto, explicadas en criollo.' }
    if ($filas.Count) { $ui.lstCodigos.SelectedIndex = 0 } else { Show-DetalleCodigo $null }
}
function New-Chip([string]$Texto, [string]$Fondo, [string]$Tinta) {
    $b = New-Object System.Windows.Controls.Border
    $b.Background = New-Pincel $Fondo; $b.CornerRadius = 9; $b.Padding = '9,2'; $b.Margin = '0,0,6,6'
    $t = New-Object System.Windows.Controls.TextBlock
    $t.Text = $Texto; $t.Foreground = New-Pincel $Tinta; $t.FontSize = 12; $t.FontWeight = 'SemiBold'
    $b.Child = $t
    $b
}
function Show-DetalleCodigo($info) {
    $ui.wpDetChips.Children.Clear()
    foreach ($x in 'lblDetCausas', 'lblDetSintomas', 'bxDetMecanico') { $ui[$x].Visibility = 'Collapsed' }
    $ui.txtDetCausas.Text = ''; $ui.txtDetSintomas.Text = ''; $ui.txtDetQueEs.Text = ''
    $ui.btnDetFicha.Visibility = if ($info) { 'Visible' } else { 'Collapsed' }
    if (-not $info) { $ui.txtDetCodigo.Text = ''; $ui.txtDetTitulo.Text = 'Elegí un código para ver qué es'; return }
    $fi = [McKayCarScan.Fichas]::DeCodigo($info.Codigo, $info.Familia)
    $ui.btnDetFicha.Tag = $fi.Id
    $ui.txtDetCodigo.Text = $info.Codigo
    $ui.txtDetTitulo.Text = $info.Titulo
    $n = Get-Nivel $info.Gravedad
    $txtGrav = switch ($info.Gravedad) { 'problema' { 'Importante' } 'atencion' { 'Revisar' } default { 'Info' } }
    $ui.wpDetChips.Children.Add((New-Chip $txtGrav $n.Fondo $n.Tinta)) | Out-Null
    if ($info.Dificultad) { $ui.wpDetChips.Children.Add((New-Chip "Arreglo: $($info.Dificultad)" $Pal.INFOT $Pal.INFO)) | Out-Null }
    if ($info.ModoEmergencia) { $ui.wpDetChips.Children.Add((New-Chip 'Puede entrar en modo de emergencia' $Pal.WARNT $Pal.WARN)) | Out-Null }
    $sistema = switch ($info.Codigo[0]) { 'P' { 'Motor y caja' } 'C' { 'Chasis' } 'B' { 'Carrocería' } 'U' { 'Comunicación' } }
    $ui.wpDetChips.Children.Add((New-Chip $sistema $Pal.CHIP $Pal.INK2)) | Out-Null
    $ui.wpDetChips.Children.Add((New-Chip "Significado: $($fi.CertezaTexto.ToLower())" $FondoCerteza[$fi.Certeza] $TintaCerteza[$fi.Certeza])) | Out-Null
    $ui.txtDetQueEs.Text = if ($info.QueEs) { $info.QueEs } else { 'Todavía no hay una explicación detallada para este código. El título dice qué parte del auto avisó la falla.' }
    if ($info.Causas.Count) { $ui.lblDetCausas.Visibility = 'Visible'; $ui.txtDetCausas.Text = (@($info.Causas) | ForEach-Object { "• $_" }) -join "`n" }
    if ($info.Sintomas.Count) { $ui.lblDetSintomas.Visibility = 'Visible'; $ui.txtDetSintomas.Text = (@($info.Sintomas) | ForEach-Object { "• $_" }) -join "`n" }
    if ($info.Mecanico) { $ui.bxDetMecanico.Visibility = 'Visible'; $ui.txtDetMecanico.Text = $info.Mecanico }
}
$ui.lstCodigos.Add_SelectionChanged({ $sel = $ui.lstCodigos.SelectedItem; if ($sel) { Show-DetalleCodigo $sel.Info } })
$ui.btnLeerErrores.Add_Click({
    if (-not $Ses.Obd) { $ui.txtErrSub.Text = 'Primero conectá el adaptador en «Inicio y conexión».'; return }
    Stop-Vivo
    Start-Tarea ($Ses.LeerCodigos()) $ui.txtErrSub $ui.pbRev {
        param($t)
        if ($t.Error) { Set-Codigos @(); $ui.txtSinCodigos.Text = 'No se pudieron leer los errores.'; $ui.txtErrSub.Text = $t.Error; return }
        Set-Codigos $t.Resultado
        if ($Ses.FaltoLeer) { $ui.txtErrSub.Text = "Ojo, no se pudo leer: $($Ses.FaltoLeer). Puede haber más errores que estos." }
    }
})

# Buscador de códigos (barra de arriba, Ctrl K): anda sin el auto conectado
function Find-Codigo([string]$Texto) {
    $Texto = $Texto.Trim()
    if ($Texto.Length -lt 2) { return }
    Show-Pagina 'navErrores'
    $res = @([McKayCarScan.Sesion]::Buscar($Texto, 80))
    if ($Texto -match '^[PCBUpcbu][0-9A-Fa-f]{4}$' -and -not ($res | Where-Object { $_.Codigo -eq $Texto.ToUpper() })) { $deMarca = @([McKayCarScan.CodigosDb]::DeMarcas | Where-Object { $_.Codigo -eq $Texto.ToUpper() }); $res = $(if ($deMarca.Count) { $deMarca } else { @([McKayCarScan.CodigosDb]::Buscar($Texto.ToUpper())) }) + $res }
    $ui.lstCodigos.ItemsSource = @(foreach ($i in $res) { ConvertTo-FilaCodigo $i $(if ($i.Familia) { "Propio de la marca: $(@{ vw = 'Volkswagen, Audi, Seat'; ford = 'Ford'; toyota = 'Toyota'; gm = 'Chevrolet'; nissan = 'Nissan'; honda = 'Honda'; fiat = 'Fiat'; fca = 'Jeep, Dodge, Chrysler, Ram'; hyundai = 'Hyundai, Kia'; mercedes = 'Mercedes-Benz'; mitsubishi = 'Mitsubishi' }[$i.Familia])" } else { 'Resultado de la búsqueda' }) })
    $ui.txtSinCodigos.Visibility = if ($res.Count) { 'Collapsed' } else { 'Visible' }
    $ui.txtSinCodigos.Text = "No encontré códigos con «$Texto»."
    $ui.txtErrSub.Text = "Búsqueda: «$Texto» ($(if ($res.Count -eq 1) { '1 resultado' } else { "$($res.Count) resultados" })). «Volver a leer» muestra los errores del auto."
    if ($res.Count) { $ui.lstCodigos.SelectedIndex = 0 }
}
$ui.txtBuscar.Add_TextChanged({ $ui.txtBuscarPh.Visibility = if ($ui.txtBuscar.Text) { 'Collapsed' } else { 'Visible' } })
$ui.txtBuscar.Add_KeyDown({ param($s, $e) if ($e.Key -eq 'Return') { Find-Codigo $ui.txtBuscar.Text; $e.Handled = $true } })
$Win.Add_PreviewKeyDown({ param($s, $e)
    if ($e.Key -eq 'K' -and ([System.Windows.Input.Keyboard]::Modifiers -band [System.Windows.Input.ModifierKeys]::Control)) { $ui.txtBuscar.Focus() | Out-Null; $ui.txtBuscar.SelectAll(); $e.Handled = $true }
})

# --- Datos en vivo ------------------------------------------------------------------------------------------
$script:Tiles = @{}
$script:GrupoVivo = 'importante'
foreach ($n in 'tabVivoImportante', 'tabVivoMezcla', 'tabVivoAire', 'tabVivoTodo') { $ui[$n].Add_Checked({ param($s) $script:GrupoVivo = [string]$s.Tag; Update-PidsVivo; $ui.svVivo.ScrollToTop() }) }
function Update-ListaVivo {
    $o = $Ses.Obd
    if (-not $script:TareaVivo) { $ui.btnVivo.IsEnabled = [bool]($o -and -not $script:Tarea -and -not $script:TareaManejo) }
    if (-not $script:TareaVivo -and -not $script:TareaManejo) { $ui.txtVivoVacio.Text = 'Conectá el adaptador para ver los datos en vivo.'; Update-PidsVivo }
}
# Se lee solo lo que se está mirando (y las vueltas, la temperatura y la velocidad, que hacen falta para opinar): así va más rápido
function Update-PidsVivo {
    $l = New-Object 'System.Collections.Generic.List[int]'
    $ver = @(if ($Ses.Obd) { [McKayCarScan.Vivo]::Grupo($script:GrupoVivo, $Ses.Obd) })
    foreach ($p in $ver) { $l.Add([int]$p) }
    foreach ($p in 0x0C, 0x05, 0x0D) { if ($Ses.Obd -and $Ses.Obd.Soporta($p) -and -not $l.Contains($p)) { $l.Add($p) } }
    $Ses.PidsEnVivo = $l
    New-Tiles $ver
    $ui.txtVivoVacio.Visibility = if ($ver.Count) { 'Collapsed' } else { 'Visible' }
    if ($Ses.Obd -and -not $ver.Count) { $ui.txtVivoVacio.Text = if ($script:GrupoVivo -eq 'mezcla') { 'Este auto no informa la mezcla (en los diésel es normal).' } else { 'Este auto no informa estos datos.' } }
}
# Una tarjeta por dato: el valor grande, si está normal, raro o mal (y por qué), y la línea sobre la franja normal
function New-Tiles($Ver) {
    $ui.ugVivo.Children.Clear()
    $script:Tiles = @{}
    foreach ($idPid in $Ver) {
        $card = New-Object System.Windows.Controls.ContentControl
        $card.Style = $Win.FindResource('Card'); $card.Margin = '0,0,12,12'; $card.Padding = '18,14'
        $sp = New-Object System.Windows.Controls.StackPanel
        $dk = New-Object System.Windows.Controls.DockPanel
        $chip = New-Object System.Windows.Controls.Border; $chip.CornerRadius = 9; $chip.Padding = '11,2'; $chip.VerticalAlignment = 'Center'; $chip.Visibility = 'Collapsed'
        $chipT = New-Object System.Windows.Controls.TextBlock; $chipT.FontSize = 13.5; $chipT.FontWeight = 'SemiBold'; $chip.Child = $chipT
        [System.Windows.Controls.DockPanel]::SetDock($chip, 'Right')
        $t1 = New-Object System.Windows.Controls.TextBlock; $t1.Text = [McKayCarScan.Vivo]::Nombre($idPid); $t1.FontSize = 14.5; $t1.FontWeight = 'SemiBold'; $t1.Foreground = New-Pincel $Pal.INK2; $t1.TextTrimming = 'CharacterEllipsis'; $t1.VerticalAlignment = 'Center'
        [void]$dk.Children.Add($chip); [void]$dk.Children.Add($t1)
        $fila = New-Object System.Windows.Controls.StackPanel; $fila.Orientation = 'Horizontal'
        $t2 = New-Object System.Windows.Controls.TextBlock; $t2.Text = '—'; $t2.FontSize = 32; $t2.FontWeight = 'SemiBold'; $t2.FontFamily = 'Segoe UI Variable Display, Segoe UI'
        $t3 = New-Object System.Windows.Controls.TextBlock; $t3.Text = ''; $t3.FontSize = 14.5; $t3.Foreground = New-Pincel $Pal.MUTE; $t3.Margin = '7,0,0,6'; $t3.VerticalAlignment = 'Bottom'
        [void]$fila.Children.Add($t2); [void]$fila.Children.Add($t3)
        $gr = New-Object McKayCarScan.GraficoBanda; $gr.Margin = '0,6,0,0'
        $t4 = New-Object System.Windows.Controls.TextBlock; $t4.FontSize = 13; $t4.Foreground = New-Pincel $Pal.MUTE; $t4.Margin = '0,8,0,0'; $t4.TextWrapping = 'Wrap'; $t4.Text = 'Tocá «Empezar» para verlo.'
        foreach ($x in $dk, $fila, $gr, $t4) { [void]$sp.Children.Add($x) }
        $card.Content = $sp
        [void]$ui.ugVivo.Children.Add($card)
        $script:Tiles[$idPid] = @{ Valor = $t2; Unidad = $t3; Grafico = $gr; Motivo = $t4; Chip = $chip; ChipT = $chipT }
    }
    Set-ColumnasVivo
}
function Set-ColumnasVivo { $w = $ui.svVivo.ActualWidth; $ui.ugVivo.Columns = if ($w -gt 1250 -and $script:Tiles.Count -gt 4) { 3 } elseif ($w -gt 640) { 2 } else { 1 } }
$ui.svVivo.Add_SizeChanged({ param($s, $e) if ($e.WidthChanged) { Set-ColumnasVivo } })
function Update-Vivo {
    $leyendo = [bool]($script:TareaVivo -or $script:TareaManejo)
    $ctx = $Ses.Contexto()
    foreach ($idPid in @($script:Tiles.Keys)) {
        $tl = $script:Tiles[$idPid]
        $v = $Ses.ValorDe($idPid)
        if ($Ses.SinDato($idPid, $leyendo)) { $tl.Valor.Text = '—'; $tl.Unidad.Text = 'sin datos'; $tl.Valor.Foreground = New-Pincel $Pal.MUTE; $tl.Chip.Visibility = 'Collapsed'; $tl.Motivo.Text = 'El auto dejó de mandarlo.'; continue }
        if (-not $v) { if ($leyendo) { $tl.Motivo.Text = 'Esperando el dato...' }; continue }
        $esp = $v.Texto.LastIndexOf(' ')
        if ($esp -gt 0) { $tl.Valor.Text = $v.Texto.Substring(0, $esp); $tl.Unidad.Text = $v.Texto.Substring($esp + 1) } else { $tl.Valor.Text = $v.Texto; $tl.Unidad.Text = '' }
        $h = $Ses.HistoriaDe($idPid)
        $e = [McKayCarScan.Vivo]::Juzgar($idPid, $v.Valor, $h, $ctx)
        $n = Get-Nivel $e.Nivel
        $tl.Valor.Foreground = New-Pincel $(if ($e.Nivel -in 'problema', 'atencion') { $n.Tinta } else { $Pal.INK })
        $tl.Chip.Visibility = if ($e.Palabra) { 'Visible' } else { 'Collapsed' }
        $tl.Chip.Background = New-Pincel $n.Fondo; $tl.ChipT.Text = $e.Palabra; $tl.ChipT.Foreground = New-Pincel $n.Tinta
        $tl.Motivo.Text = $e.Motivo; $tl.Motivo.Foreground = New-Pincel $(if ($e.Nivel -in 'problema', 'atencion') { $Pal.INK2 } else { $Pal.MUTE })
        $min = 0.0; $max = 0.0; [McKayCarScan.Vivo]::Eje($idPid, [ref]$min, [ref]$max)
        $tl.Grafico.Poner($h, $min, $max, $e)
    }
}
$RelojVivo = New-Object System.Windows.Threading.DispatcherTimer
$RelojVivo.Interval = [TimeSpan]::FromMilliseconds(400)
$RelojVivo.Add_Tick({
    if ($script:TareaVivo -and $script:TareaVivo.Terminada -and $script:TareaVivo.Error) { $ui.txtVivoVacio.Text = $script:TareaVivo.Error; $ui.txtVivoVacio.Visibility = 'Visible'; $Ses.MarcarPerdido(); Update-Vivo; Stop-Vivo; return }
    if ($script:TareaManejo) { $ui.txtManejoEstado.Text = $script:TareaManejo.Paso }
    Update-Vivo
})
function Stop-Vivo {
    if ($script:TareaVivo) { $script:TareaVivo.Cancelada = $true; $script:TareaVivo.Esperar(3000); $script:TareaVivo = $null }
    if (-not $script:TareaManejo) { $RelojVivo.Stop() }
    $ui.txtVivoBtn.Text = 'Empezar'; $ui.txtVivoIco.Text = [string][char]0xE768
}
$ui.btnVivo.Add_Click({
    if ($script:TareaManejo) { return }
    if ($script:TareaVivo) { Stop-Vivo; return }
    if (-not $Ses.Obd) { return }
    Update-PidsVivo
    $script:TareaVivo = $Ses.EnVivoIniciar()
    $RelojVivo.Start()
    $ui.txtVivoBtn.Text = 'Pausar'; $ui.txtVivoIco.Text = [string][char]0xE769
})

# Batería al arrancar: mide la tensión seguido mientras la persona le da arranque
$InstruccionesBateria = 'Con el motor apagado y el contacto puesto, tocá «Empezar la prueba». Cuando la app te avise, dale arranque y dejalo en marcha. Si está frío, mejor: es cuando más se le exige.'
$GraficoBateria = New-Object McKayCarScan.GraficoArranque
$ui.ccBateria.Content = $GraficoBateria
function Reset-Bateria {
    $ui.bxBateria.Visibility = 'Collapsed'
    $ui.txtBatTitulo.Text = 'Batería al arrancar'; $ui.txtBatTitulo.Foreground = New-Pincel $Pal.INK
    $ui.txtBatTexto.Text = $InstruccionesBateria
    foreach ($x in 'txtBatPaso', 'pbBateria', 'ccBateria', 'ugBateria', 'btnBatFicha') { $ui[$x].Visibility = 'Collapsed' }
    $ui.btnBatEmpezar.Content = 'Empezar la prueba'
}
Reset-Bateria
$ui.btnBateria.Add_Click({ $ui.bxBateria.Visibility = 'Visible'; $ui.svVivo.ScrollToTop() })
$ui.btnBatCerrar.Add_Click({ if ($script:Tarea -and $script:Tarea.Bateria) { $script:Tarea.T.Cancelada = $true }; $ui.bxBateria.Visibility = 'Collapsed' })
function Show-BateriaMidiendo($T) {
    $ya = $T.Paso -like '¡Ahora!*'
    $ui.txtBatPaso.Foreground = New-Pincel $(if ($ya) { $Pal.WARN } else { $Pal.INK })
    $p = $Ses.BateriaMidiendo
    if ($p) { $GraficoBateria.Poner($p); $ui.ccBateria.Visibility = 'Visible' }
}
function Show-Bateria($p) {
    $n = Get-Nivel $p.Nivel
    $ui.txtBatTitulo.Text = $(if ($p.EsVirtual) { '[Prueba con auto virtual] ' } else { '' }) + $p.Titulo; $ui.txtBatTitulo.Foreground = New-Pincel $n.Tinta
    $ui.txtBatTexto.Text = "$($p.Detalle)`n$([McKayCarScan.Certezas]::Texto($p.Certeza)): $($p.Porque)"
    $GraficoBateria.Poner($p)
    $ui.ccBateria.Visibility = if ($p.Puntos.Count -ge 2) { 'Visible' } else { 'Collapsed' }
    $v = { param($x) if ([double]::IsNaN($x)) { '—' } else { "$($x.ToString('N1', $es)) V" } }
    $ui.txtBatAntes.Text = & $v $p.Reposo; $ui.txtBatAbajo.Text = & $v $p.Sostenida; $ui.txtBatDespues.Text = & $v $p.Despues
    $ui.txtBatAbajo.Foreground = New-Pincel $(if ($p.Nivel -eq 'info') { $Pal.INK } else { $n.Tinta })
    $ui.ugBateria.Visibility = 'Visible'; $ui.btnBatFicha.Visibility = 'Visible'; $ui.btnBatEmpezar.Content = 'Repetir la prueba'
}
$ui.btnBatEmpezar.Add_Click({
    if ($script:Tarea -and $script:Tarea.Bateria) { $script:Tarea.T.Cancelada = $true; $ui.btnBatEmpezar.IsEnabled = $false; return }
    if ($script:Tarea -or $script:TareaManejo) { return }
    if (-not $Ses.Obd) { $ui.txtBatTexto.Text = 'Primero conectá el adaptador en «Inicio y conexión».'; return }
    Stop-Vivo
    Reset-Bateria; $ui.bxBateria.Visibility = 'Visible'; $ui.txtBatPaso.Visibility = 'Visible'; $GraficoBateria.Poner($null)
    Start-Tarea ($Ses.ProbarBateria()) $ui.txtBatPaso $ui.pbBateria {
        param($t)
        $ui.txtBatPaso.Visibility = 'Collapsed'; $ui.btnBatEmpezar.Content = 'Empezar la prueba'
        if ($t.Error) { $ui.txtBatTexto.Text = $t.Error; $ui.ccBateria.Visibility = 'Collapsed'; return }
        if (-not $t.Resultado) { $ui.txtBatTexto.Text = "Prueba cancelada. $InstruccionesBateria"; $ui.ccBateria.Visibility = 'Collapsed'; return }
        Show-Bateria $t.Resultado
        if ($Ses.Ultima) { Show-Revision $Ses.Ultima }
    }
    $script:Tarea.Bateria = $true
    $ui.btnBatEmpezar.Content = 'Cancelar'; $ui.btnBatEmpezar.IsEnabled = $true
})

# Prueba de manejo: graba mientras se maneja y después analiza el recorrido
function Show-Manejo($r) {
    $nv = Get-Nivel $r.Resultado
    $ui.txtManejoTitulo.Text = $(if ($r.EsRegistro) { if ($r.EsSimulado) { '[Registro de auto virtual] ' } else { '[Registro guardado] ' } } elseif ($r.EsVirtual) { '[Prueba con auto virtual] ' } else { '' }) + $r.ResultadoTexto
    $ui.txtManejoTitulo.Foreground = New-Pincel $nv.Tinta
    $ui.txtManejoEstado.Text = ('{0:N1} min · {1:N1} km aprox. · velocidad máxima {2:N0} km/h · {3:N0} lecturas · {4}' -f $r.Minutos, $r.KmAprox, $r.VelMax, $r.Muestras, $(if ($r.EsSimulado) { 'es una prueba, no va al historial' } else { 'guardada en el historial' }))
    $ui.icManejo.ItemsSource = @(foreach ($h in $r.Hallazgos) { $n = Get-Nivel $h.Nivel; [pscustomobject]@{ Titulo = $h.Titulo; Detalle = $h.Detalle; Fondo = $n.Fondo; Tinta = $n.Tinta; Icono = $n.Icono } })
    $ui.btnManejoInforme.Visibility = if ($Ses.UltimoInformeManejo) { 'Visible' } else { 'Collapsed' }
    # Gráficos del recorrido: vueltas y velocidad, temperatura, batería y mezcla, con el tiempo en minutos
    $ui.ugManejo.Children.Clear()
    $ms = @($Ses.Manejo.Muestras)
    foreach ($g in @(
            @('Vueltas y velocidad', @(@(0x0C, 'RPM', '#4A9BE8', 0, 7000), @(0x0D, 'Velocidad', '#3CC48E', 0, 160))),
            @('Temperatura del motor', @(, @(0x05, 'Temperatura °C', '#E5A84A', 40, 120))),
            @('Carga de la batería', @(, @(0x42, 'Tensión V', '#66ADF0', 11, 15.5))),
            @('Corrección de mezcla', @(@(0x06, 'Corta %', '#F2756A', -30, 30), @(0x07, 'Larga %', '#E5A84A', -30, 30))))) {
        $series = New-Object 'System.Collections.Generic.List[McKayCarScan.Serie]'
        foreach ($d in $g[1]) {
            $s = New-Object McKayCarScan.Serie
            $s.Nombre = $d[1]; $s.Color = $d[2]; $s.Min = $d[3]; $s.Max = $d[4]
            foreach ($m in $ms) { $v = $m.V($d[0]); if (-not [double]::IsNaN($v)) { $s.X.Add($m.Segundos / 60); $s.Y.Add($v) } }
            if ($s.Y.Count -ge 2) { $series.Add($s) }
        }
        if ($series.Count -eq 0) { continue }
        $gr = New-Object McKayCarScan.GraficoLineas(330, 190)
        $gr.EjeX = "$($g[0]) · minutos de manejo"
        $gr.Poner($series)
        $b = New-Object System.Windows.Controls.Border
        $b.Margin = '4'; $b.Padding = '6'; $b.CornerRadius = 8; $b.Background = New-Pincel $Pal.SUR; $b.Child = $gr
        [void]$ui.ugManejo.Children.Add($b)
    }
    $png = ConvertTo-Png64 $ui.ugManejo
    if ($png) { [McKayCarScan.Historial]::AgregarImagen($Ses.UltimoInformeManejo, $png) }
}
function Stop-Manejo {
    $t = $script:TareaManejo
    if (-not $t) { return }
    $t.Cancelada = $true; $t.Esperar(5000)
    $script:TareaManejo = $null
    $RelojVivo.Stop()
    $ui.txtGrabarBtn.Text = 'Grabar prueba de manejo'; $ui.txtGrabarIco.Text = [string][char]0xE7C8
    $ui.btnVivo.IsEnabled = $true
    $ui.txtManejoTitulo.Text = 'Analizando la prueba de manejo...'
    $ui.txtManejoTitulo.Foreground = New-Pincel $Pal.INK
    Start-Tarea ($Ses.ManejoTerminar()) $ui.txtManejoEstado $ui.pbManejo {
        param($t)
        if ($t.Error) { $ui.txtManejoEstado.Text = $t.Error; return }
        Show-Manejo $t.Resultado
        Update-Historial
    }
}
$ui.btnGrabar.Add_Click({
    if ($script:TareaManejo) { Stop-Manejo; return }
    if (-not $Ses.Obd) { $ui.txtVivoVacio.Text = 'Primero conectá el adaptador en «Inicio y conexión».'; $ui.txtVivoVacio.Visibility = 'Visible'; return }
    if ($script:Tarea) { return }
    Stop-Vivo
    Update-PidsVivo
    $script:TareaManejo = $Ses.ManejoIniciar($(if ($script:Revision) { $script:Revision.Patente } else { (Get-DatosNuevos).Patente }))
    $RelojVivo.Start()
    $ui.bxManejo.Visibility = 'Visible'
    $ui.txtManejoTitulo.Text = 'Grabando la prueba de manejo'
    $ui.txtManejoTitulo.Foreground = New-Pincel $Pal.BAD
    $ui.txtManejoEstado.Text = 'Manejá normal unos 10 minutos: en ciudad, alguna acelerada y un rato parado en ralentí. Cuando termines, tocá «Terminar y analizar». No cierres la tapa de la notebook: se suspende y se corta.'
    $ui.icManejo.ItemsSource = $null
    $ui.btnManejoInforme.Visibility = 'Collapsed'
    $ui.txtGrabarBtn.Text = 'Terminar y analizar'; $ui.txtGrabarIco.Text = [string][char]0xE71A
    $ui.btnVivo.IsEnabled = $false
    Set-Ocupado $false      # con la prueba grabando, deja prendido solo el botón para terminarla
})
$ui.btnManejoInforme.Add_Click({ if ($Ses.UltimoInformeManejo -and (Test-Path $Ses.UltimoInformeManejo)) { Start-Process $Ses.UltimoInformeManejo } })

# --- Ficha del auto -----------------------------------------------------------------------------------------
function Update-Ficha($rv) {
    $na = 'El auto no lo informa'
    function Num($v, $u) { if ([double]::IsNaN($v)) { 'El auto no lo informa' } else { $v.ToString('N0', $es) + $u } }
    function Dato($n, $v) { [pscustomobject]@{ Nombre = $n; Valor = $v } }
    $a = $rv.Auto
    $ui.txtFichaSub.Text = 'Lo que el auto dice de sí mismo.'
    $ui.txtFichaAuto.Text = $a.Titulo
    $ui.imgFicha.Source = [McKayCarScan.Imagenes]::Foto((Get-Forma $rv))
    $ui.btnTecnico.Visibility = 'Visible'
    $ui.icFicha.ItemsSource = @(
        if ($rv.Patente) { Dato 'Patente' $rv.Patente }
        Dato 'Año' $(if ($rv.AnioModelo) { $rv.AnioModelo } else { $na })
        Dato 'Motor' $(if ($a.Motor) { $a.Motor } elseif ($a.MotoresPosibles.Count) { (@($a.MotoresPosibles) -join ' o ') } elseif ($a.Cilindros) { "$($a.Cilindros) cilindros" } else { 'No se sabe' })
        Dato 'Combustible' $(if ($rv.Combustible) { $rv.Combustible } else { $na })
        Dato 'Número de chasis' $(if ($rv.Vin) { $rv.Vin } else { $na })
        Dato 'Kilómetros' $(if ([double]::IsNaN($rv.Km.Referencia)) { $na } else { "$($rv.Km.Referencia.ToString('N0', $es)) km" })
        Dato 'Fabricado por' $(if ($rv.Marca) { $rv.Marca } else { 'No se sabe' })
    )
    $ui.icContadores.ItemsSource = @(
        Dato 'Km andados' $(if ($rv.KmDesdeBorrado -ge 65535) { 'No lleva la cuenta, o está en el máximo' } else { Num $rv.KmDesdeBorrado ' km' })
        Dato 'Arranques' (Num $rv.ArranquesDesdeBorrado '')
        Dato 'Tiempo de motor' $(if ([double]::IsNaN($rv.MinutosDesdeBorrado)) { $na } elseif ($rv.MinutosDesdeBorrado -ge 120) { "$([Math]::Round($rv.MinutosDesdeBorrado / 60).ToString('N0', $es)) horas" } else { "$($rv.MinutosDesdeBorrado) minutos" })
        Dato 'Km con la luz de falla prendida' (Num $rv.KmConLuz ' km')
    )
    $ui.icTecnico.ItemsSource = @(
        Dato 'Modelo' $(if ($a.Reconocido) { "$($a.Marca) $($a.Modelo) ($($a.Como))" } else { 'Sin reconocer' })
        Dato 'Cilindros' $(if ($a.Cilindros) { "$($a.Cilindros) ($($a.ComoCilindros))" } else { 'No se sabe' })
        Dato 'Norma OBD' $(if ($rv.Norma) { $rv.Norma } else { '—' })
        Dato 'Protocolo' $rv.Protocolo
        Dato 'Calibración del motor' $(if ($rv.Calibraciones.Count) { $rv.Calibraciones -join ', ' } else { '—' })
        Dato 'Computadoras' ((@($rv.Computadoras) + @($rv.Modulos | Where-Object { $_.Contesto } | ForEach-Object { "$($_.Ecu) · $($_.Nombre)" })) -join "`n")
        Dato 'Arranques del motor, en toda su vida' $(if ($rv.ArranquesComo -eq 'leido') { $rv.Arranques.ToString('N0', $es) } else { '—' })
        Dato 'Horas de motor' $(if ([double]::IsNaN($rv.HorasMotor)) { '—' } else { $rv.HorasMotor.ToString('N0', $es) })
        Dato 'Minutos con la luz de falla' (Num $rv.MinutosConLuz ' min')
        Dato 'Adaptador' $rv.Adaptador
    )
    $ui.icSensores.ItemsSource = @(foreach ($v in $rv.Instantaneos) { Dato $v.Nombre $v.Texto })
    $ui.icModo06.ItemsSource = @(foreach ($p in $rv.Modo06) {
        $n = if ($p.SinHacer) { $Nivel.info } elseif ($p.Pasa) { $Nivel.ok } else { $Nivel.atencion }
        [pscustomobject]@{ Nombre = $p.Nombre; Estado = $p.Detalle; Icono = $n.Icono; Tinta = $n.Tinta }
    })
    $ui.txtModo06.Text = if ($rv.Modo06.Count) { "Lo que midió la computadora en sus pruebas ($($rv.Modo06.Count)). Muestra fallas antes de que aparezca un código, aunque hayan borrado los errores." } else { 'Este auto no informa los autochequeos detallados (es normal en autos viejos o por K-line).' }
    $ui.icMonitores.ItemsSource = @(if ($rv.Monitores) {
        foreach ($m in $rv.Monitores.Lista) {
            $n = if ($m.Completo) { $Nivel.ok } else { $Nivel.atencion }
            [pscustomobject]@{ Nombre = $m.Nombre; Estado = $(if ($m.Completo) { 'Completo' } else { 'Sin terminar' }); Icono = $n.Icono; Tinta = $n.Tinta }
        }
    })
}

$ui.btnTecnico.Add_Click({ $si = $ui.spTecnico.Visibility -eq 'Collapsed'; $ui.spTecnico.Visibility = if ($si) { 'Visible' } else { 'Collapsed' }; $ui.btnTecnico.Content = if ($si) { 'Ocultar lo técnico' } else { 'Ver lo técnico (para el mecánico)' } })
# --- Historial ----------------------------------------------------------------------------------------------
function ConvertTo-FilaHistorial($e) {
    $n = Get-Nivel $e.Resultado
    # Las revisiones de versiones anteriores no guardaban la imagen: se busca por la marca
    $img = [McKayCarScan.Imagenes]::DelHistorial($e.Imagen, $e.Modelo)
    $nombre = if ($e.Modelo) { $e.Modelo } elseif ($e.Marca) { "$($e.Marca) $($e.Anio)".Trim() } else { "Auto sin identificar $(if ($e.Anio) { "($($e.Anio))" })".Trim() }
    $tit = (@($(if ($e.Tipo -eq 'manejo') { 'Prueba de manejo' }), $nombre, $e.Patente) | Where-Object { $_ }) -join ' · '
    $km = if ($e.Km) { "$(([double]$e.Km).ToString('N0', $es)) km$(switch ($e.KmResultado) { 'nocoincide' { ' (no coinciden)' } 'coincide' { ' (coinciden)' } 'revisar' { ' (para revisar)' } })" }
    $fallas = if ($e.Tipo -eq 'manejo') { $null } elseif ($e.Codigos -eq 0) { 'Sin fallas' } elseif ($e.Codigos -eq 1) { '1 falla' } else { "$($e.Codigos) fallas" }
    [pscustomobject]@{ Titulo = $(if ($tit) { $tit } else { 'Auto sin identificar' }); Resultado = $e.ResultadoTexto; Sub = (@($fallas, $km, $(if ($e.EsRegistro) { 'registro guardado' })) | Where-Object { $_ }) -join ' · '; FechaTexto = $e.FechaTexto; Archivo = $e.Archivo; Tinta = $n.Tinta; Foto = [McKayCarScan.Imagenes]::Miniatura($img) }
}
function Update-Historial {
    $l = @(foreach ($e in [McKayCarScan.Historial]::Leer()) { ConvertTo-FilaHistorial $e })
    $ui.lstHistorial.ItemsSource = $l
    foreach ($x in 'spHistVacio', 'txtHistVacio') { $ui[$x].Visibility = if ($l.Count) { 'Collapsed' } else { 'Visible' } }
    foreach ($x in 'cdHist', 'spHistBotones', 'txtHistSub') { $ui[$x].Visibility = if ($l.Count) { 'Visible' } else { 'Collapsed' } }
}
# En Inicio, sin auto conectado: los tres últimos
function Update-Ultimos {
    $l = @(if (-not ($Ses.Obd -and $Ses.Obd.Conectado)) { foreach ($e in @([McKayCarScan.Historial]::Leer() | Select-Object -First 3)) { ConvertTo-FilaHistorial $e } })
    $ui.icUltimos.ItemsSource = $l
    $ui.spUltimos.Visibility = if ($l.Count) { 'Visible' } else { 'Collapsed' }
}
$ui.btnHistConectar.Add_Click({ Show-Pagina 'navInicio' })
$abrirHist = { $s = $ui.lstHistorial.SelectedItem; if ($s) { Start-Process $s.Archivo } }
$ui.lstHistorial.Add_MouseDoubleClick($abrirHist)
$ui.btnHistAbrir.Add_Click($abrirHist)
$ui.btnHistCarpeta.Add_Click({ New-Item -ItemType Directory ([McKayCarScan.Historial]::Carpeta) -Force | Out-Null; Start-Process explorer.exe ([McKayCarScan.Historial]::Carpeta) })

# --- Autos: imágenes por modelo y listado de ARCA -------------------------------------------------------------
$TodasMarcas = 'Todas las marcas'; $TodosModelos = 'Todos los modelos'; $TodosAnios = 'Todos los años'; $TodasCarr = 'Todas las carrocerías'
$script:LlenandoAutos = $false; $script:ArcaLista = $false
function Set-Opciones($cb, [string]$Primera, $Opciones, [string]$Elegida) {
    $cb.Items.Clear(); [void]$cb.Items.Add($Primera)
    foreach ($o in $Opciones) { [void]$cb.Items.Add([string]$o) }
    $cb.SelectedItem = if ($Elegida -and $cb.Items.Contains($Elegida)) { $Elegida } else { $Primera }
}
function Get-Opcion($cb) { if ($cb.SelectedIndex -le 0) { '' } else { [string]$cb.SelectedItem } }
# Al cambiar de pestaña se rearman las marcas; se conserva la elegida si también está en la otra
function Update-PestanaAutos {
    $arca = [bool]$ui.tabArca.IsChecked
    if ($arca -and -not $script:ArcaLista) {
        [McKayCarScan.Catalogo]::CargarArca((Join-Path $AppDir 'datos\arca.tsv')); $script:ArcaLista = $true
    }
    $script:LlenandoAutos = $true
    try {
        Set-Opciones $ui.cbAutosMarca $TodasMarcas $(if ($arca) { [McKayCarScan.Catalogo]::Distintos('marca', '') } else { [McKayCarScan.Catalogo]::MarcasConImagen() }) (Get-Opcion $ui.cbAutosMarca)
        if ($arca) {
            Set-Opciones $ui.cbArcaModelo $TodosModelos $(if (Get-Opcion $ui.cbAutosMarca) { [McKayCarScan.Catalogo]::Distintos('modelo', (Get-Opcion $ui.cbAutosMarca)) }) (Get-Opcion $ui.cbArcaModelo)
            if (-not $ui.cbArcaAnio.Items.Count) { Set-Opciones $ui.cbArcaAnio $TodosAnios (2025..2001) '' }
            if (-not $ui.cbArcaCarr.Items.Count) { Set-Opciones $ui.cbArcaCarr $TodasCarr ([McKayCarScan.Catalogo]::Distintos('carroceria', '')) '' }
        }
    } finally { $script:LlenandoAutos = $false }
    foreach ($n in 'cbArcaModelo', 'cbArcaAnio', 'cbArcaCarr', 'btnArcaExcel', 'ccArca') { $ui[$n].Visibility = if ($arca) { 'Visible' } else { 'Collapsed' } }
    $ui.cbArcaModelo.IsEnabled = [bool](Get-Opcion $ui.cbAutosMarca)
    $ui.svFotos.Visibility = if ($arca) { 'Collapsed' } else { 'Visible' }
    Update-Autos
}
function Update-Autos {
    if ($script:LlenandoAutos) { return }
    $texto = $ui.txtAutosBuscar.Text.Trim(); $marca = Get-Opcion $ui.cbAutosMarca
    $filtra = [bool]($texto -or $marca)
    if ($ui.tabArca.IsChecked) {
        $anio = 0; [void][int]::TryParse((Get-Opcion $ui.cbArcaAnio), [ref]$anio)
        $filtra = $filtra -or $anio -or (Get-Opcion $ui.cbArcaCarr)
        $orden = @($ui.dgArca.Items.SortDescriptions)
        $l = [McKayCarScan.Catalogo]::Buscar($texto, $marca, (Get-Opcion $ui.cbArcaModelo), $anio, (Get-Opcion $ui.cbArcaCarr))
        $ui.dgArca.ItemsSource = $l
        if ($orden.Count) {      # al filtrar se mantiene el orden elegido
            foreach ($o in $orden) { $ui.dgArca.Items.SortDescriptions.Add($o); foreach ($c in $ui.dgArca.Columns) { $q = if ($c.SortMemberPath) { $c.SortMemberPath } else { $c.Binding.Path.Path }; if ($q -eq $o.PropertyName) { $c.SortDirection = $o.Direction } } }
        }
        $ui.txtArcaVacio.Visibility = if ($l.Count) { 'Collapsed' } else { 'Visible' }
        $total = [McKayCarScan.Catalogo]::CantidadArca
        $ui.txtAutosSub.Text = if ($filtra) { "$($l.Count.ToString('N0', $Es)) de $($total.ToString('N0', $Es)) versiones." } else { "$($total.ToString('N0', $Es)) versiones de autos y pickups, con su valor fiscal." }
    } else {
        $g = @([McKayCarScan.Catalogo]::Grupos($texto, $marca))
        $n = 0; foreach ($x in $g) { $n += $x.Autos.Count }
        # Las primeras se ven enseguida y las demás se van sumando: todas juntas dejaban la ventana dura un par de segundos
        $RelojCartas.Stop(); $script:Cartas = New-Object 'System.Collections.ObjectModel.ObservableCollection[object]'; $script:CartasFaltan = New-Object 'System.Collections.Generic.Queue[object]'
        foreach ($x in $g) { if ($script:Cartas.Count -lt 12) { $script:Cartas.Add($x) } else { $script:CartasFaltan.Enqueue($x) } }
        $ui.icAutos.ItemsSource = $script:Cartas; $ui.svFotos.ScrollToTop()
        if ($script:CartasFaltan.Count) { $RelojCartas.Start() }
        $nTxt = if ($n -eq 1) { '1 imagen' } else { "$n imágenes" }; $mTxt = if ($g.Count -eq 1) { '1 modelo' } else { "$($g.Count) modelos" }
        $ui.txtAutosSub.Text = if (-not $n) { 'No hay ninguna imagen con ese nombre.' } else { "$nTxt de $mTxt. Son ilustraciones, no fotos." }
        $falta = @([McKayCarScan.Catalogo]::SinImagenPropia())
        $ui.txtSinImagen.Text = if ($filtra -or -not $falta.Count) { '' } else { "Todavía sin imagen de ese modelo ($($falta.Count)), se muestra una silueta: $($falta -join ', ')." }
    }
    $ui.txtAutosPh.Visibility = if ($ui.txtAutosBuscar.Text) { 'Collapsed' } else { 'Visible' }
    $ui.btnAutosLimpiar.Visibility = if ($filtra) { 'Visible' } else { 'Collapsed' }
}
$RelojCartas = New-Object System.Windows.Threading.DispatcherTimer; $RelojCartas.Interval = [TimeSpan]::FromMilliseconds(40)
$RelojCartas.Add_Tick({
    foreach ($k in 1..4) { if ($script:CartasFaltan.Count) { $script:Cartas.Add($script:CartasFaltan.Dequeue()) } }
    if (-not $script:CartasFaltan.Count) { $RelojCartas.Stop() }
})
# Mientras se escribe se espera un momento, para no buscar en cada letra
# --- Pantalla «Piezas»: el muestrario. No usa nada de ningún auto ---
function Update-Muestra {
    $color = @('tabMuestraG', 'tabMuestraR', 'tabMuestraA', 'tabMuestraV' | Where-Object { $ui[$_].IsChecked })[0]; $color = [string]$ui[$color].Tag
    $l = @([McKayCarScan.Muestrario]::Filtrar($ui.txtMuestraBuscar.Text.Trim()))
    $grupos = New-Object 'System.Collections.Generic.List[object]'
    foreach ($g in @($l | ForEach-Object Grupo | Select-Object -Unique)) {
        $c = @(foreach ($x in $l) { if ($x.Grupo -eq $g) { $k = New-Object McKayCarScan.CartaPieza; $k.Id = $x.Id; $k.Titulo = $x.Titulo; $k.Color = $color; $k.Pie = $(if ($x.Partes.Count -gt 1) { "$($x.Partes.Count) partes" } else { '1 parte' }); $k } })
        $grupos.Add([pscustomobject]@{ Titulo = $g; Cuenta = $(if ($c.Count -eq 1) { '1 imagen' } else { "$($c.Count) imágenes" }); Piezas = $c })
    }
    $ui.icMuestra.ItemsSource = $grupos
    $total = [McKayCarScan.Muestrario]::Todas.Count
    $ui.txtMuestraSub.Text = if (-not $l.Count) { 'No hay ninguna pieza con ese nombre.' } elseif ($l.Count -lt $total) { "$($l.Count) de $total. Tocá una para verla grande." } else { "Las $total que tiene la app, para mirarlas sin un auto. Tocá una para verla grande y prender sus partes." }
    $ui.txtMuestraFalta.Text = if ($l.Count -lt $total) { '' } else { 'Todavía sin imagen: motores de 2 y de 8 cilindros, bóxer, y diésel de 3 y de 6 en línea. Ningún auto de la lista de la app los usa. Si aparece uno, la app lo dice y no muestra otro.' }
    $ui.txtMuestraPh.Visibility = if ($ui.txtMuestraBuscar.Text) { 'Collapsed' } else { 'Visible' }
}
$script:PiezaGrande = ''; $script:PiezaParte = ''; $script:LlenandoPieza = $false
function Update-PiezaGrande {
    if ($script:LlenandoPieza -or -not $script:PiezaGrande) { return }
    $t = @('tabPiezaR', 'tabPiezaA', 'tabPiezaV', 'tabPiezaG' | Where-Object { $ui[$_].IsChecked })[0]
    $ui.ccPieza.Content = [McKayCarScan.Dibujos]::Pieza([McKayCarScan.Muestrario]::Armar($script:PiezaGrande, $script:PiezaParte, [string]$ui[$t].Tag), 1.1)
    $cod = @([McKayCarScan.Muestrario]::Codigos($script:PiezaGrande, $script:PiezaParte))
    $ui.txtPiezaCodTit.Text = if ($cod.Count -eq 1) { 'La prende un solo código' } elseif ($cod.Count) { "La prenden $($cod.Count) códigos de falla. Por ejemplo:" } else { '' }
    $ui.txtPiezaCod.Text = (@($cod | Select-Object -First 4) | ForEach-Object { "$_ · $([McKayCarScan.CodigosDb]::Buscar($_).Titulo)" }) -join "`n"
    foreach ($x in 'txtPiezaCodTit', 'txtPiezaCod') { $ui[$x].Visibility = if ($cod.Count) { 'Visible' } else { 'Collapsed' } }
}
function Show-PiezaGrande([string]$Id) {
    $x = [McKayCarScan.Muestrario]::Buscar($Id); if (-not $x) { return }
    $script:LlenandoPieza = $true
    try {
        $script:PiezaGrande = $Id
        $ui.txtPiezaTitulo.Text = $x.Titulo; $ui.txtPiezaQue.Text = $x.Que
        # Arranca con la primera parte prendida: así se entiende que cada una va por separado
        $script:PiezaParte = if ($x.Partes.Count -gt 1) { $x.Partes[0].Id } else { '' }
        $ui.wpPiezaPartes.Children.Clear()
        $ui.spPiezaPartes.Visibility = if ($x.Partes.Count -gt 1) { 'Visible' } else { 'Collapsed' }
        if ($x.Partes.Count -gt 1) {
            foreach ($p in @($x.Partes | ForEach-Object { , @($_.Id, $_.Nombre) }) + , @('', 'Todas')) {
                $r = New-Object System.Windows.Controls.RadioButton; $r.Style = $Win.FindResource('Tab'); $r.GroupName = 'parte'; $r.Content = $p[1]; $r.Tag = $p[0]; $r.Margin = '0,0,8,6'; $r.IsChecked = $p[0] -eq $script:PiezaParte
                $r.Add_Checked({ param($s) $script:PiezaParte = [string]$s.Tag; Update-PiezaGrande })
                [void]$ui.wpPiezaPartes.Children.Add($r)
            }
        }
        $ui.tabPiezaR.IsChecked = $true
    } finally { $script:LlenandoPieza = $false }
    Update-PiezaGrande
    $ui.gdPiezasLista.Visibility = 'Collapsed'; $ui.svPieza.Visibility = 'Visible'; $ui.svPieza.ScrollToTop()
}
function Hide-PiezaGrande { $script:PiezaGrande = ''; $ui.ccPieza.Content = $null; $ui.svPieza.Visibility = 'Collapsed'; $ui.gdPiezasLista.Visibility = 'Visible' }
function Move-Pieza([int]$Paso) {
    $ids = @([McKayCarScan.Muestrario]::Filtrar($ui.txtMuestraBuscar.Text.Trim()) | ForEach-Object Id); if (-not $ids.Count) { return }
    Show-PiezaGrande $ids[([Array]::IndexOf($ids, $script:PiezaGrande) + $Paso + $ids.Count) % $ids.Count]
}
$ui.btnPiezaVolver.Add_Click({ Hide-PiezaGrande }); $ui.btnPiezaAntes.Add_Click({ Move-Pieza -1 }); $ui.btnPiezaSigue.Add_Click({ Move-Pieza 1 })
foreach ($n in 'tabMuestraG', 'tabMuestraR', 'tabMuestraA', 'tabMuestraV') { $ui[$n].Add_Checked({ Update-Muestra }) }
foreach ($n in 'tabPiezaR', 'tabPiezaA', 'tabPiezaV', 'tabPiezaG') { $ui[$n].Add_Checked({ Update-PiezaGrande }) }
$ui.txtMuestraBuscar.Add_TextChanged({ Update-Muestra })
# --- Pantalla «Mala fama»: fallas que se repiten en un modelo. No usa nada de ningún auto y no cambia el semáforo ---
$script:LlenandoFama = $false; $script:FamaGrande = ''
Set-Opciones $ui.cbFamaMarca $TodasMarcas ([McKayCarScan.MalaFama]::Marcas()) ''
function Get-Fama {
    $t = @('tabFamaTodas', 'tabFamaCorrea', 'tabFamaCaja', 'tabFamaMotor', 'tabFamaOtros' | Where-Object { $ui[$_].IsChecked })[0]
    , [McKayCarScan.MalaFama]::Filtrar($ui.txtFamaBuscar.Text.Trim(), (Get-Opcion $ui.cbFamaMarca), [string]$ui[$t].Tag)
}
function Update-Fama {
    if ($script:LlenandoFama) { return }
    $l = Get-Fama
    $ui.icFama.ItemsSource = [McKayCarScan.MalaFama]::Grupos($l); $ui.svFamaLista.ScrollToTop()
    $filtra = $l.Count -lt [McKayCarScan.MalaFama]::Todos.Count
    $n = [McKayCarScan.MalaFama]::Modelos($l)
    $ui.txtFamaSub.Text = if (-not $l.Count) { 'No hay ninguno con eso en la lista.' } elseif ($filtra) { "$n. Tocá uno para ver qué mirar antes de comprarlo." } else { "$n con una falla que se repite, según dueños, talleres y prensa. Tocá uno para ver qué mirar antes de comprarlo." }
    $ui.txtFamaPh.Visibility = if ($ui.txtFamaBuscar.Text) { 'Collapsed' } else { 'Visible' }
    $ui.btnFamaLimpiar.Visibility = if ($filtra) { 'Visible' } else { 'Collapsed' }
}
function Show-FamaGrande([string]$Id) {
    $x = [McKayCarScan.MalaFama]::Buscar($Id); if (-not $x) { return }
    $script:FamaGrande = $Id; $f = $x.Falla
    $ui.txtFamaTitulo.Text = $x.Titulo; $ui.txtFamaPie.Text = $x.Pie
    $ui.imgFama.Source = [McKayCarScan.Imagenes]::Foto($x.Imagen)
    $ui.txtFamaSilueta.Visibility = if ([McKayCarScan.Imagenes]::EsSilueta($x.Imagen)) { 'Visible' } else { 'Collapsed' }
    $ui.txtFamaCorta.Text = $f.Corta; $ui.txtFamaFalla.Text = $f.Falla; $ui.txtFamaMirar.Text = $f.Mirar
    $ui.txtFamaSolo.Text = if ($f.SoloSi) { "Vale solo si $($f.SoloSi)" } else { '' }
    $ui.txtFamaSolo.Visibility = if ($f.SoloSi) { 'Visible' } else { 'Collapsed' }
    $ui.txtFamaQuien.Text = $f.Quien.TrimEnd('.') + '.'
    $sitios = @{}
    $ui.icFamaEnlaces.ItemsSource = @(foreach ($e in $f.Enlaces) { $s = ([Uri]$e).Host -replace '^www\.', ''; $sitios[$s]++; [pscustomobject]@{ Nombre = $(if ($sitios[$s] -gt 1) { "$s ($($sitios[$s]))" } else { $s }); Enlace = $e } })
    $ui.txtFamaRevisado.Text = "Leído el $(([datetime]$f.Revisado).ToString('dd/MM/yyyy')). Las páginas se abren en el navegador."
    $otras = @([McKayCarScan.MalaFama]::Otras($x))
    $ui.icFamaOtras.ItemsSource = @(foreach ($o in $otras) { [pscustomobject]@{ Texto = "$($o.Pie): $($o.Corta.Substring(0, 1).ToLower())$($o.Corta.Substring(1))"; Etiqueta = $o.Etiqueta } })
    $ui.spFamaOtras.Visibility = if ($otras.Count) { 'Visible' } else { 'Collapsed' }
    $ui.gdFamaLista.Visibility = 'Collapsed'; $ui.svFama.Visibility = 'Visible'; $ui.svFama.ScrollToTop()
}
# Si se llegó desde el aviso de un auto revisado, el botón vuelve a ese auto
$script:VolverAlAuto = $false
function Set-VolverAlAuto([bool]$Si) { $script:VolverAlAuto = $Si; $ui.btnFamaVolver.Content = if ($Si) { 'Volver al auto' } else { 'Volver a todos' } }
function Hide-FamaGrande { Set-VolverAlAuto $false; $script:FamaGrande = ''; $ui.svFama.Visibility = 'Collapsed'; $ui.gdFamaLista.Visibility = 'Visible' }
function Move-Fama([int]$Paso) {
    $ids = @((Get-Fama) | ForEach-Object Id); if (-not $ids.Count) { return }
    $i = [Array]::IndexOf($ids, $script:FamaGrande)      # se puede haber llegado por «también se cuenta» a uno que el filtro no muestra
    Show-FamaGrande $ids[$(if ($i -lt 0) { 0 } else { ($i + $Paso + $ids.Count) % $ids.Count })]
}
$ui.btnFamaVolver.Add_Click({ $alAuto = $script:VolverAlAuto; Hide-FamaGrande; if ($alAuto) { Show-Pagina 'navRevisar' } }); $ui.btnFamaAntes.Add_Click({ Move-Fama -1 }); $ui.btnFamaSigue.Add_Click({ Move-Fama 1 })
foreach ($n in 'tabFamaTodas', 'tabFamaCorrea', 'tabFamaCaja', 'tabFamaMotor', 'tabFamaOtros') { $ui[$n].Add_Checked({ Update-Fama }) }
$ui.txtFamaBuscar.Add_TextChanged({ Update-Fama }); $ui.cbFamaMarca.Add_SelectionChanged({ Update-Fama })
$ui.btnFamaLimpiar.Add_Click({
    $script:LlenandoFama = $true
    try { $ui.txtFamaBuscar.Text = ''; $ui.cbFamaMarca.SelectedIndex = 0; $ui.tabFamaTodas.IsChecked = $true } finally { $script:LlenandoFama = $false }
    Update-Fama
})
$RelojAutos = New-Object System.Windows.Threading.DispatcherTimer; $RelojAutos.Interval = [TimeSpan]::FromMilliseconds(220)
$RelojAutos.Add_Tick({ $RelojAutos.Stop(); Update-Autos })
$ui.txtAutosBuscar.Add_TextChanged({ $ui.txtAutosPh.Visibility = if ($ui.txtAutosBuscar.Text) { 'Collapsed' } else { 'Visible' }; $RelojAutos.Stop(); $RelojAutos.Start() })
$ui.cbAutosMarca.Add_SelectionChanged({
    if ($script:LlenandoAutos) { return }
    if ($ui.tabArca.IsChecked) {
        $script:LlenandoAutos = $true
        try { Set-Opciones $ui.cbArcaModelo $TodosModelos $(if (Get-Opcion $ui.cbAutosMarca) { [McKayCarScan.Catalogo]::Distintos('modelo', (Get-Opcion $ui.cbAutosMarca)) }) '' } finally { $script:LlenandoAutos = $false }
        $ui.cbArcaModelo.IsEnabled = [bool](Get-Opcion $ui.cbAutosMarca)
    }
    Update-Autos
})
foreach ($n in 'cbArcaModelo', 'cbArcaAnio', 'cbArcaCarr') { $ui[$n].Add_SelectionChanged({ Update-Autos }) }
$ui.tabFotos.Add_Checked({ Update-PestanaAutos }); $ui.tabArca.Add_Checked({ Update-PestanaAutos })
$ui.btnAutosLimpiar.Add_Click({
    $script:LlenandoAutos = $true
    try { $ui.txtAutosBuscar.Text = ''; foreach ($n in 'cbAutosMarca', 'cbArcaModelo', 'cbArcaAnio', 'cbArcaCarr') { if ($ui[$n].Items.Count) { $ui[$n].SelectedIndex = 0 } } } finally { $script:LlenandoAutos = $false }
    $RelojAutos.Stop(); Update-PestanaAutos
})
$ui.btnArcaExcel.Add_Click({
    # Se abre una copia: si se cambia algo, el listado de la app queda igual
    $x = Join-Path $AppDir 'datos\Autos y camionetas Argentina 2025.xlsx'; $c = Join-Path $env:TEMP 'Autos y camionetas Argentina 2025.xlsx'
    try { Copy-Item $x $c -Force -ErrorAction Stop } catch { }
    try { Start-Process $(if (Test-Path $c) { $c } else { $x }) } catch { $ui.txtAutosSub.Text = 'No encontré ningún programa para abrir el Excel. El listado completo está acá abajo.' }
})

# --- Ajustes y créditos -------------------------------------------------------------------------------------
$ui.btnRegistro.Add_Click({ $ui.txtRegistro.Text = $Ses.Registro(); $ui.txtRegistro.ScrollToEnd() })
$ui.btnRegistroCopias.Add_Click({ New-Item -ItemType Directory ([McKayCarScan.Sesion]::CarpetaCopias) -Force | Out-Null; Start-Process explorer.exe ([McKayCarScan.Sesion]::CarpetaCopias) })
$ui.btnRegistroCopiar.Add_Click({ if ($ui.txtRegistro.Text) { [System.Windows.Clipboard]::SetText($ui.txtRegistro.Text) } })
$ui.btnRegistroVer.Add_Click({ $si = $ui.spRegTexto.Visibility -ne 'Visible'; $ui.spRegTexto.Visibility = if ($si) { 'Visible' } else { 'Collapsed' }; $ui.btnRegistroVer.Content = if ($si) { 'Ocultar' } else { 'Mostrar' }; if ($si) { $ui.txtRegistro.Text = $Ses.Registro(); $ui.txtRegistro.ScrollToEnd() } })
# Los créditos van por tema, cada uno con su licencia y su página
$grupos = [ordered]@{}
foreach ($l in [IO.File]::ReadAllLines((Join-Path $AppDir 'datos\creditos.tsv'), [Text.Encoding]::UTF8)) {
    $p = $l.Split("`t"); if ($l.StartsWith('#') -or $p.Count -lt 5) { continue }
    if (-not $grupos.Contains($p[0])) { $grupos[$p[0]] = New-Object System.Collections.ArrayList }
    [void]$grupos[$p[0]].Add([pscustomobject]@{ Nombre = $p[1]; Que = $p[2]; Licencia = $p[3]; Enlace = $p[4]; VerLicencia = $(if ($p[3]) { 'Visible' } else { 'Collapsed' }); VerEnlace = $(if ($p[4]) { 'Visible' } else { 'Collapsed' }) })
}
$ui.icCreditos.ItemsSource = @(foreach ($g in $grupos.Keys) { [pscustomobject]@{ Titulo = $g; Filas = $grupos[$g].ToArray() } })
# En el .zip los dos textos están al lado de la app; en el código, una carpeta más arriba
function Get-Texto([string]$Nombre) { foreach ($d in $AppDir, (Split-Path $AppDir -Parent)) { $f = Join-Path $d $Nombre; if (Test-Path $f) { return $f } } }
function Open-Texto([string]$Nombre) { $f = Get-Texto $Nombre; if ($f -and -not $Prueba) { Start-Process notepad.exe "`"$f`"" } }
$ui.btnLicencia.Add_Click({ Open-Texto 'LICENSE' })
$ui.btnAtribuciones.Add_Click({ Open-Texto 'ATRIBUCIONES.txt' })

# --- Tamaño y lugar de la ventana: siempre entera en la pantalla ---------------------------------------------
$ArchivoVentana = Join-Path $Datos 'ventana.txt'
function Get-Areas {
    # La parte útil de cada pantalla, en las unidades de WPF (Windows puede estar agrandado al 125 % o más)
    $esc = [System.Windows.Forms.Screen]::PrimaryScreen.Bounds.Width / [System.Windows.SystemParameters]::PrimaryScreenWidth
    $l = New-Object 'System.Collections.Generic.List[System.Windows.Rect]'
    foreach ($p in @([System.Windows.Forms.Screen]::AllScreens | Sort-Object { -not $_.Primary })) { $a = $p.WorkingArea; $l.Add((New-Object System.Windows.Rect(($a.X / $esc), ($a.Y / $esc), ($a.Width / $esc), ($a.Height / $esc)))) }
    , $l
}
function Set-Ubicacion($Guardada, $Areas) {
    $r = [McKayCarScan.Ubicacion]::Calcular($Guardada, $Areas)
    $Win.MinWidth = [Math]::Min([McKayCarScan.Ubicacion]::AnchoMinimo, $r.Width); $Win.MinHeight = [Math]::Min([McKayCarScan.Ubicacion]::AltoMinimo, $r.Height)
    $Win.Left = $r.X; $Win.Top = $r.Y; $Win.Width = $r.Width; $Win.Height = $r.Height
}
$maxim = $false
$guardada = if ($Prueba) { $null } else { [McKayCarScan.Ubicacion]::Leer($ArchivoVentana, [ref]$maxim) }
Set-Ubicacion $guardada (Get-Areas)
if ($maxim) { $Win.WindowState = 'Maximized' }
$Win.Add_Closing({ if (-not $Prueba) { [McKayCarScan.Ubicacion]::Guardar($ArchivoVentana, $Win.RestoreBounds, ($Win.WindowState -eq 'Maximized')) } })
[McKayCarScan.Rueda]::Enganchar($Win)

$Win.Add_Closing({ param($s, $e)
    if ($script:TareaManejo -and -not $Prueba) {
        $resp = [System.Windows.MessageBox]::Show('Se está grabando una prueba de manejo. Si cerrás ahora, se pierde.', 'McKay CarScan', 'OKCancel', 'Warning')
        if ($resp -ne 'OK') { $e.Cancel = $true }
    }
})
$Win.Add_Closing({ param($s, $e) if ($e.Cancel) { return }; [void][McKayCarScan.BarraDeTareas]::Sacar((New-Object System.Windows.Interop.WindowInteropHelper $Win).Handle); if ($script:Tarea) { $script:Tarea.T.Cancelada = $true }; if ($script:TareaManejo) { $script:TareaManejo.Cancelada = $true }; Stop-Vivo; $Reloj.Stop(); try { $Ses.Desconectar() } catch {} })
# --- Actualizar la app: solo cuando tocan el botón -----------------------------------------------------------------
$CarpetaActualizar = Join-Path $Datos 'actualizacion'; $AvisoActualizar = Join-Path $Datos 'actualizacion.txt'
# Las pruebas nunca salen a internet
if ($Prueba) { [McKayCarScan.Actualizador]::Base = if ($env:CARSCAN_ACTUALIZAR) { $env:CARSCAN_ACTUALIZAR } else { 'http://127.0.0.1:9/' } }
$script:Nueva = $null; $script:TareaActualizar = $null; $script:InstalarPedido = $null
function Show-Actualizar([string]$Texto, [string]$Nivel = 'nada') {
    $ui.txtActualizar.Text = $Texto
    $ui.txtActualizar.Foreground = New-Pincel $(switch ($Nivel) { 'ok' { $Pal.OK } 'problema' { $Pal.BAD } 'atencion' { $Pal.WARN } default { $Pal.INK2 } })
}
function Start-Actualizar($Tarea, [scriptblock]$AlTerminar) {
    $script:TareaActualizar = @{ T = $Tarea; Fin = $AlTerminar }
    $ui.btnActualizar.IsEnabled = $false; $ui.btnActualizarYa.IsEnabled = $false
    $ui.pbActualizar.Value = 0; $ui.pbActualizar.Visibility = 'Visible'
}
$RelojActualizar = New-Object System.Windows.Threading.DispatcherTimer; $RelojActualizar.Interval = [TimeSpan]::FromMilliseconds(120)
$RelojActualizar.Add_Tick({
    $x = $script:TareaActualizar; if (-not $x) { return }
    if (-not $x.T.Terminada) { if ($x.T.Paso) { Show-Actualizar $x.T.Paso }; $ui.pbActualizar.Value = $x.T.Porcentaje; return }
    $script:TareaActualizar = $null
    $ui.btnActualizar.IsEnabled = $true; $ui.btnActualizarYa.IsEnabled = $true; $ui.pbActualizar.Visibility = 'Collapsed'
    try { & $x.Fin $x.T } catch { Show-Actualizar "Algo falló: $($_.Exception.Message)" 'problema' }
})
$RelojActualizar.Start(); $Win.Add_Closed({ $RelojActualizar.Stop(); if ($script:TareaActualizar) { $script:TareaActualizar.T.Cancelada = $true } })
function Hide-Nueva { $script:Nueva = $null; $ui.btnActualizarYa.Visibility = 'Collapsed'; $ui.spNovedades.Visibility = 'Collapsed' }
$ui.btnActualizar.Add_Click({
    if ($script:TareaActualizar) { return }
    Hide-Nueva
    Start-Actualizar ([McKayCarScan.Actualizador]::Buscar($Version)) {
        param($t)
        if ($t.Error) { Show-Actualizar $t.Error 'atencion'; return }
        $v = $t.Resultado
        if (-not $v) { Show-Actualizar "Todavía no hay ninguna versión publicada para bajar. Tenés la $Version." }
        elseif (-not $v.EsNueva) { Show-Actualizar "Tenés la última versión ($Version)." 'ok' }
        else {
            $script:Nueva = $v
            $no = [McKayCarScan.Actualizador]::PorQueNo($AppDir)
            Show-Actualizar "Hay una versión nueva: la $($v.Numero) (pesa $($v.Pesa)). Tenés la $Version. $(if ($no) { $no } else { 'La app se cierra y se vuelve a abrir sola. Tus revisiones, autos y fotos quedan como están.' })" $(if ($no) { 'atencion' } else { 'nada' })
            $ui.txtNovedades.Text = (@($v.Novedades) | ForEach-Object { "• $_" }) -join "`n"
            $ui.spNovedades.Visibility = if ($v.Novedades.Count) { 'Visible' } else { 'Collapsed' }
            $ui.btnActualizarYa.Visibility = if ($no) { 'Collapsed' } else { 'Visible' }
        }
    }
})
# Mientras lee un auto o graba no se cierra la app
function Test-Libre { -not $script:Tarea -and -not $script:TareaManejo }
$ui.btnActualizarYa.Add_Click({
    if ($script:TareaActualizar -or -not $script:Nueva) { return }
    if (-not (Test-Libre)) { Show-Actualizar 'La app está leyendo el auto. Esperá a que termine y tocá de nuevo «Actualizar ahora».' 'atencion'; return }
    Start-Actualizar ([McKayCarScan.Actualizador]::Bajar($script:Nueva, $CarpetaActualizar)) {
        param($t)
        if ($t.Error) { Show-Actualizar $t.Error 'problema'; return }
        if (-not (Test-Libre)) { Show-Actualizar 'Ya se bajó, pero la app está leyendo el auto. Cuando termine, tocá de nuevo «Actualizar ahora».' 'atencion'; return }
        Start-Instalar ([string]$t.Resultado)
    }
})
# El cambio lo hace el instalador de la versión nueva, aparte, cuando esta ya se cerró. El .exe que abrió la app también tiene que haberse cerrado
function Start-Instalar([string]$Nueva) {
    $esperar = @($PID)
    try { $padre = (Get-CimInstance Win32_Process -Filter "ProcessId=$PID").ParentProcessId; if ((Get-Process -Id $padre -ErrorAction Stop).ProcessName -eq 'McKay CarScan') { $esperar += $padre } } catch { }
    $guion = Join-Path $CarpetaActualizar 'Instalar.ps1'; Copy-Item -LiteralPath (Join-Path $Nueva 'Instalar.ps1') -Destination $guion -Force
    $a = "-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File `"$guion`" -Destino `"$($AppDir.TrimEnd('\'))`" -Nueva `"$Nueva`" -Respaldo `"$(Join-Path $CarpetaActualizar 'anterior')`" -Aviso `"$AvisoActualizar`" -Esperar `"$($esperar -join ',')`" -Abrir"
    $script:InstalarPedido = $a
    Show-Actualizar "Instalando la $($script:Nueva.Numero). La app se cierra y se vuelve a abrir sola..."
    if ($Prueba) { return }
    Remove-Item -LiteralPath $AvisoActualizar -Force -ErrorAction SilentlyContinue
    Start-Process -FilePath (Join-Path $PSHOME 'powershell.exe') -ArgumentList $a -WindowStyle Hidden
    $Win.Close()
}
# Al volver a abrirse después de actualizar: cómo salió
function Show-ResultadoActualizar {
    if (-not (Test-Path -LiteralPath $AvisoActualizar)) { return }
    try {
        $p = (Get-Content -LiteralPath $AvisoActualizar -Raw -Encoding UTF8).Trim("`r", "`n").Split("`t"); Remove-Item -LiteralPath $AvisoActualizar -Force -ErrorAction SilentlyContinue
        if ($p[0] -eq 'bien') { Show-Actualizar "Listo: se actualizó de la $($p[1]) a la $Version." 'ok' }
        else { Show-Actualizar "No se pudo actualizar: $($p[3]). Seguís con la $Version, que quedó como estaba." 'problema' }
        Show-Pagina 'navAjustes'
    } catch { }
}
if (-not $Prueba) { Show-ResultadoActualizar }
# --- La app se revisa sola -------------------------------------------------------------------------------------
$script:TareaAuto = [McKayCarScan.Tarea]::Iniciar([McKayCarScan.Autorrevision]::Trabajo)
$RelojAuto = New-Object System.Windows.Threading.DispatcherTimer; $RelojAuto.Interval = [TimeSpan]::FromMilliseconds(300)
$RelojAuto.Add_Tick({
    if (-not $script:TareaAuto.Terminada) { return }
    $RelojAuto.Stop()
    $r = $script:TareaAuto.Resultado
    $bien = $r -and -not @($r | Where-Object { -not $_.Bien }).Count
    $ui.txtAutorrevision.Text = if ($r) { [McKayCarScan.Autorrevision]::Resumen($r) } else { "La app no pudo revisarse sola: $($script:TareaAuto.Error)" }
    $ui.txtAutorrevision.Foreground = New-Pincel $(if ($bien) { $Pal.OK } else { $Pal.BAD })
    $ui.txtAutoMal.Text = $ui.txtAutorrevision.Text
    $ui.bxAuto.Visibility = if ($bien) { 'Collapsed' } else { 'Visible' }
})
$RelojAuto.Start()
$Win.Add_Closed({ $RelojAuto.Stop() })
Update-EstadoAuto
Update-ListaVivo
Update-Ultimos

# Si algo falla adentro de la app no se cierra: avisa, lo deja anotado y sigue
$ArchivoErrores = Join-Path $Datos 'errores.txt'
function Show-ErrorApp($Que) {
    try {
        if ((Test-Path $ArchivoErrores) -and (Get-Item $ArchivoErrores).Length -gt 300KB) { Remove-Item $ArchivoErrores -Force }
        $donde = if ($Que.ErrorRecord) { $Que.ErrorRecord.InvocationInfo.PositionMessage } else { '' }
        [IO.File]::AppendAllText($ArchivoErrores, "$(Get-Date -Format 'yyyy-MM-dd HH:mm:ss') · versión $Version`r`n$Que`r`n$donde`r`n`r`n", [Text.Encoding]::UTF8)
    } catch {}
    $ui.bxErrorApp.Visibility = 'Visible'
}
$ui.btnErrorCerrar.Add_Click({ $ui.bxErrorApp.Visibility = 'Collapsed' })
$ui.btnErrorVer.Add_Click({ if ((Test-Path $ArchivoErrores) -and -not $Prueba) { Start-Process notepad.exe "`"$ArchivoErrores`"" } })

if (-not $Prueba) {
    $Win.Dispatcher.Add_UnhandledException({ param($s, $e) $e.Handled = $true; Show-ErrorApp $e.Exception })
    [void]$Win.ShowDialog()
    return
}

# =============================================================================================================
# MODO PRUEBA: recorre toda la app con autos virtuales, como lo haría una persona, y saca capturas
# =============================================================================================================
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
# Cuántas imágenes hay de verdad adentro de una parte de la ventana
function Measure-Imagenes($El) {
    $n = 0; if ($El -is [System.Windows.Controls.Image]) { $n++ }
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
function Connect-Virtual([string]$Id) {
    Show-Pagina 'navInicio'
    $ui.rbVirtual.IsChecked = $true
    # Los que son solo para las pruebas no están en la lista: se agregan un momento
    $extra = @([McKayCarScan.AutoVirtual]::SoloPruebas | Where-Object { $_[0] -eq $Id } | ForEach-Object { $x = New-Object System.Windows.Controls.ComboBoxItem; $x.Content = $_[1]; $x.Tag = $_[0]; $x })
    foreach ($x in $extra) { [void]$ui.cbVirtual.Items.Add($x) }
    $ui.cbVirtual.SelectedItem = @($ui.cbVirtual.Items | Where-Object { $_.Tag -eq $Id })[0]
    Invoke-Clic $ui.btnConectar
    Wait-Tarea 60
    foreach ($x in $extra) { $ui.cbVirtual.Items.Remove($x) }
}
function Invoke-Revision([string]$Patente, [string]$Km) {
    Show-Pagina 'navRevisar'
    $ui.txtPatente.Text = $Patente; $ui.txtKm.Text = $Km
    Invoke-Clic $ui.btnRevisar
    Wait-Tarea 120
    $script:Revision
}

[McKayCarScan.Modelos]::ArchivoElegidos = Join-Path $Capturas 'autos-elegidos-prueba.tsv'
$script:CarpetaRegistros = $Capturas
[McKayCarScan.Sesion]::CarpetaCopias = Join-Path $Capturas 'copias'
[McKayCarScan.Historial]::Carpeta = Join-Path $Capturas 'historial'
Remove-Item ([McKayCarScan.Historial]::Carpeta), ([McKayCarScan.Historial]::CarpetaPruebas) -Recurse -Force -ErrorAction SilentlyContinue
Remove-Item ([McKayCarScan.Modelos]::ArchivoElegidos) -ErrorAction SilentlyContinue
$Win.Left = 0; $Win.Top = 0; $Win.Width = 1240; $Win.Height = 760
$Win.Show()
Wait-Ui 800
try {
    Write-Host "Base de códigos: $([McKayCarScan.CodigosDb]::Cantidad) ($([McKayCarScan.CodigosDb]::ConDetalle) con explicación)"
    Test-Que ([McKayCarScan.CodigosDb]::Cantidad -gt 9000) 'La base tiene más de 9000 códigos'
    Test-Que ([McKayCarScan.CodigosDb]::ConDetalle -ge 190) 'Hay explicación completa para los códigos más comunes'
    $p420 = [McKayCarScan.CodigosDb]::Buscar('P0420')
    Test-Que ($p420.Conocido -and $p420.Titulo -match 'atalizador') "P0420 en español: $($p420.Titulo)"
    Save-Captura '0-inicio'
    $ui.rbPuerto.IsChecked = $true
    Test-Que ($ui.cbBaudios.SelectedItem -eq 'Automática' -and @($ui.cbPuerto.Items | Where-Object { $_.Tag -notmatch '^COM\d+$' }).Count -eq 0) "Lista los puertos: $(@($ui.cbPuerto.Items | ForEach-Object { $_.Content }) -join ', ')"
    Save-Captura '0b-elegir-puerto'
    $ui.rbAuto.IsChecked = $true

    Write-Host '--- Auto con fallas (Corolla)'
    Connect-Virtual 'fallas'
    Test-Que ([bool]$Ses.Obd) 'Se conecta al auto virtual'
    Test-Que ($ui.navRevisar.IsChecked -and $script:Revision -and $ui.spResultado.Visibility -eq 'Visible' -and $ui.spRevisar.Children[0].Name -eq 'spResultado' -and $script:Revision.Codigos.Count -eq 4) 'Al conectar revisa solo y muestra el resultado'
    Test-Que ($ui.txtRevisarBtn.Text -eq 'Revisar de nuevo' -and $ui.txtRevPaso.Text -like 'Revisado a las*') "El botón cambia: $($ui.txtRevPaso.Text)"
    Test-Que ($ui.cbVirtual.Items.Count -eq 6) "En la lista quedan 6 autos virtuales ($(@($ui.cbVirtual.Items | ForEach-Object Tag) -join ', '))"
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
    Test-Que ($ui.imgInicio.Visibility -eq 'Visible' -and $ui.imgInicio.ActualWidth -gt 300) 'En Inicio se ve el auto conectado'
    Save-Captura '1-conectado'
    $rv = Invoke-Revision 'AB123CD' ''
    Test-Que ($rv -and $rv.Resultado -eq 'problema') "Resultado rojo ($($rv.Resultado))"
    Test-Que (@($rv.Codigos | Where-Object { $_.Codigo -eq 'P0420' }).Count -eq 2) 'Lee P0420 guardado y permanente'
    Test-Que (@($rv.Codigos | Where-Object { $_.Codigo -eq 'P0300' -and $_.Tipo -eq 'Pendiente' }).Count -eq 1) 'Lee P0300 pendiente'
    Test-Que ($rv.Vin -eq '9BRBD48E2C2512345') 'Lee el VIN'
    Test-Que ($rv.Auto.Modelo -eq 'Corolla' -and $rv.Auto.Como -eq 'por el VIN' -and $ui.txtModelo.Text -like 'Toyota Corolla*') "Reconoce el modelo por el VIN: $($ui.txtModelo.Text) · $($ui.txtModeloComo.Text)"
    Test-Que ($rv.Foto -and $rv.Foto.CodigoQueLaProvoco -eq 'P0171') 'Lee la foto del momento de la falla'
    Test-Que (@($ui.icHallazgos.ItemsSource).Count -ge 3 -and @($ui.icHallazgos.ItemsSource | Where-Object { -not $_.Certeza }).Count -eq 0) 'Muestra los hallazgos, y cada uno dice qué tan seguro es'
    Test-Que (@($ui.icCuadros.ItemsSource).Count -eq 4 -and @($ui.icCuadros.ItemsSource)[0].Valor -eq '3 fallas') "Los cuadros de arriba: $(@($ui.icCuadros.ItemsSource | ForEach-Object { "$($_.Titulo): $($_.Valor)" }) -join ' · ')"
    Test-Que ($Ses.UltimoInforme -and (Test-Path $Ses.UltimoInforme)) 'Guarda el informe'
    Save-Captura '2-revision'
    Show-Pagina 'navErrores'
    Test-Que (@($ui.lstCodigos.ItemsSource).Count -eq 3 -and @($ui.lstCodigos.ItemsSource)[0].Sub -eq 'Motor · guardado, permanente') "Lista los 3 códigos sin repetir: $(@($ui.lstCodigos.ItemsSource)[0].Sub)"
    Test-Que ($ui.btnDetFicha.Visibility -eq 'Visible') 'Cada código tiene su «¿De dónde sale?»'
    Test-Que ($ui.txtDetTitulo.Text -ne 'Elegí un código para ver qué es') "Muestra el detalle: $($ui.txtDetTitulo.Text)"
    Test-Que ($ui.bxDetMecanico.Visibility -eq 'Visible') 'Dice qué decirle al mecánico'
    Save-Captura '3-errores'
    Invoke-Clic $ui.btnDetFicha; Wait-Ui 200
    Test-Que ($ui.bxFicha.Visibility -eq 'Visible' -and $ui.txtFichaTitulo.Text -like 'P0420*' -and @($ui.icFichaFuentes.ItemsSource).Count -ge 2 -and $ui.txtFichaId.Text -eq 'Ficha codigo:P0420') "La ficha dice de dónde sale: $($ui.txtFichaCerteza.Text). $($ui.txtFichaPorque.Text)"
    Save-Captura '3b-de-donde-sale'
    Invoke-Clic $ui.btnFichaCerrar
    Test-Que ($ui.bxFicha.Visibility -eq 'Collapsed') 'La ficha se cierra'
    Show-Pagina 'navVivo'
    Invoke-Clic $ui.btnVivo
    Wait-Ui 2500
    Test-Que ((@($script:Tiles.Keys | Sort-Object) -join ' ') -eq '5 7 12 66') "«Lo importante» son cuatro: $(@($script:Tiles.Keys | ForEach-Object { [McKayCarScan.Vivo]::Nombre($_) }) -join ', ')"
    $rpm = $Ses.ValorDe(0x0C)
    Test-Que ([bool]$rpm -and $rpm.Valor -gt 300) "Lee las RPM en vivo ($($rpm.Texto))"
    Test-Que (@($script:Tiles.Values | Where-Object { $_.Grafico.Puntos -ge 2 }).Count -eq 4) 'Cada dato tiene su gráfico'
    Test-Que ($script:Tiles[0x07].ChipT.Text -eq 'Raro' -and $script:Tiles[0x42].ChipT.Text -eq 'Normal') "Dice si es normal o raro: $(@($script:Tiles.Keys | ForEach-Object { "$([McKayCarScan.Vivo]::Nombre($_)): $($script:Tiles[$_].ChipT.Text)" }) -join ' · ')"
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
    Show-Pagina 'navInfo'
    Test-Que (@($ui.icFicha.ItemsSource | Where-Object { $_.Valor -eq '9BRBD48E2C2512345' }).Count -eq 1) 'La ficha muestra el VIN'
    Save-Captura '5-ficha'
    Show-Pagina 'navRevisar'
    Wait-Ui 400
    Test-Que ($ui.ccAuto.Content -ne $null -and @($ui.icZonas.ItemsSource).Count -eq 8) 'Dibuja el auto con sus 8 zonas'
    Test-Que (@($ui.icZonas.ItemsSource | Where-Object { $_.Nombre -like 'Motor: problema' }).Count -eq 1) 'El motor sale en rojo'
    Test-Que (@($ui.icZonas.ItemsSource | Where-Object { $_.Nombre -like 'Frenos / ABS: no se lee' }).Count -eq 1) 'Frenos/ABS en gris si no contestó'
    Test-Que ($ui.ccTablero.Content -ne $null -and $ui.ccTablero.Content.Children.Count -eq 3) 'Muestra solo lo que se lee: luz del motor, temperatura y batería'
    $luces = [McKayCarScan.Resumen]::Luces($rv)
    Test-Que ((@($luces | Where-Object { $_.Id -eq 'motor' })[0].Estado -eq 'encendida') -and (@($luces | Where-Object { $_.Id -ne 'motor' -and $_.Valor }).Count -eq 2)) "La luz del motor y los valores leídos ($(@($luces | ForEach-Object Valor) -join ' '))"
    Test-Que (@($ui.icZonas.ItemsSource | Where-Object { $_.Nombre -eq 'Comunicación entre módulos: sin chequear' }).Count -eq 1) 'La comunicación entre módulos no sale en verde si no se les preguntó a todos'
    $pz = @($ui.icPiezas.ItemsSource)
    Test-Que ($pz.Count -eq 2 -and (@($pz | ForEach-Object Titulo | Sort-Object) -join ', ') -eq 'Escape, Motor de 4 cilindros' -and @($pz | Where-Object { $_.VerDibujo -ne 'Visible' }).Count -eq 0) "Piezas del Corolla: $(@($pz | ForEach-Object { "$($_.Titulo) ($($_.Donde))" }) -join ', ')"
    $m1 = @($pz | Where-Object { $_.Titulo -like 'Motor*' })[0]; $e1 = @($pz | Where-Object { $_.Titulo -eq 'Escape' })[0]
    Test-Que ($m1.Donde -eq 'Cilindro 2' -and $m1.VerBarras -eq 'Visible' -and $m1.Dice -like '*P0300*' -and $e1.Donde -eq 'Catalizador' -and $e1.Codigo -eq 'codigo|P0420') "Marca solo el cilindro 2 y el catalizador: $($m1.Dice -replace "`n", ' / ')"
    Test-Que ($ui.bxPiezasSueltos.Visibility -eq 'Visible' -and $ui.txtPiezasSueltos.Text -like '*P0171*') 'El P0171 no señala una pieza: lo dice aparte y no pone un dibujo'
    Test-Que ((Measure-Imagenes $ui.icPiezas) -ge 4) "Las imágenes están en la pantalla ($(Measure-Imagenes $ui.icPiezas) capas)"
    Invoke-Clic $ui.btnPiezasBien; Wait-Ui 300
    Test-Que ($ui.icPiezasBien.Visibility -eq 'Visible' -and @($ui.icPiezasBien.ItemsSource).Count -eq $script:PiezasBuenas.Count -and $script:PiezasBuenas.Count -ge 2) "Las que dieron bien se abren aparte: $(@($script:PiezasBuenas | ForEach-Object Titulo) -join ', ')"
    $ui.icPiezasBien.BringIntoView(); Save-Captura '2e-piezas-bien'
    Invoke-Clic $ui.btnPiezasBien
    Show-CodigoDeLaRevision 'P0300'; Wait-Ui 200
    Test-Que ($ui.lstCodigos.SelectedItem.Codigo -eq 'P0300' -and $ui.pgErrores.Visibility -eq 'Visible') 'Desde la pieza se llega al código'
    Show-Pagina 'navRevisar'; Wait-Ui 200
    Test-Que ($ui.ccMapa.Content -ne $null) 'Dibuja el mapa de computadoras'
    Test-Que ((Get-Content $Ses.UltimoInforme -Raw -Encoding UTF8) -match 'data:image/png;base64') 'El informe lleva la imagen del resumen'
    $ui.pgRevisar.ScrollToVerticalOffset(300)
    Save-Captura '2b-resumen-visual'
    $ui.cdPiezas.BringIntoView(); Save-Captura '2c-piezas'
    $ui.bxPiezasSueltos.BringIntoView(); Save-Captura '2c2-piezas-abajo'
    $ui.ccMapa.BringIntoView(); Save-Captura '2d-mezcla-computadoras'
    Invoke-Clic $ui.btnBien; Test-Que ($ui.icBien.Visibility -eq 'Visible') "Lo que está bien se abre aparte: $($ui.btnBien.Content)"; Invoke-Clic $ui.btnBien
    $ui.pgRevisar.ScrollToVerticalOffset(0)
    Show-Pagina 'navInfo'
    Invoke-Clic $ui.btnTecnico
    Test-Que ($ui.spTecnico.Visibility -eq 'Visible') 'Lo técnico está escondido hasta que se pide'
    Test-Que (@($ui.icModo06.ItemsSource).Count -ge 10) "La ficha muestra los autochequeos del modo 06 ($(@($ui.icModo06.ItemsSource).Count))"
    Test-Que (@($rv.Hallazgos | Where-Object { $_.Titulo -like 'Hay fallas de encendido*' }).Count -eq 1) 'Ve las fallas de encendido del cilindro 2 (modo 06)'
    Test-Que (@($rv.Hallazgos | Where-Object { $_.Titulo -like 'Un autochequeo no pasa*' }).Count -eq 1) 'Ve que el catalizador no pasa (modo 06)'
    Test-Que (@($rv.Hallazgos | Where-Object { $_.Titulo -like 'La computadora agrega mucho combustible*' }).Count -ge 1) 'Detecta la mezcla pobre'
    Test-Que ($rv.EsVirtual -and $ui.bxModoPrueba.Visibility -eq 'Visible' -and $ui.txtResSub.Text -like 'AUTO VIRTUAL*') 'Muestra bien claro que es un auto virtual'
    Test-Que ((Get-Content $Ses.UltimoInforme -Raw -Encoding UTF8) -match 'PRUEBA CON UN AUTO VIRTUAL') 'El informe dice que es un auto virtual'
    Save-Captura '5b-ficha-modo06'
    Invoke-Clic $ui.btnTecnico

    Write-Host '--- Cuántas veces arrancó el motor (Corolla)'
    Show-Pagina 'navKm'
    Test-Que ($rv.Arranques -eq 21480 -and $ui.cdArranques.Visibility -eq 'Visible' -and $ui.txtArrTitulo.Text -eq 'El motor arrancó 21.480 veces' -and $ui.txtArrDetalle.Text -like 'Anotá los km*') "$($ui.txtArrTitulo.Text). $($ui.txtArrDetalle.Text)"
    $ui.txtKm.Text = '141.000'; Invoke-Clic $ui.btnGuardarDatos; Show-Pagina 'navInicio'; Show-Pagina 'navKm'
    Test-Que ($ui.ccArranques.Content -is [McKayCarScan.ReglaArranques] -and $ui.txtArrDetalle.Text -like 'Con 141.000 km, da 6,6 km por cada arranque*' -and (Get-Content $Ses.UltimoInforme -Raw -Encoding UTF8) -match 'Arranques del motor</th><td>21.480 \(6,6 km cada uno\)') "Con los km compara: $($ui.txtArrDetalle.Text)"
    $ui.cdArranques.BringIntoView(); Save-Captura '27-arranques'
    Invoke-Clic $ui.btnArrFicha; Wait-Ui 200; Test-Que ($ui.bxFicha.Visibility -eq 'Visible' -and @($ui.icFichaFuentes.ItemsSource).Count -eq 2) 'Dice de dónde sale el contador'; Save-Captura '27b-arranques-ficha'; Invoke-Clic $ui.btnFichaCerrar
    # Pocos km para tantos arranques
    $guardado = $rv.Arranques; $rv.Arranques = 88000; [McKayCarScan.Evaluador]::Evaluar($rv); Show-Km $rv
    Test-Que ($rv.Km.Titulo -eq 'Muchos arranques para esos km' -and $rv.Km.Nivel -eq 'atencion' -and $ui.txtKmTitulo.Text -eq $rv.Km.Titulo) "Pocos km por arranque: avisa. $($rv.Km.Detalle)"
    Save-Captura '27c-muchos-arranques'
    $rv.Arranques = $guardado; $rv.ArranquesComo = 'noinforma'; [McKayCarScan.Evaluador]::Evaluar($rv); Show-Km $rv
    Test-Que ($ui.txtArrTitulo.Text -like 'Este auto no informa*' -and $ui.ccArranques.Visibility -eq 'Collapsed' -and $ui.btnArrFicha.Visibility -eq 'Collapsed') "Si no lo informa, lo dice: $($ui.txtArrTitulo.Text)"
    $rv.ArranquesComo = 'leido'; [McKayCarScan.Evaluador]::Evaluar($rv); Show-Km $rv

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

    Write-Host '--- Prueba de manejo (Corolla)'
    Show-Pagina 'navVivo'
    Invoke-Clic $ui.btnGrabar
    Wait-Ui 9000
    Test-Que ([bool]$script:TareaManejo -and $ui.txtManejoEstado.Text -like 'Grabando*') "Graba: $($ui.txtManejoEstado.Text)"
    Save-Captura '4b-grabando'
    Invoke-Clic $ui.btnGrabar
    Wait-Tarea 60
    $rm = $Ses.UltimoManejo
    Test-Que ($rm -and $rm.Muestras -ge 10) "Analiza el recorrido ($($rm.Muestras) lecturas)"
    Test-Que ($rm -and $rm.Resultado -eq 'problema') "La prueba de manejo da rojo en el auto con fallas ($($rm.Resultado))"
    Test-Que (@($ui.icManejo.ItemsSource).Count -ge 3) 'Muestra lo que encontró en el recorrido'
    Test-Que ($Ses.UltimoInformeManejo -and (Test-Path $Ses.UltimoInformeManejo)) 'Guarda el informe de la prueba de manejo'
    Test-Que ($ui.ugManejo.Children.Count -ge 3) "Dibuja los gráficos del recorrido ($($ui.ugManejo.Children.Count))"
    Save-Captura '4c-manejo'
    Show-Pagina 'navInfo'
    $pdf = Join-Path $Capturas 'informe-de-prueba.pdf'
    Test-Que (Save-Pdf $Ses.UltimoInforme $pdf) 'Arma el PDF del informe con Edge'
    $hojas = [regex]::Matches([Text.Encoding]::GetEncoding(28591).GetString([IO.File]::ReadAllBytes($pdf)), '/Type\s*/Page[^s]').Count
    Test-Que ($hojas -eq 1 -and (Get-Content $Ses.UltimoInforme -Raw -Encoding UTF8) -match 'class="pz"') "El informe lleva las piezas que avisó y entra en una hoja ($hojas)"

    Write-Host '--- Errores recién borrados y km que no coinciden (Hilux)'
    Connect-Virtual 'borrado'
    $rv = Invoke-Revision 'AC456EF' '98000'
    Test-Que (@($rv.Hallazgos | Where-Object { $_.Titulo -eq 'Parece que borraron los errores hace poco' }).Count -eq 1) 'Detecta el borrado reciente'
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
    $ui.cdPiezas.BringIntoView(); Save-Captura '6b2-tablero-km'
    Test-Que (@($script:PiezasBuenas | Where-Object { $_.Id -eq 'motor' -and $_.Imagen -eq 'motor-l4-diesel' }).Count -eq 1 -and @($script:PiezasBuenas | Where-Object { $_.Id -eq 'escape' }).Count -eq 0) "Lo que dio por bueno la Hilux: $(@($script:PiezasBuenas | ForEach-Object { "$($_.Titulo) [$($_.Imagen)]" }) -join ', ')"
    Test-Que ([McKayCarScan.Resumen]::Carroceria($rv, '') -eq 'pickup') 'La Hilux se dibuja como pickup'
    $ci = [bool]@([McKayCarScan.Imagenes]::Todas | Where-Object { $_.Aparte }).Count
    Test-Que ($(if ($ci) { (Get-Forma $rv) -eq 'ci-toyota-hilux-2018' -and $ui.txtCualEs.Text -like 'Es este modelo: Toyota Hilux 2018*' } else { (Get-Forma $rv) -eq 'pickup-mediana-doble' -and $ui.txtCualEs.Text -like 'Es el mismo modelo, pero otra versión: *Hilux 2021*' }) -and $ui.txtImagenDe.Text -like '*no es una foto*') "La Hilux lleva su imagen: $($ui.txtCualEs.Text)"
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
        if ($c[0]) { $ui.cdPiezas.BringIntoView(); Save-Captura $c[0] }
    }
    Test-Capas
    Show-Piezas $rv2
    $ui.pgRevisar.ScrollToVerticalOffset(330)
    $todas = foreach ($e in @('motor', 'problema'), @('bateria', 'ok'), @('airbag', 'ok'), @('red', 'atencion'), @('caja', 'ok'), @('escape', 'atencion'), @('tanque', 'ok'), @('frenos', 'problema')) { $z = New-Object McKayCarScan.ZonaAuto; $z.Id = $e[0]; $z.Nivel = $e[1]; $z.Nombre = $e[0].Substring(0, 1).ToUpper() + $e[0].Substring(1); $z.Detalle = 'prueba'; $z }
    $zz = New-Object 'System.Collections.Generic.List[McKayCarScan.ZonaAuto]'; foreach ($z in $todas) { $zz.Add($z) }
    foreach ($tipo in 'pickup-ranger', 'auto5-palio', 'suv-mediana', 'sedan-chico') {
        $ui.ccAuto.Content = [McKayCarScan.Dibujos]::Auto($tipo, $zz)
        Save-Captura "6g-forma-$tipo"
    }
    foreach ($x in @([McKayCarScan.Imagenes]::Todas | Where-Object { $_.Id -in 'ci-volkswagen-gol-trend-2015', 'ci-ford-ecosport-2008', 'ci-fiat-cronos-2021' })) { $ui.ccAuto.Content = [McKayCarScan.Dibujos]::Auto($x.Id, $zz); Save-Captura "6j-$($x.Id)" }
    $ui.ccAuto.Content = [McKayCarScan.Dibujos]::Auto('suv', $zz)      # sin imagen: queda el plano
    Save-Captura '6e-plano-suv'
    $ui.pgRevisar.ScrollToVerticalOffset(0)

    Write-Host '--- Auto viejo por K-line (Palio)'
    Connect-Virtual 'viejo'
    $rv = Invoke-Revision '' ''
    Test-Que ($Ses.Obd.Elm.Protocolo -eq 5) 'Habla K-line (KWP2000)'
    Test-Que (@($rv.Codigos | Where-Object { $_.Codigo -eq 'P0130' }).Count -eq 1) 'Lee P0130 por K-line'
    Test-Que ($rv.FaltaLeer.Count -eq 0) "Se leyó todo lo importante $($rv.FaltaLeer -join ', ')"
    Test-Que ($rv.Vin -eq '9BD17140T95301234') 'Lee el VIN por K-line'
    Test-Que (-not $rv.Auto.Reconocido -and $ui.btnElegirModelo.Content -eq 'Elegir el modelo') "Palio sin reconocer: pide elegirlo ($($ui.txtModeloComo.Text))"
    Test-Que ((Get-Forma $rv) -eq 'sin-modelo' -and $ui.txtImagenDe.Text -like 'Es una silueta*' -and $ui.txtCualEs.Text -like 'Todavía no sé*') "Sin saber qué auto es no muestra uno de otra marca: $($ui.txtCualEs.Text)"
    $ui.ccAuto.BringIntoView(); Save-Captura '6f1-silueta'; $ui.pgRevisar.ScrollToHome()
    $so = @($ui.icPiezas.ItemsSource)[0]
    Test-Que ($so.Titulo -like 'Sonda*' -and $so.VerDibujo -eq 'Visible' -and @([McKayCarScan.Piezas]::Ver($rv))[0].Imagen -eq 'sonda') "Si el auto no dice cuántas sondas tiene, la sonda va sola: $($so.Titulo)"
    Save-Captura '6f-sin-reconocer'
    # Un modelo del que no hay imagen: una silueta de su forma, nunca otro auto
    foreach ($c in @('Fiat', 'Pulse', 'suv'), @('Fiat', 'Mobi', 'hatchback'), @('Ford', 'Maverick', 'pickup'), @('Renault', 'Oroch', 'pickupchica'), @('Volkswagen', 'Virtus', '')) {
        $m = @([McKayCarScan.Modelos]::MotoresDe($c[0], $c[1]))[0]; Save-Modelo $c[0] $c[1] $m; Wait-Ui 200
        $esp = 'sin-modelo' + $(if ($c[2]) { "-$($c[2])" }); $f = Get-Forma $script:Revision
        Test-Que ($f -eq $esp -and $ui.txtCualEs.Text -like 'Todavía no tengo la imagen de este modelo*' -and $ui.txtImagenDe.Text -like 'Es una silueta*' -and $null -ne [McKayCarScan.Imagenes]::Foto($f)) "$($c[0]) $($c[1]): $f. $($ui.txtCualEs.Text)"
        if ($c[1] -in 'Pulse', 'Maverick') { $ui.ccAuto.BringIntoView(); Save-Captura "6f3-silueta-$($c[1])" }
    }
    Invoke-Clic $ui.btnElegirModelo; $ui.cbMarca.SelectedItem = 'Fiat'; $ui.cbModelo.SelectedItem = 'Pulse'; Wait-Ui 200
    Test-Que ($ui.txtElegirEs.Text -like '*silueta de una SUV*' -and $null -ne $ui.imgElegir.Source) "Al elegir el modelo también lo dice: $($ui.txtElegirEs.Text)"
    foreach ($i in $ui.cbForma.Items) { if ($i.Tag -eq 'suv-mediana') { $ui.cbForma.SelectedItem = $i } }; Wait-Ui 100
    Test-Que ($ui.txtElegirEs.Text -like 'La elegiste vos: la imagen es de un Jeep Compass*') "Y si se elige otra a mano: $($ui.txtElegirEs.Text)"
    Invoke-Clic $ui.btnCancelarModelo; $ui.pgRevisar.ScrollToHome()
    $ui.cdPiezas.BringIntoView(); Save-Captura '6f2-sonda-sola'

    Write-Host '--- Kilómetros y computadoras (Fiesta y Focus de casos reales, y un Gol con frenos de otro auto)'
    Connect-Virtual 'fiesta'
    $rv = $script:Revision
    Test-Que ($rv.Km.Resultado -eq 'nocoincide' -and $rv.Resultado -eq 'problema') "Fiesta: $($rv.Km.Titulo). $($rv.Km.Detalle)"
    Save-Captura '23-fiesta'
    Show-Pagina 'navKm'; Test-Que ($ui.txtKmTitulo.Text -eq 'Los km no coinciden' -and $ui.btnKmAnotar.Visibility -eq 'Visible' -and @($ui.icKmFichas.ItemsSource).Count -eq 3) 'La pantalla Kilómetros muestra los tres lugares'
    Save-Captura '24-km-no-coinciden'
    Show-Pagina 'navCompu'; Test-Que (@($ui.icCompu.ItemsSource).Count -ge 4) "Computadoras: $(@($ui.icCompu.ItemsSource | ForEach-Object { "$($_.Nombre) $($_.Estado)" }) -join ' · ')"
    Save-Captura '25-computadoras'
    Invoke-Clic $ui.btnAirbag; Wait-Tarea 30
    Test-Que ($ui.txtAirbag.Text -like 'El motor está en marcha*') "El airbag no se lee con el motor en marcha: $($ui.txtAirbag.Text)"
    Connect-Virtual 'focus'; $ui.txtKm.Text = '235.800'; Invoke-Clic $ui.btnGuardarDatos
    Test-Que ($script:Revision.Km.Resultado -eq 'coincide') "Focus: $($script:Revision.Km.Detalle)"
    Show-Pagina 'navKm'; Save-Captura '24b-km-coinciden'
    Connect-Virtual 'usada'
    Show-Pagina 'navCompu'; Invoke-Clic $ui.btnAirbag; Wait-Tarea 30
    Test-Que ($script:Revision.Airbag -and $script:Revision.Airbag.Errores.Count -eq 1 -and $ui.txtAirbag.Text -like '1 error: B1000*') "Con el motor apagado lee el airbag: $($ui.txtAirbag.Text)"
    Test-Que ((Get-Content $Ses.UltimoInforme -Raw -Encoding UTF8) -match 'B1000') 'El error del airbag queda en el informe'
    $ui.pgCompu.ScrollToHome(); Save-Captura '25b-frenos-de-otro-auto'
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
    $ui.cdPiezas.BringIntoView(); Save-Captura '7b-sano-piezas'; Invoke-Clic $ui.btnPiezasBien; Wait-Ui 300; $ui.icPiezasBien.BringIntoView(); Save-Captura '7c-sano-piezas-bien'; $ui.pgRevisar.ScrollToHome()
    Save-Captura '7-sano'

    Write-Host '--- Datos de un auto real (Versa)'
    Connect-Virtual 'versa'
    $rv = Invoke-Revision '' ''
    Test-Que ($rv.Resultado -eq 'problema' -and $rv.Lectura.Nivel -eq 'ok') "Revisa el Versa ($($rv.ResultadoTexto))"
    Test-Que (@($ui.icModo06.ItemsSource | Where-Object { $_.Icono -eq $Nivel.ok.Icono }).Count -eq 0 -and @($ui.icModo06.ItemsSource).Count -eq 12) 'La ficha no pone en verde los autochequeos sin hacer'
    Save-Captura '19-versa'
    Test-Que (@($ui.icZonas.ItemsSource | Where-Object { $_.Nombre -eq 'Escape y catalizador: sin chequear' -and $_.Detalle -like '*catalizador*' }).Count -eq 1) 'El escape no sale en verde si el auto no terminó de chequearlo'
    $ui.pgRevisar.ScrollToVerticalOffset(700)
    Save-Captura '19b-versa-abajo'
    $ui.pgRevisar.ScrollToHome()

    Write-Host '--- Un auto con muchas fallas juntas (Vento)'
    Connect-Virtual 'piezas'; Show-Pagina 'navRevisar'; $rv = $script:Revision
    $pz = @($ui.icPiezas.ItemsSource)
    Test-Que ($pz.Count -eq 10 -and @($pz | Where-Object { $_.VerDibujo -ne 'Visible' }).Count -eq 0) "Vento: $(@($pz | ForEach-Object { "$($_.Titulo): $($_.Donde)" }) -join ' · ')"
    $ref = @([McKayCarScan.Piezas]::Ver($rv) | Where-Object { $_.Id -eq 'refrigeracion' })[0]
    Test-Que (@($ref.Partes | Where-Object { $_.Nivel -eq 'ok' }).Count -eq 0) 'Con el sensor de temperatura en falla, no dice que el agua está bien'
    $n = 0; foreach ($p in $pz) { $c = $ui.icPiezas.ItemContainerGenerator.ContainerFromItem($p); $c.BringIntoView(); $n++; if ($n % 2) { Save-Captura "20-piezas-$('{0:00}' -f $n)" } }
    Show-Pagina 'navInfo'
    # El peor caso: con los km anotados y la prueba de la batería también tiene que entrar en una hoja
    $rv.Bateria = $b; [void]$Ses.Completar('AB123CD', '104000', ''); Show-Revision $rv
    $pdf = Join-Path $Capturas 'informe-con-piezas.pdf'
    Test-Que (Save-Pdf $Ses.UltimoInforme $pdf) 'Arma el PDF del informe del Vento'
    $hojas = [regex]::Matches([Text.Encoding]::GetEncoding(28591).GetString([IO.File]::ReadAllBytes($pdf)), '/Type\s*/Page[^s]').Count
    Test-Que ($hojas -eq 1 -and (Get-Content $Ses.UltimoInforme -Raw -Encoding UTF8) -notmatch 'class="pz"' -and (Get-Content $Ses.UltimoInforme -Raw -Encoding UTF8) -match 'Batería al arrancar') "Con 10 fallas, los km y la batería, el informe sigue en una hoja ($hojas)"

    Write-Host '--- Contacto apagado'
    Connect-Virtual 'sinrespuesta'
    Test-Que (-not $Ses.Obd -and $ui.bxConError.Visibility -eq 'Visible') "Avisa que el auto no contesta: $($ui.txtConError.Text)"
    Save-Captura '8-sin-respuesta'

    Write-Host '--- Qué tan confiable fue la lectura'
    Connect-Virtual 'sano'
    $rv = Invoke-Revision 'AA000AA' ''
    Test-Que ($rv.Lectura.Nivel -eq 'ok' -and $ui.txtLecturaTitulo.Text -eq 'Lectura perfecta' -and $ui.icLectura.Visibility -eq 'Collapsed') "Auto sano: $($ui.txtLecturaTitulo.Text). $($ui.txtLecturaTexto.Text)"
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
    Test-Que ($vio -and @($ui.icLectura.ItemsSource).Count -eq 12 -and $ui.spLeyendo.Visibility -eq 'Visible') 'Muestra los pasos y el auto mientras lee'
    if ($vio) { Wait-Ui 700; $script:SinEspera = $true; Save-Captura '16-leyendo'; $script:SinEspera = $false }
    Wait-Tarea 60
    $rv = $script:Revision
    Test-Que ($rv.Lectura.Nivel -eq 'atencion' -and $ui.icLectura.Visibility -eq 'Visible') "Con fallas: $($ui.txtLecturaTitulo.Text). $($ui.txtLecturaTexto.Text)"
    Test-Que (@($ui.icLectura.ItemsSource)[0].Nombre -eq 'Importante · Errores pendientes') "Lo importante va primero: $(@($ui.icLectura.ItemsSource)[0].Nombre)$(@($ui.icLectura.ItemsSource)[0].Detalle)"
    Test-Que ($rv.Lectura.Paso('motor').Estado -eq 'dudoso' -and $rv.Lectura.Paso('motor').Detalle -like '*temperatura del refrigerante*') "Dice qué dato no llegó: $($rv.Lectura.Paso('motor').Detalle)"
    Test-Que ((Get-Content $Ses.UltimoInforme -Raw -Encoding UTF8) -match 'Lectura con fallas') 'El informe también lo dice'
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
    Show-Pagina 'navInicio'
    Test-Que ($ui.bxRegistro.Visibility -eq 'Visible') 'Ofrece guardar el registro aunque el auto no haya contestado'
    Invoke-Clic $ui.btnRegistroGuardar
    $regFalla = $script:RegistroGuardado
    Test-Que ((Test-Path $regFalla) -and (Get-Content $regFalla -Raw -Encoding UTF8) -match 'NO CONECT') "Guarda el registro de una conexión que falló: $($ui.txtRegistroEstado.Text)"
    Connect-Virtual 'fallas'
    $rvA = Invoke-Revision 'AB123CD' ''
    Show-Pagina 'navInicio'
    Invoke-Clic $ui.btnRegistroGuardar
    $reg = $script:RegistroGuardado
    $txt = Get-Content $reg -Raw -Encoding UTF8
    Test-Que ($txt -match "Versión de la app: $([regex]::Escape($Version))" -and $txt -match '# CONECTADO' -and $txt -match '>   0902' -and $txt -match 'Revisión terminada: problema') 'El registro tiene la versión, la conexión y la revisión'
    Test-Que (-not $txt.Contains('AB123CD') -and -not ($txt -replace ' ', '').Contains('3132333435') -and -not $txt.Contains('12345')) 'El registro no tiene la patente ni el final del chasis'
    Show-Pagina 'navErrores'; Invoke-Clic $ui.btnLeerErrores; Wait-Tarea 30; Show-Pagina 'navInicio'
    Test-Que ($ui.btnRegistroMostrar.Visibility -eq 'Collapsed') 'Si hay algo nuevo sin guardar, no dice que ya está guardado'
    Test-Que ([regex]::Matches($txt, '=== CONEXION').Count -eq 1) 'Después de guardar, la grabación nueva arranca de cero'
    $ui.pgInicio.ScrollToEnd()
    Save-Captura '12-registro-guardado'
    $ui.pgInicio.ScrollToHome()
    $ui.rbRegistro.IsChecked = $true
    Invoke-Clic $ui.btnConectar
    Test-Que ($ui.txtConError.Text -like 'Primero elegí*') 'Si no se eligió el archivo, lo pide'
    Set-RegistroElegido $reg
    Invoke-Clic $ui.btnConectar
    Wait-Tarea 60
    Test-Que ($Ses.Obd -and $Ses.Obd.EsRegistro -and $Ses.Obd.EsSimulado -and $ui.txtModoPrueba.Text -eq 'REGISTRO DE AUTO VIRTUAL') "Abre el registro guardado $($ui.txtConError.Text)"
    Save-Captura '13-registro-abierto'
    $rvB = Invoke-Revision 'AB123CD' ''
    $firma = { param($r) (@($r.Codigos | ForEach-Object { "$($_.Codigo)/$($_.Tipo)" }) + @($r.Hallazgos | ForEach-Object { $_.Titulo }) + $r.Resultado + $r.Protocolo + $r.Modo06.Count) -join '|' }
    Test-Que ((& $firma $rvA) -eq (& $firma $rvB)) 'Al repetirlo da la misma revisión que el original'
    Test-Que ($rvB.Vin -eq '9BRBD48E2C0000000' -and $rvB.Auto.Modelo -eq 'Corolla') "Igual reconoce el modelo con el chasis tapado ($($rvB.Vin))"
    Test-Que ((Get-Content $Ses.UltimoInforme -Raw -Encoding UTF8) -match 'REGISTRO GUARDADO DE UN AUTO VIRTUAL' -and $ui.txtResSub.Text -like 'REGISTRO DE AUTO VIRTUAL*') 'El informe dice que es el registro de un auto virtual'
    Save-Captura '14-registro-revision'
    Show-Pagina 'navInicio'
    Set-RegistroElegido (Join-Path $AppDir 'version.txt')
    Invoke-Clic $ui.btnConectar
    Wait-Tarea 30
    Test-Que ($ui.txtConError.Text -like '*no es un registro de McKay CarScan*') 'Avisa si el archivo no es un registro'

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
    foreach ($an in 1000, 930, 860) { $Win.Width = $an; Wait-Ui 300; $der = $ui.spInicioTexto.TranslatePoint((New-Object System.Windows.Point $ui.spInicioTexto.ActualWidth, 0), $ui.pgInicio).X; $izq = $ui.imgInicio.TranslatePoint((New-Object System.Windows.Point 0, 0), $ui.pgInicio).X; Test-Que ($ui.imgInicio.Visibility -ne 'Visible' -or $der -le $izq + 40) "Con la ventana de $an, el texto de Inicio no queda arriba del auto ($([int]$der) y $([int]$izq))" }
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
    Test-Que (@($ui.lstHistorial.ItemsSource).Count -eq 2) 'El historial guarda las revisiones'
    Save-Captura '10-historial'
    Invoke-Clic $ui.btnDesconectar; Show-Pagina 'navInicio'; Wait-Ui 200; Test-Que (@($ui.icUltimos.ItemsSource).Count -eq 2 -and $ui.spUltimos.Visibility -eq 'Visible') 'En Inicio se ven los últimos'; $ui.pgInicio.ScrollToEnd(); Save-Captura '10c-ultimos'; $ui.pgInicio.ScrollToHome()
    Write-Host '--- Autos: imágenes y listado de ARCA'
    $sw = [Diagnostics.Stopwatch]::StartNew(); Show-Pagina 'navPiezas'; $Win.Dispatcher.Invoke([Action]{}, [System.Windows.Threading.DispatcherPriority]::Loaded); $ms = $sw.ElapsedMilliseconds
    $mu = @($ui.icMuestra.ItemsSource | ForEach-Object { $_.Piezas })
    Test-Que ($mu.Count -eq 49 -and @($mu | Where-Object { -not $_.Foto }).Count -eq 0 -and (Measure-Imagenes $ui.icMuestra) -eq 49) "La pantalla Piezas muestra las $($mu.Count) ($ms ms)"
    Save-Captura '26-piezas'
    foreach ($t in 'R', 'A', 'V') { $ui["tabMuestra$t"].IsChecked = $true; Wait-Ui 200; Test-Que (@($ui.icMuestra.ItemsSource | ForEach-Object { $_.Piezas } | Where-Object { -not $_.Foto }).Count -eq 0) "Miniaturas en $($ui["tabMuestra$t"].Content): están todas"; if ($t -eq 'R') { $ui.svMuestra.ScrollToVerticalOffset(700); Save-Captura '26b-piezas-con-falla'; $ui.svMuestra.ScrollToEnd(); Save-Captura '26c-piezas-abajo'; $ui.svMuestra.ScrollToTop() } }
    $ui.txtMuestraBuscar.Text = 'valvula'; Wait-Ui 200; Test-Que (@($ui.icMuestra.ItemsSource | ForEach-Object { $_.Piezas }).Count -in 2..8) "Buscar «valvula»: $($ui.txtMuestraSub.Text)"; $ui.txtMuestraBuscar.Text = 'zzz'; Wait-Ui 100; Test-Que ($ui.txtMuestraSub.Text -like 'No hay*') 'Si no está, lo dice'; $ui.txtMuestraBuscar.Text = ''; $ui.tabMuestraG.IsChecked = $true; Wait-Ui 300
    $bt = $null; $cola = New-Object System.Collections.Queue; $cola.Enqueue($ui.icMuestra); while ($cola.Count -and -not $bt) { $z = $cola.Dequeue(); if ($z -is [System.Windows.Controls.Button] -and $z.Tag -eq 'pieza|turbo') { $bt = $z }; for ($i = 0; $i -lt [System.Windows.Media.VisualTreeHelper]::GetChildrenCount($z); $i++) { $cola.Enqueue([System.Windows.Media.VisualTreeHelper]::GetChild($z, $i)) } }
    Invoke-Clic $bt; Wait-Ui 200
    Test-Que ($ui.svPieza.Visibility -eq 'Visible' -and $ui.txtPiezaTitulo.Text -eq 'Turbo' -and $ui.wpPiezaPartes.Children.Count -eq 4 -and ([McKayCarScan.Dibujos]::Prendidas -join ' ') -eq 'turbo:r' -and $ui.txtPiezaCod.Text -like '*P0299*') "Al tocar el turbo se ve grande: $($ui.txtPiezaCodTit.Text) $($ui.txtPiezaCod.Text -replace "`n", ' / ')"
    Save-Captura '26d-pieza-turbo'
    $ui.wpPiezaPartes.Children[1].IsChecked = $true; $ui.tabPiezaA.IsChecked = $true; Test-Que (([McKayCarScan.Dibujos]::Prendidas -join ' ') -eq 'valvula:a') 'Se prende la parte y el color que uno elige'
    $ui.wpPiezaPartes.Children[3].IsChecked = $true; $ui.tabPiezaV.IsChecked = $true; Test-Que ([McKayCarScan.Dibujos]::Prendidas.Count -eq 3) 'Y todas juntas'
    $ui.tabPiezaG.IsChecked = $true; Test-Que ([McKayCarScan.Dibujos]::Prendidas.Count -eq 0) 'Y apagada'
    $malP = @(); $visto = @(); Show-PiezaGrande 'motor-l3'; foreach ($i in 1..49) { $visto += $script:PiezaGrande; if (-not $ui.ccPieza.Content -or -not $ui.txtPiezaQue.Text -or [McKayCarScan.Dibujos]::Prendidas.Count -ne 1) { $malP += $script:PiezaGrande }; Invoke-Clic $ui.btnPiezaSigue }
    Test-Que ($malP.Count -eq 0 -and @($visto | Select-Object -Unique).Count -eq 49 -and $script:PiezaGrande -eq 'motor-l3') "Con «Siguiente» se recorren las 49 $($malP -join ', ')"
    Show-PiezaGrande 'escape4'; Save-Captura '26e-pieza-escape4'; Show-PiezaGrande 'motor-v6'; Save-Captura '26f-pieza-v6'
    Invoke-Clic $ui.btnPiezaVolver; Test-Que ($ui.svPieza.Visibility -eq 'Collapsed' -and $ui.gdPiezasLista.Visibility -eq 'Visible') 'Vuelve a la lista'
    Write-Host '--- Mala fama'
    $sw = [Diagnostics.Stopwatch]::StartNew(); Show-Pagina 'navFama'; $Win.Dispatcher.Invoke([Action]{}, [System.Windows.Threading.DispatcherPriority]::Loaded); $ms = $sw.ElapsedMilliseconds
    $fa = @([McKayCarScan.MalaFama]::Todos); $en = @($ui.icFama.ItemsSource | ForEach-Object { $_.Autos })
    Test-Que ($fa.Count -eq 86 -and $en.Count -eq 86 -and (Measure-Imagenes $ui.icFama) -eq 86 -and $ms -lt 1500) "La pantalla Mala fama muestra las $($en.Count) tarjetas ($ms ms): $($ui.txtFamaSub.Text)"
    $malF = @(foreach ($x in $fa) { $f = $x.Falla; if (-not $f.Corta -or -not $f.Falla -or -not $f.Mirar -or -not $f.Quien -or -not $f.Enlaces.Count -or @($f.Enlaces | Where-Object { $_ -notmatch '^https://' }).Count -or $f.Tipo -notin 'correa', 'caja', 'motor', 'otros' -or $x.Desde -gt $x.Hasta) { $x.Id } })
    Test-Que ($malF.Count -eq 0) "Todas dicen qué falla, qué mirar, quién lo cuenta y dónde leerlo $($malF -join ', ')"
    $otroAuto = @(foreach ($x in $fa) { $im = [McKayCarScan.Imagenes]::Buscar($x.Imagen); if (-not [McKayCarScan.Imagenes]::EsSilueta($x.Imagen) -and ($im.EsMarca -ne $x.Marca -or $im.EsModelo -ne $x.Modelo -or $im.EsDesde -gt $x.Hasta -or $im.EsHasta -lt $x.Desde)) { $x.Id } })
    Test-Que ($otroAuto.Count -eq 0) "Ninguna muestra la imagen de otro auto ($(@($fa | Where-Object { [McKayCarScan.Imagenes]::EsSilueta($_.Imagen) }).Count) con silueta) $($otroAuto -join ', ')"
    $sinElegir = @(foreach ($x in $fa) { if (-not @([McKayCarScan.Modelos]::MotoresDe($x.Marca, $x.Modelo)).Count) { $x.Titulo } })
    Test-Que ($sinElegir.Count -eq 0) "Todos se pueden elegir en la app $($sinElegir -join ', ')"
    Test-Que ($en[0].Falla.DeAca -and -not $en[85].Falla.DeAca -and @($en | Where-Object { -not $_.Falla.DeAca }).Count -eq 19) "Primero las marcas con casos de acá; las otras lo dicen ($($en[0].Titulo) … $($en[85].Titulo))"
    Save-Captura '30-fama'; $ui.svFamaLista.ScrollToVerticalOffset(900); Save-Captura '30b-fama-abajo'; $ui.svFamaLista.ScrollToTop()
    foreach ($c in @('suran', 2), @('peugeot 2008', 1), @('focus 2015', 1), @('focus 2009', 0), @('correa', 12), @('citroën', 12), @('citroen', 12), @('mini', 1), @('307', 2)) {
        $ui.txtFamaBuscar.Text = $c[0]; Wait-Ui 100; $n = @($ui.icFama.ItemsSource | ForEach-Object { $_.Autos }).Count
        Test-Que ($n -eq $c[1]) "Buscar «$($c[0])»: $n · $($ui.txtFamaSub.Text)"
    }
    $ui.txtFamaBuscar.Text = ''; $ui.cbFamaMarca.SelectedItem = 'Ford'; $ui.tabFamaCaja.IsChecked = $true; Wait-Ui 150
    $en = @($ui.icFama.ItemsSource | ForEach-Object { $_.Autos })
    Test-Que ($en.Count -eq 3 -and -not @($en | Where-Object { $_.Marca -ne 'Ford' -or $_.Falla.Tipo -ne 'caja' }).Count -and $ui.btnFamaLimpiar.Visibility -eq 'Visible') "Ford y caja: $(@($en | ForEach-Object Titulo) -join ', ')"
    Save-Captura '30c-fama-ford-caja'
    Invoke-Clic $ui.btnFamaLimpiar; Wait-Ui 200; Test-Que (@($ui.icFama.ItemsSource | ForEach-Object { $_.Autos }).Count -eq 86 -and $ui.btnFamaLimpiar.Visibility -eq 'Collapsed') 'Quitar filtros vuelve a mostrar todas'
    $bt = $null; $cola = New-Object System.Collections.Queue; $cola.Enqueue($ui.icFama); while ($cola.Count -and -not $bt) { $z = $cola.Dequeue(); if ($z -is [System.Windows.Controls.Button] -and $z.Tag -eq 'fama|thp|Peugeot|208') { $bt = $z }; for ($i = 0; $i -lt [System.Windows.Media.VisualTreeHelper]::GetChildrenCount($z); $i++) { $cola.Enqueue([System.Windows.Media.VisualTreeHelper]::GetChild($z, $i)) } }
    Invoke-Clic $bt; Wait-Ui 200
    Test-Que ($ui.svFama.Visibility -eq 'Visible' -and $ui.gdFamaLista.Visibility -eq 'Collapsed' -and $ui.txtFamaTitulo.Text -eq 'Peugeot 208' -and $ui.txtFamaSolo.Text -like 'Vale solo si*' -and @($ui.icFamaEnlaces.ItemsSource).Count -eq 2 -and @($ui.icFamaOtras.ItemsSource).Count -eq 1) "Al tocar el 208 se abre: $($ui.txtFamaPie.Text) · $($ui.txtFamaCorta.Text) · también $(@($ui.icFamaOtras.ItemsSource)[0].Texto)"
    Save-Captura '30d-fama-208'; $ui.svFama.ScrollToEnd(); Save-Captura '30e-fama-208-abajo'
    $visto = @(); foreach ($i in 1..86) { $visto += $script:FamaGrande; if (-not $ui.imgFama.Source -or -not $ui.txtFamaMirar.Text) { $malF += $script:FamaGrande }; Invoke-Clic $ui.btnFamaSigue }
    Test-Que ($malF.Count -eq 0 -and @($visto | Select-Object -Unique).Count -eq 86 -and $script:FamaGrande -eq 'thp|Peugeot|208') "Con «Siguiente» se recorren las 86 $($malF -join ', ')"
    Show-FamaGrande 'kuga|Ford|Kuga'; Save-Captura '30f-fama-kuga'
    $k = 0; foreach ($x in 'direccion|Peugeot|307', 'direccion|Citroën|C4', 'correa-ds|DS|3', 'mini|Mini|Cooper S') { $k++; Show-FamaGrande $x; Test-Que ($script:FamaGrande -eq $x -and $ui.txtFamaMirar.Text) "$($ui.txtFamaTitulo.Text): $($ui.txtFamaPie.Text) · $($ui.txtFamaCorta.Text)"; Save-Captura "30g$k-fama-nuevo" }
    Invoke-Clic $ui.btnFamaVolver; Test-Que ($ui.svFama.Visibility -eq 'Collapsed' -and $ui.gdFamaLista.Visibility -eq 'Visible') 'Vuelve a la lista'
    $sw = [Diagnostics.Stopwatch]::StartNew(); Show-Pagina 'navAutos'; $Win.Dispatcher.Invoke([Action]{}, [System.Windows.Threading.DispatcherPriority]::Loaded); $ms = $sw.ElapsedMilliseconds
    Test-Que ($ms -lt 1500) "La pantalla Autos aparece en $ms milésimas"
    Wait-Ui 3500
    $sinFoto = @(foreach ($g in $ui.icAutos.ItemsSource) { foreach ($x in $g.Autos) { if (-not $x.Foto) { $x.Id } } })
    Test-Que ($sinFoto.Count -eq 0) "En la galería están todas las imágenes $($sinFoto -join ', ')"
    # Además de estar, se tienen que dibujar: se miran los píxeles de las primeras tarjetas
    $rtb = New-Object System.Windows.Media.Imaging.RenderTargetBitmap(500, 200, 96, 96, [System.Windows.Media.PixelFormats]::Pbgra32)
    $dv = New-Object System.Windows.Media.DrawingVisual; $dc = $dv.RenderOpen(); $vb = New-Object System.Windows.Media.VisualBrush $ui.icAutos; $vb.Stretch = 'None'; $vb.AlignmentX = 'Left'; $vb.AlignmentY = 'Top'
    $dc.DrawRectangle($vb, $null, (New-Object System.Windows.Rect(0, 0, 500, 200))); $dc.Close(); $rtb.Render($dv)
    $px = New-Object byte[] (500 * 200 * 4); $rtb.CopyPixels($px, 2000, 0); $tonos = @{}; for ($i = 40 * 2000; $i -lt 150 * 2000; $i += 28) { $tonos[("{0},{1},{2}" -f ($px[$i] -shr 3), ($px[$i + 1] -shr 3), ($px[$i + 2] -shr 3))] = 1 }
    Test-Que ($(if (@([McKayCarScan.Imagenes]::Todas | Where-Object { $_.Aparte }).Count) { $true } else { $tonos.Count -gt 30 })) "Y se dibujan ($($tonos.Count) colores distintos)"
    $total = 0; foreach ($g in $ui.icAutos.ItemsSource) { $total += $g.Autos.Count }
    Test-Que ($total -eq [McKayCarScan.Imagenes]::Todas.Count -and $ui.txtAutosSub.Text -like "$total imágenes de *") "La galería muestra todas las imágenes: $($ui.txtAutosSub.Text)"
    Test-Que ($ui.txtSinImagen.Text -like 'Todavía sin imagen*') "$($ui.txtSinImagen.Text)"
    $ui.svFotos.ScrollToVerticalOffset(0); Save-Captura '20-autos'
    $ui.svFotos.ScrollToVerticalOffset(1500); Save-Captura '20a-autos-abajo'; $ui.svFotos.ScrollToVerticalOffset(0)
    $ui.txtAutosBuscar.Text = 'hilux'; Wait-Ui 700
    $gh = @($ui.icAutos.ItemsSource)
    Test-Que ($gh.Count -eq 1 -and $gh[0].Titulo -eq 'Toyota Hilux' -and $gh[0].Cuenta -like '* imágenes') "Buscar «hilux» deja solo la Hilux: $($gh[0].Cuenta)"
    Save-Captura '20b-autos-hilux'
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
    Test-Que (@($ui.icCreditos.ItemsSource).Count -ge 5 -and @($ui.icCreditos.ItemsSource | ForEach-Object { $_.Filas } | Where-Object { -not $_.Nombre -or -not $_.Que }).Count -eq 0) "Créditos por tema: $(@($ui.icCreditos.ItemsSource | ForEach-Object { "$($_.Titulo) ($(@($_.Filas).Count))" }) -join ', ')"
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
    $m = @([McKayCarScan.Modelos]::MotoresDe('Ford', 'Ka') | Where-Object { $_.Nombre -like '*Dragon*' })[0]; Save-Modelo 'Ford' 'Ka' $m; Wait-Ui 300
    Test-Que (@($ui.icCampanas.ItemsSource).Count -eq 2 -and @($ui.icFamaAuto.ItemsSource).Count -eq 1 -and -not @($ui.icFamaAuto.ItemsSource)[0].Condicion) "Un Ka 2019 de 3 cilindros: $(@(@($ui.icCampanas.ItemsSource) + @($ui.icFamaAuto.ItemsSource) | ForEach-Object Titulo) -join ', ')"
    $ui.cdAvisos.BringIntoView(); Save-Captura '31c-avisos-ka'
    $bt = $null; $cola = New-Object System.Collections.Queue; $cola.Enqueue($ui.icFamaAuto); while ($cola.Count -and -not $bt) { $z = $cola.Dequeue(); if ($z -is [System.Windows.Controls.Button] -and $z.Tag -eq 'fama|correa-ka|Ford|Ka') { $bt = $z }; for ($i = 0; $i -lt [System.Windows.Media.VisualTreeHelper]::GetChildrenCount($z); $i++) { $cola.Enqueue([System.Windows.Media.VisualTreeHelper]::GetChild($z, $i)) } }
    Invoke-Clic $bt; Wait-Ui 200
    Test-Que ($ui.navFama.IsChecked -and $ui.svFama.Visibility -eq 'Visible' -and $ui.txtFamaTitulo.Text -eq 'Ford Ka' -and $ui.btnFamaVolver.Content -eq 'Volver al auto') 'Desde el aviso se abre qué mirar'
    Invoke-Clic $ui.btnFamaVolver; Wait-Ui 100; Test-Que ($ui.navRevisar.IsChecked -and $ui.btnFamaVolver.Content -eq 'Volver a todos') 'Y el botón vuelve al auto'
    $m = @([McKayCarScan.Modelos]::MotoresDe('Ford', 'Ka') | Where-Object { $_.Nombre -like '*Sigma*' })[0]; Save-Modelo 'Ford' 'Ka' $m; Wait-Ui 200
    Test-Que ($ui.spFamaAuto.Visibility -eq 'Collapsed') 'Con el motor de 4 cilindros no avisa la correa'
    $rv.Vin = ''; $rv.Marca = ''; $rv.AnioModelo = '2019'; $rv.Combustible = 'Diésel'; $rv.Patente = 'AD123EF'; Save-Modelo 'Ford' 'Ranger' $null; Wait-Ui 300
    $v = @($ui.icCampanas.ItemsSource); $f = @($ui.icFamaAuto.ItemsSource)
    Test-Que ($v.Count -eq 2 -and $script:AvisosCampana.Count -ge 2 -and $f.Count -eq 2 -and @($f | Where-Object { $_.Condicion -like 'Solo si*' }).Count -eq 2 -and $v[0].Porque -like '*no dijo su chasis*') "Una Ranger sin chasis y sin saber el motor: $(@($v + $f | ForEach-Object { "$($_.Titulo) ($($_.Condicion))" }) -join ', ')"
    $ui.cdAvisos.BringIntoView(); Save-Captura '31d-avisos-ranger'
    $rv.AnioModelo = ''; Save-Modelo 'Chevrolet' 'Tracker' $null; Wait-Ui 300; $n = @($ui.icCampanas.ItemsSource).Count
    if ($ui.btnCampanasMas.Visibility -eq 'Visible') { Invoke-Clic $ui.btnCampanasMas; Wait-Ui 100 }
    Test-Que ($n -eq 2 -and @($ui.icCampanas.ItemsSource).Count -eq $script:AvisosCampana.Count) "Con varias muestra dos y el resto con un botón ($n de $($script:AvisosCampana.Count))"
    $pdf = Join-Path $Capturas 'informe-con-avisos.pdf'; [void](Save-Pdf $Ses.UltimoInforme $pdf)
    $hojas = [regex]::Matches([Text.Encoding]::GetEncoding(28591).GetString([IO.File]::ReadAllBytes($pdf)), '/Type\s*/Page[^s]').Count
    Test-Que ($hojas -eq 1) "El informe con los avisos sigue entrando en una hoja ($hojas)"
    Save-Modelo 'Renault' 'Clio' $null; Wait-Ui 200; Test-Que ($ui.cdAvisos.Visibility -eq 'Collapsed') 'Un auto sin avisos no muestra el cartel'
    Write-Host '--- Ventana ancha: lo que se encontró va al lado del auto'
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
    $d = @([System.Windows.Controls.Grid]::GetColumn($ui.cdHallazgos), [System.Windows.Controls.Grid]::GetRow($ui.cdAuto), $ui.cdHallazgos.ActualWidth, $ui.gdAuto.ActualWidth)
    Test-Que ($d[0] -eq 2 -and $d[1] -eq 0 -and $d[2] -gt 350) "Con lugar, va a la derecha ($([int]$d[2]) de $([int]$d[3]))"
    $ui.pgRevisar.ScrollToVerticalOffset(330); Wait-Ui 200; Save-CapturaAncha '22b-ancha-auto'
    Show-Pagina 'navVivo'; Invoke-Clic $ui.btnVivo; Wait-Ui 5000; Save-CapturaAncha '22f-ancha-vivo'; Invoke-Clic $ui.btnVivo
    Show-Pagina 'navRevisar'; Start-Revision; for ($i = 0; $i -lt 60 -and $script:Tarea -and $script:Tarea.T.Porcentaje -lt 85; $i++) { Wait-Ui 60 }; Save-CapturaAncha '22g-ancha-leyendo'; Wait-Tarea 60
    Show-Pagina 'navKm'; Wait-Ui 300; Save-CapturaAncha '22h-ancha-km'; Show-Pagina 'navHistorial'; Wait-Ui 300; Save-CapturaAncha '22i-ancha-historial'
    Show-Pagina 'navAutos'; Wait-Ui 400; Save-CapturaAncha '22c-ancha-autos'; Show-Pagina 'navPiezas'; Wait-Ui 400; Save-CapturaAncha '22j-ancha-piezas'; Show-Pagina 'navFama'; Wait-Ui 400; Save-CapturaAncha '22k-ancha-fama'; Show-FamaGrande 'correa-208|Peugeot|208'; Wait-Ui 200; Save-CapturaAncha '22l-ancha-fama-208'; Hide-FamaGrande
    Show-Pagina 'navInicio'; Wait-Ui 300; Test-Que ($ui.txtInicioTitulo.Text -eq 'Toyota Corolla 2012') "En Inicio se ve el auto conectado: $($ui.txtInicioTitulo.Text)"; Save-CapturaAncha '22d-ancha-inicio'
    $Win.Content.LayoutTransform = [System.Windows.Media.Transform]::Identity; $Win.UpdateLayout(); Show-Pagina 'navRevisar'; Wait-Ui 500
    Test-Que ([System.Windows.Controls.Grid]::GetColumn($ui.cdHallazgos) -eq 0 -and [System.Windows.Controls.Grid]::GetRow($ui.cdAuto) -eq 2) 'Si se achica la ventana, pasa arriba del auto'
    $ui.pgRevisar.ScrollToVerticalOffset(150); Save-Captura '22e-angosta'
    if ($env:CARSCAN_ROMPER) { . $env:CARSCAN_ROMPER }
} catch {
    $Fallas.Add("Error inesperado: $($_.Exception.Message) $($_.InvocationInfo.PositionMessage)")
    Write-Host $_
}
$Win.Close()
if ($Fallas.Count) { Write-Host "FALLARON $($Fallas.Count) pruebas:"; $Fallas | ForEach-Object { Write-Host " - $_" }; exit 1 }
Write-Host 'Todas las pruebas de la ventana pasaron.'
exit 0

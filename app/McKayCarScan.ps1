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
[McKayCarScan.Garage]::Precargar($AppDir)      # las imágenes del garage, en otro hilo mientras se arma la ventana
[void][McKayCarScan.BarraDeTareas]::Identificar()      # antes de abrir la ventana: así la barra de tareas no muestra PowerShell
[McKayCarScan.CodigosDb]::Cargar((Join-Path $AppDir 'datos'))
[McKayCarScan.Dibujos]::Carpeta = Join-Path $AppDir 'datos\dibujos'
[McKayCarScan.Modelos]::Cargar((Join-Path $AppDir 'datos'))
[McKayCarScan.Imagenes]::Cargar((Join-Path $AppDir 'datos')); [McKayCarScan.MedidasAuto]::Cargar((Join-Path $AppDir 'datos'))
[McKayCarScan.ModulosDb]::Cargar((Join-Path $AppDir 'datos')); [McKayCarScan.MensajesDb]::Cargar((Join-Path $AppDir 'datos'))
[McKayCarScan.Fichas]::Cargar((Join-Path $AppDir 'datos')); [McKayCarScan.PlanCopia]::Cargar((Join-Path $AppDir 'datos'))
[McKayCarScan.Piezas]::Cargar((Join-Path $AppDir 'datos')); [McKayCarScan.Muestrario]::Cargar((Join-Path $AppDir 'datos')); [McKayCarScan.MalaFama]::Cargar((Join-Path $AppDir 'datos')); [McKayCarScan.Avisos]::Cargar((Join-Path $AppDir 'datos'))
[McKayCarScan.Informe]::Carpeta = Join-Path $AppDir 'ui'

# --- Colores: negro de estudio, letras claras y el color guardado para avisar -------------------------------------
# Verde = bien · ámbar = revisar · rojo = problema · celeste = leyendo. El blanco es solo para el botón principal; lo elegido lleva el borde claro.
$Pal = @{
    BG = '#080D11'; SUR = '#05080B'; SRF = '#0E161C'; INK = '#E6EFF3'; INK2 = '#D0DCE2'; MUTE = '#B3C2CA'; SOFT = '#96A7B1'
    LINE = '#1D2830'; LINE2 = '#162028'; HOV = '#101920'; SEL = '#0C1319'; BORD = '#35454F'; BTNH = '#131D24'; NAVH = '#121B22'; NAVP = '#1A262E'
    BTN = '#E6EFF3'; BTNI = '#05080B'; BTNP = '#C6D6DE'; ACC = '#8FD6F2'; ACCH = '#B8E7F9'; ACCT = '#101D25'; LEE = '#2BC8FF'
    OK = '#39D3A2'; OKT = '#0B1F1A'; WARN = '#FFB037'; WARNT = '#241B0C'; BAD = '#FF4E42'; BADT = '#2B1110'
    INFO = '#9FB0BA'; INFOT = '#0E161C'; TRACK = '#17222A'; CHK = '#5B6C77'; THUMB = '#354852'; THUMBH = '#516975'; ROWH = '#0E161C'; CHIP = '#0E161C'
}
$Nivel = @{
    problema = @{ Fondo = $Pal.BADT; Tinta = $Pal.BAD; Icono = [string][char]0xEA39 }
    atencion = @{ Fondo = $Pal.WARNT; Tinta = $Pal.WARN; Icono = [string][char]0xE7BA }
    ok       = @{ Fondo = $Pal.OKT; Tinta = $Pal.OK; Icono = [string][char]0xE73E }
    info     = @{ Fondo = $Pal.INFOT; Tinta = $Pal.INFO; Icono = [string][char]0xE946 }
    dato     = @{ Fondo = $Pal.INFOT; Tinta = $Pal.INK; Icono = [string][char]0xE946 }      # es lo que se midió: la app no dice si está bien o mal
}
# Sin nada malo, pero sin haber leído o medido todo: no va en verde
function Get-NivelResultado($rv) { Get-Nivel $(if ($rv.Resultado -eq 'ok' -and -not $rv.Completo) { 'info' } else { $rv.Resultado }) }
function Get-Nivel([string]$n) { if ($Nivel.ContainsKey($n)) { $Nivel[$n] } else { $Nivel.info } }
function New-Pincel([string]$hex) { New-Object System.Windows.Media.SolidColorBrush ([System.Windows.Media.ColorConverter]::ConvertFromString($hex)) }

# --- Ventana -----------------------------------------------------------------------------------------------
$xaml = [IO.File]::ReadAllText((Join-Path $AppDir 'ui\Ventana.xaml'), [Text.Encoding]::UTF8)
$xaml = $xaml.Replace('{{ESTILOS}}', [IO.File]::ReadAllText((Join-Path $AppDir 'ui\Estilos.xaml'), [Text.Encoding]::UTF8))
# Las dos letras de la app vienen en ui\letra; si faltan, se usan las de Windows
$DirLetra = ([Uri](Join-Path $AppDir 'ui\letra\')).AbsoluteUri.Replace(',', '%2C')
$Letras = @{ LETRA = "$DirLetra#Saira CarScan, Segoe UI"; LETRAT = "$DirLetra#Saira CarScan Titulo, Segoe UI"; ICONOS = "$DirLetra#CarScan Iconos, Segoe Fluent Icons, Segoe MDL2 Assets" }
foreach ($k in $Letras.Keys) { $xaml = $xaml.Replace("{{$k}}", [Security.SecurityElement]::Escape($Letras[$k])) }
$xaml = $xaml.Replace('{{MOTOR}}', [McKayCarScan.Sesion].Assembly.GetName().Name)
[McKayCarScan.Paleta]::Letra = New-Object System.Windows.Media.FontFamily $Letras.LETRA; [McKayCarScan.Paleta]::Titulo = New-Object System.Windows.Media.FontFamily $Letras.LETRAT
foreach ($k in $Pal.Keys) { $xaml = $xaml.Replace("{{$k}}", $Pal[$k]) }
[McKayCarScan.CartelesDeAyuda]::Limitar()      # si no, un cartel de ayuda abierto puede frenar los relojes (ver Ventana.cs)
$Win = [Windows.Markup.XamlReader]::Parse($xaml)
$ui = @{}
foreach ($m in [regex]::Matches($xaml, 'x:Name="([^"]+)"')) { $n = $m.Groups[1].Value; if (-not $ui.ContainsKey($n)) { $ui[$n] = $Win.FindName($n) } }

function Get-Imagen([string]$Ruta) { [System.Windows.Media.Imaging.BitmapFrame]::Create((New-Object System.Uri($Ruta)), [System.Windows.Media.Imaging.BitmapCreateOptions]::None, [System.Windows.Media.Imaging.BitmapCacheOption]::OnLoad) }
try {
    $ico = Join-Path $AppDir 'McKayCarScan.ico'
    if (Test-Path $ico) { $Win.Icon = Get-Imagen $ico }
} catch {}
# El logo dice qué está pasando: faros apagados al abrir, blancos siempre, celestes mientras lee y rojos con un resultado con problemas
$Logos = @{}
function Get-Logo([string]$Cual) {
    if (-not $Logos.ContainsKey($Cual)) { $f = Join-Path $AppDir "ui\logo\$Cual.png"; $Logos[$Cual] = if (Test-Path $f) { try { Get-Imagen $f } catch { $null } } else { $null } }
    $Logos[$Cual]
}
$script:LogoActual = ''
function Set-Logo([string]$Cual) { if ($script:LogoActual -ne $Cual) { $script:LogoActual = $Cual; $ui.imgLogoBarra.Source = Get-Logo "$Cual-chico" } }
function Update-Logo {
    if ($script:LogoActual -eq 'apagado') { return }      # recién abre: se prenden solos
    Set-Logo $(if ($script:Tarea -or $script:TareaVivo) { 'celeste' } elseif ($ui.navRevisar.IsChecked -and $script:Revision -and $script:Revision.Resultado -eq 'problema') { 'rojo' } else { 'blanco' })
}
Set-Logo 'apagado'
$RelojFaros = New-Object System.Windows.Threading.DispatcherTimer; $RelojFaros.Interval = [TimeSpan]::FromMilliseconds(700)
$RelojFaros.Add_Tick({ $RelojFaros.Stop(); $script:LogoActual = ''; Update-Logo })
$Win.Add_ContentRendered({ $RelojFaros.Start() })
$ui.imgAjustes.Source = Get-Logo 'blanco'; $Win.Resources['LogoVacio'] = Get-Logo 'blanco'
# Si se ancla a la barra de tareas, que abra «McKay CarScan.exe» y no PowerShell
$ExeApp = Join-Path $AppDir 'McKay CarScan.exe'
$Win.Add_SourceInitialized({ if (Test-Path $ExeApp) { [void][McKayCarScan.BarraDeTareas]::Poner((New-Object System.Windows.Interop.WindowInteropHelper $Win).Handle, $ExeApp) } })
# --- El garage: el fondo de Inicio y de las seis Herramientas -------------------------------------------------
# Sin conectar, en Inicio está la camioneta y en las demás el garage vacío. Con un auto leído, ese auto; si no se sabe cuál es, el símbolo de la app (ver Garage.cs)
$PaginasGarage = @{ pgInicio = 'pgInicio'; pgErrores = ''; pgOir = 'pgOir'; pgPuente = 'pgPuente'; pgVivo = 'svVivo' }
$script:GaAuto = ''; $script:GaLeyendo = ''; $script:GaPagina = ''
function Get-PaginaActual { foreach ($n in $Navs) { if ($ui[$n].IsChecked) { return [string]$ui[$n].Tag } }; '' }
# Con la ventana muy chica no hay lugar para el auto al lado del texto: queda de fondo, tapado
function Test-GarageChico { $ui.gdPaginas.ActualWidth -lt 660 -or $ui.gdPaginas.ActualHeight -lt 400 }
function Update-Garage {
    $pag = Get-PaginaActual; $si = $PaginasGarage.ContainsKey($pag); $g = $ui.gaFondo
    if ($si) {
        $g.Arriba = 46 + $(if ($ui.bxTira.Visibility -eq 'Visible') { $ui.bxTira.ActualHeight } else { 0 })
        $rv = $script:Revision; $con = [bool]($Ses.Obd -and $Ses.Obd.Conectado); $ini = $pag -eq 'pgInicio'; $g.Subir = if ($ini) { 62 } else { 0 }
        $id = if ($script:GaLeyendo) { $script:GaLeyendo } elseif ($rv -and ($con -or -not $ini)) { Get-Forma $rv } else { '' }
        if ($id -ne $script:GaAuto) { $entra = $ini -and -not $script:GaAuto -and $script:GaPagina -eq $pag; $script:GaAuto = $id; $g.PonerAuto($id, $entra) }
        if ($id -and $g.Auto -and $g.Auto.Id -eq $id) { $g.Mostrar('auto', $ini) } elseif (-not ($id -and $g.Preparando -and $g.Muestra)) { $g.Mostrar($(if ($ini -and -not $id) { 'camioneta' } else { 'vacio' }), $ini) }
        $l = New-Object 'System.Collections.Generic.List[McKayCarScan.CartelGarage]'
        if ($rv -and $id) { if ($pag -eq 'pgErrores' -and $script:CodigosDelAuto) { $l = [McKayCarScan.AutoPorDentro]::CartelesCodigos($rv) } }
        Set-FinTexto; $g.Rotulos.Tope = if ($pag -eq 'pgErrores') { 104 } else { 34 }      # abajo del título, que ahí es ancho
        $g.Rotulos.Poner($l, $false, [double]$(if ($pag -eq 'pgErrores') { 300 } else { 372 }))
        $si = $g.HayFondo
    }
    $ui.bdLiso.Visibility = if ($si) { 'Collapsed' } else { 'Visible' }; $g.Visibility = if ($si) { 'Visible' } else { 'Hidden' }
    if ($pag -ne $script:GaPagina) { $script:GaPagina = $pag; Set-AltoGarage; Set-FinTexto; Update-Velo $true } else { Update-Velo $false }
}
$ui.gaFondo.add_Cambio({ Update-Garage })
# Cuando hay mucho para leer, el fondo se oscurece: al bajar la página, con la explicación de un código, con todos los datos en vivo o en la prueba de la batería
function Update-Velo([bool]$DeGolpe) {
    $pag = $script:GaPagina; if (-not $PaginasGarage.ContainsKey($pag)) { return }
    $v = if (Test-GarageChico) { 0.80 } else { 0.0 }
    if ($pag -eq 'pgErrores' -and $ui.svDetalle.Visibility -eq 'Visible') { $v = 0.95 }
    if ($pag -eq 'pgVivo' -and ($ui.bxBateria.Visibility -eq 'Visible' -or ($ui.ugVivo.Children.Count -and -not $script:VivoEnFila))) { $v = 0.95 }
    if ($pag -eq 'pgPuente' -and $script:PuAbierta) { $v = 0.95 }
    if ($PaginasGarage[$pag]) { $sv = $ui[$PaginasGarage[$pag]]; $v = [Math]::Max($v, [Math]::Min(1, $sv.VerticalOffset / [Math]::Max(60, $sv.ViewportHeight * 0.30)) * 0.95) }
    $ui.gaFondo.Tapar($v, $DeGolpe)
}
# Los carteles de la izquierda del auto van abajo del texto, no arriba
function Set-FinTexto { $t = switch ($script:GaPagina) { 'pgOir' { $ui.spOirTexto } 'pgPuente' { $ui.spPuTexto } 'pgErrores' { $ui.lstCodigos } }; $ui.gaFondo.Rotulos.TextoHasta = if (-not $t -or $script:GaPagina -eq 'pgErrores') { 0 } else { $ui.gaFondo.Arriba + 26 + $t.ActualHeight + 12 } }
foreach ($x in 'spOirTexto', 'spPuTexto') { $ui[$x].Add_SizeChanged({ Set-FinTexto; $ui.gaFondo.Rotulos.InvalidateVisual() }) }
foreach ($x in 'pgInicio', 'pgOir', 'pgPuente', 'svVivo') { $ui[$x].Add_ScrollChanged({ param($s, $e) if ($e.VerticalChange -and $s.IsVisible) { Update-Velo $false } }) }
# Lo de arriba de cada pantalla ocupa casi todo el alto, para que se vea el auto; de lo que sigue asoma el principio
function Set-AltoGarage {
    $w = $ui.gdPaginas.ActualWidth; $h = $ui.gdPaginas.ActualHeight; if ($w -le 0 -or $h -le 0) { return }
    $ch = Test-GarageChico; $texto = if ($ch) { 560 } elseif ($w -ge 800) { 372 } else { 320 }
    foreach ($x in 'spOirTexto', 'spPuTexto') { $ui[$x].MaxWidth = $texto }; $ui.spInicioTexto.MaxWidth = if ($ch) { 560 } elseif ($w -ge 1150) { 420 } elseif ($w -ge 900) { 372 } else { 330 }
    # Lo que queda a la altura del auto termina antes del paragolpes
    $libre = [Math]::Max(250, $ui.gaFondo.EnPantalla(510, 0).X - $ui.gaFondo.Menu - 34 - 16); foreach ($x in 'bxConError', 'txtInicioLee') { $ui[$x].MaxWidth = if ($ch) { 560 } else { [Math]::Min(372, $libre) } }; $ui.bxInicioRes.MaxWidth = if ($ch) { 560 } elseif ($w -ge 960) { 420 } else { [Math]::Max(280, $libre) }
    $conAuto = $ui.icInicioCuadros.Visibility -eq 'Visible'
    $asoma = if ($conAuto) { $h - 26 - 126 } else { [Math]::Min($h - 26 - 150, [Math]::Max($h - 26 - 224, $ui.gaFondo.PisoPortada - $ui.gaFondo.Arriba - 26)) }      # sin auto, abajo entran enteros «Tus autos», sin tapar las ruedas
    $ui.gdPortada.MinHeight = if ($ch) { 0 } else { [Math]::Max(330, $asoma) }
    foreach ($x in 'gdOirCab', 'gdPuCab') { $ui[$x].MinHeight = if ($ch -or ($x -eq 'gdPuCab' -and $script:PuAbierta)) { 0 } else { [Math]::Max(330, $h - 26 - 78) } }
    Set-AltoVivo
}
$ui.gdPaginas.Add_SizeChanged({ Set-AltoGarage; Update-Garage })
$ui.bxTira.Add_SizeChanged({ if ($PaginasGarage.ContainsKey($script:GaPagina)) { $ui.gaFondo.Arriba = 46 + $ui.bxTira.ActualHeight } })
if (-not $Prueba) { [McKayCarScan.Obd]::EsperaContacto = 240; [McKayCarScan.Obd]::EsperaLlave = 120 }      # si falta poner el contacto, sigue buscando hasta cuatro minutos: se puede cortar
$InicioTitulo = $ui.txtInicioTitulo.Text; $InicioTexto = $ui.txtInicioTexto.Text

$es = New-Object System.Globalization.CultureInfo('es-AR')
$ui.txtFechaHoy.Text = (Get-Date).ToString("dddd d 'de' MMMM", $es)
$ui.txtVersion.Text = "Versión $Version · Base de códigos: $([McKayCarScan.CodigosDb]::Cantidad.ToString('N0', $es)) códigos en español ($([McKayCarScan.CodigosDb]::ConDetalle) con explicación completa) y $([McKayCarScan.CodigosDb]::CantidadDeMarca) propios de marcas."
$ui.txtVersion.ToolTip = "Los datos quedan en $Datos"

[McKayCarScan.Registrador]::Version = $Version
$Ses = New-Object McKayCarScan.Sesion
$script:Tarea = $null        # la tarea que está corriendo (conectar, revisar o leer errores)
$script:TareaVivo = $null    # los datos en vivo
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
$Paginas = 'pgInicio', 'pgRevisar', 'pgErrores', 'pgOir', 'pgPuente', 'pgVivo', 'pgHistorial', 'pgAutos', 'pgPiezas', 'pgFama', 'pgAjustes'
$Navs = 'navInicio', 'navRevisar', 'navCopiar', 'navHistorial', 'navErrores', 'navOir', 'navPuente', 'navVivo', 'navAutos', 'navPiezas', 'navFama', 'navAjustes'
# Arriba, lo de todos los días. El resto está en «Más herramientas»: se abre con el botón, o solo si se entra a una de esas pantallas
$NavsMas = 'navErrores', 'navOir', 'navPuente', 'navVivo', 'navAutos', 'navPiezas', 'navFama'
function Set-Mas([bool]$Abierto) { $ui.spMas.Visibility = if ($Abierto) { 'Visible' } else { 'Collapsed' }; $ui.txtMasIco.Text = [string][char]$(if ($Abierto) { 0xE70D } else { 0xE76C }) }
$script:MasSolo = $false      # se abrió solo: se cierra solo al salir
# «Escuchar al auto» y «Aprender con Claude» no están en el menú: aparecen mientras se está ahí, o con la charla abierta
function Update-NavOcultos { foreach ($x in 'navOir', 'navPuente') { $ui[$x].Visibility = if ($ui[$x].IsChecked -or ($x -eq 'navPuente' -and $script:PuAbierta)) { 'Visible' } else { 'Collapsed' } } }
$ui.btnMas.Add_Click({ $script:MasSolo = $false; Set-Mas ($ui.spMas.Visibility -ne 'Visible'); if ($ui.spMas.Visibility -eq 'Visible') { $ui.spMas.UpdateLayout(); $ui.navErrores.BringIntoView() } })
foreach ($n in $Navs) {
    $ui[$n].Add_Click({ if ($script:ClTapa -and (Test-Claude)) { Hide-Claude } })      # en una ventana muy angosta el panel de Claude ocupa todo: al elegir otra pantalla, se corre
    $ui[$n].Add_Checked({
        param($s)
        Update-NavOcultos
        if ($s.Name -in $NavsMas) { if ($ui.spMas.Visibility -ne 'Visible') { Set-Mas $true; $script:MasSolo = $true } } elseif ($script:MasSolo) { Set-Mas $false; $script:MasSolo = $false }
        foreach ($p in $Paginas) { $ui[$p].Visibility = if ($p -eq $s.Tag) { 'Visible' } else { 'Collapsed' } }
        switch ($s.Tag) {
            'pgInicio' { if ($ui.btnRegistroMostrar.Visibility -eq 'Visible' -and $Ses.Registrador.HayNuevo) { Reset-TarjetaRegistro }; Update-Ultimos }
            'pgOir' { Show-Oir $script:Revision }
            'pgPuente' { Show-Puente }
            'pgHistorial' { $script:BorrarDe = ''; $script:HistAuto = ''; $ui.txtHistAviso.Visibility = 'Collapsed'; Update-Historial }
            'pgPiezas' { if (-not $ui.icMuestra.ItemsSource) { Update-Muestra } }
            'pgFama' { if (-not $ui.icFama.ItemsSource) { Update-Fama } }
            'pgAutos' { Set-ModoAutos ($s.Name -eq 'navCopiar'); if (-not $ui.icAutos.ItemsSource -and -not $script:ArcaLista) { Update-PestanaAutos }; if ($ui.svCopiar.Visibility -eq 'Visible') { Show-Copiar } elseif ($ui.svViAuto.Visibility -eq 'Visible') { $ui.btnViUsar.IsEnabled = -not $script:Tarea -and [bool]@($ui.icViCopias.ItemsSource).Count } elseif ($ui.tabVirtuales.IsChecked) { Update-Virtuales } }
            'pgVivo' { Update-ListaVivo; $ui.svVivo.ScrollToTop() }
            'pgAjustes' { $ui.txtMemoria.Text = [McKayCarScan.Memoria]::Resumen(); if (-not $script:Tarea) { Update-Respaldo }; $ui.pgAjustes.ScrollToHome(); if ($ui.spRegTexto.Visibility -eq 'Visible') { $ui.txtRegistro.Text = $Ses.Registro(); $ui.txtRegistro.ScrollToEnd() } }
        }
        $s.BringIntoView()      # con la ventana baja, que el elegido no quede escondido
        $ui.rlMenu.Ir($s)
        Update-Logo; Update-Tira; Update-Garage
    })
}
$ui.rlMenu.Ir($ui.navInicio)      # al abrir: se prende sola apenas está dibujado
function Show-Pagina([string]$Nav) { $ui[$Nav].IsChecked = $true }
# Una parte del informe, con su título arriba de todo
function Set-Detalle([bool]$Si) { Set-Ver $ui.spTecnico $Si; $ui.btnTecnico.Content = if ($Si) { 'Ocultar el detalle' } else { $BotonTecnico } }
function Show-Seccion([string]$Cual) {
    Show-Pagina 'navRevisar'
    # Si está en «Ver el detalle», se abre
    if (-not $ui.spTecnico.IsVisible) { $m = $ui[$Cual]; while ($m -and $m -ne $ui.spTecnico) { $m = [System.Windows.LogicalTreeHelper]::GetParent($m) }; if ($m) { Set-Detalle $true; $ui.pgRevisar.UpdateLayout() } }
    if (-not $ui[$Cual].IsVisible) { return }; $ui.pgRevisar.UpdateLayout(); $ui.pgRevisar.ScrollToVerticalOffset($ui[$Cual].TransformToAncestor($ui.spRevisar).Transform((New-Object System.Windows.Point 0, 0)).Y + 22)
}
$ui.btnEstadoAuto.Add_Click({ Show-Pagina 'navInicio' })
# Botones que están adentro de las listas: su Tag dice qué hacen («ir|navErrores» lleva a una pantalla; si no, es una ficha de origen o una página)
$Win.AddHandler([System.Windows.Controls.Primitives.ButtonBase]::ClickEvent, [System.Windows.RoutedEventHandler] {
    param($s, $e)
    $q = $e.OriginalSource
    # Si estaba en un menú de tres puntitos, el menú se cierra
    if ($q -is [System.Windows.Controls.Button]) { $m = $q; while ($m -and $m -isnot [System.Windows.Controls.Primitives.Popup]) { $m = [System.Windows.LogicalTreeHelper]::GetParent($m) }; if ($m) { $m.IsOpen = $false } }
    if ($q -isnot [System.Windows.Controls.Button] -or $q -is [System.Windows.Controls.Primitives.ToggleButton] -or $q.Tag -isnot [string] -or -not $q.Tag) { return }
    if ($q.Tag.StartsWith('voto|')) { $b = $q.Tag.Split([char[]]'|'); $Ses.Claude.Estado.Votar([int]$b[1], $b[2] -eq 'si'); Update-Claude; return }
    if ($q.Tag.StartsWith('sec|')) { Show-Seccion $q.Tag.Substring(4) } elseif ($q.Tag.StartsWith('cod|')) { Show-CodigoDeLaRevision $q.Tag.Substring(4) } elseif ($q.Tag.StartsWith('lec|')) { $b = $q.Tag.Split([char[]]'|', 3); Invoke-Lectura $b[1] $b[2] } elseif ($q.Tag.StartsWith('bib|')) { $b = $q.Tag.Split([char[]]'|', 3); Invoke-Biblioteca $b[1] $b[2] } elseif ($q.Tag.StartsWith('vi|')) { $b = $q.Tag.Split([char[]]'|', 4); Invoke-Virtual $b[1] $b[2] $b[3] } elseif ($q.Tag.StartsWith('cargar|')) { $b = $q.Tag.Split([char[]]'|', 3); Invoke-Cargar $b[1] $b[2] } elseif ($q.Tag.StartsWith('ir|')) { Show-Pagina $q.Tag.Substring(3) } elseif ($q.Tag.StartsWith('pieza|')) { Show-PiezaGrande $q.Tag.Substring(6) } elseif ($q.Tag.StartsWith('fama|')) { if (-not $ui.navFama.IsChecked) { $id = $q.Tag.Substring(5); $script:VolverA = $(if ($ui.navAutos.IsChecked) { 'navAutos' } else { 'navRevisar' }); Show-Pagina 'navFama'; Show-FamaGrande $id; Set-VolverAlAuto $true } else { Show-FamaGrande $q.Tag.Substring(5) } } elseif ($q.Tag.StartsWith('auto|')) { Show-AutoGrande $q.Tag.Substring(5) } elseif ($q.Tag.StartsWith('informe|')) { $f = $q.Tag.Substring(8); if (Test-Path -LiteralPath $f) { Start-Process $f } } elseif ($q.Tag.StartsWith('codigo|')) { Show-CodigoDeLaRevision $q.Tag.Substring(7) } elseif ($q.Tag -match '^https://') { Start-Process $q.Tag } else { Show-Ficha $q.Tag }
})
# --- ¿De dónde sale? -----------------------------------------------------------------------------------------
$TintaCerteza = @{ seguro = $Pal.OK; probable = $Pal.ACC; dudoso = $Pal.WARN; sindato = $Pal.MUTE }
function Show-Ficha([string]$Id) {
    $f = [McKayCarScan.Fichas]::De($Id)
    $ui.txtFichaTitulo.Text = $f.Titulo
    $ui.txtFichaCerteza.Text = $f.CertezaTexto; $ui.txtFichaCerteza.Foreground = New-Pincel $TintaCerteza[$f.Certeza]
    $ui.bxFichaCerteza.BorderBrush = New-Pincel $TintaCerteza[$f.Certeza]
    $ui.txtFichaPorque.Text = $f.Porque
    $ui.icFichaFuentes.ItemsSource = @(foreach ($x in $f.Fuentes) {
        $c = @($(if ($x.Fecha) { "Leído el $(([datetime]$x.Fecha).ToString('dd/MM/yyyy'))" }), $(if ($x.Version) { "versión $($x.Version)" }), $x.Licencia) | Where-Object { $_ }
        [pscustomobject]@{ Nombre = $x.Nombre; Que = $x.Que; Cuando = $c -join ' · '; Enlace = $x.Enlace }
    })
    $script:FichaDe = $f.Id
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
# Un paso suelto, con el auto ya conectado: mientras espera el contacto se puede cortar, y el informe queda como estaba
function Set-SoloPaso { if ($script:Tarea) { $script:Tarea.Corta = $true; $script:Tarea.SoloPaso = $true; Update-Tira } }
function Set-Ocupado([bool]$Si) {
    foreach ($b in 'btnConectar', 'btnCargarVirtual', 'btnAdaptador', 'btnOtraVezSi', 'btnTira', 'btnPareceSi', 'btnPareceNo', 'btnRevisar', 'btnLeerErrores', 'btnDesconectar', 'btnVivo', 'btnElegirModelo', 'btnCopiarInicio', 'btnCopiarConectado', 'btnCopiarEste', 'btnSumarMotor', 'btnAirbag', 'btnIdioma', 'btnIdiomaNo', 'btnMinuto', 'btnOir', 'btnPu', 'btnCoEmpezar', 'btnCoSeguir', 'btnViUsar', 'btnAprender', 'btnAprenderNo', 'cbAprender', 'btnOtroAuto', 'btnBatEmpezar', 'btnRegistroGuardar', 'btnRespaldo', 'btnRecuperar') { $ui[$b].IsEnabled = -not $Si }
    Update-Logo; Update-Tira
}
$Reloj = New-Object System.Windows.Threading.DispatcherTimer
$Reloj.Interval = [TimeSpan]::FromMilliseconds(120)
$Reloj.Add_Tick({
    $t = $script:Tarea
    if (-not $t) { return }
    $t.Paso.Text = if ($t.Corta -and $t.T.FaltaContacto) { 'Esperando...' } else { $t.T.Paso }
    if ($t.Lectura -and $Ses.Obd -and $Ses.Obd.Calidad -and -not [object]::ReferenceEquals($Ses.Obd.Calidad, $t.Anterior)) { Show-Lectura $Ses.Obd.Calidad; if (-not $t.T.Terminada) { Show-Leyendo $Ses.Obd.Calidad } }
    $t.Barra.Value = $t.T.Porcentaje
    # El adaptador anda y el auto no contesta: se dice bien grande, y no hay que tocar nada. Cuando ponen el contacto, sigue
    if ($t.Corta -and [bool]$t.SinContacto -ne $t.T.FaltaContacto) {
        $t.SinContacto = $t.T.FaltaContacto; Update-Tira
        if (-not ($Ses.Obd -and $Ses.Obd.Conectado)) { $ui.txtInicioTitulo.Text = if ($t.SinContacto) { 'Poné el contacto' } else { $InicioTitulo }; $ui.txtInicioTexto.Text = if ($t.SinContacto) { 'El auto todavía no contesta. Cuando lo pongas sigo sola: no hace falta tocar nada. Si ya está puesto, esperá: sigo probando.' } else { $InicioTexto } }
    }
    if ($t.Bateria) { Show-BateriaMidiendo $t.T }
    if ($t.T.Terminada) {
        $script:Tarea = $null
        $t.Barra.Visibility = 'Collapsed'; $ui.btnCortar.Visibility = 'Collapsed'
        if ($t.Lectura) { Hide-Leyendo }
        Set-Ocupado $false
        try { & $t.Fin $t.T } catch { $t.Paso.Text = "Algo falló al mostrar el resultado: $($_.Exception.Message)" }
        if (Test-Desenchufado) { if ($ui.navPuente.IsChecked) { Show-Puente } }
        Update-Logo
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
$ui.btnRefrescarPuertos.Add_Click({ Update-Puertos })
$cambioModo = {
    $ui.spPuerto.Visibility = if ($ui.rbPuerto.IsChecked) { 'Visible' } else { 'Collapsed' }
    $ui.spWifi.Visibility = if ($ui.rbWifi.IsChecked) { 'Visible' } else { 'Collapsed' }
    # El botón dice con qué se va a conectar, cuando no es lo de siempre
    $ui.txtBtnAdaptador.Text = if ($ui.rbWifi.IsChecked) { 'Adaptador: WiFi' } elseif ($ui.rbPuerto.IsChecked) { "Adaptador: $(if ($ui.cbPuerto.SelectedItem) { $ui.cbPuerto.SelectedItem.Tag } else { 'elegir puerto' })" } else { 'Adaptador' }
}
foreach ($r in 'rbAuto', 'rbPuerto', 'rbWifi') { $ui[$r].Add_Checked($cambioModo) }
$ui.cbPuerto.Add_SelectionChanged($cambioModo)

# --- Los cuadros de arriba a la derecha y el de elegir un auto: se abre uno por vez. Se cierran tocando afuera o con Escape
$Cuadros = @{ bxAdaptador = 'btnAdaptador'; bxAyuda = 'btnAyuda' }
function Show-Cuadro([string]$Cual) { foreach ($x in @($Cuadros.Keys)) { $si = $x -eq $Cual -and $ui[$x].Visibility -ne 'Visible'; $ui[$x].Visibility = if ($si) { 'Visible' } else { 'Collapsed' }; $ui[$Cuadros[$x]].BorderBrush = New-Pincel $(if ($si) { $Pal.INK } else { $Pal.BORD }) } }
$ui.btnAdaptador.Add_Click({ if ($ui.bxAdaptador.Visibility -ne 'Visible') { $antes = if ($ui.cbPuerto.SelectedItem) { $ui.cbPuerto.SelectedItem.Tag }; Update-Puertos; foreach ($i in $ui.cbPuerto.Items) { if ($i.Tag -eq $antes) { $ui.cbPuerto.SelectedItem = $i } } }; Show-Cuadro 'bxAdaptador' })
$ui.btnAyuda.Add_Click({ Show-Cuadro 'bxAyuda' })
function Test-Adentro($Que, [string[]]$De) {
    while ($Que) {
        foreach ($x in $De) { if ([object]::ReferenceEquals($Que, $ui[$x])) { return $true } }
        $arriba = if ($Que -is [System.Windows.Media.Visual]) { [System.Windows.Media.VisualTreeHelper]::GetParent($Que) }; if (-not $arriba) { $arriba = [System.Windows.LogicalTreeHelper]::GetParent($Que) }; if (-not $arriba) { $arriba = $Que.TemplatedParent }      # las listas que se despliegan son otra ventana
        $Que = $arriba
    }
    $false
}
$Win.Add_PreviewMouseDown({ param($s, $e) foreach ($x in @($Cuadros.Keys)) { if ($ui[$x].Visibility -eq 'Visible' -and -not (Test-Adentro $e.OriginalSource @($x, $Cuadros[$x]))) { Show-Cuadro ''; break } } })

# Los que se pueden usar sin enchufar nada: los que copió la persona y los de prueba. Se toca uno y carga
function Show-ElegirAuto {
    if ($script:Tarea) { return }
    Show-Cuadro ''
    $mios = @([McKayCarScan.AutosCopiados]::Todos() | Where-Object { $_.ParaUsar } | Sort-Object { $_.Ultima.Fecha } -Descending)
    $ui.icElegirMios.ItemsSource = @(foreach ($a in $mios) {
        $km = Get-KmTexto $a.Ultima.Km
        [pscustomobject]@{ Tiene = [McKayCarScan.AutoVirtual]::QueTiene($a); Etiqueta = "cargar|copia|$($a.Id)"; Foto = [McKayCarScan.Imagenes]::Miniatura([McKayCarScan.Holograma]::De($a)); Titulo = $(if ($a.Nombre) { $a.Nombre } else { $a.Titulo }); Pie = (@($km, $a.Ultima.Fecha.ToString('dd/MM/yyyy')) | Where-Object { $_ }) -join ' · ' }
    })
    if (-not $ui.icElegirPrueba.ItemsSource) {
        $ui.icElegirPrueba.ItemsSource = @(foreach ($a in [McKayCarScan.AutoVirtual]::Lista) {
            $t, $que = $a[1] -split ' · ', 2; $t = ($t -replace ' \(.*$', '') -replace '^VW ', 'Volkswagen '; $x = New-Object McKayCarScan.AutoReconocido
            if ($t -match '^(\S+) (.+) (\d{4})$') { $x.Marca = $Matches[1]; $x.Modelo = $Matches[2]; $x.Anio = $Matches[3] }
            $f = ''; foreach ($k in '', 'hatchback', 'sedan') { if (-not $f -or [McKayCarScan.Imagenes]::EsSimbolo($f)) { $x.Carroceria = $k; $f = [McKayCarScan.Imagenes]::De($x, $k) } }      # hay modelos con y sin baúl
            [pscustomobject]@{ Tiene = [McKayCarScan.AutoVirtual]::Crear($a[0]).QueTiene(); Etiqueta = "cargar|prueba|$($a[0])"; Foto = [McKayCarScan.Imagenes]::Miniatura($f); Titulo = $t; Pie = "$($que.Substring(0, 1).ToUpper())$($que.Substring(1))" }
        })
    }
    Set-Ver $ui.txtElegirSinMios (-not $mios.Count); $ui.svElegirAuto.ScrollToTop(); $ui.bxElegirAuto.Visibility = 'Visible'
}
function Hide-ElegirAuto { $ui.bxElegirAuto.Visibility = 'Collapsed' }
$ui.btnCargarVirtual.Add_Click({ Show-ElegirAuto }); $ui.btnElegirCerrar.Add_Click({ Hide-ElegirAuto })
$ui.bxElegirAuto.Add_MouseLeftButtonDown({ param($s, $e) if ([object]::ReferenceEquals($e.OriginalSource, $ui.bxElegirAuto)) { Hide-ElegirAuto } })
function Invoke-Cargar([string]$Que, [string]$Id) { Hide-ElegirAuto; switch ($Que) { 'copia' { Use-Virtual $Id '' } 'prueba' { Start-Todo $false @('virtual', $Id) } } }

function Update-EstadoAuto {
    $o = $Ses.Obd
    if ($o -and $o.Conectado) {
        $nombre = if ($script:Revision -and $script:Revision.Auto.Reconocido) { $script:Revision.Auto.Titulo } elseif ($script:Revision -and $script:Revision.Marca) { "$($script:Revision.Marca) $($script:Revision.AnioModelo)".Trim() } else { 'Auto conectado' }
        $ui.txtAutoNombre.Text = $nombre
        if ($o.EsVirtual) {
            if ($o.EsRegistro -and $nombre -eq 'Auto conectado') { $ui.txtAutoNombre.Text = 'Lectura guardada' }
            $ui.txtAutoSub.Text = if ($o.EsRegistro -and $o.EsSimulado) { 'Es de un auto virtual' } elseif ($o.EsCopia) { 'Auto virtual' } elseif ($o.EsRegistro) { 'No es en vivo' } else { 'Auto virtual' }
            $ui.txtModoPrueba.Text = if ($o.EsRegistro -and $o.EsSimulado) { 'LECTURA DE AUTO VIRTUAL' } elseif ($o.EsCopia) { 'AUTO VIRTUAL · COPIA DE UNO REAL' } elseif ($o.EsRegistro) { 'LECTURA GUARDADA' } else { 'AUTO VIRTUAL (prueba)' }
            $ui.txtConVirtual.Text = if ($o.EsRegistro -and $o.EsSimulado) { 'Es la lectura guardada de un auto virtual: los datos son simulados.' } elseif ($o.EsCopia) { 'Es la copia de un auto real: contesta lo que contestó ese día. Lo que no se copió, no se sabe.' } elseif ($o.EsRegistro) { 'Es la repetición de una lectura guardada: los datos son de cuando se grabó, no de ahora.' } else { 'Es un auto virtual: sirve para probar la app, los datos son simulados. Para un auto de verdad, tocá «Conectar otro auto».' }
            $ui.elAutoPunto.Fill = New-Pincel $Pal.WARN
        } else {
            $ui.txtAutoSub.Text = 'Conectado'
            $ui.elAutoPunto.Fill = New-Pincel $Pal.OK
        }
        $ui.btnEstadoAuto.ToolTip = if ($o.EsVirtual) { 'No hay un auto enchufado' } else { "Conectado por $($o.Elm.Canal.Descripcion)" }
        $ui.txtConTitulo.Text = if ($o.EsCopia) { 'Auto virtual' } elseif ($o.EsRegistro) { 'Lectura abierta' } else { 'Conectado con el auto' }
        $ui.txtConVirtual.Visibility = if ($o.EsVirtual) { 'Visible' } else { 'Collapsed' }
        $ui.txtConAviso.Text = $o.AvisoAdaptador
        $ui.txtConAviso.Visibility = if ($o.AvisoAdaptador) { 'Visible' } else { 'Collapsed' }
        $ui.bxConectado.Visibility = 'Visible'
        $ui.btnDesconectar.Visibility = 'Visible'
        # Con el auto conectado, Inicio es un resumen: lo de conectar queda guardado hasta que se pida
        foreach ($x in 'btnConectar', 'btnCopiarInicio', 'spInicioArriba') { $ui[$x].Visibility = 'Collapsed' }; Show-Cuadro ''; $ui.btnCopiarConectado.Visibility = if ($o.EsRegistro) { 'Collapsed' } else { 'Visible' }
        $ui.txtInicioLee.Visibility = 'Collapsed'; $ui.wpInicioBotones.Visibility = 'Visible'
        $rvI = $script:Revision
        $ui.bxInicioRes.Visibility = if ($rvI) { 'Visible' } else { 'Collapsed' }
        $ui.icInicioCuadros.Visibility = if ($rvI) { 'Visible' } else { 'Collapsed' }
        if ($rvI) { $nI = Get-NivelResultado $rvI; $ui.txtInicioRes.Foreground = New-Pincel $nI.Tinta; $ui.txtInicioResIco.Foreground = New-Pincel $nI.Tinta; $ui.txtInicioResIco.Text = $nI.Icono; $ui.txtInicioRes.Text = $rvI.ResultadoTexto; $ui.icInicioCuadros.ItemsSource = @((Get-Cuadros $rvI) | Select-Object -First 4) }
        $ui.txtAdaptador.Text = "Adaptador: $(if ($o.EsVirtual) { 'ninguno, es una prueba.' } elseif ($o.AvisoAdaptador) { $o.AvisoAdaptador } else { 'contesta bien.' })"
        $mods = @($o.NombreEcu.GetEnumerator() | ForEach-Object { "$($_.Value) ($($_.Key))" }) -join ', '
        $chip = if ($o.Chip) { $o.Chip } else { $o.Elm.Version }
        $ui.txtInicioTitulo.Text = if ($o.EsCopia) { 'Auto virtual' } elseif ($o.EsRegistro) { 'Lectura abierta' } elseif ($script:Revision -and $script:Revision.Auto.Reconocido) { $script:Revision.Auto.Titulo } else { 'Auto conectado' }
        $ui.txtInicioTexto.Text = if ($o.EsCopia) { 'Es la copia de un auto real. Contesta lo que contestó ese día.' } elseif ($o.EsRegistro) { 'Es una lectura guardada: el auto no está enchufado.' } elseif ($script:Revision) { "Revisado a las $($script:Revision.Fecha.ToString('HH:mm')).$(if ($script:Revision.Patente) { " Patente $($script:Revision.Patente)." })" } else { 'El auto está conectado.' }
        $ui.txtConDetalle.Text = "Adaptador: $($o.Elm.Canal.Descripcion) · $chip`nProtocolo: $($o.Elm.ProtocoloTexto)`nComputadoras que contestaron: $mods`nBatería: $($o.Voltaje)"
    } else {
        $ui.txtInicioTitulo.Text = $InicioTitulo; $ui.txtInicioTexto.Text = $InicioTexto
        $ui.txtAutoNombre.Text = 'Sin conectar'
        $ui.txtAutoSub.Text = 'Enchufá el adaptador'
        $ui.elAutoPunto.Fill = New-Pincel $Pal.SOFT; $ui.btnEstadoAuto.ToolTip = 'Conexión con el auto'
        foreach ($x in 'btnConectar', 'btnCopiarInicio', 'spInicioArriba') { $ui[$x].Visibility = 'Visible' }; $ui.txtInicioLee.Visibility = 'Visible'
        foreach ($x in 'wpInicioBotones', 'bxInicioRes', 'icInicioCuadros') { $ui[$x].Visibility = 'Collapsed' }
        $ui.txtAdaptador.Text = 'Adaptador: no hay ninguno conectado.'
        $ui.bxConectado.Visibility = 'Collapsed'
        $ui.btnDesconectar.Visibility = 'Collapsed'
    }
    # Arriba del menú, la foto del auto que se está mirando
    $foto = if ($o -and $o.Conectado -and $script:Revision) { [McKayCarScan.Imagenes]::Miniatura((Get-Forma $script:Revision)) } else { $null }
    $ui.imgAutoIco.Source = $foto; $ui.imgAutoIco.Visibility = if ($foto) { 'Visible' } else { 'Collapsed' }; $ui.bdAutoIco.Visibility = if ($foto) { 'Collapsed' } else { 'Visible' }
    Update-Tira; Set-AltoGarage; Update-Garage
}

# Dos botones, «Revisar el auto» y «Copiar el auto»: los dos conectan solos, con el adaptador que diga «Adaptador»
# Otro auto: se limpia todo lo del anterior. Su revisión ya quedó en el Historial
$ui.btnOtroAuto.Add_Click({
    if ($script:Tarea) { return }
    Save-Datos $false; Stop-Vivo
    $habia = $script:Revision -and -not $script:Revision.EsSimulado
    $Ses.Desconectar(); $Ses.OlvidarAuto()
    Clear-Auto; Show-Lectura $null
    foreach ($c in $Casilleros) { Set-Casillero $c ''; $script:Editado[$c] = $false }
    $script:HuboRevision = $false; $script:VinDeLosDatos = ''; $script:ConexionDeLosDatos = $null
    $ui.txtRevPaso.Text = ''; foreach ($x in 'bxRevError', 'bxConError') { $ui[$x].Visibility = 'Collapsed' }
    $ui.txtConPaso.Text = if ($habia) { 'Listo para otro auto. El anterior quedó en Historial.' } else { 'Listo para otro auto.' }
    Update-EstadoAuto; Reset-TarjetaRegistro; Update-Ultimos; $ui.pgInicio.ScrollToHome()
})

# --- Los dos pasos: contacto y motor prendido. Dice en cuál está y qué falta -----------------------------------
$script:TiraIr = ''
$PaginasTira = 'navInicio', 'navRevisar', 'navErrores', 'navOir', 'navVivo'      # «Aprender con Claude» tiene sus propios pasos
# El airbag de este auto todavía no se leyó, y se puede preguntar
function Test-FaltaAirbag($rv) { [bool]($rv -and -not $rv.Airbag -and -not $rv.AirbagNoLlega -and -not $rv.ModulosFallo -and $Ses.Obd -and -not $Ses.Obd.EsRegistro -and $rv.Modulos.Count -and $Ses.Obd.PuedeAirbag($rv)) }
# Hay computadoras que no contestaron, y esa marca tiene otro idioma que todavía no se probó. Hay que pedírselo, así que lo decide la persona
function Get-OtroIdioma($rv) { if ($rv -and $Ses.Obd -and $Ses.Obd.Conectado -and -not $Ses.Obd.EsRegistro) { $Ses.Obd.FaltaProbar($rv) } }
function Update-Tira {
    $o = $Ses.Obd; $con = [bool]($o -and $o.Conectado); $rv = if ($con) { $script:Revision } else { $null }
    # En Inicio, sin auto, lo de enchufar lo dice el texto del medio: a la izquierda y arriba no se repite
    $solo = -not $con -and -not $script:Tarea -and $ui.navInicio.IsChecked; foreach ($x in 'elAutoPunto', 'txtAutoSub') { Set-Ver $ui[$x] (-not $solo) }
    # Sin auto conectado, el cartel de auto virtual va solo donde se siguen viendo sus datos
    Set-Ver $ui.bxModoPrueba ([bool]$(if ($con) { $o.EsVirtual } else { $script:Revision -and $script:Revision.EsVirtual -and -not $ui.navInicio.IsChecked -and @($PaginasTira | Where-Object { $ui[$_].IsChecked }).Count }))
    $ver = -not ($con -and $o.EsRegistro) -and @($PaginasTira | Where-Object { $ui[$_].IsChecked }).Count
    $ui.bxTira.Visibility = if ($ver) { 'Visible' } else { 'Collapsed' }
    if (-not $ver) { return }
    $falta = if ($rv) { [McKayCarScan.Reporte]::FaltaMedir($rv) } else { '' }
    # Si se leyó con el motor en marcha, el paso del contacto no está hecho: hay computadoras que solo contestan con el motor apagado
    $apagar = [bool]($rv -and $rv.FaltaApagado); $hecho = @([bool]($rv -and -not $apagar), [bool]($rv -and $rv.EnMarcha)); $toca = if (-not $hecho[0]) { 0 } elseif (-not $hecho[1]) { 1 } else { 2 }
    foreach ($i in 0..1) {
        $n = $i + 1; $tinta = if ($hecho[$i]) { $Pal.OK } elseif ($i -eq $toca) { $Pal.INK } else { $Pal.SOFT }
        $ui["bdPaso$n"].BorderBrush = New-Pincel $tinta; $ui["bdPaso$n"].Background = New-Pincel $(if ($hecho[$i]) { $Pal.OKT } elseif ($i -eq $toca) { $Pal.NAVP } else { $Pal.BG })
        $ui["icPaso$n"].Text = if ($hecho[$i]) { [string][char]0x2713 } else { "$n" }; $ui["icPaso$n"].Foreground = New-Pincel $tinta
        $ui["txtPaso$n"].Foreground = New-Pincel $(if ($hecho[$i]) { $Pal.INK2 } else { $tinta }); $ui["txtPaso$n"].FontWeight = if ($i -eq $toca) { 'SemiBold' } else { 'Normal' }
    }
    $sinAirbag = Test-FaltaAirbag $rv; $otro = Get-OtroIdioma $rv
    $corta = [bool]($script:Tarea -and $script:Tarea.Corta); $sinContacto = $corta -and $script:Tarea.T.FaltaContacto
    $q = if ($corta -and $script:Tarea.T.Cancelada) { 'Cortando...', '', '' }
        elseif ($sinContacto) { 'Poné el contacto: sigo sola.', 'Cortar', 'cortar' }
        elseif ($script:Tarea -and $con) { 'Leyendo el auto: no apagues el contacto.', $(if ($corta -and -not $script:Tarea.SoloPaso) { 'Cortar' } else { '' }), 'cortar' }
        elseif ($script:Tarea) { 'Buscando el auto...', $(if ($corta) { 'Cortar' } else { '' }), 'cortar' }
        elseif ($solo) { '', '', '' }
        elseif (-not $con) { 'Poné el contacto, sin arrancar.', 'Revisar el auto', 'conectar' }
        elseif ($apagar) { 'Falta: apagá el motor y dejá el contacto puesto.', 'Ya lo apagué', 'apagado' }
        elseif ($toca -eq 0) { 'Falta leer el auto.', 'Revisar', 'revisar' }
        elseif ($toca -eq 1 -and $sinAirbag) { 'Falta el airbag: se lee antes de arrancar.', 'Leer el airbag', 'airbag' }
        elseif ($toca -eq 1 -and $otro) { 'Unas computadoras no contestaron. Se puede probar otro idioma.', 'Ver', 'idioma' }
        elseif ($toca -eq 1) { 'Falta: arrancá el motor, sin mover el auto.', 'Ya lo arranqué', 'motor' }
        elseif ($falta -eq 'frio' -and -not $rv.EsSimulado) { 'La mezcla se mide en caliente: dejalo unos minutos.', 'Medir de nuevo', 'motor' }
        elseif ($sinAirbag) { if ($rv.EsSimulado) { 'Falta el airbag.', 'Leer el airbag', 'airbag' } else { 'Falta el airbag: apagá el motor y dejá el contacto puesto.', 'Ya lo apagué', 'airbag' } }
        elseif (-not $rv.Minuto) { 'Listo. Si querés, grabá un minuto del motor.', 'Grabar', 'minuto' }
        else { 'Listo: terminó la lectura.', '', '' }
    $ui.txtTira.Foreground = New-Pincel $(if ($sinContacto) { $Pal.WARN } else { $Pal.INK2 }); $ui.btnTira.IsEnabled = -not $script:Tarea -or $corta; $ui.btnTira.ToolTip = if ($corta) { 'También con la tecla Escape' } else { $null }
    $ui.txtTira.Text = $q[0]; $ui.btnTira.Content = $q[1]; $script:TiraIr = $q[2]; $ui.btnTira.Visibility = if ($q[1]) { 'Visible' } else { 'Collapsed' }
}
# Cortar la búsqueda o la lectura: con el botón o con Escape. Se desconecta y queda como si no se hubiera tocado nada
function Stop-Lectura {
    if (-not $script:Tarea -or -not $script:Tarea.Corta -or $script:Tarea.T.Cancelada) { return $false }
    $script:Tarea.T.Cancelada = $true; $ui.btnCortar.IsEnabled = $false; Update-Tira; $true
}
function Show-Cortado { $script:LuegoCopiar = $null; $script:LuegoPuente = $null; $script:AlInforme = $false; $Ses.Desconectar(); Show-Pagina 'navInicio'; $ui.txtConPaso.Text = 'Cortado. Cuando quieras, empezá de nuevo.'; Update-EstadoAuto; Reset-TarjetaRegistro; Update-Ultimos; $ui.pgInicio.ScrollToHome() }
$ui.btnCortar.Add_Click({ [void](Stop-Lectura) })
$ui.btnTira.Add_Click({ switch ($script:TiraIr) { 'cortar' { [void](Stop-Lectura) } 'conectar' { Start-Todo $false } 'revisar' { Show-Pagina 'navRevisar'; Start-Revision } 'motor' { Show-Seccion 'cdMotorInforme'; Start-SumarMotor }; 'apagado' { Start-LeerApagado } 'airbag' { Start-Airbag $true } 'idioma' { Show-Seccion 'cdFallas'; $ui.spIdioma.BringIntoView() } 'minuto' { Show-Seccion 'cdMotorInforme'; $ui.spMinuto.BringIntoView(); Start-Minuto } } })
$ui.btnConTecnico.Add_Click({ $si = $ui.txtConDetalle.Visibility -eq 'Collapsed'; $ui.txtConDetalle.Visibility = if ($si) { 'Visible' } else { 'Collapsed' }; $ui.btnConTecnico.Content = if ($si) { 'Ocultar lo técnico' } else { 'Ver lo técnico' } })
# Los dos botones de Inicio hacen lo mismo al principio: conectan y leen todo. «Copiar» sigue con la copia; si no, se abre el informe
# Elegido: sin adaptador, un auto virtual o una lectura guardada (@('virtual', id) o @('registro', archivo))
function Start-Todo([bool]$Copiar, $Elegido) {
    if ($script:Tarea) { return }
    Show-Pagina 'navInicio'; Show-Cuadro ''
    $script:LuegoCopiar = if ($Copiar) { Get-Date } else { $null }
    Stop-Vivo
    $ui.bxConError.Visibility = 'Collapsed'
    if ($Elegido) { $modo = $Elegido[0]; $destino = $Elegido[1] }
    elseif ($ui.rbWifi.IsChecked) { $modo = 'wifi'; $destino = $ui.txtWifi.Text }
    elseif ($ui.rbPuerto.IsChecked) {
        if (-not $ui.cbPuerto.SelectedItem) { $ui.txtConError.Text = 'No hay puertos COM. Enchufá el adaptador y tocá «Adaptador», arriba a la derecha.'; $ui.bxConError.Visibility = 'Visible'; return }
        $modo = 'serie'; $destino = "$($ui.cbPuerto.SelectedItem.Tag)@$(([string]$ui.cbBaudios.SelectedItem) -replace '\D', '')"
    }
    else { $modo = 'serie'; $destino = '' }
    $Ses.Biblioteca = $null
    Start-Conexion $modo $destino
}
$ui.btnConectar.Add_Click({ Start-Todo $false }); $ui.btnCopiarInicio.Add_Click({ $script:CoAuto = ''; Start-Todo $true })
$script:ModoConexion = ''
function Start-Conexion([string]$modo, [string]$destino) {
    $script:ModoConexion = $modo
    $Ses.Desconectar()      # la conexión anterior: si no, mientras busca seguiría diciendo «Conectado»
    $script:Revision = $null
    Clear-Auto
    Show-Lectura $null; $ui.txtRevPaso.Text = ''; $ui.bxRevError.Visibility = 'Collapsed'
    Update-EstadoAuto
    Start-Tarea ($Ses.Conectar($modo, $destino)) $ui.txtConPaso $ui.pbCon {
        param($t)
        if ($t.Cancelada) { Show-Cortado; return }
        if ($t.Error) {
            $ui.txtConPaso.Text = ''
            $ui.txtConError.Text = $t.Error; $script:LuegoCopiar = $null; $script:DriverDe = if ($modo -eq 'wifi') { $null } else { [McKayCarScan.UsbSinPuerto]::Ultimo }; Set-Ver $ui.btnDriver ([bool]($script:DriverDe -and $script:DriverDe.Enlace))
            $ui.bxConError.Visibility = 'Visible'
        } else {
            $ui.txtConPaso.Text = 'Conectado.'
        }
        Update-EstadoAuto
        Reset-TarjetaRegistro
        # Conectar y revisar es un solo paso: se ve leer en Inicio, con el auto en el garage, y al terminar se abre el informe
        $script:AlInforme = -not $t.Error
        if (-not $t.Error) { if ($script:ModoConexion -eq 'registro') { Show-Pagina 'navRevisar' }; Start-Revision }
    }
    $script:Tarea.Corta = $true; $ui.btnCortar.IsEnabled = $true; $ui.btnCortar.Visibility = 'Visible'; Update-Tira
}
$ui.btnDriver.Add_Click({ if ($script:DriverDe -and $script:DriverDe.Enlace) { Start-Process $script:DriverDe.Enlace } })
$ui.btnDesconectar.Add_Click({ Stop-Vivo; $Ses.Desconectar(); $ui.txtConPaso.Text = 'Desconectado.'; Update-EstadoAuto; Update-BotonesRevision; Update-Ultimos })
# Si se desenchufó el adaptador, se desconecta sola y lo dice. Aunque lo hayan vuelto a enchufar, hay que conectar de nuevo
function Test-Desenchufado {
    if (-not $Ses.Obd -or $script:Tarea -or $Ses.Obd.Enchufado) { return $false }
    $ui.btnDesconectar.RaiseEvent((New-Object System.Windows.RoutedEventArgs([System.Windows.Controls.Primitives.ButtonBase]::ClickEvent)))
    $ui.txtConPaso.Text = [McKayCarScan.Obd]::Desenchufado
    $true
}
$ui.btnIrRevisar.Add_Click({ Show-Pagina 'navRevisar' })

# --- Registro para revisar: guardar toda la conversación con el adaptador, o abrir una guardada --------------
$script:RegistroGuardado = ''; $script:AlInforme = $false
$script:CarpetaRegistros = [McKayCarScan.Lecturas]::Carpeta; $script:EscritorioDe = [Environment]::GetFolderPath('Desktop')
function Reset-TarjetaRegistro {
    $con = [bool]($Ses.Obd -and $Ses.Obd.Conectado)
    $ui.bxRegistro.Visibility = if ($Ses.Registrador.Vacio -or $con -or ($Ses.Obd -and $Ses.Obd.EsRegistro)) { 'Collapsed' } else { 'Visible' }      # con el auto conectado no hace falta: la lectura se guarda sola, y para tenerlo entero está «Copiar el auto»
    $ui.txtRegistroTitulo.Text = '¿Algo no anduvo? Guardá lo que pasó'
    $ui.txtRegistroTexto.Text = 'La app grabó todo lo que habló con el adaptador. Guardalo en un archivo y pasalo, así se ve qué falló. No lleva la patente, y el final del número de chasis va tapado.'
    foreach ($x in 'txtRegistroEstado', 'bxGuardado', 'bxOtraVez', 'btnRegistroMostrar') { $ui[$x].Visibility = 'Collapsed' }
}
# Si salió bien, un cartel verde grande; si no, en rojo qué pasó
$script:GuardadoEn = $null
function Show-RegistroEstado([string]$Texto, [bool]$Bien) {
    $ui.txtRegistroEstado.Text = $Texto; $ui.txtRegistroEstado.Foreground = New-Pincel $Pal.BAD; $ui.txtGuardado.Text = $Texto
    $ui.txtRegistroEstado.Visibility = if ($Bien) { 'Collapsed' } else { 'Visible' }
    foreach ($x in 'bxGuardado', 'btnRegistroMostrar') { $ui[$x].Visibility = if ($Bien) { 'Visible' } else { 'Collapsed' } }
    if ($Bien -and $Ses.Obd) { $script:GuardadoEn = @{ Hora = (Get-Date).ToString('HH:mm'); De = $Ses.Obd } }
}
# Si este auto ya se guardó, primero se pregunta
function Test-OtraVez {
    if (-not $script:GuardadoEn -or -not [object]::ReferenceEquals($script:GuardadoEn.De, $Ses.Obd)) { return $false }
    $ui.txtOtraVez.Text = "Ya guardaste este auto a las $($script:GuardadoEn.Hora). ¿Otra vez?"
    $ui.bxOtraVez.Visibility = 'Visible'; $ui.bxOtraVez.BringIntoView(); $true
}
$ui.btnOtraVezNo.Add_Click({ $ui.bxOtraVez.Visibility = 'Collapsed' })
$ui.btnOtraVezSi.Add_Click({ $ui.bxOtraVez.Visibility = 'Collapsed'; Save-Registro })
function Show-Dialogo($Dialogo) { $Dialogo.ShowDialog($Win) }
$ui.btnElegirRegistro.Add_Click({
    $d = New-Object Microsoft.Win32.OpenFileDialog
    $d.Title = 'Elegí la lectura'; $d.Filter = 'Lecturas de McKay CarScan (*.txt)|*.txt'; $d.InitialDirectory = $script:CarpetaRegistros
    if (Show-Dialogo $d) { Hide-ElegirAuto; Start-Todo $false @('registro', $d.FileName) }
})
$ui.btnRegistroGuardar.Add_Click({ if (-not (Test-OtraVez)) { Save-Registro } })
function Save-Registro {
    try {
        $script:RegistroGuardado = $Ses.GuardarRegistro($script:CarpetaRegistros)
        Show-RegistroEstado "Quedó en Historial, «Lecturas para pasar»: $([IO.Path]::GetFileName($script:RegistroGuardado))" $true
    } catch {
        $m = $_.Exception; while ($m.InnerException) { $m = $m.InnerException }
        Show-RegistroEstado "No se pudo guardar: $($m.Message)" $false
    }
}
$ui.btnRegistroMostrar.Add_Click({ if (Test-Path -LiteralPath $script:RegistroGuardado) { Start-Process explorer.exe "/select,`"$($script:RegistroGuardado)`"" } })

# --- Qué tan confiable fue la lectura ------------------------------------------------------------------------
$script:LecturaFirma = ''
$script:LecturaAbierta = $true
$IconoPaso = @{ ok = [string][char]0xE73E; dudoso = [string][char]0xE7BA; fallo = [string][char]0xE711; noinforma = [string][char]0xE738; encurso = [string][char]0xE768; pendiente = [string][char]0xE712 }
$TintaPaso = @{ ok = $Pal.OK; dudoso = $Pal.WARN; fallo = $Pal.BAD; noinforma = $Pal.MUTE; encurso = $Pal.LEE; pendiente = $Pal.SOFT }
function Show-Lectura($q) {
    if (-not $q) { $ui.bxLectura.Visibility = 'Collapsed'; $script:LecturaFirma = ''; return }
    $pasos = @($q.Ordenados)
    $firma = "$($q.Nivel)|$($q.Corte)|$($script:LecturaAbierta)|" + (@($pasos | ForEach-Object { "$($_.Id)=$($_.Estado)$($_.Detalle)" }) -join ';')
    if ($firma -eq $script:LecturaFirma) { return }
    $script:LecturaFirma = $firma
    $n = Get-Nivel $q.Nivel
    $ui.bxLectura.Visibility = 'Visible'
    $ui.txtLecturaIco.Text = $n.Icono; $ui.txtLecturaIco.Foreground = New-Pincel $n.Tinta
    $ui.txtLecturaTitulo.Text = $q.Titulo; $ui.txtLecturaTitulo.Foreground = New-Pincel $(if ($q.Nivel -in 'problema', 'atencion') { $n.Tinta } else { $Pal.INK })
    $ui.txtLecturaTexto.Text = $q.Texto
    $ui.txtLecturaHacer.Text = "Qué hacer: $($q.QueHacer)"
    $ui.txtLecturaHacer.Visibility = if ($q.QueHacer) { 'Visible' } else { 'Collapsed' }
    $ui.icLectura.ItemsSource = @(foreach ($p in $pasos) {
        $mal = $p.Estado -eq 'fallo' -or $p.Estado -eq 'dudoso'
        [pscustomobject]@{ Icono = $IconoPaso[$p.Estado]; Tinta = $TintaPaso[$p.Estado]; Letra = $(if ($p.Estado -in 'noinforma', 'pendiente') { $Pal.MUTE } else { $Pal.INK })
            Nombre = $(if ($mal -and $p.Importante) { "Importante · $($p.Nombre)" } else { $p.Nombre }); Detalle = $(if ($p.Detalle) { ": $($p.Detalle)" } else { '' }) }
    })
    $ui.icLectura.Visibility = if ($script:LecturaAbierta) { 'Visible' } else { 'Collapsed' }
    $ui.btnLecturaDetalle.Content = if ($script:LecturaAbierta) { 'Ocultar los pasos' } else { 'Ver los pasos' }
    $ui.btnLecturaDetalle.Visibility = if ($q.Terminada) { 'Visible' } else { 'Collapsed' }
}
$ui.btnLecturaDetalle.Add_Click({ $script:LecturaAbierta = -not $script:LecturaAbierta; if ($script:LecturaActual) { Show-Lectura $script:LecturaActual } })
# Mientras lee: el mismo auto del resultado, con la línea en lo que se está leyendo. Apenas llega el chasis, se dice qué auto es; antes, el símbolo de la app
$script:LeyendoVin = ''
function Show-Leyendo($q) {
    $vin = [string]$Ses.Obd.VinLeido
    if ($script:OrdenActual -ne 'leyendo') { $script:LeyendoVin = '-'; Set-Orden 'leyendo' }
    if ($vin -ne $script:LeyendoVin) {
        $script:LeyendoVin = $vin
        $a = if ($vin.Length -eq 17) { [McKayCarScan.Modelos]::Reconocer($vin, '', [McKayCarScan.Vin]::Fabricante($vin), [McKayCarScan.Vin]::Anio($vin), '', 0) } else { New-Object McKayCarScan.AutoReconocido }
        # Recién ahora se sabe cuál es: entra al garage
        $script:GaLeyendo = if ($vin.Length -eq 17) { [McKayCarScan.Imagenes]::De($a, [string]$a.Carroceria) } else { '' }
        $ui.txtLeyendoAuto.Text = if ($a.Marca) { "Leyendo $($a.MarcaCorta) $($a.Modelo) $($a.Anio)".Trim() -replace '  +', ' ' } else { 'Leyendo el auto' }
        $ui.txtInicioLeyendo.Text = $ui.txtLeyendoAuto.Text; Update-Garage
    }
    if ($ui.spInicioLee.Visibility -ne 'Visible') { $ui.spInicioLee.Visibility = 'Visible'; foreach ($x in 'spInicioTexto', 'spInicioAbajo') { $ui[$x].Visibility = 'Collapsed' }; $ui.pgInicio.ScrollToHome() }
    $ui.icInicioPasos.ItemsSource = $ui.icLectura.ItemsSource
    [void](Show-Escenario $(if ($script:GaLeyendo) { $script:GaLeyendo } else { [McKayCarScan.Imagenes]::SinModelo }) ([McKayCarScan.Repaso]::Leyendo($q)))
}
function Hide-Leyendo {
    $script:GaLeyendo = ''
    $ui.spInicioLee.Visibility = 'Collapsed'; foreach ($x in 'spInicioTexto', 'spInicioAbajo') { $ui[$x].Visibility = 'Visible' }
    Set-Orden $(if ($script:Revision -or ($Ses.Ultima)) { 'resultado' } else { 'vacio' })
}
# El orden de la pantalla: leyendo, la lectura primero; con el resultado, el resultado primero y los datos para anotar después
function Set-Orden([string]$Como) {
    $o = switch ($Como) { 'leyendo' { 'spLeyendoTitulo', 'spRevPaso', 'ccAuto', 'cdDatos' } 'resultado' { 'spResultado', 'ccAuto', 'spInforme', 'spVisual', 'bxLectura', 'cdDatos', 'spRevPaso' } default { 'spRevTitulo', 'ccAuto', 'spRevPaso', 'bxLectura', 'cdDatos' } }
    if ($script:OrdenActual -eq $Como) { return }
    $script:OrdenActual = $Como
    $foco = [System.Windows.Input.Keyboard]::FocusedElement     # si justo está escribiendo la patente, no se le corta
    $ui.spRevisar.Children.Clear()
    foreach ($n in $o) { [void]$ui.spRevisar.Children.Add($ui[$n]) }
    $ui.spRevTitulo.Visibility = if ($Como -eq 'vacio') { 'Visible' } else { 'Collapsed' }
    $ui.spLeyendoTitulo.Visibility = if ($Como -eq 'leyendo') { 'Visible' } else { 'Collapsed' }
    $ui.spRevPaso.Margin = if ($Como -eq 'leyendo') { '0,14,0,0' } elseif ($Como -eq 'vacio') { '0,16,0,0' } else { '0' }
    if ($Como -eq 'vacio') { [void](Show-Escenario ([McKayCarScan.Imagenes]::SinModelo) ([McKayCarScan.Repaso]::Antes())) }; Set-AltoEscenario
    if ($foco -is [System.Windows.Controls.TextBox] -and $foco.Name -in 'txtPatente', 'txtKm', 'txtNotas') { $ui.spRevisar.UpdateLayout(); [void]$foco.Focus() }
}
$script:OrdenActual = ''
# Al terminar: si salió todo bien queda cerrado; si algo falló, abierto
function Complete-Lectura($q) { $script:LecturaActual = $q; $script:LecturaAbierta = -not $q -or $q.Nivel -ne 'ok'; Show-Lectura $q }

# --- Revisar auto usado -------------------------------------------------------------------------------------
# Los cuadros de arriba llevan a su parte del informe
function Get-Cuadros($rv) {
    $ir = @{ errores = 'sec|cdFallas'; km = 'sec|cdKmInforme'; computadoras = 'sec|cdCompuInforme'; luz = 'sec|cdFallas'; borrado = 'sec|cdHistoria'; bateria = 'sec|cdMotorInforme' }
    , @(foreach ($c in [McKayCarScan.Informe]::Cuadros($rv)) { $n = Get-Nivel $c[3]; [pscustomobject]@{ Titulo = $c[1]; Valor = $c[2]; Detalle = $c[4]; Tinta = $(if ($c[3] -eq 'info') { $Pal.INK2 } else { $n.Tinta }); Ir = $ir[$c[0]] } })
}
# El número y su unidad no se separan al pasar de renglón («8,9 V», «+33 %»)
function Join-Unidad([string]$t) { [regex]::Replace($t, '(\d) (V|%|km|°C|rpm)(?![\w/])', ('$1' + [char]160 + '$2')) }
function ConvertTo-Fila($h) {
    $n = Get-Nivel $h.Nivel
    [pscustomobject]@{ Titulo = Join-Unidad $h.Titulo; Detalle = $h.Detalle; Fondo = $n.Fondo; Tinta = $n.Tinta; Icono = $n.Icono; Certeza = $(if ($h.Certeza -in 'seguro', 'probable', 'dudoso') { "Dato $($h.CertezaTexto.ToLower())" } else { $h.CertezaTexto }); TintaCerteza = $(if ($h.Certeza -eq 'dudoso') { $Pal.WARN } else { $Pal.MUTE }); Porque = $h.Porque
        Ficha = $h.Ficha; VerCerteza = $(if ($h.Porque) { 'Visible' } else { 'Collapsed' }); VerFicha = $(if ($h.Ficha) { 'Visible' } else { 'Collapsed' }) }
}
function Show-Resultado($rv) {
    $nv = Get-NivelResultado $rv
    $ui.spResultado.Visibility = 'Visible'
    $ui.txtResIco.Text = $nv.Icono; $ui.txtResIco.Foreground = New-Pincel $nv.Tinta
    # «Tiene problemas: revisalo con un mecánico antes de comprar»: lo primero va grande y el consejo, abajo
    $p = $rv.ResultadoTexto.Split([string[]]@(': '), 2, 'None'); $script:Repaso = [McKayCarScan.Repaso]::De($rv)
    # Cuántas cosas hay para mirar o, si no coinciden, los km. Si faltó leer algo importante, eso va primero
    if ($script:Repaso.Titulo -and -not $rv.RegistroIncompleto -and -not $rv.FaltaLeer.Count) { $p = @($script:Repaso.Titulo, $(if ($p.Count -gt 1) { $p[1] } else { 'preguntá o revisá cada una antes de comprar' })) }
    $ui.txtResTitulo.Text = $p[0]; $g = if ($p[0].Length -gt 34) { 25 } elseif ($p[0].Length -gt 21) { 29 } else { 36 }; $ui.txtResTitulo.FontSize = $g; $ui.txtResTitulo.LineHeight = $g + 5; $ui.txtResIco.FontSize = $g - 5      # un título largo va más chico, y los botones quedan siempre a la derecha
    $ui.txtResQue.Text = if ($p.Count -gt 1) { $p[1].Substring(0, 1).ToUpper() + $p[1].Substring(1) + '.' } elseif ($rv.Resultado -eq 'ok') { 'Igual conviene que lo vea un mecánico antes de comprar.' } else { 'Abajo está cada una, con qué hacer.' }; if ($script:Repaso.Tambien -and $p[0] -eq $script:Repaso.Titulo) { $ui.txtResQue.Text += " $($script:Repaso.Tambien)" }
    $ui.txtResSin.Text = (@($rv.SinRevisarTexto, $(if ($rv.SinCopiar) { "Al copiarlo faltó preguntar $(if ($rv.SinCopiar -eq 1) { 'una cosa' } else { "$($rv.SinCopiar) cosas" }): de eso no se sabe nada." })) | Where-Object { $_ }) -join ' '; $ui.bxResSin.Visibility = if ($ui.txtResSin.Text) { 'Visible' } else { 'Collapsed' }
    $auto = @($(if ($rv.Auto.Reconocido) { $rv.Auto.Titulo } else { "$($rv.Marca) $($rv.AnioModelo)".Trim() }), $rv.Patente) | Where-Object { $_ }
    $pre = @(if ($rv.EsRegistro) { if ($rv.EsSimulado) { 'LECTURA DE AUTO VIRTUAL' } elseif ($rv.EsCopia) { 'AUTO VIRTUAL, COPIADO' } else { 'LECTURA GUARDADA' } } elseif ($rv.EsVirtual) { 'AUTO VIRTUAL (prueba)' })
    $ui.txtResSub.Text = (@($pre) + @($auto) + $rv.Fecha.ToString('dd/MM/yyyy HH:mm').Replace(' ', [string][char]160) + @(if ($rv.Juntadas) { "con lo de otra$(if ($rv.Juntadas -gt 1) { "s $($rv.Juntadas)" }) lectura$(if ($rv.Juntadas -gt 1) { 's' })" })) -join ' · '
    $ui.icCuadros.ItemsSource = Get-Cuadros $rv
    # Lo que no está ya en «Fallas» ni en «Kilómetros». Lo que está bien queda en «Ver el detalle»
    $malos = @($rv.Hallazgos | Where-Object { $_.Nivel -notin 'ok', 'dato' -and -not [McKayCarScan.Reporte]::YaEsta($rv, $_) }); $bien = @($rv.Hallazgos | Where-Object { $_.Nivel -in 'ok', 'dato' })
    $ui.txtHallazgos.Text = if ($rv.Juntos().Count) { 'También se encontró' } else { 'Qué se encontró' }
    $ui.icHallazgos.ItemsSource = @(foreach ($h in $malos) { ConvertTo-Fila $h }); Set-Ver $ui.cdHallazgos ([bool]$malos.Count)
    $ui.icBien.ItemsSource = @(foreach ($h in $bien) { ConvertTo-Fila $h }); Set-Ver $ui.cdBien ([bool]$bien.Count)
}
# --- El informe por partes: fallas, km, computadoras, historia del motor y cómo está ahora (ver Reporte.cs) -------
function ConvertTo-Renglon($f, [string]$Ficha = '') {
    $n = Get-Nivel $f.Nivel; $Ver = @{ $true = 'Visible'; $false = 'Collapsed' }
    [pscustomobject]@{ Nombre = $f.Nombre; Valor = Join-Unidad $f.Valor; Nota = $f.Nota; VerNota = $Ver[[bool]$f.Nota]; Tinta = $(if ($f.Nivel -eq 'info') { $Pal.SOFT } else { $n.Tinta }); TintaValor = $(if (-not $f.Sabe) { $Pal.MUTE } elseif ($f.Nivel -in 'problema', 'atencion') { $n.Tinta } else { $Pal.INK }); Ficha = $Ficha; VerFicha = $Ver[[bool]$Ficha]; Marca = $f.Marca; VerMarca = $Ver[[bool]$f.Marca] }
}
# Una computadora: cuántos errores tiene, cuáles son y qué quieren decir
function ConvertTo-RenglonCompu($f, $rv) {
    $m = if ($f.Tipo -eq 'airbag') { $rv.Airbag } elseif ($f.Tipo) { @($rv.Modulos | Where-Object { $_.Tipo -eq $f.Tipo -and $_.Contesto })[0] }
    if ($m -and $m.Errores.Count) {
        $t = @(foreach ($e in $m.Errores) { $q = [McKayCarScan.TipoDeFalla]::Texto($e.TipoFalla); "$($e.Codigo) · $(if ($e.Info.Conocido) { $e.Info.Titulo } else { 'propio de la marca, sin explicación' })$(if ($q) { " ($q)" }) · $($e.Cuando.ToLower())" }) | Select-Object -Unique
        $resto = ($f.Nota -replace '^[^.]*\.\s*').Trim(); $van = @($t).Count
        $f.Nota = (@($t | Select-Object -First 10) + @($(if ($van -gt 10) { "y $($van - 10) más" }), $resto) | Where-Object { $_ }) -join "`n"
    }
    ConvertTo-Renglon $f $f.Ficha
}
function ConvertTo-Grupo($g) { [pscustomobject]@{ Titulo = $g.Titulo; Pie = $g.Pie; VerPie = $(if ($g.Pie) { 'Visible' } else { 'Collapsed' }); Filas = @(foreach ($f in $g.Filas) { ConvertTo-Renglon $f $f.Ficha }) } }
function Show-Informe($rv) {
    # Fallas: cada una una sola vez, con todos los lugares donde apareció. Tocarla lleva a la explicación
    $fallas = @(foreach ($c in $rv.Juntos()) { $f = ConvertTo-FilaCodigo $c.Info "$($c.DondeTexto) · $($c.ComoTexto.ToLower())" $true; if ($c.Clases.Count) { $f.Titulo = $c.Titulo }; $f | Add-Member NoteProperty Fuerza $c.Fuerza; $f | Add-Member NoteProperty Ir "cod|$($c.Codigo)" -PassThru })
    # Primero las rojas, y entre iguales la que el auto tiene más firme (permanente, después guardada, después vista una vez)
    $orden = @{ problema = 0; atencion = 1 }; $fallas = @($fallas | Sort-Object { if ($orden.ContainsKey([string]$_.Nivel)) { $orden[[string]$_.Nivel] } else { 2 } }, { -$_.Fuerza }, Codigo)
    $ui.icFallas.ItemsSource = $fallas; Set-Ver $ui.icFallas ([bool]$fallas.Count); Set-Ver $ui.btnFallasVer ([bool]$fallas.Count)
    $ui.txtFallas.Text = if ($rv.FaltaLeer.Count) { "No se pudo leer: $($rv.FaltaLeer -join ', '). Puede haber más de las que se ven." } elseif ($fallas.Count) { 'Tocá una para ver qué es y qué decirle al mecánico.' } else { 'Ninguna, en las computadoras que contestaron.' }
    $luz = @(foreach ($f in [McKayCarScan.Reporte]::DeLasFallas($rv)) { ConvertTo-Renglon $f }); $ui.icFallasLuz.ItemsSource = $luz; Set-Ver $ui.icFallasLuz ([bool]$luz.Count)
    # Kilómetros
    $ui.ccLineaKm.Content = [McKayCarScan.Dibujos]::LineaKm($rv); Set-Ver $ui.ccLineaKm ([bool]$ui.ccLineaKm.Content); Set-Texto $ui.txtLineaKm ([McKayCarScan.Reporte]::BorradoFrase($rv))
    $k = $rv.Km; $n = Get-Nivel $k.Nivel; $hay = @($rv.Kms | Where-Object { -not $_.Descartado }).Count
    Set-Texto $ui.txtKmCerteza $(if ($k.Porque -and -not $k.Detalle.StartsWith($k.Porque.TrimEnd('.'))) { "$([McKayCarScan.Certezas]::Texto($k.Certeza)): $($k.Porque)" } else { '' }); $ui.txtKmCerteza.Foreground = New-Pincel $(if ($k.Certeza -eq 'dudoso') { $Pal.WARN } else { $Pal.MUTE })
    Set-Ver $ui.txtKmLinea ([bool]($hay -and $k.DeDonde))
    $ui.icKmFichas.ItemsSource = @(foreach ($x in $rv.Kms) { if (-not $x.Descartado) { [pscustomobject]@{ Texto = "$($x.Nombre): ¿de dónde sale?"; Ficha = $x.Ficha } } })
    # Si no lo informa, ya lo dice la historia del motor
    $j = $rv.JuicioArranques; Set-Ver $ui.cdArranques ($j.Estado -eq 'leido')
    if ($j.Estado -eq 'leido') {
        $ui.txtArrTitulo.Text = $j.Titulo; $ui.txtArrDetalle.Text = $j.Detalle; $ui.txtArrTitulo.Foreground = New-Pincel $Pal.INK
    }
    $ui.txtKmInfTitulo.Text = $k.Titulo; $ui.txtKmInfTitulo.Foreground = New-Pincel $(if ($k.Nivel -eq 'info') { $Pal.INK } else { $n.Tinta }); $ui.txtKmInfTexto.Text = (@($k.Detalle) + @($k.Avisos)) -join ' '
    $ui.ccKmInf.Content = if ($hay) { [McKayCarScan.Dibujos]::BarrasKm($rv) } else { $null }; Set-Ver $ui.ccKmInf ([bool]$hay)
    Set-Ver $ui.btnKmInfAnotar (-not $rv.KmTablero)
    # Computadoras
    $l = [McKayCarScan.Reporte]::Computadoras($rv); $si = @($l | Where-Object { $_.Sabe }).Count; $con = @($l | Where-Object { $_.Sabe -and $_.Nivel -in 'problema', 'atencion' }).Count
    $ui.txtCompuInf.Text = "$(if ($si -eq 1) { 'Se leyó 1' } else { "Se leyeron $si" }) de $($l.Count)$(if ($con -eq 1) { ', y una tiene algo para revisar' } elseif ($con) { ", y $con tienen algo para revisar" } else { ', sin fallas' }). $([McKayCarScan.Reporte]::SobreLasQueNo($rv, $l))".TrimEnd()
    $ui.icCompuInf.ItemsSource = @(foreach ($f in $l) { ConvertTo-RenglonCompu $f $rv })
    if (-not $script:AirbagMal) { $ui.txtAirbag.Visibility = 'Collapsed' }
    Set-Ver $ui.spAirbagInf (Test-FaltaAirbag $rv); Update-Idioma; Update-Minuto
    # Historia del motor
    $ui.icHistoria.ItemsSource = @(foreach ($g in [McKayCarScan.Reporte]::Corta($rv)) { ConvertTo-Grupo $g }); $ui.icHistoriaTodo.ItemsSource = @(foreach ($g in [McKayCarScan.Reporte]::Historia($rv)) { ConvertTo-Grupo $g })
    # El motor en este momento
    # La temperatura, la batería y la mezcla ya se ven arriba, en grande
    $ui.icMotorInf.ItemsSource = @(foreach ($f in [McKayCarScan.Reporte]::Motor($rv)) { if ($f.Tipo -in '05', '42', 'antes', 'mezcla') { continue }; ConvertTo-Renglon $f }); Update-SumarMotor
    # La sonda y el catalizador, al lado del límite que trae el propio auto
    $so = @(foreach ($f in [McKayCarScan.Reporte]::Sonda($rv)) { $x = ConvertTo-Renglon $f; $x | Add-Member NoteProperty Barra ([McKayCarScan.Dibujos]::EnSuLimite($f.Parte, $f.Nivel -ne 'atencion')) -PassThru })
    $ui.icSonda.ItemsSource = $so; $ui.txtSondaPie.Text = [McKayCarScan.Reporte]::DeQuienEsElLimite; Set-Ver $ui.spSonda ([bool]$so.Count)
}
function Update-SumarMotor {
    $rv = $script:Revision; if (-not $rv) { return }; $falta = [McKayCarScan.Reporte]::FaltaMedir($rv); $vivo = [bool]($Ses.Obd -and $Ses.Obd.Conectado -and -not $Ses.Obd.EsRegistro)
    $ui.txtMotorInf.Text = if ($falta -eq 'apagado') { if ($vivo) { 'Se leyó con el motor apagado. Para medir la mezcla, la carga y la temperatura: arrancalo, dejalo regulando sin mover el auto y tocá el botón.' } else { 'Se leyó con el motor apagado: la mezcla y la carga no se midieron.' } } elseif ($falta -eq 'frio') { if ($vivo) { 'El motor estaba frío. La mezcla se mide en caliente: dejalo regulando unos minutos y medí de nuevo.' } else { 'El motor estaba frío: así no se puede juzgar la mezcla.' } } else { 'Medido con el motor en marcha. Es el número que dio: en amarillo, solo si se sale de lo que publicó un fabricante.' }
    $ui.txtMotorTitulo.Text = if ($vivo) { 'El motor en este momento' } else { 'El motor cuando se leyó' }
    $ui.btnSumarMotor.Content = if ($falta -eq 'frio') { 'Medir de nuevo' } else { 'Ya lo arranqué' }
    Set-Ver $ui.spSumar ($vivo -and $falta -ne '')
}
# Con el motor recién arrancado: mide lo que falta y lo suma al mismo informe, sin perder lo que se leyó en contacto
function Start-SumarMotor {
    if (-not $Ses.Obd -or $Ses.Obd.EsRegistro -or -not $script:Revision -or $script:Tarea) { return }
    if (Test-Desenchufado) { Set-Texto $ui.txtSumarMal ([McKayCarScan.Obd]::Desenchufado); return }
    Stop-Vivo; Save-Datos $false; Set-Texto $ui.txtSumarMal ''
    Start-Tarea ($Ses.SumarMotor()) $ui.txtSumarPaso $ui.pbSumar {
        param($t)
        $ui.txtSumarPaso.Text = ''
        if ($t.Error) { Set-Texto $ui.txtSumarMal $t.Error; return }
        Show-Revision $t.Resultado; $ui.txtRevPaso.Text = "Se sumó lo del motor prendido, a las $($t.Resultado.SumoMotor.ToString('HH:mm'))."
    }
    Set-SoloPaso
}
$ui.btnSumarMotor.Add_Click({ Start-SumarMotor })
# Al revés: se revisó con el motor en marcha y ya lo apagó. Se les pregunta a las que faltaban y se suma al mismo informe
function Start-LeerApagado {
    if (-not $Ses.Obd -or $Ses.Obd.EsRegistro -or -not $script:Revision -or $script:Tarea) { return }
    Show-Pagina 'navRevisar'; $ui.pgRevisar.ScrollToHome(); if (Test-Desenchufado) { $ui.txtRevPaso.Text = [McKayCarScan.Obd]::Desenchufado; return }
    Stop-Vivo; Save-Datos $false
    Start-Tarea ($Ses.LeerApagado()) $ui.txtRevPaso $ui.pbRev {
        param($t)
        if ($t.Error) { $ui.txtRevPaso.Text = $t.Error; return }
        Show-Revision $t.Resultado; $ui.txtRevPaso.Text = 'Se sumó lo que se lee con el motor apagado.'
    }
    Set-SoloPaso
}
# --- Otro idioma: solo si la persona lo pide, después de leer qué se va a hacer --------------------------------
function Update-Idioma {
    $i = Get-OtroIdioma $script:Revision; Set-Ver $ui.spIdioma ([bool]$i); if (-not $i) { return }
    $quien = if ($i.Id -eq 'lineak') { 'Los Renault más viejos' } else { "Los $($i.Nombre) de algunos años" }
    $ui.txtIdiomaQue.Text = "Hay computadoras que no contestaron. $quien hablan de otra forma: hay que pedirles que abran una charla. La app les lee las fallas y la cierra; no borra ni cambia nada. Con el motor apagado, el contacto puesto y el auto quieto. Es nuevo y está a probar: puede que el motor anote una falla de comunicación, y si pasa te lo dice."
}
function Start-Idioma {
    if (-not (Get-OtroIdioma $script:Revision) -or $script:Tarea) { return }
    if (Test-Desenchufado) { Set-Texto $ui.txtIdiomaMal ([McKayCarScan.Obd]::Desenchufado); return }
    Stop-Vivo; Save-Datos $false; Set-Texto $ui.txtIdiomaMal ''
    Start-Tarea ($Ses.ProbarIdioma()) $ui.txtIdiomaPaso $ui.pbIdioma {
        param($t)
        $ui.txtIdiomaPaso.Text = ''
        if ($t.Error) { Set-Texto $ui.txtIdiomaMal $t.Error; return }
        Show-Revision $t.Resultado; $n = @($t.Resultado.Modulos | Where-Object { $_.Idioma }).Count
        $ui.txtRevPaso.Text = if ($n) { "Contestó $(if ($n -eq 1) { 'una computadora' } else { "$n computadoras" }) en el idioma nuevo." } else { $t.Resultado.IdiomaNota }
    }
    Set-SoloPaso
}
$ui.btnIdioma.Add_Click({ Start-Idioma }); $ui.btnIdiomaNo.Add_Click({ if ($script:Revision) { $script:Revision.IdiomaProbado = $true }; Update-Idioma; Update-Tira })
# --- Un minuto del motor: quieto y regulando. Se muestra lo que hizo, sin opinar -------------------------------
function Update-Minuto {
    $rv = $script:Revision; if (-not $rv) { return }; $m = $rv.Minuto; $vivo = [bool]($Ses.Obd -and $Ses.Obd.Conectado -and -not $Ses.Obd.EsRegistro -and $rv.EnMarcha); Set-Ver $ui.spMinuto ([bool]($m -or $vivo)); $ui.grMinuto.Children.Clear()
    $ui.txtMinuto.Text = if ($m) { 'Quieto y regulando. Es lo que hizo; no dice si está bien o mal.' } else { 'Con el auto quieto y regulando, graba cómo se mueven las vueltas, la temperatura, la carga y la mezcla. Queda en el informe.' }
    $ui.btnMinuto.Content = if ($m) { 'Grabar de nuevo' } else { 'Grabar un minuto' }; Set-Ver $ui.btnMinuto $vivo; Set-Ver $ui.grMinuto ([bool]$m); if (-not $m) { return }
    foreach ($s in $m.Series) {
        $p = New-Object System.Windows.Controls.StackPanel; $d = New-Object System.Windows.Controls.DockPanel; $d.Margin = '0,0,0,6'
        $v = New-Object System.Windows.Controls.TextBlock; $v.Text = $s.Texto; $v.FontWeight = 'SemiBold'; [System.Windows.Controls.DockPanel]::SetDock($v, 'Right'); [void]$d.Children.Add($v)
        $n = New-Object System.Windows.Controls.TextBlock; $n.Text = $s.Nombre; $n.Foreground = New-Pincel $Pal.INK2; [void]$d.Children.Add($n)
        [void]$p.Children.Add($d); [void]$p.Children.Add((New-Object McKayCarScan.GraficoMinuto $s, $m.Dura)); [void]$ui.grMinuto.Children.Add($p)
    }
}
function Start-Minuto {
    if (-not $Ses.Obd -or $Ses.Obd.EsRegistro -or -not $script:Revision -or $script:Tarea) { return }
    if (Test-Desenchufado) { Set-Texto $ui.txtMinutoMal ([McKayCarScan.Obd]::Desenchufado); return }
    Stop-Vivo; Save-Datos $false; Set-Texto $ui.txtMinutoMal ''
    Start-Tarea ($Ses.GrabarMinuto()) $ui.txtMinutoPaso $ui.pbMinuto {
        param($t)
        $ui.txtMinutoPaso.Text = ''
        if ($t.Error) { Set-Texto $ui.txtMinutoMal $t.Error; return }
        Show-Revision $t.Resultado; $ui.txtRevPaso.Text = 'Quedó grabado un minuto del motor.'
    }
    Set-SoloPaso
}
$ui.btnMinuto.Add_Click({ Start-Minuto })
$ui.btnKmInfAnotar.Add_Click({ $ui.cdDatos.BringIntoView(); [void]$ui.txtKm.Focus() })
# --- El airbag: se lee aparte, con el motor apagado -------------------------------------------------------------
function Set-TextoAirbag([string]$Texto, [string]$N) { $ui.txtAirbag.Text = $Texto; $ui.txtAirbag.Foreground = New-Pincel (Get-Nivel $N).Tinta; $ui.txtAirbag.Visibility = 'Visible' }
$script:AirbagMal = $false
function Start-Airbag([bool]$DeArriba) {
    if (-not $Ses.Obd -or -not $script:Revision -or $script:Tarea) { return }
    if ($DeArriba) { Show-Pagina 'navRevisar'; $ui.pgRevisar.ScrollToHome() }
    Stop-Vivo; $script:AirbagMal = $false; $script:AirbagArriba = $DeArriba
    if (-not $DeArriba) { Set-TextoAirbag 'Leyendo...' 'info' }
    Start-Tarea ($Ses.LeerAirbag()) $(if ($DeArriba) { $ui.txtRevPaso } else { $ui.txtAirbag }) $(if ($DeArriba) { $ui.pbRev } else { $ui.pbAirbag }) {
        param($t)
        if ($t.Error) { if ($script:AirbagArriba) { $ui.txtRevPaso.Text = $t.Error } else { $script:AirbagMal = $true; Set-TextoAirbag $t.Error 'atencion' }; return }
        Show-Revision $Ses.Ultima; if ($script:AirbagArriba) { $ui.txtRevPaso.Text = 'Se sumó el airbag.' }
    }
    Set-SoloPaso
}
$ui.btnAirbag.Add_Click({ Start-Airbag $false })
# --- Escuchar lo que las computadoras se dicen entre ellas, y enseñarle a la app lo que todavía no conoce ------------
$script:OirMal = ''; $script:OirVerCrudo = $false; $script:AprPaso = 0
foreach ($a in [McKayCarScan.AccionAuto]::Lista) { $i = New-Object System.Windows.Controls.ComboBoxItem; $i.Content = $a.Nombre; $i.Tag = $a.Id; [void]$ui.cbAprender.Items.Add($i) }
$ui.cbAprender.SelectedIndex = 0
function Get-MensajesCrudos($e) {
    $l = @(foreach ($c in $e.Capturas) {
        "Línea de $([McKayCarScan.RedAuto]::Por($c.Red).Nombre): $($c.Mensajes.Count) mensajes distintos, $($c.Total) en total"
        foreach ($m in $c.Mensajes.Values) { "{0,-8} {1,2} bytes  x{2,-4} {3}{4}" -f $m.Id, $m.Largo, $m.Veces, [McKayCarScan.MensajeRed]::Texto($m.Ultimo), $(if ($m.Quieto) { '' } elseif ($m.HayMas) { '   (cambia todo el tiempo)' } else { "   ($($m.Valores.Count) valores distintos)" }) }
        '' })
    $l -join "`r`n"
}
function Show-Oir($rv) {
    $e = $Ses.EscuchaDelAuto; $ok = $e -and $e.Estado -eq 'ok'; $ocupado = [bool]$script:Tarea
    $nada = $Ses.SinEscuchaGuardada
    $ui.txtOirSub.Text = if ($nada) { 'Esta lectura se guardó sin escuchar al auto. Para eso hay que tenerlo enchufado.' } elseif ($ok) { "$($e.Titulo)." } elseif ($e -and $e.Estado -ne 'noleida') { "$($e.Titulo). $($e.Porque)" }
        elseif ($Ses.Obd) { 'Las computadoras del auto se pasan datos todo el tiempo: puertas, luces, combustible, temperaturas. La app las escucha unos segundos, sin preguntarles nada. Dejá el contacto puesto y el auto quieto.' }
        else { 'Las computadoras del auto se pasan datos todo el tiempo. Conectá el adaptador y la app las escucha, sin preguntarles nada.' }
    $ui.txtOirMal.Text = $script:OirMal; $ui.txtOirMal.Visibility = if ($script:OirMal) { 'Visible' } else { 'Collapsed' }
    $ui.btnOirConectar.Visibility = if ($Ses.Obd) { 'Collapsed' } else { 'Visible' }
    $ui.btnOir.Visibility = if ($Ses.Obd -and -not $nada -and $ui.btnOirCortar.Visibility -ne 'Visible') { 'Visible' } else { 'Collapsed' }
    $ui.btnOir.Content = if ($ok) { 'Escuchar de nuevo' } else { 'Escuchar' }; $ui.btnOir.Style = $Win.FindResource($(if ($ok) { 'Btn' } else { 'BtnAcc' }))
    $ui.cdOirDatos.Visibility = if ($ok) { 'Visible' } else { 'Collapsed' }
    if ($ok) {
        # Primero lo que avisa, después los km, cómo está el auto, lo que se mueve y, al final, los avisos que están apagados
        $todos = @($e.Datos); $datos = @($todos | Where-Object { $_.Avisa }); foreach ($g in 'km', 'estado', 'vivo', 'aviso') { $datos += @($todos | Where-Object { -not $_.Avisa -and $_.Senal.Grupo -eq $g -and -not ($g -eq 'vivo' -and $_.Valor -eq 0) }) }
        $avisan = @($datos | Where-Object { $_.Avisa }).Count
        $ui.txtOirTitulo.Text = if (-not $datos.Count) { 'Lo que se oyó' } elseif ($avisan) { "Lo que dijo el auto: $(if ($avisan -eq 1) { 'un aviso' } else { "$avisan avisos" }) para mirar" } else { 'Lo que dijo el auto' }
        $ui.txtOirDetalle.Text = if ($datos.Count) { 'Lo que dice «a probar» sale de una base de datos: falta confirmarlo en este modelo. Tocá un dato para ver de dónde sale.' } elseif (-not $e.Familia) { 'Todavía no se sabe de qué marca es el auto. Revisalo, o elegí el modelo, y se traduce lo que se conozca.' } else { 'Para esta marca todavía no se sabe qué quiere decir cada mensaje. Igual sirve: queda guardado, y abajo le podés enseñar.' }
        $ui.icOir.ItemsSource = @(foreach ($d in $datos) { [pscustomobject]@{ Nombre = $d.Nombre; Valor = $d.Texto; Ficha = $d.Senal.Ficha; Tinta = $(if ($d.Avisa) { $Pal.WARN } else { $Pal.INK }); Pie = $(if ($d.Confirmada) { '' } else { "  a$([char]0xA0)probar" }) } })
        $v = $e.Chasis; $mio = if ($rv) { [string]$rv.Vin } else { '' }
        $igual = $v -and $mio.Length -eq 17 -and ($v -eq $mio -or ($v.Substring(0, 10) -eq $mio.Substring(0, 10) -and ($v.EndsWith('0000000') -or $mio.EndsWith('0000000'))))
        $ui.txtOirChasis.Visibility = if ($v -and $mio.Length -eq 17) { 'Visible' } else { 'Collapsed' }
        $ui.txtOirChasis.Text = if ($igual) { 'El número de chasis que se pasan entre ellas es el mismo que da el motor.' } else { 'El número de chasis que se pasan entre ellas no es el que da el motor: puede haber una computadora de otro auto. Preguntá si cambiaron alguna.' }
        $ui.txtOirChasis.Foreground = New-Pincel $(if ($igual) { $Pal.INK2 } else { $Pal.WARN })
        $ui.btnOirCrudo.Content = if ($script:OirVerCrudo) { 'Ocultar los mensajes' } else { 'Ver los mensajes como llegan' }
        $ui.txtOirCrudo.Visibility = if ($script:OirVerCrudo) { 'Visible' } else { 'Collapsed' }; $ui.txtOirCrudo.Text = if ($script:OirVerCrudo) { Get-MensajesCrudos $e } else { '' }
    } else { $ui.icOir.ItemsSource = $null }
    $ui.cdAprender.Visibility = if ($ok -and $Ses.Obd -and -not $Ses.Obd.EsRegistro) { 'Visible' } else { 'Collapsed' }
    $ui.txtOirPie.Visibility = if (($Ses.Obd -or $e) -and -not $nada) { 'Visible' } else { 'Collapsed' }
    Show-Aprender
    if ($ui.navOir.IsChecked) { Update-Garage }
}
$ui.btnOirCrudo.Add_Click({ $script:OirVerCrudo = -not $script:OirVerCrudo; Show-Oir $script:Revision; if ($script:OirVerCrudo) { $ui.txtOirCrudo.BringIntoView() } })
function Start-Oir {
    if (-not $Ses.Obd -or $script:Tarea) { return }
    Stop-Vivo
    $script:OirMal = ''; $script:AprPaso = 0; $script:KmAntes = if ($Ses.Ultima) { $Ses.Ultima.Kms.Count } else { 0 }
    $ui.btnOir.Visibility = 'Collapsed'; $ui.btnOirCortar.Visibility = 'Visible'; $ui.btnOirCortar.IsEnabled = $true; $ui.txtOirPaso.Visibility = 'Visible'; $ui.txtOirMal.Visibility = 'Collapsed'
    Start-Tarea ($Ses.Escuchar()) $ui.txtOirPaso $ui.pbOir {
        param($t)
        $ui.btnOirCortar.Visibility = 'Collapsed'; $ui.txtOirPaso.Visibility = 'Collapsed'
        if ($t.Error) { $script:OirMal = $t.Error }
        # Si de paso se supieron los km, cambia el resultado de la revisión
        if ($Ses.Ultima -and $Ses.Ultima.Kms.Count -ne $script:KmAntes) { Show-Revision $Ses.Ultima } else { Show-Oir $script:Revision }
    }
}
$ui.btnOir.Add_Click({ Start-Oir })
$ui.btnOirCortar.Add_Click({ if ($script:Tarea) { $script:Tarea.T.Cancelada = $true; $ui.btnOirCortar.IsEnabled = $false } })
# Tres escuchas: antes de hacer algo, mientras se hace y después. AprPaso: 0, 1 y 2 = la que sigue; 3 = terminó
function Show-Aprender {
    $a = [McKayCarScan.AccionAuto]::Por([string]$ui.cbAprender.SelectedItem.Tag); $p = $script:AprPaso; $ap = $Ses.Aprende
    $ui.txtAprenderNota.Visibility = if ($a.Id -eq 'otra') { 'Visible' } else { 'Collapsed' }
    $ui.txtAprenderCual.Text = if ($p -lt 3) { "Paso $($p + 1) de 3" } else { '' }; $ui.txtAprenderCual.Visibility = if ($p -lt 3) { 'Visible' } else { 'Collapsed' }
    $ui.txtAprenderHacer.Text = switch ($p) { 0 { $a.Antes } 1 { $a.Hacer } 2 { $a.Soltar } default { '' } }; $ui.txtAprenderHacer.Visibility = if ($p -lt 3) { 'Visible' } else { 'Collapsed' }
    $ui.btnAprender.Content = switch ($p) { 0 { 'Empezar' } 1 { 'Ya lo hice' } 2 { 'Listo' } default { 'Probar otra vez' } }
    $ui.btnAprenderNo.Visibility = if ($p -in 1, 2) { 'Visible' } else { 'Collapsed' }
    $ui.cbAprender.IsHitTestVisible = $p -in 0, 3; $ui.cbAprender.Opacity = if ($p -in 0, 3) { 1 } else { 0.6 }
    $fin = $p -eq 3 -and $ap -and $ap.Completo
    $ui.spAprendio.Visibility = if ($fin) { 'Visible' } else { 'Collapsed' }
    if ($fin) {
        $ui.txtAprendioTitulo.Text = $ap.Titulo; $ui.txtAprendioTitulo.Foreground = New-Pincel $(if ($ap.Acerto) { $Pal.OK } else { $Pal.INK }); $ui.txtAprendioDetalle.Text = $ap.Detalle
        $l = @($ap.Traducidos | Select-Object -First 4) + @($ap.Cambios | Select-Object -First 6 | ForEach-Object { $_.Texto }); if ($ap.Cambios.Count -gt 6) { $l += "y $($ap.Cambios.Count - 6) cambios más" }
        $ui.txtAprendioCambios.Text = $l -join "`n"; $ui.txtAprendioCambios.Visibility = if ($l.Count) { 'Visible' } else { 'Collapsed' }
    }
    $ui.spAprendido.Visibility = if ($Ses.Aprendido.Count) { 'Visible' } else { 'Collapsed' }; $ui.txtAprendido.Text = (@($Ses.Aprendido) | ForEach-Object { "• $_" }) -join "`n"
}
function Start-Aprender {
    if (-not $Ses.Obd -or $script:Tarea) { return }
    Stop-Vivo
    if ($script:AprPaso -eq 3) { $script:AprPaso = 0; Show-Aprender; return }
    $nota = if ($ui.txtAprenderNota.Visibility -eq 'Visible') { $ui.txtAprenderNota.Text.Trim() } else { '' }
    $ui.txtAprenderPaso.Visibility = 'Visible'
    Start-Tarea ($Ses.AprenderPaso([string]$ui.cbAprender.SelectedItem.Tag, $script:AprPaso, $nota)) $ui.txtAprenderPaso $ui.pbAprender {
        param($t)
        if ($t.Error) { $script:AprPaso = 0; $ui.txtAprenderPaso.Text = $t.Error; Show-Aprender; return }
        $ui.txtAprenderPaso.Visibility = 'Collapsed'; $script:AprPaso++; Show-Aprender
        $ui.cdAprender.BringIntoView()
    }
}
$ui.btnAprender.Add_Click({ Start-Aprender })
$ui.btnAprenderNo.Add_Click({ if (-not $script:Tarea) { $script:AprPaso = 0; $ui.txtAprenderPaso.Visibility = 'Collapsed'; Show-Aprender } })
$ui.cbAprender.Add_SelectionChanged({ if ($script:AprPaso -eq 3) { $script:AprPaso = 0 }; $ui.txtAprenderPaso.Visibility = 'Collapsed'; Show-Aprender })
# El auto con sus tarjetas: es siempre el mismo dibujo, así se ve pasar de «falta leer» al resultado
$script:Escenario = New-Object McKayCarScan.Escenario; $script:Escenario.add_Revisar({ $ui.btnRevisar.RaiseEvent((New-Object System.Windows.RoutedEventArgs([System.Windows.Controls.Primitives.ButtonBase]::ClickEvent))) })
function Show-Escenario([string]$Id, $Repaso) { $si = $script:Escenario.Poner($Id, $Repaso); if ($si -and -not [object]::ReferenceEquals($ui.ccAuto.Content, $script:Escenario)) { $ui.ccAuto.Content = $script:Escenario }; $si }
# Que entre entero en la ventana, con lo que tiene arriba
function Set-AltoEscenario {
    $h = $ui.pgRevisar.ViewportHeight; if ($h -lt 50) { return }
    $arriba = switch ($script:OrdenActual) { 'resultado' { $ui.spResultado.ActualHeight } 'leyendo' { $ui.spLeyendoTitulo.ActualHeight + $ui.spRevPaso.ActualHeight + 14 } default { $ui.spRevTitulo.ActualHeight + 18 } }
    $script:Escenario.PonerAlto([Math]::Max(350, [Math]::Min(800, $h - $arriba - 26 - 16 - 14)))
}
# Recién con todo acomodado se sabe cuánto lugar quedó
function Update-AltoEscenario { [void]$Win.Dispatcher.BeginInvoke([System.Windows.Threading.DispatcherPriority]::Loaded, [Action] { Set-AltoEscenario }) }
$script:OrdenActual = ''; Set-Orden 'vacio'
foreach ($x in 'pgRevisar', 'spResultado', 'spLeyendoTitulo', 'spRevTitulo') { $ui[$x].Add_SizeChanged({ param($s, $e) if ($e.HeightChanged) { Set-AltoEscenario; Update-AltoEscenario } }) }
# Resumen visual: tablero, mezcla y las piezas que fallan
function Get-Carroceria($rv) { [McKayCarScan.Resumen]::Carroceria($rv, $rv.Adaptador) }
# Imagen del auto: la del modelo reconocido o, si no está, el símbolo de la app. Nunca la de otro auto
function Get-Forma($rv) { [McKayCarScan.Imagenes]::De($rv.Auto, (Get-Carroceria $rv)) }
# Dice con todas las letras si la imagen es de ese modelo, de otra versión, si no está, o la que eligió la persona
function Get-CualEs([string]$Id, [string]$Marca, [string]$Modelo, [int]$Anio, [string]$Carr) {
    $im = [McKayCarScan.Imagenes]::Buscar($Id)
    if (-not $im) { return $null }
    $nota = if ($im.EsNota -and $im.Modelo -notlike "*$($im.EsNota)*") { " ($($im.EsNota))" } else { '' }
    $es = if ($im.EsMarca) { "$($im.EsMarca) $($im.EsModelo)" } else { $im.Modelo }
    switch ([McKayCarScan.Imagenes]::Parecido($Id, $Marca, $Modelo, $Anio, $Carr)) {
        'exacto' { [pscustomobject]@{ Nivel = 'ok'; Icono = [string][char]0xE73E; Texto = "Es este modelo: $($im.Modelo)$nota" } }
        'version' { [pscustomobject]@{ Nivel = 'atencion'; Icono = [string][char]0xE946; Texto = "Es el mismo modelo, pero otra versión: $($im.Modelo)$nota" } }
        'parecido' { [pscustomobject]@{ Nivel = 'atencion'; Icono = [string][char]0xE946; Texto = "La elegiste vos: la imagen es de un $es, no de este modelo" } }
        'simbolo' { [pscustomobject]@{ Nivel = 'info'; Icono = [string][char]0xE946; Texto = 'Todavía no tengo la imagen de este modelo' } }
        default { [pscustomobject]@{ Nivel = 'info'; Icono = [string][char]0xE946; Texto = 'Todavía no sé qué modelo es: elegilo y te muestro su imagen' } }
    }
}
function Show-Forma($rv) {
    $id = Get-Forma $rv
    if (-not (Show-Escenario $id $script:Repaso)) { $ui.ccAuto.Content = [McKayCarScan.Dibujos]::Auto($id, [McKayCarScan.Resumen]::Zonas($rv)) }      # sin la imagen: queda el plano
    $im = [McKayCarScan.Imagenes]::Buscar($id)
    $anio = 0; if (-not [int]::TryParse([string]$rv.Auto.Anio, [ref]$anio)) { $anio = $rv.Auto.AnioImagen }
    $q = Get-CualEs $id $rv.Auto.Marca $rv.Auto.Modelo $anio $rv.Auto.Carroceria
    $ui.bxCualEs.Visibility = if ($q -and $q.Nivel -ne 'ok') { 'Visible' } else { 'Collapsed' }      # si es ese modelo, no hace falta decirlo otra vez
    if ($q) { $n = Get-Nivel $q.Nivel; $ui.txtCualEsIco.Foreground = New-Pincel $n.Tinta; $ui.txtCualEsIco.Text = $q.Icono; $ui.txtCualEs.Text = $q.Texto }
    $ui.txtImagenDe.Text = if ([McKayCarScan.Imagenes]::EsSimbolo($id)) { 'Los colores salen de lo que informó el auto; lo que no se pudo leer va en gris.' } else { $(if ($im) { 'Es una ilustración, no una foto. ' } else { 'Dibujo genérico. ' }) + 'Los colores salen de lo que informó el auto; lo que no se pudo leer va en gris. La línea marca la zona, no el punto exacto.' }
}
# Modelo reconocido: qué auto es, qué motor tiene y cómo se supo
function Show-Modelo($rv) {
    $a = $rv.Auto
    $ui.txtModelo.Text = $a.Titulo
    $partes = @()
    if ($a.Reconocido) {
        $partes += $(if ($a.Como -eq 'por el VIN') { 'Reconocido por el número de chasis' } elseif ($a.Como -like 'por el VIN*') { 'Reconocido por el número de chasis, pero no es seguro: si no es este, cambialo' } elseif ($a.Como -like 'por el programa, como*') { 'El auto no da su chasis. Su computadora tiene el mismo programa que el que elegiste la otra vez: si no es este, cambialo' } elseif ($a.Como -like 'por el programa*') { 'El auto no da su chasis. Se reconoció por el programa de la computadora del motor: si no es este, cambialo' } elseif ($a.Como -like 'por sus computadoras*') { 'El auto no da su chasis. Se reconoció por los números de pieza de sus computadoras: si no es este, cambialo' } else { 'Modelo elegido por vos' })
        if ($a.Cilindros -gt 0 -and -not $a.Motor -and $a.MotoresPosibles.Count -le 1) { $partes += "$($a.Cilindros) cilindros ($($a.ComoCilindros))" }
        if ($rv.VinDe -and -not $rv.VinOtro) { $partes += "el chasis salió de $($rv.VinDe)" }
        if ($a.MotorElegido) { $partes += "el motor lo dice el auto ($($a.MotorComo)): habías elegido $($a.MotorElegido -replace ' (nafta|diésel) · .*$')" }
        $ui.btnElegirModelo.Content = 'Cambiar el modelo'
        $ui.btnElegirModelo.Style = $Win.FindResource('Btn')
    } else {
        $partes += $(if ($rv.Vin) { "No conozco este número de chasis todavía: elegí el modelo una vez y lo recuerdo" } else { "El auto no informa su número de chasis: elegí el modelo una vez y lo recuerdo (por la patente)" })
        if ($a.Cilindros -gt 0) { $partes += "$($a.Cilindros) cilindros ($($a.ComoCilindros))" }
        $ui.btnElegirModelo.Content = 'Elegir el modelo'
        $ui.btnElegirModelo.Style = $Win.FindResource('BtnAcc')
    }
    $ui.txtModeloComo.Text = $partes -join ' · '
    $ui.txtModeloMotor.Text = if (-not $a.Reconocido) { '' } elseif ($a.Motor) { "Motor $($a.Motor)" } elseif ($a.MotoresPosibles.Count -gt 1) { "Motor: puede ser $(Join-Motores @($a.MotoresPosibles))" } else { '' }
    $ui.txtModeloMotor.Visibility = if ($ui.txtModeloMotor.Text) { 'Visible' } else { 'Collapsed' }
    # Se sabe qué auto es pero no qué motor tiene: el botón lo pide
    if ($a.Reconocido -and -not $a.Motor -and $a.MotoresPosibles.Count -gt 1) { $ui.btnElegirModelo.Content = 'Elegir el motor' }
    $parece = $a.Reconocido -and $a.Como -like '*probable*'
    $ui.txtParece.Text = "Parece un $($a.MarcaCorta) $($a.Modelo), ¿es este?"
    $ui.bxParece.Visibility = if ($parece -and $ui.bxElegir.Visibility -ne 'Visible') { 'Visible' } else { 'Collapsed' }
}
# «1.8 (2ZR-FE) o 2.0 (3ZR-FE), nafta · 4 cilindros en línea»: lo que tienen en común se dice una sola vez
function Join-Motores([string[]]$Lista, [string]$O = ' o ', [string]$Antes = ', ') {
    $l = @($Lista | ForEach-Object { if ($_ -match '^(.+?) ((?:nafta|diésel) · .+)$') { , @($Matches[1], $Matches[2]) } })
    if ($l.Count -ne $Lista.Count -or @($l | ForEach-Object { $_[1] } | Select-Object -Unique).Count -ne 1) { return $Lista -join $O }
    "$(@($l | ForEach-Object { $_[0] } | Select-Object -Unique) -join $O)$Antes$($l[0][1])"
}
function Update-ListaModelos {
    $ui.cbModelo.Items.Clear(); $ui.cbMotorModelo.Items.Clear()
    if (-not $ui.cbMarca.SelectedItem) { return }
    foreach ($m in [McKayCarScan.Modelos]::ModelosDe([string]$ui.cbMarca.SelectedItem)) { [void]$ui.cbModelo.Items.Add($m) }
    Update-VistaPrevia      # no se propone ninguno: que lo elija la persona
}
# El año sale del chasis: el que dio el auto o el que se está escribiendo
function Get-AnioElegir {
    $v = if ($ui.spChasisEscrito.Visibility -eq 'Visible') { [McKayCarScan.Sesion]::LimpiarChasis($ui.txtChasis.Text) } else { '' }
    $t = if ($v.Length -eq 17) { [McKayCarScan.Vin]::Anio($v) } elseif ($script:Revision) { $script:Revision.AnioModelo } else { '' }
    $a = 0; [void][int]::TryParse($t, [ref]$a); $a
}
function Update-ListaMotores {
    $ui.cbMotorModelo.Items.Clear()
    if (-not $ui.cbModelo.SelectedItem) { return }
    $todos = @([McKayCarScan.Modelos]::MotoresDe([string]$ui.cbMarca.SelectedItem, [string]$ui.cbModelo.SelectedItem))
    $anio = Get-AnioElegir
    $delAnio = @($todos | Where-Object { [McKayCarScan.Modelos]::AnioEn($_.Anios, $anio) })
    if ($delAnio.Count) { $todos = $delAnio }
    # El motor lo elige la persona: si hay más de uno, arranca en «No sé» y nunca en el primero de la lista
    $nose = New-Object System.Windows.Controls.ComboBoxItem; $nose.Content = 'No sé cuál motor tiene'; $nose.Tag = $null; if ($todos.Count -ne 1) { [void]$ui.cbMotorModelo.Items.Add($nose) }
    foreach ($m in $todos) {
        $it = New-Object System.Windows.Controls.ComboBoxItem; $it.Content = "$($m.Texto) ($($m.Anios))"; $it.Tag = $m; [void]$ui.cbMotorModelo.Items.Add($it)
    }
    if ($todos.Count -eq 1) { [void]$ui.cbMotorModelo.Items.Add($nose) }
    $ui.cbMotorModelo.SelectedIndex = 0
}
# Vista previa de la imagen que le toca a lo elegido (o la forma elegida a mano)
function Update-VistaPrevia {
    $f = $ui.cbForma.SelectedItem
    $id = if ($f -and $f.Tag) { [string]$f.Tag } elseif ($ui.cbModelo.SelectedItem) {
        $m = if ($ui.cbMotorModelo.SelectedItem) { $ui.cbMotorModelo.SelectedItem.Tag } else { $null }
        if (-not $m) { $m = @([McKayCarScan.Modelos]::MotoresDe([string]$ui.cbMarca.SelectedItem, [string]$ui.cbModelo.SelectedItem)) | Select-Object -First 1 }
        $anio = Get-AnioElegir
        $x = [McKayCarScan.Imagenes]::DelModelo([string]$ui.cbMarca.SelectedItem, [string]$ui.cbModelo.SelectedItem, $anio, $(if ($m) { $m.Carroceria } else { '' }))
        if ($x) { $x } elseif ($m) { [McKayCarScan.Imagenes]::SinModelo } else { '' }
    } else { '' }
    $ui.imgElegir.Source = if ($id) { [McKayCarScan.Imagenes]::Foto($id) } else { $null }
    $q = if ($id -and $ui.cbModelo.SelectedItem) { Get-CualEs $id ([string]$ui.cbMarca.SelectedItem) ([string]$ui.cbModelo.SelectedItem) (Get-AnioElegir) $(if ($ui.cbMotorModelo.SelectedItem -and $ui.cbMotorModelo.SelectedItem.Tag) { $ui.cbMotorModelo.SelectedItem.Tag.Carroceria } else { '' }) } else { $null }
    $ui.txtElegirEs.Text = if ($q) { $q.Texto } elseif ($ui.cbModelo.SelectedItem) { '' } else { 'Elegí el modelo y te muestro la imagen.' }
    $ui.txtElegirEs.Foreground = New-Pincel $(if ($q) { (Get-Nivel $q.Nivel).Tinta } else { $Pal.MUTE })
    $ui.btnGuardarModelo.IsEnabled = [bool]$ui.cbModelo.SelectedItem
}
$it = New-Object System.Windows.Controls.ComboBoxItem; $it.Content = 'La del modelo elegido'; $it.Tag = ''; [void]$ui.cbForma.Items.Add($it)
foreach ($x in @([McKayCarScan.Imagenes]::Todas | Where-Object { -not $_.Aparte })) { $it = New-Object System.Windows.Controls.ComboBoxItem; $it.Content = $x.Etiqueta; $it.Tag = $x.Id; [void]$ui.cbForma.Items.Add($it) }
$ui.cbForma.SelectedIndex = 0
$ui.cbMarca.Add_SelectionChanged({ Update-ListaModelos })
$ui.cbModelo.Add_SelectionChanged({ $ui.cbForma.SelectedIndex = 0; Update-ListaMotores; Update-VistaPrevia })
$ui.cbMotorModelo.Add_SelectionChanged({ Update-VistaPrevia })
$ui.cbForma.Add_SelectionChanged({ Update-VistaPrevia })
function Show-Elegir {
    if ($ui.cbMarca.Items.Count -eq 0) { foreach ($m in [McKayCarScan.Modelos]::Marcas()) { [void]$ui.cbMarca.Items.Add($m) } }
    $rv = $script:Revision
    if ($rv -and $rv.Auto.Marca) { foreach ($m in $ui.cbMarca.Items) { if ($rv.Auto.Marca -like "*$m*" -or $m -like "*$($rv.Auto.Marca.Split(' ')[0])*") { $ui.cbMarca.SelectedItem = $m; break } } }
    if (-not $ui.cbMarca.SelectedItem -and $ui.cbMarca.Items.Count) { $ui.cbMarca.SelectedIndex = 0 }
    if ($rv -and $rv.Auto.Modelo) { $ui.cbModelo.SelectedItem = $rv.Auto.Modelo }
    $ui.cbForma.SelectedIndex = 0
    if ($rv -and $rv.Auto.Forma) { foreach ($i in $ui.cbForma.Items) { if ($i.Tag -eq $rv.Auto.Forma) { $ui.cbForma.SelectedItem = $i } } }
    Update-VistaPrevia
    # Si el auto no dio su chasis, se puede escribir el de la cédula
    $ui.spChasisEscrito.Visibility = if ($rv -and -not $rv.DeBiblioteca -and ($rv.Vin.Length -ne 17 -or $rv.VinEscrito -or $rv.VinDudoso)) { 'Visible' } else { 'Collapsed' }
    $ui.txtChasis.Text = if ($rv -and $rv.VinEscrito) { $rv.Vin } else { '' }
    $ui.txtElegirAyuda.Text = $AyudaElegir; $ui.bxParece.Visibility = 'Collapsed'
    $ui.bxElegir.Visibility = 'Visible'
}
$ui.btnElegirModelo.Add_Click({ Show-Elegir })
$AyudaElegir = $ui.txtElegirAyuda.Text
# Al completar las 17 letras y números se busca la marca, el modelo y el año
$ui.txtChasis.Add_TextChanged({
    $v = [McKayCarScan.Sesion]::LimpiarChasis($ui.txtChasis.Text)
    $ui.txtChasisEs.Visibility = if ($v) { 'Visible' } else { 'Collapsed' }; $ui.txtChasisEs.Foreground = New-Pincel $Pal.MUTE
    if ($v.Length -ne 17) { $ui.txtChasisEs.Text = "Van $($v.Length) de 17."; return }
    $a = [McKayCarScan.Modelos]::Reconocer($v, '', [McKayCarScan.Vin]::Fabricante($v), [McKayCarScan.Vin]::Anio($v), '', 0)
    if ($a.Reconocido) {
        foreach ($m in $ui.cbMarca.Items) { if ($a.Marca -like "*$m*") { $ui.cbMarca.SelectedItem = $m; break } }
        $ui.cbModelo.SelectedItem = $null; $ui.cbModelo.SelectedItem = $a.Modelo
        if ($a.Motor) { foreach ($i in $ui.cbMotorModelo.Items) { if ($i.Tag -and $i.Tag.Texto -eq $a.Motor) { $ui.cbMotorModelo.SelectedItem = $i; break } } }
        $ui.txtChasisEs.Text = "Es un $($a.Titulo). Fijate si está bien y tocá Guardar."; $ui.txtChasisEs.Foreground = New-Pincel $Pal.OK
    } elseif ([McKayCarScan.Vin]::Fabricante($v)) { $ui.txtChasisEs.Text = "Es de $([McKayCarScan.Vin]::Fabricante($v)). El modelo elegilo vos." }
    else { $ui.txtChasisEs.Text = 'No se reconoce: fijate si está bien escrito. Igual podés elegir el modelo.'; $ui.txtChasisEs.Foreground = New-Pincel $Pal.WARN }
})
$ui.btnCancelarModelo.Add_Click({ $ui.bxElegir.Visibility = 'Collapsed'; if ($script:Revision) { Show-Modelo $script:Revision } })
# «Parece un 208, ¿es este?». Con «Sí» queda confirmado; si puede tener más de un motor, se pregunta cuál
$ui.btnPareceSi.Add_Click({
    $rv = $script:Revision; if (-not $rv -or $script:Tarea) { return }
    $a = $rv.Auto; $m = @([McKayCarScan.Modelos]::MotoresDe($a.Marca, $a.Modelo) | Where-Object { $_.Texto -eq $a.Motor })[0]
    Save-Modelo $a.Marca $a.Modelo $m '' $a.Carroceria
    if (-not $script:Revision.Auto.Motor -and $script:Revision.Auto.MotoresPosibles.Count -gt 1) {
        $ui.btnElegirModelo.RaiseEvent((New-Object System.Windows.RoutedEventArgs([System.Windows.Controls.Primitives.ButtonBase]::ClickEvent)))
        $ui.txtElegirAyuda.Text = 'Quedó guardado. Ahora elegí el motor, si lo sabés. Si no, dejalo así.'
    }
})
$ui.btnPareceNo.Add_Click({ $ui.btnElegirModelo.RaiseEvent((New-Object System.Windows.RoutedEventArgs([System.Windows.Controls.Primitives.ButtonBase]::ClickEvent))) })
function Save-Modelo([string]$Marca, [string]$Modelo, $Motor, [string]$Forma = '', [string]$Carr = '') {
    $rv = $script:Revision
    if (-not $rv -or $script:Tarea) { return }
    $motorTxt = if ($Motor) { $Motor.Texto } else { '' }
    $carr = if ($Motor) { $Motor.Carroceria } elseif ($Carr) { $Carr } else { $m0 = @([McKayCarScan.Modelos]::MotoresDe($Marca, $Modelo)); if ($m0.Count) { $m0[0].Carroceria } else { [McKayCarScan.Modelos]::CarroceriaDe($Marca, $Modelo) } }
    if (-not $carr) { $carr = 'sedan' }
    Save-Datos $false      # si la patente está escrita y sin agregar, el modelo se recuerda con ella
    if ($ui.spChasisEscrito.Visibility -eq 'Visible' -and $ui.txtChasis.Text -and $Ses.PonerChasis($ui.txtChasis.Text) -and $script:HuboRevision) { $script:VinDeLosDatos = [string]$rv.Vin }
    [McKayCarScan.Modelos]::Elegir($rv.Vin, $rv.Patente, $Marca, $Modelo, $motorTxt, $carr, $Forma, $(if (-not $rv.EsRegistro -and $rv.Calibraciones.Count) { [string]$rv.Calibraciones[0] } else { '' }))
    $ui.bxElegir.Visibility = 'Collapsed'
    $mal = $Ses.Completar($rv.Patente, $rv.KmTablero, $rv.Notas)      # el informe también queda con el modelo
    Show-Revision $rv
    if ($mal) { $ui.txtRevPaso.Text = "Se ve en pantalla, pero no se pudo guardar el informe: $mal" }
    Start-PreguntarAhora
}
# El auto no había dado su chasis. Ahora que se sabe qué es, se les pregunta también a sus computadoras
function Start-PreguntarAhora {
    if ($script:Tarea -or -not $Ses.FaltaPreguntar) { return }
    Stop-Vivo
    Start-Tarea ($Ses.PreguntarAhora()) $ui.txtRevPaso $ui.pbRev {
        param($t)
        if ($t.Error) { $ui.txtRevPaso.Text = "No se les pudo preguntar a las otras computadoras: $($t.Error)"; return }
        Show-Revision $Ses.Ultima
        $ui.txtRevPaso.Text = 'Listo: ahora que se sabe qué auto es, se les preguntó también a sus computadoras.'
    }
}
$ui.btnGuardarModelo.Add_Click({
    if (-not $ui.cbMarca.SelectedItem -or -not $ui.cbModelo.SelectedItem) { return }
    Save-Modelo ([string]$ui.cbMarca.SelectedItem) ([string]$ui.cbModelo.SelectedItem) $ui.cbMotorModelo.SelectedItem.Tag ([string]$ui.cbForma.SelectedItem.Tag)
})
function ConvertTo-Png64($Elemento, [double]$Escala = 1, [int]$Borde = 0) {
    try {
        $Elemento.UpdateLayout()
        $w = [int][Math]::Ceiling($Elemento.ActualWidth); $h = [int][Math]::Ceiling($Elemento.ActualHeight)
        if ($w -lt 10 -or $h -lt 10) { return $null }
        # Se dibuja a través de un VisualBrush para que no salga corrido (el elemento no está en la esquina de la ventana)
        $dv = New-Object System.Windows.Media.DrawingVisual
        $dc = $dv.RenderOpen()
        $dc.DrawRectangle((New-Pincel $Pal.SUR), $null, (New-Object System.Windows.Rect(0, 0, ($w + 2 * $Borde), ($h + 2 * $Borde))))
        $dc.DrawRectangle((New-Object System.Windows.Media.VisualBrush($Elemento)), $null, (New-Object System.Windows.Rect($Borde, $Borde, $w, $h)))
        $dc.Close(); $w += 2 * $Borde; $h += 2 * $Borde
        $rtb = New-Object System.Windows.Media.Imaging.RenderTargetBitmap([int]($w * $Escala), [int]($h * $Escala), (96 * $Escala), (96 * $Escala), [System.Windows.Media.PixelFormats]::Pbgra32)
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
        if ($f.Count) { $barras = [McKayCarScan.Dibujos]::BarrasCilindros([Math]::Max($cil, $rv.Auto.Cilindros), $f, [McKayCarScan.Resumen]::NivelPorCilindro($rv)) }
    }
    $donde = if ($p.Nivel -ne 'ok') { $p.Donde } else { '' }
    [pscustomobject]@{ Titulo = $p.Titulo; Estado = $(switch ($p.Nivel) { 'problema' { if ($p.Id -eq 'tablero') { 'No coinciden' } else { 'Con falla' } } 'atencion' { 'Para revisar' } default { 'Bien' } }); Fondo = $n.Fondo; Tinta = $n.Tinta
        Dibujo = $dib; VerDibujo = $(if ($dib) { 'Visible' } else { 'Collapsed' }); Sin = $p.SinImagen; VerSin = $(if ($dib) { 'Collapsed' } else { 'Visible' }); Ancho = $(if ($dib) { '1.15*' } else { '0.7*' })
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
    if ($script:PiezasBienAbierto) { $ui.icPiezasBien.ItemsSource = @(foreach ($p in $script:PiezasBuenas) { ConvertTo-Pieza $p $script:PiezasDe 1 }) }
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
    $ui.icPiezas.ItemsSource = @(foreach ($p in $mal) { ConvertTo-Pieza $p $rv 1 })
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
    $ui.txtLlamado.Text = [McKayCarScan.Avisos]::Llamado($rv); Set-Ver $ui.btnLlamado ([bool]$ui.txtLlamado.Text)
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
    Show-Forma $rv
    $ui.ccTablero.Content = [McKayCarScan.Dibujos]::Tablero([McKayCarScan.Resumen]::Luces($rv))
    $ui.ccMezcla.Content = [McKayCarScan.Dibujos]::Mezcla($rv.MezclaB1, $rv.MezclaPorque)
    Show-Piezas $rv
}


# La imagen del informe es el mismo dibujo, sin el panel. Se arma aparte, siempre del mismo tamaño, sin depender de la ventana
function Get-ImagenInforme($rv) {
    $id = Get-Forma $rv; $alto = [McKayCarScan.Informe]::AltoAuto($rv); $borde = if ($alto -lt 300) { 10 } else { 18 }
    $v = New-Object McKayCarScan.Escenario; $v.SinPanel = $true; $v.Quieto = $true; $v.Letra = 1.12; $v.AltoMaximo = $alto - 2 * $borde
    if (-not $v.Poner($id, $script:Repaso)) { $v = [McKayCarScan.Dibujos]::Auto($id, [McKayCarScan.Resumen]::Zonas($rv), 1.35); $v.Height = $alto - 2 * $borde }
    $v.Width = 1000 - 2 * $borde; $v.Measure((New-Object System.Windows.Size($v.Width, [double]::PositiveInfinity))); $v.Arrange((New-Object System.Windows.Rect(0, 0, $v.Width, $v.DesiredSize.Height)))
    ConvertTo-Png64 $v 1.7 $borde
}
# Muestra una revisión en todas las pantallas y le pone la imagen al informe
function Show-Revision($rv) {
    $nuevo = -not [object]::ReferenceEquals($rv, $script:RevisionVista); $script:RevisionVista = $rv
    $script:Revision = $rv; $script:PiezasDelAuto = @{ De = $null; Lista = @() }
    if (-not $script:Tarea) { Set-Orden 'resultado' }
    Show-Resultado $rv
    Show-Visual $rv
    Set-Codigos $rv.Codigos
    Show-Informe $rv
    if ($ui.navOir.IsChecked) { Show-Oir $rv }; if ($ui.navPuente.IsChecked) { Show-Puente }
    Update-Ficha $rv
    Update-EstadoAuto
    Update-BotonesRevision
    Update-Logo
    if ($nuevo) { Reset-Alturas }
    Update-AltoEscenario
    # Va al final: si el archivo está trabado, las pantallas ya quedaron bien
    $png = Get-ImagenInforme $rv
    if ($png) { [McKayCarScan.Historial]::AgregarImagen($Ses.UltimoInforme, $png) }
}
# Con otro auto, cada pantalla arranca desde arriba
function Reset-Alturas { foreach ($x in 'pgInicio', 'pgRevisar', 'pgOir', 'pgPuente', 'svVivo', 'svDetalle') { $ui[$x].ScrollToHome() } }
# Los datos que escribe la persona: se pueden poner antes o después de leer el auto.
# De cada casillero se sabe si lo escrito es nuevo o ya se usó en una revisión: lo ya usado es de ESE auto y no pasa a otro.
foreach ($x in 'No sé', 'Nafta', 'Nafta y GNC', 'Diésel') { [void]$ui.cbUsa.Items.Add($x) }; $ui.cbUsa.SelectedIndex = 0
$Casilleros = 'txtPatente', 'txtKm', 'txtNotas', 'cbUsa'
$script:Editado = @{ txtPatente = $false; txtKm = $false; txtNotas = $false; cbUsa = $false }
$script:HuboRevision = $false; $script:VinDeLosDatos = ''; $script:ConexionDeLosDatos = $null
$script:LlenandoYo = $false
function Set-Casillero([string]$Nombre, [string]$Texto) { $script:LlenandoYo = $true; try { if ($Nombre -eq 'cbUsa') { $ui.cbUsa.SelectedItem = $(if ($Texto) { $Texto } else { 'No sé' }) } else { $ui[$Nombre].Text = $Texto } } finally { $script:LlenandoYo = $false } }
function Get-Casillero([string]$n) { if ($n -ne 'cbUsa') { $ui[$n].Text.Trim() } elseif ($ui.cbUsa.SelectedIndex -le 0) { '' } else { [string]$ui.cbUsa.SelectedItem } }
function Get-Datos { [pscustomobject]@{ Patente = Get-Casillero 'txtPatente'; Km = Get-Casillero 'txtKm'; Notas = Get-Casillero 'txtNotas'; Usa = Get-Casillero 'cbUsa' } }
# Solo lo que se escribió después de la última revisión
function Get-DatosNuevos {
    $v = @{}; foreach ($c in $Casilleros) { $v[$c] = if (-not $script:HuboRevision -or $script:Editado[$c]) { Get-Casillero $c } else { '' } }
    [pscustomobject]@{ Patente = $v.txtPatente; Km = $v.txtKm; Notas = $v.txtNotas; Usa = $v.cbUsa }
}
function Set-DatosUsados($rv) {
    foreach ($c in $Casilleros) { $script:Editado[$c] = $false }
    $script:HuboRevision = $true; $script:VinDeLosDatos = [string]$rv.Vin; $script:ConexionDeLosDatos = $Ses.Obd
}
function Test-DatosNuevos { $d = Get-Datos; $rv = $script:Revision; [bool]($rv -and ($rv.Patente -ne $d.Patente -or $rv.KmTablero -ne $d.Km -or $rv.Notas -ne $d.Notas -or $rv.Usa -ne $d.Usa)) }
function Update-BotonesRevision {
    $conectado = [bool]($Ses.Obd -and $Ses.Obd.Conectado)
    $ui.btnGuardarDatos.Visibility = if ((Test-DatosNuevos) -and -not $script:Tarea) { 'Visible' } else { 'Collapsed' }
    # Sin conexión puede que ya estés anotando el próximo auto: el botón dice a cuál se lo agrega
    $ui.btnGuardarDatos.Content = if ($conectado -or -not $script:Revision) { 'Agregar al informe' } else { "Agregar al informe del $(if ($script:Revision.Auto.Reconocido) { $script:Revision.Auto.Titulo } elseif ($script:Revision.Marca) { "$($script:Revision.Marca) $($script:Revision.AnioModelo)".Trim() } else { 'último auto' })" }
    $ui.txtRevisarBtn.Text = if ($script:Revision) { 'Revisar de nuevo' } else { 'Empezar la revisión' }
    $ui.txtRevSub.Visibility = if ($script:Revision) { 'Collapsed' } else { 'Visible' }
    foreach ($x in 'btnVerInforme', 'btnPdf') { $ui[$x].Visibility = if ($script:Revision -and $script:Revision.EsCopia) { 'Collapsed' } else { 'Visible' } }      # la copia no lleva informe: el de ese día está en el Historial
    $ui.txtIrRevisar.Text = if ($script:Revision) { 'Ver el resultado' } else { 'Revisar este auto' }; Set-Ver $ui.btnCopiarEste ($conectado -and -not $Ses.Obd.EsRegistro); Update-SumarMotor
}
# $APedido: tocaron el botón. Lo automático (Enter, Ver informe, PDF) solo vale con el auto conectado
function Save-Datos([bool]$APedido) {
    if ($script:Tarea -or -not (Test-DatosNuevos)) { return }
    if (-not $APedido -and -not ($Ses.Obd -and $Ses.Obd.Conectado)) { return }
    $d = Get-Datos
    $mal = $Ses.Completar($d.Patente, $d.Km, $d.Notas, $d.Usa)
    foreach ($c in $Casilleros) { $script:Editado[$c] = $false }
    Show-Revision $Ses.Ultima
    $ui.txtRevPaso.Text = if ($mal) { "Se ve en pantalla, pero no se pudo guardar el informe: $mal" } else { 'Listo, se agregó al informe.' }
}
# Borra lo que se ve del auto anterior en todas las pantallas
$BotonTecnico = 'Ver el detalle'
function Clear-Auto {
    $script:Revision = $null; $script:LecturaActual = $null
    $ui.spResultado.Visibility = 'Collapsed'; Set-Texto $ui.txtSumarMal ''; $ui.txtSumarPaso.Text = ''; foreach ($l in 'icFallas', 'icFallasLuz', 'icCompuInf', 'icHistoria', 'icHistoriaTodo', 'icMotorInf', 'icSonda') { $ui[$l].ItemsSource = $null }; $ui.ccKmInf.Content = $null; $ui.ccLineaKm.Content = $null; $ui.bxElegir.Visibility = 'Collapsed'; Reset-Bateria
    Set-Codigos @()
    $ui.txtSinCodigos.Text = 'Todavía no se leyeron las fallas de este auto.'; Update-ErrVacio
    foreach ($l in 'icPiezas', 'icPiezasBien', 'icFicha', 'icTecnico', 'icSensores', 'icModo06', 'icMonitores') { $ui[$l].ItemsSource = $null }
    $ui.txtModo06.Text = 'Se completa al revisar el auto.'; Set-Detalle $false
    $script:AirbagMal = $false; $ui.txtAirbag.Visibility = 'Collapsed'
    if (-not $script:Tarea) { Set-Orden 'vacio' }
    $script:AprPaso = 0; $script:OirMal = ''; if ($ui.navOir.IsChecked) { Show-Oir $null }; $script:PuMal = ''; if ($ui.navPuente.IsChecked) { Show-Puente }
    Update-BotonesRevision; Update-Garage
}
$ui.cbUsa.Add_SelectionChanged({ if (-not $script:LlenandoYo) { $script:Editado.cbUsa = $true }; Update-BotonesRevision })
foreach ($c in 'txtPatente', 'txtKm', 'txtNotas') {
    $ui[$c].Add_TextChanged({ param($s) if (-not $script:LlenandoYo) { $script:Editado[$s.Name] = $true }; Update-BotonesRevision })
    $ui[$c].Add_KeyDown({ param($s, $e) if ($e.Key -eq 'Return') { Save-Datos $false } })
}
$ui.btnGuardarDatos.Add_Click({ Save-Datos $true })

# Lo que ya se usó en otra revisión no se le pone a este auto hasta saber que es el mismo (por el chasis)
function Start-Revision {
    $ui.bxRevError.Visibility = 'Collapsed'
    if (-not $Ses.Obd) { $ui.txtRevError.Text = 'Primero tocá «Revisar el auto», en Inicio.'; $ui.bxRevError.Visibility = 'Visible'; return }
    if (Test-Desenchufado) { $ui.txtRevError.Text = [McKayCarScan.Obd]::Desenchufado; $ui.bxRevError.Visibility = 'Visible'; return }
    Stop-Vivo
    $d = Get-DatosNuevos
    Clear-Auto     # lo que se ve es siempre de esta lectura, no de la anterior
    $script:LecturaAbierta = $true; Show-Lectura $null
    if ($ui.navInicio.IsChecked) { Show-Pagina 'navRevisar' }      # se lee en la misma pantalla donde después queda el resultado
    $anterior = $Ses.Obd.Calidad
    Start-Tarea ($Ses.Revisar($d.Patente, $d.Km, $d.Notas)) $ui.txtRevPaso $ui.pbRev {
        param($t)
        if ($t.Cancelada) { Clear-Auto; Show-Lectura $null; $ui.txtRevPaso.Text = ''; Show-Cortado; return }
        $al = $script:AlInforme -and $ui.navInicio.IsChecked; $script:AlInforme = $false; $puente = $script:LuegoPuente; $script:LuegoPuente = $null; $copiar = $script:LuegoCopiar -and ((Get-Date) - $script:LuegoCopiar).TotalMinutes -lt 15; $script:LuegoCopiar = $null
        if ($t.Error -and $Ses.Obd -and $Ses.Obd.Calidad -and $Ses.Obd.Calidad.Corte) { Complete-Lectura $Ses.Obd.Calidad }
        if ($t.Error) { if ($ui.navInicio.IsChecked) { Show-Pagina 'navRevisar' }; $ui.txtRevPaso.Text = ''; $ui.txtRevError.Text = $t.Error; $ui.bxRevError.Visibility = 'Visible'; Clear-Auto; $ui.txtSinCodigos.Text = 'No se pudieron leer las fallas.'; Update-ErrVacio; return }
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
        if ($puente) { Show-Pagina 'navPuente'; Start-Puente $puente.Comienzo $puente.Texto }
        elseif ($copiar) { Open-CopiarYa $script:CoAuto }
        elseif ($al) { Show-Pagina 'navRevisar' }
    }
    $script:Tarea.Lectura = $true; $script:Tarea.Anterior = $anterior; $script:Tarea.Corta = $true; Update-Tira
    $ui.pgRevisar.ScrollToHome()
    Update-BotonesRevision
}
$ui.btnRevisar.Add_Click({ if ($Ses.Obd) { Start-Revision } else { Start-Todo $false } })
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

# --- Aprender con Claude ------------------------------------------------------------------------------------
# La app abre una carpeta; Claude (o una lista ya preparada) deja preguntas ahí y la app se las hace al auto. Solo lectura: lo controla Puente.cs
$script:PuAbierta = $false; $script:PuMal = ''; $script:LuegoPuente = $null; $script:PuPendiente = $null; $script:PuLargo = 0
$CarpetaPuente = [McKayCarScan.BuzonPuente]::Carpeta; $ArchivoChat = Join-Path $Datos 'chat-de-claude.txt'
function Get-Chat { if (Test-Path -LiteralPath $ArchivoChat) { try { ([IO.File]::ReadAllText($ArchivoChat)).Trim() } catch { '' } } else { '' } }
# Del enlace que se copia del navegador, qué abrir. Vacío: no es un chat ni un proyecto de Claude
function Get-EnlaceClaude([string]$Enlace) { if ($Enlace -match '^\s*(?:https?|claude)://(?:www\.)?claude\.ai/(chat|project)/([0-9a-fA-F-]{36})') { "claude.ai/$($Matches[1])/$($Matches[2].ToLowerInvariant())" } else { '' } }
# Un renglón de la tira de pasos: hecho, ahora o falta
function New-PasoPuente([int]$N, [string]$Nombre, [string]$Pie, [string]$Como) {
    $h = $Como -eq 'hecho'; $a = $Como -eq 'ahora'
    [pscustomobject]@{
        Marca = "$N"; VerNumero = $(if ($h) { 'Collapsed' } else { 'Visible' }); VerHecho = $(if ($h) { 'Visible' } else { 'Collapsed' }); Nombre = $Nombre; Pie = $Pie; VerPie = $(if ($Pie) { 'Visible' } else { 'Collapsed' })
        Fondo = $(if ($a) { $Pal.ACC } elseif ($h) { $Pal.OKT } else { 'Transparent' }); Borde = $(if ($a) { $Pal.ACC } elseif ($h) { $Pal.OK } else { $Pal.BORD }); Tinta = $(if ($a) { $Pal.BTNI } elseif ($h) { $Pal.OK } else { $Pal.SOFT })
        Letra = $(if ($a) { $Pal.INK } elseif ($h) { $Pal.INK2 } else { $Pal.SOFT }); Peso = $(if ($a) { 'SemiBold' } else { 'Normal' })
    }
}
$script:PuFin = $null; $script:PuAMedias = $false; $script:PuGuiones = 0; $script:PuLista = $false; $script:PuVio = -1; $script:PuPidio = ''; $script:PuVerVivo = $false; $script:PuVerPegar = $false; $script:PuVerMensaje = $false
$script:PuDibujo = New-Object McKayCarScan.DibujoPaso; $ui.bdPuDibujo.Child = $script:PuDibujo; $script:PuDibujo.Margin = '10'
function Show-Puente {
    $st = $Ses.Puente; $ab = [bool]$script:PuAbierta; $con = [bool]($Ses.Obd -and $Ses.Obd.Conectado); $guardada = $con -and $Ses.Obd.EsRegistro; $puede = $con -and -not $guardada
    $rv = $script:Revision; $km = if ($rv) { [string]$rv.KmTablero } else { '' }; $fin = if (-not $ab -and -not $guardada -and $script:PuFin -and (-not $Ses.Obd -or [object]::ReferenceEquals($Ses.Obd, $script:PuFin.De))) { $script:PuFin }      # lo que se terminó vale para ese auto: con otro se empieza de cero
    $ui.txtPuSub.Text = if ($ab) { 'Mirá siempre esta pantalla: todo lo que haya que hacer sale acá. Dejá el auto quieto.' }
        elseif ($guardada) { 'Esto es una lectura guardada. Para preguntarle cosas hay que tener el auto enchufado.' }
        elseif ($fin) { $fin.Texto }
        else { 'Claude le va preguntando cosas al auto y la app se las hace. Sirve para saber qué más puede leer, y si lo que lee está bien.' }
    # Los pasos, en orden. El primero que falta queda marcado
    $l = @(
        @('Conectar el adaptador', 'Enchufado en el auto, con el contacto puesto.', ($puede -or $ab)),
        @('Revisar el auto', 'Así Claude sabe qué auto es.', [bool]($puede -and $rv)),
        @($(if ($km) { "El tablero marca $km km" } else { 'Anotar los km del tablero' }), $(if ($km) { '' } else { 'Claude busca ese número en cada computadora.' }), [bool]($puede -and $rv -and $km)),
        @('Empezar y avisarle a Claude', 'Lo que te pida sale acá, con un dibujo.', $false),
        @('Terminar', 'Unos 30 minutos en total.', $false))
    # Ya se hizo: los pasos quedan tildados, aunque después se desenchufe. Si se cortó antes, se ve hasta dónde llegó
    if ($fin) {
        $l[0] = @('Adaptador conectado', '', $true); $l[1] = @("Auto revisado$(if ($fin.Auto) { ": $($fin.Auto)" })", '', $true)
        if ($fin.Km) { $l[2] = @("El tablero marcaba $($fin.Km) km", '', $true) } elseif ($km) { $l[2] = @("El tablero marca $km km", '', $true) } else { $l[2] = @('Los km del tablero no se anotaron', '', $true) }
        $l[3] = @($fin.Hizo, '', $true); $l[4] = if ($fin.Entero) { @("Terminado a las $($fin.Hora)", '', $true) } else { @('Quedó sin terminar', $fin.Falto, $false) }
    }
    $ahora = -1; for ($i = 0; $i -lt $(if ($fin) { 5 } else { 4 }) -and $ahora -lt 0; $i++) { if (-not $l[$i][2]) { $ahora = $i } }
    $n = 0; $pasos = @(foreach ($x in $l) { $como = if ($x[2]) { 'hecho' } elseif ($n -eq $ahora) { 'ahora' } else { 'falta' }; $n++; New-PasoPuente $n $x[0] $(if ($x[2]) { '' } else { $x[1] }) $como })
    $ui.icPuPasos.ItemsSource = $pasos[0..2]; $ui.icPuPasos2.ItemsSource = $pasos[3..4]
    $ui.icPuPasos.Visibility = $ui.icPuPasos2.Visibility = if ($ab -or $guardada) { 'Collapsed' } else { 'Visible' }
    $ui.spPuKm.Visibility = if (-not $ab -and -not $fin -and $puede -and $rv -and -not $km) { 'Visible' } else { 'Collapsed' }
    $ui.txtPuMal.Text = $script:PuMal; $ui.txtPuMal.Visibility = if ($script:PuMal) { 'Visible' } else { 'Collapsed' }
    $ui.btnPuConectar.Visibility = if ($con) { 'Collapsed' } else { 'Visible' }
    $ui.btnPu.Visibility = if ($puede -and -not $ab) { 'Visible' } else { 'Collapsed' }; $ui.btnPu.Style = $Win.FindResource($(if ($fin -and $fin.Entero) { 'Btn' } else { 'BtnAcc' })); $ui.btnPu.Content = if ($fin) { if ($fin.Entero) { 'Hacer otra lectura' } else { 'Seguir' } } elseif ($rv) { 'Empezar' } else { 'Revisar y empezar' }
    $ui.elNavPuente.Visibility = if ($ab) { 'Visible' } else { 'Collapsed' }; Update-NavOcultos
    $ui.cdPuDice.Visibility = if ($ab) { 'Visible' } else { 'Collapsed' }; $ui.gdPuEscribir.Visibility = $ui.txtPuEscribirPie.Visibility = if ($ab) { 'Visible' } else { 'Collapsed' }
    $ui.txtPuVivoTitulo.Text = if ($ab) { 'Lo que se le va preguntando' } else { 'Lo que se le preguntó' }
    $ui.btnPuRespuesta.IsEnabled = [bool]$st.Ultima
    $g = @(if ($puede) { $Ses.GuionesPara((Join-Path $AppDir 'datos\guiones')) }); $script:PuGuiones = $g.Count
    $antes = if ($ui.cbPuLista.SelectedItem) { $ui.cbPuLista.SelectedItem.Archivo } else { '' }
    if ((@($ui.cbPuLista.ItemsSource | ForEach-Object { $_.Archivo }) -join '|') -ne (@($g | ForEach-Object { $_.Archivo }) -join '|')) { $ui.cbPuLista.ItemsSource = $g; $cual = @($g | Where-Object { $_.Archivo -eq $antes }); $ui.cbPuLista.SelectedItem = if ($cual.Count) { $cual[0] } elseif ($g.Count) { $g[0] } else { $null } }
    $ui.txtPuChat.Text = if ($ui.txtPuChat.IsKeyboardFocused) { $ui.txtPuChat.Text } else { Get-Chat }
    $script:PuVio = -1; Update-PuenteVivo
    Set-AltoGarage; if ($ui.navPuente.IsChecked) { Update-Garage }
}
function Set-Ver($Que, [bool]$Si) { $v = if ($Si) { 'Visible' } else { 'Collapsed' }; if ($Que.Visibility -ne $v) { $Que.Visibility = $v } }
function Set-Texto($Que, [string]$Texto) { if ($Que.Text -ne $Texto) { $Que.Text = $Texto }; Set-Ver $Que ([bool]$Texto) }
# La charla, para mostrar: a la derecha lo de la persona
function ConvertTo-Burbujas($Charla) { $j = -1; $todo = @($Charla); , @(foreach ($m in $todo) { $j++; $vota = $m.Dicho -and ($m.Voto -or $j -eq $todo.Count - 1 -or $todo[$j + 1].Quien -ne 'Claude'); $yo = $m.Quien -eq 'Vos'; [pscustomobject]@{ VerVoto = $(if ($vota) { 'Visible' } else { 'Collapsed' }); VotoSi = "voto|$($m.N)|si"; VotoNo = "voto|$($m.N)|no"; TintaSi = $(if ($m.Voto -gt 0) { $Pal.OK } else { $Pal.SOFT }); TintaNo = $(if ($m.Voto -lt 0) { $Pal.WARN } else { $Pal.SOFT }); Quien = "$(if ($m.Quien -eq 'App') { 'La app' } else { $m.Quien }) · $($m.Cuando)$(if ($m.Suelto) { if ($m.Leido) { ' · leído' } else { ' · enviado' } })"; Texto = $m.Texto; Lado = $(if ($yo) { 'Right' } else { 'Left' }); Fondo = $(if ($yo) { $Pal.ACCT } else { $Pal.TRACK }); Tinta = $(if ($m.Quien -eq 'Claude') { $Pal.ACC } elseif ($m.Quien -eq 'App') { $Pal.WARN } else { $Pal.SOFT }) } }) }
# Lo que va pasando: se mira cuatro veces por segundo mientras está abierto
function Update-PuenteVivo {
    $st = $Ses.Puente; $ab = [bool]$script:PuAbierta
    $l = @(foreach ($x in $st.Nuevos()) { $h = [McKayCarScan.EstadoPuente]::Humano($x); if ($h) { $h } })
    if ($l.Count) {
        if ($ui.txtPuVivo.Text.Length -gt 120000) { $ui.txtPuVivo.Text = $ui.txtPuVivo.Text.Substring(60000) }
        $abajo = $ui.txtPuVivo.VerticalOffset + $ui.txtPuVivo.ViewportHeight -ge $ui.txtPuVivo.ExtentHeight - 30
        $ui.txtPuVivo.AppendText($(if ($ui.txtPuVivo.Text) { "`r`n" } else { '' }) + ($l -join "`r`n")); if ($abajo) { $ui.txtPuVivo.ScrollToEnd() }
    }
    if ($ab -and $script:PuPendiente -and $st.Prendido) { $q = $script:PuPendiente; $script:PuPendiente = $null; $m = $Ses.PuenteDejar($q.Comienzo, $q.Texto); if ($m) { $script:PuMal = $m; $ui.txtPuMal.Text = $m; $ui.txtPuMal.Visibility = 'Visible' } }
    # Qué se ve y qué no
    Set-Ver $ui.txtPuSub (-not $ab -or $st.Respuestas -eq 0)
    $hablo = $st.Respuestas -gt 0 -or $st.Trabajando -or $st.Vuelta -gt 0; $hay = [bool]$ui.txtPuVivo.Text
    Set-Ver $ui.cdPuClaude ($ab -and -not $script:PuLista -and (-not $hablo -or $script:PuVerMensaje)); Set-Ver $ui.spPuMas $ab; Set-Ver $ui.btnPuVerMensaje ($ab -and $hablo -and -not $script:PuVerMensaje)
    Set-Ver $ui.cdPuVivo (($ab -and $script:PuVerVivo) -or (-not $ab -and $hay)); Set-Ver $ui.cdPuPegar ($ab -and $script:PuVerPegar); Set-Ver $ui.txtPuVivo $hay; Set-Ver $ui.txtPuVivoNada (-not $hay)
    Set-Ver $ui.cdPuListas ($script:PuGuiones -gt 0 -and (-not $ab -or ($script:PuLista -and -not $st.Trabajando -and $st.Respuestas -gt 0)))
    if ($script:PuVio -ne $st.Vuelta) {
        $script:PuVio = $st.Vuelta; $c = @($st.Charla)
        $ui.icPuCharla.ItemsSource = ConvertTo-Burbujas $c
        $ui.svPuCharla.UpdateLayout(); $ui.svPuCharla.ScrollToEnd()
        Set-Ver $ui.cdPuCharla (($ab -and $hablo -and -not $script:PuLista) -or $c.Count -gt 0); Set-Ver $ui.svPuCharla ($c.Count -gt 0)
        # Las etapas, como una barra en partes
        Set-Ver $ui.ugPuEtapas ($st.De -gt 0); $ui.ugPuEtapas.Children.Clear()
        for ($i = 1; $i -le $st.De; $i++) { $b = New-Object System.Windows.Controls.Border; $b.CornerRadius = '2.5'; $b.Margin = "0,0,$(if ($i -lt $st.De) { 5 } else { 0 }),0"; $b.Background = New-Pincel $(if ($i -lt $st.Paso) { $Pal.OK } elseif ($i -eq $st.Paso) { $Pal.ACC } else { $Pal.TRACK }); [void]$ui.ugPuEtapas.Children.Add($b) }
    }
    # Escribió algo y nadie lo leyó: que se sepa enseguida, con cómo seguir. La app no puede despertar a Claude
    $m = if ($script:PuLista) { $null } else { $st.SinLeer }; $hace = if ($m) { ((Get-Date) - $m.Hora).TotalSeconds } else { 0 }
    $x = if (-not $m) { '' } elseif (-not $ab) { 'Claude no llegó a leer tu último mensaje. Podés mandárselo en el chat.' } elseif ($st.Trabajando) { '' } elseif ($st.Final) { 'Claude ya se despidió y no está mirando la app. Mandale tu mensaje en el chat: si vuelve a preguntar algo, sigue acá.' } elseif ($hace -ge [McKayCarScan.EstadoPuente]::SegundosSinLeer) { 'Todavía no lo leyó. Puede tardar uno o dos minutos. Si en el chat ya no está escribiendo, mandaselo ahí.' } else { '' }
    Set-Texto $ui.txtPuSinLeer $x; Set-Ver $ui.spPuSinLeer ([bool]$x)
    if (-not $ab) { return }
    $ui.btnPuRespuesta.IsEnabled = [bool]$st.Ultima; $van = $st.Van
    Set-Texto $ui.txtPuEtapa $(if ($st.De -gt 0) { "Etapa $($st.Paso) de $($st.De) · $($st.Etapa)" } elseif ($script:Revision -and $script:Revision.Auto.Reconocido) { $script:Revision.Auto.Titulo } else { 'Conectado con el auto' })
    Set-Texto $ui.txtPuCuenta "Van $van de $([McKayCarScan.EstadoPuente]::Tope) minutos$(if ($st.Tension) { " · batería $($st.Tension)" })$(if ($st.Llave -eq 'marcha') { ' · motor en marcha' } elseif ($st.Llave -eq 'apagada') { ' · sin contacto' } elseif ($st.Llave) { " · contacto puesto$(if ($st.Minutos) { ", hace $($st.Minutos) min" })" }) · $($st.Hechas) $(if ($st.Hechas -eq 1) { 'pregunta' } else { 'preguntas' })"
    # El paso de ahora, con su dibujo
    $pide = $st.Pide; $ops = @($st.Opciones); $que = 'Hacé esto'; $dice = $pide; $pie = ''; $dib = $st.Dibujo; $alReves = $st.Soltar
    if ($pide) {
        if ($st.Sola) { $pie = 'No hay que tocar nada en la app: se da cuenta sola.' }
        elseif ($ops.Count) { $que = 'Claude te pregunta'; $dib = 'pregunta'; $pie = 'Elegí una respuesta.' }
        elseif ($st.Libre) { $que = 'Claude te pregunta'; $dib = 'pregunta'; $pie = 'Escribí la respuesta acá abajo y tocá «Mandar».' }
        else { $pie = 'Cuando esté hecho, tocá «Listo».' }
    } else {
        $alReves = $false; $dice = $st.Dicho -replace '^\s*Claude:\s*', ''
        if ($st.Trabajando) { $dib = 'auto'; $que = 'La app le está preguntando al auto'; if (-not $dice) { $dice = 'Esperá un momento' }; $pie = 'No toques nada.' }
        elseif (-not $st.Prendido) { $dib = 'auto'; $que = 'Empezando'; $dice = 'Mirando que el auto esté parado'; $pie = '' }
        elseif ($script:PuLista) { $dib = 'claude'; $que = 'Terminó la lista'; $dice = 'Las respuestas ya están guardadas'; $pie = 'Tocá «Terminar», o elegí otra lista más abajo.' }
        elseif ($st.Respuestas -eq 0) { $dib = 'claude'; $que = 'Falta avisarle a Claude'; $dice = 'Mandale el mensaje de acá abajo'; $pie = 'Cuando escriba la primera pregunta, esto sigue solo.' }
        else {
            $hace = [int]([DateTime]::UtcNow - $st.Contestada).TotalMinutes; $dib = 'claude'; $que = if ($st.Final) { 'Claude terminó' } else { 'Claude está mirando lo que contestó el auto' }; if (-not $dice) { $dice = 'Esperá un momento' }
            $pie = if ($st.Final) { 'Tocá «Terminar». Si querés preguntarle algo más, hacelo en el chat.' } elseif ($hace -ge 3) { "Hace $hace minutos que no manda nada. Si en el chat ya terminó de escribir, mandale «seguí» ahí. O tocá «Terminar»." } else { 'Puede tardar uno o dos minutos. Dejá el contacto como está.' }
        }
    }
    $dice = $dice -replace ',?\s+y tocá «?Listo»?\.?$', ''      # el botón ya se ve
    Set-Texto $ui.txtPuDiceQue $que; Set-Texto $ui.txtPuDice $dice; Set-Texto $ui.txtPuDicePie $pie; $script:PuDibujo.Poner($dib, $alReves)
    $listo = [bool]($pide -and -not $st.Sola -and -not $ops.Count -and -not $st.Libre); Set-Ver $ui.btnPuListo $listo; Set-Ver $ui.spPuOpciones ($ops.Count -gt 0)
    if ((@($ui.spPuOpciones.Children | ForEach-Object { $_.Content }) -join '|') -ne ($ops -join '|')) { $ui.spPuOpciones.Children.Clear(); foreach ($o in $ops) { $b = New-Object System.Windows.Controls.Button; $b.Style = $Win.FindResource('BtnAcc'); $b.Content = $o; $b.FontSize = 16; $b.Height = 42; $b.Padding = '24,0'; $b.Margin = '0,0,10,10'; $b.Add_Click({ param($s) $Ses.Puente.Contestar([string]$s.Content); Update-PuenteVivo }); [void]$ui.spPuOpciones.Children.Add($b) } }
    Set-Ver $ui.txtPuPaso ($st.Trabajando -and -not $pide); Set-Ver $ui.pbPu ($st.Trabajando -and -not $pide)
    # Si pide algo nuevo se sube hasta ahí, y suena por si se está mirando el chat
    $clave = "$pide|$alReves"; if ($script:PuPidio -ne $clave) { $script:PuPidio = $clave; if ($pide) { if ($ui.navPuente.IsChecked) { $ui.pgPuente.ScrollToHome() }; if ($st.Libre) { [void]$ui.txtPuEscribir.Focus() }; if (-not $Prueba) { [System.Media.SystemSounds]::Asterisk.Play(); if (-not $Win.IsActive) { [void]$Win.Activate() } } } }
}
$RelojPuente = New-Object System.Windows.Threading.DispatcherTimer; $RelojPuente.Interval = [TimeSpan]::FromMilliseconds(250); $RelojPuente.Add_Tick({ if ($script:PuAbierta) { Update-PuenteVivo } })
$Win.Add_Closed({ $RelojPuente.Stop() })
# Con algo para preguntar, lo deja apenas abre
function Start-Puente([string]$Comienzo, [string]$Texto) {
    if (-not $Ses.Obd -or $Ses.Obd.EsRegistro -or $script:Tarea) { return }
    $script:PuMal = ''
    if (Test-Desenchufado) { $script:PuMal = [McKayCarScan.Obd]::Desenchufado; Show-Puente; return }
    if (-not $script:Revision) { $script:LuegoPuente = @{ Comienzo = $Comienzo; Texto = $Texto }; Show-Pagina 'navRevisar'; Start-Revision; return }
    Stop-Vivo; Save-Datos $false; Hide-Claude      # la charla pasa a ser esta
    $script:PuAbierta = $true; $script:PuPendiente = if ($Texto) { @{ Comienzo = $Comienzo; Texto = $Texto } } else { $null }
    $script:PuFin = $null; $script:PuAMedias = $false; $script:PuLista = [bool]$Texto; $script:PuPidio = ''; $script:PuVerVivo = $script:PuVerPegar = $script:PuVerMensaje = $false; $ui.btnPuVerVivo.Content = 'Ver lo que se le pregunta al auto'; $ui.txtPuEscribir.Text = ''
    $ui.txtPuVivo.Text = ''; $ui.txtPuCopiado.Visibility = 'Collapsed'; $ui.txtPuRespuesta.Visibility = 'Collapsed'; $ui.txtPuPegarMal.Visibility = 'Collapsed'; $ui.btnPuCortar.IsEnabled = $true
    $leeme = ''; try { $leeme = [IO.File]::ReadAllText((Join-Path $AppDir 'datos\puente-leeme.txt')) } catch { }
    Start-Tarea ($Ses.PuenteAbrir($CarpetaPuente, $leeme)) $ui.txtPuPaso $ui.pbPu {
        param($t)
        $RelojPuente.Stop(); $script:PuAbierta = $false; $script:PuPendiente = $null; $aMedias = $script:PuAMedias
        $script:PuMal = if ($t.Error) { $t.Error } else { $Ses.Puente.Corte }; $q = $Ses.Puente.Hechas
        if ($q) {
            # Terminó de verdad: no se cortó solo, no quedó una pregunta a medias y, si Claude avisó cuántas etapas eran, se llegó a la última
            $st = $Ses.Puente; $falta = $st.De -gt 0 -and $st.Paso -lt $st.De -and -not $st.Cerrar; $entero = -not $script:PuMal -and -not $aMedias -and -not $falta; $rv = $script:Revision
            $script:PuFin = @{ De = $Ses.Obd; Entero = $entero; Hora = (Get-Date).ToString('HH:mm'); Km = $(if ($rv) { [string]$rv.KmTablero } else { '' }); Auto = $(if ($rv -and $rv.Auto.Reconocido) { [string]$rv.Auto.Titulo } else { '' })
                Hizo = "$(if ($q -eq 1) { '1 pregunta hecha' } else { "$q preguntas hechas" })$(if ($st.De -gt 0 -and -not $falta) { ", las $($st.De) etapas" })"
                Falto = $(if ($falta) { "Llegó a la etapa $($st.Paso) de $($st.De). Lo que se leyó hasta ahí quedó guardado." } else { 'Lo que se leyó hasta ahí quedó guardado.' })
                Texto = $(if ($entero) { "Listo, ya está hecho. Quedó todo guardado en esta computadora.$(if (-not $script:PuLista) { ' Volvé al chat de Claude: te cuenta qué encontró.' })" } else { 'Se cortó antes del final. Podés seguir cuando quieras.' }) }
        }
        Show-Puente
    }
    $RelojPuente.Start(); $ui.pgPuente.ScrollToHome(); Show-Puente
}
$ui.btnPu.Add_Click({ Start-Puente '' '' })
$ui.btnPuVerVivo.Add_Click({ $script:PuVerVivo = -not $script:PuVerVivo; $ui.btnPuVerVivo.Content = if ($script:PuVerVivo) { 'Ocultar lo que se le pregunta al auto' } else { 'Ver lo que se le pregunta al auto' }; Update-PuenteVivo; if ($script:PuVerVivo) { $ui.pgPuente.UpdateLayout(); $ui.cdPuVivo.BringIntoView() } })
$ui.btnPuVerPegar.Add_Click({ $script:PuVerPegar = -not $script:PuVerPegar; Update-PuenteVivo; if ($script:PuVerPegar) { $ui.pgPuente.UpdateLayout(); $ui.cdPuPegar.BringIntoView() } })
$ui.btnPuVerMensaje.Add_Click({ $script:PuVerMensaje = $true; Update-PuenteVivo; $ui.pgPuente.UpdateLayout(); $ui.cdPuClaude.BringIntoView() })
function Send-Escrito { $t = $ui.txtPuEscribir.Text.Trim(); if ($t -and $script:PuAbierta) { $Ses.PuenteEscribir($t); $ui.txtPuEscribir.Text = ''; Update-PuenteVivo } }
$ui.btnPuCopiarMio.Add_Click({ $t = $Ses.Puente.TextoSinLeer; if ($t) { [void](Set-Portapapeles "Te escribí esto desde la app y no lo leíste: $t`r`nContestame acá. Si hace falta preguntarle algo al auto, la app $(if ($script:PuAbierta) { 'sigue abierta' } else { 'ya se cerró: avisame y la abro' })."); [void](Open-Claude) } })
$ui.btnPuMandar.Add_Click({ Send-Escrito }); $ui.txtPuEscribir.Add_KeyDown({ param($s, $e) if ($e.Key -eq 'Return') { $e.Handled = $true; Send-Escrito } })
# Los km del tablero, sin tener que ir a «Revisar»
function Save-KmPuente { $k = $ui.txtPuKm.Text.Trim(); if ($k -notmatch '\d') { [void]$ui.txtPuKm.Focus(); return }; $ui.txtKm.Text = $k; Save-Datos $true; $ui.txtPuKm.Text = ''; Show-Puente }
$ui.btnPuKm.Add_Click({ Save-KmPuente }); $ui.txtPuKm.Add_KeyDown({ param($s, $e) if ($e.Key -eq 'Return') { $e.Handled = $true; Save-KmPuente } })
$ui.btnPuCortar.Add_Click({ if ($script:Tarea -and $script:PuAbierta) { $script:PuAMedias = [bool]$Ses.Puente.Trabajando; $script:Tarea.T.Cancelada = $true; $ui.btnPuCortar.IsEnabled = $false } })
$ui.btnPuListo.Add_Click({ $Ses.Puente.Listo(); Update-PuenteVivo })
# Lo que hay que pegarle a Claude
function Get-MensajePuente {
    $rv = $script:Revision; $auto = if ($rv -and $rv.Auto.Reconocido) { $rv.Auto.Titulo } elseif ($rv) { "$($rv.Marca) $($rv.AnioModelo)".Trim() + ' (la app no reconoció el modelo)' } else { 'sin revisar' }
    @("Estoy con el auto enchufado y la app McKay CarScan $Version abierta en «Aprender con Claude»."
        "Auto: $auto$(if ($rv -and $rv.EsSimulado) { ' (es el auto virtual, para probar)' })$(if ($rv -and $rv.KmTablero) { " · el tablero marca $($rv.KmTablero) km" })"
        "La carpeta para pasarse las preguntas es: $CarpetaPuente"
        'Leé primero LEEME.txt y estado.txt de esa carpeta: dicen cómo se pregunta y cómo hablarme. Dejá las preguntas en «pedidos» (001.txt, 002.txt...) y leé lo que contesta en «respuestas». Todo es de solo lectura.'
        'Si este chat está en un proyecto, buscá ahí el documento «EMPEZAR ACÁ» de la próxima sesión en el auto: tiene el plan ya armado para cada uno. Seguí ese.'
        'Si no ves la carpeta, decímelo: me escribís las preguntas en un bloque y yo las pego en la app.'
        'Yo miro la app, no el chat: lo que tenga que hacer o saber mandámelo con «decir», «pedir», «probar» y «preguntar», y fijate en estado.txt si te escribí algo: contestame con «leido» y «decir». Marcá las etapas con «paso». Que no pase de 30 minutos.'
        'No te despidas de golpe: al final mandá «cerrar» y esperá la respuesta. La app me pregunta si quiero algo más, y si te escribo, contestame antes de terminar.'
        'Quiero saber qué computadoras tiene, dónde guarda los km cada una, y si lo que la app lee está bien. Al final contame acá, cortito, qué encontraste.') -join "`r`n"
}
function Set-Portapapeles([string]$Texto) { for ($i = 0; $i -lt 4; $i++) { try { [System.Windows.Clipboard]::SetText($Texto); return $true } catch { Start-Sleep -Milliseconds 120 } }; $false }
# Siempre en el programa de Claude, nunca en el navegador. Los enlaces son los de su ayuda: support.claude.com, «Open Claude Desktop with a link»
# Según cómo se instaló, Windows lo anota en lugares distintos: se miran todos
function Test-ClaudeInstalado {
    foreach ($x in 'Registry::HKEY_CLASSES_ROOT\claude', 'Registry::HKEY_CURRENT_USER\Software\Microsoft\Windows\Shell\Associations\UrlAssociations\claude', "$env:LOCALAPPDATA\AnthropicClaude", "$env:LOCALAPPDATA\Packages\*Claude_*") { if (Test-Path $x) { return $true } }
    Test-ClaudeAbierto
}
function Test-ClaudeAbierto { [bool]@(Get-Process -Name claude -ErrorAction SilentlyContinue).Count }
function Get-AvisoClaude([bool]$Instalado, [bool]$Abierto) {
    if (-not $Instalado) { 'El mensaje está copiado, pero no encontré el programa de Claude en esta computadora. Abrilo vos y pegalo con Ctrl + V.' }
    elseif (-not $Abierto) { 'Claude estaba cerrado y se está abriendo. Si no aparece, abrilo vos. El mensaje ya está copiado: pegalo con Ctrl + V.' }
    else { '' }
}
# Verdadero si se abrió. ClaudeDice: lo que hay que avisar, o vacío
function Open-Claude {
    $e = Get-EnlaceClaude (Get-Chat); $script:PuAbrio = if ($e) { "claude://$e" } else { 'claude://claude.ai/new' }; $script:ClaudeDice = ''
    if ($Prueba) { return $true }
    $hay = Test-ClaudeInstalado; $script:ClaudeDice = Get-AvisoClaude $hay (Test-ClaudeAbierto)
    if (-not $hay) { return $false }
    try { Start-Process $script:PuAbrio; $true } catch { $script:ClaudeDice = Get-AvisoClaude $false $false; $false }
}
function Show-Copiado([string]$Texto, [bool]$Bien) { $ui.txtPuCopiado.Text = $Texto; $ui.txtPuCopiado.Foreground = New-Pincel $(if ($Bien) { $Pal.OK } else { $Pal.WARN }); $ui.txtPuCopiado.Visibility = 'Visible' }
$ui.btnPuCopiar.Add_Click({ if (Set-Portapapeles (Get-MensajePuente)) { Show-Copiado 'Copiado. Pegalo en el chat con Ctrl + V.' $true } else { Show-Copiado 'Windows no dejó copiar. Probá de nuevo.' $false } })
$ui.btnPuAbrir.Add_Click({
    $c = Set-Portapapeles (Get-MensajePuente); $a = Open-Claude
    if ($c -and $script:ClaudeDice) { Show-Copiado $script:ClaudeDice $a } elseif ($c) { Show-Copiado 'Mensaje copiado. En Claude, pegalo con Ctrl + V y mandalo.' $true } else { Show-Copiado 'Windows no dejó copiar. Probá de nuevo.' $false }
})
$ui.btnPuCual.Add_Click({ $ui.spPuCual.Visibility = if ($ui.spPuCual.Visibility -eq 'Visible') { 'Collapsed' } else { 'Visible' } })
# Qué chat abrir. Devuelve qué pasó
function Save-Chat([string]$Enlace) {
    $x = $Enlace.Trim(); $e = Get-EnlaceClaude $x
    if (-not $x) { if (Test-Path -LiteralPath $ArchivoChat) { Remove-Item -LiteralPath $ArchivoChat -Force -ErrorAction SilentlyContinue }; return 'Borrado. Se abre Claude, sin elegir un chat.' }
    if (-not $e) { return 'Ese enlace no es de un chat ni de un proyecto de Claude. Tiene que empezar con https://claude.ai/chat/ o https://claude.ai/project/' }
    try { [IO.File]::WriteAllText($ArchivoChat, "https://$e"); 'Guardado. Desde ahora se abre ahí.' } catch { 'No se pudo guardar.' }
}
$ui.btnPuChat.Add_Click({ $r = Save-Chat $ui.txtPuChat.Text; $ui.txtPuCualAyuda.Text = $r; if ($r -like 'Guardado*') { $ui.txtPuChat.Text = Get-Chat } })
$ui.btnPuCarpeta.Add_Click({ New-Item -ItemType Directory $CarpetaPuente -Force | Out-Null; if (-not $Prueba) { Start-Process explorer.exe "`"$CarpetaPuente`"" } })
$ui.btnPuRespuesta.Add_Click({
    $f = $Ses.Puente.Ultima; $t = ''; if ($f -and (Test-Path -LiteralPath $f)) { try { $t = [IO.File]::ReadAllText($f) } catch { } }
    $ui.txtPuRespuesta.Text = if ($t -and (Set-Portapapeles $t)) { 'Copiada. Pegala en el chat con Ctrl + V.' } else { 'No se pudo copiar. Está en la carpeta, en «respuestas».' }; $ui.txtPuRespuesta.Visibility = 'Visible'
})
$ui.btnPuPegar.Add_Click({
    $ui.txtPuPegarMal.Visibility = 'Collapsed'
    $m = $Ses.PuenteDejar('pegado', $ui.txtPuPegar.Text)
    if ($m) { $ui.txtPuPegarMal.Text = $m; $ui.txtPuPegarMal.Visibility = 'Visible' } else { $ui.txtPuPegar.Text = ''; $ui.pgPuente.ScrollToHome() }
})
$ui.cbPuLista.Add_SelectionChanged({ $g = $ui.cbPuLista.SelectedItem; $ui.txtPuLista.Text = if ($g) { $g.Detalle } else { '' } })
$ui.btnPuLista.Add_Click({
    $g = $ui.cbPuLista.SelectedItem; if (-not $g) { return }
    if ($script:PuAbierta) { $script:PuMal = $Ses.PuenteDejar($g.Archivo, $g.Texto); $ui.pgPuente.ScrollToHome(); Show-Puente } else { Start-Puente $g.Archivo $g.Texto }
})
# --- La Memoria: todo lo que se hizo con cada auto (ver Memoria.cs). Se guarda sola ---------------------------------------
$MemoriaTraida = Join-Path $Datos 'memoria-traida.txt'; $script:MeHuella = ''; $script:IrAlFinal = $false
try { [McKayCarScan.Memoria]::Leeme = [IO.File]::ReadAllText((Join-Path $AppDir 'datos\memoria-leeme.txt')) } catch { }
if (-not $Prueba) { $Ses.MemoriaAlDia($CarpetaPuente, $MemoriaTraida) }      # lo que ya había, una sola vez, y los informes de versiones anteriores (ver Ordenar.cs)
# Lo que cambia cuando cambia algo de la revisión
function Get-HuellaRevision { $rv = $Ses.Ultima; if (-not $rv) { return '' }; "$($rv.GetHashCode())|$($rv.Kms.Count)|$($rv.Codigos.Count)|$($rv.Modulos.Count)|$($rv.Instantaneos.Count)|$($rv.Hallazgos.Count)|$($rv.Pruebas.Count)|$([bool]$rv.Airbag)|$($rv.KmTablero)|$($rv.Usa)|$($rv.Notas)|$($rv.Patente)|$($rv.Auto.Titulo)|$($rv.Auto.Motor)|$($rv.Vin)|$([bool]$Ses.Completa)|$([bool]$Ses.Escucha)" }
function Update-Memoria {
    if ($script:Tarea -or $script:PuAbierta) { return }
    $h = Get-HuellaRevision; if ($h -eq $script:MeHuella) { return }; $script:MeHuella = $h; $rv = $Ses.Ultima
    if (-not $rv) { return }
    $guarda = -not $rv.EsSimulado -or [McKayCarScan.Memoria]::IncluirVirtuales; Set-Ver $ui.cdAlFinal ($guarda -and ($script:IrAlFinal -or [bool]$Ses.AlFinal -or @($rv.Hallazgos | Where-Object { $_.Nivel -in 'problema', 'atencion' }).Count -gt 0)); if (-not $guarda) { return }
    $Ses.InformeAMemoria(); if (-not $ui.txtAlFinal.IsKeyboardFocused) { $ui.txtAlFinal.Text = $Ses.AlFinal; Set-Texto $ui.txtAlFinalAviso '' }
    if ($script:IrAlFinal) { $script:IrAlFinal = $false; Show-Seccion 'cdAlFinal'; [void]$ui.txtAlFinal.Focus() }
}
function Save-AlFinal { $m = $Ses.PonerAlFinal($ui.txtAlFinal.Text); $ui.txtAlFinalAviso.Foreground = New-Pincel $(if ($m) { $Pal.BAD } else { $Pal.OK }); Set-Texto $ui.txtAlFinalAviso $(if ($m) { "No se pudo guardar: $m" } elseif ($ui.txtAlFinal.Text.Trim()) { 'Guardado en la Memoria.' } else { 'Listo, quedó vacío.' }) }
$ui.btnAlFinal.Add_Click({ Save-AlFinal }); $ui.txtAlFinal.Add_KeyDown({ param($s, $e) if ($e.Key -eq 'Return') { $e.Handled = $true; Save-AlFinal } })
function Open-Memoria { $c = [McKayCarScan.Memoria]::Carpeta; New-Item -ItemType Directory $c -Force | Out-Null; if (-not $Prueba) { Start-Process explorer.exe "`"$c`"" } }
$ui.btnMemoria.Add_Click({ Open-Memoria }); $ui.btnHistMemoria.Add_Click({ Open-Memoria })
$RelojMemoria = New-Object System.Windows.Threading.DispatcherTimer; $RelojMemoria.Interval = [TimeSpan]::FromMilliseconds(700); $RelojMemoria.Add_Tick({ Update-Memoria }); $RelojMemoria.Start(); $Win.Add_Closed({ $RelojMemoria.Stop() })

# --- Preguntarle a Claude: la charla que está siempre a mano, al costado de cualquier pantalla (ver Charla.cs) -------------
# No ocupa el adaptador: la app se usa igual con la charla abierta. Si Claude quiere preguntarle algo al auto, espera su turno
$script:ClDibujo = New-Object McKayCarScan.DibujoPaso; $script:ClDibujo.Margin = '8'; $ui.bdClDibujo.Child = $script:ClDibujo
$script:ClDe = $null; $script:ClVuelta = -1; $script:ClVistos = 0; $script:ClHabla = 0; $script:ClPidio = ''; $script:ClHuella = ''; $script:ClFui = $false; $script:ClAviso = ''; $script:ClIdeas = '-'; $script:ClAuto = ''; $script:ClMiro = [DateTime]::MinValue
$NombrePagina = @{ navInicio = 'Inicio'; navRevisar = 'el informe del auto'; navCopiar = 'Copiar el auto'; navHistorial = 'el Historial'; navErrores = 'Fallas'; navOir = 'Escuchar al auto'; navPuente = 'Aprender con Claude'; navVivo = 'Datos en vivo'; navAutos = 'Autos'; navPiezas = 'Piezas'; navFama = 'Mala fama'; navAjustes = 'Ajustes y créditos' }
function Get-Mirando {
    $n = @($Navs | Where-Object { $ui[$_].IsChecked })[0]; if (-not $n) { return '' }
    $mas = switch ($n) {
        'navErrores' { if ($ui.svDetalle.Visibility -eq 'Visible' -and $ui.txtDetCodigo.Text) { "$($ui.txtDetCodigo.Text), $($ui.txtDetTitulo.Text)" } }
        'navFama' { if ($ui.txtFamaTitulo.IsVisible -and $ui.txtFamaTitulo.Text) { "$($ui.txtFamaTitulo.Text), $($ui.txtFamaCorta.Text)" } }
        'navRevisar' { if ($script:Revision -and $ui.ccAuto.Content -is [McKayCarScan.Escenario] -and $ui.ccAuto.Content.Elegida -and $script:Repaso) { $t = $script:Repaso.Buscar($ui.ccAuto.Content.Elegida); if ($t) { "la tarjeta $($t.Nombre)" } } }
    }
    "$($NombrePagina[$n])$(if ($mas) { " · $mas" })"
}
# De qué auto se está hablando, en un renglón
function Get-SobreClaude {
    $o = $Ses.Obd; $rv = $script:Revision; $con = [bool]($o -and $o.Conectado)
    if (-not $rv) { return $(if ($script:Tarea) { 'La app está leyendo el auto' } elseif ($con) { 'Auto enchufado, sin revisar todavía' } else { 'Sin ningún auto. Igual podés preguntar' }) }
    $n = if ($rv.Auto.Reconocido) { $rv.Auto.Titulo } else { "$($rv.Marca) $($rv.AnioModelo)".Trim() }; if (-not $n) { $n = 'Auto sin reconocer' }
    "$n · $(if ($con -and $o.EsCopia) { 'copia' } elseif ($con -and $o.EsRegistro) { "lectura guardada del $($rv.Fecha.ToString('dd/MM'))" } elseif ($con) { if ($rv.EsSimulado) { 'auto virtual' } else { 'enchufado' } } else { 'ya no está enchufado' })"
}
# Lo que se leyó, para Claude. Se arma de nuevo solo si cambió algo
function Update-InformeClaude {
    if ($script:Tarea) { return }
    $h = "$($Ses.DondeEsta)|$([McKayCarScan.Memoria]::Vuelta)|$(Get-HuellaRevision)"
    if ($h -eq $script:ClHuella) { return }
    try { $Ses.Claude.Informe = $Ses.InformeParaClaude(); $script:ClHuella = $h } catch { }
}
# Las instrucciones: cómo hablarle a la persona, y las mismas órdenes que en «Aprender con Claude»
function Get-LeemeCharla {
    try {
        $a = [IO.File]::ReadAllText((Join-Path $AppDir 'datos\charla-leeme.txt')); $b = [IO.File]::ReadAllText((Join-Path $AppDir 'datos\puente-leeme.txt'))
        $i = $b.IndexOf('SOLO SE LEE'); $j = $b.IndexOf('QUÉ SE BUSCA, EN ORDEN'); $a + $(if ($i -gt 0 -and $j -gt $i) { $b.Substring($i, $j - $i) } else { $b }).Replace(' con el motor apagado o 15 sin preguntas.', ' con el motor apagado.').Replace('le pregunta si quiere algo más antes de terminar. Va último', 'avisa que dejás de mirar. La charla queda abierta')
    } catch { '' }
}
function Open-Charla { if ($script:PuAbierta -or $Ses.Claude.Abierta) { return }; $script:ClHuella = ''; Update-InformeClaude; $Ses.CharlaAbrir($CarpetaPuente, (Get-LeemeCharla)); $script:ClVuelta = -1 }
function Test-Claude { $ui.gdClaude.Visibility -eq 'Visible' }
# Al costado, y la pantalla se achica. Si es angosta, el panel también cede; y si no hay lugar para las dos cosas, ocupa todo: a medias tapaba el título y los botones
function Set-LugarClaude {
    $w = $Win.Content.ActualWidth; if ($w -lt 100) { return }
    $queda = $w - 226; $ancho = if ($queda - 372 -ge 636) { 372 } else { 330 }; $cabe = $queda - $ancho -ge 400
    $script:ClTapa = -not $cabe; [System.Windows.Controls.Grid]::SetColumn($ui.gdClaude, $(if ($cabe) { 2 } else { 1 })); $ui.gdClaude.HorizontalAlignment = 'Stretch'; $ui.gdClaude.Width = if ($cabe) { $ancho } else { [double]::NaN }
    $t = if ($w -lt 1080) { 'Claude' } else { 'Preguntarle a Claude' }; if ($ui.txtClaudeBtn.Text -ne $t) { $ui.txtClaudeBtn.Text = $t }
}
$Win.Content.Add_SizeChanged({ param($s, $e) if ($e.WidthChanged) { Set-LugarClaude } })
function Show-Claude {
    if ($script:PuAbierta) { Show-Pagina 'navPuente'; return }      # con «Aprender con Claude» abierto, la charla es esa
    Set-LugarClaude; Set-Ver $ui.gdClaude $true; Open-Charla; Update-Claude; [void]$ui.txtClEscribir.Focus()
}
function Hide-Claude { Set-Ver $ui.gdClaude $false; Update-Claude }
$ui.gdClaude.Add_IsVisibleChanged({ $ui.btnClaude.BorderBrush = New-Pincel $(if (Test-Claude) { $Pal.ACC } else { $Pal.BORD }) })
$ui.btnClaude.Add_Click({ if (Test-Claude) { Hide-Claude } else { Show-Claude } }); $ui.btnClEsconder.Add_Click({ Hide-Claude })
# Lo que se pega la primera vez, y el aviso si dejó de mirar
function Get-MensajeCharla([string]$Pregunta) {
    $rv = $script:Revision; $re = if ($rv) { [McKayCarScan.Repaso]::De($rv) }
    @("Tengo abierta la app McKay CarScan $Version y quiero hablar con vos desde ahí."
        "Auto: $(Get-SobreClaude)$(if ($rv -and $rv.KmTablero) { " · el tablero marca $($rv.KmTablero) km" })"
        $(if ($rv) { "Cómo salió: $(if ($re.Titulo) { $re.Titulo } else { 'no se encontraron problemas' })$(if ($re.Cosas.Count) { ' (' + ((@($re.Cosas) | Select-Object -First 6 | ForEach-Object { "$($_.Titulo)$(if ($_.Codigo) { " $($_.Codigo)" })" }) -join '; ') + ')' })" })
        $(if ($Pregunta) { "Mi pregunta: $Pregunta" })
        "La carpeta para hablarnos está en esta computadora: $CarpetaPuente (si te falta permiso para verla, pedímelo)"
        'Leé primero LEEME.txt, informe.txt y estado.txt de esa carpeta. Contestame adentro de la app: dejá un archivo en «pedidos» con «leido» y «decir». Después quedate mirando por si te escribo algo más: yo miro la app, no el chat.'
        'Todo es de solo lectura. Si hay un auto enchufado podés preguntarle algo más, y si no, contestá con lo que ya se leyó.'
        'Si no ves la carpeta, decímelo acá y te pego todo lo que se leyó.') -join "`r`n"
}
function Get-AvisoCharla([string]$Texto) { "Te escribí en la app McKay CarScan: $Texto`r`nContestame ahí. La carpeta es $CarpetaPuente : mirá estado.txt e informe.txt, y quedate atento por si te escribo algo más." }
function Invoke-IrAClaude {
    $t = $Ses.Claude.Estado.TextoSinLeer; $m = if ($Ses.Claude.Vino) { Get-AvisoCharla $t } else { Get-MensajeCharla $t }
    $c = Set-Portapapeles $m; [void](Open-Claude); $script:ClFui = $true
    $script:ClAviso = if ($c) { $script:ClaudeDice } else { 'Windows no dejó copiar. Tocá el botón de nuevo.' }
}
function Send-Claude {
    $t = $ui.txtClEscribir.Text.Trim(); if (-not $t) { [void]$ui.txtClEscribir.Focus(); return }
    Open-Charla; $ch = $Ses.Claude; $script:ClDe = $ch; $solo = -not $ch.Vino -and -not $script:ClFui -and -not $ch.Estado.Pide
    $Ses.CharlaEscribir($t); $ui.txtClEscribir.Text = ''; if ($solo) { Invoke-IrAClaude }; Update-Claude
}
$ui.btnClMandar.Add_Click({ Send-Claude }); $ui.btnClAbrir.Add_Click({ Invoke-IrAClaude; Update-Claude })
$ui.txtClEscribir.Add_PreviewKeyDown({ param($s, $e) if ($e.Key -eq 'Return') { $e.Handled = $true; if ([System.Windows.Input.Keyboard]::Modifiers -eq 'Shift') { $i = $s.CaretIndex; $s.Text = $s.Text.Insert($i, "`r`n"); $s.CaretIndex = $i + 2 } else { Send-Claude } } })
$ui.txtClEscribir.Add_TextChanged({ Set-Ver $ui.txtClEscribirPh (-not $ui.txtClEscribir.Text) })
$ui.btnClListo.Add_Click({ $Ses.Claude.Estado.Listo(); Update-Claude })
$ui.btnClCortar.Add_Click({ $Ses.CharlaCortar(); Update-Claude })
$ui.btnClMas.Add_Click({ $v = $ui.spClMas.Visibility -ne 'Visible'; Set-Ver $ui.spClMas $v; $ui.btnClMas.Content = if ($v) { 'Menos opciones' } else { 'Más opciones' }; Set-Texto $ui.txtClMasAviso ''; if (-not $v) { Set-Ver $ui.spClCual $false } })
$ui.btnClVer.Add_Click({ Update-InformeClaude; $f = Join-Path $CarpetaPuente 'informe.txt'; try { [void][IO.Directory]::CreateDirectory($CarpetaPuente); [IO.File]::WriteAllText($f, $Ses.Claude.Informe, (New-Object System.Text.UTF8Encoding $true)); if (-not $Prueba) { Start-Process notepad.exe "`"$f`"" } } catch { Set-Texto $ui.txtClMasAviso 'No se pudo abrir.' } })
$ui.btnClTodo.Add_Click({
    Update-InformeClaude; $t = $Ses.Claude.Estado.TextoSinLeer
    $script:ClTodo = "Te paso lo que leyó la app McKay CarScan $Version de un auto. Contestame acá, corto y en palabras simples. Separá lo que se leyó de lo que se cuenta del modelo en general, y si algo no se sabe, decilo.`r`n$(if ($t) { "Mi pregunta: $t`r`n" })`r`n$($Ses.Claude.Informe)"
    if (Set-Portapapeles $script:ClTodo) { [void](Open-Claude); Set-Texto $ui.txtClMasAviso $(if ($script:ClaudeDice) { $script:ClaudeDice } else { 'Copiado. Pegalo en Claude con Ctrl + V: esta vez te contesta allá.' }) } else { Set-Texto $ui.txtClMasAviso 'Windows no dejó copiar. Probá de nuevo.' }
})
$ui.btnClCual.Add_Click({ $v = $ui.spClCual.Visibility -ne 'Visible'; Set-Ver $ui.spClCual $v; if ($v) { $ui.txtClChat.Text = Get-Chat } })
$ui.btnClChat.Add_Click({ $r = Save-Chat $ui.txtClChat.Text; $ui.txtClCualAyuda.Text = $r; if ($r -like 'Guardado*') { $ui.txtClChat.Text = Get-Chat } })
# Para arrancar: preguntas que tienen sentido con lo que hay. Al tocar una se escribe, no se manda
function Update-IdeasClaude([bool]$Ver) {
    $rv = $script:Revision; $re = $script:Repaso; $con = [bool]($Ses.Obd -and $Ses.Obd.Conectado -and -not $Ses.Obd.EsRegistro)
    $l = @(if (-not $Ver) { } elseif (-not $rv) { '¿Qué miro antes de comprar un usado?'; '¿Cómo me doy cuenta si bajaron los km?' } else {
        if ($rv.Km.Resultado -eq 'nocoincide') { '¿Por qué no coinciden los km?' } elseif ($re -and $re.Cosas.Count) { '¿Qué es lo más importante?' }
        '¿Qué le pregunto al dueño?'; if ($con) { 'Buscá algo más en este auto' } else { '¿Qué hago revisar antes de comprarlo?' } })
    $k = $l -join '|'; if ($k -eq $script:ClIdeas) { return }; $script:ClIdeas = $k; $ui.spClIdeas.Children.Clear()
    foreach ($x in $l) { $b = New-Object System.Windows.Controls.Button; $b.Style = $Win.FindResource('BtnSm'); $b.Height = 30; $b.Margin = '0,0,8,8'; $b.Content = $x; $b.Add_Click({ param($s) $ui.txtClEscribir.Text = [string]$s.Content; $ui.txtClEscribir.CaretIndex = $ui.txtClEscribir.Text.Length; [void]$ui.txtClEscribir.Focus() }); [void]$ui.spClIdeas.Children.Add($b) }
}
function Update-Claude {
    $ch = $Ses.Claude; $st = $ch.Estado; $ve = Test-Claude
    if (-not [object]::ReferenceEquals($ch, $script:ClDe)) { $script:ClDe = $ch; $script:ClVuelta = -1; $script:ClVistos = $script:ClHabla = 0; $script:ClPidio = ''; $script:ClFui = $false; $script:ClAviso = '' }
    if (((Get-Date) - $script:ClMiro).TotalMilliseconds -ge 900) { $script:ClMiro = Get-Date; $ch.Ocupada = if ($script:Tarea) { [string]$script:Tarea.T.Paso } else { '' }; $ch.Mirando = Get-Mirando; Update-InformeClaude }
    # Se pasó a otro auto con la charla empezada: que quede anotado, para los dos
    $rv = $script:Revision; if ($rv) { $a = "$($rv.Auto.Titulo)|$(if ($rv.Vin.Length -ge 10) { $rv.Vin.Substring(0, 10) })"; if ($script:ClAuto -ne $a) { if ($script:ClAuto -and @($st.Charla).Count) { $st.Hablar('App', "Ahora es otro auto: $(Get-SobreClaude).") }; $script:ClAuto = $a } }
    # Lo nuevo de la charla. Con el panel escondido queda un punto en el botón
    if ($script:ClVuelta -ne $st.Vuelta) {
        $script:ClVuelta = $st.Vuelta; $c = @($st.Charla); $antes = $script:ClHabla; $script:ClHabla = @($c | Where-Object { $_.Quien -ne 'Vos' }).Count
        if ($st.Pide -and $c.Count -and $c[-1].Quien -eq 'Claude' -and $c[-1].Texto -eq $st.Pide) { $c = @($c | Select-Object -SkipLast 1) }      # la pregunta ya se ve en su cuadro
        $ui.icClCharla.ItemsSource = ConvertTo-Burbujas $c; $ui.svCl.UpdateLayout(); $ui.svCl.ScrollToEnd()
        if ($script:ClHabla -gt $antes -and -not $Prueba -and (-not $ve -or -not $Win.IsActive)) { [System.Media.SystemSounds]::Asterisk.Play() }
    }
    if ($ve) { $script:ClVistos = $script:ClHabla }; Set-Ver $ui.elClaudeBtn (-not $ve -and ($script:ClHabla -gt $script:ClVistos -or [bool]$st.Pide))
    if (-not $ve) { return }
    $sin = $st.SinLeer; $hay = [bool]@($st.Charla).Count; $pide = $st.Pide
    $e = if ($ch.Mal) { $Pal.BAD, $ch.Mal } elseif ($pide) { $Pal.ACC, 'Claude espera tu respuesta' } elseif ($ch.ConElAuto) { $Pal.LEE, 'Claude le está preguntando al auto' } elseif ($ch.Espera) { $Pal.WARN, 'Claude espera que la app termine' }
        elseif ($ch.Atento) { $Pal.OK, 'Claude está mirando' } elseif ($sin -and -not $ch.Vino) { $Pal.WARN, 'Falta mandarle el mensaje' } elseif ($ch.Vino) { $Pal.SOFT, 'Claude no está mirando ahora' } else { $Pal.SOFT, 'Escribile y te contesta acá' }
    if ($ui.txtClEstado.Text -ne $e[1]) { $ui.txtClEstado.Text = $e[1]; $ui.elClPunto.Fill = New-Pincel $e[0] }
    Set-Texto $ui.txtClSobre (Get-SobreClaude)
    Set-Texto $ui.txtClNada $(if ($hay) { '' } else { "Preguntale lo que quieras de lo que estás mirando$(if ($Ses.Obd -and -not $Ses.Obd.EsRegistro) { ', o pedile que pruebe algo más en el auto' }).`r`n`r`nLa primera vez se abre Claude con tu pregunta ya copiada: pegala ahí con Ctrl + V y mandala. Después la charla sigue acá." })
    Set-Texto $ui.txtClPie 'Claude ve lo que leyó la app, sin el chasis entero ni la patente. Solo lectura.'
    Update-IdeasClaude (-not $hay)
    # Hay algo escrito y Claude no está mirando: cómo seguir. La app no lo puede despertar
    $falta = [bool]($sin -and -not $ch.Atento -and -not $pide); Set-Ver $ui.cdClPaso $falta
    if ($falta) {
        Set-Texto $ui.txtClPaso $(if ($ch.Vino) { 'Claude no está mirando ahora' } else { 'Falta un paso' })
        Set-Texto $ui.txtClPasoPie $(if ($script:ClAviso) { $script:ClAviso } elseif ($ch.Vino) { 'Lo que escribiste quedó acá. Mandale el aviso en su chat y lo lee.' } else { 'Tu pregunta ya está copiada. En Claude apretá Ctrl + V y mandala. Después volvé acá: te contesta en esta charla.' })
        $b = if ($ch.Vino) { 'Copiar el aviso y abrir Claude' } else { 'Copiar de nuevo y abrir Claude' }; if ($ui.btnClAbrir.Content -ne $b) { $ui.btnClAbrir.Content = $b }
    }
    # Algo que Claude pide o pregunta
    Set-Ver $ui.cdClPide ([bool]$pide)
    if ($pide) {
        $ops = @($st.Opciones); $preg = $ops.Count -or $st.Libre; Set-Ver $ui.bdClDibujo (-not $preg -and [bool]$st.Dibujo); $script:ClDibujo.Poner($st.Dibujo, $st.Soltar)
        Set-Texto $ui.txtClPideQue $(if ($preg) { 'Claude te pregunta' } else { 'Claude te pide' }); Set-Texto $ui.txtClPide ($pide -replace ',?\s+y tocá «?Listo»?\.?$', '')
        Set-Texto $ui.txtClPidePie $(if ($st.Sola) { 'No hay que tocar nada: la app se da cuenta sola.' } elseif ($ops.Count) { 'Elegí una respuesta, o escribila abajo.' } elseif ($st.Libre) { 'Escribí la respuesta abajo.' } else { 'Cuando esté hecho, tocá «Listo».' })
        Set-Ver $ui.btnClListo (-not $st.Sola -and -not $preg); Set-Ver $ui.spClOpciones ($ops.Count -gt 0)
        if ((@($ui.spClOpciones.Children | ForEach-Object { $_.Content }) -join '|') -ne ($ops -join '|')) { $ui.spClOpciones.Children.Clear(); foreach ($o in $ops) { $b = New-Object System.Windows.Controls.Button; $b.Style = $Win.FindResource('BtnAcc'); $b.Content = $o; $b.Margin = '0,0,8,8'; $b.Add_Click({ param($s) $Ses.Claude.Estado.Contestar([string]$s.Content); Update-Claude }); [void]$ui.spClOpciones.Children.Add($b) } }
    }
    if ($script:ClPidio -ne $pide) { $script:ClPidio = $pide; $ui.svCl.UpdateLayout(); $ui.svCl.ScrollToEnd() }
    # Con el auto, o esperando para preguntarle
    $au = -not $pide -and ($ch.ConElAuto -or $ch.Espera); Set-Ver $ui.cdClAuto $au
    if ($au) {
        Set-Texto $ui.txtClAuto $(if ($ch.Espera) { 'Espera que la app termine' } else { 'Le está preguntando al auto' })
        Set-Texto $ui.txtClAutoPie $(if ($ch.Espera) { 'El adaptador hace una cosa por vez.' } elseif ($st.Haciendo) { "$($st.Haciendo) No apagues el contacto." } else { 'No apagues el contacto.' }); $ui.pbCl.Value = $ch.Porcentaje; Set-Ver $ui.pbCl (-not $ch.Espera)
    }
}
$RelojClaude = New-Object System.Windows.Threading.DispatcherTimer; $RelojClaude.Interval = [TimeSpan]::FromMilliseconds(300); $RelojClaude.Add_Tick({ if ($Ses.Claude.Abierta -or (Test-Claude)) { if (-not $Ses.Claude.Abierta -and -not $script:PuAbierta -and -not $Ses.Claude.Mal -and (Test-Claude)) { Open-Charla }; Update-Claude } }); $RelojClaude.Start()
$Win.Add_Closed({ $RelojClaude.Stop(); $Ses.CharlaCerrar(1500) })


# --- Fallas ---------------------------------------------------------------------------------------
# De la pieza al código: abre «Fallas» parado en ese
function Show-CodigoDeLaRevision([string]$Codigo) {
    if (-not $script:Revision) { return }
    Show-Pagina 'navErrores'
    Set-Codigos $script:Revision.Codigos
    foreach ($x in $ui.lstCodigos.Items) { if ($x.Codigo -eq $Codigo) { $ui.lstCodigos.SelectedItem = $x; $ui.lstCodigos.ScrollIntoView($x) } }
}
# El color de un código: si es de este auto, el mismo que tiene en el dibujo y en el informe. Si se buscó a mano no lleva color: qué tan importante es depende de cómo esté en el auto
$script:NivelesCodigos = $null
function Get-NivelCodigo($info, [bool]$DelAuto) { $x = ''; if ($DelAuto -and $script:NivelesCodigos -and $script:NivelesCodigos.TryGetValue($info.Codigo, [ref]$x)) { $x } else { 'dato' } }
function ConvertTo-FilaCodigo($info, [string]$sub, [bool]$DelAuto) {
    $cual = Get-NivelCodigo $info $DelAuto; $n = Get-Nivel $cual
    [pscustomobject]@{ DelAuto = $DelAuto; Nivel = $cual; Codigo = $info.Codigo; Titulo = $info.Titulo; Frase = $info.Frase; VerFrase = $(if ($info.Frase) { 'Visible' } else { 'Collapsed' }); Sub = $sub; Fondo = $n.Fondo; Tinta = $n.Tinta; Info = $info }
}
function Set-Codigos($codigos) {
    $script:CodigosLeidos = @($codigos)
    $rv = $script:Revision
    $deLaRevision = $rv -and [object]::ReferenceEquals($codigos, $rv.Codigos)
    # Cada código aparece una sola vez, con todos los lugares y las formas en que estaba guardado
    # Al volver a leer, lo que se relee es el motor: lo de frenos, caja y las otras sigue siendo lo de la revisión
    $lista = New-Object 'System.Collections.Generic.List[McKayCarScan.CodigoLeido]'; foreach ($c in $codigos) { if ($c) { $lista.Add($c) } }
    $juntos = if ($rv) { $rv.Juntos($lista) } else { $l = New-Object 'System.Collections.Generic.List[McKayCarScan.CodigoJunto]'; foreach ($c in $codigos) { [McKayCarScan.CodigoJunto]::Sumar($l, $c.Codigo, $c.Info, $c.Modulo, $c.Tipo, 0, '') }; $l }
    $script:NivelesCodigos = if ($rv) { [McKayCarScan.Piezas]::Niveles($rv, $lista) } else { $null }
    $filas = @(foreach ($c in $juntos) { $f = ConvertTo-FilaCodigo $c.Info "$($c.DondeTexto) · $($c.ComoTexto.ToLower())" $true; if ($c.Clases.Count) { $f.Titulo = $c.Titulo }; $f })
    $ui.lstCodigos.ItemsSource = $filas
    $ui.txtNavFallas.Text = if ($filas.Count) { "$($filas.Count)" } else { '' }; $ui.txtNavFallas.Foreground = New-Pincel $(if (@($filas | Where-Object { $_.Nivel -eq 'problema' }).Count) { $Pal.BAD } else { $Pal.WARN })
    $ui.btnErrDelAuto.Visibility = 'Collapsed'
    $ui.txtSinCodigos.Visibility = if ($filas.Count) { 'Collapsed' } else { 'Visible' }
    $ui.txtSinCodigos.Text = if ($Ses.Obd -or $rv) { $(if ($rv -and $rv.FaltaLeer.Count -and $deLaRevision) { "No se pudo leer: $($rv.FaltaLeer -join ', '). Que no aparezcan no quiere decir que el auto no los tenga." } else { 'El auto no informó fallas.' }) } else { "Conectá el adaptador y hacé una revisión, o buscá un código arriba (Ctrl$([char]160)K)." }; Update-ErrVacio
    $ui.txtErrSub.Text = if ($filas.Count) { "$($filas.Count) $(if ($filas.Count -eq 1) { 'falla' } else { 'fallas' }). Tocá una para ver qué es y qué decirle al mecánico." } else { 'Las fallas que guardaron las computadoras del auto, explicadas en criollo.' }
    # Primero se ven en el auto, cada uno en su lugar; al tocar uno, su explicación. Sin lugar para el auto, se abre el primero
    $script:CodigosDelAuto = [bool]($rv -and $filas.Count)
    if (-not $filas.Count) { Show-DetalleCodigo $null } elseif (-not $rv -or (Test-GarageChico)) { $ui.lstCodigos.SelectedIndex = 0 }
    if ($ui.navErrores.IsChecked) { Update-Garage }
}
$script:CodigosDelAuto = $false
$ui.btnErrEnAuto.Add_Click({ $ui.lstCodigos.SelectedIndex = -1 })
# Sin códigos para mostrar: una sola explicación en el medio, con su título
function Update-ErrVacio {
    $t = $ui.txtSinCodigos.Text; $vacio = $ui.txtSinCodigos.Visibility -eq 'Visible'
    $ui.ccErrVacio.Tag = if ($t -like 'El auto no informó*') { 'Sin fallas' } elseif ($t -like 'No se pud*') { 'Falta leer' } elseif ($t -like 'No encontré*') { 'Sin resultados' } else { 'Todavía no se leyó ningún auto' }
    $ui.ccErrVacio.Foreground = New-Pincel $(if ($ui.ccErrVacio.Tag -eq 'Sin fallas') { $Pal.OK } else { $Pal.INK })
    $ui.ccErrVacio.Visibility = if ($vacio) { 'Visible' } else { 'Collapsed' }; Set-DetalleErr
    $ui.btnErrConectar.Visibility = if ($Ses.Obd -or $ui.ccErrVacio.Tag -in 'Sin resultados', 'Sin fallas') { 'Collapsed' } else { 'Visible' }
}
# La explicación de un código tapa el auto; sin ninguno elegido, se ve el auto
function Set-DetalleErr {
    $ver = $ui.lstCodigos.SelectedItem -and $ui.txtSinCodigos.Visibility -ne 'Visible'
    $ui.svDetalle.Visibility = if ($ver) { 'Visible' } else { 'Collapsed' }; $ui.btnErrEnAuto.Visibility = if ($ver -and $script:CodigosDelAuto -and -not (Test-GarageChico)) { 'Visible' } else { 'Collapsed' }
    if ($ui.navErrores.IsChecked) { Update-Velo $false }
}
# Un dato corto con su punto de color
function New-Chip([string]$Texto, [string]$Tinta) {
    $s = New-Object System.Windows.Controls.StackPanel; $s.Orientation = 'Horizontal'; $s.Margin = '0,0,18,4'
    $e = New-Object System.Windows.Shapes.Ellipse; $e.Width = 7; $e.Height = 7; $e.Fill = New-Pincel $Tinta; $e.VerticalAlignment = 'Center'; $e.Margin = '0,1,7,0'
    $t = New-Object System.Windows.Controls.TextBlock; $t.Text = $Texto; $t.Foreground = New-Pincel $Pal.INK2; $t.FontSize = 13.5
    [void]$s.Children.Add($e); [void]$s.Children.Add($t); $s
}
# La pieza de la que habla un código: con lo que dijo este auto si es de la revisión; si se buscó suelto, esa parte prendida
function Get-PiezaDeCodigo($info, [bool]$DelAuto) {
    $rv = $script:Revision
    if ($rv -and $DelAuto) {
        if ($script:PiezasDelAuto.De -ne $rv) { $script:PiezasDelAuto = @{ De = $rv; Lista = @([McKayCarScan.Piezas]::Ver($rv)) } }
        $p = @($script:PiezasDelAuto.Lista | Where-Object { $_.HayImagen -and $_.Codigos -contains $info.Codigo })[0]
        if ($p) { return [McKayCarScan.Dibujos]::Pieza($p, 1) }
        # Es de este auto pero no se sabe qué parte es (de qué lado está el cilindro 1, qué motor tiene): no se dibuja otra
        if (@($script:PiezasDelAuto.Lista | Where-Object { $_.Codigos -contains $info.Codigo }).Count) { return $null }
    }
    $q = [McKayCarScan.Piezas]::DeCodigo($info.Codigo, $info.Familia)
    if (-not $q) { return $null }
    $img = switch ($q[0]) { 'motor' { 'motor-l4' } 'inyeccion' { 'inyeccion4' } default { $q[0] } }
    if ($q[0] -eq 'motor' -and $rv) { $m = [McKayCarScan.Piezas]::MotorDe($rv); if (-not $m) { return $null }; $img = $m }
    $nivel = if ((Get-NivelCodigo $info $DelAuto) -eq 'problema') { 'problema' } else { 'atencion' }
    $x = [McKayCarScan.Muestrario]::Buscar($img); if (-not $x) { return $null }
    $parte = if ($x.Partes.Count -eq 1) { $x.Partes[0].Id } else { $q[1] }
    if (-not @($x.Partes | Where-Object { $_.Id -eq $parte }).Count) { return $null }
    [McKayCarScan.AutoPorDentro]::PiezaSuelta($img, $parte, $nivel, 1, -not $DelAuto)
}
$script:PiezasDelAuto = @{ De = $null; Lista = @() }
# Con mucho lugar, la pieza va al medio y la explicación a la derecha
function Set-DisenoErrores {
    $w = $ui.pgErrores.ActualWidth; if ($w -lt 50) { return }
    $ui.colErrLista.Width = if ($w -lt 700) { '230' } elseif ($w -lt 1300) { '300' } else { '340' }
    $lado = $w -ge 1200 -and $ui.ccDetPieza.Content; $c = $ui.gdDetalle.ColumnDefinitions
    $c[0].Width = if ($lado) { '1.25*' } else { '*' }; $c[1].Width = if ($lado) { '*' } else { '0' }
    [System.Windows.Controls.Grid]::SetColumn($ui.spDetalle, $(if ($lado) { 1 } else { 0 })); [System.Windows.Controls.Grid]::SetRow($ui.spDetalle, $(if ($lado) { 0 } else { 1 }))
    $ui.spDetalle.Margin = if ($lado) { '24,0,0,0' } else { '0' }
    $ui.ccDetPieza.Height = if ($lado) { [Math]::Min(560, [Math]::Max(300, $ui.pgErrores.ActualHeight - 110)) } elseif ($w -lt 700) { 200 } else { 270 }
}
$ui.pgErrores.Add_SizeChanged({ Set-DisenoErrores })
function Show-DetalleCodigo($info, [bool]$DelAuto) {
    $ui.wpDetChips.Children.Clear()
    foreach ($x in 'lblDetCausas', 'lblDetSintomas', 'bxDetMecanico') { $ui[$x].Visibility = 'Collapsed' }
    $ui.txtDetCausas.Text = ''; $ui.txtDetSintomas.Text = ''; $ui.txtDetQueEs.Text = ''
    $ui.btnDetFicha.Visibility = if ($info) { 'Visible' } else { 'Collapsed' }
    $d = if ($info) { Get-PiezaDeCodigo $info $DelAuto } else { $null }; $ui.ccDetPieza.Content = $d; $ui.ccDetPieza.Visibility = if ($d) { 'Visible' } else { 'Collapsed' }; Set-DisenoErrores; $ui.svDetalle.ScrollToTop()
    if (-not $info) { $ui.txtDetFrase.Visibility = 'Collapsed'; $ui.txtDetCodigo.Text = ''; $ui.txtDetTitulo.Text = 'Elegí un código para ver qué es'; return }
    $fi = [McKayCarScan.Fichas]::DeCodigo($info.Codigo, $info.Familia)
    $ui.btnDetFicha.Tag = $fi.Id
    $ui.txtDetCodigo.Text = $info.Codigo
    $ui.txtDetTitulo.Text = $info.Titulo; $ui.txtDetFrase.Text = $info.Frase; $ui.txtDetFrase.Visibility = if ($info.Frase) { 'Visible' } else { 'Collapsed' }
    $nc = Get-NivelCodigo $info $DelAuto; $n = Get-Nivel $nc
    $txtGrav = switch ($nc) { 'problema' { 'Importante' } 'atencion' { 'Para revisar' } default { '' } }
    if ($txtGrav) { $ui.wpDetChips.Children.Add((New-Chip $txtGrav $n.Tinta)) | Out-Null }
    if ($info.ModoEmergencia) { $ui.wpDetChips.Children.Add((New-Chip 'Puede entrar en modo de emergencia' $Pal.SOFT)) | Out-Null }
    $sistema = switch ($info.Codigo[0]) { 'P' { 'Motor y caja' } 'C' { 'Chasis' } 'B' { 'Carrocería' } 'U' { 'Comunicación' } }
    $ui.wpDetChips.Children.Add((New-Chip $sistema $Pal.SOFT)) | Out-Null
    $ui.wpDetChips.Children.Add((New-Chip "Significado $($fi.CertezaTexto.ToLower())" $Pal.SOFT)) | Out-Null
    $ui.txtDetQueEs.Text = if ($info.QueEs) { $info.QueEs } else { 'Todavía no hay una explicación detallada para este código. El título dice qué parte del auto avisó la falla.' }
    if ($info.Causas.Count) { $ui.lblDetCausas.Visibility = 'Visible'; $ui.txtDetCausas.Text = (@($info.Causas) | ForEach-Object { "• $_" }) -join "`n" }
    if ($info.Sintomas.Count) { $ui.lblDetSintomas.Visibility = 'Visible'; $ui.txtDetSintomas.Text = (@($info.Sintomas) | ForEach-Object { "• $_" }) -join "`n" }
    if ($info.Mecanico) { $ui.bxDetMecanico.Visibility = 'Visible'; $ui.txtDetMecanico.Text = $info.Mecanico }
}
$ui.lstCodigos.Add_SelectionChanged({ $sel = $ui.lstCodigos.SelectedItem; if ($sel) { Show-DetalleCodigo $sel.Info $sel.DelAuto }; Set-DetalleErr })
$ui.btnErrDelAuto.Add_Click({ if ($script:Revision) { Set-Codigos $script:Revision.Codigos } })
$ui.btnLeerErrores.Add_Click({
    if (-not $Ses.Obd) { $ui.txtErrSub.Text = 'Primero tocá «Revisar el auto», en Inicio.'; return }
    Stop-Vivo
    Start-Tarea ($Ses.LeerCodigos()) $ui.txtErrSub $ui.pbErr {
        param($t)
        $rv = $script:Revision
        if ($t.Error) {
            # Lo que se leyó en la revisión no se pierde
            if ($rv) { Set-Codigos $rv.Codigos; $ui.txtErrSub.Text = "$($t.Error) Lo de abajo es de la revisión de las $($rv.Fecha.ToString('HH:mm'))."; return }
            Set-Codigos @(); $ui.txtSinCodigos.Text = 'No se pudieron leer las fallas.'; Update-ErrVacio; $ui.txtErrSub.Text = $t.Error; return
        }
        Set-Codigos $t.Resultado
        if ($rv) { $ui.txtErrSub.Text += " El motor se leyó recién; las otras computadoras, a las $($rv.Fecha.ToString('HH:mm'))." }
        if ($Ses.FaltoLeer) { $ui.txtErrSub.Text = "Ojo, no se pudo leer: $($Ses.FaltoLeer). Puede haber más fallas que estas." }
    }
})

# Buscador de códigos (barra de arriba, Ctrl K): anda sin el auto conectado
function Find-Codigo([string]$Texto) {
    $Texto = $Texto.Trim()
    if ($Texto.Length -lt 2) { return }
    Show-Pagina 'navErrores'
    $res = @([McKayCarScan.Sesion]::Buscar($Texto, 80))
    if ($Texto -match '^[PCBUpcbu][0-9A-Fa-f]{4}$' -and -not ($res | Where-Object { $_.Codigo -eq $Texto.ToUpper() })) { $deMarca = @([McKayCarScan.CodigosDb]::DeMarcas | Where-Object { $_.Codigo -eq $Texto.ToUpper() }); $res = @(if ($deMarca.Count) { $deMarca } else { @([McKayCarScan.CodigosDb]::Buscar($Texto.ToUpper())) }) + $res }
    $ui.lstCodigos.ItemsSource = @(foreach ($i in $res) { ConvertTo-FilaCodigo $i $(if ($i.Familia) { "Propio de la marca: $(@{ vw = 'Volkswagen, Audi, Seat'; ford = 'Ford'; toyota = 'Toyota'; gm = 'Chevrolet'; nissan = 'Nissan'; honda = 'Honda'; fiat = 'Fiat'; fiat50 = 'Fiat Palio, Siena y parecidos'; fca = 'Jeep, Dodge, Chrysler, Ram'; hyundai = 'Hyundai, Kia'; mercedes = 'Mercedes-Benz'; mitsubishi = 'Mitsubishi' }[$i.Familia])" } else { 'Resultado de la búsqueda' }) })
    $ui.txtSinCodigos.Visibility = if ($res.Count) { 'Collapsed' } else { 'Visible' }
    $ui.txtSinCodigos.Text = "No encontré códigos con «$Texto»."
    $ui.txtErrSub.Text = "Búsqueda: «$Texto» ($(if ($res.Count -eq 1) { '1 resultado' } elseif ([McKayCarScan.Sesion]::Encontrados -gt $res.Count) { "los primeros $($res.Count) de $([McKayCarScan.Sesion]::Encontrados)" } else { "$($res.Count) resultados" }))."
    $ui.btnErrDelAuto.Visibility = if ($script:Revision) { 'Visible' } else { 'Collapsed' }
    $script:CodigosDelAuto = $false; if ($res.Count) { $ui.lstCodigos.SelectedIndex = 0 } else { Show-DetalleCodigo $null }; Update-Garage
    Update-ErrVacio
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
    if (-not $script:TareaVivo) { $ui.btnVivo.IsEnabled = [bool]($o -and -not $script:Tarea) }
    if (-not $script:TareaVivo) { $ui.txtVivoVacio.Text = 'Conectá el adaptador para ver los datos en vivo.'; Update-PidsVivo }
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
    $ui.ccVivoVacio.Tag = if ($Ses.Obd) { 'Sin datos' } else { 'Sin conexión con el auto' }; $ui.btnVivoConectar.Visibility = if ($Ses.Obd) { 'Collapsed' } else { 'Visible' }
    if ($Ses.Obd -and -not $ver.Count) { $ui.txtVivoVacio.Text = if ($script:GrupoVivo -eq 'mezcla') { 'Este auto no informa la mezcla (en los diésel es normal).' } else { 'Este auto no informa estos datos.' } }
}
# Una fila por dato: el valor grande, si está normal, raro o mal (y por qué), y la línea sobre la franja normal
function New-Tiles($Ver) {
    $ui.ugVivo.Children.Clear()
    $script:Tiles = @{}
    # Los cuatro importantes van en una fila abajo del auto: sin el porqué, que se lee al lado del auto
    $fila4 = Test-VivoEnFila; $script:VivoEnFila = $fila4
    $ui.ugVivo.Minimo = $(if ($fila4) { 150 } else { 330 }); $ui.ugVivo.Maximo = $(if ($fila4) { 4 } else { 12 }); $ui.ugVivo.Aire = $(if ($fila4) { 22 } else { 30 })
    foreach ($idPid in $Ver) {
        $marco = New-Object System.Windows.Controls.Border; $marco.BorderBrush = New-Pincel $Pal.LINE; $marco.BorderThickness = '0,1,0,0'; $marco.Padding = '0,12,0,12'
        $sp = New-Object System.Windows.Controls.StackPanel
        $dk = New-Object System.Windows.Controls.DockPanel
        $chipT = New-Object System.Windows.Controls.TextBlock; $chipT.FontSize = 14; $chipT.FontWeight = 'SemiBold'; $chipT.Visibility = 'Collapsed'; $chipT.Margin = '10,0,0,0'
        [System.Windows.Controls.DockPanel]::SetDock($chipT, 'Right')
        $t1 = New-Object System.Windows.Controls.TextBlock; $t1.Text = [McKayCarScan.Vivo]::Nombre($idPid); $t1.FontSize = 15; $t1.FontWeight = 'SemiBold'; $t1.TextTrimming = 'CharacterEllipsis'
        [void]$dk.Children.Add($chipT); [void]$dk.Children.Add($t1)
        $fila = New-Object System.Windows.Controls.Grid; $fila.Margin = '0,4,0,0'
        foreach ($a in '126', '*') { $cd = New-Object System.Windows.Controls.ColumnDefinition; $cd.Width = $a; $fila.ColumnDefinitions.Add($cd) }
        $num = New-Object System.Windows.Controls.StackPanel; $num.Orientation = 'Horizontal'; $num.VerticalAlignment = 'Center'
        $t2 = New-Object System.Windows.Controls.TextBlock; $t2.Text = '—'; $t2.Style = $Win.FindResource('Num'); $t2.FontSize = 31
        $t3 = New-Object System.Windows.Controls.TextBlock; $t3.Text = ''; $t3.FontSize = 14; $t3.Foreground = New-Pincel $Pal.MUTE; $t3.Margin = '6,0,0,5'; $t3.VerticalAlignment = 'Bottom'
        [void]$num.Children.Add($t2); [void]$num.Children.Add($t3)
        $caja = New-Object System.Windows.Controls.Viewbox; $caja.StretchDirection = 'DownOnly'; $caja.HorizontalAlignment = 'Left'; $caja.Child = $num; $caja.Margin = '0,0,10,0'
        $gr = New-Object McKayCarScan.GraficoBanda; $gr.Height = 66; [System.Windows.Controls.Grid]::SetColumn($gr, 1)
        [void]$fila.Children.Add($caja); [void]$fila.Children.Add($gr)
        $t4 = New-Object System.Windows.Controls.TextBlock; $t4.FontSize = 13.5; $t4.Foreground = New-Pincel $Pal.MUTE; $t4.Margin = '0,5,0,0'; $t4.TextWrapping = 'Wrap'; $t4.Text = 'Tocá «Empezar» para verlo.'
        foreach ($x in $dk, $fila, $t4) { [void]$sp.Children.Add($x) }
        if ($fila4) {
            $marco.Padding = '0,10,0,4'; $t1.FontSize = 14; $t1.FontWeight = 'Normal'; $t1.Text = $t1.Text.Replace('Mezcla: corrección', 'Mezcla'); $t1.Foreground = New-Pincel $Pal.MUTE; $t2.FontSize = 26; $t4.Visibility = 'Collapsed'; $gr.Height = 42; $fila.Margin = '0'
            $fila.ColumnDefinitions.Clear(); [void]$fila.Children.Remove($gr); [void]$sp.Children.Insert(2, $gr); $gr.Margin = '0,6,0,0'
        }
        $marco.Child = $sp
        [void]$ui.ugVivo.Children.Add($marco)
        $script:Tiles[$idPid] = @{ Valor = $t2; Unidad = $t3; Grafico = $gr; Motivo = $t4; Chip = $chipT; ChipT = $chipT; Nivel = 'info'; Nombre = [McKayCarScan.Vivo]::Nombre($idPid) }
    }
    $script:VivoOrden = @($Ver); $script:VivoPiezaDe = '-'
    Set-AltoVivo; Set-ColumnasVivo; Show-PiezaVivo
    if ($ui.navVivo.IsChecked) { Update-Velo $false }
}
# Al lado de los datos, la pieza de la que hablan. Se prende la del dato que está peor; con «Todo» no hay lugar ni una sola pieza que los represente
function Set-ColumnasVivo {
    $w = $ui.gdVivo.ActualWidth; if ($w -lt 50) { return }
    $con = $w -ge 860 -and $script:GrupoVivo -ne 'todo' -and $script:Tiles.Count -and -not $script:VivoEnFila
    $ui.colVivoPieza.Width = if ($con) { "$([Math]::Floor($w * 0.46))" } else { '0' }
    $ui.ccVivoPieza.Visibility = if ($con) { 'Visible' } else { 'Collapsed' }
    $ui.ccVivoPieza.Height = [Math]::Max(260, [Math]::Min(560, $w * 0.46 * 0.72))
}
function Show-PiezaVivo {
    if ($ui.ccVivoPieza.Visibility -ne 'Visible') { return }
    $peso = @{ problema = 3; atencion = 2; dato = 1; ok = 1; info = 0 }; $elegido = $null
    foreach ($k in $script:VivoOrden) {
        $q = [McKayCarScan.AutoPorDentro]::DeDato($k, $script:Revision); if (-not $q) { continue }
        $n = [string]$script:Tiles[$k].Nivel; if (-not $peso.ContainsKey($n)) { $n = 'info' }
        if (-not $elegido -or $peso[$n] -gt $peso[$elegido[2]] -or ($peso[$n] -eq $peso[$elegido[2]] -and $q[1] -and -not $elegido[1])) { $elegido = @($q[0], $q[1], $n) }
    }
    $firma = if ($elegido) { $elegido -join '|' } else { '' }
    if ($firma -eq $script:VivoPiezaDe) { return }
    $script:VivoPiezaDe = $firma
    $ui.ccVivoPieza.Content = if ($elegido) { [McKayCarScan.AutoPorDentro]::PiezaSuelta($elegido[0], $elegido[1], $elegido[2], 1) } else { $null }
}
# «Lo importante» con un auto en el garage: los datos abajo y el auto en el medio
$script:VivoEnFila = $false
function Test-VivoEnFila { $script:GrupoVivo -eq 'importante' -and -not (Test-GarageChico) -and $ui.gdPaginas.ActualWidth -ge 740 -and $ui.gdPaginas.ActualHeight -ge 520 }
function Set-AltoVivo {
    if ($script:Tiles.Count -and $script:VivoEnFila -ne (Test-VivoEnFila)) { New-Tiles $script:VivoOrden }
    $ui.spVivoCab.MinHeight = if ($script:VivoEnFila -and $script:Tiles.Count) { $ui.gdPaginas.ActualHeight - 26 - 156 } else { 0 }
    Update-NotaVivo
}
function Update-NotaVivo {
    $q = $null; $peso = @{ problema = 3; atencion = 2; info = 1; dato = 0 }
    if ($script:VivoEnFila) { foreach ($k in $script:VivoOrden) { $t = $script:Tiles[$k]; if ($t.Valor.Text -eq '—' -or -not $t.Motivo.Text) { continue }; if (-not $q -or $peso[[string]$t.Nivel] -gt $peso[[string]$q.Nivel]) { $q = $t } } }
    $nada = $script:VivoEnFila -and $script:Tiles.Count -and -not @($script:VivoOrden | Where-Object { $script:Tiles[$_].Valor.Text -ne '—' }).Count
    if ($q -and $q.Nivel -eq 'dato') { $q = $null }
    if ($nada) { $ui.ruVivoNota.Text = ''; $ui.ruVivoPorque.Text = if ($script:TareaVivo) { 'Esperando los datos...' } else { 'Tocá «Empezar» para verlos.' }; $ui.txtVivoNota.Visibility = 'Visible'; return }
    if ($q) { $ui.ruVivoNota.Text = "$($q.Nombre). "; $ui.ruVivoNota.Foreground = New-Pincel $(if ($q.Nivel -in 'problema', 'atencion') { (Get-Nivel $q.Nivel).Tinta } else { $Pal.INK }); $ui.ruVivoPorque.Text = $q.Motivo.Text }
    $ui.txtVivoNota.Visibility = if ($q) { 'Visible' } else { 'Collapsed' }
}
$script:VivoOrden = @(); $script:VivoPiezaDe = '-'
$ui.gdVivo.Add_SizeChanged({ param($s, $e) if ($e.WidthChanged) { Set-ColumnasVivo; Show-PiezaVivo } })
function Update-Vivo {
    $leyendo = [bool]($script:TareaVivo)
    $ctx = $Ses.Contexto()
    foreach ($idPid in @($script:Tiles.Keys)) {
        $tl = $script:Tiles[$idPid]
        $v = $Ses.ValorDe($idPid)
        if ($Ses.SinDato($idPid, $leyendo)) { $tl.Valor.Text = '—'; $tl.Unidad.Text = 'sin datos'; $tl.Valor.Foreground = New-Pincel $Pal.MUTE; $tl.Chip.Visibility = 'Collapsed'; $tl.Nivel = 'info'; $tl.Motivo.Text = 'El auto dejó de mandarlo.'; continue }
        if (-not $v) { if ($leyendo) { $tl.Motivo.Text = 'Esperando el dato...' }; continue }
        $esp = $v.Texto.LastIndexOf(' ')
        if ($esp -gt 0) { $tl.Valor.Text = $v.Texto.Substring(0, $esp); $tl.Unidad.Text = $v.Texto.Substring($esp + 1) } else { $tl.Valor.Text = $v.Texto; $tl.Unidad.Text = '' }
        $h = $Ses.HistoriaDe($idPid)
        $e = [McKayCarScan.Vivo]::Juzgar($idPid, $v.Valor, $h, $ctx)
        $n = Get-Nivel $e.Nivel
        if ($e.Sin) { $tl.Valor.Text = '—'; $tl.Unidad.Text = ''; $h.Clear() }      # con el motor apagado, ese número no dice nada
        $tl.Valor.Foreground = New-Pincel $(if ($e.Nivel -in 'problema', 'atencion') { $n.Tinta } else { $Pal.INK })
        $tl.Chip.Visibility = if ($e.Palabra) { 'Visible' } else { 'Collapsed' }
        $tl.Nivel = $e.Nivel; $tl.ChipT.Text = $e.Palabra; $tl.ChipT.Foreground = New-Pincel $n.Tinta
        $tl.Motivo.Text = $e.Motivo; $tl.Motivo.Foreground = New-Pincel $(if ($e.Nivel -in 'problema', 'atencion') { $Pal.INK2 } else { $Pal.MUTE })
        $min = 0.0; $max = 0.0; [McKayCarScan.Vivo]::Eje($idPid, [ref]$min, [ref]$max)
        $tl.Grafico.Poner($h, $min, $max, $e)
    }
    Update-NotaVivo; Show-PiezaVivo
}
$RelojVivo = New-Object System.Windows.Threading.DispatcherTimer
$RelojVivo.Interval = [TimeSpan]::FromMilliseconds(400)
$RelojVivo.Add_Tick({
    if ($script:TareaVivo -and $script:TareaVivo.Terminada -and $script:TareaVivo.Error) { $ui.txtVivoVacio.Text = $script:TareaVivo.Error; $ui.txtVivoVacio.Visibility = 'Visible'; $Ses.MarcarPerdido(); Update-Vivo; Stop-Vivo; return }
    Update-Vivo
})
function Stop-Vivo {
    if ($script:TareaVivo) { $script:TareaVivo.Cancelada = $true; $script:TareaVivo.Esperar(3000); $script:TareaVivo = $null }
    $RelojVivo.Stop()
    $ui.txtVivoBtn.Text = 'Empezar'; $ui.txtVivoIco.Text = [string][char]0xE768; Update-Logo
}
$ui.btnVivo.Add_Click({
    if ($script:TareaVivo) { Stop-Vivo; return }
    if (-not $Ses.Obd) { return }
    Update-PidsVivo
    $script:TareaVivo = $Ses.EnVivoIniciar()
    $RelojVivo.Start()
    $ui.txtVivoBtn.Text = 'Pausar'; $ui.txtVivoIco.Text = [string][char]0xE769; Update-Logo
})

# Batería al arrancar: mide la tensión seguido mientras la persona le da arranque
$InstruccionesBateria = 'Con el motor apagado y el contacto puesto, tocá «Empezar la prueba». Cuando la app te avise, dale arranque y dejalo en marcha. Si está frío, mejor: es cuando más se le exige.'
$GraficoBateria = New-Object McKayCarScan.GraficoArranque
# «Datos en vivo» tiene dos vistas: los datos y la prueba de la batería
function Set-VistaVivo {
    $bat = $ui.bxBateria.Visibility -eq 'Visible'
    foreach ($x in 'spVivoCab', 'gdVivo') { $ui[$x].Visibility = if ($bat) { 'Collapsed' } else { 'Visible' } }
    Set-AltoVivo
    if ($ui.navVivo.IsChecked) { Update-Velo $false }
}
# Arriba del título, en ámbar: que se vea que no es un auto enchufado
function Set-Marca([string]$Donde, [string]$Texto) { $ui[$Donde].Text = $Texto; $ui[$Donde].Visibility = if ($Texto) { 'Visible' } else { 'Collapsed' } }
function Show-PiezaBateria([string]$N) { if ($script:BatPiezaDe -ne $N) { $script:BatPiezaDe = $N; $ui.ccBatPieza.Content = [McKayCarScan.AutoPorDentro]::PiezaSuelta('bateria', 'todo', $N, 1) } }
$script:BatPiezaDe = '-'
$ui.ccBateria.Content = $GraficoBateria
function Set-LugarBateria {
    $hay = $ui.ccBateria.Visibility -eq 'Visible' -or $ui.ugBateria.Visibility -eq 'Visible'
    $ui.spBatDatos.Visibility = if ($hay) { 'Visible' } else { 'Collapsed' }; $ui.rjBateria.Maximo = if ($hay) { 2 } else { 1 }; $ui.ccBatPieza.Height = if ($hay) { 300 } else { 380 }
}
function Reset-Bateria {
    $ui.bxBateria.Visibility = 'Collapsed'
    $ui.txtBatTitulo.Text = 'Batería al arrancar'; $ui.txtBatTitulo.Foreground = New-Pincel $Pal.INK; Set-Marca 'txtBatMarca' ''
    $ui.txtBatTexto.Text = $InstruccionesBateria; $ui.txtBatCerteza.Visibility = 'Collapsed'
    foreach ($x in 'txtBatPaso', 'pbBateria', 'ccBateria', 'ugBateria', 'btnBatFicha') { $ui[$x].Visibility = 'Collapsed' }
    $ui.btnBatEmpezar.Content = 'Empezar la prueba'
    Show-PiezaBateria 'info'; Set-LugarBateria; Set-VistaVivo
}
Reset-Bateria
$ui.btnBateria.Add_Click({ $ui.bxBateria.Visibility = 'Visible'; Set-VistaVivo; $ui.svVivo.ScrollToTop() })
$ui.btnBatCerrar.Add_Click({ if ($script:Tarea -and $script:Tarea.Bateria) { $script:Tarea.T.Cancelada = $true }; $ui.bxBateria.Visibility = 'Collapsed'; Set-VistaVivo })
function Show-BateriaMidiendo($T) {
    $ya = $T.Paso -like '¡Ahora!*'
    $ui.txtBatPaso.Foreground = New-Pincel $(if ($ya) { $Pal.WARN } else { $Pal.INK })
    $p = $Ses.BateriaMidiendo
    if ($p) { $GraficoBateria.Poner($p); $ui.ccBateria.Visibility = 'Visible'; Set-LugarBateria }
}
function Show-Bateria($p) {
    $n = Get-Nivel $p.Nivel
    Set-Marca 'txtBatMarca' $(if ($p.EsVirtual) { 'Prueba con auto virtual' } else { '' }); $ui.txtBatTitulo.Text = Join-Unidad $p.Titulo; $ui.txtBatTitulo.Foreground = New-Pincel $Pal.INK
    Show-PiezaBateria $(if ($p.Nivel -eq 'dato') { 'info' } else { $p.Nivel })
    $ui.txtBatTexto.Text = $p.Detalle; $ui.txtBatCerteza.Text = "$([McKayCarScan.Certezas]::Texto($p.Certeza)): $($p.Porque)"; $ui.txtBatCerteza.Visibility = 'Visible'
    $GraficoBateria.Poner($p)
    $ui.ccBateria.Visibility = if ($p.Puntos.Count -ge 2) { 'Visible' } else { 'Collapsed' }
    $v = { param($x) if ([double]::IsNaN($x)) { '—' } else { "$($x.ToString('N1', $es)) V" } }
    $ui.txtBatAntes.Text = & $v $p.Reposo; $ui.txtBatAbajo.Text = & $v $p.Sostenida; $ui.txtBatDespues.Text = & $v $p.Despues
    $ui.txtBatAbajo.Foreground = New-Pincel $(if ($p.Nivel -in 'info', 'dato') { $Pal.INK } else { $n.Tinta })
    $ui.ugBateria.Visibility = 'Visible'; $ui.btnBatFicha.Visibility = 'Visible'; $ui.btnBatEmpezar.Content = 'Repetir la prueba'; Set-LugarBateria
}
$ui.btnBatEmpezar.Add_Click({
    if ($script:Tarea -and $script:Tarea.Bateria) { $script:Tarea.T.Cancelada = $true; $ui.btnBatEmpezar.IsEnabled = $false; return }
    if ($script:Tarea) { return }
    if (-not $Ses.Obd) { $ui.txtBatTexto.Text = 'Primero tocá «Revisar el auto», en Inicio.'; return }
    Stop-Vivo
    Reset-Bateria; $ui.bxBateria.Visibility = 'Visible'; Set-VistaVivo; $ui.txtBatPaso.Visibility = 'Visible'; $GraficoBateria.Poner($null)
    Start-Tarea ($Ses.ProbarBateria()) $ui.txtBatPaso $ui.pbBateria {
        param($t)
        $ui.txtBatPaso.Visibility = 'Collapsed'; $ui.btnBatEmpezar.Content = 'Empezar la prueba'
        if ($t.Error) { $ui.txtBatTexto.Text = $t.Error; $ui.ccBateria.Visibility = 'Collapsed'; Set-LugarBateria; return }
        if (-not $t.Resultado) { $ui.txtBatTexto.Text = "Prueba cancelada. $InstruccionesBateria"; $ui.ccBateria.Visibility = 'Collapsed'; Set-LugarBateria; return }
        Show-Bateria $t.Resultado
        if ($Ses.Ultima) { Show-Revision $Ses.Ultima }
    }
    $script:Tarea.Bateria = $true
    $ui.btnBatEmpezar.Content = 'Cancelar'; $ui.btnBatEmpezar.IsEnabled = $true
})

# --- Ficha del auto -----------------------------------------------------------------------------------------
function Update-Ficha($rv) {
    $na = 'El auto no lo informa'
    function Num($v, $u) { if ([double]::IsNaN($v)) { 'El auto no lo informa' } else { $v.ToString('N0', $es) + $u } }
    # De: quién lo dijo. No es lo mismo que lo diga el auto, que lo hayas anotado o que salga de la lista de la app
    function Dato($n, $v, $de = '') { [pscustomobject]@{ Nombre = $n; Valor = $v; De = $de; VerDe = $(if ($de) { 'Visible' } else { 'Collapsed' }) } }
    $a = $rv.Auto; $delChasis = if (-not $rv.Vin) { '' } elseif ($rv.VinEscrito) { 'Lo anotaste vos' } elseif ($rv.VinDe) { "Lo dijo el auto, en $($rv.VinDe)" } else { 'Lo dijo el auto' }
    $posibles = @(if ($a.Motor) { $a.Motor } else { $a.MotoresPosibles }); $dudan = @($posibles | Where-Object { $_ -and [McKayCarScan.Modelos]::SinConfirmar($a.MarcaCorta, $a.Modelo, $_) })
    $deMotor = if ($a.MotorComo) { "Lo dice el auto, $($a.MotorComo)" } elseif ($a.Motor -and $a.Como -like 'elegido por vos*') { 'Lo elegiste vos' } elseif ($posibles.Count) { "De la lista de la app$(if ($dudan.Count -eq $posibles.Count) { ', sin confirmar' } elseif ($dudan.Count) { ', y alguno sin confirmar' })" } elseif ($a.Cilindros) { 'Lo dijo el motor' } else { '' }
    $ui.icFicha.ItemsSource = @(
        if ($rv.Patente) { Dato 'Patente' $rv.Patente 'La anotaste vos' }
        Dato 'Número de chasis' $(if ($rv.Vin) { $rv.Vin } else { $na }) $delChasis
        Dato 'Año del modelo' $(if ($rv.AnioModelo) { $rv.AnioModelo } else { $na }) $(if ($rv.AnioModelo -and $rv.Vin) { 'Sale del chasis. La cédula puede decir otro' } else { '' })
        Dato 'Fabricado por' $(if ($rv.Marca) { $rv.Marca } else { 'No se sabe' }) $(if ($rv.Marca -and $rv.Vin) { 'Sale del chasis' } else { '' })
        Dato 'Motor' $(if ($a.Motor) { $a.Motor } elseif ($a.MotoresPosibles.Count) { "Puede ser $(Join-Motores @($a.MotoresPosibles) "`no " "`n")" -replace "`n(nafta|diésel) · ", "`n" } elseif ($a.Cilindros) { "$($a.Cilindros) cilindros" } else { 'No se sabe' }) $deMotor
        Dato 'Combustible' $(if ($rv.Combustible) { $rv.Combustible } else { $na }) $(if ($rv.Combustible) { 'Lo dijo el auto' } else { '' })
    )
    $ui.icTecnico.ItemsSource = @(
        Dato 'Modelo' $(if ($a.Reconocido) { "$($a.Marca) $($a.Modelo) ($($a.Como.Replace('por el VIN (probable)', 'por el número de chasis, sin seguridad').Replace('por el VIN', 'por el número de chasis')))" } else { 'Sin reconocer' })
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
    $ui.txtModo06.Text = if ($rv.Modo06.Count) { "Lo que midió la computadora en sus pruebas ($($rv.Modo06.Count)). Muestra fallas antes de que aparezca un código, aunque hayan borrado las fallas." } else { 'Este auto no informa los autochequeos detallados (es normal en autos viejos o por K-line).' }
    $ui.icMonitores.ItemsSource = @(if ($rv.Monitores) {
        foreach ($m in $rv.Monitores.Lista) {
            $n = if ($m.Completo) { $Nivel.ok } else { $Nivel.atencion }
            [pscustomobject]@{ Nombre = $m.Nombre; Estado = $(if ($m.Completo) { 'Completo' } else { 'Sin terminar' }); Icono = $n.Icono; Tinta = $n.Tinta }
        }
    })
}

$ui.btnTecnico.Add_Click({ Set-Detalle ($ui.spTecnico.Visibility -eq 'Collapsed') })
# --- Historial ----------------------------------------------------------------------------------------------
$script:BorrarDe = ''; $script:HistAuto = ''; $script:HistPar = $null      # el auto del que se ven sus lecturas, y los dos que pueden ser el mismo
$SinLectura = 'De este auto se guardó solo el informe: es de antes de la versión 0.15.8'
# Lo que se puede hacer con cada auto guardado: verlo de nuevo, sacar el archivo para mandar o borrarlo
function Invoke-Biblioteca([string]$Que, [string]$Archivo) {
    $e = @([McKayCarScan.Historial]::Leer() | Where-Object { $_.Archivo -eq $Archivo })[0]
    $ui.txtHistAviso.Visibility = 'Collapsed'; $aviso = ''; $script:BorrarDe = ''
    switch ($Que) {
        'ver' { if ($e) { Open-Biblioteca $e }; return }
        'final' { if ($e) { $script:IrAlFinal = $true; Open-Biblioteca $e }; return }
        'claude' { if ($e) { Open-Biblioteca $e; Show-Claude }; return }
        'mandar' {
            if (-not $e) { break }
            try { $f = [McKayCarScan.Historial]::ParaMandar($e, $script:CarpetaRegistros); $aviso = "Está en $([McKayCarScan.Lecturas]::Donde): $([IO.Path]::GetFileName($f))"; if (-not $Prueba) { Start-Process explorer.exe "/select,`"$f`"" } }
            catch { $m = $_.Exception; while ($m.InnerException) { $m = $m.InnerException }; $aviso = "No se pudo: $($m.Message)" }
        }
        'borrar' { $script:BorrarDe = $Archivo }
        'lista' { $script:HistAuto = $Archivo; $ui.cdHist.ScrollToTop() }
        'copia' {      # puede ser otro del mismo modelo: decide la persona, una sola vez
            $a = [McKayCarScan.HistorialPorAuto]::De([McKayCarScan.HistorialPorAuto]::Agrupar([McKayCarScan.Historial]::Leer()), $Archivo); if (-not $a) { break }
            $duda = $null; if ([McKayCarScan.AutosCopiados]::DelHistorial($a, $null, [ref]$duda) -or -not $duda) { break }
            $script:HistCopia = @{ Auto = $a; Copia = $duda }; $script:HistAuto = ''; $ui.tabHistAutos.IsChecked = $true; Show-Pagina 'navHistorial'; $ui.cdHist.ScrollToTop()
        }
        'sacar' { try { [McKayCarScan.HistorialPorAuto]::Separar($Archivo); $aviso = 'Listo, quedó aparte.' } catch { $aviso = 'No se pudo separar.' } }
        'si' { try { if ([McKayCarScan.Historial]::Borrar($Archivo)) { $aviso = 'Se borró del historial. En la Memoria sigue.' } } catch { $aviso = 'No se pudo borrar: cerrá el informe si lo tenés abierto y probá de nuevo.' } }
    }
    if ($aviso) { $ui.txtHistAviso.Text = $aviso; $ui.txtHistAviso.Foreground = New-Pincel $(if ($aviso -like 'No se pudo*') { $Pal.BAD } else { $Pal.OK }); $ui.txtHistAviso.Visibility = 'Visible' }
    Update-Historial; Update-Ultimos
}
function Open-Biblioteca($e) {
    if ($script:Tarea -or -not $e.HayLectura) { return }
    Stop-Vivo; $ui.bxConError.Visibility = 'Collapsed'
    $Ses.Biblioteca = $e
    # Lo que se había anotado de ese auto vuelve a los casilleros
    foreach ($x in @('txtPatente', $e.Patente), @('txtKm', $e.KmTablero), @('txtNotas', $e.Notas), @('cbUsa', $e.Usa)) { Set-Casillero $x[0] $x[1]; $script:Editado[$x[0]] = $true }
    Show-Pagina 'navInicio'
    Start-Conexion 'registro' $e.Lectura
}
function ConvertTo-FilaHistorial($e) {
    $n = Get-Nivel $e.Resultado
    # Las revisiones de versiones anteriores no guardaban la imagen: se busca por la marca
    $img = [McKayCarScan.Imagenes]::DelHistorial($e.Imagen, $e.Modelo)
    $nombre = if ($e.Modelo) { $e.Modelo } elseif ($e.Marca) { "$($e.Marca) $($e.Anio)".Trim() } else { "Auto sin identificar $(if ($e.Anio) { "($($e.Anio))" })".Trim() }
    $tit = (@($(if ($e.Tipo -eq 'manejo') { 'Prueba de manejo' }), $nombre, $e.Patente) | Where-Object { $_ }) -join ' · '
    $km = if ($e.Km) { "$(([double]$e.Km).ToString('N0', $es)) km$(switch ($e.KmResultado) { 'nocoincide' { ', no coinciden' } 'coincide' { ', coinciden' } 'parecidos' { ', parecidos en otra computadora' } 'revisar' { ', para revisar' } })" }
    $fallas = if ($e.Tipo -eq 'manejo') { $null } elseif ($e.Codigos -eq 0) { 'Sin fallas' } elseif ($e.Codigos -eq 1) { '1 falla' } else { "$($e.Codigos) fallas" }
    $manejo = $e.Tipo -eq 'manejo'; $hoy = (Get-Date).Date; $hora = $e.Fecha.ToString('HH:mm')
    $cuando = if ($e.Fecha.Date -eq $hoy) { "Hoy, $hora" } elseif ($e.Fecha.Date -eq $hoy.AddDays(-1)) { "Ayer, $hora" } elseif ($e.Fecha.Year -eq $hoy.Year) { $e.Fecha.ToString('dd/MM') + ", $hora" } else { $e.Fecha.ToString('dd/MM/yyyy') }
    $salio = if ($manejo) { 'Prueba de manejo' } elseif ($e.Codigos) { $fallas } else { switch ($e.Resultado) { 'problema' { 'Tiene problemas' } 'atencion' { 'Para revisar' } 'ok' { if ($e.Completo) { 'Sin fallas' } else { 'Sin fallas en lo leído' } } default { 'No se sabe' } } }
    # Verde solo si se miró todo. Las de antes de la 0.29 decían «No se encontraron problemas» aunque faltara el motor prendido
    if (-not $manejo -and $e.Resultado -eq 'ok') { $n = Get-Nivel $(if ($e.Completo) { 'ok' } else { 'info' }) }
    $jk = switch ($e.KmResultado) { 'coincide' { 'coinciden' } 'parecidos' { 'parecidos' } 'nocoincide' { 'no coinciden' } 'revisar' { 'para revisar' } default { '' } }
    $kmc = if ($manejo) { '' } elseif ($e.Km) { "$(([double]$e.Km).ToString('N0', $es))$(if ($jk) { " · $jk" })" } else { 'no se pudieron leer' }
    [pscustomobject]@{ Nombre = $nombre; Patente = "$($e.Patente)"; Cuando = $(if ($e.EsRegistro) { "$cuando · guardada" } else { $cuando }); Salio = $salio; KmEtq = $(if ($kmc) { 'Km: ' } else { '' }); KmCorto = $kmc; KmTinta = $(switch ($e.KmResultado) { 'nocoincide' { $Pal.BAD } 'revisar' { $Pal.WARN } default { if ($e.Km) { $Pal.INK2 } else { $Pal.MUTE } } })
        Titulo = $(if ($tit) { $tit } else { 'Auto sin identificar' }); Resultado = $e.ResultadoTexto.Split(':')[0]; Corto = $(switch ($e.Resultado) { 'problema' { 'Tiene problemas' } 'atencion' { 'Para revisar' } 'ok' { 'Sin problemas' } default { 'No se sabe' } })
        Fallas = (@($fallas, $(if ($e.EsRegistro) { 'lectura guardada' })) | Where-Object { $_ }) -join ', '; Km = $km; FechaTexto = $e.FechaTexto; Archivo = $e.Archivo; Abrir = "informe|$($e.Archivo)"; Ver = $(if ($e.HayLectura) { "bib|ver|$($e.Archivo)" } else { "informe|$($e.Archivo)" }); Claude = "bib|claude|$($e.Archivo)"; Final = "bib|final|$($e.Archivo)"; Lista = ''; ListaTexto = ''; VerLista = 'Collapsed'; VecesTexto = ''; VecesCorto = ''; Usar = ''; VerUsar = 'Collapsed'; AyudaUsar = $null; VerTexto = $(if ($e.HayLectura) { 'Ver informe' } else { 'Abrir la hoja' }); VerUna = 'Visible'; VerMandar = $(if ($e.HayLectura) { 'Visible' } else { 'Collapsed' }); Sacar = "bib|sacar|$($e.Archivo)"; VerSacar = 'Collapsed'; Mandar = "bib|mandar|$($e.Archivo)"; Borrar = "bib|borrar|$($e.Archivo)"; BorrarSi = "bib|si|$($e.Archivo)"
        HayLectura = $e.HayLectura; VerLectura = $(if ($e.HayLectura) { 'Visible' } else { 'Collapsed' }); AyudaVer = $(if ($e.HayLectura) { 'Abre esta revisión en la app, sin el auto' } elseif ($manejo) { 'Abre su informe' } else { "$SinLectura. Se abre ese informe" }); AyudaMandar = 'Muestra el archivo con todo lo que contestó. Va sin la patente y con el final del chasis tapado'
        VerBotones = $(if ($script:BorrarDe -eq $e.Archivo) { 'Collapsed' } else { 'Visible' }); VerBorrar = $(if ($script:BorrarDe -eq $e.Archivo) { 'Visible' } else { 'Collapsed' }); Tinta = $n.Tinta; Foto = [McKayCarScan.Imagenes]::Miniatura($img) }
}
# Un auto con todas sus lecturas en un solo cuadrado: el nombre y la foto de la que más dice; el resultado, de la última
function ConvertTo-FilaAuto($a) {
    $f = ConvertTo-FilaHistorial $a.Ultima; if ($a.Veces.Count -lt 2) { return $f }
    $m = $a.Mejor; if (-not [object]::ReferenceEquals($m, $a.Ultima)) { $g = ConvertTo-FilaHistorial $m; $f.Nombre = $g.Nombre; $f.Foto = $g.Foto; if (-not $a.Ultima.Km) { $f.KmEtq = $g.KmEtq; $f.KmCorto = $g.KmCorto; $f.KmTinta = $g.KmTinta }; if (-not $f.Patente) { $f.Patente = $g.Patente } }
    $peor = @($a.Veces | Where-Object { $_.Fecha.Date -eq $a.Ultima.Fecha.Date } | Sort-Object { switch ($_.Resultado) { 'problema' { 0 } 'atencion' { 1 } default { 2 } } }, { -$_.Codigos })[0]      # del mismo día vale lo peor: la última puede haber leído menos
    if ($peor -and -not [object]::ReferenceEquals($peor, $a.Ultima)) { $g = ConvertTo-FilaHistorial $peor; $f.Salio = $g.Salio; $f.Tinta = $g.Tinta; $f.Resultado = $g.Resultado; $f.Corto = $g.Corto }
    $f.VecesTexto = "$($a.Veces.Count) lecturas"; $f.VecesCorto = " · $($a.Veces.Count) lecturas"; $f.Lista = "bib|lista|$($a.Clave)"; $f.ListaTexto = "Ver sus $($a.Veces.Count) lecturas"; $f.VerLista = 'Visible'; $f.VerUna = 'Collapsed'; $f.VerMandar = 'Collapsed'; $f
}
# «Usarlo»: solo con la copia de ese auto. Si hay una que se llama igual y no se sabe, primero se pregunta
function Set-Copia($f, $a, $copias) {
    $duda = $null; $c = [McKayCarScan.AutosCopiados]::DelHistorial($a, $copias, [ref]$duda); if (-not $c -and -not $duda) { return }
    $f.VerUsar = 'Visible'; $f.Usar = if ($c) { "vi|usar|$($c.Id)|" } else { "bib|copia|$($a.Clave)" }; $f.AyudaUsar = if ($c) { 'Lo carga como si estuviera enchufado' } else { 'Hay una copia que se llama igual: primero te pregunta si es este' }
}
function Update-Historial {
    $lec = [bool]$ui.tabHistLecturas.IsChecked
    foreach ($x in 'cdLec', 'spLecVacio', 'spLecBotones') { $ui[$x].Visibility = 'Collapsed' }
    if ($lec) { foreach ($x in 'cdHist', 'spHistVacio', 'spHistBotones') { $ui[$x].Visibility = 'Collapsed' }; Update-Lecturas; return }
    $todas = [McKayCarScan.Historial]::Leer(); $autos = [McKayCarScan.HistorialPorAuto]::Agrupar($todas)
    $uno = if ($script:HistAuto) { [McKayCarScan.HistorialPorAuto]::De($autos, $script:HistAuto) }; if (-not $uno -or $uno.Veces.Count -lt 2) { $script:HistAuto = ''; $uno = $null }
    $script:HistPar = if ($uno) { $null } else { [McKayCarScan.HistorialPorAuto]::ParaPreguntar($autos) }
    if ($uno) { $script:HistCopia = $null }; Set-Ver $ui.spHistUno ([bool]$uno); Set-Ver $ui.bxHistMismo ([bool]($script:HistPar -or $script:HistCopia)); $ui.btnHistMismoSi.Content = if ($script:HistCopia) { 'Sí, es este' } else { 'Sí, juntarlos' }
    if ($uno) { $ui.txtHistUno.Text = "$((ConvertTo-FilaHistorial $uno.Mejor).Nombre): sus $($uno.Veces.Count) lecturas" }
    if ($script:HistPar) { $x = @($script:HistPar | ForEach-Object { "$((ConvertTo-FilaHistorial $_.Mejor).Nombre) del $($_.Ultima.Fecha.ToString('dd/MM')) a las $($_.Ultima.Fecha.ToString('HH:mm'))" }); $ui.txtHistMismo.Text = "¿$($x[0]) y $($x[1]) son el mismo auto? Tienen el mismo programa en el motor, pero uno no dio su chasis." }
    if ($script:HistCopia) { $x = $script:HistCopia; $ui.txtHistMismo.Text = "Hay una copia de un $($x.Copia.Titulo), del $($x.Copia.Ultima.Fecha.ToString('dd/MM')). ¿Es el mismo $((ConvertTo-FilaHistorial $x.Auto.Mejor).Nombre) que revisaste el $($x.Auto.Ultima.Fecha.ToString('dd/MM')) a las $($x.Auto.Ultima.Fecha.ToString('HH:mm'))? Puede ser otro igual: fijate en los km o en la patente." }
    $copias = $null; if (-not $uno) { $copias = [McKayCarScan.AutosCopiados]::Todos() }      # directo: si pasa por un «if», PowerShell la desarma y no es más la misma lista
    $l = @(if ($uno) { foreach ($e in $uno.Veces) { $f = ConvertTo-FilaHistorial $e; $f.VerSacar = 'Visible'; $f } } else { foreach ($a in $autos) { $f = ConvertTo-FilaAuto $a; if ($a.Ultima.Tipo -ne 'manejo') { Set-Copia $f $a $copias }; $f } })
    $ui.lstHistorial.ItemsSource = $l; $ui.txtHistSub.Text = "$(if ($autos.Count -eq 1) { '1 auto' } else { "$($autos.Count) autos" })$(if ($todas.Count -gt $autos.Count) { ", con $($todas.Count) lecturas" }). Quedan solo en esta compu, hasta que los borres."
    foreach ($x in 'spHistVacio', 'txtHistVacio') { $ui[$x].Visibility = if ($l.Count) { 'Collapsed' } else { 'Visible' } }
    foreach ($x in 'cdHist', 'spHistBotones', 'txtHistSub') { $ui[$x].Visibility = if ($l.Count) { 'Visible' } else { 'Collapsed' } }
}
# --- Lecturas para pasar: todo lo que contestó cada auto, un archivo por auto, en Documentos -------------------
$script:LecBorrarDe = ''
$LecturasTraidas = Join-Path $Datos 'lecturas-traidas.txt'
function Show-AvisoHist([string]$Texto, [bool]$Bien) { $ui.txtHistAviso.Text = $Texto; $ui.txtHistAviso.Foreground = New-Pincel $(if ($Bien) { $Pal.OK } else { $Pal.BAD }); $ui.txtHistAviso.Visibility = if ($Texto) { 'Visible' } else { 'Collapsed' } }
function ConvertTo-FilaLectura($x) {
    $img = ''; if ($x.Reconocido) { $img = Get-FotoDeTitulo $x.Auto }
    $e = if ($x.EsVirtual) { @('Auto virtual', 'Es una prueba: no va con las demás', $Pal.MUTE) }
        elseif ($x.EsCompleta) { @('Lectura completa', $(if ($x.Completa -notlike 'Se leyó todo*') { $x.Completa } else { '' }), $Pal.OK) }
        elseif ($x.Revisada) { @('Solo la revisión', 'Para tener todo, «Copiar el auto»', $Pal.WARN) }
        else { @('No se pudo leer el auto', 'Sirve igual para ver qué pasó', $Pal.BAD) }
    $bor = $script:LecBorrarDe -eq $x.Nombre
    [pscustomobject]@{ Titulo = $(if ($x.Auto) { "$($x.Auto)$(if (-not $x.Reconocido) { ' (modelo sin reconocer)' })" } else { 'Auto sin reconocer' }); FechaTexto = $x.FechaTexto; Nombre = $x.Nombre; Estado = $e[0]; EstadoDetalle = $e[1]; Tinta = $e[2]
        Km = $(if ($x.Km) { "Tablero: $($x.Km) km" } elseif ($x.Revisada) { 'Sin los km del tablero' } else { '' }); Tam = "$([Math]::Max(1, [int]($x.Tam / 1KB)).ToString('N0', $es)) KB"
        Foto = [McKayCarScan.Imagenes]::Miniatura($(if ($img) { $img } else { 'sin-modelo' })); SePuedeVer = $x.Revisada
        Ver = "lec|ver|$($x.Nombre)"; Mostrar = "lec|mostrar|$($x.Nombre)"; Borrar = "lec|borrar|$($x.Nombre)"; BorrarSi = "lec|si|$($x.Nombre)"
        VerBotones = $(if ($bor) { 'Collapsed' } else { 'Visible' }); VerBorrar = $(if ($bor) { 'Visible' } else { 'Collapsed' }) }
}
# «Peugeot 208 2016» -> la foto de ese auto
function Get-FotoDeTitulo([string]$Titulo) {
    foreach ($ma in @([McKayCarScan.Modelos]::Marcas() | Where-Object { $Titulo -like "$_ *" })) {
        $resto = $Titulo.Substring($ma.Length + 1); $an = if ($resto -match '\b((?:19|20)\d\d)$') { [int]$Matches[1] } else { 0 }; $mo = ($resto -replace '\s*\b(19|20)\d\d$').Trim()
        $m = @([McKayCarScan.Modelos]::ModelosDe($ma) | Where-Object { $_ -eq $mo })[0]; if (-not $m) { continue }
        $q = @([McKayCarScan.Modelos]::MotoresDe($ma, $m))[0]; return [McKayCarScan.Imagenes]::DelModelo($ma, $m, $an, $(if ($q) { $q.Carroceria } else { '' }))
    }
    ''
}
function Update-Lecturas {
    # Las de antes quedaban sueltas en el Escritorio: se copian una sola vez
    if (-not (Test-Path -LiteralPath $LecturasTraidas)) {
        try { $n = [McKayCarScan.Lecturas]::Traer($script:EscritorioDe); [IO.File]::WriteAllText($LecturasTraidas, "$n"); if ($n) { Show-AvisoHist $(if ($n -eq 1) { 'Traje una lectura que ya tenías.' } else { "Traje $n lecturas que ya tenías." }) $true } } catch {}
    }
    $l = @(foreach ($x in [McKayCarScan.Lecturas]::Todas()) { ConvertTo-FilaLectura $x })
    $ui.lstLecturas.ItemsSource = $l; $ui.txtHistSub.Visibility = 'Visible'; $ui.txtHistSub.Text = "Todo lo que contestó cada auto, un archivo por auto. Están en $([McKayCarScan.Lecturas]::Donde). Van sin la patente y con el final del chasis tapado."
    $ui.spLecVacio.Visibility = if ($l.Count) { 'Collapsed' } else { 'Visible' }
    foreach ($x in 'cdLec', 'spLecBotones') { $ui[$x].Visibility = if ($l.Count) { 'Visible' } else { 'Collapsed' } }
}
function Invoke-Lectura([string]$Que, [string]$Nombre) {
    $ruta = Join-Path ([McKayCarScan.Lecturas]::Carpeta) $Nombre; $script:LecBorrarDe = ''; Show-AvisoHist '' $true
    switch ($Que) {
        'ver' {
            # Si ese auto está en el historial se abre desde ahí: con su patente, su chasis entero y su informe
            $x = [McKayCarScan.Lecturas]::Leer($ruta); $h = if ($x) { @([McKayCarScan.Historial]::Leer() | Where-Object { $_.HayLectura -and $_.Fecha.ToString('yyyyMMddHHmm') -eq $x.Fecha.ToString('yyyyMMddHHmm') })[0] }
            if ($h) { Open-Biblioteca $h; return }
            if (-not $script:Tarea -and $x) { Stop-Vivo; $ui.bxConError.Visibility = 'Collapsed'; $Ses.Biblioteca = $null; Show-Pagina 'navInicio'; Start-Conexion 'registro' $ruta }; return }
        'mostrar' { if ((Test-Path -LiteralPath $ruta) -and -not $Prueba) { Start-Process explorer.exe "/select,`"$ruta`"" } }
        'borrar' { $script:LecBorrarDe = $Nombre }
        'si' { try { if ([McKayCarScan.Lecturas]::Borrar($Nombre)) { Show-AvisoHist 'Se borró la lectura.' $true } } catch { Show-AvisoHist 'No se pudo borrar: cerrá el archivo si lo tenés abierto y probá de nuevo.' $false } }
    }
    Update-Historial
}
$ui.btnLecJuntar.Add_Click({
    if (-not @([McKayCarScan.Lecturas]::Todas() | Where-Object { -not $_.EsVirtual }).Count) { Show-AvisoHist 'Todavía no hay lecturas de autos de verdad para juntar.' $false; return }
    try {
        $n = 0; $script:Juntado = [McKayCarScan.Lecturas]::Juntar((Split-Path ([McKayCarScan.Lecturas]::Carpeta) -Parent), [ref]$n)
        Show-AvisoHist "Listo: $(if ($n -eq 1) { 'la lectura quedó' } else { "las $n quedaron" }) en «$([IO.Path]::GetFileName($script:Juntado))», en Documentos, McKay CarScan. Adjuntá ese archivo." $true
        if (-not $Prueba) { Start-Process explorer.exe "/select,`"$($script:Juntado)`"" }
    } catch { $m = $_.Exception; while ($m.InnerException) { $m = $m.InnerException }; Show-AvisoHist "No se pudo: $($m.Message)" $false }
})
$ui.btnLecCarpeta.Add_Click({ $c = [McKayCarScan.Lecturas]::Carpeta; New-Item -ItemType Directory $c -Force | Out-Null; if (-not $Prueba) { Start-Process explorer.exe "`"$c`"" } })
$ui.btnLecConectar.Add_Click({ Show-Pagina 'navInicio' })
foreach ($x in 'tabHistAutos', 'tabHistLecturas') { $ui[$x].Add_Checked({ $script:LecBorrarDe = ''; $script:BorrarDe = ''; Show-AvisoHist '' $true; Update-Historial }) }
$ui.btnVerLecturas.Add_Click({ $ui.tabHistLecturas.IsChecked = $true; Show-Pagina 'navHistorial' })
# En Inicio, sin auto conectado: «Tus autos», los tres últimos. «Usarlo», si está copiado
function Update-Ultimos {
    $sin = -not ($Ses.Obd -and $Ses.Obd.Conectado); $l = @()
    if ($sin) {
        $copias = [McKayCarScan.AutosCopiados]::Todos()
        $l = @(foreach ($a in @([McKayCarScan.HistorialPorAuto]::Agrupar([McKayCarScan.Historial]::Leer()) | Where-Object { $_.Ultima.Tipo -ne 'manejo' } | Select-Object -First 3)) {
            $f = ConvertTo-FilaAuto $a; Set-Copia $f $a $copias
            foreach ($x in @('NombreFecha', "$($f.Nombre), $($f.FechaTexto)"), @('KmMio', $(if ($f.KmCorto -match '^[\d.]+') { "$($Matches[0]) km" } else { 'Sin km' }))) { $f | Add-Member NoteProperty $x[0] $x[1] }
            $f
        })
    }
    $ui.icUltimos.ItemsSource = $l; Set-Ver $ui.icUltimos ([bool]$l.Count); Set-Ver $ui.btnVerTodos ([bool]$l.Count); Set-Ver $ui.txtSinAutos (-not $l.Count); Set-Ver $ui.spUltimos $sin
}
$ui.btnHistConectar.Add_Click({ Show-Pagina 'navInicio' })
$ui.btnHistTodos.Add_Click({ $script:HistAuto = ''; $script:BorrarDe = ''; Update-Historial })
$script:HistCopia = $null
$ui.btnHistMismoSi.Add_Click({ if ($script:HistCopia) { $x = $script:HistCopia; $script:HistCopia = $null; try { [McKayCarScan.HistorialPorAuto]::AnotarCopia($x.Auto, $x.Copia.Id, $true) } catch { }; Update-Historial; Update-Ultimos; Use-Virtual $x.Copia.Id '' } elseif ($script:HistPar) { try { [McKayCarScan.HistorialPorAuto]::Juntar($script:HistPar[0], $script:HistPar[1]) } catch { }; Update-Historial; Update-Ultimos } })
$ui.btnHistMismoNo.Add_Click({ if ($script:HistCopia) { $x = $script:HistCopia; $script:HistCopia = $null; try { [McKayCarScan.HistorialPorAuto]::AnotarCopia($x.Auto, $x.Copia.Id, $false) } catch { }; Update-Historial; Update-Ultimos } elseif ($script:HistPar) { try { [McKayCarScan.HistorialPorAuto]::NoSon($script:HistPar[0], $script:HistPar[1]) } catch { }; Update-Historial } })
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
    $arca = [bool]$ui.tabArca.IsChecked; $vi = [bool]$ui.tabVirtuales.IsChecked
    Set-Ver $ui.svVirt $vi; Set-Ver $ui.dpAutosFiltros (-not $vi); if ($vi) { foreach ($n in 'svFotos', 'ccArca') { $ui[$n].Visibility = 'Collapsed' }; Update-Virtuales; return }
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
    if ($arca -and -not $ui.cbArcaModelo.IsEnabled) { $ui.cbArcaModelo.Visibility = 'Collapsed' }      # sin marca no hay modelos para elegir
    $ui.svFotos.Visibility = if ($arca) { 'Collapsed' } else { 'Visible' }
    Update-Autos
}
function Update-Autos {
    if ($script:LlenandoAutos -or $ui.tabVirtuales.IsChecked) { return }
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
        $g = @([McKayCarScan.Catalogo]::Cartas($texto, $marca)); $n = $g.Count
        # Las primeras se ven enseguida y las demás se van sumando: todas juntas dejaban la ventana dura un par de segundos
        $RelojCartas.Stop(); $script:Cartas = New-Object 'System.Collections.ObjectModel.ObservableCollection[object]'; $script:CartasFaltan = New-Object 'System.Collections.Generic.Queue[object]'
        foreach ($x in $g) { if ($script:Cartas.Count -lt 16) { $script:Cartas.Add($x) } else { $script:CartasFaltan.Enqueue($x) } }
        $ui.icAutos.ItemsSource = $script:Cartas; $ui.svFotos.ScrollToTop()
        if ($script:CartasFaltan.Count) { $RelojCartas.Start() }
        $ui.txtAutosSub.Text = if (-not $n) { 'No hay ninguna imagen con ese nombre.' } elseif ($n -eq 1) { '1 auto. Tocalo para ver sus motores y de qué tiene mala fama.' } else { "$n autos. Tocá uno para ver sus motores y de qué tiene mala fama. Son ilustraciones, no fotos." }
        $falta = @([McKayCarScan.Catalogo]::SinImagenPropia())
        $ui.txtSinImagen.Text = if ($filtra -or -not $falta.Count) { '' } else { "Todavía sin imagen de ese modelo ($($falta.Count)), se muestra el símbolo de la app$(if ($falta.Count -le 20) { ": $($falta -join ', ')" })." }
    }
    $ui.txtAutosPh.Visibility = if ($ui.txtAutosBuscar.Text) { 'Collapsed' } else { 'Visible' }
    $ui.btnAutosLimpiar.Visibility = if ($filtra) { 'Visible' } else { 'Collapsed' }
}
# Un auto en grande
$script:AutoGrande = ''
function Show-AutoGrande([string]$Id) {
    $a = [McKayCarScan.Imagenes]::Buscar($Id); if (-not $a) { return }
    Show-ParteAutos 'auto'; $script:AutoGrande = $Id
    $ui.txtAutoTitulo.Text = "$($a.EsMarca) $($a.EsModelo)"; $ui.txtAutoPie.Text = (@($(if ($a.EsDesde -ge 1900) { $a.AniosTexto }), $a.EsNota) | Where-Object { $_ }) -join ' · '
    # Los motores de la lista de la app que se vendieron en esos años
    $m = @([McKayCarScan.Modelos]::MotoresDe($a.EsMarca, $a.EsModelo) | Where-Object { $q = $_.Anios.Replace('hoy', '2100').Split('-'); $d = 0; $h = 0; [void][int]::TryParse($q[0], [ref]$d); [void][int]::TryParse($q[-1], [ref]$h); $a.EsDesde -lt 1900 -or ($d -le $a.EsHasta -and $h -ge $a.EsDesde) })
    $ui.txtAutoMotores.Text = if ($m.Count) { (@($m | ForEach-Object { "$($_.Texto -replace ' en línea' -replace '(nafta|diésel)( · .+?) · turbo$', '$1 turbo$2') · $($_.Anios.Replace('-', ' a '))$(if ($_.Incierto) { ', sin confirmar' })" } | Select-Object -Unique) -join "`n") } else { 'No los tengo cargados todavía.' }
    $f = @([McKayCarScan.MalaFama]::Todos | Where-Object { $_.Marca -eq $a.EsMarca -and $_.Modelo -eq $a.EsModelo -and ($a.EsDesde -lt 1900 -or ($_.Desde -le $a.EsHasta -and $_.Hasta -ge $a.EsDesde)) })
    $ui.icAutoFama.ItemsSource = $f
    $ui.txtAutoFama.Text = if ($f.Count) { 'Lo cuentan dueños, talleres y prensa. No quiere decir que el que vas a ver lo tenga.' } else { 'No está en la lista. No quiere decir que sea bueno: puede ser que no haya encontrado nada.' }
    $ui.txtAutoDe.Text = "La imagen es una ilustración ($(if ($a.Aparte) { 'Carimagery' } else { "modelo 3D de $($a.Autor)" })), no es una foto. Los motores salen de la lista de la app: los años pueden errar en uno, y puede haber versiones que falten."
    Show-AutoGrandeVista
    $ui.svAuto.ScrollToTop()
}
function Show-AutoGrandeVista {
    if (-not $script:AutoGrande) { return }
    if ($ui.avAuto.Auto -ne $script:AutoGrande) { $ui.avAuto.Mostrar($script:AutoGrande, '', [bool]$ui.tabAutoDentro.IsChecked) } else { $ui.avAuto.Encima = [bool]$ui.tabAutoDentro.IsChecked }
}
function Hide-AutoGrande { Show-ParteAutos 'lista' }
function Move-Auto([int]$Paso) {
    $ids = @([McKayCarScan.Catalogo]::Cartas($ui.txtAutosBuscar.Text.Trim(), (Get-Opcion $ui.cbAutosMarca)) | ForEach-Object Id); if (-not $ids.Count) { return }
    $i = [Array]::IndexOf($ids, $script:AutoGrande); Show-AutoGrande $ids[$(if ($i -lt 0) { 0 } else { ($i + $Paso + $ids.Count) % $ids.Count })]
}
$ui.btnAutoVolver.Add_Click({ Hide-AutoGrande }); $ui.btnAutoAntes.Add_Click({ Move-Auto -1 }); $ui.btnAutoSigue.Add_Click({ Move-Auto 1 })
foreach ($n in 'tabAutoFoto', 'tabAutoDentro') { $ui[$n].Add_Checked({ Show-AutoGrandeVista }) }
$ui.avAuto.Add_SizeChanged({ param($s, $e) if ($e.WidthChanged) { $ui.avAuto.Height = [Math]::Max(220, [Math]::Min(560, $e.NewSize.Width * 0.42)) } })
$RelojCartas = New-Object System.Windows.Threading.DispatcherTimer; $RelojCartas.Interval = [TimeSpan]::FromMilliseconds(40)
$RelojCartas.Add_Tick({
    foreach ($k in 1..4) { if ($script:CartasFaltan.Count) { $script:Cartas.Add($script:CartasFaltan.Dequeue()) } }
    if (-not $script:CartasFaltan.Count) { $RelojCartas.Stop() }
})
# Mientras se escribe se espera un momento, para no buscar en cada letra
# --- Pantalla «Piezas»: el muestrario. No usa nada de ningún auto ---
# A la izquierda los grupos, en el medio la pieza y a la derecha las de ese grupo. Con algo escrito en el buscador, las que lo tengan de todos los grupos
$script:MuestraGrupo = ''
function Update-Muestra {
    $texto = $ui.txtMuestraBuscar.Text.Trim(); $l = @([McKayCarScan.Muestrario]::Filtrar($texto)); $todas = [McKayCarScan.Muestrario]::Todas
    if (-not $ui.spGrupos.Children.Count) {
        foreach ($g in @($todas | ForEach-Object Grupo | Select-Object -Unique)) {
            $r = New-Object System.Windows.Controls.RadioButton; $r.Style = $Win.FindResource('Grupo'); $r.GroupName = 'grupo'; $r.Tag = $g; $r.Name = "tabGrupo$($ui.spGrupos.Children.Count)"
            $d = New-Object System.Windows.Controls.DockPanel; $t = New-Object System.Windows.Controls.TextBlock; $t.Text = "$(@($todas | Where-Object { $_.Grupo -eq $g }).Count)"; $t.Opacity = 0.7; $t.Margin = '8,0,0,0'; [System.Windows.Controls.DockPanel]::SetDock($t, 'Right')
            $u = New-Object System.Windows.Controls.TextBlock; $u.Text = $g; $u.TextWrapping = 'Wrap'; [void]$d.Children.Add($t); [void]$d.Children.Add($u); $r.Content = $d
            $r.Add_Checked({ param($s) if ($script:LlenandoPieza) { return }; $script:MuestraGrupo = [string]$s.Tag; if ($ui.txtMuestraBuscar.Text) { $ui.txtMuestraBuscar.Text = '' } else { Update-Muestra } })
            [void]$ui.spGrupos.Children.Add($r)
        }
        $script:MuestraGrupo = [string]$ui.spGrupos.Children[0].Tag
    }
    $script:LlenandoPieza = $true
    try { foreach ($r in $ui.spGrupos.Children) { $r.IsChecked = -not $texto -and $r.Tag -eq $script:MuestraGrupo } } finally { $script:LlenandoPieza = $false }
    if (-not $texto) { $l = @($l | Where-Object { $_.Grupo -eq $script:MuestraGrupo }) }
    $ui.icMuestra.ItemsSource = @(foreach ($x in $l) { $k = New-Object McKayCarScan.CartaPieza; $k.Id = $x.Id; $k.Titulo = $x.Titulo; $k.Color = 'g'; $k.Pie = $(if ($x.Partes.Count -gt 1) { "$($x.Partes.Count) partes" } else { '1 parte' }); $k })
    $ui.svMuestra.ScrollToTop()
    $ui.txtMuestraSub.Text = if (-not $l.Count) { 'No hay ninguna pieza con ese nombre.' } elseif ($texto) { "$($l.Count) de $($todas.Count)." } else { "Las $($todas.Count) que tiene la app, para mirarlas sin un auto." }
    $ui.txtMuestraFalta.Text = if ($texto -or $script:MuestraGrupo -ne 'Motores') { '' } else { 'Todavía sin imagen: motores de 2 y de 8 cilindros, bóxer, y diésel de 3 y de 6 en línea. Ningún auto de la lista de la app los usa.' }
    $ui.txtMuestraPh.Visibility = if ($ui.txtMuestraBuscar.Text) { 'Collapsed' } else { 'Visible' }
    if ($l.Count -and -not @($l | Where-Object { $_.Id -eq $script:PiezaGrande }).Count) { Show-PiezaGrande $l[0].Id } else { Set-PiezaElegida }
}
function Set-PiezaElegida { foreach ($k in @($ui.icMuestra.ItemsSource)) { if ($k) { $k.Elegida = $k.Id -eq $script:PiezaGrande } } }
function Set-DisenoPiezas {
    $w = $ui.pgPiezas.ActualWidth; if ($w -lt 50) { return }
    $ui.colMuestraGrupos.Width = if ($w -lt 700) { '162' } else { '210' }; $ui.colMuestraLista.Width = if ($w -lt 700) { '196' } elseif ($w -lt 1200) { '256' } else { '310' }
    $ui.icMuestra.Tag = if ($w -lt 700) { 54.0 } else { 104.0 }      # el ancho de las miniaturas
}
$ui.pgPiezas.Add_SizeChanged({ param($s, $e) if ($e.WidthChanged) { Set-DisenoPiezas } })
$ui.ccPieza.Add_SizeChanged({ param($s, $e) if ($e.WidthChanged) { $ui.ccPieza.Height = [Math]::Max(210, [Math]::Min(560, $e.NewSize.Width * 0.66)) } })
$script:PiezaGrande = ''; $script:PiezaParte = ''; $script:LlenandoPieza = $false
function Update-PiezaGrande {
    if ($script:LlenandoPieza -or -not $script:PiezaGrande) { return }
    $t = @('tabPiezaR', 'tabPiezaA', 'tabPiezaV', 'tabPiezaG' | Where-Object { $ui[$_].IsChecked })[0]
    $ui.ccPieza.Content = [McKayCarScan.Dibujos]::Pieza([McKayCarScan.Muestrario]::Armar($script:PiezaGrande, $script:PiezaParte, [string]$ui[$t].Tag), 1)
    $cod = @([McKayCarScan.Muestrario]::Codigos($script:PiezaGrande, $script:PiezaParte))
    $ui.txtPiezaCodTit.Text = if ($cod.Count -eq 1) { 'La prende una sola falla' } elseif ($cod.Count) { "La prenden $($cod.Count) fallas. Por ejemplo:" } else { '' }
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
                $r = New-Object System.Windows.Controls.RadioButton; $r.Style = $Win.FindResource('Tab'); $r.GroupName = 'parte'; $r.Content = $p[1]; $r.Tag = $p[0]; $r.Margin = '0,0,8,8'; $r.IsChecked = $p[0] -eq $script:PiezaParte
                $r.Add_Checked({ param($s) $script:PiezaParte = [string]$s.Tag; Update-PiezaGrande })
                [void]$ui.wpPiezaPartes.Children.Add($r)
            }
        }
        if (-not @('tabPiezaR', 'tabPiezaA', 'tabPiezaV', 'tabPiezaG' | Where-Object { $ui[$_].IsChecked }).Count) { $ui.tabPiezaR.IsChecked = $true }
    } finally { $script:LlenandoPieza = $false }
    Update-PiezaGrande
    $ui.svPieza.ScrollToTop()
    # Si es de otro grupo, la lista de la derecha pasa a ese
    if (-not $ui.txtMuestraBuscar.Text -and $x.Grupo -ne $script:MuestraGrupo) { $script:MuestraGrupo = $x.Grupo; Update-Muestra } else { Set-PiezaElegida }
}
function Move-Pieza([int]$Paso) {
    $ids = @([McKayCarScan.Muestrario]::Filtrar($ui.txtMuestraBuscar.Text.Trim()) | ForEach-Object Id); if (-not $ids.Count) { return }
    Show-PiezaGrande $ids[([Array]::IndexOf($ids, $script:PiezaGrande) + $Paso + $ids.Count) % $ids.Count]
}
$ui.btnPiezaAntes.Add_Click({ Move-Pieza -1 }); $ui.btnPiezaSigue.Add_Click({ Move-Pieza 1 })
foreach ($n in 'tabPiezaR', 'tabPiezaA', 'tabPiezaV', 'tabPiezaG') { $ui[$n].Add_Checked({ Update-PiezaGrande }) }
$ui.txtMuestraBuscar.Add_TextChanged({ Update-Muestra })
# --- Pantalla «Mala fama»: fallas que se repiten en un modelo. No usa nada de ningún auto y no cambia el semáforo ---
$script:LlenandoFama = $false; $script:FamaGrande = ''
Set-Opciones $ui.cbFamaMarca $TodasMarcas ([McKayCarScan.MalaFama]::Marcas()) ''
function Get-Fama {
    $t = @('tabFamaTodas', 'tabFamaCorrea', 'tabFamaCaja', 'tabFamaMotor', 'tabFamaOtros' | Where-Object { $ui[$_].IsChecked })[0]
    , [McKayCarScan.MalaFama]::Filtrar($ui.txtFamaBuscar.Text.Trim(), (Get-Opcion $ui.cbFamaMarca), [string]$ui[$t].Tag)
}
$RelojFama = New-Object System.Windows.Threading.DispatcherTimer; $RelojFama.Interval = [TimeSpan]::FromMilliseconds(40)
$RelojFama.Add_Tick({
    foreach ($k in 1..4) { if ($script:FamaFaltan.Count) { $script:FamaCartas.Add($script:FamaFaltan.Dequeue()) } }
    if (-not $script:FamaFaltan.Count) { $RelojFama.Stop() }
})
function Update-Fama {
    if ($script:LlenandoFama) { return }
    $l = Get-Fama
    $RelojFama.Stop(); $script:FamaCartas = New-Object 'System.Collections.ObjectModel.ObservableCollection[object]'; $script:FamaFaltan = New-Object 'System.Collections.Generic.Queue[object]'
    foreach ($x in $l) { if ($script:FamaCartas.Count -lt 9) { $script:FamaCartas.Add($x) } else { $script:FamaFaltan.Enqueue($x) } }
    $ui.icFama.ItemsSource = $script:FamaCartas; $ui.svFamaLista.ScrollToTop(); if ($script:FamaFaltan.Count) { $RelojFama.Start() }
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
    $ui.avFama.Mostrar($x.Imagen, $x.Zona, $true); $ui.imgFama.Source = [McKayCarScan.Escenario]::Suelta($f.Imagen, $f.Parte, 'atencion'); Set-Ver $ui.bxFamaPieza ([bool]$ui.imgFama.Source)
    Set-Texto $ui.txtFamaImagen $(if ([McKayCarScan.Imagenes]::EsSimbolo($x.Imagen)) { 'Todavía no tengo la imagen de este modelo.' } elseif ($x.OtrosAnios) { "La foto es de un $($x.Modelo) de otros años: de estos todavía no la tengo." } else { '' })
    $ui.txtFamaCorta.Text = $f.Corta; $ui.txtFamaFalla.Text = $f.Falla; $ui.txtFamaMirar.Text = $f.Mirar
    Set-Texto $ui.txtFamaSolo $(if ($f.De) { "El problema es de: $($f.De)" } else { '' })
    Set-Texto $ui.txtFamaSoloPie $(if ($f.De) { "$(if ($f.Ademas) { "$($f.Ademas) " })Las quejas que encontramos son de esa versión, no de las otras." } else { '' })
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
$script:VolverAlAuto = $false; $script:VolverA = 'navRevisar'
function Set-VolverAlAuto([bool]$Si) { $script:VolverAlAuto = $Si; $ui.txtFamaVolver.Text = if ($Si) { 'Volver al auto' } else { 'Volver a todos' } }
function Hide-FamaGrande { Set-VolverAlAuto $false; $script:FamaGrande = ''; $ui.svFama.Visibility = 'Collapsed'; $ui.gdFamaLista.Visibility = 'Visible' }
function Move-Fama([int]$Paso) {
    $ids = @((Get-Fama) | ForEach-Object Id); if (-not $ids.Count) { return }
    $i = [Array]::IndexOf($ids, $script:FamaGrande)      # se puede haber llegado por «también se cuenta» a uno que el filtro no muestra
    Show-FamaGrande $ids[$(if ($i -lt 0) { 0 } else { ($i + $Paso + $ids.Count) % $ids.Count })]
}
$ui.btnFamaVolver.Add_Click({ $alAuto = $script:VolverAlAuto; Hide-FamaGrande; if ($alAuto) { Show-Pagina $script:VolverA } }); $ui.btnFamaAntes.Add_Click({ Move-Fama -1 }); $ui.btnFamaSigue.Add_Click({ Move-Fama 1 })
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
        $ui.cbArcaModelo.IsEnabled = [bool](Get-Opcion $ui.cbAutosMarca); $ui.cbArcaModelo.Visibility = if ($ui.cbArcaModelo.IsEnabled) { 'Visible' } else { 'Collapsed' }
    }
    Update-Autos
})
foreach ($n in 'cbArcaModelo', 'cbArcaAnio', 'cbArcaCarr') { $ui[$n].Add_SelectionChanged({ Update-Autos }) }
$ui.tabFotos.Add_Checked({ Update-PestanaAutos }); $ui.tabArca.Add_Checked({ Update-PestanaAutos }); $ui.tabVirtuales.Add_Checked({ Show-AvisoVi ''; Update-PestanaAutos })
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

# --- Autos virtuales: los que se copiaron, y copiar uno nuevo (ver Copias.cs, Copiar.cs y Holograma.cs) ---------
$VirtualesTraidos = Join-Path $Datos 'virtuales-traidos.txt'
$script:ViAuto = ''; $script:CoAbierta = $false; $script:CoFin = $null; $script:CoAuto = ''; $script:CoMal = ''; $script:LuegoCopiar = $null; $script:ViTrayendo = $null; $script:CoVio = $null; $script:CoPidio = ''
$script:CoDibujo = New-Object McKayCarScan.DibujoPaso; $ui.bdCoDibujo.Child = $script:CoDibujo; $script:CoDibujo.Margin = '8'
foreach ($x in 'No la anoté', 'Lleno', 'Tres cuartos', 'Medio tanque', 'Un cuarto', 'En reserva') { [void]$ui.cbCoNafta.Items.Add($x) }; $ui.cbCoNafta.SelectedIndex = 0
$TintaCopia = @{ copiada = $Pal.LEE; parte = $Pal.ACC; callada = $Pal.WARN; nollega = $Pal.SOFT; sinpreguntar = $Pal.SOFT; sincompu = $Pal.SOFT }
# La pantalla «Autos» muestra una sola cosa: la lista, un auto de la lista, un auto virtual, o la copia
function Show-ParteAutos([string]$Cual) {
    foreach ($x in @('gdAutosLista', 'lista'), @('svAuto', 'auto'), @('svViAuto', 'virtual'), @('svCopiar', 'copiar')) { Set-Ver $ui[$x[0]] ($x[1] -eq $Cual) }
    if ($Cual -ne 'auto') { $script:AutoGrande = ''; $ui.avAuto.Auto = '' }
}
# «Copiar el auto» y «Autos» usan la misma pantalla: una muestra los copiados y la otra, las fotos y el listado
$script:ModoCopiar = $false
function Set-ModoAutos([bool]$Copiar) {
    if ($script:ModoCopiar -eq $Copiar) { return }
    $script:ModoCopiar = $Copiar; $ui.txtAutosTitulo.Text = if ($Copiar) { 'Copiar el auto' } else { 'Autos' }; Set-Ver $ui.spAutosTabs (-not $Copiar)
    if ($Copiar) { $ui.tabVirtuales.IsChecked = $true; Show-ParteAutos $(if ($script:CoAbierta -or $script:CoFin) { 'copiar' } elseif ($script:ViAuto) { 'virtual' } else { 'lista' }) } else { Show-ParteAutos 'lista'; if (-not $ui.tabArca.IsChecked) { $ui.tabFotos.IsChecked = $true } }
}
function Open-CopiarYa([string]$Id) { Show-Pagina 'navCopiar'; Open-Copiar $Id }
foreach ($x in 'btnCopiarEste', 'btnCopiarConectado') { $ui[$x].Add_Click({ if (-not $script:Tarea) { Save-Datos $false; Open-CopiarYa '' } }) }
function Show-AvisoVi([string]$Texto, [bool]$Bien = $true) { Set-Texto $ui.txtViAviso $Texto; $ui.txtViAviso.Foreground = New-Pincel $(if ($Bien) { $Pal.OK } else { $Pal.WARN }) }
function Get-KmTexto([string]$Km) { $n = $Km -replace '\D', ''; if ($n -and $n.Length -le 9) { "$(([long]$n).ToString('N0', $Es)) km" } else { '' } }      # un número imposible, mal tipeado, no se muestra
function ConvertTo-CompuVi($c) {
    $sin = $c.Estado -eq 'nollega'
    [pscustomobject]@{ Nombre = $c.Nombre; Estado = "  $($c.Titulo)"; Tinta = $TintaCopia[$c.Estado]; Pct = $(if ($sin) { '' } else { "$([McKayCarScan.AutosCopiados]::Entero($c.Porcentaje)) %" }); Copiada = $c.ParteCopiada; Callada = $(if ($c.Estado -eq 'callada' -and $c.ParteCallada -lt 0.03) { 0.03 } else { $c.ParteCallada }); Detalle = $c.Detalle; VerDetalle = $(if ($c.Detalle) { 'Visible' } else { 'Collapsed' }) }
}
# Las que no se llega por el mismo motivo van en un solo renglón
function Get-FilasCompu($Compus) {
    $r = New-Object System.Collections.ArrayList
    foreach ($c in $Compus) {
        $f = ConvertTo-CompuVi $c; $f | Add-Member NoteProperty Junta ($c.Estado -eq 'nollega'); $otra = if ($f.Junta) { @($r | Where-Object { $_.Junta -and $_.Detalle -eq $f.Detalle })[0] }
        if ($otra) { $otra.Nombre = "$($otra.Nombre -replace ' y ', ', ') y $($f.Nombre.ToLower($Es))" } else { [void]$r.Add($f) }
    }
    , $r.ToArray()
}
function ConvertTo-CartaVi($a) {
    $u = $a.Ultima; $pie = @($(if ($a.Prueba) { 'De prueba' }), $(if (-not $u) { 'Sin copiar todavía' } else { Get-KmTexto $u.Km; $u.Fecha.ToString('dd/MM/yyyy') })) | Where-Object { $_ }
    [pscustomobject]@{ Etiqueta = "vi|ver|$($a.Id)"; Imagen = [McKayCarScan.Holograma]::De($a); Pct = $a.Porcentaje; PctTexto = $(if ($u) { $a.PorcentajeTexto } else { '' }); PctTinta = $(if ($u) { $Pal.LEE } else { $Pal.SOFT }); Titulo = $(if ($a.Nombre) { $a.Nombre } else { $a.Titulo }); Pie = ($(if ($a.Nombre) { @($a.Titulo) } else { @() }) + $pie) -join ' · ' }
}
function Update-Virtuales {
    $l = @([McKayCarScan.AutosCopiados]::Todos()); $n = @($l | Where-Object { $_.Ultima }).Count
    # Los primeros: con las lecturas que ya estaban guardadas. Una sola vez, y sin tocar los originales
    if (-not $script:ViTrayendo -and -not (Test-Path -LiteralPath $VirtualesTraidos) -and @([McKayCarScan.Lecturas]::Todas() | Where-Object { -not $_.EsVirtual }).Count) {
        $script:ViTrayendo = $Ses.TraerVirtuales(); $RelojVi.Start()
    }
    $ui.icVirt.ItemsSource = @($l | ForEach-Object { ConvertTo-CartaVi $_ }); Set-Ver $ui.ccViVacio (-not $l.Count -and -not $script:ViTrayendo); Set-Ver $ui.txtViPie ($n -gt 0)
    $ui.txtAutosSub.Text = if ($n -eq 0) { 'Autos copiados por vos: se pueden abrir sin tenerlos enchufados.' } elseif ($n -eq 1) { '1 auto copiado por vos. Tocalo para ver qué se copió.' } else { "$n autos copiados por vos. Tocá uno para ver qué se copió." }
}
# Mientras arma los primeros, que se vea que está haciendo algo
$RelojVi = New-Object System.Windows.Threading.DispatcherTimer; $RelojVi.Interval = [TimeSpan]::FromMilliseconds(250)
$RelojVi.Add_Tick({
    $t = $script:ViTrayendo; if (-not $t) { $RelojVi.Stop(); return }
    if (-not $t.Terminada) { Show-AvisoVi $t.Paso; return }
    $RelojVi.Stop(); $script:ViTrayendo = $null; $n = [int]$t.Resultado
    if (-not $t.Error) { try { [IO.File]::WriteAllText($VirtualesTraidos, "$n") } catch { } }
    Show-AvisoVi $(if ($t.Error) { "No se pudieron armar con tus lecturas: $($t.Error)" } elseif ($n) { "Los armé con $(if ($n -eq 1) { 'la lectura que ya tenías' } else { "las $n lecturas que ya tenías" }). Los originales quedaron como estaban." } else { '' }) (-not $t.Error)
    if ($ui.tabVirtuales.IsChecked) { Update-Virtuales }
})
$Win.Add_Closed({ $RelojVi.Stop(); $RelojCopia.Stop() })

function Show-Virtual([string]$Id) {
    $a = [McKayCarScan.AutosCopiados]::Buscar($Id); if (-not $a) { Hide-Virtual; return }
    $script:ViAuto = $a.Id; $u = $a.Ultima; $Sin = [string][char]160
    foreach ($x in 'cdViClaude', 'spViNombre', 'spViBorrar', 'txtViMal', 'txtViArmado', 'btnViMensaje') { $ui[$x].Visibility = 'Collapsed' }; $ui.btnViArmar.Visibility = 'Visible'
    $ui.txtViTitulo.Text = if ($a.Nombre) { $a.Nombre } else { $a.Titulo }
    $ui.txtViSub.Text = (@($(if ($a.Nombre) { $a.Titulo }), $a.Motor, $(if ($u) { "Copiado el $($u.Fecha.ToString('dd/MM/yyyy'))" } else { 'Sin copiar todavía' }), $(if ($a.Prueba) { 'auto inventado, para probar la app' })) | Where-Object { $_ }) -join ' · '
    $ui.hoVi.Poner([McKayCarScan.Holograma]::De($a), 0); $ui.hoVi.Ir($a.Porcentaje)
    $ui.txtViPct.Text = "$([McKayCarScan.AutosCopiados]::Entero($a.Porcentaje))$($Sin)%"; $ui.txtViPctDe.Text = 'copiado'
    $ui.icViCompus.ItemsSource = Get-FilasCompu $a.Compus
    function Fila($n, $v, $t = $Pal.INK2) { if ($v) { [pscustomobject]@{ Nombre = $n; Valor = $v; Tinta = $t } } }
    $con = @($a.Compus | Where-Object { $_.Copiadas -gt 0 }); $err = @($a.Compus | Where-Object { $_.Errores -gt 0 }); $sabe = @($a.Compus | Where-Object { $_.Errores -ge 0 })
    $ui.icViDatos.ItemsSource = @(
        if ($u) {
            Fila 'Km' $(if (Get-KmTexto $u.Km) { "$(Get-KmTexto $u.Km), los que marcaba el tablero" } else { 'No se anotaron' })
            Fila 'Motor' $a.Motor; Fila 'Usa' $a.Usa; Fila 'Nafta' $u.Nafta
            Fila 'Fallas' $(if ($err.Count) { (@($err | ForEach-Object { "$($_.Nombre): $($_.Codigos -join ', ')" }) -join '. ') + '. Usalo como auto virtual para ver qué quieren decir.' } elseif ($sabe.Count) { "Ninguna en: $((@($sabe | ForEach-Object { $_.Nombre }) -join ', ').ToLower($Es))." } else { 'No se sabe' }) $(if ($err.Count) { $Pal.WARN } else { $Pal.INK2 })
            Fila 'Fechas' $a.FechasTexto $(if ($a.FechasNivel -eq 'atencion') { $Pal.WARN } else { $Pal.INK2 })
            Fila 'A probar' $a.CuentaTexto
            Fila 'Batería' $(if (-not [double]::IsNaN($u.Antes)) { "$($u.Antes.ToString('0.0', $Es)) V al empezar$(if (-not [double]::IsNaN($u.Despues)) { " y $($u.Despues.ToString('0.0', $Es)) V al terminar" })" })
            Fila 'Al copiar' $u.Errores
        } else { Fila 'Estado' 'Todavía no se copió. Enchufalo y tocá «Copiarlo».' })
    $h = [McKayCarScan.Reporte]::DeCopia($a); Set-Ver $ui.cdViHistoria ([bool]$h); $ui.icViHistoria.ItemsSource = @(if ($h) { foreach ($g in [McKayCarScan.Reporte]::Historia($h)) { ConvertTo-Grupo $g } })
    $p = @($a.Pendientes); $ui.txtViPendientes.Text = if (-not $a.Copias.Count) { 'Todavía no se copió nada.' } elseif ($p.Count) { (@($p | ForEach-Object { "• $_" }) -join "`n") } else { 'Nada: con este adaptador ya se copió todo lo que la app sabe pedirle.' }
    # Sus copias, y en qué cambió la última
    $q = $a.ParaUsar; $c = @($a.Copias); Set-Texto $ui.txtViCompara ''; $ui.txtViTecnico.Text = ''; $ui.icViCambios.ItemsSource = $null; Set-Ver $ui.spViTecnico $false; $ui.btnViTecnico.Content = 'Ver lo técnico'; Set-Ver $ui.btnViTecnico ($c.Count -ge 2); Set-Ver $ui.btnViTodas ($c.Count -gt 3 -and -not $script:ViTodas)
    if ($c.Count -ge 2) {
        $m = [McKayCarScan.AutosCopiados]::Comparar($c[1], $c[0]); Set-Texto $ui.txtViCompara $m.Simple; $ui.txtViTecnico.Text = "Las dos últimas: $($m.Texto)$(if ($a.ComprobadoTexto) { "`n$($a.ComprobadoTexto)" })"
        $ui.icViCambios.ItemsSource = @($m.Cambios | Select-Object -First 8 | ForEach-Object { [pscustomobject]@{ Titulo = "$($_.Compu), pregunta $($_.Pregunta)"; Que = $(if ($_.Que) { "  $($_.Que)" } else { '' }); Datos = "$(if ($_.Antes.Length -gt 60) { $_.Antes.Substring(0, 60) + '…' } else { $_.Antes })  →  $(if ($_.Despues.Length -gt 60) { $_.Despues.Substring(0, 60) + '…' } else { $_.Despues })" } })
    } elseif (-not $c.Count) { Set-Texto $ui.txtViCompara 'Ninguna todavía.' }
    $ui.icViCopias.ItemsSource = @(foreach ($x in $(if ($script:ViTodas) { $c } else { $c | Select-Object -First 3 })) { $ult = [object]::ReferenceEquals($x, $q); $sirve = @($x.Cintas | Where-Object { $_.Revisada }).Count -gt 0
        [pscustomobject]@{ Titulo = "$($x.FechaTexto)$(if ($ult -and $c.Count -gt 1) { ' · la que se usa' })"; Pie = (@((Get-KmTexto $x.Km), $(if ($x.Momentos) { $x.Momentos }), $(if (-not $x.Termino) { "quedó a medias$(if ($x.Corte) { ": $($x.Corte.TrimEnd('.').ToLower($Es))" })" }), $x.Nota.TrimEnd('.').ToLower($Es)) | Where-Object { $_ }) -join ' · '; Etiqueta = "vi|usar|$($a.Id)|$($x.Nombre)"; VerUsar = $(if ($sirve -and -not $ult) { 'Visible' } else { 'Collapsed' }) } })
    $ui.btnViUsar.IsEnabled = [bool]$q -and -not $script:Tarea; $ui.btnViClaude.IsEnabled = $c.Count -gt 0; $ui.btnViOtra.Content = if ($c.Count) { 'Copiarlo de nuevo' } else { 'Copiarlo' }; $ui.btnViNombre.Content = if ($a.Nombre) { 'Cambiar el nombre' } else { 'Ponerle un nombre' }
    Show-ParteAutos 'virtual'; $ui.svViAuto.ScrollToTop()
}
$script:ViTodas = $false
$ui.btnViTecnico.Add_Click({ $si = $ui.spViTecnico.Visibility -eq 'Collapsed'; Set-Ver $ui.spViTecnico $si; $ui.btnViTecnico.Content = if ($si) { 'Ocultar lo técnico' } else { 'Ver lo técnico' } })
$ui.btnViTodas.Add_Click({ $script:ViTodas = $true; Show-Virtual $script:ViAuto; $script:ViTodas = $false })
function Hide-Virtual { $script:ViAuto = ''; Show-ParteAutos 'lista'; if ($ui.tabVirtuales.IsChecked) { Update-Virtuales } }
# Abre la copia como si el auto estuviera enchufado
function Use-Virtual([string]$Id, [string]$Copia) {
    if ($script:Tarea) { return }
    $a = [McKayCarScan.AutosCopiados]::Buscar($Id); if (-not $a) { return }
    $c = if ($Copia) { @($a.Copias | Where-Object { $_.Nombre -eq $Copia })[0] } else { $a.ParaUsar }; if (-not $c) { Set-Texto $ui.txtViMal 'Esa copia no tiene la revisión entera: no se puede usar como auto virtual. Copialo de nuevo.'; return }
    Stop-Vivo; $ui.bxConError.Visibility = 'Collapsed'; $Ses.Biblioteca = $null; Show-Pagina 'navInicio'; Start-Conexion 'registro' $c.Carpeta
    if ($c.Km) { Set-Casillero 'txtKm' $c.Km; $script:Editado.txtKm = $true }
}
function Get-MensajeVirtual($a) {
    @("Te dejo la copia de un auto para que la estudies: $($a.Titulo). Va adjunto «$([IO.Path]::GetFileName($script:ViArmado))»."
        'Leé primero LEEME.txt. En datos.tsv está cada pregunta, qué contestó, a qué hora y en qué renglón de la lectura. Lo que no figura ahí no se preguntó: no se sabe.'
        'Quiero saber qué significa cada dato que todavía no entendemos, si hay km guardados en otro lado y qué falta preguntarle a los próximos autos iguales. Separá lo comprobado de lo que es una idea para probar.'
        'Con lo que haya que probar armame un archivo «para probar.txt», solo de lectura, para poner en la carpeta de ese auto. Tené en cuenta que cada auto se enchufa una sola vez.') -join "`r`n"
}
function Invoke-Virtual([string]$Que, [string]$Id, [string]$Copia) { switch ($Que) { 'ver' { Show-Virtual $Id } 'usar' { Use-Virtual $Id $Copia } } }
$ui.btnViVolver.Add_Click({ Hide-Virtual }); $ui.btnViUsar.Add_Click({ Use-Virtual $script:ViAuto '' })
$ui.btnViAbrir.Add_Click({ $a = [McKayCarScan.AutosCopiados]::Buscar($script:ViAuto); if ($a -and -not $Prueba) { Start-Process explorer.exe "`"$($a.Carpeta)`"" } })
$ui.btnViCarpeta.Add_Click({ $c = [McKayCarScan.AutosCopiados]::Carpeta; New-Item -ItemType Directory $c -Force | Out-Null; if (-not $Prueba) { Start-Process explorer.exe "`"$c`"" } })
$ui.btnViClaude.Add_Click({ $a = [McKayCarScan.AutosCopiados]::Buscar($script:ViAuto); if (-not $a) { return }; $ui.txtViLleva.Text = [McKayCarScan.AutosCopiados]::Lleva($a); Set-Ver $ui.cdViClaude $true; Set-Ver $ui.btnViArmar $true; Set-Ver $ui.btnViMensaje $false; Set-Texto $ui.txtViArmado ''; $ui.svViAuto.UpdateLayout(); $ui.cdViClaude.BringIntoView() })
$ui.btnViClaudeNo.Add_Click({ Set-Ver $ui.cdViClaude $false })
$ui.btnViArmar.Add_Click({
    $a = [McKayCarScan.AutosCopiados]::Buscar($script:ViAuto); if (-not $a) { return }
    try {
        $script:ViArmado = [McKayCarScan.AutosCopiados]::ArmarParaClaude($a); $ui.txtViArmado.Foreground = New-Pincel $Pal.OK
        Set-Texto $ui.txtViArmado "Listo: «$([IO.Path]::GetFileName($script:ViArmado))», en Documentos, McKay CarScan. Adjuntalo en el chat de Claude junto con el mensaje."; Set-Ver $ui.btnViArmar $false; Set-Ver $ui.btnViMensaje $true
        if (-not $Prueba) { Start-Process explorer.exe "/select,`"$($script:ViArmado)`"" }
    } catch { $m = $_.Exception; while ($m.InnerException) { $m = $m.InnerException }; $ui.txtViArmado.Foreground = New-Pincel $Pal.WARN; Set-Texto $ui.txtViArmado "No se pudo: $($m.Message)" }
})
$ui.btnViMensaje.Add_Click({ $a = [McKayCarScan.AutosCopiados]::Buscar($script:ViAuto); if ($a -and (Set-Portapapeles (Get-MensajeVirtual $a))) { [void](Open-Claude); Set-Texto $ui.txtViArmado $(if ($script:ClaudeDice) { "$($script:ClaudeDice) Y adjuntá el archivo." } else { 'Mensaje copiado. En Claude, pegalo con Ctrl + V y adjuntá el archivo.' }) } })
$ui.btnViNombre.Add_Click({ $si = $ui.spViNombre.Visibility -ne 'Visible'; Set-Ver $ui.spViNombre $si; if ($si) { $ui.txtViNombre.Text = [McKayCarScan.AutosCopiados]::Buscar($script:ViAuto).Nombre; [void]$ui.txtViNombre.Focus() } })
function Save-NombreVi { $a = [McKayCarScan.AutosCopiados]::Buscar($script:ViAuto); if ($a) { Show-Virtual ([McKayCarScan.AutosCopiados]::Renombrar($a, $ui.txtViNombre.Text)) } }
$ui.btnViNombreSi.Add_Click({ Save-NombreVi }); $ui.txtViNombre.Add_KeyDown({ param($s, $e) if ($e.Key -eq 'Return') { $e.Handled = $true; Save-NombreVi } })
$ui.btnViBorrar.Add_Click({ Set-Ver $ui.spViBorrar $true; $ui.svViAuto.UpdateLayout(); $ui.spViBorrar.BringIntoView() }); $ui.btnViBorrarNo.Add_Click({ Set-Ver $ui.spViBorrar $false })
$ui.btnViBorrarSi.Add_Click({
    if ($script:CoAbierta) { return }
    try { [void][McKayCarScan.AutosCopiados]::Borrar($script:ViAuto); Hide-Virtual; Show-AvisoVi 'Se borró.' } catch { Set-Ver $ui.spViBorrar $false; Set-Texto $ui.txtViMal 'No se pudo borrar: cerrá la carpeta si la tenés abierta y probá de nuevo.' }
})
# Anotar un auto para copiarlo después
$ui.btnViAnotar.Add_Click({
    $si = $ui.cdViAnotar.Visibility -ne 'Visible'; Set-Ver $ui.cdViAnotar $si; if (-not $si) { return }
    if (-not $ui.cbViMarca.Items.Count) { Set-Opciones $ui.cbViMarca 'Elegí la marca' ([McKayCarScan.Modelos]::Marcas()) ''; Set-Opciones $ui.cbViModelo 'Elegí el modelo' @() '' }
})
$ui.cbViMarca.Add_SelectionChanged({ Set-Opciones $ui.cbViModelo 'Elegí el modelo' $(if (Get-Opcion $ui.cbViMarca) { [McKayCarScan.Modelos]::ModelosDe((Get-Opcion $ui.cbViMarca)) }) '' })
$ui.btnViNo.Add_Click({ Set-Ver $ui.cdViAnotar $false })
$ui.btnViGuardar.Add_Click({
    $ma = Get-Opcion $ui.cbViMarca; $mo = Get-Opcion $ui.cbViModelo; $an = $ui.txtViAnio.Text.Trim()
    if (-not $ma -or -not $mo) { Show-AvisoVi 'Elegí la marca y el modelo.' $false; return }; if ($an -and $an -notmatch '^(19|20)\d\d$') { Show-AvisoVi 'El año va con cuatro números, por ejemplo 2016.' $false; return }
    try { [void][McKayCarScan.AutosCopiados]::Crear('', $ma, $mo, $an); Set-Ver $ui.cdViAnotar $false; $ui.txtViAnio.Text = ''; $ui.cbViMarca.SelectedIndex = 0; Show-AvisoVi 'Agregado. Cuando lo tengas enchufado, tocá «Copiar un auto».'; Update-Virtuales } catch { Show-AvisoVi 'No se pudo guardar en Documentos.' $false }
})

# ---- Copiar un auto
function Get-CualCopia { foreach ($r in $ui.spCoCual.Children) { if ($r -is [System.Windows.Controls.RadioButton] -and $r.IsChecked) { return [string]$r.Tag } }; if (@($ui.spCoCual.Children | Where-Object { $_ -is [System.Windows.Controls.RadioButton] }).Count) { $null } else { 'nuevo' } }
function Show-Copiar {
    $con = [bool]($Ses.Obd -and $Ses.Obd.Conectado); $guardada = $con -and $Ses.Obd.EsRegistro; $puede = $con -and -not $guardada; $rv = $script:Revision; $va = $script:CoAbierta; $fin = $script:CoFin
    if ($fin -and -not [object]::ReferenceEquals($fin.De, $Ses.Obd) -and $con) { $fin = $script:CoFin = $null }
    Set-Ver $ui.spCoAntes (-not $va -and -not $fin); Set-Ver $ui.gdCoVa ($va -or [bool]$fin); Set-Ver $ui.spCoFin ([bool]$fin); Set-Ver $ui.btnCoCortar $va; Set-Ver $ui.btnCoVolver (-not $va); if (-not $va) { Set-Ver $ui.cdCoPide $false }
    $ui.txtCoTitulo.Text = if ($va) { 'Copiando el auto' } elseif ($fin -and $fin.Falta) { 'Falta una parte' } elseif ($fin -and $fin.Termino) { 'Listo, ya podés desenchufar' } elseif ($fin) { 'Quedó a medias' } else { 'Copiar un auto' }
    $ui.txtCoSub.Text = if ($va) { 'No desenchufes nada y dejá el auto quieto. Si se corta, lo que haya queda guardado y después se sigue desde ahí.' } elseif ($fin) { $fin.Texto } else { 'Le pregunta todo lo que la app sabe leer y lo guarda, para poder estudiarlo después sin el auto. Solo lee: no cambia nada.' }
    if ($va -or $fin) { Update-CopiaViva; return }
    $l = @(@('Conectar el adaptador', 'En el auto, con el contacto puesto y el motor apagado.', $puede), @('Revisar el auto', 'Así la app sabe qué auto es.', [bool]($puede -and $rv)), @('Anotar los km y la nafta', 'Mirá el tablero. Sirven para buscar dónde se guardan los km.', $false), @('Copiar', 'De 3 a 15 minutos según el auto, sin moverlo. Un Peugeot 208 llevó 3 y un Fiat Palio, 8. Primero en contacto y al final con el motor prendido.', $false))
    $ahora = if (-not $puede) { 0 } elseif (-not $rv) { 1 } else { 2 }; $n = 0
    $ui.icCoPasos.ItemsSource = @(foreach ($x in $l) { $como = if ($x[2]) { 'hecho' } elseif ($n -eq $ahora) { 'ahora' } else { 'falta' }; $n++; New-PasoPuente $n $x[0] $(if ($x[2]) { '' } else { $x[1] }) $como })
    $ver = $puede -and [bool]$rv; Set-Ver $ui.spCoDatos $ver; Set-Texto $ui.txtCoMal $(if ($guardada) { 'Ahora hay una lectura guardada abierta. Para copiar hace falta el auto enchufado.' } else { $script:CoMal })
    Set-Ver $ui.btnCoConectar (-not $puede); Set-Ver $ui.btnCoEmpezar $puede; $ui.btnCoEmpezar.Content = if ($rv) { 'Copiar' } else { 'Revisar el auto' }; $ui.btnCoEmpezar.IsEnabled = -not $script:Tarea
    if ($ver -and -not [object]::ReferenceEquals($script:CoVio, $rv)) {
        $script:CoVio = $rv; if ($rv.KmTablero) { $ui.txtCoKm.Text = $rv.KmTablero } else { $ui.txtCoKm.Text = $ui.txtKm.Text }; $ui.txtCoNombre.Text = ''; $ui.spCoCual.Children.Clear(); $seg = $false; $h = @([McKayCarScan.AutosCopiados]::Parecidos($rv, [ref]$seg))
        $t = New-Object System.Windows.Controls.TextBlock; $t.TextWrapping = 'Wrap'; $t.Margin = '0,0,0,6'; $t.FontWeight = 'SemiBold'
        $como = { param($a) "$(if ($a.Nombre) { "$($a.Nombre), " })$($a.Titulo)$(if ($a.Ultima) { ", copiado el $($a.Ultima.Fecha.ToString('dd/MM/yyyy'))$(if (Get-KmTexto $a.Ultima.Km) { " con $(Get-KmTexto $a.Ultima.Km)" })" } else { ', sin copiar todavía' })" }
        if ($h.Count) {
            $t.Text = if ($seg) { 'Ya lo tenés: esta copia se suma a las suyas.' } else { '¿Es alguno de estos?' }; [void]$ui.spCoCual.Children.Add($t)
            foreach ($a in $h) { $r = New-Object System.Windows.Controls.RadioButton; $r.GroupName = 'cualcopia'; $r.Tag = $a.Id; $r.Content = & $como $a; $r.Margin = '0,0,0,6'; $r.IsChecked = $seg -or $a.Id -eq $script:CoAuto; $r.Add_Checked({ Set-Ver $ui.spCoNombre ((Get-CualCopia) -eq 'nuevo') }); [void]$ui.spCoCual.Children.Add($r) }
            if (-not $seg) { $r = New-Object System.Windows.Controls.RadioButton; $r.GroupName = 'cualcopia'; $r.Tag = 'nuevo'; $r.Content = 'No, es otro auto'; $r.Margin = '0,0,0,6'; $r.Add_Checked({ Set-Ver $ui.spCoNombre $true }); [void]$ui.spCoCual.Children.Add($r) }
        }
        Set-Ver $ui.spCoNombre ((Get-CualCopia) -eq 'nuevo')
    }
}
function Open-Copiar([string]$Id) { $script:CoAuto = $Id; if (-not $script:CoAbierta) { $script:CoFin = $null; $script:CoMal = ''; $script:CoVio = $null }; Show-ParteAutos 'copiar'; $ui.svCopiar.ScrollToTop(); Show-Copiar }
function Start-Copiar([string]$Id = '', [bool]$Sigue = $false) {
    $script:CoMal = ''; if (-not $Ses.Obd -or $Ses.Obd.EsRegistro -or $script:Tarea) { return }
    if (Test-Desenchufado) { $script:CoMal = [McKayCarScan.Obd]::Desenchufado; Show-Copiar; return }
    if (-not $script:Revision) { $script:LuegoCopiar = Get-Date; Show-Pagina 'navRevisar'; Start-Revision; return }
    if (-not $Sigue) {
        $k = $ui.txtCoKm.Text.Trim(); if ($k -and ($k -replace '\D', '').Length -lt 1) { $script:CoMal = 'Los km van con números.'; Show-Copiar; return }
        $cual = Get-CualCopia; if ($null -eq $cual) { $script:CoMal = 'Decime si es alguno de los que ya tenés, o si es otro.'; Show-Copiar; return }
        $Id = if ($cual -eq 'nuevo') { '' } else { $cual }; if ($k -and $k -ne $ui.txtKm.Text) { $ui.txtKm.Text = $k }
    }
    Stop-Vivo; Save-Datos $false; $nafta = if ($ui.cbCoNafta.SelectedIndex -gt 0) { [string]$ui.cbCoNafta.SelectedItem } else { '' }
    $script:CoAbierta = $true; $script:CoFin = $null; $script:CoPidio = ''; $ui.btnCoCortar.IsEnabled = $true; $ui.hoCo.Poner((Get-Forma $script:Revision), 0); $ui.hoCo.Copiando = $true
    $Ses.SeguirLaCopia = $Sigue
    Start-Tarea ($Ses.CopiarAuto($Id, $ui.txtCoNombre.Text.Trim(), $nafta)) $ui.txtCoHace $script:CoBarra {
        param($t)
        $RelojCopia.Stop(); $script:CoAbierta = $false; $ui.hoCo.Copiando = $false; $st = $Ses.Copiando; $a = [McKayCarScan.AutosCopiados]::Buscar($st.Auto)
        if (-not $a -or -not $a.Ultima) { $script:CoMal = if ($t.Error) { $t.Error } else { $st.Corte }; Show-Copiar; return }
        $c = $a.Ultima; $dice = @(
            if ($t.Error) { "Se cortó: $($t.Error)" } elseif ($st.Termino) { "Se copió el $($a.PorcentajeTexto) y quedó en tus autos virtuales." } else { "$($st.Corte) Lo que se copió hasta ahí quedó guardado." }
            if ($c.Errores) { $c.Errores }
            if ($st.Termino -and $c.Momentos -notmatch 'en marcha') { 'Falta la parte con el motor prendido. Si el auto sigue enchufado, tocá «Seguir» antes de desenchufar.' })
        $script:CoFin = @{ De = $Ses.Obd; Falta = [bool]($st.Termino -and $c.Momentos -notmatch 'en marcha'); Termino = $st.Termino -and -not $t.Error; Auto = $a.Id; Texto = $dice -join ' ' }; $script:CoAuto = $a.Id; $script:CoVio = $null
        if (-not $Prueba) { [System.Media.SystemSounds]::Asterisk.Play() }
        Show-Copiar; Update-EstadoAuto
    }
    $RelojCopia.Start(); $ui.svCopiar.ScrollToTop(); Show-Copiar
}
# Cuatro veces por segundo: cuánto va, qué está haciendo y si hace falta algo de la persona
function Update-CopiaViva {
    $st = $Ses.Copiando; $va = $script:CoAbierta; $Sin = [string][char]160; $ui.hoCo.Ir($st.Porcentaje); $ui.txtCoPct.Text = "$([McKayCarScan.AutosCopiados]::Entero($st.Porcentaje))$($Sin)%"
    if (-not [object]::ReferenceEquals($ui.icCoCompus.Tag, $st.Compus)) { $ui.icCoCompus.Tag = $st.Compus; $ui.icCoCompus.ItemsSource = Get-FilasCompu $st.Compus }
    if (-not $va) { $ui.txtCoHace.Text = ''; $ui.txtCoTiempo.Text = ''; Set-Ver $ui.btnCoSeguir ($script:CoFin -and (-not $script:CoFin.Termino -or $script:CoFin.Falta) -and $Ses.Obd -and -not $Ses.Obd.EsRegistro); Set-Ver $ui.btnCoAprender ([bool]($script:CoFin -and $Ses.Obd -and $Ses.Obd.Conectado -and -not $Ses.Obd.EsRegistro)); return }
    $p = $st.Puente; $f = [McKayCarScan.EstadoCopia]::Fases; $ui.txtCoTiempo.Text = "Paso $($st.Fase + 1) de $($f.Count): $($f[$st.Fase].ToLower($Es)) · van $($st.Minutos) min$(if ($p.Tension) { " · batería $($p.Tension)" })"
    $pide = $p.Pide; Set-Ver $ui.cdCoPide ([bool]$pide)
    if ($pide) { Set-Texto $ui.txtCoPide $pide; Set-Texto $ui.txtCoPidePie 'No hay que tocar nada en la app: se da cuenta sola. No muevas el auto.'; $script:CoDibujo.Poner($p.Dibujo, $false); Set-Ver $ui.btnCoSaltear ($p.Dibujo -eq 'marcha') }
    if ($script:CoPidio -ne $pide) { $script:CoPidio = $pide; if ($pide) { $ui.svCopiar.ScrollToTop(); if (-not $Prueba) { [System.Media.SystemSounds]::Asterisk.Play(); if (-not $Win.IsActive) { [void]$Win.Activate() } } } }
}
$script:CoBarra = New-Object System.Windows.Controls.ProgressBar      # la barra de siempre no se ve: acá está el holograma
$RelojCopia = New-Object System.Windows.Threading.DispatcherTimer; $RelojCopia.Interval = [TimeSpan]::FromMilliseconds(250); $RelojCopia.Add_Tick({ if ($script:CoAbierta) { Update-CopiaViva } })
$ui.btnViCopiar.Add_Click({ Open-Copiar '' }); $ui.btnViOtra.Add_Click({ Open-Copiar $script:ViAuto }); $ui.btnCoVolver.Add_Click({ $script:CoFin = $null; Hide-Virtual })
$ui.btnCoEmpezar.Add_Click({ Start-Copiar }); $ui.btnCoConectar.Add_Click({ Start-Todo $true })      # conecta, revisa solo y después vuelve acá
$ui.btnCoSeguir.Add_Click({ if ($script:CoFin) { Start-Copiar $script:CoFin.Auto $true } }); $ui.btnCoVer.Add_Click({ if ($script:CoFin) { $x = $script:CoFin.Auto; $script:CoFin = $null; Show-Virtual $x } })
$ui.btnCoAprender.Add_Click({ Show-Pagina 'navPuente' })      # mientras el auto sigue enchufado: es para lo que la copia no alcanza a saber
$ui.btnCoSaltear.Add_Click({ $Ses.Copiando.Puente.Listo(); Update-CopiaViva })
$ui.btnCoCortar.Add_Click({ if ($script:Tarea -and $script:CoAbierta) { $script:Tarea.T.Cancelada = $true; $ui.btnCoCortar.IsEnabled = $false } })

# --- Ajustes y créditos -------------------------------------------------------------------------------------
$ui.btnRegistro.Add_Click({ $ui.txtRegistro.Text = $Ses.Registro(); $ui.txtRegistro.ScrollToEnd() })
$ui.btnRegistroCopias.Add_Click({ New-Item -ItemType Directory ([McKayCarScan.Sesion]::CarpetaCopias) -Force | Out-Null; Start-Process explorer.exe ([McKayCarScan.Sesion]::CarpetaCopias) })
$ui.btnRegistroCopiar.Add_Click({ if ($ui.txtRegistro.Text) { [System.Windows.Clipboard]::SetText($ui.txtRegistro.Text) } })
$ui.btnRegistroVer.Add_Click({ $si = $ui.spRegTexto.Visibility -ne 'Visible'; $ui.spRegTexto.Visibility = if ($si) { 'Visible' } else { 'Collapsed' }; $ui.btnRegistroVer.Content = if ($si) { 'Ocultar' } else { 'Mostrar' }; if ($si) { $ui.txtRegistro.Text = $Ses.Registro(); $ui.txtRegistro.ScrollToEnd() } })
# Copia de seguridad: todo en un archivo, y recuperarlo. No borra ni pisa nada (ver Respaldo.cs)
$ArchivoRespaldo = Join-Path $Datos 'ultima-copia.txt'; $script:Recuperar = ''
function Show-RespaldoFin([string]$Texto, [string]$Tinta = 'INK') { Set-Texto $ui.txtRespaldoFin $Texto; $ui.txtRespaldoFin.Foreground = New-Pincel $Pal[$Tinta] }
function Update-Respaldo {
    $h = [McKayCarScan.Respaldo]::Hay(); $u = try { if (Test-Path -LiteralPath $ArchivoRespaldo) { [IO.File]::ReadAllText($ArchivoRespaldo).Trim() } else { '' } } catch { '' }
    $ui.txtRespaldo.Text = "Hoy hay: $($h.Trae). $(if ($u) { "Última copia: $u." } else { 'Todavía no hiciste ninguna copia.' })"
    $hay = $h.Autos + $h.Lecturas + $h.Veces + $h.Informes; $ui.btnRespaldo.IsEnabled = $hay -gt 0 -and -not $script:Tarea; $ui.btnRecuperar.IsEnabled = -not $script:Tarea
}
function Start-Respaldo([string]$Destino) {
    if ($script:Tarea) { return }; Show-RespaldoFin ''; Set-Ver $ui.wpRecuperar $false; $script:RespaldoVa = $Destino
    Start-Tarea ([McKayCarScan.Respaldo]::Guardar($Destino)) $ui.txtRespaldo $ui.pbRespaldo {
        param($t) $ui.pbRespaldo.Visibility = 'Collapsed'
        if ($t.Error) { Show-RespaldoFin "No se pudo guardar la copia: $($t.Error)" 'BAD' } else {
            $r = $t.Resultado; try { [IO.File]::WriteAllText($ArchivoRespaldo, "$($r.Fecha.ToString('dd/MM/yyyy HH:mm')), en $($r.Archivo)", (New-Object Text.UTF8Encoding $true)) } catch { }
            if ($r.Afuera.Count) { Show-RespaldoFin "La copia se guardó, pero quedaron afuera $($r.Afuera.Count) archivos que estaban en uso. Cerrá lo que tengas abierto y hacela de nuevo." 'WARN' }
            else { Show-RespaldoFin "Listo: la copia está guardada y comprobada ($($r.TamTexto)). Lleva $($r.Trae)." 'OK' }
            if (-not $Prueba) { Start-Process explorer.exe "/select,`"$($r.Archivo)`"" }
        }
        Update-Respaldo
    }
    Update-Respaldo
}
# Antes de recuperar se dice qué trae
function Show-Recuperar([string]$Zip) {
    $r = [McKayCarScan.Respaldo]::Mirar($Zip); $script:Recuperar = ''; Set-Ver $ui.wpRecuperar $false
    if ($r.Mal) { Show-RespaldoFin $r.Mal 'BAD'; return }
    $script:Recuperar = $Zip; Show-RespaldoFin "Es la copia del $($r.Fecha.ToString('dd/MM/yyyy HH:mm')): $($r.Trae). Se suma lo que acá falte. No se borra ni se cambia nada de lo que ya hay. ¿La recupero?"; Set-Ver $ui.wpRecuperar $true
}
function Start-Recuperar {
    if ($script:Tarea -or -not $script:Recuperar) { return }; Set-Ver $ui.wpRecuperar $false; Show-RespaldoFin ''
    Start-Tarea ([McKayCarScan.Respaldo]::Recuperar($script:Recuperar)) $ui.txtRespaldo $ui.pbRespaldo {
        param($t) $ui.pbRespaldo.Visibility = 'Collapsed'; $script:Recuperar = ''
        if ($t.Error) { Show-RespaldoFin "No se pudo recuperar: $($t.Error)" 'BAD' }
        elseif ($t.Resultado.Nuevos) { Show-RespaldoFin 'Listo: ya está todo lo de la copia. Lo que ya tenías quedó como estaba.' 'OK'; if (-not $Prueba) { $Ses.MemoriaAlDia($CarpetaPuente, $MemoriaTraida) } }
        else { Show-RespaldoFin 'No hacía falta: todo lo de esa copia ya estaba acá.' 'OK' }
        $ui.txtMemoria.Text = [McKayCarScan.Memoria]::Resumen(); Update-Respaldo
    }
    Update-Respaldo
}
$ui.btnRespaldo.Add_Click({
    if ($script:Tarea) { return }; $d = New-Object Microsoft.Win32.SaveFileDialog; $d.Title = 'Dónde guardar la copia'; $d.Filter = 'Copia de McKay CarScan (*.zip)|*.zip'; $d.FileName = "McKay CarScan copia $((Get-Date).ToString('yyyy-MM-dd')).zip"; $d.InitialDirectory = [Environment]::GetFolderPath('Desktop')
    if (Show-Dialogo $d) { Start-Respaldo $d.FileName }
})
$ui.btnRecuperar.Add_Click({
    if ($script:Tarea) { return }; if ($Ses.Obd -and $Ses.Obd.Conectado -and -not $Ses.Obd.EsRegistro) { Show-RespaldoFin 'Primero desconectá el auto.' 'WARN'; return }
    $d = New-Object Microsoft.Win32.OpenFileDialog; $d.Title = 'Elegí la copia'; $d.Filter = 'Copia de McKay CarScan (*.zip)|*.zip'
    if (Show-Dialogo $d) { Show-Recuperar $d.FileName }
})
$ui.btnRecuperarSi.Add_Click({ Start-Recuperar }); $ui.btnRecuperarNo.Add_Click({ $script:Recuperar = ''; Set-Ver $ui.wpRecuperar $false; Show-RespaldoFin '' })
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
$ui.btnLicencias.Add_Click({ $si = $ui.spLicencias.Visibility -ne 'Visible'; $ui.spLicencias.Visibility = if ($si) { 'Visible' } else { 'Collapsed' }; $ui.btnLicencias.Content = if ($si) { 'Ocultar licencias' } else { 'Ver licencias' } })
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

$Win.Add_Closing({ param($s, $e) if ($e.Cancel) { return }; [void][McKayCarScan.BarraDeTareas]::Sacar((New-Object System.Windows.Interop.WindowInteropHelper $Win).Handle); if ($script:Tarea) { $script:Tarea.T.Cancelada = $true }; Stop-Vivo; $Reloj.Stop(); try { $Ses.Desconectar() } catch {} })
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
function Test-Libre { -not $script:Tarea }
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
$script:TareaAuto = $null
function Start-Autorrevision { $script:TareaAuto = [McKayCarScan.Tarea]::Iniciar([McKayCarScan.Autorrevision]::Trabajo) }
$RelojAuto = New-Object System.Windows.Threading.DispatcherTimer; $RelojAuto.Interval = [TimeSpan]::FromMilliseconds(300)
$RelojAuto.Add_Tick({
    if (-not $script:TareaAuto -or -not $script:TareaAuto.Terminada) { return }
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
$ui.btnTecnico.Content = $BotonTecnico
Update-EstadoAuto
Update-ListaVivo
Update-Ultimos

# La entrada: la camioneta llega al garage y aparece la app. Una vez por apertura; un clic o una tecla la saltean, y en Ajustes se puede sacar
$SinEntrada = Join-Path $Datos 'sin-entrada.txt'; $ui.chkEntrada.IsChecked = -not (Test-Path $SinEntrada)
$ui.chkEntrada.Add_Click({ if ($ui.chkEntrada.IsChecked) { Remove-Item -LiteralPath $SinEntrada -Force -ErrorAction SilentlyContinue } else { [IO.File]::WriteAllText($SinEntrada, 'La entrada no se muestra. Se cambia en Ajustes.') } })
function Set-Entrada {
    $ui.mcEntrada.Logo = Get-Logo 'blanco'; $ui.mcEntrada.Fija = $ui.spMarca
    $textos = [System.Windows.UIElement[]](@($ui.spInicioTexto.Children | Where-Object { $_.Visibility -eq 'Visible' }) + $ui.spInicioArriba)      # «Adaptador» y «?», al final de los textos
    $va = $ui.gaFondo.Entrada([System.Windows.UIElement[]]@($ui.bdMenuFondo, $ui.gdMenu), [System.Windows.UIElement[]]@($ui.bdBarra, $ui.bxTira), $textos, [System.Windows.UIElement[]]@($ui.spInicioAbajo), $ui.mcEntrada, [Action] { $ui.bdSaltear.Visibility = 'Collapsed'; $ui.pgInicio.VerticalScrollBarVisibility = 'Auto'; Start-Autorrevision })
    if ($va) { $ui.bdSaltear.Visibility = 'Visible'; $ui.pgInicio.VerticalScrollBarVisibility = 'Hidden' }
    $va
}
$ui.bdSaltear.Add_MouseLeftButtonDown({ param($s, $e) $e.Handled = $true; $ui.gaFondo.Saltear() })
# Escape: cierra lo que esté abierto encima; si no hay nada, corta la búsqueda o la lectura
$Win.Add_PreviewKeyDown({ param($s, $e)
    if ($e.Key -ne 'Escape' -or $ui.gaFondo.Entrando) { return }
    if ($ui.bxFicha.Visibility -eq 'Visible') { $ui.bxFicha.Visibility = 'Collapsed' } elseif ($ui.bxElegirAuto.Visibility -eq 'Visible') { Hide-ElegirAuto } elseif ($ui.bxAdaptador.Visibility -eq 'Visible' -or $ui.bxAyuda.Visibility -eq 'Visible') { Show-Cuadro '' } elseif (-not (Stop-Lectura)) { return }
    $e.Handled = $true
})
$Win.Add_PreviewKeyDown({ param($s, $e) if ($ui.gaFondo.Entrando) { $e.Handled = $true; $ui.gaFondo.Saltear() } })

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
    if ($ui.chkEntrada.IsChecked -and $ui.navInicio.IsChecked -and (Set-Entrada)) { $Win.Add_ContentRendered({ $ui.gaFondo.Andar() }) } else { Start-Autorrevision }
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
if ($env:CARSCAN_VISTAZO) { . $env:CARSCAN_VISTAZO; $Win.Close(); exit 0 }      # solo capturas, para mirar el diseño (ci\Vistazo.ps1)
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
    Test-Que (@($ui.icFallas.ItemsSource).Count -eq 3 -and @($ui.icFallas.ItemsSource)[0].Codigo -eq 'P0420' -and $co.Count -eq 7 -and $co[0].Valor -eq '3 fallas' -and $h.Count -eq 2 -and @($ui.icFallasLuz.ItemsSource | Where-Object { $_.Nombre -eq 'Foto del momento de la falla' -and $_.Valor -eq 'P0171' }).Count -eq 1 -and $h[0].Filas[1].Valor -like '9.120*' -and @($ui.icHistoriaTodo.ItemsSource).Count -eq 4 -and @($ui.icMotorInf.ItemsSource).Count -ge 3) "Fallas, computadoras, historia y motor, todo junto. $($ui.txtCompuInf.Text)"
    Test-Que ($ui.spSumar.Visibility -eq 'Collapsed' -and $ui.txtTira.Text -like 'Falta el airbag*' -and $ui.btnTira.Content -eq 'Leer el airbag' -and $ui.btnCopiarEste.Visibility -eq 'Visible' -and ($Win.ActualWidth -lt 1200 -or -not $ui.cbResultado.Apilada)) "Con el motor en marcha dice que falta el airbag, y ofrece copiarlo: $($ui.txtTira.Text)"
    # El orden: fallas, lo demás, km e historia, motor, modelo. Lo otro queda en «Ver el detalle»
    $y = @(foreach ($x in 'cdFallas', 'cdHallazgos', 'cdKmInforme', 'cdHistoria', 'cdMotorInforme', 'spSonda', 'cdAvisos', 'btnTecnico') { $ui[$x].TransformToAncestor($ui.spRevisar).Transform((New-Object System.Windows.Point 0, 0)).Y })
    Test-Que ((($y | Sort-Object) -join ' ') -eq ($y -join ' ') -and -not $ui.cdCompuInforme.IsVisible -and -not $ui.cdFicha.IsVisible) "El informe va en orden, y el detalle queda cerrado ($(@($y | ForEach-Object { [int]$_ }) -join ', '))"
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
    Test-Que ($ui.bxFicha.Visibility -eq 'Visible' -and $ui.txtFichaTitulo.Text -like 'P0420*' -and @($ui.icFichaFuentes.ItemsSource).Count -ge 2 -and $script:FichaDe -eq 'codigo:P0420') "La ficha dice de dónde sale: $($ui.txtFichaCerteza.Text). $($ui.txtFichaPorque.Text)"
    Save-Captura '3b-de-donde-sale'
    Invoke-Clic $ui.btnFichaCerrar
    Test-Que ($ui.bxFicha.Visibility -eq 'Collapsed') 'La ficha se cierra'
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
    $vistas = @(); foreach ($i in 1..$re.Cosas.Count) { $vistas += $va.Viendo.Titulo; $va.Mover(1) }; Test-Que (@($vistas | Select-Object -Unique).Count -eq $re.Cosas.Count -and $va.Viendo.Titulo -eq $vistas[0]) "Con la flecha se recorren las $($re.Cosas.Count): $($vistas -join ' · ')"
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
    Test-Que ($(if ($ci) { (Get-Forma $rv) -eq 'ci-toyota-hilux-2019' -and $ui.txtCualEs.Text -like 'Es este modelo: Toyota Hilux 2019*' } else { (Get-Forma $rv) -eq 'pickup-mediana-doble' -and $ui.txtCualEs.Text -like 'Es el mismo modelo, pero otra versión: *Hilux 2021*' }) -and $ui.txtImagenDe.Text -like '*no una foto*') "La Hilux lleva su imagen: $($ui.txtCualEs.Text)"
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
    Test-Que ((Get-Forma $rv) -eq 'sin-modelo' -and $ui.txtImagenDe.Text -like 'Los colores*' -and $ui.ccAuto.Content.Lineas -eq 0 -and $ui.txtCualEs.Text -like 'Todavía no sé*') "Sin saber qué auto es no muestra uno de otra marca: $($ui.txtCualEs.Text)"
    $ui.ccAuto.BringIntoView(); Save-Captura '6f1-simbolo'; $ui.pgRevisar.ScrollToHome()
    $so = @($ui.icPiezas.ItemsSource)[0]
    Test-Que ($so.Titulo -like 'Sonda*' -and $so.VerDibujo -eq 'Visible' -and @([McKayCarScan.Piezas]::Ver($rv))[0].Imagen -eq 'sonda') "Si el auto no dice cuántas sondas tiene, la sonda va sola: $($so.Titulo)"
    Save-Captura '6f-sin-reconocer'
    # Un modelo del que no hay imagen: el símbolo de la app, nunca otro auto
    $sinFotoPropia = @(if ($ci) { , @('Volkswagen', 'Polo', '') } else { @('Fiat', 'Pulse', 'suv'), @('Fiat', 'Mobi', 'hatchback'), @('Ford', 'Maverick', 'pickup'), @('Renault', 'Oroch', 'pickupchica'), @('Volkswagen', 'Virtus', '') })
    foreach ($c in $sinFotoPropia) {
        $m = @([McKayCarScan.Modelos]::MotoresDe($c[0], $c[1]))[0]; Save-Modelo $c[0] $c[1] $m; Wait-Tarea 40; Wait-Ui 200
        $f = Get-Forma $script:Revision
        Test-Que ($f -eq 'sin-modelo' -and $ui.txtCualEs.Text -eq 'Todavía no tengo la imagen de este modelo' -and $ui.txtImagenDe.Text -like 'Los colores*' -and $null -ne [McKayCarScan.Imagenes]::Foto($f)) "$($c[0]) $($c[1]): $f. $($ui.txtCualEs.Text)"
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
    Show-Seccion 'cdCompuInforme'; $co = @($ui.icCompuInf.ItemsSource); Test-Que ($co.Count -ge 7 -and @($co | Where-Object { $_.VerFicha -eq 'Visible' }).Count -ge 4 -and @($co | Where-Object { $_.Nota -like '*C0034 · *' }).Count -eq 1) "Computadoras: $(@($co | ForEach-Object { "$($_.Nombre) $($_.Valor)" }) -join ' · ')"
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
        Invoke-Clic $ui.btnCortar; Wait-Tarea 20; Test-Que (-not $ui.bxConError.IsVisible -and $ui.txtConPaso.Text -like 'Cortado*' -and $ui.txtInicioTitulo.Text -eq $InicioTitulo -and -not $ui.btnCortar.IsVisible -and $ui.btnConectar.IsEnabled -and -not $Ses.Obd) "«Cortar» para enseguida: $($ui.txtConPaso.Text)"
        Invoke-Cargar 'prueba' 'fallas'; for ($i = 0; $i -lt 300 -and -not ($script:Tarea -and $script:Tarea.Lectura); $i++) { Wait-Ui 20 }; $iba = [bool]$script:Tarea; Send-Escape; Wait-Tarea 20
        Test-Que ($iba -and -not $script:Revision -and -not $Ses.Obd -and $ui.navInicio.IsChecked -and $ui.txtConPaso.Text -like 'Cortado*' -and $ui.btnConectar.IsEnabled) 'Con Escape corta también mientras lee, y queda como si no se hubiera tocado nada'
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
    if ($vio) { Wait-Ui 700; $script:SinEspera = $true; Save-Captura '16-leyendo'; $script:SinEspera = $false }
    Wait-Tarea 60
    $rv = $script:Revision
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
    Save-Captura '26d-pieza-turbo'
    $ui.wpPiezaPartes.Children[1].IsChecked = $true; $ui.tabPiezaA.IsChecked = $true; Test-Que (([McKayCarScan.Dibujos]::Prendidas -join ' ') -eq 'valvula:a') 'Se prende la parte y el color que uno elige'
    $ui.wpPiezaPartes.Children[3].IsChecked = $true; $ui.tabPiezaV.IsChecked = $true; Test-Que ([McKayCarScan.Dibujos]::Prendidas.Count -eq 3) 'Y todas juntas'
    $ui.tabPiezaG.IsChecked = $true; Test-Que ([McKayCarScan.Dibujos]::Prendidas.Count -eq 0) 'Y apagada'
    $ui.tabPiezaR.IsChecked = $true
    $malP = @(); $visto = @(); Show-PiezaGrande 'motor-l3'; foreach ($i in 1..54) { $visto += $script:PiezaGrande; if (-not $ui.ccPieza.Content -or -not $ui.txtPiezaQue.Text -or [McKayCarScan.Dibujos]::Prendidas.Count -ne 1) { $malP += $script:PiezaGrande }; Invoke-Clic $ui.btnPiezaSigue }
    Test-Que ($malP.Count -eq 0 -and @($visto | Select-Object -Unique).Count -eq 54 -and $script:PiezaGrande -eq 'motor-l3') "Con «Siguiente» se recorren las 54 $($malP -join ', ')"
    Show-PiezaGrande 'escape4'; Save-Captura '26e-pieza-escape4'; $ui.tabPiezaV.IsChecked = $true; Show-PiezaGrande 'motor-v6'; Save-Captura '26f-pieza-v6'; $ui.tabPiezaR.IsChecked = $true
    Write-Host '--- Mala fama'
    $sw = [Diagnostics.Stopwatch]::StartNew(); Show-Pagina 'navFama'; $Win.Dispatcher.Invoke([Action]{}, [System.Windows.Threading.DispatcherPriority]::Loaded); $ms = $sw.ElapsedMilliseconds
    function Wait-Cartas { for ($i = 0; $i -lt 100 -and $script:FamaFaltan.Count; $i++) { Wait-Ui 60 }; Wait-Ui 100 }
    Wait-Cartas
    $fa = @([McKayCarScan.MalaFama]::Todos); $en = @($ui.icFama.ItemsSource)
    Test-Que ($fa.Count -eq 97 -and $en.Count -eq 97 -and (Measure-Imagenes $ui.icFama) -eq 97 -and $ms -lt 1500) "La pantalla Mala fama muestra las $($en.Count) tarjetas ($ms ms): $($ui.txtFamaSub.Text)"
    $malF = @(foreach ($x in $fa) { $f = $x.Falla; if (-not $f.Corta -or -not $f.Falla -or -not $f.Mirar -or -not $f.Quien -or -not $f.Enlaces.Count -or @($f.Enlaces | Where-Object { $_ -notmatch '^https://' }).Count -or $f.Tipo -notin 'correa', 'caja', 'motor', 'otros' -or $x.Desde -gt $x.Hasta) { $x.Id } })
    Test-Que ($malF.Count -eq 0) "Todas dicen qué falla, qué mirar, quién lo cuenta y dónde leerlo $($malF -join ', ')"
    $otroAuto = @(foreach ($x in $fa) { $im = [McKayCarScan.Imagenes]::Buscar($x.Imagen); if (-not [McKayCarScan.Imagenes]::EsSimbolo($x.Imagen) -and ($im.EsMarca -ne $x.Marca -or $im.EsModelo -ne $x.Modelo -or (($im.EsDesde -gt $x.Hasta -or $im.EsHasta -lt $x.Desde) -ne $x.OtrosAnios))) { $x.Id } })
    Test-Que ($otroAuto.Count -eq 0) "Ninguna muestra la imagen de otro auto, y si es de otros años lo dice ($(@($fa | Where-Object { [McKayCarScan.Imagenes]::EsSimbolo($_.Imagen) }).Count) sin imagen) $($otroAuto -join ', ')"
    $sinElegir = @(foreach ($x in $fa) { if (-not @([McKayCarScan.Modelos]::MotoresDe($x.Marca, $x.Modelo)).Count) { $x.Titulo } })
    Test-Que ($sinElegir.Count -eq 0) "Todos se pueden elegir en la app $($sinElegir -join ', ')"
    Test-Que ($en[0].Falla.DeAca -and -not $en[96].Falla.DeAca -and @($en | Where-Object { -not $_.Falla.DeAca }).Count -eq 19) "Primero las marcas con casos de acá; las otras lo dicen ($($en[0].Titulo) … $($en[96].Titulo))"
    Save-Captura '30-fama'; $ui.svFamaLista.ScrollToVerticalOffset(900); Save-Captura '30b-fama-abajo'; $ui.svFamaLista.ScrollToTop()
    foreach ($c in @('suran', 2), @('peugeot 2008', 1), @('focus 2015', 1), @('focus 2009', 0), @('correa', 13), @('citroën', 12), @('citroen', 12), @('mini', 1), @('307', 2)) {
        $ui.txtFamaBuscar.Text = $c[0]; Wait-Cartas; $n = @($ui.icFama.ItemsSource).Count
        Test-Que ($n -eq $c[1]) "Buscar «$($c[0])»: $n · $($ui.txtFamaSub.Text)"
    }
    $ui.txtFamaBuscar.Text = ''; $ui.cbFamaMarca.SelectedItem = 'Ford'; $ui.tabFamaCaja.IsChecked = $true; Wait-Cartas
    $en = @($ui.icFama.ItemsSource)
    Test-Que ($en.Count -eq 3 -and -not @($en | Where-Object { $_.Marca -ne 'Ford' -or $_.Falla.Tipo -ne 'caja' }).Count -and $ui.btnFamaLimpiar.Visibility -eq 'Visible') "Ford y caja: $(@($en | ForEach-Object Titulo) -join ', ')"
    Save-Captura '30c-fama-ford-caja'
    Invoke-Clic $ui.btnFamaLimpiar; Wait-Cartas; Test-Que (@($ui.icFama.ItemsSource).Count -eq 97 -and $ui.btnFamaLimpiar.Visibility -eq 'Collapsed') 'Quitar filtros vuelve a mostrar todas'
    $bt = $null; $cola = New-Object System.Collections.Queue; $cola.Enqueue($ui.icFama); while ($cola.Count -and -not $bt) { $z = $cola.Dequeue(); if ($z -is [System.Windows.Controls.Button] -and $z.Tag -eq 'fama|thp|Peugeot|208') { $bt = $z }; for ($i = 0; $i -lt [System.Windows.Media.VisualTreeHelper]::GetChildrenCount($z); $i++) { $cola.Enqueue([System.Windows.Media.VisualTreeHelper]::GetChild($z, $i)) } }
    Invoke-Clic $bt; Wait-Ui 200
    Test-Que ($ui.svFama.Visibility -eq 'Visible' -and $ui.gdFamaLista.Visibility -eq 'Collapsed' -and $ui.txtFamaTitulo.Text -eq 'Peugeot 208' -and $ui.txtFamaSolo.Text -like 'El problema es de: *' -and $ui.txtFamaSoloPie.Text -like '*son de esa versión*' -and @($ui.icFamaEnlaces.ItemsSource).Count -eq 2 -and @($ui.icFamaOtras.ItemsSource).Count -eq 3) "Al tocar el 208 se abre: $($ui.txtFamaPie.Text) · $($ui.txtFamaCorta.Text) · también $(@($ui.icFamaOtras.ItemsSource)[0].Texto)"
    Save-Captura '30d-fama-208'; $ui.svFama.ScrollToEnd(); Save-Captura '30e-fama-208-abajo'
    $visto = @(); foreach ($i in 1..97) { $visto += $script:FamaGrande; if (-not $ui.avFama.Auto -or -not $ui.avFama.Zona -or -not $ui.txtFamaMirar.Text) { $malF += $script:FamaGrande }; Invoke-Clic $ui.btnFamaSigue }
    Test-Que ($malF.Count -eq 0 -and @($visto | Select-Object -Unique).Count -eq 97 -and $script:FamaGrande -eq 'thp|Peugeot|208') "Con «Siguiente» se recorren las 97 $($malF -join ', ')"
    Test-Que (-not @([McKayCarScan.MalaFama]::Todos | Where-Object { -not $_.Zona }).Count -and @([McKayCarScan.MalaFama]::Todos | Where-Object { $_.Imagen -and $_.OtrosAnios -and -not [McKayCarScan.Imagenes]::EsSimbolo($_.Imagen) -and [McKayCarScan.Imagenes]::Buscar($_.Imagen).EsModelo -ne $_.Modelo }).Count -eq 0) "Cada falla marca una parte del auto; si la foto es de otros años, es del mismo modelo ($(@([McKayCarScan.MalaFama]::Todos | Where-Object { [McKayCarScan.Imagenes]::EsSimbolo($_.Imagen) }).Count) sin imagen)"
    Show-FamaGrande 'kuga|Ford|Kuga'; Wait-Ui 600; Test-Que ($ui.avFama.Barrido -eq 1 -and $ui.avFama.Traza -eq 1 -and $ui.avFama.Sale -in 'derecha', 'abajo') "El holograma con su línea hacia el panel ($($ui.avFama.Sale))"; Save-Captura '30f-fama-kuga'
    $k = 0; foreach ($x in 'direccion|Peugeot|307', 'direccion|Citroën|C4', 'correa-ds|DS|3', 'mini|Mini|Cooper S', 'correa-seca-208|Peugeot|208', 'dpf-toyota|Toyota|Hilux', 'amarok-iny|Volkswagen|Amarok') { $k++; Show-FamaGrande $x; Test-Que ($script:FamaGrande -eq $x -and $ui.txtFamaMirar.Text) "$($ui.txtFamaTitulo.Text): $($ui.txtFamaPie.Text) · $($ui.txtFamaCorta.Text)"; Save-Captura "30g$k-fama-nuevo" }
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
    Save-Captura '20c-auto-foto'; $ui.tabAutoDentro.IsChecked = $true; Wait-Ui 700; Test-Que ($ui.avAuto.Barrido -eq 1) 'Y se ve el holograma'; Save-Captura '20d-auto-holograma'
    Invoke-Clic $ui.btnAutoSigue; Test-Que ($script:AutoGrande -eq $gh[1].Id) 'Pasa al siguiente'
    $malA = @(foreach ($x in [McKayCarScan.Imagenes]::Todas) { Show-AutoGrande $x.Id; if ($ui.avAuto.Auto -ne $x.Id -or ((Test-Lineas $x.Id) -and -not [McKayCarScan.Imagenes]::Dentro($x.Id)) -or -not $ui.txtAutoMotores.Text) { $x.Id } }); Test-Que ($malA.Count -eq 0) "Todos los autos tienen su holograma $($malA -join ', ')"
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
    Test-Que ($ui.spLicencias.Visibility -eq 'Collapsed' -and -not $ui.btnPagina.IsEnabled -and -not $ui.btnPrivacidad.IsEnabled -and $ui.txtCreditos.Text -like '*2026 PDC. Gratuito y hecho para ayudar*') 'Los créditos son una sola caja, y las licencias están atrás de un botón'
    $ui.cdCreditos.BringIntoView(); Save-Captura '11c-creditos'
    Invoke-Clic $ui.btnLicencias; Wait-Ui 200; Test-Que ($ui.spLicencias.Visibility -eq 'Visible') 'Y se abren'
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
    Save-Modelo 'Renault' 'Clio' $null; Wait-Tarea 40; Wait-Ui 200; Test-Que ($ui.cdAvisos.Visibility -eq 'Collapsed') 'Un auto sin avisos no muestra el cartel'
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
    Test-Que ($de.Count -eq 1 -and $de[0].Estado -eq 'Lectura completa' -and $de[0].Km -eq 'Tablero: 87.450 km' -and $ui.txtHistAviso.Text -like 'Traje*' -and (Test-Path (Join-Path $script:EscritorioDe 'McKay-CarScan lectura 2026-12-24 110604.txt'))) "Las que estaban sueltas en el Escritorio se copian a la carpeta: $($ui.txtHistAviso.Text)"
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
    # Otro idioma: se ofrece, se explica, y con «Ahora no» no insiste
    [McKayCarScan.Obd]::OfrecerEnVirtual = $true; Connect-Virtual 'sano'; $av = $Ses.Obd.Elm.Canal.Dentro.Auto; $av.Modulos.RemoveAll([Predicate[McKayCarScan.ModuloVirtual]] { param($m) $m.Pide -in '713', '714', '715' }) | Out-Null; $Ses.OlvidarLoDeHoy(); $null = Invoke-Revision '' ''
    Show-Seccion 'cdFallas'; Test-Que ($ui.spIdioma.IsVisible -and $ui.txtIdiomaQue.Text -like '*Los Volkswagen de algunos años*' -and $ui.txtIdiomaQue.Text -like '*no borra ni cambia nada*') "Ofrece otro idioma y lo explica: $($ui.txtIdiomaQue.Text)"; $ui.spIdioma.BringIntoView(); Wait-Ui 200; Save-Captura '25h-otro-idioma'
    Invoke-Clic $ui.btnIdioma; Wait-Tarea 40; Test-Que (-not $ui.spIdioma.IsVisible -and $script:Revision.IdiomaNota -like 'Se probó otro idioma*') "Lo prueba una sola vez: $($script:Revision.IdiomaNota) $($ui.txtIdiomaMal.Text)"
    $null = Invoke-Revision '' ''; Show-Seccion 'cdFallas'; $o1 = $ui.spIdioma.IsVisible; Invoke-Clic $ui.btnIdiomaNo; Test-Que ($o1 -and -not $ui.spIdioma.IsVisible -and $ui.txtTira.Text -notlike '*otro idioma*') 'Con «Ahora no», no insiste'
    [McKayCarScan.Obd]::OfrecerEnVirtual = $false
    Write-Host '--- Aprender con Claude'
    Remove-Item -LiteralPath $CarpetaPuente -Recurse -Force -ErrorAction SilentlyContinue
    Invoke-Clic $ui.btnDesconectar; Show-Pagina 'navPuente'; Test-Que ($ui.btnPuConectar.Visibility -eq 'Visible' -and $ui.btnPu.Visibility -eq 'Collapsed' -and $ui.cdPuListas.Visibility -eq 'Collapsed' -and $ui.cdPuVivo.Visibility -eq 'Collapsed' -and $ui.cdPuDice.Visibility -eq 'Collapsed' -and $ui.bxTira.Visibility -eq 'Collapsed' -and @($ui.icPuPasos.ItemsSource)[0].Letra -eq $Pal.INK) 'Sin conectar solo ofrece ir a conectar, y muestra los pasos con el primero marcado'
    Connect-Virtual 'fiesta'; Show-Pagina 'navPuente'; Test-Que ($ui.btnPu.Visibility -eq 'Visible' -and $ui.cdPuDice.Visibility -eq 'Collapsed' -and $ui.cdPuClaude.Visibility -eq 'Collapsed' -and @($ui.cbPuLista.ItemsSource).Count -ge 4 -and $ui.txtPuLista.Text) "Conectado se puede empezar, y hay $(@($ui.cbPuLista.ItemsSource).Count) listas para este auto"
    Test-Que ($ui.spPuKm.Visibility -eq 'Visible' -and @($ui.icPuPasos.ItemsSource)[1].VerHecho -eq 'Visible' -and @($ui.icPuPasos.ItemsSource)[2].Letra -eq $Pal.INK) 'Ya está revisado: el paso que sigue es anotar los km, ahí mismo'
    $ui.txtPuKm.Text = 'no sé'; Invoke-Clic $ui.btnPuKm; $x = $ui.spPuKm.Visibility; $ui.txtPuKm.Text = '45.400'; Invoke-Clic $ui.btnPuKm; Wait-Ui 100
    Test-Que ($x -eq 'Visible' -and $ui.spPuKm.Visibility -eq 'Collapsed' -and $script:Revision.KmTablero -eq '45.400' -and $ui.txtKm.Text -eq '45.400' -and @($ui.icPuPasos.ItemsSource)[2].Nombre -eq 'El tablero marca 45.400 km' -and @($ui.icPuPasos2.ItemsSource)[0].Letra -eq $Pal.INK) "Los km se anotan ahí: $(@($ui.icPuPasos.ItemsSource)[2].Nombre)"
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
    Test-Que ((Test-Claude) -and $ui.pgInicio.IsVisible -and $(if ($w -ge 1234) { $ui.gdPaginas.ActualWidth -lt $antes - 300 } else { $ui.gdPaginas.ActualWidth -eq $antes })) "Se abre al costado, sin cambiar de pantalla (ventana de $([int]$w))"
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
    $tenia = Test-Path $SinEntrada; $ui.chkEntrada.IsChecked = $false; Invoke-Clic $ui.chkEntrada; Test-Que (Test-Path $SinEntrada) 'En Ajustes se puede sacar la entrada'
    $ui.chkEntrada.IsChecked = $true; Invoke-Clic $ui.chkEntrada; Test-Que (-not (Test-Path $SinEntrada)) 'Y volver a ponerla'; if ($tenia) { [IO.File]::WriteAllText($SinEntrada, '') }
    if ($env:CARSCAN_ROMPER) { . $env:CARSCAN_ROMPER }
} catch {
    $Fallas.Add("Error inesperado: $($_.Exception.Message) $($_.InvocationInfo.PositionMessage)")
    Write-Host $_
}
$Win.Close()
if ($Fallas.Count) { Write-Host "FALLARON $($Fallas.Count) pruebas:"; $Fallas | ForEach-Object { Write-Host " - $_" }; exit 1 }
Write-Host 'Todas las pruebas de la ventana pasaron.'
exit 0

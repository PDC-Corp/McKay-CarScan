# MCKAY CARSCAN - Prueba de romper la app: toca cualquier cosa, en cualquier orden, como alguien muy apurado
# Copyright (c) 2026 PDC. Licencia GPL-3.0. La llama la app cuando corre con -Prueba (variable CARSCAN_ROMPER); no va en el .zip.
# Solo toca lo que una persona podría tocar: lo que está a la vista y prendido.

# Nada de afuera: lo que abriría un programa, una página o una ventana de Windows se anota y listo
$script:Afuera = New-Object System.Collections.ArrayList
function Start-Process { [void]$script:Afuera.Add(($args -join ' ')) }
function Show-Dialogo($Dialogo) { $false }
$Azar = New-Object Random $(if ($env:CARSCAN_SEMILLA) { [int]$env:CARSCAN_SEMILLA } else { 11 })
$Raros = 'AB123CD', '', 'zzz', "a'b`"c;<&>|{}[]`$x", '../../..\\con:*?', ('9' * 60), '-5', '87.420', '1e9', 'ñandú 😀', '   ', 'P0420', 'gol', '192.168.0.10:x', ('x ' * 200)

function Get-Tocables {
    $r = New-Object System.Collections.ArrayList; $cola = New-Object System.Collections.Stack; $cola.Push($Win.Content)
    # Con un cartel abierto encima, lo de abajo no se puede tocar
    if ($ui.bxFicha.Visibility -eq 'Visible') { $cola.Clear(); $cola.Push($ui.bxFicha) }
    while ($cola.Count) {
        $z = $cola.Pop()
        if ($z -is [System.Windows.UIElement] -and (-not $z.IsVisible -or -not $z.IsEnabled)) { continue }
        if ($z -is [System.Windows.Controls.ComboBox] -or $z -is [System.Windows.Controls.ListBox] -or ($z -is [System.Windows.Controls.TextBox] -and -not $z.IsReadOnly)) { [void]$r.Add($z); continue }
        if ($z -is [System.Windows.Controls.DataGrid]) { continue }
        if ($z -is [System.Windows.Controls.Primitives.ButtonBase] -and $z -isnot [System.Windows.Controls.Primitives.RepeatButton]) { [void]$r.Add($z) }
        for ($i = 0; $i -lt [System.Windows.Media.VisualTreeHelper]::GetChildrenCount($z); $i++) { $cola.Push([System.Windows.Media.VisualTreeHelper]::GetChild($z, $i)) }
    }
    , $r
}
function Get-NombreDe($z) { $n = $z.Name; if (-not $n) { $n = if ($z.Tag -is [string]) { $z.Tag } elseif ($z.Content -is [string]) { $z.Content } else { $z.GetType().Name } }; "$n" }

$Largo = if ($env:CARSCAN_SEMILLA -eq '11') { 80 } else { 45 }
$script:Rastro = New-Object System.Collections.Generic.List[string]
$script:Rotas = @{}
$script:Tocados = @{}
function Add-Rota([string]$Que) {
    $k = ($Que -split "`n")[0]
    if (-not $script:Rotas.ContainsKey($k)) { $script:Rotas[$k] = "$Que`n        antes: $(@($script:Rastro | Select-Object -Last 8) -join ' > ')" }
}
function Invoke-Azar([int]$Veces, [int]$Segundos, [string[]]$NoTocar = @()) {
    $fin = (Get-Date).AddSeconds($Segundos); $n = 0
    while ($n -lt $Veces -and (Get-Date) -lt $fin) {
        $l = Get-Tocables; if (-not $l.Count) { Add-Rota 'No quedó nada para tocar en la pantalla'; break }
        # La mitad de las veces se cambia de pantalla o se toca algo nuevo; así se llega a todos lados
        $nuevos = @($l | Where-Object { -not $script:Tocados.ContainsKey((Get-NombreDe $_)) })
        $z = if ($nuevos.Count -and $Azar.Next(3) -gt 0) { $nuevos[$Azar.Next($nuevos.Count)] } else { $l[$Azar.Next($l.Count)] }
        $nombre = Get-NombreDe $z
        if ($nombre -in 'btnMin', 'btnCerrar' -or $nombre -in $NoTocar) { $script:Tocados[$nombre] = 1; continue }
        $n++; $script:Tocados[$nombre] = 1 + [int]$script:Tocados[$nombre]
        $antes = $Error.Count
        try {
            if ($z -is [System.Windows.Controls.ComboBox]) { if ($z.Items.Count) { $k = $Azar.Next($z.Items.Count); $script:Rastro.Add("$nombre=$k"); $z.SelectedIndex = $k } }
            elseif ($z -is [System.Windows.Controls.ListBox]) { if ($z.Items.Count) { $k = $Azar.Next(-1, $z.Items.Count); $script:Rastro.Add("$nombre=$k"); $z.SelectedIndex = $k } }
            elseif ($z -is [System.Windows.Controls.TextBox]) { $t = $Raros[$Azar.Next($Raros.Count)]; $script:Rastro.Add("$nombre«$($t.Substring(0, [Math]::Min(12, $t.Length)))»"); $z.Text = $t }
            else {
                $script:Rastro.Add($nombre)
                if ($z -is [System.Windows.Controls.RadioButton]) { $z.IsChecked = $true } elseif ($z -is [System.Windows.Controls.Primitives.ToggleButton]) { $z.IsChecked = -not $z.IsChecked }
                Invoke-Clic $z
            }
            if ($Azar.Next(4) -eq 0) { Wait-Ui $Azar.Next(20, 900) } else { Wait-Ui 15 }
        } catch { Add-Rota "$($_.Exception.Message) $($_.InvocationInfo.PositionMessage)" }
        for ($i = 0; $i -lt $Error.Count - $antes; $i++) { Add-Rota "$($Error[$i].Exception.Message) $($Error[$i].InvocationInfo.PositionMessage)" }
    }
    $n
}
function Stop-Todo {
    $ui.bxFicha.Visibility = 'Collapsed'
    if ($script:Tarea -and ($script:Tarea.Bateria -or $script:PuAbierta)) { $script:Tarea.T.Cancelada = $true }
    Wait-Tarea 240; if ($script:Tarea) { Add-Rota 'Una tarea no terminó en 4 minutos' }; Stop-Vivo      # los toques pueden haber empezado a copiar un auto: en una máquina lenta tarda más de un minuto
}
# Lo que no entra en su lugar y sale cortado
function Get-Cortados {
    $r = @(); $cola = New-Object System.Collections.Stack; $cola.Push($Win.Content)
    while ($cola.Count) {
        $z = $cola.Pop()
        if ($z -is [System.Windows.UIElement] -and -not $z.IsVisible) { continue }
        if ($z -is [System.Windows.Controls.TextBlock]) {
            if ($z.Text -and $z.TextTrimming -eq 'None' -and $z.ActualWidth -gt 0 -and [System.Windows.Controls.Primitives.LayoutInformation]::GetLayoutClip($z)) { $r += "«$($z.Text.Substring(0, [Math]::Min(40, $z.Text.Length)))»" }
            continue
        }
        if ($z -is [System.Windows.Controls.TextBox] -or $z -is [System.Windows.Controls.DataGrid]) { continue }
        for ($i = 0; $i -lt [System.Windows.Media.VisualTreeHelper]::GetChildrenCount($z); $i++) { $cola.Push([System.Windows.Media.VisualTreeHelper]::GetChild($z, $i)) }
    }
    $r
}

Write-Host '--- Textos cortados, en cada pantalla y tamaño'
Connect-Virtual 'piezas'
foreach ($tam in @(1240, 760), @(1000, 620), @(860, 480)) {
    $Win.MinWidth = 600; $Win.MinHeight = 400; $Win.Width = $tam[0]; $Win.Height = $tam[1]; Wait-Ui 300
    $malos = @(); foreach ($n in $Navs) { Show-Pagina $n; Wait-Ui 250; foreach ($c in @(Get-Cortados)) { $malos += "$n $c" } }
    Test-Que ($malos.Count -eq 0) "Con la ventana de $($tam[0]) x $($tam[1]) no hay textos cortados $($malos -join ' / ')"
}
foreach ($an in 1240, 1000) {
    $Win.Width = $an; $Win.Height = 760; Wait-Ui 300
    Show-Claude; Wait-Ui 400; $malos = @(); foreach ($n in $Navs) { Show-Pagina $n; Wait-Ui 250; foreach ($c in @(Get-Cortados)) { $malos += "$n $c" } }; Hide-Claude
    Test-Que ($malos.Count -eq 0) "Con la charla de Claude al costado tampoco ($an) $($malos -join ' / ')"
}
$Win.Width = 1240; Wait-Ui 300

Write-Host '--- Tocar cualquier cosa en cualquier orden'
[McKayCarScan.Historial]::IncluirVirtuales = $true
$Error.Clear(); $total = 0
$reloj = [Diagnostics.Stopwatch]::StartNew(); function Write-Va([string]$Que) { Write-Host "  $Que`: van $total toques, $([int]$reloj.Elapsed.TotalSeconds) s" }
Invoke-Clic $ui.btnDesconectar; Wait-Ui 200; $total += Invoke-Azar 170 $Largo; Stop-Todo; Write-Va 'sin auto'
foreach ($id in 'fallas', 'usada', 'viejo') { Connect-Virtual $id; $total += Invoke-Azar 170 $Largo; Stop-Todo; Write-Va $id }
# Con un Claude que pregunta sin parar mientras se toca cualquier cosa: nadie se queda sin su turno
Connect-Virtual 'fiesta'; Show-Claude; $script:ClN = 0; $pedidos = '? 010C 0105', 'decir Hola', "a 720 728`r`n? 22F190", 'preguntar ¿Anda? | Sí | No', 'repetir 20 0.1 010D', 'pedir puerta', '? 04', 'cerrar'
$claude = New-Object System.Windows.Threading.DispatcherTimer; $claude.Interval = [TimeSpan]::FromMilliseconds(1300)
$claude.Add_Tick({ if ($Ses.Claude.Abierta) { $script:ClN++; try { [IO.File]::WriteAllText((Join-Path $CarpetaPuente "pedidos\azar$($script:ClN).txt"), $pedidos[$script:ClN % $pedidos.Count]) } catch { } } }); $claude.Start()
$total += Invoke-Azar 170 $Largo; $claude.Stop(); Write-Va 'con Claude'; Stop-Todo; $ses0 = $Ses.Claude.Estado.Respuestas
Connect-Virtual 'fiesta'; <# los toques pueden haberle elegido otro modelo a este chasis: lo que importa es que se lo lea #> Test-Que ($script:Revision -and $script:Revision.Vin -like '3FADP4BJ*' -and $script:Revision.Auto.Reconocido) "Después de $($script:ClN) pedidos de Claude en el medio, la app lee igual ($(if ($script:Revision) { "$($script:Revision.Auto.Titulo), $($script:Revision.Auto.Como)" } else { "sin revisión: $($ui.txtConError.Text) $($ui.txtRevPaso.Text)" }))"; Hide-Claude
# Un lectura guardada, que contesta distinto que un auto
Start-Todo $false @('registro', $reg); Wait-Tarea 60; $total += Invoke-Azar 120 $Largo; Stop-Todo
foreach ($r in $script:Rotas.Values) { Write-Host "  ROTA $r" }
Test-Que ($script:Rotas.Count -eq 0) "Con $total toques al azar no se rompe nada ($($script:Tocados.Count) botones y casillas distintos)"
$sinTocar = @($ui.Keys | Where-Object { $ui[$_] -is [System.Windows.Controls.Primitives.ButtonBase] -and -not $script:Tocados.ContainsKey($_) -and $_ -notin 'btnMin', 'btnCerrar' })
Write-Host "  Sin tocar: $($sinTocar -join ', ')"
Write-Host "  Hubiera abierto afuera: $(@($script:Afuera | Select-Object -Unique).Count) cosas distintas"
# Y después de todo eso, la app sigue andando igual
if ($Win.WindowState -ne 'Normal') { $Win.WindowState = 'Normal' }
Connect-Virtual 'sano'; $ui.txtPatente.Text = ''; $rv = Invoke-Revision '' ''
Test-Que ($rv -and $rv.Resultado -eq 'ok' -and $ui.spResultado.Visibility -eq 'Visible') "Después del lío, el auto sano sigue dando verde ($($rv.ResultadoTexto))"
Connect-Virtual 'fallas'; Test-Que ($script:Revision.Resultado -eq 'problema' -and $script:Revision.Juntos().Count -eq 3) 'Y el que tiene fallas, rojo con sus tres códigos'
Remove-Item Function:\Start-Process

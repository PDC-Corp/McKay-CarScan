# MCKAY CARSCAN - Las pantallas que saca ci\Vistazo.ps1. La llama la app con -Prueba (variable CARSCAN_VISTAZO); no va en el .zip
# Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE).
$Error.Clear()
# La pantalla del runner es chica (1024 de ancho): se achica el contenido para que la ventana mida, por dentro, lo mismo que en una compu de verdad
$script:Esc = 1.0
function Set-Tam([double]$Ancho, [double]$Alto) {
    $script:Esc = [Math]::Min(1.0, [Math]::Min(1036.0 / $Ancho, 730.0 / $Alto)); $Win.MinWidth = 400; $Win.MinHeight = 300
    $Win.Content.LayoutTransform = if ($script:Esc -lt 1) { New-Object System.Windows.Media.ScaleTransform $script:Esc, $script:Esc } else { [System.Windows.Media.Transform]::Identity }
    $Win.Width = $Ancho * $script:Esc; $Win.Height = $Alto * $script:Esc; $Win.UpdateLayout(); Wait-Ui 400
}
function Save-Captura([string]$Nombre) {
    Wait-Ui 350; $e = 1 / $script:Esc
    $rtb = New-Object System.Windows.Media.Imaging.RenderTargetBitmap([int]($Win.ActualWidth * $e), [int]($Win.ActualHeight * $e), (96 * $e), (96 * $e), [System.Windows.Media.PixelFormats]::Pbgra32); $rtb.Render($Win)
    $enc = New-Object System.Windows.Media.Imaging.PngBitmapEncoder; $enc.Frames.Add([System.Windows.Media.Imaging.BitmapFrame]::Create($rtb))
    $fs = [IO.File]::Create((Join-Path $Capturas "$Nombre.png")); $enc.Save($fs); $fs.Close(); Write-Host "  (captura $Nombre)"
}
function Step([string]$Que, [scriptblock]$Hacer) { try { & $Hacer } catch { Write-Host "  MAL $Que`: $($_.Exception.Message) $($_.InvocationInfo.PositionMessage)" } }
$cuales = if ($env:CARSCAN_ESCENAS) { $env:CARSCAN_ESCENAS -split ',' } else { @('todo') }
function Va([string]$x) { $cuales -contains 'todo' -or $cuales -contains $x }
Set-Tam 1240 760
Step 'arrancar' {
    Add-Type -ReferencedAssemblies WindowsBase -TypeDefinition @'
using System; using System.Collections.Generic; using System.Reflection; using System.Threading; using System.Windows.Threading;
public static class Vigia {
    public static readonly Dictionary<string,int> Cuenta = new Dictionary<string,int>(); public static bool Salto; static DispatcherFrame f; static DateTime desde; static Dispatcher d; static Timer t; static PropertyInfo nombre = typeof(DispatcherOperation).GetProperty("Name", BindingFlags.NonPublic | BindingFlags.Instance);
    public static void Enganchar(Dispatcher x) { d = x; x.Hooks.OperationStarted += delegate(object s, DispatcherHookEventArgs e) { string k = e.Operation.Priority + " " + (nombre == null ? "" : nombre.GetValue(e.Operation, null)); lock (Cuenta) { int n; Cuenta.TryGetValue(k, out n); Cuenta[k] = n + 1; } }; t = new Timer(delegate { var g = f; if (g != null && (DateTime.UtcNow - desde).TotalSeconds > 6) { f = null; Salto = true; d.BeginInvoke(DispatcherPriority.Send, new Action(delegate { g.Continue = false; })); } }, null, 500, 500); }
    public static void Empieza(DispatcherFrame x) { lock (Cuenta) Cuenta.Clear(); Salto = false; desde = DateTime.UtcNow; f = x; }
    public static void Termina() { f = null; }
    public static string Que() { var l = new List<string>(); lock (Cuenta) foreach (var k in Cuenta) l.Add(k.Value + " x " + k.Key); return string.Join(" | ", l.ToArray()); }
}
'@
    [Vigia]::Enganchar($Win.Dispatcher); $script:tics = 0; $Reloj.Add_Tick({ $script:tics++ }); $script:Donde = ''; $script:Saltos = 0
    function Wait-DeVerdad([int]$Ms) {
        $f = New-Object System.Windows.Threading.DispatcherFrame; $tm = New-Object System.Windows.Threading.DispatcherTimer; $tm.Interval = [TimeSpan]::FromMilliseconds($Ms); $tm.Tag = $f; $tm.Add_Tick({ param($s) $s.Stop(); $s.Tag.Continue = $false }); $tm.Start()
        $antes = $script:tics; [Vigia]::Empieza($f); [System.Windows.Threading.Dispatcher]::PushFrame($f); [Vigia]::Termina()
        if ([Vigia]::Salto) { $script:Saltos++; if ($script:Saltos -le 8) { Write-Host "  COLGADA en $($script:Donde), espera de $Ms ms, reloj de la espera prendido $($tm.IsEnabled), reloj de la app $($script:tics - $antes) (prendido $($Reloj.IsEnabled)), tarea $([bool]$script:Tarea) terminada $($script:Tarea.T.Terminada): $([Vigia]::Que())" } ; $tm.Stop() }
    }
    $script:Esc = 1.0; $Win.Content.LayoutTransform = [System.Windows.Media.Transform]::Identity; $Win.Width = 1240; $Win.Height = 760; Wait-Ui 500
    Set-Item function:Wait-Ui { param([int]$Ms) Wait-DeVerdad $Ms }
    foreach ($v in 1..40) {
        $script:Donde = "$v conectar"; Connect-Virtual 'sano'; $av = $Ses.Obd.Elm.Canal.Dentro.Auto; $de = $av.Ecus[0].Pids[0x0C]; $av.Quieto = $true; $av.Ecus[0].Pids[0x0C] = [byte[]](0, 0)
        $script:Donde = "$v revisar"; [void](Invoke-Revision '' ''); $script:Donde = "$v tira"; Show-Seccion 'cdMotorInforme'; Wait-Ui 300; Invoke-Clic $ui.btnTira; Wait-Tarea 10; $av.Ecus[0].Pids[0x0C] = $de
        $script:Donde = "$v sumar"; Invoke-Clic $ui.btnSumarMotor; Wait-Tarea 6; if ($script:Tarea) { Write-Host "  TRABADA $v" }
        if ($v % 10 -eq 0) { Write-Host "  van $v, colgadas $($script:Saltos)" }
    }
    Write-Host "  «Ya lo arranqué»: $($script:Saltos) colgadas"
    exit 0
}
Step 'entrada' {
    Write-Host "  La entrada arranca: $(Set-Entrada)"; foreach ($t in 300, 700, 1300, 1700, 2200, 2750, 3700, 3950, 4200, 4500) { $ui.gaFondo.Cuadro($t, $true); Wait-Ui 60; Save-Captura "a0-entrada-$t" }; $ui.gaFondo.Saltear()
    [void](Set-Entrada); $r = [Diagnostics.Stopwatch]::StartNew(); $ui.gaFondo.Andar(); while ($ui.gaFondo.Entrando -and $r.ElapsedMilliseconds -lt 9000) { Wait-Ui 20 }; Write-Host "  Andando sola tardó $($r.ElapsedMilliseconds) ms"
}
Step 'inicio' { Save-Captura 'a1-inicio'; $ui.pgInicio.ScrollToEnd(); Save-Captura 'a2-inicio-abajo'; $ui.pgInicio.ScrollToHome(); foreach ($n in 'navRevisar', 'navErrores', 'navVivo') { Show-Pagina $n; Save-Captura "a5-nada-$n" } }
Step 'corolla' {
    Show-Pagina 'navInicio'; $ui.rbVirtual.IsChecked = $true; $ui.cbVirtual.SelectedItem = @($ui.cbVirtual.Items | Where-Object { $_.Tag -eq 'fallas' })[0]; Invoke-Clic $ui.btnConectar
    for ($i = 0; $i -lt 300 -and $ui.spInicioLee.Visibility -ne 'Visible'; $i++) { Wait-Ui 20 }; Wait-Ui 500; $script:SinEspera = $true; Save-Captura 'b0-leyendo'; $script:SinEspera = $false; Wait-Tarea 60
    Save-Captura 'b1-resultado'
    foreach ($n in 1..5) { $ui.pgRevisar.ScrollToVerticalOffset(620 * $n); Save-Captura "b2-resultado-$n" }
    $ui.pgRevisar.ScrollToHome(); $ui.ccAuto.Content.Mover(1); Save-Captura 'b3-la-que-sigue'
    Show-Pagina 'navErrores'; Save-Captura 'c1-errores'; $ui.lstCodigos.SelectedIndex = 2; Save-Captura 'c2-errores-otro'
    Show-Pagina 'navVivo'; Invoke-Clic $ui.btnVivo; Wait-Ui 4500; Save-Captura 'd1-vivo'; $ui.tabVivoMezcla.IsChecked = $true; Wait-Ui 3000; Save-Captura 'd2-vivo-mezcla'; $ui.tabVivoTodo.IsChecked = $true; Wait-Ui 3500; Save-Captura 'd3-vivo-todo'; $ui.tabVivoImportante.IsChecked = $true; Invoke-Clic $ui.btnVivo
    Invoke-Clic $ui.btnBateria; Save-Captura 'd4-bateria-antes'; Invoke-Clic $ui.btnBatEmpezar; Wait-Tarea 60; Save-Captura 'd5-bateria'; Invoke-Clic $ui.btnBatCerrar
    Show-Seccion 'cdFicha'; Save-Captura 'e1-ficha'; Invoke-Clic $ui.btnTecnico; $ui.icModo06.BringIntoView(); Save-Captura 'e2-ficha-tecnico'
    Show-Pagina 'navInicio'; Save-Captura 'a3-inicio-conectado'; Show-Seccion 'cdKmInforme'; Save-Captura 'f0-km-corolla'
    Copy-Item $Ses.UltimoInforme (Join-Path $Capturas 'informe.html')
}
Step 'fiesta' { Connect-Virtual 'fiesta'; Save-Captura 'f1-fiesta'; Show-Seccion 'cdKmInforme'; Save-Captura 'f2-km'; Show-Seccion 'cdCompuInforme'; Save-Captura 'f4-compu' }
Step 'escuchar' {
    Show-Pagina 'navOir'; Wait-Garage; Save-Captura 'o0-sin-conectar'; Connect-Virtual 'c3'; Show-Pagina 'navOir'; Wait-Garage; Save-Captura 'o1-antes'; Invoke-Clic $ui.btnOir; Wait-Tarea 90; $ui.pgOir.ScrollToHome(); Wait-Garage; Save-Captura 'o2-listo'
    $ui.cdOirDatos.BringIntoView(); Save-Captura 'o3-datos'; foreach ($i in $ui.cbAprender.Items) { if ($i.Tag -eq 'puerta') { $ui.cbAprender.SelectedItem = $i } }; 0..2 | ForEach-Object { Invoke-Clic $ui.btnAprender; Wait-Tarea 40 }; $ui.cdAprender.BringIntoView(); Save-Captura 'o4-aprendio'
    Connect-Virtual 'palio'; Invoke-Clic $ui.btnElegirModelo; $ui.txtChasis.Text = '9BD196270H1123456'; Wait-Ui 200; $ui.bxElegir.BringIntoView(); Save-Captura 'o5-chasis-escrito'; Invoke-Clic $ui.btnGuardarModelo; Wait-Tarea 40; $ui.pgRevisar.ScrollToHome(); Save-Captura 'o6-palio'
}
Step 'puente' {
    function Wait-Pu([scriptblock]$Que, [int]$Veces = 150) { for ($i = 0; $i -lt $Veces -and -not (& $Que); $i++) { Wait-Ui 100 }; Wait-Ui 400 }
    function Set-Pedido([string]$N, [string]$T) { [IO.File]::WriteAllText((Join-Path $CarpetaPuente "pedidos\$N.txt"), ($T -replace "`r?`n", "`r`n")) }
    Show-Pagina 'navPuente'; Wait-Garage; Save-Captura 'u0-sin-conectar'; Connect-Virtual 'palio'; [McKayCarScan.Modelos]::Elegir('', '', 'Fiat', 'Palio', '', ''); [void]$Ses.Completar('', '', ''); Show-Revision $Ses.Ultima
    Show-Pagina 'navPuente'; Wait-Garage; Save-Captura 'u1-faltan-los-km'; $ui.txtPuKm.Text = '156.635'; Invoke-Clic $ui.btnPuKm; Wait-Garage; Save-Captura 'u2-listo-para-empezar'
    Invoke-Clic $ui.btnPu; Wait-Pu { $Ses.Puente.Prendido }; Save-Captura 'u3-abierto'
    Set-Pedido '001' "decir Hola. Son 4 etapas y unos 20 minutos. Voy de a una cosa por vez.`npaso 1 de 4 Escuchar el tablero`n? 0100 0105`nescuchar`npaso 2 de 4 Puertas y luces`npedir puerta`n? 0105"
    Wait-Pu { $Ses.Puente.Trabajando }; Save-Captura 'u4-preguntando'; Wait-Pu { $ui.btnPuListo.Visibility -eq 'Visible' }; Save-Captura 'u5-puerta'; Invoke-Clic $ui.btnPuListo; Wait-Pu { $Ses.Puente.Ultima }; Save-Captura 'u6-claude-mira'
    Set-Pedido '002' "preguntar ¿Se prendió alguna luz en el tablero cuando abriste? | Sí | No | No me fijé"; Wait-Pu { $ui.spPuOpciones.Children.Count -eq 3 }; Save-Captura 'u7-pregunta'; Invoke-Clic $ui.spPuOpciones.Children[0]; Wait-Ui 600
    $ui.txtPuEscribir.Text = 'Se prendió la del cinturón también'; Invoke-Clic $ui.btnPuMandar; Wait-Ui 300
    Set-Pedido '003' "decir Perfecto, eso ayuda. Ahora vamos con el motor.`npaso 3 de 4 Con el motor en marcha`npedir apagar`npreguntar ¿Cómo quedó el tablero?"; Wait-Pu { $Ses.Puente.Dibujo -eq 'apagar' }; Save-Captura 'u8-apagar'
    Wait-Pu { $Ses.Puente.Libre }; Save-Captura 'u9-escribir'; $ui.txtPuEscribir.Text = 'Con las luces prendidas'; Invoke-Clic $ui.btnPuMandar; Wait-Ui 500
    foreach ($p in 'giro-izquierdo', 'freno', 'cinturon') { Set-Pedido "1$p" "pedir $p"; Wait-Pu { $Ses.Puente.Dibujo -eq $p -and $Ses.Puente.Pide }; Save-Captura "v-$p"; Invoke-Clic $ui.btnPuListo; Wait-Ui 700 }
    Invoke-Clic $ui.btnPuVerVivo; Save-Captura 'w0-lo-que-se-pregunta'; Invoke-Clic $ui.btnPuCortar; Wait-Tarea 30; $ui.pgPuente.ScrollToHome(); Wait-Garage; Save-Captura 'w1-terminado'; $ui.pgPuente.ScrollToEnd(); Save-Captura 'w2-listas'
    Set-Tam 1000 700; Show-Pagina 'navPuente'; Invoke-Clic $ui.btnPu; Wait-Pu { $Ses.Puente.Prendido }; Set-Pedido '001' "paso 1 de 2 Probar`npedir bajas"; Wait-Pu { $ui.btnPuListo.Visibility -eq 'Visible' }; Save-Captura 'w3-chica'; Invoke-Clic $ui.btnPuCortar; Wait-Tarea 30; Set-Tam 1366 768
}
Step 'completa' {
    $Ses.SegundosEnVivo = 4; Connect-Virtual 'usada'; Save-Captura 'q0-resultado'; $ui.cdDatos.BringIntoView(); Save-Captura 'q1-boton-en-resultado'; Show-Pagina 'navInicio'; $ui.pgInicio.ScrollToHome(); Save-Captura 'q2-inicio'
    Connect-Virtual 'parcial'; Save-Captura 'q5-con-fallas'
    Connect-Virtual 'sinrespuesta'; $ui.pgInicio.UpdateLayout(); $ui.bxRegistro.BringIntoView(); Save-Captura 'q6-no-conecto'
}
Step 'sano' { Connect-Virtual 'sano'; Save-Captura 'g1-sano'; Copy-Item $Ses.UltimoInforme (Join-Path $Capturas 'informe-sano.html'); Connect-Virtual 'piezas'; Save-Captura 'g2-vento'; Copy-Item $Ses.UltimoInforme (Join-Path $Capturas 'informe-vento.html'); [void]$Ses.Completar('AB123CD', '104000', 'Lo vi en la agencia, piden 9 palos. El vendedor dice que cambió la bomba de agua.'); Show-Revision $script:Revision; Copy-Item $Ses.UltimoInforme (Join-Path $Capturas 'informe-vento-largo.html'); $ui.cdPiezas.BringIntoView(); Save-Captura 'g3-vento-piezas'; Connect-Virtual 'viejo'; Save-Captura 'g4-palio'; Invoke-Clic $ui.btnElegirModelo; $ui.bxElegir.BringIntoView(); Save-Captura 'g5-elegir'; Invoke-Clic $ui.btnCancelarModelo }
Step 'consultar' {
    [McKayCarScan.Historial]::IncluirVirtuales = $true; foreach ($x in 'borrado', 'fallas', 'sano') { Connect-Virtual $x }; Show-Pagina 'navHistorial'; Save-Captura 'h1-historial'
    Show-Pagina 'navAutos'; Wait-Ui 2500; Save-Captura 'i1-autos'; Show-AutoGrande 'pickup-mediana-doble'; Save-Captura 'i2-auto-foto'; $ui.tabAutoDentro.IsChecked = $true; Save-Captura 'i3-auto-dentro'; Hide-AutoGrande; $ui.tabArca.IsChecked = $true; Wait-Ui 600; Save-Captura 'i4-arca'; $ui.tabFotos.IsChecked = $true
    Show-Pagina 'navPiezas'; Save-Captura 'j1-piezas'; Show-PiezaGrande 'turbo'; Save-Captura 'j2-turbo'; Show-PiezaGrande 'escape2'; $ui.tabPiezaV.IsChecked = $true; Save-Captura 'j3-escape-bien'; Show-PiezaGrande 'motor-l4'; $ui.tabPiezaA.IsChecked = $true; Save-Captura 'j4-motor'
    Show-Pagina 'navFama'; Wait-Ui 1500; Save-Captura 'k1-fama'; Show-FamaGrande 'correa-208|Peugeot|208'; Save-Captura 'k2-fama-208'; Hide-FamaGrande
    Show-Pagina 'navAjustes'; Save-Captura 'l1-ajustes'; $ui.pgAjustes.ScrollToVerticalOffset(560); Save-Captura 'l2-ajustes-abajo'
    Invoke-Clic $ui.btnDesconectar; Show-Pagina 'navInicio'; Save-Captura 'a4-ultimos'
}
Step 'otras' {
    # Lo que no se ve en un recorrido común: conectar de otra forma, no encontrar el adaptador, buscar un código a mano, de dónde sale un dato
    Show-Pagina 'navInicio'; $ui.pgInicio.ScrollToVerticalOffset(250); foreach ($x in 'rbPuerto', 'rbWifi', 'rbVirtual', 'rbRegistro') { $ui[$x].IsChecked = $true; Save-Captura "o1-$x" }
    $ui.rbRegistro.IsChecked = $true; Invoke-Clic $ui.btnConectar; Wait-Ui 800; $ui.pgInicio.ScrollToHome(); Save-Captura 'o2-conectar-error'; $ui.rbAuto.IsChecked = $true
    [McKayCarScan.Historial]::IncluirVirtuales = $false; Show-Pagina 'navHistorial'; Save-Captura 'o3-historial-vacio'
    foreach ($n in 'navRevisar', 'navErrores', 'navVivo') { Show-Pagina $n; Save-Captura "o4-sinauto-$n" }
    Show-Pagina 'navAutos'; $ui.txtAutosBuscar.Text = 'toyota'; Wait-Ui 900; Save-Captura 'o5-buscar-autos'; $ui.txtAutosBuscar.Text = ''
    $ui.txtBuscar.Text = 'P0420'; Find-Codigo 'P0420'; Save-Captura 'o5-buscar'; Find-Codigo 'turbo'; Save-Captura 'o6-buscar-palabra'; Find-Codigo 'xyzxyz'; Save-Captura 'o7-buscar-nada'; $ui.txtBuscar.Text = ''
    Connect-Virtual 'fallas'; Show-Ficha ([McKayCarScan.Fichas]::DeCodigo('P0171', '').Id); Save-Captura 'o8-de-donde-sale'; $ui.bxFicha.Visibility = 'Collapsed'
    try { throw 'Error de prueba' } catch { Show-ErrorApp $_ }; Save-Captura 'o9-error-app'; Invoke-Clic $ui.btnErrorCerrar
    foreach ($x in 'borrado', 'versa', 'focus', 'galaxy', 'usada', 'viejo', 'parcial', 'noconfiable') { Connect-Virtual $x; Save-Captura "p-$x" }
}
Step 'chica' {
    Connect-Virtual 'fallas'
    foreach ($t in @(1000, 620), @(860, 480)) { Set-Tam $t[0] $t[1]; foreach ($n in 'navInicio', 'navRevisar', 'navErrores', 'navVivo', 'navHistorial', 'navAutos', 'navPiezas', 'navFama', 'navAjustes') { Show-Pagina $n; Save-Captura "m$($t[0])-$n" } }
}
Step 'grande' {
    Set-Tam 1920 1040
    foreach ($n in 'navInicio', 'navRevisar', 'navErrores', 'navHistorial', 'navAutos', 'navPiezas', 'navFama', 'navAjustes') { Show-Pagina $n; Wait-Ui 700; Save-Captura "n-$n" }
    Show-Pagina 'navVivo'; Invoke-Clic $ui.btnVivo; Wait-Ui 3000; Save-Captura 'n-navVivo'; Invoke-Clic $ui.btnVivo
    Set-Tam 1240 760
}
Write-Host "Errores en segundo plano: $($Error.Count)"; $Error | Select-Object -First 25 | ForEach-Object { Write-Host "  ERR $($_.Exception.Message) $($_.InvocationInfo.PositionMessage)" }

#requires -version 5.1
# MCKAY CARSCAN - Instala com0com en la máquina descartable de las pruebas: un cable virtual entre COM21 y COM22
# Copyright (c) 2026 PDC. Licencia GPL-3.0. com0com (Vyacheslav Frolov) es GPL-2.0; se usa solo en las pruebas y no va dentro de la app.
if (-not $env:GITHUB_ACTIONS) { Write-Host 'Solo para GitHub Actions'; return }
$dir = Join-Path $env:TEMP 'com0com'
New-Item -ItemType Directory $dir -Force | Out-Null
$zip = Join-Path $dir 'c.zip'
& curl.exe -sSL --max-time 90 -o $zip 'https://downloads.sourceforge.net/project/com0com/com0com/3.0.0.0/com0com-3.0.0.0-i386-and-x64-signed.zip'
Write-Host "Bajado: $((Get-Item $zip -ErrorAction SilentlyContinue).Length) bytes, sha256 $((Get-FileHash $zip).Hash)"
Expand-Archive $zip $dir -Force
$exe = Get-ChildItem $dir -Recurse -Filter '*x64*.exe' | Select-Object -First 1
$env:CNC_INSTALL_CNCA0_CNCB0_PORTS = 'NO'; $env:CNC_INSTALL_COMX_COMX_PORTS = 'NO'
$p = Start-Process $exe.FullName -ArgumentList '/S' -PassThru
if (-not $p.WaitForExit(60000)) { Write-Host 'El instalador no terminó'; $p.Kill() }
$c0c = 'C:\Program Files (x86)\com0com'
if (-not (Test-Path "$c0c\setupc.exe")) { $c0c = 'C:\Program Files\com0com' }
Get-ChildItem $c0c -ErrorAction SilentlyContinue | ForEach-Object Name
# Se acepta la firma del driver, para que Windows no pregunte
$firma = (Get-AuthenticodeSignature "$c0c\com0com.cat").SignerCertificate
if ($firma) { $s = New-Object Security.Cryptography.X509Certificates.X509Store 'TrustedPublisher', 'LocalMachine'; $s.Open('ReadWrite'); $s.Add($firma); $s.Close() }
$p = Start-Process "$c0c\setupc.exe" -ArgumentList '--silent install PortName=COM21 PortName=COM22' -WorkingDirectory $c0c -PassThru
if (-not $p.WaitForExit(90000)) { Write-Host 'setupc no terminó'; $p.Kill() }
Start-Sleep 5
& "$c0c\setupc.exe" list

@echo off
title Bajar los 100 autos
set "YO=%~f0"
powershell -NoProfile -ExecutionPolicy Bypass -Command "$t=[IO.File]::ReadAllText($env:YO,[Text.Encoding]::UTF8); Invoke-Expression ($t.Substring($t.IndexOf('#'+'INICIO#')))"
echo.
pause
exit /b
#INICIO#
# Baja 100 autos de carimageryapi.com. No guarda la clave en ningun lado.
$ErrorActionPreference = 'Stop'
$lista = @'
Volkswagen|Gol|2007|grey|Volkswagen|Gol|auto-chico-clasico
Volkswagen|Gol|2010|grey|Volkswagen|Gol Trend|auto5-chico
Volkswagen|Gol|2015|grey|Volkswagen|Gol Trend|auto5-chico
Volkswagen|Gol|2020|grey|Volkswagen|Gol Trend|auto5-chico
Toyota|Hilux|2006|green|Toyota|Hilux|pickup-mediana-doble
Toyota|Hilux|2010|grey|Toyota|Hilux|pickup-mediana-doble
Toyota|Hilux|2018|black|Toyota|Hilux|pickup-mediana-doble
Toyota|Hilux|2022|white|Toyota|Hilux|pickup-mediana-doble
Ford|Ranger|2014|white|Ford|Ranger|pickup-mediana-doble
Ford|Ranger|2018|blue|Ford|Ranger|pickup-mediana-doble
Ford|Ranger|2024|black|Ford|Ranger|pickup-ranger
Volkswagen|Amarok|2014|grey|Volkswagen|Amarok|pickup-amarok
Volkswagen|Amarok|2019|grey|Volkswagen|Amarok|pickup-amarok
Peugeot|208|2015|orange|Peugeot|208|auto5-chico
Peugeot|208|2022|blue|Peugeot|208|auto5-chico
Ford|Ecosport|2008|grey|Ford|EcoSport|suv-chica
Ford|Ecosport|2015|orange|Ford|EcoSport|suv-chica
Ford|Ecosport|2020|red|Ford|EcoSport|suv-chica
Ford|Fiesta|2004|black|Ford|Fiesta|auto5-chico
Ford|Fiesta|2012|orange|Ford|Fiesta|auto5-chico
Toyota|Corolla|2006|red|Toyota|Corolla|sedan-mediano-clasico
Toyota|Corolla|2010|grey|Toyota|Corolla|sedan-corolla
Toyota|Corolla|2016|brown|Toyota|Corolla|sedan-mediano
Toyota|Corolla|2021|grey|Toyota|Corolla|sedan-mediano
Ford|Ka|2005|blue|Ford|Ka|auto3-chico
Ford|Ka|2016|orange|Ford|Ka|auto5-ka
Fiat|Palio|2008|grey|Fiat|Palio|auto5-palio
Fiat|Palio|2014|grey|Fiat|Palio|auto5-palio
Renault|Kangoo|2006|grey|Renault|Kangoo|utilitario-chico
Dacia|Dokker|2018|grey|Renault|Kangoo|utilitario-chico
Ford|Focus|2003|green|Ford|Focus|auto5-mediano
Ford|Focus|2010|red|Ford|Focus|auto5-mediano
Ford|Focus|2014|brown|Ford|Focus|auto5-mediano
Ford|Focus|2017|brown|Ford|Focus|auto5-mediano
Dacia|Sandero|2010|black|Renault|Sandero|auto5-sandero
Renault|Sandero|2018|grey|Renault|Sandero|auto5-chico
Toyota|Etios|2015|grey|Toyota|Etios|auto5-etios
Renault|Clio|2004|grey|Renault|Clio|auto-chico-clasico
Renault|Clio Mio|2014|grey|Renault|Clio Mio|auto-chico-clasico
Dacia|Duster|2014|green|Renault|Duster|suv-duster
Dacia|Duster|2020|orange|Renault|Duster|suv-duster
Fiat|Cronos|2021|grey|Fiat|Cronos|sedan-chico
Volkswagen|Suran|2008|grey|Volkswagen|Suran|monovolumen
Volkswagen|Suran|2015|grey|Volkswagen|Suran|monovolumen
Chevrolet|S10|2008|grey|Chevrolet|S10|pickup-mediana-doble
Chevrolet|S10|2015|grey|Chevrolet|S10|pickup-mediana-doble
Fiat|Uno|2008|grey|Fiat|Uno|auto-chico-clasico
Fiat|Uno|2014|grey|Fiat|Uno|auto5-mini
Chevrolet|Corsa Classic|2007|grey|Chevrolet|Corsa Classic|sedan-chico-clasico
Chevrolet|Classic|2013|grey|Chevrolet|Classic|sedan-chico-clasico
Chevrolet|Corsa|2008|grey|Chevrolet|Corsa|auto3-corsa
Peugeot|207 Compact|2010|grey|Peugeot|207|auto5-chico
Chevrolet|Cruze|2012|grey|Chevrolet|Cruze|sedan-cruze
Chevrolet|Cruze|2018|grey|Chevrolet|Cruze|sedan-cruze
Peugeot|Partner|2005|blue|Peugeot|Partner|utilitario-chico
Ford|F-100|2005|grey|Ford|F-100|
Chevrolet|Tracker|2015|grey|Chevrolet|Tracker|suv-chica
Chevrolet|Tracker|2021|grey|Chevrolet|Tracker|suv-tracker
Fiat|Siena|2008|grey|Fiat|Siena|sedan-chico-clasico
Fiat|Grand Siena|2014|grey|Fiat|Grand Siena|sedan-chico-clasico
Peugeot|206|2005|grey|Peugeot|206|auto3-chico
Citroen|C3|2008|blue|Citroën|C3|auto5-c3
Citroen|C3|2015|grey|Citroën|C3|auto5-c3
Volkswagen|FOX|2008|black|Volkswagen|Fox|auto3-fox
Peugeot|308|2012|white|Peugeot|308|auto5-mediano
Chevrolet|Onix|2017|grey|Chevrolet|Onix|auto5-chico
Chevrolet|Onix|2021|grey|Chevrolet|Onix|auto5-chico
Volkswagen|Saveiro|2015|grey|Volkswagen|Saveiro|pickup-chica-doble
Volkswagen|Jetta|2008|green|Volkswagen|Vento|sedan-mediano
Volkswagen|Jetta|2014|grey|Volkswagen|Vento|sedan-mediano
Volkswagen|Bora|2004|grey|Volkswagen|Bora|
Fiat|Strada|2018|grey|Fiat|Strada|pickup-chica-simple
Fiat|Strada|2022|grey|Fiat|Strada|pickup-chica-doble
Dacia|Logan|2008|green|Renault|Logan|sedan-chico
Dacia|Logan|2015|grey|Renault|Logan|sedan-chico
Volkswagen|Polo|2020|red|Volkswagen|Polo|auto5-chico
Renault|Megane|2006|black|Renault|Megane|
Fiat|Toro|2018|grey|Fiat|Toro|pickup-compacta
Jeep|Renegade|2018|grey|Jeep|Renegade|suv-cuadrada
Citroen|Berlingo|2006|blue|Citroën|Berlingo|utilitario-chico
Volkswagen|Voyage|2012|grey|Volkswagen|Voyage|sedan-chico
Volkswagen|Golf|2017|green|Volkswagen|Golf|
Peugeot|2008|2016|green|Peugeot|2008|suv-chica
Chevrolet|Agile|2012|grey|Chevrolet|Agile|
Nissan|Navara|2018|black|Nissan|Frontier|pickup-mediana-doble
Peugeot|307|2006|blue|Peugeot|307|
Renault|Kwid|2018|grey|Renault|Kwid|auto5-mini
Peugeot|408|2012|grey|Peugeot|408|
Toyota|Fortuner|2018|grey|Toyota|SW4|suv-grande
Chevrolet|Prisma|2015|grey|Chevrolet|Prisma|sedan-chico
Toyota|Corolla Cross|2022|grey|Toyota|Corolla Cross|suv-mediana
Volkswagen|Taos|2022|grey|Volkswagen|Taos|suv-mediana
Honda|HR-V|2019|grey|Honda|HR-V|suv-chica
Nissan|Kicks|2019|grey|Nissan|Kicks|suv-chica
Honda|Jazz|2011|grey|Honda|Fit|auto5-chico
Chevrolet|Spin|2015|grey|Chevrolet|Spin|monovolumen
Jeep|Compass|2018|grey|Jeep|Compass|suv-mediana
BMW|1 Series|2008|green|BMW|Serie 1|
BMW|3 Series|2014|grey|BMW|Serie 3|
BMW|X1|2012|black|BMW|X1|
'@
$codigo = @'
using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

// Baja de carimageryapi.com los autos de la lista (una sola cuenta, hasta 100 por mes gratis). La clave no se guarda.
public static class Bajador
{
    class Resp { public int Codigo; public string Texto = ""; }
    class Auto { public string Marca, Modelo, Anio, Color, MarcaAca, ModeloAca, App, Res = "no se llegó a pedir"; public bool Listo, Bien;
        public string Nombre { get { return MarcaAca + " " + ModeloAca + " " + Anio; } }
        public string Rel { get { return MarcaAca + "/" + Nombre + ".png"; } } }

    static Resp Pedir(string url, string clave)
    {
        var r = new Resp();
        var q = (HttpWebRequest)WebRequest.Create(url);
        q.Timeout = 60000; q.UserAgent = "McKay-CarScan-prueba";
        q.Headers["Authorization"] = "Bearer " + clave;
        HttpWebResponse w;
        try { w = (HttpWebResponse)q.GetResponse(); }
        catch (WebException e) { w = e.Response as HttpWebResponse; if (w == null) { r.Texto = e.Message; return r; } }
        try { using (w) using (var s = new StreamReader(w.GetResponseStream(), Encoding.UTF8)) { r.Codigo = (int)w.StatusCode; r.Texto = s.ReadToEnd(); } }
        catch (Exception e) { r.Codigo = 0; r.Texto = e.Message; }
        return r;
    }

    static string Campo(string json, string nombre)
    {
        var m = Regex.Match(json, "\"" + nombre + "\"\\s*:\\s*(?:\"((?:[^\"\\\\]|\\\\.)*)\"|([0-9.]+))");
        return m.Success ? (m.Groups[1].Success ? m.Groups[1].Value.Replace("\\/", "/") : m.Groups[2].Value) : "";
    }

    public static int Correr(string clave, string lista, string carpeta, string sitio, int pausa, Action<string> decir)
    {
        ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072;
        Directory.CreateDirectory(carpeta);
        var autos = new List<Auto>();
        foreach (var l in lista.Split('\n'))
        {
            var p = l.Trim().Split('|'); if (p.Length < 7) continue;
            autos.Add(new Auto { Marca = p[0], Modelo = p[1], Anio = p[2], Color = p[3], MarcaAca = p[4], ModeloAca = p[5], App = p[6] });
        }
        int hechos = 0, sinRed = 0; string corte = "";
        foreach (var a in autos)
            if (File.Exists(Path.Combine(carpeta, a.Rel))) { a.Listo = a.Bien = true; a.Res = "OK"; hechos++; }
        if (hechos > 0) decir("Ya tenías " + hechos + ". Sigo con los que faltan.");

        // Se da una vuelta por todos los que faltan: los que la página está armando se vuelven a mirar en la vuelta siguiente.
        for (int vuelta = 0; vuelta < 40 && corte == ""; vuelta++)
        {
            bool falta = false;
            foreach (var a in autos)
            {
                if (a.Listo) continue;
                string url = sitio + "/v1/images?make=" + Uri.EscapeDataString(a.Marca) + "&model=" + Uri.EscapeDataString(a.Modelo) + "&year=" + a.Anio + "&color=" + a.Color + "&plate=none";
                var r = Pedir(url, clave); string cod = Campo(r.Texto, "code");
                if (r.Codigo != 0) sinRed = 0;
                if (r.Codigo == 202) { a.Res = "la página tardó demasiado en hacerlo"; falta = true; Thread.Sleep(pausa); continue; }
                if (r.Codigo == 429 || r.Codigo >= 500)
                {
                    double s; if (!double.TryParse(Campo(r.Texto, "retry_after"), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out s)) s = 10;
                    a.Res = "la página no llegó a darlo"; falta = true; Thread.Sleep((int)(Math.Max(0.1, Math.Min(60, s)) * pausa / 2)); continue;
                }
                if (r.Codigo == 200)
                {
                    a.Listo = true;
                    string img = Campo(r.Texto, "url"), destino = Path.Combine(carpeta, a.Rel);
                    // solo se baja de la misma página
                    if (!img.StartsWith(sitio + "/", StringComparison.OrdinalIgnoreCase) && !Regex.IsMatch(img, "^https://([a-z0-9-]+\\.)*carimageryapi\\.com/", RegexOptions.IgnoreCase)) a.Res = "respuesta rara";
                    else
                    {
                        if (img.EndsWith(".webp")) img = img.Substring(0, img.Length - 5) + ".png";
                        try { Directory.CreateDirectory(Path.GetDirectoryName(destino)); using (var c = new WebClient()) c.DownloadFile(img, destino); a.Bien = true; a.Res = "OK"; hechos++; }
                        catch (Exception e) { a.Res = "no se pudo bajar (" + e.Message + ")"; if (File.Exists(destino)) File.Delete(destino); }
                    }
                    decir(hechos + "/" + autos.Count + "  " + a.Nombre + ": " + a.Res); continue;
                }
                if (r.Codigo == 401) corte = "La clave no es válida. Copiala de nuevo, entera.";
                else if (cod == "email_unconfirmed") corte = "Falta confirmar el mail. Tocá el enlace del mail que te mandaron y volvé a abrir este programa: sigue donde quedó.";
                else if (r.Codigo == 402) corte = "Se terminaron las imágenes gratis de este mes. El mes que viene volvé a abrirlo: sigue donde quedó.";
                else if (r.Codigo == 0) { falta = true; a.Res = "no se pudo conectar"; if (++sinRed >= 3) corte = "No se pudo conectar (" + r.Texto + ")."; Thread.Sleep(pausa); }
                else { a.Listo = true; a.Res = r.Codigo == 422 ? "no lo pueden hacer" : "error " + r.Codigo + " " + cod; decir(hechos + "/" + autos.Count + "  " + a.Nombre + ": " + a.Res); }
                if (corte != "") break;
            }
            if (!falta) break;
            if (corte == "") Thread.Sleep(pausa * 3);
        }
        if (corte != "") decir(corte);

        var log = new List<string>(); if (corte != "") log.Add(corte);
        foreach (var a in autos) log.Add(a.Nombre + ": " + a.Res);
        File.WriteAllLines(Path.Combine(carpeta, "resultado.txt"), log.ToArray(), new UTF8Encoding(true));
        return hechos;
    }
}

'@
try {
    Add-Type -TypeDefinition $codigo
    Add-Type -AssemblyName Microsoft.VisualBasic
    $clave = [Microsoft.VisualBasic.Interaction]::InputBox('Pegá acá tu clave de Carimagery (empieza con cia_live_) y tocá Aceptar.', 'Bajar los 100 autos', '')
    $clave = "$clave".Trim()
    if (-not $clave) { Write-Host 'No pusiste ninguna clave. No se hizo nada.' }
    else {
        $carpeta = Join-Path ([Environment]::GetFolderPath('UserProfile')) 'Downloads\Autos Carimagery'
        Write-Host 'Bajando los 100 autos. Puede tardar varios minutos: no cierres esta ventana.'; Write-Host ''
        $n = [Bajador]::Correr($clave, $lista, $carpeta, 'https://api.carimageryapi.com', 2000, [Action[string]] { param($t) Write-Host $t })
        Write-Host ''; Write-Host "Listo: $n de 100 autos. Ya está, podés cerrar esta ventana."
    }
} catch { Write-Host "Algo falló: $($_.Exception.Message)" }

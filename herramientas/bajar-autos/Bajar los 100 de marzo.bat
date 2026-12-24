@echo off
title Bajar los 100 de marzo
set "YO=%~f0"
powershell -NoProfile -ExecutionPolicy Bypass -Command "$t=[IO.File]::ReadAllText($env:YO,[Text.Encoding]::UTF8); Invoke-Expression ($t.Substring($t.IndexOf('#'+'INICIO#')))"
echo.
pause
exit /b
#INICIO#
# Baja 100 autos de carimageryapi.com. No guarda la clave en ningun lado.
$ErrorActionPreference = 'Stop'
$lista = @'
Citroen|C3|2013|grey|Citroën|C3|
Ford|Ecosport|2005|grey|Ford|EcoSport|
Volkswagen|Voyage|2015|grey|Volkswagen|Voyage|
Volkswagen|Saveiro|2007|grey|Volkswagen|Saveiro|
Volkswagen|Saveiro|2020|grey|Volkswagen|Saveiro doble cabina|Double Cab
Toyota|Hilux|2010|grey|Toyota|Hilux cabina simple|Single Cab
Toyota|Hilux|2020|grey|Toyota|Hilux cabina simple|Single Cab
Ford|Ranger|2015|grey|Ford|Ranger cabina simple|Single Cab
Ford|Ranger|2011|grey|Ford|Ranger|
Peugeot|208|2025|grey|Peugeot|208|
Ford|Fiesta|2008|grey|Ford|Fiesta sedan|Sedan
Ford|Fiesta|2015|grey|Ford|Fiesta|Hatchback
Ford|Focus|2006|grey|Ford|Focus sedan|Sedan
Fiat|Palio Weekend|2008|grey|Fiat|Palio Weekend|Estate
Fiat|Palio Weekend|2013|grey|Fiat|Palio Weekend|Estate
Renault|Clio|2008|grey|Renault|Clio sedan|Sedan
Renault|Duster|2012|grey|Renault|Duster|
Renault|Duster|2018|grey|Renault|Duster|Brazil
Volkswagen|Suran|2012|grey|Volkswagen|Suran|
Volkswagen|Suran|2018|grey|Volkswagen|Suran|
Chevrolet|S10|2022|grey|Chevrolet|S10|
Chevrolet|S10|2017|grey|Chevrolet|S10 cabina simple|Single Cab
Peugeot|207 Passion|2010|grey|Peugeot|207 sedan|Brazil
Peugeot|207|2010|grey|Peugeot|207 SW|Estate
Chevrolet|Cruze|2021|grey|Chevrolet|Cruze|Sedan
Chevrolet|Cruze|2022|grey|Chevrolet|Cruze 5 puertas|Hatchback
Chevrolet|Cruze|2013|grey|Chevrolet|Cruze 5 puertas|Hatchback
Peugeot|Partner Origin|2012|grey|Peugeot|Partner|
Citroen|Berlingo First|2012|grey|Citroën|Berlingo|
Chevrolet|Tracker|2025|grey|Chevrolet|Tracker|Brazil
Fiat|Siena|2003|grey|Fiat|Siena|
Peugeot|206|2008|grey|Peugeot|206 sedan|Sedan
Peugeot|206|2006|grey|Peugeot|206 SW|Estate
Peugeot|308|2017|grey|Peugeot|308|
Chevrolet|Onix|2025|grey|Chevrolet|Onix|Hatchback
Chevrolet|Onix Plus|2025|grey|Chevrolet|Onix Plus|Sedan
Volkswagen|Jetta|2016|grey|Volkswagen|Vento|
Volkswagen|Jetta|2023|grey|Volkswagen|Vento|
Toyota|Yaris|2024|grey|Toyota|Yaris|Brazil Hatchback
Toyota|Yaris|2023|grey|Toyota|Yaris sedan|Brazil Sedan
Chevrolet|Corsa|2008|grey|Chevrolet|Corsa sedan|Sedan
Chevrolet|Corsa|2006|grey|Chevrolet|Corsa 3 puertas|3-door
Fiat|Strada|2006|grey|Fiat|Strada|
Volkswagen|Polo|2015|grey|Volkswagen|Polo sedan|Sedan
Volkswagen|Polo|2024|grey|Volkswagen|Polo|Brazil
Renault|Megane|2008|grey|Renault|Mégane sedan|Sedan
Renault|Megane|2002|grey|Renault|Mégane|
Renault|Megane|2002|grey|Renault|Mégane sedan|Sedan
Fiat|Toro|2026|grey|Fiat|Toro|
Volkswagen|Golf|2016|grey|Volkswagen|Golf Variant|Estate
Peugeot|307|2003|grey|Peugeot|307|
Peugeot|307|2008|grey|Peugeot|307 sedan|Sedan
Peugeot|307|2007|grey|Peugeot|307 SW|Estate
Nissan|Navara|2022|grey|Nissan|Frontier|
Toyota|Fortuner|2008|grey|Toyota|SW4|
Chevrolet|Prisma|2018|grey|Chevrolet|Prisma|
Toyota|Corolla Cross|2025|grey|Toyota|Corolla Cross|
Toyota|Corolla|2024|grey|Toyota|Corolla|Sedan
Volkswagen|Taos|2025|grey|Volkswagen|Taos|
Chevrolet|Astra|2008|grey|Chevrolet|Astra sedan|Sedan
Fiat|Punto|2015|grey|Fiat|Punto|
Chevrolet|Spin|2025|grey|Chevrolet|Spin|
Citroen|C4 Lounge|2019|grey|Citroën|C4 Lounge|
Citroen|C4|2010|grey|Citroën|C4 sedan|Sedan
Citroen|C4 Cactus|2024|grey|Citroën|C4 Cactus|Brazil
Fiat|Argo|2023|grey|Fiat|Argo|
Renault|Fluence|2016|grey|Renault|Fluence|
Citroen|C3 Aircross|2019|grey|Citroën|C3 Aircross|
Citroen|C3 Aircross|2025|grey|Citroën|C3 Aircross|Brazil
Ford|Territory|2024|grey|Ford|Territory|
Volkswagen|T-Cross|2025|grey|Volkswagen|T-Cross|Brazil
Volkswagen|Nivus|2025|grey|Volkswagen|Nivus|
Nissan|Micra|2015|grey|Nissan|March|
Nissan|Versa|2024|grey|Nissan|Versa|
Volkswagen|Virtus|2024|grey|Volkswagen|Virtus|Brazil
Audi|A3|2006|grey|Audi|A3|
Audi|A3|2016|grey|Audi|A3 sedan|Sedan
Audi|A3|2022|grey|Audi|A3|
Renault|Sandero Stepway|2022|grey|Renault|Stepway|
Renault|Duster Oroch|2023|grey|Renault|Oroch|
Volkswagen|Tiguan|2014|grey|Volkswagen|Tiguan|
Volkswagen|Tiguan Allspace|2023|grey|Volkswagen|Tiguan|
Peugeot|3008|2022|grey|Peugeot|3008|
Peugeot|3008|2025|grey|Peugeot|3008|
Ford|Maverick|2025|grey|Ford|Maverick|
Fiat|Pulse|2025|grey|Fiat|Pulse|
Fiat|Fastback|2025|grey|Fiat|Fastback|
Audi|A4|2021|grey|Audi|A4|
Nissan|Sentra|2025|grey|Nissan|Sentra|
Peugeot|5008|2022|grey|Peugeot|5008|
BMW|1 Series|2018|grey|BMW|Serie 1|
BMW|X1|2024|grey|BMW|X1|
BMW|X3|2023|grey|BMW|X3|
Audi|Q5|2022|grey|Audi|Q5|
Citroen|C5 Aircross|2023|grey|Citroën|C5 Aircross|
Ford|Bronco Sport|2025|grey|Ford|Bronco Sport|
Audi|TT|2004|grey|Audi|TT|
Volkswagen|up!|2015|grey|Volkswagen|up! 3 puertas|3-door
Volkswagen|Fox|2006|grey|Volkswagen|Fox 3 puertas|3-door
Chevrolet|Montana|2007|grey|Chevrolet|Montana|
Volkswagen|Golf|2014|grey|Volkswagen|Golf|
Honda|Civic|2020|grey|Honda|Civic|Sedan
BMW|3 Series|2010|grey|BMW|Serie 3|
Toyota|Hilux|2025|grey|Toyota|Hilux|
Volkswagen|Scirocco|2016|grey|Volkswagen|Scirocco|
Citroen|DS3|2018|grey|DS|3|
Honda|Fit|2019|grey|Honda|Fit|
Fiat|Mobi|2024|grey|Fiat|Mobi|
Renault|Kwid|2025|grey|Renault|Kwid|Brazil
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
    const int Tope = 100;
    class Resp { public int Codigo; public string Texto = ""; }
    class Auto { public string Marca, Modelo, Anio, Color, MarcaAca, ModeloAca, Variante, Res = "no se llegó a pedir"; public bool Listo, Bien, Suplente;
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
            autos.Add(new Auto { Marca = p[0], Modelo = p[1], Anio = p[2], Color = p[3], MarcaAca = p[4], ModeloAca = p[5], Variante = p[6], Suplente = autos.Count >= Tope });
        }
        int hechos = 0, sinRed = 0; string corte = "";
        foreach (var a in autos)
            if (File.Exists(Path.Combine(carpeta, a.Rel))) { a.Listo = a.Bien = true; a.Res = "OK"; hechos++; }
        if (hechos > 0) decir(hechos >= Tope ? "Ya tenías los 100: no queda nada por bajar." : "Ya tenías " + hechos + ". Sigo con los que faltan.");

        // Las 100 de febrero son para la lista anterior: antes de marzo este no pide nada. El mes lo dice la página; si no lo dice, la hora mundial.
        var u = Pedir(sitio + "/v1/usage", clave); string mes = u.Codigo == 200 ? Campo(u.Texto, "month") : "";
        if (!Regex.IsMatch(mes, "^20[0-9][0-9]-[01][0-9]$")) mes = DateTime.UtcNow.ToString("yyyy-MM", System.Globalization.CultureInfo.InvariantCulture);
        if (string.CompareOrdinal(mes, "2027-03") < 0)
            corte = "Este es el de marzo: abrilo desde el 28 de febrero a las 21 h. No bajé nada, así te quedan las de febrero para el otro.";

        // Se da una vuelta por todos los que faltan: los que la página está armando se vuelven a mirar en la vuelta siguiente.
        for (int vuelta = 0, fase = 0; vuelta < 40 && corte == "" && hechos < Tope; vuelta++)
        {
            bool falta = false;
            foreach (var a in autos)
            {
                if (a.Listo || a.Suplente != (fase == 1) || hechos >= Tope) continue;
                string url = sitio + "/v1/images?make=" + Uri.EscapeDataString(a.Marca) + "&model=" + Uri.EscapeDataString(a.Modelo) + "&year=" + a.Anio + "&color=" + a.Color + "&plate=none" + (a.Variante == "" ? "" : "&variant=" + Uri.EscapeDataString(a.Variante));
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
                    decir(hechos + "/" + Tope + "  " + a.Nombre + ": " + a.Res); continue;
                }
                if (r.Codigo == 401) corte = "La clave no es válida. Copiala de nuevo, entera.";
                else if (cod == "email_unconfirmed") corte = "Falta confirmar el mail. Tocá el enlace del mail que te mandaron y volvé a abrir este programa: sigue donde quedó.";
                else if (r.Codigo == 402) corte = "Tu cuenta ya usó las 100 gratis de este mes. Se renuevan el último día del mes a las 21 h: abrilo de nuevo después de esa hora y sigue donde quedó.";
                else if (r.Codigo == 0) { falta = true; a.Res = "no se pudo conectar"; if (++sinRed >= 3) corte = "No se pudo conectar (" + r.Texto + ")."; Thread.Sleep(pausa); }
                else { a.Listo = true; a.Res = r.Codigo == 422 ? "no lo pueden hacer" : "error " + r.Codigo + " " + cod; decir(hechos + "/" + Tope + "  " + a.Nombre + ": " + a.Res); }
                if (corte != "") break;
            }
            // cuando ya se sabe qué pasó con los 100, los que no salieron se cambian por los suplentes
            if ((!falta || vuelta == 25) && fase == 0) { fase = 1; if (hechos < Tope) decir("Algunos no los tienen: pido otros en su lugar."); continue; }
            if (!falta) break;
            if (corte == "") Thread.Sleep(pausa * 3);
        }
        if (corte != "") decir(corte);

        var log = new List<string>(); if (corte != "") log.Add(corte);
        foreach (var a in autos) if (!a.Suplente || a.Listo) log.Add(a.Nombre + ": " + a.Res);
        File.WriteAllLines(Path.Combine(carpeta, "resultado.txt"), log.ToArray(), new UTF8Encoding(true));
        return hechos;
    }
}

'@
try {
    Add-Type -TypeDefinition $codigo
    Add-Type -AssemblyName Microsoft.VisualBasic
    $clave = [Microsoft.VisualBasic.Interaction]::InputBox('Pegá acá tu clave de Carimagery, la de la misma cuenta de siempre (empieza con cia_live_), y tocá Aceptar.', 'Bajar los 100 de marzo', '')
    $clave = "$clave".Trim()
    if (-not $clave) { Write-Host 'No pusiste ninguna clave. No se hizo nada.' }
    else {
        $carpeta = Join-Path ([Environment]::GetFolderPath('UserProfile')) 'Downloads\Autos Carimagery 4'
        Write-Host 'Bajando los 100 autos de marzo. Puede tardar varios minutos: no cierres esta ventana.'; Write-Host ''
        $n = [Bajador]::Correr($clave, $lista, $carpeta, 'https://api.carimageryapi.com', 2000, [Action[string]] { param($t) Write-Host $t })
        Write-Host ''; Write-Host "Listo: $n de 100 autos. Ya está, podés cerrar esta ventana."
    }
} catch { Write-Host "Algo falló: $($_.Exception.Message)" }

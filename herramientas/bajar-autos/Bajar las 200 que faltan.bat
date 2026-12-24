@echo off
title Bajar las 200 que faltan
set "YO=%~f0"
powershell -NoProfile -ExecutionPolicy Bypass -Command "$t=[IO.File]::ReadAllText($env:YO,[Text.Encoding]::UTF8); Invoke-Expression ($t.Substring($t.IndexOf('#'+'INICIO#')))"
echo.
pause
exit /b
#INICIO#
# Baja 200 autos de carimageryapi.com. No guarda la clave en ningun lado.
$ErrorActionPreference = 'Stop'
$lista = @'
Renault|Sandero|2010|grey|Renault|Sandero|Brazil
Renault|Logan|2015|grey|Renault|Logan|Brazil
Renault|Duster|2021|grey|Renault|Duster|Brazil
Volkswagen|Up|2014|grey|Volkswagen|up|Brazil Hatchback
Ford|Ka|2017|grey|Ford|Ka hatch|Brazil Hatchback
Ford|Ka|2020|grey|Ford|Ka hatch|Brazil Hatchback
Peugeot|208|2012|grey|Peugeot|208|
Peugeot|5008|2017|grey|Peugeot|5008|
Citroen|C5 Aircross|2019|grey|Citroën|C5 Aircross|
Ford|Territory|2020|grey|Ford|Territory|
Jeep|Renegade|2023|grey|Jeep|Renegade|Brazil
Nissan|Micra|2011|grey|Nissan|March|
Renault|Fluence|2010|grey|Renault|Fluence|
Toyota|Yaris|2018|grey|Toyota|Yaris sedan|Brazil Sedan
Citroen|C4|2007|grey|Citroën|C4|Hatchback
Volkswagen|Golf|2002|grey|Volkswagen|Golf|
Audi|A3|2013|grey|Audi|A3|
Audi|A3|2025|grey|Audi|A3|
Audi|A4|2008|grey|Audi|A4|Sedan
Audi|A5|2008|grey|Audi|A5|
Audi|A5|2017|grey|Audi|A5|Sportback
Audi|Q5|2009|grey|Audi|Q5|
BMW|1 Series|2012|grey|BMW|Serie 1|
BMW|3 Series|2012|grey|BMW|Serie 3|Sedan
BMW|3 Series|2023|grey|BMW|Serie 3|Sedan
BMW|X1|2020|grey|BMW|X1|
Chevrolet|Agile|2014|grey|Chevrolet|Agile|Brazil
Citroen|Berlingo|2001|grey|Citroën|Berlingo|
Citroen|C4 Cactus|2016|grey|Citroën|C4 Cactus|
Citroen|C4 Picasso|2014|grey|Citroën|C4 Picasso|
Citroen|C5|2002|grey|Citroën|C5|
Citroen|Xsara Picasso|2001|grey|Citroën|Xsara Picasso|
Citroen|DS3|2016|grey|DS|3|
Citroen|DS4|2016|grey|DS|4|
Fiat|Argo|2024|grey|Fiat|Argo|Brazil
Fiat|Cronos|2018|grey|Fiat|Cronos|Brazil
Fiat|Cronos|2025|grey|Fiat|Cronos|Brazil
Fiat|Mobi|2017|grey|Fiat|Mobi|Brazil
Fiat|Stilo|2008|grey|Fiat|Stilo|Brazil
Fiat|Strada|2009|grey|Fiat|Strada|Brazil
Fiat|Strada|2025|grey|Fiat|Strada|Brazil
Fiat|Uno|2015|grey|Fiat|Uno|Brazil
Ford|Fiesta|2011|grey|Ford|Fiesta|Hatchback
Ford|Fiesta|2011|grey|Ford|Fiesta sedan|Sedan
Ford|Focus|2014|grey|Ford|Focus sedan|Sedan
Ford|Mondeo|2007|grey|Ford|Mondeo|Sedan
Honda|HR-V|2015|grey|Honda|HR-V|
Jeep|Renegade|2015|grey|Jeep|Renegade|
Mini|Cooper S|2003|grey|Mini|Cooper|3-door
Nissan|Sentra|2017|grey|Nissan|Sentra|Sedan
Nissan|Versa|2011|grey|Nissan|Versa|Sedan
Peugeot|2008|2015|grey|Peugeot|2008|
Peugeot|Partner|2001|grey|Peugeot|Partner|
Renault|Megane|2010|grey|Renault|Mégane|Hatchback
Renault|Sandero|2015|grey|Renault|Sandero|Brazil
Renault|Sandero Stepway|2015|grey|Renault|Stepway|Brazil
Toyota|Corolla|2014|grey|Toyota|Corolla|Sedan
Toyota|Hilux|2019|grey|Toyota|Hilux|Double Cab
Volkswagen|Golf|2014|grey|Volkswagen|Golf|Hatchback
Volkswagen|Passat|2005|grey|Volkswagen|Passat sedan|Sedan
Volkswagen|Passat|2012|grey|Volkswagen|Passat sedan|Sedan
Volkswagen|Saveiro|2024|grey|Volkswagen|Saveiro|Brazil
Volkswagen|Scirocco|2012|grey|Volkswagen|Scirocco|
Volkswagen|Voyage|2009|grey|Volkswagen|Voyage|Brazil
Chevrolet|Onix|2026|grey|Chevrolet|Onix|Brazil Hatchback
Chevrolet|Onix Plus|2026|grey|Chevrolet|Onix Plus|Brazil Sedan
Fiat|Toro|2026|grey|Fiat|Toro nueva|Brazil
Fiat|Pulse|2026|grey|Fiat|Pulse|Brazil
Fiat|Fastback|2026|grey|Fiat|Fastback|Brazil
Honda|HR-V|2026|grey|Honda|HR-V|Brazil
Jeep|Commander|2026|grey|Jeep|Commander|Brazil
Ford|Territory|2026|grey|Ford|Territory|
Toyota|Corolla Cross|2026|grey|Toyota|Corolla Cross|Brazil
Renault|Duster|2024|grey|Renault|Duster|Brazil
Ford|Ka+|2017|grey|Ford|Ka plus|Hatchback
Peugeot|208|2014|grey|Peugeot|208|Brazil
Nissan|March|2012|grey|Nissan|March|Brazil
Volkswagen|Up|2015|grey|Volkswagen|up|Pre-facelift
Renault|Fluence|2013|grey|Renault|Fluence|Pre-facelift
Jeep|Renegade|2024|grey|Jeep|Renegade|Brazil
Volkswagen|Golf|2001|grey|Volkswagen|Golf IV|Mk4
Volkswagen|Golf City|2009|grey|Volkswagen|Golf City|
Volkswagen|Jetta City|2009|grey|Volkswagen|Bora City|
Volkswagen|Polo Classic|2001|grey|Volkswagen|Polo Classic|Sedan
Volkswagen|Amarok|2024|grey|Volkswagen|Amarok|Argentina
Ford|Ranger|2008|grey|Ford|Ranger USA|North America Crew Cab
Ford|Ranger|2005|grey|Ford|Ranger USA|North America
Ford|Ranger|2010|grey|Ford|Ranger argentina|Argentina
Toyota|Corolla|2024|grey|Toyota|Corolla Brasil|Brazil Sedan
Peugeot|206 Passion|2012|grey|Peugeot|207 Passion|Brazil Sedan
Peugeot|308|2018|grey|Peugeot|308 argentino|Argentina
Citroen|C4|2009|grey|Citroën|C4|Hatchback
Renault|Thalia|2006|grey|Renault|Clio sedan|Sedan
Chevrolet|Astra|2007|grey|Chevrolet|Astra 5 puertas|Brazil Hatchback
Suzuki|Fun|2006|grey|Suzuki|Fun|
Ford|Territory|2021|grey|Ford|Territory|
Honda|CR-V|2004|grey|Honda|CR-V|
Honda|CR-V|2016|grey|Honda|CR-V|
Toyota|RAV4|2005|grey|Toyota|RAV4|
Toyota|RAV4|2014|grey|Toyota|RAV4|
Fiat|Fiorino|2010|grey|Fiat|Fiorino|Brazil
Fiat|Fiorino|2023|grey|Fiat|Fiorino|Brazil
Chevrolet|Celta|2005|grey|Chevrolet|Celta|Brazil
Chevrolet|Vectra|2003|grey|Chevrolet|Vectra|Sedan
Chevrolet|Trailblazer|2019|grey|Chevrolet|Trailblazer|Brazil
Chevrolet|Meriva|2005|grey|Chevrolet|Meriva|
Chevrolet|Zafira|2005|grey|Chevrolet|Zafira|Brazil
Hyundai|Tucson|2020|grey|Hyundai|Tucson|
Hyundai|Creta|2020|grey|Hyundai|Creta|
Hyundai|Santa Fe|2007|grey|Hyundai|Santa Fe|
Hyundai|Accent|2010|grey|Hyundai|Accent|Sedan
Hyundai|Elantra|2013|grey|Hyundai|Elantra|Sedan
Hyundai|Veloster|2013|grey|Hyundai|Veloster|
Kia|Sportage|2016|grey|Kia|Sportage|
Kia|Picanto|2008|grey|Kia|Picanto|
Kia|Picanto|2018|grey|Kia|Picanto|
Kia|Rio|2019|grey|Kia|Rio|Sedan
Kia|Sorento|2008|grey|Kia|Sorento|
Kia|Sorento|2022|grey|Kia|Sorento|
Kia|Seltos|2022|grey|Kia|Seltos|
Kia|Carnival|2010|grey|Kia|Carnival|
Mercedes-Benz|Sprinter|2005|grey|Mercedes-Benz|Sprinter|
Mercedes-Benz|Sprinter|2016|grey|Mercedes-Benz|Sprinter|
Mercedes-Benz|C-Class|2003|grey|Mercedes-Benz|Clase C|Sedan
Mercedes-Benz|C-Class|2023|grey|Mercedes-Benz|Clase C|Sedan
Mercedes-Benz|B-Class|2010|grey|Mercedes-Benz|Clase B|
Mercedes-Benz|B-Class|2015|grey|Mercedes-Benz|Clase B|
Mercedes-Benz|E-Class|2012|grey|Mercedes-Benz|Clase E|Sedan
Mercedes-Benz|GLK|2012|grey|Mercedes-Benz|GLK|
Mercedes-Benz|Vito|2010|grey|Mercedes-Benz|Vito|
Renault|Master|2005|grey|Renault|Master|
Renault|Master|2023|grey|Renault|Master|
Renault|Trafic|2020|grey|Renault|Trafic|
Renault|Arkana|2025|grey|Renault|Arkana|
Renault|Boreal|2026|grey|Renault|Boreal|Brazil
Ford|Transit|2010|grey|Ford|Transit|
Ford|Transit|2022|grey|Ford|Transit|
Ford|S-Max|2010|grey|Ford|S-Max|
Ford|Mustang|2018|grey|Ford|Mustang|
Ford|F-150 Raptor|2018|grey|Ford|F-150 Raptor|
Fiat|Ducato|2005|grey|Fiat|Ducato|
Fiat|Bravo|2012|grey|Fiat|Bravo|
Fiat|600|2025|grey|Fiat|600|
Fiat|Titano|2025|grey|Fiat|Titano|
Peugeot|Boxer|2005|grey|Peugeot|Boxer|
Peugeot|Boxer|2023|grey|Peugeot|Boxer|
Peugeot|408|2025|grey|Peugeot|408|
Citroen|Jumper|2019|grey|Citroën|Jumper|
Citroen|Jumpy|2019|grey|Citroën|Jumpy|
Citroen|C4 Aircross|2014|grey|Citroën|C4 Aircross|
Suzuki|Vitara|2018|grey|Suzuki|Vitara|
Suzuki|Jimny|2010|grey|Suzuki|Jimny|
Suzuki|Jimny|2020|grey|Suzuki|Jimny|
Suzuki|Swift|2019|grey|Suzuki|Swift|
Mini|Countryman|2014|grey|Mini|Countryman|
Volkswagen|Touareg|2012|grey|Volkswagen|Touareg|
Volkswagen|Sharan|2008|grey|Volkswagen|Sharan|
Volkswagen|Passat CC|2010|grey|Volkswagen|Passat CC|
BMW|X5|2016|grey|BMW|X5|
BMW|X6|2012|grey|BMW|X6|
BMW|5 Series|2012|grey|BMW|Serie 5|Sedan
BMW|2 Series|2016|grey|BMW|Serie 2|Coupe
Audi|A6|2012|grey|Audi|A6|Sedan
Audi|Q2|2018|grey|Audi|Q2|
Audi|Q7|2010|grey|Audi|Q7|
Audi|Q3|2024|grey|Audi|Q3|
Subaru|Forester|2012|grey|Subaru|Forester|
Subaru|Impreza|2010|grey|Subaru|Impreza|
Subaru|XV|2014|grey|Subaru|XV|
Volvo|XC60|2012|grey|Volvo|XC60|
Nissan|Tiida|2010|grey|Nissan|Tiida sedan|Sedan
Nissan|X-Trail|2006|grey|Nissan|X-Trail|
Nissan|Murano|2010|grey|Nissan|Murano|
Nissan|Pathfinder|2008|grey|Nissan|Pathfinder|
Mitsubishi|Outlander|2010|grey|Mitsubishi|Outlander|
Mitsubishi|L200|2016|grey|Mitsubishi|L200|
Chery|Tiggo 2|2019|grey|Chery|Tiggo 2|
Chery|Tiggo 7|2022|grey|Chery|Tiggo 7|
Chery|Tiggo 8|2023|grey|Chery|Tiggo 8|
Chery|Fulwin|2013|grey|Chery|Fulwin|
JAC|S2|2019|grey|JAC|S2|
Haval|H6|2022|grey|Haval|H6|
Haval|Jolion|2023|grey|Haval|Jolion|
BYD|Dolphin Mini|2025|grey|BYD|Dolphin Mini|
BYD|Yuan Pro|2025|grey|BYD|Yuan Pro|
Jeep|Patriot|2010|grey|Jeep|Patriot|
Jeep|Wrangler|2020|grey|Jeep|Wrangler|
Jeep|Gladiator|2022|grey|Jeep|Gladiator|
Jeep|Grand Cherokee|2020|grey|Jeep|Grand Cherokee|
Ram|2500|2014|grey|Ram|2500|
Ram|2500|2020|grey|Ram|2500|
Toyota|Prius|2018|grey|Toyota|Prius|
Toyota|C-HR|2020|grey|Toyota|C-HR|
Toyota|Innova|2018|grey|Toyota|Innova|
Honda|ZR-V|2024|grey|Honda|ZR-V|
Mercedes-Benz|GLC|2023|grey|Mercedes-Benz|GLC|
Fiat|500X|2017|grey|Fiat|500X|
Chevrolet|Equinox|2024|grey|Chevrolet|Equinox|
Toyota|Land Cruiser Prado|2020|grey|Toyota|Land Cruiser Prado|
Renault|Latitude|2012|grey|Renault|Latitude|
'@
$codigo = @'
using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

// Baja de carimageryapi.com los autos de la lista (una sola cuenta, con el saldo que tenga). La clave no se guarda.
public static class Bajador
{
    const int Tope = 200;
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
        if (hechos > 0) decir(hechos >= Tope ? "Ya tenías las 200: no queda nada por bajar." : "Ya tenías " + hechos + ". Sigo con los que faltan.");

        // Se da una vuelta por todos los que faltan: los que la página está armando se vuelven a mirar en la vuelta siguiente.
        for (int vuelta = 0; vuelta < 40 && corte == "" && hechos < Tope; vuelta++)
        {
            bool falta = false;
            foreach (var a in autos)
            {
                if (a.Listo || hechos >= Tope) continue;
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
                else if (r.Codigo == 402) corte = "Se terminó lo que tenía tu cuenta (" + cod + "). Cuando tenga más, o después del 31 a las 21 h, abrilo de nuevo y sigue donde quedó.";
                else if (r.Codigo == 0) { falta = true; a.Res = "no se pudo conectar"; if (++sinRed >= 3) corte = "No se pudo conectar (" + r.Texto + ")."; Thread.Sleep(pausa); }
                else { a.Listo = true; a.Res = r.Codigo == 422 ? "no lo pueden hacer" : "error " + r.Codigo + " " + cod; decir(hechos + "/" + Tope + "  " + a.Nombre + ": " + a.Res); }
                if (corte != "") break;
            }
            // no hay suplentes: se corta cuando ya se sabe qué pasó con todos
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
    $clave = [Microsoft.VisualBasic.Interaction]::InputBox('Pegá acá tu clave de Carimagery, la de la misma cuenta de siempre (empieza con cia_live_), y tocá Aceptar.', 'Bajar las 200 que faltan', '')
    $clave = "$clave".Trim()
    if (-not $clave) { Write-Host 'No pusiste ninguna clave. No se hizo nada.' }
    else {
        $carpeta = Join-Path ([Environment]::GetFolderPath('UserProfile')) 'Downloads\Autos Carimagery 6'
        Write-Host 'Bajando las 200 fotos, primero las que más faltan. Puede tardar un buen rato: no cierres esta ventana. Si la cerrás, la abrís de nuevo y sigue donde quedó.'; Write-Host ''
        $n = [Bajador]::Correr($clave, $lista, $carpeta, 'https://api.carimageryapi.com', 2000, [Action[string]] { param($t) Write-Host $t })
        Write-Host ''; Write-Host "Listo: $n de 200 fotos. Ya está, podés cerrar esta ventana."
    }
} catch { Write-Host "Algo falló: $($_.Exception.Message)" }

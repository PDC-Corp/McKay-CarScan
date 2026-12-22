@echo off
title Bajar los otros 100
set "YO=%~f0"
powershell -NoProfile -ExecutionPolicy Bypass -Command "$t=[IO.File]::ReadAllText($env:YO,[Text.Encoding]::UTF8); Invoke-Expression ($t.Substring($t.IndexOf('#'+'INICIO#')))"
echo.
pause
exit /b
#INICIO#
# Baja 100 autos de carimageryapi.com. No guarda la clave en ningun lado.
$ErrorActionPreference = 'Stop'
$lista = @'
Volkswagen|Gol|2003|grey|Volkswagen|Gol|
Volkswagen|Bora|2011|grey|Volkswagen|Bora|
Volkswagen|Saveiro|2010|grey|Volkswagen|Saveiro|
Volkswagen|Saveiro|2022|grey|Volkswagen|Saveiro|
Volkswagen|Fox|2013|grey|Volkswagen|Fox|
Volkswagen|CrossFox|2012|grey|Volkswagen|CrossFox|
Volkswagen|Jetta|2020|grey|Volkswagen|Vento|
Volkswagen|Golf|2003|grey|Volkswagen|Golf|
Volkswagen|Polo|2005|grey|Volkswagen|Polo|
Volkswagen|Polo Classic|2006|grey|Volkswagen|Polo Classic|
Volkswagen|Virtus|2019|grey|Volkswagen|Virtus|
Volkswagen|Nivus|2022|grey|Volkswagen|Nivus|
Volkswagen|T-Cross|2021|grey|Volkswagen|T-Cross|
Volkswagen|Tiguan|2010|grey|Volkswagen|Tiguan|
Volkswagen|Tiguan|2019|grey|Volkswagen|Tiguan|
Volkswagen|Up|2016|grey|Volkswagen|up|
Chevrolet|S10|2019|grey|Chevrolet|S10|
Chevrolet|S10|2025|grey|Chevrolet|S10|
Chevrolet|Onix|2013|grey|Chevrolet|Onix|
Chevrolet|Onix|2021|grey|Chevrolet|Onix|Hatchback
Chevrolet|Corsa|2001|grey|Chevrolet|Classic viejo|Sedan
Chevrolet|Prisma|2010|grey|Chevrolet|Prisma|
Chevrolet|Celta|2010|grey|Chevrolet|Celta|
Chevrolet|Aveo|2010|grey|Chevrolet|Aveo|
Chevrolet|Astra|2008|grey|Chevrolet|Astra|
Chevrolet|Meriva|2010|grey|Chevrolet|Meriva|
Chevrolet|Spin|2019|grey|Chevrolet|Spin|
Chevrolet|Montana|2012|grey|Chevrolet|Montana|
Chevrolet|Montana|2023|grey|Chevrolet|Montana|
Renault|Sandero Stepway|2012|grey|Renault|Stepway|
Renault|Sandero Stepway|2018|grey|Renault|Stepway|
Renault|Sandero|2010|grey|Renault|Sandero|
Renault|Sandero|2022|grey|Renault|Sandero|
Renault|Logan|2010|grey|Renault|Logan|
Renault|Logan|2015|grey|Renault|Logan|
Renault|Logan|2021|grey|Renault|Logan|
Renault|Duster|2014|grey|Renault|Duster|
Renault|Duster|2020|grey|Renault|Duster|
Renault|Dokker|2019|grey|Renault|Kangoo|
Renault|Megane|2012|grey|Renault|Megane|
Renault|Fluence|2012|grey|Renault|Fluence|
Renault|Kwid|2023|grey|Renault|Kwid|
Renault|Duster Oroch|2018|grey|Renault|Oroch|
Renault|Alaskan|2022|grey|Renault|Alaskan|
Fiat|Palio|2003|grey|Fiat|Palio|
Fiat|Strada|2010|grey|Fiat|Strada|
Fiat|Punto|2010|grey|Fiat|Punto|
Fiat|Fiorino|2016|grey|Fiat|Fiorino|Brazil
Fiat|Mobi|2018|grey|Fiat|Mobi|
Fiat|Argo|2019|grey|Fiat|Argo|
Fiat|Cronos|2024|grey|Fiat|Cronos|
Fiat|Toro|2023|grey|Fiat|Toro|
Fiat|Pulse|2022|grey|Fiat|Pulse|
Fiat|Fastback|2023|grey|Fiat|Fastback|
Fiat|500|2012|grey|Fiat|500|
Ford|Ranger|2008|grey|Ford|Ranger|
Ford|Fiesta|2008|grey|Ford|Fiesta|Brazil
Ford|Figo|2016|grey|Ford|Ka 5 puertas|
Ford|Ka|2019|grey|Ford|Ka sedan|Sedan
Ford|Focus|2013|grey|Ford|Focus|
Ford|F-250|2003|grey|Ford|F-100|
Ford|Territory|2022|grey|Ford|Territory|
Ford|Maverick|2023|grey|Ford|Maverick|
Ford|Bronco Sport|2021|grey|Ford|Bronco Sport|
Toyota|Hilux|2003|grey|Toyota|Hilux|
Toyota|Yaris|2020|grey|Toyota|Yaris|Brazil Hatchback
Toyota|Yaris Ativ|2020|grey|Toyota|Yaris sedan|
Toyota|Yaris Cross|2025|grey|Toyota|Yaris Cross|Brazil
Toyota|Etios|2015|grey|Toyota|Etios 5 puertas|Hatchback
Toyota|Fortuner|2012|grey|Toyota|SW4|
Toyota|Fortuner|2023|grey|Toyota|SW4|
Toyota|RAV4|2021|grey|Toyota|RAV4|
Citroen|C4|2010|grey|Citroën|C4|
Citroen|C4 Lounge|2015|grey|Citroën|C4 Lounge|
Citroen|C4 Cactus|2019|grey|Citroën|C4 Cactus|
Citroen|Aircross|2013|grey|Citroën|C3 Aircross|
Peugeot|206+|2010|grey|Peugeot|207|
Peugeot|2008|2022|grey|Peugeot|2008|
Peugeot|3008|2018|grey|Peugeot|3008|
Peugeot|408|2018|grey|Peugeot|408|
Honda|Civic|2014|grey|Honda|Civic|
Honda|Civic|2018|grey|Honda|Civic|
Honda|CR-V|2009|grey|Honda|CR-V|
Honda|CR-V|2014|grey|Honda|CR-V|
Honda|HR-V|2023|grey|Honda|HR-V|
Honda|Fit|2016|grey|Honda|Fit|
BMW|1 Series|2014|grey|BMW|Serie 1|
BMW|3 Series|2008|grey|BMW|Serie 3|
BMW|3 Series|2020|grey|BMW|Serie 3|
BMW|X3|2013|grey|BMW|X3|
BMW|X5|2010|grey|BMW|X5|
Nissan|Navara|2010|grey|Nissan|Frontier|
Nissan|Micra|2013|grey|Nissan|March|
Nissan|Versa|2014|grey|Nissan|Versa|
Nissan|Versa|2021|grey|Nissan|Versa|
Jeep|Compass|2022|grey|Jeep|Compass|
Jeep|Renegade|2022|grey|Jeep|Renegade|
Jeep|Commander|2022|grey|Jeep|Commander|
Audi|A3|2010|grey|Audi|A3|
Audi|A3|2016|grey|Audi|A3|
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
    class Auto { public string Marca, Modelo, Anio, Color, MarcaAca, ModeloAca, Variante, Res = "no se llegó a pedir"; public bool Listo, Bien;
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
            autos.Add(new Auto { Marca = p[0], Modelo = p[1], Anio = p[2], Color = p[3], MarcaAca = p[4], ModeloAca = p[5], Variante = p[6] });
        }
        int hechos = 0, sinRed = 0; string corte = "";
        foreach (var a in autos)
            if (File.Exists(Path.Combine(carpeta, a.Rel))) { a.Listo = a.Bien = true; a.Res = "OK"; hechos++; }
        if (hechos > 0) decir("Ya tenías " + hechos + ". Sigo con los que faltan.");

        // La página permite una sola cuenta gratis por persona: en diciembre de 2026 tiene que ser la misma que bajó los primeros 100.
        var u = Pedir(sitio + "/v1/usage", clave); int dados;
        if (u.Codigo == 200 && Campo(u.Texto, "month") == "2026-12" && int.TryParse(Campo(u.Texto, "images_delivered"), out dados) && dados < 50)
            corte = "Esta clave es de otra cuenta. La página permite una sola cuenta gratis por persona: usá la misma con la que bajaste los primeros 100.";

        // Se da una vuelta por todos los que faltan: los que la página está armando se vuelven a mirar en la vuelta siguiente.
        for (int vuelta = 0; vuelta < 40 && corte == ""; vuelta++)
        {
            bool falta = false;
            foreach (var a in autos)
            {
                if (a.Listo) continue;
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
                    decir(hechos + "/" + autos.Count + "  " + a.Nombre + ": " + a.Res); continue;
                }
                if (r.Codigo == 401) corte = "La clave no es válida. Copiala de nuevo, entera.";
                else if (cod == "email_unconfirmed") corte = "Falta confirmar el mail. Tocá el enlace del mail que te mandaron y volvé a abrir este programa: sigue donde quedó.";
                else if (r.Codigo == 402) corte = "Tu cuenta ya usó las 100 gratis de este mes. Se renuevan el 31 de diciembre a las 21 h: abrilo de nuevo después de esa hora y sigue donde quedó.";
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
    $clave = [Microsoft.VisualBasic.Interaction]::InputBox('Pegá acá tu clave de Carimagery (empieza con cia_live_) y tocá Aceptar.', 'Bajar los otros 100', '')
    $clave = "$clave".Trim()
    if (-not $clave) { Write-Host 'No pusiste ninguna clave. No se hizo nada.' }
    else {
        $carpeta = Join-Path ([Environment]::GetFolderPath('UserProfile')) 'Downloads\Autos Carimagery 2'
        Write-Host 'Bajando los otros 100 autos. Puede tardar varios minutos: no cierres esta ventana.'; Write-Host ''
        $n = [Bajador]::Correr($clave, $lista, $carpeta, 'https://api.carimageryapi.com', 2000, [Action[string]] { param($t) Write-Host $t })
        Write-Host ''; Write-Host "Listo: $n de 100 autos. Ya está, podés cerrar esta ventana."
    }
} catch { Write-Host "Algo falló: $($_.Exception.Message)" }

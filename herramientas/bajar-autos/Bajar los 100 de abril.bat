@echo off
title Bajar los 100 de abril
set "YO=%~f0"
powershell -NoProfile -ExecutionPolicy Bypass -Command "$t=[IO.File]::ReadAllText($env:YO,[Text.Encoding]::UTF8); Invoke-Expression ($t.Substring($t.IndexOf('#'+'INICIO#')))"
echo.
pause
exit /b
#INICIO#
# Baja 100 autos de carimageryapi.com. No guarda la clave en ningun lado.
$ErrorActionPreference = 'Stop'
$lista = @'
Chevrolet|Celta|2005|grey|Suzuki|Fun|Brazil
Renault|Trafic|2008|grey|Renault|Trafic|
Chevrolet|Sonic|2013|grey|Chevrolet|Sonic|Hatchback
Chevrolet|Sonic|2014|grey|Chevrolet|Sonic sedan|Sedan
Honda|CR-V|2019|grey|Honda|CR-V|
Honda|CR-V|2023|grey|Honda|CR-V|
Toyota|RAV4|2010|grey|Toyota|RAV4|
Toyota|RAV4|2016|grey|Toyota|RAV4|
Fiat|Idea|2010|grey|Fiat|Idea|
Peugeot|306|2000|grey|Peugeot|306|
Peugeot|306|2001|grey|Peugeot|306 sedan|Sedan
Fiat|Ducato|2010|grey|Fiat|Ducato|
Fiat|Ducato|2020|grey|Fiat|Ducato|
Citroen|Xsara|2003|grey|Citroën|Xsara|
Renault|Twingo|2001|grey|Renault|Twingo|
Honda|City|2010|grey|Honda|City|Sedan
Honda|City|2015|grey|Honda|City|Sedan
Honda|City|2023|grey|Honda|City|Sedan
Ram|1500|2014|grey|Ram|1500|
Ram|1500|2021|grey|Ram|1500|
Ram|Rampage|2024|grey|Ram|Rampage|
Nissan|Note|2016|grey|Nissan|Note|
Chery|QQ|2012|grey|Chery|QQ|
Hyundai|Tucson|2023|grey|Hyundai|Tucson|
Ford|Mondeo|2005|grey|Ford|Mondeo|
Mitsubishi|L200|2019|grey|Mitsubishi|L200|
Mitsubishi|L200|2003|grey|Mitsubishi|L200|
Audi|A1|2012|grey|Audi|A1|
Audi|A1|2020|grey|Audi|A1|
Ford|Bronco|2022|grey|Ford|Bronco|
Chevrolet|Cobalt|2014|grey|Chevrolet|Cobalt|Brazil
Ford|F-150|2018|grey|Ford|F-150|
Ford|F-150|2023|grey|Ford|F-150|
Peugeot|Boxer|2010|grey|Peugeot|Boxer|
Peugeot|Boxer|2018|grey|Peugeot|Boxer|
Renault|Kardian|2024|grey|Renault|Kardian|
Renault|Koleos|2018|grey|Renault|Koleos|
Chevrolet|Zafira|2008|grey|Chevrolet|Zafira|
Jeep|Grand Cherokee|2008|grey|Jeep|Grand Cherokee|
Jeep|Grand Cherokee|2014|grey|Jeep|Grand Cherokee|
Volkswagen|Caddy|2005|grey|Volkswagen|Caddy|
Honda|Accord|2010|grey|Honda|Accord|Sedan
Honda|Accord|2015|grey|Honda|Accord|Sedan
Chevrolet|Spark|2012|grey|Chevrolet|Spark|
Peugeot|106|2000|grey|Peugeot|106|
Fiat|Qubo|2013|grey|Fiat|Qubo|
Chevrolet|Blazer|2008|grey|Chevrolet|Blazer|Brazil
Kia|Sportage|2023|grey|Kia|Sportage|
Chevrolet|Trailblazer|2015|grey|Chevrolet|Trailblazer|Brazil
Chevrolet|Trailblazer|2022|grey|Chevrolet|Trailblazer|Brazil
Peugeot|Expert|2019|grey|Peugeot|Expert|
Peugeot|301|2016|grey|Peugeot|301|
Fiat|Doblo|2010|grey|Fiat|Doblò|
Hyundai|Santa Fe|2020|grey|Hyundai|Santa Fe|
Nissan|X-Trail|2017|grey|Nissan|X-Trail|
Nissan|X-Trail|2023|grey|Nissan|X-Trail|
Mercedes-Benz|C-Class|2008|grey|Mercedes-Benz|Clase C|Sedan
Mercedes-Benz|C-Class|2017|grey|Mercedes-Benz|Clase C|Sedan
Kia|Sorento|2017|grey|Kia|Sorento|
Nissan|Navara|2003|grey|Nissan|Frontier|
Toyota|Hiace|2021|grey|Toyota|Hiace|
Hyundai|i10|2012|grey|Hyundai|i10|
Hyundai|i30|2011|grey|Hyundai|i30|
Audi|Q3|2014|grey|Audi|Q3|
Audi|Q3|2021|grey|Audi|Q3|
Chevrolet|Silverado|2023|grey|Chevrolet|Silverado|
Hyundai|H-1|2012|grey|Hyundai|H-1|
Mercedes-Benz|GLC|2018|grey|Mercedes-Benz|GLC|
Renault|Scenic|2002|grey|Renault|Scénic|
Renault|Scenic|2008|grey|Renault|Scénic|
Mercedes-Benz|Vito|2017|grey|Mercedes-Benz|Vito|
Ford|Courier|2008|grey|Ford|Courier|Brazil
Chevrolet|Equinox|2019|grey|Chevrolet|Equinox|
Mercedes-Benz|A-Class|2020|grey|Mercedes-Benz|Clase A|Hatchback
Renault|Laguna|2005|grey|Renault|Laguna|
Renault|Laguna|2010|grey|Renault|Laguna|
Fiat|Tipo|2018|grey|Fiat|Tipo|Hatchback
Mercedes-Benz|GLA|2016|grey|Mercedes-Benz|GLA|
Mercedes-Benz|GLA|2022|grey|Mercedes-Benz|GLA|
Volkswagen|Beetle|2014|grey|Volkswagen|The Beetle|
Volkswagen|New Beetle|2006|grey|Volkswagen|New Beetle|
Citroen|Basalt|2025|grey|Citroën|Basalt|
Citroen|Jumper|2012|grey|Citroën|Jumper|
Citroen|C-Elysee|2017|grey|Citroën|C-Elysée|
Citroen|C3 Picasso|2012|grey|Citroën|C3 Picasso|
Jeep|Cherokee|2015|grey|Jeep|Cherokee|
Jeep|Wrangler|2012|grey|Jeep|Wrangler|
Chrysler|PT Cruiser|2006|grey|Chrysler|PT Cruiser|
Toyota|Land Cruiser Prado|2012|grey|Toyota|Land Cruiser Prado|
Mitsubishi|Lancer|2010|grey|Mitsubishi|Lancer|Sedan
Peugeot|407|2007|grey|Peugeot|407|
Peugeot|508|2014|grey|Peugeot|508|
Peugeot|406|2002|grey|Peugeot|406|
Kia|Picanto|2012|grey|Kia|Picanto|
Kia|Rio|2015|grey|Kia|Rio|
Kia|Soul|2012|grey|Kia|Soul|
Kia|Cerato|2020|grey|Kia|Cerato|
Chery|Tiggo 3|2018|grey|Chery|Tiggo 3|
Seat|Ibiza|2008|grey|Seat|Ibiza|
Seat|Cordoba|2006|grey|Seat|Córdoba|
Suzuki|Vitara|2018|grey|Suzuki|Vitara|
Mini|Countryman|2014|grey|Mini|Countryman|
Volkswagen|Touareg|2012|grey|Volkswagen|Touareg|
BMW|X5|2016|grey|BMW|X5|
BMW|5 Series|2012|grey|BMW|Serie 5|Sedan
Fiat|Bravo|2012|grey|Fiat|Bravo|
Subaru|Forester|2012|grey|Subaru|Forester|
Ford|S-Max|2010|grey|Ford|S-Max|
Dodge|Ram 1500|2010|grey|Dodge|Ram 1500|
Citroen|C4 Aircross|2014|grey|Citroën|C4 Aircross|
Volkswagen|Sharan|2008|grey|Volkswagen|Sharan|
Haval|H6|2022|grey|Haval|H6|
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

        // Las 100 de marzo son para la lista anterior: antes de abril este no pide nada. El mes lo dice la página; si no lo dice, la hora mundial.
        var u = Pedir(sitio + "/v1/usage", clave); string mes = u.Codigo == 200 ? Campo(u.Texto, "month") : "";
        if (!Regex.IsMatch(mes, "^20[0-9][0-9]-[01][0-9]$")) mes = DateTime.UtcNow.ToString("yyyy-MM", System.Globalization.CultureInfo.InvariantCulture);
        if (string.CompareOrdinal(mes, "2027-04") < 0)
            corte = "Este es el de abril: abrilo desde el 31 de marzo a las 21 h. No bajé nada, así te quedan las de marzo para el otro.";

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
    $clave = [Microsoft.VisualBasic.Interaction]::InputBox('Pegá acá tu clave de Carimagery, la de la misma cuenta de siempre (empieza con cia_live_), y tocá Aceptar.', 'Bajar los 100 de abril', '')
    $clave = "$clave".Trim()
    if (-not $clave) { Write-Host 'No pusiste ninguna clave. No se hizo nada.' }
    else {
        $carpeta = Join-Path ([Environment]::GetFolderPath('UserProfile')) 'Downloads\Autos Carimagery 5'
        Write-Host 'Bajando los 100 autos de abril. Puede tardar varios minutos: no cierres esta ventana.'; Write-Host ''
        $n = [Bajador]::Correr($clave, $lista, $carpeta, 'https://api.carimageryapi.com', 2000, [Action[string]] { param($t) Write-Host $t })
        Write-Host ''; Write-Host "Listo: $n de 100 autos. Ya está, podés cerrar esta ventana."
    }
} catch { Write-Host "Algo falló: $($_.Exception.Message)" }

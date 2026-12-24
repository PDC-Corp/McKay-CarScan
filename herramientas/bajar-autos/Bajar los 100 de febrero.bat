@echo off
title Bajar los 100 de febrero
set "YO=%~f0"
powershell -NoProfile -ExecutionPolicy Bypass -Command "$t=[IO.File]::ReadAllText($env:YO,[Text.Encoding]::UTF8); Invoke-Expression ($t.Substring($t.IndexOf('#'+'INICIO#')))"
echo.
pause
exit /b
#INICIO#
# Baja 100 autos de carimageryapi.com. No guarda la clave en ningun lado.
$ErrorActionPreference = 'Stop'
$lista = @'
Ford|Kuga|2010|grey|Ford|Kuga|
Ford|Kuga|2014|grey|Ford|Kuga|
Ford|Kuga|2018|grey|Ford|Kuga|
Ford|Kuga|2021|grey|Ford|Kuga|
Nissan|Sentra|2010|grey|Nissan|Sentra|
Nissan|Sentra|2015|grey|Nissan|Sentra|
Nissan|Sentra|2021|grey|Nissan|Sentra|
Citroen|C4 Picasso|2010|grey|Citroën|C4 Picasso|
Citroen|C4 Picasso|2016|grey|Citroën|C4 Picasso|
Citroen|Xsara Picasso|2008|grey|Citroën|Xsara Picasso|
Citroen|C5|2006|grey|Citroën|C5|
Citroen|C5|2010|grey|Citroën|C5|
Citroen|C5 Aircross|2021|grey|Citroën|C5 Aircross|
Citroen|DS3|2014|grey|DS|3|
Citroen|DS4|2013|grey|DS|4|
Fiat|Linea|2012|grey|Fiat|Linea|
Fiat|Stilo|2007|grey|Fiat|Stilo|
Peugeot|5008|2012|grey|Peugeot|5008|
Peugeot|5008|2019|grey|Peugeot|5008|
Peugeot|3008|2012|grey|Peugeot|3008|
Chevrolet|Captiva|2009|grey|Chevrolet|Captiva|
Chevrolet|Captiva|2013|grey|Chevrolet|Captiva|
Volkswagen|Passat|2008|grey|Volkswagen|Passat|
Volkswagen|Passat|2013|grey|Volkswagen|Passat|
Volkswagen|Passat|2017|grey|Volkswagen|Passat|
Volkswagen|Scirocco|2013|grey|Volkswagen|Scirocco|
Audi|A4|2007|grey|Audi|A4|
Audi|A4|2011|grey|Audi|A4|
Audi|A4|2018|grey|Audi|A4|
Audi|A5|2012|grey|Audi|A5|
Audi|A5|2019|grey|Audi|A5|
Audi|Q5|2012|grey|Audi|Q5|
Audi|Q5|2019|grey|Audi|Q5|
Audi|TT|2010|grey|Audi|TT|
Audi|TT|2016|grey|Audi|TT|
Seat|Leon|2010|grey|Seat|León|
Seat|Altea|2009|grey|Seat|Altea|
Honda|Civic|2008|grey|Honda|Civic|Sedan
Honda|Civic|2023|grey|Honda|Civic|Sedan
Ford|Ka|2010|grey|Ford|Ka|Brazil
Chevrolet|Cruze|2018|grey|Chevrolet|Cruze 5 puertas|Hatchback
Citroen|C3|2023|grey|Citroën|C3|Brazil
Volkswagen|Amarok|2025|grey|Volkswagen|Amarok|Brazil
Peugeot|2008|2025|grey|Peugeot|2008|
Citroen|Berlingo|2022|grey|Citroën|Berlingo|
Peugeot|Partner|2022|grey|Peugeot|Partner|
Volkswagen|Voyage|2019|grey|Volkswagen|Voyage|
Fiat|Uno|2019|grey|Fiat|Uno|
Renault|Clio|2014|grey|Renault|Clio Mio|Brazil
Honda|Fit|2006|grey|Honda|Fit|
BMW|X1|2018|grey|BMW|X1|
BMW|X3|2008|grey|BMW|X3|
BMW|X3|2019|grey|BMW|X3|
Nissan|Kicks|2022|grey|Nissan|Kicks|
Nissan|Kicks|2025|grey|Nissan|Kicks|
Chevrolet|Tracker|2018|grey|Chevrolet|Tracker|
Ford|Fiesta|2015|grey|Ford|Fiesta sedan|Sedan
Ford|Focus|2010|grey|Ford|Focus sedan|Sedan
Ford|Focus|2016|grey|Ford|Focus sedan|Sedan
Volkswagen|Fox|2018|grey|Volkswagen|Fox|
Volkswagen|Golf|2011|grey|Volkswagen|Golf|
Volkswagen|Up|2019|grey|Volkswagen|up|
Peugeot|208|2013|grey|Peugeot|208|
Hyundai|Tucson|2008|grey|Hyundai|Tucson|
Hyundai|Tucson|2013|grey|Hyundai|Tucson|
Hyundai|Tucson|2018|grey|Hyundai|Tucson|
Hyundai|Santa Fe|2010|grey|Hyundai|Santa Fe|
Hyundai|Santa Fe|2015|grey|Hyundai|Santa Fe|
Hyundai|Creta|2018|grey|Hyundai|Creta|
Hyundai|Creta|2023|grey|Hyundai|Creta|Brazil
Kia|Sportage|2008|grey|Kia|Sportage|
Kia|Sportage|2013|grey|Kia|Sportage|
Kia|Sportage|2018|grey|Kia|Sportage|
Kia|Cerato|2012|grey|Kia|Cerato|
Kia|Cerato|2016|grey|Kia|Cerato|
Kia|Sorento|2012|grey|Kia|Sorento|
Ford|Mondeo|2010|grey|Ford|Mondeo|
Ford|Mondeo|2016|grey|Ford|Mondeo|
Ford|Transit|2016|grey|Ford|Transit|
Mercedes-Benz|Sprinter|2010|grey|Mercedes-Benz|Sprinter|
Mercedes-Benz|Sprinter|2020|grey|Mercedes-Benz|Sprinter|
Mercedes-Benz|C-Class|2012|grey|Mercedes-Benz|Clase C|
Mercedes-Benz|A-Class|2015|grey|Mercedes-Benz|Clase A|
Renault|Master|2008|grey|Renault|Master|
Renault|Master|2016|grey|Renault|Master|
Renault|Symbol|2010|grey|Renault|Symbol|
Renault|Captur|2018|grey|Renault|Captur|Brazil
Renault|Koleos|2012|grey|Renault|Koleos|
Chery|Tiggo|2012|grey|Chery|Tiggo|
Chery|Tiggo 4|2021|grey|Chery|Tiggo 4|
Mini|Cooper|2010|grey|Mini|Cooper|
Mini|Cooper|2016|grey|Mini|Cooper|
Volkswagen|Tera|2025|grey|Volkswagen|Tera|
Suzuki|Grand Vitara|2010|grey|Suzuki|Grand Vitara|
Dodge|Journey|2012|grey|Dodge|Journey|
Mitsubishi|L200|2012|grey|Mitsubishi|L200|
Nissan|Tiida|2010|grey|Nissan|Tiida|
Nissan|X-Trail|2012|grey|Nissan|X-Trail|
Chevrolet|Vectra|2008|grey|Chevrolet|Vectra|Brazil
Suzuki|Swift|2010|grey|Suzuki|Swift|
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

        // Las 100 de enero son para la segunda lista: antes de febrero este no pide nada. El mes lo dice la página; si no lo dice, la hora mundial.
        var u = Pedir(sitio + "/v1/usage", clave); string mes = u.Codigo == 200 ? Campo(u.Texto, "month") : "";
        if (!Regex.IsMatch(mes, "^20[0-9][0-9]-[01][0-9]$")) mes = DateTime.UtcNow.ToString("yyyy-MM", System.Globalization.CultureInfo.InvariantCulture);
        if (string.CompareOrdinal(mes, "2027-02") < 0)
            corte = "Este es el de febrero: abrilo desde el 31 de enero a las 21 h. No bajé nada, así te quedan las de enero para el otro.";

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
                else if (r.Codigo == 402) corte = "Tu cuenta ya usó las 100 gratis de este mes. Se renuevan el último día del mes a las 21 h: abrilo de nuevo después de esa hora y sigue donde quedó.";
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
    $clave = [Microsoft.VisualBasic.Interaction]::InputBox('Pegá acá tu clave de Carimagery, la de la misma cuenta de siempre (empieza con cia_live_), y tocá Aceptar.', 'Bajar los 100 de febrero', '')
    $clave = "$clave".Trim()
    if (-not $clave) { Write-Host 'No pusiste ninguna clave. No se hizo nada.' }
    else {
        $carpeta = Join-Path ([Environment]::GetFolderPath('UserProfile')) 'Downloads\Autos Carimagery 3'
        Write-Host 'Bajando los 100 autos de febrero. Puede tardar varios minutos: no cierres esta ventana.'; Write-Host ''
        $n = [Bajador]::Correr($clave, $lista, $carpeta, 'https://api.carimageryapi.com', 2000, [Action[string]] { param($t) Write-Host $t })
        Write-Host ''; Write-Host "Listo: $n de 100 autos. Ya está, podés cerrar esta ventana."
    }
} catch { Write-Host "Algo falló: $($_.Exception.Message)" }

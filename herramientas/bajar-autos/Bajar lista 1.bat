@echo off
title Bajar lista 1
set "YO=%~f0"
powershell -NoProfile -ExecutionPolicy Bypass -Command "$t=[IO.File]::ReadAllText($env:YO,[Text.Encoding]::UTF8); Invoke-Expression ($t.Substring($t.IndexOf('#'+'INICIO#')))"
echo.
pause
exit /b
#INICIO#
# Baja 100 autos de carimageryapi.com. No guarda la clave en ningun lado.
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
        if (hechos > 0) decir(hechos >= Tope ? "Ya tenías las 100: no queda nada por bajar." : "Ya tenías " + hechos + ". Sigo con los que faltan.");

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
    $clave = [Microsoft.VisualBasic.Interaction]::InputBox('Pegá acá tu clave de Carimagery, la de la misma cuenta de siempre (empieza con cia_live_), y tocá Aceptar.', 'Bajar lista 1 de 2', '')
    $clave = "$clave".Trim()
    if (-not $clave) { Write-Host 'No pusiste ninguna clave. No se hizo nada.' }
    else {
        $carpeta = Join-Path ([Environment]::GetFolderPath('UserProfile')) 'Downloads\Autos Carimagery 6'
        Write-Host 'Bajando la lista 1: 100 fotos. Puede tardar un buen rato: no cierres esta ventana. Si la cerrás, la abrís de nuevo y sigue donde quedó.'; Write-Host ''
        $n = [Bajador]::Correr($clave, $lista, $carpeta, 'https://api.carimageryapi.com', 2000, [Action[string]] { param($t) Write-Host $t })
        Write-Host ''; Write-Host "Listo: $n de 100 fotos. Ya está, podés cerrar esta ventana."
    }
} catch { Write-Host "Algo falló: $($_.Exception.Message)" }

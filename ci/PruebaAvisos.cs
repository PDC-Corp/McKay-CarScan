// MCKAY CARSCAN - Pruebas de los avisos del modelo: campañas por chasis y mala fama.
// Los chasis son inventados: sirven para probar justo adentro y justo afuera de cada rango.
using System;
using System.Collections.Generic;
using System.IO;

namespace McKayCarScan
{
    public static class PruebaAvisos
    {
        static List<string> mal;
        static Revision R(string vin, string marca, string modelo, string anio, string comb, string motor)
        {
            var rv = new Revision { Vin = vin, Combustible = comb, AnioModelo = anio.Length > 0 ? anio : Vin.Anio(vin), Marca = Vin.Fabricante(vin) };
            string c = comb == "Diésel" ? "diesel" : comb == "Nafta" ? "nafta" : "";
            string antes = Modelos.ArchivoElegidos, f = Path.GetTempFileName(); bool sin = Modelos.SinElegidos;
            try
            {
                Modelos.ArchivoElegidos = f; Modelos.SinElegidos = false;
                string pat = modelo.Length > 0 ? "XX111XX" : "";
                if (modelo.Length > 0) Modelos.Elegir(vin, pat, marca, modelo, motor, "");
                rv.Auto = Modelos.Reconocer(vin, pat, rv.Marca, rv.AnioModelo, c, 0);
            }
            finally { Modelos.ArchivoElegidos = antes; Modelos.SinElegidos = sin; File.Delete(f); }
            return rv;
        }
        // El número es el orden: 0 seguro, 1 con «solo si», 2 el aviso no publica chasis, 3 no tengo el chasis
        static void Ver(string t, Revision rv, string espera)
        {
            var l = new List<string>(); string antes = rv.Resultado; int h = rv.Hallazgos.Count;
            foreach (var x in Avisos.DeCampanas(rv)) { l.Add(x.Id + (x.Orden == 0 ? "" : "?" + x.Orden)); if (x.Orden == 1 && x.Condicion.Length == 0) mal.Add(t + ": no dice la condición"); }
            foreach (var x in Avisos.DeFama(rv)) { l.Add(x.Id.Split('|')[0] + (x.Orden == 0 ? "" : "?")); if ((x.Orden > 0) != (x.Condicion.StartsWith("El problema es de: ", StringComparison.Ordinal) || x.Condicion.StartsWith("Fijate si ", StringComparison.Ordinal))) mal.Add(t + ": mal la condición"); }
            string g = string.Join(" ", l.ToArray());
            if (g != espera) mal.Add(t + ": dio «" + g + "» y tenía que dar «" + espera + "»");
            if (rv.Resultado != antes || rv.Hallazgos.Count != h) mal.Add(t + ": cambió el resultado");
        }

        static EntradaHistorial E(string archivo, string fecha, string vin, string modelo, string anio) { return new EntradaHistorial { Archivo = Path.Combine(Historial.Carpeta, archivo), Fecha = DateTime.Parse(fecha, System.Globalization.CultureInfo.InvariantCulture), Vin = vin, Patente = "", Marca = "", Anio = anio, Modelo = modelo, Resultado = "ok", ResultadoTexto = "" }; }
        static string Nuevos(params EntradaHistorial[] l)
        {
            var g = new List<AutoHistorial>(); foreach (var e in l) { var a = new AutoHistorial(); a.Veces.Add(e); g.Add(a); }
            var r = new List<string>(); foreach (var n in Avisos.Nuevos(g)) r.Add(n.Auto + ":" + string.Join(",", n.Ids.ToArray())); return string.Join(" ", r.ToArray());
        }
        // Los autos ya revisados: avisa solo de lo que se cargó después de la última lectura, y una sola vez
        public static List<string> Guardados()
        {
            var m = new List<string>(); string antes = Historial.Carpeta, c = Path.Combine(Path.GetTempPath(), "llamados-prueba-" + Guid.NewGuid().ToString("N"));
            Action<string, string, string> es = delegate(string q, string dio, string va) { if (dio != va) m.Add(q + ": dio «" + dio + "» y tenía que dar «" + va + "»"); };
            try
            {
                Historial.Carpeta = c;
                es("Cronos por chasis", Nuevos(E("a.html", "2026-12-20T10:00:00", "8AP359AFDSU425000", "Fiat Cronos 2025", "2025")), "Fiat Cronos:fiat-agua-cronos");
                es("Cronos leído después", Nuevos(E("a.html", "2027-01-02T10:00:00", "8AP359AFDSU425000", "Fiat Cronos 2025", "2025")), "");
                es("Cronos fuera", Nuevos(E("a.html", "2026-12-20T10:00:00", "8AP359AFDSU499999", "Fiat Cronos 2025", "2025")), "");
                es("Mobi por modelo", Nuevos(E("a.html", "2026-12-20T10:00:00", "", "Fiat Mobi 2018", "")), "Fiat Mobi:fiat-luzfreno-mobi,fiat-rele-mobi");
                es("Mobi sin año", Nuevos(E("a.html", "2026-12-20T10:00:00", "", "Fiat Mobi", "")), "");
                es("Palio que ya lo sabía", Nuevos(E("a.html", "2026-12-26T10:00:00", "", "Fiat Palio 2016", "2016")), "");
                es("Sin modelo", Nuevos(E("a.html", "2026-12-20T10:00:00", "8AP359AFDSU425000", "", "2025")), "");
                es("HR-V", Nuevos(E("a.html", "2026-12-28T10:00:00", "8C3RV1830J1608000", "Honda HR-V 2018", "2018")), "Honda HR-V:honda-freno-hrv-183");
                var g = new AutoHistorial(); g.Veces.Add(E("b.html", "2026-12-21T10:00:00", "", "Fiat Mobi 2018", "")); g.Veces.Add(E("a.html", "2026-12-20T10:00:00", "", "", "")); var l = new List<AutoHistorial> { g };
                var n = Avisos.Nuevos(l); if (n.Count != 1 || n[0].Lectura != null || n[0].Que != "luz de freno y relé del motor") m.Add("Mobi con dos lecturas: " + n.Count + (n.Count > 0 ? " " + n[0].Que : ""));
                if (n.Count == 1) { Avisos.MarcarVisto(n[0]); if (Avisos.Nuevos(l).Count != 0) m.Add("Después de «Listo» tiene que callarse"); }
            }
            finally { Historial.Carpeta = antes; try { Directory.Delete(c, true); } catch (IOException) { } }
            foreach (var q in Avisos.Consultas) if (q.Marca.Length == 0 || !q.Pagina.StartsWith("https://", StringComparison.Ordinal) || !q.Pide.StartsWith("chasis", StringComparison.Ordinal) || q.Pagina.IndexOf('|') >= 0) m.Add("Consulta de " + q.Marca + ": falta un dato");
            if (Avisos.ConsultaDe("fiat") == null || Avisos.ConsultaDe("Citroën") == null || Avisos.ConsultaDe("Ram") == null || Avisos.ConsultaDe("Honda") != null) m.Add("La página de cada marca");
            return m;
        }

        public static List<string> Todos(out int cuantos)
        {
            mal = new List<string>();
            Ver("Gol 2015 dentro",R("9BWAB45U8FT012345","","","","Nafta",""),"vw-takata-gol");
            Ver("Gol 2015 pasado",R("9BWAB45U8FT093603","","","","Nafta",""),"");
            Ver("Gol 2012 antes",R("9BWAB45U8CT051334","","","","Nafta",""),"");
            Ver("Gol 2014 cualquiera",R("9BWAB45U8ET999999","","","","Nafta",""),"vw-takata-gol");
            Ver("Gol 2014 otra planta",R("9BWAB45U8EA999999","","","","Nafta",""),"");
            Ver("Gol tapado",R("9BWAB45U8F0000000","","","","Nafta",""),"vw-takata-gol?3");
            Ver("Gol 2017",R("9BWAB45U8HT012345","","","","Nafta",""),"imotion?");
            Ver("Virtus 2026",R("9BWDA6BZ8TX010000","","","","Nafta",""),"vw-freno-virtus");
            Ver("Virtus 2026 fuera",R("9BWDA6BZ8TX020000","","","","Nafta",""),"");
            Ver("Amarok 2017 sin combustible",R("8AWDB42H5HA000500","","","","Diésel",""),"vw-amarok-asientos vw-amarok-v6?2 amarok?");
            Ver("Amarok V6 elegida",R("8AWDB42H5HA000500","Volkswagen","Amarok","","Diésel","3.0 V6 TDI"),"vw-amarok-asientos vw-amarok-v6?2");
            Ver("Ka 2019 sin modelo",R("9BFZH55L3K8211900","","","","Nafta",""),"ford-19c07-ka?1 ford-19s21?1 correa-ka?");
            Ver("Ka 2019 elegido",R("9BFZH55L3K8211900","Ford","Ka","","Nafta","1.5 Dragon"),"ford-19c07-ka ford-19s21 correa-ka");
            Ver("Ka 2018 4 cil",R("9BFZH55L3J8000000","Ford","Ka","","Nafta","1.5 Sigma"),"");
            Ver("208 2021 1.6",R("8AD3CEC5XMG500000","Peugeot","208","2021","Nafta","1.6 VTi 16v (EC5)"),"");
            Ver("208 2021 1.2",R("8AD3CEC5XMG500000","Peugeot","208","2021","Nafta","1.2 PureTech (EB2)"),"correa-208");
            Ver("208 2021 no sabe",R("8AD3CEC5XMG500000","Peugeot","208","2021","Nafta",""),"correa-208?");
            Ver("208 2025 bomba",R("8AD3CEC5XSG520000","Peugeot","208","","Nafta",""),"peugeot-bomba-208 peugeot-direccion-208?2");
            Ver("208 2025 sin modelo",R("8AD3CEC5XSG520000","","","","Nafta",""),"peugeot-bomba-2008?1 peugeot-bomba-208?1 peugeot-masa-2008?1");
            Ver("Cruze nuevo",R("8AGBN69S0HR100000","Chevrolet","Cruze","","Nafta","1.4 Turbo (Ecotec LE2)"),"cruze");
            Ver("Cruze 2013 Takata",R("KL1PJ5E50DK000001","Chevrolet","Cruze","","Nafta",""),"gm-takata-cruze enfriador-cruze");
            Ver("Hilux 2010 diesel",R("8AJFZ29G506012345","Toyota","Hilux","2010","Diésel",""),"takata-modelo-hilux?2 hilux?");
            Ver("Hilux 2016 sensores",R("8AJBA3CD5G1560100","","","","Diésel",""),"toyota-sensores");
            Ver("Hilux 2.5",R("8AJFZ29G506012345","Toyota","Hilux","2010","Diésel","2.5 D-4D (2KD-FTV)"),"takata-modelo-hilux?2");
            Ver("Focus nafta 2015",R("","Ford","Focus","2015","Nafta",""),"powershift?");
            Ver("307 HDi",R("","Peugeot","307","2008","Diésel",""),"direccion enfriador-psa");
            Ver("307 nafta",R("","Peugeot","307","2008","Nafta",""),"direccion caja-4?");
            Ver("C4 1.6",R("","Citroën","C4","2010","Nafta","1.6 16v (TU5)"),"direccion");
            Ver("C4 Lounge",R("","Citroën","C4 Lounge","2015","Nafta","1.6 VTi (EC5)"),"takata-modelo-citroenc4lounge?2");
            Ver("DS 3 1.2",R("","DS","3","2018","Nafta","1.2 PureTech turbo (EB2DT)"),"takata-modelo-ds3?2 correa-ds");
            Ver("DS 3 1.6",R("","DS","3","2018","Nafta","1.6 VTi (Prince)"),"takata-modelo-ds3?2");
            Ver("DS 3 no sabe",R("","DS","3","2018","Nafta",""),"takata-modelo-ds3?2 correa-ds? thp?");
            Ver("Mini 2008",R("","Mini","Cooper S","2008","Nafta",""),"mini");
            Ver("Mini 2010 no sabe",R("","Mini","Cooper S","2010","Nafta",""),"mini?");
            Ver("Mini 2012",R("","Mini","Cooper S","2012","Nafta",""),"");
            Ver("206",R("","Peugeot","206","2008","Nafta","1.4 8v (TU3)"),"block-14 eje-206");
            Ver("207 1.6",R("","Peugeot","207","2010","Nafta","1.6 16v (TU5)"),"airbag-207 piso-207 caja-4? eje-206?");
            Ver("Berlingo diesel",R("","Citroën","Berlingo","2015","Diésel",""),"hdi");
            Ver("Ranger 2017 sin chasis",R("","Ford","Ranger","2017","Diésel","3.2 TDCi (Duratorq Puma)"),"ford-19s12?3 ranger-22");
            Ver("Tracker sin año",R("","Chevrolet","Tracker","","Nafta",""),"gm-tracker-brazo-1518?2 gm-tracker-brazo-2020?2 gm-takata-tracker?3 gm-tracker-brazo?3 gm-tracker-cinturon?3 agua-tracker? correa-chevrolet?");
            Ver("Corolla 2015",R("9BRBD3HE5F0250300","","","","Nafta",""),"takata-modelo-corolla?2");
            Ver("Spin 2014",R("9BGJC7520EB150000","Chevrolet","Spin","","Nafta",""),"gm-agua-spin gm-bomba-spin agua-spin");
            Ver("Onix 2017",R("9BGKS48L0HG200000","Chevrolet","Onix","","Nafta",""),"gm-rele-onix");
            Ver("Onix 2016 nada",R("9BGKS48L0GG200000","Chevrolet","Onix","","Nafta",""),"");
            Ver("Stepway 2021 llave",R("8A15SRYEGML430000","Renault","Stepway","","Nafta",""),"renault-arranque-stepway");
            Ver("Sandero 2021 fuera",R("8A15SRYE5ML470000","Renault","Sandero","","Nafta",""),"");
            Ver("Duster 2018",R("93YHSR09EJJ200000","Renault","Duster","","Nafta",""),"renault-servofreno-duster");
            Ver("Oroch 2019",R("93Y9SR5A3KJ700000","Renault","Oroch","","Nafta",""),"renault-airbag-oroch");
            Ver("Captur 2017",R("93YRHAAA2HJ400000","","","","Nafta",""),"renault-capo-captur");
            Ver("Kwid 2022",R("93YRBB003NJ500000","Renault","Kwid","","Nafta",""),"renault-kwid");
            Ver("Golf 2016 resortes",R("3VWCP6AU5GM012345","Volkswagen","Golf","","Nafta",""),"vw-resortes-golf vw-16v?");
            Ver("Tiida 2009",R("3N1BC1CD59K400000","","","","Nafta",""),"nissan-airbag-tiida");
            Ver("Mondeo 2017 turbo",R("","Ford","Mondeo","2017","Nafta","2.0 EcoBoost (desde 2015)"),"ford-mondeo-mangueras?2 kuga");
            Ver("Mondeo 2012 turbo",R("","Ford","Mondeo","2012","Nafta","2.0 EcoBoost"),"");
            Ver("Voyage 2012",R("","Volkswagen","Voyage","2012","Nafta",""),"vw-takata-voyage?3 imotion?");
            Ver("Versa 2021",R("","Nissan","Versa","2021","Nafta",""),"nissan-direccion-versa?2");
            Ver("Clio 2010 nada",R("","Renault","Clio","2010","Nafta",""),"");
            Ver("Frontier 2012 airbag",R("MNTVCUD40C6003000","Nissan","Frontier","","Diésel",""),"nissan-airbag-frontier");
            Ver("Frontier 2016 fuera",R("MNTVCUD40G6003000","Nissan","Frontier","","Diésel",""),"nissan-freno-frontier?2");
            Ver("Fiat 500 2012",R("3C3AFFAR0CT200000","Fiat","500","","Nafta",""),"fiat-500-cable-caja");
            Ver("Accord 2005",R("","Honda","Accord","2005","Nafta",""),"honda-airbag-accord?2");
            Ver("Renegade 2020",R("","Jeep","Renegade","2020","Nafta",""),"jeep-airbag-renegade?3");
            Ver("Renegade 2020 dentro",R("988611152LK250000","Jeep","Renegade","","Nafta",""),"jeep-airbag-renegade");
            Ver("Renegade 2020 fuera",R("988611152LK260000","Jeep","Renegade","","Nafta",""),"");
            Ver("Renegade 2023 bomba",R("988611152PK509500","","","","Nafta",""),"jeep-bomba-renegade?1");
            Ver("Compass 2023 bomba",R("988675152PKL50000","Jeep","Compass","","Nafta",""),"jeep-bomba-compass");
            Ver("Partner 2024",R("8AEGCNFN8RG530000","Peugeot","Partner","","Diésel",""),"peugeot-tablero-partner hdi");
            Ver("Partner 2024 fuera",R("8AEGCNFN8RG570000","Peugeot","Partner","","Diésel",""),"hdi");
            Ver("C3 Aircross 2024",R("935SUNFN8RB520000","Citroën","C3 Aircross","","Nafta",""),"citroen-cables-aircross?1");
            Ver("Toro 2024 hebillas",R("988226155RKF20000","Fiat","Toro","","Diésel",""),"fiat-hebillas-toro");
            Ver("Cronos 2023 cinturones",R("8AP359AFDPU250000","Fiat","Cronos","","Nafta",""),"fiat-cinturonatras-cronos firefly?");
            Ver("Ram 1500 2025",R("1C6RREJT0SN700000","Ram","1500","","Nafta",""),"ram-tablero-1500");
            Ver("Ram 1500 2022",R("1C6RREJT0NG150000","Ram","1500","","Nafta",""),"ram-airbag-1500");
            Ver("Corolla Cross 2024",R("","Toyota","Corolla Cross","2024","Nafta",""),"toyota-semieje-corollacross?2");
            Ver("Maverick 2025",R("","Ford","Maverick","2025","Nafta",""),"ford-p-maverick?2 ford-26s36?3");
            Ver("Clase A 2019",R("","Mercedes-Benz","Clase A","2019","Nafta",""),"mercedes-airbag-tuercas?2");
            Ver("Montana 2020",R("9BGCA8060LB150000","Chevrolet","Montana","","Nafta",""),"gm-airbag-montana");
            Ver("Montana 2020 fuera",R("9BGCA8060LB180000","Chevrolet","Montana","","Nafta",""),"");
            Ver("EcoSport 2010 1.6",R("","Ford","EcoSport","2010","Nafta","1.6 Zetec Rocam"),"agua-ecosport");
            Ver("EcoSport 2010 diesel",R("","Ford","EcoSport","2010","Diésel","1.4 TDCi (PSA DV4)"),"");
            Ver("Etios 2015",R("","Toyota","Etios","2015","Nafta",""),"takata-modelo-etios?2 gnc-etios?");
            Ver("Siena 2015 1.4",R("","Fiat","Siena","2015","Nafta","1.4 Fire"),"takata-modelo-siena?2 airbag-fiat");
            Ver("C3 2008",R("","Citroën","C3","2008","Nafta","1.6 16v (TU5)"),"direccion-c3");
            Ver("C3 2014 nuevo",R("","Citroën","C3","2014","Nafta","1.5 8v"),"takata-modelo-citroenc3?2");
            Ver("408 2013 HDi",R("","Peugeot","408","2013","Diésel","HDi"),"peugeot-thp-408?3 abs-408");
            Ver("208 2014 1.5",R("","Peugeot","208","2014","Nafta","1.5 8v"),"agua-208 block-208 correa-seca-208");
            Ver("208 2016 1.6",R("","Peugeot","208","2016","Nafta","1.6 VTi 16v (EC5)"),"peugeot-limpia-208?2 agua-208 correa-seca-208 caja-4-208?");
            Ver("207 2012 1.4",R("","Peugeot","207","2012","Nafta","1.4 8v (TU3, 207 Compact)"),"airbag-207 piso-207 block-14? eje-206?");
            Ver("207 2012 1.6",R("","Peugeot","207","2012","Nafta","1.6 16v (TU5)"),"airbag-207 piso-207 caja-4? eje-206?");
            Ver("Partner 2010 1.4",R("","Peugeot","Partner","2010","Nafta","1.4 8v (TU3)"),"block-14");
            Ver("Partner 2010 diesel",R("","Peugeot","Partner","2010","Diésel",""),"enfriador-psa hdi?");
            Ver("C3 2010 1.4",R("","Citroën","C3","2010","Nafta","1.4 8v (TU3)"),"block-14 direccion-c3");
            Ver("Cruze 2012 1.8",R("","Chevrolet","Cruze","2012","Nafta","1.8 Ecotec"),"gm-takata-cruze?3 enfriador-cruze");
            Ver("Duster 2014 1.6",R("","Renault","Duster","2014","Nafta","1.6 16v (K4M)"),"caja-duster");
            Ver("Duster 2014 2.0",R("","Renault","Duster","2014","Nafta","2.0 16v (F4R)"),"");
            Ver("Suran 2010",R("","Volkswagen","Suran","2010","Nafta",""),"agua-suran imotion?");
            Ver("Prisma 2015",R("","Chevrolet","Prisma","2015","Nafta",""),"embrague-prisma?");
            Ver("Fiesta 2014 Kinetic",R("","Ford","Fiesta","2014","Nafta","1.6 Sigma Ti-VCT"),"ford-a15s03-fiesta?3 tapones-fiesta powershift?");
            Ver("Fiesta 2012 viejo",R("","Ford","Fiesta","2012","Nafta","1.6 Zetec Rocam"),"ford-a15s03-fiesta?3");
            Ver("Cronos 2025 agua",R("8AP359AFDSU425000","Fiat","Cronos","","Nafta",""),"fiat-agua-cronos firefly");
            Ver("Cronos 2025 freno",R("8AP359AFDSU396000","Fiat","Cronos","","Nafta",""),"fiat-frenomano-cronos firefly");
            Ver("Argo 2019",R("9BD358A4NKYH80000","Fiat","Argo","","Nafta",""),"fiat-direccion-argo fiat-rele-argo?2 firefly?");
            Ver("Argo 2019 fuera",R("9BD358A4NKYH90000","Fiat","Argo","","Nafta",""),"fiat-rele-argo?2 firefly?");
            Ver("Toro 2025",R("988226155SKG00001","Fiat","Toro","","Diésel",""),"fiat-agua-toro");
            Ver("Mobi 2018",R("","Fiat","Mobi","2018","Nafta",""),"fiat-luzfreno-mobi?2 fiat-rele-mobi?2");
            Ver("HR-V 2018 freno",R("8C3RV1830J1608000","Honda","HR-V","","Nafta",""),"honda-freno-hrv-183 honda-bomba-hr-v?2");
            Ver("CR-V 2010",R("","Honda","CR-V","2010","Nafta",""),"takata-modelo-crv?2");
            Ver("CR-V 2020",R("","Honda","CR-V","2020","Nafta",""),"honda-cinturon-crv?2");
            Ver("City 2012",R("","Honda","City","2012","Nafta",""),"takata-modelo-city?2");
            Ver("Mondeo 2008",R("","Ford","Mondeo","2008","Nafta",""),"ford-20s32-mondeo?2");
            Ver("2008 2025 cable",R("8AD000000SG555000","Peugeot","2008","","Nafta",""),"peugeot-bomba-2008 peugeot-masa-2008");
            Ver("Allspace 2018",R("","Volkswagen","Tiguan","2018","Nafta",""),"vw-rotulas-allspace?2 vw-resortes-tiguan?3");
            Ver("A4 2006",R("","Audi","A4","2006","Nafta",""),"audi-airbag-a4?2");
            Ver("Nada",new Revision(),"");
            // Los dos límites de cada rango entran, y el número de al lado no
            foreach (var c in Avisos.Campanas) foreach (var r in c.Rangos)
            {
                string p = (c.Principios.Length > 0 ? c.Principios[c.Id == "ford-a15s03-fiesta" && r[0][1] == 'B' ? 1 : 0] : c.Marca == "Peugeot" ? "8AD" : c.Marca == "Citroën" ? "935" : c.Marca == "Ram" ? "1C6" : "8AF").Replace('?', 'A').PadRight(9, 'A');
                foreach (var x in r) if (!Avisos.EnRango(c, p + x.Replace('?', 'T'))) mal.Add(c.Id + ": no entra " + x);
                int n;
                if (int.TryParse(r[1].Substring(2), out n) && n < 999999 && Avisos.EnRango(c, p + r[1].Substring(0, 2).Replace('?', 'T') + (n + 1).ToString("000000"))) mal.Add(c.Id + ": entra uno más que " + r[1]);
                if (int.TryParse(r[0].Substring(2), out n) && n > 0 && Avisos.EnRango(c, p + r[0].Substring(0, 2).Replace('?', 'T') + (n - 1).ToString("000000"))) mal.Add(c.Id + ": entra uno menos que " + r[0]);
                if (Avisos.EnRango(c, "ZZZ" + p.Substring(3) + r[0].Replace('?', 'T'))) mal.Add(c.Id + ": entra otra marca");
            }
            foreach (var c in Avisos.Campanas)
                if (c.Corta.Length == 0 || c.Falla.Length == 0 || !c.Aviso.StartsWith("https://", StringComparison.Ordinal) || c.Desde > c.Hasta || (c.Alcanza && c.Principios.Length == 0)) mal.Add(c.Id + ": falta un dato");
            // Cada tarjeta de mala fama tiene que poder avisar en algún motor y año
            foreach (var x in MalaFama.Todos)
            {
                bool si = false;
                if (x.Motor.Length == 0) mal.Add(x.Id + ": falta qué motores");
                for (int y = x.Desde; y <= x.Hasta && !si; y++) foreach (var m in Modelos.MotoresDe(x.Marca, x.Modelo))
                {
                    var rv = new Revision { AnioModelo = y.ToString(), Combustible = m.Combustible == "diesel" ? "Diésel" : "Nafta", Auto = new AutoReconocido { Marca = x.Marca, Modelo = x.Modelo, Motor = m.Texto } };
                    rv.Auto.MotoresPosibles.Add(m.Texto);
                    if (Avisos.DeFama(rv).Exists(delegate(AvisoModelo q) { return q.Id == x.Id; })) si = true;
                }
                if (!si) mal.Add(x.Id + ": nunca avisa");
            }
            cuantos = 114;
            return mal;
        }
    }
}

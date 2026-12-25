#!/usr/bin/env python3
"""MCKAY CARSCAN - Reconocer más modelos por el principio del chasis. Copyright (c) 2026 PDC. GPL-3.0
Agrega a app/datos/modelos.tsv lo que dice esta tabla, después de lo que ya estaba. Todo entra como «probable»: la app pregunta «¿es este?».
Cada regla sale de una lista oficial con marca, modelo y chasis, o de la base pública de chasis de Estados Unidos; «n» es cuántos autos de la lista la muestran.
Se copió solo el principio del chasis (dice el modelo), nunca el número entero. Uso: python3 herramientas/autos/chasis.py"""
import os
F = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'app', 'datos', 'modelos.tsv')
S = 'https://servicios.infoleg.gob.ar/infolegInternet/anexos/345000-349999/349082/disp2-3.pdf'      # Ministerio de Seguridad, vehículos secuestrados
B = 'https://documentosboletinoficial.buenosaires.gob.ar/publico/PE-DIS-MEFGC-DGGFA-23-18-ANX.pdf'      # Ciudad de Buenos Aires, subasta de autos
A = 'https://www.argentina.gob.ar/bienesdelestado/ventas-bienes-muebles/subasta-publica-392-0022-spu25'      # subasta del Estado
N = 'https://vpic.nhtsa.dot.gov/'      # base de chasis de NHTSA
W = 'https://en.wikipedia.org/wiki/List_of_Fiat_vehicles'      # el número de modelo de Fiat va en los lugares 4 a 6
R = 'https://www.renault.com.ar/recall.html'
C = 'https://clubvw.org.au/vwvin'
J = 'https://www.stj.jus.br'      # fallos y diarios oficiales publicados, que nombran el auto con su modelo y su chasis
T = '''
# Renault
8A1 4-5 BB|CB|LB Renault|Clio|hatchback 2001-2016 S 8
8A1 4-5 FC|KC Renault|Kangoo|utilitario 1999-2018 S 9
8A1 4-5 LZ Renault|Fluence|sedan 2010-2018 S 1
8A1 4-5 BA|LA Renault|Mégane|hatchback 1997-2009 S 2
93Y 4-5 LM Renault|Mégane|sedan 2006-2011 S 2
93Y 4-6 LSR Renault|Logan|sedan 2007-2014 S 2
93Y 4-6 BSR Renault|Sandero|hatchback 2008-2014 S 5
93Y|8A1 4-6 5SR Renault|Sandero|hatchback 2014-2026 S 3
93Y|9FB 4-6 HSR Renault|Duster|suv 2011-2026 S 3
93Y 4-6 9SR Renault|Oroch|pickupchica 2015-2026 R 6
93Y 4-6 RBB Renault|Kwid|hatchback 2017-2026 R 1
93Y 4-6 MAF Renault|Master|utilitario 2013-2026 J 10
93Y 4-6 HJD Renault|Duster|suv 2021-2026 J 2
8A1|93Y 4-5 JA Renault|Scénic|hatchback 1999-2011 J 1
93Y 4-6 RHA Renault|Captur|suv 2017-2024 R 4
8A1 4-6 8SR|0SR Renault|Kangoo|utilitario 2018-2026 R 2
# Peugeot
8AD|936 4-5 2A|2C|2E Peugeot|206|hatchback 1999-2012 S 9
VF3 4-5 2C Peugeot|206|hatchback 1999-2006 S 1
8AD|936 4-5 2L|2M|2N Peugeot|207|hatchback 2008-2015 S 9
8AD 4 3 Peugeot|307|hatchback 2004-2012 S 3
VF3 4-5 3C Peugeot|307|hatchback 2001-2008 S 1
8AD 4-5 4C Peugeot|308|hatchback 2012-2021 S 6
VF3 4-5 4C Peugeot|308|hatchback 2008-2014 S 1
8AD 4-5 4D Peugeot|408|sedan 2010-2022 S 6
8AE 4 5|G Peugeot|Partner|utilitario 1999-2026 S 7
8AD 4-5 GJ|5F Peugeot|Partner|utilitario 2003-2026 A 3
936 4-6 232 Peugeot|Boxer|utilitario 2001-2010 S 1
VF3 4-5 8D Peugeot|508|sedan 2011-2019 B 1
VF3 4-5 0U Peugeot|3008|suv 2010-2016 S 1
VF3 4-5 XS|XD Peugeot|Expert|utilitario 2007-2017 S 1
936 4-5 CM Peugeot|2008|suv 2015-2024 J 4
8AD 4-5 UW Peugeot|208|hatchback 2020-2026 J 1
# Citroën
8BC 4-5 LC|LD Citroën|C4|hatchback 2007-2014 S 12
935 4-5 SL|FL|FC Citroën|C3|hatchback 2003-2026 S 4
935 4-5 SU Citroën|C3 Aircross|suv 2010-2018 S 5
935 4-5 CH Citroën|Xsara Picasso|hatchback 2001-2013 S 2
8BC 4-5 MB|MF|GC|GJ Citroën|Berlingo|utilitario 1999-2026 S 5
VF7 4-5 SA DS|3|hatchback 2010-2020 S 2
# Fiat: los lugares 4 a 6 son el número de modelo
8AP|9BD 4-6 372|197 Fiat|Siena|sedan 2007-2017 S 6
8AP|9BD 4-6 172 Fiat|Siena|sedan 2000-2017 S 5
8AP 4-9 178678 Fiat|Siena|sedan 2000-2012 S 1
8AP|9BD 4-6 171|178 Fiat|Palio|hatchback 1997-2017 S 7
8AP|9BD 4-6 196 Fiat|Palio|hatchback 2011-2018 S 1
9BD 4-6 173 Fiat|Palio|rural 1998-2018 S 3
9BD 4-6 135 Fiat|Idea|hatchback 2005-2017 S 3
9BD 4-6 195|158 Fiat|Uno|hatchback 1993-2021 S 8
9BD 4-6 278|578 Fiat|Strada|pickupchica 1999-2020 S 8
9BD 4-6 255|265 Fiat|Fiorino|utilitario 1996-2026 J 9
9BD 4-6 192 Fiat|Stilo|hatchback 2002-2012 J 4
9BD 4-6 198 Fiat|Bravo|hatchback 2010-2017 J 2
9BD 4-6 110 Fiat|Linea|sedan 2008-2018 S 1
9BD 4-6 118 Fiat|Punto|hatchback 2007-2017 S 1
93W 4-6 244|245|231 Fiat|Ducato|utilitario 2000-2017 S 2
ZFA 4-6 230|244|250 Fiat|Ducato|utilitario 1996-2026 S 1
9BD 4-6 341 Fiat|Mobi|hatchback 2016-2026 J 5
9BD 4-6 358 Fiat|Argo|hatchback 2017-2026 J 5
8AP 4-5 35 Fiat|Cronos|sedan 2018-2026 J 7
9BD 4-6 363 Fiat|Pulse|suv 2021-2026 J 5
9BD 4-6 376 Fiat|Fastback|suv 2022-2026 J 5
9BD 4-6 281 Fiat|Strada|pickupchica 2020-2026 J 5
988 4-6 226 Fiat|Toro|pickup 2016-2026 J 13
3C3 5-6 FF Fiat|500|hatchback 2011-2019 N 0
ZFB 5-6 FX|FY|F3 Fiat|500X|suv 2016-2023 N 0
# Jeep y Dodge
988 4-6 611 Jeep|Renegade|suv 2015-2026 J 13
988 4-6 675 Jeep|Compass|suv 2016-2026 J 13
1C4 5-6 JE|JF Jeep|Grand Cherokee|suv 2011-2022 N 0
1C4 5-6 JW|JX Jeep|Wrangler|suv 2012-2026 N 0
1C4 5-6 JL|JM Jeep|Cherokee|suv 2014-2023 N 0
1C6 5-6 JT Jeep|Gladiator|pickup 2020-2026 N 0
3D4 5 G|H|5 Dodge|Journey|suv 2009-2011 N 2
3C4 5-6 DC|DD Dodge|Journey|suv 2012-2020 N 0
1C6|3C6 5-6 R7|RE|RF Ram|1500|pickup 2013-2026 N 0
3C6 5-6 R4|R5 Ram|2500|pickup 2013-2026 N 0
# Ford
3FA 5-7 P4A|P4B|P4C|P4D Ford|Fiesta|sedan 2010-2019 N 8
3FA 5-7 P4E|P4F|P4G|P4T Ford|Fiesta|hatchback 2010-2019 N 8
9BF 4-5 ZF|ZD Ford|Fiesta|hatchback 1999-2019 S 12
9BF 4-5 ZE|ZB Ford|EcoSport|suv 2003-2021 S 20
9BF 4-5 ZC Ford|Courier|pickupchica 1998-2013 J 2
9BF 4-5 ZK|ZH Ford|Ka|hatchback 2008-2021 S 5
9BF 4-6 BSZ|NEZ|BLZ Ford|Ka|hatchback 1997-2007 S 3
8AF 5-7 ZZF Ford|Focus|hatchback 1999-2019 S 12
8AF 5 R Ford|Ranger|pickup 1998-2023 S 18
8AF|9BF 4-6 ETN|E2U Ford|F-100|pickup 1998-2012 S 4
WF0 5-8 PXGB Ford|Mondeo|sedan 2007-2014 S 2
WF0 5-8 XXBD Ford|Transit|utilitario 2007-2014 S 2
3FM 4-6 CR9 Ford|Bronco Sport|suv 2021-2026 N 0
3FT 4-6 TW8 Ford|Maverick|pickup 2022-2026 N 0
1FT 5-6 W1|X1|F1 Ford|F-150|pickup 2009-2026 N 0
1FA|1ZV 5-6 P8 Ford|Mustang|coupe 2010-2026 N 0
# Chevrolet: el lugar 4 es la familia y los lugares 6 y 7 la forma (48 y 08 sin baúl, 69 y 19 con baúl, 75 familiar, 76 SUV, 80 pickup)
9BG 4,6-7 K,48 Chevrolet|Onix|hatchback 2013-2021 S 7
9BG 4,6-7 K,69 Chevrolet|Prisma|sedan 2013-2021 S 5
9BG 4,6-7 E,48 Chevrolet|Onix|hatchback 2020-2026 J 7
9BG 4,6-7 E,69 Chevrolet|Onix Plus|sedan 2020-2026 J 5
9BG 4,6-7 E,76 Chevrolet|Tracker|suv 2020-2026 J 6
9BG 4,6-7 J,75 Chevrolet|Spin|suv 2012-2026 S 6
9BG 4,6-7 J,69 Chevrolet|Cobalt|sedan 2012-2020 S 1
8AG 4,6-7 C,48 Chevrolet|Agile|hatchback 2009-2017 J 5
9BG 4,6-7 C,80 Chevrolet|Montana|pickupchica 2010-2021 J 6
9BG|8AG 4,6-7 X,75 Chevrolet|Meriva|hatchback 2002-2013 J 5
9BG 4,6-7 X,80 Chevrolet|Montana|pickupchica 2003-2010 J 5
8AG|9BG 4,6-7 X,68|X,19|X,69|X,08 Chevrolet|Corsa|hatchback 2002-2012 S 5
8AG|9BG 4,6-7 S,19 Chevrolet|Classic|sedan 2010-2016 S 6
8AG|9BG 4 S Chevrolet|Corsa|hatchback 1996-2010 S 14
9BG 4,6-7 R,48 Chevrolet|Celta|hatchback 2010-2016 S 5
9BG 4,6-7 R,08 Suzuki|Fun|hatchback 2002-2010 S 1
9BG 4,6-7 T,48|T,69|T,08 Chevrolet|Astra|hatchback 1999-2012 S 2
9BG 4,6-7 A,69 Chevrolet|Vectra|sedan 2006-2012 S 2
9BG 4,6-7 A,48 Chevrolet|Vectra|hatchback 2007-2012 S 2
9BG 4-6 148|138|124|144 Chevrolet|S10|pickup 1996-2026 S 11
9BG 4-6 116 Chevrolet|Blazer|suv 1996-2011 S 2
KL1 4 P Chevrolet|Cruze|sedan 2010-2016 N 2
8AG 4,6-7 B,68 Chevrolet|Cruze|hatchback 2016-2023 S 1
8AG 4,6-7 B,69 Chevrolet|Cruze|sedan 2016-2023 S 1
3GN|KL7 5-6 J8 Chevrolet|Tracker|suv 2013-2020 N 1
3G1|KL1 4 T Chevrolet|Aveo|sedan 2005-2017 N 1
3G1|KL1 4 J Chevrolet|Sonic|hatchback 2012-2017 N 0
KL1 4 M Chevrolet|Spark|hatchback 2006-2018 N 0
KL8 4 C Chevrolet|Spark|hatchback 2013-2022 N 0
3GN 5 L Chevrolet|Captiva|suv 2010-2018 N 0
3GN|2GN 5 X Chevrolet|Equinox|suv 2018-2024 N 0
# Honda: los lugares 4 y 5 son el código del modelo
93H|8C3|MRH 4-5 GM Honda|City|sedan 2009-2021 S 2
93H|3HG|JHM|8C3 4-5 GD|GE|GK Honda|Fit|hatchback 2003-2021 N 2
93H 4-5 ES Honda|Civic|sedan 2001-2006 J 2
93H|3HG|JHM|19X|2HG 4-5 FA|FB|FC|FE Honda|Civic|sedan 2006-2026 J 15
93H|8C3|3CZ|3HG 4-5 RU Honda|HR-V|suv 2015-2022 N 0
93H 4-5 RV Honda|HR-V|suv 2022-2026 J 10
93H 4-5 GN Honda|City|sedan 2021-2026 J 3
3CZ 4-5 RZ Honda|ZR-V|suv 2023-2026 N 0
3CZ|JHL|2HK|5J6|7FA|1HG|5FN|93H 4-5 RD|RE|RM|RW|RT|RS Honda|CR-V|suv 2001-2026 N 0
1HG|JHM 4 C Honda|Accord|sedan 2001-2020 N 1
# Nissan
3N1 5-6 N7|N8 Nissan|Versa|sedan 2011-2026 N 0
3N1 5-6 C1 Nissan|Tiida|hatchback 2007-2015 N 1
3N1 5-6 P5 Nissan|Kicks|suv 2017-2026 N 0
3N1 5-6 B6|B7|B8 Nissan|Sentra|sedan 2007-2026 N 0
3N1 5-6 E2 Nissan|Note|hatchback 2014-2020 N 0
3N1 5-6 K3 Nissan|March|hatchback 2011-2021 N 0
94D 7-9 K13 Nissan|March|hatchback 2011-2021 S 1
94D 7-9 N17 Nissan|Versa|sedan 2015-2021 J 2
94D 7-9 P15 Nissan|Kicks|suv 2017-2026 J 5
MNT|94D|3N6 7-9 D40 Nissan|Frontier|pickup 2005-2016 S 1
8AN|3N6 5-6 D3 Nissan|Frontier|pickup 2016-2026 N 0
JN1|JN8 7-9 T30|T31|T32 Nissan|X-Trail|suv 2001-2022 N 0
JN8 4-6 BT0 Nissan|X-Trail|suv 2002-2007 N 0
# Toyota
JTM|JTE|2T3 8 V Toyota|RAV4|suv 2004-2026 N 0
JTE|JTM 8 J Toyota|Land Cruiser Prado|suv 2004-2024 N 0
NMT|JTN 8 X Toyota|C-HR|suv 2018-2024 N 0
JTD 8 U Toyota|Prius|hatchback 2006-2022 N 0
# Volkswagen y Audi: los lugares 7 y 8 son el código del modelo
3VW 7-8 9M Volkswagen|Bora|sedan 2005-2015 S 19
9BW 4,7-8 C,5W|C,5X|A,5W Volkswagen|Gol|hatchback 1999-2014 J 25
9BW 4,7-8 E,5W|E,5X Volkswagen|Saveiro|pickupchica 1999-2010 J 8
9BW 7-9 377 Volkswagen|Gol|hatchback 1995-2005 S 8
9BW|WVW 7-8 1J Volkswagen|Golf|hatchback 1998-2015 N 1
WVW 7-8 1K|5K|AU Volkswagen|Golf|hatchback 2004-2021 N 0
3VW 7-8 1C|1Y Volkswagen|New Beetle|hatchback 1998-2011 N 3
3VW 7-8 AT Volkswagen|The Beetle|hatchback 2012-2019 N 0
9BW 4,7-8 A,9N|H,9N Volkswagen|Polo|hatchback 2002-2015 J 4
8AW 4,7-8 K,5Z Volkswagen|Fox|hatchback 2004-2021 S 1
9BW 7-8 12 Volkswagen|up!|hatchback 2014-2021 S 3
WVG|3VV 7-8 5N|AX Volkswagen|Tiguan|suv 2008-2026 N 1
WVG 7-8 7L|7P|BP Volkswagen|Touareg|suv 2003-2018 N 0
WVW 7-8 3B|3C Volkswagen|Passat|sedan 1997-2019 N 2
WVW 7-8 AN Volkswagen|Passat CC|sedan 2012-2017 N 0
WVW 7-8 13 Volkswagen|Scirocco|hatchback 2009-2018 S 1
WAU|WUA 7-8 8X Audi|A1|hatchback 2010-2018 S 1
WAU|WA1|WUA|TRU 7-8 8P|8V|FF|FM|GY|8Y Audi|A3|hatchback 2003-2026 N 1
WAU|WUA 7-8 8E|8K|FL|F4|8W Audi|A4|sedan 2001-2026 N 3
WAU|WUA 7-8 8T|8F|FH|FR|F5 Audi|A5|sedan 2007-2026 N 0
WAU|WUA 7-8 4F|4G|FB|FC|F2|4A Audi|A6|sedan 2004-2026 N 0
WAU|WA1 7-8 4L|4M Audi|Q7|suv 2006-2026 N 0
WAU|WA1|WUA 7-8 8U|FS|F3 Audi|Q3|suv 2011-2026 N 0
WAU|WA1 7-8 8R|FP|FY|80 Audi|Q5|suv 2008-2026 N 0
WAU 7-8 GA Audi|Q2|suv 2016-2026 N 0
TRU 7-8 8N|8J|FK|FV Audi|TT|hatchback 1998-2020 S 1
# Mercedes-Benz: los lugares 4 a 6 son el número de carrocería (los de afuera de Estados Unidos)
8AC 4-6 903|904|906|907|910 Mercedes-Benz|Sprinter|utilitario 1997-2026 S 7
WDC|W1N|WDD 4-7 2049 Mercedes-Benz|GLK|suv 2008-2015 N 0
WDC|W1N|WDD 4-7 2477 Mercedes-Benz|GLA|suv 2020-2026 N 0
WDD|WDB|W1K 4-6 203|204|205|206 Mercedes-Benz|Clase C|sedan 2000-2026 N 0
WDD|W1K 4-6 168|169|176|177 Mercedes-Benz|Clase A|hatchback 1997-2026 N 0
WDD|W1K 4-6 245|246 Mercedes-Benz|Clase B|hatchback 2005-2026 N 0
WDD|WDB|W1K 4-6 210|211|212|213 Mercedes-Benz|Clase E|sedan 1996-2023 N 0
WDC|WDD 4-6 156 Mercedes-Benz|GLA|suv 2014-2020 N 0
WDC|W1N 4-6 253|254 Mercedes-Benz|GLC|suv 2015-2026 N 0
# y los que usan letras, como los de Estados Unidos
WDD 4-5 FH|MH Mercedes-Benz|Clase B|hatchback 2006-2018 N 1
WDB 4 R Mercedes-Benz|Clase C|sedan 2001-2007 N 1
WDD|WDB 4-5 GF|WF Mercedes-Benz|Clase C|sedan 2007-2021 N 0
W1K 4-5 AF Mercedes-Benz|Clase C|sedan 2022-2026 N 0
WDD 4-5 HF|ZF Mercedes-Benz|Clase E|sedan 2010-2020 N 0
WDD|W1K 4-5 3F|3G Mercedes-Benz|Clase A|hatchback 2019-2023 N 0
WDD|WDC|W1K|W1N 4-5 TG Mercedes-Benz|GLA|suv 2014-2020 N 0
W1N 4-5 4N Mercedes-Benz|GLA|suv 2020-2026 N 0
WDC|W1N 4-5 GG Mercedes-Benz|GLK|suv 2008-2015 N 0
WDC|W1N 4-5 0G|0J Mercedes-Benz|GLC|suv 2016-2022 N 0
# BMW
WBA|WBX 4-5 VL|VM|VN|VP BMW|X1|suv 2009-2015 N 2
WBA 4-5 UA|UB|UC|UD|UF|UG BMW|Serie 1|hatchback 2004-2012 S 2
# Hyundai y Kia
9BH 4-5 GA|PB Hyundai|Creta|suv 2016-2026 J 9
KMH 4-6 DC5|DB5 Hyundai|i30|hatchback 2008-2012 S 1
KMH|KM8 4 J Hyundai|Tucson|suv 2005-2026 N 0
KMH|KM8 4 S Hyundai|Santa Fe|suv 2001-2026 N 0
KMH 4 T Hyundai|Veloster|hatchback 2012-2021 N 0
KMH 4 C Hyundai|Accent|sedan 2000-2018 N 0
KMH 4 D Hyundai|Elantra|sedan 2001-2020 N 0
KNA|KND 4-5 JA|JB|JE|JF Kia|Sportage|suv 2005-2010 N 0
KNA|KND 4-5 PA|PB|PC|PD|PE|PM Kia|Sportage|suv 2011-2022 N 0
KNA|KND 4-5 JC|JD Kia|Sorento|suv 2003-2009 N 0
KNA|KND 4-5 JN|JP|JS|JT|JU Kia|Soul|hatchback 2010-2019 N 0
KNA|3KP 4 F Kia|Cerato|sedan 2009-2026 N 1
KNA|KND 4-5 UP|MB Kia|Carnival|utilitario 2001-2014 N 0
KND 4 E Kia|Seltos|suv 2020-2026 N 0
# Subaru, Suzuki y Mitsubishi
JF1|JF2 4 S Subaru|Forester|suv 2003-2026 N 0
JF1 4 G Subaru|Impreza|hatchback 2001-2020 N 0
JF2 4 G Subaru|XV|suv 2012-2023 N 0
JS3 4 T Suzuki|Grand Vitara|suv 1999-2018 N 0
93X 5-6 NK Mitsubishi|L200|pickup 2000-2018 J 7
'''
filas = []
for l in T.strip().split('\n'):
    if l[0] == '#': continue
    p = l.split(' '); wm, pos, val = p[:3]; anios, src, n = p[-3:]; ma, mo, ca = ' '.join(p[3:-3]).split('|'); url = dict(S=S, B=B, A=A, N=N, W=W, R=R, C=C, J=J)[src]
    for v in val.split('|'):
        for w in wm.split('|'): filas.append('\t'.join([w, pos, v, ma, mo, ca, anios, 'probable', url]))
MARCA = '# --- De acá para abajo: herramientas/autos/chasis.py. Todo probable: la app pregunta «¿es este?»'
b = open(F, 'rb').read(); bom = b[:3] == b'\xef\xbb\xbf'; t = b.decode('utf-8-sig').replace('\r\n', '\n'); t = t.split(MARCA)[0].rstrip('\n') + '\n'
open(F, 'wb').write((b'\xef\xbb\xbf' if bom else b'') + (t + MARCA + '\n' + '\n'.join(filas) + '\n').encode()); print(len(filas), 'reglas de', len({tuple(f.split('\t')[3:5]) for f in filas}), 'modelos')

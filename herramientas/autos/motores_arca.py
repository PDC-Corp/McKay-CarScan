#!/usr/bin/env python3
"""MCKAY CARSCAN - Motores de los modelos que antes solo tenían imagen. Copyright (c) 2026 PDC. GPL-3.0
La versión y los años salen de la lista de ARCA (app/datos/arca.tsv): si ARCA no tiene esa versión en esos años, la fila no entra y este programa lo dice.
Los cilindros y el turbo son el dato general de cada motor. Un modelo con versiones que no se pueden asegurar queda afuera entero: con la lista incompleta
la app podría afirmar una cantidad de cilindros equivocada. Las de WEB no se apoyan en ARCA (no trae la cilindrada): llevan su propia fuente.
Uso: python3 herramientas/autos/motores_arca.py"""
import os,re,collections
A=os.path.join(os.path.dirname(os.path.abspath(__file__)),'..','..','app','datos')+os.sep
FUENTE='ARCA, Bienes Personales 2025 (versión y años); cilindros y turbo: dato general del motor'
# Ojo con las versiones que ARCA nombra sin cilindrada: si pudieron tener otra cantidad de cilindros, van también esos motores (así la app no afirma ninguna).
# marca|modelo|carrocería: motor ; combustible+cilindros+forma(l/v/b)+turbo(t) ; años ; lo que tiene que decir ARCA (si no es la cilindrada del nombre)
T='''
Audi|A1|hatchback: 1.2 TFSI;n4lt;2011-2015 / 1.4 TFSI;n4lt;2011-2018 / 1.0 TFSI;n3lt;2015-2019 / 1.0 TFSI (30 TFSI);n3lt;2019-2025;30 TFSI / 1.5 TFSI (35 TFSI);n4lt;2019-2024;35 TFSI
Audi|Q3|suv: 2.0 TDI;d4lt;2012-2015;2.0 TDI / 2.0 TFSI;n4lt;2012-2019;2.0 TFSI / 1.4 TFSI;n4lt;2015-2019 / 35 TFSI;n4lt;2020-2025 / 40 TFSI;n4lt;2020-2025
Audi|Q2|suv: 1.4 TFSI;n4lt;2017-2019 / 2.0 TFSI;n4lt;2018-2019 / 30 TFSI;n3lt;2019-2021 / 35 TFSI;n4lt;2019-2025 / 40 TFSI;n4lt;2022-2025
Chery|Tiggo|suv: 1.6 16V;n4l;2008-2016 / 2.0 16V;n4l;2008-2016
Chery|Tiggo 2|suv: 1.5 16V;n4l;2018-2024
Chery|Tiggo 3|suv: 1.6 16V;n4l;2015-2022
Chery|Tiggo 4|suv: 2.0 16V;n4l;2020-2023 / 1.5 16V;n4l;2021-2025 / 1.5 turbo;n4lt;2022-2025;1.5T
Chery|Tiggo 8|suv: 1.6 turbo;n4lt;2023-2024
Chevrolet|Astra|sedan: 2.0 8V y 16V;n4l;2001-2012 / 2.4 16V;n4l;2005-2009 / 2.0 DTI;d4lt;2001-2007;2.0 DTI
Chevrolet|Aveo|sedan: 1.6 16V;n4l;2008-2014 / 1.4 16V;n4l;2008-2014 / 1.2 16V;n4l;2009-2017
Chevrolet|Blazer|suv: 2.4 8V;n4l;2001-2010 / 2.8 turbodiésel;d4lt;2001-2010
Chevrolet|Celta|hatchback: 1.4 8V;n4l;2011-2016
Chevrolet|Cobalt|sedan: 1.8 8V;n4l;2012-2020 / 1.3 turbodiésel;d4lt;2013-2015
Chevrolet|Equinox|suv: 1.5 turbo;n4lt;2018-2024
Chevrolet|Sonic|hatchback: 1.6 16V;n4l;2012-2017
Chevrolet|Sonic|sedan: 1.6 16V;n4l;2012-2017
Chevrolet|Trailblazer|suv: 2.8 CTDI;d4lt;2012-2025
Chevrolet|Vectra|sedan: 2.2 16V;n4l;2001-2006 / 2.0 8V;n4l;2006-2012 / 2.4 16V;n4l;2006-2011
Chevrolet|Zafira|hatchback: 2.0 8V y 16V;n4l;2001-2011
Citroën|Basalt|suv: 1.6 VTi;n4l;2024-2025;VTI / 1.0 turbo (T200);n3lt;2024-2025;T200
Citroën|C-Elysée|sedan: 1.6 VTi;n4l;2016-2019;VTI / 1.6 HDi;d4lt;2017-2019;HDI
Citroën|C3 Picasso|hatchback: 1.6 16V;n4l;2011-2016 / 1.5 8V;n4l;2013-2015
Citroën|Jumper|utilitario: 2.8 HDi;d4lt;2005-2010 / 2.3 HDi;d4lt;2010-2017 / 2.2 HDi;d4lt;2017-2025;435|440
Citroën|Jumpy|utilitario: 2.0 HDi;d4lt;2005-2007 / 1.6 HDi 115;d4lt;2017-2024;HDI 115 / HDi 120;d4lt;2023-2025;120
Citroën|Xsara|hatchback: 1.4 8V;n4l;2001-2005 / 1.6 16V;n4l;2001-2005 / 2.0 16V;n4l;2001-2005 / 1.9 D;d4l;2001-2005 / 2.0 HDi;d4lt;2001-2005;2.0 HDI
Dodge|Journey|suv: 2.4 16V;n4l;2008-2019 / 2.7 V6;n6v;2008-2012 / 3.5 V6;n6v;2008-2014 / 3.6 V6;n6v;2012-2018
Fiat|500|hatchback: 1.4 16V;n4l;2008-2019 / 1.4 8V;n4l;2011-2017 / 1.2 8V;n4l;2011-2017 / 1.3 JTD;d4lt;2008-2011 / 1.4 turbo (Abarth 595);n4lt;2018-2021;595
Fiat|500X|suv: 1.4 turbo;n4lt;2017-2019
Fiat|Ducato|utilitario: 2.8 JTD;d4lt;2003-2010 / 2.3 Multijet;d4lt;2010-2025
Fiat|Fiorino|utilitario: 1.7 D;d4l;2001-2006 / 1.7 TD;d4lt;2001-2006;1.7 TD / 1.3 8V;n4l;2004-2014;1.3 MPI|1242 / 1.3 Multijet;d4lt;2004-2014;1.3 MULTIJET / 1.4 8V;n4l;2014-2024 / 1.3 8V Firefly;n4l;2025-2025
Fiat|Idea|hatchback: 1.4 8V;n4l;2005-2017 / 1.8 8V;n4l;2005-2011 / 1.6 16V;n4l;2010-2017
Fiat|Qubo|utilitario: 1.4 8V;n4l;2011-2016
Fiat|Tipo|hatchback: 1.6 16V;n4l;2018-2019
Ford|F-150|pickup: 5.0 V8;n8v;2020-2025 / 3.5 V6 híbrida;n6vt;2020-2025
Ford|Mustang|coupe: 5.0 V8;n8v;2016-2025
Ford|S-Max|hatchback: 2.0 TDCi;d4lt;2008-2011;2.0L TDCI / 1.8 TDCi;d4lt;2008-2011 / 2.3 16V;n4l;2008-2014 / 2.0 16V;n4l;2010-2015
Ford|Transit|utilitario: 2.4 TDCi;d4lt;2010-2014 / 2.2 TDCi;d4lt;2010-2022
Hyundai|Elantra|sedan: 1.8 16V;n4l;2013-2015 / 2.0 16V;n4l;2001-2007
Hyundai|H-1|utilitario: 2.5 CRDi;d4lt;2005-2021
Hyundai|Santa Fe|suv: 2.2 CRDi;d4lt;2006-2019 / 2.4 16V;n4l;2001-2021 / 2.7 V6;n6v;2001-2010 / 3.5 V6;n6v;2010-2013
Hyundai|Tucson|suv: 2.0 16V;n4l;2005-2025 / 2.0 CRDi;d4lt;2004-2022;CRDI / 2.7 V6;n6v;2006-2010;V6 / 1.6 T-GDi;n4lt;2017-2022;TURBO
Hyundai|i30|hatchback: 1.6 16V;n4l;2008-2013 / 1.4 16V;n4l;2008-2013 / 2.0 16V;n4l;2008-2013 / 1.8 16V;n4l;2013-2017
JAC|S2|suv: 1.5 16V;n4l;2018-2025
Jeep|Gladiator|pickup: 3.6 V6;n6v;2021-2025
Jeep|Grand Cherokee|suv: 4.7 V8;n8v;2001-2009 / 5.7 V8 Hemi;n8v;2006-2011;HEMI / 6.1 y 6.4 V8 (SRT8);n8v;2006-2022;SRT / 3.6 V6;n6v;2011-2025 / 3.0 CRD V6;d6vt;2005-2023;CRD
Jeep|Wrangler|suv: 3.8 V6;n6v;2007-2012 / 3.6 V6;n6v;2012-2019
Kia|Carnival|utilitario: 2.9 TDi y CRDi;d4lt;2001-2012 / V6 nafta;n6v;2001-2012;V6 / 2.2 CRDi;d4lt;2016-2021
Kia|Cerato|sedan: 1.6 16V;n4l;2005-2019 / 2.0 16V;n4l;2010-2025 / 1.6 CRDi;d4lt;2007-2009;1.6 CRDI / 2.0 CRDi;d4lt;2005-2009;2.0 CRDI / 1.6 T-GDi;n4lt;2024-2024;T-GDI
Kia|Picanto|hatchback: 1.2 16V;n4l;2006-2021 / 1.0 12V;n3l;2013-2018
Kia|Rio|sedan: 1.4 16V;n4l;2007-2020 / 1.6 16V;n4l;2018-2024
Kia|Seltos|suv: 1.6 16V;n4l;2020-2024 / 1.5 16V;n4l;2024-2025
Kia|Sorento|suv: 2.5 CRDi;d4lt;2002-2010 / 2.2 CRDi;d4lt;2010-2023 / 2.4 16V;n4l;2002-2021 / V6 nafta;n6v;2002-2014;V6
Kia|Soul|hatchback: 1.6 16V;n4l;2009-2021
Kia|Sportage|suv: 2.0 16V;n4l;2005-2022 / 2.0 CRDi;d4lt;2005-2021;CRDI / 1.6 T-GDi;n4lt;2023-2025
Mercedes-Benz|Sprinter|utilitario: CDI (turbodiésel);d4lt;2001-2025;CDI
Mercedes-Benz|Vito|utilitario: CDI (turbodiésel);d4lt;2015-2025;CDI / 2.0 turbo (119 y 121);n4lt;2015-2025;119|121
Mitsubishi|L200|pickup: 2.5 turbodiésel;d4lt;2001-2010 / 3.2 DI-D;d4lt;2008-2018 / 2.4 DI-D;d4lt;2019-2025
Mitsubishi|Lancer|sedan: 1.6 16V;n4l;2001-2009;1600 / 2.0 16V;n4l;2008-2017 / 2.0 turbo (Evolution);n4lt;2001-2011;EVOLUTION
Nissan|Tiida|hatchback: 1.8 16V;n4l;2007-2015
Nissan|Tiida|sedan: 1.8 16V;n4l;2007-2015
Nissan|X-Trail|suv: 2.5 16V;n4l;2002-2025 / 2.2 dCi;d4lt;2005-2009;2.2 DIESEL / 2.0 dCi;d4lt;2011-2014 / 1.5 turbo e-Power;n3lt;2023-2025;E-?POWER
Peugeot|301|sedan: 1.6 16V;n4l;2017-2019 / 1.6 HDi;d4lt;2017-2019;1.6 HDI
Peugeot|407|sedan: 2.0 16V;n4l;2005-2011 / 2.2 16V;n4l;2005-2010 / 3.0 V6;n6v;2005-2011 / 2.0 HDi;d4lt;2004-2011;2.0 ?HDI / 1.6 HDi;d4lt;2005-2007 / 2.2 HDi;d4lt;2007-2011;HDI 2.2
Peugeot|508|sedan: 1.6 THP;n4lt;2012-2018 / 2.0 HDi;d4lt;2012-2019 / 2.2 HDi;d4lt;2012-2015
Peugeot|Boxer|utilitario: 2.8 HDi;d4lt;2001-2010 / 2.3 HDi;d4lt;2009-2017 / 2.2 HDi;d4lt;2017-2025;2.2 HDI
Peugeot|Expert|utilitario: 1.9 D;d4l;2001-2006;CONFORT 1.9D / 1.9 TD;d4lt;2001-2006;1.9 D TURBO / 2.0 HDi;d4lt;2006-2016 / 1.6 HDi;d4lt;2008-2024
Ram|1500|pickup: 5.7 V8 Hemi;n8v;2013-2025 / 3.0 L6 biturbo;n6lt;2025-2025
Ram|2500|pickup: 6.7 L6 turbodiésel;d6lt;2014-2025
Ram|Rampage|pickup: 2.0 turbo;n4lt;2024-2025
Renault|Captur|suv: 2.0 16V;n4l;2016-2024 / 1.6 16V;n4l;2016-2024
Renault|Koleos|suv: 2.5 16V;n4l;2009-2025
Renault|Laguna|sedan: 2.0 16V;n4l;2002-2008 / 2.0 turbo;n4lt;2006-2009;2.0T / 3.0 V6;n6v;2001-2008 / 1.9 dCi;d4lt;2002-2008
Renault|Master|utilitario: 2.8 dTi;d4lt;2001-2013 / 2.5 dCi;d4lt;2001-2013;DCI 1[02]0 / 2.3 dCi;d4lt;2013-2025
Renault|Symbol|sedan: 1.6 16V;n4l;2008-2015 / 1.6 8V;n4l;2009-2011;1.6 8V / 1.5 dCi;d4lt;2009-2013
Renault|Trafic|utilitario: dCi 100 y 115;d4lt;2001-2013;DCI
Seat|Córdoba|sedan: 1.6;n4l;2001-2009 / 2.0;n4l;2003-2005 / 1.9 TDI;d4lt;2001-2009
Seat|Ibiza|hatchback: 1.4;n4l;2001-2011 / 1.6;n4l;2001-2011 / 2.0;n4l;2004-2005 / 1.9 TDI;d4lt;2001-2010 / 1.4 TDI;d3lt;2001-2011;1.4 TDI
Subaru|Forester|suv: 2.0 16V;n4b;2003-2024 / 2.5 16V;n4b;2008-2025 / 2.5 turbo (XT);n4bt;2006-2012;2.5 ?XT / 2.0 turbo (XT);n4bt;2013-2019;2.0 XT
Subaru|Impreza|hatchback: 2.0 16V;n4b;2006-2019 / 1.5 16V;n4b;2008-2012 / 2.5 turbo (WRX);n4bt;2006-2012
Subaru|XV|suv: 2.0 16V;n4b;2012-2024
Suzuki|Fun|hatchback: 1.0 8V;n4l;2002-2008 / 1.4 8V;n4l;2003-2012
Suzuki|Grand Vitara|suv: 1.6 16V;n4l;2001-2009 / 2.0 16V;n4l;2001-2018 / 2.4 16V;n4l;2010-2018 / 2.5 V6;n6v;2002-2008 / turbodiésel;d4lt;2001-2007;TDI?
Suzuki|Jimny|suv: 1.5 16V;n4l;2019-2025
Suzuki|Swift|hatchback: 1.5 16V;n4l;2005-2011 / 1.4 16V;n4l;2015-2017 / 1.2 16V;n4l;2018-2020 / 1.3 DDiS;d4lt;2005-2011;DDIS
Suzuki|Vitara|suv: 1.6 16V;n4l;2016-2019
Toyota|C-HR|suv: 1.8 híbrido;n4l;2020-2024
Toyota|Hiace|utilitario: 2.8 turbodiésel;d4lt;2019-2025
Toyota|Innova|utilitario: 2.7 16V;n4l;2017-2020
Toyota|Prius|hatchback: 1.5 híbrido;n4l;2008-2010 / 1.8 híbrido;n4l;2010-2021
Toyota|RAV4|suv: 2.0 16V;n4l;2001-2019 / 2.4 16V;n4l;2004-2013 / 3.5 V6;n6v;2006-2008;V6 / 2.0 D-4D;d4lt;2001-2014;D-4D / 2.2 D-CAT;d4lt;2006-2008;D-CAT / 2.5 híbrido;n4l;2019-2025
Volkswagen|CrossFox|hatchback: 1.6 8V;n4l;2005-2015 / 1.6 16V MSI;n4l;2010-2018;MSI
Volkswagen|New Beetle|hatchback: 2.0 8V;n4l;2001-2012 / 1.8 turbo;n4lt;2001-2012 / 1.9 TDI;d4lt;2001-2012;TDI / 2.5 20V;n5l;2007-2010
Volkswagen|Passat CC|sedan: 2.0 TSI;n4lt;2009-2014 / 1.8 TSI;n4lt;2009-2014 / 3.6 V6 FSI;n6v;2008-2014 / 2.0 TDI;d4lt;2010-2014;2.0 TDI
Volkswagen|Sharan|utilitario: 1.8 turbo;n4lt;2001-2010 / 2.8 VR6;n6v;2001-2010 / TDI;d4lt;2001-2011 / 1.4 TSI;n4lt;2011-2014 / 2.0 TSI;n4lt;2012-2014
Volkswagen|The Beetle|hatchback: 1.4 TSI;n4lt;2014-2019 / 2.0 TSI;n4lt;2014-2019 / 2.5 20V;n5l;2014-2015
Volkswagen|Touareg|suv: 3.2 V6;n6v;2004-2007 / 3.6 V6 FSI;n6v;2007-2017 / 4.2 V8;n8v;2004-2017 / 2.5 TDI;d5lt;2004-2010 / 3.0 V6 TDI;d6vt;2011-2021;3.0 TDI|TDI V6|V6 TDI / 5.0 V10 TDI;d10vt;2004-2007
'''
WEB='\n'.join('\t'.join(x.split('|')) for x in '''Honda|CR-V|2002-2022|2.4 16V i-VTEC|nafta|4|linea|no|suv|https://www.autocosmos.com.ar y https://vpic.nhtsa.dot.gov (cilindros)
Honda|CR-V|2018-2026|1.5 turbo|nafta|4|linea|si|suv|https://www.autocosmos.com.ar y https://vpic.nhtsa.dot.gov (cilindros)
Ford|Mustang|2015-2023|2.3 EcoBoost|nafta|4|linea|si|coupe|https://vpic.nhtsa.dot.gov
Jeep|Grand Cherokee|2005-2010|3.7 V6|nafta|6|V|no|suv|https://vpic.nhtsa.dot.gov
Jeep|Grand Cherokee|2001-2004|4.0 L6|nafta|6|linea|no|suv|https://vpic.nhtsa.dot.gov
Jeep|Wrangler|2018-2024|2.0 turbo|nafta|4|linea|si|suv|https://vpic.nhtsa.dot.gov
Kia|Sportage|2005-2010|2.7 V6|nafta|6|V|no|suv|https://vpic.nhtsa.dot.gov
Honda|City|2009-2026|1.5 16V i-VTEC|nafta|4|linea|no|sedan|https://es.wikipedia.org/wiki/Honda_City
Hyundai|Creta|2016-2022|1.6 16V|nafta|4|linea|no|suv|https://en.wikipedia.org/wiki/Hyundai_Creta
Hyundai|Creta|2022-2026|1.5 16V|nafta|4|linea|no|suv|https://en.wikipedia.org/wiki/Hyundai_Creta
Nissan|Note|2015-2020|1.6 16V|nafta|4|linea|no|hatchback|https://vpic.nhtsa.dot.gov
Nissan|Murano|2005-2020|3.5 V6|nafta|6|V|no|suv|https://vpic.nhtsa.dot.gov
Renault|Kardian|2024-2026|1.6 (Evolution 156)|nafta|4|linea|no|suv|https://en.wikipedia.org/wiki/Renault_Kardian
Renault|Kardian|2024-2026|1.0 turbo (200 EDC)|nafta|3|linea|si|suv|https://en.wikipedia.org/wiki/Renault_Kardian
Toyota|RAV4|2013-2019|2.5 16V|nafta|4|linea|no|suv|https://vpic.nhtsa.dot.gov
Volkswagen|Tera|2025-2026|1.6 MSI|nafta|4|linea|no|suv|https://en.wikipedia.org/wiki/Volkswagen_Tera
Volkswagen|Tera|2025-2026|1.0 TSI (170 TSI)|nafta|3|linea|si|suv|https://en.wikipedia.org/wiki/Volkswagen_Tera'''.split('\n'))
def leer_arca():
    m=collections.defaultdict(list); n=lambda s:re.sub(r'[^a-z0-9]','',s.lower().translate(str.maketrans('áéíóúëç','aeiouec')))
    for l in open(A+'arca.tsv',encoding='utf-8-sig'):
        p=l.rstrip('\r\n').split('\t')
        if len(p)>5 and p[4].isdigit(): m[p[0].lower()].append((n(p[1]),p[2].upper().replace(',','.'),int(p[4]),int(p[5])))
    return m,n
# cómo se llaman en ARCA los que no se llaman igual
OTRO={'Volkswagen|The Beetle':('beetle','thebeetle','the')}
def armar():
    m,n=leer_arca(); filas=[]; mal=[]
    for l in T.strip().split('\n'):
        cab,v=l.split(': ',1); ma,mo,ca=cab.split('|'); k=n(mo)
        suyas=[x for x in m[ma.lower()] if x[0] in OTRO.get(ma+'|'+mo,(k,))] or [x for x in m[ma.lower()] if x[0].startswith(k) or k.startswith(x[0])]
        for x in v.split(' / '):
            p=x.split(';'); nom,e,an=p[:3]; g=re.match(r'([nd])(\d+)([lvb])(t?)$',e); a,b=map(int,an.split('-'))
            busco=p[3] if len(p)>3 else re.escape(re.match(r'\d\.\d',nom).group()) if re.match(r'\d\.\d',nom) else re.escape(nom.upper())
            hay=[y for y in suyas if re.search(r'(?<![\d.])(?:'+busco+')',y[1]) and y[2]<=b+1 and y[3]>=a-1]
            if not hay: mal.append((cab,nom,an)); continue
            lo,hi=min(y[2] for y in hay),max(y[3] for y in hay)
            if a<lo-1 or b>hi+1: mal.append((cab,nom,an,'ARCA dice',lo,hi))
            filas.append('\t'.join([ma,mo,an,nom,{'n':'nafta','d':'diesel'}[g[1]],g[2],{'l':'linea','v':'V','b':'boxer'}[g[3]],'si' if g[4] else 'no',ca,FUENTE]))
    return filas,mal
if __name__=='__main__':
    filas,mal=armar(); [print('REVISAR',x) for x in mal]
    MARCA='# --- De acá para abajo: herramientas/autos/motores_arca.py'
    b=open(A+'motores.tsv','rb').read(); crlf=b'\r\n' in b; bom=b[:3]==b'\xef\xbb\xbf'; t=b.decode('utf-8-sig').replace('\r\n','\n').split(MARCA)[0].rstrip('\n')+'\n'
    t+=MARCA+'\n'+'\n'.join(filas+[x for x in WEB.strip().split('\n') if x])+'\n'; t=t.replace('\n','\r\n') if crlf else t
    open(A+'motores.tsv','wb').write((b'\xef\xbb\xbf' if bom else b'')+t.encode()); print(len(filas),'filas de',len({tuple(f.split('\t')[:2]) for f in filas}),'modelos')

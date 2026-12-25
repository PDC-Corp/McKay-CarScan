# Qué imagen de Carimagery le toca a cada modelo y año. Años aproximados, según lo que se vendió en Argentina.
# Bajadas y miradas una por una, pero que no se usan. Adelante, por qué.
MALAS={x.strip() for l in """con baúl, o sin él, al revés de lo pedido: Chevrolet Astra 2008
otro auto: Ford Bronco 2022, Suzuki Fun 2005, Ford Focus 2014, Ford Ka 2016, Ford F-100 2005, Chevrolet Corsa Classic 2007, Chevrolet Astra 5 puertas 2007, Nissan Versa 2011, Fiat Fiorino 2010, Ford Transit 2022, Renault Clio sedan 2006, Volkswagen Bora City 2009, Volkswagen Golf City 2009
la forma de otro país (acá se vendió otra): Volkswagen Amarok 2025, Volkswagen Bora 2011, Volkswagen Golf 2003, Volkswagen Golf 2011, Volkswagen Polo Classic 2006, Ford Ranger 2008, Ford Ranger 2011, Chevrolet Zafira 2008, Chevrolet Trailblazer 2022, Citroën Berlingo 2012, Citroën C4 2010, Citroën C4 Cactus 2019, Peugeot Partner 2012, Peugeot 207 2010, Peugeot 207 SW 2010, Peugeot 206 sedan 2008, Peugeot 206 SW 2006, Peugeot 308 2017, Peugeot 2008 2022, Renault Clio sedan 2008, Renault Sandero 2022, Renault Stepway 2022, Fiat Doblò 2010, Toyota Corolla 2024, Toyota Corolla 2021, Toyota Corolla 2014, Peugeot 308 argentino 2018, Ford Ka plus 2017, Hyundai Creta 2020, Volkswagen Polo Classic 2001, Ford Ranger USA 2005, Ford Ranger USA 2008
la forma de otros años: Ford Focus sedan 2006, Citroën C3 Aircross 2013, Renault Master 2008, Renault Mégane 2002, Renault Mégane sedan 2002, Renault Scénic 2002, DS 3 2016, DS 4 2016, Mercedes-Benz Vito 2010, Chevrolet Vectra 2003, Ford Mondeo 2007, Fiat Toro nueva 2026, Volkswagen Amarok 2024, Renault Fluence 2010, Peugeot 208 2012, Peugeot 208 2014
repetida, la página dio el mismo auto para dos años (cambian las llantas, el color o la chapa): Volkswagen up 2016, Citroën C5 Aircross 2021, Ford Fiesta 2015, Ford Territory 2022, Jeep Renegade 2022, Nissan March 2013, Nissan Frontier 2003, Peugeot 208 2013, Peugeot 5008 2019, Renault Fluence 2012, Toyota Yaris sedan 2020, Audi Q5 2009, BMW Serie 1 2012, Chevrolet Onix 2026, Chevrolet Onix Plus 2026, Citroën Berlingo 2001, Peugeot Partner 2001, Citroën C4 2009, Citroën C5 2002, Citroën Xsara Picasso 2001, Fiat Fastback 2026, Fiat Pulse 2026, Fiat Stilo 2008, Fiat Strada 2025, Ford Territory 2021, Ford Territory 2026, Jeep Commander 2026, Jeep Renegade 2024, Nissan March 2012, Renault Fluence 2013, Volkswagen Golf IV 2001, Audi Q3 2024, Chevrolet Meriva 2005, Chevrolet Celta 2005, Kia Sportage 2016
repetida y con logo de Dacia: Renault Duster 2014, Renault Kangoo 2018, Renault Duster 2020
con partes de dos años mezcladas: Volkswagen Suran 2015, Volkswagen Voyage 2012
con defectos: Citroën C3 2015, Renault Logan 2008""".split('\n') for x in l.split(': ',1)[1].split(',')}
_R='''Volkswagen|Gol|2005-2007:2003;2008-2016:2007;0:2007;2017-hoy:Gol Trend 2020
Volkswagen|Gol Trend|2008-2012:2010;2013-2016:2015;2017-hoy:2020;0:2015
Volkswagen|Amarok|2010-2016:2014;2017-2023:2019;0:2014;2024-hoy:2019
Chevrolet|Corsa/hatchback|*:2008
Chevrolet|Onix Plus|2023-hoy:2025;*:Onix 2021
Citroën|Berlingo|2026-hoy:2022;*:2006
Fiat|Palio|2005-2007:2003;2008-2011:2008;2012-hoy:2014;0:2008
Fiat|Siena|2005-2007:2003;2008-2012:2008;2013-hoy:Grand Siena 2014;0:2008
Ford|Ranger|2005-2011:argentina 2010;2012-2015:2014;2016-2022:2018;2023-hoy:2024;0:2018
Peugeot|206|*:2005
Peugeot|308|*:2012
Peugeot|Partner|2026-hoy:2022;*:2005
Renault|Sandero|2005-2014:2010;2015-2019:2015;2020-hoy:2018;0:2018
Toyota|Corolla|2005-2007:2006;2008-2013:2010;2014-2019:2016;2020-hoy:=Toyota Corolla Brasil 2024;0:2016
Toyota|Corolla Cross|2025-hoy:2026;*:2022
Toyota|Hilux|2005-2008:2003;2009-2011:2006;2012-2015:2010;2016-2018:2018;2019-2020:2019;2021-hoy:2022;0:2018
Volkswagen|Bora|*:2004
Volkswagen|Golf|2005-2013:2002;2014-2017:2014;2018-hoy:2017;0:2014
Chevrolet|Agile|2014-hoy:2014;*:2012
Volkswagen|Suran|2005-2009:2008;2010-2014:2012;2015-hoy:2018;0:2018
Volkswagen|Fox|2005-2009:2008;2010-2014:2013;2015-hoy:2018;0:2013
Volkswagen|Saveiro|2005-2009:2007;2010-2013:2010;2014-2016:2015;2017-2023:2022;2024-hoy:2024;0:2022
Volkswagen|Vento|2005-2010:2008;2011-2014:2014;2015-2018:2016;2019-2021:2020;2022-hoy:2023;0:2014
Volkswagen|Polo/hatchback|2005-2017:2005;2018-2022:2020;2023-hoy:2024;0:2020
Volkswagen|Polo/sedan|2015-hoy:sedan 2015
Volkswagen|Voyage|2005-2012:2009;2013-2016:2015;2017-hoy:2019;0:2015
Volkswagen|Taos|2021-2024:2022;2025-hoy:2025;0:2022
Volkswagen|Virtus|2018-2022:2019;2023-hoy:2024;0:2019
Volkswagen|Nivus|2020-2024:2022;2025-hoy:2025;0:2022
Volkswagen|T-Cross|2019-2024:2021;2025-hoy:2025;0:2021
Volkswagen|Tiguan|2008-2011:2010;2012-2017:2014;2018-2021:2019;2022-hoy:2023;0:2019
Volkswagen|Passat|2005-2010:sedan 2005;2011-2014:sedan 2012;*:2017
Volkswagen|Scirocco|2005-2013:2012;*:2013
Volkswagen|up!|2018-hoy:2019;*:2014
Chevrolet|Classic|2005-2009:viejo 2001;2010-hoy:2013;0:2013
Chevrolet|Cruze/sedan|2009-2015:2012;2016-2019:2018;2020-hoy:2021;0:2018
Chevrolet|Cruze/hatchback|2009-2015:5 puertas 2013;2016-2019:5 puertas 2018;2020-hoy:5 puertas 2022;0:5 puertas 2018
Chevrolet|Onix|2012-2015:2013;2016-2019:2017;2020-hoy:2025;0:2017
Chevrolet|Prisma|2005-2012:2010;2013-2016:2015;2017-hoy:2018;0:2015
Chevrolet|S10|2005-2011:2008;2012-2016:2015;2017-2020:2019;2021-2023:2022;2024-hoy:2025;0:2019
Chevrolet|Spin|2012-2018:2015;2019-2024:2019;2025-hoy:2025;0:2015
Chevrolet|Tracker|2013-2016:2015;2017-2019:2018;2020-2025:2021;2026-hoy:2025;0:2021
Chevrolet|Montana|2005-2010:2007;2011-2021:2012;2022-hoy:2023;0:2023
Chevrolet|Meriva|*:2010
Chevrolet|Captiva|2005-2010:2009;2011-hoy:2013;0:2009
Citroën|C3|2005-2011:2008;2012-2021:2013;2022-hoy:2023;0:2013
Citroën|C3 Aircross|2018-2023:2019;2024-hoy:2025;0:2019
Citroën|C4/hatchback|*:2007
Citroën|C4|*:sedan 2010
Citroën|C4 Cactus|2005-2017:2016;*:2024
Citroën|C4 Lounge|2013-2017:2015;2018-hoy:2019;0:2015
Citroën|C4 Picasso|2005-2013:2010;2014-2016:2014;2017-hoy:2016;0:2010
Citroën|C5|2001-2007:2006;2008-hoy:2010;0:2010
Citroën|C5 Aircross|2005-2021:2019;*:2023
Citroën|Xsara Picasso|*:2008
DS|3|*:2014
DS|4|*:2013
Fiat|Argo|2017-2020:2019;2021-2022:2023;2023-hoy:2024;0:2019
Fiat|Cronos|2018-2020:2018;2021-2022:2021;2023-2024:2024;2025-hoy:2025;0:2021
Fiat|Fastback|2024-hoy:2025;*:2023
Fiat|Pulse|2024-hoy:2025;*:2022
Fiat|Linea|*:2012
Fiat|Mobi|2005-2020:2017;*:2018
Fiat|Punto|2005-2012:2010;2013-hoy:2015;0:2010
Fiat|Stilo|*:2007
Fiat|Strada|2005-2008:2006;2009-2012:2009;2013-2016:2010;2017-2020:2018;2021-hoy:2022;0:2022
Fiat|Toro|2016-2021:2018;2022-2023:2023;2024-hoy:2026;0:2018
Fiat|Uno|2005-2010:2008;2011-2014:2014;2015-2016:2015;2017-hoy:2019;0:2014
Ford|Bronco Sport|2021-2024:2021;2025-hoy:2025;0:2021
Ford|EcoSport|2005-2006:2005;2007-2012:2008;2013-2017:2015;2018-hoy:2020;0:2015
Ford|Fiesta/hatchback|2005-2006:2004;2007-2010:2008;2011-2013:2011;2014-hoy:2012;0:2012
Ford|Fiesta/sedan|2005-2010:sedan 2008;2011-2013:sedan 2011;*:sedan 2015
Ford|Focus/hatchback|2005-2008:2003;2009-2012:2010;2013-2014:2013;2015-hoy:2017;0:2010
Ford|Focus/sedan|2005-2013:sedan 2010;2014-2014:sedan 2014;*:sedan 2016
Ford|Ka|2005-2007:2005;2008-2014:2010;2015-2018:hatch 2017;2019-hoy:hatch 2020;0:hatch 2017
Ford|Ka sedán|2015-2018:=Ford Ka 5 puertas 2016;*:=Ford Ka sedan 2019
Ford|Kuga|2009-2012:2010;2013-2016:2014;2017-2019:2018;2020-hoy:2021;0:2018
Ford|Maverick|2022-2024:2023;2025-hoy:2025;0:2023
Ford|Mondeo|2000-2006:2005;2007-2014:2010;2015-hoy:2016;0:2010
Ford|Territory|2020-2022:2020;*:2024
Honda|Civic|2005-2011:2008;2012-2016:2014;2017-2021:2018;2022-hoy:2023;0:2018
Honda|Fit|2005-2008:2006;2009-2014:2011;2015-hoy:2016;0:2011
Honda|HR-V|2015-2018:2015;2019-2022:2019;2023-2025:2023;2026-hoy:2026;0:2019
Jeep|Renegade|2005-2018:2015;2019-2021:2018;2022-hoy:2023;0:2018
Jeep|Compass|2017-2021:2018;2022-hoy:2022;0:2018
Jeep|Commander|*:2022
Mini|Cooper S|2001-2006:Cooper 2003;2007-2013:Cooper 2010;2014-hoy:Cooper 2016;0:Cooper 2010
Nissan|Frontier|2005-2015:2010;2016-2021:2018;2022-hoy:2022;0:2018
Nissan|Kicks|2016-2020:2019;2021-2025:2022;2026-hoy:2025;0:2019
Nissan|March|2005-2013:2011;*:2015
Nissan|Sentra|2005-2013:2010;2014-2016:2015;2017-2019:2017;2020-2023:2021;2024-hoy:2025;0:2015
Nissan|Versa|2011-2019:2014;2020-2022:2021;2023-hoy:2024;0:2014
Peugeot|2008|2013-2019:2015;2020-2023:2016;2024-hoy:2025;0:2016
Peugeot|207/sedan|*:=Peugeot 207 Passion 2012
Peugeot|207|*:sedan 2010
Peugeot|208|2013-2019:2015;2020-2023:2022;2024-hoy:2025;0:2022
Peugeot|3008|2005-2016:2012;2017-2020:2018;2021-2024:2022;2025-hoy:2025;0:2018
Peugeot|307/hatchback|2005-2005:2003;*:2006
Peugeot|307/sedan|*:sedan 2008
Peugeot|408|2010-2015:2012;2016-hoy:2018;0:2012
Peugeot|5008|2005-2016:2012;2017-2020:2017;2021-hoy:2022;0:2022
Renault|Alaskan|*:2022
Renault|Clio|2005-2012:2004;2013-hoy:Clio Mio 2014;0:2004
Renault|Duster|2010-2014:2012;2015-2020:2018;2021-2023:2021;2024-hoy:2024;0:2018
Renault|Fluence|*:2016
Renault|Kangoo|2005-2017:2006;2018-hoy:2019;0:2006
Renault|Kwid|2017-2022:2018;2023-hoy:2023;0:2018
Renault|Logan|2005-2013:2010;2014-2019:2015;2020-hoy:2021;0:2021
Renault|Mégane/hatchback|2005-2009:Megane 2006;2010-2013:Megane 2010;2014-hoy:Megane 2012;0:Megane 2006
Renault|Mégane/sedan|*:sedan 2008
Renault|Oroch|2016-2022:2018;2023-hoy:2023;0:2018
Renault|Stepway|2005-2014:2012;2015-2019:2015;2020-hoy:2018;0:2018
Seat|Altea|*:2009
Seat|León|*:2010
Toyota|Etios/hatchback|*:5 puertas 2015
Toyota|Etios/sedan|*:2015
Toyota|SW4|2005-2011:2008;2012-2015:2012;2016-2020:2018;2021-hoy:2023;0:2018
Toyota|Yaris/hatchback|2018-2021:2020;2022-hoy:2024;0:2020
Toyota|Yaris/sedan|2005-2021:sedan 2018;*:sedan 2023
Toyota|Yaris Cross|*:2025
Audi|A3|2004-2008:2006;2009-2012:2010;2013-2016:2013;2017-2020:2016;2021-2024:2022;2025-hoy:2025;0:2010
Audi|A4|2005-2007:2007;2008-2011:2008;2012-2015:2011;2016-2019:2018;2020-hoy:2021;0:2011
Audi|A5|2005-2011:2008;2012-2016:2012;2017-2019:2017;2020-hoy:2019;0:2012
Audi|Q5|2005-2016:2012;2017-2020:2019;2021-hoy:2022;0:2012
Audi|TT|2000-2006:2004;2007-2014:2010;2015-hoy:2016;0:2010
BMW|Serie 1|2005-2011:2008;2012-hoy:2014;0:2014
BMW|Serie 3|2005-2011:2008;2012-2015:2012;2016-2018:2014;2019-2022:2020;2023-hoy:2023;0:2014
BMW|X1|2005-2015:2012;2016-2019:2018;2020-2022:2020;2023-hoy:2024;0:2012
BMW|X3|2004-2010:2008;2011-2017:2013;2018-2021:2019;2022-hoy:2023;0:2013'''
import re,unicodedata
def _id(n): return 'ci-'+re.sub('[^a-z0-9]+','-',unicodedata.normalize('NFD',n).encode('ascii','ignore').decode().lower()).strip('-')
_o=[]
for l in _R.split('\n'):
    ma,mo,r=l.split('|'); mo,_,ca=mo.partition('/')
    for q in r.split(';'):
        a,v=q.split(':'); _o.append('|'.join([ma,mo,a,ca or '*',v[1:] if v[0]=='@' else _id(v[1:] if v[0]=='=' else ma+' '+(v if v[0].isupper() else mo+' '+v))]))
REGLAS='\n'.join(_o)

# Qué auto es de verdad cada imagen: nombre -> marca|modelo de la lista|carrocería|años de esa forma|aclaración. Años aproximados.
ES={}; NOMBRE={}   # NOMBRE: cómo se llamaba el archivo bajado
for l in """Volkswagen Gol 2007|Volkswagen|Gol|hatchback|2005-2016|
Volkswagen Gol 2003|Volkswagen|Gol|hatchback|2005-2016|
Volkswagen Gol Trend 2010|Volkswagen|Gol Trend|hatchback|2008-2012|
Volkswagen Gol Trend 2015|Volkswagen|Gol Trend|hatchback|2013-2016|
Volkswagen Gol Trend 2020|Volkswagen|Gol Trend|hatchback|2017-2026|
Volkswagen Amarok 2014|Volkswagen|Amarok|pickup|2010-2016|
Volkswagen Amarok 2019|Volkswagen|Amarok|pickup|2017-2023|
Volkswagen Suran 2008|Volkswagen|Suran||2006-2009|
Volkswagen Suran 2012|Volkswagen|Suran||2010-2014|
Volkswagen Fox 2008|Volkswagen|Fox|hatchback|2005-2009|
Volkswagen Saveiro 2015|Volkswagen|Saveiro|pickupchica|2013-2016|cabina simple
Volkswagen Vento 2008|Volkswagen|Vento|sedan|2005-2010|
Volkswagen Vento 2014|Volkswagen|Vento|sedan|2011-2014|
Volkswagen Polo 2020|Volkswagen|Polo|hatchback|2018-2022|
Volkswagen Polo 2005|Volkswagen|Polo|hatchback|2005-2009|
Volkswagen Voyage 2015|Volkswagen|Voyage|sedan|2013-2016|
Volkswagen Taos 2022|Volkswagen|Taos|suv|2021-2024|
Volkswagen Bora 2004|Volkswagen|Bora|sedan|2000-2007|
Citroën Berlingo 2022|Citroën|Berlingo|utilitario|2026-2026|
Peugeot Partner 2022|Peugeot|Partner|utilitario|2026-2026|
Ford Ranger argentina 2010|Ford|Ranger|pickup|1-1|
Toyota Corolla Brasil 2024|Toyota|Corolla|sedan|2020-2023|
Toyota Corolla Cross 2026|Toyota|Corolla Cross|suv|2025-2026|
Toyota Hilux 2019|Toyota|Hilux|pickup|2019-2020|
Toyota Yaris sedan 2018|Toyota|Yaris|sedan|2018-2021|
Volkswagen Golf 2002|Volkswagen|Golf|hatchback|1999-2007|
Volkswagen Golf 2014|Volkswagen|Golf|hatchback|2014-2017|
Volkswagen Passat sedan 2005|Volkswagen|Passat|sedan|2005-2010|
Volkswagen Passat sedan 2012|Volkswagen|Passat|sedan|2011-2014|
Volkswagen Saveiro 2024|Volkswagen|Saveiro|pickupchica|2024-2026|cabina simple
Volkswagen Scirocco 2012|Volkswagen|Scirocco|hatchback|2009-2013|
Volkswagen Voyage 2009|Volkswagen|Voyage|sedan|2009-2012|
Volkswagen up 2014|Volkswagen|up!|hatchback|2014-2017|
Volkswagen up 2015|Volkswagen|up!|hatchback|2014-2017|3 puertas
Chevrolet Agile 2014|Chevrolet|Agile|hatchback|2014-2017|
Citroën C4 2007|Citroën|C4|hatchback|2007-2013|
Citroën C4 Cactus 2016|Citroën|C4 Cactus|suv|2014-2017|
Citroën C4 Picasso 2014|Citroën|C4 Picasso|hatchback|2014-2016|
Citroën C5 Aircross 2019|Citroën|C5 Aircross|suv|2019-2021|
Fiat Argo 2024|Fiat|Argo|hatchback|2023-2026|
Fiat Cronos 2018|Fiat|Cronos|sedan|2018-2020|
Fiat Cronos 2025|Fiat|Cronos|sedan|2025-2026|
Fiat Mobi 2017|Fiat|Mobi|hatchback|2016-2020|
Fiat Strada 2009|Fiat|Strada|pickupchica|2009-2012|
Fiat Uno 2015|Fiat|Uno|hatchback|2015-2016|
Ford Fiesta 2011|Ford|Fiesta|hatchback|2011-2013|
Ford Fiesta sedan 2011|Ford|Fiesta|sedan|2011-2013|
Ford Focus sedan 2014|Ford|Focus|sedan|2014-2014|
Ford Ka hatch 2017|Ford|Ka|hatchback|2015-2018|
Ford Ka hatch 2020|Ford|Ka|hatchback|2019-2021|
Ford Territory 2020|Ford|Territory|suv|2020-2022|
Honda HR-V 2015|Honda|HR-V|suv|2015-2018|
Honda HR-V 2026|Honda|HR-V|suv|2026-2026|
Jeep Renegade 2015|Jeep|Renegade|suv|2015-2018|
Jeep Renegade 2023|Jeep|Renegade|suv|2022-2026|
Mini Cooper 2003|Mini|Cooper S|hatchback|2002-2006|3 puertas
Nissan March 2011|Nissan|March|hatchback|2011-2013|
Nissan Sentra 2017|Nissan|Sentra|sedan|2017-2019|
Peugeot 2008 2015|Peugeot|2008|suv|2015-2019|
Peugeot 207 Passion 2012|Peugeot|207|sedan|2008-2015|con baúl
Peugeot 408 2025|Peugeot|408|hatchback|1-1|otra generación
Peugeot 5008 2017|Peugeot|5008|suv|2017-2020|
Renault Duster 2021|Renault|Duster|suv|2021-2023|
Renault Duster 2024|Renault|Duster|suv|2024-2026|
Renault Mégane 2010|Renault|Mégane|hatchback|2010-2013|
Renault Sandero 2015|Renault|Sandero|hatchback|2015-2019|
Renault Stepway 2015|Renault|Stepway|hatchback|2015-2019|
Audi A3 2013|Audi|A3|hatchback|2013-2016|
Audi A3 2025|Audi|A3|hatchback|2025-2026|
Audi A4 2008|Audi|A4|sedan|2008-2011|
Audi A5 2008|Audi|A5||2008-2011|coupé
Audi A5 2017|Audi|A5||2017-2019|Sportback
BMW Serie 3 2012|BMW|Serie 3|sedan|2012-2015|
BMW Serie 3 2023|BMW|Serie 3|sedan|2023-2025|
BMW X1 2020|BMW|X1|suv|2020-2022|
Volkswagen Golf 2017|Volkswagen|Golf|hatchback|2018-2021|
Chevrolet Classic 2013|Chevrolet|Classic|sedan|2010-2016|
Chevrolet Corsa 2008|Chevrolet|Corsa|hatchback|2002-2012|
Chevrolet Cruze 2012|Chevrolet|Cruze|sedan|2009-2015|
Chevrolet Cruze 2018|Chevrolet|Cruze|sedan|2016-2019|
Chevrolet Onix 2017|Chevrolet|Onix|hatchback|2016-2019|
Chevrolet Onix 2021|Chevrolet|Onix Plus|sedan|2019-2025|
Chevrolet Onix Plus 2025|Chevrolet|Onix Plus|sedan|2019-2025|
Chevrolet Prisma 2015|Chevrolet|Prisma|sedan|2013-2016|
Chevrolet S10 2008|Chevrolet|S10|pickup|2001-2011|
Chevrolet S10 2015|Chevrolet|S10|pickup|2012-2016|
Chevrolet Spin 2015|Chevrolet|Spin||2012-2018|
Chevrolet Tracker 2015|Chevrolet|Tracker|suv|2013-2016|
Chevrolet Tracker 2021|Chevrolet|Tracker|suv|2020-2025|
Chevrolet Tracker 2025|Chevrolet|Tracker|suv|2026-2026|
Chevrolet Agile 2012|Chevrolet|Agile|hatchback|2009-2013|
Citroën Berlingo 2006|Citroën|Berlingo|utilitario|2010-2025|
Citroën C3 2008|Citroën|C3|hatchback|2003-2011|
Fiat Cronos 2021|Fiat|Cronos|sedan|2021-2022|
Fiat Palio 2008|Fiat|Palio|hatchback|2004-2011|
Fiat Palio 2003|Fiat|Palio|hatchback|2004-2011|
Fiat Palio 2014|Fiat|Palio|hatchback|2012-2017|
Fiat Siena 2008|Fiat|Siena|sedan|2004-2012|
Fiat Siena 2003|Fiat|Siena|sedan|2004-2012|
Fiat Grand Siena 2014|Fiat|Siena|sedan|2012-2021|
Fiat Strada 2018|Fiat|Strada|pickupchica|2013-2020|
Fiat Strada 2010|Fiat|Strada|pickupchica|2013-2020|
Fiat Strada 2022|Fiat|Strada|pickupchica|2020-2024|
Fiat Toro 2018|Fiat|Toro|pickup|2016-2021|
Fiat Uno 2008|Fiat|Uno|hatchback|2004-2013|
Fiat Uno 2014|Fiat|Uno|hatchback|2010-2014|
Ford EcoSport 2008|Ford|EcoSport|suv|2007-2012|
Ford EcoSport 2015|Ford|EcoSport|suv|2012-2017|
Ford EcoSport 2020|Ford|EcoSport|suv|2017-2022|
Ford Fiesta 2004|Ford|Fiesta|hatchback|2002-2006|
Ford Fiesta 2012|Ford|Fiesta|hatchback|2014-2019|
Ford Focus 2003|Ford|Focus|hatchback|2000-2008|
Ford Focus 2010|Ford|Focus|hatchback|2009-2012|
Ford Focus 2017|Ford|Focus|hatchback|2015-2019|
Ford Ka 2005|Ford|Ka|hatchback|1997-2007|
Ford Ranger 2014|Ford|Ranger|pickup|2012-2015|
Ford Ranger 2018|Ford|Ranger|pickup|2016-2022|
Ford Ranger 2024|Ford|Ranger|pickup|2023-2026|
Honda Fit 2011|Honda|Fit|hatchback|2009-2014|
Honda HR-V 2019|Honda|HR-V|suv|2019-2022|
Jeep Renegade 2018|Jeep|Renegade|suv|2019-2021|
Jeep Compass 2018|Jeep|Compass|suv|2017-2021|
Nissan Frontier 2018|Nissan|Frontier|pickup|2016-2021|
Nissan Kicks 2019|Nissan|Kicks|suv|2016-2020|
Peugeot 2008 2016|Peugeot|2008|suv|2020-2023|
Peugeot 206 2005|Peugeot|206|hatchback|1999-2012|
Peugeot 208 2015|Peugeot|208|hatchback|2016-2019|
Peugeot 208 2022|Peugeot|208|hatchback|2020-2023|
Peugeot 308 2012|Peugeot|308|hatchback|2012-2015|
Peugeot Partner 2005|Peugeot|Partner|utilitario|2010-2025|
Peugeot 307 2006|Peugeot|307|hatchback|2006-2012|
Peugeot 408 2012|Peugeot|408|sedan|2010-2015|
Renault Clio 2004|Renault|Clio|hatchback|2001-2012|
Renault Kangoo 2006|Renault|Kangoo|utilitario|2003-2017|
Renault Kwid 2018|Renault|Kwid|hatchback|2017-2022|
Renault Logan 2015|Renault|Logan|sedan|2014-2019|
Renault Sandero 2010|Renault|Sandero|hatchback|2008-2014|
Renault Sandero 2018|Renault|Sandero|hatchback|2020-2026|
Renault Megane 2006|Renault|Mégane|hatchback|2005-2011|
Toyota Corolla 2006|Toyota|Corolla|sedan|2003-2007|
Toyota Corolla 2010|Toyota|Corolla|sedan|2008-2013|
Toyota Corolla 2016|Toyota|Corolla|sedan|2017-2019|
Toyota Corolla Cross 2022|Toyota|Corolla Cross|suv|2021-2024|
Toyota Corolla Cross 2025|Toyota|Corolla Cross|suv|2021-2024|híbrida
Toyota Etios 2015|Toyota|Etios|sedan|2013-2023|
Toyota Hilux 2006|Toyota|Hilux|pickup|2005-2011|
Toyota Hilux 2003|Toyota|Hilux|pickup|2005-2011|
Toyota Hilux 2010|Toyota|Hilux|pickup|2012-2015|
Toyota Hilux 2018|Toyota|Hilux|pickup|2016-2018|
Toyota Hilux 2022|Toyota|Hilux|pickup|2021-2026|
Toyota SW4 2018|Toyota|SW4|suv|2016-2020|
BMW Serie 1 2008|BMW|Serie 1|hatchback|2004-2011|
BMW Serie 3 2014|BMW|Serie 3|sedan|2016-2018|
BMW X1 2012|BMW|X1|suv|2009-2015|
Volkswagen Suran 2018|Volkswagen|Suran||2015-2019|
Volkswagen Fox 2013|Volkswagen|Fox|hatchback|2010-2014|
Volkswagen Fox 2018|Volkswagen|Fox|hatchback|2015-2021|
Volkswagen Fox 3 puertas 2006|Volkswagen|Fox|hatchback|2005-2009|3 puertas
Volkswagen Saveiro 2007|Volkswagen|Saveiro|pickupchica|2005-2009|cabina simple
Volkswagen Saveiro 2010|Volkswagen|Saveiro|pickupchica|2010-2013|cabina simple
Volkswagen Saveiro 2022|Volkswagen|Saveiro|pickupchica|2017-2023|cabina extendida
Volkswagen Saveiro doble cabina 2020|Volkswagen|Saveiro|pickupchica|2017-2023|cabina doble
Volkswagen Vento 2016|Volkswagen|Vento|sedan|2015-2018|
Volkswagen Vento 2020|Volkswagen|Vento|sedan|2019-2021|
Volkswagen Vento 2023|Volkswagen|Vento|sedan|2022-2026|
Volkswagen Polo 2024|Volkswagen|Polo|hatchback|2023-2026|
Volkswagen Polo sedan 2015|Volkswagen|Polo|sedan|2015-2020|
Volkswagen Voyage 2019|Volkswagen|Voyage|sedan|2017-2023|
Volkswagen Taos 2025|Volkswagen|Taos|suv|2025-2026|
Volkswagen Virtus 2019|Volkswagen|Virtus|sedan|2018-2022|
Volkswagen Virtus 2024|Volkswagen|Virtus|sedan|2023-2026|
Volkswagen Nivus 2022|Volkswagen|Nivus|suv|2020-2024|
Volkswagen Nivus 2025|Volkswagen|Nivus|suv|2025-2026|
Volkswagen T-Cross 2021|Volkswagen|T-Cross|suv|2019-2024|
Volkswagen T-Cross 2025|Volkswagen|T-Cross|suv|2025-2026|
Volkswagen Tiguan 2010|Volkswagen|Tiguan|suv|2008-2011|
Volkswagen Tiguan 2014|Volkswagen|Tiguan|suv|2012-2017|
Volkswagen Tiguan 2019|Volkswagen|Tiguan|suv|2018-2021|
Volkswagen Tiguan 2023|Volkswagen|Tiguan|suv|2022-2025|
Volkswagen Passat 2017|Volkswagen|Passat|sedan|2015-2019|
Volkswagen Passat 2008|Volkswagen|Passat|rural|2006-2010|rural
Volkswagen Passat 2013|Volkswagen|Passat|rural|2011-2014|rural
Volkswagen Golf Variant 2016|Volkswagen|Golf|rural|2018-2019|rural
Volkswagen Scirocco 2013|Volkswagen|Scirocco|hatchback|2014-2018|
Volkswagen up 2019|Volkswagen|up!|hatchback|2018-2022|
Volkswagen up! 3 puertas 2015|Volkswagen|up!|hatchback|2018-2022|3 puertas
Chevrolet Classic viejo 2001|Chevrolet|Classic|sedan|1999-2009|
Chevrolet Corsa 3 puertas 2006|Chevrolet|Corsa|hatchback|2002-2012|3 puertas
Chevrolet Corsa sedan 2008|Chevrolet|Corsa|sedan|2002-2012|con baúl
Chevrolet Cruze 2021|Chevrolet|Cruze|sedan|2020-2023|
Chevrolet Cruze 5 puertas 2013|Chevrolet|Cruze|hatchback|2012-2015|
Chevrolet Cruze 5 puertas 2018|Chevrolet|Cruze|hatchback|2016-2019|
Chevrolet Cruze 5 puertas 2022|Chevrolet|Cruze|hatchback|2020-2023|
Chevrolet Onix 2013|Chevrolet|Onix|hatchback|2012-2015|
Chevrolet Onix 2025|Chevrolet|Onix|hatchback|2020-2025|
Chevrolet Prisma 2010|Chevrolet|Prisma|sedan|2007-2012|
Chevrolet Prisma 2018|Chevrolet|Prisma|sedan|2017-2019|
Chevrolet S10 2019|Chevrolet|S10|pickup|2017-2020|
Chevrolet S10 2022|Chevrolet|S10|pickup|2021-2023|
Chevrolet S10 2025|Chevrolet|S10|pickup|2024-2026|
Chevrolet S10 cabina simple 2017|Chevrolet|S10|pickup|2017-2020|cabina simple
Chevrolet Spin 2019|Chevrolet|Spin||2019-2024|
Chevrolet Spin 2025|Chevrolet|Spin||2025-2026|
Chevrolet Tracker 2018|Chevrolet|Tracker|suv|2017-2019|
Chevrolet Montana 2007|Chevrolet|Montana|pickupchica|2004-2010|
Chevrolet Montana 2012|Chevrolet|Montana|pickupchica|2011-2021|
Chevrolet Montana 2023|Chevrolet|Montana|pickupchica|2023-2026|
Chevrolet Meriva 2010|Chevrolet|Meriva|hatchback|2003-2013|
Chevrolet Captiva 2009|Chevrolet|Captiva|suv|2007-2010|
Chevrolet Captiva 2013|Chevrolet|Captiva|suv|2011-2018|
Citroën C3 2013|Citroën|C3|hatchback|2012-2021|
Citroën C3 2023|Citroën|C3|hatchback|2022-2026|
Citroën C3 Aircross 2019|Citroën|C3 Aircross|suv|2018-2023|
Citroën C3 Aircross 2025|Citroën|C3 Aircross|suv|2024-2026|
Citroën C4 sedan 2010|Citroën|C4|sedan|2007-2013|con baúl
Citroën C4 Cactus 2024|Citroën|C4 Cactus|suv|2018-2024|
Citroën C4 Lounge 2015|Citroën|C4 Lounge|sedan|2013-2017|
Citroën C4 Lounge 2019|Citroën|C4 Lounge|sedan|2018-2023|
Citroën C4 Picasso 2010|Citroën|C4 Picasso|hatchback|2006-2013|
Citroën C4 Picasso 2016|Citroën|C4 Picasso|hatchback|2017-2020|
Citroën C5 2006|Citroën|C5|sedan|2005-2007|
Citroën C5 2010|Citroën|C5|sedan|2008-2016|
Citroën C5 Aircross 2023|Citroën|C5 Aircross|suv|2022-2025|
Citroën Xsara Picasso 2008|Citroën|Xsara Picasso|hatchback|2004-2013|
DS 3 2014|DS|3|hatchback|2010-2015|
DS 4 2013|DS|4|hatchback|2011-2015|
Fiat Argo 2019|Fiat|Argo|hatchback|2017-2020|
Fiat Argo 2023|Fiat|Argo|hatchback|2021-2022|
Fiat Cronos 2024|Fiat|Cronos|sedan|2023-2024|
Fiat Fastback 2023|Fiat|Fastback|suv|2022-2025|
Fiat Fastback 2025|Fiat|Fastback|suv|2022-2025|
Fiat Pulse 2022|Fiat|Pulse|suv|2021-2025|
Fiat Pulse 2025|Fiat|Pulse|suv|2021-2025|
Fiat Linea 2012|Fiat|Linea|sedan|2009-2018|
Fiat Mobi 2018|Fiat|Mobi|hatchback|2021-2026|
Fiat Punto 2010|Fiat|Punto|hatchback|2007-2012|
Fiat Punto 2015|Fiat|Punto|hatchback|2013-2017|
Fiat Stilo 2007|Fiat|Stilo|hatchback|2002-2007|
Fiat Strada 2006|Fiat|Strada|pickupchica|2005-2008|cabina simple
Fiat Toro 2023|Fiat|Toro|pickup|2022-2025|
Fiat Toro 2026|Fiat|Toro|pickup|2022-2025|
Fiat Uno 2019|Fiat|Uno|hatchback|2017-2021|
Fiat Palio Weekend 2008|Fiat|Palio|rural|2004-2011|Weekend
Fiat Palio Weekend 2013|Fiat|Palio|rural|2012-2017|Weekend
Ford Bronco Sport 2021|Ford|Bronco Sport|suv|2021-2024|
Ford Bronco Sport 2025|Ford|Bronco Sport|suv|2025-2026|
Ford EcoSport 2005|Ford|EcoSport|suv|2003-2006|
Ford Fiesta 2008|Ford|Fiesta|hatchback|2007-2010|
Ford Fiesta sedan 2008|Ford|Fiesta|sedan|2005-2010|
Ford Fiesta sedan 2015|Ford|Fiesta|sedan|2014-2019|
Ford Focus 2013|Ford|Focus|hatchback|2013-2014|
Ford Focus sedan 2010|Ford|Focus|sedan|2008-2013|
Ford Focus sedan 2016|Ford|Focus|sedan|2015-2019|
Ford Ka 2010|Ford|Ka|hatchback|2008-2014|
Ford Ka 5 puertas 2016|Ford|Ka sedán|sedan|2015-2018|
Ford Ka sedan 2019|Ford|Ka sedán|sedan|2018-2021|
Ford Kuga 2010|Ford|Kuga|suv|2008-2012|
Ford Kuga 2014|Ford|Kuga|suv|2013-2016|
Ford Kuga 2018|Ford|Kuga|suv|2017-2019|
Ford Kuga 2021|Ford|Kuga|suv|2020-2025|
Ford Maverick 2023|Ford|Maverick|pickup|2022-2024|
Ford Maverick 2025|Ford|Maverick|pickup|2025-2026|
Ford Mondeo 2010|Ford|Mondeo|sedan|2011-2014|
Ford Mondeo 2005|Ford|Mondeo|sedan|2001-2006|
Ford Mondeo 2016|Ford|Mondeo|sedan|2015-2022|
Ford Ranger cabina simple 2015|Ford|Ranger|pickup|2016-2022|cabina simple
Ford Territory 2024|Ford|Territory|suv|2023-2024|
Honda Civic 2008|Honda|Civic|sedan|2006-2011|
Honda Civic 2014|Honda|Civic|sedan|2012-2016|
Honda Civic 2018|Honda|Civic|sedan|2017-2021|
Honda Civic 2023|Honda|Civic|sedan|2022-2026|
Honda Fit 2006|Honda|Fit|hatchback|2003-2008|
Honda Fit 2016|Honda|Fit|hatchback|2015-2021|
Honda HR-V 2023|Honda|HR-V|suv|2023-2025|
Jeep Compass 2022|Jeep|Compass|suv|2022-2026|
Jeep Commander 2022|Jeep|Commander|suv|2022-2025|
Mini Cooper 2010|Mini|Cooper S|hatchback|2007-2013|3 puertas
Mini Cooper 2016|Mini|Cooper S|hatchback|2014-2025|5 puertas
Nissan Frontier 2010|Nissan|Frontier|pickup|2005-2015|
Nissan Frontier 2022|Nissan|Frontier|pickup|2022-2026|
Nissan Kicks 2022|Nissan|Kicks|suv|2021-2025|
Nissan Kicks 2025|Nissan|Kicks|suv|2026-2026|
Nissan March 2015|Nissan|March|hatchback|2014-2021|
Nissan Sentra 2010|Nissan|Sentra|sedan|2007-2013|
Nissan Sentra 2015|Nissan|Sentra|sedan|2014-2016|
Nissan Sentra 2021|Nissan|Sentra|sedan|2020-2023|
Nissan Sentra 2025|Nissan|Sentra|sedan|2024-2026|
Nissan Versa 2014|Nissan|Versa|sedan|2012-2019|
Nissan Versa 2021|Nissan|Versa|sedan|2020-2022|
Nissan Versa 2024|Nissan|Versa|sedan|2023-2026|
Peugeot 2008 2025|Peugeot|2008|suv|2024-2026|
Peugeot 207 sedan 2010|Peugeot|207|hatchback|2008-2015|
Peugeot 208 2025|Peugeot|208|hatchback|2024-2026|
Peugeot 3008 2012|Peugeot|3008|suv|2010-2016|
Peugeot 3008 2018|Peugeot|3008|suv|2017-2020|
Peugeot 3008 2022|Peugeot|3008|suv|2021-2024|
Peugeot 3008 2025|Peugeot|3008|suv|2025-2026|
Peugeot 307 2003|Peugeot|307|hatchback|2001-2005|
Peugeot 307 sedan 2008|Peugeot|307|sedan|2006-2011|
Peugeot 307 SW 2007|Peugeot|307|rural|2006-2011|SW
Peugeot 408 2018|Peugeot|408|sedan|2016-2022|
Peugeot 5008 2012|Peugeot|5008|suv|2010-2016|
Peugeot 5008 2022|Peugeot|5008|suv|2021-2024|
Renault Alaskan 2022|Renault|Alaskan|pickup|2020-2026|
Renault Clio Mio 2014|Renault|Clio|hatchback|2013-2016|
Renault Duster 2012|Renault|Duster|suv|2011-2014|
Renault Duster 2018|Renault|Duster|suv|2015-2020|
Renault Fluence 2016|Renault|Fluence|sedan|2015-2019|
Renault Kangoo 2019|Renault|Kangoo|utilitario|2018-2026|
Renault Kwid 2023|Renault|Kwid|hatchback|2023-2026|
Renault Logan 2010|Renault|Logan|sedan|2007-2013|
Renault Logan 2021|Renault|Logan|sedan|2020-2026|
Renault Megane 2012|Renault|Mégane|hatchback|2014-2017|
Renault Mégane sedan 2008|Renault|Mégane|sedan|2005-2011|
Renault Oroch 2018|Renault|Oroch|pickupchica|2016-2022|
Renault Oroch 2023|Renault|Oroch|pickupchica|2023-2026|
Renault Stepway 2012|Renault|Stepway|hatchback|2008-2014|
Renault Stepway 2018|Renault|Stepway|hatchback|2020-2026|
Seat Altea 2009|Seat|Altea|hatchback|2005-2011|
Seat León 2010|Seat|León|hatchback|2005-2013|
Toyota Etios 5 puertas 2015|Toyota|Etios|hatchback|2013-2023|
Toyota Hilux cabina simple 2010|Toyota|Hilux|pickup|2005-2011|cabina simple
Toyota Hilux cabina simple 2020|Toyota|Hilux|pickup|2021-2026|cabina simple
Toyota SW4 2008|Toyota|SW4|suv|2005-2011|
Toyota SW4 2012|Toyota|SW4|suv|2012-2015|
Toyota SW4 2023|Toyota|SW4|suv|2021-2026|
Toyota Yaris 2020|Toyota|Yaris|hatchback|2018-2021|
Toyota Yaris 2024|Toyota|Yaris|hatchback|2022-2026|
Toyota Yaris sedan 2023|Toyota|Yaris|sedan|2022-2026|
Toyota Yaris Cross 2025|Toyota|Yaris Cross|suv|2025-2026|
Audi A3 2006|Audi|A3|hatchback|2004-2008|
Audi A3 2010|Audi|A3|hatchback|2009-2012|
Audi A3 2016|Audi|A3|hatchback|2017-2020|
Audi A3 2022|Audi|A3|hatchback|2021-2024|
Audi A3 sedan 2016|Audi|A3|sedan|2017-2020|con baúl
Audi A4 2007|Audi|A4|sedan|2005-2007|
Audi A4 2011|Audi|A4|sedan|2012-2015|
Audi A4 2018|Audi|A4|sedan|2016-2019|
Audi A4 2021|Audi|A4|sedan|2020-2025|
Audi A5 2012|Audi|A5||2012-2016|coupé
Audi A5 2019|Audi|A5||2020-2025|Sportback
Audi Q5 2012|Audi|Q5|suv|2013-2016|
Audi Q5 2019|Audi|Q5|suv|2017-2020|
Audi Q5 2022|Audi|Q5|suv|2021-2025|
Audi TT 2004|Audi|TT|hatchback|1999-2006|
Audi TT 2010|Audi|TT|hatchback|2007-2014|
Audi TT 2016|Audi|TT|hatchback|2015-2020|
BMW Serie 1 2014|BMW|Serie 1|hatchback|2015-2019|
BMW Serie 1 2018|BMW|Serie 1|hatchback|2015-2019|paquete M
BMW Serie 3 2008|BMW|Serie 3|sedan|2005-2011|
BMW Serie 3 2020|BMW|Serie 3|sedan|2019-2022|
BMW X1 2018|BMW|X1|suv|2016-2019|
BMW X1 2024|BMW|X1|suv|2023-2026|
BMW X3 2008|BMW|X3|suv|2004-2010|
BMW X3 2013|BMW|X3|suv|2011-2017|
BMW X3 2019|BMW|X3|suv|2018-2021|
BMW X3 2023|BMW|X3|suv|2022-2024|""".split('\n'):
    q=l.split('|'); ES[_id(q[0])]=q[1:]; NOMBRE[_id(q[0])]=q[0]
# Modelos que la app todavía no tiene en motores.tsv: se ven en «Autos», con el año pedido. nombre bajado|carrocería (el modelo sale del nombre)
SOLO_GALERIA=[]
# La imagen es de una forma posterior al año que se pidió: el año que va es este
OTRO_ANIO={'Audi A6 2012':'2016','Subaru Forester 2012':'2014','Suzuki Vitara 2018':'2019','BMW Serie 5 2012':'2013','Suzuki Jimny 2010':'2013'}
for l in """Audi A1 2012|hatchback
Audi A1 2020|hatchback
Audi Q3 2014|suv
Audi Q3 2021|suv
BMW X5 2010|suv
Chery QQ 2012|hatchback
Chery Tiggo 2012|suv
Chery Tiggo 3 2018|suv
Chery Tiggo 4 2021|suv
Chevrolet Astra sedan 2008|sedan
Chevrolet Aveo 2010|sedan
Chevrolet Blazer 2008|suv
Chevrolet Celta 2010|hatchback
Chevrolet Cobalt 2014|sedan
Chevrolet Equinox 2019|suv
Chevrolet Silverado 2023|pickup
Chevrolet Sonic 2013|hatchback
Chevrolet Sonic sedan 2014|sedan
Chevrolet Spark 2012|hatchback
Chevrolet Trailblazer 2015|suv
Chevrolet Vectra 2008|sedan
Chrysler PT Cruiser 2006|hatchback
Citroën Basalt 2025|suv
Citroën C-Elysée 2017|sedan
Citroën C3 Picasso 2012|hatchback
Citroën Jumper 2012|utilitario
Citroën Xsara 2003|hatchback
Dodge Journey 2012|suv
Fiat 500 2012|hatchback
Fiat Ducato 2010|utilitario
Fiat Ducato 2020|utilitario
Fiat Fiorino 2016|utilitario
Fiat Idea 2010|hatchback
Fiat Qubo 2013|utilitario
Fiat Tipo 2018|hatchback
Ford Courier 2008|pickupchica
Ford F-100 2003|pickup
Ford F-150 2018|pickup
Ford F-150 2023|pickup
Ford Transit 2016|utilitario
Honda Accord 2010|sedan
Honda Accord 2015|sedan
Honda CR-V 2009|suv
Honda CR-V 2014|suv
Honda CR-V 2019|suv
Honda CR-V 2023|suv
Honda City 2010|sedan
Honda City 2015|sedan
Honda City 2023|sedan
Hyundai Creta 2018|suv
Hyundai Creta 2023|suv
Hyundai H-1 2012|utilitario
Hyundai Santa Fe 2010|suv
Hyundai Santa Fe 2015|suv
Hyundai Santa Fe 2020|suv
Hyundai Tucson 2008|suv
Hyundai Tucson 2013|suv
Hyundai Tucson 2018|suv
Hyundai Tucson 2023|suv
Hyundai i10 2012|hatchback
Hyundai i30 2011|hatchback
Jeep Cherokee 2015|suv
Jeep Grand Cherokee 2008|suv
Jeep Grand Cherokee 2014|suv
Jeep Wrangler 2012|suv
Kia Cerato 2012|sedan
Kia Cerato 2016|sedan
Kia Cerato 2020|sedan
Kia Picanto 2012|hatchback
Kia Rio 2015|sedan
Kia Sorento 2012|suv
Kia Sorento 2017|suv
Kia Soul 2012|hatchback
Kia Sportage 2008|suv
Kia Sportage 2013|suv
Kia Sportage 2018|suv
Kia Sportage 2023|suv
Mercedes-Benz Clase A 2015|hatchback
Mercedes-Benz Clase A 2020|hatchback
Mercedes-Benz Clase C 2008|sedan
Mercedes-Benz Clase C 2012|sedan
Mercedes-Benz Clase C 2017|sedan
Mercedes-Benz GLA 2016|suv
Mercedes-Benz GLA 2022|suv
Mercedes-Benz GLC 2018|suv
Mercedes-Benz Sprinter 2010|utilitario
Mercedes-Benz Sprinter 2020|utilitario
Mercedes-Benz Vito 2017|utilitario
Mitsubishi L200 2003|pickup
Mitsubishi L200 2012|pickup
Mitsubishi L200 2019|pickup
Mitsubishi Lancer 2010|sedan
Nissan Note 2016|hatchback
Nissan Tiida 2010|hatchback
Nissan X-Trail 2012|suv
Nissan X-Trail 2017|suv
Nissan X-Trail 2023|suv
Peugeot 106 2000|hatchback
Peugeot 301 2016|sedan
Peugeot 306 2000|hatchback
Peugeot 306 sedan 2001|sedan
Peugeot 406 2002|sedan
Peugeot 407 2007|sedan
Peugeot 508 2014|sedan
Peugeot Boxer 2010|utilitario
Peugeot Boxer 2018|utilitario
Peugeot Expert 2019|utilitario
Ram 1500 2014|pickup
Ram 1500 2021|pickup
Ram Rampage 2024|pickup
Renault Captur 2018|suv
Renault Kardian 2024|suv
Renault Koleos 2012|suv
Renault Koleos 2018|suv
Renault Laguna 2005|sedan
Renault Laguna 2010|sedan
Renault Master 2016|utilitario
Renault Scénic 2008|hatchback
Renault Symbol 2010|sedan
Renault Trafic 2008|utilitario
Renault Twingo 2001|hatchback
Seat Córdoba 2006|sedan
Seat Ibiza 2008|hatchback
Suzuki Grand Vitara 2010|suv
Suzuki Swift 2010|hatchback
Toyota Hiace 2021|utilitario
Toyota Land Cruiser Prado 2012|suv
Toyota RAV4 2010|suv
Toyota RAV4 2016|suv
Toyota RAV4 2021|suv
Volkswagen Caddy 2005|utilitario
Volkswagen CrossFox 2012|hatchback
Volkswagen New Beetle 2006|hatchback
Volkswagen Tera 2025|suv
Volkswagen The Beetle 2014|hatchback
Audi A6 2012|sedan
Audi Q2 2018|suv
Audi Q7 2010|suv
BMW Serie 2 2016|coupe
BMW Serie 5 2012|sedan
BMW X5 2016|suv
BMW X6 2012|suv
BYD Dolphin Mini 2025|hatchback
BYD Yuan Pro 2025|suv
Chery Fulwin 2013|hatchback
Chery Tiggo 2 2019|suv
Chery Tiggo 7 2022|suv
Chery Tiggo 8 2023|suv
Chevrolet Equinox 2024|suv
Chevrolet Trailblazer 2019|suv
Chevrolet Zafira 2005|hatchback
Citroën C4 Aircross 2014|suv
Citroën Jumper 2019|utilitario
Citroën Jumpy 2019|utilitario
Fiat 500X 2017|suv
Fiat 600 2025|suv
Fiat Bravo 2012|hatchback
Fiat Ducato 2005|utilitario
Fiat Fiorino 2023|utilitario
Fiat Titano 2025|pickup
Ford F-150 Raptor 2018|pickup
Ford Mustang 2018|coupe
Ford S-Max 2010|hatchback
Ford Transit 2010|utilitario
Haval H6 2022|suv
Haval Jolion 2023|suv
Honda CR-V 2004|suv
Honda CR-V 2016|suv
Honda ZR-V 2024|suv
Hyundai Accent 2010|sedan
Hyundai Elantra 2013|sedan
Hyundai Santa Fe 2007|suv
Hyundai Tucson 2020|suv
Hyundai Veloster 2013|hatchback
JAC S2 2019|suv
Jeep Gladiator 2022|pickup
Jeep Grand Cherokee 2020|suv
Jeep Patriot 2010|suv
Jeep Wrangler 2020|suv
Kia Carnival 2010|utilitario
Kia Picanto 2008|hatchback
Kia Picanto 2018|hatchback
Kia Rio 2019|sedan
Kia Seltos 2022|suv
Kia Sorento 2008|suv
Kia Sorento 2022|suv
Mercedes-Benz Clase B 2010|hatchback
Mercedes-Benz Clase B 2015|hatchback
Mercedes-Benz Clase C 2003|sedan
Mercedes-Benz Clase C 2023|sedan
Mercedes-Benz Clase E 2012|sedan
Mercedes-Benz GLC 2023|suv
Mercedes-Benz GLK 2012|suv
Mercedes-Benz Sprinter 2005|utilitario
Mercedes-Benz Sprinter 2016|utilitario
Mini Countryman 2014|suv
Mitsubishi L200 2016|pickup
Mitsubishi Outlander 2010|suv
Nissan Murano 2010|suv
Nissan Pathfinder 2008|suv
Nissan Tiida sedan 2010|sedan
Nissan X-Trail 2006|suv
Peugeot Boxer 2005|utilitario
Peugeot Boxer 2023|utilitario
Ram 2500 2014|pickup
Ram 2500 2020|pickup
Renault Arkana 2025|suv
Renault Boreal 2026|suv
Renault Latitude 2012|sedan
Renault Master 2005|utilitario
Renault Master 2023|utilitario
Renault Trafic 2020|utilitario
Subaru Forester 2012|suv
Subaru Impreza 2010|hatchback
Subaru XV 2014|suv
Suzuki Fun 2006|hatchback
Suzuki Jimny 2010|suv
Suzuki Jimny 2020|suv
Suzuki Swift 2019|hatchback
Suzuki Vitara 2018|suv
Toyota C-HR 2020|suv
Toyota Innova 2018|utilitario
Toyota Land Cruiser Prado 2020|suv
Toyota Prius 2018|hatchback
Toyota RAV4 2005|suv
Toyota RAV4 2014|suv
Volkswagen Passat CC 2010|sedan
Volkswagen Sharan 2008|utilitario
Volkswagen Touareg 2012|suv
Volvo XC60 2012|suv""".split('\n'):
    n,c=l.split('|'); ma=next(x for x in ('Mercedes-Benz',n.split(' ')[0]) if n.startswith(x)); mo=n[len(ma)+1:-5].replace(' sedan',''); i=_id(n)
    ES[i]=[ma,mo,c,'~'+OTRO_ANIO.get(n,n[-4:]),'con baúl' if n in ('Chevrolet Sonic sedan 2014','Peugeot 306 sedan 2001','Nissan Tiida sedan 2010') else '']; NOMBRE[i]=n; SOLO_GALERIA.append(i)
# Años de esa forma, de las que se pueden asegurar. Las demás siguen con «~»: la app las muestra como «otra versión», salvo que el año sea justo ese.
# Ducato, Boxer y Jumper: hasta 2017 acá se vendió la hecha en Brasil, con la forma vieja; la de 2010 es la europea y queda sin años.
FORMA='''Audi A1|2012:2011-2018;2020:2019-2026
Audi A6|2012:2012-2018
Audi Q2|2018:2017-2026
Audi Q3|2014:2012-2018;2021:2020-2025
Audi Q7|2010:2006-2015
BMW Serie 2|2016:2015-2021
BMW Serie 5|2012:2010-2016
BMW X5|2010:2007-2013;2016:2014-2018
BMW X6|2012:2008-2014
BYD Dolphin Mini|2025:2025-2026
BYD Yuan Pro|2025:2025-2026
Chery QQ|2012:2010-2014
Chery Tiggo|2012:2008-2016
Chery Tiggo 2|2019:2018-2020
Chery Tiggo 3|2018:2016-2022
Chery Tiggo 4|2021:2020-2025
Chery Tiggo 8|2023:2023-2024
Chevrolet Astra sedan|2008:2003-2012
Chevrolet Aveo|2010:2008-2014
Chevrolet Blazer|2008:2001-2011
Chevrolet Cobalt|2014:2012-2015
Chevrolet Equinox|2019:2018-2021;2024:2022-2024
Chevrolet Silverado|2023:2022-2026
Chevrolet Sonic|2013:2012-2017
Chevrolet Sonic sedan|2014:2012-2017
Chevrolet Spark|2012:2010-2015
Chevrolet Trailblazer|2015:2013-2016;2019:2017-2023
Chevrolet Vectra|2008:2006-2009
Chevrolet Zafira|2005:2001-2012
Chrysler PT Cruiser|2006:2006-2010
Citroën Basalt|2025:2024-2026
Citroën C-Elysée|2017:2017-2019
Citroën C3 Picasso|2012:2011-2016
Citroën C4 Aircross|2014:2012-2016
Citroën Jumper|2019:2017-2024
Citroën Jumpy|2019:2017-2023
Citroën Xsara|2003:2001-2005
Dodge Journey|2012:2009-2019
Fiat 500|2012:2008-2015
Fiat 500X|2017:2017-2018
Fiat 600|2025:2025-2026
Fiat Bravo|2012:2012-2015
Fiat Ducato|2005:2003-2017;2020:2018-2026
Fiat Fiorino|2016:2014-2021;2023:2022-2026
Fiat Idea|2010:2005-2010
Fiat Qubo|2013:2011-2016
Fiat Tipo|2018:2017-2019
Fiat Titano|2025:2025-2026
Ford Courier|2008:2001-2011
Ford F-100|2003:2001-2006
Ford F-150|2018:2018-2020;2023:2021-2023
Ford F-150 Raptor|2018:2017-2020
Ford Mustang|2018:2018-2023
Ford S-Max|2010:2007-2014
Ford Transit|2010:2007-2013;2016:2014-2025
Haval H6|2022:2021-2025
Haval Jolion|2023:2022-2025
Honda Accord|2010:2008-2012;2015:2013-2017
Honda City|2010:2009-2013;2015:2014-2021;2023:2022-2025
Honda CR-V|2004:2002-2006;2009:2007-2011;2014:2012-2014;2016:2015-2017;2019:2018-2022;2023:2023-2026
Honda ZR-V|2024:2023-2026
Hyundai Accent|2010:2006-2011
Hyundai Creta|2018:2016-2021;2023:2022-2024
Hyundai Elantra|2013:2011-2015
Hyundai H-1|2012:2008-2018
Hyundai Santa Fe|2007:2006-2009;2010:2010-2012;2015:2013-2018;2020:2019-2020
Hyundai Tucson|2008:2004-2009;2013:2010-2015;2018:2016-2018;2020:2019-2021;2023:2022-2024
Hyundai Veloster|2013:2012-2017
Hyundai i30|2011:2008-2012
Jeep Cherokee|2015:2014-2018
Jeep Gladiator|2022:2020-2023
Jeep Grand Cherokee|2008:2005-2010;2014:2014-2016;2020:2017-2021
Jeep Patriot|2010:2008-2010
Jeep Wrangler|2012:2007-2017;2020:2018-2023
JAC S2|2019:2018-2021
Kia Carnival|2010:2006-2014
Kia Cerato|2012:2009-2012;2016:2017-2018;2020:2019-2022
Kia Picanto|2008:2008-2010;2012:2011-2016;2018:2017-2020
Kia Rio|2015:2012-2017;2019:2018-2020
Kia Seltos|2022:2020-2022
Kia Sorento|2008:2003-2009;2012:2010-2012;2017:2015-2020;2022:2021-2023
Kia Soul|2012:2009-2013
Kia Sportage|2008:2005-2010;2013:2011-2015;2018:2016-2021;2023:2022-2025
Mercedes-Benz Clase A|2015:2013-2018;2020:2019-2022
Mercedes-Benz Clase B|2010:2006-2011;2015:2012-2018
Mercedes-Benz Clase C|2003:2001-2006;2008:2007-2010;2012:2011-2013;2017:2014-2021;2023:2022-2026
Mercedes-Benz Clase E|2012:2009-2012
Mercedes-Benz GLA|2016:2014-2019;2022:2020-2023
Mercedes-Benz GLC|2018:2016-2019;2023:2023-2026
Mercedes-Benz GLK|2012:2008-2015
Mercedes-Benz Sprinter|2005:2001-2011;2010:2012-2013;2016:2014-2018;2020:2019-2025
Mercedes-Benz Vito|2017:2015-2023
Mitsubishi L200|2003:2001-2006;2012:2007-2014;2016:2015-2018;2019:2019-2023
Mitsubishi Lancer|2010:2008-2015
Mitsubishi Outlander|2010:2010-2012
Nissan Murano|2010:2009-2014
Nissan Note|2016:2015-2020
Nissan Pathfinder|2008:2005-2012
Nissan Tiida|2010:2007-2015
Nissan Tiida sedan|2010:2007-2015
Nissan X-Trail|2006:2002-2007;2012:2008-2014;2017:2018-2022;2023:2023-2026
Peugeot 301|2016:2017-2019
Peugeot 406|2002:2001-2005
Peugeot 407|2007:2005-2011
Peugeot 508|2014:2015-2018
Peugeot Boxer|2005:2001-2016;2018:2017-2026
Peugeot Expert|2019:2017-2023
Ram 1500|2014:2013-2018;2021:2019-2024
Ram 2500|2014:2013-2018;2020:2019-2024
Ram Rampage|2024:2024-2026
Renault Arkana|2025:2024-2026
Renault Boreal|2026:2025-2026
Renault Captur|2018:2016-2024
Renault Kardian|2024:2024-2026
Renault Koleos|2012:2012-2015;2018:2017-2022
Renault Laguna|2005:2005-2007;2010:2008-2012
Renault Latitude|2012:2011-2014
Renault Master|2005:2004-2012;2016:2013-2019;2023:2020-2025
Renault Symbol|2010:2008-2013
Renault Trafic|2008:2007-2013
Seat Córdoba|2006:2003-2009
Seat Ibiza|2008:2003-2008
Subaru Forester|2012:2013-2018
Subaru Impreza|2010:2008-2011
Subaru XV|2014:2012-2017
Suzuki Fun|2006:2006-2011
Suzuki Grand Vitara|2010:2006-2015
Suzuki Jimny|2010:2013-2018;2020:2019-2026
Suzuki Swift|2010:2005-2011;2019:2018-2022
Toyota C-HR|2020:2018-2023
Toyota Hiace|2021:2020-2026
Toyota Innova|2018:2016-2020
Toyota Land Cruiser Prado|2012:2010-2013;2020:2018-2023
Toyota Prius|2018:2016-2018
Toyota RAV4|2005:2001-2005;2010:2009-2012;2014:2013-2015;2016:2016-2018;2021:2019-2025
Volkswagen CrossFox|2012:2010-2014
Volkswagen New Beetle|2006:2006-2010
Volkswagen Passat CC|2010:2008-2012
Volkswagen Sharan|2008:2001-2010
Volkswagen Tera|2025:2025-2026
Volkswagen The Beetle|2014:2012-2019
Volkswagen Touareg|2012:2011-2014
Volvo XC60|2012:2009-2013'''
for l in FORMA.split('\n'):
    n,r=l.split('|')
    for q in r.split(';'):
        y,a=q.split(':'); i=_id(n+' '+y); assert i in SOLO_GALERIA,i; ES[i][3]=a
# Las 37 imágenes de antes (modelos 3D de otras páginas) no se muestran más cuando están las de Carimagery: en el lugar de cada una va esta
REEMPLAZOS=dict(x.split('=') for x in '''sedan-chico-clasico=chevrolet-corsa-sedan-2008 sedan-chico=renault-logan-2010 sedan-mediano=toyota-corolla-2016 sedan-corolla=toyota-corolla-2010 sedan-grande=volkswagen-passat-2017
sedan-vento=volkswagen-vento-2020 sedan-cruze=chevrolet-cruze-2018 sedan-etios=toyota-etios-2015 sedan-c4-lounge=citroen-c4-lounge-2015 auto5-mini=volkswagen-up-2019 auto5-chico=peugeot-208-2022 auto5-mediano=peugeot-308-2012
auto5-etios=toyota-etios-5-puertas-2015 auto5-ka=ford-ka-hatch-2020 auto5-argo=fiat-argo-2019 auto5-palio=fiat-palio-2008 auto5-c3=citroen-c3-2013 auto3-chico=ford-ka-2005 auto3-fox=volkswagen-fox-3-puertas-2006 auto3-mini=fiat-500-2012
coupe=audi-tt-2016 rural=volkswagen-golf-variant-2016 monovolumen=renault-scenic-2008 suv-chica=ford-ecosport-2020 suv-mediana=jeep-compass-2022 suv-grande=toyota-sw4-2023 suv-cuadrada=jeep-renegade-2018 suv-tracker=chevrolet-tracker-2021
todoterreno=jeep-wrangler-2012 pickup-chica-simple=volkswagen-saveiro-2015 pickup-chica-doble=volkswagen-saveiro-doble-cabina-2020 pickup-compacta=chevrolet-montana-2023 pickup-mediana-simple=toyota-hilux-cabina-simple-2010
pickup-mediana-doble=toyota-hilux-2022 pickup-ranger=ford-ranger-2024 utilitario-chico=renault-kangoo-2006 furgon=ford-transit-2016'''.split())
OTRO_NOMBRE={'coupe':'Coupé (Audi TT)'}      # el nombre de la forma, si ya no es el de la imagen
# las propias (dibujadas a partir de modelos 3D)
ES_PROPIAS={l.split('|')[0]:l.split('|')[1:] for l in """sedan-chico-clasico|Renault|Clio|sedan|2001-2008|
sedan-chico|Renault|Logan|sedan|2007-2013|con logo de Dacia
sedan-mediano|Toyota|Corolla|sedan|2014-2016|
sedan-corolla|Toyota|Corolla|sedan|2008-2013|
sedan-grande|Mercedes-Benz|Clase S|sedan|2021-2026|
sedan-vento|Volkswagen|Vento|sedan|2019-2026|
sedan-cruze|Chevrolet|Cruze|sedan|2016-2023|
sedan-etios|Toyota|Etios|sedan|2013-2023|
sedan-c4-lounge|Citroën|C4 Lounge|sedan|2013-2021|
auto5-mini|Volkswagen|up!|hatchback|2014-2020|
auto5-chico|Peugeot|208|hatchback|2020-2026|
auto5-mediano|Peugeot|308|hatchback|2022-2026|
auto5-etios|Toyota|Etios|hatchback|2013-2023|
auto5-ka|Ford|Ka|hatchback|2015-2021|
auto5-argo|Fiat|Argo|hatchback|2017-2026|
auto5-palio|Fiat|Palio|hatchback|2004-2011|
auto5-c3|Citroën|C3|hatchback|2012-2021|
auto3-chico|Peugeot|206|hatchback|1999-2012|3 puertas
auto3-fox|Volkswagen|Fox|hatchback|2005-2009|3 puertas
auto3-mini|Fiat|500|hatchback|2008-2020|
coupe|Ford|Mustang|coupe|2015-2017|
rural|Volkswagen|Golf|rural|2024-2026|
monovolumen|Renault|Grand Scenic|monovolumen|2017-2022|
suv-chica|Ford|EcoSport|suv|2017-2022|
suv-mediana|Jeep|Compass|suv|2021-2026|
suv-grande|Toyota|SW4|suv|2021-2026|
suv-cuadrada|Jeep|Renegade|suv|2019-2026|
suv-tracker|Chevrolet|Tracker|suv|2020-2026|
todoterreno|Jeep|Wrangler|suv|2018-2026|
pickup-chica-simple|Volkswagen|Saveiro|pickupchica|2017-2022|cabina simple
pickup-chica-doble|Volkswagen|Saveiro|pickupchica|2017-2026|cabina doble
pickup-compacta|Chevrolet|Montana|pickup|2023-2026|
pickup-mediana-simple|Toyota|Hilux|pickup|2005-2011|cabina simple
pickup-mediana-doble|Toyota|Hilux|pickup|2021-2026|
pickup-ranger|Ford|Ranger|pickup|2023-2026|
utilitario-chico|Renault|Kangoo|utilitario|1-1|versión europea
furgon|Ford|Transit|furgon|2014-2026|""".split('\n')}
# Cómo se llama en la app: algunas salieron con otra carrocería que la pedida, o con la forma de otros años (el año del nombre pasa a ser uno de esa forma)
NOMBRES={'Volkswagen Gol 2003':'Volkswagen Gol 2006','Fiat Palio 2003':'Fiat Palio 2005','Fiat Siena 2003':'Fiat Siena 2005','Fiat Strada 2010':'Fiat Strada 2014','Toyota Hilux 2003':'Toyota Hilux 2007','Fiat Toro 2026':'Fiat Toro 2025','Toyota Corolla Cross 2025':'Toyota Corolla Cross 2024',
  'Ford Ka 5 puertas 2016':'Ford Ka sedán 2016','Peugeot 207 sedan 2010':'Peugeot 207 2010','Chevrolet Classic viejo 2001':'Chevrolet Classic 2001',
  'Ford Ka hatch 2017':'Ford Ka 2017','Ford Ka hatch 2020':'Ford Ka 2020','Toyota Corolla Brasil 2024':'Toyota Corolla 2021','Ford Ranger argentina 2010':'Ford Ranger 2008','Peugeot 207 Passion 2012':'Peugeot 207 sedán 2012','Fiat Argo 2023':'Fiat Argo 2022'}
def rotulo(n):
    if n in OTRO_ANIO: return n[:-4]+OTRO_ANIO[n]
    a,_,b=ES[_id(n)][3].strip('~').partition('-'); b=b or a; n=NOMBRES.get(n,n).replace(' sedan ',' sedán ').replace('Renault Megane','Renault Mégane').replace('Volkswagen up ','Volkswagen up! '); y=int(n[-4:])
    return n if int(a)<1900 or int(a)<=y<=int(b) else n[:-4]+str(min(int(a)+1,int(b)))
# No le tocan a ningún modelo por el año: son otras carrocerías o versiones del mismo auto. Se ven en la pantalla «Autos»
EXTRAS=[k for k,v in ES.items() if v[4] in ('3 puertas','cabina simple','cabina doble','rural','Weekend','SW','con baúl','paquete M','híbrida','otra generación')]+[i for i in SOLO_GALERIA if ES[i][4]!='con baúl']

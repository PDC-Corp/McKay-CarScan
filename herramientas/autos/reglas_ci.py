# Qué imagen de Carimagery le toca a cada modelo y año. Años aproximados, según lo que se vendió en Argentina.
MALAS={'Renault Clio Mio 2014','Peugeot 207 2010','Ford Ka 2016','Ford F-100 2005','Chevrolet Corsa Classic 2007','Ford Focus 2014','Citroën C3 2015','Renault Logan 2008'}  # la C3 2015 trae un halo claro en la sombra
_R='''Volkswagen|Gol|2005-2016:2007;0:2007;2017-hoy:Gol Trend 2020
Volkswagen|Gol Trend|2008-2012:2010;2013-2016:2015;2017-hoy:2020;0:2015
Volkswagen|Amarok|2010-2016:2014;2017-2023:2019;0:2014;2024-hoy:2019
Volkswagen|Suran|2005-2009:2008;2010-hoy:2015;0:2015
Volkswagen|Fox|*:2008
Volkswagen|Saveiro|2014-2016:2015;2005-2013:2015
Volkswagen|Vento|2005-2010:2008;2011-2018:2014;0:2014
Volkswagen|Polo/hatchback|2018-hoy:2020;0:2020
Volkswagen|Voyage|*:2012
Volkswagen|Taos|*:2022
Chevrolet|Classic|2010-hoy:2013;0:2013;*:2013
Chevrolet|Corsa/hatchback|*:2008
Chevrolet|Cruze/sedan|2009-2015:2012;2016-hoy:2018;0:2018
Chevrolet|Onix|2012-2019:2017;0:2017;*:Onix 2021
Chevrolet|Onix Plus|*:Onix 2021
Chevrolet|Prisma|*:2015
Chevrolet|S10|2005-2011:2008;2012-2023:2015;0:2015;*:2015
Chevrolet|Spin|*:2015
Chevrolet|Tracker|2013-2019:2015;2020-hoy:2021;0:2021
Citroën|Berlingo|*:2006
Citroën|C3|2005-2011:2008;2022-hoy:@auto5-c3
Fiat|Cronos|*:2021
Fiat|Palio|2005-2011:2008;2012-hoy:2014;0:2008
Fiat|Siena|2005-2012:2008;2013-hoy:Grand Siena 2014;0:2008
Fiat|Strada|2013-2020:2018;2021-hoy:2022;0:2022;*:2018
Fiat|Toro|*:2018
Fiat|Uno|2005-2010:2008;2011-hoy:2014;0:2014
Ford|EcoSport|2005-2012:2008;2013-2017:2015;2018-hoy:2020;0:2015
Ford|Fiesta/hatchback|2005-2010:2004;2011-hoy:2012;0:2012
Ford|Focus/hatchback|2005-2008:2003;2009-2013:2010;2014-hoy:2017;0:2010
Ford|Ka/hatchback|2005-2007:2005
Ford|Ranger|2012-2015:2014;2016-2022:2018;2023-hoy:2024;0:2018;*:2014
Honda|Fit|*:2011
Honda|HR-V|2015-2021:2019;0:2019;*:2019
Jeep|Renegade|*:2018
Jeep|Compass|2021-hoy:@suv-mediana;*:2018
Nissan|Frontier|2016-hoy:2018;0:2018;*:2018
Nissan|Kicks|*:2019
Peugeot|2008|2013-2023:2016;0:2016;*:2016
Peugeot|206|*:2005
Peugeot|208|2013-2019:2015;2020-hoy:2022;0:2022
Peugeot|308|*:2012
Peugeot|Partner|*:2005
Renault|Clio|*:2004
Renault|Duster|2010-2020:2014;2021-hoy:2020;0:2014
Renault|Kangoo|2005-2017:2006;2018-hoy:2018;0:2006
Renault|Kwid|*:2018
Renault|Logan|2014-hoy:2015
Renault|Sandero|2005-2014:2010;2015-hoy:2018;0:2018
Toyota|Corolla|2005-2007:2006;2008-2013:2010;2014-2019:2016;2020-hoy:2021;0:2016
Toyota|Corolla Cross|*:2022
Toyota|Etios/sedan|*:2015
Toyota|Hilux|2005-2011:2006;2012-2015:2010;2016-2020:2018;2021-hoy:2022;0:2018
Toyota|SW4|2016-2020:2018;2021-hoy:@suv-grande;*:2018
Volkswagen|Bora|*:2004
Volkswagen|Golf|*:2017
Chevrolet|Agile|*:2012
Peugeot|307|*:2006
Peugeot|408|*:2012
Renault|Mégane|*:Megane 2006
BMW|Serie 1|*:2008
BMW|Serie 3|*:2014
BMW|X1|*:2012
Volkswagen|Polo/sedan|*:Voyage 2012
Volkswagen|Virtus|*:Polo 2020
Volkswagen|Nivus|*:Taos 2022
Volkswagen|T-Cross|*:Taos 2022
Chevrolet|Cruze/hatchback|2009-2015:2012;*:2018
Citroën|C4 Cactus|*:=Peugeot 2008 2016
Citroën|C3 Aircross|*:=Peugeot 2008 2016
Fiat|Mobi|*:Uno 2014
Ford|Fiesta/sedan|2005-2010:2004;*:2012
Ford|Focus/sedan|2005-2008:2003;2009-2013:2010;*:2017
Ford|Ka|2008-2014:2005
Ford|Maverick|*:=Fiat Toro 2018
Ford|Bronco Sport|*:=Jeep Renegade 2018
Ford|Territory|*:=Jeep Compass 2018
Jeep|Commander|*:Compass 2018
Peugeot|207/hatchback|*:206 2005
Peugeot|3008|*:=Jeep Compass 2018
Renault|Alaskan|*:=Nissan Frontier 2018
Renault|Oroch|*:=Fiat Toro 2018
Renault|Stepway|2005-2014:Sandero 2010;*:Sandero 2018
Fiat|Pulse|*:@auto5-argo
Fiat|Fastback|*:@auto5-argo
Ford|Ka sedán|*:@auto5-ka
Toyota|Yaris/hatchback|*:@auto5-etios
Toyota|Yaris/sedan|*:Etios 2015
Toyota|Yaris Cross|*:Corolla Cross 2022'''
import re,unicodedata
def _id(n): return 'ci-'+re.sub('[^a-z0-9]+','-',unicodedata.normalize('NFD',n).encode('ascii','ignore').decode().lower()).strip('-')
_o=[]
for l in _R.split('\n'):
    ma,mo,r=l.split('|'); mo,_,ca=mo.partition('/')
    for q in r.split(';'):
        a,v=q.split(':'); _o.append('|'.join([ma,mo,a,ca or '*',v[1:] if v[0]=='@' else _id(v[1:] if v[0]=='=' else ma+' '+(v if re.search('[A-Za-z]| ',v) else mo+' '+v))]))
REGLAS='\n'.join(_o)

# Qué auto es de verdad cada imagen: nombre -> marca|modelo de la lista|carrocería|años de esa forma|aclaración. Años aproximados.
ES={}
for l in """Volkswagen Gol 2007|Volkswagen|Gol|hatchback|2005-2016|
Volkswagen Gol Trend 2010|Volkswagen|Gol Trend|hatchback|2008-2012|
Volkswagen Gol Trend 2015|Volkswagen|Gol Trend|hatchback|2013-2016|
Volkswagen Gol Trend 2020|Volkswagen|Gol Trend|hatchback|2017-2026|
Volkswagen Amarok 2014|Volkswagen|Amarok|pickup|2010-2016|
Volkswagen Amarok 2019|Volkswagen|Amarok|pickup|2017-2023|
Volkswagen Suran 2008|Volkswagen|Suran||2006-2009|
Volkswagen Suran 2015|Volkswagen|Suran||2010-2019|
Volkswagen Fox 2008|Volkswagen|Fox|hatchback|2005-2009|
Volkswagen Saveiro 2015|Volkswagen|Saveiro|pickupchica|2013-2016|cabina simple
Volkswagen Vento 2008|Volkswagen|Vento|sedan|2005-2010|
Volkswagen Vento 2014|Volkswagen|Vento|sedan|2011-2018|
Volkswagen Polo 2020|Volkswagen|Polo|hatchback|2018-2026|
Volkswagen Voyage 2012|Volkswagen|Voyage|sedan|2008-2016|
Volkswagen Taos 2022|Volkswagen|Taos|suv|2021-2026|
Volkswagen Bora 2004|Volkswagen|Bora|sedan|2000-2007|
Volkswagen Golf 2017|Volkswagen|Golf|hatchback|2014-2021|
Chevrolet Classic 2013|Chevrolet|Classic|sedan|2010-2016|
Chevrolet Corsa 2008|Chevrolet|Corsa|hatchback|2002-2012|
Chevrolet Cruze 2012|Chevrolet|Cruze|sedan|2009-2015|
Chevrolet Cruze 2018|Chevrolet|Cruze|sedan|2016-2023|
Chevrolet Onix 2017|Chevrolet|Onix|hatchback|2016-2019|
Chevrolet Onix 2021|Chevrolet|Onix Plus|sedan|2019-2026|
Chevrolet Prisma 2015|Chevrolet|Prisma|sedan|2013-2019|
Chevrolet S10 2008|Chevrolet|S10|pickup|2001-2011|
Chevrolet S10 2015|Chevrolet|S10|pickup|2012-2016|
Chevrolet Spin 2015|Chevrolet|Spin||2012-2018|
Chevrolet Tracker 2015|Chevrolet|Tracker|suv|2013-2016|
Chevrolet Tracker 2021|Chevrolet|Tracker|suv|2020-2026|
Chevrolet Agile 2012|Chevrolet|Agile|hatchback|2009-2017|
Citroën Berlingo 2006|Citroën|Berlingo|utilitario|2003-2018|
Citroën C3 2008|Citroën|C3|hatchback|2003-2011|
Fiat Cronos 2021|Fiat|Cronos|sedan|2018-2026|
Fiat Palio 2008|Fiat|Palio|hatchback|2004-2011|
Fiat Palio 2014|Fiat|Palio|hatchback|2012-2017|
Fiat Siena 2008|Fiat|Siena|sedan|2004-2012|
Fiat Grand Siena 2014|Fiat|Siena|sedan|2012-2021|
Fiat Strada 2018|Fiat|Strada|pickupchica|2013-2020|
Fiat Strada 2022|Fiat|Strada|pickupchica|2020-2026|
Fiat Toro 2018|Fiat|Toro|pickup|2016-2021|
Fiat Uno 2008|Fiat|Uno|hatchback|2004-2013|
Fiat Uno 2014|Fiat|Uno|hatchback|2010-2016|
Ford EcoSport 2008|Ford|EcoSport|suv|2007-2012|
Ford EcoSport 2015|Ford|EcoSport|suv|2012-2017|
Ford EcoSport 2020|Ford|EcoSport|suv|2017-2022|
Ford Fiesta 2004|Ford|Fiesta|hatchback|2002-2006|
Ford Fiesta 2012|Ford|Fiesta|hatchback|2011-2019|
Ford Focus 2003|Ford|Focus|hatchback|2000-2008|
Ford Focus 2010|Ford|Focus|hatchback|2009-2013|
Ford Focus 2017|Ford|Focus|hatchback|2015-2019|
Ford Ka 2005|Ford|Ka|hatchback|1997-2007|
Ford Ranger 2014|Ford|Ranger|pickup|2012-2015|
Ford Ranger 2018|Ford|Ranger|pickup|2016-2022|
Ford Ranger 2024|Ford|Ranger|pickup|2023-2026|
Honda Fit 2011|Honda|Fit|hatchback|2009-2014|
Honda HR-V 2019|Honda|HR-V|suv|2015-2021|
Jeep Renegade 2018|Jeep|Renegade|suv|2015-2026|
Jeep Compass 2018|Jeep|Compass|suv|2017-2021|
Nissan Frontier 2018|Nissan|Frontier|pickup|2016-2026|
Nissan Kicks 2019|Nissan|Kicks|suv|2016-2021|
Peugeot 2008 2016|Peugeot|2008|suv|2016-2023|
Peugeot 206 2005|Peugeot|206|hatchback|1999-2012|
Peugeot 208 2015|Peugeot|208|hatchback|2016-2019|
Peugeot 208 2022|Peugeot|208|hatchback|2020-2026|
Peugeot 308 2012|Peugeot|308|hatchback|2012-2021|
Peugeot Partner 2005|Peugeot|Partner|utilitario|2003-2021|
Peugeot 307 2006|Peugeot|307|hatchback|2006-2012|
Peugeot 408 2012|Peugeot|408|sedan|2010-2014|
Renault Clio 2004|Renault|Clio|hatchback|2001-2012|
Renault Duster 2014|Renault|Duster|suv|2015-2020|con logo de Dacia
Renault Duster 2020|Renault|Duster|suv|2021-2026|con logo de Dacia
Renault Kangoo 2006|Renault|Kangoo|utilitario|2003-2017|
Renault Kangoo 2018|Renault|Kangoo|utilitario|2018-2026|con logo de Dacia
Renault Kwid 2018|Renault|Kwid|hatchback|2017-2022|
Renault Logan 2015|Renault|Logan|sedan|2014-2026|con logo de Dacia
Renault Sandero 2010|Renault|Sandero|hatchback|2008-2014|con logo de Dacia
Renault Sandero 2018|Renault|Sandero|hatchback|2015-2026|
Renault Megane 2006|Renault|Mégane|hatchback|2005-2011|
Toyota Corolla 2006|Toyota|Corolla|sedan|2003-2007|
Toyota Corolla 2010|Toyota|Corolla|sedan|2008-2013|
Toyota Corolla 2016|Toyota|Corolla|sedan|2014-2019|
Toyota Corolla 2021|Toyota|Corolla|sedan|2020-2026|
Toyota Corolla Cross 2022|Toyota|Corolla Cross|suv|2021-2026|
Toyota Etios 2015|Toyota|Etios|sedan|2013-2023|
Toyota Hilux 2006|Toyota|Hilux|pickup|2005-2011|
Toyota Hilux 2010|Toyota|Hilux|pickup|2012-2015|
Toyota Hilux 2018|Toyota|Hilux|pickup|2016-2020|
Toyota Hilux 2022|Toyota|Hilux|pickup|2021-2026|
Toyota SW4 2018|Toyota|SW4|suv|2016-2020|
BMW Serie 1 2008|BMW|Serie 1|hatchback|2004-2011|
BMW Serie 3 2014|BMW|Serie 3|sedan|2012-2018|
BMW X1 2012|BMW|X1|suv|2009-2015|""".split('\n'):
    q=l.split('|'); ES[_id(q[0])]=q[1:]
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

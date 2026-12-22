# Qué imagen de Carimagery le toca a cada modelo y año. Años aproximados, según lo que se vendió en Argentina.
MALAS={'Renault Clio Mio 2014','Peugeot 207 2010','Ford Ka 2016','Ford F-100 2005','Chevrolet Corsa Classic 2007','Ford Focus 2014','Citroën C3 2015'}  # la C3 2015 trae un halo claro en la sombra
_R='''Volkswagen|Gol|2005-2016:2007;0:2007;2017-hoy:Gol Trend 2020
Volkswagen|Gol Trend|2008-2012:2010;2013-2016:2015;2017-hoy:2020;0:2015
Volkswagen|Amarok|2010-2016:2014;2017-2023:2019;0:2014
Volkswagen|Suran|2005-2009:2008;2010-hoy:2015;0:2015
Volkswagen|Fox|*:2008
Volkswagen|Saveiro|2014-2016:2015
Volkswagen|Vento|2005-2010:2008;2011-2018:2014;0:2014
Volkswagen|Polo/hatchback|2018-hoy:2020;0:2020
Volkswagen|Voyage|*:2012
Volkswagen|Taos|*:2022
Chevrolet|Classic|2010-hoy:2013;0:2013
Chevrolet|Corsa/hatchback|*:2008
Chevrolet|Cruze/sedan|2009-2015:2012;2016-hoy:2018;0:2018
Chevrolet|Onix|2012-2019:2017;0:2017
Chevrolet|Onix Plus|*:Onix 2021
Chevrolet|Prisma|*:2015
Chevrolet|S10|2005-2011:2008;2012-2023:2015;0:2015
Chevrolet|Spin|*:2015
Chevrolet|Tracker|2013-2019:2015;2020-hoy:2021;0:2021
Citroën|Berlingo|*:2006
Citroën|C3|2005-2011:2008
Fiat|Cronos|*:2021
Fiat|Palio|2005-2011:2008;2012-hoy:2014;0:2008
Fiat|Siena|2005-2012:2008;2013-hoy:Grand Siena 2014;0:2008
Fiat|Strada|2013-2020:2018;2021-hoy:2022;0:2022
Fiat|Toro|*:2018
Fiat|Uno|2005-2010:2008;2011-hoy:2014;0:2014
Ford|EcoSport|2005-2012:2008;2013-2017:2015;2018-hoy:2020;0:2015
Ford|Fiesta/hatchback|2005-2010:2004;2011-hoy:2012;0:2012
Ford|Focus/hatchback|2005-2008:2003;2009-2013:2010;2014-hoy:2017;0:2010
Ford|Ka/hatchback|2005-2007:2005
Ford|Ranger|2012-2015:2014;2016-2022:2018;2023-hoy:2024;0:2018
Honda|Fit|*:2011
Honda|HR-V|2015-2021:2019;0:2019
Jeep|Renegade|*:2018
Jeep|Compass|*:2018
Nissan|Frontier|2016-hoy:2018;0:2018
Nissan|Kicks|*:2019
Peugeot|2008|2013-2023:2016;0:2016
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
Toyota|SW4|2016-hoy:2018;0:2018'''
import re,unicodedata
def _id(n): return 'ci-'+re.sub('[^a-z0-9]+','-',unicodedata.normalize('NFD',n).encode('ascii','ignore').decode().lower()).strip('-')
_o=[]
for l in _R.split('\n'):
    ma,mo,r=l.split('|'); mo,_,ca=mo.partition('/')
    for q in r.split(';'):
        a,v=q.split(':'); _o.append('|'.join([ma,mo,a,ca or '*',_id(ma+' '+(v if re.search('[A-Za-z]',v) else mo+' '+v))]))
REGLAS='\n'.join(_o)

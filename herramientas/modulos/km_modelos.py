#!/usr/bin/env python3
"""Arma app/datos/km-modelos.tsv: en qué modelos se van a poder comparar los km, para decirlo antes de ir a ver el auto.

Uso: python3 -I km_modelos.py <carpeta con los repositorios de OBDb, uno por carpeta g_Marca-Modelo>

De cada modelo y año de OBDb se mira qué computadoras dieron los km en un auto real (los «confirmados» de kilometros.tsv y la
respuesta 01A6 de la norma) y a cuáles se les preguntó y no contestaron. Comparar se puede solo si contestó alguna que no sea el tablero.
BLOQUES dice qué auto de acá es cuál de OBDb, y en qué años: es lo único hecho a mano. Si el de acá es otro auto con el mismo nombre
(Yaris, Clio, Captur, Trailblazer, S10, Frontier de Estados Unidos), no va: la app dice que no se sabe.
Necesita pyyaml.
"""
import collections, glob, io, json, os, re, sys
import yaml
AQUI = os.path.dirname(os.path.abspath(__file__)); DATOS = os.path.join(AQUI, '..', '..', 'app', 'datos')
CARGAR = getattr(yaml, 'CSafeLoader', yaml.SafeLoader)
HOY = 0
# marca, modelo, desde, hasta (0: sigue), carpetas de OBDb, y a veces: años de OBDb que son ese auto, y quién contestó si se llama distinto
BLOQUES = [
 ('Audi','A1',2011,2018,'Audi-A1'), ('Audi','A1',2019,HOY,'Audi-A1'),
 ('Audi','A3',2004,2012,'Audi-A3'), ('Audi','A3',2013,2020,'Audi-A3'), ('Audi','A3',2021,HOY,'Audi-A3'),
 ('Audi','A4',2008,2015,'Audi-A4'), ('Audi','A4',2016,HOY,'Audi-A4'),
 ('Audi','A5',2008,2016,'Audi-A5'), ('Audi','A5',2017,HOY,'Audi-A5'),
 ('Audi','A6',2005,2010,'Audi-A6'), ('Audi','A6',2011,2018,'Audi-A6'), ('Audi','A6',2019,HOY,'Audi-A6'),
 ('Audi','Q2',2017,HOY,'Audi-Q2'), ('Audi','Q3',2012,2018,'Audi-Q3'), ('Audi','Q3',2019,HOY,'Audi-Q3'),
 ('Audi','Q5',2009,2017,'Audi-Q5'), ('Audi','Q5',2018,HOY,'Audi-Q5'),
 ('Audi','Q7',2006,2014,'Audi-Q7'), ('Audi','Q7',2015,HOY,'Audi-Q7'),
 ('Audi','TT',2007,2014,'Audi-TT'), ('Audi','TT',2015,HOY,'Audi-TT'),
 ('BMW','Serie 1',2005,2011,'BMW-1-Series'), ('BMW','Serie 1',2012,2019,'BMW-1-Series'), ('BMW','Serie 1',2020,HOY,'BMW-1-Series'),
 ('BMW','Serie 2',2014,HOY,'BMW-2-Series'),
 ('BMW','Serie 3',2005,2011,'BMW-3-Series'), ('BMW','Serie 3',2012,2018,'BMW-3-Series'), ('BMW','Serie 3',2019,HOY,'BMW-3-Series'),
 ('BMW','Serie 5',2004,2010,'BMW-5-Series'), ('BMW','Serie 5',2011,2016,'BMW-5-Series'), ('BMW','Serie 5',2017,HOY,'BMW-5-Series'),
 ('BMW','X1',2010,2015,'BMW-X1'), ('BMW','X1',2016,HOY,'BMW-X1'),
 ('BMW','X3',2004,2010,'BMW-X3'), ('BMW','X3',2011,2017,'BMW-X3'), ('BMW','X3',2018,HOY,'BMW-X3'),
 ('BMW','X5',2007,2010,'BMW-X5'), ('BMW','X5',2011,2013,'BMW-X5'), ('BMW','X5',2014,HOY,'BMW-X5'),
 ('BMW','X6',2014,HOY,'BMW-X6'),
 ('Chery','Tiggo 8',2021,HOY,'Chery-Tiggo-8'),
 ('Chevrolet','Equinox',2018,HOY,'Chevrolet-Equinox'),
 ('Dodge','Journey',2009,2019,'Dodge-Journey'),
 ('Fiat','500X',2015,2022,'Fiat-500X'), ('Fiat','Fastback',2023,HOY,'Fiat-Fastback'),
 ('Ford','Bronco Sport',2021,HOY,'Ford-Bronco-Sport'), ('Ford','EcoSport',2013,2021,'Ford-EcoSport'),
 ('Ford','F-150',2009,2014,'Ford-F-150'), ('Ford','F-150',2015,2020,'Ford-F-150'), ('Ford','F-150',2021,HOY,'Ford-F-150'),
 ('Ford','Fiesta',2003,2010,'Ford-Fiesta'), ('Ford','Fiesta',2011,2019,'Ford-Fiesta'),
 ('Ford','Focus',2008,2012,'Ford-Focus','2006-2011'), ('Ford','Focus',2013,2019,'Ford-Focus','2012-2018'),
 ('Ford','Kuga',2010,2012,'Ford-Kuga'), ('Ford','Kuga',2013,2019,'Ford-Kuga'), ('Ford','Kuga',2020,HOY,'Ford-Kuga'),
 ('Ford','Maverick',2022,HOY,'Ford-Maverick'), ('Ford','Mondeo',2007,2014,'Ford-Mondeo'), ('Ford','Mondeo',2015,2021,'Ford-Mondeo'),
 ('Ford','Mustang',2015,HOY,'Ford-Mustang'), ('Ford','Ranger',2019,2022,'Ford-Ranger'), ('Ford','Ranger',2023,HOY,'Ford-Ranger'),
 ('Ford','S-Max',2007,2014,'Ford-S-Max'), ('Ford','S-Max',2015,HOY,'Ford-S-Max'),
 ('Ford','Territory',2020,2024,'Ford-Territory'), ('Ford','Territory',2025,HOY,'Ford-Territory'), ('Ford','Transit',2014,HOY,'Ford-Transit'),
 ('Honda','Accord',2003,2012,'Honda-Accord'), ('Honda','Accord',2013,2017,'Honda-Accord'), ('Honda','Accord',2018,HOY,'Honda-Accord'),
 ('Honda','CR-V',2007,2016,'Honda-CR-V'), ('Honda','CR-V',2017,HOY,'Honda-CR-V'),
 ('Honda','City',2014,2021,'Honda-City'), ('Honda','City',2022,HOY,'Honda-City'),
 ('Honda','Civic',2006,2011,'Honda-Civic'), ('Honda','Civic',2012,2015,'Honda-Civic'), ('Honda','Civic',2016,HOY,'Honda-Civic'),
 ('Honda','Fit',2009,2014,'Honda-Fit'), ('Honda','Fit',2015,2020,'Honda-Fit'),
 ('Honda','HR-V',2015,2021,'Honda-HR-V'), ('Honda','HR-V',2022,HOY,'Honda-HR-V'), ('Honda','ZR-V',2023,HOY,'Honda-ZR-V'),
 ('Hyundai','Accent',2006,2017,'Hyundai-Accent'), ('Hyundai','Elantra',2009,2015,'Hyundai-Elantra'), ('Hyundai','Elantra',2016,2020,'Hyundai-Elantra'), ('Hyundai','Elantra',2021,HOY,'Hyundai-Elantra'),
 ('Hyundai','Santa Fe',2011,2018,'Hyundai-Santa-Fe'), ('Hyundai','Santa Fe',2019,HOY,'Hyundai-Santa-Fe'),
 ('Hyundai','Tucson',2016,2020,'Hyundai-Tucson'), ('Hyundai','Tucson',2021,HOY,'Hyundai-Tucson'),
 ('Hyundai','Veloster',2011,2017,'Hyundai-Veloster'), ('Hyundai','i10',2020,HOY,'Hyundai-i10'),
 ('Hyundai','i30',2008,2016,'Hyundai-i30'), ('Hyundai','i30',2017,HOY,'Hyundai-i30'),
 ('Jeep','Commander',2022,HOY,'Jeep-Commander','2022-2099'), ('Jeep','Compass',2017,2018,'Jeep-Compass'), ('Jeep','Compass',2019,HOY,'Jeep-Compass'),
 ('Jeep','Grand Cherokee',2005,2010,'Jeep-Grand-Cherokee'), ('Jeep','Grand Cherokee',2011,HOY,'Jeep-Grand-Cherokee'),
 ('Jeep','Renegade',2020,HOY,'Jeep-Renegade'), ('Jeep','Wrangler',2005,2010,'Jeep-Wrangler'), ('Jeep','Wrangler',2011,HOY,'Jeep-Wrangler'),
 ('Kia','Carnival',2015,2020,'Kia-Carnival'), ('Kia','Carnival',2021,HOY,'Kia-Carnival'),
 ('Kia','Cerato',2005,2018,'Kia-Cerato'), ('Kia','Cerato',2019,HOY,'Kia-Cerato'),
 ('Kia','Picanto',2011,2016,'Kia-Picanto'), ('Kia','Picanto',2017,HOY,'Kia-Picanto'), ('Kia','Rio',2012,2017,'Kia-Rio'), ('Kia','Rio',2018,HOY,'Kia-Rio'),
 ('Kia','Seltos',2020,HOY,'Kia-Seltos'), ('Kia','Sorento',2010,2014,'Kia-Sorento'), ('Kia','Sorento',2021,HOY,'Kia-Sorento'),
 ('Kia','Soul',2009,2019,'Kia-Soul'), ('Kia','Soul',2020,HOY,'Kia-Soul'),
 ('Kia','Sportage',2005,2015,'Kia-Sportage'), ('Kia','Sportage',2016,2021,'Kia-Sportage'), ('Kia','Sportage',2022,HOY,'Kia-Sportage'),
 ('Mercedes-Benz','Clase C',2008,2014,'Mercedes-Benz-C-Class'), ('Mercedes-Benz','Clase C',2015,HOY,'Mercedes-Benz-C-Class'), ('Mercedes-Benz','Clase E',2017,HOY,'Mercedes-Benz-E-Class'),
 ('Mini','Cooper S',2006,2013,'Mini-Cooper'), ('Mini','Cooper S',2014,HOY,'Mini-Cooper'), ('Mini','Countryman',2011,2016,'Mini-Countryman'), ('Mini','Countryman',2017,HOY,'Mini-Countryman'),
 ('Mitsubishi','L200',2016,2023,'@Triton:2018',None,'Triton (es la misma camioneta)'), ('Mitsubishi','Lancer',2008,2019,'Mitsubishi-Lancer'), ('Mitsubishi','Outlander',2013,2021,'Mitsubishi-Outlander'), ('Mitsubishi','Outlander',2022,HOY,'Mitsubishi-Outlander'),
 ('Nissan','Frontier',2005,2016,'Nissan-Frontier'), ('Nissan','Frontier',2017,HOY,'Nissan-Navara',None,'Navara (es la misma camioneta)'),
 ('Nissan','Kicks',2017,HOY,'Nissan-Kicks'), ('Nissan','Murano',2009,2014,'Nissan-Murano'), ('Nissan','Murano',2015,HOY,'Nissan-Murano'),
 ('Nissan','Sentra',2013,2019,'Nissan-Sentra'), ('Nissan','Sentra',2020,HOY,'Nissan-Sentra'), ('Nissan','Versa',2012,2019,'Nissan-Versa'), ('Nissan','Versa',2020,HOY,'Nissan-Versa'),
 ('Nissan','X-Trail',2015,2021,'Nissan-X-Trail'), ('Nissan','X-Trail',2022,HOY,'Nissan-X-Trail'),
 ('Peugeot','208',2020,HOY,'Peugeot-208'), ('Peugeot','2008',2024,HOY,'Peugeot-2008','2020-2099'), ('Peugeot','3008',2017,HOY,'Peugeot-3008'),
 ('Peugeot','508',2011,2018,'Peugeot-508'), ('Peugeot','508',2019,HOY,'Peugeot-508'),
 ('Ram','1500',2013,2018,'Ram-1500'), ('Ram','1500',2019,HOY,'Ram-1500'), ('Ram','2500',2014,2018,'Ram-2500'), ('Ram','2500',2019,HOY,'Ram-2500'),
 ('Renault','Alaskan',2020,HOY,'Nissan-Navara',None,'Nissan Navara (es la misma camioneta)'), ('Renault','Koleos',2025,HOY,'Renault-Koleos'),
 ('Renault','Kangoo',2018,HOY,'Dacia-Dokker','2013-2020','Dacia Dokker (es el mismo auto)'),
 ('Renault','Mégane',2003,2009,'Renault-Megane'), ('Renault','Mégane',2010,2016,'Renault-Megane'), ('Renault','Mégane',2017,HOY,'Renault-Megane'),
 ('Renault','Sandero',2014,HOY,'Dacia-Sandero','2014-2020'), ('Renault','Stepway',2014,HOY,'Dacia-Sandero','2014-2020','Sandero (es la misma familia)'), ('Renault','Logan',2014,HOY,'Dacia-Sandero','2014-2020','Sandero (es la misma familia)'),
 ('Seat','Ibiza',2008,2017,'Seat-Ibiza'),
 ('Subaru','Forester',2003,2013,'Subaru-Forester'), ('Subaru','Forester',2014,HOY,'Subaru-Forester'), ('Subaru','Impreza',2002,2014,'Subaru-Impreza'), ('Subaru','Impreza',2017,HOY,'Subaru-Impreza'),
 ('Toyota','C-HR',2018,HOY,'Toyota-C-HR'), ('Toyota','Corolla',2009,2013,'Toyota-Corolla'), ('Toyota','Corolla',2014,2019,'Toyota-Corolla'), ('Toyota','Corolla',2020,HOY,'Toyota-Corolla'),
 ('Toyota','Corolla Cross',2021,HOY,'Toyota-Corolla-Cross'), ('Toyota','Hilux',2005,2015,'Toyota-Hilux'), ('Toyota','Hilux',2016,HOY,'Toyota-Hilux'),
 ('Toyota','Land Cruiser Prado',2010,2023,'Toyota-Land-Cruiser-Prado'), ('Toyota','Prius',2010,2015,'Toyota-Prius'), ('Toyota','Prius',2016,HOY,'Toyota-Prius'),
 ('Toyota','RAV4',2006,2012,'Toyota-RAV4'), ('Toyota','RAV4',2013,2018,'Toyota-RAV4'), ('Toyota','RAV4',2019,HOY,'Toyota-RAV4'),
 ('Toyota','SW4',2016,HOY,'Toyota-Fortuner',None,'Fortuner (es la SW4)'),
 ('Volkswagen','Amarok',2010,HOY,'Volkswagen-Amarok','2010-2022'), ('Volkswagen','Golf',1999,2008,'Volkswagen-Golf'), ('Volkswagen','Golf',2009,2013,'Volkswagen-Golf','2009-2011'), ('Volkswagen','Golf',2014,HOY,'Volkswagen-Golf'),
 ('Volkswagen','Nivus',2020,HOY,'Volkswagen-Nivus'), ('Volkswagen','Passat',2006,2010,'Volkswagen-Passat'), ('Volkswagen','Passat',2011,2014,'Volkswagen-Passat'), ('Volkswagen','Passat',2015,HOY,'Volkswagen-Passat'),
 ('Volkswagen','Polo',2018,HOY,'Volkswagen-Polo'), ('Volkswagen','T-Cross',2019,HOY,'Volkswagen-T-Cross'), ('Volkswagen','Taos',2021,HOY,'Volkswagen-Taos'),
 ('Volkswagen','Tiguan',2008,2016,'Volkswagen-Tiguan','2008-2015'), ('Volkswagen','Tiguan',2017,HOY,'Volkswagen-Tiguan'), ('Volkswagen','Touareg',2019,HOY,'Volkswagen-Touareg'),
 ('Volkswagen','up!',2014,2020,'Volkswagen-Up','2013-2020'), ('Volkswagen','Vento',2006,2010,'Volkswagen-Jetta',None,'Jetta (es el Vento)'), ('Volkswagen','Vento',2011,2018,'Volkswagen-Jetta',None,'Jetta (es el Vento)'), ('Volkswagen','Vento',2019,HOY,'Volkswagen-Jetta',None,'Jetta (es el Vento)'),
 ('Volkswagen','Virtus',2018,HOY,'Volkswagen-Virtus'), ('Volkswagen','The Beetle',2012,2017,'Volkswagen-Beetle'),
 ('Volvo','XC60',2018,HOY,'Volvo-XC60'),
]
# Los que no salen de OBDb: estado, quién lo dice y de dónde sale
CABLE = 'El tablero usa una línea del enchufe a la que el vLinker FS USB no llega.'
PSA = 'https://github.com/prototux/PSA-RE'
A_MANO = [(m, x, d, h, 'no', CABLE, PSA) for m, x, d, h in (
  ('Peugeot','206',1999,2012), ('Peugeot','207',2008,2016), ('Peugeot','307',2001,2011), ('Peugeot','407',2004,2011), ('Peugeot','408',2010,2021), ('Peugeot','3008',2010,2016), ('Peugeot','Partner',1999,2019),
  ('Citroën','C3',2003,2020), ('Citroën','C4',2005,2014), ('Citroën','Berlingo',1999,2019), ('Citroën','Xsara Picasso',2000,2012), ('Citroën','C3 Picasso',2010,2016), ('Citroën','C3 Aircross',2010,2018))]
A_MANO += [
 ('Peugeot','308',2012,HOY,'mixto','El nacional, no: el tablero usa una línea del enchufe a la que el vLinker FS USB no llega. El 308 S y el nuevo, es probable que sí: contestaron de 2019, 2022 y 2024.', PSA + ' https://github.com/OBDb/Peugeot-308'),
 ('Peugeot','208',2013,2019,'tablero','En uno de 2016, leído con esta app, los km que pasan por la red son los del tablero. En las otras computadoras no aparecieron.','aprendido/autos/peugeot-208-2016-1.5-nafta'),
 ('Fiat','Palio',2012,2017,'tablero','En uno de 2017, leído con esta app, los km están en el tablero y en ninguna otra computadora.','aprendido/autos/fiat-palio-2017-1.4-nafta')]
NOMBRE = {'norma':'el motor','motor':'el motor','caja':'la caja automática','frenos':'los frenos','direccion':'la dirección','carroceria':'la carrocería','hibrido':'el sistema híbrido','bateriahibrida':'el sistema híbrido'}
SOLOTABLERO = {'tablero','tablero?','ultimouso'}
MAL = ('UNIT','ADAPT','WARN','SCR','LAST','OIL','RESET','DPF','TRIP','CHAIN','CLUTCH','REGEN','FAULT','OXYD','CATALY','INSTALL','SINCE','AVG','REMAIN','DISCONNECT','EVT','SENS','AUX','START','SERV','INSP','MAINT','BRAKE','STOP')

FAMILIA = {'Audi':'vw','Volkswagen':'vw','Seat':'vw','Kia':'hyundai','Hyundai':'hyundai','Jeep':'fiat','Ram':'fiat','Dodge':'fiat','Fiat':'fiat','Peugeot':'psa','Mini':'bmw','BMW':'bmw','Dacia':'renault'}

def tabla():
    lug = collections.defaultdict(lambda: collections.defaultdict(set)); de = collections.defaultdict(set)
    for l in io.open(os.path.join(DATOS, 'kilometros.tsv'), encoding='utf-8-sig'):
        p = l.rstrip('\n').split('\t')
        if l.startswith('#') or len(p) < 17: continue
        de[(p[0], p[4])].add(p[1])
        for m in p[15].split(';'):
            if ':' in m:
                a, b = m.rsplit(':', 1)
                for y in b.split(','): lug[a][y].add(p[1] + ('?' if p[13] == 'dudoso' else ''))
    return lug, de

def leer(f):
    try: return yaml.load(io.open(f, encoding='utf-8'), Loader=CARGAR) or {}
    except Exception: return {}

def autos(base, repo, lug, de):
    """año -> (computadoras que dieron los km, si se les preguntó a las que no son el tablero y no contestaron)"""
    g = os.path.join(base, 'g_' + repo); suelto = repo.split('-', 1)[1].replace('-', ' ')
    if repo.startswith('Mercedes-Benz-'): suelto = 'Benz ' + repo[len('Mercedes-Benz-'):].replace('-', ' ')
    fam = FAMILIA.get(repo.split('-')[0], repo.split('-')[0].lower())      # el mismo pedido quiere decir otra cosa en otra marca
    if not os.path.isdir(g): raise SystemExit('Falta ' + g)
    pide = {'01A6'}
    try: d = json.load(io.open(g + '/signalsets/v3/default.json', encoding='utf-8'))
    except Exception: d = {'commands': []}
    for c in d.get('commands', []):
        for s in c.get('signals', []):
            if s.get('suggestedMetric') == 'odometer' or ('ODO' in s.get('id', '') and not any(x in s['id'] for x in MAL)): pide.add(''.join(k + v for k, v in c['cmd'].items()))
    r = {}
    for c in glob.glob(g + '/tests/test_cases/*'):
        a = os.path.basename(c)
        if not a.isdigit(): continue
        L = set(lug.get(suelto, {}).get(a, set())) | (set(lug.get(suelto.lower(), {}).get(a, set())) if suelto == 'Up' else set())
        for f in glob.glob(c + '/commands/*.yaml'):
            for tc in leer(f).get('test_cases') or []:
                v = (tc.get('expected_values') or {}).get('ODO')
                if isinstance(v, (int, float)) and v > 300: L.add('norma')
        s = leer(c + '/command_support.yaml'); no = set()
        for l in (s.get('supported_commands_by_ecu') or {}).values():
            if int(a) >= 2017 and any(re.search(r'(:|,)ODO(,|$)', str(x)) for x in l or []): L.add('norma')
        for l in (s.get('unsupported_commands_by_ecu') or {}).values():
            for x in l or []: no.add(str(x).split(':')[0].split('|')[0].split('.')[-1])
        no = {x for x in no & pide if (fam, x) in de}
        todas = set().union(*[de[(fam, x)] for x in pide if (fam, x) in de] or [set()])
        nego = any(de[(fam, x)] - SOLOTABLERO for x in no) or (bool(no) and not (todas - SOLOTABLERO))
        r[int(a)] = (L, nego)
    return r

def main(base):
    lug, de = tabla(); filas = []; guardado = {}
    for b in BLOQUES:
        ma, mo, d, h, repo = b[:5]; anios = b[5] if len(b) > 5 else None; quien = b[6] if len(b) > 6 else ''
        if repo.startswith('@'): m, y = repo[1:].split(':'); datos = {int(y): (set(lug[m][y]), False)}; repo = 'Mitsubishi-Triton'
        else: datos = guardado.setdefault(repo, autos(base, repo, lug, de))
        a, z = [int(x) for x in anios.split('-')] if anios else (d, h or 2099)
        si, tab, no, com = [], [], [], set()
        for y in sorted(datos):
            if not a <= y <= z: continue
            L, nego = datos[y]; otras = {x for x in L if x in NOMBRE}
            if otras: si.append(y); com |= {NOMBRE[x] for x in otras}
            elif L & SOLOTABLERO: tab.append(y)
            elif nego: no.append(y)
        if not (si or tab or no): print('sin datos:', ma, mo, d, h); continue
        estado = ('aveces' if no else 'si') if si else 'tablero' if tab else 'no'
        orden = [x for x in ('el motor','la caja automática','los frenos','la carrocería','la dirección','el sistema híbrido') if x in com]
        filas.append([ma, mo, str(d), str(h), estado, ','.join(map(str, si)), ', '.join(orden[:-1]) + (' y ' if len(orden) > 1 else '') + orden[-1] if orden else '', ','.join(map(str, tab)), ','.join(map(str, no)), quien, '', 'https://github.com/OBDb/' + repo])
    for ma, mo, d, h, e, t, f in A_MANO: filas.append([ma, mo, str(d), str(h), e, '', '', '', '', '', t, f])
    filas.sort(key=lambda f: (f[0].lower(), f[1].lower(), int(f[2])))
    for x, y in zip(filas, filas[1:]):
        if x[:2] == y[:2] and (x[3] == '0' or int(x[3]) >= int(y[2])): raise SystemExit('Se pisan: ' + ' '.join(x[:4]) + ' / ' + ' '.join(y[:4]))
    c = ('# McKay CarScan - en qué modelos se pueden comparar los km. Armado con herramientas/modulos/km_modelos.py (no editar a mano).\n'
         '# Origen: OBDb (https://github.com/OBDb), respuestas de autos reales. Licencia de ESTE archivo: CC BY-SA 4.0. Cambios: se eligieron los que se vendieron acá.\n'
         '# estado: si (contestó otra computadora además del tablero), aveces (unos sí y otros no), tablero (solo el tablero: no hay con qué comparar), no, mixto (lo explica el texto). Hasta 0: sigue. El modelo que no está: no se sabe.\n'
         '# marca\tmodelo\tdesde\thasta\testado\tcontestaron\tcuáles\tsolo el tablero\tno contestaron\tquién contestó, si se llama distinto\ttexto\tfuente\n')
    io.open(os.path.join(DATOS, 'km-modelos.tsv'), 'w', encoding='utf-8', newline='\n').write(c + '\n'.join('\t'.join(f) for f in filas) + '\n')
    print(len(filas), collections.Counter(f[4] for f in filas))

if __name__ == '__main__': main(sys.argv[1])

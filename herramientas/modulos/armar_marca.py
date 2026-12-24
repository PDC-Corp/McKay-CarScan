#!/usr/bin/env python3
"""MCKAY CARSCAN - arma app/datos/codigos-marca.tsv: códigos propios de cada marca que pasaron el filtro.

Un código entra solo si dos fuentes independientes dicen lo mismo:
  a) dos boletines distintos de la propia marca (los que las marcas presentan ante la NHTSA de EE.UU.), o uno y un documento OBD de GM; o
  b) un boletín o documento de la marca y, aparte, la lista de dtc-database con el mismo significado.
Quedan afuera los que cambian de significado según el modelo (variants.csv) o que se leyeron para un solo modelo (scopes.csv).

Los significados salen de Caruspex (github.com/SenseiIssei/Caruspex, MIT), que los tomó de los boletines (datos públicos de EE.UU.).
Los textos en español son los de Caruspex.  Uso: python3 -I armar_marca.py <Caruspex> <dtc-database>
"""
import collections, glob, json, os, re, sqlite3, sys
sys.path.insert(0, os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
from castellano import criollo
RAIZ = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
car, dtc = sys.argv[1], sys.argv[2]
FAM = {'VAG': 'vw', 'FORD': 'ford', 'TOYOTA': 'toyota', 'GM': 'gm', 'NISSAN': 'nissan', 'HONDA': 'honda', 'FIAT': 'fiat', 'CHRYSLER': 'fca', 'HYUNDAI': 'hyundai', 'MITSUBISHI': 'mitsubishi', 'MERCEDES': 'mercedes'}
OTRA = {'vw': ['VOLKSWAGEN', 'AUDI'], 'ford': ['FORD'], 'toyota': ['TOYOTA'], 'gm': ['GM', 'CHEVY', 'CHEVROLET'], 'nissan': ['NISSAN'], 'honda': ['HONDA'], 'fca': ['DODGE', 'CHRYSLER', 'JEEP'], 'hyundai': ['HYUNDAI', 'KIA'], 'mitsubishi': ['MITSUBISHI'], 'mercedes': ['MERCEDES']}

en2id = {}
for f in glob.glob(car + '/translations/source/core_*.json'):
    for e in json.load(open(f, encoding='utf-8')):
        en2id.setdefault(e['en'], e['id'])
es = {}
for f in glob.glob(car + '/translations/es/core_*.json'):
    es.update({k: v for k, v in json.load(open(f, encoding='utf-8')).items() if isinstance(v, str)})
def trad(en): return es.get(en2id.get(en, ''), None)

con = sqlite3.connect([f for f in glob.glob(dtc + '/**/*.db', recursive=True)][0])
tabla = [r[0] for r in con.execute("select name from sqlite_master where type='table'") if 'fts' not in r[0] and 'sqlite' not in r[0]]
W = collections.defaultdict(dict)
for t in tabla:
    col = [c[1] for c in con.execute('pragma table_info(%s)' % t)]
    if 'code' in col and 'description' in col and 'manufacturer' in col:
        for c, m, d in con.execute('select code,manufacturer,description from ' + t): W[(m or '').upper()][c.upper()] = d
GEN = W.get('GENERIC', {})

SIN = {'control': '', 'circuit': '', 'malfunction': '', 'fault': '', 'the': '', 'of': '', 'a': '', 'to': '', 'performance': '', 'signal': '', 'system': '', 'is': '',
       'ect': 'enginecoolanttemperature', 'iat': 'intakeairtemperature', 'tp': 'throttleposition', 'map': 'manifoldabsolutepressure', 'maf': 'massairflow', 'cmp': 'camshaftposition', 'ckp': 'crankshaftposition', 'ho2s': 'oxygensensor', 'o2': 'oxygen', 'tft': 'transmissionfluidtemperature', 'vss': 'vehiclespeedsensor', 'evap': 'evap', 'pcm': 'controlmodule', 'ecm': 'controlmodule'}
def pal(s):
    r = set()
    for w in re.findall(r'[a-z0-9]+', s.lower().replace('%1', '')):
        w = SIN.get(w, w)
        if w: r.add(w[:-1] if len(w) > 4 and w.endswith('s') else w)
    return r
def igual(x, y):
    a, b = pal(x), pal(y)
    # las palabras que cambian el sentido tienen que estar en los dos o en ninguno
    for w in ('left', 'right', 'front', 'rear', 'low', 'high', 'lean', 'rich', 'open', 'short', 'intake', 'exhaust', 'driver', 'passenger', '1', '2', '3', '4', '5', '6', '7', '8'):
        if (w in a) != (w in b): return False
    return bool(a and b) and len(a & b) / min(len(a), len(b)) >= .75

fuera = collections.Counter(); sale = []; variantes = set(); alcance = []
for l in open(car + '/tools/dtc/variants.csv', encoding='utf-8'):
    if not l.startswith('#') and l.strip(): p = l.split(';'); variantes.add((p[0], p[1]))
for l in open(car + '/tools/dtc/scopes.csv', encoding='utf-8'):
    if not l.startswith('#') and l.strip(): p = l.split(';'); alcance.append((p[0], p[1], p[2]))
GRAV = {'critical': 'problema', 'high': 'problema', 'medium': 'atencion', 'low': 'atencion', 'info': 'info'}
import csv
for p in csv.reader([l for l in open(car + '/tools/dtc/brand_codes.csv', encoding='utf-8') if l.strip() and not l.startswith('#')], delimiter=';'):
    fam, cod, parte, args, falla, forma, sev, sis, _, tier, fuente = p
    if fam not in FAM: fuera['otra marca'] += 1; continue
    if (fam, cod) in variantes: fuera['cambia según el modelo'] += 1; continue
    if any(f == fam and a <= cod <= b for f, a, b in alcance): fuera['leído para un solo modelo'] += 1; continue
    if cod in GEN: fuera['es de la norma'] += 1; continue
    a = args.split(',') if args else []
    def poner(s):
        for i, x in enumerate(a): s = s.replace('%' + str(i + 1), x.strip())
        return s
    en = poner(parte) + (' ' + falla if falla else '')
    n = 'marca'
    if tier != 'confirmed':
        otras = [W[m][cod] for m in OTRA.get(FAM[fam], []) if cod in W.get(m, {})]
        if not any(igual(en, o) for o in otras): fuera['una sola fuente'] += 1; continue
        n = 'marca+lista'
    t, f2 = trad(parte), trad(falla) if falla else ''
    if t is None or f2 is None: fuera['sin traducción'] += 1; continue
    t = poner(t); t = t[0].upper() + t[1:]
    if '%' in t: fuera['texto incompleto'] += 1; continue
    tit = (f2[0].upper() + f2[1:] + ': ' + t) if forma == ':' and f2 else t + (' - ' + f2 if f2 else '')
    for a1, b1 in (('aparcamiento', 'estacionamiento'), ('luz de carretera', 'luz alta'), ('luz de cruce', 'luz baja'), ('ordenador', 'computadora'), ('neumático', 'cubierta'), ('bombilla', 'lámpara'), ('maletero', 'baúl'), ('volante calefactable', 'volante calefaccionado'), ('Fallo', 'Falla'), ('fallo', 'falla'), ('un falla', 'una falla'), ('falla interno', 'falla interna'), ('Falla interno', 'Falla interna'), ('cubierta delantero', 'cubierta delantera'), ('cubierta trasero', 'cubierta trasera'), ('derecho del cubierta', 'derecho de la cubierta'), ('del cubierta', 'de la cubierta'), ('cubierta delantera derecho', 'cubierta delantera derecha'), ('cubierta delantera izquierdo', 'cubierta delantera izquierda'), ('cubierta trasera derecho', 'cubierta trasera derecha'), ('cubierta trasera izquierdo', 'cubierta trasera izquierda')): tit = tit.replace(a1, b1)
    tit = criollo(tit)
    sale.append((FAM[fam], cod, tit.replace('\t', ' '), GRAV[sev], 'probable', n, fuente.replace(',', ' '), en))
sale.sort()
with open(RAIZ + '/app/datos/codigos-marca.tsv', 'w', encoding='utf-8-sig', newline='\n') as o:
    o.write('# McKay CarScan - códigos propios de cada marca que confirmaron dos fuentes. Armado con herramientas/modulos/armar_marca.py (no editar a mano).\n')
    o.write('# marca: dos boletines o documentos distintos de la propia marca. marca+lista: uno de la marca y, aparte, una lista independiente que dice lo mismo.\n')
    o.write('# boletines: número en la NHTSA (static.nhtsa.gov/odi/tsbs) o documento OBD de GM. Son de autos vendidos en EE.UU.: por eso ninguno es "seguro".\n')
    o.write('# familia\tcodigo\ttitulo\tgravedad\tcerteza\tconfirmado\tboletines\n')
    for r in sale: o.write('\t'.join(r[:7]) + '\n')
print(len(sale), collections.Counter((r[0], r[5]) for r in sale), dict(fuera))
import random; random.seed(3)
for r in random.sample(sale, 28): print(r)

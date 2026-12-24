#!/usr/bin/env python3
"""MCKAY CARSCAN - arma app/datos/codigos-origen.tsv: con qué se confirmó el significado de cada código de la norma.

Los textos de codigos.tsv salen de OBDex (CC0). Acá se compara cada uno con otras dos listas hechas aparte:
Caruspex (MIT; las que marca "confirmed" las comparó además con documentos de las marcas) y dtc-database (MIT).
  3 = OBDex, y un documento de una marca que lo nombra con el mismo significado (o las dos listas)
  2 = OBDex y otra lista independiente dicen lo mismo
  1 = solo OBDex, o las otras lo escriben tan distinto que no se puede asegurar
Uso: python3 -I armar_origen.py <OBDex> <Caruspex> <dtc-database>
"""
import collections, glob, os, re, sqlite3, sys
import yaml
RAIZ = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
obdex, car, dtc = sys.argv[1:4]
O = {}
for f in glob.glob(obdex + '/data/generic/*.yaml'):
    for c in yaml.safe_load(open(f, encoding='utf-8')): O[c['code']] = c['title']['en']
gen = {}
for f in glob.glob(car + '/crates/caruspex-data/src/generated/dtc_generic_*.rs'):
    for c, en in re.findall(r'\br\("([PCBU][0-9A-F]{4})",\s*"(?:[^"\\]|\\.)*",\s*"((?:[^"\\]|\\.)*)"', open(f, encoding='utf-8').read()): gen[c] = en
tier = {}
for l in open(car + '/tools/dtc/extended.csv', encoding='utf-8'):
    if l.strip() and not l.startswith('#'): p = l.rstrip('\n').split(';'); tier[p[0]] = p[-1]
con = sqlite3.connect(glob.glob(dtc + '/**/*.db', recursive=True)[0]); W = {}
for (t,) in con.execute("select name from sqlite_master where type='table'").fetchall():
    col = [c[1] for c in con.execute('pragma table_info("%s")' % t)]
    if 'code' in col and 'description' in col and 'manufacturer' in col:
        for c, d in con.execute('select code,description from "%s" where upper(manufacturer)=\'GENERIC\'' % t): W[c.upper()] = d
IG = {'circuit', 'malfunction', 'fault', 'the', 'of', 'a', 'to', 'is', 'system', 'signal', 'or', 'and', 'in', 'detected', 'control', 'module', 'failure'}
CAMB = {'o2': 'oxygen', 'ho2s': 'oxygen', 'ect': 'coolant', 'iat': 'intake', 'evaporative': 'evap', 'emission': 'evap', 'lost': 'lost', 'transaxle': 'transmission', 'pedal': 'throttle', 'insufficient': 'low', 'lamp': 'lamp', 'light': 'lamp'}
def pal(s):
    r = set()
    for w in re.findall(r'[a-z0-9]+', s.lower()):
        w = CAMB.get(w, w); w = w[:-1] if len(w) > 4 and w.endswith('s') else w
        if w not in IG: r.add(w)
    return r
OPU = ('left', 'right', 'front', 'rear', 'low', 'high', 'lean', 'rich', 'open', 'short', 'intake', 'exhaust', 'driver', 'passenger') + tuple('123456789')
def igual(x, y):
    a, b = pal(x), pal(y)
    if any((w in a) != (w in b) for w in OPU): return False
    return bool(a and b) and len(a & b) / min(len(a), len(b)) >= .7
sale, n, malos = {}, collections.Counter(), []
for c, t in O.items():
    x = tier.get(c) == 'confirmed'; g = c in gen and igual(t, gen[c]); w = c in W and igual(t, W[c])
    v = 3 if x or (g and w) else 2 if g or w else 1
    sale[c] = v; n[v] += 1
    if v == 1 and c in W and not (pal(t) & pal(W[c])): malos.append((c, t, W[c], gen.get(c)))
with open(RAIZ + '/app/datos/codigos-origen.tsv', 'w', encoding='utf-8-sig', newline='\n') as o:
    o.write('# McKay CarScan - con qué se confirmó cada código de la norma. Armado con herramientas/modulos/armar_origen.py (no editar a mano).\n')
    o.write('# 3 = lo confirma un documento de una marca o dos listas más · 2 = lo confirma otra lista · 1 = una sola fuente\n')
    for v in (3, 2, 1): o.write('%d\t%s\n' % (v, ' '.join(sorted(c for c in sale if sale[c] == v))))
print(len(O), n, len(malos)); print(*malos[:40], sep='\n')

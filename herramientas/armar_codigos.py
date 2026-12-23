#!/usr/bin/env python3
"""MCKAY CARSCAN - arma app/datos/codigos.tsv y app/datos/detalle.tsv

Fuente: OBDex (https://github.com/foerbsnavi/OBDex), datos CC0 1.0 (dominio público).
Los títulos y las explicaciones se tradujeron al español (archivos en herramientas/traduccion/).

Uso: python3 herramientas/armar_codigos.py <carpeta de OBDex clonada>
"""
import glob
import json
import os
import re
import sys

import yaml

RAIZ = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
TRAD = os.path.join(RAIZ, 'herramientas', 'traduccion')
SALIDA = os.path.join(RAIZ, 'app', 'datos')

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from castellano import criollo  # noqa: E402

DIFICULTAD = {'easy': 'fácil', 'medium': 'media', 'hard': 'difícil', 'shop_only': 'de taller'}

GRAVE_TITULO = re.compile(r'misfire|over ?temperature|overheat|oil pressure|deployment|squib|pretensioner|'
                          r'brake|incorrect gear ratio|slip|low oil|coolant temperature.*(high|exceed)|'
                          r'fuel rail.*pressure.*too low|engine shutdown|loss of|limp', re.I)
GRAVE_COMPONENTE = ('airbag', 'seat_belt', 'restraint', 'brake', 'oil_pressure')


# Distribución fuera de punto, y caja sin presión o que patina: arreglos caros o que rompen el motor
GRAVES = ('P0016', 'P0017', 'P0018', 'P0019', 'P0741', 'P0868')


def gravedad(c):
    if c['code'] in GRAVES:
        return 'problema'
    titulo = c['title']['en']
    comps = ' '.join(c.get('affected_components', []))
    if GRAVE_TITULO.search(titulo) or any(x in comps for x in GRAVE_COMPONENTE):
        return 'problema'
    if c['category'] == 'body' and 'airbag' in titulo.lower():
        return 'problema'
    return 'atencion'


def limpio(s):
    return (s or '').replace('\t', ' ').replace('\r', ' ').replace('\n', ' ').replace('|', '/').strip()


def main():
    obdex = sys.argv[1]
    codigos = []
    for f in sorted(glob.glob(os.path.join(obdex, 'data', 'generic', '*.yaml'))):
        codigos += yaml.safe_load(open(f, encoding='utf-8'))

    titulos = {}
    for f in sorted(glob.glob(os.path.join(TRAD, 'titulos_*_es.tsv'))):
        for linea in open(f, encoding='utf-8'):
            p = linea.rstrip('\n').split('\t')
            if len(p) == 2:
                titulos[p[0]] = p[1]

    detalle = []
    for f in sorted(glob.glob(os.path.join(TRAD, 'detalle_es_*.json'))):
        detalle += json.load(open(f, encoding='utf-8'))

    os.makedirs(SALIDA, exist_ok=True)
    faltan = 0
    with open(os.path.join(SALIDA, 'codigos.tsv'), 'w', encoding='utf-8', newline='\n') as out:
        out.write('# McKay CarScan - códigos de falla genéricos (SAE J2012). Fuente: OBDex (CC0 1.0), traducido al español.\n')
        out.write('# codigo\ttitulo\tgravedad\tdificultad\tmodo_emergencia\n')
        for c in sorted(codigos, key=lambda x: x['code']):
            t = titulos.get(c['code'])
            if not t:
                faltan += 1
                t = c['title']['en']
            rep = c.get('repair') or {}
            flags = c.get('flags') or {}
            out.write('\t'.join([c['code'], criollo(limpio(t)), gravedad(c), DIFICULTAD.get(rep.get('difficulty'), ''),
                                 '1' if flags.get('limp_mode_possible') else '0']) + '\n')
    with open(os.path.join(SALIDA, 'detalle.tsv'), 'w', encoding='utf-8', newline='\n') as out:
        out.write('# codigo\tque_es\tcausas (separadas por |)\tsintomas (separados por |)\tdecile_al_mecanico\n')
        for d in detalle:
            out.write('\t'.join([d['code'], limpio(d['que_es']), '|'.join(limpio(x) for x in d['causas']),
                                 '|'.join(limpio(x) for x in d['sintomas']), limpio(d['decile_al_mecanico'])]) + '\n')
    print(f'{len(codigos)} códigos, {len(titulos)} títulos en español, {faltan} sin traducir, {len(detalle)} con explicación')


if __name__ == '__main__':
    main()

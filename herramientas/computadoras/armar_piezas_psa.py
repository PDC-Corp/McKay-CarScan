# Arma app/datos/psa-piezas.tsv: con el número de pieza de la computadora, de qué Peugeot o Citroën es, qué motor lleva y dónde cuenta los arranques.
# Uso: python3 armar_piezas_psa.py <PSA-RE>   (https://github.com/prototux/PSA-RE, Apache 2.0). Solo entran los autos que están en modelos.tsv y motores.tsv.
import sys,os,glob,re,collections,yaml
P=sys.argv[1]; R=os.path.abspath(os.path.join(os.path.dirname(__file__),'..','..'))
def tsv(n): return [l.rstrip('\r\n').split('\t') for l in open(os.path.join(R,'app','datos',n),encoding='utf-8-sig') if l.strip() and not l.startswith('#')]
nuestros=sorted({(x[0],x[1]) for x in tsv('motores.tsv') if x[0] in('Peugeot','Citroën')},key=lambda x:-len(x[1]))
otros={'berlingo first':'Berlingo','c-elysee':'C-Elysée','c4 spacetourer':'C4 Picasso','c4 l':'C4 Lounge','c4l':'C4 Lounge'}
def modelo(t):
    t=t.lower().strip(); m=re.match(r'(peugeot|citroen)\s+(.*)',t)
    if not m: return None
    marca='Peugeot' if m.group(1)=='peugeot' else 'Citroën'; resto=m.group(2)
    for k,v in otros.items():
        if resto.startswith(k): return marca+' '+v
    for a,b in nuestros:
        if a==marca and re.match(re.escape(b.lower())+r'(?![\w-])',resto): return a+' '+b
    return None
autos={}
for f in glob.glob(os.path.join(P,'cars','*.yml')):
    y=yaml.safe_load(open(f,encoding='utf-8')); s=set()
    for v in (y.get('codes') or {}).values():
        for t in (v if isinstance(v,list) else [v]):
            m=modelo(str(t))
            if m: s.add(m)
    autos[os.path.basename(f)[:-4]]=s
# Dónde cuenta las veces que arrancó: se saca de su propia tabla, no se supone
def arranques(d):
    for f in glob.glob(d+'/lids/*.yml'):
        y=yaml.safe_load(open(f,encoding='utf-8'))
        for a in y.get('alternatives') or [y]:
            v=(a.get('params') or {}).get('COUNTER_NUMBER_TIMES_ENGINE_HAS_BEEN_STARTED')
            if v:
                m=re.match(r'(\d+)\.7-(\d+)\.0$',v['bits']); return '21%s:%d:%d:%d'%(os.path.basename(f)[:-4],int(m.group(1))-1,int(m.group(2))-int(m.group(1))+1,a['length'])
    return ''
g=collections.defaultdict(set); TIPOS={'CMM':'motor','ABS':'frenos','DAE':'direccion','BVA':'caja'}
for f in sorted(glob.glob(os.path.join(P,'diag','*','*','*','ecu.yml'))):
    _,_,tipo,ecu,_=f[len(P):].strip('/').split('/')
    if tipo not in TIPOS: continue
    y=yaml.safe_load(open(f,encoding='utf-8')); d=os.path.dirname(f); arr=arranques(d) if tipo=='CMM' else ''
    for v in (y.get('variants') or {}).values():
        s=set()
        for c in v.get('cars') or []: s|=autos.get(str(c),set())
        if not s: continue
        for p in v.get('parts') or []:
            if tipo=='BVA' and len(str(p))<5: continue      # en la AL4 hay números de programa de dos letras: no son piezas
            g[(str(p),TIPOS[tipo])].add((ecu,'EC5' if ecu.endswith('_EC5') else '',arr,tuple(sorted(s))))
filas=collections.defaultdict(list); choca=0
for (p,tipo),l in g.items():
    if len({x[0] for x in l})>1: choca+=1; continue      # la misma pieza en dos computadoras distintas: no se usa
    e,m,a,_=next(iter(l)); s=set()
    for x in l: s|=set(x[3])
    filas[(tipo,e,m,a,';'.join(sorted(s)))].append(p)
with open(os.path.join(R,'app','datos','psa-piezas.tsv'),'w',encoding='utf-8-sig',newline='\n') as o:
    o.write('# McKay CarScan - número de pieza de la computadora en Peugeot y Citroën. Armado con herramientas/computadoras/armar_piezas_psa.py (no editar a mano).\n# Fuente: PSA-RE (Apache 2.0). arranques: pedido, desde qué byte, cuántos y largo de la respuesta.\n# tipo\tcomputadora\tmotor\tarranques\tautos\tpiezas\n')
    for k in sorted(filas): o.write('\t'.join(k)+'\t'+' '.join(sorted(filas[k]))+'\n')
print(len(filas),'renglones,',sum(map(len,filas.values())),'piezas,',choca,'repetidas en dos computadoras')

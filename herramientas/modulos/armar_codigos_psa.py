# McKay CarScan - Arma app/datos/codigos-psa.tsv: qué quiere decir cada código propio de Peugeot, Citroën y DS. Copyright (c) 2026 PDC. GPL-3.0.
# Uso: python3 armar_codigos_psa.py <PSA-RE>   (https://github.com/prototux/PSA-RE, Apache 2.0)
# El mismo número puede decir otra cosa en cada computadora. Por eso cada renglón lleva en cuáles vale:
#   - los nombres, las computadoras que lo dicen así. La app sabe cuál es por el número de pieza (psa-piezas.tsv).
#   - «*», cuando no se sabe qué computadora es: solo si dos listas o más lo tienen y todas dicen lo mismo.
# Los códigos que ya están en la norma no van. Lo que dice cada uno está dicho de nuevo en codigos_psa_reglas.py: no se copia ningún texto.
import sys,os,glob,re,collections,yaml
AQUI=os.path.dirname(os.path.abspath(__file__)); D=os.path.join(AQUI,'..','..','app','datos')
sys.path[:0]=[AQUI,os.path.join(AQUI,'..','piezas')]
from codigos_psa_reglas import decir
from armar_piezas import buscar,llano
TIPO={'CMM':'motor','BVA':'caja','ABS':'frenos','DAE':'direccion'}
SEÑALA=[(r'^(falla de comunicacion con)','red','computadora'),(r'^computadora del abs|^bloque del abs','abs','todo'),(r'^(motor de la |electrovalvula de la )?direccion asistida|^computadora de la direccion|^sensor de fuerza en el volante','direccion','todo'),
 (r'^caja\b|^computadora de la caja$|^electrovalvulas? .*de la caja|^actuador|^mecanismo de doble|^embrague \d de la caja','caja','todo'),(r'^computadora del motor(: (memoria|su parte|tension|convertidor|salida).*)?$','ecu','todo'),
 (r'^bateria','bateria','todo'),(r'^motor recalentado','refrigeracion','agua'),(r'^aceite del motor deteriorado','aceite','aceite'),(r'^bomba de aceite','aceite','bomba'),(r'^circuito de la egr','egr','*'),
 (r'^sistema de urea','scr','urea'),(r'^aire acondicionado','aire','compresor'),(r'^aditivo|^detonacion muy|^detonacion: paso|^red lin|^testigo','','')]
def señala(cod,tit):
    t=llano(tit)
    for e,p,q in SEÑALA:
        if re.search(e,t):
            solo={'B':('airbag','puerta','aire'),'C':('freno','abs','direccion'),'U':('red',)}.get(cod[0])
            return ('','') if not p or solo and p not in solo or cod[0]=='P' and p=='red' else (p,q)
    return buscar(cod,tit) or ('','')
def leer(raiz):
    r=collections.OrderedDict()                     # (tipo, computadora) -> {código: {lo que dice}}
    for f in sorted(glob.glob(os.path.join(raiz,'diag','AEE*','*','*','dtcs.yml'))):
        _,t,u,_=f[len(raiz):].strip('/').split('/')[1:]
        if t not in TIPO: continue
        y=yaml.load(open(f,encoding='utf-8'),Loader=getattr(yaml,'CSafeLoader',yaml.SafeLoader)) or {}; d=r.setdefault((TIPO[t],u),collections.OrderedDict())
        for c,x in y.items():
            c=str(c); n=x.get('display_name') or {}; s=(n.get('en') or n.get('fr') or '').strip()
            if re.match(r'[PCBU][0-9A-F]{4}(-[0-9A-F]{2})?$',c): d.setdefault(c[:5],set()).add(decir(TIPO[t],c,s) or ('',''))
    return r
def tsv(n): return [l.rstrip('\r\n').split('\t') for l in open(os.path.join(D,n),encoding='utf-8-sig') if l.strip() and not l.startswith('#')]
def junta(x): return x[0]+(': '+x[1] if x[1] else '')
if __name__=='__main__':
    norma={p[0] for p in tsv('codigos.tsv')}; acá={(p[0],p[1]) for p in tsv('psa-piezas.tsv')}
    todo=leer(sys.argv[1]); por=collections.defaultdict(dict)
    for (t,u),d in todo.items():
        for c,s in d.items():
            if c in norma: continue
            # dos variantes del mismo código en la misma computadora: lo que tengan en común
            if len(s)==1: x=next(iter(s))
            else: q={a for a,_ in s}; x=(next(iter(q)),'') if len(q)==1 else ('','')
            por[(t,c)][u]=x
    filas=[]; cuenta=collections.Counter()
    for (t,c),d in sorted(por.items()):
        g=collections.defaultdict(list)
        for u,x in d.items():
            if x[0] and (t,u) in acá: g[junta(x)].append(u)
        dicen=set(d.values()); todas=''
        if len(d)>1 and ('','') not in dicen:
            if len(dicen)==1: todas=junta(next(iter(dicen)))
            elif len({a for a,_ in dicen})==1: todas=next(iter(dicen))[0]
        if todas: g[todas].insert(0,'*')
        for k in sorted(g,key=lambda k:(-len(g[k]),k)):
            p,q=señala(c,k); filas.append([t,c,k,p+'|'+q if p else '',' '.join(g[k])]); cuenta['renglones']+=1
        if g: cuenta[t]+=1; cuenta['códigos']+=1
        if todas: cuenta['valen sin saber qué computadora es']+=1
    with open(os.path.join(D,'codigos-psa.tsv'),'w',encoding='utf-8-sig',newline='\n') as o:
        o.write('# McKay CarScan - códigos propios de Peugeot, Citroën y DS. Armado con herramientas/modulos/armar_codigos_psa.py (no editar a mano).\n# Los números salen de PSA-RE (Apache 2.0); lo que dice cada uno, con palabras nuestras. computadoras: en cuáles vale. «*»: también sin saber cuál es, porque todas las listas que lo tienen dicen lo mismo.\n# tipo\tcodigo\ttitulo\tpieza\tcomputadoras\n')
        for f in filas: o.write('\t'.join(f)+'\n')
    print(dict(cuenta),os.path.getsize(os.path.join(D,'codigos-psa.tsv'))//1024,'KB')

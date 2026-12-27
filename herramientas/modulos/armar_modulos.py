# Arma app/datos/computadoras.tsv, app/datos/kilometros.tsv, app/datos/fuentes.tsv y ci/datos/obdb-km.tsv
# Uso: python3 armar_modulos.py <carpeta con los repositorios bajados>   (ver LEEME.md)
# Regla: entra lo que contestó algún auto real grabado (OBDb u opendbc) o lo que está en la norma.
# Lo que solo aparece en otros programas entra como "dudoso". En los kilómetros eso pasa en muy pocos (la lista E, más abajo), y la app dice que falta confirmarlo.
# Lo que ya estaba confirmado no se pierde: si esta vez no se bajó ese modelo, queda el auto que se había anotado antes.
import sys,os,re,glob,json,collections,subprocess,yaml
B=sys.argv[1]; R=os.path.abspath(os.path.join(os.path.dirname(__file__),'..','..'))
FAM={'Volkswagen':'vw','Audi':'vw','SEAT':'vw','Skoda':'vw','Ford':'ford','Toyota':'toyota','Peugeot':'psa','Citroen':'psa','Renault':'renault','Dacia':'renault','Nissan':'nissan','Honda':'honda','Fiat':'fiat','Jeep':'fiat','Ram':'fiat','Dodge':'fiat','Chrysler':'fiat','Chevrolet':'gm','GMC':'gm','Hyundai':'hyundai','Kia':'hyundai','BMW':'bmw','MINI':'bmw','Mercedes':'mercedes','Subaru':'subaru','Mitsubishi':'mitsubishi','MG':'mg'}
def git(d,f): 
    try: return subprocess.check_output(['git','-C',os.path.join(B,d),'log','-1','--format='+f],text=True).strip()
    except Exception: return ''
Y=lambda f:yaml.load(open(f,encoding='utf-8'),Loader=yaml.CSafeLoader)

# ---- 1. Quién contestó en autos reales ------------------------------------------------------------------
obdb=collections.defaultdict(set)       # (familia,pide,contesta) -> {modelo año}
casos=[]                                # respuestas de km
MAL=('UNIT','ADAPT','WARN','SCR','LAST','OIL','RESET','DPF','TRIP','CHAIN','CLUTCH','REGEN','FAULT','OXYD','CATALY','INSTALL','SINCE','AVG','REMAIN','DISCONNECT')
# En BMW todo se pide a 6F1 y adentro va a quién: se escribe 6F1:60 (al tablero) y contesta 660:F1
def dirs(a,b,x=''):
    if len(a)==4 and a.startswith('DA'): return '18'+a+'F1','18DAF1'+a[2:]
    return (a+':'+x,b+':F1') if x else (a,b)
for f in sorted(glob.glob(B+'/g_*/tests/test_cases/*/commands/*.yaml')):
    p=f.split('/'); m=p[-6][2:]; mk=m.split('-')[0]; anio=p[-3]
    if mk not in FAM: continue
    n=os.path.basename(f).split('|')[0].replace('.yaml','').split('.')
    if len(n)<2: continue
    x=re.search(r'\|(?:.*,)?e=([0-9A-F]{2})[,.]',os.path.basename(f)); x=x[1] if x and n[0]=='6F1' else ''
    if 'c=14' in os.path.basename(f) and n[0]=='DA1A': n=['14DA1AF1','142AF11A',n[-1]]      # Chevrolet nuevas: números largos que empiezan con 14
    t=Y(f) or {}
    if len(n)==3 and re.fullmatch('[0-9A-F]{3,8}',n[0]) and any(tc.get('expected_values') for tc in t.get('test_cases') or []): obdb[(FAM[mk],)+dirs(n[0],n[1],x)].add(m+' '+anio)
    pide,contesta=dirs(n[0],n[1],x) if len(n)==3 else (n[0],'')
    cmd=n[-1]
    for tc in t.get('test_cases') or []:
        for k,v in (tc.get('expected_values') or {}).items():
            K=k.upper()
            if ('ODO' in K or 'MILEAGE' in K or 'TOT_DIST' in K) and not any(x in K for x in MAL) and isinstance(v,(int,float)): casos.append((FAM[mk],m,anio,pide,contesta,cmd,k,v,tc.get('response') or ''))
odbc=collections.defaultdict(set)
for f in glob.glob(B+'/opendbc/opendbc/car/*/fingerprints.py'):
    b=f.split('/')[-2]; fam={'volkswagen':'vw','chrysler':'fiat'}.get(b,b); auto=''
    for l in open(f):
        x=re.match(r'\s+CAR\.(\w+): \{',l); auto=x[1] if x else auto
        x=re.search(r'\(Ecu\.(\w+), 0x([0-9a-f]+), ',l)
        if x: odbc[(fam,x[2].upper())].add(auto)

# ---- 2. Computadoras que la app sabe buscar ---------------------------------------------------------------
# familia, tipo, pide, contesta, fuentes que la nombran además de las contadas
C=[
 ('ford','frenos','760','768',''),('ford','direccion','730','738',''),('ford','tablero','720','728',''),('ford','carroceria','726','72E',''),('ford','caja','7E1','7E9','iso15765'),('ford','airbag','737','73F','obd2-reader caruspex'),
 ('toyota','frenos','7B0','7B8',''),('toyota','direccion','7A1','7A9',''),('toyota','tablero','7C0','7C8',''),('toyota','caja','701','709',''),('toyota','airbag','780','788',''),
 ('vw','frenos','713','77D',''),('vw','direccion','712','77C',''),('vw','tablero','714','77E',''),('vw','caja','7E1','7E9','iso15765'),('vw','carroceria','70E','778',''),('vw','airbag','715','77F',''),
 ('nissan','frenos','740','760',''),('nissan','direccion','742','762',''),('nissan','tablero','743','763',''),('nissan','caja','7E1','7E9','iso15765'),('nissan','airbag','752','772','obd2-reader caruspex'),
 ('renault','frenos','740','760',''),('renault','direccion','742','762',''),('renault','tablero','743','763',''),('renault','carroceria','745','765',''),('renault','airbag','752','772','caruspex'),
 ('psa','frenos','6AD','68D','psa-diag'),('psa','motor','6A8','688','psa-diag'),('psa','direccion','6B5','695','psa-diag'),('psa','caja','6A9','689','psa-diag'),('psa','carroceria','752','652','psa-diag'),('psa','airbag','744','644','psa-diag'),
 ('honda','frenos','18DA28F1','18DAF128',''),('honda','direccion','18DA30F1','18DAF130',''),('honda','tablero','18DA60F1','18DAF160',''),('honda','caja','18DA1EF1','18DAF11E',''),('honda','airbag','18DA53F1','18DAF153',''),
 ('fiat','direccion','18DA30F1','18DAF130',''),('fiat','carroceria','18DA40F1','18DAF140',''),('fiat','caja','18DA18F1','18DAF118','iso15765'),('fiat','frenos','18DA28F1','18DAF128',''),
 ('gm','caja','7E2','7EA',''),
 ('hyundai','frenos','7D1','7D9',''),('hyundai','direccion','7D4','7DC',''),('hyundai','tablero','7C6','7CE',''),('hyundai','caja','7E1','7E9','iso15765'),('hyundai','carroceria','7A0','7A8',''),
 ('bmw','frenos','6F1:29','629:F1',''),('bmw','direccion','6F1:30','630:F1',''),('bmw','tablero','6F1:60','660:F1',''),('bmw','caja','6F1:18','618:F1',''),('bmw','carroceria','6F1:40','640:F1',''),
 ('subaru','frenos','7B0','7B8',''),('subaru','direccion','746','74E',''),
 ('mg','tablero','760','768',''),
 # Jeep, RAM y Dodge con números cortos: contestan 280 más abajo (opendbc, CHRYSLER_RX_OFFSET; OBDb lo muestra con 740 y 763)
 ('fiat','frenos','747','4C7',''),('fiat','direccion','75A','4DA',''),('fiat','tablero','742','4C2',''),
]
def tabla(n): 
    f=os.path.join(R,n); return [l.split('\t') for l in open(f,encoding='utf-8-sig').read().split('\n') if l and l[0]!='#'] if os.path.exists(f) else []
antes={tuple(x[:4]):x for x in tabla('app/datos/computadoras.tsv')}
filas=[]
for fam,tipo,p,c,otras in C:
    v=antes.get((fam,tipo,p,c)); a=max(len(obdb.get((fam,p,c),())),int(v[5]) if v else 0); o=max(len(odbc.get((fam,p),())),int(v[6]) if v else 0)
    cert='probable' if a+o>=3 else 'dudoso'
    fu=[x for x,n in (('obdb',a),('opendbc',o)) if n]+otras.split()
    assert fu,(fam,tipo)
    filas.append('\t'.join([fam,tipo,p,c,cert,str(a),str(o),' '.join(fu)]))
cab='# McKay CarScan - en qué dirección contesta cada computadora del auto, por marca. Armado con herramientas/modulos/armar_modulos.py (no editar a mano).\n# Solo se usan para LEER. autos_obdb y autos_opendbc: en cuántos modelos y años de autos reales grabados contestó ahí. Fuentes: fuentes.tsv.\n# familia\ttipo\tpide\tcontesta\tcerteza\tautos_obdb\tautos_opendbc\tfuentes\n'
def esc(n,t): open(os.path.join(R,n),'wb').write(t.encode('utf-8-sig'))
esc('app/datos/computadoras.tsv',cab+'\n'.join(filas)+'\n')

# ---- 3. Kilómetros ----------------------------------------------------------------------------------------
# familia, lugar, pide, contesta, pedido, desde (byte), largo (bytes), orden, multiplica, divide, unidad, falsos, nota
#   unidad: km = siempre km · tablero = la que use el tablero (millas en autos de Estados Unidos) · byte = lo dice el primer byte (1 km, 2 millas)
#   largo "2:3" = según cuántos bytes lleguen (con 2 bytes viene en decenas de km)
K=[
 ('ford','motor','7E0','7E8','22DD01',0,'3','normal',1,1,'km','',''),
 ('ford','motor','7E0','7E8','22F4A6',0,'4','normal',1,10,'km','',''),
 ('ford','caja','7E1','7E9','22DD01',0,'3','normal',1,1,'km','',''),
 ('ford','frenos','760','768','22DD01',0,'3','normal',1,1,'km','',''),
 ('ford','direccion','730','738','22DD01',0,'3','normal',1,1,'km','',''),
 ('ford','carroceria','726','72E','22DD01',0,'3','normal',1,1,'km','',''),
 ('ford','tablero','720','728','22404C',0,'3','normal',1,10,'km','',''),
 ('toyota','motor','700','708','220103',1,'3','normal',1,1,'byte','',''),
 ('toyota','motor','7E0','7E8','2128',0,'3','normal',1,1,'km','',''),
 ('toyota','caja','701','709','220103',1,'3','normal',1,1,'byte','',''),
 ('toyota','hibrido','7D2','7DA','220103',1,'3','normal',1,1,'byte','','Solo híbridos'),
 ('toyota','bateriahibrida','747','74F','220103',1,'3','normal',1,1,'byte','','Solo híbridos'),
 ('vw','motor','7E0','7E8','2210E0',0,'4','normal',1,1,'km','',''),
 ('vw','motor','7E0','7E8','22295A',0,'3','normal',1,1,'km','',''),
 ('vw','motor','7E0','7E8','2216A9',0,'4','normal',1,1,'km','',''),
 ('vw','caja','7E1','7E9','22101A',0,'3','reves',1,1,'km','',''),
 ('vw','tablero','714','77E','2222B8',0,'4','normal',1,1000,'km','',''),
 ('vw','tablero','714','77E','222203',0,'2:3','normal',1,1,'km','',''),
 ('vw','ultimouso','713','77D','22180E',1,'3','normal',1,1,'km','200000','Km que tenía el auto la última vez que los frenos se secaron solos: no puede ser más que lo que marca el tablero'),
 ('honda','motor','18DA10F1','18DAF110','222660',43,'3','normal',1,1,'km','',''),
 ('honda','motor','18DA0EF1','18DAF10E','222660',43,'3','normal',1,1,'km','',''),
 ('honda','tablero','18DA60F1','18DAF160','227022',6,'3','normal',1,1,'tablero','',''),
 ('nissan','tablero','743','763','220E01',0,'3','normal',1,1,'tablero','',''),
 ('renault','tablero','743','763','220207',0,'3','normal',1,1,'km','',''),
 # En 75 de 92 computadoras de la base de Renault son 28 bits: los 4 de más arriba son otra cosa
 ('renault','frenos','740','760','224B06',0,'4','normal28',1,100,'km','',''),
 ('psa','motor','6A8','688','22D49C',0,'4','normal',1,1,'km','',''),
 ('psa','caja','6A9','689','22D802',0,'3','normal',1,1,'km','',''),
 ('bmw','tablero','6F1:60','660:F1','22D10D',4,'4/8','normal',1,1,'km','',''),
 ('bmw','carroceria','6F1:40','640:F1','221700',0,'4','normal',1,1,'km','',''),
 ('bmw','caja','6F1:18','618:F1','22DA23',0,'4','normal',8,1,'km','1000000','La cuenta de a 8 km'),
 ('bmw','motor','6F1:12','612:F1','22558E',0,'4','normal',1,1,'km','','Puede ser el contador de la bomba de combustible: si la cambiaron, da menos'),
 ('hyundai','tablero','7C6','7CE','22B002',6,'3','normal',1,1,'tablero','',''),
 ('fiat','motor','7E0','7E8','22043B',0,'2','normal',13.183746,1,'km','','La cuenta de a 13 km'),
 ('subaru','motor','7E0','7E8','2210E5',0,'2','normal',2,1,'km','131070','La cuenta de a 2 km'),
 ('mitsubishi','tablero','6A0','514','21AD',0,'3','reves',1,1,'km','',''),
 ('mitsubishi','frenos','784','785','2154',3,'2','normal',256,10,'km','','La cuenta de a 26 km'),
 ('mg','tablero','710','718','22B921',0,'3/6','normal',1,1,'km','',''),
 ('mg','motor','760','768','22B101',0,'3','normal',1,1,'km','',''),
 ('nissan','tablero','743','763','2101',7,'3','normal',1,1,'tablero','',''),
 ('mercedes','tablero','60A','481','220001',0,'3','normal',1,1,'km','',''),
 ('gm','carroceria','14DA1AF1','142AF11A','22448F',0,'4','normal',1,64,'km','4194304','Camionetas y autos grandes desde 2021'),
 ('ford','tablero','720','728','226180',0,'3','normal',1,10,'km','',''),
 ('renault','motor','7E0','7E8','222006',0,'3','normal',1,1,'km','',''),
]
# Los que tienen menos de tres autos reales, o ninguno grabado en OBDb: con qué se respaldan. La app los pregunta igual y avisa que falta confirmarlos
E={
 ('ford','226180'):('dudoso','obdb','Focus 2006 y 2011'),
 ('mg','22B101'):('dudoso','obdb',''),('mitsubishi','2154'):('probable','obdb',''),
 ('mercedes','220001'):('probable','obdb',''),('gm','22448F'):('probable','obdb',''),
 # Sandero 2016 (OBDb) y Mercedes B 180 CDI con motor Renault (w246-b180cdi-obd); figura en todos los motores con CAN de la base de computadoras de Renault
 ('renault','222006'):('probable','obdb ecudocs b180cdi','Clase B 180 CDI:2013'),
}
# Los que no están en OBDb. Van con la misma forma, más la certeza, los autos donde se vio y las fuentes
X=[
 # Fiat con el motor por la línea vieja. Dos motores Bosch contestaron así (fiatforum, hilo 127308); Multiecuscan le lee los km al de un Palio 1.4 2010
 (('fiat','motor','8110F1','10','2103',0,'3','normal',1,10,'km','','En otros Fiat este número no coincidía con el tablero aunque nadie lo hubiera tocado: sirve si marca bastante más'),'dudoso','Fiat con motor Bosch ME7','fiatforum multiecuscan'),
 # El tablero de los Fiat con el motor en la línea vieja, por la red de 50 (contactos 6 y 14). Palio 2017 leído con la app: 156.666, igual que lo que mostraba. Es el mismo pedido que da PSA-RE para el Ducato (FIAT.full/CMB/CLUSTER_CAN_FIAT)
 (('fiat','tablero','7B0:85','7C3:F1','2121',0,'3','normal',1,1,'km','',''),'probable','Palio:2017','lecturas psa-re'),
 # Fiat con números largos (Cronos, Argo, Strada, Toro, Mobi): OBDb lo tiene para probar, sin ninguna respuesta grabada
 (('fiat','motor','18DA10F1','18DAF110','222001',0,'3','normal',1,10,'km','',''),'dudoso','','obdb'),
 (('fiat','tablero','18DA60F1','18DAF160','222001',0,'3','normal',1,10,'km','',''),'dudoso','','obdb'),
 # Renault (base de computadoras de Renault, ecudocs.com). 222006 está en todos los motores que hablan por CAN; el de números largos contestó en un Sandero 2025
 (('renault','motor','18DA15F1','18DAF115','222006',0,'3','normal',1,1,'km','',''),'dudoso','Sandero:2025','ecudocs obdb'),
 (('renault','motor','7E0','7E8','222C4E',0,'3','normal',1,1,'km','','Motores diésel'),'dudoso','','ecudocs'),
 # Los Mercedes chicos diésel llevan motor Renault: a un B 180 CDI le subió 1,01 por cada km andado (w246-b180cdi-obd)
 (('mercedes','motor','7E0','7E8','222006',0,'3','normal',1,1,'km','','Solo en los diésel chicos, que llevan motor Renault (B 180 CDI y parecidos)'),'dudoso','Clase B 180 CDI:2013','b180cdi ecudocs'),
 # Fluence, Mégane III y Laguna III: tablero 220205 o 220206 (en otros es un dato de un solo byte: no se confunde) y ABS 2105
 (('renault','frenos','740','760','2105',0,'4','normal28',1,100,'km','',''),'dudoso','','ecudocs'),
 (('renault','tablero','743','763','220205',0,'3','normal',1,1,'km','',''),'dudoso','','ecudocs'),
 (('renault','tablero','743','763','220206',0,'3','normal',1,1,'km','',''),'dudoso','','ecudocs'),
]
def calc(k,resp):
    _,_,pide,cont,ped,desde,largo,orden,mul,div,uni,_,_=k
    b=bytearray(); tot=None
    for i,l in enumerate(resp.split('\n')):
        l=re.sub(r'\s','',l)
        if not l: continue
        cc=cont.split(':')[0]; cb=cc if cc and l.startswith(cc) else (l[:8] if l.startswith('18DA') else l[:3])
        h=l[len(cb):]
        if ':' in cont: h=h[2:]            # el primer byte dice para quién es
        if len(h)%2 or not re.fullmatch('[0-9A-Fa-f]+',h) or not h: return None
        d=bytes.fromhex(h); t=d[0]>>4
        if t==0: b+=d[1:1+(d[0]&15)]; tot=len(b)
        elif t==1: tot=(d[0]&15)<<8|d[1]; b+=d[2:]
        elif t==2: b+=d[1:]
    b=bytes(b[:tot]) if tot else bytes(b); cab=bytes.fromhex(ped); cab=bytes([cab[0]+0x40])+cab[1:]
    if not b.startswith(cab): return None
    d=b[len(cab):]; largo,_,todo=largo.partition('/'); n=int(largo.split(':')[-1]); m=mul
    if todo and len(d)!=int(todo): return None        # la respuesta trae más cosas y se sabe cuántas
    if ':' in largo and len(d)==2: n=2; m=10
    x=d[desde:desde+n]
    if len(x)<n: return None
    # Con un lugar de más (VW y Renault desde 2020), OBDb toma solo los primeros: un A4 2022 daba 523 km. La app usa el número entero
    entero=d if desde==0 and len(d)==n+1 else x
    N=lambda b:(int.from_bytes(b,'little' if orden=='reves' else 'big')&(0xFFFFFFF if orden=='normal28' else -1))*m/div
    return N(x),d,N(entero)
def conf_de(x):
    r=collections.defaultdict(set)
    for g in x.split(';'):
        if g: a,b=g.rsplit(':',1); r[a]|=set(b.split(','))
    return r
antes={tuple(x[:5]):x for x in tabla('app/datos/kilometros.tsv')}
filas=[]; pruebas=[]
# Desde qué año vale: antes, el mismo pedido contesta otra cosa (Toyota: motores 2005 a 2009, OBDb Lexus-ES)
DESDE={('toyota','2128'):'2010'}
for k in K:
    fam,lugar,pide,cont,ped=k[:5]; ok=mal=0; autos=collections.defaultdict(set); malos=[]
    for f,m,a,p,c,cmd,sid,v,resp in casos:
        if f!=fam or p.split(':')[0]!=pide.split(':')[0] and not (p==pide.replace('18','',1).replace('F1','')) or (':' in p and p!=pide) or cmd!=ped or not resp: continue
        r=calc(k,resp)
        if r is None: continue
        if abs(r[0]-v)<=max(1,.0001*v) or (ped=='22043B' and abs(r[0]-v*1.609344)<=15) or (ped=='221160' and abs(r[0]*1000-v)<2): ok+=1; autos[m].add(a); pruebas.append((fam,lugar,ped,m,a,re.sub(r'\s*\n\s*',' / ',resp.replace(' ','').strip()),round(v) if r[2]==r[0] and ped!='22043B' else round(r[2])))
        else: mal+=1; malos.append((m,a,resp[:40],v,r[0]))
    n=sum(len(x) for x in autos.values()); print(fam,lugar,ped,'bien',ok,'distinto',mal,'modelos-año',n,malos[:2])
    e=E.get((fam,ped)); assert n>=3 or e,k
    if e and e[2] and ':' in e[2]:
        for a,b in conf_de(e[2]).items(): autos['X-'+a.replace(' ','-')]|=b
    v=antes.get(tuple(k[:5]))
    if v:
        for a,b in conf_de(v[15]).items():
            ya=[m for m in autos if (m.split('-',1)[1].replace('-',' ') if '-' in m else m)==a]
            autos[ya[0] if ya else 'X-'+a.replace(' ','-')]|=b
    n=sum(len(x) for x in autos.values())
    conf=';'.join(m.split('-',1)[1].replace('-',' ')+':'+','.join(sorted(x)) if '-' in m else m+':'+','.join(sorted(x)) for m,x in sorted(autos.items()))
    filas.append('\t'.join(map(str,list(k)+[e[0] if e else 'probable',n,conf,e[1] if e else 'obdb',DESDE.get((fam,ped),'')])))
for k,cert,visto,fu in X: filas.append('\t'.join(map(str,list(k)+[cert,0,visto,fu,'']))); print(*k[:5],'sin grabar')
cab='# McKay CarScan - dónde guarda los km cada computadora. Armado con herramientas/modulos/armar_modulos.py (no editar a mano).\n# Origen: OBDb (https://github.com/OBDb). Licencia de ESTE archivo: CC BY-SA 4.0. Cambios: se eligieron los que contestó algún auto real y se unificó el formato.\n# confirmados: modelos y años de autos reales que contestaron así. Fuera de esos, la app lo prueba igual pero lo dice.\n# familia\tlugar\tpide\tcontesta\tpedido\tdesde\tlargo\torden\tmultiplica\tdivide\tunidad\tfalsos\tnota\tcerteza\tautos\tconfirmados\tfuentes\tdesde qué año\n'
esc('app/datos/kilometros.tsv',cab+'\n'.join(filas)+'\n')
vistos=set(); P=[]
for x in tabla('ci/datos/obdb-km.tsv'): vistos.add(tuple(x[:6])); P.append('\t'.join(x))
def limpia(r):                         # una sola respuesta: un mensaje corto, o uno largo con sus pedazos en orden
    l=r.split(' / '); n=8 if l[0][:2] in('18','14') else 3; c=[x[n:] for x in l]
    if any(x[:n]!=l[0][:n] for x in l): return False
    if c[0][:2]=='F1' and l[0][0]=='6' and n==3: c=[x[2:] for x in c]
    return len(l)==1 and c[0][0]=='0' or len(l)>1 and c[0][0]=='1' and [x[:2] for x in c[1:]]==['2%X'%(i%16) for i in range(1,len(l))]
for x in pruebas:
    if x[:6] in vistos or not limpia(x[5]): continue
    vistos.add(x[:6]); P.append('\t'.join(map(str,x)))
esc('ci/datos/obdb-km.tsv','# Km que contestaron autos reales, para controlar que la app los calcule bien. Origen: OBDb (https://github.com/OBDb), tests/test_cases de cada modelo.\n# Licencia de ESTE archivo: CC BY-SA 4.0. No va dentro de la app.\n# familia\tlugar\tpedido\tmodelo\taño\trespuesta\tkm\n'+'\n'.join(P)+'\n'); print(len(P),'respuestas de prueba')
json.dump({d:[git(d,'%h'),git(d,'%cs')] for d in sorted(os.listdir(B)) if os.path.isdir(os.path.join(B,d,'.git'))},open(os.path.join(B,'versiones.json'),'w'),indent=0)

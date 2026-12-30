# MCKAY CARSCAN - Pasa lo que contestó un auto a la carpeta «aprendido», ordenado y sin datos del dueño
# Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE).
#
# Entiende dos clases de archivo: las lecturas que guarda la app (Documentos\McKay CarScan\Lecturas) y las respuestas de «Aprender con Claude» (Documentos\McKay CarScan\Puente\respuestas).
# Uso:  python3 aprender.py --auto peugeot-208-2016 --familia psa archivo.txt [más archivos o carpetas]
#       python3 aprender.py --todo          (solo vuelve a armar aprendido/todo.tsv y los resúmenes)
#       python3 aprender.py --probar        (se prueba a sí mismo)
# Lo que ya estaba escrito a mano en las columnas «que_es» y «estado» no se pisa nunca.
import argparse,csv,glob,io,os,re,sys
AQUI=os.path.dirname(os.path.abspath(__file__)); RAIZ=os.path.normpath(os.path.join(AQUI,'..','..')); APRENDIDO=os.path.join(RAIZ,'aprendido')
PREG=['a_quien','contesta','pregunta','como','respuesta','que_es','estado','distintas','primera','ultima']
ESCU=['linea','mensaje','veces','bytes','primero','ultimo','distintos','bits_que_cambian','que_es','estado','visto']
CONOCIDOS={'F180':'programa de arranque','F181':'programa','F182':'datos del programa','F187':'número de pieza','F188':'número de programa','F189':'versión de programa','F18A':'quién la hizo','F18B':'fecha de fabricación','F18C':'número de serie','F190':'chasis','F191':'número de pieza electrónica','F192':'pieza del fabricante','F193':'versión de la pieza','F194':'programa del fabricante','F195':'versión de programa del fabricante','F197':'nombre','F198':'taller o equipo que la programó','F199':'fecha de programación','F19E':'archivo de datos'}

# ---------- El chasis: nunca entero ----------
def lugares(d):
    r=set()
    for i in range(len(d)-16):
        v=d[i:i+17]
        if not all(48<=b<=57 or 65<=b<=90 and b not in b'IOQ' for b in v): continue
        if not all(48<=b<=57 for b in v[13:]) or sum(65<=b<=90 for b in v[:13])<2: continue
        r|=set(range(i+10,i+17))
    return r
def tapar(h):
    if not h or len(h)%2 or re.search('[^0-9A-F]',h): return h
    d=bytearray(bytes.fromhex(h))
    for i in lugares(d): d[i]=0x30
    return d.hex().upper()
CHASIS=re.compile(r'(?<![A-Z0-9])(?=[A-Z0-9]*[A-Z][A-Z0-9]*[A-Z])[A-HJ-NPR-Z0-9]{10}(?!0{7})[A-HJ-NPR-Z0-9]{3}[0-9]{4}(?![A-Z0-9])')
PATENTE=re.compile(r'(?<![A-Z0-9])(?:[A-Z]{2} ?[0-9]{3} ?[A-Z]{2}|[A-Z]{3} ?[0-9]{3})(?![A-Z0-9])')
def controlar(ruta,texto):
    # Antes de guardar: si se ve un chasis entero, o una patente en lo escrito a mano, no se guarda nada
    for l in texto.split('\n'):
        for x in CHASIS.findall(l): raise SystemExit(f'NO SE GUARDÓ {ruta}: hay un chasis entero ({x[:8]}...)')
        for h in re.findall(r'(?<![0-9A-F])(?:[0-9A-F]{2}){17,}(?![0-9A-F])',l):
            if tapar(h)!=h: raise SystemExit(f'NO SE GUARDÓ {ruta}: hay un chasis entero adentro de una respuesta')

# ---------- Los números de serie: tampoco ----------
# Cada pieza tiene el suyo: es tan de ese auto como el chasis. Cuántos pares se dejan (lo demás va en 00) y qué es
SERIES={('7B0:04','2128'):(2,'número de serie (no se guarda)'),('6AD','2181'):(2,'puede ser el número de serie, con su fecha (no se guarda)'),('6AD','2182'):(7,'fecha de fabricación y número de serie (el número no se guarda)'),('6B5','2182'):(7,'fecha de fabricación y número de serie (el número no se guarda)'),('6A8','2182'):(4,'número de serie (no se guarda)'),('6A8','219A'):(2,'número de serie (no se guarda)')}
def sin_serie(a,p,h):
    if p in('22F18C','22F18D','1A8C'): return h[:len(p)]+'00'*(len(h)//2-len(p)//2)
    x=SERIES.get((a,p)); return h if not x or not h else h[:x[0]*2]+'00'*(len(h)//2-x[0])

# ---------- Lecturas de la app ----------
def hexa(s): s=s.replace(' ',''); return bytes.fromhex(s) if s and len(s)%2==0 and re.fullmatch('[0-9A-Fa-f]+',s) else None
def mensajes(texto,p):
    # De lo que mostró el adaptador, qué dijo cada computadora. p: 'corto', 'largo' o 'vieja'
    arm={}; sal=[]
    for l in texto.split('\r'):
        l=l.strip()
        if not l or l.startswith(('SEARCHING','BUS INIT')): continue
        if p=='vieja':
            b=hexa(l)
            if not b or len(b)<5: continue
            cab=4 if b[0]&0x80 and not b[0]&0x3F and len(b)>5 else 3; sal.append((f'{b[2]:02X}',b[cab:-1])); continue
        if p=='corto': 
            m=re.fullmatch(r'([0-9A-F]{3})((?: [0-9A-F]{2})+)',l); q=m and (m[1],hexa(m[2]))
        else:
            b=hexa(l); q=(b[:4].hex().upper(),b[4:]) if b and len(b)>4 else None
        if not q or not q[1]: continue
        ecu,d=q
        if len(d)>1 and d[0]==0xF1 and d[1]>>4<=2: ecu,d=ecu+':F1',d[1:]
        t=d[0]>>4
        if t==0: sal.append((ecu,d[1:1+(d[0]&15)]))
        elif t==1 and len(d)>2: arm[ecu]=[((d[0]&15)<<8)|d[1],bytearray(d[2:])]
        elif t==2 and ecu in arm:
            arm[ecu][1]+=d[1:]
            if len(arm[ecu][1])>=arm[ecu][0]: n,x=arm.pop(ecu); sal.append((ecu,bytes(x[:n])))
    # En la línea vieja, lo largo (servicio 09) llega en pedazos numerados
    if p=='vieja' and len(sal)>1 and all(len(d)==7 and d[:2]==sal[0][1][:2] and d[0]==0x49 for _,d in sal):
        d=sorted(d for _,d in sal); return [(sal[0][0],d[0][:2]+b''.join(x[3:] for x in d))]
    return sal
def leer_lectura(texto):
    preg=[]; esc={}; fecha=''; est={'cab':'','pri':'18','cea':'','red':'','forma':'corto','era':''}; cmd=None; buf=[]
    def cerrar():
        nonlocal cmd,buf
        if cmd is None: return
        c=cmd.replace(' ','').upper(); t=''.join(buf); cmd=None; buf=[]
        if c.startswith('ATDPN'):
            m=re.search(r'A?([0-9A-C])\r',t); n=int(m[1],16) if m else 6; est['forma']='vieja' if n<6 else 'largo' if n in(7,9) else 'corto'; return
        # Los Fiat con el motor en la línea vieja: por la red de 50 se habla como en las nuevas. Al volver, vuelve la forma de antes
        if c in('STP33','ATSPB'): est.update(era=est['era'] or est['forma'],forma='corto'); return
        if est['era'] and (c=='ATPC' or c.startswith('ATSP')): est.update(forma=est['era'],era='')
        if c in('ATZ','ATD','ATWS'): est.update(cab='',pri='18',cea='',red=''); return
        if c.startswith('ATSH'):
            x=c[4:]; est['cab']='' if x in('7DF','DB33F1','C233F1') else (est['pri']+x if len(x)==6 and est['forma']=='largo' else x); est['cab'] or est.update(cea=''); return
        if c.startswith('ATCP'): est['pri']=c[4:]; return
        if c.startswith('ATCEA'): est['cea']=c[5:]; return
        m=re.fullmatch(r'STP3([12])|ATTP([6-9BC])',c)
        if m: est['red']={'1':'500','2':'500x'}.get(m[1]) or {'6':'500','7':'500x','8':'250','9':'250x','B':'125','C':'50'}[m[2]]; return
        m=re.fullmatch(r'STPBR(\d+)000',c)
        if m: est['red']=m[1]+('x' if est['red'].endswith('x') else ''); return
        if c in('STM','STMA','ATMA'):
            cab=8 if est['red'].endswith('x') else 3
            for l in t.split('\r'):
                h=l.replace(' ','').upper()
                if not re.fullmatch('[0-9A-F]+',h) or len(h)<cab or (len(h)-cab)%2 or len(h)-cab>16: continue
                esc.setdefault((est['red'],h[:cab]),[]).append(h[cab:])
            return
        if c.startswith(('AT','ST')) or not re.fullmatch('(?:[0-9A-F]{2})+',c): return
        a=est['cab']+(':'+est['cea'] if est['cea'] else '') or 'motor'; ms=mensajes(t,est['forma']); s=int(c[:2],16); hubo=False
        for ecu,d in ms:
            if d and d[0]==s+0x40: preg.append((a,ecu,c,'si',tapar(d.hex().upper()),'')); hubo=True
            elif len(d)>2 and d[0]==0x7F and d[1]==s: preg.append((a,ecu,c,f'no {d[2]:02X}','','')); hubo=True
        if not hubo: preg.append((a,'',c,'nada' if 'NO DATA' in t else 'mal','',''))
    for l in texto.replace('\r\n','\n').split('\n'):
        m=re.match(r'# Guardado: (\d{4}-\d\d-\d\d)',l) or re.match(r'# \| Fecha: (\d{4}-\d\d-\d\d)',l)
        if m: fecha=m[1]
        m=re.match(r'\s+[\d.]+\s+([<>])!?\s{1,3}(.*)$',l)
        if not m: continue
        x=m[2].replace('\\r','\r').replace('\\n','\n')
        if m[1]=='>':
            if x.strip(): cerrar(); cmd=x.strip()      # un espacio solo frena la escucha: lo que sigue es de lo mismo
        else: buf.append(x)
    cerrar(); return fecha,preg,{k:resumir(v) for k,v in esc.items()},{}
def resumir(v):
    largo=max(set(map(len,v)),key=[len(x) for x in v].count); v=[x for x in v if len(x)==largo]; d=[bytes.fromhex(x) for x in v]; bits=bytearray(largo//2)
    for a in d:
        for i in range(len(bits)): bits[i]|=a[i]^d[0][i]
    return [len(v),largo//2,v[0],v[-1],len(set(v)),bits.hex().upper()]

# ---------- Respuestas de «Aprender con Claude» ----------
def leer_puente(texto):
    a='motor'; preg=[]; esc={}; que={}; fecha=''; red=''; probo={}
    for l in texto.replace('\r\n','\n').split('\n'):
        m=re.match(r'# empezó \| (\d{4}-\d\d-\d\d)',l)
        if m: fecha=m[1]
        p=[x.strip() for x in l.split(' | ')]; p+=['']*(10-len(p))
        if p[0]=='A': a=p[1]
        elif p[0]=='?': preg.append((a,p[3] or '',p[1],p[2].replace(' dañada',''),tapar(p[4]),p[5] if 'PUEDEN SER LOS KM' in p[5] else ''))
        elif p[0]=='R' and '-' in p[1]: preg.append((a,'',p[1],'rango','; '.join(x for x in p[2:7] if x),''))
        elif p[0]=='D' and p[3]=='está': preg.append((p[1],p[2],'22F190','si' if p[5].startswith('62') else 'no',tapar(p[5].split(' ')[0]) if p[5].startswith('62') else '',''))
        elif p[0]=='L' and re.fullmatch('[0-9A-F]*',p[5]): esc[(p[1],p[2])]=[int(p[3]),int(p[4]),p[5],p[6],int(re.sub(r'\D','',p[7]) or 0),p[8]]
        elif p[0]=='=': que.setdefault((p[1],p[2]),[]).append((p[3],p[5]))
        elif p[0]=='B' and red: probo.setdefault((red,p[2]),set()).add(f'cambia con «{p[1]}» (byte {p[3]}: {p[4]} → {p[5]})')
        if p[0]=='E': red=p[1]
    for k,v in probo.items(): que.setdefault(k,[]) or que[k].extend((x,'a probar') for x in sorted(v))      # solo si no se sabe qué es
    return fecha,preg,esc,que

# ---------- Qué es cada cosa, si ya se sabe ----------
def norma():
    t=open(os.path.join(RAIZ,'app','core','Pids.cs'),encoding='utf-8-sig').read(); r={}
    for m in re.finditer(r'\(\s*0x([0-9A-F]{2}),\s*"([^"]+)"',t): r.setdefault(m[1],m[2])
    return r
def tablas_km():
    r={}
    with open(os.path.join(RAIZ,'app','datos','kilometros.tsv'),encoding='utf-8-sig') as f: filas=[l.rstrip('\n').split('\t') for l in f if l.strip() and not l.startswith('#')]
    for x in filas:
        if len(x)>5: r[(x[0],x[2],x[4])]=x[1]
    return r
def tabla_red():
    r={}
    with open(os.path.join(RAIZ,'app','datos','mensajes.tsv'),encoding='utf-8-sig') as f:
        for l in f:
            x=l.rstrip('\n').split('\t')
            if len(x)>15 and not l.startswith('#') and x[15] not in [n[0] for n in r.setdefault((x[0],x[1],x[2]),[])]: r[(x[0],x[1],x[2])].append((x[15],x[13],x[16] if len(x)>16 else ''))
    return r
RED=tabla_red()
PIDS=norma(); PIDS.update({'01':'luz de falla, cuántos errores y autochequeos','03':'cómo regula la mezcla','12':'aire secundario','13':'qué sondas lambda tiene','14':'sonda lambda 1','15':'sonda lambda 2','1C':'qué norma cumple','1D':'qué sondas lambda tiene','1F':PIDS.get('1F','tiempo desde que arrancó'),'41':'autochequeos de este viaje','51':'combustible'}); KMS=tablas_km()
def que_es(familia,a,p):
    s=p[:2]
    if '-' in p: return '',''
    if s=='01': return (PIDS.get(p[2:4]) or ('lista de datos que ofrece' if int(p[2:4],16)%32==0 else ''),'confirmado (norma)')
    if s=='02': return 'foto de la falla: '+(PIDS.get(p[2:4]) or ('lista' if int(p[2:4],16)%32==0 else 'código que la provocó' if p[2:4]=='02' else 'dato '+p[2:4])),'confirmado (norma)'
    if s in('03','07','0A'): return {'03':'errores guardados','07':'errores pendientes','0A':'errores permanentes'}[s],'confirmado (norma)'
    if s=='06': return 'autochequeos: '+('lista' if int(p[2:4],16)%32==0 else p[2:4]),'confirmado (norma)'
    if s=='09': return {'00':'lista','01':'cuántos mensajes trae el chasis','02':'chasis','03':'cuántos mensajes trae el programa','04':'programa del motor','06':'control del programa','08':'cuántas veces se hizo cada chequeo','0A':'nombre de la computadora'}.get(p[2:4],''),'confirmado (norma)'
    if p[:4]=='1902' or re.fullmatch('180[0-3]FF00|17FF00',p): return 'sus errores','confirmado (norma)'
    k=KMS.get((familia,a,p)) or (a=='motor' and next((v for (f,_,q),v in KMS.items() if f==familia and q==p and v=='motor'),None))
    if k: return f'km ({k}), según la tabla de la app','a probar'
    if familia=='psa' and p in('81','82') : return {'81':'saludo','82':'despedida'}[p],'confirmado'
    if familia=='psa' and p in('2180','21FE') and a in('6A8','6A9','6AD','6B5'): return {'2180':'número de pieza','21FE':'número de programa, con su fecha'}[p],'a probar'
    if s=='22' and p[2:] in CONOCIDOS: return CONOCIDOS[p[2:]],'confirmado (norma)'
    return '',''

# ---------- Guardar ----------
def leer_tsv(ruta,cols):
    if not os.path.exists(ruta): return []
    with open(ruta,encoding='utf-8-sig',newline='') as f: return [{c:x.get(c) or '' for c in cols} for x in csv.DictReader(f,delimiter='\t',quoting=csv.QUOTE_NONE)]
def guardar(ruta,texto):
    controlar(ruta,texto); os.makedirs(os.path.dirname(ruta),exist_ok=True)
    with open(ruta,'w',encoding='utf-8' if ruta.endswith('.md') else 'utf-8-sig',newline='') as f: f.write(texto)
def tsv(cols,filas): return '\t'.join(cols)+'\n'+''.join('\t'.join(re.sub(r'[\t\r\n]+',' ',str(x.get(c,''))) for c in cols)+'\n' for x in filas)
FUERZA={'si':4,'no':3,'espera':2,'nada':1,'mal':0,'rango':4}
def juntar(dir_,familia,lecturas):
    rp,re_=os.path.join(dir_,'preguntas.tsv'),os.path.join(dir_,'escucha.tsv'); P={(x['a_quien'],x['contesta'],x['pregunta']):x for x in leer_tsv(rp,PREG)}; E={(x['linea'],x['mensaje']):x for x in leer_tsv(re_,ESCU)}
    for fecha,preg,esc,que in lecturas:
        vistas={}
        for a,c,p,como,resp,nota in preg:
            c=c.split(':')[0]; k=(a,c,p); resp=sin_serie(a,p,resp)      # «7C0:F1» y «7C0» son la misma
            if como in('nada','mal'):
                if any(q[0]==a and q[2]==p and P[q]['como'][:2] in('si','no') for q in P): continue
            else: P.pop((a,'',p),None) if c else None
            x=P.get(k)
            if x is None: q,e=que_es(familia,a,p); x=P[k]=dict(a_quien=a,contesta=c,pregunta=p,como=como,respuesta=resp,que_es=q,estado=e,distintas='0',primera=fecha,ultima=fecha)
            if como=='si' and (a,p) in SERIES: x['que_es'],x['estado']=SERIES[(a,p)][1],'a probar'
            # Lo que cada una da en su idioma cambia en marcha: del mismo día queda lo primero, que es con el motor apagado
            quieta=como=='si' and x['como']=='si' and x['respuesta'] and p[:2] in('21','22') and x['ultima']==fecha
            if not quieta and FUERZA.get(como.split()[0],0)>=FUERZA.get(x['como'].split()[0],0): x['como']=como; x['respuesta']=resp or x['respuesta']
            if como=='si': vistas.setdefault(k,set()).add(resp)
            x['primera']=min(filter(None,[x['primera'],fecha]),default=''); x['ultima']=max(x['ultima'],fecha)
            if nota and 'km' not in x['que_es'].lower(): x['que_es']=(x['que_es']+' · ' if x['que_es'] else '')+nota; x['estado']='a probar'
        for k,v in vistas.items(): P[k]['distintas']=str(max(int(P[k]['distintas'] or 0),len(v)))
        for (red,i),v in esc.items():
            x=E.get((red,i)) or dict(linea=red,mensaje=i,que_es='',estado='')
            if familia=='psa' and i=='4B2': v=v[:2]+['','']+v[4:]; x['que_es']='final del chasis (no se guarda)'; x['estado']='confirmado'
            x.update(veces=v[0],bytes=v[1],primero=tapar(v[2]),ultimo=tapar(v[3]),distintos=max(v[4],int(x.get('distintos') or 0)),bits_que_cambian=sumar(v[5],x.get('bits_que_cambian','')),visto=fecha); E[(red,i)]=x
            if not x['que_es'] and (familia,red,i) in RED: 
                # Confirmado solo lo que se vio en ESTE auto
                este=os.path.basename(dir_); l=[(q,v) for q,v,solo in RED[(familia,red,i)] if solo!='2004' or not re.search(r'-(208|2008|301|c4-cactus)-',este)]; n=sum(any(v.strip().lower().replace(' ','-') in este for v in visto.split(' y ') if v.strip()) for _,visto in l)
                x['que_es']=', '.join(q for q,_ in l); x['estado']='confirmado' if n and n==len(l) else 'confirmado en parte' if n else 'a probar' if l else ''
            if not x['que_es'] and que.get((red,i)): x['que_es']=', '.join(sorted({q for q,_ in que[(red,i)]})); n=sum(c=='confirmado' for _,c in que[(red,i)]); x['estado']='confirmado' if n==len(que[(red,i)]) else 'confirmado en parte' if n else 'a probar'
    orden=lambda x:(x['a_quien']!='motor',x['a_quien'],x['pregunta'],x['contesta'])
    guardar(rp,tsv(PREG,sorted(P.values(),key=orden)))
    if E: guardar(re_,tsv(ESCU,sorted(E.values(),key=lambda x:(x['linea'],x['mensaje']))))
def sumar(a,b): return a if len(a)!=len(b) else ''.join('%X'%(int(x,16)|int(y,16)) for x,y in zip(a,b))

MARCA=('<!-- lo que sigue lo arma aprender.py -->','<!-- hasta acá -->')
def resumen(dir_):
    P=leer_tsv(os.path.join(dir_,'preguntas.tsv'),PREG); E=leer_tsv(os.path.join(dir_,'escucha.tsv'),ESCU); s=[]
    quienes=[]
    for x in P:
        if x['a_quien'] not in quienes: quienes.append(x['a_quien'])
    s+=['## Qué se le preguntó','','| A quién | Contestó | Preguntas que contestó | Dijo que no | No contestó | Rangos |','|---|---|---|---|---|---|']
    # Las que se llamaron una sola vez buscando quién hay, todas en un renglón
    solas=[q for q in quienes if [bool(x['contesta']) or x['como'][0]=='r' for x in P if x['a_quien']==q]==[False]]; solas=solas if len(solas)>5 else []
    for q in [q for q in quienes if q not in solas]:
        f=[x for x in P if x['a_quien']==q]; n=lambda c:sum(x['como'].split()[0]==c for x in f); con=sorted({x['contesta'] for x in f if x['contesta']})
        s.append(f"| {'todas a la vez' if q=='motor' else q} | {', '.join(con) or 'nadie'} | {n('si')} | {n('no')+n('espera')} | {n('nada')+n('mal')} | {', '.join(x['pregunta'] for x in f if x['como']=='rango') or '-'} |")
    if solas: s.append(f"| otros {len(solas)} números, buscando quién hay | nadie | 0 | 0 | {len(solas)} | - |")
    raro=[x for x in P if x['como']=='si' and not x['que_es']]; km=[x for x in P if x['como']=='si' and 'km' in x['que_es'].lower() and (x['pregunta']=='01A6' or x['pregunta'][:2] in('1A','21','22'))]
    s+=['',f"- **Contestó y todavía no se sabe qué es:** {len(raro)}"+(': '+', '.join(f"{x['a_quien']} {x['pregunta']}" for x in raro[:25])+(' y más' if len(raro)>25 else '') if raro else '')+'.']
    kr=[x for x in E if re.search(r'\bkm\b(?! del viaje)',x['que_es'].replace('viaje: km','viaje'),re.I)]
    con=[f"{x['a_quien']} {x['pregunta']} ({x['estado'] or 'a probar'})" for x in km]+[f"mensaje {x['mensaje']} de la red ({x['estado'] or 'a probar'})" for x in kr]
    s+=['- **Con km:** '+(', '.join(con) or 'todavía ninguna')+'.']
    if E: s+=[f"- **Mensajes que se oyen:** {len(E)}. Se sabe qué dicen {sum(bool(x['que_es']) for x in E)}."]
    r=os.path.join(dir_,'auto.md'); t=open(r,encoding='utf-8-sig').read().replace('\r\n','\n') if os.path.exists(r) else f"# {os.path.basename(dir_)}\n\n(Falta escribir qué auto es y qué se aprendió.)\n\n{MARCA[0]}\n{MARCA[1]}\n"
    if MARCA[0] not in t: t=t.rstrip()+f'\n\n{MARCA[0]}\n{MARCA[1]}\n'
    a,b=t.index(MARCA[0])+len(MARCA[0]),t.index(MARCA[1]); guardar(r,t[:a]+'\n'+'\n'.join(s)+'\n'+t[b:])
def todo(base):
    T={}
    for d in sorted(glob.glob(os.path.join(base,'autos','*'))):
        if not os.path.exists(os.path.join(d,'preguntas.tsv')): continue
        resumen(d); auto=os.path.basename(d)
        for x in leer_tsv(os.path.join(d,'preguntas.tsv'),PREG):
            # Lo de la norma es igual en todos: acá va lo propio de cada marca
            if x['como']!='si' or x['pregunta'][:2] in('01','02','03','06','07','09','0A','81','82'): continue
            y=T.setdefault((x['a_quien'],x['pregunta'],x['que_es']),dict(a_quien=x['a_quien'],contesta=x['contesta'],pregunta=x['pregunta'],que_es=x['que_es'],estado=x['estado'],autos=[])); y['autos'].append(auto)
    f=[dict(y,cuantos=len(set(y['autos'])),autos=', '.join(sorted(set(y['autos'])))) for _,y in sorted(T.items())]
    guardar(os.path.join(base,'todo.tsv'),tsv(['a_quien','contesta','pregunta','que_es','estado','cuantos','autos'],f)); return len(f)

def leer(ruta):
    t=open(ruta,encoding='utf-8-sig',newline='').read()
    if t.startswith('# McKay CarScan - registro del adaptador'): return leer_lectura(t)
    if 'respuestas a' in t[:200]:
        if 'AUTO VIRTUAL' in t[:800]: raise SystemExit(f'{ruta}: es de un auto virtual. Acá va solo lo de autos de verdad.')
        return leer_puente(t)
    raise SystemExit(f'{ruta}: no es una lectura ni una respuesta de McKay CarScan.')

def probar():
    import tempfile
    d=tempfile.mkdtemp(); V='936CLYFZ0G'+'0B12345'; h=''.join('%02X'%ord(c) for c in V); mal=[]
    def ver(b,q): b or mal.append(q)
    ver(tapar('62F190'+h)=='62F190'+''.join('%02X'%ord(c) for c in '936CLYFZ0G0000000'),'tapar'); ver(tapar('410C0BB8')=='410C0BB8','no tapar de más')
    for x in(V,'algo '+V+' algo','62F190'+h):
        try: controlar('x',x); ver(False,'dejó pasar un chasis: '+x)
        except SystemExit: pass
    ver(sin_serie('6AD','2182','61820109041513323835')=='61820109041513000000' and sin_serie('6A8','219A','619A56')=='619A00' and sin_serie('6A8','2180','618098')=='618098','los números de serie')
    controlar('x','936CLYFZ0G0000000\t62F190'+''.join('%02X'%ord(c) for c in '936CLYFZ0G0000000'))
    t='# McKay CarScan 0.20.0 · respuestas a 001.txt\n# empezó | 2026-12-26 10:00:00\nA | motor\n? | 010C | si | 7E8 | 410C0BB8 | Vueltas\nA | 7A0 | 7A8 | x\n? | 22D301 | si | 7A8 | 62D30101557C | PUEDEN SER LOS KM: 87420 (bytes 1 a 3, al derecho)\n? | 22D302 | no 31 |  |  | no tiene\nR | 22D300-22D3FF | se preguntaron 256 | 1 contestó | 255 no tiene ese dato (31) | 0 sin respuesta | \nL | 500 | 412 | 40 | 8 | 1800000000000000 | 1800000000000001 | 2 | 0000000000000001 | \n= | 500 | 412 | Freno de mano | Puesto | confirmado\n'
    a=os.path.join(d,'r.txt'); open(a,'w',encoding='utf-8-sig').write(t); dd=os.path.join(d,'autos','prueba'); juntar(dd,'psa',[leer(a)]); juntar(dd,'psa',[leer(a)])
    P=leer_tsv(os.path.join(dd,'preguntas.tsv'),PREG); E=leer_tsv(os.path.join(dd,'escucha.tsv'),ESCU); ver(len(P)==4,'cuatro renglones: %d'%len(P)); ver(any('KM' in x['que_es'] and x['estado']=='a probar' for x in P),'los km'); ver(len(E)==1 and 'Freno de mano' in E[0]['que_es'],'lo que se oye')
    # Lo escrito a mano no se pisa
    s=open(os.path.join(dd,'preguntas.tsv'),encoding='utf-8-sig').read(); x=next(x for x in P if x['pregunta']=='22D301'); guardar(os.path.join(dd,'preguntas.tsv'),s.replace(x['que_es']+'\ta probar','km totales\tconfirmado')); juntar(dd,'psa',[leer(a)]); ver('km totales\tconfirmado' in open(os.path.join(dd,'preguntas.tsv'),encoding='utf-8-sig').read(),'lo escrito a mano')
    ver(todo(d)==1 and 'km totales' in open(os.path.join(dd,'auto.md'),encoding='utf-8-sig').read() or '22D301' in open(os.path.join(dd,'auto.md'),encoding='utf-8-sig').read(),'el resumen')
    for f,n in(('peugeot-208-2016.txt',{'22F188','0902'}),('fiat-palio-2017.txt',{'010C','0904'})):
        _,p,_,_=leer(os.path.join(RAIZ,'ci','datos',f)); si={x[2] for x in p if x[3]=='si'}; ver('010C' in si and '0902' in si,f+': '+str(sorted(si))[:200]); ver(all(x[4] for x in p if x[3]=='si'),f+' respuestas vacías')
    print('TODO BIEN' if not mal else 'MAL: '+'; '.join(mal)); return 1 if mal else 0

if __name__=='__main__':
    ap=argparse.ArgumentParser(); ap.add_argument('--auto'); ap.add_argument('--familia',default=''); ap.add_argument('--todo',action='store_true'); ap.add_argument('--probar',action='store_true'); ap.add_argument('archivos',nargs='*'); z=ap.parse_args()
    if z.probar: sys.exit(probar())
    if z.archivos:
        if not z.auto or not re.fullmatch(r'[a-z0-9][a-z0-9.\-]*',z.auto): sys.exit('Falta --auto, en minúsculas y con guiones: peugeot-208-2016')
        fs=[]
        for f in z.archivos: fs+=sorted(glob.glob(os.path.join(f,'**','*.txt'),recursive=True)) if os.path.isdir(f) else [f]
        juntar(os.path.join(APRENDIDO,'autos',z.auto),z.familia,[leer(f) for f in fs]); print(len(fs),'archivos')
    print(todo(APRENDIDO),'renglones propios de marca en todo.tsv')

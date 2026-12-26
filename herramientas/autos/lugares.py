# MCKAY CARSCAN - Dónde va cada pieza adentro de cada auto: parte de los puntos de autos.tsv y la corre lo justo para que quede toda adentro.
# Copyright (c) 2026 PDC. GPL-3.0. Escribe app/datos/autos-dentro.tsv y autos-ci-dentro.tsv: id <tab> pieza:x,y,ancho ... (fracción de la imagen)
import sys,os,glob,cv2,numpy as np
A=(sys.argv[1] if len(sys.argv)>1 else '/home/claude/mckay-carscan/app/datos')+'/'; W,H=480,270
def forma(n):
    b=cv2.imread(A+'piezas/'+n+'.jpg').astype(int); return (np.abs(b-np.array([29,24,21])).max(2)>26).astype(np.uint8)
F={k:forma(v) for k,v in {'motor':'motor-l5','bateria':'bateria','caja':'caja','escape':'escape2','tanque':'tanque','refrigeracion':'refrigeracion','airbag':'airbag','ecu':'ecu','frenos':'freno'}.items()}
def nominales(q):
    m,b,a,f,t,c,e,r=[np.array(q[k]) for k in('motor','bateria','airbag','frenos','tanque','caja','escape','red')]; s=t[0]-m[0]; P=lambda p,dx,dy,w:(p[0]+dx*s,p[1]+dy*s,w*s)
    return [('motor','motor',P(m,.0,.16,.54)),('refrigeracion','refrigeracion',P(m,-.27,.20,.34)),('tanque','tanque',P(t,-.09,.20,.38)),('escape','escape',P(e,-.03,-.10,.50)),('bateria','bateria',P(b,.03,.03,.21)),
     ('caja','caja',P(b,.04,.36,.27)),('airbag','airbag',P(a,.02,.05,.17)),('red','ecu',P(r,.0,.0,.15)),('frenos','frenos',P(f,0,0,.20)),
     ('c-motor','ecu',P(m,.17,.0,.15)),('c-frenos','ecu',P(m,-.20,.12,.15)),('c-tablero','ecu',P(a,.12,.11,.15)),('c-direccion','ecu',P(b,.03,.24,.15)),('c-caja','ecu',P(b,.20,.34,.15)),('c-airbag','ecu',P(a,.28,.18,.15)),('c-carroceria','ecu',P(r,.12,.10,.15))]
def cabe(M,sh,x,y,w):
    pw=max(6,int(round(w*W))); ph=max(5,int(round(pw*624/800))); k=cv2.resize(sh,(pw,ph),interpolation=cv2.INTER_AREA); x0,y0=int(round(x*W-pw/2)),int(round(y*H-ph/2)); tot=int(k.sum())
    X0,Y0,X1,Y1=max(0,x0),max(0,y0),min(W,x0+pw),min(H,y0+ph)
    if X1<=X0 or Y1<=Y0: return 0
    return int((k[Y0-y0:Y1-y0,X0-x0:X1-x0]*M[Y0:Y1,X0:X1]).sum())/max(1,tot)
def buscar(M,sh,x,y,w,fijo):
    mejor=None
    for e in(1,.94,.88,.82,.76,.70):
        for R in range(0,17):
            n=1 if R==0 else 8+R*2
            for i in range(n):
                g=2*np.pi*i/n; X=x+R*.011*np.cos(g)*.8; Y=y+R*.011*np.sin(g)*16/9; c=cabe(M,sh,X,Y,w*e); malo=(1-c)*60+R*.10+(1-e)*7
                if mejor is None or malo<mejor[0]-1e-9: mejor=(malo,X,Y,w*e,c)
            if mejor[4]>.997 and mejor[0]<R*.10+(1-e)*7: break
        if mejor[4]>.997 and mejor[0]<(1-e)*7+.5: break
    return mejor
def leer(t): return [(s[0],{z.split(':')[0]:tuple(map(float,z.split(':')[1].split(','))) for z in s[3].split()}) for s in(l.rstrip('\r\n').split('\t') for l in open(A+t,encoding='utf-8-sig')) if len(s)>=7 and not s[0].startswith('#')]
def hacer(d,filas,sal):
    o=['# McKay CarScan - dónde va cada pieza adentro de cada auto: pieza:x,y,ancho en fracción de la imagen. Lo hace herramientas/autos/lugares.py']; mal=[]
    for id,q in filas:
        g=A+d+'/mini/'+id+'-m.png'
        if not os.path.exists(g): continue
        M=(cv2.resize(cv2.imread(g,0),(W,H))>128).astype(np.uint8); M=cv2.erode(M,np.ones((7,7),np.uint8)); L=[]
        for n,sh,(x,y,w) in nominales(q):
            r=buscar(M,F[sh],x,y,w,n=='frenos'); L.append(f'{n}:{r[1]:.4f},{r[2]:.4f},{r[3]:.4f}')
            if r[4]<.97: mal.append((id,n,round(r[4],2)))
        o.append(id+'\t'+' '.join(L))
    open(A+sal,'w',encoding='utf-8-sig',newline='\r\n').write('\n'.join(o)+'\n'); print(sal,len(o)-1,'no entran del todo:',mal)
if __name__=='__main__':
    P=leer('autos.tsv'); D=dict(P); S=[('sin-modelo'+k,D[v]) for k,v in(('','sedan-mediano'),('-hatchback','auto5-chico'),('-suv','suv-mediana'),('-pickup','pickup-mediana-doble'),('-pickupchica','pickup-compacta'),('-utilitario','utilitario-chico'))]
    hacer('autos',P+S,'autos-dentro.tsv')
    if os.path.exists(A+'autos-ci'): hacer('autos-ci',leer('autos-ci.tsv'),'autos-ci-dentro.tsv')

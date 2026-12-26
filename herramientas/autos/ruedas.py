# MCKAY CARSCAN - Dónde están las ruedas, los apoyos en el piso y los vidrios de cada auto, para mostrarlo adentro del garage.
# Copyright (c) 2026 PDC. GPL-3.0. Escribe app/datos/garage.tsv y, al lado de cada foto de Carimagery, <id>-v.png (los vidrios, 320 x 180).
# Uso: python3 ruedas.py [carpeta donde dejar las hojas para revisar]
import sys,os,glob,cv2,numpy as np
A=os.environ.get('DATOS','/home/claude/mckay-carscan/app/datos')+'/'; W,H=1280,720
AN=np.linspace(0,2*np.pi,48,endpoint=False); CA,SA=np.cos(AN),np.sin(AN)
def contorno(m):
    ys,xs=np.where(m>128); x0,x1=np.percentile(xs,.05),np.percentile(xs,99.95); c=np.array([np.where(m[:,i]>128)[0].max() if (m[:,i]>128).any() else 0 for i in range(W)],float)
    return x0,x1,np.convolve(np.pad(c,4,'edge'),np.ones(9)/9,'valid'),ys.min()
def apoyos(m):
    """Los tres lugares donde las cubiertas tocan el piso: adelante del otro lado, adelante de este lado y atrás."""
    x0,x1,c,arriba=contorno(m); w=x1-x0; ix=lambda f:int(x0+f*w)
    q=c[ix(.38):ix(.70)]; xf=ix(.38)+np.where(q>=q.max()-1.5)[0].mean(); lo=int(xf+.27*w); q=c[lo:ix(.985)]; d=q-np.linspace(q[0],q[-1],len(q)); k=int(np.argmax(d)); xr=lo+k if d[k]>3 else x0+.90*w
    q=c[ix(.05):ix(.30)]; xl=ix(.05)+np.where(q>=q.max()-1.5)[0].mean()
    return x0,x1,arriba,(xl,c[int(xl)]),(xf,c[int(xf)]),(xr,c[int(xr)])
def llanta(L,m,cx,cy,rx0,ry0):
    """La elipse donde lo claro de la llanta se corta contra lo negro de la cubierta."""
    g=cv2.GaussianBlur(L,(0,0),2.0); g=np.where(m>128,g,.03).astype(np.float32); mejor=(-9,)
    def puntaje(CX,CY,RY,Q):
        RX=RY*Q; v=[]
        for f in (.86,.94,1.07,1.15):
            x=np.clip((CX[:,None]+RX[:,None]*f*CA).round().astype(int),0,W-1); y=np.clip((CY[:,None]+RY[:,None]*f*SA).round().astype(int),0,H-1); v.append(g[y,x])
        den=np.maximum(v[0],v[1]); af=np.maximum(v[2],v[3]); d=np.clip(den-af,-.10,.22); return d.mean(1)+.10*((den-af)>.035).mean(1)-.35*np.clip(af-.20,0,1).mean(1)
    def rejilla(cxs,cys,rys,qs): return [z.ravel() for z in np.meshgrid(cxs,cys,rys,qs,indexing='ij')]
    q0=rx0/ry0; R=rejilla(np.arange(cx-32,cx+33,5),np.arange(cy-24,cy+25,5),np.arange(ry0-24,ry0+21,5),q0+np.array([-.07,-.035,0,.035,.07])); pen=lambda R:.0009*np.abs(R[0]-cx)+.0009*np.abs(R[1]-cy)+.0006*np.abs(R[2]-ry0)
    s=puntaje(*R)-pen(R); i=int(np.argmax(s)); a=[r[i] for r in R]
    R=rejilla(np.arange(a[0]-4,a[0]+5,1),np.arange(a[1]-4,a[1]+5,1),np.arange(a[2]-4,a[2]+5,1),a[3]+np.array([-.03,-.015,0,.015,.03])); s=puntaje(*R)-pen(R); i=int(np.argmax(s)); a=[r[i] for r in R]
    return a[0],a[1],a[2]*a[3],a[2],float(s[i])
def vidrios(im,m,x0,x1,arriba):
    """Por los vidrios de las fotos se ve un fondo claro: esos parches, que nunca tocan el borde del auto."""
    L=im.astype(np.float32).mean(2)/255; hs=cv2.cvtColor(im,cv2.COLOR_BGR2HSV); y0=arriba; zona=np.zeros((H,W),np.uint8)
    w=x1-x0; bajo=y0+(585-y0)*.36; cv2.fillPoly(zona,[np.int32([(x0+.16*w,bajo),(x0+.36*w,y0+8),(x0+.80*w,y0+8),(x0+.97*w,bajo-6),(x0+.60*w,bajo+16),(x0+.40*w,bajo+4)])],1)
    c=((L>.25)&(hs[...,1]<70)&(m>250)).astype(np.uint8); gx=cv2.GaussianBlur(L,(0,0),1.2); e=np.hypot(cv2.Sobel(gx,cv2.CV_32F,1,0),cv2.Sobel(gx,cv2.CV_32F,0,1)); c[(e>.13)]=0; c=cv2.morphologyEx(c,cv2.MORPH_OPEN,np.ones((5,5),np.uint8))
    borde=cv2.erode((m>128).astype(np.uint8),np.ones((3,3),np.uint8),iterations=7)==0; n,l,s,_=cv2.connectedComponentsWithStats(c,connectivity=4); o=np.zeros((H,W),np.uint8)
    dentro=np.bincount(l.ravel(),weights=zona.ravel(),minlength=n); toca=np.bincount(l.ravel(),weights=borde.ravel(),minlength=n)
    for i in range(1,n):
        # un parche de vidrio está entero arriba de la línea de las puertas y separado del borde y de la chapa
        if s[i,4]<260 or s[i,4]>42000 or toca[i]>0 or dentro[i]<.985*s[i,4]: continue
        z=l==i
        if L[z].std()>.12: continue
        az,ve,ro=im[z].astype(float).mean(0)      # el vidrio tira a verde; la chapa gris, no
        if ve-ro<max(4.0,.76*(az-ro)): continue
        o[z]=1
    return cv2.dilate(o,np.ones((7,7),np.uint8))
ALTO={'hatchback':1.48,'sedan':1.47,'coupe':1.36,'rural':1.48,'suv':1.66,'monovolumen':1.66,'pickup':1.80,'pickupchica':1.60,'utilitario':1.83,'furgon':2.35}      # altura común de cada forma, en metros: solo decide qué tan lejos se para
FORMA={'coupe':'coupe','rural':'rural','furgon':'furgon','monovolumen':'monovolumen','utilitario-chico':'utilitario'}
def marcar(id_,f,forma):
    im=cv2.imread(f+'.jpg'); m=cv2.imread(f+'-m.png',0)
    if im is None or m is None: return None
    if im.shape[:2]!=(H,W): im=cv2.resize(im,(W,H))
    if m.shape!=(H,W): m=cv2.resize(m,(W,H))
    x0,x1,ar,pl,pf,pr=apoyos(m); L=im.astype(np.float32).mean(2)/255
    a=llanta(L,m,pf[0]+32,pf[1]-107,52,77); b=llanta(L,m,pr[0]+30,pr[1]-88,28,64); v=vidrios(im,m,x0,x1,ar)
    alto=ALTO.get(forma,1.5); me=np.clip(alto*(x1-x0)/(pf[1]-ar)*1.36,3.2,6.2); claro=float(np.percentile(np.power(im.max(2)/255.,1.30)[m>240],72)); luz=float(np.clip(.55/max(claro,.05),1.05,1.60))
    return dict(id=id_,w=(a,b),c=(pl,pf,pr),x=(x0,x1),m=float(me),luz=luz,v=v,im=im,mm=m,ar=ar)
def lista():
    q={}
    for l in open(A+'cual-es.tsv',encoding='utf-8-sig'):
        p=l.rstrip('\r\n').split('\t')
        if len(p)>=5 and p[0][0]!='#': q[p[0]]=p[3]
    o=[]
    for t,d in (('autos-ci.tsv','autos-ci'),('autos.tsv','autos')):
        for l in open(A+t,encoding='utf-8-sig'):
            p=l.split('\t')
            if len(p)>=7 and p[0][0]!='#' and os.path.exists(A+d+'/'+p[0]+'.jpg'): o.append((p[0],A+d+'/'+p[0],q.get(p[0],'')or next((v for k,v in FORMA.items() if p[0].startswith(k)),'pickupchica' if p[0].startswith(('pickup-chica','pickup-compacta')) else 'pickup' if p[0].startswith('pickup') else 'suv' if p[0].startswith(('suv','todo')) else 'sedan' if p[0].startswith('sedan') else 'hatchback')))
    for k,f in (('sin-modelo','sedan'),('sin-modelo-hatchback','hatchback'),('sin-modelo-suv','suv'),('sin-modelo-pickup','pickup'),('sin-modelo-pickupchica','pickupchica'),('sin-modelo-utilitario','utilitario')): o.append((k,A+'autos/'+k,f))
    return o
if __name__=='__main__':
    hojas=sys.argv[1] if len(sys.argv)>1 else ''; T=['# McKay CarScan - dónde están las ruedas de cada auto, para mostrarlo en el garage. Lo hace herramientas/autos/ruedas.py. En píxeles de la foto (1280 x 720)','# id\tllanta de adelante x,y,rx,ry\tllanta de atrás\tapoyos: adelante del otro lado, adelante, atrás\tdesde,hasta\tmetros de ancho\tluz']; pag=[]; n=0; flojas=[]
    for id_,f,forma in lista():
        r=marcar(id_,f,forma)
        if r is None: print('FALTA',id_); continue
        g=lambda z:','.join('%.0f'%v for v in z); T.append('\t'.join([id_,g(r['w'][0][:4]),g(r['w'][1][:4]),' '.join(g(p) for p in r['c']),g(r['x']),'%.2f'%r['m'],'%.2f'%r['luz']]))
        if 'autos-ci' in f: cv2.imwrite(f+'-v.png',(cv2.resize(cv2.GaussianBlur(r['v'].astype(np.float32),(0,0),2),(320,180),interpolation=cv2.INTER_AREA)*15).round().astype(np.uint8)*17,[cv2.IMWRITE_PNG_COMPRESSION,9])
        if min(r['w'][0][4],r['w'][1][4])<.045: flojas.append((id_,round(r['w'][0][4],3),round(r['w'][1][4],3)))
        if hojas:
            z=r['im'].copy(); z[r['v']>0]=(z[r['v']>0]*.35+np.array([200,120,0])*.65).astype(np.uint8)
            for a in r['w']: cv2.ellipse(z,((float(a[0]),float(a[1])),(float(a[2]*2),float(a[3]*2)),0),(0,255,0),3)
            for p in r['c']: cv2.circle(z,(int(p[0]),int(p[1])),9,(0,0,255),-1)
            z=cv2.resize(z[60:600,100:1180],(384,192),interpolation=cv2.INTER_AREA); cv2.putText(z,id_.replace('ci-','')[:44],(4,12),0,.40,(0,255,255),1,cv2.LINE_AA); pag.append(z)
            if len(pag)==40: cv2.imwrite(f'{hojas}/h{n:02d}.jpg',np.vstack([np.hstack(pag[i:i+5]) for i in range(0,40,5)]),[cv2.IMWRITE_JPEG_QUALITY,82]); pag=[]; n+=1
    if pag: pag+=[np.zeros_like(pag[0])]*(40-len(pag)); cv2.imwrite(f'{hojas}/h{n:02d}.jpg',np.vstack([np.hstack(pag[i:i+5]) for i in range(0,40,5)]),[cv2.IMWRITE_JPEG_QUALITY,82])
    open(A+'garage.tsv','w',encoding='utf-8-sig',newline='\r\n').write('\n'.join(T)+'\n'); print(len(T)-2,'autos; flojas',flojas)

# MCKAY CARSCAN - De la imagen de cada auto saca las dos que usa la app: la foto con luz de estudio y el auto «por dentro».
# Copyright (c) 2026 PDC. GPL-3.0. Salen en app/datos/<carpeta>/: <id>.jpg (foto), <id>-m.png (recorte) y <id>-d.jpg (por dentro: blanco = luz).
# Uso: python3 por_dentro.py propias|siluetas [id...]  o  python3 por_dentro.py ci <carpeta de Carimagery>... [id...]   (si un auto está en dos carpetas, vale la última)
# «ci» necesita sr.py (agranda la foto cuatro veces con Real-ESRGAN, realesr-general-x4v3): está en el proyecto, en McKay-CarScan-modelos-programa.txt. Decir dónde quedó con PYTHONPATH.
import cv2,numpy as np,sys,os,glob,unicodedata
H4='/home/claude/mckay-carscan/'; AP=os.environ.get('SALIDA',H4+'app/datos')+'/'; W,H,K=1280,720,2
sys.path.insert(0,H4+'herramientas/autos')
def borde(m,dx,dy,w):
    M=np.float32([[1,0,dx],[0,1,dy]]); s=cv2.warpAffine(m,M,m.shape[::-1]); return cv2.GaussianBlur(np.clip(m-s,0,1),(0,0),w)*m
def cuerpo(a):   # solo el auto, sin la sombra del piso y con los huecos (vidrios) llenos
    m=(a>.90).astype(np.uint8); n,l,s,_=cv2.connectedComponentsWithStats(m); k=1+np.argmax(s[1:,4]); m=(l==k).astype(np.uint8)
    m=cv2.morphologyEx(m,cv2.MORPH_CLOSE,np.ones((25,25),np.uint8)); cs,_=cv2.findContours(m,cv2.RETR_EXTERNAL,cv2.CHAIN_APPROX_NONE); m=m.copy(); cv2.drawContours(m,cs,-1,1,-1); return m.astype(np.float32)
def sin_sombra(rgb,a,umbral):
    """La sombra del piso es negro puro: se saca lo negro que se toca con el aire de abajo, sin entrar en las ruedas."""
    H_,W_=a.shape; z=(rgb.max(2)*a<=umbral)&(a>.02); z[:int(H_*.45)]=False
    # solo entre las dos ruedas de este lado: la goma también es negra (las cuentas de dónde están son las de comun.puntos)
    m=a*255>235; ys,xs=np.where(m); x0,x1=np.percentile(xs,.05),np.percentile(xs,99.95); w=x1-x0
    c=np.array([np.where(m[:,i])[0].max() if m[:,i].any() else 0 for i in range(W_)],float); c=np.convolve(np.pad(c,4,'edge'),np.ones(9)/9,'valid'); ix=lambda f:int(x0+f*w)
    q=c[ix(.38):ix(.70)]; xf=ix(.38)+np.where(q>=q.max()-1.5)[0].mean(); lo=int(xf+.27*w); q=c[lo:ix(.985)]; d=q-np.linspace(q[0],q[-1],len(q)); k=int(np.argmax(d)); xr=lo+k if d[k]>3 else x0+.93*w
    Y,X=np.mgrid[0:H_,0:W_]; yf,yr=c[int(xf)],c[int(xr)]; ta=np.clip((X-xf)/(xr-xf),0,1); z&=Y>(yf-.075*w)*(1-ta)+(yr-.062*w)*ta; z[:,:int(xf+.02*w)]=False; z[:,int(xr-.01*w):]=False
    z&=((X-xf-.010*w)/(.080*w))**2+((Y-yf+.108*w)/(.113*w))**2>1; z&=((X-xr-.010*w)/(.060*w))**2+((Y-yr+.088*w)/(.093*w))**2>1
    afuera=(a<=.5); n,l,s,_=cv2.connectedComponentsWithStats((z|afuera).astype(np.uint8),connectivity=4); q=np.unique(l[afuera]); f=np.isin(l,q[q>0])&z
    f=cv2.morphologyEx(f.astype(np.uint8),cv2.MORPH_OPEN,np.ones((5,5) if W_>1000 else (3,3),np.uint8))>0
    a=a.copy(); a[cv2.dilate(f.astype(np.uint8),np.ones((3,3),np.uint8))>0]=0
    b=(a>.5).astype(np.uint8); n,l,s,_=cv2.connectedComponentsWithStats(b); k=1+np.argmax(s[1:,4])
    for i in range(1,n):
        if i!=k and s[i,1]>H_*.45: a[l==i]=0
    return a
def recorte(a):
    """Imágenes de Carimagery: el auto es opaco del todo y la sombra del piso no, así que el corte sale justo por el borde de la goma. a: lo opaco, ya agrandado."""
    b=(a>.945).astype(np.uint8); n,l,s,_=cv2.connectedComponentsWithStats(b); b=(l==1+np.argmax(s[1:,4])).astype(np.uint8); cs,_=cv2.findContours(b,cv2.RETR_EXTERNAL,cv2.CHAIN_APPROX_NONE); m=np.zeros_like(b); cv2.drawContours(m,cs,-1,1,-1)
    m=np.clip((cv2.GaussianBlur(m.astype(np.float32),(0,0),2.4)-.5)*1.9+.5,0,1); t=np.clip((np.arange(a.shape[0])/a.shape[0]-.45)/.06,0,1)[:,None].astype(np.float32); return a*(1-t)+m*t  # arriba (vidrios, antena) queda como vino
def encuadrar(rgb,al,escala,u):
    """Mismo lugar y tamaño que herramientas/autos/comun.py, al doble. rgb/al: la imagen agrandada «escala» veces; las medidas se sacan de la original."""
    a0=cv2.resize(al,None,fx=1/escala,fy=1/escala,interpolation=cv2.INTER_AREA)*255 if escala>1 else al*255
    ys,xs=np.where(a0>u); x0,x1=np.percentile(xs,.05),np.percentile(xs,99.95); y0,y1=np.percentile(ys,.05),ys.max()
    e=min(1040/(x1-x0),500/(y1-y0)); ox,oy=round(W/2-(x0+x1)/2*e),round(585-y1*e)
    M=np.float32([[e*K/escala,0,ox*K],[0,e*K/escala,oy*K]]); f=cv2.INTER_AREA if e*K/escala<1 else cv2.INTER_CUBIC
    def w(z,fl):
        q=e*K/escala
        if q<1: z=cv2.GaussianBlur(z,(0,0),.45/q)
        return cv2.warpAffine(z,M,(W*K,H*K),flags=cv2.INTER_CUBIC,borderMode=cv2.BORDER_CONSTANT)
    return np.clip(w(rgb,f),0,1),np.clip(w(al,f),0,1)
def relleno(rgb,a):  # el color se estira un poco afuera del borde, para que el recorte no traiga una línea oscura
    m=(a>.97).astype(np.float32); k=rgb*m[...,None]; w=m.copy()
    for _ in range(5):
        b=cv2.blur(k,(9,9)); bw=cv2.blur(w,(9,9)); n=(w==0)&(bw>1e-3); k[n]=b[n]/bw[n][:,None]; w[n]=1
    return k
def foto(c,m,brillo=1.):
    ys=np.where(m.max(1)>.5)[0]; y0,y1=ys[0],ys[-1]; t=np.clip((np.arange(m.shape[0])-y0)/(y1-y0),0,1)[:,None]; L=c.mean(2)
    med=float(np.median(L[m>.9])); q=float(np.percentile(L[m>.9],72))
    g=1.0
    if q<.36: g=np.log(.36)/np.log(max(q,.06))            # los autos negros se aclaran: si no, se pierden en el fondo
    c=np.power(np.clip(c,1e-4,1),max(.52,g)); L=c.mean(2)
    con=np.clip((c-.5)*1.22+.455,0,1)*(1.06-.60*t**1.25)[...,None]
    fil=(borde(m,0,9,4)*1.0+borde(m,0,4,1.6)*.9)*(1-t)**.8; alto=np.clip(L-.36,0,1)*(1-t)**.7
    lado=(borde(m,5,0,2.6)*.45+borde(m,-5,0,2.6)*.45)*(1-t)**.5
    return np.clip(con+(fil*.55)[...,None]+(alto*.50)[...,None]+(lado*.5)[...,None],0,1),q,g
def dentro(c,m,fuerte=1.):
    L=c.mean(2); g=cv2.GaussianBlur(L,(0,0),1.6); d=np.abs(cv2.GaussianBlur(L,(0,0),1.4)-cv2.GaussianBlur(L,(0,0),4.5)); gx=cv2.Scharr(g,cv2.CV_32F,1,0); gy=cv2.Scharr(g,cv2.CV_32F,0,1); e=np.sqrt(gx*gx+gy*gy)
    e=d*7.5+e*.16
    # misma cantidad de línea en todos: un auto oscuro tiene menos contraste que uno claro
    p=np.percentile(e[m>.9],93); f=np.clip(.62/max(p,.05),.75,2.6)*fuerte
    lin=np.clip(e*f-.03*f,0,1)**.85*m
    con=borde(m,0,6,2.2)*1.3+borde(m,0,-6,2.2)*.9+borde(m,6,0,2.2)*.9+borde(m,-6,0,2.2)*.9+borde(m,0,26,16)*.35+borde(m,22,0,16)*.3+borde(m,-22,0,16)*.3
    return np.clip(lin*.62+con*.8+m*.045+m*np.clip(L-.25,0,1)*.16,0,1),f
def guardar(carpeta,id_,c,a,fuerte=1.):
    m=cv2.GaussianBlur(cuerpo(a),(0,0),1.2); al=np.minimum(a,cv2.GaussianBlur(cv2.dilate(m,np.ones((5,5),np.uint8)),(0,0),1.))
    # antenas y espejos finos: lo opaco que quedó afuera del cuerpo, si está pegado
    ex=((a>.6)&(cv2.dilate(m,np.ones((61,61),np.uint8))>.5)).astype(np.float32); al=np.maximum(al,cv2.GaussianBlur(ex,(0,0),.8)*a*(m<.5))
    # adentro del auto no hay agujeros: lo transparente (los vidrios) se ve sobre un fondo oscuro
    d=np.array([.165,.145,.125],np.float32); k=(m>.5)[...,None]; c=np.where(k,c*a[...,None]+d*(1-a[...,None]),relleno(c,a)); al=np.maximum(al,np.where(cv2.erode(m,np.ones((3,3),np.uint8))>.9,1,0))
    F,q,g=foto(c,m); F=np.maximum(F,(m*.030)[...,None]*np.array([1.15,1.,.85],np.float32)+F*.985); D,f=dentro(c,m,fuerte)
    r=lambda z: cv2.resize(z,(W,H),interpolation=cv2.INTER_AREA)
    o=AP+carpeta+'/'; os.makedirs(o+'mini',exist_ok=True); F8=(np.clip(r(F),0,1)*255+.5).astype(np.uint8); A8=(np.clip(r(al),0,1)*255+.5).astype(np.uint8); D8=(np.clip(r(D),0,1)*255+.5).astype(np.uint8)
    F8[cv2.dilate(A8,np.ones((17,17),np.uint8))==0]=0
    cv2.imwrite(o+id_+'.jpg',F8,[cv2.IMWRITE_JPEG_QUALITY,88,cv2.IMWRITE_JPEG_SAMPLING_FACTOR,cv2.IMWRITE_JPEG_SAMPLING_FACTOR_444]); cv2.imwrite(o+id_+'-m.png',A8//4*4,[cv2.IMWRITE_PNG_COMPRESSION,9]); cv2.imwrite(o+id_+'-d.jpg',D8,[cv2.IMWRITE_JPEG_QUALITY,86])
    s=lambda z: cv2.resize(z,(480,270),interpolation=cv2.INTER_AREA)
    # las chicas: la foto con el recorte adentro (png)
    cv2.imwrite(o+'mini/'+id_+'.jpg',s(F8),[cv2.IMWRITE_JPEG_QUALITY,88]); cv2.imwrite(o+'mini/'+id_+'-m.png',s(A8)//4*4,[cv2.IMWRITE_PNG_COMPRESSION,9]); cv2.imwrite(o+'mini/'+id_+'-d.jpg',s(D8),[cv2.IMWRITE_JPEG_QUALITY,86])
    print(id_,'brillo %.2f gamma %.2f línea %.2f'%(q,g,f),flush=True)
def propias(solo):
    from datos import DIS
    for d in DIS:
        if solo and d[0] not in solo: continue
        f='/tmp/s3/izq/'+d[2]+'.png'
        if not os.path.exists(f): print('FALTA',d[0],d[2]); continue
        im=cv2.imread(f,-1).astype(np.float32)/255; a=im[...,3]; a=np.where(a>250/255,a,0)*1.0; a=np.maximum(a,im[...,3]*(cv2.dilate((a>0).astype(np.uint8),np.ones((3,3),np.uint8))>0))
        a=sin_sombra(im[...,:3],a,5/255); c,al=encuadrar(im[...,:3],a,1,250); guardar('autos',d[0],c,al)
def ci(solo):
    from sr import up
    from reglas_ci import MALAS,REGLAS,EXTRAS,_id
    usadas={l.split('|')[4] for l in REGLAS.split('\n') if '|ci-' in l}|set(EXTRAS)
    carpetas=[x for x in sys.argv[2:] if os.path.isdir(x)]; solo=solo-set(carpetas); hay={}
    for d in carpetas:
        for f in sorted(glob.glob(d+'/*/*.png')): n=unicodedata.normalize('NFC',os.path.basename(f)[:-4]); hay[_id(n)]=(n,f)
    for i,(n,f) in sorted(hay.items()):
        if i not in usadas or n in MALAS or (solo and i not in solo): continue
        im=cv2.imread(f,-1); rgb=im[...,:3].astype(np.float32); al=recorte(np.clip(cv2.resize(im[...,3].astype(np.float32)/255,None,fx=4,fy=4,interpolation=cv2.INTER_CUBIC),0,1)); a=cv2.resize(al,(im.shape[1],im.shape[0]),interpolation=cv2.INTER_AREA)
        v=relleno(rgb/255,a); b=(cuerpo(np.where(a>.5,1,0).astype(np.float32))>.5)[...,None]; v=np.where(b&(a[...,None]<.97),rgb/255,v); r=up(v*255); c,al=encuadrar(r,al,4,235); guardar('autos-ci',i,c,al)
def siluetas(solo):
    sys.path.insert(0,H4+'herramientas/siluetas'); import siluetas as S
    g=lambda z: np.clip(cv2.resize(z,(W*K,H*K),interpolation=cv2.INTER_CUBIC),0,1)
    for n,q in S.FORMAS.items():
        (cx,cy,ra,rb),(dx,dy,rc,rd)=q['ruedas']; X0,Y0=q['cuerpo'][0][1][0]; X1,Y1=q['cuerpo'][-1][1][-1]
        abajo=[('r',[(X1,Y1),(dx+2,dy+rd-2),(dx-rc*.7,dy+rd*.72),(dx-rc*1.05,dy+rd*.45)]),('r',[(cx+ra*1.05,cy+rb*.42),(cx+ra*.5,cy+rb*.7),(cx-ra*.5,cy+rb*.75),(cx-ra,cy+rb*.58)]),('c',[(cx-ra-4,cy+rb*.5),(cx-ra-50,cy+rb*.5-4),((X0+cx-ra)/2-20,cy+rb*.32),(X0+14,Y0+16),(X0,Y0)])]
        cu=g(S.llena(q['cuerpo']+abajo)); R=[(g(S.rueda(*r)),g(S.rueda(r[0],r[1],r[2]*.70,r[3]*.70)),g(S.rueda(r[0],r[1],r[2]*.20,r[3]*.20)),g(S.rueda(r[0],r[1],r[2]*1.17,r[3]*1.17))) for r in q['ruedas']]
        y=np.linspace(0,1,H*K)[:,None]; c=np.ones((H*K,W*K),np.float32)*(.52-.30*np.clip((y-.12)/.6,0,1)); a=cu.copy()
        for v in q['vidrios']: m=g(S.llena([v])); c=c*(1-m)+.15*m
        for ar,ll,ce,pa in R:
            c=c*(1-pa)+.10*pa; a=np.maximum(a,ar); c=c*(1-ar)+.16*ar; c=c*(1-ll)+.34*ll; c=c*(1-ce)+.12*ce
        guardar('autos',n,np.dstack([c*1.04,c,c*.94]).astype(np.float32),a.astype(np.float32),.62)
if __name__=='__main__': {'siluetas':siluetas,'propias':propias,'ci':ci}[sys.argv[1]](set(sys.argv[2:]))

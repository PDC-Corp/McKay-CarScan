# Imágenes de carimageryapi.com para la app: mismo fondo que las propias, y tablas aparte.
# Las imágenes NO se suben al repositorio (sus términos no dejan repartirlas): quedan en app/datos/autos-ci/, que git ignora.
# Uso: python3 armar_ci.py <carpeta "Autos Carimagery">
import sys,os,re,unicodedata
import numpy as np
from PIL import Image,ImageFilter
from reglas_ci import MALAS,REGLAS
ORI=sys.argv[1]; AP='../../app/datos/'; os.makedirs(AP+'autos-ci',exist_ok=True); W,H=1280,720
y,x=np.mgrid[0:H,0:W].astype(np.float32); r=np.clip(np.hypot((x-W*.5)/(W*.56),(y-H*.76)/(H*.34)),0,1); t=(1-r)**1.6
F=np.array([0x15,0x1A,0x1F],np.float32)+(np.array([0x36,0x44,0x51],np.float32)-np.array([0x15,0x1A,0x1F],np.float32))*t[...,None]
rng=np.random.default_rng(1); F=np.where(t[...,None]>0,F+rng.uniform(-.5,.5,(H,W,1)),F); fondo=Image.fromarray(np.clip(F+.5,0,255).astype(np.uint8)).convert('RGBA')
def ident(n): return 'ci-'+re.sub('[^a-z0-9]+','-',unicodedata.normalize('NFD',n).encode('ascii','ignore').decode().lower()).strip('-')
def puntos(a):
    m=a>235; ys,xs=np.where(m); x0,x1,y0,y1=np.percentile(xs,.05),np.percentile(xs,99.95),np.percentile(ys,.05),ys.max(); w,h=x1-x0,y1-y0
    c=np.array([np.where(m[:,i])[0].max() if m[:,i].any() else 0 for i in range(m.shape[1])],float); c=np.convolve(np.pad(c,4,'edge'),np.ones(9)/9,'valid')
    ix=lambda f:int(x0+f*w); s=c[ix(.38):ix(.70)]; xf=ix(.38)+np.where(s>=s.max()-1.5)[0].mean(); yf=c[int(xf)]
    lo=int(xf+.27*w); s=c[lo:ix(.985)]; xr=lo+np.where(s>=s.max()-1.5)[0].mean()
    # el máximo puede ser el borde izquierdo (zócalo en bajada): se busca la rueda como bulto sobre la recta
    d=s-np.linspace(s[0],s[-1],len(s)); k=int(np.argmax(d)); xr=lo+k if d[k]>3 else x0+.93*w; yr=c[int(xr)]
    zo=lambda f:(xf+f*(xr-xf),c[int(xf+f*(xr-xf))])
    p={'motor':(x0+.30*w,y0+.355*h),'bateria':(x0+.47*w,y0+.385*h),'airbag':(x0+.52*w,y0+.24*h),'frenos':(xf+.022*w,yf-.112*w),'tanque':(min(xr+.012*w,x1-.05*w),yr-.215*w)}
    a_,b_=zo(.42),zo(.68); p['caja']=(a_[0],a_[1]-.012*w); p['escape']=(b_[0],b_[1]-.012*w); p['red']=(xf+.56*(xr-xf),zo(.56)[1]-.17*w); return p
filas=[]; usadas={q for q in (l.split('|')[4] for l in REGLAS.strip().split('\n'))}
for m in sorted(os.listdir(ORI)):
    if not os.path.isdir(os.path.join(ORI,m)): continue
    for f in sorted(os.listdir(os.path.join(ORI,m))):
        n=unicodedata.normalize('NFC',f[:-4]); id_=ident(n)
        if id_ not in usadas: continue
        assert n not in MALAS,n
        im=Image.open(os.path.join(ORI,m,f)).convert('RGBA'); A=np.array(im).astype(np.float32); h0,w0=A.shape[:2]
        a=A[...,3]; ys,xs=np.where(a>235); x0,x1,y0,y1=xs.min(),xs.max(),ys.min(),ys.max()
        e=min(1040/(x1-x0),500/(y1-y0)); B=Image.fromarray(A.astype(np.uint8)).resize((round(w0*e),round(h0*e)),Image.LANCZOS)
        al=B.getchannel('A'); B=B.convert('RGB').filter(ImageFilter.UnsharpMask(1.6,70,2)).convert('RGBA'); B.putalpha(al)
        ox,oy=round(W/2-(x0+x1)/2*e),round(585-y1*e); c=fondo.copy(); c.alpha_composite(B.crop((max(0,-ox),max(0,-oy),min(B.width,W-ox),min(B.height,H-oy))),(max(0,ox),max(0,oy)))
        c.convert('RGB').save(AP+f'autos-ci/{id_}.jpg',quality=88,subsampling=0)
        p=puntos(np.array(Image.fromarray(a.astype(np.uint8))))
        filas.append('\t'.join([id_,n,n,' '.join('%s:%.4f,%.4f'%(z,(q[0]*e+ox)/W,(q[1]*e+oy)/H) for z,q in p.items()),'Carimagery','Términos de carimageryapi.com','https://carimageryapi.com']))
        usadas.discard(id_)
print('faltan imágenes de:',usadas or 'ninguna')
def esc(n,t): open(AP+n,'wb').write(t.replace('\n','\r\n').encode('utf-8-sig'))
esc('autos-ci.tsv','# McKay CarScan - imágenes de carimageryapi.com (app\\datos\\autos-ci\\<id>.jpg). No están en el repositorio: si falta la imagen, se usa la propia.\n# id\tetiqueta\tmodelo de la imagen\tpuntos\tautor\tlicencia\tenlace\n'+'\n'.join(filas)+'\n')
esc('disenos-ci.tsv','# McKay CarScan - imagen de Carimagery por modelo y año. Van antes que disenos.tsv. * = cualquiera; 0 = no se sabe el año.\n# marca\tmodelo\tanios\tcarroceria\timagen\n'+REGLAS.strip().replace('|','\t')+'\n')
print(len(filas),'imágenes,',sum(os.path.getsize(AP+'autos-ci/'+q) for q in os.listdir(AP+'autos-ci'))//1024,'KB')

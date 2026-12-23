# Fondo de vidriera, puntos de cada zona y tabla "qué auto es cada imagen": lo usan armar_ci.py y armar_propias.py
import re,unicodedata
import numpy as np
from PIL import Image,ImageFilter
AP='../../app/datos/'; W,H=1280,720
y,x=np.mgrid[0:H,0:W].astype(np.float32); r=np.clip(np.hypot((x-W*.5)/(W*.56),(y-H*.76)/(H*.34)),0,1); t=(1-r)**1.6
F=np.array([0x15,0x1A,0x1F],np.float32)+(np.array([0x36,0x44,0x51],np.float32)-np.array([0x15,0x1A,0x1F],np.float32))*t[...,None]
rng=np.random.default_rng(1); F=np.where(t[...,None]>0,F+rng.uniform(-.5,.5,(H,W,1)),F); fondo=Image.fromarray(np.clip(F+.5,0,255).astype(np.uint8)).convert('RGBA')
def ident(n): return 'ci-'+re.sub('[^a-z0-9]+','-',unicodedata.normalize('NFD',n).encode('ascii','ignore').decode().lower()).strip('-')
def puntos(a,u=235):
    m=a>u; ys,xs=np.where(m); x0,x1,y0,y1=np.percentile(xs,.05),np.percentile(xs,99.95),np.percentile(ys,.05),ys.max(); w,h=x1-x0,y1-y0
    c=np.array([np.where(m[:,i])[0].max() if m[:,i].any() else 0 for i in range(m.shape[1])],float); c=np.convolve(np.pad(c,4,'edge'),np.ones(9)/9,'valid')
    ix=lambda f:int(x0+f*w); s=c[ix(.38):ix(.70)]; xf=ix(.38)+np.where(s>=s.max()-1.5)[0].mean(); yf=c[int(xf)]
    lo=int(xf+.27*w); s=c[lo:ix(.985)]; xr=lo+np.where(s>=s.max()-1.5)[0].mean()
    # el máximo puede ser el borde izquierdo (zócalo en bajada): se busca la rueda como bulto sobre la recta
    d=s-np.linspace(s[0],s[-1],len(s)); k=int(np.argmax(d)); xr=lo+k if d[k]>3 else x0+.93*w; yr=c[int(xr)]
    zo=lambda f:(xf+f*(xr-xf),c[int(xf+f*(xr-xf))])
    p={'motor':(x0+.30*w,y0+.355*h),'bateria':(x0+.47*w,y0+.385*h),'airbag':(x0+.52*w,y0+.24*h),'frenos':(xf+.022*w,yf-.112*w),'tanque':(min(xr+.012*w,x1-.05*w),yr-.215*w)}
    a_,b_=zo(.42),zo(.68); p['caja']=(a_[0],a_[1]-.012*w); p['escape']=(b_[0],b_[1]-.012*w); p['red']=(xf+.56*(xr-xf),zo(.56)[1]-.17*w); return p
def componer(im,u=235,nitidez=0):
    """Pone el auto en el fondo, siempre del mismo tamaño y a la misma altura. Devuelve la imagen y los puntos."""
    A=np.array(im); a=A[...,3]; ys,xs=np.where(a>u); x0,x1=np.percentile(xs,.05),np.percentile(xs,99.95); y0,y1=np.percentile(ys,.05),ys.max()
    e=min(1040/(x1-x0),500/(y1-y0)); B=im.resize((round(im.width*e),round(im.height*e)),Image.LANCZOS)
    if nitidez: al=B.getchannel('A'); B=B.convert('RGB').filter(ImageFilter.UnsharpMask(1.6,nitidez,2)).convert('RGBA'); B.putalpha(al)
    ox,oy=round(W/2-(x0+x1)/2*e),round(585-y1*e); c=fondo.copy(); c.alpha_composite(B.crop((max(0,-ox),max(0,-oy),min(B.width,W-ox),min(B.height,H-oy))),(max(0,ox),max(0,oy)))
    p=puntos(a,u); return c.convert('RGB'),' '.join('%s:%.4f,%.4f'%(z,(q[0]*e+ox)/W,(q[1]*e+oy)/H) for z,q in p.items())
def guardar(im,carpeta,id_):
    import os
    os.makedirs(AP+carpeta+'/mini',exist_ok=True); im.save(AP+f'{carpeta}/{id_}.jpg',quality=88,subsampling=0); im.resize((480,270),Image.LANCZOS).save(AP+f'{carpeta}/mini/{id_}.jpg',quality=86)
def esc(n,t): open(AP+n,'wb').write(t.replace('\n','\r\n').encode('utf-8-sig'))
def cual_es():
    from reglas_ci import ES,ES_PROPIAS
    esc('cual-es.tsv','# McKay CarScan - qué auto es de verdad cada imagen. Sirve para avisar si es el modelo exacto o uno parecido. Años aproximados de esa forma.\n# imagen\tmarca\tmodelo\tcarroceria\tanios\taclaracion\n'+'\n'.join('\t'.join([k]+[x.replace('-2026','-hoy') for x in v]) for k,v in list(ES_PROPIAS.items())+list(ES.items()))+'\n')

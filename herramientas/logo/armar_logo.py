# MCKAY CARSCAN - Pasa el logo (frente del auto, cuatro estados de los faros) a los tamaños que usa la app y arma el ícono de Windows.
# Copyright (c) 2026 PDC. GPL-3.0. Uso: python3 armar_logo.py <carpeta con los PNG grandes> <carpeta app>
import sys,io,struct,cv2,numpy as np
from PIL import Image
D,A=sys.argv[1]+'/',sys.argv[2]+'/'
def macizo(n):
    # El auto lleva relleno casi negro: así las líneas claras también se ven sobre una barra de Windows blanca
    im=Image.open(D+n+'.png').convert('RGBA'); a=np.array(im)[...,3]; k=(a>60).astype(np.uint8); p=90; k=cv2.copyMakeBorder(k,p,p,p,p,cv2.BORDER_CONSTANT)
    k=cv2.morphologyEx(k,cv2.MORPH_CLOSE,cv2.getStructuringElement(cv2.MORPH_ELLIPSE,(121,121))); f=k.copy(); cv2.floodFill(f,None,(0,0),2); k=(f!=2).astype(np.uint8); k=cv2.dilate(k,cv2.getStructuringElement(cv2.MORPH_ELLIPSE,(17,17)))
    m=cv2.GaussianBlur(k.astype(np.float32),(0,0),2)[p-20:-p+20,p-20:-p+20]; h,w=m.shape; b=np.zeros((h,w,4),np.uint8); b[...,:3]=(9,14,18); b[...,3]=(m*255).astype(np.uint8)
    r=Image.fromarray(b); r.alpha_composite(im,(20,20)); return r.crop(r.getbbox())
def guardar(im,n,w): im=im.crop(im.getbbox()); im.resize((w,round(im.height*w/im.width)),Image.LANCZOS).save(A+'ui/logo/'+n+'.png')
for n in('blanco','celeste','rojo','apagado'):
    guardar(Image.open(D+n+'.png').convert('RGBA'),n,1000); guardar(Image.open(D+n+'-ch.png').convert('RGBA'),n+'-chico',200)
def cuadro(im,s,parte=1):
    w=round(s*parte); h=round(im.height*w/im.width); q=Image.new('RGBA',(s,s),(0,0,0,0)); q.alpha_composite(im.resize((w,h),Image.LANCZOS),((s-w)//2,(s-h)//2)); return q
ch,gr=macizo('blanco-ch'),macizo('blanco'); T=[]
for s in(16,20,24,32,40,48,64,128,256):
    q=cuadro(gr if s>=128 else ch,s)
    if s>64: b=io.BytesIO(); q.save(b,'PNG'); T.append((s,b.getvalue())); continue
    v=np.array(q)[::-1,:,[2,1,0,3]]; T.append((s,struct.pack('<IiiHHIIiiII',40,s,s*2,1,32,0,0,0,0,0,0)+v.tobytes()+bytes(((s+31)//32*4)*s)))      # los chicos, sin comprimir
o=struct.pack('<HHH',0,1,len(T)); p=6+16*len(T)
for s,d in T: o+=struct.pack('<BBBBHHII',s%256,s%256,0,0,1,32,len(d),p); p+=len(d)
open(A+'McKayCarScan.ico','wb').write(o+b''.join(d for _,d in T)); cuadro(gr,512).save(A+'logo.png')
guardar(gr,'informe',260)      # sobre papel blanco va con el relleno oscuro
Image.open(D+'fondo-faro.jpg').convert('RGB').resize((1280,720),Image.LANCZOS).save(A+'ui/logo/fondo-faro.jpg',quality=88)

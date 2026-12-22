# Arma las imágenes de la app (vidriera oscura + auto) y las tablas
import sys,json,os
sys.path.insert(0,'/tmp/s3'); from datos import *
from PIL import Image
import numpy as np
AP='/home/claude/mckay-carscan/app/datos/'; os.makedirs(AP+'autos',exist_ok=True); W,H=1280,720; h=round(W*.52); Y=34
y,x=np.mgrid[0:H,0:W].astype(np.float32); r=np.hypot((x-W*.5)/(W*.56),(y-H*.76)/(H*.34)); r=np.clip(r,0,1); t=(1-r)**1.6
a=np.array([0x15,0x1A,0x1F],np.float32); b=np.array([0x36,0x44,0x51],np.float32); F=a+(b-a)*t[...,None]
rng=np.random.default_rng(1); F=np.where(t[...,None]>0,F+rng.uniform(-.5,.5,(H,W,1)),F)
fondo=Image.fromarray(np.clip(F+.5,0,255).astype(np.uint8)).convert('RGBA')
anc=json.load(open('/tmp/s3/anclas.json')); DEF={'caja':[.497,.69],'escape':[.375,.70],'red':[.466,.455]}
filas=[]; falta=[]
for id_,et,k,nom,aut,lic,uid in DIS:
    src='/tmp/r3d/mb.png' if k=='mb' else f'/tmp/s3/fin/{k}.png'
    if not os.path.exists(src): falta.append(k); src=f'/tmp/s3/b1/{k}.png'
    if not os.path.exists(src): continue
    im=Image.open(src).convert('RGBA').resize((W,h),Image.LANCZOS); al=np.array(im).astype(np.float32)
    # la sombra se difumina hacia los bordes para que no se vea el corte de la imagen
    e=np.minimum(np.minimum(np.arange(W),W-1-np.arange(W))[None,:]/60,np.minimum(np.arange(h),(h-1-np.arange(h)))[:,None]/40); so=(al[...,:3].max(-1)<26)&(al[...,3]<250); al[...,3]=np.where(so,al[...,3]*np.clip(e,0,1),al[...,3]); im=Image.fromarray(al.astype(np.uint8))
    c=fondo.copy(); c.alpha_composite(im,(0,Y)); c.convert('RGB').save(AP+f'autos/{id_}.jpg',quality=88,subsampling=0)
    p={**DEF,**anc[k]}; filas.append('\t'.join([id_,et,nom,' '.join('%s:%.4f,%.4f'%(z,q[0],(q[1]*h+Y)/H) for z,q in p.items()),aut,lic,B+uid]))
w=lambda n,t:open(AP+n,'w',encoding='utf-8-sig',newline='').write(t.replace('\n','\r\n'))
cab=open(AP+'modelos.tsv','rb').read(6); print('modelos.tsv empieza',cab, b'\r\n' in open(AP+'modelos.tsv','rb').read())
def esc(n,t):
    d=open(AP+'modelos.tsv','rb').read(); bom=d[:3]==b'\xef\xbb\xbf'; crlf=b'\r\n' in d; t=t.replace('\n','\r\n') if crlf else t; open(AP+n,'wb').write((b'\xef\xbb\xbf' if bom else b'')+t.encode())
esc('autos.tsv','# McKay CarScan - imágenes de los autos (app\\datos\\autos\\<id>.jpg). Puntos: zona:x,y en fracción de la imagen.\n# id\tetiqueta\tmodelo de la imagen\tpuntos\tautor del modelo 3D\tlicencia\tenlace\n'+'\n'.join(filas)+'\n')
esc('disenos.tsv','# McKay CarScan - qué imagen le toca a cada modelo. Se usa la primera fila que coincide; * = cualquiera.\n# marca\tmodelo\tanios\tcarroceria\timagen\n'+MAP.replace('|','\t')+'\n')
print(len(filas),'imágenes; con vista previa:',falta); print(sum(os.path.getsize(AP+'autos/'+q) for q in os.listdir(AP+'autos'))//1024,'KB')

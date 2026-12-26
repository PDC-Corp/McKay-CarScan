# MCKAY CARSCAN - Agrega a cada parte de cada pieza el punto donde apoya su guía: el lugar de la parte más cercano al cartel, un poco hacia adentro.
# Copyright (c) 2026 PDC. GPL-3.0. Uso: python3 puntos.py <carpeta app/datos/piezas>   (reescribe los .txt: suma dos números al final de cada renglón)
import sys,glob,os,numpy as np
from PIL import Image
D=sys.argv[1]
# A mano: el del radiador va en la manguera de adelante, si no queda encimado con el módulo del ABS
FIJOS={('refrigeracion','agua'):(0.2310,0.4410)}
for f in sorted(glob.glob(os.path.join(D,'*.txt'))):
    b=open(f,'rb').read().decode('utf-8'); nl='\r\n' if '\r\n' in b else '\n'; sal=[]; W=800.; H=624.
    for r in b.split(nl):
        t=r.split(' ')
        if t[0]=='tam': W,H=float(t[1]),float(t[2])
        if len(t)<8 or t[0] in('tam','vista','pantalla'): sal.append(r); continue
        fijo=FIJOS.get((os.path.basename(f)[:-4],t[0]))
        if fijo: sal.append(' '.join(t[:8]+['%.4f'%q for q in fijo])); continue
        p=os.path.join(D,os.path.basename(f)[:-4]+'-'+t[0]+'-'+t[1]+'.png')
        x,y,w,h=map(float,t[2:6]); ax,ay=float(t[6])*W,float(t[7])*H; m=np.asarray(Image.open(p).convert('RGBA').resize((int(w),int(h))))
        rgb=m[...,:3].astype(int); a=m[...,3].astype(int); viva=a*(rgb.max(2)-rgb.min(2))//255      # lo que de verdad tiene color, no el resplandor
        k=viva>=max(6,0.55*viva.max()); ys,xs=np.nonzero(k)
        if not len(xs): print("sin color",p); sal.append(" ".join(t[:8]+t[6:8])); continue
        xs=xs+x; ys=ys+y
        d=(xs-ax)**2+(ys-ay)**2; i=d.argmin(); c=(xs-xs[i])**2+(ys-ys[i])**2<=18**2; px,py=xs[c].mean(),ys[c].mean()
        sal.append(' '.join(t[:8]+['%.4f'%(px/W),'%.4f'%(py/H)]))
    open(f,'wb').write(nl.join(sal).encode('utf-8'))

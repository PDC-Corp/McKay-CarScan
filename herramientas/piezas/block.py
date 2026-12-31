# McKay CarScan - El block prendido, para «Mala fama» (se pica o se raja). Copyright (c) 2026 PDC. GPL-3.0.
# Suma la parte «block» a un motor que ya tiene sus capas: dibuja el mismo motor apagado y con el block encendido, y se queda con lo que cambió.
# Uso: python3 block.py <carpeta app/datos/piezas> motor-l4        Después hay que correr puntos.py.
import os,sys,numpy as np,cv2
import capas as C
D,pieza=os.path.abspath(sys.argv[1]),sys.argv[2]; tmp=os.environ.get('TMPP','/tmp/capas'); os.makedirs(tmp,exist_ok=True); gris='3'*len(C.P[pieza][2])
def dibujar(nom,b):
    if b: os.environ['BLOCK']=b
    else: os.environ.pop('BLOCK',None)
    f='%s/%s-%s.png'%(tmp,pieza,nom); _,caja=C.pintar(pieza,gris,f,None); return np.clip(C.armar(f),0,1)
N=dibujar('block-n',''); A=dibujar('block-1','1'); V=dibujar('block-0','0'); B8=cv2.imread('%s/%s.jpg'%(D,pieza)).astype(np.float32)/255; L=[]
for col,o in (('v',V),('a',A),('r',C.enrojecer(A,(np.abs(A-N).max(-1)>.02).astype(np.float32)))):
    t=np.clip(B8+(o-N),0,1)                  # solo la diferencia, sobre la imagen que ya usa la app
    if col!='v': mk,_=C.naranja(t); t=np.clip(C.brillar(t,np.where(np.abs(o-N).max(-1)>.03,mk,0)*.55,col=='r'),0,1)
    x,y,w,h=C.recorte(B8,t,'%s/%s-block-%s.png'%(D,pieza,col)); L.append('block %s %d %d %d %d %.4f %.4f'%(col,x,y,w,h,.50,.42))
f='%s/%s.txt'%(D,pieza); b=open(f,encoding='utf-8',newline='').read(); nl='\r\n' if '\r\n' in b else '\n'
q=[r for r in b.split(nl) if r and not r.startswith('block ')]; open(f,'w',encoding='utf-8',newline='').write(nl.join(q+L)+nl)

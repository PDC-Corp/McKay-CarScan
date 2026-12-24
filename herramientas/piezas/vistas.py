# McKay CarScan - Último paso de las imágenes de las piezas. Copyright (c) 2026 PDC. GPL-3.0.
# Agrega a cada .txt la línea «vista»: qué pedazo de la imagen se muestra (la pieza con un margen y lugar arriba para los carteles).
# En el tablero, además, «pantalla»: el rectángulo donde van los km. Uso: python3 vistas.py <carpeta de capas.py> <app/datos/piezas>
import sys,os,glob,shutil,numpy as np,cv2
FONDO=np.array([29,25,21],np.int16)
def vista(d,p):
    L=[l for l in open('%s/%s.txt'%(d,p),encoding='utf-8').read().split('\n') if l and l.split()[0] not in('vista','pantalla')]
    b=cv2.imread('%s/%s.jpg'%(d,p)); H,W=b.shape[:2]; m=(np.abs(b.astype(np.int16)-FONDO).max(-1)>9).astype(np.uint8); m=cv2.morphologyEx(m,cv2.MORPH_OPEN,np.ones((3,3),np.uint8))
    ys,xs=np.where(m>0); x0,x1,y0,y1=xs.min(),xs.max()+1,ys.min(),ys.max()+1
    partes=[]
    for l in L[1:]:
        q=l.split()
        if q[0] not in partes: partes.append(q[0])
    mg=round(W*.03); x0-=mg; x1+=mg; y1+=mg; y0-=mg+(round(W*.055) if len(partes)>1 else 0)
    w,h=x1-x0,y1-y0
    if w/h<1.18: e=round(h*1.18)-w; x0-=e//2; w+=e                 # ni muy alta ni muy finita
    if w/h>1.62: e=round(w/1.62)-h; y0-=e//2; h+=e
    L.insert(1,'vista %d %d %d %d'%(x0,y0,w,h))
    if p=='tablero':
        z=b.astype(np.int16); c=((z[...,0]-z[...,2]>25)&(z.max(-1)>45)).astype(np.uint8); n,_,st,_=cv2.connectedComponentsWithStats(cv2.morphologyEx(c,cv2.MORPH_CLOSE,np.ones((5,5),np.uint8))); i=1+int(np.argmax(st[1:,4])); L.insert(2,'pantalla %d %d %d %d'%tuple(st[i,:4]))
    return L
if __name__=='__main__':
    d,s=sys.argv[1:3]; os.makedirs(s,exist_ok=True)
    for f in sorted(glob.glob(d+'/*.txt')):
        p=os.path.basename(f)[:-4]
        if p=='motor-v8': continue
        L=vista(d,p); open('%s/%s.txt'%(s,p),'w',encoding='utf-8',newline='\n').write('\n'.join(L)+'\n'); shutil.copy('%s/%s.jpg'%(d,p),s)
        for q in L:
            q=q.split()
            if len(q)==8: shutil.copy('%s/%s-%s-%s.png'%(d,p,q[0],q[1]),s)
        print(p,L[1],*([L[2]] if p=='tablero' else []))

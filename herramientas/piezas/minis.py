# McKay CarScan - Miniaturas de la pantalla «Piezas». Copyright (c) 2026 PDC. GPL-3.0.
# De cada pieza, cuatro: apagada (g), bien (v), para revisar (a) y falla (r), con todas sus partes. Uso: python3 minis.py <app/datos/piezas>
import sys,os,glob,numpy as np,cv2
W,H=452,300; F=np.array([29,25,21],np.uint8)
def pieza(d,p,color):
    L=[l.split() for l in open('%s/%s.txt'%(d,p),encoding='utf-8') if l.strip()]; b=cv2.imread('%s/%s.jpg'%(d,p)); h0,w0=b.shape[:2]; m=200
    c=np.empty((h0+2*m,w0+2*m,3),np.uint8); c[:]=F; c[m:m+h0,m:m+w0]=b
    for q in L:
        if len(q)!=8 or q[1]!=color: continue
        x,y,w,h=map(int,q[2:6]); i=cv2.imread('%s/%s-%s-%s.png'%(d,p,q[0],color),cv2.IMREAD_UNCHANGED); a=i[...,3:].astype(np.float32)/255
        z=c[m+y:m+y+h,m+x:m+x+w]; z[:]=(z*(1-a)+i[...,:3]*a+.5).astype(np.uint8)
    x,y,w,h=map(int,[q for q in L if q[0]=='vista'][0][1:]); c=c[m+y:m+y+h,m+x:m+x+w]; k=min((W-12)/w,(H-12)/h); c=cv2.resize(c,None,fx=k,fy=k,interpolation=cv2.INTER_AREA)
    o=np.empty((H,W,3),np.uint8); o[:]=F; y0,x0=(H-c.shape[0])//2,(W-c.shape[1])//2; o[y0:y0+c.shape[0],x0:x0+c.shape[1]]=c; return o
if __name__=='__main__':
    d=sys.argv[1]; os.makedirs(d+'/mini',exist_ok=True); n=0
    for f in sorted(glob.glob(d+'/*.txt')):
        p=os.path.basename(f)[:-4]
        for c in 'gvar': cv2.imwrite('%s/mini/%s-%s.jpg'%(d,p,c),pieza(d,p,c),[cv2.IMWRITE_JPEG_QUALITY,86]); n+=1
    print(n,'miniaturas')

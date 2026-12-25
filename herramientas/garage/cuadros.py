# MCKAY CARSCAN - El garage de atrás de las pantallas (ver LEEME.md). Copyright (c) 2026 PDC. GPL-3.0
import sys,os; sys.path.insert(0,'/tmp/d')
from tono import *
from noche import espejo,T,ss,gb as gbl
R='/tmp/d/r3/'; O='/tmp/d/pag3/img/'; W,H=2088,1520; EXP,BR=1.02,.62
G={k:leer(f'{R}{k}.exr') for k in ('nada','w','g0','g1','g2','g3','g4')}; E=G['nada']; sol={k:np.maximum(G[k]-E,0) for k in G if k!='nada'}
base=E+sum(sol.values()); gr=lambda l:cv2.resize(l,(W,H),interpolation=cv2.INTER_CUBIC if l.shape[1]<W else cv2.INTER_AREA)
sys.path.insert(0,'/tmp/sr'); sr=__import__([f[:-3] for f in os.listdir('/tmp/sr') if f.endswith('.py')][0])
def fino(im,k=.75): return k*cv2.resize(sr.up((im*255).astype(np.uint8)),(W,H),interpolation=cv2.INTER_AREA)+(1-k)*np.clip(gr(im),0,1)
hay=os.path.exists(R+'todo.exr'); fin=fino(tono(leer(R+'todo.exr') if hay else base,EXP,BR)); con=fino(tono(leer(R+'fin.exr'),EXP,BR),.55)
alt=np.linspace(0,1,H,dtype=np.float32)[:,None,None]; cie=1-.60*np.clip(1.25-alt/.25,0,1)
xx=np.linspace(-1,1,W,dtype=np.float32)[None,:,None]; yy=np.linspace(-1,1,H,dtype=np.float32)[:,None,None]; vi=1-.30*np.clip((xx*.9)**2+(yy*.85)**2-.35,0,1)      # bordes apenas más oscuros
def luz(im): return np.clip(im*(cie+(1-cie)*np.clip((im-.72)/.22,0,1))*vi,0,1)
def sal(n,im,w=1566,q=84): im=cv2.resize(im,(w,int(w*H/W)),interpolation=cv2.INTER_AREA); cv2.imwrite(O+n+'.webp',(np.clip(im,0,1)*255+.5).astype(np.uint8),[cv2.IMWRITE_WEBP_QUALITY,q])
tb=tono(base,EXP,BR); ac=E+sol['w']; l=[('g0',ac)]
for i,k in enumerate(('g0','g1','g2','g3')): ac=ac+sol[k]; l.append((f'g{i+1}',ac))
for n,x in l: sal(n,luz(fin*np.clip(gr(np.clip((tono(x,EXP,BR)+.004)/(tb+.004),0,1.15)),0,1.15)),q=80)
sal('ga',luz(fin),w=2088,q=88); C=luz(con); sal('gf',C,w=2088,q=88)
# el pedazo de piso con la sombra y el reflejo, para que acompañe a la camioneta mientras entra
r=cv2.imread('/tmp/d/w3/ru.webp',-1); c=cv2.imread('/tmp/d/w3/ca.webp',-1); m=np.maximum(r[...,3],c[...,3]).astype(np.float32)/255; m=np.pad(cv2.resize(m,(2560,1600)),((0,300),(0,0)))
e,dist=espejo(np.dstack([m,m]),T['raptor']['C']); e=e[...,0]; s=np.zeros((1900,2560),np.float32); (ax,ay),(bx,by),(cx,cy)=T['raptor']['C']; cv2.fillPoly(s,[np.int32(np.array([(ax-70,ay-20),(ax+40,ay+14),(bx-60,by+6),(bx+80,by+4),(cx+60,cy),(cx+20,cy-70),(bx,by-90),(ax-40,ay-70)])*2)],1)
a=1-(1-gbl(e,10))*(1-gbl(s,16)); a=np.clip(a*1.25-.12,0,1)*np.exp(-np.clip(dist,0,1e3)/1100); a=cv2.resize(a,(1280,950)); Y=np.linspace(0,1,950,dtype=np.float32)[:,None]; a*=ss(1,.93,Y)
k=1280/700; M=np.float32([[k/2,0,-424*k],[0,k/2,-241*k]]); p=cv2.warpAffine(C.astype(np.float32),M,(1280,950),flags=cv2.INTER_LINEAR,borderMode=cv2.BORDER_REPLICATE); X=np.linspace(0,1280,1280)[None]; a=a*ss(1133,1095,X).astype(np.float32)
cv2.imwrite(O+'pi.webp',(np.dstack([p,a])*255+.5).clip(0,255).astype(np.uint8),[cv2.IMWRITE_WEBP_QUALITY,84]); print('todo' if hay else 'sin todo',C.mean())

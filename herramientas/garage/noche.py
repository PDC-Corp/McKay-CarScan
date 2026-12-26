# MCKAY CARSCAN - El garage de atrás de las pantallas (ver LEEME.md). Copyright (c) 2026 PDC. GPL-3.0
import cv2,numpy as np,json
D='/home/claude/mckay-carscan/app/datos/autos-ci/'; O='/tmp/d/w/'; S=2
W,H=1280,800
T={
'hilux19':dict(id='ci-toyota-hilux-2019',g=1.12,R=[(418,282),(600,256),(602,275),(590,300),(570,320),(470,325),(430,322)],L=[(163,262),(203,276),(198,295),(188,312),(162,305)],P=[(516,300,13),(455,309,9),(180,295,9)],F=[(520,409,9),(154,390,7)],X=[[(513,370),(540,370),(540,448),(513,448)],[(141,352),(162,352),(162,424),(141,424)]],C=[(265,558),(620,585),(1005,526)],w=[(645,477,51,75),(1031,437,27,62)],V=[[(368,206),(505,103),(738,103),(688,214)],[(722,226),(765,108),(828,103),(833,220)],[(835,105),(900,105),(930,205),(858,216)]]),
'hilux18':dict(id='ci-toyota-hilux-2018',g=1.15,R=[(368,280),(545,249),(561,255),(558,280),(540,305),(520,316),(395,322)],L=[(150,265),(168,280),(160,300),(152,318),(130,314),(130,285)],P=[(469,293,13),(415,300,9),(146,297,9)],F=[(461,401,11),(126,390,7)],X=[],C=[(245,560),(600,585),(1000,536)],w=[(611,475,55,76),(1040,443,30,62)],V=None),
'ranger':dict(id='ci-ford-ranger-2024',g=1.15,R=[(455,262),(555,258),(583,268),(583,330),(560,350),(486,350),(490,325),(522,315),(522,282),(460,282)],L=[(172,259),(214,262),(212,280),(184,285),(182,320),(187,344),(163,344),(166,290)],P=[(551,278,8),(551,302,8),(181,278,6),(181,302,6)],F=[(531,407,6)],X=[],C=[(265,561),(640,585),(1030,531)],w=[(663,471,53,76),(1041,437,25,61)],V=None),
'raptor':dict(id='ci-ford-f-150-raptor-2018',g=1.15,R=[(508,262),(605,260),(615,270),(607,290),(596,310),(593,346),(520,350),(522,320),(558,318),(556,296),(525,292)],L=[(200,261),(228,264),(217,290),(217,347),(190,347),(198,300)],P=[(567,280,9),(570,332,8),(213,281,7),(211,330,6)],F=[],X=[],C=[(270,563),(655,585),(1040,536)],w=[(689,472,44,67),(1040,431,23,52)],V=None,A=[(298,263),(346,263),(392,263)]),
'p208':dict(id='ci-peugeot-208-2015',g=.62,R=[(0,0),(1,0),(1,1)],L=[(0,0),(1,0),(1,1)],P=[(-900,-900,1)],F=[],X=[],C=[(265,552),(655,586),(1030,512)],w=[(692,481,55,80),(1075,425,29,66)],V=None),
}
def poly(ps,b=0):
    m=np.zeros((H*S,W*S),np.uint8)
    for p in ps: cv2.fillPoly(m,[np.int32(np.array(p)*S)],255,cv2.LINE_AA)
    if b: m=cv2.GaussianBlur(m,(0,0),b)
    return m.astype(np.float32)/255
ss=lambda a,b,x:(lambda t:t*t*(3-2*t))(np.clip((x-a)/(b-a),0,1))
def gb(x,s):
    k=4 if s>16 else 1
    if k==1: return cv2.GaussianBlur(x,(0,0),s)
    y=cv2.resize(x,None,fx=1/k,fy=1/k,interpolation=cv2.INTER_AREA); return cv2.resize(cv2.GaussianBlur(y,(0,0),s/k),(x.shape[1],x.shape[0]))
def espejo(im,C):   # reflejo en el piso mojado: cada columna se da vuelta sobre la línea que une las ruedas
    h,w=im.shape[:2]; xs=np.arange(w,dtype=np.float32); (a,b),(c,d),(e,f)=[(x*S,y*S) for x,y in C]
    y0=np.where(xs<c,b+(xs-a)*(d-b)/(c-a),d+(xs-c)*(f-d)/(e-c)).astype(np.float32)
    yy,xx=np.mgrid[0:h,0:w].astype(np.float32); my=2*y0[None]-yy; r=cv2.remap(im,xx,my,cv2.INTER_LINEAR,borderMode=cv2.BORDER_CONSTANT)
    dist=(yy-y0[None])/S; r[dist<0]=0; return r,dist
def guardar(n,rgb,a,w=1700,q=88):
    x=np.dstack([np.clip(rgb,0,1),np.clip(a,0,1)]); x=cv2.resize(x.astype(np.float32),(w,int(w*H/W)),interpolation=cv2.INTER_AREA)
    cv2.imwrite(O+n+'.webp',(x*255+.5).astype(np.uint8),[cv2.IMWRITE_WEBP_QUALITY,q])
info={}
def main():
    for n,t in T.items():
        a=cv2.imread('/tmp/d/'+t['id']+'-x.png').astype(np.float32)/255; m=cv2.imread(D+t['id']+'-m.png',-1)
        m=cv2.resize(m,(W*S,720*S),interpolation=cv2.INTER_CUBIC).astype(np.float32)/255; m=ss(.45,.95,cv2.GaussianBlur(m,(0,0),1.5))
        z=np.zeros((H*S,W*S,3),np.float32); z[:720*S]=a; a=z; k=np.zeros((H*S,W*S),np.float32); k[:720*S]=m; m=k
        lum=a@np.array([.114,.587,.299],np.float32)
        lam=poly([t['R'],t['L']],1); ext=poly(t['X'],1) if t['X'] else 0*lam
        # noche: más contraste, sombras frías, la cola más oscura
        g=np.power(a,1.38)*t.get('g',1.0); g*=np.array([1.06,1.0,.93],np.float32)
        xx=np.linspace(0,1,W*S,dtype=np.float32)[None]; yy=np.linspace(0,1,H*S,dtype=np.float32)[:,None]
        g*=(1-.45*ss(.35,.95,xx))[...,None]*(1-.35*ss(.45,.75,yy))[...,None]
        if t['V']:   vid=poly(t['V'],2)
        else:        # vidrios: gris claro liso arriba del capó
            hs=cv2.cvtColor((a*255).astype(np.uint8),cv2.COLOR_BGR2HSV); vid=np.zeros_like(lum)
            vid[(lum>.38)&(hs[...,1]<60)]=1; vid*=poly([[(360,215),(500,95),(760,95),(700,218)],[(715,235),(765,105),(935,105),(960,215)]],2); vid=gb(vid,2)
        g*=(1-.80*vid*ss(.12,.45,lum))[...,None]
        e=ss(.50,.92,lum); emi=np.clip(lam*e+ext*ss(.55,.95,lum)*.9,0,1)
        g*=(1-.62*lam)[...,None]
        guardar(n+'-c',g,m)
        # luces: lo que ya era claro dentro del faro, más el proyector
        yp,xp=np.mgrid[0:H*S,0:W*S].astype(np.float32); pro=np.zeros_like(lum); hot=np.zeros_like(lum)
        for x,y,r in t['P']:
            d=np.hypot(xp-x*S,yp-y*S)/(r*S); pro+=np.clip(1.25-d,0,1)**.8*(d<1.4); hot+=np.exp(-(d/1.6)**2)
        for x,y,r in t['F']: d=np.hypot(xp-x*S,yp-y*S)/(r*S); pro+=np.exp(-(d/.8)**2)*.9
        core=np.clip(emi*.95+pro*np.maximum(lam,.0)+sum([np.exp(-(np.hypot(xp-x*S,yp-y*S)/(r*S*.8))**2) for x,y,r in t['F']],0*lum),0,1)*m
        bl=np.clip(gb(core,5)*.75+gb(core,18)*.9+gb(core,60)*1.6+gb(core,170)*2.6,0,1)
        st=cv2.resize(cv2.GaussianBlur(cv2.resize(np.clip(pro,0,1)*lam,None,fx=.25,fy=.25,interpolation=cv2.INTER_AREA),(0,0),sigmaX=75,sigmaY=1.1),(W*S,H*S))*1.2
        al=1-(1-core)*(1-np.clip(bl,0,.92))*(1-np.clip(st,0,.6))
        col=np.ones((H*S,W*S,3),np.float32)*np.array([1,.965,.90],np.float32); col=col*(1-core[...,None]*.6)+core[...,None]*.6
        if t.get('A'):
            am=sum([np.exp(-(np.hypot((xp-x*S)/2.2,yp-y*S)/(3.2*S))**2)+.35*np.exp(-(np.hypot(xp-x*S,yp-y*S)/(16*S))**2) for x,y in t['A']]); am=np.clip(am,0,1)
            col=col*(1-am[...,None])+am[...,None]*np.array([.25,.62,1.],np.float32); al=np.maximum(al,am)
        al=al*ss(0,.085,xx); guardar(n+'-l',col,al,q=84)
        # haz: resplandor en el aire y luz en el piso, adelante
        cx=(t['L'][0][0]+t['R'][0][0])/2; fx,fy=t['C'][0]
        hz=np.zeros_like(lum)
        for x,y,r in t['P'][:1]+t['P'][-1:]:
            dx=(xp/S-x); dy=(yp/S-y); u=-(dx*.93-dy*.36); v=dx*.36+dy*.93; u1=np.maximum(u,1)
            hz+=np.exp(-(v/(8+u1*.30))**2)*np.exp(-u1/330)*ss(0,150,u)*.30
        for x,y,rx,ry,p in [(fx-40,fy+62,300,46,.17),(fx-120,fy+84,330,60,.13),(fx+210,fy+58,220,40,.12),(fx-20,fy+80,620,105,.12)]:
            hz+=np.exp(-(((xp/S-x)/rx)**2+((yp/S-y)/ry)**2))*p
        rl,dist=espejo(np.dstack([al*np.clip(core+gb(core,8),0,1)]*1),t['C']); rl=cv2.GaussianBlur(np.squeeze(rl),(0,0),sigmaX=5,sigmaY=16)*np.exp(-np.clip(dist,0,1e3)/170)*.9
        hz=1-(1-np.clip(hz,0,.75))*(1-np.clip(rl,0,.8))
        ed=ss(0,.22,xx)*ss(1,.93,yy); hz*=ed   # no se corta en el borde
        guardar(n+'-h',np.ones_like(col)*np.array([1,.965,.91],np.float32),hz,w=900,q=80)
        # reflejo del cuerpo en el piso
        rf,dist=espejo(np.dstack([g*m[...,None],m]),t['C'])
        for i in range(4): rf[...,i]=cv2.GaussianBlur(rf[...,i],(0,0),sigmaX=2.4,sigmaY=6)
        fa=np.exp(-np.clip(dist,0,1e3)/95)*.50; al2=rf[...,3]*fa; rg=rf[...,:3]/np.maximum(rf[...,3:],.02)
        guardar(n+'-r',rg*1.1,al2*ss(1,.95,yy),w=1100,q=80)
        # llantas sueltas, para que giren
        ws=[]
        for i,(x,y,rx,ry) in enumerate(t['w']):
            d=np.hypot((xp/S-x)/rx,(yp/S-y)/ry); wm=ss(1.0,.94,d)*m; x0,x1,y0,y1=[int(v*S) for v in (x-rx-3,x+rx+3,y-ry-3,y+ry+3)]
            c=np.dstack([g,wm])[y0:y1,x0:x1]; cv2.imwrite(O+f'{n}-w{i}.webp',(np.clip(c,0,1)*255+.5).astype(np.uint8),[cv2.IMWRITE_WEBP_QUALITY,88]); ws.append([x,y,rx,ry])
        # líneas
        d=cv2.imread(D+t['id']+'-d.jpg',0).astype(np.float32)/255; q=np.zeros((800,1280),np.float32); q[:720]=d; q=cv2.resize(q,(W*S,H*S),interpolation=cv2.INTER_CUBIC)
        guardar(n+'-d',np.ones_like(col)*np.array([1,.97,.92],np.float32),np.clip(q*1.05,0,1)*m,w=1500,q=80)
        info[n]=dict(w=ws)
        # vista de control
        bg=np.zeros_like(g)+np.array([11,8,5],np.float32)/255; bg+=np.exp(-(((xp/S-640)/560)**2+((yp/S-600)/95)**2))[...,None]*np.array([.085,.07,.055],np.float32)
        def ov(b,c,a): return b*(1-a[...,None])+np.clip(c,0,1)*a[...,None]
        im=ov(bg,rg*1.1,al2); im=ov(im,np.array([1,.965,.91],np.float32),hz); im=ov(im,g,m); im=ov(im,col,al)
        cv2.imwrite(f'/tmp/d/v-{n}.png',cv2.resize((np.clip(im,0,1)*255).astype(np.uint8),(1280,800),interpolation=cv2.INTER_AREA)); print(n)
    json.dump(info,open(O+'info.json','w'))
if __name__=='__main__': main()

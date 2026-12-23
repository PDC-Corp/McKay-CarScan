import sys
src=open(__import__('os').path.dirname(__import__('os').path.abspath(__file__))+'/motor.py').read(); que=sys.argv[1]; est=[int(c) for c in sys.argv[2]]; sal0,W0,SP0=sys.argv[3],sys.argv[4],sys.argv[5]
sys.argv=['x','L4','0000',sal0,W0,SP0]
exec(src[:src.index('# ---------- cigüeñal')]); import random
A,B=src.index('# ---------- luces, cámara'),src.index('S.render.engine=')
VID=rayos('vid',(.36,.58,.85),.5,.03,2.0,.85); INOX=mat('inox',(.62,.63,.65),1,.22); HIE=mat('hierro',(.34,.35,.37),1,.30); NEG=mat('neg',(.035,.04,.046),0,.42,coat=.3); BRU=mat('bruto',(.42,.43,.45),1,.42)
def brillo(k,ef=None): 
    c=CE[k]; return mat('br%d'%random.randrange(10**6),c,0,.3,c,ef or {0:1.7,3:.35}.get(k,6))
def tin(k,base,ef=.5):
    return mat('ti%d'%random.randrange(10**6),base if k in(0,3) else tuple(.35*b+.65*c for b,c in zip(base,CE[k])),0,.5,CE[k],.03 if k in(0,3) else ef)
ROT=Matrix.Rotation(math.pi/2,4,'Y')
def torx(per,nom,m,mw=Matrix(),seg=96,bis=0,cerrar=False): return torno([(r,x) for x,r in per],nom,m,mw@ROT,seg,bis,cerrar)
def torarc(per,nom,m,a0,a1,mw=Matrix(),seg=110,gr=.03):
    bm=bmesh.new(); an=[]
    for x,r in per: an.append([bm.verts.new((x,r*math.sin(a0+(a1-a0)*k/seg),r*math.cos(a0+(a1-a0)*k/seg))) for k in range(seg+1)])
    for a,b in zip(an,an[1:]):
        for k in range(seg): bm.faces.new((a[k],a[k+1],b[k+1],b[k]))
    o=ob(bm,nom,m,mw); s=o.modifiers.new('s','SOLIDIFY'); s.thickness=gr; s.offset=0; b=o.modifiers.new('b','BEVEL'); b.width=.006; b.segments=2; b.limit_method='ANGLE'; b.angle_limit=math.radians(50); return o
def suave(pts,n=8):
    out=[]
    for (x0,r0),(x1,r1) in zip(pts,pts[1:]):
        for k in range(n): t=k/n; s=t*t*(3-2*t); out.append((x0+(x1-x0)*t,r0+(r1-r0)*s))
    return out+[pts[-1]]
def cable(pts,r=.035): tubo(pts,r,'cable',NEG)
def sonda(x,k,r=.24):
    M=Matrix.Translation((x,-.0,r-.03))@Matrix.Rotation(math.radians(16),4,'X'); torno([(.16,0),(.16,.09),(.10,.09),(.10,0)],'rosca',INOX,M,48,.012,True)
    torno([(0,-.20),(.055,-.20),(.07,-.17),(.07,0),(.105,0),(.105,.12),(0,.12)],'punta',HIE,M,40,.006)
    torno([(0,.10),(.175,.10),(.175,.22),(.16,.24),(0,.24)],'tuerca',INOX,M,6,.014)
    torno([(.176,.245),(.196,.245),(.196,.285),(.176,.285)],'luz',brillo(k),M,64,.004,True)
    torno([(0,.24),(.125,.24),(.125,.62),(.10,.66),(.10,.80),(0,.80)],'cuerpo',INOX if k in(0,3) else mat('sx',(1,.45,.1) if k==1 else (1,.2,.15),1,.25,CE[k],.35),M,48,.01)
    torno([(0,.78),(.085,.78),(.075,1.02),(0,1.04)],'capuchon',NEG,M,40,.01)
    p=[M@Vector(v) for v in ((0,0,1.0),(.05,.05,1.28),(.35,.25,1.45),(.75,.55,1.38))]; cable(p,.045); return M@Vector((0,0,1.62))
info=[]; MAL=[]
if que=='escape':
    ks1,kc,ks2=est
    a0,a1=math.radians(-20),math.radians(-20+262)   # abierto hacia la cámara y arriba
    per=suave([(-1.55,.24),(-1.02,.66)],14)+[(-1.0,.665),(1.0,.665)]+suave([(1.02,.66),(1.55,.24)],14)
    torarc(per,'carcasa',INOX,a0,a1,gr=.035); 
    for x in (-.98,.98): torx([(x-.03,.66),(x+.03,.66),(x+.03,.715),(x-.03,.715)],'aroc',HIE,seg=128,bis=.01,cerrar=True)
    # panal
    cel=.062; bm=bmesh.new(); pan=tin(kc,(.62,.56,.46),.13); dx=cel*math.sqrt(3); ny=int(.6/dx)+2; nz=int(.6/(1.5*cel))+2
    for j in range(-nz,nz+1):
        for i in range(-ny,ny+1):
            y=dx*(i+(.5 if j%2 else 0)); z=1.5*cel*j
            if math.hypot(y,z)>.585: continue
            frente=(-y*.80+z*.55); x_0=-.86 if frente<.06 else (-.86+min(1.15,(frente-.06)*3.2)); x_1=.86
            vs=[[bm.verts.new((x,y+cel*math.sin(math.radians(60*k)),z+cel*math.cos(math.radians(60*k)))) for k in range(6)] for x in (x_0,x_1)]
            for k in range(6): bm.faces.new((vs[0][k],vs[0][(k+1)%6],vs[1][(k+1)%6],vs[1][k]))
    o=ob(bm,'panal',pan,None,False); s=o.modifiers.new('s','SOLIDIFY'); s.thickness=.011; s.offset=0
    for x in (-.88,.88): torx([(x-.012,.60),(x+.012,.60),(x+.012,.632),(x-.012,.632)],'luzcat',brillo(kc),seg=128,cerrar=True)
    # caños
    torx([(-3.3,.24),(-1.53,.24),(-1.53,.205),(-3.3,.205)],'cano1',INOX,seg=80,cerrar=True); torx([(1.53,.24),(3.3,.24),(3.3,.205),(1.53,.205)],'cano2',INOX,seg=80,cerrar=True)
    for x in (-1.55,1.55): torx([(x-.03,.235),(x+.03,.235),(x+.03,.262),(x-.03,.262)],'sold',BRU,seg=64,bis=.01,cerrar=True)
    for x in (-3.3,3.3): torx([(x-.05,.21),(x+.05,.21),(x+.05,.40),(x-.05,.40)],'brida',HIE,seg=6,bis=.03,cerrar=True)
    p1=sonda(-2.35,ks1); p2=sonda(2.35,ks2); info=[(1,ks1,p1),(2,ks2,p2)]
    cenv,cam=(0,0,.35),(-62,20)
elif que=='freno':
    k=est[0]
    # disco ventilado
    def disco(x0,x1):
        bm=bmesh.new(); 
        torx([(x0,.62),(x0,1.42),(x1,1.42),(x1,.62)],'disco',mat('dis',(.78,.79,.81),.85,.34),seg=200,bis=.012,cerrar=True); bm.free()
    disco(-.13,-.045); disco(.045,.13)
    for i in range(44): t=2*math.pi*i/44; prisma([(-.012,.68),(.012,.68),(.012,1.39),(-.012,1.39)],-.05,.05,'aleta',HIE,Matrix.Rotation(t,4,'X'),0)
    for i in range(60):
        t=2*math.pi*i/60; r=.78+.27*(i%3)*.75+.03; cilx(.026,-.134,-.128,'agu',NEG,r*math.sin(t),r*math.cos(t),seg=20,bis=0)
    torx([(-.34,.0),(-.34,.46),(-.30,.52),(-.13,.60),(-.10,.64),(.10,.64),(.10,.0)],'campana',HIE,seg=120,bis=.02)
    torx([(-.44,.0),(-.44,.20),(-.40,.23),(-.33,.24)],'maza',INOX,seg=80,bis=.01)
    for i in range(5): t=2*math.pi*i/5; cilx(.045,-.62,-.33,'esp',INOX,.36*math.sin(t),.36*math.cos(t),seg=32)
    # corona del ABS y sensor
    torx([(.16,.60),(.26,.60),(.26,.74),(.16,.74)],'corona',INOX,seg=120,bis=.008,cerrar=True)
    for i in range(48): t=2*math.pi*i/48; prisma([(-.024,.74),(.024,.74),(.018,.80),(-.018,.80)],.165,.255,'d',INOX,Matrix.Rotation(t,4,'X'),.004)
    # mordaza
    MC=Matrix.Rotation(math.radians(52),4,'X'); col1=mat('mor',(.30,.32,.35),1,.33) 
    P=[(1.08*math.sin(math.radians(a)),1.08*math.cos(math.radians(a))) for a in range(-27,28,3)]+[(1.60*math.sin(math.radians(a)),1.60*math.cos(math.radians(a))) for a in range(27,-28,-3)]
    prisma(P,-.40,-.17,'mor1',col1,MC,.05,4); prisma(P,.17,.42,'mor2',col1,MC,.05,4)
    Q=[(1.45*math.sin(math.radians(a)),1.45*math.cos(math.radians(a))) for a in range(-22,23,2)]+[(1.61*math.sin(math.radians(a)),1.61*math.cos(math.radians(a))) for a in range(22,-23,-2)]
    prisma(Q,-.30,.30,'puente',col1,MC,.04,4)
    for a in (-12,12): cilx(.15,-.43,-.38,'pis',HIE,1.31*math.sin(math.radians(a)),1.31*math.cos(math.radians(a)),MC,48,bis=.02)
    pp=[(1.02*math.sin(math.radians(a)),1.02*math.cos(math.radians(a))) for a in range(-21,22,3)]+[(1.39*math.sin(math.radians(a)),1.39*math.cos(math.radians(a))) for a in range(21,-22,-3)]
    for s in (-1,1): prisma(pp,s*.135-.0,s*.185,'past',mat('pas',(.10,.075,.06),0,.8),MC,.008)
    # sensor de rueda (el que lee el ABS): se ve por transparencia
    MS=Matrix.Rotation(math.radians(-48),4,'X'); ini=len(col.objects)
    mm=mat('sen',(.05,.055,.06) if k in(0,3) else ((1,.30,.0) if k==1 else (1,.06,.04)),0,.45,CE[k],.05 if k in(0,3) else 1.6)
    torno([(0,.83),(.075,.83),(.075,1.10),(.12,1.12),(.12,1.34),(.08,1.38),(0,1.38)],'sensor',mm,MS@Matrix.Translation((.21,0,0)),40,.012); torno([(.122,1.16),(.142,1.16),(.142,1.20),(.122,1.20)],'luz',brillo(k),MS@Matrix.Translation((.21,0,0)),48,0,True)
    p=[MS@Vector(v) for v in ((.21,0,1.36),(.24,0,1.62),(.55,-.12,1.80),(1.05,-.25,1.76))]; cable(p,.04); info=[(0,k,MS@Vector((.21,0,1.62)))]; MAL=list(col.objects)[ini:]
    cenv,cam=(0,0,0),(-24,14)
elif que=='bateria':
    k=est[0]; vid=rayos('caja',(.36,.58,.85),.6,.05,1.9,.9); L_,A_,H_=1.55,.86,1.15
    prisma([(-A_,-H_),(A_,-H_),(A_,.62),(-A_,.62)],-L_,L_,'caja',vid,None,.06,4); prisma([(-A_-.05,.62),(A_+.05,.62),(A_+.05,.86),(-A_-.05,.86)],-L_-.05,L_+.05,'tapa',NEG,None,.05,4)
    prisma([(-.42,.86),(.10,.86),(.10,1.02),(-.42,1.02)],-1.0,1.0,'lomo',NEG,None,.05,4)
    pb=tin(k,(.34,.36,.40),.55); sepa=mat('sep',(.70,.74,.78),0,.5); pb2=mat('pb2',(.45,.47,.50),1,.35)
    for c_ in range(6):
        xc=-L_+.28+c_*(2*L_-.56)/5
        for j in range(8):
            x=xc-.175+j*.05; prisma([(-.74,-1.02),(.74,-1.02),(.74,.34),(-.74,.34)],x-.012,x+.012,'placa',pb if j%2 else pb2,None,.004,1)
        for y,q in ((-.45,1),(.45,-1)): prisma([(y-.10,.34),(y+.10,.34),(y+.10,.47),(y-.10,.47)],xc-.20,xc+.20,'peine',pb2,None,.02)
        if c_<5: prisma([(-A_+.03,-H_+.04),(A_-.03,-H_+.04),(A_-.03,.60),(-A_+.03,.60)],xc+(2*L_-.56)/10-.012,xc+(2*L_-.56)/10+.012,'pared',vid,None,.004,1)
        cilx(.0,0,0,'x',NEG) if False else torno([(0,1.02),(.10,1.02),(.10,1.05),(.07,1.065),(0,1.065)],'tapon',HIE,Matrix.Translation((xc*.62,-.16,0)),32,.01)
    for x,sg in ((-1.18,1),(1.18,-1)):
        M=Matrix.Translation((x,.42,0)); torno([(0,.86),(.23,.86),(.23,.92),(.155,.94),(.135,1.22),(0,1.22)],'borne',pb2,M,56,.014); torno([(.24,.875),(.27,.875),(.27,.915),(.24,.915)],'luzb',brillo(k),M,72,.0,True)
        rj=mat('bo%d'%sg,(.62,.03,.03) if sg>0 else (.02,.022,.025),0,.35,coat=.5)
        torno([(.137,.98),(.25,.98),(.25,1.14),(.137,1.14)],'borna',INOX,M,56,.02,True); prisma([(.20,1.0),(.62,1.0),(.62,1.12),(.20,1.12)],-.09,.09,'lengua',INOX,M,.02); torno([(0,1.10),(.06,1.10),(.06,1.19),(0,1.19)],'b2',HIE,M@Matrix.Translation((0,.42,0)),6,.01)
        tubo([M@Vector(v) for v in ((0,.60,1.06),(0,.95,1.10),(sg*-.12,1.35,.90),(sg*-.3,1.62,.45))],.085,'cab',rj); info.append((sg,k,M@Vector((0,0,1.55))))
    cenv,cam=(0,0,-.05),(-58,24)
S_=src[A:B].replace("cen=Vector((0,0,.95 if ban==1 else .75))","cen=Vector(cenv)").replace(src[src.index("az,el=(math"):src.index("; dis=27")],"az,el=math.radians(cam[0]),math.radians(cam[1])").replace("/2-.47)","/2-.5)").replace("(e-d)/.86","(e-d)/.92")
exec(S_)
if que=='freno': luz((-9,-1.5,2.5),900,5,5,(1,1,1)); luz((-6,-6,-3),260,5,2,(.8,.9,1))
exec(src[B:src.index('bpy.ops.render.render(write_still=True)\n')]); bpy.ops.render.render(write_still=True)
if MAL and est[0] in(1,2):
    for o in col.objects:
        if o.type in('MESH','CURVE') and o not in MAL: o.hide_render=True
    S.render.filepath=sal.replace('.png','-m.png'); bpy.ops.render.render(write_still=True)
json.dump([dict(i=i,k=k,x=wcv(S,c,p).x,y=1-wcv(S,c,p).y) for i,k,p in info],open(sal+'.json','w'))

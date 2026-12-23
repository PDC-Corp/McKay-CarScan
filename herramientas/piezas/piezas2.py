P1=open(__import__('os').path.dirname(__import__('os').path.abspath(__file__))+'/piezas.py').read(); exec(P1[:P1.index('info=[]; MAL=[]\nif que')]); info=[]; MAL=[]; EXTRA=[]
Tr=Matrix.Translation; Rx=lambda g:Matrix.Rotation(math.radians(g),4,'X'); Ry=lambda g:Matrix.Rotation(math.radians(g),4,'Y'); Rz=lambda g:Matrix.Rotation(math.radians(g),4,'Z')
_mat={}
def tk(k,base,ef=.13,metal=0,rug=.5):
    q=(k,base,ef,metal)
    if q not in _mat: _mat[q]=mat('tk%d'%len(_mat),base if k in(0,3) else tuple(.35*b+.65*c for b,c in zip(base,CE[k])),metal,rug,CE[k],.03 if k in(0,3) else ef)
    return _mat[q]
def caja3(M,sx,sy,sz,nom,m,bis=.04): return prisma([(-sy/2,-sz/2),(sy/2,-sz/2),(sy/2,sz/2),(-sy/2,sz/2)],-sx/2,sx/2,nom,m,M,bis,4)
def marco(pts,rr,m):
    c_=bpy.data.curves.new('mc','CURVE'); c_.dimensions='3D'; c_.bevel_depth=rr; c_.bevel_resolution=5; q=c_.splines.new('POLY'); q.points.add(len(pts)-2); q.use_cyclic_u=True
    for a_,b_ in zip(q.points,pts[:-1]): a_.co=(*b_,1)
    o=bpy.data.objects.new('mc',c_); col.objects.link(o); c_.materials.append(m)
def sondaM(M,k):
    global Matrix_
    Q=M@Tr((0,0,.21))@Rx(16)
    torno([(.16,0),(.16,.09),(.10,.09),(.10,0)],'rosca',INOX,Q,48,.012,True); torno([(0,-.05),(.105,-.05),(.105,.12),(0,.12)],'punta',HIE,Q,40,.006)
    torno([(0,.10),(.175,.10),(.175,.22),(.16,.24),(0,.24)],'tuerca',INOX,Q,6,.014); torno([(.176,.245),(.205,.245),(.205,.30),(.176,.30)],'luz',brillo(k),Q,64,.004,True)
    torno([(0,.24),(.125,.24),(.125,.62),(.10,.66),(.10,.80),(0,.80)],'cuerpo',INOX if k in(0,3) else mat('sx',(1,.45,.1) if k==1 else (1,.2,.15),1,.25,CE[k],.6),Q,48,.01); torno([(0,.78),(.085,.78),(.075,1.02),(0,1.04)],'cap',NEG,Q,40,.01)
    cable([Q@Vector(v) for v in ((0,0,1.0),(.04,.05,1.25),(.25,.22,1.42),(.55,.45,1.38))],.045); return Q@Vector((0,0,1.3))
def cata(M,k,l=1.0,a=(-20,242)):
    per=suave([(-l-.55,.24),(-l-.02,.66)],14)+[(-l,.665),(l,.665)]+suave([(l+.02,.66),(l+.55,.24)],14); torarc(per,'carcasa',INOX,math.radians(a[0]),math.radians(a[1]),M,gr=.035)
    for x in (-l+.02,l-.02): torx([(x-.03,.66),(x+.03,.66),(x+.03,.715),(x-.03,.715)],'aroc',HIE,M,seg=128,bis=.01,cerrar=True)
    cel=.066; bm=bmesh.new(); dx=cel*math.sqrt(3); ny=int(.6/dx)+2; nz=int(.6/(1.5*cel))+2; lp=l-.14
    for j in range(-nz,nz+1):
        for i in range(-ny,ny+1):
            y=dx*(i+(.5 if j%2 else 0)); z=1.5*cel*j
            if math.hypot(y,z)>.58: continue
            fr=(-y*.80+z*.55); x_0=-lp if fr<.06 else (-lp+min(1.3*lp,(fr-.06)*3.4*lp)); vs=[[bm.verts.new((x,y+cel*math.sin(math.radians(60*q)),z+cel*math.cos(math.radians(60*q)))) for q in range(6)] for x in (x_0,lp)]
            for q in range(6): bm.faces.new((vs[0][q],vs[0][(q+1)%6],vs[1][(q+1)%6],vs[1][q]))
    o=ob(bm,'panal',tk(k,(.62,.56,.46)),M,False); s=o.modifiers.new('s','SOLIDIFY'); s.thickness=.011; s.offset=0
    for x in (-l+.12,l-.12): torx([(x-.012,.60),(x+.012,.60),(x+.012,.632),(x-.012,.632)],'luzcat',brillo(k),M,seg=128,cerrar=True)
def cano(M,x0,x1,brida=0):
    torx([(x0,.24),(x1,.24),(x1,.205),(x0,.205)],'cano',INOX,M,seg=80,cerrar=True)
    if brida: x=x0 if brida<0 else x1; torx([(x-.05,.21),(x+.05,.21),(x+.05,.40),(x-.05,.40)],'brida',HIE,M,seg=6,bis=.03,cerrar=True)
def sold(M,x): torx([(x-.03,.235),(x+.03,.235),(x+.03,.262),(x-.03,.262)],'sold',BRU,M,seg=64,bis=.01,cerrar=True)
def engranaje(M,r,n,a,m,hueco=.12,al=.09):
    p=[]
    for i in range(n):
        for f,rr in ((-.30,r-al),(-.17,r),(.17,r),(.30,r-al)): t=2*math.pi*(i+f)/n; p.append((rr*math.sin(t),rr*math.cos(t)))
    prisma(p,-a/2,a/2,'eng',m,M,.008,2)
    for s in (-1,1): torx([(s*(a/2-.0),r*.74),(s*(a/2+.012),r*.74),(s*(a/2+.012),r*.40),(s*(a/2),r*.40)],'cara',FOR,M,seg=72,cerrar=True)
if que=='escape3':            # dos catalizadores en fila: sonda 1, 2 y 3
    k1,c1,k2,c2,k3=est; I=Matrix()
    cano(I,-4.6,-2.83,-1); sold(I,-2.85); cata(Tr((-1.75,0,0)),c1,.55); sold(I,-.65); cano(I,-.67,.55); sold(I,.55); cata(Tr((1.9,0,0)),c2,.8); sold(I,3.25); cano(I,3.23,4.7,1)
    for i,(x,k) in enumerate(((-3.75,k1),(-.06,k2),(3.95,k3))): info.append((i+1,k,sondaM(Tr((x,0,0)),k)))
    info+=[(11,c1,Vector((-1.75,-.4,-.95))),(12,c2,Vector((1.9,-.4,-.95)))]; cenv,cam=(0,0,.35),(-66,20)
elif que=='escapeY':          # motor en V: una sonda por fila y una común
    k1,k2,c1,k3=est
    for sg,k,nn in ((1,k1,1),(-1,k2,2)):
        y=sg*1.15; M=Tr((0,y,0)); cano(M,-4.4,-2.7,-1); tubo([(-2.72,y,0),(-2.2,y*.93,0),(-1.35,y*.25,0),(-.75,0,0)],.24,'curva',INOX); sold(M,-2.70); info.append((nn,k,sondaM(Tr((-3.55,y,0)),k)))
    I=Matrix(); cano(I,-1.05,-.6); sold(I,-.62); cata(Tr((.95,0,0)),c1,1.0); sold(I,2.5); cano(I,2.48,4.4,1); info.append((3,k3,sondaM(Tr((3.45,0,0)),k3))); info.append((11,c1,Vector((.95,-.4,-1.0)))); cenv,cam=(0,0,.35),(-58,30)
elif que=='escape1':          # una sola sonda, antes del catalizador
    k1,c1=est; I=Matrix(); cano(I,-3.6,-1.53,-1); sold(I,-1.55); cata(I,c1,1.0); sold(I,1.55); cano(I,1.53,3.3,1); info.append((1,k1,sondaM(Tr((-2.5,0,0)),k1))); info.append((11,c1,Vector((0,-.4,-1.0)))); cenv,cam=(0,0,.35),(-62,20)
elif que=='sonda':            # cuando no se sabe cuántas tiene el auto
    I=Matrix(); cano(I,-1.5,1.5,-1); cano(I,1.40,1.55,1); info.append((1,est[0],sondaM(Tr((0,0,0)),est[0]))); cenv,cam=(0,0,.45),(-62,20)
elif que=='catalizador':
    I=Matrix(); cano(I,-2.7,-1.53,-1); sold(I,-1.55); cata(I,est[0],1.0); sold(I,1.55); cano(I,1.53,2.7,1); cenv,cam=(0,0,0),(-62,20)
elif que=='escape4':          # motor en V con dos escapes completos
    a1,ca,a2,b1,cb,b2=est
    for y,dx_,q,n in ((1.15,.55,(a1,ca,a2),0),(-1.15,-.55,(b1,cb,b2),2)):
        M=Tr((dx_,y,0)); cano(M,-3.5,-1.53,-1); sold(M,-1.55); cata(M,q[1],1.0); sold(M,1.55); cano(M,1.53,3.5,1); info.append((n+1,q[0],sondaM(M@Tr((-2.5,0,0)),q[0]))); info.append((n+2,q[2],sondaM(M@Tr((2.5,0,0)),q[2]))); info.append((11+n//2,q[1],M@Vector((0,-.4,-1.0))))
    cenv,cam=(0,0,.35),(-58,36)
elif que=='cajag':            # caja genérica: sirve para manual o automática, no muestra embrague ni marchas
    k=est[0]; VI=rayos('car',(.36,.58,.85),.55,.022,2.1,.9); eg=tk(k,(.60,.62,.65),.16,1 if k in(0,3) else .6,.25); FU=mat('fun',(.50,.52,.55),1,.36); zc=.30
    O_=Tr((0,0,zc)); torx([(-1.95,0),(-1.95,.34),(-1.90,.40),(-1.86,.42),(-1.84,1.30),(-1.80,1.42)],'frente',FU,O_,seg=140,bis=.02)
    torx([(-1.80,1.40),(-1.80,1.62),(-1.68,1.62),(-1.68,1.50),(-1.30,1.40),(-1.02,1.18),(-1.02,.3)],'campana',FU,O_,seg=140,bis=.02)
    torx([(-1.835,1.50),(-1.805,1.50),(-1.805,1.55),(-1.835,1.55)],'luz',brillo(k),O_,seg=140,cerrar=True)
    for i in range(12): t=2*math.pi*(i+.5)/12; cilx(.055,-1.68,-1.58,'bul',ACE,1.55*math.sin(t),zc+1.55*math.cos(t),seg=6); prisma([(-.03,.45),(.03,.45),(.03,1.28),(-.03,1.28)],-1.90,-1.83,'nervio',FU,O_@Rx(30*i),.012)
    cilx(.13,-2.45,-1.9,'entrada',ACE,0,zc); 
    for i in range(14): t=2*math.pi*i/14; cilx(.018,-2.42,-2.05,'est',INOX,.128*math.sin(t),zc+.128*math.cos(t),seg=12,bis=0)
    cilx(.15,-1.05,1.45,'eje1',ACE,0,.72); cilx(.15,-1.05,1.45,'eje2',ACE,.10,-.55)
    engranaje(Tr((-.45,0,.72)),.52,26,.42,eg,al=.10); engranaje(Tr((-.45,.10,-.55)),.80,40,.42,eg,al=.10); engranaje(Tr((.75,0,.72)),.80,40,.42,eg,al=.10); engranaje(Tr((.75,.10,-.55)),.52,26,.42,eg,al=.10)
    prisma([(-1.0,-1.0),(-.75,-1.45),(.75,-1.45),(1.05,-1.0),(1.05,1.1),(.75,1.6),(-.65,1.6),(-1.0,1.2)],-1.02,1.55,'carcasa',VI,None,.16,6)
    caja3(Tr((.35,0,-1.55)),1.9,1.25,.20,'carter',FU,.06); cilx(.36,1.52,1.78,'salida',FU,.10,-.55,bis=.04); cilx(.14,1.7,2.3,'palier',ACE,.10,-.55); cilx(.24,2.2,2.32,'brida',HIE,.10,-.55,bis=.02)
    caja3(Tr((.45,-.55,1.68)),.50,.36,.22,'conector',NEG,.04); cable([(.45,-.72,1.72),(.45,-1.0,1.85),(.75,-1.1,2.15),(1.25,-.9,2.25)],.05); info=[(1,k,Vector((0,0,1.9)))]; cenv,cam=(0,0,0),(-62,20)
elif que=='airbag':
    k=est[0]; G=Rz(90)@Ry(-62) ; G=Matrix.Rotation(math.radians(90),4,'X')@Matrix.Identity(4); G=Rx(68)   # eje del volante hacia la cámara
    CUE=mat('cuero',(.045,.048,.055),0,.55,coat=.12); COS=mat('cos',(.25,.27,.30),0,.7); TEL=mat('tela',(.80,.82,.84),0,.85) if k in(0,3) else tk(k,(.80,.82,.84),.28); AMA=mat('ama',(.95,.70,.04),0,.4)
    c=[(1.75+.155*math.cos(2*math.pi*t/28)*1.0,.155*1.12*math.sin(2*math.pi*t/28)) for t in range(28)]; torno(c,'aro',CUE,G,220,0,True)
    for s in range(0,360,3): pass
    def rad(a,w0,w1):
        M=G@Rz(a); Q=[(-w0,.62),(w0,.62),(w1,1.64),(-w1,1.64)]; o=prisma([(y,z) for y,z in Q],-.07,.05,'rayo',mat('ry',(.16,.17,.19),1,.35),M@Matrix(((0,1,0,0),(0,0,1,0),(1,0,0,0),(0,0,0,1))),.04,4)
    for a in (90,-90): rad(a,.30,.17)
    rad(180,.26,.15)
    def pastilla(r1,r2,z0,z1,nom,m,bis=.08):
        P=[]
        for t in range(48): an=2*math.pi*t/48; e=abs(math.cos(an))**(2/3.2)*(1 if math.cos(an)>=0 else -1); f=abs(math.sin(an))**(2/3.2)*(1 if math.sin(an)>=0 else -1); P.append((r1*e,r2*f-(.06 if f<0 else 0)))
        prisma(P,z0,z1,nom,m,G@Matrix(((0,1,0,0),(0,0,1,0),(1,0,0,0),(0,0,0,1))),bis,5)
    pastilla(.86,.70,.02,.50,'tapa airbag',rayos('tapair',(.36,.58,.85),.6,.03,1.9,.95),.14); pastilla(.80,.64,-.16,-.06,'base',mat('ba',(.20,.21,.24),1,.35),.03)
    for i in range(5): z=.03+i*.062; pastilla(.66-.03*i,.50-.025*i,z,z+.048,'bolsa',TEL,.022)
    torno([(0,-.42),(.36,-.42),(.40,-.38),(.40,-.10),(0,-.10)],'inflador',INOX,G,96,.02); torno([(.405,-.27),(.44,-.27),(.44,-.20),(.405,-.20)],'luzi',brillo(k),G,96,0,True)
    P=[]; 
    for (r,m_) in ((.90,brillo(k)),):
        for t in range(0,49):
            an=2*math.pi*t/48; e=abs(math.cos(an))**(2/3.2)*(1 if math.cos(an)>=0 else -1); f=abs(math.sin(an))**(2/3.2)*(1 if math.sin(an)>=0 else -1); P.append(G@Vector((.885*e,.725*f-(.06 if f<0 else 0),.02)))
        tubo(P,.017,'contorno',m_)
    BO=mat('bot',(.10,.105,.115),0,.35,coat=.5)
    for sg in (-1,1):
        caja3(G@Tr((sg*1.13,.02,.085)),.40,.24,.07,'teclas',BO,.03)
        for dx_ in (-.10,.10): torno([(0,0),(.055,0),(.055,.02),(.045,.03),(0,.03)],'tecla',INOX,G@Tr((sg*1.13+dx_,.02,.12)),32,.004)
    cenv,cam=(0,0,0),(-70,12)
elif que=='caja':
    k=est[0]; VI=rayos('car',(.36,.58,.85),.55,.022,2.1,.9); eg=tk(k,(.60,.62,.65),.16,1 if k in(0,3) else .6,.25); eg2=tk(k,(.42,.44,.47),.16,1 if k in(0,3) else .6,.3)
    z1,z2,z3=.62,-.42,-1.25; y3=.45
    cilx(.13,-2.35,1.75,'eje1',ACE,0,z1); cilx(.15,-1.15,1.75,'eje2',ACE,0,z2)
    for x,r in ((-.75,.36),(-.2,.44),(.35,.52),(.9,.60),(1.4,.66)):
        n1=int(r*46); r2=(z1-z2)-r+.045; engranaje(Tr((x,0,z1)),r,n1,.26,eg); engranaje(Tr((x,0,z2))@Rx(180/max(8,int(r2*46))),r2,int(r2*46),.26,eg2)
    for x in (.08,1.16): cilx(.30,x-.07,x+.07,'sinc',COB,0,z1,seg=48,ri=.14)
    engranaje(Tr((-1.05,y3,z3)),.98,54,.24,eg2); cilx(.42,-1.45,-.65,'dif',FOR,y3,z3,bis=.05); cilx(.13,-2.2,.9,'palier',ACE,y3,z3)
    torx([(-1.75,1.55),(-1.72,1.60),(-1.45,1.45),(-1.18,1.28)],'campana',VI,Tr((0,0,z1-.35)),seg=140); torx([(-1.80,1.55),(-1.72,1.55),(-1.72,1.68),(-1.80,1.68)],'brida',FOR,Tr((0,0,z1-.35)),seg=140,bis=.012,cerrar=True); torx([(-1.835,1.60),(-1.805,1.60),(-1.805,1.645),(-1.835,1.645)],'luz',brillo(k),Tr((0,0,z1-.35)),seg=140,cerrar=True)
    prisma([(-.88,-1.05),(.35,-2.35),(1.25,-2.2),(1.45,-1.2),(.90,.2),(.85,1.25),(.45,1.55),(-.55,1.55),(-.95,1.1)],-1.15,1.72,'carcasa',VI,None,.16,6)
    torx([(-2.15,.30),(-2.15,.98),(-2.02,1.10),(-1.86,1.10),(-1.80,.98),(-1.80,.30)],'embrague',HIE,Tr((0,0,z1)),seg=120,bis=.02,cerrar=True)
    for i in range(10): t=2*math.pi*i/10; cilx(.05,-1.84,-1.66,'bul',ACE,1.615*math.sin(t),z1-.35+1.615*math.cos(t),seg=6)
    cilx(.17,1.72,1.95,'tapon',HIE,0,z1); cenv,cam=(0,0,-.25),(-66,18)
elif que=='direccion':
    k=est[0]; ca=mat('fund',(.46,.48,.51),1,.38); cilx(.27,-2.0,1.9,'cuerpo',ca,bis=.03); cilx(.31,-.95,-.75,'an',HIE); cilx(.31,1.0,1.2,'an',HIE)
    for x in (-.85,1.1): caja3(Tr((x,.30,-.10)),.22,.42,.16,'soporte',ca,.04); torno([(.06,0),(.12,0),(.12,.2),(.06,.2)],'buje',NEG,Tr((x,.44,-.2)),32,.01,True)
    for s in (-1,1):
        x0=-2.0 if s<0 else 1.9; p=[(0,.30)]
        for i in range(9): r=.32-.016*i; p+=[(.06+i*.11,r),(.115+i*.11,r-.085)]
        p+=[(1.08,.13),(1.16,.13)]; torx([(x0+s*a,b) for a,b in p],'fuelle',mat('fue',(.03,.033,.038),0,.55,coat=.15),seg=90,bis=.012)
        cilx(.075,min(x0+s*1.1,x0+s*2.0),max(x0+s*1.1,x0+s*2.0),'barra',ACE); X_=x0+s*2.1; torno([(0,-.13),(.17,-.13),(.20,-.05),(.20,.07),(.13,.14),(0,.14)],'rotula',HIE,Tr((X_,0,0)),48,.02); torno([(0,.12),(.075,.12),(.06,.46),(.045,.46),(.045,.60),(0,.60)],'perno',ACE,Tr((X_,0,0)),32,.008); torno([(.07,.12),(.17,.13),(.13,.24),(.07,.26)],'guarda',NEG,Tr((X_,0,0)),40)
    # piñón, columna y motor eléctrico
    MP=Tr((-1.35,0,.08))@Rx(28)@Ry(-14); torno([(0,-.42),(.27,-.42),(.30,-.36),(.30,.42),(.20,.55),(0,.55)],'pinon',ca,MP,64,.02); torno([(0,.5),(.085,.5),(.085,.98),(0,.98)],'eje',ACE,MP,32)
    caja3(MP@Tr((0,0,1.05)),.20,.13,.26,'cruz1',HIE,.03); caja3(MP@Tr((0,0,1.26)),.13,.20,.26,'cruz2',HIE,.03); MQ=MP@Tr((0,0,1.26))@Rx(-26); torno([(0,.05),(.095,.05),(.095,1.25),(0,1.25)],'col',ACE,MQ,36,.01); torno([(.10,.35),(.15,.35),(.15,.95),(.10,.95)],'col2',ca,MQ,36,.01,True)
    ms=INOX if k in(0,3) else mat('mx',(1,.45,.1) if k==1 else (1,.2,.15),1,.3,CE[k],.5); MM=Tr((.12,-.02,-.02))@Rx(118)
    cilx(.40,-.30,.85,'motor',ms,0,.50,MM,96,bis=.05); cilx(.42,-.42,-.30,'tapa',HIE,0,.50,MM,96,bis=.02); torx([(.862,.30),(.89,.30),(.89,.36),(.862,.36)],'luzm',brillo(k),MM@Tr((0,0,.50)),seg=90,cerrar=True); torx([(.10,.405),(.16,.405),(.16,.425),(.10,.425)],'luzn',brillo(k),MM@Tr((0,0,.50)),seg=90,cerrar=True)
    caja3(MM@Tr((-.68,0,.50)),.42,.72,.66,'central',mat('cen',(.12,.13,.15),1,.4),.05)
    for i in range(5): caja3(MM@Tr((-.68,-.26+i*.13,.87)),.40,.035,.10,'aleta',HIE,.008)
    cable([MM@Vector(v) for v in ((-.68,.1,.86),(-.9,.3,1.3),(-1.3,.9,1.5))],.05); cenv,cam=(0,0,.4),(-68,20)
elif que=='tanque':
    k,kb,kn=est; VT=rayos('tan',(.36,.58,.85),.6,.03,1.9,.95); NA=rayos('nafta',(.10,.55,.95),.45,.16,1.4,.9,.3); P=[(-1.35,-.62),(1.35,-.62),(1.5,-.40),(1.5,.42),(1.30,.62),(-1.30,.62),(-1.5,.42),(-1.5,-.40)]
    prisma(P,-1.75,1.55,'tanque',VT,None,.16,6); prisma([(y*.95,z) for y,z in ((-1.35,-.56),(1.35,-.56),(1.48,-.38),(1.48,.02),(-1.48,.02),(-1.48,-.38))],-1.68,1.48,'nafta',NA,None,.10,4)
    B_=Tr((-.35,0,0)); torno([(0,.60),(.46,.60),(.46,.70),(.36,.74),(0,.74)],'tapab',HIE,B_,72,.012); torno([(.40,.62),(.50,.62),(.50,.66),(.40,.66)],'arob',ACE,B_,72,.006,True); torno([(0,-.56),(.27,-.56),(.27,.05),(0,.05)],'bomba',mat('bom',(.10,.11,.13),0,.4,coat=.2) if kb in(0,3) else tk(kb,(.10,.11,.13),.9),B_,56,.02); torno([(0,.0),(.17,.0),(.17,.42),(0,.42)],'bomba2',INOX if kb in(0,3) else tk(kb,(.6,.6,.62),.7,1,.3),B_,48,.012); torno([(.505,.63),(.545,.63),(.545,.68),(.505,.68)],'luzb',brillo(kb),B_,96,0,True)
    for a in (40,160,280): cilx(.022,0,0,'x',ACE) if 0 else torno([(0,.02),(.022,.02),(.022,.62),(0,.62)],'var',ACE,B_@Tr((.27*math.cos(math.radians(a)),.27*math.sin(math.radians(a)),0)),16)
    tubo([B_@Vector(v) for v in ((0,-.27,-.25),(.3,-.62,-.10),(.72,-.95,.04))],.024,'brazo',ACE if kn in(0,3) else tk(kn,(.5,.53,.57),.9,.8,.3)); FL=B_@Tr((.80,-1.0,.05))@Rx(90); torno([(0,-.09),(.17,-.09),(.17,.09),(0,.09)],'flotante',NEG if kn in(0,3) else tk(kn,(.05,.05,.06),1.2),FL,40,.03); torno([(.175,-.02),(.20,-.02),(.20,.02),(.175,.02)],'luzn',brillo(kn),FL,60,0,True)
    tubo([(1.40,.7,.10),(1.95,.75,.20),(2.35,.85,.75),(2.45,.95,1.55)],.17,'boca',HIE); torno([(0,0),(.27,0),(.27,.16),(.24,.20),(0,.20)],'tapan',NEG,Tr((2.46,.96,1.56))@Rx(-8)@Ry(8),24,.012)
    # canister y válvula de purga
    MC=Tr((-2.75,-.35,.75)); caja3(MC,.80,1.0,1.0,'canister',rayos('can',(.45,.60,.80),.6,.05,1.8,.9),.08); bm=None
    random.seed(4); ca_=tk(k,(.07,.075,.085),.30,0,.6)
    for i in range(420):
        x,y,z=[random.uniform(-a,a) for a in (.32,.42,.40)]; torno([(0,-.045),(.04,-.03),(.045,.03),(0,.045)],'carbon',ca_,MC@Tr((x,y,z))@Rx(random.randrange(360))@Ry(random.randrange(360)),7)
    lv=brillo(k)
    for z in (-.50,.50): marco([MC@Vector(v) for v in ((-.36,-.505,z),(.36,-.505,z),(.405,-.46,z),(.405,.46,z),(.36,.505,z),(-.36,.505,z),(-.405,.46,z),(-.405,-.46,z),(-.36,-.505,z))],.016,lv)
    MANG=mat('mang',(.05,.055,.065),0,.4,coat=.3) if k in(0,3) else tk(k,(.05,.055,.065),.8)
    tubo([(-.35,.1,.74),(-.42,.05,1.35),(-1.4,-.2,1.75),(-2.55,-.3,1.65),(-2.7,-.35,1.25)],.055,'mang1',MANG); tubo([(-2.95,-.35,1.25),(-3.05,-.4,1.75),(-3.6,-.5,1.95),(-4.1,-.5,1.72)],.055,'mang2',MANG)
    MV=Tr((-4.25,-.5,1.55)); torno([(0,-.28),(.19,-.28),(.19,.10),(.10,.14),(0,.14)],'purga',mat('pu',(.10,.11,.13),0,.4,coat=.3),MV,48,.02); torno([(.192,-.12),(.214,-.12),(.214,-.05),(.192,-.05)],'luzp',lv,MV,48,0,True); tubo([(-4.42,-.5,1.45),(-4.75,-.5,1.42),(-5.0,-.55,1.25)],.055,'m3',MANG); caja3(MV@Tr((0,0,-.36)),.18,.14,.16,'fichap',NEG,.02)
    info=[(1,k,Vector((-2.75,-.35,1.95)))]; cenv,cam=(-1.0,0,.4),(-62,24)
elif que=='red':
    kc_,kr=est; ks=[3,3,kc_,3,3]; G_=[(-2.6,1.05),(-.05,1.25),(2.55,1.05),(-1.55,-1.25),(1.45,-1.25)]; AL=mat('ecu',(.42,.44,.47),1,.36); PLA=mat('pla',(.05,.055,.065),0,.45,coat=.2)
    def trenza(p,q,r,m1,m2,v=9):
        p,q=Vector(p),Vector(q); d=q-p; u=d.cross(Vector((0,0,1))).normalized(); w_=Vector((0,0,1)); 
        for f,m_ in ((0,m1),(math.pi,m2)):
            cu=bpy.data.curves.new('tr','CURVE'); cu.dimensions='3D'; cu.bevel_depth=r; cu.bevel_resolution=5; s=cu.splines.new('POLY'); K=int(d.length*34)+2; s.points.add(K-1)
            for i,pt in enumerate(s.points): t=i/(K-1); an=f+2*math.pi*d.length*1.5*t; co=p+d*t+(u*math.cos(an)+w_*math.sin(an))*.065; pt.co=(*co,1)
            o=bpy.data.objects.new('tr',cu); col.objects.link(o); cu.materials.append(m_)
    g1=mat('h',(.05,.65,.33),0,.35,(.03,.62,.30),.9); g2=mat('l',(.45,.90,.65),0,.35,(.25,.80,.50),.55); CR=(.30,.34,.38) if kr==3 else CE[kr]; g1,g2=(g1,g2) if kr==0 else (mat('h3',(.20,.22,.25) if kr==3 else CR,0,.4,CR,.10 if kr==3 else 2.2),mat('l3',(.42,.46,.50) if kr==3 else CR,0,.4,CR,.12 if kr==3 else 1.3)); m_ok=(g1,g2); n1,n2=mat('n1',(.20,.22,.25),0,.4,(.3,.34,.38),.10),mat('n2',(.42,.46,.50),0,.4,(.3,.34,.38),.12)
    trenza((-3.7,0,-.2),(3.7,0,-.2),.045,*m_ok); 
    for x in (-3.72,3.72): cilx(.13,x-.14,x+.14,'term',PLA,0,-.2,seg=32,bis=.03)
    for i,((x,y),k) in enumerate(zip(G_,ks)):
        M=Tr((x,y,0)); caja3(M,1.25,.95,.34,'ecu',AL if k in(0,3) else tk(k,(.42,.44,.47),.22,.7,.36),.05); caja3(M@Tr((0,0,-.19)),1.45,1.10,.06,'base',HIE,.02)
        for j in range(8): caja3(M@Tr((-.49+j*.14,.06,.20)),.05,.66,.10,'al',AL if k in(0,3) else tk(k,(.42,.44,.47),.22,.7,.36),.012)
        sg=-1 if y>0 else 1; caja3(M@Tr((0,sg*.58,-.03)),.62,.26,.24,'ficha',PLA,.03)
        for px,py in ((-.65,-.47),(.65,-.47),(-.65,.47),(.65,.47)): torno([(0,-.16),(.055,-.16),(.055,-.10),(0,-.10)],'t',ACE,M@Tr((px,py,0)),6,.006)
        mk=(n1,n2) if k==3 else (mat('v1',(.05,.65,.33),0,.35,(.03,.62,.30),.9),mat('v2',(.45,.90,.65),0,.35,(.25,.80,.50),.55)) if k==0 else (mat('mk1',CE[k],0,.35,CE[k],2.2),mat('mk2',CE[k],0,.35,CE[k],1.3)); trenza((x,y+sg*.70,-.10),(x,.02*-sg,-.2),.038,*mk)
        torno([(0,-.13),(.12,-.09),(.15,0),(.12,.09),(0,.13)],'nudo',brillo(k),Tr((x,0,-.2)),40); marco([M@Vector(v) for v in ((-.70,-.56,-.17),(.70,-.56,-.17),(.735,-.52,-.17),(.735,.52,-.17),(.70,.56,-.17),(-.70,.56,-.17),(-.735,.52,-.17),(-.735,-.52,-.17),(-.70,-.56,-.17))],.017,brillo(k)); info.append((i,k,M@Vector((0,0,.55))))
    cenv,cam=(0,0,0),(-72,46)
elif que=='tablero':
    k=est[0]; G=Rx(72); N_=Matrix(((0,1,0,0),(0,0,1,0),(1,0,0,0),(0,0,0,1))); BL=mat('bl',(.85,.88,.92),0,.4,(.80,.88,1),.9); ROJ=mat('roj',(1,.06,.03),0,.4,(1,.05,.02),3); FO=mat('fon',(.018,.02,.025),0,.35,coat=.4)
    def forma(e,z0,z1,nom,m,bis):
        P=[(-2.75-e,-1.05-e),(2.75+e,-1.05-e),(2.95+e,-.6),(2.7+e,.55),(1.75+e*.7,1.22+e),(.75,1.12+e),(-.75,1.12+e),(-1.75-e*.7,1.22+e),(-2.7-e,.55),(-2.95-e,-.6)]; prisma(P,z0,z1,nom,m,G@N_,bis,4)
    forma(0,-.35,-.02,'cuerpo',mat('cu',(.05,.055,.065),0,.5),.08); forma(-.06,-.02,.0,'fondo',FO,.01); forma(.03,.02,.42,'vidrio',rayos('vt',(.36,.58,.85),.55,.02,2.0,.9),.10)
    def letra(t,x,y,s,m,al='CENTER'):
        c_=bpy.data.curves.new('t','FONT'); c_.body=t; c_.size=s; c_.align_x=al; c_.align_y='CENTER'; c_.extrude=.004; c_.font=bpy.data.fonts.load('/usr/share/fonts/opentype/inter/InterDisplay-Medium.otf',check_existing=True); o=bpy.data.objects.new('t',c_); col.objects.link(o); o.matrix_world=G@Tr((x,y,.035)); c_.materials.append(m)
    for cx,nums,ag in ((-1.72,[str(i) for i in range(0,9)],-60),(1.72,[str(i) for i in range(0,241,30)],55)):
        M=G@Tr((cx,.02,0)); torno([(.93,0),(1.0,0),(1.0,.10),(.955,.12),(.93,.06)],'aro',INOX,M,140,.008,True); torno([(1.005,.0),(1.025,.0),(1.025,.03),(1.005,.03)],'luz',brillo(k),M,140,0,True); torno([(0,.01),(.92,.01)],'esf',FO,M,100)
        n=len(nums)
        for i in range((n-1)*5+1):
            a=math.radians(125-250*i/((n-1)*5)); ma=i%5==0; l=.12 if ma else .06; caja3(M@Matrix.Rotation(a,4,'Z')@Tr((0,.86-l/2,.02)),.022 if ma else .010,l,.01,'ra',BL,0)
            if ma: letra(nums[i//5],cx-math.sin(a)*.62,.02+math.cos(a)*.62,.155 if n<10 and len(nums[-1])<3 else .125,BL)
        A_=math.radians(-ag+ag*2 if 0 else (ag*-1)); caja3(M@Matrix.Rotation(math.radians(100 if cx<0 else 125),4,'Z')@Tr((0,.20,.06)),.028,.62,.014,'aguja',ROJ,.004); torno([(0,.03),(.12,.03),(.11,.10),(0,.11)],'cubo',NEG,M,48,.01)
    letra('x1000 rpm',-1.72,-.52,.125,BL); letra('km/h',1.72,-.52,.14,BL)
    PA=mat('pan',(.02,.05,.07),0,.3,(.05,.20,.30),.25); caja3(G@Tr((0,-.05,.02)),1.05,1.35,.03,'pantalla',PA,.03); info=[(q,k,G@Vector((x,y,.04))) for q,x,y in ((0,0,-.05),(1,-.525,.625),(2,.525,-.725))]   # la pantalla va vacía: los km los escribe la app
    cenv,cam=(0,0,0),(-90,30)
S_=src[A:B].replace("cen=Vector((0,0,.95 if ban==1 else .75))","cen=Vector(cenv)").replace(src[src.index("az,el=(math"):src.index("; dis=27")],"az,el=math.radians(cam[0]),math.radians(cam[1])").replace("/2-.47)","/2-.5)").replace("(e-d)/.86","(e-d)/.90")
exec(S_)
if que in('airbag','tablero'): luz((-3,-8,4),420,6,3,(1,1,1)); luz((4,-8,-2),160,5,3,(.8,.9,1))
if que=='red': luz((0,-5,8),130,8,4,(1,1,1))
exec(src[B:src.index('bpy.ops.render.render(write_still=True)\n')]); bpy.ops.render.render(write_still=True)
json.dump([dict(i=i,k=k,x=wcv(S,c,p).x,y=1-wcv(S,c,p).y) for i,k,p in info],open(sal+'.json','w'))

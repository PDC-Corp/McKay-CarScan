_p2=open(__import__('os').path.dirname(__import__('os').path.abspath(__file__))+'/piezas2.py').read(); exec(_p2[:_p2.index("if que=='escape3':")])
GL=lambda f=.55,mi=.024: rayos('gl%d'%random.randrange(10**6),(.36,.58,.85),f,mi,2.0,.9)
ALM=mat('alm',(.50,.52,.55),1,.36); PAP=mat('pap',(.70,.66,.54),0,.75)
def malla(R_,nom,m,gr=0,cerr=True,suav=True,ang=55):
    bm=bmesh.new(); V=[[bm.verts.new(p) for p in r] for r in R_]
    for a,b in zip(V,V[1:]):
        n_=len(a)
        for q in range(n_ if cerr else n_-1): bm.faces.new((a[q],a[(q+1)%n_],b[(q+1)%n_],b[q]))
    o=ob(bm,nom,m,None,suav)
    if gr: s=o.modifiers.new('s','SOLIDIFY'); s.thickness=gr; s.offset=0
    return o
def pala(M,r0,r1,a0,an,alt,m,gr=.03,barr=.0):
    malla([[M@Vector((r*math.cos(a),r*math.sin(a),alt*(.5-j/8)*(1-.35*(i/8)))) for j in range(9) for r,a in ((r0+(r1-r0)*i/8,a0+barr*i/8+an*(j/8-.5)),)] for i in range(9)],'pala',m,gr,False)
def ruedat(sg,x0,x1,ri,rs,R_,na,m,M=Matrix()):   # rodete de turbo: entra por x0 y sale por x1
    P=lambda x,r,a: M@Vector((x,r*math.sin(a),r*math.cos(a))); K=14; d=x1-x0
    cu=[(x0+d*(i/K),ri+(R_-ri)*(1-math.cos(i/K*math.pi/2))**1.15) for i in range(K+1)]; ce=[(x0+d*(.04+.70*(i/K)),rs+(R_-rs)*(i/K)**2.4) for i in range(K+1)]
    torx([(x0-.0,0)]+cu+[(x1+d*.09,R_),(x1+d*.09,0)],'cubo',m,M,seg=96)
    for t in range(na):
        c_=0 if t%2==0 else 5
        malla([[P(a_[0]+(b_[0]-a_[0])*q/6,a_[1]+(b_[1]-a_[1])*q/6,2*math.pi*t/na+sg*(.95*(1-i/K)**1.6-.25*(i/K))) for q in range(7)] for i,(a_,b_) in list(enumerate(zip(cu,ce)))[c_:]],'al',m,.018,False)
def caracol(xc,R_,ra,rb,a0,sg,Lo,m,nom='voluta',gr=0,rf=None):
    A_=[]; n_=80
    for i in range(n_+1):
        t=2*math.pi*.985*i/n_; a=a0+sg*t; r=ra+(rb-ra)*t/(2*math.pi); c_=R_+r*.92; A_.append([Vector((xc+r*math.sin(2*math.pi*q/36),(c_+r*math.cos(2*math.pi*q/36))*math.sin(a),(c_+r*math.cos(2*math.pi*q/36))*math.cos(a))) for q in range(36)])
    tg=Vector((0,sg*math.cos(a),-sg*math.sin(a))); u=A_[-1]
    for s in range(1,13): A_.append([p+tg*Lo*s/12 for p in u])
    malla(A_,nom,m,gr); ce=sum(A_[-1],Vector())/36; return ce,tg,r
def orient(p,d): return Matrix.Translation(p)@Vector(d).to_track_quat('Z','Y').to_matrix().to_4x4()
def aro(M,r,m,g=.03,z=0): torno([(r,z-g),(r+.03,z-g),(r+.03,z+g),(r,z+g)],'aro',m,M,96,0,True)
def ficha(M,k=0,col_=None,sx=.30,cab=((0,0,.14),(0,-.10,.40),(.20,-.25,.62),(.55,-.2,.72))):
    caja3(M,sx,.24,.22,'ficha',NEG,.03); 
    if cab: cable([M@Vector(v) for v in cab],.042)
def sensor(M,k,h=.55,r=.11):     # sensor roscado con aro de color
    torno([(0,-.12),(r*.75,-.12),(r*.75,.06),(0,.06)],'ros',ACE,M,36,.006); torno([(0,.05),(r*1.7,.05),(r*1.7,.17),(0,.17)],'tue',INOX,M,6,.012)
    torno([(0,.17),(r,.17),(r,h*.75),(r*.85,h),(0,h)],'cue',NEG if k in(0,3) else tk(k,(.05,.05,.06),.8),M,40,.012); aro(M,r*1.35,brillo(k),.03,.23); cable([M@Vector(v) for v in ((0,0,h-.02),(.02,.02,h+.22),(.18,.10,h+.40),(.45,.22,h+.42))],.038)
def heli(p0,p1,r,v,gr,m,nom='bob'):
    c_=bpy.data.curves.new(nom,'CURVE'); c_.dimensions='3D'; c_.bevel_depth=gr; c_.bevel_resolution=3; s=c_.splines.new('POLY'); K=int(v*26); s.points.add(K-1); p0,p1=Vector(p0),Vector(p1); d=(p1-p0); M=orient(p0,d)
    for i,p in enumerate(s.points): t=i/(K-1); p.co=(*(M@Vector((r*math.cos(2*math.pi*v*t),r*math.sin(2*math.pi*v*t),d.length*t))),1)
    o=bpy.data.objects.new(nom,c_); col.objects.link(o); c_.materials.append(m)
def polea(x,r,an,m,M=Matrix(),ran=5):
    p=[(x-an/2,r*.45),(x-an/2,r)]
    for i in range(ran): q=x-an/2+an*(.1+.8*i/ran); w_=an*.8/ran; p+=[(q,r),(q+w_/2,r-w_*.55),(q+w_,r)]
    p+=[(x+an/2,r),(x+an/2,r*.45)]; torx(p,'polea',m,M,seg=120,cerrar=True); torx([(x-an*.2,0),(x-an*.2,r*.5),(x+an*.2,r*.5),(x+an*.2,0)],'pc',m,M,seg=90,bis=.01)
def tapones(M,l):               # canales tapados: así se reconoce un filtro de partículas
    cel=.066; dx=cel*math.sqrt(3); bm=bmesh.new(); lp=l-.14
    for j in range(-8,9):
        for i in range(-7,8):
            y=dx*(i+(.5 if j%2 else 0)); z=1.5*cel*j
            if math.hypot(y,z)>.58 or (i+(j//2)+j)%2: continue
            fr=(-y*.80+z*.55); x_=-lp if fr<.06 else (-lp+min(1.3*lp,(fr-.06)*3.4*lp)); bm.faces.new([bm.verts.new((x_-.004,y+cel*math.sin(math.radians(60*q)),z+cel*math.cos(math.radians(60*q)))) for q in range(6)])
    ob(bm,'tap',mat('tap',(.10,.095,.09),0,.8),M,False)
k=est[0]
if que=='refrigeracion':
    ka,ks_,kt,kv=est; LI=tk(ka,(.03,.45,.55),.45) if ka in(1,2) else mat('ref3',(.16,.24,.28),0,.3,(.20,.30,.34),.18) if ka==3 else mat('ref',(.02,.42,.36),0,.3,(.02,.55,.42),.35); fin=mat('fin',(.30,.32,.35),1,.45)
    for i in range(27): caja3(Tr((0,0,-1.105+i*.085)),3.36,.20,.026,'t',ALM,0)
    bm=bmesh.new()
    for i in range(26):
        z0=-1.105+i*.085+.012; an=None
        for j in range(97):
            x=-1.66+j*3.32/96; z=z0+(.061 if j%2 else 0); v=(bm.verts.new((x,-.085,z)),bm.verts.new((x,.085,z)))
            if an: bm.faces.new((an[0],v[0],v[1],an[1]))
            an=v
    ob(bm,'aletas',fin,None,False)
    for s in (-1,1): caja3(Tr((s*1.86,0,0)),.38,.46,2.50,'tanq',GL(.6,.03),.09); caja3(Tr((s*1.86,0,-.04)),.25,.32,2.24,'liq',LI,.06); caja3(Tr((0,0,s*1.21)),3.42,.30,.09,'marco',HIE,.02)
    torno([(0,1.20),(.13,1.20),(.13,1.32),(.21,1.32),(.21,1.44),(0,1.46)],'tapa',NEG,Tr((1.86,0,0)),24,.02)
    F=Tr((0,-.42,0))@Rx(90); torno([(1.03,-.22),(1.09,-.22),(1.13,.16),(1.05,.16)],'marcov',NEG,F,140,.012,True)
    for a in range(4): caja3(F@Rz(45+90*a)@Tr((.62,0,-.16)),.95,.06,.05,'braz',NEG,.012)
    torno([(.245,-.02),(.29,-.02),(.29,.06),(.245,.06)],'luzv',brillo(kv),F,90,0,True); torno([(0,-.25),(.24,-.25),(.24,.10),(.20,.17),(0,.18)],'motv',HIE,F,64,.02)
    for a in range(7): pala(F,.22,1.0,2*math.pi*a/7,.62,.26,mat('asp%d'%a,(.07,.08,.095),0,.35,coat=.4) if kv in(0,3) else tk(kv,(.07,.08,.095),.8),.028,.25)
    MG=GL(.6,.04)
    for pts in (((-1.86,-.15,.86),(-2.02,-.62,.90),(-2.45,-1.10,.98),(-3.05,-1.20,.75),(-3.20,-1.20,.32)),((1.86,-.15,-.86),(2.0,-.62,-.90),(2.35,-1.08,-.92),(2.95,-1.15,-.80))): tubo(pts,.185,'mang',MG); tubo(pts,.125,'liqm',LI)
    MT=Tr((-3.20,-1.20,-.35)); torno([(0,-.42),(.32,-.42),(.32,-.30),(.26,-.26),(.30,.10),(.30,.32),(.20,.46),(.20,.70),(0,.70)],'termo',ALM if kt in(0,3) else tk(kt,(.5,.52,.55),.8,.8,.35),MT,64,.02); aro(MT,.305,brillo(kt),.035,.20); sensor(MT@Tr((-.28,-.12,.02))@Ry(-62),ks_,.6,.12)
    MB=Tr((3.05,-1.15,-.72)); caja3(MB,.62,.55,.62,'bomba',ALM,.12); P_=MB@Tr((.0,-.28,0))@Rz(90); polea(-.18,.46,.24,HIE,P_); cilx(.10,-.36,-.05,'eje',ACE,0,0,P_)
    cenv,cam=(-.1,-.4,0),(-68,18)
elif que=='turbo':
    k,kv,ks_=est; VO=GL(.62,.035); ru=ALU if k in(0,3) else tk(k,(.8,.8,.82),.35,1,.25); ru2=mat('tur',(.40,.36,.33),1,.33) if k in(0,3) else tk(k,(.5,.45,.4),.35,1,.3)
    ce,tg,r=caracol(-.98,.80,.13,.36,math.radians(-35),1,.75,VO); O=orient(ce,tg); torno([(r+.0,-.10),(r+.10,-.10),(r+.10,.02),(r,.02)],'bri',HIE,O,72,.012,True)
    ce,tg,r=caracol(.98,.74,.13,.36,math.radians(200),-1,.55,VO); O=orient(ce,tg); torno([(r,-.10),(r+.12,-.10),(r+.12,.02),(r,.02)],'bri2',HIE,O,72,.012,True)
    ruedat(1,-1.52,-.80,.13,.52,.78,12,ru); ruedat(-1,1.50,.78,.13,.54,.72,12,ru2)
    torx([(-1.95,.66),(-1.62,.60),(-1.45,.58),(-1.22,.70),(-1.10,.84)],'boca1',VO,seg=120); torx([(-2.02,.64),(-1.90,.64),(-1.90,.74),(-2.02,.74)],'rim',ALM,seg=120,bis=.02,cerrar=True)
    torx([(1.10,.80),(1.22,.68),(1.45,.58),(1.95,.62)],'boca2',VO,seg=120); torx([(1.90,.60),(2.02,.60),(2.02,.78),(1.90,.78)],'rim2',HIE,seg=120,bis=.02,cerrar=True)
    torx([(-.70,0),(-.70,.98),(-.60,.98),(-.55,.55),(-.30,.42),(.30,.42),(.55,.55),(.60,.92),(.68,.92),(.68,0)],'centro',ALM,seg=120,bis=.02); torx([(-.09,.425),(.09,.425),(.09,.47),(-.09,.47)],'luz',brillo(k),seg=120,cerrar=True)
    for i in range(8): t=2*math.pi*i/8; cilx(.05,-.60,-.50,'b',ACE,.86*math.sin(t),.86*math.cos(t),seg=6); cilx(.05,.50,.60,'b',ACE,.80*math.sin(t),.80*math.cos(t),seg=6)
    cilx(.065,-1.66,1.62,'eje',ACE); cilx(.115,-1.66,-1.52,'tuer',ACE,seg=6); caja3(Tr((0,0,.52)),.36,.40,.22,'entrada aceite',ALM,.03); tubo([(0,0,.6),(0,.02,1.0),(.1,.3,1.35),(.3,.8,1.5)],.06,'ac',INOX)
    Y,Z=-1.0,-.98; torx([(-.78,0),(-.78,.24),(-.72,.33),(-.50,.33),(-.46,.36),(-.42,.33),(-.22,.33),(-.16,.24),(-.16,0)],'actuador',HIE if kv in(0,3) else tk(kv,(.34,.35,.37),.8,.8,.35),Tr((0,Y,Z)),seg=72,bis=.02); torx([(-.49,.365),(-.43,.365),(-.43,.395),(-.49,.395)],'luza',brillo(kv),Tr((0,Y,Z)),seg=90,cerrar=True); cilx(.035,-.2,1.05,'vast',ACE,Y,Z); cilx(.075,.98,1.12,'rot',ACE,Y,Z); prisma([(Y-.06,Z-.06),(Y+.06,Z-.06),(-.45,-.45),(-.55,-.40)],1.02,1.08,'palanca',HIE,None,.01)
    sensor(Tr((-1.62,-.18,.60))@Rx(16),ks_,.5,.11); cenv,cam=(0,0,0),(-52,20)
elif que=='admision':           # caudal, mariposa, múltiple
    k1,kt,k2,k3,km=est; VO=GL(.6,.03)
    B_=Tr((-3.45,0,-.10)); caja3(B_,1.55,1.75,1.55,'caja filtro',VO,.14); marco([B_@Vector(v) for v in ((-.79,-.89,-.02),(.79,-.89,-.02),(.79,.89,-.02),(-.79,.89,-.02),(-.79,-.89,-.02))],.022,ALM)
    malla([[B_@Vector((x,-.72+1.44*j/40,-.28+(.34 if j%2 else 0))) for j in range(41)] for x in (-.62,.62)],'papel',PAP,.016,False,False); marco([B_@Vector(v) for v in ((-.67,-.77,.09),(.67,-.77,.09),(.67,.77,.09),(-.67,.77,.09),(-.67,-.77,.09))],.035,NEG)
    tubo([(-3.9,-.2,-.62),(-4.6,-.45,-.70),(-5.0,-.55,-.35)],.26,'toma',NEG); Z=.28; C_=Tr((0,0,Z)); torx([(-2.70,.36),(-1.35,.36)],'tubo',VO,C_,seg=100)
    for x in (-2.66,-1.38): torx([(x-.04,.36),(x+.04,.36),(x+.04,.41),(x-.04,.41)],'abr',INOX,C_,seg=100,bis=.008,cerrar=True)
    c1=NEG if k1 in(0,3) else tk(k1,(.05,.05,.06),.7); caja3(C_@Tr((-2.02,0,.44)),.46,.34,.14,'maf',c1,.03); caja3(C_@Tr((-2.02,0,.18)),.26,.12,.46,'sonda',c1,.03); torx([(-2.10,.362),(-1.94,.362),(-1.94,.385),(-2.10,.385)],'l',brillo(k1),C_,seg=120,cerrar=True); ficha(C_@Tr((-2.02,0,.60)))
    p=[(-1.42,.40)]
    for i in range(7): p+=[(-1.30+i*.17,.40),(-1.255+i*.17,.48),(-1.215+i*.17,.48),(-1.17+i*.17,.40)]
    torx(p+[(-.02,.40)],'fuelle',NEG,C_,seg=100,bis=.012)
    torarc([(-.02,.47),(.06,.47),(.10,.42),(.72,.42),(.76,.47),(.84,.47)],'cuerpo mariposa',ALM,math.radians(-35),math.radians(215),C_,gr=.05); torno([(0,-.012),(.385,-.012),(.385,.012),(0,.012)],'mariposa',COB if k2 in(0,3) else tk(k2,(.6,.4,.25),.8),C_@Tr((.41,0,0))@Ry(52),96); torno([(0,-.46),(.035,-.46),(.035,.62),(0,.62)],'eje',ACE,C_@Tr((.41,0,0))@Rx(0),24) if 0 else cilx(.03,-.42,.42,'ejem',ACE,0,0,C_@Tr((.41,0,0))@Rz(90))
    torx([(.02,.505),(.06,.505),(.06,.53),(.02,.53)],'l2',brillo(k2),C_,seg=120,cerrar=True); caja3(C_@Tr((.42,.05,.62)),.62,.62,.34,'motorm',NEG if k2 in(0,3) else tk(k2,(.05,.05,.06),.7),.09)
    torx([(.84,0),(.86,.40),(1.0,.52),(3.75,.52),(3.92,.40),(3.96,0)],'pleno',VO,C_,seg=120)
    for i in range(4): x=1.30+i*.74; tubo([(x,-.30,Z+.10),(x,-.85,Z+.22),(x,-1.32,Z-.25),(x,-1.32,Z-.95),(x,-1.10,Z-1.35)],.215,'canal',ALM if km in(0,3) else tk(km,(.5,.52,.55),.55,.8,.35))
    caja3(Tr((2.41,-1.08,Z-1.42)),2.95,.62,.12,'brida',ALM,.03); sensor(C_@Tr((2.7,0,.50)),k3,.5,.13); sensor(C_@Tr((1.35,0,.50)),kt,.5,.11); torx([(1.02,.525),(1.08,.525),(1.08,.55),(1.02,.55)],'lm',brillo(km),C_,seg=120,cerrar=True); None
    cenv,cam=(-.4,-.2,0),(-66,24)
elif que=='egr':
    k,ke=est; TB=ACE if ke in(0,3) else tk(ke,(.5,.53,.57),.7,.8,.3); VO=GL(.6,.03); tubo([(-3.9,.0,-1.35),(-3.7,0,-.6),(-3.3,0,-.05),(-2.5,0,0)],.30,'ent',INOX); torx([(-2.56,.28),(-2.44,.28),(-2.44,.62),(-2.56,.62)],'br',HIE,seg=6,bis=.03,cerrar=True)
    torx([(-2.44,.30),(-2.15,.66),(.05,.66),(.34,.30)],'enfriador',VO,seg=130); 
    for x in (-2.12,.02): torx([(x-.04,0),(x-.04,.63),(x+.04,.63),(x+.04,0)],'placa',ALM,seg=110,bis=.01); torx([(x-.05,.665),(x+.05,.665),(x+.05,.71),(x-.05,.71)],'an',HIE,seg=110,bis=.01,cerrar=True); torx([(x+.06,.665),(x+.10,.665),(x+.10,.695),(x+.06,.695)],'lan',brillo(ke),seg=110,cerrar=True)
    for rr,nn in ((0,1),(.21,6),(.42,12)):
        for i in range(nn): t=2*math.pi*i/nn+rr; cilx(.072,-2.10,0,'tb',TB,rr*math.sin(t),rr*math.cos(t),seg=24,bis=0)
    for x,s in ((-1.75,1),(-.35,1)): tubo([(x,0,.60),(x,-.02,.95),(x-.15,.2,1.25),(x-.4,.6,1.35)],.13,'agua',NEG)
    torx([(.28,.28),(.42,.28),(.42,.62),(.28,.62)],'br2',HIE,seg=6,bis=.03,cerrar=True); MV=Tr((1.15,0,0)); torx([(.42,.30),(.62,.52),(1.68,.52),(1.86,.30),(3.2,.30)],'valv',VO,seg=120); torx([(3.14,.28),(3.26,.28),(3.26,.52),(3.14,.52)],'br3',HIE,seg=6,bis=.03,cerrar=True)
    PO=ACE if k in(0,3) else tk(k,(.6,.6,.62),.9,1,.3); torno([(0,-.30),(.30,-.30),(.30,-.25),(.06,-.12),(.045,.9),(0,.9)],'vast',PO,MV,64,.004); torno([(.30,-.36),(.44,-.36),(.44,-.24),(.32,-.24)],'asiento',HIE,MV,72,.008,True)
    torno([(.10,.50),(.40,.50),(.40,.62),(.52,.66),(.52,.80),(.10,.80)],'base',ALM,MV,72,.02,True); torno([(0,.80),(.46,.80),(.46,1.50),(.38,1.62),(0,1.64)],'actu',NEG if k in(0,3) else tk(k,(.05,.05,.06),.75),MV,72,.03); aro(MV,.47,brillo(k),.035,.90); 
    for i in range(4): a=math.pi/4+i*math.pi/2; torno([(0,.80),(.05,.80),(.05,.88),(0,.88)],'t',ACE,MV@Tr((.49*math.cos(a),.49*math.sin(a),0)),6,.006)
    ficha(MV@Tr((.46,-.10,1.30))@Ry(90)); cenv,cam=(-.3,0,.1),(-66,20)
elif que in('inyeccion','inyector'):          # riel e inyectores: est = riel, inyector 1..n
    def inyec(M,q,i):
        cu=ACE if q in(0,3) else tk(q,(.5,.53,.57),.8,1,.3)
        torno([(0,-.62),(.05,-.62),(.07,-.58),(.07,-.22),(.12,-.18),(.12,.02),(.19,.06),(.19,.50),(.12,.55),(.12,.80),(0,.80)],'iny',cu,M,56,.008); torno([(.125,-.12),(.15,-.12),(.15,-.04),(.125,-.04)],'or',GOM,M,56,0,True); aro(M,.195,brillo(q),.035,.28); torno([(.17,.62),(.25,.62),(.25,.82),(.17,.82)],'copa',ALM,M,48,.012,True)
        caja3(M@Tr((0,-.27,.38))@Rx(28),.22,.34,.20,'fi',NEG,.03); tubo([M@Vector(v) for v in ((0,-.42,.46),(.03,-.62,.60),(.12,-.72,.95),(.18,-.55,1.35))],.035*M.to_scale().x,'cable',NEG)
        ch=rayos('ch%d'%i,(.45,.75,1) if q in(0,3) else CE[q],.35,.05 if q in(0,3) else .14,1.1,1.1)
        for r1,r2 in ((.05,.40),(.03,.20)): malla([[M@Vector(((r1*.4+(r2-r1*.4)*u)*math.cos(2*math.pi*w_/64),(r1*.4+(r2-r1*.4)*u)*math.sin(2*math.pi*w_/64),-.62-.70*u)) for w_ in range(64)] for u in (0,.25,.5,.75,1)],'chorro',ch)
    if que=='inyector': inyec(Rx(0)@Ry(-24),est[0],0); cenv,cam=(0,0,-.1),(-64,16)
    else:
        kr=est[0]; ni=len(est)-1; xe=(ni-1)*.55+.80; RI=ALM if kr in(0,3) else tk(kr,(.5,.52,.55),.55,.8,.35); cilx(.19,-xe,xe,'riel',RI,0,.95,bis=.04)
        for x in (-(xe-1.35)*.9-.0,(xe-1.35)*.9): caja3(Tr((x,.16,.95)),.26,.42,.16,'sop',ALM,.04)
        for i in range(ni): inyec(Tr((-(ni-1)*.55+i*1.1,0,0)),est[i+1],i)
        sensor(Tr((xe,0,.95))@Ry(90),kr,.62,.14)
        for x in (xe-.20,-xe+.12): torx([(x-.04,.195),(x+.04,.195),(x+.04,.225),(x-.04,.225)],'l',brillo(kr),Tr((0,0,.95)),seg=90,cerrar=True)
        torx([(-xe-.02,0),(-xe-.02,.12),(-xe-.28,.12),(-xe-.28,0)],'conex',INOX,Tr((0,0,.95)),seg=6,bis=.012); tubo([(-xe-.25,0,.95),(-xe-.65,0,.97),(-xe-1.0,.05,1.20),(-xe-1.1,.2,1.75)],.075,'cano',NEG); cenv,cam=(-.2,0,.1),(-70,16)
elif que=='bombaalta':          # bomba de alta presión (diésel e inyección directa)
    ma=ALM if k in(0,3) else tk(k,(.5,.52,.55),.6,.8,.35); B_=Tr((0,0,0)); torno([(0,-.55),(.42,-.55),(.42,.05),(.34,.14),(.34,.52),(.26,.60),(0,.60)],'bomba',ma,B_,96,.03); torno([(0,.60),(.18,.60),(.18,.80),(0,.80)],'bt',HIE,B_,6,.02); aro(B_,.345,brillo(k),.03,.30); aro(B_,.425,brillo(k),.03,-.18)
    prisma([(-.78*math.cos(t),.30*math.sin(t)) if abs(math.cos(t))>.75 else (-.78*math.cos(t),.52*math.sin(t)) for t in [2*math.pi*a_/32 for a_ in range(32)]],-.50,-.38,'brida',ALM,Rz(0)@Ry(-90)@Rz(90)@Matrix(((1,0,0,0),(0,0,1,0),(0,-1,0,0),(0,0,0,1)))@Rx(0),.02,3) if 0 else caja3(Tr((0,0,-.36)),1.45,.62,.13,'brida',ALM,.05)
    for x in (-.58,.58): torno([(0,-.29),(.085,-.29),(.085,-.19),(0,-.19)],'t',ACE,Tr((x,0,0)),6,.01)
    torno([(0,-.95),(.13,-.95),(.16,-.90),(.16,-.55),(0,-.55)],'emb',ACE,B_,48,.01); heli((0,0,-.92),(0,0,-.50),.20,4,.024,ACE)
    cilx(.20,.30,.78,'valvula',NEG if k in(0,3) else tk(k,(.05,.05,.06),.8),0,.30); caja3(Tr((.62,-.16,.44)),.26,.24,.22,'ficha',NEG,.03); cable([(.62,-.16,.52),(.64,-.24,.80),(.85,-.3,1.05),(1.25,-.2,1.15)],.04)
    tubo([(0,0,.80),(.02,0,1.15),(-.30,0,1.42),(-.95,.05,1.45),(-1.5,.1,1.35)],.055,'alta',INOX); torx([(-.62,0),(-.62,.13),(-.34,.13),(-.34,0)],'ent',INOX,Tr((0,0,-.05)),seg=6,bis=.012); tubo([(-.60,0,-.05),(-1.0,0,-.05),(-1.30,-.05,-.25),(-1.40,-.05,-.75)],.085,'baja',NEG); cenv,cam=(0,0,.2),(-62,20)
elif que=='precalentador':      # bujía de precalentamiento (diésel)
    MP=ACE if k in(0,3) else tk(k,(.5,.53,.57),.8,1,.3); torx([(-1.75,0),(-1.75,.055),(-1.45,.055),(-1.45,.09),(-1.38,.09),(-1.38,0)],'ter',COB,seg=48,bis=.008); torx([(-1.40,0),(-1.40,.17),(-1.28,.19),(-1.24,.19),(-1.24,0)],'aisl',CER,seg=60,bis=.01)
    torx([(-1.24,0),(-1.24,.30),(-.98,.30),(-.98,0)],'hexa',INOX,seg=6,bis=.025); torx([(-.98,0),(-.98,.155),(-.72,.155),(-.72,0)],'c1',INOX,seg=80); p=[(-.72,0),(-.72,.17)]
    for i in range(13): p+=[(-.70+i*.055,.165),(-.673+i*.055,.195)]
    torx(p+[(.04,.165),(.04,0)],'rosca',INOX,seg=90); torx([(.03,0),(.03,.135),(1.02,.135),(1.10,.075),(1.10,0)],'cuerpo',INOX,seg=80,bis=.01); torx([(1.08,0),(1.08,.072),(2.05,.072),(2.13,.045),(2.15,0)],'punta',MP,seg=64,bis=.006)
    for x in (-1.20,.98): torx([(x-.03,.305 if x<0 else .14),(x+.03,.305 if x<0 else .14),(x+.03,.335 if x<0 else .17),(x-.03,.335 if x<0 else .17)],'l',brillo(k),seg=110,cerrar=True)
    prisma([(-.55,-.42),(.55,-.42),(.55,.42),(-.55,.42)],-.62,1.30,'tapa',GL(.6,.03),None,.12,5); tubo([(-1.70,0,0),(-2.0,0,.04),(-2.25,.05,.35),(-2.2,.1,.85)],.05,'cab',NEG); cenv,cam=(0,0,0),(-64,22)
elif que=='detonacion':         # sensor de detonación, atornillado al bloque
    prisma([(-1.25,-1.05),(1.25,-1.05),(1.25,.0),(-1.25,.0)],-1.55,1.55,'bloque',GL(.7,.035),None,.12,5)
    for x in (-.80,.80): torno([(.50,-1.0),(.50,-.05)],'cam',GL(.5,.03),Tr((x,.35,0)),90); aro(Tr((x,.35,0)),.50,ALM,.02,-.06)
    for x in (-1.2,-.4,.4,1.2): caja3(Tr((x,-1.27,-.55)),.07,.10,.85,'nerv',ALM,.02)
    M=Tr((0,-.55,.0)); cu=mat('kn',(.10,.11,.13),0,.4,coat=.3) if k in(0,3) else tk(k,(.10,.11,.13),.8); torno([(0,.0),(.34,.0),(.34,.07),(0,.07)],'base',ALM,M,72,.012); torno([(.13,.07),(.42,.07),(.42,.34),(.36,.40),(.13,.40)],'sen',cu,M,90,.03,True); aro(M,.425,brillo(k),.03,.20); torno([(0,.40),(.21,.40),(.21,.46),(0,.46)],'ar',ACE,M,48,.01); torno([(0,.46),(.17,.46),(.17,.62),(0,.62)],'bul',INOX,M,6,.015); torno([(0,-.70),(.10,-.70),(.10,.0),(0,.0)],'ros',ACE,M,36)
    caja3(M@Tr((.56,0,.20)),.36,.24,.20,'cuello',cu,.04); caja3(M@Tr((.80,0,.20)),.26,.30,.26,'fi',NEG,.04); cable([M@Vector(v) for v in ((.92,0,.20),(1.2,-.05,.25),(1.5,-.1,.6),(1.55,-.05,1.1))],.05); cenv,cam=(0,0,-.1),(-62,30)
elif que=='pedal':              # pedal del acelerador con su sensor
    G_=NEG if k in(0,3) else tk(k,(.05,.05,.06),.75); caja3(Tr((0,0,1.05)),.62,.62,.80,'caja',G_,.09); cilx(.27,-.42,.42,'eje',ALM,0,1.0,bis=.03); 
    for x in (-.345,.315): torx([(x,.275),(x+.03,.275),(x+.03,.31),(x,.31)],'l',brillo(k),Tr((0,0,1.0)),seg=90,cerrar=True)
    marco([Vector(v) for v in ((-.32,-.32,1.38),(.32,-.32,1.38),(.32,.32,1.38),(-.32,.32,1.38),(-.32,-.32,1.38))],.018,brillo(k)); caja3(Tr((.12,.05,1.52)),.36,.30,.20,'fi',NEG,.03); cable([(.12,.05,1.60),(.14,.02,1.85),(.40,.1,2.10),(.85,.2,2.15)],.05)
    prisma([(-.10,.95),(.12,1.05),(-.28,.30),(-.62,-.45),(-.80,-.72),(-.94,-.66),(-.76,-.38),(-.42,.36)],-.085,.085,'brazo',ALM,None,.03,4); PM=Tr((0,-.90,-.78))@Rx(-38); caja3(PM,.62,.10,1.15,'pad',HIE,.05)
    for i in range(7): caja3(PM@Tr((0,-.06,-.44+i*.147)),.50,.05,.07,'goma',NEG,.02)
    caja3(Tr((0,.42,.55)),1.0,.08,2.3,'chapa',GL(.7,.035),.03)
    for x in (-.36,.36):
        for z in (-.35,1.45): torno([(0,0),(.07,0),(.07,.06),(0,.06)],'t',ACE,Tr((x,.37,z))@Rx(90),6,.01)
    cenv,cam=(0,-.2,.4),(-40,16)
elif que=='abs':                # módulo del ABS: bloque hidráulico, motor y computadora
    AB=ALM if k in(0,3) else tk(k,(.5,.52,.55),.45,.8,.35); caja3(Tr((0,0,0)),1.15,1.25,1.15,'bloque',AB,.05); torx([(-1.62,0),(-1.62,.30),(-1.56,.40),(-.70,.42),(-.62,.52),(-.56,.52),(-.56,0)],'motor',HIE if k in(0,3) else tk(k,(.34,.35,.37),.6,.8,.35),Tr((0,-.02,-.02)),seg=100,bis=.02); torx([(-.72,.43),(-.66,.43),(-.66,.47),(-.72,.47)],'l',brillo(k),Tr((0,-.02,-.02)),seg=110,cerrar=True)
    caja3(Tr((.88,0,0)),.62,1.35,1.30,'compu',NEG,.07); marco([Vector(v) for v in ((.60,-.70,.67),(.60,.70,.67),(.60,.70,-.67),(.60,-.70,-.67),(.60,-.70,.67))],.022,brillo(k)); caja3(Tr((1.02,-.05,-.86)),.40,.90,.44,'ficha',NEG,.05); tubo([(1.02,-.05,-1.05),(1.05,-.1,-1.35),(1.4,-.3,-1.55),(2.0,-.4,-1.5)],.10,'maz',NEG)
    for i,(x,y) in enumerate(((-.36,-.38),(.0,-.38),(.36,-.38),(-.36,.18),(.0,.18),(.36,.18))):
        torno([(0,.55),(.10,.55),(.10,.80),(0,.80)],'tuerca',COB if i<3 else INOX,Tr((x,y,0)),6,.012); tubo([(x,y,.78),(x,y,1.05+.05*i),(x-.25-.05*i,y+.05,1.35+.07*i),(x-1.2-.06*i,y+.1,1.42+.09*i)],.042,'cano',INOX)
    for y in (-.36,.0,.36): torno([(0,-.60),(.13,-.60),(.13,-.57),(0,-.57)],'tap',ACE,Tr((-.15,y,0)),40,.006)
    cenv,cam=(0,0,.1),(-52,24)
elif que=='ecu':                # una computadora
    AL=mat('ecu',(.42,.44,.47),1,.36) if k in(0,3) else tk(k,(.42,.44,.47),.30,.7,.36); caja3(Tr((0,0,0)),2.5,1.8,.46,'ecu',AL,.09); caja3(Tr((0,0,-.27)),2.85,2.10,.09,'base',HIE,.03)
    for j in range(11): caja3(Tr((-1.05+j*.21,.12,.30)),.075,1.25,.20,'al',AL,.018)
    for x in (-.62,.62): caja3(Tr((x,-1.05,-.02)),1.0,.42,.36,'ficha',NEG,.05); tubo([(x,-1.22,-.02),(x,-1.55,-.04),(x+.12,-1.85,-.20),(x+.3,-2.1,-.55)],.13,'maz',NEG)
    for px,py in ((-1.28,-.90),(1.28,-.90),(-1.28,.90),(1.28,.90)): torno([(0,-.23),(.085,-.23),(.085,-.14),(0,-.14)],'t',ACE,Tr((px,py,0)),6,.01)
    marco([Vector(v) for v in ((-1.36,-1.06,-.225),(1.36,-1.06,-.225),(1.43,-.99,-.225),(1.43,.99,-.225),(1.36,1.06,-.225),(-1.36,1.06,-.225),(-1.43,.99,-.225),(-1.43,-.99,-.225),(-1.36,-1.06,-.225))],.03,brillo(k)); cenv,cam=(0,0,0),(-60,36)
elif que=='encendido':
    V1=GL(.62,.04); cop=COB if k in(0,3) else tk(k,(.62,.40,.24),.55,1,.3); C_=Tr((-2.35,0,0))
    caja3(C_,1.35,1.0,1.0,'bobina',V1,.14); caja3(C_,1.02,.34,.34,'nucleo',HIE,.02); 
    for i in range(15): cilx(.33,-.46+i*.063,-.46+i*.063+.056,'vuel',cop,0,0,C_,56,bis=.02)
    caja3(C_@Tr((0,0,.56)),1.10,.80,.16,'tapa',NEG,.04); ficha(C_@Tr((-.30,-.10,.74)),0,None,.44); cilx(.11,-.08,.10,'ojo',INOX,.0,0,C_@Tr((.45,.10,.62))@Ry(90),40)
    torx([(-1.72,.36),(-1.55,.30),(.15,.30),(.30,.36)],'capuchon',V1,seg=110); torx([(-1.70,.375),(-1.62,.375),(-1.62,.41),(-1.70,.41)],'l',brillo(k),seg=110,cerrar=True); torx([(.24,.365),(.30,.365),(.30,.40),(.24,.40)],'l',brillo(k),seg=110,cerrar=True)
    heli((-1.66,0,0),(-.52,0,0),.095,13,.020,ACE); 
    p=[(-.52,0),(-.52,.10),(-.36,.10),(-.34,.085),(-.30,.085)]; torx(p+[(-.30,0)],'ter',COB,seg=48,bis=.01); p=[(-.32,0),(-.32,.15)]
    for i in range(5): p+=[(-.18+i*.14,.17),(-.14+i*.14,.205),(-.09+i*.14,.205),(-.06+i*.14,.17)]
    torx(p+[(.62,.19),(.72,.22),(.80,.22),(.80,0)],'ceram',CER,seg=90,bis=.008)
    torx([(.78,0),(.78,.27),(.84,.30),(.96,.30),(.96,0)],'cuello',INOX,seg=90,bis=.01); torx([(.94,0),(.94,.40),(1.26,.40),(1.26,0)],'hexa',INOX,seg=6,bis=.03); torx([(1.26,0),(1.26,.31),(1.36,.31),(1.36,.35),(1.42,.35),(1.42,0)],'arand',ACE,seg=90,bis=.008)
    p=[(1.42,0),(1.42,.25)]
    for i in range(13): p+=[(1.46+i*.068,.25),(1.494+i*.068,.285)]
    torx(p+[(2.38,.25),(2.40,.17),(2.30,.15),(2.30,0)],'rosca',ACE,seg=96); torx([(2.28,.0),(2.28,.12),(2.50,.075),(2.52,0)],'aisl',CER,seg=60,bis=.006); torx([(2.50,0),(2.50,.045),(2.62,.045),(2.62,0)],'elec',INOX,seg=40,bis=.004)
    tubo([(2.36,0,-.21),(2.58,0,-.215),(2.745,0,-.13),(2.745,0,.05)],.040,'masa',INOX); ch=mat('chis',(.5,.75,1),0,.3,(.35,.65,1),14)
    c_=bpy.data.curves.new('ch','CURVE'); c_.dimensions='3D'; c_.bevel_depth=.011; s=c_.splines.new('POLY'); s.points.add(4)
    for q,v in zip(s.points,((2.62,0,.01),(2.645,.01,.035),(2.665,-.01,-.02),(2.69,.01,.02),(2.71,0,0))): q.co=(*v,1)
    o=bpy.data.objects.new('ch',c_); col.objects.link(o); c_.materials.append(ch); cenv,cam=(0,0,.1),(-66,22)
elif que in ('distribucion','correa'):      # la misma distribución, con cadena o con correa dentada
    CO=que=='correa'; ks,kc,kl_,kg_=(3,est[0],3,3) if CO else est; yl,zl=.78,1.15; xf=-1.55; FA=ALM; RO=ALM if ks in(0,3) else tk(ks,(.5,.52,.55),.7,.8,.35)
    for s in (-1,1):
        cilx(.12,xf,2.6,'leva',ALM,s*yl,zl)
        for i in range(4):
            for q in (0,.36):
                g=math.radians((0,90,270,180)[i]+(40 if s>0 else 200)); P=[]
                for t in range(48): th=2*math.pi*t/48; rr=.19+.13*max(0,math.cos(th))**3; P.append((rr*math.sin(th+g),rr*math.cos(th+g)))
                prisma(P,-.075,.075,'lev',ALM,Tr((-.62+i*.82+q,s*yl,zl)),.01)
            cilx(.165,-.95+i*.82,-.82+i*.82,'coj',FA,s*yl,zl)
        M=Tr((xf,s*yl,zl)); torx([(-.10,.55),(.16,.55),(.16,.62),(-.10,.62)],'casq',FA,M,seg=130,bis=.012,cerrar=True); torx([(.16,0),(.16,.62),(.20,.62),(.20,0)],'fondo',HIE,M,seg=130); prisma([(rr*math.sin(2*math.pi*(i+f)/34),rr*math.cos(2*math.pi*(i+f)/34)) for i in range(34) for f,rr in ((-.3,.62),(-.12,.68),(.12,.68),(.3,.62))],.22,.32,'corona',ACE,M,.004,1)
        for i in range(4): prisma([(-.10,.40),(.10,.40),(.13,.56),(-.13,.56)],-.09,.15,'tope',FA,M@Rx(90*i+45),.01); prisma([(-.055,.18),(.055,.18),(.055,.535),(-.055,.535)],-.09,.15,'paleta',RO,M@Rx(90*i+14*s),.01)
        torx([(-.09,0),(-.09,.26),(.15,.26),(.15,0)],'rotor',RO,M,seg=90,bis=.01); cilx(.12,-.20,-.09,'bul',ACE,0,0,M,6); torx([(-.125,.40),(-.105,.40),(-.105,.60),(-.125,.60)],'v',GL(.5,.05),M,seg=100,cerrar=True); torx([(-.14,.575),(-.10,.575),(-.10,.625),(-.14,.625)],'l',brillo(ks),M,seg=130,cerrar=True)
        MS=Tr((xf+.55,s*yl,zl+.42)); sensor(Tr((2.35,s*yl,zl+.18)),kl_,.5,.10) if s<0 else None
    M=Tr((xf,0,-1.55)); prisma([(rr*math.sin(2*math.pi*(i+f)/18),rr*math.cos(2*math.pi*(i+f)/18)) for i in range(18) for f,rr in ((-.3,.31),(-.12,.37),(.12,.37),(.3,.31))],.22,.32,'pinon',ACE,M,.004,1); cilx(.20,-.15,2.0,'cig',ACE,0,0,M); cilx(.30,-.22,.05,'cb',HIE,0,0,M); torx([(-.235,.24),(-.215,.24),(-.215,.29),(-.235,.29)],'lc',brillo(kc),M,seg=90,cerrar=True)
    def arco(cy,cz,r,a0,a1,n_=22): return [(cy+r*math.sin(math.radians(a0+(a1-a0)*j/n_)),cz+r*math.cos(math.radians(a0+(a1-a0)*j/n_))) for j in range(n_+1)]
    P=arco(-yl,zl,.66,-98,0)+arco(yl,zl,.66,0,98)+arco(0,-1.55,.35,98,262); Q=P+[P[0]]; T_=[0]
    for u,v in zip(Q,Q[1:]): T_.append(T_[-1]+math.dist(u,v))
    e1,e2=(ACE,FOR) if kc in(0,3) else (tk(kc,(.5,.53,.57),.9,.8,.3),tk(kc,(.3,.3,.32),.5,.8,.4)); n_=2*int(T_[-1]/.22)
    if CO:
        GO=mat('goma',(.075,.08,.088),0,.55,coat=.15) if kc in(0,3) else tk(kc,(.22,.22,.23),.9,.2,.5); LO=mat('lomo',(.17,.18,.19),0,.6) if kc in(0,3) else GO; R_=[]
        for i in range(len(P)):
            u,v=P[i-1],P[(i+1)%len(P)]; dy,dz=v[0]-u[0],v[1]-u[1]; l_=math.hypot(dy,dz); ny,nz=-dz/l_,dy/l_; y,z=P[i]; R_.append([Vector((xf+.27+x,y+ny*o_,z+nz*o_)) for x,o_ in ((-.19,-.012),(.19,-.012),(.19,.052),(-.19,.052))])
        malla(R_+[R_[0]],'correa',GO,0,True,False); n_=2*int(T_[-1]/.13)
    for j in range(n_):
        d=T_[-1]*j/n_; h=max(i for i in range(len(P)) if T_[i]<=d+1e-9); u,v=Q[h],Q[h+1]; f=(d-T_[h])/max(1e-6,T_[h+1]-T_[h]); y=u[0]+(v[0]-u[0])*f; z=u[1]+(v[1]-u[1])*f; an=math.atan2(v[0]-u[0],v[1]-u[1]); M=Tr((xf+.27,y,z))@Rx(-math.degrees(an))
        if CO:
            if j%2==0: prisma([(.008,-.036),(.058,-.022),(.058,.022),(.008,.036)],-.185,.185,'diente',GO,M,.006,1)
            else: prisma([(-.056,-.012),(-.050,-.012),(-.050,.012),(-.056,.012)],-.13,.13,'marca',LO,M,0,1)
            continue
        for s in ((-.075,.075) if j%2 else (-.045,.045)): prisma([(-.045,-.085),(.045,-.085),(.045,.085),(-.045,.085)],s-.012,s+.012,'esl',e1 if j%2 else e2,M,.004,1)
        cilx(.035,-.09,.09,'rod',ACE,0,.055,M,14,bis=0)
    GU=mat('gui',(.10,.11,.125),0,.4,coat=.3)
    if CO:      # en vez de las guías de la cadena, el rodillo que la tensa
        cilx(.27,xf+.07,xf+.47,'tensor',ALM,-1.19,-.39); cilx(.10,xf+.02,xf+.52,'eje',ACE,-1.19,-.39)
    for s in (() if CO else (-1,1)):
        p0,p1=(s*1.30,.75),(s*.52,-1.25); W_=[]
        for i in range(13): t=i/12; y=p0[0]+(p1[0]-p0[0])*t; z=p0[1]+(p1[1]-p0[1])*t; W_.append((y,z))
        prisma([(y+s*.06,z) for y,z in W_]+[(y+s*(.16+.05*math.sin(math.pi*i/12)),z) for i,(y,z) in reversed(list(enumerate(W_)))],xf+.17,xf+.37,'guia',GU,None,.01)
    sensor(Tr((xf+.27,.62,-1.75))@Rx(-105),kg_,.5,.10); cenv,cam=(0,0,-.15),(-38,24)
elif que=='aceite':
    kb,ks_=est[1],est[2]; OI=mat('ace',(.30,.19,.035),0,.12,(.30,.17,.02),.22,coat=.6) if k in(0,3) else tk(k,(.3,.2,.05),.7); V1=GL(.62,.03)
    prisma([(-1.15,.55),(1.15,.55),(1.05,-.35),(.85,-.60),(-.85,-.60),(-1.05,-.35)],-2.3,1.5,'carter',V1,None,.16,6); prisma([(-1.0,-.08),(1.0,-.08),(.96,-.30),(.78,-.52),(-.78,-.52),(-.96,-.30)],-2.18,1.38,'aceite',OI,None,.10,5)
    prisma([(-1.28,.55),(1.28,.55),(1.28,.64),(-1.28,.64)],-2.42,1.62,'brida',ALM,None,.03)if 0 else marco([Vector(v) for v in ((-2.38,-1.24,.58),(1.58,-1.24,.58),(1.58,1.24,.58),(-2.38,1.24,.58),(-2.38,-1.24,.58))],.055,ALM)
    for i in range(7):
        for s in (-1,1): torno([(0,0),(.055,0),(.055,.07),(0,.07)],'t',ACE,Tr((-2.2+i*.6,s*1.24,.62)),6,.006)
    torno([(0,-.42),(.36,-.42),(.36,-.34),(.12,-.14),(.09,-.10),(0,-.10)],'colador',HIE,Tr((-1.1,0,0)),64,.01); tubo([(-1.1,0,-.14),(-1.1,0,.35),(-1.15,0,.85),(-1.45,0,1.12)],.085,'chupa',INOX)
    MB=Tr((-1.75,0,1.35)); G_=ACE if kb in(0,3) else tk(kb,(.5,.53,.57),.7,1,.3); F=MB@Rz(-90)@Ry(0); B2=MB@Rz(90); 
    prisma([(-.72,-.44),(.72,-.44),(.80,-.30),(.80,.30),(.72,.44),(-.72,.44),(-.80,.30),(-.80,-.30)],-.24,.24,'bomba',V1,B2,.06,4); engranaje(B2@Tr((0,-.31,0)),.36,13,.34,G_,al=.10); engranaje(B2@Tr((0,.31,0))@Rx(14),.36,13,.34,G_,al=.10)
    for s in (-1,1): cilx(.07,-.42,.36,'e',ACE,s*.31,0,B2)
    tubo([(-1.0,0,1.38),(-.4,0,1.45),(.3,0,1.45),(.85,0,1.40)],.09,'gal',INOX)
    MF=Tr((1.45,-.1,1.05)); torno([(0,.30),(.58,.30),(.58,.55),(.30,.62),(0,.62)],'cab',ALM,MF,72,.03); torno([(.56,.30),(.56,-.88),(.48,-1.0),(0,-1.02)],'vaso',V1,MF,96); marco([Vector(v) for v in ((-2.38,-1.24,.645),(1.58,-1.24,.645),(1.58,1.24,.645),(-2.38,1.24,.645),(-2.38,-1.24,.645))],.020,brillo(k)); torx([(.245,0),(.275,0),(.275,.11),(.245,.11)],'lb',brillo(kb),B2@Tr((0,.31,0)),seg=60) ; aro(MF,.585,HIE,.04,.36)
    R_=[]
    for z in (-.85,.24): R_.append([MF@Vector(((.44 if j%2 else .30)*math.cos(2*math.pi*j/72),(.44 if j%2 else .30)*math.sin(2*math.pi*j/72),z)) for j in range(72)])
    malla(R_,'pliegues',PAP,.012,True,False); torno([(.10,-.80),(.13,-.80),(.13,.28),(.10,.28)],'tubi',INOX,MF,40,0,True)
    for z in (-.88,.24): torno([(.12,z),(.46,z),(.46,z+.035),(.12,z+.035)],'tapita',HIE,MF,72,.006,True)
    sensor(MF@Tr((0,0,.62)),ks_,.6,.13); tubo([(-.1,1.0,.3),(-.1,1.15,1.2),(-.05,1.2,2.0)],.045,'vari',INOX); torno([(.13,-.03),(.19,-.03),(.19,.03),(.13,.03)],'argolla',mat('arg',(.75,.62,.08),0,.4),Tr((-.05,1.2,2.17))@Rx(90),48,.012,True)
    cenv,cam=(-.3,0,.4),(-64,20)
elif que=='dpf':                # filtro de partículas y su sensor de presión
    kf,kp=est; I=Matrix(); cano(I,-3.2,-1.53,-1); sold(I,-1.55); cata(I,kf,1.0); tapones(I,1.0); sold(I,1.55); cano(I,1.53,3.2,1)
    c1=NEG if kp in(0,3) else tk(kp,(.05,.05,.06),.8); MP=Tr((0,.25,1.45)); caja3(MP,.75,.45,.42,'dp',c1,.06); marco([MP@Vector(v) for v in ((-.39,-.24,-.10),(.39,-.24,-.10),(.39,.24,-.10),(-.39,.24,-.10),(-.39,-.24,-.10))],.016,brillo(kp)); ficha(MP@Tr((0,0,.30)))
    for s,x in ((-1,-1.95),(1,1.95)): tubo([(s*.2,.25,1.25),(s*.55,.22,1.12),(x-s*.10,.05,1.0),(x,0,.62),(x,0,.20)],.055,'m',NEG if kp in(0,3) else tk(kp,(.05,.05,.06),.55)); torno([(0,.18),(.10,.18),(.10,.34),(0,.34)],'n',INOX,Tr((x,0,0)),6,.01)
    cenv,cam=(0,0,.4),(-66,20)
elif que=='scr':                # urea: catalizador, tanque con inyector, sensor de NOx
    kc,ku,kn=est; I=Matrix(); cano(I,-3.6,-1.38,-1); sold(I,-1.40); cata(I,kc,.85); sold(I,1.40); cano(I,1.38,3.2,1)
    MI=Tr((-2.05,0,.20))@Ry(22); cu=INOX if ku in(0,3) else tk(ku,(.6,.6,.62),.6,1,.3); torno([(0,-.10),(.10,-.10),(.10,.08),(.20,.08),(.20,.20),(.13,.24),(.13,.55),(0,.55)],'inyu',cu,MI,48,.012); aro(MI,.135,brillo(ku),.03,.36)
    LU=rayos('liu',(.12,.45,1) if ku in(0,3) else CE[ku],.5,.28,1.2,.9,.2); MU=Tr((-1.35,.55,1.75)); caja3(MU,1.35,.85,.80,'urea',GL(.6,.04),.12); caja3(MU@Tr((0,0,-.12)),1.20,.70,.44,'liq',LU,.08); torno([(0,.36),(.17,.36),(.17,.54),(0,.55)],'tapu',mat('tu',(.03,.14,.55),0,.35,coat=.4),MU@Tr((.35,0,0)),24,.02); marco([MU@Vector(v) for v in ((-.70,-.44,-.36),(.70,-.44,-.36),(.70,.44,-.36),(-.70,.44,-.36),(-.70,-.44,-.36))],.018,brillo(ku)); tubo([MU@Vector((-.55,-.2,-.38)),(-2.08,.2,1.10),(-1.88,.05,.95),MI@Vector((0,0,.54))],.045,'mu',NEG)
    info=[(4,kn,sondaM(Tr((2.35,0,0)),kn))]; cenv,cam=(0,0,.5),(-66,20)
elif que=='alternador':
    V1=GL(.62,.03); cop=COB if k in(0,3) else tk(k,(.62,.40,.24),.5,1,.3); 
    torx([(-1.05,.30),(-1.02,.85),(-.85,1.08),(.85,1.08),(1.02,.90),(1.08,.30)],'carc',V1,seg=130)
    for x in (-.92,.92): torx([(x-.05,1.05),(x+.05,1.05),(x+.05,1.13),(x-.05,1.13)],'aroc',ALM,seg=130,bis=.012,cerrar=True)
    torarc([(-.42,.90),(.42,.90)],'estator',HIE,math.radians(-15),math.radians(225),gr=.20)
    for i in range(36):
        t=math.radians(-13+i*236/35)
        for s in (-1,1): f=lambda a,r,x:(x,r*math.sin(a),r*math.cos(a)); tubo([f(t,.86,s*.42),f(t+.04,.90,s*.60),f(t+.12,.94,s*.60),f(t+.17,.94,s*.42)],.032,'bobe',cop)
    for i in range(12):
        s=1 if i%2 else -1; a0=2*math.pi*i/12; malla([[Vector((s*(.44-.80*u),.70*math.sin(a0+w_*(.235-.12*u)),.70*math.cos(a0+w_*(.235-.12*u)))) for w_ in (-1,-.6,-.2,.2,.6,1)] for u in (0,.25,.5,.75,1)],'garra',ACE if k in(0,3) else tk(k,(.5,.53,.57),.25,1,.3),.09,False)
    for s in (-1,1): torx([(s*.40,.12),(s*.40,.70),(s*.50,.70),(s*.50,.12)],'pl',ACE,seg=12,bis=.02,cerrar=True)
    for i in range(16): cilx(.56,-.34+i*.043,-.34+i*.043+.038,'camp',cop,seg=64,bis=.012)
    for a in range(9): pala(Tr((-.70,0,0))@Ry(90),.25,.72,2*math.pi*a/9,.30,.16,ALM,.02)
    cilx(.10,-1.75,1.25,'eje',ACE); polea(-1.48,.52,.42,HIE); cilx(.15,-1.82,-1.68,'tu',ACE,seg=6); torx([(-1.24,.525),(-1.20,.525),(-1.20,.56),(-1.24,.56)],'l',brillo(k),seg=120,cerrar=True); torx([(.985,1.09),(1.03,1.0),(1.05,1.02),(1.0,1.115)],'l',brillo(k),seg=120,cerrar=True)
    for z in (1.22,-1.22): prisma([(-.16,z-.22),(.16,z-.22),(.16,z+.10),(.08,z+.18),(-.08,z+.18),(-.16,z+.10)],-.98,-.80,'oreja',ALM,None,.03); cilx(.075,-1.02,-.76,'ag',NEG,0,z+.02)
    torx([(1.05,0),(1.05,.62),(1.40,.58),(1.46,.50),(1.46,0)],'tapa',NEG,seg=90,bis=.03); M=Tr((1.15,-.40,.72)); torno([(0,-.1),(.06,-.1),(.06,.42),(0,.42)],'borne',COB,M,24,.006); aro(M,.10,brillo(k),.03,.16); tubo([M@Vector(v) for v in ((0,0,.36),(.05,-.05,.7),(.5,-.2,.95),(1.0,-.1,.9))],.075,'cab',mat('cr',(.45,.03,.03),0,.35,coat=.4))
    cenv,cam=(-.1,0,0),(-52,18)
elif que=='arranque':
    V1=GL(.62,.03); cop=COB if k in(0,3) else tk(k,(.62,.40,.24),.5,1,.3); torx([(-.55,.30),(-.50,.62),(1.50,.62),(1.55,.30)],'carc',V1,seg=130)
    for x in (-.45,1.45): torx([(x-.06,.60),(x+.06,.60),(x+.06,.67),(x-.06,.67)],'ar',ALM,seg=120,bis=.012,cerrar=True)
    for i in range(18): t=2*math.pi*i/18; prisma([(-.045,.24),(.045,.24),(.055,.38),(-.055,.38)],-.20,.85,'lam',HIE,Rx(20*i),.008)
    cilx(.26,-.18,.83,'ind',HIE); 
    for s,x in ((-1,-.20),(1,.85)): torx([(x,.18),(x+s*.10,.24),(x+s*.12,.34),(x,.38)],'cab',cop,seg=18,bis=.02)
    for i in range(20): prisma([(-.022,.12),(.022,.12),(.030,.20),(-.030,.20)],1.02,1.32,'col',cop,Rx(18*i),.003)
    for a in (225,315): malla([[Rx(a)@Vector((x,r_*math.sin(w_),r_*math.cos(w_))) for w_ in (-.5,-.3,-.1,.1,.3,.5) for r_ in (.50,)] for x in (-.25,.95)],'iman',NEG,.11,False)
    cilx(.07,-1.95,1.62,'eje',ACE); torx([(-.50,.62),(-.75,.60),(-.95,.44),(-1.05,.40)],'nariz',ALM,seg=110) ; torx([(1.50,0),(1.50,.60),(1.62,.52),(1.66,0)],'tapa',ALM,seg=100,bis=.02)
    engranaje(Tr((-1.62,0,0)),.33,11,.42,ACE if k in(0,3) else tk(k,(.5,.53,.57),.7,1,.3),al=.13); cilx(.26,-1.40,-1.02,'rueda libre',HIE,bis=.03)
    torx([(-.45,0),(-.45,.33),(.95,.33),(1.0,.30),(1.22,.26),(1.22,0)],'solen',INOX,Tr((0,0,1.0)),seg=100,bis=.02); torx([(.60,.335),(.68,.335),(.68,.365),(.60,.365)],'l',brillo(k),Tr((0,0,1.0)),seg=110,cerrar=True); torx([(-1.08,.41),(-1.02,.41),(-1.02,.445),(-1.08,.445)],'l',brillo(k),seg=110,cerrar=True)
    caja3(Tr((-.72,0,.62))@Ry(12),.12,.14,1.0,'horq',HIE,.03); cilx(.13,-.80,-.45,'nuc',ACE,0,1.0)
    for y in (-.13,.13): cilx(.05,1.2,1.42,'bor',COB,y,1.0)
    tubo([(1.38,-.13,1.0),(1.75,-.2,1.05),(2.1,-.3,1.35),(2.2,-.3,1.8)],.075,'cabr',mat('cr',(.45,.03,.03),0,.35,coat=.4)); tubo([(1.36,.13,1.0),(1.60,.2,.85),(1.52,.15,.55)],.06,'puente',COB)
    Rg=3.0; C_=Tr((-1.62,0,-(Rg+.27))); P=[]
    for g in range(-7,7):
        for f,rr in ((-.30,Rg-.11),(-.14,Rg),(.14,Rg),(.30,Rg-.11)): t=math.radians((g+f+.5)*3.6); P.append((rr*math.sin(t),rr*math.cos(t)))
    t0,t1=math.atan2(*P[-1]),math.atan2(*P[0]); P+=[((Rg-.55)*math.sin(t0+(t1-t0)*i/20),(Rg-.55)*math.cos(t0+(t1-t0)*i/20)) for i in range(21)]; prisma(P,-.16,.16,'volante',FOR,C_,.008,2)
    cenv,cam=(0,0,.1),(-58,18)
elif que=='hibrido':            # batería grande, motor eléctrico
    kb,km=est; V1=GL(.6,.03); B_=Tr((-1.6,0,-.25)); caja3(B_,4.0,2.1,1.05,'pack',V1,.12); caja3(B_@Tr((0,0,-.48)),4.15,2.25,.10,'base',ALM,.03); CE_=mat('cel',(.16,.18,.21),1,.38) if kb in(0,3) else tk(kb,(.2,.22,.25),.45,.6,.4)
    for s in (-1,1):
        for i in range(14):
            M=B_@Tr((-1.72+i*.265,s*.48,-.06)); caja3(M,.215,.82,.68,'celda',CE_,.02); caja3(M@Tr((0,0,.355)),.17,.76,.03,'tapac',ALM,.006)
            for y in (-.24,.24): torno([(0,.36),(.05,.36),(.05,.41),(0,.41)],'bo',COB,M@Tr((0,y,0)),20)
            if i%2==0 and i<13: caja3(B_@Tr((-1.72+(i+.5)*.265,s*.48+(.24),.36)),.36,.12,.025,'barra',COB,.006)
            elif i<13: caja3(B_@Tr((-1.72+(i+.5)*.265,s*.48-(.24),.36)),.36,.12,.025,'barra',COB,.006)
    marco([B_@Vector(v) for v in ((-2.06,-1.10,-.42),(2.06,-1.10,-.42),(2.06,1.10,-.42),(-2.06,1.10,-.42),(-2.06,-1.10,-.42))],.024,brillo(kb))
    MM=Tr((2.35,0,.10)); cop=COB if km in(0,3) else tk(km,(.62,.40,.24),.5,1,.3); torx([(-.72,.30),(-.70,.95),(.85,.95),(.88,.30)],'carcm',V1,MM,seg=130); torarc([(-.40,.78),(.52,.78)],'estm',HIE,math.radians(-15),math.radians(225),MM,gr=.20)
    for x in (-.72,.86): torx([(x-.05,.93),(x+.05,.93),(x+.05,1.02),(x-.05,1.02)],'am',ALM,MM,seg=130,bis=.012,cerrar=True)
    for i in range(30):
        t=math.radians(-13+i*236/29)
        for s,x in ((-1,-.40),(1,.52)): f=lambda a,r,x_:MM@Vector((x_,r*math.sin(a),r*math.cos(a))); tubo([f(t,.74,x),f(t+.05,.78,x+s*.17),f(t+.15,.82,x+s*.17),f(t+.21,.82,x)],.034,'bobm',cop)
    cilx(.60,-.38,.50,'rotor',ALM,0,0,MM,96,bis=.02)
    for i in range(8): prisma([(-.16,.585),(.16,.585),(.14,.625),(-.14,.625)],-.34,.46,'imanr',NEG,MM@Rx(45*i),.006)
    cilx(.12,-1.0,1.25,'ejem',ACE,0,0,MM); torx([(-.80,.98),(-.77,.98),(-.77,1.04),(-.80,1.04)],'lm',brillo(km),MM,seg=130,cerrar=True); torx([(.93,.98),(.96,.98),(.96,1.04),(.93,1.04)],'lm',brillo(km),MM,seg=130,cerrar=True)
    IV=MM@Tr((.05,.05,1.32)); caja3(IV,1.35,.95,.46,'inv',ALM,.06)
    for i in range(9): caja3(IV@Tr((-.54+i*.135,0,.27)),.04,.80,.10,'al',ALM,.008)
    CN=mat('cn',(.03,.05,.09),0,.35,coat=.5)
    for y in (-.22,.12): tubo([B_@Vector((1.95,y,.20)),(.95,y,.35),(1.15,y,1.15),(1.72,y+.02,1.42)],.075,'hv',CN)
    for i in range(3): tubo([IV@Vector((-.35+i*.35,-.45,-.05)),IV@Vector((-.35+i*.35,-.75,-.12)),IV@Vector((-.35+i*.35,-.78,-.45)),MM@Vector((-.30+i*.35,-.60,.74))],.055,'fase',CN)
    cenv,cam=(0,0,.2),(-64,24)
elif que=='aire':
    ks_=est[1]; V1=GL(.62,.03); PI_=ALU if k in(0,3) else tk(k,(.8,.8,.82),.4,1,.3); torx([(-.75,.30),(-.70,.80),(.95,.80),(1.0,.30)],'carc',V1,seg=130); torx([(.95,0),(.95,.84),(1.45,.80),(1.52,.70),(1.52,0)],'tapa',ALM,seg=110,bis=.03); torx([(-1.0,.30),(-.95,.55),(-.72,.84),(-.62,.84),(-.62,.30)],'frente',ALM,seg=110,bis=.02)
    polea(-1.30,.80,.44,HIE); torx([(-1.62,0),(-1.62,.30),(-1.60,.62),(-1.54,.66),(-1.54,0)],'emb',INOX,seg=90,bis=.012); cilx(.11,-1.72,.9,'eje',ACE); 
    for a in range(3): caja3(Tr((-1.64,0,0))@Rx(120*a)@Tr((0,0,.40)),.04,.20,.36,'fl',ACE,.015)
    torx([(-.05,0),(-.05,.60),(.05,.60),(.05,0)],'plato',HIE,Tr((-.05,0,0))@Ry(20),seg=100,bis=.012)
    for i in range(6):
        t=2*math.pi*i/6+.3; y,z=.52*math.sin(t),.52*math.cos(t); d=-z*math.tan(math.radians(20))*-1*-1; cilx(.165,.30+d*.6,.62+d*.6,'pis',PI_,y,z,seg=48); cilx(.05,-.05+d*.6,.32+d*.6,'vas',ACE,y,z); torx([(.28,.185),(.94,.185)],'cil',GL(.4,.03),Tr((0,y,z)),seg=48)
    torx([(-.60,.845),(-.54,.845),(-.54,.88),(-.60,.88)],'l',brillo(k),seg=120,cerrar=True); torx([(.86,.81),(.92,.81),(.92,.865),(.86,.865)],'l',brillo(k),seg=120,cerrar=True)
    for y,r,p in ((-.30,.10,((1.25,-.30,.75),(1.25,-.32,1.25),(1.6,-.4,1.55),(2.5,-.5,1.55),(3.0,-.5,1.35))),(.30,.14,((1.25,.30,.75),(1.25,.32,1.45),(1.6,.35,1.95),(2.5,.35,2.0),(3.0,.35,1.85)))): tubo(p,r,'linea',ALU); torno([(0,-.12),(r+.10,-.12),(r+.10,.12),(0,.12)],'racor',ALM,Tr((1.25,y,.88)),6,.02)
    sensor(Tr((2.1,-.47,1.62)),ks_,.5,.12); 
    for a in (35,145,215,325): t=math.radians(a); cilx(.09,-.66,1.40,'per',ALM,.93*math.sin(t),.93*math.cos(t),seg=36); cilx(.06,-.78,-.66,'tt',ACE,.93*math.sin(t),.93*math.cos(t),seg=6)
    cenv,cam=(.2,0,.3),(-56,18)
elif que=='airesec':            # bomba, válvula y múltiple de escape
    V1=GL(.62,.03); B_=Tr((-2.7,0,-.2)); kv=est[1]; cu=NEG if k in(0,3) else tk(k,(.05,.05,.06),.7); cv=NEG if kv in(0,3) else tk(kv,(.05,.05,.06),.7)
    torno([(.30,-.55),(.80,-.50),(.86,-.40),(.86,.0),(.30,.10)],'carb',V1,B_,110); torno([(0,.02),(.46,.02),(.46,1.05),(.38,1.18),(0,1.20)],'mot',cu,B_,90,.03); torno([(0,-.66),(.34,-.66),(.34,-.52),(0,-.52)],'boc',NEG,B_,60,.02); aro(B_,.465,brillo(k),.035,.16)
    torno([(0,-.46),(.74,-.46),(.74,-.42),(0,-.42)],'dis',ALM,B_,90,.006)
    for a in range(16): pala(B_@Tr((0,0,-.26)),.30,.74,2*math.pi*a/16,.10,.30,ALM,.022,.35)
    ficha(B_@Tr((.0,-.47,.85))@Rx(90)); tubo([(-1.95,.0,-.42),(-1.35,-.05,-.42),(-1.0,-.10,.1),(-.85,-.10,.62),(-.45,-.08,.90),(-.02,0,.90)],.20,'mang',NEG)
    MV=Tr((.32,0,.90)); torx([(-.36,.22),(-.22,.42),(.24,.42),(.36,.22)],'valv',V1,MV,seg=100); torx([(-.03,0),(-.03,.36),(.03,.36),(.03,0)],'disc',ACE if kv in(0,3) else tk(kv,(.6,.6,.62),.9,1,.3),MV,seg=90,bis=.008); torno([(0,.30),(.30,.36),(.34,.46),(.34,.70),(.26,.80),(0,.82)],'diaf',cv,MV,80,.02); aro(MV,.345,brillo(kv),.03,.52); torno([(0,.80),(.05,.80),(.05,1.05),(0,1.05)],'niple',NEG,MV,24)
    tubo([(.68,0,.90),(1.1,.02,.92),(1.35,.05,.70),(1.40,.05,.30)],.10,'metal',INOX); cilx(.11,.95,3.75,'rampa',INOX,.05,.28)
    for i in range(4):
        x=1.15+i*.80; tubo([(x,.62,.0),(x,.15,.0),(x+(2.35-x)*.12,-.30,-.22),(x+(2.35-x)*.45,-.45,-.75),(2.35+(x-2.35)*.22,-.45,-1.15)],.19,'mult',ALM); tubo([(x,.05,.28),(x,.05,.10)],.05,'pico',INOX)
    caja3(Tr((2.35,.66,0)),2.95,.10,.62,'bri',HIE,.03); torno([(.0,-.35),(.36,-.35),(.36,-.22),(.40,-.05),(.40,.12),(0,.14)],'cole',ALM,Tr((2.35,-.45,-1.22)),60,.03); cenv,cam=(.4,0,0),(-64,18)
elif que=='puerta':             # cerradura, levantavidrios
    kc,kl=est; V1=GL(.85,.045); Q=Rz(90); f=lambda L_:[(-x,z) for x,z in L_]
    prisma(f([(-1.85,-.95),(-1.60,-1.35),(1.55,-1.35),(1.78,-1.0),(1.88,-.2),(1.86,.42),(-1.95,.42),(-1.98,-.4)]),-.17,.17,'panel',V1,Q,.07,4)
    prisma(f([(-1.72,.40),(-.62,1.50),(1.30,1.58),(1.70,.40)]),-.012,.012,'vidrio',rayos('vv',(.55,.80,1),.45,.16,1.4,.9,.3),Q,.004)
    W_=[(-1.90,0,.42),(-1.60,0,.72),(-.70,0,1.58),(-.50,0,1.66),(1.28,0,1.70),(1.42,0,1.62),(1.84,0,.42)]; marco([Vector(v) for v in W_+[W_[0]]],.055,NEG)
    ce_=NEG if kc in(0,3) else tk(kc,(.05,.05,.06),.9); L_=Tr((1.62,-.02,-.02)); caja3(L_,.34,.24,.62,'cerr',ALM if kc in(0,3) else tk(kc,(.5,.52,.55),.8,.8,.35),.04); caja3(L_@Tr((-.24,-.02,-.10)),.26,.22,.36,'motc',ce_,.04); marco([L_@Vector(v) for v in ((-.40,-.15,-.36),(.21,-.15,-.36),(.21,-.15,.36),(-.40,-.15,.36),(-.40,-.15,-.36))],.020,brillo(kc)); torno([(0,-.05),(.09,-.05),(.09,.05),(0,.05)],'g',ACE,L_@Tr((.20,-.02,.08))@Rx(90),36,.01)
    prisma([(-.055,-.10),(.055,-.10),(.075,.03),(0,.09),(-.075,.03)],-.36,.36,'manija',ALM,Tr((1.02,-.27,.22)),.03); 
    for x in (.70,1.34): torno([(0,0),(.06,0),(.06,.12),(0,.12)],'ap',ALM,Tr((x,-.15,.22))@Rx(90),30)
    tubo([(1.02,-.12,.16),(1.15,-.05,.02),(1.40,-.02,-.02)],.018,'var',ACE)
    ml=NEG if kl in(0,3) else tk(kl,(.05,.05,.06),.9); 
    for x in (-.95,.45): caja3(Tr((x,.02,-.35)),.09,.05,1.45,'riel',ALM,.012); caja3(Tr((x,-.04,.22)),.26,.07,.16,'carro',HIE,.02); cilx(.07,-.02,.02,'p',ACE,0,0,Tr((x,-.03,-1.02))@Rz(90),36); cilx(.07,-.02,.02,'p',ACE,0,0,Tr((x,-.03,.33))@Rz(90),36)
    caja3(Tr((-.25,-.02,.31)),1.75,.05,.06,'bar',ALM,.01); MM=Tr((-.25,-.04,-.42)); torno([(0,-.10),(.24,-.10),(.24,.07),(0,.07)],'red',ml,MM@Rx(90),72,.02); aro(MM@Rx(90),.245,brillo(kl),.022,.02); cilx(.12,.18,.72,'motl',ALM if kl in(0,3) else tk(kl,(.5,.52,.55),.8,.8,.35),0,-.12,MM,56,bis=.02)
    for a,b in (((-.95,-.03,.33),(-.25,-.05,-.22)),((-.95,-.03,-1.02),(-.25,-.05,-.62)),((.45,-.03,.33),(-.20,-.05,-.22)),((.45,-.03,-1.02),(-.20,-.05,-.62))): tubo([a,tuple((p+q)/2 for p,q in zip(a,b)),b],.012,'cab',ACE)
    PA=Tr((-1.45,-.10,-.78))@Rx(90); torno([(.27,0),(.36,0),(.36,.05),(.31,.07),(.27,.03)],'parl',NEG,PA,90,.01,True); torno([(0,.02),(.10,.02),(.27,.04)],'cono',HIE,PA,72); torno([(0,.02),(.09,.03),(.06,.06),(0,.07)],'cen',NEG,PA,48)
    tubo([(-2.55,.0,.05),(-2.15,0,.0),(-1.75,-.02,-.10),(-1.0,-.05,-.25),(-.48,-.05,-.42)],.035,'maz',NEG); tubo([(-1.2,-.05,-.20),(-.2,-.06,-.05),(.8,-.06,-.12),(1.28,-.04,-.14)],.028,'maz2',NEG)
    for z in (.12,-.85): caja3(Tr((-2.05,.05,z)),.20,.16,.24,'bis',ALM,.03)
    info=[(1,kc,L_@Vector((0,0,.4))),(2,kl,MM@Vector((0,0,-.4)))]; cenv,cam=(0,0,.1),(-70,14)
elif que in ('optica','farotrasero','luzpatente','antiniebla'):      # las luces: el faro de adelante, el de atrás, la que alumbra la patente y la de niebla
    VL=rayos('lente',(.55,.74,.95),.42,.030,1.7,.9,.30); CA=GL(.55,.03); Q=Rz(90); f=lambda L_:[(-x,z) for x,z in L_]; AT=Rx(90)      # AT: el eje de la luz mira para adelante
    esp=lambda q: ALU if q in(0,3) else tk(q,(.80,.82,.85),.42,1,.25); foco=lambda q: mat('foco%d'%q,(.86,.90,.94),0,.08,(.75,.82,.90),.10,.8) if q in(0,3) else brillo(q)
    def lampara(M,q,h=.34,r=.10):      # la lamparita: base de metal y ampolla
        torno([(0,-.20),(r*1.25,-.20),(r*1.25,.02),(0,.02)],'casq',INOX,M,40,.01); torno([(r*.85,.02),(r*.95,.06),(r,.14),(r,h-.08),(r*.72,h),(r*.35,h+.035),(0,h+.045)],'amp',foco(q),M,48)
    def cuenco(M,q,R_,h,r0=.13,luz=.62):      # el espejo de atrás, con su lamparita y el borde que se prende
        torno([(r0,0),(r0+(R_-r0)*.42,h*.13),(r0+(R_-r0)*.74,h*.42),(r0+(R_-r0)*.93,h*.76),(R_,h)],'espejo',esp(q),M,120).modifiers.new('s','SOLIDIFY').thickness=.018; lampara(M,q,h*luz,min(.11,R_*.22)); aro(M,R_,brillo(q),.022,h)
    def rayo(M,q,r0,r1,l):             # la luz que sale, solo si se prende
        ch=rayos('haz%d'%random.randrange(10**6),(.45,.65,.9) if q in(0,3) else CE[q],.02 if q in(0,3) else .22,.004 if q in(0,3) else .07,1.2,1.0,.0); malla([[M@Vector(((r0+(r1-r0)*u)*math.cos(2*math.pi*w_/72),(r0+(r1-r0)*u)*math.sin(2*math.pi*w_/72),l*u)) for w_ in range(72)] for u in (0,.33,.66,1)],'haz',ch)
    def redondo(L_,veces=3):           # las esquinas, redondeadas
        for _ in range(veces): L_=[p for u,v in zip(L_,L_[1:]+L_[:1]) for p in ((u[0]*.75+v[0]*.25,u[1]*.75+v[1]*.25),(u[0]*.25+v[0]*.75,u[1]*.25+v[1]*.75))]
        return L_
    if que=='optica':
        kb,ka_,kg_,kp_=est; B_=[(-2.10,.02),(-1.98,-.52),(-1.55,-.80),(.95,-.78),(1.55,-.52),(2.00,.02),(2.42,.86),(1.75,.96),(.30,.82),(-1.30,.52),(-1.95,.30)]; B_=redondo([(x*1.04,z*1.06) for x,z in B_])
        prisma(f(B_),-.10,.95,'caja',CA,Q,.10,5); prisma(f([(x*1.02,z*1.03) for x,z in B_]),-.17,-.10,'lente',VL,Q,.05,4); marco([Vector((x*1.03,-.16,z*1.05)) for x,z in B_+[B_[0]]],.045,NEG); prisma(f([(x*.95,z*.92) for x,z in B_]),.62,.67,'fondo',mat('bis',(.05,.055,.065),0,.35,coat=.4),Q,.03)
        cuenco(Tr((.72,.42,.0))@AT,kb,.60,.52); torx([(.0,0),(.0,.33),(.10,.33),(.16,.24),(.19,0)],'lupa',rayos('lup',(.6,.8,1),.5,.05,1.5,1.0,.4) if kb in(0,3) else rayos('lup2',CE[kb],.8,.35,1.2,2.2,.1),Tr((.72,.06,.0))@Rz(-90),seg=90)
        cuenco(Tr((-.66,.42,-.12))@AT,ka_,.52,.50); cuenco(Tr((1.62,.36,.42))@Rz(16)@AT,kg_,.27,.34,.08)
        ti=[Vector((x,-.02,z)) for x,z in ((-1.86,.02),(-1.80,-.40),(-1.45,-.62),(-.6,-.64),(.3,-.64),(1.0,-.62),(1.40,-.42))]
        for i in range(13):
            t=i/12*(len(ti)-1); h=min(int(t),len(ti)-2); p=ti[h].lerp(ti[h+1],t-h); torno([(0,-.05),(.062,-.05),(.062,.02),(0,.045)],'led',foco(kp_),Tr(p)@AT,28,.008); torno([(.066,-.02),(.090,-.02),(.090,.03),(.066,.03)],'arl',esp(kp_),Tr(p)@AT,28,0,True)
        tubo([tuple(p+Vector((0,.05,0))) for p in ti],.085,'guia',esp(kp_))
        tubo([tuple(p+Vector((0,-.03,-.105))) for p in ti],.020,'filo',brillo(kp_))
        for x,z in ((-1.72,.50),(1.95,1.06),(.4,-.94)): caja3(Tr((x,.55,z)),.34,.10,.30,'oreja',ALM,.03); torno([(0,0),(.07,0),(.07,.07),(0,.07)],'t',ACE,Tr((x,.50,z))@AT,6,.01)
        torno([(0,0),(.36,0),(.36,.14),(.30,.20),(0,.20)],'tapa',NEG,Tr((.72,.93,.0))@Rx(-90),60,.03); torno([(0,0),(.33,0),(.33,.14),(.27,.20),(0,.20)],'tapa',NEG,Tr((-.66,.93,-.12))@Rx(-90),60,.03)
        ficha(Tr((-1.35,1.05,-.25))@Rx(-90)); cenv,cam=(.15,0,.05),(-68,13)
        info=[(1,kb,Vector((.72,0,.6))),(2,ka_,Vector((-.66,0,.4))),(3,kg_,Vector((1.62,0,.7))),(4,kp_,Vector((-.6,0,-.7)))]
    elif que=='farotrasero':
        kf,kg_,kp_,kr=est; B_=[(-1.02,-1.62),(.62,-1.72),(.98,-1.20),(1.10,-.10),(1.04,1.10),(.72,1.72),(-.30,1.80),(-.78,1.10),(-1.05,.0)]; B_=redondo([(x*1.05,z*1.04) for x,z in B_])
        prisma(f(B_),-.06,.80,'caja',CA,Q,.10,5); prisma(f([(x*1.02,z*1.01) for x,z in B_]),-.14,-.06,'lente',VL,Q,.05,4); marco([Vector((x*1.03,-.12,z*1.02)) for x,z in B_+[B_[0]]],.045,NEG); prisma(f([(x*.94,z*.95) for x,z in B_]),.48,.53,'fondo',mat('bis',(.05,.055,.065),0,.35,coat=.4),Q,.03)
        for (x,z,sx,sz),q in (((.16,1.20,1.30,.92),kf),((.10,.36,1.72,.62),kg_),((.06,-.36,1.78,.62),kr),((-.06,-1.14,1.52,.78),kp_)):
            M=Tr((x,.40,z)); caja3(M,sx,.05,sz,'plano',esp(q),.02); marco([M@Vector((a*sx/2,-.30,b*sz/2)) for a,b in ((-1,-1),(1,-1),(1,1),(-1,1),(-1,-1))],.026,brillo(q))
            for a,b,w_,h_ in ((0,1,sx,.05),(0,-1,sx,.05),(1,0,.05,sz),(-1,0,.05,sz)): caja3(M@Tr((a*sx/2,-.13,b*sz/2)),w_,.32,h_,'pared',esp(q),.012)
            for i in range(int(sx/.13)): caja3(M@Tr((-sx/2+.07+i*.13,-.035,0)),.045,.05,sz-.08,'nervio',esp(q),.012)
            lampara(M@Tr((0,-.02,0))@AT,q,.32,.13)
        for x,z in ((-.62,1.50),(1.16,.55),(-1.12,-1.05)): caja3(Tr((x,.42,z)),.30,.10,.30,'oreja',ALM,.03); torno([(0,0),(.07,0),(.07,.07),(0,.07)],'t',ACE,Tr((x,.37,z))@AT,6,.01)
        ficha(Tr((.2,.92,-.3))@Rx(-90)); cenv,cam=(0,0,.05),(-62,12)
        info=[(1,kf,Vector((.2,0,1.8))),(2,kg_,Vector((.1,0,.5))),(3,kp_,Vector((0,0,-1.4))),(4,kr,Vector((0,0,-.4)))]
    elif que=='luzpatente':
        CH=mat('chapa',(.62,.65,.68),1,.42); prisma([(-.62,-1.02),(-.62,.14)][:0]+[(-1.72,-1.10),(1.72,-1.10),(1.72,.02),(-1.72,.02)],-.04,.04,'patente',CH,Tr((0,.10,-.12))@Q,.02,3); marco([Vector((x,.045,z)) for x,z in ((-1.64,-1.14),(1.64,-1.14),(1.64,-.18),(-1.64,-.18),(-1.64,-1.14))],.020,OSC)
        for i,x in enumerate((-1.22,-.80,.0-.02,.40,.82,1.24)):      # los lugares de las letras, sin letras
            if i==2: x=-.38
            caja3(Tr((x,.05,-.66)),.28,.03,.60,'signo',mat('sig',(.09,.10,.12),0,.5),.05)
        for x in (-1.45,1.45): torno([(0,0),(.055,0),(.055,.05),(0,.05)],'t',ACE,Tr((x,.05,-.25))@AT,24,.01)
        caja3(Tr((0,.42,.72)),3.9,.10,1.15,'paragolpe',GL(.7,.035),.05); caja3(Tr((0,.16,.60)),1.30,.62,.36,'cuerpo',CA,.10); caja3(Tr((0,.16,.80)),1.38,.68,.07,'tapa',NEG,.03); marco([Vector((x,y,.42)) for x,y in ((-.60,-.12),(.60,-.12),(.60,.44),(-.60,.44),(-.60,-.12))],.026,brillo(k))
        caja3(Tr((0,.16,.74)),1.10,.46,.05,'espejo',esp(k),.02); MS=Tr((-.36,.16,.60))@Ry(90); torno([(0,-.04),(.10,-.04),(.10,.06),(0,.06)],'casq',INOX,MS,40,.01); torno([(.10,.06),(.115,.12),(.115,.60),(.10,.66),(0,.66)],'amp',foco(k),MS,48); torno([(0,.66),(.10,.66),(.10,.76),(0,.76)],'casq',INOX,MS,40,.01)
        ch=rayos('haz',(.45,.65,.9) if k in(0,3) else CE[k],.02 if k in(0,3) else .26,.004 if k in(0,3) else .10,1.1,1.0,.0); malla([[Vector((sx*a,.14+sy*b,z)) for a,b in ((-1,-1),(1,-1),(1,1),(-1,1))] for sx,sy,z in ((.56,.20,.40),(1.05,.26,-.45),(1.55,.32,-1.25))],'haz',ch,0,True,False)
        if k not in(0,3): prisma([(-1.60,-1.10),(1.60,-1.10),(1.60,-.20),(-1.60,-.20)],-.004,.004,'reflejo',rayos('rfl',CE[k],.10,.16,1.0,1.2,.0),Tr((0,.03,0))@Q,0)
        else: prisma([(-1.60,-1.10),(1.60,-1.10),(1.60,-.20),(-1.60,-.20)],-.004,.004,'reflejo',rayos('rfl',(.4,.6,.8),.01,.001,1.0,.3,.0),Tr((0,.03,0))@Q,0)
        cable([(.62,.40,.72),(.95,.62,.86),(1.45,.66,1.05),(1.9,.66,1.10)],.04); cenv,cam=(0,0,-.18),(-64,12)
    else:                           # antiniebla
        M=Tr((0,.35,0))@AT; cuenco(M,k,1.02,.74,.17,.55); torno([(1.03,.74),(1.10,.74),(1.10,-.02),(.80,-.30),(.30,-.42),(0,-.42)],'casco',CA,M,130); torno([(0,.98),(.55,.94),(.90,.84),(1.05,.74),(1.05,.70),(.90,.80),(.55,.90),(0,.94)],'vidrio',VL,M,130); torno([(1.02,.66),(1.15,.66),(1.15,.84),(1.02,.84)],'cerco',NEG,M,130,.02,True)
        for i in range(9): x=-.80+i*.20; h=math.sqrt(max(.01,.92**2-x*x)); caja3(M@Tr((x,0,.90-.16*(x*x))),.030,2*h*.92,.030,'estria',ALM,.008)
        for s in (-1,1): caja3(Tr((s*1.22,.52,0)),.12,.42,.62,'sop',ALM,.03); torno([(0,0),(.09,0),(.09,.08),(0,.08)],'t',ACE,Tr((s*1.29,.52,0))@Ry(90*s),6,.01)
        caja3(Tr((0,.62,-1.30)),2.60,.40,.10,'pie',ALM,.03)
        for s in (-1,1): caja3(Tr((s*1.22,.62,-.80)),.12,.34,1.0,'pata',ALM,.03)
        torno([(0,0),(.30,0),(.30,.22),(.20,.34),(0,.34)],'cul',NEG,Tr((0,.77,0))@Rx(-90),60,.03); cable([(0,1.10,0),(.05,1.35,-.05),(.45,1.5,-.35),(1.0,1.5,-.75)],.05); cenv,cam=(0,0,-.12),(-64,12)
exec(_p2[_p2.index("S_=src[A:B]"):])

import os,bpy,bmesh,math,sys,json
from mathutils import Vector,Matrix
from bpy_extras.object_utils import world_to_camera_view as wcv
tipo=sys.argv[1]; estado=[int(c) for c in sys.argv[2]]; sal=sys.argv[3]; W=int(sys.argv[4]); SP=int(sys.argv[5])
bpy.ops.wm.read_factory_settings(use_empty=True); S=bpy.context.scene; col=S.collection
R=.43; T=.45; L=1.5; PASO=1.02
CFG={'L3':(1,[0,120,240]),'L4':(1,[0,180,180,0]),'L5':(1,[0,144,216,288,72]),'L6':(1,[0,120,240,240,120,0]),'V6':(2,[0,120,240]),'V8':(2,[0,90,270,180])}
ban,ang=CFG[tipo]; n=len(ang); N=n*ban
if ban==2: PASO=float(os.environ.get('PS',1.3))
inc=[0] if ban==1 else [math.radians(float(os.environ.get('AB',45))),-math.radians(float(os.environ.get('AB',45)))]
X=lambda i:(i-(n-1)/2)*PASO
# ---------- materiales
def mat(nom,base,metal=1,rug=.28,em=None,ef=0,coat=0):
    m=bpy.data.materials.new(nom); m.use_nodes=True; b=m.node_tree.nodes['Principled BSDF']
    b.inputs['Base Color'].default_value=(*base,1); b.inputs['Metallic'].default_value=metal; b.inputs['Roughness'].default_value=rug; b.inputs['Coat Weight'].default_value=coat
    if em: b.inputs['Emission Color'].default_value=(*em,1); b.inputs['Emission Strength'].default_value=ef
    return m
def rayos(nom,color,borde,min_,pot,ef=1.0,brillo=.25):
    """vidrio tipo radiografía: casi nada de frente, brillante en los bordes"""
    m=bpy.data.materials.new(nom); m.use_nodes=True; t=m.node_tree; t.nodes.clear(); a=t.nodes.new
    o=a('ShaderNodeOutputMaterial'); mx=a('ShaderNodeMixShader'); tr=a('ShaderNodeBsdfTransparent'); em=a('ShaderNodeEmission'); lw=a('ShaderNodeLayerWeight'); pw=a('ShaderNodeMath'); ml=a('ShaderNodeMath'); ad=a('ShaderNodeMath'); gl=a('ShaderNodeBsdfGlossy'); m2=a('ShaderNodeMixShader')
    lw.inputs['Blend'].default_value=.5; pw.operation='POWER'; pw.inputs[1].default_value=pot; ml.operation='MULTIPLY'; ml.inputs[1].default_value=borde; ad.operation='ADD'; ad.inputs[1].default_value=min_
    em.inputs['Color'].default_value=(*color,1); em.inputs['Strength'].default_value=ef; gl.inputs['Roughness'].default_value=.18; gl.inputs['Color'].default_value=(.8,.9,1,1); m2.inputs[0].default_value=brillo
    k=t.links.new; k(lw.outputs['Facing'],pw.inputs[0]); k(pw.outputs[0],ml.inputs[0]); k(ml.outputs[0],ad.inputs[0]); k(ad.outputs[0],mx.inputs[0]); k(tr.outputs[0],mx.inputs[1]); k(em.outputs[0],m2.inputs[1]); k(gl.outputs[0],m2.inputs[2]); k(m2.outputs[0],mx.inputs[2]); k(mx.outputs[0],o.inputs[0]); return m
ALU=mat('alu',(.80,.82,.85),1,.24); ACE=mat('acero',(.50,.53,.57),1,.20); OSC=mat('oscuro',(.075,.085,.10),1,.34); FOR=mat('forjado',(.27,.29,.32),1,.36); ANI=mat('aro',(.03,.03,.035),1,.3); COB=mat('cobre',(.62,.40,.24),1,.28); CER=mat('ceramica',(.86,.88,.90),0,.25,coat=.6); GOM=mat('goma',(.02,.022,.025),0,.5)
BLO=rayos('bloque',(.36,.58,.85),.55,.022,2.2,.85); BL2=rayos('bloque2',(.36,.58,.85),.62,.024,2.1,.9)
CE={0:(.02,.62,.30),1:(1,.36,.0),2:(1,.03,.02),3:(.30,.35,.40)}   # 0 bien, 1 atención, 2 problema, 3 sin dato
CIL={k:rayos('cil%d'%k,c,.62 if k in(0,3) else .8,.05 if k in(0,3) else .20,1.7,{0:1.15,3:.8}.get(k,2.6),.12) for k,c in CE.items()}
ARO={k:mat('aroc%d'%k,c,0,.3,c,{0:1.6,3:.35}.get(k,6)) for k,c in CE.items()}
PIS={0:ALU,3:ALU,1:mat('p1',(1,.50,.10),1,.25,(1,.30,.0),.38),2:mat('p2',(1,.25,.18),1,.25,(1,.03,.02),.45)}
# ---------- formas
def ob(bm,nom,m,mw=None,suave=True,bis=0,seg=2):
    me=bpy.data.meshes.new(nom); bmesh.ops.recalc_face_normals(bm,faces=bm.faces); bm.to_mesh(me); bm.free(); o=bpy.data.objects.new(nom,me); col.objects.link(o); o.data.materials.append(m)
    if mw: o.matrix_world=mw
    if suave:
        for p in me.polygons: p.use_smooth=True
        me.set_sharp_from_angle(angle=math.radians(35))
    if bis:
        b=o.modifiers.new('b','BEVEL'); b.width=bis; b.segments=seg; b.limit_method='ANGLE'; b.angle_limit=math.radians(35); b.harden_normals=True
    return o
def torno(per,nom,m,mw=None,seg=72,bis=0,cerrar=False):
    bm=bmesh.new(); an=[]
    for r,z in per: an.append([bm.verts.new((r*math.cos(2*math.pi*k/seg),r*math.sin(2*math.pi*k/seg),z)) for k in range(seg)] if r>1e-6 else [bm.verts.new((0,0,z))])
    ps=list(zip(an,an[1:]))+([(an[-1],an[0])] if cerrar else [])
    for a,b in ps:
        for k in range(seg):
            q=[a[k%len(a)],a[(k+1)%len(a)],b[(k+1)%len(b)],b[k%len(b)]]; q=list(dict.fromkeys(q))
            if len(q)>2: bm.faces.new(q)
    return ob(bm,nom,m,mw,True,bis)
def cilx(r,x0,x1,nom,m,y=0,z=0,mw=None,seg=64,ri=0,bis=.012):
    M=(mw or Matrix())@Matrix.Translation((x0,y,z))@Matrix.Rotation(math.pi/2,4,'Y'); h=x1-x0
    return torno([(ri,0),(r,0),(r,h),(ri,h)],nom,m,M,seg,bis,ri>0)
def prisma(pts,x0,x1,nom,m,mw=None,bis=.03,seg=3):
    """pts en (y,z), extruido en x"""
    bm=bmesh.new(); a=[bm.verts.new((x0,y,z)) for y,z in pts]; b=[bm.verts.new((x1,y,z)) for y,z in pts]; bm.faces.new(a); bm.faces.new(b[::-1])
    for i in range(len(pts)): j=(i+1)%len(pts); bm.faces.new((a[i],b[i],b[j],a[j]))
    return ob(bm,nom,m,mw,True,bis,seg)
def tubo(pts,r,nom,m,mw=None):
    c=bpy.data.curves.new(nom,'CURVE'); c.dimensions='3D'; c.bevel_depth=r; c.bevel_resolution=8; c.resolution_u=20; s=c.splines.new('BEZIER'); s.bezier_points.add(len(pts)-1)
    for p,q in zip(s.bezier_points,pts): p.co=q; p.handle_left_type=p.handle_right_type='AUTO'
    o=bpy.data.objects.new(nom,c); col.objects.link(o); c.materials.append(m)
    if mw: o.matrix_world=mw
    return o
def resorte(cx,cy,z0,z1,r,mw):
    c=bpy.data.curves.new('res','CURVE'); c.dimensions='3D'; c.bevel_depth=.013; c.bevel_resolution=3; s=c.splines.new('POLY'); K=110; s.points.add(K-1)
    for i,p in enumerate(s.points): t=i/(K-1); p.co=(cx+r*math.cos(t*2*math.pi*5),cy+r*math.sin(t*2*math.pi*5),z0+(z1-z0)*t,1)
    o=bpy.data.objects.new('res',c); col.objects.link(o); c.materials.append(ACE); o.matrix_world=mw
# ---------- cigüeñal
x0,x1=X(0)-PASO*.62,X(n-1)+PASO*.62
sep=.115 if ban==2 else 0; aj=.17 if ban==1 else .25   # medio ancho del muñón
for i in range(n+1):
    xc=X(0)-PASO/2+i*PASO; cilx(.235,xc-.15,xc+.15,'apoyo',ACE)
for i,a in enumerate(ang):
    A=math.radians(a)+math.radians(18); py,pz=T*math.sin(A),T*math.cos(A)
    cilx(.205,X(i)-aj,X(i)+aj,'munon',ACE,py,pz)
    for s in (-1,1):
        xa=X(i)+s*(aj+.065); M=Matrix.Translation((xa,0,0))@Matrix.Rotation(-A,4,'X'); P=[]
        for k in range(15): t=math.pi*(-.5+k/14); P.append((.27*math.sin(t),T+.27*math.cos(t)))
        P=[(p[0],p[1]) for p in P]; P+=[(.31,.02)]
        for k in range(21): t=math.radians(72-k*7.2); P.append((.70*math.sin(math.radians(90)-math.radians(k*9)+0),-.70*math.cos(math.radians(90)-math.radians(k*9)) if k not in(0,20) else -.06))
        P+=[(-.31,.02)]
        prisma(P,-.062,.062,'brazo',FOR,M,.022,3)
# ---------- cada cilindro
def biela(xc,py,pz,H,mw):
    # del muñón (0,py,pz) en ejes del banco al perno (0,0,H)
    d=Vector((0,0-py,H-pz)); an=math.atan2(-d.y,d.z); M=mw@Matrix.Translation((xc,py,pz))@Matrix.Rotation(an,4,'X'); g=.085
    cilx(.30,-g,g,'cabeza',ALU,mw=M,ri=.21,bis=.014); cilx(.155,-g,g,'pie',ALU,0,L,M,ri=.09,bis=.012)
    prisma([(-.17,.24),(.17,.24),(.095,L-.12),(-.095,L-.12)],-.03,.03,'alma',ALU,M,.01)
    for s in (-1,1): prisma([(s*.20,.22),(s*.135,.22),(s*.062,L-.12),(s*.112,L-.12)],-.072,.072,'ala',ALU,M,.014)
    for s in (-1,1): 
        prisma([(s*.225,-.13),(s*.345,-.13),(s*.345,.13),(s*.225,.13)],-.075,.075,'oreja',ALU,M,.02)
        torno([(0,-.21),(.042,-.21),(.042,.20),(0,.20)],'bulon',OSC,M@Matrix.Translation((0,s*.285,0)),20,.008)
def piston(xc,H,mw,k):
    M=mw@Matrix.Translation((xc,0,H)); r=R-.012; m=PIS[k]; p=[(0,.30),(r*.62,.30),(r*.70,.335),(r-.012,.335),(r,.322)]
    for z in (.285,.225,.165): p+=[(r,z),(r-.028,z),(r-.028,z-.030),(r,z-.030)]
    p+=[(r,.08),(r,-.27),(r-.05,-.27),(r-.05,.05),(0,.07)]
    torno(p,'piston',m,M,96)
    for z in (.285,.225,.165): torno([(r-.026,z-.003),(r+.004,z-.003),(r+.004,z-.027),(r-.026,z-.027)],'aro',ANI,M,96,0,True)
    cilx(.088,-r+.05,r-.05,'perno',ACE,0,0,M)
info=[]; MAL=[]
DECK=T+L+.36
for b,I in enumerate(inc):
    Mb=Matrix.Rotation(-I,4,'X'); dx=(sep if b==0 else -sep)
    for i,a in enumerate(ang):
        k=estado[(i*ban+b) if ban==2 else i]; A=math.radians(a)+math.radians(18)-I; py,pz=T*math.sin(A),T*math.cos(A); H=pz+math.sqrt(L*L-py*py); xc=X(i)+dx
        biela(xc,py,pz,H,Mb); ini=len(col.objects); piston(xc,H,Mb,k)
        z0=T+L-T*2-.32+.02
        torno([(R,z0),(R,DECK)],'camisa',CIL[k],Mb@Matrix.Translation((xc,0,0)),128)
        for z in (z0,DECK): torno([(R-.008,z-.008),(R+.010,z-.008),(R+.010,z+.008),(R-.008,z+.008)],'canto',ARO[k],Mb@Matrix.Translation((xc,0,0)),128,0,True)
        if k in(1,2): MAL.extend(list(col.objects)[ini:])
        info.append((b,i,k,Mb@Vector((xc,0,DECK+(1.52 if not(ban==2 and b==1) else .25)))))
        if ban==2 and b==1: continue   # fila de adelante sin tapa: se ven los cilindros
        # válvulas, resortes y levas
        for s in (-1,1):
            for q in (-.17,.17):
                Mv=Mb@Matrix.Translation((xc+q,s*.17,DECK+.03))@Matrix.Rotation(-s*math.radians(13),4,'X')
                torno([(0,0),(.135,0),(.135,.018),(.05,.075),(.026,.14),(.026,.70),(0,.70)],'valvula',ACE,Mv,40)
                resorte(0,0,.34,.62,.075,Mv); torno([(0,.62),(.10,.62),(.10,.70),(0,.70)],'plato',ALU,Mv,40,.01)
                M=Mb@Matrix.Translation((xc+q,s*.355,DECK+.86)); g=math.radians(a*.5+(90 if s>0 else 215)+40*i); P=[]
                for t in range(40):
                    th=2*math.pi*t/40; rr=.115+.075*max(0,math.cos(th))**3; P.append((rr*math.sin(th+g),rr*math.cos(th+g)))
                prisma(P,-.055,.055,'leva',ACE,M,.008)
        # bujía
        if os.environ.get('DIESEL'):   # sin bujía ni bobina: inyector y riel común
            Mj=Mb@Matrix.Translation((xc,0,DECK-.10)); torno([(0,0),(.022,.01),(.03,.05),(.03,.22),(.058,.25),(.058,.52),(.085,.56),(.085,1.02),(0,1.02)],'inyector',ACE,Mj,40,.006); torno([(.086,.70),(.10,.70),(.10,.80),(.086,.80)],'tuer',COB,Mj,6,.004,True)
            torno([(0,1.02),(.125,1.02),(.135,1.05),(.135,1.33),(.11,1.37),(0,1.37)],'solenoide',OSC,Mj,40,.012); torno([(.137,1.16),(.146,1.16),(.146,1.22),(.137,1.22)],'aviso',ARO[k],Mj,48,0,True)
            tubo([Mj@Vector(v) for v in ((0,.07,.90),(0,.22,1.02),(.0,.36,1.50),(.10,.52,1.62),(.10,.66,1.52))],.028,'canio',ACE); torno([(0,-.06),(.055,-.06),(.055,.05),(0,.05)],'tu',ALU,Mj@Matrix.Translation((.10,.66,1.50)),6,.006)
            if i==0: cilx(.085,X(0)+dx-.30,X(n-1)+dx+.42,'riel',ALU,.66,DECK+1.30,Mb,bis=.02); cilx(.06,X(n-1)+dx+.42,X(n-1)+dx+.58,'sensor riel',OSC,.66,DECK+1.30,Mb)
        else:
            Mj=Mb@Matrix.Translation((xc,0,DECK-.05)); torno([(0,0),(.045,0),(.045,.20),(.085,.20),(.085,.30),(.05,.32)],'bujia',ACE,Mj,32,.006); torno([(.05,.32),(.052,.34),(.042,.62),(.030,.64),(0,.64)],'cer',CER,Mj,32); torno([(0,.64),(.028,.64),(.028,.72),(0,.72)],'ter',COB,Mj,24)
            torno([(.075,.60),(.085,.62),(.085,1.12),(.14,1.14),(.14,1.30),(.12,1.33),(0,1.33)],'bobina',OSC,Mj,40,.012)
            torno([(.143,1.18),(.150,1.18),(.150,1.23),(.143,1.23)],'aviso',ARO[k],Mj,48,0,True)
    e0,e1=x0-.02,x1+.02
    if ban==2 and b==1:
        prisma([(-.60,1.02),(.60,1.02),(.60,DECK),(-.60,DECK)],e0,e1,'banco',BLO,Mb,.05,4)
        for i in range(n+1):
            for s in (-1,1): xc=X(0)-PASO/2+i*PASO; torno([(0,0),(.05,0),(.05,.05),(.036,.05),(.036,.26),(0,.26)],'esparrago',ACE,Mb@Matrix.Translation((min(max(xc,e0+.12),e1-.12),s*.47,DECK)),24,.006)
        continue
    for s in (-1,1):
        cilx(.062,e0-.20,e1-.06,'arbol',ACE,s*.355,DECK+.86,Mb)
        for i in range(n+1): xc=X(0)-PASO/2+i*PASO; cilx(.10,xc-.05,xc+.05,'cojinete',ALU,s*.355,DECK+.86,Mb)
        if ban==1: cilx(.30,e0-.24,e0-.16,'polea arbol',FOR,s*.355,DECK+.86,Mb,ri=.0); cilx(.225,e0-.255,e0-.24,'p2',FOR,s*.355,DECK+.86,Mb)
    # tapa de cilindros y tapa de válvulas (vidrio)
    prisma([(-.66,DECK+.01),(.66,DECK+.01),(.70,DECK+.60),(-.70,DECK+.60)],e0,e1,'culata',BL2,Mb,.05,4)
    prisma([(-.70,DECK+.62),(.70,DECK+.62),(.70,DECK+.92),(.52,DECK+1.12),(-.52,DECK+1.12),(-.70,DECK+.92)],e0,e1,'tapa',BLO,Mb,.09,5)
    if ban==2: prisma([(-.60,1.02),(.60,1.02),(.60,DECK),(-.60,DECK)],e0,e1,'banco',BLO,Mb,.05,4)
    # escape
    s=-1 if (ban==1 or b==1) else 1
    for i in range(n if ban==1 else 0):
        xc=X(i)+dx; tubo([(xc,s*.62,DECK+.30),(xc,s*.98,DECK+.24),(xc*.75+.12,s*1.22,DECK-.30),(xc*.35+.3,s*1.26,DECK-.95)],.125,'escape',BL2,Mb)
# ---------- bloque, cárter y distribución
if ban==1:
    prisma([(-.60,DECK),(.60,DECK),(.62,1.20),(.88,.72),(.90,-.42),(-.90,-.42),(-.88,.72),(-.62,1.20)],x0-.02,x1+.02,'bloque',rayos('blockk',CE[int(os.environ['BLOCK'])],.95,.10,1.6,2.2,.12) if os.environ.get('BLOCK') else BLO,None,.06,4)
else:
    prisma([(-.86,1.0),(-.35,1.30),(.35,1.30),(.86,1.0),(.98,.45),(.92,-.42),(-.92,-.42),(-.98,.45)],x0-.02,x1+.02,'bloque',BLO,None,.06,4)
prisma([(-.98,-.42),(.98,-.42),(.98,-.50),(-.98,-.50)],x0-.05,x1+.05,'brida',BL2,None,.02)
prisma([(-.84,-.50),(.84,-.50),(.72,-1.14),(-.72,-1.14)],x0+.04,x1-.04,'carter',BLO,None,.12,6)
for x in [x0+.08+j*(x1-x0-.16)/(n*2) for j in range(n*2+1)]:
    for s in (-1,1): torno([(0,0),(.045,0),(.045,.05),(0,.05)],'tornillo',ACE,Matrix.Translation((x,s*.93,-.42)),6,.006)
cilx(.16,x0-.34,x0,'punta',ACE); cilx(.50,x0-.36,x0-.20,'polea',OSC,bis=.03); cilx(.43,x0-.372,x0-.36,'pol2',ACE,ri=.30); cilx(.15,x0-.40,x0-.36,'pol3',ALU)
for r in (.465,.475): pass
cilx(.82,x1+.06,x1+.17,'volante',FOR,bis=.02); cilx(.62,x1+.17,x1+.19,'vol2',ACE,ri=.35)
for k in range(60): 
    t=2*math.pi*k/60; prisma([(-.022,.81),(.022,.81),(.014,.855),(-.014,.855)],x1+.07,x1+.16,'diente',FOR,Matrix.Rotation(t,4,'X'),0)
# cadena de distribución
for b,I in enumerate(inc if ban==1 else []):
    Mb=Matrix.Rotation(-I,4,'X'); rc=.30; r2=.20; yl,zl=.355,DECK+.86; P=[]
    def arco(cy,cz,r,a0,a1,k=14): return [(cy+r*math.sin(math.radians(a0+(a1-a0)*j/k)),cz+r*math.cos(math.radians(a0+(a1-a0)*j/k))) for j in range(k+1)]
    P=arco(-yl,zl,rc,-95,0)+arco(yl,zl,rc,0,95)+arco(0,0,r2,95,265); T_=[0]; Q=P+[P[0]]
    for u,v in zip(Q,Q[1:]): T_.append(T_[-1]+math.dist(u,v))
    m=int(T_[-1]/.085)
    for j in range(m):
        d=T_[-1]*j/m; h=max(i for i in range(len(P)) if T_[i]<=d); u,v=Q[h],Q[h+1]; f=(d-T_[h])/max(1e-6,T_[h+1]-T_[h]); y=u[0]+(v[0]-u[0])*f; z=u[1]+(v[1]-u[1])*f; an=math.atan2(v[0]-u[0],v[1]-u[1])
        M=Mb@Matrix.Translation((x0-.20-(.05*b),y,z))@Matrix.Rotation(-an,4,'X'); prisma([(-.024,-.040),(.024,-.040),(.024,.040),(-.024,.040)],-.03,.03,'eslabon',ACE if j%2 else FOR,M,0)
# ---------- luces, cámara
w=bpy.data.worlds.new('w'); S.world=w; w.use_nodes=True; w.node_tree.nodes['Background'].inputs[0].default_value=(.030,.036,.045,1); w.node_tree.nodes['Background'].inputs[1].default_value=1
cen=Vector((0,0,.95 if ban==1 else .75))
def luz(p,e,sx,sy,c):
    l=bpy.data.lights.new('l','AREA'); l.energy=e; l.shape='RECTANGLE'; l.size=sx; l.size_y=sy; l.color=c; o=bpy.data.objects.new('l',l); col.objects.link(o); o.location=p; o.rotation_euler=(cen-Vector(p)).to_track_quat('-Z','Y').to_euler(); o.visible_camera=False
luz((-4,-6,7),900,6,1.6,(1,.98,.95)); luz((6,-5,3),420,1.4,6,(.80,.90,1)); luz((-7,-1,1.5),420,1.2,6,(.85,.93,1)); luz((1,6,5),900,8,1.2,(.75,.87,1)); luz((0,-7,-2.5),110,8,1,(1,1,1))
cd=bpy.data.cameras.new('c'); cd.lens=85; c=bpy.data.objects.new('c',cd); col.objects.link(c); S.camera=c
az,el=(math.radians(-58),math.radians(17)) if ban==1 else (math.radians(float(os.environ.get('AZ',-36))),math.radians(float(os.environ.get('EL',25)))); dis=27; c.location=cen+Vector((math.cos(az)*math.cos(el)*-dis*-1*(-1),math.sin(az)*math.cos(el)*dis,math.sin(el)*dis)); c.rotation_euler=(cen-c.location).to_track_quat('-Z','Y').to_euler()
S.render.resolution_x=W; S.render.resolution_y=int(W*.78); S.render.film_transparent=True
bpy.context.view_layer.update()
# encuadre: todo entra, con margen
def caja():
    u=[];v=[]
    dg=bpy.context.evaluated_depsgraph_get()
    for o in col.objects:
        if o.type in('MESH','CURVE'):
            for q in o.bound_box: p=wcv(S,c,o.matrix_world@Vector(q)); u.append(p.x); v.append(p.y)
    return min(u),max(u),min(v),max(v)
for _ in range(3):
    a,b_,d,e=caja(); f=max((b_-a)/.94,(e-d)/.86); cd.lens/=f; bpy.context.view_layer.update(); a,b_,d,e=caja(); cd.shift_x+=((a+b_)/2-.5); cd.shift_y+=((d+e)/2-.47)*.78; bpy.context.view_layer.update()
S.render.engine='CYCLES'; S.cycles.samples=SP; S.cycles.use_denoising=True; S.cycles.max_bounces=8; S.cycles.transparent_max_bounces=40; S.cycles.device='CPU'; S.cycles.use_adaptive_sampling=True; S.cycles.adaptive_threshold=.03
S.view_settings.view_transform='AgX'; S.view_settings.look='AgX - Punchy'; S.render.image_settings.file_format='PNG'; S.render.image_settings.color_mode='RGBA'; S.render.filepath=sal
bpy.ops.render.render(write_still=True)
if MAL:
    for o in col.objects:
        if o.type in('MESH','CURVE') and o not in MAL: o.hide_render=True
    S.cycles.samples=max(12,SP//2); S.render.filepath=sal.replace('.png','-m.png'); bpy.ops.render.render(write_still=True)
json.dump([dict(b=b,i=i,k=k,x=wcv(S,c,p).x,y=1-wcv(S,c,p).y) for b,i,k,p in info],open(sal+'.json','w'))

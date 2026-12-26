# MCKAY CARSCAN - El garage de atrás de las pantallas (ver LEEME.md). Copyright (c) 2026 PDC. GPL-3.0
import bpy,sys,math,random,time
A=sys.argv; modo=A[1]; sal=A[2]; esc=float(A[3]); spp=int(A[4]); grupos=A[5].split(',') if len(A)>5 else ['todo']
bpy.ops.wm.read_factory_settings(use_empty=True); S=bpy.context.scene; R=random.Random(4)
def mat(n,c,r=.5,m=0,**k):
    M=bpy.data.materials.new(n); M.use_nodes=True; b=M.node_tree.nodes['Principled BSDF']; b.inputs['Base Color'].default_value=(*c,1); b.inputs['Roughness'].default_value=r; b.inputs['Metallic'].default_value=m
    for a,v in k.items(): b.inputs[a.replace('_',' ')].default_value=v
    return M
def emi(n,c,e):
    M=bpy.data.materials.new(n); M.use_nodes=True; t=M.node_tree; t.nodes.clear(); o=t.nodes.new('ShaderNodeOutputMaterial'); x=t.nodes.new('ShaderNodeEmission'); x.inputs[0].default_value=(*c,1); x.inputs[1].default_value=e; t.links.new(x.outputs[0],o.inputs[0]); return M
def caja(x,y,z,sx,sy,sz,M,bev=.0,rz=0):
    bpy.ops.mesh.primitive_cube_add(size=1,location=(x,y,z),rotation=(0,0,rz)); o=bpy.context.object; o.scale=(sx,sy,sz); bpy.ops.object.transform_apply(location=False,rotation=False,scale=True); o.data.materials.append(M)
    if bev: b=o.modifiers.new('b','BEVEL'); b.width=bev; b.segments=2
    return o
def cil(x,y,z,r,h,M,rot=(0,0,0),v=32):
    bpy.ops.mesh.primitive_cylinder_add(radius=r,depth=h,location=(x,y,z),rotation=rot,vertices=v); o=bpy.context.object; o.data.materials.append(M); bpy.ops.object.shade_smooth_by_angle(); return o
def tubo(a,b,r,M):
    import mathutils as mu; a,b=mu.Vector(a),mu.Vector(b); d=b-a; o=cil(*((a+b)/2),r,d.length,M,v=10); o.rotation_mode='QUATERNION'; o.rotation_quaternion=d.to_track_quat('Z','Y'); return o
def toro(x,y,z,R1,r,M,rot):
    bpy.ops.mesh.primitive_torus_add(major_radius=R1,minor_radius=r,location=(x,y,z),rotation=rot,major_segments=48,minor_segments=16); o=bpy.context.object; o.data.materials.append(M); bpy.ops.object.shade_smooth(); return o
pared=mat('pared',(.030,.034,.040),.42); marco=mat('marco',(.012,.014,.017),.35,.6); techo=mat('techo',(.0020,.0023,.0028),.8); metal=mat('metal',(.30,.32,.35),.28,1); oscuro=mat('oscuro',(.02,.022,.026),.32,.7)
rojo=mat('rojo',(.20,.008,.007),.25,.25,Coat_Weight=.6); goma=mat('goma',(.010,.010,.011),.75); porton=mat('porton',(.045,.050,.058),.38,.5); azul=mat('azul',(.012,.05,.085),.3,.4)
# piso: epoxi gris oscuro, con brillo que cambia un poco
piso=mat('piso',(.020,.023,.027),.14); t=piso.node_tree; b=t.nodes['Principled BSDF']; n=t.nodes.new('ShaderNodeTexNoise'); n.inputs['Scale'].default_value=.7; n.inputs['Detail'].default_value=3; mr=t.nodes.new('ShaderNodeMapRange'); mr.inputs['From Min'].default_value=.35; mr.inputs['From Max'].default_value=.7; mr.inputs['To Min'].default_value=.05; mr.inputs['To Max'].default_value=.15
n2=t.nodes.new('ShaderNodeTexNoise'); n2.inputs['Scale'].default_value=2.6; n2.inputs['Detail'].default_value=9; n2.inputs['Roughness'].default_value=.62; cr=t.nodes.new('ShaderNodeValToRGB'); cr.color_ramp.elements[0].position=.38; cr.color_ramp.elements[0].color=(.013,.015,.018,1); cr.color_ramp.elements[1].position=.68; cr.color_ramp.elements[1].color=(.034,.038,.044,1); t.links.new(n2.outputs[0],cr.inputs[0]); t.links.new(cr.outputs[0],b.inputs['Base Color'])
t.links.new(n.outputs[0],mr.inputs[0]); t.links.new(mr.outputs[0],b.inputs['Roughness'])
X0,X1,Y1,Z1=-9.5,7.5,15.5,4.0
caja((X0+X1)/2,Y1/2-4,-.05,X1-X0,Y1+10,.1,piso); caja((X0+X1)/2,Y1/2-4,Z1+.05,X1-X0,Y1+10,.1,techo)
caja((X0+X1)/2,Y1+.05,Z1/2,X1-X0,.1,Z1,marco); caja(X0-.05,Y1/2-4,Z1/2,.1,Y1+10,Z1,marco); caja(X1+.05,Y1/2-4,Z1/2,.1,Y1+10,Z1,marco)
# paneles de las paredes, con junta
for x in [X0+.75+i*1.5 for i in range(12)]:
    if x>X1: break
    if 1.3<x<7.5: continue
    for z,h in ((.85,1.5),(2.55,1.7)): caja(x,Y1-.02,z,1.46,.06,h-.04,pared,.012)
for y in [-8.5+i*1.5 for i in range(16)]:
    for z,h in ((.85,1.5),(2.55,1.7)): caja(X0+.02,y,z,.06,1.46,h-.04,pared,.012); caja(X1-.02,y,z,.06,1.46,h-.04,pared,.012)
DX=4.55; TX=2.75
# portón seccional, al fondo, con ventanitas
for i in range(6): 
    caja(DX,Y1-.10,.32+i*.6,5.4,.09,.575,porton,.02)
    for k in range(9): caja(DX-2.4+k*.6,Y1-.152,.32+i*.6,.50,.02,.40,porton,.02)
vid=emi('vid',(.30,.52,.80),.35)
for k in range(5): caja(DX-2.16+k*1.08,Y1-.165,.32+4*.6,.78,.02,.30,marco,.01); caja(DX-2.16+k*1.08,Y1-.18,.32+4*.6,.70,.01,.23,vid)
for x in (DX-2.82,DX+2.82): caja(x,Y1-.12,1.85,.16,.2,3.7,oscuro,.02)
caja(DX,Y1-.14,3.72,5.9,.24,.2,oscuro,.02)
# carros de herramientas y mesada, a la izquierda del portón
def carro(x,y,w,M,n=6,rz=0,alt=1.0):
    caja(x,y,.12+alt/2,w,.55,alt,M,.02,rz); caja(x,y,.14+alt+.02,w+.05,.6,.045,oscuro,.012,rz)
    for i in range(n):
        h=alt/n; z=.12+h*(i+.5); fx=x+math.sin(rz)*.283; fy=y-math.cos(rz)*.283
        caja(fx,fy,z,w-.07,.02,h-.025,M,.008,rz); caja(x+math.sin(rz)*.305,y-math.cos(rz)*.305,z+h*.28,w-.14,.022,.018,metal,.005,rz)
    for dx in (-w/2+.1,w/2-.1): cil(x+dx*math.cos(rz),y-.18+dx*math.sin(rz),.06,.06,.05,goma,(0,math.pi/2,0),16)
carro(-2.35+TX,Y1-.55,1.5,rojo,6); carro(-4.0+TX,Y1-.55,1.5,rojo,6); carro(-5.65+TX,Y1-.55,1.5,oscuro,5)
caja(-4.0+TX,Y1-.12,1.95,4.9,.05,1.05,oscuro,.01)      # tablero con llaves colgadas
for i in range(26):
    x=-6.25+TX+i*.18; h=.16+.38*(1-(i%9)/9.); tubo((x,Y1-.17,2.32),(x,Y1-.17,2.32-h),.011,metal); cil(x,Y1-.17,2.33,.030,.018,metal,(math.pi/2,0,0),14); cil(x,Y1-.17,2.32-h,.022,.018,metal,(math.pi/2,0,0),14)
for x in (-5.65+TX,-4.0+TX,-2.35+TX): caja(x,Y1-.24,2.92,1.55,.42,.62,oscuro,.015); caja(x,Y1-.46,2.92,.012,.02,.56,marco); caja(x+.1,Y1-.47,2.92,.02,.02,.2,metal)
# elevador de dos columnas a la derecha, y otro atrás a la izquierda
def elevador(x,y,sep):
    for s in (-1,1):
        X=x+s*sep/2; caja(X,y,1.85,.30,.34,3.7,azul,.03); caja(X-s*.155,y,1.85,.03,.16,3.6,metal,.004); caja(X,y,.04,.62,.75,.05,oscuro,.01); caja(X-s*.10,y,1.0,.26,.40,.55,oscuro,.02)
        for r in (-.55,.55): tubo((X-s*.2,y+(.15 if r>0 else -.15),.80),(X-s*.95,y+r*1.5,.80),.045,oscuro); cil(X-s*.95,y+r*1.5,.86,.075,.07,goma,v=20)
    caja(x,y,3.72,sep+.3,.22,.14,azul,.02)
elevador(-5.9,12.2,2.8)
# estante con cubiertas, pared derecha
for z in (.55,1.55,2.55):
    for dy in (0,2.6): pass
    tubo((X1-.75,8.2,z-.36),(X1-.75,13.4,z-.36),.022,metal); tubo((X1-.30,8.2,z-.36),(X1-.30,13.4,z-.36),.022,metal)
    for i in range(12): 
        y=8.5+i*.415; toro(X1-.52,y,z,.255,.105,goma,(math.pi/2,0,0)); cil(X1-.52,y,z,.20,.17,metal if (i*7+int(z*3))%3 else oscuro,(math.pi/2,0,0),28)
for y in (8.1,10.8,13.5):
    for x in (X1-.78,X1-.27): caja(x,y,1.5,.05,.05,3.0,metal)
# pila de cubiertas, compresor, matafuego, criquet
for i in range(4): toro(-3.75+(i%2)*.03,14.6,.13+i*.235,.27,.118,goma,(0,0,i))
cil(-4.7,14.7,.62,.30,1.0,rojo,(0,math.pi/2,0)); caja(-4.7,14.7,1.05,.5,.36,.26,oscuro,.03); cil(-5.05,14.7,1.12,.17,.10,oscuro,(math.pi/2,0,0)); [cil(-4.7+d,14.7,.16,.14,.06,goma,(math.pi/2,0,0)) for d in (-.35,.35)]
cil(1.35,Y1-.2,.95,.075,.46,rojo); cil(1.35,Y1-.2,1.22,.03,.09,oscuro)
CX,CY=2.0,9.6
# carrito con la notebook de diagnóstico
caja(CX,CY,.52,.62,.46,.03,oscuro,.01,.5); caja(CX,CY,.93,.62,.46,.03,oscuro,.01,.5); [tubo((CX+a*math.cos(.5)-c*math.sin(.5),CY+a*math.sin(.5)+c*math.cos(.5),.06),(CX+a*math.cos(.5)-c*math.sin(.5),CY+a*math.sin(.5)+c*math.cos(.5),.93),.014,metal) for a in (-.29,.29) for c in (-.2,.2)]
caja(CX,CY-.04,.955,.38,.26,.018,metal,.004,.5); pan=caja(CX-.05,CY+.10,1.09,.38,.012,.25,oscuro,.004,.5); caja(CX-.046,CY+.092,1.09,.35,.006,.22,emi('pant',(.10,.42,.62),1.3),0,.5)
# rayas del piso
raya=mat('raya',(.16,.18,.20),.3)
for x in (-3.0,3.9): caja(x,7.2,.0015,.07,9.5,.003,raya)
caja(.45,11.95,.0015,6.97,.07,.003,raya)
junta=mat('junta',(.004,.004,.005),.9)
for x in (-6.4,-1.2,2.4): caja(x,3,.0008,.012,24,.0012,junta)
for y in (-2,3.2,8.4,13.6): caja(-1,y,.0008,17,.012,.0012,junta)
# cosas de taller: criquet, caballetes, balde, bidones, reloj, manguera
caja(-2.0,12.6,.13,.30,.95,.10,rojo,.02,.35); [cil(-2.0+dx,12.6+dy,.07,.07,.06,goma,(0,math.pi/2,.35)) for dx,dy in ((-.05,-.42),(.28,-.30),(-.27,.38))]; tubo((-2.15,13.0,.18),(-2.45,13.75,1.05),.018,metal)
for x,y in ((-1.1,13.4),(-.75,13.5)): tubo((x-.12,y-.12,0),(x,y,.40),.016,rojo); tubo((x+.12,y-.12,0),(x,y,.40),.016,rojo); tubo((x,y+.14,0),(x,y,.40),.016,rojo); cil(x,y,.44,.022,.14,metal)
cil(-3.05,14.3,.16,.15,.32,azul); [caja(TX-4.3+i*.16,Y1-.5,1.33,.11,.20,.26,(oscuro,rojo,azul,metal)[i%4],.015) for i in range(5)]; [cil(TX-2.75+i*.13,Y1-.45,1.29,.045,.20,(metal,oscuro,rojo)[i%3]) for i in range(5)]
cil(-4.35,Y1-.08,2.9,.21,.04,mat('reloj',(.55,.57,.6),.5),(math.pi/2,0,0)); caja(-4.35,Y1-.105,2.95,.012,.008,.12,marco); caja(-4.30,Y1-.105,2.9,.09,.008,.012,marco)
toro(-4.35,Y1-.16,1.7,.20,.05,goma,(math.pi/2,0,0)); toro(-4.35,Y1-.22,1.7,.19,.045,goma,(math.pi/2,0,0)); cil(-4.35,Y1-.15,1.7,.10,.24,rojo,(math.pi/2,0,0))
# vigas y caños del techo
for y in (3,7,11): caja((X0+X1)/2,y,Z1-.10,X1-X0,.16,.2,techo)
for x in (-7.4,6.3): tubo((x,-2,Z1-.28),(x,Y1,Z1-.28),.05,oscuro)
# LUCES por grupo. Techo: panal de tubos; g0 es la fila del fondo y g4 la de adelante. w: tiras de las paredes. h: faros
def usa(g): return 'todo' in grupos or g in grupos
RH=1.05; zt=Z1-.26; vistos={}
for i in range(-4,6):
    for j in range(-3,8):
        cx=.35+i*1.5*RH; cy=1.4+j*math.sqrt(3)*RH+(i%2)*math.sqrt(3)/2*RH
        if not(-6.2<cx<6.4 and cy<14.4): continue
        v=[(cx+RH*math.cos(k*math.pi/3),cy+RH*math.sin(k*math.pi/3)) for k in range(6)]
        for k in range(6):
            a,b=v[k],v[(k+1)%6]; key=tuple(sorted([(round(a[0],2),round(a[1],2)),(round(b[0],2),round(b[1],2))]))
            if key in vistos: continue
            vistos[key]=1; ym=(a[1]+b[1])/2; g=max(0,min(4,int((14.6-ym)/2.75)))
            f=.045/RH; p=lambda s:(a[0]+(b[0]-a[0])*s,a[1]+(b[1]-a[1])*s)
            q0,q1=p(f),p(1-f); caja((a[0]+b[0])/2,(a[1]+b[1])/2,zt+.035,RH*.97,.045,.035,oscuro,0,math.atan2(b[1]-a[1],b[0]-a[0]))
            if usa(f'g{g}'): tubo((*q0,zt),(*q1,zt),.0145,LUZ if 'LUZ' in globals() else globals().setdefault('LUZ',emi('luz',(.86,.94,1),24)))
if usa('w'):
    L=emi('tira',(.70,.86,1),5.5)
    caja((X0+X1)/2,Y1-.09,3.93,X1-X0-.3,.025,.025,L); caja(X0+.09,7,3.93,.025,17,.025,L); caja(X1-.09,7,3.93,.025,17,.025,L)
    for x in (-5.65+TX,-4.0+TX,-2.35+TX): caja(x,Y1-.24,2.59,1.4,.05,.012,emi('bajo',(1,.86,.70),9))
if usa('h'):
    for (u,v) in ((213,300),(568,300)):
        l=bpy.data.lights.new('faro','SPOT'); l.energy=1300; l.spot_size=1.15; l.spot_blend=.8; l.shadow_soft_size=.07; l.color=(.90,.96,1); o=bpy.data.objects.new('faro',l); S.collection.objects.link(o); import mathutils as mu; X=424+u*700/1280; dd=11.2 if u<400 else 9.6; o.location=((X-774)*dd/1300,-4.3+dd-.25,1.12); o.rotation_mode='QUATERNION'; o.rotation_quaternion=mu.Vector((-.62,-.78,-.115)).to_track_quat('-Z','Y')
import mathutils as mu
Wv=lambda u,v:(424+u*700/1280,241+v*437.5/800)
def suelo(u,v): X,Y=Wv(u,v); d=1300*1.455/(Y-363.5); return mu.Vector(((X-774)*d/1300,-4.3+d,0))
p0=suelo(690,590); p1=suelo(1042,537); Fv=(p0-p1)/3.71; far=suelo(255,567); Lv=(p0-far)/2.05       # apoyo de adelante, de atrás y del otro lado
esF=Fv.length; ori=p0-Lv*1.09; print('apoyos',p0[:],p1[:],far[:],'largo',(p0-p1).length,'ancho',(p0-far).length)
def bulto(vs,fs,M,bev=.05):
    me=bpy.data.meshes.new('b'); me.from_pydata([tuple(ori+Fv*x+Lv*y+mu.Vector((0,0,z))) for x,y,z in vs],[],fs); o=bpy.data.objects.new('b',me); S.collection.objects.link(o); me.materials.append(M); bpy.context.view_layer.objects.active=o; o.select_set(True); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.normals_make_consistent(inside=False); bpy.ops.object.mode_set(mode='OBJECT'); o.select_set(False)
    if bev: b=o.modifiers.new('b','BEVEL'); b.width=bev; b.segments=4
    if modo!='coat': o.visible_camera=False
    return o
Cf=[(0,1,3,2),(4,6,7,5),(0,4,5,1),(2,3,7,6),(0,2,6,4),(1,5,7,3)]
def prisma(xa,xb,y,za,zb,M,ya=None,xa2=None,xb2=None,bev=.05):      # abajo xa-xb y ancho y; arriba xa2-xb2 y ancho ya
    ya=ya or y; xa2=xa if xa2 is None else xa2; xb2=xb if xb2 is None else xb2
    return bulto([(xa,-y,za),(xa2,-ya,zb),(xa,y,za),(xa2,ya,zb),(xb,-y,za),(xb2,-ya,zb),(xb,y,za),(xb2,ya,zb)],Cf,M,bev)
if 'cam' in grupos:
    if modo=='coat': MT=mat('coat',(0,0,0),.06,0,Coat_Weight=1.0,Coat_Roughness=.03); MT.node_tree.nodes['Principled BSDF'].inputs['Specular IOR Level'].default_value=1.0
    else:
        MT=bpy.data.materials.new('foto'); MT.use_nodes=True; t=MT.node_tree; t.nodes.clear(); o=t.nodes.new('ShaderNodeOutputMaterial'); e=t.nodes.new('ShaderNodeEmission'); im=t.nodes.new('ShaderNodeTexImage'); im.image=bpy.data.images.load('/tmp/d/w3/foto.png'); im.extension='CLIP'; tr=t.nodes.new('ShaderNodeBsdfTransparent'); mx=t.nodes.new('ShaderNodeMixShader')
        geo=t.nodes.new('ShaderNodeNewGeometry'); sx=t.nodes.new('ShaderNodeSeparateXYZ'); t.links.new(geo.outputs['Position'],sx.inputs[0])
        def M_(op,a,b):
            q=t.nodes.new('ShaderNodeMath'); q.operation=op
            for i,v in enumerate((a,b)):
                if isinstance(v,(int,float)): q.inputs[i].default_value=v
                else: t.links.new(v,q.inputs[i])
            return q.outputs[0]
        dd=M_('ADD',sx.outputs[1],4.3); uu=M_('DIVIDE',M_('ADD',774.,M_('DIVIDE',M_('MULTIPLY',sx.outputs[0],1300.),dd)),1044.); vv=M_('SUBTRACT',1.,M_('DIVIDE',M_('SUBTRACT',363.5,M_('DIVIDE',M_('MULTIPLY',M_('SUBTRACT',sx.outputs[2],1.455),1300.),dd)),760.)); cb=t.nodes.new('ShaderNodeCombineXYZ'); t.links.new(uu,cb.inputs[0]); t.links.new(vv,cb.inputs[1]); t.links.new(cb.outputs[0],im.inputs[0])
        t.links.new(im.outputs[0],e.inputs[0]); e.inputs[1].default_value=.8; t.links.new(im.outputs[1],mx.inputs[0]); t.links.new(tr.outputs[0],mx.inputs[1]); t.links.new(e.outputs[0],mx.inputs[2]); t.links.new(mx.outputs[0],o.inputs[0])
    MB=mat('bajo',(.004,.004,.005),.8)
    prisma(-4.85,.88,1.0,.62,1.08,MT); prisma(-.75,.84,.98,1.08,1.40,MT,.86,-.78,.70,.08); prisma(-3.05,-.70,.99,1.08,1.46,MT); prisma(-3.02,-.62,.93,1.45,1.99,MT,.68,-2.72,-1.42,.09); prisma(-4.88,-3.02,.99,1.08,1.44,MT)
    prisma(.55,.98,.95,.42,.80,MT); prisma(-4.7,.5,.62,.36,.66,MB,bev=.02)
    for X in (0,-3.71):
        for s in (-1,1):
            n=28; vs=[(X+.445*math.cos(k*2*math.pi/n),s*yy,.445+.445*math.sin(k*2*math.pi/n)) for yy in (.775,1.09) for k in range(n)]; bulto(vs,[tuple(range(n)),tuple(range(n,2*n))]+[(k,(k+1)%n,n+(k+1)%n,n+k) for k in range(n)],MT if s>0 else MB,.03)
    if 'h' in grupos:
        for (u,v),rr,ee in (((567,280),.07,70),((570,332),.055,60),((213,281),.06,60),((211,330),.05,50),((298,263),.018,0),):
            X,Y=Wv(u,v); y_=.80 if u>400 else -.80; base=ori+Fv*.93+Lv*y_; d=base[1]+4.3; pz=1.455-(Y-363.5)*d/1300
            if ee: 
                bpy.ops.mesh.primitive_uv_sphere_add(radius=rr,location=((X-774)*d/1300,base[1]-.02,pz)); q=bpy.context.object; q.data.materials.append(emi('f%d'%u,(.88,.95,1),ee)); q.visible_camera=False
if 'dof' in grupos: c_dof=True
w=bpy.data.worlds.new('w'); S.world=w; w.use_nodes=True; w.node_tree.nodes['Background'].inputs[0].default_value=(.02,.03,.04,1); w.node_tree.nodes['Background'].inputs[1].default_value=.05
# cámara: la ventana entera de la app (1044 x 760); el horizonte, a 372 px de arriba
W,H=1044,760; f=1300.; cx,hy=774,363.5
c=bpy.data.cameras.new('c'); o=bpy.data.objects.new('c',c); S.collection.objects.link(o); S.camera=o; o.location=(0,-4.3,1.455); o.rotation_euler=(math.pi/2,0,0); c.sensor_width=36; c.lens=36*f/W; c.shift_x=(W/2-cx)/W; c.shift_y=(hy-H/2)/W; c.clip_end=80
if 'dof' in grupos: c.dof.use_dof=True; c.dof.focus_distance=10.6; c.dof.aperture_fstop=.62
S.render.engine='CYCLES'; cy=S.cycles; cy.device='CPU'; cy.samples=spp; cy.use_adaptive_sampling=True; cy.adaptive_threshold=.03; cy.use_denoising=True; cy.denoiser='OPENIMAGEDENOISE'; cy.max_bounces=6; cy.diffuse_bounces=3; cy.glossy_bounces=4; cy.sample_clamp_indirect=4; cy.caustics_reflective=False
S.render.resolution_x=int(W*esc); S.render.resolution_y=int(H*esc); S.render.resolution_percentage=100; S.render.threads_mode='AUTO'
S.view_settings.view_transform='Raw' if 'Raw' in [i.name for i in S.view_settings.bl_rna.properties['view_transform'].enum_items] else 'Standard'
S.render.image_settings.file_format='OPEN_EXR'; S.render.image_settings.color_depth='16'; S.render.filepath=sal
t=time.time(); bpy.ops.render.render(write_still=True); print('LISTO',sal,round(time.time()-t,1))

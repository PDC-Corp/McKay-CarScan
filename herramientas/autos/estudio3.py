# Estudio para autos 3D adjuntados (.blend/.fbx/.glb). No ejecuta codigo de los archivos.
import bpy,sys,math,json,os
from mathutils import Vector,Matrix
src,out,W,N=sys.argv[1],sys.argv[2],int(sys.argv[3]),int(sys.argv[4]); OP=json.loads(sys.argv[5]) if len(sys.argv)>5 else {}
bpy.context.preferences.filepaths.use_scripts_auto_execute=False
if src.endswith('.blend'): bpy.ops.wm.open_mainfile(filepath=src,use_scripts=False,load_ui=False)
else:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    if src.endswith('.fbx'): bpy.ops.wm.fbx_import(filepath=src)
    elif src.endswith('.obj'): bpy.ops.wm.obj_import(filepath=src,forward_axis=OP.get('fo','NEGATIVE_Z'),up_axis=OP.get('up','Y'))
    else: bpy.ops.import_scene.gltf(filepath=src)
sc=bpy.context.scene
bpy.context.view_layer.update(); MW={o.name:o.matrix_world.copy() for o in sc.objects if o.type=='MESH'}
for o in list(sc.objects):
    if o.type in('LIGHT','CAMERA') or (o.type=='MESH' and (o.hide_render or any(k in o.name for k in OP.get('sacar',[])))): bpy.data.objects.remove(o)
ms=[o for o in sc.objects if o.type=='MESH' and len(o.data.polygons)]; bpy.context.view_layer.update()
import numpy as np
if 1:
    for o in ms:
        if o.data.users>1: o.data=o.data.copy()
    for o in ms:
        w_=MW[o.name]; o.modifiers.clear() if OP.get('sinmod') else None
        o.data.transform(w_)
        if w_.determinant()<0: o.data.flip_normals()
        o.animation_data_clear(); o.parent=None; o.matrix_world=Matrix.Identity(4)
    for o in list(sc.objects):
        if o not in ms: bpy.data.objects.remove(o)
    bpy.context.view_layer.update()
def mundo(o):
    n=len(o.data.vertices); v=np.empty(n*3,np.float32); o.data.vertices.foreach_get('co',v); v=v.reshape(-1,3); M=np.array(o.matrix_world); return v@M[:3,:3].T+M[:3,3]
# recortes: 'quedar' [x0,x1,y0,y1,z0,z1]; 'cortar' lista de zonas, cada zona es lista de planos [nx,ny,nz,d] (borra la cara si cumple todos)
if OP.get('quedar') or OP.get('cortar'):
    for o in list(ms):
        k_=len(o.data.polygons); c_=np.empty(k_*3,np.float32); o.data.polygons.foreach_get('center',c_); c_=c_.reshape(-1,3); fu=np.zeros(k_,bool)
        if OP.get('quedar'):
            q=OP['quedar']; fu|=(c_[:,0]<q[0])|(c_[:,0]>q[1])|(c_[:,1]<q[2])|(c_[:,1]>q[3])|(c_[:,2]<q[4])|(c_[:,2]>q[5])
        for zona in OP.get('cortar',[]):
            t_=np.ones(k_,bool)
            for n_ in zona: t_&=(c_@np.array(n_[:3]))>n_[3]
            fu|=t_
        if not fu.any(): continue
        if fu.all(): ms.remove(o); bpy.data.objects.remove(o); continue
        import bmesh
        b_=bmesh.new(); b_.from_mesh(o.data); b_.faces.ensure_lookup_table(); bmesh.ops.delete(b_,geom=[b_.faces[i] for i in np.nonzero(fu)[0]],context='FACES'); b_.to_mesh(o.data); b_.free()
# piezas sueltas (islas): 'islas' cajas -> borra la pieza si su centro cae adentro; 'islamat' [[caja, acabado]] -> le cambia el acabado
if OP.get('islas') or OP.get('islamat') or OP.get('suave'):
    import bmesh
    for o in list(ms):
        if OP.get('suave') and any(m and m.name in OP['suave'] for m in o.data.materials):
            b_=bmesh.new(); b_.from_mesh(o.data); bmesh.ops.remove_doubles(b_,verts=b_.verts,dist=OP.get('suave_d',1e-4)); vis_={}; [vis_.setdefault(frozenset(v_.index for v_ in f_.verts),f_) for f_ in b_.faces]; dob_=[f_ for f_ in b_.faces if vis_[frozenset(v_.index for v_ in f_.verts)] is not f_]; bmesh.ops.delete(b_,geom=dob_,context='FACES') if dob_ else None; print('dobles',o.name,len(dob_)); b_.to_mesh(o.data); b_.free()
            a_=o.data.attributes.get('custom_normal')
            if a_: o.data.attributes.remove(a_)
            o.data.polygons.foreach_set('use_smooth',[True]*len(o.data.polygons)); o.data.set_sharp_from_angle(angle=math.radians(OP.get('suave_a',38))); o.data.update()
        if not(OP.get('islas') or OP.get('islamat')): continue
        me=o.data; n_=len(me.vertices); v=np.empty(n_*3,np.float32); me.vertices.foreach_get('co',v); v=v.reshape(-1,3); _,inv=np.unique(v.round(4),axis=0,return_inverse=True); inv=inv.ravel(); par=list(range(int(inv.max())+1))
        def raiz(a):
            while par[a]!=a: par[a]=par[par[a]]; a=par[a]
            return a
        for e in me.edges:
            a_,b2=raiz(int(inv[e.vertices[0]])),raiz(int(inv[e.vertices[1]])); par[a_]=b2
        rr=np.array([raiz(int(i)) for i in inv]); fv=np.array([p_.vertices[0] for p_ in me.polygons]); fr_=rr[fv]; bor=np.zeros(len(fv),bool)
        for q in np.unique(rr):
            w_=v[rr==q]; c_=(w_.min(0)+w_.max(0))/2; den=lambda z:z[0]<c_[0]<z[1] and z[2]<c_[1]<z[3] and z[4]<c_[2]<z[5]
            if any(den(z) for z in OP.get('islas',[])): bor|=fr_==q
            else:
                for z,ac,*solo in OP.get('islamat',[]):
                    if den(z) and (not solo or o.name in solo[0]):
                        nm_='isla_'+ac; mm_=bpy.data.materials.get(nm_)
                        if not mm_: mm_=bpy.data.materials.new(nm_); mm_.use_nodes=True; OP.setdefault('mats',{})[nm_]=ac
                        if nm_ not in [m.name for m in me.materials if m]: me.materials.append(mm_)
                        ix_=[m.name if m else '' for m in me.materials].index(nm_)
                        for i_ in np.nonzero(fr_==q)[0]: me.polygons[int(i_)].material_index=ix_
        if bor.all(): ms.remove(o); bpy.data.objects.remove(o); continue
        if bor.any():
            b_=bmesh.new(); b_.from_mesh(me); b_.faces.ensure_lookup_table(); bmesh.ops.delete(b_,geom=[b_.faces[int(i)] for i in np.nonzero(bor)[0]],context='FACES'); b_.to_mesh(me); b_.free()
if OP.get('sacarmat'):
    import bmesh
    for o in list(ms):
        ix=[i for i,m in enumerate(o.data.materials) if m and any(q.lower()==m.name.lower() for q in OP['sacarmat'])]
        if not ix: continue
        b_=bmesh.new(); b_.from_mesh(o.data); bmesh.ops.delete(b_,geom=[f for f in b_.faces if f.material_index in ix],context='FACES'); b_.to_mesh(o.data); b_.free()
        if not len(o.data.polygons): ms.remove(o); bpy.data.objects.remove(o)
if OP.get('rot'):
    R=Matrix.Rotation(math.radians(OP['rot'][2]),4,'Z')@Matrix.Rotation(math.radians(OP['rot'][1]),4,'Y')@Matrix.Rotation(math.radians(OP['rot'][0]),4,'X')
    for o in sc.objects:
        if o.parent is None: o.matrix_world=R@o.matrix_world
    bpy.context.view_layer.update()
if OP.get('eje')=='x':
    R=Matrix.Rotation(math.radians(90),4,'Z')
    for o in sc.objects:
        if o.parent is None: o.matrix_world=R@o.matrix_world
    bpy.context.view_layer.update()
def cen(claves):
    v=[(o.matrix_world@(sum((Vector(c) for c in o.bound_box),Vector())/8)).y for o in ms if any(m and any(k in m.name.lower() for k in claves) for m in o.data.materials)]; return sum(v)/len(v) if v else None
fd,td=cen(('headlight','drl')),cen(('taillight','tail ','rear glass')); print('frente',fd,'cola',td)
def box():
    P=[mundo(o) for o in ms]; return Vector([float(min(p[:,i].min() for p in P)) for i in range(3)]),Vector([float(max(p[:,i].max() for p in P)) for i in range(3)])
a,b=box(); s=b-a; print('caja',s)
fr=OP.get('frente') or (1 if (fd if fd is not None else -1)>(td if td is not None else 0) else -1)
L=OP['largo']; k=L/s.y; T=Matrix.Rotation(math.radians(-90 if fr>0 else 90),4,'Z')@Matrix.Scale(k,4)@Matrix.Translation((-(a.x+b.x)/2,-(a.y+b.y)/2,-a.z))
for o in sc.objects:
    if o.parent is None: o.matrix_world=T@o.matrix_world
if OP.get('sube'):
    for o in sc.objects: o.matrix_world=Matrix.Translation((0,0,OP['sube']))@o.matrix_world
bpy.context.view_layer.update(); H=s.z*k+OP.get('sube',0)
if OP.get('medir'):
    for o in ms:
        if OP['medir'] in o.name.lower() or any(m and OP['medir'] in m.name.lower() for m in o.data.materials): v=mundo(o); print('SONDA',o.name,v.min(0).round(3),v.max(0).round(3))
# imagenes que faltan
ANTES=1
mal={i.name for i in bpy.data.images if i.source=='FILE' and not i.packed_file and not os.path.exists(bpy.path.abspath(i.filepath))}; print('faltan',len(mal))
def pr(m): return next((n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED'),None) if m.node_tree else None
PIN={'amarillo':(.72,.36,.008),'marino':(.012,.03,.10),'grafito':(.16,.18,.20),'rojo':(.42,.012,.012),'azul':(.012,.075,.30),'plata':(.52,.54,.56),'blanco':(.72,.73,.74),'verde':(.03,.10,.065),'bordo':(.20,.008,.02),'negro':(.012,.013,.016),'bronce':(.30,.17,.08),'naranja':(.62,.14,.015),'celeste':(.16,.30,.42),'arena':(.42,.37,.29),'petroleo':(.015,.13,.17),'champan':(.46,.42,.36)}
def pre(v):
    if not isinstance(v,str): return v
    if v.startswith('P:'):
        q=v[2:]; return {'c':PIN[q],'m':.25 if q=='blanco' else .85,'r':.3,'k':1}
    return {'V':{'vidrio':[.30,.33,.35]},'VO':{'vidrio':[.06,.065,.07]},'VC':{'vidrio':[.93,.95,.96]},'VR':{'vidrio':[.75,.03,.02]},'VN':{'c':[.004,.004,.005],'r':.04,'k':1},'N':{'c':[.016,.016,.017],'r':.5},'NM':{'c':[.022,.022,.023],'r':.75},'NB':{'c':[.006,.006,.007],'r':.08,'k':1},'B':{'c':[.014,.014,.015],'r':.72},'A':{'c':[.55,.56,.58],'m':1,'r':.25},'AO':{'c':[.12,.125,.13],'m':1,'r':.3},'C':{'c':[.8,.81,.83],'m':1,'r':.07},'R':{'c':[.45,.008,.008],'r':.12,'k':1},'RF':{'c':[.85,.86,.88],'m':1,'r':.18},'I':{'c':[.035,.035,.037],'r':.75},'L':{'c':[1,1,1],'r':.3,'e':2.5},'OR':{'c':[.7,.2,.01],'r':.12,'k':1}}[v]
REG={a:pre(b) for a,b in OP.get('mats',{}).items()}
if OP.get('ver'): print('MATS',[m.name for m in bpy.data.materials])
for m in bpy.data.materials:
    if not m.node_tree: continue
    nt=m.node_tree
    for n in list(nt.nodes):
        if n.type=='TEX_IMAGE' and (n.image is None or n.image.name in mal): nt.nodes.remove(n)
    for n in list(nt.nodes):
        if n.type in('NORMAL_MAP','BUMP') and not n.inputs['Color' if n.type=='NORMAL_MAP' else 'Height'].is_linked: nt.nodes.remove(n)
    r=next((v for q,v in REG.items() if q.lower()==m.name.lower()),None) or next((v for q,v in REG.items() if q.endswith('*') and q[:-1].lower() in m.name.lower()),None)
    if not r: continue
    if r.get('vidrio'):
        nt.nodes.clear(); N_=nt.nodes; o_=N_.new('ShaderNodeOutputMaterial'); t=N_.new('ShaderNodeBsdfTransparent'); t.inputs[0].default_value=(*r['vidrio'],1); g=N_.new('ShaderNodeBsdfGlossy'); g.inputs['Roughness'].default_value=0; f=N_.new('ShaderNodeFresnel'); f.inputs[0].default_value=1.5; x=N_.new('ShaderNodeMixShader')
        for p,q in((f.outputs[0],x.inputs[0]),(t.outputs[0],x.inputs[1]),(g.outputs[0],x.inputs[2]),(x.outputs[0],o_.inputs[0])): nt.links.new(p,q)
        continue
    if r.get('tex'):
        n=pr(m); I=n.inputs; lk=I['Base Color'].links[0]; o_=lk.from_socket; mx=nt.nodes.new('ShaderNodeMix'); mx.data_type='RGBA'; mx.blend_type='MULTIPLY'; mx.inputs[0].default_value=1
        ga=nt.nodes.new('ShaderNodeGamma'); ga.inputs[1].default_value=r.get('g',.6); nt.links.new(o_,ga.inputs[0]); nt.links.new(ga.outputs[0],mx.inputs[6]); mx.inputs[7].default_value=(*r['tex'],1); nt.links.new(mx.outputs[2],I['Base Color'])
        for l in list(I['Alpha'].links): nt.links.remove(l)
        I['Alpha'].default_value=1; I['Metallic'].default_value=r.get('m',.85); I['Roughness'].default_value=r.get('r',.3); I['Coat Weight'].default_value=1; I['Coat Roughness'].default_value=.02; continue
    n=pr(m)
    if n is None:
        nt.nodes.clear(); n=nt.nodes.new('ShaderNodeBsdfPrincipled'); o_=nt.nodes.new('ShaderNodeOutputMaterial'); nt.links.new(n.outputs[0],o_.inputs[0])
    I=n.inputs
    def pon(k_,v):
        for l in list(I[k_].links): nt.links.remove(l)
        I[k_].default_value=v
    (pon('Base Color',(*r['c'],1)) if r.get('c') is not None else None); pon('Metallic',r.get('m',0)); pon('Roughness',r.get('r',.5)); pon('Coat Weight',r.get('k',0)); pon('Coat Roughness',.02); pon('Alpha',1); pon('Transmission Weight',0)
    pon('Emission Strength',r.get('e',0)); pon('Emission Color',(*r.get('ec',(1,1,1)),1))
def nuevo(nom,r):
    m=bpy.data.materials.new(nom); m.use_nodes=True; r=pre(r); nt=m.node_tree
    if r.get('vidrio'):
        nt.nodes.clear(); N_=nt.nodes; o_=N_.new('ShaderNodeOutputMaterial'); t=N_.new('ShaderNodeBsdfTransparent'); t.inputs[0].default_value=(*r['vidrio'],1); g=N_.new('ShaderNodeBsdfGlossy'); g.inputs['Roughness'].default_value=0; f=N_.new('ShaderNodeFresnel'); f.inputs[0].default_value=1.5; x=N_.new('ShaderNodeMixShader')
        for p_,q_ in((f.outputs[0],x.inputs[0]),(t.outputs[0],x.inputs[1]),(g.outputs[0],x.inputs[2]),(x.outputs[0],o_.inputs[0])): nt.links.new(p_,q_)
        return m
    I=pr(m).inputs; I['Base Color'].default_value=(*r['c'],1); I['Metallic'].default_value=r.get('m',0); I['Roughness'].default_value=r.get('r',.5); I['Coat Weight'].default_value=r.get('k',0); I['Coat Roughness'].default_value=.02; I['Emission Strength'].default_value=r.get('e',0); I['Emission Color'].default_value=(*(r.get('ec') or r['c']),1); I['Specular IOR Level'].default_value=r.get('s',.5); return m
# {"parte del nombre": acabado} o {"parte|material": acabado}
for pat,r in OP.get('objs',{}).items():
    m=nuevo('ob_'+pat,r); hay=0; pn_,_,mt_=pat.partition('|')
    for o in ms:
        if (o.name==pn_[1:] if pn_[:1]=='=' else pn_.lower() in o.name.lower()):
            if mt_:
                for i_,mm_ in enumerate(o.data.materials):
                    if mm_ and mm_.name==mt_: o.data.materials[i_]=m; hay+=1
            else:
                hay+=1; o.data.materials.clear(); o.data.materials.append(m); o.data.polygons.foreach_set('material_index',[0]*len(o.data.polygons)); o.data.update()
    if not hay: print('Error sin objeto',pat)
if OP.get('ruedas'):
    q=OP['ruedas']
    with bpy.data.libraries.load(q['src']) as (d0,d1): d1.objects=['rueda']
    ru=bpy.data.objects['rueda']
    for x_ in(q['xd'],q['xt']):
        for lado in(-1,1):
            c_=ru.copy(); sc.collection.objects.link(c_); e_=q['d']/2; c_.matrix_world=Matrix.Translation((x_,lado*q['y'],q.get('z',e_)))@Matrix.Rotation(0 if lado<0 else math.pi,4,'Z')@Matrix.Diagonal((e_,e_*q.get('an',1),e_,1))
if OP.get('chapa'):
    q=OP['chapa']; dg=bpy.context.evaluated_depsgraph_get(); zs=q['z']; an,al=q.get('w',.46),q.get('h',.12); ys=q.get('y',0)
    H2=[sc.ray_cast(dg,Vector((L,ys+dy,zs+dz)),Vector((-1,0,0))) for dy in(-an*.45,0,an*.45) for dz in(-al*.45,al*.45)]
    x0=max(h[1].x for h in H2 if h[0]); up=[h[1].x for h in H2[1::2] if h[0]]; dn=[h[1].x for h in H2[0::2] if h[0]]
    inc=math.atan2(max(dn)-max(up),al*.9) if q.get('inc',1) else 0
    bpy.ops.mesh.primitive_cube_add(size=1,location=(x0+q.get('sal',.006),ys,zs)); ch=bpy.context.object; ch.scale=(.012,an,al); ch.rotation_euler=(0,-inc,0)
    mm=bpy.data.materials.new('chapa'); mm.use_nodes=True; pn=pr(mm); pn.inputs['Base Color'].default_value=(*q.get('c',(.02,.02,.022)),1); pn.inputs['Roughness'].default_value=.35; ch.data.materials.append(mm); print('chapa x',x0,'inc',inc)
bpy.ops.mesh.primitive_plane_add(size=80); p=bpy.context.object; p.is_shadow_catcher=True
w=bpy.data.worlds.new('w2'); sc.world=w; w.use_nodes=True; nt=w.node_tree; nt.nodes.clear(); bg=nt.nodes.new('ShaderNodeBackground'); ow=nt.nodes.new('ShaderNodeOutputWorld'); nt.links.new(bg.outputs[0],ow.inputs[0])
tc=nt.nodes.new('ShaderNodeTexCoord'); sp=nt.nodes.new('ShaderNodeSeparateXYZ'); cr=nt.nodes.new('ShaderNodeValToRGB'); nt.links.new(tc.outputs['Generated'],sp.inputs[0]); nt.links.new(sp.outputs[2],cr.inputs[0]); e=cr.color_ramp.elements
e[0].position=0; e[0].color=(.015,.016,.018,1); e[1].position=1; e[1].color=(.05,.053,.06,1)
for q,v in OP.get('cielo',[(.44,.02),(.505,.03),(.53,.22),(.58,.28),(.68,.11),(.85,.05)]): x=e.new(q); x.color=(v*.95,v*.98,v*1.03,1)
nt.links.new(cr.outputs[0],bg.inputs[0]); bg.inputs[1].default_value=.85
def luz(loc,to,sx,sy,pw,c=(1,1,1),g=True,d=True):
    l=bpy.data.lights.new('a','AREA'); l.shape='RECTANGLE'; l.size=sx; l.size_y=sy; l.energy=pw; l.color=c; q=bpy.data.objects.new('a',l); loc=(loc[0],loc[1]*(-1 if OP.get('izq') else 1),loc[2]); q.location=loc; q.rotation_euler=(Vector(to)-Vector(loc)).to_track_quat('-Z','Y').to_euler(); sc.collection.objects.link(q); q.visible_glossy=g; q.visible_diffuse=d
luz((0,.6,5.2),(0,0,0),7.5,3.4,230); luz((0,.6,5.2),(0,0,0),7.5,3.4,330,g=False); luz((0,-6.5,3.2),(0,0,.6),8,2,320,(.94,.97,1),g=False); luz((7,-3.2,2.6),(2,0,.6),1.6,3.4,320,(1,.98,.95),g=True); luz((-6,2.5,3),(0,0,.9),2.5,2.5,130); luz((0,-8.5,2.9),(0,0,.8),10,.5,210,d=False,g=not OP.get('sintira'))
S_=-1 if OP.get('izq') else 1  # izq: el auto mira a la izquierda (se ve el otro costado, sin espejar logos)
az=math.radians(OP.get('az',33)); d=L*2.02*OP.get('dist',1); tg=Vector((OP.get('dx',.06),0,H*.45)); cam=bpy.data.cameras.new('c'); cam.lens=62; co=bpy.data.objects.new('c',cam); co.location=(math.sin(az)*d,-S_*math.cos(az)*d,OP.get('alto',1.35)); co.rotation_euler=(tg-co.location).to_track_quat('-Z','Y').to_euler(); sc.collection.objects.link(co); sc.camera=co
if OP.get('anclas'):
    bpy.context.view_layer.update(); p.hide_viewport=True; bpy.context.view_layer.update(); dg=bpy.context.evaluated_depsgraph_get(); R_=co.matrix_world.to_3x3().transposed()
    def arriba(x,y):
        h=sc.ray_cast(dg,Vector((x*L,y,H+1)),Vector((0,0,-1))); return h[1] if h[0] else None
    def lado(x,z):
        h=sc.ray_cast(dg,Vector((x*L,-3,z*H)),Vector((0,1,0))); return h[1] if h[0] else None
    def cam_(q): v=R_@(q-co.location); return [round(.5+v.x/-v.z*62/36,4),round(.5-v.y/-v.z*62/36/.52,4)]
    TC=1.03 if H<1.56 else 1.12 if H<1.72 else 1.30
    def capo(y,x0):
        u=None
        for i in range(30):
            q=arriba(x0+i*.008,y)
            if q is None: break
            u=q
            if q.z<TC: return q
        return u
    def parabrisas(y):
        for i in range(60):
            q=arriba(.02+i*.006,y)
            if q and q.z<H*(.90 if H<1.75 else .88): return q
    WW=s.x*k; WW=min(WW,2.05)
    A_={}
    A_['motor']=capo(-.02*WW,.30); q_=A_['motor']; A_['bateria']=capo(-.30*WW,max(.405,(q_.x/L+.05) if q_ else 0)); q3=OP.get('ax',[None,None,.17]); A_['airbag']=arriba(q3[2],-.20*WW)
    if q3[0]: A_['motor']=arriba(q3[0],-.02*WW); A_['bateria']=arriba(q3[1],-.30*WW)
    A_['red']=lado(.09,.50) or lado(.07,.45); A_['caja']=lado(.13,.24); A_['escape']=lado(-.03,.20); A_['tanque']=lado(-.33,.60); A_['frenos']=lado(.31,.19)
    print('ANCLAS',json.dumps({q:cam_(v) for q,v in A_.items() if v is not None})); sys.exit()
if OP.get('sonda'):
    from collections import defaultdict
    bpy.context.view_layer.update(); p.hide_viewport=True; bpy.context.view_layer.update(); dg=bpy.context.evaluated_depsgraph_get(); R_=co.matrix_world.to_3x3(); C=defaultdict(list); nx,ny=160,83; asp=.52
    for u0,v0 in OP.get('puntos',[]):
        o0=co.location.copy(); dr=R_@Vector(((u0-.5)*36/62,(.5-v0)*asp*36/62,-1)); L_=[]
        for _ in range(3):
            h=sc.ray_cast(dg,o0,dr)
            if not h[0]: break
            me=bpy.data.objects[h[4].name].data; mt=me.materials[me.polygons[h[3]].material_index] if h[3]<len(me.polygons) else None; L_.append(h[4].name+' | '+(mt.name if mt else '-')); o0=h[1]+dr.normalized()*.002
        print('SONDA P',u0,v0,L_)
    if OP.get('puntos'): sys.exit()
    for j in range(ny):
        for i in range(nx):
            u,v=(i+.5)/nx-.5,(.5-(j+.5)/ny)*asp; dr=R_@Vector((u*36/62,v*36/62,-1)); h=sc.ray_cast(dg,co.location,dr)
            if h[0]:
                ob=h[4]; ob0=bpy.data.objects[ob.name]; me=ob0.data; mt=(me.materials[me.polygons[h[3]].material_index].name if me.materials[me.polygons[h[3]].material_index] else 'vacio') if len(me.materials) and h[3]<len(me.polygons) else '?'
                C[(ob.name if OP['sonda']!='mat' else '',mt)].append((i/nx,j/ny))
    for q,l in sorted(C.items(),key=lambda z:-len(z[1]))[:OP.get('top',40)]:
        xs=[a for a,_ in l]; ys=[b for _,b in l]; print('SONDA %4d x%.2f-%.2f y%.2f-%.2f %s | %s'%(len(l),min(xs),max(xs),min(ys),max(ys),q[0],q[1]))
    sys.exit()
r=sc.render; r.engine='CYCLES'; c=sc.cycles; c.device='CPU'; c.samples=N; c.use_denoising=True; c.use_adaptive_sampling=True; c.adaptive_threshold=.02; c.max_bounces=12; c.transparent_max_bounces=32; c.transmission_bounces=10; c.caustics_reflective=False; c.caustics_refractive=False; r.film_transparent=True; r.resolution_x=W; r.resolution_y=int(W*.52); r.resolution_percentage=100; r.use_compositing=False; r.use_sequencer=False
sc.view_settings.view_transform='AgX'; sc.view_settings.look='AgX - Medium High Contrast'; sc.view_settings.exposure=OP.get('exp',.55); sc.view_settings.gamma=1
if OP.get('rec'):
    q=OP['rec']; r.use_border=True; r.use_crop_to_border=True; r.border_min_x,r.border_max_x,r.border_min_y,r.border_max_y=q[0],q[1],1-q[3],1-q[2]
r.image_settings.file_format='PNG'; r.image_settings.color_mode='RGBA'; r.filepath=out; bpy.ops.render.render(write_still=True)

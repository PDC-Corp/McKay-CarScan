import bpy,sys,math,numpy as np,bmesh
from mathutils import Matrix,Vector
modo=sys.argv[1]; src=sys.argv[2]; out=sys.argv[3]
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.gltf(filepath=src); bpy.context.view_layer.update()
ms=[o for o in bpy.data.objects if o.type=='MESH' and len(o.data.polygons)]; W={o:o.matrix_world.copy() for o in ms}
sel=[]
if modo=='up':
    for o in ms:
        if o.name.startswith('Wheel_RFront'): sel.append(o); print(o.name)
    R=Matrix.Rotation(math.pi/2,4,'Z')
else:
    sel=[o for o in ms if o.name in('BoraVR6_wheel-material',)]; 
    for o in sel:
        v=np.array([W[o]@x.co for x in o.data.vertices]); print(o.name,v.min(0),v.max(0))
    R=Matrix.Rotation(math.pi/2,4,'Z')if modo=='borax' else Matrix.Rotation(-math.pi/2,4,'Z')
def mat(n,c,m,r):
    q=bpy.data.materials.new(n); q.use_nodes=True; I=next(x for x in q.node_tree.nodes if x.type=='BSDF_PRINCIPLED').inputs; I['Base Color'].default_value=(*c,1); I['Metallic'].default_value=m; I['Roughness'].default_value=r; return q
al,go,os_=mat('r_al',(.55,.56,.58),1,.25),mat('r_go',(.014,.014,.015),0,.72),mat('r_os',(.03,.03,.032),.6,.5)
N=bmesh.new(); mats=[al,go,os_]
for o in sel:
    d=o.data.copy(); d.transform(R@W[o]); 
    if (R@W[o]).determinant()<0: d.flip_normals()
    n0=o.data.materials[0].name.lower(); k=1 if 'color_008' in n0 else 0
    if modo!='up': k=0
    b=bmesh.new(); b.from_mesh(d); 
    for f in b.faces: f.material_index=k
    t=bpy.data.meshes.new('t'); b.to_mesh(t); N.from_mesh(t); b.free()
v=np.array([x.co for x in N.verts]); c=(v.min(0)+v.max(0))/2; r=max(v.max(0)[0]-v.min(0)[0],v.max(0)[2]-v.min(0)[2])/2; print('centro',c,'radio',r)
bmesh.ops.transform(N,matrix=Matrix.Scale(1/r,4)@Matrix.Translation(-Vector(c)),verts=N.verts)
if modo=='up':
    n=64; D=[N.verts.new((math.cos(2*math.pi*i/n)*.66,.1,math.sin(2*math.pi*i/n)*.66)) for i in range(n)]; f=N.faces.new(D); f.material_index=2
if modo!='up':
    rr=float(sys.argv[4]); bmesh.ops.transform(N,matrix=Matrix.Scale(rr,4),verts=N.verts); an=.33
    pf=[(rr*.96,an*.92),(rr*1.02,an*1.0),(rr*1.12,an*1.06),(rr+(1-rr)*.62,an*1.06),(rr+(1-rr)*.88,an*.98),(.988,an*.88),(1,an*.7),(1,0),(1,-an*.7),(.988,-an*.88),(rr+(1-rr)*.88,-an*.98),(rr*1.12,-an*1.06),(rr*.96,-an*.92)]
    n=96; V=[[N.verts.new((math.cos(2*math.pi*i/n)*q,y,math.sin(2*math.pi*i/n)*q)) for q,y in pf] for i in range(n)]
    for i in range(n):
        for j in range(len(pf)-1): f=N.faces.new((V[i][j],V[i][j+1],V[(i+1)%n][j+1],V[(i+1)%n][j])); f.material_index=1; f.smooth=True
    # disco oscuro atras
    D=[N.verts.new((math.cos(2*math.pi*i/n)*rr*.93,an*.35,math.sin(2*math.pi*i/n)*rr*.93)) for i in range(n)]; f=N.faces.new(D); f.material_index=2
me=bpy.data.meshes.new('rueda'); N.to_mesh(me); [me.materials.append(m) for m in mats]; ob=bpy.data.objects.new('rueda',me)
bpy.data.libraries.write(out,{ob},fake_user=True); print('ok',len(me.polygons))

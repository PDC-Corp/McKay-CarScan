# McKay CarScan - Imágenes de las piezas para la app. Copyright (c) 2026 PDC. GPL-3.0.
# Cada pieza sale en capas: la base (todo gris, "sin dato") y, por cada parte, un recorte verde, ámbar y rojo.
# Así la app prende solo la parte que el auto informó. Uso: python3 capas.py <carpeta de salida> [pieza ...]
# Necesita bpy (Blender como módulo de Python), numpy y opencv. Los modelos 3D son propios: motor.py, piezas.py, piezas2.py y piezas3.py.
import os,sys,time,json,math
AQUI=os.path.dirname(os.path.abspath(__file__))
P={}   # id -> (script, nombre adentro del script, partes, variables)
for n in (3,4,5,6): P['motor-l%d'%n]=('motor.py','L%d'%n,['cil%d'%(i+1) for i in range(n)],{})
for n in (4,5): P['motor-l%d-diesel'%n]=('motor.py','L%d'%n,['cil%d'%(i+1) for i in range(n)],{'DIESEL':'1'})
# En V: a1..a3 = fila del fondo (la derecha del motor), b1..b3 = la de adelante; de la polea hacia atrás
V={'AZ':'-56','EL':'26','PS':'1.3'}
P['motor-v6']=('motor.py','V6',['a1','b1','a2','b2','a3','b3'],V); P['motor-v6-diesel']=('motor.py','V6',['a1','b1','a2','b2','a3','b3'],dict(V,DIESEL='1'))
P['escape1']=('piezas2.py','escape1',['s11','c1'],{}); P['escape2']=('piezas.py','escape',['s11','c1','s12'],{}); P['escape3']=('piezas2.py','escape3',['s11','c1','s12','c2','s13'],{})
P['escapey']=('piezas2.py','escapeY',['s11','s21','c1','s12'],{}); P['escape4']=('piezas2.py','escape4',['s11','c1','s12','s21','c2','s22'],{})
for a in 'sonda catalizador'.split(): P[a]=('piezas2.py',a,['todo'],{})
for a,b in (('caja','cajag'),('airbag','airbag'),('direccion','direccion'),('tablero','tablero')): P[a]=('piezas2.py',b,['todo'],{})
P['correa']=('piezas3.py','correa',['correa'],{})
P['optica']=('piezas3.py','optica',['baja','alta','giro','posicion'],{}); P['farotrasero']=('piezas3.py','farotrasero',['freno','giro','posicion','reversa'],{})
for a in 'luzpatente antiniebla'.split(): P[a]=('piezas3.py',a,['todo'],{})
P['freno']=('piezas.py','freno',['todo'],{}); P['bateria']=('piezas.py','bateria',['todo'],{})
P['tanque']=('piezas2.py','tanque',['vapores','bomba','nivel'],{}); P['red']=('piezas2.py','red',['computadora','cable'],{})
for a in 'inyector bombaalta precalentador detonacion pedal abs ecu encendido alternador arranque'.split(): P[a]=('piezas3.py',a,['todo'],{})
for n in (3,4,5,6): P['inyeccion%d'%n]=('piezas3.py','inyeccion',['riel']+['iny%d'%(i+1) for i in range(n)],{})
for a,b in dict(refrigeracion='agua sensor termostato ventilador',turbo='turbo valvula sensor',admision='caudal temperatura mariposa presion multiple',egr='valvula enfriador',distribucion='variador cadena levas ciguenal',
    aceite='aceite bomba sensor',dpf='filtro sensor',scr='catalizador urea nox',hibrido='bateria motor',aire='compresor sensor',airesec='bomba valvula',puerta='cerradura vidrio').items(): P[a]=('piezas3.py',a,b.split(),{})

W=int(os.environ.get('ANCHO','800')); M=int(os.environ.get('MUESTRAS','36'))
def firma(o):
    r=[]
    for ms in o.material_slots:
        if ms.material and ms.material.node_tree:
            for n in ms.material.node_tree.nodes:
                for e in n.inputs:
                    v=getattr(e,'default_value',None)
                    if v is not None: r.append(tuple(round(x,4) for x in v) if hasattr(v,'__len__') and not isinstance(v,str) else (round(v,4) if isinstance(v,float) else str(v)))
    return tuple(r)

def pintar(pieza,est,salida,antes,sinluz=(),solofirmas=False):
    """dibuja la pieza; con 'antes' (las firmas de la base) solo dibuja el pedazo que cambia"""
    import bpy
    from mathutils import Vector
    from bpy_extras.object_utils import world_to_camera_view as wcv
    arch,nom,_,var=P[pieza]
    for k in ('AZ','EL','PS','DIESEL'): os.environ.pop(k,None)
    os.environ.update({k:v for k,v in var.items() if k!='EST'})
    sys.argv=['x',nom,est,salida,str(W),str(M)]; res={}
    f=open(os.path.join(AQUI,arch),encoding='utf-8').read()
    # se frena antes de dibujar para poder recortar
    if arch=='motor.py': f=f[:f.index("bpy.ops.render.render(write_still=True)\n")]
    elif arch=='piezas.py': f=f[:f.index("if MAL and est[0]")].replace("; bpy.ops.render.render(write_still=True)","")
    else:
        base=open(os.path.join(AQUI,'piezas2.py'),encoding='utf-8').read(); cola=base[base.index("S_=src[A:B]"):].split("; bpy.ops.render.render(write_still=True)")[0]
        f=(f[:f.index("exec(_p2[_p2.index(")]+cola) if arch=='piezas3.py' else f.split("; bpy.ops.render.render(write_still=True)")[0]
    g={'__name__':'pieza','__file__':os.path.join(AQUI,arch)}; exec(compile(f,arch,'exec'),g)
    S,c,col=g['S'],g['c'],g['col']; S.render.threads_mode='FIXED'; S.render.threads=int(os.environ.get('HILOS','1'))
    fr=[firma(o) for o in col.objects]; caja=None
    if solofirmas: return fr,None
    for i in sinluz: col.objects[i].visible_diffuse=False; col.objects[i].visible_glossy=False     # que lo prendido no tiña a la parte de al lado
    if antes is not None:
        assert len(fr)==len(antes),(pieza,est,len(fr),len(antes)); u=[];v=[]
        for o,a,b in zip(col.objects,fr,antes):
            if a!=b:
                for q in o.bound_box: p=wcv(S,c,o.matrix_world@Vector(q)); u.append(p.x); v.append(p.y)
        assert u,(pieza,est,'no cambia nada'); caja=(min(u),1-max(v),max(u),1-min(v)); m=.07
        S.render.use_border=True; S.render.border_min_x,S.render.border_max_x=max(0,min(u)-m),min(1,max(u)+m); S.render.border_min_y,S.render.border_max_y=max(0,min(v)-m*1.2),min(1,max(v)+m*1.2)
        if 1 in map(int,est) and g.get('MAL') and (pieza.startswith('motor-v') or pieza=='freno'): res['mal']=True
    S.render.filepath=salida; bpy.ops.render.render(write_still=True)
    if res.get('mal'):
        for o in col.objects:
            if o.type in('MESH','CURVE') and o not in g['MAL']: o.hide_render=True
        S.render.filepath=salida.replace('.png','-m.png'); S.cycles.samples=max(12,M//2); bpy.ops.render.render(write_still=True)
    return fr,caja

import numpy as np,cv2
FONDO=np.array([29,25,21],np.float32)/255
def leer(f):
    i=cv2.imread(f,cv2.IMREAD_UNCHANGED).astype(np.float32)/255; return i[...,:3],i[...,3:]
def armar(f): c,a=leer(f); return c*a+FONDO*(1-a)
def naranja(o):
    h=cv2.cvtColor(o,cv2.COLOR_BGR2HSV); return ((h[...,0]<48)&(h[...,1]>.42)&(o.max(-1)>.35)).astype(np.float32)*o.max(-1),h
def brillar(o,m,rojo):
    c=np.array([.08,.50,1] if not rojo else [.12,.16,1],np.float32); w=o.shape[1]; ch=cv2.resize(m,None,fx=.25,fy=.25,interpolation=cv2.INTER_AREA)
    for s,k in ((.008,.22),(.03,.35),(.07,.45)): o=o+cv2.resize(cv2.GaussianBlur(ch,(0,0),s*w/4),(w,o.shape[0]))[...,None]*c*k
    return o
def enrojecer(o,peso):
    """del ámbar al rojo: solo cambia el tono de lo que se prendió"""
    h=cv2.cvtColor(np.clip(o,0,1),cv2.COLOR_BGR2HSV); q=((h[...,0]<62)&(h[...,1]>.12)).astype(np.float32)*peso; h2=h.copy(); h2[...,0]*=.10; h2[...,1]=np.minimum(1,h[...,1]*1.10); h2[...,2]*=.95
    return o*(1-q[...,None])+cv2.cvtColor(h2,cv2.COLOR_HSV2BGR)*q[...,None]
def guardar(f,im):           # 256 colores con transparencia: pesa la tercera parte
    import imagequant; from PIL import Image
    imagequant.quantize_pil_image(Image.fromarray(cv2.cvtColor(im,cv2.COLOR_BGRA2RGBA)),dithering_level=.8,max_colors=256).save(f,optimize=True)
def recorte(base,o,f,solo=None):
    """lo que cambió respecto de la base, con transparencia"""
    d=np.abs(o-base).max(-1); a=np.clip((cv2.GaussianBlur(d,(0,0),1.2)-.010)/.030,0,1); a=np.maximum(a,np.clip((d-.02)/.05,0,1)); a[a<.02]=0
    if solo is not None: a=a*solo; a[a<.02]=0      # partes pegadas: el brillo de una no tapa a la de al lado
    ys,xs=np.where(a>0); x0,x1,y0,y1=xs.min(),xs.max()+1,ys.min(),ys.max()+1; a=a[y0:y1,x0:x1]; b=base[y0:y1,x0:x1]; t=o[y0:y1,x0:x1]
    c=np.where(a[...,None]>0,(t-b*(1-a[...,None]))/np.maximum(a[...,None],.02),0); im=np.dstack([np.clip(c,0,1),a]); im=(im*255+.5).astype(np.uint8); im[im[...,3]==0]=0; guardar(f,im); return x0,y0,x1-x0,y1-y0
def hacer(pieza,sal,tmp):
    t0=time.time(); partes=P[pieza][2]; gris=P[pieza][3].get('EST','3'*len(partes)); fb='%s/%s.png'%(tmp,pieza); sl=()
    if len(partes)>1 or pieza=='correa': g0,_=pintar(pieza,gris,fb,None,(),True); g1,_=pintar(pieza,'1'*len(partes),fb,None,(),True); sl=[i for i,(a,b) in enumerate(zip(g0,g1)) if a!=b]
    antes,_=pintar(pieza,gris,fb,None,sl)
    B=np.clip(armar(fb),0,1); q=(B*255+.5).astype(np.uint8); cv2.imwrite('%s/%s.jpg'%(sal,pieza),q,[cv2.IMWRITE_JPEG_QUALITY,90]); B8=q.astype(np.float32)/255; L=[]
    for i,p in enumerate(partes):
        for e in '01':
            est=gris[:i]+e+gris[i+1:]; f='%s/%s-%s-%s.png'%(tmp,pieza,p,e); _,caja=pintar(pieza,est,f,antes,sl)
            c,a=leer(f); H_,W_=B.shape[:2]; x0,y0,x1,y1=[int(v) for v in (max(0,(caja[0]-.07)*W_)+3,max(0,(caja[1]-.084)*H_)+3,min(W_,(caja[2]+.07)*W_)-3,min(H_,(caja[3]+.084)*H_)-3)]
            o=B.copy(); o[y0:y1,x0:x1]=(c*a+FONDO*(1-a))[y0:y1,x0:x1]; pe=np.zeros(o.shape[:2],np.float32); pe[y0:y1,x0:x1]=1; pe=cv2.GaussianBlur(pe,(0,0),6)*pe; o=B*(1-pe[...,None])+o*pe[...,None]
            fm=f.replace('.png','-m.png')
            if os.path.exists(fm): cm,am=leer(fm); km=.9 if pieza=='freno' else .6; o=o*(1-am*km)+cm*am*km
            X,Y=(caja[0]+caja[2])/2,caja[1]; solo=None
            if pieza=='farotrasero':      # las luces van una adentro de otra: cada una se queda con lo suyo y un borde fino
                solo=(np.abs(np.clip(o,0,1)-B).max(-1)>.13).astype(np.uint8); solo=cv2.dilate(cv2.morphologyEx(solo,cv2.MORPH_OPEN,np.ones((2,2),np.uint8)),cv2.getStructuringElement(cv2.MORPH_ELLIPSE,(7,7))).astype(np.float32); solo=cv2.GaussianBlur(solo,(0,0),1.6)
            if e=='0': L.append((p,X,Y,'v',recorte(B8,np.clip(o,0,1),'%s/%s-%s-v.png'%(sal,pieza,p),solo)))
            else:
                mk,_h=naranja(np.clip(o,0,1)); mb,_=naranja(B); mk=np.where(np.abs(o-B).max(-1)>.03,mk,0); r=enrojecer(o,(np.abs(o-B).max(-1)>.02).astype(np.float32))
                L.append((p,X,Y,'a',recorte(B8,np.clip(brillar(o,mk,False),0,1),'%s/%s-%s-a.png'%(sal,pieza,p),solo))); L.append((p,X,Y,'r',recorte(B8,np.clip(brillar(r,mk*.95,True),0,1),'%s/%s-%s-r.png'%(sal,pieza,p),solo)))
    if pieza.startswith('motor-v'): L.sort(key=lambda t:t[0][0])     # primero la fila del fondo: se pintan en este orden
    with open('%s/%s.txt'%(sal,pieza),'w',encoding='utf-8',newline='\n') as fh:
        fh.write('tam %d %d\n'%(B.shape[1],B.shape[0]))
        for p,X,Y,c,(x,y,w,h) in L: fh.write('%s %s %d %d %d %d %.4f %.4f\n'%(p,c,x,y,w,h,X,Y))
    print(pieza,'%d partes %.0f s'%(len(partes),time.time()-t0),flush=True)
if __name__=='__main__':
    sal=os.path.abspath(sys.argv[1]); os.makedirs(sal,exist_ok=True); tmp=os.environ.get('TMPP','/tmp/capas'); os.makedirs(tmp,exist_ok=True)
    for p in (sys.argv[2:] or P):
        try: hacer(p,sal,tmp)
        except Exception as ex:
            import traceback; print('FALLO',p,repr(ex)[:300],flush=True); traceback.print_exc()

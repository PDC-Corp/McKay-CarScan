import sys,json,subprocess,time
sys.path.insert(0,'/tmp/s3'); from autos import *
W,N,O=sys.argv[1],sys.argv[2],sys.argv[3]
import os
SO=os.environ.get('SONDA')
for k in sys.argv[4:]:
    fr,L,m=A[k]; op={'largo':L,'frente':fr,'exp':.35,'mats':m,**EX.get(k,{})}; t=time.time()
    if os.environ.get('IZQ'): op.update(izq=1,az=float(os.environ['IZQ']),dist=op.get('dist',1)*float(os.environ.get('ACERCA','.93')),dx=0,alto=1.55)
    if SO: op['sonda']=SO; op['top']=int(os.environ.get('TOP','30'))
    if os.environ.get('PTS'): op['puntos']=json.loads(os.environ['PTS'])
    if os.environ.get('REC'): op['rec']=json.loads(os.environ['REC'])
    r=subprocess.run(['python3','-I','/tmp/s3/estudio3.py',f[k],f'{O}/{k}{os.environ.get("SUF","")}.png',W,N,json.dumps(op)],capture_output=True,text=True)
    z=[l for l in (r.stdout+r.stderr).splitlines() if any(q in l for q in('Error','error','chapa','faltan','MATS','xxx','SONDA'))]
    print(k,'%.0fs'%(time.time()-t),*(['\n'+l for l in z if 'INFO' not in l] if SO else [z[-4:]]),flush=True)

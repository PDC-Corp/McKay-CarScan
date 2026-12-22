import sys,json,subprocess
sys.path.insert(0,'/tmp/s3'); from autos import *
R=json.load(open('/tmp/s3/anclas.json'))
AX={'up':[None,None,.20],'kangoo':[.36,.41,.24],'transit':[.375,.42,.30],'wrangler':[.31,.385,.155],'hsc':[.32,.39,.185],'hdc':[None,None,.175],'f150':[.31,.385,.18],'sw4':[None,None,.16],'renegade':[None,None,.17],'f500':[None,None,.20],'scenic':[None,None,.21],'mustang':[None,None,.10],'mb':[None,None,.13]}
for k in sys.argv[1:]:
    fr,L,m=A[k]; op={'largo':L,'mats':m,**EX.get(k,{}),'anclas':1}
    if k in AX: op['ax']=AX[k]
    if fr: op['frente']=fr
    r=subprocess.run(['python3','-I','/tmp/s3/estudio3.py',f[k],'x','1400','1',json.dumps(op)],capture_output=True,text=True)
    z=[l for l in r.stdout.splitlines() if l.startswith('ANCLAS')]
    if z: R[k]=json.loads(z[0][7:]); print(k,len(R[k]),R[k],flush=True)
    else: print(k,'MAL',r.stderr[-300:],flush=True)
json.dump(R,open('/tmp/s3/anclas.json','w'))

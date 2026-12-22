# Imágenes propias (dibujadas con estudio3.py mirando a la izquierda: IZQ=42 python3 correr.py 1400 18 izq <auto>).
# Reemplaza las de app/datos/autos/ y actualiza los puntos de autos.tsv. Uso: python3 armar_propias.py <carpeta con los .png>
import sys,os
from comun import *
from datos import DIS
filas=[l.rstrip('\r\n').split('\t') for l in open(AP+'autos.tsv',encoding='utf-8-sig')]; cab=[l for l in filas if l[0].startswith('#')]; F=[l for l in filas if len(l)>=7 and not l[0].startswith('#')]
src={d[0]:d[2] for d in DIS}
for l in F:
    f=os.path.join(sys.argv[1],src[l[0]]+'.png')
    if not os.path.exists(f): print('falta',l[0]); continue
    im,l[3]=componer(Image.open(f).convert('RGBA'),250); im.save(AP+f'autos/{l[0]}.jpg',quality=88,subsampling=0)
esc('autos.tsv','\n'.join('\t'.join(l) for l in cab+F)+'\n'); cual_es()

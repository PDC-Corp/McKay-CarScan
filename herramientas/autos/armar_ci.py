# Imágenes de carimageryapi.com para la app: mismo fondo que las propias, y tablas aparte.
# Las imágenes NO se suben al repositorio (sus términos no dejan repartirlas): quedan en app/datos/autos-ci/, que git ignora.
# Uso: python3 armar_ci.py <carpeta "Autos Carimagery"> [otra carpeta...]   (si un auto está en dos, vale la última)
import sys,os,unicodedata
from comun import *
from reglas_ci import MALAS,REGLAS,_id
os.makedirs(AP+'autos-ci',exist_ok=True)
usadas={l.split('|')[4] for l in REGLAS.split('\n') if '|ci-' in l}; hay={}
for ORI in sys.argv[1:]:
    for m in sorted(os.listdir(ORI)):
        if os.path.isdir(os.path.join(ORI,m)):
            for f in sorted(os.listdir(os.path.join(ORI,m))):
                n=unicodedata.normalize('NFC',f[:-4])
                if f.endswith('.png') and _id(n) in usadas: assert n not in MALAS,n; hay[_id(n)]=(n,os.path.join(ORI,m,f))
filas=[]
for id_,(n,f) in hay.items():
    im,p=componer(Image.open(f).convert('RGBA'),235,70); im.save(AP+f'autos-ci/{id_}.jpg',quality=88,subsampling=0)
    filas.append('\t'.join([id_,n,n,p,'Carimagery','Términos de carimageryapi.com','https://carimageryapi.com']))
print('faltan imágenes de:',usadas-set(hay) or 'ninguna')
esc('autos-ci.tsv','# McKay CarScan - imágenes de carimageryapi.com (app\\datos\\autos-ci\\<id>.jpg). No están en el repositorio: si falta la imagen, se usa la propia.\n# id\tetiqueta\tmodelo de la imagen\tpuntos\tautor\tlicencia\tenlace\n'+'\n'.join(filas)+'\n')
esc('disenos-ci.tsv','# McKay CarScan - imagen de Carimagery por modelo y año. Van antes que disenos.tsv. * = cualquiera; 0 = no se sabe el año.\n# marca\tmodelo\tanios\tcarroceria\timagen\n'+REGLAS.strip().replace('|','\t')+'\n')
cual_es(); print(len(filas),'imágenes,',sum(os.path.getsize(AP+'autos-ci/'+q) for q in os.listdir(AP+'autos-ci'))//1024,'KB')

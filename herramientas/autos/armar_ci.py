# Imágenes de carimageryapi.com para la app: mismo fondo que las propias, y tablas aparte.
# Las imágenes NO se suben al repositorio (sus términos no dejan repartirlas): quedan en app/datos/autos-ci/, que git ignora.
# Uso: python3 armar_ci.py <carpeta "Autos Carimagery"> [otra carpeta...]   (si un auto está en dos, vale la última)
# Los autos que ya estaban y no vienen en ninguna carpeta quedan como están. Después van por_dentro.py ci (con las mismas carpetas) y lugares.py.
import sys,os,unicodedata
from comun import *
from reglas_ci import MALAS,REGLAS,EXTRAS,REEMPLAZOS,OTRO_NOMBRE,NOMBRE,_id,rotulo
os.makedirs(AP+'autos-ci',exist_ok=True)
usadas={l.split('|')[4] for l in REGLAS.split('\n') if '|ci-' in l}|set(EXTRAS); hay={}
antes={l.split('\t')[0]:l.rstrip('\r\n') for l in open(AP+'autos-ci.tsv',encoding='utf-8-sig',newline='') if l.startswith('ci-')}
for ORI in sys.argv[1:]:
    for m in sorted(os.listdir(ORI)):
        if os.path.isdir(os.path.join(ORI,m)):
            for f in sorted(os.listdir(os.path.join(ORI,m))):
                n=unicodedata.normalize('NFC',f[:-4])
                if f.endswith('.png') and _id(n) in usadas: assert n not in MALAS,n; hay[_id(n)]=(n,os.path.join(ORI,m,f))
def viejo(l): c=l.split('\t'); c[1]=c[2]=rotulo(NOMBRE[c[0]]); return '\t'.join(c)
filas=[viejo(antes[i]) for i in sorted(usadas) if i in antes and i not in hay]; listas={x.split('\t')[0] for x in filas}
for id_,(n,f) in hay.items():
    im,p=componer(Image.open(f).convert('RGBA'),235,70); guardar(im,'autos-ci',id_)
    filas.append('\t'.join([id_,rotulo(n),rotulo(n),p,'Carimagery','Términos de carimageryapi.com','https://carimageryapi.com']))
print('faltan imágenes de:',usadas-set(hay)-listas or 'ninguna')
esc('autos-ci.tsv','# McKay CarScan - imágenes de carimageryapi.com (app\\datos\\autos-ci\\<id>.jpg). No están en el repositorio: si falta la imagen, se usa la propia.\n# id\tetiqueta\tmodelo de la imagen\tpuntos\tautor\tlicencia\tenlace\n'+'\n'.join(filas)+'\n')
esc('disenos-ci.tsv','# McKay CarScan - imagen de Carimagery por modelo y año. Van antes que disenos.tsv. * = cualquiera; 0 = no se sabe el año.\n# marca\tmodelo\tanios\tcarroceria\timagen\n'+REGLAS.strip().replace('|','\t')+'\n')
esc('reemplazos-ci.tsv','# McKay CarScan - cuando están las imágenes de Carimagery, las propias no se muestran: en el lugar de cada una va esta.\n# propia\timagen\tnombre de la forma, si cambia\n'+'\n'.join(a+'\tci-'+b+'\t'+OTRO_NOMBRE.get(a,'') for a,b in REEMPLAZOS.items())+'\n')
cual_es(); print(len(filas),'imágenes,',sum(os.path.getsize(AP+'autos-ci/'+q) for q in os.listdir(AP+'autos-ci') if q.endswith('.jpg'))//1024,'KB')

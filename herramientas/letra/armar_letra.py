# MCKAY CARSCAN - Arma las dos letras de la app: Saira (textos) y los íconos de Lucide con los mismos códigos que usa la app.
# Copyright (c) 2026 PDC. GPL-3.0. Saira: SIL OFL 1.1. Lucide: ISC. Las licencias van en app/ui/letra/LICENCIAS.txt
# WPF no usa letras variables: de la variable se sacan cuatro pesos fijos. Uso: python3 armar_letra.py <node_modules> <app/ui/letra> [iconos]   (con «iconos», solo esa letra)
import sys,os,json
from fontTools.ttLib import TTFont
from fontTools.varLib import instancer
from fontTools.merge import Merger
from fontTools import subset
N,S=sys.argv[1:3]; SOLO=len(sys.argv)>3
def nombres(f,familia,peso,estilo):
    n=f['name']; n.names=[x for x in n.names if x.nameID in(0,13,14)]
    basico=estilo in('Regular','Bold'); d={1:familia if basico else familia+' '+estilo,2:estilo if basico else 'Regular',3:f'McKay CarScan {familia} {estilo}',4:f'{familia} {estilo}',5:'Version 1.0',6:familia.replace(' ','')+'-'+estilo}
    if not basico: d[16]=familia; d[17]=estilo
    for k,v in d.items(): n.setName(v,k,3,1,0x409); n.setName(v,k,1,0,0)
    o=f['OS/2']; o.usWeightClass=peso; o.fsSelection=(o.fsSelection&~0x61)|(0x20 if estilo=='Bold' else 0x40 if estilo=='Regular' else 0x40); f['head'].macStyle=1 if estilo=='Bold' else 0
# Un renglón normal: la letra original viene con mucho aire arriba y abajo
def renglon(f,arriba,abajo):
    h,o=f['hhea'],f['OS/2']; h.ascent=o.sTypoAscender=o.usWinAscent=arriba; h.descent=o.sTypoDescender=-abajo; o.usWinDescent=abajo; h.lineGap=o.sTypoLineGap=0
for familia,ancho,peso,estilo in() if SOLO else(('Saira CarScan',97,400,'Regular'),('Saira CarScan',97,500,'Medium'),('Saira CarScan',97,600,'SemiBold'),('Saira CarScan',97,700,'Bold'),('Saira CarScan Titulo',110,600,'SemiBold')):
    f=TTFont(f'{N}/@fontsource-variable/saira/files/saira-latin-standard-normal.woff2'); f.flavor=None
    f=instancer.instantiateVariableFont(f,{'wght':peso,'wdth':ancho}); 
    if 'STAT' in f: del f['STAT']
    renglon(f,990,310); n='Titulo' if familia.endswith('Titulo') else estilo
    nombres(f,familia,peso,estilo); f.save(f'{S}/Saira-{n}.ttf'); print(n,os.path.getsize(f'{S}/Saira-{n}.ttf'),len(f.getBestCmap()))
IC={0xE703:'plug-zap',0xE70D:'chevron-down',0xE70E:'chevron-up',0xE713:'settings',0xE721:'search',0xE72C:'refresh-cw',0xE749:'file-down',0xE768:'play',0xE769:'pause',0xE789:'megaphone',0xE7BA:'triangle-alert',0xE7C8:'circle-dot',0xE7F6:'ear',0xE99A:'bot',0xE804:'car',0xE80F:'house',0xE81C:'history',0xE8A5:'file-text',0xE8BB:'x',0xE8E0:'thumbs-down',0xE90F:'cog',0xE921:'minus',0xE922:'square',0xE923:'copy',0xE945:'battery-charging',0xE946:'info',0xE950:'cpu',0xE9D5:'list-checks',0xE9D9:'activity',0xEC4A:'route',0xE711:'x',0xE712:'ellipsis',0xE71A:'square',0xE738:'minus',0xE73E:'check',0xE74E:'save',0xEA39:'circle-alert',0xE76B:'chevron-left',0xE76C:'chevron-right',0xE7EC:'car-front',0xE7B3:'scan-eye',0xE91B:'image',0xE72A:'arrow-right'}
f=TTFont(f'{N}/lucide-static/font/lucide.ttf'); cp=json.load(open(f'{N}/lucide-static/font/codepoints.json')); cm=f.getBestCmap(); IC={k:cm[cp[v]] for k,v in IC.items()}
for x in('GSUB','GPOS','GDEF'):
    if x in f: del f[x]
o=subset.Options(); o.glyph_names=True; o.name_IDs=['*']; o.notdef_outline=True; s=subset.Subsetter(o); s.populate(glyphs=sorted(set(IC.values()))); s.subset(f)
from fontTools.ttLib.tables._c_m_a_p import CmapSubtable
t=[]
for p,e in((3,1),(0,3)):
    c=CmapSubtable.newSubtable(4); c.platformID,c.platEncID,c.language=p,e,0; c.cmap=dict(IC); t.append(c)
f['cmap'].tables=t; renglon(f,1000,0); nombres(f,'CarScan Iconos',400,'Regular')
h,o2=f['hhea'],f['OS/2']; print('em',f['head'].unitsPerEm,'alto',h.ascent,h.descent,h.lineGap,o2.sTypoAscender,o2.sTypoDescender,o2.usWinAscent,o2.usWinDescent)
f.save(f'{S}/CarScan-Iconos.ttf'); print('íconos',len(IC),os.path.getsize(f'{S}/CarScan-Iconos.ttf'))

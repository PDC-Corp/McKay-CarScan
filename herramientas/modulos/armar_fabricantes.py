# Arma app/datos/fabricantes.tsv: de qué marca es un auto por las tres primeras letras del chasis, para las que no están ya en app/core/Obd.cs (Vin.Wmi)
# Uso: python3 armar_fabricantes.py <carpeta con Caruspex bajado>
# Dos orígenes: la tabla del programa Caruspex (MIT) y su hoja hecha con la lista de Wikibooks (CC BY-SA 4.0). Se toma solo el código y la marca.
# Se dejan afuera los camiones, las marcas que la app no conoce y los códigos que comparten marcas distintas: ahí no se sabe de cuál es.
import sys,os,re,csv
B=sys.argv[1]; R=os.path.abspath(os.path.join(os.path.dirname(__file__),'..','..'))
src=open(os.path.join(R,'app/core/Obd.cs'),encoding='utf-8-sig').read()
ya=set(re.findall(r'\{"([0-9A-Z]{3})","',src[src.index('Dictionary<string, string> Wmi'):src.index('public static string Fabricante')]))
# marca -> (cómo se escribe en la app, familia). Las de la misma familia pueden compartir un código
M={'Volkswagen':('Volkswagen','vw'),'Audi':('Audi','vw'),'Seat':('SEAT','vw'),'SEAT':('SEAT','vw'),'Škoda':('Škoda','vw'),'Chevrolet':('Chevrolet','gm'),'GMC':('GMC','gm'),'Cadillac':('Cadillac','gm'),'Buick':('Buick','gm'),'Daewoo':('Daewoo','gm'),
 'Fiat':('Fiat','fiat'),'Alfa Romeo':('Alfa Romeo','fiat'),'Jeep':('Jeep','fiat'),'Ram':('RAM','fiat'),'Dodge':('Dodge','fiat'),'Chrysler':('Chrysler','fiat'),'Renault':('Renault','renault'),'Dacia':('Dacia','renault'),
 'Citroën':('Citroën','psa'),'Peugeot':('Peugeot','psa'),'DS':('DS','psa'),'Ford':('Ford','ford'),'Toyota':('Toyota','toyota'),'Lexus':('Lexus','toyota'),'Nissan':('Nissan','nissan'),'Infiniti':('Infiniti','nissan'),'Kia':('Kia','hyundai'),'Hyundai':('Hyundai','hyundai'),
 'Honda':('Honda','honda'),'Acura':('Acura','honda'),'Suzuki':('Suzuki','suzuki'),'BMW':('BMW','bmw'),'Mini':('MINI','bmw'),'Subaru':('Subaru','subaru'),'Mercedes-Benz':('Mercedes-Benz','mercedes'),'Mitsubishi':('Mitsubishi','mitsubishi'),
 'Isuzu':('Isuzu','isuzu'),'Land Rover':('Land Rover','landrover'),'Mazda':('Mazda','mazda'),'Smart':('Smart','smart'),'Volvo':('Volvo','volvo'),'Daihatsu':('Daihatsu','daihatsu'),'Opel':('Opel','opel'),'Rover':('Rover','rover'),'SsangYong':('SsangYong','ssangyong'),'Chery':('Chery','chery')}
NADA={'Lancia','Scion','Plymouth','Eagle','Geo','Pontiac','Oldsmobile','Saturn','Freightliner','Holden','Vauxhall','Renault Samsung','Datsun','Imperial','Talbot','Jetour','Omoda','Jaecoo','Exeed','Luxeed','Ravon','Hummer','Abarth','Iveco','Santana','Polestar','International'}      # marcas hermanas o que no se vendieron acá: no cambian de cuál es
F=[]
for l in open(os.path.join(B,'crates/caruspex-vehicles/src/vin.rs'),encoding='utf-8'):
    m=re.match(r'\s+w\("([0-9A-Z]{3})", "([^"]*)", "([^"]*)"',l)
    if m: F.append(m.groups()+('caruspex',))
for r in csv.reader(l for l in open(os.path.join(B,'data/wmi/wmi.csv'),encoding='utf-8') if l[0]!='#'):
    if len(r)>3 and len(r[0])==3: F.append((r[0],r[1],r[2],'wikibooks'))
# Compartidos con una marca que es el mismo auto con otra chapa: queda la que lo fabrica
FIJOS={'SAR':'Rover','JAA':'Isuzu','JAC':'Isuzu','KPA':'SsangYong','JDA':'Daihatsu'}
out={}; fuera=[]
for w,f,b,de in F:
    if w in ya or w in out or re.search('truck|Lkw|motorc|moped|buses',f,re.I) or w=='9C2': continue
    l=b.split('|'); con=[x for x in l if x in M]
    if w in FIJOS: out[w]=(FIJOS[w],de); continue
    if not con: continue
    if [x for x in l if x not in M and x not in NADA] or len({M[x][1] for x in con})>1: fuera.append((w,b)); continue
    out[w]=(' / '.join(dict.fromkeys(M[x][0] for x in con)),de)
t='# McKay CarScan - de qué marca es un auto por las tres primeras letras del chasis. Armado con herramientas/modulos/armar_fabricantes.py (no editar a mano).\n# Origen: Caruspex (MIT) y la lista WMI de Wikibooks (https://en.wikibooks.org/wiki/Vehicle_Identification_Numbers_(VIN_codes)/World_Manufacturer_Identifier_(WMI), revisiones 4686143 y 4687782). Licencia de ESTE archivo: CC BY-SA 4.0.\n# código\tmarca\tde dónde sale\n'
t+=''.join('\t'.join((w,)+out[w])+'\n' for w in sorted(out))
open(os.path.join(R,'app/datos/fabricantes.tsv'),'wb').write(t.encode('utf-8-sig')); print(len(out),'códigos; afuera por ambiguos:',len(fuera),fuera)

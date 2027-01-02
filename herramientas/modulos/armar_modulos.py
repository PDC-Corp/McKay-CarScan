# Arma app/datos/computadoras.tsv, app/datos/kilometros.tsv, app/datos/fuentes.tsv y ci/datos/obdb-km.tsv
# Uso: python3 armar_modulos.py <carpeta con los repositorios bajados>   (ver LEEME.md)
# Regla: entra lo que contestó algún auto real grabado (OBDb u opendbc) o lo que está en la norma.
# Lo que solo aparece en otros programas entra como "dudoso". En los kilómetros eso pasa en muy pocos (la lista E, más abajo), y la app dice que falta confirmarlo.
# Lo que ya estaba confirmado no se pierde: si esta vez no se bajó ese modelo, queda el auto que se había anotado antes.
import sys,os,re,glob,json,collections,subprocess,yaml
B=sys.argv[1]; R=os.path.abspath(os.path.join(os.path.dirname(__file__),'..','..'))
FAM={'Volkswagen':'vw','Audi':'vw','SEAT':'vw','Skoda':'vw','Ford':'ford','Toyota':'toyota','Peugeot':'psa','Citroen':'psa','Renault':'renault','Dacia':'renault','Nissan':'nissan','Honda':'honda','Fiat':'fiat','Jeep':'fiat','Ram':'fiat','Dodge':'fiat','Chrysler':'fiat','Chevrolet':'gm','GMC':'gm','Hyundai':'hyundai','Kia':'hyundai','BMW':'bmw','MINI':'bmw','Mercedes':'mercedes','Subaru':'subaru','Mitsubishi':'mitsubishi','MG':'mg',
 'Seat':'vw','Cupra':'vw','Lexus':'toyota','Scion':'toyota','DS':'psa','Infiniti':'nissan','Acura':'honda','Alfa':'fiat','Abarth':'fiat','Holden':'gm','Mini':'bmw','Mazda':'mazda','Volvo':'volvo','Land':'landrover','Jaguar':'landrover','Suzuki':'suzuki','Daihatsu':'daihatsu'}
def git(d,f): 
    try: return subprocess.check_output(['git','-C',os.path.join(B,d),'log','-1','--format='+f],text=True).strip()
    except Exception: return ''
Y=lambda f:yaml.load(open(f,encoding='utf-8'),Loader=yaml.CSafeLoader)

# ---- 1. Quién contestó en autos reales ------------------------------------------------------------------
obdb=collections.defaultdict(set)       # (familia,pide,contesta) -> {modelo año}
casos=[]                                # respuestas de km
MAL=('UNIT','ADAPT','WARN','SCR','LAST','OIL','RESET','DPF','TRIP','CHAIN','CLUTCH','REGEN','FAULT','OXYD','CATALY','INSTALL','SINCE','AVG','REMAIN','DISCONNECT')
# En BMW todo se pide a 6F1 y adentro va a quién: se escribe 6F1:60 (al tablero) y contesta 660:F1
# En Toyota hay varias detrás de la 750: también se escribe a quién (750:40), y contesta con el mismo número (758:40)
def dirs(a,b,x=''):
    if len(a)==4 and a.startswith('DA'): return '18'+a+'F1','18DAF1'+a[2:]
    if len(a)==4 and a.startswith('D0'): return '1D'+a+x,b      # Volvo desde 2016: 1DD01630, contesta 1EC60E80
    return (a+':'+x,b+(':'+x if a=='750' else ':F1')) if x else (a,b)
for f in sorted(glob.glob(B+'/g_*/tests/test_cases/*/commands/*.yaml')):
    p=f.split('/'); m=p[-6][2:]; mk=m.split('-')[0]; anio=p[-3]
    if mk not in FAM: continue
    n=os.path.basename(f).split('|')[0].replace('.yaml','').split('.')
    if len(n)<2: continue
    bn=os.path.basename(f); x=re.search(r'\|(?:.*,)?e=([0-9A-F]{2})[,.]',bn) if n[0] in('6F1','750') else re.search(r'\|(?:.*,)?ta=([0-9A-F]{2})[,.]',bn) if n[0][:2]=='D0' else None; x=x[1] if x else ''
    if 'c=14' in os.path.basename(f) and re.fullmatch('DA..',n[0]): n=['14'+n[0]+'F1','142AF1'+n[0][2:],n[-1]]      # Chevrolet nuevas: números largos que empiezan con 14
    t=Y(f) or {}
    if len(n)==3 and re.fullmatch('[0-9A-F]{3,8}',n[0]) and any(tc.get('expected_values') for tc in t.get('test_cases') or []): obdb[(FAM[mk],)+dirs(n[0],n[1],x)].add(m+' '+anio)
    pide,contesta=dirs(n[0],n[1],x) if len(n)==3 else (n[0],'')
    cmd=n[-1]
    for tc in t.get('test_cases') or []:
        for k,v in (tc.get('expected_values') or {}).items():
            K=k.upper()
            if ('ODO' in K or 'MILEAGE' in K or 'TOT_DIST' in K or 'DIST_1FA6' in K or K.endswith('_DD01_RAW')) and (not any(x in K for x in MAL) or K.endswith('ODO_LAST_SERVICE') and cmd=='22D906') and isinstance(v,(int,float)): casos.append((FAM[mk],m,anio,pide,contesta,cmd,k,v,tc.get('response') or ''))
odbc=collections.defaultdict(set)
for f in glob.glob(B+'/opendbc/opendbc/car/*/fingerprints.py'):
    b=f.split('/')[-2]; fam={'volkswagen':'vw','chrysler':'fiat'}.get(b,b); auto=''
    for l in open(f):
        x=re.match(r'\s+CAR\.(\w+): \{',l); auto=x[1] if x else auto
        x=re.search(r'\(Ecu\.(\w+), 0x([0-9a-f]+), (?:0x([0-9a-f]+))?',l)
        if x: odbc[(fam,x[2].upper()+(':%02X'%int(x[3],16) if x[3] else ''))].add(auto)

# ---- 2. Computadoras que la app sabe buscar ---------------------------------------------------------------
# familia, tipo, pide, contesta, fuentes que la nombran además de las contadas. Si hay más de una para lo mismo, se prueban en este orden hasta que conteste una
# Tampoco está el climatizador de Peugeot y Citroën (76D): en los de antes, por los contactos 6 y 14, ese número es el que usa el ABS para avisar sus fallas (ver app/core/NoTocar.cs).
# Las de la llave y el inmovilizador se saben, pero no están a propósito: la app no les habla. Jeep, RAM y Dodge con números cortos contestan 280 más abajo (opendbc, CHRYSLER_RX_OFFSET)
C=[tuple(x.split()[:4])+(' '.join(x.split()[4:]),) for x in """
ford frenos 760 768
ford direccion 730 738
ford tablero 720 728
ford carroceria 726 72E
ford caja 7E1 7E9 iso15765
ford airbag 737 73F wtfault caruspex obd2-reader lecturas
ford climatizador 733 73B caruspex
ford traccion 703 70B caruspex
ford estacionamiento 736 73E caruspex lecturas
ford enlace 716 71E caruspex
ford palanca 732 73A caruspex
ford volante 724 72C caruspex
ford camara 706 70E caruspex
ford radar 764 76C caruspex
ford luces 734 73C caruspex
ford puertas 740 748 caruspex lecturas
ford porton 775 77D caruspex
ford asientos 744 74C caruspex
ford radio 7D0 7D8 caruspex
ford telematica 754 75C caruspex
ford bateriahibrida 7E4 7EC caruspex
ford hibrido 7E6 7EE caruspex
toyota frenos 7B0 7B8
toyota direccion 7A1 7A9
toyota direccion 7A0 7A8 opendbc
toyota tablero 7C0 7C8
toyota caja 701 709
toyota caja 7E1 7E9 iso15765
toyota carroceria 750:40 758:40 opendbc caruspex
toyota airbag 780 788
toyota airbag 784 78C opendbc
toyota climatizador 7C4 7CC caruspex
toyota frenomano 750:2C 758:2C opendbc
toyota frenomano 730 738 opendbc
toyota traccion 7B1 7B9 caruspex
toyota neumaticos 750:2A 758:2A caruspex
toyota servofreno 750:29 758:29 caruspex
toyota enlace 750:5F 758:5F opendbc caruspex
toyota estacionamiento 750:67 758:67 caruspex
toyota volante 7B3 7BB caruspex
toyota camara 750:6D 758:6D opendbc
toyota radar 750:0F 758:0F opendbc
toyota radio 7D0 7D8 caruspex
toyota hibrido 7D2 7DA caruspex
toyota hibrido 7E2 7EA caruspex
toyota bateriahibrida 747 74F caruspex
toyota bateriahibrida 7E3 7EB caruspex
vw frenos 713 77D
vw direccion 712 77C
vw tablero 714 77E
vw caja 7E1 7E9 iso15765
vw carroceria 70E 778
vw airbag 715 77F
vw climatizador 746 7B0 caruspex
vw frenomano 752 7BC caruspex
vw traccion 70F 779 caruspex
vw diferencial 71D 787 caruspex
vw neumaticos 70B 775 caruspex
vw suspension 755 7BF caruspex
vw volante 70C 776 caruspex
vw enlace 710 77A caruspex
vw camara 74F 7B9 caruspex
vw radar 757 7C1 caruspex
vw radio 75F 7C9 caruspex
vw radio 773 7DD caruspex
vw telematica 767 7D1 caruspex
vw hibrido 7E6 7EE caruspex
vw bateriahibrida 7E5 7ED caruspex
vw cargador 744 7AE caruspex
nissan frenos 740 760
nissan frenos 18DA2DF1 18DAF12D caruspex
nissan direccion 742 762
nissan tablero 743 763
nissan caja 7E1 7E9 iso15765
nissan caja 18DA18F1 18DAF118 caruspex
nissan carroceria 745 765 ddt4all caruspex
nissan airbag 752 772 caruspex obd2-reader
nissan climatizador 744 764 ddt4all caruspex
nissan frenomano 755 775 ddt4all
nissan traccion 748 768 ddt4all caruspex
nissan diferencial 7A4 7AC ddt4all
nissan neumaticos 758 778 ddt4all caruspex
nissan suspension 704 724 ddt4all
nissan palanca 79D 7BD ddt4all caruspex
nissan enlace 18DAD0F1 18DAF1D0 opendbc ddt4all
nissan electrica 74D 76D ddt4all caruspex
nissan estacionamiento 74E 76E ddt4all caruspex
nissan camara 707 727 ddt4all caruspex
nissan radar 723 735 ddt4all caruspex
nissan luces 75C 77C ddt4all caruspex
nissan radio 747 767 ddt4all caruspex
nissan bateriahibrida 79B 7BB caruspex
renault frenos 740 760
renault frenos 18DA2DF1 18DAF12D ddt4all caruspex
renault direccion 742 762
renault tablero 743 763
renault carroceria 745 765
renault caja 7E1 7E9 iso15765 ddt4all
renault caja 18DA18F1 18DAF118 ddt4all caruspex
renault airbag 752 772 caruspex
renault climatizador 744 764 ddt4all caruspex
renault frenomano 755 775 ddt4all
renault traccion 748 768 ddt4all caruspex
renault diferencial 7A4 7AC ddt4all
renault neumaticos 758 778 ddt4all
renault suspension 704 724 ddt4all
renault palanca 79D 7BD ddt4all
renault enlace 18DAD0F1 18DAF1D0 ddt4all
renault electrica 74D 76D ddt4all caruspex
renault estacionamiento 74E 76E ddt4all caruspex
renault camara 707 727 ddt4all
renault radar 723 735 ddt4all
renault luces 75C 77C ddt4all
renault radio 747 767 ddt4all
renault bateriahibrida 79B 7BB caruspex
smart frenos 740 760 ddt4all
smart direccion 742 762 ddt4all
smart tablero 743 763 caruspex ddt4all
smart carroceria 745 765 caruspex ddt4all
smart caja 7E1 7E9 iso15765
smart airbag 752 772 ddt4all
smart climatizador 744 764 ddt4all
smart neumaticos 758 778 ddt4all
smart bateriahibrida 79B 7BB caruspex
psa frenos 6AD 68D psa-diag
psa motor 6A8 688 psa-diag
psa direccion 6B5 695 psa-diag
psa caja 6A9 689 psa-diag
psa carroceria 752 652 psa-diag
psa airbag 744 644 psa-diag
psa frenomano 6B3 693 psa-diag
psa neumaticos 6AF 68F psa-diag
psa suspension 6B8 698 psa-diag
psa radar 6B6 696 psa-diag caruspex
psa luces 6B7 697 psa-diag
psa adblue 6A1 681 psa-diag caruspex
psa tablero 75F 65F psa-diag
psa estacionamiento 75D 65D psa-diag
psa volante 742 642 psa-diag
psa puertas 74B 64B psa-diag
psa porton 76B 66B psa-diag
psa radio 764 664 psa-diag
psa bateriahibrida 6B4 694 caruspex psa-diag
honda frenos 18DA28F1 18DAF128
honda direccion 18DA30F1 18DAF130
honda tablero 18DA60F1 18DAF160
honda caja 18DA1EF1 18DAF11E
honda caja 18DA1DF1 18DAF11D caruspex
honda airbag 18DA53F1 18DAF153
honda servofreno 18DA2BF1 18DAF12B opendbc
honda servofreno 18DA2AF1 18DAF12A caruspex
honda enlace 18DAEFF1 18DAF1EF opendbc
honda neumaticos 18DA26F1 18DAF126 caruspex
honda palanca 18DA0BF1 18DAF10B opendbc
honda camara 18DAB5F1 18DAF1B5 opendbc
honda radar 18DAB0F1 18DAF1B0 opendbc
honda bateriahibrida 18DA01F1 18DAF101 caruspex
fiat direccion 18DA30F1 18DAF130
fiat carroceria 18DA40F1 18DAF140
fiat caja 18DA18F1 18DAF118 iso15765
fiat frenos 18DA28F1 18DAF128
fiat tablero 18DA60F1 18DAF160 opendbc caruspex
fiat airbag 18DAC0F1 18DAF1C0 opendbc
fiat neumaticos 18DAC7F1 18DAF1C7 caruspex
fiat frenos 747 4C7
fiat direccion 75A 4DA
fiat direccion 761 4E1 opendbc
fiat tablero 742 4C2
fiat caja 7E1 7E9 iso15765
fiat airbag 744 4C4 opendbc
fiat neumaticos 740 4C0 caruspex
fiat radar 753 4D3 opendbc
gm caja 7E2 7EA
gm caja 14DA18F1 142AF118 caruspex
gm caja 18DA18F1 18DAF118 obd2-scanner
gm frenos 14DA28F1 142AF128 caruspex
gm carroceria 18DA40F1 18DAF140 caruspex
gm palanca 7E3 7EB caruspex
gm servofreno 7E5 7ED caruspex
hyundai frenos 7D1 7D9
hyundai direccion 7D4 7DC
hyundai tablero 7C6 7CE
hyundai caja 7E1 7E9 iso15765
hyundai carroceria 7A0 7A8
hyundai airbag 7D2 7DA caruspex
hyundai climatizador 7B3 7BB caruspex
hyundai traccion 740 748 caruspex
hyundai neumaticos 7D6 7DE caruspex
hyundai puertas 770 778 caruspex
hyundai palanca 7B6 7BE caruspex
hyundai estacionamiento 796 79E caruspex
hyundai camara 7C4 7CC caruspex
hyundai radar 7D0 7D8 caruspex
hyundai hibrido 7E2 7EA caruspex
hyundai bateriahibrida 7E4 7EC caruspex
bmw frenos 6F1:29 629:F1
bmw direccion 6F1:30 630:F1
bmw tablero 6F1:60 660:F1
bmw caja 6F1:18 618:F1
bmw carroceria 6F1:40 640:F1
bmw airbag 6F1:01 601:F1 caruspex
bmw climatizador 6F1:78 678:F1 caruspex
bmw traccion 6F1:19 619:F1 caruspex
bmw enlace 6F1:10 610:F1 caruspex
bmw palanca 6F1:5E 65E:F1 caruspex
bmw estacionamiento 6F1:64 664:F1 caruspex
bmw techo 6F1:56 656:F1 caruspex
bmw radio 6F1:63 663:F1 caruspex
bmw bateriahibrida 6F1:07 607:F1 caruspex
subaru frenos 7B0 7B8
subaru direccion 746 74E
subaru caja 7E1 7E9 iso15765
subaru caja 7A3 7AB caruspex
subaru tablero 7C0 7C8 caruspex
subaru carroceria 752 75A caruspex
subaru airbag 780 788 caruspex
subaru neumaticos 753 75B caruspex
subaru neumaticos 750:2A 758:2A caruspex
subaru servofreno 717 71F caruspex
subaru estacionamiento 786 78E caruspex
subaru camara 787 78F caruspex
subaru telematica 776 77E caruspex
mitsubishi frenos 784 785 caruspex
mitsubishi frenos 18DA2DF1 18DAF12D caruspex
mitsubishi direccion 796 797 caruspex
mitsubishi tablero 6A0 514 caruspex
mitsubishi tablero 743 763 caruspex
mitsubishi caja 7E1 7E9 iso15765
mitsubishi caja 18DA18F1 18DAF118 caruspex
mitsubishi carroceria 620 504 caruspex
mitsubishi climatizador 688 511 caruspex
mitsubishi traccion 7B6 7B7 caruspex
mitsubishi neumaticos 600 500 caruspex
mitsubishi neumaticos 773 774 caruspex
mercedes caja 7E1 7E9 iso15765
mercedes frenos 7E2 7EA caruspex
mazda frenos 760 768 caruspex
mazda direccion 730 738 caruspex
mazda tablero 720 728 caruspex
mazda carroceria 726 72E caruspex
mazda caja 7E1 7E9 iso15765
mazda airbag 737 73F caruspex
mazda climatizador 733 73B caruspex
mazda traccion 761 769 caruspex
mazda estacionamiento 736 73E caruspex
mazda porton 775 77D caruspex
mazda camara 706 70E opendbc
mazda radar 764 76C opendbc
volvo frenos 760 768 caruspex
volvo frenos 1DD01631 1EC62E80 caruspex
volvo direccion 730 738 caruspex
volvo tablero 720 728 caruspex
volvo tablero 1DD01801 1F002E80 caruspex
volvo carroceria 726 72E caruspex
volvo carroceria 1DD01A01 1F402E80 caruspex
volvo caja 7E1 7E9 iso15765
volvo caja 1DD01632 1EC64E80 caruspex
volvo airbag 737 73F caruspex
volvo frenomano 756 75E caruspex
volvo climatizador 733 73B caruspex
volvo climatizador 1DD01A11 1F422E80 caruspex
volvo traccion 795 79D caruspex
volvo traccion 1DD01638 1EC70E80 caruspex
volvo estacionamiento 736 73E caruspex
volvo puertas 740 748 caruspex
volvo porton 775 77D caruspex
volvo camara 764 76C caruspex
volvo radio 784 78C caruspex
landrover frenos 7E6 7EE caruspex
landrover direccion 730 738 caruspex
landrover tablero 720 728 caruspex
landrover carroceria 726 72E caruspex
landrover caja 7E1 7E9 iso15765
landrover airbag 737 73F caruspex
landrover climatizador 733 73B caruspex
landrover diferencial 795 79D caruspex
landrover suspension 710 718 caruspex
landrover suspension 7D3 7DB caruspex
landrover neumaticos 751 759 caruspex
landrover palanca 732 73A caruspex
landrover estacionamiento 736 73E caruspex
landrover puertas 740 748 caruspex
landrover porton 775 77D caruspex
landrover camara 706 70E caruspex
landrover radar 764 76C caruspex
landrover bateriahibrida 7E4 7EC caruspex
suzuki caja 7E1 7E9 iso15765
daihatsu frenos 7B0 7B8 caruspex
daihatsu tablero 7C0 7C8 caruspex
daihatsu caja 7E1 7E9 iso15765
chery caja 7E1 7E9 iso15765
mg tablero 760 768
""".strip().split('\n')]
def tabla(n): 
    f=os.path.join(R,n); return [l.split('\t') for l in open(f,encoding='utf-8-sig').read().split('\n') if l and l[0]!='#'] if os.path.exists(f) else []
antes={tuple(x[:4]):x for x in tabla('app/datos/computadoras.tsv')}
# Contestaron ahí, pero no están en lo grabado con ese pedido: la caja de un Onix 2022 (obd2-scanner) y la de un Onix 2021 (OBDb, a la pregunta para todas)
# El airbag de Ford: una F-250 2019 (wtfault-scanner), un Fusion 2018 (nepeat) y una Ranger 2013 (esta app). En esa Ranger también contestaron la ayuda para estacionar y las puertas
VISTOS={('gm','caja','18DA18F1','18DAF118'):2,('ford','airbag','737','73F'):3,('ford','estacionamiento','736','73E'):1,('ford','puertas','740','748'):1}
filas=[]; DESDE_VERSION='0.42'      # lo que se suma ahora lleva la versión: a las lecturas guardadas de antes no se les puede pedir
for fam,tipo,p,c,otras in C:
    v=antes.get((fam,tipo,p,c)); a=max(len(obdb.get((fam,p,c),())),int(v[5]) if v else 0,VISTOS.get((fam,tipo,p,c),0)); o=max(len(odbc.get((fam,p),())),int(v[6]) if v else 0)
    cert='probable' if a+o>=3 else 'dudoso'
    fu=[x for x,n in (('obdb',a if fam!='ford' or (fam,tipo,p,c) not in VISTOS else 0),('opendbc',o)) if n]; fu+=[x for x in otras.split() if x not in fu]
    assert fu,(fam,tipo)
    filas.append('\t'.join([fam,tipo,p,c,cert,str(a),str(o),' '.join(fu),(v[8] if len(v)>8 else '') if v else DESDE_VERSION]).rstrip('\t'))
# ---- Los modelos que tienen las suyas en otros números: valen solo para los chasis que empiezan así. «!»: y en esos no vale ninguna otra de la marca -----------------
# Jeep Wrangler JK, 2007 a 2018 (IfritisZ/openOBD, MIT: contestaron en uno de 2012). Afuera: 600, que es la llave, y 622, que dice quién es pero no da fallas. El chasis, de las tablas de
# Chrysler: de 2012 en adelante 1C4 con JW; antes, 1J4 o 1J8. El modelo que sigue (JL, 1C4 con JX) usa los números de los demás Jeep
# Mazda CX-5 desde 2017 (openOBD: una de 2022 leída con un vLinker FS). Afuera: 731, que es la del botón de arranque
# Mercedes Clase A W176, 2012 a 2018 (Mearman/obd, MIT, que lo tomó de lo que otro programa leyó en uno). Afuera: 612 y 68B, que son la llave, y las cuatro que no se sabe bien qué son
DEL_CHASIS=[(r'!^(1C4.JW[A-HJ-M]..[C-HJ]|1J[48].[ABEZ].[4D9H]..[789AB])','openobd-ifritisz',1,'''
fiat frenos 784 785
fiat electrica 620 504
fiat tablero 6A0 514
fiat airbag 6E0 51C
fiat palanca 788 789
fiat climatizador 688 511
fiat radio 6B0 516'''),(r'^JM.KF','openobd-ifritisz',1,'''
mazda frenomano 756 75E
mazda carroceria2 7B7 7BF
mazda puntociego 7C4 7CC
mazda puntociego2 7C6 7CE
mazda radio 784 78C'''),(r'^(WDD|W1K)176','mearman',1,'''
mercedes frenos 632 486
mercedes direccion 6B2 496
mercedes tablero 60A 481
mercedes airbag 64A 489
mercedes frenomano 732 4A6
mercedes neumaticos 642 488
mercedes climatizador 6A3 4D4
mercedes volante 622 484
mercedes estacionamiento 78A 4B1
mercedes radar 65A 48B
mercedes puertaizq 703 4E0
mercedes puertader 70B 4E1
mercedes faroizq 76A 4AD
mercedes faroder 772 4AE
mercedes radio 652 48A
mercedes telematica 60B 58B''')]
for ch,fu,n,t in DEL_CHASIS:
    re.compile(ch.lstrip('!'))
    for l in t.split('\n'):
        # el chasis va adelante, al lado de la marca: si la tabla queda cortada, el renglón se pierde entero y nunca pasa a valer para todos
        if l: q=l.split(); filas.append('\t'.join([q[0]+' '+ch]+q[1:]+['dudoso',str(n),'0',fu,'0.41']))
cab='# McKay CarScan - en qué dirección contesta cada computadora del auto, por marca. Armado con herramientas/modulos/armar_modulos.py (no editar a mano).\n# Solo se usan para LEER. autos_obdb y autos_opendbc: en cuántos modelos y años de autos reales grabados contestó ahí. Fuentes: fuentes.tsv.\n# Si al lado de la marca hay un chasis, vale nada más que para los que empiezan así. Con «!», en ese modelo no vale ninguna otra de la marca (solo las que fija la norma).\n# familia [chasis]\ttipo\tpide\tcontesta\tcerteza\tautos_obdb\tautos_opendbc\tfuentes\tdesde qué versión\n'
def esc(n,t): open(os.path.join(R,n),'wb').write(t.encode('utf-8-sig'))
esc('app/datos/computadoras.tsv',cab+'\n'.join(filas)+'\n')

# ---- 3. Kilómetros ----------------------------------------------------------------------------------------
# familia, lugar, pide, contesta, pedido, desde (byte), largo (bytes), orden, multiplica, divide, unidad, falsos, nota
#   unidad: km = siempre km · tablero = la que use el tablero (millas en autos de Estados Unidos) · byte = lo dice el primer byte (1 km, 2 millas)
#   largo "2:3" = según cuántos bytes lleguen (con 2 bytes viene en decenas de km)
K=[
 ('ford','motor','7E0','7E8','22DD01',0,'3','normal',1,1,'km','',''),
 ('ford','motor','7E0','7E8','22F4A6',0,'4','normal',1,10,'km','',''),
 ('ford','caja','7E1','7E9','22DD01',0,'3','normal',1,1,'km','',''),
 ('ford','frenos','760','768','22DD01',0,'3','normal',1,1,'km','',''),
 ('ford','direccion','730','738','22DD01',0,'3','normal',1,1,'km','',''),
 ('ford','carroceria','726','72E','22DD01',0,'3','normal',1,1,'km','',''),
 ('ford','tablero','720','728','22404C',0,'3','normal',1,10,'km','',''),
 ('toyota','motor','700','708','220103',1,'3','normal',1,1,'byte','',''),
 ('toyota','motor','7E0','7E8','2128',0,'3','normal',1,1,'km','',''),
 ('toyota','caja','701','709','220103',1,'3','normal',1,1,'byte','',''),
 ('toyota','hibrido','7D2','7DA','220103',1,'3','normal',1,1,'byte','','Solo híbridos'),
 ('toyota','bateriahibrida','747','74F','220103',1,'3','normal',1,1,'byte','','Solo híbridos'),
 ('vw','motor','7E0','7E8','2210E0',0,'4','normal',1,1,'km','',''),
 ('vw','motor','7E0','7E8','22295A',0,'3','normal',1,1,'km','',''),
 ('vw','motor','7E0','7E8','2216A9',0,'4','normal',1,1,'km','',''),
 ('vw','caja','7E1','7E9','22101A',0,'3','reves',1,1,'km','',''),
 ('vw','tablero','714','77E','2222B8',0,'4','normal',1,1000,'km','',''),
 ('vw','tablero','714','77E','222203',0,'2:3','normal',1,1,'km','',''),
 ('vw','ultimouso','713','77D','22180E',1,'3','normal',1,1,'km','200000','Km que tenía el auto la última vez que los frenos se secaron solos: no puede ser más que lo que marca el tablero'),
 ('honda','motor','18DA10F1','18DAF110','222660',43,'3','normal',1,1,'km','',''),
 ('honda','motor','18DA0EF1','18DAF10E','222660',43,'3','normal',1,1,'km','',''),
 ('honda','tablero','18DA60F1','18DAF160','227022',6,'3','normal',1,1,'tablero','',''),
 ('nissan','tablero','743','763','220E01',0,'3','normal',1,1,'tablero','',''),
 ('renault','tablero','743','763','220207',0,'3','normal',1,1,'km','',''),
 # En 75 de 92 computadoras de la base de Renault son 28 bits: los 4 de más arriba son otra cosa
 ('renault','frenos','740','760','224B06',0,'4','normal28',1,100,'km','',''),
 ('psa','motor','6A8','688','22D49C',0,'4','normal',1,1,'km','',''),
 ('psa','caja','6A9','689','22D802',0,'3','normal',1,1,'km','',''),
 ('bmw','tablero','6F1:60','660:F1','22D10D',4,'4/8','normal',1,1,'km','',''),
 ('bmw','carroceria','6F1:40','640:F1','221700',0,'4','normal',1,1,'km','',''),
 ('bmw','caja','6F1:18','618:F1','22DA23',0,'4','normal',8,1,'km','1000000','La cuenta de a 8 km'),
 ('bmw','motor','6F1:12','612:F1','22558E',0,'4','normal',1,1,'km','','Puede ser el contador de la bomba de combustible: si la cambiaron, da menos'),
 ('hyundai','tablero','7C6','7CE','22B002',6,'3','normal',1,1,'tablero','',''),
 ('fiat','motor','7E0','7E8','22043B',0,'2','normal',13.183746,1,'km','','La cuenta de a 13 km'),
 ('subaru','motor','7E0','7E8','2210E5',0,'2','normal',2,1,'km','131070','La cuenta de a 2 km'),
 ('mitsubishi','tablero','6A0','514','21AD',0,'3','reves',1,1,'km','',''),
 ('mitsubishi','frenos','784','785','2154',3,'2','normal',256,10,'km','','La cuenta de a 26 km'),
 ('mg','tablero','710','718','22B921',0,'3/6','normal',1,1,'km','',''),
 ('mg','motor','760','768','22B101',0,'3','normal',1,1,'km','',''),
 ('nissan','tablero','743','763','2101',7,'3','normal',1,1,'tablero','',''),
 ('mercedes','tablero','60A','481','220001',0,'3','normal',1,1,'km','',''),
 ('gm','carroceria','14DA1AF1','142AF11A','22448F',0,'4','normal',1,64,'km','4194304','Camionetas y autos grandes desde 2021'),
 ('ford','tablero','720','728','226180',0,'3','normal',1,10,'km','',''),
 ('renault','motor','7E0','7E8','222006',0,'3','normal',1,1,'km','',''),
 # Desde la 0.40. Todos se compararon con los otros km del mismo modelo y año: dieron lo mismo
 ('vw','motor','7E0','7E8','221160',0,'4','normal',1,1000,'km','',''),
 ('vw','caja','7E1','7E9','22103D',0,'3','normal',1,1,'km','','Audi grandes'),
 ('mazda','motor','7E0','7E8','22DD01',0,'3','normal',1,1,'km','',''),
 ('mazda','motor','7E0','7E8','22F4A6',0,'4','normal',1,10,'km','',''),
 ('mazda','tablero','720','728','22DD01',0,'3','normal',1,1,'km','',''),
 ('mazda','carroceria','726','72E','22DD01',0,'3','normal',1,1,'km','',''),
 ('mazda','caja','7E1','7E9','22DD01',0,'3','normal',1,1,'km','',''),
 ('mazda','frenos','760','768','22DD01',0,'3','normal',1,1,'km','',''),
 ('landrover','motor','7E0','7E8','22DD01',0,'3','normal',1,1,'km','',''),
 ('landrover','caja','7E1','7E9','22DD01',0,'3','normal',1,1,'km','',''),
 ('landrover','bateriahibrida','7E4','7EC','22DD01',0,'3','normal',1,1,'km','','Solo híbridos'),
 # Volvo: en los más viejos el motor contesta cuatro lugares y no se sabe en qué medida, así que solo vale si son tres justos
 ('volvo','tablero','720','728','22DD01',0,'3/3','normal',1,1,'km','',''),
 ('volvo','carroceria','726','72E','22DD01',0,'3/3','normal',1,1,'km','',''),
 ('volvo','frenos','760','768','22DD01',0,'3/3','normal',1,1,'km','',''),
 ('volvo','direccion','730','738','22DD01',0,'3/3','normal',1,1,'km','',''),
 ('volvo','frenomano','756','75E','22DD01',0,'3/3','normal',1,1,'km','',''),
 ('volvo','estacionamiento','736','73E','22DD01',0,'3/3','normal',1,1,'km','',''),
 ('volvo','tablero','1DD01801','1F002E80','2261BB',0,'3/3','normal',1,1,'km','',''),
 ('volvo','caja','1DD01632','1EC64E80','22DD01',0,'3/3','normal',1,1,'km','',''),
 ('volvo','traccion','1DD01638','1EC70E80','22DD01',0,'3/3','normal',1,1,'km','16777215',''),
 ('volvo','ultimoservice','1DD01801','1F002E80','22D906',0,'3/9','normal',1,1,'km','','Km que tenía el auto en el último service que le anotaron: no puede ser más que lo que marca el tablero'),
 ('toyota','hibrido','7D2','7DA','221FA6',0,'4','normal',1,10,'km','','Solo híbridos'),
 ('toyota','traccion','7B1','7B9','220103',1,'3','normal',1,1,'byte','',''),
 ('subaru','motor','7A2','7AA','2210E5',0,'2','normal',2,1,'km','131070','La cuenta de a 2 km'),
 ('gm','carroceria','18DA40F1','18DAF140','22448F',0,'4','normal',1,64,'km','4194304',''),
 ('mitsubishi','tablero','743','763','220E01',0,'3','normal',1,1,'tablero','',''),
]
# Los que tienen menos de tres autos reales, o ninguno grabado en OBDb: con qué se respaldan. La app los pregunta igual y avisa que falta confirmarlos
E={
 ('ford','226180'):('dudoso','obdb','Focus 2006 y 2011'),
 ('mg','22B101'):('dudoso','obdb',''),('mitsubishi','2154'):('probable','obdb',''),
 ('mercedes','220001'):('probable','obdb',''),('gm','22448F'):('probable','obdb',''),
 # Sandero 2016 (OBDb) y Mercedes B 180 CDI con motor Renault (w246-b180cdi-obd); figura en todos los motores con CAN de la base de computadoras de Renault
 ('renault','222006'):('probable','obdb ecudocs b180cdi','Clase B 180 CDI:2013'),
}
# Los mismos, cuando el pedido se repite en varias computadoras de la marca: por dirección
ED={
 # Un V60: seis computadoras dieron lo mismo, y la dirección (que alguna vez se cambió) otro número
 **{('volvo',x):('dudoso','obdb','') for x in ('720','726','760','730','756','736')},
 ('mitsubishi','743'):('dudoso','obdb',''),
 ('volvo','ultimoservice'):('dudoso','obdb',''),
}
# Los que no están en OBDb. Van con la misma forma, más la certeza, los autos donde se vio y las fuentes
X=[
 # El tablero de Ford, con el mismo pedido que las demás: lo contestaron siete años de Fiesta (OBDb, 720.728.22DD01.yaml; está la respuesta, sin el número calculado) y una Ranger 2013 leída con la app
 (('ford','tablero','720','728','22DD01',0,'3','normal',1,1,'km','',''),'probable','Fiesta:2011,2013,2014,2015,2016,2017,2019;Ranger:2013','obdb lecturas'),
 # Las puertas de Ford: una Ranger 2013 leída con la app dio el mismo número que el tablero, el motor y la carrocería
 (('ford','puertas','740','748','22DD01',0,'3','normal',1,1,'km','','Se vio en un solo auto'),'dudoso','Ranger:2013','lecturas'),
 # Fiat con el motor por la línea vieja. Dos motores Bosch contestaron así (fiatforum, hilo 127308); Multiecuscan le lee los km al de un Palio 1.4 2010
 (('fiat','motor','8110F1','10','2103',0,'3','normal',1,10,'km','','En otros Fiat este número no coincidía con el tablero aunque nadie lo hubiera tocado: sirve si marca bastante más'),'dudoso','Fiat con motor Bosch ME7','fiatforum multiecuscan'),
 # El tablero de los Fiat con el motor en la línea vieja, por la red de 50 (contactos 6 y 14). Palio 2017 leído con la app: 156.666, igual que lo que mostraba. Es el mismo pedido que da PSA-RE para el Ducato (FIAT.full/CMB/CLUSTER_CAN_FIAT)
 (('fiat','tablero','7B0:85','7C3:F1','2121',0,'3','normal',1,1,'km','',''),'probable','Palio:2017','lecturas psa-re'),
 # Fiat con números largos (Cronos, Argo, Strada, Toro, Mobi): OBDb lo tiene para probar, sin ninguna respuesta grabada
 (('fiat','motor','18DA10F1','18DAF110','222001',0,'3','normal',1,10,'km','',''),'dudoso','','obdb'),
 (('fiat','tablero','18DA60F1','18DAF160','222001',0,'3','normal',1,10,'km','',''),'dudoso','','obdb'),
 # Renault (base de computadoras de Renault, ecudocs.com). 222006 está en todos los motores que hablan por CAN; el de números largos contestó en un Sandero 2025
 (('renault','motor','18DA15F1','18DAF115','222006',0,'3','normal',1,1,'km','',''),'dudoso','Sandero:2025','ecudocs obdb'),
 (('renault','motor','7E0','7E8','222C4E',0,'3','normal',1,1,'km','','Motores diésel'),'dudoso','','ecudocs'),
 # Los Mercedes chicos diésel llevan motor Renault: a un B 180 CDI le subió 1,01 por cada km andado (w246-b180cdi-obd)
 (('mercedes','motor','7E0','7E8','222006',0,'3','normal',1,1,'km','','Solo en los diésel chicos, que llevan motor Renault (B 180 CDI y parecidos)'),'dudoso','Clase B 180 CDI:2013','b180cdi ecudocs'),
 # Fluence, Mégane III y Laguna III: tablero 220205 o 220206 (en otros es un dato de un solo byte: no se confunde) y ABS 2105
 (('renault','frenos','740','760','2105',0,'4','normal28',1,100,'km','',''),'dudoso','','ecudocs'),
 (('renault','tablero','743','763','220205',0,'3','normal',1,1,'km','',''),'dudoso','','ecudocs'),
 (('renault','tablero','743','763','220206',0,'3','normal',1,1,'km','',''),'dudoso','','ecudocs'),
]
def calc(k,resp):
    _,_,pide,cont,ped,desde,largo,orden,mul,div,uni,_,_=k
    b=bytearray(); tot=None
    for i,l in enumerate(resp.split('\n')):
        l=re.sub(r'\s','',l)
        if not l: continue
        cc=cont.split(':')[0]; cb=cc if cc and l.startswith(cc) else (l[:8] if l.startswith('18DA') else l[:3])
        h=l[len(cb):]
        if ':' in cont: h=h[2:]            # el primer byte dice para quién es
        if len(h)%2 or not re.fullmatch('[0-9A-Fa-f]+',h) or not h: return None
        d=bytes.fromhex(h); t=d[0]>>4
        if t==0: b+=d[1:1+(d[0]&15)]; tot=len(b)
        elif t==1: tot=(d[0]&15)<<8|d[1]; b+=d[2:]
        elif t==2: b+=d[1:]
    b=bytes(b[:tot]) if tot else bytes(b); cab=bytes.fromhex(ped); cab=bytes([cab[0]+0x40])+cab[1:]
    if not b.startswith(cab): return None
    d=b[len(cab):]; largo,_,todo=largo.partition('/'); n=int(largo.split(':')[-1]); m=mul
    if todo and len(d)!=int(todo): return None        # la respuesta trae más cosas y se sabe cuántas
    if ':' in largo and len(d)==2: n=2; m=10
    x=d[desde:desde+n]
    if len(x)<n: return None
    # Con un lugar de más (VW y Renault desde 2020), OBDb toma solo los primeros: un A4 2022 daba 523 km. La app usa el número entero
    entero=d if desde==0 and len(d)==n+1 else x
    N=lambda b:(int.from_bytes(b,'little' if orden=='reves' else 'big')&(0xFFFFFFF if orden=='normal28' else -1))*m/div
    if k[:1]==('renault',) and ped=='220207' and len(d)==3 and d[2]==0 and N(x)>500000: v=d[1]*256+d[0]; return v,d,v      # el Dacia Spring los da al revés (ver DatoKm.Leer)
    return N(x),d,N(entero)
def conf_de(x):
    r=collections.defaultdict(set)
    for g in x.split(';'):
        if g: a,b=g.rsplit(':',1); r[a]|=set(b.split(','))
    return r
antes={tuple(x[:5]):x for x in tabla('app/datos/kilometros.tsv')}
filas=[]; pruebas=[]; MALOS={}
# Desde qué año vale: antes, el mismo pedido contesta otra cosa (Toyota: motores 2005 a 2009, OBDb Lexus-ES)
DESDE={('toyota','2128'):'2010'}
# A la 4x4 de Toyota, OBDb le lee mal el número (siempre 150). Los bytes vienen como en las otras computadoras de la marca: vale si dan lo mismo que alguna de ellas en el mismo modelo y año
COMPARA={('toyota','7B1')}; otros=collections.defaultdict(list)
for f,m,a,p,c,cmd,sid,v,resp in casos:
    if f=='toyota' and p!='7B1' and v>1000: otros[(m,a)].append(v)
for k in K:
    fam,lugar,pide,cont,ped=k[:5]; ok=mal=0; autos=collections.defaultdict(set); malos=[]
    for f,m,a,p,c,cmd,sid,v,resp in casos:
        if f!=fam or p.split(':')[0]!=pide.split(':')[0] and not (p==pide.replace('18','',1).replace('F1','')) or (':' in p and p!=pide) or cmd!=ped or not resp: continue
        r=calc(k,resp)
        if r is None: continue
        if abs(r[0]-v)<=max(1,.0001*v) or (ped=='22043B' and abs(r[0]-v*1.609344)<=15) or (ped=='221160' and abs(r[0]*1000-v)<2) or ((fam,pide) in COMPARA and any(abs(r[0]-o)<=max(60,.01*o) for o in otros[(m,a)])): ok+=1; autos[m].add(a); pruebas.append((fam,lugar,ped,m,a,re.sub(r'\s*\n\s*',' / ',resp.replace(' ','').strip()),round(v) if r[2]==r[0] and ped not in('22043B','221160') and (fam,pide) not in COMPARA else round(r[2])))
        else: mal+=1; malos.append((m,a,resp[:40],v,r[0]))
    n=sum(len(x) for x in autos.values()); print(fam,lugar,ped,'bien',ok,'distinto',mal,'modelos-año',n,malos[:2]); MALOS[(fam,lugar,pide,ped)]=malos
    e=ED.get((fam,lugar)) or ED.get((fam,pide)) or E.get((fam,ped)); assert n>=3 or e,k
    if e and e[2] and ':' in e[2]:
        for a,b in conf_de(e[2]).items(): autos['X-'+a.replace(' ','-')]|=b
    v=antes.get(tuple(k[:5]))
    if v:
        for a,b in conf_de(v[15]).items():
            ya=[m for m in autos if (m.split('-',1)[1].replace('-',' ') if '-' in m else m)==a]
            autos[ya[0] if ya else 'X-'+a.replace(' ','-')]|=b
    n=sum(len(x) for x in autos.values())
    conf=';'.join(m.split('-',1)[1].replace('-',' ')+':'+','.join(sorted(x)) if '-' in m else m+':'+','.join(sorted(x)) for m,x in sorted(autos.items()))
    filas.append('\t'.join(map(str,list(k)+[e[0] if e else 'probable',n,conf,e[1] if e else 'obdb',DESDE.get((fam,ped),''),(v[18] if len(v)>18 else '') if v else DESDE_VERSION])).rstrip('\t'))
for k,cert,visto,fu in X: v=antes.get(tuple(k[:5])); filas.append('\t'.join(map(str,list(k)+[cert,0,visto,fu,'',(v[18] if len(v)>18 else '') if v else DESDE_VERSION])).rstrip('\t')); print(*k[:5],'sin grabar')
cab='# McKay CarScan - dónde guarda los km cada computadora. Armado con herramientas/modulos/armar_modulos.py (no editar a mano).\n# Origen: OBDb (https://github.com/OBDb). Licencia de ESTE archivo: CC BY-SA 4.0. Cambios: se eligieron los que contestó algún auto real y se unificó el formato.\n# confirmados: modelos y años de autos reales que contestaron así. Fuera de esos, la app lo prueba igual pero lo dice.\n# familia\tlugar\tpide\tcontesta\tpedido\tdesde\tlargo\torden\tmultiplica\tdivide\tunidad\tfalsos\tnota\tcerteza\tautos\tconfirmados\tfuentes\tdesde qué año\tdesde qué versión\n'
esc('app/datos/kilometros.tsv',cab+'\n'.join(filas)+'\n')
vistos=set(); P=[]
for x in tabla('ci/datos/obdb-km.tsv'): vistos.add(tuple(x[:6])); P.append('\t'.join(x))
def limpia(r):                         # una sola respuesta: un mensaje corto, o uno largo con sus pedazos en orden
    l=r.split(' / '); n=8 if l[0][:2] in('18','14') else 3; c=[x[n:] for x in l]
    if any(x[:n]!=l[0][:n] for x in l): return False
    if c[0][:2]=='F1' and l[0][0]=='6' and n==3: c=[x[2:] for x in c]
    return len(l)==1 and c[0][0]=='0' or len(l)>1 and c[0][0]=='1' and [x[:2] for x in c[1:]]==['2%X'%(i%16) for i in range(1,len(l))]
# De cada modelo y año alcanza con dos respuestas de cada lugar: la primera y la última
por=collections.OrderedDict()
for x in pruebas:
    if limpia(x[5]): por.setdefault(x[:5],[]).append(x)
for k,l in por.items():
    if sum(1 for y in vistos if y[:5]==k)>=2: continue
    for x in (l[:1]+l[-1:] if len(l)>1 else l):
        if x[:6] not in vistos: vistos.add(x[:6]); P.append('\t'.join(map(str,x)))
esc('ci/datos/obdb-km.tsv','# Km que contestaron autos reales, para controlar que la app los calcule bien. Origen: OBDb (https://github.com/OBDb), tests/test_cases de cada modelo.\n# Licencia de ESTE archivo: CC BY-SA 4.0. No va dentro de la app.\n# familia\tlugar\tpedido\tmodelo\taño\trespuesta\tkm\n'+'\n'.join(P)+'\n'); print(len(P),'respuestas de prueba')
json.dump({d:[git(d,'%h'),git(d,'%cs')] for d in sorted(os.listdir(B)) if os.path.isdir(os.path.join(B,d,'.git'))},open(os.path.join(B,'versiones.json'),'w'),indent=0)
json.dump([[list(k),v] for k,v in MALOS.items() if v],open(os.path.join(B,'distintos.json'),'w'),ensure_ascii=False)

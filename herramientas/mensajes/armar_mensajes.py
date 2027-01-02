# Arma app/datos/mensajes.tsv: los mensajes que las computadoras del auto se mandan solas por la red y qué quieren decir.
# Uso: python3 armar_mensajes.py <PSA-RE> <opendbc>   (ver LEEME.md). Lee los lugares exactos de esas bases: acá solo se elige y se traduce.
import sys,os,re,yaml
P,D=sys.argv[1:3]; R=os.path.abspath(os.path.join(os.path.dirname(__file__),'..','..'))
CAB='familia red id largo dato bits por mas unidad nada valores grupo certeza visto fuente nombre solo'.split()
F=[]
def fila(**k):
    k=dict({'red':'500','largo':'','por':'1','mas':'0','unidad':'','nada':'','valores':'','grupo':'estado','certeza':'dudoso','visto':'','solo':''},**k)
    F.append('\t'.join(str(k[c]) for c in CAB))

# ---- Peugeot y Citroën (PSA-RE, Apache 2.0) -------------------------------------------------------------
# Los de la generación 2004 (C3, 207, 308, C4...) y los de la 2010 (208, C4 Lounge...) están casi siempre en el mismo lugar: se exige que coincidan
def psa(v,i):
    f=os.path.join(P,'buses',v,'HS.IS',i+'.yml')
    return yaml.safe_load(open(f,encoding='utf-8')) if os.path.exists(f) else None
def motorola(b):                       # "1.7-3.4" (byte.bit, desde 1) -> "7|20@0"
    a,z=(b.split('-')+[b])[:2]; B,x=map(int,a.split('.')); C,y=map(int,z.split('.'))
    n=(C-B)*8+x-y+1; return '%d|%d@0'%((B-1)*8+x,n)
def alcanza(bits):                     # hasta qué byte llega el dato
    p,n=map(int,bits.split('@')[0].split('|')); return p//8+1+max(0,-(-(n-(p%8+1))//8))
VISTO='Peugeot 207 2008'               # captura pública de un auto real por 6 y 14: foro de Arduino, tema 387242
VISTO2='Peugeot 208 2016'              # leído con la app el 25/12/2026: cada uno de EN208 se vio cambiar al hacerlo, o dio lo mismo que el tablero o que la norma. Ver aprendido/
EN207={'2F5','488','612','38D','432','348','412','072','208','30D','592'}
EN208={('412','FUEL_LOW'),('412','BRAKE_PEDAL_SWITCH'),('412','DRIVER_DOOR'),('612','LOW_BEAM_STATE'),('612','HIGH_BEAM_STATE'),('612','LEFT_INDICATOR_REQUEST'),('208','ENGINE_SPEED'),('488','ENGINE_COOLANT_TEMPERATURE'),
       ('348','MIL_LAMP_STEADY_REQUEST'),('348','CMM_CLUTCH_PEDAL_SWITCH'),('50D','BATTERY_VOLTAGE_UC_BRAKE'),('552','ODOMETER'),('572','BELT_BUCKLE_DRIVER'),('572','POWERTRAIN_STATE_CABIN_SIDE')}
vistos=lambda i,s:' y '.join(([VISTO] if i in EN207 else [])+([VISTO2] if (i,s) in EN208 else []))
# id, señal, nombre, grupo, valores ("!" = para avisar), qué valores no dicen nada
S=[
 ('50D','WORN_BRAKE_PADS_INDICATOR','Pastillas de freno','aviso','0=El sensor no avisa desgaste;1=!El sensor dice que están gastadas',''),
 ('50D','BRAKE_FLUID_LEVEL_ALERT','Líquido de freno','aviso','0=Nivel bien;1=!Nivel bajo',''),
 ('50D','ABS_FAULT_LAMP_REQUEST','Luz del ABS','aviso','0=Apagada;1=!El ABS pide prenderla',''),
 ('50D','REAR_LEFT_WHEEL_SPEED_SENSOR_FAULT','Sensor de la rueda trasera izquierda','aviso','0=Bien;1=!Con falla',''),
 ('50D','REAR_RIGHT_WHEEL_SPEED_SENSOR_FAULT','Sensor de la rueda trasera derecha','aviso','0=Bien;1=!Con falla',''),
 ('34D','ASR_ESP_FAULT_LAMP_REQUEST','Luz del control de estabilidad','aviso','0=Apagada;1=!Pide prenderla',''),
 # La luz de falla va en el 348: el bit del 488 dijo «prendida» todo el tiempo en el 208, sin ninguna falla. Y el aire que entra del 488 quedó clavado en 20 °C con 36 °C de verdad
 ('348','ENGINE_DEGRADED_MODE','Modo de emergencia del motor','aviso','0=No;1=!Limita la potencia;2=!Limita la potencia;3=!Está puesto',''),
 ('348','MIL_LAMP_STEADY_REQUEST','Luz de falla del motor','estado','0=Apagada;1=Prendida (antes de arrancar es normal)',''),
 ('488','COOLANT_TEMPERATURE_ALERT','Aviso de temperatura del motor','aviso','0=Sin aviso;1=!Temperatura alta',''),
 ('588','OIL_PRESSURE_ALERT_LAMP','Aviso de presión de aceite','aviso','0=Sin aviso;1=!Presión baja (con el motor apagado es normal)',''),
 ('412','FUEL_GAUGE_DIAGNOSTIC','Medidor de nafta','aviso','0=No avisa nada;1=!Da un valor que no sirve;2=!En corto;3=!Cable cortado',''),
 ('4C8','CRASH_DETECTED_SINCE_LAST_POWER_UP','Choque desde que se puso el contacto','aviso','0=No;1=!Sí',''),
 ('612','FUEL_LEVEL','Combustible en el tanque','estado','','255'),
 ('412','FUEL_LOW','Reserva de combustible','estado','0=No;1=Sí',''),
 ('592','BATTERY_STATE_OF_CHARGE','Carga de la batería','estado','','255,254,0'),
 ('592','BATTERY_TEMPERATURE','Temperatura de la batería','estado','','255,254,0'),
 ('488','ENGINE_COOLANT_TEMPERATURE','Temperatura del refrigerante','estado','','255,0'),
 ('488','ENGINE_OIL_TEMPERATURE','Temperatura del aceite','estado','','255,0'),
 ('489','GEARBOX_OIL_TEMPERATURE','Temperatura del aceite de la caja automática','estado','','255,0'),
 ('412','PARKING_BRAKE_SWITCH','Freno de mano','estado','0=Suelto;1=Puesto',''),
 ('412','BRAKE_PEDAL_SWITCH','Pedal de freno','estado','0=Suelto;1=Pisado',''),
 ('348','CMM_CLUTCH_PEDAL_SWITCH','Pedal de embrague','estado','0=Suelto;1=Pisado',''),
 ('412','REVERSE_GEAR_MANUAL_GEARBOX','Marcha atrás','estado','0=No;1=Puesta',''),
 ('412','7.3','Puerta del conductor','estado','0=Cerrada;1=Abierta',''),
 ('412','7.4','Puerta del acompañante','estado','0=Cerrada;1=Abierta',''),
 ('412','7.5','Puerta trasera izquierda','estado','0=Cerrada;1=Abierta',''),
 ('412','7.6','Puerta trasera derecha','estado','0=Cerrada;1=Abierta',''),
 ('412','7.7','Baúl','estado','0=Cerrado;1=Abierto',''),
 ('612','LOW_BEAM_STATE','Luces bajas','estado','0=Apagadas;1=Prendidas',''),
 ('612','HIGH_BEAM_STATE','Luces altas','estado','0=Apagadas;1=Prendidas',''),
 ('612','LEFT_INDICATOR_REQUEST','Giro izquierdo','estado','0=Apagado;1=Prendido',''),
 ('612','RIGHT_INDICATOR_REQUEST','Giro derecho','estado','0=Apagado;1=Prendido',''),
 ('50D','BATTERY_VOLTAGE_UC_BRAKE','Batería, medida por el ABS','estado','','255,0'),
 ('208','ENGINE_SPEED','Vueltas del motor','vivo','','65535'),
 ('38D','VEHICLE_SPEED_WHEEL_SENSORS','Velocidad (la del ABS)','vivo','','65535'),
 ('30D','FRONT_LEFT_WHEEL_SPEED_UNFILTERED','Rueda delantera izquierda','vivo','','65535'),
 ('30D','FRONT_RIGHT_WHEEL_SPEED_UNFILTERED','Rueda delantera derecha','vivo','','65535'),
 ('30D','REAR_LEFT_WHEEL_SPEED_UNFILTERED','Rueda trasera izquierda','vivo','','65535'),
 ('30D','REAR_RIGHT_WHEEL_SPEED_UNFILTERED','Rueda trasera derecha','vivo','','65535'),
 ('305','STEERING_WHEEL_ANGLE','Giro del volante','vivo','','32767'),
]
UN={'V':'V','°C':'°C','L':'L','%':'%','rpm':'rpm','km/h':'km/h','°':'°',None:''}
PUERTAS={'7.3':'DRIVER_DOOR','7.4':'PASSENGER_DOOR','7.5':'REAR_LEFT_DOOR','7.6':'REAR_RIGHT_DOOR','7.7':'TRUNK_STATE'}
for i,s,nom,gr,val,nada in S:
    a=psa('AEE2004.ev',i) or psa('AEE2004.full',i); b=psa('AEE2010.full',i); assert a and b,(i,s)
    if s in PUERTAS:
        x=a['signals'][PUERTAS[s]]; assert str(x['bits'])==s,(i,s)          # en la 2010 es un solo dato de 5 bits: 1 conductor, 2 acompañante, 4 y 8 atrás, 16 baúl
        y=b['signals']['DOORS_STATUS']; assert y['bits']=='7.7-7.3' and 'Driver' in y['values'][1]['en'] and 'Passenger' in y['values'][2]['en'] and 'Rear left' in y['values'][4]['en'] and 'Trunk' in y['values'][16]['en']
        clave=PUERTAS[s]
    else:
        x=a['signals'][s]; y=b['signals'][s]; clave=s
        g=lambda z:(str(z['bits']),z.get('type'),z.get('factor'),z.get('offset'),z.get('units')); assert g(x)==g(y),(i,s,g(x),g(y))
    bits=motorola(str(x['bits'])); assert x.get('type')!='sint' or bits.endswith('@0')
    fila(familia='psa',id=i,largo='%d:8'%alcanza(bits),dato=clave.lower(),bits=bits+('-' if x.get('type')=='sint' else ''),por=x.get('factor') or 1,mas=x.get('offset') or 0,unidad=UN[x.get('units')],nada=nada,valores=val,grupo=gr,
         certeza='probable' if vistos(i,clave) else 'dudoso',visto=vistos(i,clave),fuente='psa-re',nombre=nom)
# Los que solo están en una de las dos generaciones. El 552 de la 2004 (5 bytes) es un reloj: el de los km tiene 8
def una(v,i,s,nom,gr,val='',nada='',largo='8',cert='dudoso'):
    otra=psa('AEE2010.full' if '2004' in v else 'AEE2004.full',i); solo='' if otra and s in otra['signals'] else v[3:7]
    x=psa(v,i)['signals'][s]; fila(familia='psa',id=i,largo=largo,dato=s.lower(),bits=motorola(str(x['bits'])),por=x.get('factor') or 1,mas=x.get('offset') or 0,unidad={'km':'km'}.get(x.get('units'),UN.get(x.get('units'),'')),nada=nada,valores=val,grupo=gr,certeza='probable' if (i,s) in EN208 else cert,visto=VISTO2 if (i,s) in EN208 else '',fuente='psa-re',nombre=nom,solo=solo)
una('AEE2010.full','552','ODOMETER','Km que manda la computadora de carrocería','km',nada='16777215,16777214')
una('AEE2010.full','572','BELT_BUCKLE_DRIVER','Cinturón del conductor','estado','1=Desabrochado;2=Abrochado','','1:8')
una('AEE2010.full','572','POWERTRAIN_STATE_CABIN_SIDE','Motor','estado','0=Apagado;1=Arrancando;2=En marcha;3=Parado por el Start-Stop','','1:8')
una('AEE2010.full','5B2','OUTSIDE_AIR_TEMPERATURE','Temperatura de afuera','estado',nada='255,0',largo='2:8')
# Cada computadora avisa sola si tiene fallas guardadas: 0 es que no. En el 208 las cuatro dijeron 0. Un C3 1.6 con una falla en el motor mandó 1 en el 788, con 7 bytes
for i,q,l in (('788','el motor','7:8'),('78D','el ABS','7:8'),('792','la carrocería','7:8'),('795','la dirección','6'),('789','la caja automática','8')):
    una('AEE2010.full',i,'DIAGNOSTIC_MEMORY_STATE','Fallas guardadas en '+q,'estado','0=Dice que no tiene;*=Dice que tiene alguna',largo=l)
una('AEE2010.full','54E','TOTAL_MILEAGE','Km que manda la computadora de carrocería','km',nada='16777215')
# La luz de la dirección asistida está en otro lugar en cada generación, y las luces quemadas las avisa solo la 2010
una('AEE2004.full','495','EPS_WARNING_LAMP_STATE','Luz de la dirección','aviso','0=Apagada;1=!Pide prender la roja;2=!Pide prender la naranja;3=!Pide prenderla',largo='2:8')
una('AEE2010.full','495','EPS_WARNING_LAMP_STATE_2','Luz de la dirección','aviso','0=Apagada;1=!Pide prender la roja;2=!Pide prender la naranja',largo='2:8')
for s,q in (('LOW_BEAM_LEFT_FAULT','Luz baja izquierda'),('LOW_BEAM_RIGHT_FAULT','Luz baja derecha'),('HIGH_BEAM_LEFT_FAULT','Luz alta izquierda'),('HIGH_BEAM_RIGHT_FAULT','Luz alta derecha')):
    una('AEE2010.full','612',s,q,'aviso','0=Bien;1=!Con falla',largo='3:8')
una('AEE2004.ev','5B2','SERVICE_DUE','Service','aviso','0=No está vencido;1=!Vencido')

# ---- Fiat, línea de 50 kbps (toufik97/punto-188-bcan, MIT: un Punto 1.2 8v, controlado contra el escáner) ----------
V='Fiat Punto 188 1.2'
f=lambda **k:fila(familia='fiat',red='50',certeza='dudoso',visto=V,fuente='punto-188-bcan',**k)
f(id='0DD',largo=7,dato='rpm',bits='55|8@0',por=32,unidad='rpm',grupo='vivo',nombre='Vueltas del motor')
f(id='0DD',largo=7,dato='refrigerante',bits='23|8@0',mas=-40,unidad='°C',nada='255,0',nombre='Temperatura del refrigerante')
f(id='0DD',largo=7,dato='luz_bateria',bits='7|1@0',valores='0=Apagada;1=Prendida (con el motor apagado es normal)',nombre='Luz de la batería')
f(id='0DD',largo=7,dato='luz_aceite',bits='12|1@0',valores='0=Apagada;1=Prendida (con el motor apagado es normal)',nombre='Luz de presión de aceite')
f(id='0E5',largo=4,dato='velocidad',bits='7|16@0',por=0.1,unidad='km/h',nada='65535',grupo='vivo',nombre='Velocidad')
f(id='0F0',largo=8,dato='driver_door',bits='10|1@0',valores='0=Cerrada;1=Abierta',nombre='Puerta del conductor')
f(id='0F0',largo=8,dato='passenger_door',bits='11|1@0',valores='0=Cerrada;1=Abierta',nombre='Puerta del acompañante')
f(id='0F0',largo=8,dato='rear_left_door',bits='12|1@0',valores='0=Cerrada;1=Abierta',nombre='Puerta trasera izquierda')
f(id='0F0',largo=8,dato='rear_right_door',bits='13|1@0',valores='0=Cerrada;1=Abierta',nombre='Puerta trasera derecha')
f(id='0F0',largo=8,dato='trunk_state',bits='14|1@0',valores='0=Cerrado;1=Abierto',nombre='Baúl')
f(id='0F0',largo=8,dato='parking_brake_switch',bits='5|1@0',valores='0=Suelto;1=Puesto',nombre='Freno de mano')
f(id='0F0',largo=8,dato='combustible',bits='47|8@0',unidad='%',nada='255,0',nombre='Combustible en el tanque (aproximado)')
f(id='0F0',largo=8,dato='llave',bits='49|1@0',grupo='aviso',valores='0=Reconoce la llave;1=!No reconoce la llave',nombre='Inmovilizador')
f(id='0CF',largo=6,dato='brake_pedal_switch',bits='7|1@0',valores='0=Suelto;1=Pisado',nombre='Pedal de freno')
f(id='0CF',largo=6,dato='low_beam_state',bits='11|1@0',valores='0=Apagadas;1=Prendidas',nombre='Luces bajas')
f(id='0CF',largo=6,dato='high_beam_state',bits='12|1@0',valores='0=Apagadas;1=Prendidas',nombre='Luces altas')
f(id='0CF',largo=6,dato='left_indicator_request',bits='22|1@0',valores='0=Apagado;1=Prendido',nombre='Giro izquierdo')
f(id='0CF',largo=6,dato='right_indicator_request',bits='21|1@0',valores='0=Apagado;1=Prendido',nombre='Giro derecho')
# ---- Fiat Palio 2017 (326), Ducato X250 y Stilo: el mismo mapa, por 6 y 14 (danderik88/fiat-ducato-x250-wican, MIT) ----------
# «P»: se vio en un Palio leído con la app el 25/12/2026, y cambió al hacerlo o dio lo mismo que el tablero o que la norma (el giro derecho y el cinturón, el 26/12). «D»: solo en el Ducato
P2='Fiat Palio 2017 y Ducato 2009'; D2='Fiat Ducato 2009'
g=lambda c,**k:fila(familia='fiat',red='50',largo='8' if 'largo' not in k else k.pop('largo'),certeza='probable' if c=='P' else 'dudoso',visto=P2 if c=='P' else D2,fuente='ducato-x250',**k)
g('P',id='603',dato='km',bits='11|20@0',unidad='km',nada='1048575,0',grupo='km',nombre='Km que manda el tablero')
g('D',id='603',dato='autonomia',bits='34|11@0',unidad='km',nada='2047',nombre='Cuánto más puede andar, según el tablero')
g('P',id='180',largo=6,dato='brake_pedal_switch',bits='7|1@0',valores='0=Suelto;1=Pisado',nombre='Pedal de freno')
g('P',id='180',largo=6,dato='luces_posicion',bits='13|1@0',valores='0=Apagadas;1=Prendidas',nombre='Luces de posición')
g('P',id='180',largo=6,dato='low_beam_state',bits='11|1@0',valores='0=Apagadas;1=Prendidas',nombre='Luces bajas')
g('P',id='180',largo=6,dato='high_beam_state',bits='12|1@0',valores='0=Apagadas;1=Prendidas',nombre='Luces altas')
g('P',id='180',largo=6,dato='left_indicator_request',bits='22|1@0',valores='0=Apagado;1=Prendido',nombre='Giro izquierdo')
g('P',id='180',largo=6,dato='right_indicator_request',bits='21|1@0',valores='0=Apagado;1=Prendido',nombre='Giro derecho')
g('P',id='380',dato='parking_brake_switch',bits='5|1@0',valores='0=Suelto;1=Puesto',nombre='Freno de mano')
g('P',id='380',dato='driver_door',bits='10|1@0',valores='0=Cerrada;1=Abierta',nombre='Puerta del conductor')
# Las otras puertas, el giro derecho y el cinturón: Palio 2017 con la app, abriendo y tocando cada cosa (26/12/2026)
palio=lambda **k:fila(familia='fiat',red='50',largo='8' if 'largo' not in k else k.pop('largo'),certeza='probable',visto='Fiat Palio 2017',fuente='lecturas',**k)
palio(id='380',dato='passenger_door',bits='11|1@0',valores='0=Cerrada;1=Abierta',nombre='Puerta del acompañante')
palio(id='380',dato='rear_left_door',bits='12|1@0',valores='0=Cerrada;1=Abierta',nombre='Puerta trasera izquierda')
# La derecha no se probó: el Punto 188 las tiene en el mismo orden
fila(familia='fiat',red='50',largo='8',certeza='dudoso',visto='Fiat Punto 188',fuente='punto-188-bcan',id='380',dato='rear_right_door',bits='13|1@0',valores='0=Cerrada;1=Abierta',nombre='Puerta trasera derecha')
palio(id='380',dato='trunk_state',bits='14|1@0',valores='0=Cerrado;1=Abierto',nombre='Baúl')
g('D',id='380',dato='reverse_gear_manual_gearbox',bits='18|1@0',valores='0=No;1=Puesta',nombre='Marcha atrás')
g('D',id='380',dato='fuel_low',bits='33|1@0',valores='0=No;1=Sí',nombre='Reserva de combustible')
# En el Ducato son litros: con el tanque lleno, de 90, da 91 (danderik88). En el Palio no se sabe. A favor del porcentaje: dio 20 con la aguja en 1/4, y PSA-RE da en % el de la carrocería, que decía 21.
# A favor de los litros: lo que dice que puede andar (181 km con 26 y 127 km con 20) da unos 15 litros cada 100, parecido a lo que muestra; si fuera % daría la mitad. Se sabe llenando el tanque: 48 o 100
g('D',id='380',dato='combustible',bits='47|8@0',nada='255,0',nombre='Combustible en el tanque (falta saber si son litros o porcentaje)')
g('P',id='39A',dato='belt_buckle_driver',bits='16|1@0',valores='0=Abrochado;1=Desabrochado',nombre='Cinturón del conductor')
g('P',id='3E0',largo=4,dato='voltaje',bits='15|8@0',por=0.16,unidad='V',nada='255,0',nombre='Batería, medida por la carrocería')
g('P',id='281',dato='refrigerante',bits='31|8@0',mas=-40,unidad='°C',nada='255,0',nombre='Temperatura del refrigerante')
g('P',id='281',dato='rpm',bits='40|16@1',por=0.125,unidad='rpm',nada='65535',grupo='vivo',nombre='Vueltas del motor')
g('D',id='286',dato='velocidad',bits='23|16@0',por=0.0625,unidad='km/h',nada='65535',grupo='vivo',nombre='Velocidad')
g('D',id='643',dato='viaje_km',bits='47|20@0',por=0.1,unidad='km',nada='1048575',nombre='Computadora de viaje: km')
g('D',id='643',dato='viaje_velocidad',bits='23|8@0',unidad='km/h',nada='255',nombre='Computadora de viaje: velocidad promedio')
# El 500 eléctrico y los Fiat con números largos mandan los km en la línea de 50 kbps (OVMS, MIT)
fila(familia='fiat',red='50x',id='0C014003',largo='4:8',dato='km',bits='11|20@0',unidad='km',nada='1048575',grupo='km',visto='Fiat 500 eléctrico',fuente='ovms',nombre='Km que manda el tablero')

# ---- Km que otras marcas mandan solos por 6 y 14 ----------------------------------------------------------
def dbc(arch,num,senal):
    dentro=False
    for l in open(os.path.join(D,'opendbc','dbc',arch),encoding='utf-8',errors='replace'):
        m=re.match(r'BO_ (\d+) (\w+)\s*: (\d+)',l)
        if m: dentro=int(m[1])&0x1fffffff==num; largo=m[3]; continue
        m=re.match(r'\s+SG_ (\w+) ?: (\d+\|\d+@[01])([+-]) \(([^,]+),([^)]+)\)',l)
        if dentro and m and m[1]==senal: return m[2],float(m[4]),largo
    raise SystemExit('no está: %s %X %s'%(arch,num,senal))
def km(fam,num,bits,por,visto,fuente,cert,nada='',largo='8',nom='Km que manda el tablero',red='500'):
    fila(familia=fam,red=red,id='%03X'%num,largo=largo,dato='km',bits=bits,por=('%g'%por if por>=.01 and round(por,4)==por else repr(por)),unidad='km',nada=nada,grupo='km',certeza=cert,visto=visto,fuente=fuente,nombre=nom)
# Renault: Mégane III 2010 leído por el enchufe (spanceac/car-reminder) y Fluence y Zoe eléctricos (CanZE, OVMS)
km('renault',0x5D7,'23|28@0',.01,'Mégane III 2010, Fluence eléctrico, Zoe','car-reminder ovms','probable','268435455')
km('renault',0x5C5,'15|24@0',1,'Kangoo eléctrica','ovms','dudoso','16777215')
# Nissan: Leaf (leaf-obd, con la respuesta y la cuenta) y 370Z 2010 (Knio/carhack: 19.612 y después 19.617)
km('nissan',0x5C5,'15|24@0',1,'Leaf, 370Z 2010','leaf-obd ovms','probable','16777215')
b,x,l=dbc('generator/toyota/_toyota_2017.dbc',0x611,'ODOMETER'); km('toyota',0x611,b,x,'Camry 2010 y otro Toyota, por el enchufe','opendbc','probable','4294967295',l)
km('gm',0x120,'7|32@0',1/64,'Chevrolet Volt, Bolt y Opel Ampera','ovms','dudoso','4294967295','4:8','Km que manda la computadora de carrocería')
b,x,l=dbc('generator/honda/_honda_common.dbc',0x516,'ODOMETER'); km('honda',0x516,b,x,'','opendbc','dudoso','16777215',l)
b,x,l=dbc('generator/hyundai/hyundai_can.dbc',0x5B0,'CF_Clu_Odometer'); km('hyundai',0x5B0,b,x,'','opendbc','dudoso','16777215','4:8')
b,x,l=dbc('hyundai_i30_2014.dbc',0x4F0,'CF_Clu_Odometer'); km('hyundai',0x4F0,b,x,'Hyundai i30 2014, Kia Soul eléctrico','opendbc ovms','dudoso','16777215',l)
km('mitsubishi',0x412,'23|24@0',1,'Mitsubishi i-MiEV','ovms','dudoso','16777215')
b,x,l=dbc('ford_cgea1_2_ptcan_2011.dbc',0x430,'OdometerMasterValue'); km('ford',0x430,b,x,'','opendbc','dudoso','16777215,16777214',l)
b,x,l=dbc('ford_lincoln_base_pt.dbc',0x430,'OdometerMasterValue'); km('ford',0x430,b,x,'','opendbc','dudoso','16777215,16777214',l)
b,x,l=dbc('vw_pq.dbc',0x520,'Kilometerstand'); km('vw',0x520,b,x,'','opendbc','dudoso','1048575,1048574',l)
b,x,l=dbc('vw_mqb.dbc',0x6B7,'KBI_Kilometerstand'); km('vw',0x6B7,b,x,'','opendbc','dudoso','1048575,1048574',l)
b,x,l=dbc('vw_mqb.dbc',0x6B2,'KBI_Kilometerstand'); km('vw',0x6B2,b,x,'','opendbc','dudoso','1048575,1048574',l)      # «Diagnose_01»: los mismos km, para que cada computadora los anote con sus fallas
# ---- La luz del ABS en los Mazda -------------------------------------------------------------------------
# Solo se pone una luz si la fuente dice qué número es «prendida» y se puede oír por el enchufe. Quedaron afuera: Hyundai y Kia (ABS_W_LAMP, TPMS_W_LAMP, BAT_LAMP_STAT: opendbc no dice
# qué vale cada número, y nadie lo comprobó); Ford (en los de 2011 a 2016 es el 420 y no dice qué vale; en los nuevos es el 421, y en esos el 420 es otra cosa); y Volkswagen (Bremse_1,
# Kombi_01: está bien documentado, pero el enchufe de esos autos no deja pasar lo que las computadoras hablan entre ellas)
b,x,l=dbc('mazda_2017.dbc',0x415,'ABS_MALFUNCTION')
fila(familia='mazda',id='415',largo=l,dato='abs_fault_lamp_request',bits=b,valores='0=Apagada;1=!El ABS pide prenderla;2=Parpadea despacio;3=Parpadea rápido',grupo='aviso',fuente='opendbc',nombre='Luz del ABS')
T='''# McKay CarScan - lo que las computadoras del auto se mandan solas por la red, y qué quiere decir. Armado con herramientas/mensajes/armar_mensajes.py (no editar a mano).
# red: velocidad en kbps (x = números largos, de 29 bits) · largo: cuántos bytes tiene que tener · bits: lugar|cantidad@orden (0 Motorola, 1 Intel; - con signo)
# nada: valores que no dicen nada · valores: «!» es para avisar, «*» cualquier otro · solo: en Peugeot y Citroën, si el mensaje es de una sola de las dos generaciones · visto: autos reales donde se vio. Sin eso, sale solo de una base de datos.
# Fuentes: psa-re (Apache 2.0), opendbc (MIT), ovms (MIT), punto-188-bcan (MIT), ducato-x250 (MIT), car-reminder y leaf-obd (solo el dato). Ver fuentes.tsv.
# '''+'\t'.join(CAB)+'\n'+'\n'.join(F)+'\n'
open(os.path.join(R,'app/datos/mensajes.tsv'),'wb').write(T.encode('utf-8-sig')); print(len(F),'datos')

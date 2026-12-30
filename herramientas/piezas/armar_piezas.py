# McKay CarScan - Qué pieza y qué parte nombra cada código. Copyright (c) 2026 PDC. GPL-3.0.
# Lee los títulos de app/datos/codigos.tsv y arma app/datos/piezas.tsv. Regla: solo si el título NOMBRA la pieza.
# Lo que no la nombra (mezcla pobre, régimen, correlaciones entre dos sensores...) queda afuera, y la app dice que no hay dibujo.
import re,os,sys,unicodedata,collections
AQUI=os.path.dirname(os.path.abspath(__file__)); D=os.path.join(AQUI,'..','..','app','datos')
def llano(t): return ''.join(c for c in unicodedata.normalize('NFD',t.lower()) if unicodedata.category(c)!='Mn')
def banco_sensor(t):
    m=re.search(r'banco (\d)[ ,]*(?:sensor|\()? ?(\d)?',t); s=re.search(r'sensor (\d)',t); return (m.group(1) if m else None),(s.group(1) if s else None)
# (expresión, pieza, parte). Gana la primera. pieza '' = a propósito sin dibujo
R=[
 # --- Sin dibujo a propósito: el auto no dice qué pieza es, o no la tenemos dibujada
 (r'demasiado (pobre|rico)|mezcla|correccion de combustible|ajuste de combustible|lazo cerrado|invertid|intercambiad|plausible','',''),
 (r'correlacion.*(\bmap\b|\bmaf\b|barometrica|ambiente|temperatura del refrigerante)','',''),
 (r'datos no validos|senal inverosimil|comunicacion can|accionamiento variable|pidio encender|solicito encender|testigo|luz (de|indicadora)|incompatib|software|datos invalidos|\bpedido\b|gestion de par','',''),
 (r'control crucero|persiana activa|toma de fuerza|combustible alternativo|autobus|\bhidrogeno\b|pila de combustible|\banodo\b|\bcatodo\b','',''),
 (r'postratamiento|reduccion directa de ozono|exceso de nox|\basiento|fusible|circuito de inhibicion','',''),
 (r'modulo de control interno','ecu','todo'),
 (r'^(error de programacion del|procesador del|funcionamiento del) modulo de control$','ecu','todo'),
 (r'modulo (de control )?([a-z] )?(de|del) .*(bujias|bomba|electroventilador|urea|sobrealimentacion|calentador|compresor|mariposa|convertidor|levas|alternador)|procesador .*(detonacion)','',''),
 # --- Comunicación entre computadoras
 (r'^sin comunicacion con','red','computadora'),
 (r'^red can|^red de comunicacion|red de comunicacion .*(apagada|bus)','red','cable'),
 # --- Cilindros
 (r'(fallas?|fallo) de encendido.*cilindro \d+|cilindro \d+.*(fallas?|fallo) de encendido','motor','cil'),
 (r'^(contribucion|balance).*cilindro \d+|presion del cilindro \d+ demasiado|variacion de presion del cilindro \d+|combustion del cilindro \d+|(desequilibrio|desbalance).*cilindro \d+|^cilindro \d+ por encima del umbral','motor','cil'),
 (r'(fallas?|fallo) de encendido','motor','varios'),
 # --- Híbridos y eléctricos (usan las mismas palabras que un auto común)
 (r'cargador (inductivo )?(de|del)|carga inductiva|ventilador.*bateria|(refrigerante|temperatura).*bateria (hibrida|electrica)','',''),
 (r'(paquete|celda|modulo|bloque|tension|corriente|aislacion|contactor|sensor|capacidad|estado|deterioro|reemplazar|desequilibrio|bateria).*(bateria|hibrida/electrica).*(hibrid|traccion|electrica)|bateria hibrida','hibrido','bateria'),
 (r'^(motor|fase|inversor|corriente|par|posicion|temperatura).{0,30}(electrico|inversor|traccion) ?[ab]?\b|inversor','hibrido','motor'),
 (r'hibrid|alta tension|electrico|\btraccion\b|convertidor cc|puerto de carga|cargador|piloto de control|proximidad','',''),
 # --- Escape
 (r'temperatura del catalizador|sensor.*catalizador|temperatura de gases de escape','',''),
 (r'sensor de oxigeno|sonda lambda','sonda','bs'),
 (r'(sensor|calentador|deteccion).*nox','scr','nox'),
 (r'sensor.*presion.*(dpf|filtro de particulas)|(dpf|filtro de particulas).*sensor(es)?.*presion','dpf','sensor'),
 (r'(material particulado|temperatura.*(dpf|filtro de particulas))','',''),
 (r'dpf|filtro de particulas','dpf','filtro'),
 (r'(eficiencia|catalizador).*(scr|nox|reductor)|\bscr\b.*(eficiencia|catalizador)','scr','catalizador'),
 (r'\bnh3\b|temperatura.*antes.*scr|temperatura.*scr','',''),
 (r'(nivel|calidad|tanque|bomba|inyector|inyeccion|presion|calefactor|calentador|dosific|linea|purga|valvula|suministro|consumo|caudal|temperatura|control|sensor|alimentacion|unidad|relleno|congelad).*(reductor|urea)|(reductor|urea).*(nivel|calidad|tanque|bomba|inyector|inyeccion|presion|calefactor|calentador|dosific|linea|purga|valvula|consumo|caudal)','scr','urea'),
 (r'\bscr\b|reductor|urea|\bnox\b','',''),
 (r'catalizador','catalizador','cat'),
 (r'aire secundario.*(valvula|solenoide)|(valvula|solenoide).*aire secundario','airesec','valvula'),
 (r'aire secundario.*(bomba|rele)|(bomba|rele).*aire secundario','airesec','bomba'),
 (r'(sensor|presion).*aire secundario|aire secundario.*(sensor|presion)','',''),
 (r'aire secundario','airesec','*'),
 (r'\begr\b.*(enfriador|bypass)|(enfriador|bypass).*\begr\b','egr','enfriador'),
 (r'(sensor.*temperatura|temperatura).*\begr\b|\begr\b.*temperatura|mariposa.*\begr\b','',''),
 (r'\begr\b.*(caudal|flujo)|(caudal|flujo).*\begr\b|^recirculacion.*(caudal|flujo)','egr','*'),
 (r'\begr\b|recirculacion de gases','egr','valvula'),
 # --- Aire
 (r'intercooler','',''),
 (r'sensor.*posicion.*(turbo|sobrealimentacion)|posicion.*(turbo|sobrealimentacion).*sensor','turbo','valvula'),
 (r'sensor de velocidad.*turbo|turbo.*sensor de velocidad|sensor.*nivel de refrigerante','',''),
 (r'sensor.*temperatura.*(turbo|sobrealimentacion)|temperatura.*(turbo|sobrealimentacion)|refrigerante.*turbo|aceite.*turbo','',''),
 (r'sensor.*(turbo|sobrealimentacion)|turbo.*sensor.*presion','turbo','sensor'),
 (r'(solenoide|wastegate|valvula|circuito de control|control).*(turbo|sobrealimentacion)|wastegate','turbo','valvula'),
 (r'turbo|sobrealimentacion','turbo','turbo'),
 (r'(fuga|restriccion).*aire|correlacion.*temperatura del aire|presion del aire de admision en la mariposa','',''),
 (r'correlacion.*sensores.*maf|caudalimetro','admision','caudal'),
 (r'presion absoluta del multiple|sensor.*\bmap\b','admision','presion'),
 (r'sensor.*temperatura del aire de admision','admision','temperatura'),
 (r'(calefactor|calentador|humedad|fuga|filtro).*(admision|aire)','',''),
 (r'valvula.*(multiple|sintoni|corredor)|(multiple|corredor).*(admision).*(control|valvula|sintoni|posicion|longitud|geometria)|control.*(multiple|corredor)','admision','multiple'),
 (r'sensor.*(posicion).*(mariposa/del pedal|mariposa/pedal|mariposa).*|correlacion.*mariposa|mariposa.*correlacion','*mariposa',''),
 (r'pedal del acelerador|pedal acelerador','pedal','todo'),
 (r'mariposa','admision','mariposa'),
 # --- Combustible
 (r'inyector.*(arranque en frio|asistido)|punto de inyeccion','',''),
 (r'inyector.*cilindro \d+|cilindro \d+.*inyector','inyeccion','iny'),
 (r'inyector','',''),
 (r'baja presion','',''),
 (r'temperatura del combustible|composicion del combustible','',''),
 (r'bomba de (combustible )?(de )?alta presion|bomba de inyeccion|regulador de (caudal|volumen|presion).*combustible|control.*regulador.*combustible|temporizacion.*bomba','bombaalta','todo'),
 (r'(sensor|presion).*riel|riel.*(presion|combustible)','inyeccion','riel'),
 (r'bomba.*combustible','tanque','bomba'),
 (r'nivel de combustible|sensor de nivel del tanque','tanque','nivel'),
 (r'\bevap\b|evaporacion|purga|canister|venteo del tanque|presion del tanque de combustible','tanque','vapores'),
 # --- Encendido y precalentado
 (r'precalentamiento|precalentador|bujias? incandescente','precalentador','todo'),
 (r'bobina de encendido','encendido','todo'),
 (r'detonacion','detonacion','todo'),
 # --- Distribución
 (r'arranque en frio','',''),
 (r'correlacion.*(ciguenal).*(levas)|sincronizacion ciguenal','distribucion','cadena'),
 (r'correlacion','',''),
 (r'sensor.*ciguenal','distribucion','ciguenal'),
 (r'temperatura.*actuador.*levas|presion de aceite.*levas|presion de aceite del motor baja\b.*perfil','',''),
 (r'sensor.*actuador.*levas','distribucion','variador'),
 (r'(sensor|circuito del sensor).*levas','distribucion','levas'),
 (r'levas|solenoide de control de valvulas de (admision|escape)','distribucion','variador'),
 # --- Refrigeración y aceite
 (r'sensor.*presion.*refrigerante del motor|bomba.*refrigerante|refrigerante.*radiador|calefactor de refrigerante|bypass.*refrigerante|refrigerante.*bypass','',''),
 (r'refrigeracion auxiliar','',''),
 (r'sensor.*temperatura del refrigerante','refrigeracion','sensor'),
 (r'termostato','refrigeracion','termostato'),
 (r'ventilador.*(modulo|transmision|caja|habitaculo|climatizador|delantero|trasero)|sistema de ventilacion|carter','',''),
 (r'ventilador','refrigeracion','ventilador'),
 (r'^sobretemperatura del (refrigerante del motor|motor)$|nivel de refrigerante bajo|caudal de refrigerante del motor','refrigeracion','agua'),
 (r'(caja|transmision|diferencial|pistones|direccion|transferencia).*aceite|aceite.*(caja|transmision|diferencial|pistones|transferencia)','',''),
 (r'sensor.*aceite del motor|sensor.*(presion|temperatura|nivel) (de|del) aceite','aceite','sensor'),
 (r'(control|bomba|solenoide).*(presion|bomba).*aceite','aceite','bomba'),
 (r'(presion|nivel|temperatura) (de|del) aceite|sobretemperatura del aceite del motor','aceite','aceite'),
 # --- Electricidad y confort
 (r'temperatura de la bateria|sensor.*bateria|bateria b\b','',''),
 (r'arrancador|generador integrado','',''),
 (r'alternador','alternador','todo'),
 (r'(rele|motor|solenoide).*(de )?arranque','arranque','todo'),
 (r'^tension del sistema( baja| alta| inestable| de carga.*)?$','bateria','todo'),
 (r'sensor.*presion.*(aire acondicionado)','aire','sensor'),
 (r'embrague.*aire acondicionado|compresor.*aire acondicionado','aire','compresor'),
 (r'error de suma','ecu','todo'),
 # --- Frenos, dirección, airbag, puertas
 (r'(sensor de velocidad|rueda fonica|sensores de velocidad).*rueda','freno','todo'),
 (r'servofreno|bomba de freno|pedal de freno|presion de freno|(sensor|angulo).*volante','',''),
 (r'bomba del abs|(solenoide|electrovalvula|valvula).*abs|valvulas del abs|rele de valvulas|modulo de control (del )?abs|valvula de (entrada|salida) (delantera|trasera)|^control de (entrada|salida) (delantera|trasera)','abs','todo'),
 (r'(presion|bomba).*direccion asistida|direccion asistida trasera|direccion de esfuerzo variable','',''),
 (r'direccion asistida','direccion','todo'),
 (r'disparo (etapa \d+ )?frontal del conductor','airbag','todo'),
 (r'cerradura de puerta|bloqueo.*de puerta','puerta','cerradura'),
 (r'levantavidrios|ventanilla','puerta','vidrio'),
]
# La caja va por rangos de la norma: ahí todo habla de la caja
CAJA=re.compile(r'P(07|08|09|27)'); NO_CAJA=r'pedal de embrague|interruptor de embrague|velocidad del motor|testigo|transferencia|control de traccion|traccion|hibrid|electric|toma de fuerza|\bmil\b|interruptor de freno|display|crucero'
C=[(l.rstrip('\n').split('\t')+['',''])[:3] for l in open(os.path.join(D,'codigos.tsv'),encoding='utf-8-sig') if l[0]!='#']
def buscar(cod,tit):
    t=llano(tit); r=None
    if cod=='P0700': return 'caja','todo'
    if CAJA.match(cod): return ('','') if re.search(NO_CAJA,t) or cod>='P08E0' and cod<'P0900' else ('caja','todo')
    for e,p,q in R:
        if re.search(e,t): r=(p,q); break
    if r is None: return None
    # cada letra habla de su parte del auto: una B no puede prender el motor
    solo={'B':('airbag','puerta','aire'),'C':('freno','abs','direccion'),'U':('red',)}.get(cod[0])
    if solo and r[0] not in solo or cod[0]=='P' and r[0]=='red' or re.match(r'P0[A-F]',cod) and r[0]!='hibrido': return '',''
    p,q=r; n=re.search(r'cilindro (\d+)',t)
    if q in('cil','iny'): return p,'%s%s'%(q,n.group(1))
    if q=='bs':
        m=re.search(r'banco (\d).{0,4}sensor (\d)',t); return (p,'s%s%s'%m.groups()) if m and '/banco' not in t else ('','')
    if q=='cat': m=re.search(r'banco (\d)',t); w=re.search(r'principal',t); c=re.search(r'precatalizador|calentamiento rapido|arranque',t); return p,'c'+(m.group(1) if m else '1')
    if p=='*mariposa':      # A y B miden la mariposa; D y E, el pedal. Las otras letras cambian según la marca
        if 'pedal' not in t: return 'admision','mariposa'
        l=re.findall(r'(?<![a-z])([a-g])(?:/([a-g]))?(?![a-z])',t); l={y for x in l for y in x if y}-({'a'} if len(l)>1 and False else set())
        return ('admision','mariposa') if l and l<=set('ab') else ('pedal','todo') if l and l<=set('de') else ('','')
    return p,q
MARCA=[p for p in (l.rstrip('\n').split('\t') for f in ('codigos-marca.tsv','codigos-gmlan.tsv') for l in open(os.path.join(D,f),encoding='utf-8-sig') if l[0]!='#') if p[1] not in ('P3175','P3182','P1CEA','P1CEB','P1958','P1613')]
# Las luces y la carrocería, código por código: son pocos y el título ya dice qué luz es. «+»: nombra dos a la vez
LUCES={k:v.split() for l,v in {
 'B0228 fiat50|B100D':'antiniebla todo','B0231 fiat50|B1009 fiat50|B100A':'optica posicion','B0810 B0811 fiat50|B101C':'optica baja','B0820 B0821 fiat50|B100F fca|B1632 fca|B1636 vw|C1283':'optica alta',
 'B0830 B0831 fiat50|B1007 fiat50|B1008 fiat50|B102D fiat50|B102E fca|B1007 fca|B1008':'optica giro','fca|B2834 fca|B2835 mercedes|B1783':'optica *',
 'B0235 B0850 B0851 fiat50|B1016 fiat50|B101B fca|B1783':'farotrasero freno','B0840 B0841':'farotrasero giro','B0237 fiat50|B100B':'farotrasero reversa','fca|B100A fca|B100B fca|B100C':'farotrasero freno+posicion','vw|B16D4 vw|B16D5 vw|B16D6 vw|B16D7':'farotrasero posicion',
 'B0239 B0860 fiat50|B1015':'luzpatente todo','fiat50|B1005':'bateria todo','fiat50|B1006':'tanque nivel','fiat50|B1020':'alternador todo','fiat50|B1027 fiat50|B1029 fiat50|B102A fiat50|B102C':'puerta cerradura'}.items() for k in l.split()}
def subj(t): t=re.split(r'[:(]| - |/abierto| senal| rango| bajo$| alto$| intermitente| fuera| abierto| en corto| rendimiento| funcion|, ',llano(t))[0]; return re.sub(r'\b[a-g]\b|\d+','#',t).strip()
if __name__=='__main__':
    g=collections.OrderedDict(); sal=[]
    for c,t,_ in C:
        r=buscar(c,t); r=r or ('','')
        if r[0]: sal.append('%s\t%s\t%s'%(c,r[0],r[1])); k=(r[0],re.sub(r'\d+$','',r[1])); g.setdefault(k,collections.OrderedDict()).setdefault(subj(t),[]).append(c)
    for p in MARCA:
        r=buscar(p[1],p[2]) or ('','')
        if r[0]: sal.append('%s|%s\t%s\t%s'%(p[0],p[1],r[0],r[1])); g.setdefault(('MARCA',r[0]+' '+r[1]),collections.OrderedDict()).setdefault(p[2],[]).append(p[1])
    if '-v' in sys.argv:
        for k,v in g.items():
            print('##',k,sum(len(x) for x in v.values())); print(' ; '.join('%s%s %s'%(x[0],'+%d'%(len(x)-1) if len(x)>1 else '',s_[:64]) for s_,x in v.items()))
    existe={c for c,_,_ in C}|{p[0]+'|'+p[1] for p in MARCA}|{'fiat50|'+l.split('\t')[0] for l in open(os.path.join(D,'codigos-fiat50.tsv'),encoding='utf-8-sig') if l[0]!='#'}; assert set(LUCES)<=existe,set(LUCES)-existe
    sal=[l for l in sal if l.split('\t')[0] not in LUCES]+['\t'.join([k]+v) for k,v in LUCES.items()]; sal=[l for l in sal if '|' not in l.split('\t')[0]]+[l for l in sal if '|' in l.split('\t')[0]]
    with open(os.path.join(D,'piezas.tsv'),'w',encoding='utf-8',newline='\n') as f: f.write('# McKay CarScan - qué pieza y qué parte nombra cada código. Armado con herramientas/piezas/armar_piezas.py (no editar a mano).\n# Solo están los códigos cuyo título nombra la pieza. «marca|código»: propios de una marca. «*»: el sistema entero.\n# codigo\tpieza\tparte\n'+'\n'.join(sal)+'\n')
    print(len(sal),'códigos con pieza')

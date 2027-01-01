# McKay CarScan - Qué dice cada código propio de Peugeot, Citroën y DS, con palabras nuestras. Copyright (c) 2026 PDC. GPL-3.0.
# Cada renglón: lo que tiene que decir la lista de la computadora (en inglés, ya emparejado por «llano») => de qué habla | qué parte.
# No se copia ningún texto de la fuente: acá se dice de nuevo, corto y en castellano. «-»: no se entiende o no dice nada, y queda sin explicación.
import re,unicodedata
PAREJAS=[(r'\b(left|right)[- ]hand\b',r'\1'),(r'\blh\b','left'),(r'\brh\b','right'),(r'electro-?valves','solenoid valves'),(r'electro-?valve','solenoid valve'),(r'built-in systems interface( \(bsi\))?','bsi'),(r'bsi ecu','bsi'),
 (r'engine management ecu|engine control ecu|engine management\b','engine ecu'),(r'(piloted manual|automatic|auto) gearbox','gearbox'),(r'motorised throttle housing|motorised throttle valve|motor-driven throttle|motorised throttle','throttle'),
 (r'gyrometer-accelerometer|gyroscope accelerometer|accelerometer-gyrometer','gyro accelerometer'),(r'\bfaults?\b|\bfaulty\b|\banomaly\b',' '),(r'&quot|°',' '),(r'\bignition positive\b|ign\+|\+ ?ig(nition)?\b( on)?','ignition positive')]
def llano(s):
    s=unicodedata.normalize('NFKD',(s or '').lower()); s=''.join(c for c in s if not unicodedata.combining(c)).replace('’',"'").replace('"','')
    s=re.sub(r'[\s:;,.?]+',' ',s)
    for a,b in PAREJAS: s=re.sub(a,b,s)
    return re.sub(r'\s+',' ',s).strip(' -')
def lado(t):
    a='delantera' if 'front' in t else 'trasera' if 'rear' in t else ''; b='izquierda' if 'left' in t else 'derecha' if 'right' in t else ''
    return (a+' '+b).strip()
RED='Falla de comunicación con '
# Entre computadoras: con quién no se puede hablar. Valen para los códigos U y para los que nombran la red
U=r'''
[caja] brake (pedal|signal)|secondary brake => Pedal de freno | interruptor
[frenos] esp status word => Pedido de la BSI al ESP | no llega bien
[frenos] software not compatible => El programa del ABS no es compatible con el del motor
[motor caja direccion frenos] other (network )?ecus|no communication between the engine ecu and => Red CAN del auto: falla de comunicación
trigger|wake-?up|reawaken|\brcd\b|trigger mode => Orden de despertar a las computadoras (RCD)
[caja] bsi and/or => @la computadora de la carrocería (BSI), el ABS o el ESP
[caja] abs/esp or epb => @el ABS, el ESP o el freno de mano eléctrico
[direccion] \(dae\) ecu and the abs => @el ABS o el ESP
steering wheel gear|gear lever|sequential gear => @la palanca de cambios
steering wheel => @el sensor de ángulo del volante
power steering|electro-?pump assembly => @la dirección asistida
automatic release of the electric parking brake => Freno de mano eléctrico | liberación automática
parking brake => @el freno de mano eléctrico
parking assistance => @la ayuda para estacionar
air bag|airbag => @el airbag
hands-free => @la unidad de manos libres
gyro|bi-sensor|accelerometer => @el sensor de giro y aceleración
cruise control ecu|adaptive cruise => @el control de velocidad
emergency collision|distance alert|radar|camera => @el radar o la cámara de adelante
(controlled|reversible) alternator|alternator lin => @el alternador
voltage (maintaining|retaining|retention)|power storage => @el módulo que sostiene la tensión
traction control|asr\+ => @el selector de tracción (Grip Control)
brake servo master cylinder => @el servofreno eléctrico
downstream nox|upstream nox|nox content => @el sensor de NOx
denox => @el sistema de urea (AdBlue)
[motor] dialogue with the stop => @la computadora del Stop & Start
soot => @el sensor de hollín
particle.*pressure => @el sensor de presión del filtro de partículas
fuel pressure and temperature => @el sensor de presión y temperatura de combustible
engine oil pressure and temperature => @el sensor de presión y temperatura de aceite
hydraulics interface => @la suspensión hidráulica
suspension ecu|amvar => @la suspensión
ancillaries battery => @el corte de la batería
[caja frenos direccion] engine ecu|internal combustion engine|engine status|engine torque|engine (coolant|oil) => @la computadora del motor
hybrid network => Red CAN del híbrido: falla de comunicación
hybrid|drive train|electric vehicle|traction battery|electric drive machine|on-board charger => @la parte híbrida o eléctrica
lack of coherence between the brake information and the status of the cruise => Pedal de freno | no coincide con el control de velocidad
status of the cruise => Control de velocidad o limitador
[motor caja direccion] abs/asr|\babs\b|\besp\b|anti-lock|electronic stability => @el ABS o el ESP
cruise control information => Control de velocidad o limitador
\bbsi\b => @la computadora de la carrocería (BSI)
[motor frenos direccion] gearbox => @la computadora de la caja
gearbox electric(al)? control => @el mando eléctrico de la caja
suspensions? and wheels can|high speed 2|las/hs => Red CAN de frenos y suspensión: falla de comunicación
outside air temp => Temperatura de afuera | el dato que llega por la red
vehicle speed => @el ABS o el ESP
\blin\b => Red LIN: falla de comunicación
message|node error|bus off on icm|^power train$|^reception$ => -
\bcan\b|not communicat|mute|multiplex|no communication|network|flexray|does not communicate|communication (cut|error) => Red CAN del auto: falla de comunicación
'''
# Todo lo demás. Gana el primero que coincide
R=r'''
fault code to be ignored|code to be ignored|ne pas afficher => Aviso interno: la marca dice que no se tenga en cuenta
^$|^unspecified$|no present|manufacturer controlled|knod_|softwareresets|phymod|gw-|^performance limiter|cyclic signal|internal diagnositic|overtime|shut off coordinator|no load error|over temperature error|maximum positive deviation|control module processor|internal control module => -
customer modification of the programming => Programa del motor modificado por un cliente
# --- Encendido
(misfir\w*|combustion) (of|on) cylinder\W*(?:no?)?\W*(\d) => Fallas de encendido en el cilindro {d}
misfiring fuel level => Fallas de encendido | con poco combustible en el tanque
misfir.*catalytic => Fallas de encendido | pueden arruinar el catalizador
misfir|combustion of the cylinders => Fallas de encendido | en varios cilindros o sin decir en cuál
end-of-life of the piston => Pistón al final de su vida, por autoencendido antes de la chispa
non-optimal piston protection => Pistón mal protegido, por autoencendido antes de la chispa
unprotected piston => Pistón sin protección, por autoencendido antes de la chispa
slight limitation of the filling => Motor limitado un poco, por autoencendido antes de la chispa
severe limitation of the filling => Motor limitado mucho, por autoencendido antes de la chispa
number of self-ignitions before spark.*too high => Autoencendido antes de la chispa | demasiadas veces en los últimos kilómetros
high number of self-ignitions => Autoencendido antes de la chispa | muchas veces en los últimos kilómetros
self-ignition before spark.*low incidence => Autoencendido antes de la chispa | pocas veces
self-ignition before spark.*average incidence => Autoencendido antes de la chispa | varias veces
self-ignition before spark.*high incidence => Autoencendido antes de la chispa | muchas veces
super ?-?knock => Detonación muy fuerte (superdetonación)
(?:knock|knock regulation) limit.*?(\d) => Detonación | pasó el límite en el cilindro {d}
anti-knock regulation|knock (adjustment|regulation) => Detonación | regulación
pinking sensor|knock (detector|sensor) => Sensor de detonación
sparking plug on cylinder (\d) => Bujía del cilindro {d}
spark length for cylinder (\d) => Bujía del cilindro {d} | cuánto dura la chispa
# --- Inyección
control of the urea injector => Sistema de urea (AdBlue) | inyector
engine ecu \(injector bank => Computadora del motor | salida de los inyectores
correction of injector flow rate cylinder (\d)|injector flow correction (\d) => Inyector del cilindro {d} | corrección de caudal
injector (\d) classification => Inyector del cilindro {d} | código de clasificación
injector (\d) \(resetting\) => Inyector del cilindro {d} | puesta a cero
cylinder (\d) (fuel |petrol |diesel )?injector|injector (\d)( control)?$ => Inyector del cilindro {d}
^(\d) cylinder$ => Cilindro {d}: la marca no aclara qué parte
injector 2 or 3 => -
injectors? (classification|configuration)|characterisation of the injectors|(programming|configuration|resetting) of the (diesel )?injectors|injectors (configuration|programming) => Inyectores | configuración o aprendizaje
injector return pressuri => Válvula de presión del retorno de los inyectores
injector voltage converter|capacitor \d => Computadora del motor | tensión para los inyectores
^voltage converter$ => Computadora del motor | convertidor de tensión
injection (supply )?cut-?off|injector cut-off test => Prueba de corte de la inyección
injection system supply relay => Relé de alimentación de la inyección
supply relay power part => Relé de alimentación | parte de potencia
injection time => Tiempo de inyección
simultaneous injections => Inyección | demasiadas a la vez
injector => Inyectores
needle lift (sensor|signal)|needle lift consistency|noise on the needle => Sensor de alzada de aguja del inyector
needle lift and the engine => Sensor de alzada de aguja del inyector | no coincide con las vueltas del motor
^supply to \d v sensors => Alimentación de los sensores (5 V)
# --- Precalentamiento
pre-post heat plugs (\d) => Bujía de precalentamiento {d}
preheat glow plugs power => Precalentamiento del motor (bujías) | señal de control
pre-heating warning (light|lamp) => Testigo de precalentamiento
additional heating.*relay|additional heating \d command|additional heating control => Calefacción adicional | control
additional heating => Calefacción adicional
fuel preheating.*(electrical supply|power) => Calentador de combustible | alimentación
temperature of the fuel preheating => Calentador de combustible | temperatura de su módulo
fuel preheating|fuel heater => Calentador de combustible
(pre|post)[- /]*(post)?-?heat.*relay|preheater relay => Precalentamiento del motor (bujías) | relé
pre-?/?(post)?-?\s?(post)?heat|engine preheating => Precalentamiento del motor (bujías)
electropump of the cold start => Arranque en frío a alcohol | relé de la bomba
solenoid valve of the cold start => Arranque en frío a alcohol | electroválvula
cold start|flex.?fuel => Arranque en frío a alcohol | relé
# --- Alzada y distribución variable
variable valve lift.*(position sensor|position sensors).*(supply)|supply to the variable valve lift position => Alzada variable de válvulas | alimentación del sensor de posición
variable valve lift.*position sensor => Alzada variable de válvulas | sensor de posición
variable valve lift.*(relay) => Alzada variable de válvulas | relé
variable valve lift.*(programming) => Alzada variable de válvulas | aprendizaje
variable valve lift motor supply|power supply to the variable valve lift => Alzada variable de válvulas | alimentación
variable valve lift motor => Alzada variable de válvulas | motor
variable valve lift.*jammed => Alzada variable de válvulas | trabada
adaptation threshold reached in the exhaust variable valve => Alzada variable de válvulas | llegó al límite de lo que puede corregir
variable valve lift => Alzada variable de válvulas
variable valve position$ => Alimentación de los sensores (5 V)
exhaust camshaft dephas => Variador del árbol de levas de escape
inlet camshaft dephas => Variador del árbol de levas de admisión
exhaust variable timing => Electroválvula del variador de levas de escape
inlet variable timing => Electroválvula del variador de levas de admisión
variable timing|variable valve gear|timing regulation control => Electroválvula del variador de levas
synchronisation between the camshaft and the crankshaft|crankshaft - camshaft => Sincronización cigüeñal y árbol de levas: no coinciden
camshaft position => Sensor de posición del árbol de levas
phase detection|detection of phase => Detección de fase integrada al encendido
inlet solenoid valve$ => Electroválvula de admisión
exhaust solenoid valve$ => Electroválvula de escape
piston deactivator => Desactivador del tercer pistón
# --- EGR
egr.*(exchanger).*(position)|position.*egr exchanger => Bypass del enfriador de la EGR | posición
egr (heat )?exchanger|bypass of the egr => Bypass del enfriador de la EGR
(egr|exhaust gas recirculation) (butterfly|throttle).*position => Mariposa de la EGR | posición
(egr|exhaust gas recirculation) (butterfly|throttle)|- egr butterfly => Mariposa de la EGR
egr valve learning|programming .*egr valve => Válvula EGR | aprendizaje de los topes
(egr|exhaust gas recycling|recirculation).*(valve )?(position|copy|repeat).*(sensors|supply) => Alimentación de los sensores (5 V)
(air flow and egr|flowmeter egr|egr valve repeat sensor).* => Alimentación de los sensores (5 V)
(egr|exhaust gas recycling).*(position|copy|repeat) => Válvula EGR | posición
egr.*during the regeneration => Válvula EGR | durante la regeneración del filtro
egr valve 2 => Válvula EGR 2
detected on the egr circuit => Circuito de la EGR
egr|exhaust gas recirc => Válvula EGR
# --- Mariposa y admisión
butterfly position and \d wire/pressure|butterfly angle|throttle \(air mixer\) and the inlet => Mariposa de admisión | no coincide con la presión del múltiple
(accelerator pedal|pedal position|opening).*(throttle|coherence)|throttle opening => Pedal del acelerador | no coincide con la mariposa
adaptation threshold of the throttle => Cuerpo de mariposa | llegó al límite de lo que puede corregir
difference between the reference value and actual value of the throttle => Cuerpo de mariposa | trabado o fuera de posición
throttle.*stop|throttle.*limits|initial settings of the throttle|throttle programming|^throttle programming => Cuerpo de mariposa | aprendizaje de los topes
throttle position regulation => Cuerpo de mariposa | regulación de la posición
throttle.*(position|potentiometer|track|signal)|position sensor of the throttle => Cuerpo de mariposa | sensor de posición
throttle => Cuerpo de mariposa
mixer butterfly position|position of the air mixer => Mariposa dosificadora de aire | posición
programming the air mixer => Mariposa dosificadora de aire | aprendizaje de los topes
air mixer position => -
air mixer => Mariposa dosificadora de aire
air cooler bypass butterfly programming => Bypass del intercooler | aprendizaje
air cooler bypass => Bypass del intercooler
air cooler butterfly => Mariposa del intercooler
air heater butterfly position => Mariposa del calentador de aire | posición
inlet air heater => Calentador del aire de admisión
controlled air (inlet|intake) module.*jammed => Entrada de aire controlada | trabada
controlled air (inlet|intake) module => Entrada de aire controlada
turbine valve position => Turbo 2 | posición de su válvula
turbo\w* pressure regulat\w* solenoid|turbo actuator => Válvula o actuador que regula el turbo
charge pressure regulation|variable geometry turbocharger solenoid => Válvula o actuador que regula el turbo
turbocharging pressure sensor|turbo pressure signal|air turbocharging pressure => Sensor de presión del turbo
position of the (turbocharger|variable geometry) => Turbo | posición
stops of the turbocharger => Turbo | aprendizaje de los topes
turbocharging air circuit => Circuito de aire del turbo
turbocharger => Turbo
inlet air temperature sensor => Sensor de temperatura del aire de admisión
air flow ?meter|air flow sensor => Caudalímetro (MAF)
air inlet circuit \(air flow\) => Circuito de admisión de aire | caudal
consistency with air flow => Caudal de aire que entra | no coincide
adaptation of .*air entering => Aire que entra al múltiple de admisión | corrección
mixture (regulation|adaptation) => Mezcla de aire y combustible | corrección
air intake solenoid => Electroválvula de admisión de aire
atmospheric pressure => Sensor de presión atmosférica
intake pressure on starting|manifold pressure sensor \(before starting\) => Sensor de presión del múltiple (MAP) | antes de arrancar
(intake|inlet) (air |manifold )?(pressure)|inlet air pressure sensor => Sensor de presión del múltiple (MAP)
inlet air manifold => Múltiple de admisión
air circuit|air inlet circuit => Circuito de admisión de aire
swirl => Electroválvula de turbulencia de la admisión (swirl)
# --- Pedales
accelerator pedal jammed => Pedal del acelerador trabado
(speed limiter point of resistance).*and the accelerator => Pedal del acelerador | no coincide con el contacto del punto duro
kick-?down => Pedal del acelerador | contacto de fondo (kick-down)
speed limiter switch stuck => Interruptor del limitador de velocidad | trabado
speed limiter switch => Interruptor del limitador de velocidad
(hard|stiff|tight|sitff) ?spot|hard point|stiff point|sitff point|point of resistance => Pedal del acelerador | contacto del punto duro (limitador de velocidad)
accelerator pedal or brake switch => Pedal del acelerador | no coincide con el freno
accelerator pedal initialisation => Pedal del acelerador | falta inicializarlo
accelerator pedal.*not received => Pedal del acelerador | el dato no llega por la red
accelerator pedal => Pedal del acelerador | sensor de posición
pressing on the brake pedal => Pedal de freno | detección de cuándo se aprieta
release of the brake pedal => Pedal de freno | detección de cuándo se suelta
(brake pedal|brake) (sensor|position|travel)|position of the brake pedal => Pedal de freno | sensor de posición
stop ?lamps? switch and the pressure => No coinciden la luz de freno y la presión de los frenos
warning lamp|indicator light|warning light|mil lamp|mil diag|diagnostic led|coolant temperature warning led|coolant temperature warning => %testigo
stop ?(lamps?)? ?(switch|information|signal)|brake (pedal )?(contact|switch|switches|light switch|information|secondary)|secondary brake|brake signal|brake switch => Pedal de freno | interruptor
clutch master cylinder position|clutch pedal (position|angle)|clutch pedal sensor signal => Pedal de embrague | sensor
clutch pedal sensor calibration => Pedal de embrague | calibración del sensor
clutch (pedal )?switch => Pedal de embrague | interruptor
# --- Filtro de partículas, catalizador y urea
frozen pipes => Sensor de presión del filtro de partículas | caños congelados
(particle|particulate|dust) (emission )?filter.*clogged => Filtro de partículas | tapado
filter overloaded => Filtro de partículas | demasiado cargado
filter charge => Filtro de partículas | cálculo de la carga
regeneration not completed => Filtro de partículas | limpieza sin terminar
too many regeneration => Filtro de partículas | pidió limpiarse demasiadas veces
filter regeneration => Filtro de partículas | limpieza (regeneración)
filter.*differential pressure|differential exhaust pressure => Sensor de presión del filtro de partículas
filter upstream pressure => Presión antes del filtro de partículas
filter and catalytic converter temperature => Sensores de temperatura del filtro y del catalizador: no coinciden
filter (upstream )?temperature => Sensor de temperatura del filtro de partículas
additive (pump|system)?.*pump|additive pump|pump.*additive => Aditivo del filtro de partículas | bomba
additive quantity|additive adding => Aditivo del filtro de partículas | cantidad
additive tank => Aditivo del filtro de partículas | tanque
additive => Aditivo del filtro de partículas
pump from the particle filter => Filtro de partículas | bomba de combustible para limpiarlo
filter plug relay => Filtro de partículas | relé de la bujía para limpiarlo
particle filter|dust filter => Filtro de partículas
catalytic converter upstream temp => Sensor de temperatura antes del catalizador
catalytic converter downstream temp => Sensor de temperatura después del catalizador
catalytic converter temp => Sensores de temperatura del catalizador
urea.*(pump|gauge module) => Sistema de urea (AdBlue) | bomba y medidor
heated urea|urea pipe => Sistema de urea (AdBlue) | caño calefaccionado
pressure of the urea => Sistema de urea (AdBlue) | presión
urea injector => Sistema de urea (AdBlue) | inyector
urea fluid level => Sistema de urea (AdBlue) | nivel
denox.*(ammonia) => Sistema de urea (AdBlue) | limpieza de los gases (amoníaco)
depollution of the denox => Sistema de urea (AdBlue) | limpieza de los gases
nox (content|sensor) => Sensor de NOx
denox => Sistema de urea (AdBlue)
exhaust line excessive condensation => Escape | demasiada agua condensada
exhaust heat recovery => Recuperador de calor del escape
upstream oxygen => Sensor de oxígeno (sonda lambda) | antes del catalizador
oxygen => Sensor de oxígeno (sonda lambda)
# --- Combustible
petroleum gas => Sistema de gas (GLP)
status of the gas system => Sistema de gas (GLP)
pump module locked => Bomba de inyección | módulo bloqueado
pump module not matched => Bomba de inyección | módulo sin emparejar
high pressure (fuel )?pump relay|high pressure fuel pump relay => Bomba de alta presión de combustible | relé
high pressure pump programming => Bomba de alta presión de combustible | aprendizaje
damage to the high pressure => Bomba de alta presión de combustible | dañada
high pressure (fuel )?pump => Bomba de alta presión de combustible
pressure too high|excess pressure|maximum pressure => Presión de combustible demasiado alta
pressure too low\)|\(pressure too low => Presión de combustible demasiado baja
5v supply of the petrol high pressure => Sensor de presión de combustible (riel) | alimentación
(rail pressure|injection rail|fuel pressure|diesel pressure|common rail|high pressure) (sensor|signal)|fuel pressure sensor|pressure sensor on the injection rail|common rail pressure sensor|pressure of the fuel in the high => Sensor de presión de combustible (riel)
fuel pressure and temperature => Sensor de presión y temperatura de combustible
fuel (high )?flow regulat|fuel flow regulator|high pressure fuel flow => Regulador de caudal de combustible
(fuel|petrol|rail|diesel).*(pressure).*(regulat)|regulation of fuel pressure|(fuel high) pressure regulation => Regulador de presión de combustible
high pressure monitoring|high pressure circuit|high pressure fuel circuit => Circuito de alta presión de combustible
(fuel pump|petrol pump).*relay => Relé de la bomba de combustible
ageing of the fuel supply => Circuito de combustible | envejecimiento
lack of fuel|low fuel|level on reserve => Nivel de combustible bajo
^fuel level$ => Nivel de combustible
fuel temperature => Temperatura del combustible
tank isolation => Electroválvula de cierre del tanque de combustible
fuel (system|circuit)$ => Circuito de combustible
# --- Refrigeración
fan (assembly )?high speed|cooling fan.*high => Electroventilador | velocidad alta
fan (assembly )?low speed|slow speed cooling fan => Electroventilador | velocidad baja
cooling function => Refrigeración del motor | función de la computadora
coolant outlet.*position sensor|position of the motorised coolant => Salida de agua motorizada | posición
coolant outlet => Salida de agua motorizada
traction battery cooling => Refrigeración de la batería de tracción
coolant circuit heating solenoid|cooling circuit (by-pass|degas) solenoid|coolant solenoid => Electroválvula del circuito de refrigerante
heater matrix water pump|coolant pump => Bomba eléctrica de refrigerante
thermostat => Termostato controlado
coolant temperature => Sensor de temperatura del refrigerante
overheating$ => Motor recalentado
anti-bubbling => Refrigerante | función para que no hierva
heating/ventilation => Calefacción o ventilación
air conditioning pressure => Sensor de presión del aire acondicionado
air conditioning => Aire acondicionado | control del compresor
# --- Aceite
oil ingestion => El motor aspira aceite
oil quality|deterioration of the engine oil => Aceite del motor deteriorado
oil pressure and temperature => Sensor de presión y temperatura de aceite del motor
(engine )?oil pressure sensor => Sensor de presión de aceite del motor
oil pump \(|additional oil pump|control of the oil pump => Bomba de aceite | control
[caja] clutch oil pressure sensor (\d) => Sensor {d} de presión de aceite del embrague
[caja] oil pressure sensor => Caja | alimentación del sensor de presión de aceite
[caja] oil pressure deficit => Caja | le falta presión de aceite
[caja] oil wear => Caja | aceite gastado
engine oil circuit pressure$ => Presión de aceite del motor
oil (pressure|circuit).*(regulation|valve)|regulation of the engine oil|engine oil pressure regulation => Presión de aceite del motor | regulación (electroválvula)
lubrication => Sistema de lubricación del motor
oil pressure => Presión de aceite del motor
oil level => Sensor de nivel de aceite del motor
oil temperature => Sensor de temperatura de aceite del motor
engine oil circuit => Circuito de aceite del motor
blow-by|sump gases|crankcase fumes|oil vapour => Calentador de los vapores del cárter (blow-by)
# --- Motor en general
overspeed => Motor pasado de vueltas
direction of rotation => El motor giró al revés
mechanical jamming of the internal => Motor trabado: no gira
stalling => El motor se paró solo
does not start or restart => El motor no arranca
mechanical friction => Motor | el roce medido no coincide con el esperado
^engine$ => -
impact|collision detected => Detección de un choque
inertia switch => Interruptor de corte por choque
stopping of the engine \(can => Parada del motor pedida por la red
[motor] engine stopping request|request from the stop => Stop & Start | pedido de parar el motor
engine stopping time|duration of stopping|stop(ping)? position|adjustment position when => Motor parado | tiempo o posición de parada mal
tors?ion|torque reaction rods => Soportes de motor controlados
front adaptable flexible mounting => Soporte de motor controlado de adelante
rear adaptable flexible mounting => Soporte de motor controlado de atrás
damage to the double => Volante bimasa dañado
double (damping )?flywheel => Volante bimasa
# --- Electricidad y arranque
(power|ancillary|ancillar\w+) drive belt.*critical => Correa de accesorios | tensor gastado, estado crítico
drive belt.*partial => Correa de accesorios | tensor gastado en parte
drive belt temp => Correa de accesorios | sensor de temperatura
drive belt => Correa de accesorios
reversible alternator => Alternador reversible (Stop & Start)
alternator.*mechanic => Alternador | parte mecánica
alternator.*charge => Alternador | carga
communication with the controlled alternator => Alternador | no contesta
alternator.*(electric|electrics) => Alternador | parte eléctrica
alternator => Alternador
power (accumulator|storage battery) or => Acumulador de energía o módulo que sostiene la tensión (Stop & Start)
power accumulator => Acumulador de energía (Stop & Start)
voltage (maintaining|retaining|retention) => Módulo que sostiene la tensión (Stop & Start)
starting inhibited by the gearbox => Bloqueo de arranque | lo pide la caja
authorization information to start => Permiso para arrancar
start-? ?lock|starting (prevention|prohibition|inhibiting)|starter inhibitor => Bloqueo de arranque
starter motor relay => Motor de arranque | relé
starter|starting power stage => Motor de arranque
restarting authoris|starting authorised => Stop & Start | permiso para arrancar
rcd line|reawakening of the ecu => Orden de despertar a las computadoras (RCD)
^information sent by the bsi$ => Falla de comunicación con la computadora de la carrocería (BSI) | manda datos con error
damp\b|controlled engine (start|stop)|controlled engine starting|piloted engine|coherence between the request for engine starting|starting request => Arranque controlado por la computadora
unburnt in the starting => Stop & Start | combustible sin quemar al arrancar
stop (and|&|start) start|stop start => Stop & Start
starting monitoring|checking the starting => Control del arranque
engine starting => Arranque del motor
number of times the engine => Contador de arranques del motor
switching off of the engine controlled => Arranque controlado por la computadora
engine running|engine status => Señal de motor en marcha
sensors? (no? ?\d )?\d* ?(5 volt|supply|power supply)|5 ?v(olt)? (supply|electrical)|power supply 2 5|supply to 5|electrical supply for the sensors|sensors supply|sensor power supply|internal electrical supply|air flow and egr => Alimentación de los sensores (5 V)
fuse between the ancillaries => Fusible de la segunda batería
ancillaries battery.*switch => Batería | conmutador
braking energy => Recuperación de energía al frenar
current on the ancillaries battery => Batería | corriente en el último arranque
ancillaries battery voltage regulation => Batería | regulación de la tensión
ancillaries battery|^battery$ => Batería
internal \(can\) => Computadora del motor | su parte de la red
(actuators|power|fuse box power|engine fuse box).*relay|binding of the engine => Relé de potencia del motor
principal relay|supply relay control => Relé de alimentación
actuators supply => Alimentación de los actuadores
# --- Velocidad y control
inconsistency between the cruise|incoherent.*cruise|cruise control incoherent => Control de velocidad | no coincide
cruise control|speed limit|vehicle speed limiter|speed limiter => Control de velocidad o limitador
torque limitation => Torque del motor | limitado por su computadora
wishes output => Torque del motor | lo que pide el conductor
(coherence|non-observance).*torque|torque.*coherence => Torque del motor | no coincide con lo pedido
engine torque|torque required|torque requested => Torque del motor
^timing rpm => -
rev counter => Salida para el cuentavueltas
engine speed => Vueltas del motor (rpm)
reverse (lamp|gear) switch => Interruptor de marcha atrás
[motor] (gear inconsistency|gearbox ratio) => Marcha puesta | no coincide
[motor] gear information => Marcha puesta
[motor] gearbox position|selector lever => Posición de la palanca de cambios
[motor] type of gearbox => Computadora del motor | configuración: tipo de caja
[motor] hybrid gearbox in protection => Caja del híbrido | en modo de protección
[motor] hybrid gearbox => Caja del híbrido
[motor] gearbox ecu reception => Datos que manda la computadora de la caja
[motor] incoherent information linked to the gearbox => Datos de la caja que no coinciden
[motor] gearbox ecu => Computadora de la caja
[motor] gearbox => Caja
[motor] clutch worn => Embrague gastado
[motor] damage to the clutch => Embrague dañado
[motor] clutch temperature => Embrague | temperatura
[motor] vehicle speed => Velocidad del vehículo
[motor] master cylinder pressure => Sensor de presión de los frenos
[motor] electric power steering => Dirección asistida eléctrica
[motor] semi-automatic parking => Ayuda para estacionar
[motor] accelerometer|longitudinal acceleration => Sensor de aceleración
[motor] esp (plausibility|request)|incorrect esp => Pedido del ESP | no coincide
[motor] size of tyres => Computadora del motor | configuración: medida de las ruedas
# --- Híbridos
traction circuit => Circuito de tracción
traction battery|rear electric|hybrid|on-board charger|drive machine => Sistema híbrido o eléctrico
'''
# Frenos, dirección y caja: solo para su computadora
FRENOS=r'''
emergency collision|collision braking => Frenado automático de emergencia
dynamic braking situation => El ESP detectó una frenada dinámica
wheel.*gap => Sensor de velocidad de la rueda {lado} | distancia al aro dentado
wheel pressure receiver => Sensor de presión del freno de la rueda {lado}
pressure receiver => -
(front|rear) (left|right) (wheel )?(speed )?|(left|right) (front|rear) wheel => %rueda
wheel speed sensor inverted => Sensores de velocidad de las ruedas | cruzados
absence of communication between the wheel => Sensores de velocidad de las ruedas | sin comunicación entre ellos
direction of the travel of the wheel => Sensores de velocidad de las ruedas | sentido de giro
dormant|asleep|wheel speed sensors?|^speed sensor signals => Sensores de velocidad de las ruedas | no dice cuál
inhibited for change of brake pads => Freno de mano eléctrico | quedó en modo para cambiar pastillas
automatic release => Freno de mano eléctrico | liberación automática
automatic application => Freno de mano eléctrico | función automática
(right|left).*caliper|caliper.*(right|left)|(right|left).*actuator => Freno de mano eléctrico | motor de la pinza {lado}
parking brake.*actuators? sensors?|actuator sensors => Freno de mano eléctrico | sensores
parking brake.*(activation|deactivation) => Freno de mano eléctrico | botón
parking brake => Freno de mano eléctrico
^factory => Aviso reservado para la fábrica (banco de rodillos)
switching solenoid valve (\d) => Electroválvula de conmutación {d} del ABS
limiting solenoid valve (\d) => Electroválvula de limitación {d} del ABS
primary solenoid valve (\d) => Electroválvula primaria {d} del ABS
control solenoid valve (\d) => Electroválvula de control {d} del ABS
solenoid valve.*(supply|relay)|valves supply => Electroválvulas del ABS | alimentación
solenoid valve overheating => Electroválvulas del ABS | recalentadas
mci solenoid => Electroválvulas del ABS | calibración
pairing => Bloque del ABS | emparejamiento con sus electroválvulas
solenoid valve => Electroválvulas del ABS
recirculation pump.*(supply|relay) => Bomba del ABS | alimentación
recirculation pump => Bomba del ABS
hydraulic pump motor => Bomba del ABS | motor fuera de especificación
brake fluid level (low|too low) => Nivel de líquido de freno bajo
brake fluid => Nivel de líquido de freno | sensor
vacuum pump.*(loss|definitive) => Bomba de vacío del servofreno | pérdida del control
vacuum pump relay => Bomba de vacío del servofreno | relé
vacuum pump sensor => Bomba de vacío del servofreno | sensor
vacuum pump => Bomba de vacío del servofreno
consistency error between both brake servo => Sensor de vacío del servofreno | no coinciden los dos
brake servo|braking circuit vacuum|vacuum in the brake => Sensor de vacío del servofreno
stop ?lamps? switch and the pressure|stoplamp switch and the pressure => No coinciden la luz de freno y la presión de los frenos
yaw and lateral acceleration sensor or|dual function sensor or => Sensores del ESP | inicialización
braking (circuit )?pressure|^pressure sensor signal => Sensor de presión de los frenos
lateral g .*longitudinal g .*yaw => Sensor de giro y aceleración
yaw|gyroscopic => Sensor de giro del auto (guiñada)
longitudinal acceleration sensor.*calibration|calibration of the longitudinal => Sensor de aceleración longitudinal | calibración
longitudinal acceleration|deceleration sensor => Sensor de aceleración longitudinal
lateral acceleration => Sensor de aceleración lateral
gyro accelerometer.*(initialisation)|initialisation-gyro => Sensor de giro y aceleración | inicialización
gyro|three-function|bi-sensor => Sensor de giro y aceleración
steering wheel angle sensor.*(calibration|adjustment|initialisation)|(calibration|initialisation) of (the )?steering wheel => Sensor de ángulo del volante | falta calibrarlo
steering wheel => Sensor de ángulo del volante
engine torque => Torque del motor | no responde al pedido del ESP
traction control|asr\+|anti-slip|all terrain|anti-spin => Selector de tracción (Grip Control)
warning lamp|indicator light => Testigo del ABS o del ESP
stop (lamp|information)|brake light switch|brake pedal switch|stop lamps => Pedal de freno | interruptor
clutch pedal sensor calibration => Pedal de embrague | calibración del sensor
clutch pedal switch => Pedal de embrague | interruptor
clutch pedal => Pedal de embrague | sensor
hill start => Ayuda para arrancar en subida
downhill => Control de descenso
compatibility of the tyres => Neumáticos | compatibilidad
tyre|deflation => Control de presión de los neumáticos
vehicle speed => Velocidad del vehículo
reverse (gear )?switch => Interruptor de marcha atrás
parking (assistance|system) => Ayuda para estacionar
supply cut-off request|load reduction request => Pedido de la BSI de cortar o reducir el consumo
supply cut-off|cutting of supply|power latch => Computadora del ABS o del ESP | corte de alimentación
motor voltage => -
battery voltage|supply voltage|ecu supply|ignition positive|ancillaries battery|voltage => Computadora del ABS o del ESP | tensión de alimentación
programming|configuration|download|calibration reference|approval reference|absence of programming => Computadora del ABS o del ESP | configuración
overheating => Computadora del ABS o del ESP | recalentada
esp status word|esp status => Pedido de la BSI al ESP | no coincide
esp (system|plausib)|plausibility|electronic stability|esp in reinit => Sistema ESP
torque sensor => -
abs ecu|abs or esp ecu|control unit|ecu internal|esp ecu|inside abs|module internal|abs/esp|stability control ecu|eeprom => Computadora del ABS o del ESP
engine ecu => Computadora del motor
'''
DIRECCION=r'''
steering wheel angle sensor.*signal s\d|between signal s1 => Sensor de ángulo del volante
steering wheel => Sensor de ángulo del volante
torque sensor.*supply => Sensor de fuerza en el volante | alimentación
torque sensor => Sensor de fuerza en el volante
(temperature sensor) => Sensor de temperatura de la dirección asistida
overheat|temperature => Dirección asistida recalentada
excess current|motor current => Motor de la dirección asistida | demasiada corriente
jamming => Motor de la dirección asistida | trabado
at high vehicle speed => Dirección asistida | quiso volver a andar con el auto rápido
assistance limitation => Dirección asistida | ayuda limitada
engine speed and the vehicle speed => Velocidad del vehículo | no coincide con las vueltas del motor
vehicle speed => Velocidad del vehículo
engine running => Señal de motor en marcha
solenoid valve => Electroválvula de la dirección asistida
electronic|dynamic stability => Dirección asistida | no coincide con el ESP
steering motor|motor linked => Motor de la dirección asistida
load reduction request => Pedido de la BSI de cortar o reducir el consumo
supply cut|power cut => Dirección asistida | corte de alimentación
undervoltage|under-voltage|voltage too low|battery voltage => Dirección asistida | tensión baja
power relay => Dirección asistida | relé de potencia
supply|ignition => Dirección asistida | alimentación
configuration|calibration => Computadora de la dirección | configuración
illumination => Testigo de la dirección asistida
communication error => -
ecu|internal => Computadora de la dirección
'''
CAJA=r'''
^engine ecu$ => Computadora del motor
^sensors supply$ => Caja | alimentación de sus sensores
master cylinder pressure => Sensor de presión de los frenos
worn clutch => Embrague gastado
clutch temp\w* (\d) => Embrague {d} de la caja | temperatura
temperature of the clutch control => Caja | temperatura de la bomba que acciona el embrague
clutch cooling pump => Caja | bomba que enfría el embrague
clutch control pump => Caja | bomba que acciona el embrague
clutch actuator.*position => Actuador del embrague | posición
clutch actuator.*heat => Actuador del embrague | protegido por calor
clutch actuator|^clutch$ => Actuador del embrague
double-clutch mechanism => Mecanismo de doble embrague
(engagement|gear change|gear engagement) actuator.*(position) => Actuador que pone las marchas | posición
(engagement|gear change|gear engagement) actuator => Actuador que pone las marchas
(selection) actuator => Actuador que elige la marcha
actuator position in the gear (engagement|selection) => Actuadores de la caja | posición
actuator position sensors => Actuadores de la caja | alimentación de los sensores
actuators supply => Actuadores de la caja | alimentación
gear selection solenoid => Caja | electroválvula que elige la marcha
gear selection => Caja | selección de la marcha
gear chang(e|ing) control|gear change control => Caja | control del cambio de marcha
does not engage|changing impossible => Caja | no pone la marcha
unwanted => Caja | cambió de marcha sola
input speed => Caja | velocidad de entrada
hydraulic or mechanical|mechanical or hydraulic => Caja | falla hidráulica o mecánica
oil wear => Caja | aceite gastado
oil pressure deficit => Caja | le falta presión de aceite
oil pressure sensor supply => Caja | alimentación del sensor de presión de aceite
clutch oil pressure sensor (\d) => Embrague {d} de la caja | sensor de presión de aceite
pressure regulation \(|line pressure|pressure regulator => Caja | regulación de la presión
additional oil pump => Caja | bomba de aceite adicional
electropump => Caja | motor de la electrobomba
sequence solenoid (\d) => Electroválvula {d} de la caja
exchanger flow => Caja | electroválvula del enfriador de aceite
solenoid valves and regulators => Electroválvulas de la caja | alimentación
shift-lock => Traba de la palanca
or air conditioning or key => -
key ?-?lock => Traba de la llave
start-? ?lock|starting (prevention|prohibition|inhibiting) => Bloqueo de arranque
restarting authoris|starting authorised => Stop & Start | permiso para arrancar
(reduction of (the )?drag|drive reduction|reduction motor) => Caja | reducción del arrastre (punto muerto automático)
multifunction switch|internal mode switch => Caja | contacto de posición de la palanca
one.?touch => Palanca de cambios | modo manual
steering wheel gear|gear shift controls|paddles|gear control at the steering|steering wheel speed control|tap up => Levas de cambio en el volante
gear lever.*supply|lever supply|supply of the gear lever => Palanca de cambios | alimentación
gear lever|gear selector|selector position => Palanca de cambios | posición
manual mode|\bratio\b|\(gear \d|\(reverse gear => Caja | falla en una marcha
programming|initialisation of position => Caja | aprendizaje
power latch|dormant mode|cutting of supply => Computadora de la caja | no se apaga bien
supply|voltage at the terminals|ignition positive => Computadora de la caja | alimentación
identification|configuration|approval|calibration|downloading => Computadora de la caja | configuración
immobiliser => Inmovilizador (llave codificada)
brake => Pedal de freno | interruptor
vehicle speed|wheels speed => Velocidad del vehículo
display => Caja | indicador del tablero
external during the restarting => Falla de afuera de la caja, al volver a arrancar
restarting phase => Caja | al volver a arrancar
ecu|microprocessor => Computadora de la caja
^gearbox$ => Caja
'''
MOTOR=r'''
immobiliser|anti-start => Inmovilizador (llave codificada)
vacuum pump.*maximum => Bomba de vacío del servofreno | anda más de lo esperado
vacuum sensor signal and the activation => Bomba de vacío del servofreno | no coincide con el sensor de vacío
vacuum pump => Bomba de vacío del servofreno
braking (circuit )?vacuum|brake servo => Sensor de vacío del servofreno
braking pressure => Sensor de presión de los frenos
approval number|approval reference|homologation|calibration reference => Computadora del motor | número de homologación
download|configuration function|^configuration$|ecu initialisation|ecu identification|reset => Computadora del motor | configuración
eeprom => Computadora del motor | memoria
^system$ => -
supply to the ecu|supply with|ignition positive|ecu with ignition => Computadora del motor | alimentación
oil ingestion|^engine$ => -
ecu|control unit|system$|monitoring => Computadora del motor
'''
TESTIGO=[(r'abs|esp','Testigo del ABS o del ESP'),(r'coolant','Testigo de temperatura del motor'),(r'stop and service','Testigos STOP y SERVICE del tablero'),(r'mil|diagnostic|warning lamp','Testigo de falla del motor')]
def leer(t):
    r=[]
    for l in t.strip().split('\n'):
        if l.startswith('#') or not l.strip(): continue
        m=re.match(r'(?:\[([a-z ]+)\] )?(.*?) => (.*)$',l); tipos=(m.group(1) or '').split(); que=m.group(3).split(' | ')
        r.append((tipos,re.compile(m.group(2)),que[0].strip(),que[1].strip() if len(que)>1 else ''))
    return r
TABLAS={k:leer(v) for k,v in dict(U=U,R=R,frenos=FRENOS,direccion=DIRECCION,caja=CAJA,motor=MOTOR).items()}
EN_RED=re.compile(r'communicat|\bcan\b|network(?! voltage)|multiplexing|dialogue|flexray|transmitted by the'); NO_RED=re.compile(r'without loss of communication|stopping of the engine|internal \(can\)|communication between the wheel')
CON_ERROR=re.compile(r'operating|information (sent|transmitted)|transmitted by|non coherent|incoherent|signal error|prohibited')
# Devuelve (de qué habla, qué parte). ('',''): sin explicación, a propósito o porque no hay regla
def decir(tipo,codigo,texto):
    t=llano(texto)
    if codigo[:5]=='P0000': return '',''
    orden=(['U'] if codigo[0]=='U' or EN_RED.search(t) and not NO_RED.search(t) else [])+([tipo,'R'] if tipo in('frenos','direccion','caja') else ['R',tipo])
    for k in orden:
        for tipos,e,que,parte in TABLAS[k]:
            if tipos and tipo not in tipos: continue
            m=e.search(t)
            if not m: continue
            if que=='-': return '',''
            d=next((x for x in m.groups() if x and re.match(r'\d$',x)),'') if '{d}' in que+parte else ''
            if '{d}' in que+parte and not d: continue
            if '{lado}' in que+parte and not lado(t): continue
            if que=='%testigo':
                return next((y for x,y in TESTIGO if re.search(x,t)),''),''
            if que=='%rueda':
                l=lado(t)
                if 'solenoid' in t: return 'Electroválvula del ABS de la rueda '+l,'salida' if re.search('exhaust|output|outlet',t) else 'entrada' if re.search('intake|inlet',t) else ''
                if 'sensor' in t: return 'Sensor de velocidad de la rueda '+l,''
                continue
            if que[0]=='@': que=RED+que[1:]; parte=parte or ('manda datos con error' if CON_ERROR.search(t) else '')
            return que.replace('{d}',d).replace('{lado}',lado(t)),parte.replace('{d}',d).replace('{lado}',lado(t).replace('delantera ','').replace('trasera ',''))
    return None

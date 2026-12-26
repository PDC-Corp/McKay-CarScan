#!/usr/bin/env python3
"""Arma app/datos/codigos-fiat50.tsv: los errores de la carrocería de los Fiat con el motor en la línea vieja (Palio, Siena, Punto), por la red de 50.

Qué quiere decir cada código sale de PSA-RE (Apache 2.0), diag/FIAT.full/BSI/NBC/dtcs.yml: la carrocería del Ducato, que contesta en la misma dirección (7B0:04 y 7C0)
y habla igual. Los textos están escritos de nuevo, en castellano de acá. Lo que se vio en un auto leído con la app va con «palio».
Uso: python3 herramientas/modulos/armar_fiat50.py [carpeta de PSA-RE, para controlar que no falte ninguno]
"""
import os, re, sys
AQUI = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
AIRBAG = 'Poné el contacto y mirá la luz del airbag: tiene que prender unos segundos y apagarse. Si no prende nunca, o si queda prendida, hacelo revisar.'
L = [
 # código, qué es, gravedad, en palabras simples, de dónde
 ('B1001', 'Falla interna de la computadora de la carrocería', 'problema', '', ''),
 ('B1002', 'Antena que reconoce la llave', 'atencion', 'Puede fallar el arranque porque el auto no reconoce la llave.', ''),
 ('B1003', 'Chip de la llave', 'atencion', 'Puede fallar el arranque porque el auto no reconoce la llave.', ''),
 ('B1004', 'Comunicación entre la carrocería y sus accesorios', 'atencion', '', ''),
 ('B1005', 'Tensión de la batería', 'atencion', 'La carrocería vio una tensión rara en la batería. Puede haber quedado de una batería floja o desconectada: fijate cuánto da con el motor apagado y en marcha.', 'palio'),
 ('B1006', 'Medidor de nafta del tanque', 'atencion', 'La aguja de la nafta puede marcar mal.', ''),
 ('B1007', 'Luces de giro izquierdas', 'atencion', 'Fijate si prenden las tres.', ''),
 ('B1008', 'Luces de giro derechas', 'atencion', 'Fijate si prenden las tres.', ''),
 ('B1009', 'Luces de posición izquierdas', 'atencion', 'Fijate si hay una lamparita quemada.', ''),
 ('B100A', 'Luces de posición derechas', 'atencion', 'Fijate si hay una lamparita quemada.', ''),
 ('B100B', 'Luz de marcha atrás', 'atencion', 'Fijate si hay una lamparita quemada.', ''),
 ('B100D', 'Relé de los antiniebla delanteros', 'atencion', '', ''),
 ('B100E', 'Relé del desempañador de la luneta', 'atencion', '', ''),
 ('B100F', 'Relé de las luces altas', 'atencion', '', ''),
 ('B1010', 'Relé del lavafaros', 'atencion', '', ''),
 ('B1011', 'Relé que alimenta los levantavidrios, el techo y los espejos', 'atencion', '', ''),
 ('B1012', 'No hay comunicación con la alarma', 'atencion', '', ''),
 ('B1014', 'Sensor de la alarma que avisa si levantan el auto', 'atencion', '', ''),
 ('B1015', 'Luz de la patente', 'atencion', 'Fijate si prenden las lamparitas que alumbran la patente. En el Palio que se leyó había una quemada.', 'palio'),
 ('B1016', 'Luces de freno', 'problema', 'Que alguien mire atrás mientras pisás el freno.', ''),
 ('B1017', 'Luz de techo de adelante', 'atencion', '', ''),
 ('B1018', 'Luz de techo de atrás', 'atencion', '', ''),
 ('B1019', 'Luz del baúl', 'atencion', '', ''),
 ('B101A', 'Luz de las puertas', 'atencion', '', ''),
 ('B101B', 'Fusible de las luces de freno', 'problema', 'Que alguien mire atrás mientras pisás el freno.', ''),
 ('B101C', 'Relé de las luces bajas', 'atencion', '', ''),
 ('B101D', 'No hay comunicación con el sensor de luz', 'atencion', '', ''),
 ('B101E', 'No hay comunicación con el sensor de lluvia', 'atencion', '', ''),
 ('B101F', 'Dato de la velocidad del auto', 'atencion', '', ''),
 ('B1020', 'Dato de la carga del alternador', 'atencion', 'Fijate si la batería carga con el motor en marcha.', ''),
 ('B1021', 'Relé del limpiaparabrisas, velocidad baja', 'atencion', '', ''),
 ('B1022', 'Relé del limpiaparabrisas, velocidad alta', 'atencion', '', ''),
 ('B1023', 'Relé de la bomba del lavaparabrisas', 'atencion', '', ''),
 ('B1024', 'Palanca del limpiaparabrisas', 'atencion', '', ''),
 ('B1025', 'Palanca de las luces altas', 'atencion', '', ''),
 ('B1026', 'Aviso del nivel del líquido de frenos', 'problema', 'Abrí el capot y mirá el nivel del líquido de frenos.', ''),
 ('B1027', 'Posición de la cerradura del conductor', 'atencion', '', ''),
 ('B1028', 'Temperatura de afuera', 'atencion', '', ''),
 ('B1029', 'Relé que destraba las puertas', 'atencion', '', ''),
 ('B102A', 'Relé que traba las puertas de adelante', 'atencion', '', ''),
 ('B102B', 'Relé que traba el baúl o la parte de carga', 'atencion', '', ''),
 ('B102C', 'Relé de la doble traba de las puertas', 'atencion', '', ''),
 ('B102D', 'Luz de giro delantera izquierda', 'atencion', 'Fijate si hay una lamparita quemada.', ''),
 ('B102E', 'Luz de giro delantera derecha', 'atencion', 'Fijate si hay una lamparita quemada.', ''),
 ('B1031', 'Iluminación del tablero', 'atencion', '', ''),
 ('U1600', 'El motor y la carrocería no coinciden en el código de la llave', 'problema', 'Puede no arrancar. Pasa también si cambiaron una de las dos computadoras.', ''),
 ('U1601', 'No hay comunicación por la red del motor y los frenos', 'problema', '', ''),
 ('U1602', 'No hay comunicación por la red del tablero y la carrocería', 'problema', '', ''),
 ('U1603', 'La computadora del motor no contesta al control de la llave', 'problema', 'Puede no arrancar.', ''),
 ('U1701', 'No hay comunicación con la computadora del motor', 'atencion', '', ''),
 ('U1703', 'No hay comunicación con el tablero', 'atencion', '', ''),
 ('U1705', 'No hay comunicación con la radio', 'info', 'Es común si le cambiaron la radio de fábrica por otra.', ''),
 ('U1706', 'No hay comunicación con los frenos (ABS)', 'problema', 'Poné el contacto y mirá la luz del ABS: tiene que prender unos segundos y apagarse.', ''),
 ('U1707', 'No hay comunicación con el teléfono o el navegador de fábrica', 'info', '', ''),
 ('U1710', 'No hay comunicación con el aire acondicionado', 'atencion', '', ''),
 ('U1711', 'No hay comunicación con la caja automática', 'atencion', '', ''),
 ('U1712', 'No hay comunicación con el sensor del volante', 'atencion', '', ''),
 ('U1715', 'No hay comunicación con el sensor del control de estabilidad', 'atencion', '', ''),
 ('U1722', 'No hay comunicación con la palanca de cambios', 'atencion', '', ''),
 ('U1724', 'No hay comunicación con los sensores de estacionamiento', 'atencion', '', ''),
 ('U1726', 'No hay comunicación con la computadora del airbag', 'atencion', AIRBAG, 'palio'),
 ('U1727', 'No hay comunicación con la suspensión neumática', 'atencion', '', ''),
]
if len(sys.argv) > 1:
    hay = set(re.findall(r"^'?([BCPU][0-9A-F]{4})'?:", open(os.path.join(sys.argv[1], 'diag/FIAT.full/BSI/NBC/dtcs.yml'), encoding='utf-8').read(), re.M)); mios = {x[0] for x in L}
    print('en PSA-RE', len(hay), 'faltan acá', sorted(hay - mios), 'de más', sorted(mios - hay))
assert len({x[0] for x in L}) == len(L)
cab = ('# McKay CarScan - errores de la carrocería de los Fiat con el motor en la línea vieja (Palio, Siena, Punto). Armado con herramientas/modulos/armar_fiat50.py (no editar a mano).\n'
       '# El significado sale de PSA-RE (https://github.com/prototux/PSA-RE, Apache 2.0): la carrocería del Ducato, que contesta en la misma dirección. Textos escritos de nuevo.\n'
       '# visto: palio = lo dio el Palio 2017 que se leyó con la app (26/12/2026). B1015 no está en PSA-RE: el Palio tenía una lamparita de la patente quemada.\n'
       '# codigo\ttitulo\tgravedad\texplicacion\tvisto\n')
open(os.path.join(AQUI, 'app/datos/codigos-fiat50.tsv'), 'wb').write(b'\xef\xbb\xbf' + (cab + ''.join('\t'.join(x) + '\n' for x in L)).encode('utf-8'))
print(len(L), 'códigos')

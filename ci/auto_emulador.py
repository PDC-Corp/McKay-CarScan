"""MCKAY CARSCAN - arranca ELM327-emulator (Ircama, CC BY-NC-SA 4.0) con un auto de prueba.
Se usa SOLO en las pruebas automáticas: no va dentro de la app.
Uso: python auto_emulador.py <sano|fallas> <puerto TCP>
"""
import sys

import elm.obd_message as om
from elm import main

escenario = sys.argv[1]
puerto = sys.argv[2]
if escenario == 'fallas':
    om.DTC_STORED[:] = ['0420', '0171', '0301']
    om.DTC_PENDING[:] = ['0300']
    om.DTC_PERMANENT[:] = ['0420']
sys.argv = ['elm', '-n', puerto, '-s', 'car']   # se deja la entrada abierta para que no se cierre
sys.exit(main())

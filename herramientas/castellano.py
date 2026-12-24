"""MCKAY CARSCAN - deja los títulos de los códigos en castellano de Argentina. Lo usan armar_codigos.py y modulos/armar_marca.py."""
import re

CAMBIOS = [
    (r'\bAltavoz\b', 'Parlante'), (r'\baltavoz\b', 'parlante'), (r'\blos elevalunas eléctricos\b', 'los levantavidrios eléctricos'), (r'\belevalunas\b', 'levantavidrios'),
    (r'\braíl\b', 'riel'), (r'\bvídeo\b', 'video'), (r'\bretrovisor\b(?! interior)', 'espejo'), (r'\bespejo espejo\b', 'espejo'),
    (r'\b([Ll])lave con mando\b', r'\1lave con control'), (r'\bmandos de los levanta', 'control de los levanta'), (r'\bLuz de carretera\b', 'Luz alta'), (r'\bluz de carretera\b', 'luz alta'),
    (r'\blos cubiertas\b', 'las cubiertas'), (r'\bFalla guardado\b', 'Falla guardada'), (r'\bfalla mecánico\b', 'falla mecánica'),
    (r'\b(Falla de encendido del cilindro \d+) detectado\b', r'\1'), (r'\b((?:Presión|Tensión|Temperatura|Corriente)\b.*) - demasiado bajo\b', r'\1 - demasiado baja'), (r'\b((?:Presión|Tensión|Temperatura|Corriente)\b.*) - demasiado alto\b', r'\1 - demasiado alta'),
    (r'\b[Mm]onitoreo de presión de neumáticos\b', 'monitoreo de presión de las cubiertas'), (r'\bpresión de(l)? neumáticos?\b', r'presión de la cubierta'), (r'\bPresión de neumáticos baja\b', 'Presión de las cubiertas baja'), (r'\bDiámetro de neumático\b', 'Diámetro de la cubierta'),
    (r'\bmonitor de presión de la cubierta\b', 'monitor de presión de las cubiertas'),
]
# "sensor de velocidad de rueda delantero derecho" -> "de la rueda delantera derecha"
LUGAR = {'delantero': 'delantera', 'trasero': 'trasera', 'izquierdo': 'izquierda', 'derecho': 'derecha'}


def criollo(t):
    for a, b in CAMBIOS:
        t = re.sub(a, b, t)
    def lado(m):
        return m.group(1) + ' la ' + m.group(2) + ''.join(' ' + LUGAR.get(x, x) for x in m.group(3).split())
    t = re.sub(r'\b(de) (?:la )?(rueda|cubierta)((?: (?:delantero|trasero|izquierdo|derecho))+)\b', lado, t)
    t = re.sub(r'\b(de) la (cubierta)((?: (?:delantero|trasero|izquierdo|derecho))+)\b', lado, t)
    return t

#!/usr/bin/env python3
"""MCKAY CARSCAN - genera los planos de los dibujos (auto, hatchback, pickup y motores) en app/datos/dibujos/.

Cada plano es una lista de figuras ya proyectadas en 3/4 (estilo "plano técnico"). La app (Dibujos.cs) las dibuja
en el mismo orden y pinta las piezas marcadas con una zona (motor, caja, escape...) según lo que informó el auto.
Este mismo script hace una vista previa en PNG para revisar cómo quedan.

Formato, una figura por línea:
  poly <estilo> <zona|-> x,y x,y ...      polígono cerrado
  linea <estilo> <zona|-> x,y x,y ...     línea abierta
  elipse <estilo> <zona|-> cx,cy rx,ry
  ancla <zona> x,y arriba|abajo           donde apunta la etiqueta de la zona
  tam <ancho> <alto>                      tamaño del lienzo
"""
import math
import os
import sys

RAIZ = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
SALIDA = os.path.join(RAIZ, 'app', 'datos', 'dibujos')


class Plano:
    def __init__(self, ox, oy, dx, dy, ancho, alto):
        self.ox, self.oy, self.dx, self.dy = ox, oy, dx, dy
        self.figs = []
        self.tam = (ancho, alto)

    def p(self, x, y, z=0.0):
        return (round(self.ox + x + self.dx * z, 1), round(self.oy + y + self.dy * z, 1))

    def poly(self, estilo, pts, zona='-'):
        self.figs.append(('poly', estilo, zona, pts))

    def linea(self, estilo, pts, zona='-'):
        self.figs.append(('linea', estilo, zona, pts))

    def elipse(self, estilo, c, rx, ry, zona='-'):
        self.figs.append(('elipse', estilo, zona, [c, (rx, ry)]))

    def ancla(self, zona, pt, lado):
        self.figs.append(('ancla', zona, lado, [pt]))

    def caja3d(self, estilo, zona, x0, y0, x1, y1, z0, z1):
        """Caja en 3D (pieza interna): cara de atrás, techo, costado y frente."""
        P = self.p
        self.poly(estilo, [P(x0, y0, z1), P(x1, y0, z1), P(x1, y1, z1), P(x0, y1, z1)], zona)
        self.poly(estilo, [P(x0, y0, z0), P(x1, y0, z0), P(x1, y0, z1), P(x0, y0, z1)], zona)
        self.poly(estilo, [P(x1, y0, z0), P(x1, y1, z0), P(x1, y1, z1), P(x1, y0, z1)], zona)
        self.poly(estilo, [P(x0, y0, z0), P(x1, y0, z0), P(x1, y1, z0), P(x0, y1, z0)], zona)

    def guardar(self, nombre):
        os.makedirs(SALIDA, exist_ok=True)
        with open(os.path.join(SALIDA, nombre + '.txt'), 'w', encoding='utf-8', newline='\n') as f:
            f.write('# McKay CarScan - plano generado por herramientas/dibujos/generar.py (no editar a mano)\n')
            f.write('tam %d %d\n' % self.tam)
            for tipo, a, b, pts in self.figs:
                if tipo == 'ancla':
                    f.write('ancla %s %s,%s %s\n' % (a, pts[0][0], pts[0][1], b))
                else:
                    f.write('%s %s %s %s\n' % (tipo, a, b, ' '.join('%s,%s' % q for q in pts)))


def arco(cx, cy, r, a0, a1, n=10):
    """Puntos de un arco (grados, 0 = derecha, sentido antihorario en pantalla: y hacia arriba es negativo)."""
    return [(cx + r * math.cos(math.radians(a0 + (a1 - a0) * i / n)), cy - r * math.sin(math.radians(a0 + (a1 - a0) * i / n))) for i in range(n + 1)]


# ------------------------------------------------------------------ carrocerías
# Perfil lateral (x hacia el frente, y hacia arriba negativo, piso de la carrocería en y = -piso)
MODELOS = {
    # medidas aproximadas en cm de autos reales (sedán tipo Corolla/Cronos, hatch tipo Gol/208/Onix)
    'sedan': dict(
        largo=430, piso=14, ruedas=[(88, 0, 29), (336, 0, 29)], arco=34,
        techo=[(0, -22), (1, -44), (6, -56), (20, -62), (70, -64), (92, -78), (120, -104), (146, -116), (170, -118), (250, -118), (270, -112),
               (300, -90), (328, -70), (352, -64), (390, -58), (416, -52), (428, -44), (430, -34), (430, -20)],
        ventanas=[[(118, -68), (136, -100), (152, -110), (206, -110), (206, -68)], [(214, -68), (214, -110), (260, -110), (276, -104), (300, -80), (310, -68)]],
        puertas=[(110, -66, -16), (210, -68, -16), (316, -66, -18)], manijas=[(170, -58), (266, -58)],
        espejo=(310, -70), faro=[(410, -54), (426, -46), (427, -40), (404, -46)], trasera=[(1, -44), (8, -55), (18, -54), (3, -38)],
        comp=dict(motor=(340, -60, 410, -26), caja=(306, -46, 340, -22), cat=(262, -16, 300, -6), silen=(36, -16, 92, -6),
                  tanque=(104, -28, 170, -16), bateria=(394, -58, 412, -46), volante=(296, -74), modulo=(244, -60)),
    ),
    'hatchback': dict(
        largo=390, piso=14, ruedas=[(64, 0, 29), (310, 0, 29)], arco=34,
        techo=[(0, -20), (1, -48), (6, -60), (14, -86), (26, -106), (44, -116), (70, -118), (200, -118), (222, -114),
               (250, -94), (278, -70), (300, -62), (340, -56), (370, -50), (384, -44), (390, -34), (390, -20)],
        ventanas=[[(34, -66), (36, -100), (48, -108), (110, -110), (110, -66)], [(118, -66), (118, -110), (198, -110), (218, -106), (244, -86), (258, -66)]],
        puertas=[(114, -64, -16), (264, -62, -18)], manijas=[(172, -58)],
        espejo=(258, -66), faro=[(372, -50), (386, -43), (387, -37), (368, -42)], trasera=[(1, -48), (6, -60), (12, -56), (3, -44)],
        comp=dict(motor=(296, -56, 364, -24), caja=(266, -44, 296, -20), cat=(220, -16, 256, -6), silen=(24, -16, 70, -6),
                  tanque=(84, -28, 140, -16), bateria=(348, -54, 366, -42), volante=(246, -70), modulo=(200, -60)),
    ),
    # pickup chica (Saveiro, Strada, Montana, Oroch): cabina simple y caja corta, sobre base de auto
    'pickupchica': dict(
        largo=440, piso=16, ruedas=[(70, 2, 29), (340, 2, 29)], arco=34,
        techo=[(0, -26), (0, -70), (4, -74), (196, -74), (198, -112), (206, -120), (218, -122), (262, -122), (276, -118),
               (300, -96), (324, -74), (360, -68), (400, -62), (424, -56), (436, -48), (440, -36), (438, -24)],
        ventanas=[[(214, -78), (214, -114), (264, -114), (274, -110), (296, -90), (306, -78)]],
        puertas=[(208, -76, -18), (312, -74, -20)], manijas=[(250, -66)],
        espejo=(306, -80), faro=[(422, -58), (436, -48), (437, -42), (418, -48)], trasera=[(0, -68), (5, -68), (5, -50), (0, -50)],
        comp=dict(motor=(334, -66, 420, -30), caja=(302, -50, 334, -24), cat=(250, -22, 290, -10), silen=(30, -22, 80, -10),
                  tanque=(176, -36, 236, -22), bateria=(404, -64, 422, -52), volante=(300, -84), modulo=(250, -70)),
        caja_carga=(6, -74, 194),
    ),
    # utilitario (Kangoo, Partner, Berlingo): techo alto y frente corto
    'utilitario': dict(
        largo=420, piso=16, ruedas=[(72, 2, 29), (338, 2, 29)], arco=34,
        techo=[(0, -26), (0, -126), (4, -136), (14, -140), (250, -140), (266, -134), (300, -100), (320, -80), (360, -72), (396, -66),
               (414, -58), (420, -46), (419, -26)],
        ventanas=[[(20, -84), (20, -128), (140, -128), (140, -84)], [(150, -84), (150, -128), (246, -128), (262, -122), (292, -94), (300, -84)]],
        puertas=[(146, -82, -18), (304, -80, -20), (90, -82, -18)], manijas=[(200, -72), (110, -72)],
        espejo=(300, -86), faro=[(402, -68), (416, -58), (417, -52), (398, -58)], trasera=[(1, -80), (6, -80), (6, -60), (1, -60)],
        comp=dict(motor=(318, -70, 404, -34), caja=(288, -54, 318, -28), cat=(240, -24, 278, -12), silen=(34, -24, 84, -12),
                  tanque=(110, -38, 170, -24), bateria=(386, -68, 404, -56), volante=(288, -92), modulo=(236, -76)),
    ),
    'suv': dict(
        largo=400, piso=24, ruedas=[(78, 4, 31), (316, 4, 31)], arco=36,
        techo=[(0, -30), (1, -70), (6, -96), (20, -116), (40, -124), (70, -127), (236, -127), (256, -122),
               (280, -100), (304, -80), (336, -75), (366, -70), (386, -63), (397, -54), (400, -42), (399, -30)],
        ventanas=[[(30, -82), (34, -112), (48, -119), (120, -120), (120, -82)], [(128, -82), (128, -120), (232, -120), (250, -116), (272, -96), (286, -82)]],
        puertas=[(124, -80, -24), (292, -78, -26)], manijas=[(184, -72)],
        espejo=(284, -84), faro=[(380, -66), (396, -56), (397, -50), (376, -56)], trasera=[(1, -68), (6, -92), (12, -84), (3, -60)],
        comp=dict(motor=(310, -68, 382, -34), caja=(276, -54, 310, -30), cat=(232, -26, 270, -14), silen=(30, -26, 82, -14),
                  tanque=(96, -38, 156, -24), bateria=(364, -66, 382, -54), volante=(272, -84), modulo=(222, -72)),
    ),
    'pickup': dict(
        largo=432, piso=22, ruedas=[(92, 4, 34), (350, 4, 34)], arco=39,
        techo=[(0, -30), (0, -76), (4, -80), (168, -80), (170, -122), (178, -131), (190, -134), (280, -134), (294, -130),
               (316, -108), (336, -90), (366, -86), (402, -82), (422, -76), (430, -66), (432, -44), (430, -30)],
        ventanas=[[(184, -84), (184, -124), (192, -128), (234, -128), (234, -84)], [(242, -84), (242, -128), (282, -128), (292, -124), (312, -100), (322, -88)]],
        puertas=[(238, -82, -24), (330, -86, -26)], manijas=[(222, -74), (300, -74)],
        espejo=(322, -92), faro=[(414, -80), (430, -66), (430, -58), (410, -64)], trasera=[(0, -72), (6, -72), (6, -56), (0, -56)],
        comp=dict(motor=(340, -78, 420, -34), caja=(300, -54, 340, -28), cat=(244, -26, 286, -14), silen=(34, -26, 92, -14),
                  tanque=(176, -40, 236, -26), bateria=(398, -76, 418, -62), volante=(310, -94), modulo=(256, -74)),
        caja_carga=(6, -80, 166),
    ),
}


def carroceria(nombre):
    m = MODELOS[nombre]
    largo, piso = m['largo'], m['piso']
    ox, oy, dx, dy = 60, 190, 46, -27   # profundidad en 3/4 más corta: se parece más a una foto de costado
    pl = Plano(ox, oy, dx, dy, largo + dx + 140, 268)
    # perfil completo: parte de arriba + parte de abajo con los pasos de rueda
    abajo = [(largo - 2, -piso)]
    for rx, ry, rr in sorted(m['ruedas'], key=lambda r: -r[0]):
        R = m['arco']
        h = piso + ry   # altura del piso sobre el centro de la rueda
        a = math.degrees(math.asin(min(1, h / R)))
        abajo.append((rx + math.sqrt(max(0, R * R - h * h)), -piso))
        abajo += arco(rx, ry, R, a, 180 - a, 12)[1:-1]
        abajo.append((rx - math.sqrt(max(0, R * R - h * h)), -piso))
    abajo.append((2, -piso))
    perfil = m['techo'] + abajo
    P = lambda x, y, z=0.0: pl.p(x, y, z)
    cerca = [P(x, y) for x, y in perfil]
    lejos = [P(x, y, 1) for x, y in perfil]

    # sombra
    pl.elipse('sombra', P(largo / 2, 8, 0.5), largo * 0.62, 26)
    # ruedas del lado de allá
    for rx, ry, rr in m['ruedas']:
        pl.elipse('rueda-lejos', P(rx, ry, 1), rr, rr)
    pl.poly('cuerpo-lejos', lejos)

    # piezas internas (se ven a través de la carrocería, como en un plano)
    c = m['comp']
    mx0, my0, mx1, my1 = c['motor']
    pl.caja3d('pieza', 'motor', mx0, my0, mx1, my1, 0.22, 0.78)
    # tapa de válvulas y bobinas sobre el motor
    for i in range(4):
        xx = mx0 + 10 + i * (mx1 - mx0 - 20) / 3
        pl.elipse('pieza-detalle', P(xx, my0, 0.5), 4, 2.4, 'motor')
    cx0, cy0, cx1, cy1 = c['caja']
    pl.poly('pieza', [P(cx0, cy0, 0.32), P(cx1, cy0 - 4, 0.32), P(cx1, cy1, 0.32), P(cx0 + 6, cy1, 0.32)], 'caja')
    pl.poly('pieza', [P(cx0, cy0, 0.32), P(cx1, cy0 - 4, 0.32), P(cx1, cy0 - 4, 0.68), P(cx0, cy0, 0.68)], 'caja')
    tx0, ty0, tx1, ty1 = c['tanque']
    pl.caja3d('pieza', 'tanque', tx0, ty0, tx1, ty1, 0.2, 0.8)
    # escape: del motor al catalizador, al silenciador y a la cola
    ex0, ey0, ex1, ey1 = c['cat']
    sx0, sy0, sx1, sy1 = c['silen']
    yt = (ey0 + ey1) / 2
    pl.linea('caño', [P(mx0 + 8, my1, 0.62), P(mx0 - 6, yt, 0.62), P(ex1, yt, 0.62)], 'escape')
    pl.caja3d('pieza', 'escape', ex0, ey0, ex1, ey1, 0.5, 0.74)
    pl.linea('caño', [P(ex0, yt, 0.62), P(sx1, yt, 0.62)], 'escape')
    pl.caja3d('pieza', 'escape', sx0, sy0, sx1, sy1, 0.4, 0.8)
    pl.linea('caño', [P(sx0, yt, 0.62), P(-8, yt + 2, 0.62)], 'escape')
    bx0, by0, bx1, by1 = c['bateria']
    pl.caja3d('pieza', 'bateria', bx0, by0, bx1, by1, 0.08, 0.3)
    # módulo central y red (línea de puntos que une las computadoras)
    vx, vy = c['volante']
    gx, gy = c['modulo']
    pl.caja3d('pieza', 'red', gx - 10, gy - 6, gx + 10, gy + 4, 0.42, 0.58)
    pl.linea('red', [P(mx0, (my0 + my1) / 2, 0.5), P(gx + 10, gy, 0.5), P(gx - 10, gy, 0.5), P(tx1, ty0, 0.5), P(30, -40, 0.5)], 'red')
    # volante con airbag
    pl.elipse('pieza', P(vx, vy, 0.24), 9, 11, 'airbag')
    pl.linea('detalle', [P(vx + 4, vy + 10, 0.24), P(vx + 16, vy + 16, 0.24)])

    # caras de techo, capot, baúl y frentes (extrusión), con luz según la inclinación
    n = len(perfil)
    for i in range(n):
        (ax, ay), (bx, by) = perfil[i], perfil[(i + 1) % n]
        ex, ey = bx - ax, by - ay
        nx, ny = ey, -ex
        if ny >= -0.01 and nx <= 0:
            continue
        luz = max(0.0, (-ny * 0.8 + nx * 0.35) / (math.hypot(nx, ny) or 1))
        pl.poly('cara:%.2f' % luz, [cerca[i], cerca[(i + 1) % n], lejos[(i + 1) % n], lejos[i]])
    if m.get('caja_carga'):
        # interior de la caja de carga
        kx0, ky, kx1 = m['caja_carga']
        pl.poly('cara:0.15', [P(kx0, ky, 0.06), P(kx1, ky, 0.06), P(kx1, ky, 0.94), P(kx0, ky, 0.94)])
        pl.linea('detalle', [P(kx0, ky, 0.06), P(kx0, -36, 0.06)])
    # frente: parrilla
    fx = largo
    for k in range(4):
        z = 0.22 + k * 0.17
        pl.linea('detalle', [P(fx, -46, z), P(fx, -32, z)])
    pl.poly('vidrio', [P(fx, -48, 0.2), P(fx, -48, 0.8), P(fx, -30, 0.8), P(fx, -30, 0.2)])
    # paragolpes
    pl.linea('detalle', [P(0, -30), P(largo, -30)])

    # lado de acá
    pl.poly('cuerpo-cerca', cerca)
    for w in m['ventanas']:
        pl.poly('vidrio', [P(x, y) for x, y in w])
    for x, y0, y1 in m['puertas']:
        pl.linea('detalle', [P(x, y0), P(x + 2, y1)])
    for x, y in m['manijas']:
        pl.poly('detalle-lleno', [P(x, y), P(x + 12, y), P(x + 12, y + 3), P(x, y + 3)])
    ex, ey = m['espejo']
    pl.poly('cuerpo-cerca', [P(ex, ey), P(ex + 12, ey - 2), P(ex + 12, ey + 7), P(ex + 2, ey + 8)])
    pl.poly('faro', [P(x, y) for x, y in m['faro']])
    pl.poly('trasera', [P(x, y) for x, y in m['trasera']])
    pl.linea('detalle', [P(4, -40), P(largo - 6, -40)])
    # ruedas del lado de acá: cubierta, llanta con 5 rayos y disco de freno
    for rx, ry, rr in m['ruedas']:
        ctr = P(rx, ry)
        pl.elipse('rueda', ctr, rr, rr)
        pl.elipse('llanta', ctr, rr * 0.62, rr * 0.62)
        pl.elipse('pieza', ctr, rr * 0.36, rr * 0.36, 'frenos')
        for k in range(5):
            a = math.radians(90 + k * 72)
            pl.linea('llanta', [(ctr[0] + rr * 0.14 * math.cos(a), ctr[1] - rr * 0.14 * math.sin(a)), (ctr[0] + rr * 0.6 * math.cos(a), ctr[1] - rr * 0.6 * math.sin(a))])
        pl.elipse('llanta', ctr, rr * 0.12, rr * 0.12)

    # anclas de las etiquetas (centro de cada pieza)
    pl.ancla('motor', P((mx0 + mx1) / 2, (my0 + my1) / 2, 0.5), 'arriba')
    pl.ancla('bateria', P((bx0 + bx1) / 2, (by0 + by1) / 2, 0.2), 'arriba')
    pl.ancla('airbag', P(vx, vy, 0.24), 'arriba')
    pl.ancla('red', P(gx, gy, 0.5), 'arriba')
    pl.ancla('caja', P((cx0 + cx1) / 2, (cy0 + cy1) / 2, 0.5), 'abajo')
    pl.ancla('escape', P((ex0 + ex1) / 2, (ey0 + ey1) / 2, 0.62), 'abajo')
    pl.ancla('tanque', P((tx0 + tx1) / 2, (ty0 + ty1) / 2, 0.5), 'abajo')
    rx, ry, rr = m['ruedas'][0]
    pl.ancla('frenos', P(rx, ry), 'abajo')
    pl.guardar(nombre)
    return pl


# ------------------------------------------------------------------ motor
def solido(pl, estilo, zona, x0, y0, x1, y1, z0, z1):
    """Caja maciza vista desde adelante, arriba y a la derecha: solo las caras que se ven."""
    P = pl.p
    pl.poly(estilo + '-techo', [P(x0, y0, z0), P(x1, y0, z0), P(x1, y0, z1), P(x0, y0, z1)], zona)
    pl.poly(estilo + '-lado', [P(x1, y0, z0), P(x1, y1, z0), P(x1, y1, z1), P(x1, y0, z1)], zona)
    pl.poly(estilo + '-frente', [P(x0, y0, z0), P(x1, y0, z0), P(x1, y1, z0), P(x0, y1, z0)], zona)


def motor(cil):
    paso = 48 if cil <= 4 else 40
    largo = 44 + cil * paso
    ox, oy, dx, dy = 30, 236, 80, -46
    pl = Plano(ox, oy, dx, dy, largo + dx + 70, 272)
    P = lambda x, y, z=0.0: pl.p(x, y, z)
    pl.elipse('sombra', P(largo / 2, 4, 0.5), largo * 0.62, 18)
    # admisión (del lado de allá): pleno y un tubo por cilindro hacia la tapa
    solido(pl, 'macizo', '-', 18, -146, largo - 18, -132, 0.98, 1.16)
    for i in range(cil):
        x = 32 + i * paso
        pl.linea('caño', [P(x, -140, 0.98), P(x, -146, 0.9), P(x, -150, 0.8)])
    # cárter, bloque y tapa de cilindros
    solido(pl, 'macizo', '-', 16, -26, largo - 16, 0, 0.18, 0.82)
    solido(pl, 'macizo', '-', 0, -116, largo, -26, 0.0, 1.0)
    solido(pl, 'macizo', '-', 4, -138, largo - 4, -116, 0.08, 0.92)
    # tapa de válvulas con nervios
    solido(pl, 'tapa', '-', 12, -154, largo - 12, -138, 0.2, 0.8)
    for k in range(1, 6):
        z = 0.2 + k * 0.6 / 6
        pl.linea('detalle', [P(16, -154, z), P(largo - 16, -154, z)])
    # bobinas (una por cilindro): se pintan según las fallas de ese cilindro
    for i in range(cil):
        x = 32 + i * paso
        zc = 'cil%d' % (i + 1)
        pl.poly('pieza', [P(x - 7, -154, 0.5), P(x + 7, -154, 0.5), P(x + 7, -172, 0.5), P(x - 7, -172, 0.5)], zc)
        pl.elipse('pieza', P(x, -172, 0.5), 7, 3.2, zc)
    # frente del motor: polea del cigüeñal, polea del árbol de levas y correa
    fx = largo
    pl.elipse('polea', P(fx, -46, 0.5), 11, 17)
    pl.elipse('detalle', P(fx, -46, 0.5), 4, 6)
    pl.elipse('polea', P(fx, -126, 0.5), 8, 12)
    pl.linea('detalle', [P(fx, -63, 0.42), P(fx, -138, 0.44)])
    pl.linea('detalle', [P(fx, -29, 0.58), P(fx, -114, 0.56)])
    # cilindros en corte sobre la cara de acá: camisa, pistón con aros, biela y cigüeñal
    for i in range(cil):
        x = 32 + i * paso
        zc = 'cil%d' % (i + 1)
        pl.poly('cilindro', [P(x - 16, -104), P(x + 16, -104), P(x + 16, -46), P(x - 16, -46)], zc)
        pl.poly('piston', [P(x - 14, -88), P(x + 14, -88), P(x + 14, -68), P(x - 14, -68)], zc)
        pl.linea('detalle', [P(x - 14, -84), P(x + 14, -84)])
        pl.linea('detalle', [P(x - 14, -80), P(x + 14, -80)])
        pl.linea('biela', [P(x, -72), P(x + 5, -36)])
        pl.ancla(zc, P(x, -96), 'abajo')
    pl.linea('biela', [P(14, -36), P(largo - 6, -36)])
    # múltiple de escape (del lado de acá, a la altura de la tapa)
    for i in range(cil):
        x = 32 + i * paso
        pl.linea('caño', [P(x, -130, 0.0), P(x + 4, -124, -0.08)])
    pl.linea('caño', [P(28, -122, -0.08), P(largo - 8, -122, -0.08), P(largo + 10, -108, -0.08)])
    pl.guardar('motor%d' % cil)
    return pl


def motor_v(cil):
    n = cil // 2
    paso = 48
    largo = 44 + n * paso
    ox, oy, dx, dy = 40, 236, 90, -52
    pl = Plano(ox, oy, dx, dy, largo + dx + 90, 280)
    P = lambda x, y, z=0.0: pl.p(x, y, z)
    pl.elipse('sombra', P(largo / 2, 4, 0.5), largo * 0.66, 20)
    solido(pl, 'macizo', '-', 16, -26, largo - 16, 0, 0.2, 0.8)            # cárter
    solido(pl, 'macizo', '-', 0, -96, largo, -26, 0.12, 0.88)              # bloque
    # banco de allá: tapa de cilindros, tapa de válvulas y bobinas (cilindros n+1..2n)
    solido(pl, 'macizo', '-', 4, -128, largo - 4, -96, 0.66, 1.12)
    solido(pl, 'tapa', '-', 12, -142, largo - 12, -128, 0.72, 1.06)
    for i in range(n):
        x = 32 + i * paso
        zc = 'cil%d' % (n + i + 1)
        pl.poly('pieza', [P(x - 7, -142, 0.9), P(x + 7, -142, 0.9), P(x + 7, -158, 0.9), P(x - 7, -158, 0.9)], zc)
        pl.elipse('pieza', P(x, -158, 0.9), 7, 3.2, zc)
        pl.ancla(zc, P(x, -150, 0.9), 'arriba')
    # admisión en el medio de la V
    solido(pl, 'tapa', '-', 18, -122, largo - 18, -100, 0.4, 0.6)
    # banco de acá (cilindros 1..n)
    solido(pl, 'macizo', '-', 4, -128, largo - 4, -96, -0.12, 0.34)
    solido(pl, 'tapa', '-', 12, -142, largo - 12, -128, -0.06, 0.28)
    for k in range(1, 5):
        z = -0.06 + k * 0.34 / 5
        pl.linea('detalle', [P(16, -142, z), P(largo - 16, -142, z)])
    for i in range(n):
        x = 32 + i * paso
        zc = 'cil%d' % (i + 1)
        pl.poly('pieza', [P(x - 7, -142, 0.1), P(x + 7, -142, 0.1), P(x + 7, -158, 0.1), P(x - 7, -158, 0.1)], zc)
        pl.elipse('pieza', P(x, -158, 0.1), 7, 3.2, zc)
        # cilindros del banco de acá en corte sobre el bloque
        pl.poly('cilindro', [P(x - 15, -90, 0.12), P(x + 15, -90, 0.12), P(x + 15, -40, 0.12), P(x - 15, -40, 0.12)], zc)
        pl.poly('piston', [P(x - 13, -78, 0.12), P(x + 13, -78, 0.12), P(x + 13, -60, 0.12), P(x - 13, -60, 0.12)], zc)
        pl.linea('biela', [P(x, -62, 0.12), P(x + 4, -32, 0.12)])
        pl.ancla(zc, P(x, -84, 0.12), 'abajo')
    pl.linea('biela', [P(14, -32, 0.12), P(largo - 6, -32, 0.12)])
    # frente: poleas y correa
    pl.elipse('polea', P(largo, -44, 0.5), 11, 17)
    pl.elipse('polea', P(largo, -116, 0.15), 8, 11)
    pl.elipse('polea', P(largo, -116, 0.9), 8, 11)
    pl.linea('detalle', [P(largo, -60, 0.45), P(largo, -126, 0.18)])
    pl.linea('detalle', [P(largo, -60, 0.55), P(largo, -126, 0.86)])
    pl.guardar('motor%dv' % cil)
    return pl


# ------------------------------------------------------------------ vista previa (igual que la app)
def previa(nombre, niveles, archivo):
    import cairocffi as cairo
    COL = {'problema': '#F2756A', 'atencion': '#E5A84A', 'ok': '#3CC48E', 'info': '#8F99A4'}
    NOMBRES = {**{'cil%d' % i: 'Cil %d' % i for i in range(1, 13)}, 'motor': 'Motor', 'caja': 'Caja', 'escape': 'Escape y catalizador', 'tanque': 'Tanque (EVAP)', 'bateria': 'Batería',
               'frenos': 'Frenos / ABS', 'airbag': 'Airbag', 'red': 'Red de módulos'}

    def rgb(h, a=1.0):
        h = h.lstrip('#')
        return (int(h[0:2], 16) / 255, int(h[2:4], 16) / 255, int(h[4:6], 16) / 255, a)

    figs, anclas, W, H = [], [], 800, 300
    for l in open(os.path.join(SALIDA, nombre + '.txt'), encoding='utf-8'):
        p = l.split()
        if not p or p[0].startswith('#'):
            continue
        if p[0] == 'tam':
            W, H = int(p[1]), int(p[2]); continue
        if p[0] == 'ancla':
            x, y = map(float, p[2].split(','));
            anclas.append((p[1], x, y, p[3])); continue
        pts = [tuple(map(float, q.split(','))) for q in p[3:]]
        figs.append((p[0], p[1], p[2], pts))
    esc = 2
    s = cairo.ImageSurface(cairo.FORMAT_ARGB32, int(W * esc), int(H * esc + 40 * esc))
    cx = cairo.Context(s); cx.scale(esc, esc)
    cx.set_source_rgba(*rgb('#1F242C')); cx.paint()
    cx.translate(0, 20)
    AZ = '#4A9BE8'; LI = '#66ADF0'
    for tipo, est, zona, pts in figs:
        nivel = niveles.get(zona, 'info') if zona != '-' else None
        col = COL[nivel] if nivel else None
        cx.new_path()
        if tipo == 'elipse':
            (x, y), (rx, ry) = pts
            cx.save(); cx.translate(x, y); cx.scale(rx, ry); cx.arc(0, 0, 1, 0, 2 * math.pi); cx.restore()
        else:
            cx.move_to(*pts[0])
            for q in pts[1:]: cx.line_to(*q)
            if tipo == 'poly': cx.close_path()
        cx.set_dash([])
        if est == 'sombra':
            cx.set_source_rgba(0, 0, 0, 0.35); cx.fill(); continue
        relleno, borde, grosor, guiones = None, None, 1.0, None
        if est.startswith('cara:'):
            luz = float(est[5:]); relleno = rgb(AZ, 0.05 + 0.12 * luz); borde = rgb(AZ, 0.55); grosor = 1.0
        elif est == 'cuerpo-lejos': borde = rgb(AZ, 0.4); grosor = 1.1
        elif est == 'cuerpo-cerca': relleno = rgb(AZ, 0.09); borde = rgb(LI, 0.95); grosor = 1.6
        elif est == 'vidrio': relleno = rgb(AZ, 0.2); borde = rgb(LI, 0.8); grosor = 1.0
        elif est == 'detalle': borde = rgb(LI, 0.55); grosor = 0.9
        elif est == 'detalle-lleno': relleno = rgb(LI, 0.6)
        elif est == 'faro': relleno = rgb('#E6EAEE', 0.75); borde = rgb(LI, 0.9); grosor = 0.8
        elif est == 'trasera': relleno = rgb('#F2756A', 0.8)
        elif est == 'rueda-lejos': borde = rgb(AZ, 0.35); grosor = 1.1
        elif est == 'rueda': relleno = rgb('#14181C', 1); borde = rgb(LI, 1); grosor = 1.6
        elif est == 'llanta': borde = rgb(AZ, 0.7); grosor = 1.0
        elif est == 'caño': borde = rgb(AZ, 0.45); grosor = 2.2
        elif est == 'red': borde = rgb(AZ, 0.35); grosor = 1.0; guiones = [3, 3]
        elif est.startswith('macizo-') or est.startswith('tapa-'):
            tono = {'techo': '#2A3F55', 'lado': '#1B2836', 'frente': '#223246'}[est.split('-')[1]]
            if est.startswith('tapa-'): tono = {'techo': '#30506E', 'lado': '#203347', 'frente': '#284058'}[est.split('-')[1]]
            relleno = rgb(tono); borde = rgb(LI, 0.85); grosor = 1.2
        elif est == 'polea': relleno = rgb('#1B2836'); borde = rgb(LI, 0.85); grosor = 1.2
        elif est == 'biela': borde = rgb(LI, 0.7); grosor = 2
        elif est in ('pieza', 'pieza-detalle', 'cilindro', 'piston'):
            relleno = rgb(AZ, 0.08); borde = rgb(AZ, 0.4); grosor = 1.0; guiones = [3, 2]
        if col and nivel != 'info':
            # pieza con zona: se pinta con el color del nivel
            a = {'cilindro': 0.25, 'piston': 0.55}.get(est, 0.35)
            if est == 'caño' or est == 'red': borde = rgb(col, 0.9); guiones = None
            else: relleno = rgb(col, a); borde = rgb(col, 1); guiones = None
        if relleno:
            cx.set_source_rgba(*relleno); cx.fill_preserve() if borde else cx.fill()
        if borde:
            if guiones: cx.set_dash(guiones)
            cx.set_source_rgba(*borde); cx.set_line_width(grosor); cx.stroke()
        cx.new_path()
    # etiquetas: fila de arriba y fila de abajo, sin pisarse
    cx.select_font_face('DejaVu Sans', 0, 1); cx.set_font_size(12)
    for lado, ybase in (('arriba', 8), ('abajo', H - 12)):
        grupo = sorted([a for a in anclas if a[3] == lado and niveles.get(a[0], 'info') != 'info'], key=lambda a: a[1])
        x_min = 6
        for zona, x, y, _ in grupo:
            texto = NOMBRES.get(zona, zona)
            w = cx.text_extents(texto)[2] + 16
            lx = max(x - w / 2, x_min); lx = min(lx, W - w - 4)
            x_min = lx + w + 8
            col = rgb(COL[niveles[zona]])
            ly = ybase if lado == 'arriba' else ybase - 22
            # brillo
            g = cairo.RadialGradient(x, y, 0, x, y, 34); g.add_color_stop_rgba(0, col[0], col[1], col[2], 0.55); g.add_color_stop_rgba(1, col[0], col[1], col[2], 0)
            cx.set_source(g); cx.arc(x, y, 34, 0, 2 * math.pi); cx.fill()
            cx.set_source_rgba(*col); cx.arc(x, y, 3.5, 0, 2 * math.pi); cx.fill()
            cx.set_line_width(1); cx.move_to(x, y); cx.line_to(lx + w / 2, ly + (22 if lado == 'arriba' else 0)); cx.stroke()
            cx.set_source_rgba(*rgb('#1F242C', 0.95)); cx.rectangle(lx, ly, w, 22); cx.fill()
            cx.set_source_rgba(*col); cx.rectangle(lx, ly, w, 22); cx.stroke()
            cx.move_to(lx + 8, ly + 15); cx.show_text(texto)
    s.write_to_png(archivo)


if __name__ == '__main__':
    for n in MODELOS:
        carroceria(n)
    for c in (3, 4, 5, 6, 8):
        motor(c)
    for c in (6, 8):
        motor_v(c)
    if len(sys.argv) > 1:
        out = sys.argv[1]
        niveles = dict(motor='problema', escape='atencion', caja='ok', tanque='ok', bateria='ok', red='ok', frenos='info', airbag='info')
        for n in MODELOS:
            previa(n, niveles, os.path.join(out, 'previa-%s.png' % n))
        previa('motor4', {'cil1': 'ok', 'cil2': 'problema', 'cil3': 'ok', 'cil4': 'atencion'}, os.path.join(out, 'previa-motor4.png'))
        previa('motor5', {'cil%d' % i: 'ok' for i in range(1, 6)}, os.path.join(out, 'previa-motor5.png'))
        previa('motor6v', {**{'cil%d' % i: 'ok' for i in range(1, 7)}, 'cil5': 'problema'}, os.path.join(out, 'previa-motor6v.png'))
        previa('motor3', {'cil%d' % i: 'ok' for i in range(1, 4)}, os.path.join(out, 'previa-motor3.png'))
        previa('motor6', {'cil%d' % i: 'ok' for i in range(1, 7)}, os.path.join(out, 'previa-motor6.png'))
    print('planos generados en', SALIDA)

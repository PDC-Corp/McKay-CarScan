# MCKAY CARSCAN - Dibuja las siluetas que se muestran cuando no hay imagen del modelo (app/datos/autos/sin-modelo*.jpg)
# Copyright (c) 2026 PDC. Licencia GPL-3.0. Los contornos están puestos a mano: no son de ninguna marca ni modelo.
# Uso: python3 siluetas.py <carpeta app/datos/autos> [imagen de control]
import os
import sys
import cv2
import numpy as np
from scipy.interpolate import splev, splprep

W, H, S = 1280, 720, 4      # medidas de la imagen y cuánto más grande se dibuja para que los bordes queden suaves


def curva(p, s=5, n=240):
    a = np.array(p, float).T
    t, _ = splprep(a, s=s, k=min(3, len(p) - 1))
    return np.array(splev(np.linspace(0, 1, n), t)).T


# Todo en una hoja de 640 x 360. c: tramo curvo, r: tramo recto. v: vidrios. rueda: centro, medio ancho y medio alto
FORMAS = {
    'sin-modelo': dict(
        cuerpo=[('c', [(60, 215), (62, 190), (75, 168), (100, 150), (140, 138), (172, 128), (205, 108), (245, 86), (285, 76), (330, 72), (380, 70), (430, 73), (468, 80), (498, 95), (530, 111), (556, 119), (572, 132), (581, 155), (582, 180), (577, 206), (560, 212)])],
        vidrios=[('c', [(174, 131), (200, 115), (240, 92), (290, 82), (340, 81), (362, 85), (345, 98), (322, 122), (300, 134), (250, 137), (205, 136), (174, 131)]),
                 ('r', [(338, 136), (348, 118), (372, 92), (390, 82), (418, 80), (424, 131)]), ('r', [(429, 130), (426, 81), (455, 82), (482, 92), (512, 112), (518, 122), (500, 126)])],
        ruedas=[(278, 243, 40, 49), (533, 206, 28, 38)]),
    'sin-modelo-hatchback': dict(
        cuerpo=[('c', [(60, 226), (60, 196), (72, 172), (100, 151), (142, 136), (180, 124), (212, 104), (250, 79), (292, 63), (345, 54), (405, 52), (462, 56), (508, 64), (528, 74)]),
                ('c', [(530, 76), (548, 100), (566, 122), (576, 146), (578, 180), (574, 206), (562, 214)])],
        vidrios=[('c', [(182, 121), (212, 105), (248, 83), (292, 68), (346, 61), (366, 62), (346, 78), (322, 106), (300, 121), (250, 124), (206, 123), (182, 121)]),
                 ('r', [(338, 122), (350, 100), (374, 74), (392, 63), (424, 59), (430, 114)]), ('r', [(436, 113), (430, 59), (468, 60), (500, 68), (516, 90), (520, 104)])],
        ruedas=[(282, 241, 41, 50), (549, 199, 28, 39)]),
    'sin-modelo-suv': dict(
        cuerpo=[('c', [(62, 238), (59, 205), (63, 166), (78, 143), (110, 130), (160, 119), (198, 108), (232, 82), (268, 58), (300, 48), (360, 43), (430, 42), (492, 46), (528, 54)]),
                ('c', [(531, 56), (548, 80), (566, 104), (576, 126), (578, 164), (575, 192), (560, 200)])],
        vidrios=[('c', [(200, 106), (234, 84), (270, 62), (304, 53), (350, 50), (366, 51), (350, 66), (326, 94), (306, 106), (260, 110), (222, 109), (200, 106)]),
                 ('r', [(344, 112), (354, 90), (376, 62), (394, 52), (428, 50), (432, 104)]), ('r', [(438, 103), (434, 50), (488, 53), (494, 97)]), ('r', [(500, 96), (494, 54), (522, 60), (542, 88)])],
        ruedas=[(286, 238, 45, 53), (541, 203, 31, 42)]),
    'sin-modelo-pickup': dict(
        cuerpo=[('c', [(61, 226), (59, 198), (63, 164), (80, 146), (120, 134), (162, 126), (192, 116), (222, 94), (254, 77), (290, 69), (350, 65), (410, 65), (444, 69)]),
                ('r', [(456, 76), (466, 100), (473, 117)]), ('r', [(478, 119), (570, 117), (579, 122), (582, 150), (580, 184), (572, 196)])],
        vidrios=[('c', [(190, 114), (222, 96), (256, 82), (292, 75), (330, 73), (322, 82), (304, 104), (290, 115), (250, 119), (216, 118), (190, 114)]),
                 ('r', [(316, 120), (326, 98), (344, 76), (378, 72), (384, 116)]), ('r', [(392, 115), (388, 72), (434, 73), (446, 80), (454, 112)])],
        ruedas=[(255, 242, 40, 49), (513, 212, 28, 39)]),
    'sin-modelo-pickupchica': dict(
        cuerpo=[('c', [(62, 234), (59, 206), (64, 182), (84, 162), (122, 147), (166, 134), (202, 119), (238, 94), (276, 76), (318, 67), (370, 63), (418, 64), (446, 69)]),
                ('c', [(450, 70), (468, 82), (488, 104), (504, 117)]), ('r', [(510, 119), (570, 117), (580, 124), (582, 156), (578, 190), (568, 200)])],
        vidrios=[('c', [(200, 117), (238, 97), (278, 80), (320, 72), (350, 71), (336, 84), (314, 108), (298, 119), (258, 123), (226, 122), (200, 117)]),
                 ('r', [(326, 124), (338, 102), (360, 78), (384, 70), (418, 71), (436, 76), (462, 118)])],
        ruedas=[(262, 243, 38, 48), (532, 212, 28, 39)]),
    'sin-modelo-utilitario': dict(
        cuerpo=[('c', [(92, 236), (90, 206), (96, 186), (112, 168), (146, 153), (184, 140), (216, 116), (250, 88), (284, 70), (324, 60), (390, 54), (460, 54), (508, 59), (528, 66)]),
                ('c', [(531, 68), (541, 90), (547, 130), (549, 170), (546, 200), (536, 212)])],
        vidrios=[('c', [(188, 136), (218, 116), (252, 92), (288, 76), (330, 69), (342, 71), (330, 92), (308, 126), (288, 137), (246, 141), (212, 140), (188, 136)]),
                 ('r', [(326, 142), (334, 114), (350, 88), (368, 76), (406, 73), (414, 134)])],
        ruedas=[(278, 243, 38, 46), (515, 214, 25, 36)]),
}


def llena(tramos):
    m = np.zeros((H * S, W * S), np.uint8)
    p = np.vstack([curva(q) if k == 'c' else np.array(q, float) for k, q in tramos])
    cv2.fillPoly(m, [(p * 2 * S).astype(np.int32)], 255, cv2.LINE_AA)
    return cv2.resize(m, (W, H), interpolation=cv2.INTER_AREA).astype(np.float32) / 255


def rueda(cx, cy, a, b):
    m = np.zeros((H * S, W * S), np.uint8)
    cv2.ellipse(m, (int(cx * 2 * S), int(cy * 2 * S)), (int(a * 2 * S), int(b * 2 * S)), 6, 0, 360, 255, -1, cv2.LINE_AA)
    return cv2.resize(m, (W, H), interpolation=cv2.INTER_AREA).astype(np.float32) / 255


def mezcla(o, m, c):
    return o * (1 - m[..., None]) + c * m[..., None]


def dibujar(f):
    (cx, cy, a, b), (dx, dy, c, d) = f['ruedas']
    x0, y0 = f['cuerpo'][0][1][0]
    x1, y1 = f['cuerpo'][-1][1][-1]
    # por abajo: de la rueda de atrás a la de adelante, y de ahí a la trompa
    abajo = [('r', [(x1, y1), (dx + 2, dy + d - 2), (dx - c * .7, dy + d * .72), (dx - c * 1.05, dy + d * .45)]),
             ('r', [(cx + a * 1.05, cy + b * .42), (cx + a * .5, cy + b * .7), (cx - a * .5, cy + b * .75), (cx - a, cy + b * .58)]),
             ('c', [(cx - a - 4, cy + b * .5), (cx - a - 50, cy + b * .5 - 4), ((x0 + cx - a) / 2 - 20, cy + b * .32), (x0 + 14, y0 + 16), (x0, y0)])]
    y = np.linspace(0, 1, H)[:, None]
    o = np.ones((H, W, 3), np.float32) * np.array([30, 26, 21], np.float32)
    sombra = np.zeros((H // 4, W // 4), np.float32)
    cv2.ellipse(sombra, (160, 136), (130, 15), -6, 0, 360, 1, -1)
    o *= 1 - .45 * cv2.resize(cv2.GaussianBlur(sombra, (0, 0), 8.5), (W, H))[..., None]
    cuerpo = llena(f['cuerpo'] + abajo)
    luz = np.clip(1.18 - (y - .18) * .95, .55, 1.2) * np.ones((H, W))
    o = mezcla(o, cuerpo, np.array([74, 63, 52], np.float32) * luz[..., None])
    for v in f['vidrios']:
        o = mezcla(o, llena([v]), np.array([42, 36, 30], np.float32))
    for r in f['ruedas']:
        for k, col in ((1, (31, 27, 23)), (.67, (66, 57, 48)), (.17, (31, 27, 23))):
            o = mezcla(o, rueda(r[0], r[1], r[2] * k, r[3] * k), np.array(col, np.float32))
    filo = cv2.GaussianBlur(cuerpo - cv2.erode(cuerpo, np.ones((3, 3))), (0, 0), 1.0)
    o += filo[..., None] * np.array([150, 132, 112], np.float32) * np.clip(1.2 - 1.9 * y, 0, 1)[..., None]
    return np.clip(o + np.random.RandomState(1).normal(0, .5, (H, W, 1)), 0, 255).astype(np.uint8)


if __name__ == '__main__':
    d = sys.argv[1]
    hechas = []
    for n, f in FORMAS.items():
        im = dibujar(f)
        cv2.imwrite(os.path.join(d, n + '.jpg'), im, [cv2.IMWRITE_JPEG_QUALITY, 90])
        cv2.imwrite(os.path.join(d, 'mini', n + '.jpg'), cv2.resize(im, (480, 270), interpolation=cv2.INTER_AREA), [cv2.IMWRITE_JPEG_QUALITY, 88])
        hechas.append(cv2.resize(im, (640, 360), interpolation=cv2.INTER_AREA))
    if len(sys.argv) > 2:
        cv2.imwrite(sys.argv[2], np.vstack([np.hstack(hechas[:3]), np.hstack(hechas[3:6])]))

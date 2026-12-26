#!/usr/bin/env python3
"""Arma la camioneta de la entrada para la copia pública: sale de app/datos/autos/pickup-mediana-doble (Toyota Hilux 2021 de
Asadawut.Kaewma, CC BY 4.0), con las luces prendidas, las llantas sueltas para que giren, el reflejo del piso y el brillo del techo.
Deja todo en app/ui/garage/portada. Uso: python3 herramientas/garage/camioneta.py [carpeta para una foto de control]"""
import os, sys, cv2, numpy as np
AQUI = os.path.dirname(os.path.abspath(__file__)); APP = os.path.join(AQUI, '..', '..', 'app'); O = os.path.join(APP, 'ui', 'garage', 'portada'); os.makedirs(O, exist_ok=True)
W, H, S = 1280, 800, 2; ID = 'pickup-mediana-doble'
FARO = [(278, 308), (330, 300), (442, 288), (438, 306), (420, 330), (404, 342), (290, 342), (282, 326)]; FARO2 = [(127, 306), (138, 300), (136, 322), (126, 330)]
PUNTOS = [(352, 320, 13), (404, 314, 9)]; ANTI = [(345, 408, 8)]
APOYO = [(232, 534), (500, 583), (1010, 503)]; LLANTAS = [(511, 484, 53, 68), (1024, 425, 34, 53)]
CUBIERTAS = [[(404, 500), (410, 450), (432, 414), (470, 392), (520, 388), (560, 402), (585, 440), (590, 490), (578, 540), (548, 575), (500, 590), (450, 580), (418, 552)],
             [(946, 440), (958, 394), (985, 366), (1020, 354), (1052, 362), (1072, 392), (1078, 432), (1068, 474), (1040, 504), (1000, 508), (965, 492), (948, 466)], [(180, 474), (330, 500), (330, 540), (190, 544)]]
VIDRIOS = [[(368, 238), (505, 143), (655, 143), (560, 242)], [(630, 250), (680, 150), (900, 146), (902, 238), (640, 254)]]
CAPO = [(150, 285), (240, 240), (360, 236), (545, 244), (440, 286), (262, 300)]; TECHO = [(505, 140), (600, 124), (900, 126), (905, 140), (660, 146)]; HOMBRO = [(610, 262), (930, 236), (1150, 232), (1160, 262), (930, 268), (620, 296)]

def poly(ps, b=0):
    m = np.zeros((H * S, W * S), np.uint8)
    for p in ps: cv2.fillPoly(m, [np.int32(np.array(p) * S)], 255, cv2.LINE_AA)
    return (cv2.GaussianBlur(m, (0, 0), b) if b else m).astype(np.float32) / 255
def ss(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def gb(x, s):
    if s <= 16: return cv2.GaussianBlur(x, (0, 0), s)
    y = cv2.resize(x, None, fx=.25, fy=.25, interpolation=cv2.INTER_AREA); return cv2.resize(cv2.GaussianBlur(y, (0, 0), s / 4), (x.shape[1], x.shape[0]))
def espejo(im):
    h, w = im.shape[:2]; xs = np.arange(w, dtype=np.float32); (a, b), (c, d), (e, f) = [(x * S, y * S) for x, y in APOYO]
    y0 = np.where(xs < c, b + (xs - a) * (d - b) / (c - a), d + (xs - c) * (f - d) / (e - c)).astype(np.float32); yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    r = cv2.remap(im, xx, 2 * y0[None] - yy, cv2.INTER_LINEAR, borderMode=cv2.BORDER_CONSTANT); dist = (yy - y0[None]) / S; r[dist < 0] = 0; return r, dist
def png(n, x): cv2.imwrite(os.path.join(O, n + '.png'), (np.clip(x, 0, 1) * 255 + .5).astype(np.uint8), [cv2.IMWRITE_PNG_COMPRESSION, 9])
def guardar(n, rgb, a, w): png(n, cv2.resize(np.dstack([np.clip(rgb, 0, 1), np.clip(a, 0, 1)]).astype(np.float32), (w, int(w * H / W)), interpolation=cv2.INTER_AREA))
def medio(x): return cv2.resize(x, (W, H), interpolation=cv2.INTER_AREA)
def lleno(x):  z = np.zeros((H * S, W * S) + x.shape[2:], np.float32); z[:720 * S] = x; return z

f = os.path.join(APP, 'datos', 'autos', ID)
a = cv2.imread(f + '.jpg'); m = cv2.imread(f + '-m.png', 0)
q = cv2.resize(a, (W * S, 720 * S), interpolation=cv2.INTER_CUBIC); q = cv2.addWeighted(q, 1.45, cv2.GaussianBlur(q, (0, 0), 1.6), -.45, 0); a = lleno(q.astype(np.float32) / 255)
m = cv2.erode(m, np.ones((3, 3), np.uint8)); m = lleno(ss(.40, .95, cv2.GaussianBlur(cv2.resize(m, (W * S, 720 * S), interpolation=cv2.INTER_CUBIC).astype(np.float32) / 255, (0, 0), 1.6)))
lum = a @ np.array([.114, .587, .299], np.float32); lam = poly([FARO, FARO2], 1); xx = np.linspace(0, 1, W * S, dtype=np.float32)[None]; yy = np.linspace(0, 1, H * S, dtype=np.float32)[:, None]; yp, xp = np.mgrid[0:H * S, 0:W * S].astype(np.float32); X, Y = xp / S, yp / S
g = np.power(a, 1.18) * 1.25 * np.array([1.05, 1.0, .95], np.float32); g *= (1 - .28 * ss(.45, .95, xx))[..., None] * (1 - .40 * ss(.40, .70, yy))[..., None]; g *= (1 - .30 * lam)[..., None]
# las cubiertas aparte: la carrocería cabecea y las ruedas quedan en el piso
T1 = poly(CUBIERTAS, 1.5); T2 = cv2.dilate((T1 * 255).astype(np.uint8), cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (31, 31))).astype(np.float32) / 255
gr = g * (1 + .7 * T1[..., None]) + (.014 * T1 * m)[..., None]; guardar('ru', gr, m * T2, 1400); guardar('ca', g, m * (1 - T1), 1400)
for i, (x, y, rx, ry) in enumerate(LLANTAS):
    d = np.hypot((X - x) / rx, (Y - y) / ry); x0, x1, y0, y1 = [int(v * S) for v in (x - rx - 3, x + rx + 3, y - ry - 3, y + ry + 3)]; png('ll%d' % i, np.dstack([np.clip(gr * 1.3, 0, 1), ss(1., .94, d) * m])[y0:y1, x0:x1])
open(os.path.join(O, 'ruedas.txt'), 'w', newline='\n').write('\n'.join(','.join(str(v) for v in w) for w in LLANTAS) + '\n')
# faros prendidos y su resplandor
pro = 0 * lum
for x, y, r in PUNTOS: d = np.hypot(xp - x * S, yp - y * S) / (r * S); pro += np.clip(1.3 - d, 0, 1) ** .8 * (d < 1.4)
niebla = sum(np.exp(-(np.hypot(xp - x * S, yp - y * S) / (r * S)) ** 2) for x, y, r in ANTI)
tira = poly([[(292, 336), (404, 336), (424, 322), (432, 304), (437, 304), (430, 326), (408, 341), (292, 341)], [(128, 324), (136, 318), (136, 322), (127, 330)]], 1.5)
nu = np.clip(lam * (.30 + ss(.35, .85, lum) * .6) + pro * lam + tira + niebla * .8, 0, 1) * m; bl = np.clip(gb(nu, 5) * .6 + gb(nu, 18) * .8 + gb(nu, 60) * 1.5 + gb(nu, 150) * 2.2, 0, 1); al = 1 - (1 - nu) * (1 - np.clip(bl, 0, .88))
col = np.ones((H * S, W * S, 3), np.float32) * np.array([1, .965, .90], np.float32); col = col * (1 - nu[..., None] * .6) + nu[..., None] * .6; guardar('lu', col, al * ss(0, .085, xx), 1400)
u0 = np.array([-.985, .172]); hz = np.zeros((400, 640), np.float32); yq, xq = np.mgrid[0:400, 0:640].astype(np.float32) * 2
for x, y, p in ((330, 320, .16), (132, 314, .10)): dx, dy = xq - x, yq - y; u = dx * u0[0] + dy * u0[1]; v = -dx * u0[1] + dy * u0[0]; u1 = np.maximum(u, 1); hz += np.exp(-(v / (14 + u1 * .20)) ** 2) * np.exp(-u1 / 260) * ss(0, 50, u) * p
png('hz', np.dstack([np.ones((400, 640, 3), np.float32) * np.array([1, .97, .92], np.float32), hz * ss(0, 120, xq)]))
# reflejo en el piso y sombra de abajo
rf, dist = espejo(np.dstack([gr * m[..., None], m])); rf = np.dstack([cv2.GaussianBlur(rf[..., i], (0, 0), sigmaX=2.6, sigmaY=7) for i in range(4)])
lej = np.clip(dist, 0, 1e3); fa = np.exp(-lej / 330) * .93; rg = rf[..., :3] / np.maximum(rf[..., 3:], .02) * (.10 + .34 * np.exp(-lej / 120))[..., None]
(ax, ay), (bx, by), (cx, cy) = APOYO; so = poly([[(ax - 60, ay - 8), (ax + 40, ay + 10), (bx - 60, by + 4), (bx + 70, by + 2), (cx + 55, cy), (cx + 20, cy - 60), (bx, by - 70), (ax - 40, ay - 60)]]); so = np.clip(gb(so, 14) * .75 + gb(so, 40) * .45, 0, .95)
ap = 1 - (1 - rf[..., 3] * fa) * (1 - so); rg *= np.clip(rf[..., 3] * fa / np.maximum(ap, .01), 0, 1)[..., None]; guardar('pi', rg + .004, ap * ss(1, .93, yy), 1100)
# por dónde pasa el brillo de las luces del techo
br = poly([CAPO], 3) + poly([VIDRIOS[0]], 3) * .75 + poly([TECHO], 2) * .9 + poly([HOMBRO], 5) * .35; guardar('bm', np.ones_like(g), np.clip(br, 0, 1) * m * (1 - lam), 900)
# movida, para cuando viene rápido
pm = lambda c, k: medio(np.dstack([np.clip(c, 0, 1) * k[..., None], k]).astype(np.float32)); F = pm(gr, m * T2)
for c in (pm(g, m * (1 - T1)), pm(col, al * ss(0, .085, xx))): F = c + F * (1 - c[..., 3:])
n = 25; k = np.zeros((n, n), np.float32); r = np.array([.985, -.172]) * 11; cv2.line(k, tuple(int(round(v)) for v in (12 - r) * 16), tuple(int(round(v)) for v in (12 + r) * 16), 1, 1, cv2.LINE_AA, 4); F = cv2.filter2D(F, -1, k / k.sum()); F[..., :3] /= np.maximum(F[..., 3:], 1e-3)
png('mb', cv2.resize(F, (900, 562), interpolation=cv2.INTER_AREA))
if len(sys.argv) > 1:
    b = np.zeros_like(g) + .05; ov = lambda b, c, k: b * (1 - k[..., None]) + np.clip(c, 0, 1) * k[..., None]
    for c, k in ((rg + .004, ap), (gr, m * T2), (g, m * (1 - T1)), (col, al)): b = ov(b, c, k)
    for x, y, rx, ry in LLANTAS: cv2.ellipse(b, (int(x * S), int(y * S)), (int(rx * S), int(ry * S)), 0, 0, 360, (0, .8, 1), 2)
    cv2.imwrite(os.path.join(sys.argv[1], 'camioneta.png'), (medio(np.clip(b, 0, 1)) * 255).astype(np.uint8))

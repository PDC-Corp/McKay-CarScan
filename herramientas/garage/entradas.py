#!/usr/bin/env python3
"""Arma los autos que se pueden elegir para la entrada, a partir de las fotos de Carimagery (no van en el repositorio, y lo que sale tampoco).
Cada uno queda en app/datos/autos-ci/portada/<id>, separado en capas: carrocería, cubiertas, llantas que giran, luces, reflejo del piso y el fondo del final.
Uso: python3 herramientas/garage/entradas.py <carpeta con las fotos originales> [id ...]      (FOTOS=carpeta: deja una foto de control de cada uno)
Las marcas de cada auto están hechas a mano, mirando la foto. Los nombres para la pantalla, en app/datos/entradas.tsv."""
import os, sys, cv2, numpy as np
AQUI = os.path.dirname(os.path.abspath(__file__)); APP = os.path.join(AQUI, '..', '..', 'app'); CI = os.path.join(APP, 'datos', 'autos-ci'); W, H, S = 1280, 800, 2; SR = os.environ.get('AGRANDAR', '/tmp/sr')
try: sys.path.insert(0, SR); _d = os.getcwd(); os.chdir(SR); import sr; os.chdir(_d)
except Exception: sr = None
# Las hojas de marcar: la foto de 1280 x 720 recortada desde (90, 40) y agrandada 1500/1100; la segunda de cada hoja, 750 más abajo
def hoja(ps, abajo=0): return [(x * 1100 / 1500 + 90, (y - abajo) * 1100 / 1500 + 40) for x, y in ps]
A = {}
# faros y puntos: en la foto original de 600 x 400. Lo demás, en la hoja
A['ram-2500'] = dict(foto='Ram/Ram 2500 2020.png', ci='ci-ram-2500-2020', b=0, k=.95, der=1122,
    faros=[[(172,170),(225,169),(240,171),(246,182),(238,192),(222,194),(200,202),(190,196),(172,190)],[(23,170),(35,169),(36,190),(24,196)]], puntos=[(194,179,8),(222,179,8),(28,181,6)],
    cub=[[(652,480),(672,447),(705,428),(742,428),(776,448),(800,492),(814,560),(812,650),(792,715),(755,765),(690,765),(620,745),(580,700),(562,640),(600,606),(618,592)],[(1262,500),(1272,455),(1295,430),(1335,428),(1365,455),(1378,500),(1382,560),(1370,620),(1345,664),(1290,675),(1250,664),(1228,620),(1225,560),(1240,520)],[(100,614),(340,628),(330,690),(240,728),(150,712),(110,660)]],
    vid=[[(400,208),(525,88),(850,88),(770,215),(560,205)],[(845,215),(880,120),(905,94),(970,92),(988,165),(900,170),(890,215)],[(980,94),(1075,94),(1115,150),(1132,230),(1010,240),(995,160)]],
    capo=[(100,270),(300,208),(395,212),(640,220),(755,240),(560,290),(430,300),(410,265),(150,268)], techo=[(530,80),(900,72),(1100,85),(1120,95),(850,88),(560,92)], hombro=[(840,280),(1190,270),(1430,235),(1440,260),(1190,310),(850,320)])
A['mustang-gt'] = dict(foto='Ford/Ford Mustang 2018.png', ci='ci-ford-mustang-2018', b=750, k=.91, der=1120,
    faros=[[(200,199),(225,194),(255,191),(280,202),(270,211),(240,213),(214,210)],[(42,188),(50,194),(50,205),(41,203)]], puntos=[(252,200,8),(45,196,5)],
    cub=[[(703,1265),(725,1222),(760,1192),(800,1182),(845,1195),(875,1232),(892,1290),(893,1370),(880,1430),(845,1480),(800,1512),(740,1512),(690,1480),(655,1445),(698,1416),(698,1330)],[(1308,1225),(1322,1180),(1350,1158),(1385,1155),(1412,1185),(1424,1240),(1422,1310),(1408,1370),(1380,1408),(1340,1418),(1290,1405),(1255,1385),(1240,1345),(1290,1338),(1300,1290)],[(120,1405),(320,1420),(300,1445),(200,1462),(140,1445)]],
    vid=[[(470,1030),(560,924),(700,912),(990,919),(975,960),(930,1050),(700,1035)],[(965,1040),(1010,960),(1060,926),(1160,938),(1200,1035),(1110,1045)],[(1175,948),(1240,978),(1265,997),(1250,1030),(1200,1030)]],
    capo=[(80,1120),(250,1055),(440,1035),(900,1060),(640,1130),(500,1175),(430,1145),(200,1135)], techo=[(620,890),(830,873),(1050,885),(1200,930),(1000,905),(640,905)], hombro=[(980,1090),(1250,1070),(1440,1030),(1450,1060),(1250,1100),(980,1130)])
A['gladiator'] = dict(foto='Jeep/Jeep Gladiator 2022.png', ci='ci-jeep-gladiator-2022', b=0, k=.93, der=1122,
    faros=[], puntos=[(188,174,10),(77,174,9),(177,235,6),(45,233,5)],
    cub=[[(578,492),(592,465),(625,437),(680,428),(735,440),(775,480),(795,545),(797,610),(785,680),(750,745),(690,765),(620,765),(560,725),(525,670),(512,610),(520,560),(545,546),(560,522)],[(1240,480),(1255,445),(1285,425),(1315,425),(1345,455),(1362,500),(1368,560),(1358,620),(1335,665),(1290,690),(1240,684),(1200,652),(1180,600),(1185,580),(1232,575),(1235,530)],[(45,536),(170,548),(320,604),(318,640),(290,690),(230,724),(150,716),(90,680),(50,610)]],
    vid=[[(408,240),(480,106),(835,102),(800,235)],[(845,225),(870,124),(970,122),(985,260),(890,262)],[(1015,124),(1110,126),(1128,260),(1035,262)]],
    capo=[(160,300),(300,250),(400,250),(760,262),(760,300),(520,320),(440,300),(200,300)], techo=[(470,95),(760,62),(1130,80),(1140,100),(850,95)], hombro=[(850,280),(1180,275),(1440,265),(1440,290),(850,305)])
A['wrangler'] = dict(foto='Jeep/Jeep Wrangler 2020.png', ci='ci-jeep-wrangler-2020', b=750, k=.97, der=1112,
    faros=[], puntos=[(228,177,12),(95,176,10),(216,244,6),(61,241,5)],
    cub=[[(700,1268),(715,1225),(745,1195),(795,1185),(845,1192),(885,1230),(905,1285),(912,1350),(905,1420),(880,1480),(840,1512),(760,1512),(690,1485),(650,1440),(635,1370),(660,1312),(690,1284)],[(1255,1230),(1268,1195),(1295,1172),(1325,1175),(1350,1205),(1366,1250),(1370,1310),(1362,1370),(1340,1415),(1290,1436),(1240,1424),(1205,1380),(1195,1335),(1245,1325),(1248,1280)],[(125,1290),(250,1296),(380,1370),(375,1400),(340,1448),(260,1472),(180,1444),(140,1380)]],
    vid=[[(490,980),(560,844),(945,840),(935,960),(910,985)],[(960,985),(985,862),(1075,862),(1088,1005),(1000,1010)],[(1115,862),(1200,864),(1215,1005),(1140,1010)],[(1230,866),(1310,872),(1335,1000),(1258,1003)]],
    capo=[(250,1040),(430,995),(500,995),(880,1015),(880,1050),(640,1075),(560,1045),(270,1050)], techo=[(560,825),(830,798),(1300,815),(1320,835),(950,830)], hombro=[(960,1015),(1240,1015),(1360,1030),(1360,1050),(960,1045)])

def poly(ps, b=0):
    m = np.zeros((H * S, W * S), np.uint8)
    for p in ps: cv2.fillPoly(m, [np.int32(np.array(p) * S)], 255, cv2.LINE_AA)
    return (cv2.GaussianBlur(m, (0, 0), b) if b else m).astype(np.float32) / 255
def ss(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def gb(x, s):
    if s <= 16: return cv2.GaussianBlur(x, (0, 0), s)
    y = cv2.resize(x, None, fx=.25, fy=.25, interpolation=cv2.INTER_AREA); return cv2.resize(cv2.GaussianBlur(y, (0, 0), s / 4), (x.shape[1], x.shape[0]))
def espejo(im, apo, alto):      # el reflejo: cada columna se da vuelta sobre la línea que une las ruedas
    h, w = im.shape[:2]; im = np.pad(im, ((0, alto - h), (0, 0), (0, 0))); xs = np.arange(w, dtype=np.float32); (a, b), (c, d), (e, f) = [(x * S, y * S) for x, y in apo]
    y0 = np.where(xs < c, b + (xs - a) * (d - b) / (c - a), d + (xs - c) * (f - d) / (e - c)).astype(np.float32); yy, xx = np.mgrid[0:alto, 0:w].astype(np.float32)
    r = cv2.remap(im, xx, 2 * y0[None] - yy, cv2.INTER_LINEAR, borderMode=cv2.BORDER_CONSTANT); dist = (yy - y0[None]) / S; r[dist < 0] = 0; return r, dist, y0
def medidas(ci):
    for l in open(os.path.join(APP, 'datos', 'garage.tsv'), encoding='utf-8-sig'):
        p = l.rstrip('\n').split('\t')
        if p[0] == ci: return [[float(v) for v in x.split(',')] for x in p[1:3]], [tuple(float(v) for v in x.split(',')) for x in p[3].split(' ')]

def chica(O, ident):
    """la foto para elegirlo en Ajustes, sacada de cómo queda en el garage"""
    z = cv2.resize(cv2.imread(os.path.join(O, 'gf.jpg')), (1044, 760), interpolation=cv2.INTER_AREA).astype(np.float32) / 255; z = np.pad(z, ((0, 0), (0, 80), (0, 0))); b = z[241:679, 424:1124]
    for n in ('ru', 'ca', 'lu'): i = cv2.resize(cv2.imread(os.path.join(O, n + '.png'), -1), (700, 438), interpolation=cv2.INTER_AREA).astype(np.float32) / 255; b[:] = b * (1 - i[..., 3:]) + i[..., :3] * i[..., 3:]
    z = np.clip(z[:, :1044], 0, 1); cv2.imwrite(os.path.join(O, 'mini.jpg'), (cv2.resize(z[222:612, 392:1044], (418, 250), interpolation=cv2.INTER_AREA) * 255).astype(np.uint8), [cv2.IMWRITE_JPEG_QUALITY, 90])
    if os.environ.get('FOTOS'): cv2.imwrite(os.path.join(os.environ['FOTOS'], ident + '.png'), (z * 255).astype(np.uint8))

def armar(ident, fotos):
    t = A[ident]; O = os.path.join(CI, 'portada', ident); os.makedirs(O, exist_ok=True); ll0, apo0 = medidas(t['ci'])
    def png(n, x): cv2.imwrite(os.path.join(O, n + '.png'), (np.clip(x, 0, 1) * 255 + .5).astype(np.uint8), [cv2.IMWRITE_PNG_COMPRESSION, 9])
    def guardar(n, rgb, a, w): png(n, cv2.resize(np.dstack([np.clip(rgb, 0, 1), np.clip(a, 0, 1)]).astype(np.float32), (w, int(w * rgb.shape[0] / rgb.shape[1])), interpolation=cv2.INTER_AREA))
    # de la foto original a la de la app (el mismo recorte), y de ahí al lugar en la entrada: la rueda de adelante pisa siempre a la misma altura
    o = cv2.imread(os.path.join(fotos, t['foto']), cv2.IMREAD_UNCHANGED); al = o[..., 3].astype(np.float32) / 255; m1 = cv2.imread(os.path.join(CI, t['ci'] + '-m.png'), 0)
    caja = lambda m: (lambda ys, xs: (xs.min(), xs.max() + 1, ys.min(), ys.max() + 1))(*np.where(m)); a0, a1, b0, b1 = caja(al > .9); c0, c1, d0, d1 = caja(m1 > 128); f = (c1 - c0) / (a1 - a0); fx, fy = c0 - a0 * f, d0 - b0 * f
    k = t['k']; tx = t['der'] - c1 * k; ty = 587 - apo0[1][1] * k; L = lambda ps: [(x * k + tx, y * k + ty) for x, y in ps]; F = lambda ps: L([(x * f + fx, y * f + fy) for x, y in ps]); G = lambda ps: L(hoja(ps, t['b'])); r_ = f * k
    c = o[..., :3].astype(np.float32) * al[..., None] + 60 * (1 - al[..., None]); u = sr.up(c.astype(np.uint8)).astype(np.float32) if sr else cv2.resize(c, None, fx=4, fy=4, interpolation=cv2.INTER_CUBIC) / 255; e = u.shape[1] / o.shape[1]
    M = np.float32([[r_ * S / e, 0, (fx * k + tx) * S], [0, r_ * S / e, (fy * k + ty) * S]]); a = cv2.warpAffine(u, M, (W * S, H * S), flags=cv2.INTER_AREA if r_ * S < e else cv2.INTER_CUBIC, borderMode=cv2.BORDER_REPLICATE)
    m = cv2.warpAffine(cv2.resize(al, (u.shape[1], u.shape[0]), interpolation=cv2.INTER_CUBIC), M, (W * S, H * S)); m = ss(.72, .97, cv2.GaussianBlur(m, (0, 0), 1.2))
    apo = L(apo0); llantas = [((x * k + tx), (y * k + ty), rx * k, ry * k) for x, y, rx, ry in ll0]; puntos = [(*F([(x, y)])[0], r * r_) for x, y, r in t['puntos']]; faros = [F(p) for p in t['faros']]; vid = [G(p) for p in t['vid']]
    lum = a @ np.array([.114, .587, .299], np.float32); yp, xp = np.mgrid[0:H * S, 0:W * S].astype(np.float32); X, Y = xp / S, yp / S; xx = np.linspace(0, 1, W * S, dtype=np.float32)[None]; yy = np.linspace(0, 1, H * S, dtype=np.float32)[:, None]
    lam = poly(faros, 1) if faros else np.zeros_like(lum)
    if not faros:
        for x, y, r in puntos: cv2.circle(lam, (int(x * S), int(y * S)), int(r * S * .95), 1, -1, cv2.LINE_AA)
        lam = cv2.GaussianBlur(lam, (0, 0), 1.2)
    # de noche: más contraste, abajo y atrás más oscuro, los vidrios casi negros y los faros sin su brillo de día
    g = np.power(np.clip(a, 0, 1), 1.42) * 1.62 * np.array([1.06, 1.0, .95], np.float32); g *= (1 - .30 * ss(.45, .95, xx))[..., None] * (1 - .42 * ss(.36, .66, yy))[..., None]
    sat = a.max(-1) - a.min(-1); v = cv2.GaussianBlur(poly(vid, 1) * ss(.26, .42, lum) * (sat < .16), (0, 0), 2.2); g *= (1 - .80 * v)[..., None] * (1 - .40 * lam)[..., None]
    # las cubiertas aparte: la carrocería cabecea y las ruedas quedan en el piso
    T1 = poly([G(p) for p in t['cub']], 1.5); T2 = cv2.dilate((T1 * 255).astype(np.uint8), cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (35, 35))).astype(np.float32) / 255
    gr = g * (1 + .8 * T1[..., None]) + (.015 * T1 * m)[..., None]; guardar('ru', gr, m * T2, 1400); guardar('ca', g, m * (1 - T1), 1400)
    for i, (x, y, rx, ry) in enumerate(llantas):
        d = np.hypot((X - x) / rx, (Y - y) / ry); x0, x1, y0, y1 = [int(round(q * S)) for q in (x - rx - 3, x + rx + 3, y - ry - 3, y + ry + 3)]; png('ll%d' % i, np.dstack([np.clip(gr * 1.3, 0, 1), ss(1., .94, d) * m])[y0:y1, x0:x1])
    open(os.path.join(O, 'ruedas.txt'), 'w', newline='\n').write('\n'.join(','.join('%.2f' % q for q in w) for w in llantas) + '\n')
    # las luces prendidas y su resplandor
    nu = lam * (.16 + ss(.35, .85, lum) * .70) if faros else lam * (.45 + ss(.25, .7, lum) * .55)
    for x, y, r in puntos: nu += np.exp(-(np.hypot(X - x, Y - y) / (r * .60)) ** 2) * 1.1
    nu = np.clip(nu, 0, 1); bl = np.clip(gb(nu, 5) * .55 + gb(nu, 18) * .85 + gb(nu, 60) * 1.6 + gb(nu, 150) * 2.6, 0, .90); lz = 1 - (1 - nu) * (1 - bl)
    col = np.ones((H * S, W * S, 3), np.float32) * np.array([1, .965, .90], np.float32); col = col * (1 - nu[..., None] * .6) + nu[..., None] * .6; guardar('lu', col, lz * ss(0, .085, xx), 1400)
    de = max(puntos, key=lambda p: (p[2], p[0])); iz = max([p for p in puntos if p[0] < de[0] - 150], key=lambda p: p[2]); u0 = np.array([-.985, .172]); hz = np.zeros((400, 640), np.float32); yq, xq = np.mgrid[0:400, 0:640].astype(np.float32) * 2
    for (x, y, _), p in ((de, .16), (iz, .10)): dx, dy = xq - x, yq - y; q = dx * u0[0] + dy * u0[1]; w = -dx * u0[1] + dy * u0[0]; q1 = np.maximum(q, 1); hz += np.exp(-(w / (14 + q1 * .20)) ** 2) * np.exp(-q1 / 260) * ss(0, 50, q) * p
    png('hz', np.dstack([np.ones((400, 640, 3), np.float32) * np.array([1, .97, .92], np.float32), hz * ss(0, 120, xq)]))
    br = poly([G(t['capo'])], 3) + poly([vid[0]], 3) * .75 + poly([G(t['techo'])], 2) * .9 + poly([G(t['hombro'])], 5) * .35; guardar('bm', np.ones_like(g), np.clip(br, 0, 1) * m * (1 - lam), 900)
    # el fondo del final: el garage apenas fuera de foco, con el reflejo, la sombra y las luces en el piso. En medidas de la ventana, al doble (2088 x 1520)
    alto = 950 * S; rf, dist, y0 = espejo(np.dstack([gr * m[..., None], m]), apo, alto); rf = np.dstack([cv2.GaussianBlur(rf[..., i], (0, 0), sigmaX=2.6, sigmaY=7) for i in range(4)]); lej = np.clip(dist, 0, 1e3)
    fa = np.exp(-lej / 330) * .93; rg = rf[..., :3] / np.maximum(rf[..., 3:], .02) * (.10 + .34 * np.exp(-lej / 120))[..., None]; (ax, ay), (bx, by), (cx, cy) = apo; so = np.zeros((alto, W * S), np.float32)
    cv2.fillPoly(so, [np.int32(np.array([(ax - 60, ay - 8), (ax + 40, ay + 10), (bx - 60, by + 4), (bx + 70, by + 2), (cx + 55, cy), (cx + 20, cy - 60), (bx, by - 70), (ax - 40, ay - 60)]) * S)], 1, cv2.LINE_AA); so = np.clip(gb(so, 14) * .75 + gb(so, 40) * .45, 0, .95)
    ap = 1 - (1 - rf[..., 3] * fa) * (1 - so); rg *= np.clip(rf[..., 3] * fa / np.maximum(ap, .01), 0, 1)[..., None]; yl, xl = np.mgrid[0:alto, 0:W * S].astype(np.float32) / S; piso = np.zeros((alto, W * S), np.float32)
    for x, y, _ in (de, iz): yb = np.interp(x * S, np.arange(W * S), y0) / S; piso += np.exp(-((xl - x) / 17) ** 2 - ((yl - (yb + (yb - y) * .75)) / 80) ** 2) * .30
    D = 2; ga = cv2.imread(os.path.join(APP, 'ui', 'garage', 'ga.jpg')).astype(np.float32) / 255; hh, ww = ga.shape[:2]; C = (ga * .35 + cv2.GaussianBlur(ga, (0, 0), 2.6) * .65); e2 = 700 / 1280
    Q = np.float32([[e2 * D / S, 0, 424 * D], [0, e2 * D / S, 241 * D]]); en = lambda x: cv2.warpAffine(x.astype(np.float32), Q, (ww, hh), flags=cv2.INTER_AREA); ap2, rg2, pi2 = en(ap), en(rg * ap[..., None]), en(piso)
    C = np.clip(C * (1 - ap2[..., None]) + rg2 + .003 * ap2[..., None] + pi2[..., None] * np.array([1, .965, .90], np.float32), 0, 1); cv2.imwrite(os.path.join(O, 'gf.jpg'), (C * 255 + .5).astype(np.uint8), [cv2.IMWRITE_JPEG_QUALITY, 90])
    # el pedazo de piso que lo acompaña mientras entra
    kk = 1280 / 700; p = cv2.warpAffine(C, np.float32([[kk / D, 0, -424 * kk], [0, kk / D, -241 * kk]]), (1280, 950), flags=cv2.INTER_LINEAR, borderMode=cv2.BORDER_REPLICATE); q = cv2.resize(np.maximum(ap, np.clip(piso * 1.6, 0, .8)), (1280, 950), interpolation=cv2.INTER_AREA)
    q *= ss(1, .93, np.linspace(0, 1, 950, dtype=np.float32)[:, None]) * ss(1133, 1095, np.linspace(0, 1280, 1280)[None]).astype(np.float32); guardar('pi', p, q, 1100)
    # movido, para cuando viene rápido
    medio = lambda x: cv2.resize(x, (W, H), interpolation=cv2.INTER_AREA); pm = lambda c, j: medio(np.dstack([np.clip(c, 0, 1) * j[..., None], j]).astype(np.float32)); R = pm(gr, m * T2)
    for c in (pm(g, m * (1 - T1)), pm(col, lz * ss(0, .085, xx))): R = c + R * (1 - c[..., 3:])
    n = 25; kr = np.zeros((n, n), np.float32); r = np.array([.985, -.172]) * 11; cv2.line(kr, tuple(int(round(v)) for v in (12 - r) * 16), tuple(int(round(v)) for v in (12 + r) * 16), 1, 1, cv2.LINE_AA, 4); R = cv2.filter2D(R, -1, kr / kr.sum()); R[..., :3] /= np.maximum(R[..., 3:], .01)
    png('mb', cv2.resize(R, (900, 562), interpolation=cv2.INTER_AREA))
    chica(O, ident)
    print(ident, [round(v) for v in (c0 * k + tx, c1 * k + tx)], sum(os.path.getsize(os.path.join(O, x)) for x in os.listdir(O)) // 1024, 'KB', flush=True)
if __name__ == '__main__':
    for i in sys.argv[2:] or list(A) + ['raptor']: chica(os.path.join(CI, 'portada'), i) if i == 'raptor' else armar(i, sys.argv[1])

# MCKAY CARSCAN - El símbolo de la app en gris, para cuando no se sabe qué auto es o todavía no está la imagen de ese modelo (app/datos/autos/sin-modelo*)
# Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE).
# Uso: python3 fondo.py <carpeta app>      Sale de app/ui/logo/blanco.png. En garage.tsv, el renglón «sin-modelo» dice dónde apoya
import os
import sys
import numpy as np
from PIL import Image, ImageFilter

app = sys.argv[1]
W, H, ANCHO = 1280, 720, 900
s = Image.open(os.path.join(app, 'ui', 'logo', 'blanco.png')).convert('RGBA')
alto = round(s.height * ANCHO / s.width)
s = s.resize((ANCHO, alto), Image.LANCZOS)
hoja = Image.new('RGBA', (W, H))
hoja.paste(s, ((W - ANCHO) // 2, (H - alto) // 2))
a = np.asarray(hoja, np.float32) / 255
luz = a[..., :3].mean(2)
corte = np.clip((a[..., 3] - .06) / .94, 0, 1)
gris = np.clip(.10 + .62 * luz, 0, 1)                                   # apagado: es un fondo, no el protagonista
color = np.stack([gris * .955, gris * .985, gris], 2) * (corte[..., None] > 0)
d = os.path.join(app, 'datos', 'autos')
foto = Image.fromarray((color * 255).round().astype(np.uint8))
masc = Image.fromarray((corte * 255).round().astype(np.uint8))
lin = Image.fromarray((np.clip(luz * corte, 0, 1) * 255 * .8).round().astype(np.uint8))
# para el garage, lo de adentro del contorno, chico
dentro = np.zeros((H, W), np.float32)
for y in range(H):
    x = np.where(corte[y] > .3)[0]
    if len(x):
        dentro[y, x[0]:x[-1] + 1] = 255
Image.fromarray(dentro.astype(np.uint8)).filter(ImageFilter.MedianFilter(9)).filter(ImageFilter.GaussianBlur(4)).resize((320, 180), Image.LANCZOS).save(os.path.join(d, 'sin-modelo-v.png'), optimize=True)
for n, im in (('sin-modelo.jpg', foto), ('sin-modelo-m.png', masc), ('sin-modelo-d.jpg', lin)):
    for sub, tam in (('', None), ('mini', (480, 270))):
        x = im if tam is None else im.resize(tam, Image.LANCZOS)
        x.save(os.path.join(d, sub, n), **({'quality': 90} if n.endswith('jpg') else {'optimize': True}))
print('apoya en y =', (H + alto) // 2, ' va de', (W - ANCHO) // 2, 'a', (W + ANCHO) // 2)

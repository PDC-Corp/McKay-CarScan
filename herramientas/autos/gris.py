# MCKAY CARSCAN - Pasa a gris la pintura del Peugeot 208 de 2013 a 2019, que viene naranja. El faro, los vidrios y las llantas quedan como están
# Copyright (c) 2026 PDC. Licencia GPL-3.0 (ver LICENSE).
# Uso: python3 gris.py <foto original> <carpeta app/datos/autos-ci>      Las fotos de Carimagery no están en el repositorio
import os
import sys
import cv2
import numpy as np

i = cv2.imread(sys.argv[1])
d = sys.argv[2]
n = 'ci-peugeot-208-2015.jpg'
g = i.astype(np.float32) / 255
h, s, v = cv2.split(cv2.cvtColor(g, cv2.COLOR_BGR2HSV))
w = np.clip((s - .16) / .18, 0, 1) * ((h < 42) | (h > 330))                       # cuánto de naranja tiene cada punto
faro = np.zeros_like(v)
cv2.fillPoly(faro, [np.array([[1078, 196], [1096, 205], [1112, 232], [1112, 276], [1096, 276], [1086, 250]])], 1.)
w = cv2.GaussianBlur((w * (1 - cv2.GaussianBlur(faro, (0, 0), 1.5))).astype(np.float32), (0, 0), .7)[..., None]
luz = np.clip(((.62 * v + .55 * v * (1 - s)) - .05) * 1.12, 0, 1) ** 1.12 * .92
o = g * (1 - w) + np.dstack([luz * 1.035, luz * 1.005, luz * .98]) * w
o = (np.clip(o, 0, 1) * 255).astype(np.uint8)
cv2.imwrite(os.path.join(d, n), o, [cv2.IMWRITE_JPEG_QUALITY, 92])
cv2.imwrite(os.path.join(d, 'mini', n), cv2.resize(o, (480, 270), interpolation=cv2.INTER_AREA), [cv2.IMWRITE_JPEG_QUALITY, 90])

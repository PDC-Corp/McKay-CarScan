# El garage y la entrada

El garage de atrás de las pantallas es propio: está dibujado entero con Blender (`garage.py`, necesita `pip install bpy`), sin modelos ni fotos de otros.

1. `dibujar.sh` lo dibuja con cada grupo de luces por separado (los programas buscan todo en `/tmp/d`; cambiar la ruta si hace falta).
2. `cuadros.py` junta las luces (con `tono.py` y `noche.py`) y saca `app/ui/garage/`: `ga.jpg` (todo prendido) y `g0.jpg` a `g4.jpg` (cómo se van prendiendo), `gn.png` (grano), `pa.png` (las luces del techo sobre la chapa) y `hu.png` (polvo).
3. `python3 camioneta.py` arma la camioneta de la copia pública en `app/ui/garage/portada/`, con la Hilux propia (`app/datos/autos/pickup-mediana-doble`, CC BY 4.0). Con una carpeta como dato, deja ahí una foto de control.

La copia personal lleva otros cinco en `app/datos/autos-ci/portada/`: la Raptor, y en su carpeta la Ram 2500, el Mustang, la Gladiator y la Wrangler, que arma `entradas.py`. Salen de fotos de Carimagery: git las ignora, no subirlas. Cuáles se ofrecen en Ajustes lo dice `app/datos/entradas.tsv`.
Las ruedas de cada auto están en `app/datos/garage.tsv` y las marca `herramientas/autos/ruedas.py`. Todo lo demás lo hace la app al leer un auto (`app/core/Garage.cs`).

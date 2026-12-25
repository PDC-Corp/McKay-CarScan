# Cómo se hicieron las imágenes de los autos

1. Se bajan los modelos 3D (enlaces en `datos.py`) a `modelos/`. No están en el repo.
2. `IZQ=42 python3 correr.py 1400 18 izq <auto>...` dibuja cada uno con la misma cámara, luz y pintura (usa `estudio3.py` y necesita `pip install bpy`). Las opciones de cada auto están en `autos.py`.
3. `rueda.py` arma las ruedas del Gol y del Bora, que venían sin ellas.
4. `python3 anclas.py <auto>...` calcula dónde van los puntos de cada zona.
5. `python3 -B armar_propias.py izq` pone el fondo y escribe `app/datos/autos/` (y las chicas en `mini/`) y los puntos de `autos.tsv`. Si avisa `CORTADO`, repetir el dibujo con `ACERCA=1.03`.

Desde la 0.6.6 todos miran a la izquierda, como los de Carimagery. Se dibuja el otro costado del auto: no se da vuelta la foto, para no espejar los logos.
Se sacaron 9 imágenes que podían venir de videojuegos (Gol, Bora, Mégane, F-150, Corsa, Duster, Sandero, Onix y Amarok).

## Imágenes de Carimagery (desde la 0.6.4)
`python3 armar_ci.py "<carpeta Autos Carimagery>"` las pasa al fondo de la app, calcula los puntos y arma `autos-ci.tsv` y `disenos-ci.tsv`.
Qué modelo y años lleva cada una: `reglas_ci.py`. Las imágenes quedan en `app/datos/autos-ci/`, que git ignora: no subirlas mientras el repositorio sea público.

## Ruedas y vidrios para el garage (desde la 0.16.0)
`python3 ruedas.py` busca en cada foto las llantas, dónde pisan las cubiertas y los vidrios. Escribe `app/datos/garage.tsv` y, al lado de cada foto de Carimagery, `<id>-v.png` (los vidrios; tampoco se suben). Al agregar fotos hay que volver a correrlo.

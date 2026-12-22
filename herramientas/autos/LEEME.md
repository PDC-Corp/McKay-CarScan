# Cómo se hicieron las imágenes de los autos

1. Se bajan los modelos 3D (enlaces en `datos.py`) a `modelos/`. No están en el repo.
2. `python3 correr.py 1400 18 fin <auto>...` dibuja cada uno con la misma cámara, luz y pintura (usa `estudio3.py` y necesita `pip install bpy`). Las opciones de cada auto están en `autos.py`.
3. `rueda.py` arma las ruedas del Gol y del Bora, que venían sin ellas.
4. `python3 anclas.py <auto>...` calcula dónde van los puntos de cada zona.
5. `python3 armar.py` pone el fondo y escribe `app/datos/autos/`, `autos.tsv` y `disenos.tsv`.

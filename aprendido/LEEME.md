# Lo aprendido, auto por auto

Acá queda lo que contestó cada auto de verdad que leímos: qué se le preguntó, qué dijo, qué quiere decir y qué tan seguro es. Sirve para saber qué falta y para mejorar la app con datos comprobados.

## Cómo está ordenado

| Qué | Dónde |
|---|---|
| Un auto | `autos/<marca-modelo-año-motor>/` |
| Qué auto es, qué se aprendió y qué falta | `auto.md` (lo de abajo lo arma el programa) |
| Cada pregunta y su respuesta | `preguntas.tsv` |
| Los mensajes que se oyen en la red | `escucha.tsv` (si se lo escuchó) |
| Lo que da el motor en su idioma, apagado y en marcha | `motor-en-marcha.tsv` (solo el Palio) |
| Lo propio de cada marca, de todos los autos juntos | `todo.tsv` (lo arma el programa) |

## Qué tan seguro es (columna `estado`)

- **confirmado (norma):** lo dice la norma, igual en todos los autos.
- **confirmado:** se comparó con algo que se ve (el tablero, una puerta, una luz) y dio igual, en más de una lectura o en más de un auto.
- **confirmado en parte:** ese mensaje lleva varios datos, y algunos ya se comprobaron en ese auto.
- **a probar:** tiene sentido, pero se vio una sola vez o sale de una base de datos.
- vacío: contestó y todavía no se sabe qué es.

A la app pasa solo lo confirmado. Lo que está «a probar» puede pasar si en la pantalla dice «a probar».

## Qué no va acá

El chasis va siempre tapado (`936CLYFZ0G0000000`). Nada de patentes, nombres, cédulas ni fotos. El programa revisa cada archivo y no lo guarda si encuentra un chasis entero. Los números de serie de las piezas tampoco: el programa los cambia por ceros. No van las lecturas de autos virtuales ni las copias enteras de un auto.

## Cómo se agrega

```
python3 herramientas/puente/aprender.py --auto peugeot-208-2016-1.5-nafta --familia psa lectura.txt respuestas/
```

Entiende las lecturas de la app y las respuestas de «Aprender con Claude». Lo escrito a mano en `que_es` y `estado` no se pisa. Más en `herramientas/puente/LEEME.md`.

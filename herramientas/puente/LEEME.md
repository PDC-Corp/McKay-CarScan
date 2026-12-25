# «Aprender con Claude»: cómo se usa desde el chat

La app abre una carpeta y se queda esperando preguntas. Quien pregunta deja un archivo; la app se lo hace al auto y deja otro con lo que contestó. **Solo lee**: lo controla `app/core/Puente.cs`, y `ci/PruebaPuente.cs` prueba que nada más pueda pasar.

## Con el auto enchufado

1. La persona toca «Empezar» en la app y pega el mensaje en el chat. El mensaje trae la ruta de la carpeta: `Documentos\McKay CarScan\Puente`.
2. Leer `LEEME.txt` (están todas las órdenes y cómo vienen las respuestas) y `estado.txt` de esa carpeta. Hace falta que la carpeta `McKay CarScan` esté conectada al chat desde la app de escritorio.
3. Dejar `pedidos\001.txt`, esperar `respuestas\001.txt`, pensar, y seguir con el 002. Pedidos cortos, de 1 a 3 minutos.
4. **Si no se ve la carpeta:** escribir las preguntas en un bloque para que la persona las pegue en la app («Si Claude no ve la carpeta») y después pegue la respuesta en el chat.
5. **Sin internet:** la app trae listas preparadas (`app/datos/guiones`). Las respuestas quedan en `respuestas\` y, la vez siguiente, en `hechos\`.

Ratos de 20 o 30 minutos: con el motor apagado la app corta sola a los 30, o si la batería baja de 11,7 V.

## En qué orden conviene preguntar

1. `app` y las preguntas de la norma: ¿lo que muestra la app es lo que dijo el auto y lo que se ve en el tablero?
2. `direcciones`, y con el motor apagado `direcciones todas`: ¿quién contesta?
3. `cada 22F190 22F187 22F195 1902FF`: quién es cada una y qué errores guarda.
4. Los km: la app ya busca el número del tablero en todo lo que conteste. Primero los rangos cortos; los de 1.024 llevan casi dos minutos cada uno.
5. Lo que contestó y no se sabe qué es: `repetir`, o `listo` para que la persona cambie algo, y comparar.

Si algo pide modo taller (7E, 7F) o clave (33), se anota y no se insiste: esta app no abre sesiones.

## Al terminar

```
python3 herramientas/puente/aprender.py --auto peugeot-208-2016-1.5-nafta --familia psa <respuestas y lecturas>
```

Después, a mano: completar `que_es` y `estado` en `preguntas.tsv` y `escucha.tsv`, y contar en `auto.md` qué se aprendió y qué falta. Volver a correrlo con `--todo` y guardar en GitHub.

`familia`: psa, fiat, renault, vw, ford, gm, toyota, honda, nissan, hyundai, bmw... Son las de `app/datos/computadoras.tsv`.

## De lo aprendido a la app

- Km o computadora nueva: se agrega en `herramientas/modulos` (ver su LEEME) y sale en `kilometros.tsv` o `computadoras.tsv`.
- Mensaje de la red: en `herramientas/mensajes` (ver su LEEME) y sale en `mensajes.tsv`.
- La lectura del auto, con el chasis tapado, va a `ci/datos` y se suma una prueba que la repita: así no se rompe más.
- Lo que se vio en un solo auto entra como «a probar».

`python3 herramientas/puente/aprender.py --probar` controla el programa.

# «Aprender con Claude»: cómo se usa desde el chat

La app abre una carpeta y se queda esperando preguntas. Quien pregunta deja un archivo; la app se lo hace al auto y deja otro con lo que contestó. **Solo lee**: lo controla `app/core/Puente.cs`, y `ci/PruebaPuente.cs` prueba que nada más pueda pasar.

Desde la 0.27 está también **«Preguntarle a Claude»**, la charla al costado de cualquier pantalla: usa la misma carpeta y las mismas órdenes, pero no ocupa el adaptador. Si `estado.txt` dice «charla:» en lugar de «puente:», es esa: empezar por `informe.txt` y contestar con `leido` y `decir`.

## Con el auto enchufado

1. La persona toca «Empezar» en la app y pega el mensaje en el chat. El mensaje trae la ruta de la carpeta: `Documentos\McKay CarScan\Puente`.
2. Leer `LEEME.txt` (están todas las órdenes y cómo vienen las respuestas) y `estado.txt` de esa carpeta. Hace falta que la carpeta `McKay CarScan` esté conectada al chat desde la app de escritorio.
3. **Hablarle por la app, no por el chat:** la persona está en el auto mirando la app. `decir`, `paso 1 de 5`, `pedir puerta`, `probar freno` y `preguntar` salen en la pantalla, con dibujo. Lo que ella escribe llega en `estado.txt` y en la respuesta siguiente (renglones `P`).
4. Dejar `pedidos\001.txt`, esperar `respuestas\001.txt`, pensar, y seguir con el 002. Pedidos cortos, de 1 a 3 minutos.
5. **Si no se ve la carpeta:** escribir las preguntas en un bloque para que la persona las pegue en la app («Claude no ve la carpeta») y después pegue la respuesta en el chat.
6. **Sin internet:** la app trae listas preparadas (`app/datos/guiones`). Las respuestas quedan en `respuestas\` y, la vez siguiente, en `hechos\`.

Ratos de 20 o 30 minutos: con el motor apagado la app corta sola a los 30, o si la batería baja de 11,7 V.

## En qué orden conviene preguntar

1. `app` y las preguntas de la norma: ¿lo que muestra la app es lo que dijo el auto y lo que se ve en el tablero?
2. `escuchar` y `direcciones`: ¿quién contesta? La app llama solo a los números que se conocen de esa marca. Hasta la 0.40 había `direcciones todas`, que llamaba a los 256: se sacó, porque entre esos hay números que los autos usan para avisar una falla o para calibrar el sensor del volante (`app/core/NoTocar.cs`).
3. `cada 22F190 22F187 22F195 1902FF`: quién es cada una y qué errores guarda.
4. Los km: la app ya busca el número del tablero en todo lo que conteste. Primero los rangos cortos; los de 1.024 llevan casi dos minutos cada uno.
5. Lo que se oye y no se sabe qué es: `probar` (la persona hace algo y la app se queda con lo que cambió y volvió) y `comparar` (con el motor en marcha, qué mensajes se mueven igual que las vueltas o la temperatura).
6. En Peugeot y Citroën hasta cerca de 2017: `a 6B5 sola`, `a 6AD sola` y `a 6A8 sola`, o la lista «Motor, frenos y dirección». La carrocería, el tablero y el airbag no se alcanzan con este cable.
7. En los Fiat como el Palio: `a 8110F1 sola` para el motor, y la lista del tablero y la carrocería (`7B0:85` y `7B0:04`) por la red de 50.

Si algo pide modo taller (7E, 7F) o clave (33), se anota y no se insiste: esta app no abre sesiones de taller.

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

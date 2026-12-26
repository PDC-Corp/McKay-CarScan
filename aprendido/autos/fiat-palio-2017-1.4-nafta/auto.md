# Fiat Palio Attractive 2017, 1.4 8v nafta (sin GNC)

- **Cómo habla el motor:** por la línea vieja (K, contacto 7), ISO 14230 de inicio rápido. Contesta como 10.
- **Cómo hablan las demás entre ellas:** por los contactos 6 y 14, CAN de **50 kbps**, números cortos. Llega al enchufe y se la oye con el cable común.
- **Chasis:** la computadora del motor lo tiene en blanco (contesta FF FF FF...). El de la cédula empieza con 8AP19647.
- **Leído:** 25/12/2026. A la mañana con la 0.17 (motor apagado) y de 21:40 a 22:02 con la 0.20 (contacto y en marcha).

## Qué se aprendió

- **Los km pasan solos por la red de 50:** mensaje **603**, 20 bits = **156.635 km**, igual que el tablero. La app los lee sola desde la 0.21.
- **El mapa de la red es el mismo del Fiat Ducato X250 y el Stilo.** Se comprobó en este auto, haciendo cada cosa: puerta del conductor, luces de posición, bajas y altas, giro izquierdo, freno de mano, pedal de freno. Y comparando con lo que da la norma: temperatura, vueltas y batería.
- La computadora de viaje cierra sola: 887,3 km en 41 h 7 min dan 21,6 km/h, y el mensaje dice 21. La nafta (27) y lo que puede andar (181 km) también cierran con el consumo que muestra (14,2 cada 100). Falta mirarlo en el tablero.
- **No da los km por la norma** (01A6: dice que no lo tiene).
- El programa del motor es **313BB15** (0904).
- **La mezcla la da en otra escala:** 0107 dice de 55 a 74 % con el motor andando bien, y 0106 parece un número con signo (00 es cero). No se sabe leer: la app no la muestra ni opina.
- **Al motor solo (8110F1) no contestó**, y a todas a la vez dice que esa clase de pregunta no la acepta (11). Lo más probable es que haya que empezar la charla hablándole a él: en un Peugeot 407 por la línea vieja pasó lo mismo, con el mismo rechazo, y se arregló cerrando la charla, esperando 6 segundos callado y saludando solo al motor (torzilla0/407canim). La app lo hace así desde la 0.22.
- **Se trabó una vez** después de llamar a una computadora que no está (8111F1): hacía falta cerrar la línea (ATPC). Corregido en la 0.21.

## Qué falta

- Preguntarle al motor empezando la charla con él (`a 8110F1 sola`): 1A80 a 1A9F y 2100 a 21FF.
- Preguntarles al tablero (`7B0:85`) y a la carrocería (`7B0:04`) por la red de 50. Sale de programas de otros autos con la misma red: puede que contesten o puede que pidan abrir antes la charla (`sola`, desde la 0.22.2). La lista «El tablero y la carrocería» lo hace sola.
- Ver que el 603 suba después de andar unos km.
- Giro derecho, las otras puertas, el cinturón, la marcha atrás y la nafta.

<!-- lo que sigue lo arma aprender.py -->
## Qué se le preguntó

| A quién | Contestó | Preguntas que contestó | Dijo que no | No contestó | Rangos |
|---|---|---|---|---|---|
| todas a la vez | 10 | 34 | 23 | 0 | - |
| 8110F1 | nadie | 0 | 0 | 15 | 1A80-1A9F, 2100-21FF |
| 8111F1 | nadie | 0 | 0 | 2 | - |

- **Contestó y todavía no se sabe qué es:** 0.
- **Con km:** mensaje 603 de la red (confirmado en parte).
- **Mensajes que se oyen:** 27. Se sabe qué dicen 17.
<!-- hasta acá -->

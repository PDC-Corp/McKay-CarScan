# Fiat Palio Attractive 2017, 1.4 8v nafta (sin GNC)

- **Cómo habla el motor:** por la línea vieja (K, contacto 7), ISO 14230 de inicio rápido. Contesta como 10.
- **Cómo hablan las demás entre ellas:** por los contactos 6 y 14, CAN de **50 kbps**, números cortos. Llega al enchufe y se la oye con el cable común.
- **Chasis:** la computadora del motor lo tiene en blanco (contesta FF FF FF...). El de la cédula empieza con 8AP19647.
- **Leído:** 25/12/2026. A la mañana con la 0.17 (motor apagado) y de 21:40 a 22:02 con la 0.20 (contacto y en marcha). 26/12/2026, de 14:11 a 14:25, con la 0.22.2 (motor apagado).

## Qué se aprendió

- **El tablero (`7B0:85`) y la carrocería (`7B0:04`) contestan por la red de 50, pero primero hay que abrirles la charla** (`10 81`, contestan `50 81`). Si pasan unos segundos callados, se cierra y hay que abrirla de nuevo. **El motor contesta si se empieza la charla con él solo**, después de 6 segundos callado.
- **Los km totales están en el tablero (`2121`): 156.666**, igual que lo que mostraba. Se buscó ese número en los 247 datos distintos que dieron las tres computadoras, de 16 formas: **no está en ninguna otra**. El motor dice que no a `2103`. En este auto no hay con qué comparar el tablero.
- **El `603` subió igual que el tablero** después de andar 31 km.
- **Tres errores en la carrocería, los tres «pasando ahora»:** `B1015` luz de patente (había una lamparita quemada), `U1726` no puede hablar con la computadora del airbag y `B1005` tensión de batería. Los dos últimos salen de la tabla del Ducato en PSA-RE. Motor y tablero, sin errores.
- **Cuándo se programó cada una (`1A99`):** motor 18/03/2016, tablero 05/04/2016, carrocería 22/04/2016. Son cercanas: el tablero parece de la época del auto. No prueba que sea el original.
- **El tablero y la carrocería guardan la misma configuración (`2123`)**, con la fecha de la carrocería adentro. Si en otro auto no coincidieran, podría ser un tablero de otro auto. A probar.
- **Puertas, baúl, giro derecho y cinturón:** probados tocando cada cosa. Están en el mismo orden que en el Punto 188.
- **Buscar en la red de 50 no sirve para saber quién está:** contestó 0 de 255, con el tablero y la carrocería ahí. Las que tienen la charla cerrada no aparecen.
- **Los km pasan solos por la red de 50:** mensaje **603**, 20 bits = **156.635 km**, igual que el tablero. La app los lee sola desde la 0.21.
- **El mapa de la red es el mismo del Fiat Ducato X250 y el Stilo.** Se comprobó en este auto, haciendo cada cosa: puerta del conductor, luces de posición, bajas y altas, giro izquierdo, freno de mano, pedal de freno. Y comparando con lo que da la norma: temperatura, vueltas y batería.
- La computadora de viaje cierra sola: 887,3 km en 41 h 7 min dan 21,6 km/h, y el mensaje dice 21. **La nafta no se sabe si va en litros o en porcentaje.** Porcentaje: dio 20 con la aguja en 1/4. Litros: así es en el Ducato, y lo que dice que puede andar (181 km con 26, 127 km con 20) da unos 15 litros cada 100. Se sabe llenando el tanque: tiene que dar 48 o cerca de 100.
- **No da los km por la norma** (01A6: dice que no lo tiene).
- El programa del motor es **313BB15** (0904).
- **La mezcla la da en otra escala:** 0107 dice de 55 a 74 % con el motor andando bien, y 0106 parece un número con signo (00 es cero). No se sabe leer: la app no la muestra ni opina.
- **El 25/12 al motor solo (8110F1) no contestó**, y a todas a la vez dice que esa clase de pregunta no la acepta (11). Lo más probable es que haya que empezar la charla hablándole a él: en un Peugeot 407 por la línea vieja pasó lo mismo, con el mismo rechazo, y se arregló cerrando la charla, esperando 6 segundos callado y saludando solo al motor (torzilla0/407canim). La app lo hace así desde la 0.22.
- **Se trabó una vez** después de llamar a una computadora que no está (8111F1): hacía falta cerrar la línea (ATPC). Corregido en la 0.21.

## Qué falta

- **Segunda copia, preparada el 26/12 y sin hacer.** Está en «para probar (segunda copia).txt»: va en la carpeta del auto con el nombre «para probar.txt» y la app la corre sola al copiarlo. Sirve para comprobar el tablero y la carrocería, y para ver qué dice el motor en su idioma con el motor en marcha (145 preguntas, dos vueltas, con los datos de la norma al lado para comparar). Con más km que 156.666, además se ve si algún otro dato subió igual que el tablero.

- **Airbag:** ver si la luz prende unos segundos al poner el contacto. No se le habló: habría que abrirle la charla, y eso no está autorizado.
- **Frenos y dirección:** no se llegó.
- La nafta, antes y después de llenar el tanque. La puerta trasera derecha y la marcha atrás.
- Qué es `212D` = 20/01/2018 en el tablero, y casi todo lo que da el motor en `21xx`.

<!-- lo que sigue lo arma aprender.py -->
## Qué se le preguntó

| A quién | Contestó | Preguntas que contestó | Dijo que no | No contestó | Rangos |
|---|---|---|---|---|---|
| todas a la vez | 10 | 34 | 23 | 0 | - |
| 7B0:04 | 7C0, 7C0:F1 | 40 | 2 | 0 | 1A80-1A9F, 2100-21FF |
| 7B0:85 | 7C3, 7C3:F1 | 39 | 3 | 0 | 1A80-1A9F, 2100-21FF |
| 8110F1 | 10 | 162 | 3 | 3 | 1A80-1A9F, 2100-21FF |
| 8111F1 | nadie | 0 | 0 | 2 | - |

- **Contestó y todavía no se sabe qué es:** 221: 7B0:04 1A80, 7B0:04 1A91, 7B0:04 1A92, 7B0:04 1A93, 7B0:04 1A94, 7B0:04 1A95, 7B0:04 1A96, 7B0:04 1A97, 7B0:04 1A98, 7B0:04 210B, 7B0:04 2126, 7B0:04 2127, 7B0:04 212A, 7B0:04 212B, 7B0:04 212D, 7B0:04 2133, 7B0:04 2134, 7B0:04 2135, 7B0:04 2136, 7B0:04 2139, 7B0:04 213C, 7B0:04 213E, 7B0:04 2182, 7B0:04 2190, 7B0:04 21A1 y más.
- **Con km:** 7B0:85 2121 (confirmado), 7B0:85 2132 (a probar), 7B0:85 2138 (a probar), 8110F1 210C (a probar), mensaje 603 de la red (confirmado en parte).
- **Mensajes que se oyen:** 27. Se sabe qué dicen 17.
<!-- hasta acá -->

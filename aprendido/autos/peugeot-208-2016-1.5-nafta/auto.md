# Peugeot 208 Allure 2016, 1.5 nafta (hecho en Brasil)

- **Cómo habla:** CAN de 500 kbps, números cortos (contactos 6 y 14).
- **Chasis:** 936CLYFZ0G0000000 (tapado).
- **Leído:** 24/12/2026 (0.15.2), 25/12/2026 a la mañana (0.17.0) y a las 20:59 (0.19.0, contacto puesto y motor apagado: la primera vez que se lo escuchó).

## Qué se aprendió

- **Los km pasan solos por la red:** mensaje 552, bytes 5 a 7 = **120.911 km**. Falta compararlo con el tablero.
- **No da los km por la norma** (01A6 no contesta).
- **Se oyen 33 mensajes** por los contactos de siempre. No hace falta otro adaptador.
- **Comprobado en este auto:** el pedal de freno y la puerta del conductor (412; Juan los movió y cambió justo eso), y la temperatura del refrigerante (488: 44 °C, lo mismo que dio la norma en el momento).
- **Nuevo:** el pedal de embrague está en el 348, byte 5 (C6 suelto, CE pisado). Se vio una vez.
- El 552, bytes 1 a 4, es un reloj: sube solo todo el tiempo. No es un dato que cambie por tocar algo.
- **La batería (592) no viene en este auto:** manda FE, que quiere decir «no lo sé». La app lo leyó como 254 % y 97 °C: es un error de la app.
- **La luz de falla del motor (488)** aparece pedida con el contacto puesto y el motor apagado, y no hay ningún código guardado. A esa altura es normal que esté prendida. La app no tiene que avisar por eso.
- El motor contesta todo lo de la norma: 20 datos en vivo, los errores y 6 autochequeos.
- A las preguntas de taller (22 y 19) no contestó nadie: ni el motor, ni la caja, ni los frenos, ni la dirección, ni la de carrocería. Lo más probable es que pidan antes el modo taller, que la app no abre. Falta confirmarlo.

## Qué falta

- Comparar con el tablero los 120.911 km y la nafta (4,5 litros, con la reserva prendida).
- Escucharlo con el motor en marcha y enseñarle luces, giros y limpiaparabrisas.
- `direcciones todas`, con el motor apagado: por si alguna contesta en un número que no tenemos.

<!-- lo que sigue lo arma aprender.py -->
## Qué se le preguntó

| A quién | Contestó | Preguntas que contestó | Dijo que no | No contestó | Rangos |
|---|---|---|---|---|---|
| todas a la vez | 7E8 | 39 | 0 | 10 | - |
| 6A8 | nadie | 0 | 0 | 1 | - |
| 6A9 | nadie | 0 | 0 | 5 | - |
| 6AD | nadie | 0 | 0 | 5 | - |
| 6B5 | nadie | 0 | 0 | 5 | - |
| 752 | nadie | 0 | 0 | 5 | - |
| 7E0 | nadie | 0 | 0 | 4 | - |

- **Contestó y todavía no se sabe qué es:** 0.
- **Con km:** mensaje 552 de la red (a probar).
- **Mensajes que se oyen:** 33. Se sabe qué dicen 15.
<!-- hasta acá -->

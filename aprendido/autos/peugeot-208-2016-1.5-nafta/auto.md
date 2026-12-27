# Peugeot 208 Allure 2016, 1.5 nafta (hecho en Brasil)

- **Cómo habla:** CAN de 500 kbps, números cortos (contactos 6 y 14). Red AEE2010.
- **Chasis:** 936CLYFZ0G0000000 (tapado).
- **Leído:** 24/12/2026 (0.15.2) y 25/12/2026: a la mañana (0.17), a las 20:59 (0.19) y de 21:12 a 21:28 con la 0.20, con el motor en marcha. 27/12/2026, de 0:00 a 0:19, con la 0.24.1 (copia entera y preguntas).

## Qué se aprendió

- **Los km pasan solos por la red:** mensaje **552**, bytes 5 a 7 = **120.911 km**, igual que el tablero. Los bytes 1 a 4 son un reloj.
- **No da los km por la norma** (01A6 no contesta).
- **Se oyen 33 mensajes** por los contactos de siempre.
- **Comprobado haciendo cada cosa:** pedal de freno, puerta del conductor, luces bajas y altas, giro izquierdo, cinturón (572), pedal de embrague (348). **Comparado con la norma o el tablero:** km, reserva, temperatura, vueltas, voltaje (50D) y si el motor está en marcha (572).
- **Cuatro computadoras avisan solas si tienen fallas guardadas** (788 motor, 78D ABS, 792 carrocería, 795 dirección): las cuatro dicen que no. Falta verlo en un auto que tenga alguna.
- **La batería (592) no viene en este auto:** manda FE, que quiere decir «no lo sé». La app mostraba 254 % y 97 °C. Corregido en la 0.21.
- **La luz de falla no es la del 488** (queda siempre prendida): es la del 348, que se apaga al arrancar. El aire que entra tampoco es el del 488: queda clavado en 20 °C. Corregido en la 0.21.
- El motor contesta todo lo de la norma: 20 datos en vivo, los errores y 6 autochequeos.
- **La nafta está muy corregida:** con el motor caliente (80 a 85 °C) agrega de 22 a 24 % de más, sin ninguna falla guardada. Lo normal es hasta 10. Puede entrar aire de más, faltar presión o haber un inyector sucio.
- **El motor (6A8), los frenos (6AD) y la dirección (6B5) contestan en su idioma, con el saludo** (`81`, contestan `C1 D0 8F`). Visto el 27/12, con el motor apagado. Las tres, sin errores (`17FF00` = `57 00`). Hasta la 0.21 esta página decía que ninguna se alcanzaba: se les preguntaba en un idioma que no hablan.
- **Los km no están en ninguna de las tres**, por lo que se pudo ver: el número del tablero no apareció en lo que contestaron. `21CF` y `2187` no los tienen, y `218701` dice «ahora no puede» (22) en motor y frenos.
- **El 552 subió igual que el tablero:** 120.911 el 25/12 y **120.926** el 27/12.
- **Es de caja manual** (lo dijo el dueño): 6A9 no contesta porque no hay computadora de caja.
- **Comprobado también, haciendo cada cosa:** puerta del acompañante, puerta trasera izquierda, baúl, giro derecho, marcha atrás y freno de mano.
- **La luz del motor prende con el contacto puesto y se apaga al arrancar:** normal.
- **La mezcla, otra vez igual:** larga de 23,4 a 24,2 % y corta de 1,6 a 8,6 %, regulando y con el motor de 56 a 70 °C. Sin errores.
- **Carrocería (752), tablero (75F) y airbag (744): van por los contactos 3 y 8**, y este cable no llega a esos dos juntos. Al airbag se le hicieron cuatro preguntas y no contestó.

## A probar

- **Fechas:** dirección 18/04/2015 y frenos 09/04/2015 (salen igual en `2182`, en decimal, y en `21FE`, en hexadecimal); motor 13/08/2015 (solo `21FE`). Son cercanas: nada hace pensar en una pieza cambiada. El auto es modelo 2016.
- **El reloj del 552** (bytes 1 a 4, en décimas de segundo) sigue contando con el auto dormido: entre dos lecturas separadas por 97.053 s avanzó 97.049. Para atrás, arranca de cero cerca del 05/02/2025. Puede ser un corte de batería. No se sabe, y no dice nada de los km.
- **La nafta (612)** da 0,0 L con la aguja en vacío. Falta verla con otra cantidad.
- `21A0`, `21B2`, `21BF`, `21D3`, `21DF`, `21F0` y `21F1` de los frenos no cambian al pisar el pedal.
- Un rango `2100-217F` a la dirección la dejó callada después de 8 preguntas, y los frenos no contestaron el saludo enseguida. A los 6 minutos las dos contestaban bien.

## Qué falta

- Con un adaptador que lleve los contactos 3 y 8 a los 6 y 14, preguntarles los km al tablero y a la carrocería.
- Otra copia, para comprobar los frenos y la dirección. La puerta trasera derecha y la nafta.
- Saber por qué corrige tanto la mezcla: lo tiene que ver un mecánico.
- Qué quieren decir los datos propios del motor, los frenos y la dirección (`21xx`).

<!-- lo que sigue lo arma aprender.py -->
## Qué se le preguntó

| A quién | Contestó | Preguntas que contestó | Dijo que no | No contestó | Rangos |
|---|---|---|---|---|---|
| todas a la vez | 7E8 | 39 | 0 | 25 | - |
| 6A8 | 688 | 21 | 242 | 4 | 2100-217F |
| 6A9 | nadie | 0 | 0 | 7 | - |
| 6AD | 68D | 17 | 117 | 5 | - |
| 6B5 | 695 | 13 | 126 | 15 | 2100-217F |
| 744 | nadie | 0 | 0 | 4 | - |
| 752 | nadie | 0 | 0 | 5 | - |
| 7E0 | nadie | 0 | 0 | 4 | - |
| otros 237 números, buscando quién hay | nadie | 0 | 0 | 237 | - |

- **Contestó y todavía no se sabe qué es:** 32: 6A8 2193, 6A8 21A0, 6A8 21A1, 6A8 21A2, 6A8 21A3, 6A8 21B0, 6A8 21C0, 6A8 21C1, 6A8 21C2, 6A8 21C3, 6A8 21C4, 6A8 21C5, 6A8 21C6, 6A8 21D1, 6AD 218F, 6AD 21A0, 6AD 21B2, 6AD 21BF, 6AD 21D3, 6AD 21DF, 6AD 21F0, 6AD 21F1, 6AD 21FC, 6AD 21FD, 6AD 21FF y más.
- **Con km:** mensaje 552 de la red (confirmado).
- **Mensajes que se oyen:** 33. Se sabe qué dicen 20.
<!-- hasta acá -->

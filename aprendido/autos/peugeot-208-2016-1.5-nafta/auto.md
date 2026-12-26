# Peugeot 208 Allure 2016, 1.5 nafta (hecho en Brasil)

- **Cómo habla:** CAN de 500 kbps, números cortos (contactos 6 y 14). Red AEE2010.
- **Chasis:** 936CLYFZ0G0000000 (tapado).
- **Leído:** 24/12/2026 (0.15.2) y 25/12/2026: a la mañana (0.17), a las 20:59 (0.19) y de 21:12 a 21:28 con la 0.20, con el motor en marcha.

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
- **Las otras computadoras no contestaron, pero se les preguntó en un idioma que no hablan.** Se llamó a los números 7xx y a las conocidas (6A8, 6A9, 6AD, 6B5) con 22xxxx y 19xx, que son las preguntas modernas. Según PSA-RE, en este auto:
  - **Motor (6A8), ABS (6AD) y dirección (6B5): están en la red que sale por 6 y 14.** Los 33 mensajes que se oyeron son de esa red, y muchos los mandan ellas. Hablan un idioma más viejo (KWP): se saludan con 81, se leen con 21xx y los errores con 17FF00. La dirección del 208 hecho en Brasil está en esa base (DAE_A515).
  - **Carrocería (752), tablero (75F) y airbag (744): van por los contactos 3 y 8**, y este cable no llega a esos dos juntos.
- Hasta la 0.21 esta página decía que ninguna se alcanzaba. Estaba mal para las tres primeras.

## Qué falta

- **Lo primero:** la lista «Motor, frenos y dirección» (0.22), con el motor apagado. Ver si contestan sin saludo, o con el saludo.
- Con un adaptador que lleve los contactos 3 y 8 a los 6 y 14, preguntarles los km al tablero y a la carrocería.
- Las otras puertas, el giro derecho, la marcha atrás y la nafta.
- Medir de nuevo la mezcla con el motor caliente, después de limpiar o revisar la admisión.

<!-- lo que sigue lo arma aprender.py -->
## Qué se le preguntó

| A quién | Contestó | Preguntas que contestó | Dijo que no | No contestó | Rangos |
|---|---|---|---|---|---|
| todas a la vez | 7E8 | 39 | 0 | 25 | - |
| 6A8 | nadie | 0 | 0 | 4 | - |
| 6A9 | nadie | 0 | 0 | 5 | - |
| 6AD | nadie | 0 | 0 | 5 | - |
| 6B5 | nadie | 0 | 0 | 5 | - |
| 752 | nadie | 0 | 0 | 5 | - |
| 7E0 | nadie | 0 | 0 | 4 | - |
| otros 238 números, buscando quién hay | nadie | 0 | 0 | 238 | - |

- **Contestó y todavía no se sabe qué es:** 0.
- **Con km:** mensaje 552 de la red (confirmado).
- **Mensajes que se oyen:** 33. Se sabe qué dicen 20.
<!-- hasta acá -->

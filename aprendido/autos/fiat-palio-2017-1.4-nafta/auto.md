# Fiat Palio Attractive 2017, 1.4 8v nafta

- **Cómo habla:** por la línea vieja (K, contacto 7), ISO 14230 de inicio rápido. El motor contesta como 10.
- **Chasis:** la computadora lo tiene en blanco (contesta FF FF FF...), así que por ahí no se puede saber qué auto es. El de la cédula empieza con 8AP19647.
- **Leído:** 25/12/2026, con la versión 0.17, motor apagado.

## Qué se aprendió

- El motor contesta lo de la norma: 19 datos y 2 autochequeos.
- **No da los km por la norma** (01A6: dice que no lo tiene).
- El programa del motor es **313BB15** (0904).
- Con el motor apagado, los ajustes de combustible dan -100 % y 71 %. No es una falla: sin el motor en marcha ese número no dice nada. La app ya no los muestra así.

## Qué falta

- Preguntarle los km al motor hablándole directo (la app lo hace desde la 0.19, con el pedido de los Fiat de esta clase). Falta verlo en este auto.
- La lista «Todo lo que sabe la computadora del motor»: 1A80 a 1A9F y 2100 a 21FF, a ver qué más guarda.
- Escuchar el tablero por los contactos 6 y 14, a 50 kbps. No se sabe si llega al enchufe.

<!-- lo que sigue lo arma aprender.py -->
## Qué se le preguntó

| A quién | Contestó | Preguntas que contestó | Dijo que no | No contestó | Rangos |
|---|---|---|---|---|---|
| todas a la vez | 10 | 34 | 2 | 0 | - |

- **Contestó y todavía no se sabe qué es:** 0.
- **Con km:** todavía ninguna.
<!-- hasta acá -->

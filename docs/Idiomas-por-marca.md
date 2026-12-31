# Qué idioma se prueba en cada marca, y en qué orden

La tabla que usa la app es `app/datos/idiomas.tsv`; el código, `app/core/Idiomas.cs`; las pruebas, `ci/PruebaIdiomas.cs`. **La app solo lee.** Ningún idioma nuevo se vio todavía en un auto con esta app: lo leído así lleva el cartel «Idioma nuevo» y va como dudoso.

| Marca | 1.º | 2.º | 3.º |
|---|---|---|---|
| Chevrolet | la norma | **GMLAN**: va solo | |
| Renault | la norma | **KWP por la red (contactos 6 y 14)**: primero sin abrir nada; con permiso, `10 C0` | **contacto 7** (Clio II, Kangoo, Symbol): con permiso |
| Nissan | la norma | **KWP por la red**: primero sin abrir nada; con permiso, `10 81` | |
| Volkswagen | la norma | **TP 2.0**: con permiso; `10 89` solo si se niega sin eso | **contacto 7** (Gol, Fox, Suran, Bora): con permiso y con un chip STN |
| Peugeot y Citroën | la norma | KWP con saludo `81` (visto en un 208 y un C3) | |
| Fiat de línea vieja | la norma | línea de 50, `10 81` (visto en un Palio) | |
| Ford | la norma | la norma, por los contactos 3 y 11 | |

## Reglas

1. Primero la norma. El otro idioma, solo con las computadoras que no contestaron, y solo el de esa marca. Nunca un barrido.
2. Lo que se lee sin pedir nada va solo. Si hay que abrir una charla, la persona toca «Probar otro idioma» (`LectorModulos.Permiso`), con el motor apagado y el auto quieto. Se ofrece solo si no contestaron el tablero o los frenos.
3. Dos intentos como mucho. Si dos computadoras no dicen nada, ese auto no habla ese idioma y no se sigue.
4. Si se niega o pide clave, no se insiste. La charla que se abre, se cierra (`10 81`, o `A8` en TP 2.0). **Al airbag nunca se le abre.** En Chevrolet se lee con el botón de siempre, con el motor apagado, porque contesta sin charla.
5. Se miran las fallas del motor (`03` y `07`) antes y después. Si aparece una nueva, se dice.
6. En Chevrolet la computadora dice qué es (`1A B0`): 28 frenos, 30 o 31 dirección, 40 carrocería, 58 airbag, 60 tablero. Si no es la que se esperaba, no se le pregunta más.
7. Un código de chasis o de carrocería leído en el idioma de la marca no se busca en la lista de la norma: en Chevrolet, C0040 es el sensor de una rueda, y en la norma, el pedal de freno. Si dos documentos de la marca no lo explican, va sin explicación (`CodigosDb.PropioDelIdioma`).

## Volkswagen viejos, en detalle (`VwViejos.cs`)

- Se despierta a cada una con su número, a 5 bits por segundo: 17 tablero, 03 frenos, 44 dirección, 09 carrocería. Se prueba a 9600 y a 10400 (los frenos, al revés). Ella dice qué habla: `01 8A` es KWP1281 (de a un byte), `6B 8F` y parecidas, KWP2000.
- Los km salen del grupo 2 del tablero, de a 10. La tabla de VAG-COM lo dice para el Golf IV y el Bora; en Gol, Fox y Suran falta verlo.
- Hace falta un chip STN con versión 4.2 o más nueva. Con un ELM327 no se ofrece.
- Si el motor no contesta la norma, Inicio ofrece «Probar como Volkswagen viejo».

## Lo que quedó afuera, y por qué

- **Fiesta, EcoSport y Ka viejos** (frenos y airbag por el contacto 7): se sabe en qué dirección están (28 y 58), pero no está publicado cómo hay que armarles la pregunta.
- **Peugeot, Citroën (3 y 8), Fiat (1 y 9), Chevrolet (1)**: van por contactos que el adaptador no toca.

## Cómo reconocerlo en una lectura guardada

En el resumen dice `IDIOMA NUEVO: gmlan (Chevrolet), a probar`. En lo crudo: `ATCAF0` y `03A98112…` es Chevrolet; `ATSPB` con `C00010000301`, Volkswagen; `ATIIA97` y muchos `STPX D:` de un byte, Volkswagen viejo; `10C0` y `17FF00`, Renault. Si se probó porque la persona lo pidió, hay una nota «Se prueba otro idioma».

# A quién le pregunta la app, y qué hace si no contesta

**La app solo lee.** La regla es la misma en todas las marcas (`app/core/LasDemas.cs`, `Obd.PreguntarModulos`). Las direcciones están en `app/datos/computadoras.tsv`, cada una con su fuente; los idiomas de cada marca, en `app/datos/idiomas.tsv` (`app/core/Idiomas.cs`). Pruebas: `ci/PruebaMarcas.cs` y `ci/PruebaIdiomas.cs`.

## Los números que no se tocan

Algunos autos usan para hablar entre ellos números que en otras marcas son para preguntar. En un Peugeot, llamar al `7C0` puede entenderse como «calibrá el sensor del volante». Por eso hay una lista por marca (`app/core/NoTocar.cs`), sacada de PSA-RE y de opendbc:

| Marca | Números | Para qué los usa el auto |
|---|---|---|
| Peugeot, Citroën, DS | `762` `766` a `76A` `76D` `76F` a `778` `77B` a `77D` | Cada computadora le avisa a la carrocería la falla que acaba de guardar |
| Peugeot, Citroën, DS | `7C0` | Calibrar el sensor del volante |
| Peugeot, Citroën, DS | `60F` `612` `633` `652` `705` `71E` `72B` `782` `787` a `78A` `78C` `78D` `78F` a `793` `795` a `798` `79B` `79D` `7A0` `7E2` `7F2` | Hablar entre ellas. El `7E2` se oyó en un C3 de verdad |
| Hyundai, Kia | `7C0` | Calibrar el sensor del volante |
| Volkswagen, Audi, Seat | `7C0` `7C2` | Calibrar el sensor del volante |
| Volkswagen, Audi, Seat | `700` `704` | Hablar entre ellas |
| Chevrolet | `77B` `780` a `78A` | Avisar fallas |
| Chevrolet | `741` `743` `778` `7F0` `7F2` | Hablar entre ellas |
| Fiat y las de su familia | `73E` `749` | Hablar entre ellas |

- **No hay ninguna búsqueda.** Hasta la 0.40, «Aprender con Claude» podía llamar a 256 números seguidos. Eso ya no existe: se le habla solo a una dirección que esté en la tabla.
- **Antes de hablar por una línea nueva, se escucha.** Si ese número ya lo está usando el auto, no se le habla.
- **Si no se sabe la marca,** valen las listas de todas juntas.
- Todo pasa por una sola puerta (`LectorModulos.Entrar`). Lo controlan `PruebaMarcas`, función 13, y `PruebaPuente`.

## La regla

1. **A cada una, donde más autos contestaron.** Primero las de siempre: caja, frenos, dirección, tablero, carrocería. El airbag, con el motor apagado.
2. **Si no contesta, las otras direcciones** que se conocen de esa marca. En Renault, Nissan, Mitsubishi, Mercedes y Volvo, que mezclan, también con números cortos o largos.
3. **Si contesta pero no entiende la pregunta,** se le piden las fallas como decía la norma de antes (18 y 17), y a los Toyota, como lo hace su programa oficial (13 81). Si un Peugeot o Citroën nuevo dice quién es pero de las fallas no dice nada, se le piden con `19 02 09`, como hace el programa de la marca (PSA-RE y PyPSADiag).
4. **Las demás** (freno de mano, 4x4, climatizador...), con una pregunta corta: muchos autos no las tienen. Si ninguna de las de siempre contestó, ese auto no las muestra por ahí y no se insiste.
5. **Una sola pregunta a todas juntas** (`19 01 FF`), por si quedó alguna fuera de la lista. Solo con el motor apagado, porque entre ellas puede estar el airbag. En las marcas sin lista es lo único que hay.
6. **Ford y Mazda por los contactos 3 y 11:** primero se escucha, y se habla a la velocidad que se oyó. Si no se oye nada, no se habla.
7. **Lo que se dicen entre ellas** se escucha sin mandar nada (`Escucha.cs`).
8. **Lo que necesita abrir una charla,** solo si la persona toca «Probar otro idioma». Está más abajo.

A la llave, al inmovilizador y a la alarma no se les habla, aunque se sepa dónde están (`LasDemas.EsLlave`). Cada cinco preguntas se mira que el motor siga contestando y que el auto siga quieto. Las fallas del motor se comparan antes y después de leer: si aparece una nueva, se avisa. A quién se le preguntó y qué pasó queda en la lectura, en el informe y en la Memoria (`Revision.Preguntadas`).

| Marca | A cuáles se les pregunta, además del motor |
|---|---|
| Volkswagen, Audi, Seat | frenos, dirección, tablero, carrocería, caja, airbag, freno de mano, 4x4, diferencial, suspensión, neumáticos, climatizador, columna del volante, enlace entre computadoras, cámara, radar, radio, conexión a internet, híbrido, batería híbrida, cargador |
| Ford | frenos, dirección, tablero, carrocería, caja, airbag, 4x4, climatizador, palanca de cambios, columna del volante, enlace entre computadoras, ayuda para estacionar, cámara, radar, luces, puertas, portón, asientos, radio, conexión a internet, híbrido, batería híbrida |
| Toyota, Lexus | frenos, dirección, tablero, carrocería, caja, airbag, freno de mano, 4x4, servofreno, neumáticos, climatizador, columna del volante, enlace entre computadoras, ayuda para estacionar, cámara, radar, radio, híbrido, batería híbrida |
| Nissan | frenos, dirección, tablero, carrocería, caja, airbag, freno de mano, 4x4, diferencial, suspensión, neumáticos, climatizador, palanca de cambios, distribución eléctrica, enlace entre computadoras, ayuda para estacionar, cámara, radar, luces, radio, batería híbrida |
| Renault | frenos, dirección, tablero, carrocería, caja, airbag, freno de mano, 4x4, diferencial, suspensión, neumáticos, climatizador, palanca de cambios, distribución eléctrica, enlace entre computadoras, ayuda para estacionar, cámara, radar, luces, radio, batería híbrida |
| Smart | frenos, dirección, tablero, carrocería, caja, airbag, neumáticos, climatizador, batería híbrida |
| Peugeot, Citroën, DS | frenos, dirección, tablero, carrocería, caja, airbag, freno de mano, suspensión, neumáticos, columna del volante, AdBlue, ayuda para estacionar, radar, luces, puertas, portón, radio, batería híbrida |
| Honda | frenos, dirección, tablero, caja, airbag, servofreno, neumáticos, palanca de cambios, enlace entre computadoras, cámara, radar, batería híbrida |
| Fiat, Alfa Romeo, Jeep, Ram, Dodge, Chrysler | frenos, dirección, tablero, carrocería, caja, airbag, neumáticos, radar |
| Chevrolet, Opel | frenos, carrocería, caja, servofreno, palanca de cambios. En los que hablan el idioma GM, también dirección, tablero y airbag |
| Hyundai, Kia | frenos, dirección, tablero, carrocería, caja, airbag, 4x4, neumáticos, climatizador, palanca de cambios, ayuda para estacionar, cámara, radar, puertas, híbrido, batería híbrida |
| BMW, Mini | frenos, dirección, tablero, carrocería, caja, airbag, 4x4, climatizador, palanca de cambios, enlace entre computadoras, ayuda para estacionar, techo, radio, batería híbrida |
| Subaru | frenos, dirección, tablero, carrocería, caja, airbag, servofreno, neumáticos, ayuda para estacionar, cámara, conexión a internet |
| Mitsubishi | frenos, dirección, tablero, carrocería, caja, 4x4, neumáticos, climatizador |
| Mercedes-Benz | frenos, caja |
| Mazda | frenos, dirección, tablero, carrocería, caja, airbag, 4x4, climatizador, ayuda para estacionar, cámara, radar, portón |
| Volvo | frenos, dirección, tablero, carrocería, caja, airbag, freno de mano, 4x4, climatizador, ayuda para estacionar, cámara, puertas, portón, radio |
| Land Rover | frenos, dirección, tablero, carrocería, caja, airbag, diferencial, suspensión, neumáticos, climatizador, palanca de cambios, ayuda para estacionar, cámara, radar, puertas, portón, batería híbrida |
| Daihatsu | frenos, tablero, caja |
| Suzuki | caja |
| Chery | caja |
| Isuzu, Daewoo, Rover, SsangYong | No hay ninguna lista con fuente: solo la pregunta a todas juntas |

Un auto nunca tiene todas. Que estén en la tabla quiere decir que se sabe dónde preguntarles, no que ese auto las tenga.

**Manda la marca del chasis.** Si la persona eligió otra, se usa la del chasis (`ModulosDb.MarcaPara`).

## Los modelos que las tienen en otros números

Los reconoce el chasis, que en `computadoras.tsv` va al lado de la marca (`ModulosDb.De(familia, vin)`). Los tres están a probar.

| Modelo | Chasis | Qué cambia |
|---|---|---|
| Jeep Wrangler de 2007 a 2018 | `1C4?JW`, `1J4` y `1J8` | Frenos, tablero, airbag, distribución eléctrica, palanca, climatizador y radio. Valen solo esas: las de los otros Jeep y Fiat ahí no son nada |
| Mazda CX-5 desde 2017 | `JM?KF` | Se suman el freno de mano, los dos radares de punto ciego, la segunda de la carrocería y la radio |
| Mercedes Clase A de 2012 a 2018 | `WDD176` | Dieciséis: antes se llegaba solo a los frenos y la caja. La de la llave no se pregunta |

**La conexión vieja (contacto 7):** por ahí solo se llega al motor, y a más en Volkswagen, Renault y Fiat. En las demás marcas no hay una fuente que diga cómo preguntarles. En Toyota se sabe que los frenos están en la 29 y el airbag en la 58, pero no en qué forma contestan.

# Qué idioma se prueba en cada marca, y en qué orden

Son los que no siguen la norma. Los que ya se vieron en un auto lo dicen en la tabla. **Los demás no se vieron todavía con esta app:** lo leído así lleva el cartel «Idioma nuevo» y va como dudoso.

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
- **El climatizador de Peugeot y Citroën (`76D`):** estuvo en la 0.40 y estaba mal. Con ese número el auto avisa fallas.
- **Los km de los Peugeot 208 y 2008 nuevos:** en un Opel Mokka hecho sobre la misma base, esas computadoras no contestaron.
- **Las luces de falla de Hyundai, Kia, Ford y Volkswagen por la red:** en Hyundai y Kia la fuente no dice qué número es «prendida»; en Ford cambia según el año, y en Volkswagen el enchufe no deja escuchar eso. Quedó solo la del ABS en los Mazda.

## Cómo reconocerlo en una lectura guardada

En el resumen dice `IDIOMA NUEVO: gmlan (Chevrolet), a probar`. En lo crudo: `ATCAF0` y `03A98112…` es Chevrolet; `ATSPB` con `C00010000301`, Volkswagen; `ATIIA97` y muchos `STPX D:` de un byte, Volkswagen viejo; `10C0` y `17FF00`, Renault. Si se probó porque la persona lo pidió, hay una nota «Se prueba otro idioma».

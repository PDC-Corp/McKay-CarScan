# Para dar una segunda opinión

Esta hoja es para quien mire el proyecto desde afuera (ChatGPT, otro asistente o una persona) y opine. **Se pide opinar, no cambiar nada en GitHub.** Lo que propongas se comprueba con las lecturas de los autos antes de programarlo.

## Qué es

McKay CarScan es una app para Windows que lee un auto por el enchufe OBD2. La usa alguien que compra y vende autos usados y no programa. **La idea principal es saber si los km de un usado son los reales**, comparando lo que guarda cada computadora del auto.

## Por dónde empezar

| Qué | Dónde |
|---|---|
| Lo que se aprendió de cada auto, separado en comprobado y a probar | `aprendido/autos/` |
| Cómo es la app hoy: qué hace cada archivo, reglas y pruebas | `docs/McKay-CarScan-Documento-de-traspaso.md` |
| Cómo se le habla a cada marca, en qué orden, y a qué números no se les habla | `docs/Idiomas-por-marca.md` |
| Por qué se decidió cada cosa, versión por versión | `docs/Historia.md` |
| Qué cambió en cada versión, para el que la usa | `NOVEDADES.txt` |
| Qué se le pregunta a cada computadora al copiar un auto | `app/datos/copiar.tsv` |
| Dónde guarda los km cada marca, según lo que se pudo averiguar | `app/datos/kilometros.tsv` |
| De dónde salió cada cosa, con su licencia | `ATRIBUCIONES.txt` |

El código está en `app/core/` (C# 5) y `app/McKayCarScan.ps1` (PowerShell 5.1 con WPF). Las pruebas, en `ci/`.

**Al 2/1/2027:** versión 0.43.0, en una rama aparte y sin publicar todavía. Les pregunta a todas las computadoras que se conocen de cada marca, con una sola regla, y nunca a un número que el auto use para otra cosa ([docs/Idiomas-por-marca.md](docs/Idiomas-por-marca.md)). Eso, los códigos propios de Peugeot y Citroën, los idiomas nuevos, «Un minuto del motor», el arranque que se graba solo y los datos de Chevrolet, Ford y Toyota están probados con computadoras simuladas, pero nunca con un auto de verdad.

## Reglas que no se cambian

1. **La app solo lee.** No borra errores, no escribe, no mueve piezas, no pide claves ni entra en modo de taller. Al airbag, solo lectura y con el motor apagado.
2. **Tres excepciones, y nada más, para abrir la charla.** Siempre con el motor apagado y el auto quieto, y cerrando lo que se abre:
   - `81` y `82` a `6A8`, `6A9`, `6AD` y `6B5` (Peugeot y Citroën).
   - `10 81` a `7B0:85` y `7B0:04` (Fiat), si no contestan sin eso.
   - Los idiomas de Renault, Nissan y Volkswagen de `docs/Idiomas-por-marca.md`, solo si la persona toca «Probar otro idioma». Al airbag, nunca.
3. **No se inventa.** Lo que no se preguntó es «no se sabe», que es distinto de «no contestó». Lo que se vio una sola vez va como «a probar».
4. **El adaptador es un Vgate vLinker FS USB** (STN1170). Llega a los contactos 6 y 14, 3 y 11, y 7. No llega a 3 y 8 juntos ni al 1. Primero se busca una solución con este.
5. **El auto va quieto.** No se anda con el adaptador enchufado.
6. Se copia código solo de proyectos con licencia compatible con GPL-3.0, y con su crédito.
7. Este repositorio es público: nada de chasis enteros, patentes, nombres ni números de serie.

## Lo que ya se sabe de los autos leídos

- **Fiat Palio 2017:** contestan motor, tablero y carrocería. Los km están solo en el tablero (`2121`): con dos copias separadas por 29 km, ningún dato repetido del motor ni de la carrocería subió igual.
- **Peugeot 208 2016:** contestan motor, frenos y dirección. Los km pasan solos por la red (mensaje `552`). No aparecieron en lo que contestaron esas tres.
- **Citroën C3 1.6:** ninguna computadora dio los km. Lo demás que se aprendió de este todavía no está en `aprendido/`.
- **O sea:** en ninguno hay, por ahora, un segundo lugar con qué controlar el tablero.

## Preguntas abiertas

1. **Palio, `2139` del tablero** (`7B0:85`): pasó de `C316` a `C2F9` cuando los km subieron de 156.666 a 156.695. ¿Es la cuenta para el service?
2. **Palio, motor IAW 10GF** (`8110F1`): ¿qué son los datos de `motor-en-marcha.tsv`? ¿Alguno es un contador de tiempo o de arranques que sirva para sospechar de los km?
3. **Palio, `212D` del tablero** = `20180120`. ¿Qué fecha es?
4. **Palio, nafta** (`2133` del tablero y mensaje `380`): dio 20 con la aguja en 1/4 y 16 cerca de la reserva. El tanque es de 48 litros. ¿Son litros o porcentaje?
5. **208, frenos** (`6AD`) **y motor** (`6A8`): `218701` contesta «condiciones no correctas» (22). ¿Es porque no hay errores guardados?
6. **208, datos propios** (`21xx`) del motor, los frenos y la dirección: ¿qué quieren decir?
7. **Ford Fiesta, EcoSport y Ka de antes de 2013:** ¿hay alguna fuente que diga cómo se arma la pregunta por fallas y km en su idioma (contactos 3 y 11)?
8. **Volkswagen viejos por el contacto 7** (`VwViejos.cs`): ¿aguanta la computadora los tiempos de un chip STN1170 por USB, que manda de a un byte? ¿Qué tablero usa cada modelo vendido en Argentina, y en cuáles el grupo 2 trae los km?
9. **Los números que no se tocan** (`app/core/NoTocar.cs`): ¿falta alguno, en alguna marca?
10. **¿Qué otra señal, además de los km, ayuda a sospechar de un tablero cambiado o retocado** en autos donde los km están en un solo lugar?

## Cómo conviene contestar

- Decir de dónde sale cada cosa, con el enlace.
- Separar lo comprobado de lo que es una idea.
- Si algo de acá está mal, decir cuál es el dato y por qué.
- Explicarlo en castellano simple: quien lo lee no es programador.

## Lo que ya se decidió no hacer

Borrar errores, puntaje del auto, comparar dos autos, guía paso a paso, mandar por WhatsApp, km de papeles o de la VTV, y andar con el adaptador enchufado.

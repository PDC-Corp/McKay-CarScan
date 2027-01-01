# McKay CarScan

Escáner OBD2 para Windows pensado para **revisar autos usados antes de comprarlos**. Le enchufás un adaptador OBD2 al auto y te dice en criollo si hay algo para preocuparse.

- **Dos botones**: «Revisar el auto» conecta, lee todo y abre el informe; «Copiar el auto» lo guarda entero. Si falta poner el contacto lo dice y sigue sola; se corta con un botón o con Escape. En «Tus autos» quedan los últimos, y «Cargar un auto virtual» abre los copiados y los de prueba.
- **El informe en una sola pantalla**: el auto con su foto, una tarjeta por parte y una línea hasta el lugar donde está. Al tocar una se ve la pieza grande, qué tiene y qué decirle al mecánico. Abajo, las fallas una por una, kilómetros, todas las computadoras (también las que no contestaron), historia del motor y cómo está en ese momento. Lo que el auto no informa, se dice.
- **Historia del motor**: fallas guardadas, por aparecer y permanentes, la foto del momento de la falla, si **borraron las fallas hace poco**, horas (y cuántas estuvo regulando), cada cuánto se limpia el filtro de partículas, arranques y service, según lo que dé cada motor.
- **Contacto y después motor prendido**: primero se lee todo con el motor apagado; al arrancarlo se suma la mezcla, la carga y el ralentí al mismo informe.
- **Kilómetros en varias computadoras**: motor, tablero, frenos y otras guardan los suyos. La app los compara entre sí y con el tablero. Dice «coinciden», «no coinciden» o «no se puede saber», y por qué. Nunca dice que los km son reales: eso no lo puede saber.
- **Escuchar al auto** (en Ajustes; «Copiar el auto» ya lo hace solo): las computadoras se pasan datos todo el tiempo. La app los oye sin preguntar nada y traduce lo que conoce (puertas, luces, nafta, temperaturas). También se le puede enseñar: se hace algo en el auto y busca qué cambió. Por ahora, sobre todo en Peugeot, Citroën y los Fiat como el Palio.
- **Autos virtuales**: copia un auto con todo lo que contesta, lo guarda y lo abre después como si estuviera enchufado. Un holograma muestra cuánto se pudo copiar de cada computadora. Solo lectura, y lo que no se preguntó figura como «no se sabe».
- **Preguntarle a Claude**: un botón en todas las pantallas abre una charla al costado. Claude recibe lo que leyó la app, sin el chasis entero ni la patente, contesta ahí mismo y, con el auto enchufado, puede preguntarle algo más. Hace falta tener un chat de Claude abierto en la computadora, con permiso para ver la carpeta. Solo lectura.
- **Memoria**: todo lo que se hace con cada auto queda guardado en la computadora, en una carpeta por auto: lectura, informe, charla con Claude y qué era al final. Sirve para comparar y corregir la app. Sin la patente y con el final del chasis tapado.
- **Copia de seguridad** (en Ajustes): un solo archivo con todo lo guardado, que se recupera en esta computadora o en otra sin pisar nada.
- **Aprender con Claude** (el botón está al terminar de copiar un auto): Claude va dejando preguntas en una carpeta, la app se las hace al auto y deja las respuestas ahí. Es para descubrir qué más sabe cada auto y controlar lo que la app ya lee. Lo que tiene que hacer la persona sale en la pantalla, con un dibujo, y desde ahí también le escribe a Claude. Solo lectura: la app controla cada pregunta antes de mandarla. Sin internet, trae preguntas preparadas. Lo que se va aprendiendo está en [`aprendido/`](aprendido/LEEME.md).
- **Todas las computadoras**: motor, caja, frenos, dirección, tablero, carrocería, airbag, freno de mano, 4x4, climatizador y otras, con la misma regla en todas las marcas. Si una no contesta, prueba las otras formas que se conocen de esa marca, y queda anotado qué pasó con cada una.
- **Idiomas por marca**: si una computadora no contesta como dice la norma, se prueba el idioma de esa marca, en un orden fijo ([docs/Idiomas-por-marca.md](docs/Idiomas-por-marca.md)). Los que necesitan abrir una charla, solo si la persona lo pide. A probar.
- **El arranque, solo**: si lo arrancás con el adaptador enchufado, la app graba los primeros dos minutos y mide la batería. Si no lo arrancás, no pide nada. A probar.
- **¿Venía caliente?**: compara el agua con el aire al enchufarlo, y avisa si el motor no estaba frío.
- **Un minuto del motor**: quieto y regulando, las vueltas, la temperatura, la carga y la mezcla quedan dibujadas en el informe, sin opinar.
- **Km de cada falla**: en Volkswagen, Audi, Seat y Skoda, con cuántos km y qué día quedó guardada. Si una tiene más km que el tablero, avisa. En Renault, a probar.
- **Arranques del motor**: cuántas veces arrancó en su vida, si el auto lo informa, y cuántos km da por arranque.
- **Batería al arrancar**: mide cuánto cae la tensión mientras le das arranque.
- **Todas las computadoras, no solo la del motor**: caja, frenos, dirección, tablero, carrocería, airbag y otras, en 38 marcas y según el modelo. Si una no contesta, prueba las otras formas que se conocen de esa marca. Hay números que el auto usa para otra cosa: a esos no se les habla nunca. En Peugeot y Citroën hasta cerca de 2017, al motor, los frenos y la dirección se les habla en un idioma más viejo, con el motor apagado. Todavía falta probarlo con más autos reales. El airbag se lee solo donde está comprobado; si no, tiene botón aparte, y solo se lee con el motor apagado.
- **Qué tan seguro es cada dato**: seguro, probable, dudoso o sin dato. El botón «¿De dónde sale?» muestra la fuente.
- **Códigos de falla en español**: 9.533 códigos genéricos traducidos. Además, 849 códigos propios de cada marca confirmados por dos fuentes, y 1.448 de Peugeot, Citroën y DS, que se buscan según la computadora que los dio. Los 546 más comunes traen además una explicación simple, sus causas y qué decirle al mecánico.
- **Reconoce el auto por el chasis**: 182 modelos vendidos en Argentina. En los que no son seguros pregunta «¿es este?». A mano se puede elegir entre 272, y 220 tienen sus motores cargados.
- **Datos del auto** (VIN, fabricante, año, protocolo), **foto del momento de la falla**, **historial** e **informe en PDF**.
- Funciona con autos con CAN y con autos viejos por K-line, y con adaptadores ELM327 por USB, Bluetooth o WiFi. Recomendado: vLinker FS USB.
- **Autochequeos detallados (modo 06)**: fallas de encendido por cilindro, catalizador, sondas y más, aunque no haya un código guardado o los hayan borrado. La sonda de adelante y el catalizador se ven al lado del límite que trae el propio auto.
- **Lo que se dicen las computadoras**: en Peugeot y Citroën, si una avisa por la red (pastillas, líquido de frenos, ABS, aceite, dirección, una luz), sale en el informe, marcado «a probar». Si no avisa nada, no se dice que esté bien.
- **Historia del auto**: cerca de qué km borraron las fallas, cuándo le cargaron el programa al motor y desde cuándo tiene corriente, si el auto lo guarda. Lo que no guarda, se dice.
- **Análisis de los datos**: avisa si la mezcla está muy corregida (posible entrada de aire o inyectores), si el motor no levanta temperatura (termostato) o si el alternador carga mal.
- **Más compatibilidad**: si el auto no se detecta solo, prueba protocolo por protocolo. También avisa si el adaptador es un clon trucho.
- **Colores que no engañan**: rojo y verde salen solo de lo que dijo el auto, ámbar es para atender, blanco es lo que se midió (sin opinar) y gris no se pudo leer. Nunca sale verde algo que no se leyó. Si no está la imagen de ese modelo se ve el símbolo de la app, nunca otro auto.
- **El auto leído entra al garage**: atrás de Inicio y de las herramientas se ve ese auto, y en «Fallas», cada una marcada arriba. Al abrir la app hay una entrada corta, que se puede cambiar o sacar en Ajustes.
- **Datos en vivo con su fuente**: si un fabricante publicó un rango (batería, carga, mezcla), se ve atrás de la línea y dice de quién es. Si no lo encontramos, sale el número solo.
- **Lecturas para pasar**: todo lo que contestó cada auto queda en una carpeta, un archivo por auto, y se pueden juntar todas en uno. Van sin la patente y con el final del chasis tapado.
- **Informe en PDF de dos hojas**: el resumen, con código QR, y el detalle.
- **Se revisa sola** al abrir y avisa si algo no está bien.
- **Autos**: todas las fotos por marca y modelo con buscador. Al tocar uno dice si en ese modelo se van a poder comparar los km, qué motores tuvo y de qué tiene mala fama. También está la planilla de ARCA con el valor fiscal 2025 (11.936 versiones) con filtros por marca, modelo, año y carrocería.
- **Mala fama**: 81 autos con una falla que se repite (correa en aceite, cajas automáticas, motores), con qué mirar antes de comprarlo, quién lo cuenta y el enlace. Es la fama del modelo: no cambia el semáforo. Al revisar un auto avisa sola si está en la lista.
- **Campañas de la marca**: compara el auto con 91 llamados a revisión de Argentina, muchos con números de chasis, y dice si puede estar incluido, si el aviso es oficial o copiado por la prensa, y dónde leerlo. Con un botón copia el chasis y abre la página de la marca. Si a un auto ya revisado le sale un llamado nuevo, lo avisa en Inicio. Tampoco cambia el semáforo.
- **Se actualiza con un botón** (en Ajustes): busca la versión nueva en las publicadas de este repositorio, comprueba que llegó entera y la instala. Si algo falla, vuelve a la anterior. Solo entra a internet cuando se toca el botón.
- **Lectura cuidada**: las fallas, el chasis y los avisos graves se leen dos veces antes de mostrarlos.
- **Autos virtuales** para probarla sin auto. Siempre queda marcado que es una prueba: en la barra de arriba, en el resultado y en el informe. No se guardan en el historial.

La app solo lee. No borra fallas ni modifica el auto.

## Cómo está hecha

| Parte | Dónde |
|---|---|
| Ventana (WPF) | `app/McKayCarScan.ps1`, `app/ui/` |
| Comunicación con el auto (C# 5, se compila en la PC la primera vez) | `app/core/` |
| Base de códigos en español | `app/datos/`, armada con `herramientas/armar_codigos.py` |
| Computadoras, km y códigos de marca | `app/datos/`, armados con `herramientas/modulos/` |
| Imágenes de los autos | `app/datos/autos/`, armadas con `herramientas/autos/`. Las de Carimagery no están en el repositorio: sus términos no dejan repartirlas |
| Planilla de ARCA | `app/datos/arca.tsv`, armada con `herramientas/arca/` |
| Lanzador `.exe` | `lanzador/McKayCarScan.cs` |
| Pruebas automáticas (Windows de GitHub Actions) | `ci/Probar.ps1`, `ci/Pantallas.ps1`, `.github/workflows/pruebas.yml` |

En la carpeta `docs/` están el documento de traspaso (cómo es la app hoy), la historia versión por versión y los idiomas de cada marca. Si venís a mirar el proyecto y opinar, empezá por [`SEGUNDA-OPINION.md`](SEGUNDA-OPINION.md).

## Créditos

- Base de códigos: [OBDex](https://github.com/foerbsnavi/OBDex) (CC0 1.0), traducida al español.
- Ideas para leer las respuestas del ELM327: [python-OBD](https://github.com/brendan-w/python-OBD) y [pyobd](https://github.com/barracuda-fsh/pyobd). El código de esta app es propio y está escrito a partir de las normas SAE J1979 e ISO 15765-4.
- Pruebas con un simulador: [ELM327-emulator](https://github.com/Ircama/ELM327-emulator) (CC BY-NC-SA 4.0). Se usa solo en las pruebas, no va dentro de la app.
- Nissan Versa 2012 de los autos virtuales: datos de [ECU_Simulator](https://github.com/firmware-garage/ECU_Simulator) (MIT, ver `ATRIBUCIONES.txt`).
- Km de cada computadora y pruebas con respuestas de autos reales: [OBDb](https://github.com/OBDb) (CC BY-SA 4.0). Conservan esa licencia `app/datos/kilometros.tsv`, `app/datos/km-modelos.tsv`, `app/datos/de-marca.tsv`, `ci/datos/obdb-km.tsv` y `ci/datos/obdb-lecturas.tsv`. También `app/datos/fabricantes.tsv`, que sale de Wikibooks.
- Direcciones de las computadoras: OBDb y [opendbc](https://github.com/commaai/opendbc) (MIT).
- Idiomas de cada marca: [Caruspex](https://github.com/SenseiIssei/Caruspex) y [gocan](https://github.com/roffe/gocan) (MIT), [DDT4All](https://github.com/cedricp/ddt4all) (GPL-3.0) y opendbc (MIT). Ver `ATRIBUCIONES.txt`.
- Lo que las computadoras del auto se mandan solas: [PSA-RE](https://github.com/prototux/PSA-RE) (Apache 2.0) para Peugeot y Citroën; opendbc, [OVMS](https://github.com/openvehicles/Open-Vehicle-Monitoring-System-3), [punto-188-bcan](https://github.com/toufik97/punto-188-bcan) y [fiat-ducato-x250-wican](https://github.com/danderik88/fiat-ducato-x250-wican) (MIT) para otras marcas. Ver `ATRIBUCIONES.txt`.
- Códigos de marca: [Caruspex](https://github.com/SenseiIssei/Caruspex) (MIT), comparados con [dtc-database](https://github.com/Wal33D/dtc-database) (MIT). Los de Peugeot, Citroën y DS, de PSA-RE (Apache 2.0), con los textos escritos de nuevo. Ver `ATRIBUCIONES.txt`.
- Prueba con un auto real completo: grabación de una Honda Odyssey 2023 de [wtfault-scanner](https://github.com/christianOrona/wtfault-scanner) (MIT o Apache 2.0, copyright (c) 2026 Christian Orona), en `ci/datos/honda-odyssey-2023.tsv`. Se usa solo en las pruebas, no va dentro de la app.
- Imágenes de los autos: hechas a partir de modelos 3D publicados en Sketchfab. Autores, enlaces y licencias en `ATRIBUCIONES.txt`. **No llevan la licencia GPL de la app** y cinco no permiten uso comercial.
- Parte de las imágenes de la app armada: [Car Imagery API](https://carimageryapi.com). No están en este repositorio.
- Modelos y valor fiscal: lista de automotores de ARCA (Argentina) para Bienes Personales, período 2025.
- Diseño: PDC.

Copyright (c) 2026 PDC. Licencia GPL-3.0.

# McKay CarScan — Documento de traspaso

Este documento es para quien siga trabajando en la app, sea una persona o Claude. Hay que actualizarlo con cada versión.

## Qué es

McKay CarScan es una app para Windows 10 y 11 que lee el auto por OBD2 con un adaptador ELM327. La usa Juan para **revisar autos usados antes de comprarlos**. Está toda en español, tiene diseño propio desde la 0.15.0 y **solo lee**: no borra errores ni modifica nada del auto.

- Repositorio: `PDC-Corp/McKay-CarScan`, público, licencia GPL-3.0.
- Por ahora es solo un `.exe` para la PC de Juan. No va a la Store ni tiene página.

## Cómo trabaja Juan (reglas)

1. Todo cambio va en una rama, nunca directo en `main`.
2. Antes de mostrar algo se corren las pruebas automáticas (`Pruebas` en GitHub Actions) y se espera el resultado.
3. No se hace merge a `main` ni se publica sin que Juan lo diga claro.
4. Se verifica antes de afirmar algo. Nada de «debería andar».
5. Nada inventado: si el auto no informa un dato, la app lo dice.
6. A Juan se le escribe en español rioplatense, con respuestas cortas y sin tecnicismos. Los archivos se le pasan dentro de un `.zip`.
7. Sin force-push. Las ramas las borra Juan a mano.

## Arquitectura

| Archivo | Qué hace |
|---|---|
| `app/core/Garage.cs` | El garage de atrás de las pantallas, el auto adentro, los carteles y la entrada. |
| `app/McKayCarScan.ps1` | Ventana WPF, pantallas y modo `-Prueba`, que recorre toda la app con autos virtuales. |
| `app/ui/Ventana.xaml`, `app/ui/Estilos.xaml` | La ventana. Los estilos vienen de McKay System y los colores se reemplazan en los `{{CLAVE}}`. |
| `app/core/Canales.cs` | Conexión con el adaptador: puerto COM (USB o Bluetooth), TCP (WiFi) y auto virtual. |
| `app/core/Elm.cs` | Comandos AT y armado de las respuestas: ISO-TP en CAN 11 y 29 bits, y tramas K-line/J1850. |
| `app/core/Buscador.cs` | Encuentra el adaptador entre los puertos COM y recuerda el último que anduvo. |
| `app/core/Registro.cs` | Graba toda la conversación con el adaptador (`Registrador`), la guarda en un `.txt`, tapa el número de chasis (`Chasis`) y repite un registro guardado como si fuera un auto (`CanalRepetido`). |
| `app/core/Pids.cs` | Fórmulas de los PIDs del modo 01, decodificación de los códigos de falla y de los monitores. |
| `app/core/Obd.cs` | Conectar, leer y hacer la revisión completa. También decodifica el VIN (fabricante y año). |
| `app/core/Datos.cs` | Base de códigos y el **semáforo**, en `Evaluador`. |
| `app/core/Informe.cs` | Informe HTML, historial, tareas en segundo plano (`Tarea`) y la clase `Sesion`, que es la que llama la ventana. |
| `app/core/Modo06.cs` | Resultados de los autochequeos del modo 06 (solo CAN): nombres de los MID, escalas y si pasa o no. Las fallas de encendido se leen por cilindro (MID A2 a AD, TID 0B y 0C). |
| `app/core/Resumen.cs` | Decide el color de cada zona del auto, cada luz del tablero y cada computadora, **solo con datos leídos**. Lo que no se lee por OBD estándar queda en «info» (gris, «no se lee»). |
| `app/core/Modulos.cs`, `Kilometros.cs` | Frenos, dirección, caja, tablero y airbag; y la comparación de los km (0.9). |
| `app/core/Fuentes.cs`, `Vivo.cs`, `Autorrevision.cs`, `Qr.cs` | Origen y certeza de cada dato, lo normal de los datos en vivo, control al abrir y el QR del informe (0.9). |
| `app/core/Dibujos.cs` | Dibujos en WPF (estilo «plano técnico» elegido por Juan): auto, hatchback y pickup genéricos con zonas; las piezas por capas (`Pieza`); fallas por cilindro (`BarrasCilindros`); tablero; mapa de computadoras; mezcla; `GraficoBanda`; `GraficoLineas`; `BarrasKm`. Se compila con las librerías de WPF. |
| `app/core/Repaso.cs`, `Escenario.cs` | «Revisar el auto»: qué dice cada tarjeta (`Repaso`: antes, leyendo o resultado) y el dibujo con el auto, las tarjetas, las líneas y el panel de la pieza (`Escenario`). `Lugares` dice a qué punto de cada auto va la línea. |
| `app/core/AutoVivo.cs` | La foto que se vuelve holograma al pasar el mouse (`AutoVivo`), en Autos y Mala fama, y `ConPanel`, que le pone el panel al costado o abajo. |
| `app/core/Vista.cs` | Los dibujos con carteles y su línea (`Vista`), que usan las piezas sueltas, y los paneles `Rejilla` y `Cabecera`, que acomodan todo según el ancho. |
| `app/core/Estudio.cs`, `Imagenes.cs` | Arman las imágenes para apoyarlas sobre el negro y eligen cuál le toca a cada auto. |
| `app/core/Piezas.cs` | «Qué falla, pieza por pieza»: pasa lo que dijo el auto (códigos, modo 06, fallas por cilindro, lo medido) a la pieza y la parte. Tabla: `app/datos/piezas.tsv`. |
| `app/core/MalaFama.cs` | Pantalla «Mala fama»: fallas que se repiten en un modelo. Tablas: `app/datos/fama.tsv` (fallas y fuentes) y `fama-autos.tsv` (a qué autos les toca). |
| `app/core/Actualizador.cs`, `app/Instalar.ps1` | Buscar, bajar, comprobar e instalar la versión nueva. |
| `app/core/Avisos.cs` | Avisos del auto revisado: campañas de la marca por el chasis (`app/datos/campanas.tsv`) y mala fama del modelo. |
| `app/core/AutoVirtual.cs` | Autos de mentira: sano, con fallas, con errores recién borrados, K-line viejo, «mañoso» (no se detecta solo y el adaptador es un clon) y sin respuesta. |
| `app/datos/codigos.tsv`, `detalle.tsv` | 9.533 códigos en español, 546 de ellos con explicación. Se arman con `herramientas/armar_codigos.py` a partir de OBDex y `herramientas/traduccion/`; 346 explicaciones salen de `herramientas/codigos_mas.py`, que se corre después. |
| `lanzador/McKayCarScan.cs` | `McKay CarScan.exe`: abre PowerShell 5.1 sin consola y, si la app se cierra con un error, lo muestra. |
| `ci/Probar.ps1` | Todas las pruebas (ver más abajo). |

- **El motor en C#** se compila la primera vez con `Add-Type` y queda en `%LOCALAPPDATA%\McKayCarScan\cache\motor-<hash>.dll`. Se recompila solo cuando cambia el código.
- **Datos de Juan:** `%LOCALAPPDATA%\McKayCarScan\historial\`. Cada revisión se guarda como un `.html` y además se anota en `historial.tsv`.
- **PDF:** lo arma Microsoft Edge en modo `--headless --print-to-pdf`, sin abrir ninguna ventana.

### Reglas técnicas

- **C# 5:** no se pueden usar `$"..."`, `?.` ni `=>` en propiedades.
- **Archivos `.ps1`, `.cs` y `.xaml`:** UTF-8 con BOM y saltos CRLF. Las pruebas lo verifican.
- **PowerShell:** no usar `$pid` como variable, porque es de solo lectura (es el número del proceso).

## Qué revisa el semáforo

| Qué mira | Qué indica |
|---|---|
| Códigos guardados, pendientes y permanentes | Permanentes o graves dan rojo. Los guardados dan ámbar. |
| Luz de falla prendida | Rojo. |
| Borrado reciente | Se fija en los km desde el borrado (menos de 200), los arranques (menos de 20), los minutos (menos de 300) y cuántos autochequeos están sin terminar (2 o más). Con 2 pistas da ámbar. Si además hay permanentes, rojo. |
| Odómetro (PID A6) contra los km del tablero | Si la diferencia pasa de 1 % o de 500 km, rojo. |
| Batería | En marcha: menos de 12 V o más de 15,5 V da rojo; de 12 a 13 V o de 15 a 15,5 V, ámbar (los alternadores nuevos suben y bajan a propósito). Con el motor apagado, por debajo de 11,5 V da ámbar; entre 11,5 y 12,2 V lo dice sin alarma. Los límites están en `Limites` (`Vivo.cs`). |
| Temperatura del motor | 118 °C o más da rojo; de 112 a 118, ámbar (Peugeot y Citroën regulan en 105). |

### Compatibilidad
- **Conexión:** si `ATSP0` no detecta el auto, se prueban los protocolos 6, 8, 7, 9, 5, 4, 3, 2 y 1 con `ATSTFF`. Cuando conecta queda `ATST96`.
- **Reintentos:** se reintenta una vez con más espera los PIDs que el auto dice soportar y los códigos que no contestan.
- **Clones:** se detectan con `STI` (los chips STN genuinos contestan) y con `AT@1`, `ATPPS`, `ATST32`, `ATR1` y `ATAT1`. Si faltan 2 o más, o 1 y el adaptador dice «v2.1», se avisa.

### Auto virtual
- `Obd.EsVirtual` es verdadero cuando el canal es `CanalVirtual`.
- Se marca en la barra de título («MODO PRUEBA»), en la tarjeta del auto, en el resultado, y en el informe HTML y PDF. No se guarda en el historial.

## Pruebas

Las pruebas corren en `windows-latest` en cada push y siguen estos pasos:

1. Revisan la sintaxis y la codificación de los archivos.
2. Compilan el motor.
3. Prueban el motor contra **ELM327-emulator** (Ircama), un simulador independiente, en dos escenarios: un auto sano y uno con P0420, P0171, P0301, P0300 pendiente y P0420 permanente. El emulador se baja desde su código fuente de GitHub, porque el paquete de PyPI no se instala en Windows.
4. Compilan el lanzador.
5. Abren la ventana con `-Prueba`, prueban todos los autos virtuales, sacan capturas y arman el PDF.
6. Arman el zip.

Las capturas y el zip quedan como artefactos y además salen en el registro, para poder bajarlos desde sesiones que no tienen acceso a los artefactos. Salen en pedazos numerados, `CAPTURA64:archivo:número:base64` y `ZIP64:archivo:número:base64`: hay que juntarlos en orden. Con renglones de varios megas el registro se trababa.

**Vistazo rápido:** si el mensaje del commit dice `[vistazo]`, no corren las pruebas: solo se abre la app y se sacan unas 120 capturas en cuatro tamaños (`ci/Vistazo.ps1` y `ci/Escenas.ps1`), en unos 4 minutos. Sirve para mirar el diseño. Antes de entregar tiene que pasar la prueba completa.

## Historial de versiones

- **0.3.0 (dic-2026):** agrega el resumen visual (dibujo del auto con zonas, tablero honesto, motor por cilindro, mezcla y mapa de computadoras), los relojes y el gráfico en vivo, los gráficos de la prueba de manejo y las imágenes en los informes.
- **0.2.0 (dic-2026):** agrega el modo 06, el análisis de mezcla, termostato y carga, la prueba de manejo grabada, la conexión protocolo por protocolo con reintentos, la detección de clones y la marca bien visible de auto virtual.
- **0.1.0 (dic-2026):** primera versión. Incluye conexión USB, Bluetooth, WiFi y virtual; revisión de auto usado con semáforo; códigos en español; datos en vivo; ficha del auto; foto del momento de la falla; historial; PDF; autos virtuales y pruebas.

## Pendientes y próximos pasos

- **Probar con el vLinker FS real.** Puede haber mañas de cada auto que el simulador no reproduce.
- **Otras computadoras:** Chevrolet (hoy solo la caja), los km de Fiat y Chevrolet (hoy solo el de la norma) y los VW, Renault y Nissan que usan direcciones de 29 bits.
- **Explicaciones:** sumar más códigos con explicación completa (hoy son 200).
- **Temas:** sumar Oscuro y Claro de McKay System.
- **Instalador y actualizaciones:** traer el lanzador-instalador de McKay System.

## 0.4.0 — Reconoce el modelo (rama `modelos-0.4`)
- **Cómo reconoce el auto:**
  1. Si ya elegiste el modelo de ese auto, usa tu elección. Se guarda por VIN, o por patente si el auto no da el VIN, en `%LOCALAPPDATA%\McKayCarScan\autos.tsv`.
  2. Si no, lo busca por el VIN en `app/datos/modelos.tsv`. Ese archivo tiene 668 patrones con fuente, para 182 modelos. Los primeros 67 se cargaron a mano; los demás salen de `herramientas/autos/chasis.py` y son todos «probable».
  3. Si no lo encuentra, no inventa nada: muestra el botón "Elegir el modelo".
- **Motor:** sale de `app/datos/motores.tsv`, que tiene 688 motores de 220 modelos (los últimos 101 modelos salen de `herramientas/autos/motores_arca.py`). Se filtra por año, combustible y cilindros. Si quedan varios posibles, los muestra todos y no elige uno al azar.
- **Cilindros:**
  - Si el motor los informa (modo 06), usa ese dato.
  - Si no, los toma del modelo, siempre que todos los motores posibles tengan la misma cantidad.
- **Dibujos nuevos:** motores en V (V6 y V8) y forma SUV. Las barras de fallas van una por cilindro, en orden. En los V la numeración de los bancos es esquemática y lo dice.
- **Pendiente:** falta la tabla de VIN de Ford (salvo la Ranger nueva), Fiat, Chevrolet, Peugeot, Citroën, Renault y Nissan. No hay fuentes públicas con VIN completos. Se puede completar con VINs reales de autos que Juan revise.

## 0.5.0 — Registro para revisar (rama `registro-0.5`)
- **Botón «Guardar registro para revisar»** (Inicio): deja en el Escritorio un `.txt` con todo lo que se habló con el adaptador, tal cual y con tiempos. También sirve cuando la conexión falla, e incluye la búsqueda del adaptador puerto por puerto.
- **Cuándo se borra:** los intentos se acumulan en la memoria mientras la app está abierta. Después de guardar, la conexión siguiente arranca de cero. Si se cierra la app sin guardar, se pierde.
- **Privacidad:** no lleva la patente. Los últimos 7 lugares del número de chasis salen en ceros. Los 10 primeros quedan solo si la respuesta llegó entera y en orden (CAN de 11 o 29 bits, o K-line); si está cortada, dañada o no se entiende, se tapa toda. El repo es público: igual hay que mirar cada registro antes de subirlo.
- **«Abrir un registro guardado»:** repite la conversación. Si hay varios intentos, primero van los de adaptadores reales, después el que conectó, el que tiene la revisión y el más nuevo. Lo que no se preguntó al grabar se contesta «NO DATA», y si faltan los errores el resultado nunca es verde. Repetir un registro no se vuelve a grabar. En la app, el informe y el historial queda marcado como registro guardado (columna 10 de `historial.tsv`: `2`, o `3` si era de un auto virtual).
- **Arreglo:** con «buscarlo solo», la app abría dos veces el mismo puerto COM, lo que Windows rechaza. Corregido y probado en Windows con un puerto COM virtual (com0com).
- **Respuestas corridas (rama `respuestas-0.5`), arreglado:** antes, si el auto contestaba tarde, cada respuesta se tomaba como la del pedido siguiente y la revisión podía dar verde con fallas.
  - `Elm.Comando` espera el `>`. Si no llega, antes del pedido siguiente manda `ATI` y tira todo lo atrasado (`PonerseAlDia`).
  - `Elm.Pedir` solo acepta respuestas a ese pedido. Si llega otra, pregunta de nuevo.
  - Si el adaptador no contesta más, corta con `AdaptadorMudo`: nunca sigue como si nada.
- **Nunca verde sin haber leído:** `Obd.QueFaltaLeer` compara lo leído con la cantidad de errores que informa el PID 01. Si falta algo, `Revision.FaltaLeer` lo dice y el resultado es ámbar o peor. En autos sin CAN, no contestar el modo 03 es válido solo si el PID 01 informa cero errores.
- **Pruebas:** `CanalLento` (en `ci/Falsos.cs`) imita un auto lento, con un adaptador que corta (`STOPPED`, como el ELM327) o que contesta en fila.
- **Búsqueda del adaptador (rama `adaptador-0.5`):**
  1. Empieza por el puerto y la velocidad que anduvieron la última vez (`%LOCALAPPDATA%\McKayCarScan\adaptador.txt`).
  2. Hace una pasada rápida: primero USB, después el resto y al final Bluetooth, con un solo intento por puerto. La primera velocidad es 115200, la del vLinker FS.
  3. Si no aparece, hace una pasada más lenta.
  - Los puertos que no se abren se saltean, y se avisa si los usa otro programa o si falta el driver.
  - «Elegir el puerto» muestra si es USB o Bluetooth y trae velocidad automática.
- **Prueba con un puerto COM:** `ci/CableVirtual.ps1` arma un cable virtual y `ci/Falsos.cs` pone un ELM327 de mentira en la otra punta. El cable no simula la velocidad: esa parte se prueba con puertos de mentira.
- **Qué tan confiable fue la lectura (rama `lectura-0.5`):** `app/core/Calidad.cs`. Es un cartel aparte del semáforo: uno dice cómo está el auto y el otro si la lectura salió bien.
  - Son 11 pasos, que se marcan en vivo. Cada uno queda bien, dudoso (llegó dañado, en parte o con un valor imposible), falló, o «no lo informa», que es normal y no baja la nota.
  - **Perfecta:** todo bien. **Con fallas:** algo falló o quedó dudoso. **No confiable:** faltan los errores guardados o la luz de falla, o se cortó.
  - `Elm` anota cómo salió cada pedido (`PedidoHecho`). Lo dañado se pide una vez más. En K-line se controla la suma.
  - Un sensor que mide mal pero manda un número creíble no se puede detectar.
  - Autos virtuales para verlo: «Ford Ka» (con fallas) y «Renault Clio» (no confiable).
- **Arreglos (rama `arreglos-0.5`):**
  - **Batería:** se mide en cada revisión, junto con las vueltas (`MedirBateria`). Antes valía la del momento de conectar y daba «Carga baja» en autos sanos.
  - **Reinicio del adaptador:** si aparece `LV RESET`, el cartel del ELM327 o el eco, `Elm` manda de nuevo toda la `Configuracion` y repite el pedido. Si el bus se corta, espera 1,5 s una sola vez.
  - **Datos en vivo:** `Sesion.SinDato` da por perdido un valor que no llegó dos veces seguidas, o si no contesta nada en 8 segundos.
  - **Suspensión:** `Energia.NoSuspender` mientras se revisa, se ven datos en vivo o se graba. Cerrar la tapa suspende igual.
  - **Copias del registro:** quedan solas en `%LOCALAPPDATA%\McKayCarScan\registros` (las últimas 20, solo de adaptadores reales, con el chasis tapado).
- **Uso (rama `uso-0.5`), pedido por Juan:**
  - **Conectar y revisar es un solo paso:** al conectar arranca `Start-Revision` sola. Patente, km y notas se agregan antes o después con `Sesion.Completar`, que vuelve a evaluar y reescribe el informe sin preguntarle nada al auto. Si el VIN es otro, lo escrito para el auto anterior se borra.
  - **Ventana:** `Ubicacion` (en `app/core/Ventana.cs`) la hace entrar entera en la pantalla, centrada, y recuerda cómo quedó en `ventana.txt`.
  - **Rueda del mouse:** `Rueda` mueve según cuánto gira. WPF movía 48 píxeles por aviso, sin mirar el giro, y con ruedas finas o touchpads se iba muy rápido.
- **0.5.1 — Revisión final (rama `revision-0.5.1`)**, hecha por un agente aparte sobre todo lo nuevo:
  - **Nunca verde sin leer:** la luz de falla junta a todas las computadoras y exige la del motor. En CAN la del motor tiene que contestar los errores. `7F xx 78/21/22/23` quiere decir «esperá», no «no lo tengo»: se insiste. Lo cortado o dañado cuenta como no leído. Si falta algún error, se pregunta de nuevo por la luz, por si cortaron el contacto.
  - **Una trama perdida** corta el mensaje ahí: antes corría los bytes e inventaba códigos.
  - **Datos de cada auto:** cada casillero sabe si lo escrito ya se usó (`$script:Editado`). Lo usado solo se conserva si el chasis es el mismo. Al conectar o si falla la revisión se limpian todas las pantallas (`Clear-Auto`).
  - **Historial:** `Actualizar` escribe lo nuevo antes de borrar lo viejo, y avisa si no pudo.
  - **Carga:** rojo por debajo de 12,4 V en marcha y ámbar hasta 13 V, por los alternadores inteligentes. En la prueba de manejo no cuenta una lectura suelta.
- **Guía de la primera prueba:** es un documento aparte de Juan, en Claude.
- **0.5.2 — Autos reales (rama `autos-reales-0.5.2`):**
  - **Lecturas de OBDb** (`ci/datos/obdb-lecturas.tsv`, CC BY-SA 4.0, solo para las pruebas): respuestas de autos reales con su valor. `CanalLecturas.Comparar` las pasa por el mismo camino que usa la app. Cada modelo mezcla varios autos, así que no sirven para armar «un auto».
  - **Nissan Versa 2012** en los autos virtuales (`versa`): valores leídos de un auto real, de ECU_Simulator (MIT). `Quieto` hace que no varíen.
  - **La computadora del motor** (`Obd.ElegirMotor`): con CAN de 29 bits no siempre es la `F110`. Se reconoce por los datos que ofrece en el `0100` (mezcla, encendido, aire). Antes, en Honda, VW, Renault o Nissan modernos podía tomar otro módulo como si fuera el motor.
  - **Autochequeos sin hacer** (`Prueba06.SinHacer`): valor y límites en cero quiere decir que la prueba todavía no se hizo. Antes contaba como «bien». Los cilindros sin dato tampoco se pintan de verde.
  - **Errores de comunicación (U) que informa la caja:** marcan también «Comunicación entre módulos», que quedaba en verde.
- **0.5.3 — Ajustes antes de pasar a `main` (rama `ajustes-0.5.3`), pedidos por Juan:**
  - **Autos virtuales:** en la pantalla quedan 4 (`AutoVirtual.Lista`). Los otros 5 (`SoloPruebas`) los usan las pruebas automáticas.
  - **Historial:** lo simulado no se guarda ni se muestra, tampoco lo que guardaron versiones anteriores (los archivos siguen en la carpeta). El informe se arma igual, en `historial-pruebas` (quedan los últimos 10). Las pruebas usan `Historial.IncluirVirtuales`.
  - **Zonas del auto** (`Resumen.SegunChequeos`): motor, escape y tanque salen en verde solo si el auto terminó sus chequeos (monitores del `0101`). Si no, en gris, «sin chequear».
  - **Si no aparece la computadora del motor** (`EcuMotor` vacío), se busca de nuevo al revisar. Si sigue sin aparecer, falta leer y nunca da verde. Antes pasaba otra, como la caja, por la del motor.
  - **Autos viejos con caja automática (K-line):** si contesta la caja y el motor no, se insiste. Si hubo algo dañado y el motor nunca contestó bien, falta leer.
  - **Chasis reales en `modelos.tsv`:** Juan decidió dejarlos por ahora y verlo después.
- **0.6.0 — Falsas alarmas y adorno (rama `correcciones-0.6`):**
  - **Fallas de encendido** (`Modo06.NivelFallas`): rojo si el promedio de los últimos 10 recorridos llega a 10 o el último recorrido a 50; ámbar si el último llega a 10. Menos que eso se cuenta en «Autochequeos detallados bien», sin alarma. Son límites de criterio, no de la norma (otros dos proyectos usan 10 de promedio y 20 en el último recorrido).
  - **Mezcla** (`Obd.LeerMezcla`): solo con el motor en marcha, a 70 °C o más y regulando (`0103`). Promedia 6 lecturas de la corrección corta. Si no se puede juzgar, `Revision.MezclaPorque` dice por qué. La prueba de manejo tampoco la cuenta en frío.
  - **Unidades del modo 06:** tabla completa de la norma, con signo y corrimiento. No cambia si la prueba pasa o no.
  - **Se sacó lo que no informaba nada:** las luces en gris del tablero, los módulos que no se consultan del mapa, el verde de «Comunicación entre módulos» y el dibujo del motor cuando el auto no cuenta las fallas por cilindro.
  - **Honda Odyssey 2023 real** (`ci/datos/honda-odyssey-2023.tsv`, `CanalGrabado`): grabación pública de wtfault-scanner. Le falta el `0101`. Es un auto sano que informa 5, 1, 1, 1, 2 y 3 fallas sueltas.
- **0.6.1 — Autos con imagen y estilo «vidriera» (rama `autos-reales-0.6.1`, sale de `correcciones-0.6`):**
  - **29 imágenes** en `app/datos/autos/*.jpg` (1280×720, con el fondo del color de las tarjetas). `app/datos/autos.tsv` tiene los puntos de cada zona y los créditos; `app/datos/disenos.tsv` dice qué imagen le toca a cada modelo y año.
  - **`Imagenes.cs`** elige la imagen: la que marcó la persona (`AutoReconocido.Forma`, sexta columna de `autos.tsv` del usuario), la del modelo o la de la forma. Si falta el archivo, `Dibujos.Auto` usa el plano de antes.
  - **«Cambiar el modelo»** muestra cómo queda y deja elegir la forma (por ejemplo, cabina simple).
  - **Colores nuevos** (fondo casi negro) y listas desplegables oscuras.
  - **Cómo se hicieron:** `herramientas/autos/` (Blender como paquete de Python). Los modelos 3D no están en el repo.
  - **Licencias:** en `ATRIBUCIONES.txt`. Clio sedán, Golf Variant, las dos Saveiro y el Vento son «no comercial»: si la app se vende, hay que cambiarlas. EcoSport y Kangoo las consiguió Juan.
- **0.6.2 — 16 autos más (rama `mas-autos-0.6.2`, sale de `autos-reales-0.6.1`):**
  - **45 imágenes.** Se suman Amarok, Ranger 2023, Onix Plus, Tracker nueva, Cruze sedán, Etios (los dos), Ka 2015, Argo, Sandero y Stepway viejos, C4 Lounge, Fox, Corsa, Palio, Duster y C3. Antes mostraban uno parecido.
  - Se usan por año cuando el auto cambió: Ranger desde 2023, Tracker desde 2020, Ka desde 2015, Sandero hasta 2014, C3 hasta 2021.
  - `estudio3.py` ahora puede borrar o pintar piezas sueltas (`islas`, `islamat`, `cortar`, `quedar`, `suave`): el Corsa y el Palio venían con el capot abierto y la Duster, con dos camionetas.
  - **Licencia:** la Amarok es «no comercial», igual que las otras cinco.
- **0.6.3 — Corolla 2008 a 2013 (rama `corolla-0.6.3`, sale de `mas-autos-0.6.2`):** imagen número 46, de 3DExport. Su licencia deja usar imágenes en una app, pero no repartir el modelo 3D.
- **0.6.4 a 0.6.6 — Imágenes por modelo, pantalla «Autos» y lectura doble (ramas `carimagery-0.6.4`, `autos-0.6.5` y `visual-0.6.6`, cada una sale de la anterior):**
  - **129 imágenes:** 37 propias y 92 de Carimagery. Las de Carimagery van en `app/datos/autos-ci/`, que git ignora, y se agregan solo al `.zip` de Juan: sus términos no dejan repartirlas. Si faltan, la app usa las propias.
  - Se sacaron 9 propias con rastros de venir de videojuegos. Las 37 que quedan se dibujaron de nuevo mirando a la izquierda.
  - **Exacto o parecido:** `cual-es.tsv` dice qué auto es cada imagen. `Imagenes.Parecido` lo compara con el modelo y el año, y la app lo escribe debajo del auto.
  - **Pantalla «Autos»** (`Catalogo.cs`): fotos por marca con buscador y contador, y la planilla de ARCA (`arca.tsv`, 11.936 versiones) con filtros. Las fotos de la grilla son las chicas de `mini/`.
  - **«Qué se encontró»** va al lado del auto si la ventana es ancha (`$script:AnchoLado`) y arriba si no.
  - **Lectura doble:** en CAN el adaptador no manda la cuenta de control. Los errores, el chasis, la luz, los autochequeos que dan mal y la temperatura alta se leen dos veces y, si no coinciden, tres (`Obd.Confirmar`, `LeerChasis`, `LeerPruebas`). En la mezcla no cuentan el valor más alto ni el más bajo.
  - **Simulación:** `CanalSucio` (en `ci/Falsos.cs`) daña las respuestas a propósito.
- **0.9.0 — Kilómetros, frenos, origen de cada dato y pantallas nuevas (rama `diagnostico-0.9`, sale de `visual-0.6.6`):** es la previa a la 1.0, que sale cuando ande con un auto real.
  - **Otras computadoras** (`Modulos.cs`): frenos, dirección, caja, tablero, carrocería y airbag, según `computadoras.tsv`. `LectorModulos.SoloLee` deja pasar solo tres pedidos de lectura (`22`, `1902` y `21`). No se pregunta si el auto se mueve o si no se sabe. El airbag va aparte (`Obd.LeerAirbag`), con el motor apagado.
  - **El adaptador siempre vuelve al motor:** `Salir` lo deja como estaba y lo comprueba con un `0100`. Si no se pudo, `Obd.AdaptadorSucio` hace que el próximo pedido lo arregle antes, o avise.
  - **Kilómetros** (`Kilometros.cs`): compara lo que guarda cada computadora con el tablero (el anotado o el leído). Resultados: `coincide`, `revisar`, `nocoincide`, `nosesabe`. Nunca dice «km reales». `MemoriaKm` (`km.tsv`) guarda solo los del tablero, para avisar si el auto vuelve con menos.
  - **Certeza y origen** (`Fuentes.cs`): cada resultado es seguro (la norma), probable (autos reales o boletín de la marca), dudoso (una sola fuente) o sin dato. «¿De dónde sale?» abre la ficha, y el registro anota qué fichas se usaron.
  - **Códigos de marca:** `codigos-marca.tsv` (849) y `codigos-origen.tsv`. Cómo se arman y qué se exige: `herramientas/modulos/LEEME.md`.
  - **Datos en vivo** (`Vivo.cs`): grupos, franja normal y motivo. `Dibujos.GraficoBanda` reemplaza a los relojes.
  - **Informe:** una hoja, con QR propio (`Qr.cs`, sin el número de chasis).
  - **Autorrevisión** (`Autorrevision.cs`): 7 controles al abrir. No mira los modelos que eligió la persona.
  - **Autos virtuales con casos reales:** `fiesta` (los km no coinciden), y para las pruebas `focus`, `galaxy` (millas) y `usada`.
  - **Pruebas nuevas** (`ci/Modulos.cs`, secciones 2d y 2e): 3.755 respuestas de km de autos reales, solo pedidos de lectura, y el QR.
  - **Revisión de tres agentes** (mecánico, programador y uno que intentó romperla). Lo que cambió:
    - Lo que no llega nunca da verde: comandos perdidos, km que no llegan, registros cortados (`CanalRepetido.Completo`).
    - Límites de temperatura, carga y mezcla en un solo lugar (`Limites`, en `Vivo.cs`).
    - Los km anotados que no se entienden no se adivinan, y lo de las millas se pregunta.
    - Títulos de los códigos en castellano de acá (`herramientas/castellano.py`).
    - En los VW y Renault desde 2020 el dato de km puede venir con un lugar de más: OBDb lo lee mal y la app no.
  - **Falta comprobar con un auto real:** todo lo de otras computadoras. Peugeot/Citroën, y el airbag de Ford, Nissan y Renault, no tienen autos reales grabados que lo confirmen.
- **0.9.1 — Comprobación de km y GNC (misma rama `diagnostico-0.9`):**
  - **VW con un lugar de más (22295A): confirmado.** En 9 lecturas del mismo auto, otra fuente da el mismo número: A4 2022 (km de la norma), Arteon 2020 y Tiguan 2023 (tablero), Passat 2022 (caja).
  - **Renault con un lugar de más (220207): sin confirmar.** Se usa, pero marcado «dudoso» (`DatoKm.SinConfirmar`), y solo no alcanza para dar rojo.
  - **Tableros que contestan siempre cero** (Renault y Dacia nuevos): se toma como que no lo informan. Antes decía que podía ser un tablero cambiado.
  - **65.535 km desde el borrado:** muchos Renault, Dacia, Jeep y Honda lo ponen siempre (21 de 25 lecturas del Clio 2022). Ya no da aviso, ni se usa para decir que no borraron errores.
  - **GNC:** consejo en P0171, P0172, P0174, P0175, P0300 a P0306, P0420 y P0430.
- **0.9.2 — Desenchufes (misma rama `diagnostico-0.9`):**
  - **La app se cerraba de golpe si se desenchufaba el USB mientras leía.** Falla conocida de `SerialPort` en .NET Framework. Ahora `CanalSerie` frena el hilo que vigila el puerto antes de cerrarlo (`FrenarVigilante`). En Windows, cortando el puerto por debajo: antes se cerraba 3 de 3 veces; ahora, ninguna, y se puede volver a conectar (`ci/Desenchufe.ps1`). Falta verlo con un adaptador de verdad.
  - **Si no se supo cómo habla el auto**, ya no dice que «usa una conexión vieja»: pide volver a conectar.
  - **Internet:** la app no lo necesita para nada. Solo lo usan los enlaces de créditos y fichas, si se los toca.
- **0.10.0 — Qué falla, pieza por pieza (rama `piezas-1.0`):**
  - **Regla:** solo se prende la parte que el auto nombró. Rojo o ámbar, avisó una falla; verde, la controló y dio bien; gris, no dijo nada. Si no nombró ninguna, no hay dibujo. Si falta la imagen de ese motor (2 cilindros, bóxer, V8, diésel de 3...), lo dice: **nunca se muestra otro parecido**.
  - **De dónde sale cada cosa** (`Piezas.Ver`): los códigos con `piezas.tsv` (4.399 códigos, armada con `herramientas/piezas/armar_piezas.py` y revisada a mano), los autochequeos del modo 06 por su MID, las fallas contadas por cilindro, y lo medido (agua, batería, km). Los códigos que no señalan una pieza (mezcla, ralentí...) van escritos aparte, sin dibujo.
  - **Escape:** la imagen depende de las sondas que el auto dice tener (PID 13 o 1D, `Obd.LeerSondas`): 1, 2, 3, 4 o en Y. Si no lo dice, la sonda o el catalizador van solos.
  - **De qué lado está el cilindro 1** (`Piezas.DesdeDonde`): casi todas las marcas cuentan desde la correa. En los Peugeot, Citroën y Renault comprobados (TU, EC5, DV6, DW, K4M, K7M, K9K, F4R, F8Q, D4F) se cuenta desde la caja. En los demás de esas marcas (PureTech, THP, H4M, motores de Fiat o Nissan) y en los 1.4 TDCi de Ford no está claro: se da el número y no se marca ninguno. En V, solo se marcan en Toyota, Ford y Volkswagen.
  - **Imágenes** (`app/datos/piezas`): modelos 3D propios. Cada pieza es una base gris más un recorte por parte y color. `herramientas/piezas/capas.py` las dibuja (necesita `bpy`) y `vistas.py` les pone el recorte que se muestra.
  - **Auto sin reconocer:** una silueta sin marca (`sin-modelo.jpg`), no un auto de otra marca. **Mezcla sin dato:** se dice por qué, sin la barra.
  - **Lo medido no tapa una falla:** si el sensor de temperatura tiene un código, el agua no sale en verde aunque el número parezca normal.
  - **Informe:** hasta tres piezas chicas al lado del auto, si entran en la hoja.
  - **Pruebas:** `ci/PruebaPiezas.cs` pasa todos los códigos, uno por uno, por cinco autos distintos; la ventana prende cada parte de cada imagen y controla que se prenda solo esa. Auto virtual nuevo: `piezas` (Vento con muchas fallas).
- **0.10.1 — Pantalla «Piezas» (misma rama `piezas-1.0`):**
  - Muestrario con las 49 imágenes, por grupo, con buscador y cuatro colores. Al tocar una se ve grande, se elige la parte y el color, y dice qué códigos la prenden. No usa datos de ningún auto (`Muestrario.cs`, `app/datos/muestrario.tsv`).
  - Miniaturas en `app/datos/piezas/mini`: se rehacen con `herramientas/piezas/minis.py` cada vez que cambia una imagen.
- **0.11.0 — Arranques, batería, siluetas y repaso general (rama `mejoras-0.11`, sale de `piezas-1.0`):**
  - **Arranques del motor** (`Arranque.cs`, `Obd.LeerArranques`): modo 09, dato 08 (chispa) o 0B (diésel), según lo que el auto anuncie en 0900. Se lee dos veces. Cero o 65.535: «no lleva bien la cuenta». Si es menor que los arranques desde el último borrado, el contador volvió a empezar y no se compara. Km por arranque: menos de 2, avisa; 2 a 3, poco; más de 60, mucho. **Son criterio nuestro, no de una norma.** Que no se borre junto con los errores lo pide la ley de California; en autos de antes de 2019 puede perderse al desconectar la batería. No se sabe cuántos autos de acá lo informan.
  - **Batería al arrancar** (`Obd.ProbarBateria`, `Bateria.Juzgar`): lee ATRV sin parar mientras la persona da arranque. Se juzga con lo que mantuvo mientras giraba el burro (la mediana), no con el golpe del primer instante. Debajo de 9,6 V avisa; hasta 10 V, justo. Con menos de tres lecturas no dice nada. Si estaba debajo de 12 V antes de empezar, dice que puede estar descargada y no gastada. Si el adaptador se reinicia o se corta justo ahí, lo dice y no da un número. El 9,6 es el de la prueba de carga de los talleres, que no es exactamente la misma.
  - **Siluetas** (`Imagenes.Silueta`, `herramientas/siluetas`): si no está la imagen de ese modelo se ve una silueta de su forma, nunca otro auto. `DelModelo` ya no devuelve «parecido»; eso queda solo para lo que se elige a mano. En el historial también.
  - **Barra de tareas** (`Barra.cs`): la app corre dentro de powershell.exe; ahora le dice a Windows su identidad (`PDC.McKayCarScan`) y qué abrir si se la ancla. Hay que anclarla con la app abierta.
  - **Ajustes y créditos:** estado, licencia, créditos por tema (`app/datos/creditos.tsv`) y el registro técnico escondido al final.
  - **Si algo falla adentro de la app** ya no se cierra: avisa abajo y lo anota en `%LOCALAPPDATA%\McKayCarScan\errores.txt`.
  - **Prueba de romperla** (`ci/Romper.ps1`): toca al azar unas 800 cosas por corrida, en cualquier orden y con textos raros, sin auto, con tres autos distintos y con un registro. También mira que no haya textos cortados en tres tamaños de ventana.
- **0.12.0 — Pantalla «Mala fama» (rama `mala-fama`, sale de `mejoras-0.11`):**
  - 29 fallas y 82 tarjetas (70 autos). Cada una dice qué falla, qué mirar antes de comprar, quién lo cuenta y el enlace. Es fama del modelo, contada por dueños, talleres y prensa: **no usa lo que se leyó de ningún auto y no cambia el semáforo.** Las campañas oficiales van aparte y todavía no están.
  - Criterio de Juan: entran también fuentes no oficiales, pero cada página se lee antes de cargarla. `aca` dice si hay casos o prensa de Argentina. Si un auto no figura, la app no dice que sea bueno.
  - Años y versiones: de `arca.tsv`, modelo por modelo. ARCA llega a 2025: esos se muestran «desde».
  - Imagen: la que la app le pone a ese auto en esos años; si no cubre un tercio, la silueta. Por eso el Onix va con silueta: la imagen que hay es la del anterior, que no lleva la correa en aceite.
  - **Para sumar un auto:** una fila en `fama.tsv` (o usar una falla que ya está) y una por modelo en `fama-autos.tsv`. El modelo tiene que estar en `motores.tsv`. Después, cambiar la cantidad en las pruebas y en `Autorrevision.cs`.
  - `motores.tsv`: se corrigieron los años del 208 1.2 (2020-2024) y del C3 1.2 (2022-2024), y se sumaron el 208 GT 1.2 turbo, el C4 Cactus 1.2 y 27 modelos (Kuga, Fluence, Sentra, Linea, Punto, Stilo, Meriva, Captiva, C4 y Xsara Picasso, C5, C5 Aircross, 5008, DS 3 y 4, up!, Tiguan, Passat, Scirocco, X3, Audi y Seat). Versión y años, de ARCA; cilindros y turbo, dato general del motor. No están el V6 del Passat, el de la Captiva ni el X3 3.0 diésel (seis en línea, sin imagen): ahí se elige «No sé cuál motor tiene».
  - El texto de «de qué lado está el cilindro 1» ahora dice «del lado contrario a la caja»: en los BMW 2.0 diésel la cadena está del lado de la caja.
- **0.13.0 — Avisos del auto revisado (rama `avisos`, sale de `mala-fama`):**
  - Cartel «Ojo con el modelo» en «Revisar auto usado», aparte de lo leído. **No entra en los hallazgos ni cambia el semáforo.** Dos partes que no se mezclan: revisión de la marca y mala fama. También va en el informe, en pocas líneas.
  - **Campañas** (`campanas.tsv`): 69, de las que 46 tienen números de chasis. Se comparan los últimos 8 (letra del año, planta y número); el número vuelve a empezar cada año, por eso no se comparan de corrido. Estar en un rango no quiere decir afectado: la app dice «puede estar, confirmalo». `origen`: oficial (página de la marca o del Estado) o prensa.
  - Si el aviso no publica los números, o el auto no dijo su chasis, avisa por modelo y años y lo dice. Con el chasis tapado o leído con dudas no compara números.
  - **Mala fama:** cruza marca, modelo y año, y el motor con la columna `motor` de `fama-autos.tsv`. Si el motor es otro, no avisa. Si no se sabe el motor, o depende de la caja, dice «Solo si…» (`alcanza` = no).
  - **Para sumar una campaña:** una fila en `campanas.tsv`, con la página leída. Cambiar la cantidad en `ci/Probar.ps1` y en `Autorrevision.cs`. Los límites de cada rango se prueban solos (`ci/PruebaAvisos.cs`).
  - Faltan: Ford Mustang, F-150, Transit, S-Max y otras, donde falta releer qué falla o la página trae números raros; los avisos viejos de Volkswagen (Gol, Fox, Suran, Tiguan), el Chevrolet Sonic y Renault.
- **0.14.0 — Botón para actualizar (rama `actualizar`, sale de `avisos`):**
  - `app/core/Actualizador.cs` busca `actualizacion.txt` en la última versión publicada (`releases/latest/download/`), baja el .zip y comprueba tamaño, huella SHA-256 y archivo por archivo. Solo acepta direcciones de GitHub, por https. Sale a internet solo cuando se toca el botón.
  - `app/Instalar.ps1` corre aparte con la app cerrada: copia de respaldo en `%LOCALAPPDATA%\McKayCarScan\actualizacion\anterior`, cambia los archivos y los comprueba. Si algo falla, vuelve atrás. Al abrir, la app dice cómo salió.
  - `archivos.txt` (lo arma `ci/Version.ps1`) dice qué archivos son de la app. **Lo que no está ahí no se toca**: así quedan las fotos de Carimagery (`datos/autos-ci`), que no están en GitHub. Una copia sin `archivos.txt` no se actualiza sola.
  - La huella viaja al lado del .zip: sirve para ver que llegó bien, no reemplaza una firma. Quien pueda publicar en el repositorio puede cambiar las dos cosas.
  - **Para publicar (solo con el «publicalo» de Juan):** `NOVEDADES.txt` y `app/version.txt` con el número nuevo, todo en `main`, y subir la etiqueta `vX.Y.Z`. El flujo `publicar.yml` repite todas las pruebas y publica el .zip y `actualizacion.txt`. **Todavía no se usó nunca.**
- **0.14.1 — Cuatro más en «Mala fama» (rama `mala-fama-4`, sale de `main` con la 0.14.0 ya unida):**
  - Peugeot 307 y Citroën C4, dirección que se pone dura (`direccion`, con casos de acá); DS 3 1.2, correa bañada en aceite (`correa-ds`, contado afuera); Mini Cooper S de 2007 a 2010, cadena y bomba de nafta (`mini`, contado afuera). Son 32 fallas y 86 tarjetas (71 autos).
  - Se sumó el Mini Cooper S a `motores.tsv`, con sus cuatro motores. Al C4 Lounge, Cactus y Picasso no les toca el aviso de la dirección.
- **0.15.0 — Diseño nuevo, «Por dentro» (rama `diseno-2`, sale de `mala-fama-4`):** elegido por Juan entre cuatro modelos. Menú a la izquierda, sin relojes.
- **0.15.1 — Terminaciones (misma rama `diseno-2`):** revisión visual pantalla por pantalla. El recorte de los autos de Carimagery sale por lo opaco (`recorte` en `herramientas/autos/por_dentro.py`): antes la sombra del piso dejaba el borde de abajo y las ruedas dentados. Buscador fijo en el medio (`AlMedio` en Vista.cs). Las páginas con lista llegan hasta el borde de la ventana. «Datos en vivo» entra entero en una pantalla. Los motores posibles se dicen una sola vez (`Join-Motores`).
- **0.15.2 — Lectura completa (misma rama `diseno-2`):** pedida por Juan al conseguir el adaptador. Botón «Leer todo y guardar», en Inicio y al lado de «Revisar de nuevo». `app/core/Completa.cs`: `Obd.LeerCompleta` pregunta todo lo que el auto dice tener (01, 02, 03/07/0A, 06, 09), le habla sola a cada computadora conocida (identificación 22 F1xx, errores 19 02 con su detalle 19 04 y 19 06, km) y graba 45 segundos en vivo. El airbag no entra. Cada parte queda como ok, parcial, fallo, nocontesta o notiene, y la pantalla nombra lo que falló y lo que no contestó. `Sesion.LeerCompletaYGuardar` guarda aunque se corte y vuelve a abrir el archivo para comprobarlo. El archivo es el mismo formato 1 de siempre; adelante lleva renglones `# |` con lo que la app entendió. En pantalla ahora se dice «lectura guardada» y no «registro».
- **0.15.3 — Más campañas (misma rama `diseno-2`):** salieron de un informe que armó otro chat; se cargó solo lo que se pudo leer en la página de la marca o del Estado el 24/12/2026. `campanas.tsv` pasa de 69 a 121 filas (89 con chasis). Corregidas: Ford 26S36 (faltaban dos chasis sueltos), Ka 19S21 (faltaba el lote 2018), Peugeot 208/2008 (años 2024 y 2025; el 2008 termina en SG569353), airbag de Duster/Oroch (era una campaña y son dos, con chasis) y Kwid (con chasis). Ojo: cuando la marca ordena los rangos por el chasis de 17 letras, los últimos 8 no sirven para comparar; esas filas van sin rangos. Modelo nuevo para elegir: Ford Mondeo (versiones y años de ARCA). Mala fama: 88 tarjetas (se suman Mondeo 2.0 EcoBoost y Voyage I-Motion 2010 a 2014) y el plazo de la correa de la Raptor (160.000 km o 6 años). Sin comprobar y por eso afuera: Honda Fit y City 2013, Jeep Commander 2023, plazo de correa de Onix/Tracker en el manual argentino.
- **0.15.4 — Primer auto real (misma rama `diseno-2`):** Peugeot 2016 hecho en Brasil, chasis 936CL (208, probable; Juan todavía no confirmó el modelo). La lectura anduvo bien: 0 respuestas dañadas. Está en `ci/datos/peugeot-208-2016.txt`, con el chasis tapado y sin el rato en vivo. Corregido: aviso de mezcla con el motor frío (`MezclaFria`, siempre «a confirmar en caliente»), el calentador de las sondas ya no se cuenta como falla si no hay código, sin código no hay foto de la falla aunque el auto mande la lista, y en Peugeot/Citroën se explica que las demás computadoras van por los contactos 3 y 8 del enchufe (fuentes: frenchcarforum.co.uk y forum-peugeot.com). El km está en la carrocería (752, pedido 22DBA2) según un forista: sin comprobar, y con un adaptador común no se llega.
- **0.15.5 — Fotos nuevas (misma rama `diseno-2`):** Juan bajó 394 fotos más de Carimagery (pagó las que pasaban del plan gratis). Se miraron una por una. En la app hay **288** (antes 92), más las 37 propias. Quedó con su foto el 90 % de los casos modelo y año; el único modelo en silueta es el Polo Classic (`Polo` con baúl hasta 2014).
  - Qué foto va en cada modelo y año: `herramientas/autos/reglas_ci.py`. Ahí está también `MALAS`, con las que no se usan y por qué (otro auto, la forma de otro país, la de otros años, repetidas). `EXTRAS` son otras carrocerías (cabina simple, rural, 3 puertas): se ven en «Autos», pero la app no las elige sola.
  - Para sumar más: `armar_ci.py <carpetas>`, `por_dentro.py ci <carpetas>` (necesita `sr.py`) y `lugares.py`. Los autos que ya estaban y no vienen en las carpetas no se tocan.
  - Corregido de paso: años de forma mal puestos en fotos viejas (Voyage, Vento, Fiesta, Logan, Focus...). La Berlingo quedó marcada como versión europea: no es la que se fabricó acá.
  - **El auto por dentro** (`Vista.cs`): contorno transparente con las piezas en su lugar. Cada auto tiene cuatro archivos: la foto, el recorte (`-m.png`), el contorno (`-d.jpg`) y los chicos de `mini/`. Los hace `herramientas/autos/por_dentro.py`; dónde va cada pieza, `lugares.py` (`autos-dentro.tsv` y `autos-ci-dentro.tsv`).
  - **Colores:** verde solo si el auto lo controló y dio bien, en partes chicas; ámbar o rojo si avisó algo; apagado si no se pudo leer. **Un código tiene un solo color en toda la app:** sale de `Piezas.Niveles` (dibujo, lista, detalle e informe).
  - **Carteles:** lo más grave siempre tiene el suyo. `Vista` busca el tamaño y el orden para que no se pisen, las líneas no se crucen ni pasen por arriba de otro punto. Si no entran, primero se callan los que están bien y, si tampoco, van abajo en una fila.
  - **Logo:** los faros van blancos siempre, celestes mientras lee y rojos en el resultado con problemas. Los hace `herramientas/logo/armar_logo.py`. El lanzador muestra una pantalla de carga con los faros que se prenden.
  - **Letra** Saira (licencia OFL) e **íconos** de Lucide (ISC), adentro de la app en `app/ui/letra`: ya no depende de los de Windows. Se arman con `herramientas/letra/armar_letra.py`.
  - **Tamaños parejos:** todos los botones miden 36 de alto. La barra de desplazamiento va encima del borde, así nada se corre cuando aparece. Las pantallas sin datos usan todas el mismo estilo (`Vacio`).
  - **Informe:** fondo blanco, siempre en una hoja A4 (`Informe.Medir` achica el auto o acorta las listas si hace falta).
  - **Arreglado de paso:** al buscar un código sin resultados quedaba el anterior; la prueba de manejo juzgaba la batería con el auto ya apagado; el resultado podía decir que los frenos estaban bien porque contestó la dirección.
  - **Revisión de tres agentes** que no la programaron: uno el código, uno las capturas y uno todo al final.
- **0.15.6 — Segunda revisión de las fotos (misma rama):** Juan avisó que las «repetidas» eran de años distintos. Se miraron todas otra vez, en grande y de a pares. Hay **290** en la app.
  - **Se cargaron cinco que se habían dejado afuera mal:** Suran 2012, Voyage 2015, Tracker 2026 (el archivo dice 2025), Oroch 2023 y BMW Serie 1 paquete M. Salieron tres: Suran 2015 y Voyage 2012 (partes de dos años mezcladas) y Renegade 2022 (es la forma de 2019 a 2021; la de acá desde agosto de 2022 es otra).
  - **Años corregidos en 36 fotos:** muestran la forma retocada y figuraban como exactas también para los años de antes o de después. Ahora la app dice «otra versión» en esos años. Por eso los casos exactos bajan de 1.473 a 1.383 de 1.640: no se perdió ninguna foto, antes lo decía de más.
  - **Con fuente argentina:** Cronos (nov-2020, jul-2022 y 2025), Argo y Mobi 2021, Tracker (jul-2025), 308 y 408 (sep-2015), 2008 (ago-2019), Partner y Berlingo (2010), Sandero (nov-2019), Hilux (ago-2018), Corolla (abr-2017 y 2024), HR-V (ene-2019), Renegade (2019 y ago-2022), Golf (oct-2017), Sentra (sep-2016), Oroch (ago-2022), Voyage (fines de 2012), Suran (dic-2014). **Sin buscar una fuente, por lo que se ve en la foto:** Uno, Stilo, Agile, Mondeo, C4 Picasso, Audi A3, A4, A5 y Q5, BMW Serie 3 y X1.
- **0.15.7 — Todas las fotos de Carimagery (misma rama):** lo pidió Juan. Se miraron de nuevo las 400. Hay **437** en la app y 56 que no se usan (motivo de cada una en `MALAS`).
  - **Las 37 de otras páginas (Sketchfab y 3DExport) no se ven más** cuando están las de Carimagery. `app/datos/reemplazos-ci.tsv` dice cuál va en el lugar de cada una (sale de `REEMPLAZOS`, en `reglas_ci.py`); `Imagenes.Reemplazar` les cambia la foto y las marca `Oculta`. Conservan su id porque son las «formas» que se eligen a mano. `Imagenes.Visibles` son las de la galería. En la copia pública siguen, porque ahí no pueden ir las de Carimagery.
  - **Doce que estaban como repetidas y se cargaron**, porque cambia algo: Gol 2003, Palio 2003, Siena 2003, Strada 2010, Hilux 2003, Onix Plus 2025, Pulse 2025, Fastback 2025, Toro 2026, Corolla Cross 2025, y dos que no lo eran: Mondeo 2005 y Polo 2005. El nombre lleva un año que corresponda a esa forma (`NOMBRES`).
  - **135 de modelos que la app no tiene** (CR-V, Tucson, Celta, RAV4...): solo se ven en «Autos» y dicen «Alrededor de 2014», porque los años de esa forma no se comprobaron (en `cual-es.tsv` van con `~`). Para reconocerlos hay que cargar sus motores en `motores.tsv`, con fuente.
  - **Años corregidos con fuente:** Toro, Pulse, Fastback, Corolla Cross, Territory, Commander y Duster. Exactos: 1.358 de 1.640.
  - **Sin foto propia:** Ka de 5 puertas desde 2015 (la página dio el que tiene baúl: se muestra ese y lo dice) y up! hasta 2017 (se muestra el siguiente y lo dice). Polo sedán: silueta.
- **0.15.8 — Pasos 1, 2 y 3 de la lista para la 1.0 (rama `diseno-2`):**
  - **Biblioteca:** `Historial` guarda al lado de cada informe la lectura (`.txt`, chasis tapado; el entero queda en `historial.tsv`, que suma las columnas usa, km del tablero y notas). `Sesion.Biblioteca` la vuelve a abrir sin guardarla otra vez (`Revision.DeBiblioteca`). `Historial.Borrar` y `Historial.ParaMandar`. Al conectar otro auto el registro empieza de cero.
  - **Inicio:** un solo botón; lo demás en `cdConexion`, que se abre con `btnOtras`. La tira de los tres pasos es `Update-Tira`. «Conectar otro auto» llama a `Sesion.OlvidarAuto`.
  - **Modelos por chasis:** filas nuevas en `modelos.tsv`, sacadas de los avisos de campañas (`campanas.tsv`, «alcanza» = si). Confirmado solo en los años del aviso; fuera de esos, probable, y la app pregunta «¿es este?» (`bxParece`). El Peugeot 936CLYFZ lo confirmó Juan: 208 de 2016, 1.5 nafta, sin GNC.
  - **Frases sencillas:** `frases.tsv`, una por cada código de `detalle.tsv`. Hay una prueba que avisa si falta alguna.
  - **Mezcla con el motor frío:** dato gris, no cambia el resultado. El calentador de la sonda, sin código, queda solo en la ficha (`Evaluador.SoloFicha`).
  - **Fotos:** 587. De las 200 nuevas entraron 152; las 48 que no, con el motivo, en `MALAS` de `reglas_ci.py`. Exactos: 1.534. La Ranger pedida como 2010 tiene la parrilla anterior a esa: se muestra de 2005 a 2011 como «otra versión». Amarok 2024 y Polo Classic: la página dio otra forma, no se usan.
- **0.15.9 — Más «Mala fama» (rama `diseno-2`):** seis fallas nuevas (97 tarjetas, 77 autos) y la campaña de la Ranger V6 (sin números de chasis: no se publicaron). Criterio nuevo, pedido por Juan: no hace falta papel oficial, alcanza con que lo cuenten varios dueños de acá por separado, y la tarjeta dice quién lo cuenta. Cada página se abrió antes de cargarla. Quedaron afuera por poca prueba de acá: caja automática del Cruze, termostato del Cruze 1.8, polea del Renault 1.6 16v, DSG de 7 marchas y consumo del VW 1.6 8v (pasa con muchos km).
- **0.16.0 — El garage, los autos adentro y la entrada (rama `diseno-2`):** elegido por Juan en la página «opciones de diseño» (camioneta 4, entrada B, fondo 2).
  - **`app/core/Garage.cs`:** `Garage` va atrás de toda la ventana (`gaFondo`). Se dibuja en medidas de 1044 x 760 y se agranda hasta tapar. Muestra la camioneta, el garage vacío o el auto leído. `AutoEnGarage.Armar` prepara la foto (luz del techo, vidrios, sombra, reflejo) en otro hilo, en unos 150 ms. `Carteles` marca arriba del auto los km, las computadoras o las fallas (`AutoPorDentro.CartelesKm`, `CartelesCompu` y `CartelesCodigos`). Las pantallas con garage están en `$PaginasGarage`; el resto va sobre liso.
  - **Medidas:** `app/datos/garage.tsv` dice dónde están las ruedas de cada foto (`herramientas/autos/ruedas.py`). Un auto sin medidas o sin recorte no se muestra: queda el garage vacío. Al agregar fotos hay que volver a correrlo.
  - **Entrada:** dura 5,3 s. `Garage.Entrada`, `Andar`, `Saltear` y `Cuadro(ms)`. Si la compu no llega a 14 cuadros en 1,3 s, se saltea sola. Se apaga con `%LOCALAPPDATA%\McKayCarScan\sin-entrada.txt` (casilla en Ajustes).
  - **Dos camionetas:** la copia pública lleva una Hilux propia (`app/ui/garage/portada`, hecha con `herramientas/garage/camioneta.py`). La de Juan lleva una Raptor de una foto de Carimagery (`app/datos/autos-ci/portada`): **no subirla**.
  - **Cambió el recorrido:** al conectar, la lectura y el resumen quedan en Inicio; una lectura guardada o un error van a Revisar. En Códigos no se elige ninguno al principio.
  - **Windows simulado:** la app entera y toda la prueba de la ventana corren en Linux con wine (la receta está en el proyecto, `claude/McKay-CarScan-windows-simulado.md`). Ahorra casi todas las vueltas a GitHub, pero antes de entregar va igual la completa en Windows de verdad.
- **0.17.0 — Lecturas para pasar (rama `diseno-2`):** pedido por Juan para leer varios autos y pasarlos juntos.
  - **`app/core/Lecturas.cs`:** la carpeta (`Documentos\McKay CarScan\Lecturas`), los nombres, leer el principio de cada archivo, `Juntar` (un .zip con `LISTA.txt`), `Borrar` y `Traer` (la primera vez copia las del Escritorio y las del historial; marca en `lecturas-traidas.txt`).
  - **Una sola por auto y por conexión:** `Sesion.GuardarEn` escribe siempre el mismo archivo. La de la revisión se guarda sola (`GuardarSola`, solo autos de verdad); «Leer todo y guardar», los km, el airbag, la batería y la vuelta la completan. También queda si la revisión se corta o el auto no contesta.
  - **Pantalla:** pestaña en Historial (`tabHistLecturas`, `Update-Lecturas`, `Invoke-Lectura`). Las de autos virtuales se ven, pero no van en el archivo para mandar.
- **0.18.0 — Más autos y más códigos (rama `diseno-2`):** pedido por Juan antes de salir a leer varios autos.
  - **Chasis (`herramientas/autos/chasis.py`):** 601 reglas nuevas, todas «probable»: la app pregunta «¿es este?». Salen de listados oficiales argentinos con marca, modelo y chasis (Ministerio de Seguridad, Ciudad de Buenos Aires, bienes del Estado), de fallos y diarios oficiales publicados, y de la base de chasis de NHTSA. Se copió solo el principio del chasis. **No reconoce por chasis:** los Chery, JAC, BYD y Haval, BMW Serie 3 y X3, C4 Cactus y Lounge, Commander, Territory y Kuga, entre otros: no se encontraron ejemplos suficientes. Las lecturas de Juan sirven para confirmar o corregir cada regla.
  - **Motores (`herramientas/autos/motores_arca.py`):** 101 modelos. La versión y los años tienen que estar en `arca.tsv`; si no, la fila no entra. Si a un modelo le falta alguna versión que no se puede asegurar, queda afuera entero, para no afirmar cilindros de más o de menos.
  - **Modelos sin motores:** `Modelos.SumarSinMotores` los suma igual a la lista para elegir a mano (salen de `modelos.tsv` y `cual-es.tsv`).
  - **Fotos:** 213 de las 230 que tenían «~» ya tienen los años de esa forma (`FORMA`, en `reglas_ci.py`). Un modelo sin regla en `disenos-ci.tsv` usa la imagen de años más cercanos (`Imagenes.MasCercana`), y si no es de esos años dice «otra versión». Ducato, Boxer y Jumper: hasta 2017 acá se vendió la hecha en Brasil, con la forma vieja.
  - **Códigos (`herramientas/codigos_mas.py`):** 346 explicaciones nuevas. Tres clases: gemelos de uno que ya estaba (otro cilindro o banco), eléctricos (las causas salen de la norma) y redactados. De estos últimos, 16 se contrastaron con páginas de códigos (la lista está en el programa); los demás son conocimiento general de mecánica, sin una página buscada para cada uno.
- **0.19.0 — Entender al auto (rama `diseno-2`):** Juan quiere que la app entienda lo que hablan las computadoras del auto, y sobre todo que sirva para verificar los km. Los autos de prueba son un Peugeot 208 de 2016, un Citroën C3 de 2016 y un Fiat Palio de 2017.
  - **Escuchar (`app/core/Escucha.cs`, `app/datos/mensajes.tsv`, `herramientas/mensajes`):** la app no pregunta nada: muestra lo que pasa por la red (`STM` con filtros, o `ATMA` en un ELM común) y traduce lo que está en la tabla. Nunca contesta ni da acuse de recibo. Lo que no se vio en un auto real sale «a probar». Va en la pantalla «Escuchar al auto» y como última parte de «Leer todo y guardar».
  - **Enseñarle (`AccionAuto`, `Sesion.AprenderPaso`):** tres escuchas (antes, haciendo algo y después) y se queda con lo que cambió y volvió. Se anota en el archivo de la lectura: sirve para completar la tabla.
  - **Km por la red:** en varias marcas el tablero los manda solo. Es el mismo número que se ve: sirve para comparar, no confirma nada.
  - **Km en más marcas:** BMW y MINI (con dirección extendida, `6F1:60`), Hyundai, Kia, Jeep, RAM, Dodge, Subaru, Mitsubishi, MG, Nissan, Mercedes, camionetas GM, Renault y Fiat. Por la línea vieja se le preguntan al motor (`Obd.LeerMotorViejo`), solo cuando se sabe que es un Fiat.
  - **Km de cada falla (`DetalleFalla`, en `Modulos.cs`):** `19 06`, solo lectura. En Volkswagen está comprobado con dos respuestas de un auto real que publica ediabaslib. En Renault sale de una base de datos. Cuenta como «el auto tenía al menos estos km» (`KmLeido.EsDeAntes`), y no cuentan las fallas de una computadora que vino de otro auto.
  - **Cambios de km en Renault (`CambiosDeKm`):** `220208`, `220209` y `222605`. Solo en los modelos de la lista: en los demás esos pedidos son otra cosa. Que no dé cero no prueba una trampa.
  - **Autos que no dan el chasis:** se puede escribir el de la cédula (`Sesion.PonerChasis`, `Revision.VinEscrito`). Nunca pisa el que da el auto, y en el archivo va tapado. Al elegir el modelo se vuelve a preguntar lo que antes no se podía (`Sesion.PreguntarAhora`).
  - **«Falta preguntarle» no es «no lo informa»** (`Revision.NoSeSabiaQueEra`).
  - **Segunda línea de los Ford (`LectorModulos.PasarASegundaLinea`, contactos 3 y 11):** `STP53`, solo con chips STN y solo si el tablero no contestó por la de siempre. Le pregunta al tablero y a la carrocería. Falta verlo en un auto (la Ranger 2012 a 2018 es la candidata).
  - **Quedó afuera:** TP2.0 (Vento 2006 a 2010, Bora, Golf V), porque pide abrir una sesión y la app no abre ninguna, y los Peugeot y Citroën por 3 y 8, que este cable no tiene.
  - **Toques al azar en el Windows simulado:** `ci/Romper.ps1` se puede correr solo desde una escena (hay que definir antes `$reg`, una lectura guardada, y `CARSCAN_SEMILLA`). No hay que dejarlo tocar «Conectar» si no está elegido el auto virtual o una lectura: wine se cae al buscar un cable de verdad.
  - **Prueba completa en Windows:** 1.333 controles bien, ninguna falla (25/12, 18:25, commit `ade1d3e`).
- **0.20.0 — Aprender con Claude (rama `diseno-2`):** pedido por Juan para que Claude le pueda preguntar cosas al auto a través de la app, solo lectura, y para ordenar lo aprendido.
  - **Cómo es (`app/core/Puente.cs`):** `BuzonPuente` mira la carpeta `Documentos\McKay CarScan\Puente` cada 250 ms: `pedidos\NNN.txt` entra, `respuestas\NNN.txt` sale (se escribe al costado y se renombra; mientras corre está el `.parcial`), y `estado.txt` se actualiza cada 2 segundos. `GuionPuente` lee y controla el pedido entero antes de tocar el auto. `CorredorPuente` lo corre. Las órdenes están en `app/datos/puente-leeme.txt`, que la app copia a la carpeta como `LEEME.txt`.
  - **Los seguros:** lista de lo permitido, no de lo prohibido (`GuionPuente.SePuede`, `LectorModulos.SoloLee`). Los números a los que se llama son los de las tablas, 700 a 7FF, `18DAxxF1`, `14DAxxF1`, `6F1:xx` y `81xxF1`; nunca uno que se haya oído en la red. Mira que el auto esté parado al empezar y cada 15 segundos. Corta con 11,7 V, a los 30 minutos con el motor apagado y a los 15 sin preguntas. Al airbag, solo con el motor apagado y solo quién es y sus errores. No hay forma de mandarle comandos al adaptador.
  - **`direcciones todas` (`LectorModulos.Buscar`):** pregunta `22F190` a los 256 números, con el aviso de «seguí» apagado (`ATCFC0`) para no transmitir a números que no se conocen. A las que aparecen se les pregunta de nuevo de a una.
  - **Los km:** `BuscaKm` busca el número del tablero adentro de cada respuesta. Es una pista, no una confirmación.
  - **Pantalla (`pgPuente`, `navPuente`):** «Copiar el mensaje y abrir Claude» usa `claude://claude.ai/chat/...` o `/project/...` si la persona guardó su enlace, y si no, claude.ai. Tres caminos: la carpeta conectada al chat, pegar las preguntas a mano, y las listas preparadas (`app/datos/guiones`, con `# nombre`, `# detalle` y `# para`: todas, can, vieja o una marca).
  - **Lo aprendido (`aprendido/`, `herramientas/puente/aprender.py`):** una carpeta por auto con cada pregunta, su respuesta, qué es y qué tan seguro. Empieza con el 208 y el Palio. El programa no guarda nada si ve un chasis entero.
  - **El chasis en los archivos:** ahora se tapa también si aparece en un dato que no es el del chasis (`Registrador.TaparEnCualquierDato`, `Chasis.TaparDatos`).
  - **Pruebas (`ci/PruebaPuente.cs`):** lo prohibido escrito de muchas formas, miles de pedidos al azar corridos contra autos virtuales mirando qué sale por el cable, el auto andando, la batería baja, el airbag, las listas y la carpeta entera.
  - **Desde el chat se llega a la carpeta de la compu de Juan** (25/12, 21:07): se puede leer y escribir. Falta usarlo con un auto de verdad.
  - **Prueba completa en Windows:** todas pasaron (25/12, 21:03, commit `7134425`). Después cambió un renglón de `McKayCarScan.ps1`. Mergeado a `main` por orden de Juan (PR 3, `819ed21`). Sin publicar.
  - **Errores que mostró la primera escucha de un 208 real (0.19.0), sin corregir todavía:** (1) el mensaje 592 trae `FE`, que es «no lo sé», y la app mostró 254 % de batería y 97 °C: en `mensajes.tsv` solo figura `FF` como vacío. (2) «El motor pide prender la luz de falla» (488) sale como aviso con el contacto puesto y el motor apagado, que es cuando se prenden todas las luces: no hay que avisar si el motor está apagado.
- **0.21.0 — La pantalla nueva de «Aprender con Claude» y lo que enseñaron el 208 y el Palio (rama `diseno-2`):** salió de las dos primeras sesiones con autos de verdad (25/12, de 21:12 a 22:02).
  - **Todo en la app (`pgPuente`):** pasos numerados antes de empezar (los km se anotan ahí mismo), y con la charla abierta un solo panel: etapa, minutos, dibujo, lo que hay que hacer y su botón. Abajo, la charla y dónde escribirle a Claude. Lo técnico queda escondido atrás de «Ver lo que se le pregunta al auto». El botón es «Terminar», no «Cortar». La tira de contacto, motor y vuelta no se muestra en esa pantalla.
  - **Dibujos (`app/core/DibujoPaso.cs`, `app/core/Pasos.cs`):** hechos con líneas en C#, sin imágenes. `PasoAuto` tiene cada paso, su texto, cómo se deshace y con qué palabras se lo reconoce: un `listo` escrito a mano también sale con dibujo.
  - **Órdenes nuevas (`Puente.cs`):** `paso`, `pedir`, `probar` (antes, mientras y después; usa `Aprendizaje`), `preguntar`, `comparar` (qué mensajes se mueven igual que un dato de la norma; siempre «a probar»), `a 8110F1 sola`, `a 7B0:85 7C3:F1`. `direcciones` ahora sirve en la línea vieja. Lo que escribe la persona sale en `estado.txt` y en los renglones `P`.
  - **El contacto:** `CorredorPuente.EsperarContacto`. Al apagar el motor es común girar la llave de más: se avisa, se espera hasta 5 minutos y se sigue. `pedir contacto`, `apagar` y `marcha` se dan cuenta solos por las vueltas.
  - **Línea vieja que se trababa:** después de llamar a una computadora que no está, el adaptador creía que la charla seguía y no volvía a saludar. Se cierra con `ATPC` antes de empezar de nuevo (`LectorModulos.Salir`, `Obd.AsegurarAdaptador`).
  - **El motor hablándole a él solo (`LectorModulos.EntrarSola`):** `ATPC`, `ATSP5`, `ATSH8110F1`, `ATFI`. En el Palio, a todas a la vez rechaza `21xx` y `1Axx` (motivo 11). Antes se intentaba sin elegir el protocolo y el adaptador salía a buscar en todos. **Falta verlo en el auto.**
  - **Red de 50 de los Fiat:** el Palio (326) manda 27 mensajes por 6 y 14 a 50 kbps, con el mapa del Ducato X250 y el Stilo. Los km están en el `603`, en 20 bits, y se leen solos al revisar (`Obd.OirKm`). **Preguntarle** al tablero y a la carrocería (`PasarALinea50`: `STP33` y `STPBR50000`, o `ATPB810A` y `ATSPB`) sale de programas de otros autos y falta verlo contestar. Reglas: solo Fiat, motor apagado, y solo si en esa sesión se oyó la red a esa velocidad. Los pedazos de lo largo empiezan en 0 y no en 1 (`Elm.UnirIsoTp`).
  - **Si no contestan:** los programas de otros abren antes la sesión común (`10 81`). Desde la 0.22.2 la app también, con permiso y solo si hace falta (ver abajo).
  - **Confirmado según el auto (`RedPsa.Visto`):** en Peugeot y Citroën, un dato vale solo en los de la generación donde se vio. La columna `solo` de `mensajes.tsv` esconde los que son de la otra.
  - **Mezcla:** si pasa de 50 % no se muestra ni se juzga (`Pids.Imposible`, `Revision.MezclaRara`): el Palio la da en otra escala.
  - **Errores en las computadoras viejas:** `18 00 FF 00` (solo lectura), entendido en «Aprender con Claude».
  - **Lo aprendido:** `aprendido/autos` de los dos autos rehecho con todo lo leído, y las dos lecturas en `ci/datos/*-red.txt` como prueba (`PruebaEscucha.LasReales`).
  - **Prueba completa en Windows:** todas pasaron (26/12, 01:43, commit `7146492`). Sin mergear ni publicar. En el Windows simulado puede fallar «En Inicio se ven los últimos» o cerrarse con «BadMatch»: pasa igual con la 0.20.0, es del simulador.
- **0.22.0 — El motor, los frenos y la dirección de Peugeot y Citroën, y la espera del Palio (rama `diseno-2`):** salió de revisar un informe de ChatGPT sobre las seis lecturas reales (26/12). El informe acertó en que no había que descartar el vLinker, pero ni él ni la app habían visto lo principal.
  - **El error que había:** se decía que en el 208 este cable no llega a las otras computadoras. Vale para la carrocería, el tablero y el airbag (contactos 3 y 8). El motor, el ABS y la dirección están en la red de 6 y 14, y no contestaban porque se les preguntaba con `22` y `19`, que no entienden.
  - **Cómo se les habla (`LectorModulos.EsKwp`, `Saludar`, `Despedir`, `LeerKwp`):** solo `6A8`, `6A9`, `6AD` y `6B5`. Primero lo moderno, después `2180` sin saludar, y si no dicen nada, el saludo `81` (contestan `C1`). Se cierra siempre con `82`. A los 4 segundos callados se saluda de nuevo, porque la computadora cierra la charla a los 5.
  - **El saludo está autorizado por el dueño del proyecto (26/12), solo para esto:** con el motor apagado y el auto quieto, en esas cuatro y en esas marcas. No lee ni cambia nada, y es el mismo que el adaptador manda solo por la línea vieja. No se puede pedir desde afuera: `SoloLee` no deja pasar `81` ni `82`, y `PruebaPuente.LoRaro` controla a quién salió. Siguen prohibidos todos los `10` (en la 0.22.2 se autorizó uno, ver abajo).
  - **Se sumó a lo permitido:** `17FF00` (los errores) y `2187xx` (el momento de un error). Solo leen.
  - **Los errores (`ErroresKwp`):** `57`, cuántos, y de a tres: código y estado. Lo que quiere decir cada estado no está publicado: la app dice nada más «Quedó guardado».
  - **Los km de cada falla (`2187`) no se muestran todavía:** en los dos modelos de ABS del 208 están en el mismo lugar, pero en uno van en km y en el otro en décimas, y no se sabe cuál es. Quedan en el archivo de la lectura. La dirección del 208 hecho en Brasil no los anota. `21CF`, en el motor, tiene la fecha y los km de la última programación.
  - **Con el motor en marcha** no se las saluda, y se explica (`ModuloLeido.FaltoSaludo`).
  - **Palio (`EntrarSola`, `Callar`):** para hablarle solo al motor se cierra la charla, se esperan 6 segundos y se saluda; si no contesta, una vez más, con `ATKW0`. Para volver a hablarle a todas se espera igual. Sale de un Peugeot 407 por la línea vieja, que rechazaba lo mismo y con el mismo motivo. A las que no son el motor se las saluda una vez y sin esperar.
  - **Adaptador desenchufado (`Obd.Enchufado`, `Sesion.ExigirAdaptador`, `Test-Desenchufado`):** en la lectura del Palio se lo desenchufó, como pedía la app, y después dejaba «Empezar» igual. Ahora se desconecta sola y lo dice.
  - **El archivo de la lectura** tapaba de más: después de pedir el chasis, ponía en cero lo que contestaban estas computadoras (`Chasis.TaparModulo`). Se habrían perdido justo las primeras respuestas.
  - **Rangos:** si las primeras 12 preguntas dan «no acepta esa clase» (11), no sigue.
  - **La prueba completa pasó en Windows** (`cfe1a5b`, 26/12). Después solo cambió el texto que explica la lista 7. Entregada en `.zip`; sin mergear ni publicar.
  - **Falta verlo en un auto**, todo. El Citroën C3 virtual contesta así por suposición.
- **0.22.1 — Preparar la próxima vez en el auto (rama `diseno-2`):**
  - **El mensaje para Claude** le dice que, si el chat está en un proyecto, busque el documento «EMPEZAR ACÁ» con el plan de cada auto.
  - **Lista 6 (Fiat):** primero `2121` y `1A80` al tablero (`7B0:85`) y a la carrocería (`7B0:04`), directo, y después el resto. Así lo que más importa sale en el primer minuto.
  - **Las llaves (`CorredorPuente.DeLasLlaves`):** en la carrocería de los Fiat, `21A3` y `21A4` son el inmovilizador y los controles remotos (PSA-RE, `FIAT.full/BSI/NBC`). Leían, pero no sirven para los km y las respuestas se guardan. No se preguntan, ni sueltos ni en un rango.
  - **El Palio virtual** repetía el pedido adentro de la respuesta de los errores (`18`). Los de verdad no: `58`, cuántos, y de a tres. La app ya lo leía bien.
  - **La prueba completa pasó en Windows** (`eb5ec23`, 26/12). Entregada en `.zip`; sin mergear ni publicar.
- **0.22.2 — Abrir la charla en el Palio (rama `diseno-2`):**
  - **Autorizado por el dueño del proyecto (26/12), con estos límites:** el pedido `10 81`, solo al tablero (`7B0:85`) y a la carrocería (`7B0:04`) de los Fiat, por la red de 50, con el motor apagado y solo si no contestan sin eso. Todos los demás `10` siguen prohibidos.
  - **Qué es:** la sesión común, en la que la computadora ya está al poner el contacto («Default session / end of diagnostic», PSA-RE). No lee ni cambia nada, y no hace falta cerrarla.
  - **Cómo está hecho (`LectorModulos.AbrirCharla`):** se pide con `a 7B0:85 sola`. Primero pregunta `1A80` y `2121`, o lo último que esa computadora haya contestado. Si dice algo, aunque sea que no, no se manda. `direcciones` hace lo mismo con esas dos. La búsqueda de los 256 números no abre nada.
  - **No se puede pedir desde afuera:** `SoloLee` no deja pasar ningún `10`. `PruebaPuente.LoRaro` controla a quién salió y por qué red.
  - **La prueba completa pasó en Windows** (`02bbf87`, 26/12). Entregada en `.zip`; sin mergear ni publicar. Falta verlo en un auto.
- **0.23.0 — Lo que enseñó el Palio (rama `diseno-2`):**
  - **Sesión del 26/12 con la 0.22.2:** contestaron el motor, el tablero y la carrocería. Se revisaron las 3.188 órdenes grabadas: ninguna prohibida, y el `10 81` salió solo a `7B0:85` y `7B0:04`. Resumen en `aprendido/autos/fiat-palio-2017-1.4-nafta/auto.md`.
  - **La revisión (`Obd.LeerTablero50`, `LectorModulos.Leer50`)** les pregunta a los dos si se oyó la red de 50 y el motor está apagado: errores (`1800FF00`), fecha de programación (`1A99`) y km del tablero (`2121`). «Leer todo» guarda además lo que se sabe que contestan (`Completa.CompletaLinea50`), sin `21A3` ni `21A4`.
  - **Los km:** en el Palio el total está solo en el tablero (se buscó en 247 datos). El `603` de la red es ese mismo número y no se suma aparte. La app lo dice: que coincidan no prueba nada.
  - **Errores de esa carrocería:** `app/datos/codigos-fiat50.tsv`, familia `fiat50`, armado con `herramientas/modulos/armar_fiat50.py` desde PSA-RE (`FIAT.full/BSI/NBC`). `B1015` no está ahí: sale del Palio. Los estados 60, 61 y 62 se leen como dice la ISO 14230-3 (bits 5 y 6: 11, pasando ahora).
  - **Sin chasis:** `app/datos/programas.tsv` dice de qué auto es cada programa del motor (`313BB15`, Palio), y lo que elige la persona queda guardado por programa. Siempre como probable: la app pregunta «¿es este?».
  - **Nafta (`380`, byte 6):** en el Ducato son litros; en el Palio no se sabe. Se sacó la unidad.
  - **`direcciones todas` en la red de 50** no ve a las que tienen la charla cerrada: contestó 0 de 255 con dos ahí. Lo aclara en la respuesta. Para buscar el airbag habría que mandarle `10 81` también a él: no está autorizado.
  - **El Palio virtual** ahora contesta lo que contestó el de verdad. El inventado de antes quedó como `palio-km`.
  - **«Aprender con Claude»:** al terminar quedan los cinco pasos tildados; si se cortó, dice en qué etapa.
  - **La prueba completa pasó en Windows** (`aa1ae40`, 26/12). La lectura real del Palio, abierta con esta versión, muestra tablero, carrocería, los 3 errores y los 156.666 km. Entregada en `.zip`; sin mergear ni publicar.
- **0.24.0 — Autos virtuales (rama `diseno-2`):** pedido del dueño del proyecto (26/12): copiar un auto con un botón, guardarlo en la app como un auto virtual y poder estudiarlo sin el auto.
  - **Qué es una copia:** la grabación de lo que contestó el auto. No es la memoria de cada computadora, y no sirve para descubrir cómo hablarle a una que nunca contestó. La app lo dice.
  - **`Cinta.cs`:** separa una lectura en preguntas y dice cómo salió cada una: contestó, dijo que no, se quedó callada, falló el adaptador. Lo que no está no se preguntó. «Callada estando despierta»: antes y después, por el mismo número, contestó otra cosa; así dicen algunas que no lo tienen. De cada dato se sabe el archivo, el renglón y la hora.
  - **`Copias.cs` y `app/datos/copiar.tsv`:** qué se le pregunta a cada computadora, según la marca. Las que no están en el archivo usan `computadoras.tsv`. Cuenta cuánto se copió, compara dos copias, mira las fechas y arma el `.zip` para Claude.
  - **El porcentaje:** cada computadora vale lo mismo y las que no se llega cuentan como cero. De cada una se mide sobre lo que la app sabe preguntarle. El Palio da 60 % (tres de cinco, enteras) y el 208, 4 %.
  - **`Copiar.cs` (`Sesion.CopiarAuto`):** la norma con `Obd.LeerCompleta`, después lo que falte de cada una con `CorredorPuente`, los errores otra vez, y al final con el motor en marcha si la persona quiere. No hay ningún pedido nuevo: pasa todo por el control de «Aprender con Claude». Guarda cada minuto. Si se corta, dentro de las 24 horas sigue la misma copia y no repite lo que ya contestó.
  - **«para probar.txt»** en la carpeta de un auto: la app lo corre la próxima vez que lo copia y deja `respuestas.txt`. Si algo no es de solo lectura, no corre nada.
  - **Usar la copia:** se abre como una lectura (`CanalRepetido` con una carpeta). No va al Historial. Lo que no se preguntó al copiar se contesta igual con `NO DATA`, porque es lo que entiende el resto de la app, pero queda anotado (`SinEvidencia`, `Elm.NoSeSabe`) y sale como «no se sabe». Antes se confundía con que el auto no contestara: lo marcó una revisión de ChatGPT y tenía razón. Elmulator, que recomendaba, contesta también `NO DATA` a lo que no conoce y pide que los escenarios sean inventados: no se usó.
  - **Dónde queda:** `Documentos\McKay CarScan\Autos virtuales`, una carpeta por auto y adentro una por copia. La primera vez se arman con las lecturas que ya había; los originales no se tocan. Si no es seguro qué auto es, la app pregunta «¿es alguno de estos?» y no arranca sin respuesta.
  - **Reconocer el mismo auto sin guardar su chasis:** una cuenta (HMAC) con una clave que queda solo en esa computadora.
  - **Lo que se comparte** va sin el final del chasis, sin `22F18C`, `1A8C` ni `2128` de la carrocería de Fiat, sin el nombre que puso la persona ni sus notas. No se sube nada a GitHub.
  - **`Holograma.cs`:** la misma imagen del modelo, teñida en el momento. No se guarda ningún archivo nuevo de imagen.
  - **`herramientas/laboratorio`:** hacerle preguntas a una copia desde afuera de la app.
  - **Pruebas (`ci/PruebaCopia.cs`):** una grabación escrita a mano con los cinco casos, la lista de preguntas, copiar cuatro autos de prueba, cortar y seguir, batería baja, comparar, compartir y qué salió por el cable.
  - **La prueba completa pasó en Windows** (`6395804`, 26/12). Entregada en `.zip`; sin mergear ni publicar.
  - **Falta verlo con un auto de verdad:** la copia entera de un tirón. Las tres partes por separado ya anduvieron en el Palio.
- **0.24.1 — El motor en su idioma, también en marcha (rama `diseno-2`):** el dueño quiere copiar lo más que se pueda, y con el motor prendido la 0.24.0 leía solo lo de la norma.
  - `PlanCopia.FaltanEnMarcha`: lo que el motor contestó apagado (`21xx`) se le pregunta dos veces más en marcha, con lo de la norma antes, en el medio y después. Hoy sirve para los Fiat por la línea vieja (`8110F1 sola`). A Peugeot y Citroën no: a esas computadoras se las saluda solo con el motor apagado. Al tablero y a la carrocería de los Fiat, tampoco.
  - **No se mezcla:** para comparar copias y para el dato principal vale lo de apagado (`MismoMomento`). `datos.tsv` tiene una columna nueva, `en_marcha`, con los valores que dio prendido.
  - `CorredorPuente.Cuidar`: en marcha, los 15 segundos entre un control y otro se cuentan desde que se volvió a entrar a la charla. Antes, en la línea vieja, se iba la mitad del tiempo en entrar y salir.
  - **La prueba completa pasó en Windows** (`29d6e97`, 26/12). Entregada en `.zip`; sin mergear ni publicar.
  - **Falta verlo en un auto:** que el motor del Palio conteste esas preguntas en marcha, y cuánto suma (se calculan unos 4 minutos).
  - **Visto en los dos autos el 26 y el 27/12:** la copia entera anduvo de un tirón, 8 minutos el Palio y 3 el 208. El motor del Palio contestó las 147 preguntas en marcha. **Mergeada a `main`** (`a66d263`, #4), sin publicar.
- **0.24.2 — El chat de la app y lo que mostró el 208 (rama `correcciones-0.25`):**
  - **Qué pasó:** el dueño escribió desde la app 43 segundos después de que Claude se despidiera, y no lo leyó nadie. La app no puede despertar a un chat que ya terminó.
  - **Órdenes nuevas:** `leido` (lo que escribió la persona ya se vio) y `cerrar` (la app le pregunta si quiere algo más; si dice que no, cierra sola; si escribe, sale en la respuesta y hay que mandar `cerrar` otra vez). `puente-leeme.txt` y el mensaje para Claude lo piden.
  - **«Leído» no se adivina:** se pone cuando llega un pedido después de haberle entregado el mensaje, o con `leido`. Si la despedida dice «tocá Terminar» (`SeDespide`), avisa en el momento; si no, a los 20 segundos.
  - **208:** fecha en `21FE`, lugares 7 a 9, en hexadecimal (`FechaPsa`), a probar. La caja que no contesta queda como `sincompu`. `2182` y `219A` son números de serie: no salen en lo que se comparte ni en `aprendido/`. Los rangos a `6AD` y `6B5` saltean `2100` a `217F`.
  - **Palio:** `2139` del tablero baja igual que los km (`CuentaTexto`), y `Comparar` avisa de cualquier número de dos bytes que haga lo mismo. Las pistas de `2130` a `2133` del motor salen en `datos.tsv`.
  - **La prueba completa pasó en Windows** (`e255f55`, 27/12). Entregada en `.zip`; sin mergear ni publicar. Falta usar el chat nuevo con un auto de verdad.
- **0.25.0 — Dos botones y el informe entero (rama `simple-0.25`, sale de `correcciones-0.25`):**
  - **Pedido del dueño (27/12):** se perdía con tantas opciones; quiere un botón para revisar y otro para copiar, y el resultado que daría un escáner profesional, todo en un solo lugar. Se miró cómo ordenan el informe Bosch ESI[tronic], Launch, Autel, Snap-on y Carly: todas las computadoras con su estado, fallas con su foto, km comparados y datos del motor. **Sin puntaje** (no lo quiere).
  - **`app/core/Reporte.cs`:** arma el informe por partes (`Computadoras`, `Historia`, `Motor`, `BorradoCorto`, `FaltaMedir`). Lo usan la pantalla (`Show-Informe`), la segunda hoja del PDF (`Informe.Detalle`) y la ficha del auto virtual (`DeCopia`). Lo que no se sabe se dice, no se rellena.
  - **`Start-Todo`:** los dos botones conectan y revisan; con `LuegoCopiar` sigue con la copia. Al terminar se abre el informe.
  - **`Obd.SumarMotor`:** con el motor prendido mide solo lo que cambia y lo suma a la misma `Revision`. Los frenos, el tablero y el airbag, que se leen con el motor apagado, quedan. Si algo se corta, vuelve a lo de antes. Solo manda modos `01`, `03` y `07`.
  - **Al repetir una lectura o una copia,** `CanalRepetido` encuentra desde dónde el motor estaba en marcha (`IrAlMotorPrendido`) y usa lo último que se midió.
  - **Airbag solo (`LeerAirbagSolo`):** motor apagado, auto parado y dirección que no sea «dudoso» en `computadoras.tsv`. En Peugeot, Ford, Renault y Nissan sigue el botón.
  - **Menú:** `NavsMas` son las pantallas guardadas en «Más herramientas». `navCopiar` y `navAutos` comparten `pgAutos` (`Set-ModoAutos`). No se borró ninguna función.
  - **Palio:** al revisar también lee `2139` del tablero (la cuenta que puede ser la del service), siempre como «a probar».
  - **La prueba completa pasó en Windows** (`e392f59`, 27/12). Entregada en `.zip`; sin mergear ni publicar. **Falta verlo en un auto:** «Ya lo arranqué» se probó con autos simulados y con las copias del Palio y el 208.
  - **El simulador (wine) a veces se cierra solo** al elegir en una lista de «Escuchar» (`X Error: BadMatch, RenderCreatePicture`): es del simulador, en Windows no pasa.
- **0.26.0 — Diseño nuevo de Revisar, Autos, Mala fama e Historial (rama `visual-0.26`, sale de `simple-0.25`):**
  - **Pedido del dueño (27/12):** las piezas adentro del auto no se veían bien. Eligió entre muestras: el auto con su foto, tarjetas abajo, una línea prolija hasta el lugar y la pieza grande al costado. **Adentro del auto no va ninguna pieza.** Cuando dice «holograma» es el gris y blanco; el azul queda solo para los autos copiados.
  - **`Repaso.De(Revision)`** arma las tarjetas: siete fijas y otras solo si hay algo para decir. Si los km no coinciden van primero; después, por gravedad. Lo que no se leyó va en gris. `ci/Probar.ps1` lo controla con trece autos.
  - **`Escenario`** es uno solo en los tres momentos (`Show-Escenario`). El alto sale de `Set-AltoEscenario`, para que entre entero en una notebook. Con menos de 860 de ancho el panel va abajo. Para la hoja se arma aparte, sin panel (`Get-ImagenInforme`).
  - **Salieron del menú** Kilómetros, Computadoras y Ficha: sus datos están en `cdKmInforme`, `cdCompuInforme`, `cdFicha` y `spTecnico` («Ver lo técnico», que ahora tiene también «Qué falla, pieza por pieza»).
  - **Se borraron** la prueba de manejo (`Manejo.cs`) y el botón «Leer todo y guardar». `Sesion.LeerCompletaYGuardar` sigue: lo usan las pruebas, y `Obd.LeerCompleta` lo usa «Copiar el auto». Las pruebas de manejo ya guardadas se siguen viendo en el Historial.
  - **Los carteles de ayuda frenaban los relojes:** en .NET 4.8.1 un `ToolTip` dura `Int32.MaxValue` y la cuenta de `DispatcherTimer` se pasa de largo. Si otro reloj está atrasado cuando se abre, se paran todos y la pantalla queda en «Leyendo». Se arregla con `ToolTipService.ShowDuration` en 30 s, antes de armar la ventana. Hay una prueba que lo provoca. **No usar nunca un `DispatcherTimer` con un intervalo enorme.**
  - **Mala fama:** `ImagenDe` usa la foto del mismo modelo con los años más cercanos si no hay de esos años, y `OtrosAnios` lo avisa en la pantalla.
- **0.27.0 — «Preguntarle a Claude» siempre a mano (rama `claude-0.27`, sale de `visual-0.26`):**
  - **Pedido del dueño (27/12):** poder hablar con Claude cuando analiza o escanea, no solo cuando copia un auto. `btnClaude` está en la barra de arriba y abre `gdClaude`, de 372 de ancho. Si a la pantalla le quedan menos de 636, va por arriba (`Set-LugarClaude`).
  - **`app/core/Charla.cs`:** un hilo aparte mira la misma carpeta que «Aprender con Claude», **sin ocupar el adaptador**. Lo que es para la persona (`decir`, `preguntar`, `pedir`) corre sin el auto (`CorredorPuente.SinAuto`). Lo que es para el auto espera el `lock` de la sesión, hasta 90 segundos (`SegundosTurno`).
  - **La app va primero:** todas las tareas pasan por `ExigirAdaptador`, que le pide a la charla que suelte el adaptador (`Cede`). La pregunta de Claude se corta y la respuesta lo dice. Una tarea nueva que use el auto **tiene que llamar a `ExigirAdaptador`**.
  - **Qué se puede preguntar:** lo mismo que antes. Pasa por `GuionPuente` y `CorredorPuente`; la lista de solo lectura no se tocó.
  - **`informe.txt`** (`InformeClaude.De`): lo que ve la persona, los km, la historia, la mala fama y el detalle. Tapa el chasis y la patente. Lo arma la ventana cuando cambia algo (`Update-InformeClaude`).
  - **`atento.txt`:** Claude lo cambia mientras mira. Se compara con la vez anterior, no con la hora. Sin novedades en 90 segundos, la app dice que no está mirando.
  - **Instrucciones para Claude:** `app/datos/charla-leeme.txt` más las órdenes de `puente-leeme.txt`. En la carpeta quedan juntas como `LEEME.txt`.
  - **Una sola a la vez:** «Aprender con Claude» cierra la charla antes de empezar.
  - **Pruebas:** `PruebaPuente.Charla` (turnos, cortes, datos en vivo, desconectar en el medio), la sección «Preguntarle a Claude» de la ventana, y en `ci/Romper.ps1` un Claude que pregunta sin parar mientras se toca cualquier cosa.
- **0.28.1 — Claude siempre en su programa (rama `claude-programa-0.29`, sale de `main`):** `Open-Claude` usa solo `claude://`, nunca `https://`. Sin chat guardado, `claude://claude.ai/new`. `Test-ClaudeInstalado` y `Test-ClaudeAbierto` deciden el aviso (`$script:ClaudeDice`): cerrado, o no está en la computadora.
- **0.28.0 — La «Memoria» (rama `memoria-0.28`, sale de `claude-0.27`):**
  - **Pedido del dueño (27/12):** que quede guardado todo lo que se hace con la app, para mejorarla con cada auto. Pidió también mergearla al terminar.
  - **`app/core/Memoria.cs`:** `Documentos\McKay CarScan\Memoria\<auto>\<fecha>` con `vez.txt`, `informe.txt`, `lectura.txt`, `charla ….txt` y `preguntas al auto\`. `indice.csv` se arma de nuevo con lo que hay en las carpetas: no guarda nada propio.
  - **Cuándo se guarda:** `GuardarMemoria` corre adentro de `GuardarSola`. El informe lo escribe la ventana (`Update-Memoria`), porque se arma en su hilo. La charla la sigue `CharlaEnMemoria`: si se cambia de auto, lo que sigue queda con el otro.
  - **El mismo auto:** por la huella del chasis o de la patente (`AutosCopiados.HuellaDe`, con una clave que queda en la compu). Si primero no se reconoció y después sí, `Ubicar` junta las carpetas. Sin chasis ni patente se juntan por el nombre: pueden ser dos iguales.
  - **Los autos de prueba no se guardan** (`Memoria.IncluirVirtuales` es solo para las pruebas).
  - **Para revisarla:** `app/datos/memoria-leeme.txt`, que queda en la carpeta como `LEEME.txt`. Empezar por las que dicen «al final» y por las marcadas «no era eso». **Los datos de la Memoria no se suben a GitHub.**
  - **Pruebas:** `PruebaPuente.EnMemoria` y la sección «La Memoria» de la ventana.
- **0.29.0 — Lo que el auto dijo, y nada más (rama `lista-0.29`, sale de `claude-programa-0.29`):**
  - **Pedido del dueño (28 y 29/12):** «no quiero suposiciones». Cada auto se lee **una sola vez**: todo se pregunta en esa visita, y nada queda para «la próxima». Salió de comparar lo que contestaron un C3, un 208 y un Palio con lo que la app había dicho.
  - **Regla: sin dato no hay verde.** `Revision.Completo` dice si se midió con el motor en marcha y se leyó todo lo que la app sabe leer. Si no, el resultado bueno va en gris (`Get-NivelResultado`) y el texto dice qué falta. `Repaso.Leyendo` pone «Leído» solo si hubo dato (`CalidadLectura.PonerParte` para frenos y tablero).
  - **La lista propia del motor** (`LectorModulos.LeerMotorPropio`, `CodigoLeido.DeLaMarca`): en Peugeot y Citroën, `17FF00` al `6A8` después del saludo, con el motor apagado. Hay motores que dicen «no» a todo hasta que se los saluda (C3 1.6): un «no» antes del saludo no cuenta. En los Fiat de línea vieja, `1800FF00` después de abrir la charla. Va siempre como «para atender»: no se sabe si está pasando.
  - **`app/datos/psa-piezas.tsv`** (`PiezasPsa.cs`, la arma `herramientas/computadoras/armar_piezas_psa.py`): del número de pieza sale de qué modelos es, si es el 1.6 EC5 y dónde cuenta los arranques. Varios modelos llevan las mismas piezas: sola no alcanza para elegir uno.
  - **El chasis** (`Obd.BuscarChasis`): motor, lo que se pasan las computadoras (`4D2`, `492`, `4B2`, solo escuchando), el motor de otra forma y las demás. `VinDe` dice de dónde salió; el que escribió la persona no se pisa (`VinOtro`).
  - **La red manda sobre el modelo:** el `552` de 5 bytes es de la primera generación y el de 8, de la segunda (`RedPsa.Generacion`). `RelojPsa`: desde cuándo cuenta la carrocería. Falta comprobarlo con un auto donde se sepa el día.
  - **Una sola visita:** `Obd.LeerApagado` (se empezó en marcha), `Sesion.CompletarInforme` (al copiar) y `Juntar.cs`: `Conservar` (dos conexiones del mismo auto) y `DeLaCharla` (lo que midió Claude, con las reglas de siempre: 70 °C, regulando y varias medidas).
  - **Historial por auto** (`HistorialPorAuto`): se juntan solos por el chasis, la patente, o el programa del motor el mismo día. Lo demás se pregunta y queda en `mismo-auto.tsv`, al lado del Historial. No se borra ninguna lectura.
  - **El C3 de prueba** ahora contesta como el de verdad. **`ci/PruebaVisita.cs`** prueba todo lo de arriba y busca frases que no tienen que volver.
- **0.30.0 — De dónde sale cada color y cada número (rama `lista-0.30`, sale de `lista-0.29`):**
  - **Pedido del dueño (29/12):** nada de «estándar de taller»; si se usa un límite, que tenga fuente, y un plazo solo si es de ese modelo.
  - **Regla:** verde o rojo solo si lo dijo el auto; con fuente, amarillo como mucho; sin fuente, el número solo. Nivel nuevo **`dato`**: se midió y la app no opina (blanco, punto lleno). Pesa cero en todos lados.
  - **`Limites` (`Vivo.cs`):** carga 13,7 a 15 V (Hella), batería 12,4 V (VARTA), 9,6 V arrancando (Bosch), mezcla ±10 % (GM, 22-NA-056), 15 calentadas y 322 km (California), 400 minutos (CARB). `AguaCuidado` (118 °C) **no tiene fuente**: es un aviso de cuidado. Cada una está en `fuentes.tsv` y se ve con «¿De dónde sale?».
  - **`Evaluador.NivelDe`:** una falla es roja si es permanente o si está guardada con la luz prendida. Antes lo decidía una lista de palabras del título.
  - **`Revision.BorradoHace`:** con las fallas recién borradas, ni «Sin fallas» ni la luz apagada van en verde.
  - **Km:** `Justo` (100 km) para «coincide»; hasta el margen de antes, `parecidos`. Los km de otro momento (`EsDeAntes`: una falla guardada, la última limpieza de los frenos) no confirman: van en blanco. Los arranques y las horas no tocan el resultado.
  - **Modo 06:** el límite es el del propio motor. Las fallas de encendido se muestran, y van en amarillo solo si hay un código P0300 a P0312 (`Modo06.LoMarco`).
  - **Una falla guardada que además está pendiente** se volvió a ver en el último viaje: no va en «Vistas una sola vez».
  - **Causas de los códigos (`detalle.tsv`):** las escribió este proyecto, en general. La app lo dice en la pantalla y en la ficha.
  - **Correas de «Mala fama»:** el dibujo sale de `herramientas/piezas/capas.py correa`. Plazo solo en el 208 1.2 (manual de Peugeot Argentina) y en los Ford (Ford Argentina). De C3, DS 3, Chevrolet y 208 con correa seca no se encontró.
  - **Pruebas:** `PruebaVisita` (`Color`, `Kms`, `Numeros` y `Fuentes`).
- **0.31.0 — Inicio nuevo, cortar y luces (rama `lista-0.31`, sale de `lista-0.30`):**
  - **Cortar (`Corte`, `Cortado`, en `Canales.cs`):** `Corte.Mirar` es por hilo y lo ponen `Sesion.Conectar` y `Sesion.Revisar`. Los bucles que esperan al adaptador lo miran, y `Elm.ComandoSimple` le manda un espacio para frenarlo. Una lectura cortada no se guarda en ningún lado.
  - **Sin contacto (`Obd.Conectar`):** cuando el adaptador se rinde (unos 7 s) avisa (`FaltaContacto`). No antes: el Palio, con el contacto puesto, tardó 5,2 s en contestar. Después sigue probando hasta `Obd.EsperaContacto` segundos. Es 0 por defecto, para las pruebas; la ventana lo pone en 240. Entre medio se prueba también el protocolo 6 fijo.
  - **Inicio:** `Start-Todo $Copiar $Elegido` (`@('virtual', id)` o `@('registro', archivo)`); sin elegido usa lo que diga «Adaptador». Los cuadros son `Border` adentro de la ventana (`Show-Cuadro`), no `Popup`. `AutosCopiados.DelHistorial` busca la copia de un auto revisado: por el chasis y, si no hay, por el nombre si hay una sola.
  - **Luces (`Repaso.cs`):** la tarjeta `luces` está solo si hay un código que nombra una. **Nunca se dice «no informa» ni «andan todas».** Qué código prende cada una está en `armar_piezas.py` (`LUCES`), uno por uno. Los modelos son `optica`, `farotrasero`, `luzpatente` y `antiniebla` (`piezas3.py`). La carrocería de los Fiat tiene su tabla propia: por eso `Piezas.Familia`. Vista en un auto real, solo la de la patente (B1015, el Palio).
  - **Sin imagen del modelo:** el símbolo de la app (`Imagenes.EsSimbolo`, `herramientas/logo/fondo.py`), sin líneas ni puntos. Se sacaron las seis siluetas.
  - **208 de 2013 a 2019:** la foto es de Carimagery y venía naranja; se pasó a gris con `herramientas/autos/gris.py`.
- **0.32.0 — Cada cuadro habla de lo suyo, y lo que el auto ya decía (rama `lista-0.32`, sale de `lista-0.31`):**
  - `Informe.cs`: `Frenos(rv)` y `DondeFallas(rv)` reemplazan a «Motor y otras» y «Frenos y otras». `Datos.cs`: `BorradoDudoso` (solo pruebas sin terminar) saca el verde y pasa el cuadro del borrado al lado de los km.
  - `Copias.cs`, `AutosCopiados.DelHistorial`: une una copia con un auto del Historial por chasis, por el mismo programa del motor el mismo día, o porque lo dijo la persona. El nombre solo es una duda, y se pregunta (antes alcanzaba).
  - `Llave.cs`: esperar el contacto, exigir el motor apagado y la llave de los autos virtuales. Para probar una llave de verdad: `AutoVirtual.Obedece = $false`.
  - `Escucha.cs`, `AvisosRed`: los avisos de la red de Peugeot y Citroën (PSA-RE) solo si están prendidos, en amarillo y «a probar». Los que se prenden al dar contacto valen solo con el motor en marcha; por eso `SumarMotor` vuelve a escuchar. Una copia o una lectura con la escucha entera la usa en el informe. **Todavía no se vio ninguno prendido en un auto de verdad.**
  - `Modo06.ContraSuLimite` y `Reporte.Sonda`: pruebas 09 y 0A de la sonda (SAE J1979) y las del catalizador, con el límite que trae el auto. Sin opinar y sin decir cuánto le queda.
  - `Reporte.BorradoEn`, `LuzDesde` y `Dibujos.LineaKm`: a qué km se borraron las fallas (km de hoy menos `0131`). Si los km no coinciden, no se dibuja. `Revision.MotorProgramado`: `21FE` en Peugeot y Citroën, `1A99` en Fiat.
  - `Reporte.Corta`, `DeLasFallas` y `YaEsta`: qué se ve de entrada y qué queda en «Ver el detalle» (`spTecnico`). `Show-Seccion` lo abre si lo que se busca está ahí.
  - `Menu.cs`, `RielMenu`: la luz del menú. Respeta si Windows tiene las animaciones apagadas.
  - Pruebas nuevas: `ci/PruebaInforme.cs`.
- **0.32.1:** `spInicioArriba` («Adaptador» y «?») entra al final de los textos en la entrada (`Set-Entrada`). Lo que se sume a Inicio hay que agregarlo ahí, o se ve desde el primer cuadro.
- **0.33.0 — Idiomas por marca y un minuto del motor (rama `lista-0.33`, sale de `lista-0.32`):**
  - **Idiomas:** todo está en `docs/Idiomas-por-marca.md`: el orden por marca, las reglas, qué quedó afuera y cómo reconocerlo. Los que no piden abrir nada van en `Obd.PreguntarModulos`; los otros, solo con `Obd.ProbarIdioma`, que lo dispara el botón «Probar otro idioma» (`spIdioma`). Falta verlos en un auto de verdad.
  - `Elm.Suelta`: manda una trama y frena al adaptador apenas llega algo que hay que confirmar. TP 2.0 da unas 100 milésimas.
  - `DireccionModulo.Idioma`, `ModuloLeido.Idioma` y `Renglon.Marca`: de ahí sale el cartel «Idioma nuevo».
  - El Cruze virtual habla GMLAN, con una falla guardada en los frenos. Los otros idiomas tienen su computadora de mentira en `ci/PruebaIdiomas.cs`; la de TP 2.0 contesta lo mismo que el ABS de un Audi A4 leído con un vLinker FS.
  - `Cinta.cs`: las tramas sueltas (entre `ATCAF0` y `ATCAF1`) no cuentan como preguntas.
  - **Un minuto del motor (`Minuto.cs`):** `010C`, `04`, `05`, `06` y `07` durante 60 segundos. Queda en la lectura en un renglón `# MINUTO:`, y de ahí se vuelve a dibujar. No opina: no hay una fuente que diga cuánto puede moverse cada motor.
- **Hay muy pocas grabaciones públicas completas de un auto.** Las que falten salen del adaptador de Juan, con «Guardar registro».

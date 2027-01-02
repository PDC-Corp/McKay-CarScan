# McKay CarScan — Documento de traspaso

Para quien siga trabajando en la app, sea una persona o Claude. **Dice cómo es la app hoy.** Qué se hizo en cada versión y por qué está en [Historia.md](Historia.md). Se actualiza con cada versión; si algo de acá no coincide con el código, vale el código.

## Qué es

McKay CarScan es una app para Windows 10 y 11 que lee un auto por el enchufe OBD2. La usa alguien que compra y vende usados y no programa. **La idea principal es saber si los km son los reales** y si conviene comprar el auto. Está en español y **solo lee**: no borra fallas ni cambia nada.

- Repositorio: `PDC-Corp/McKay-CarScan`, público, licencia GPL-3.0.
- Adaptador: Vgate vLinker FS USB (STN1170, chip FTDI). Llega a los contactos 6 y 14, 3 y 11, y 7.
- Todavía no hay ninguna versión publicada: se entrega un `.zip`.

## Reglas

**Con el auto**
1. Solo lectura. Nunca se mandan los servicios 04, 05, 08, 11, 14, 27, 28, 2E, 2F, 30, 31, 3B, 3E, 85 ni `10 02`.
2. Abrir una charla con una computadora está permitido solo en estos casos, con el motor apagado y el auto quieto: `81`/`82` a `6A8`, `6A9`, `6AD` y `6B5` de Peugeot y Citroën; `10 81` a `7B0:85` y `7B0:04` de Fiat, si no contestan sin eso; y los idiomas de [Idiomas-por-marca.md](Idiomas-por-marca.md), si la persona toca «Probar otro idioma» o, cuando el auto no contesta nada, «Probar como Volkswagen viejo». Lo que se abre, se cierra.
3. Al airbag nunca se le abre la charla: solo se lo lee, con el motor apagado.
4. No se transmite a 50 kbps en una red que no se confirmó escuchando. No se conecta a camiones.
5. Nunca un barrido. Se le habla solo a una dirección de la tabla, y nunca a un número que el auto usa para otra cosa (`NoTocar.cs`).
6. Cada auto se lee una sola vez: nada puede depender de volver a leerlo.

**Con lo que se muestra**
1. Verde o rojo, solo si lo dijo el auto. Con una fuente que dé el límite, amarillo como mucho. Sin fuente, el número solo.
2. «No se preguntó», «no contestó» y «no lo informa» son cosas distintas, y se dicen distinto. Lo que se vio una sola vez es «a probar».
3. Nada de puntajes, ni de decir cuánto le queda a una pieza.

**Con el proyecto**
1. Todo cambio va en una rama. A `main` y a publicar se pasa solo con una orden clara del dueño. Sin force-push. Las ramas las borra él.
2. El repositorio es público: nada de chasis enteros, patentes, nombres ni números de serie. Las copias de los autos, la Memoria y las fotos de Carimagery (`app/datos/autos-ci/`) no se suben.
3. Código de otros, solo con licencia compatible con GPL-3.0 y con su crédito en `ATRIBUCIONES.txt` y `app/datos/creditos.tsv`. Ahí va solo lo que está adentro de la app: lo que se usó para comparar o probar, no. La última columna dice si depende de las imágenes que tenga esa copia.
4. Al dueño se le escribe corto, en rioplatense y sin palabras técnicas.

## Dónde está cada cosa

| Carpeta | Qué hay |
|---|---|
| `app/McKayCarScan.ps1` | La ventana: qué hace cada botón y cada pantalla (PowerShell 5.1) |
| `app/ui/` | `Ventana.xaml` y `Estilos.xaml`. Los colores son `{{CLAVE}}` y salen de `$Pal` |
| `app/core/` | Todo lo demás, en C# 5 |
| `app/datos/` | Las tablas, en `.tsv`. Cada una dice arriba qué es cada columna |
| `ci/` | Las pruebas. No van en el `.zip` |
| `herramientas/` | Los programas que arman las tablas y los dibujos |
| `lanzador/` | `McKay CarScan.exe`: abre la app sin consola y muestra el error si se cierra |
| `aprendido/` | Lo que se aprendió de cada auto, separado en comprobado y a probar |

### El código (`app/core/`)

**Hablar con el auto**

| Archivo | Qué hace |
|---|---|
| `Canales.cs`, `Buscador.cs` | El puerto USB, Bluetooth o WiFi. Encuentra el adaptador y dice por qué no, si no lo encuentra |
| `Elm.cs` | Los comandos del adaptador y el armado de las respuestas |
| `Obd.cs` | Conectar, leer y armar la `Revision`. El corazón de todo |
| `VwViejos.cs` | Volkswagen, Audi y Seat viejos por el contacto 7, de a un byte |
| `KmDeVida.cs` | Los km que el motor contó en toda su vida, si los ofrece |
| `LasDemas.cs` | La regla única: a quién se le pregunta, en qué orden, qué se prueba si no contesta y qué queda anotado. Se lee junto con `Obd.PreguntarModulos` |
| `Modulos.cs`, `Idiomas.cs`, `PiezasPsa.cs` | Las demás computadoras: a cuál se le pregunta, en qué idioma y qué dice su número de pieza. Hay modelos que las tienen en otros números: los reconoce el chasis |
| `NoTocar.cs` | Los números con los que no se habla en cada marca, y para qué los usa el auto |
| `Escucha.cs` | Lo que se dicen las computadoras entre ellas. No manda nada |
| `Llave.cs`, `Minuto.cs`, `Manejo.cs`, `Arranque.cs` | La llave en contacto, un minuto del motor, prueba de manejo y de batería |
| `AlArrancar.cs` | Cómo estaba el motor al enchufarlo, y el arranque que se graba solo |
| `DeMarca.cs`, `Filtro.cs`, `Enchufe.cs` | Vida del aceite (Ford y Chevrolet nuevos) y km sin corte de batería (Toyota); cada cuánto se limpia el filtro de partículas; el dibujo del enchufe |
| `Registro.cs`, `Cinta.cs` | Graba toda la charla con el adaptador, tapa el chasis y la puede repetir (`CanalRepetido`) |
| `AutoVirtual.cs` | Autos de mentira, para probar sin auto |

**Entender lo que dijo**

| Archivo | Qué hace |
|---|---|
| `Datos.cs` | La base de códigos y el semáforo (`Evaluador`) |
| `CodigosPsa.cs` | Los códigos propios de Peugeot, Citroën y DS: el significado depende de qué computadora lo dio |
| `Kilometros.cs` | Compara los km de cada computadora con el tablero |
| `KmModelos.cs` | Antes de ir a ver un auto: si en ese modelo se van a poder comparar los km |
| `Modelos.cs`, `Imagenes.cs` | Qué auto es, qué motor tiene y qué foto le toca |
| `Vivo.cs`, `Fuentes.cs` | Los límites con su fuente (`Limites`), y de dónde sale cada dato |
| `Pids.cs`, `Modo06.cs`, `Calidad.cs`, `Piezas.cs` | Los datos del motor, sus autochequeos, si la lectura es confiable y qué pieza es |
| `Grupos.cs` | En qué grupo va cada falla y cuántas cosas hay para mirar. También, los nombres de las fallas de Ford |
| `EnVivo.cs` | El resumen de «Datos en vivo» que queda en el informe |
| `Avisos.cs`, `MalaFama.cs` | Llamados de la marca (también para los autos ya revisados), dónde consultarlos y fallas que se repiten en ese modelo |
| `Juntar.cs` | Une lo de varias lecturas del mismo auto |

**Mostrarlo**

| Archivo | Qué hace |
|---|---|
| `Informe.cs` | La hoja y el PDF, el Historial, y `Sesion`, que es lo que llama la ventana |
| `Reporte.cs`, `Repaso.cs`, `Resumen.cs` | El informe por partes, las tarjetas y el color de cada zona |
| `Escenario.cs`, `Vista.cs`, `Dibujos.cs`, `Estudio.cs`, `AutoVivo.cs`, `Holograma.cs`, `Garage.cs`, `Menu.cs`, `Catalogo.cs`, `Muestrario.cs` | Los dibujos y las pantallas |

**Guardarlo**

| Archivo | Qué hace |
|---|---|
| `Lecturas.cs`, `Completa.cs` | Las lecturas en Documentos |
| `Copiar.cs`, `Copias.cs` | Copiar un auto entero y usarlo después como auto virtual |
| `CharlaACopia.cs` | Lo que se le pregunta charlando con Claude se suma a la copia del mismo auto |
| `Memoria.cs`, `Ordenar.cs` | Todo lo que se hizo con cada auto, y ponerlo al día con cada versión |
| `Respaldo.cs` | La copia de seguridad |
| `Charla.cs`, `Puente.cs`, `Pasos.cs`, `DibujoPaso.cs` | «Preguntarle a Claude» y «Aprender con Claude» |

**De la app:** `Actualizador.cs`, `Autorrevision.cs`, `Barra.cs`, `Ventana.cs`, `Qr.cs`.

## Dónde guarda

| Qué | Dónde |
|---|---|
| Lecturas, autos copiados, Memoria y charlas | `Documentos\McKay CarScan\` |
| Historial (con patente y chasis enteros), km, autos confirmados y la clave de las huellas | `%LOCALAPPDATA%\McKayCarScan\` |

- La **Memoria** es la que sirve para mejorar la app: su `LEEME.txt` explica cómo leerla.
- La **huella** dice si dos chasis son el mismo sin guardarlos. Se hace con `huella.key`, que es de cada computadora: por eso la copia de seguridad la lleva.
- El motor en C# se compila la primera vez y queda en `cache\motor-<hash>.dll`.

## Pruebas

Corren en Windows con cada push sin `[skip ci]` y tardan una hora y media. `ci/Probar.ps1` revisa la sintaxis y las tablas, compila, corre las pruebas de C# (`ci/Prueba*.cs`), habla con un emulador de ELM327 independiente, y abre la app de verdad con `-Prueba` para recorrer cada pantalla (`ci/Pantallas.ps1`), apretar botones al azar (`ci/Romper.ps1`) y sacar capturas. Al final arma el `.zip`.

- El `.zip` y las capturas salen también en el registro, en pedazos: `ZIP64:archivo:número:base64` y `CAPTURA64:...`.
- Con `[vistazo]` en el mensaje solo se sacan capturas (`ci/Vistazo.ps1`), en unos 4 minutos.
- Las lecturas de `ci/datos/` son de autos de verdad, con el chasis tapado.

## Reglas técnicas

- **C# 5:** no hay `$"..."`, `?.` ni `=>` en propiedades.
- **`.ps1`, `.cs`, `.xaml`, `LEEME.txt`:** UTF-8 con BOM y CRLF. **`.md` y `NOVEDADES.txt`:** sin BOM. Las pruebas lo miran.
- **PowerShell 5.1:** no pasar listas de C# por un `if` o una tubería, porque las desarma. No usar `$pid`.
- En los comentarios del XAML no puede haber dos guiones seguidos.
- Lo que se sume a Inicio hay que agregarlo a `Set-Entrada`, o se ve antes de que pare la camioneta.
- En cada versión: `app/version.txt`, `NOVEDADES.txt`, un renglón en `Historia.md`, y este documento si cambió cómo es la app.

## Qué falta

**Ver en un auto de verdad:** lo de la 0.43 (que la charla entre sola en la copia), lo de la 0.42 en otro Ford (los km de cada falla, los del tablero y los de las puertas: hasta ahora, una sola Ranger), lo de la 0.41 (los códigos de Peugeot y Citroën, las fallas del ABS de los nuevos, la caja y el aceite del Onix, el filtro de partículas, las horas regulando, la luz del ABS en un Mazda y los tres modelos que se reconocen por el chasis), todo lo de la 0.40 (las computadoras que no son de siempre, la pregunta a todas juntas, los números mezclados, Ford y Mazda por los contactos 3 y 11, Toyota con `13 81`, el código del motor de Volkswagen y las marcas nuevas), los idiomas nuevos (el de los Volkswagen viejos, con cualquier Gol, Fox, Suran o Bora), «Un minuto del motor», el arranque que se graba solo, si venía caliente, la vida del aceite de Ford y los km sin corte de batería de Toyota, cortar mientras busca, poner el contacto tarde y buscar el chasis solo.

**Afuera por ahora:** las demás computadoras de los autos con conexión vieja, salvo Volkswagen, Renault y Fiat: no hay fuente. Los Ford viejos (Fiesta, EcoSport, Ka) por el contacto 7: no está publicado cómo preguntarles. Borrar fallas: no está autorizado.

**Después:** publicar la primera versión.

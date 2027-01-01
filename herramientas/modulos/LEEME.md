# Tablas de computadoras, km y códigos de marca

Seis programas arman las tablas de `app/datos/`. No hace falta correrlos para usar la app: solo si se quieren actualizar.

| Programa | Qué arma | De dónde |
|---|---|---|
| `armar_modulos.py <carpeta>` | `computadoras.tsv`, `kilometros.tsv`, `fuentes.tsv` y `ci/datos/obdb-km.tsv` | Los repositorios de OBDb (cada uno en una carpeta `g_<Marca-Modelo>`), `opendbc`, `Caruspex`, `arduino-psa-diag`, `obd2-reader` y `ecudocs` |
| `km_modelos.py <carpeta>` | `km-modelos.tsv`: en qué modelos se pueden comparar los km | Los mismos repositorios de OBDb y `kilometros.tsv`. Se corre después de `armar_modulos.py` |
| `armar_fabricantes.py <Caruspex>` | `fabricantes.tsv`: de qué marca es cada código de chasis | `data/wmi/wmi.csv` de Caruspex, que sale de Wikibooks (CC BY-SA 4.0) |
| `armar_marca.py <Caruspex> <dtc-database>` | `codigos-marca.tsv` | Boletines de las marcas (NHTSA), tomados de Caruspex |
| `armar_origen.py <OBDex> <Caruspex> <dtc-database>` | `codigos-origen.tsv` | Compara OBDex con otras dos listas |
| `armar_codigos_psa.py <PSA-RE>` | `codigos-psa.tsv`: los códigos propios de Peugeot, Citroën y DS, por computadora | Las fichas de cada computadora de PSA-RE. Los textos los escribe `codigos_psa_reglas.py` |

Se corren con `python3 -I` y necesitan `pyyaml`. Cada repositorio se baja con `git clone --depth 1`.

## Reglas para que entre un dato

- **Direcciones:** entran si contestó algún auto real grabado, o si están en la norma. Las que solo figuran en otro programa entran como «dudoso».
- **Kilómetros:** con respuestas de autos reales, o de la norma. Los que salen de un programa, de una base de datos o de un foro entran como «dudoso»: la app los muestra «a probar» y uno de esos solo nunca acusa.
- **`largo`:** `4/8` quiere decir que el número ocupa 4 lugares y que la respuesta tiene que traer 8 en total. Si no los trae, no se usa.
- **Desde qué año:** si el mismo pedido quería decir otra cosa antes, la última columna dice desde qué año vale.
- **Códigos de marca:** tienen que decir lo mismo dos fuentes que no se copien entre sí. Quedan afuera los que cambian según el modelo.
- **Códigos de Peugeot, Citroën y DS:** son de una sola base, y el mismo número cambia según la computadora. Por eso se dice cuál es solo si se reconoció la computadora por su número de pieza, o si dos listas o más lo tienen y todas dicen lo mismo (la marca `*`).
- **Modelos con las computadoras en otros números:** la columna `chasis` dice de qué chasis son. Con `!` adelante, en ese modelo no vale ninguna otra de la marca.
- **Números que no se tocan:** antes de sumar una dirección de tres cifras, mirar que esa marca no la use para otra cosa (`app/core/NoTocar.cs`). Las bases de mensajes lo dicen: PSA-RE y opendbc.
- **Código de la norma:** nivel 3 (lo confirma un documento de una marca o las dos listas), 2 (otra lista dice lo mismo) o 1 (una sola fuente: la app lo marca como dudoso).

Cuando un auto real confirme o desmienta algo, se anota acá y se corrige la tabla.

## Lo que ya se comprobó

- **Nissan Frontier de EE.UU. (2022 en adelante) y Titan:** dan los km de a diez. La Navara y la Frontier de acá, no.
- **Hyundai y Kia `22B002`:** en los últimos seis lugares vienen los km y después las millas.
- **VW, los km de la caja (`223841` y `223887`):** corridos cerca de un 2 % contra el tablero. No se usan.
- **Toyota de 2006 a 2013:** la dirección, los frenos y el tablero se niegan a `19` y a `18`. El programa oficial les pide las fallas con `13 81` y contestan `53`, cuántas, y de a dos. Visto por el autor de OBDScanner en un Pontiac Vibe 2009. **Falta verlo con esta app.**

- **VW `22295A` con 4 lugares** (autos desde 2020): OBDb lee solo los 3 primeros y da 523 km en un A4 2022. El mismo auto da 133.931,8 km por la norma (`01A6`), igual que los 4 lugares juntos.
- **Renault `220207` con 4 lugares:** los números tienen sentido, pero ningún otro dato del mismo auto lo confirma.
- **Peugeot y Citroën hasta cerca de 2017:** el motor (`6A8`), la caja (`6A9`), el ABS (`6AD`) y la dirección (`6B5`) están en la red que sale por 6 y 14 y hablan KWP: `81` para saludar, `21xx`, `17FF00` y `82` para cerrar. No entienden `22xxxx`. Lo dicen PSA-RE (`diag/protocols/KWP-PSA2000.yml` y las fichas del 208, código A9), arduino-psa-diag y PyPSADiag (`kwp_is`), y ElmAllOBD anota haberlas leído en un 208 con un ELM327. **Falta verlo con esta app en un auto.** La carrocería (`752`), el tablero (`75F`) y el airbag (`744`) van por 3 y 8.
- **BMW y MINI:** se les habla con dirección extendida (`6F1:60` quiere decir: por la 6F1, a la computadora 60). `22D10D` y `221700` dan los km; `22558E` puede ser el de la bomba de combustible.
- **Toyota `2128`:** en los de antes de 2010 no son los km.
- **Jeep, RAM y Dodge `22043B`:** la cuenta viene en millas y de a 8,2: por eso el multiplicador es 13,18.
- **Renault `220207`, `220208`, `220209` y `222605`:** km, veces que se los cambiaron con un aparato, si es otra computadora y km que decía antes. Valen en Logan, Sandero, Stepway, Duster, Oroch, Kangoo, Kwid, Captur y Dokker. En Fluence y Mégane III el `220207` es otra cosa.
- **Fiat con motor Bosch (`2103` por la línea K):** en dos autos reales publicados no coincidía con el tablero sin que nadie lo hubiera tocado. Sirve si marca bastante más.
- **`0131` = 65.535:** en Renault, Dacia, Jeep y Honda es común aunque el auto tenga menos km.

# Tablas de computadoras, km y códigos de marca

Tres programas arman las tablas de `app/datos/`. No hace falta correrlos para usar la app: solo si se quieren actualizar.

| Programa | Qué arma | De dónde |
|---|---|---|
| `armar_modulos.py <carpeta>` | `computadoras.tsv`, `kilometros.tsv`, `fuentes.tsv` y `ci/datos/obdb-km.tsv` | Los repositorios de OBDb (cada uno en una carpeta `g_<Marca-Modelo>`), `opendbc`, `Caruspex`, `arduino-psa-diag` y `obd2-reader` |
| `armar_marca.py <Caruspex> <dtc-database>` | `codigos-marca.tsv` | Boletines de las marcas (NHTSA), tomados de Caruspex |
| `armar_origen.py <OBDex> <Caruspex> <dtc-database>` | `codigos-origen.tsv` | Compara OBDex con otras dos listas |

Se corren con `python3 -I` y necesitan `pyyaml`. Cada repositorio se baja con `git clone --depth 1`.

## Reglas para que entre un dato

- **Direcciones:** entran si contestó algún auto real grabado, o si están en la norma. Las que solo figuran en otro programa entran como «dudoso».
- **Kilómetros:** solo con respuestas de autos reales, o de la norma. Nunca de un programa solo.
- **Códigos de marca:** tienen que decir lo mismo dos fuentes que no se copien entre sí. Quedan afuera los que cambian según el modelo.
- **Código de la norma:** nivel 3 (lo confirma un documento de una marca o las dos listas), 2 (otra lista dice lo mismo) o 1 (una sola fuente: la app lo marca como dudoso).

Cuando un auto real confirme o desmienta algo, se anota acá y se corrige la tabla.

## Lo que ya se comprobó

- **VW `22295A` con 4 lugares** (autos desde 2020): OBDb lee solo los 3 primeros y da 523 km en un A4 2022. El mismo auto da 133.931,8 km por la norma (`01A6`), igual que los 4 lugares juntos.
- **Renault `220207` con 4 lugares:** los números tienen sentido, pero ningún otro dato del mismo auto lo confirma.
- **`0131` = 65.535:** en Renault, Dacia, Jeep y Honda es común aunque el auto tenga menos km.

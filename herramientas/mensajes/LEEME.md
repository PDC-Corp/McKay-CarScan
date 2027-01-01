# Lo que las computadoras del auto se mandan solas

`armar_mensajes.py` arma `app/datos/mensajes.tsv`. No hace falta correrlo para usar la app: solo si se quiere actualizar.

```
git clone --depth 1 https://github.com/prototux/PSA-RE <PSA-RE>
git clone --depth 1 https://github.com/commaai/opendbc <opendbc>
python3 -I herramientas/mensajes/armar_mensajes.py <PSA-RE> <opendbc>
```

Necesita `pyyaml`. Los lugares exactos de cada dato se leen de esas bases: en el programa solo se elige cuáles van y cómo se llaman en español. Los de otras marcas están escritos a mano, con su fuente.

## Reglas para que entre un dato

- **Confirmado:** se vio en un auto real, con un valor que se pudo controlar. La columna `visto` dice en cuál.
- **A probar (`dudoso`):** sale de una base de datos y todavía no se vio en un auto real. La app lo muestra con «a probar».
- **Nunca se confirma solo:** los km que pasan por la red son la misma cuenta del tablero. Sirven de referencia para comparar, no como prueba.
- En Peugeot y Citroën, el dato tiene que estar en el mismo lugar en las dos generaciones (2004 y 2010). Si está en una sola, la columna `solo` dice en cuál y en los autos de la otra no se muestra.
- Cada dato vale como confirmado solo en los autos de la generación donde se vio: la del 207 o la del 208 (`RedPsa.Visto`, en `Escucha.cs`). Qué red tiene cada modelo lo anota PSA-RE.
- `largo` es cuántos bytes tiene que tener el mensaje. Si llega más corto que el dato, no se usa.
- Un valor de la columna `nada` no dice nada (por ejemplo, 255 = la computadora no lo sabe).
- **Una luz de falla** entra si la fuente dice qué número es «prendida» y en qué modelos. De las que se miraron quedó una: la del ABS en los Mazda.

## La app solo escucha

No le pregunta nada a la red ni manda nada: usa los modos de escucha del adaptador, que no contestan ni siquiera el acuse de recibo. Nunca se escucha a una velocidad que no sea la del enchufe.

## Lo que ya se comprobó

- **Peugeot 207 de 2008** (captura pública, contactos 6 y 14): 11 mensajes con el largo y los valores esperados.
- **Fiat Punto 188** (captura pública, red del tablero a 50 kbps): los km (`4181000`), la nafta, las puertas y las luces, controlados contra el escáner.
- **Peugeot 208 de 2016** (leído con la app, 25/12/2026): km (`552`, igual al tablero), freno, embrague, puerta del conductor, luces bajas y altas, giro izquierdo, cinturón, motor en marcha, vueltas, temperatura, voltaje y reserva. La luz de falla del `488` y el aire del `488` no eran: se sacaron.
- **Fiat Palio de 2017** (leído con la app, 25/12/2026, contactos 6 y 14 a 50 kbps): tiene el mismo mapa que el Ducato X250 y el Stilo, no el del Punto 188. Km (`603`, igual al tablero), puerta del conductor, luces, giro izquierdo, freno, freno de mano, temperatura, vueltas y voltaje.
- **Km por la red, vistos en autos reales por el enchufe:** Nissan (Leaf y 370Z), Toyota (Camry 2010) y Renault (Mégane III y Fluence). Los de las demás marcas están a probar.
- **Peugeot y Citroën:** en los de la generación del 208 los km van en el `552`. En la captura del 207 no aparecen: falta mirarlo en el C3.

Cuando un auto confirme o desmienta algo, se anota acá y se corrige la tabla. Las lecturas de la app («Copiar el auto») guardan lo que se oyó y lo que la persona le enseñó con «Enseñale a la app».

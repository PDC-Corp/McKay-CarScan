# Laboratorio: estudiar un auto copiado, sin el auto

La app copia un auto en «Autos», «Autos virtuales», y con «Dejárselo a Claude» arma un `.zip` sin el final del chasis, sin los números de serie que la app conoce y sin el nombre que le puso la persona. Con eso se trabaja acá.

**Qué es una copia y qué no.** Es la grabación de lo que el auto contestó. No es lo que cada computadora tiene guardado adentro, ni sirve para descubrir cómo hablarle a una que nunca contestó. Lo que no se preguntó no está, y sale como «no se sabe».

## Qué hay en la copia

- `auto.txt` y, por cada copia, `acta.txt`: fecha, km que marcaba el tablero, nafta, batería y si el motor estaba en marcha.
- `datos.tsv`: cada pregunta, cómo salió, el dato, cuántas veces se preguntó, cuántos valores distintos dio, la hora y el renglón de la lectura de donde sale. En `en_marcha` están los valores que la misma pregunta dio con el motor prendido. La última columna son pistas (textos, fechas, el número del tablero): no son conclusiones.
- `lectura.txt`: la grabación entera. Es la fuente de todo lo demás.

Cómo salió cada pregunta: contestó · dijo que no (con su motivo) · se quedó callada · se quedó callada estando despierta (es como algunas dicen «eso no lo tengo») · falló el adaptador. Si no figura, no se le preguntó.

## Cómo se usa

Compilar con los `.cs` de `app/core` (hace falta .NET Framework 4.8, o mono con las bibliotecas de WPF):

```
laboratorio app/datos "Autos virtuales/Fiat Palio" resumen
laboratorio app/datos "Autos virtuales/Fiat Palio" comparar
laboratorio app/datos "Autos virtuales/Fiat Palio" datos
laboratorio app/datos "Autos virtuales/Fiat Palio" preguntar guion.txt
```

`preguntar` usa las mismas órdenes que «Aprender con Claude» (`app/datos/puente-leeme.txt`) y pasa por el mismo control: solo lectura.

El `.zip` que arma la app no trae `auto.txt`: los datos del auto están en su `LEEME.txt`. Para usar el laboratorio con él, escribir uno con `marca`, `modelo`, `año`, `familia` y `línea`.

## Al terminar

1. Lo que se sabe, se anota en `aprendido/`. Lo que es una idea va como «a probar». No se da por cierto nada que se haya visto una sola vez.
2. Lo que hay que preguntarle al auto va en un archivo `para probar.txt`, en la carpeta de ese auto. La próxima vez que se lo copie, la app lo corre sola y deja `respuestas.txt` en la copia. Si algo no es de solo lectura, no corre nada y lo dice.
3. Una copia entera no se sube a GitHub sin mostrarle antes a su dueño qué lleva: el repo es público.

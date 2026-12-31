# Avisos de terceros

Bisel es una versión propia, hecha para uso personal, a partir del trabajo de otras personas. Este archivo dice qué viene de dónde y bajo qué licencia. Va junto al
programa en cada copia.

El código de Bisel sigue la licencia MIT de [LICENSE](LICENSE), la misma de QNotch. No es un producto de QNotch, V-Notch, Apple, Microsoft ni de ninguna otra marca
que se nombre aquí, y no usa sus logotipos. Los nombres se citan solo para decir de dónde viene cada parte.

## QNotch

- Fuente: <https://github.com/Somafet/qnotch> (versión `c5775b4`)
- Licencia: MIT, Copyright (c) 2026 Soma Somorjai. El texto completo está en [LICENSE](LICENSE).
- Qué se usa: la arquitectura de módulos, el puente nativo con Windows y con otros procesos, los ajustes, los proveedores de datos y el primer cristal. En Bisel son
  nuevos la ventana, el movimiento por resortes, la forma, los materiales, la píldora, la letra, los iconos, el diseño de las vistas, los ajustes y el módulo de
  NectarLink, que habla con su API local. Se quitaron, entre otras partes, las actualizaciones, la analítica, los temas con imágenes y la calculadora.

## V-Notch

- Fuente: <https://github.com/w0otdev/V-Notch> (versión `0e06018`)
- Licencia: Apache License 2.0, Copyright 2026 w0otdev. El texto está en [licenses/Apache-2.0.txt](licenses/Apache-2.0.txt).
- Qué se usa: ideas y proporciones, no archivos. Los dos extremos de la píldora con la carátula y las barras, el rebote suave al pulsar, el volumen que ocupa la píldora,
  la mezcla de contenido borroso y nítido al abrir y el tramado contra las bandas de color.

## Cristal

El cálculo de la lente y de la luz del borde en `src/Bisel/Theme/Liquid/LiquidGlass.hlsl` está adaptado, a través de QNotch, de:

- LiquidGlassWinUI, <https://github.com/luckyelysia/LiquidGlassWinUI>. MIT, Copyright (c) 2026 luckyelysia
- liquid-glass-studio, <https://github.com/iyinchao/liquid-glass-studio>. MIT, Copyright (c) 2024 Charles Yin

De BubuOS, <https://github.com/Hellomyfriend19/BubuOS> (versión `e6888f8`), MIT, Copyright (c) 2026 hellomyfriend19, vienen ideas de su `shader/glass.hlsl`: la unión suave
de las piezas, el borde que mira hacia el eje del vidrio, el perfil ligero y los nombres de los ajustes. Su licencia MIT cubre solo `shader/`, `examples/`, `tools/` y parte
de `docs/`. De su aplicación, su instalador, su vídeo y sus imágenes no se usa nada.

## Letra e iconos

- Inter, <https://rsms.me/inter/>. SIL Open Font License 1.1, Copyright 2016 The Inter Project Authors. El texto está en
  [licenses/Inter-OFL-1.1.txt](licenses/Inter-OFL-1.1.txt). Aquí va recortada al alfabeto latino y sin ajuste a la rejilla de píxeles.
- Material Symbols Rounded, <https://github.com/google/material-design-icons>. Apache License 2.0, Copyright Google LLC. El texto está en
  [licenses/Apache-2.0.txt](licenses/Apache-2.0.txt). Aquí va un subconjunto modificado: otro grosor fijo, otra altura y otros códigos.
- Símbolos del tiempo de Yr, <https://github.com/metno/weathericons>. MIT, Copyright (c) 2015-2017 Yr.

El icono de Bisel es propio y lo dibuja `tools/make-icon.py`.

## Datos

El pronóstico viene de [Yr](https://www.yr.no), hecho por el Instituto Meteorológico de Noruega y NRK, con licencia CC BY 4.0.

## Bibliotecas

- .NET y WPF, <https://github.com/dotnet>. MIT, Copyright (c) .NET Foundation and Contributors
- CommunityToolkit.Mvvm, <https://github.com/CommunityToolkit/dotnet>. MIT, Copyright (c) .NET Foundation and Contributors

## Licencia MIT

Este es el texto que vale para cada obra marcada arriba como MIT, con su propia línea de copyright:

```
Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
```

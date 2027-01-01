# El vidrio de Bisel

Cómo está hecho, qué se puede ajustar y cómo comprobarlo.

## Las piezas

| Archivo (`src/Bisel/`) | Qué hace |
| --- | --- |
| `Theme/Liquid/LiquidGlass.hlsl` | El shader. Secciones: 1 forma (SDF y unión suave), 2 refracción, 3 dispersión, 4 luz. |
| `Theme/Liquid/LiquidOptics.cs` | Las primitivas y el *constant buffer*: hasta 8, cada una con centro, mitades, radio, alcance de la unión y lente. |
| `Theme/Liquid/LiquidField.cs` | El mismo campo de distancias en la CPU, para dibujar el cuello en tinta negra y para las pruebas. |
| `Theme/Liquid/LiquidRenderer.cs` | Las pasadas: copia, comparación, desenfoque y vidrio. |
| `Theme/Liquid/LiquidGlass.cs` | El hilo que decide cuándo se dibuja. Duerme mientras nada cambia. |
| `Theme/Liquid/ScreenCapture.cs` | La captura de la pantalla, sin las ventanas del notch. |
| `Theme/Liquid/LiquidCode.cs`, `GlassConfig.cs` | La recarga en caliente del shader y de `config.json`. |
| `Theme/Liquid/GlassRelief.cs` | Las tarjetas en relieve. Hoy, solo la de NectarLink. |
| `Shell/NotchWindow.Liquid.cs` | Une todo con la ventana: material, primitivas y pausa. |

El notch, la gota que sale a su lado y la tarjeta de NectarLink son primitivas de una sola lámina. El notch y la gota se funden con una unión suave: la gota sale unida
por un cuello que se estira y se suelta. La tarjeta de NectarLink dobla el vidrio a su alrededor: del todo con el teléfono conectado, un poco sin conexión y nada si no hay
teléfono.

## Ajustes en vivo

Ajustes, Apariencia, Ajuste fino abre `%APPDATA%\Bisel\glass\config.json`. Cada vez que se guarda, el notch cambia sin reiniciarse.

| Clave | Rango | Qué cambia |
| --- | --- | --- |
| `refraction` | 0 a 1.5 | Cuánto dobla el borde lo que hay detrás. |
| `edge` | 4 a 60 | El ancho del borde curvo. |
| `blur` | 0 a 24 | El desenfoque del centro. |
| `colorSplit` | 0 a 0.3 | La separación de colores en el borde, el efecto prisma. |
| `tint` | 0 a 100, o `null` | Claro u oscuro. Con `null` vale el de Ajustes. |
| `cornerRadius` | 12 a 64, o `null` | Las esquinas del panel abierto. |
| `eco` | `true`, `false` o `null` | El perfil ligero: copia a la mitad, 4 muestras en lugar de 12 y 30 cuadros por segundo como máximo. |

Un valor fuera de rango se ajusta al límite. Con un error de escritura sigue la última versión buena, y Ajustes dice qué línea está mal.

Para cambiar el shader, copia `LiquidGlass.hlsl` a esa misma carpeta y edítalo. Se compila aparte y entra solo si no tiene errores. Al borrar la copia vuelve el incluido.

## Cuándo trabaja la gráfica

- Con el notch cerrado y negro no hay captura ni dibujo.
- Con vidrio, Windows avisa de cada cambio en la pantalla. Si el cambio no toca lo que hay detrás del notch, no se compara ni se dibuja nada. Si lo toca, se compara, y solo se
  dibuja si cambió de verdad.
- El estado de NectarLink dibuja una transición corta cuando cambia, y nada entre cambios.
- Con una aplicación a pantalla completa en la pantalla del notch, la captura termina y se libera la memoria gráfica. Vale para juegos en modo exclusivo y para ventanas sin
  bordes, con el modo juego encendido o apagado.

## Lista de verificación

Las pruebas están en `tests/Bisel.Tests` y se ejecutan con `.\build.ps1 -Check`. La columna «Aquí» es lo comprobado al hacerlo, con el shader real y el compilador de
Microsoft, pero en Wine y con Direct3D por software. La última columna es lo que solo se puede ver en Windows.

| Punto | Aquí | En tu laptop |
| --- | --- | --- |
| Está desde el arranque | ✔ Con «Vidrio» elegido, aparece solo al mostrarse el notch (`StartChecks.FromTheStart`). Si falla, lo intenta otra vez a los 3, 15 y 60 segundos (`StartChecks.AskedAgain`). Si Windows entrega una imagen negra sin dar error, Bisel lo nota a los 2, 10 o 40 segundos y empieza de nuevo (`StartChecks.Blind`). | Reinicia sin tocar nada. En `%APPDATA%\Bisel\logs\bisel.log` aparece «Liquid glass on» tras «Started in», y luego «Liquid glass looked at: fine». |
| Sin bucle de realimentación | ✔ Una imagen que solo muestra el propio vidrio no pide otra (`LoopChecks.Feedback`). | Las pruebas miran además `WDA_EXCLUDEFROMCAPTURE`. A la vista: con el panel de vidrio abierto y quieto no deben aparecer bordes repetidos hacia dentro. |
| Los clics pasan por las zonas vacías | ✔ La ventana del vidrio responde «transparente» y nunca toma el foco. Wine no puede comprobar el clic completo. | Las pruebas hacen la comprobación completa. A la vista: pulsa una pestaña del navegador justo al lado del notch. |
| Memoria estable tras 100 recargas | ✔ 31 objetos en la gráfica antes y después de 100 recargas (`ShaderChecks.Reloads`). ✘ La memoria del proceso creció unos 45 MB en Wine. También crece al crear una y otra vez el mismo shader, sin nada vivo de mi lado, así que apunta a su Direct3D por software. | Las pruebas exigen menos de 8 MB. Es el dato que falta confirmar. |
| Pantalla completa | ✔ La captura termina y no se dibuja nada hasta que acaba (`LoopChecks.Pause`); la detección distingue exclusiva, sin bordes, maximizada y otra pantalla. | Abre un juego o un vídeo a pantalla completa. En `%APPDATA%\Bisel\logs\bisel.log` aparece «Liquid glass rests», y «may go on» al salir. |
| Solo se dibuja si algo cambia | ✔ Quieto: 0 dibujos. Un cambio detrás: 1. Un cambio en otra parte: 0. | `Bisel.exe debug state` da `glass.pictures`; con todo quieto no sube (hay que abrir Bisel con `--debug-control`). |
| Límite de cuadros | ✔ 60 por segundo; 30 con `eco`. | El uso de la gráfica integrada solo se puede medir ahí: Administrador de tareas, columna GPU. |
| El texto se lee | ✔ Al menos 4.5:1 sobre blanco, negro, ruido y colores fuertes, en oscuro y en claro. | |
| Un shader o una configuración con errores | ✔ Sigue lo último que funcionaba y se dice qué está mal. | |

## Pendiente

- `TODO(nectarlink)`: mostrar en la gota el avance de una transferencia. La API local de NectarLink envía archivos (`POST /v1/send`) y lista los ya terminados
  (`GET /v1/timeline`), pero no dice cómo va uno en curso.
- `TODO(nectarlink)`: las notificaciones del teléfono directamente de la API. Existe `GET /v1/notifications`, pero solo con «Notificaciones y mensajes» encendido en NectarLink.
  Hoy la pestaña Notificaciones las lee de Windows, donde NectarLink ya las muestra.

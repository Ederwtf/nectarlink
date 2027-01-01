# Bisel

Un notch para Windows, hecho para uso personal. Vive en el borde superior de la pantalla: cerrado es negro como el marco, y al abrirse se funde en vidrio.

Está hecho sobre la arquitectura de [QNotch](https://github.com/Somafet/qnotch) y toma ideas visuales de [V-Notch](https://github.com/w0otdev/V-Notch) y del shader de
[BubuOS](https://github.com/Hellomyfriend19/BubuOS). Qué viene de dónde y con qué licencia está en [NOTICE.md](NOTICE.md).

## Qué hace

| | |
| --- | --- |
| Música | Carátula, barras que siguen el sonido y controles, también de lo que suena en el teléfono. |
| Teléfono | Con NectarLink: batería, si está conectado, hacerlo sonar, mandarle el portapapeles, archivos o un texto. |
| Soltar archivos | Arrastra algo al notch y elige: el teléfono o la bandeja. |
| Y además | Tiempo, temporizador, portapapeles, notificaciones, volumen, auriculares, sistema, nota, terminal, agentes de código y apps de IA. |

Inicio cabe entero, sin desplazarse: música, teléfono, tiempo y sistema. Todo lo demás tiene su propia pestaña arriba, y el título de una tarjeta abre la suya. Con el
cursor sobre un icono, el encabezado dice qué es. En Ajustes, Funciones eliges qué tarjetas van en Inicio, qué pestañas se ven y qué funciones se apagan; una función
apagada no se carga. Con el lápiz se cambia el orden.

## Instalar

En PowerShell, dentro de esta carpeta:

```powershell
.\build.ps1 -Run
```

Instala el SDK de .NET 10 si falta, compila y abre Bisel desde `dist\Bisel`. Para que abra con Windows: Ajustes, General, Iniciar con Windows.
Lo hace con una tarea programada tuya, sin administrador, para no esperar a que Windows abra antes los demás programas de inicio; por eso no sale en esa lista del
Administrador de tareas. Si Windows no acepta la tarea, usa la lista de siempre.

Si PowerShell no deja ejecutar el archivo:

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1 -Run
```

## Conectar el teléfono

En NectarLink, activa Ajustes, Conexión, API de automatización local. Bisel lo encuentra solo. La API solo escucha dentro de esta computadora y cada app demuestra
que puede leer un archivo de tu usuario antes de usarla.

## El vidrio

[docs/vidrio.md](docs/vidrio.md) explica cómo está hecho, cómo ajustarlo en vivo con `config.json` y la lista de verificación.

## Pruebas

```powershell
.\build.ps1 -Check
```

## Privacidad

Bisel no tiene cuentas, analítica ni actualizaciones automáticas. Sale a internet solo para el pronóstico del tiempo de yr.no, para los límites de tu plan si activas el
uso de Claude Code, y para las respuestas que mandes desde un aviso. Los datos están en `%APPDATA%\Bisel`.

## Carpetas

- `src/Bisel/Core`: ajustes, resortes, textos, puente con Windows.
- `src/Bisel/Shell`: la ventana del notch, su forma, su movimiento, Ajustes.
- `src/Bisel/Theme`: colores, controles y el vidrio.
- `src/Bisel/Modules`: una carpeta por función.
- `locales`: textos en español e inglés.
- `tests`: las pruebas.

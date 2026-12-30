# Soundboard

Mezcla tu micrófono con sonidos MP3 o WAV y lo envía a VB-CABLE para usarlo en Discord o en el
chat de voz de un juego. Tú oyes solo los sonidos en tus auriculares.

## Instalar

1. Ejecuta `DavidIriondo.Soundboard-win-Setup.exe`. No pide permisos de administrador ni instalar .NET.
   Como aún no está firmado, Windows puede mostrar un aviso: **Más información → Ejecutar de todas formas**.
2. Instala [VB-CABLE](https://vb-audio.com/Cable/), de VB-Audio, y reinicia el PC.
3. En Discord o en el juego, elige **CABLE Output** como micrófono y quita la supresión de ruido.

La **Guía de uso** de la aplicación explica el resto.

| Qué | Dónde | Al desinstalar |
| --- | --- | --- |
| Programa | `%LOCALAPPDATA%\DavidIriondo.Soundboard` | Se borra |
| Sonidos | `Música\Soundboard`, o la carpeta que elijas | Se quedan |
| Ajustes | `%APPDATA%\Soundboard` | Se quedan |

Se desinstala desde **Configuración → Aplicaciones → Aplicaciones instaladas**. VB-CABLE se desinstala aparte.

## Desarrollo

Requisitos: Windows y el SDK de .NET 10.

```powershell
dotnet run -c Release --project src/Soundboard.App
```

Con `-- --data <carpeta>` usa otra configuración, útil para hacer pruebas. También hay una versión de
consola con opciones de diagnóstico: `dotnet run -c Release --project src/Soundboard.Cli -- --help`.

### Publicar una versión

1. Cambia `Version` en `Directory.Build.props`. Cada instalador necesita un número mayor que el anterior.
2. Genera el instalador, que queda en `publish/installer`:

   ```powershell
   powershell -ExecutionPolicy Bypass -File tools/build-installer.ps1
   ```

3. Crea una *release* en GitHub con la etiqueta `v` y el número, y sube **todos** los archivos de esa carpeta
   que sean de esa versión, además de `releases.win.json`, `assets.win.json` y `RELEASES`.

La aplicación instalada busca versiones nuevas en GitHub Releases al abrirse. Solo las encuentra si el
repositorio es público. El icono sale de `src/Soundboard.App/Assets/Soundboard.ico`, si existe.

## Estructura

| Proyecto | Contenido |
| --- | --- |
| `Soundboard.Core` | Motor: mezcla, volúmenes y deriva de reloj. No depende de Windows ni de NAudio |
| `Soundboard.Windows` | `IAudioOutput` e `IAudioInput` con WASAPI, lista de dispositivos y lectura de archivos |
| `Soundboard.App` | Interfaz WPF, en español e inglés |
| `Soundboard.Cli` | Consola |
| `tests/` | Tests; los del motor simulan 30 minutos |

## Deriva de reloj

El cable marca el ritmo. El micro escribe en `DriftCompensatedBuffer`, que mide cuánto audio
hay en espera y ajusta la velocidad de lectura en partes por millón para mantenerla constante
(40 ms por defecto). Cada salida lee el sonido con su propio cursor, así que los auriculares
no influyen en el cable.

## Comprobaciones

```powershell
dotnet test -c Release
```

Prueba real de 30 minutos, en silencio, con tus dispositivos:

```powershell
dotnet run -c Release --project src/Soundboard.Cli -- --diagnostic 30
```

## Límites actuales

- Suena un solo sonido a la vez, de 10 minutos como máximo.

## Licencia

[MIT](LICENSE). Las librerías incluidas están en [THIRD-PARTY-NOTICES.txt](THIRD-PARTY-NOTICES.txt).

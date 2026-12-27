# Soundboard

Mezcla tu micrófono con sonidos MP3 o WAV y lo envía a VB-CABLE para usarlo en Discord o en el
chat de voz de un juego. Tú oyes solo los sonidos en tus auriculares.

## Uso

Requisitos: Windows, .NET 10 y [VB-CABLE](https://vb-audio.com/Cable/).

```powershell
dotnet run -c Release --project src/Soundboard.App
```

En Discord o en el juego, el micrófono debe ser **CABLE Output**. La **Guía de uso** de la
aplicación explica el resto, incluido el perfil **Estudio** de Discord.

Los ajustes se guardan en `%APPDATA%\Soundboard`. Con `-- --datos <carpeta>` se usa otra carpeta,
útil para hacer pruebas.

También hay una versión de consola, con opciones de diagnóstico (`--ayuda`):

```powershell
dotnet run -c Release --project src/Soundboard.Cli
```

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
dotnet run -c Release --project src/Soundboard.Cli -- --diagnostico 30
```

## Límites actuales

- Suena un solo sonido a la vez, de 10 minutos como máximo.

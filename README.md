# Soundboard

Mezcla tu micrófono con sonidos MP3 o WAV y lo envía a VB-CABLE para usarlo en Discord.
Tú oyes solo los sonidos en tus auriculares. Fase 1: aplicación de consola.

## Uso

Requisitos: Windows, .NET 10 y [VB-CABLE](https://vb-audio.com/Cable/).

```powershell
dotnet run -c Release --project src/Soundboard.Cli
```

`--ayuda` muestra las opciones para no elegir los dispositivos cada vez.

En Discord, el dispositivo de entrada debe ser **CABLE Output**.

En **Ajustes → Voz y vídeo → Perfil de entrada**, elige **Estudio**. Con los otros perfiles,
Discord puede transmitir solo cuando detecta voz, y los sonidos se oyen a trozos o no se oyen.
Si usas «Personalizado», desactiva la sensibilidad automática (y baja el umbral al mínimo),
la actividad de voz avanzada, la supresión de ruido, la cancelación de eco y el control de ganancia.

## Estructura

| Proyecto | Contenido |
| --- | --- |
| `Soundboard.Core` | Motor: mezcla, volúmenes y deriva de reloj. No depende de Windows ni de NAudio |
| `Soundboard.Windows` | `IAudioOutput` e `IAudioInput` con WASAPI, lista de dispositivos y lectura de archivos |
| `Soundboard.Cli` | Consola |
| `Soundboard.Core.Tests` | Tests, con simulaciones de 30 minutos |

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

- Si se desconecta un dispositivo, hay que volver a abrir la aplicación.
- Suena un solo sonido a la vez, de 10 minutos como máximo.

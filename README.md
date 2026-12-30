<p align="center"><img src="docs/design/logo.png" width="180" alt="Un robot blanco con cascos y un cable de audio en la mano"></p>

# Soundboard

Pon risas, aplausos o tu canción favorita en medio de una conversación. Soundboard junta tu voz con tus sonidos
para que tus amigos lo oigan todo en Discord o en el chat de voz de un juego.

- [Para usuarios](#para-usuarios): descargarlo, instalarlo y usarlo.
- [Para desarrolladores](#para-desarrolladores): cómo está hecho por dentro.

---

# Para usuarios

Necesitas un PC con Windows 11, un micrófono y unos auriculares.

## 1. Descarga e instala Soundboard

1. Entra en la [página de descargas](https://github.com/DavidIriondo/soundboard/releases/latest) y baja
   **`DavidIriondo.Soundboard-win-Setup.exe`**. Los demás archivos no te hacen falta.
2. Ábrelo. Se instala solo y te deja un acceso directo en el escritorio.

> Si Windows muestra un aviso azul, pulsa **Más información** y luego **Ejecutar de todas formas**. Sale porque el
> programa es nuevo y todavía no está firmado.

## 2. Instala el cable virtual

Discord y los juegos solo escuchan **un** micrófono. Para que les lleguen tu voz y tus sonidos a la vez hace falta
un «micrófono de mentira» que los lleve juntos. Eso es VB-CABLE, un programa gratuito de otra empresa, VB-Audio,
que admite donativos.

1. Descárgalo de [vb-audio.com/Cable](https://vb-audio.com/Cable/) y descomprime el archivo.
2. Haz clic derecho en `VBCABLE_Setup_x64.exe`, elige **Ejecutar como administrador** y pulsa **Install Driver**.
3. Reinicia el PC.

## 3. Úsalo

1. Abre Soundboard y añade tus sonidos, en MP3 o WAV.
2. En Discord o en el juego, elige **CABLE Output** como micrófono (o dispositivo de entrada).
3. En ese mismo programa, **desactiva la supresión o cancelación de ruido**. Si no, tomará tus sonidos por ruido y
   los cortará. En Discord basta con elegir el perfil de entrada **Estudio**.
4. Haz clic en un sonido y ¡listo! Deja Soundboard abierto mientras hablas: tu voz también pasa por él.

Puedes dar a cada sonido un atajo de teclado para usarlo sin salir del juego. `Alt+0` para lo que esté sonando.
La **Guía de uso**, dentro del programa, lo explica todo paso a paso.

## ¿Quieres desinstalarlo?

Son **dos programas distintos**, así que hay que quitar los dos:

1. **Soundboard:** en Windows, ve a **Configuración → Aplicaciones → Aplicaciones instaladas**. Tus sonidos se quedan
   en la carpeta `Música\Soundboard`, o en la que eligieras.
2. **VB-CABLE:** vuelve a abrir `VBCABLE_Setup_x64.exe` como administrador, pulsa **Remove Driver** y reinicia el PC.

Antes de quitarlos, vuelve a elegir tu micrófono de siempre en Discord y en tus juegos, o no te oirán.

---

# Para desarrolladores

Aplicación de escritorio para Windows en C# y .NET 10, con WPF para la interfaz, NAudio (WASAPI) para el audio y
Velopack para el instalador y las actualizaciones.

## Cómo funciona

```mermaid
flowchart LR
    mic([Micrófono]) --> input[WasapiInput]
    file([MP3 o WAV]) --> loader[SoundFile]

    subgraph core [Soundboard.Core]
        buffer[DriftCompensatedBuffer]
        player1[ClipPlayer del cable]
        player2[ClipPlayer de los auriculares]
        mixer[CableMixer + Limiter]
        monitor[HeadphonesMixer + Limiter]
        buffer --> mixer
        player1 --> mixer
        player2 --> monitor
    end

    input --> buffer
    loader --> player1
    loader --> player2
    mixer --> out1[WasapiOutput] --> cable([VB-CABLE]) --> chat([Discord o juego])
    monitor --> out2[WasapiOutput] --> phones([Auriculares])
```

Los demás reciben tu voz y los sonidos; tú solo oyes los sonidos.

## Proyectos

```mermaid
flowchart TD
    app[Soundboard.App<br/>interfaz WPF] --> win[Soundboard.Windows<br/>WASAPI y archivos]
    cli[Soundboard.Cli<br/>consola y diagnóstico] --> win
    win --> core[Soundboard.Core<br/>motor de audio]
```

| Proyecto | Contenido |
| --- | --- |
| `Soundboard.Core` | Motor de audio. No depende de Windows ni de NAudio, así que se prueba sin dispositivos |
| `Soundboard.Windows` | Implementa `IAudioInput` e `IAudioOutput` con WASAPI, enumera dispositivos y lee MP3 y WAV |
| `Soundboard.App` | Interfaz en español e inglés, biblioteca, ajustes, atajos globales y actualizaciones |
| `Soundboard.Cli` | Versión de consola, con una prueba de larga duración |
| `tests/` | Un proyecto de tests por cada capa |

### El motor: `Soundboard.Core`

| Componente | Qué hace |
| --- | --- |
| `SoundboardEngine` | Punto de entrada: reproduce, para, ajusta volúmenes y cambia un dispositivo sin parar los demás |
| `IAudioInput`, `IAudioOutput`, `IAudioSource` | Contratos que separan el motor del hardware |
| `ClipPlayer` | Reproduce un sonido y lo convierte a la frecuencia de la salida. Hay uno por salida |
| `DriftCompensatedBuffer` | Une el reloj del micrófono con el del cable |
| `CableMixer`, `HeadphonesMixer` | Mezclan lo que oyen los demás y lo que oyes tú |
| `Limiter`, `SmoothGain` | Evitan que el audio sature y que haya chasquidos al cambiar el volumen |
| `SincKernel` | Interpolación para cambiar de frecuencia sin perder calidad |
| `LateReadDetector` | Cuenta los cortes que el resto del motor no puede ver |

**Deriva de reloj.** El micrófono y el cable dicen ir a la misma velocidad, pero siempre difieren un poco. Sin corregirlo,
el audio acabaría cortándose o retrasándose. El cable marca el ritmo, y `DriftCompensatedBuffer` mide cuánto audio hay en
espera y ajusta la velocidad de lectura en partes por millón para mantenerlo constante (40 ms por defecto). Los
auriculares leen el sonido con su propio cursor, así que no influyen en el cable.

### La interfaz: `Soundboard.App`

Sigue el patrón MVVM, sin librerías externas.

| Carpeta | Contenido |
| --- | --- |
| `Views`, `Controls`, `Themes` | Ventanas, controles propios y temas claro, oscuro y de alto contraste |
| `ViewModels` | Estado y acciones de cada ventana |
| `Services` | `AudioSession` (abre y recupera los dispositivos), `SoundLibrary`, `Hotkeys`, `AppSettings`, `Updates` y `AppPaths` |
| `Localization` | Textos en inglés (`Strings.resx`) y español (`Strings.es.resx`) |

## Compilar y probar

Requisitos: Windows y el SDK de .NET 10. Para usar el audio de verdad, también VB-CABLE.

```powershell
dotnet run -c Release --project src/Soundboard.App
```

```powershell
dotnet test -c Release
```

Con `-- --data <carpeta>`, la aplicación usa otra configuración, útil para no tocar la tuya. Para una prueba real de
30 minutos, en silencio, con tus dispositivos:

```powershell
dotnet run -c Release --project src/Soundboard.Cli -- --diagnostic 30
```

## Publicar una versión

1. Cambia `Version` en `Directory.Build.props`. Cada instalador necesita un número mayor que el anterior.
2. Genera el instalador, que queda en `publish/installer`:

   ```powershell
   powershell -ExecutionPolicy Bypass -File tools/build-installer.ps1
   ```

3. Crea una *release* en GitHub con la etiqueta `v` y el número, y sube **todos** los archivos de esa carpeta
   que sean de esa versión, además de `releases.win.json`, `assets.win.json` y `RELEASES`. No la marques como
   *pre-release*: la aplicación no avisa de esas.

## Dónde guarda las cosas

| Qué | Dónde | Al desinstalar |
| --- | --- | --- |
| Programa | `%LOCALAPPDATA%\DavidIriondo.Soundboard` | Se borra |
| Sonidos | `Música\Soundboard`, o la carpeta elegida | Se quedan |
| Ajustes | `%APPDATA%\Soundboard` | Se quedan |

## Límites actuales

- Suena un solo sonido a la vez, de 10 minutos como máximo.
- Solo se ha probado en Windows 11.

# Licencia

[MIT](LICENSE). Las librerías incluidas están en [THIRD-PARTY-NOTICES.txt](THIRD-PARTY-NOTICES.txt).

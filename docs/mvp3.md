# MVP 3: primera beta

Lista viva de lo que entra en la primera versión que podrán instalar otras personas.

## Confirmado

### Atajos de teclado
- [x] Reproducir y parar un sonido con un atajo, sin salir del juego
- [x] Asignar, cambiar y quitar el atajo desde el menú de cada sonido
- [x] Cinco propuestos, de `Alt+1` a `Alt+5`, o cualquier otra combinación
- [x] Avisar si el atajo ya está en uso, en la app o en otro programa
- [x] No aceptar los que impidan escribir o usar Windows. Por eso no se proponen los de `Ctrl+Alt`,
      que en el teclado español equivale a `AltGr`: `Ctrl+Alt+2` dejaría sin escribir `@`
- [x] `Alt+0` para el sonido que esté sonando
- [x] Probarlo dentro de un juego

### Tema
- [x] Elegirlo en Ajustes: igual que Windows, claro u oscuro

### Instalador (lo último)
- [x] Instalar sin permisos de administrador y sin tener que instalar .NET aparte
- [x] **Crear una carpeta por defecto**: la biblioteca en `Música\Soundboard` y los ajustes en `%APPDATA%\Soundboard`
- [x] Actualizar o desinstalar no borra la biblioteca
- [x] Herramienta: Velopack, con `tools/crear-instalador.ps1`
- [x] Avisar de versiones nuevas dentro de la app y actualizar con un clic
- [ ] Icono, cuando esté el logo

Decisiones:
- **Tamaño:** 69 MB el instalador, con .NET incluido.
- **VB-CABLE:** no se incluye. Su licencia permite distribuirlo si se cita su origen y se mantiene
  como donationware, pero es un driver: pide administrador y reiniciar. La app ya lo detecta y enlaza la descarga.
- **Firma:** la de Microsoft para particulares solo está en EE. UU. y Canadá. SignPath Foundation firma gratis
  proyectos de código abierto, con licencia aprobada por la OSI. Sin firma, Windows muestra un aviso al instalar.

### Distribución
- [ ] Publicar el instalador en GitHub Releases
- [ ] Decidir si el repositorio pasa a ser público: hasta entonces nadie más puede descargar ni recibir versiones nuevas

### Documentación
- [ ] README para quien instala: qué hace, requisitos, instalación, VB-CABLE y capturas
- [x] Documentación para desarrollar: compilar, probar y publicar una versión
- [x] Guía de uso actualizada con los atajos y la supresión de ruido de los juegos

## Propuesto, sin decidir
- [ ] Atajo para silenciar tu voz
- [ ] Registro de errores en un archivo, y un mensaje claro si la app se cierra por un fallo
- [ ] Icono propio
- [x] Número de versión visible en Ajustes
- [ ] Notas de cada versión
- [ ] Licencia del repositorio y avisos de las librerías usadas
- [ ] Decidir qué hacer con el aviso de Windows para programas sin firmar
- [ ] Dejar la app en la bandeja del sistema al minimizar
- [ ] Probar la instalación en otro PC, sin .NET ni VB-CABLE
- [ ] Terminar las pruebas pendientes del MVP 2: desconectar unos cascos de verdad y una sesión larga en Discord
- [ ] Dónde se informa de los fallos (por ejemplo, GitHub Issues)

## Ideas sin versión
- «Audio abierto»: enviar también por el cable lo que suena en otra aplicación. Solo curiosidad por ahora.

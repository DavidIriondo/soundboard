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
- [ ] Instalar sin permisos de administrador y sin tener que instalar .NET aparte
- [ ] **Crear una carpeta por defecto** para la configuración y la biblioteca, en la zona del usuario
      (no en `Archivos de programa`). Las rutas ya están en un solo sitio: `AppPaths`
- [ ] Actualizar o desinstalar no borra la biblioteca
- [ ] Decidir la herramienta

Propuesta, sin decidir:
- **Herramienta:** Velopack. Instala en la zona del usuario, sin administrador, y actualiza desde GitHub Releases.
- **Tamaño medido** con .NET incluido: unos 60 MB de descarga y 143 MB instalada.
- **Programa:** `%LOCALAPPDATA%`, en una carpeta que se borra al desinstalar. Nada del usuario puede ir ahí.
- **Configuración:** `%APPDATA%\Soundboard`, como ahora. **Biblioteca:** `Música\Soundboard`.
- **VB-CABLE:** no incluirlo al principio. Su licencia permite distribuirlo si se cita su origen y se mantiene
  como donationware, pero es un driver: pide administrador y reiniciar. La app ya lo detecta y enlaza la descarga.
- **Firma:** la de Microsoft para particulares solo está en EE. UU. y Canadá. SignPath Foundation firma gratis
  proyectos de código abierto, con licencia aprobada por la OSI. Sin firma, Windows muestra un aviso al instalar.
- **Icono:** un `.ico` con varios tamaños, a partir del logo en SVG o PNG de 1024 × 1024.

### Distribución
- [ ] Publicar el instalador en GitHub Releases
- [ ] Decidir cómo se distribuye y cómo se avisa de versiones nuevas

### Documentación
- [ ] README para quien instala: qué hace, requisitos, instalación, VB-CABLE y capturas
- [ ] Documentación para desarrollar: compilar, probar y publicar una versión
- [x] Guía de uso actualizada con los atajos y la supresión de ruido de los juegos

## Propuesto, sin decidir
- [ ] Atajo para silenciar tu voz
- [ ] Registro de errores en un archivo, y un mensaje claro si la app se cierra por un fallo
- [ ] Icono propio
- [ ] Número de versión visible, y notas de cada versión
- [ ] Licencia del repositorio y avisos de las librerías usadas
- [ ] Decidir qué hacer con el aviso de Windows para programas sin firmar
- [ ] Dejar la app en la bandeja del sistema al minimizar
- [ ] Probar la instalación en otro PC, sin .NET ni VB-CABLE
- [ ] Terminar las pruebas pendientes del MVP 2: desconectar unos cascos de verdad y una sesión larga en Discord
- [ ] Dónde se informa de los fallos (por ejemplo, GitHub Issues)

## Ideas sin versión
- «Audio abierto»: enviar también por el cable lo que suena en otra aplicación. Solo curiosidad por ahora.

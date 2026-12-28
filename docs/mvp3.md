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
- [ ] Probarlo con juegos en ventana y a pantalla completa

### Tema
- [x] Elegirlo en Ajustes: igual que Windows, claro u oscuro

### Instalador (lo último)
- [ ] Instalar sin permisos de administrador y sin tener que instalar .NET aparte
- [ ] **Crear una carpeta por defecto** para la configuración y la biblioteca, en la zona del usuario
      (no en `Archivos de programa`). Las rutas ya están en un solo sitio: `AppPaths`
- [ ] Actualizar o desinstalar no borra la biblioteca
- [ ] Decidir la herramienta

### Distribución
- [ ] Publicar el instalador en GitHub Releases
- [ ] Decidir cómo se distribuye y cómo se avisa de versiones nuevas

### Documentación
- [ ] README para quien instala: qué hace, requisitos, instalación, VB-CABLE y capturas
- [ ] Documentación para desarrollar: compilar, probar y publicar una versión
- [x] Guía de uso actualizada con los atajos y la supresión de ruido de los juegos

## Propuesto, sin decidir
- [ ] Atajos para parar el sonido y silenciar tu voz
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

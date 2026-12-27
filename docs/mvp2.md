# MVP 2: interfaz gráfica

Lista viva de lo que entra en esta versión. El diseño está en [diseno/interfaz.html](diseno/interfaz.html).

La fase 1 (consola, mezcla hacia VB-CABLE y control de la deriva de reloj) ya está terminada.

## Funciones

### Favoritos y Biblioteca
- [x] Elegir la carpeta que se usa como biblioteca
- [x] Sección **Favoritos**, arriba, con los sonidos marcados con la estrella
- [x] Sección **Biblioteca** con todos los sonidos, incluidos los favoritos
- [x] Marcar y desmarcar favoritos, y recordarlos al cerrar
- [x] Actualizar la lista cuando cambian los archivos de la carpeta
- [x] Buscar por nombre en las dos secciones (`Ctrl+F`)

### Reproducir
- [x] Reproducir con un clic y parar con otro clic, con el botón Parar o con `Esc`
- [x] Ver qué suena, el tiempo y el progreso

### Añadir sonidos
- [x] Elegir uno o varios MP3 o WAV y **copiarlos** a la biblioteca, sin mover los originales
- [x] Si el nombre ya existe, guardar la copia como «nombre (2)» sin sobrescribir
- [x] Avisar de los archivos que no se puedan leer

### Eliminar sonidos
- [x] Eliminar desde el menú de cada sonido, con confirmación
- [x] Mover el archivo a la Papelera de reciclaje, para poder recuperarlo
- [x] Si está sonando, pararlo antes; si es favorito, quitarlo de Favoritos

### Recortar
- [x] Abrirlo desde el menú de cada sonido
- [x] Elegir inicio y fin con dos tiradores o escribiendo el tiempo, con décimas de segundo
- [x] Escuchar el tramo solo en tus auriculares
- [x] Guardarlo como WAV en la biblioteca, sin tocar el original ni sobrescribir otro sonido

### Volúmenes
- [x] Tres volúmenes: tu voz, sonidos para los demás y sonidos para ti
- [x] Dejar claro que el volumen para los demás no cambia lo que oyes tú
- [x] Marca en el 100 % y doble clic para volver a él
- [x] Silenciar tu voz sin perder su volumen
- [x] Indicador de la señal que se envía al cable

### Ajustes (solo ajustes)
- [x] Elegir micrófono, auriculares, carpeta y protección contra cortes
- [x] Cable virtual en **Ajustes avanzados** (plegado), con una explicación; se detecta solo, también si se reinstala
- [x] Explicar bajo «Protección contra cortes» qué hace y cuándo cambiarla
- [x] Recordar los ajustes y los volúmenes al cerrar
- [x] Tema claro u oscuro, según Windows

### Idioma
- [x] Español e inglés en toda la interfaz, incluidos la Guía de uso, los avisos y los errores
- [x] Elegirlo en Ajustes: igual que Windows, español o English
- [x] Si Windows está en otro idioma, usar inglés
- [x] Cambiarlo al momento, sin reiniciar ni cortar el audio
- [x] Mostrar números y tiempos según el idioma (`12,5 s` o `12.5 s`) y aceptar coma y punto al escribirlos
- [x] En la Guía, usar los nombres que muestra Discord en cada idioma, comprobados en Discord

Reglas para el código, desde el principio:
- Ningún texto visible escrito en las ventanas ni en el código: todos en `Strings.resx` (inglés) y `Strings.es.resx`.
- El motor y la capa de Windows devuelven el tipo de error, no una frase; la interfaz lo traduce.
- Frases completas con huecos (`{0} sonidos añadidos`), no trozos unidos, y singular y plural por separado.
- Sin anchos fijos ajustados a un idioma.
- Un test comprueba que los dos idiomas tienen los mismos textos y los mismos huecos.

### Guía de uso
- [x] Ventana propia, que puede quedarse abierta junto a Discord
- [x] Apartado **Usar la aplicación**
- [x] Apartado **Discord**: configuración necesaria, cómo comprobarla y qué hacer si falla
- [x] Apartado **Juegos**: elegir CABLE Output en el chat de voz del juego o en Windows

### Fallos
- [x] Si se desconectan los auriculares, avisar y seguir enviando audio a los demás, y volver a usarlos solos al reconectarlos
- [x] Si se desconecta el micro o el cable, avisar y permitir elegir otro sin reiniciar
- [x] Avisar si VB-CABLE no está instalado

La desconexión se ha probado con dispositivos simulados; falta hacerlo desenchufando uno de verdad.

## Cambios necesarios en el motor
- [x] Reproducir solo en los auriculares
- [x] Informar de la posición de reproducción y del nivel que sale por el cable
- [x] Cambiar un dispositivo sin parar los demás
- [x] Extraer un tramo de un sonido, con los bordes suavizados, y guardarlo en WAV
- [x] Limitar los picos también en los auriculares

## Versiones futuras: imprescindible
- [ ] **Instalador con carpeta por defecto.** Al instalarse, la aplicación crea una carpeta para la
      configuración y la biblioteca. Previsto para la versión con el primer instalador.
  - Preparación en el MVP 2: definir las rutas en un solo sitio del código, para que el instalador
    solo tenga que cambiar el valor por defecto.
  - La carpeta debe estar en la zona del usuario, no en `Archivos de programa`, donde escribir exige
    permisos de administrador.
  - Actualizar o desinstalar no debe borrar la biblioteca.

## Fuera de esta versión
- Atajos de teclado globales
- Varios sonidos a la vez
- Onda de audio, zoom y ajuste fino al recortar
- Archivos de más de 10 minutos

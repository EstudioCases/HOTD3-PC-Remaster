# HOTD3 Remaster x64 · Guía de PC

**Es un parche, no el juego.** Necesitas tu propia instalación de *The House of the Dead III* para Windows. Se ha preparado para los datos de la **edición europea de PC**. No sirve una ISO sin instalar, una versión de consola o un ejecutable suelto. El instalador comprueba compatibilidad de archivos, no acredita una licencia.

## Instalar

1. Cierra el juego. Abre **HOTD3-PC-Remaster-297-x64.exe** y pulsa **ES**. No necesita permisos de administrador. El instalador no lleva firma digital: comprueba la suma SHA-256 publicada antes de abrirlo.
2. En **Copia original de PC**, selecciona la carpeta que contiene `exe\hod3pc.exe`, `fs`, `fs2`, `media` y `mvi`. Si tienes la edición europea, se buscará en la ruta habitual de SEGA. **Comprobar copia** verifica 624 archivos sin instalar.
3. En **Carpeta nueva de destino**, elige una ubicación con permiso de escritura. El botón **Elegir** propone una carpeta nueva dentro de la ubicación seleccionada. No uses la carpeta del juego original, sus subcarpetas ni una carpeta que ya exista.
4. Escoge **Completa / HD** (reserva 1,5 GB) o **Ligera / PC** (600 MB). La primera reconstruye escenarios, interfaz y escopeta mediante filtros locales sin IA. La segunda conserva las texturas originales y usa ajustes más ligeros. Ambas incluyen campaña, pausa, opciones, trofeos y EC Play. Para pasar de Ligera a Completa haz una nueva instalación.
5. Con DirectX auxiliar x64 instalado, no hace falta conexión. Si falta, marca la descarga opcional de Microsoft. Usa unos 9,4 MiB y solo coloca los componentes x64 en la carpeta nueva. Si trabajas sin red, instala antes los componentes de DirectX de Microsoft. No descargues DLL sueltas.
6. Pulsa **Instalar parche**. El proceso comprueba los datos, aplica las diferencias y verifica el resultado antes de publicar la carpeta. Espera al mensaje de finalización. Después pulsa **Jugar** o abre `HOTD3Native64.exe`.

Windows 10/11 x64, .NET Framework 4.8 para el asistente y una GPU compatible con Direct3D 9 y Shader Model 3.0. No se necesita .NET 8 x86. El motor es nativo AMD64 y no ejecuta el juego de 32 bits. No necesita un emulador.

## Jugar

**Menú 297.** La selección responde durante las transiciones. Usa la rueda para recorrer filas o, en la columna izquierda de Opciones, para cambiar de sección. Pulsa las flechas de un valor para cambiarlo. Mantén el stick o la cruceta para recorrer una lista más deprisa. El menú adapta la animación a la pantalla hasta 144 Hz sin cambiar la velocidad del juego.

- **Intro** confirma, **Esc** vuelve o abre la pausa, **F3** cambia el idioma del menú, **F4** abre EC Play y **F6** muestra el rendimiento. **F11** o **Alt+Intro** alternan la pantalla completa.
- **J1:** ratón para apuntar, clic izquierdo para disparar y derecho para recargar. Con mando XInput, usa el stick izquierdo, RT para disparar, LT o X para recargar y Start.
- **J2 local:** F2 para unirse, WASD para apuntar, Espacio para disparar, Q para recargar, E para precisión y C para centrar. También puedes configurar un segundo ratón o mando.
- **Modo y ruta**: campaña, contrarreloj y práctica. Escoge entre 12 rutas o decide durante la partida. Los cuatro finales dependen de la campaña. La galería de finales no desbloquea trofeos por sí sola.
- **Opciones**: el idioma de los menús y el de los subtítulos se eligen por separado. El idioma del instalador establece ambos al principio. No sustituye las voces originales.
- **PC modesto**: baja la calidad de escenario y desactiva MSAA y SMAA. Puedes usar `JUGAR_PC_MODESTO.cmd` para entrar directamente a la campaña con parámetros ligeros.

## Cooperativo y trofeos

Pulsa **F4** en el menú o la pausa. Puedes iniciar sesión o crear una cuenta de Estudio Cases dentro del juego. No necesitas vincularla desde un navegador. El modo local no requiere cuenta.

Cada jugador necesita su propia instalación compatible, la misma edición del parche y una cuenta distinta. El anfitrión elige la modalidad, crea una sala y comparte el código de diez caracteres en privado. El segundo jugador elige **Unirse con código**. También existe **Partida rápida**. Cuando ambos estén listos, el anfitrión inicia. Los dos usan sus controles de J1. Para continuar tras una pausa online, ambos deben reanudar.

Entrar al menú online desde la pausa no borra la partida. Empezar una partida cooperativa sí sustituye la individual tras confirmación. Algunas redes impiden la conexión directa. El servicio de EC Play necesita Internet y puede no estar disponible. No compartas tu contraseña, clave de recuperación ni archivos de sesión.

**Trofeos** muestra 26 logros locales y una pestaña independiente para los 27 de EC Play, con su propio sistema de puntuación. Usa Tab o X para alternar. Las reglas locales y online no son idénticas. Los logros locales no se convierten automáticamente en desbloqueos online.

## Si algo falla

- Si el asistente señala archivos ausentes o cambiados, comprueba la ubicación. Si es necesario, reinstala el original desde tu medio legítimo en otra carpeta. No se admiten todas las ediciones ni todos los mods. Las copias de seguridad conocidas solo se usan si sus huellas coinciden.
- Si no encuentras el menú, abre `ABRIR_SELECTOR.cmd`. Si el juego no arranca, comprueba DirectX, el controlador de vídeo y que no hayas movido el EXE sin sus carpetas. Usa una ruta local corta, sin enlaces ni sincronización activa.
- Esta adaptación no garantiza paridad exacta con el original ni con paquetes experimentales anteriores. Los gráficos HD son reconstrucciones filtradas a partir de tu edición de PC. No se incluyen los paquetes de reescalado por IA de builds privadas.

## Datos y desinstalación

Los ajustes se guardan en `settings.ini` y la partida en `profile`. Para desinstalar, cierra el juego, cierra sesión en EC Play, conserva una copia privada de tus partidas y elimina solo la carpeta nueva. No se parchea el EXE original ni se instala un servicio. No compartas la carpeta instalada. Consulta [créditos y licencias](NOTICES.md).

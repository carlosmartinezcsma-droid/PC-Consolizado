# PC Consolizado 0.2.3 · Beta 3

**Instalador de prueba para Windows x64.** Comparte Multimedia con la estable 0.2.3. Esta beta se instala manualmente y no se envía mediante el actualizador.

Si ya usas una versión anterior, cierra Playnite y Multimedia, abre el nuevo EXE y comprueba que ha detectado tu carpeta anterior. No hace falta borrar la biblioteca. Puedes probar los cambios de Juegos y Multimedia sin activar el modo consola.

## Cambios

- El instalador detecta Brave y lo instala si falta. La cruceta, el stick derecho y el teclado funcionan también desde Brave. Vista muestra la resolución de vídeos incrustados compatibles.

- **Juegos.** Clasifica los juegos instalados al recibirlos de Playnite y repara los que quedaron sin categoría al arrancar. Biblioteca sigue reuniendo todas las entradas. Se revisan también accesos de aplicaciones conocidas en el escritorio y se reutilizan iconos si falta la portada.
- **Brave.** El navegador de Sala requiere [Brave para Windows](https://brave.com/download/). No cambia a Chrome ni Edge si falta Brave. Usa un perfil separado con sus protecciones predeterminadas y un puerto de control local para el mando. Puede ser necesario iniciar sesión de nuevo en el navegador web. Los perfiles de los servicios independientes se conservan. No uses el perfil de Sala para información sensible.
- **Vídeo.** Escribe una búsqueda o dirección HTTPS y pulsa Start. El vídeo se abre en una ventana nativa de Brave. B sale del vídeo a pantalla completa o vuelve atrás. Y vuelve a Sala. Si Brave muestra su aviso de privacidad inicial, elige tu preferencia con el stick derecho y A para despejar la franja superior.
- **Teclado.** Mantén pulsada la cruceta para recorrer las teclas rápidamente.
- **Inicio Xbox.** La selección predeterminada de la app de Xbox sin arranque automático ya no bloquea por sí sola la instalación de AnyFSE. El asistente pide confirmación antes de sustituir esa selección. Se respetan los inicios activos y los lanzadores personalizados.

## Cómo probarlo

1. Crea un punto de restauración y cierra Playnite y Multimedia. Descarga el EXE de esta publicación y verifica su SHA-256. El instalador no tiene certificado comercial de Windows.
2. Usa una cuenta administradora de Windows 11 x64 y una carpeta local fija. Esta beta se limita a las compilaciones 26100 y 26200, revisión 8328 o posterior, con la API de juegos disponible. Puedes consultar la compilación con winver.
3. Marca **Modo consola portátil · Instalar AnyFSE e iniciar en modo Xbox**. La casilla viene desmarcada. Si ya tienes AnyFSE, un inicio de juegos configurado o indicios de una instalación previa, la casilla queda visible pero deshabilitada y se muestra el motivo. No desinstales tu configuración para probarla.
4. Lee el aviso y decide si quieres continuar. Se necesita Internet y la aprobación de administrador de la misma cuenta. No cambies de cuenta en el aviso.
5. Espera la confirmación del registro. Reinicia cuando quieras y comprueba si entra en PC Consolizado. No se reinicia automáticamente.

## Cambios y límites

En algunos PC, [Windows ofrece el modo Xbox](https://support.microsoft.com/en-us/servicing/os/windows/docs/2025/10/windows-gaming-full-screen-experience) pero oculta la selección de inicio. Esta beta descarga [AnyFSE 0.90.27](https://github.com/ashpynov/AnyFSE/releases/tag/v0.90.27) y verifica su SHA-256 antes de ejecutarlo. Es una herramienta independiente de Microsoft.

- AnyFSE puede [cambiar DeviceForm](https://github.com/ashpynov/AnyFSE/blob/v0.90.27/src/App/GamingExperience.cpp) para identificar el equipo como consola portátil. Afecta a todo Windows, incluidos otros usuarios, y puede cambiar el comportamiento de otras funciones. Su instalador registra una tarea y puede activar temporalmente el modo de desarrollador.
- PC Consolizado prepara un lanzador personalizado con el argumento --anyfse. Solo activa el inicio después de verificar la configuración y el registro de las dos identidades de AnyFSE. No fuerza características ausentes del sistema.
- Se probaron la extracción, la detección en un PC ya configurado y varios escenarios simulados de registro, fallo y cancelación. **Falta validar la instalación de AnyFSE y el primer arranque en un PC limpio.** El registro correcto no garantiza que Windows acepte el cambio.
- Si hay un error, el asistente intenta retirar su selección de inicio. AnyFSE puede haber realizado cambios incluso si su instalación falla. Si no aparece en Aplicaciones, comprueba el estado del equipo antes de reiniciar y usa el punto de restauración si fuera necesario.

## Volver al escritorio

En Configuración > Juegos > Modo Xbox, desactiva el inicio automático y cambia la aplicación de inicio si aparece la opción. Desinstala AnyFSE desde Aplicaciones instaladas y elige la eliminación completa para que intente recuperar el tipo de dispositivo anterior. Reinicia antes de retirar PC Consolizado. Si prefieres evitar cambios en Windows, usa la opción de iniciar desde el escritorio en una instalación nueva.

# Inicio Xbox · Beta 1 para PC Consolizado 0.2.0

Esta prueba cambia **solo el instalador**. Contiene el portable estable 0.2.0. No se distribuye mediante el actualizador. Si tu PC ya arranca como quieres, puedes seguir usando la versión estable.

## Cómo probarlo

1. Crea un punto de restauración y cierra Playnite y Multimedia. Descarga el EXE de esta publicación y verifica su SHA-256. El instalador no tiene certificado comercial de Windows.
2. Usa una cuenta administradora de Windows 11 x64 y una carpeta local fija. Esta beta se limita a las compilaciones 26100 y 26200, revisión 8328 o posterior, con la API de juegos disponible. Puedes consultar la compilación con winver.
3. Marca **Activar modo Xbox e iniciar PC Consolizado con AnyFSE (beta)**. La casilla viene desmarcada. Si ya tienes AnyFSE, un inicio de juegos configurado o indicios de una instalación previa, la opción se oculta. No desinstales tu configuración para probarla.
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

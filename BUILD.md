## Compilación

Usa una copia limpia en una ruta corta de Windows 11 x64 con PowerShell 7, .NET Framework 4.8 y tar de Windows. Ejecuta estos comandos desde la raíz.

```powershell
.\Dependencies.ps1
.\Build.ps1
```

El primer script obtiene y comprueba Playnite y Electron en sus publicaciones oficiales. Las integraciones de Playnite y las dependencias de JavaScript se incluyen en vendor. El segundo compila los controles y el instalador, genera únicamente las categorías y filtros iniciales y escribe los dos paquetes y sus sumas en dist. No distribuyas una carpeta que ya hayas utilizado. El instalador admite la opción --extract seguida de una ruta nueva para pruebas sin crear accesos directos.

## Verificación de una versión

Extrae el instalador a una carpeta vacía y compara sus archivos con el ZIP. Abre SalaPC.exe con el resto de instancias de Playnite cerradas. Comprueba las pestañas, la detección local, el arranque de Multimedia y el regreso con Y. Prueba B en YouTube, la búsqueda web, los controles y el teclado con un mando físico. Verifica los servicios con DRM usando cuentas de prueba. Las actualizaciones de las webs pueden requerir ajustes.


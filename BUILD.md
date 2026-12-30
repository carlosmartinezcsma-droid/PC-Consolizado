## Compilación

Usa una copia limpia en una ruta corta de Windows 11 x64 con PowerShell 7, .NET Framework 4.8 y tar de Windows. Ejecuta estos comandos desde la raíz.

```powershell
.\Dependencies.ps1
.\Build.ps1
```

El primer script obtiene y comprueba Playnite y Electron en sus publicaciones oficiales. Las integraciones de Playnite y las dependencias de JavaScript se incluyen en vendor. El segundo compila los controles y el instalador, genera únicamente las categorías y filtros iniciales y escribe los dos paquetes y sus sumas en dist. No distribuyas una carpeta que ya hayas utilizado. El instalador admite la opción --extract seguida de una ruta nueva para pruebas sin crear accesos directos.

## Verificación de una versión

Extrae el instalador a una carpeta vacía y compara sus archivos con el ZIP. Abre SalaPC.exe con el resto de instancias de Playnite cerradas. Comprueba las pestañas, la detección local, el arranque de Multimedia y el regreso con Y. Prueba B en YouTube, la búsqueda web, los controles y el teclado con un mando físico. Verifica los servicios con DRM usando cuentas de prueba. Las actualizaciones de las webs pueden requerir ajustes.


## Publicar una actualización oficial

1. Actualiza el campo `version` de `media/package.json` con una versión superior de tres números. Actualiza la documentación y compila en una copia limpia con PowerShell 7.
2. Desde el perfil de Windows autorizado, ejecuta `.\Sign-Release.ps1` después de compilar. La clave pública está en `setup/release.pub`. La clave de firma de CNG es local, no exportable y nunca se guarda en Git. Una compilación de terceros no puede firmar actualizaciones oficiales.
3. Ejecuta `.\tests\Smoke.ps1`. Para comprobar la migración real, pasa `-OldZip` con la ruta absoluta del portable anterior. El script comprueba la firma, el rechazo de cambios en la versión, la recuperación de un archivo bloqueado, los datos de prueba, la reinstalación y la aplicación de una actualización preparada. Usa una carpeta de pruebas nueva dentro de build.
4. Crea una etiqueta `vX.Y.Z` para el código probado. Carga en un borrador de GitHub Releases los archivos de dist, incluido el instalador, el ZIP **PC-Consolizado-X.Y.Z-Portable.zip**, **actualizacion.txt** y **SHA256SUMS.txt**. Compara los tamaños y las sumas de los cuatro archivos antes de marcar la versión estable como la más reciente.
5. Verifica desde una copia de prueba que `SalaPC.exe --buscar` obtiene el manifiesto público. Una versión de prueba de GitHub no se ofrece por el canal estable. Para probar la actualización de extremo a extremo, usa un lanzador anterior en una carpeta aislada.

El manifiesto contiene el nombre de proyecto, la versión, el tamaño, SHA-256 y la firma RSA de los campos anteriores. El programa construye la dirección de descarga en el repositorio fijo. Mantén estables el nombre del repositorio, los nombres de archivo y la clave de firma. Si se pierde el perfil con la clave privada, será necesaria una distribución manual de una nueva clave de confianza. No inicialices otra clave para una versión ordinaria.

El lanzador conserva los dos ejecutables de arranque durante una actualización automática y sustituye el motor Consola.dll. Los cambios en esos dos ejecutables requieren un instalador nuevo. El código no elimina componentes retirados ni migra ajustes de extensiones. Si una versión cambia formatos de datos, prueba expresamente la migración antes de publicarla.

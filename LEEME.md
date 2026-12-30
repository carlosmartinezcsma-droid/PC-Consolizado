# PC Consolizado · 0.2.3

Windows 10/11 x64 con .NET Framework 4.8. Cierra Playnite y Multimedia antes de instalar. Necesitas 1 GB para PC Consolizado más espacio para carátulas y Brave. Reserva 2 GB adicionales para actualizar.

## Primer uso y actualización de Sala PC

- Instalador nuevo. Abre PC Consolizado desde el escritorio. La carpeta predeterminada es %LOCALAPPDATA%\Programs\PCConsolizado.
- Si tienes Sala PC 0.1.0 o 0.1.1, ejecuta el instalador una vez. Comprueba que aparece la carpeta que usas. Si tienes ambas, selecciona la que quieras actualizar desde «Elegir carpeta». No se combinan bibliotecas.
- Portable nuevo. Extrae el ZIP completo y abre «PC Consolizado.exe». Para actualizar una versión portable antigua, utiliza el instalador y elige la carpeta que contiene SalaPC.exe. No sobrescribas una instalación con el ZIP.
- Se mantienen las rutas de la biblioteca, los ajustes de Playnite y los perfiles de Multimedia. Las sesiones dependen del servicio y del usuario de Windows. Las páginas pueden pedir que vuelvas a identificarte.
- Al iniciar desde PC Consolizado.exe o SalaPC.exe se comprueban las versiones publicadas en GitHub como máximo cada seis horas tras una consulta correcta. Si hay una versión nueva, se descarga en segundo plano y se verifica su firma y SHA-256. Se aplica antes de iniciar la siguiente vez, con Playnite y Multimedia cerrados. El primer inicio después de actualizar puede tardar.
- Desmarca la opción al instalar para no actualizar automáticamente. También puedes crear un archivo vacío «sin-actualizaciones.txt» junto al ejecutable y eliminarlo para reactivar la función. Consulta «actualizaciones.log» en esa carpeta si falla una actualización. No se instala ningún servicio.
- Los accesos directos a Playnite.FullscreenApp.exe y CouchSala.exe no pasan por el actualizador. Usa el lanzador de PC Consolizado.
- Para desinstalar, cierra el programa y guarda los datos que necesites. Quita el acceso de inicio en Windows si lo creaste y cambia la aplicación de inicio de AnyFSE si lo configuraste. Elimina la carpeta del programa y su acceso de escritorio. No compartas una carpeta usada con sesiones personales.

## Modo Xbox opcional

El instalador comprueba lo que informa Windows y si hay un inicio configurado. No cambia el registro del modo Xbox. Abre Ajustes de Xbox para consultar la disponibilidad real. En equipos compatibles elige una aplicación de inicio y activa la entrada al iniciar sesión si Windows ofrece esa opción. El modo Xbox no es obligatorio.

El instalador estable no instala ni configura AnyFSE. El inicio opcional en el escritorio de Windows se ofrece si no se detecta un inicio existente.

## Información y soporte

https://github.com/carlosmartinezcsma-droid/PC-Consolizado


## Controles

- En Playnite, usa la cruceta, A para aceptar y B para volver. En Multimedia abre **Sala Multimedia** para ver todas las plataformas.
- En el navegador, X abre la búsqueda, la cruceta elige enlaces o letras, A selecciona, Start envía, B retrocede y Y vuelve a Multimedia. Stick derecho para el puntero e izquierdo para desplazar. En algunos sitios solo funciona el puntero.
- YouTube usa interfaz de TV. En servicios compatibles, el botón Vista muestra la resolución detectada. La calidad y la disponibilidad dependen de la web, el plan, el país, el navegador y el DRM. No se garantiza 4K ni bloqueo de todos los anuncios.

## Qué detecta

Se buscan juegos instalados mediante las integraciones de Steam, Epic y Xbox. La comprobación periódica se programa cada 60 segundos en el menú y se pausa durante partidas detectadas. Los logros dependen de datos locales compatibles de Steam y Dusklight. Se generan imágenes con iniciales si faltan carátulas. AppHub examina accesos y aplicaciones instaladas. También se buscan Eden, Dusklight y Fritchii en carpetas reconocibles en la raíz de discos fijos. No se incluyen juegos, ROM, emuladores, tiendas, cuentas, música de fondo, AnyFSE ni Android. Las bibliotecas completas pueden requerir configurar cada integración en Playnite de escritorio.

## Multimedia y privacidad

El navegador de Sala solo usa Brave. El EXE lo instala desde la publicación oficial si falta, tras comprobar su firma. Si ya está instalado, se conserva. El ZIP portable y el actualizador no instalan navegadores. Puedes ejecutar de nuevo el EXE para añadir Brave. Otros servicios externos pueden usar Chrome, Brave o Edge. Usan perfiles separados y algunas requieren iniciar sesión o suscripción. El perfil de los servicios externos compatibles utiliza un puerto local de depuración dinámico para los controles. No lo uses para navegar por sitios sensibles ni compartas el perfil. El buscador utiliza Brave Search. Playnite y sus extensiones pueden descargar metadatos e imágenes. Los datos se guardan dentro de Sala, aunque Windows y los servicios externos pueden crear archivos temporales y registros propios. Las credenciales protegidas por Windows no siempre se trasladan entre equipos.

En Crunchyroll el control básico utiliza el auxiliar de Windows. Para integrar la selección avanzada y el indicador de resolución se incluye una extensión opcional en Multimedia\resources\app\Indicador. En el perfil exclusivo de Crunchyroll abre la página de extensiones, activa el modo de desarrollador, elige **Cargar descomprimida** y selecciona esa carpeta. El navegador requiere autorización local. Las webs y sus medidas de compatibilidad pueden cambiar.

## Créditos

- [Playnite](https://github.com/JosefNemec/Playnite) y [PlayniteExtensions](https://github.com/JosefNemec/PlayniteExtensions), Josef Nemec y colaboradores. Licencias dentro de la distribución.
- [PS5ish](https://github.com/davidkgriggs/PS5ish), David Griggs, adaptado para Sala. Ver licenses.
- Couch Launcher de Sebastian, con modificaciones locales. Partes de [VacuumTube](https://github.com/shy1132/VacuumTube) según media/src/VacuumTube-LICENSE.txt. Electron y módulos con sus avisos originales.
- Proyecto comunitario independiente. Las marcas y los logotipos pertenecen a sus titulares. No está afiliado con Sony ni con los proveedores de contenido.



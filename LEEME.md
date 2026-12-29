# Sala PC

Una interfaz en español para usar un PC Windows desde el sofá con un mando Xbox o compatible XInput. Incluye Playnite 10.68 independiente, el tema Sala basado en PS5ish, AppHub, LogrosPC y Sala Multimedia con navegador web. Funciona en equipos de escritorio y portátiles sin activar el modo Xbox ni instalar AnyFSE. Versión preliminar 0.1.1 para Windows 10/11 x64. Pruebas realizadas en Windows 11 en un equipo.

## Descargar para Windows x64

[**Instalador .exe**](https://github.com/carlosmartinezcsma-droid/SalaPC/releases/download/v0.1.1/SalaPC-0.1.1-Setup.exe) · [**Portable .zip**](https://github.com/carlosmartinezcsma-droid/SalaPC/releases/download/v0.1.1/SalaPC-0.1.1-Portable.zip) · [Sumas SHA-256](https://github.com/carlosmartinezcsma-droid/SalaPC/releases/download/v0.1.1/SHA256SUMS.txt)

Cada descarga ocupa unos 366 MiB. Elige solo una. Para compilar el proyecto, consulta la [guía de compilación](https://github.com/carlosmartinezcsma-droid/SalaPC/blob/main/BUILD.md).

## Empezar

En **Releases** descarga uno de estos dos archivos. Los enlaces que GitHub llama «Source code» son para desarrolladores.

- **SalaPC-0.1.1-Setup.exe**. Pulsa **Instalar y abrir**. Instala en %LOCALAPPDATA%\Programs\SalaPC-0.1.1 y crea un acceso en el escritorio. No requiere permisos de administrador. El ejecutable no tiene firma comercial. Comprueba su SHA-256 con SHA256SUMS.txt.
- **SalaPC-0.1.1-Portable.zip**. Extrae todo en una ruta corta con permisos de escritura, por ejemplo D:\SalaPC. Abre **SalaPC.exe**. No ejecutes desde el ZIP. No compartas la carpeta una vez usada, pues contendrá datos de sesión.

Reserva 1 GB más espacio para carátulas. Requiere Windows actualizado con .NET Framework 4.8 y los componentes multimedia de Windows. Cierra otras instancias de Playnite antes de abrir el menú completo. Si ya tienes Playnite, se conservará su instalación. En el primer arranque espera a que termine la importación. Si no hay juegos, entra en Multimedia o Apps. Para desinstalar, cierra Sala, guarda tu biblioteca si la quieres conservar y elimina su carpeta y el acceso directo. Cada versión se instala en su propia carpeta. Si ya usabas la 0.1.0, abre el nuevo acceso Sala PC 0.1.1. No se migran datos de la versión anterior.

## Controles

- En Playnite, usa la cruceta, A para aceptar y B para volver. En Multimedia abre **Sala Multimedia** para ver todas las plataformas.
- En el navegador, X abre la búsqueda, la cruceta elige enlaces o letras, A selecciona, Start envía, B retrocede y Y vuelve a Multimedia. Stick derecho para el puntero e izquierdo para desplazar. En algunos sitios solo funciona el puntero.
- YouTube usa interfaz de TV. En servicios compatibles, el botón Vista muestra la resolución detectada. La calidad y la disponibilidad dependen de la web, el plan, el país, el navegador y el DRM. No se garantiza 4K ni bloqueo de todos los anuncios.

## Qué detecta

Se buscan juegos instalados mediante las integraciones de Steam, Epic y Xbox. La comprobación periódica se programa cada 60 segundos en el menú y se pausa durante partidas detectadas. Los logros dependen de datos locales compatibles de Steam y Dusklight. Se generan imágenes con iniciales si faltan carátulas. AppHub examina accesos y aplicaciones instaladas. También se buscan Eden, Dusklight y Fritchii en carpetas reconocibles en la raíz de discos fijos. No se incluyen juegos, ROM, emuladores, tiendas, cuentas, música de fondo, AnyFSE, cambios de Windows ni Android. Las bibliotecas completas pueden requerir configurar cada integración en Playnite de escritorio.

## Multimedia y privacidad

Las webs externas requieren Chrome, Brave o Edge instalado. Se intenta en ese orden. Usan perfiles separados y algunas requieren iniciar sesión o suscripción. El perfil de los servicios externos compatibles utiliza un puerto local de depuración dinámico para los controles. No lo uses para navegar por sitios sensibles ni compartas el perfil. El buscador utiliza Brave Search. Playnite y sus extensiones pueden descargar metadatos e imágenes. Los datos se guardan dentro de Sala, aunque Windows y los servicios externos pueden crear archivos temporales y registros propios. Las credenciales protegidas por Windows no siempre se trasladan entre equipos.

En Crunchyroll el control básico utiliza el auxiliar de Windows. Para integrar la selección avanzada y el indicador de resolución se incluye una extensión opcional en Multimedia\resources\app\Indicador. En el perfil exclusivo de Crunchyroll abre la página de extensiones, activa el modo de desarrollador, elige **Cargar descomprimida** y selecciona esa carpeta. El navegador requiere autorización local. Las webs y sus medidas de compatibilidad pueden cambiar.

## Créditos

- [Playnite](https://github.com/JosefNemec/Playnite) y [PlayniteExtensions](https://github.com/JosefNemec/PlayniteExtensions), Josef Nemec y colaboradores. Licencias dentro de la distribución.
- [PS5ish](https://github.com/davidkgriggs/PS5ish), David Griggs, adaptado para Sala. Ver licenses.
- Couch Launcher de Sebastian, con modificaciones locales. Partes de [VacuumTube](https://github.com/shy1132/VacuumTube) según media/src/VacuumTube-LICENSE.txt. Electron y módulos con sus avisos originales.
- Proyecto comunitario independiente. Las marcas y los logotipos pertenecen a sus titulares. No está afiliado con Sony ni con los proveedores de contenido.


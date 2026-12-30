> **Beta 3 de inicio Xbox** · [Descargar la beta](https://github.com/carlosmartinezcsma-droid/PC-Consolizado/releases/tag/v0.2.3-beta.3) · [Requisitos, riesgos y reversión de AnyFSE](BETA-XBOX.md). Los enlaces de abajo corresponden a la versión estable.

<p align="center"><img src="docs/img/sala.svg" alt="PC Consolizado para Windows x64" width="100%"></p>

<h1 align="center">Tu PC, listo para jugar desde el sofá</h1>

<p align="center">Abre un juego de Steam, consulta tus trofeos o pasa a YouTube con el mismo mando.<br>Un menú a pantalla completa en español para tu televisor o monitor.</p>

<p align="center">
  <a href="https://github.com/carlosmartinezcsma-droid/PC-Consolizado/releases/download/v0.2.3/PC-Consolizado-0.2.3-Setup.exe"><img src="docs/img/instalar.svg" width="38%" alt="Descargar instalador para Windows (.exe)"></a>
  &nbsp;
  <a href="https://github.com/carlosmartinezcsma-droid/PC-Consolizado/releases/download/v0.2.3/PC-Consolizado-0.2.3-Portable.zip"><img src="docs/img/portable.svg" width="38%" alt="Descargar versión portable (.zip)"></a>
</p>

<p align="center"><a href="https://github.com/carlosmartinezcsma-droid/PC-Consolizado/releases/tag/v0.2.3">Versión 0.2.3</a> · 366 MiB por descarga · <a href="https://github.com/carlosmartinezcsma-droid/PC-Consolizado/releases/download/v0.2.3/SHA256SUMS.txt">Verificar SHA-256</a></p>

![Pestaña Juegos de PC Consolizado con una fila de carátulas, fondo del juego seleccionado, botón Iniciar y progreso de trofeos](docs/img/juegos.jpg)

**Funciona en PC de escritorio y portátiles con Windows 10 u 11 de 64 bits (x64).** No necesitas activar el modo Xbox, instalar AnyFSE ni tener Playnite configurado. Conecta un mando Xbox o compatible con XInput y abre PC Consolizado desde Windows.

[Primer inicio](#primer-inicio) · [Actualizar](#actualizaciones) · [Modo Xbox](#modo-xbox-e-inicio-con-windows) · [Juegos y trofeos](#juegos-y-trofeos) · [Multimedia](#multimedia) · [Controles](#controles) · [Preguntas frecuentes](#preguntas-frecuentes)

## Primer inicio

| Elige una descarga | Cómo empezar |
| --- | --- |
| **[Instalador EXE](https://github.com/carlosmartinezcsma-droid/PC-Consolizado/releases/download/v0.2.3/PC-Consolizado-0.2.3-Setup.exe)** · Recomendado | Pulsa **Instalar y abrir**. Después usa el acceso **PC Consolizado** del escritorio. El instalador añade Brave automáticamente si falta. |
| **[Portable ZIP](https://github.com/carlosmartinezcsma-droid/PC-Consolizado/releases/download/v0.2.3/PC-Consolizado-0.2.3-Portable.zip)** | Extrae **todo** el ZIP en una carpeta con permisos de escritura, por ejemplo `D:\PCConsolizado`. Abre **PC Consolizado.exe** desde esa carpeta. |

Antes de empezar, cierra otras instancias de Playnite. Reserva **1 GB libre** más espacio para carátulas y Brave. Necesitas .NET Framework 4.8 y los componentes multimedia de Windows. El instalador aún no tiene firma digital comercial. Puedes comprobar su integridad con [las sumas de la versión](https://github.com/carlosmartinezcsma-droid/PC-Consolizado/releases/download/v0.2.3/SHA256SUMS.txt).

La primera vez, deja que termine la importación de juegos y carátulas. Mientras tanto, entra en **Multimedia → Sala Multimedia** para explorar el resto del menú.

> **¿Ya usas Sala PC 0.1.0 o 0.1.1?** Cierra Playnite y Multimedia y ejecuta el instalador de la 0.2.3 una última vez. Comprueba qué carpeta ha detectado. Si tienes dos instalaciones o usas el portable, pulsa **Elegir carpeta** y selecciona la que contiene tu `SalaPC.exe`. Pulsa **Actualizar y abrir**. No extraigas el ZIP encima de una biblioteca existente.

## Actualizaciones

A partir de la 0.2.0, tanto el instalador como el portable incorporan el actualizador. Abre **PC Consolizado.exe** o el acceso del escritorio. Los accesos antiguos que apuntan a `SalaPC.exe` también sirven. Abrir directamente Playnite o Multimedia omite esta comprobación.

1. Al abrir el menú, el lanzador consulta la última versión estable de este repositorio. Tras una consulta correcta espera seis horas antes de repetirla. No instala un servicio en Windows.
2. Cuando encuentra una versión superior, descarga el paquete completo en segundo plano. Comprueba la firma del manifiesto y el SHA-256 del ZIP. Reserva **2 GB adicionales** para actualizar.
3. La aplica en la siguiente apertura con Playnite y Multimedia cerrados. Si falla la sustitución de archivos, intenta recuperar los anteriores. Si no hay conexión, puedes seguir usando la versión instalada.

La actualización respeta la biblioteca, las preferencias de Playnite y los perfiles de Multimedia en la misma carpeta. No combina instalaciones. Los servicios de vídeo aún pueden pedir que inicies sesión de nuevo. Conserva una copia de tus datos importantes, sobre todo antes de cambiar de equipo.

<details>
<summary><strong>Desactivar las actualizaciones o diagnosticar un fallo</strong></summary>

Desmarca la descarga automática al instalar. En cualquier momento puedes crear un archivo vacío llamado `sin-actualizaciones.txt` junto a `PC Consolizado.exe`. Para reactivarlas, elimina ese archivo. Consulta `actualizaciones.log` en esa carpeta para ver el último resultado. Si falla la descarga o la verificación, también puedes actualizar con el instalador oficial.

La firma comprueba las actualizaciones que recibe el lanzador. El instalador inicial no tiene certificado comercial de Windows. Para los detalles de publicación, consulta [BUILD.md](BUILD.md).

</details>

## Modo Xbox e inicio con Windows

**El modo Xbox es opcional.** El instalador muestra el estado que puede comprobar y respeta una configuración previa de Xbox o AnyFSE. Cuando indica «sin confirmar», usa **Ajustes de Xbox** para comprobar qué ofrece tu versión de Windows.

| Quiero… | Qué hacer |
| --- | --- |
| Mantener mi inicio actual | Deja las opciones de inicio sin marcar. Si ya se detecta una configuración, el instalador la conserva. |
| Entrar en modo Xbox | Pulsa **Ajustes de Xbox**. En **Configuración → Juegos → Modo Xbox**, activa la opción si está disponible. La entrada automática al iniciar sesión solo aparece en algunos equipos. [Guía de Microsoft](https://support.microsoft.com/en-us/servicing/os/windows/docs/2025/10/windows-gaming-full-screen-experience) |
| Abrir el menú al iniciar sesión sin usar Xbox | En una instalación sin inicio configurado, marca **Abrir PC Consolizado al iniciar sesión en el escritorio de Windows**. Esto crea un acceso en la carpeta Inicio de tu usuario. |

La edición estable no instala ni configura AnyFSE. Si ya lo utilizas, conserva tu configuración de inicio.

## Juegos y trofeos

Elige un juego y verás su fondo, el botón **Iniciar** y el progreso de logros cuando haya datos disponibles. En **Trofeos** puedes alternar entre los que ya obtuviste y los pendientes. Pulsa **F8** si usas teclado.

| Ficha del juego | Trofeos pendientes |
| :---: | :---: |
| [![Ficha con el fondo y el logotipo del juego](docs/img/ficha.jpg)](docs/img/ficha.jpg) | [![Detalle de trofeos, requisitos y progreso por juego](docs/img/trofeos.jpg)](docs/img/trofeos.jpg) |

- **Steam, Epic Games y Xbox para PC.** Las integraciones de Playnite detectan juegos instalados. Algunas bibliotecas requieren iniciar sesión o configurar la integración. Los títulos de Game Pass dependen de lo que detecte la integración de Xbox.
- **Juegos y Biblioteca.** En Juegos aparecen los títulos instalados que PC Consolizado reconoce. Biblioteca reúne todas las entradas importadas, incluidas las que ya no están instaladas. Si falta una carátula, PC Consolizado puede crear una con las iniciales.
- **Detección de juegos.** PC Consolizado comprueba cambios cada 60 segundos mientras el menú está activo. Pausa la comprobación durante las partidas detectadas, incluso las iniciadas fuera de Playnite, y solicita una actualización al terminar.
- **Logros locales.** El panel lee datos compatibles de Steam y Dusklight. La disponibilidad depende de los archivos presentes en el equipo. No todos los juegos ni todas las tiendas ofrecen estos datos.
- **Aplicaciones organizadas.** AppHub busca programas y accesos directos para agruparlos en **Apps**, **Navegadores**, **Comunicaciones** y **Emuladores**. También hay detección para NVIDIA App, Configuración de Windows y ciertas carpetas de Eden, Fritchii y Dusklight.

## Multimedia

![Pantalla de Sala Multimedia con YouTube seleccionado, navegador y plataformas de vídeo y música](docs/img/multimedia.jpg)

Entra directamente a **YouTube**, **HBO Max**, **Crunchyroll** o **Navegador web** desde Playnite. Abre **Sala Multimedia** para ver la fila completa y cambiar de categoría con **LB / RB**.

| Vídeo | Música y directos | Web |
| --- | --- | --- |
| YouTube en interfaz de TV, Netflix, HBO Max, Crunchyroll, Disney+, Prime Video, Paramount+, Apple TV+ y Tubi | Spotify, Twitch, Pluto TV y Plex | Búsqueda con Brave Search, direcciones HTTPS, historial de navegación y teclado en pantalla |

| Música | Navegador y teclado |
| :---: | :---: |
| [![Categoría Música con Spotify seleccionado](docs/img/musica.jpg)](docs/img/musica.jpg) | [![Búsqueda escrita desde el teclado de PC Consolizado](docs/img/teclado.jpg)](docs/img/teclado.jpg) |

**Calidad de vídeo.** PC Consolizado intenta seleccionar la mayor calidad disponible en reproductores compatibles. Pulsa **Vista** para consultar la resolución que detecta el reproductor. Un televisor 4K puede recibir vídeo a 720p o 1080p según el título, el plan, el navegador y el DRM.

**Nuevo en 0.2.3.** La cruceta y el teclado también reciben las pulsaciones desde Brave. Mueve el stick derecho para apuntar y pulsa A para hacer clic. B sale del vídeo a pantalla completa. El teclado se oculta al cambiar de ventana. El aviso de cierre de varias pestañas se desactiva solo en el perfil de Sala. Esto también cierra las pestañas con cambios pendientes.

**Navegador de Sala.** Usa exclusivamente [Brave](https://brave.com/download/) con un perfil separado. Al ejecutar el EXE, si Brave ya existe, se conserva tal como está. Si falta, se descarga el [instalador silencioso oficial x64](https://github.com/brave/brave-browser/releases/latest) y se verifica su firma en Windows antes de instalar. Necesitas conexión a Internet. Si falla la descarga, puedes usar Juegos y volver a ejecutar el EXE más tarde.

El ZIP portable y las actualizaciones automáticas solo actualizan PC Consolizado. Si no tienes Brave, ejecuta el EXE de esta versión y elige tu carpeta de instalación. La primera vez que abras el navegador de Sala es posible que tengas que iniciar sesión en las páginas que usabas en el navegador integrado anterior.

**Otros servicios externos.** Se abren en perfiles separados de Chrome, Brave o Edge, en ese orden de preferencia. Las plataformas pueden pedir una cuenta, suscripción o verificación y variar según el país. PC Consolizado incluye filtros locales para ciertos anuncios, sin garantía de bloquearlos todos.

<details>
<summary><strong>Cómo activar el control avanzado y el indicador de resolución en Crunchyroll</strong></summary>

El control básico usa el auxiliar de Windows. La navegación avanzada y el indicador requieren una extensión opcional que actúa en Crunchyroll.

1. Abre Crunchyroll desde PC Consolizado e identifica el perfil dedicado que se abre para este servicio.
2. En ese perfil, abre la página de extensiones del navegador y activa el modo de desarrollador.
3. Elige **Cargar descomprimida** y selecciona la carpeta `Multimedia\resources\app\Indicador` dentro de tu instalación de PC Consolizado.
4. Cierra Crunchyroll y ábrelo de nuevo desde Multimedia.

El navegador pide autorización local. La carpeta debe permanecer en su ubicación.

</details>

## Controles

Referencia para mando Xbox o compatible con XInput. Los controles de cada juego y algunas webs pueden variar.

| Botón | En Sala Multimedia |
| --- | --- |
| **Cruceta** y **A** | Muévete por las tarjetas, enlaces o letras y confirma la selección. Mantén la cruceta pulsada para desplazarte más rápido por el teclado. |
| **B** | Cierra el teclado o retrocede. En el menú principal de Multimedia vuelve a Playnite. |
| **Y** | Vuelve al menú de Multimedia desde un servicio compatible. |
| **X** | Abre la barra de búsqueda en el navegador. Con el teclado abierto, borra una letra. En reproductores compatibles alterna pausa y reproducción. |
| **Menú ≡ / Start** | Abre los ajustes de Multimedia o envía la búsqueda si el teclado está abierto. |
| **LB / RB** | Cambia de categoría. En el teclado, LB borra y RB añade un espacio. |
| **Stick derecho** | Mueve el puntero. Pulsa **A** para hacer clic tras moverlo. |
| **Stick izquierdo** | Desplaza la página hacia arriba o abajo. |
| **Vista ⧉** | Muestra las dimensiones del vídeo, incluidos los reproductores incrustados compatibles. Pulsa otra vez para ocultarlas. |

<details>
<summary><strong>Ajustar la imagen al televisor</strong></summary>

Desde el menú de Multimedia pulsa **Menú ≡**. Puedes alternar entre ventana y pantalla completa, elegir un tamaño, ajustar el zoom y volver a encajar la vista si aparece una franja negra. El zoom cambia el tamaño de la interfaz, no la resolución del vídeo.

![Panel de ajustes de pantalla, zoom y teclado de Sala Multimedia](docs/img/ajustes.jpg)

</details>

## Preguntas frecuentes

**¿Necesito un portátil, una consola Xbox o el modo Xbox de Windows?**  
No. Puedes ejecutar PC Consolizado desde el escritorio en un PC de sobremesa, un mini PC o un portátil x64 compatible. Un televisor es opcional. La referencia a Xbox en los controles describe la disposición de los botones del mando.

**¿Qué pasa si ya tengo Playnite?**  
PC Consolizado incluye una copia independiente de Playnite 10.68. Tu instalación y tu biblioteca anteriores se conservan. Si Playnite ya está abierto, el lanzador permite entrar solo a Multimedia. Cierra la otra instancia para usar el menú completo.

**¿Qué pasa si no aparece un juego o una aplicación?**  
Comprueba que esté instalado y que su tienda lo reconozca. Vuelve al menú y espera un ciclo de actualización. Para añadir títulos manualmente o configurar tiendas abre `Playnite.DesktopApp.exe` desde la carpeta de PC Consolizado, con el modo de pantalla completa cerrado.

**¿Qué incluye la descarga?**  
El menú, Playnite, el tema, las integraciones y los controles de Multimedia. Los juegos y servicios de las capturas son ejemplos. No se distribuyen juegos, ROM, emuladores, suscripciones ni cuentas.

**¿Qué datos se guardan?**  
La biblioteca y los perfiles se crean en la carpeta de PC Consolizado. El sistema y las plataformas pueden crear archivos temporales adicionales. Playnite puede descargar metadatos y carátulas. Para controlar ciertos servicios externos se usa un puerto local de depuración en el perfil dedicado. Evita usar ese perfil para tareas sensibles. **No compartas tu carpeta portable después de usarla**. Comparte el ZIP original.

**¿Cómo desinstalo PC Consolizado?**  
Cierra PC Consolizado y guarda tus datos. Si lo configuraste en AnyFSE, elige otro destino. Si activaste el inicio con el escritorio, quita su acceso de la carpeta Inicio de tu usuario. Borra solo la carpeta de la aplicación y su acceso del escritorio. En una instalación nueva se usa `%LOCALAPPDATA%\Programs\PCConsolizado`. Una instalación actualizada conserva la ruta anterior.

## Colabora

La versión 0.2.3 se ha probado en un equipo con Windows 11. Si la pruebas en otro equipo, [cuéntanos cómo te fue](https://github.com/carlosmartinezcsma-droid/PC-Consolizado/issues/new). Indica tu versión de Windows, el mando, la pantalla y los pasos para reproducir el problema. Oculta cualquier dato personal en las capturas.

[Guía de compilación](BUILD.md) · [Historial de versiones](https://github.com/carlosmartinezcsma-droid/PC-Consolizado/releases) · [Informar de un problema](https://github.com/carlosmartinezcsma-droid/PC-Consolizado/issues)


## Créditos

- [Playnite](https://github.com/JosefNemec/Playnite) y [PlayniteExtensions](https://github.com/JosefNemec/PlayniteExtensions), Josef Nemec y colaboradores. Licencias dentro de la distribución.
- [PS5ish](https://github.com/davidkgriggs/PS5ish), David Griggs, adaptado para PC Consolizado. Ver licenses.
- Couch Launcher de Sebastian, con modificaciones locales. Partes de [VacuumTube](https://github.com/shy1132/VacuumTube) según media/src/VacuumTube-LICENSE.txt. Electron y módulos con sus avisos originales.
- Proyecto comunitario independiente. Las marcas y los logotipos pertenecen a sus titulares. No está afiliado con Sony ni con los proveedores de contenido.



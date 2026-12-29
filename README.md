<p align="center"><img src="docs/img/sala.svg" alt="Sala PC para Windows x64" width="100%"></p>

<h1 align="center">Tu PC, listo para jugar desde el sofá</h1>

<p align="center">Abre un juego de Steam, consulta tus trofeos o pasa a YouTube con el mismo mando.<br>Un menú a pantalla completa en español para tu televisor o monitor.</p>

<p align="center">
  <a href="https://github.com/carlosmartinezcsma-droid/SalaPC/releases/download/v0.1.1/SalaPC-0.1.1-Setup.exe"><img src="docs/img/instalar.svg" width="38%" alt="Descargar instalador para Windows (.exe)"></a>
  &nbsp;
  <a href="https://github.com/carlosmartinezcsma-droid/SalaPC/releases/download/v0.1.1/SalaPC-0.1.1-Portable.zip"><img src="docs/img/portable.svg" width="38%" alt="Descargar versión portable (.zip)"></a>
</p>

<p align="center"><a href="https://github.com/carlosmartinezcsma-droid/SalaPC/releases/tag/v0.1.1">Versión 0.1.1</a> · 366 MiB por descarga · <a href="https://github.com/carlosmartinezcsma-droid/SalaPC/releases/download/v0.1.1/SHA256SUMS.txt">Verificar SHA-256</a></p>

![Pestaña Juegos de Sala PC con una fila de carátulas, fondo del juego seleccionado, botón Iniciar y progreso de trofeos](docs/img/juegos.jpg)

**Funciona en PC de escritorio y portátiles con Windows 10 u 11 de 64 bits (x64).** No necesitas activar el modo Xbox, instalar AnyFSE ni tener Playnite configurado. Conecta un mando Xbox o compatible con XInput y abre Sala PC desde Windows.

[Primer inicio](#primer-inicio) · [Juegos y trofeos](#juegos-y-trofeos) · [Multimedia](#multimedia) · [Controles](#controles) · [Preguntas frecuentes](#preguntas-frecuentes)

## Primer inicio

| Elige una descarga | Cómo empezar |
| --- | --- |
| **[Instalador EXE](https://github.com/carlosmartinezcsma-droid/SalaPC/releases/download/v0.1.1/SalaPC-0.1.1-Setup.exe)** · Recomendado | Pulsa **Instalar y abrir**. Después usa el acceso **Sala PC 0.1.1** del escritorio. Se instala para tu usuario sin pedir permisos de administrador. |
| **[Portable ZIP](https://github.com/carlosmartinezcsma-droid/SalaPC/releases/download/v0.1.1/SalaPC-0.1.1-Portable.zip)** | Extrae **todo** el ZIP en una carpeta con permisos de escritura, por ejemplo `D:\SalaPC`. Abre **SalaPC.exe** desde esa carpeta. |

Antes de empezar, cierra otras instancias de Playnite. Reserva **1 GB libre** más espacio para carátulas. Necesitas .NET Framework 4.8 y los componentes multimedia de Windows. El instalador aún no tiene firma digital comercial. Puedes comprobar su integridad con [las sumas de la versión](https://github.com/carlosmartinezcsma-droid/SalaPC/releases/download/v0.1.1/SHA256SUMS.txt).

La primera vez, deja que termine la importación de juegos y carátulas. Mientras tanto, entra en **Multimedia → Sala Multimedia** para explorar el resto del menú.

> **¿Vienes de la 0.1.0?** La 0.1.1 recupera la barra del navegador y corrige el regreso desde Multimedia. Se instala en una carpeta independiente. Conserva la anterior si necesitas sus datos. Las sesiones y los cambios manuales no se trasladan automáticamente.

## Juegos y trofeos

Elige un juego y verás su fondo, el botón **Iniciar** y el progreso de logros cuando haya datos disponibles. En **Trofeos** puedes alternar entre los que ya obtuviste y los pendientes. Pulsa **F8** si usas teclado.

| Ficha del juego | Trofeos pendientes |
| :---: | :---: |
| [![Ficha con el fondo y el logotipo del juego](docs/img/ficha.jpg)](docs/img/ficha.jpg) | [![Detalle de trofeos, requisitos y progreso por juego](docs/img/trofeos.jpg)](docs/img/trofeos.jpg) |

- **Steam, Epic Games y Xbox para PC.** Las integraciones de Playnite detectan juegos instalados. Algunas bibliotecas requieren iniciar sesión o configurar la integración. Los títulos de Game Pass dependen de lo que detecte la integración de Xbox.
- **Juegos y Biblioteca.** En Juegos aparecen los títulos instalados que Sala reconoce. Biblioteca reúne todas las entradas importadas, incluidas las que ya no están instaladas. Si falta una carátula, Sala puede crear una con las iniciales.
- **Actualización automática.** Sala comprueba cambios cada 60 segundos mientras el menú está activo. Pausa la comprobación durante las partidas detectadas, incluso las iniciadas fuera de Playnite, y solicita una actualización al terminar.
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
| [![Categoría Música con Spotify seleccionado](docs/img/musica.jpg)](docs/img/musica.jpg) | [![Búsqueda escrita desde el teclado de Sala](docs/img/teclado.jpg)](docs/img/teclado.jpg) |

**Calidad de vídeo.** Sala intenta seleccionar la mayor calidad disponible en reproductores compatibles. Pulsa **Vista** para consultar la resolución que detecta el reproductor. Un televisor 4K puede recibir vídeo a 720p o 1080p según el título, el plan, el navegador y el DRM.

**Servicios externos.** Se abren en perfiles separados de Chrome, Brave o Edge, en ese orden de preferencia. Las plataformas pueden pedir una cuenta, suscripción o verificación y variar según el país. Sala incluye filtros locales para ciertos anuncios, sin garantía de bloquearlos todos.

<details>
<summary><strong>Cómo activar el control avanzado y el indicador de resolución en Crunchyroll</strong></summary>

El control básico usa el auxiliar de Windows. La navegación avanzada y el indicador requieren una extensión opcional que actúa en Crunchyroll.

1. Abre Crunchyroll desde Sala e identifica el perfil dedicado que se abre para este servicio.
2. En ese perfil, abre la página de extensiones del navegador y activa el modo de desarrollador.
3. Elige **Cargar descomprimida** y selecciona la carpeta `Multimedia\resources\app\Indicador` dentro de tu instalación de Sala.
4. Cierra Crunchyroll y ábrelo de nuevo desde Multimedia.

El navegador pide autorización local. La carpeta debe permanecer en su ubicación.

</details>

## Controles

Referencia para mando Xbox o compatible con XInput. Los controles de cada juego y algunas webs pueden variar.

| Botón | En Sala Multimedia |
| --- | --- |
| **Cruceta** y **A** | Muévete por las tarjetas, enlaces o letras y confirma la selección. |
| **B** | Cierra el teclado o retrocede. En el menú principal de Multimedia vuelve a Playnite. |
| **Y** | Vuelve al menú de Multimedia desde un servicio compatible. |
| **X** | Abre la barra de búsqueda en el navegador. Con el teclado abierto, borra una letra. En reproductores compatibles alterna pausa y reproducción. |
| **Menú ≡ / Start** | Abre los ajustes de Multimedia o envía la búsqueda si el teclado está abierto. |
| **LB / RB** | Cambia de categoría. En el teclado, LB borra y RB añade un espacio. |
| **Stick derecho** | Mueve el puntero. Pulsa **A** para hacer clic tras moverlo. |
| **Stick izquierdo** | Desplaza la página hacia arriba o abajo. |
| **Vista ⧉** | Muestra la resolución del vídeo cuando el servicio permite leerla. |

<details>
<summary><strong>Ajustar la imagen al televisor</strong></summary>

Desde el menú de Multimedia pulsa **Menú ≡**. Puedes alternar entre ventana y pantalla completa, elegir un tamaño, ajustar el zoom y volver a encajar la vista si aparece una franja negra. El zoom cambia el tamaño de la interfaz, no la resolución del vídeo.

![Panel de ajustes de pantalla, zoom y teclado de Sala Multimedia](docs/img/ajustes.jpg)

</details>

## Preguntas frecuentes

**¿Necesito un portátil, una consola Xbox o el modo Xbox de Windows?**  
No. Puedes ejecutar Sala desde el escritorio en un PC de sobremesa, un mini PC o un portátil x64 compatible. Un televisor es opcional. La referencia a Xbox en los controles describe la disposición de los botones del mando.

**¿Qué pasa si ya tengo Playnite?**  
Sala incluye una copia independiente de Playnite 10.68. Tu instalación y tu biblioteca anteriores se conservan. Si Playnite ya está abierto, el lanzador permite entrar solo a Multimedia. Cierra la otra instancia para usar el menú completo.

**¿Qué pasa si no aparece un juego o una aplicación?**  
Comprueba que esté instalado y que su tienda lo reconozca. Vuelve al menú y espera un ciclo de actualización. Para añadir títulos manualmente o configurar tiendas abre `Playnite.DesktopApp.exe` desde la carpeta de Sala, con el modo de pantalla completa cerrado.

**¿Qué incluye la descarga?**  
El menú, Playnite, el tema, las integraciones y los controles de Multimedia. Los juegos y servicios de las capturas son ejemplos. No se distribuyen juegos, ROM, emuladores, suscripciones ni cuentas.

**¿Qué datos se guardan?**  
La biblioteca y los perfiles se crean en la carpeta de Sala. El sistema y las plataformas pueden crear archivos temporales adicionales. Playnite puede descargar metadatos y carátulas. Para controlar ciertos servicios externos se usa un puerto local de depuración en el perfil dedicado. Evita usar ese perfil para tareas sensibles. **No compartas tu carpeta portable después de usarla**. Comparte el ZIP original.

**¿Cómo desinstalo Sala?**  
Cierra Sala y guarda los datos que desees conservar. Elimina únicamente la carpeta de esta versión y su acceso directo. El instalador usa `%LOCALAPPDATA%\Programs\SalaPC-0.1.1`. Para el portable, usa la carpeta donde extrajiste el ZIP.

## Colabora

La versión 0.1.1 se ha probado en un equipo con Windows 11. Si la pruebas en otro equipo, [cuéntanos cómo te fue](https://github.com/carlosmartinezcsma-droid/SalaPC/issues/new). Indica tu versión de Windows, el mando, la pantalla y los pasos para reproducir el problema. Oculta cualquier dato personal en las capturas.

[Guía de compilación](BUILD.md) · [Historial de versiones](https://github.com/carlosmartinezcsma-droid/SalaPC/releases) · [Informar de un problema](https://github.com/carlosmartinezcsma-droid/SalaPC/issues)


## Créditos

- [Playnite](https://github.com/JosefNemec/Playnite) y [PlayniteExtensions](https://github.com/JosefNemec/PlayniteExtensions), Josef Nemec y colaboradores. Licencias dentro de la distribución.
- [PS5ish](https://github.com/davidkgriggs/PS5ish), David Griggs, adaptado para Sala. Ver licenses.
- Couch Launcher de Sebastian, con modificaciones locales. Partes de [VacuumTube](https://github.com/shy1132/VacuumTube) según media/src/VacuumTube-LICENSE.txt. Electron y módulos con sus avisos originales.
- Proyecto comunitario independiente. Las marcas y los logotipos pertenecen a sus titulares. No está afiliado con Sony ni con los proveedores de contenido.



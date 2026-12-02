# HMW LAN Tools

Panel de administracion con mouse, bots, banderas visibles de Capture The Flag y votacion de mapa/modo para **HorizonMW / Modern Warfare Remastered en PC**. Proyecto comunitario, desarrollado y probado inicialmente con HMW 1.6.7.

## Instalador con ventana para Windows

El proyecto incluye el código de un **instalador `.exe`** que pide la carpeta del juego, permite elegir host o cliente, guarda respaldo y puede restaurar. El ejecutable se genera para una base compatible de HMW y se entrega aparte del ZIP del código fuente. Quien usa ese paquete no necesita construir el menú ni ejecutar PowerShell.

[Cómo usar y generar el instalador](docs/INSTALADOR-WINDOWS.md).

## ¿Es tu primera instalación?

Seguí la **[guía paso a paso para principiantes en Windows](docs/GUIA-PRINCIPIANTES.md)**. Explica cómo encontrar la carpeta del juego, hacer un respaldo, copiar los archivos, configurar mapas, abrir F12 y probar la votación. Incluye instrucciones distintas para la PC que crea la partida y las que solo se conectan.

Necesitás el paquete del menú ya construido para tu versión de HMW: el ZIP del código fuente no lo incluye. La guía indica este requisito antes de copiar archivos.

## Funciones

- **F12:** ventana sin scroll, selectores por flechas, cambios de mapa/modo, reinicio, rotacion, expulsion y controles de bots. Los movimientos se bloquean mientras esta abierta.
- **Configuracion opcional:** cargar `server.cfg` antes del mapa y modo elegidos.
- **Bots:** objetivo de poblacion, minimo configurable y plazas reservadas para humanos.
- **CTF:** modelos visibles en las bases de mapas originales; conserva captura, devolucion y puntuacion nativas.
- **Votacion:** al terminar la partida, mapas y modos de la rotacion, CTF preseleccionado, sin voto automatico; sin votos continua la rotacion y una eleccion conserva su cursor.

## Instalacion

1. Tener el juego y HMW instalados. Este repositorio no contiene ejecutables ni archivos originales del juego.
2. Construir el paquete del menu con los recursos de tu instalacion: [Construccion de la interfaz](docs/BUILD.md).
3. Con HMW cerrado, ejecutar el [instalador](tools/Install.ps1). Guarda respaldo y un manifiesto para restaurar.
4. Copiar `config/server.example.cfg` a la carpeta del juego como `server.cfg`, revisar la rotacion y agregar tus GUIDs si usas servidor dedicado.
5. En la consola del cliente: `bind F12 "toggle lan_admin_request 0 1"`. Guardar la configuracion desde el propio juego. El instalador no sobrescribe las teclas.

Ejemplo PowerShell, desde esta carpeta:

```powershell
pwsh -File tools/Install.ps1 -GameDir 'D:\Juegos\MWR' -UiPackage '.\build\hmw_pre_gfx.ff'
```

Todas las PCs que votan necesitan el mismo paquete de interfaz. Los scripts GSC y `server.cfg` se necesitan en la PC que aloja la partida; usar `-ClientOnly` al instalar en las otras PCs.

Ver también [servidor dedicado: instalación y diagnóstico](docs/DEDICADO.md). El instalador 0.1.3-preview incluye las dos rutas de scripts y la compatibilidad con el controlador antiguo de bots. Las últimas correcciones remotas siguen pendientes de prueba dentro del juego.

## Uso

Para una partida privada, abrir F12, elegir mapa/modo, activar **Cargar server.cfg: Si** y confirmar. Para un dedicado, copiar el lanzador de `config/` junto a `hmw-mod.exe` y ejecutarlo despues de configurar el servidor.

La votacion se activa con `set lan_vote_enable 1` y dura `lan_vote_time` segundos (10–60; ejemplo: 20). Terminar la partida por tiempo o puntuacion para probarla; salir con Leave Game no reemplaza el final normal.

[Configuracion](docs/CONFIGURATION.md) · [Estado y pruebas](docs/STATUS.md) · [Garena](optional/garena/README.md) · [Creditos](THIRD_PARTY.md)

## Desarrollo

```text
npm install
npm test
```

Las pruebas simulan la interfaz y su protocolo. La compilacion GSC y la verificacion de paquetes se hacen con herramientas externas. No sustituyen una prueba real con varias PCs.

## Alcance

Solo se publica el codigo del proyecto y las instrucciones. Los fastfiles, mapas completos, modelos, texturas, ejecutables y herramientas externas se obtienen por separado. La adaptacion de Garena requiere los archivos originales del mapa; ver su documentacion.

Licencia MIT para el codigo original de este repositorio. No es un producto oficial de Activision, Raven, Infinity Ward ni HorizonMW.

[Historial de versiones](docs/CHANGELOG.md). El ejecutable actual se genera como HMW-LAN-Tools-Setup-0.1.3-preview.exe; la publicación del binario en una Release sigue pendiente.

## Consola RCON externa para Windows

La **[HMW LAN Console 0.1.1-preview](external-console/README.md)** permite guardar varios servidores dedicados, consultar mapa/modo/jugadores y administrar partidas sin abrir F12. Incluye perfiles con nombre, exportación `.cfg`, bots, votación, rotación y catálogo local automático de imágenes por mapa.

[Guía de la consola RCON](docs/RCON.md) · [Fuentes y compilación](external-console/README.md).

Su versión es independiente de la del instalador del mod. El ZIP de fuentes no incluye ejecutables, credenciales ni imágenes del juego. Las últimas funciones siguen en prueba contra servidores reales.

# Guía de instalación para principiantes: Windows

**Si recibiste `HMW-LAN-Tools-Setup.exe`, empezá por la [guía del instalador con ventana](INSTALADOR-WINDOWS.md).** Ese paquete ya incluye el menú: elegís la carpeta del juego y el tipo de instalación. Los pasos de copia manual de esta página son para instalar desde los archivos del proyecto.

Esta guía explica cómo agregar HMW LAN Tools a un juego que ya tenés instalado. No necesitás saber programar para seguir la instalación manual.

**Primero necesitás que Modern Warfare Remastered con HMW funcione normalmente.** Este proyecto agrega funciones a HMW; no instala el juego ni convierte una instalación sin HMW en una instalación con HMW.

## Antes de empezar: qué archivos necesitás

Necesitás estas dos cosas:

| Archivo o carpeta | Para qué sirve | De dónde sale |
| --- | --- | --- |
| El ZIP de este repositorio, extraído en una carpeta | Contiene los scripts y la configuración de ejemplo | Botón **Code → Download ZIP** de GitHub |
| Un `hmw_pre_gfx.ff` construido con la interfaz de este proyecto y compatible con tu versión de HMW | Permite ver el panel F12 y la ventana de votación | Se construye siguiendo [BUILD.md](BUILD.md), usando los recursos de la instalación correspondiente |

**El ZIP de GitHub contiene código fuente: no incluye ese paquete `.ff` listo para instalar.** El archivo original con el mismo nombre que ya trae el juego tampoco contiene nuestro menú.

Si todavía no tenés el paquete construido, pedile a quien prepara el mod que lo genere para tu versión de HMW. Si querés construirlo vos, seguí el [procedimiento técnico](BUILD.md). Preparar ZoneTool requiere conocimientos adicionales; no es un paso automático del instalador.

**Punto de control:** no sigas con la copia al juego hasta tener el paquete correcto. Copiar solamente los scripts no instala la interfaz.

## 1. Elegí qué PC estás preparando

| Tu caso | Qué vas a instalar |
| --- | --- |
| Vas a crear la partida, aunque también juegues en esa misma PC | Menú + cuatro scripts + configuración del servidor |
| Otra persona crea la partida y vos solo vas a entrar | Solo el menú; después seguí la sección «Otras PCs» |

La PC que **crea la partida** también se llama **host**. No necesitás una computadora separada para ser host: podés alojar y jugar en la misma.

## 2. Comprobá que el juego abre sin el mod

1. Abrí HMW como lo hacés normalmente.
2. Entrá a una partida privada con un mapa que ya tengas.
3. Comprobá que podés entrar y moverte.
4. Salí y **cerrá HMW completamente** antes de instalar.

Si el juego ya falla en esta prueba, primero hay que resolver ese problema. Anotá también tu versión de HMW para compararla con la del paquete del menú.

## 3. Encontrá la carpeta correcta del juego

1. Buscá el acceso directo desde el que abrís HMW.
2. Usá **Abrir la ubicación del archivo**, si esa opción aparece. Si el acceso directo abre un lanzador, buscá en ese lanzador la ubicación donde está instalado el juego.
3. Dentro de la carpeta del juego tenés que encontrar **`hmw-mod.exe`**.

En esta guía vamos a usar esta carpeta de ejemplo:

```text
D:\Juegos\MWR
```

**En tu PC puede ser otra**, por ejemplo `E:\Games\MWR`. Usá siempre tu ubicación real. La carpeta que contiene `hmw-mod.exe` será «la carpeta del juego» en los siguientes pasos.

No copies los archivos a Documentos, Descargas o la carpeta del lanzador si ahí no está instalado el juego.

## 4. Descargá y extraé el proyecto

1. Entrá a [hmw-lan-tools](https://github.com/MatiasGrupoN/hmw-lan-tools).
2. Hacé clic en **Code** y después en **Download ZIP**. Si el repositorio es privado, necesitás entrar con una cuenta que tenga acceso.
3. Buscá el ZIP en Descargas.
4. Hacé clic derecho sobre el ZIP y elegí **Extraer todo**.
5. Abrí la carpeta extraída hasta ver `README.md` y las carpetas `scripts`, `config`, `tools` y `ui_scripts`.

Desde ahora llamaremos a esa ubicación **la carpeta del proyecto**. No es la misma que la carpeta del juego.

Activá la opción **Extensiones de nombre de archivo** del Explorador de Windows. Así vas a poder distinguir un archivo `.cfg` de uno `.txt` al renombrarlo.

## 5. Guardá una copia antes de reemplazar archivos

1. Creá una carpeta aparte, por ejemplo `Documentos\Respaldo-HMW-antes-del-mod`.
2. Desde la carpeta del juego, guardá ahí una copia de `hmw-mod\zone\hmw_pre_gfx.ff`.
3. Si ya tenés un `server.cfg`, guardá también una copia.
4. Si ya existen los scripts con los nombres del paso 7, guardá una copia antes de reemplazarlos.

Son **copias**: los originales todavía quedan en el juego. Conservá el respaldo para poder volver atrás.

## 6. Copiá el paquete del menú

1. Buscá el `hmw_pre_gfx.ff` construido para este proyecto, que obtuviste al comienzo.
2. Copialo.
3. Abrí la carpeta del juego y entrá a `hmw-mod\zone`.
4. Pegalo en esa carpeta.
5. Aceptá reemplazar el archivo existente después de haber hecho el respaldo.

Con la ruta de ejemplo, el resultado debe ser:

```text
D:\Juegos\MWR\hmw-mod\zone\hmw_pre_gfx.ff
```

No cambies el nombre del archivo. No alcanza con copiar la carpeta `ui_scripts` del proyecto al juego: en la versión usada para este proyecto, la interfaz se carga desde el paquete `.ff`.

## 7. Copiá los cuatro scripts en la PC que crea la partida

1. En la **carpeta del proyecto**, abrí `scripts\mp`.
2. Copiá estos cuatro archivos:

```text
lan_admin.gsc
lan_bots.gsc
lan_ctf_visuals.gsc
lan_mapvote.gsc
```

3. En la **carpeta del juego**, abrí `hmw-mod\user_scripts\mp`.
4. Si falta `user_scripts` o `mp`, creá esas carpetas con esos nombres, una dentro de la otra.
5. Pegá los cuatro archivos. Si ya existían, deben estar respaldados antes de reemplazarlos.

El resultado debe quedar así:

```text
D:\Juegos\MWR\
  hmw-mod.exe
  hmw-mod\
    zone\
      hmw_pre_gfx.ff
    user_scripts\
      mp\
        lan_admin.gsc
        lan_bots.gsc
        lan_ctf_visuals.gsc
        lan_mapvote.gsc
```

No los abras con doble clic: el juego los lee directamente. Tampoco copies una segunda carpeta `mp` dentro de la primera por error.

## 8. Creá tu archivo server.cfg

Si ya tenés una configuración propia que querés conservar, guardala aparte y comparala con el ejemplo antes de reemplazarla. Para una primera prueba, podés usar el ejemplo después de respaldar la anterior.

1. En la carpeta del proyecto, abrí `config`.
2. Copiá `server.example.cfg`.
3. Pegalo en la carpeta del juego, **junto a `hmw-mod.exe`**.
4. Renombrá la copia a **`server.cfg`**.

Con la ruta de ejemplo:

```text
D:\Juegos\MWR\server.cfg
```

Comprobá que no se llame `server.cfg.txt` ni `server.example.cfg`.

## 9. Elegí una rotación con mapas que tengas instalados

**Rotación** significa el orden de mapas y modos que seguirá el servidor cuando nadie vote otra opción.

El ejemplo del repositorio incluye Garena y otros mapas. **Garena no viene incluido en este repositorio**: no lo uses en la rotación si todavía no lo tenés instalado.

Para una primera prueba con mapas originales:

1. Hacé clic derecho sobre `server.cfg` y abrilo con el Bloc de notas.
2. Presioná **Ctrl + F** y buscá `set sv_maprotation `.
3. Encontrá la línea larga que empieza con ese nombre. No es la línea `sv_maprotationcurrent`.
4. Reemplazá toda esa línea por esta, siempre que tengas esos tres mapas:

```cfg
set sv_maprotation "gametype ctf map mp_convoy gametype ctf map mp_bog gametype ctf map mp_pipeline"
```

5. Guardá con **Ctrl + S** y cerrá el Bloc de notas.

| Nombre dentro del juego | Nombre que usa la configuración |
| --- | --- |
| Ambush | `mp_convoy` |
| Bog | `mp_bog` |
| Pipeline | `mp_pipeline` |

En esa línea, `gametype ctf` significa **Capturar la Bandera** y `map` indica el mapa. Para ofrecer también otros modos en la votación, podés agregarlos en la rotación; por ejemplo:

```cfg
set sv_maprotation "gametype ctf map mp_convoy gametype war map mp_bog gametype dom map mp_pipeline"
```

`war` es Duelo por Equipos y `dom` es Dominación. El menú de votación seguirá abriendo con CTF seleccionado. Para empezar, recomendamos probar la primera rotación, toda en CTF.

## 10. Revisá las opciones básicas

El ejemplo ya incluye estas opciones. No hace falta agregarlas por duplicado; podés buscarlas y cambiar sus valores:

```cfg
set lan_admin_enable "1"
set lan_bots_enable "1"
set lan_bots_quota "8"
set lan_bots_minimum "2"
set lan_bots_reserve "2"
set lan_vote_enable "1"
set lan_vote_time "20"
```

Qué significan:

- `1` activa y `0` desactiva las opciones que son de encendido/apagado.
- `lan_bots_quota 8` busca una población de **humanos + bots igual a 8**, sujeta al espacio disponible. No significa ocho bots más los humanos.
- `lan_bots_minimum 2` busca mantener al menos dos bots mientras haya espacio.
- `lan_bots_reserve 2` deja dos plazas libres para jugadores humanos.
- `lan_vote_time 20` da veinte segundos para votar al terminar cada partida.

Para esta primera prueba vas a alojar y jugar en la misma PC. El host local ya está autorizado para F12. La autorización de administradores de un servidor dedicado se configura aparte; **no copies el identificador de otra persona**. Ver [CONFIGURATION.md](CONFIGURATION.md).

## 11. Asigná F12 dentro del juego

1. Abrí HMW.
2. Abrí la consola del juego con la tecla que tengas configurada para ella. Según el teclado puede ser la tecla debajo de Esc; si no abre, revisá la asignación de consola de tu instalación de HMW.
3. Escribí o pegá esta línea y presioná **Enter**:

```text
bind F12 "toggle lan_admin_request 0 1"
```

4. Cerrá la consola con la misma tecla con la que la abriste.

**F12 abre el panel de administración del mod.** La consola donde escribiste el comando es otra ventana diferente. Asigná F12 en cada PC donde un administrador vaya a usarlo; no lo necesitan los jugadores que solo votan.

## 12. Iniciá la primera partida

1. Desde HMW, creá una partida en **Private Match** con un mapa original que tengas.
2. Entrá a la partida y esperá a poder mover al personaje.
3. Presioná **F12**.
4. En **Mapa**, usá las flechas para elegir **Ambush**, por ejemplo. Si aparece Garena primero y no lo instalaste, seguí pasando hasta un mapa que sí tengas.
5. En **Modo de juego**, elegí **Capture The Flag**.
6. En **Cargar server.cfg**, elegí **Sí**.
7. Pulsá **Aplicar mapa y modo**.
8. Pulsá **Confirmar y ejecutar**.
9. Esperá a que termine de cargar el mapa.

El mod carga `server.cfg` primero y después aplica el mapa y modo que elegiste. Por eso, seleccionar Ambush no debería cambiar a otro mapa solamente porque la rotación empiece por uno distinto.

Cuando la ventana F12 está abierta, el personaje debe quedarse quieto y el mouse debe manejar el menú. Al cerrarla, volvés a controlar al personaje.

## 13. Probá los bots y las banderas

- En CTF, buscá las dos bases y comprobá que las banderas se vean.
- Abrí F12 y revisá la sección **BOTS**.
- Elegí los valores con las flechas y pulsá **Aplicar bots**. Cambiar una flecha por sí solo no aplica los valores.
- Esperá unos segundos para que el controlador ajuste la cantidad; no crea todos los bots de una sola vez.

**Atención a la configuración:** si más tarde volvés a aplicar mapa y modo con **Cargar server.cfg: Sí**, se leerán otra vez los valores de bots guardados en ese archivo. Si querés conservar tus ajustes actuales del panel, dejá esa opción en **No** para ese cambio.

Los últimos ajustes de bots y reapertura del panel todavía necesitan confirmación dentro del juego. Si algo no funciona, consultá la tabla de problemas de abajo y el [estado de las pruebas](STATUS.md).

## 14. Probá la votación al finalizar

1. Jugá hasta que la partida termine por tiempo o puntuación.
2. **No uses Leave Game para esta prueba**: esa opción sirve para salir.
3. Debería aparecer la ventana de votación.
4. Elegí mapa y modo con las flechas.
5. Pulsá **Votar mapa y modo** para enviar tu voto. Podés volver a elegir y votar antes de que termine el contador.

El modo inicial de esa ventana es **Capturar la Bandera**. Dejarlo seleccionado no emite un voto automáticamente.

- Si hay votos, se carga la combinación ganadora.
- Si nadie vota, se carga la siguiente entrada pendiente de la rotación.
- Si gana una opción votada, la rotación queda guardada para la próxima ocasión sin votos.
- Al terminar la siguiente partida, debe aparecer otra votación, otra vez con CTF preseleccionado.
- Los bots no votan. Los empates se resuelven como indica [CONFIGURATION.md](CONFIGURATION.md).

La votación completa y la prueba entre varias PCs figuran todavía como pendientes de confirmación real. Que la interfaz pase las pruebas automáticas no garantiza que todas las instalaciones se comporten igual.

## 15. Prepará las otras PCs que van a entrar

En cada PC que **solo juega**:

1. Comprobá que su HMW funciona y que usa una versión compatible con el paquete del menú.
2. Cerrá HMW.
3. Guardá una copia de su `hmw-mod\zone\hmw_pre_gfx.ff` original.
4. Copiá el paquete del menú compatible a esa misma ubicación, como en el paso 6.
5. Abrí HMW y conectate a la partida usando el método LAN que ya uses con HMW.

En esas PCs no hace falta copiar los cuatro scripts ni `server.cfg` para participar en la votación: eso lo maneja el host. **Si una PC también va a crear partidas, instalale la parte de host.**

Si no podés conectarte, primero verificá que ambas PCs puedan jugar juntas en HMW normalmente. Este mod no configura la red ni el método de conexión.

## 16. Opción adicional: servidor dedicado

Para la primera instalación es más sencillo probar Private Match. Cuando eso funcione, podés preparar el dedicado:

1. Usá una PC con la instalación completa de host de esta guía. Copiá también los cuatro GSC a hmw-mod\zone\user_scripts\mp para que los encuentre el dedicado. El instalador 0.1.3 y el script Install.ps1 actual lo hacen automáticamente.
2. Copiá `config\INICIAR-SERVIDOR-LAN.cmd` del proyecto a la carpeta del juego, junto a `hmw-mod.exe` y `server.cfg`.
3. Revisá que la primera entrada de la rotación sea un mapa instalado.
4. Ejecutá el `.cmd` para iniciar el servidor.
5. Entrá desde el cliente con el método de conexión LAN de HMW.

No hace falta activar F12 para que el dedicado lea `server.cfg`: el lanzador ya lo hace. Si querés administrar remotamente, configurá tus propios GUIDs siguiendo [CONFIGURATION.md](CONFIGURATION.md). La administración remota todavía necesita pruebas adicionales.

Para actualizar desde versiones anteriores y revisar el controlador de bots, seguí [la guía del dedicado](DEDICADO.md).

## 17. Problemas comunes

| Qué ves | Qué revisar |
| --- | --- |
| Windows pregunta con qué abrir un `.gsc` | No hay que abrirlo: copialo a `hmw-mod\user_scripts\mp` |
| No aparece el menú F12 | Revisá la asignación de la tecla, el paquete `.ff` correcto, los cuatro scripts en la PC host y que estés dentro de una partida |
| El movimiento queda quieto pero el menú no se ve | Cerrá y reiniciá HMW. No sigas aplicando opciones a ciegas; reportá la versión de HMW y el registro del fallo |
| El juego falla después de reemplazar el menú | Restaurá tu `.ff` anterior y comprobá que el paquete construido corresponda a tu versión |
| No carga `server.cfg` | Comprobá el nombre completo y que esté junto a `hmw-mod.exe`, no dentro de `config` ni como `.txt` |
| No carga Garena | El mapa no está incluido: elegí uno instalado o instalá Garena por separado |
| No aparecen bots | Comprobá `lan_bots_enable`, cuota, mínimo, espacio disponible y que pulsaste Aplicar bots. La corrección más reciente aún necesita pruebas reales |
| Los ajustes de bots vuelven a los anteriores | Revisá si cargaste otra vez `server.cfg`; ese archivo vuelve a establecer sus valores |
| No aparece la votación | Verificá que cargaste la configuración con `lan_vote_enable 1`, que la rotación tenga mapas válidos y que la partida terminó normalmente |
| Un jugador no ve la ventana de votación | Esa PC también necesita el paquete del menú compatible |
| Un mapa aparece en la lista pero no carga | La lista no instala mapas. Verificá que ese mapa exista en esa PC |

Para reportar un problema, indicá la versión de HMW, el mapa, el modo y los pasos que hiciste. Si compartís registros, quitá claves de RCON, contraseñas y otros datos privados.

## 18. Cómo volver a la instalación anterior

Si instalaste copiando archivos con esta guía:

1. Cerrá HMW completamente.
2. Copiá tu `hmw_pre_gfx.ff` del respaldo a `hmw-mod\zone`, reemplazando el del mod.
3. Restaurá tu `server.cfg` anterior, si tenías uno. Si lo creaste por primera vez para este mod, retiralo de la carpeta del juego y guardalo con el respaldo.
4. Para los cuatro scripts del paso 7: restaurá sus copias anteriores si ya existían. Si eran nuevos, quitá únicamente esos cuatro archivos que agregaste.
5. No borres toda la carpeta `user_scripts`: puede contener otros mods.
6. Abrí HMW y probá un mapa normal.

Si instalaste con `Install.ps1`, usá su respaldo con `Restore.ps1`, como indica [BUILD.md](BUILD.md). No mezcles los dos tipos de respaldo sin revisar qué archivos guardó cada uno.

## Alternativa: usar el instalador de PowerShell

La instalación manual anterior evita usar comandos de Windows. Si preferís el instalador del proyecto, necesitás [PowerShell 7 para Windows](https://learn.microsoft.com/es-es/powershell/scripting/install/installing-powershell-on-windows). No es lo mismo que Windows PowerShell 5.1.

El instalador **también necesita el paquete del menú ya construido**. Node.js no hace falta para copiar archivos con el instalador; se usa para construir la interfaz y ejecutar las pruebas. Su descarga oficial está en [nodejs.org](https://nodejs.org/es/download).

1. Cerrá HMW.
2. En el menú Inicio, abrí **PowerShell 7**.
3. Entrá a la carpeta del proyecto. En este ejemplo la extrajiste en `D:\Mods\hmw-lan-tools-main`:

```powershell
Set-Location -LiteralPath 'D:\Mods\hmw-lan-tools-main'
```

4. Ejecutá una de las siguientes opciones, cambiando las rutas por las de tu PC. Cada bloque contiene un solo comando:

**PC que crea partidas:** copia menú, cuatro scripts y configuración de ejemplo. Si existía `server.cfg`, lo respalda y después lo reemplaza por el ejemplo; revisá la rotación antes de jugar.

```powershell
pwsh -File .\tools\Install.ps1 -GameDir 'D:\Juegos\MWR' -UiPackage 'D:\Mods\Paquete-menu\hmw_pre_gfx.ff' -InstallConfig
```

**PC que solo entra a partidas:** copia únicamente el menú.

```powershell
pwsh -File .\tools\Install.ps1 -GameDir 'D:\Juegos\MWR' -UiPackage 'D:\Mods\Paquete-menu\hmw_pre_gfx.ff' -ClientOnly
```

5. Al terminar debería aparecer `Installed. Backup:` seguido de la carpeta de respaldo.
6. Continuá desde la configuración de mapas y la asignación de F12 de esta guía.

Si `pwsh` no se reconoce, revisá la instalación de PowerShell 7 y abrí una terminal nueva. Si Windows bloquea el script o no permite escribir en esa carpeta, podés usar la instalación manual; no hace falta cambiar políticas de seguridad para seguir esta guía.

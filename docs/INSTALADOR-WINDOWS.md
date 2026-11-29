# Instalador para Windows (.exe)

`HMW-LAN-Tools-Setup.exe` instala el mod con una ventana: elegís dónde está el juego y pulsás **Instalar / actualizar**. El paquete incluye la interfaz ya construida y los scripts; quien lo instala no necesita Node.js, ZoneTool ni PowerShell.

Esta versión de prueba está preparada para **HMW 1.6.7**, con la base de archivos comprobada durante el desarrollo. Verifica los archivos de HMW y del menú antes de reemplazarlos. Si encuentra otra versión o un menú modificado que no reconoce, se detiene.

El `.exe` se entrega como paquete aparte. El ZIP del código fuente de GitHub no incluye el ejecutable ni el fastfile original del juego. El instalador usa .NET Framework 4.8 en Windows de 64 bits y no tiene firma digital de editor.

## Instalar: paso a paso

1. Comprobá que el juego con HMW funcione normalmente y cerralo por completo.
2. Abrí **HMW-LAN-Tools-Setup.exe**.
3. Pulsá **Buscar** y elegí la carpeta donde está **hmw-mod.exe**. No elijas la carpeta de Descargas ni la del lanzador si ahí no está el juego.
4. Elegí una opción:
   - **Voy a crear partidas (host):** instala el menú y los cuatro scripts del servidor.
   - **Solo voy a entrar a partidas:** instala únicamente el menú para ese cliente.
5. Si sos host, revisá las casillas:
   - **Preparar server.cfg:** conserva el contenido y los ajustes existentes, y agrega los valores del mod que falten. Si no existe, crea una configuración inicial.
   - **Asignar F12 al panel:** conserva las otras teclas y respalda la asignación anterior de F12.
   - **Activar votación:** establece `lan_vote_enable` según esta casilla. Los otros valores de la configuración que ya existan se conservan. Esta casilla solo se aplica cuando está activado Preparar server.cfg.
6. Pulsá **Instalar / actualizar** y esperá el mensaje de finalización.

El instalador hace un respaldo dentro de `hmw-lan-backups`, en la carpeta del juego. Si ocurre un error mientras copia, intenta volver a los archivos anteriores. Una instalación repetida sin cambios pendientes no crea otro respaldo.

No modifica `hmw-mod.exe`, no descarga archivos por Internet, no cambia la configuración de red y no incluye Garena. Para una configuración nueva, la rotación usa Ambush, Bog y Pipeline en CTF. Si ya tenías otra rotación, conserva la tuya: comprobá que sus mapas estén instalados.

## Después de instalar

1. Abrí HMW y creá una partida privada con un mapa instalado.
2. Entrá al mapa y pulsá **F12**.
3. Elegí mapa y modo.
4. Seleccioná **Cargar server.cfg: Sí**.
5. Pulsá **Aplicar mapa y modo → Confirmar y ejecutar**.

Para el dedicado, usar el lanzador del proyecto con la configuración preparada. El instalador no agrega automáticamente a nadie como administrador remoto; los GUIDs se configuran en el servidor. Ver [CONFIGURATION.md](CONFIGURATION.md).

Para probar la votación, dejá terminar la partida por tiempo o puntuación. No uses Leave Game como sustituto del final de partida.

Los últimos ajustes de bots, reapertura de F12 y votación entre varias PCs siguen necesitando pruebas reales. El instalador facilita la copia y configuración, pero no cambia ese estado de validación. Ver [STATUS.md](STATUS.md).

## Otras PCs

Ejecutá el mismo instalador compatible en cada PC que vaya a votar y elegí **Solo voy a entrar a partidas**. Si una de esas PCs también va a alojar, instalala como host.

## Restaurar

1. Cerrá HMW.
2. Abrí nuevamente el instalador.
3. Elegí la misma carpeta del juego.
4. Pulsá **Restaurar respaldo**.
5. Revisá la carpeta de respaldo que indica la ventana y confirmá.

Restaura la última instalación de este `.exe`. Los archivos que existían vuelven a su contenido anterior; los que agregó el instalador se retiran. El respaldo se conserva. No borra carpetas completas ni toca otros mods.

Si detecta que algún archivo cambió después de instalar, se detiene antes de restaurar para conservar tus cambios. Por ejemplo, HMW puede volver a guardar el archivo de teclas. En ese caso, revisá el respaldo y restaurá manualmente solo lo necesario; no reemplaces una configuración nueva sin guardarla antes.

Los respaldos del instalador PowerShell y los de este `.exe` son distintos. Cada uno se restaura con su herramienta correspondiente.

## Si aparece un error

| Mensaje o situación | Qué hacer |
| --- | --- |
| La carpeta no contiene hmw-mod.exe | Volvé a Buscar y elegí la carpeta donde está instalado HMW |
| La versión no coincide | Se necesita construir un instalador para esa base de HMW; no se reemplazan los archivos |
| El menú existente no se reconoce | Puede ser otro mod o versión. Conservá ese menú y revisá la compatibilidad antes de reemplazarlo |
| HMW está abierto | Cerrá el juego y volvé a intentar |
| No hay permisos para escribir | Revisá los permisos de esa carpeta; una instalación en una carpeta protegida puede necesitar ejecutar el instalador como administrador |
| Un archivo cambió después de instalar | Guardá esos cambios y revisá el respaldo antes de restaurar manualmente |

## Para quienes generan el instalador

El código está en `installer/` y el script de construcción es `tools/Build-Installer.ps1`. Se necesita Windows, PowerShell 7 para construir, el compilador de .NET Framework y el paquete UI comprobado.

```powershell
pwsh -File tools/Build-Installer.ps1 -UiPackage '.\build\hmw_pre_gfx.ff' -RunTests
```

Genera `dist/HMW-LAN-Tools-Setup.exe` y `dist/SHA256SUMS.txt`. El ejecutable contiene los recursos comprimidos y verifica sus hashes al abrirse. No necesita descargar nada para instalar.

`installer/compatibility.xml` identifica el paquete UI, la base de HMW y los menús que acepta reemplazar. Al soportar otra versión, revisar la construcción de UI y actualizar esas huellas; no eliminar la comprobación para aceptar cualquier base.

Las pruebas usan carpetas ficticias y comprueban host/cliente, conservación de configuración y codificación de teclas, instalación repetida, respaldo, restauración exacta, cambios posteriores, errores de copia, respaldo dañado y límites de rutas. También comprueban que los controles entren en la ventana. No ejecutan el juego.

## Actualización 0.1.3-preview

Las fuentes del instalador ahora instalan los scripts de host también en hmw-mod/zone/user_scripts/mp para el dedicado. Si reconocen el controlador antiguo zone/scripts/mp/spawbot.gsc por serverBotFill() y spawnBots(11), lo respaldan y sustituyen por el desactivador propio de compat/spawbot.gsc. La restauración devuelve el original. No se modifican controladores desconocidos. Cerrá cliente y dedicado antes de actualizar.

El ejecutable debe construirse con el paquete UI correspondiente a esta revisión; el ejecutable 0.1.2 anterior no se actualiza al descargar las fuentes nuevas. La publicación de una nueva Release descargable sigue pendiente. Ver [dedicado](DEDICADO.md).


## Nombre y seguimiento de versiones

El generador usa la versión de installer/compatibility.xml en el nombre: HMW-LAN-Tools-Setup-0.1.3-preview.exe. Las propiedades del ejecutable muestran 0.1.3.0 y la versión informativa 0.1.3-preview. SHA256SUMS.txt identifica el archivo exacto. Conservá cada versión con su nombre; no renombres una compilación antigua como si fuera nueva. Cada actualización debe incrementar compatibility.xml y AssemblyInfo.cs antes de compilar.

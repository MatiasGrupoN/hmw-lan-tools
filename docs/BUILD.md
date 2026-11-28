# Construccion local de la interfaz

Si querés instalar el mod sin construirlo vos, empezá por la [guía para principiantes](GUIA-PRINCIPIANTES.md). Esta página es el procedimiento técnico para preparar el paquete del menú.

Requiere Node.js y PowerShell 7, un ZoneTool compatible con H1 y un workspace de ZoneTool que ya pueda cargar los recursos de tu juego. El repositorio no suministra esos ejecutables, DLLs, fastfiles base ni una instalacion de ZoneTool. No sirve copiar solo zonetool.exe a una carpeta vacia.

La version utilizada durante el desarrollo tenia soporte para H1, comandos `dumpzone h1`, `buildzone` y `-verifyzone`. Otras versiones deben verificarse por separado. No se requiere modificar ni excluir el antivirus como parte de este proyecto.

1. Preparar el workspace siguiendo las instrucciones del ZoneTool que uses, con los recursos de tu instalacion de HMW/juego.
2. Extraer **tu** hmw_pre_gfx.ff mediante `dumpzone h1 hmw_pre_gfx`. Guardar el directorio `dump/hmw_pre_gfx`, incluido su CSV.
3. Usar un workspace de construccion sin proyecto previo `zonetool/hmw_pre_gfx` ni `zone_source/hmw_pre_gfx.csv`. El script se detiene si existen, para evitar sobrescribir tu trabajo.
4. Ejecutar, desde este repositorio:

```powershell
pwsh -File tools/Build-UI.ps1 -ZoneTool 'D:\ZoneTool\zonetool.exe' -Workspace 'D:\ZoneTool\workspace' -Dump 'D:\ZoneTool\original-dump\hmw_pre_gfx'
```

El proceso conserva los recursos originales, agrega `ui_scripts/lan_admin/__init__.lua`, compensa la columna vacia del importador en cuatro CSV, construye, verifica y vuelve a extraer el paquete. Exporta `build/hmw_pre_gfx.ff` solo si los recursos originales mantienen sus SHA-256 y el Lua agregado coincide exactamente.

Se registra un manifiesto de hashes en el workspace. Si cambias la version de HMW, reconstruir y revisar el resultado; no reutilizar a ciegas un fastfile de otra version.

Para preparar y verificar manualmente:

```text
node tools/prepare-ui-build.mjs --dump <dump-original> --workspace <workspace>
# ZoneTool: buildzone hmw_pre_gfx
# Copiar zone/hmw_pre_gfx.ff tambien a la raiz del workspace (hacer respaldo del anterior).
# ZoneTool: -verifyzone hmw_pre_gfx
# ZoneTool: dumpzone h1 hmw_pre_gfx
node tools/verify-ui-build.mjs <workspace>
```

La instalacion de clientes usa el mismo fastfile construido con `tools/Install.ps1 -GameDir ... -UiPackage ... -ClientOnly`.

Para restaurar, con el juego cerrado:

```powershell
pwsh -File tools/Restore.ps1 -BackupDir 'D:\Juegos\MWR\hmw-lan-backups\<respaldo>'
```

El restaurador se detiene si detecta que un archivo fue modificado despues de la instalacion.

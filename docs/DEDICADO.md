# Servidor dedicado LAN

Estas instrucciones corresponden al código y al instalador 0.1.3-preview. Las últimas correcciones remotas todavía requieren prueba real; ver [estado](STATUS.md).

1. Cerrá tanto el juego como el servidor antes de instalar o actualizar.
2. Instalá como **host**, aunque el servidor no tenga un jugador local. El instalador actual y tools/Install.ps1 copian los cuatro scripts a ambas rutas:

   - hmw-mod/user_scripts/mp: partida privada.
   - hmw-mod/zone/user_scripts/mp: dedicado.

   Si copiás a mano, copiá los cuatro archivos de scripts/mp a ambas carpetas, conservando un respaldo de los anteriores.
3. El cliente que va a administrar o votar necesita el paquete UI actualizado, hmw-mod/zone/hmw_pre_gfx.ff. Copiar solo los GSC al servidor no actualiza el menú del cliente. Los binarios 0.1.2 anteriores no incluyen esta actualización.
4. Prepará server.cfg a partir del ejemplo. En tu archivo privado, configurá:

   ```text
   set lan_admin_enable "1"
   set lan_admin_guids "TU_GUID"
   ```

   Reemplazá TU_GUID por el identificador de tu jugador, no por el nombre ni por una IP. Los registros de conexión J;GUID;slot;nombre permiten identificarlo. Varios GUIDs se separan con espacios. No publiques ese archivo con claves o identificadores personales.
5. Copiá config/INICIAR-SERVIDOR-LAN.cmd junto a hmw-mod.exe y ejecutalo. Lee server.cfg y lanza la rotación. Si ya tenés un server.cfg, conservá tus claves y ajustes.
6. Abrí el cliente y conectate a la IP y puerto configurados. En la misma PC podés usar 127.0.0.1. En otra PC, usá la IP LAN del servidor.
7. En la consola del cliente, asigná:

   ```text
   bind F12 "toggle lan_admin_request 0 1"
   ```

8. Dentro de la partida, pulsá F12 y verificá apertura, cierre y una acción. El servidor aplica la autorización; conectarse desde la misma PC no concede permisos por sí solo.

## Bots que entran y son expulsados continuamente

No es el comportamiento esperado. Puede haber dos controladores de población compitiendo. Se encontró la variante antigua Autobots zone/scripts/mp/spawbot.gsc, con serverBotFill() y spawnBots(11). El instalador de host la respalda y coloca la sustitución propia compat/spawbot.gsc. Solo lo hace cuando reconoce esa variante; deja intactos los scripts desconocidos. Restaurar el respaldo devuelve el archivo anterior. Esto no cambia la IA nativa de los bots ni agrega navegación a Garena.

Si instalás a mano, hacé respaldo de ese archivo y sustituílo por compat/spawbot.gsc únicamente si coincide con esa variante. Revisá por separado cualquier otro mod de bots. En Garena debe haber cero bots; en mapas con navegación se usa la cuota configurada de LAN Tools.

## Si F12 no abre

- En el cliente debe aparecer [LAN_ADMIN_UI] dedicated bridge v2 registered. Si no aparece, revisá el paquete del cliente.
- Al pulsar F12 o ejecutar toggle lan_admin_request 0 1, debe registrarse F12 request con el transporte. Para un administrador remoto debe indicar transport=remote y local=false.
- En el registro del servidor debe aparecer mouse backend initialized y, al conectar el administrador, mouse admin registered. Una solicitud recibida registra remote F12 request.
- Si falta el registro del backend, revisá la carpeta del dedicado. Si falta el registro del administrador, revisá su GUID y lan_admin_enable. Si el cliente registra la solicitud pero el servidor no la recibe, conservá ambos registros para continuar el diagnóstico.

No subas registros completos ni tu server.cfg privado a un repositorio público sin quitar sus datos personales.

# Estado de validacion

## Confirmado dentro del juego por el usuario

- Cambio de mapa y modo desde F12 a traves de la consola local.
- Garena carga en CTF: banderas, recogida y capturas.
- Correccion de banderas en Ambush.
- Reiniciar mapa actual.
- Interfaz fija con flechas y mouse, sin scroll.

## Pendiente de confirmacion real

- Ultimos ajustes de reapertura de F12 y creacion de bots desde consola local.
- Selector de carga opcional de server.cfg.
- Votacion completa al terminar partida, continuidad de rotacion y sincronizacion con varias PCs.
- Compatibilidad de banderas con todos los mapas/facciones; se usan los modelos azul Marines y rojo OpFor.
- Administracion/votacion remota en dedicado y conexion/desconexion durante la votacion.

## Verificado sin ejecutar el juego

- Sintaxis Lua 5.1 y compilacion de GSC con stubs de comprobacion de los builtins de HMW. Esos stubs nunca se instalan.
- Pruebas de selectores, confirmaciones, aislamiento de clics, transporte local ordenado, reapertura y votos.
- Construccion y verificacion del paquete UI; los 38 recursos originales de la base utilizada conservaron sus bytes al volver a extraerlos.

## Limitaciones conocidas

- En Garena, el desvanecimiento de sangre puede volver gris toda la escena temporalmente. Sigue pendiente.
- Se observo un aviso de limite de iconos del minimapa en HMW; no se corrige aqui.
- El catalogo de mapas debe corresponder a mapas realmente instalados. Agregar un nombre no instala el mapa.
- Los clientes requieren la interfaz del proyecto; no alcanza con instalar solo el script del servidor.

## Comprobaciones del 28 de noviembre de 2026

- El usuario confirmó votación al terminar Garena y carga de Crash en CTF.
- Los bots se mueven en Crash; en Garena el diagnóstico confirmó cero nodos de navegación. Garena sigue pendiente para bots.
- Una prueba de recuperación de visión instalada por separado en Garena permitió volver del misil.
- Se corrigió la votación que se abría al salir manualmente: se excluyen finales forzados y End Game del host, y se agregó Salir al menú/Esc a la ventana. Pasó pruebas simuladas; falta confirmar esa salida dentro del juego.
- El instalador 0.1.1-preview incluye la corrección de votación. La recuperación experimental de visión de Garena sigue siendo una prueba separada; el instalador no incluye el mapa.

## Garena sin bots (29 de noviembre de 2026)

La prueba de tres nodos fue reconocida por HMW, pero no produjo recorridos útiles. Por decisión del usuario, se restauró el mapa anterior y se retiró la navegación experimental. Garena queda para jugadores humanos, figura como Garena (NoBots) en F12 y votación, y el controlador LAN no agrega bots en ese mapa; retira los que hayan quedado. La configuración de bots se conserva para los demás mapas. La recuperación del misil sigue instalada por separado. El instalador 0.1.2-preview incorpora la etiqueta y la exclusión de bots, sin incluir el mapa.

## Dedicado: actualización del 29 de noviembre de 2026

- El dedicado busca los scripts del proyecto en hmw-mod/zone/user_scripts/mp. La instalación de host ahora copia las mismas versiones allí y en hmw-mod/user_scripts/mp para las partidas privadas.
- F12 transmite el cambio de lan_admin_request al servidor mediante Engine.NotifyServer. El servidor publica el transporte autorizado y valida el GUID; un sv_running antiguo del cliente no debe forzar el canal local.
- La consola del cliente registra dedicated bridge v2 y cada solicitud F12; el servidor registra remote F12 request cuando la recibe.
- Se identificó un controlador Autobots antiguo en zone/scripts/mp/spawbot.gsc que agregaba bots mientras LAN Tools los retiraba. El instalador reconoce esa variante por serverBotFill() y spawnBots(11), respalda el original y coloca una sustitución mínima que desactiva ese controlador. No incluye código de terceros ni reemplaza scripts desconocidos.
- Instalador 0.1.3-preview: comprobaciones automáticas de instalación, copias para dedicado, restauración del controlador antiguo, rollback e interfaz. Las pruebas Lua incluyen transporte remoto con sv_running desactualizado.
- **Todavía falta confirmar dentro del juego las últimas correcciones de F12 y del ciclo de bots en el dedicado.** No se consideran resueltas por las pruebas simuladas. La publicación del ejecutable como Release sigue pendiente.


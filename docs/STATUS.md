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

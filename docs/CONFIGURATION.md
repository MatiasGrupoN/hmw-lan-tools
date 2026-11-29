# Configuracion

El ejemplo esta en [server.example.cfg](../config/server.example.cfg). Copiarlo localmente como server.cfg; no subir claves personales.

| Variable | Ejemplo | Funcion |
| --- | --- | --- |
| lan_admin_enable | 1 | Activa administracion |
| lan_admin_guids | vacio | GUIDs propios separados por espacios; el host local ya esta autorizado |
| lan_admin_maps | mp_convoy mp_bog | Catalogo F12; Garena aparece primero y requiere instalarlo aparte |
| lan_bots_enable | 1 | Bots automaticos |
| lan_bots_quota | 8 | Objetivo de humanos + bots |
| lan_bots_minimum | 2 | Minimo de bots mientras haya espacio |
| lan_bots_reserve | 2 | Plazas libres para humanos |
| lan_vote_enable | 1 | Votacion al final de cada partida |
| lan_vote_time | 20 | Duracion de la votacion, 10–60 segundos |
| sv_maprotation | gametype ctf map mp_convoy ... | Mapas y modos disponibles y orden de respaldo |

La votacion abre con CTF seleccionado, pero no emite un voto hasta pulsar Votar. Solo cuentan humanos conectados. Cada jugador puede cambiar su voto. En empate gana la primera combinacion del catalogo; dentro de cada mapa CTF va primero. Sin votos se consume la siguiente entrada de sv_maprotationcurrent; un resultado votado deja ese cursor pendiente.

El selector Cargar server.cfg solo actua al aplicar mapa y modo. Ese archivo puede cambiar tambien los bots y la rotacion. El modo y mapa elegidos se fijan despues de cargarlo.

Los bots nunca deben expulsar humanos: el controlador limita su objetivo al espacio disponible y elimina solo entidades identificadas como bots. El limite de jugadores sigue dependiendo del motor/HMW.

Para desactivar la votacion durante la sesion: `set lan_vote_enable 0`. Para activarla sin recargar el archivo: `set lan_vote_enable 1` y configurar sv_maprotation antes de terminar la partida.

## Administración de un dedicado

Ver [instalación y diagnóstico del dedicado](DEDICADO.md). Conectarse a 127.0.0.1 no otorga permisos de administrador: agregá el GUID de tu propio jugador a lan_admin_guids en el server.cfg privado y reiniciá el dedicado. El repositorio y el instalador dejan la lista vacía.

No uses varios controladores de población a la vez. La instalación 0.1.3 reconoce el antiguo zone/scripts/mp/spawbot.gsc que usa serverBotFill() y spawnBots(11), lo respalda y lo desactiva. Si tenés otro mod de bots, revisá su configuración por separado. Garena (NoBots) permanece solo para humanos.


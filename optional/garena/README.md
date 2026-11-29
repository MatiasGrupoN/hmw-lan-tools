# Garena (opcional)

**Garena (NoBots): se utiliza para jugadores humanos.** No dispone de una red de navegación completa. El controlador LAN no crea bots aquí y retira los que queden al cambiar de mapa. La prueba experimental de tres nodos fue retirada; no forma parte de esta versión.

El mapa completo y su conversion no se redistribuyen aqui. Se necesitan los archivos originales de mp_garena, una exportacion/conversion compatible de IW3 a H1 y los permisos correspondientes si se comparte el mapa convertido.

Se incluye _garena_ctf.gsc: helper de banderas visibles en el mapa convertido. Llamarlo desde el init del mapa solo en CTF y registrar el rawfile en el CSV de ZoneTool. Declarar como dependencias los modelos h1_flag_mp_domination_usmc_blue, h1_flag_mp_domination_arab_red y tag_origin.

La adaptacion utilizada clono los 78 puntos de Sabotage: 24 aliados de inicio, 24 enemigos de inicio y 30 comunes. Las bases usadas fueron:

| Equipo | Origen | Entidades |
| --- | --- | --- |
| allies | -1790 -984 8 | ctf_zone_allies / ctf_flag_allies |
| axis | 1989 -2905 8 | ctf_zone_axis / ctf_flag_axis |

Las zonas son trigger_radius con radio 96 y altura 148, script_gameobjectname ctf. Las banderas son script_model con modelo tag_origin. Tambien se deben actualizar los registros nativos de spawnList, no solo el texto de entidades.

Hubo correcciones adicionales de modelos, materiales, efectos y geometria especificas de la conversion local. Este helper no convierte por si solo el mapa ni reproduce esas correcciones. El script global lan_ctf_visuals.gsc excluye Garena para evitar duplicar sus callbacks.

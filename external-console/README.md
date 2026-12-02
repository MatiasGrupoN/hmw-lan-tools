# HMW LAN Console · 0.1.1-preview

Aplicación portátil para Windows de 64 bits, independiente del menú F12. Permite guardar varios dedicados HMW, consultar mapa/modo/jugadores, asociar imágenes locales a mapas y guardar perfiles de reglas, bots, votación y rotación. Los perfiles se pueden exportar a `.cfg` o enviar por RCON antes de cargar un mapa.

Leé [LEEME.txt](LEEME.txt) para la conexión inicial y las limitaciones. No modifica ni inicia el juego automáticamente. La primera prueba real la realiza el usuario contra su dedicado.

## Construir y comprobar

En Windows con .NET Framework 4.8 y su compilador `csc.exe`:

```powershell
powershell -File external-console/Build.ps1 -RunTests
```

Genera `dist/HMW-LAN-Console-0.1.1-preview/HMW-LAN-Console-0.1.1-preview.exe`, instrucciones y SHA-256. Las pruebas usan exclusivamente un servidor UDP simulado en un puerto local efímero; no envían órdenes a un servidor real. También se generan vistas de todas las pestañas para revisión visual.

No requiere paquetes NuGet, navegador, servicio web ni credenciales de GitHub. El número de versión de la consola es independiente del instalador del mod (0.1.3-preview).

## Protocolo y límites

Implementación propia a partir del protocolo de los componentes oficiales de HMW:

- [rcon.cpp](https://github.com/HorizonMW/HorizonMW-Client/blob/cf81621e85de85187b1d6f49c5aa0f4460fcab07/src/client/component/rcon.cpp): contraseña seguida del comando; respuesta `print`; RCON se registra en el dedicado.
- [network.cpp](https://github.com/HorizonMW/HorizonMW-Client/blob/cf81621e85de85187b1d6f49c5aa0f4460fcab07/src/client/component/network.cpp): cabecera UDP de cuatro bytes `0xFF`, comando y separador.
- [server_info.cpp](https://github.com/HorizonMW/HorizonMW-Client/blob/cf81621e85de85187b1d6f49c5aa0f4460fcab07/src/client/component/server_info.cpp): la consulta pública no reemplaza la tabla RCON para obtener todos los bots y los slots.

Se consulta `status` y los dvars `g_gametype`, `sv_hostname` y `sv_maxclients`. No se inventan datos de tiempo restante o marcador de equipos. Una respuesta vacía no confirma el efecto de un ajuste. Los scripts LAN Tools deben estar instalados para que funcionen sus variables de bots y votación.

La aplicación no transmite archivos al disco del servidor, no administra servicios, no instala mapas ni descarga imágenes. La exportación `.cfg` es local. La expulsión usa `clientkick` y vuelve a comprobar slot/GUID antes de enviar la orden; su efecto queda pendiente de prueba real en la versión instalada.

Los perfiles son una selección de opciones habituales; opciones nativas adicionales y otros modos requieren validación dentro del juego. Se mantiene el estado `preview` hasta completar esas pruebas.

Los datos se guardan junto al ejecutable en `Data`; la clave opcional se cifra con DPAPI para el usuario de Windows. El repositorio no incluye datos del usuario, contraseñas, imágenes ni recursos del juego.

## Imágenes automáticas (0.1.1)

Al recibir mapname, se busca MapImages/<mapname>.jpg/png/jpeg/bmp junto al ejecutable, con prioridad para Data/MapImages. Las asignaciones manuales conservan prioridad y el botón Usar automática vuelve al catálogo. No hay descarga por RCON ni consultas a servicios de terceros.

Build.ps1 acepta -MapImageDir para agregar un catálogo local al paquete. Los recursos de juego extraídos de la instalación del usuario no se suben al repositorio ni forman parte de las fuentes. ConvertMapImages.cs es una herramienta propia de conversión DDS DXT1/3/5 a JPEG; requiere imágenes DDS obtenidas legalmente con herramientas aparte, y no se ejecuta desde la aplicación. BC7 no está soportado. El paquete local de prueba contiene 50 mapas de la instalación del usuario.

Al actualizar, copiá tu carpeta Data a la nueva carpeta de la consola para conservar conexiones y perfiles. La aplicación sigue sin cambiar rcon_password desde los perfiles.

# Consola RCON externa para Windows

**HMW LAN Console 0.1.1-preview** es una aplicación separada del menú F12 y del instalador del mod. Permite administrar un dedicado sin entrar al juego. Sus fuentes están en [external-console](../external-console/README.md).

## Obtener el ejecutable desde las fuentes

1. Descargá el ZIP del repositorio y extraelo completo.
2. En Windows de 64 bits, comprobá que esté instalado .NET Framework 4.8.
3. Abrí una terminal en la carpeta que contiene el README principal y ejecutá:

   ```powershell
   powershell -File external-console/Build.ps1 -RunTests
   ```

4. Buscá `dist/HMW-LAN-Console-0.1.1-preview/HMW-LAN-Console-0.1.1-preview.exe`.
5. Conservá al lado del ejecutable sus instrucciones y la carpeta `MapImages` si preparaste un catálogo. El código fuente descargado de GitHub no incluye ese catálogo ni un `.exe` precompilado.

No requiere Node.js, NuGet ni instalar un servicio. La compilación utiliza el compilador de .NET Framework de Windows. Las pruebas funcionales usan un servidor UDP simulado en un puerto local efímero; no envían órdenes al juego real. El generador también renderiza las pestañas para revisión visual.

## Preparar el servidor y conectarse

1. Prepará el servidor dedicado como indica [DEDICADO.md](DEDICADO.md).
2. En su `server.cfg` privado, establecé una clave propia:

   ```text
   set rcon_password "TU_CLAVE_SIN_ESPACIOS"
   ```

3. Reiniciá el dedicado. La clave RCON no es la contraseña para entrar a jugar ni el GUID de administrador de F12.
4. Abrí la consola y elegí **Agregar servidor** o **Editar conexión**.
5. Indicá nombre, IP, puerto UDP y contraseña RCON. El valor inicial es `127.0.0.1:27016`; reemplazalo si tu dedicado usa otra IP o `net_port`.
6. Pulsá **Consultar servidor**. La tabla muestra slots, nombres, bots, puntuación individual y ping cuando el servidor los informa.

**Ver ejemplo sin conexión** permite recorrer la ventana con datos identificados como simulados. No envía comandos. Consultar servidor vuelve a la conexión real.

## Configuraciones de partida

En **Configuraciones**, seleccioná un perfil o creá uno nuevo. Podés ajustar modo, mapa, tiempo, puntuación/capturas, rondas y reaparición; CTF y Buscar y destruir muestran sus opciones específicas. Las pestañas adicionales incluyen bots, plazas reservadas, votación y rotación.

- **Guardar perfil** conserva el perfil localmente; no cambia el servidor.
- **Duplicar** permite crear una variante con otro nombre.
- **Exportar .cfg** crea un archivo local con las reglas y la orden de carga del mapa, sin claves.
- **Aplicar y cargar mapa** muestra el servidor de destino y pide confirmar antes de interrumpir la partida.

La aplicación no sube archivos al disco remoto ni guarda allí un nuevo `server.cfg`: envía comandos a la sesión del servidor. Para conservar un perfil tras reiniciar el proceso del dedicado, exportá el `.cfg` y configuralo en ese servidor.

### Contraseña RCON y server.cfg

Los perfiles no contienen ni modifican `rcon_password`: las claves pertenecen a la conexión de cada servidor. La clave dura solo durante la sesión salvo que se marque **Recordar**, que utiliza DPAPI para cifrarla para ese usuario de Windows.

La opción **Ejecutar server.cfg antes de aplicar** está desmarcada inicialmente. Si se activa, el contenido de ese archivo remoto puede cambiar la contraseña u otros ajustes antes de aplicar el perfil. No la actives para un cambio de perfil normal si querés conservar la configuración de conexión. **Leer server.cfg** y los comandos manuales también ejecutan lo que tenga preparado el servidor.

Si una orden falla durante la aplicación, pueden quedar cambios parcialmente aplicados. Revisá **Consola RCON** y volvé a consultar. Una respuesta vacía acredita una respuesta del servidor, no el efecto de todas las reglas.

## Imágenes automáticas

RCON informa el identificador del mapa, pero no transmite su imagen. La consola la busca localmente en este orden:

1. Una imagen asignada manualmente para ese mapa.
2. `Data/MapImages/mp_nombre.jpg`, `.png`, `.jpeg` o `.bmp`.
3. `MapImages/mp_nombre.jpg`, `.png`, `.jpeg` o `.bmp`, junto al ejecutable.

**Elegir otra imagen** crea una asignación manual. **Usar automática** la elimina y vuelve al catálogo. Si no existe una imagen, se muestra el nombre del mapa.

El paquete local del desarrollo se probó con 50 imágenes extraídas de la instalación del usuario, incluido Garena. Esos recursos del juego no se incluyen en el repositorio. Se puede construir un paquete propio con:

```powershell
powershell -File external-console/Build.ps1 -MapImageDir 'D:\MisImagenesDeMapas'
```

La herramienta auxiliar [ConvertMapImages.cs](../external-console/ConvertMapImages.cs) convierte DDS DXT1/3/5 a JPEG. No extrae fastfiles por sí sola y no admite BC7. No hay descargas desde el servidor ni desde terceros.

## Actualizaciones y datos privados

Los servidores, perfiles y asignaciones de imágenes se guardan en `Data/console.xml`, junto al ejecutable; el guardado conserva un `.bak`. Para actualizar a otra carpeta, cerrá la consola y copiá `Data` de la versión anterior. Las claves cifradas se recuperan con el mismo usuario de Windows. Conservá también las imágenes personalizadas en la ruta elegida.

No subas `Data`, registros, claves ni tu `server.cfg` privado. El `.gitignore` excluye las carpetas de datos y catálogos locales, las compilaciones y los archivos de registro.

## Estado y límites

- 38 comprobaciones funcionales aprobadas: protocolo UDP, respuestas por partes, rechazo de contraseña incorrecta, lectura de estado, perfiles, validación, claves cifradas e imágenes automáticas.
- La aplicación abrió y se revisaron visualmente las pestañas. Falta confirmar las funciones contra un dedicado real; conserva la etiqueta `preview`.
- Tiempo restante y marcador por equipos no se obtienen con estas consultas. Se muestran como no disponibles.
- Bots y votación requieren los scripts LAN Tools instalados en el servidor. Garena permanece NoBots.
- El catálogo de mapas no instala archivos ni comprueba que todos estén disponibles en servidor y clientes.
- Se observó una detección local de Panda `W32/Exploit.gen` en una compilación sin firma. Tras permitirla manualmente, las pruebas funcionales pudieron ejecutarse; esto no equivale a un dictamen antimalware ni confirma un falso positivo. La revisión del proveedor sigue pendiente.

La versión de esta consola se lleva por separado: **RCON 0.1.1-preview** no reemplaza el número **0.1.3-preview** del instalador del mod.

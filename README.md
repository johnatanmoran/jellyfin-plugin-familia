# Familia · Control parental para Jellyfin

Versión experimental para Jellyfin 10.11.5. Licencia GPL-3.0-only.

## Vista previa

Capturas del panel con una película y cuentas ficticias. En tu servidor se usan las imágenes de Jellyfin.

![Clasificación de La isla del faro](docs/panel.png)

![Selección de perfiles](docs/perfiles.png)

## Instalación desde el catálogo

Después de publicar, abre Panel de control → Plugins → Repositorios → +, escribe Familia y añade esta dirección.

`https://johnatanmoran.github.io/jellyfin-plugin-familia/manifest.json`

En Catálogo, instala Familia y reinicia Jellyfin. Si Pages aún no está disponible, usa como alternativa la fuente de GitHub Releases una vez publicada la primera versión.

`https://github.com/johnatanmoran/jellyfin-plugin-familia/releases/latest/download/manifest.json`

## Publicación

Para la primera publicación desde el ZIP del proyecto, abre la carpeta extraída con Bash, Git y GitHub CLI configurados para johnatanmoran. Ejecuta `gh auth setup-git` y después `bash publicar.sh`. El script crea el repositorio público si hace falta, sube main, activa Pages con GitHub Actions y envía la etiqueta v0.1.1. Si Pages ya usa una rama, selecciona GitHub Actions en Settings → Pages antes de continuar.

Para futuras versiones aumenta Version en src/Familia.csproj y actualiza NOTES.md. Confirma los cambios, sube main y envía la etiqueta correspondiente, por ejemplo `git tag v0.1.1 && git push origin v0.1.1` desde un clon con origin configurado. Cada etiqueta debe ser nueva y superior a la anterior. Actions compila, prueba el panel, empaqueta la DLL, genera dist/manifest.json con el MD5 del ZIP y publica en Releases y Pages. El catálogo ofrece la última versión. Comprueba ambos trabajos en Actions y abre el manifiesto antes de compartir la fuente.

## Instalación manual y uso

Versión de prueba para Jellyfin Web. Haz una copia de seguridad de los datos del servidor y prueba primero con cuentas de ensayo.
1. Detén Jellyfin. Crea la carpeta Familia dentro de plugins y extrae allí Familia-0.1.1.zip. Debe quedar plugins/Familia/Familia.dll. En Docker suele ser /config/plugins/Familia/Familia.dll y en Debian /var/lib/jellyfin/plugins/Familia/Familia.dll.
2. Inicia el servidor y entra como administrador en Panel de control → Plugins → Familia.
3. En Perfiles de usuario elige Infantil, Teen o Adulto y confirma. Las cuentas sin restricciones de etiquetas aparecen como Adulto, incluidas las nuevas. Revisa cada cuenta antes de dar acceso a menores. Las cuentas administrativas y las listas personalizadas de etiquetas permitidas quedan fuera del selector.
4. Abre Pendientes. Desliza a la izquierda para Infantil, arriba para Teen o a la derecha para Adulto. También puedes pulsar los botones. Deshacer revierte la última clasificación hasta que actualices el panel. Para corregir otras, selecciona la categoría y busca el título. Actualizar vuelve a consultar todas las bibliotecas.

## Alcance y comprobaciones

El plugin añade una etiqueta reservada por título y conserva las demás. Pendientes incluye títulos sin etiqueta de Familia o con etiquetas de Familia contradictorias. Evita poner estas etiquetas en carpetas, bibliotecas o episodios porque Jellyfin puede heredarlas. Los cambios de metadatos externos pueden alterar las etiquetas.

| Perfil | Etiquetas permitidas | Etiquetas bloqueadas por Familia |
|---|---|---|
| Infantil | familia_children | familia_teen, familia_adult |
| Teen | familia_children, familia_teen | familia_adult |
| Adulto | Sin límite adicional | Ninguna |

El filtro depende de los controles nativos de Jellyfin. Se mantienen los otros límites de edad, bibliotecas y etiquetas bloqueadas. La selección se administra en el plugin. No añade campos a los clientes. Las series se aprueban completas, incluidos episodios futuros. Se consultan películas, series, vídeos, videoclips, audio, audiolibros, libros, fotos, tráileres y grabaciones locales no virtuales. No se clasifican por separado carpetas, álbumes, colecciones, listas ni TV en directo. La cola se carga completa en memoria.

Antes de usarlo con menores, prueba con cuatro películas, una por nivel y otra pendiente. Cierra sesión y entra con cada perfil. Comprueba catálogo, búsqueda, listas, enlaces directos y reproducción en cada cliente. Infantil debería ver solo la infantil y Teen las dos primeras. Comprueba también temporadas y episodios. Restringe por separado la TV en directo y protege las cuentas adultas con contraseña. No se ha verificado el filtrado en un servidor real.

Para quitar el plugin, revisa primero las políticas de cada cuenta. Eliminar la DLL con el servidor detenido conserva etiquetas y restricciones en Jellyfin. Cambiar a Adulto elimina las restricciones de Familia y permite ver pendientes.

## Desarrollo

Desde src, compila con .NET 9 mediante `dotnet build -c Release`. La DLL queda en bin/Release/net9.0. Para la prueba del panel ejecuta `npm install --no-save jsdom@24` y `node panel.test.cjs`. La prueba simula la API.

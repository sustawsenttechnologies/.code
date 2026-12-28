# Extensiones

Las extensiones añaden al editor de .code 18 LTS herramientas, lenguajes, temas de color y fragmentos de código. Ábrelas con **Extensiones > Administrar extensiones** o <kbd>Ctrl</kbd>+<kbd>Mayús</kbd>+<kbd>X</kbd>.

## Instalar una extensión

1. Abre **Extensiones > Administrar extensiones**.
2. Busca la extensión con el cuadro de búsqueda y los dos filtros (instaladas, actualizaciones, categoría).
3. Selecciona **Instalar** y lee qué podrá hacer la extensión.

Funciona al instante, sin reiniciar .code 18 LTS. Cuando se publica una versión más reciente, el botón pasa a ser **Actualizar**.

**Instalar desde archivo** instala un archivo `.code18ext` que te haya dado otra persona. La lista de extensiones no lo comprueba, así que instálalo solo si confías en su autor.

## Qué puede hacer una extensión

Cada extensión se ejecuta en una página aislada. No llega a tus archivos, programas ni a Internet si no lo aceptaste al instalarla. Una actualización que pide más vuelve a preguntar.

| Acceso | Qué significa |
|---|---|
| Archivo abierto | Leer y cambiar el archivo del editor. |
| Proyecto | Leer, o también cambiar, los archivos del proyecto abierto. Nunca los de fuera. |
| Internet | Enviar y recibir datos, con cualquier dirección o solo con las indicadas. |
| Programas | Ejecutar los programas que nombra, por ejemplo `git`. |

> [!WARNING]
> Una extensión que puede ejecutar un programa puede hacer lo mismo que ese programa con tus permisos. Fíjate en quién la hizo.

## Usar extensiones

Cada extensión tiene su entrada en el menú **Extensiones** con sus comandos y su panel. Los comandos también pueden estar en el menú contextual del código y del explorador del proyecto, y en el inicio rápido (<kbd>Ctrl</kbd>+<kbd>Q</kbd>). Los temas de color están en el menú **Ver**, junto a los temas del editor.

## Desactivar y quitar

**Desactivar** conserva la extensión sin ejecutarla. **Quitar** la elimina con todo lo que guardó. Si una extensión está dañada, ejecuta **Reparar** en .code 18 LTS Setup.

## Extensiones de .code 18 LTS

| Extensión | Qué añade |
|---|---|
| **Git** | Cambios, preparación, commits, ramas, pull y push, historial y comparación. Necesita Git for Windows. <kbd>Ctrl</kbd>+<kbd>Mayús</kbd>+<kbd>G</kbd> |
| **Cliente HTTP** | Envía solicitudes a una API desde un panel o desde archivos `.http`. <kbd>Ctrl</kbd>+<kbd>Alt</kbd>+<kbd>R</kbd> envía la solicitud del cursor. |
| **Vista previa de Markdown** | Muestra un archivo `.md` tal como se verá, mientras escribes. <kbd>Ctrl</kbd>+<kbd>Mayús</kbd>+<kbd>V</kbd> |

## Extensiones solo para LTS

La ventana de extensiones de .code 18 LTS incluye también extensiones que el .code 18 normal no ofrece. El filtro **Solo para LTS** las muestra. Otras extensiones nuevas del .code 18 normal no aparecen en LTS.

| Extensión | Qué añade |
|---|---|
| **Seguridad de dependencias** | Encuentra vulnerabilidades conocidas en los paquetes de un proyecto (npm, NuGet, PyPI, Cargo, Go, Maven, Composer, RubyGems, Pub), muestra la versión que las corrige y escribe un SBOM en CycloneDX. |
| **Fechas de soporte** | Muestra hasta cuándo reciben correcciones de seguridad los lenguajes, entornos, frameworks e imágenes de contenedor de un proyecto, y a qué versión pasar. |
| **Búsqueda de secretos** | Encuentra contraseñas, claves privadas y tokens en los archivos de un proyecto antes de que lleguen a un repositorio. Funciona sin internet y revisa de nuevo cada archivo que guarda. |

## Crear la tuya

Una extensión es una carpeta con `extension.json` y JavaScript. .code 18 Build Tools crean un ejemplo que funciona y lo empaquetan:

```
dotcode extension new me.my-extension
dotcode extension pack my-extension
```

Instala el archivo `.code18ext` con **Instalar desde archivo**. El formato, la API y cómo añadir una extensión a la lista se describen en `extensions/README.md` del [repositorio de .code 18 LTS](https://github.com/sustawsenttechnologies/.code/tree/lts/extensions).

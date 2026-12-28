# Extensiones

Las extensiones añaden al editor de .code 18 herramientas, lenguajes, temas de color y fragmentos de código. Ábrelas con **Extensiones > Administrar extensiones** o <kbd>Ctrl</kbd>+<kbd>Mayús</kbd>+<kbd>X</kbd>.

## Instalar una extensión

1. Abre **Extensiones > Administrar extensiones**.
2. Busca la extensión con el cuadro de búsqueda y los dos filtros (instaladas, actualizaciones, categoría).
3. Selecciona **Instalar** y lee qué podrá hacer la extensión.

Funciona al instante, sin reiniciar .code 18. Cuando se publica una versión más reciente, el botón pasa a ser **Actualizar**.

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

**Desactivar** conserva la extensión sin ejecutarla. **Quitar** la elimina con todo lo que guardó. Si una extensión está dañada, ejecuta **Reparar** en .code 18 Setup.

## Extensiones de .code 18

| Extensión | Qué añade |
|---|---|
| **Git** | Cambios, preparación, commits, ramas, pull y push, historial y comparación. Necesita Git for Windows. <kbd>Ctrl</kbd>+<kbd>Mayús</kbd>+<kbd>G</kbd> |
| **Cliente HTTP** | Envía solicitudes a una API desde un panel o desde archivos `.http`. <kbd>Ctrl</kbd>+<kbd>Alt</kbd>+<kbd>R</kbd> envía la solicitud del cursor. |
| **Vista previa de Markdown** | Muestra un archivo `.md` tal como se verá, mientras escribes. <kbd>Ctrl</kbd>+<kbd>Mayús</kbd>+<kbd>V</kbd> |

## Crear la tuya

Una extensión es una carpeta con `extension.json` y JavaScript. .code 18 Build Tools crean un ejemplo que funciona y lo empaquetan:

```
dotcode extension new me.my-extension
dotcode extension pack my-extension
```

Instala el archivo `.code18ext` con **Instalar desde archivo**. El formato, la API y cómo añadir una extensión a la lista se describen en `extensions/README.md` del [repositorio de .code 18](https://github.com/sustawsenttechnologies/.code/tree/main/extensions).

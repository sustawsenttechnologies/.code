# Electron

Electron crea aplicaciones de escritorio con HTML, CSS y JavaScript. Cada aplicación ejecuta un proceso principal de Node.js y una o varias ventanas de Chromium.

| | |
|---|---|
| Versión | {{version}} |
| Ubicación | `{{path}}` |

## Instalar

Seleccione **Instalar** en la parte superior de esta página, o **Herramientas > Lenguajes y herramientas** y seleccione **Electron**. .code 18 LTS descarga la última versión estable de Electron para Windows x64 desde GitHub (unos 115 MB). Para compilar un proyecto también se necesita [Node.js](code18:topic/node) para `npm`, así que selecciónelo también.

Los proyectos no descargan su propia copia de Electron. Durante las compilaciones, .code 18 LTS establece `ELECTRON_SKIP_BINARY_DOWNLOAD=1`, y los programas se ejecutan con el Electron instalado aquí.

## Crear un proyecto

[Crear una aplicación de Electron](code18:new/electron-app). La plantilla contiene:

| Archivo | Función |
|---|---|
| `package.json` | Nombre, versión y `"main": "main.js"`. Incluye `electron` en `devDependencies`. |
| `main.js` | Proceso principal. Crea la ventana y sale al cerrarse la última ventana. |
| `preload.js` | Pasa a la página los números de versión de Electron, Chromium y Node.js con `contextBridge`. |
| `index.html`, `styles.css`, `renderer.js` | La página que se muestra en la ventana. |

La ventana mantiene los valores predeterminados de Electron: el aislamiento de contexto está activado y la integración de Node.js desactivada, y `index.html` establece una Content Security Policy. Mantenga esta configuración. La página solo debe acceder a Node.js mediante las funciones que expone `preload.js`.

## Compilar y ejecutar

Pulse <kbd>F5</kbd>. Una carpeta se compila como proyecto de Electron cuando `package.json` incluye `electron` en `dependencies` o `devDependencies`. .code 18 LTS:

1. Ejecuta `npm run build` si `package.json` tiene un script `build`.
2. Comprueba la sintaxis de cada archivo JavaScript con `node --check`.
3. Copia el proyecto en el contenedor, sin `node_modules`.
4. Instala las dependencias de producción con `npm install --omit=dev`.

La aplicación abre su propia ventana. Los mensajes escritos con `console.log` en el proceso principal aparecen en la ventana Salida. Para ver los mensajes de la página, abra las herramientas de desarrollo desde el proceso principal:

```js
window.webContents.openDevTools();
```

## Ejecutar en otros equipos

El contenedor necesita **Electron** en el equipo que lo ejecuta. El Redistributable ofrece instalarlo la primera vez que se necesita, y todos los programas de Electron de ese equipo comparten la misma copia. Así cada programa es pequeño: la plantilla se empaqueta en un contenedor de unos pocos kilobytes.

## Solución de problemas

**La ventana está en blanco.**
Compruebe la ruta en `window.loadFile(...)`. Las rutas son relativas a la carpeta que contiene `package.json`.

**require is not defined en la página.**
Es lo esperado con el aislamiento de contexto. Mueva el código de Node.js a `main.js` o `preload.js` y llámelo mediante `contextBridge`.

## Más información

* [Documentación de Electron](https://www.electronjs.org/docs/latest/)
* [Modelo de procesos](https://www.electronjs.org/docs/latest/tutorial/process-model)
* [Lista de comprobación de seguridad](https://www.electronjs.org/docs/latest/tutorial/security)
* [API de Electron](https://www.electronjs.org/docs/latest/api/app)

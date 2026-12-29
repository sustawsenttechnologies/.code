# .code 18 Build Tools

.code 18 Build Tools compilan y ejecutan proyectos de .code 18 sin el editor. Incluyen el compilador `dotcode` y dos líneas de comandos con todos los lenguajes instalados listos. Build Tools se instalan para todos los usuarios en `C:\Program Files\.code 18 Build Tools`.

| | |
|---|---|
| Versión | {{version}} |
| Ubicación | `{{path}}` |

## Instalación y actualizaciones

Selecciona **Instalar** en la parte superior de esta página, o **Herramientas > Lenguajes y herramientas** y marca **.code 18 Build Tools**. Setup también las ofrece en su página **Lenguajes y herramientas**.

Cuando se publica una compilación más reciente, **Lenguajes y herramientas** la muestra junto a la versión instalada. Desde una línea de comandos:

```
dotcode buildtools status
dotcode buildtools update
```

Pueden quedar instaladas varias versiones a la vez: `dotcode buildtools use <versión>` cambia entre ellas.

## Menú Inicio

La carpeta **.code 18 Build Tools** del menú Inicio tiene dos accesos directos:

| Acceso directo | Qué abre |
|---|---|
| **.code 18 Build Tools Command Prompt** | El símbolo del sistema con todos los lenguajes instalados en `PATH`. |
| **.code 18 Build Tools PowerShell** | PowerShell con todos los lenguajes instalados en `PATH`. |

## Comandos más usados

| Comando | Qué hace |
|---|---|
| `help` | Muestra todos los comandos. `help <comando>` muestra sus opciones y ejemplos. |
| `new <plantilla> <nombre>` | Crea un proyecto a partir de una plantilla. |
| `build` | Compila el proyecto de la carpeta actual. `build --code` además lo empaqueta en un archivo `.code`. |
| `build --all` | Compila todos los proyectos de la carpeta y sus subcarpetas, varios a la vez. `--changed` omite los que no han cambiado. |
| `run <programa>` | Ejecuta un programa `.code` o `.code18` en esta ventana. |
| `watch --run` | Compila y ejecuta el proyecto de nuevo cada vez que cambia un archivo. |
| `doctor` | Comprueba Build Tools, cada lenguaje, `PATH` y la configuración de Windows, e indica qué corregir. |
| `versions` | Muestra todos los lenguajes instalados con su versión. |
| `toolchains update` | Actualiza los lenguajes instalados por .code 18. `--check` solo muestra las novedades. |
| `config export` | Guarda los lenguajes instalados en `.dotcodeconfig`. `config install` prepara otro equipo con ese archivo. |
| `binary <file>` | Muestra el contenido de un EXE o DLL y qué DLL faltan. |

## Quitar Build Tools

Quita **.code 18 Build Tools** en **Aplicaciones y características** de la Configuración de Windows, o escribe `dotcode buildtools uninstall`. Los lenguajes instalados por .code 18 se conservan.

Si falta en el menú Inicio un acceso directo de Build Tools, ejecuta **Reparar** en .code 18 Setup.

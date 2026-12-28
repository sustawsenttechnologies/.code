# Python

Python es un lenguaje de uso general con una gran biblioteca estándar. .code 18 LTS tiene su propio compilador de Python: elimina los comentarios y el código no utilizado, y empaqueta los módulos del proyecto en un contenedor que se inicia directamente desde el archivo.

| | |
|---|---|
| Versión | {{version}} |
| Ubicación | `{{path}}` |

## Instalar

Seleccione **Instalar** en la parte superior de esta página, o **Herramientas > Lenguajes y herramientas** y seleccione **Python**. .code 18 LTS descarga el paquete oficial de CPython para Windows x64 desde nuget.org (unos 22 MB) y lo extrae en la carpeta indicada arriba. No registra Python en Windows ni modifica `PATH`.

Un Python 3.8 o posterior existente se detecta y se usa. .code 18 LTS lo busca en este orden:

1. La variable de entorno `CODE18_PYTHON`, con la ruta completa de `python.exe`.
2. El Python instalado por .code 18 LTS.
3. Las instalaciones registradas en Windows (PEP 514), incluidas las de python.org.
4. El iniciador `py` y `PATH`.

## Crear un proyecto

[Crear una aplicación de Python](code18:new/python-console). La plantilla contiene `main.py`, que pide un nombre y escribe una respuesta.

## Compilar y ejecutar

Pulse <kbd>F5</kbd>. El programa se inicia desde el archivo que tiene abierto, o desde `__main__.py`, `main.py` o `app.py`. El contenedor recibe el nombre de la carpeta del proyecto.

El compilador:

1. Sigue las importaciones desde el archivo de entrada y empaqueta todos los módulos y paquetes que forman parte de la carpeta del proyecto.
2. Elimina comentarios, docstrings y líneas en blanco, y acorta la sangría.
3. Omite las funciones y clases que nunca se usan.

Los errores de sintaxis aparecen en la Lista de errores antes de que se ejecute nada. Una excepción en tiempo de ejecución se enlaza con la línea del traceback.

La configuración Debug mantiene los números de línea sin cambios, para que los tracebacks coincidan exactamente con su código fuente.

### Controlar lo que elimina el compilador

El código al que solo se llega mediante `getattr`, `globals()`, `eval` o similares se detecta, y el módulo que lo usa se empaqueta completo. Use estos comentarios cuando necesite más control:

| Comentario | Efecto |
|---|---|
| `# c18: keep` | En la línea que define una función o clase, o en la línea anterior: la conserva aunque nada la llame. |
| `# c18: no-shake` | En cualquier lugar de un módulo: conserva todo el contenido de ese módulo. |
| `# c18: no-split` | En la línea que define una función, o en la anterior: en un contenedor `.code18`, mantiene la función dentro de su módulo en lugar de cargarla en la primera llamada. |

### Paquetes de pip

Solo se empaquetan los módulos de la carpeta del proyecto. Los paquetes instalados con `pip`, como `requests` o `numpy`, se importan desde la instalación de Python en tiempo de ejecución. El equipo que ejecuta el programa necesita los mismos paquetes.

## Ejecutar en otros equipos

El contenedor necesita **Python 3.8 o posterior** en el equipo que lo ejecuta. El Redistributable ofrece instalar Python la primera vez que se necesita.

## Solución de problemas

**ModuleNotFoundError para un paquete instalado con pip.**
El paquete está instalado para un Python distinto del que usa .code 18 LTS. Compruebe la versión en la parte superior de esta página y ejecute `"{{exe}}" -m pip install <package>`.

**Falta una función en tiempo de ejecución.**
El compilador la eliminó porque no encontró ninguna referencia a ella. Añada `# c18: keep` a la línea que la define.

## Más información

* [Tutorial de Python](https://docs.python.org/es/3/tutorial/)
* [Biblioteca estándar de Python](https://docs.python.org/es/3/library/)
* [Referencia del lenguaje Python](https://docs.python.org/es/3/reference/)
* [Python Package Index](https://pypi.org)

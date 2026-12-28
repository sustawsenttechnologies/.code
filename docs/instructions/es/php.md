# PHP

PHP es un lenguaje de scripting conocido sobre todo por el desarrollo web. También ejecuta programas de línea de comandos, que es como lo usa .code 18 LTS.

| | |
|---|---|
| Versión | {{version}} |
| Ubicación | `{{path}}` |

## Instalar

Seleccione **Instalar** en la parte superior de esta página, o **Herramientas > Lenguajes y herramientas** y seleccione **PHP**. .code 18 LTS descarga la compilación x64 actual desde windows.php.net (unos 32 MB) y la extrae en la carpeta indicada arriba.

Un `php.exe` en el `PATH` se detecta y se usa.

## Crear un proyecto

[Crear un script de PHP](code18:new/php-script). La plantilla contiene `index.php`, que lee una línea de la entrada estándar con `fgets(STDIN)` y escribe una respuesta.

## Compilar y ejecutar

Pulse <kbd>F5</kbd>. .code 18 LTS:

1. Comprueba la sintaxis de cada archivo `.php` del proyecto con `php -l`.
2. Copia los archivos del proyecto en el contenedor.

El programa se inicia desde el archivo que tiene abierto, o desde `index.php` o `main.php`, y se ejecuta con `php <entry>`.

Los errores de análisis aparecen en la Lista de errores. Las advertencias y las excepciones no controladas en tiempo de ejecución se enlazan con el archivo y la línea que indica PHP.

### Extensiones

La compilación de PHP para Windows incluye extensiones como `mbstring`, `openssl`, `curl` y `pdo_sqlite` como DLL en la carpeta `ext`. Para activar una, copie `php.ini-development` como `php.ini` en la carpeta de PHP y quite el `;` delante de la línea `extension=`:

```ini
extension_dir = "ext"
extension=mbstring
```

El equipo que ejecuta el programa necesita la misma configuración de `php.ini`.

## Ejecutar en otros equipos

El contenedor necesita **PHP** en el equipo que lo ejecuta. El Redistributable ofrece instalarlo la primera vez que se necesita.

## Más información

* [Manual de PHP](https://www.php.net/manual/es/)
* [PHP en la línea de comandos](https://www.php.net/manual/es/features.commandline.php)
* [Composer](https://getcomposer.org/doc/)

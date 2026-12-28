# Ruby

Ruby es un lenguaje dinámico centrado en un código sencillo y legible. .code 18 LTS instala Ruby para Windows desde RubyInstaller.

| | |
|---|---|
| Versión | {{version}} |
| Ubicación | `{{path}}` |

## Instalar

Seleccione **Instalar** en la parte superior de esta página, o **Herramientas > Lenguajes y herramientas** y seleccione **Ruby**. .code 18 LTS descarga el RubyInstaller actual para Windows x64 sin el Devkit (unos 20 MB) y lo ejecuta en modo silencioso para el usuario actual, en la carpeta indicada arriba.

Una instalación de Ruby en el `PATH` se detecta y se usa.

## Crear un proyecto

[Crear un script de Ruby](code18:new/ruby-script). La plantilla contiene `main.rb`, que lee una línea con `gets` y escribe una respuesta.

## Compilar y ejecutar

Pulse <kbd>F5</kbd>. .code 18 LTS:

1. Comprueba cada archivo `.rb` del proyecto con `ruby -wc`, que informa de errores de sintaxis y advertencias.
2. Copia los archivos del proyecto en el contenedor.

El programa se inicia desde el archivo que tiene abierto, o desde `main.rb` o `app.rb`.

Los errores de sintaxis aparecen en la Lista de errores. Una excepción en tiempo de ejecución se enlaza con el archivo y la línea del backtrace.

### Gemas

Las gemas no se empaquetan en el contenedor. Las gemas que instala con `gem install` se cargan desde la instalación de Ruby en tiempo de ejecución, así que el equipo que ejecuta el programa necesita las mismas gemas. Las gemas con extensiones nativas necesitan el Devkit de MSYS2, que .code 18 LTS no instala.

## Ejecutar en otros equipos

El contenedor necesita **Ruby** en el equipo que lo ejecuta. El Redistributable ofrece instalarlo la primera vez que se necesita.

## Más información

* [Documentación de Ruby](https://www.ruby-lang.org/es/documentation/)
* [Ruby en 20 minutos](https://www.ruby-lang.org/es/documentation/quickstart/)
* [RubyInstaller](https://rubyinstaller.org)
* [RubyGems](https://rubygems.org)

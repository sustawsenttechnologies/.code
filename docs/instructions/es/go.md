# Go

Go es un lenguaje compilado de Google con una sintaxis sencilla, compilaciones rápidas y una gran biblioteca estándar. Los programas de Go se compilan en un único ejecutable nativo.

| | |
|---|---|
| Versión | {{version}} |
| Ubicación | `{{path}}` |

## Instalar

Seleccione **Instalar** en la parte superior de esta página, o **Herramientas > Lenguajes y herramientas** y seleccione **Go**. .code 18 LTS descarga el archivo oficial para Windows x64 desde go.dev (unos 80 MB) y lo extrae en la carpeta indicada arriba. No modifica `GOROOT` ni `PATH` para el resto del sistema.

Una instalación de Go en `C:\Program Files\Go` o en el `PATH` se detecta y se usa.

## Crear un proyecto

[Crear un módulo de Go](code18:new/go-console). La plantilla contiene:

```
go.mod
main.go
.gitignore
```

El nombre del módulo en `go.mod` se convierte en el nombre del programa. Añada dependencias con una línea `import` y una línea `require` en `go.mod`, o ejecute `go get` en un terminal en la carpeta del proyecto.

## Compilar y ejecutar

Pulse <kbd>F5</kbd>. .code 18 LTS ejecuta:

```
go build -trimpath -ldflags="-s -w" -o <name>.exe .
```

con `CGO_ENABLED=0` en `bin\Release` (empaquetado en `<name>.code18` cuando se selecciona esa salida).

* `-trimpath` elimina del programa los nombres de carpetas locales.
* `-ldflags="-s -w"` omite la tabla de símbolos en las compilaciones Release. La configuración Debug la conserva.
* Los módulos indicados en `go.mod` se descargan durante la primera compilación.

Los errores del compilador aparecen en la Lista de errores con archivo, línea y columna. Un panic en tiempo de ejecución muestra el archivo y la línea de la llamada que falla.

Un único archivo `.go` sin `go.mod` se compila con `go build <file>`.

## Ejecutar en otros equipos

Los programas de Go son ejecutables nativos. El otro equipo solo necesita el Redistributable.

## Solución de problemas

**go: cannot find main module.**
Abra la carpeta que contiene `go.mod`, no una carpeta superior.

**Los paquetes que usan cgo no se compilan.**
cgo está desactivado para que los programas no necesiten un compilador de C ni DLL del runtime de C. Use un paquete escrito solo en Go.

## Más información

* [A Tour of Go](https://go.dev/tour/)
* [Documentación de Go](https://go.dev/doc/)
* [Effective Go](https://go.dev/doc/effective_go)
* [Biblioteca estándar](https://pkg.go.dev/std)

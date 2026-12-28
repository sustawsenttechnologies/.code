# Go

Go is a compiled language from Google with a simple syntax, fast builds and a large standard library. Go programs compile to a single native executable.

| | |
|---|---|
| Version | {{version}} |
| Location | `{{path}}` |

## Install

Select **Install** at the top of this page, or **Tools > Languages and Tools** and select **Go**. .code 18 LTS downloads the official Windows x64 archive from go.dev (about 80 MB) and extracts it into the folder above. It does not change `GOROOT` or `PATH` for the rest of the system.

A Go installation in `C:\Program Files\Go` or on the `PATH` is detected and used.

## Create a project

[Create a Go module](code18:new/go-console). The template contains:

```
go.mod
main.go
.gitignore
```

The module name in `go.mod` becomes the name of the program. Add dependencies with an `import` line and a `require` line in `go.mod`, or run `go get` in a terminal in the project folder.

## Build and run

Press <kbd>F5</kbd>. .code 18 LTS runs:

```
go build -trimpath -ldflags="-s -w" -o <name>.exe .
```

with `CGO_ENABLED=0` into `bin\Release` (packed into `<name>.code18` when that output is selected).

* `-trimpath` removes local folder names from the program.
* `-ldflags="-s -w"` leaves out the symbol table in Release builds. The Debug configuration keeps it.
* Modules listed in `go.mod` are downloaded during the first build.

Compiler errors appear in the Error List with file, line and column. A panic at run time shows the file and line of the failing call.

A single `.go` file without `go.mod` is built with `go build <file>`.

## Run on other computers

Go programs are native executables. The other computer needs only the Redistributable.

## Troubleshooting

**go: cannot find main module.**
Open the folder that contains `go.mod`, not a parent folder.

**Packages that use cgo do not build.**
cgo is turned off so that programs do not need a C compiler or C runtime DLLs. Use a pure Go package instead.

## Learn more

* [A Tour of Go](https://go.dev/tour/)
* [Go documentation](https://go.dev/doc/)
* [Effective Go](https://go.dev/doc/effective_go)
* [Standard library](https://pkg.go.dev/std)

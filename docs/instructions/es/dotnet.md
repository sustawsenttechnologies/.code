# .NET SDK

El .NET SDK compila proyectos de C#, F# y Visual Basic: aplicaciones de consola, de Windows Forms y WPF. .code 18 LTS ejecuta `dotnet publish` y empaqueta la aplicación publicada en un contenedor.

| | |
|---|---|
| Versión | {{version}} |
| Ubicación | `{{path}}` |

## Instalar

Seleccione **Instalar** en la parte superior de esta página, o **Herramientas > Lenguajes y herramientas** y seleccione **.NET SDK**. .code 18 LTS instala la versión actual con soporte a largo plazo (unos 290 MB de descarga y 850 MB en disco). No modifica la instalación de .NET de todo el sistema.

Un .NET SDK ya instalado en `C:\Program Files\dotnet`, por ejemplo con Visual Studio, se detecta y se usa.

## Crear un proyecto

| Plantilla | Qué obtiene |
|---|---|
| [Aplicación de consola (C#)](code18:new/csharp-console) | `Program.cs`, que lee una línea y escribe una respuesta |
| [Aplicación de Windows Forms (C#)](code18:new/csharp-winforms) | `MainForm.cs` con un cuadro de texto y un botón, creados en código |
| [Aplicación WPF (C#)](code18:new/csharp-wpf) | `MainWindow.xaml` con código subyacente |
| [Aplicación de consola (F#)](code18:new/fsharp-console) | `Program.fs` |
| [Aplicación de Windows Forms (Visual Basic)](code18:new/vb-winforms) | `MainForm.vb` con un cuadro de texto y un botón |

Las plantillas usan la versión de .NET más reciente instalada en este equipo.

También puede abrir cualquier carpeta existente que contenga un archivo `.csproj`, `.fsproj` o `.vbproj`.

## Compilar y ejecutar

Pulse <kbd>F5</kbd>. .code 18 LTS ejecuta:

```
dotnet publish <project> -c Release --self-contained false -p:UseAppHost=true -p:RollForward=LatestMajor
```

en `bin\Release` (y lo empaqueta en `<Name>.code18` cuando se selecciona esa salida). Los errores del compilador de C#, F# o Visual Basic aparecen en la Lista de errores con su código, por ejemplo `CS0103`.

* Las **aplicaciones de consola** (`<OutputType>Exe</OutputType>`) se ejecutan en la ventana Salida. El texto que escribe en la línea de entrada llega a `Console.ReadLine`.
* Las **aplicaciones de Windows Forms y WPF** (`<OutputType>WinExe</OutputType>`) abren su propia ventana. Lo que escriban con `Console.WriteLine` o `Debug.WriteLine` aparece igualmente en la ventana Salida.

Los paquetes indicados en el archivo de proyecto (`<PackageReference>`) se restauran desde NuGet durante la primera compilación y se incluyen en el contenedor.

> **Nota** Las bibliotecas de clases (`<OutputType>Library</OutputType>`) no se pueden empaquetar por sí solas. Haga referencia a la biblioteca desde un proyecto de aplicación y compile la aplicación.

Si la carpeta contiene más de un archivo de proyecto, .code 18 LTS compila el primero por orden alfabético. Los archivos de solución (`.sln`) no se usan.

## Ejecutar en otros equipos

El contenedor depende del marco: necesita el **.NET Desktop Runtime** en el equipo que lo ejecuta. El Redistributable ofrece instalarlo la primera vez que se necesita. Como la compilación establece `RollForward=LatestMajor`, un programa compilado para .NET 8 también se ejecuta en un entorno más reciente.

## Solución de problemas

**NETSDK1045: The current .NET SDK does not support targeting .NET X.**
El proyecto usa una versión de .NET más reciente que el SDK instalado. Instale el SDK más reciente o cambie `<TargetFramework>` en el archivo de proyecto a una versión que tenga, por ejemplo `net8.0-windows`.

**Falta el diseñador de Windows Forms.**
.code 18 LTS edita los formularios como código. Cree y coloque los controles en el constructor del formulario, como hace la plantilla.

**Una aplicación WPF o de Windows Forms no se inicia y no se muestra nada.**
Mire la ventana Salida. Una excepción producida antes de abrirse la primera ventana se muestra allí, y la Lista de errores enlaza con la línea cuando el seguimiento de pila la incluye.

## Más información

* [Documentación de .NET](https://learn.microsoft.com/dotnet/)
* [Guía de C#](https://learn.microsoft.com/dotnet/csharp/)
* [Windows Forms](https://learn.microsoft.com/dotnet/desktop/winforms/)
* [WPF](https://learn.microsoft.com/dotnet/desktop/wpf/)
* [Guía de F#](https://learn.microsoft.com/dotnet/fsharp/)
* [Guía de Visual Basic](https://learn.microsoft.com/dotnet/visual-basic/)

# .NET SDK

O .NET SDK compila projetos C#, F# e Visual Basic: aplicativos de console, aplicativos Windows Forms e aplicativos WPF. O .code 18 LTS executa `dotnet publish` e coloca o aplicativo publicado em um contêiner.

| | |
|---|---|
| Versão | {{version}} |
| Local | `{{path}}` |

## Instalação

Selecione **Instalar** no topo desta página, ou abra **Ferramentas > Linguagens e ferramentas** e selecione **.NET SDK**. O .code 18 LTS instala a versão atual com suporte de longo prazo (cerca de 290 MB para baixar, 850 MB em disco). A instalação do .NET para todo o sistema não é alterada.

Um .NET SDK já instalado em `C:\Program Files\dotnet`, por exemplo pelo Visual Studio, é detectado e usado.

## Criar um projeto

| Modelo | Conteúdo |
|---|---|
| [Aplicativo de console (C#)](code18:new/csharp-console) | `Program.cs` que lê uma linha e escreve uma resposta |
| [Aplicativo Windows Forms (C#)](code18:new/csharp-winforms) | `MainForm.cs` com uma caixa de texto e um botão, criados no código |
| [Aplicativo WPF (C#)](code18:new/csharp-wpf) | `MainWindow.xaml` com code-behind |
| [Aplicativo de console (F#)](code18:new/fsharp-console) | `Program.fs` |
| [Aplicativo Windows Forms (Visual Basic)](code18:new/vb-winforms) | `MainForm.vb` com uma caixa de texto e um botão |

Os modelos usam a versão mais recente do .NET instalada neste computador.

Você também pode abrir qualquer pasta existente que contenha um arquivo `.csproj`, `.fsproj` ou `.vbproj`.

## Compilar e executar

Pressione <kbd>F5</kbd>. O .code 18 LTS executa:

```
dotnet publish <project> -c Release --self-contained false -p:UseAppHost=true -p:RollForward=LatestMajor
```

em `bin\Release` (colocado em `<Nome>.code18` quando esse formato de saída está selecionado). Os erros do compilador C#, F# ou Visual Basic aparecem na **Lista de erros** com o código, por exemplo `CS0103`.

* **Aplicativos de console** (`<OutputType>Exe</OutputType>`) são executados na janela **Saída**. O texto digitado na linha de entrada vai para `Console.ReadLine`.
* **Aplicativos Windows Forms e WPF** (`<OutputType>WinExe</OutputType>`) abrem a própria janela. O que eles escrevem com `Console.WriteLine` ou `Debug.WriteLine` também aparece na janela **Saída**.

Os pacotes listados no arquivo de projeto (`<PackageReference>`) são restaurados do NuGet na primeira compilação e incluídos no contêiner.

> **Observação** Bibliotecas de classes (`<OutputType>Library</OutputType>`) não podem ser colocadas em um contêiner sozinhas. Referencie a biblioteca a partir de um projeto de aplicativo e compile o aplicativo.

Se a pasta tiver vários arquivos de projeto, o .code 18 LTS compila o primeiro em ordem alfabética. Arquivos de solução (`.sln`) não são usados.

## Executar em outros computadores

O contêiner depende de framework: precisa do **.NET Desktop Runtime** no computador que o executa. O Redistributable oferece a instalação na primeira vez que ele for necessário. Como a compilação define `RollForward=LatestMajor`, um programa compilado para .NET 8 também funciona com um runtime mais recente.

## Solução de problemas

**NETSDK1045: The current .NET SDK does not support targeting .NET X.**
O projeto usa uma versão do .NET mais recente que o SDK instalado. Instale o SDK mais recente ou altere `<TargetFramework>` no arquivo de projeto para uma versão disponível, por exemplo `net8.0-windows`.

**O designer do Windows Forms não existe.**
O .code 18 LTS edita formulários como código. Crie e posicione os controles no construtor do formulário, como faz o modelo.

**Um aplicativo WPF ou Windows Forms não inicia e nada aparece.**
Verifique a janela **Saída**. Uma exceção lançada antes de a primeira janela abrir é mostrada ali, e a **Lista de erros** leva à linha quando o rastreamento de pilha a inclui.

## Saiba mais

* [Documentação do .NET](https://learn.microsoft.com/dotnet/)
* [Guia do C#](https://learn.microsoft.com/dotnet/csharp/)
* [Windows Forms](https://learn.microsoft.com/dotnet/desktop/winforms/)
* [WPF](https://learn.microsoft.com/dotnet/desktop/wpf/)
* [Guia do F#](https://learn.microsoft.com/dotnet/fsharp/)
* [Guia do Visual Basic](https://learn.microsoft.com/dotnet/visual-basic/)

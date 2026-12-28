# MSVC Build Tools

O MSVC é o compilador C e C++ da Microsoft, com vinculador e Windows SDK. O .code 18 LTS o usa para compilar programas C e C++, incluindo aplicativos de área de trabalho Win32. O Rust também usa o vinculador do MSVC quando ele está instalado, e o [Swift](code18:topic/swift) precisa dele para vincular seus programas.

| | |
|---|---|
| Versão | {{version}} |
| Local | `{{path}}` |

## Instalação

Selecione **Instalar** no topo desta página, ou abra **Ferramentas > Linguagens e ferramentas** e selecione **MSVC Build Tools**. O .code 18 LTS inicia o Instalador do Visual Studio com a carga de trabalho **Desenvolvimento para desktop com C++** e os componentes recomendados.

* O download tem cerca de 2,6 GB e ocupa cerca de 7 GB em disco.
* As Build Tools são instaladas para todos os usuários. O Windows pede permissão de administrador.
* As Build Tools estão sujeitas aos termos de licença do Visual Studio, que você aceita no Instalador do Visual Studio.

Se o Visual Studio 2017 ou posterior com a carga de trabalho C++ já estiver instalado, o compilador dele é detectado e usado.

> **Dica** Se você só precisa compilar programas C ou C++ pequenos, o [LLVM / Clang (MinGW)](code18:topic/llvm-mingw) é um download bem menor e compila os mesmos modelos.

## Criar um projeto

| Modelo | Conteúdo |
|---|---|
| [Aplicativo de console (C++)](code18:new/cpp-console) | `main.cpp` que lê uma linha e escreve uma resposta |
| [Aplicativo de área de trabalho do Windows (C++)](code18:new/cpp-win32) | `main.cpp` com `wWinMain`, uma classe de janela e um loop de mensagens |
| [Aplicativo de console (C)](code18:new/c-console) | `main.c` |

## Compilar e executar

Pressione <kbd>F5</kbd>. O .code 18 LTS compila todos os arquivos `.c` e `.cpp` da pasta do projeto e das subpastas em um único programa:

```
cl /nologo /utf-8 /W3 /EHsc /std:c++20 /O2 /MT <sources> /link /SUBSYSTEM:CONSOLE
```

* Arquivos C++ são compilados como C++20 e arquivos C como C17. Os arquivos de origem são lidos como UTF-8.
* O runtime do C é vinculado estaticamente (`/MT`), então o programa não precisa do Visual C++ Redistributable.
* Um programa com `WinMain` ou `wWinMain` é vinculado como aplicativo do Windows (`/SUBSYSTEM:WINDOWS`). `wWinMain` e `wmain` também definem `UNICODE` e `_UNICODE`.
* `user32`, `gdi32`, `comctl32`, `comdlg32`, `shell32`, `ole32`, `advapi32` e `uuid` são vinculados automaticamente.
* A configuração Debug usa `/Od /Zi`.

Erros do compilador como `C2065` e do vinculador como `LNK2019` aparecem na **Lista de erros**.

Quando há vários compiladores C e C++ instalados, o .code 18 LTS usa primeiro o MSVC, depois o Clang e depois o Zig.

## Executar em outros computadores

O programa é um executável nativo do Windows com o runtime do C incluído. O outro computador só precisa do Redistributable.

## Solução de problemas

**LNK2019: unresolved external symbol.**
A função está declarada, mas não está definida em nenhum arquivo de origem, ou está em uma biblioteca que não foi vinculada. Adicione uma linha `#pragma comment(lib, "name.lib")` para outras bibliotecas do Windows.

**C1083: Cannot open include file.**
Os arquivos de cabeçalho devem estar na pasta do projeto ou no Windows SDK. Use um caminho relativo ao arquivo de origem em `#include "..."`.

**O programa mostra caracteres ilegíveis.**
Salve os arquivos de origem em UTF-8 (o padrão do .code 18 LTS) e chame `SetConsoleOutputCP(CP_UTF8)` antes de imprimir texto que não seja ASCII.

## Saiba mais

* [C++ no Visual Studio](https://learn.microsoft.com/cpp/)
* [Referência da linguagem C](https://learn.microsoft.com/cpp/c-language/)
* [Programação de área de trabalho Win32](https://learn.microsoft.com/windows/win32/)
* [Opções do compilador](https://learn.microsoft.com/cpp/build/reference/compiler-options)

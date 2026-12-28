# LLVM / Clang (MinGW)

O llvm-mingw é uma toolchain C e C++ completa para Windows, baseada no Clang, no LLD e nos cabeçalhos e bibliotecas do MinGW-w64. Ele não precisa de componentes do Visual Studio, por isso é a forma mais rápida de compilar programas C e C++ no .code 18 LTS.

| | |
|---|---|
| Versão | {{version}} |
| Local | `{{path}}` |

## Instalação

Selecione **Instalar** no topo desta página, ou abra **Ferramentas > Linguagens e ferramentas** e selecione **LLVM / Clang (MinGW)**. O .code 18 LTS baixa a versão x86-64 mais recente (cerca de 175 MB) e a extrai na pasta mostrada acima. Nada é instalado para todo o sistema.

## Criar um projeto

| Modelo | Conteúdo |
|---|---|
| [Aplicativo de console (C++)](code18:new/cpp-console) | `main.cpp` que lê uma linha e escreve uma resposta |
| [Aplicativo de área de trabalho do Windows (C++)](code18:new/cpp-win32) | `main.cpp` com `wWinMain`, uma classe de janela e um loop de mensagens |
| [Aplicativo de console (C)](code18:new/c-console) | `main.c` |

## Compilar e executar

Pressione <kbd>F5</kbd>. Quando as [MSVC Build Tools](code18:topic/msvc) não estão instaladas, o .code 18 LTS compila com o Clang todos os arquivos `.c` e `.cpp` da pasta do projeto:

```
clang++ -std=c++20 -O2 -Wall -static <sources> -o <name>.exe
```

* Arquivos C++ são compilados como C++20 e arquivos C como C17.
* `-static` inclui os runtimes do C e do C++ no programa, para que ele não dependa das DLLs do MinGW.
* Um programa com `WinMain` ou `wWinMain` é vinculado com `-mwindows`. `wWinMain` e `wmain` adicionam `-municode`.
* Bibliotecas comuns do Windows (`user32`, `gdi32`, `comctl32`, `comdlg32`, `shell32`, `ole32`, `advapi32`, `uuid`) são vinculadas automaticamente.
* A configuração Debug usa `-g` em vez de `-O2`.

Avisos e erros aparecem na **Lista de erros** com arquivo, linha e coluna.

Se o MSVC também estiver instalado, o .code 18 LTS usa o MSVC. Remova o MSVC em **Ferramentas > Linguagens e ferramentas** se quiser que o Clang compile seus projetos.

## Executar em outros computadores

O programa é um executável nativo do Windows sem DLLs adicionais. O outro computador só precisa do Redistributable.

## Solução de problemas

**undefined reference para uma função do Windows.**
Vincule a biblioteca com um pragma que o Clang reconheça, ou inclua o cabeçalho que declara a função. Por exemplo, `#pragma comment(lib, "winmm")` para `PlaySound`.

**fatal error: 'file.h' file not found.**
Mantenha os cabeçalhos na pasta do projeto e inclua-os com um caminho relativo.

## Saiba mais

* [Documentação do Clang](https://clang.llvm.org/docs/)
* [llvm-mingw](https://github.com/mstorsjo/llvm-mingw)
* [MinGW-w64](https://www.mingw-w64.org)
* [Referência do C++](https://en.cppreference.com)

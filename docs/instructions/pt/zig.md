# Zig

Zig é uma linguagem de sistemas e uma toolchain de uso geral. O compilador compila código Zig e também pode compilar C e C++ para qualquer destino, por isso o .code 18 LTS o usa como terceira opção para projetos C e C++.

| | |
|---|---|
| Versão | {{version}} |
| Local | `{{path}}` |

## Instalação

Selecione **Instalar** no topo desta página, ou abra **Ferramentas > Linguagens e ferramentas** e selecione **Zig**. O .code 18 LTS baixa a versão estável mais recente para Windows x64 do ziglang.org (cerca de 95 MB) e a extrai na pasta mostrada acima.

## Criar um projeto

[Crie um executável Zig](code18:new/zig-console). O modelo contém um único arquivo `main.zig` que imprime uma saudação com `std.debug.print`.

O Zig ainda não chegou à versão 1.0 e a biblioteca padrão muda entre as versões. O modelo usa apenas funções que não mudaram em várias versões.

## Compilar e executar

Pressione <kbd>F5</kbd>.

* **Sem `build.zig`**, o .code 18 LTS compila `main.zig` (ou `src\main.zig`, ou o arquivo aberto):

  ```
  zig build-exe main.zig -O ReleaseSmall -femit-bin=<name>.exe
  ```

* **Com `build.zig`**, o .code 18 LTS executa `zig build -Doptimize=ReleaseSmall` e coloca no contêiner o executável que o script de compilação instala. O script de compilação deve chamar `b.installArtifact(exe)`.

A configuração Debug usa `-O Debug`, que mantém as verificações de segurança e as informações de depuração.

## Usar o Zig para compilar C e C++

Quando nem o MSVC nem o Clang estão instalados, projetos C e C++ são compilados com `zig cc` e `zig c++` para o destino `x86_64-windows-gnu`. Consulte [MSVC Build Tools](code18:topic/msvc) para as opções que valem para todas as compilações C e C++.

## Executar em outros computadores

Programas Zig são executáveis nativos. O outro computador só precisa do Redistributable.

## Solução de problemas

**O zig build não instalou um executável.**
Adicione `b.installArtifact(exe);` à função `build` em `build.zig`.

**O código de um tutorial antigo não compila.**
Verifique as notas da versão do seu Zig ({{version}}). Nomes na biblioteca padrão, como as funções de E/S, mudam entre as versões.

## Saiba mais

* [Documentação do Zig](https://ziglang.org/documentation/master/)
* [Biblioteca padrão do Zig](https://ziglang.org/documentation/master/std/)
* [Aprender Zig](https://ziglang.org/learn/)

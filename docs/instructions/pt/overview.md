# Introdução ao .code 18 LTS

O .code 18 LTS compila um projeto com o compilador do próprio idioma e grava arquivos de programa normais em `bin\<configuração>` (Python é executado a partir dos seus arquivos `.py`). Se na barra de ferramentas você escolher **.code18** ou **.code** em vez de **Nativo**, o resultado também é empacotado em um único arquivo que abre com um clique duplo em qualquer computador que tenha o .code 18 Redistributable.

## Crie o primeiro projeto

1. Selecione **Arquivo > Novo projeto** (<kbd>Ctrl</kbd>+<kbd>Shift</kbd>+<kbd>N</kbd>).
2. Escolha um modelo. Um modelo com **Requer ...** precisa de uma linguagem ou ferramenta ainda não instalada; selecione **Instalar agora** para adicioná-la.
3. Digite um nome e um local e selecione **Criar**.
4. Pressione <kbd>F5</kbd> para compilar e executar.

O programa é executado na janela **Saída**. Digite na linha de entrada na parte inferior para enviar texto ao programa.

[Criar um app de console C#](code18:new/csharp-console) · [Criar um programa Rust](code18:new/rust-console) · [Criar um programa C++](code18:new/cpp-console)

## Como funciona uma compilação

Ao compilar, o .code 18 LTS examina os arquivos da pasta do projeto e escolhe um compilador:

| Arquivos na pasta | Compilador do .code 18 LTS | Ferramenta executada |
|---|---|---|
| `*.csproj`, `*.fsproj`, `*.vbproj` | .NET | `dotnet publish` |
| `Cargo.toml` | Rust | `cargo build` |
| `go.mod` | Go | `go build` |
| `build.zig` ou `main.zig` | Zig | `zig build` ou `zig build-exe` |
| `*.c`, `*.cpp` | C e C++ | MSVC `cl`, Clang ou `zig cc` |
| `package.json` | Node.js ou Electron | `node --check`, e `npm run build` se o projeto tiver script de build |
| `tsconfig.json` | TypeScript | `tsc` |
| `deno.json` | Deno | `deno check` |
| `bunfig.toml` ou `bun.lock` | Bun | `bun build` |
| `*.java` | Java | `javac` e `jar` |
| `*.kt` | Kotlin | `kotlinc` |
| `pubspec.yaml` | Dart | `dart compile exe` |
| `Package.swift`, `*.swift` | Swift | `swift build`, `swiftc` |
| `*.py` | Python | compilador Python do .code 18 LTS |
| `*.php`, `*.rb` | PHP, Ruby | verificação de sintaxe com `php -l` ou `ruby -wc` |

Erros e avisos do compilador aparecem na **Lista de erros**. Clique duas vezes em uma entrada para ir à linha.

## Escolha um formato de contêiner

| Formato | Para que usar |
|---|---|
| `.code18` | Builds diários. Programas Python carregam cada função na primeira chamada, então programas grandes iniciam mais rápido. |
| `.code` | Distribuição. Comprimido para o menor tamanho de arquivo. |

Os dois formatos contêm o mesmo programa. Na primeira execução de um contêiner o Redistributable o extrai uma vez para um cache; as execuções seguintes iniciam direto do cache.

## Debug e Release

| Configuração | O que muda |
|---|---|
| Release | Os compiladores otimizam o programa. Sem informações de depuração. |
| Debug | Otimizações desativadas e informações de depuração mantidas, para que mensagens de erro e rastreamentos de pilha apontem para as linhas certas. |

## Executar programas em outros computadores

Envie o arquivo `.code` ou `.code18`. No outro computador, instale o .code 18 Redistributable e clique duas vezes no arquivo. Programas nativos não precisam de mais nada; os demais precisam do seu runtime, e o Redistributable oferece instalá-lo se estiver faltando.

| Linguagem | O que o outro computador precisa |
|---|---|
| C, C++, Rust, Go, Zig, Swift, Dart | Nada |
| C#, F#, Visual Basic | .NET Desktop Runtime |
| JavaScript (Node.js), TypeScript | Node.js |
| Electron | Electron |
| Deno, Bun | Deno ou Bun |
| Java, Kotlin | Java Runtime |
| Python, PHP, Ruby | Python, PHP ou Ruby |

## Linguagens e ferramentas

Cada linguagem tem uma página em Instruções:

* Desktop Windows: [.NET SDK](code18:topic/dotnet), [MSVC Build Tools](code18:topic/msvc)
* Código nativo: [Rust](code18:topic/rust), [LLVM / Clang](code18:topic/llvm-mingw), [Go](code18:topic/go), [Zig](code18:topic/zig), [Swift](code18:topic/swift)
* JavaScript e web: [Node.js](code18:topic/node), [Electron](code18:topic/electron), [TypeScript](code18:topic/typescript), [Deno](code18:topic/deno), [Bun](code18:topic/bun)
* Scripts: [Python](code18:topic/python), [PHP](code18:topic/php), [Ruby](code18:topic/ruby)
* Plataforma Java: [Java](code18:topic/java), [Kotlin](code18:topic/kotlin)
* Multiplataforma: [Dart](code18:topic/dart)

Para adicionar ou remover linguagens, selecione **Ferramentas > Linguagens e ferramentas**. [Abrir Linguagens e ferramentas](code18:tools)

As ferramentas baixadas pelo .code 18 LTS ficam em:

```
{{toolchains}}
```

Ferramentas já instaladas são detectadas e usadas onde estão. Depois de instalar uma ferramenta fora do .code 18 LTS, selecione **Ferramentas > Detectar novamente as ferramentas instaladas**.

## Atalhos de teclado

| Atalho | Comando |
|---|---|
| <kbd>F5</kbd> | Compilar e executar |
| <kbd>F6</kbd> ou <kbd>Ctrl</kbd>+<kbd>Shift</kbd>+<kbd>B</kbd> | Compilar |
| <kbd>Shift</kbd>+<kbd>F5</kbd> | Parar |
| <kbd>Ctrl</kbd>+<kbd>Shift</kbd>+<kbd>N</kbd> | Novo projeto |
| <kbd>Ctrl</kbd>+<kbd>Shift</kbd>+<kbd>O</kbd> | Abrir pasta |
| <kbd>Ctrl</kbd>+<kbd>F1</kbd> | Instruções |
| <kbd>F1</kbd> | Paleta de comandos do editor |

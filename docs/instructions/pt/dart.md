# Dart SDK

Dart é uma linguagem do Google otimizada para aplicativos cliente e também usada pelo Flutter. O Dart SDK compila programas de linha de comando em executáveis nativos independentes.

| | |
|---|---|
| Versão | {{version}} |
| Local | `{{path}}` |

## Instalação

Selecione **Instalar** no topo desta página, ou abra **Ferramentas > Linguagens e ferramentas** e selecione **Dart SDK**. O .code 18 LTS baixa o SDK estável mais recente para Windows x64 (cerca de 215 MB) e o extrai na pasta mostrada acima.

Um `dart.exe` no `PATH` é detectado e usado.

## Criar um projeto

[Crie um aplicativo de console Dart](code18:new/dart-console). O modelo contém:

```
pubspec.yaml
bin\main.dart
.gitignore
```

Adicione pacotes do pub.dev em `dependencies` no `pubspec.yaml`.

## Compilar e executar

Pressione <kbd>F5</kbd>. O .code 18 LTS:

1. Executa `dart pub get` quando a pasta contém `pubspec.yaml`.
2. Compila o arquivo de entrada em um executável nativo com `dart compile exe`.

O arquivo de entrada é o arquivo aberto se ele tiver uma função `main`; caso contrário, `bin\<name>.dart`, `bin\main.dart` ou `main.dart`, em que `<name>` é o campo `name` do `pubspec.yaml`.

Os erros do compilador aparecem na **Lista de erros**. Uma exceção não tratada em tempo de execução leva à linha do rastreamento de pilha.

## Executar em outros computadores

O programa é um executável nativo que inclui o runtime do Dart. O outro computador só precisa do Redistributable.

## Saiba mais

* [Documentação do Dart](https://dart.dev/guides)
* [Visão geral da linguagem](https://dart.dev/language)
* [Aplicativos de linha de comando](https://dart.dev/tutorials/server/cmdline)
* [pub.dev](https://pub.dev)

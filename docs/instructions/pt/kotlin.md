# Kotlin

Kotlin é uma linguagem concisa e com tipagem estática da JetBrains, que roda na Java Virtual Machine e funciona com código Java.

| | |
|---|---|
| Versão | {{version}} |
| Local | `{{path}}` |

## Instalação

Selecione **Instalar** no topo desta página, ou abra **Ferramentas > Linguagens e ferramentas** e selecione **Kotlin**. O .code 18 LTS baixa o compilador de linha de comando do Kotlin das versões oficiais no GitHub (cerca de 92 MB) e o verifica com o checksum SHA-256 publicado. O compilador roda em Java, por isso o [Java (Eclipse Temurin JDK)](code18:topic/java) é instalado junto.

## Criar um projeto

[Crie um aplicativo de console Kotlin](code18:new/kotlin-console). O modelo contém `Main.kt` com uma função `main` que lê uma linha com `readlnOrNull()` e imprime uma resposta.

## Compilar e executar

Pressione <kbd>F5</kbd>. O .code 18 LTS compila cada arquivo `.kt` da pasta do projeto em um único jar que inclui o runtime do Kotlin:

```
kotlinc <sources> -include-runtime -d <Name>.jar
```

Os erros do compilador aparecem na **Lista de erros** com arquivo e linha. Uma exceção em tempo de execução leva à linha do rastreamento de pilha.

O compilador Kotlin inicia uma Java Virtual Machine a cada compilação, então uma compilação leva alguns segundos mesmo para um programa pequeno.

> **Observação** Compilações do Gradle não são executadas. Use a biblioteca padrão do Kotlin e a biblioteca de classes do Java.

## Executar em outros computadores

O contêiner precisa de um **Java Runtime** no computador que o executa. O Redistributable oferece a instalação do Eclipse Temurin JRE na primeira vez que ele for necessário.

## Saiba mais

* [Documentação do Kotlin](https://kotlinlang.org/docs/home.html)
* [Tour do Kotlin](https://kotlinlang.org/docs/kotlin-tour-welcome.html)
* [Compilador de linha de comando](https://kotlinlang.org/docs/command-line.html)
* [Biblioteca padrão](https://kotlinlang.org/api/core/kotlin-stdlib/)

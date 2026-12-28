# Java

Java é uma linguagem orientada a objetos compilada em bytecode para a Java Virtual Machine. O .code 18 LTS instala o Eclipse Temurin, a compilação do OpenJDK do projeto Eclipse Adoptium.

| | |
|---|---|
| Versão | {{version}} |
| Local | `{{path}}` |

## Instalação

Selecione **Instalar** no topo desta página, ou abra **Ferramentas > Linguagens e ferramentas** e selecione **Java (Eclipse Temurin JDK)**. O .code 18 LTS baixa do adoptium.net o JDK da versão mais recente com suporte de longo prazo para Windows x64 (cerca de 200 MB) e o extrai na pasta mostrada acima. `JAVA_HOME` não é definido para o resto do sistema.

Um JDK no `PATH` ou em `JAVA_HOME` é detectado e usado.

## Criar um projeto

| Modelo | Conteúdo |
|---|---|
| [Aplicativo de console (Java)](code18:new/java-console) | `Main.java` que lê uma linha com `Scanner` e imprime uma resposta |
| [Aplicativo Swing (Java)](code18:new/java-swing) | `Main.java` com um `JFrame`, um campo de texto e um botão |

## Compilar e executar

Pressione <kbd>F5</kbd>. O .code 18 LTS:

1. Compila cada arquivo `.java` da pasta do projeto com `javac -encoding UTF-8`.
2. Encontra a classe com um método `main`. Se várias classes tiverem um, é usado o arquivo aberto.
3. Cria `<Nome>.jar` com essa classe como `Main-Class`. Os arquivos em `src\main\resources` são adicionados ao jar.

Os erros do compilador aparecem na **Lista de erros** com arquivo e linha. Uma exceção em tempo de execução leva à linha do rastreamento de pilha.

A configuração Debug compila com `-g`, que mantém os nomes das variáveis locais e os números de linha nos rastreamentos de pilha.

Programas que usam `javax.swing` ou `java.awt` são executados como aplicativos com janela.

> **Observação** Compilações do Maven e do Gradle não são executadas. Bibliotecas fora do JDK não são adicionadas ao class path: use apenas a biblioteca de classes do Java, ou copie o código-fonte de uma biblioteca para o projeto.

## Executar em outros computadores

O contêiner precisa de um **Java Runtime** no computador que o executa. O Redistributable oferece a instalação do Eclipse Temurin JRE na primeira vez que ele for necessário.

## Saiba mais

* [Aprender Java (dev.java)](https://dev.java/learn/)
* [Documentação da API do Java SE](https://docs.oracle.com/en/java/javase/)
* [Tutorial do Swing](https://docs.oracle.com/javase/tutorial/uiswing/)
* [Eclipse Temurin](https://adoptium.net/temurin/)

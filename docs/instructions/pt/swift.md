# Swift

Swift é uma linguagem de uso geral da Apple, desenvolvida como código aberto em swift.org. A toolchain para Windows inclui o compilador, o Swift Package Manager e o Foundation, e compila os programas em executáveis nativos.

| | |
|---|---|
| Versão | {{version}} |
| Local | `{{path}}` |

## Instalação

Selecione **Instalar** no topo desta página, ou abra **Ferramentas > Linguagens e ferramentas** e selecione **Swift**. O .code 18 LTS baixa a versão mais recente do swift.org (cerca de 2 GB) e executa o instalador dela para a sua conta de usuário, em `%LocalAppData%\Programs\Swift`. Depois de instalado, o Swift ocupa cerca de 5 GB.

O Swift vincula os programas com o vinculador da Microsoft, por isso precisa das **MSVC Build Tools** e do Windows SDK. Se estiverem faltando, o .code 18 LTS os instala primeiro.

Um Swift já instalado (pelo swift.org, pelo winget ou pelo instalador do Swift) é detectado e usado.

## Criar um projeto

Há dois modelos:

* [Aplicativo de console](code18:new/swift-console): um único `main.swift`, compilado com `swiftc`.
* [Pacote Swift](code18:new/swift-package): um pacote compilado com o Swift Package Manager:

```
Package.swift
Sources\<Nome>\main.swift
.gitignore
```

Adicione pacotes em `dependencies` no `Package.swift`. O Swift Package Manager os baixa na próxima compilação.

## Compilar e executar

Pressione <kbd>F5</kbd>. O .code 18 LTS:

1. Executa `swift build` quando a pasta contém `Package.swift` e usa o produto executável indicado nele.
2. Caso contrário, compila todos os arquivos `.swift` da pasta com `swiftc` em um único programa. O programa começa em `main.swift` ou no tipo marcado com `@main`.
3. Adiciona ao contêiner as bibliotecas do runtime do Swift que o programa usa (`swiftCore.dll`, `Foundation.dll` e outras).

As compilações Release são otimizadas (`-O`). As compilações Debug mantêm as informações de depuração, para que uma falha indique o arquivo e a linha.

Os erros do compilador aparecem na **Lista de erros**. Um erro fatal em tempo de execução, como um índice fora do intervalo, leva à linha que o causou.

## Executar em outros computadores

O contêiner inclui o runtime do Swift, então o outro computador só precisa do Redistributable. Programas que importam o Foundation são maiores, porque o Foundation traz seus dados Unicode.

## Saiba mais

* [Documentação do Swift](https://www.swift.org/documentation/)
* [The Swift Programming Language](https://docs.swift.org/swift-book/)
* [Swift Package Manager](https://www.swift.org/documentation/package-manager/)
* [Swift Package Index](https://swiftpackageindex.com)

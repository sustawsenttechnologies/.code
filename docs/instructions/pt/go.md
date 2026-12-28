# Go

Go é uma linguagem compilada do Google, com sintaxe simples, compilações rápidas e uma biblioteca padrão ampla. Programas Go são compilados em um único executável nativo.

| | |
|---|---|
| Versão | {{version}} |
| Local | `{{path}}` |

## Instalação

Selecione **Instalar** no topo desta página, ou abra **Ferramentas > Linguagens e ferramentas** e selecione **Go**. O .code 18 LTS baixa o arquivo oficial para Windows x64 do go.dev (cerca de 80 MB) e o extrai na pasta mostrada acima. `GOROOT` e `PATH` não são alterados para o resto do sistema.

Uma instalação do Go em `C:\Program Files\Go` ou no `PATH` é detectada e usada.

## Criar um projeto

[Crie um módulo Go](code18:new/go-console). O modelo contém:

```
go.mod
main.go
.gitignore
```

O nome do módulo em `go.mod` se torna o nome do programa. Adicione dependências com uma linha `import` e uma linha `require` em `go.mod`, ou execute `go get` em um terminal na pasta do projeto.

## Compilar e executar

Pressione <kbd>F5</kbd>. O .code 18 LTS executa:

```
go build -trimpath -ldflags="-s -w" -o <name>.exe .
```

com `CGO_ENABLED=0` em `bin\Release` (colocado em `<name>.code18` quando esse formato de saída está selecionado).

* `-trimpath` remove do programa os nomes das pastas locais.
* `-ldflags="-s -w"` omite a tabela de símbolos nas compilações Release. A configuração Debug a mantém.
* Os módulos listados em `go.mod` são baixados na primeira compilação.

Os erros do compilador aparecem na **Lista de erros** com arquivo, linha e coluna. Um pânico em tempo de execução mostra o arquivo e a linha da chamada que falhou.

Um único arquivo `.go` sem `go.mod` é compilado com `go build <file>`.

## Executar em outros computadores

Programas Go são executáveis nativos. O outro computador só precisa do Redistributable.

## Solução de problemas

**go: cannot find main module.**
Abra a pasta que contém `go.mod`, não uma pasta acima dela.

**Pacotes que usam cgo não compilam.**
O cgo está desativado para que os programas não precisem de um compilador C nem de DLLs do runtime do C. Use um pacote escrito apenas em Go.

## Saiba mais

* [A Tour of Go](https://go.dev/tour/)
* [Documentação do Go](https://go.dev/doc/)
* [Effective Go](https://go.dev/doc/effective_go)
* [Biblioteca padrão](https://pkg.go.dev/std)

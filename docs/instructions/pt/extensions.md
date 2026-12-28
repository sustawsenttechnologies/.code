# Extensões

As extensões adicionam ao editor do .code 18 LTS ferramentas, linguagens, temas de cores e trechos de código. Abra-as em **Extensões > Gerenciar extensões** ou com <kbd>Ctrl</kbd>+<kbd>Shift</kbd>+<kbd>X</kbd>.

## Instalar uma extensão

1. Abra **Extensões > Gerenciar extensões**.
2. Encontre a extensão com a pesquisa e os dois filtros (instaladas, atualizações, categoria).
3. Selecione **Instalar** e leia o que a extensão poderá fazer.

Ela funciona na hora, sem reiniciar o .code 18 LTS. Quando uma versão mais nova é publicada, o botão passa a ser **Atualizar**.

**Instalar de um arquivo** instala um arquivo `.code18ext` recebido de outra pessoa. A lista de extensões não o verifica, então instale-o somente se confiar no autor.

## O que uma extensão pode fazer

Cada extensão é executada em uma página isolada. Ela não acessa arquivos, programas nem a internet sem a sua permissão na instalação. Uma atualização que pede mais pergunta de novo.

| Acesso | O que significa |
|---|---|
| Arquivo aberto | Ler e alterar o arquivo no editor. |
| Projeto | Ler, ou também alterar, os arquivos do projeto aberto. Nunca os de fora. |
| Internet | Enviar e receber dados, em todos os endereços ou somente nos indicados. |
| Programas | Executar os programas que ela indica, por exemplo `git`. |

> [!WARNING]
> Uma extensão que pode executar um programa pode fazer tudo o que esse programa faz com os seus direitos. Veja quem a criou.

## Usar extensões

Cada extensão tem a própria entrada no menu **Extensões**, com seus comandos e seu painel. Os comandos também podem estar no menu de contexto do código e do explorador do projeto, e no início rápido (<kbd>Ctrl</kbd>+<kbd>Q</kbd>). Os temas de cores ficam no menu **Exibir**, com os temas do editor.

## Desativar e remover

**Desativar** mantém a extensão sem executá-la. **Remover** a exclui com tudo o que ela salvou. Se uma extensão estiver danificada, execute **Reparar** no .code 18 LTS Setup.

## Extensões do .code 18 LTS

| Extensão | O que adiciona |
|---|---|
| **Git** | Alterações, preparação, commits, branches, pull e push, histórico e comparação. Requer o Git for Windows. <kbd>Ctrl</kbd>+<kbd>Shift</kbd>+<kbd>G</kbd> |
| **Cliente HTTP** | Envia solicitações a uma API a partir de um painel ou de arquivos `.http`. <kbd>Ctrl</kbd>+<kbd>Alt</kbd>+<kbd>R</kbd> envia a solicitação no cursor. |
| **Visualização de Markdown** | Mostra um arquivo `.md` como ele vai ficar, enquanto você digita. <kbd>Ctrl</kbd>+<kbd>Shift</kbd>+<kbd>V</kbd> |

## Extensões somente para LTS

A janela de extensões do .code 18 LTS também tem extensões que o .code 18 normal não oferece. O filtro **Somente para LTS** mostra essas extensões. Outras extensões novas do .code 18 normal não aparecem no LTS.

| Extensão | O que adiciona |
|---|---|
| **Segurança das dependências** | Encontra vulnerabilidades conhecidas nos pacotes de um projeto (npm, NuGet, PyPI, Cargo, Go, Maven, Composer, RubyGems, Pub), mostra a versão que as corrige e grava um SBOM em CycloneDX. |
| **Datas de suporte** | Mostra até quando as linguagens, runtimes, frameworks e imagens de contêiner de um projeto recebem correções de segurança e para qual versão mudar. |
| **Busca de segredos** | Encontra senhas, chaves privadas e tokens nos arquivos de um projeto antes que cheguem a um repositório. Funciona sem internet e verifica de novo cada arquivo salvo. |

## Criar a sua

Uma extensão é uma pasta com `extension.json` e JavaScript. As .code 18 Build Tools criam um exemplo que funciona e o empacotam:

```
dotcode extension new me.my-extension
dotcode extension pack my-extension
```

Instale o arquivo `.code18ext` com **Instalar de um arquivo**. O formato, a API e como adicionar uma extensão à lista estão em `extensions/README.md` no [repositório do .code 18 LTS](https://github.com/sustawsenttechnologies/.code/tree/lts/extensions).

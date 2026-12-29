# .code 18 Build Tools

.code 18 Build Tools compilam e executam projetos do .code 18 sem o editor. Elas contêm o compilador `dotcode` e duas linhas de comando com todas as linguagens instaladas prontas. As Build Tools são instaladas para todos os usuários em `C:\Program Files\.code 18 Build Tools`.

| | |
|---|---|
| Versão | {{version}} |
| Local | `{{path}}` |

## Instalação e atualizações

Selecione **Instalar** no topo desta página, ou **Ferramentas > Linguagens e ferramentas** e marque **.code 18 Build Tools**. O Setup também as oferece na página **Linguagens e ferramentas**.

Quando uma compilação mais nova é publicada, **Linguagens e ferramentas** a mostra ao lado da versão instalada. Em uma linha de comando:

```
dotcode buildtools status
dotcode buildtools update
```

Várias versões podem ficar instaladas lado a lado: `dotcode buildtools use <versão>` alterna entre elas.

## Menu Iniciar

A pasta **.code 18 Build Tools** do menu Iniciar tem dois atalhos:

| Atalho | O que abre |
|---|---|
| **.code 18 Build Tools Command Prompt** | O prompt de comando com todas as linguagens instaladas no `PATH`. |
| **.code 18 Build Tools PowerShell** | O PowerShell com todas as linguagens instaladas no `PATH`. |

## Comandos mais usados

| Comando | O que faz |
|---|---|
| `help` | Lista todos os comandos. `help <comando>` mostra suas opções e exemplos. |
| `new <modelo> <nome>` | Cria um projeto a partir de um modelo. |
| `build` | Compila o projeto da pasta atual. `build --code` também o empacota em um arquivo `.code`. |
| `build --all` | Compila todos os projetos da pasta e das subpastas, vários ao mesmo tempo. `--changed` ignora os que não mudaram. |
| `run <programa>` | Executa um programa `.code` ou `.code18` nesta janela. |
| `watch --run` | Compila e executa o projeto de novo sempre que um arquivo muda. |
| `doctor` | Verifica as Build Tools, cada linguagem, o `PATH` e as configurações do Windows, e diz o que corrigir. |
| `versions` | Mostra todas as linguagens instaladas com suas versões. |
| `toolchains update` | Atualiza as linguagens instaladas pelo .code 18. `--check` só mostra o que há de novo. |
| `config export` | Salva as linguagens instaladas em `.dotcodeconfig`. `config install` prepara outro computador com esse arquivo. |
| `binary <file>` | Mostra o conteúdo de um EXE ou DLL e quais DLLs estão faltando. |

## Remover as Build Tools

Remova **.code 18 Build Tools** em **Aplicativos e recursos** nas Configurações do Windows, ou digite `dotcode buildtools uninstall`. As linguagens instaladas pelo .code 18 permanecem.

Se faltar no menu Iniciar um atalho das Build Tools, execute **Reparar** no .code 18 Setup.

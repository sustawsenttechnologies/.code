# Ruby

Ruby é uma linguagem dinâmica focada em código simples e legível. O .code 18 LTS instala o Ruby para Windows a partir do RubyInstaller.

| | |
|---|---|
| Versão | {{version}} |
| Local | `{{path}}` |

## Instalação

Selecione **Instalar** no topo desta página, ou abra **Ferramentas > Linguagens e ferramentas** e selecione **Ruby**. O .code 18 LTS baixa o RubyInstaller atual para Windows x64 sem o Devkit (cerca de 20 MB) e o executa em modo silencioso para o usuário atual, na pasta mostrada acima.

Uma instalação do Ruby no `PATH` é detectada e usada.

## Criar um projeto

[Crie um script Ruby](code18:new/ruby-script). O modelo contém `main.rb`, que lê uma linha com `gets` e imprime uma resposta.

## Compilar e executar

Pressione <kbd>F5</kbd>. O .code 18 LTS:

1. Verifica cada arquivo `.rb` do projeto com `ruby -wc`, que relata erros de sintaxe e avisos.
2. Copia os arquivos do projeto para o contêiner.

O programa começa no arquivo aberto, ou em `main.rb` ou `app.rb`.

Os erros de sintaxe aparecem na **Lista de erros**. Uma exceção em tempo de execução leva ao arquivo e à linha do backtrace.

### Gems

As gems não são incluídas no contêiner. As gems instaladas com `gem install` são carregadas da instalação do Ruby em tempo de execução, então o computador que executa o programa precisa ter as mesmas gems. Gems com extensões nativas precisam do Devkit MSYS2, que o .code 18 LTS não instala.

## Executar em outros computadores

O contêiner precisa do **Ruby** no computador que o executa. O Redistributable oferece a instalação na primeira vez que ele for necessário.

## Saiba mais

* [Documentação do Ruby](https://www.ruby-lang.org/pt/documentation/)
* [Ruby em vinte minutos](https://www.ruby-lang.org/pt/documentation/quickstart/)
* [RubyInstaller](https://rubyinstaller.org)
* [RubyGems](https://rubygems.org)

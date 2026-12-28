# Python

Python é uma linguagem de uso geral com uma biblioteca padrão ampla. O .code 18 LTS tem um compilador Python próprio: ele remove comentários e código não usado e coloca os módulos do projeto em um contêiner que inicia diretamente a partir do arquivo.

| | |
|---|---|
| Versão | {{version}} |
| Local | `{{path}}` |

## Instalação

Selecione **Instalar** no topo desta página, ou abra **Ferramentas > Linguagens e ferramentas** e selecione **Python**. O .code 18 LTS baixa do nuget.org o pacote oficial do CPython para Windows x64 (cerca de 22 MB) e o extrai na pasta mostrada acima. O Python não é registrado no Windows e o `PATH` não é alterado.

Um Python 3.8 ou posterior já existente é detectado e usado. O .code 18 LTS procura nesta ordem:

1. A variável de ambiente `CODE18_PYTHON`, definida com o caminho completo do `python.exe`.
2. O Python instalado pelo .code 18 LTS.
3. Instalações registradas no Windows (PEP 514), incluindo as do python.org.
4. O inicializador `py` e o `PATH`.

## Criar um projeto

[Crie um aplicativo Python](code18:new/python-console). O modelo contém `main.py`, que pede um nome e imprime uma resposta.

## Compilar e executar

Pressione <kbd>F5</kbd>. O programa começa no arquivo aberto, ou em `__main__.py`, `main.py` ou `app.py`. O contêiner recebe o nome da pasta do projeto.

O compilador:

1. Segue as importações a partir do arquivo de entrada e inclui cada módulo e pacote que faz parte da pasta do projeto.
2. Remove comentários, docstrings e linhas em branco e encurta a indentação.
3. Omite funções e classes que nunca são usadas.

Os erros de sintaxe aparecem na **Lista de erros** antes de qualquer execução. Uma exceção em tempo de execução leva à linha do traceback.

A configuração Debug mantém os números de linha inalterados, para que os tracebacks correspondam exatamente ao código-fonte.

### Controlar o que o compilador remove

O código alcançado apenas por `getattr`, `globals()`, `eval` ou semelhantes é detectado, e o módulo que o usa é incluído inteiro. Use estes comentários quando precisar de mais controle:

| Comentário | Efeito |
|---|---|
| `# c18: keep` | Na linha que define uma função ou classe, ou na linha acima: mantém-na mesmo que nada a chame. |
| `# c18: no-shake` | Em qualquer lugar de um módulo: mantém tudo nesse módulo. |
| `# c18: no-split` | Na linha que define uma função, ou na linha acima: em um contêiner `.code18`, mantém a função no seu módulo em vez de carregá-la na primeira chamada. |

### Pacotes do pip

Apenas os módulos dentro da pasta do projeto são incluídos. Pacotes instalados com `pip`, como `requests` ou `numpy`, são importados da instalação do Python em tempo de execução. O computador que executa o programa precisa ter os mesmos pacotes.

## Executar em outros computadores

O contêiner precisa do **Python 3.8 ou posterior** no computador que o executa. O Redistributable oferece a instalação do Python na primeira vez que ele for necessário.

## Solução de problemas

**ModuleNotFoundError para um pacote instalado com pip.**
O pacote está instalado para um Python diferente do que o .code 18 LTS usa. Confira a versão no topo desta página e execute `"{{exe}}" -m pip install <package>`.

**Uma função está faltando em tempo de execução.**
O compilador a removeu porque não encontrou referências a ela. Adicione `# c18: keep` à linha que a define.

## Saiba mais

* [Tutorial do Python](https://docs.python.org/pt-br/3/tutorial/)
* [Biblioteca padrão do Python](https://docs.python.org/pt-br/3/library/)
* [Referência da linguagem Python](https://docs.python.org/pt-br/3/reference/)
* [Python Package Index](https://pypi.org)

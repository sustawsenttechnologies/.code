# PHP

PHP é uma linguagem de script conhecida principalmente pelo desenvolvimento web. Ela também executa programas de linha de comando, e é assim que o .code 18 LTS a usa.

| | |
|---|---|
| Versão | {{version}} |
| Local | `{{path}}` |

## Instalação

Selecione **Instalar** no topo desta página, ou abra **Ferramentas > Linguagens e ferramentas** e selecione **PHP**. O .code 18 LTS baixa a compilação x64 atual do windows.php.net (cerca de 32 MB) e a extrai na pasta mostrada acima.

Um `php.exe` no `PATH` é detectado e usado.

## Criar um projeto

[Crie um script PHP](code18:new/php-script). O modelo contém `index.php`, que lê uma linha da entrada padrão com `fgets(STDIN)` e imprime uma resposta.

## Compilar e executar

Pressione <kbd>F5</kbd>. O .code 18 LTS:

1. Verifica a sintaxe de cada arquivo `.php` do projeto com `php -l`.
2. Copia os arquivos do projeto para o contêiner.

O programa começa no arquivo aberto, ou em `index.php` ou `main.php`, e é executado com `php <entry>`.

Os erros de análise aparecem na **Lista de erros**. Avisos e exceções não tratadas em tempo de execução levam ao arquivo e à linha que o PHP informa.

### Extensões

A compilação do PHP para Windows inclui extensões como `mbstring`, `openssl`, `curl` e `pdo_sqlite` como DLLs na pasta `ext`. Para ativar uma, copie `php.ini-development` para `php.ini` na pasta do PHP e remova o `;` antes da linha `extension=`:

```ini
extension_dir = "ext"
extension=mbstring
```

O computador que executa o programa precisa das mesmas configurações no `php.ini`.

## Executar em outros computadores

O contêiner precisa do **PHP** no computador que o executa. O Redistributable oferece a instalação na primeira vez que ele for necessário.

## Saiba mais

* [Manual do PHP](https://www.php.net/manual/pt_BR/)
* [PHP na linha de comando](https://www.php.net/manual/pt_BR/features.commandline.php)
* [Composer](https://getcomposer.org/doc/)

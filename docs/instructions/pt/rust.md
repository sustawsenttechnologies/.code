# Rust

Rust é uma linguagem de programação de sistemas que gera código nativo rápido sem coletor de lixo. O .code 18 LTS instala a toolchain estável com o rustup e compila os projetos com o Cargo.

| | |
|---|---|
| Versão | {{version}} |
| Local | `{{path}}` |

## Instalação

Selecione **Instalar** no topo desta página, ou abra **Ferramentas > Linguagens e ferramentas** e selecione **Rust**. O .code 18 LTS executa o `rustup-init.exe` oficial e instala a toolchain estável na pasta mostrada acima (cerca de 260 MB para baixar). O `PATH` e o perfil do usuário não são alterados.

* Quando as [MSVC Build Tools](code18:topic/msvc) estão instaladas, o Rust usa a toolchain `x86_64-pc-windows-msvc` e o vinculador da Microsoft.
* Caso contrário, usa a toolchain independente `x86_64-pc-windows-gnu`, que não precisa de mais nada.

Uma instalação do Rust em `%USERPROFILE%\.cargo` é detectada e usada.

## Criar um projeto

[Crie um programa Rust](code18:new/rust-console). O modelo contém:

```
Cargo.toml
src\main.rs
.gitignore
```

O `Cargo.toml` usa a edição 2024. Adicione dependências em `[dependencies]`:

```toml
[dependencies]
rand = "0.9"
```

O Cargo as baixa do crates.io na próxima compilação.

## Compilar e executar

Pressione <kbd>F5</kbd>. O .code 18 LTS executa:

```
cargo build --release --message-format=short
```

e copia `target\release\<name>.exe`, junto com as DLLs ao lado dele, para `bin\Release` (colocado em `<name>.code18` quando esse formato de saída está selecionado). O nome do programa vem de `[[bin]] name` ou `[package] name` no `Cargo.toml`.

Os erros do compilador aparecem na **Lista de erros** com o código, por exemplo `E0308`. A configuração Debug executa `cargo build` sem `--release`.

Um único arquivo `.rs` sem `Cargo.toml` é compilado diretamente com `rustc`.

### Aplicativos do Windows

Para compilar um programa sem janela de console, por exemplo com um crate de interface gráfica, adicione esta linha no início de `src\main.rs`:

```rust
#![windows_subsystem = "windows"]
```

O .code 18 LTS detecta isso e executa o programa como aplicativo com janela.

## Executar em outros computadores

Programas Rust são executáveis nativos. O outro computador só precisa do Redistributable.

## Solução de problemas

**error: linker `link.exe` not found.**
A toolchain MSVC foi escolhida, mas as Build Tools foram removidas. Reinstale o Rust em **Ferramentas > Linguagens e ferramentas** para que ele passe para a toolchain GNU, ou instale as MSVC Build Tools.

**A primeira compilação demora.**
O Cargo compila cada dependência uma única vez. As compilações seguintes reutilizam os resultados na pasta `target`.

**O programa entrou em pânico.**
A **Lista de erros** mostra o arquivo e a linha da mensagem de pânico. Clique duas vezes para ir ao código. Compile com a configuração Debug para manter as verificações de estouro e as asserções de depuração ativas enquanto procura a causa.

## Saiba mais

* [The Rust Programming Language](https://doc.rust-lang.org/book/)
* [Rust by Example](https://doc.rust-lang.org/rust-by-example/)
* [The Cargo Book](https://doc.rust-lang.org/cargo/)
* [Biblioteca padrão](https://doc.rust-lang.org/std/)
* [crates.io](https://crates.io)

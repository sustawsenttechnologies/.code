# Rust

Rust は、ガベージ コレクターなしで高速なネイティブ コードを生成するシステム プログラミング言語です。.code 18 LTS は rustup で安定版ツールチェーンをインストールし、Cargo でプロジェクトをビルドします。

| | |
|---|---|
| バージョン | {{version}} |
| 場所 | `{{path}}` |

## インストール

このページの上部にある **インストール** を選ぶか、**ツール > 言語とツール** を開いて **Rust** を選びます。.code 18 LTS は公式の `rustup-init.exe` を実行し、安定版ツールチェーンを上記のフォルダーにインストールします (ダウンロード約 260 MB)。`PATH` やユーザー プロファイルは変更しません。

* [MSVC Build Tools](code18:topic/msvc) がインストールされている場合、Rust は `x86_64-pc-windows-msvc` ツールチェーンと Microsoft リンカーを使います。
* それ以外の場合は、ほかに何も必要としない自己完結型の `x86_64-pc-windows-gnu` ツールチェーンを使います。

`%USERPROFILE%\.cargo` にある Rust は検出され、そのまま使われます。

## プロジェクトの作成

[Rust プログラムを作成](code18:new/rust-console)します。テンプレートの内容:

```
Cargo.toml
src\main.rs
.gitignore
```

`Cargo.toml` は 2024 エディションを使います。依存関係は `[dependencies]` に追加します。

```toml
[dependencies]
rand = "0.9"
```

次回のビルド時に Cargo が crates.io からダウンロードします。

## ビルドと実行

<kbd>F5</kbd> キーを押します。.code 18 LTS は次のコマンドを実行します。

```
cargo build --release --message-format=short
```

そして `target\release\<name>.exe` を、隣にある DLL と一緒に `bin\Release` にコピーします (この出力形式を選んでいる場合は `<name>.code18` にまとめられます)。プログラム名は `Cargo.toml` の `[[bin]] name` または `[package] name` から決まります。

コンパイラ エラーは `E0308` のようなコード付きで **エラー一覧** に表示されます。Debug 構成では `--release` なしで `cargo build` を実行します。

`Cargo.toml` のない単独の `.rs` ファイルは `rustc` で直接コンパイルされます。

### Windows アプリケーション

GUI クレートなどを使ってコンソール ウィンドウのないプログラムをビルドするには、`src\main.rs` の先頭に次の行を追加します。

```rust
#![windows_subsystem = "windows"]
```

.code 18 LTS はこれを検出し、プログラムをウィンドウ アプリケーションとして実行します。

## 他のコンピューターでの実行

Rust のプログラムはネイティブの実行可能ファイルです。他のコンピューターに必要なのは Redistributable だけです。

## トラブルシューティング

**error: linker `link.exe` not found.**
MSVC ツールチェーンが選ばれていますが、Build Tools が削除されています。**ツール > 言語とツール** から Rust を再インストールして GNU ツールチェーンに切り替えるか、MSVC Build Tools をインストールしてください。

**最初のビルドに時間がかかる。**
Cargo はすべての依存関係を一度だけコンパイルします。以降のビルドでは `target` フォルダーの結果が再利用されます。

**プログラムがパニックした。**
**エラー一覧** にパニック メッセージのファイルと行が表示されます。ダブルクリックするとそのコードに移動します。原因を調べる間は Debug 構成でビルドし、オーバーフロー チェックとデバッグ アサーションを有効にしておきましょう。

## 詳細情報

* [The Rust Programming Language](https://doc.rust-lang.org/book/)
* [Rust by Example](https://doc.rust-lang.org/rust-by-example/)
* [The Cargo Book](https://doc.rust-lang.org/cargo/)
* [標準ライブラリ](https://doc.rust-lang.org/std/)
* [crates.io](https://crates.io)

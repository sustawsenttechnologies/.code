# .code 18 LTS を使い始める

.code 18 LTS は、その言語固有のコンパイラでプロジェクトをビルドし、通常のプログラム ファイルを `bin\<構成>` に出力します (Python は `.py` ファイルから実行されます)。ツール バーで **ネイティブ** ではなく **.code18** または **.code** を選ぶと、結果は 1 つのファイルにもパッケージ化され、.code 18 Redistributable がある PC ならダブルクリックで実行できます。

## 最初のプロジェクトを作成する

1. **ファイル > 新しいプロジェクト** を選びます (<kbd>Ctrl</kbd>+<kbd>Shift</kbd>+<kbd>N</kbd>)。
2. テンプレートを選びます。**必要: ...** と表示されるテンプレートには、まだインストールされていない言語またはツールが必要です。**今すぐインストール** を選んで追加します。
3. 名前と場所を入力し、**作成** を選びます。
4. <kbd>F5</kbd> キーを押してビルドして実行します。

プログラムは **出力** ウィンドウで実行されます。下部の入力行に入力すると、プログラムにテキストを送れます。

[C# コンソール アプリを作成](code18:new/csharp-console) · [Rust プログラムを作成](code18:new/rust-console) · [C++ プログラムを作成](code18:new/cpp-console)

## ビルドのしくみ

ビルド時に、.code 18 LTS はプロジェクト フォルダー内のファイルを調べてコンパイラを選びます。

| フォルダー内のファイル | .code 18 LTS のコンパイラ | 実行されるツール |
|---|---|---|
| `*.csproj`, `*.fsproj`, `*.vbproj` | .NET | `dotnet publish` |
| `Cargo.toml` | Rust | `cargo build` |
| `go.mod` | Go | `go build` |
| `build.zig` または `main.zig` | Zig | `zig build` または `zig build-exe` |
| `*.c`, `*.cpp` | C と C++ | MSVC `cl`、Clang、または `zig cc` |
| `package.json` | Node.js または Electron | `node --check`。ビルド スクリプトがあれば `npm run build` |
| `tsconfig.json` | TypeScript | `tsc` |
| `deno.json` | Deno | `deno check` |
| `bunfig.toml` または `bun.lock` | Bun | `bun build` |
| `*.java` | Java | `javac` と `jar` |
| `*.kt` | Kotlin | `kotlinc` |
| `pubspec.yaml` | Dart | `dart compile exe` |
| `Package.swift`, `*.swift` | Swift | `swift build`, `swiftc` |
| `*.py` | Python | .code 18 LTS の Python コンパイラ |
| `*.php`, `*.rb` | PHP, Ruby | `php -l` または `ruby -wc` による構文チェック |

コンパイラのエラーと警告は **エラー一覧** に表示されます。項目をダブルクリックすると該当行に移動します。

## コンテナー形式を選ぶ

| 形式 | 用途 |
|---|---|
| `.code18` | 日常のビルド。Python プログラムは各関数を最初の呼び出し時に読み込むため、大きなプログラムでも素早く起動します。 |
| `.code` | 配布用。ファイル サイズが最小になるよう圧縮されます。 |

どちらの形式にも同じプログラムが入っています。Redistributable は、コンテナーを初回実行時に 1 回だけキャッシュに展開し、以降はキャッシュから直接起動します。

## Debug と Release

| 構成 | 変わる点 |
|---|---|
| Release | コンパイラがプログラムを最適化します。デバッグ情報は含まれません。 |
| Debug | 最適化は無効で、デバッグ情報が保持されるため、エラー メッセージとスタック トレースが正しい行を指します。 |

## 他の PC でプログラムを実行する

`.code` または `.code18` ファイルを送ります。相手の PC に .code 18 Redistributable をインストールし、ファイルをダブルクリックします。ネイティブ プログラムは他に何も必要ありません。それ以外はそれぞれのランタイムが必要で、足りない場合は Redistributable がインストールを提案します。

| 言語 | 相手の PC に必要なもの |
|---|---|
| C, C++, Rust, Go, Zig, Swift, Dart | なし |
| C#, F#, Visual Basic | .NET Desktop Runtime |
| JavaScript (Node.js), TypeScript | Node.js |
| Electron | Electron |
| Deno, Bun | Deno または Bun |
| Java, Kotlin | Java Runtime |
| Python, PHP, Ruby | Python、PHP、または Ruby |

## 言語とツール

各言語には [説明] にページがあります。

* Windows デスクトップ: [.NET SDK](code18:topic/dotnet), [MSVC Build Tools](code18:topic/msvc)
* ネイティブ コード: [Rust](code18:topic/rust), [LLVM / Clang](code18:topic/llvm-mingw), [Go](code18:topic/go), [Zig](code18:topic/zig), [Swift](code18:topic/swift)
* JavaScript と Web: [Node.js](code18:topic/node), [Electron](code18:topic/electron), [TypeScript](code18:topic/typescript), [Deno](code18:topic/deno), [Bun](code18:topic/bun)
* スクリプト: [Python](code18:topic/python), [PHP](code18:topic/php), [Ruby](code18:topic/ruby)
* Java プラットフォーム: [Java](code18:topic/java), [Kotlin](code18:topic/kotlin)
* クロス プラットフォーム: [Dart](code18:topic/dart)

言語を追加または削除するには、**ツール > 言語とツール** を選びます。[言語とツールを開く](code18:tools)

.code 18 LTS がダウンロードしたツールは次の場所に保存されます。

```
{{toolchains}}
```

既にインストールされているツールは検出され、その場所のまま使われます。.code 18 LTS の外でツールをインストールした後は、**ツール > インストール済みのツールを再検出** を選びます。

## キーボード ショートカット

| ショートカット | コマンド |
|---|---|
| <kbd>F5</kbd> | ビルドして実行 |
| <kbd>F6</kbd> または <kbd>Ctrl</kbd>+<kbd>Shift</kbd>+<kbd>B</kbd> | ビルド |
| <kbd>Shift</kbd>+<kbd>F5</kbd> | 停止 |
| <kbd>Ctrl</kbd>+<kbd>Shift</kbd>+<kbd>N</kbd> | 新しいプロジェクト |
| <kbd>Ctrl</kbd>+<kbd>Shift</kbd>+<kbd>O</kbd> | フォルダーを開く |
| <kbd>Ctrl</kbd>+<kbd>F1</kbd> | 説明 |
| <kbd>F1</kbd> | エディターのコマンド パレット |

# .code 18 Build Tools

.code 18 Build Tools は、エディターを使わずに .code 18 のプロジェクトをビルドして実行します。`dotcode` コンパイラーと、インストール済みのすべての言語を使える 2 つのコマンド ラインが含まれます。Build Tools はすべてのユーザー向けに `C:\Program Files\.code 18 Build Tools` にインストールされます。

| | |
|---|---|
| バージョン | {{version}} |
| 場所 | `{{path}}` |

## インストールと更新

このページの上部にある **インストール** を選ぶか、**ツール > 言語とツール** で **.code 18 Build Tools** をオンにします。Setup の **言語とツール** ページでも選べます。

新しいビルドが公開されると、**言語とツール** にインストール済みのバージョンと並べて表示されます。コマンド ラインからは次のとおりです。

```
dotcode buildtools status
dotcode buildtools update
```

複数のバージョンを並べてインストールしておけます。`dotcode buildtools use <バージョン>` で切り替えます。

## スタート メニュー

スタート メニューの **.code 18 Build Tools** フォルダーには 2 つのショートカットがあります。

| ショートカット | 開くもの |
|---|---|
| **.code 18 Build Tools Command Prompt** | インストール済みのすべての言語が `PATH` にあるコマンド プロンプト。 |
| **.code 18 Build Tools PowerShell** | インストール済みのすべての言語が `PATH` にある PowerShell。 |

## よく使うコマンド

| コマンド | 動作 |
|---|---|
| `help` | すべてのコマンドを一覧表示します。`help <コマンド>` でオプションと例を表示します。 |
| `new <テンプレート> <名前>` | テンプレートからプロジェクトを作成します。 |
| `build` | 現在のフォルダーのプロジェクトをビルドします。`build --code` は `.code` ファイルにもパックします。 |
| `build --all` | フォルダーとその下にあるすべてのプロジェクトを、複数同時にビルドします。`--changed` は変更のないプロジェクトを省きます。 |
| `run <プログラム>` | `.code` または `.code18` プログラムをこのウィンドウで実行します。 |
| `watch --run` | ファイルが変わるたびにプロジェクトをビルドして実行し直します。 |
| `doctor` | Build Tools、各言語、`PATH`、Windows の設定を確認し、直すべき点を示します。 |
| `versions` | インストール済みのすべての言語とバージョンを表示します。 |
| `toolchains update` | .code 18 がインストールした言語を更新します。`--check` は新しいものを表示するだけです。 |
| `config export` | インストール済みの言語を `.dotcodeconfig` に保存します。`config install` はそのファイルから別のコンピューターを準備します。 |
| `binary <file>` | EXE や DLL の中身と、足りない DLL を表示します。 |

## Build Tools の削除

Windows の設定の **アプリと機能** で **.code 18 Build Tools** を削除するか、`dotcode buildtools uninstall` と入力します。.code 18 がインストールした言語は残ります。

スタート メニューに Build Tools のショートカットがない場合は、.code 18 Setup で **修復** を実行してください。

# Dart SDK

Dart はクライアント向けに最適化された Google の言語で、Flutter でも使われています。Dart SDK はコマンド ライン プログラムを自己完結型のネイティブ実行可能ファイルにコンパイルします。

| | |
|---|---|
| バージョン | {{version}} |
| 場所 | `{{path}}` |

## インストール

このページの上部にある **インストール** を選ぶか、**ツール > 言語とツール** を開いて **Dart SDK** を選びます。.code 18 LTS は Windows x64 向けの最新の安定版 SDK (約 215 MB) をダウンロードし、上記のフォルダーに展開します。

`PATH` にある `dart.exe` は検出され、そのまま使われます。

## プロジェクトの作成

[Dart コンソール アプリを作成](code18:new/dart-console)します。テンプレートの内容:

```
pubspec.yaml
bin\main.dart
.gitignore
```

pub.dev のパッケージは `pubspec.yaml` の `dependencies` に追加します。

## ビルドと実行

<kbd>F5</kbd> キーを押します。.code 18 LTS は次のように動作します。

1. フォルダーに `pubspec.yaml` があれば `dart pub get` を実行します。
2. エントリ ファイルを `dart compile exe` でネイティブ実行可能ファイルにコンパイルします。

エントリ ファイルは、`main` 関数を持つ場合は開いているファイル、それ以外は `bin\<name>.dart`、`bin\main.dart`、`main.dart` です。`<name>` は `pubspec.yaml` の `name` です。

コンパイラ エラーは **エラー一覧** に表示されます。実行時の未処理の例外はスタック トレースの行に関連付けられます。

## 他のコンピューターでの実行

プログラムは Dart ランタイムを含むネイティブの実行可能ファイルです。他のコンピューターに必要なのは Redistributable だけです。

## 詳細情報

* [Dart のドキュメント](https://dart.dev/guides)
* [言語ツアー](https://dart.dev/language)
* [コマンド ライン アプリ](https://dart.dev/tutorials/server/cmdline)
* [pub.dev](https://pub.dev)

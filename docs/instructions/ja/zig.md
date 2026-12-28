# Zig

Zig は汎用のシステム言語とツールチェーンです。そのコンパイラは Zig のコードをビルドするだけでなく、任意のターゲット向けに C と C++ もコンパイルできるため、.code 18 LTS は C/C++ プロジェクトの 3 番目の選択肢として使います。

| | |
|---|---|
| バージョン | {{version}} |
| 場所 | `{{path}}` |

## インストール

このページの上部にある **インストール** を選ぶか、**ツール > 言語とツール** を開いて **Zig** を選びます。.code 18 LTS は ziglang.org から Windows x64 向けの最新の安定版 (約 95 MB) をダウンロードし、上記のフォルダーに展開します。

## プロジェクトの作成

[Zig 実行可能ファイルを作成](code18:new/zig-console)します。テンプレートには、`std.debug.print` であいさつを出力する `main.zig` が 1 つだけ含まれます。

Zig はまだバージョン 1.0 に達しておらず、標準ライブラリはリリースごとに変わります。テンプレートでは、複数のリリースにわたって変わっていない関数だけを使っています。

## ビルドと実行

<kbd>F5</kbd> キーを押します。

* **`build.zig` がない場合**、.code 18 LTS は `main.zig` (または `src\main.zig`、開いているファイル) をコンパイルします。

  ```
  zig build-exe main.zig -O ReleaseSmall -femit-bin=<name>.exe
  ```

* **`build.zig` がある場合**、.code 18 LTS は `zig build -Doptimize=ReleaseSmall` を実行し、ビルド スクリプトがインストールした実行可能ファイルをまとめます。ビルド スクリプトは `b.installArtifact(exe)` を呼び出す必要があります。

Debug 構成では `-O Debug` を使い、安全性チェックとデバッグ情報を残します。

## Zig で C と C++ をビルドする

MSVC も Clang もインストールされていない場合、C/C++ プロジェクトは `x86_64-windows-gnu` ターゲット向けに `zig cc` と `zig c++` でコンパイルされます。すべての C/C++ ビルドに共通するオプションは [MSVC Build Tools](code18:topic/msvc) を参照してください。

## 他のコンピューターでの実行

Zig のプログラムはネイティブの実行可能ファイルです。他のコンピューターに必要なのは Redistributable だけです。

## トラブルシューティング

**zig build が実行可能ファイルをインストールしなかった。**
`build.zig` の `build` 関数に `b.installArtifact(exe);` を追加してください。

**古いチュートリアルのコードがコンパイルできない。**
お使いの Zig のバージョン ({{version}}) のリリース ノートを確認してください。I/O 関数など、標準ライブラリの名前はリリースごとに変わります。

## 詳細情報

* [Zig のドキュメント](https://ziglang.org/documentation/master/)
* [Zig 標準ライブラリ](https://ziglang.org/documentation/master/std/)
* [Zig を学ぶ](https://ziglang.org/learn/)

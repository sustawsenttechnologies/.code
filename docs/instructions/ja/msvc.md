# MSVC Build Tools

MSVC は Microsoft の C/C++ コンパイラ、リンカー、Windows SDK です。.code 18 LTS はこれを使って、Win32 デスクトップ アプリケーションを含む C および C++ プログラムをビルドします。Rust もインストールされていれば MSVC リンカーを使い、[Swift](code18:topic/swift) はプログラムのリンクに MSVC を必要とします。

| | |
|---|---|
| バージョン | {{version}} |
| 場所 | `{{path}}` |

## インストール

このページの上部にある **インストール** を選ぶか、**ツール > 言語とツール** を開いて **MSVC Build Tools** を選びます。.code 18 LTS は Visual Studio インストーラーを起動し、**C++ によるデスクトップ開発** ワークロードと推奨コンポーネントをインストールします。

* ダウンロードは約 2.6 GB で、ディスクを約 7 GB 使います。
* Build Tools はすべてのユーザーにインストールされます。Windows が管理者のアクセス許可を求めます。
* Build Tools には Visual Studio のライセンス条項が適用されます。条項には Visual Studio インストーラーで同意します。

C++ ワークロード付きの Visual Studio 2017 以降が既にインストールされている場合は、そのコンパイラが検出され、使われます。

> **ヒント** 小さな C/C++ プログラムをビルドするだけなら、[LLVM / Clang (MinGW)](code18:topic/llvm-mingw) のほうがダウンロードがずっと小さく、同じテンプレートをビルドできます。

## プロジェクトの作成

| テンプレート | 内容 |
|---|---|
| [コンソール アプリ (C++)](code18:new/cpp-console) | 1 行を読み取って返事を書き出す `main.cpp` |
| [Windows デスクトップ アプリ (C++)](code18:new/cpp-win32) | `wWinMain`、ウィンドウ クラス、メッセージ ループを持つ `main.cpp` |
| [コンソール アプリ (C)](code18:new/c-console) | `main.c` |

## ビルドと実行

<kbd>F5</kbd> キーを押します。.code 18 LTS は、プロジェクト フォルダーとそのサブフォルダーにあるすべての `.c` と `.cpp` ファイルを 1 つのプログラムにコンパイルします。

```
cl /nologo /utf-8 /W3 /EHsc /std:c++20 /O2 /MT <sources> /link /SUBSYSTEM:CONSOLE
```

* C++ ファイルは C++20、C ファイルは C17 としてコンパイルされます。ソース ファイルは UTF-8 として読み込まれます。
* C ランタイムは静的にリンクされる (`/MT`) ため、プログラムに Visual C++ 再頒布可能パッケージは不要です。
* `WinMain` または `wWinMain` を持つプログラムは Windows アプリケーション (`/SUBSYSTEM:WINDOWS`) としてリンクされます。`wWinMain` と `wmain` では `UNICODE` と `_UNICODE` も定義されます。
* `user32`、`gdi32`、`comctl32`、`comdlg32`、`shell32`、`ole32`、`advapi32`、`uuid` は自動的にリンクされます。
* Debug 構成では `/Od /Zi` を使います。

`C2065` などのコンパイラ エラーや `LNK2019` などのリンカー エラーは **エラー一覧** に表示されます。

複数の C/C++ コンパイラがインストールされている場合、.code 18 LTS は MSVC、Clang、Zig の順に使います。

## 他のコンピューターでの実行

プログラムは C ランタイムを含むネイティブの Windows 実行可能ファイルです。他のコンピューターに必要なのは Redistributable だけです。

## トラブルシューティング

**LNK2019: unresolved external symbol.**
関数が宣言されているものの、どのソース ファイルにも定義がないか、リンクされていないライブラリにあります。その他の Windows ライブラリには `#pragma comment(lib, "name.lib")` 行を追加してください。

**C1083: Cannot open include file.**
ヘッダー ファイルはプロジェクト フォルダーか Windows SDK に置く必要があります。`#include "..."` ではソース ファイルからの相対パスを使ってください。

**プログラムが読めない文字を出力する。**
ソース ファイルを UTF-8 (.code 18 LTS の既定) で保存し、ASCII 以外のテキストを出力する前に `SetConsoleOutputCP(CP_UTF8)` を呼び出してください。

## 詳細情報

* [Visual Studio の C++](https://learn.microsoft.com/cpp/)
* [C 言語リファレンス](https://learn.microsoft.com/cpp/c-language/)
* [Win32 デスクトップ プログラミング](https://learn.microsoft.com/windows/win32/)
* [コンパイラ オプション](https://learn.microsoft.com/cpp/build/reference/compiler-options)

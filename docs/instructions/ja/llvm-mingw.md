# LLVM / Clang (MinGW)

llvm-mingw は、Clang、LLD、MinGW-w64 のヘッダーとライブラリに基づく Windows 用の完全な C/C++ ツールチェーンです。Visual Studio のコンポーネントを必要としないため、.code 18 LTS で C/C++ プログラムをビルドするいちばん手軽な方法です。

| | |
|---|---|
| バージョン | {{version}} |
| 場所 | `{{path}}` |

## インストール

このページの上部にある **インストール** を選ぶか、**ツール > 言語とツール** を開いて **LLVM / Clang (MinGW)** を選びます。.code 18 LTS は最新の x86-64 リリース (約 175 MB) をダウンロードし、上記のフォルダーに展開します。システム全体には何もインストールしません。

## プロジェクトの作成

| テンプレート | 内容 |
|---|---|
| [コンソール アプリ (C++)](code18:new/cpp-console) | 1 行を読み取って返事を書き出す `main.cpp` |
| [Windows デスクトップ アプリ (C++)](code18:new/cpp-win32) | `wWinMain`、ウィンドウ クラス、メッセージ ループを持つ `main.cpp` |
| [コンソール アプリ (C)](code18:new/c-console) | `main.c` |

## ビルドと実行

<kbd>F5</kbd> キーを押します。[MSVC Build Tools](code18:topic/msvc) がインストールされていない場合、.code 18 LTS はプロジェクト フォルダーのすべての `.c` と `.cpp` ファイルを Clang でコンパイルします。

```
clang++ -std=c++20 -O2 -Wall -static <sources> -o <name>.exe
```

* C++ ファイルは C++20、C ファイルは C17 としてコンパイルされます。
* `-static` で C と C++ のランタイムをプログラムに組み込むため、MinGW の DLL に依存しません。
* `WinMain` または `wWinMain` を持つプログラムは `-mwindows` でリンクされます。`wWinMain` と `wmain` では `-municode` が追加されます。
* よく使う Windows ライブラリ (`user32`、`gdi32`、`comctl32`、`comdlg32`、`shell32`、`ole32`、`advapi32`、`uuid`) は自動的にリンクされます。
* Debug 構成では `-O2` の代わりに `-g` を使います。

警告とエラーは、ファイル、行、列付きで **エラー一覧** に表示されます。

MSVC もインストールされている場合、.code 18 LTS は MSVC を使います。Clang でビルドしたい場合は、**ツール > 言語とツール** から MSVC を削除してください。

## 他のコンピューターでの実行

プログラムは追加の DLL を必要としないネイティブの Windows 実行可能ファイルです。他のコンピューターに必要なのは Redistributable だけです。

## トラブルシューティング

**Windows 関数への undefined reference。**
Clang が認識する pragma でライブラリをリンクするか、その関数を宣言しているヘッダーをインクルードしてください。たとえば `PlaySound` には `#pragma comment(lib, "winmm")` を使います。

**fatal error: 'file.h' file not found.**
ヘッダーはプロジェクト フォルダー内に置き、相対パスでインクルードしてください。

## 詳細情報

* [Clang のドキュメント](https://clang.llvm.org/docs/)
* [llvm-mingw](https://github.com/mstorsjo/llvm-mingw)
* [MinGW-w64](https://www.mingw-w64.org)
* [C++ リファレンス](https://en.cppreference.com)

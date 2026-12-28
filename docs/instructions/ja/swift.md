# Swift

Swift は Apple の汎用言語で、swift.org でオープン ソースとして開発されています。Windows 用ツールチェーンにはコンパイラ、Swift Package Manager、Foundation が含まれ、プログラムをネイティブの実行可能ファイルにコンパイルします。

| | |
|---|---|
| バージョン | {{version}} |
| 場所 | `{{path}}` |

## インストール

このページの上部にある **インストール** を選ぶか、**ツール > 言語とツール** を開いて **Swift** を選びます。.code 18 LTS は swift.org から最新リリース (約 2 GB) をダウンロードし、そのインストーラーをユーザー アカウント用に `%LocalAppData%\Programs\Swift` へ実行します。インストール後、Swift は約 5 GB を使います。

Swift は Microsoft リンカーでプログラムをリンクするため、**MSVC Build Tools** と Windows SDK が必要です。これらがない場合、.code 18 LTS は先にインストールします。

既にインストールされている Swift (swift.org、winget、Swift インストーラーからのもの) は検出され、そのまま使われます。

## プロジェクトの作成

テンプレートは 2 つあります。

* [コンソール アプリ](code18:new/swift-console): `swiftc` でコンパイルされる 1 つの `main.swift`。
* [Swift パッケージ](code18:new/swift-package): Swift Package Manager でビルドされるパッケージ。

```
Package.swift
Sources\<名前>\main.swift
.gitignore
```

パッケージは `Package.swift` の `dependencies` に追加します。次回のビルド時に Swift Package Manager がダウンロードします。

## ビルドと実行

<kbd>F5</kbd> キーを押します。.code 18 LTS は次のように動作します。

1. フォルダーに `Package.swift` がある場合は `swift build` を実行し、そこで指定された実行可能プロダクトを使います。
2. それ以外の場合は、フォルダー内のすべての `.swift` ファイルを `swiftc` で 1 つのプログラムにコンパイルします。プログラムは `main.swift`、または `@main` が付いた型から始まります。
3. プログラムが使う Swift ランタイム ライブラリ (`swiftCore.dll`、`Foundation.dll` など) をコンテナーに追加します。

Release ビルドは最適化されます (`-O`)。Debug ビルドはデバッグ情報を残すため、クラッシュ時にファイルと行がわかります。

コンパイラ エラーは **エラー一覧** に表示されます。範囲外のインデックスなど、実行時の致命的なエラーは原因となった行に関連付けられます。

## 他のコンピューターでの実行

コンテナーには Swift ランタイムが含まれるため、他のコンピューターに必要なのは Redistributable だけです。Foundation をインポートするプログラムは、Foundation が Unicode データを含むため大きくなります。

## 詳細情報

* [Swift のドキュメント](https://www.swift.org/documentation/)
* [The Swift Programming Language](https://docs.swift.org/swift-book/)
* [Swift Package Manager](https://www.swift.org/documentation/package-manager/)
* [Swift Package Index](https://swiftpackageindex.com)

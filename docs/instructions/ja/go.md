# Go

Go は Google のコンパイル言語で、シンプルな構文、高速なビルド、充実した標準ライブラリを備えています。Go のプログラムは 1 つのネイティブ実行可能ファイルにコンパイルされます。

| | |
|---|---|
| バージョン | {{version}} |
| 場所 | `{{path}}` |

## インストール

このページの上部にある **インストール** を選ぶか、**ツール > 言語とツール** を開いて **Go** を選びます。.code 18 LTS は go.dev から公式の Windows x64 アーカイブ (約 80 MB) をダウンロードし、上記のフォルダーに展開します。システムのほかの部分の `GOROOT` や `PATH` は変更しません。

`C:\Program Files\Go` または `PATH` にある Go は検出され、そのまま使われます。

## プロジェクトの作成

[Go モジュールを作成](code18:new/go-console)します。テンプレートの内容:

```
go.mod
main.go
.gitignore
```

`go.mod` のモジュール名がプログラム名になります。依存関係は `import` 行と `go.mod` の `require` 行で追加するか、プロジェクト フォルダーのターミナルで `go get` を実行します。

## ビルドと実行

<kbd>F5</kbd> キーを押します。.code 18 LTS は次のコマンドを `CGO_ENABLED=0` で実行します。

```
go build -trimpath -ldflags="-s -w" -o <name>.exe .
```

出力先は `bin\Release` です (この出力形式を選んでいる場合は `<name>.code18` にまとめられます)。

* `-trimpath` はローカル フォルダー名をプログラムから取り除きます。
* `-ldflags="-s -w"` は Release ビルドでシンボル テーブルを省きます。Debug 構成では残ります。
* `go.mod` に記載されたモジュールは最初のビルド時にダウンロードされます。

コンパイラ エラーは、ファイル、行、列付きで **エラー一覧** に表示されます。実行時のパニックでは、失敗した呼び出しのファイルと行が表示されます。

`go.mod` のない単独の `.go` ファイルは `go build <file>` でビルドされます。

## 他のコンピューターでの実行

Go のプログラムはネイティブの実行可能ファイルです。他のコンピューターに必要なのは Redistributable だけです。

## トラブルシューティング

**go: cannot find main module.**
親フォルダーではなく、`go.mod` を含むフォルダーを開いてください。

**cgo を使うパッケージがビルドできない。**
プログラムが C コンパイラや C ランタイムの DLL を必要としないよう、cgo は無効になっています。純粋な Go のパッケージを使ってください。

## 詳細情報

* [A Tour of Go](https://go.dev/tour/)
* [Go のドキュメント](https://go.dev/doc/)
* [Effective Go](https://go.dev/doc/effective_go)
* [標準ライブラリ](https://pkg.go.dev/std)

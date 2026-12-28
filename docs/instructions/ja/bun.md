# Bun

Bun は、JavaScript と TypeScript のランタイム、パッケージ マネージャー、バンドラーを 1 つの実行可能ファイルにまとめたものです。TypeScript を直接実行し、すばやく起動します。

| | |
|---|---|
| バージョン | {{version}} |
| 場所 | `{{path}}` |

## インストール

このページの上部にある **インストール** を選ぶか、**ツール > 言語とツール** を開いて **Bun** を選びます。.code 18 LTS は GitHub から Windows x64 向けの最新リリース (約 45 MB) をダウンロードし、公開されている SHA-256 チェックサムで検証します。

## プロジェクトの作成

[Bun アプリを作成](code18:new/bun-app)します。テンプレートの内容:

```
package.json
bunfig.toml
index.ts
.gitignore
```

`bunfig.toml` はフォルダーを Bun プロジェクトとして示します。これがない場合、`package.json` のあるフォルダーは [Node.js](code18:topic/node) プロジェクトとしてビルドされます。

## ビルドと実行

<kbd>F5</kbd> キーを押します。`bunfig.toml`、`bun.lock`、`bun.lockb` のいずれかがあるフォルダーは Bun プロジェクトとしてビルドされます。.code 18 LTS は次のように動作します。

1. `bun build <entry> --target=bun` を実行して、構文エラーとインポート エラーを報告します。バンドルは破棄されます。
2. プロジェクトのファイルをコンテナーにコピーします。
3. `package.json` に本番用の依存関係があれば、`bun install --production` でインストールします。

エントリ ファイルは開いているファイル、`package.json` の `module` または `main` フィールド、または `index.ts` です。プログラムは `bun run <entry>` で実行されます。

## 他のコンピューターでの実行

コンテナーを実行するコンピューターには **Bun** が必要です。初めて必要になったときに Redistributable がインストールを提案します。

## 詳細情報

* [Bun のドキュメント](https://bun.sh/docs)
* [Bun API](https://bun.sh/docs/runtime/bun-apis)
* [bunfig.toml](https://bun.sh/docs/runtime/bunfig)

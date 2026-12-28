# Node.js

Node.js はブラウザーの外で JavaScript を実行します。.code 18 LTS はこれを使って JavaScript プログラムを検査・実行し、`npm` を実行し、TypeScript プログラムのランタイムとしても使います。

| | |
|---|---|
| バージョン | {{version}} |
| 場所 | `{{path}}` |

## インストール

このページの上部にある **インストール** を選ぶか、**ツール > 言語とツール** を開いて **Node.js** を選びます。.code 18 LTS は nodejs.org から Windows x64 向けの現在の LTS リリース (約 34 MB) をダウンロードし、上記のフォルダーに展開します。`npm` も含まれます。

`PATH` にある Node.js は検出され、そのまま使われます。

## プロジェクトの作成

[Node.js アプリを作成](code18:new/node-console)します。テンプレートの内容:

```
package.json
index.js
.gitignore
```

`index.js` は `node:readline/promises` で名前を尋ね、返事を出力します。

## ビルドと実行

<kbd>F5</kbd> キーを押します。`package.json` のあるフォルダーでは、.code 18 LTS は次のように動作します。

1. `package.json` に `build` スクリプトがあれば、`npm install` と `npm run build` を実行します。
2. すべての `.js`、`.mjs`、`.cjs` ファイルの構文を `node --check` で検査します。
3. プロジェクトのファイルをコンテナーにコピーします。`node_modules` は除外され、`dist`、`build`、`out` フォルダーは残ります。
4. 本番用の依存関係だけが含まれるよう、`npm install --omit=dev` を実行します。

プログラムは `package.json` の `main` フィールド、または `index.js` から始まります。

構文エラーは **エラー一覧** に表示されます。実行時の未処理の例外は、スタック トレースのファイルと行に関連付けられます。

> **注意** `bunfig.toml` または `bun.lock` を含むフォルダーは [Bun](code18:topic/bun) プロジェクトとして、`deno.json` を含むフォルダーは [Deno](code18:topic/deno) プロジェクトとしてビルドされます。

## 他のコンピューターでの実行

コンテナーを実行するコンピューターには **Node.js** が必要です。初めて必要になったときに Redistributable がインストールを提案します。

## トラブルシューティング

**npm install がネットワーク エラーで失敗する。**
npm は registry.npmjs.org からパッケージをダウンロードします。接続とプロキシ設定を確認してから、もう一度ビルドしてください。

**Cannot find module.**
パッケージを `devDependencies` ではなく `package.json` の `dependencies` に追加してください。開発用の依存関係はコンテナーに含まれません。

## 詳細情報

* [Node.js のドキュメント](https://nodejs.org/docs/latest/api/)
* [Node.js を学ぶ](https://nodejs.org/learn)
* [npm のドキュメント](https://docs.npmjs.com)
* [JavaScript リファレンス (MDN)](https://developer.mozilla.org/docs/Web/JavaScript)

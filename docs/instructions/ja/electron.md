# Electron

Electron は HTML、CSS、JavaScript でデスクトップ アプリケーションを作ります。各アプリケーションは Node.js のメイン プロセスと、1 つ以上の Chromium ウィンドウで動作します。

| | |
|---|---|
| バージョン | {{version}} |
| 場所 | `{{path}}` |

## インストール

このページの上部にある **インストール** を選ぶか、**ツール > 言語とツール** を開いて **Electron** を選びます。.code 18 LTS は GitHub から Windows x64 向けの最新の安定版 Electron (約 115 MB) をダウンロードします。プロジェクトのビルドには `npm` 用の [Node.js](code18:topic/node) も必要なので、一緒に選んでください。

プロジェクトが Electron のコピーを個別にダウンロードすることはありません。ビルド中、.code 18 LTS は `ELECTRON_SKIP_BINARY_DOWNLOAD=1` を設定し、プログラムはここにインストールされた Electron で実行されます。

## プロジェクトの作成

[Electron アプリを作成](code18:new/electron-app)します。テンプレートの内容:

| ファイル | 役割 |
|---|---|
| `package.json` | 名前、バージョン、`"main": "main.js"`。`devDependencies` に `electron` を記載。 |
| `main.js` | メイン プロセス。ウィンドウを作成し、最後のウィンドウが閉じると終了します。 |
| `preload.js` | `contextBridge` で Electron、Chromium、Node.js のバージョン番号をページに渡します。 |
| `index.html`、`styles.css`、`renderer.js` | ウィンドウに表示されるページ。 |

ウィンドウは Electron の既定値を維持します。コンテキスト分離は有効、Node.js 統合は無効で、`index.html` は Content Security Policy を設定します。これらの設定は変えないでください。ページから Node.js を使うのは、`preload.js` が公開する関数を通じてだけにします。

## ビルドと実行

<kbd>F5</kbd> キーを押します。`package.json` の `dependencies` または `devDependencies` に `electron` が記載されているフォルダーは、Electron プロジェクトとしてビルドされます。.code 18 LTS は次のように動作します。

1. `package.json` に `build` スクリプトがあれば `npm run build` を実行します。
2. すべての JavaScript ファイルの構文を `node --check` で検査します。
3. `node_modules` を除いてプロジェクトをコンテナーにコピーします。
4. 本番用の依存関係を `npm install --omit=dev` でインストールします。

アプリケーションは独自のウィンドウを開きます。メイン プロセスで `console.log` を使って書いたメッセージは **出力** ウィンドウに表示されます。ページのメッセージを見るには、メイン プロセスから開発者ツールを開きます。

```js
window.webContents.openDevTools();
```

## 他のコンピューターでの実行

コンテナーを実行するコンピューターには **Electron** が必要です。初めて必要になったときに Redistributable がインストールを提案し、そのコンピューター上のすべての Electron プログラムが同じコピーを共有します。そのため各プログラムは小さく保たれ、テンプレートは数キロバイトのコンテナーになります。

## トラブルシューティング

**ウィンドウが空白になる。**
`window.loadFile(...)` のパスを確認してください。パスは `package.json` を含むフォルダーからの相対パスです。

**ページで require is not defined になる。**
コンテキスト分離が有効な場合の想定どおりの動作です。Node.js のコードを `main.js` または `preload.js` に移し、`contextBridge` を通じて呼び出してください。

## 詳細情報

* [Electron のドキュメント](https://www.electronjs.org/docs/latest/)
* [プロセス モデル](https://www.electronjs.org/docs/latest/tutorial/process-model)
* [セキュリティ チェックリスト](https://www.electronjs.org/docs/latest/tutorial/security)
* [Electron API](https://www.electronjs.org/docs/latest/api/app)

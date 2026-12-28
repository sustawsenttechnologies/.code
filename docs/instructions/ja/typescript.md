# TypeScript

TypeScript は JavaScript に静的な型を追加します。.code 18 LTS はネイティブの TypeScript コンパイラで TypeScript を JavaScript にコンパイルし、その結果を Node.js で実行します。

| | |
|---|---|
| バージョン | {{version}} |
| 場所 | `{{path}}` |

## インストール

このページの上部にある **インストール** を選ぶか、**ツール > 言語とツール** を開いて **TypeScript** を選びます。.code 18 LTS は npm からコンパイラのネイティブ Windows ビルド (約 12 MB) をダウンロードし、プログラムを実行するための [Node.js](code18:topic/node) もインストールします。

## プロジェクトの作成

[TypeScript アプリを作成](code18:new/typescript-console)します。テンプレートの内容:

```
tsconfig.json
src\main.ts
.gitignore
```

`tsconfig.json` は `strict` モードを有効にし、ES2022 を対象にして Node.js のモジュール解決を使います。`rootDir` は `src` に設定されています。

## ビルドと実行

<kbd>F5</kbd> キーを押します。

* **`tsconfig.json` がある場合**、.code 18 LTS は `tsc -p tsconfig.json` を実行し、JavaScript をコンテナーに書き込みます。プログラムは `src\main.ts`、`src\index.ts`、`main.ts`、`index.ts`、または開いているファイルから始まります。
* **`tsconfig.json` がない場合**、開いているファイルが `--strict --target es2022 --module nodenext` でコンパイルされます。

型エラーは `TS2322` のようなコード付きで **エラー一覧** に表示され、ビルドは停止します。

> **注意** フォルダーに `package.json` もある場合は、[Node.js](code18:topic/node) プロジェクトとしてビルドされます。`tsc` を実行する `build` スクリプトを追加し、`main` をコンパイル後のファイルに設定してください。

## 他のコンピューターでの実行

コンテナーには JavaScript が入っており、実行するコンピューターには **Node.js** が必要です。初めて必要になったときに Redistributable がインストールを提案します。

## トラブルシューティング

**Cannot find name 'process' or 'require'.**
`package.json` のあるプロジェクトに Node.js の型定義をインストールする (`npm install --save-dev @types/node`) か、`node:` モジュールを `import` で使ってください。

**TS5110: Option 'module' must be set to 'NodeNext'.**
`tsconfig.json` で `module` と `moduleResolution` の両方を `nodenext` に設定してください。

## 詳細情報

* [TypeScript ハンドブック](https://www.typescriptlang.org/docs/handbook/intro.html)
* [tsconfig リファレンス](https://www.typescriptlang.org/tsconfig/)
* [Node.js で TypeScript を使う](https://nodejs.org/learn/typescript/introduction)

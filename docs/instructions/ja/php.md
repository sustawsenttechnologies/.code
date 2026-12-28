# PHP

PHP は Web 開発でよく知られたスクリプト言語です。コマンド ライン プログラムも実行でき、.code 18 LTS はその形で使います。

| | |
|---|---|
| バージョン | {{version}} |
| 場所 | `{{path}}` |

## インストール

このページの上部にある **インストール** を選ぶか、**ツール > 言語とツール** を開いて **PHP** を選びます。.code 18 LTS は windows.php.net から現在の x64 ビルド (約 32 MB) をダウンロードし、上記のフォルダーに展開します。

`PATH` にある `php.exe` は検出され、そのまま使われます。

## プロジェクトの作成

[PHP スクリプトを作成](code18:new/php-script)します。テンプレートには、`fgets(STDIN)` で標準入力から 1 行を読み取って返事を出力する `index.php` が含まれます。

## ビルドと実行

<kbd>F5</kbd> キーを押します。.code 18 LTS は次のように動作します。

1. プロジェクト内のすべての `.php` ファイルの構文を `php -l` で検査します。
2. プロジェクトのファイルをコンテナーにコピーします。

プログラムは開いているファイル、または `index.php`、`main.php` から始まり、`php <entry>` で実行されます。

解析エラーは **エラー一覧** に表示されます。実行時の警告と未処理の例外は、PHP が報告するファイルと行に関連付けられます。

### 拡張機能

Windows 用の PHP ビルドには、`mbstring`、`openssl`、`curl`、`pdo_sqlite` などの拡張機能が `ext` フォルダーの DLL として含まれています。有効にするには、PHP フォルダーで `php.ini-development` を `php.ini` にコピーし、`extension=` 行の先頭の `;` を削除します。

```ini
extension_dir = "ext"
extension=mbstring
```

プログラムを実行するコンピューターにも同じ `php.ini` の設定が必要です。

## 他のコンピューターでの実行

コンテナーを実行するコンピューターには **PHP** が必要です。初めて必要になったときに Redistributable がインストールを提案します。

## 詳細情報

* [PHP マニュアル](https://www.php.net/manual/ja/)
* [コマンド ラインで PHP を使う](https://www.php.net/manual/ja/features.commandline.php)
* [Composer](https://getcomposer.org/doc/)

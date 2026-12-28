# Ruby

Ruby は、シンプルで読みやすいコードを重視した動的言語です。.code 18 LTS は RubyInstaller から Windows 用の Ruby をインストールします。

| | |
|---|---|
| バージョン | {{version}} |
| 場所 | `{{path}}` |

## インストール

このページの上部にある **インストール** を選ぶか、**ツール > 言語とツール** を開いて **Ruby** を選びます。.code 18 LTS は Devkit なしの Windows x64 向けの現在の RubyInstaller (約 20 MB) をダウンロードし、現在のユーザー向けに上記のフォルダーへサイレント実行します。

`PATH` にある Ruby は検出され、そのまま使われます。

## プロジェクトの作成

[Ruby スクリプトを作成](code18:new/ruby-script)します。テンプレートには、`gets` で 1 行を読み取って返事を出力する `main.rb` が含まれます。

## ビルドと実行

<kbd>F5</kbd> キーを押します。.code 18 LTS は次のように動作します。

1. プロジェクト内のすべての `.rb` ファイルを `ruby -wc` で検査し、構文エラーと警告を報告します。
2. プロジェクトのファイルをコンテナーにコピーします。

プログラムは開いているファイル、または `main.rb`、`app.rb` から始まります。

構文エラーは **エラー一覧** に表示されます。実行時の例外はバックトレースのファイルと行に関連付けられます。

### gem

gem はコンテナーに含まれません。`gem install` でインストールした gem は実行時に Ruby のインストールから読み込まれるため、プログラムを実行するコンピューターにも同じ gem が必要です。ネイティブ拡張機能を持つ gem には MSYS2 Devkit が必要ですが、.code 18 LTS はこれをインストールしません。

## 他のコンピューターでの実行

コンテナーを実行するコンピューターには **Ruby** が必要です。初めて必要になったときに Redistributable がインストールを提案します。

## 詳細情報

* [Ruby のドキュメント](https://www.ruby-lang.org/ja/documentation/)
* [20 分ではじめる Ruby](https://www.ruby-lang.org/ja/documentation/quickstart/)
* [RubyInstaller](https://rubyinstaller.org)
* [RubyGems](https://rubygems.org)

# Java

Java は、Java 仮想マシン用のバイトコードにコンパイルされるオブジェクト指向言語です。.code 18 LTS は、Eclipse Adoptium プロジェクトによる OpenJDK ビルドの Eclipse Temurin をインストールします。

| | |
|---|---|
| バージョン | {{version}} |
| 場所 | `{{path}}` |

## インストール

このページの上部にある **インストール** を選ぶか、**ツール > 言語とツール** を開いて **Java (Eclipse Temurin JDK)** を選びます。.code 18 LTS は adoptium.net から Windows x64 向けの最新の長期サポート リリースの JDK (約 200 MB) をダウンロードし、上記のフォルダーに展開します。システムのほかの部分の `JAVA_HOME` は設定しません。

`PATH` または `JAVA_HOME` にある JDK は検出され、そのまま使われます。

## プロジェクトの作成

| テンプレート | 内容 |
|---|---|
| [コンソール アプリ (Java)](code18:new/java-console) | `Scanner` で 1 行を読み取って返事を出力する `Main.java` |
| [Swing アプリ (Java)](code18:new/java-swing) | `JFrame`、テキスト フィールド、ボタンを持つ `Main.java` |

## ビルドと実行

<kbd>F5</kbd> キーを押します。.code 18 LTS は次のように動作します。

1. プロジェクト フォルダーのすべての `.java` ファイルを `javac -encoding UTF-8` でコンパイルします。
2. `main` メソッドを持つクラスを探します。複数のクラスにある場合は、開いているファイルが使われます。
3. そのクラスを `Main-Class` とする `<Name>.jar` を作成します。`src\main\resources` のファイルは jar に追加されます。

コンパイラ エラーはファイルと行付きで **エラー一覧** に表示されます。実行時の例外はスタック トレースの行に関連付けられます。

Debug 構成では `-g` でコンパイルし、スタック トレースにローカル変数名と行番号を残します。

`javax.swing` または `java.awt` を使うプログラムはウィンドウ アプリケーションとして実行されます。

> **注意** Maven と Gradle のビルドは実行されません。JDK 以外のライブラリはクラス パスに追加されないため、Java クラス ライブラリだけを使うか、ライブラリのソースをプロジェクトにコピーしてください。

## 他のコンピューターでの実行

コンテナーを実行するコンピューターには **Java ランタイム** が必要です。初めて必要になったときに Redistributable が Eclipse Temurin JRE のインストールを提案します。

## 詳細情報

* [Java を学ぶ (dev.java)](https://dev.java/learn/)
* [Java SE API ドキュメント](https://docs.oracle.com/en/java/javase/)
* [Swing チュートリアル](https://docs.oracle.com/javase/tutorial/uiswing/)
* [Eclipse Temurin](https://adoptium.net/temurin/)

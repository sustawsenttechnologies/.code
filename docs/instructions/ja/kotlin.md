# Kotlin

Kotlin は JetBrains の簡潔な静的型付け言語で、Java 仮想マシン上で動作し、Java のコードと連携できます。

| | |
|---|---|
| バージョン | {{version}} |
| 場所 | `{{path}}` |

## インストール

このページの上部にある **インストール** を選ぶか、**ツール > 言語とツール** を開いて **Kotlin** を選びます。.code 18 LTS は GitHub の公式リリースから Kotlin のコマンド ライン コンパイラ (約 92 MB) をダウンロードし、公開されている SHA-256 チェックサムで検証します。コンパイラは Java 上で動作するため、[Java (Eclipse Temurin JDK)](code18:topic/java) も一緒にインストールされます。

## プロジェクトの作成

[Kotlin コンソール アプリを作成](code18:new/kotlin-console)します。テンプレートには、`readlnOrNull()` で 1 行を読み取って返事を出力する `main` 関数を持つ `Main.kt` が含まれます。

## ビルドと実行

<kbd>F5</kbd> キーを押します。.code 18 LTS は、プロジェクト フォルダーのすべての `.kt` ファイルを、Kotlin ランタイムを含む 1 つの jar にコンパイルします。

```
kotlinc <sources> -include-runtime -d <Name>.jar
```

コンパイラ エラーはファイルと行付きで **エラー一覧** に表示されます。実行時の例外はスタック トレースの行に関連付けられます。

Kotlin コンパイラはビルドのたびに Java 仮想マシンを起動するため、小さなプログラムでもビルドに数秒かかります。

> **注意** Gradle のビルドは実行されません。Kotlin 標準ライブラリと Java クラス ライブラリを使ってください。

## 他のコンピューターでの実行

コンテナーを実行するコンピューターには **Java ランタイム** が必要です。初めて必要になったときに Redistributable が Eclipse Temurin JRE のインストールを提案します。

## 詳細情報

* [Kotlin のドキュメント](https://kotlinlang.org/docs/home.html)
* [Kotlin ツアー](https://kotlinlang.org/docs/kotlin-tour-welcome.html)
* [コマンド ライン コンパイラ](https://kotlinlang.org/docs/command-line.html)
* [標準ライブラリ](https://kotlinlang.org/api/core/kotlin-stdlib/)

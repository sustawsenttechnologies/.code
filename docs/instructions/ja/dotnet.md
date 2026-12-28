# .NET SDK

.NET SDK は C#、F#、Visual Basic のプロジェクト (コンソール アプリ、Windows フォーム アプリ、WPF アプリ) をビルドします。.code 18 LTS は `dotnet publish` を実行し、発行されたアプリケーションをコンテナーにまとめます。

| | |
|---|---|
| バージョン | {{version}} |
| 場所 | `{{path}}` |

## インストール

このページの上部にある **インストール** を選ぶか、**ツール > 言語とツール** を開いて **.NET SDK** を選びます。.code 18 LTS は現在の長期サポート リリースをインストールします (ダウンロード約 290 MB、ディスク使用量 850 MB)。システム全体の .NET インストールは変更しません。

Visual Studio などで `C:\Program Files\dotnet` に既にインストールされている .NET SDK は検出され、そのまま使われます。

## プロジェクトの作成

| テンプレート | 内容 |
|---|---|
| [コンソール アプリ (C#)](code18:new/csharp-console) | 1 行を読み取って返事を書き出す `Program.cs` |
| [Windows フォーム アプリ (C#)](code18:new/csharp-winforms) | コードで作成したテキスト ボックスとボタンを持つ `MainForm.cs` |
| [WPF アプリ (C#)](code18:new/csharp-wpf) | 分離コード付きの `MainWindow.xaml` |
| [コンソール アプリ (F#)](code18:new/fsharp-console) | `Program.fs` |
| [Windows フォーム アプリ (Visual Basic)](code18:new/vb-winforms) | テキスト ボックスとボタンを持つ `MainForm.vb` |

テンプレートは、このコンピューターにインストールされている最新の .NET バージョンを対象にします。

`.csproj`、`.fsproj`、`.vbproj` ファイルを含む既存のフォルダーを開くこともできます。

## ビルドと実行

<kbd>F5</kbd> キーを押します。.code 18 LTS は次のコマンドを実行します。

```
dotnet publish <project> -c Release --self-contained false -p:UseAppHost=true -p:RollForward=LatestMajor
```

出力先は `bin\Release` です (この出力形式を選んでいる場合は `<Name>.code18` にまとめられます)。C#、F#、Visual Basic コンパイラのエラーは、`CS0103` のようなコード付きで **エラー一覧** に表示されます。

* **コンソール アプリ** (`<OutputType>Exe</OutputType>`) は **出力** ウィンドウで実行されます。入力行に入力したテキストは `Console.ReadLine` に渡されます。
* **Windows フォーム アプリと WPF アプリ** (`<OutputType>WinExe</OutputType>`) は独自のウィンドウを開きます。`Console.WriteLine` や `Debug.WriteLine` で書き出した内容は **出力** ウィンドウにも表示されます。

プロジェクト ファイルに記載されたパッケージ (`<PackageReference>`) は最初のビルド時に NuGet から復元され、コンテナーに含まれます。

> **注意** クラス ライブラリ (`<OutputType>Library</OutputType>`) は単独ではコンテナーにできません。アプリケーション プロジェクトからライブラリを参照し、アプリケーションをビルドしてください。

フォルダーに複数のプロジェクト ファイルがある場合、.code 18 LTS はアルファベット順で最初のものをビルドします。ソリューション ファイル (`.sln`) は使われません。

## 他のコンピューターでの実行

コンテナーはフレームワーク依存です。実行するコンピューターには **.NET デスクトップ ランタイム** が必要です。初めて必要になったときに Redistributable がランタイムのインストールを提案します。ビルドで `RollForward=LatestMajor` を設定しているため、.NET 8 向けにビルドしたプログラムは新しいランタイムでも動作します。

## トラブルシューティング

**NETSDK1045: The current .NET SDK does not support targeting .NET X.**
プロジェクトが、インストールされている SDK より新しい .NET バージョンを対象にしています。新しい SDK をインストールするか、プロジェクト ファイルの `<TargetFramework>` を手元にあるバージョン (例: `net8.0-windows`) に変更してください。

**Windows フォーム デザイナーがない。**
.code 18 LTS はフォームをコードとして編集します。テンプレートと同じように、フォームのコンストラクターでコントロールを作成して配置してください。

**WPF または Windows フォーム アプリが起動せず、何も表示されない。**
**出力** ウィンドウを確認してください。最初のウィンドウが開く前に発生した例外はそこに出力され、スタック トレースに行番号があれば **エラー一覧** からその行に移動できます。

## 詳細情報

* [.NET のドキュメント](https://learn.microsoft.com/dotnet/)
* [C# ガイド](https://learn.microsoft.com/dotnet/csharp/)
* [Windows フォーム](https://learn.microsoft.com/dotnet/desktop/winforms/)
* [WPF](https://learn.microsoft.com/dotnet/desktop/wpf/)
* [F# ガイド](https://learn.microsoft.com/dotnet/fsharp/)
* [Visual Basic ガイド](https://learn.microsoft.com/dotnet/visual-basic/)

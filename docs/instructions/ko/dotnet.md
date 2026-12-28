# .NET SDK

.NET SDK는 C#, F#, Visual Basic 프로젝트(콘솔 앱, Windows Forms 앱, WPF 앱)를 빌드합니다. .code 18 LTS은 `dotnet publish`를 실행하고 게시된 애플리케이션을 컨테이너로 묶습니다.

| | |
|---|---|
| 버전 | {{version}} |
| 위치 | `{{path}}` |

## 설치

이 페이지 위쪽의 **설치**를 선택하거나 **도구 > 언어 및 도구**에서 **.NET SDK**를 선택합니다. .code 18 LTS은 현재 장기 지원 릴리스를 설치합니다(다운로드 약 290MB, 디스크 850MB). 시스템 전체 .NET 설치는 변경하지 않습니다.

Visual Studio 등으로 `C:\Program Files\dotnet`에 이미 설치된 .NET SDK는 검색되어 그대로 사용됩니다.

## 프로젝트 만들기

| 템플릿 | 내용 |
|---|---|
| [콘솔 앱(C#)](code18:new/csharp-console) | 한 줄을 읽고 답을 출력하는 `Program.cs` |
| [Windows Forms 앱(C#)](code18:new/csharp-winforms) | 코드로 만든 텍스트 상자와 단추가 있는 `MainForm.cs` |
| [WPF 앱(C#)](code18:new/csharp-wpf) | 코드 숨김이 있는 `MainWindow.xaml` |
| [콘솔 앱(F#)](code18:new/fsharp-console) | `Program.fs` |
| [Windows Forms 앱(Visual Basic)](code18:new/vb-winforms) | 텍스트 상자와 단추가 있는 `MainForm.vb` |

템플릿은 이 컴퓨터에 설치된 최신 .NET 버전을 대상으로 합니다.

`.csproj`, `.fsproj`, `.vbproj` 파일이 있는 기존 폴더를 열 수도 있습니다.

## 빌드 및 실행

<kbd>F5</kbd> 키를 누릅니다. .code 18 LTS은 다음 명령을 실행합니다.

```
dotnet publish <project> -c Release --self-contained false -p:UseAppHost=true -p:RollForward=LatestMajor
```

출력은 `bin\Release`에 생성됩니다(이 출력 형식을 선택한 경우 `<Name>.code18`로 묶입니다). C#, F#, Visual Basic 컴파일러 오류는 `CS0103`과 같은 코드와 함께 **오류 목록**에 표시됩니다.

* **콘솔 앱**(`<OutputType>Exe</OutputType>`)은 **출력** 창에서 실행됩니다. 입력 줄에 입력한 텍스트는 `Console.ReadLine`으로 전달됩니다.
* **Windows Forms 앱과 WPF 앱**(`<OutputType>WinExe</OutputType>`)은 자체 창을 엽니다. `Console.WriteLine`이나 `Debug.WriteLine`으로 쓴 내용도 **출력** 창에 표시됩니다.

프로젝트 파일에 나열된 패키지(`<PackageReference>`)는 첫 빌드 때 NuGet에서 복원되어 컨테이너에 포함됩니다.

> **참고** 클래스 라이브러리(`<OutputType>Library</OutputType>`)는 단독으로 컨테이너로 만들 수 없습니다. 애플리케이션 프로젝트에서 라이브러리를 참조하고 애플리케이션을 빌드하세요.

폴더에 프로젝트 파일이 여러 개 있으면 .code 18 LTS은 알파벳순으로 첫 번째 파일을 빌드합니다. 솔루션 파일(`.sln`)은 사용하지 않습니다.

## 다른 컴퓨터에서 실행

컨테이너는 프레임워크 종속형이므로 실행하는 컴퓨터에 **.NET 데스크톱 런타임**이 필요합니다. 처음 필요할 때 Redistributable이 설치를 제안합니다. 빌드에서 `RollForward=LatestMajor`를 설정하므로 .NET 8용으로 빌드한 프로그램은 최신 런타임에서도 실행됩니다.

## 문제 해결

**NETSDK1045: The current .NET SDK does not support targeting .NET X.**
프로젝트가 설치된 SDK보다 새로운 .NET 버전을 대상으로 합니다. 최신 SDK를 설치하거나 프로젝트 파일의 `<TargetFramework>`를 사용 가능한 버전(예: `net8.0-windows`)으로 변경하세요.

**Windows Forms 디자이너가 없습니다.**
.code 18 LTS은 폼을 코드로 편집합니다. 템플릿처럼 폼 생성자에서 컨트롤을 만들고 배치하세요.

**WPF 또는 Windows Forms 앱이 시작되지 않고 아무것도 표시되지 않습니다.**
**출력** 창을 확인하세요. 첫 창이 열리기 전에 발생한 예외가 그곳에 출력되며, 스택 추적에 줄 번호가 있으면 **오류 목록**에서 해당 줄로 이동할 수 있습니다.

## 자세한 정보

* [.NET 설명서](https://learn.microsoft.com/dotnet/)
* [C# 가이드](https://learn.microsoft.com/dotnet/csharp/)
* [Windows Forms](https://learn.microsoft.com/dotnet/desktop/winforms/)
* [WPF](https://learn.microsoft.com/dotnet/desktop/wpf/)
* [F# 가이드](https://learn.microsoft.com/dotnet/fsharp/)
* [Visual Basic 가이드](https://learn.microsoft.com/dotnet/visual-basic/)

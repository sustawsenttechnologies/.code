# .code 18 LTS 시작하기

.code 18 LTS은 언어 고유의 컴파일러로 프로젝트를 빌드하고 일반 프로그램 파일을 `bin\<구성>`에 씁니다(Python은 `.py` 파일에서 실행됩니다). 도구 모음에서 **네이티브** 대신 **.code18** 또는 **.code**를 선택하면 결과가 하나의 파일로도 패키지되며, .code 18 Redistributable이 있는 모든 컴퓨터에서 두 번 클릭하여 실행할 수 있습니다.

## 첫 프로젝트 만들기

1. **파일 > 새 프로젝트**를 선택합니다(<kbd>Ctrl</kbd>+<kbd>Shift</kbd>+<kbd>N</kbd>).
2. 템플릿을 선택합니다. **필요: ...**가 표시된 템플릿은 아직 설치되지 않은 언어나 도구가 필요합니다. **지금 설치**를 선택하여 추가합니다.
3. 이름과 위치를 입력하고 **만들기**를 선택합니다.
4. <kbd>F5</kbd> 키를 눌러 빌드하고 실행합니다.

프로그램은 **출력** 창에서 실행됩니다. 아래쪽 입력 줄에 입력하여 프로그램에 텍스트를 보낼 수 있습니다.

[C# 콘솔 앱 만들기](code18:new/csharp-console) · [Rust 프로그램 만들기](code18:new/rust-console) · [C++ 프로그램 만들기](code18:new/cpp-console)

## 빌드 방식

빌드할 때 .code 18 LTS은 프로젝트 폴더의 파일을 확인하여 컴파일러를 선택합니다.

| 폴더의 파일 | .code 18 LTS 컴파일러 | 실행되는 도구 |
|---|---|---|
| `*.csproj`, `*.fsproj`, `*.vbproj` | .NET | `dotnet publish` |
| `Cargo.toml` | Rust | `cargo build` |
| `go.mod` | Go | `go build` |
| `build.zig` 또는 `main.zig` | Zig | `zig build` 또는 `zig build-exe` |
| `*.c`, `*.cpp` | C 및 C++ | MSVC `cl`, Clang 또는 `zig cc` |
| `package.json` | Node.js 또는 Electron | `node --check`, 빌드 스크립트가 있으면 `npm run build` |
| `tsconfig.json` | TypeScript | `tsc` |
| `deno.json` | Deno | `deno check` |
| `bunfig.toml` 또는 `bun.lock` | Bun | `bun build` |
| `*.java` | Java | `javac` 및 `jar` |
| `*.kt` | Kotlin | `kotlinc` |
| `pubspec.yaml` | Dart | `dart compile exe` |
| `Package.swift`, `*.swift` | Swift | `swift build`, `swiftc` |
| `*.py` | Python | .code 18 LTS Python 컴파일러 |
| `*.php`, `*.rb` | PHP, Ruby | `php -l` 또는 `ruby -wc`로 구문 검사 |

컴파일러 오류와 경고는 **오류 목록**에 표시됩니다. 항목을 두 번 클릭하면 해당 줄로 이동합니다.

## 컨테이너 형식 선택

| 형식 | 용도 |
|---|---|
| `.code18` | 일상적인 빌드. Python 프로그램은 각 함수를 처음 호출할 때 로드하므로 큰 프로그램도 빨리 시작됩니다. |
| `.code` | 배포용. 파일 크기가 가장 작도록 압축됩니다. |

두 형식에는 같은 프로그램이 들어 있습니다. Redistributable은 컨테이너를 처음 실행할 때 캐시에 한 번 압축 해제하고, 이후에는 캐시에서 바로 시작합니다.

## Debug와 Release

| 구성 | 달라지는 점 |
|---|---|
| Release | 컴파일러가 프로그램을 최적화합니다. 디버그 정보는 포함되지 않습니다. |
| Debug | 최적화가 꺼지고 디버그 정보가 유지되어 오류 메시지와 스택 추적이 올바른 줄을 가리킵니다. |

## 다른 컴퓨터에서 프로그램 실행

`.code` 또는 `.code18` 파일을 보냅니다. 다른 컴퓨터에 .code 18 Redistributable을 설치하고 파일을 두 번 클릭합니다. 네이티브 프로그램은 다른 것이 필요 없고, 나머지는 각자의 런타임이 필요하며 없으면 Redistributable이 설치를 제안합니다.

| 언어 | 다른 컴퓨터에 필요한 것 |
|---|---|
| C, C++, Rust, Go, Zig, Swift, Dart | 없음 |
| C#, F#, Visual Basic | .NET Desktop Runtime |
| JavaScript (Node.js), TypeScript | Node.js |
| Electron | Electron |
| Deno, Bun | Deno 또는 Bun |
| Java, Kotlin | Java Runtime |
| Python, PHP, Ruby | Python, PHP 또는 Ruby |

## 언어 및 도구

각 언어에는 설명 안에 페이지가 있습니다.

* Windows 데스크톱: [.NET SDK](code18:topic/dotnet), [MSVC Build Tools](code18:topic/msvc)
* 네이티브 코드: [Rust](code18:topic/rust), [LLVM / Clang](code18:topic/llvm-mingw), [Go](code18:topic/go), [Zig](code18:topic/zig), [Swift](code18:topic/swift)
* JavaScript 및 웹: [Node.js](code18:topic/node), [Electron](code18:topic/electron), [TypeScript](code18:topic/typescript), [Deno](code18:topic/deno), [Bun](code18:topic/bun)
* 스크립트: [Python](code18:topic/python), [PHP](code18:topic/php), [Ruby](code18:topic/ruby)
* Java 플랫폼: [Java](code18:topic/java), [Kotlin](code18:topic/kotlin)
* 크로스 플랫폼: [Dart](code18:topic/dart)

언어를 추가하거나 제거하려면 **도구 > 언어 및 도구**를 선택합니다. [언어 및 도구 열기](code18:tools)

.code 18 LTS이 다운로드한 도구는 다음 위치에 저장됩니다.

```
{{toolchains}}
```

이미 설치된 도구는 감지되어 있는 위치에서 사용됩니다. .code 18 LTS 밖에서 도구를 설치한 후에는 **도구 > 설치된 도구 다시 검색**을 선택합니다.

## 키보드 바로 가기

| 바로 가기 | 명령 |
|---|---|
| <kbd>F5</kbd> | 빌드 및 실행 |
| <kbd>F6</kbd> 또는 <kbd>Ctrl</kbd>+<kbd>Shift</kbd>+<kbd>B</kbd> | 빌드 |
| <kbd>Shift</kbd>+<kbd>F5</kbd> | 중지 |
| <kbd>Ctrl</kbd>+<kbd>Shift</kbd>+<kbd>N</kbd> | 새 프로젝트 |
| <kbd>Ctrl</kbd>+<kbd>Shift</kbd>+<kbd>O</kbd> | 폴더 열기 |
| <kbd>Ctrl</kbd>+<kbd>F1</kbd> | 설명 |
| <kbd>F1</kbd> | 편집기 명령 팔레트 |

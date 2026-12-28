# MSVC Build Tools

MSVC는 Microsoft의 C/C++ 컴파일러, 링커, Windows SDK입니다. .code 18 LTS은 이를 사용해 Win32 데스크톱 애플리케이션을 포함한 C 및 C++ 프로그램을 빌드합니다. Rust도 MSVC가 설치되어 있으면 MSVC 링커를 사용하며, [Swift](code18:topic/swift)는 프로그램을 링크하는 데 MSVC가 필요합니다.

| | |
|---|---|
| 버전 | {{version}} |
| 위치 | `{{path}}` |

## 설치

이 페이지 위쪽의 **설치**를 선택하거나 **도구 > 언어 및 도구**에서 **MSVC Build Tools**를 선택합니다. .code 18 LTS은 Visual Studio 설치 관리자를 시작하고 **C++를 사용한 데스크톱 개발** 워크로드와 권장 구성 요소를 설치합니다.

* 다운로드는 약 2.6GB이며 디스크를 약 7GB 사용합니다.
* Build Tools는 모든 사용자용으로 설치됩니다. Windows에서 관리자 권한을 요청합니다.
* Build Tools에는 Visual Studio 사용 조건이 적용되며, Visual Studio 설치 관리자에서 동의합니다.

C++ 워크로드가 있는 Visual Studio 2017 이상이 이미 설치되어 있으면 해당 컴파일러가 검색되어 사용됩니다.

> **팁** 작은 C/C++ 프로그램만 빌드한다면 [LLVM / Clang (MinGW)](code18:topic/llvm-mingw)이 다운로드 크기가 훨씬 작고 같은 템플릿을 빌드할 수 있습니다.

## 프로젝트 만들기

| 템플릿 | 내용 |
|---|---|
| [콘솔 앱(C++)](code18:new/cpp-console) | 한 줄을 읽고 답을 출력하는 `main.cpp` |
| [Windows 데스크톱 앱(C++)](code18:new/cpp-win32) | `wWinMain`, 창 클래스, 메시지 루프가 있는 `main.cpp` |
| [콘솔 앱(C)](code18:new/c-console) | `main.c` |

## 빌드 및 실행

<kbd>F5</kbd> 키를 누릅니다. .code 18 LTS은 프로젝트 폴더와 하위 폴더의 모든 `.c` 및 `.cpp` 파일을 하나의 프로그램으로 컴파일합니다.

```
cl /nologo /utf-8 /W3 /EHsc /std:c++20 /O2 /MT <sources> /link /SUBSYSTEM:CONSOLE
```

* C++ 파일은 C++20으로, C 파일은 C17로 컴파일됩니다. 소스 파일은 UTF-8로 읽습니다.
* C 런타임이 정적으로 링크되므로(`/MT`) 프로그램에 Visual C++ 재배포 가능 패키지가 필요하지 않습니다.
* `WinMain` 또는 `wWinMain`이 있는 프로그램은 Windows 애플리케이션(`/SUBSYSTEM:WINDOWS`)으로 링크됩니다. `wWinMain`과 `wmain`은 `UNICODE`와 `_UNICODE`도 정의합니다.
* `user32`, `gdi32`, `comctl32`, `comdlg32`, `shell32`, `ole32`, `advapi32`, `uuid`는 자동으로 링크됩니다.
* Debug 구성은 `/Od /Zi`를 사용합니다.

`C2065` 같은 컴파일러 오류와 `LNK2019` 같은 링커 오류는 **오류 목록**에 표시됩니다.

C/C++ 컴파일러가 여러 개 설치되어 있으면 .code 18 LTS은 MSVC, Clang, Zig 순으로 사용합니다.

## 다른 컴퓨터에서 실행

프로그램은 C 런타임이 포함된 네이티브 Windows 실행 파일입니다. 다른 컴퓨터에는 Redistributable만 있으면 됩니다.

## 문제 해결

**LNK2019: unresolved external symbol.**
함수가 선언되었지만 어느 소스 파일에도 정의되지 않았거나, 링크되지 않은 라이브러리에 있습니다. 다른 Windows 라이브러리는 `#pragma comment(lib, "name.lib")` 줄을 추가하세요.

**C1083: Cannot open include file.**
헤더 파일은 프로젝트 폴더나 Windows SDK에 있어야 합니다. `#include "..."`에서는 소스 파일 기준 상대 경로를 사용하세요.

**프로그램이 깨진 문자를 출력합니다.**
소스 파일을 UTF-8(.code 18 LTS 기본값)로 저장하고, ASCII가 아닌 텍스트를 출력하기 전에 `SetConsoleOutputCP(CP_UTF8)`를 호출하세요.

## 자세한 정보

* [Visual Studio의 C++](https://learn.microsoft.com/cpp/)
* [C 언어 참조](https://learn.microsoft.com/cpp/c-language/)
* [Win32 데스크톱 프로그래밍](https://learn.microsoft.com/windows/win32/)
* [컴파일러 옵션](https://learn.microsoft.com/cpp/build/reference/compiler-options)

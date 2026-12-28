# LLVM / Clang (MinGW)

llvm-mingw는 Clang, LLD, MinGW-w64 헤더와 라이브러리를 기반으로 하는 Windows용 완전한 C/C++ 툴체인입니다. Visual Studio 구성 요소가 필요 없으므로 .code 18 LTS에서 C/C++ 프로그램을 빌드하는 가장 빠른 방법입니다.

| | |
|---|---|
| 버전 | {{version}} |
| 위치 | `{{path}}` |

## 설치

이 페이지 위쪽의 **설치**를 선택하거나 **도구 > 언어 및 도구**에서 **LLVM / Clang (MinGW)**를 선택합니다. .code 18 LTS은 최신 x86-64 릴리스(약 175MB)를 다운로드하여 위 폴더에 압축을 풉니다. 시스템 전체에는 아무것도 설치하지 않습니다.

## 프로젝트 만들기

| 템플릿 | 내용 |
|---|---|
| [콘솔 앱(C++)](code18:new/cpp-console) | 한 줄을 읽고 답을 출력하는 `main.cpp` |
| [Windows 데스크톱 앱(C++)](code18:new/cpp-win32) | `wWinMain`, 창 클래스, 메시지 루프가 있는 `main.cpp` |
| [콘솔 앱(C)](code18:new/c-console) | `main.c` |

## 빌드 및 실행

<kbd>F5</kbd> 키를 누릅니다. [MSVC Build Tools](code18:topic/msvc)가 설치되어 있지 않으면 .code 18 LTS은 프로젝트 폴더의 모든 `.c` 및 `.cpp` 파일을 Clang으로 컴파일합니다.

```
clang++ -std=c++20 -O2 -Wall -static <sources> -o <name>.exe
```

* C++ 파일은 C++20으로, C 파일은 C17로 컴파일됩니다.
* `-static`은 C 및 C++ 런타임을 프로그램에 포함하므로 MinGW DLL에 의존하지 않습니다.
* `WinMain` 또는 `wWinMain`이 있는 프로그램은 `-mwindows`로 링크됩니다. `wWinMain`과 `wmain`은 `-municode`를 추가합니다.
* 자주 쓰는 Windows 라이브러리(`user32`, `gdi32`, `comctl32`, `comdlg32`, `shell32`, `ole32`, `advapi32`, `uuid`)는 자동으로 링크됩니다.
* Debug 구성은 `-O2` 대신 `-g`를 사용합니다.

경고와 오류는 파일, 줄, 열과 함께 **오류 목록**에 표시됩니다.

MSVC도 설치되어 있으면 .code 18 LTS은 MSVC를 사용합니다. Clang으로 빌드하려면 **도구 > 언어 및 도구**에서 MSVC를 제거하세요.

## 다른 컴퓨터에서 실행

프로그램은 추가 DLL이 필요 없는 네이티브 Windows 실행 파일입니다. 다른 컴퓨터에는 Redistributable만 있으면 됩니다.

## 문제 해결

**Windows 함수에 대한 undefined reference.**
Clang이 인식하는 pragma로 라이브러리를 링크하거나 함수를 선언하는 헤더를 포함하세요. 예를 들어 `PlaySound`에는 `#pragma comment(lib, "winmm")`을 사용합니다.

**fatal error: 'file.h' file not found.**
헤더를 프로젝트 폴더 안에 두고 상대 경로로 포함하세요.

## 자세한 정보

* [Clang 설명서](https://clang.llvm.org/docs/)
* [llvm-mingw](https://github.com/mstorsjo/llvm-mingw)
* [MinGW-w64](https://www.mingw-w64.org)
* [C++ 참조](https://en.cppreference.com)

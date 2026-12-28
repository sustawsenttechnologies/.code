# Zig

Zig는 범용 시스템 언어이자 툴체인입니다. 컴파일러가 Zig 코드를 빌드하고 모든 대상에 대해 C와 C++도 컴파일할 수 있으므로, .code 18 LTS은 C/C++ 프로젝트의 세 번째 선택지로 사용합니다.

| | |
|---|---|
| 버전 | {{version}} |
| 위치 | `{{path}}` |

## 설치

이 페이지 위쪽의 **설치**를 선택하거나 **도구 > 언어 및 도구**에서 **Zig**를 선택합니다. .code 18 LTS은 ziglang.org에서 Windows x64용 최신 안정 릴리스(약 95MB)를 다운로드하여 위 폴더에 압축을 풉니다.

## 프로젝트 만들기

[Zig 실행 파일을 만듭니다](code18:new/zig-console). 템플릿에는 `std.debug.print`로 인사말을 출력하는 `main.zig` 파일 하나가 들어 있습니다.

Zig는 아직 1.0에 도달하지 않았으며 표준 라이브러리는 릴리스마다 바뀝니다. 템플릿은 여러 릴리스 동안 바뀌지 않은 함수만 사용합니다.

## 빌드 및 실행

<kbd>F5</kbd> 키를 누릅니다.

* **`build.zig`가 없으면** .code 18 LTS은 `main.zig`(또는 `src\main.zig`나 열려 있는 파일)를 컴파일합니다.

  ```
  zig build-exe main.zig -O ReleaseSmall -femit-bin=<name>.exe
  ```

* **`build.zig`가 있으면** .code 18 LTS은 `zig build -Doptimize=ReleaseSmall`을 실행하고 빌드 스크립트가 설치한 실행 파일을 묶습니다. 빌드 스크립트는 `b.installArtifact(exe)`를 호출해야 합니다.

Debug 구성은 `-O Debug`를 사용하여 안전성 검사와 디버그 정보를 유지합니다.

## Zig로 C와 C++ 빌드

MSVC와 Clang이 모두 설치되어 있지 않으면 C/C++ 프로젝트는 `x86_64-windows-gnu` 대상으로 `zig cc`와 `zig c++`로 컴파일됩니다. 모든 C/C++ 빌드에 적용되는 옵션은 [MSVC Build Tools](code18:topic/msvc)를 참조하세요.

## 다른 컴퓨터에서 실행

Zig 프로그램은 네이티브 실행 파일입니다. 다른 컴퓨터에는 Redistributable만 있으면 됩니다.

## 문제 해결

**zig build가 실행 파일을 설치하지 않았습니다.**
`build.zig`의 `build` 함수에 `b.installArtifact(exe);`를 추가하세요.

**오래된 튜토리얼의 코드가 컴파일되지 않습니다.**
사용 중인 Zig 버전({{version}})의 릴리스 정보를 확인하세요. I/O 함수 등 표준 라이브러리의 이름은 릴리스마다 바뀝니다.

## 자세한 정보

* [Zig 설명서](https://ziglang.org/documentation/master/)
* [Zig 표준 라이브러리](https://ziglang.org/documentation/master/std/)
* [Zig 배우기](https://ziglang.org/learn/)

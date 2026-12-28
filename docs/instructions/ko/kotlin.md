# Kotlin

Kotlin은 JetBrains의 간결한 정적 형식 언어로, Java 가상 머신에서 실행되며 Java 코드와 함께 동작합니다.

| | |
|---|---|
| 버전 | {{version}} |
| 위치 | `{{path}}` |

## 설치

이 페이지 위쪽의 **설치**를 선택하거나 **도구 > 언어 및 도구**에서 **Kotlin**을 선택합니다. .code 18 LTS은 GitHub의 공식 릴리스에서 Kotlin 명령줄 컴파일러(약 92MB)를 다운로드하고 게시된 SHA-256 체크섬으로 확인합니다. 컴파일러는 Java에서 실행되므로 [Java (Eclipse Temurin JDK)](code18:topic/java)도 함께 설치됩니다.

## 프로젝트 만들기

[Kotlin 콘솔 앱을 만듭니다](code18:new/kotlin-console). 템플릿에는 `readlnOrNull()`로 한 줄을 읽고 답을 출력하는 `main` 함수가 있는 `Main.kt`가 들어 있습니다.

## 빌드 및 실행

<kbd>F5</kbd> 키를 누릅니다. .code 18 LTS은 프로젝트 폴더의 모든 `.kt` 파일을 Kotlin 런타임이 포함된 하나의 jar로 컴파일합니다.

```
kotlinc <sources> -include-runtime -d <Name>.jar
```

컴파일러 오류는 파일과 줄과 함께 **오류 목록**에 표시됩니다. 런타임 예외는 스택 추적의 줄로 연결됩니다.

Kotlin 컴파일러는 빌드할 때마다 Java 가상 머신을 시작하므로 작은 프로그램도 빌드에 몇 초가 걸립니다.

> **참고** Gradle 빌드는 실행되지 않습니다. Kotlin 표준 라이브러리와 Java 클래스 라이브러리를 사용하세요.

## 다른 컴퓨터에서 실행

컨테이너를 실행하는 컴퓨터에 **Java 런타임**이 필요합니다. 처음 필요할 때 Redistributable이 Eclipse Temurin JRE 설치를 제안합니다.

## 자세한 정보

* [Kotlin 설명서](https://kotlinlang.org/docs/home.html)
* [Kotlin 둘러보기](https://kotlinlang.org/docs/kotlin-tour-welcome.html)
* [명령줄 컴파일러](https://kotlinlang.org/docs/command-line.html)
* [표준 라이브러리](https://kotlinlang.org/api/core/kotlin-stdlib/)

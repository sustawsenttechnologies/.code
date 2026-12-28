# Java

Java는 Java 가상 머신용 바이트코드로 컴파일되는 객체 지향 언어입니다. .code 18 LTS은 Eclipse Adoptium 프로젝트의 OpenJDK 빌드인 Eclipse Temurin을 설치합니다.

| | |
|---|---|
| 버전 | {{version}} |
| 위치 | `{{path}}` |

## 설치

이 페이지 위쪽의 **설치**를 선택하거나 **도구 > 언어 및 도구**에서 **Java (Eclipse Temurin JDK)**를 선택합니다. .code 18 LTS은 adoptium.net에서 Windows x64용 최신 장기 지원 릴리스의 JDK(약 200MB)를 다운로드하여 위 폴더에 압축을 풉니다. 시스템의 나머지 부분에 대한 `JAVA_HOME`은 설정하지 않습니다.

`PATH` 또는 `JAVA_HOME`에 있는 JDK는 검색되어 그대로 사용됩니다.

## 프로젝트 만들기

| 템플릿 | 내용 |
|---|---|
| [콘솔 앱(Java)](code18:new/java-console) | `Scanner`로 한 줄을 읽고 답을 출력하는 `Main.java` |
| [Swing 앱(Java)](code18:new/java-swing) | `JFrame`, 텍스트 필드, 단추가 있는 `Main.java` |

## 빌드 및 실행

<kbd>F5</kbd> 키를 누릅니다. .code 18 LTS은 다음과 같이 동작합니다.

1. 프로젝트 폴더의 모든 `.java` 파일을 `javac -encoding UTF-8`로 컴파일합니다.
2. `main` 메서드가 있는 클래스를 찾습니다. 여러 클래스에 있으면 열려 있는 파일이 사용됩니다.
3. 그 클래스를 `Main-Class`로 하는 `<Name>.jar`를 만듭니다. `src\main\resources`의 파일은 jar에 추가됩니다.

컴파일러 오류는 파일과 줄과 함께 **오류 목록**에 표시됩니다. 런타임 예외는 스택 추적의 줄로 연결됩니다.

Debug 구성은 `-g`로 컴파일하여 스택 추적에 지역 변수 이름과 줄 번호를 유지합니다.

`javax.swing` 또는 `java.awt`를 사용하는 프로그램은 창 애플리케이션으로 실행됩니다.

> **참고** Maven과 Gradle 빌드는 실행되지 않습니다. JDK 외부의 라이브러리는 클래스 경로에 추가되지 않으므로 Java 클래스 라이브러리만 사용하거나 라이브러리 소스를 프로젝트에 복사하세요.

## 다른 컴퓨터에서 실행

컨테이너를 실행하는 컴퓨터에 **Java 런타임**이 필요합니다. 처음 필요할 때 Redistributable이 Eclipse Temurin JRE 설치를 제안합니다.

## 자세한 정보

* [Java 배우기(dev.java)](https://dev.java/learn/)
* [Java SE API 설명서](https://docs.oracle.com/en/java/javase/)
* [Swing 자습서](https://docs.oracle.com/javase/tutorial/uiswing/)
* [Eclipse Temurin](https://adoptium.net/temurin/)

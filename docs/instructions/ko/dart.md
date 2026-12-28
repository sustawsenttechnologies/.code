# Dart SDK

Dart는 클라이언트 앱에 최적화된 Google의 언어로, Flutter에서도 사용됩니다. Dart SDK는 명령줄 프로그램을 독립 실행형 네이티브 실행 파일로 컴파일합니다.

| | |
|---|---|
| 버전 | {{version}} |
| 위치 | `{{path}}` |

## 설치

이 페이지 위쪽의 **설치**를 선택하거나 **도구 > 언어 및 도구**에서 **Dart SDK**를 선택합니다. .code 18 LTS은 Windows x64용 최신 안정 SDK(약 215MB)를 다운로드하여 위 폴더에 압축을 풉니다.

`PATH`에 있는 `dart.exe`는 검색되어 그대로 사용됩니다.

## 프로젝트 만들기

[Dart 콘솔 앱을 만듭니다](code18:new/dart-console). 템플릿 내용:

```
pubspec.yaml
bin\main.dart
.gitignore
```

pub.dev의 패키지는 `pubspec.yaml`의 `dependencies`에 추가합니다.

## 빌드 및 실행

<kbd>F5</kbd> 키를 누릅니다. .code 18 LTS은 다음과 같이 동작합니다.

1. 폴더에 `pubspec.yaml`이 있으면 `dart pub get`을 실행합니다.
2. 진입 파일을 `dart compile exe`로 네이티브 실행 파일로 컴파일합니다.

진입 파일은 `main` 함수가 있으면 열려 있는 파일이고, 그렇지 않으면 `bin\<name>.dart`, `bin\main.dart`, `main.dart`입니다. `<name>`은 `pubspec.yaml`의 `name`입니다.

컴파일러 오류는 **오류 목록**에 표시됩니다. 처리되지 않은 런타임 예외는 스택 추적의 줄로 연결됩니다.

## 다른 컴퓨터에서 실행

프로그램은 Dart 런타임이 포함된 네이티브 실행 파일입니다. 다른 컴퓨터에는 Redistributable만 있으면 됩니다.

## 자세한 정보

* [Dart 설명서](https://dart.dev/guides)
* [언어 둘러보기](https://dart.dev/language)
* [명령줄 앱](https://dart.dev/tutorials/server/cmdline)
* [pub.dev](https://pub.dev)

# Swift

Swift는 Apple의 범용 언어로, swift.org에서 오픈 소스로 개발됩니다. Windows용 툴체인에는 컴파일러, Swift Package Manager, Foundation이 포함되며 프로그램을 네이티브 실행 파일로 컴파일합니다.

| | |
|---|---|
| 버전 | {{version}} |
| 위치 | `{{path}}` |

## 설치

이 페이지 위쪽의 **설치**를 선택하거나 **도구 > 언어 및 도구**에서 **Swift**를 선택합니다. .code 18 LTS은 swift.org에서 최신 릴리스(약 2GB)를 다운로드하고, 그 설치 관리자를 사용자 계정용으로 `%LocalAppData%\Programs\Swift`에 실행합니다. 설치 후 Swift는 약 5GB를 사용합니다.

Swift는 Microsoft 링커로 프로그램을 링크하므로 **MSVC Build Tools**와 Windows SDK가 필요합니다. 없으면 .code 18 LTS이 먼저 설치합니다.

이미 설치된 Swift(swift.org, winget 또는 Swift 설치 관리자로 설치한 것)는 검색되어 그대로 사용됩니다.

## 프로젝트 만들기

템플릿은 두 가지입니다.

* [콘솔 앱](code18:new/swift-console): `swiftc`로 컴파일되는 단일 `main.swift`.
* [Swift 패키지](code18:new/swift-package): Swift Package Manager로 빌드되는 패키지.

```
Package.swift
Sources\<이름>\main.swift
.gitignore
```

패키지는 `Package.swift`의 `dependencies`에 추가합니다. 다음 빌드 때 Swift Package Manager가 다운로드합니다.

## 빌드 및 실행

<kbd>F5</kbd> 키를 누릅니다. .code 18 LTS은 다음과 같이 동작합니다.

1. 폴더에 `Package.swift`가 있으면 `swift build`를 실행하고 그 안에 지정된 실행 파일 제품을 사용합니다.
2. 그렇지 않으면 폴더의 모든 `.swift` 파일을 `swiftc`로 하나의 프로그램으로 컴파일합니다. 프로그램은 `main.swift` 또는 `@main`이 붙은 형식에서 시작합니다.
3. 프로그램이 사용하는 Swift 런타임 라이브러리(`swiftCore.dll`, `Foundation.dll` 등)를 컨테이너에 추가합니다.

Release 빌드는 최적화됩니다(`-O`). Debug 빌드는 디버그 정보를 유지하므로 충돌 시 파일과 줄을 알 수 있습니다.

컴파일러 오류는 **오류 목록**에 표시됩니다. 범위를 벗어난 인덱스 같은 런타임 치명적 오류는 원인이 된 줄로 연결됩니다.

## 다른 컴퓨터에서 실행

컨테이너에 Swift 런타임이 포함되므로 다른 컴퓨터에는 Redistributable만 있으면 됩니다. Foundation을 가져오는 프로그램은 Foundation에 유니코드 데이터가 포함되어 있어 크기가 더 큽니다.

## 자세한 정보

* [Swift 설명서](https://www.swift.org/documentation/)
* [The Swift Programming Language](https://docs.swift.org/swift-book/)
* [Swift Package Manager](https://www.swift.org/documentation/package-manager/)
* [Swift Package Index](https://swiftpackageindex.com)

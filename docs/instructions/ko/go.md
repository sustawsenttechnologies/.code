# Go

Go는 간단한 구문, 빠른 빌드, 풍부한 표준 라이브러리를 갖춘 Google의 컴파일 언어입니다. Go 프로그램은 하나의 네이티브 실행 파일로 컴파일됩니다.

| | |
|---|---|
| 버전 | {{version}} |
| 위치 | `{{path}}` |

## 설치

이 페이지 위쪽의 **설치**를 선택하거나 **도구 > 언어 및 도구**에서 **Go**를 선택합니다. .code 18 LTS은 go.dev에서 공식 Windows x64 아카이브(약 80MB)를 다운로드하여 위 폴더에 압축을 풉니다. 시스템의 나머지 부분에 대한 `GOROOT`와 `PATH`는 변경하지 않습니다.

`C:\Program Files\Go` 또는 `PATH`에 있는 Go는 검색되어 그대로 사용됩니다.

## 프로젝트 만들기

[Go 모듈을 만듭니다](code18:new/go-console). 템플릿 내용:

```
go.mod
main.go
.gitignore
```

`go.mod`의 모듈 이름이 프로그램 이름이 됩니다. 종속성은 `import` 줄과 `go.mod`의 `require` 줄로 추가하거나, 프로젝트 폴더의 터미널에서 `go get`을 실행합니다.

## 빌드 및 실행

<kbd>F5</kbd> 키를 누릅니다. .code 18 LTS은 `CGO_ENABLED=0`으로 다음 명령을 실행합니다.

```
go build -trimpath -ldflags="-s -w" -o <name>.exe .
```

출력은 `bin\Release`에 생성됩니다(이 출력 형식을 선택한 경우 `<name>.code18`로 묶입니다).

* `-trimpath`는 로컬 폴더 이름을 프로그램에서 제거합니다.
* `-ldflags="-s -w"`는 Release 빌드에서 기호 테이블을 생략합니다. Debug 구성에서는 유지됩니다.
* `go.mod`에 나열된 모듈은 첫 빌드 때 다운로드됩니다.

컴파일러 오류는 파일, 줄, 열과 함께 **오류 목록**에 표시됩니다. 런타임 패닉은 실패한 호출의 파일과 줄을 보여 줍니다.

`go.mod`가 없는 단일 `.go` 파일은 `go build <file>`로 빌드됩니다.

## 다른 컴퓨터에서 실행

Go 프로그램은 네이티브 실행 파일입니다. 다른 컴퓨터에는 Redistributable만 있으면 됩니다.

## 문제 해결

**go: cannot find main module.**
상위 폴더가 아니라 `go.mod`가 있는 폴더를 여세요.

**cgo를 사용하는 패키지가 빌드되지 않습니다.**
프로그램에 C 컴파일러나 C 런타임 DLL이 필요하지 않도록 cgo가 꺼져 있습니다. 순수 Go 패키지를 사용하세요.

## 자세한 정보

* [A Tour of Go](https://go.dev/tour/)
* [Go 설명서](https://go.dev/doc/)
* [Effective Go](https://go.dev/doc/effective_go)
* [표준 라이브러리](https://pkg.go.dev/std)

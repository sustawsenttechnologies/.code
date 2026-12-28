# Bun

Bun은 JavaScript 및 TypeScript 런타임, 패키지 관리자, 번들러를 하나의 실행 파일에 담은 도구입니다. TypeScript를 직접 실행하며 빠르게 시작합니다.

| | |
|---|---|
| 버전 | {{version}} |
| 위치 | `{{path}}` |

## 설치

이 페이지 위쪽의 **설치**를 선택하거나 **도구 > 언어 및 도구**에서 **Bun**을 선택합니다. .code 18 LTS은 GitHub에서 Windows x64용 최신 릴리스(약 45MB)를 다운로드하고 게시된 SHA-256 체크섬으로 확인합니다.

## 프로젝트 만들기

[Bun 앱을 만듭니다](code18:new/bun-app). 템플릿 내용:

```
package.json
bunfig.toml
index.ts
.gitignore
```

`bunfig.toml`은 폴더를 Bun 프로젝트로 표시합니다. 이 파일이 없으면 `package.json`이 있는 폴더는 [Node.js](code18:topic/node) 프로젝트로 빌드됩니다.

## 빌드 및 실행

<kbd>F5</kbd> 키를 누릅니다. `bunfig.toml`, `bun.lock`, `bun.lockb` 중 하나가 있는 폴더는 Bun 프로젝트로 빌드됩니다. .code 18 LTS은 다음과 같이 동작합니다.

1. `bun build <entry> --target=bun`을 실행하여 구문 오류와 가져오기 오류를 보고합니다. 번들은 버려집니다.
2. 프로젝트 파일을 컨테이너에 복사합니다.
3. `package.json`에 프로덕션 종속성이 있으면 `bun install --production`으로 설치합니다.

진입 파일은 열려 있는 파일, `package.json`의 `module` 또는 `main` 필드, 또는 `index.ts`입니다. 프로그램은 `bun run <entry>`로 실행됩니다.

## 다른 컴퓨터에서 실행

컨테이너를 실행하는 컴퓨터에 **Bun**이 필요합니다. 처음 필요할 때 Redistributable이 설치를 제안합니다.

## 자세한 정보

* [Bun 설명서](https://bun.sh/docs)
* [Bun API](https://bun.sh/docs/runtime/bun-apis)
* [bunfig.toml](https://bun.sh/docs/runtime/bunfig)

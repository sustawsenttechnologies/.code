# Deno

Deno는 형식 검사, 서식 지정, 테스트가 기본 제공되는 JavaScript 및 TypeScript 런타임입니다. 별도의 컴파일 단계 없이 TypeScript를 직접 실행합니다.

| | |
|---|---|
| 버전 | {{version}} |
| 위치 | `{{path}}` |

## 설치

이 페이지 위쪽의 **설치**를 선택하거나 **도구 > 언어 및 도구**에서 **Deno**를 선택합니다. .code 18 LTS은 GitHub에서 Windows x64용 최신 릴리스(약 45MB)를 다운로드하고 게시된 SHA-256 체크섬으로 확인합니다.

## 프로젝트 만들기

[Deno 앱을 만듭니다](code18:new/deno-app). 템플릿에는 `deno.json`과, `prompt()`로 이름을 묻고 답을 출력하는 `main.ts`가 들어 있습니다.

JSR이나 npm의 패키지는 지정자를 붙여 가져옵니다. 예:

```ts
import { assertEquals } from "jsr:@std/assert";
```

## 빌드 및 실행

<kbd>F5</kbd> 키를 누릅니다. `deno.json` 또는 `deno.jsonc`가 있는 폴더는 Deno 프로젝트로 빌드됩니다. .code 18 LTS은 다음과 같이 동작합니다.

1. 진입 파일에 `deno check`를 실행하여 형식 오류를 보고합니다.
2. 프로젝트 파일을 컨테이너에 복사합니다.

진입 파일은 열려 있는 파일이거나 `main.ts`, `mod.ts`, `src\main.ts`, `main.js` 중 처음 발견된 파일입니다.

형식 오류는 코드와 위치와 함께 **오류 목록**에 표시됩니다.

> **중요** 프로그램은 `deno run -A`로 실행되어 모든 권한(파일, 네트워크, 환경, 하위 프로세스)을 받습니다. 신뢰할 수 있는 출처의 컨테이너만 실행하세요.

## 다른 컴퓨터에서 실행

컨테이너를 실행하는 컴퓨터에 **Deno**가 필요합니다. 처음 필요할 때 Redistributable이 설치를 제안합니다. 원격 가져오기는 처음 실행할 때 다운로드되어 캐시됩니다.

## 자세한 정보

* [Deno 설명서](https://docs.deno.com)
* [Deno 표준 라이브러리(JSR)](https://jsr.io/@std)
* [권한](https://docs.deno.com/runtime/fundamentals/security/)

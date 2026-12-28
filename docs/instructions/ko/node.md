# Node.js

Node.js는 브라우저 밖에서 JavaScript를 실행합니다. .code 18 LTS은 이를 사용해 JavaScript 프로그램을 검사하고 실행하며, `npm`을 실행하고, TypeScript 프로그램의 런타임으로도 사용합니다.

| | |
|---|---|
| 버전 | {{version}} |
| 위치 | `{{path}}` |

## 설치

이 페이지 위쪽의 **설치**를 선택하거나 **도구 > 언어 및 도구**에서 **Node.js**를 선택합니다. .code 18 LTS은 nodejs.org에서 Windows x64용 현재 LTS 릴리스(약 34MB)를 다운로드하여 위 폴더에 압축을 풉니다. `npm`도 포함됩니다.

`PATH`에 있는 Node.js는 검색되어 그대로 사용됩니다.

## 프로젝트 만들기

[Node.js 앱을 만듭니다](code18:new/node-console). 템플릿 내용:

```
package.json
index.js
.gitignore
```

`index.js`는 `node:readline/promises`로 이름을 묻고 답을 출력합니다.

## 빌드 및 실행

<kbd>F5</kbd> 키를 누릅니다. `package.json`이 있는 폴더에서 .code 18 LTS은 다음과 같이 동작합니다.

1. `package.json`에 `build` 스크립트가 있으면 `npm install`과 `npm run build`를 실행합니다.
2. 모든 `.js`, `.mjs`, `.cjs` 파일의 구문을 `node --check`로 검사합니다.
3. 프로젝트 파일을 컨테이너에 복사합니다. `node_modules`는 제외되고 `dist`, `build`, `out` 폴더는 유지됩니다.
4. 프로덕션 종속성만 포함되도록 `npm install --omit=dev`를 실행합니다.

프로그램은 `package.json`의 `main` 필드 또는 `index.js`에서 시작합니다.

구문 오류는 **오류 목록**에 표시됩니다. 처리되지 않은 런타임 예외는 스택 추적의 파일과 줄로 연결됩니다.

> **참고** `bunfig.toml` 또는 `bun.lock`이 있는 폴더는 [Bun](code18:topic/bun) 프로젝트로, `deno.json`이 있는 폴더는 [Deno](code18:topic/deno) 프로젝트로 빌드됩니다.

## 다른 컴퓨터에서 실행

컨테이너를 실행하는 컴퓨터에 **Node.js**가 필요합니다. 처음 필요할 때 Redistributable이 설치를 제안합니다.

## 문제 해결

**npm install이 네트워크 오류로 실패합니다.**
npm은 registry.npmjs.org에서 패키지를 다운로드합니다. 연결과 프록시 설정을 확인한 다음 다시 빌드하세요.

**Cannot find module.**
패키지를 `devDependencies`가 아닌 `package.json`의 `dependencies`에 추가하세요. 개발 종속성은 컨테이너에 포함되지 않습니다.

## 자세한 정보

* [Node.js 설명서](https://nodejs.org/docs/latest/api/)
* [Node.js 배우기](https://nodejs.org/learn)
* [npm 설명서](https://docs.npmjs.com)
* [JavaScript 참조(MDN)](https://developer.mozilla.org/docs/Web/JavaScript)

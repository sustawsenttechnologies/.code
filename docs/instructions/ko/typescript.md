# TypeScript

TypeScript는 JavaScript에 정적 형식을 추가합니다. .code 18 LTS은 네이티브 TypeScript 컴파일러로 TypeScript를 JavaScript로 컴파일하고 결과를 Node.js로 실행합니다.

| | |
|---|---|
| 버전 | {{version}} |
| 위치 | `{{path}}` |

## 설치

이 페이지 위쪽의 **설치**를 선택하거나 **도구 > 언어 및 도구**에서 **TypeScript**를 선택합니다. .code 18 LTS은 npm에서 컴파일러의 네이티브 Windows 빌드(약 12MB)를 다운로드하고, 프로그램 실행을 위해 [Node.js](code18:topic/node)도 설치합니다.

## 프로젝트 만들기

[TypeScript 앱을 만듭니다](code18:new/typescript-console). 템플릿 내용:

```
tsconfig.json
src\main.ts
.gitignore
```

`tsconfig.json`은 `strict` 모드를 켜고 ES2022를 대상으로 하며 Node.js 모듈 확인을 사용합니다. `rootDir`은 `src`로 설정되어 있습니다.

## 빌드 및 실행

<kbd>F5</kbd> 키를 누릅니다.

* **`tsconfig.json`이 있으면** .code 18 LTS은 `tsc -p tsconfig.json`을 실행하고 JavaScript를 컨테이너에 씁니다. 프로그램은 `src\main.ts`, `src\index.ts`, `main.ts`, `index.ts` 또는 열려 있는 파일에서 시작합니다.
* **`tsconfig.json`이 없으면** 열려 있는 파일이 `--strict --target es2022 --module nodenext`로 컴파일됩니다.

형식 오류는 `TS2322`와 같은 코드와 함께 **오류 목록**에 표시되며 빌드가 중지됩니다.

> **참고** 폴더에 `package.json`도 있으면 [Node.js](code18:topic/node) 프로젝트로 빌드됩니다. `tsc`를 실행하는 `build` 스크립트를 추가하고 `main`을 컴파일된 파일로 설정하세요.

## 다른 컴퓨터에서 실행

컨테이너에는 JavaScript가 들어 있으며 실행하는 컴퓨터에 **Node.js**가 필요합니다. 처음 필요할 때 Redistributable이 설치를 제안합니다.

## 문제 해결

**Cannot find name 'process' or 'require'.**
`package.json`이 있는 프로젝트에 Node.js 형식 정의를 설치하거나(`npm install --save-dev @types/node`) `node:` 모듈을 `import`로 사용하세요.

**TS5110: Option 'module' must be set to 'NodeNext'.**
`tsconfig.json`에서 `module`과 `moduleResolution`을 모두 `nodenext`로 설정하세요.

## 자세한 정보

* [TypeScript 핸드북](https://www.typescriptlang.org/docs/handbook/intro.html)
* [tsconfig 참조](https://www.typescriptlang.org/tsconfig/)
* [Node.js에서 TypeScript 사용](https://nodejs.org/learn/typescript/introduction)

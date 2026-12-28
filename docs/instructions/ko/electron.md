# Electron

Electron은 HTML, CSS, JavaScript로 데스크톱 애플리케이션을 만듭니다. 각 애플리케이션은 Node.js 주 프로세스와 하나 이상의 Chromium 창으로 실행됩니다.

| | |
|---|---|
| 버전 | {{version}} |
| 위치 | `{{path}}` |

## 설치

이 페이지 위쪽의 **설치**를 선택하거나 **도구 > 언어 및 도구**에서 **Electron**을 선택합니다. .code 18 LTS은 GitHub에서 Windows x64용 최신 안정 Electron(약 115MB)을 다운로드합니다. 프로젝트를 빌드하려면 `npm`용 [Node.js](code18:topic/node)도 필요하므로 함께 선택하세요.

프로젝트는 Electron 사본을 따로 다운로드하지 않습니다. 빌드하는 동안 .code 18 LTS은 `ELECTRON_SKIP_BINARY_DOWNLOAD=1`을 설정하며, 프로그램은 여기에 설치된 Electron으로 실행됩니다.

## 프로젝트 만들기

[Electron 앱을 만듭니다](code18:new/electron-app). 템플릿 내용:

| 파일 | 용도 |
|---|---|
| `package.json` | 이름, 버전, `"main": "main.js"`. `devDependencies`에 `electron`을 나열합니다. |
| `main.js` | 주 프로세스. 창을 만들고 마지막 창이 닫히면 종료합니다. |
| `preload.js` | `contextBridge`로 Electron, Chromium, Node.js 버전 번호를 페이지에 전달합니다. |
| `index.html`, `styles.css`, `renderer.js` | 창에 표시되는 페이지. |

창은 Electron 기본값을 유지합니다. 컨텍스트 격리는 켜져 있고 Node.js 통합은 꺼져 있으며, `index.html`은 Content Security Policy를 설정합니다. 이 설정을 유지하세요. 페이지는 `preload.js`가 노출하는 함수를 통해서만 Node.js에 접근해야 합니다.

## 빌드 및 실행

<kbd>F5</kbd> 키를 누릅니다. `package.json`의 `dependencies` 또는 `devDependencies`에 `electron`이 나열된 폴더는 Electron 프로젝트로 빌드됩니다. .code 18 LTS은 다음과 같이 동작합니다.

1. `package.json`에 `build` 스크립트가 있으면 `npm run build`를 실행합니다.
2. 모든 JavaScript 파일의 구문을 `node --check`로 검사합니다.
3. `node_modules`를 제외하고 프로젝트를 컨테이너에 복사합니다.
4. `npm install --omit=dev`로 프로덕션 종속성을 설치합니다.

애플리케이션은 자체 창을 엽니다. 주 프로세스에서 `console.log`로 쓴 메시지는 **출력** 창에 표시됩니다. 페이지의 메시지를 보려면 주 프로세스에서 개발자 도구를 엽니다.

```js
window.webContents.openDevTools();
```

## 다른 컴퓨터에서 실행

컨테이너를 실행하는 컴퓨터에 **Electron**이 필요합니다. 처음 필요할 때 Redistributable이 설치를 제안하며, 그 컴퓨터의 모든 Electron 프로그램이 같은 사본을 공유합니다. 그래서 각 프로그램은 작게 유지되며, 템플릿은 몇 킬로바이트 크기의 컨테이너가 됩니다.

## 문제 해결

**창이 비어 있습니다.**
`window.loadFile(...)`의 경로를 확인하세요. 경로는 `package.json`이 있는 폴더를 기준으로 합니다.

**페이지에서 require is not defined가 발생합니다.**
컨텍스트 격리에서 예상되는 동작입니다. Node.js 코드를 `main.js` 또는 `preload.js`로 옮기고 `contextBridge`를 통해 호출하세요.

## 자세한 정보

* [Electron 설명서](https://www.electronjs.org/docs/latest/)
* [프로세스 모델](https://www.electronjs.org/docs/latest/tutorial/process-model)
* [보안 검사 목록](https://www.electronjs.org/docs/latest/tutorial/security)
* [Electron API](https://www.electronjs.org/docs/latest/api/app)

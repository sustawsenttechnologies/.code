# .code 18 Build Tools

.code 18 Build Tools는 편집기 없이 .code 18 프로젝트를 빌드하고 실행합니다. `dotcode` 컴파일러와 설치된 모든 언어가 준비된 명령줄 두 개가 들어 있습니다. Build Tools는 모든 사용자용으로 `C:\Program Files\.code 18 Build Tools`에 설치됩니다.

| | |
|---|---|
| 버전 | {{version}} |
| 위치 | `{{path}}` |

## 설치 및 업데이트

이 페이지 위쪽의 **설치**를 선택하거나 **도구 > 언어 및 도구**에서 **.code 18 Build Tools**를 선택합니다. Setup의 **언어 및 도구** 페이지에서도 선택할 수 있습니다.

새 빌드가 게시되면 **언어 및 도구**에 설치된 버전 옆에 표시됩니다. 명령줄에서는 다음과 같습니다.

```
dotcode buildtools status
dotcode buildtools update
```

여러 버전을 나란히 설치해 둘 수 있습니다. `dotcode buildtools use <버전>`으로 전환합니다.

## 시작 메뉴

시작 메뉴의 **.code 18 Build Tools** 폴더에는 바로 가기가 두 개 있습니다.

| 바로 가기 | 여는 항목 |
|---|---|
| **.code 18 Build Tools Command Prompt** | 설치된 모든 언어가 `PATH`에 있는 명령 프롬프트. |
| **.code 18 Build Tools PowerShell** | 설치된 모든 언어가 `PATH`에 있는 PowerShell. |

## 자주 쓰는 명령

| 명령 | 하는 일 |
|---|---|
| `help` | 모든 명령을 나열합니다. `help <명령>`은 옵션과 예제를 보여 줍니다. |
| `new <템플릿> <이름>` | 템플릿으로 프로젝트를 만듭니다. |
| `build` | 현재 폴더의 프로젝트를 빌드합니다. `build --code`는 `.code` 파일로도 묶습니다. |
| `build --all` | 폴더와 하위 폴더의 모든 프로젝트를 여러 개씩 동시에 빌드합니다. `--changed`는 바뀌지 않은 프로젝트를 건너뜁니다. |
| `run <프로그램>` | `.code` 또는 `.code18` 프로그램을 이 창에서 실행합니다. |
| `watch --run` | 파일이 바뀔 때마다 프로젝트를 다시 빌드하고 실행합니다. |
| `doctor` | Build Tools, 각 언어, `PATH`, Windows 설정을 확인하고 고칠 점을 알려 줍니다. |
| `versions` | 설치된 모든 언어와 버전을 보여 줍니다. |
| `toolchains update` | .code 18이 설치한 언어를 업데이트합니다. `--check`는 새로운 버전만 보여 줍니다. |
| `config export` | 설치된 언어를 `.dotcodeconfig`에 저장합니다. `config install`은 이 파일로 다른 컴퓨터를 준비합니다. |
| `binary <file>` | EXE나 DLL의 내용과 없는 DLL을 보여 줍니다. |

## Build Tools 제거

Windows 설정의 **앱 및 기능**에서 **.code 18 Build Tools**를 제거하거나 `dotcode buildtools uninstall`을 입력합니다. .code 18이 설치한 언어는 남습니다.

시작 메뉴에 Build Tools의 바로 가기가 없으면 .code 18 Setup에서 **복구**를 실행하세요.

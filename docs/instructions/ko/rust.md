# Rust

Rust는 가비지 컬렉터 없이 빠른 네이티브 코드를 만드는 시스템 프로그래밍 언어입니다. .code 18 LTS은 rustup으로 안정 툴체인을 설치하고 Cargo로 프로젝트를 빌드합니다.

| | |
|---|---|
| 버전 | {{version}} |
| 위치 | `{{path}}` |

## 설치

이 페이지 위쪽의 **설치**를 선택하거나 **도구 > 언어 및 도구**에서 **Rust**를 선택합니다. .code 18 LTS은 공식 `rustup-init.exe`를 실행하여 안정 툴체인을 위 폴더에 설치합니다(다운로드 약 260MB). `PATH`나 사용자 프로필은 변경하지 않습니다.

* [MSVC Build Tools](code18:topic/msvc)가 설치되어 있으면 Rust는 `x86_64-pc-windows-msvc` 툴체인과 Microsoft 링커를 사용합니다.
* 그렇지 않으면 다른 것이 필요 없는 독립형 `x86_64-pc-windows-gnu` 툴체인을 사용합니다.

`%USERPROFILE%\.cargo`에 있는 Rust는 검색되어 그대로 사용됩니다.

## 프로젝트 만들기

[Rust 프로그램을 만듭니다](code18:new/rust-console). 템플릿 내용:

```
Cargo.toml
src\main.rs
.gitignore
```

`Cargo.toml`은 2024 에디션을 사용합니다. 종속성은 `[dependencies]`에 추가합니다.

```toml
[dependencies]
rand = "0.9"
```

다음 빌드 때 Cargo가 crates.io에서 다운로드합니다.

## 빌드 및 실행

<kbd>F5</kbd> 키를 누릅니다. .code 18 LTS은 다음 명령을 실행합니다.

```
cargo build --release --message-format=short
```

그리고 `target\release\<name>.exe`를 옆에 있는 DLL과 함께 `bin\Release`에 복사합니다(이 출력 형식을 선택한 경우 `<name>.code18`로 묶입니다). 프로그램 이름은 `Cargo.toml`의 `[[bin]] name` 또는 `[package] name`에서 정해집니다.

컴파일러 오류는 `E0308`과 같은 코드와 함께 **오류 목록**에 표시됩니다. Debug 구성은 `--release` 없이 `cargo build`를 실행합니다.

`Cargo.toml`이 없는 단일 `.rs` 파일은 `rustc`로 직접 컴파일됩니다.

### Windows 애플리케이션

GUI 크레이트 등을 사용하여 콘솔 창이 없는 프로그램을 빌드하려면 `src\main.rs` 맨 위에 다음 줄을 추가합니다.

```rust
#![windows_subsystem = "windows"]
```

.code 18 LTS은 이를 감지하고 프로그램을 창 애플리케이션으로 실행합니다.

## 다른 컴퓨터에서 실행

Rust 프로그램은 네이티브 실행 파일입니다. 다른 컴퓨터에는 Redistributable만 있으면 됩니다.

## 문제 해결

**error: linker `link.exe` not found.**
MSVC 툴체인이 선택되었지만 Build Tools가 제거되었습니다. **도구 > 언어 및 도구**에서 Rust를 다시 설치하여 GNU 툴체인으로 전환하거나 MSVC Build Tools를 설치하세요.

**첫 빌드가 오래 걸립니다.**
Cargo는 모든 종속성을 한 번만 컴파일합니다. 이후 빌드는 `target` 폴더의 결과를 재사용합니다.

**프로그램이 패닉했습니다.**
**오류 목록**에 패닉 메시지의 파일과 줄이 표시됩니다. 두 번 클릭하면 해당 코드로 이동합니다. 원인을 찾는 동안에는 Debug 구성으로 빌드하여 오버플로 검사와 디버그 어설션을 켜 두세요.

## 자세한 정보

* [The Rust Programming Language](https://doc.rust-lang.org/book/)
* [Rust by Example](https://doc.rust-lang.org/rust-by-example/)
* [The Cargo Book](https://doc.rust-lang.org/cargo/)
* [표준 라이브러리](https://doc.rust-lang.org/std/)
* [crates.io](https://crates.io)

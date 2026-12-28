# PHP

PHP는 웹 개발로 잘 알려진 스크립팅 언어입니다. 명령줄 프로그램도 실행할 수 있으며, .code 18 LTS은 이 방식으로 사용합니다.

| | |
|---|---|
| 버전 | {{version}} |
| 위치 | `{{path}}` |

## 설치

이 페이지 위쪽의 **설치**를 선택하거나 **도구 > 언어 및 도구**에서 **PHP**를 선택합니다. .code 18 LTS은 windows.php.net에서 현재 x64 빌드(약 32MB)를 다운로드하여 위 폴더에 압축을 풉니다.

`PATH`에 있는 `php.exe`는 검색되어 그대로 사용됩니다.

## 프로젝트 만들기

[PHP 스크립트를 만듭니다](code18:new/php-script). 템플릿에는 `fgets(STDIN)`으로 표준 입력에서 한 줄을 읽고 답을 출력하는 `index.php`가 들어 있습니다.

## 빌드 및 실행

<kbd>F5</kbd> 키를 누릅니다. .code 18 LTS은 다음과 같이 동작합니다.

1. 프로젝트의 모든 `.php` 파일 구문을 `php -l`로 검사합니다.
2. 프로젝트 파일을 컨테이너에 복사합니다.

프로그램은 열려 있는 파일 또는 `index.php`, `main.php`에서 시작하며 `php <entry>`로 실행됩니다.

구문 분석 오류는 **오류 목록**에 표시됩니다. 런타임 경고와 처리되지 않은 예외는 PHP가 보고하는 파일과 줄로 연결됩니다.

### 확장

Windows용 PHP 빌드에는 `mbstring`, `openssl`, `curl`, `pdo_sqlite` 같은 확장이 `ext` 폴더의 DLL로 포함되어 있습니다. 켜려면 PHP 폴더에서 `php.ini-development`를 `php.ini`로 복사하고 `extension=` 줄 앞의 `;`를 제거합니다.

```ini
extension_dir = "ext"
extension=mbstring
```

프로그램을 실행하는 컴퓨터에도 같은 `php.ini` 설정이 필요합니다.

## 다른 컴퓨터에서 실행

컨테이너를 실행하는 컴퓨터에 **PHP**가 필요합니다. 처음 필요할 때 Redistributable이 설치를 제안합니다.

## 자세한 정보

* [PHP 매뉴얼](https://www.php.net/manual/ko/)
* [명령줄에서 PHP 사용](https://www.php.net/manual/ko/features.commandline.php)
* [Composer](https://getcomposer.org/doc/)

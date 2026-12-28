# Ruby

Ruby는 단순하고 읽기 쉬운 코드에 중점을 둔 동적 언어입니다. .code 18 LTS은 RubyInstaller에서 Windows용 Ruby를 설치합니다.

| | |
|---|---|
| 버전 | {{version}} |
| 위치 | `{{path}}` |

## 설치

이 페이지 위쪽의 **설치**를 선택하거나 **도구 > 언어 및 도구**에서 **Ruby**를 선택합니다. .code 18 LTS은 Devkit이 없는 Windows x64용 현재 RubyInstaller(약 20MB)를 다운로드하여 현재 사용자용으로 위 폴더에 자동 실행합니다.

`PATH`에 있는 Ruby는 검색되어 그대로 사용됩니다.

## 프로젝트 만들기

[Ruby 스크립트를 만듭니다](code18:new/ruby-script). 템플릿에는 `gets`로 한 줄을 읽고 답을 출력하는 `main.rb`가 들어 있습니다.

## 빌드 및 실행

<kbd>F5</kbd> 키를 누릅니다. .code 18 LTS은 다음과 같이 동작합니다.

1. 프로젝트의 모든 `.rb` 파일을 `ruby -wc`로 검사하여 구문 오류와 경고를 보고합니다.
2. 프로젝트 파일을 컨테이너에 복사합니다.

프로그램은 열려 있는 파일 또는 `main.rb`, `app.rb`에서 시작합니다.

구문 오류는 **오류 목록**에 표시됩니다. 런타임 예외는 백트레이스의 파일과 줄로 연결됩니다.

### Gem

Gem은 컨테이너에 포함되지 않습니다. `gem install`로 설치한 gem은 런타임에 Ruby 설치에서 불러오므로, 프로그램을 실행하는 컴퓨터에도 같은 gem이 있어야 합니다. 네이티브 확장이 있는 gem에는 MSYS2 Devkit이 필요하며, .code 18 LTS은 이를 설치하지 않습니다.

## 다른 컴퓨터에서 실행

컨테이너를 실행하는 컴퓨터에 **Ruby**가 필요합니다. 처음 필요할 때 Redistributable이 설치를 제안합니다.

## 자세한 정보

* [Ruby 문서](https://www.ruby-lang.org/ko/documentation/)
* [20분 만에 Ruby 시작하기](https://www.ruby-lang.org/ko/documentation/quickstart/)
* [RubyInstaller](https://rubyinstaller.org)
* [RubyGems](https://rubygems.org)

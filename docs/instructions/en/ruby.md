# Ruby

Ruby is a dynamic language focused on simple, readable code. .code 18 LTS installs Ruby for Windows from RubyInstaller.

| | |
|---|---|
| Version | {{version}} |
| Location | `{{path}}` |

## Install

Select **Install** at the top of this page, or **Tools > Languages and Tools** and select **Ruby**. .code 18 LTS downloads the current RubyInstaller for Windows x64 without the Devkit (about 20 MB) and runs it silently for the current user, into the folder above.

A Ruby installation on the `PATH` is detected and used.

## Create a project

[Create a Ruby script](code18:new/ruby-script). The template contains `main.rb`, which reads a line with `gets` and prints a reply.

## Build and run

Press <kbd>F5</kbd>. .code 18 LTS:

1. Checks every `.rb` file in the project with `ruby -wc`, which reports syntax errors and warnings.
2. Copies the project files into the container.

The program starts from the file you have open, or from `main.rb` or `app.rb`.

Syntax errors appear in the Error List. An exception at run time is linked to the file and line in the backtrace.

### Gems

Gems are not packed into the container. Gems that you install with `gem install` are loaded from the Ruby installation at run time, so the computer that runs the program needs the same gems. Gems with native extensions need the MSYS2 Devkit, which is not installed by .code 18 LTS.

## Run on other computers

The container needs **Ruby** on the computer that runs it. The Redistributable offers to install it the first time it is needed.

## Learn more

* [Ruby documentation](https://www.ruby-lang.org/en/documentation/)
* [Ruby in Twenty Minutes](https://www.ruby-lang.org/en/documentation/quickstart/)
* [RubyInstaller](https://rubyinstaller.org)
* [RubyGems](https://rubygems.org)

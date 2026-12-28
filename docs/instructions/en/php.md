# PHP

PHP is a scripting language best known for web development. It also runs command-line programs, which is how .code 18 LTS uses it.

| | |
|---|---|
| Version | {{version}} |
| Location | `{{path}}` |

## Install

Select **Install** at the top of this page, or **Tools > Languages and Tools** and select **PHP**. .code 18 LTS downloads the current x64 build from windows.php.net (about 32 MB) and extracts it into the folder above.

A `php.exe` on the `PATH` is detected and used.

## Create a project

[Create a PHP script](code18:new/php-script). The template contains `index.php`, which reads a line from standard input with `fgets(STDIN)` and prints a reply.

## Build and run

Press <kbd>F5</kbd>. .code 18 LTS:

1. Checks the syntax of every `.php` file in the project with `php -l`.
2. Copies the project files into the container.

The program starts from the file you have open, or from `index.php` or `main.php`, and runs with `php <entry>`.

Parse errors appear in the Error List. Warnings and uncaught exceptions at run time are linked to the file and line that PHP reports.

### Extensions

The PHP build for Windows ships extensions such as `mbstring`, `openssl`, `curl` and `pdo_sqlite` as DLLs in the `ext` folder. To turn one on, copy `php.ini-development` to `php.ini` in the PHP folder and remove the `;` in front of the `extension=` line:

```ini
extension_dir = "ext"
extension=mbstring
```

The computer that runs the program needs the same `php.ini` settings.

## Run on other computers

The container needs **PHP** on the computer that runs it. The Redistributable offers to install it the first time it is needed.

## Learn more

* [PHP manual](https://www.php.net/manual/en/)
* [PHP on the command line](https://www.php.net/manual/en/features.commandline.php)
* [Composer](https://getcomposer.org/doc/)

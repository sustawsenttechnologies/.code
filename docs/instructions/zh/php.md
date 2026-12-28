# PHP

PHP 是一种以 Web 开发而闻名的脚本语言。它也可以运行命令行程序，.code 18 LTS 正是以这种方式使用它。

| | |
|---|---|
| 版本 | {{version}} |
| 位置 | `{{path}}` |

## 安装

选择本页顶部的 **安装**，或打开 **工具 > 语言和工具** 并选择 **PHP**。.code 18 LTS 会从 windows.php.net 下载当前的 x64 版本（约 32 MB）并解压到上面显示的文件夹中。

`PATH` 中的 `php.exe` 会被检测到并使用。

## 创建项目

[创建 PHP 脚本](code18:new/php-script)。模板包含 `index.php`，它使用 `fgets(STDIN)` 从标准输入读取一行并输出回复。

## 生成和运行

按 <kbd>F5</kbd>。.code 18 LTS 会：

1. 使用 `php -l` 检查项目中每个 `.php` 文件的语法。
2. 将项目文件复制到容器中。

程序从当前打开的文件，或 `index.php`、`main.php` 开始，并使用 `php <entry>` 运行。

解析错误显示在 **错误列表** 中。运行时警告和未处理的异常会链接到 PHP 报告的文件和行。

### 扩展

Windows 版 PHP 在 `ext` 文件夹中以 DLL 形式包含 `mbstring`、`openssl`、`curl`、`pdo_sqlite` 等扩展。要启用某个扩展，请在 PHP 文件夹中将 `php.ini-development` 复制为 `php.ini`，并删除 `extension=` 行前面的 `;`：

```ini
extension_dir = "ext"
extension=mbstring
```

运行程序的计算机需要相同的 `php.ini` 设置。

## 在其他计算机上运行

运行容器的计算机需要 **PHP**。首次需要时，Redistributable 会提示安装。

## 了解详细信息

* [PHP 手册](https://www.php.net/manual/zh/)
* [在命令行中使用 PHP](https://www.php.net/manual/zh/features.commandline.php)
* [Composer](https://getcomposer.org/doc/)

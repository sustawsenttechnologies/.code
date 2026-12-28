# Ruby

Ruby 是一种注重简洁、易读代码的动态语言。.code 18 LTS 从 RubyInstaller 安装适用于 Windows 的 Ruby。

| | |
|---|---|
| 版本 | {{version}} |
| 位置 | `{{path}}` |

## 安装

选择本页顶部的 **安装**，或打开 **工具 > 语言和工具** 并选择 **Ruby**。.code 18 LTS 会下载适用于 Windows x64、不含 Devkit 的当前 RubyInstaller（约 20 MB），并为当前用户以静默方式安装到上面显示的文件夹中。

`PATH` 中的 Ruby 安装会被检测到并使用。

## 创建项目

[创建 Ruby 脚本](code18:new/ruby-script)。模板包含 `main.rb`，它使用 `gets` 读取一行并输出回复。

## 生成和运行

按 <kbd>F5</kbd>。.code 18 LTS 会：

1. 使用 `ruby -wc` 检查项目中的每个 `.rb` 文件，报告语法错误和警告。
2. 将项目文件复制到容器中。

程序从当前打开的文件，或 `main.rb`、`app.rb` 开始。

语法错误显示在 **错误列表** 中。运行时异常会链接到回溯中的文件和行。

### Gem

Gem 不会包含在容器中。使用 `gem install` 安装的 gem 在运行时从 Ruby 安装中加载，因此运行程序的计算机需要有相同的 gem。带有本机扩展的 gem 需要 MSYS2 Devkit，.code 18 LTS 不会安装它。

## 在其他计算机上运行

运行容器的计算机需要 **Ruby**。首次需要时，Redistributable 会提示安装。

## 了解详细信息

* [Ruby 文档](https://www.ruby-lang.org/zh_cn/documentation/)
* [20 分钟体验 Ruby](https://www.ruby-lang.org/zh_cn/documentation/quickstart/)
* [RubyInstaller](https://rubyinstaller.org)
* [RubyGems](https://rubygems.org)

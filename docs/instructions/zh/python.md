# Python

Python 是一种拥有丰富标准库的通用语言。.code 18 LTS 有自己的 Python 编译器：它会删除注释和未使用的代码，并将项目的模块打包到可直接从文件启动的容器中。

| | |
|---|---|
| 版本 | {{version}} |
| 位置 | `{{path}}` |

## 安装

选择本页顶部的 **安装**，或打开 **工具 > 语言和工具** 并选择 **Python**。.code 18 LTS 会从 nuget.org 下载适用于 Windows x64 的官方 CPython 包（约 22 MB）并解压到上面显示的文件夹中。Python 不会注册到 Windows，`PATH` 也不会被更改。

已有的 Python 3.8 或更高版本会被检测到并使用。.code 18 LTS 按以下顺序查找：

1. 设置为 `python.exe` 完整路径的环境变量 `CODE18_PYTHON`。
2. 由 .code 18 LTS 安装的 Python。
3. 在 Windows 中注册的安装（PEP 514），包括来自 python.org 的安装。
4. `py` 启动器和 `PATH`。

## 创建项目

[创建 Python 应用](code18:new/python-console)。模板包含 `main.py`，它会询问名字并输出回复。

## 生成和运行

按 <kbd>F5</kbd>。程序从当前打开的文件，或 `__main__.py`、`main.py`、`app.py` 开始。容器以项目文件夹命名。

编译器会：

1. 从入口文件开始跟踪导入，打包属于项目文件夹的每个模块和包。
2. 删除注释、文档字符串和空行，并缩短缩进。
3. 省略从未使用过的函数和类。

语法错误会在任何代码运行之前显示在 **错误列表** 中。运行时异常会链接到回溯中的行。

Debug 配置保持行号不变，因此回溯与源代码完全对应。

### 控制编译器删除的内容

仅通过 `getattr`、`globals()`、`eval` 等方式访问的代码会被检测到，使用它们的模块会整体打包。需要更多控制时，请使用以下注释：

| 注释 | 效果 |
|---|---|
| `# c18: keep` | 写在定义函数或类的行或其上一行：即使没有任何调用也保留它。 |
| `# c18: no-shake` | 写在模块中的任意位置：保留该模块中的所有内容。 |
| `# c18: no-split` | 写在定义函数的行或其上一行：在 `.code18` 容器中，将函数保留在其模块中，而不是在首次调用时加载。 |

### pip 中的包

只有项目文件夹中的模块会被打包。使用 `pip` 安装的包（例如 `requests` 或 `numpy`）在运行时从 Python 安装中导入。运行程序的计算机需要有相同的包。

## 在其他计算机上运行

运行容器的计算机需要 **Python 3.8 或更高版本**。首次需要时，Redistributable 会提示安装 Python。

## 疑难解答

**使用 pip 安装的包出现 ModuleNotFoundError。**
该包安装到了与 .code 18 LTS 所用 Python 不同的 Python 中。请查看本页顶部的版本，然后运行 `"{{exe}}" -m pip install <package>`。

**运行时缺少某个函数。**
编译器因找不到对它的引用而将其删除。请在定义它的行上添加 `# c18: keep`。

## 了解详细信息

* [Python 教程](https://docs.python.org/zh-cn/3/tutorial/)
* [Python 标准库](https://docs.python.org/zh-cn/3/library/)
* [Python 语言参考](https://docs.python.org/zh-cn/3/reference/)
* [Python Package Index](https://pypi.org)

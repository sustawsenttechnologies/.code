# Electron

Electron создаёт настольные приложения на HTML, CSS и JavaScript. Каждое приложение запускает главный процесс Node.js и одно или несколько окон Chromium.

| | |
|---|---|
| Версия | {{version}} |
| Расположение | `{{path}}` |

## Установка

Выберите **Установить** в верхней части этой страницы или откройте **Сервис > Языки и инструменты** и выберите **Electron**. .code 18 LTS скачивает последний стабильный Electron для Windows x64 с GitHub (около 115 МБ). Для сборки проекта также нужен [Node.js](code18:topic/node) для `npm`, поэтому выберите его вместе с Electron.

Проекты не скачивают собственную копию Electron. Во время сборки .code 18 LTS задаёт `ELECTRON_SKIP_BINARY_DOWNLOAD=1`, а программы запускаются с Electron, установленным здесь.

## Создание проекта

[Создать приложение Electron](code18:new/electron-app). Шаблон содержит:

| Файл | Назначение |
|---|---|
| `package.json` | Имя, версия и `"main": "main.js"`. Указывает `electron` в `devDependencies`. |
| `main.js` | Главный процесс. Создаёт окно и завершается, когда закрывается последнее окно. |
| `preload.js` | Передаёт странице номера версий Electron, Chromium и Node.js через `contextBridge`. |
| `index.html`, `styles.css`, `renderer.js` | Страница, отображаемая в окне. |

Окно сохраняет настройки Electron по умолчанию: изоляция контекста включена, интеграция Node.js отключена, а `index.html` задаёт Content Security Policy. Сохраняйте эти настройки. Странице следует обращаться к Node.js только через функции, которые предоставляет `preload.js`.

## Сборка и запуск

Нажмите <kbd>F5</kbd>. Папка собирается как проект Electron, если `package.json` указывает `electron` в `dependencies` или `devDependencies`. .code 18 LTS:

1. Выполняет `npm run build`, если в `package.json` есть скрипт `build`.
2. Проверяет синтаксис каждого файла JavaScript через `node --check`.
3. Копирует проект в контейнер без `node_modules`.
4. Устанавливает производственные зависимости через `npm install --omit=dev`.

Приложение открывает собственное окно. Сообщения, которые главный процесс пишет через `console.log`, появляются в окне **Вывод**. Чтобы увидеть сообщения страницы, откройте инструменты разработчика из главного процесса:

```js
window.webContents.openDevTools();
```

## Запуск на других компьютерах

Контейнеру нужен **Electron** на компьютере, где он запускается. Redistributable предлагает установить его, когда он понадобится впервые, и все программы Electron на этом компьютере используют одну и ту же копию. Поэтому каждая программа остаётся маленькой: шаблон даёт контейнер размером в несколько килобайт.

## Устранение неполадок

**Окно пустое.**
Проверьте путь в `window.loadFile(...)`. Пути указываются относительно папки с `package.json`.

**require is not defined на странице.**
Так и задумано при изоляции контекста. Перенесите код Node.js в `main.js` или `preload.js` и вызывайте его через `contextBridge`.

## Дополнительные сведения

* [Документация Electron](https://www.electronjs.org/docs/latest/)
* [Модель процессов](https://www.electronjs.org/docs/latest/tutorial/process-model)
* [Контрольный список безопасности](https://www.electronjs.org/docs/latest/tutorial/security)
* [API Electron](https://www.electronjs.org/docs/latest/api/app)

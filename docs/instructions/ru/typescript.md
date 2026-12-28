# TypeScript

TypeScript добавляет в JavaScript статические типы. .code 18 LTS компилирует TypeScript в JavaScript нативным компилятором TypeScript и запускает результат в Node.js.

| | |
|---|---|
| Версия | {{version}} |
| Расположение | `{{path}}` |

## Установка

Выберите **Установить** в верхней части этой страницы или откройте **Сервис > Языки и инструменты** и выберите **TypeScript**. .code 18 LTS скачивает нативную сборку компилятора для Windows из npm (около 12 МБ) и устанавливает [Node.js](code18:topic/node) для запуска программ.

## Создание проекта

[Создать приложение TypeScript](code18:new/typescript-console). Шаблон содержит:

```
tsconfig.json
src\main.ts
.gitignore
```

`tsconfig.json` включает режим `strict`, нацелен на ES2022 и использует разрешение модулей Node.js, при этом `rootDir` равен `src`.

## Сборка и запуск

Нажмите <kbd>F5</kbd>.

* **С `tsconfig.json`** .code 18 LTS выполняет `tsc -p tsconfig.json` и записывает JavaScript в контейнер. Программа начинается с `src\main.ts`, `src\index.ts`, `main.ts` или `index.ts` либо с открытого файла.
* **Без `tsconfig.json`** открытый файл компилируется с `--strict --target es2022 --module nodenext`.

Ошибки типов отображаются в **Списке ошибок** с кодом, например `TS2322`, и останавливают сборку.

> **Примечание** Если в папке есть и `package.json`, она собирается как проект [Node.js](code18:topic/node). Добавьте скрипт `build`, который запускает `tsc`, и укажите в `main` скомпилированный файл.

## Запуск на других компьютерах

Контейнер содержит JavaScript, и на компьютере, где он запускается, нужен **Node.js**. Redistributable предлагает установить его, когда он понадобится впервые.

## Устранение неполадок

**Cannot find name 'process' or 'require'.**
Установите определения типов Node.js в проекте с `package.json` (`npm install --save-dev @types/node`) или используйте `import` с модулями `node:`.

**TS5110: Option 'module' must be set to 'NodeNext'.**
Задайте в `tsconfig.json` значение `nodenext` и для `module`, и для `moduleResolution`.

## Дополнительные сведения

* [Справочник TypeScript](https://www.typescriptlang.org/docs/handbook/intro.html)
* [Справочник по tsconfig](https://www.typescriptlang.org/tsconfig/)
* [TypeScript в Node.js](https://nodejs.org/learn/typescript/introduction)

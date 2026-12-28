# LLVM / Clang (MinGW)

llvm-mingw è una toolchain C e C++ completa per Windows basata su Clang, LLD e sulle intestazioni e librerie MinGW-w64. Non richiede componenti di Visual Studio, quindi è il modo più rapido per compilare programmi C e C++ in .code 18 LTS.

| | |
|---|---|
| Versione | {{version}} |
| Percorso | `{{path}}` |

## Installazione

Seleziona **Installa** in alto in questa pagina, oppure **Strumenti > Linguaggi e strumenti** e seleziona **LLVM / Clang (MinGW)**. .code 18 LTS scarica la versione x86-64 più recente (circa 175 MB) e la estrae nella cartella indicata sopra. Non viene installato nulla a livello di sistema.

## Creare un progetto

| Modello | Contenuto |
|---|---|
| [App console (C++)](code18:new/cpp-console) | `main.cpp` che legge una riga e scrive una risposta |
| [App desktop Windows (C++)](code18:new/cpp-win32) | `main.cpp` con `wWinMain`, una classe di finestra e un ciclo di messaggi |
| [App console (C)](code18:new/c-console) | `main.c` |

## Compilare ed eseguire

Premi <kbd>F5</kbd>. Quando gli [MSVC Build Tools](code18:topic/msvc) non sono installati, .code 18 LTS compila con Clang tutti i file `.c` e `.cpp` della cartella del progetto:

```
clang++ -std=c++20 -O2 -Wall -static <sources> -o <name>.exe
```

* I file C++ vengono compilati come C++20 e i file C come C17.
* `-static` include nel programma i runtime C e C++, così non dipende dalle DLL di MinGW.
* Un programma con `WinMain` o `wWinMain` viene collegato con `-mwindows`. `wWinMain` e `wmain` aggiungono `-municode`.
* Le librerie di Windows più comuni (`user32`, `gdi32`, `comctl32`, `comdlg32`, `shell32`, `ole32`, `advapi32`, `uuid`) vengono collegate automaticamente.
* La configurazione Debug usa `-g` invece di `-O2`.

Avvisi ed errori compaiono nell'**Elenco errori** con file, riga e colonna.

Se è installato anche MSVC, .code 18 LTS usa MSVC. Rimuovi MSVC da **Strumenti > Linguaggi e strumenti** se vuoi che sia Clang a compilare i tuoi progetti.

## Esecuzione su altri computer

Il programma è un eseguibile Windows nativo senza DLL aggiuntive. Sull'altro computer basta il Redistributable.

## Risoluzione dei problemi

**undefined reference a una funzione di Windows.**
Collega la libreria con un pragma che Clang riconosce, oppure includi l'intestazione che la dichiara. Ad esempio, `#pragma comment(lib, "winmm")` per `PlaySound`.

**fatal error: 'file.h' file not found.**
Tieni le intestazioni nella cartella del progetto e includile con un percorso relativo.

## Altre informazioni

* [Documentazione di Clang](https://clang.llvm.org/docs/)
* [llvm-mingw](https://github.com/mstorsjo/llvm-mingw)
* [MinGW-w64](https://www.mingw-w64.org)
* [Riferimento C++](https://en.cppreference.com)

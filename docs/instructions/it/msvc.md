# MSVC Build Tools

MSVC è il compilatore C e C++ di Microsoft, con linker e Windows SDK. .code 18 LTS lo usa per compilare programmi C e C++, incluse le applicazioni desktop Win32. Anche Rust usa il linker MSVC quando è installato, e [Swift](code18:topic/swift) ne ha bisogno per collegare i suoi programmi.

| | |
|---|---|
| Versione | {{version}} |
| Percorso | `{{path}}` |

## Installazione

Seleziona **Installa** in alto in questa pagina, oppure **Strumenti > Linguaggi e strumenti** e seleziona **MSVC Build Tools**. .code 18 LTS avvia il Programma di installazione di Visual Studio con il carico di lavoro **Sviluppo di applicazioni desktop con C++** e i componenti consigliati.

* Il download è di circa 2,6 GB e occupa circa 7 GB su disco.
* I Build Tools vengono installati per tutti gli utenti. Windows chiede l'autorizzazione di amministratore.
* I Build Tools sono soggetti alle condizioni di licenza di Visual Studio, che accetti nel Programma di installazione di Visual Studio.

Se è già installato Visual Studio 2017 o successivo con il carico di lavoro C++, il suo compilatore viene rilevato e usato.

> **Suggerimento** Se devi compilare solo piccoli programmi C o C++, [LLVM / Clang (MinGW)](code18:topic/llvm-mingw) è un download molto più piccolo e compila gli stessi modelli.

## Creare un progetto

| Modello | Contenuto |
|---|---|
| [App console (C++)](code18:new/cpp-console) | `main.cpp` che legge una riga e scrive una risposta |
| [App desktop Windows (C++)](code18:new/cpp-win32) | `main.cpp` con `wWinMain`, una classe di finestra e un ciclo di messaggi |
| [App console (C)](code18:new/c-console) | `main.c` |

## Compilare ed eseguire

Premi <kbd>F5</kbd>. .code 18 LTS compila tutti i file `.c` e `.cpp` della cartella del progetto e delle sue sottocartelle in un unico programma:

```
cl /nologo /utf-8 /W3 /EHsc /std:c++20 /O2 /MT <sources> /link /SUBSYSTEM:CONSOLE
```

* I file C++ vengono compilati come C++20 e i file C come C17. I file sorgente vengono letti come UTF-8.
* Il runtime C viene collegato in modo statico (`/MT`), quindi il programma non richiede Visual C++ Redistributable.
* Un programma con `WinMain` o `wWinMain` viene collegato come applicazione Windows (`/SUBSYSTEM:WINDOWS`). `wWinMain` e `wmain` definiscono anche `UNICODE` e `_UNICODE`.
* `user32`, `gdi32`, `comctl32`, `comdlg32`, `shell32`, `ole32`, `advapi32` e `uuid` vengono collegati automaticamente.
* La configurazione Debug usa `/Od /Zi`.

Gli errori del compilatore come `C2065` e quelli del linker come `LNK2019` compaiono nell'**Elenco errori**.

Quando sono installati più compilatori C e C++, .code 18 LTS usa prima MSVC, poi Clang, poi Zig.

## Esecuzione su altri computer

Il programma è un eseguibile Windows nativo con il runtime C incluso. Sull'altro computer basta il Redistributable.

## Risoluzione dei problemi

**LNK2019: unresolved external symbol.**
La funzione è dichiarata ma non definita in nessun file sorgente, oppure si trova in una libreria non collegata. Aggiungi una riga `#pragma comment(lib, "name.lib")` per le altre librerie di Windows.

**C1083: Cannot open include file.**
I file di intestazione devono trovarsi nella cartella del progetto o nel Windows SDK. Usa un percorso relativo al file sorgente in `#include "..."`.

**Il programma stampa caratteri illeggibili.**
Salva i file sorgente in UTF-8 (l'impostazione predefinita di .code 18 LTS) e chiama `SetConsoleOutputCP(CP_UTF8)` prima di stampare testo non ASCII.

## Altre informazioni

* [C++ in Visual Studio](https://learn.microsoft.com/cpp/)
* [Riferimento del linguaggio C](https://learn.microsoft.com/cpp/c-language/)
* [Programmazione desktop Win32](https://learn.microsoft.com/windows/win32/)
* [Opzioni del compilatore](https://learn.microsoft.com/cpp/build/reference/compiler-options)

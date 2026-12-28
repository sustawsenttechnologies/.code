# Zig

Zig è un linguaggio di sistema e una toolchain per uso generale. Il suo compilatore compila codice Zig e può compilare anche C e C++ per qualsiasi destinazione, perciò .code 18 LTS lo usa come terza scelta per i progetti C e C++.

| | |
|---|---|
| Versione | {{version}} |
| Percorso | `{{path}}` |

## Installazione

Seleziona **Installa** in alto in questa pagina, oppure **Strumenti > Linguaggi e strumenti** e seleziona **Zig**. .code 18 LTS scarica da ziglang.org l'ultima versione stabile per Windows x64 (circa 95 MB) e la estrae nella cartella indicata sopra.

## Creare un progetto

[Crea un eseguibile Zig](code18:new/zig-console). Il modello contiene un solo file `main.zig` che stampa un saluto con `std.debug.print`.

Zig non ha ancora raggiunto la versione 1.0 e la libreria standard cambia tra una versione e l'altra. Il modello usa solo funzioni rimaste invariate per diverse versioni.

## Compilare ed eseguire

Premi <kbd>F5</kbd>.

* **Senza `build.zig`**, .code 18 LTS compila `main.zig` (oppure `src\main.zig` o il file aperto):

  ```
  zig build-exe main.zig -O ReleaseSmall -femit-bin=<name>.exe
  ```

* **Con `build.zig`**, .code 18 LTS esegue `zig build -Doptimize=ReleaseSmall` e inserisce nel contenitore l'eseguibile installato dallo script di compilazione. Lo script deve chiamare `b.installArtifact(exe)`.

La configurazione Debug usa `-O Debug`, che mantiene i controlli di sicurezza e le informazioni di debug.

## Usare Zig per compilare C e C++

Quando non sono installati né MSVC né Clang, i progetti C e C++ vengono compilati con `zig cc` e `zig c++` per la destinazione `x86_64-windows-gnu`. Consulta [MSVC Build Tools](code18:topic/msvc) per le opzioni valide per tutte le compilazioni C e C++.

## Esecuzione su altri computer

I programmi Zig sono eseguibili nativi. Sull'altro computer basta il Redistributable.

## Risoluzione dei problemi

**zig build non ha installato un eseguibile.**
Aggiungi `b.installArtifact(exe);` alla funzione `build` in `build.zig`.

**Il codice di un tutorial meno recente non viene compilato.**
Controlla le note di rilascio della tua versione di Zig ({{version}}). I nomi nella libreria standard, come le funzioni di I/O, cambiano tra una versione e l'altra.

## Altre informazioni

* [Documentazione di Zig](https://ziglang.org/documentation/master/)
* [Libreria standard di Zig](https://ziglang.org/documentation/master/std/)
* [Imparare Zig](https://ziglang.org/learn/)

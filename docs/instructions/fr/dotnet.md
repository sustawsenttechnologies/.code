# .NET SDK

Le .NET SDK compile les projets C#, F# et Visual Basic : applications console, Windows Forms et WPF. .code 18 LTS exécute `dotnet publish` et empaquette l'application publiée dans un conteneur.

| | |
|---|---|
| Version | {{version}} |
| Emplacement | `{{path}}` |

## Installer

Sélectionnez **Installer** en haut de cette page, ou **Outils > Langages et outils** puis **.NET SDK**. .code 18 LTS installe la version actuelle à support à long terme (environ 290 Mo à télécharger, 850 Mo sur le disque). L'installation .NET du système n'est pas modifiée.

Un .NET SDK déjà installé dans `C:\Program Files\dotnet`, par exemple avec Visual Studio, est détecté et utilisé.

## Créer un projet

| Modèle | Contenu |
|---|---|
| [Application console (C#)](code18:new/csharp-console) | `Program.cs`, qui lit une ligne et écrit une réponse |
| [Application Windows Forms (C#)](code18:new/csharp-winforms) | `MainForm.cs` avec une zone de texte et un bouton, créés dans le code |
| [Application WPF (C#)](code18:new/csharp-wpf) | `MainWindow.xaml` avec code-behind |
| [Application console (F#)](code18:new/fsharp-console) | `Program.fs` |
| [Application Windows Forms (Visual Basic)](code18:new/vb-winforms) | `MainForm.vb` avec une zone de texte et un bouton |

Les modèles ciblent la version de .NET la plus récente installée sur cet ordinateur.

Vous pouvez aussi ouvrir tout dossier existant contenant un fichier `.csproj`, `.fsproj` ou `.vbproj`.

## Compiler et exécuter

Appuyez sur <kbd>F5</kbd>. .code 18 LTS exécute :

```
dotnet publish <project> -c Release --self-contained false -p:UseAppHost=true -p:RollForward=LatestMajor
```

dans `bin\Release` (et l'empaquette dans `<Name>.code18` lorsque cette sortie est sélectionnée). Les erreurs du compilateur C#, F# ou Visual Basic s'affichent dans la Liste d'erreurs avec leur code, par exemple `CS0103`.

* Les **applications console** (`<OutputType>Exe</OutputType>`) s'exécutent dans la fenêtre Sortie. Le texte saisi dans la ligne de saisie parvient à `Console.ReadLine`.
* Les **applications Windows Forms et WPF** (`<OutputType>WinExe</OutputType>`) ouvrent leur propre fenêtre. Ce qu'elles écrivent avec `Console.WriteLine` ou `Debug.WriteLine` s'affiche tout de même dans la fenêtre Sortie.

Les packages indiqués dans le fichier de projet (`<PackageReference>`) sont restaurés depuis NuGet lors de la première compilation et inclus dans le conteneur.

> **Remarque** Les bibliothèques de classes (`<OutputType>Library</OutputType>`) ne peuvent pas être empaquetées seules. Référencez la bibliothèque depuis un projet d'application et compilez l'application.

Si le dossier contient plusieurs fichiers de projet, .code 18 LTS compile le premier par ordre alphabétique. Les fichiers de solution (`.sln`) ne sont pas utilisés.

## Exécuter sur d'autres ordinateurs

Le conteneur dépend du framework : il a besoin du **.NET Desktop Runtime** sur l'ordinateur qui l'exécute. Le Redistributable propose de l'installer la première fois qu'il est nécessaire. Comme la compilation définit `RollForward=LatestMajor`, un programme compilé pour .NET 8 s'exécute aussi sur un runtime plus récent.

## Dépannage

**NETSDK1045: The current .NET SDK does not support targeting .NET X.**
Le projet cible une version de .NET plus récente que le SDK installé. Installez le SDK le plus récent ou remplacez `<TargetFramework>` dans le fichier de projet par une version que vous avez, par exemple `net8.0-windows`.

**Le concepteur Windows Forms est absent.**
.code 18 LTS modifie les formulaires sous forme de code. Créez et placez les contrôles dans le constructeur du formulaire, comme le fait le modèle.

**Une application WPF ou Windows Forms ne démarre pas et rien ne s'affiche.**
Consultez la fenêtre Sortie. Une exception levée avant l'ouverture de la première fenêtre y est affichée, et la Liste d'erreurs renvoie à la ligne lorsque la trace de pile la contient.

## En savoir plus

* [Documentation .NET](https://learn.microsoft.com/dotnet/)
* [Guide C#](https://learn.microsoft.com/dotnet/csharp/)
* [Windows Forms](https://learn.microsoft.com/dotnet/desktop/winforms/)
* [WPF](https://learn.microsoft.com/dotnet/desktop/wpf/)
* [Guide F#](https://learn.microsoft.com/dotnet/fsharp/)
* [Guide Visual Basic](https://learn.microsoft.com/dotnet/visual-basic/)

# Premiers pas avec TermBlade

TermBlade sert à créer des interfaces de terminal en C# avec .NET 10. Pour dessiner un tableau, un cadre ou du texte à des coordonnées précises, utilisez **TermBlade.Core**. Pour composer une interface interactive avec des composants et des événements, choisissez **TermBlade.Razor**.

## Essayer dans le navigateur

[Ouvrez le gestionnaire de tâches](https://www.evilznet.com/TermBlade/wasm/?app=todo) et cliquez dans le terminal. Appuyez sur **a**, saisissez « Préparer la démo » et validez avec **Entrée**. Épinglez la tâche avec **p**, terminez-la avec **Espace**, puis annulez avec **u**. Pour la retrouver, tapez **/**, puis « démo » et **Entrée**. La touche **c** rétablit la liste complète.

Le [tutoriel](https://www.evilznet.com/TermBlade/learn.html) et les [exercices guidés](https://www.evilznet.com/TermBlade/guides.html) proposent des boutons tactiles et des captures du résultat. Le navigateur exécute les composants Razor en WebAssembly. Le raccourci **Ctrl+C** ferme la démo et efface les tâches de la session. Tapez ensuite `run dashboard` pour essayer le sélecteur au clavier.

## Essayer la bibliothèque

Installez le [SDK .NET 10](https://dotnet.microsoft.com/download/dotnet/10.0), puis ouvrez un terminal à la racine du dépôt.

```sh
dotnet run --project samples/TermBlade.Samples -- layout
```

Le programme affiche des cadres et du texte, puis rend la main. Pour explorer les composants dans un terminal interactif, lancez la galerie.

```sh
dotnet run --project samples/TermBlade.Gallery
```

Les [sources des démos](../samples/TermBlade.Gallery/Components/Demos) montrent les paramètres et les événements de chaque composant. Dans une interface étroite, précisez la hauteur des lignes et vérifiez le rendu des caractères larges. Un emoji peut occuper deux colonnes.

## Créer un projet

Pour démarrer sans cloner le dépôt, reprenez le [premier exemple C#](../README.md#quick-start). Il crée un cadre avec un message et affiche son contenu dans le terminal. Pour modifier le gestionnaire de tâches, [téléchargez le projet .NET 10](https://www.evilznet.com/TermBlade/assets/workshop/MyTerminalApp.zip), décompressez l’archive et lancez `dotnet run` dans le dossier contenant `MyTerminalApp.csproj`. Le composant se trouve dans `Dashboard.razor`.

## Concevoir une interface avec une IA

Le [serveur MCP local](mcp.md) donne accès aux paramètres et au code des démos. Demandez par exemple « Cherche le composant Table, vérifie le type de Rows, puis propose une table de deux colonnes qui tient dans 60 caractères. » Sans client MCP, fournissez [l’index de documentation](llms.txt) à votre assistant.

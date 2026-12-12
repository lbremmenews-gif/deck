# Vérifier les scripts Unity sans Unity

Le code de `Unity/Assets/_Project/Scripts` écrit hors du PC ne peut pas être compilé par Unity. Ce petit outil le relit avec le
compilateur C# seul : il trouve les fautes de syntaxe de tous les fichiers, puis, pour les fichiers donnés, les fautes qui ne
dépendent pas des types d'Unity (une variable déclarée deux fois, un nom ou un champ de nos règles qui n'existe pas, un mauvais
nombre d'arguments à l'une de nos fonctions, un `using` de nos espaces de noms oublié).

```
dotnet build -c Release Tools/verif-scripts
dotnet Tools/verif-scripts/bin/Release/net8.0/verif-scripts.dll Unity/Assets/_Project/Scripts \
    Unity/Assets/_Project/Scripts/UI/CombatScreen.Council.cs Unity/Assets/_Project/Scripts/UI/ClickTest.cs
```

Limites : les appels aux types d'Unity (Image, TextMeshProUGUI, RectTransform…) ne sont pas vérifiés, et quelques lignes
ressortent à tort (`Destroy`, `StartCoroutine`, `UnityEngine.…`, `SheetPlayer.transform`) parce que `MonoBehaviour` est absent.
Comparer avec un fichier qui compile déjà pour reconnaître ce bruit. Le vrai juge reste la compilation sur le PC.

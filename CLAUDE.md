# DontTouchMyRanch

Projet Unity 6 (URP, nouveau Input System). Jeu de ranch à la première personne.

## Où est le code

- `Assets/Ranch/Scripts/` : scripts du jeu (namespace `Ranch`), avec l'UI dans `Assets/Ranch/Scripts/UI/`.
- `Assets/Ranch/Editor/` : les générateurs de scènes (`ConstructeurScene`, classe partielle sur plusieurs fichiers ; menus « Ranch > Construire… ») et leurs outils communs (`OutilsScenes.cs`, `OutilsPnj.cs`).
- `Assets/Ranch/Editor/Migrations/` : les commandes qui modifient les scènes ou prefabs existants sans les reconstruire (menu « Ranch > Migrations »). Le générateur n'en dépend pas : une migration jouée partout peut être supprimée.
- `Assets/test.cs` : script de test isolé, hors du prototype.

## À ne pas lire (sauf demande explicite)

- Les dossiers `Library/`, `Temp/`, `Logs/`.
- Les fichiers `.meta`, `.unity`, `.prefab`, `.asset`.

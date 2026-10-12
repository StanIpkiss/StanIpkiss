# DontTouchMyRanch

Projet Unity 6 (URP, nouveau Input System). Jeu de ranch à la première personne.

## Où est le code

- `Assets/Ranch/Scripts/` : scripts du jeu (namespace `Ranch`), rangés par domaine : `Commun` (IInteractif, MiniJeu, ReglagesRanch), `Joueur`, `Animaux` (Animal, Boeuf, Poule, Chien), `Poulailler`, `Paturage` (dont Barriere), `Eau`, `Foin` (dont Nourriture), `Objets` (objets tenus et à poser), `Vehicules`, `Commerces`, `Ferme` (propriété, PC, lit), `Systeme` (temps, sauvegarde, pause), `UI`, `Tutoriel`. Un nouveau script va dans le dossier de son domaine.
- `Assets/Ranch/Prefabs/` : les prefabs, rangés par domaine de la même façon (`Animaux`, `Poulailler`, `Paturage`, `Ferme`, `Objets`, `Vehicules`, `NPC`, `Ville`, `Decor`, `Joueur`). Le générateur les cherche dans tous les sous-dossiers ; il crée chaque nouveau prefab dans le dossier de son domaine (constantes `Dossier…` de `ConstructeurScene`).
- `Assets/Ranch/Editor/` : les générateurs de scènes (`ConstructeurScene`, classe partielle sur plusieurs fichiers ; menus « Ranch > Construire… ») et leurs outils communs (`OutilsScenes.cs`, `OutilsPnj.cs`).
- `Assets/Ranch/Editor/Migrations/` : les commandes qui modifient les scènes ou prefabs existants sans les reconstruire (menu « Ranch > Migrations »). Le générateur n'en dépend pas : une migration jouée partout peut être supprimée.
- `Assets/test.cs` : script de test isolé, hors du prototype.

## À ne pas lire (sauf demande explicite)

- Les dossiers `Library/`, `Temp/`, `Logs/`.
- Les fichiers `.meta`, `.unity`, `.prefab`, `.asset`.

# DontTouchMyRanch

Projet Unity 6 (URP, nouveau Input System). Jeu de ranch à la première personne.

## Comment marche chaque système : `Docs/`

- Avant de toucher à un système, lire `Docs/INDEX.md` (architecture, scènes, recettes) puis la fiche du système concerné (`Docs/Eau.md`, `Docs/Animaux.md`…) **au lieu de relire le code** ; n'ouvrir que les fichiers qu'on modifie.
- Quand on change le comportement d'un système, mettre sa fiche à jour dans le même travail (et sa date « Relu le »). Un nouveau système = une nouvelle fiche, ajoutée à l'index.

## Où est le code

- `Assets/Ranch/Scripts/` : scripts du jeu (namespace `Ranch`), rangés par domaine : `Commun` (IInteractif, MiniJeu, ReglagesRanch), `Joueur`, `Animaux` (Animal, Boeuf, Poule, Chien), `Chevaux` (cheval monté, carrière, obstacles), `Poulailler`, `Paturage` (dont Barriere), `Eau`, `Foin` (dont Nourriture), `Objets` (objets tenus et à poser), `Stockage` (rangements : base Stockage, Coffre…), `Employes` (PNJ qu'on embauche), `Vehicules`, `Commerces`, `Ferme` (propriété, PC, lit), `Systeme` (temps, sauvegarde, pause), `Meteo` (poussière, et la météo à venir), `UI`, `Tutoriel`. Un nouveau script va dans le dossier de son domaine.
- `Assets/Ranch/Prefabs/` : les prefabs, rangés par domaine de la même façon (`Animaux`, `Chevaux`, `Poulailler`, `Paturage`, `Ferme`, `Objets`, `Stockage`, `Employes`, `Vehicules`, `NPC`, `Ville`, `Decor`, `Meteo`, `Joueur`). Le générateur les cherche dans tous les sous-dossiers ; il crée chaque nouveau prefab dans le dossier de son domaine (constantes `Dossier…` de `ConstructeurScene`).
- `Assets/Ranch/Editor/` : les générateurs de scènes (`ConstructeurScene`, classe partielle sur plusieurs fichiers ; menus « Ranch > Construire… ») et leurs outils communs (`OutilsScenes.cs`, `OutilsPnj.cs`).
- `Assets/Ranch/Editor/Migrations/` : les commandes qui modifient les scènes ou prefabs existants sans les reconstruire (menu « Ranch > Migrations »). Le générateur n'en dépend pas : une migration jouée partout peut être supprimée.
- `Assets/test.cs` : script de test isolé, hors du prototype.
- `Assets/Cartographe/` : plugin autonome (namespace `Cartographe`, fenêtre **Window > Cartographe**) pour générer des cartes avec Claude à partir d'images de référence. La fenêtre écrit `Assets/Cartographe/Cartes/<nom>/demande.json` (description, images, retours, état de la scène) et `Assets/Cartographe/catalogue.json` (prefabs et emprises) ; Claude écrit `carte.json` à côté (dont l'échelle du plan, déduite de l'image : jamais demandée à Benjamin) ; la fenêtre l'applique dans la scène de la carte (`Assets/Cartographe/Scenes/<nom>.unity`, créée par le plugin avec un terrain plat) sous la racine « Carte "nom" ». Le plugin doit marcher **seul, sans tokens** : voie normale = image de référence → `VisionLocale` (modèle de vision local via Ollama, gratuit, adresse/modèle dans EditorPrefs) lit un **croquis** (grille de rôles `CroquisJson`, aussi cliquable dans l'onglet Blockout, exemples fournis) → `GenerateurVille` trace rivière, routes, rues, pistes → `GenerateurBlockout.Construire` fait surfaces, bâtiments-maquettes, arbres. Voie « avancée » = plan en couleurs (`PeintrePlan` ou `blockout.png` écrit par Claude). Si Benjamin montre une image, Claude la traduit en croquis (grille de lettres), pas en tracés au pixel. Les outils Python de `Tools/Cartographe/` ne servent qu'à Claude, en dépannage. Les tokens de Claude servent à développer le plugin, pas à faire les cartes. Lire `Assets/Cartographe/CARTOGRAPHE.md` avant d'écrire un carte.json ou un blockout.png.

## À ne pas lire (sauf demande explicite)

- Les dossiers `Library/`, `Temp/`, `Logs/`.
- Les fichiers `.meta`, `.unity`, `.prefab`, `.asset`.

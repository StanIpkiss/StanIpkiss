# DontTouchMyRanch

Projet Unity 6 (URP, nouveau Input System). Jeu de ranch à la première personne.

## Comment marche chaque système : `Docs/`

- Avant de toucher à un système, lire `Docs/INDEX.md` (architecture, scènes, recettes) puis la fiche du système concerné (`Docs/Eau.md`, `Docs/Animaux.md`…) **au lieu de relire le code** ; n'ouvrir que les fichiers qu'on modifie.
- Quand on change le comportement d'un système, mettre sa fiche à jour dans le même travail (et sa date « Relu le »). Un nouveau système = une nouvelle fiche, ajoutée à l'index.

## Façon de travailler (règles du 2026-10-25)

1. **Tester dans l'éditeur de Benjamin, là où il joue (règle du 2026-10-26).** Le banc d'essai joue un scénario dans SON Unity ouvert, dans sa scène ouverte telle qu'elle est en mémoire : `Tools/Test/lancer-dans-editeur.ps1 -Scenarios Nom` (il faut qu'il ait coché « Ranch > Tests > Laisser Claude lancer les essais ici » ; l'essai attend qu'il ne soit pas en mode Play, et il le voit se jouer). **Plus d'essais en arrière-plan dans le miroir** (`lancer-tests.ps1`) : un deuxième Unity partage ses sauvegardes et ses préférences, et le miroir (fichiers enregistrés) ne voyait pas un défaut que lui voyait en jouant. Le miroir seulement s'il le demande. Ne jamais demander à Benjamin de fermer son éditeur. Un comportement physique ou animé nouveau ou modifié a son scénario (`Assets/Ranch/Scripts/Test/Scenarios/`) ; mode d'emploi dans `Docs/Tests.md`.
2. **Compiler, puis UN scénario ciblé** sur ce qui change, pas toute la suite. Les anciens scénarios ne sont relancés que si le changement touche ce qu'ils couvrent.
3. **Mesurer avant de régler.** Un défaut se chiffre d'abord (vitesse de rotation, écart de vitesse, distance...) par une mesure du scénario, puis on règle, puis on compare les chiffres. Les images servent à juger la forme du mouvement, pas à remplacer les mesures.
4. **Un décor de test fidèle à la réalité** : un obstacle de test ressemble à l'obstacle du jeu (une clôture à lisses, pas un mur plein : le défaut peut s'y cacher). Un scénario ne suppose jamais un état de partie : le banc lit la partie sauvegardée de Benjamin, donc on retire ou on force ce qui en dépend.
5. **Peu de captures, petites** : quelques caméras, et seulement quand les chiffres ne suffisent pas (Blender : `look` avec un `max_size` petit, pas de rendus gardés dans le projet). **Les supprimer en fin de travail** : `Tools/Test/nettoyer-captures.ps1` (Logs des tests, miroir, dossier temporaire de Claude). Ne jamais supprimer les références de Benjamin (`Horses/Reference`), les textures ni les images qu'il a collées.
6. **Le ressenti se juge en jeu, par Benjamin.** Les réglages sont dans l'inspecteur (`SerializeField`) ; en rendant la main, dire ce qui a été vérifié au banc, ce qui ne l'a pas été en jeu, et quel réglage monter ou baisser si ça ne lui plaît pas.
7. **Une chose à la fois**, sans toucher à ses scènes, prefabs ou valeurs sans demander. Pas de commit sans demande. Fiches `Docs/` à jour dans le même travail (voir plus haut).

## Le cheval dans Blender : plusieurs variantes pour la personnalisation (règle du 2026-10-25)

Le fichier Blender du cheval (`D:\Blender\Projects\MyRanch\Animals\Horses\QuarterHorse1.blend`) n'est pas limité à un seul cheval : on peut y créer **plusieurs maillages de corps, de crinières, de queues, etc.** pour offrir différentes personnalisations au joueur.

- **Une variante = un objet de plus**, nommé clairement (type + nom, ex. crinière « tressée »). On n'écrase ni ne modifie le modèle de base ni une variante déjà validée ; un point de sauvegarde (`QuarterHorse1_pointNN_….blend`) avant chaque nouvelle variante, comme d'habitude.
- **Même squelette pour toutes** : mêmes os, mêmes noms, mêmes poids sur l'armature `Cheval_RigPack`, pour que les 13 animations, le contrôleur, le regard et le ragdoll de chute marchent sans rien refaire.
- **Le plus important : garder le même style low poly** que le cheval validé (grandes facettes plates, couleurs dans les sommets, pas d'UV sur corps, crinières et queues) avec un **maillage optimisé et fait pour le jeu vidéo** (topologie propre, pas de géométrie inutile, riggable). **Aucun nombre de polygones imposé** : on ne se bride pas là-dessus, l'optimisation viendra plus tard. Les crinières passent par le générateur `Horses/Scripts/criniere_generateur.py` (ses règles sont validées dedans).
- **Différentes couleurs** : il y aura plusieurs types de couleurs (robes, crins, etc.). Les couleurs sont dans les sommets : une variante de couleur ne doit pas obliger à refaire le maillage.
- **Les variantes sont des pièces interchangeables** : chaque pièce s'exporte à part et la même pièce va sur tous les chevaux qui la portent. Comment le jeu les assemble et les propose au joueur (menu, prix, déblocage) reste à décider avec Benjamin au moment de les brancher dans Unity ; en attendant, rien n'est branché sans lui demander.

## Les objets tenus sont dans la main du joueur (règle du 2026-10-26)

Le joueur a un corps visible (modèle animé, voir `Docs/Joueur.md` « Corps du joueur ») : **un objet tenu n'est plus posé devant la caméra, il est dans la main**.

- **Tout objet tenu ou ramassé s'accroche à la main** (os `hand_r` / `hand_l` du squelette, via `Animator.GetBoneTransform`) : il suit le bras et les animations. Plus aucun objet qui flotte en l'air devant la caméra (lasso, seau, bonbonne, sac, panier, pancarte, poule…).
- **Chaque objet a son point de prise** (où la main le tient, et dans quel sens), réglé sur le script de l'objet (`SerializeField`), pas en surcharge de prefab.
- **Un objet à deux mains** (brouette, objet lourd, pancarte lue…) : les deux mains se posent dessus (IK des bras), le corps suit.
- **Prendre, poser, ranger** : la main va chercher l'objet ou le lâche ; l'objet passe d'un parent à l'autre sans saut.
- **Seulement en gameplay de base** : pendant un mini-jeu, ni le corps ni les mains ne se voient (le corps est caché : `CorpsJoueur`).
- **À vérifier au banc** pour chaque objet branché : distance main–point de prise (≈ 0) pendant la marche, le sprint et l'accroupi, et une petite capture de la vue du joueur. On voit aussi ces objets en coop : ce que tient le joueur doit être juste pour les autres.

## Outils de travail (2026-10-26, voir `Docs/Outils.md`)

- **Signalement [F11]** : Benjamin fige le jeu et écrit une phrase ; quand il dit qu'il a signalé, lire le dernier dossier de `Logs/Retours/` (`retour.txt` : état chiffré du joueur, des mains, du visé, du cheval, de la console ; `vue.jpg`) et partir de ces chiffres.
- **Garder les réglages du jeu** : retiré à sa demande le 2026-10-26 (gardé dans `Sauvegardes/Outils-retires/`) ; ne pas le remettre sans lui demander.
- **Vérifier le projet** (Ranch > Outils) : lancé avant chaque essai du banc ; lire `Logs/Verification/rapport.txt` quand un essai échoue bizarrement.
- **Fiches en retard** : `Tools/Docs/fiches-a-relire.ps1`.

## Où est le code

- `Assets/Ranch/Scripts/` : scripts du jeu (namespace `Ranch`), rangés par domaine : `Commun` (IInteractif, MiniJeu, ReglagesRanch), `Joueur`, `Animaux` (Animal, Bovin, Poule, Chien), `Chevaux` (cheval monté, carrière, obstacles), `Poulailler`, `Paturage` (dont Barriere), `Eau`, `Foin` (dont Nourriture), `Objets` (objets tenus et à poser), `Stockage` (rangements : base Stockage, Coffre…), `Employes` (PNJ qu'on embauche), `Vehicules`, `Commerces`, `Ferme` (propriété, PC, lit), `Systeme` (temps, sauvegarde, pause), `Meteo` (poussière, et la météo à venir), `UI`, `Tutoriel`. Un nouveau script va dans le dossier de son domaine.
- `Assets/Ranch/Prefabs/` : les prefabs, rangés par domaine de la même façon (`Animaux`, `Chevaux`, `Poulailler`, `Paturage`, `Ferme`, `Objets`, `Stockage`, `Employes`, `Vehicules`, `NPC`, `Ville`, `Decor`, `Meteo`, `Joueur`). Le générateur les cherche dans tous les sous-dossiers ; il crée chaque nouveau prefab dans le dossier de son domaine (constantes `Dossier…` de `ConstructeurScene`).
- `Assets/Ranch/Editor/` : les générateurs de scènes (`ConstructeurScene`, classe partielle sur plusieurs fichiers ; menus « Ranch > Construire… ») et leurs outils communs (`OutilsScenes.cs`, `OutilsPnj.cs`).
- `Assets/Ranch/Editor/Migrations/` : les commandes qui modifient les scènes ou prefabs existants sans les reconstruire (menu « Ranch > Migrations »). Le générateur n'en dépend pas : une migration jouée partout peut être supprimée.
- `Assets/test.cs` : script de test isolé, hors du prototype.
- `Assets/Cartographe/` : plugin autonome (namespace `Cartographe`, fenêtre **Window > Cartographe**) pour générer des cartes avec Claude à partir d'images de référence. La fenêtre écrit `Assets/Cartographe/Cartes/<nom>/demande.json` (description, images, retours, état de la scène) et `Assets/Cartographe/catalogue.json` (prefabs et emprises) ; Claude écrit `carte.json` à côté (dont l'échelle du plan, déduite de l'image : jamais demandée à Benjamin) ; la fenêtre l'applique dans la scène de la carte (`Assets/Cartographe/Scenes/<nom>.unity`, créée par le plugin avec un terrain plat) sous la racine « Carte "nom" ». Le plugin doit marcher **seul, sans tokens** : voie normale = image de référence → `VisionLocale` (modèle de vision local via Ollama, gratuit, adresse/modèle dans EditorPrefs) lit un **croquis** (grille de rôles `CroquisJson`, aussi cliquable dans l'onglet Blockout, exemples fournis) → `GenerateurVille` trace rivière, routes, rues, pistes → `GenerateurBlockout.Construire` fait surfaces, bâtiments-maquettes, arbres. Voie « avancée » = plan en couleurs (`PeintrePlan` ou `blockout.png` écrit par Claude). Si Benjamin montre une image, Claude la traduit en croquis (grille de lettres), pas en tracés au pixel. Les outils Python de `Tools/Cartographe/` ne servent qu'à Claude, en dépannage. Les tokens de Claude servent à développer le plugin, pas à faire les cartes. Lire `Assets/Cartographe/CARTOGRAPHE.md` avant d'écrire un carte.json ou un blockout.png.

## À ne pas lire (sauf demande explicite)

- Les dossiers `Library/`, `Temp/`, `Logs/` (sauf `Logs/Tests`, `Logs/Retours` et `Logs/Verification`, écrits pour Claude).
- Les fichiers `.meta`, `.unity`, `.prefab`, `.asset`.

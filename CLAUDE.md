# DontTouchMyRanch

Projet Unity 6 (URP, nouveau Input System). Jeu de ranch à la première personne.

## Comment marche chaque système : `Docs/`

- **Avant toute discussion de game design, lire `Docs/Vision.md`** (la vision qui fait foi) : ne demander à Benjamin que ce qui n'y est pas.
- **Une décision de design validée s'écrit tout de suite, sans qu'il le demande (règle du 2026-12-21)** : dès que Benjamin tranche ou valide (« oui », « validé », « on part là-dessus », un choix entre des options), l'écrire dans le même tour, avec la date et ses mots : dans `Docs/Vision.md` si elle touche le jeu entier (public, piliers, but, clans), sinon dans la fiche du système. Un refus s'écrit aussi, avec sa raison. Une idée seulement évoquée reste une question ouverte. Finir la réponse par une ligne « Noté dans `…` : … » pour qu'il puisse corriger. En cas de doute (décidé ou juste évoqué ?), lui demander en une ligne.
- **Au début d'une conversation, lire `Docs/HANDOFF.md`** (où on s'est arrêté, ce qui reste à voir en jeu). En fin de conversation, Benjamin tape `/fin-de-conversation` pour la réécrire.
- **Game design (refonte du 2026-12-11)** : `Docs/Vision.md` donne la vision d'ensemble, `Docs/GameDesign.md` fait foi pour le détail (décidé / proposition / ouvert) ; on ne code que le décidé, et les anciennes mécaniques ne sont plus forcément des règles.
- Avant de toucher à un système, lire `Docs/INDEX.md` (architecture, scènes, recettes) puis la fiche du système concerné (`Docs/Eau.md`, `Docs/Animaux.md`…) **au lieu de relire le code** ; n'ouvrir que les fichiers qu'on modifie.
- Quand on change le comportement d'un système, mettre sa fiche à jour dans le même travail (et sa date « Relu le »). Un nouveau système = une nouvelle fiche, ajoutée à l'index.

## Écrire court dans `Docs/` (règle du 2026-12-28)

Benjamin : « faut pas faire des longs paragraphes ». Dans toutes les fiches :
- Une idée par ligne, deux phrases au plus. Jamais un paragraphe qui s'allonge à chaque essai.
- On écrit l'état actuel et on remplace l'ancien. D'un essai passé, garder seulement la décision ou le refus, avec sa raison.
- Une partie déjà longue se raccourcit quand on travaille dessus, sans perdre une décision ni un refus. Pas de grand tri sans son accord.

## Rien d'oublié : la liste des demandes (règle du 2026-12-07)

Benjamin : « tu implémentes qu'une chose ou deux, pas tout ». Pour une tâche **Normale** :
- **`Docs/EnCours.md`** : ses demandes de la tâche en cours, **une ligne par point**, numérotées, avec ses mots. Je la lui montre avant de coder (« il en manque ? »). Un point ajouté en passant dans un message (« et aussi… ») y entre tout de suite.
- **Toujours court (limite du 2026-12-28)** : 40 lignes au plus, 160 caractères au plus par ligne, seulement la tâche en cours. Pas d'historique des essais, pas d'explications, pas de paragraphe. Un point validé en jeu sort tout de suite ; tâche finie = fichier vidé. Au-dessus de la limite : raccourcir avant d'ajouter.
- **Ce qui n'est pas la tâche en cours** va dans `Docs/ResteAFaire.md` : 100 lignes au plus, mêmes lignes courtes. Ne le lire que si Benjamin demande ce qui reste.
- **Le jeu seulement** : ce qui touche au site, au hub, aux packs ou aux ventes va dans `D:\HogarthDreams\EnCours.md`, jamais dans `Docs/`.
- **Avant de rendre la main** : je compare la liste avec ce que j'ai vraiment modifié (le diff, pas mon souvenir) et je réponds **point par point** : ✅ fait (à essayer) / ⚠️ à moitié (ce qui manque) / ❌ pas fait (pourquoi). Jamais « c'est fait » en gros, jamais un point remis à plus tard sans le dire.
- Tâche **Petite** : même compte rendu point par point, sans fichier.

## Taille de la tâche (règle du 2026-10-29, à décider avant de commencer)

- **Petite** : mécanique locale, réglage, bug ciblé, 1-2 fichiers, pas de prefab ni de scène touchés.
  - Lire seulement la fiche du système concerné. Coder, compiler.
  - Benjamin teste en jeu.
  - « Vérifier le projet » seulement si un prefab, une migration ou un maillage est touché.
  - Aucune capture. Fiche `Docs/` : une ligne suffit.
- **Normale** : nouveau système, prefab/migration, physique, IK, animation → protocole complet de « Façon de travailler » ci-dessous.
- Si Benjamin commence par « rapide : », c'est une tâche Petite. En cas de doute, demander en une ligne.
- **Limite de cycles** : au bout de 2 cycles correction → essai sans résultat, s'arrêter et rendre la main avec les chiffres obtenus et la piste. Ne pas continuer seul.

## Façon de travailler (règles du 2026-10-25)

Ce protocole s'applique aux tâches **Normales** ; pour une tâche **Petite**, suivre « Taille de la tâche » ci-dessus.

1. **Pas de banc d'essai, sauf si Benjamin le demande (règle du 2026-11-04, précisée le 2026-12-28).** Benjamin teste en jeu, là où il joue. Cela vaut pour TOUS les bancs : scénarios dans Unity, `Tools/Test/PoursuiteHill` et `FusilladeHill` (`banc.exe`), et toute simulation écrite pour l'occasion. Ne pas en lancer, en compléter ni en créer de lui-même, même pour un défaut qui résiste : si un banc aiderait vraiment, le proposer en une ligne (ce qu'il dirait, combien de temps) et attendre son oui. Un oui vaut pour la tâche en cours. Compiler reste obligatoire. Les deux bancs existants sont gardés, ne pas les supprimer. Ne jamais demander à Benjamin de fermer son éditeur.
2. **Compiler, puis Benjamin essaie** ce qui change.
   - **Tester seulement ce qui ne marche pas (règle du 2026-10-30).** En phase de test, on isole le défaut signalé et on ne teste que lui : pas de vérification globale du système, pas de mesures sur ce qui marche déjà, pas de reprise de tout le travail. On élargit seulement si la correction touche autre chose.
3. **Mesurer avant de régler.** Un défaut se chiffre d'abord (vitesse de rotation, écart de vitesse, distance...) par une mesure prise dans SA partie (logs du jeu, signalement [F11] ; pas un banc, voir 1), puis on règle, puis on compare les chiffres. Les images servent à juger la forme du mouvement, pas à remplacer les mesures.
4. **Peu de captures, petites** : quelques caméras, et seulement quand les chiffres ne suffisent pas (Blender : `look` avec un `max_size` petit, pas de rendus gardés dans le projet). **Les supprimer en fin de travail** : `Tools/Test/nettoyer-captures.ps1` (Logs des tests, miroir, dossier temporaire de Claude). Ne jamais supprimer les références de Benjamin (`Horses/Reference`), les textures ni les images qu'il a collées.
5. **Le ressenti se juge en jeu, par Benjamin.** Les réglages sont dans l'inspecteur (`SerializeField`) ; en rendant la main, dire ce qui a été vérifié, ce qui n'a pas été essayé, et quel réglage monter ou baisser si ça ne lui plaît pas.
6. **Tout est sauvegardé (règle du 2026-11-26).** Une mécanique validée (ou tout autre chose) est forcément comprise dans la sauvegarde en jeu : son état s'écrit à [F5] et se relit au chargement, codé dans le même travail (`Sauvegarde.Partie`, valeur « absent » pour les anciennes parties). Un état qu'on choisit de ne pas sauver se dit à Benjamin et se fait valider.
7. **Une chose à la fois**, sans toucher à ses scènes, prefabs ou valeurs sans demander. Pas de commit sans demande. Fiches `Docs/` à jour dans le même travail (voir plus haut).

## Le cheval dans Blender : plusieurs variantes pour la personnalisation (règle du 2026-10-25)

Le fichier Blender du cheval (`D:\Blender\Projects\MyRanch\Animals\Horses\QuarterHorse1.blend`) n'est pas limité à un seul cheval : on peut y créer **plusieurs maillages de corps, de crinières, de queues, etc.** pour offrir différentes personnalisations au joueur.

- **Avant tout travail dans Blender** (modéliser, retoucher, rigger, exporter), charger les skills `lowpoly-asset-forge` et `blender-match-reference`. Les règles du projet passent avant celles du skill (ex. : pas de plafond de triangles pour le cheval et ses variantes).
- **Une variante = un objet de plus**, nommé clairement (type + nom, ex. crinière « tressée »). On n'écrase ni ne modifie le modèle de base ni une variante déjà validée ; un point de sauvegarde (`QuarterHorse1_pointNN_….blend`) avant chaque nouvelle variante, comme d'habitude.
- **Même squelette pour toutes** : mêmes os, mêmes noms, mêmes poids sur l'armature `Cheval_RigPack`, pour que les 13 animations, le contrôleur, le regard et le ragdoll de chute marchent sans rien refaire.
- **Le plus important : garder le même style low poly** que le cheval validé (grandes facettes plates, couleurs dans les sommets, pas d'UV sur corps, crinières et queues) avec un **maillage optimisé et fait pour le jeu vidéo** (topologie propre, pas de géométrie inutile, riggable). **Aucun nombre de polygones imposé** : on ne se bride pas là-dessus, l'optimisation viendra plus tard. Les crinières passent par le générateur `Horses/Scripts/criniere_generateur.py` (ses règles sont validées dedans).
- **Différentes couleurs** : il y aura plusieurs types de couleurs (robes, crins, etc.). Les couleurs sont dans les sommets : une variante de couleur ne doit pas obliger à refaire le maillage.
- **Les variantes sont des pièces interchangeables** : chaque pièce s'exporte à part et la même pièce va sur tous les chevaux qui la portent. Comment le jeu les assemble et les propose au joueur (menu, prix, déblocage) reste à décider avec Benjamin au moment de les brancher dans Unity ; en attendant, rien n'est branché sans lui demander.

## Les objets tenus sont dans la main du joueur (règle du 2026-10-26)

Le joueur a un corps visible (modèle animé, voir `Docs/Joueur.md` « Corps du joueur ») : **un objet tenu est dans la main**, jamais posé devant la caméra.

- **Tout objet tenu ou ramassé s'accroche à la main** (os `hand_r` / `hand_l` du squelette, via `Animator.GetBoneTransform`) : il suit le bras et les animations. Aucun objet ne flotte en l'air devant la caméra (lasso, seau, bonbonne, sac, panier, pancarte, poule…).
- **Chaque objet a son point de prise** (où la main le tient, et dans quel sens), réglé sur le script de l'objet (`SerializeField`), pas en surcharge de prefab.
- **Un objet à deux mains** (brouette, objet lourd, pancarte lue…) : les deux mains se posent dessus (IK des bras), le corps suit.
- **Prendre, poser, ranger** : la main va chercher l'objet ou le lâche ; l'objet passe d'un parent à l'autre sans saut.
- **Seulement en gameplay de base** : pendant un mini-jeu, ni le corps ni les mains ne se voient (le corps est caché : `CorpsJoueur`).
- **À regarder en jeu** pour chaque objet branché : la main reste sur le point de prise pendant la marche, le sprint et l'accroupi. On voit aussi ces objets en coop : ce que tient le joueur doit être juste pour les autres.

## On agit sur ce qu'on regarde (règle du 2026-12-19)

Benjamin : « il faut que chaque interaction corresponde à là où on regarde, pour toutes les interactions ».

- **Chaque action se fait en regardant SA pièce** : accrocher ou décrocher la remorque = l'attache ; ouvrir ou fermer = la porte ; faire monter les bêtes = le
  bouton du van. Jamais une action proposée depuis n'importe où sur l'objet, ni l'action d'une pièce depuis une autre.
- **Pour une nouvelle interaction** : la pièce a son propre collider et son propre `IInteractif` (exemples : `AttacheRemorque`, `BoutonVan`, `PieceOuvrante`) ; ailleurs
  sur l'objet, `Decrire` rend `null` (le viseur ne s'entoure pas).
- **Rien ne s'ouvre ni ne se ferme tout seul à la place du joueur** (porte de remorque) : c'est lui qui décide.

## Aucun texte d'aide à l'écran (règle du 2026-10-28)

- **Ne jamais ajouter de phrase pour expliquer une interaction ou des touches** : pas d'invite « [E] Descendre », pas de ligne de commandes (« [Z] pas · [Z] ×2 trot… »), pas d'indice « maintiens [E] : actions », pas d'aide de mini-jeu, pas de conseil. Ça vaut pour tout nouveau système.
- L'information passe par des **images** (icônes, anneaux, la colonne des actions à côté de [E]) et par le **comportement du monde**, pas par du texte. Si une info paraît vraiment nécessaire, la proposer à Benjamin au lieu de la coder.
- **Exception : le repère « Calmer le cheval » (`RepereApaiser`, accordée le 2026-11-04, confirmée le 2026-11-17)** : sa phrase courte et sa touche dans un carré restent. Aucune autre exception sans demander.
- **Exception : « [E] Suivant » dans le rectangle de dialogue (accordée le 2026-11-30, à la demande de Benjamin)** : quand une réplique
  peut être passée avec [E]. Aucune autre aide dans les dialogues.
- **Exception : les touches dans la vue du terrain au PC (2026-12-22, à la demande de Benjamin : « qu'il y ait des touches, qu'on comprenne à l'écran comment orienter l'objet »)** : en bas de la vue, une touche dessinée et un mot ou deux. Seulement là.
- **Exception : les objectifs (règle du 2026-10-30).** Quand le joueur a un objectif, il est écrit en **phrase courte** à **gauche, au milieu de l'écran**, avec une **case** ; objectif fait : la case se **coche**, le texte passe en **vert**, puis disparaît (`Objectifs`, `Docs/UI.md`). Un objectif dit **quoi faire**, jamais quelle touche, et c'est un **vrai but** que le joueur doit accomplir et finir : pas chaque action pour y arriver (pas « poser la couverture »), et jamais un constat ou une explication (pas « il refuse la selle : pas assez d'Obéissance »).

## Les bruits font peur aux bêtes (règle du 2026-11-05, voir `Docs/Peur.md`)

- **Tout bruit fort ou soudain ajouté au jeu se déclare** : un champ `Bruit` (genre, force, portée) sur sa source et `Bruits.Emettre(bruit, position)`, sans savoir qui est là.
- **Chaque bête décide seule de sa réaction** (`IEntendBruits`) : jamais de code qui vise un cheval depuis une source de bruit.
- **Pas de peur pendant une séance, un soin ou un mini-jeu**, et pas d'éjection pour l'instant.

## Le jeu sera traduit (règle du 2026-11-05, voir `Docs/Langue.md`)

- **Tout nouveau texte visible** (dialogue, objectif, menu, bouton, message, bilan) s'écrit en français, passe par `Langue.T` à l'affichage, et **sa traduction s'ajoute à `Resources/Traductions/anglais.txt` dans le même travail**. Une langue de plus plus tard : une table de plus, sans toucher au code.
- **Attention aux modèles à trous** : un modèle trop court (`{0} sur {1}`) s'applique à n'importe quelle phrase qui contient ces mots. Un modèle garde assez de texte fixe pour ne tomber que sur sa phrase.
- **Vérifier** : `/verifier-traductions` (agent `traductions`) avant un trailer ou une version Steam, ou après beaucoup de textes ajoutés.

## Les polices du projet (règle du 2026-11-05)

- **Merriweather** pour les titres (nom du cheval, titres de pages et de sections), **Source Sans 3** pour tout le reste (boutons, jauges, descriptions). Fichiers et licences (libres, SIL OFL) dans `Assets/Ranch/Resources/Polices/`, chargés par `StyleRanch` (couleurs, polices, panneaux : le style commun des interfaces).
- Toute nouvelle interface les utilise, pour que le jeu reste cohérent : pas d'autre police sans demander à Benjamin.
- Leurs noms sont réservés par leur licence : garder les fichiers officiels, non modifiés (pas de version extraite d'une police variable sous le même nom).

## Outils de travail (2026-10-26, voir `Docs/Outils.md`)

- **Tous les outils sont dans UNE fenêtre : « Ranch > Outils et debug »** (règle du 2026-11-16 : « ça libère le menu Ranch, je sais trouver tous mes boutons »), **rangés par ce que Benjamin veut faire** (Tester en jeu, Voir un problème, PNJ, Circulation, Carte principale, Construire les autres scènes, Créer des objets, Importer des assets, Vérifier et réglages, Migrations), chacun avec **un nom clair et une phrase d'explication** (« c'est encore illisible, catégorise tout »). Un nouvel outil = une méthode statique `[OutilRanch("Ranch/…")]` (jamais `[MenuItem("Ranch/…")]`) **+ sa ligne dans `Rangement`** (`FenetreOutilsRanch.cs` : catégorie, groupe, nom clair, explication) ; sans elle, il tombe dans « À ranger ». La fenêtre s'ouvre sur des **onglets à peu de gros boutons** (Tester / Voir / Préparer, « trop de boutons » sinon) : un outil qui sert souvent va aussi dans `ContenuOnglets` (sous son titre de sujet « # … ») ; tout le reste dans l'onglet « Tout le reste ». **Onglet « Récent » (règle du 2026-11-27)** : chaque nouvel outil, ou un outil qui change, s'ajoute en PREMIÈRE ligne de `Nouveautes` (date, outil, ce qui est nouveau), pour que Benjamin le voie tout de suite. Quand je lui dis de lancer un outil, je donne son nom clair de la fenêtre.

## Méthode de debug (règle du 2026-11-16, « note cette nouvelle méthode de travail »)

Pour toute mécanique à essayer (PNJ, conduite, mini-jeu…), avant de lui rendre la main :
1. **Un bouton « TOUT LANCER »** dans la fenêtre des outils (catégorie « Tester en jeu ») : il lance le Play si besoin, met tout en place (objets, PNJ), **amène John à côté** et **une caméra suit** ce qu'il faut regarder. Jamais « pose X puis lance Y, puis Z ».
2. **L'état en direct, en clair** dans une fenêtre de debug (l'étape en mots, les chiffres utiles, « Voir », « Suivre ») et chaque étape dans la console.
3. **Un journal de mesure** écrit pendant le Play dans `Logs/Tests/<sujet>.txt`, que je lis quand il dit « c'est fait » : je corrige à partir des chiffres, pas d'hypothèses.
4. Ce qui se dessine dans la vue Scene a une légende (chaque couleur dit ce qu'elle est).
5. **Les étapes, pas à chaque fois (règle du 2026-12-22)** : un bouton par étape (début, réussite, échec, suite) dans la fenêtre « Étape par étape » (`FenetreEtapes.cs`), seulement pour une mécanique à plusieurs issues, longue à rejouer, ou quand Benjamin le demande. Une seule mécanique à la fois dans cette fenêtre.
6. **Mécanique validée = son debug supprimé (règle du 2026-12-22)** : « j'ai du debug à foison, c'est un peu le bordel… une fois qu'on a validé une mécanique, il faudrait que tu supprimes le debug ». Dès qu'il valide la mécanique entière (pas un détail) : ses boutons, ses étapes, ses lignes dans `Rangement`, `ContenuOnglets` et `Nouveautes`, et le code d'essai (`Essai…`) qui ne sert plus à rien d'autre. Le dire en une ligne. Le debug d'avant cette règle ne se supprime pas sans lui montrer la liste. **La fenêtre « Outils et debug » reste légère** (« il y a des trucs que j'utilise plus et c'est le bordel ») : l'onglet Tester ne montre que ce qui sert en ce moment, l'onglet Récent une ligne par outil et 6 au plus.

- **Signalement [F11]** : Benjamin fige le jeu et écrit une phrase ; quand il dit qu'il a signalé, lire le dernier dossier de `Logs/Retours/` (`retour.txt` : état chiffré du joueur, des mains, du visé, du cheval, de la console ; `vue.jpg`) et partir de ces chiffres.
- **Garder les réglages du jeu** : retiré à sa demande le 2026-10-26 (gardé dans `Sauvegardes/Outils-retires/`) ; ne pas le remettre sans lui demander.
- **Vérifier le projet** (fenêtre « Outils et debug ») : lire `Logs/Verification/rapport.txt` quand quelque chose échoue bizarrement. Il contrôle aussi les équipements du cheval (maillages animés et lisibles).
- **Play rapide** (2026-10-29, accord de Benjamin) : Play sans rechargement des scripts ; `PlayRapide` remet les variables `static` à leur valeur de départ à chaque Play (sauf celles qui visent un asset du projet). Une valeur qui doit survivre à un Play vient d'un asset, d'un fichier ou d'`EditorPrefs`. Comportement bizarre au 2e Play : couper le menu pour voir si c'est lui.

## Travailler plus vite (leçons du licol et de la longe, 2026-10-29)

- **Un seul essai de diagnostic qui mesure toutes les pistes d'un coup**, puis une seule correction ; pas une hypothèse par aller-retour (la nuque du licol : dix allers-retours). « Toutes les pistes » = toutes les causes possibles du défaut signalé, pas tout le système : ce qui marche déjà ne se re-teste pas (voir « Tester seulement ce qui ne marche pas »).
- **Tester la chaîne finale tout de suite** : le prefab sorti de la migration ou de l'import, pas le FBX brut (le licol vide ne se voyait que chez Benjamin).
- **Chaque mini-jeu a d'office ses contrôles de clarté** : ce qu'on attrape est dans l'image, l'endroit où le mettre est signalé (cerne jaune), rien ne traverse le cheval, et l'essai tourne là où Benjamin joue (box ET rond).
- **La base commune dès le premier** quand plusieurs mini-jeux partagent un geste (`MiniJeuMousqueton` : licol, longe ; bientôt la selle).
- **Peau animée** : `PeauAnimee` (calculée depuis les os), jamais `BakeMesh` dont l'échelle dépend des parents.
- **Fiches en retard** : `Tools/Docs/fiches-a-relire.ps1`.

## Où est le code

- `Assets/Ranch/Scripts/` : scripts du jeu (namespace `Ranch`), rangés par domaine : `Commun` (IInteractif, MiniJeu, ReglagesRanch), `Joueur`, `Animaux` (Animal, Bovin, Poule, Chien), `Chevaux` (cheval monté, carrière, obstacles), `Poulailler`, `Paturage` (dont Barriere), `Eau`, `Foin` (dont Nourriture), `Objets` (objets tenus et à poser), `Stockage` (rangements : base Stockage, Coffre…), `Employes` (PNJ qu'on embauche), `Vehicules`, `Commerces`, `Ferme` (propriété, PC, lit), `Systeme` (temps, sauvegarde, pause), `Meteo` (poussière, et la météo à venir), `Economie` (commandes, bureau du comté, boucherie indépendante), `Clans` (Hill, Reed, Fox : contrats, boucle des clans), `Combat` (armes, coups, vie), `Loi` (délits, témoins), `UI`, `Tutoriel`, `Test` (l'essai de la forêt des collines). Un nouveau script va dans le dossier de son domaine.
- `Assets/Ranch/Scenes/` : toutes les scènes (le jeu à la racine, `Essais/`, `Vitrines/`) ; une nouvelle scène va là, jamais ailleurs.
- `Assets/Ranch/Prefabs/` : les prefabs, rangés par domaine de la même façon (`Animaux`, `Chevaux`, `Poulailler`, `Paturage`, `Ferme`, `Objets`, `Stockage`, `Employes`, `Vehicules`, `Commerces`, `NPC`, `Ville`, `Maisons`, `Mobilier`, `Exterieur`, `Decor`, `Meteo`, `Joueur`). Le générateur les cherche dans tous les sous-dossiers ; il crée chaque nouveau prefab dans le dossier de son domaine (constantes `Dossier…` de `ConstructeurScene`).
- `Assets/Ranch/Editor/` : les générateurs de scènes (`ConstructeurScene`, classe partielle sur plusieurs fichiers ; menus « Ranch > Construire… ») et leurs outils communs (`OutilsScenes.cs`, `OutilsPnj.cs`). Sous-dossiers : `Carte/` (passes de la carte principale : relief, vallée, désert, arbres, herbe, nature ; menus « Ranch > Carte »), `Tutoriel/` (Ton terrain et suite du tutoriel dans la carte), `Pnj/`, `Outils/`, `Tests/`, `Simulateur/`.
- `Assets/Ranch/Editor/Migrations/` : **seulement** les commandes ponctuelles qui modifient des scènes ou prefabs existants (menu « Ranch > Migrations »). Aucun générateur n'en dépend : le code qu'un générateur appelle va dans le dossier de son domaine. Une migration jouée partout se range (« Ranch > Outils > Ranger les migrations jouées » → `Sauvegardes/Migrations-rangees/`, récupérable).
- `Assets/test.cs` : script de test isolé, hors du prototype.
- `Assets/Cartographe/` : plugin autonome de cartes (namespace `Cartographe`, **Window > Cartographe**). Il doit marcher **seul, sans tokens** (image → croquis lu par Ollama → tracés → blockout) : les tokens de Claude servent à développer le plugin, pas à faire les cartes. Si Benjamin montre une image, Claude la traduit en croquis (grille de lettres), pas en tracés au pixel ; l'échelle se déduit de l'image, jamais demandée à Benjamin. **Lire `Assets/Cartographe/CARTOGRAPHE.md` avant d'écrire un carte.json ou un blockout.png.**

## À ne pas lire (sauf demande explicite)

- Les dossiers `Library/`, `Temp/`, `Logs/` (sauf `Logs/Tests`, `Logs/Retours` et `Logs/Verification`, écrits pour Claude).
- Les fichiers `.meta`, `.unity`, `.prefab`, `.asset`.

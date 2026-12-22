# Passation — 2026-12-22, soir (le foin compris dans le pâturage, le lot de chaque commerçant à l'abattoir)

Derniers commits (2026-12-22, hash : `git log -2 --oneline`) : « Paille, pâturage à la clôture… », puis « Abattoir : choisir pour quel commerçant est le lot… », poussés. Pas encore commité, laissé exprès : deux icônes, la police LiberationSans, les sauvegardes d'herbe peinte.

## En cours

**À l'abattoir, pour quel commerçant est le lot** : codé, compile, rien vu en jeu. Prochaine action : Benjamin essaie, « DEUX SONT TROP LÉGÈRES » d'abord ; lire `Logs/Tests/negociation_boucherie.txt` (lignes « ABATTOIR » et « ESSAI DU LOT »). Fiche : `Abattoir.md` « Pour qui est le lot ».

**Ensuite** : la confrontation avec les Hill sur la route. Question posée, pas répondue : voler tes bêtes, ou saboter ta livraison ?

## Codé, PAS encore vu en jeu

Fenêtre « Ranch > Outils et debug » :
- **Tester étape par étape** : le lot à l'abattoir, cinq cas (deux commerçants, un seul, trop légères, en trop, personne).
- **TOUT LANCER : le pâturage à la clôture** : à lancer d'abord, il refait les pâturages du vrai jeu avec leur support, leur botte et leur fourche. Puis dans le vrai jeu : acheter et poser un pâturage, remettre une botte au PC (stock de foin, puis clic sur le pâturage), déplacer, ranger, [F5] et recharger, une partie d'avant.
- À confirmer avec lui : la paille dans les râteliers du vrai jeu (box, écuries) ; le contrat avec tant de vaches et tant de taureaux chez Sam.

Plus anciens : voir `EnCours.md`.

## Validé en jeu (depuis la dernière passation)

- La paille : prendre à la botte, verser, râtelier qui se remplit partout, viseur seulement de près (« c'est niquel on reste sur ça »).
- Le pâturage à la clôture dans la scène d'essai, collé à un autre, clôture commune, et la navigation dans le terrain au PC (« c'est validé »).
- Les contrats et leur sauvegarde, les tâches du téléphone, la mise chez Sam, les livreurs (« ça fonctionne »). Leur debug est supprimé ; les chiffres de la mise ont été comparés au Google Sheet.

Toujours valable, ne plus retoucher sans lui : la boucle pâturage → remorque à pied et à cheval, la lutte au lasso, John visible en selle, le son de la corde, la ficelle de la botte, le supermarché, les bêtes à pied.

## Décisions de design prises (le détail est dans les fiches)

- Le support, la botte et la fourche sont compris dans le pâturage ; acheter le support à part : refusé → `Foin.md`.
- Deux commerçants attendent : le joueur choisit à qui il livre ; en trop ou trop légères, elles n'entrent pas et l'employé le dit ; un seul attend : le lot part tout seul → `Abattoir.md`, `NegociationBoucherie.md`.
- Deux pâturages collés restent deux pâturages, avec une clôture commune → `Paturage.md`.

Refusé, ne pas reproposer : petites bottes portées à la main ; couper la ficelle au couteau, deux nœuds, des particules ; tous les sons du nœud (mis de côté) ; foin à facettes nues, trop lisse ou piquant ; une touffe en boule sur la fourche ; choisir la mise dans le dialogue ; revenir quand la vitrine est vide ; un seul râtelier ou abreuvoir pour deux pâturages ; modéliser un lasso, maintenir le clic pour calmer la bête, plusieurs bêtes au lasso ou le relancer, une bête pas choisie qui monte seule, une rampe qui se ferme seule.

## À régler plus tard (noté par Benjamin)

- **Le stock de foin** : où le ranger (« j'ai pas encore réfléchi ») ; un achat donne 200, une botte en demande 240 : « on verra plus tard ». La grange actuelle ne lui plaît pas.
- **Comment on débloque les commerçants** ; ce que deviennent les problèmes de Sam et du supermarché. Commerçant suivant : un tableau d'abord, puis on code.
- **La fin du jeu** : « par la suite je verrai ». Ne rien inventer.
- **L'employé qui livre seul à l'abattoir** : décidé pour la suite ; déblocage et prix ouverts. La palette vide : quoi en faire.
- Le lasso (dès le départ ? 120 $, « un peu excessif ») ; comment les pâturages s'adaptent aux terrains ; la progression en général.
- Les textures des deux remorques et du camion-citerne (`D:\Blender\Projects\MyRanch\Vehicules\source`).
- À cheval : les rênes, voir John monter et descendre ; la vraie selle, qu'il modélisera.

À décider avec lui :
- Une bête lâchée au lasso dans l'enclos de l'abattoir, sans choix : elle va au plus pressé qui la prend (choix de Claude).
- Prix de la fourche : 15 $ (choix de Claude).
- Une vente négociée une seule fois, sans contrat : l'afficher dans l'appli Contrats ?
- Supprimer `C:\Users\benja\DontTouchMyRanch_Banc` (copie de l'ancien banc) ? Regarder dedans et demander avant.
- Choix de Claude : 5 $ de moins par bête et par bête en moins ; 31 bêtes au plus par commande ; 1 caisse = 4 barquettes.

Repéré par Claude :
- **Défaut trouvé à la relecture, pas corrigé (à valider avec lui)** : `ZoneRanch.TerrainsNeufs` est un seul compteur pour tous les pâturages au stock. On range un petit pâturage déjà utilisé, on en achète un grand, on repose le petit d'abord : c'est lui qui reçoit la botte et la fourche, et le grand arrive vide. Correction : retenir neuf ou non pour chaque pâturage, aussi dans la sauvegarde.
- **Pas sauvegardé** : une négociation pas finie, les vitrines, la tournée du camion ; les bêtes choisies, la place et la porte de la remorque.
- Relecture du 2026-12-22, pas corrigé (sans effet aujourd'hui) : `PiloteTrajet.Etat` plante s'il est lu avant le premier trajet (`ligne` vide) ; tester `ligne != null`.
- Où livrer les acheteurs de bêtes vivantes (parc d'engraissement, deux ranchs).
- Deux textes de la fiche des poules montrent une touche ([G], [E]) : `Poule.cs`, propriété `Ponte`.
- `EnCours.md` est encore long : à trier avec lui.

## Pièges

- Les scènes d'essai sont **générées** : changer `SceneEssaiCloture.cs` (`VersionCloture`, 13 ; `VersionPaturageCloture`, 2, pour les prefabs `TerrainCloture`) ou `SceneEssaiNegociation.cs` (`VersionNegociation`, 44) et monter la version, jamais la scène à la main.
- **La paille** : refaite par `D:\Blender\Projects\MyRanch\Paturage\Scripts\foin.py`, exportée en `.bytes`. En passant vers Unity (échange y/z), les triangles s'écrivent (a, c, b), sinon les faces sont à l'envers. Le creux : jamais étirer les brins (classe `Creux`, `MaillageBotte.cs`). Son calcul prend 14 ms : il reste sur un autre fil.
- **Les bêtes** : l'animation du corps suit le déplacement réel ; une réaction lente ne se voit pas. Ne pas la faire dépendre de l'activité « Errance » seule : 2 ou 3 bêtes sur 8 vont boire ou manger.
- Unity garde les anciens réglages : une valeur par défaut déjà compilée ne change pas ; pour `ReglagesRanch`, renommer le champ.
- Fichiers en fins de ligne Windows : le `grep` de Git Bash ne les montre pas ; un script qui remplace du texte sur plusieurs lignes doit en tenir compte.
- Les dialogues (supermarché, mise, refus de l'abattoir) sont créés seulement s'ils manquent : ensuite ils sont à Benjamin, ne pas les régénérer.
- Le camion de l'abattoir : un virage de moins de 5,4 m de rayon est trop serré.
- Lire les journaux avant de corriger (`Logs/Tests/`) : `cloture.txt`, `deplacements.txt` (lignes « DE PRÈS »), `negociation_boucherie.txt`, `troupeau.txt`, `cavalier.txt`.
- [F3] : voir John de l'extérieur.
- **Une bête refusée qui barre la remorque** : les files se remplissent l'une après l'autre, l'avant d'abord ; la refusée sort, attend le long de la remorque (jamais derrière : il y a la barrière), puis remonte (`RemorqueDescente.DescendreALAbattoir`).

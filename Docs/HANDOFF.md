# Passation — 2026-12-23 (le but final du jeu, en discussion ; petit pâturage, pancarte du pâturage, abattoir)

Derniers commits (2026-12-23, hash : `git log -3 --oneline`) : « Abattoir validé… », puis « Pâturage à la clôture validé… », puis la correction de deux défauts de l'abattoir (à essayer), poussés. Pas commité, laissé exprès : deux icônes (`Element la maison`, `Element la source`), la police LiberationSans, le réglage Yarn `Assembly-CSharp-generated.ysls.json`, les sauvegardes d'herbe peinte.

## REPRENDRE ICI (2026-12-27) : la protection de la livraison

La direction et la fin sont posées et validées : `Vision.md`, « La colonne vertébrale ». Le plan de la livraison à protéger est validé (« on va partir sur ça ») et un premier essai est codé : `LivraisonProtegee.md`. **19e essai : mort en corps physique, homme de main qui riposte, blessure grave : codé (`EnCours.md`). Validé depuis : homme bien assis, arme qui tombe, vie bloquée après la troisième balle. EN COURS : une ou deux voitures d'escorte derrière John, VALIDÉ, avec plus de Hill selon ses hommes et les rétroviseurs (« yes c'est nickel »). PROCHAINE SESSION : « on essaye avec la boucle complète » ; lui demander d'abord ce qu'il y met. Tout est commité et poussé le 2026-12-27.** **Avant : au 17e essai, « j'aime beaucoup mieux », « on va dans le bon sens » : la version sans barrages, l'arme et l'homme de main sont VALIDÉS. Codé ensuite, à essayer : avec un homme de main, des Hill plus nombreux et plus nerveux, et la voiture qui « faisait que des tonneaux » corrigée (`LivraisonProtegee.md`, « Un homme de main »). À décider avec lui : comment gérer ses hommes (dans la voiture, ou une autre qui suit). Avant : au 16e essai, « pas du tout agréable », « des barrages partout, impossible de les traverser » : barrages REFUSÉS et éteints ; retour aux Hill qui roulent, l'un vient à sa rencontre (`LivraisonProtegee.md`, « Plus de barrages »), à essayer ; l'homme de main attend que la livraison soit bien. Avant : au 14e essai (le barrage, avec une arme) « le joueur, il subit », « il peut juste s'en aller » ; codé ensuite : John tire par sa fenêtre, VALIDÉ au 15e (« vraiment sympa »), mais « beaucoup trop facile » : les Hill ne tiraient pas une balle. Codé, à essayer : ils ripostent, au barrage et en roulant ; et un premier homme de main avec John (`LivraisonProtegee.md`, « Les Hill ripostent », « Un homme de main »). À décider avec lui ensuite : comment gérer ses hommes (dans la voiture, ou une autre qui suit).** Essayé quinze fois par Benjamin ; au 4e, la poursuite en barrages est refusée (« je roule, mais il se passe rien », « il faudrait vraiment qu'ils réussissent à nous arrêter »). Elle est refaite en étau (ils rattrapent, tapent la cabine, passent devant et freinent ; ils ne partent plus), « un peu mieux, mais c'est pas encore ça » au 5e, sans qu'il sache dire quoi. Leurs postes sont refaits après le 5e (« toujours les mêmes ») : 58 places, jamais le même coin deux fois de suite. Au 6e : « c'est pas encore ça, mais ça va venir » ; renfort enlevé (incompris), trois groupes, leur pick-up se pousse, les hommes se renversent et ne traversent plus les voitures ; **au 7e : « c'est beaucoup plus sympa, j'aime bien »**. **Son idée, acceptée** : la confrontation change selon ce qu'on a (sans rien, armes, hommes de main, les deux ; `EnCours.md`, « Son idée »). **La version avec une arme, jouée au 8e essai** (« les armes, c'est sympa ») : barrage trop intelligent et trop vif, animations figées, et l'homme qui ouvrait la remorque REFUSÉ (idée de Claude ; les bêtes ne se perdent qu'au K.O.). Les trois corrigés : au 9e essai, « la confrontation elle est mieux », les animations « j'ai pas trop vu », mais « c'est trop facile pour livrer » : une route vide le restait. **Deux groupes sur trois roulent maintenant** (`TourneeHill`), joué au 10e : « toujours trop facile ». Aucun réglage n'y suffit (`LivraisonProtegee.md`, « Ceux qui roulent ») : fuir ne coûte rien. **Au 11e : « plutôt pas mal »** (carte agrandie, deux groupes qui roulent plutôt sur son chemin). Le pick-up qui ralentissait à chaque choc et sa jauge : REFUSÉS, retirés. **Au 12e** : sans arme « beaucoup plus facile » ; deux pick-up par groupe aussi sans arme, et plus de menu à l'arrivée (il continue à jouer). **Au 13e : « ça va pas du tout », « aucune interaction »** : la rencontre dépend du hasard. NE PLUS RÉGLER les chances. Un barrage sûr au milieu du trajet (`LivraisonProtegee.md`, « Le barrage »), **joué au 14e : « il subit », « il peut juste s'en aller »**. Proposition en attente (une raison de rester se battre) : `EnCours.md`, « Son quatorzième essai ». Sa question sur la puissance (armes ou hommes de main) reste ouverte : `EnCours.md`, « Son dixième essai ». Ensuite, avec lui : la paie selon l'état du transport (validé, calcul à décider), essayer dans la vraie carte, l'équilibre du vol, un bruit de choc ou non. Pas commité. Le point du 2026-12-26 ci-dessous est réglé pour la direction.

## REPRENDRE ICI (2026-12-26, au soir) : la fin d'abord

Remplace l'état du 2026-12-23 ci-dessous là où il diffère. Rien de codé ce jour-là.

- **Priorité de Benjamin** : « trouver quand même une fin, un but… là où on va », « le plus rapidement », puis peaufiner ; il ne veut pas passer 2 ans sur un jeu qui « n'est pas bien ».
- **Validé** : le but est l'empire ; les commerçants obéissent aux Hill par peur ; au début toute la ville a peur des Hill, à la fin plus personne (`Vision.md`).
- **Ouvert, à reprendre en premier** : ce que le joueur FAIT concrètement à la fin. Sa piste : « sentir qu'on est les plus forts ». Un objectif, rien de scénarisé.
- **Ensuite** : le face-à-face sur la route (`EnCours.md`) ; question posée, pas répondue : perdre, est-ce rater la livraison ou perdre une partie des bêtes ? Puis le ranch unique.
- **Fins déjà écartées** : mémoire `but-final-discussion`. Ne pas les resservir, ne pas enchaîner les propositions.

## En cours : LA CONVERSATION À REPRENDRE, le but final du jeu

Discussion de game design, **rien à coder**. Ses mots sont dans `Vision.md` (« Le cœur et le but », « Questions ouvertes »).

**Sa question** : « à quel moment le joueur est puissant, et au sommet ? » Il veut « un vrai but », « une vraie mécanique », pas une histoire. Ordre décidé : la fin d'abord, la progression ensuite.

**Où on s'est arrêté** : je lui ai demandé « qu'est-ce qu'un joueur puissant peut faire que le débutant ne peut pas ? ». Il ne sait pas encore. Premières images : **les armes**, **vendre beaucoup de bêtes** ; puis il s'est repris : « c'est pas ça à la fin », parce que « au milieu du jeu, le joueur il pourra quand même vendre ses bêtes ». Donc vendre plus ne suffit pas à faire un sommet. Il a dû partir. **Reprendre par cette question.**

Ce qui lui parle : la boucle farmer, livrer, protéger ; être fournisseur ; un système de pouvoir ou de renommée ; chaque clan a « son truc » et peut faire partie de la progression.

Pistes sur la table, **aucune validée** :
- **Un seul grand domaine** qu'on agrandit en coupant la forêt (idée de son frère) : « ça peut être intéressant de partir sur ça » ; jamais tout couper d'un coup ; ne règle pas la fin.
- **Un total fixe pour la vallée** (proposition de Claude, 60 bêtes par semaine, les Hill 60 et toi 0 au début, chaque bête livrée leur est prise ; un camion volé fait redescendre) : il n'y a pas répondu directement.
- **Le pouvoir** (proposition de Claude) : une vente rapporte de l'argent (le ranch) et du pouvoir (ce qu'on peut faire) ; chaque rang donne une chose impossible avant. L'ancienne renommée n'avait pas marché : « je ne vois aucune différence entre chaque rang ».
- **Un truc par clan** (validé le 2026-12-01, `ClansMecaniques.md`) : Hill la force et la loi, chez toi ; Reed la route ; Fox l'argent et la terre. À accorder avec le 2026-12-16, où ce sont les Hill qui attaquent le convoi.

Refusé dans cette conversation : le sommet = les cinq commerçants acquis (« c'est juste ça ») ; la scène où les Hill viennent vendre leur ranch (« tu me racontes une histoire »).

**Ensuite** : protéger sa livraison, les Hill sur la route. Question jamais répondue : voler les bêtes, ou saboter la livraison ?

## Codé, PAS encore vu en jeu

Fenêtre « Ranch > Outils et debug » :
- **TOUT LANCER : la pancarte du pâturage** : la caméra montre le pré, étiquettes poids et santé (18 bêtes, le plus grand pré). Journal : `Logs/Tests/cloture.txt`, lignes « PANCARTE ». Validée : supprimer la scène d'essai du pâturage et ses boutons.
- La place gardée libre devant un pâturage, au PC : 3 m au lieu de 4. Si c'est encore trop, un devant plus léger.
- **L'abattoir, deux défauts de la relecture corrigés le 2026-12-23** (`AbattoirAccueil.DireLeBilan`, `AbattoirCentral.Valider` ; compile) : une bête entrée ou refusée pendant que l'employé parle est annoncée juste après. À voir : amener une bête à pied dans l'enclos pendant son bilan. L'autre (abattoir sans arrière-boutique) ne se voit pas dans le jeu normal.
- À confirmer avec lui : la paille dans les râteliers du vrai jeu (box, écuries) ; le contrat avec tant de vaches et tant de taureaux chez Sam.

Plus anciens : voir `EnCours.md`.

## Validé en jeu (depuis la dernière passation)

- **L'abattoir** : l'employé à la planchette compte, une seule option « Faire descendre toutes les bêtes », le parc d'attente (« c'est nickel, on va rester comme ça, ça suffit largement pour le proto »). Ses boutons d'essai ont été remis à sa demande : les garder tant qu'il ne dit pas de les enlever.
- **Le pâturage à la clôture**, petit pâturage compris (« tout marche, tout est nickel »).

Toujours valable, ne plus retoucher sans lui : la paille à la prise et au râtelier, les contrats et leur sauvegarde, les tâches du téléphone, la mise chez Sam, la boucle pâturage → remorque à pied et à cheval, la lutte au lasso, John visible en selle, le son de la corde, la ficelle de la botte, le supermarché, les bêtes à pied.

## Décisions de design prises (le détail est dans les fiches)

- La fin du jeu d'abord, la progression ensuite → `Vision.md`.
- La boucle : farmer, livrer, protéger → `Vision.md`.
- À l'abattoir, c'est l'employé qui sait pour qui sont les bêtes (remplace « le joueur choisit à qui il livre ») → `Abattoir.md`.
- La pancarte du pâturage montre le pré, avec le poids et la santé de chaque bête → `Pancartes.md`.
- Le support, la botte et la fourche sont compris dans le pâturage → `Foin.md`. Deux pâturages collés restent deux pâturages, avec une clôture commune → `Paturage.md`.

Refusé, ne pas reproposer : petites bottes portées à la main ; couper la ficelle au couteau, deux nœuds, des particules ; tous les sons du nœud (mis de côté) ; foin à facettes nues, trop lisse ou piquant ; une touffe en boule sur la fourche ; choisir la mise dans le dialogue ; revenir quand la vitrine est vide ; un seul râtelier ou abreuvoir pour deux pâturages ; modéliser un lasso, maintenir le clic pour calmer la bête, plusieurs bêtes au lasso ou le relancer, une bête pas choisie qui monte seule, une rampe qui se ferme seule.

## À régler plus tard (noté par Benjamin)

- **Le stock de foin** : où le ranger (« j'ai pas encore réfléchi ») ; un achat donne 200, une botte en demande 240 : « on verra plus tard ». La grange actuelle ne lui plaît pas.
- **Comment on débloque les commerçants** ; ce que deviennent les problèmes de Sam et du supermarché. Commerçant suivant : un tableau d'abord, puis on code.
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
- **Pas sauvegardé** : une négociation pas finie, les vitrines, la tournée du camion ; les bêtes choisies, la place et la porte de la remorque.
- Relecture du 2026-12-22, pas corrigé (sans effet aujourd'hui) : `PiloteTrajet.Etat` plante s'il est lu avant le premier trajet (`ligne` vide) ; tester `ligne != null`.
- Où livrer les acheteurs de bêtes vivantes (parc d'engraissement, deux ranchs).
- Deux textes de la fiche des poules montrent une touche ([G], [E]) : `Poule.cs`, propriété `Ponte`.
- `EnCours.md` est encore long : à trier avec lui.

## Pièges

- Les scènes d'essai sont **générées** : changer `SceneEssaiCloture.cs` (`VersionCloture`, 14 ; `VersionPaturageCloture`, 3 pour le niveau 1 et 2 pour les autres, pour les prefabs `TerrainCloture`) ou `SceneEssaiNegociation.cs` (`VersionNegociation`, 46) et monter la version, jamais la scène à la main.
- **La paille** : refaite par `D:\Blender\Projects\MyRanch\Paturage\Scripts\foin.py`, exportée en `.bytes`. En passant vers Unity (échange y/z), les triangles s'écrivent (a, c, b), sinon les faces sont à l'envers. Le creux : jamais étirer les brins (classe `Creux`, `MaillageBotte.cs`). Son calcul prend 14 ms : il reste sur un autre fil.
- **Les bêtes** : l'animation du corps suit le déplacement réel ; une réaction lente ne se voit pas. Ne pas la faire dépendre de l'activité « Errance » seule : 2 ou 3 bêtes sur 8 vont boire ou manger.
- Unity garde les anciens réglages : une valeur par défaut déjà compilée ne change pas ; pour `ReglagesRanch`, renommer le champ.
- Fichiers en fins de ligne Windows : le `grep` de Git Bash ne les montre pas ; un script qui remplace du texte sur plusieurs lignes doit en tenir compte.
- Les dialogues (supermarché, mise, refus de l'abattoir) sont créés seulement s'ils manquent : ensuite ils sont à Benjamin, ne pas les régénérer.
- Le camion de l'abattoir : un virage de moins de 5,4 m de rayon est trop serré.
- Lire les journaux avant de corriger (`Logs/Tests/`) : `cloture.txt`, `deplacements.txt` (lignes « DE PRÈS »), `negociation_boucherie.txt`, `troupeau.txt`, `cavalier.txt`.
- [F3] : voir John de l'extérieur.
- **Une bête refusée qui barre la remorque** : les files se remplissent l'une après l'autre, l'avant d'abord ; la refusée sort, attend le long de la remorque (jamais derrière : il y a la barrière), puis remonte (`RemorqueDescente.DescendreALAbattoir`).

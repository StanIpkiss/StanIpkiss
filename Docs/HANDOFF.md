# Passation — 2026-12-22 (le foin en vraie paille, la clôture, les réactions des bêtes, la mise chez Sam, les contrats)

Dernier commit : « Supermarché et appli Contrats validés… » (trois commits le 2026-12-22 : le foin en paille, les bêtes, puis le reste ; hash : `git log -3 --oneline`), poussés. Pas encore commité : rien.

## En cours

**Refaire le pâturage et le foin, avant la confrontation avec les Hill.** Tout s'accroche à la clôture ; chaque pâturage garde SON râtelier et SON abreuvoir. Dans la scène d'essai `Essais/Cloture.unity`, la grosse botte sur son support, la ficelle, la fourche et la paille (botte, fourchée, râtelier) sont validées. Le vrai jeu a la fourchée et les râteliers en paille (prefabs `Fourche` et `Ratelier`) ; le support, la grosse botte et la ficelle ne sont que dans la scène d'essai.

**Prochaine action** (sa demande) : dans cette scène, l'ordinateur à côté pour ajouter un pâturage, puis une meilleure pose des éléments, « côte à côte, pour que ça matche ». Pistes repérées : `PosteDeGestion`, `ConstruireInventairePC`, `ConstruireZoneRanch`, prefab `MaisonDepart` (voir `SceneEssaiNegociation.cs`) ; `EstValide` tolère 0,1 m.

**Ensuite** : la confrontation avec les Hill sur la route. Question posée, pas répondue : voler tes bêtes, ou saboter ta livraison ?

Fiches : `Foin.md` (« Les bottes de foin »), `Paturage.md`, `Animaux.md` (« Rabattage »).

## Codé, PAS encore vu en jeu

Fenêtre « Ranch > Outils et debug » :
- **TOUT LANCER : les contrats dans le téléphone** : la sauvegarde. [F5], recharger, tout doit être là (« c'est très important »). Le rendu est validé. Validé = supprimer son bouton et `EssaiAppliContrats`, `EssaiSousContrat`, `EssaiContrats`.
- **TOUT LANCER : les tâches du téléphone** : les catégories, les cloches, trois tâches au plus à l'écran. Validé = supprimer le bouton et les tâches fictives.
- **Tester étape par étape** et **Livrer à l'abattoir** > JE METS MON ARGENT SUR LA TABLE : l'écran et les gestes sont validés (« niquel ») ; la suite reste à jouer (livrer, réussi, échoué, le lendemain). Validé = vérifier ses chiffres dans le Google Sheet, puis supprimer son debug.
- **La paille dans les râteliers du vrai jeu** (pâturages, box, écuries) : posée le 2026-12-22, vue seulement dans la scène d'essai.
- **Les livreurs** : ils ne doivent plus tourner en rond devant la boucherie (`SuiviTrajet`).
- **Le contrat** : tant de vaches et tant de taureaux fixés à la signature, chez Sam.

Plus anciens : voir `EnCours.md`.

## Validé en jeu (depuis la dernière passation)

- Le foin en vraie paille : botte, fourchée, râtelier (« t'as trop géré… incroyable »).
- La ficelle : un seul nœud, tiré à la souris (« nickel comme ça »). Remettre le foin et la fourche sur le support (« vraiment pas mal »).
- Les bêtes à pied : « merci, tu gères ! » après l'essai (compris comme une validation). Au journal, 5 se sont écartées une par une, à 0,9-2 m du joueur, sans que le troupeau détale.
- Le supermarché : « c'est bon, j'avais testé, c'est good ».
- L'appli Contrats, son rendu : « nickel ».

Toujours valable, ne plus retoucher sans lui : la boucle pâturage → remorque à pied et à cheval, la lutte au lasso, John visible en selle, le son de la corde.

## Décisions de design prises (le détail est dans les fiches)

- La vraie paille dans tout le jeu, plus de proto (râteliers et fourche) → `Foin.md`.
- Des bottes de foin, et tout accroché à la clôture ; chaque pâturage garde son râtelier et son abreuvoir, un seul pour deux : refusé → `Foin.md`.
- À pied : une bête réagit quand on est proche d'elle ; un petit pas ne la fait pas partir ; courir vers elles les pousse → `Animaux.md`.
- Première approche d'un commerçant : on teste « mettre son argent sur la table » (2 bêtes / 500 $, 4 / 1 000 $, 6 / 1 500 $, en 3 jours) → `GameDesign.md`, `NegociationBoucherie.md`.
- Contrat : vaches et taureaux fixés à la signature → `NegociationBoucherie.md`. L'appli Contrats sert seulement à consulter → `Telephone.md`.
- Une mécanique validée : ses chiffres se vérifient dans le Google Sheet, et son debug se supprime.

Refusé, ne pas reproposer : petites bottes portées à la main ; couper la ficelle au couteau, deux nœuds, des particules ; tous les sons du nœud (mis de côté) ; foin à facettes nues, trop lisse ou piquant ; choisir la mise dans le dialogue ; revenir quand la vitrine est vide. Et avant : modéliser un lasso, maintenir le clic pour calmer la bête, plusieurs bêtes au lasso ou le relancer, une bête pas choisie qui monte seule, une rampe qui se ferme seule.

## À régler plus tard (noté par Benjamin)

- **Chaque bête livrée compte pour UN commerçant** : « il faut que le jeu sache ». Décidé, pas codé : à l'abattoir, le joueur décharge puis dit à l'employé pour qui est le lot ; le lot mélangé reste ouvert → `NegociationBoucherie.md`.
- **Les bottes** : comment on les reçoit, les range, et combien une botte nourrit. La grange actuelle ne lui plaît pas.
- **Comment on débloque les commerçants** ; ce que deviennent les problèmes de Sam et du supermarché. Commerçant suivant : un tableau d'abord, puis on code.
- **La fin du jeu** : « par la suite je verrai ». Ne rien inventer.
- **L'employé qui livre seul à l'abattoir** : décidé pour la suite ; déblocage et prix ouverts. La palette vide : quoi en faire.
- Le lasso (dès le départ ? 120 $, « un peu excessif ») ; comment les pâturages s'adaptent aux terrains ; la progression en général.
- Les textures des deux remorques et du camion-citerne (`D:\Blender\Projects\MyRanch\Vehicules\source`).
- À cheval : les rênes, voir John monter et descendre ; la vraie selle, qu'il modélisera.

À décider avec lui :
- Une vente négociée une seule fois, sans contrat : l'afficher dans l'appli Contrats ?
- Supprimer `C:\Users\benja\DontTouchMyRanch_Banc` (copie de l'ancien banc) ? Regarder dedans et demander avant.
- Choix de Claude : 5 $ de moins par bête et par bête en moins ; 31 bêtes au plus par commande ; 1 caisse = 4 barquettes.

Repéré par Claude :
- **Défaut connu, à régler par le système « chaque bête a son commerçant »** : `AbattoirCentral.PrendreLesBetes` sert d'abord le plus pressé ; le supermarché peut prendre la bête amenée pour le premier problème de Sam.
- **Pas sauvegardé** : la botte entamée (grille `hauteurs`), la ficelle, la fourche accrochée (à faire en passant dans le vrai jeu) ; une négociation pas finie, les vitrines, la tournée du camion ; les bêtes choisies, la place et la porte de la remorque.
- Relecture du 2026-12-22, pas corrigé (sans effet aujourd'hui) : `PiloteTrajet.Etat` plante s'il est lu avant le premier trajet (`ligne` vide) ; tester `ligne != null`.
- Où livrer les acheteurs de bêtes vivantes (parc d'engraissement, deux ranchs).
- Deux textes de la fiche des poules montrent une touche ([G], [E]) : `Poule.cs`, propriété `Ponte`.
- `EnCours.md` est encore long : à trier avec lui.

## Pièges

- Les scènes d'essai sont **générées** : changer `SceneEssaiCloture.cs` (`VersionCloture`, 11) ou `SceneEssaiNegociation.cs` (`VersionNegociation`, 44) et monter la version, jamais la scène à la main.
- **La paille** : refaite par `D:\Blender\Projects\MyRanch\Paturage\Scripts\foin.py`, exportée en `.bytes`. En passant vers Unity (échange y/z), les triangles s'écrivent (a, c, b), sinon les faces sont à l'envers. Le creux : jamais étirer les brins (classe `Creux`, `MaillageBotte.cs`). Son calcul prend 14 ms : il reste sur un autre fil.
- **Les bêtes** : l'animation du corps suit le déplacement réel ; une réaction lente ne se voit pas. Ne pas la faire dépendre de l'activité « Errance » seule : 2 ou 3 bêtes sur 8 vont boire ou manger.
- Unity garde les anciens réglages : une valeur par défaut déjà compilée ne change pas ; pour `ReglagesRanch`, renommer le champ.
- Fichiers en fins de ligne Windows : le `grep` de Git Bash ne les montre pas ; un script qui remplace du texte sur plusieurs lignes doit en tenir compte.
- Les dialogues (supermarché, mise) sont créés seulement s'ils manquent : ensuite ils sont à Benjamin, ne pas les régénérer.
- Le camion de l'abattoir : un virage de moins de 5,4 m de rayon est trop serré.
- Lire les journaux avant de corriger (`Logs/Tests/`) : `cloture.txt`, `deplacements.txt` (lignes « DE PRÈS »), `negociation_boucherie.txt`, `troupeau.txt`, `cavalier.txt`.
- [F3] : voir John de l'extérieur.

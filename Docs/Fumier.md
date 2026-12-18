# Le fumier : la santé des bêtes vient du lieu

Relu le 2026-12-16 (essayé une fois par Benjamin ; depuis : clic gauche et herbe en brins, compilés, **pas encore essayés**). PROTOTYPE, seulement dans la scène de la négociation.

**Pourquoi** (Benjamin) : à part l'eau et le foin, « il n'y a pas vraiment de mécanique » pour entretenir les bêtes. Santé et qualité venaient
toutes les deux de la nourriture. Maintenant : **la qualité = ce qu'elles mangent, la santé = là où elles vivent.** Refusés avant : `GameDesign.md` § 9.

## Comment ça marche

1. **Une fois par jour** (Benjamin), chaque bête fait un tas, entre 7 h et 8 h du matin, puis plus rien jusqu'au lendemain (`heureDesTas`, `etaleSur`) ; il faut dormir pour changer de jour ; à côté d'un tas, il grossit. Vieux de 2 min, il a des mouches.
2. Le pâturage supporte un tas pour 40 m² (niveau 2 : 8 tas). Au-delà, chaque bête perd 5 de santé toutes les 90 s, jusqu'à 35 s au double
   (rougit, chancelle, crie : `Detresse`). Sous la moitié, la santé remonte de 3 par minute (ni faim ni soif).
3. **Fourche** en main (deux mains), **clic gauche** : elle part des hanches et pique là où on regarde (0,2 s), petite secousse de la vue. Un tas au
   bout : les dents se relèvent et l'arrachent ; rien : elle pique le sol et revient. **Une fourchée à la fois** : chargée, clic sur la brouette ou
   le bac (visés à 60 cm près) : elle s'y retourne (seulement au clic, plus [E]) ; ailleurs, elle jette sa charge par terre (`FumierPaturage.Jeter`), un tas à reprendre,
   qui salit le pâturage s'il est dedans.
4. **Le bac à compost** (`BacCompost`, à côté de la barrière) : brouette de fumier, clic gauche (90 au plus), puis foin de la grange, clic (un tiers du fumier ; la
   brouette garde le reste). Fourche vide, clic : 6 coups pour mélanger (le foin entre, le tas s'éclaircit). Il fume 1 min en noircissant. Plus de
   fumée, noir : prêt, on le reprend à la fourche (30 par fourchée). Une fournée à la fois.
5. Brouette poussée dans le pâturage, **clic gauche tenu** : elle s'épand en marchant, sur 3 m de large. Compost : 1 = 3 d'herbe, terre noire. Fumier frais :
   1 = 1 d'herbe, terre jaunâtre, et les bêtes n'y broutent pas pendant 5 min. Une case saturée
   (4 repousses d'avance) ne prend plus rien : il faut avancer, rien n'est gâché.
6. **L'herbe** (`HerbePaturage`) : les brins de la carte (plaques du prefab `HerbeDessinee`), dans des cases de 0,8 m. Les bêtes broutent autour d'elles
   et vont flâner là où c'est vert ; sans herbe sous elles, elles ne baissent plus la tête. Là où on a épandu : terre sombre, puis les brins montent
   de rase à pleine en 2 min avec du compost, en 6 min avec du fumier seul (Benjamin : « plus long que le compost » ; `secondesRepousseFumier`). 6 bêtes vident ce pâturage plein en 7 min (choix de Benjamin ; `partConsommee` 0,214 ; au réglage du jeu, 1 min 30).

## Le code

- `Scripts/Paturage/FumierPaturage.cs` : toute la mécanique et **tous les chiffres** (inspecteur). Posé sur un `Paturage` ; sans lui, rien ne change.
- `Scripts/Paturage/HerbePaturage.cs` : brins, cases, sol coloré case par case, broutage et repousse par endroits ; l'herbe s'aplatit autour des tas, rien
  sous les bacs et râteliers. `Paturage.Herbe` reste LE chiffre lu par le jeu : les cases le suivent (et la repousse du fumier l'augmente). Sans ce
  composant, un pâturage ne change pas. Branché dans `Paturage` (`HerbeLocale`, `HerbeSous`, `PointOuFlaner`) et `Bovin`.
- `TasFumier` (prefab Paturage/TasFumier) : visé sans collider (`Vise`), pour ne gêner ni les bêtes ni le joueur. `FormeFumier` : formes et bruit.
- `Objets/Fourche.cs` (prefab Objets/Fourche, `TypeObjet.Fourche`). Le foin de la grange garde son mini-jeu et sa fourche à lui.
- Le fumier voyage comme un lot : fiche `Nourritures/Fumier` (`TypeNourriture.Fumier`). Une brouette a du foin OU du fumier ; le râtelier le refuse. Le compost
  pareil (`Nourritures/Compost`, `TypeNourriture.Compost`, `Nourriture.PourLaTerre`). Bac : prefab Paturage/BacCompost, tout se règle dessus.
- Branché dans `Interaction` (viseur ouvert sur un tas, épandage), `Brouette` (vider la fourche), `Bovin.ChangerSante`, `Paturage.PousserHerbe`.

## La sauvegarde (2026-12-16, mécanique validée)

`PaturageSauve.fumier` (`EtatFumier` : tas, herbe / engrais / dégoût par case, jour du dernier tas de chaque bête par son numéro), `Partie.bacs` (`EtatBac`,
retrouvé par sa place), fourche comme les autres objets (`fourchesSauvees`, avec sa charge), brouette (déjà sauvée, avec son lot). Ancienne partie : rien ne change.
Essai : fenêtre en direct, « SAUVEGARDE : sauver, puis relancer la partie » ; le journal écrit « SAUVÉ » puis « RELU ». La scène repart à neuf à chaque Play.

## L'essai

« Outils et debug » > **TOUT LANCER : le fumier** (`Editor/Outils/SceneEssaiFumier.cs`, `EssaiFumier`) : un pâturage niveau 2, 6 bêtes, 6 tas,
l'herbe usée. Play direct dans une scène trop ancienne : elle se reconstruit d'abord.
Fenêtre « Fumier : en direct » (« Les bêtes broutent ×5 / ×15 », « Herbe pleine » : voir l'herbe baisser). Journal : `Logs/Tests/fumier.txt`.

## Pas encore

- La négociation avec Sam n'est pas sauvée.
- La fourche n'est pas en vente (pas de prix). La paille des poules, le quad, l'employé. La mécanique et les brins dans les autres pâturages du jeu
  (sur la carte, il faudra enlever les brins du terrain sous le pâturage, sinon les deux herbes se mélangent).

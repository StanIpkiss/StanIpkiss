# Poulaillers : enclos, nids, œufs, mangeoires, ramassage

Dossier : `Assets/Ranch/Scripts/Poulailler/` (`Poulailler`, `Mangeoire`, `RemplissageMangeoire`, `RamassageOeufs`,
`OeufAuSol`). La poule elle-même : `Animaux.md`. Le panier et le sac : `Objets.md`.
Prefabs : `Prefabs/Poulailler/` — PoulaillerPetit, PoulaillerMoyen, PoulaillerGrand (même script ; enclos, cabane,
nids, une mangeoire, un abreuvoir, un coffre, une barrière, une pancarte), Oeuf, CouvertureNid, OeufAuSol,
Mangeoire, MangeoireMoyenne, MangeoireGrande, AbreuvoirPoule (+ Moyen, Grand), BarrierePoulailler.
Générateurs : `ConstructeurPoules`, `ConstructeurGraines`, `ConstructeurAbreuvoirPoule`,
`ConstructeurBarrierePoulailler`, `ConstructeurStockage` (coffre).
Relu le 2026-12-10 (il épouse le relief : voir `Paturage.md` « Sur le relief » ; plus de dalle de béton sous l'enclos) ; 2026-12-08 (vente au PC) ; 2026-11-18 (poulaillers vendus chez Reed) ; avant : 2026-11-17 (journal du ramassage derrière `journalDebug` ; `Plein` compte les œufs qui couvent, poussin à sa place) ; avant : 2026-11-16.

- **Vente** (2026-12-08) : un poulailler acheté se vend au PC (bouton « Vendre ») pour la moitié de son prix, sans poule, sans œuf qui couve, coffre vide ; ses mangeoires et abreuvoirs posés retournent au stock du PC. Voir `Ferme.md` (`Revente`).

## Poulailler

- **Enclos** : rectangle `taille` ; `Contient(position, marge)`, statique `Poulailler.Contenant(position)`,
  `PointAleatoire()` (à 0,4 m du grillage). Liste statique `Tous`.
- **Poules** : `Accueillir(poule)` (faux s'il est plein), `Quitter(poule)`, `MaxPoules` (`maxPoules`, 0 = autant que
  de nids : 2 petit, 4 moyen, 6 grand), `NombreDePoules`, `Poules`, `Plein`.
- **Nids** (`nids`) : chacun garde `oeufsParNid` (3) œufs, posés en triangle. Un œuf pondu = le prefab Oeuf + une
  CouvertureNid (foin et plumes, enfant nommé « Couverture ») à écarter pour le prendre.
  - Ponte : `ReserverNid(poule)` (le plus proche avec de la place, que personne n'a réservé), `LibererNid(poule)`,
    `Pondre(poule, nid)` (nid rempli entre-temps → l'œuf tombe par terre), `PondreAuSol(position)` (prefab OeufAuSol).
  - Lecture : `NidsPleins`, `Oeufs` (dans les nids), `OeufsDans(i)`, `OeufsDuNid(i)`, `Nid(i)`, `IndexDuNid(nid)`,
    statiques `CouvertureDe(oeuf)`, `Degage(oeuf)`.
  - Ramassage : `PrendreOeuf(i, oeuf)` (seulement dégagé), `RemettreOeuf(oeuf, i)` (nid plein → par terre).
  - Les nids ont un collider (pour les viser), ignoré par le corps des poules (`LaisserPasser`).
- **Équipement** : `Mangeoires` et `Abreuvoirs` (ceux du prefab, plus ceux posés par le joueur :
  `AjouterMangeoire(modele, pos, rot)`, `AjouterAbreuvoir(modele, pos, rot)` — vides), `MangeoireUtile(pos, accepte)`,
  `AbreuvoirUtile(pos)`, `Barriere` (+ `BarriereOuverte`, `DevantLaBarriere`, `DerriereLaBarriere`), `Coffre`.
- **Tests / tutoriel** : `oeufsAuDepart`, `AjouterOeufs(n)`, `ViderLesNids()`, menu contextuel « Remplir les nids
  d'œufs » (en Play).

## Couvaison : un œuf devient un poussin (depuis le 2026-10-18)

- C'est le joueur qui décide : **nid vide + un œuf dans le panier en main → [E] « Laisser couver »** (`RamassageOeufs.Interagir` ;
  l'œuf sort du panier, il n'est plus à vendre). Au bout de `minutesEclosion` (2 min de jeu, sur le poulailler),
  `Poulailler.Eclore` détruit l'œuf et fait naître un poussin du prefab `modelePoule` (`Poule.PreparerNaissance` : petit,
  il grandit en `minutesCroissance`, ne pond pas avant). Il entre dans ce poulailler (`Poule.Start`).
- Un nid qui couve ne sert plus à pondre (`ReserverNid` le saute) ; sa fiche dit « Un œuf couve : éclosion dans… ».
- Une poule attrapée ou échappée ne tient plus de place (`Poule.Interagir`, `SortirParLaBarriere` : `Quitter`) ; reposée dans l'enclos, elle la reprend (`Accueillir`, refus si plein).
- Place : `PlacePourCouver` = poules + œufs qui couvent < `MaxPoules` ; sinon « Poulailler plein ». Depuis le 2026-11-17, `Plein` (donc `Accueillir`) compte aussi les œufs qui couvent : une poule posée ne prend plus la place d'un poussin ; à l'éclosion, `Eclore` met le poussin tout de suite dans la liste (place de son œuf). Sans `modelePoule` : un avertissement, pas d'éclosion (ni de couvaison restaurée).
- `modelePoule` est posé sur les trois prefabs par la migration « Mettre à jour les prefabs et les scènes » (étape
  « couvaison des poulaillers ») et par le générateur. Sauvegardé (voir plus bas).
- Les poulaillers se vendent **chez Reed (REED FEED & SUPPLY)** dans la carte principale (2026-11-18, Benjamin : « mets-le dans Reed
  Feed ») : `MenuBoutiqueTutoriel`, `Objet.Poulailler`, vendu d'office là où l'on vend la poule ; rayon « Poulaillers » (petit, moyen,
  grand : 170, 340, 510, `prixPoulaillers`) ; acheté, il va dans le stock de la propriété du PC de Ton terrain (`ZoneRanch.DuJoueur` :
  la zone d'un PC ACTIF ; 2026-11-18, corrigé : la carte a 14 « Zone de ton terrain » et 14 maisons, dont 13 cachées ; il allait dans la
  première zone, que le PC ne lit pas) et s'installe depuis son PC. Pas de « où l'envoyer ? » (l'interface des commerces ne le sait pas : la boutique repasserait
  à l'ancien panneau). Modèles : `Propriete.ModeleDePoulailler(rang)` = la `Propriete` de la scène, sinon `ReglagesRanch.modelesPoulailler`
  (la carte principale n'a pas de Propriete ; rempli tout seul depuis les prefabs à la compilation) ; utilisé aussi par le PC et la
  sauvegarde. Les anciennes scènes : l'agence foncière (`MenuTerrains`, Niveau1) : voir `Ferme.md`. Reste à faire : le poussin n'a pas de modèle propre (la poule en petit).

## RamassageOeufs — mini-jeu, sur chaque nid

- Panier en main, [E] sur un nid qui a des œufs : la caméra se place au-dessus du nid, le curseur apparaît
  (`panier.AuRamassage` le rapproche).
- Clic sur un brin ou une plume (distance à l'écran `rayonClic`, ramenée à 1080 p) : il saute et disparaît.
- Un œuf dégagé : appuyer, le porter sans lâcher (il suit le curseur à la profondeur du panier), relâcher sur le
  panier → `Panier.Recevoir` ; ailleurs, il retourne doucement dans son nid (un œuf ne casse jamais).
- Le panier est à `Panier.positionRamassage` devant la caméra : pendant un mini-jeu, le point de tenue revient à zéro
  (`CorpsJoueur.Update`, 2026-11-16 : le décalage gardé d'avant sortait le panier de l'image). Journal de mesure :
  `Logs/Tests/ramassage_oeufs.txt` (panier dans l'image ou non, point de tenue, ce que touche chaque clic, relâché sur le panier ou à côté ;
  seulement si `journalDebug` est coché sur `RamassageOeufs`, coupé par défaut depuis le 2026-11-17).
- Fin automatique quand le nid est vide ou le panier plein (après `delaiRetour`). [E] repart à tout moment ; un œuf
  encore tenu retourne au nid.

## OeufAuSol

Un œuf pondu par terre (tous les nids étaient pleins) : panier en main, on le vise, [E] → il vole dans le panier.

## Mangeoire

- Un `Lot` de graines ; `contenance` (kg, sur chaque prefab : simple 5, moyenne 10, grande 20 ; une poule adulte
  consomme `kgParMinute` de graines en moyenne (250 g par minute par défaut), la simple se vide en ~5 min avec 4 poules). Au survol : `Etat` (« Mangeoire :
  3,5 / 5 kg de Graines »). `tailleBac` : les graines qui
  tombent au-dessus entrent. `HauteurSurface`, `Retirer(kg)`, `Ajouter(graines, kg)`, `Accepte`, `Pleine`,
  `AuDessusDuBac(point)`, `AGraines`, `Etat` (texte).
- Le niveau affiché suit le vrai en douceur ; le lot vieillit. Les poules qui ont faim viennent picorer autour.

## RemplissageMangeoire — mini-jeu, sur la mangeoire

Sac de graines en main, [E] : la caméra se place de côté et le sac vient au-dessus du bac.
1. **Couper** (si le sac n'est pas encore ouvert) : une ligne en pointillés en haut du sac. Clic gauche maintenu sur un
   bout (l'un ou l'autre), puis suivre la ligne jusqu'à l'autre bout ; la fente se dessine. S'écarter de la ligne
   (`toleranceCoupe`) arrête : on reprend là où la fente s'est arrêtée. Au bout, le haut du sac tombe et le sac reste
   ouvert pour de bon. Sons : `sonDechirure` (en boucle, selon la vitesse), `sonArrachement` (à la fin), amplifiés au-delà
   de 1 par `OnAudioFilterRead` (`amplification`).
2. **Verser** : la souris penche le sac (gauche/droite) et le monte ou le descend (haut/bas). Au-delà de
   `inclinaisonDebut` (65°) les graines coulent, jusqu'à `debitMax` à `inclinaisonPlein` (130°). Elles mettent le temps
   d'une vraie chute : au-dessus du bac elles entrent (si la mangeoire les accepte et a de la place), sinon elles sont
   perdues (message « Les graines tombent à côté ! »). **Au-dessus du bac, le sac ne verse que ce qui peut encore y entrer** (`Mangeoire.Place`, moins les graines déjà en chute) : mangeoire pleine, plus rien ne coule, le sac garde ce qu'il contient (message « Mangeoire pleine : les graines restent dans le sac »).
- [E] : le sac revient en main avec ce qui reste ; vide, il est détruit (et quitte l'inventaire).

## L'abreuvoir siphoïde (AbreuvoirPoule, AbreuvoirPouleMoyen, AbreuvoirPouleGrand)

- Le même modèle à trois échelles (1 ; 1,25 ; 1,5 : `AbreuvoirsPoules` dans `ConstructeurAbreuvoirPoule`) : une cuve
  d'acier brossé (maillage de révolution `Genere/Maillages/CuveSiphon`) sur un collier noir et trois pieds en lame
  galvanisée, une coupelle noire (`CoupelleSiphon`) en dessous, un tube jaune et un flotteur, un bouchon à poignée sur
  charnière en haut. Pieds sans collider ; la cuve et la coupelle en ont un.
- L'avant (où l'on se tient pour verser) est vers -Z du modèle : aucun pied de ce côté ; le bouchon s'ouvre vers +Z.
- Remplir : seau en main, [E] sur l'abreuvoir → la caméra se cale (mini-jeu `Versement`), le curseur apparaît et le
  bouchon (`BouchonAbreuvoir`, sur « CharniereBouchon ») est entouré d'un contour blanc léger ; clic dessus : il
  s'ouvre et la souris reprend le seau, tenu à 8 cm du trou côté joueur ; on vise le trou du haut (le jet y arrive en
  arc). En repartant, le bouchon se referme. Un
  employé l'ouvre pour verser et le referme après.
- L'eau versée va dans la cuve, puis coule par le tube dans la coupelle (filet visible, glouglou) ; les poules boivent
  dans la coupelle, tout autour. Ce qui manque à un abreuvoir déjà siphoïde est ajouté par `CompleterSiphon`.
- Stock et temps de remplissage sur chaque prefab (20, 60, 100 unités au départ). Les prefabs d'avant (des bacs)
  sont transformés sur place par la migration « Ranch > Migrations > Abreuvoirs des poules : siphoïdes » (aussi dans
  « Mettre à jour les prefabs et les scènes »).

## Sauvegarde (2026-11-16)

Poulaillers (achetés recréés), nids (œufs, couvaison), mangeoires et abreuvoirs (posés aussi), œufs par terre et poules sont sauvés :
voir `Systeme.md`. Pour la sauvegarde : `MangeoiresDOrigine`, `AbreuvoirsDOrigine`, `MinutesAvantEclosion(i)`, `RestaurerNids`,
`ModelePoule`, `ModeleOeufAuSol`. Pas sauvé : le contenu du coffre du poulailler.

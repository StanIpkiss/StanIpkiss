# Poulaillers : enclos, nids, œufs, mangeoires, ramassage

Dossier : `Assets/Ranch/Scripts/Poulailler/` (`Poulailler`, `Mangeoire`, `RemplissageMangeoire`, `RamassageOeufs`,
`OeufAuSol`). La poule elle-même : `Animaux.md`. Le panier et le sac : `Objets.md`.
Prefabs : `Prefabs/Poulailler/` — PoulaillerPetit, PoulaillerMoyen, PoulaillerGrand (même script ; enclos, cabane,
nids, une mangeoire, un abreuvoir, un coffre, une barrière, une pancarte), Oeuf, CouvertureNid, OeufAuSol,
Mangeoire, MangeoireMoyenne, MangeoireGrande, AbreuvoirPoule (+ Moyen, Grand), BarrierePoulailler.
Générateurs : `ConstructeurPoules`, `ConstructeurGraines`, `ConstructeurAbreuvoirPoule`,
`ConstructeurBarrierePoulailler`, `ConstructeurStockage` (coffre).
Relu le 2026-10-16.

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

## RamassageOeufs — mini-jeu, sur chaque nid

- Panier en main, [E] sur un nid qui a des œufs : la caméra se place au-dessus du nid, le curseur apparaît
  (`panier.AuRamassage` le rapproche).
- Clic sur un brin ou une plume (distance à l'écran `rayonClic`, ramenée à 1080 p) : il saute et disparaît.
- Un œuf dégagé : appuyer, le porter sans lâcher (il suit le curseur à la profondeur du panier), relâcher sur le
  panier → `Panier.Recevoir` ; ailleurs, il retourne doucement dans son nid (un œuf ne casse jamais).
- Fin automatique quand le nid est vide ou le panier plein (après `delaiRetour`). [E] repart à tout moment ; un œuf
  encore tenu retourne au nid.

## OeufAuSol

Un œuf pondu par terre (tous les nids étaient pleins) : panier en main, on le vise, [E] → il vole dans le panier.

## Mangeoire

- Un `Lot` de graines ; `contenance` (kg, sur chaque prefab : simple, moyenne, grande). `tailleBac` : les graines qui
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
   perdues (message « Les graines tombent à côté ! »).
- [E] : le sac revient en main avec ce qui reste ; vide, il est détruit (et quitte l'inventaire).

## Pas encore fait

L'état des poulaillers n'est pas sauvegardé (œufs, mangeoires, abreuvoirs posés, poules).

# Animaux : bœufs, poules, chien, bêtes sauvages

Dossier : `Assets/Ranch/Scripts/Animaux/` (`Animal`, `Boeuf`, `Poule`, `Chien`, `BeteSauvage`, `IApprivoisable`).
Prefabs : `Prefabs/Animaux/` (Boeuf, Poule, Chien, Niche, TaureauNoir). Les animaux de `Prefabs/Decor` (VacheDecor,
PouleDecor…) sont des maquettes sans script.
Relu le 2026-10-16.

## Animal — base commune (Boeuf, Poule)

- `CharacterController` obligatoire : un vrai corps qui bute sur les clôtures et les autres bêtes.
- Jauges `Soif`, `Faim`, `Sante` (0 à 100, abstraites : chaque espèce les tient).
- **Qualité d'élevage** `Qualite` (0–100) = moitié la moyenne des jauges sur toute la vie (`SuivreJauges(minutes)`),
  moitié la note moyenne de ce qu'elle a mangé (`NoterRepas`). Niveau : `ReglagesRanch.NiveauElevageDe` (excellent
  > 90, bon ≥ 70, moyen > 50, sinon mauvais). Non sérialisé : un veau repart de zéro.
- **Santé** : `SanteGagnee(minutes, seuilBienNourri, perte, gain)` : perte si soif OU faim à 0 ; gain si les deux sont
  au-dessus du seuil ; plus l'effet de la nourriture (Positif tant qu'elle en mange ; NegatifALaLongue si c'est sa
  seule nourriture depuis `minutesAvantEffetNegatif`).
- **Poids** : `PoidsPris(gainBrut, poids, poidsMax)` = gain × (1 − (poids/max)²) : vite au début, jamais au-delà.
- Déplacement : `Avancer(cible, vitesse)` (ralentit tant qu'elle n'est pas tournée vers la cible, compte
  `tempsBloque`), `Bloquee()` (bloquée 1,5 s → elle change de but), `Regarder(point)`.

## Boeuf — vache ou taureau (prefab Animaux/Boeuf)

Implémente `IInteractif`, `ICibleLasso`, `IApprivoisable`.

### Identité
- Un prefab pour les deux sexes (`sexe`) : `cornes` (taureau) ou `pis` (vache). `statsVache` (poidsMax 600, faim ×1)
  et `statsTaureau` (750, faim ×1,2 : mange et grossit plus).
- Nom et robe tirés du numéro d'arrivée (`Paturage.AttribuerNumero()`, remis à zéro à chaque Play) : listes de noms
  masculins/féminins, 5 robes. Taille = √(poids / poidsDepart) : on voit ses bêtes profiter.
- Âge en minutes ; `AgeMois` = minutes × 60 / `secondesParMois`. Adulte si âge ≥ `minutesCroissance`. Un veau naît à
  `poidsNaissance` et grossit × `multiplicateurCroissanceVeau`.

### Le temps
- Évolue sur `paturage.DeltaMinutes` (l'horloge de son pâturage) : soif et faim baissent, santé, âge, qualité. Figé
  dans la remorque. Sans pâturage, il rejoint le plus proche.

### Le comportement (machine à états `Activite`)
Errance, VersAbreuvoir, Boit, Broute, VersRatelier, MangeFoin, Conduite, Menee, Transportee, VersLaBarriere, Sort,
Echappee.
- **Errance** : un point du pâturage joignable tout droit (SphereCast), une pause aléatoire (`pauseErrance`), et à
  chaque nouveau but une tentative d'évasion possible.
- **Priorités** (`ChoisirActivite`) : soif < `seuilSoif` → abreuvoir, même vide pour l'y attendre (sauf s'il est vide
  et qu'elle a faim avec de quoi manger) ; faim < `seuilFaim` → brouter si herbe ≥ 1, sinon le râtelier s'il a du foin.
- Elle va au point **rempli le plus proche** (`Paturage.AbreuvoirPour`, `RatelierPour`) et change d'avis en route si un
  autre devient nettement meilleur (marge 1,5 m). Places : `Abreuvoir.PlacePour` / `Ratelier.PlacePour` ; elle ne boit
  ou ne mange qu'au bord (première rangée), les autres attendent derrière.
- **Boire** : retire `eauParPointDeSoif` d'eau par point ; rassasiée à 98 ; la queue remue (et 3 s après).
- **Brouter** : l'herbe s'use dans `Paturage`, brouter ne fait que nourrir. **Foin** : vide le râtelier au rythme de
  `FoinRatelierParPointDeFaim` (un râtelier plein dure `minutesRatelierPourUneBete` pour une bête).
- `Manger(nourriture, unites)` : faim + valeur nutritive, note, poids.
- **Accourir** : `Paturage.EauVersee` → celles qui ont un peu soif (< `seuilAppelEau`) ; `FoinDepose` → seulement si le
  pâturage est épuisé et faim < `seuilAppelNourriture`.

### Reproduction (`Reproduire`)
Vache adulte bien nourrie + taureau adulte bien nourri et libre dans le même pâturage + de la place pour le veau
(occupants + veaux à naître < capacité) → pleine pour `minutesGestation`. Naissance (`MettreBas`) : copie d'elle-même,
sexe au hasard, `DernierVeau`. Puis repos `minutesReposApresNaissance`. Rien pendant qu'elle est avec le joueur.

Drapeaux statiques (posés par l'ancien tutoriel de Walt) : `ReproductionNaturelle`, `GestationEnPause`, `Immortelles`
(santé jamais sous 1), `EvasionsPossibles`.

### Avec le joueur
- **Licol** : [E] « Prendre X au licol » → `Menee` : elle suit à 2,5 m, plus vite si elle est distancée (jusqu'à
  10 m/s). [G] `Lacher()` seulement dans un pâturage qui a de la place (`PasDeLacher()` donne la raison) ; elle y vit
  alors.
- **Remorque** : `MonterDans(remorque, place)` (enfant de la place, collision ignorée avec le pick-up) ; [E] sur elle →
  `Remorque.Decharger` → `DescendreA` (de nouveau au licol).
- **Lasso** : `PeutEtreAttrapee` = pas sauvage et libre ; `Attraper` → Menee ; clic droit → lâchée si possible, sinon
  échappée.
- **Chien** : `Conduire(cible)` suit `paturage.CheminVers(cible)` (ou `cible.CheminDepuisDehors()` si elle est
  échappée), avec des étapes larges ; à l'arrivée elle change de pâturage.

### Évasion
Une barrière de son pâturage est ouverte (`BarriereOuverte()`) : à chaque nouveau but, chance `chanceEvasion` → devant
la barrière → derrière → **Echappee** : elle erre dans `rayonEchappee` autour de la sortie, jamais dans un pâturage,
sans boire ni manger (ses jauges baissent quand même). Elle ne rentre pas seule : licol, lasso ou chien. Pas pendant
que le chien travaille (`Chien.AuTravail`).

### Création et sauvegarde
- À appeler juste après `Instantiate`, avant `Start` : `PreparerNaissance(sexe)`, `PreparerAchat(sexe, veau, mains)`
  (déjà au licol), `PreparerRestauration(sauvee, paturage)`, `PreparerPaturage(p)`.
- `Sauver()` → `BeteSauvee` (une bête menée, transportée, conduite ou échappée est sauvée à un point de son pâturage).
- `Teleporter(position, rotation)` : son pâturage a été déplacé au PC.
- `Description` : « Veau mâle », « Vache · pleine, naissance dans 2 min 30 », « ÉCHAPPÉE… », « Taureau sauvage ».
  Fiche affichée en la regardant (InterfaceJeu).
- Sauvage (composant `BeteSauvage`, case cochée) : Boeuf ne fait plus rien (sauf sa taille) ; `Apprivoiser(mains)` →
  rejoint le pâturage le plus proche, menée au bout du lasso ; `DevenirSauvage()` → quitte le joueur et son pâturage.

## Poule (prefab Animaux/Poule)

Tous ses réglages sont sur le prefab (pas dans ReglagesRanch, sauf la note des nourritures et `secondesParMois`).
- Vit dans un `Poulailler` : le champ, sinon celui qui la contient au lancement. Poulailler plein → elle n'y est pas
  comptée, flâne et ne pond pas.
- Évolue sur `Temps.MinutesEcoulees` : soif lente (600 s de pleine à vide), faim (120 s), santé, âge (`estNee` coché =
  poussin ; poule à `minutesCroissance` 20 min, taille de `tailleNaissance` à 1 selon le poids).
- **Ponte** : un compte à rebours `minutesEntrePontes` (3 min) qui n'avance que si elle est adulte, bien nourrie, dans
  son poulailler, ni échappée ni tenue. Prêt → `ReserverNid` (le plus proche avec de la place, pas réservé) → y va →
  `secondesDansLeNid` → `Poulailler.Pondre`. Tous les nids pleins → elle pond par terre (`PondreAuSol`).
- Soif < seuil et un abreuvoir du poulailler a de l'eau → elle va boire ; faim < seuil et une mangeoire a des graines
  qu'elle accepte (`nourrituresAcceptees` : Graines, Foin) → elle picore. Elle se place au bord (`PlaceAuBord`), jamais
  dessus ; `marcheMax` bas (stepOffset) pour ne pas y grimper, et elle redescend si elle est perchée.
- Manger : `UnitesVoulues` (proportionnel à son poids : `rationParKg`), `Manger`, poids (`vitessePrisePoids`, max
  `poidsMaxAdulte`) ; boire : `eauParPointDeSoif`.
- **Évasion** par la barrière ouverte (`chanceEvasion` 0,25) → échappée : erre près de la sortie, ne mange, ne boit ni
  ne pond plus, ne revient pas seule.
- **Dans les bras** : [E] « Attraper » (mains vides exigées) → enfant de la caméra (`mains.PouleTenue`) ; [G]
  `Poser(joueur)` : dans un poulailler qui a de la place, elle y vit ; dehors, elle est échappée.
- Fiche : `Ponte` (« Œuf dans 1 min 20 », « Va pondre »…). Pas sauvegardée.

## Chien (prefab Animaux/Chien, niche Animaux/Niche)

- Au pied : il reste tant que le joueur est à moins de `distanceRappel` (8 m), sinon il le rejoint ; si le joueur
  quitte les `zonesRanch` (Bounds), il rentre à sa `niche`.
- Ordre : regarder un pâturage + [C] (voir Interaction), ou [E] sur lui (le pâturage le moins occupé).
  `MenerTroupeau(cible)` : toutes les bêtes à mener (pas sauvages, pas avec le joueur, pas déjà dedans — sauf les
  échappées), s'il y a la place (`AssezDePlace`) ; il ouvre la barrière de la porte de chaque pâturage concerné, court
  derrière le troupeau, lance `Conduire` sur chaque bête, puis referme quand tout le monde est arrivé.
- `Chien.AuTravail` (statique) : vrai pendant ce temps (pas d'évasions).
- Il traverse tout : pas de CharacterController, déplacement direct de la position.
- Pas de chien dans la carte principale (`avecChien: false`) ni dans le tutoriel de Stanley.

## BeteSauvage + IApprivoisable

- Composant sur les prefabs Boeuf, Cheval et TaureauNoir, avec une case **`sauvage`** (décochée sur les prefabs : une
  bête à quelqu'un, le composant ne fait rien). Se coche et se décoche en Play pour tester (`DevenirSauvage` /
  `Calmer`).
- Sauvage :
  - **Flane** sur son territoire (sa position quand elle devient sauvage, `rayonTerritoire`) ;
  - **Fuit** si le joueur approche (`distanceFuite`) : plusieurs fois par seconde, elle choisit parmi
    `directionsEssayees` la meilleure (loin du joueur, espace libre par SphereCast, retour vers le territoire, pas de
    demi-tour brusque) ;
  - **SeDebat** au lasso : le mini-jeu.
- **Mini-jeu du lasso** : `maitrise` part de `maitriseDepart` (0,35) ; +`gainParClic` par clic gauche ;
  −`perteParSeconde` ; ruades régulières (bond, −`perteRuade`, secousse de la caméra) ; elle tire sur la corde et
  entraîne le joueur à pied (`entrainement`). À 0 elle se libère et fuit ; à 1 elle est maîtrisée : case décochée, puis
  `IApprivoisable.Apprivoiser(mains)` (Boeuf : une bête du ranch menée au lasso ; Cheval : il se laisse monter, la
  corde revient).
- Donne `Vitesse` et `VitesseLacet` à l'animation de l'espèce (le cheval galope en fuyant), `Agitation` (la main qui
  tient le lasso tremble), `Maitrise`, `SeDebat`.
- Bac à sable : un taureau, une vache, un cheval et le taureau noir sauvages au nord-est (`ConstructeurBetesSauvages`).
- Non sauvegardées : elles reviennent sur leur territoire au rechargement.

# Animaux : bœufs, poules, cervidés, bêtes sauvages

Relu le 2026-12-18 (tout passe par le lasso, corde visible `CordeMenee` ; le suivi sur la TRACE du joueur, en file ; recul quand il revient sur elle ; la marque au fer : `Marquage.md`) ; 2026-12-17 (une génisse est adulte en 10 min au lieu de 30, demandé par Benjamin ; taurillon 5 min) ; 2026-12-10 (rythme de la vente : une ponte par minute, 1 mois de bête = 2 min ; prix des adultes corrigés) ; 2026-12-07 (reproduction lancée par le joueur dans la colonne des actions, plus automatique ; une bête LIVRÉE à un client, `Bovin.Livrer` (CommandesBetes.md) : plus au joueur, ni sauvée ni comptée, ni licol ni lasso, reste dans l'enclos de livraison ; le van : la bête y va seule et sort à reculons ; écart au licol compté jusqu'au bout du corps ; la colonne des actions pour suivre et lâcher, plus de [G]) ; 2026-11-17 (audit : `Joueur.Actuel` lu à l'usage par `Cervide` et `BeteSauvage`, véhicule détruit testé par la poule) ; avant : 2026-11-12 (fiche allégée : historique retiré).

- Code : `Assets/Ranch/Scripts/Animaux/` (`Animal`, `Bovin`, `Veau`, `Poule`, `PouleAnimation`, `BeteSauvage`, `IApprivoisable`, `Detresse`, `SonsBetes`, `Cervide` ; `Bruits` : voir `Docs/Peur.md`).
- Prefabs : `Prefabs/Animaux/` (Bovin, Vache, Taureau, Veau, Poule, TaureauNoir, Cerf, Biche, Wapiti). Ceux de `Prefabs/Decor` (VacheDecor, PouleDecor…) sont des maquettes sans script.
- Le cheval a sa propre fiche (`Chevaux.md`, `Elevage.md`).

## Animal : base commune (Bovin, Poule)

- `CharacterController` obligatoire : un vrai corps qui bute sur les clôtures et les autres bêtes.
- Jauges `Soif`, `Faim`, `Sante` (0 à 100). `Animal.Rassasiee` = 98, partagé.
- **Actions** : `Animal` est un `IActionsColonne` (la colonne de [E], `ChoixActions`). Son « État » est SUPPRIMÉ (2026-11-14 ; Benjamin : « on peut le voir via la pancarte ») : une vache ou une poule n'a que son action habituelle. `Jauges()` (orange sous `SeuilEtat`) reste pour les jauges du cheval monté.
  **C'est le seul endroit où l'on voit son état** : plus de fiche en visant la bête (retirée). Poids, âge, qualité, naissance prévue, et pour un veau « Adulte dans m:ss » (`MinutesAvantAdulte`, 2026-12-07) : sur la pancarte du pâturage (`FichePancarte`).
  [E] fait son action tout de suite (une seule action : pas de colonne) ; plus d'action au relâché de la touche (c'était à cause de la roue).
- **Qualité** (0-100) = moitié moyenne des jauges sur la vie (`SuivreJauges`), moitié note moyenne des repas (`NoterRepas`). Niveau : `ReglagesRanch.NiveauElevageDe` (excellent > 90, bon ≥ 70, moyen > 50, sinon mauvais). Non sérialisée.
- **Santé** : `SanteGagnee(...)` : gain si soif et faim au-dessus du seuil, plus l'effet de la nourriture (Positif ; NegatifALaLongue si seule nourriture depuis `minutesAvantEffetNegatif`).
  Privation : `perte` (5) d'un coup toutes les `secondesPerteUneJaugeVide` (60 s) si soif OU faim à 0, toutes les `secondesPerteDeuxJaugesVides` (30 s) si les deux. **Pas de mort** : à 0 elle y reste (et crie).
- **`Detresse`** (sur chaque prefab, ajoutée au lancement si elle manque) : à chaque perte de santé, flash rouge (`couleurFlash`, `forceFlash`, `dureeFlash`, MaterialPropertyBlock sur `_BaseColor`), chancelle tête basse (`angleChancelle`, `dureeChancelle` ; seulement libre), cri plaintif (`cri` Auto : meuglement / caquètement, fabriqués par code dans `SonsBetes`).
- **Poids** : `PoidsPris(gain, poids, max)` = gain × (1 − (poids/max)²).
- Déplacement : `Avancer(cible, vitesse, tolerance = 0,15)`, `Bloquee()` (1,5 s → change de but), `Regarder(point)`.
- **Repas, logique commune `PointDeBouche(emprise, depuis, enfoncement, hauteur)`** : la bête mange à un point précis de la nourriture (le plus proche sur l'emprise, enfoncé vers le centre, à la hauteur du contenu). Chaque espèce donne sa portée de bouche et son enfoncement ; elle se place à `portée − enfoncement` du bord, tolérance 4 cm ; la hauteur règle l'animation (sol ou bac).
  Appliqué à la poule. Les bœufs gardent `Abreuvoir.PlacePour` / `Ratelier.PlacePour` (`distanceBete`) : **à passer sur cette logique quand ils auront leur modèle animé.**

## Bovin : vache ou taureau

Implémente `IInteractif`, `ICibleLasso`, `IApprivoisable`, `ITenuParCheval`. Registre `Bovin.Toutes` (ne pas créer/détruire de bête en le parcourant : copier la liste d'abord).

### Réglages
- **Trois prefabs, un composant `Bovin`** (`sexe` ; `cornes` taureau, `pis` vache). **Vache** et **Taureau** ont leurs réglages sur le prefab : `poidsNaissance`, `poidsAdulteDepart`, `poidsMax`, `minutesCroissance`, `secondesFaimPleineAVide`, `secondesSoifPleineAVide`, `kgFoinParMinute`, `minutesGestation`, `minutesRepos`.
  Dans `ReglagesRanch` reste seulement le commun (seuils soif/faim/appel, vitesses, valeurs de départ, santé, `multiplicateurPrisePoids`, `multiplicateurCroissanceVeau`).
- Prix sur le prefab : `prixAchatAdulte`, `prixKgAbattoir`, `prixKgBoucher` (relu sur les prefabs le 2026-12-10 : vache 1 100 €, taureau 1 500 €, tous deux 1,9 €/kg à l'abattoir et 2 €/kg au boucher ; prefab Bovin 2 000 €). Prix du **veau** (achat, abattoir, prix fixe) sur le prefab Veau (composant `Veau`, champ `veau` des trois prefabs). Poule : `prixAchat` (40 €).
- Valeurs de départ : vache 60 / 250 / 600 kg, 10 min de croissance (2026-12-17), 225 s de faim, 300 s de soif, 26,7 kg/min de foin, 1,1 min de gestation, 5 min de repos ; taureau 750 kg, 187,5 s de faim, 32,04 kg/min.
- Piège : le prefab Bovin d'origine (et les bêtes déjà posées en Bovin) a les valeurs de la vache ; un « taureau » posé en Bovin reste une vache tant qu'il n'est pas remplacé par le prefab Taureau.
- `ModelePour(sexe)` (`modeleVache` / `modeleTaureau`) donne le bon prefab : naissances, marché (`MenuMarche`), sauvegarde, tutoriel.
- Nom et robe tirés du numéro d'arrivée (`Paturage.AttribuerNumero()`) : 5 robes. Taille = √(poids / poidsAdulteDepart). `AgeMois` = minutes × 60 / `secondesParMois` (120 depuis le 2026-12-10, avant 60 : 1 mois = 2 min ; un veau acheté a 12 mois en 24 min). Un veau grossit × `multiplicateurCroissanceVeau`.

### Temps et comportement
- Évolue sur `paturage.DeltaMinutes`. Figé dans la remorque. Sans pâturage, il rejoint le plus proche.
- **Sans aucun pâturage dans la scène** (carte principale) : `ResterDehors()` / `VivreSansPaturage()` : flâne sur place, jauges et âge figés ; licol, poussée, lâcher marchent ; rejoint un pâturage dès qu'il en existe un.
- Machine à états `Activite` : Errance, VersAbreuvoir, Boit, Broute, VersRatelier, MangeFoin, Conduite, Menee, Transportee, VersLaBarriere, Sort, Echappee.
- Priorités (`ChoisirActivite`) : soif < `seuilSoif` → abreuvoir (même vide, sauf si faim et de quoi manger) ; faim < `seuilFaim` → brouter si herbe ≥ 1, sinon râtelier avec foin.
- Va au point **rempli le plus proche** (`Paturage.AbreuvoirPour`, `RatelierPour`), change d'avis si un autre est meilleur de 1,5 m. Ne boit/mange qu'au bord, les autres attendent derrière.
- Boire : `eauParPointDeSoif` par point. Brouter : l'herbe s'use dans `Paturage`. Foin : `kgFoinParMinute` par minute de faim perdue. `Manger(nourriture, unites)` : faim, note, poids.
- Accourir : `Paturage.EauVersee` (soif < `seuilAppelEau`) ; `FoinDepose` (seulement si pâturage épuisé et faim < `seuilAppelNourriture`).

### Reproduction : lancée par le joueur (2026-12-07, plus rien d'automatique)
- **Colonne des actions** d'une vache ou d'un taureau libre (`ActionsColonne`) : « Reproduire avec X », X = le partenaire prêt le plus proche du même pâturage. Grisée avec la raison (`RefusReproduction`) : pas dans un pâturage, veau, déjà pleine, se remet du vêlage, soif ou faim (≤ `seuilBienNourri`, pour elle ET le partenaire), déjà avec un autre, plus de place (bêtes + veaux à naître ≥ capacité), pas de partenaire adulte, tutoriel (`ReproductionPermise` faux).
- **En jeu** (activité `Reproduction`) : la vache attend sur place ; le taureau va derrière elle (la contourne s'il est devant ou à côté), dans son axe, puis reste tourné comme elle `secondesEnsemble` (6 s, prefab Vache) → pleine `minutesGestation`. Pas arrivé en `secondesPourRejoindre` (40 s) : abandon. L'un pris au licol/lasso, poussé par le joueur, vendu, changé de pâturage : les deux reprennent leur vie. Chaque étape dans la console (« Ranch : reproduction… »).
- `AvancerGestation` : gestation puis `MettreBas` (prefab du sexe tiré, `ModelePour`), puis repos `minutesRepos`. En pause pendant qu'elle est avec le joueur. Gestation et repos sont sauvés ; une reproduction en cours (quelques secondes) ne l'est pas : au chargement, elle est à relancer.
- Drapeaux statiques (tutoriel) : `ReproductionPermise`, `GestationEnPause`, `Immortelles` (santé ≥ 1), `EvasionsPossibles`.

### Avec le joueur
- **Colonne des actions (2026-12-07, Benjamin : « une roue pour que la bête nous suive, et annuler ; pour qu'elle arrête, pas le G »)** :
  `ColonneMemeSeule` vrai : [E] sur la bête ouvre TOUJOURS sa colonne (`ChoixActions`), sa ligne « Retour » annule. Libre : « Faire
  suivre X » ; elle le suit : « Lâcher X ici » (dans un pâturage, elle y vit) ou « Laisser X ici » (dehors) ; aussi « Faire descendre X »
  (remorque), « Reprendre X ». **[G] ne lâche plus la bête** (`Interaction`) ; le clic droit du lasso, si.
- **Licol** (le mot du code ; aucun objet : [E] suffit) : `Menee` (suit jusqu'à 10 m/s si distancée). Menée par le joueur (2026-12-07, « elle reste collée à moi ») : elle garde
  `ecartMenee` (2,5 m, sur le prefab) entre lui et le BOUT de son corps (`EcartAuCorps` : le bout du modèle visible, museau ou croupe,
  mesuré une fois sur ses rendus ; pas les colliders, plus courts de ~0,6 m que la tête), repart au-delà de +0,4 m ; avant, 2,5 m entre
  les centres (~1 m devant sa tête). **Depuis le 2026-12-18** (Benjamin : « elle me suit hyper mal, elle prend pas en compte la navigation ;
  quand je recule, elle va tout droit ») : elle marche sur la **trace** du joueur (`Mains.Trace` : un point tous les 40 cm, la partie
  refaite coupée quand il revient sur ses pas), **en file** (plus par rangs de trois) : la 1re à `ecartMenee` de lui, chaque suivante une
  longueur de bête + `ecartFile` (1 m) plus loin ; elle vise 1,5 m plus loin sur la trace (`SuivreLaTrace`). Il revient sur elle : elle
  s'arrête ; à moins de `ecartRecul` (1,3 m) de son museau, elle recule face à lui. Journal : `Logs/Tests/suivre.txt` ; essai : « Négocier :
  en direct » → « SUIVRE : 3 bêtes me suivent, devant les granges ». **Tout passe par le lasso (2026-12-18**, Benjamin : « que ça passe par le lasso ») : [E] « Faire suivre »
  reste toujours (Benjamin : « je veux toujours qu'il y ait l'interaction où je peux faire suivre ») ; une bête du ranch attrapée (à pied) garde sa fiche, puis après `delaiCorde` (1,5 s, sur
  `Lasso`) la boucle revient dans le rouleau et la bête suit avec une **corde visible** de son cou à la main gauche (`CordeMenee`, ajoutée
  par `Prendre`). **Une seule bête à la fois** (Benjamin : « pas du tout fan de pouvoir attraper plusieurs bêtes en même temps ») : tant
  qu'une bête suit, le lasso ne se relance pas. Clic droit avec le lasso roulé : lâche la dernière ; [E] sur une bête qui
  suit : la lâche tout de suite (plusieurs : colonne, « Lâcher toutes »). Pâturage, enclos, van : inchangés (sur `BetesMenees`). Essai : « LASSO : le lasso en main, 3 bêtes libres devant moi ». Le lasso tenu (cavalier,
  bête sauvage) tire toujours en ligne droite. Cheval et PNJ qui la mènent : toujours 2,5 m entre les centres. « Lâcher / Laisser X ici » (colonne) `Lacher()` : dans un pâturage elle y vit (refusé s'il est plein, `PasDeLacher()`) ; dehors `LaisserIci` → Echappee autour de ce point, `laissee` vrai, compte toujours pour son pâturage. Clic droit du lasso : pareil.
- **Remorque** : `MonterDans(remorque, place)` ; [E] sur elle → `Remorque.Decharger` → `DescendreA` (au licol).
- **Van** (2026-12-07) : `EntrerDansVan(van, place)` : activité `Van`, étapes Approche (au pied de la rampe, avec son corps ; bloquée
  `DureeBlocageMax`, elle passe sans corps) → Tourne → Monte (dans le repère du van, hauteur et pente lues sous ses pattes :
  `Remorque.HauteurSol`) → `Transportee` à sa place. [E] sur elle, « Faire sortir X » → `SortirDuVan` : Recule le long du même axe,
  puis elle suit le joueur (`Prendre`), ou reste là s'il mène déjà une bête. Pendant le chemin : ni [E], ni rabattage ; le chemin et
  la longueur du modèle (`BoutAvantMetres`, `BoutArriereMetres`) sont dans le journal de la vente des bêtes. Détails : `Vehicules.md`.
- **Lasso** (2026-12-17) : `PeutEtreAttrapee` = pas sauvage et libre ; `Attraper` → Menee, même si d'autres bêtes suivent déjà. Au bout
  de la corde (`Lasso.QuiTient`), elle reste où elle a été prise et ne vient que tirée (`AuBoutDeLaCorde`). Sa colonne : « Faire suivre X »
  (`Lasso.Detacher` : la corde revient, elle suit) ou « Relâcher X » (`EnleverLeLasso`).
- **Conduite (tutoriel)** : `Conduire(cible)` suit `paturage.CheminVers(cible)` ou `cible.CheminDepuisDehors()`.

### Évasion
- Barrière ouverte (`BarriereOuverte()`) : à chaque nouveau but, chance `chanceEvasion` → sort → **Echappee** dans `rayonEchappee` autour de la sortie, sans boire ni manger (jauges qui baissent). Ne rentre pas seule : licol, lasso ou rabattage.

### Création et sauvegarde
- Juste après `Instantiate`, avant `Start` : `PreparerNaissance(sexe)`, `PreparerAchat(sexe, veau, mains)`, `PreparerRestauration(sauvee, paturage)`, `PreparerPaturage(p)`.
- `Sauver()` → `BeteSauvee` (menée, transportée, conduite ou échappée : sauvée à un point de son pâturage). `Teleporter(...)` : pâturage déplacé au PC.
- `Description` existe encore mais n'est plus affichée (fiche retirée).
- Sauvage (`BeteSauvage` coché) : Bovin ne fait plus rien ; `Apprivoiser(mains)` → pâturage le plus proche, menée au lasso ; `DevenirSauvage()`.

## Rabattage : le joueur pousse les bêtes (`Bovin.Rabattre`)

Le chien (script, prefab, niche, [C]) est **supprimé** : c'est le joueur qui guide. Réglages : section « Rabattage (le joueur oriente les bêtes) » de `ReglagesRanch`.
- Le joueur qui **avance** (à pied > 1 m/s, ou à cheval) vers une bête **libre** : elle se tourne vers lui (réaction 0,5 s, variable), puis trotte à l'opposé. Zones `rayonFuitePied` 7 m / `rayonFuiteCheval` 13 m ; trot `vitesseTrotPied` 2,8 / `vitesseTrotCheval` 4,8 (plus lent que le pas du joueur), accélération douce. Le cheval en séance de troupeau agrandit la zone (`SeanceTroupeau.bonusRabattage`).
- **Elle ne choisit pas seule de passer la barrière.** Seul coup de pouce : à moins de 7 m de l'issue, poussée à ±70° de sa direction, elle se laisse aller vers le passage. Coupé 15 s après un changement de pâturage.
- **Le troupeau suit** (voisine qui fuit → part aussi, jusqu'à 1,6 × le rayon), s'écartent les unes des autres, alignent leur direction.
- Contourne les obstacles (9 directions testées), tourne à 260°/s.
- **Sifflet** : `toucheSifflet` (U), à pied ou à cheval, seulement si une barrière est ouverte. Les bêtes à moins de `porteeSifflet` (60 m) vont seules à l'issue pendant `dureeSifflet` (15 s) (`Bovin.Siffler`, `Interaction.Siffler`) ; pâturage visé choisi une fois (`siffletCible`). Pas de son pour l'instant.
- Debout ou en menant une bête au licol, le joueur ne pousse pas.
- Entrée dans un autre pâturage : elle y vit (`ChangerDePaturage`) s'il reste de la place ; sinon errance d'échappée. Pas d'état sauvegardé à part.

## Poule (prefab Animaux/Poule)

Tous ses réglages sont sur le prefab (sauf la note des nourritures et `secondesParMois`).
- Vit dans un `Poulailler` (le champ, sinon celui qui la contient). Poulailler plein → pas comptée, flâne, ne pond pas.
- Évolue sur `Temps.MinutesEcoulees` : soif 600 s, faim 120 s. Âge : `estNee` coché = poussin ; adulte à `minutesCroissance` (**4 sur le prefab**) ; taille linéaire de `tailleNaissance` à 1.
- **Ponte** : compte à rebours `minutesEntrePontes` (prefab : 1 min depuis le 2026-12-10, avant 0,5 ; défaut du code 3) si adulte, bien nourrie, dans son poulailler, ni échappée ni tenue → `ReserverNid` → `secondesDansLeNid` → `Poulailler.Pondre`.
  Nids pleins → `PondreAuSol` (délai `minutesEntrePontesAuSol`, 0 = le même) ; `pondParTerre` décoché : elle attend un nid libre.
- Boire/manger : abreuvoir avec eau, mangeoire avec ce qu'elle accepte (`nourrituresAcceptees` : Graines, Foin). Se place au bord, jamais dessus (`marcheMax` bas ; redescend si perchée).
- Manger : sous `seuilFaim` (60) elle mange jusqu'à 98 (`secondesPourManger`). Consommation moyenne `kgParMinute` (0,25 adulte, poussin au prorata). La mangeoire ne perd que quand une poule y mange.
  Poids : `vitessePrisePoids`, max `poidsMaxAdulte` ; si on change `kgParMinute`, changer `vitessePrisePoids` à l'inverse.
- **Piège eau** : `eauParPointDeSoif` = 0,03 L (sur le prefab). Elle boit dans `Abreuvoir.EauABoire` (coupelle de 2 L du siphoïde) : une valeur forte (1 L) vide la coupelle en une gorgée, sa soif ne remonte jamais.
- Évasion par la barrière ouverte (`chanceEvasion` 0,25) : erre près de la sortie, ne mange, ne boit, ne pond plus, ne revient pas seule.
- **Dans les bras** : [E] Attraper (mains vides) → `mains.PouleTenue`, enfant de `mains.PointDeTenue` (`positionDansLesBras`) ; [G] `Poser(joueur)` : dans un poulailler avec de la place elle y vit, sinon échappée.
- **Remorque / camionnette** : poule dans les bras, viser le véhicule, [E] → `Poule.MonterDans(ITransportePoules…)` (`Remorque`, `Camionnette` : `poulesMax` 4, `placesPoules` optionnel). Immobile, jauges figées ; [E] la reprend. Pas sauvegardé.
- `Ponte` (texte) n'est plus affiché. Pas sauvegardé.

### Modèle animé de la poule (`Assets/Ranch/Modeles/Poule/`)
- `Poule.fbx` (rig Generic, 11 os, texture `Poule_Couleur.png`), fait sous Blender (`D:\Blender\Projects\MyRanch\Animals\Poule\`, `export_unity.py`). **Ne pas renommer les clips** (leur identifiant en dépend).
  Clips : `hen_idle`, `hen_walk` (~0,38 m/s), `hen_eat` (sol), `hen_eat_raised` (bac, bec à ~15 cm), et raccords (`hen_idle_to_eat` / `hen_eat_to_idle` ne servent plus).
- `Poule.controller` : `Vitesse`, `HauteurRepas` (float), `Mange` (bool). Marche si `Vitesse` > 0,1. Manger = arbre de mélange sur `HauteurRepas` (`hen_eat` à 0, `hen_eat_raised` à 0,15), fondus de 0,25 s.
- Dans le prefab : nœud « Modele » (FBX, échelle 0,5, vers +Z, matériau URP `PouleModele`, `Animator`) ; les anciens cubes sont cachés sous « Ancien modele (cubes) ». Piège : le champ `tete` de `Poule` pointe la tête des cubes cachés, `AnimerTete` tourne dans le vide.
  Les migrations qui ont réglé le contrôleur et posé le modèle n'existent plus : si le prefab Poule est recréé par `ConstructeurScene`, il repasse en cubes.
- `PouleAnimation` : envoie `Vitesse` (mesurée, 0 dans les bras) et `Mange`. `EnTrainDeManger` : mangeoire, abreuvoir, ou une pause de flânerie sur deux (`picoreEnPause`).
  `HauteurRepas` (`PointDeBec`, recalculé 5 fois/s max) : hauteur du point picoré ramenée à une poule adulte.
- Réglages : `porteeBec` (0,36 m), `enfoncementBec` (0,07 m), `distanceAuBord`. **Une place par poule** (`PlaceAuBord`) : 24 places sur le pourtour, une place prise par une autre poule à moins de `LargeurPoule` (0,34 m) ; la plus proche libre, sinon la moins proche des autres.
- Marche jouée jusqu'à `accelerationMax` (2,2) fois plus vite au-delà de `vitesseDeMarche` (0,19 m/s) : à 0,7 m/s les pieds glissent encore un peu.
- À faire : refaire les photos du magasin (`PhotographierBetes`, `ConstructeurMagasin`) pour qu'elles montrent le nouveau modèle.

## Cervide (Cerf, Biche, Wapiti : forêt du fleuve, carte principale)

- Pas un `Animal` (ni jauges, ni CharacterController) : suit le sol (`Terrain.activeTerrain`), refuse les pentes > `penteMax` (35°), essaie de biais (`Detours`).
- Harde (`harde`) autour de sa clairière (`centre`, `rayon`) : broute (`pauseBroute`, « Tete » baissée de `angleBroute`), marche (`vitesseMarche`).
- Fuite : joueur à moins de `distanceFuite` (à pied) ou `distanceFuiteMonte` (cheval, véhicule) → `Alerter` : la harde proche (`alerte`) galope (`vitesseFuite`) à l'opposé, revient en arc vers la clairière ; calme au-delà de `distanceCalme`. Biche plus craintive, wapiti plus lent.
- Inactif à plus de 400 m. Ne s'attrape pas.
- Le joueur suivi est `Joueur.Actuel`, relu à chaque image (comme `BeteSauvage`, 2026-11-17) : un joueur recréé au chargement est suivi ; avant, il était cherché une seule fois au `Start`.

## BeteSauvage + IApprivoisable

- Composant sur Bovin, Cheval, TaureauNoir, case **`sauvage`** (décochée sur les prefabs). Se coche en Play pour tester (`DevenirSauvage` / `Calmer`).
- Sauvage : **flâne** sur son territoire (`rayonTerritoire`) ; **fuit** le joueur (`distanceFuite`, meilleure de `directionsEssayees`) ; **se débat** au lasso (mécanique, pas un mini-jeu).
- Lutte : `maitrise` part de `maitriseDepart` (0,35), +`gainParClic`, −`perteParSeconde`, ruades (−`perteRuade`, secousse caméra), entraîne le joueur (`entrainement`). À 0 elle fuit ; à 1 → `IApprivoisable.Apprivoiser(mains)`.
- Donne à l'animation : `Vitesse`, `VitesseLacet`, `Agitation`, `Maitrise`, `SeDebat`.
- Bac à sable : taureau, vache, cheval, taureau noir sauvages au nord-est (`Editor/ConstructeurBetesSauvages.cs`). Non sauvegardées.
- Le cheval sauvage a désormais son approche et son rodéo : voir `Elevage.md`.

## Pièges de performance encore valables

- Utiliser `Bovin.Toutes`, jamais `FindObjectsByType<Bovin>`.
- Une poule créée dans les bras (achat) ne s'inscrit dans aucun poulailler avant d'être posée.
- Les matériaux de robe d'un bovin sont détruits avec lui.

## Reste à faire

- Modèle animé des bovins, puis les passer sur `PointDeBouche`.
- Photos du magasin de la poule à refaire.
- Pas de son de sifflet.

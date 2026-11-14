# Animaux : bœufs, poules, bêtes sauvages

Dossier : `Assets/Ranch/Scripts/Animaux/` (`Animal`, `Bovin`, `Poule`, `BeteSauvage`, `IApprivoisable`,
`Detresse`, `SonsBetes`, `Cervide`).
Prefabs : `Prefabs/Animaux/` (Bovin, Vache, Taureau, Poule, TaureauNoir). Les animaux de `Prefabs/Decor` (VacheDecor,
PouleDecor…) sont des maquettes sans script.
Relu le 2026-10-28 (plus de fiche en visant une bête : son état est dans sa roue d'actions) ; avant : 2026-10-19 (Boeuf renommé Bovin ; prefabs Vache et Taureau séparés, leurs réglages sortis de ReglagesRanch ; poule : taille selon l'âge, ration en kg/minute) ; avant : 2026-10-18 (poules : réglages de ponte par terre) ; avant : 2026-10-17 (modèle animé de la poule ajouté, pas encore branché) ; avant : 2026-10-16 (bœuf laissé hors d'un pâturage ; santé par paliers et détresse des bêtes ; poules : 0,03 L par point de soif, ration 2).

## Animal — base commune (Bovin, Poule)

- `CharacterController` obligatoire : un vrai corps qui bute sur les clôtures et les autres bêtes.
- Jauges `Soif`, `Faim`, `Sante` (0 à 100, abstraites : chaque espèce les tient).
- **Roue d'actions** (2026-10-28, Benjamin) : `Animal` est un `IActionsRoue`. Appui long sur [E] sur une bête : une roue avec la part **« État »** (`ActionEtat`) ;
  survolée, son nom (`TitreEtat`) et ses jauges en anneaux (`Jauges()` : soif, faim, santé ; orange sous `SeuilEtat`). **C'est le seul endroit où l'on voit son
  état** : l'ancienne fiche en la visant (soif, faim, santé, poids, âge, qualité, `Description`, `Ponte`) est retirée ; poids, âge, qualité et naissance prévue
  restent sur la pancarte du pâturage. Le cheval y ajoute ses soins et sa propreté (`Elevage.md`). Comme la bête a une roue, son action [E] (licol, attraper)
  part au **relâché** de la touche (un appui long ouvre la roue).
- **Qualité d'élevage** `Qualite` (0–100) = moitié la moyenne des jauges sur toute la vie (`SuivreJauges(minutes)`),
  moitié la note moyenne de ce qu'elle a mangé (`NoterRepas`). Niveau : `ReglagesRanch.NiveauElevageDe` (excellent
  > 90, bon ≥ 70, moyen > 50, sinon mauvais). Non sérialisé : un veau repart de zéro.
- **Santé** : `SanteGagnee(minutes, seuilBienNourri, gain, perte, secondesUneVide, secondesDeuxVides)` : gain si soif
  et faim sont au-dessus du seuil ; plus l'effet de la nourriture (Positif tant qu'elle en mange ; NegatifALaLongue si
  c'est sa seule nourriture depuis `minutesAvantEffetNegatif`). **Privation** : `perte` points (5) d'un coup, toutes
  les `secondesPerteUneJaugeVide` (60 s) si la soif OU la faim est à 0, toutes les `secondesPerteDeuxJaugesVides`
  (30 s) si les deux le sont (le compteur repart à zéro dès qu'elle a bu ou mangé). Réglages : `ReglagesRanch`
  (bœufs : `perteSante`…), prefab Poule (poules). Pas de mort : à 0 de santé, elle y reste (et crie toujours).
- **Detresse** (sur le prefab de chaque bête ; ajoutée au lancement si elle manque ; migration « Ranch > Migrations >
  Détresse des bêtes », aussi dans « Mettre à jour les prefabs et les scènes ») : à chaque perte de santé, la bête
  rougit (`couleurFlash`, `forceFlash`, `dureeFlash` : MaterialPropertyBlock sur `_BaseColor`, la robe est gardée),
  chancelle la tête basse (`angleChancelle`, `dureeChancelle` ; seulement libre, pas dans les bras ni la remorque) et
  pousse un cri plaintif (`cri` Auto = meuglement pour un bœuf, caquètement pour une poule ; `volumeCri`,
  `distanceCri`, son 3D). Les cris sont fabriqués par code dans `SonsBetes` (`Meuglement`, `Caquetement`).
- **Poids** : `PoidsPris(gainBrut, poids, poidsMax)` = gain × (1 − (poids/max)²) : vite au début, jamais au-delà.
- Déplacement : `Avancer(cible, vitesse, tolerance = 0,15)` (ralentit tant qu'elle n'est pas tournée vers la cible, compte
  `tempsBloque` ; la tolérance est l'écart d'arrêt, resserrée pour une place de repas), `Bloquee()` (bloquée 1,5 s →
  elle change de but), `Regarder(point)`.
- **Repas : détecter la nourriture pour que la bouche tombe dessus** (logique commune, `PointDeBouche`) : une bête ne
  mange pas « devant l'objet » mais à un point précis de la nourriture. `PointDeBouche(emprise, depuis, enfoncement,
  hauteur)` donne ce point : le plus proche d'elle sur l'emprise de l'objet (mangeoire, abreuvoir, râtelier…), enfoncé
  vers son centre, à la hauteur de ce qu'il contient. Chaque espèce fournit sa **portée de bouche** (distance entre son
  pivot et son bec ou son museau, tête baissée) et son enfoncement : elle se place à `portée − enfoncement` du bord,
  s'arrête avec une tolérance serrée (4 cm), regarde ce point, et sa **hauteur** règle le geste (l'animation du sol à
  l'animation du bac). Appliqué à la poule (voir plus bas). Les bœufs gardent leurs places propres
  (`Abreuvoir.PlacePour`, `Ratelier.PlacePour`, réglées par `distanceBete` sur chaque objet) : à passer sur cette logique
  quand ils auront leur modèle animé.

## Bovin — vache ou taureau (prefab Animaux/Bovin)

Implémente `IInteractif`, `ICibleLasso`, `IApprivoisable`.

### Identité
- **Trois prefabs, un composant `Bovin`** (`sexe` ; `cornes` pour le taureau, `pis` pour la vache) : **Vache** et
  **Taureau** (copies indépendantes du Bovin, créées par la migration `AjouterVacheEtTaureau`, aussi dans « Mettre à jour
  les prefabs et les scènes ») ont chacun leurs réglages sur le prefab : `poidsNaissance`, `poidsAdulteDepart`,
  `poidsMax`, `minutesCroissance`, `secondesFaimPleineAVide`, `secondesSoifPleineAVide`, `kgFoinParMinute`,
  `minutesGestation`, `minutesRepos` (**plus dans `ReglagesRanch`**, où restent ce que les bovins ont en commun :
  seuils soif/faim/appel, vitesses, valeurs de départ, santé, `multiplicateurPrisePoids`, `multiplicateurCroissanceVeau`).
  **Prix** aussi sur le prefab : `prixAchatAdulte` ; les prix du **veau** (achat et vente à l'abattoir, à prix fixe) sont sur le prefab **Veau** (composant `Veau`, lié par le champ `veau` des trois prefabs ; migration `AjouterVacheEtTaureau`) (marché), `prixKgAbattoir`, `prixKgBoucher`
  (vache 300 / 2000 € et 1 / 2 €/kg ; taureau 500 / 3100 € et 1,2 / 2,5 €/kg) ; la poule a `prixAchat` (40 €).
  Valeurs de départ de la vache : 60 / 250 / 600 kg, 3,3 min, 225 s de faim, 300 s de soif, 26,7 kg/min de foin,
  1,1 min de gestation, 5 min de repos ; du taureau : 750 kg, 187,5 s de faim (faim ×1,2), 32,04 kg/min.
  Le prefab Bovin d'origine (et les bêtes déjà posées dans les scènes) a pris les valeurs de la vache : un taureau
  posé sous forme de Bovin a donc celles d'une vache jusqu'à ce qu'il soit remplacé par le prefab Taureau.
  Les trois prefabs portent `modeleVache` / `modeleTaureau` : `ModelePour(sexe)` donne le prefab du bon sexe, utilisé
  par les naissances (`MettreBas`), le marché (`MenuMarche`), la sauvegarde et le tutoriel (sinon le modèle de l'appelant).
- Nom et robe tirés du numéro d'arrivée (`Paturage.AttribuerNumero()`, remis à zéro à chaque Play) : listes de noms
  masculins/féminins, 5 robes. Taille = √(poids / poidsAdulteDepart) : on voit ses bêtes profiter.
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
  `FoinParPointDeFaim` : `kgFoinParMinute` (sur le prefab, 26,7 kg/min pour la vache) de foin par minute de faim
  perdue, en moyenne (elle mange seulement quand elle a faim).
- `Manger(nourriture, unites)` : faim + valeur nutritive, note, poids.
- **Accourir** : `Paturage.EauVersee` → celles qui ont un peu soif (< `seuilAppelEau`) ; `FoinDepose` → seulement si le
  pâturage est épuisé et faim < `seuilAppelNourriture`.

### Reproduction (`Reproduire`)
Vache adulte bien nourrie + taureau adulte bien nourri et libre dans le même pâturage + de la place pour le veau
(occupants + veaux à naître < capacité) → pleine pour `minutesGestation`. Naissance (`MettreBas`) : le prefab du sexe tiré
au hasard (`ModelePour`), sinon une copie d'elle-même ; `DernierVeau`. Puis repos `minutesRepos`. Rien pendant qu'elle est avec le joueur.

Drapeaux statiques (posés par l'ancien tutoriel de Walt) : `ReproductionNaturelle`, `GestationEnPause`, `Immortelles`
(santé jamais sous 1), `EvasionsPossibles`.

### Avec le joueur
- **Licol** : [E] « Prendre X au licol » → `Menee` : elle suit à 2,5 m, plus vite si elle est distancée (jusqu'à
  10 m/s). [G] `Lacher()` (`TexteLacher`) : dans un pâturage, elle y vit alors (refusé s'il est plein :
  `PasDeLacher()` donne la raison) ; dehors, « Laisser X ici » (`LaisserIci`) : elle passe en Echappee autour de cet
  endroit (sans boire ni manger, ne rentre pas seule), `laissee` vrai : sa `Description` dit « laissée hors du pâturage ». Elle
  compte toujours pour son pâturage. Le clic droit du lasso fait pareil.
- **Sans aucun pâturage dans la scène** (2026-11-10, carte principale) : `ResterDehors()` / `VivreSansPaturage()` : elle flâne là où
  elle est (comme laissée), sans jauges ni âge qui bougent ; licol, poussée, [G] marchent ; elle rejoint un pâturage dès qu'il en existe un.
- **Remorque** : `MonterDans(remorque, place)` (enfant de la place, collision ignorée avec le pick-up) ; [E] sur elle →
  `Remorque.Decharger` → `DescendreA` (de nouveau au licol).
- **Lasso** : `PeutEtreAttrapee` = pas sauvage et libre ; `Attraper` → Menee ; clic droit → lâchée si possible, sinon
  échappée.
- **Conduite (tutoriel)** : `Conduire(cible)` suit `paturage.CheminVers(cible)` (ou `cible.CheminDepuisDehors()` si elle est
  échappée), avec des étapes larges ; à l'arrivée elle change de pâturage.

### Évasion
Une barrière de son pâturage est ouverte (`BarriereOuverte()`) : à chaque nouveau but, chance `chanceEvasion` → devant
la barrière → derrière → **Echappee** : elle erre dans `rayonEchappee` autour de la sortie, jamais dans un pâturage,
sans boire ni manger (ses jauges baissent quand même). Elle ne rentre pas seule : licol, lasso, ou on la pousse (voir « Rabattage »).

### Création et sauvegarde
- À appeler juste après `Instantiate`, avant `Start` : `PreparerNaissance(sexe)`, `PreparerAchat(sexe, veau, mains)`
  (déjà au licol), `PreparerRestauration(sauvee, paturage)`, `PreparerPaturage(p)`.
- `Sauver()` → `BeteSauvee` (une bête menée, transportée, conduite ou échappée est sauvée à un point de son pâturage).
- `Teleporter(position, rotation)` : son pâturage a été déplacé au PC.
- `Description` : « Veau mâle », « Vache · pleine, naissance dans 2 min 30 », « ÉCHAPPÉE… », « Taureau sauvage ».
  Plus affichée en la regardant depuis le 2026-10-28 (fiche retirée).
- Sauvage (composant `BeteSauvage`, case cochée) : Bovin ne fait plus rien (sauf sa taille) ; `Apprivoiser(mains)` →
  rejoint le pâturage le plus proche, menée au bout du lasso ; `DevenirSauvage()` → quitte le joueur et son pâturage.

## Poule (prefab Animaux/Poule)
- **Ponte par terre** (tous les nids pleins) : `minutesEntrePontesAuSol` (0 = comme `minutesEntrePontes`) règle le délai entre deux œufs pondus par terre ; `pondParTerre` décoché : elle ne pond plus tant qu'un nid n'est pas libre (`IntervallePonte`).

Tous ses réglages sont sur le prefab (pas dans ReglagesRanch, sauf la note des nourritures et `secondesParMois`).
- Vit dans un `Poulailler` : le champ, sinon celui qui la contient au lancement. Poulailler plein → elle n'y est pas
  comptée, flâne et ne pond pas.
- Évolue sur `Temps.MinutesEcoulees` : soif lente (600 s de pleine à vide), faim (120 s), santé, âge (`estNee` coché =
  poussin ; adulte à `minutesCroissance` : 20 dans le script, **4 sur le prefab** ; taille de `tailleNaissance` à 1 selon
  l'âge, en ligne droite : petit à la naissance, taille normale à `minutesCroissance`, quoi qu'elle ait mangé).
- **Ponte** : un compte à rebours `minutesEntrePontes` (3 min) qui n'avance que si elle est adulte, bien nourrie, dans
  son poulailler, ni échappée ni tenue. Prêt → `ReserverNid` (le plus proche avec de la place, pas réservé) → y va →
  `secondesDansLeNid` → `Poulailler.Pondre`. Tous les nids pleins → elle pond par terre (`PondreAuSol`).
- Soif < seuil et un abreuvoir du poulailler a de l'eau → elle va boire ; faim < seuil et une mangeoire a des graines
  qu'elle accepte (`nourrituresAcceptees` : Graines, Foin) → elle picore. Elle se place au bord (`PlaceAuBord`), jamais
  dessus ; `marcheMax` bas (stepOffset) pour ne pas y grimper, et elle redescend si elle est perchée.
- Manger : `UnitesVoulues` / `Manger`. La faim baisse de 100 en `secondesFaimPleineAVide` (120 s) ; sous `seuilFaim`
  (60) elle va à la mangeoire et mange jusqu'à 98 (`secondesPourManger`, 20 s de 0 à 100). Ce qu'elle prend remplit
  exactement la faim perdue : en moyenne elle consomme `kgParMinute` (kg par minute pour une poule adulte, 0,25 par
  défaut ; un poussin au prorata de son poids ; la valeur nutritive de la nourriture n'entre pas en compte). Pas de
  prélèvement continu : la mangeoire perd seulement quand une poule y mange. Poids (`vitessePrisePoids`, 0,025, max `poidsMaxAdulte`). Le poids pris suit les kg mangés : si l'on change `kgParMinute`,
  changer `vitessePrisePoids` à l'inverse pour garder la même croissance ; boire : `eauParPointDeSoif` (0,03 L sur le prefab : ~1,1 L pour passer de 60 à 98). Elle boit
  dans `Abreuvoir.EauABoire` (la coupelle de 2 L d'un siphoïde) : une valeur trop forte (elle était à 1 L) vide la
  coupelle en une gorgée, elle repart et sa soif ne remonte jamais.
- **Évasion** par la barrière ouverte (`chanceEvasion` 0,25) → échappée : erre près de la sortie, ne mange, ne boit ni
  ne pond plus, ne revient pas seule.
- **Dans les bras** : [E] « Attraper » (mains vides exigées) → enfant de la caméra (`mains.PouleTenue`) ; [G]
  `Poser(joueur)` : dans un poulailler qui a de la place, elle y vit ; dehors, elle est échappée.
- `Ponte` (« Œuf dans 1 min 20 », « Va pondre »…) : n'est plus affiché depuis le retrait de la fiche (2026-10-28). Pas sauvegardée.

### Modèle animé de la poule (`Assets/Ranch/Modeles/Poule/`, dans le prefab Animaux/Poule depuis le 2026-10-17)

- `Poule.fbx` : maillage low-poly texturé (`Poule_Couleur.png`, matériau `M_Poule` à passer en URP/Lit), squelette de
  11 os (rig Generic) et 8 clips à 24 i/s : `hen_idle` (regarde autour de lui, 72 images), `hen_walk` (marche sur place,
  18 images, ~0,38 m/s pour que les pieds ne glissent pas), `hen_eat` (picore au sol, 72 images), `hen_eat_raised`
  (picore dans un bac : le bec reste à ~15 cm du sol et avance de ~36 cm, 72 images), en boucle ; et les
  raccords `hen_idle_to_walk`, `hen_walk_to_idle`, `hen_idle_to_eat`, `hen_eat_to_idle` (8 à 12 images). Fait sous
  Blender (`D:\Blender\Projects\MyRanch\Animals\Poule\`, script `export_unity.py`) : ne pas renommer les clips, leur
  identifiant dépend de leur nom.
- `Poule.controller` : paramètres `Vitesse` et `HauteurRepas` (float), `Mange` (bool) ; états Repos (défaut), Marche,
  Manger et les deux raccords de la marche qui s'enchaînent seuls. Marche si `Vitesse` > 0,1, s'arrête sous 0,1 ou si
  `Mange` ; mange tant que `Mange` est vrai. Manger est un arbre de mélange sur `HauteurRepas` : `hen_eat` (le sol) à 0,
  `hen_eat_raised` (un bac) à 0,15 (mangeoire : graines à 13-19 cm ; abreuvoir : eau à 14 cm ; au sol, le bec passerait
  dessous). Entrée et sortie par un fondu de 0,25 s (les clips `hen_idle_to_eat` / `hen_eat_to_idle` ne servent plus).
  Réglé par la migration « Ranch > Migrations > Poule : régler le contrôleur d'animation »
  (`Editor/Migrations/ReglageControleurPoule.cs`, relançable : boucles et pas de compression sur le FBX, états et
  transitions du contrôleur).
- Dans le prefab `Animaux/Poule` : migration « Ranch > Migrations > Poule : mettre le modèle animé dans le prefab »
  (`Editor/Migrations/AjoutModelePoule.cs`, relançable, demande le contrôleur réglé avant). Elle range les cubes d'avant
  (Corps, Pattes, Queue, Tete) cachés sous « Ancien modele (cubes) » (pour revenir en arrière : réactiver ce nœud et
  supprimer « Modele »), pose « Modele » (le FBX, échelle 0,5, regarde vers +Z), son matériau URP `PouleModele`
  (`Genere/Materiaux`, texture `Poule_Couleur`) et son `Animator` sur `Poule.controller`, et ajoute `PouleAnimation` sur
  la racine. Le prefab est créé une fois par `ConstructeurScene` (jamais écrasé) : s'il est supprimé puis recréé, il
  repasse en cubes et la migration le remet. Le champ `tete` de `Poule` pointe la tête cachée des cubes : `AnimerTete`
  tourne dans le vide, sans effet.
- `PouleAnimation` (`Scripts/Animaux/`) : envoie `Vitesse` (mesurée sur la position, 0 dans les bras ou après une
  téléportation) et `Mange` à l'Animator. `Poule.EnTrainDeManger` : à la mangeoire (`Mange`), à l'abreuvoir (`Boit`), ou
  une pause de flânerie sur deux (tirage `picoreEnPause` au début de la pause) ; l'autre moitié du temps elle est au
  repos (regarde autour d'elle). `Poule.HauteurRepas` : hauteur du point qu'elle picore (`PointDeBec` : le point de la
  nourriture le plus proche de son bec, graines sous le rebord de la mangeoire, eau de la coupelle de l'abreuvoir ;
  0 pour le sol), ramenée à une poule adulte ; les poussins, plus petits, ont le bec plus bas que le bac.
  Réglages sur le prefab : `porteeBec` (0,36 m : pivot → bec, tête baissée) et `enfoncementBec` (0,07 m : le bec dépasse
  le bord) ; elle se place à `porteeBec − enfoncementBec` du bord (au moins `distanceAuBord` de son corps) et s'arrête
  à 4 cm de sa place. **Une place par poule** (`PlaceAuBord`) : 24 places régulières sur le pourtour du bac (tournées au
  hasard à chaque fois, la normale de chaque face vers l'extérieur ; pour l'abreuvoir siphoïde, le pourtour de la
  coupelle), dans l'enclos et pas sur un autre objet ; une place est « prise » par une autre poule du même bac qui y
  va (`VersMangeoire` / `VersAbreuvoir` : sa destination) ou qui y mange (sa position) à moins de `LargeurPoule`
  (0,34 m) ; elle prend la plus proche libre, sinon la moins proche des autres (elles se serrent sans se superposer).
  Avant, la place venait du point le plus proche d'un point très lointain : un coin du bac, toujours le même. `Poule.EstTenue` : dans les bras. La marche est jouée jusqu'à 2,2 fois plus vite
  (`accelerationMax`) quand la poule va plus vite que la marche de l'animation (`vitesseDeMarche` 0,19 m/s à
  l'échelle 1) : à 0,7 m/s les pieds glissent encore un peu.
- Les photos du magasin (`PhotographierBetes`) et celles des fiches se font à partir du prefab : à refaire pour que la poule y
  ait son nouveau modèle.

## Rabattage : le joueur oriente les bêtes (remplace le chien, 2026-10-21)

Le chien (script, prefab, niche, touche [C] et ordres) est supprimé. C'est le joueur qui pousse les bêtes d'un pâturage à l'autre (`Bovin.Rabattre`) :
- Quand le joueur **avance** (à pied : plus de 1 m/s ; à cheval : la vitesse du cheval) vers une bête **libre** (ni au licol, ni transportée), la bête le voit arriver (elle se tourne vers lui, `delaiReaction` 0,35 s, un peu différent pour chacune), puis part **au trot** à l'opposé de lui. Zone : `rayonFuitePied` (9 m) ou `rayonFuiteCheval` (16 m) ; trot : `vitesseTrotPied` (4,5) et `vitesseTrotCheval` (7), plus vite quand il est plus près (section « Rabattage » des réglages).
- **C'est le joueur qui guide.** La bête va là où il la pousse (à l'opposé de lui) ; elle ne choisit pas seule de passer la barrière. Seul coup de pouce : à moins de 7 m de l'issue (barrière ouverte, puis porte du pâturage voisin), si le joueur la pousse à peu près dans cette direction (±70°), elle se laisse aller vers le passage au lieu de buter sur la clôture ; si on la pousse ailleurs, elle suit le joueur. Plus lent que le pas du joueur : `vitesseTrotPied` 2,8, `vitesseTrotCheval` 4,8, zones 7 m et 13 m, réaction 0,5 s, accélération douce.
- **Le troupeau suit.** Une bête qui voit une voisine proche fuir part aussi, même plus loin du joueur (jusqu'à 1,6 × le rayon) : les premières passent, les autres suivent. Elles s'écartent les unes des autres (pas d'embouteillage) et alignent leur direction.
- Elle **contourne** ce qui la gêne : à chaque image elle choisit, parmi 9 directions autour de la direction désirée, celle qui est libre loin devant (clôture, bac…). Elle tourne à 260°/s, accélère et ralentit doucement (pas d'arrêt net quand le joueur s'arrête).
- **Le sifflet** : touche **U** (`toucheSifflet`, à pied ou à cheval), seulement si une barrière est ouverte (« Aucune barrière ouverte » sinon). Les bêtes à moins de `porteeSifflet` (60 m) vont droit à l'issue (barrière, puis pâturage voisin) pendant `dureeSifflet` (15 s) sans que le joueur ait à les pousser (`Bovin.Siffler`, `Interaction.Siffler`). Le pâturage visé est choisi une fois au sifflet (le plus proche autre pâturage, `siffletCible`) : une fois dedans, la bête a fini (pas d'aller-retour). Juste après un changement de pâturage, le coup de pouce de la barrière est coupé 15 s. Pas de son pour l'instant.
- Debout, il ne pousse pas (on peut approcher, soigner, prendre au licol) ; il ne pousse pas non plus en menant une bête au licol.
- Barrière ouverte : une bête qui entre dans un autre pâturage y vit désormais (`ChangerDePaturage`), s'il reste de la place (`Paturage.Plein`). Sortie dehors ou pâturage plein : elle erre comme une bête échappée (`Echappee`) et peut être poussée de nouveau.
- Pas sauvegardé comme état à part : seule la position et le pâturage de la bête le sont.
- `Joueur.Actuel` : le joueur de la scène (cherché par les bêtes). `Bovin.Conduire` reste pour le tutoriel (Walt) mais n'est plus lié à un chien.
- Migration « Ranch > Migrations > Chien : le retirer des scènes » : détruit les objets « Chien » et « Niche » des scènes générées, retire les composants au script manquant, et propose de supprimer les prefabs Chien et Niche.

## Cervide (prefabs Animaux/Cerf, Biche, Wapiti — forêt du fleuve de la carte principale)

- Pas un `Animal` (pas de jauges, pas de fiche, pas de CharacterController) : il suit le sol du terrain
  (`Terrain.activeTerrain`) et refuse les pentes au-delà de `penteMax` (35°), en essayant de biais (`Detours`).
- Harde (`harde`, numéro) autour de sa clairière (`centre`, `rayon`) : broute (`pauseBroute`, le cou « Tete » baissé de
  `angleBroute`), marche (`vitesseMarche`) vers un point de la clairière.
- Fuite : le joueur à moins de `distanceFuite` (à pied) ou `distanceFuiteMonte` (à cheval ou en véhicule :
  `Mains.Monture`/`Vehicule`) → `Alerter` : elle et les bêtes de sa harde à moins de `alerte` partent au galop
  (`vitesseFuite`, le « Corps » bondit) à l'opposé du joueur, en revenant en arc vers la clairière si elle s'en éloigne
  trop ; calme au-delà de `distanceCalme`. Biche plus craintive, wapiti plus lent (réglés à la création du prefab).
- Inactif à plus de 400 m du joueur. On ne peut pas l'attraper.

## BeteSauvage + IApprivoisable

- Composant sur les prefabs Bovin, Cheval et TaureauNoir, avec une case **`sauvage`** (décochée sur les prefabs : une
  bête à quelqu'un, le composant ne fait rien). Se coche et se décoche en Play pour tester (`DevenirSauvage` /
  `Calmer`).
- Sauvage :
  - **Flane** sur son territoire (sa position quand elle devient sauvage, `rayonTerritoire`) ;
  - **Fuit** si le joueur approche (`distanceFuite`) : plusieurs fois par seconde, elle choisit parmi
    `directionsEssayees` la meilleure (loin du joueur, espace libre par SphereCast, retour vers le territoire, pas de
    demi-tour brusque) ;
  - **SeDebat** au lasso : la lutte (une mécanique, pas un mini-jeu : la caméra ne change pas).
- **Lutte au lasso** (mécanique) : `maitrise` part de `maitriseDepart` (0,35) ; +`gainParClic` par clic gauche ;
  −`perteParSeconde` ; ruades régulières (bond, −`perteRuade`, secousse de la caméra) ; elle tire sur la corde et
  entraîne le joueur à pied (`entrainement`). À 0 elle se libère et fuit ; à 1 elle est maîtrisée : case décochée, puis
  `IApprivoisable.Apprivoiser(mains)` (Bovin : une bête du ranch menée au lasso ; Cheval : il se laisse monter, la
  corde revient).
- Donne `Vitesse` et `VitesseLacet` à l'animation de l'espèce (le cheval galope en fuyant), `Agitation` (la main qui
  tient le lasso tremble), `Maitrise`, `SeDebat`.
- Bac à sable : un taureau, une vache, un cheval et le taureau noir sauvages au nord-est (`ConstructeurBetesSauvages`).
- Non sauvegardées : elles reviennent sur leur territoire au rechargement.

## Performances (2026-10-20)

- `Bovin.Toutes` : registre public des bovins actifs (remplace les `FindObjectsByType<Bovin>` : chien, fiche de pancarte, déplacement d'un élément, sauvegarde…). Ne pas créer ni détruire de bête en le parcourant (copier d'abord la liste).
- `Poule.HauteurRepas` est recalculée 5 fois par seconde au plus, sans allocation ; une poule créée dans les bras (achat) ne s'inscrit dans aucun poulailler avant d'être posée. Les matériaux de robe d'un bovin sont détruits avec lui.
- `Interaction.RayonVisee` n'alloue plus (`RaycastNonAlloc`, tampon de 32 impacts) ; `Employe` garde le poste de gestion en mémoire et attend 0,5 s (au lieu d'une image) quand il est empêché de travailler.
- `Paturage.Abreuvoirs` n'est recalculée qu'une fois par image ; le pâturage se désabonne des râteliers à sa destruction. `Animal.Rassasiee` (98) est partagée par la poule et le bovin.

## Poules dans la remorque (2026-10-21)

Une poule tenue dans les bras se met dans la remorque à bétail : viser la remorque, [E] « Mettre la poule dans la remorque » (`Interaction` laisse viser la `Remorque` même avec une poule dans les bras ; `Remorque.Interagir` → `Poule.MonterDans`). `Remorque` : `poulesMax` (4) et `placesPoules` (optionnel : sinon elles se tiennent à côté des places des bêtes). Transportée (`Activite.Transportee`), la poule est immobile, ses jauges sont figées, elle suit le pick-up ; la viser puis [E] la reprend dans les bras (puis [G] la pose, dans un poulailler elle y vit). Pas sauvegardé.

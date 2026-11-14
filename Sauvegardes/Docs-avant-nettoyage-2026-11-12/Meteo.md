# Météo et ambiance : poussière du désert, brume, nuages

Dossier : `Assets/Ranch/Scripts/Meteo/` (`PoussiereSable`, `SolPoussiereux`, `ZoneSalissante`, `Ambiance`, `Nuages`).
Prefabs : `Prefabs/Meteo/PoussiereSable`, `Prefabs/Meteo/Nuages`. Profil de post-traitement :
`Assets/Ranch/Genere/Ambiance.asset` (créé une fois, jamais écrasé).
Générateurs : `ConstructeurMeteo`, `ConstructeurAmbiance`, `ConstructeurNuages` ; migrations `AjoutPoussiere`,
`AmeliorationAmbiance`, `AmeliorationNuages`, `AmeliorationMontagnes` (menu « Ranch > Mettre à jour la carte ouverte »
pour la poussière). Le tout est posé dans la carte principale.
Relu le 2026-11-06.

## PoussiereSable — la poussière du désert

- Là où le sol est du sable (la couche de terrain nommée `coucheSable`, « Sable »), lue sur l'alphamap autour du joueur
  (5 points dans `rayonSol`, 4 fois par seconde) : l'effet monte et descend en douceur (`dureeTransition`).
- Deux systèmes de particules qui suivent la caméra : les fins `grains` qui flottent, les `nappes` au ras du sol.
- Le vent : `directionVent` (d'où il vient : 0 nord, 90 est…), `vitesseVent`, rafales aléatoires (`intervalleRafales`,
  `dureeRafale`, `forceRafale`) qui soulèvent plus de poussière.
- Une brume ocre (brouillard linéaire, `debutBrume`, `finBrume`) qui se rapproche avec le sable et les rafales ;
  hors du sable, le brouillard d'avant est remis.
- Tout s'assombrit la nuit (lumière ambiante relue chaque image).

## SolPoussiereux

Sur un sol qui fait lever la poussière sous les sabots (le sable de la carrière) : `couleur` (alpha = transparence) et
`quantite`. Lu par `AnimationCheval`.

## ZoneSalissante

Une boîte (X × Z) posée dans la scène qui salit ce qui y marche : `Matiere` (poussière, terre, boue) et `Force`. La lit `Salissure` (le cheval),
avec la couche du terrain sous lui (`ZoneSalissante.Lire` ; `LireZones` : les zones seules, lues aussi par `SolSonore` pour le bruit des pas, voir `Commun.md`). Voir `Chevaux.md`, « Saleté évolutive ». La météo pourra changer sa matière ou sa force.

## Ambiance (sur l'objet « Ambiance », avec un Volume)

- Au lancement : chaque caméra qui dessine à l'écran passe en post-traitement, avec un lissage SMAA (`lissageBords`)
  et une distance de vue d'au moins `distanceVue` (2 200 m : montagnes et nuages pas coupés).
- Chaque image : brume linéaire (`debutBrume` 120, `finBrume` 2 600) dont la couleur suit la hauteur du soleil
  (`brumeJour` bleutée, `brumeAube` dorée, `brumeNuit`).
- Attention : `Ambiance` et `PoussiereSable` règlent toutes deux `RenderSettings.fog`.

## Nuages (prefab Meteo/Nuages)

Un grand dôme (rayon ~1,7 km) qui suit le joueur ; la texture reste fixe dans le monde et dérive avec le `vent` ;
`tailleMotif` règle la taille des nuages. Couleur selon le soleil (blancs, orangés, sombres). Le dôme est réduit pour
rester en deçà de la distance de vue. Les UV du dôme sont en kilomètres (posés par le générateur).

## Le jour et la nuit

Soleil, lune et ciel : voir `Systeme.md` (CycleJourNuit). Les lampes (point, spot) éclairent l'herbe du terrain depuis le 2026-11-06 (`Ranch/Herbe`, réglage `_ForceLampes`, sans ombres de lampes) ; sur PC (Forward+) elles marchent avec l'herbe en instances.

## Pas encore fait

La météo proprement dite (pluie, vent global, saisons). Priorité de Benjamin : la météo avant les assets, en commençant
par la poussière là où le sol est du sable (mémoire « Météo »).

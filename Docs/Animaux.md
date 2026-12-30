# Animaux : bœufs, poules, cervidés, bêtes sauvages

Relu le 2026-12-30 (bêtes de race, prototype) ; 2026-12-23 (poids et santé des bêtes : par la pancarte du pâturage, `VuePaturage`) ; 2026-12-22 (à pied, seule la bête dont on est tout proche réagit, `ReagirDePres` : voir « Rabattage ») ; 2026-12-21 (`Bovin.PreparerPourPnj` : une bête à un PNJ, les Hill, n'est jamais au joueur : ni comptée, ni jugée, ni sauvée, ni prise au lasso) ; 2026-12-20 (les vrais modèles, la croissance par étapes, la marche et le virage, dans les prefabs du jeu ; plus aucune interaction avec une vache ou un taureau sans le lasso) ; 2026-12-19 (les DÉPLACEMENTS des bêtes libres refaits, `BovinNavigation.cs` ; bêtes CHOISIES conduites à cheval ; tout passe par le lasso, corde visible `CordeMenee` ; le suivi sur la TRACE du joueur, en file ; recul quand il revient sur elle ; la marque au fer : `Marquage.md`) ; 2026-12-17 (une génisse est adulte en 10 min au lieu de 30, demandé par Benjamin ; taurillon 5 min) ; 2026-12-10 (rythme de la vente : une ponte par minute, 1 mois de bête = 2 min ; prix des adultes corrigés) ; 2026-12-07 (reproduction lancée par le joueur dans la colonne des actions, plus automatique ; une bête LIVRÉE à un client, `Bovin.Livrer` (CommandesBetes.md) : plus au joueur, ni sauvée ni comptée, ni licol ni lasso, reste dans l'enclos de livraison ; le van : la bête y va seule et sort à reculons ; écart au licol compté jusqu'au bout du corps ; la colonne des actions pour suivre et lâcher, plus de [G]) ; 2026-11-17 (audit : `Joueur.Actuel` lu à l'usage par `Cervide` et `BeteSauvage`, véhicule détruit testé par la poule) ; avant : 2026-11-12 (fiche allégée : historique retiré).

- Code : `Assets/Ranch/Scripts/Animaux/` (`Animal`, `Bovin`, `Veau`, `Poule`, `PouleAnimation`, `BeteSauvage`, `IApprivoisable`, `Detresse`, `SonsBetes`, `Cervide` ; `Bruits` : voir `Docs/Peur.md`).
- Prefabs : `Prefabs/Animaux/` (Bovin, Vache, Taureau, Veau, Poule, TaureauNoir, Cerf, Biche, Wapiti). Ceux de `Prefabs/Decor` (VacheDecor, PouleDecor…) sont des maquettes sans script.
- Le cheval a sa propre fiche (`Chevaux.md`, `Elevage.md`).
- **Bêtes de race** (prototype du 2026-12-30, scène d'essai seulement) : `BovinRace`, voir `Croisement.md`. Une bête sans race ne change pas.

## La croissance par étapes (2026-12-20, « fais la A » ; dans le jeu ; scène d'essai `Essais/Croissance.unity`)

Les vrais modèles de Blender, un par âge. **Les cubes ont été remplacés dans les prefabs du jeu** (`Vache`, `Taureau`, `Bovin`, `VacheDecor`, `TaureauDecor` ; réglages gardés ; anciens dans
`Sauvegardes/Avant-vrais-bovins_2026-12-20/`), et les icônes du marché refaites. `TaureauNoir` (sauvage, dans aucune scène) est encore en cubes.
- `CroissanceBovin` (sur le prefab) : 4 corps (`Corps_*`), changement à 33, 67 et 100 % de `minutesCroissance`. La taille monte sans à-coup et vaut pile
  celle du corps qui arrive. En jeu, le corps change hors de la vue de John (60 s d'attente au plus). Santé sous 50 : elle grandit moins vite (×0,25 au pire).
  Poids : elle est plus étroite ou plus large ; la hauteur vient de l'âge, plus du poids (sinon un taureau de 750 kg ferait 2,60 m).
- `CorpsBovin` (sur chaque corps) : mesure le déplacement de la bête et choisit arrêt, marche, course ou demi-tour, à la cadence qui garde les pieds au sol.
- Hauteur au dos : vache 0,80 / 1,03 / 1,21 / 1,35 m ; taureau 0,84 / 1,09 / 1,32 / 1,52 m. Robe de la vache : numéro pair rousse, impair noire.
- **Sauvegarde** : rien de plus, tout se déduit de l'âge, du poids et du numéro, déjà sauvés.
- **Refaire depuis Blender** : `Bovins/Scripts/export_unity.py`, puis l'outil « Les bovins et leurs âges (depuis Blender) » (`ConstructeurBovins.cs`).
  Balancement de la tête : `DOSE` et `CALME` dans `vache.py`. Les palettes sont linéaires dans Blender : l'export les convertit en sRGB.
- **Marche** : chaque bête avance au rythme de ses pattes (`AllureNaturelle` = `CorpsBovin.PasNaturel` × `rythmeFlane`) : 0,45 à 0,85 m/s selon l'âge. Réglages : `rythmeFlane` (0,72, flâner),
  `presse` (0,55, part ajoutée quand elle est pressée) sur `CroissanceBovin` ; `longueurPas` (1,3) sur `CorpsBovin`. La fuite et le troupeau mené à cheval gardent leur vitesse.
- **Virage** (`CorpsBovinVirage.cs`) : la tête et le cou partent d'abord (`angleTete` 42°), le dos se courbe (`angleCorps` 14°), les hanches suivent ; les sabots posés restent plantés.
  Tourne à 36°/s au plus en flânant (`virageDeMarche`). Calculé seulement si la bête est à l'image.
- **Lasso, corde de la bête choisie, marque au fer, eau et foin** : placés sur la vraie peau, quel que soit l'âge (codé, pas encore essayé en jeu ; le van non plus).
- Chaque corps a sa variante d'animations (`AnimatorOverrideController`), jamais le contrôleur commun : branché dessus, le petit taureau glissait sans bouger les pattes.
- Tétines : sur les 4 âges de la vache (`tetines` dans `evolution_vache.py`) ; les mâles n'en ont pas.

## Animal : base commune (Bovin, Poule)

- `CharacterController` obligatoire : un vrai corps qui bute sur les clôtures et les autres bêtes.
- Jauges `Soif`, `Faim`, `Sante` (0 à 100). `Animal.Rassasiee` = 98, partagé.
- **Actions** : `Animal` est un `IActionsColonne` (la colonne de [E], `ChoixActions`). Son « État » est SUPPRIMÉ (2026-11-14 ; Benjamin : « on peut le voir via la pancarte ») : une vache ou une poule n'a que son action habituelle. `Jauges()` (orange sous `SeuilEtat`) reste pour les jauges du cheval monté.
  **C'est le seul endroit où l'on voit son état** : plus de fiche en visant la bête (retirée). Poids, âge, qualité, naissance prévue, et pour un veau « Adulte dans m:ss » (`MinutesAvantAdulte`, 2026-12-07) : par la pancarte du pâturage (`VuePaturage`, `Pancartes.md`).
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
- Prix sur le prefab : `prixAchatAdulte`, `prixKgAbattoir`, `prixKgBoucher` (relu sur les prefabs le 2026-12-10 : vache 1 100 €, taureau 1 500 € devenu 1 100 le 2026-12-28, tous deux 1,9 €/kg à l'abattoir et 2 €/kg au boucher ; prefab Bovin 2 000 €). Prix du **veau** (achat, abattoir, prix fixe) sur le prefab Veau (composant `Veau`, champ `veau` des trois prefabs). Poule : `prixAchat` (40 €).
- Valeurs de départ : vache 60 / 250 / 600 kg, 10 min de croissance (2026-12-17), 225 s de faim, 300 s de soif, 26,7 kg/min de foin, 1,1 min de gestation, 5 min de repos ; taureau 750 kg, 187,5 s de faim, 32,04 kg/min.
- Piège : le prefab Bovin d'origine (et les bêtes déjà posées en Bovin) a les valeurs de la vache ; un « taureau » posé en Bovin reste une vache tant qu'il n'est pas remplacé par le prefab Taureau.
- `ModelePour(sexe)` (`modeleVache` / `modeleTaureau`) donne le bon prefab : naissances, marché (`MenuMarche`), sauvegarde, tutoriel.
- Nom et robe tirés du numéro d'arrivée (`Paturage.AttribuerNumero()`) : 5 robes. Taille = √(poids / poidsAdulteDepart). `AgeMois` = minutes × 60 / `secondesParMois` (120 depuis le 2026-12-10, avant 60 : 1 mois = 2 min ; un veau acheté a 12 mois en 24 min). Un veau grossit × `multiplicateurCroissanceVeau`.

### Temps et comportement
- Évolue sur `paturage.DeltaMinutes`. Figé dans la remorque. Sans pâturage, il rejoint le plus proche.
- **Sans aucun pâturage dans la scène** (carte principale) : `ResterDehors()` / `VivreSansPaturage()` : flâne sur place, jauges et âge figés ; licol, poussée, lâcher marchent ; rejoint un pâturage dès qu'il en existe un.
- Machine à états `Activite` : Errance, VersAbreuvoir, Boit, Broute, VersRatelier, MangeFoin, Conduite, Menee, Transportee, VersLaBarriere, Sort, Echappee.
- Priorités (`ChoisirActivite`) : soif < `seuilSoif` → abreuvoir (même vide, sauf si faim et de quoi manger) ; faim < `seuilFaim` → brouter si herbe ≥ 1, sinon râtelier avec foin.
- Va au point **rempli le plus proche** (`Paturage.AbreuvoirPour`, `RatelierPour`). Ne boit/mange qu'au bord, les autres restent ailleurs jusqu'à ce qu'une place se libère (voir « Les déplacements d'une bête libre »).
- Boire : `eauParPointDeSoif` par point. Brouter : l'herbe s'use dans `Paturage`. Foin : `kgFoinParMinute` par minute de faim perdue. `Manger(nourriture, unites)` : faim, note, poids.
- Accourir : `Paturage.EauVersee` (soif < `seuilAppelEau`) ; `FoinDepose` (seulement si pâturage épuisé et faim < `seuilAppelNourriture`).

### Reproduction : lancée par le joueur (2026-12-07, plus rien d'automatique)
- **Colonne des actions** d'une vache ou d'un taureau **au bout du lasso** (2026-12-20 ; avant : libre ; `ActionReproduire`), dans son pâturage ; lancée, le lasso revient : « Reproduire avec X », X = le partenaire prêt le plus proche du même pâturage. Grisée avec la raison (`RefusReproduction`) : pas dans un pâturage, veau, déjà pleine, se remet du vêlage, soif ou faim (≤ `seuilBienNourri`, pour elle ET le partenaire), déjà avec un autre, plus de place (bêtes + veaux à naître ≥ capacité), pas de partenaire adulte, tutoriel (`ReproductionPermise` faux).
- **En jeu** (activité `Reproduction`) : la vache attend sur place ; le taureau va derrière elle (la contourne s'il est devant ou à côté), dans son axe, puis reste tourné comme elle `secondesEnsemble` (6 s, prefab Vache) → pleine `minutesGestation`. Pas arrivé en `secondesPourRejoindre` (40 s) : abandon. L'un pris au licol/lasso, poussé par le joueur, vendu, changé de pâturage : les deux reprennent leur vie. Chaque étape dans la console (« Ranch : reproduction… »).
- `AvancerGestation` : gestation puis `MettreBas` (prefab du sexe tiré, `ModelePour`), puis repos `minutesRepos`. En pause pendant qu'elle est avec le joueur. Gestation et repos sont sauvés ; une reproduction en cours (quelques secondes) ne l'est pas : au chargement, elle est à relancer.
- Drapeaux statiques (tutoriel) : `ReproductionPermise`, `GestationEnPause`, `Immortelles` (santé ≥ 1), `EvasionsPossibles`.

### Avec le joueur
- **RIEN SANS LE LASSO (2026-12-20**, Benjamin : « le joueur ne pourra plus interagir avec la bête sans le lasso, c'est vraiment le lasso qui fait suivre la bête, la mettre dans la
  remorque, etc. » ; remplace son « Faire suivre » du 12-18) : une vache ou un taureau sans corde, c'est comme ne rien viser (`Bovin.SUtilise`, `Interaction`). Au bout du lasso, [E] :
  « Choisir cette bête », « Reproduire avec X » (dans son pâturage), « Lâcher le lasso ». Volée, ou emmenée par un voleur : au lasso aussi (`PeutEtreAttrapee`). Dans une remorque : le bouton rouge
  seul les fait descendre (puis elles suivent, corde à la main). Véhicule sans bouton : « Faire descendre X » reste. Ce qui dit « Faire suivre », « Faire sortir » ou « Reprendre » plus bas est l'ancien système.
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
  reste toujours (Benjamin : « je veux toujours qu'il y ait l'interaction où je peux faire suivre ») ; une bête du ranch attrapée (à pied) garde sa fiche ; **le lasso RESTE sur son cou** (2026-12-18, Benjamin : « ça me met la corde
  au-dessus de la tête et ça lâche le lasso » → « oui, que le lasso reste sur la bête » ; avant, la boucle revenait seule après 1,5 s et
  une corde `CordeMenee` prenait le relais) et elle suit le joueur dès qu'il marche, sur sa trace (à cheval : la corde la tire, comme
  avant, `AuBoutDeLaCorde`). [E] sur elle au bout du lasso ouvre sa colonne « Lâcher le lasso » / « Retour » (2026-12-18, Benjamin : « je veux faire E et qu'il y ait une interaction, le bouton lâcher le lasso » ; avant, [E] lâchait tout de suite). [G] ne pose pas le lasso tant qu'il n'est pas roulé (`Lasso.Roule` ; avant, il disparaissait avec une bête au bout). La corde `CordeMenee` (bête qui suit sans lasso) va de la main gauche à son cou ; sans terrain (scène d'essai), son sol est celui des pieds de la bête (2026-12-19 : elle était remontée d'un mètre, au-dessus de la tête du joueur). **Une seule bête à la fois** (Benjamin : « pas du tout fan de pouvoir attraper plusieurs bêtes en même temps ») : tant
  qu'une bête suit, le lasso ne se relance pas. Clic droit avec le lasso roulé : lâche la dernière ; [E] sur une bête qui
  suit : la lâche tout de suite (plusieurs : colonne, « Lâcher toutes »). Pâturage, enclos, van : inchangés (sur `BetesMenees`). Essai : « LASSO : le lasso en main, 3 bêtes libres devant moi ». Le lasso tenu (cavalier,
  bête sauvage) tire toujours en ligne droite. Cheval et PNJ qui la mènent : toujours 2,5 m entre les centres. « Lâcher / Laisser X ici » (colonne) `Lacher()` : dans un pâturage elle y vit (refusé s'il est plein, `PasDeLacher()`) ; dehors `LaisserIci` → Echappee autour de ce point, `laissee` vrai, compte toujours pour son pâturage. Clic droit du lasso : pareil.
- **Remorque** : `MonterDans(remorque, place)` ; [E] sur elle → `Remorque.Decharger` → `DescendreA` (au licol).
- **Sabots dans le van** (2026-12-18) : `PasDansVan` : un coup de sabot sourd tous les `pasSurRampe` (0,45 m) sur la rampe et le plancher (`SonsBetes.SabotSurBois`, `volumeSabotsVan`), et `Remorque.Encaisser` à chaque pas puis à l'arrivée (voir `Vehicules.md`).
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
- Barrière ouverte (`BarriereOuverte()`) : à chaque nouveau but, chance `chanceEvasion` → sort → **Echappee** dans `rayonEchappee` autour de la sortie, sans boire ni manger (jauges qui baissent). Ne rentre pas seule : licol, lasso ou rabattage ; **sauf le joueur à cheval** (2026-12-19) : aucune ne sort, et celles qui sont dehors rentrent par la barrière ouverte (`RentrerSeule` ; pas une bête que le joueur a laissée là).

### Création et sauvegarde
- Juste après `Instantiate`, avant `Start` : `PreparerNaissance(sexe)`, `PreparerAchat(sexe, veau, mains)`, `PreparerRestauration(sauvee, paturage)`, `PreparerPaturage(p)`.
- `Sauver()` → `BeteSauvee` (menée, transportée, conduite ou échappée : sauvée à un point de son pâturage). `Teleporter(...)` : pâturage déplacé au PC.
- `Description` existe encore mais n'est plus affichée (fiche retirée).
- Sauvage (`BeteSauvage` coché) : Bovin ne fait plus rien ; `Apprivoiser(mains)` → pâturage le plus proche, menée au lasso ; `DevenirSauvage()`.

## Rabattage : le joueur pousse les bêtes (`Bovin.Rabattre`)

Le chien (script, prefab, niche, [C]) est **supprimé** : c'est le joueur qui guide. Réglages : section « Rabattage (le joueur oriente les bêtes) » de `ReglagesRanch`.
- **À pied, il MARCHE : seule celle dont il est tout PROCHE réagit** (2026-12-22, `ReagirDePres`, essayé en jeu : « merci, tu gères ! »). Benjamin : « dès que j'appuie un peu sur un mouvement, les bêtes font des réactions très bizarres… il faudrait que ça soit plus subtil » (avant : tout pas à plus de 1 m/s, même en s'éloignant, faisait fuir le troupeau à 7 m) ; 1er essai trop timide : « elles ne réagissent plus à moins que je coure, il faudrait que quand je sois proche d'une bête elle réagisse ».
  - À moins de `distanceRegard` 4,5 m de son corps : arrêtée, elle tourne la tête vers lui 2,5 à 4 s (celle qui broute la relève), puis plus rien pendant 4 à 8 s.
  - À moins de `ecartEnMarchant` 2,5 m, après `pasAvantReaction` 0,5 m en approchant (un petit pas ne compte pas) : elle s'écarte de 4 m d'un pas franc, puis reprend ce qu'elle faisait. Pas d'effet sur les voisines. Celle qui boit ou mange au bac y reste. Accroupi : aucune réaction.
  - Journal : lignes « DE PRÈS » de `Logs/Tests/deplacements.txt`.
- **À pied, il COURT** (> `allurePourPousser` 3 m/s) **vers** une bête **libre**, sur `pasAvantReaction` au moins : elle tourne la tête vers lui (réaction 0,5 s, variable ; plus le corps), puis trotte à l'opposé. S'il s'en va ou l'a dépassée, elle s'arrête. Zone `rayonFuitePied` 7 m ; trot `vitesseTrotPied` 2,8 (plus lent que le pas du joueur), accélération douce.
- **À CHEVAL, il ne les pousse plus** (2026-12-19) : seules les bêtes CHOISIES se conduisent. Les autres font un pas de côté (`PasDeCote`, à moins de `ecartAutresBetes` 3 m du bord de leur corps), n'entraînent pas leurs voisines et ne franchissent pas la clôture ni la barrière ouverte (`resteDedans`). Le dressage au troupeau (`bonusRabattage`) allonge `porteeTroupeau`.
- **Elle ne choisit pas seule de passer la barrière.** Seul coup de pouce : à moins de 7 m de l'issue, poussée à ±70° de sa direction, elle se laisse aller vers le passage. Coupé 15 s après un changement de pâturage.
- **Le troupeau suit** (voisine qui fuit → part aussi, jusqu'à 1,6 × le rayon), s'écartent les unes des autres, alignent leur direction.
- Contourne les obstacles (9 directions testées), tourne à 260°/s.
- Debout ou en menant une bête au licol, le joueur ne pousse pas.
- Entrée dans un autre pâturage : elle y vit (`ChangerDePaturage`) s'il reste de la place ; sinon errance d'échappée. Pas d'état sauvegardé à part.

**Exception (2026-12-19)** : le joueur au travail (`TroupeauChoisi.AuTravail` : des bêtes choisies, ou à cheval le lasso en main) : les
autres bêtes ne s'écartent qu'à `ecartAutresBetes` m (3) et ne s'échappent pas par la barrière ouverte.

## Bêtes choisies, conduites à cheval vers la remorque (2026-12-19, idée de Benjamin, codé, à essayer)

`TroupeauChoisi.cs` (le groupe, calculé une fois par image), `BovinChoisie.cs` (chaque bête, activité `Choisie`), `CordeChoisie.cs`.

- **Choisir** : à cheval, la bête au lasso, colonne de [E] → « Choisir cette bête » : la corde du lasso reste à son cou, un bout qui pend (2026-12-19, à la place du ruban rouge ; à essayer), meuglement, le lasso revient pour
  la suivante. Reprise au lasso : plus choisie.
- **Remorque pleine** (`TroupeauChoisi.RefusRemorque`) : autant de choisies que de places libres dans la remorque dont il se sert (près du pâturage : la porte ouverte, sinon l'accrochée, sinon les garées) : l'action devient « Choisir cette
  bête (remorque pleine) », grisée.
- **Remorque trop loin** (2026-12-19) : le pied de sa rampe doit être à `distanceMaxRemorque` (25 m) au plus d'une barrière du pâturage de la bête (bête hors de son pâturage : à 25 m
  d'elle). Sinon « Choisir cette bête (remorque trop loin) », grisée ; aucune remorque garée nulle part : « (pas de remorque) ». Les choisies ne vont que vers une remorque de cette zone.
- **Enlever la corde** (2026-12-19, « le lasso est resté, je pouvais plus l'enlever ») : une bête qui SUIT (corde dans la main) répond à [E] dès qu'on la regarde, jusqu'à 12 m, à pied
  comme en selle (`Interaction.BeteEncordee` ; avant : 3 m, alors qu'elle attend à 3-4 m et recule quand on approche ; en selle : impossible). En selle : « Laisser X ici » /
  « Choisir cette bête ». Une CHOISIE, regardée à moins de 6 m en selle, ou à pied : « Enlever la corde ». Dans un pâturage plein, la lâcher la laisse là (avant : refusé).
- **À PIED, on la pousse** (2026-12-19, choisi par Benjamin : « un peu plus compliqué de diriger les bêtes, à cheval beaucoup plus simple ») : lasso, [E] « Choisir cette bête » (même action, mêmes
  distances qu'à cheval), puis on marche derrière elle. Elle s'éloigne de JOHN (pas là où il regarde) : à moins de 20° du bon chemin, elle le prend (`aideAPied` 0,6) ; au-delà de 45°, elle part de
  travers, à lui de se replacer. Réagit à `rayonFuitePied` (7 m), `vitesseTrotPied` (2,8 m/s) au plus, sans élan. Acculée dans un coin, elle en ressort seule. À la barrière (4,5 m) et à
  la rampe (`rayonMontee`) : comme à cheval. **Pas choisie, elle ne monte jamais** (refusé).
- **Tirer sur la corde** (2026-12-20, `BovinTire.cs`, VALIDÉ ; à pied et à cheval, bête au lasso) : DÈS LA PRISE (tant qu'elle n'a pas cédé, « Choisir » et « Reproduire » sont grisés), puis toutes les 10 à 18 s de marche (`entreEcarts`), elle SE DÉBAT
  (meuglement, un coup par seconde, `vitesseLutte` 2,6 m/s) et tire à l'opposé. L'écran secoue (`secousseLutte`), le regard est un peu tiré vers elle (`regardLutte`), la corde vibre. Chaque clic gauche la ramène d'un pas et l'affaiblit ; au 3e
  (`clicsPourCalmer`) elle cède. Sans un clic pendant 6 s (`secondesAvantFuite`), elle se LIBÈRE et s'en va (l'enjeu). Pendant la lutte, aucune colonne (clic droit : la lâcher) ; calmée, elle s'ouvre toute seule (`Interaction.ChoixDuLasso`). Les mains et la corde tirées : `LassoTraction.cs` (la main gauche empoigne la corde, à pied et en selle, sauf s'il regarde derrière ; ressort, onde ; `ressentiTraction` sur le lasso). Garder le clic ne fait rien de plus. Clic sans écart : elle vient d'un pas. Jamais sur une bête choisie.
- **Elle ne se laisse pas faire** (2026-12-21, « elle se débat pas… des animations où elle n'est pas contente », codé, à essayer ; `CorpsBovinLutte.cs`) : pendant cette lutte, tout le corps joue,
  par-dessus l'animation : arc-boutée, encolure tirée, queue qui fouette, oreilles couchées ; à la prise elle se dresse, puis à chaque coup un geste différent (secoue la tête, se jette en
  arrière, balance la croupe, rue), d'un autre côté, et elle piétine entre deux. Après 2 clics elle ne rue plus. Les sabots posés restent au sol, les pattes plient. Mêmes clics, même secousse
  d'écran, aucun son ajouté. **Renforcé le même jour** (« encore plus, on voit pas trop », à essayer ; mesuré : 1 ou 2 gestes par lutte, presque aucun déplacement corde tendue) : gestes presque
  doublés, un bond en plus, un geste par seconde ; elle file de côté quand la corde est tendue ; les clics comptent un par un (0,85 s entre deux, un clic trop rapide attend son tour) : la
  lutte dure 3 s au moins. Essayé : « franchement incroyable ! », sauf les pattes (« qu'on voie qu'elle se déplace réellement et non qu'elle bouge dans le vide ») : **de vrais pas**
  (`CorpsBovinPas.cs`, à essayer) : l'animation de marche est coupée pendant la lutte, un sabot posé ne bouge plus du sol, puis se lève et se repose là où elle va, en diagonale.
  **Pour avancer, il faut ses appuis** (« elle se cabre et les pattes arrière se déplacent, en vrai c'est pas possible » ; « sinon c'est vraiment pas mal » ; à essayer) : un geste SUR PLACE (dressée : l'arrière planté ;
  elle rue : l'avant planté ; elle secoue la tête : les quatre ; elle balance la croupe : l'avant planté, l'arrière fait des pas), puis un geste où elle SE DÉPLACE (recule, file de côté, bondit), en
  alternance. Sur place, elle n'avance ni ne tourne ; un clic attend que ses sabots soient reposés. Journal : « avant : bougé de … m ». Réglages : `ampleurLutte`, `vitesseLutte` (2,6 m/s). Pas pour les bêtes sauvages ni les chevaux (leur propre lutte).
- **Il agite les mains** (2026-12-20, `Joueur/CorpsJoueurAgite.cs`, VALIDÉ) : à pied, tant qu'il pousse des bêtes choisies en les regardant, les deux mains montent et battent l'air (le lasso roulé dans la droite). Un geste seulement. En selle : la droite seule, plus large (`ampleurEnSelle`), la gauche au pommeau.
- **La corde RETIENT John à pied, elle ne le déplace plus** (2026-12-20, « ça m'a tiré vers la bête, ça pose problème ») : ni les coups de la bête, ni une corde déjà à bout ne bougent ses pieds ; seuls les mains, le regard et l'écran tirent.
- **La corde retient John, à pied** (2026-12-20, `Joueur/CordeTendue.cs`, « c'est sympa ») : 7,5 m au plus jusqu'au cou de la bête au lasso ou de la 1re qui suit (`longueurCordeAPied`), les derniers 0,5 m freinent
  (`souplesseCorde`) ; à-coup du regard et de la main, corde droite qui vibre. Prise de plus loin : elle raccourcit à mesure que la bête approche. Journal : « CORDE TENDUE » dans `troupeau.txt`.
  **À cheval** (`RetenirCheval`, appelé par `Cheval.Bouger`) : la distance de prise + `resteCordeEnSelle` (8 m), 16 m au plus ; les 2 derniers freinent le cheval jusqu'à l'arrêt, il peut tourner et revenir.
- **L'allure à pied** (2026-12-19, « qu'on puisse manœuvrer, pas autant facile qu'un cheval ») : avec une bête qui suit, courir va à `allureAvecBete` (3 m/s au lieu de 6 ;
  `Joueur.VitesseDeCourse`) ; elle suit en continu à l'allure du joueur (`SuivreLaTrace`), plus par élans. Partout, aussi vers l'enclos de vente. Marcher : inchangé.
- **Coincée derrière John** (`PasserSurSaTrace`) : elle butait contre les coins qu'il rase (elle est plus large). Si elle n'avance pas pendant 0,6 s, elle fait 1,8 m sur sa trace sans buter, seulement si le
  passage est ouvert à sa largeur à lui (jamais à travers une barrière fermée). Journal : « COINCÉE derrière John » (`troupeau.txt`), « passe » (`suivre.txt`).
- **Jamais sur un objet** (`BovinPerchee.cs`, 2026-12-19) : `Paturage.PointAleatoire` évite les objets, une bête poussée contre un bac ne glisse pas dessus, et celle qui s'y trouve
  quand même en descend seule à la place libre la plus proche (toutes les bêtes, pas que les choisies). Journal : ligne « PERCHÉE » dans `Logs/Tests/troupeau.txt`.
- **Feedback** : poussière à chaque pas, plus forte au trot, selon le sol (`PoussiereTroupeau`, `poussiereTroupeau`) ; une bête à sa place (`Remorque.BeteInstallee`) : un « clonk »
  plus aigu à chaque place remplie (`volumePlacePrise`) et de la poussière sous la caisse ; la dernière place : deux « clonk », un grand coup dans la caisse, 3 meuglements.
- **Conduire, dans le pâturage** : le cheval avance vers elles : elles partent vers la barrière ouverte. Derrière elles, à son allure ; devant, elles le contournent plus
  lentement. Élan `elanTroupeau` (1 s).
- **Conduire, dehors** (2026-12-19, « on ne dirige plus trop, elles vont direct au véhicule ») : elles vont où le cheval les pousse, et s'arrêtent avec lui. Petit
  coup de pouce (`aideRampe` 0,4) à moins de `distanceAideRampe` (8 m) de la rampe, seulement si on pousse à peu près vers elle.
- **Le cerveau** (`CheminTroupeau.cs`) : un plan de 72 × 72 m en cases de 75 cm, refait en continu par morceaux ; chaque case connaît son chemin vers
  le but (Dijkstra). Clôtures, bacs et véhicules bloquent ; longer un obstacle, les autres bêtes et le cavalier coûtent plus cher. Remplace la
  fuite à l'opposé du cheval (premier essai : coincées au fond du pré, puisqu'on entre par la barrière).
- **Un seul but** : le pied de la rampe (`Remorque.PointDeFile`) ; le chemin passe par la barrière ouverte. La première à 4,5 m de la barrière :
  celles à moins de 8 m la passent seules et dégagent la sortie (4,5 à 7,5 m) ; ensuite, c'est le cavalier. Barrière fermée : elles l'attendent devant.
- **La file** (`TroupeauChoisi.Rang`) : la première au pied de la rampe, les autres derrière, à 3,8 m l'une de l'autre ; celle de derrière suit sans pousser
  (`VoieLibre`). Au bout de 6 s sans y arriver, la première monte quand même (« DERNIER RECOURS » au journal).
- Coincée 2,5 s : pendant 1,5 s, elle et la bête la plus proche ne se gênent plus (« COINCÉE » au journal).

**Les déplacements d'une bête libre** (`BovinNavigation.cs`, 2026-12-19 : flâner, bacs, sortie par la barrière, dehors ; pas les bêtes conduites)
- **Où** : `PointDErrance` / `PointDehors` notent 14 à 16 points et gardent le meilleur : loin de la place des autres et de celle où elles VONT (`OuElleSera`), à 7 m environ,
  plutôt devant elle, vert si elle a faim, pas devant un bac, pas près de la barrière pendant qu'on sort des bêtes. Le coin se choisit en repartant, pas en arrivant.
- **Comment** : `Cheminer` : avance dans le sens où elle regarde, accélère et ralentit doucement ; 4 fois par seconde, `ChoisirDeviation` prend le plus petit détour qui ne frôle
  ni bête (là où elle sera dans 0,8 s) ni obstacle. Bloquée 1,5 s, ou 6 s sans approcher : elle va ailleurs. Les derniers pas vers une place au bac : `Avancer` (exact).
- **Arrêtée** : `Serree` (une autre à moins de `confortBetes`, ou elle gêne le passage) : une des deux repart.
- **Bac complet** : elle n'y va pas (`PlaceAuBac`, `Paturage.AbreuvoirLibrePour` / `RatelierLibrePour`) : elle continue de flâner et de brouter, et y va quand une place se libère.
- Réglages (`ReglagesRanch`, Bœuf, comportement) : `espaceBetes` 7 (réduit seul si le pâturage est petit), `confortBetes` 1,5, `virageBetes` 80, `pauseErrance`, `vitesseErrance`.
- Journal `Logs/Tests/deplacements.txt` (toutes les 10 s) : écart moyen et pire, temps l'une sur l'autre, part en marche, butées ; une ligne SORTIE par bête qui quitte son pâturage (laquelle, pourquoi). Rien à sauvegarder (elles choisissent un coin au chargement).

**Chacune sa place** (`BovinEspace.cs`, toutes les bêtes) : une bête occupe toute sa longueur (museau → croupe), pas seulement son `CharacterController` ; deux qui
se touchent s'écartent doucement. Celle qui broute fait place à celle qu'on conduit. Pas entre bêtes aux bacs, ni en reproduction, ni dans le van.
- **Monter** : seule LA bête amenée à `rayonMontee` m (2,5, du bord de son corps) de la rampe ouverte monte toute seule (`VersLaRampe` →
  `Remorque.FaireMonterChoisies`, Vehicules.md) ; les autres, il faut les y amener. Porte fermée ou van plein : elles attendent.
- **La barrière s'ouvre depuis la selle** : la viser (7 m) et [E] (`Interaction.BarriereDuCavalier`).
- Oubliées (2 min sans être poussées et le joueur à plus de 40 m) : elles reprennent leur vie.
- **Pas sauvé** : le choix. Au chargement, une bête choisie est dans son pâturage, sans ruban.
- Réglages : `ReglagesRanch` > « Conduire à cheval les bêtes choisies ». Essai : scène de la négociation, « À CHEVAL ». Journal : `Logs/Tests/troupeau.txt`.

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

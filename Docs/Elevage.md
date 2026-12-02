# Élevage du cheval : du sauvage au cheval monté

Relu le 2026-12-02 (audit : écurie et carrière achetées = `BatimentAchete`, sauvegarde commune) ; 2026-11-17 (`PeauAnimee` prend les morphologies) ; avant : 2026-11-12 (fiche allégée : historique retiré)

Voir aussi : `Education.md` (compétences de compétition et de particulier, fiche du box, stats), `Peur.md` (peur, désensibilisation), `Chevaux.md` (le cheval, l'écurie), `Animaux.md` (`BeteSauvage`, lasso), `Lavage.md` (lavage et brossage), `UI.md` (choix des actions).

## Le parcours aujourd'hui

**Sauvage → approche (zone, tremblement, [H], caresse, tempérament) → rodéo → monté.**
- Un cheval **acheté est déjà débourré** : il se monte tout de suite (règle de Benjamin, 2026-10-29).
- **L'éleveur de chevaux (2026-12-02, compile, pas vu en jeu ; `Docs/BoucleJouable.md`)** : `Commerces/EleveurChevaux` (une boutique),
  posé par Benjamin (« Poser l'éleveur de chevaux ici », `Editor/Pnj/PoserEleveurChevauxCarte.cs`, prefab `NPC/PnjEleveurChevaux`). Il
  vend **l'écurie** (`ReglagesRanch.prixEcurie` 4 000 $, modèle `Prefabs/Chevaux/Ecurie`) : livrée au stock de la propriété
  (`ZoneRanch.RecevoirEcurie`), posée depuis le PC (entrée « Écurie », Bâtiments ; `EcurieAchetee` : emprise calculée, déplaçable,
  rangeable si vide) ; et **les chevaux** par race (`ReglagesRanch.chevauxEnVente` : Quarter Horse 2 500, Paint 2 800, Appaloosa 3 000,
  Mustang 1 500, Shire 3 500 $, FICTIFS) : un par achat, débourré, un nom libre (Dakota, Scout…), **au STOCK du PC** (2e version, même
  jour, Benjamin : « on doit acheter une écurie, revenir pour re-acheter un cheval… ça ne va pas » ; `ZoneRanch.ChevauxEnAttente`,
  catégorie « Chevaux ») : « Poser » au PC, on survole une écurie (vert : un box libre ; rouge : pleine ; « Mettre X dans Écurie1
  (occupés/total) »), un clic le crée dans son box libre (`PosteDeGestion.MettreCheval`). Plus besoin d'écurie pour l'acheter.
  **Sauvés** : les écuries posées et au stock (comme tout bâtiment acheté, `BatimentAchete` : `batimentsAchetes`, `batimentsEnAttente` ;
  une ancienne partie : `ecuriesAchetees`, `ecuriesEnAttente`, relus), les chevaux au stock (`chevauxEnAttente`, race et
  nom), les chevaux achetés recréés au chargement (`ChevalSauve.achete`, `ReglagesRanch.modeleCheval`).
- **La carrière (2026-12-02, Benjamin : « on peut en acheter chez l'éleveur, et aussi utiliser une carrière publique »)** : l'éleveur
  vend une carrière (`prixCarriere` 2 500 $, modèle `Prefabs/Chevaux/Carriere`), livrée au stock, posée depuis le PC (`CarriereAchetee`,
  comme l'écurie ; sauvée comme elle ; on ne la range pas pendant qu'un cheval y est en séance) ; et « Poser une carrière publique ici »
  en pose une sur la carte.
  Les séances de dressage se font dans la carrière où est le cheval, sinon la plus proche (`Carriere.LaPlusProche` ; avant : la première
  trouvée).
- Débourré, il monte, court et saute, **toutes ses stats au plus bas** (`StatsCheval.auPlusBas` : 20 s de galop, ×0,7, vie 40 ; saut au plus bas `sautMaladroit`). Mené à la longe, il suit sans lutter. Les compétences viennent ensuite (`Education.md`), sans autre condition.
- `Cheval.EstDebourre` = `!Sauvage`. Tout cheval non sauvage se monte, avec ou sans selle ; une selle en main, [E] le selle d'abord.

## Retiré (ne pas refaire)

- **2026-11-04, à la demande de Benjamin** : élevage par compétences (Obéissance, Mener, Saut), leurs séances et mini-jeux (`SeanceElevage`, `SeanceMener`, `SeanceSelle`, `SeanceSaut`, `SeanceAmeliorationSaut`, `MiniJeuSelle`, `MenerEnMain`), la règle « 30 % d'Obéissance pour monter » (cheval déchaîné, selle refusée), `DebatCheval` (le débat au lasso avec clics, charges, joueur renversé). Copies : `Sauvegardes/Elevage-retire-2026-11-04/`.
- **2026-10-29** : débourrage « en étapes dans le rond » (`Debourrage`, `ApprocheDebourrage` : « 1, 2, 3, soleil », caresse encolure/dos/croupe à confiance, soins et pattes comme étape, ruade du cheval non débourré). Benjamin : « ça ne fonctionne pas du tout ». Le brossage et les soins sont de l'**entretien**, pas du débourrage.
- Une approche à tension cumulée sur 15 m (rien à l'essai) ; un cheval qui s'écarte sans cesse (on ne le rattrapait jamais) ; piétiner et sursauter au hasard ; râle toutes les 2-4 s.

## 1. L'approche (`Chevaux/ApprocheSauvage.cs`, bloc « Approche » de `BeteSauvage`, chevaux seulement)

Les autres bêtes gardent `distanceFuite`. **Aucune jauge ni texte** : sur PC, l'écran tremble (`Joueur.SecousseCamera`, `secousseMax` 0,6°) : « plus ça tremble, plus tu gères pas ».
- **Zone** (`rayonZone` 8 m). Joueur **agité** (au-dessus de `vitesseDouce` 2,6 m/s) pendant `patience` 0,2 s : il s'enfuit, se calme après `dureeFuite`.
- **Il fait sa vie** (Benjamin) : pas orienté vers le joueur, seule sa tête le suit (`ChevalAnimation.Regarder`) ; il n'est pas à l'aise.
- **Chaque réaction a une cause** : le joueur s'est rapproché de `avanceJoueur` 1,2 m depuis sa dernière réaction (`repitReaction` 1,2 s) → il **s'écarte de profil** (`longueurEcart` 1,4 m, `vitesseEcart` 2 m/s, `virageEcart` 80°/s ; jamais vers le joueur, jamais les fesses tournées), dans `rayonNerveux` 2,5 m autour de son `Ancre` ; acculé, il se cabre. Joueur derrière à moins de `distanceRuade` 3,5 m : ruade ; à moins de `distanceCabre` 4 m : cabrage possible (`chanceCabre` 0,25) ; un geste fort toutes les `repitGesteFort` 6-10 s au plus. Râle à part et rare (`intervalleRale` 8-14 s). Tout diminue quand `Calme` monte.
- **Tension** (0-1, `reactivite` 1,2/s) : vers 0 à l'arrêt, `tensionDouce` 0,5 au pas doux, 1 agité. Elle fait trembler l'écran.
- **Lui parler** ([H], `toucheApaiser`, toutes les `delaiApaiser` 2 s, dans la zone) : pendant `dureeApaise` 1,5 s, tremblement réduit (`partApaisee` 0,3) et il faut avancer deux fois plus pour qu'il réagisse. Agité, [H] ne sert à rien. Il répond parfois d'un râle (`chanceRaleApaise` 0,35). **Repère** `UI/RepereApaiser` (demandé par Benjamin, exception à « aucun texte d'aide ») : la touche dans un carré et « Calmer le cheval », grisé après un appui.
- **Caresse** (`distanceContact` 2,6 m) : « Caresser » devient possible dans la colonne des actions (`PeutCaresser`) ; le joueur fait les pas qui manquent (`vitesseRapprocheCaresse`, `distancePourCaresser` 0,7 m). **La caresse l'apaise** (`Confiant` : il s'arrête, tête basse).
- **Calme** (jauge invisible) : la caresse dure tant que le joueur ne bouge pas ; elle remplit `Calme` en `dureeCaresse` 3 à 8 s selon le **tempérament** (`temperament` -1 = tiré au sort) ; il souffle à chaque quart. Une fuite en retire `perteFuite` 25 %. Plein : plus sauvage (`Cheval.AccepterLeCavalier`) → à débourrer (rodéo).
- **Débogage** : anneau au sol (`zoneVisible`, vert → rouge) ; « Ranch > Débogage > Élevage » : « Sauvage (approche) », « Voir sa zone », calme, temps de caresse ; la console note entrée dans la zone et fuite.
- **Pas essayé par Benjamin.** Le scénario `ChevalSauvageRond` décrit l'ancien comportement.

## 2. Au lasso (`BeteSauvage`)

Pas comme un taureau : pas de clics, pas de charge, pas de joueur renversé.
- **Cheval à soi** (`Etat.Tenu`) : il reste là ; **tenir le clic gauche le tire vers soi** au pas (`SuivreTenu`). Clic droit : lâché.
- **Cheval sauvage** (`AuBoutDeLaCorde`) : il sursaute, puis tire par à-coups (`vitesseTraction`, `dureeTraction`, `pauseTraction`) sans se libérer. La corde raccourcit quand le joueur vient vers lui (2,5 m au moins). L'approche marche pareil au bout de la corde. Joueur agité : il panique (`dureePanique`), tire fort, entraîne le joueur, perd du calme. Calmé : la corde revient, il reste à le débourrer. Clic droit : il s'enfuit.
- Gardé de l'ancien débat : **un cheval qui se cabre ne court pas** (tant que `ChevalAnimation.SeCabre`, `BeteSauvage` ne le déplace pas ; `DureeCabrage` = clip `rear`) ; **il ne traverse pas les clôtures** (sphères au poitrail et à la croupe testées avant chaque pas, la capsule ne couvrant que le milieu) ; dans un rond il longe la clôture (`poidsObstacles` 6).

## 3. Le rodéo (`Chevaux/RodeoCheval.cs`, bloc de `Cheval`)

- Calmé, il est `ADebourrer` : il se monte à cru ([E]). On ne descend pas pendant le rodéo.
- Il **galope** en changeant de direction (`dureeDirection` 0,5-1,2 s ; devant un obstacle il tourne, le freinage automatique joue) et se débat par **coups violents et lisibles** (« il faut vraiment que ça cabre ») : il casse son élan (`vitesseEnCoup` 3 m/s), bascule (`montee` 0,22 s) en arrière (`angleCabre` 30°) ou en avant (`angleAvant` 26°), tient jusqu'à la réponse (`tenueMax` 1,3 s), retombe (`retombee` 0,3 s), repart (`galopEntreCoups` 0,6-1,2 s). Caméra : constantes `RegardRodeo…`, `AvanceRodeo`, `ReculRodeo`, `ChampRodeo`. Écran qui tremble (`secousseGalop`).
- Réponse dans `tempsPourRepondre` 1,5 s : **[Z] quand il part vers l'avant, [S] vers l'arrière** (`compenser` pour inverser). Mauvaise touche dans les 0,25 premières secondes : ignorée. **Piège corrigé** : une touche déjà enfoncée compte (gardée d'un coup au suivant, elle comptait « trop tard ») ; un nouvel appui sur la bonne compte toujours.
- Bon geste : il retombe aussitôt, un point de l'objectif « Rester sur le cheval » se remplit. `reussitesATenir` 3 : débourré. Erreur (mauvaise touche, trop tard) : retire une réussite ; `erreursPourTomber` 2 : éjecté (`Ejecter`, `projectionEjection`, `ChuteJoueur`), il peut remonter ; l'éjection arrête le rodéo.
- La console note chaque coup (sens, verdict, moment, touches) et l'éjection. Débogage : « À débourrer (rodéo) ».

## Équipement : licol et longe (gardés)

Base commune `Chevaux/MiniJeuMousqueton.cs` (coque de la tête par `PeauAnimee`, cerne jaune sur le bout à attraper **et** sur l'anneau cible, saisir / tenir / lâcher, clic métallique, caméra sur le côté de l'anneau). Réglages du geste sur l'objet (`IObjetAMousqueton` : `Licol`, `Longe`).

### Licol (`Objets/Licol.cs`, `Chevaux/MiniJeuLicol.cs`, `Chevaux/EquipementCheval.cs`)
- Modèle Blender `EquipementsCheval.blend`, collection `Equipement_Licol`, générateur `Horses/Scripts/equipement_licol.py` : `Licol_Base`, `Licol_Tetiere`, pondérés sur `Cheval_RigPack` ; vides `Attache_Clip_G/D`, `Attache_Mousqueton_G/D`, `Attache_Licol_G/D` (pour la longe). FBX `Modeles/Equipements/Licol_Simple.fbx` (à nettoyer : vides `Attache_G/D` de l'ancienne muserolle, sans effet). Import : Generic avec squelette, Read/Write (en « None », le prefab sortait vide).
- Prefabs `Objets/Licol`, `Chevaux/Equipements/Licol_Simple` ; licol et longe accrochés au mur de chaque box (`BoxEcurie`).
- En main, colonne des actions du cheval ([E]) : « Mettre le licol ». `EquipementCheval.Equiper` enfile la base (os pris par nom). Deux moitiés de têtière dessinées par code, nuque derrière les oreilles (`reculNuque`), repoussées hors de la tête (`margeTete`, `ecartTete`). Clipser les deux mousquetons (`rayonSaisie`, `rayonClip`) ; la caméra change de côté (`dureeChangementCote`). [E] abandonne. Aucun texte. Cheval immobile (`EnSoin`). Non sauvegardé.
- **Pièges** : `BakeMesh` donne ici une peau déjà dans le monde (2,8 fois trop loin) : utiliser `PeauAnimee` ; la boule doit être dessinée au bout de la courbe, pas au point de contrôle.

### Longe (`Objets/Longe.cs`, `Chevaux/MiniJeuLonge.cs`)
- Corde dessinée par le jeu (`CordeSimulee`, 20 points), pas de modèle Blender. Prefab `Objets/Longe`.
- Roue : « Attacher la longe » (licol requis) → un mousqueton à clipser sur `Attache_Licol_G/D`. « Détacher la longe », la ranger ou la poser libère le cheval.
- **Tenue** (Benjamin : une seule main, pas de rouleau visible) : main droite (`PriseEnMain`, `poignetEnMain`, `doigtsEnMain`), corde qui part du point de prise ; main le long du corps quand elle mène (`mainQuandMene`), sinon devant (`positionEnMain`). Ne déroule que la distance + `mou` 25 cm, jusqu'à `longueur` 1,5 m, retendue depuis ses deux bouts. Sans cheval : roulée comme un lasso.
- **Mené** (`Cheval.Longe`, via `Cheval.Pilote…`) : il suit au-delà de `distanceSuivi` 1,1 m, s'arrête à `distanceArret` 0,9 m (tenant compte de son élan), trotte au-dessus de `vitessePourTrotter` 1,8 m/s. La corde retient : jamais plus de `longueur` ; s'il bute, c'est le joueur qui est retenu.
- **Pas de sprint** longe en main (`IEmpecheDeCourir`).
- **Lâchée** ([G]) : reste clipsée et traîne (`longueurTotale` 2,5 m) ; ne se ramasse pas par terre : « Reprendre la longe » dans la colonne des actions (refusée au-delà de 2,5 m : « Trop loin »). Reprise sans saut : la corde part de la distance du moment (`longueurEnCours`).
- Le filet à foin (`Filet`) est la ficelle verticale qu'on voit parfois devant la tête dans un box, pas la longe.

## Autour du cheval

- **Le rond** (`Chevaux/RondDebourrage.cs`, `IEnclos`, prefab `Chevaux/RondDebourrage`) : enclos de douze côtés (rayon 7,7 m), sol de sable, barrière de pâturage. Gardé comme enclos ; le générateur y pose un cheval sauvage. Sa pancarte : `PancarteRond` (générique `IEnclos`, aussi sur la carrière).
- **La caresse ordinaire** : `Cheval.PoserMainQuiCaresse` pose la main du joueur sur la peau visée (`PeauTouchee`, va-et-vient `amplitudeCaresse`, `frequenceCaresse`). **Provisoire** : Benjamin fera une vraie animation de caresse dans Blender. Depuis le 2026-11-17, `PeauTouchee` passe par `PeauAnimee` (plus de `BakeMesh`) ; `PeauAnimee` ajoute les blend shapes avant les os (morphologies Athlétique, Robuste comprises), comme le rendu.
- **Viser le cheval en entier** : `Cheval.RayonTouche` / `Regarde` testent la boîte de son modèle (tête, queue, pattes), à `porteeInteraction` 3 m (`Interaction`), pas seulement la capsule.
- **Ses actions en colonne** ([E] ouvre, molette, [E] fait ; `UI.md`, `ChoixActions`, `IActionsColonne`) : l'habituelle (monter, seller, laver…) puis Caresser, Brosser (brosse en main), licol et longe. Plus de roue ni d'« État » (2026-11-14 ; ses points se voient quand on le monte).
- **Brossage et pelage** (`Pelage`, `Brosse`, `LavageCheval` en mode brosse) : entretien, voir `Lavage.md`. Un cheval sale ne se brosse pas (`saleteMaxPourBrosser` 0,5).

## Ce qu'il faut posséder (décisions du 2026-11-02, pas codé à l'achat)

| Ordre | Élément | Il débloque | Existe |
|---|---|---|---|
| 1 | Terrain | y vivre, capturer au lasso | oui |
| 2 | Rond (petit, peu cher) | calmer et débourrer sans fuite | oui (bac à sable, pas à acheter) |
| 3 | Écurie | loger, soigner, fiche, séances | oui (pas à acheter) |
| 4 | Carrière | compétences de compétition | oui (pas à acheter) |

Benjamin : un rond à part, pas la carrière (trop grande, trop chère, le cheval y fuirait). Prix dans `ReglagesRanch`, emprise pour le PC : à faire.

## Races et sources (propositions, rien de codé)

Races pour commencer : **Quarter Horse, Paint Horse, Appaloosa, Mustang, Shire**. Chaque race : tempérament de départ, petite base de stats, difficulté de débourrage, taille, prix, robe ; plus un potentiel individuel.

| Race | Tempérament | Forces | Faiblesses | Débourrage | Prix |
|---|---|---|---|---|---|
| Quarter Horse | calme, intelligent | western, sprint | endurance moyenne | facile | moyen |
| Paint Horse | très docile | comme le Quarter, robe pie | un peu moins de sprint | très facile | moyen |
| Appaloosa | affirmé, rusé | endurance, robustesse ; robe mouchetée | têtu | moyen | moyen |
| Mustang | sauvage, craintif | rustique, courageux | compétition moyenne | difficile | bas ou gratuit (capture) |
| Shire | très placide | grand, puissant | lent, pas de saut ni de western | facile | élevé |

- **Sauvages dans la nature** : troupeaux (surtout Mustangs) à capturer. Un cheval sauvage existe en bac à sable.
- **Chez un éleveur** (PNJ, pas fait) : race, âge, tempérament, potentiel, état ; déjà débourré. Transport : remorque ou camionnette, à décider.
- Plus tard : naissance au ranch.

## Reste à faire / questions

- Essayer en jeu l'approche, le lasso sur un cheval et le rodéo.
- Troupeaux sauvages (où, combien, races) ; l'éleveur (où, combien, renouvellement) ; transport.
- Robe par race (`RobeCheval`, couleurs dans les sommets) en attendant les variantes du modèle.
- Rond, écurie et carrière à acheter et poser par le PC.
- La caresse en vraie animation (Blender).

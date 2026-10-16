# Eau : récipients, sources, abreuvoirs, voiture citerne

Dossier : `Assets/Ranch/Scripts/Eau/` (`Recipient`, `Seau`, `Bonbonne`, `PointEauMiniJeu`, `Source`,
`SourceDormante`, `Versement`, `Abreuvoir`, `Citerne`, `TuyauCiterne`, `BoutonPompe`, `PoigneeTuyau`, `SonsEau`).
Prefabs : Objets/Seau, Objets/Bonbonne, Ferme/Source, Paturage/AbreuvoirSimple|Double|Source,
Poulailler/AbreuvoirPoule|AbreuvoirPouleMoyen|AbreuvoirPouleGrand, Vehicules/VoitureCiterne.
Shader : `Assets/Ranch/Shaders/EauDansRecipient.shader`.
Relu le 2026-10-16.

## La chaîne de l'eau

- À la main : seau ou bonbonne en main → [E] sur une source (mini-jeu : remplir) → [E] sur le versement d'un abreuvoir
  (mini-jeu : vider) → les bêtes boivent.
- En voiture : voiture citerne → tuyau dans la source + pompe → [E] près d'un abreuvoir simple ou double (vidage à
  débit fixe), ou tuyau dans la citerne d'un abreuvoir relié à la source + pompe.
- Employé soigneur : les mêmes mini-jeux, pilotés sans souris (voir `Employes.md`).

## Recipient — base de Seau et Bonbonne (`[DefaultExecutionOrder(100)]`)

- Objet d'inventaire et `IInteractif` (posé au sol, [E] le reprend).
- **Stockage** (sur le prefab) : `contenance` (seau 40), `tempsRemplissage` → `DebitRemplissage`. `Eau`,
  `Remplir(q)` et `Vider(q)` (retournent ce qui est vraiment passé), `RestaurerEau`, `EstPlein`, `EstVide`,
  `Remplissage`, `Capacite`.
- **Ouverture** : `hauteurOuverture` (`HauteurTotale`), `rayonOuverture` ; `RayonExterieur` (le corps de la bonbonne,
  plus large, sur lequel tape le jet), `RehausseVersement`.
- **En main** : enfant de la caméra (`main` = son parent au lancement) à `positionEnMain` (réglée sur le script),
  balancement de marche. Pendant un mini-jeu : `Tenir(position, rotation)` le place dans le monde (mélange en douceur)
  et `Occupe = true` ; `Lacher()` le ramène, puis `Occupe = false`. `Secouer(force)` : tremblement sous un jet.
- **Eau visible** : un cylindre (`volumeEau`) coupé par un plan horizontal dans le shader EauDansRecipient (propriétés
  `_PlanPoint`, `_PlanNormale` passées par MaterialPropertyBlock) ; ballottement (ressort amorti selon les
  accélérations et les rotations) ; `NiveauEauMonde` cherche la hauteur de surface qui garde le bon volume quand il
  penche (sert au versement).
- `Poser()`, `PoserA()`, `Porter(mainEmploye)`, `Sortir`, `Ranger` (caché, remis sous `main`), `Copier()` (exemplaire
  acheté : vide, rangé), `rangeAuDepart` (le modèle caché des bonbonnes achetées). `reglages.seauPleinAuDepart`.
  Liste statique `Tous`, `EstPose`.
- **Seau** : ouvert, on voit l'eau par le haut. **Bonbonne** : plastique translucide, eau par un goulot étroit, bouchon
  sur charnière qui s'ouvre pendant un mini-jeu.

## PointEauMiniJeu — base de Source, SourceDormante, Versement

- `Decrire` est scellé : sans récipient en main → rien ; utilisé par un employé → « X s'en sert » ; sinon
  `DecrireAvecRecipient` (surchargeable).
- `PlacerOutil` : le seau tenu par le centre de son ouverture, à (hauteur, distance), penché de `inclinaison`.
  `LireRecipient(out ouverture, out axe)` : la position réelle du seau dans le plan du point d'eau.
- `FaireCoulerEau()` (abstrait), chaque image. `DessinerEpaisseur(...)` : un filet d'eau en LineRenderer qui s'affine
  en accélérant, avec des renflements qui descendent (`ondulation`).
- **Employés** : `Utiliser(employe, seau)`, `Liberer`, `PoseDepart(seau, out pos, out rot)` (où amener le seau),
  `PiloterEmploye()` (chaque dérivé règle hauteur et inclinaison comme le ferait un joueur), `HauteurDepartEmploye`,
  `DistanceEmploye`, `QuandEmployeCommence()`.

### Source (à jet) — `[DefaultExecutionOrder(50)]`
- Un filet en vraie parabole (`hauteurBec`, `vitesseSortie` vers +Z local) jusqu'au bassin (`hauteurBassin`) : ce
  qu'on voit est ce qui compte, on vise à l'œil.
- Avec un seau : le filet s'arrête sur le flanc (tout rejaillit) ou entre par l'ouverture (il continue dedans jusqu'à
  l'eau, change de couleur et s'affine). Débit = `DebitRemplissage` × alignement (angle entre l'axe du seau et le
  filet, `toleranceAngle` 30°). Le son monte avec le niveau.
- `PointBassin` (`centreBassin`) : où l'on plonge le tuyau de la voiture citerne.
- Employé : il place l'ouverture sur la trajectoire, inclinée face au filet.

### SourceDormante (bassin calme)
Un seau vide flotte (`HauteurMinimale` selon `enfoncement` et le remplissage) : il faut le descendre puis le pencher
pour que le bord passe sous la surface (`hauteurSurface`) ; débit max à `profondeurDebitMax` ; plus rien si
l'ouverture regarde vers le bas (`inclinaisonMax`). Plouf en touchant l'eau. Les employés ne s'en servent pas.

### Versement (sur chaque abreuvoir) — `[DefaultExecutionOrder(50)]`
- On tient le seau au bord du bac. L'eau sort quand la surface (plane, `NiveauEauMonde`) dépasse le bord le plus bas ;
  force = charge / `chargeMax` ; sortie ≤ min(`debitMax` × force, `abreuvoir.DebitEntree`).
- Le jet part à la vitesse de Torricelli × `facteurVitesseJet`, en parabole : il tombe dans le bac (compte), sur un bord
  ou au sol (perdu). Seule l'eau qui tombe dans le bac entre (`abreuvoir.Ajouter`).
- Repère : +Z côté joueur, le bac centré sur l'origine ; `demiLargeurInterieure`, `demiLargeurExterieure`,
  `hauteurBords`.
- Employé : il penche vite jusqu'à ce que l'eau coule, puis corrige d'après le point d'impact (moins si le jet passe
  par-dessus, plus s'il tombe court).

## Abreuvoir

- `GenreAbreuvoir` : Simple, Double, Source (l'ordre est sauvegardé). AbreuvoirSimple est offert avec chaque
  pâturage ; Double et Source s'achètent. Poulailler : AbreuvoirPoule (posé dans chaque poulailler),
  AbreuvoirPouleMoyen et AbreuvoirPouleGrand (magasin de matériel ; listés dans les réglages).
- **Bac** : `contenance`, `remplirAuDepart` + `remplissageDepart`, `tempsRemplissage` → `DebitEntree`. `Eau`, `Niveau`,
  `Ajouter(q)` (déclenche `EauVersee` et `SignalerEau` du pâturage où il se trouve ; retourne ce qui est entré),
  `Retirer(q)`, `Restaurer(eau)` (sans faire accourir les bêtes), `Agiter(force)` (la surface ondule), `EstPlein`.
- **Relié à la source** (`RelieALaSource`) : une citerne (`contenanceCiterne` 800, `tempsRemplissageCiterne`) remplit
  le bac à mesure qu'il descend ; `Ajouter` va dans la citerne. `StockCiterne`, `CiternePleine`, `RestaurerCiterne`,
  jauge `jaugeCiterne`, raccord du tuyau (`EntreeTuyau`, `DirectionEntreeTuyau`). Les employés ne s'en occupent pas.
- **Places des bœufs** : les deux longs côtés (avant, arrière), une place par bête le long de `longueurAuge`, rangées
  d'attente derrière ; chaque bête prend le côté accessible le plus proche (dans son pâturage, rien de solide).
  `PlacePour`, `AuBord`, `ChangerDeCote` (bloquée), `FacePour`, `Liberer`. Les poules ont leur propre placement.
- `FormeLocale` et statique `BoiteDesMeshes(racine)` : la boîte des meshes (pose, contours du PC, employés).
- Liste statique `Tous` (un pâturage a pour siens ceux de sa zone ; un poulailler tient sa propre liste).
- Niveau affiché lissé entre `hauteurSurfaceVide` et `hauteurSurfacePleine`.

## La voiture citerne (prefab Vehicules/VoitureCiterne)

Composants : `VoitureCiterne` (un Vehicule qui refuse de partir tuyau sorti), `Citerne` (la cuve), `TuyauCiterne`,
deux `BoutonPompe` (Marche, Arrêt), deux `PoigneeTuyau` (le support, le bout). Achetée au magasin de matériel (il faut
déjà une bonbonne) : elle attend, cachée, devant le magasin, et s'active à l'achat.

- **Citerne** : `contenance` 800, `tempsRemplissage`, `tempsVidage`, jauge. Pompe en marche :
  tuyau dans la source → la cuve se remplit ; tuyau dans la citerne d'un abreuvoir relié → la cuve s'y vide (au plus
  lent des deux). Elle s'arrête seule (`PeutPomper`). [E] sur la cuve, garée à moins de `portee` d'un abreuvoir simple
  ou double, tuyau rangé → vidage à débit fixe. Repartir en voiture coupe tout.
- **TuyauCiterne** : états Range, EnMain, AuSol, DansSource, DansAbreuvoir. On le prend par une poignée (mains vides) ;
  le bout suit la main. Tant qu'on le tient, `Interaction` ne propose que ses gestes (`GererEnMain`) : près du bassin
  d'une Source (`porteeSource` 4 m) le plonger ; près du raccord d'un abreuvoir relié le brancher ; en visant la
  voiture le ranger ; sinon le poser au sol. Au-delà de `longueur` (20 m) il échappe des mains. Dessiné en
  LineRenderer : il traîne au sol puis remonte dans l'axe de l'embout.
- **BoutonPompe** : Marche lance, Arrêt coupe ; le bouton de l'état en cours s'allume. Pas de chiffres à l'écran : les
  niveaux se lisent sur les jauges.

## Sons

`SonsEau` fabrique les sons par code (aucun fichier audio) : `Ecoulement` (boucle de bulles), `Plouf`, et
`Creer(nom, données, crête, fondu)` (normalise et boucle sans clic ; réutilisé par `SonsFoin`). Partout, la hauteur du
son monte avec le remplissage, comme une bouteille.

## À savoir

- Le seau de départ doit être lié dans `Mains.seauDeDepart`, et les modèles dans `InventaireJoueur.modeleSeau` /
  `modeleBonbonne` : sinon erreurs au lancement, achats impossibles.
- Ne pas supprimer/recréer le prefab Seau (bug « seau sur la tête », voir la mémoire du projet).

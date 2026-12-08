# Eau : récipients, sources, abreuvoirs, voiture citerne

Dossier : `Assets/Ranch/Scripts/Eau/` (`Recipient`, `Seau`, `Bonbonne`, `PointEauMiniJeu`, `Source`,
`SourceDormante`, `Versement`, `Abreuvoir`, `BouchonAbreuvoir`, `Citerne`, `TuyauCiterne`, `BoutonPompe`, `PoigneeTuyau`, `SonsEau`).
Prefabs : Objets/Seau, Objets/Bonbonne, Ferme/Source, Paturage/AbreuvoirSimple|Double|Source,
Poulailler/AbreuvoirPoule|AbreuvoirPouleMoyen|AbreuvoirPouleGrand, Vehicules/VoitureCiterne.
Shader : `Assets/Ranch/Shaders/EauDansRecipient.shader`.
Relu le 2026-12-08 (la bonbonne coûte 35 $, `ReglagesRanch.prixBonbonne` ; avant 600 ; achetée, elle n'arrivait pas : le prefab Joueur n'a pas de bonbonne cachée, elle est faite depuis `ReglagesRanch.modeleBonbonne`, prefab Objets/Bonbonne, `InventaireJoueur.PreparerModeleBonbonne`) ; 2026-11-25 (récipient posé dans une scène) ; 2026-11-12 (fiche allégée : historique retiré).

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
- **En main** : accroché au point de tenue (`Mains.PointDeTenue`, la main sur l'anse : voir `Objets.md`, « Prise en main ») à
  `positionEnMain` (réglée sur le script), balancement de marche ; suit la direction du regard, pas son inclinaison. Pendant un mini-jeu : `Tenir(position, rotation)` le place dans le monde (mélange en douceur)
  et `Occupe = true` ; `Lacher()` le ramène, puis `Occupe = false`. `Secouer(force)` : tremblement sous un jet.
- **Posé tout seul dans une scène** (sans parent ; 2026-11-25) : il est au sol et se prend (avant : il se croyait en main, erreur à chaque image) ; `Sortir`
  le donne au joueur qui le prend.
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

- `Decrire` est scellé : sans récipient en main → `DecrireSansRecipient` (rien par défaut ; un Versement montre
  `abreuvoir.Etat`, « Abreuvoir : 16 / 20 L ») ; utilisé par un employé → « X s'en sert » ; sinon
  `DecrireAvecRecipient` (surchargeable ; le Versement y ajoute aussi l'état : « Vider le seau · Abreuvoir : … »).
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
- **Abreuvoir siphoïde** (poulailler) : le « bac » est le trou du haut de la cuve (`demiLargeurInterieure` = rayon du
  trou, `demiLargeurExterieure` = rayon de la cuve : l'eau qui tombe à côté est perdue) ; `arriveeDansLeBac` arrête le
  jet dans le col (au lieu de la surface de l'eau) ; `bouchon` (`BouchonAbreuvoir`) : au début du geste du joueur,
  s'il est fermé (`attendBouchon`), le curseur apparaît et la souris ne pilote pas le seau (`OutilALaSouris` faux) :
  un clic près du bouchon à l'écran (`rayonClicBouchon`, 60 px en 1080 p) l'ouvre, puis le curseur se verrouille et
  on verse. En repartant (`Terminer`), le bouchon se referme. Un employé l'ouvre au début de son geste
  (`QuandEmployeCommence`) et le referme à la fin (`QuandEmployeFinit`, appelé par `PointEauMiniJeu.Liberer`).

### BouchonAbreuvoir
Sur la charnière du bouchon d'un abreuvoir siphoïde (pas un IInteractif : on l'ouvre dans le mini-jeu) : `Ouvert`,
`Ouvrir()`, `Fermer()`, `Centre` (là où l'on clique), `Souligner(bool)` (le `contour` blanc très léger, montré tant
qu'on doit cliquer dessus : une copie un peu plus grosse de ses formes, matériau `Genere/Materiaux/Contour` sur le
shader `Shaders/Contour.shader` qui ne dessine que les faces arrière, blanc à 50 % : seul le bord se voit), `angleOuvert`, `dureeOuverture`, `ouvertAuDepart`. Il pivote
autour de l'axe X de la charnière.
- Employé : il penche vite jusqu'à ce que l'eau coule, puis corrige d'après le point d'impact (moins si le jet passe
  par-dessus, plus s'il tombe court).

## Abreuvoir

- `GenreAbreuvoir` : Simple, Double, Source (l'ordre est sauvegardé). AbreuvoirSimple est offert avec chaque
  pâturage ; Double et Source s'achètent. Poulailler : AbreuvoirPoule (posé dans chaque poulailler),
  AbreuvoirPouleMoyen et AbreuvoirPouleGrand (magasin de matériel ; listés dans les réglages) : des abreuvoirs
  **siphoïdes** (voir `Poulailler.md`).
- **Siphoïde** (`siphoide` coché) : `Eau` est le total (cuve + coupelle). La coupelle est une vraie petite réserve
  (`partCoupelle` du stock, 0,1) : on verse dans la cuve (`Ajouter`), la cuve la remplit par le tube petit à petit :
  débit le plus fort = coupelle / `secondesRemplissageCoupelle` (10 s), multiplié par l'ouverture du flotteur
  (1 − niveau de la coupelle, au moins 0,15) : fort au début, puis de plus en plus lent (~15 s de vide à pleine). On
  voit l'eau arriver en flaque sous le filet, qui s'étale jusqu'aux bords pendant le premier tiers (`EtendueSurface` :
  la coupelle est plate, une surface de toute sa largeur ferait croire qu'elle est pleine), puis monte ; la surface
  n'apparaît que quand la coupelle a de l'eau (pas la cuve). Le filet (`filetCoupelle`, du flotteur à la surface qui
  monte, plus fin quand le débit baisse), les gouttes là
  où il touche l'eau (`gouttesCoupelle`), la surface qui ondule, et on entend un glouglou (`sonCoupelle`,
  `volumeCoupelle`) ; on boit dans la coupelle (`Retirer`, `EauABoire`). Les
  poules ne viennent boire que si la coupelle a de l'eau. Tant que la cuve en a, la coupelle se remet à niveau. Le
  niveau de la cuve se lit sur la pancarte du poulailler.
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
- Le matériau `Genere/Materiaux/Contour` (shader `Ranch/Contour`) est **réservé au bouchon** ; le PC a son propre `ContourPC` (URP Unlit). Partagés, reconstruire une maison remettait le bouchon tout blanc.

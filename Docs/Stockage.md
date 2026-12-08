# Stockage : coffres, armoire, menu glisser-déposer

Dossier : `Assets/Ranch/Scripts/Stockage/` (`Stockage`, `Coffre`, `Armoire`) + `Scripts/UI/MenuStockage.cs`,
`Scripts/UI/CaseGlissable.cs`.
Prefabs : `Prefabs/Stockage/Coffre` (un seul prefab pour tous les coffres), `Prefabs/Stockage/Armoire`.
Générateur : `ConstructeurStockage` ; migrations `AjoutCoffresPoulaillers`, `AjoutCoffresPaturages`, `AjoutArmoire`.
Relu le 2026-12-08 (une poule prend une case du coffre d'un véhicule : `Vehicules.md`) ; 2026-12-03 (case gardée par un salarié, grisée ; benne du pick-up : contenu sauvé une seule fois, et retrouvé au chargement) ; 2026-11-28 (coffre des véhicules) ; 2026-11-25 (coffre des box) ; 2026-11-18 (contenu des rangements sauvé) ; avant : 2026-10-16.

## Stockage — base de tout rangement

- `nom` (titre du menu, invite), `nombreCases` (un objet par case), `casesParLigne` (le menu passe à la ligne).
  Réglés sur le prefab ou l'instance.
- Une case garde un `IObjetInventaire` rangé (caché, avec ce qu'il contient : eau, œufs, graines…).
- API : `Case(i)`, `Remplacer(i, objet)` (met l'objet ou rien, rend l'ancien), `CaseDe(objet)`, `CaseLibre` (-1 :
  plein), `Contient(type)`, `Occupees`, `NombreCases`, `Devant` (où se tient un employé : 1 m devant son +Z),
  `Ouvert` (vrai pendant que son menu est ouvert : le couvercle ou les portes s'ouvrent).
- [E] « Ouvrir : Coffre (2/6) » (refusé avec une bête menée ou la brouette) → `MenuStockage.Ouvrir(this, mains)`.
  Un rangement visé s'ouvre même avec un objet à poser en main (pour l'y ranger).
- Liste statique `Tous`. `InventaireJoueur.Possede(type)` regarde aussi dans les rangements.
- **Débogage** (inspecteur, section « Débogage ») : `deboguerCases` + `casesDebogage` (une ligne par case, dans
  l'ordre : cochée, type d'objet, remplissage 0–1 ; même structure que l'inventaire du joueur,
  `InventaireJoueur.CaseDebogage`). Coché, le contenu est remplacé au lancement et à chaque modification en Play :
  une case garde son objet s'il est du bon type, sinon en reçoit un neuf (`InventaireJoueur.Nouveau`, qui a les
  modèles) rempli par `InventaireJoueur.Remplir` (eau, graines, œufs) ; une case décochée ou sans ligne est vidée (ce
  qui en sort reste caché). À régler sur le rangement de la scène, pas sur le prefab. `Update` est virtuel : un
  rangement dérivé appelle `base.Update()`.

## Coffre et Armoire

- **Coffre** : couvercle sur charnière qui s'ouvre (`angleOuvert`, `dureeOuverture`, en temps réel). Un par
  poulailler (dehors, contre le grillage de gauche ; 4/6/8 cases selon la taille) et un par pâturage (dehors, à gauche
  de l'entrée ; 4 à 12 cases selon le niveau), un par box à cheval (2026-11-25 : prefab `BoxEcurie`, façade côté allée, à droite de la porte ; 6 cases ; `AjouterCoffreDeBox`). Le coffre du poulailler de Stanley contient au début du tutoriel le
  panier, le seau et un sac de graines.
- **Armoire** (8 cases, deux portes) : contre la maison du ranch (MaisonRanch, à droite de la porte) et sur le porche
  de Stanley. C'est par elle que passe le matériel des salariés (voir `Employes.md`). `Armoire.Toutes`.

## Coffre d'un véhicule (2026-11-28)

`CoffreVehicule` (`Scripts/Vehicules`) : le coffre d'un véhicule est un rangement (à mettre sur le prefab du véhicule ; le pick-up 4x4 le
reçoit seul sur sa « Benne », 6 cases, `Stockage.Configurer`). **Seulement en visant le coffre** (la benne ; jamais depuis une portière).
« Ouvrir : Benne (2/6) » ouvre le menu ; rien n'y va tout seul. Son menu a une case de plus, « dans les mains » (à gauche, `CaseGlissable.deLaMain`),
pour glisser ce qu'on porte à deux mains. (`Stockage.Interagir` est virtuel depuis : `CoffreVehicule` le change.) **Ce qui est dans un coffre de véhicule se
voit** à la place de sa case (les autres rangements cachent toujours leurs objets). Il garde
aussi les affaires portées à deux mains (`ObjetTransportable`) : jamais vers la barre d'inventaire, un clic les remet dans les mains.
**Et les poules** (2026-12-08) : la poule dans les bras est dans la case « dans les mains » ; glissée dans une case, elle y prend la place
d'un objet et se pose dans la benne ; seulement dans le coffre d'un véhicule (ni la barre, ni une armoire). Détail : `Vehicules.md`.
**La case d'un objet pris par un salarié est GARDÉE** (2026-12-03, Benjamin : « quand un employé prend quelque chose dans un stock,
l'emplacement, je ne peux rien ranger dessus, il est grisé ») : `Stockage.Reserver(case, objet, salarié)` quand il prend un seau, un sac
ou un panier ; la case n'est plus « libre » (`CaseLibre` la saute), le menu la grise (fond et cadre gris) et refuse d'y poser quoi que
ce soit. Elle se libère quand cet objet est rangé n'importe où (`Remplacer`), qu'il n'existe plus (sac vide) ou que le salarié ne
travaille plus pour le joueur. Le salarié range d'abord dans SA case (`CaseLibrePour(objet)`). Pas sauvé.
**Sauvegarde du coffre d'un véhicule** (corrigé le 2026-12-03, Benjamin : « les paniers mis dans la benne sont tous sur la carte et je
peux les doubler ») : ses objets visibles passaient pour « posés dans le monde » et étaient sauvés DEUX fois (avec la benne et au sol) ;
et au chargement, la benne n'avait pas encore son coffre (créé au premier besoin), son contenu était perdu et les copies réapparaissaient
libres. Maintenant : rien de ce qui est dans un rangement n'est sauvé comme posé (`Sauvegarde.SauverObjets`, `DansUnRangement`), et
le coffre de chaque véhicule est créé avant de remplir les rangements (`RestaurerStockages`).
Détail : `Demenagement.md`.

## MenuStockage (un MenuFlottant, voir `UI.md`)

- Créé par code à la première ouverture ; centré, scène floutée derrière, souris libre ; [E] ou Échap ferme.
- Titre + cases du rangement en lignes centrées (`casesParLigne`), cadre blanc léger.
- Pendant qu'il est ouvert, les cases de la barre d'inventaire deviennent aussi des `CaseGlissable`.
- **Glisser-déposer** (clic gauche maintenu) entre n'importe quelles cases : rangement ↔ inventaire, ou pour
  réorganiser ; lâché sur une case occupée, les deux objets s'échangent.
- **Clic simple** sur un objet du rangement : il va dans la première case libre de l'inventaire (sans éclat vert).
- Se ferme si le rangement disparaît ou est désactivé.

## Les coffres achetés (depuis le 2026-10-18)

Au magasin de matériel (groupe « Rangements »), trois tailles : **petit** (4 cases, `CoffrePetit`, échelle 0,8), **moyen**
(6 cases : le coffre d'origine, `TypeObjet.Coffre`) et **grand** (10 cases, `CoffreGrand`, échelle 1,3). Prix :
le champ « Prix » de chaque prefab de coffre (60, 100, 170 par défaut) ; prefabs : `coffresAchetes` ; images : `imagesCoffres` ; `RangCoffre(type)`.
Chacun est un `ObjetAPoser` (`CoffrePetit` et `CoffreGrand` ajoutés en fin d'énumération) : en main, on l'accroche au grillage d'un poulailler
(`PoseObjets.PlacerCoffre` ; la boîte des meshes est multipliée par l'échelle du prefab). Posé, l'instance reçoit un `Deplacable` ajouté par le code
(`Configurer`) : le PC peut le déplacer ou le ranger dans le stock (refusé s'il contient des objets :
`ZoneRanch.RefusStock`). **Accroché au grillage d'un poulailler (et nulle part ailleurs)** : un coffre ne se pose jamais au sol. À moins de 2,5 m
d'un côté (hors celui de la barrière), il s'accroche dehors, contre le côté visé, le dos à 6 cm du grillage (le pivot du
modèle est au milieu de son dos, l'avant vers +Z, ouvert vers l'extérieur), et se cale sur la place la plus proche du regard : chaque **partie de grillage** (entre deux poteaux, tous les 1,5 m) a deux places, au quart et aux trois quarts (jamais à cheval sur un poteau) ; deux coffres au plus par partie, sans se chevaucher (`Poulailler.Amarrer` / `Amarre`, `RetenirCoffre`, et l'emprise réelle des coffres déjà posés, `CoffrePose.EmpriseAuSol`).
**Pâturage** (`Paturage.Amarrer` / `Amarre`) : seulement sur la clôture du côté de l'entrée (celui de la barrière ; sinon -Z), sur les deux parties blanches de part et d'autre de la barrière (4 m au milieu), à hauteur de main (55 cm au-dessus du pâturage, entre les deux lisses, comme le coffre offert ; la hauteur ne dépend plus du point visé, qui peut tomber sur une lisse), le dos à 10 cm de la clôture, deux places par partie entre deux poteaux (tous les 3 m) ; tous les rangements déjà là (`Stockage.Tous`, emprise réelle) comptent pour le chevauchement. Le point visé est l'intersection du regard avec le plan vertical de la clôture (pas l'impact du rayon, qui passe entre les lisses ; portée 3,5 m). Aucune phrase d'aide quand on ne vise pas une place. L'aperçu n'apparaît que là où l'on peut poser (pas de contour vert ou rouge). **Ramasser** : un coffre posé porte `CoffrePose` (rang, emplacement) ; vide, la touche de
dépose (G) en le visant le remet dans l'inventaire (`Interaction`) et libère sa place le long du grillage ; l'invite l'indique.
Migration « coffre à vendre au magasin de matériel » (`AjouterCoffreAchetable` : crée les deux
variantes de prefab et remplit les réglages ; dans « Mettre à jour les prefabs et les scènes »). Pas sauvegardé.

## Sauvegarde du contenu (2026-11-18, Benjamin : « tu as enlevé mes sacs de graines dans le coffre ? »)

`Sauvegarde.SauverStockages` : chaque rangement non vide (`Stockage.Tous`) avec son chemin dans la hiérarchie, sa place et ses objets
par case (format des objets de l'inventaire : eau, œufs, graines, foin, reste ; pas le tuyau ni les selles, brosses, licols et longes de la
scène, qui retournent à leur place). Au chargement (`RestaurerStockages`, après les coffres posés et les poulaillers) : le rangement est
retrouvé (même chemin, le plus près de sa place à 3 m ; sinon le plus proche à 0,75 m), vidé, puis rempli d'objets neufs
(`InventaireJoueur.Nouveau`). Une ancienne sauvegarde (`stockagesSauves` faux) ne touche à rien.

## Ajouter un rangement

Une classe qui hérite de `Stockage` (avec son animation d'ouverture), un prefab dans `Prefabs/Stockage`, et rien
d'autre : `MenuStockage` est réutilisé tel quel.

# Ferme : le PC (appli + vue iso), la propriété, les éléments déplaçables, le lit, la chaise

Dossier : `Assets/Ranch/Scripts/Ferme/` (`PosteDeGestion`, `EcranPC`, `VueTachesPC`, `KitPC` (voir aussi `Employes.md`), `ZoneRanch`,
`Propriete`, `Deplacable`, `BatimentAchete`, `Lit`, `ChaiseABascule`, `MaisonDuTerrain`) ; `Scripts/UI/TraceurUI.cs` ; `Scripts/Commun/HerbeTerrain.cs` + `HerbeTerrainBroutage.cs`.
Prefabs : `Prefabs/Ferme/` : MaisonRanch (PC, armoire, lit ; niveau 1 et bac à sable), MaisonDepart (maison livrée avec un terrain), MaisonStanley
(plus grande, avec porche ; carte principale), Grange, Source, Lit, ChaiseABascule ; et les maquettes des clans (GrandeMaison,
GrandeMaisonHill, EcurieHill, ArenaRodeoHill, PoulaillerHill, PaturageHill, MaisonReed, GrangeDelavee, GrangeRouge,
Eolienne, VillaFox, PortailFox, ArcheHill, ArcheReed : sans script de jeu).
Relu le 2026-12-29 (le ranch unique vu au PC) ; 2026-12-22 (navigation dans la vue, touches à l'écran ; pose contre une clôture) ; 2026-12-08 (PC : onglets Ranch / Salariés, stock en colonne, menu d'un élément cliqué : Déplacer / Ranger / Vendre ; le joueur emmené par une maison déplacée est reposé et dégagé ; la caméra du PC suit l'écran) ; 2026-12-07 (le foin acheté attend au stock du PC) ; 2026-12-02 (audit : bâtiments achetés en une table, `BatimentAchete` ; carrière en séance pas rangeable ; maison livrée avec un terrain des Fox) ; 2026-11-24 (toits transparents) ; 2026-11-22 (PC refait en appli plein écran + vue iso, d'après la maquette validée « PC du ranch ») ; avant : 2026-11-12.

**Essai du ranch dans la forêt (2026-12-29, `RanchForet.md`)** : là, la colonne « Stock » devient « Construire », et un morceau de forêt ou un chantier a son menu (`PosteForet`, `EcranConstruire`). Ailleurs, le PC ne change pas.
**Essai « Le ranch qui grandit » (`RanchQuiGrandit.md`)** : une construction coûte des dollars et des troncs, le foin se lit dans la réserve, et la paie du jour est là.

**Le ranch unique (2026-12-29, `Generateurs.md`)** : une propriété trop grande pour la vue (plus de 105 m) s'ouvre autour du PC, sur 70 m (`vueDepartMax`).
**Les sapins gênent** : on ne pose rien là où un arbre en série a son pied (`ForetDesCollines.ArbreDans`).

## PosteDeGestion : le PC du bureau (`[DefaultExecutionOrder(10)]`) — refait le 2026-11-22

Maquette validée par Benjamin : https://claude.ai/artifact/TYV8R6RhjgG67m1x6PNErX (« franchement trop bien »). Codé le 2026-11-22, compile,
**pas encore vu en jeu**.

[E] sur le PC : **la caméra glisse jusque devant le vrai moniteur** (son objet « Dalle », 54 × 34 cm ; `partEcran` 0,8 de la hauteur de
l'écran du jeu, `dureeApproche` 0,45 s) et **l'appli s'allume sur sa dalle** (2026-11-22, Benjamin : « on voit l'écran du PC, pas
totalement full ») : `EcranPC`, taille fixe de 1144 × 720 points (+25 % le 2026-11-22 : « grossir un peu ») mise à l'échelle sur la dalle projetée (`RectDuMoniteur`) ; sans dalle,
au milieu de l'écran du jeu. Style `KitPC` : papier crème, encre brune, Merriweather / Source Sans 3. Pas de vue du ranch dans l'appli.
**La vue iso** se dessine dans l'écran du moniteur, sous les panneaux de l'appli : une seconde caméra (« Caméra de la vue du PC », copie
de celle du joueur) dessine dans une image (`RenderTexture` à la taille en pixels de la zone des pages, `EcranPC.ContenuEcran`), montrée par
une `RawImage` au fond de cette zone (2026-11-22 : dessinée directement à l'écran, URP la passait par-dessus l'interface et cachait le panneau
des tâches) ; les points de la souris et du monde passent de l'écran du jeu à l'image par `DecalageVue` ; hors de cette zone, la souris ne vise rien et la molette ne zoome pas. Souris libre, seau et objet tenu cachés, `MiniJeuEnCours` et `RegardBloque`
vrais. Échap ou clic droit lâche d'abord ce qu'on tient, puis ferme le menu ouvert (ou la fenêtre de vente), puis ferme le PC ; dans la
vue des tâches d'un salarié, ils reviennent à la page Salariés (d'abord la liste ouverte des tâches).
- **Barre du haut** : « Ranch · nom de la propriété », jour et heure, argent, « Fermer ». **Barre de gauche** : deux onglets, **Ranch**
  et **Salariés** (2026-12-08, Benjamin : « un seul endroit où on peut organiser le terrain… et une option pour les vendre », « pas fan
  du stock puis d'un autre menu qui sert à rien à part ouvrir un menu pour déplacer » ; plan validé). Le PC s'ouvre sur **Ranch**.
  Un troisième, **Livraison**, seulement dans l'essai de la boucle complète (2026-12-28, à voir en jeu) : `LivraisonProtegee.md`, « Préparer sa livraison au PC ».
- **Ranch** (`PosteDeGestion.OuvrirRanch`, mode `Reorganiser`) : la vue iso du ranch, toujours, cadrée sur la propriété à droite de la
  **colonne du stock** (`EcranPC.LargeurColonne` 282 points = `PosteDeGestion.PartColonneStock` 0,27 de la vue).
  - **Colonne du stock**, à gauche : tout ce que le joueur possède et peut poser (terrains, poulaillers et bâtiments achetés, bêtes,
    chevaux, éléments rangés, objets rendus par une vente : `PosteDeGestion.Stock()`), regroupé par nom et rangé sous le titre de sa
    catégorie ; chaque ligne : image, nom × nombre, description, **« Poser »** (ou **« Prendre »** pour un objet → inventaire,
    « Inventaire plein » sinon) et **« Vendre X $ »** pour ce qui est acheté et pas encore posé (pâturage, poulailler, bâtiment).
    « Poser » : l'objet suit la souris dans la vue (contour vert / rouge, aperçu `Fantome`, [R] tourne), un clic le pose ; bandeau
    « Poser : X » + « Retour ».
  - **Un clic sur un élément posé** ouvre **son menu à côté du clic** (contour or, `PosteDeGestion.ElementDuMenu` / `PointDuMenu`) :
    son nom, son contenu (« n / max bêtes », « n poules dedans », sinon sa description), puis **Déplacer** (l'élément suit la souris ;
    bandeau « Déplacer : X » + « Retour »), **Ranger au stock** (grisé, la raison en rouge dessous : `ZoneRanch.RefusStock` : la
    maison, un pâturage où vivent des bêtes, un rangement plein, un poulailler habité, du foin dans la grange, des chevaux dans
    l'écurie, un cheval en séance dans la carrière) et **Vendre +X $** (grisé, la raison dessous : `Revente.Prix`). En bas, **Retour** ferme le menu ; le bandeau d'un déplacement a aussi « Retour », qui revient au menu de l'élément. Un clic ailleurs dans
    la vue ouvre le menu de l'élément cliqué ou le ferme.
- **Vendre** (2026-12-08, Benjamin : « revendre ses pâturages… la moitié du prix », « j'ai pas réussi à vendre un poulailler » ; choix :
  tout ce qui est acheté) : depuis le menu d'un élément ou la colonne du stock → fenêtre au milieu « Vendre … pour … $ ? »
  [Oui, vendre] [Non] (Échap ou clic droit = Non). Tout passe par `Ferme/Revente.cs` :
  - `Revente.Prix(élément, out refus)` : pâturage acheté (pas de bête), poulailler acheté (`Rang` > 0 : pas de poule, pas d'œuf qui
    couve, son coffre vide), grange / écurie / carrière (`BatimentAchete.RefusRanger`), coffre posé (vide) ; « Livré avec le ranch » pour
    le reste, « C'est ta maison ». Prix = prix d'achat × `ReglagesRanch.partRevente` (0,5).
  - `Revente.Vendre` : l'argent, puis ce qu'on avait ajouté dedans va au stock du PC (`ZoneRanch.ObjetsEnAttente`, sauvé dans
    `ProprieteSauvee.objetsEnAttente`) : abreuvoirs en plus et grand râtelier d'un pâturage, mangeoires et abreuvoirs posés dans un
    poulailler (« Prendre », catégorie Nourrir). Perdus : eau, foin, graines, œufs des nids, herbe. L'élément est détruit (plus sauvé).
    `Revente.VendreEnStock` pour le stock.
- **Salariés** (mode `Ecran` : la seule page sans vue) : « À payer aujourd'hui » + « Tout payer », puis une carte par salarié (avatar,
  salaire, état en couleur, loyauté, tâches en puces, « Payer », « Gérer »). **« Gérer »** → mode `Taches` : la vue iso et `VueTachesPC`
  (voir `Employes.md`), bouton « ← Salariés ».
- **Les toits** (2026-11-24) : pendant la vue iso, le toit et la charpente des granges et des écuries sont presque transparents (`ToitsPC`, opacité
  0,12) et la souris vise à travers ; ils reviennent en quittant la vue.
- **La vue iso** : la caméra vise un point du sol (`focus`) à une `distance`, inclinée de `inclinaisonVue` (50°) et tournée de `angleVue`
  (45°) par rapport à l'axe de la propriété. **Clic droit maintenu + glisser de gauche à droite tourne la vue** autour du point regardé
(remis droit à chaque ouverture du PC) ; un clic droit court (sans glisser) fait comme Échap. Clic gauche (sur le ranch) ou molette maintenus + glisser déplace ; la molette zoome (`zoomParCran` 9 %, `reactiviteZoom` 8 ; 20 % jusqu'au 2026-12-22 : « ça va beaucoup trop vite ») en gardant le point
  sous la souris ; distance entre 3,5 (`DistanceMin`) et `DistanceMax` (la propriété entière × `margeDezoom`, dans `limitesHauteur`). `CadrerSur(centre,
  taille)` y glisse en douceur. Les anciens champs du panneau du stock restent sur le prefab mais sont cachés.
- **Naviguer dans la vue** (2026-12-22, essayé : « là, c'est beaucoup mieux » ; zoom et recentrage repris ensuite, VALIDÉS : « c'est validé » ; Benjamin : « beaucoup trop rapide », « je veux vraiment que ça soit plus agréable, plus fluide ») :
  - Réglages sur `PosteDeGestion`, « Naviguer dans la vue » : `vitesseGlisse` 0,6 (1 = le sol suit la souris), `vitesseTour` 0,18 °/pixel, `reactiviteSouris` 14 (douceur),
    `vitesseRecentrage` 6, `reactiviteApercu` 20. Les gestes suivent le curseur (`glisseSouris`), pas `Mouse.delta`, qui dépend des dpi de la souris.
  - Sur le ranch, un clic agit au **relâchement**, s'il n'a pas glissé (6 pixels) : maintenu, il déplace la vue. Dans les tâches d'un salarié : à l'appui, comme avant.
  - **Clic sur un élément** (pâturage ou autre) : son menu s'ouvre et la vue se recentre sur lui (`RecentrerSur`), au milieu de la place qui reste entre
    la colonne du stock et le menu (`PartMenu`) ; elle ne recule que s'il n'y tient pas. Le menu suit son élément ; il se ferme quand
    on **dézoome**, ou quand l'élément sort de la vue. La vue tourne autour du milieu de la partie libre.
  - **Les touches à l'écran** (`EcranPC.ConstruireTouches`, exception demandée à « aucun texte d'aide ») : en bas de la vue, déplacer / tourner / zoomer ; pendant une pose,
    au-dessus : Poser, [R] Tourner (caché si ça ne se tourne pas : bête, cheval, foin), Annuler.
  - L'aperçu tenu rejoint sa place et son angle en douceur ; le contour montre tout de suite la vraie place.
- **Scripts recompilés pendant le Play** : l'appli perd ses références rangées par paires (elle plantait à chaque image, plus de panneau
  des tâches) ; `EcranPC.Cassee` le voit et le PC la reconstruit (retour à l'appli).
- **Dans l'axe de la propriété** : placement et rotations par quarts de tour **à partir de l'angle de la `ZoneRanch`** (`PosteDeGestion.AngleAligne`) ; contour, survol et validité par `Deplacable.EmpriseOrientee` (rectangle tourné : `Coin`, `Contient`, `Chevauche` par axes séparateurs), construite par `EmpriseDe` / `EmpriseActuelle`. Les autres usages de `Deplacable.Rectangle` (coffres, objets à poser) restent alignés sur les axes.
- **Contre une clôture** (2026-12-22, à l'essai, `Paturage.md` « À la clôture ») : un pâturage à la clôture se colle à son voisin ;
  `EstValide` garde libre le passage devant. Aussi pour les pâturages du vrai jeu (`TerrainCloture1…4`). L'aperçu (`Fantome`) ne montre plus les versions allégées (LOD) par-dessus.
- Le trait de sélection du PC a son propre matériau `ContourPC` (URP Unlit), distinct de `Contour` (bouchon d'abreuvoir, voir `Eau.md`).

## Poulaillers achetés

- L'agence foncière vend le petit, le moyen et le grand poulailler (`ZoneRanch.PoulaillersEnAttente`, rangs 1 à 3). Ils apparaissent dans le stock du PC (`EntreeStock.poulailler`, `poulaillerAPoser`) et s'installent comme un terrain (`Propriete.ModelePoulailler`, `Poulailler.MarquerAchete(rang)`, nommé `PoulaillerN`).
- Les trois prefabs sont `Deplacable` : déplacer ou ranger (refus s'il y a des poules ou des œufs qui couvent ; rangé, il redevient un achat en attente) ; déplacé, ses poules le suivent (`Poulailler.SuivreDeplacement`, `Poule.Teleporter`).
- Mise en place : `ConstruirePropriete` (et `LierModelesPoulailler` dans `Editor/AjoutPoulaillersEnVente.cs` ; l'ancienne commande `AjouterPoulaillersEnVente` est retirée le 2026-11-17). Pas sauvegardés pour l'instant.

## Bâtiments achetés : `BatimentAchete` (audit du 2026-12-02)

La grange (chez Reed ; `Foin.md`), l'écurie et la carrière (chez l'éleveur) sont des **bâtiments achetés** : livrés au stock d'une propriété, posés
au PC, rangés au stock (ils redeviennent « en attente »), sauvés. Tout passe par `Ferme/BatimentAchete.cs` :
- `TypeBatiment` (enum sérialisé : **toujours ajouter à la fin**) : `Grange`, `Ecurie`, `Carriere`.
- **La table** `BatimentAchete.Fiches` (une `Fiche` par type) : `nom` au stock du PC et nom de l'objet posé (« Grange » → « Grange1 »),
  `nomAuPC` au survol (« la grange »), `description`, `categorie` (« Bâtiments »), `composant` (sa classe), `modele` et `image`
  (dans `ReglagesRanch` : `modeleGrange` + `imageGrange`, `modeleEcurie`, `modeleCarriere`). Le PC (stock, pose), `ZoneRanch` et la
  sauvegarde ne lisent qu'elle.
- **La classe de base** `BatimentAchete` (abstraite) : `Type`, registre `Tous`, `RefusRanger()` (pourquoi on ne peut pas le ranger),
  `SuivreDeplacement(suivre, tour)` (appelé par `Deplacable.Poser` avant qu'il bouge) ; `Creer(type, réglages, place, rotation, nom)`
  (le modèle instancié puis `Marquer`) ; `Marquer(objet, type)` pose le composant de son type et, s'il n'en a pas, un `Deplacable`
  (emprise mesurée sur ses maillages : `Deplacable.EmpriseDe`). Posé EN JEU seulement (aucun prefab ni scène ne le porte).
- Les classes : `GrangeAchetee` (`Foin`, à côté du composant `Grange` ; refus : « il y a du foin dedans » ; `Grange.Achetee` = elle est
  là : pas de stock de départ), `EcurieAchetee` (`Chevaux` ; ses box, `BoxLibre`, `UnBoxLibre` ; refus : « il y a des chevaux dedans » ;
  déplacée, elle emmène les chevaux de ses box), `CarriereAchetee` (`Chevaux` ; refus : « un cheval y est en séance » : un cheval en séance
  (`EducationCheval` : `EnSeance`, `EnDesensibilisation`, `EnCorde`, `EnTroupeau`) dans son emprise, ou en séance de carrière (sprint,
  désensibilisation, corde, troupeau) dont c'est la carrière la plus proche, `Carriere.LaPlusProche` : les séances ne disent pas quelle
  carrière elles utilisent).
- **Ajouter un type** : une valeur à la fin de `TypeBatiment`, une ligne dans `fiches`, sa classe (hérite de `BatimentAchete`), son prefab
  (et son champ de modèle dans `ReglagesRanch`), et la boutique qui le livre (`ZoneRanch.RecevoirBatiment(type)`). Rien d'autre.
- **Sauvegarde** : `Partie.batimentsAchetes` (type, nom, place, rotation ; le stock d'une grange) et `ProprieteSauvee.batimentsEnAttente`
  (un type par bâtiment). Les anciennes parties (`grangesAchetees`, `ecuriesAchetees`, `carrieresAchetees`, `grangesEnAttente`,
  `ecuriesEnAttente`, `carrieresEnAttente`) sont relues telles quelles, plus écrites.

## ZoneRanch : une propriété

- Rectangle `taille` (56 × 54 par défaut), `nom`, orientation quelconque (tracé jaune et `Contient` tournés) ; `Contient(position)` ; tracé (LineRenderer) visible seulement au PC.
- `TerrainsEnAttente` : niveaux des terrains achetés à l'agence pour cette propriété (`RecevoirTerrain`, `RetirerTerrain`, `RestaurerTerrains`).
- Les bâtiments achetés en attente, un compteur par type (`BatimentsEnAttente(type)`, `RecevoirBatiment`, `RetirerBatiment`,
  `RestaurerBatiments`) ; raccourcis gardés pour les boutiques : `RecevoirGrange/Ecurie/Carriere`, `GrangesEnAttente`… Aussi
  `PoulaillersEnAttente`, `BetesEnAttente`, `ChevauxEnAttente`, `FoinEnAttente` (2026-12-07 : le foin de Reed, versé dans une grange
  depuis le PC ; `Foin.md`). `ReprendreStock` rassemble le tout dans la propriété du PC ouvert.
- `ElementsEnStock` : `Stocker(element)` (un terrain acheté redevient un terrain en attente et est détruit ; un élément de départ est caché), `Sortir(element)`.
- Liste statique `Toutes` (l'agence propose d'envoyer le terrain dans l'une d'elles).

## Propriete : les achats de terrains

`Terrains` (pâturages posés + en attente + rangés), `TerrainsMax` (`terrainsMaxNiveau1` des réglages, ou `terrainsMaxScene` s'il est > 0 : 5 dans le
bac à sable), `ModeleTerrain(niveau)` (prefabs Paturage/TerrainNiveau1…4), `Refus()` (« Maximum de terrains atteint »).

## Deplacable : un élément organisable au PC

- Sur la maison, la grange, la source, la niche, les pâturages, les poulaillers… : `nom`, `centreEmprise` et `emprise` (rectangle au sol, en local), `image` (photo prise par le générateur), `description`. Le générateur les remplit avec `RendreDeplacable` ; l'emprise se mesure sur la boîte de ses meshes (`MesurerEmprise`, éditeur), pas sur la boîte du monde (trop grande pour un objet tourné).
- `Rectangle(position, rotY, centre, taille)` (quarts de tour), `RectangleActuel`.
- `EmpriseDe(modele, out centre, out taille)` : l'emprise d'un objet créé en jeu dont le prefab n'en a pas (boîte de ses maillages dans
  son repère + 0,5 m tout autour ; 6 × 6 m sans maillage) : bâtiments achetés, maison d'un terrain des Fox, outil de l'éleveur.
- `Poser(position, rotY)` emmène ce qu'il contient : les bœufs de son pâturage (`Teleporter`), les poules d'un poulailler, ce que suit un bâtiment acheté (`BatimentAchete.SuivreDeplacement` : les chevaux des box d'une écurie), le joueur s'il est dedans ; puis recale les brouettes garées (`Recaler`) et les véhicules garés (`SuivrePlace`). Liste `Tous`.
  **Le joueur emmené** (2026-12-08, « dans la cabane déplacée, je reste freeze ») : son corps reste coupé jusqu'à ce que la maison et son
  socle soient posés, puis `DegagerJoueur` met ses pieds sur ce qu'il y a sous lui (plancher, socle, sol) et l'écarte à l'horizontale de
  ce qui chevauche son corps ; la console écrit « déplacé avec le joueur dedans : pieds avant → après, sous lui, chevauchait ».
  Et **la caméra du PC suit l'écran** tant que le PC est ouvert (`Approcher`) : déplacer depuis le PC la maison où il est restait
  coincé, la caméra à l'ancienne place et l'appli en tout petit dans le moniteur, impossible à fermer.

## La maison livrée avec un terrain acheté : `MaisonDuTerrain`

Règle de jeu : **un terrain acheté a toujours une petite maison, avec un lit et un PC**. Un seul modèle pour l'instant ; d'autres types viendront.
- Prefab `Ferme/MaisonDepart` (6 × 5 m, même modèle que `MaisonRanch`) : lit contre le mur du fond à gauche de la porte, bureau et PC à droite, armoire dehors. Construit par `ConstruireModeleMaisonDepart`.
- `MaisonDuTerrain` (sur le repère « Emplacement de la maison », au fond de la propriété, porte vers la route) : `modele` (le type de maison : pour en changer, mettre un autre prefab, supprimer « Maison de ton terrain » et relancer « Mettre à jour la carte ouverte ») et `maison` (l'instance cachée). `PanneauTerrain.Acheter` appelle `Livrer()` : la maison sort du sol (`dureeConstruction`).
- Posée par `Editor/Tutoriel/AjoutMaisonTerrain.cs`, via « Ranch > Mettre à jour la carte ouverte » et « Construire la carte principale » (plus de menu à part) ; relançable, ne fait que ce qui manque : le repère (jamais déplacé s'il existe ; ramené au fond s'il est hors du terrain), l'instance cachée, la `ZoneRanch` « Zone de ton terrain » (même orientation et taille que le rectangle des barrières : le trait jaune du PC suit les barrières blanches), le panneau de stock du PC, `Deplacable` sur la maison et la source (emprises remesurées), l'herbe dégagée sous tout ce qui est posé sur la propriété (`DegagerHerbeDans`).
- **Piège** : le rectangle du terrain se lit sur le pied VISIBLE des piquets, pas sur l'origine du groupe « Piquets » (décalée de ~5,6 m).
- Le lit se branche tout seul sur l'horloge et l'écran du bilan (`Lit.Awake`). Maison et éléments posés : pas sauvegardés.
- **Le sol, partout : `TerrainJeu.Sol`** (2026-12-02) : le plus haut des terrains AVEC collision (relief, alpage) sous un point. Les
  terrains de décor « Fond » passent 3 m SOUS le relief, sans collision : `Terrain.activeTerrains`/`SampleHeight` pouvait tomber sur eux
  (objets 3 m trop bas). Toits et objets ne comptent pas.
- **Le relief au PC** (2026-12-02, Benjamin : « ce que j'ajoute dans mon terrain passe sous le sol, mon terrain est sur une pente ») :
  la vue iso visait le plan y = 0. Maintenant `SolSous` touche le terrain de la carte (`TerrainCollider`), sinon le plan à la hauteur de
  la propriété ; un élément posé est à la hauteur du sol le plus HAUT sous ses quatre coins et son centre (`HauteurDePose` : rien ne
  s'enfonce ; l'écart est écrit dans la console à chaque pose) ; le contour et le trait jaune de la propriété (`ZoneRanch`, un point
  tous les 3 m) suivent le relief. Les clôtures des pâturages ne suivent pas encore la pente. **La caméra de la vue** vise le SOL sous
  son point (`PlacerCamera` : `HauteurSol(focus)`, suivi en douceur, repris d'un coup à l'ouverture) : `CadrerSur` visait y = 0 et, sur
  le Ranch du col (en hauteur), la caméra était sous la colline (« écran gris sur le terrain via le PC »).
- **Le socle** (`Deplacable.AjusterSocle`, même jour, « la maison n'est pas du tout en accord avec le terrain ») : sur une pente, le côté
  bas d'un bâtiment flottait ; un socle de béton (`ReglagesRanch.couleurSocle`) sous son emprise (× 0,88) descend jusqu'au sol le plus
  bas. Refait à chaque pose et au démarrage ; rien sous 12 cm ; pas pour un pâturage ; en jeu seulement (rien dans la scène).
  Déplacer une écurie emmène les chevaux de ses box.
- **Terrains achetés à l'agence des Fox** (2026-12-02, Benjamin : « quand j'achète un terrain j'ai aucun lit avec le PC et la petite
  cabane ») : `TerrainAVendre.Acheter` → `LivrerMaison`, EN JEU (pas de maison cachée posée d'avance) :
  - sa propriété `ZoneRanch.Creer` « Zone (nom du terrain) » : le rectangle de ses PIQUETS (« Piquets <nom> », au pied du bois, tourné
    comme le groupe : `Rectangle`), sinon centre et taille alignés sur la carte ; une zone de la scène qui couvre déjà le terrain est
    gardée (et si elle a déjà un PC, rien n'est livré) ;
  - la maison `ReglagesRanch.modeleMaisonTerrain` (= MaisonDepart, rempli tout seul) « Maison du terrain <nom> », alignée sur le terrain,
    porte vers la route (le côté qui regarde la pancarte), sur la place la plus PLATE et LIBRE (`ChoisirPlace` : grille tous les 3 m à
    4 m des bords, sur 60 m de profondeur ; pas de collider autre que le sol ni d'arbre du relief sous elle ; score = pente × 10 + écart au
    recul voulu `reculMaisonTerrain` × 0,15 + écart au milieu × 0,05) ; plancher au plus haut du sol, socle dessous ; `Deplacable`.
    Journal : place, pente, places essayées. (1re version, même jour : alignée sur la carte, au bord, sans regarder la pente ni ce qui
    était là, sur un sol lu parfois sur le décor : refusée ; renommée pour que la place sauvée de l'ancienne ne lui soit pas remise) ;
  - son PC branché (`PosteDeGestion.Brancher` : la zone, l'étiquette de survol empruntée à un autre PC, sinon créée), instancié sous un
    parent inactif pour être branché avant son `Awake`.
  - **Un seul stock pour toutes ses propriétés** (même jour, « sur celui-là rien ne se trouve dans le stock du PC ») : les achats
    (éleveur, Reed, marché…) arrivent au stock de Ton terrain (`ZoneRanch.DuJoueur`) ; le PC qu'on ouvre reprend tout ce qui attend
    dans les autres propriétés du joueur (`ZoneRanch.RassemblerStockDans` → `ReprendreStock`) et le pose chez lui.
  - Sauvé : le terrain est racheté au chargement AVANT la disposition (la maison retrouve sa place si elle a été déplacée) ; le stock de
    sa zone est sauvé par son nom comme les autres propriétés.

## Lit (prefab Ferme/Lit)

[E] pour dormir (refusé avec une bête menée, la brouette, la pancarte, le tuyau) : ouvre `MenuBilanJournee` (gain du jour = `Argent.BilanJournee`, jours passés),
`Argent.FinirJournee()`, `Temps.Dormir()` (jour suivant, `heureReveil`). La nuit est sautée : bêtes, herbe et eau n'avancent pas. À minuit l'heure se bloque tant
qu'on n'a pas dormi (voir `Systeme.md`).

## ChaiseABascule (prefab Ferme/ChaiseABascule)

- [E] pour s'asseoir (`mains.Siege`) : le joueur suit les `yeux` posés dans la partie qui bascule, la caméra penche avec la chaise (`suiviTete`) ; balancement doux (`amplitudeAssis`), [Z] le pousse (`amplitudeForte`), [S] le freine ; [E] pour se lever (devant la chaise). On peut regarder, changer d'objet, fumer.
- La partie `bascule` roule sur ses patins (arcs de rayon `rayonPatins`) sans glisser.
- `OccupeeParUnPnj` : Stanley y est assis au début du tutoriel ; elle se balance seule, on ne peut pas s'y asseoir.

## L'herbe du terrain : bâtiments et broutage (`HerbeTerrain`)

Seul `HerbeTerrain` touche aux brins du terrain Unity en jeu, par terrain (`Terrain.activeTerrains` : celui qui couvre le point, au sol le plus proche en hauteur).

**Sous les bâtiments** :
- `HerbeTerrain.DegagerSous(Transform)` : l'herbe ne traverse pas **les meshes** d'un objet, quel que soit son prefab (aucune liste par prefab). Un mesh compte s'il touche le sol (pied à moins de 0,6 m du terrain ; un toit en l'air laisse l'herbe dessous) ; emprise = boîte du mesh tournée avec lui ; plans de plus de 900 m² (sols) ignorés.
- Appelée par `Deplacable.OnEnable` et `Deplacable.Poser` (sauf pâturages) et `MaisonDuTerrain.Livrer` (avant la sortie du sol). **Nouveau prefab non déplaçable** : appeler `HerbeTerrain.DegagerSous(transform)` à son apparition.
- Une case sous un bâtiment ne repousse jamais (`degagees`). Dans l'éditeur, les cases vidées en Play sont remises à la fermeture (sinon l'asset du terrain garderait les trous) ; un bâtiment déplacé laisse donc un trou jusqu'à la fin de la partie.

**Broutage** (`HerbeTerrainBroutage.cs`) :
- La nourriture, ce sont les **brins** (pas la couche peinte) : part d'herbe d'une case = 1 si elle a des brins, 0 sinon ; broutée : la part du temps de repousse écoulé.
- `Herbe(point, rayon)` (moyenne des cases), `Brouter(point, rayon)` (brins retirés, la case repart de 0, même à peine repoussée), `ChercherHerbe(depuis, rayonMax, rayonBouchee, minimum, out point)` (la touffe la plus proche).
- **Repousse** : `ReglagesRanch.joursRepousseHerbeCarte` (1 jour = `minutesParJour`) ; brins réécrits par paliers de 5 % (`Mathf.Round(origine × part)`), 96 cases/s au plus, par un objet caché « Herbe de la carte (repousse) ». Horloge : `Temps.MinutesEcoulees` (la nuit sautée ne compte pas). Revenue entière, la case est oubliée.
- **Sauvegarde** : `Partie.herbeBroutee` (terrain, case, âge) ; au chargement, l'herbe broutée de la session repousse d'un coup, puis celle de la partie est remise ; ancienne sauvegarde = herbe entière.
- Qui broute : les chevaux seulement (voir `Chevaux.md`, « Dehors, il broute »).
- **Le Bac à sable n'a pas de terrain Unity** (sol plan) : pas d'herbe de carte à brouter. Un pré d'essai y a été retiré à la demande de Benjamin.

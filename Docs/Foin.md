# Foin et nourriture : fiches, lots, grange, fourche, brouette, fournisseurs

Dossier : `Assets/Ranch/Scripts/Foin/` (`Nourriture` (+ `Lot`), `Grange`, `Fournisseur`, `MiniJeuFourche`, `Brouette`,
`IReceptacleFoin`, `SonsFoin`). Fiches : `Assets/Ranch/Nourritures/` (Herbe, FoinFaible, FoinMoyen, FoinEleve, Graines).
Prefabs : Ferme/Grange, Ferme/GrangeCompacte, Objets/Brouette. Le tas du fournisseur est construit dans la scène.
Relu le 2026-12-17 (foin de qualité en vente chez Reed, préféré à l'herbe ; à essayer) ; 2026-12-07 (le foin acheté va au stock du PC, puis dans une grange) ; 2026-12-04 (grange compacte vendue chez Reed ; la grange de Reed manquait : modèle cherché dans les enfants du prefab ; la brouette sauvée est recréée au chargement) ; 2026-12-02 (audit : la grange achetée porte `GrangeAchetee`, voir `Ferme.md` « Bâtiments achetés ») ; 2026-11-29 (foin vendu chez Reed Feed, livré dans la grange du joueur : `Commerces.md`) ; avant : 2026-10-16.

## Nourriture — une fiche par nourriture (ScriptableObject, Create > Ranch > Nourriture)

- `type` (`TypeNourriture` : Herbe, Foin, Cereales, Graines — **ajouter à la fin**), `qualite` (Faible, Moyenne,
  Elevee → sa note dans la qualité d'élevage : `ReglagesRanch.noteNourritureFaible/Moyenne/Elevee`).
- `valeurNutritive` (points de faim par unité), `gainPoids` (kg par unité), `effetSante` (Positif, Neutre,
  NegatifALaLongue) + `santeParMinute` + `minutesAvantEffetNegatif`, `conservationMinutes` (passé ce temps, le lot est
  perdu), `encombrement` (place prise par unité).
- `Nom` (« foin faible », « graines de qualité »…), `CouleurDebug` (gris, jaune, vert : la teinte du foin visible).
- Principe : aucune qualité n'est toujours la meilleure. Valeurs de départ (créées une fois par le générateur, jamais
  réécrites) : Herbe (2 ; 0,8), FoinFaible (1 ; 0,3 ; négatif à la longue ; se garde 400 min), FoinMoyen (2 ; 0,8 ;
  150 min), FoinEleve (3 ; 1,8 ; 50 min). Graines : créée par `ConstructeurGraines`.

**Foin de qualité (2026-12-17, Benjamin : « ajouter du foin moyen et du foin de qualité »)** : chez Reed, à côté du moyen (`foinQualiteVendu`,
`prixStockFoinQualite` 30 $, trois fois le moyen à 10 $ ; 200 $ refusé par Benjamin : « beaucoup trop cher »). Prise de poids × 1,5 (2026-12-17, son choix ; avant × 2), se garde 50 min. Les bêtes le mangent AVANT l'herbe
(`Paturage.MeilleurQueLHerbe`) ; le moyen, seulement quand l'herbe est finie (règle confirmée par Benjamin le 2026-12-17 : « on la garde »). Une grange ou un râtelier ne garde qu'un foin à la fois.

## Lot — le contenu d'un contenant

Une seule nourriture à la fois : `nourriture`, `quantite`, `age` (minutes). Utilisé par la grange, la benne, la
brouette, la fourche, le râtelier, le tas, la remorque du quad, la mangeoire.
- `Vide`, `Accepte(n)`, `QuantiteMax(n, capacitePlace)`, `Ajouter(n, q, age, capacite)` (l'âge devient la moyenne
  pondérée ; retourne ce qui est entré), `Retirer(q)`.
- `Vieillir(minutes)` / `VieillirCetteFrame()` (lit `Temps.MinutesEcoulees` ; au-delà de la conservation, quantité 0).
  À appeler une fois par image par le contenant.
- `Afficher(visuel, capacite)` (étire en Y selon la place prise, teinte, cache si vide), `Teinter`,
  `MinutesAvantAbime`, `Nom`.

## La chaîne du foin

Fournisseur (un tas, en ville) —fourche→ benne de la Camionnette garée sur la planche —[E], garée à la place du
stock→ Grange (le stock) —fourche→ Brouette garée à côté —poussée→ Ratelier ([E] : vidée d'un coup).

**Sur la carte principale (2026-12-07, Benjamin : « quand on va acheter du foin, il va dans le PC du terrain ; après on a juste à le
mettre ; plus tard on améliorera »)** : pas de tas ni de camionnette. Reed Feed vend un stock (`foinParAchat` 200) → « Où envoyer ? » → il
attend au **stock du PC** (`ZoneRanch.FoinEnAttente` : une ligne par nourriture, les achats s'additionnent ; il ne vieillit pas tant
qu'il attend) → au PC, onglet Stock, catégorie « Foin », « Poser » puis clic sur une grange du joueur (`ZoneRanch.GrangeAuJoueur` :
achetée, ou sur ses terres) : verte si elle accepte ce foin et a de la place, rouge sinon (« contient déjà du … », « plus de place ») ; le
foin y entre (âge 0), ce qui ne rentre pas reste au stock (`PosteDeGestion.MettreFoin`). Sauvé : `ProprieteSauvee.foinEnAttente`.

Variantes : le marchand de foin (`MarchandFoin`) livre un stock acheté sur un tas payant ; le quad et sa remorque
(`QuadFoin`) se chargent au stock et se vident dans un râtelier à débit fixe ; l'employé soigneur fait le trajet
grange → râtelier avec sa brouette.

## MiniJeuFourche — base de Grange et Fournisseur (`[DefaultExecutionOrder(50)]`)

- `DeplacementHorizontal` : la souris déplace la fourche comme une main (Z local et hauteur), sans inclinaison.
  Repère : le tas vers -Z, le réceptacle vers +Z, la caméra regarde depuis -X.
- **Piquer** : le bout des dents (`longueurDents`) dans le tas (`bordTas`, `hauteurTas`) charge la fourche
  (`vitesseRamassage` par seconde, capacité `ReglagesRanch.capaciteFourche`), jamais plus que ce que le réceptacle
  peut encore recevoir.
- **Clic gauche** au-dessus du réceptacle (`IReceptacleFoin.EstAuDessus`) : la fourche se retourne et le foin tombe
  (`Recevoir`). Ailleurs : elle secoue « non », le foin reste dessus (on ne perd jamais de foin). [E] : ce qui reste
  sur la fourche retourne au tas.
- Chaque lieu fournit : `Source` (le Lot où l'on pique), `CapaciteSource`, `Receptacle` (null si rien n'est garé là).
- **Employé** : `Utiliser(employe)`, `Liberer(employe)`, `GesteFini` (réceptacle plein ou tas vide) ; il enchaîne
  VersLeTas → Charger → Lever → VersReceptacle → Retourner, comme un joueur, avec une main qui va à 2 m/s.
- Son de froissement (`SonsFoin.Froissement`, fabriqué par code) pendant qu'on charge ou qu'on lâche.

## Grange (prefab Ferme/Grange, déplaçable au PC)

- Le stock : `contenance` 300, rempli au lancement avec `nourritureDepart` × `ReglagesRanch.stockDepart`.
  `tempsRemplissage` → `DebitEntree` (vitesse à laquelle la benne s'y vide).
- `emplacementBrouette` : n'importe quelle brouette garée là est le réceptacle de la fourche.
- `Contenu`, `CapacitePlace`, `Accepte(n)`, `AjouterAuStock(n, q, age)`.
- (2026-12-04) Le prefab Grange porte `Grange` sur son enfant « Stock », pas sur sa racine : `modeleGrange` (rempli tout seul) la
  cherche dans les enfants, et la grange achetée, sa sauvegarde, `Achetee` et `RefusRanger` aussi (avant, le modèle restait vide et Reed
  ne vendait pas de grange).
- **Grange compacte** (2026-12-04, Benjamin : « la grange c'est un bâtiment ; sinon il y a juste un espace pour la brouette et pour le
  foin ») : prefab `Ferme/GrangeCompacte`, même système (`Grange` sur l'enfant « Stock », fourche, `emplacementBrouette`, contenance
  300), sans murs, toit, lampe ni place du pick-up : le bac, la place de la brouette et un sol tassé, environ 2,4 × 5,2 m (la grande :
  8 × 13 m). Créée par l'outil « Grange compacte (vendue chez Reed) » (`ConstructeurGrangeCompacte.cs`), qui la met dans
  `ReglagesRanch.modeleGrange` : c'est elle que Reed vend et que la sauvegarde recrée. Raison : le pâturage prenait toute la place du
  terrain de départ (24 × 20 m) et la grande grange ne rentrait plus : des bêtes sans foin.
  Essai : outil « Mettre une grange compacte dans mon PC » (`Editor/Outils/DonnerGrangeAuPC.cs`) : Play lancé si besoin, puis 2 s après
  (la partie relue) une grange au stock du PC de Ton terrain (`ZoneRanch.RecevoirGrange`), sauvée à [F5] comme une achetée.
- Achetée chez Reed et posée au PC : elle porte le petit composant `GrangeAchetee` (`Foin/GrangeAchetee.cs`, base commune `BatimentAchete`) ; `Grange.Achetee` le lit. Son emprise : `Deplacable.EmpriseDe` (audit 2026-12-02).

## Fournisseur (un tas)

- Une `nourriture` ; réceptacle = la `camionnette` quand elle est garée à `placeCamionnette`.
- Gratuit : se remplit jusqu'à `disponibilite` en `minutesReapprovisionnement`. `payant` coché : vide tant qu'on n'a
  rien acheté ; `Livrer(q)` (appelé par MarchandFoin). Toujours frais (âge 0).
- `Quantite`, `Restaurer(q)` (sauvegarde), `tasVisible` caché quand il est vide.

## Brouette (prefab Objets/Brouette)

- `IInteractif`, `IReceptacleFoin`, `IObjetInventaire`. Contenance `contenanceSimple` 80 ou `contenanceMoyenne` 110 :
  la brouette moyenne est la même, à l'échelle 1,15 (`DefinirMoyenne`, `PasserAMoyenne`, `EstMoyenne`).
- [E] la prend (elle occupe une case d'inventaire) : poussée devant le joueur, colliders coupés (`mains.Brouette`).
  [G] la lâche ; près d'un de ses `emplacements` (`rayonAimant`), elle s'y gare (`Emplacement`). Poussée sur sa place
  après en être sortie, elle s'y gare toute seule (`rayonGarageAuto`). La roue tourne avec la distance.
- (2026-12-04) Se gare aussi à la place de **n'importe quelle grange** de la scène (`Grange.Toutes`, `EmplacementBrouette`) : une grange
  posée au PC et une brouette achetée (prefab : `emplacements` vide) ne se connaissaient pas, la brouette ne se garait pas.
- (2026-12-17) Déjà à sa place au lancement : reconnue garée à son `Start` (à son `Awake`, la grange n'était pas encore connue : il fallait la
  reprendre et la reposer).
- Employé : `PrendrePar(employe)` / `LacherPar(employe, pos, rot)`, `Employe`, `PousseeParLeJoueur`.
- `Recaler()` (la grange a été déplacée au PC), `PoserA`, `Copier(moyenne)` (achats), liste `Toutes`.
- Prix : `prixBrouette`, `prixBrouetteMoyenne`.
- Sauvée (en main ou posée, avec son foin : `Sauvegarde.SauverObjets`) ; recréée au chargement par `InventaireJoueur.NouvelleBrouette` :
  modèle du joueur, sinon `ReglagesRanch.modeleBrouette` (prefab Objets/Brouette, rempli tout seul), sinon une brouette de la scène
  (2026-12-04 : la carte principale n'en a pas, la brouette sauvée était perdue au chargement).

## IReceptacleFoin

`Contenu`, `CapacitePlace`, `EstAuDessus(point)`, `CentreOuverture` (là où un employé porte sa fourchée),
`Recevoir(n, q, age)`. Implémenté par Brouette et Camionnette.

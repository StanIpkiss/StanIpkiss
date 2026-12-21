# Commerces : vente des bêtes, magasins, horaires

Dossier : `Assets/Ranch/Scripts/Commerces/` (`Acheteur`, `Abattoir`, `Boucher`, `MarchandFoin`, `VendeurMenu`,
`VenteParcelle`, `HorairesOuverture`) + menus dans `Scripts/UI/` (`MenuPnj`, `MenuMagasin`, `MenuMateriel`,
`MenuMarche`, `MenuTerrains`, `MenuVente`).
PNJ : `Prefabs/NPC/Pnj*`. Le rôle du PNJ et ses horaires sont sur **son prefab** ; seuls les liens vers la scène (menu,
tas…) sont sur l'instance (`Editor/OutilsPnj.cs`, `RoleDuPnj<T>`).
Relu le 2026-12-21 (la ligne d'aide « Clic… · [E] ou Échap : fermer » des panneaux de magasin et de vente est cachée par `MenuPnj.Awake` et n'est plus créée par `ConstructeurMagasin` : règle « aucun texte d'aide ») ; 2026-12-10 (remorque à bétail à 1 000 €) ; 2026-12-07 (parc de vente des bêtes au sud de la ville, refait proprement puis avec le pack de routes ; le foin de Reed va au stock du PC ; scène d'essai de la vente des bêtes) ; 2026-12-02 (audit : la grange achetée est un `BatimentAchete`) ; 2026-11-29 (vendeur de pâturages, foin chez Reed, commerçants devant leur bâtiment) ; avant : 2026-10-19 (poule au marché aux bêtes).

**Carte principale (2026-11-29, codé, compile, pas vu en jeu)** :
- **Vendeur de pâturages** (`VentePaturages`, prefab `PnjVendeurPaturages`, outil « Poser le vendeur de pâturages ici ») : les 4 niveaux
  de `ReglagesRanch.niveauxTerrain` (300 / 1 200 / 2 000 / 2 600 $), livrés dans le stock de `ZoneRanch.DuJoueur` et posés depuis son PC.
  Modèles : `Propriete.ModeleDeTerrain` (Propriete de la scène, sinon `ReglagesRanch.modelesTerrain`, remplis tout seuls avec
  `Prefabs/Paturage/TerrainNiveau1-4`) ; le PC et la sauvegarde s'en servent aussi. Pas de maximum de pâturages ici (la place au PC décide).
- **Foin chez Reed Feed** (`MenuBoutiqueTutoriel`, `Objet.Foin`, vendu là où l'on vend la poule) : un stock (`foinParAchat`,
  `prixStockFoin`, `foinVendu` = foin moyen ; `prixStockFoinQualite`, `foinQualiteVendu` depuis le 2026-12-17). **Depuis le 2026-12-07** (Benjamin : « il va dans le PC du terrain ; après on a juste à le
  mettre ») : après « Oui », « Où envoyer … ? » (ses propriétés, comme les bêtes) ; le stock attend au PC (`ZoneRanch.RecevoirFoin`) et se
  verse dans une grange depuis le PC (`Foin.md`). Plus grisé sans grange ni place (avant : livré droit dans la grange).
- **Marché aux bêtes : la bête va dans le STOCK, puis le PC** (Benjamin : « stock, puis PC », puis « une fenêtre qui dit où les
  envoyer, les options ce sont mes terrains ») : après « Oui », « Où envoyer … ? » (`MenuCommerce`, un bouton par lieu qui n'est pas
  sur la carte ; `Produit.questionLivraison`, `demanderLieu` : posée même avec un seul terrain) avec ses propriétés
  (`ZoneRanch.DuJoueurToutes` : la sienne d'abord, puis celles achetées aux Fox, sans les copies). Elle attend dans le stock
  de ce terrain (`BetesEnAttente`, sauvé : `ProprieteSauvee.betesEnAttente`) ; au PC, onglet Stock, catégorie « Bêtes » : on
  la prend et on clique sur un de SES pâturages (`ZoneRanch.PaturageAuJoueur`) : vert s'il a de la place, rouge s'il est plein ; elle y
  apparaît à un point au hasard, à lui (`Bovin.PreparerAchatAuPaturage`, modèle `ReglagesRanch.modeleBovin`). Plus de limite d'une à la
  fois. Le tutoriel (prix des veaux imposé) garde l'ancien geste (devant l'étal, au licol).
- **Grange chez Reed** (Benjamin : « réponse B ») : `prixGrange` (150 $ depuis le 2026-12-04, Benjamin), `modeleGrange` (Prefabs/Ferme/GrangeCompacte depuis le 2026-12-04 ; avant Ferme/Grange). Livrée au
  stock de la propriété (`ZoneRanch.RecevoirGrange`), posée au PC (entrée « Grange », catégorie Bâtiments), **vide** : c'est un
  bâtiment acheté comme l'écurie et la carrière (`BatimentAchete`, sa ligne dans la table ; `GrangeAchetee` posé à côté de `Grange` ;
  emprise calculée sur ses maillages, `Deplacable.EmpriseDe` ; voir `Ferme.md`). Rangeable au stock si elle est vide.
  Sauvée : posée (`batimentsAchetes` : type, place + stock ; une ancienne partie : `grangesAchetees`) et en attente
  (`ProprieteSauvee.batimentsEnAttente` ; ancienne partie : `grangesEnAttente`).
- **« Commerçants : les mettre devant leur bâtiment »** (`CommercantsDevantBatiment`) : chaque PNJ qui vend ou achète et qui est sous
  un toit part vers la route la plus proche (`ReseauRoutier.PlusProche`) et s'arrête 1,5 m après le bord du toit, tourné vers la rue
  (1er essai avec les portes : 0 déplacé, les bâtiments de la carte n'en ont pas). Pas touchés : banque, agence des Fox, chef des
  Reed, ceux qui ont un `CerveauPnj`. Copie de la scène avant, Ctrl+Z, puis Ctrl+S.

## Qui vend quoi

| Commerce | Scripts | Ce qu'on y fait |
|---|---|---|
| Magasin de matériel (PnjVendeurMateriel) | `VendeurMenu` → `MenuMateriel` | seau, bonbonne, voiture citerne (après une bonbonne), brouettes, quad avec remorque (après une brouette moyenne), abreuvoirs simple/double/relié à la source, grand râtelier, abreuvoirs et mangeoires de poulailler, panier (`prixPanier` 10 $, copié d'un panier de la scène), lasso, coffre (à poser où l'on veut dans la propriété) |
| Magasin d'alimentation (PnjMarchandFoin ; dans le tutoriel : PnjMarchandReed, devant « REED FEED & SUPPLY », posé sous l'objet Tutoriel avec son menu « MenuReed ») | `VendeurMenu` → `MarchandFoin` (un `MenuMagasin`) | un stock de foin (posé sur le tas payant voisin), sacs de graines 5/10/20 kg, **rachat des œufs** des paniers de l'inventaire |
| Marché aux bêtes (PnjMarchandBetes) | `VendeurMenu` → `MenuMarche` | veau femelle, veau mâle, vache adulte, taureau adulte (prix d'un veau sur le prefab Veau, d'un adulte (`prixAchatAdulte`) sur le prefab Vache ou Taureau) ; la bête apparaît à `pointArrivee`, déjà au licol (une à la fois) ; **poule adulte** (`prixAchat` sur le prefab Poule, 40 €) : elle arrive dans les bras du joueur |
| Agence foncière (PnjVendeurTerrains) | `VendeurMenu` → `MenuTerrains` | un terrain par niveau des réglages ; on choisit la propriété où l'envoyer, il s'installe depuis son PC |
| Agent foncier (PnjAgentFoncier) | `VenteParcelle` | la parcelle de Walt, prix imposé (ancien tutoriel) |
| **Agence des Fox** (2026-11-12, porte du pavillon près de leur villa : « Accueil de l'agence ») | `VendeurMenu` → `MenuAgenceFox` (interface des commerces) | les terrains à vendre de la carte (`TerrainAVendre` sur chaque pancarte « À vendre Terrain … ») au prix des Fox selon le statut chez eux (`ReglagesRanch` > Agence des Fox, prix FICTIFS) ; voir `Clans.md` |
| Abattoir (PnjAbattoir) | `Abattoir` → `MenuVente` | prend toute bête de 350 kg et plus (et les veaux), au kilo, prix bas |
| Boucher (PnjBoucher) | `Boucher` → `MenuVente` | paliers d'exigence, paie la qualité |

Tous les prix sont dans `ReglagesRanch` (sauf ceux des bêtes : prix d'achat et prix au kilo à l'abattoir et chez le boucher sont sur le prefab Vache, Taureau ou Poule) (sections Matériel…, Achat de bêtes, Poules, Achat de foin, Terrains, Vente
des bêtes). Les contenances affichées viennent des prefabs eux-mêmes.

## HorairesOuverture

Sur le commerçant (ou un parent) : `ouverture`, `fermeture` (plus petite que l'ouverture = ouvert la nuit ; égale =
toute la journée), `ouvertAMinuit`. Fermé : [E], il dit « C'est fermé. Reviens à partir de 06:00. » (`HorairesOuverture.DireFerme`, dialogue `MagasinFerme`, 2026-12-21 ; seulement ceux qui tiennent un commerce) ;
un menu ouvert se referme à la fermeture (`MenuPnj`). Posé par le générateur (`DonnerHorairesAuxCommercants`, migration
`AjoutHoraires`) ; des horaires déjà posés ne sont jamais touchés.

## Le boucher de la carte principale (2026-11-10)

Benjamin a ajouté une boucherie (enseigne « BUTCHER ») à côté de la pizzeria. « Ranch > PNJ > Poser le boucher (boutique BUTCHER,
carte principale) » (`Editor/Migrations/PoserBoucherCarte.cs`) : copie de la scène avant (`Sauvegardes/CartePrincipale-avant-boucher.unity`),
pose le prefab `PnjBoucher` derrière le comptoir si la boutique a une `PlaceCommercant` (< 12 m), sinon sur le trottoir devant elle
(2,2 m devant l'enseigne, tourné vers la rue), sous « PNJ de Beckwood », avec ses horaires ; ajoute la fiche de vente (`MenuVente`)
à l'interface si la scène n'en a pas. Relançable (un boucher déjà près de l'enseigne n'est pas reposé). Pas vu en jeu.
**Depuis le 2026-12-07, le boucher et l'abattoir sont au parc de vente au sud de la ville** (voir plus bas) : ne plus relancer
cette migration (elle reposerait un boucher en ville).

## L'interface des commerces : MenuCommerce (2026-11-11) — codée, pas vue en jeu

Benjamin : « pour le marchand de matériel, s'inspirer des autres interfaces, avec des catégories sur la gauche en colonne » (3 colonnes).
`Scripts/UI/MenuCommerce.cs` (MenuFlottant, même style que `MenuBoucher` : cadre papier, en-tête « MAGASIN » + nom du magasin et
médaillon à son initiale, sons, survol, fondu, question Oui/Non, animation à l'achat : montant qui s'envole, pièces ; plus d'objet qui saute) :
à gauche les RAYONS (= les `groupe` des produits, dans l'ordre, avec leur nombre), au milieu les produits du rayon (image, nom, détails
ou refus grisé, prix ; défile), à droite la fiche (grande image, nom, détails, description, quantité − / +, « Acheter » vert + total). Fiche (2026-11-11) : image centrée (placée par son centre : « proportions gardées » s'aligne sur le pivot), sans cadre ; le fond uni des images d'objets est découpé (`SansFond` : remplissage depuis les bords, copie gardée) ; caractéristiques = `Boutique.Caracteristiques(type, modèle, réglages)` → `Produit.caracteristiques` (icône du GENRE d'info, pas de l'objet : Stock max = caisse (« 65 L », « 6 œufs », foin de la brouette), Longueur = règle (« 8 m », lasso), Poids (« 5 kg », sac), Emplacements = cases (coffre) ; icônes dessinées dans `IconesBoucher` : Stock, Regle), dans la fiche : la phrase du produit sous son nom, puis le titre « Caractéristiques » (Merriweather gras, orangé, souligné) et une ligne par caractéristique (icône orangée, son nom « Eau », « Œufs »…, sa valeur en gras à droite) ; la première avec son icône dans la liste (Benjamin : « plus lisible, avec des icônes ; pas « contenance » mais 65 L »). La quincaillerie s'appelle « Quincaillerie » (son ancien titre « Matériel » est changé tout seul dans l'éditeur ; `AjoutMagasinsSuite`).
Branchement : elle REMPLACE l'ancien panneau de tout `MenuMagasin` (Benjamin : « il remplace l'ancien menu », pas de case) :
`MenuPnj.Ouvrir` → `OuvrirAilleurs` → `MenuCommerce.Ouvrir(magasin)` ; seul un magasin dont un produit a des `destinations`
(`MenuTerrains` : « où l'envoyer ? ») garde son panneau ; produits et achat par `MenuMagasin.Catalogue()` / `AcheterDepuis(produit, n)` (même
logique que le bouton du panneau : argent, cases libres, refus du tutoriel, rachat) ; `Fermer()` du magasin ferme MenuCommerce
(`FermerAilleurs`). La quincaillerie (`MenuBoutiqueTutoriel`) range
le panier, le seau et la bonbonne dans « Transport », la brouette dans « Utilitaire » (2026-11-11 ; `Objet.Bonbonne`, `Objet.Brouette` ajoutés à la fin de l'enum, vendus d'office là où l'on vend le seau, sans rien à régler ; la carte n'a pas de brouette à copier : `modeleBrouette` = le prefab Prefabs/Objets/Brouette, rempli tout seul dans l'éditeur ; de même `modelePanier` : image et copie du panier, la carte n'en a pas). Pas de titre au-dessus des catégories (Benjamin : « enlève Rayons »).

**Séparations (2026-11-11, Benjamin : « aucune séparation, ajoute des bordures »)** : catégories et produits = des cartes (fond clair
`CarteRepos`, bordure fine `Trait` ; survol : `CarteSurvol` + bordure brune ; choisie : `CarteChoisie` + bordure or) ; un nom sans détail
est centré dans sa ligne ; dans la fiche, un filet sous l'image (celui au-dessus de l'achat retiré : « il sert à rien »).

**Essayer les achats** : « Ranch > Essais > Achats libres (terrain acheté, 5 000 €) » (`Editor/Outils/EssaiAchats.cs`, en Play) :
pancartes « À VENDRE » achetées sans payer, +5 000 €, `EtapeAchat.AchatsLibres` (restrictions du tutoriel levées jusqu'à la fin du Play).
Bouton « Acheter » : 290 × 56 px, centré dans la fiche, sans pièce € (Benjamin : « trop gros, enlève l'icône euro », « recentre-le ») ; impossible : ni trait ni prix, la raison centrée. − / + de 34 px, gris (fond et signe) et sans effet quand on ne peut plus baisser ou monter ; au maximum à cause des cases libres : « Inventaire plein » en rouge à côté de la quantité.

**Boutique réglable : `Boutique` (Scripts/Commerces, 2026-11-11)** — Benjamin : « pas tout dans le general store : un vendeur pour
les choses des chevaux » ; un seul script réglé dans l'inspecteur, pas de code par boutique. Sur le PNJ (avec `VendeurMenu`, qui la
trouve tout seul si son champ « menu » est vide) : `titreBoutique`, liste `articles` (objet `TypeObjet`, catégorie, prix à part ou -1 =
`ReglagesRanch.PrixObjet`, description ou phrase par défaut, image et modèle remplis tout seuls dans l'éditeur depuis Prefabs/Objets :
objets tenus et brouette copiés quand la scène n'en a pas), `terrain` facultatif (grisé tant qu'il n'est pas acheté ; « Pas maintenant »
pendant une étape d'achat du tutoriel). Pas de panneau : elle s'ouvre seulement dans `MenuCommerce` (MenuPnj / MenuMagasin acceptent
désormais un menu sans panneau). Prix ajoutés : section « Sellerie » de ReglagesRanch (selle, licol, longe, brosse, tuyau).
Boutiques prévues avec Benjamin : quincaillerie (transport, utilitaire), SELLERIE (licol, longe, selle, lasso, brosse…), Reed (grains,
poules, œufs), matériel agricole plus tard (abreuvoirs, râteliers, mangeoires, quad, citerne).

**La sellerie (2026-11-11)** : « Ranch > PNJ > Poser la sellerie (boutique BOOTS & SADDLES → SELLERIE, carte principale) » (renomme l'enseigne « BOOTS & SADDLES » en « SELLERIE », Benjamin : « modifie la pancarte avec écrit sellerie » ; relancée, retrouve « SELLERIE »)
(`Editor/Migrations/PoserSellerieCarte.cs`) : prefab `Prefabs/NPC/PnjSellier` créé une fois (copie de PnjMarchandMateriel, sa boutique
du tutoriel remplacée par une `Boutique` « Boots & Saddles » : Harnachement = selle, licol, longe ; Soins = brosse, tuyau ; Bétail =
lasso) ; copie `Sauvegardes/CartePrincipale-avant-sellerie.unity` ; posé derrière le comptoir de « BOOTS & SADDLES », sous « PNJ de
Beckwood », horaires. Relançable. Pas vu en jeu.

**Le marché aux bêtes de la carte principale (2026-11-14 ; codé, compile, pas vu)** : inventaire du jour — sur la carte, on ne pouvait
ni acheter de bêtes ni de matériel agricole (abreuvoirs, mangeoires, râteliers, quad, citerne ; à faire ensuite), et la sellerie n'a pas de
dialogue. Benjamin : le marché d'abord, « je le place moi-même ». « Ranch > PNJ > Poser le marché aux bêtes ici (objet sélectionné ou
centre de la vue, carte principale) » (`Editor/Pnj/PoserMarcheBetesCarte.cs`) : pose le prefab `Prefabs/NPC/PnjMarcheBetes` (créé une
fois : copie du quincaillier, sa boutique remplacée par `MenuMarche` sur le PNJ : veau femelle, veau mâle, vache, taureau, dans l'interface
des commerces ; la bête arrive à l'enfant « ArriveeBetes », 3,5 m devant lui, au licol ; pas de poule : Reed Feed en vend) sur l'objet
sélectionné, sinon au centre de la vue Scene, tourné vers la caméra de la vue ; copie `Sauvegardes/CartePrincipale-avant-marche-betes.unity` ;
sous « PNJ de Beckwood », horaires. Déjà posé : seulement sélectionné. Sa fiche `CreatorPersonnages/MarchandBetes` (apparence tirée au
hasard, à retoucher dans le créateur) et son dialogue `MarchandBetes` (forme de celui du quincaillier : « Voir les bêtes » → `<<boutique>>`).

Le marché aux bêtes : posé et essayé par Benjamin le 2026-11-14 (« tout marche niquel »).

**Le matériel agricole de la carte principale (2026-11-14 ; codé, compile, pas vu)** : « Ranch > PNJ > Poser le matériel agricole ici »
(`Editor/Pnj/PoserMaterielAgricoleCarte.cs`, mêmes briques que le marché : `PoserMarchandIci`, `PrefabDeMarchand`, `FicheDeMarchand`,
`DialogueDeMarchand` dans `PoserMarcheBetesCarte.cs`). Prefab `Prefabs/NPC/PnjMaterielAgricole` : une `Boutique` « Matériel agricole » —
Pâturages (abreuvoirs simple, double, relié à la source, grand râtelier), Poulaillers (abreuvoirs et mangeoires, 3 tailles). **Pas de
véhicules** (Benjamin, 2026-11-14 : « ça sera un PNJ qui vend des véhicules de travail, fait exprès » ; le prefab fait avant avec la
citerne et le quad les a perdus tout seul : `SansVehiculesAuMaterielAgricole`). Le seau, la bonbonne, les brouettes restent à la
quincaillerie, le lasso à la sellerie. `Boutique.Caracteristiques` montre aussi les contenances des abreuvoirs, râteliers, mangeoires.
Fiche `MarchandMaterielAgricole` (apparence au hasard) et son dialogue (« Voir le matériel »).
**Vendre des véhicules** (prêt pour le futur vendeur de véhicules de travail) : `Boutique.vehicules` (`VehiculeEnVente` : le véhicule GARÉ
DANS LA SCÈNE et caché jusqu'à l'achat, un seul exemplaire, « Possédé » ensuite ; prix des réglages `prixCiterne` / `prixQuad` selon sa
`Citerne` / `QuadFoin`, ou à part ; objet requis facultatif).

Le matériel agricole : posé par Benjamin le 2026-11-14.

**Le dialogue du sellier (2026-11-14 ; compile, pas vu)** : sa fiche `PnjSellerie` n'avait pas de dialogue. `Editor/Pnj/DialogueSellerie.cs`
le crée UNE fois après la compilation (aussi « Ranch > PNJ > Dialogue de base du sellier (s'il n'en a pas) ») : `Graphes/Sellier`, même
forme que les autres marchands (« Voir la sellerie » → `<<boutique>>`), relié à la fiche ; rien dans la scène. Le nom affiché est celui de
la fiche (« PnjSellerie ») : à renommer dans le créateur.

**Beckwood Trucks : les véhicules de travail (2026-11-14 ; compile, pas vu)** — Benjamin : « un grand espace avec un parking et les voitures
garées, avec le bâtiment Beckwood Trucks » ; il vend la voiture citerne (`prixCiterne`), le quad avec remorque (`prixQuad`), la remorque à
bétail (`prixRemorqueBetail`, 1 000 € depuis le 2026-12-10, avant 2 500 ; section « Véhicules de travail » ; obligatoire pour livrer des bêtes) ; pick-ups en décor ; aucune condition d'achat.
« Ranch > PNJ > Poser ou refaire Beckwood Trucks (vendeur et parking propre, carte principale) » (`Editor/Pnj/PoserBeckwoodTrucks.cs`) ;
relançable : le vendeur déjà posé reste à sa place, le PARKING EST NETTOYÉ d'abord (Benjamin : « attention, il y a l'ancien
concessionnaire, refais-le propre » : les 8 pick-ups de l'ancien concessionnaire, enfants du bâtiment, posés par `ConstructeurQuartiers`, et
ceux d'un passage précédent ; `VehiculesDuParking`, jamais la `Camionnette` du joueur), puis tout est regaré. Trouve l'enseigne
« BECKWOOD TRUCKS » (prefab `Ville/Concessionnaire`, parking de 40 × 14 m devant la vitrine) ; le vendeur `Prefabs/NPC/PnjConcessionnaire`
(Boutique « Beckwood Trucks » sans articles, 3 `vehicules` : catégories « Véhicules de fonction » (citerne, quad) et « Support
véhicule » (remorque), demandées par Benjamin le 2026-11-14) devant la vitrine, tourné vers le parking ; sur le
parking, une rangée de 6 places nez vers la rue : les 3 véhicules à vendre VISIBLES, en vitrine (`VehiculeEnVitrine` : `Interaction` ne
propose rien dessus ; acheté, le composant est retiré, le véhicule est au joueur là où il est garé ; « Possédé » ensuite), et des pick-ups
décor dans les places libres (une place déjà occupée compte comme décor), sous « Parking de Beckwood Trucks » ; copie
`Sauvegardes/CartePrincipale-avant-beckwood-trucks.unity`. Fiche `VendeurBeckwoodTrucks` + dialogue (« Voir les véhicules »). Une remorque
sans pick-up réglé prend la `Camionnette` de la scène (`Remorque.Start`).

**Où récupérer un véhicule acheté (2026-11-14 ; compile, pas vu)** — Benjamin : « quand le joueur achète, un message avec comme choix :
chercher le véhicule au magasin (ici) ou le livrer chez le joueur (choix de la propriété) ». `MenuMagasin.Produit.livraisons` +
`livrerA(index)` (0 = au magasin) ; `MenuCommerce` : après « Oui », une 2e carte « Où récupérer … ? » avec DEUX boutons (Benjamin) :
« Au magasin » et « Choisir mon ranch » → la CARTE (le dessin de l'agence des Fox, cadré sur ses habitations) avec SEULEMENT ses
habitations (`ProprietesJoueur.Habitations()` : les zones qui ont son PC ; `Destination.surCarte` / `position`), icône maison, nom au
survol ; un clic paie et livre (`AcheterDepuis(produit, n, lieu)`), annonce « … : livré à … ». [E] / Échap : rien n'est acheté. Sans
habitation : pas de question. Livré = garé sur une place libre et plate à 5 m de la limite (`ProprietesJoueur.PlaceLivraison`). AU
MAGASIN : sur la PLACE DE RETRAIT (`Boutique.placeRetrait`, devant l'atelier de Beckwood Trucks, marquée de blanc, posée par l'outil) ;
déjà prise : juste à côté (`ProprietesJoueur.GarerSurPlace`, à droite, à gauche, de plus en plus loin). Gratuit et immédiat pour l'instant.

**Plusieurs véhicules, et les ramener (2026-11-14 ; compile, pas vu)** — Benjamin : « le joueur peut acheter plusieurs véhicules, pas
qu'un » ; « une option où le joueur peut ramener son véhicule au magasin s'il l'a perdu, dans le dialogue du vendeur ; il précise quelle
voiture ». Le véhicule du parking RESTE en vitrine : chaque achat en crée un NEUF (copie, `Boutique.Donner`), sans limite ; il entre dans
`VehiculesDuJoueur` (nom unique : « Voiture citerne 2 »… ; plus son pick-up, la `Camionnette`, « Ton pick-up » ; pas sauvegardé). Action de
dialogue « Ramener un de ses véhicules au magasin (il choisit lequel) » (`<<ramener_vehicule>>`, grisée sans véhicule : `a_un_vehicule`) →
`MenuRappelVehicule` (« Quel véhicule ramener ? », une ligne par véhicule avec sa distance ; grisé : on est dedans, remorque attelée, ou
« Déjà au magasin » à moins de 20 m de la place de retrait, `DejaAuMagasin`) → il
revient sur la place de retrait (`Boutique.PlaceRetrait`, déjà prise : à côté). Le choix « J'ai perdu un de mes véhicules. » est ajouté
tout seul (une fois) aux répliques du vendeur de Beckwood Trucks.

**Dialogue des marchands (2026-11-11)** : `VendeurMenu` (tous les PNJ qui vendent : quincaillerie, Reed, foin…) fait comme le boucher : s'il a
une fiche avec un dialogue, [E] lui parle toujours ; la boutique s'ouvre par l'action de dialogue « Ouvrir sa boutique (ce qu'il vend) »
(`PontYarn.Boutique`, `<<boutique>>` → `VendeurMenu.OuvrirMenu`). Sans dialogue : [E] ouvre la boutique, comme avant.

## L'abattoir de la carte principale (2026-11-10)

Bâtiment « Slaughterhouse » (prefab `CommerceBriqueOcre3x2`, nommé « DRUGSTORE » dans la scène), déjà aménagé (porte, pièce,
comptoir : migration « Commerces : porte et pièce »). « Ranch > PNJ > Poser l'abattoir (boutique Slaughterhouse, carte principale) »
(`Editor/Migrations/PoserAbattoirCarte.cs`) : même recette que le boucher ; copie `Sauvegardes/CartePrincipale-avant-abattoir.unity` ;
`PnjAbattoir` derrière le comptoir de CE bâtiment (`PlaceCommercantDuBatiment` : le parent de l'enseigne qui a « PieceRdc »), sinon
sur le trottoir ; sous « PNJ de Beckwood », horaires. Relançable. Pas vu en jeu.
**Menu de l'abattoir (2026-11-11)** : le même que le boucher (`MenuBoucher`, qui prend tout `Acheteur`). Ce que le menu demande est sur
`Acheteur` (virtuel) : `LesPaliers`, `SanteRemplie`… `PalierAtteint`, `PrixAuPalier`, `TexteExigence(critère, palier)`, `PhraseDonne`,
`BoutonVendre`, `NomBoutique` (champ `nomBoutique` déplacé du Boucher vers Acheteur, même nom : valeurs gardées ; vide = `NomBoutiqueParDefaut`).
Par défaut un seul palier « Toutes bêtes » qui prend tout (« Tout poids », « Tout âge »…) au prix de l'acheteur : c'est l'abattoir
(« Abattoir de Beckwood », « Vendre à l'abattoir »). L'abattoir n'utilise plus la fiche `MenuVente`.
[E] sur un acheteur (`Acheteur.Interagir`, tous depuis le 2026-11-10) : s'il a une fiche (apparence) avec un dialogue, on lui parle
toujours (la vente s'ouvre par l'action « Ouvrir son menu de vente des bêtes ») ; sinon rien tant qu'aucune bête n'est amenée.

## L'enclos de vente : EnclosVente (2026-11-10) — codé, pas vu en jeu

Benjamin : « à côté de la boucherie, une zone où le joueur dépose les bêtes à vendre, 5 au plus ; s'il ne les a pas mises dans
l'enclos, le boucher le lui dit ». `EnclosVente` (Scripts/Commerces) : un rectangle `taille` (8 × 6 m par défaut) centré sur l'objet,
tourné avec lui, `capacite` (5) ; `Betes(mains)` = les bêtes dedans (pas celle encore tenue au licol), les plus proches du centre,
au plus 5 ; `Pres(position)` = l'enclos à moins de 50 m. Le joueur y mène ses bêtes et les lâche (une bête lâchée hors d'un pâturage
reste là). `Acheteur.BetesApportees` / `BeteApportee` (tous les acheteurs depuis le 2026-11-10 : boucher ET abattoir) : avec un enclos
à moins de 50 m (le plus proche de l'acheteur), SEULEMENT ses bêtes (menu, condition de dialogue) ; sans enclos (Bac à sable…), la bête
menée ou la remorque, comme avant. Deux boutiques voisines : un enclos devant chacune, ou un seul partagé (le joueur choisit à qui vendre). Condition de dialogue renommée « Des bêtes à vendre attendent dans son enclos »
(`bete_amenee()`). Prefab `Prefabs/Commerces/EnclosVente` créé tout seul s'il manque (`ConstructeurEnclosVente`, aussi « Ranch >
Commerces > Créer le prefab de l'enclos de vente » ; jamais écrasé) : clôture PROVISOIRE (poteaux, deux planches, entrée de 2,4 m au
milieu du côté -Z), sol de terre ; matériaux « Cloture » et « Terre » déjà générés pris tels quels (surtout pas `CreerMateriaux()`, qui
remet leurs couleurs). Benjamin fera les assets et le pose lui-même.
**Les bêtes y restent** : lâchée dedans, une bête flâne seulement dans l'enclos (`EnclosVente.PointInterieur`, à `margeBetes` 1,3 m de
la clôture ; `Bovin.PointDehors`) et ne fuit pas le joueur (`Bovin.Rabattre`) : elle ne sort qu'au licol ou au lasso.
**Y envoyer une bête** (2026-12-16, Benjamin : « elles se heurtent sur les barrières, elle veut pas rentrer ; que le joueur puisse cliquer dans
l'enclos ») : la bête qui suit le joueur, l'enclos visé (cerne jaune, jusqu'à `porteeOrdre` 10 m, rien devant), [E] : elle y va **seule**
(`Bovin.AllerDansEnclos`, comme au van) : avec son corps jusque devant l'entrée en contournant la clôture, puis sans corps par l'entrée
jusqu'à la place la plus libre. Plein (`capacite`) : rien. Pour tous les enclos de vente du jeu.
**Essai en jeu** (apparition dans un endroit dégagé à l'air libre, 4 à 12 m autour du joueur) : « Ranch > Essais > Deux bêtes à vendre près du joueur » (en Play) : devant le joueur, une vache réglée sur le plus
haut palier du boucher (laissée sur place, `Lacher()` hors pâturage) et un taureau sur le premier (au licol : `PreparerAchat`). Les
mener dans l'enclos ([E] sur la bête, « Laisser X ici »), puis parler au boucher.

## Le menu du boucher : MenuBoucher (2026-11-10, d'après la maquette de Benjamin) — codé, pas vu

Le boucher n'ouvre plus la fiche de vente commune : `Boucher.Interagir` → `MenuBoucher.Ouvrir` (MenuFlottant, créé à la 1re
ouverture). Cadre en cuir, cartes en papier crème, bandeaux bordeaux. Gauche : « Boucher » (couperets), « Bête présentée », ‹ n/N ›
entre les bêtes apportées (`Acheteur.BetesApportees` : la menée, puis la remorque, à portée), nom et description, PHOTO de la vraie
bête (`PortraitBete` : de trois quarts, détourée, sur un décor de pré dessiné par code ; prise à l'ouverture, 3 images, couche 31
comme le cheval ; gardée tant que le menu est ouvert), badge « Qualité de la viande » (niveau d'élevage), caractéristiques en barres
(santé /100, poids et âge jusqu'à 1,25 × le plus exigeant des paliers, qualité /100). Droite : « Exigences du boucher », un bloc par
palier de `ReglagesRanch.paliersBoucher` (médaille pour le premier, couronne ensuite) : 4 exigences cochées / barrées, « Atteint » /
« Pas atteint », PRIX ESTIMÉ à ce palier (`Boucher.PrixAuPalier`, même non atteint). En bas : « Vendre au boucher | prix »
(grisé « Il n'en veut pas »). Pas de barre du haut ni de colonne des magasins (retirées de la maquette). Icônes : `IconesBoucher`
(dessinées par code, blanches, teintées). Textes dans anglais.txt (« Menu du boucher »). L'abattoir garde `MenuVente` (à voir après).
À venir : l'enclos devant la boutique où le joueur laisse ses bêtes (le ‹ n/N › est prêt).
**Barre de défilement de « Tes bêtes »** (2026-11-10) : rail fin brun pâle à droite de la liste, poignée brune (plus foncée au survol,
attrapable), qui n'apparaît que s'il y a plus de bêtes que de place (`ScrollbarVisibility.AutoHide`) ; la molette marche aussi. La
scène d'essai pose cinq bêtes (deux excellentes, une supérieure, deux refusées dont une trop vieille).
**Les dessins de Benjamin** (2026-11-10 : une vache et une hache, traits noirs sur blanc) : convertis par `Tools/Icones/convertir_dessins.py <dessins> <sortie> [vache.png] [hache.png]`
(Python + PIL : traits → blanc opaque, fond → transparent, intérieur trouvé par remplissage depuis le bord ; la vache reçoit l'intérieur
à peine teinté et les traits des morceaux dans la bête seulement ; la hache sort pleine et en contour) dans `Resources/Commerces/`
(`Vache_Decoupe`, `Hache`, `Hache_Contour`). `IconesBoucher.DeBenjamin(nom)` les charge ; `Decoupe()` = la vache, `Couperets()` = la
hache (emblème, frise, bouton) ; les dessins par code ne servent plus que si l'image manque.
**Retouches 5** (2026-11-10) : plus de nom ni de type sur la photo (seul le tampon) ; plus de phrase sous le titre (l'en-tête :
emblème, « BOUCHER », nom de la boucherie) ; le bœuf du filigrane refait une 3e fois façon affiche de boucher (`decoupe3` : grand
corps, tête basse, corne, oreille, fanon, deux pattes épaisses avec sabots, queue à touffe, œil ; traits des morceaux et des jarrets).
**Retouches 4** (2026-11-10, Benjamin : tampon « pas visible », portrait du boucher « on ne voit rien », vache du filigrane « on ne
sait pas ce que c'est ») : le tampon est posé sur une étiquette de papier crème avec une petite ombre ; plus de portrait du boucher :
un EMBLÈME (médaillon brun cerclé d'or, couperets dorés), « BOUCHER » en petites capitales, le NOM DE LA BOUCHERIE en grand titre
(`Boucher.nomBoutique`) ; le filigrane redessiné (`IconesBoucher.Decoupe` : bœuf de profil avec museau, corne, oreille, queue, quatre
pattes, fanon ; corps à peine teinté, traits des morceaux), plus grand et plus visible. `PortraitBete.Visage` reste, inutilisé.
**Tampon et en-tête de boutique** (2026-11-10, Benjamin : « encore trop simple » ; choisis parmi 4 idées) : sur le coin de la photo,
un TAMPON de verdict de travers (`TexturesCommerce.Tampon` : double filet à l'encre usée ; or / vert / rouge pour refusée ; il se
pose d'un coup, 1,9× → 1×, à chaque bête choisie) ; l'EN-TÊTE : le portrait du boucher (`PortraitBete` avec `Visage = true` : son
visage de face, photographié au besoin, après la photo de la bête — `EnPrise`, une prise à la fois), le nom de sa boutique en petites
capitales (`Boucher.nomBoutique`, réglable, « Boucherie de Beckwood »), le titre, sa phrase, le schéma des morceaux du bœuf en
filigrane à droite (`IconesBoucher.Decoupe`) et une frise aux couperets sous l'en-tête.
**Retouches 3** (2026-11-10) : plus de voile blanc sur la photo (un filet fin à la place) ; décor de la photo plus clair et plus vert ;
titres en gras renforcé (`FontStyles.Bold` sur Merriweather) ; texte des cases plus gros (23 gras) ; **choix du palier** : dans la
ligne Prix, chaque palier atteint se clique (clair + filet de sa couleur, survol, son) ; celui de la vente est plein ; par défaut le
plus haut atteint ; la question et la vente se font à ce prix (`Acheteur.Vendre(bete, prixChoisi)`), remis au plus haut en changeant
de bête.
**Retouches 2** (2026-11-10) : le panneau de gauche n'est plus brun du tout (« enlève ce marron, refais comme avant ») : carte claire
sur papier (`TexturesCommerce.Papier`, ombre légère), photo fondue dans la carte, textes à l'encre, lignes surlignées en brun très
léger, trait or sur la choisie ; « Vendre au boucher » et « Oui » en VERT (`TexturesCommerce.Vert`, texte blanc, pièce « € » gardée).
**Retouches** (2026-11-10, Benjamin, dans la scène d'essai) : panneau brun de nouveau UNI (la texture `Cuir` et sa couture : « je
préférais comme avant », `TexturesCommerce.Cuir` n'est plus utilisée) ; papier gardé ; « Vendre » doré plus clair, moins orange ; textes
plus gros et plus gras (titre 46, critères 24 gras, valeurs 25, exigences 21 medium, noms de paliers 26, noms des bêtes 22 gras…).
**Scène d'essai** (2026-11-10, Benjamin : « c'est long de lancer le jeu pour tester l'interface ») : « Ranch > Essais > Scène d'essai du
menu du boucher » ouvre `Assets/Ranch/Scenes/Essais/MenuBoucher.unity` (créée la 1re fois ; « Refaire… » la reconstruit) : sol, lumière,
caméra, le boucher (PnjBoucher), `ApercuMenuBoucher`. Play : trois bêtes d'essai réglées d'après ses paliers, puis
`MenuBoucher.OuvrirApercu` (sans joueur : `MenuFlottant.OuvrirSansJoueur`, et `Obtenir` met les menus sur leur propre canvas « Menus (canvas) »,
toujours depuis le 2026-11-17, au-dessus du HUD et visible même HUD masqué) ; [Espace] ou R le rouvre avec des bêtes neuves. Le menu montre le TYPE de la bête (Vache, Taureau, Veau…) au lieu de
sa description de fiche.
**Textures et bouton doré** (2026-11-10, Benjamin : « le fond est bien, il manque un peu de texture » ; « Vendre » pas assez lisible →
doré + pièce « € ») : `TexturesCommerce` (dessinées par code, 1 px par unité) : `Papier` (grain, fibres, variations douces, bords un peu
assombris) pour le cadre et la question, `Cuir` (pores, plis, bords sombres, couture claire) pour le panneau brun, `Or` (dégradé brossé,
reflet en haut, liseré) pour « Vendre » et « Oui », `Piece` (disque crème cerclé d'or, « € » écrit dessus). « Vendre » : texte encre ;
grisé sans sa pièce s'il n'en veut pas.
**Vendre : la question, puis la transaction** (2026-11-10, Benjamin) : « Vendre au boucher » ouvre une question par-dessus le cadre
(« Vendre Gaston ? », « Le boucher vous en donne 1 416 € · Excellent », Oui brun / Non crème ; [E] ou Échap = Non, le menu reste
ouvert). Oui : le son de vente (`SonsInterface.Sons.commerces.vente`, ReglagesRanch > Son > Sons Interface > Commerces ; vide = un
« cling » de pièces + une note claire fabriqués par code), le gain « +1 416 € » qui jaillit et monte au-dessus du bouton, 16 pièces
qui sautent et retombent, l'éclair du bouton ; puis la bête est vendue. La dernière vendue : le menu se ferme après l'animation (1,3 s).
**Style des commerces (version actuelle)** (2026-11-10, Benjamin : « pas de pancarte, juste une UI avec un cadre, très simple, sans
le bois ; l'identité mais plus pro, pas trop cartoon ») — remplace la version planchette ci-dessous : cadre crème 1300 × 760 au milieu
de l'écran (85 % au plus), ombre douce, filet fin ; en-tête « Boucher » + sa phrase + un trait ; à gauche un panneau brun plat (photo
fondue par `StyleRanch.Voile`, nom, « TES BÊTES » en petites capitales, lignes avec trait doré sur la choisie, pastilles fines) ; à
droite le tableau (rayures légères, paliers soulignés de leur couleur, pastilles vertes/rouges, ligne Prix : palier atteint plein,
les autres en filet) et « Vendre » sur un bouton brun plat. Aucune image de Resources/Fiche. Mêmes sons, survols et fondu.
**DA de la fiche du cheval** (essai, remplacé) (2026-11-10, Benjamin : « garder la même DA pour les interfaces », « copier l'UI de la pancarte avec
les sons, les hover, les animations ») — remplace le cuir et les bandeaux bordeaux : planchette + pince ; à gauche la carte brune
(`Panneau_Cheval`, photo de la bête choisie fondue dans le brun, nom blanc, puis TES BÊTES en lignes crème avec pastille de verdict,
la choisie éclairée) ; à droite « Boucher » à l'encre, sa phrase, `Bandeau_Titre`, le tableau (en-têtes de paliers sur `Bouton_Miel`,
critères sur `Bouton_Creme`, cases `Forme_Arrondie` vertes/rouges) et « Vendre » sur `Bouton_Brun`. Survol (miel + grossi + son
`commun.survol`), clic (`commun.clic` / `commun.refus`), `pancartes.prise` à l'ouverture et `raccrochage` à la fermeture, fondu
d'apparition (0,22 s). 1400 × 820 à 88 % de l'écran au plus.
**Design refait : liste + comparaison** (2026-11-10, Benjamin : « je ne sais pas ce que je peux vendre, il faut comparer les
statistiques de la bête avec ce qu'il demande ») — remplace la carte « Bête présentée » et les blocs par palier décrits plus haut :
à gauche « Tes bêtes », une ligne par bête amenée (nom, type, verdict en pastille : dernier palier en or, les autres en vert,
« Refusée » en gris, et le prix), clic = la choisir (filet bordeaux) ; à droite la bête choisie (photo, nom, grand verdict, prix) puis
le TABLEAU : lignes Santé / Poids / Âge / Qualité / Prix, colonnes « Ta bête » puis une par palier (ce qu'il demande, case verte
cochée ou rouge barrée), la ligne Prix met en avant le palier atteint ; « Vendre au boucher » vend la bête choisie.
**Mise en page refaite** (2026-11-10, Benjamin : « en plein écran, illisible, rien n'est aligné, les couleurs ne vont pas ») : dessinée
à 1400 × 800, mise à l'échelle au milieu de l'écran (75 % de la largeur ou 82 % de la hauteur au plus) ; tout placé depuis le coin
haut gauche de son parent (`Case`), les icônes par leur centre (`Centre`) sur la ligne de leur texte (avant : `FabriqueUI.Placer`
met le pivot à l'ancre, d'où les décalages) ; couleurs plus sombres (bordeaux profond, cuir sombre, icônes dorées sur les bandeaux).
Constat : la vache n'est adulte qu'à 30 mois (prefab Vache) alors que le boucher veut 18-24 mois : ses bêtes sont des « veaux ».
**Dialogue d'abord** (Benjamin : « il doit quand même pouvoir avoir le dialogue ») : [E] sur le boucher → s'il a un dialogue (celui
de la fiche de son apparence), on lui PARLE, toujours (`DialoguePnj` posé tout seul sur « Apparence », projet Yarn pris dans
`GrapheDialogue.projet`, posé par l'export) ; la vente s'ouvre depuis le dialogue : action Faire… « Ouvrir son menu de vente des
bêtes » (`<<vente>>`, `Acheteur.OuvrirVente`, ferme la conversation), condition Si… « Le joueur a amené une bête à vendre »
(`bete_amenee()`). Sans dialogue : [E] ouvre le menu si une bête est amenée (comme avant).
**Essai sans amener de bête** : « Ranch > Essais > Menu du boucher (3 bêtes d'essai) » (en Play, `EssaiMenuBoucher`) : trois bêtes
posées devant lui, réglées d'après ses paliers (Excellent, Supérieur, refusée ; santé, poids, âge, qualité d'élevage par ses
compteurs), puis `MenuBoucher.OuvrirEssai` ; celles qui restent sont retirées à la fermeture ; « Vendre » vend pour de vrai.

## Vendre une bête : Acheteur, Abattoir, Boucher, MenuVente

- `Acheteur` (base) : un PNJ immobile qui n'achète que la bête qu'on lui apporte, à moins de `rayonVente` (100 m) : la
  bête menée en priorité, sinon une de la remorque (`BeteApportee`). [E] « Montrer Gaston à l'abattoir » → `MenuVente`.
- **Le palier du joueur** (2026-12-08, `VentesParPalier.md`) : `Acheteur.Facteur` = le marché de la viande × `FacteurPalier` (le
  multiplicateur de prix du palier de renommée du joueur) : tous les prix au kilo (boucher, ses colonnes ; abattoir) et le veau à l'abattoir.
- Chaque acheteur donne : `PrixAuKg(bete)` (prix au kilo du prefab de la bête, × `Facteur`), `NomAffiche`, `Titre`, `Refus(bete)`, `PrixPropose(bete)`,
  `DetailPrix(bete)`, `Tableau(bete)` (lignes alignées : Santé, Poids, Âge, Qualité ; `Ligne(...)`, `Exigence(...)`).
- **Abattoir** : une bête adulte d'au moins 350 kg (`poidsMin`, 2026-12-17 ; un veau, à prix fixe, passe toujours) ; prix = poids × `prixKgAbattoir` de la bête (sur son prefab Vache ou Taureau) ; ne regarde pas la qualité.
- **Boucher** : `paliersBoucher` (Supérieur, Excellent : santé min, poids min, âge en mois min–max, qualité d'élevage
  min, multiplicateur) ; prix = poids × `prixKgBoucher` de la bête × multiplicateur du plus haut palier atteint ;
  refuse une bête qui n'en atteint aucun. Le tableau a une colonne par palier, exigences en vert ou rouge.
- `ImposerPrix(bete, prix)` : un prix imposé par le tutoriel passe outre les exigences.
- `Vendre(bete)` : `Argent.Ajouter(prix)` puis la bête est détruite (elle libère le licol).
- `MenuVente` (un `MenuPnj` partagé par tous les acheteurs) : image selon le type (veau femelle/mâle, vache, taureau),
  nom et description, tableau, détail du calcul, prix ou « Refusée », bouton « Vendre ». Rafraîchi en continu.
- Les liens `remorque` et `menu` sont retrouvés au lancement s'ils manquent.

## L'essai de la vente des bêtes (2026-12-07) — scène à part

Benjamin : « fais une scène séparée ; on travaille les bêtes pour qu'on puisse les prendre pour les livrer, puis comment on les livre ».
« TOUT LANCER : la vente des bêtes » (`Editor/Outils/SceneEssaiVenteBetes.cs`) ouvre `Scenes/Essais/VenteBetes.unity` (générée, la crée
la 1re fois) et lance le Play : au sud **ton pâturage** (niveau 3), devant lui **ton pick-up** (PickUp4x4) et la **remorque** juste
derrière, pas accrochée ; au nord une rue, **le boucher** (ouest) et **l'abattoir** (est), chacun avec son **enclos de vente** devant lui.
`EssaiVenteBetes` (`Scripts/Commerces`) crée au Play 3 taureaux et 3 vaches réglés d'après les paliers du boucher (une prête
« Excellent », une prête « Supérieur », une pas prête ; âge au DÉBUT de la fenêtre du palier), comme des bêtes rechargées
(`PreparerRestauration`) ; argent de départ 500 $, 9 h. État : inspecteur de « Essai de la vente des bêtes » (chaque bête : où elle est,
son palier chez le boucher, âge, poids ; « Voir ») ; journal `Logs/Tests/vente_betes.txt` (chaque changement, chaque vente, une mesure
toutes les 5 s).

## Le parc de vente des bêtes, au sud de la ville (2026-12-07)

Benjamin : « pour poser l'enclos, mettre les bêtes, il n'y a pas beaucoup de place ; il faut un terrain où il y a de la place, et qu'on
puisse se garer ; là c'est en pleine rue ». Choisi : le pré au sud de Beckwood, à l'est de la route du pont, entre la route du tour de
la ville et la rivière ; on y déplace **les deux** acheteurs (boucher et abattoir). Le premier parc (blocs, dalle noire) : « rien ne va,
ce n'est pas un prototype, fais-moi ça proprement » → refait le même jour au niveau de la ville ; puis « pourquoi tu n'utilises pas
le pack de routes ? […] les lampadaires, on peut s'en passer » → l'entrée et la cour avec le pack RoadKit, sans réverbères.
- Posé par la migration « Parc de vente des bêtes au sud de la ville (carte ouverte) » (`Editor/Migrations/ParcVenteBetes.cs`) ou par le
  TOUT LANCER (qui enregistre la carte). Copie de la scène et du terrain d'abord ; ce qui gênait est désactivé (pas supprimé) ; une bête,
  un PNJ, un véhicule ou un grand morceau de paysage (testé sur ses vrais sommets) dans la place : rien n'est fait, la console dit quoi.
  Le parc d'avant est retiré (le tout premier, en blocs : son herbe rendue, copiée de `Sauvegardes/Avant-parc-vente-betes_*`, la plus
  ancienne). Puis elle **refait toutes les routes du pack** (`RefaireRoutesKit` : terrain aplani et herbe effacée sous la nouvelle
  route) et le **réseau routier des PNJ** (`GenererReseauRoutier`). Relancée sur le parc à jour (« Cour/RouteEntreeDebut ») : rien.
  Refaire les routes avait remis un vieux bout en impasse de 2nd Avenue (plan (570, 598) → (640, 640)), absent de la scène, qui
  traversait le parc en diagonale : retiré de `RoutesCarte` (2nd Avenue s'arrête à la route du tour ; l'entrée du parc la prolonge).
  « Parc de vente : réparer la route (la diagonale retirée) » refait routes et réseau et rend l'herbe le long de l'ancienne diagonale.
- Le parc : `Editor/ConstructeurParcVente.cs`. Repère : origine au bord sud du trottoir de la route du tour (x 166), x vers l'est, z vers
  le nord. **Entrée** : une route du pack (chaussée de 8 m, trottoirs) du milieu du carrefour en T le plus proche (`ReseauRoutier` : nœud à
  3 tronçons ; il devient un carrefour à 4 branches) jusqu'à la cour. Ses deux bouts sont des repères de la cour (`RouteEntreeDebut`,
  `RouteEntreeFin`) que le générateur des routes lit (`ReseauKit` → `RoutesDesLieuxKit`) : refaire les routes la garde. **Cour** au
  goudron du pack (`M_Road_Plain` ; dalle qui suit le sol, cases de 50 cm, 5 cm au-dessus, sans collider) de 98 × 19 m, cernée de **bordures** de béton du pack (`M_Road_Concrete`, 17 cm ; coupées à l'entrée, aux perrons, aux barrières des enclos) ; une
  **rangée de places** (2,7 × 5,5 m, traits blancs du pack) le long de la pelouse de l'avant ; devant chaque enclos une **aire de chargement** hachurée en jaune du pack
  (8 × 12 m) qui touche sa barrière. Au fond, d'ouest en est : la **boucherie** (`CommerceBriqueRouge3x2` de la ville, enseigne MILLER'S
  BUTCHER, auvent bordeaux ; le boucher derrière son comptoir, `PlaceCommercant`), son enclos, une pelouse, l'enclos de l'abattoir, le
  **bureau** de l'abattoir (`CommerceBoisGris2x1`, « OFFICE » ; l'abattoir derrière son comptoir) et le **hangar** (prefab
  `Commerces/HangarAbattoir` : tôle nervurée, 2 portes roulantes, enseigne SLAUGHTERHOUSE, ventilations, groupe froid). Chaque bâtiment
  est posé au plus haut du sol sur une **fondation** de béton, un **perron** de dalles du pack devant sa façade. Pas de réverbères (Benjamin). **Clôture** de
  ranch tout autour (ouverte à l'entrée, un seul mesh avec collider). Les enclos de vente (les siens, provisoires) : barrière vers la cour.
- `PlaceCamionAbattoir` (devant le hangar) : le camion des Hill s'y gare (`BoucleClans.LivraisonHill`).
- Les PNJ ne se garent pas encore dans la cour (leurs places viennent du réseau routier, pas de la scène). L'ancienne boutique MILLER'S
  BUTCHER de la ville reste, en décor, sans boucher.
- Essai : « TOUT LANCER : livrer au parc de vente (carte principale) » (`Editor/Outils/EssaiParcVente.cs`) : Play sur la carte, partie
  relue (la 1re fois, il pose d'abord le parc et enregistre la carte), puis le pick-up et le van accroché garés dans l'aire de chargement
  du boucher (pied de la rampe 1,5 m devant la barrière), porte ouverte, un taureau (haut palier) et une vache (premier palier) dedans,
  John à côté ; 9 h si le boucher est fermé. Ces bêtes sont à John (comme achetées) : un [F5] les sauverait. Journal
  `Logs/Tests/parc_vente.txt` (chaque changement, une mesure par seconde, chaque vente).

## Les magasins : MenuMagasin (base de MenuMateriel, MenuMarche, MenuTerrains, MarchandFoin)

- Un `MenuPnj` (panneau existant dans la scène, construit par `ConstructeurMagasin`) : à gauche la liste des produits
  rangés par groupe (lignes clonées de `modeleLigne` : Image, Nom, Etat, Prix ; titres de `modeleGroupe`) ; à droite la
  fiche (grande image, prix, détails, description), la quantité (− / +) et le bouton.
- Un dérivé donne `Titre` et `Produits()` : une liste de `Produit` :
  `groupe`, `nom`, `image`, `prix`, `details`, `description`, `refus` (grisé avec la raison), `limite`,
  `versInventaire` (une case libre par exemplaire), `donner` (ce que reçoit le joueur pour un exemplaire), `annonce`,
  `vente` (c'est le marchand qui achète : on reçoit le prix, `donner` retire un exemplaire), `destinations` + `donnerA`
  (« Où l'envoyer ? » : l'agence foncière).
- `Limiter` calcule le maximum (limite, cases libres, argent) et la raison d'un refus (« Inventaire plein », « Pas assez
  d'argent »…). Les produits sont recalculés 4 fois par seconde et juste après un achat.
- **MenuMateriel** : objets → `Inventaire.Nouveau(type)` ; véhicules → l'objet caché devant le magasin s'active (un
  seul exemplaire, « Possédé »).
- **MenuMarche** : `Instantiate(modele.ModelePour(sexe) ?? modele)` (prefab Vache ou Taureau) + `PreparerAchat(sexe, veau, mains)`, puis le menu se ferme ; refusé si les
  mains sont prises. **Poule** (depuis le 2026-10-19) : produit ajouté en dernier si `modelePoule` est lié (champs
  `modelePoule` et `imagePoule`, posés par la migration `AjoutVentePoules` / « Mettre à jour les prefabs et les scènes »,
  et par `ConstruireMarchandBetes`) ; `Instantiate(modelePoule)` puis `Poule.Interagir(mains)` (dans les bras) ; refusée
  si on tient déjà une poule ou un objet. `ImposerPrixVeaux`, `DerniereAchetee` (tutoriel).
- **Les poulaillers chez Reed** (2026-11-18) : `MenuBoutiqueTutoriel`, rayon « Poulaillers », livrés au stock de Ton terrain (voir `Poulailler.md`).
- **MenuTerrains** : `ZoneRanch.RecevoirTerrain(niveau)` sur la propriété choisie ; limite `Propriete.TerrainsMax`. **Poulaillers** (depuis le 2026-10-18) : petit, moyen, grand à `ReglagesRanch.prixPoulaillers` (170, 340, 510), `ZoneRanch.RecevoirPoulailler(rang)` ; modèles sur `Propriete.modelesPoulailler`.
- **MarchandFoin** : `tas.Livrer(foinParAchat)` ; sacs : `sac.Nouveau()` dans l'inventaire ; œufs : vend un œuf à la
  fois depuis les paniers de l'inventaire (`prixOeuf` × le palier de renommée du joueur, 2026-12-08, `VentesParPalier.md`). `ImposerPrix` (tutoriel).

## VendeurMenu, VenteParcelle

- `VendeurMenu` : [E] (texte `invite`) ouvre son `menu` (un `MenuPnj`), avec les horaires du commerçant.
- `VenteParcelle` : vend une parcelle précise à un prix imposé (`ImposerPrix`) ; vendue, la pancarte « À vendre » se
  cache (`Vendue`, `Vendre()`).

## Boutiques du tutoriel : seulement ce qui est demandé (2026-10-21)

Tant qu'un achat du tutoriel reste à faire (`EtapeAchat.Restreint`), les deux boutiques (`MenuBoutiqueTutoriel`) ne laissent acheter que l'objet de l'étape en cours, en un seul exemplaire : les autres produits sont grisés (« Pas maintenant »), un objet déjà pris aussi (« Tu l'as déjà »). Entre deux étapes d'achat, ou avant la première, rien ne s'achète. Une fois tous les achats faits, la boutique redevient libre.

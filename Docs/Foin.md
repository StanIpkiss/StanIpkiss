# Foin et nourriture : fiches, lots, grange, fourche, brouette, fournisseurs

Dossier : `Assets/Ranch/Scripts/Foin/` (`Nourriture` (+ `Lot`), `Grange`, `Fournisseur`, `MiniJeuFourche`, `Brouette`,
`IReceptacleFoin`, `SonsFoin`). Fiches : `Assets/Ranch/Nourritures/` (Herbe, FoinFaible, FoinMoyen, FoinEleve, Graines).
Prefabs : Ferme/Grange, Ferme/GrangeCompacte, Objets/Brouette. Le tas du fournisseur est construit dans la scène.
Relu le 2026-12-22 (la grosse botte sur son support, en vraie paille, scène d'essai : validée en jeu) ; 2026-12-17 (foin de qualité en vente chez Reed, préféré à l'herbe ; à essayer) ; 2026-12-07 (le foin acheté va au stock du PC, puis dans une grange) ; 2026-12-04 (grange compacte vendue chez Reed ; la grange de Reed manquait : modèle cherché dans les enfants du prefab ; la brouette sauvée est recréée au chargement) ; 2026-12-02 (audit : la grange achetée porte `GrangeAchetee`, voir `Ferme.md` « Bâtiments achetés ») ; 2026-11-29 (foin vendu chez Reed Feed, livré dans la grange du joueur : `Commerces.md`) ; avant : 2026-10-16.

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

## Les bottes de foin (décidé le 2026-12-22 ; 2e essai VALIDÉ dans la scène d'essai, pas encore dans le vrai jeu)

Benjamin : « les bottes de foin, je suis grave d'accord, ça serait beaucoup mieux ». On achète des bottes, on les voit une par une, et on voit les places
vides : plus de tas de 300 unités qui monte et descend. **Ouvert** : comment on les reçoit, les porte et les range (il n'aime pas trop le clic au PC : « on la
pose, bon, sans plus »), et combien une botte nourrit.

- **La grange actuelle ne lui plaît pas** (2026-12-22) : « le système actuel du foin, dans cette espèce de remorque, je suis vraiment pas fan » ; la botte, « j'aime
  beaucoup, après, à voir comment ça se passe en jeu ».
- **Tout accrocher à la clôture : idée VALIDÉE** (2026-12-22, pas codée) : « ça gagne de l'espace au milieu, j'aime beaucoup l'idée, franchement c'est pas bête » ; la
  mécanique se juge en jeu. **Deux pâturages posés côte à côte ne doivent pas bloquer**.
- **Chaque pâturage garde SON râtelier et SON abreuvoir** ; un seul partagé entre deux pâturages : REFUSÉ (« le stock est important : un seul pour deux, ça va se vider en
  quelques minutes »). Maquette vue de dessus (4 vues) : https://claude.ai/artifact/ScrFigzxqeqgXTETxX6Bkx

**L'essai** (2026-12-22, « c'est top, fais-le dans une scène, avec quelques bêtes, que je puisse voir ») : `Essais/Cloture.unity`, générée (« TOUT LANCER : le
pâturage à la clôture », `SceneEssaiCloture.cs`, journal `Logs/Tests/cloture.txt`). Le jeu et les prefabs de pâturage ne changent pas.
- **Premier essai, petites bottes de 20 kg portées à la main : ABANDONNÉ** (2026-12-22, code supprimé) : « pas forcément fan », « perplexe », « dans la vraie vie, c'est des gros
  cubes » ; il manquait un **support** visible, et « j'aimais bien avec la fourche ».
- **La grosse botte sur son support, entamée à la fourche : À L'ESSAI** (2026-12-22, « j'aime bien ce que t'as proposé, on pourrait tester ») : essayée : « c'est grave intéressant, j'aime bien, franchement c'est propre ».
  - `SupportFoin` (prefab `Paturage/SupportFoin`, 1,8 × 1,35 m) : cadre en bois et petit toit contre la clôture, dehors, visible même vide. La botte (**240 kg**, `poidsBotte`) ne
    se porte pas ; chaque fourchée (**20 kg**, `parFourchee`) la creuse là où on regarde, jusqu'au support vide.
  - `Fourche` (celle du fumier) : [E] la prend, clic gauche pique dans la botte, clic gauche la vide dans le râtelier visé. Le foin ne se jette pas par terre : il reste sur
    les dents. Râtelier presque plein : ce qui n'entre pas reste sur la fourche.
  - **Détacher les ficelles d'une botte neuve** (« la première fois que le foin est nouveau, une petite mécanique qu'on puisse le détacher, genre très rapide, il faut que ça
    soit très satisfaisant »).
    - Premier essai, [E] et la ficelle part toute seule : REFUSÉ (« je suis pas trop fan de la mécanique »). Couper au couteau : REFUSÉ (« pas au couteau, ça sert à rien »).
    - Sa demande : « quelque chose avec la souris où le joueur doit tirer, comme un nœud, des ficelles… t'as la caméra qui change ». À L'ESSAI : `MiniJeuFicelle` (la caméra
      devant la botte, un peu au-dessus, on attrape un bout du nœud, clic tenu, on tire) et `FicelleBotte` (le nœud à deux oreilles : souple, puis dur, puis il lâche ; le foin se détend).
      `course` : combien tirer (0,24 m). Lâché trop tôt, le nœud reste à moitié défait. Les deux enlevées, la caméra revient seule.
    - Son retour : « c'est mieux », mais « ça tire un énorme long fil », « ça passe à travers » : toute la boucle (4 m) sortait par le nœud. Demande : « attaché au-dessus du foin
      et sur les côtés, et quand on tire, ça s'enlève ». Refait, à essayer : nœud sur le DESSUS, la ficelle s'ouvre en deux brins courts (1,25 et 1,75 m), celui de devant vient
      avec la main, l'autre part derrière ; rien n'entre dans le foin.
      Essayé : « c'est sympa ». Particules REFUSÉES (« pas fan ») : enlevées. Caméra « à recadrer un peu plus en haut » : remontée, à essayer.
    - **UN SEUL NŒUD** (décidé) : « le joueur, il tire une fois, il n'en faut pas deux, ça serait encore plus satisfaisant ». Une ficelle au milieu de la botte. **VALIDÉ EN JEU** (2026-12-22) : « j'aime beaucoup,
      c'est très bien, nickel comme ça ».
    - Tant qu'elle est là, la fourche ne prend rien : elle vibre.
    - Le son : de vrais enregistrements, il les écoute avant (« tu me fais écouter d'abord »). Rien de branché. Cinq de Freesound REFUSÉS
      (288932, 137711, 473583, 491960, 525268) : « pas quali », « il n'y a pas un son qui fait le bruit d'une ficelle ».
      Trois autres (841508, 465685, 463679) REFUSÉS : « c'est pas du tout ce que je cherche », « rien à voir ». Ne plus chercher là. Ce qu'il
      cherche : « un peu comme un petit coup de vent avec un coup de tissu ». Quatre essais fabriqués par calcul à sa demande, REFUSÉS :
      « la reverb est chelou », « un peu doublé », « pas encore assez quali ». Il faut un seul coup, sec.
      Tissu claqué (428336, 428337, 580967) et deux autres fabriqués REFUSÉS : « c'est pas encore ça, faudrait un truc plus avec du vent », mais
      « un bruit SEC, pas un vent avec beaucoup de reverb ». Trois coups d'air secs fabriqués
      REFUSÉS aussi : « pas quali », « pas un son de fouet », « il n'y a pas de reverb, il n'y a rien ». Le son de corde du lasso : REFUSÉ (« rien à voir »). ElevenLabs (`Logs/Sons/Ficelle_Botte`, recettes dans
      `essais.json`) : le n° 5 est « un peu » ça, « mais trop métallique » ; refait en plus mat (7 à 10), REFUSÉS :
      « vraiment pas de qualité », « pas agréable ». SON MIS DE CÔTÉ : ne plus en proposer pour ce geste sans qu'il le demande. Offre gratuite : à recréer avec un abonnement payant pour le jeu vendu. Rien de branché.
  - **Remettre le foin** (« si on a du foin sur la fourche, il faudrait qu'on puisse le remettre dans le bac à foin ») : fourche chargée, clic gauche sur la botte, ou sur le
    support vide ; le creux se remplit là. Jamais plus qu'une botte entière.
  - **Remettre la fourche** (« pareil pour la fourche, qu'on puisse la remettre sur le support ») : `AccrocheFourche`, deux chevilles sur le poteau de droite ; on les
    regarde, [E]. Elle garde le foin qu'elle porte.
  - Pas d'herbe dans la scène (foin moyen : mangé seulement quand l'herbe manque). **Pas sauvé** : ce qui reste de la botte, et la fourche accrochée (à faire en passant dans le vrai jeu).
- **Le beau modèle low poly** : commencé le 2026-12-22 (« j'aimerais bien qu'on attaque le foin dans Blender, juste le foin »). Les fichiers Blender restent **rangés et
  cohérents** : « il faut pas qu'il y en ait partout ».
  Un seul fichier pour tout le domaine : `D:/Blender/Projects/MyRanch/Paturage/Paturage.blend`, collection « Foin », refaite par `Scripts/foin.py`. Botte `Foin_GrosseBotte`, couleurs dans les sommets, sans texture. REFUSÉS : le bloc à facettes nues (« ça ressemble pas encore à un bloc de foin ») et les brins fins posés sur un cube (« trop collé… trop bizarre avec le côté cube, il faudrait que ça se marie plus »). 3e version : corps rectangulaire aux coins ronds, pincé au milieu par la ficelle, fait de 430 grosses mèches épaisses peignées dans le même sens et 240 brins fins (9 064 triangles). Creusement (`creuser`) : le corps descend, chaque mèche suit la facette où elle est couchée ; à refaire dans `SupportFoin` au branchement. Direction validée le 2026-12-22 (« tu gères, c'est beaucoup mieux ») ; « la paille, elle est longue… raccourcir un peu plus », puis brins pointus REFUSÉS (« il faut pas cet effet piquant, hyper pointu, il faudrait que ça soit plus doux, vraiment comme de la paille »). 4e version d'après sa photo (`Paturage/References/botte_paille_photo.png`) : brins courts, même largeur partout, bouts ronds, couchés à plat et croisés, dessus plus clair : « plutôt pas mal, mais il faudrait que le bloc soit un peu touffu ». 5e version : 210 petites touffes soulevées, surtout aux arêtes (réglage `TOUFFES`), 22 694 triangles, à alléger pour le jeu. Version lisse REFUSÉE (« je suis pas très fan de celui-là »), touffue préférée (« j'aime bien le côté un peu touffu ») mais ses brins raides et dressés REFUSÉS (« trop piquant, ça paraît bizarre »). 6e version : les brins font des arcs, les deux bouts rentrent dans la botte, et ils prennent la lumière de la botte (normales douces, à garder à l'export) ; « c'est bien, mais il faudrait que tu fasses un mix de avant et de maintenant, et après on sera bon ». 7e version, le mélange : 45 % des brins de touffe ont le bout libre, bas et courbé (réglage `LIBRES`), les autres restent en arc. Puis « la face en dessous, c'est trop plat, rajoute de la paille », « un peu plus fouillis et un peu moins doux ». 8e version : dessous bosselé et couvert de paille, brins plus croisés, 62 % de bouts libres, 270 touffes : « c'est pas mal » ; 30 668 triangles. **Dans l'essai depuis le 2026-12-22** (« nickel, tu peux le mettre dans la botte et on essaye ») : `exporter()` écrit `Assets/Ranch/Modeles/Foin/BotteFoin.bytes` (pas de FBX : le corps, la grille du dessus et la liste des 2 450 brins) ; `MaillageBotte.cs` en fait le maillage et le creux (même calcul que `Creux`), sur un autre fil (~14 ms par fourchée mesurés hors de Unity) ; `SupportFoin` pose les Mesh. De loin (LODGroup sur `Botte`) : 13 446 puis 5 470 triangles. On touche le corps seul. Matière `Paille` (shader `Ranch/CouleurSommets`). La ficelle suit les coins ronds. Modèle changé dans Blender : relancer `exporter()`. **Validée en jeu** (« ah oui en effet, niquel pour le foin »).
  **La fourchée et le râtelier dans la même paille** (« on fait le foin sur la fourche et le râtelier ? ») : `exporter_tas()` → `Fourchee.bytes` (7 220 triangles) et `Ratelier.bytes` (15 934, 4 944 de loin), affichés par `FormePaille` : quand le râtelier se vide, le corps baisse et les brins gardent leur épaisseur ; la qualité du foin change la teinte (terne, blond, plus vert). Foin seulement : les autres nourritures, le fumier et le compost gardent leurs blocs. Fourche : ajouté au prefab (`chargeFoin`). Râtelier : dans le prefab `Ratelier`, donc dans tous les pâturages, box et écuries (**décidé le 2026-12-22** : « on peut le mettre dans tout le jeu, on peut enlever la phase de proto, on peut mettre la vraie paille » ; pas encore vu hors de la scène d'essai). **VALIDÉ EN JEU le 2026-12-22** (« t'as trop géré… incroyable »).
  **Le creux (à suivre à la lettre au branchement)** : « quand on prend du foin… les contours, ça paraît buggé, il faudra faire très attention ». Cause : les brins étaient étirés et le bord faisait une lame. Refait (classe `Creux` de `foin.py`) : une grille 17 × 13 dit le foin qui manque (seul état à sauver) ; la pente s'éboule (`PENTE` 1,15) ; une crête entre le trou et le vide tombe (`CRETE` 0,30) ; le bord du trou s'arrondit ; chaque brin est **reposé à sa vraie taille** sur la nouvelle surface, jamais étiré. Trois aperçus à côté de la botte (une fourchée, entamée, presque finie). Contours validés dans Blender le 2026-12-22 (« les contours, c'est beaucoup mieux »).
- **Ensuite** (sa demande, après le support) : l'ordinateur à côté, dans l'essai, pour ajouter un pâturage, et une meilleure pose des éléments, « côte à côte, pour que ça matche ».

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

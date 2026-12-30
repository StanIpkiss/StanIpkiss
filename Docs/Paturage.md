# Pâturages : herbe, capacité, barrières, pancartes, râteliers

Dossier : `Assets/Ranch/Scripts/Paturage/` (`Paturage`, `Barriere`, `Pancarte`, `Ratelier` ; à l'essai : `PaturageCloture`, `PoseCloture`, `AccrocheCloture`).
Prefabs : `Prefabs/Paturage/` (TerrainNiveau1…4, AbreuvoirSimple/Double/Source, Ratelier, Barriere). Les pâturages de
départ sont construits dans chaque scène par le générateur.
Relu le 2026-12-30 (bêtes de race, prototype) ; 2026-12-23 (petit pâturage validé ; 3 m libres devant, à voir ; la pancarte montre le pré, à essayer) ; 2026-12-22 (à la clôture, dans le vrai jeu, support à foin compris ; le PC, la pose côte à côte, la clôture commune) ; 2026-12-10 (sur le relief) ; 2026-12-08 (revente au PC) ; 2026-11-25 (niveaux et prix) ; 2026-11-17 (audit : `BarriereDeLaPorte` null sans porte, matériau du sol détruit avec le pâturage, pancarte désactivée en pleine lecture) ; avant : 2026-10-16.

- `capacitePropre` (2026-12-30) : le nombre de bêtes d'un enclos particulier (l'enclos des croisements) ; 0 = celui de son niveau. Voir `Croisement.md`.
- **Dans le vrai jeu** (2026-12-22, Benjamin : « c'est validé, on passe le pâturage dans le vrai jeu » ; validé en jeu le 2026-12-23) : les pâturages achetés sont `TerrainCloture1…4`
  (`ReglagesRanch.modelesTerrain`) ; `TerrainNiveau1…4` ne servent plus qu'à les fabriquer et aux anciennes scènes. Sauvegarde : comme avant (`terrainsPoses`, `paturages`). Une
  partie d'avant : ses pâturages reviennent à la clôture, à leur place, avec leur eau et leur foin ; l'abreuvoir ne reprend pas son ancienne place, et la tâche d'un salarié
  retrouve son bac (`LieuSauve.Retrouver`). Un salarié remplit le râtelier du dehors, sans entrer. Le support et la grosse botte sont compris dans le pâturage (`Foin.md`).
- **À la clôture** (2026-12-22, voir `Foin.md`) : râtelier et abreuvoir à cheval sur la clôture du devant, remplis du dehors. Une bête bloquée ne passe plus « de l'autre
  côté » d'un abreuvoir si cet autre côté est hors de son pâturage (`Abreuvoir.ChangerDeCote`).
- **Au PC, côte à côte** (2026-12-22 ; décidé : « clôture commune » ; deux pâturages collés restent DEUX pâturages, une clôture entre eux, pas de fusion : validé en jeu, « on reste comme ça c'est très bien ! ») : les prefabs `TerrainCloture1…4` (faits
  d'après `TerrainNiveau1…4`, qui ne changent pas ; `VersionPaturageCloture` les refait), portés par `PaturageCloture`. La `Propriete` de la scène d'essai les donne au PC.
  - **Collé** (`PoseCloture.Coller`) : tenu à moins de 3,5 m d'un autre (`PosteDeGestion.aimantCloture`), il se colle : flanc contre flanc les devants alignés, dos à dos ou
    en équerre ([R]) ; décalé de plus de 3,5 m, il glisse le long de la clôture ; plus loin, il est libre. Jamais son devant contre une clôture.
  - **Clôture commune** (`PaturageCloture`) : le côté le plus court s'efface sur la partie commune (poteaux cachés, lisses coupées), l'autre reste entier. Le voisin déplacé,
    rangé ou vendu : elle revient. Refaite en jeu d'après les places, deux images après `Demander()` (les morceaux du relief d'avant ont alors disparu).
  - **Le devant libre** : 3 m (`passage` ; 4 avant le 2026-12-23, Benjamin : « on peut mettre 3 mètres au lieu de 4 », à voir en jeu) devant la clôture, compris dans le rectangle vert ou rouge du PC ; rien ne s'y pose, sauf ce qui s'accroche à cette clôture.
  - **Le support, la botte et la fourche** sont compris dans le pâturage (décidé le 2026-12-22 ; le support à part est abandonné) : voir `Foin.md`. Toujours le dos contre la clôture du devant, ouvert vers le dehors.
    **12 × 10 m** (2026-12-23, Benjamin : « la botte de foin, elle n'est pas du tout collée… à la clôture… elle est même pas en face » ; validé en jeu le 2026-12-23, « tout est nickel ») : de gauche à droite, support, râtelier, barrière, coffre, abreuvoir ; la pancarte est sur le poteau droit de la barrière, à hauteur des yeux. REFUSÉ : le support au bout du passage, tourné. Une partie d'avant : le contenu du coffre va dans le coffre déplacé (`PaturageCloture.AncienCoffre`).
  - La barrière ouverte glisse à 0,6 m (devant l'abreuvoir, pas à travers). Le support et sa botte sont sauvés (`Foin.md`).
- **Revente** (2026-12-08) : un pâturage acheté, sans bête, se vend au PC (bouton « Vendre ») pour la moitié de son prix ; voir `Ferme.md` (`Revente`).

## Sur le relief (2026-12-10, à essayer)

Benjamin : « les pâturages sont complètement droits, ils prennent pas la forme du terrain » ; « aussi les poulaillers » ; sur une forte
pente : « il suit, toujours » (aucune pose refusée). Le PC pose un enclos au plus haut du sol sous lui (`PosteDeGestion.HauteurDePose`) :
son côté bas flottait. Maintenant `SuiviRelief` (`Commun/SuiviRelief.cs`, interface `ISuitLeRelief`) le recale **en jeu** sur
`TerrainJeu.Sol`, à son `Start` et après chaque `Deplacable.Poser` ; seulement un enclos `Deplacable` (ceux du joueur). Rien dans les
prefabs ni la scène ; rien à sauver (refait au chargement). Chaque morceau garde sa place d'origine (remise avant chaque calage).
- **Pâturage** : l'herbe devient une grille de 1 m, 4 cm au-dessus du sol ; chaque « Poteau » et grand poteau « Barriere » de `Cloture`
  garde sa hauteur au-dessus du sol et s'enfonce de 25 cm ; chaque « Lisse » est remplacée par des morceaux d'un poteau à l'autre (tous
  les ~3 m, même collider) ; la barrière (« EmplacementBarriere ») à la hauteur moyenne du sol sous ses deux bouts (elle reste droite :
  un jour possible sous un côté sur forte pente) ; les autres enfants (abreuvoir, râtelier, coffre, pancarte, porte) au sol sous eux.
- **Poulailler** : poteaux (enfoncés de 15 cm), fils (morceaux tous les ~1,5 m), murs invisibles (du sol le plus bas au plus haut + 1 m) ;
  la cabane à la hauteur du sol sous son milieu, ses murs descendent jusqu'au sol le plus bas (côté haut, ils s'enfoncent), paille et nids
  au sol ; le coffre accroché monte avec la cabane ; mangeoire, abreuvoir, pancarte au sol ; plus de dalle de béton (`AjusterSocle`).
  L'œuf pondu par terre et le coffre accroché à la clôture d'un pâturage se posent sur le sol sous eux.
- Console : « Ranch : relief : pâturage « … » calé sur le sol : sol de a à b m (écart), base, N morceaux ».

## Paturage

- **Zone** : rectangle `taille` (X, Z) centré sur l'objet. `Contient(position, marge)`, statique
  `Paturage.Contenant(position)`, `PointAleatoire()` (à `marge` de la clôture). Liste statique `Tous`.
- **Capacité** : `niveau` → `CapaciteBetes` = `ReglagesRanch.Niveau(niveau).maxBetes`. `Occupants` (les bêtes
  appellent `Arrivee`/`Depart` ; une bête menée ou en route compte encore pour son pâturage), `Plein`.
- **Herbe** : une réserve commune `Herbe` (0 à `herbeMax`). Chaque image :
  − Occupants × `ConsommationHerbeParBeteParMinute` × minutes, et + `RepousseHerbeParMinute` s'il n'y a pas de bêtes
  (ou toujours, si `repousseSeulementSansBetes` est décoché). Plus il y a de bêtes, plus elle s'épuise vite : il faut
  alterner. Le sol se colore : vert au-dessus de 50 %, abîmé entre 15 et 50 %, terre nue en dessous (sa copie du matériau, `sol.material`, est détruite avec le pâturage). `RestaurerHerbe`.
  `Brouter()` (2026-10-28) : une bête qui n'habite pas le pâturage (un cheval qui broute) use l'herbe cette image comme un occupant de plus.
  Avec le composant `HerbePaturage` (prototype, `Fumier.md`) : de vrais brins, broutés et repoussés par endroits ; `Herbe` reste le total.
- **Horloge** : `temps` (Temps) → `DeltaMinutes`, lu par l'herbe et par les bœufs qui y vivent. Sans horloge : erreur,
  tout reste figé.
- **Abreuvoirs** : `Abreuvoir` = celui d'origine (lien) ; `Abreuvoirs` = tous ceux dont la position est dans la zone
  (y compris ceux posés par le joueur) ; `AbreuvoirPour(position)` = le plus proche qui a de l'eau, sinon le plus
  proche ; `EauDisponible` ; événement `EauVersee`, déclenché par `SignalerEau()` (appelé par `Abreuvoir.Ajouter` et
  par les employés).
- **Râteliers** : `Ratelier` (d'origine), `Rateliers` (liste ; `AjouterRatelier`), `RatelierPour(position)`,
  `FoinDisponible`, événement `FoinDepose` (relayé depuis chaque râtelier).
- **Barrières** : toutes les `Barriere` enfants. `BarriereOuverte()` (une ouverte au hasard, ou null),
  `BarriereDeLaPorte` (la plus proche de `porte` ; null sans `porte`), `DevantLaBarriere(b, recul)`, `DerriereLaBarriere(b, recul)`.
- **Chemins** (pour la conduite du tutoriel) : `porte` (Transform, Z local vers l'intérieur). `CheminVers(autre)` : devant notre
  porte → notre porte → leur porte → devant, dedans → un point au hasard (suppose des pâturages convexes dont les
  portes se font face). `CheminDepuisDehors()` : pour une bête échappée.
- **Noms des bêtes** : `AttribuerNumero()` (statique, remis à 0 à chaque Play), `ReprendreNumeros(n)` après un
  chargement.
- `Achete` / `MarquerAchete()` : un terrain acheté à l'agence (sauvé par son niveau ; rangé au stock du PC, il
  redevient un terrain à installer). `NomAffiche` (ordres au chien, pancarte), `Niveau`, `Taille`, `NourritureHerbe`.

## Niveaux et prix (validés par Benjamin le 2026-11-25)

| Niveau | Taille | Bêtes | Prix | Par place |
|---|---|---|---|---|
| 1 | 12 × 10 m | 3 | 300 $ | 100 $ |
| 2 | 20 × 16 m | 8 | 1 200 $ | 150 $ |
| 3 | 26 × 20 m | 12 | 2 000 $ | 167 $ |
| 4 | 32 × 24 m | 18 | 2 600 $ | 144 $ |

- Le **18 × 14 m** (ancien niveau 2, 6 bêtes) est **supprimé** : trop proche du 20 × 16 m. Les niveaux d'au-dessus descendent d'un cran. Migration
  « Pâturages : supprimer le 18 × 14 m et mettre les nouveaux prix » (`SupprimerPaturage18x14.cs`, copies dans `Sauvegardes/Paturage-18x14/`) : à lancer
  une fois ; **jouée le 2026-11-25**. Les pâturages de départ de 18 × 14 m du Niveau 1 restent.
- D'où viennent les prix : l'onglet Cibles du tableau « equilibrage_ranch » (30 $ par minute avec 6 poules), arrondis : 10, 40, 67 et 87 min d'œufs.
  Ce calcul ne compte pas les vaches (3 vaches au boucher : environ 60 $ par minute de plus). Le vrai frein est le prix des bêtes.
- Tableau Google mis à jour le 2026-11-25. **À trancher** : sa vérification « les grands pâturages coûtent moins cher par place » n'est plus respectée
  (100 / 150 / 167 / 144 $).
- Écarts à trancher entre le tableau et le jeu : taureau 1 200 dans le tableau, 1 100 dans le jeu (2026-12-28) ; élevage 25 min contre 5 min.
## Barriere

- Un battant qui pivote sur ses gonds (l'objet lui-même) et s'étend vers son -Z local sur `largeur`. [E] ouvre ou
  ferme (toujours permis). `ouverteAuDepart`, `angleOuverture` (180 : plaqué contre la clôture).
- `Ouvrir()` / `Fermer()` (chien, employés, tutoriel), `Ouverte`, `Milieu`, `VersLExterieur(pointDansLEnclos)`.
- Fermée, le battant bloque ; ouverte, les bêtes (et les poules) peuvent s'échapper par là.
- Même script pour les poulaillers (prefab `Poulailler/BarrierePoulailler`) et la clôture de la ferme de Stanley.
  Liste statique `Toutes`.

## Pancarte

- Accrochée à la clôture d'un pâturage (`paturage`) ou au grillage d'un poulailler (`poulailler`).
- [E] « Prendre la pancarte (2 / 3 bêtes) » : `mains.Pancarte = this`, le panneau accroché se cache, `FichePancarte`
  (voir `UI.md`) s'affiche devant le joueur, qui ne peut plus marcher ; [E] ou Échap `Remettre()`. **La lecture est la même pour toutes les pancartes** (caméra en plongée, interface cachée,
  planche qui flotte) : voir `Pancartes.md`.
- Le lien `fiche` est posé par `LierPancartes()` du générateur ; sinon la pancarte la trouve au lancement.

## Ratelier

- Un `Lot` (une seule nourriture à la fois). `amelioration` : 0 = petit (`contenancePetit` 80, offert), 1 = grand
  (`contenanceGrand` 160 ; acheté au magasin de matériel, installé par PoseObjets → `Ameliorer()`).
  `CapacitePlace`, `DebitEntree` (`tempsRemplissage`, pour la remorque du quad), `RestaurerAmelioration`.
- [E] avec la brouette pleine : la vide d'un coup (même nourriture, s'il y a la place).
- `Deposer(nourriture, quantite, age)` : brins de foin, événement `FoinDepose` ; retourne ce qui est entré.
- Places des bêtes : une rangée le long de `longueur`, côté +Z local à `distanceBete`, les rangées suivantes derrière
  (`PlacePour`, `AuBord`, `Liberer`).
- Le lot vieillit ; le foin visible (`niveauFoin`) s'étire et prend la teinte de sa qualité.
- **Debug (2026-10-28)** : rubrique « Debug » : `debugPleinAuLancement` (coché : plein au `Start`) et `debugNourriture` (sinon la nourriture
  déjà dedans, sinon, dans l'éditeur, du foin moyen `Nourritures/FoinMoyen`). Menu ⋮ du composant → « Debug : remplir le râtelier » : en Play,
  remplit tout de suite jusqu'à `CapacitePlace` ; hors Play, coche « plein au lancement » (le contenu n'existe qu'en jeu). Banc `ChevalBoxMange`.

## Où c'est construit

`ConstructeurScene` : `ConstruirePaturage` / `ConstruireModelePaturage` (clôture, barrières sur les ouvertures,
pancarte, abreuvoir, râtelier, coffre). Terrains achetables : `ConstructeurTerrains` (TerrainNiveau1…4, un par niveau
des réglages). Migrations : `AjoutBarrieresPaturages`, `AjoutCoffresPaturages`, `AjoutPancartesPaturages`.

## Barrière coulissante (2026-10-21)

`Barriere` s'ouvre maintenant en **coulissant** (`coulissante`, coché par défaut) : le battant se décale d'abord de `decalageLateral` (0,35 m) vers l'extérieur du pâturage, puis glisse le long de la clôture vers les gonds sur toute la `largeur` (`dureeOuverture` 1,4 s) ; à la fermeture, il fait le chemin inverse. Rien ne balaye le passage, donc le joueur n'est plus poussé. Décoché : l'ancienne ouverture qui pivote (`angleOuverture`). S'applique aux barrières de pâturage et de poulailler (même script).

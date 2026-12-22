# Le grand abattoir

Relu le 2026-12-22 (pour quel commerçant est le lot : codé, à essayer ; la chaîne à la main essayée en jeu avec la première bête de Sam : « franchement, là c'est pas mal » ; les deux mains et le
transpalette essayés : « c'est nickel » ; le transpalette de Sam et l'essai « directement chez Sam » : « ça fonctionne bien »). PROTOTYPE, dans la scène d'essai de la négociation : Sam Miller, et le supermarché (2026-12-21, codé, pas vu en jeu : enclos de 26 × 12 m pour 36 bêtes, tournée à l'est avec demi-tour, son transpalette, un rayon de 20 places partagé avec les Hill, qui le livrent aussi). Rien n'est sauvé
(comme la négociation).

Benjamin (2026-12-21) : « pour négocier on va voir les commerçants, et le point de livraison se fait à l'abattoir, ensuite l'abattoir livre aux
commerçants ». Décisions : `GameDesign.md` § 8. La négociation, les prix et le poids minimum ne changent pas : `NegociationBoucherie.md`.

## Ce qui se passe

1. **Le joueur** négocie chez Sam, puis amène les bêtes dans l'enclos de l'abattoir (même quai, même déchargement qu'avant).
2. **L'employé de la barrière** attend que le compte y soit et que plus aucune bête n'arrive, referme, puis les fait entrer (`ArriereBoutique`).
3. **L'argent** : dès que l'abattoir a pris les bêtes, Sam peut payer le joueur, sans attendre le camion. L'abattoir ne paye jamais.
4. **Les deux livreurs** portent les caisses (à deux mains) de la chambre froide au camion, traversent la ville, les posent devant chez Sam, et rentrent. Une
   tournée à la fois ; les suivantes attendent leur tour.
5. **Sam** ramasse les caisses, les range dans sa réserve (bleues et rouges séparées), puis ouvre celles qu'il lui faut pour garnir sa vitrine : 1 caisse = 4
   barquettes (`NegociationBoucherie.md` « La vitrine » ; 2026-12-21, à essayer).

- **À partir de 3 caisses : une palette** (essayé, « c'est super, c'est nickel » ; puis 2026-12-21 : « que chaque commerçant ait son transpalette… une fois
  qu'ils ont déposé, ils le récupèrent et ils partent »). Le chauffeur pousse la palette jusqu'au camion, un plateau (le hayon) la monte. Chez Sam il la
  pose devant la porte, sort ses fourches et repart : **il n'attend personne**. Sam va chercher **son** transpalette (rangé à gauche en entrant), rentre la
  palette d'un coup, la pose au fond à droite et prend ses caisses dessus, deux par deux.
- **La palette vide** (proposition de Claude, à valider : « je sais pas ce qu'on peut faire de la palette ») : Sam la sort contre sa façade ; à la livraison
  d'après, l'aide la remet dans le camion.
- Il reste des caisses sur sa palette quand la suivante arrive : il les passe dans sa petite réserve, sort la vide, puis rentre la nouvelle.
- Sa palette encore dehors : la tournée suivante attend à l'abattoir.
- **Les Hill** livrent au même enclos, 4 bêtes (2026-12-21, Benjamin : oui), donc 2 caisses ; leurs caisses sont rouges, celles du joueur bleues. Une bête volée au joueur y arrive aussi : Sam prévient au téléphone.
- **Le joueur et les Hill en même temps** (vérifié dans le code le 2026-12-21, pas en jeu) : s'il décharge, ils se garent sur le bas-côté de la rue, hors de la chaussée ; s'ils sont au quai, il attend derrière eux ; chaque lot de bêtes est compté à part.
- **Le joueur bloque le camion** : l'aide descend le lui dire (`Agacement.md`).
- **La première bête de Sam** (500 kg, son problème) : l'abattoir la prend, le camion en livre une caisse, Sam la goûte, puis il accepte de négocier.

## Pour qui est le lot (2026-12-22, codé, à essayer)

- **Décidé** (Benjamin) : deux commerçants attendent, « il faudrait qu'on choisisse à qui on les livre » ; les bêtes en trop ou trop légères « ne rentrent pas dans l'enclos et la personne,
  elle le dit » ; « s'il y a un seul commerçant qui attend… il part tout seul ».
- **Chaque bête est à UN commerçant** (`Bovin.Pour`, sauvé dans `BeteSauvee.pour`) et ne compte que pour lui. Donnée par `AbattoirCentral.Attribuer` (`AbattoirAccueil.cs`), jugée par
  `NegociationCommercant.Juge` (`LotCommercant.cs`) : poids, vache ou taureau, compte déjà plein.
- **Au bouton de la remorque** : à deux, une ligne « Faire descendre pour … » par commerçant ; pour une seule bête, une ligne par commerçant qui la prendrait. Un seul attend : « Faire descendre
  toutes les bêtes », comme avant. À pied, le même choix en visant l'enclos.
- **Celles qui ne vont pas** restent dans la remorque ; si elles barrent le passage, elles sortent, attendent à côté, puis remontent. Choisie seule au bouton, elle descend et suit le joueur.
- **L'employé** vient le dire, une phrase par raison (trop légère, pas ce qui est commandé, en trop, personne n'attend) : dialogue « L'abattoir refuse des bêtes » (Ranch > Dialogues, Systèmes),
  créé s'il manque puis à Benjamin. Rien n'est dit si l'autre commerçant attend la bête. Une bête lâchée dans l'enclos sans choix (choix de Claude) : au plus pressé qui la prend.
- Essai : « Tester étape par étape », cinq cas.

## Scripts

| Script | Rôle |
|---|---|
| `Commerces/AbattoirCentral` | reçoit, découpe, envoie le camion ; `clients` : le commerçant, l'aller, le retour, l'endroit où poser ses caisses ; `Pour(commercant)` |
| `Commerces/PileCaisses` | une pile de caisses (poser, prendre, tenir) : chambre froide, camion, devant chez Sam, réserve |
| `Commerces/Transpalette` | poussé par celui qui tient la poignée ; `Lever`, `Deposer` une palette (prefab `Transpalette`, sans collider : on passe à travers) |
| `Commerces/Palette` | la palette et ses caisses (prefab `PaletteCaisses`) ; posée, on la contourne |
| `Economie/DeuxMainsPnj` | un PNJ tient une caisse ou une poignée à deux mains ; tout gros objet : `MainPnj.TenirADeuxMains` |
| `Vehicules/CamionViande` | le camion : deux battants, le hayon (`Embarquer`, `Debarquer`), deux places assises, sa pile (prefab `CamionAbattoir`, blockout) |
| `Vehicules/AssisePnj` | asseoir un PNJ dans un véhicule (partagé avec les hommes des Hill) |
| `Commerces/VitrineBoucherie` | `Recevoir(Arrivage)` : Sam ramasse, range, remplit |

**Trajets** (« des détours trop énormes ») : le camion fait demi-tour juste après chez Sam (114 m au lieu de 193) ; l'employé de la barrière est du côté du
portillon (19 m au lieu de 31). `MainPnj.Aller` écrit « DÉTOUR de … » dans le journal, avec ses points, quand un chemin fait 1,4 fois la ligne droite.

**Coincé, il recule** (2026-12-21, « il était bloqué, il ne retournait plus à l'abattoir » : codé, à essayer) : `PiloteTrajet.Manoeuvre`. Un mur
devant plus d'1 s, ou perdu sans trouver de manœuvre (2026-12-22, `Vehicules.md` « Jamais en rond ») : il recule de 6 m en braquant et reprend sa route.
Au bout de 2 min sans arriver : remis à sa place, seulement si le joueur ne regarde pas. Sa position s'écrit dans le journal toutes les 2 s.
Les clients de Sam arrivent par l'est (12 ; 17,4) : à l'ouest, ils étaient dans son demi-tour.

Le camion roule avec `PiloteTrajet` : il freine devant quelqu'un et contourne un obstacle fixe. Un commerçant absent de `clients` garde son enclos
(le supermarché). Le joueur ne peut pas conduire le camion (`HorsService`).

## Réglages (objet « Grand abattoir » de la scène)

`betesParCaisse` (2 bêtes pour une caisse), `caissesMax` (18 dans la scène), `caissesTranspalette` (3), `secondesDecoupe` (4 s après la dernière bête entrée), `vitesseCamion` (8 m/s).

## Essayer

« Ranch > Outils et debug » > **Livrer à l'abattoir** : le nombre de caisses (0 : le vrai compte) (réglé à 8 par défaut : mettre « Vrai compte » pour juger une vraie commande), puis un bouton par essai : une commande de Sam ; la première fois au supermarché, une commande du supermarché, seulement le camion au supermarché ; 4 bêtes pour Sam, sa première bête, le camion déjà garé chez Sam, seulement le camion ; les Hill (seuls, en même temps que moi, quai bloqué) ; et l'état de
chacun en direct ; en jeu : sa fidélité (tes places), « Les clients ont acheté 4 barquettes ». Journal : `Logs/Tests/negociation_boucherie.txt`, lignes « ABATTOIR ». Générateurs : `SceneEssaiAbattoir.cs`, `ConstructeurCamionViande.cs`.

## Pas fait

- L'employé du joueur qui livre tout seul : décidé, après l'essai de ce qui précède.
- Personne au comptoir de l'abattoir. 

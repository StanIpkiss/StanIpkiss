# Le grand abattoir

Relu le 2026-12-30 (bêtes de race, prototype) ; 2026-12-29 (dans la carte principale, sans commerçant) ; 2026-12-23 (l'employé compte, le parc d'attente : VALIDÉS en jeu) ; 2026-12-22 (la chaîne à la main essayée en jeu avec la première bête de Sam : « franchement, là c'est pas mal » ; les deux mains et le
transpalette essayés : « c'est nickel » ; le transpalette de Sam et l'essai « directement chez Sam » : « ça fonctionne bien »). PROTOTYPE, dans la scène d'essai de la négociation : Sam Miller, et le supermarché (2026-12-21, codé, pas vu en jeu : enclos de 26 × 12 m pour 36 bêtes, tournée à l'est avec demi-tour, son transpalette, un rayon de 20 places partagé avec les Hill, qui le livrent aussi). Rien n'est sauvé
(comme la négociation).

Benjamin (2026-12-21) : « pour négocier on va voir les commerçants, et le point de livraison se fait à l'abattoir, ensuite l'abattoir livre aux
commerçants ». Décisions : `GameDesign.md` § 8. La négociation, les prix et le poids minimum ne changent pas : `NegociationBoucherie.md`.

## Dans la carte principale (2026-12-29 ; l'enclos et le quai essayés : « c'est nickel » ; sa nouvelle place, pas encore vue)

- **Décidé** (Benjamin) : « ajoute l'abattoir comme on avait fait dans les tests », « qu'on peut reculer et tout », là « où il y a les deux » ; « mets juste l'abattoir ».
- **Sa place** (Benjamin, 2026-12-29) : « l'abattoir là-bas, à l'ancienne place du père », pour qu'il y ait plusieurs routes (« il n'y a qu'une seule route »).
- Par la route, depuis le ranch : 1 247 m (902 m à la place d'avant, au sud de la ville). L'autre chemin, par le pont du désert : 1 474 m.
- **On entre dans le bâtiment** (2026-12-29) : « on peut pas rentrer dans le truc », « comme le prototype ». Refusé : le hangar fermé.
- Le même quai, le même enclos (26 × 12 m, 36 bêtes), le même employé, le local de 16 × 12 m du prototype (en tôle) ; sa chambre froide est vide ici.
- **L'abattoir paye lui-même** (choix de Claude, à valider) : ici, il n'y a pas de Sam derrière. Prix au poids déjà réglés, 350 kg au moins, veau à prix fixe.
- L'employé vient dire « J'ai 4 bêtes. Ça te fait … $. », l'argent tombe, puis il les fait entrer derrière le bâtiment. Les trop légères restent dans la remorque.
- Parti avant d'être payé : les bêtes attendent dans l'enclos, encore au joueur (donc sauvées) ; il est payé à son retour.
- Une mission de bêtes de l'abattoir se remplit toute seule, à son prix. Celles du boucher ne sont plus proposées (il n'est plus là).
- **Bêtes de race** (prototype du 2026-12-30) : adultes et en bonne santé, sans poids minimum ; une croisée vaut plus. Voir `Croisement.md`.
- Ni camion ni livreurs : ils ne servent qu'aux commerçants, qui ne sont pas dans la carte.
- Code : `AbattoirDirect.cs` (sert seulement si `clients` est vide et `acheteur` réglé). Pose : `Editor/Carte/AbattoirCarte.cs`, bilan `Logs/Tests/abattoir_carte.txt`.
- Essai : « TOUT LANCER : livrer à l'abattoir », du ranch, remorque pleine ; route, manœuvre et paie chronométrées dans `Logs/Tests/livraison_abattoir.txt`.

## Ce qui se passe (la scène d'essai, avec les commerçants)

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

## Pour qui est le lot : l'employé compte (refait et VALIDÉ EN JEU le 2026-12-23 : « on peut le valider, c'est nickel », puis « on va rester comme ça, ça suffit largement pour le proto »)

- **Décidé** (Benjamin, 2026-12-23, sur la proposition « c'est l'employé qui sait ») : « ok, il faudrait qu'il ait une petite pancarte dans la main, c'est fictif, on s'en fiche qu'il n'y a rien d'écrit » ;
  « et il compte tout ». Remplace le choix du 2026-12-22 (« qu'on choisisse à qui on les livre »).
- **Son chemin (Benjamin, 2026-12-23)** : la planchette, « j'aime bien » ; le bilan, « c'est très bien » ; mais « je suis encore perplexe, je trouve pas la livraison intuitive ». Après les cas où on se trompe : **une seule option à l'abattoir**, « Faire descendre toutes les bêtes », « et après, c'est le jeu qui dit » (codé). Celles qui ne vont pas restent dans la remorque : « j'aime bien le concept ».
- **La rampe et le bouton : au joueur** (sa question : « le joueur, ou l'employé ? » ; conseil de Claude, validé avec le reste).
- **Refusé ou retiré** : la question « C'est pour qui ? » (« il me valide tout, ça a aucun sens »), l'employé sur la remorque, le choix au bouton de la remorque, le bouton du quai, un clignotant.
1. **Descendre** : la porte, le bouton rouge de la remorque (le seul), « Faire descendre toutes les bêtes », la seule ligne ici (ailleurs : chaque bête aussi). À pied : [E] sur l'enclos.
2. **Il répartit** (`AbattoirCentral.Repartir`) : chaque bête à UN commerçant (`Bovin.Pour`, sauvé dans `BeteSauvee.pour`), le plus pressé d'abord, jugée par `NegociationCommercant.Juge`
   (`LotCommercant.cs`). Celles que personne ne prendrait restent dans la remorque. Si elles barrent le passage : **le petit parc d'attente** (Benjamin, 2026-12-23 : « dans l'enclos, il faudrait créer un petit espace pour
   ajouter les bêtes qui vont pas, et après elles reviennent dans la remorque » ; avant, elles attendaient dehors et couraient dans les barrières) : `ParcAttente`, contre la clôture du
   fond, créé au lancement. **9 places (3 rangées de 3) suffisent à toutes les remorques** : au pire, 2 gêneuses avec 4 places, 6 avec 8, 9 avec le camion de 12. **Toutes les files en même temps** (Benjamin, 2026-12-23,
   après une première version file par file, 1 min 20 pour 4 bêtes : « c'est un peu lent, il faut que les bêtes descendent en même temps ») ; réglages sur la remorque : `allureAbattoir` (1,6), `decalageAbattoir` (0,6 s). Essayé, 16 s pour 4 bêtes : « c'est rapide, sinon c'est pas mal », mais « ça a pas de sens que les bêtes, elles rentrent et elles
   ressortent direct, il faudrait calmer le jeu » : elles attendent que les bonnes soient à leur place, puis `pauseParc` (2,5 s), et reviennent au pas : « c'est beaucoup mieux, on va rester sur ça » (VALIDÉ). En attendant, elles font quelques pas dans le parc
   (« elles restent fixes, faut que ça apparaisse un peu naturel » : `Bovin.Patienter`).
   La porte de la remorque ne se ferme pas tant qu'elles ne sont pas remontées.
3. **Il compte** depuis la barrière, à sa place d'avant, du côté du bouton de la remorque, passé à gauche le 2026-12-23 (« mets l'employé là où il était avant et le bouton à gauche de la remorque » ; le bouton : VALIDÉ, « exactement le bon bouton ») : un trait sur sa planchette quand la bête PASSE la barrière (« il les note quand elles sont au milieu de l'enclos… ça va pas du tout ») (« pour le coup de trait, c'est nickel » : VALIDÉ). Ses yeux suivent la prochaine bête à compter, puis sa feuille le temps du trait, jamais le joueur
   (« qu'il se concentre sur les bêtes », `RegardConversation.Fixer`) (`PlanchettePnj`, main gauche ; trois pavés provisoires, le vrai modèle plus tard).
   **On ne peut pas lui parler pendant qu'il compte** (Benjamin, 2026-12-23 : « sinon ça paraît bizarre » ; `DialoguePnj.Occupe`) : de la première bête qui descend jusqu'à son bilan.
4. **Validé tout de suite** : la mission se coche en vert, puis « Retourner voir … » (`ValiderLesComptes`).
5. **Le bilan**, dès que la dernière a passé la barrière : il vient dire « J'ai 2 bêtes pour Sam Miller et 2 bêtes pour le gérant du supermarché. Va te faire payer. », ce qui manque, puis l'avertissement (Benjamin, 2026-12-23 : « on comprend pas trop… il faudrait dire à la fin : fais attention, t'avais des bêtes qui n'étaient pas comprises dans la commande ») : « Fais attention, tu avais 2 bêtes qui
   n'étaient pas dans la commande. Elles sont trop légères, tu les gardes. » (`Avertissement`, dit par le dialogue du bilan ; « L'abattoir refuse des bêtes » ne sert plus que si personne n'a rien commandé) (dialogues « L'abattoir : le
   bilan de l'employé » et « L'abattoir refuse des bêtes », créés s'ils manquent, puis à Benjamin). Jamais sur la remorque ni la rampe (`Remorque.SousLesPieds`) : le joueur
   resté dessus, il lui parle d'à côté (`Remorque.ACote`) ; avant, il attendait et ne disait rien (« je n'ai eu aucune discussion »). Joueur à plus de 40 m : il laisse tomber. Le bilan pas encore dit n'est pas sauvé (les missions, si). Puis il fait entrer les lots, l'un après l'autre.
- **La mission dit pour qui** : « 0/2 bêtes pour Sam Miller » ; le lieu est sur la boussole et dans le détail au téléphone.
- Essais supprimés une fois validé (2026-12-23).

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

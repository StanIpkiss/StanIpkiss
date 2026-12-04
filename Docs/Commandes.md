# Les commandes d'œufs

Relu le 2026-12-04 (les étoiles classent les missions ; plus de 1★ dès 40 de renommée ; le bureau du comté et les permis de vente : codés, pas encore essayés en jeu). Le reste : codé, essayé par Benjamin.

Code : `Scripts/Economie/CommandesOeufs.cs` (le système), `PointLivraison.cs` (la caisse), `BureauDuComte.cs` et `MenuBureauComte.cs`
(les permis de vente), `Editor/Pnj/EmployeComte.cs` (l'employée du comté), l'appli « Commandes » dans
`Scripts/UI/EcranTelephone.cs`. Réglages : `ReglagesRanch` > « Commandes d'œufs ». Conception validée : `BoucleClans.md`, « La vente des œufs ».

## Ce que Benjamin a validé (2026-12-03)

« Pour l'instant, vendre, c'est chiant ; il faut du jeu. » → **les COMMANDES** : la ville commande des œufs, le joueur choisit lesquelles
accepter et livre lui-même ; la **progression passe par les livraisons et la RENOMMÉE** (réussie : +, ratée : −) ; il ne perd pas le
client, mais ses avantages, qu'il rattrape ; chaque client a une **confiance de 1 à 3 étoiles** (3 : son meilleur prix, ses grosses
commandes). Le joueur a toujours un véhicule, même au début (un véhicule « pas ouf »).

**Direction validée en jeu (2026-12-03, Benjamin : « j'aime beaucoup l'idée, on peut se diriger vers ça ; l'idée de livraison de ses
marchandises, j'aime beaucoup ») : vendre = LIVRER SES MARCHANDISES.** Pas encore d'équilibre (délais, prix, quantités) : à régler.

**Les commandes gardées : validées en jeu (2026-12-03, « c'est pas mal, on peut le garder ; on tient un truc »).**

## Validé le 2026-12-04 (la progression de la vente)

- **Renommée : +3 par commande réussie, −2 par commande ratée** (« je préfère l'inverse »).
- **REMPLACÉ le même jour par les étoiles des missions (voir plus bas)** — Deux sortes de commandes (« toujours des missions faciles à livrer, peu de marchandises, un délai raisonnable, mais on gagne peu ;
  des missions avec un peu plus de marchandises, un délai un peu plus court, et on gagne bien ») : **facile** (sa quantité, son délai ×
  `facileDelai` 1,3, son prix × `facilePrix` 0,85) et **exigeante** (quantité × `exigeanteQuantite` 2, arrondie par panier de 6, délai ×
  `exigeanteDelai` 0,6, prix × `exigeantePrix` 1,35) ; **il y a toujours une facile qui attend** (tant qu'aucune n'attend, l'offre
  suivante est facile ; sinon `chanceCommandeExigeante` 50 %). Dans l'appli, une exigeante a une bande orangée à gauche de sa carte.
  (Chiffres fictifs.)

- **LES ÉTOILES CLASSENT LES MISSIONS** (Benjamin, après essai : « les missions 3 étoiles où il y a de l'argent++ sont faciles,
  parfois proches » ; « les étoiles catégorisent les missions, code en fonction de ça ») : **1★ facile, 3★ dure ; ce qui paie, c'est
  ce qui rend dur** (loin, peu de temps, beaucoup d'œufs, les Hill). Les étoiles ne sont plus la confiance d'un client. Codé, pas
  encore essayé ; détail dans « Comment ça marche ».
- **Les 4 paliers de renommée validés** (« oui, j'aime bien ») : Inconnu (0-9 : la voisine, l'épicerie) ; Un nom (10-24 : le Diner t'écrit,
  un nouveau contact) ; Quelqu'un (25-39 : le motel, le fast-food ; les commandes gardées commencent) ; Une figure (40+ : un contrat de la
  semaine, un gros client, une grosse commande chaque semaine à jour fixe). Chaque passage de palier se remarque (la barre de renommée,
  le client qui écrit, son icône dans l'appli).
- **Validé : la renommée ne suffit pas** : à un moment, pour débloquer un palier, il faut **un PERMIS ET la bonne renommée** ; le
  permis s'obtient **« au bureau du comté »** (codé le 2026-12-04, voir « Les permis de vente » ; pas encore essayé).

## À FAIRE à la prochaine session (Benjamin, 2026-12-03)

1. **La progression de la vente** : se mettre d'accord sur la progression avec plusieurs clients ; **sentir qu'on gagne de la
   renommée** en livrant.
2. **Le clan qui ne se laisse pas faire** : les Hill réagissent à ta montée.
3. **Un enjeu à la livraison gardée** : « c'est trop facile : je cours, je dépose les œufs et je me casse ; il faut sentir qu'on se fait
   pourchasser, que c'est un peu compliqué ; pas trop dur, mais un petit enjeu ».
Puis l'équilibre (délais, prix, quantités), d'après le journal.

## Comment ça marche

- **Les clients** (`clientsOeufs`, chiffres fictifs) : Mme Parker (la maison du quartier la plus proche du ranch, `@voisine`),
  l'épicerie (`BatimentGeneralStore`), dès 0 de renommée ; le Stockman Diner (`BatimentDiner`) dès 10 ; le motel (`Motel`) et le
  fast-food (`FastFood`) dès 25 ; la coopérative dès 40. **Depuis le 2026-12-04** (Benjamin : « diversifie les endroits, ce sont les
  mêmes ; le quartier résidentiel… ») : **les habitants** (`@quartier` : chaque maison du quartier résidentiel sauf celle de la voisine
  est un client, une famille par maison, « Famille Johnson »… par le numéro de la maison ; sa distance le met dans sa tranche
  d'étoiles), la boulangerie (`BAKERY`, 0), le café (`CAFE`, 5), la supérette (`GROCERY`), la pizzeria (`PIZZA`) et le saloon
  (`SALOON`, 10), le Mint Bar (`MINT BAR`, 15), le Grand Hotel (`GRAND HOTEL`, 25, permis de vente alimentaire). Chacun : ses quantités dans une mission à 1/2/3 étoiles, son prix de base de
  l'œuf, le permis qu'il demande. Le lieu : un objet de la carte dont le nom contient `lieu` (le moins profond : le bâtiment),
  livré sur le trottoir devant (`PatrouilleClan.Trottoir`) ; la voisine : devant sa porte (`QuartierResidentiel.DevantPorte`).
  Reed Feed rachète toujours les œufs à 5 $, sans commande.
- **Les étoiles d'une mission** (2026-12-04 ; chaque réglage est un tableau 1★ / 2★ / 3★, chiffres fictifs) :
  - **assez connu, plus de 1★** (même jour, Benjamin : « quand le joueur arrive à x renommée, il n'a que les missions niveau 2 et
    3 ») : dès `renommeeSans1Etoile` (40, le palier « Quelqu'un »), plus d'offre 1★ ; celle qui attendait s'en va (journal), une 1★
    déjà acceptée se livre. [F8] > Commandes le dit. Rien à sauver : ça se lit sur la renommée.
  - **une offre de chaque niveau** (même jour, Benjamin : « ça manque de missions » ; « le mieux, c'est d'ajouter chaque niveau de
    mission : une mission niveau 1, 2 et 3 » ; « si je n'ai pas beaucoup d'œufs, je peux prendre celle qui est à côté ») : de 7 h à
    18 h, il y a toujours une offre 1★, une 2★ et une 3★ qui attendent, chacune d'un client de sa tranche ; le joueur choisit. Une
    offre acceptée, refusée ou partie : la suivante de ce niveau arrive `heuresEntreCommandes` (1 h du jeu, 37,5 s) plus tard. Aucun
    client libre dans la tranche (renommée, permis, déjà une commande) : pas d'offre de ce niveau (il réessaie toutes les demi-heures).
    Au premier tour, le journal écrit chaque client, sa distance et ses étoiles ;
  - **le client** : chaque client a la **tranche de distance** de ses missions (`distanceMinParEtoiles`, du centre du ranch à vol
    d'oiseau : moins de 250 m → 1★, de 250 à 500 m → 2★, plus de 500 m → 3★) : **un proche ne donne que des 1★, un loin que des 3★**
    (même jour, Benjamin : « pourquoi une mission 1★ est à plus de 400 m ? » : l'épicerie, à 429 m, donnait une 1★) ; aucun client libre
    dans la tranche : pas d'offre de ce niveau ;
  - **les œufs** : `quantiteParEtoiles` du client ;
  - **le délai, tiré du vrai trajet** : `heuresPreparationParEtoiles` (2 / 1,5 / 1 h) + un aller × `margeTrajetParEtoiles` (4 / 2,5 /
    1,6) ; l'aller = distance × `detourRoute` (1,4) à `vitesseTrajetKmh` (40), converti en heures du jeu (`minutesParJour`) ;
  - **le prix de l'œuf** : prix de base du client × `prixParEtoiles` (0,75 / 1 / 1,35) × (1 + `bonusPrixParKm` 0,3 × km) × (gardée :
    1 + `bonusPrixGardee` 0,25) ;
  - **gardée par les Hill** : `chanceGardeeParEtoiles` (0 / 25 / 60 %).
  - Sur la carte du téléphone : les étoiles de la mission et « Livrer en 3,5 h · répondre avant 10:00 ». **Rien ne dit qu'elle est
    gardée** (2026-12-04, Benjamin : « je ne veux pas que le joueur soit notifié des Hill dans les missions » : l'icône des Hill est
    retirée, et l'entrée arrière existe pour toutes les commandes) ; seul son prix, un peu plus haut, le trahit.
- **Les offres** : de `heuresCommandes` (7 h-18 h), une de chaque niveau (voir « Les étoiles d'une mission ») : un client sans
  commande, qui a la renommée (et le permis) qu'il faut et dont le lieu existe, en propose une ; le
  téléphone **sonne** (deux bips, l'icône qui bat, une pastille sur l'appli « Commandes ») ; pas acceptée en `heuresPourAccepter` (3 h) :
  elle s'en va.
- **L'appli « Commandes »** (4e icône de l'accueil : un œuf dans une caisse) : une carte par offre ou commande : le client et les
  étoiles de la mission, « 12 œufs · 7,5 $ l'œuf · 90 $ », « Livrer en 3,5 h · répondre avant 14:00 » (offre) ou « Livré 6/12 · avant 16:00 » (acceptée, en vert) ;
  « Accepter » (vert) / « Refuser ». Les commandes acceptées d'abord (cartes plus petites), puis les offres de 1★ à 3★ ; plus de
  trois cartes : la page défile à la molette.
- **Acceptée** : un objectif « Livrer 12 œufs : L'épicerie, avant 16:00 » (tâche suivie, marquée sur la boussole) et **une caisse de
  livraison** posée devant chez le client (blocs de bois et paille ; le vrai modèle viendra). [E] sur la caisse avec des œufs dans ses
  paniers (le panier en main d'abord) : ils y vont, au plus ce qui reste ; plusieurs fois possible ; l'objectif dit ce qui reste.
- **Complète avant l'heure** : payée (œufs × prix, son de la vente, « + 90 $ : commande livrée (L'épicerie) »), renommée
  +`renommeeCommandeReussie` (3), l'objectif coché. **L'heure passée sans tout** : les œufs livrés
  sont payés, renommée −`renommeeCommandeRatee` (2), l'objectif en rouge (« Commande ratée :
  L'épicerie ») ; le client reste. **Refuser** une offre : rien.
- Les Hill (patrouilles, `BoucleClans.md`) sont déjà sur le chemin : racket, poursuite.
- **Les commandes GARDÉES** (2026-12-03, Benjamin : « sur certaines commandes, des Hill qui attendent, qui nous gênent ; quelque chose
  pour les contourner » ; « on peut tester ») : `chanceGardeeParEtoiles` des offres (0 / 25 / 60 % selon les étoiles) ; rien ne l'annonce (l'icône « H » de
  sa carte retirée le 2026-12-04). Acceptée : `gardesParCommande` (2) Hill (`hommesGardes` : Hoyt, Lyle, Rhett, Zeke,
  Burl, Cash Hill, créés tout seuls) se postent entre la caisse et la rue (`PatrouilleClan.LancerGarde` : ils y restent jusqu'à la fin
  de la commande, puis s'en vont ; racket, poursuite, bagarre comme les autres ; apparus là si le joueur ne regarde pas, sinon 35 m plus
  loin, et ils y marchent). Deux façons de les contourner :
  - **l'entrée arrière** : une 2e caisse derrière le bâtiment (ou la maison), pour **toutes** les commandes depuis le 2026-12-04 ; l'objectif (la boussole) la montre. Trouvée toute seule
    (`EntreeArriere` : du côté opposé à la rue, juste derrière, puis à 35° et 70° ; au sol, dehors, à plus de 8 m de l'entrée, rejointe à
    pied en moins de 160 m), ou un objet nommé **« Livraison arrière »** posé à la main à moins de 35 m du bâtiment ; sinon pas
    d'arrière (seulement l'infiltration). [F8] > Commandes dit, pour chaque client, où est son arrière ou « PAS D'ARRIÈRE » et pourquoi ;
  - **ne pas se faire voir** (toutes les patrouilles à pied et les gardes) : ils ne le repèrent que s'il est à moins de
    `distancePatrouilleVoitOeufs` (9 m) ET vu (rien de solide entre leurs yeux et lui) ; **accroupi**, × `partVueAccroupi` (0,5 : deux
    fois plus près).
  Ou bien il se fait racketter un panier : ensuite, plus aucun Hill ne lui demande rien jusqu'à ce qu'il dorme, il livre devant.
  [F8] > Commandes : « Une offre GARDÉE maintenant ».
- **Les PERMIS DE VENTE et le BUREAU DU COMTÉ** (2026-12-04, `BureauDuComte`) : `permisVente` (chiffres fictifs) : **« Permis de
  vente alimentaire »** (800 $, renommée 20) et **« Licence de grossiste »** (3 000 $, renommée 40). Un client qui a un `permisRequis`
  ne propose rien tant que le joueur n'a pas CE permis, en plus de sa renommée : le motel et le fast-food (25) demandent le permis de
  vente alimentaire ; **la coopérative** (`Cooperative`, 40 ; 36/48/60 œufs, 9,5 $, 16 h), nouveau client, la licence de grossiste.
  - **L'employée du comté, Ruth Calloway** (`PnjEmployeComte`, créée toute seule comme les marchands, jamais retouchée ; apparence à
    retoucher dans le créateur de personnages) : posée au lancement de la carte **devant le bâtiment `lieuBureauComte` (« CITY HALL »)**,
    contre la façade, tournée vers la rue (aucune scène ni prefab de Benjamin touché ; son enseigne dit toujours « CITY HALL »). On lui
    parle ; « Voir les permis » ouvre le **guichet** (`MenuBureauComte`) : chaque permis à son prix ; refusé « Déjà à toi » ou « Il faut
    20 de renommée (tu as 12) » ; payé et délivré sinon. Ses heures d'ouverture : celles des marchands (`HorairesOuverture`).
  - **Le client qui attend un permis l'écrit** : dès que sa renommée est atteinte et que le permis manque, il envoie **une fois** un
    message dans le téléphone (« … il nous faut votre Permis de vente alimentaire, c'est la loi. » / « Ça se demande au bureau du
    comté. ») ; il devient un contact.
  - Sauvé : `Partie.permisVente` (les noms des permis obtenus ; vide pour une ancienne partie) ; les messages, par le téléphone.
  - [F8] > Commandes : « BUREAU DU COMTÉ » (l'employée posée ou pas, et pourquoi), chaque permis (« OBTENU », ou pourquoi pas ;
    « Donner » / « Retirer ») ; chaque client dit son permis « (ok) » ou « (MANQUE) ». Journal : `commandes_oeufs.txt`.
- **Sauvé** : `Partie.commandesOeufs` (offres, commandes et ce qui est livré, leurs étoiles, distance et délai, prochaine offre,
  réussies et ratées ; une commande d'une ancienne partie : 3★ si elle était « exigeante », sinon 1★) ; au chargement, les caisses et les objectifs reviennent.
- **[F8] > Commandes** : la renommée, chaque client (sa distance au ranch, son trajet en heures, « missions 2★ », renommée et permis,
  où il est livré, ou « LIEU INTROUVABLE »), un bouton « Commande » par client, les commandes en cours (étoiles, distance, délai ;
  « Accepter », « Heure passée »), « Une offre maintenant », « Offre 1★ / 2★ / 3★ », « Renommée +10 ».
  **Journal** : `Logs/Tests/commandes_oeufs.txt`.
- Pas encore : des commandes plus grosses qui demandent un véhicule (palier 3), les Hill qui visent tes livraisons, des employés
  livreurs.

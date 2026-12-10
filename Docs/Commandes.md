# Les commandes d'œufs

Relu le 2026-12-10 (un seul permis : le permis de vente alimentaire ouvre aussi les missions de bêtes ; licence de grossiste supprimée) ; 2026-12-08 (la quantité et le prix viennent du palier, `VentesParPalier.md` ; même jour : les missions par palier, un onglet
par palier dans l'appli, chaque palier coché donne ses offres) ; 2026-12-07 (les étoiles ne dépendent plus de la distance : tout client donne tous les niveaux) ; 2026-12-04 (les étoiles classent les missions ; plus de 1★ dès 40 de renommée ; le bureau du comté et les permis de vente : codés, pas encore essayés en jeu). Le reste : codé, essayé par Benjamin.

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

- **Règle des niveaux (2026-12-07, Benjamin)** : plus d'étoiles = plus dur ET mieux payé (quantité et paie totale montent de 1★ à 3★).
- **Le palier du joueur fait la taille et le prix (2026-12-08, `VentesParPalier.md`)** : la quantité d'une mission ne dépend plus du
  client mais du palier de renommée du JOUEUR (Inconnu 6/9/12 … Le boss 36/54/72 œufs) ; le prix de l'œuf est × le palier. (Avant :
  chaque client avait ses quantités, de 6/12/18 à 36/48/60 pour la coopérative : à 40 de renommée on passait de 18 à 42 œufs d'un coup.)
- **Les clients** (`clientsOeufs`, chiffres fictifs) : Mme Parker (la maison du quartier la plus proche du ranch, `@voisine`),
  l'épicerie (`BatimentGeneralStore`), dès 0 de renommée ; le Stockman Diner (`BatimentDiner`) dès 10 ; le motel (`Motel`) et le
  fast-food (`FastFood`) dès 25. **Depuis le 2026-12-04** (Benjamin : « diversifie les endroits, ce sont les
  mêmes ; le quartier résidentiel… ») : **les habitants** (`@quartier` : chaque maison du quartier résidentiel sauf celle de la voisine
  est un client, une famille par maison, « Famille Johnson »… par le numéro de la maison ; sa distance le met dans sa tranche
  d'étoiles), la boulangerie (`BAKERY`, 0), le café (`CAFE`, 5), la supérette (`GROCERY`), la pizzeria (`PIZZA`) et le saloon
  (`SALOON`, 10), le Mint Bar (`MINT BAR`, 15), le Grand Hotel (`GRAND HOTEL`, 25, permis de vente alimentaire). Chacun : son prix de base de
  l'œuf, le permis qu'il demande (plus de quantités à lui : le palier du joueur). Le lieu : un objet de la carte dont le nom contient `lieu` (le moins profond : le bâtiment),
  livré sur le trottoir devant (`PatrouilleClan.Trottoir`) ; la voisine : devant sa porte (`QuartierResidentiel.DevantPorte`).
  Reed Feed rachète les œufs sans commande, `prixOeuf` (5 $) × le palier du joueur.
- **Un nouveau client t'écrit** (2026-12-07, Benjamin : « je ne vois aucune différence entre chaque rang de renommée » ; validé le
  2026-12-04 : « chaque passage de palier se remarque : le client qui écrit ») : un client qui s'ouvre (sa renommée, son permis)
  écrit au téléphone (« Bonjour. On entend parler de vos œufs : on aimerait vous en commander. ») et **sa première offre passe avant
  les autres**. Ceux qui sont ouverts au début de la partie (ou d'une ancienne partie) n'écrivent pas. Sauvé (`connus`, `nouveaux`).
- **Chaque client a la même chance d'offre** (2026-12-07) : avant, chaque maison des habitants comptait comme un client, et les
  habitants prenaient presque toutes les offres (les nouveaux clients, plus gros, ne se voyaient pas) ; maintenant on tire un client,
  puis pour les habitants une de leurs maisons.
- **Scène d'essai** (2026-12-07) : un lieu qui porte une `DistanceSimulee` compte cette distance au ranch au lieu de la vraie (la scène
  de la progression, `Renommee.md`) ; il n'y en a pas sur la carte.
- **Les étoiles d'une mission** (2026-12-04 ; chaque réglage est un tableau 1★ / 2★ / 3★, chiffres fictifs) :
  - **assez connu, plus de 1★** (même jour, Benjamin : « quand le joueur arrive à x renommée, il n'a que les missions niveau 2 et
    3 ») : **depuis le 2026-12-08, par palier** (`VentesParPalier.md`, « Les missions par palier ») : les paliers à partir de
    `renommeeSans1Etoile` (40, « Quelqu'un ») n'ont pas d'offre 1★ ; Inconnu et Un nom en gardent s'ils sont cochés dans le téléphone.
  - **une offre de chaque niveau, POUR CHAQUE PALIER atteint et coché** (2026-12-08, `VentesParPalier.md` : un onglet par palier dans
    l'appli, chaque palier ses missions à ses quantités et ses prix) ; avant (même jour, Benjamin : « ça manque de missions » ; « le mieux, c'est d'ajouter chaque niveau de
    mission : une mission niveau 1, 2 et 3 » ; « si je n'ai pas beaucoup d'œufs, je peux prendre celle qui est à côté ») : de 7 h à
    18 h, il y a toujours une offre 1★, une 2★ et une 3★ qui attendent, chacune d'un client de sa tranche ; le joueur choisit. Une
    offre acceptée, refusée ou partie : la suivante de ce niveau arrive `heuresEntreCommandes` (1 h du jeu, 37,5 s) plus tard. Aucun
    client libre dans la tranche (renommée, permis, déjà une commande) : pas d'offre de ce niveau (il réessaie toutes les demi-heures).
    Au premier tour, le journal écrit chaque client, sa distance et ses étoiles ;
  - **le client : n'importe lequel des clients ouverts** (2026-12-07, Benjamin : « le système d'étoiles dit simplement la difficulté
    et la récompense de la mission : une étoile, c'est faisable, ça ne demande pas beaucoup de ressources, dans un temps imparti ; plus
    on monte en étoiles, plus il faut de ressources, dans un temps un peu plus serré ») : **chaque client peut donner 1★, 2★ ou 3★** ;
    le niveau fait la quantité, le délai et le prix ; la distance ajoute seulement le trajet au délai et son bonus au prix. (Avant : une
    tranche de distance par client, `distanceMinParEtoiles`, plus lue : la boulangerie ne donnait jamais de 2★, et plus rien dès 40.)
  - **les œufs** : `paliersDeVente[palier du joueur].oeufsParEtoiles` (2026-12-08 ; le champ `quantiteParEtoiles` des clients est retiré) ;
  - **le délai, tiré du vrai trajet** : `heuresPreparationParEtoiles` (6 / 4 / 3 h ; avant 2 / 1,5 / 1, le 2026-12-10, Benjamin : « très très juste, il faut courir », « encore très serrés ») + un aller × `margeTrajetParEtoiles` (4 / 2,5 /
    1,6) ; l'aller = distance × `detourRoute` (1,4) à `vitesseTrajetKmh` (40), converti en heures du jeu (`minutesParJour`) ;
    **heure de livraison FIXÉE dès l'offre** (VALIDÉ EN JEU avec la boucle de vente ; 2026-12-10, Benjamin : « il faut une heure fixe ») : `echeance` = heure de l'offre + le
    délai, écrite sur la carte (« Livrer avant 09:00 ») ; accepter tard laisse moins de temps ; l'offre s'en va à
    `heuresPourAccepter` OU quand il ne reste plus que le trajet (avant : les 2 h partaient de l'acceptation, il croyait avoir jusqu'à 10 h) ;
    **l'objectif à l'écran dit ce qu'il a** (2026-12-10) : « Livrer 4/9 œufs : Le Mint Bar, avant 11:16 » (ce qu'il a / ce qu'il faut) (les œufs de ses
    paniers, `ContratFox.OeufsDuJoueur`), suivi chaque seconde ; bêtes : « Livrer 3/4 jeunes vaches : … » (`CommandesBetes.BetesQuiConviennent` : ses
    bovins posés qui passent `Refus`, pas ceux du stock du PC) ;
  - **le prix de l'œuf** : prix de base du client × le palier du joueur (`paliersDeVente`, « prix ») × `prixParEtoiles` (0,75 / 1 / 1,35) × (1 + `bonusPrixParKm` 0,3 × km) × (gardée :
    1 + `bonusPrixGardee` 0,25) ;
  - **gardée par les Hill** : `chanceGardeeParEtoiles` (0 / 25 / 60 %).
  - Sur la carte du téléphone : les étoiles de la mission et « Livrer en 3,5 h · répondre avant 10:00 ». **Rien ne dit qu'elle est
    gardée** (2026-12-04, Benjamin : « je ne veux pas que le joueur soit notifié des Hill dans les missions » : l'icône des Hill est
    retirée, et l'entrée arrière existe pour toutes les commandes) ; seul son prix, un peu plus haut, le trahit.
- **Les offres** : de `heuresCommandes` (7 h-18 h), une de chaque niveau (voir « Les étoiles d'une mission ») : un client sans
  commande, qui a la renommée (et le permis) qu'il faut et dont le lieu existe, en propose une ; le
  téléphone **sonne** (deux bips, l'icône qui bat, une pastille sur l'appli « Commandes ») ; pas acceptée en `heuresPourAccepter` (3 h) :
  elle s'en va.
- **L'appli « Commandes »** (4e icône de l'accueil : un œuf dans une caisse) : (2026-12-08) un onglet par palier et l'interrupteur
  « Recevoir ces missions » (`VentesParPalier.md`) ; dans l'onglet, une carte par offre ou commande de ce palier : le client et les
  étoiles de la mission ; en gros « 12 œufs » et, à droite, en or, le total « 90 $ » ; « Livrer en 3,5 h » (offre) ou « Livré 6/12 ·
  avant 16:00 » (acceptée, en vert) ; « Refuser » (gris, à gauche) / « Accepter » (vert, à droite). Chaque ligne tient sur UNE ligne
  (le texte rapetisse, sinon « … ») ; plus de prix à l'œuf ni d'heure pour répondre (2026-12-07, Benjamin : « beaucoup trop de texte,
  tout est illisible » : les lignes longues se chevauchaient). Les commandes acceptées d'abord (cartes plus petites), puis les offres
  de 1★ à 3★ ; la page défile à la molette n'importe où dessus (avant : seulement sur un bouton), une barre à droite le montre.
- **Acceptée** : un objectif « Livrer 12 œufs : L'épicerie, avant 16:00 » (tâche suivie, marquée sur la boussole) et **une caisse de
  livraison** posée devant chez le client (blocs de bois et paille ; le vrai modèle viendra). [E] sur la caisse avec des œufs dans ses
  paniers (le panier en main d'abord) : ils y vont, au plus ce qui reste ; plusieurs fois possible ; l'objectif dit ce qui reste.
- **Complète avant l'heure** : payée (œufs × prix, son de la vente, « + 90 $ : commande livrée (L'épicerie) »), renommée
  +`renommeeCommandeReussie` (3), l'objectif coché. **L'heure passée sans tout** : les œufs livrés
  sont payés, renommée −`renommeeCommandeRatee` (2), l'objectif en rouge (« Commande ratée :
  L'épicerie ») ; le client reste. **Refuser** une offre : rien.
- Les Hill (patrouilles, `BoucleClans.md`) sont déjà sur le chemin : racket, poursuite.
- **La caisse de livraison : UNE SEULE, devant l'entrée** (2026-12-10, Benjamin : « mets les points de livraison devant les maisons, que
  ce soit visible ; si c'est un bâtiment, à la porte d'entrée » ; « annule la règle d'un colis derrière un bâtiment et devant ; on va
  retravailler les Hill qui nous barrent la route ») : maison des habitants : devant sa porte (`QuartierResidentiel.DevantPorte`, comme
  avant) ; bâtiment d'un client : `CommandesOeufs.DevantLaPorte` (sa porte la plus proche de la rue, `PorteMaison` ou enfant « Porte » /
  « Door » / « Entree » ; sans porte, contre la façade côté rue, visée depuis le trottoir ; sinon le trottoir). **Plus de caisse
  arrière ni d'hommes de garde, plus d'offre gardée** (`gardee` toujours faux ; une ancienne commande gardée se livre comme les autres).
  Ce qui suit (gardées, entrée arrière) est EN PAUSE, à retravailler.
- **Les commandes GARDÉES** (2026-12-03, Benjamin : « sur certaines commandes, des Hill qui attendent, qui nous gênent ; quelque chose
  pour les contourner » ; « on peut tester ») : `chanceGardeeParEtoiles` des offres (0 / 25 / 60 % selon les étoiles) ; rien ne l'annonce (l'icône « H » de
  sa carte retirée le 2026-12-04). Acceptée : `gardesParCommande` (2) Hill (`hommesGardes` : Hoyt, Lyle, Rhett, Zeke,
  Burl, Cash Hill, créés tout seuls) se postent entre la caisse et la rue (`PatrouilleClan.LancerGarde` : ils y restent jusqu'à la fin
  de la commande, puis s'en vont ; racket, poursuite, bagarre comme les autres ; apparus là si le joueur ne regarde pas, sinon 35 m plus
  loin, et ils y marchent). Deux façons de les contourner :
  - **l'entrée arrière** : une 2e caisse derrière le bâtiment (ou la maison), pour **toutes** les commandes depuis le 2026-12-04 ; l'objectif (la boussole) la montre. Trouvée toute seule
    (`EntreeArriere` : du côté opposé à la rue, juste derrière, puis à 35° et 70° ; au sol, dehors, à plus de 8 m de l'entrée, rejointe à
    pied en moins de 160 m), ou un objet nommé **« Livraison arrière »** posé à la main à moins de 35 m du bâtiment ; sinon pas
    d'arrière (seulement l'infiltration). [F8] > Vendre dit, pour chaque client, où est son arrière ou « PAS D'ARRIÈRE » et pourquoi ;
  - **ne pas se faire voir** (toutes les patrouilles à pied et les gardes) : ils ne le repèrent que s'il est à moins de
    `distancePatrouilleVoitOeufs` (9 m) ET vu (rien de solide entre leurs yeux et lui) ; **accroupi**, × `partVueAccroupi` (0,5 : deux
    fois plus près).
  Ou bien il se fait racketter un panier : ensuite, plus aucun Hill ne lui demande rien jusqu'à ce qu'il dorme, il livre devant.
  [F8] > Vendre : « Une offre GARDÉE maintenant ».
- **Les PERMIS DE VENTE et le BUREAU DU COMTÉ** (2026-12-04, `BureauDuComte` ; refait le 2026-12-09, Benjamin : « le permis sert à
  rien, je veux sentir une différence » ; « à chaque permis, on puisse débloquer la possibilité de vendre des bêtes ») : **sans permis,
  la vente directe reste toujours ouverte** (abattoir, boucher, acheteur de chevaux : « le joueur a toujours le moyen de faire de
  l'argent ») ; **les missions sont le bonus**, elles paient plus. `permisVente` (chiffres fictifs) : un seul, **« Permis de vente
  alimentaire »** (800 $, renommée 20) : il ouvre **toutes les missions de bêtes** (les 5 `clientsBetes` : abattoir, boucherie Miller,
  parc d'engraissement, ranchs du fleuve et des Reed ; sans lui, aucune mission de bêtes) **et ses contacts d'œufs** (motel, fast-food,
  Grand Hotel). Un client qui a un `permisRequis` ne propose rien tant que le joueur n'a pas CE permis, en plus de sa
  renommée. La « Licence de grossiste » est supprimée (« elle sert à rien »), et la coopérative avec (2026-12-09 : un client que j'avais inventé, sans bâtiment dans sa carte) ; le **« Permis pour les chevaux »**
  (1 500 $, renommée 40, codé le 2026-12-09) ouvre les **missions de chevaux** (`CommandesChevaux`, voir `Education.md` « Missions de
  chevaux ») ; ses clients qui l'attendent l'écrivent quand le joueur a un cheval.
  - **L'employée du comté, Ruth Calloway** (`PnjEmployeComte`, créée toute seule comme les marchands, jamais retouchée ; apparence à
    retoucher dans le créateur de personnages) : posée au lancement de la carte **devant le bâtiment `lieuBureauComte` (« SHERIFF »
    depuis le 2026-12-09, Benjamin : « je veux que tu l'ajoutes au bureau du shérif » ; avant : « CITY HALL »)**,
    contre la façade, tournée vers la rue (aucune scène ni prefab de Benjamin touché). On lui
    parle ; « Voir les permis » ouvre le **guichet** (`MenuBureauComte`) : chaque permis à son prix ; refusé « Déjà à toi » ou « Il faut
    20 de renommée (tu as 12) » ; payé et délivré sinon. Ses heures d'ouverture : celles des marchands (`HorairesOuverture`).
  - **Le client qui attend un permis l'écrit** : dès que sa renommée ET celle du permis sont atteintes et que le permis manque, il
    envoie **une fois** un message dans le téléphone (« On a entendu parler de vos œufs / de vos bêtes… il nous faut votre Permis de
    vente alimentaire, c'est la loi. » / « Ça se demande au bureau du comté. ») ; il devient un contact. Les acheteurs de bêtes aussi
    (2026-12-09 ; clé du message avec « |betes »).
  - Sauvé : `Partie.permisVente` (les noms des permis obtenus ; vide pour une ancienne partie) ; les messages, par le téléphone.
  - [F8] > Vendre > Permis (2026-12-08) : chaque permis, ce qu'il débloque, « Acheter (prix) » (payé, sans la renommée exigée),
    « Retirer », « Renommée → N » si elle manque ; l'employée du comté (où, active, maillages visibles) et « Aller la voir » ; le détail des clients dit leur permis « (ok) » ou « (MANQUE) ». Journal : `commandes_oeufs.txt`.
- **Sauvé** : `Partie.commandesOeufs` (offres, commandes et ce qui est livré, leurs étoiles, distance et délai, prochaine offre,
  réussies et ratées ; une commande d'une ancienne partie : 3★ si elle était « exigeante », sinon 1★) ; au chargement, les caisses et les objectifs reviennent.
- **[F8] > Vendre** (réorganisé le 2026-12-08, voir `Outils.md`) : section Missions : « Faire venir une offre » 1★ / 2★ / 3★ / Au
  hasard / Gardée par les Hill, chaque offre et commande (Accepter, Heure passée) ; section repliée « Détail des clients » : chaque
  client (sa distance au ranch, son trajet en heures, renommée et permis, où il est livré, ou « LIEU INTROUVABLE »), « Offre de lui ». Les lignes des clients
  des œufs se calculent UNE fois (première ouverture de l'onglet, puis « Recalculer les clients ») : chacune parcourt toute la carte
  (lieu, entrée arrière) ; mesuré le 2026-12-07 : 1,5 à 2 s pour toutes, le jeu gelait. Celles des bêtes : une fois par seconde (leur
  lieu est gardé, c'est léger).
  **Journal** : `Logs/Tests/commandes_oeufs.txt`.
- Pas encore : des commandes plus grosses qui demandent un véhicule (palier 3), les Hill qui visent tes livraisons, des employés
  livreurs.
- **Les commandes de BÊTES** (2026-12-07) : un système à part sur le même modèle, dans la même appli : `CommandesBetes.md`.

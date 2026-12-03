# Les commandes d'œufs

Relu le 2026-12-03 (création ; direction validée en jeu, équilibre à faire). Codé, essayé par Benjamin.

Code : `Scripts/Economie/CommandesOeufs.cs` (le système), `PointLivraison.cs` (la caisse), l'appli « Commandes » dans
`Scripts/UI/EcranTelephone.cs`. Réglages : `ReglagesRanch` > « Commandes d'œufs ». Conception validée : `BoucleClans.md`, « La vente des œufs ».

## Ce que Benjamin a validé (2026-12-03)

« Pour l'instant, vendre, c'est chiant ; il faut du jeu. » → **les COMMANDES** : la ville commande des œufs, le joueur choisit lesquelles
accepter et livre lui-même ; la **progression passe par les livraisons et la RENOMMÉE** (réussie : +, ratée : −) ; il ne perd pas le
client, mais ses avantages, qu'il rattrape ; chaque client a une **confiance de 1 à 3 étoiles** (3 : son meilleur prix, ses grosses
commandes). Le joueur a toujours un véhicule, même au début (un véhicule « pas ouf »).

**Direction validée en jeu (2026-12-03, Benjamin : « j'aime beaucoup l'idée, on peut se diriger vers ça ; l'idée de livraison de ses
marchandises, j'aime beaucoup ») : vendre = LIVRER SES MARCHANDISES.** Pas encore d'équilibre (délais, prix, quantités) : à régler.

**Les commandes gardées : validées en jeu (2026-12-03, « c'est pas mal, on peut le garder ; on tient un truc »).**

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
  fast-food (`FastFood`) dès 25. Chacun : ses quantités à 1/2/3 étoiles, son prix de l'œuf à 3 étoiles (× `partPrixParEtoiles` :
  0,75 / 0,88 / 1), son temps pour livrer. Le lieu : un objet de la carte dont le nom contient `lieu` (le moins profond : le bâtiment),
  livré sur le trottoir devant (`PatrouilleClan.Trottoir`) ; la voisine : devant sa porte (`QuartierResidentiel.DevantPorte`). Chaque
  client commence à **1 étoile**. Reed Feed rachète toujours les œufs à 5 $, sans commande.
- **Les offres** : de `heuresCommandes` (7 h-18 h), toutes les `heuresEntreCommandes` (2 h du jeu = 1 min), si moins de
  `commandesMax` (3) en cours : un client sans commande, qui a la renommée qu'il faut et dont le lieu existe, en propose une ; le
  téléphone **sonne** (deux bips, l'icône qui bat, une pastille sur l'appli « Commandes ») ; pas acceptée en `heuresPourAccepter` (3 h) :
  elle s'en va.
- **L'appli « Commandes »** (4e icône de l'accueil : un œuf dans une caisse) : une carte par offre ou commande : le client et ses
  étoiles, « 12 œufs · 7,5 $ l'œuf · 90 $ », « Répondre avant 14:00 » (offre) ou « Livré 6/12 · avant 16:00 » (acceptée, en vert) ;
  « Accepter » (vert) / « Refuser ».
- **Acceptée** : un objectif « Livrer 12 œufs : L'épicerie, avant 16:00 » (tâche suivie, marquée sur la boussole) et **une caisse de
  livraison** posée devant chez le client (blocs de bois et paille ; le vrai modèle viendra). [E] sur la caisse avec des œufs dans ses
  paniers (le panier en main d'abord) : ils y vont, au plus ce qui reste ; plusieurs fois possible ; l'objectif dit ce qui reste.
- **Complète avant l'heure** : payée (œufs × prix, son de la vente, « + 90 $ : commande livrée (L'épicerie) »), renommée
  +`renommeeCommandeReussie` (2), **une étoile de plus** (3 au plus), l'objectif coché. **L'heure passée sans tout** : les œufs livrés
  sont payés, renommée −`renommeeCommandeRatee` (3), **une étoile de moins** (1 au moins), l'objectif en rouge (« Commande ratée :
  L'épicerie ») ; le client reste. **Refuser** une offre : rien.
- Les Hill (patrouilles, `BoucleClans.md`) sont déjà sur le chemin : racket, poursuite.
- **Les commandes GARDÉES** (2026-12-03, Benjamin : « sur certaines commandes, des Hill qui attendent, qui nous gênent ; quelque chose
  pour les contourner » ; « on peut tester ») : `chanceCommandeGardee` (35 %) des offres ; sur sa carte du téléphone, **l'icône des
  Hill** (un rond rouge « H ») à côté des étoiles. Acceptée : `gardesParCommande` (2) Hill (`hommesGardes` : Hoyt, Lyle, Rhett, Zeke,
  Burl, Cash Hill, créés tout seuls) se postent entre la caisse et la rue (`PatrouilleClan.LancerGarde` : ils y restent jusqu'à la fin
  de la commande, puis s'en vont ; racket, poursuite, bagarre comme les autres ; apparus là si le joueur ne regarde pas, sinon 35 m plus
  loin, et ils y marchent). Deux façons de les contourner :
  - **l'entrée arrière** : une 2e caisse derrière le bâtiment ; l'objectif (la boussole) la montre. Trouvée toute seule
    (`EntreeArriere` : du côté opposé à la rue, juste derrière, puis à 35° et 70° ; au sol, dehors, à plus de 8 m de l'entrée, rejointe à
    pied en moins de 160 m), ou un objet nommé **« Livraison arrière »** posé à la main à moins de 35 m du bâtiment ; sinon pas
    d'arrière (seulement l'infiltration). [F8] > Commandes dit, pour chaque client, où est son arrière ou « PAS D'ARRIÈRE » et pourquoi ;
  - **ne pas se faire voir** (toutes les patrouilles à pied et les gardes) : ils ne le repèrent que s'il est à moins de
    `distancePatrouilleVoitOeufs` (9 m) ET vu (rien de solide entre leurs yeux et lui) ; **accroupi**, × `partVueAccroupi` (0,5 : deux
    fois plus près).
  Ou bien il se fait racketter un panier : ensuite, plus aucun Hill ne lui demande rien jusqu'à ce qu'il dorme, il livre devant.
  [F8] > Commandes : « Une offre GARDÉE maintenant ».
- **Sauvé** : `Partie.commandesOeufs` (offres, commandes et ce qui est livré, étoiles de chaque client, prochaine offre, réussies et
  ratées) ; au chargement, les caisses et les objectifs reviennent.
- **[F8] > Commandes** : la renommée, chaque client (étoiles, renommée requise, où il est livré, ou « LIEU INTROUVABLE »), un bouton
  « Commande » par client, les commandes en cours (« Accepter », « Heure passée »), « Une offre maintenant », « Renommée +10 ».
  **Journal** : `Logs/Tests/commandes_oeufs.txt`.
- Pas encore : des commandes plus grosses qui demandent un véhicule (palier 3), les Hill qui visent tes livraisons, des employés
  livreurs.

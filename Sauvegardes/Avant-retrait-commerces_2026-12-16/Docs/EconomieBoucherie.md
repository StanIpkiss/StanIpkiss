# Prototype économique : la boucherie indépendante

Relu le 2026-12-11 (DEC-004 : réapprovisionner la caisse ; avant : création, vue en jeu : ventes et rachat marchent). Dossier : `Assets/Ranch/Scripts/Economie/`.

## Pourquoi

Décisions du Studio validées par Benjamin le 2026-12-11 :
- **DEC-002** : dans une scène d'essai, le joueur, un éleveur PNJ, un habitant PNJ et un commerce indépendant. Le besoin d'un PNJ déclenche
  une action visible, puis une transaction qui change le stock et la trésorerie du commerce. Le joueur peut ensuite acquérir le commerce.
- **DEC-003** : chaque changement du stock ou de la situation du commerce se voit en jeu (rayons, actions des PNJ), sans menu de debug.

Benjamin a choisi : une **boucherie**, l'éleveur livre de la **viande** ; les **deux besoins** (l'habitant achète, la boucherie qui manque
appelle l'éleveur) ; ce qui se voit : **le stock dans le magasin**. L'achat du commerce : le système existant (`CommercesPossedes.md`).

## Comment ça marche

- **`BoucherieIndependante`** (sur la boucherie, avec son `CommerceAVendre`) : le **stock** = les morceaux visibles sur le **rayon** (ses
  enfants « Morceau … », 12 ; la planche basse se remplit d'abord) ; la **trésorerie** ($). Stock ≤ `seuilCommande` (3) : le boucher
  regarde son rayon, puis **téléphone** (`GestePnj.Telephoner`) à l'éleveur, pour autant de morceaux que sa trésorerie peut payer
  (`prixAchat` 8 $), jusqu'à remplir le rayon. Pas de quoi payer : il ne commande pas (le rayon reste vide).
- **`HabitantAffame`** (sur l'habitant) : sa **faim** monte chez lui (0 → 100 en `secondesEntreRepas` 60 s ; 80 au départ). À 100 : il sort,
  va au rayon, prend `morceauxParAchat` (2) morceaux (ils quittent le rayon, la viande est dans sa main), paie au comptoir (`prixVente` 15 $
  le morceau : un billet passe de sa main à celle du boucher), rentre et mange (3 s) : faim 0. Rayon vide : il le regarde, rentre sans
  rien, réessaie 25 s plus tard.
- **`EleveurLivreur`** (sur l'éleveur) : il décroche quand le boucher appelle, va à sa remise, prend une caisse (dans sa main), marche à la
  boucherie, **pose les morceaux un par un** sur le rayon (0,5 s chacun), se fait payer au comptoir (le billet passe du boucher à lui),
  rentre, repose la caisse.
- **`MainPnj`** : un objet simple dans la main droite d'un PNJ (os `RightHand`), et « marcher jusqu'au bout d'un chemin » (`CorpsPnj`).
  Entrées et sorties par la porte (`CommerceAVendre.Chemin`, repères « Porte (dehors / dedans) »).
- **Acheter la boucherie** : la pancarte « À VENDRE » et l'agent des Fox (`CommerceAVendre`, 3 000 $ FICTIF). À lui : sa trésorerie
  passe dans la **caisse** ([E] la vide), et le boucher paie l'éleveur avec la caisse (caisse vidée : plus de commande, le rayon se vide).
  `CommerceAVendre.clientsAutomatiques` décoché : les clients génériques des commerces ne viennent pas (l'habitant est le client).
- **Réapprovisionner la caisse (DEC-004, validée le 2026-12-11)** : à lui, [E] sur la caisse ouvre la colonne : « Vider la caisse (… $) »,
  « Déposer 10 $ », « Déposer 50 $ » (`depotsCaisse` sur `BoucherieIndependante` ; grisé s'il n'a pas de quoi ;
  `CaisseCommerce.AccepterDepots` : les autres caisses n'ont pas de dépôt). **Bloqué** (`Bloque` : rayon vide et trésorerie sous `prixAchat`,
  un morceau) : des **pièces sur un rond rouge** au-dessus de la tête du boucher (`IconeAppel.Montrer(…, IconesBoucher.Pieces(), …)`), et
  toutes les `intervalleBlocage` (8 s) il regarde son rayon vide, puis sa caisse. Dès que le dépôt paie au moins un morceau : l'icône s'en
  va, il téléphone à l'éleveur (autant de morceaux que la caisse paie), l'éleveur vient remplir le rayon. Journal : « BLOQUÉ… »,
  « le joueur dépose … », « débloqué ». (`Interaction.GererColonne` : une colonne sans aucune ligne n'allume plus le viseur.)
- Tous les chiffres sont des **propositions** (inspecteur de chaque script).

## Pas encore / pas sauvé

- **Rien n'est sauvé** (stock, trésorerie, faim, l'achat, les dépôts) : prototype ; sauvé une fois la mécanique validée (à faire valider par Benjamin).
- Pas d'horaires (la boutique est toujours ouverte), le temps en secondes réelles ; un seul habitant, un seul éleveur ; la ferme n'a pas de bêtes.

## L'essai

« Ranch > Outils et debug » > Tester en jeu > **TOUT LANCER : la boucherie (prototype économique)** (`Editor/Outils/SceneEssaiBoucherie.cs`,
`Assets/Ranch/Scenes/Essais/EconomieBoucherie.unity`, générée) : la rue ; au nord la boucherie (Sam Miller au comptoir, le rayon contre le mur
de droite, la pancarte et l'agent des Fox) ; au sud-ouest la maison d'Henry Cole (l'habitant) ; au sud-est la ferme de Frank Dunn (l'éleveur) ;
John dans la rue, 4 000 $ (`EssaiBoucherie`). « Refaire la scène de la boucherie » la reconstruit.
- **État en direct** : fenêtre « Économie : la boucherie » (ouverte par TOUT LANCER) : stock, trésorerie, ce que fait chacun (« Voir »),
  « L'habitant a faim maintenant », « Vider le rayon », vitesse ×1 / ×3 / ×6.
- **Journal** : `Logs/Tests/economie_boucherie.txt` (chaque étape, aussi dans la console).

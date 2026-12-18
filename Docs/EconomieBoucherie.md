# Prototype économique : la boucherie indépendante

Relu le 2026-12-16 (la boucherie ne s'achète plus ; compile, pas rejouée) ; 2026-12-11 (DEC-004, création, vue en jeu : les ventes marchent). Dossier : `Assets/Ranch/Scripts/Economie/`.

## Pourquoi

Décisions du Studio validées par Benjamin le 2026-12-11 :
- **DEC-002** : dans une scène d'essai, le joueur, un éleveur PNJ, un habitant PNJ et un commerce indépendant. Le besoin d'un PNJ déclenche
  une action visible, puis une transaction qui change le stock et la trésorerie du commerce. ~~Le joueur peut ensuite acquérir le commerce.~~
- **DEC-003** : chaque changement du stock ou de la situation du commerce se voit en jeu (rayons, actions des PNJ), sans menu de debug.
- **DEC-004** : rayon vide et pas de quoi commander, le blocage du boucher se voit. ~~Le joueur dépose de son argent dans la caisse.~~

**Changé le 2026-12-16** : Benjamin ne veut plus qu'on achète ni qu'on gère des commerces ; pour la boucherie, il a choisi « garder sans
l'achat ». Elle vit seule (habitant, boucher, éleveur) ; le joueur ne l'achète pas et ne touche pas à sa caisse.

Benjamin a choisi : une **boucherie**, l'éleveur livre de la **viande** ; les **deux besoins** (l'habitant achète, la boucherie qui manque
appelle l'éleveur) ; ce qui se voit : **le stock dans le magasin**.

## Comment ça marche

- **`BoucherieIndependante`** (sur la boucherie) : le **stock** = les morceaux visibles sur le **rayon** (ses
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
  Entrées et sorties par la porte (`BoucherieIndependante.Chemin`, repères « Porte (dehors / dedans) »).
- **Bloqué (DEC-004)** (`Bloque` : rayon vide et trésorerie sous `prixAchat`, un morceau) : des **pièces sur un rond rouge** au-dessus de la
  tête du boucher (`IconeAppel.Montrer(…, IconesBoucher.Pieces(), …)`), et toutes les `intervalleBlocage` (8 s) il regarde son rayon vide,
  puis sa caisse (`caisse`). Avec les chiffres actuels (il vend 15 $, achète 8 $), il n'y arrive que si on vide le rayon par la fenêtre
  d'essai ; et comme personne ne peut plus lui apporter d'argent, **il reste bloqué**.
- Tous les chiffres sont des **propositions** (inspecteur de chaque script).

## Pas encore / pas sauvé

- **Rien n'est sauvé** (stock, trésorerie, faim) : prototype ; sauvé une fois la mécanique validée (à faire valider par Benjamin).
- Pas d'horaires (la boutique est toujours ouverte), le temps en secondes réelles ; un seul habitant, un seul éleveur ; la ferme n'a pas de bêtes.

## L'essai

« Ranch > Outils et debug » > Tester en jeu > **TOUT LANCER : la boucherie (prototype économique)** (`Editor/Outils/SceneEssaiBoucherie.cs`,
`Assets/Ranch/Scenes/Essais/EconomieBoucherie.unity`, générée) : la rue ; au nord la boucherie (Sam Miller au comptoir, le rayon contre le mur
de droite) ; au sud-ouest la maison d'Henry Cole (l'habitant) ; au sud-est la ferme de Frank Dunn (l'éleveur) ;
John dans la rue (`EssaiBoucherie` : la vitesse du temps). « Refaire la scène de la boucherie » la reconstruit.
- **État en direct** : fenêtre « Économie : la boucherie » (ouverte par TOUT LANCER) : stock, trésorerie, ce que fait chacun (« Voir »),
  « L'habitant a faim maintenant », « Vider le rayon », vitesse ×1 / ×3 / ×6.
- **Journal** : `Logs/Tests/economie_boucherie.txt` (chaque étape, aussi dans la console).

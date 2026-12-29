# Négocier avec un commerçant

Relu le 2026-12-29 (K.O. sur la route : vente annulée, fidélité intacte) ; 2026-12-23 (à l'abattoir, l'employé sait pour qui sont les bêtes : validé) ; 2026-12-22 (la mise sur le comptoir de Sam, codée, l'écran et les gestes essayés ; le supermarché et ses commandes en gros, 3 jours : VALIDÉS par Benjamin, « c'est bon, j'avais testé, c'est good » ; commandes de Sam : vaches, taureaux, poids, codées, à essayer ; les bêtes de Sam se livrent au grand abattoir : `Abattoir.md`, à essayer) ; 2026-12-20 (décharger une par une, Sam tient la barrière : codés, à essayer) ; 2026-12-18 (marchander et la vitrine, codés, pas vus en jeu) ; 2026-12-17 (abattoir et supermarché dans la scène d'essai, codés, à essayer ; poids minimum à chaque livraison et grosse commande, codés, à essayer ; Sam prend la bête de son problème, à essayer) ; 2026-12-16 (écran et règles essayés en jeu par Benjamin : « c'est intéressant », le design de l'écran ne lui plaît pas mais reste pour le prototype ; la livraison
refaite avec le vrai jeu, **pas encore essayée**).
**Depuis le 2026-12-21, dans la scène de la négociation, Sam n'a plus d'enclos** : on livre à l'abattoir (`Abattoir.md`), qui n'achète plus de bêtes. Ce qui suit sur
« son enclos » vaut pour la scène de la progression (le supermarché livre aussi à l'abattoir depuis le 2026-12-21).
Dossier : `Assets/Ranch/Scripts/Economie/` ; écran : `Assets/Ranch/Scripts/UI/MenuNegociation.cs`. PROTOTYPE, dans sa scène d'essai.
La place de cette mécanique dans le jeu (le problème du commerçant d'abord, la négociation ensuite) : `GameDesign.md`.

**Une première version a été refusée le même jour** (les parts des Hill, des réponses dans un dialogue : « c'est juste le gameplay en lui-même
que j'aime pas du tout »). Retirée ; copie dans `Sauvegardes/Negociation-refusee-2026-12-16/`. Ne pas la reproposer.

## Mettre son argent sur la table (2026-12-22, VALIDÉ en jeu : « je l'avais vu, ça fonctionne » ; Sam, scène de la négociation)

Benjamin : « on teste la première approche du commerçant : je mets mon argent sur la table ». Remplace, dans cette scène seulement, la bête de 500 kg ci-dessous
(toujours sur le prefab de Sam et dans la scène de la progression). Pourquoi, et l'autre idée : `GameDesign.md`. Code : `ProblemeMise` (les règles), `MenuMise` (l'écran et la caméra), `MiseSurComptoir` (les liasses et les gestes).

| Promesse (3 jours, 500 kg par bête, à l'abattoir) | Mise | Réussi, il le voit comme |
|---|---|---|
| 2 bêtes | 500 $ | il s'en fiche, mais il négocie |
| 4 bêtes | 1 000 $ | il te teste |
| 6 bêtes | 1 500 $ | client |

- Chiffres validés (« ils sont bons »), comparés à l'onglet « Rythme 1h » du Google Sheet le 2026-12-22 : dans cette partie simulée, le joueur a ses 2 premières bêtes prêtes vers 2 h, avec environ 600 $ : seule la promesse de 2 bêtes (500 $) est possible ; 4 et 6 demandent le pâturage de 8 places (vers 3 h). L'onglet compte 1 000 à 1 100 $ par bête (Sam paye 200 $ de plus depuis le 2026-12-28 ; onglet pas mis à jour). Réglages : `promesses`, sur Sam dans la scène.
- **REFUSÉ (2026-12-22) : choisir la somme dans le dialogue** : « je suis vraiment pas fan du menu dialogue… c'est pas du tout agréable… il n'y a rien ». Demandé : « que la caméra se mette
  correctement sur le comptoir », « qu'il montre de l'argent », « un menu qui montre choisir X somme », « faut que ça soit sympa ».
- **L'écran** (`MenuMise`) : « Mon argent, sur ton comptoir. » ferme le dialogue. John vient devant le comptoir ; l'image garde le visage de Sam en haut, le comptoir en bas.
  Trois sommes : pour combien de bêtes, combien il en aura dans 3 jours (vert / rouge), ce que Sam pensera de lui. La somme choisie est dans la main de John (une liasse par 500 $ ; il
  retourne à sa poche pour changer), Sam réagit (`reaction` de chaque promesse). « Poser l'argent » : les cartes s'en vont, John pose la pile sur le comptoir, Sam fait un pas, la ramasse et l'empoche, puis le jeu reprend.
  Essai de Benjamin (2026-12-22) : « plutôt pas mal », puis **gestes validés (« niquel »)** après deux corrections : la paume « retournée vers soi » (en posant, elle regarde maintenant le comptoir, l'argent dessous) et
  « une fois que l'argent est posé, il faudrait qu'il la récupère » (avant, il restait sur le comptoir jusqu'au bout).
  Pas assez d'argent : la somme est grisée. [E], Échap, Partir : il range son argent.
- **Sam n'est pas à son comptoir** : face à face, debout ; il prend l'argent dans la main de John et l'empoche.
- Un menu cache d'habitude le corps du joueur ; ici non (`CorpsJoueur.VisibleMalgreMenu`).
- **Réussi** : les bêtes sont payées comme une vente, puis Sam remet les liasses sur le comptoir et John les reprend : [E] en les regardant.
- **Raté** : « on perd juste les sous et après on peut refaire » (dès le lendemain) ; la fidélité ne baisse pas, les bêtes restent au joueur. Sam garde les liasses, et le dit à la conversation suivante.
- Dialogue à part, créé s'il manque puis à Benjamin : Ranch > Dialogues, Systèmes, « La mise sur le comptoir » (`mise_etat`, `mise_montrer`, `mise_perdue`).
- **Sauvé** depuis le 2026-12-22 : voir « Sauvegarde », à la fin.
- « Ton argent n'a pas bougé » (il attend ses bêtes) : phrase gardée par Benjamin (2026-12-22), même si l'argent est dans la poche de Sam.
- Debug supprimé le 2026-12-22 (mécanique validée).

## Son problème d'abord (la porte d'entrée, 2026-12-16)

Tant que son problème n'est pas réglé, il ne négocie pas. Un seul par commerçant, toujours le même pour lui. Liste : `GameDesign.md`.

**Sam Miller : « les Hill me vendent des bêtes maigres »** (choisi par Benjamin). On lui propose des bêtes, il refuse ; « Je peux faire mieux. » :
le joueur accepte (« Tu vas l'avoir. ») ou refuse (« Non, pas maintenant. », 2026-12-17 : rien ne change, il peut revenir) ;
il veut voir **une bête d'au moins 500 kg** (objectif « Amener une bête d'au moins 500 kg à la boucherie »). Une bête du joueur est dans son
enclos : **il quitte son comptoir et vient la voir**, devant la clôture ; on lui parle là.
En chemin, s'il voit le joueur à moins de 5 m, **il s'arrête et l'interpelle** (une fois par bête). Pendant la conversation **et pendant la
négociation**, il reste là, tourné vers le joueur (`DialoguePnj.Parle` compte aussi l'écran de négociation, pour tout PNJ) ; il ne retourne à son
comptoir qu'une fois le joueur à 4 m, ou 8 s après. Assez lourde : il accepte de négocier, au niveau « il s'en
fiche ». **Pas d'argent pour un problème** (Benjamin : « il ne faut pas que le joueur reçoive de l'argent ») : **il prend la bête**, sans la
payer (2026-12-17, Benjamin ; avant, elle restait dans l'enclos et comptait dans la première vente). Les autres bêtes de l'enclos restent au joueur. Trop légère : il dit les kilos qu'il manque, elle reste au joueur.

Pourquoi 500 kg (calculé sur les réglages, foin moyen ou herbe, bête achetée à 250 kg) : 350 kg en 5 min, trop vite ; 500 kg en 17 min pour une
vache, 11 min pour un taureau (un jour de jeu = 15 min) ; 1,5 fois plus vite au foin de qualité. Un veau né chez le joueur et bien nourri
les dépasse à l'âge adulte (la vache) : c'est voulu, il a bien élevé. L'herbe seule ne suffit pas, elle s'épuise en 2 ou 3 minutes : il faut du foin.

## Il paye de la main à la main (`RemiseArgent`, 2026-12-16)

Benjamin : « il lui donne des liasses de billets à la main, et après ça va dans la poche du joueur ». Marché conclu : il s'approche (pas si un
comptoir les sépare), sort ses liasses (une par 1 000 $, 6 au plus), les met une par une dans la main tendue du joueur (trop loin : il les
lance), le joueur les empoche : l'argent est compté là, avec « +3 150 $ » en vert sous le solde (`InterfaceJeu`, pour tout gain du jeu).
`RemiseArgent.Donner(pnj, montant)` marche pour tout PNJ ; coupé (le joueur part, ouvre la négociation, deux mains prises) : payé tout de suite.
Pas encore branché sur les autres acheteurs. « Le bras est trop tendu » : `brasJoueur` (0,75) et `brasCommercant` (0,8) = l'allonge au plus (1 : à fond) ; le rectangle
de dialogue s'efface pendant le geste (`MenuDialogue.Effacer`). Essai : « TOUT LANCER : Sam me paye » ; valeurs gardées par Benjamin dans `Logs/Tests/remise_argent.txt`, mesures dans le journal. Réglages : composant `RemiseArgent`, posé tout seul sur le PNJ en jeu (à poser sur le prefab pour garder d'autres valeurs).

## Marchander (2026-12-18, codé, à essayer)

Benjamin : « sentir l'enjeu », « vraiment sentir la négociation » (la grille de cartes − / +, puis la carte « poids promis » : « pas fan », retirée).
`Negociation.DemanderPlus` / `Partir`, écran `MenuNegociation` (refait). Le contrat garde sa feuille (`MenuContrat`) et ses anciennes règles.
- **Ta demande** : le **nombre de bêtes** (jamais moins qu'il en veut ; au-dessus de ce qu'il revend, il le dit sans s'agacer : sa demande
  + 1, + 3 s'il est pressé), le **prix** et le **jour** de livraison (trois boutons : demain, dans 3 jours, dans 7 ; lui veut le 2e)
  (2026-12-18, Benjamin : « reprendre comme avant… choisir les jours… le nombre de bêtes… cohérent avec ce qu'il veut »). Un jour plus tôt
  monte son prix et son maximum, plus tard les baisse : ±40 $ par cran, ±150 $ s'il est pressé (`moinsSiLent`, `moinsSiLentPresse`).
  Sa carte montre **son offre** : son prix, et pour quelles bêtes et quel jour (les conditions de ta dernière demande). Trois gestes :
  **Accepter** son offre, **Demander** la tienne (− / + gardés appuyés), **Partir**.
- **Son maximum est caché** : son offre + ce que permet sa fidélité (`humeurs.plusMax` : 50 / 100 / 200 / 400 $) + **100 $ par cran de vitrine
  vide** (`plusParCranVide` ; à moitié 1 cran, presque vide 2). On le lit dans sa boutique et dans ses réponses, jamais à l'écran.
- **Demander** sous son maximum : à 30 $ près, ou à la 4e fois, il tope ; sinon contre-offre, il cède la moitié de l'écart, puis 40 %, puis 30 %.
  Au-dessus : il cède vers son maximum et **s'agace** (+1, +2 si plus de 150 $ au-dessus : « Tu rêves ») ; « C'est mon dernier prix » ;
  agacé au bout (`essais` + 1) : **« Va voir ailleurs »**, vente perdue, fidélité −1. Son agacement se voit (tête, front baissé), pas de jauge.
- **Partir** : ta dernière demande était sous son maximum : **il te rappelle et l'accepte** ; sinon, pressé (vitrine presque vide), il te
  rappelle à son maximum (une fois) ; sinon « Repasse demain » : rien de perdu, plus de vente avec lui ce jour-là.
- Fidélité : accord au-dessus de son offre +1 (sans l'agacer) ou +½ ; à son prix 0 ; « va voir ailleurs » −1 ; parti 0.

## La vitrine : l'avant et l'après (2026-12-18, codé, à essayer)

Benjamin : « un avant et un après », « des clients qui viennent », « mettre en rayon », « qu'on voit que c'est nos aliments à nous » (« une couleur
et un symbole suffisent ») ; `VitrineBoucherie` (dans sa boutique, contre le mur de droite).
- **12 places**, dans l'emballage du fournisseur : **carton bleu** avec une tête de vache (toi), **carton rouge** avec le **logo des Hill** (deux
  collines ; provisoire, le design viendra plus tard). Le client repart avec une barquette de la marque. Pas de pancarte ni de bannière sur la
  façade (« le H devant la boutique, ça n'a pas de sens »).
- **1 caisse = 4 barquettes** (2026-12-21, Benjamin : « qu'on se mette d'accord… cohérent avec ce qui est en vitrine ») ; 2 bêtes = 1 caisse. 12 caisses
  = 48 barquettes : 12 au plus en vitrine, le reste en réserve. Rien n'apparaît ni ne disparaît (`BarquettesParCaisse`, `BetesParCaisse`).
- **La fidélité donne tes places** (« plus on est fidèle et plus on livre ») : il s'en fiche 2, il te teste 4, client 6, fidèle ou sous contrat 12
  (`partParNiveau`) ; les autres sont aux Hill. **Pas fidèle, les Hill sont plus en avant** (2026-12-21, Benjamin : « il faut qu'on voie vraiment que les
  Hill sont plus en avant quand on n'est pas fidèle, c'est important » ; laisser leurs places vides : REFUSÉ) : ils ont le premier rang et le côté de
  la porte, toi le rang du fond. Leurs places restent garnies : 2 caisses rouges en réserve au départ (`caissesHillDepart`) ; leurs livraisons
  les regarnissent. Ta fidélité monte : Sam retire leurs barquettes de tes nouvelles places et met les tiennes.
- **Sam regarnit** dès qu'il manque assez de barquettes d'une marque et qu'il en a derrière (`AFaire`) : une caisse sur sa table, il l'ouvre, sort les
  barquettes une à une à la main sur son plateau (celles en trop restent sur la table), plie le carton, porte le plateau à l'étal, pose chacune.
  Les gestes : `DeuxMainsPnj` (`Saisir`, `Deposer`, `Reposer`). Un client attend que l'étal soit libre, et l'inverse.
- **Des clients** viennent du bout de la rue (7 h-20 h, 2 à la fois au plus), prennent un morceau (ta viande deux fois plus souvent), passent au
  comptoir, repartent : toutes les **40 s** s'il y a ta viande, **80 s** sinon (FICTIF).
- **Son besoin** (son maximum, ce qu'il dit) vient toujours de toute la vitrine : comme les Hill la gardent garnie, un commerçant pas fidèle est moins pressé
  qu'avant. À VALIDER par Benjamin en négociant.
- **Quand les Hill livrent** (2026-12-21, Benjamin : « une tranche entre 10 h et 16 h, ou peut-être 17 h, et à chaque fois au hasard » ; 8 h REFUSÉ : « le joueur doit s'occuper de son
  ranch ») : une heure au sort entre 10 h et 17 h (`heuresHill`), un jour sur deux (`joursEntreLivraisonsHill`, validé : « ok un jour sur deux »), 4 bêtes, 2 quand il est client, plus rien s'il est fidèle.
  **Plus rien d'invisible** (« les caisses rouges, j'aime bien, je suis d'accord ») : la nuit ne remplit plus rien. S'il a dormi pendant leur heure, ils passent dans la journée suivante ; 4 caisses
  en réserve : ils sautent leur tour. **En même temps que toi** (sa question du 2026-12-21) : le quai est pris, ils se garent sur le bas-côté (`PlaceBasCote`, voir `Vehicules.md` ; demande du 2026-12-21 : « qu'ils se garent pour ne pas gêner »), 90 s (`patience`, sans compter le temps où tes bêtes descendent ; ils repartent livrer quand le quai ET leur chemin sont libres depuis 2 s ; quai pris trop tard ou aucune place : ils continuent tout droit sans livrer), puis
  repartent sans livrer (« ils finissent par repartir ») et ne reviennent qu'à leur prochain jour ; eux au quai, tu attends ; chacun
  ses bêtes, jamais comptées ensemble ; le camion fait une tournée à la fois. À essayer. Tes places vides quand leurs caisses arrivent (rien de toi derrière, aucune vente promise, pas de contrat) : Sam y met lui-même ce qu'ils
  ont en trop. Toutes prises : « Les Hill m'ont livré. Je n'ai besoin de rien », jusqu'à ce qu'une se vide. À essayer.
- Clients au bout de la rue : **provisoire** pour le proto. Eux ne sont pas sauvés.
- **Leur déchargement** (2026-12-21, Benjamin : « il faudrait qu'elle descende et qu'elle fasse baisser la remorque ») : en reculant, ils regardent derrière et s'arrêtent ; le passager descend, va à
  l'arrière, baisse la rampe à la main, les bêtes sortent une par une jusque dans l'enclos, il referme et remonte. Le joueur les bloque : `Agacement.md`. Leur homme à terre ou la place toujours prise
  (`patience` 90 s) : ils repartent sans livrer. À terre après le déchargement : le chauffeur referme. Leur remorque (`Remorque.AUnPnj`) : le joueur ne peut ni l'ouvrir, ni la décrocher, ni en faire
  descendre les bêtes.
- **La livraison des Hill, en vrai** (2026-12-18, Benjamin : « je vois les bêtes livrées… que ça se voie visuellement » ; `LivraisonHill`, le prefab
  du vol de bêtes) : leur pick-up et sa remorque (4 bêtes depuis le 2026-12-21, la grande à 4 places : `modeleRemorque`) arrivent par la rue, entrent dans **l'allée du quai** par son bout et **reculent jusqu'au
  quai** (Benjamin : « qu'il les gare sur l'allée et pas sur la route » ; leur remorque est fixée au pick-up : il recule tout droit, `Recul`) ; le
  passager descend, la barrière s'ouvre (`QuaiLivraison.OuvertPourPnj`), les bêtes entrent droit dans l'enclos ; elles s'en vont dès qu'on ne
  les regarde plus ; le pick-up repart par l'allée, retiré au bout de la rue quand on ne le voit plus.
- **Il emballe derrière son comptoir** (2026-12-18, Benjamin : « le commerçant qui récupère les bêtes dans le carton, ça va pas du tout… derrière son
  rayon, ils viennent emballer… et les mettre en rayon ») : pour toute livraison (la tienne ou celle des Hill), Sam va à la **table d'emballage**
  contre le mur du fond (refait le 2026-12-21 : voir « Sam regarnit »).
- Essai : fenêtre « Négocier : en direct » : l'état de la vitrine et de la réserve, « Vider de 4 », « Les Hill livrent », « Un client maintenant »,
  « 2 caisses de TA viande dans sa réserve » ; son maximum caché y est écrit.

## Ses commandes : vaches, taureaux, poids (2026-12-21, en cours, Sam seul)

Boucle négocier, livrer à l'abattoir, camion, vitrine : « je suis content de la boucle », « vraiment pas mal ».

**Décidé** (Benjamin, 2026-12-21) :
- « un nombre de taureaux et un nombre de vaches », un poids par commerçant ; toujours faisable (« faut pas que ça soit random, sinon ça serait trop punitif ») et négociable.
- « un juste milieu entre ce qu'on peut livrer et un peu de défi » ; « faut pas qu'il demande exactement le nombre de bêtes qu'il peut ».
- Délai loupé : la fidélité diminue, « il faut que ça soit clair ». **REFUSÉ : la livraison à moitié** (payer ce qui est amené).
- « Chaque commerçant a plus une demande en particulier qu'un autre ». D'abord Sam seul ; les autres une fois Sam validé en jeu.
- Sam essayé en jeu : « plutôt pas mal », « dans l'ensemble c'est pas mal ». **Ensuite, à voir ensemble** : tous les commerçants possibles, chacun ses missions et ses spécificités.

**Codé, à essayer** (`CommandesCommercant`, posé sur Sam seul par le générateur ; un commerçant sans lui demande des bêtes quelconques, comme avant). Goût de Sam et
prix proposés par Claude, **pas encore validés** :

| Commande | Poids | En plus de son prix | Fréquence |
|---|---|---|---|
| Belles vaches (sa spécialité) | 550 kg | +250 $ | 30 |
| Vaches | 500 kg | | 15 |
| Vaches et un taureau (deux au plus) | 500 / 600 kg | taureau +600 $ | 30 |
| Vaches, un taureau en plus si le joueur veut | 500 / 600 kg | taureau +600 $ | 12 |
| Vaches pour demain | 500 kg | +200 $ | 6 (×4 vitrine vide) |
| Taureaux seuls (dès « Il te teste ») | 600 kg | +600 $ | 10 |

- **Combien** : *tranquille* (60 à 85 % des bêtes prêtes, 1 sur 2) ; *juste* (une ou deux de plus, que ses jeunes seront devenues à la date, 1 sur 3) ; *ambitieuse*
  (une de plus que ce qu'il aura, +100 $ par bête, 1 sur 6 : il peut la promettre, son compte de bêtes prêtes est en orange). Jamais deux ambitieuses de suite, tranquille
  après une livraison ratée, jamais plus que le maximum de sa fidélité, jamais un taureau à qui n'en a pas.
- **Négocier** : prix et jour comme avant ; vaches ET taureaux ont chacun leur − / +, un taureau s'échange contre une vache (±1), jamais moins de bêtes que sa demande.
  Le prix se discute par vache, le taureau suit ; le total est la dernière ligne du tableau.
- **L'écran : un seul tableau** (2026-12-21, Benjamin : « c'est vraiment pas lisible, il y en a partout ») : une ligne par sujet (vaches, taureaux, jour, prix, total),
  « Il veut » à côté de « Tu proposes », chaque chiffre écrit une seule fois ; la bulle ne dit plus qu'une phrase courte. Refait, à revoir en jeu.
  Colonne « Tu en as » (2026-12-21, « on pouvait checker combien de bêtes on avait ») : ses bêtes qui iront à cette date, en vert, orange ou rouge.
- **La mission compte les bêtes PRISES** (2026-12-21, « dans la mission, on voyait sur combien de bêtes le joueur a pris ») : « Livrer 3/6 vaches (500 kg) et 1/1 taureau
  (600 kg) à l'abattoir » : celles de la commande qui sont dans la remorque ou déjà dans l'enclos ; dessous, « 2 déjà livrées sur 7 ». À essayer.
- **Fermé** (2026-12-21, « je pouvais plus interagir… il faut un feedback ») : ouvert de 6 h à 22 h (`HorairesOuverture`, sur son prefab). Après, [E] : il dit « C'est
  fermé. Reviens à partir de 06:00. » (dialogue « Le commerçant est fermé », Ranch > Dialogues, Systèmes ; vaut pour tous les commerces du jeu) ; à côté de sa porte, une
  pancarte OUVERT / FERMÉ (scène d'essai : Sam et le supermarché) ; ses bêtes livrées, la mission dit « fermé jusqu'à 06:00 ». À essayer.
- **Livrer** : compté par sexe (une vache de trop ne remplace pas un taureau) ; une bête d'un sexe pas demandé : croix rouge « Taureau » ou « Vache ».
- **Délai loupé** : rien n'est payé, « Livraison ratée : la fidélité de Sam Miller baisse » en rouge.
- **K.O. sur la route** (Benjamin, 2026-12-29) : la vente est annulée, il faut renégocier ; la fidélité ne bouge pas (`PerdueEnRoute`, `LivraisonProtegee.md`).
- **Essayer** : « Livrer à l'abattoir » > SAM ME FAIT UNE COMMANDE, puis un bouton par commande. Acceptée, elle est sauvée (« Sauvegarde », à la fin).

## Les commerçants, un par un (2026-12-21) : d'abord un tableau, on code après

**Décidé** (Benjamin, 2026-12-21) : on garde ces cinq-là : Sam, le supermarché, le parc d'engraissement, le ranch du fleuve, le ranch des Reed. On commence par **le
supermarché**. « On va rien coder. J'aimerais qu'on mette tout dans un tableau et qu'on se mette d'accord sur tout. Et après, on code. »

**Le supermarché, déjà décidé** (2026-12-17) : 10 bêtes au minimum ; le même prix par bête que Sam.

**Benjamin (2026-12-21)** : « je trouve ça l'idée intéressante qu'on puisse transporter beaucoup de bêtes » ; son problème (les Hill qui ne tiennent pas parole) : « je ne vois
pas ce que c'est son problème qu'on peut résoudre » : refusé.

**Décidé** (Benjamin, 2026-12-21) :
- **Son problème : les Hill lui imposent leur nombre de bêtes.** Ils sont puissants et ils en ont plus, mais : « on vous livre ce nombre de bêtes, même si on en a plus. Et
  si vous n'êtes pas content, c'est pareil ».
- **Pas assez de bêtes : c'est au joueur de voir.** Le gérant dit son minimum ; le joueur répond qu'il n'en a pas assez (« reviens quand tu les auras »), ou **négocie quand
  même**, en voyant combien il en a dans la négociation. **Pareil partout**, Sam compris (« on fait pareil partout, pour les boutons, etc. ») : codé, à essayer (le chiffre « Tu en as » passe en rouge, les boutons restent).
- **7 jours, c'est trop long** : « sachant qu'une bête grandit en une journée ». Remplacé le 2026-12-21 par **3 jours** (« on va rester sur 3 jours et on verra ») : à juger en jeu.
- **Pas assez de bêtes pour le supermarché** : « s'il n'a pas les bêtes, ben, il n'a pas les bêtes ». Le minimum de 10 reste, le jeu ne l'adapte pas.

- **Sam garde sa commande « pour demain »**, payée un peu plus (+200 $ par bête) : « ça peut être intéressant ». Le reste : 3 jours.

**Validé sur le papier** (Benjamin, 2026-12-21 : « les tableaux, ouais, ils me vont »), puis « nickel, ça me va » pour la moitié et les trois quarts ; **codé le 2026-12-21, VALIDÉ le 2026-12-22** (« c'est bon, j'avais testé, c'est good ») :
- Sa spécialité : la quantité. N'importe quel sexe, 500 kg, 3 jours pour livrer (décidé) (en plusieurs voyages si on veut).
- Commandes : l'habituelle (10 au moins, prix de Sam) ; la promotion (14 au moins, +100 $ par bête) ; le rayon vide (10, +150 $). 3 jours pour les trois.
- **REFUSÉ : une promotion qui demande tout le troupeau** : « ça me semble beaucoup quand même. Il faudrait quand même qu'il ait du stock ».
- **Taille, validée** (« nickel, ça me va ») : l'habituelle la moitié du troupeau, la promotion les trois quarts, sauf les minimums.
- **Le code** : `CommandesCommercant` (« en gros » : `minimum`, `part`, `seulementVide` par commande ; posé par `RemplirPourLeSupermarche`). Troupeau = toutes ses bêtes, jeunes comprises, moins
  celles promises ailleurs (`NegociationCommercant.Troupeau`). Au plus 31 bêtes (l'enclos de l'abattoir en garde 36). Rayon vide : seulement quand il l'est. Jamais deux promotions de suite.
  On peut en promettre moins, jusqu'à son minimum : il enlève 5 $ par bête pour chaque bête en moins (`moinsParBeteEnMoins`, **choix de Claude, à valider**).
- **Deux commerçants servis au même abattoir** : les bêtes comptent pour les deux, le plus pressé est servi d'abord.
  **[Décidé, pas codé]** (Benjamin, 2026-12-22) : « il faudra mettre un système en place pour que chaque bête d'un commerçant compte, il faut que le jeu sache ». Chaque bête livrée est
  donc attribuée à UN commerçant, et compte pour lui seul. Remplace la règle du plus pressé, et règle le cas où le supermarché prend la bête amenée pour Sam.
  **[Choisi, pas codé]** (Benjamin, 2026-12-22 : « le B m'intéresse plus ! ») : **à l'abattoir**, le joueur décharge, puis dit à l'employé pour quel commerçant est le lot. Pas retenus : le dire
  bête par bête au lasso ; l'attribution automatique.
  **[Décidé]** (Benjamin, 2026-12-22) : « si on a 2 clients à la fois, il faudrait qu'on choisisse à qui on les livre » ; les bêtes en trop ou trop légères, « celles qui vont pas, elles ne
  rentrent pas dans l'enclos et la personne, elle le dit » ; « s'il y a un seul commerçant qui attend… il part tout seul ». **Remplacé le 2026-12-23, VALIDÉ en jeu** : plus de choix du joueur, c'est l'employé qui sait et qui compte (`Abattoir.md` « Pour qui est le lot »).
- **[Proposé, pas encore discuté]** Négocier : plus on lui en promet, mieux il paye chacune.
- Livrer au grand abattoir comme pour Sam ; le camion lui apporte des palettes ; son grand rayon se partage entre les Hill et le joueur.
- **Son problème** (`ProblemeNombreImpose`) : les Hill lui livrent 4 bêtes, pas une de plus ; le joueur lui en livre 6 (500 kg, 3 jours, à l'abattoir), **payées au prix normal**
  (décidé par Benjamin le 2026-12-21 : « il faut pas que ça soit gratuit… ça coûte trop cher » ; 1 000 $ pièce). Payées : il négocie. Délai loupé : il en reparle. Sa conversation est un graphe à part
  (`SupermarcheProbleme`, Ranch > Dialogues, Systèmes), qui remplace la sienne tant que rien n'est promis ni réglé.
- Délai loupé : comme Sam (rien n'est payé, la fidélité baisse).

**Ouvert** : le parc d'engraissement et les deux ranchs achètent des bêtes VIVANTES : elles ne peuvent pas passer par l'abattoir, « seul point de livraison ».

## Son poids minimum et sa grosse commande (2026-12-17, prix validés par Benjamin : « oui les prix me vont »)

**La grosse commande n'est plus proposée** (2026-12-17, Benjamin : « je veux seulement 1 bouton pour la négo, pas 2 ») : sa réponse est retirée du
dialogue de Sam ; le code (`PeutGrosse`, `negocier_grosse`) reste, sans utilisation.

- **500 kg par bête, à chaque livraison** (`poidsMin`). Plus légère : pas comptée dans l'enclos, elle reste au joueur. Il le dit dans sa demande, la
  carte du nombre de bêtes et l'objectif le rappellent. Il prend d'abord les plus légères de celles qui conviennent.
- **Fidèle : une grosse commande EN PLUS**, au choix du joueur : sujet « Tu prends des bêtes plus lourdes ? » (grisé avant) ; 2 ou 3 bêtes d'au moins
  620 kg (`poidsGrosse`, `betesGrosse` ; seul un taureau y arrive), 2 000 à 2 100 $ (`offreGrosse`), puis la même négociation. Chaque commande
  garde sa patience ; une seule livraison à la fois.
- Une bête « prête » = adulte ET assez lourde à l'échéance si elle mange à sa faim (`Bovin.PoidsPrevu`, herbe ou foin moyen) : mal nourrie, elle n'y sera pas.
- Essai : bouton « LA GROSSE COMMANDE » et « +1 bête trop légère » dans la fenêtre « Négocier : en direct ».

## Comment ça marche

(Les points 3 à 5 décrivent l'ancien écran de cartes, remplacé le 2026-12-18 par « Marchander » ci-dessus.)

1. **Le dialogue d'abord** (Benjamin : « il faut pas que ça lance direct le truc de négociation ») : on choisit « J'ai des bêtes à vendre. »
   parmi ses sujets ; l'action « Négocier une vente avec lui » (catégorie Commerce, pour tout PNJ qui porte `NegociationCommercant`) ouvre l'écran.
2. **Sa demande** : combien de bêtes, à quel prix, dans 3 jours. Sa 1re phrase laisse deviner ce qui compte pour lui : « Ma vitrine est vide »
   (être livré vite), « J'ai un gros banquet » (plus de bêtes), « Les Hill viennent de baisser leurs prix » (le prix, rien d'autre).
3. **L'offre** : prix, nombre, délai (1, 3 ou 7 jours). On ne promet que les bêtes qui seront prêtes.
   Sous le nombre (2026-12-17) : « Prêtes maintenant : 35 », TOUTES les bêtes du joueur (vrai total, plus « 1 / 3 » : on croyait que + ajoutait des bêtes),  déjà adultes et au bon poids (`PretesMaintenant`), vert si le compte y est.
   À droite de chaque délai : « 35 bêtes prêtes », toutes celles qui le seront à ce moment-là (âge et poids prévus) ; délai grisé si le compte n'y est pas,
   « Accepter son offre » et « Proposer » aussi.
   **Les jours sont ceux de l'horloge du jeu** (Benjamin : « est-ce que c'est les 5 minutes du jeu ou les 5 minutes réelles ? ») : « demain » =
   demain avant 18:00 (`heureLimite`, sur Sam). L'objectif dit l'heure limite (« avant demain 18:00, pour gagner 3 150 $ »), jamais un compte
   à rebours.
   **Son maximum** (2026-12-17, validé par Benjamin : refus, pas de prix réduit ; avant, 12 bêtes passaient pour 4 demandées) : Sam prend sa
   demande +1, ou +3 s'il veut plus de bêtes ; abattoir et supermarché +2 / +5 (`betesEnPlusAutrement`, `betesEnPlusMax`). Au-dessus, il dit son
   maximum (« lui : 4 à 5 » ensuite, le + s'y arrête) et ça ne coûte pas d'essai.
4. **Il refuse** : chaque refus coûte un essai. Au plus bas il dit qu'il reste à son prix parce qu'il ne connaît pas encore assez le joueur (2026-12-17) ; plus il
   est fidèle, plus il dit ce qui le gêne (tableau plus bas ; validé par Benjamin le 2026-12-16 : « c'est hyper facile de négocier alors qu'on
   est personne »). Y répondre, c'est bien négocier.
5. **Plus de patience** : un client ou un fidèle achète à son prix de départ ; les autres disent non.
6. **Livrer avec le vrai jeu** (Benjamin : « base-toi sur le gameplay actuel : comment prendre les bêtes, comment les transporter ») : [E] sur la bête,
   colonne d'actions « Faire suivre », le van (porte, place visée), puis l'**enclos de vente** du commerçant : on le vise, [E] ouvre la colonne (« Mettre Noiraude dans l'enclos »), [E] : la bête y va seule
   (`Commerces.md`, `EnclosVente`).
7. **L'enclos les compte** : l'objectif « Livrer 1/4 bêtes d'au moins 500 kg à la boucherie » suit ce qu'il y a dedans (une bête ressortie ne compte plus).
8. **Payé à la fin, d'un coup** (Benjamin : « il touche l'argent une fois qu'il a réussi la mission ») : le compte y est, l'heure limite ne compte plus,
   l'objectif devient « Retourner voir Sam » ; il dit « Elles sont toutes là. », on répond « Marché conclu. », il prend les bêtes et paye tout.
   Le compte n'y est pas à la fin du délai : **rien n'est payé**, les bêtes restent au joueur dans l'enclos, la fidélité baisse.

Une bête « prête » = adulte et assez lourde, ou qui le sera dans le délai (`MinutesAvantAdulte`, `PoidsPrevu`).
Le compte suppose qu'on reste éveillé jusqu'à minuit : une nuit sautée ne fait pas grandir les bêtes (règle du jeu, `Systeme.md`).

Fermer l'écran ([E], Échap) ne remet rien à zéro : la même demande et la même patience attendent.

## La fidélité

| | Points |
|---|---|
| Accord, patience intacte | +1 |
| Accord, patience entamée (ou son prix de départ après un refus) | +½ |
| Son offre acceptée sans négocier | 0 |
| Négociation ratée | −1 |
| Livraison en retard | ce que la négociation avait donné est repris, et −1 |

Niveaux : il te teste à 2, client à 6, fidèle à 12 (une avance de 3 au-dessus). Par niveau (FICTIF) :

| | Il s'en fiche | Il te teste | Client | Fidèle |
|---|---|---|---|---|
| Son offre ($ par bête ; +200 $ le 2026-12-28, avec l'accord de Benjamin : une adulte achetée au marché ne se revend plus à perte) | 1 200-1 300 | 1 250-1 350 | 1 300-1 400 | 1 350-1 450 |
| **Essais** | 2 | 2 | 3 | 3 |
| **1er refus** | compte | compte | gratuit* | gratuit* |
| **Quand il refuse** | « Je reste à X $. Je ne te connais pas encore assez. » | ce qui le gêne, sans chiffre | exactement ce qu'il veut | pareil |
| **Au plus, en plus par bête** | 50 $ | 100 $ | 200 $ | 400 $ |
| Dont sans rien en échange | 0 | 0 | 60-100 | 150-250 |
| Bêtes demandées | 3-4 | 4-5 | 5-6 | 6-7 |

\* sauf prix exagéré (plus que son maximum). Le maximum s'obtient en lui donnant ce qui compte : pressé, livrer demain ; il en veut plus, 3 bêtes
de plus (un tiers chacune) ; il ne regarde que le prix : il monte, au hasard, de la moitié à tout son maximum. Réglages : `humeurs` sur Sam.

Simulé : en comprenant sa phrase et en demandant peu, fidèle en 13 ventes environ ; en proposant au hasard, 88 % de ventes perdues au premier
niveau, jamais fidèle ; en acceptant toujours son offre, jamais fidèle non plus. Les − / + du prix vont de 10 en 10.

## Le contrat d'un client fidèle (2026-12-17, à l'essai)

Benjamin : « quand on a fidélisé un client, ça n'a plus de sens de négocier », « on pourrait fixer un prix et après c'est lui qui négocie »,
« fixer son prix, nombre de bêtes par semaine ; faut trouver un bon rythme ». Code : `ContratCommercant` (la suite de `NegociationCommercant`),
`MessagesContrat`. Chiffres FICTIFS.

1. **Fidèle**, « J'ai des bêtes à vendre » ouvre la dernière négociation : le prix, les bêtes **par semaine**, et en **1, 2 ou 3 livraisons**. Son
   propre écran (ci-dessous), mêmes règles (patience, maximum, ce qui compte pour lui : des livraisons fréquentes, plus de bêtes, ou le prix). On peut promettre plus
   que ce qu'on a. Raté : rien de perdu, il en reparle le lendemain ; ce jour-là, on peut encore lui vendre comme avant.
2. **Les jours sont fixes** : vendredi ; mardi et vendredi ; lundi, mercredi et vendredi, avant 18:00. La 1re au plus tôt après-demain. Chaque
   livraison est un objectif ordinaire, payée à la livraison ; la suivante ne s'ouvre qu'une fois le jour de la précédente passé.
3. **Il écrit au téléphone** à la 2e livraison, puis toutes les 2 ou 3 : environ 40 % de bêtes en plus, payées 100 à 200 $ de plus pièce (toute la
   livraison), ou 40 % en moins. « Accepter » / « Refuser » dans la conversation ; sans réponse, rien ne change. Dire oui à « moins » : +½.
   **Décidé (2026-12-22)** : « on part sur des vaches et des taureaux fixés à la signature » : tant de vaches et tant de taureaux par semaine, chacun son poids et son prix (le taureau +600 $), les mêmes chaque semaine, répartis sur les livraisons ; jamais de taureau demandé à qui n'en a pas ; le supermarché reste sur « des bêtes » en grande quantité. Pas retenu : une demande qui change à chaque livraison (on ne peut plus prévoir son élevage).
   **Codé (2026-12-22), à essayer**, Sam seul (`ChoisirLesTaureaux`, `LaLivraison`) : la part de taureaux suit SON troupeau (2 taureaux sur 10 bêtes : 2 par semaine sur 10 ; que des taureaux : que des taureaux), et le joueur peut en échanger un contre une vache, dans un sens ou dans l'autre. Vache 500 kg, taureau 600 kg. Quand Sam écrit pour changer une livraison, ce sont les vaches qui changent. Un contrat déjà signé avant reste en « bêtes ».
   Feuille à signer (`MenuContrat`) : une ligne vaches, une ligne taureaux, chacune ses − / + ; sous le prix de la vache, celui du taureau.
4. **La fidélité** ne baisse que si une livraison manque (−1, il écrit) ; à l'heure +½, contrat signé +1. Sous « fidèle » : contrat rompu, il écrit.

**Son prix maximum** (« il faut qu'il dise le max pour qu'on puisse négocier ») : un prix au-dessus, il donne son chiffre, et la feuille le garde
(« il propose 1 200 $, 1 600 $ au plus », le + s'y arrête). Le refus coûte sa patience comme avant. Vaut aussi dans une vente normale, en paroles, dès
qu'il « dit tout » (client, fidèle) ; avant, il reste sur son prix.

**L'écran : une feuille à signer** (`MenuContrat`, « une autre interface pour comprendre que c'est important et que c'est un contrat ») : le papier à
droite, le client en vrai à gauche, sa parole et sa patience dessous. Une fois d'accord, les valeurs ne bougent plus : **il signe, puis le joueur
signe** (`NegociationCommercant.Signer`), et la feuille est tamponnée. Rien ne commence avant la signature du joueur ; fermée avant, la feuille
l'attend, déjà signée par le client. **Le joueur trace sa signature lui-même** à la souris sur sa ligne dorée
(« laisse le joueur signer », `SignatureALaMain`), puis « Recommencer » ou « Signer ». `SignatureDessinee` : celle du client, d'après le nom. `BoutonMaintenu` : − / + gardés appuyés vont vite.
`MenuNegociation.Ouvrir` y mène tout seul.

| | Bêtes par semaine | Au plus |
|---|---|---|
| Sam | 10-12 | +2, ou +4 s'il en veut plus |
| Abattoir | 16-18 | +3 / +6 |
| Supermarché | 24-28 | +3 / +6 |

Une semaine = environ 80 min réelles (un jour : 11 à 12 min du réveil à minuit). Sous contrat : pas d'autre vente avec lui, ni de grosse commande.
Essai : « TOUT LANCER : le contrat d'un client fidèle » (Sam fidèle, l'écran ouvert).
**Sauvé** depuis le 2026-12-22 (« Sauvegarde », à la fin). Plus tard, idées de Benjamin : automatiser les livraisons ; les Hill.

## Le code

- `ProblemeCommercant` (base : accepté, réglé, l'objectif ; sur le prefab du PNJ) et `ProblemeBetesMaigres` (Sam : `poidsMin`, il va à l'enclos et
  en revient). Un autre problème = une classe de plus. Dialogue : `probleme_etat`, `probleme_accepter`, `probleme_regler`, @ProblemeDemande,
  @ProblemeManque (`DialoguesProbleme`). Pas de `ProblemeCommercant` sur un PNJ : il négocie tout de suite.

- `Negociation` : les règles d'une négociation (ni écran, ni scène). `NegociationCommercant` (sur le **prefab** du PNJ) : **tous les chiffres**
  (inspecteur), la fidélité, la vente à livrer, le journal.
- `MenuNegociation` : l'écran. Le vrai PNJ reste visible (la caméra se tourne vers lui, pas de flou) ; `SigneDeTete` : il dit oui ou non de la
  tête, et baisse le front quand il s'agace (son visage ne change pas). Un seul petit bloc en bas (refait le 2026-12-16 : « le texte est
  énorme ») ; tailles en **1600 × 900**, l'échelle du HUD des scènes générées (pas 1920 × 1080), textes de 15 à 20 comme le dialogue.
- `DialoguesNegociation` : `nego_etat` (libre / attend / livre / retard), `negocier`, `negocier_grosse` (possible : `nego_grosse_possible`), `nego_conclure`, @NegoReste. Dialogue :
  `NegocierSamMiller`.
- La livraison est dans `NegociationCommercant` (`Compter`, `Conclure`, l'objectif) : rien de propre à l'essai.
- L'essai seulement : `EssaiNegociation` (les bêtes de départ, l'heure de départ, la vitesse, les bêtes ne meurent pas de faim,
  le journal de chaque bête). Les bêtes fictives de la 1re version : retirées (copie `Sauvegardes/Negociation-betes-fictives-2026-12-16/`).
- `Editor/Outils/SceneEssaiNegociation.cs` : la scène `Scenes/Essais/NegociationBoucherie.unity`, Sam (`PnjEssai_SamMillerNego`), la fenêtre.

## L'essai

**Au départ, 8 bêtes pour tout essayer** (2026-12-17, Benjamin : « pour que je debug ») : 2 veaux, 5 bêtes de 505 à 540 kg, 1 trop légère (350 kg) ;
`troupeauDebug` sur « Essai de la négociation ». Les autres bêtes s'ajoutent avec les boutons : plus
rien ne s'ajoute tout seul quand Sam fait une demande (2026-12-17, Benjamin : « enlève l'ajout automatique »).
**Deux granges côte à côte**, chacune avec sa brouette : foin moyen (jaune) et foin de qualité (vert).

**Un seul pâturage** (niveau 2, 8 places) au sud de la rue depuis le 2026-12-16, avec le fumier (`Fumier.md`).
« Outils et debug » > **Mettre les bêtes dans la remorque** (2026-12-19) : la même scène, une fenêtre avec deux boutons, « À PIED » et « À CHEVAL ». Chaque appui
relance le Play à zéro : John dans le pâturage, le lasso en main, le pick-up et la remorque de 4 places ouverte, rampe à 7 m devant la barrière
(`PlaceDevantLaBarriere`). Journal `Logs/Tests/troupeau.txt`. Remorque pleine ou trop loin : « La négociation, en direct » > Autres essais.

« Outils et debug » > **TOUT LANCER : négocier avec la boucherie** (la scène se reconstruit la 1re fois). Fenêtre « Négocier : en direct » :
passer à un niveau, ce qui compte pour lui, jusqu'où il irait, finir le délai, vitesse ×1 / ×3 / ×6. L'horloge
tourne comme en jeu (un jour = 15 min) ; la maison au nord-ouest a un lit pour passer la nuit. Granges
compactes pleines de foin et brouettes devant les pâturages ; l'eau de ton pâturage se remplit toute seule. Une bête de
510 kg est déjà au pâturage au départ (Benjamin : « les chiffres on verra plus tard ») ; bouton « +1 bête assez lourde » pour en avoir une autre.
Journal : `Logs/Tests/negociation_boucherie.txt`.

## Les deux gros acheteurs (2026-12-17, à essayer)

Benjamin : « un commerce qui demande plus de bêtes et un supermarché qui demande minimum 10 bêtes », « des pâturages avec des bêtes ».
La scène fait 300 × 110 m ; tout est le long de la même rue, à l'est de Sam (`Editor/Outils/SceneEssaiCommerces.cs`).

| | Bêtes demandées, par niveau de fidélité | Poids | Offre de départ | Enclos |
|---|---|---|---|---|
| Sam | 3-4 / 4-5 / 5-6 / 6-7 | 500 kg | 1 200 à 1 350 $ | 12 places |
| Abattoir | 6-7 / 7-8 / 8-9 / 9-10 | 350 kg | 650 à 800 $ | 14 places |
| Supermarché | 10-11 / 11-12 / 12-14 / 14-16 | 500 kg | 1 200 à 1 350 $ | 20 places |

- L'abattoir comme commerce du milieu : choix de Claude (il est déjà dans le jeu), avec son seuil (350 kg) et son prix de mission 1★ (650 $) ; le
  reste est FICTIF. Chiffres sur leurs prefabs (`PnjEssai_AbattoirNego`, `PnjEssai_SupermarcheNego`).
- **Le supermarché paye le même prix par bête que Sam** (décidé par Benjamin le 2026-12-17 : « on garde le même prix ») : il rapporte plus parce qu'il en prend plus.
- **Pas de problème à résoudre** pour eux (à trouver avec Benjamin), pas de grosse commande : ils négocient tout de suite.
- **Plusieurs ventes en même temps** : un objectif par commerçant ; une bête promise à l'un n'est plus « prête » pour l'autre.
- **Deux pâturages pleins** : 18 bêtes de 505 à 560 kg (niveau 4) et 12 de 360 à 470 kg (niveau 3) ; eau et foin s'y remplissent tout seuls,
  pas de fumier. Le camion est garé à côté.
- Fenêtre « Négocier : en direct » : un bouton par commerçant (John devant chez lui) ; les boutons du quai et du remplissage suivent celui choisi.

## La progression avec les bêtes (2026-12-16, à essayer)

« Outils et debug » > **TOUT LANCER : la progression avec les bêtes** : sa propre scène depuis le 2026-12-16
(`Scenes/Essais/ProgressionBetes.unity`), la même que la négociation avec quatre pâturages au sud de la rue. Le 4e pâturage est celui de la
négociation. Scène : `Editor/Outils/SceneProgressionBetes.cs` ; au Play : `EssaiProgressionBetes`.

**Rangée comme un tableau** (2026-12-16, Benjamin : « plus explicite, qu'on comprenne avec l'évolution ») : une bande par étape (l'étape 1 à
gauche depuis la rue), un grand panneau au bord de la rue (étape, « 3 → 8 bêtes », prix), puis trois rangées de couleur dans le même ordre,
Bêtes, Foin, Eau, et le pâturage. Les objets se rangent d'après leur taille mesurée ; la pancarte est à côté de l'objet : prix et ce qu'il change.

| | Étape 1 | Étape 2 | Étape 3 | Étape 4 |
|---|---|---|---|---|
| Bêtes | lasso | pick-up + van (2), cheval, selle | pick-up + grand van (4) | (rien de nouveau) |
| Foin | grange, brouette ; petit râtelier | grange, brouette moyenne ; grand râtelier | grange, quad ; grand râtelier | grange, brouette de l'employé ; grand râtelier |
| Eau | source, seau, bonbonne ; abreuvoir simple | source ; double | source, voiture citerne ; relié à la source | source, employé ; double + source |
| Pâturage | niveau 1 (3 bêtes) | niveau 2 (8) | niveau 3 (12) | niveau 4 (18) |

- Réserves à 40 % au départ, rien ne se remplit tout seul (dans la négociation seule, l'eau du 4e pâturage se remplit toujours). L'employé est
  embauché, réglé et payé par l'essai. Lancée par la négociation, la scène ne peuple que le 4e pâturage.
- Journal : `Logs/Tests/progression_betes.txt` (eau, foin, soif, faim toutes les 30 s ; réglage et activité de l'employé).

## Livrer : à pied ou au quai (2026-12-17, à l'essai)

Benjamin : mener les bêtes à pied « c'est pas fun », la livraison « n'est pas agréable surtout quand on a plus de bêtes ».
- **Le quai** (`QuaiLivraison`, côté est de l'enclos de Sam, 28 m d'allée) : se garer devant suffit (2026-12-20, à l'essai) : l'arrière à 12 m ou moins de la
  barrière, 5 m de côté et 60° au plus (`distanceGaree`, `decalageGaree`, `angleGaree`) : lampe verte ; les pneus l'arrêtent à la barrière. Arrêtée à côté : les écarts sont dans le journal. Bouton rouge de la remorque (celui du quai est supprimé, 2026-12-23) : les bêtes descendent droit dans l'enclos,
  toutes ou une. On ne monte pas de bêtes à quai.
- **À pied** : rien ne change (elles suivent, [E] sur l'enclos).
- **Sam vient** (`ReceptionCommercant`) : il sort quand des bêtes arrivent à moins de 32 m de l'enclos ; le compte bon, il vient au joueur à
  pied et ouvre son dialogue ; il paye là. Un son par bête comptée.
- **Décharger** (2026-12-20, étapes validées par Benjamin, à essayer) : le joueur se gare, ouvre LUI-MÊME la porte (fermée : les lignes du bouton sont grisées),
  bouton rouge : les bêtes descendent **une par une** (la caisse se soulève à chacune) et vont seules dans l'enclos, en passant devant la barrière
  (`QuaiLivraison.CheminVers`). Garée près de l'enclos mais pas devant le quai (12 m, livraison attendue) : elles y vont par le devant (`Remorque.EnclosDArrivee`).
- **Sam reçoit à la barrière** (`ReceptionCommercant`) : des bêtes en remorque à moins de 60 m : il va à la barrière, se
  tourne vers chaque bête qui passe ; le compte bon et plus aucune bête en route : il referme, vient au joueur et paye. **Il n'ouvre pas** (essai de Benjamin :
  garé à 12 s, ouvert par Sam à 25 s, « le joueur va pas comprendre ») : la barrière s'ouvre seule dès qu'une remorque est à 20 m, ou le joueur à 12 m s'il
  a une livraison à faire ici. **Payé, la conversation se ferme** après sa phrase (`PresentateurDialogueRanch.FinirApresReplique`) : pas de « Autre chose ? ». Le code vaut pour tous les commerçants qui ont un quai.
- **Il emmène les bêtes vendues** (`ArriereBoutique`, `BovinConvoi`, 2026-12-20, à essayer ; Benjamin : « comment elles vont au commerce ») : payé, Sam
  ouvre un **portillon à l'arrière de l'enclos** (`PortillonEnclos`), les bêtes le suivent à la file (3,2 m d'écart) et entrent une par une, juste en face, dans l'**arrière-boutique**
  (créée au lancement contre le mur du fond ; porte coulissante, cloison : on ne voit pas la suite ; mur invisible : le joueur n'y entre pas). Le 1er chemin, par la rue,
  prenait 46 s (« un grand détour »). Il referme tout, rentre par devant, emballe et remplit
  sa vitrine. Vendues, elles ne sont plus au joueur : ni lasso, ni [E], ni sauvegarde. Sans vitrine : elles s'en vont au paiement, comme avant. 150 s au plus.
- Debug : « Me mettre dans l'allée du quai, prêt à reculer » ; le bouton « DÉCHARGER CHEZ SAM » (fenêtre « Mettre les bêtes dans la remorque »).

**Essai de Benjamin (2026-12-17, abattoir, 8 bêtes en 2 voyages, 6 min 50)** : « pas encore convaincu sur le point de livraison ». Le journal dit :
1er voyage déchargé dans un autre enclos que celui de l'abattoir (rien compté ; 4 bêtes à recharger, environ 2 min perdues) ; 4 arrêts sur 6 entre 6 et
10 m du quai, barrière déjà ouverte ; à quai une seule vraie fois (bêtes comptées 22 s après). Codé ensuite : caméra et radar de recul (`Vehicules.md`),
le poids dans la colonne (`Bovin.NomEtPoids`). Proposé, pas décidé : le nom de l'acheteur en grand sur son enclos.

## Pas encore

- **Sauvegarde** : voir la fin de cette fiche.
- Pas relié à la renommée ni aux Hill.
- Le van prend 2 bêtes : une demande de 6-7 bêtes (fidèle) = 3 ou 4 voyages. Mesuré le 2026-12-16 : 4 bêtes en 206 s. **À l'essai
  (2026-12-17)** : remorques de 4, 8 et 12 places garées à l'ouest du pick-up, à accrocher en reculant ; fenêtre « Négocier : en direct » : un
  bouton par taille (l'accroche tout de suite, l'autre retourne à sa place), et « La remplir tout de suite » (`EssaiNegociation.ChangerRemorque`, `RemplirRemorque`). Prix et vente : à décider.
- Son enclos dans l'essai : 14 × 10 m, 12 places (le prefab `EnclosVente` n'en a que 5 : à agrandir pour la vraie partie). On ne promet pas plus
  de bêtes que son enclos n'a de places.

## Sauvegarde (2026-12-22, VALIDÉE en jeu : « ça fonctionne »)

Benjamin : « il faut qu'on sauvegarde les contrats, c'est très important ». `SauvegardeNegociation.cs`, dans `Sauvegarde.Partie.negociations` (vide : partie d'avant, rien ne change). Chaque commerçant est retrouvé par le nom de son objet.

- **Sauvé** : le contrat et ses livraisons finies (jour, bêtes, payé, faite ou manquée), la vente à livrer (et ce que l'abattoir a déjà reçu), la fidélité, le jour avant lequel il ne négocie plus, son problème (accepté, réglé ; la mise : où est l'argent), ce qu'il a écrit au téléphone et les réponses.
- **Pas sauvé** : une négociation pas finie, ou un contrat d'accord mais pas encore signé (on recommence) ; sa vitrine, sa réserve et la tournée du camion.

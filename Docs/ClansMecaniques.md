# Les clans dans le jeu : ce que le joueur gagne et perd

## ★ LE JEU — CE QUI EST VALIDÉ PAR BENJAMIN (2026-11-12) ★

> **2026-12-21 : la vision d'ensemble est maintenant dans `Vision.md`, qui fait foi.** Ce qui la contredit ici ne compte plus
> (notamment : Corrompre n'est plus un pilier ; pas un jeu fait de missions ; les clans sont en réflexion, on se concentre sur les Hill).

**Seul ce bloc fait foi.** Tout ce qui suit (à partir de « Décidé avec Benjamin ») est le BROUILLON de la discussion : des idées
proposées, dont beaucoup ont été changées ou refusées depuis. En cas de doute, ce bloc a raison.

### Le but du jeu
- Le joueur part de **rien** (le petit ranch de Stanley) et veut **devenir le boss de toute la ville** de Beckwood.
- Le jeu **ne s'arrête pas** quand la dette est payée : la dette n'est qu'un petit début.
- **Pas d'histoire** (validé le 2026-11-14 : « je ne veux pas faire une histoire : beaucoup de travail, beaucoup de dialogues ; juste des
  missions, et selon les choix il y a des conséquences ; le joueur peut grossir, tout simplement ») : un jeu ouvert, fait de **missions**
  (écrites) et de leurs **conséquences** (respect, renommée, argent…) ; le joueur grandit à son rythme.

### Les clans
- **Hill** (la ville : police, mairie, commerces, rodéo), **Reed** (le désert, une boutique en ville : REED FEED & SUPPLY, la casse),
  **Fox** (l'immobilier : toutes les résidences, l'agence, la villa). Territoires tracés sur la carte (`Clans.md`).
- **C'est le joueur qui va vers les clans** : il n'est personne, il va voir leur contact et demande du travail ; il fait ses preuves.

### La notoriété
- Une valeur **par clan**, de −100 à +100 (0 = inconnu), une seule barre (`StatutSocial.md`).
- **Jamais automatique** : acheter, vendre, travailler normalement ne compte pas. Seuls les **choix** du joueur la font bouger.
- **Aider un clan fait baisser chez son rival** (Hill et Reed sont rivaux ; les Fox sont détestés des deux autres). On peut donc être
  bien avec **deux** clans, et le troisième est contre soi.

### Respect des clans et renommée : deux mesures (validé le 2026-11-14)
- Benjamin : « au départ, je voulais que le joueur soit puissant, connu selon ses choix ; ensuite s'est ajouté le respect des clans ».
- **Le RESPECT** (un par clan, −100 à +100 ; ce que le code appelle aujourd'hui « statut social ») : ce que CE clan pense de lui. Il
  monte en travaillant pour lui, baisse chez son rival. Il donne les **avantages de ce clan** (paliers, ci-dessous).
- **La RENOMMÉE** (une seule, 0 à 100 ; pas encore codée) : à quel point toute la ville le connaît, sa puissance ; « c'est ce que tu
  possèdes » (Benjamin). **Ses avantages** (validés le 2026-11-14 : « tout me plaît ») : acheter plus gros (commerces, grands terrains,
  la banque) ; des portes qui s'ouvrent (les chefs le reçoivent directement, de plus grosses missions mieux payées) ; plus de crédit, à
  meilleur taux ; ses produits achetés un peu plus cher (« c'est de chez lui ») ; plus d'hommes et de meilleurs employés veulent
  travailler pour lui ; un témoin qui le reconnaît fuit ou s'en fiche plus souvent. **Le revers** : plus il est connu, plus les clans
  qui le détestent le surveillent, plus grosses sont les descentes.
- **Acheter un commerce** (validé : « les Hill ont presque toute la ville, c'est nul de devoir être bien vu d'eux pour la banque ») :
  la **renommée** décide SI on peut (plus c'est gros, plus il faut être connu) ; le **respect** du clan propriétaire décide seulement du
  **PRIX** (allié moins cher, ennemi beaucoup plus cher), comme les terres des Fox. (Remplace « argent ET notoriété chez le clan ».)
- **D'où vient la renommée** (validé, 4 familles ; jamais du travail de tous les jours) : les **clans** (missions, dette effacée ou
  rachetée : respect + renommée) ; **son empire** (terrains, ranchs, commerces, hommes embauchés, gros troupeau) ; les **exploits
  publics** (rodéo, compétitions, la meilleure bête de la foire) ; les **coups** qui se savent (vol, bagarre : la victime lui en veut).
- Proposé, pas validé : 5 paliers (Inconnu 0, Un nom 20, Quelqu'un 40, Une figure 60, Le boss 80) ; des pertes quand il est humilié
  (saisie, arrestation, mission ratée) ; les chiffres de chaque source.

### Les avantages de chaque clan (quand il apprécie le joueur)
| Clan | Avantages |
|---|---|
| **Hill** | la **protection** : les descentes des autres clans sont réduites (ex. 2 par semaine → 1) ; de **petites réductions en ville** (vêtements…) |
| **Reed** | **foin, grain, véhicules et armes moins chers** (une remise, rien à rembourser) |
| **Fox** | **terres moins chères** (agence des Fox, codé : −25 % apprécié, −40 % allié) |

### La dette (le début du jeu)
- Le joueur commence avec une **dette envers les Hill**, à payer **chaque semaine à la banque**. Il **choisit** de payer ou non.
- **Codé le 2026-11-13** (`Dette.md`) : banquier + dialogue ; échéance manquée = reportée sur la suivante + 10 % de pénalité ajoutée
  à la dette (saisies de bêtes : plus tard).
- **S'il ne paie pas** : la **dette grossit** (pénalités) et les Hill viennent **prendre des bêtes** (leur valeur est retirée de la
  dette). **Jamais son terrain** (il n'en a qu'un).
- **Les chiffres (validés le 2026-11-13)** : dette de **4 800 $**, **1 600 $ par semaine**, donc **3 semaines**. Une journée = **15 min**
  réelles (semaine = 105 min). Calcul depuis le tableau Google (`equilibrage_ranch`, séquence Rythme) : 1re semaine ≈ 2 590 $ nets
  gagnés, puis 30 $/min aux œufs (≈ 3 150 $/semaine). Après l'échéance de la 1re semaine, il reste juste de quoi monter le poulailler
  au niveau 3 avec 6 poules, sans le pâturage. Taureau passé de 5 à 25 min d'élevage dans le tableau (207 → 39 $/min).
- **Les Fox peuvent racheter la dette** : ils la paient aux Hill ; en échange, le joueur leur doit **des services sur un temps donné**
  (ex. 6 services en 8 semaines). **Refuser ou oublier, c'est pareil** : chaque service non fait à la date fait **perdre beaucoup de
  notoriété chez les Fox**. **Pas d'interdiction, pas de minuteur** : il peut toujours acheter des terres aux Fox, mais **plus cher**
  tant qu'il est mal vu (le prix suit son statut ; codé : mal vu +50 %, ennemi +100 %).
- **Les Reed peuvent effacer la dette** (2026-11-14, Benjamin : « les Reed peuvent demander au joueur de voler une voiture pour eux à un
  résident dans la ville, et ils effacent la dette du joueur »). **Une seule voiture efface TOUTE la dette** (validé le 2026-11-14 : un
  gros coup risqué, contre les 6 services sur 8 semaines des Fox). **C'est le joueur qui le demande aux Reed** (validé le 2026-11-14 :
  « comme avec la secrétaire des Fox ») : il va voir leur contact et demande de l'aide pour sa dette. **Le vol ne coûte que s'il est
  vu** (validé le 2026-11-14) : sans témoin, la dette disparaît, Reed en hausse, rien d'autre ; un témoin le voit → il appelle le
  shérif (qui arrive) et les Fox le détestent plus. Le risque est dans la façon de voler. Les chiffres (Reed +, Fox −) : à décider.
  **Le vol** (validé le 2026-11-14) : les Reed **désignent une voiture** (devant une maison des résidences tirée au hasard, comme la
  mission des Fox) ; il l'**ouvre** (un petit geste, plus long et plus risqué de jour) et la **ramène au chef des Reed** (changé le
  2026-11-14 : plus la casse ; deux objectifs, « Voler la voiture » coché en montant dedans, puis « Ramener la voiture au chef des
  Reed ») : le chef la prend, la dette est effacée. **Chiffres** (validés le 2026-11-14, revus le même jour) : Reed +5 à la livraison ; vu par
  un témoin : Fox −10. Le chef conseille la nuit (le soir, la plupart des habitants sont chez eux, pas tous). **À travailler ensemble**
  (Benjamin, 2026-11-14) : ce que coûtent les missions pas faites, et ce que veulent dire le statut et le respect chez chaque clan. Codé : `VolReed.md`, témoins : `Loi.md`.
  (Le « une nuit à la banque avec eux » du brouillon plus bas n'a jamais été validé : remplacé par ceci.)

### L'empire : acheter, puis devenir le boss
- **Acheter un commerce** : l'argent + assez de **renommée** ; le **respect** du clan propriétaire change seulement le prix (2026-11-14,
  voir « Respect des clans et renommée »). **Toujours à vendre** (validé le 2026-11-14 : « le jeu, c'est d'avoir un gros empire et de le
  grossir ») : pas d'occasion à attendre. Les chiffres (seuils, prix) : à faire avec Benjamin, il ne les a pas encore.
- **Un commerce possédé (validé le 2026-11-29, « que ça rapporte de l'argent, ça c'est sûr »)** : il **rapporte de l'argent** chaque
  semaine, plus **les avantages de sa boutique** ; et il a un **inconvénient** : **on peut attaquer tes commerces**, et si tu ne les
  défends pas, **tu perds de l'argent** (« posséder et défendre en même temps »). La boucle visée : **Gagner → Posséder → Défendre**, le
  joueur passe de « je fais » à « je fais faire » puis « je décide ». Encore à trancher : posséder une boutique (vêtements…) ne doit pas
  tuer l'enjeu de ce qu'elle vend (piste de Benjamin : très chère, beaucoup d'heures de jeu) ; qui attaque, pourquoi, comment on défend.
  Pas de racket par dialogue (« un dialogue qui dit “paie-moi”, c'est pas fun ») : une attaque se JOUE, comme le vol des Hill.
- **Les armes tuent (validé le 2026-11-29)** : « malheureusement, il faut que ça tue », mais « intelligemment » : les conséquences
  (shérif, police, tuer un habitant…) sont à concevoir. **Le joueur a ses hommes** qui protègent ses commerces : au fil du jeu, il gagne
  du respect, se sent puissant, a de la protection, peut acheter. La boucle doit aller vers ça. Comment on défend : à trouver.
- **Qui attaque (validé le 2026-11-29, « ça me paraît solide »)** : un clan **te protège quand tu le sers, t'attaque quand tu le
  gênes** (ton respect chez lui) ; comme aider l'un fâche son rival, **il y a toujours un clan contre toi**, choisi par tes alliances ;
  plus ta renommée monte, plus ses attaques sont grosses. Chaque clan attaque selon ce qu'il veut (proposé : Hill cassent en ville, Fox
  pressent pour racheter à bas prix, Reed braquent et volent). Mais Benjamin : **« il faut que la ville soit vivante ; les clans ne
  font rien, on ne peut rien faire avec eux »** : c'est le manque principal.
- **L'image du jeu (validée le 2026-11-29, « c'est ce que j'ai en tête »)** : chaque clan donne ce dont on a besoin pour grossir —
  **Fox : acheter** (terres, maisons, commerces), **Reed : des hommes et des armes**, **Hill : la loi** (le shérif ferme les yeux, la
  banque prête) ; toujours un clan contre soi, qui attaque son territoire. Boucle : gagner → acheter (il faut un clan) → servir un clan
  (son rival se fâche) → le rival attaque → défendre (hommes, armes, loi : encore un clan) → plus gros. Manque encore (Benjamin) : un
  **dilemme** dans la production et la vente (« je vendais mes œufs, j'attendais : pas de contrainte ») ; pousser « défendre ».
  Prochaine étape proposée : un **petit prototype jouable** d'une défense de commerce.
- **Défendre = le RACKET (validé le 2026-11-29)** : les hommes du clan du quartier viennent réclamer leur part chaque semaine ; payer ou
  refuser ; refusé, ils annoncent quand ils reviennent te punir, chaque clan à sa façon (Hill « inconnus » la nuit, Reed qui cassent).
  **Pas les Fox** (corrigé le 2026-11-29, Benjamin : « on n'en a jamais parlé » ; j'avais ajouté de moi-même des Fox qui font fuir les
  clients et proposent de racheter : retiré).
  **Jamais de boutique fermée** (Benjamin : « ça pénalise trop »). **Les employés défendent** (le ranch ET les boutiques), et, **à
  partir d'un seuil de renommée, le joueur peut ARMER ses employés** (le même seuil pour le ranch et les boutiques) ; un commerçant
  armé **ne démissionne pas** quand on le rackette. Le seuil et le détail des armes : plus tard (système des armes).
  **Changé le 2026-11-29 : on arme un employé selon SA LOYAUTÉ** (« le seuil de loyauté, c'est le mieux »), plus la renommée : on
  n'arme que quelqu'un de fidèle ; la loyauté monte (payé, défendu avec lui) et baisse (pas payé, laissé seul face au racket) ; plus
  tard, un employé peu loyal pourra trahir. **La défense n'est pas encore bonne (Benjamin : « A, B et C, tout l'ensemble »)** : le
  combat lui-même, la situation (pas de tension, pas de scène), le rythme. À retravailler ensemble.
- **LA SCÈNE DU RACKET, validée le 2026-11-29 (« on peut partir sur ça »)** ; Benjamin : « l'IA est trop lente, trop calme ; fais
  quelque chose de propre ». Ils sont **pressés et sûrs d'eux** (marche ~2 m/s, ils courent dès que ça chauffe, regardent toujours
  quelqu'un). 1. **L'arrivée en voiture** (s'arrête net, portières) ; joueur loin : message de l'employé « Patron, ils sont là ».
  2. **Des rôles visibles** : le chef au comptoir face à l'employé, le gros bras collé à l'employé, le guetteur à la porte qui fixe le
  joueur. 3. **Le face-à-face** (dialogue du chef dès que le joueur entre) : la tension monte seule s'il tarde (le gros bras bouscule
  l'employé, le guetteur s'approche) ; payer (ça retombe) / tenir tête (marche s'il est connu ou si l'employé est armé : ils reculent en
  promettant de revenir) / refuser sèchement ou frapper (bagarre). 4. **La bagarre** : les trois foncent ensemble ; s'il prend le dessus,
  l'un s'en prend à l'employé ; tous au sol : défendu (ils reviendront plus nombreux) ; joueur au sol : caisse vidée, ils repartent en
  voiture. 5. **L'employé armé** : il sort son arme, tout se fige, le chef : « Doucement… on repassera quand ton patron sera là », ils
  reculent sans le quitter des yeux. 6. ~~Les Fox~~ : **RETIRÉ le 2026-11-29. LES FOX NE RACKETTENT JAMAIS LES BOUTIQUES** (Benjamin : « les Fox
  ne vont jamais aller voir les boutiques et demander de l'argent ; on n'en a jamais parlé ; il faut l'enlever »). Le racket : Hill et
  Reed seulement.
  Tout mesuré dans le journal (vitesses, temps). Hors de ce morceau : le ressenti du combat, les vraies armes (Benjamin va donner un
  pack d'armes).
- **Décidé le 2026-11-29 (la suite)** : les **armes plus tard** (un vrai petit système avec le shérif, gros morceau) ; on avance **petit
  à petit**, dans une **scène d'essai** pour prototyper : **d'abord seulement ACHETER un commerce** (« il faut que ce soit satisfaisant
  et bien dans la boucle »), ensuite défendre.
- **L'achat d'un commerce (en conception, 2026-11-29)** : déroulé proposé : repérer (pancarte « À VENDRE » sur la façade) → visiter →
  la fiche (prix, recette par semaine, clan du quartier, ton prix selon ton respect) → signer → les clés en main → **ton nom sur la
  façade** (le moment de puissance) → la première recette à vider. **Validé : C**, tout se passe SUR PLACE, au commerce, avec **un agent
  des Fox** qui te reçoit (les Fox restent ceux qui vendent ; leur prix suit ton respect chez eux).
  **La signature (validé : A + B)** : le joueur **trace sa signature à la souris** sur le contrat (vue plongée, comme les pancartes),
  puis **une courte scène** : l'agent tamponne, poignée de main, les clés.
  **Quels commerces (validé le 2026-11-29 : « les deux, ça peut être bien »)** : des **commerces vides** (locaux à vendre, à
  remplir) ET des **commerces qui tournent déjà** sur la carte, qu'on peut racheter. **Le commerçant d'un commerce racheté travaille
  pour le joueur** (validé le 2026-11-29, « pour l'instant »). **Un local vide (validé : B)** : le joueur **choisit ce qu'il devient
  dans une courte liste** (garage, bar, boutique…), chaque type avec son coût d'installation, sa recette et son avantage ; il embauche
  un commerçant, puis le commerce tourne comme un commerce racheté (un seul système pour les deux ; pas de gestion de l'intérieur).
  **Gérer ses commerces : sur le PC** (validé), depuis **le PC de n'importe lequel de ses terrains** ; et **un petit PC dans chaque
  boutique** (près de la caisse) qui ne gère QUE ce commerce. **Le personnel (validé le 2026-11-29)** : un commerce qui tournait garde son
  commerçant, qui travaille pour le joueur (salaire) ; un local vide : **on recrute au PC de la boutique (choix A)** dans une liste de
  candidats (salaire, qualité), le choisi arrive à pied et prend son poste. À tester. Encore ouvert : lesquels
  sur la carte.
- **Devenir le boss d'un clan** : il faut **100 de notoriété** chez lui, puis **tuer son chef**.
  - **À 100** : les hommes du clan le suivent ; le chef tué, **il prend sa place** et **tout ce qui appartient au clan** : Fox → l'agence,
    donc **toutes les terres à vendre**, les résidences, la villa ; Hill → leurs commerces de la ville, la banque, l'armurerie, le bureau
    du shérif, leur domaine ; Reed → REED FEED, la casse, leur ranch du désert, leurs hommes. Les hommes du clan restent avec lui.
  - **Avant 100** : il **perd tous ses points** chez ce clan (**retour à 0**, pas de malus en plus) et **un autre chef le remplace**.

### ★★ LE CŒUR DU JEU : ÉLEVER ET DRESSER (validé le 2026-12-01) ★★
Benjamin, devant le prototype des commandes : « donc le jeu, c'est un jeu de livraison ? ». Question posée : « qu'est-ce que le joueur fait
LE PLUS SOUVENT, avec le plus de plaisir ? » → **élever et dresser** : le ranch d'abord (un troupeau, des chevaux à dresser, les soigner,
les faire progresser, gagner des compétitions) ; **les clans et la ville sont la PRESSION AUTOUR** (ils veulent ses terres, ses bêtes).
(Pas choisi comme cœur : se battre et défendre ; bâtir un empire ; un mélange des trois.) **Tout le reste se règle sur ce cœur** : la
boucle des quartiers ci-dessous (et son prototype de livraisons) est à revoir à partir de lui.
**Le BUT d'une partie reste : CONTRÔLER BECKWOOD** (même jour ; pas choisis : le plus grand ranch, le champion, sauver le ranch de
Stanley) ; l'élevage et le dressage en sont le moteur. Les clans, autour du ranch : les Hill veulent ses bêtes (vol, saisies, le shérif),
les Fox ses terres (rachats autour de lui, offres), les Reed sa marchandise (ils braquent ses convois) ; la ville : là où il vend (boucher,
marché, abattoir) et où il concourt (rodéo, compétitions) (proposé, à confirmer).

**SON GDD MILANOTE (relu le 2026-12-03, résumé collé par Benjamin)** : SA source, avant mes idées.
- **Fantasme** : « devenir le cowboy que personne ne peut plus écraser, et sentir ce que ça coûte ». **Ce qui rend le jeu unique** :
  « l'argent, le statut social et les factions forment **un seul système**, et **l'argent seul ne te protège pas** ».
- **3 piliers en boucle** : **CONSTRUIRE** (bétail, commerces, poids en ville → fierté ; plus tu as, plus tu es une cible) →
  **PROTÉGER** (troupeau, alliés, réputation → tension ; une vache volée, une mauvaise réputation, et **plus personne ne fait affaire
  avec toi**) → **CORROMPRE** (payer, menacer, rendre des faveurs : shérif, élus, factions → tentation et malaise ; tu avances plus vite,
  mais tu as des dettes, et si ça se sait tu perds du statut).
- Clans : **Hill** = shérif, police, **maire** ; Reed = foin, véhicules, armes moins chers ; Fox = toutes les terres, prix selon ta
  notoriété. Systèmes déjà décidés : dette (bêtes, jamais le terrain), prendre un clan (100 de notoriété + tuer le chef), armes et loi
  (témoins, shérif), territoires, commerces (argent + notoriété chez le clan propriétaire).
- **Idée en attente : des ressources soumises à un PERMIS** (on l'obtient par le statut, l'argent, ou l'illégalité pour le contourner).
- Encore à trancher (son GDD) : travaux de chaque clan, paliers de notoriété, chiffres de la dette, ce que fait un clan qui te déteste,
  rivalité après la prise d'un clan, fidélité des employés. Incohérence relevée : pitch « apprenti / mentor » contre histoire « fils /
  père endetté ».

**SA VISION, DANS SES MOTS (2026-12-02, après l'échec du prototype de la viande ; « tu ne comprends toujours pas le jeu »)** :
- « Un jeu à la **Yellowstone** : **créer un empire et le protéger**. » Les clans : « plusieurs clans avec des **besoins et des qualités**
  que je peux **aller chercher chez eux** ; cette **dualité de clans sur la map** ».
- La boucle de tous les jours : « copiée de *Schedule I* : des **mécaniques satisfaisantes** (remplir un abreuvoir, une mangeoire :
  s'occuper des bêtes) » : il l'a.
- Ce qui manque : « **la vente, grandir, protéger** : pas trouvé la boucle qui donne **un but**, qui est intéressante, où l'on grandit ».
  « Les clans, l'immobilier, venir chercher chez eux, c'est **juste des mécaniques** : les Fox, on peut les changer par un PNJ lambda,
  ce sera juste un vendeur. » « Je suis un peu déçu. »
- Sur *Schedule I* : « la progression est sympa, mais à un moment **tu fais tout le temps la même chose** ; changer de drogue change
  les gestes, c'est tout. Moi, j'ai envie de **vraiment grandir** : rien au départ, puis un **terrain plus grand**, puis **placer
  beaucoup de choses**… » (c'est le côté élevage ; « pas encore l'aspect vente »).
- Confirmé (« c'est exactement ça ») ; la renommée fait partie de son idée. Dans Yellowstone, ce qui le fait vibrer : « l'**Empire** :
  ces **beaux chalets**, ces **énormes terrains**, le **personnel** ; **construire quelque chose et le protéger à tout prix**, je trouve
  ça beau ; c'est ce sentiment-là que j'ai envie de transmettre ».
- Pourquoi les clans : « protéger, contre quoi ? **D'où les clans** : sans adversaire, je ne me protège contre personne ; je les ai créés
  pour qu'on ait des **ennemis**, tout simplement. » (« Bonne idée ? bien développée ? je ne sais pas. »)
- **Ce que chaque clan veut te prendre** (ses mots) : **les Fox veulent tes ranchs** (« mais ce n'est pas logique qu'on puisse leur
  acheter des ranchs : il y a un lapsus ») ; **les Hill ne veulent pas que tu te développes en ville : ils veulent rester à la tête de
  Beckwood** ; **les Reed : « peut-être un point faible, je ne sais pas encore »**.
- **RÈGLE (ses mots, même jour)** : **le joueur doit toujours pouvoir finir par acheter tous les terrains** : « s'il ne peut plus à un
  moment donné, gros problème de game design » ; les Fox peuvent **bloquer**, mais il faut un design concret. (Pistes refusées telles
  quelles : les voisins qui vendent et que les Fox prennent pour toujours ; les Fox qui vendent en piégeant.)
- **Pas un copier-coller de la série** : « c'est le SENTIMENT que je veux transmettre » : **GRANDIR, PROTÉGER, SE SENTIR PUISSANT DANS
  LA VILLE** (refusé : les terres des voisins gagnées en les aidant contre l'agent des Fox, trop « la série »).
- **Se sentir puissant dans la ville** (ses mots) : « c'est **ce que je peux faire qui change** ; **à qui je peux vendre** ; avoir
  **beaucoup de commerces**, beaucoup de **pouvoir dans la ville** » ; à la fin « t'as tout fait », mais avant « tout ce chemin de **je
  suis personne et j'évolue** ». Reformulé (pas encore confirmé) : **être puissant = des portes qui s'ouvrent**. Son exemple de porte,
  côté vente : « comme en vrai : **vendre tes bêtes à des entreprises, à des supermarchés** (noté au tout début, dans son GDD) ; vendre
  plus, gagner plus ; je ne sais pas si c'est bien en jeu ».
- **LES PORTES, triées par lui** (sur la liste de ce qui existe dans le jeu, 2026-12-02) :
  - 🟢 **dès le début (« personne »)** : poules, petits terrains, véhicule très basique, la dette des Hill, un employé au minimum ;
  - 🟡 **plus tard (« quelqu'un »)** : commerces en ville, pas mal de véhicules, grands terrains, employés, écuries, carrières ;
  - 🔴 **à la fin (« puissant »)** : un **chalet immense**.
  - Pas encore placés : le bétail (veaux, vaches, taureaux), les chevaux, les acheteurs (boucher, abattoir, chevaux, entreprises et
    supermarchés), les pâturages, la grange, les employés armés, les contrats des clans.
- **REFUSÉ** : « chaque porte est gardée par un clan ; on traite avec lui (services) ou on le fait plier » : « t'as rien compris ; c'est
  pas faire des services, des missions et voilà ; il faut un vrai game design ».
- **CE QU'IL VEUT (ses mots)** : « c'est vraiment un **système économique à faire des choses**, où tu le sens ; c'est vraiment ce
  système-là que j'ai envie de faire ». **Pas GTA** (capturer les clans sur la map, voler des voitures, tuer en discrétion). Pas de
  référence de jeu (« pas trop, voire pas du tout »). **Précisé juste après** : « pas QUE l'économie, ce n'est pas un jeu d'économie » :
  **il veut aussi des armes, la force, comme à la Yellowstone** ; l'économie en fait partie.
- **Les ingrédients** (récap validé : « oui c'est ça, on assemble la boucle ») : le sentiment, le chemin, la puissance, les gestes, les
  clans ennemis, la rivalité économique ET par la force, la règle « rien n'est fermé pour de bon », les refus.
- **Méthode (sa demande)** : partir d'**un but précis** plutôt que boucher les trous d'une boucle. **But final, piste qui lui plaît** :
  **devenir le maire de Beckwood** (« une fois maire, on a toutes les clés de la ville et tout le pouvoir ») ; premier but déjà là : la
  dette des Hill. La boucle est encore à trouver depuis ce but.
- **LA BOUCLE DES VOIX (proposée le même jour ; « franchement ça me parle », « intéressant », mais « encore fragile »)** : chaque
  habitant est une voix (penche Hill / personne / toi) ; ton ranch produit → tu te répands en ville (tu vends, tu emploies, tu ouvres des
  commerces) → les gens basculent → les Hill contre-attaquent (argent, intimidation, force) → tu protèges tes gens et tes lieux → élection
  → maire. Ce qui fait basculer : travailler pour toi, acheter chez toi, être protégé par toi ; les Fox font venir des habitants qui
  votent pour leur candidat. Retour sans texte : des **pancartes électorales** devant les maisons et les commerces, la ville qui passe à
  tes couleurs. **Ses questions ouvertes** : qu'est-ce qu'une élection concrètement (chaque fin de semaine ?) ; ce que jouent les Fox et
  les Reed ; comment on protège son chez-soi.
  - **LE NIVEAU DE CONCRET QU'IL VEUT** (« voilà ») : des règles chiffrées, ce que le joueur fait, ce que ça change. **Retiré** : le
    conseil à 12 sièges (« du bullshit, le joueur ne le voit jamais »). **La règle des voix (proposée en chiffres, à régler en jouant)** :
    - chaque habitant a un **soutien** −100 (Hill) … +100 (John) ; pancarte JOHN > +20, HILL < −20, rien entre ; départ vers −40 ;
    - **toi** : embaucher +40 ; un achat dans ta boutique +2 (jusqu'à +30) ; chasser les Hill d'un racket ou d'une menace : +15 par
      témoin ; payer tes employés +1/jour ; renvoyer ou ne pas payer −30 ;
    - **les Hill** (moteur des clans, chaque jour) : intimidation d'un habitant à pancarte JOHN si tu n'es pas dans le quartier −20
      (voisins −5) ; racket non repoussé −10 aux clients et témoins ; achat de voix −15 ; ×2 dans un quartier entre 40 et 60 % ;
    - **le vote** (1er du mois, 8 h-18 h) : pancarte = vote, sans pancarte 1 chance sur 2 de rester chez soi ; devant la mairie, chaque
      heure sans toi ni un employé armé, 10 % de tes électeurs en route rentrent chez eux ; par quartier, le camp le plus voté gagne ;
    - **gagner** : un quartier → les Hill n'y rackettent, volent, intimident plus, leurs hommes n'y patrouillent plus, tout local s'y
      achète au prix de base ; 7 quartiers sur 12 → **maire** (plus de saisies ni de contrôles du shérif, tu fixes ce que versent les
      commerces, attaques des Hill divisées par deux).

**Le but vu comme une PROGRESSION (Benjamin, 2026-12-02, après la boucle jouable validée)** : « au départ tu n'as rien, à la toute fin
tu as tout ; entre les deux, une progression, et c'est ça qui fait que tout se joue au milieu ». Chaque clan a ses besoins (vus
ensemble), et **tout doit s'imbriquer** pour faire la boucle. « Pour avoir des zones, il manque quelque chose » : la forme de cette
progression est à trouver avec lui (en cours).
- **Sa forme : les PALIERS DU RANCH** (choisi le même jour, référence Farming Simulator / Ranch Simulator) : le ranch grandit (terres,
  bêtes, chevaux, employés), **chaque palier débloque de nouvelles choses**, et **les clans réagissent à sa taille**. (Pas choisis :
  les territoires qui changent de couleur, les chapitres par clan, la chaîne de besoins.)
- **On passe un palier avec L'ARGENT GAGNÉ** (choisi le même jour : la valeur du ranch ou le bénéfice total ; pas choisis : ce qu'on
  possède, la réputation d'éleveur, des objectifs de palier).
- **Un palier débloque** (choisi le même jour, plusieurs) : **de nouveaux achats** (terrains plus grands, bâtiments, races de chevaux,
  véhicules), **des lieux des clans** (leurs commerces et terres deviennent achetables : il entre sur leur territoire), **des rôles en
  ville** (siège au conseil, son shérif, puis maire : son pouvoir sur Beckwood monte palier par palier). (Pas choisi : le respect des
  clans qui change avec le palier.)
- **MAIS ce n'est pas la progression** (Benjamin, même jour, devant un brouillon de 5 paliers) : « les paliers du ranch, ça ne dit pas
  quoi faire ; agrandir son ranch, débloquer des bêtes, gagner de l'argent, c'est juste une partie de la boucle ; avec les gangs, ça n'a
  pas de rapport ». Débloquer au fur et à mesure : oui, sûr, on le fera. **Ce qui manque : la DUALITÉ ranch ↔ clans** (en cours).
- **Relecture de game design (même jour)**, Benjamin d'accord : **les clans n'ont pas de BUT à eux** (des obstacles qui réagissent, pas
  des rivaux qui avancent : « ils sont statiques, c'est nous qui venons ») ; vendre ne prend rien à personne ; on ne voit pas qui domine.
  **Ne pas se fier au but de fin pour l'instant** (« faire tomber les trois clans : on ne sait pas, on ne l'a pas testé ») : d'abord
  **trouver LA BOUCLE où tout s'imbrique**, puis tester. Prochaine étape : un but par clan, avec lui.
  - **Les Hill** : « le pouvoir et l'argent, mais ça reste vague » (pas choisis tels quels : tenir la viande, le plus gros troupeau,
    saisir les ranchs) : à rendre concret (d'où le tirent-ils ?). **Leurs sources (choisies)** : **le shérif et la mairie** (ils tiennent
    la loi : qui est en règle, qui a un permis, qui est contrôlé) et **Main Street** (les commerces leur paient leur part). (Pas choisies :
    la banque, le bétail.) Et Benjamin : « c'est vrai que pour l'instant **personne n'a de bétail** ; ça peut être intéressant » : des
    clans éleveurs, rivaux du joueur (à creuser). **Choisi : les HILL sont éleveurs eux aussi** (leur domaine est un grand ranch :
    rivaux directs du joueur sur les mêmes acheteurs). (Pas choisis : les Reed, les deux, d'autres éleveurs PNJ.) Comment ils se
    marchent dessus : « vu que les Hill ont tous les commerces, normalement ils sont rois ! donc je pense c'est… » (réponse coupée).
- **LA BOUCLE « TES COMMERCES VENDENT TA PRODUCTION » (« ça me parle beaucoup plus », 2026-12-02)** : les acheteurs de la ville (boucher,
  abattoir) **appartiennent aux Hill** : au début on vend chez eux, à LEUR prix (ça marche, on en dépend) ; puis on loue un local et on en
  fait SA boutique, qui vend SA production plus cher : Main Street passe de leurs mains aux siennes ; les Hill le sentent et ripostent
  (leurs sources : le shérif, leurs hommes, les prix) ; on s'allie (Fox, Reed) ou on se défend ; la progression = passer de « je vends
  chez les Hill » à « je vends chez moi » ; le milieu de partie, c'est quand les deux se chevauchent. La boutique n'est jamais obligatoire.
  Rien de codé. **Ce qui manque encore** (Benjamin, même jour) : « qu'est-ce qui se passe dans le jeu ? est-ce que c'est difficile, est-ce
  qu'il y a de l'enjeu ? qu'est-ce qu'ils font, les clans ? c'est un jeu solo, il faut ce truc-là ».
  - **Refusé : « un plan / une action par semaine »** (rumeur, délai, braquage…) : « c'est pas une action par semaine qui va faire
    changer le jeu ». Ce qu'il veut : **qu'il SE PASSE quelque chose** ; que les clans **s'occupent de quelque chose** (ils ont des
    BESOINS) ; que la ville soit **ANIMÉE** quand il y va ; **un but concret, un vrai game design, « un truc de ouf »**.
  - **Choisi : « LA VILLE EST UNE ÉCONOMIE »** (parmi trois directions de fond ; pas choisies : un grand enjeu qui arrive dans la vallée,
    tout autour de la foire et du rodéo) : chaque clan fait tourner une affaire qui a des besoins ; la ville est animée par ces échanges ;
    son ranch y est un maillon. Son idée de base : « la ville, avec les commerces, tout fonctionne ». Sa question : **« en jeu, qu'est-ce
    qui va changer ? comment faire que les clans, tout s'imbrique entre eux ? »** (en cours).
  - Proposé (pas validé) : la chaîne « chaque clan a besoin de ce qu'un autre produit, le ranch au milieu » (« sur le papier, ok, c'est
    intéressant ; en jeu, comment on le sent ? ») ; un seul maillon à essayer (la viande des Hill) ; respect = comment un clan en manque
    te traite, renommée = ton poids sur le marché. **Le retour au joueur** (vitrine vide, « Fermé », moins d'hommes, messages, prix) :
    « ça me paraît encore faible ; juste une boutique "Fermé", le joueur ne va pas comprendre que les Hill sont faibles ; pas convaincu ».
    Refusés ensuite : radio et gazette (« il n'y a pas de radio ; un détail, le joueur ne l'écoute jamais »). Ce qu'il veut : **le joueur
    SAIT, sans effort, qu'un clan tombe ou pas** ; et sa piste : **les ZONES de chaque clan** (les 12 quartiers déjà découpés) : « faire
    sentir que chaque zone est occupée » (en cours).
  - **RÉCAP DU 2026-12-02 et tri par Benjamin** (« beaucoup d'idées, pas encore de concret ») :
    - **VALIDÉ : LA CHAÎNE** : chaque clan a besoin de ce qu'un autre produit, le ranch du joueur au milieu (proposition de départ :
      Fox → habitants → Main Street des Hill → viande des ranchs, le sien et celui des Hill → foin et grain des Reed → les ranchs).
    - **Pas validés (à creuser ou à jeter)** : les clans qui agissent à cause de leurs manques ; les zones tenues par l'économie ;
      respect = comment un clan en manque te traite / renommée = ton poids sur le marché ; des visages (un Hill nommé par affaire) ;
      l'essai d'un seul maillon (la viande des Hill).
    - **Suite choisie : CREUSER ENCORE sur papier** avant de coder (les buts des Fox et des Reed dans la chaîne…).
    - **Les FOX dans la chaîne (choisi)** : **ils font venir du monde** : de nouvelles familles dans leurs résidences, les clients de
      Main Street ; ils ont besoin de **terres et de maisons**, donc ils rachètent les ranchs autour. (Pas choisis : l'argent qui finance,
      la vente des terres, l'export.)
    - **PROTOTYPE LANCÉ le même jour** (Benjamin : « fais le prototype, carte blanche ; je te dis honnêtement si ça marche ») : un seul
      maillon, **la viande des Hill** → `Docs/MarcheViande.md` (stock, prix selon le manque, ta boucherie, offre et racket des Hill, leur
      force visible). Les Fox, les Reed, les zones et les visages : seulement si ce maillon marche.
    - **Les REED dans la chaîne (choisi)** : **ils réparent et équipent** : la casse, le matériel, les pièces, les véhicules d'occasion ;
      ils ont besoin que **les ranchs s'équipent**. (Pas choisis : nourrir les bêtes, transporter, fournir les bras.)
    - Les Fox, en jeu (proposé, « ça devient concret ») : les résidences se remplissent (plus de clients dans les boutiques, recette qui
      monte) ; les ranchs voisins rachetés par eux (pancarte, puis à eux) ; une offre pour une parcelle du joueur ; le choix : la ville qui
      grandit (clients) contre la terre pour l'élevage. Benjamin : « il faut qu'en UNE boucle de gameplay, on comprenne ».

### LE MOTEUR DES CLANS (2026-12-01, validé pièce par pièce ; rien de codé de nouveau)
Benjamin a validé le tableau de SA boucle (élever et dresser → vendre et concourir → grandir → les clans mettent la pression → se
défendre ou s'allier → contrôler Beckwood ; « oui, c'est mon jeu ») ; le trou : « les clans ne font rien d'eux-mêmes ». Le moteur :
CHAQUE JOUR, POUR CHAQUE CLAN, comme `VolsDesHill` aujourd'hui pour les Hill (qui ne regarde que la taille du troupeau et la renommée).
- **Ce qui décide s'il t'attaque (validé : « respect + taille »)** : plus il te déteste (respect bas) et plus tu es gros (troupeau,
  terres, commerces), plus il attaque ; ta renommée le fait hésiter ; ton allié (+60) ne t'attaque jamais.
- Validé avant : allié, il te protège (les Hill : moins d'attaques des autres), il te propose du travail (un message, `TelephoneJoueur`) ;
  les façons d'attaquer de chaque clan (Hill : vol, racket, saisie ; Fox : rachats autour de toi ; Reed : racket, braquage des convois).
- **Les Fox attaquent en faisant MONTER TES PRIX** (validé ; pas choisis : acheter avant toi, te faire une offre, retourner tes
  voisins). Lesquels exactement (terres, loyers, taxes de tes lieux, ce que paient tes commerces) : à préciser au moment de le faire.
- **Les Reed attaquent TES EMPLOYÉS sur la route** (validé ; avec le racket qui existe ; pas choisis : te barrer la route, voler tes
  véhicules, vider tes livraisons) : un employé qui transporte quelque chose (foin, bêtes, œufs) est arrêté en route ; il te prévient par
  un message ; tu y vas, ou tu perds le chargement. (Il faut d'abord des employés qui transportent sur la route.)
- À décider : les chiffres.
- **ÉTAPE 1 CODÉE le 2026-12-01 (compile, pas vue en jeu)** : `Scripts/Clans/MoteurClans.cs`, posé tout seul dans les scènes de la dette
  (la carte principale). Chaque jour, pour chaque clan, à une heure au hasard de `heuresVolBetes` : chance = son palier (`attaqueEnnemi`
  35 %, `attaqueMalVu` 22 %, `attaqueInconnu` 12 %, `attaqueApprecie` 4 %, allié 0) × ta taille (troupeau / `tailleTroupeauRef` 30 pour
  moitié, terrains / 4 et commerces / 4 pour un quart chacun ; petit ×`chanceQuandPetit` 0,3 → gros ×1) × (1 − `dissuasionRenommee` 0,6 ×
  renommée / 100) ; Hill alliés : les autres × `protectionHill` 0,5 ; jamais deux attaques du même clan à moins de
  `joursEntreAttaquesClan` 2 jours (ReglagesRanch > Moteur des clans, PROPOSITIONS). Les attaques : Hill → vol de bêtes
  (`VolsDesHill.LancerVolDuMoteur` ; VolsDesHill ne tire plus seul, ses saisies restent) ou racket de ta boutique de leur quartier ; Reed
  → racket ; Fox → la hausse des fournisseurs (étape 2, ci-dessous). Sauvé (`Partie.moteurClans`). Journal `Logs/Tests/moteur_clans.txt`. Debug [F8] > **Clans** :
  pour chaque clan son respect, sa chance du jour et pourquoi, l'heure du tirage, la dernière attaque, le dernier résultat ; « Respect
  ±30 », « Tirer maintenant », « Attaque maintenant ». Pas encore : le travail proposé par message quand il t'aime.
- **ÉTAPE 2 CODÉE le 2026-12-01 (compile, pas vue en jeu)** : les Fox font monter **ce que paient tes commerces** (choisi par Benjamin ;
  pas choisis : un loyer, le prix des terres et locaux, le salaire de tes employés). Leur attaque (il faut un commerce à toi avec un employé à son poste ; sans lui, il ne vend rien, donc n'achète rien : 1er essai, 2026-12-02, la hausse partait sans effet ni message) :
  leurs fournisseurs augmentent ; pendant `joursHausseFox` (3) jours, le jour de l'attaque compris, chaque commerce à toi paie en plus
  `hausseFoxFournisseurs` (30 %, FICTIF) de sa recette, pris sur ce qui entre dans la caisse (`CommerceAVendre.HausseFoxParSemaine`,
  `CaisseCommerce`) ; une nouvelle attaque pendant la hausse la prolonge. Le PC de la boutique : case « Hausse des Fox » (− X $) entre
  Recette et Salaires, et « −30 % » en rouge à côté de la recette (Benjamin, 2026-12-02 : le voir sur le PC), le Bénéfice la compte. Un de tes commerçants l'écrit au téléphone (« Les Fox ont parlé à nos fournisseurs : ils
  nous font payer 30 % plus cher. »). Sauvé (le dernier jour de la hausse, dans `moteurClans`). Debug [F8] > Clans, sous les Fox : la
  hausse en cours, « Arrêter la hausse », chaque commerce (recette, hausse, caisse).

### Le pouvoir des clans : la boucle des QUARTIERS (validé le 2026-12-01, brainstorm « il manque le fond » ; À REVOIR depuis le cœur ci-dessus)
Une question à la fois ; seulement ses réponses. Rien de codé.
- **Le manque n° 1** : « je ne sens pas leur pouvoir » (on ne voit pas qui domine Beckwood ni comment ça bouge). Les autres manques
  (les clans qui vivent sans lui, un but, des choix difficiles) viennent après.
- **Le sentir en jouant** : **dans la ville** et **dans leurs coups** (pas par des prix ni par une jauge). Dans la ville : **leurs
  hommes dans les rues**, **leurs véhicules**, **les habitants qui réagissent** (baissent les yeux, évitent, en parlent ; osent plus
  quand le clan faiblit) ; nombreux quand le clan est fort, moins quand il faiblit. (Pas leur marque sur les lieux.)
- **La boucle : le quartier, rue par rue** : la ville est découpée en quartiers tenus par les clans ; le joueur en prend un à la fois ;
  là, les hommes du clan disparaissent et les habitants changent ; le clan contre-attaque ; tenu, il est à lui, au suivant.
  - **Prendre pied** : **racheter des lieux** (commerces, maisons, terrains du quartier), **gagner les habitants** (leur rendre service :
    ils lui font confiance, le préviennent, refusent de payer le clan), **chasser leurs hommes** (par la force).
  - **Un quartier est À LUI** : une **emprise** par quartier (le clan part à 100 %) ; chaque lieu racheté, habitant gagné, homme chassé
    la fait passer de son côté ; **au-dessus de la moitié, le quartier est à lui** ; les hommes et les voitures du clan y diminuent au fur
    et à mesure.
  - **La contre-attaque** : le clan **frappe ses lieux** (racket, saccage, caisse vidée : repoussé, l'emprise monte ; sinon elle baisse)
    et **revient en force** (plus d'hommes que d'habitude pour reprendre la rue : gagné, l'emprise tient ; perdu ou absent, elle
    redescend).
  - **Ce qu'un quartier à lui rapporte** : **de l'argent** (les commerces du quartier lui versent leur part chaque semaine : c'est lui
    qui protège) et **ce que le clan y donnait** (ses avantages passent à lui : prêt de la banque, prix de Reed Feed, terrains de
    l'agence…).
- **Un clan TOMBE quand tous ses quartiers sont à lui** (soumis ou chassé) ; **tous les clans tombés : Beckwood est à lui, et le jeu
  continue**.
- **Le découpage (validé le 2026-12-01, « c'est bien comme ça »)**, dessiné sur la photo vue du ciel de la vraie carte (outil « Photo
  de la carte vue du ciel », page https://claude.ai/artifact/Mqe53ikjXmJ3gXfS9wSQtk) : **12 quartiers**.
  - **Hill (5)** : 1 Main Street (avec FOX REALTY), 2 2nd Street (avec REED FEED), 3 Route commerciale, 4 Équipements et rodéo (église,
    école, sports, arène, shérif), 5 leur domaine.
  - **Fox (4)** : 6 Résidences nord, 7 Résidences sud, 8 la colline des Fox (villa, agence, ranchs autour), 9 la vallée de l'ouest.
  - **Reed (3)** : le désert en trois bandes : 10 nord (le hameau), 11 milieu (leur ranch, la casse), 12 sud (les mesas).
  - **À personne** : la ferme de Stanley et son terrain, la zone industrielle, le ranch du fleuve.
  Limites en coordonnées de la scène (rectangles x0, z0 → x1, z1 ; à reprendre dans l'outil qui les posera, puis à ajuster à la souris) :
  1 (50, −50 → 212, 14) ; 2 (50, −106 → 212, −50) ; 3 (−62, −71 → 47, 38) ; 4 polygone (250, 130) (352, 130) (352, −182) (205, −182)
  (205, −112) (250, −112) ; 5 (197, 189 → 352, 310) ; 6 (58, 105 → 239, 178) ; 7 (58, 32 → 239, 105) ; 8 (−360, 95 → −120, 420) ;
  9 (−750, 100 → −362, 420) ; 10, 11, 12 : le territoire « désert » des Reed coupé en bandes de z (−100 → −330, −330 → −500, −500 → −800).
- **Un univers de cowboy, pas de gangster** (même jour, Benjamin : « je ne sais pas, c'est ça qui bloque ; on est dans l'univers de
  Yellowstone, on est un cowboy, je n'ai pas d'idée de comment conquérir une ville ») : le joueur gagne la ville parce que **la vallée
  dépend de son ranch**. Choisi : **le bétail fait vivre la ville** et **tes hommes, ta loi** (embaucher les gars du coin ; assez de
  soutien → faire élire SON shérif, SON maire). (Pas choisi : le rodéo et la foire ; la terre et l'eau.)
- **LA BOUCLE : « LE RANCH NOURRIT LA VILLE »** (même jour, choisie parmi trois : « faut trouver une vraie boucle ») :
  1. **produire** au ranch (bêtes, foin, œufs) ;
  2. **livrer** les commerces du quartier : chacun a SA demande de la semaine (le boucher veut 3 bêtes, le diner 20 œufs…) → de l'argent,
     et le commerce passe à lui (l'emprise monte) ;
  3. **le clan riposte** (le racket du commerce, le vol de ses bêtes) ;
  4. **ses hommes défendent** (embauchés dans le quartier, armés) ;
  5. **il grandit** → le quartier suivant ; assez de quartiers : **son shérif est élu**.
  (Pas choisies : « le ranch contre les clans », « le cowboy qui fait la loi ».) Les trois façons de prendre pied (racheter, gagner les
  habitants, chasser leurs hommes) passent maintenant par cette boucle : le détail reste à faire avec lui.
- **Comment chaque clan attaque (validé le même jour, « ça me parle, on valide »)** : c'est ce qui les rend différents à jouer.
  **Les Hill : la force et la loi**, ils viennent chez toi (vol de bêtes, racket de tes commerces, saisies, le shérif qui te contrôle).
  **Les Fox : l'argent**, jamais de racket (ils rachètent sous ton nez les lieux que tu vises, font monter les loyers, refusent de te
  vendre). **Les Reed : la route** (le racket de tes commerces, et ils braquent tes livraisons sur la route).
  Proposé, pas encore validé : ce que demandent leurs quartiers (Hill : viande et œufs pour le diner, le boucher, l'épicerie ; Fox :
  produits livrés à domicile ; Reed : foin et bêtes pour Reed Feed et leurs voisins éleveurs).
- Benjamin, à la fin de ce brainstorm : « c'est encore flou, le but du jeu, la boucle » (il n'arrive pas à visualiser le gameplay).
  Un petit prototype (commandes de caisses à livrer, emprise d'un quartier, hommes du clan dans la rue, riposte) a été codé puis
  **RETIRÉ le même jour** (Benjamin : « donc le jeu c'est un jeu de livraison ? », puis « le proto n'a rien à voir avec mon jeu ») : il
  venait de MES propositions, pas de son jeu. Benjamin, sur sa vision : « c'est ce qu'on a presque » (le jeu actuel est déjà proche de ce
  qu'il veut). **Les choix de cette section (quartiers, emprise, « le ranch nourrit la ville ») sont donc à reprendre avec lui, depuis le
  cœur (élever et dresser) et depuis le jeu tel qu'il est.**
- **Pas encore décidé** : la demande de chaque commerce et ce que veut dire « le commerce passe à toi » ; les enclaves (FOX REALTY, REED
  FEED) ; les zones à personne ; l'élection du shérif ; les chiffres de l'emprise ; le rythme des ripostes.

### Les armes et la loi
- Pas à la GTA, mais **stylé et cohérent** : sortir une arme fait réagir les PNJ, on ne peut pas la sortir partout ; tuer devant un
  **témoin** → il **appelle le shérif**, qui **arrive**.

### Les descentes : le vol de bêtes et le racket (validé le 2026-11-25, conception en cours, rien de codé)
- **Les deux formes** : **le vol en vrai** (**à une heure au hasard dans toute la journée, jusqu'à 23 h**, validé le 2026-11-25 ; des hommes d'un clan arrivent en pick-up avec une remorque, ouvrent la barrière, chargent les
  bêtes une par une et repartent ; le joueur les surprend, les fait fuir, se bat ou les poursuit) et **le racket** (de jour, ils viennent lui réclamer
  des bêtes ; il cède ou refuse).
- **Jamais 0 bête** : une descente ne doit pas ruiner le joueur. **Moins de 4 bêtes : aucun vol** (validé).
- **La renommée protège** (validé le 2026-11-25) : au-dessus d'un seuil de renommée, on ne vient pas le voler ; en dessous, il **risque** de se
  faire voler (0 à 19 : fort ; 20 à 39 : faible ; **40 et plus : aucun**, réglable). L'ancien « plus il est connu, plus grosses sont les descentes » ne vaut que
  bien plus tard, pour un clan qui le déteste (compris ainsi, à confirmer) : au début, seulement de petits vols.
- **Qui vient voler : seulement les Hill** (validé le 2026-11-25). Nombre de bêtes prises au plus : 1 (il en a 4 à 7), 2 (8 à 11), 3 (12 et plus) (proposé).
- **Recruter** (validé le 2026-11-26) : n'importe quel PNJ peut être recruté, **sauf les gens du clan des Hill** ; recruté, il ne fait plus ce qu'il
  faisait avant. Ce que change le recrutement d'une personne d'un autre clan (Reed, Fox) : à décider.
- **Prévenir le joueur** (validé le 2026-11-25) : quand il n'est pas dans son pâturage ou aux alentours, un employé lui envoie un message ; toujours un employé loyal d'abord, les moins fidèles peuvent le faire
  ou non. Le joueur a le contact de chaque employé recruté ; renvoyé ou démissionnaire, il ne l'a plus.
- À décider avec lui : le lien entre les deux, les limites, les chiffres.
### Encore à trancher
- Les **travaux** de chaque clan (ce qu'on fait concrètement, combien de points chacun rapporte).
- Les **paliers** : à quelle notoriété chaque avantage se débloque, et le rythme (environ 45 min, 2 h, 4 h, 6 h pour 20, 40, 60, 80 :
  proposé, pas confirmé).
- ~~La dette : l'ordre des conséquences~~ → **validé le 2026-11-13** : 1re échéance manquée = pénalité seulement ; 2e = saisie de sa bête
  la plus chère ; ensuite une saisie par semaine manquée, jusqu'à ce qu'il paie (valeur de la bête retirée de la dette). Pas de date
  limite : la dette reste tant qu'elle n'est pas payée. **Codées le 2026-11-29** (`Dette.md`) : une saisie se passe comme un vol de bêtes
  (payer, se battre, laisser faire), pour la bête la plus chère ; partie avec eux, sa valeur est retirée de la dette.
- Le côté négatif (ce qu'un clan fait quand il déteste le joueur : descentes…).
- Après avoir pris un clan, la rivalité qui freinait disparaît-elle (proposé : « tu ES ce clan ») ?
- Plus tard : la **fidélité** des employés (sous un seuil, ils trahissent).

---

CONCEPTION, à décider avec Benjamin (proposition de Claude, 2026-11-12). Rien n'est codé ici sauf la barre (`StatutSocial.md`) et les
territoires (`Clans.md`). Chaque ligne est une proposition : Benjamin garde, change ou raye.

## Décidé avec Benjamin

- **2026-11-12 — Les terres passent par les Fox** : pour avoir des terres, il faut passer par leur agence. La terre est leur grand levier
  (avec les résidences).
- **2026-11-12 — Un clan ennemi** (encore flou, la direction) : vols de bétail, intimidation ; un clan **entre sur les terres du joueur
  et lui réclame des bêtes** (voir § 5, les descentes).
- **2026-11-12 — Le but du jeu : TOUT CONTRÔLER**, petit à petit : avoir les commerces, toutes les armes, des amis fidèles qui protègent
  ses ranchs, beaucoup de terres (voir § 4, la progression).
- **2026-11-12 — Les Fox ont TOUTES les résidences** (à toujours garder en tête).
- **2026-11-12 — Les armes** : les **bonnes armes, solides (plus lourdes), viennent des Reed** ; l'**armurerie** de la ville est **aux
  Hill** et vend des armes **très basiques**. Les armes seront vues PLUS TARD.
- **2026-11-12 — Premier chantier : l'agence des Fox** (terres, prix selon le statut chez les Fox). **Prix FICTIFS** d'abord ; les vrais
  prix viendront du tableau Google de Benjamin (progression).
- **2026-11-12 — C'est le JOUEUR qui va vers les clans** (Benjamin : « on est personne au départ, pourquoi ils viendraient vers nous ?
  C'est nous qui allons vers eux ») : chaque clan tient quelque chose dont il a besoin ; il va voir son contact et DEMANDE (« vous auriez
  du travail ? ») ; inconnu, on lui confie de petites choses à l'essai ; plus il monte, plus le clan lui ouvre de portes.
  - **Hill** (il les déteste, mais il a besoin d'eux) : la dette de Stanley, l'argent (banque), les acheteurs de la ville, le rodéo.
    Contact : la banque (HILL NATIONAL BANK).
  - **Reed** (pauvres, mais eux aussi ont une dent contre les Hill : l'ennemi de son ennemi) : foin à crédit, un mustang du désert,
    plus tard des gens fidèles et des armes. Contact : REED FEED & SUPPLY, puis leur ranch du désert.
  - **Fox** (l'argent facile) : de petits boulots bien payés (résidences), les terres. Contact : la secrétaire de l'agence.
- **2026-11-12 — Le jeu ne s'arrête PAS quand la dette est payée** (Benjamin : « pas comme Stardew ; le but, c'est de créer un empire,
  et pour ça il faut qu'on nous en empêche ») : une narration solide dans le gameplay, en ACTES, chacun un obstacle à l'empire (§ 7).
- **2026-11-12 — La notoriété se gagne par des CHOIX, jamais automatiquement** (Benjamin : « il faut que ça soit un choix du joueur et
  non un truc automatique ») : acheter un terrain aux Fox ne change plus le statut (le +2 est retiré). Le barème est au § 0 bis.

## 0. Le cadre

- **Le jeu** : un ranch. Le joueur part de RIEN (le ranch à poules endetté de Stanley) et bâtit un EMPIRE (terres, bêtes, chevaux,
  employés, bâtiments, véhicules).
- **Les clans tiennent ce dont il a besoin pour grandir** : l'argent et les autorisations (Hill), la main-d'œuvre et le matériel pas
  cher (Reed), la terre (Fox). Aucun ne suffit seul ; aucun ne peut être contenté sans fâcher un autre.
- **Une valeur par clan**, de -100 (détesté) à +100 (respecté), 0 = inconnu. Une seule barre. Elle ne bouge jamais toute seule.
- **La règle d'or** : chaque gain auprès d'un clan coûte quelque chose ailleurs. C'est le joueur qui choisit son chemin ; plusieurs
  chemins mènent à l'empire, chacun avec ses facilités et ses ennemis.

### Les paliers (pour tous les clans)

| Statut | Palier | En une phrase |
|---|---|---|
| -100 à -60 | **Ennemi** | le clan agit CONTRE lui |
| -60 à -20 | **Mal vu** | portes fermées, prix plus durs |
| -20 à +20 | **Inconnu** | ni aide ni gêne : le jeu normal |
| +20 à +60 | **Apprécié** | petits avantages, faveurs plus intéressantes |
| +60 à +100 | **Allié** | les grands avantages du clan, et ses ennemis deviennent les siens |

Au-delà de ±20, le joueur est **connu** de ce clan : ses PNJ le reconnaissent, en parlent, réagissent.

### Qui fâche qui

| Aider… | Hill | Reed | Fox |
|---|---|---|---|
| **les Hill** | ▲ | ▼ (rivaux de toujours) | – |
| **les Reed** | ▼ (ils veulent reprendre la place des Hill) | ▲ | – |
| **les Fox** | ▼ | ▼ | ▲ (les étrangers détestés : tout le monde t'en veut) |
| **contre les Fox** (refuser, saboter) | petit ▲ | petit ▲ | ▼ |

Une faveur dit toujours ce qu'elle donne ET ce qu'elle coûte (par exemple +8 Reed, -4 Hill).

---

## 0 bis. Le barème : comment on gagne et on perd sa notoriété (proposition, 2026-11-12)

### Les règles

1. **Jamais automatique.** Acheter, vendre, travailler normalement ne change rien. Ce sont des **choix** qui comptent : accepter ou
   refuser une faveur, prendre parti, agir dans le territoire d'un clan.
2. **Chaque gain a son prix.** Aider un clan fait perdre chez ses rivaux, toujours écrit à l'avance sur la faveur (« +8 Reed, −4 Hill »).
3. **Les rivalités, en chiffres** (ce que perdent les autres, en part du gain) :

| On aide… | Hill | Reed | Fox |
|---|---|---|---|
| **les Hill** | gain | **−50 %** du gain | 0 |
| **les Reed** | **−50 %** du gain | gain | 0 |
| **les Fox** | **−40 %** du gain | **−40 %** du gain | gain |
| **contre les Fox** (refus, sabotage) | **+25 %** | **+25 %** | perte |

4. **Le rythme visé** (pour que ce soit un vrai chemin, pas un clic) : **Apprécié (+20) ≈ 3 faveurs moyennes** ; **Allié (+60) ≈ 8 à 10
   faveurs**, dont une ou deux grandes. Comme un gain chez l'un fait perdre chez l'autre, on ne peut pas être allié de tout le monde.
5. **Une faveur acceptée puis abandonnée** : le clan perd confiance (**−la moitié** du gain promis), les rivaux ne bougent pas.

### Les tailles de faveur

| Taille | Gain chez le clan | Exemple |
|---|---|---|
| **Petite** | +3 | une livraison, un service rapide |
| **Moyenne** | +7 | une faveur qui coûte du temps, de l'argent ou des bêtes |
| **Grande** | +15 | une faveur qui engage le joueur (prendre parti, convaincre, céder une terre) |
| **Décisive** | +25 | un tournant de l'histoire (trahir un clan, faire tomber quelqu'un) |

### Ce qui fait GAGNER (et perdre ailleurs)

| Clan | Action (choix du joueur) | Taille | Le clan | Hill | Reed | Fox |
|---|---|---|---|---|---|---|
| **Hill** | Livrer de la viande à leur boucher, en dessous du prix | Moyenne | +7 | — | −3 | 0 |
| **Hill** | Prêter un bon cheval pour leur rodéo | Petite | +3 | — | −1 | 0 |
| **Hill** | Rembourser la dette de Stanley en avance | Moyenne | +7 | — | 0 | 0 |
| **Hill** | Payer une « contribution » | Petite | +3 | — | −1 | 0 |
| **Hill** | Témoigner contre un Reed | Décisive | +25 | — | −12 | 0 |
| **Reed** | Apporter de l'eau et du foin au ranch du désert | Petite | +3 | −1 | — | 0 |
| **Reed** | Leur prêter de l'argent | Moyenne | +7 | −3 | — | 0 |
| **Reed** | Embaucher des gens du désert | Petite | +3 | −1 | — | 0 |
| **Reed** | Fermer les yeux sur leurs petits trafics | Moyenne | +7 | −3 | — | 0 |
| **Reed** | Les aider à reprendre une terre | Grande | +15 | −7 | — | 0 |
| **Fox** | Livrer œufs ou viande aux résidents | Petite | +3 | −1 | −1 | — |
| **Fox** | Laisser leur panneau « WE BUY RANCHES » sur sa clôture | Moyenne | +7 | −3 | −3 | — |
| **Fox** | Leur signaler un ranch en difficulté | Moyenne | +7 | −3 | −3 | — |
| **Fox** | Leur revendre une de ses parcelles | Grande | +15 | −6 | −6 | — |
| **Fox** | Convaincre un voisin de leur vendre son ranch | Grande | +15 | −6 | −6 | — |
| **Contre les Fox** | Refuser leur offre de rachat de son ranch | Moyenne | +2 | — | +2 | −7 |
| **Contre les Fox** | Aider un voisin à ne pas vendre aux Fox | Grande | +4 | — | +4 | −15 |

### Ce qui fait PERDRE (sans rien gagner)

| Action | Le clan touché |
|---|---|
| Abandonner une faveur acceptée | −la moitié du gain promis |
| Ne pas payer la dette à temps | Hill −7 |
| Une mauvaise action dans le territoire d'un clan (voler, frapper, abîmer) — quand ces systèmes existeront | ce clan −7 à −15 |
| Refuser une faveur | 0 (refuser n'est pas trahir ; seul le refus aux Fox compte, ci-dessus) |
| **Acheter, vendre, travailler normalement** | **0** (jamais automatique) |

---

## 0 ter. Ce que chaque clan apporte — avantages et inconvénients (proposition, 2026-11-12)

Benjamin : « chaque clan avec ses avantages et ses inconvénients ; il faut qu'à chaque fois il y ait des avantages ». Chaque clan a un
**rôle que les autres n'ont pas** : on ne peut pas tout avoir avec un seul.

| | **Hill — l'ordre et l'argent propre** | **Reed — la force et la débrouille** | **Fox — l'argent rapide et la croissance** |
|---|---|---|---|
| **Ce qu'ils te donnent quand tu es bien vu** | **prêts** de la banque (grandir avant d'avoir l'argent) ; **autorisations** de construire tout de suite (mairie) ; **le shérif te protège** (bêtes volées retrouvées, voleurs arrêtés) ; **meilleurs prix** chez les acheteurs de la ville (boucher, abattoir, magasins) ; le **rodéo** (primes, prestige, chevaux) | **des hommes fidèles** (employés pas chers qui ne partent pas ; **gardes** qui défendent ton ranch pendant les descentes) ; les **armes lourdes** ; **véhicules et pièces d'occasion** (casse) ; **foin et grain à crédit** ; les **mustangs** du désert (chevaux gratuits à débourrer) ; leurs **terres du désert** (sèches mais pas chères : la seule terre qui ne passe pas par les Fox) | **terres moins chères** (−25 / −40 %) et **en avant-première** (certains grands terrains vendus seulement à leurs amis) ; **petits boulots très bien payés** ; les **résidents achètent tes produits plus cher** (œufs, viande : un débouché à +30 %) ; **logements en ville pour tes employés** (ils travaillent mieux) ; leurs **avocats** (amendes du shérif annulées, saisies retardées) ; ils te **rachètent un terrain** quand tu as besoin d'argent |
| **Ce que ça te coûte d'être avec eux** | les Reed te voient comme un traître (plus d'armes, vols près du désert) ; les Hill réclament leur part (une **contribution** chaque semaine, des services de plus en plus lourds) | les **Hill te surveillent** (contrôles du shérif, amendes, autorisations lentes) ; les Reed sont pauvres : ils te **demandent de l'argent** (prêts, aides) ; les Fox te prennent pour un ennemi | **Hill ET Reed t'en veulent** (prix plus chers en ville, plus d'armes ni de foin à crédit, descentes) ; les habitants (hors résidences) te regardent mal ; un jour, les Fox **voudront ton ranch** : leur ami d'hier devient leur cible |
| **Quand tu es leur ennemi** | la banque exige tout, saisies ; le shérif ferme les yeux sur les vols contre toi ; plus d'autorisations ; prix forts en ville | ils volent tes bêtes la nuit ; ils arment tes ennemis ; personne ne t'aide dans le désert | terres au prix fort (+100 %) ; les résidents te dénoncent ; leurs avocats contre toi |
| **Système du jeu touché** | banque (nouveau), mairie (nouveau), shérif (§ 8), **vente des bêtes**, rodéo | **employés**, armes (nouveau), **véhicules**, **foin**, **chevaux sauvages**, terres | **agence** (fait), **vente des produits**, **employés**, terres |

En une phrase pour le joueur :
- **Hill** : la sécurité et l'argent « propre », au prix de ta liberté.
- **Reed** : des hommes et des armes, au prix de ton argent et des ennuis avec la loi.
- **Fox** : l'argent et la terre vite, au prix de tout le reste de Beckwood.

---

## 1. Les Hill — le pouvoir et l'ordre

**Ce qu'ils tiennent** (territoire : centre-ville, commerces, mairie, shérif, rodéo, leur domaine) :
- la **banque** (HILL NATIONAL BANK) : les **prêts**, et la **dette de Stanley** ;
- la **mairie** : les **autorisations** (construire, agrandir, ouvrir un commerce) ;
- le **shérif** : la **sécurité** (vols de bétail, amendes, contrôles) ;
- les **commerces de la ville** : les **prix** ;
- le **rodéo** : les **compétitions** de chevaux, le prestige.

| | Ce que le joueur gagne | Ce que le joueur perd |
|---|---|---|
| **Allié** | prêts à bas taux et plus gros ; autorisations tout de suite ; le shérif retrouve ses bêtes volées ; remises en ville ; invité aux grandes compétitions du rodéo ; acheteurs qui paient mieux sa viande | les Reed le voient comme un traître ; les Hill lui demandent des services de plus en plus lourds (et refuser coûte cher) |
| **Apprécié** | petite remise en ville ; dette plus souple (délai) ; inscription aux compétitions du rodéo | — |
| **Mal vu** | — | prix plus chers en ville ; autorisations lentes ; contrôles du shérif (amendes : bête hors clôture, véhicule) |
| **Ennemi** | les Reed l'accueillent plus volontiers | la banque exige la dette, plus d'intérêts ; plus aucune autorisation ; le shérif ferme les yeux sur les vols CONTRE lui ; interdit de rodéo |

**Faveurs possibles** (avec ce qui existe) : livrer de la viande à leur boucher en dessous du prix ; prêter un bon cheval pour le
rodéo ; payer une « contribution » ; refuser de vendre aux Fox ; témoigner contre un Reed.
**Au départ du jeu** : le joueur leur DOIT de l'argent (la dette de Stanley) — le premier lien, pas un choix.

---

## 2. Les Reed — l'entraide et la débrouille

**Ce qu'ils tiennent** (territoire : le désert, leur ranch, la casse ; REED FEED & SUPPLY en ville) : presque rien en argent, beaucoup en
hommes et en savoir :
- le **foin et le grain** (REED FEED & SUPPLY) ;
- la **casse** : **véhicules et pièces d'occasion** ;
- les **habitants du désert** : une **main-d'œuvre** pas chère et fidèle ;
- le **désert** lui-même : des **terres sèches pas chères**, les **chevaux sauvages** (mustangs) ;
- les **ARMES SOLIDES** (Benjamin, 2026-11-12) : les bonnes armes du jeu passent par eux (l'armurerie de la ville n'a que des armes
  très basiques). Plus le joueur est apprécié des Reed, meilleures sont les armes qu'ils lui proposent ;
- leurs **contacts** dans les commerces : des **informations** (ce que préparent les Hill et les Fox).

| | Ce que le joueur gagne | Ce que le joueur perd |
|---|---|---|
| **Allié** | leurs meilleures armes ; foin et grain moins chers, à crédit quand il est à sec ; véhicules d'occasion pas chers ; employés du désert fidèles (ne démissionnent pas, moins payés) ; accès aux chevaux sauvages du désert ; on le prévient avant un coup des Hill ou des Fox ; ils défendent son bétail | les Hill le surveillent (contrôles, autorisations plus lentes) |
| **Apprécié** | leurs premières armes solides ; petite remise au REED FEED et à la casse ; on l'aide quand il est en panne dans le désert | — |
| **Mal vu** | — | plus d'armes (il ne lui reste que l'armurerie de la ville) ; REED FEED et la casse lui vendent plus cher ; personne ne l'aide dans le désert |
| **Ennemi** | les Hill l'apprécient un peu plus | ils refusent de lui vendre ; ils arment ses ennemis ; ses employés du désert s'en vont ; des bêtes disparaissent près du désert |

**Faveurs possibles** : apporter de l'eau et du foin au ranch du désert ; leur prêter de l'argent (ils sont presque ruinés : l'argent
achète leur loyauté) ; embaucher des gens du désert ; réparer leur matériel ; fermer les yeux sur leurs petits trafics ; les aider à
reprendre une terre.
**Ce qui les rend uniques** : ils sont pauvres. Les aider COÛTE de l'argent au joueur, mais lui donne des gens et des facilités qui font
économiser sur la durée. Le chemin « lent mais solide ».

---

## 3. Les Fox — l'argent et la terre

**Ce qu'ils tiennent** (territoire : toutes les résidences, leur agence et son parking, leur villa ; FOX REALTY en ville) :
- **TOUTES les résidences de Beckwood** (Benjamin, 2026-11-12) : chaque maison du quartier résidentiel est à eux. Ce que ça veut dire
  dans le jeu :
  - les **habitants des résidences sont leurs locataires** : ils pensent comme les Fox (ou n'osent pas les contredire) ; ce qu'ils
    disent du joueur suit son statut chez les Fox ;
  - **loger quelqu'un en ville passe par eux** : une maison pour ses employés, pour lui plus tard — louée ou achetée aux Fox, à
    leur prix ;
  - les **loyers** sont un levier : bien vu, loyers bas ; mal vu, loyers qui montent, ou plus de maison du tout ;
- l'**immobilier** : les **terrains à vendre** ;
- beaucoup d'**argent** ;
- des **acheteurs riches** (les résidents) ;
- leur but : **racheter tous les ranchs** (dont le sien) pour y bâtir des hôtels.

| | Ce que le joueur gagne | Ce que le joueur perd |
|---|---|---|
| **Allié** | il voit les meilleurs terrains AVANT les autres, moins chers ; gros chèques pour leurs faveurs ; des investisseurs financent ses bâtiments ; les résidents achètent sa viande et ses chevaux plus cher ; des maisons en ville pour ses employés à petit loyer ; les résidents parlent bien de lui | les Hill ET les Reed le détestent un peu plus à chaque faveur ; les habitants hors résidences le regardent de travers |
| **Apprécié** | un terrain proposé de temps en temps ; une maison à louer en ville ; une première offre généreuse pour son ranch (qu'il peut refuser) | — |
| **Mal vu** | — | ils surenchérissent sur les terrains qu'il veut ; loyers qui montent ; les résidents l'évitent ; offres de rachat de plus en plus insistantes |
| **Ennemi** | les Hill et les Reed l'apprécient un peu plus | **pression** : plus aucune maison en ville (ses employés logés chez eux sont mis dehors) ; les résidents le dénoncent au shérif ; lettres d'avocats, rachat des terres autour de lui pour l'encercler, rachat de sa dette à la banque, ennuis sur ses terrains |

**Faveurs possibles** : laisser leur panneau « WE BUY RANCHES » sur sa clôture ; convaincre un voisin de vendre ; leur vendre une
parcelle ; leur signaler un ranch en difficulté ; livrer aux résidents (œufs, viande) ; entretenir les jardins ou les clôtures des
résidences (un petit travail en ville).
**Ce qui les rend uniques** : le chemin RAPIDE. L'argent des Fox accélère l'empire, mais tout Beckwood se retourne contre lui. La
tentation du jeu.

---

## 4. La progression : de rien à TOUT contrôler

**Le but** (Benjamin, 2026-11-12) : à la fin, le joueur a **tout** — les **commerces**, **toutes les armes**, des **amis fidèles qui
protègent ses ranchs**, **beaucoup de terres**. Il y arrive **petit à petit**.

Les quatre choses à prendre, et à qui on les prend :

| Ce qu'il faut avoir | Qui le tient au départ | Comment le joueur le prend (proposition) |
|---|---|---|
| **Les terres** | les Fox (agence : toutes les ventes de terrains) | les acheter par leur agence (prix selon son statut chez eux) ; plus tard, racheter ce que les Fox possèdent |
| **Les commerces** | les Hill (la ville) ; les Reed (REED FEED) ; les Fox (FOX REALTY) | racheter un commerce à son clan (il faut être assez respecté, ou que le clan soit à genoux) ; un commerce à lui rapporte chaque jour |
| **Les armes** | les **Reed** pour les armes solides (Benjamin) ; l'**armurerie** de la ville pour les armes très basiques | au début, les armes basiques de l'armurerie (pour tout le monde) ; les bonnes armes seulement par les Reed, selon son statut chez eux ; à la fin, avoir les deux sources : ses ennemis s'arment moins bien |
| **Des amis fidèles** | les Reed (les gens du désert) ; les Hill (leurs hommes) | des employés et des gardes LOYAUX : ils défendent ses ranchs pendant les descentes (§ 5) |

Les étapes (proposition) :

| Étape | Le joueur | Les clans |
|---|---|---|
| **1. Survivre** (ranch à poules endetté) | rembourse la dette, premières bêtes | inconnu partout ; la dette le lie aux Hill ; les Fox offrent de racheter son ranch ; seuls les Reed font crédit |
| **2. S'installer** (bêtes, premiers terrains, premiers employés) | achète ses premières terres (chez les Fox) ; choisit avec qui avancer | les premières faveurs ; il devient connu d'un ou deux clans |
| **3. Peser** (plusieurs ranchs, un nom) | ses premiers amis fidèles ; son premier commerce | les clans réagissent à sa TAILLE : premières descentes de ceux qui le détestent ; les autres veulent l'avoir de leur côté |
| **4. Dominer** | les armes, plusieurs commerces, beaucoup de terres, une troupe fidèle | il prend la place des clans un par un ; ce qui reste d'eux se ligue contre lui |
| **Fin : tout contrôler** | tout Beckwood | à décider : chaque clan soumis, allié ou chassé |

## 5. Les descentes : quand un clan vient sur ses terres

Direction donnée par Benjamin (2026-11-12, encore floue) : vols de bétail, intimidation ; un clan entre sur ses terres et réclame des
bêtes. Proposition :

- **Quand** : un clan qui le déteste (mal vu, et surtout ennemi) ; plus le joueur est GROS, plus ça arrive (il fait envie et il fait peur).
- **Comment** : des hommes du clan arrivent sur un de ses ranchs (à cheval ou en pick-up) et **réclament** des bêtes (« tes 3 plus
  belles vaches, ou ça finira mal »). Le joueur choisit :
  - **céder** : il perd les bêtes, le clan se calme un moment (petit gain de statut chez eux) ;
  - **refuser** : ils reviennent la nuit **voler** (bêtes qui disparaissent, clôture coupée) ou **intimident** (bêtes effrayées : les
    bruits qui font peur existent déjà, `Peur.md`) ;
  - **se défendre** : ses **amis fidèles** et ses **armes** les repoussent (le lien avec le but du jeu : sans protection, on cède).
- **Après** : se plaindre au **shérif** marche seulement si les Hill l'apprécient (et jamais contre les Hill eux-mêmes).
- Ce que chaque clan fait de pire (proposition) : **Hill** = amendes, saisies au nom de la dette, shérif qui laisse faire ; **Reed** =
  vols de bétail la nuit, depuis le désert ; **Fox** = pression légale (avocats, encerclement par les terres) et hommes de main qui
  intimident.

---

## 7. La narration : les actes (proposition, 2026-11-12)

Le principe : **chaque acte est un OBSTACLE qui empêche le joueur de bâtir son empire**, mis par un clan (ou plusieurs). Il le franchit
par le chemin qu'il choisit, avec les clans qu'il choisit ; le jeu ne s'arrête jamais (après le dernier acte, il continue de régner).
Chaque acte a plusieurs sorties, et la sortie choisie change l'acte suivant.

### Acte 1 — La dette (survivre) — EN GAME DESIGN

(2026-11-12, Benjamin : « explique-moi en gameplay pur, pas en histoire ». Chiffres FICTIFS, à régler avec le tableau Google.)

**But de l'acte** : faire passer la dette de Stanley à 0. **Contrainte** : une échéance à payer chaque semaine de jeu.
**Durée visée** : 3 semaines de jeu (validé le 2026-11-13 ; une journée = 15 min réelles, une semaine ≈ 1 h 45).

**1. La boucle de jeu (chaque semaine)**

| Étape | Ce que le joueur fait | Systèmes (existants en gras) |
|---|---|---|
| Produire | ramasser les œufs, élever ses bêtes | **poules, bovins, foin, eau** |
| Gagner de l'argent | vendre ses produits ; faire des petits boulots pour les clans | **magasins, boucher, abattoir** ; nouveau : les boulots |
| Payer | aller à la banque avant la fin du 7e jour, payer l'échéance | nouveau : la dette |
| Choisir | payer plus pour finir plus vite, ou garder l'argent pour grandir (une poule, un terrain) | — |

**2. La dette (nouveau système)**

| Règle | Valeur (fictive) |
|---|---|
| Dette de départ | **4 800 $** (validé le 2026-11-13) |
| Échéance | **1 600 $** chaque semaine (3 semaines), au guichet de la banque (dialogue : « Payer l'échéance ») |
| Payer plus | possible à chaque visite (« Rembourser 500 € », « Tout rembourser ») : la dette baisse d'autant |
| Affichage | un **objectif** à gauche : « Payer la banque » ; coché quand l'échéance de la semaine est payée |

**3. Ne pas payer : ce qui arrive (des conséquences concrètes, pas du texte)**

| Échéances manquées | Conséquence |
|---|---|
| 1re | +10 % de l'échéance (pénalité), Hill −3 |
| 2e | **saisie d'une bête** : les hommes des Hill viennent chercher ta bête la plus chère ; Hill −5 |
| 3e | **saisie d'un terrain** (ou de ton meilleur bâtiment) ; Hill −10 ; contrôles du shérif |
| ensuite | une saisie par semaine, jusqu'à ce qu'il paie |

Jamais de « game over » : la maison et le lit de départ restent ; on peut toujours repartir.

**4. Les trois façons de sortir de la dette (le choix du joueur)**

| Sortie | Condition | Ce qu'il fait | Résultat |
|---|---|---|---|
| **Payer** | — | les échéances, ou tout d'un coup | dette 0 ; Hill +7 ; la banque peut lui **prêter** (acte 2) |
| **Les Reed l'effacent** | Reed ≥ +40 (apprécié) | le contact Reed propose ; une nuit, il va à la banque avec eux | dette 0 ; Reed +25 ; Hill −40 (presque ennemi) |
| **Les Fox la rachètent** | Fox ≥ +20 | la secrétaire propose ; il signe | dette envers les Hill 0 ; il doit aux Fox **6 services en 8 semaines** (point 8) ; Hill −10, Fox +10 |

**5. Les petits boulots (comment il gagne de l'argent ET du statut au début)**

Le joueur va voir un contact et **demande du travail**. Au départ (inconnu), seulement des petits boulots, un par jour et par clan :

| Contact | Petit boulot | Ce que le joueur fait en jeu | Paye | Statut |
|---|---|---|---|---|
| Secrétaire des **Fox** | Livraison aux résidences | porter 6 œufs dans la boîte aux lettres d'une maison du quartier | 2 × le prix du magasin | Fox +3, Hill −1, Reed −1 |
| **Reed** (REED FEED) | L'eau du désert | porter 2 bonbonnes d'eau au ranch des Reed | en nature : 1 stock de foin | Reed +3, Hill −1 |
| **Reed** (REED FEED) | Foin à crédit | acheter du foin maintenant, payer dans les 7 jours (sans intérêts) | — | payé à temps : Reed +2 ; en retard : Reed −5 |
| Banquier des **Hill** | Le boucher a faim | amener 1 bête au boucher de la ville, au prix fixé par les Hill (en dessous du marché) | le prix bas | Hill +4, Reed −2 ; et **une semaine de délai** sur l'échéance |

Plus le joueur monte chez un clan, plus les boulots sont gros (et mieux payés) : palier Apprécié = boulots moyens (+7), etc.

**6. Fin de l'acte 1**

Quand la dette est à 0 (par n'importe quelle sortie) : objectif coché, et ce qui s'ouvre dépend de la sortie (prêt de la banque,
amitié des Reed, ou dette envers les Fox). Le jeu continue avec l'acte 2.

**7. Les chiffres de la dette se calent sur ce que le joueur GAGNE** (Benjamin : « si la dette coûte 3 000 et qu'il gagne 200 € par
semaine, ça pose problème ») — on ne fixe pas la dette au hasard :
- **mesurer** d'abord ce que gagne un joueur de début, par semaine de jeu (poules, puis une ou deux bêtes) : le suivi de partie existe
  (`Playtest.md` : argent, ventes, achats, temps, en JSON + CSV) ; une partie jouée par Benjamin donne le revenu NET réel ;
- **règle** : l'**échéance ≈ 35 % du revenu net d'une semaine** (il lui reste de quoi grandir) ; la **dette ≈ 5 semaines** de ce revenu
  (payée en 4 à 6 semaines selon qu'il rembourse plus ou non) ;
- dette et échéance sont des **réglages** (ReglagesRanch), à remplir depuis son tableau Google.
Exemple : s'il gagne 600 € nets par semaine au début, échéance ≈ 200 €, dette ≈ 3 000 €.

**8. Les Fox rachètent la dette : des SERVICES (décidé le 2026-11-12, option B)**

(La première version — un terrain en garantie où l'on ne peut pas construire — est refusée par Benjamin : « un terrain où tu ne peux pas
construire ne sert à rien » ; « quand tu veux » et « dans un délai » se contredisaient.)

> **Les Fox paient sa dette aux Hill. En échange, il leur doit 6 services, à faire en 8 semaines.**

- Plus aucune échéance chez les Hill ; il ne paie rien en argent.
- Les services = les faveurs des Fox (livraisons aux résidences, leur panneau sur sa clôture, signaler un ranch en difficulté,
  convaincre un voisin…) : chacun le fait monter chez les Fox et descendre chez les Hill et les Reed (barème § 0 bis). Il devient
  « l'homme des Fox ».
- Le compte est montré comme un objectif (« Services pour les Fox : 2 / 6 »).

**Les conséquences (décidé le 2026-11-12, après plusieurs versions refusées : avocat, facture, saisies, minuteur de rancune)** :
- **Refuser ou oublier, c'est pareil** : seul compte ce qui n'est pas fait à la date (sinon le joueur prendrait le plus avantageux).
- **Chaque service non fait à la date : Fox −10.** S'il en manque 6 : −60, **ennemi** des Fox.
- **Pas d'interdiction, pas de minuteur** (Benjamin : « il faut qu'il ait la possibilité d'acheter, mais plus cher » ; « pas ouf
  d'avoir un temps ») : le **prix des terres suit son statut chez les Fox**, en continu (agence : mal vu +50 %, ennemi +100 %). Tant
  qu'il est mal vu, il paie plus ; pour revenir à des prix normaux, il remonte chez eux par des faveurs — qui lui coûtent chez les Hill
  et les Reed (barème § 0 bis). C'est lui qui décide quand réparer.
- Ne pas faire les services est donc un **vrai choix** : la dette effacée sans payer, contre des terres plus chères pendant longtemps.
- (Benjamin n'est « pas très fan » des versions avec avocat et saisies ; cette version-ci est la plus simple. À revoir en jeu.)

**9. Les saisies : ce que le joueur peut faire face aux hommes des Hill**

Une saisie = un **événement** : deux hommes des Hill arrivent en pick-up avec une remorque, vont vers sa bête la plus chère. Le joueur
choisit :
| Choix | Ce qui se passe |
|---|---|
| **Les laisser faire** | il perd la bête ; Hill −5 ; la dette baisse de sa valeur |
| **Payer sur place** | l'échéance + la pénalité : ils repartent sans la bête |
| **Leur tenir tête** (sans armes) | possible seulement s'il est **craint ou protégé** : des amis fidèles présents, ou très connu ; ils repartent ; Hill −10, la saisie revient la semaine suivante, plus nombreux |
| **Les attaquer, les tuer** | point de non-retour : **guerre ouverte avec les Hill** (Hill −60 : ennemi), le shérif le recherche (contrôles, arrestation possible : amende, journées perdues), les descentes deviennent armées ; les Reed apprécient (+10). À décider avec Benjamin : la violence (armes, morts) est-elle dans le jeu, et jusqu'où ? |

**Ce qu'il faut coder pour l'acte 1** (dans l'ordre) : la dette (échéances, guichet, objectif) → les saisies → les petits boulots (une
demande = un objectif, livrer un objet à un endroit) → les deux sorties Reed et Fox.

### Acte 2 — La terre (s'installer)

Pour grandir, il lui faut des terres. Elles passent toutes par les **Fox**, qui veulent les ranchs pour leurs hôtels : plus il achète,
plus il les gêne. Obstacles : les Fox surenchérissent, rachètent les terres autour de lui ; les **Hill** (mairie) traînent ses
autorisations de construire. Sorties : s'entendre avec les Fox (cher en statut chez les autres), passer par les terres sèches des Reed
(désert), obtenir les autorisations des Hill par des services.

### Acte 3 — La pression (peser)

Il pèse : il fait envie et il fait peur. Les clans qui le détestent font des **descentes** (§ 5) : racket de bêtes, vols la nuit,
intimidation ; les Hill font pleuvoir les contrôles et les amendes. Obstacle : se protéger. Sorties : des **amis fidèles** et des
**armes** (Reed), la protection du shérif (Hill), l'argent pour acheter la paix (Fox).

### Acte 4 — La ville (dominer)

Il veut les commerces, les armes, la ville. Les clans qui restent **s'allient contre lui**. Il prend leur place un par un : racheter
les commerces, l'armurerie, faire tomber la banque des Hill, chasser ou soumettre les Fox, faire des Reed ses alliés… ou les écraser.

### Après : l'empire

Tout Beckwood est à lui. Le jeu continue (élevage, chevaux, compétitions, nouveaux terrains) ; les clans soumis ou alliés restent dans
le monde.

---

## 8. Les armes et la loi (décidé le 2026-11-12 ; détail à concevoir)

**Benjamin** : « pas un truc à la GTA aussi poussé, mais stylé et cohérent : si tu sors une arme, les PNJ réagissent ; tu ne peux pas
sortir une arme partout ; si tu tues un PNJ en pleine ville et qu'un PNJ te voit, il appelle la police, et la police arrive ». On peut
donc tuer, avec des conséquences lourdes et logiques.

Proposition de mécanique (s'appuie sur l'existant : les bruits `Bruits.Emettre`, la mémoire des PNJ `MemoirePnj`, et l'étape 6
« événements et souvenirs » de `Pnj.md`) :

| Ce que fait le joueur | Ce que fait le monde |
|---|---|
| **Arme rangée** | rien |
| **Arme sortie** (en main) | les PNJ qui la voient s'inquiètent : ils s'écartent, les commerçants refusent de le servir ; en ville, un témoin peut prévenir le shérif (« un homme armé ») |
| **Arme pointée sur quelqu'un** | il lève les mains ou s'enfuit ; les témoins fuient et appellent |
| **Tir** | un **bruit fort** (comme le klaxon pour les bêtes) : tout le monde l'entend dans un rayon, les bêtes ont peur, les PNJ fuient |
| **Un PNJ tué** | chaque **témoin** (qui l'a vu, ou entendu de près) le **retient** ; s'il peut, il **appelle le shérif** ; sans témoin, personne ne sait (pour l'instant) |

**Le shérif** (les Hill) : appelé, il **arrive** depuis son bureau (le temps du trajet compte) ; il cherche le joueur là où le témoin l'a
vu ; s'il le trouve : arrestation (amende, journées perdues, l'arme saisie) ; s'il fuit : il est **recherché** quelques jours (contrôles
en ville). Statut : meurtre = clan de la victime très en colère (−30 à −60), Hill en colère (l'ordre).

**Le territoire compte** :
| Où | Les témoins |
|---|---|
| **Ville (Hill)** | appellent le shérif tout de suite |
| **Résidences (Fox)** | appellent le shérif, et les Fox l'apprennent |
| **Désert (Reed)** | n'appellent PAS le shérif (ils détestent les Hill) : ils règlent leurs comptes eux-mêmes ; les Reed l'apprennent |
| **Terre neutre** | personne en général : il faut un témoin sur place |

À concevoir plus tard : les armes elles-mêmes (armurerie des Hill : basiques ; Reed : solides), le combat (viser, toucher), ce que les
PNJ retiennent et racontent (rumeurs, étape 7 de `Pnj.md`).

---

## 9. RÉCAP DE A À Z, en mécaniques (proposition, 2026-11-12)

Benjamin : « le joueur choisit un clan ; à partir de quel moment ? faut-il tout racheter ? à quel moment il peut détenir les Fox ? fais
un récap de A à Z ».

### Les jauges

| Jauge | Ce que c'est | Où on la voit |
|---|---|---|
| **Argent** | existe | en haut à droite |
| **Notoriété par clan** | −100 à +100, une par clan (existe) | la barre du statut |
| **Taille du ranch** | terres + bêtes + bâtiments : ce qui attire les clans (envie, peur) | (calculée) |
| **Hommes** | ses employés et gardes fidèles | page Salariés du PC |
| **Puissance de chaque clan** | 0 à 100 ; chaque clan part à 100 (Reed : 40, ils sont ruinés) | une jauge par clan (le futur téléphone) |
| **Piliers** | les lieux qui font la puissance d'un clan (ci-dessous) | la carte : à lui = dans sa couleur |

### Les piliers de chaque clan

| Clan | Piliers |
|---|---|
| **Hill** | banque, mairie, armurerie, bureau du shérif, commerces de la ville |
| **Reed** | REED FEED & SUPPLY, casse, ranch du désert |
| **Fox** | agence, résidences, villa |

### Phase 1 — Survivre (la dette)
- **Fait** : produire, vendre, petits boulots, payer la banque chaque semaine (§ 7, acte 1).
- **Fin** : dette à 0 (payée, effacée par les Reed, ou rachetée par les Fox).

### Phase 2 — Se faire des alliés (PAS de pacte unique)
(Le « pacte avec un seul clan » est retiré, Benjamin : « ça veut dire qu'on ne peut pas avoir des avantages chez deux clans, comme on
disait au début ».)
- **Fait** : petits boulots puis faveurs auprès des clans de son choix ; sa notoriété monte chez certains, baisse chez d'autres
  (barème § 0 bis).
- **Pas de moment unique de choix** : un clan est son **ALLIÉ** dès qu'il dépasse **+60**, et le reste tant qu'il y est. Il peut en avoir
  **DEUX** en même temps ; jamais les trois.
- **Les combinaisons possibles** (à cause des rivalités du barème) :
| Alliés | Possible ? | Pourquoi |
|---|---|---|
| **Reed + Fox** | oui | aider les Reed ne coûte rien chez les Fox ; aider les Fox coûte un peu chez les Reed (il faut compenser) — les Hill contre lui |
| **Hill + Fox** | oui | même chose — les Reed contre lui |
| **Hill + Reed** | très difficile | rivaux : chaque gain chez l'un coûte la moitié chez l'autre — on peut être apprécié des deux, pas allié des deux |
- **Ce que donne un allié** : tous ses avantages (§ 0 ter) ; il le défend pendant les descentes. Le clan contre lui fait les descentes.

### Phase 3 — Grandir sous pression
- **Fait** : acheter des terres, des bêtes, des bâtiments, embaucher.
- **Ce qui arrive** : plus sa **taille** grandit, plus les clans qui ne l'aiment pas font des **descentes** (racket, vols, intimidation,
  § 5). Il lui faut des **hommes** (gardes) et des **armes** pour les repousser.
- **Repousser une descente** fait baisser la **puissance** du clan qui l'a lancée (il perd des hommes, de l'argent, la face).

### Phase 4 — Faire tomber le clan contre lui (prendre ses piliers)
- **Un pilier se prend d'UNE seule façon : en le RACHETANT**, quand la **puissance** du clan est **sous 40** (il a besoin d'argent, il
  vend), à un prix élevé. (« Le prendre de force avec plus d'hommes » est retiré : Benjamin, « ça ne veut rien dire ».)
- **La force sert à AFFAIBLIR, pas à prendre** : ce qui fait baisser la puissance d'un clan, action par action :
| Clan | Ce qui fait baisser sa puissance |
|---|---|
| **Hill** | chaque **descente repoussée** (−10) ; la **dette effacée** par les Reed (−15) ; un **commerce de la ville racheté** (−10, quand il y en a un à vendre) ; le shérif ridiculisé (une arrestation ratée, −5) |
| **Reed** | chaque **descente repoussée** (−10) ; leurs **clients** qui passent chez lui (il vend du foin moins cher, −5) ; leurs **hommes embauchés** par lui (−5 chacun) |
| **Fox** | chaque **descente repoussée** (−10) ; chaque **terrain acheté avant eux** (−5) ; chaque **voisin aidé à ne pas leur vendre** (−10) ; chaque **offre refusée** (−3) |
- Les **alliés** l'aident : ils font baisser eux aussi la puissance du clan contre lui (leurs propres descentes, leurs affaires).
- **Quand un clan n'a plus de piliers, il est TOMBÉ.** Il choisit : **soumis** (il travaille pour lui : ses avantages sont à lui) ou
  **chassé** (il quitte Beckwood ; son territoire est à lui).

### Exemple : « détenir les Fox »
1. Il gêne leurs affaires : il achète les terrains qu'ils voulaient, aide les voisins à ne pas leur vendre, refuse leurs offres → leur
   **puissance** baisse (et sa notoriété chez eux aussi).
2. Il repousse leurs hommes de main quand ils viennent faire pression → leur puissance baisse encore.
3. Sous 40 : l'**agence** est à vendre (cher) → il l'achète : **il vend lui-même les terres** de Beckwood.
4. Puis les **résidences** (il devient le propriétaire des maisons : les loyers sont à lui).
5. Plus de piliers : les **Fox sont tombés** → soumis (ils gèrent l'immobilier pour lui) ou chassés (la villa est à lui).
(Dans cet exemple, ses alliés sont les Hill et/ou les Reed.)

### Idée pour plus tard : la FIDÉLITÉ des employés (Benjamin, 2026-11-12, « on n'y est pas encore »)
Chaque employé a une **jauge de fidélité**. Sous un certain seuil, il peut **se retourner contre le joueur** : donner des informations à
un clan (où sont ses bêtes, quand il est absent), aider une descente, voler, démissionner. À concevoir avec les employés et les
« Hommes » (phase 3) : ce qui la fait monter ou baisser (salaire, traitement, clan d'origine — un homme des Reed et un pacte avec les
Hill…).

### La fin
- **Contrôler Beckwood** = tous les piliers sont **à lui ou à ses alliés**. Les territoires de la carte sont dans sa couleur ou celle de
  ses alliés.
- **La fin la plus courante** : **deux alliés, le troisième clan tombé**. Plus dur : un seul allié et deux clans tombés ; le plus dur :
  aucun allié, les trois tombés (les clans restants s'allient contre lui).
- **Le jeu continue** ensuite (ranch, chevaux, compétitions).

---

## 6. Questions à trancher ensemble

1. **Les paliers** (-60 / -20 / +20 / +60) : ça te va ?
2. **Ce que chaque clan tient** : faut-il ajouter ou retirer quelque chose (la banque aux Hill, la casse et le foin aux Reed) ?
3. **Les armes** (décidé : solides chez les Reed, basiques à l'armurerie des Hill) : à quoi servent-elles dans le jeu ? — plus tard.
4. **Les résidences** : loger ses employés en ville (chez les Fox) a-t-il un intérêt dans le jeu (temps de trajet, moral), ou
   restent-ils logés au ranch ?
5. **La fin** : une fois tout contrôlé, que deviennent les clans (soumis, alliés, chassés) ?
6. **Par quoi commencer** : proposition de Claude : **la terre chez les Fox** (l'agence vend les terrains, prix selon le statut chez
   eux) — c'est le cœur de la progression et ça branche tout de suite le statut sur ce que le joueur veut le plus.

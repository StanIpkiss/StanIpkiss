# Le marquage au fer

Relu le 2026-12-18 (1er essai de Benjamin : fer qui quittait la main, marque invisible, bête qui bougeait → corrigés, **pas revus en jeu**). PROTOTYPE, seulement dans la scène de la négociation.

**Pourquoi** (Benjamin, 2026-12-18) : « qu'on marque les bêtes qu'on achète » ; « il peut pas se tromper le joueur », « il faut que ça se
fasse une fois », « s'il doit le faire beaucoup de fois, faut que ça soit satisfaisant », pas un mini-jeu ; le fer est un vrai objet, ni
apparu ni disparu ; « le fer offert au départ ». Peser les bêtes avec un objet est refusé (on garde le poids du lasso) : `GameDesign.md` § 9.

## Comment ça marche

1. **Le brasero** (`Objets/Brasero.cs`) : trois pieds, une vasque, des braises qui vacillent, une petite lumière, un filet de fumée. Le fer
   y est planté, la tête dans les braises. [E] sur le brasero (ou sur le fer) : « Prendre le fer » ; fer en main, [E] sur le brasero :
   « Reposer le fer ». Posé tout près de sa place (0,6 m), un fer s'y replante.
2. **Le fer** (`Objets/FerAMarquer.cs`, prefab `Objets/FerAMarquer`, `TypeObjet.FerAMarquer`) : tenu à une main par la poignée, le bout
   toujours rouge. **Clic gauche** sur une de ses bêtes **pas encore marquée**, sa hanche à portée de bras (1,9 m des yeux, `portee`) : le fer va à
   sa hanche du côté du joueur sans quitter la main (la tige revient vers la main), appuie (0,6 s : grésillement, fumée, petite
   secousse de la vue), revient (0,45 s). **La bête ne bouge plus** : le fer en main à moins de 4 m (`distanceCalme`), une bête pas
   marquée s'arrête et attend (le joueur ne la pousse plus) ; celle qu'on marque reste immobile pendant le geste (`FerAMarquer.Retient`).
   Pendant le geste, **le joueur ne peut pas reculer** de plus de 0,4 m (`reculMax`) : au-delà, il est retenu (2e essai : en reculant, le fer
   restait collé sur la bête). On ne peut pas rater ; une bête déjà marquée,
   d'un autre, sauvage ou dans un van : rien.
3. **La marque** (`Animaux/MarqueFer.cs`) : sur la hanche, 20 cm, rouge orangé puis sombre en 4 s, pour toujours. La bête meugle et
   tressaille. Le dessin (un rond barré) est **provisoire** : la vraie marque du ranch se dessinera avec Benjamin. C'est un carré éclairé
   (URP Lit, découpé sur le dessin, émissif quand il est chaud), posé 6 mm au-dessus de la peau. La hanche est mesurée une fois par
   modèle : la vache est faite de blocs ; au quart arrière du plus gros (le corps), à 60 % de sa hauteur, sur le bord le plus écarté des
   blocs qui passent là (1er essai : mesurée sur la boîte de toute la bête, la marque était DANS le corps).
4. **À quoi elle sert : récupérer une bête volée** (2026-12-18, validé : « oui j'aime bien », « seulement les clients fidèles me le
   signalent »). Quand les Hill repartent avec leur chargement (`VolDeBetes.Disparaitre`), une bête **marquée** n'est pas détruite : ils la
   revendent (`Clans/BetesVolees.Revendre`) dans l'enclos de vente d'un commerçant (au hasard parmi ceux qui en ont un ; sinon n'importe
   quel enclos de vente). Elle y flâne `ReglagesRanch.joursBeteVoleeEnVente` jours (2), sans compter comme à toi (`Bovin.AuJoueur` faux
   tant qu'elle est volée : ni livrée, ni promise). Le lasso dessus (2026-12-20 ; avant : [E]) : elle est reprise (`Bovin.Reprendre`). Le délai passé, elle
   s'en va dès qu'on ne la voit plus. **Un commerçant FIDÈLE t'écrit au téléphone** (« Les Hill viennent de me livrer une bête qui porte ta
   marque… » ; il devient un contact) ; les autres ne disent rien, il faut passer voir. **Sans marque**, elle est perdue, comme avant.

## La sauvegarde

`BeteSauvee.marque` (0 pas marquée, toute ancienne partie ; 1 hanche droite ; −1 gauche) ; au chargement, la marque revient déjà froide.
`BeteSauvee.voleeJusqua` (0 : chez toi) : une bête volée en vente est sauvée dans l'enclos où elle est, avec son dernier jour. Le message
du téléphone n'est pas sauvé (comme les autres messages des commerçants).
Le fer comme les autres objets (`Partie.fersSauves`, posé ou dans l'inventaire ; sur le brasero, il y est replanté).

## L'essai

« Négocier : en direct » → ligne « MARQUAGE » (bêtes marquées / bêtes, où est le fer), boutons « Le fer en main, 3 bêtes pas marquées devant
moi » et « Effacer toutes les marques » ; ligne « VOL » (bêtes volées en vente, niveau de Sam), boutons « Les Hill volent 2 bêtes (1 marquée,
1 non) » (la fin d'un vrai vol, sans le pick-up : la marquée part dans l'enclos de Sam, l'autre est perdue), « Me mettre devant l'enclos de
Sam », « Fin des jours (elle part) ». Le niveau de Sam se change avec ses boutons habituels de la fenêtre. Journal : `Logs/Tests/marquage.txt`. Construit par `ConstruireBrasero`
(`Editor/Outils/SceneEssaiNegociation.cs`), devant le pâturage, à gauche de sa barrière.

## Pas encore

- Le brasero et le fer ne sont que dans la scène de la négociation (pas au ranch de départ de la carte).
- Les sons sont provisoires (grésillement fabriqué ; meuglement de `SonsBetes`). Le grésillement n'est pas déclaré comme bruit (`Peur.md`) : doux.
- Le dessin de la marque.
- Le vrai vol n'est pas dans la scène de la négociation (bouton qui simule sa fin).

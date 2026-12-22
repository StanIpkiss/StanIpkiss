# En cours

Demandes de Benjamin pour la tâche en cours, une ligne par point. Court : un point validé en jeu sort, tâche finie = liste vidée.

## L'appli Contrats et les tâches (2026-12-22) : rendu VALIDÉ (« nickel », « c'est cool ce qu'on a fait »)

1. reste à essayer : « il faut qu'on sauvegarde les contrats, c'est très important » ([F5], puis recharger)
2. ensuite, supprimer leurs deux boutons d'essai et les tâches fictives

## Le pâturage à la clôture (2026-12-22) : support, botte, ficelle, fourche, foin en vraie paille VALIDÉS en scène d'essai (« t'as trop géré »)

1. PROCHAINE ÉTAPE : « avoir l'ordinateur à côté pour tester, pour ajouter un pâturage »
2. « améliorer la façon de placer les éléments, côte à côte, pour que ça matche »
3. « la vraie paille, on peut le mettre dans tout le jeu » : dans tous les râteliers (pâturages, box, écuries) : fait, à voir dans le vrai jeu
4. en passant dans le vrai jeu : sauver la botte entamée, la ficelle, la fourche accrochée

## Avant la confrontation (2026-12-22)

2. « la navigation des livreurs, ça bug : il tournait en rond devant la boucherie » : corrigé, à essayer
3. « les PNJ en général, conduite, marche : un système solide et intelligent, autonome » : camion, Hill, voleurs faits ; à pied, un PNJ planté recalcule son chemin ; voitures de la ville et poursuite pas touchées
4. « améliorer le pâturage » : « des trucs que j'avais mis au début et que je pense pouvoir changer » : lesquels, à voir avec lui
5. le foin en BOTTES : VALIDÉ (« je suis grave d'accord, ça serait beaucoup mieux »), pas codé ; comment on les pose et les range : à voir avec lui (« dans l'ordinateur, on la pose, bon, sans plus »)
5 bis. le pâturage : « toutes ces choses, ça prend de l'espace » (fer, compost…), « je trouve pas ça encore agréable en jeu à faire », « il n'y a pas de cohérence » ; tout accrocher à la clôture : VALIDÉ (« j'aime beaucoup l'idée »), pas codé ; chaque pâturage garde son râtelier et son abreuvoir (partagés : REFUSÉ)
6. ensuite, la confrontation avec les Hill sur la route (voler les bêtes ou saboter : pas répondu)

## Mettre son argent sur la table (2026-12-22), chez Sam, scène d'essai : validé (« on peut tester ça »), codé, à essayer

1. « on teste la première approche du commerçant : je mets mon argent sur la table » : une promesse de bêtes + une mise
2. « sentir qu'il a un enjeu », « qu'on gagne la négociation »
3. ni hasard, ni magasin à surveiller

4. « les chiffres, ils sont bons » : mises : 2 bêtes / 500 $, 4 / 1 000 $, 6 / 1 500 $, en 3 jours, 500 kg par bête
5. réussi : mise rendue + bêtes payées ; 2 = il négocie, 4 = « il te teste », 6 = « client »
6. raté : il garde la mise, les bêtes restent au joueur ; « on perd juste les sous et après on peut refaire » (dès le lendemain)
7. « j'aimerais pouvoir tester chaque étape », « là où ça échoue, là où ça réussit » : fenêtre « Étape par étape », codée, à essayer (l'échec d'abord) ; à supprimer une fois la mécanique validée
8. remplace la bête de 500 kg chez Sam, le temps de l'essai (l'ancien code reste) ; le supermarché ne change pas
9. ENSUITE, une fois la mécanique validée en jeu : « il faut qu'on teste les chiffres dans le tableau pour que ça soit cohérent avec le jeu » (Google Sheet)

## Ce que demande le commerçant (2026-12-21), Sam seul : les 7 points codés, à essayer

1. « un nombre de taureaux et un nombre de vaches »
2. « le poids aussi : des commerçants, ils ont un poids, comme on avait dit »
3. « il faut que le joueur il puisse le faire, faut pas que ça soit random, sinon trop punitif »
4. « il faut qu'on puisse négocier », « un truc cohérent »
5. « un juste milieu entre ce qu'on peut livrer et un peu de défi », pas exactement le nombre de bêtes prêtes
6. délai loupé : « la fidélité, elle diminue, il faut que ça soit clair »
7. « chaque commerçant a plus une demande en particulier » : « on essaye avec Sam »
8. l'écran de négociation : « c'est vraiment pas lisible, il y en a partout » : refait en tableau, à revoir
9. « checker combien de bêtes on avait », et « dans la mission, on voyait sur combien de bêtes le joueur a pris » : codé, à essayer
10. après l'heure, « je pouvais plus interagir avec le commerçant… il faut un feedback » : codé, à essayer
11. « mettre à jour tous les commerçants possibles, chaque mission pour chaque commerçant, leurs spécificités » : on garde les cinq, le supermarché d'abord ; « on va rien coder », se mettre d'accord sur un tableau

## La bête au lasso ne se laisse pas faire (2026-12-21) : « franchement incroyable ! »

1. « elle se cabre et les pattes arrière se déplacent, en vrai c'est pas possible… faut que ça soit cohérent » : codé, à essayer

## Quand on bloque quelqu'un, il s'énerve (2026-12-21) : « merci c'est niquel »

1. « vérifier qu'il n'y a aucun problème si je livre à l'abattoir alors que les Hill livrent, et vice versa » : à essayer
2. « un debug pour tester quand je livre et que les Hill arrivent » : fait, à essayer
3. pas encore vu : le camion de l'abattoir et les voitures de la ville bloqués

## Quand les Hill livrent (2026-12-21) : codé, à essayer

1. « une tranche entre 10 h et 16 h, ou 17 h », « à chaque fois au hasard »
2. « que le joueur puisse voir que les livraisons, elles se font » : plus rien la nuit
3. les caisses rouges qui restent visibles : « j'aime bien, je suis d'accord »
4. « ok un jour sur deux »
5. le joueur reste au quai : « ils finissent par repartir »

## Le camion bloqué et la mauvaise bête (2026-12-21) : codé, à essayer

1. « le camion était bloqué et ne retournait plus à l'abattoir » : « il faudrait régler »
2. « un feedback si on se trompe de bête » : le poids n'est pas bon, on emmène une bête pas demandée

## Des caisses aux barquettes (2026-12-21) : « c'est sympa », « dans l'ensemble, c'est plutôt pas mal »

1. pas encore vu : les Hill qui livrent 4 bêtes (« oui fais ça »)
2. À valider : 1 caisse = 4 barquettes
3. À valider : un commerçant pas fidèle est moins pressé (les Hill gardent sa vitrine garnie), donc paye moins

## Livrer à l'abattoir (2026-12-21) : « ça fonctionne bien » (transpalette de Sam, livreurs qui repartent, bouton « directement chez Sam »)

1. À décider : « je sais pas ce qu'on peut faire de la palette » (essai : Sam la sort, les livreurs la reprennent)
2. pas encore vu : les Hill qui livrent à l'abattoir
3. ENSUITE : « l'employé du joueur livre automatiquement chez l'abattoir »

## Du veau au taureau, dans Blender (2026-12-20)

1. « importer vraiment le mesh réel du taureau » : il est déjà dans `Bovins/Taureau.blend` ; dans le jeu, à l'essai seulement (point 11)
2. « une évolution entre le veau et le taureau, cohérente » : 4 âges côte à côte (veau, jeune, presque adulte, taureau) : fait, à valider
3. « j'ai mon mesh de veau dans les fichiers du jeu » : pas trouvé ; veau fait à partir du taureau et de ses 4 images
4. relier la croissance à la santé : fait dans l'essai (la vache négligée), à valider
5. « que les animations soient de la même frame » que les chevaux : taureau et 4 âges passés de 24 à 30 images par seconde, même mouvement : fait
6. « teste la hauteur en comparant un caractère du jeu » : John et le cheval à côté, hauteur écrite dessous : fait, tailles à valider
7. « améliorer les petites cornes sur le deuxième veau », leur contour : refaites (jeune et presque adulte) : fait, à valider
8. « range les fichiers » : vache dans `Animals/Bovins`, deux remorques et camion-citerne dans `Vehicules/source`, 4 images dans `Bovins/References/Vache` : fait
9. la vache, dans l'ordre : topologie, rig, robe, animations
   - pis et museau refaits : « beaucoup mieux, j'aime bien »
   - ventre arrondi, creux des côtés, rig avec tétines : « vraiment pas mal »
   - tête, cou et tétines plus souples : « j'aime beaucoup »
   - la même chose « sur le taureau » : fait sur le taureau adulte (« merci beaucoup »), puis « à toutes les bêtes » : veau, jeune, presque adulte : fait, à valider
   - « une robe qui se différencie du taureau » : rousse et noire, « on va garder les deux robes »
   - « améliorer le contour des yeux de la vache marron » : fait, à valider
   - « une petite vache, et qu'on voit l'évolution de la vache » : 4 âges (petite vache, génisse, jeune vache, adulte), dans les deux robes : fait, à valider
10. le cheval : « laisse-le comme ça, c'est très bien »
11. « fais la A » (croissance par étapes) « et après montre-moi l'évolution » : scène d'essai, TOUT LANCER « la croissance des bêtes » : fait, à essayer
12. « les couleurs, c'est très foncé, il faut que ça soit un peu comme Blender » : corrigé, à revoir
13. « son cou, ça se balance trop, c'est pas du tout naturel » (marche, etc.) : calmé sur les 8 âges, à revoir
14. « elle marche trop vite, c'est pas naturel » : vitesse réglée sur les pattes : fait (« niquel »)
15. « quand elle tourne, il n'y a pas d'orientation » : tête, cou, puis corps, sabots plantés : fait (« niquel »)
16. « changer tous les prototypes, les supprimer et mettre les nouveaux » : fait ; à essayer en jeu : lasso, corde, marque au fer, van, boire et manger
17. « les veaux n'ont pas de tétines » : fait sur les petites femelles
Ensuite : **les textures des remorques** (`Vehicules/source`). Le lasso modélisé : « ça sera pas nécessaire » (2026-12-21).

## Du pâturage à la remorque, à pied et à cheval : VALIDÉ en jeu le 2026-12-20 (« c'est parfait, il y a tout qui marche »)

Reste, pour plus tard :
1. à cheval : les rênes dans la main gauche, puis voir John monter et descendre
2. la vraie selle, avec étriers : Benjamin la modélisera

Codés avant, à essayer : [E] → « Lâcher le lasso » ; corde au-dessus de la tête ; montée une par une au van ; fenêtre en 3 onglets.
Plus tard : la bête qui suit « reste en face de moi ».
**Ouvert, à voir avec la progression** (2026-12-20, « j'ai pas de réponse à donner, on verra le moment voulu ») ; ne rien coder avant :
- le lasso : John l'a-t-il dès le départ ? (aujourd'hui : non, et sans lui aucune bête ne se déplace) ; 120 $, « un peu excessif, il faudrait peut-être diminuer le prix »
- les pâturages : « voir comment ils s'adaptent sur les terrains », « comme le problème avec le pâturage et les poulaillers dans le pâturage niveau 1 » : « il faudra qu'on y travaille »

## Le déchargement chez l'acheteur (2026-12-20)

Liste confirmée (« il y a tout »). Codé, à essayer chez Sam (bouton « DÉCHARGER CHEZ SAM ») ; les autres commerçants s'il aime.
1. « on se gare devant la porte » de l'enclos du commerçant
2. « ensuite on descend la porte de la remorque » : le joueur, jamais toute seule
3. « c'est au joueur d'appuyer sur son bouton et faire descendre toutes les bêtes »
4. « automatiquement, les bêtes, elles vont dans l'enclos »
5. faire descendre UNE bête choisie, toutes, ou les deux : « je sais pas trop » : les deux
6. « pour le commerçant, ouais, on peut tester » : il regarde passer les bêtes une par une, referme, vient payer
7. aucun son ajouté
Après son essai (« c'est bien, mais sans plus ») :
8. « que les barrières puissent s'ouvrir une fois qu'on est proche d'elles » : codé, à essayer
9. une fois payé, « il faudrait pas que le dialogue autre chose s'affiche » : codé, à essayer
10. « on livre les bêtes et ensuite comment elles vont au commerce » : Sam les emmène derrière sa boutique, puis remplit sa vitrine (« c'est pas mal ») : essayé
11. « la navigation plus intelligente, il fait un grand détour » : portillon à l'arrière de l'enclos, en face de la porte : codé, à essayer
13. le radar de recul « sonne alors qu'il n'y a aucun obstacle derrière » : codé, à essayer
12. « que le joueur ne puisse pas rentrer » dans l'arrière-boutique : codé, à essayer

## La négociation avec un commerçant, en jeu (2026-12-16)

1. « installer ce code en jeu et voir comment ça fonctionne en jeu » : la maquette web, dans la scène d'essai de la boucherie
2. « un visuel clair », « très joli », pas un dialogue : l'écran prix / nombre de bêtes / délai
3. le commerçant fait sa demande ; s'il refuse, il dit ce qui le gêne et on y répond
4. « il a une patience », « 3 essais »
5. négociation « bien faite, on augmente le curseur ; mal faite, on le descend » : de « il s'en fiche » à « fidèle »
6. « quand il est fidèle, on peut quand même négocier plus »
7. patience à zéro : client ou fidèle, « il accepte le prix de base » ; il s'en fiche ou il teste, « il te dit non »
8. les paliers : 2, 4, puis 6 bonnes négociations (réglables)
9. « il faut quand même un dialogue pour négocier » : on parle d'abord, le joueur choisit son sujet ; « il faut pas que ça lance direct » l'écran
10. livrer pour de vrai avant la fin du délai ; pas à temps : « il le paye pas », « il baisse la fidélité », « le joueur, il perd pas ses bêtes »
11. l'ancienne négociation refusée (parts, homme des Hill) retirée de la scène
12. « le texte est énorme, retravaille-le » : l'écran refait en un seul petit bloc
13. « quand j'interagis avec une bête et que je veux qu'elle me suive, je veux la roue d'interaction » : la vraie colonne d'actions de [E]
14. « pour les transporter, je veux un pick-up avec un van » : les vrais
15. « base-toi sur le gameplay actuel » : plus rien d'inventé (bêtes, enclos)
16. « il touche l'argent une fois qu'il a fini et qu'il a réussi la mission » : payé d'un coup à la fin
17. « dans l'enclos, il faut qu'il les compte », « dans les noms des missions, 1 sur 4 »
18. « cliquer dans l'enclos et dire à la bête d'aller dedans » : elle y va seule, sans se heurter aux barrières
19. « la date butoir n'est pas du tout en rapport avec la mission » : « demain » = demain avant 18:00, à l'heure du jeu
20. « c'est hyper facile de négocier alors qu'on est personne », « il n'est pas très réticent » : fermé au début, il s'ouvre avec la fidélité (proposition validée : « ça me va »)
21. « pour pouvoir marchander avec un commerçant, il faudrait résoudre un problème qu'il a », « faire une liste de tous les problèmes » : il enlève « les Hill prennent de l'argent chaque semaine » et « payer sa dette » ; restent 5 pistes (`GameDesign.md`)
22. le problème de Sam (« oui ça me va pour Sam, code-le ») : les bêtes maigres des Hill ; lui amener une bête de 500 kg, il vient la voir, puis il accepte de négocier (« c'est nickel »)
23. « s'il me voit, hop, il m'interpelle » : Sam s'arrête et lui parle au lieu de continuer vers l'enclos
24. « il faut que la personne soit bien là » : Sam ne retourne plus à son poste pendant la négociation
25. « je vois pas du tout que je gagne de l'argent » : le gain se voit à l'écran
26. le problème d'un commerçant : « il faut pas que le joueur reçoive de l'argent »
27. « il lui donne des liasses de billets à la main, et après ça va dans la poche du joueur »
28. « une roue pour comprendre qu'on veut mettre la bête qui nous suit dans l'enclos » : la colonne d'actions de [E] sur l'enclos
29. « un bouton pour tester, pour qu'il me donne l'argent »
30. « le bras, il est trop tendu », « quelque chose de plus agréable » : les coudes pliés
31. « quand je lui ramène la bête, il ne la prend pas, elle reste ; si ensuite je fais une livraison, la bête est comptée » : il la prend

## Les seuils de poids (2026-12-17)

1. « on ajoute des seuils de poids », « un commerce prend pas en dessous d'un seuil » : Sam 500 kg, abattoir 350 kg
2. « autre commerce prend plus que le seuil habituel » → « réponse A » : Sam fidèle, une grosse commande à 620 kg
3. « faut faire attention que les prix soient réfléchis » → « oui les prix me vont »
4. « ajouter du foin moyen et du foin de qualité avec tes réglages »
5. « diminuer le temps d'une génisse qui devient adulte » : 30 → 10 min
6. négociation : « voir le nombre de bêtes prêtes à être vendues », « 1 / 3 » ; puis « affiche mon vrai total de bêtes prêtes »
7. « si le joueur choisit de livrer demain ou dans 3 jours, faut que le jeu sache si des bêtes seront prêtes »
8. « quand le commerçant demande de l'aide au début, le joueur peut accepter ou refuser »

## Les remorques (2026-12-17)

1. « des livraisons avec 6 bêtes alors que je peux en transporter que 2 »
2. « tester de livrer avec d'autres remorques de 4, 8, 12 places »
3. « une action qui les fait toutes descendre »
4. « une action pour faire descendre une bête qu'on choisit »
5. ajouter les bêtes, « on peut essayer avec A » : plusieurs suivent, un seul ordre pour toutes les faire monter
6. « quand je les fais descendre, faut qu'elles puissent toujours me suivre »
7. elles me suivent, j'interagis avec la remorque : « choisir mettre toutes les bêtes ou retour »
8. « c'est un peu flou pour savoir où on doit interagir pour ajouter les bêtes » : pas de carré jaune, « un bouton à l'intérieur du van »
9. « la livraison n'est pas agréable surtout quand on a plus de bêtes » : le quai (4 bêtes et plus) et à pied (2 ou 3), Sam vient tout seul ; « on peut tester et je te dis »
10. « améliorer la conduite avec la remorque car elle est trop statique »
11. « pour les 12 places on va mettre un camion et non une remorque »

## D'autres commerces dans la scène (2026-12-17)

1. « qu'on élargisse un peu plus la scène »
2. « ajouter un commerce qui demande plus de bêtes »
3. « un commerce supermarché qui demande minimum 10 bêtes »
4. « ajoute des pâturages avec des bêtes pour que je vois et test »
5. « pas encore convaincu sur le point de livraison » : à décider avec lui
6. « on ne peut pas voir le poids des bêtes qu'on prend »
7. « 12 ça paraît énorme, comment on juge ? » : un maximum par commerçant, il refuse au-dessus

## Le lasso (2026-12-17)

1. « quand on prend une bête, ça affiche son poids et sa qualité »
2. « une fois qu'on a pris au lasso la bête, on peut choisir qu'elle nous suive ou non »
3. « si oui, le lasso s'enlève et elle nous suit »

## Le marquage au fer (2026-12-18)

1. « pour l'instant, on va rester sur le lasso » pour le poids (bascule et balance retirées)
2. « qu'on marque les bêtes qu'on achète » : au fer, avec la marque du ranch
3. « il faudrait qu'on implémente cette mécanique », « qu'on teste »
4. « il peut pas se tromper le joueur », « que ça se fasse une fois », « s'il doit le faire beaucoup de fois, faut que ça soit satisfaisant », pas un mini-jeu
5. le fer : un vrai objet sur son brasero, pris et reposé avec [E] (« oui ça me va »)
6. « le fer offert au départ »
7. « s'il recule, le fer reste collé sur la bête » : une limite, il ne peut pas reculer au-delà
8. ce que le fer apporte : une bête volée marquée se retrouve dans l'enclos d'un acheteur, on la reprend (« oui j'aime bien »)
9. « seulement les clients fidèles me le signalent »
10. « ajoute le bouton pour que je debug »

## Les bêtes qui suivent, et les directives (2026-12-18)

1. « elle me suit hyper mal », « elle prend pas du tout en compte la navigation », « quand je recule, elle va tout droit »
2. « les directives, elles sont pas claires », « pas du tout intuitif »
3. « le lasso, ça peut être intéressant », « pousser ça avec le lasso », « rendre le gameplay vraiment utile avec le lasso »
4. pousser les bêtes : déjà essayé, « trop compliqué », « elles s'en allaient », pas agréable
5. « qu'on teste la mécanique où ça passe par le lasso » : attrapée = elle suit, sa corde se voit, le lasso revient ; clic droit lâche ; [E] pâturage/enclos/van la dépose
6. « pas du tout fan de pouvoir attraper plusieurs bêtes en même temps » : une seule au lasso
7. « je veux toujours qu'il y ait l'interaction où je peux faire suivre » ; le lasso améliore les directives : « fluide, efficace, cohérent »

## Sentir la négociation, et prendre la boutique (2026-12-18)

1. « sentir l'enjeu », « vraiment sentir la négociation » (la carte « poids promis » ne règle pas ça : « pas fan »)
2. il fait une offre, on peut accepter, demander plus (il fait une contre-offre) ou partir : « beaucoup plus intéressant »
3. une raison de partir : « la 2 » : son besoin se voit dans sa boutique (vitrine vide), attendre = il paye plus, mais les Hill peuvent le livrer avant
4. « améliorer l'aspect visuel de la boutique »
5. « sentir qu'on prend possession de la boutique », « un avant et un après »
6. quand la boutique reçoit la marchandise : « des clients qui viennent », « mettre en rayon »
7. « qu'on voit que c'est nos aliments à nous »
8. « très simple pour l'instant, phase de proto » ; « ce sentiment de puissance où on commence à acquérir le commerçant »
9. « des boîtes qui appartiennent aux Hill… on voit la marque » ; « pas fan du H devant la boutique »
10. « le quota change selon la fidélité » : il s'en fiche / teste beaucoup de Hill, client 50-50, fidèle (contrat) que le joueur
11. « reprendre comme avant » : choisir les jours et le nombre de bêtes en marchandant, « cohérent avec ce qu'il veut »
12. « pas le nom du clan, le logo des Hill », simple (le design plus tard)
13. « un bouton pour voir comment les Hill livrent » : « je vois les bêtes livrées », « que ça change le magasin », « que ça se voie visuellement »
14. « le commerçant qui récupère les bêtes dans le carton, ça va pas du tout » : les bêtes disparaissent, il emballe derrière son rayon, puis met en rayon
15. « qu'il les gare sur l'allée et pas sur la route »

## Le contrat d'un client fidèle (2026-12-17)

1. « fixer son prix, nombre de bêtes par semaine »
2. « faut trouver un bon rythme » : 1, 2 ou 3 livraisons par semaine, au choix
3. « après c'est lui qui négocie » : il écrit au téléphone pour changer une livraison
4. « à moins que la fidélité diminue » : seulement si une livraison manque, jusqu'à perdre le contrat
5. « une autre interface pour comprendre que c'est important et que c'est un contrat » : une feuille à signer
6. « pour le prix il faut qu'il dise le max pour qu'on puisse négocier »
7. « laisse le joueur signer » : il trace sa signature à la souris
8. PLUS TARD : « automatiser les livraisons » ; les Hill, « faire pression »

## Le fumier : la santé vient du lieu (2026-12-16, prototype dans la scène de la négociation)

1. « que tu refasses la scène négociation boucherie »
2. « que tu ajoutes un seul pâturage avec quelques bêtes »
3. « que tu implémentes la mécanique qu'on a parlé » : les bêtes font du fumier, on le voit au sol ; trop de fumier : leur santé baisse
4. le ramasser à la fourche, le charger dans la brouette (« c'est vraiment intéressant de ramasser le fumier »)
5. l'épandre sur l'herbe usée : elle repousse
6. « tu peux laisser la négociation »
7. « cliquer avec le clic gauche », « avec la fourche comme ça à prendre » : le geste de la fourche à la souris, pas juste [E]
8. « un système d'herbe qui permet de grandir », « qu'on l'utilise pour les pâturages et qu'on voie la différence » : les brins repoussent là où on épand
9. « un speed sur l'herbe pour qu'on la voie diminuer »
10. « je veux pas juste le jeter, normalement on doit pas le mélanger ? » : le bac à compost (« oui on peut essayer avec le compost ») : fumier + foin, mélanger à la fourche, il chauffe, on épand
11. « quand il a la fourche prise, il ne peut pas prendre un autre tas avant de l'avoir déposé ou jeté »
12. « je ne peux pas mettre le tas avec E, seulement avec clic gauche » ; « quand je veux prendre la brouette, le menu d'interaction s'ouvre et marque prendre la brouette » ; « cette règle est pour tous les objets »
13. « je veux que les tas tombent 1 fois par jour »
14. « code la sauvegarde du fumier »
15. « le fumier seul, il devrait être plus long que le compost » : la repousse
16. PLUS TARD (pas demandé pour ce proto) : la paille des poules, le quad, l'employé

## La progression avec les bêtes, dans la scène de la négociation (2026-12-16, codé, à essayer ; le point 4 reste à décider)

1. « qu'on puisse voir toutes les étapes d'amélioration » : entretenir, transporter les bêtes
2. « que des bêtes, pas des œufs »
3. « voir ce qu'on peut faire dans le jeu, la progression »
4. « pas encore satisfait de comment on peut entretenir les bêtes », « très primaire, très basique » : à trouver avec lui (3 idées proposées, pas de réponse)
5. « ajouter dans la scène tous les transports possibles, toutes les améliorations possibles pour les bêtes »
6. « que les pâturages ça soit plus explicite »
7. « qu'on comprenne avec l'évolution »
8. « pour chaque objet, que ça soit plus concret, parce que là c'est un peu le bazar »

## Supprimer l'achat de commerces (2026-12-16)

1. « tout l'aspect où on peut acheter les commerces » : supprimé
2. « gérer les commerces à l'intérieur avec les clients, etc. » : supprimé
3. « je veux plus de code par rapport à ça »
4. la boucherie du prototype : « garder sans l'achat »
5. les deux locaux à vendre de la carte : « oui, retire-les »

## Prototype économique (Studio, DEC-002 + DEC-003, 2026-12-11)

1. « développe les décisions validées à la réunion »
2. une scène d'essai : le joueur, un éleveur PNJ, un habitant PNJ et un commerce indépendant
3. le besoin d'un PNJ déclenche une action visible
4. puis une transaction qui change le stock et la trésorerie du commerce
5. ANNULÉ le 2026-12-16 : le joueur peut ensuite acquérir le commerce
6. chaque changement du stock ou de la situation du commerce se voit en jeu (rayons, actions des PNJ), sans menu de debug
7. le commerce : une boucherie ; l'éleveur livre de la viande
8. les deux besoins : l'habitant vient acheter, la boucherie qui manque appelle l'éleveur
9. ce qui se voit : « le stock qu'il y a dans le magasin, comme convenu »
10. ANNULÉ le 2026-12-16 : (DEC-004) après le rachat, le joueur dépose de son argent dans la caisse de la boucherie
11. (DEC-004) rayon vide et caisse insuffisante : le blocage se voit en jeu
12. ANNULÉ le 2026-12-16 : (DEC-004) le dépôt couvre la commande : le boucher commande, l'éleveur remplit le rayon sous nos yeux

## Les permis (2026-12-09)

1. « développer plus les permis avec ce qu'on y gagne, car je ne vois pas de différence »
2. « à chaque permis, on puisse débloquer la possibilité de vendre des bêtes » : le permis de vente alimentaire pour les bêtes
3. « un permis pour les chevaux »
4. « en plus du permis, on garde quand même les contacts »
5. sans permis, on peut toujours vendre (abattoir, boucherie) ; les missions gagnent plus, « c'est un bonus » ; « pareil pour les chevaux »
6. supprimer la licence de grossiste ; supprimer la coopérative
7. les permis s'achètent « au bureau du shérif »

## Les chevaux (2026-12-09)

1. « tu peux poser l'acheteur du particulier dans la carte »
2. permis des chevaux « similaire aux autres permis »
3. « combien de chevaux » : au début 4 box, améliorer un cheval prend du temps, « on peut pas demander direct 10 chevaux » ; « par exemple après 1 an » ; à réfléchir ensemble
4. 1★ : « un cheval qui est pas du tout précis » ; « plus ça monte et plus il y a des trucs précis » (la race, « plein de choses ») ; le client peut demander une spécialisation et des compétences (exercices)
5. les clients : les ranchs voisins, le centre équestre à côté de l'école, l'acheteur de compétition (pas les habitants)
6. « mets tous les chiffres dans le Google Sheet », « avec les prix des chevaux » ; une mission jamais sous le prix d'achat
7. 1★ : « juste une compétence, n'importe laquelle »
8. coder les missions de chevaux (les chiffres de l'onglet Chevaux)
9. « dans la carte de debug, un terrain avec des chevaux »
10. « que je puisse tester la mission pour les chevaux avec une remorque faite pour »
11. « un terrain un peu plus grand, où j'ai tout ce qu'il faut pour élever les chevaux » : écurie avec ses box, carrière, grange avec du foin
12. « ça bug énormément dans la carte de debug » : « je crois c'est le téléphone », « il reçoit gavé de messages »
13. « j'ai des missions de bêtes alors que je suis au palier Inconnu »
14. « est-ce que tu avais mis à jour tout ce qu'on a fait » dans la carte de debug ?
15. les contacts : « catégoriser avec les lettres de l'alphabet », « avec une molette »
16. « règle encore les saccades du jeu, ça bug encore trop à cause des messages » ; puis « toujours à 20-30 FPS », « ça va que dans la carte debug », « peut-être toutes les missions qui s'affichent en même temps » ; « cherche ce qui va pas, je vais pas faire des tests à chaque fois »
17. « les pâturages, etc., ne s'adaptent pas à l'inclinaison du terrain », « il faut qu'on le règle » ; (2026-12-10) « aussi les poulaillers » ; forte pente : « il suit, toujours »
18. PLUS TARD : la carrière posée par l'essai : « tu as mis une plateforme en dessous, c'est pas du tout ce que je veux, je voulais juste la plateforme pour les chevaux »
19. « un compteur de FPS, pour que je puisse voir »
20. (2026-12-10) « l'acheteur à qui je veux vendre mes bêtes, son menu ne marche pas » : celui « qui se trouve dans le désert »
21. (2026-12-10) « si je veux vendre 3 chevaux je ne peux pas, la remorque n'a que deux places » → un plus grand van (4 places), le petit reste
22. (2026-12-10) « génisse, c'est quoi ? » → « mets des noms explicites »
23. (2026-12-10) « attention à l'UI des missions, on ne comprend pas et c'est coupé »

## Le site Hogarth (2026-12-10)

1. « sur mon site, mettre tous les prix des terrains, etc., de tout ce qu'on peut acheter »
2. « mettre tout à jour sur mon site »
3. « ajouter le prix des terrains »

## Optimisation (2026-12-08)

1. « trouve les choses qui font baisser le nombre d'FPS de mon jeu » : ombres et forêt des collines validées (« c'est good ») ; reste la mesure du gain et le reste de la liste (`Docs/Performances.md` : PNJ, chemins, recherches dans la scène, scripts)
2. « on attaque les saccades » : mesurer les à-coups en jeu (outil « Mesurer les saccades »), puis corriger ce qui les cause (mesuré : commerce, commandes de bêtes, patrouilles ; corrigé, à re-mesurer)
3. « tu peux optimiser ? » → les arbres de la zone dessinés en série (son choix)
4. « tu peux supprimer tous les arbres côté désert »
5. (2026-12-09) « même dans la carte principale on descend à 35 fps, bon, on va faire une opti » ; après la passe : « correct mais sans plus »
6. « les LOD des arbres changent vite alors qu'on est proche, faut faire attention »

## Les ventes par palier (2026-12-08)

1. « à chaque palier, on augmente le prix de vente » : les prix de vente de tout ce qu'on vend (bêtes, œufs…)
2. « on augmente aussi les quantités demandées », « une bonne progression pour chaque palier » (pas de 18 à 42 d'un coup)
3. pas de plafond : « s'il a plein de pâturages, il faut qu'il sente qu'il peut en livrer plein »
4. « mets tout ça dans un tableau, il ne faut pas que ça dérègle le jeu »
5. le joueur compose son terrain comme il veut : rien qui impose une façon de jouer

## Les missions par palier dans l'appli (2026-12-08)

1. « dans l'icône des missions, fais pour chaque palier » : un onglet par palier
2. « quand tu cliques, tu peux vérifier toutes les missions vis-à-vis de ce palier »
3. « un petit bouton que tu peux cocher » pour activer ou désactiver les missions du palier
4. désactivé : « on ne peut plus recevoir de missions » de ce palier ; activé : on les reçoit
5. chaque palier a ses propres missions, à ses quantités et ses prix ; « comme d'habitude » (1★, 2★, 3★), dans son onglet, pas mélangées
6. les paliers pas encore atteints : onglet visible, fermé

## Le menu de debug [F8] (2026-12-08)

1. « mets-moi dans le debug tous les permis qu'on a actuellement »
2. « que je puisse les acheter et acquérir les bénéfices »
3. « pouvoir travailler avec les missions »
4. « retravaille le menu de debug : beaucoup trop de boutons, c'est vraiment pas lisible »
5. « réorganise tout »
6. « enlève les choses dont j'ai pas besoin et que j'utilise pas »
7. « c'est la même chose, améliore le design »
8. « supprime l'onglet viande et boucle »

## La progression (2026-12-07)

1. « fais une scène où je peux tester les choses et voir l'évolution »
2. les 5 étapes : Inconnu / Un nom / Quelqu'un / Une figure / Le boss (20/40/60/80), à qui tu vends et ce que tu peux obtenir
3. « le motel, le fast-food… est-ce que je peux le tester ? »
4. « fais-moi une scène avec tout ce qu'il faut pour vendre, et j'aimerais tester chaque palier »
5. la boulangerie, la supérette, le Grand Hotel : jamais de missions 2★ ; les étoiles = difficulté et récompense
6. le parc d'engraissement « pareil »
7. abattoir et Reed : ajouter leurs missions 3★
8. « je peux pas défiler les commandes »
9. « beaucoup trop de texte, les messages, on comprend pas, tout est illisible »
10. « je ne vois aucune différence entre chaque rang de renommée »
11. PLUS TARD : « tester les permis et les missions qu'on peut faire avec » (Un nom, Quelqu'un), « pour que je voie la différence » ; « j'avais senti aucune différence entre un connu et un nom » : que ce soit solide

## Reproduction au bouton (2026-12-07)

1. « quand on interagit avec un taureau ou une vache, dans la roue d'interaction » : une action pour lancer la reproduction
2. « si les conditions le permettent » (sinon la ligne est grisée)
3. plus de reproduction automatique : seulement au bouton
4. on voit le taureau aller à la vache, ils restent un moment ensemble, puis elle est pleine
5. « dans la pancarte, ajouter le temps que met une bête pour devenir adulte »

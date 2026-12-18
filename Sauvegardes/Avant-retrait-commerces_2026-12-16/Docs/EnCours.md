# En cours

Demandes de Benjamin pour la tâche en cours, une ligne par point. Court : un point validé en jeu sort, tâche finie = liste vidée.

## Supprimer l'achat de commerces (2026-12-16)

1. « tout l'aspect où on peut acheter les commerces » : supprimé
2. « gérer les commerces à l'intérieur avec les clients, etc. » : supprimé
3. « je veux plus de code par rapport à ça »

## Prototype économique (Studio, DEC-002 + DEC-003, 2026-12-11)

1. « développe les décisions validées à la réunion »
2. une scène d'essai : le joueur, un éleveur PNJ, un habitant PNJ et un commerce indépendant
3. le besoin d'un PNJ déclenche une action visible
4. puis une transaction qui change le stock et la trésorerie du commerce
5. le joueur peut ensuite acquérir le commerce
6. chaque changement du stock ou de la situation du commerce se voit en jeu (rayons, actions des PNJ), sans menu de debug
7. le commerce : une boucherie ; l'éleveur livre de la viande
8. les deux besoins : l'habitant vient acheter, la boucherie qui manque appelle l'éleveur
9. ce qui se voit : « le stock qu'il y a dans le magasin, comme convenu »
10. (DEC-004) après le rachat, le joueur dépose de son argent dans la caisse de la boucherie
11. (DEC-004) rayon vide et caisse insuffisante : le blocage se voit en jeu
12. (DEC-004) le dépôt couvre la commande : le boucher commande, l'éleveur remplit le rayon sous nos yeux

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

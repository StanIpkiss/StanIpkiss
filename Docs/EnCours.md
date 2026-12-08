# En cours

Demandes de Benjamin pour la tâche en cours, une ligne par point. Court : un point validé en jeu sort, tâche finie = liste vidée.

## Optimisation (2026-12-08)

1. « trouve les choses qui font baisser le nombre d'FPS de mon jeu » : ombres et forêt des collines validées (« c'est good ») ; reste la mesure du gain et le reste de la liste (`Docs/Performances.md` : PNJ, chemins, recherches dans la scène, scripts)

## Les ventes par palier (2026-12-08)

1. « à chaque palier, on augmente le prix de vente » : les prix de vente de tout ce qu'on vend (bêtes, œufs…)
2. « on augmente aussi les quantités demandées », « une bonne progression pour chaque palier » (pas de 18 à 42 d'un coup)
3. pas de plafond : « s'il a plein de pâturages, il faut qu'il sente qu'il peut en livrer plein »
4. « mets tout ça dans un tableau, il ne faut pas que ça dérègle le jeu »
5. le joueur compose son terrain comme il veut : rien qui impose une façon de jouer

## Petits bugs vus sur la carte de debug (2026-12-08)

1. les poules dans la benne du pick-up « ne prennent pas la place des slots » : « on peut mettre autant de poules qu'on veut »
2. « reprendre le système des slots » : la poule se met dans un slot (le menu du coffre), « et après elle va dans le coffre »
3. la bonbonne est à 600 € : « la mettre à environ 35 € »
4. le prix des employés : « les recalculer », « le mettre dans le tableau » (« hyper cher au début, on perd beaucoup de sous »)
5. la bonbonne « je peux pas l'acheter, elle ne va pas dans mon inventaire »
6. le panier : « quand je veux prendre les œufs, il disparaît » (un panier au hasard)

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

# Le ranch dans la forêt (essai)

Relu le : 2026-12-29. Scripts : `Scripts/Construction`, plus `Employes/EmployeForet`, `Ferme/PosteForet`, `Ferme/EcranConstruire`.
**Joué une fois par Benjamin (2026-12-29) : « pas trop satisfait ». Rien n'est validé.** Repris dans l'essai complet : `RanchQuiGrandit.md`. La vision derrière : `Vision.md`, « Le ranch ».

## Premier essai : ses retours (Benjamin, 2026-12-29)

- **Trop rapide, trop facile** : « en 1 heure, je peux gagner ». Il veut « un frein », « empêcher le joueur qu'il puisse tout couper ». Lequel : ouvert.
- **Nourrir ne suffit pas comme frein** : « je lui donne à manger », et « en 1 heure, il pourra vider toute la forêt ». « Plutôt léger ». Le frein ne doit pas être « que de chez moi ».
- **Plus d'hommes pour les gros arbres** : « pourquoi pas », « pas bête ». Pas décidé.
- **Aucun feedback** « quand mes employés, ils ont faim » : corrigé, à essayer (voir « Ce qu'on voit »).
- **Les icônes au-dessus des têtes : provisoires** : « on va laisser comme ça », « c'est pas le truc que j'ai peut-être envie de garder ».
- **Ramasser les troncs** : « je suis pas convaincu », « je sais pas si c'est vraiment ça que je veux ». Ouvert.

Ce que sa partie montre (8 min, jour 1, de 7 h à 19 h 49) :
- Un homme seul ouvre un morceau en moins de 4 min. 3 morceaux ouverts sur 9 avant la fin du premier jour.
- La nourriture ne freine rien : environ 13 œufs pondus en 8 min par 2 poules, un homme en mange 3 par jour.
- Ray et Hank n'ont jamais mangé (2 œufs au garde-manger, 2 à 6 restés dans les nids) : rien ne le disait.
- 4 à 8 troncs restaient au sol presque tout le temps, pour 10 ramenés.

## Ce qu'on essaie

- Un seul ranch, clôturé, plein d'arbres : « plus on enlève d'arbres, plus on a d'espace » (Benjamin, 2026-12-29).
- « Ce qui va être le cœur du gameplay, ça va être, je pense, la construction. » Son menu : « très propre », « copier le ranch ».
- Seulement le ranch : pas de ville, pas de Hill, pas de vente, pas de bœufs.

## La scène

- `Scenes/Essais/RanchForet.unity`, fabriquée par `Editor/Outils/SceneEssaiRanchForet.cs`. La carte principale n'est pas touchée.
- Ranch de 60 × 60 m, entrée au sud, 9 morceaux de 20 m. Un ouvert (l'entrée), 8 en forêt : 8 grands et 13 petits sapins chacun au plus.
- Au départ : cabane avec PC et lit, petit poulailler et 2 poules, garde-manger, tas de bois, cheval, lasso dans l'inventaire, 2 hommes.
- Dans le coffre du poulailler : 2 paniers, un seau, un sac de graines.
- Ailleurs que dans cette scène, `ForetRanch.Actuelle` est null : aucun autre système ne change.

## La boucle

1. **Envoyer** : au PC, un clic sur un morceau de forêt ouvre son menu ; « Envoyer » ou « Retirer » pour chaque homme.
2. **Couper** : l'homme prend l'arbre le plus proche, tape, l'arbre tombe du côté libre. Un grand laisse un tronc, un petit rien.
3. **Ramener** : le joueur prend le tronc au lasso, à pied (plus lent) ou à cheval. Près du tas, le tronc y va tout seul. Clic droit le lâche.
4. **Construire** : au PC, « Poser » sur une carte, seulement là où la forêt est ouverte. Payé en troncs. Son menu s'ouvre : qui le monte ?
5. **Monter** : le bâtiment s'élève pièce par pièce, du bas vers le haut. Fini, le vrai bâtiment prend la place.
6. **Loger** : un lit libre fait venir un homme au bout de 8 s.
7. **Nourrir** : le joueur vide son panier d'œufs dans le garde-manger (clic gauche). Chaque homme y mange 3 œufs par jour, avant de travailler.

## Ce qu'on voit

- Rien à manger depuis 4 s : une assiette orange bat au-dessus de sa tête. Il attend devant le garde-manger, pas devant la maison.
- Il l'écrit au téléphone : un message par jour pour tout le ranch, du premier qui a faim (`MessagesFaim`).
- Rien à faire depuis 12 s : trois points bruns au-dessus de sa tête.

## Règles

- Un homme qui n'a pas mangé ne travaille pas ce jour-là, jusqu'à ce qu'il y ait des œufs. Ici, pas de paie.
- Un homme qui construit ne coupe pas. Le chantier fini, il retourne seul à la forêt où il était.
- Un homme peut faire ses tâches d'avant (œufs, eau, graines) s'il n'a ni forêt ni chantier.
- Les troncs couchés là où on pose un chantier vont au tas.
- Un chantier posé ne se déplace pas ; le bâtiment fini, si.
- Au PC, pendant qu'on pose, les arbres s'aplatissent : sinon ils cachent la place libre.
- Au PC de cette scène, rien ne se range ni ne se vend.

## Régler

`Assets/Ranch/Constructions/`, créé une fois, jamais écrasé.

- `ReglagesForet` : coups par sapin, durée d'un coup, cordes, vitesse à pied avec un tronc, œufs par repas, délai d'arrivée, hommes au plus, délais des signes.
- `Logement` (6 troncs, 2 lits), `Poulailler` (4 troncs, 2 poules), `Chalet` (20 troncs, 4 lits) : prix, coups de marteau, hommes au plus.
- Une construction de plus : une fiche `ConstructionRanch` ajoutée dans `ReglagesForet`.

## Le code

| Classe | Rôle |
|---|---|
| `ForetRanch` | le ranch : morceaux, hommes, lits, construire ; `Actuelle` |
| `TravailRanch` | la base d'un travail (place, coup, fini) ; `MorceauForet` et `Chantier` en héritent |
| `ArbreRanch`, `TroncRanch`, `TasDeBois` | l'arbre, le tronc traîné (`IAttacheLasso`), la réserve |
| `GardeManger`, `LogementRanch` | les œufs des hommes, les lits |
| `OutilEnMain` | hache ou marteau dans la main droite ; geste provisoire (« les animations, c'est pas très grave ») |
| `EmployeForet` | manger, aller au travail, donner ses coups, montrer ce qui lui manque (`IconeAppel`) |
| `MessagesFaim` | le message au téléphone |
| `PosteForet`, `EcranConstruire` | la vue du PC et sa colonne « Construire », le menu d'un travail |
| `EssaiRanchForet` | le départ, les étapes, le film, l'état, le journal |

## Essayer

- Fenêtre « Outils et debug » : « TOUT LANCER : le ranch dans la forêt », ou « Voir l'évolution du début à la fin ».
- « Étape par étape » : 7 étapes, du départ à la fin. Une étape déjà passée relance la scène.
- Journal : `Logs/Tests/ranch_foret.txt`.

## Provisoire, ou pas fait

- **Pas sauvegardé** : [F5] ne garde rien ici, tant que l'essai n'est pas validé.
- Aucun son ajouté (hache, chute, marteau).
- Un homme de plus arrive à pied du bord de la scène : d'où il vient vraiment est à décider.
- À décider après l'essai : ce qui bloque la progression, la ville, les Hill (`Vision.md`).

# Le ranch qui grandit (essai : tout ensemble)

Relu le : 2026-12-29. **REFUSÉ après un essai (Benjamin, 2026-12-29) : « non ya rien qui va j'aime pas ».** Rien n'est validé, ne pas le continuer sans lui.
La vision derrière : `Vision.md`, « Ce dont le joueur a besoin ». Le ranch lui-même (forêt, chantiers, PC) : `RanchForet.md`.

## Sa partie (2026-12-29)

- 8 minutes, arrêtée le premier jour vers 19 h 30. Aucune erreur dans la console.
- Il a fauché le champ, attendu les hommes du voisin (plus de 3 min), vendu 6 œufs : 36 $.
- Il n'a pas eu une seule bête, rien construit, recruté personne, croisé aucun Hill.
- Sa raison : « il n'y a pas de but », « on empile des mécaniques, il n'y a pas de fond ». John ne doit pas commencer avec un fond : « c'est pas ça ».

## Ce qu'on essaie (Benjamin, 2026-12-29)

- « L'évolution de le joueur, il est tout seul. Et au fur et à mesure, il pourra grandir, donc recruter, etc. »
- « J'aimerais qu'on puisse tester tout ensemble. »
- Les quatre besoins qui montent ensemble : argent, espace, main-d'œuvre, protection.

## La scène

- `Scenes/Essais/RanchQuiGrandit.unity`, fabriquée par `Editor/Outils/SceneEssaiRanchQuiGrandit.cs`. La carte principale n'est pas touchée.
- C'est la carte de la livraison (routes, Hill, Sam, abattoir), avec le ranch dans la forêt à la place du pâturage.
- Le voisin, Hollis Boyd : en face de l'entrée du ranch, de l'autre côté de la route. Sa maison, ses trois hommes, son tas de foin vide.
- En ville : Casey Webb achète des œufs, à gauche de chez Sam. Six hommes à recruter autour de chez Sam.
- Même code que les deux autres scènes : `ConstruireEssaiLivraison(true, true)`, `PoserLeRanchEnForet`, `ConstruireVilleBoucle`.

## Au départ

- John seul, 7 h, 700 $, une cabane (un lit pour lui, un lit libre), 3 poules, 6 œufs.
- Deux morceaux ouverts sur 9. Dans l'un, un champ de foin mûr.
- Par terre : une faux, un marteau, une fourche, un seau, une brouette, le lasso. Le pick-up et la remorque sont garés devant l'entrée.

## La boucle

1. **Le foin** : John fauche (clic gauche, faux en main). Le foin va au stock du PC et se voit sur le tas : une botte par 240 kg, 4 par champ. Il repousse en un jour.
2. **L'espace** : chez le voisin, il donne des bottes pour un morceau, au choix. 2 bottes pour le premier, puis 3, 4, jusqu'à 8.
3. Ses trois hommes viennent couper, rangent les troncs sur le tas, puis repartent avec les bottes. Le voisin écrit au téléphone que c'est fini.
4. **Construire** : au PC, avec des dollars et des troncs. John monte lui-même au marteau, ou y envoie ses hommes.
5. **L'argent** : les œufs à Casey (20 par jour au plus), les bêtes à Sam (négociation, livraison à l'abattoir). Les veaux s'achètent chez le voisin.
6. **Les hommes** : recrutés en ville s'il reste un lit. Chaque jour, un homme se paie (PC, page Salariés) et mange 3 œufs. Sinon il ne travaille pas.
7. **La protection** : un homme parti en livraison ne travaille pas au ranch pendant ce temps. La toute première livraison se fait sans les Hill.

## Règles

- Ici, ses hommes ne coupent pas la forêt : c'est le voisin (`foretAuVoisin`). Ils fauchent, construisent, et font les tâches du ranch.
- Le voisin fait un morceau à la fois, et travaille de 7 h à 21 h.
- Le foin donné quitte le stock tout de suite ; il reste sur le tas jusqu'à ce que ses hommes l'emportent.
- Un homme commence à faucher quand la moitié du champ est mûre.
- Le pâturage se colle à la clôture et garde 3 m libres devant lui, comme au PC d'avant.

## Régler (créé une fois, jamais écrasé)

- `Constructions/ReglagesRanchQuiGrandit` : bottes par morceau, coups par sapin, durée d'un coup, œufs par repas, lits au départ, hommes au plus.
- `Constructions/Grandir_…` : le prix, les troncs et les coups de chaque construction.

| Construction | Prix | Ce qu'elle apporte |
|---|---|---|
| Pâturage | 300 $, 4 troncs | 3 bêtes |
| Champ de foin | 60 $ | 4 bottes par jour, posé tout de suite |
| Poulailler | 120 $, 4 troncs | 2 poules |
| Logement | 250 $, 8 troncs | 2 lits |
| Chalet | 900 $, 24 troncs | 4 lits |

- Dans la scène : « Essai de la négociation » (argent et heure du départ), « Livraison à protéger » (`premiereTranquille`).
- Le champ : prefab `ChampDeFoin` (récolte, heures pour repousser). Les gestes : prefabs `FauxDeJohn`, `MarteauDeJohn`.

## Le code

| Classe | Rôle |
|---|---|
| `ChampDeFoin` | les touffes, la pousse, faucher (John ou un homme) |
| `TasDeFoin`, `BotteTiree` | le foin qu'on voit, la botte tirée au bout d'une corde |
| `EquipeVoisin`, `EmployeVoisin` | le marché en cours, la journée de ses hommes |
| `MessagesVoisin` | son message au téléphone |
| `MenuVoisin`, `AcheteurOeufs` | leurs menus : le troc de foin, les veaux, les œufs |
| `OutilDuJoueur` | la faux et le marteau dans les mains de John |
| `EssaiRanchQuiGrandit` | le départ, les trois étapes, l'état, le journal |

## Essayer

- Fenêtre « Outils et debug » : « TOUT LANCER : le ranch qui grandit ».
- « Étape par étape » : le début, le milieu, la fin. En dessous, des boutons pour se déplacer, ajouter, accélérer.
- Journaux : `Logs/Tests/ranch_qui_grandit.txt` et `Logs/Tests/livraison_protegee.txt`.

## Provisoire, choisi par Claude, à valider

- Les noms (Hollis Boyd, Casey Webb), leurs phrases, les prix, les 700 $.
- John fauche et construit lui-même ; les hommes du voisin tirent les bottes à la corde.
- Le pistolet dès le départ, pas de cheval, la première livraison tranquille.
- Une bête mange très peu : une botte dure longtemps. Le foin sert surtout au voisin.

## Pas dedans

- Lait, barrage, banque, supermarché, attaque du ranch (liste acceptée le 2026-12-29).
- **Pas sauvegardé** : [F5] ne garde rien ici, tant que l'essai n'est pas validé.
- Aucun son ajouté (faux, marteau).

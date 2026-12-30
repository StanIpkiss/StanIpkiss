# Reste à faire (le jeu seulement)

Règle : 100 lignes au plus, une ligne courte par point, pas d'historique. Fini ou refusé : la ligne sort. À lire seulement si Benjamin demande ce qui reste.
Le détail d'avant, avec tous ses mots : `Archives/EnCours_2026-12-28.md`.

## En pause pendant le prototype des croisements (2026-12-30)

- **Se mettre d'accord sur le jeu entier** : tableau « La ligne directrice » de son site, une question à la fois, puis `Vision.md`.
  Prochaine : comment on peut perdre « les bêtes et les hommes » au ranch ; ensuite : à qui on vend, les briques.
- **La ferme du père et l'abattoir** (carte principale, posé le 12-29, à essayer : « TOUT LANCER : livrer à l'abattoir ») :
  le bâtiment ouvert, « une boutique Sam » (compris : un local du même genre, à confirmer), l'abattoir à l'ancienne place du père,
  la durée de la livraison (« trop long, trop court », chronométrée). L'histoire change : attendre son explication.
- **La caméra du pick-up** (codée le 12-29, à essayer) : elle recule dans les pentes ; `Suivi Pente`, `Douceur Regard Pente`.

## Codé, à essayer en jeu

- Livraison à protéger : au K.O., la fidélité ne bouge plus
- Pancarte du pâturage : la caméra montre le pré, étiquettes poids et santé
- Pâturage : 3 m libres devant au lieu de 4 ; ensuite, supprimer la scène d'essai et ses boutons
- Paille : de loin (40 et 90 m), le liseré, les bêtes au râtelier
- Sam : demande de vaches et de taureaux, poids, délai loupé, tableau de négociation
- Sam : le nombre de bêtes prêtes dans la mission, et lui parler après l'heure
- Lasso : la bête se cabre sans que ses pattes arrière glissent
- Livrer à l'abattoir pendant que les Hill livrent, et l'inverse
- Quelqu'un est bloqué : le camion de l'abattoir, les voitures de la ville
- Les Hill livrent entre 10 h et 17 h, un jour sur deux, et repartent si on reste au quai
- Le camion bloqué qui ne retournait plus à l'abattoir
- Un message quand on se trompe de bête
- Les Hill qui livrent 4 bêtes, et qui livrent à l'abattoir
- Déchargement chez Sam : barrières, portillon arrière, arrière-boutique fermée, radar de recul
- Déchargement : plus d'autre dialogue une fois payé
- Nouvelles bêtes : lasso, corde, marque au fer, van, boire, manger, couleurs, cou
- Croissance des bêtes : la scène d'essai
- Corde du lasso au-dessus de la tête, « Lâcher le lasso », montée une par une au van
- Progression avec les bêtes, dans la scène de la négociation
- Saccades : à mesurer de nouveau

## Les essais du ranch du 2026-12-29 (pas validés)

- « Le ranch dans la forêt » et « Le ranch qui grandit » : que garder, que supprimer (scènes, scripts, boutons) ? Lui montrer la liste.

## À valider

- Blender : 4 âges du taureau et de la vache, tailles, cornes, yeux de la vache marron
- 1 caisse = 4 barquettes
- Un commerçant pas fidèle est moins pressé, donc paye moins

## À décider avec lui

- **Loger et nourrir ses gens** (hôtel, puis chalets ; manger pour reprendre de la vie) : `Employes.md`, dernière section. « Vraiment intéressante », il veut la faire
- Une bête adulte achetée au marché (1 100 $) se vend encore à perte à l'abattoir (650 $) ; réglé chez Sam et au supermarché (1 200 $ au moins)
- Livraison : enlever les cris des bêtes ailleurs aussi ? un bruit de tôle aux chocs ?
- Livraison : ce qui se passe quand la remorque est à 0 %, l'équilibre du vol, le délai du contrat après une perte
- Livraison : les Hill retiennent sa dernière route (proposé par Claude)
- Livraison : un salarié pas payé part-il ? (aujourd'hui : oui)
- Livraison : au K.O. avec une mise en jeu, le commerçant la garde (choix de Claude). La lui rendre ?
- Livraison : pendant la garde à pied, pistolet en main ou rangé ? (aujourd'hui : rangé)
- Interfaces : garder les boutons, le contrat et le dialogue tirés de la montagne ?
- Livraison : quelles autres voitures ? (un seul modèle roule : le pick-up)
- Ce qui rend le joueur plus fort : les armes ou les hommes de main ? La même blessure grave pour les Hill ?
- Les autres commerçants : un tableau d'abord, « on va rien coder »
- La palette vide de l'abattoir
- Le lasso dès le départ ? 120 $, « un peu excessif »
- Comment les pâturages s'adaptent aux terrains
- Entretenir les bêtes : « très basique », à trouver
- Le point de livraison des autres commerces : « pas encore convaincu »

## Plus tard

- Livraison : la retravailler, l'essayer dans la vraie carte ; les rétroviseurs sur les autres véhicules
- Protéger son ranch : à refaire de zéro
- Un PNJ s'adapte à la voiture où il monte (`Vehicules.md`)
- Stocker le foin : un achat donne 200, une botte en demande 240
- L'employé qui livre seul à l'abattoir ; livraisons automatiques d'un client fidèle
- À cheval : les rênes, monter et descendre, la vraie selle (il la modélisera)
- Les textures des remorques
- Fumier : la paille des poules, le quad, l'employé
- La carrière des chevaux posée sans plateforme dessous
- Permis et rangs : « je vois aucune différence », que ce soit solide

## Pas sûr que ce soit fini : lui demander avant d'y toucher

Sections de décembre jamais vidées (détail dans l'archive) : négociation, seuils de poids, remorques, autres commerces,
marquage au fer, bêtes qui suivent, prendre la boutique, contrat fidèle, fumier, permis, chevaux, ventes et missions par palier,
menu [F8], progression, reproduction au bouton, optimisation.

## Après le déménagement de la ferme du père (2026-12-29)

- La route du ranch n'est pas dans le réseau de circulation : les Hill ne peuvent pas encore y rouler pour une embuscade.
- L'outil dit « ATTENTION, sur le chemin : Cloture, Carre 0 2 » : sans doute une fausse alerte de `VerifierRecul`, à confirmer en reculant.
- Le tutoriel et le dialogue du père parlent encore de l'ancienne ferme et du « terrain d'en face » : à refaire quand l'histoire est décidée.

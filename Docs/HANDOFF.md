# Passation — 2026-12-29 au soir (un seul ranch, l'abattoir dans la carte, la caméra du pick-up, le but du jeu)

Dernier commit : « Un seul ranch au sud de la carte… », poussé avec cette passation. Code pas relu avant le commit. Rien d'autre à commiter.
Laissé de côté : les nouvelles copies de `Sauvegardes/` (nos outils) ; et, pas de nous : 23 copies supprimées dans `Sauvegardes/`, les icônes Brouette, maison et source, la police LiberationSans.

## En cours

- **Dans le jeu** : tester la livraison du ranch à l'abattoir, dans la carte principale (« est-ce que c'est trop long, est-ce que c'est trop court »).
- La ferme du père est posée au ranch, l'abattoir à l'ancienne place du père. Il a lancé l'outil à 18 h 22, sans dire ce qu'il en pense.
- **Prochaine action** : son avis sur la caméra du pick-up, puis sur la livraison. Lire `Logs/Tests/livraison_abattoir.txt` (aucun trajet complet dedans pour l'instant).
- **Le jeu entier** : la discussion est en pause, rien d'autre ne se code sans accord. Tableau « La ligne directrice » sur son site, une question à la fois.
- Où la discussion s'est arrêtée : comment on peut perdre « les bêtes et les hommes » au ranch. Ensuite : à qui on vend.
- Il doit expliquer la nouvelle histoire (le père au ranch, « on sera à 2 »). Ne rien inventer.

## Codé, PAS encore vu en jeu

- **Caméra du pick-up** : la même pente en montée et en descente. Réglages sur le pick-up : `Suivi Pente` (1), `Douceur Regard Pente` (6).
- **La ferme du père et l'abattoir** : « TOUT LANCER : livrer à l'abattoir » (onglet Tester). Entrer dans le bâtiment, reculer au quai, être payé.
- L'outil a écrit « ATTENTION, sur le chemin : Cloture, Carre 0 2 » : sans doute une fausse alerte, voir si le van bute en reculant.
- Livraison à protéger : le K.O. (vente annulée, renégocier, contrat), le retour des voitures. Le reste : `ResteAFaire.md`.

## Validé en jeu (depuis la dernière passation)

- Le ranch du sud devenu celui de John, avec sa forêt, sa clôture blanche et son lac réduit : « Ok parfait ».
- L'enclos et le quai de l'abattoir dans la carte : « c'est nickel » (à son ancienne place, au sud de la ville).

## Décisions de design prises (le détail est dans les fiches)

- Un seul ranch pendant tout le jeu ; plus d'achat de terrains aux Fox → `Vision.md`, « Le ranch ».
- Le thème, le ressenti, les piliers farmer / livrer / protéger ; le but : « bâtir son empire » → `Vision.md`, « La ligne directrice ».
- Quatre besoins : argent, espace, main-d'œuvre, protection → `Vision.md`, « Ce dont le joueur a besoin ».
- Le sens : on développe dans le ranch, la ville sert à vendre, pas à acheter → `Vision.md`, « Ce que fait le joueur ».
- L'enjeu : perdre les bêtes et les hommes, pas les bâtiments → `Vision.md`.
- La ferme du père est au ranch, l'abattoir à son ancienne place, pour avoir plusieurs routes → `Vision.md`, `Abattoir.md`.
- Refusé : l'essai « Le ranch qui grandit » (« non ya rien qui va j'aime pas ») → `RanchQuiGrandit.md`.
- Refusé : John qui coupe lui-même les arbres ; dépasser les Hill comme but ; juger un gameplay sur une page web → `Vision.md`.
- Refusé : le hangar fermé de l'abattoir → `Abattoir.md`.

## Questions ouvertes

- « Une boutique Sam » : compris comme un local ouvert du même genre. Ou aussi la vraie boutique de Sam en ville ?
- L'abattoir paye lui-même le joueur (choix de Claude) : d'accord ?
- Ce qui bloque la forêt et ce qui l'ouvre ; à quoi sert la ville ; l'économie de Beckwood.
- Les deux essais du ranch : que garder, que supprimer ?
- Livraison : une mise en jeu perdue au K.O., le pistolet pendant la garde, un salarié pas payé. Le détail : `ResteAFaire.md`.

## À régler plus tard (noté par Benjamin)

- Retravailler la livraison à protéger ; ranger et acheter les véhicules ; acheter les armes.
- Le stock de foin ; débloquer les commerçants ; l'employé qui livre seul ; les textures des remorques ; les rênes et la vraie selle.

Repéré par Claude, pas corrigé :
- La route du ranch n'est pas dans le réseau de circulation : les Hill ne peuvent pas encore y rouler.
- Le tutoriel et le dialogue du père parlent encore de l'ancienne ferme.
- Des textes du 2026-12-28 sans traduction ; des € dans les boutiques et le bilan ; « Payer la banque » s'affiche par-dessus les menus.
- Pas sauvegardé : la négociation en cours, les vitrines, la tournée du camion, les bêtes choisies, la place et la porte de la remorque.
- `PiloteTrajet.Etat` plante s'il est lu avant le premier trajet. `GardeDuCorps` écrit encore des lignes de mesure.
- `C:\Users\benja\DontTouchMyRanch_Banc` : regarder dedans et demander avant de supprimer.

## Pièges

- **CartePrincipale est ouverte dans son éditeur** : ne jamais modifier la scène sur le disque, passer par un outil qu'il clique.
- Relancer l'outil de la ferme du père refait l'abattoir à neuf : une retouche à la main dans son groupe serait perdue.
- Ne pas relancer le générateur du tutoriel sur la nouvelle carte : il vise l'ancienne ferme.
- L'abattoir de la carte est tourné d'un demi-tour : un point `p` du plan est en `OrigineAbattoir - p`.
- Le corps d'un véhicule ne penche jamais, seul le modèle penche : tout point de la cabine passe par `DansLaCabine` ou `CorrigerYeux`.
- Les copies `Sauvegardes/Avant-…_2026-12-29` pèsent environ 370 Mo : ne pas les commiter.
- Les scènes d'essai sont générées : changer leur script, jamais la scène. Les dialogues sont créés une fois, ensuite ils sont à Benjamin.
- Unity garde les anciens réglages : une valeur par défaut déjà compilée ne change pas ; pour `ReglagesRanch`, renommer le champ.
- Le FBX du pick-up reste en « Read/Write ». Un virage de moins de 5,4 m est trop serré pour le camion de l'abattoir.
- Il travaille parfois sur le jeu depuis `D:\HogarthDreams`. [F3] : voir John de l'extérieur.

# Passation — 2026-12-30 (croiser des bovins : la mangeoire et la naissance)

Dernier commit : « Croiser des bovins (scène d'essai) : la boucle validée… » (5913db4), poussé, puis cette passation. Code relu. Pas encore commité : rien d'autre à nous.
Laissé de côté : les nouvelles copies de `Sauvegardes/`, les scripts `Tools/Hogarth/` du 12-29 ; et, pas de nous : 23 copies supprimées dans `Sauvegardes/`, les icônes Brouette, maison et source, `BonbonnePlastique.mat`.

## En cours

- **Croiser des bovins** (scène d'essai à part) : la boucle est validée. Il réfléchit aux caractéristiques des bêtes.
- **Prochaine action** : lire `Croisement.md`, « La nouvelle règle », et lui demander quelles caractéristiques il a choisies (2 ou 3), et de quel mélange. Ensuite seulement, coder.
- La nouvelle règle n'est pas codée : aujourd'hui c'est encore la nourriture qui choisit la race (Black, Blue ou Golden Baldy).
- **En pause, le jeu entier** : tableau « La ligne directrice » sur son site, une question à la fois. Arrêté sur : comment on peut perdre « les bêtes et les hommes » au ranch ; ensuite : à qui on vend.
- Il doit expliquer la nouvelle histoire (le père au ranch, « on sera à 2 »). Ne rien inventer.

## Codé, PAS encore vu en jeu

- **Livrer à l'abattoir, carte principale** : « TOUT LANCER : livrer à l'abattoir ». La ferme du père, le bâtiment, le quai, la paie ; « est-ce que c'est trop long, trop court ». Mesures : `Logs/Tests/livraison_abattoir.txt`.
- L'outil a écrit « ATTENTION, sur le chemin : Cloture, Carre 0 2 » : sans doute une fausse alerte, voir si le van bute en reculant.
- **Caméra du pick-up** : la même pente en montée et en descente. Réglages sur le pick-up : `Suivi Pente` (1), `Douceur Regard Pente` (6).
- Livraison à protéger : le K.O. (vente annulée, renégocier, contrat), le retour des voitures. Le reste : `ResteAFaire.md`.

## Validé en jeu (depuis la dernière passation)

- **La boucle des croisements** : mener les deux bêtes, mélanger deux nourritures à la fourche, faire naître le veau, découvrir sa race. « Franchement, c'est nickel. »
- **L'interaction dans le creux de la mangeoire** : les races, les deux cases, le symbole pour mélanger, puis plus rien.
- **La naissance** : la vache se couche, on tire le veau par les pattes, la poche, le séchage tout doux.

## Décisions de design prises (le détail est dans les fiches)

- Race + race = nouvelle race ; ingrédient + ingrédient = caractéristique ; les deux ensemble = « un nouveau veau » → `Croisement.md`.
- Le test se fait avec 2 ou 3 bêtes, « pas plus », pareil pour les mélanges → `Croisement.md`.
- À quoi ça sert : remplir les besoins des commerçants, comme dans *Schedule I* → `Croisement.md`.
- Des races de bêtes, chacune avec une conséquence sur ce que fait le joueur → `Vision.md`.
- Refusé : pancarte, noms au-dessus des bêtes, interface sur l'écran du joueur, plein écran, bouton « Mélanger », écran noir → `Croisement.md`.
- Refusé : à la naissance, la corde, le symbole de souris, essuyer le veau à la paille → `Croisement.md`.

## Questions ouvertes

- L'entretien des caractéristiques : « je te dis pas non, mais à réfléchir » (des bêtes mélangées au même pâturage).
- Un client qui veut « une race précise » ; comment s'y retrouver avec beaucoup de races.
- Le mini-jeu de naissance à chaque veau, ou seulement pour une race jamais née ? Un son pour la naissance ?
- « Une boutique Sam » pour l'abattoir : un local du même genre, ou aussi sa vraie boutique en ville ? L'abattoir paye lui-même : d'accord ?
- Ce qui bloque la forêt et l'ouvre ; à quoi sert la ville ; comment obtenir bêtes, hommes et place autrement qu'en payant (`Vision.md`).
- Les deux essais du ranch : que garder, que supprimer ?
- Livraison : une mise perdue au K.O., le pistolet pendant la garde, un salarié pas payé (`ResteAFaire.md`).

## À régler plus tard (noté par Benjamin)

- Retravailler la livraison à protéger ; ranger et acheter les véhicules ; acheter les armes.
- Le stock de foin ; débloquer les commerçants ; l'employé qui livre seul ; les textures des remorques ; les rênes et la vraie selle.

Repéré par Claude, pas corrigé :
- **Croisements : rien n'est sauvegardé** (race, vache pleine, naissance, mangeoire, découvertes). Proposé : le coder avec les caractéristiques ; il n'a pas répondu.
- **Croisements, 2 défauts vus à la relecture** (il doit dire oui avant de corriger) :
  - Une bête reprise au lasso pendant le repas : la mangeoire reste bloquée, sans rien afficher, tant que le couple n'est pas revenu (`MangeoireMelange.Attend`).
  - Le foin s'abîme en plein repas : une fourchée versée juste après (1,5 s) disparaît (`EnclosCroisement.Verifier`).
- Le debug des croisements (fenêtre « Croiser : en direct », journal, boutons) : à retirer quand le prototype entier est fini.
- La route du ranch n'est pas dans le réseau de circulation : les Hill ne peuvent pas encore y rouler.
- Le tutoriel et le dialogue du père parlent encore de l'ancienne ferme.
- Des textes du 12-28 sans traduction ; des € dans les boutiques et le bilan ; « Payer la banque » s'affiche par-dessus les menus.
- Pas sauvegardé non plus : la négociation en cours, les vitrines, la tournée du camion, les bêtes choisies, la place et la porte de la remorque.
- `PiloteTrajet.Etat` plante s'il est lu avant le premier trajet. `GardeDuCorps` écrit encore des lignes de mesure.
- `C:\Users\benja\DontTouchMyRanch_Banc` : regarder dedans et demander avant de supprimer.

## Pièges

- **Croisements** : ne rien ajouter qu'il n'a pas demandé (symbole, corde, paille : tous refusés). Lui faire valider l'idée avant de coder.
- **CartePrincipale est ouverte dans son éditeur** : ne jamais modifier la scène sur le disque, passer par un outil qu'il clique.
- Unity ne recompile que quand il revient sur l'éditeur, hors du Play : sinon il essaie l'ancienne version.
- Relancer l'outil de la ferme du père refait l'abattoir à neuf. Ne pas relancer le générateur du tutoriel : il vise l'ancienne ferme.
- L'abattoir de la carte est tourné d'un demi-tour : un point `p` du plan est en `OrigineAbattoir - p`.
- Le corps d'un véhicule ne penche jamais, seul le modèle penche : tout point de la cabine passe par `DansLaCabine` ou `CorrigerYeux`.
- Les copies `Sauvegardes/Avant-…_2026-12-29` pèsent environ 370 Mo : ne pas les commiter.
- Les scènes d'essai sont générées : changer leur script, jamais la scène. Les dialogues sont créés une fois, ensuite ils sont à Benjamin.
- Unity garde les anciens réglages : une valeur par défaut déjà compilée ne change pas ; pour `ReglagesRanch`, renommer le champ.
- Le FBX du pick-up reste en « Read/Write ». Un virage de moins de 5,4 m est trop serré pour le camion de l'abattoir.
- Il travaille parfois sur le jeu depuis `D:\HogarthDreams`. [F3] : voir John de l'extérieur.

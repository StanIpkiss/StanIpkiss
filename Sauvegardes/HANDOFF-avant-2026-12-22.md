# Passation — 2026-12-22 (le supermarché : commandes en gros et son problème avec les Hill)

Dernier commit : `dd1cd36` Prototype du supermarché, à essayer (poussé). Pas encore commité : `Docs/GameDesign.md` et `Docs/HANDOFF.md` (la discussion ci-dessous).

## En cours

**1. La première approche d'un commerçant (discuté le 2026-12-22, rien de codé).** Benjamin n'aime plus « donner une bête ou faire une mission » : « on sent pas qu'on gagne ». Il veut un enjeu, sans hasard et sans surveiller le magasin. Il veut **tester une petite mécanique** : sans doute « mettre son argent sur la table » (mise + promesse de bêtes), l'autre idée étant « ta bête contre celle des Hill ». Tout est dans `GameDesign.md`, « La première approche d'un commerçant ».
**Prochaine action** : lui faire confirmer laquelle, régler les chiffres avec lui, écrire la liste dans `EnCours.md`, puis coder chez Sam dans la scène d'essai.

**2. Le supermarché, essai pas fini :**

**Le supermarché, dans la scène d'essai de la négociation.** Tout est codé et compile. Benjamin a commencé l'essai : il a accepté le problème du gérant (6 bêtes d'au moins 500 kg à 1000 $), puis le journal s'arrête. La livraison, le paiement et le camion ne sont pas joués, et il n'a pas donné d'avis.

**Prochaine action** : il finit l'essai, je lis `Logs/Tests/negociation_boucherie.txt` et je corrige selon ses retours. Ensuite, le commerçant suivant (le parc d'engraissement a été évoqué, l'ordre n'est pas décidé) : un tableau, on se met d'accord, puis on code.

Fiches : `NegociationBoucherie.md` (commandes, problème), `Abattoir.md` (livraison), `GameDesign.md` § 8 (décisions).

## Codé, PAS encore vu en jeu

Fenêtre « Ranch > Outils et debug » > **Livrer à l'abattoir** (mettre les caisses sur « Vrai compte ») :
- **LA PREMIÈRE FOIS AU SUPERMARCHÉ** : les Hill lui imposent 4 bêtes, il lui en manque 6 ; on les livre à l'abattoir, il paye au prix normal, puis il accepte de négocier.
- **LE SUPERMARCHÉ ME FAIT UNE COMMANDE** : trois commandes (habituelle, promotion, rayon vide), 3 jours, plusieurs voyages. En jeu, « Un voyage » met un camion de 12 plein dans l'allée.
- **SEULEMENT LE CAMION, AU SUPERMARCHÉ** : le trajet et le demi-tour, les palettes, le rayon de 20 places partagé avec les Hill.
- **SAM ME FAIT UNE COMMANDE** : l'écran avec « Tu en as » en vert ou rouge, promettre sans avoir les bêtes, le poids affiché au lasso (« 512 kg ✓ », « 437 kg min. 500 kg »), la mission qui compte les bêtes prises, la pancarte OUVERT / FERMÉ.
- **La bête au lasso** : quand elle se cabre, les pattes arrière restent plantées.

Plus anciens (détail dans `EnCours.md`) : le déchargement (barrières, portillon arrière, radar de recul, arrière-boutique fermée) ; les nouveaux corps des bovins avec la corde, la marque au fer, le van, boire et manger ; la croissance des bêtes (couleurs, cou, tailles) ; le galop avec John en selle ; le contrat d'un client fidèle.

## Validé en jeu (depuis la dernière passation)

- Le grand abattoir et les transpalettes : « c'est nickel », « ça fonctionne bien ».
- Les Hill qui livrent, attendent, se garent, viennent parler : « merci c'est niquel », « j'aime bien ».
- Les conducteurs qui contournent : « je suis content de la boucle ».
- La lutte au lasso : « franchement incroyable ! » ; les pattes : « vraiment pas mal dans l'ensemble ».
- Les commandes de Sam : « dans l'ensemble, c'est pas mal » (avant le nouvel affichage ci-dessus).

Toujours valable, ne plus retoucher sans lui : la boucle pâturage → remorque à pied et à cheval, John visible en selle, le son de la corde.

## Décisions de design prises (le détail est dans les fiches)

Dans `NegociationBoucherie.md` et `GameDesign.md` § 8 :
- On négocie chez le commerçant, on livre à l'abattoir ; c'est le commerçant qui paye.
- Les Hill livrent un jour sur deux, à une heure au hasard entre 10 h et 17 h, et finissent par repartir si le quai reste pris.
- Délai : **3 jours**, « et on verra ». 7 jours : refusé. Sam garde sa commande « pour demain », mieux payée.
- On peut promettre sans avoir les bêtes, partout. Délai loupé : la fidélité baisse.
- Supermarché : 10 bêtes au minimum, que le joueur les ait ou non ; le prix de Sam ; la moitié du troupeau d'habitude, les trois quarts en promotion. Tout le troupeau : refusé.
- Son problème : les Hill lui imposent leur nombre ; les 6 bêtes livrées sont payées au prix normal.
- On garde cinq commerçants : Sam, le supermarché, le parc d'engraissement, le ranch du fleuve, le ranch des Reed.

Dans `Vision.md` : le but est de devenir le plus gros fournisseur ; pour les clans, on se concentre sur les Hill.

Choix de Claude, à valider : 5 $ de moins par bête et par bête en moins ; 31 bêtes au plus par commande ; une bête compte pour le commerçant le plus pressé ; les phrases du gérant ; 1 caisse = 4 barquettes.

Refusé, ne pas reproposer : modéliser un lasso ; clic maintenu pour calmer la bête ; plusieurs bêtes au lasso ou relancer le lasso ; sons fabriqués par code ; une bête pas choisie qui monte seule ; une rampe qui se ferme seule.

## À régler plus tard (noté par Benjamin)

- **Comment on débloque les commerçants** : leur parler et recevoir une mission, « ça me paraît faible encore ».
- **La fin du jeu** : « par la suite je verrai ». Ne rien inventer.
- **L'employé qui livre seul à l'abattoir** : décidé pour la suite ; quand et comment on le débloque, son prix : ouvert.
- La palette vide : « je sais pas ce qu'on peut faire de la palette ».
- Le lasso : l'a-t-on dès le départ ? 120 $, « un peu excessif ». Les pâturages : comment ils s'adaptent aux terrains. La progression en général. « On verra le moment voulu ».
- Les textures des deux remorques et du camion-citerne (`D:\Blender\Projects\MyRanch\Vehicules\source`).
- À cheval : les rênes, voir John monter et descendre ; la vraie selle, qu'il modélisera.

Repéré par Claude :
- **Défaut trouvé à la relecture du 2026-12-22, pas corrigé (attend son oui)** : `AbattoirCentral.PrendreLesBetes` trie les commerçants par échéance ; un commerçant sans vente promise passe en dernier. Si le supermarché attend des bêtes pendant le premier problème de Sam, il peut prendre la bête de 500 kg amenée pour Sam. Correction : faire passer d'abord `ProblemeBetesMaigres.PourLAbattoir`.
- Où livrer les acheteurs de bêtes vivantes (parc d'engraissement, deux ranchs) : à décider avec lui.
- **Pas sauvegardé** : négociation, commandes, abattoir, vitrines, Hill, supermarché (prototype, dit à Benjamin) ; et les bêtes choisies, la place et la porte de la remorque (dit, pas tranché).
- Deux textes de la fiche des poules montrent encore une touche ([G], [E]) : `Poule.cs`, propriété `Ponte`.
- Le grand van à 4 places : à valider ou retirer. `EnCours.md` est très long : à trier avec lui.

## Pièges

- La scène d'essai est **générée** : changer `SceneEssaiNegociation.cs` (ou `SceneEssaiCommerces.cs`, `SceneEssaiAbattoir.cs`) et monter `VersionNegociation` (42), jamais la scène à la main.
- Le camion de l'abattoir : un virage de moins de 5,4 m de rayon est trop serré (4,8 m ne passait pas).
- Le dialogue du supermarché est créé seulement s'il manque : le graphe appartient ensuite à Benjamin, ne pas le régénérer.
- Unity garde les anciens réglages : une valeur par défaut déjà compilée ne change pas dans les prefabs ; pour `ReglagesRanch`, renommer le champ.
- Avec Benjamin, dire « les Hill ne lui en livrent que 4, il lui en manque 6 », pas « les bêtes que les Hill lui refusent » : la formule l'a perdu.
- Lire les journaux avant de corriger (`Logs/Tests/`) : `negociation_boucherie.txt`, `troupeau.txt` (bêtes, corde), `cavalier.txt` (John en selle).
- [F3] : voir John de l'extérieur.

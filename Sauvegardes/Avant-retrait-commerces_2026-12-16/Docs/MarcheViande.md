# Le marché de la viande des Hill (PROTOTYPE)

> **Game design en refonte (2026-12-11)** : dans [GameDesign.md](GameDesign.md), la boucherie est **indépendante**, plus aux Hill ;
> le prototype économique actuel est [EconomieBoucherie.md](EconomieBoucherie.md).

Relu le 2026-12-02 (création). Codé, compile. Dossier : `Assets/Ranch/Scripts/Economie/`.

**RÉSULTAT DU 1er ESSAI (2026-12-02) : INCOMPRÉHENSIBLE.** Benjamin, en jouant : « tu veux que je teste quoi ? c'est juste une
boucherie », « c'est moi qui dois vendre la viande ? », « maintenant il y a le vendeur de la boutique avec le vendeur du bétail ? je ne
comprends RIEN ». Le joueur ne comprend pas qui fait quoi (le boucher des Hill qui achète les bêtes, sa boucherie qui vend aux clients, ta
boucherie, ton étal) ni pourquoi. Leçon : un prototype qu'il faut expliquer ne teste rien ; le joueur doit comprendre en voyant. Arrêté là.
Ce qu'il a compris en jouant (ses mots) : « il y a 2 boutiques, une à moi et une aux Hill ; je peux vendre mes bêtes à ma boutique ou aux
Hill, mais c'est tout, je ne vois rien d'autre ». **Le choix est compris ; les CONSÉQUENCES ne se voient pas** (le prix qui change,
leur boucherie qui ferme, leur message, leurs hommes qui partent : rien de perçu ; le journal : 2 h de jeu à peine, le manque arrive le
2e jour).

## Pourquoi

Benjamin, 2026-12-02 : « fais le prototype, carte blanche ; il faut que j'arrive à sentir le gameplay en jeu ». Le game design en cours
(`ClansMecaniques.md`, « La ville est une économie », **la chaîne validée** : chaque clan a besoin de ce qu'un autre produit, le ranch au
milieu) se teste sur UN maillon : **les Hill ont besoin de viande pour leurs boutiques**. Une seule question : *vendre sa viande devient-il
un vrai choix, et sent-on les Hill réagir, sans qu'on l'explique ?*

Ce qu'on regarde après l'essai :

| Signe | ✅ Ça marche | ❌ Ça ne marche pas |
|---|---|---|
| Les choix | vendu à des endroits ou des moments différents selon la situation | toujours le même endroit |
| Le retour | remarqué tout seul que les Hill manquent ou faiblissent | seulement dans [F8] |
| La rivalité | les Hill réagissent à lui | leurs réactions paraissent au hasard |

## Comment ça marche (`MarcheViande`)

- **La ville mange** `clientsVilleParJour` (40) clients × `kgParClient` (8 kg) par jour, aux heures des clients (8 h-20 h).
- **La boucherie des Hill** : un `CommerceAVendre` **tenu par le clan** (`tenuParLeClan` : pas à vendre, ses clients viennent sans employé
  du joueur ni caisse). Son **stock** (kg) : leur ranch livre chaque matin à 6 h `livraisonHill` (100-260 kg, moins que les 320 que la ville
  mange) ; ses clients le vident ; vide, elle **ferme** (pancarte « FERMÉ », plus aucun client).
- **Leur boucher** (`Boucher`, ses paliers, son menu) t'achète tes bêtes au **prix du marché** : `Acheteur.FacteurMarche` × le prix au
  kilo = de `prixManque` (×1,6, stock vide) à `prixPlein` (×0,75, stock ≥ `ratioPlein` 1,2 jour) × le respect chez les Hill (± `effetRespect`
  25 %) × `bonusOffre` (1,25) pendant leur offre. Ta bête vendue **remplit leur stock** (poids × `rendement` 0,55 ; `Acheteur.BeteVendue`).
- **Ta boucherie** (une boutique à toi, ton employé) : mène une bête au licol à son **étal** (devant la porte, `EtalViande`) → sa viande
  en stock ; elle vend au **détail** (prix du boucher ÷ rendement × `margeBoutique` 1,4). **Ses clients sont pris aux Hill** : `partJoueur`
  (35 % + renommée × `bonusRenommee`) quand les deux sont ouvertes, **tous** quand les Hill sont fermés.
- **Les Hill réagissent** (`Reagir`, toutes les 0,5 s) :
  - **en manque** (stock < `seuilManque` 0,3 jour), entre 8 h et 18 h, une fois par jour, s'ils te respectent (> `respectColere` −30) :
    **leur boucherie t'écrit** (téléphone, contact « Boucherie des Hill ») : « Amène-nous 2 bêtes dans les 30 heures, on te les paie 25 % de
    plus » ; objectif « Livrer 2 bêtes à la boucherie des Hill (0/2) » (repère sur le boucher) ; tenu : respect +10 et un merci ; raté :
    respect −10, « les Hill n'oublient pas » ; une bête vendue en plein manque : respect +3 ;
  - **en manque et ils te détestent** (respect ≤ −30) : ils viennent à ta boucherie (le **racket**, `RacketClan.Lancer`) ;
  - **tu leur prends** `clientsAvantRacket` (30) clients : ils viennent à ta boucherie (racket), respect −5.
- **Leur force** (0-100, départ 70) : chaque fin de journée, vers la part de la ville qu'ils ont servie (servis ÷ (servis + chez toi +
  perdus par tous)). **Elle se voit** : leurs hommes devant leur boucherie (0 à 3 : Dale, Buck, Rusty Hill). Les étals montrent le stock
  (10 morceaux de viande).

## Les branchements (sans dépendance des commerces vers le marché)

- `CommerceAVendre.IVenteEnStock` / `CommerceAVendre.VenteEnStock` (`CommerceAVendre.Clients.cs`) : un commerce géré par le marché prend
  ses clients par jour et son panier du marché, ferme sans stock (`Fermeture`), et chaque vente consomme le stock (`Vendu`).
- `CommerceAVendre.tenuParLeClan` : ses clients tournent sans qu'il soit acheté (Update : seulement les clients).
- `Acheteur.FacteurMarche` (× le prix au kilo du boucher, 1 sans marché) et `Acheteur.BeteVendue` (événement à chaque vente).

## Artifices de l'essai (dits à Benjamin)

- **Le troupeau ne vieillit pas** et reste en forme (20 mois, santé ≥ 92, 560-600 kg, qualité 85) : un mois de bête dure 60 s
  (`secondesParMois`) et le boucher veut 18-24 mois : sans ça, il refuserait tout au bout de 6 minutes. (Problème du jeu à régler à part.)
- **Rien n'est sauvé** (stock, force, offre) : prototype ; sauvé une fois la mécanique validée.
- Pas de vol de bêtes (le vol des Hill a besoin de sa route sur la carte) : leur colère passe par le racket.

## La scène d'essai

« Ranch > Outils et debug » > Tester en jeu > **TOUT LANCER : le marché de la viande des Hill** (`Editor/Outils/SceneEssaiMarcheViande.cs`,
`Assets/Ranch/Scenes/Essais/MarcheViande.unity`, générée) : la rue ; à l'ouest la boucherie des Hill (Earl Hill au comptoir pour leurs
clients, venus de l'ouest ; **leur boucher DEHORS derrière leur étal**, sur le trottoir : on lui vend ses bêtes là ; leurs hommes) ; à
l'est ta boucherie (Joe Hale au comptoir, **ton étal** devant la porte, le racket des Hill ; clients depuis l'est) ; au sud ton pâturage et
8 vaches ; John au milieu, +2 000 $, **une vache déjà au licol** à côté de lui. « Refaire la scène du marché de la viande » la reconstruit.
(2e version, même jour, Benjamin : « la vente ne fonctionne pas » : le journal montrait qu'il avait parlé à Joe et aux hommes des Hill,
jamais au boucher, caché au fond de la boutique, et pris aucune vache : le boucher est sorti, la vache donnée au départ.)

- **[F8] > Viande** (retiré du menu le 2026-12-08 à la demande de Benjamin ; `MarcheViande.DessinerOnglet` reste dans le code) : stock et ratio des Hill, prix du boucher, force, ton stock, clients du jour (Hill / toi / perdus), clients pris,
  respect, offre ; boutons : vitesse ×1/×3/×6, stock des Hill à 0, livraison, respect ±30, une vache au licol, une bête de plus
  (pâturage), +100 kg à ton étal.
- **Journal** `Logs/Tests/marche_viande.txt` : une ligne d'état par heure de jeu, chaque événement (livraison, fermeture, vente, offre,
  racket, fin de journée et force).

Tous les chiffres sont des PROPOSITIONS sur l'objet « Marché de la viande » (inspecteur).

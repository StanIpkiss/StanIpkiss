# Les commandes de bêtes

Relu le 2026-12-10 (le nombre de bêtes d'une mission vient du troupeau du joueur, plus du palier ; noms des bêtes demandées explicites, plus de « génisse ») ; 2026-12-09 (toutes les missions de bêtes demandent le « Permis de vente alimentaire » : sans lui, seulement la vente directe ; `Commandes.md` « Les permis ») ; 2026-12-08 (nombre de bêtes et prix × le palier, `VentesParPalier.md` ; même jour : les missions par palier) ; 2026-12-07 (ouvertes au premier pâturage acheté ; la vente se fait chez l'acheteur, plus dans l'enclos ; avant : création, essayée par Benjamin).

**Ouvertes au premier pâturage acheté (2026-12-07, Benjamin : « dès le pâturage acheté ; comme ça, on annonce au joueur qu'il pourra
vendre des bêtes »)** : sans pâturage acheté (posé ou en attente au PC ; pas un pâturage de départ de la scène), aucune offre de bêtes
dans l'appli (seulement les œufs). Au premier : chaque acheteur déjà ouvert (renommée, permis) écrit au téléphone « On a appris que
vous avez acheté des terres. Quand vous aurez des bêtes, on vous les achète. » et sa première offre passe avant les autres ; ceux qui
s'ouvrent plus tard (le ranch du fleuve à 20…) écrivent le message habituel. **Depuis le 2026-12-09**, tous demandent le permis de
vente alimentaire : sans lui, personne n'est ouvert au premier pâturage (pas d'annonce) ; dès 20 de renommée, chacun écrit qu'il attend
le permis (`BureauDuComte`). Reste ouvert ensuite (sauvé : `Etat.ouvertes` ; ancienne
partie : s'ouvre dès qu'elle a un pâturage acheté). Essai : [F8] > Vendre (Étapes), étape 1 = fermées, bouton « Comme si j'achetais un
pâturage » ; étapes 2 à 5 = ouvertes.

Code : `Scripts/Economie/CommandesBetes.cs` (le système, la colonne `PalierCommande`), `Acheteur.LesPaliers` / `Acheteur.Vendre` et
`UI/MenuBoucher.cs` (la vente), l'appli « Commandes » dans
`Scripts/UI/EcranTelephone.cs` (les cartes des œufs et des bêtes ensemble). Réglages : `ReglagesRanch` > « Commandes de bêtes ».
Essai : `Editor/Outils/EssaiCommandesBetes.cs`.

## Ce que Benjamin a validé (2026-12-07)

- Des **missions de vente de bêtes comme les œufs** (`Commandes.md` : offres au téléphone, étoiles, délai, renommée), avec
  **plusieurs acheteurs** (« si t'as que deux boutiques, c'est pas intéressant ; il faut qu'on ajoute des choses »).
- Les acheteurs : le **boucher** et l'**abattoir** (des Hill, au parc de vente), le **parc d'engraissement** (des jeunes bêtes, veaux
  sevrés de 6 à 10 mois : vente rapide, moins chère) et **les autres ranchs** (des reproducteurs : taureau, génisses, vaches ; la qualité
  et l'élevage comptent, pas le poids). Le supermarché : il n'achète pas de bêtes vivantes (pas tranché).
- La première version (« ouais ça me va, vas-y ») : chaque lieu est un client ; **la variété vient de la demande** (quelle bête, combien,
  quel âge, quelle qualité, quel délai) ; la livraison au van jusqu'à l'**enclos de livraison** du client ; un TOUT LANCER.
- **Après son essai** (« j'ai juste mis les bêtes, il les a comptées et j'ai eu l'argent : c'est pas du tout ce qu'il faut, il faut que
  j'aille voir le vendeur ») : l'enclos ne fait que **garder** les bêtes ; on **parle à l'acheteur** ; son menu de vente montre la
  commande ; les bêtes qui conviennent sont payées au prix de la commande ; une bête qui ne convient pas se vend toujours au prix
  normal, hors commande. Les ranchs : **un éleveur PNJ attend à l'enclos**.
- (même jour, « je t'ai dit qu'il fallait plus d'acheteurs, pourquoi il y en a que 2 ? ») : ne jamais couper des acheteurs pour
  simplifier ; la variété des clients passe avant.

## Comment ça marche

- **Les clients** (`clientsBetes`, chiffres FICTIFS) : un nom, un lieu, la renommée et le permis qu'il faut, et ses **demandes**, chacune à
  un niveau (1★ à 3★) : le nom d'une bête et de plusieurs (« jeune vache » / « jeunes vaches »), combien (de, à), le sexe, l'âge en mois (de, à),
  la santé, le poids et la qualité d'élevage minimum, le prix d'une bête. Au départ :
  - **Noms explicites** (2026-12-10, Benjamin : « génisse, c'est quoi ? » → « mets des noms explicites ») : jamais un mot d'éleveur.
    **Refait le 2026-12-10** (Benjamin : « j'ai eu un taureau de qualité, je ne sais pas de quelle qualité il faut qu'il soit ») : le
    nom dit SEULEMENT la bête : abattoir et boucherie « vache ou taureau » ; parc d'engraissement « veau » ; ranch du fleuve « vache
    adulte », « jeune vache », « taureau adulte » ; Reed « vache », « taureau », « jeune vache ». **Chaque exigence a son mot et son
    chiffre** : carte du téléphone « Âge : 24 mois ou plus · Santé : 80 ou plus · Qualité : 70 ou plus » (`Exigences` ; sans exigence :
    « Âge, poids, qualité : peu importe ») ; objectif à l'écran court, « Livrer 0/1 taureau adulte : Le ranch du fleuve, avant 04:26 »,
    et dessous une **petite ligne grise** « 24 mois et plus · santé 80+ · qualité 70+ » (`ExigencesCourtes`, `Objectifs.Ajouter(clé,
    texte, détail)` ; Benjamin : « la grosse ligne, c'est énorme » → son choix « court + petite ligne grise »). La pancarte du pâturage montre aussi la **santé** de chaque bête, pour
    comparer. Les anciens noms ci-dessous (génisse, veau sevré…) = ces demandes-là.
  - Renommée qu'il faut (2026-12-07, proposition pour l'essai de la progression, `Renommee.md`) : abattoir et Reed 0, ranch du
    fleuve 20, boucherie Miller 40.
  - **L'abattoir** (`@abattoir`) : 1★ 1-2 bêtes adultes (4 mois et plus) de 350 kg et plus (2026-12-17) 650 $ ; 2★ 2-3 bêtes de plus de 450 kg 750 $ ; 3★ 4 bêtes
    de plus de 500 kg 800 $ (2026-12-07) ;
  - **La boucherie Miller** (`@boucher`) : 2★ une bête de boucherie (les exigences du palier Supérieur) 1 500 $ ; 3★ 2 bêtes
    d'exception (celles du palier Excellent) 2 100 $ ;
  - **Le parc d'engraissement** (lieu « Parc d'engraissement » : **pas encore sur la carte**, donc pas d'offre ; dans la scène de la
    progression, oui ; son gérant « Dale Whitaker », `PnjParcEngraissement`, attend à l'enclos comme les éleveurs, 2026-12-07) : 1★ 2 veaux sevrés
    (6-10 mois) 600 $ ; 2★ 3-4, santé 60, 650 $ ; 3★ 5-6, santé 80, 750 $ ;
  - **Le ranch du fleuve** (repère « Ranch du fleuve ») : 1★ une vache (24 mois et plus) 1 300 $ ; 2★ 2 génisses (12-24 mois, qualité
    50) 1 700 $ ; 3★ un taureau reproducteur (24 mois et plus, santé 80, qualité 70) 4 000 $ (2026-12-07 : 3 200 $ payait moins que la 2★) ;
  - **Le ranch des Reed** (repère « Clan des Reed ») : 1★ une vache (12 mois et plus) 1 100 $ ; 2★ un taureau (18 mois et plus) 2 200 $ ;
    3★ 2 génisses (12-24 mois, qualité 60) 1 900 $ (2026-12-07 : « chaque client donne chaque niveau », Benjamin : « oui, ajoute-les ») ;
  - **Pas les Hill** (Benjamin, 2026-12-07 : « les Hill ne m'achètent jamais les bêtes, ce sont mes rivaux ») : retirés des clients.
- **Les offres** : de `heuresCommandes` (7 h-18 h), toujours **une de chaque niveau** (1★, 2★, 3★) qui attend, d'un client au hasard qui a
  une demande de ce niveau (sa renommée, son permis, son lieu trouvé, **quelqu'un pour acheter** (`PeutAcheter` : un `Acheteur` sur
  l'objet du lieu, ou un `eleveur` réglé), pas déjà une commande en cours). Une offre partie (acceptée, refusée,
  pas acceptée en `heuresPourAccepterBetes` 4 h) : la suivante de ce niveau `heuresEntreCommandesBetes` (2 h) plus tard. Les paliers à
  partir de `renommeeSans1Etoile` (40, Quelqu'un) : pas de 1★, comme les œufs. Le téléphone sonne. **Depuis le 2026-12-08, pour chaque
  palier atteint et coché** (`VentesParPalier.md`, « Les missions par palier ») : la mission garde son palier (nombre de bêtes, prix) et
  va dans son onglet de l'appli.
- **Un nouveau client t'écrit** (2026-12-07, comme les œufs, `Commandes.md`) : le ranch du fleuve à 20, la boucherie à 40… écrivent
  au téléphone quand ils s'ouvrent (« On entend parler de vos bêtes : on aimerait vous en acheter. ») ; leur première offre passe avant.
- **Le délai** : `heuresPreparationBetesParEtoiles` (10 / 8 / 6 h) + un aller × `margeTrajetBetesParEtoiles` (6 / 4 / 3) ; l'aller comme
  pour les œufs (`CommandesOeufs.HeuresTrajet`). Comme les œufs (2026-12-10) : **l'heure de livraison est fixée dès l'offre** (offre +
  délai, « Livrer avant … » sur la carte) ; l'offre s'en va à `heuresPourAccepterBetes` ou quand il ne reste plus que le trajet. **Le nombre de bêtes** (2026-12-10, Benjamin : « les missions s'adaptent à ce que le
  joueur a », « un pâturage avec 2 bêtes → entre 2 ou 3 bêtes ») vient de **son troupeau** (VALIDÉ EN JEU le 2026-12-10 avec toute la boucle de vente) (`TroupeauDuJoueur` : ses bovins, veaux
  compris, posés ou en attente au stock) et des étoiles (`QuantitePourTroupeau`) : `partTroupeauParEtoiles` (1/3, 2/3, 1) du troupeau,
  jusqu'à + `enPlusTroupeauParEtoiles` (0, 0, 10 %), au moins 1 ; une 3★ demande tout ou un de plus. Tableau validé : 2 bêtes → 1 / 1-2 /
  2-3 ; 5 → 1-2 / 3-4 / 5-6 ; 10 → 3-4 / 6-7 / 10-11 ; 20 → 6-7 / 13-14 / 20-22. Le palier et le « de… à… » de la demande (`quantite`)
  ne comptent plus. Journal : « OFFRE … (troupeau : N) ». **Le prix d'une bête** : celui de la demande × le palier du joueur (« prix ») × (1 + `bonusPrixParKmBetes` 0,15 × km),
  arrondi à 10 $.
- **L'appli « Commandes »** : les cartes des œufs et des bêtes ensemble (acceptées d'abord, puis par étoiles). Une carte de bêtes :
  « 2 génisses » et le total « 3 400 $ », ce qu'il demande (« 12 à 24 mois · qualité 50+ », au plus 2 lignes), puis l'heure (« Livrer
  en 9,5 h », acceptée : « Livré 1/2 · avant le lendemain à 08:00 »). (2026-12-07 : refaite plus lisible, voir `Commandes.md`.)
- **Acceptée** : un objectif (« Livrer 2 génisses : Le ranch du fleuve, avant 18:00 »), marqué sur la boussole à l'**enclos de livraison**
  du client :
  - **boucher, abattoir** : leur enclos de vente du parc de vente ;
  - **les autres** : un enclos (le prefab `Commerces/EnclosVente`, `enclosLivraisonBetes`) **posé en jeu, aucune scène touchée** : à un
    objet « Livraison des bêtes » posé à la main à moins de 150 m du lieu (sa position, sa rotation : la barrière du côté −Z) ; sinon au
    bord de la route la plus proche du lieu (moins de 200 m), la barrière vers la route, en glissant le long d'elle ; sinon autour du lieu.
    Plusieurs repères « Livraison des bêtes » à moins de 150 m : le plus proche du lieu (2026-12-07). Une place : à plat (moins de 1 m d'écart sous l'enclos et là où le van recule), rien de solide dedans ni devant, pas sur une route, pas
    dans un pâturage. Le même enclos pour toute la session.
    **Son éleveur** (`ClientBetes.eleveur` : Prefabs/NPC/PnjEleveurFleuve « Lou Brennan », PnjEleveurReed « Ellis Reed »,
    créés par `Editor/Pnj/EleveursAcheteurs.cs` s'ils manquent : fiche au hasard, corps d'un marchand sans boutique ni
    horaires, dialogue de base « Voir les bêtes » / « Pas maintenant. ») est posé avec l'enclos, à côté, près de la barrière, tourné
    vers elle (`PoserEleveur`). Composant `EleveurAcheteur` : il n'achète QUE ce qu'il a commandé (aucun palier à lui : seule la
    colonne « Commande »).
    (2026-12-07 : leurs dialogues n'étaient pas dans le projet Yarn, qui ne se recompilait pas pour un NOUVEAU fichier .yarn : on leur
    parlait, rien ne s'affichait. `ExportYarn.Ecrire` recompile maintenant le projet pour un nouveau fichier ; `EleveursAcheteurs` le
    recompile s'il lui manque leurs répliques.)
  - Un acheteur qui a un dialogue (boucher, abattoir, éleveur) passe TOUJOURS par lui (`Acheteur.Decrire/Interagir`) : pendant la
    conversation, [E] sur lui ne fait rien (avant : la vente s'ouvrait par-dessus le dialogue). La vente : « Voir les bêtes ».
- **Livrer = vendre à l'acheteur** (2026-12-07) : on lâche les bêtes dans son enclos (au licol, ou sorties du van), **rien n'est compté**,
  puis on **parle à l'acheteur** et on ouvre son menu de vente (`MenuBoucher`). Une commande acceptée chez lui y ajoute une **dernière
  colonne, « Commande »** (`CommandesBetes.PalierCommande`, ajoutée par `Acheteur.LesPaliers`) : ce qu'elle demande, case par case (santé,
  poids, âge avec le sexe s'il en faut un, qualité ; en vert ou en rouge), et son prix par bête. Une bête qui convient y est vendue **par
  défaut** (c'est la colonne la plus haute qu'elle atteint) ; on peut cliquer un autre prix pour la vendre hors commande. Une bête qui ne
  convient pas se vend toujours aux paliers de l'acheteur (le boucher refuse ce qui n'atteint aucun de ses paliers). Vendue à la colonne
  « Commande » (`Acheteur.Vendre(…, palier)` → `CommandesBetes.Vendue`) : **payée tout de suite** au prix de la commande, comptée
  (l'objectif dit ce qui reste), journal. Les textes des cases rapetissent s'ils ne tiennent pas (3 colonnes chez le boucher).
- **Complète avant l'heure** : « Commande livrée : … », renommée +`renommeeCommandeBetesReussie` (4). **L'heure passée** : celles déjà
  vendues restent payées, renommée −`renommeeCommandeBetesRatee` (2), l'objectif en rouge.
- **Sauvé** : `Partie.commandesBetes` (offres, commandes, ce qui est livré ; vide pour une ancienne partie : aucune). Au chargement,
  les enclos et les objectifs reviennent.
- **[F8] > Vendre** (section Missions : offres 1★/2★/3★, Accepter, Me donner les bêtes ; replié, « Détail des clients ») : chaque client (distance au ranch, renommée, son enclos), « Offre de lui », « Enclos » (le
  poser et dire où), les commandes en cours (« Accepter », « Heure passée », **« Me donner les bêtes »** : celles qui restent à
  livrer, créées à droite de John comme au marché, réglées pour convenir (sexe, âge au milieu de la fenêtre ou 24 mois, santé, poids,
  qualité au-dessus du minimum), laissées là ; le journal dit si chacune convient ; la sauvegarde est bloquée jusqu'à la fin du Play),
  « Offre de bêtes 1★ / 2★ / 3★ ».
  **Journal** : `Logs/Tests/commandes_betes.txt`. Le lieu d'un client est gardé une fois trouvé (le chercher parcourt toute la
  carte : l'onglet ramait, 2026-12-07) ; un lieu introuvable n'est recherché qu'une fois toutes les 10 s.

## L'essai

« TOUT LANCER : les commandes de bêtes (carte principale) » : Play sur la carte ; 8 h hors des heures des commandes ; le pick-up et le van
accroché garés au bord de la route la plus proche du ranch de John, porte ouverte ; derrière, 7 bêtes d'essai (2 veaux sevrés de 7 mois,
une vache, 2 génisses de qualité, un taureau d'élite, une bête d'exception pour le boucher), lâchées là ; l'enclos de chaque client posé
tout de suite ; une offre de chaque niveau. Le journal ajoute ses lignes « [essai] » et, chaque seconde, où sont John, le van et chaque
bête (son âge : **1 mois = 1 min**, les fenêtres d'âge sont courtes ; hors pâturage, une bête ne vieillit pas).

## Pas encore

- Le parc d'engraissement sur la carte (où ?).
- Les enclos de livraison posés en jeu : à remplacer par de vrais lieux (règle « lieux de la carte finis ») une fois les places validées.
- Les gardes des Hill, l'entrée arrière : pas pour les bêtes.

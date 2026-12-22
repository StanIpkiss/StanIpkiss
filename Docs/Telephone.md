# Le téléphone de John

Relu le 2026-12-22 (appli Contrats, tâches par catégorie) ; 2026-12-16 (plus d'employés de boutique ni de commerces sur la carte) ; 2026-12-10 (appli Commandes : une offre d'œufs ou de bêtes affiche « Livrer avant 09:00 », son heure de livraison FIXÉE
dès l'offre (« il faut une heure fixe »), au lieu de « Livrer en 2 h » ; le compte « Livrer 4/9 œufs » est dans l'OBJECTIF à l'écran, pas sur
la carte (Benjamin : « l'objectif à l'écran, pas ailleurs », voir Commandes.md) ; les chevaux gardent
« Livrer en N jours » ; sur une carte, ce qu'il veut prend toute la largeur, sur deux lignes si besoin, plus coupé
par « … » ; le prix est à droite de la ligne du temps) ; 2026-12-09 (il ramait avec beaucoup de contacts et de messages, carte de debug : `TelephoneJoueur.Version` change à chaque
message reçu ou lu ; contacts refaits au plus 2 fois par seconde ; contacts non lus, bulles de la conversation et « marquer lu » refaits
seulement quand un message change, plus à chaque image) ; 2026-12-04 (appli Réputation) ; 2026-12-02 (audit : zone de la carte commune `ZoneDuMonde`, boutiques classées par ce qu'elles vendent, `CarteIllustree` dans `Editor/`) ; 2026-11-27 (message du 2e pâturage) ; 2026-11-18 (création, tranche jouable étape 2 ; puis, le même jour : message au lieu d'un appel, icônes, interactif). Codé,
compile ; pas vu en jeu.

## Ce que Benjamin a décidé (2026-11-18)

- Un téléphone que John sort avec **[Tab]**. **Dans la main** (règle des objets tenus) **et son écran en grand en bas à droite**.
- **Interactif** : sorti, la souris est libre et on clique. **Des icônes simples** : « **Tâches** » (l'objectif en cours, un vrai but :
  « Payer la banque : 1 600 $ avant dimanche » ; les objectifs existants, pas de 2e système) et « **Contacts** », avec **Stanley** dedans.
- **Stanley envoie un MESSAGE** (pas un coup de fil) **le lendemain matin, quand John se lève** : en gros « avec des œufs, tu ne paieras
  pas ta dette à temps ; en ville, des familles ont du travail, va les voir ». **Une seule fois, sauvé.**
- **Le jour 1 est un lundi** : la semaine de la dette (jours 1 à 7) finit un dimanche.
- Pas de commande de clan imposée, pas encore de jauges. Le déroulé du tutoriel n'est pas touché.
- Première version (le même jour, remplacée) : un appel vocal à 19 h le premier soir, avec sonnerie et décroché. Son dialogue
  `StanleyAppel.asset` n'est plus utilisé (laissé tel quel, à supprimer si on veut).

## L'appli Contrats (2026-12-22, rendu validé : « nickel » ; la sauvegarde reste à essayer)

- **Demandé** (Benjamin) : « une icône avec tous nos contrats » ; « pour l'instant, on pourrait juste consulter » : « quel jour on livre, le nombre de bêtes », « les chiffres et les jours ». Répondre au client reste dans Contacts. Le PC viendra après (ses stats, « plein d'autres choses »).
- **Interface validée** (Benjamin, 2026-12-22) : « j'aime beaucoup l'idée 1. Je trouve ça intéressant d'ajouter les têtes » ; « on peut faire ça, c'est vraiment sympa ». Maquette : https://claude.ai/artifact/HaRFQK3ASokRoJYtJHiCtB (« Idée 1 »).
  - **La semaine** : sept colonnes, la tête de chaque commerçant sur ses jours de livraison ; coche verte = livré, croix rouge = manqué. Un clic sur un jour : dessous, qui on livre et combien de bêtes. Plus rien à livrer cette semaine (ni rien aujourd'hui) : la semaine suivante (« Lundi prochain »).
  - **Un clic sur un commerçant** : sa tête en grand, une ligne par sorte de bête (combien par semaine, quel poids au moins, quel prix pièce), et le total par semaine en gros.
- **Refusé** : trop d'infos (« ça fait trop surchargé, il y a trop d'infos, on sait pas »), une phrase pour ce que le calendrier montre déjà, deux écrans qui répètent la même chose, l'idée 2 (une liste de commerçants).
- **Aujourd'hui surligné** (2026-12-22 : « il faudrait le jour qui soit surligné, qu'on comprenne quel jour on est ») : en blanc brillant (doré REFUSÉ : « le orange je suis pas fan »), une flèche au-dessus qui pointe dessus (« une flèche qui pointe vers le jour, juste au-dessus »), sa lettre sur une pastille blanche, sa colonne éclaircie, « Aujourd'hui » écrit dessous s'il est choisi. Le contour blanc = le jour choisi. À essayer.
- **Pas affiché** : ce qu'on a gagné (retiré pour épurer ; chaque livraison payée est quand même notée et sauvée, `ContratSigne.livraisonsFinies`, pour le PC).
- **Survol** (Benjamin, 2026-12-22 : « on n'arrive pas à voir ce qui est interagissable ») : sur tous les boutons du téléphone, un contour blanc et un voile clair, les petits grossissent un peu (`EclaireAuSurvol`, à essayer) ; les lignes des commerçants ont un fond.
- **Vaches et taureaux** (Benjamin, 2026-12-22 : « on part sur des vaches et des taureaux fixés à la signature ») : voir `NegociationBoucherie.md` « Le contrat ». Dans l'appli : « 4 vaches, 1 taureau » sur le jour, une ligne par sorte dans le contrat ; « j'aimerais voir comment ça rend sur le contrat ».
- **Ouvert** : une vente négociée une seule fois (sans contrat) n'y est pas ; à trancher.
- **Sauvé** : « il faut qu'on sauvegarde les contrats, c'est très important » : `SauvegardeNegociation.cs`, voir `NegociationBoucherie.md` « Sauvegarde ».
- **Code** : `EcranTelephoneContrats.cs` (suite de `EcranTelephone`) ; les jours viennent de `NegociationCommercant.CeJour`. Les têtes : `Resources/Telephone/Portraits/<nom>.png`, le vrai visage du PNJ dans un rond, faites par l'éditeur (`PortraitsCommercants`) : celles qui manquent toutes seules à l'ouverture d'Unity, toutes avec l'outil « Refaire les photos des commerçants » ; sans photo, un rond et sa lettre.
- **Essai** : fenêtre des outils, « TOUT LANCER : les contrats dans le téléphone » (à supprimer une fois validé, avec `EssaiAppliContrats`, `EssaiSousContrat`, `EssaiContrats`).

## Les classes

- **`TelephoneJoueur`** (`Scripts/Joueur`) : posé tout seul dans toute scène qui a un joueur (`Mains`).
  - [Tab] (`ReglagesRanch.toucheTelephone`) sort / range. Sorti : souris libre, regard arrêté (`Joueur.RegardBloque`), `Mains.MenuOuvert`
    (pas de [E], de poing, de lasso…) ; on peut marcher. Rangé : tout est rendu. Refusé (son de refus) pendant un mini-jeu, un menu, une
    conversation, ou avec un objet à deux mains ; rangé tout seul si un mini-jeu ou un dialogue commence. Sons d'ouverture / fermeture.
  - **Messages** : `Recevoir(clé)` (une fois par clé : deux petits bips, l'icône qui bat), `Recu`, `NonLu(contact)`, `MarquerLu(contact)`,
    `Bulles(contact, liste)`. Les bulles d'un message = **les répliques d'un graphe de Ranch > Dialogues**, du Début à la fin (ses textes ;
    traduits par `Langue.T`). `Contacts` : { Stanley }.
  - **Le message de Stanley** (`MessageDuLendemain`, clé `stanley_lendemain`) : seulement là où la dette compte (carte principale), dès que
    le jour est ≥ 2, la partie relue et le jeu reparti (le bilan de la nuit fermé), 2 s après. Une partie d'avant le téléphone, déjà plus
    loin que le jour 1, le reçoit au chargement.
  - Ouvert avec un message non lu : il s'ouvre directement sur la conversation.
  - Son : `ReglagesRanch.sonMessage` ; vide, deux bips fabriqués par code (mi, sol).
- **`EcranTelephone`** (`Scripts/UI`) : canvas créé par code (tri 44, clics : `FabriqueUI.AssurerClics`), 330 × 560 en bas à droite (le
  dialogue, centré, ne le recouvre pas). Coque, bulles, cartes des commandes, fiche et étiquettes de la carte : `StyleRanch.PoserRelief`
  (2026-12-09, saccades : une petite texture étirée, plus une texture dessinée par taille). En haut, le jour et l'heure (« Mercredi · 14:20 », 2026-11-18). Pages : **Accueil** ( les icônes Tâches — liste cochée sur fond ambre — et Contacts —
  silhouette sur fond bleu —, une pastille rouge sur Contacts s'il y a un message non lu), **Tâches** (`Objectifs.Taches` ; 2026-11-18,
  Benjamin : « que le joueur puisse gérer ses tâches comme bon lui semble » : chacune a un **interrupteur** ; allumé (vert), elle est
  **suivie** : écrite à gauche de l'écran et marquée sur la boussole à son lieu ; éteint (gris, texte grisé), seulement dans le
  téléphone ; un clic sur la ligne bascule ; sauvé, voir `UI.md` « Tâches suivies » ; **depuis le 2026-12-22, une icône par catégorie, puis ses tâches ; des cloches à la place des interrupteurs**, `EcranTelephoneTaches.cs`, à essayer), **Contacts** (2026-12-09, Benjamin : « je peux plus cliquer », « catégoriser avec les lettres de l'alphabet », « avec une molette » :
  en haut « Tous » et les lettres qui ont des contacts, la choisie en bleu ; un clic sur une lettre ne montre que ses contacts ;
  dessous, une liste qui défile à la molette, lignes de 50 px : rond avec la lettre, nom sur une ligne, pastille rouge ; « Tous » :
  chaque lettre en titre au-dessus des siens. Rang et lettre sans l'article ni les accents : « Le motel » sous M, « L'abattoir »
  sous A. Retour à l'accueil : de nouveau « Tous »), **Conversation** (les bulles ; lue à l'ouverture). Flèche de retour en haut
  à gauche. Boutons avec les sons de l'interface (`SonsInterface.Brancher`). Rangé avec un message non lu : une icône verte (une bulle)
  bat en bas à droite.
- **`Telephone`** (`Scripts/Objets`, sur le prefab `Objets/Telephone`) : levé devant la vue du côté de la main libre (la droite, ou la
  gauche si la droite tient un objet), la main dessus par `CorpsJoueur.MainDroiteSur` (+ `PaumeVers`, `DoigtsSens`). Réglages sur le
  prefab : `pointDePrise`, `positionDansLaVue`, `rotationDansLaVue` (main droite ; la gauche en miroir), `dureeGeste`, `descente`.
- **`CorpsJoueur`** : `MainLibreGauche`, `MainLibreDisponible` (ajoutés pour le téléphone).
- **`Dette`** : l'objectif devient « Payer la banque : {montant} $ avant {jour} » (reste à payer cette semaine,
  `Temps.NomDuJour(JourLimite)`), réécrit après un paiement partiel ; la croix rouge d'une échéance manquée garde « Payer la banque ».
- **`Temps.NomDuJour(jour)`** : lundi … dimanche (jour 1 = lundi), traduits à l'affichage.

## Le message du recrutement (2026-11-18, Benjamin : « quand le joueur achète 2 poulaillers, Stanley explique qu'il peut recruter »)

Clé `stanley_recrutement`, contact Stanley : une fois, dès que `PoulaillersAchetes()` (poulaillers achetés installés, `Rang` > 0, + ceux
au stock des propriétés) ≥ `ReglagesRanch.poulaillersPourRecrutement` (2), dans la carte de la dette. Texte : le graphe
`ReglagesRanch.messageRecrutement` (`Dialogues/Graphes/StanleyRecrutement.asset`, créé par « Téléphone : préparer », prototype : Marcel
cherche du travail devant le diner, on lui dit quoi faire depuis l'ordinateur) ; bouton « Téléphone : écrire le message du recrutement ».

## Le message des 2 enclos (2026-11-27, Benjamin : « quand le joueur achète un 2e pâturage, il reçoit une notification de Stanley » ;
puis « dès qu'il a 2 choses, pâturage ou poulailler, il reçoit la notif »)

Clé `stanley_paturage`, contact Stanley : une fois, dès que `PaturagesDuJoueur()` ≥ `ReglagesRanch.paturagesPourMessage`
(2), dans la carte de la dette. Comptés ENSEMBLE, pâturages et poulaillers : achetés (`Paturage.Achete`, `Poulailler.Rang` > 0) ou posés
sur un terrain du joueur (`ZoneRanch.EstAuJoueur`), plus ceux à installer (`TerrainsEnAttente`, `PoulaillersEnAttente`) et rangés au stock.
Console, à chaque changement : « message des 2 enclos : N enclos à John (pâturages, poulaillers, à installer, au stock, pas à lui) ».
**Le message du 2e poulailler (ci-dessus) n'est plus envoyé** : remplacé par celui-ci (il n'avait d'ailleurs jamais eu de texte sur la carte). Texte : le graphe
`ReglagesRanch.messagePaturage` (`Dialogues/Graphes/StanleyPaturage.asset`, créé et relié tout seul au chargement des scripts s'il manque) :
« Si tu vois que tu t'en sors pas trop tout seul, tu peux aller recruter une personne pour ton terrain. » ; bouton « Téléphone : écrire
le message du 2e pâturage ». Sauvé avec les autres messages reçus. Console : « message de Stanley au 2e pâturage (N pâturages à John) ».

## Les sortes de messages et les contacts : déclarés par leur système (audit 2026-12-02)

`TelephoneJoueur` ne connaît plus les boutiques, les Hill ni la banque. Chaque système déclare au chargement du jeu
(`[RuntimeInitializeOnLoadMethod]`) sa **sorte de message** (`TelephoneJoueur.Declarer(new SorteMessage { prefixe, contact, bulles })` :
les clés qui commencent par ce préfixe, qui l'envoie, ses bulles) et ses **contacts** (`DeclarerContacts(ordre, ajouter)`). Déclarés :
`MessagesBanque` (Clans : `banque_retard|…`, contact « Hill National Bank », ordre 10), `ContactsEmployes` (Employes : chaque employé
recruté, 20), `MessagesVolHill` (Clans : `vol_hill|…`). Stanley reste le premier contact ; ses messages sont des graphes (`GrapheDe`). **Un nouveau message** : une petite classe
statique dans le dossier de son système, qui déclare sa sorte ; rien à changer dans le téléphone. Les clés déjà sauvées ne changent pas.

## Répondre à un message (2026-12-17)

`SorteMessage.reponses` (contact → oui / non, ou null) : « Accepter » et « Refuser » sous les bulles tant qu'une réponse est attendue. Une bulle qui
commence par `TelephoneJoueur.DeMoi` est celle du joueur (à droite, en bleu). 1er usage : `MessagesContrat` (`NegociationBoucherie.md`).

## Les messages de la banque (2026-11-18)

Contact **« Hill National Bank »** (`MessagesBanque.Contact`) : un message à chaque échéance manquée (voir `Dette.md`, « Le retour d'une échéance
manquée »). Clé `banque_retard|semaine|manqué|pénalité|à payer|jour limite` (les chiffres y sont gardés, sauvés avec les messages) ; ses
trois bulles sont écrites par le code (`MessagesBanque`), pas dans l'éditeur de dialogues.

## Les employés (2026-11-25)

`TelephoneJoueur.Contacts` : Stanley, la banque, puis **chaque employé recruté** (son `Nom`) ; renvoyé ou démissionnaire, il n'y est plus (ses anciens
messages reviennent s'il est repris). La page se refait quand la liste change ; au-delà de 6 contacts, les lignes se serrent. Message « les Hill volent »
d'un employé : clé `vol_hill|nom|jour|loyal|bêtes`, bulles par le code (`MessagesVolHill`) ; qui l'envoie : `VolDeBetes.md`, « Prévenir ».

**Règle (2026-11-29) : un PNJ qui prévient le joueur lui écrit sur le téléphone, jamais une ligne à l'écran.**

## L'appli Réputation (2026-12-04, compile, pas vue en jeu)

Benjamin : « une icône dans le téléphone avec les infos de la renommée et le respect des clans ». 5e icône de l'accueil (3e rangée, à
gauche), « Réputation » (violet, une étoile d'or). La page (`EcranTelephone.MettreAJourReputation`, refaite quand une valeur change d'un
point) : **la renommée** (« Renommée » en or, la valeur « 34 / 100 », le nom du palier en grand, le rail rempli en or avec un trait
par palier `Renommee.Seuils`, puis « Prochain palier : Quelqu'un à 40 (encore 6) », rien au dernier palier) ; **le respect des clans**
(une ligne par clan : son nom dans sa couleur, à droite son palier `Clans.NomPalier` et sa valeur « Apprécié · +25 », le rail de −100 à
+100 rempli depuis le milieu dans la couleur du clan). Rien de nouveau à sauver (renommée et respect le sont déjà). Traductions dans
`anglais.txt`.

## L'appli Carte (2026-12-02, compile, pas vue en jeu)

Benjamin : « que je voie tous les commerces d'un coup d'œil, pour y aller facilement » → une appli du téléphone (`Docs/BoucleJouable.md`).
3e icône de l'accueil, « Carte » (vert, trois plis et une épingle). **Le téléphone passe à l'HORIZONTALE au milieu de l'écran**
(Benjamin, 1er essai : « il faut que le téléphone se mette horizontal et qu'on voie la map au milieu de l'écran ») : l'écran est couché
(largeur et hauteur échangées) et agrandi ×2,6 (`AgrandiCarte`), il tourne d'un quart de tour depuis le coin jusqu'au milieu en 0,35 s
(`DureeTourner`) ; la flèche de retour le redresse, puis l'accueil. Le téléphone tenu se couche aussi (`Telephone.positionHorizontale`,
`rotationHorizontale`, sur le prefab, suivant `EcranTelephone.Horizontal`). `CarteTelephone` (`Scripts/UI`) : **TOUTE la carte au
départ** (Benjamin, deux fois : « la carte, c'est TOUT : la colline en haut à gauche, le désert ; arrête de me faire le centre-ville » ;
2e essai raté : seuls les repères ACTIFS comptaient, la colline des Fox et ses terrains sortaient du cadre) : `ZoneDuJeu` = l'union,
objets inactifs compris, des `RepereCarte` et des territoires des clans + 200 m (la photo vue du ciel validée : x −750 à 452, z −890 à
420), de la zone de l'agence des Fox (`MenuAgenceFox.ZoneCarte`, validée), de chaque terrain à vendre, chaque propriété et chaque lieu
+ 80 m (calcul commun avec la carte illustrée et la photo vue du ciel : `ZoneDuMonde.Calculer`, `Scripts/UI`) ; la console l'écrit à chaque ouverture (« carte du téléphone : toute la carte x … à …, z … à … ; N lieux (à toi, à vendre, dont
terrains) ») ; la carte de l'agence des Fox si elle couvre tout, sinon dessinée en
jeu (`CarteDessinee`, elle apparaît au fur et à mesure) ; **glisser (clic gauche maintenu) déplace, la molette zoome** autour de la souris
(jusqu'à 0,35 m par pixel ; jamais plus loin que toute la carte). **Chaque lieu : un BADGE** (3e version, Benjamin : « les icônes, on
n'arrive pas à comprendre ce que c'est ; quand on clique, on ne sait pas ce que c'est ») : un disque cerclé de blanc, de la couleur de sa
catégorie, avec le PICTOGRAMME de ce qu'il est (dessinés par code, `IconesBoucher` / `IconesCarte`, vérifiés en image avant) : cuisse
(boucher), couperet (abattoir), tête de bœuf (marché aux bêtes), sac de grain (Reed, magasin d'alimentation), marteau (quincaillerie),
fer à cheval (sellerie), seau (matériel agricole), voiture (Beckwood Trucks), clé (agence des Fox), clôture (pâturages), colonnes
(banque), maison (ton ranch), clôture aussi pour les terrains de l'agence, drapeau (clans) ; **ce qui
est À TOI a UNE couleur** (orange : ton ranch, tes terrains) et **ce qui est À VENDRE une autre** (bleu-vert : les terrains de l'agence des Fox, `TerrainAVendre` ; leur fiche dit la taille et le prix pour toi, ou « les Fox refusent ») ; **son nom dans une étiquette sombre** (Benjamin : « pas de liste à droite, les noms en haut de l'icône »),
sur un calque au-dessus de TOUS les badges, au-dessus du sien, sinon dessous, à droite, à gauche : jamais sur un badge ni sur une autre
étiquette ; sans place : cachée, elle revient en zoomant ; par importance (à toi, vendre, acheter, nourriture, banque, terrains,
matériel, clans, à vendre) ; survolé : le badge grossit et son étiquette est toujours là. Vue de loin, les badges sont un peu plus petits. John : une flèche bleue tournée là où il regarde. **Un clic sur un badge (sans
glisser) ouvre sa FICHE** en bas à gauche : le pictogramme en grand, la catégorie, le nom, ce qu'on y fait (« Achète tes bêtes selon leur
qualité. » ; à vendre : son prix pour toi), la distance, et **« Y aller »** (vert) qui pose
le REPÈRE (l'icône de la boussole comme une tâche suivie, un anneau orange sur la carte) ; « Enlever le repère » (rouge) le retire ; un
clic ailleurs sur la carte ferme la fiche ; à moins de 15 m du repère : effacé. Les lieux sont trouvés dans la scène à chaque ouverture
(`CarteTelephone.Lister`) ; chaque boutique est classée par CE QU'ELLE VEND (`Boutique.Vend` : selle, licol, longe, brosse → sellerie ;
abreuvoirs, râtelier → matériel agricole ; des véhicules → Beckwood Trucks ; `MenuBoutiqueTutoriel.VendDeLaNourriture` → Reed), plus par
son titre (audit 2026-12-02 : renommée, elle perdait son icône) : acheteurs de bêtes (boucher, abattoir : « Vendre tes bêtes »), marchands à boutique (`VendeurMenu` : marché aux
bêtes, Reed et magasin d'alimentation : « Nourriture et graines », quincaillerie, sellerie, matériel agricole, Beckwood Trucks : « Matériel
et véhicules », agence des Fox et vendeur de pâturages : « Terrains »), la banque (`Dette.NomBanque`), les clans (bureau des Fox, ranch des Reed). Sauvé : `Partie.repereCarte` / `repereCarteNom`.

### La carte au niveau de la maquette validée (2026-12-02, compile, pas vue en jeu)

Maquette : https://claude.ai/artifact/3dXkExXvEZ4Q1Vz6MxxkXb (style de sa référence « Hampshire College », couleurs un peu moins vives).
- **Le fond : la carte ILLUSTRÉE** (`CarteIllustree`, `Editor/Outils` : jamais appelée en jeu, le jeu lit l'image), dessinée UNE FOIS par « Ranch > Carte > **Dessiner la carte
  illustrée (carte ouverte)** » (`Editor/Outils/DessinCarteIllustree.cs`, 3 072 px, `Genere/Carte/CarteIllustree.png`, relié à
  `ReglagesRanch > Carte du téléphone` : `carteIllustree`, `zoneCarteIllustree`). Toute la vallée (repères et territoires + 100 m, terrains
  à vendre, propriétés, zone de l'agence ; objets cachés compris). Le sol d'après la peinture du terrain (palette douce, léger relief, PAS
  de courbes de niveau) ; les sous-bois (la densité d'arbres, floutée, assombrit) ; l'eau, les routes grises (bord plus foncé), le béton, la
  terre (classés comme la carte de l'agence : `CarteDessinee.Classer`) ; chaque bâtiment en léger relief (toit de la couleur de son
  matériau, mur de face au sud, ombre au sud-est) ; un DESSIN sur chaque arbre planté (arbres du terrain d'après le nom de leur prefab :
  feuillu, sapin, cactus ; sapins posés en objets), un par case de 8 m ; des montagnes dessinées (neige sur les plus hautes) au-dessus de
  la médiane + 60 m. Sans image : la carte de l'agence, sinon dessinée en jeu.
- **Les terrains en PARCELLES** à leur taille : `TerrainAVendre` (à vendre : bleu-vert, bords en pointillés ; achetés : orange) et tes
  propriétés (`ZoneRanch.DuJoueurToutes`, orange) ; un piquet blanc à chaque coin. Leur badge : « Terrain B · 85 × 58 m ».
- **Les panneaux des lieux** : chaque `RepereCarte`, sur un petit panneau vert à poteau (les clans : « Villa des Fox », « Domaine des
  Hill », « Ranch des Reed ») ; **Beckwood sur une banderole rouge** ; cachés s'ils gênent un badge ou une étiquette (reviennent en zoomant).
- **Nouveaux badges** : la **maison de Stanley** (catégorie Famille, au repère de sa ferme), les clans à leurs repères (drapeau).
- **Les pictogrammes centrés** dans leur rond (`Cadrage` : leur vraie forme mesurée une fois). **John : sa flèche seule** (liseré blanc).
- Couleurs des catégories : celles de la maquette (Vendre, Acheter, Nourriture, Matériel, Terrains, Banque, Famille, À toi, À vendre,
  Clans).

## Préparer (une fois)

« Outils et debug › Préparer › **Téléphone : préparer (prefab + message de Stanley)** » : crée le prefab `Objets/Telephone` et le texte du
message `Dialogues/Graphes/StanleyMessage.asset` (jamais écrasés), et les relie dans `ReglagesRanch > Téléphone` s'ils sont vides. Les
répliques sont un **prototype à réécrire** (une réplique = une bulle) : bouton « Préparer › **Téléphone : écrire le message de Stanley** »
(`FenetreDialogues.OuvrirSur`) ; Stanley n'ayant pas de fiche de personnage, le message n'apparaît dans aucune liste de la fenêtre Dialogues.

## Essayer

« Outils et debug › Tester › **Recevoir le message de Stanley** » : en Play, le message arrive tout de suite, même déjà reçu
(`TelephoneJoueur.EssaiMessageStanley`). La console dit « téléphone : message reçu de Stanley ».

## Sauvegarde

`Sauvegarde.Partie.messagesRecus` (dans l'ordre) et `messagesLus`.

## Réglages (`ReglagesRanch` > « Téléphone »)

`toucheTelephone` Tab, `prefabTelephone`, `sonMessage`, `volumeMessage` 0,5, `messageStanley` (le graphe du message).

## Pas encore

Répondre à un message, appeler, d'autres contacts et d'autres messages (une clé + un graphe suffisent : `ContactDe`, `GrapheDe`), des jauges.

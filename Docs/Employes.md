# Employés : embauche, tâches, journée de travail, chemins ; la page Salariés du PC

Dossier : `Assets/Ranch/Scripts/Employes/` (`Employe`, `TacheEmploye`, `Chemin`) + `Scripts/Ferme/EcranPC.cs`, `VueTachesPC.cs`.
Prefab : `Prefabs/Employes/Ouvrier` (`ConstructeurEmployes` ; migrations `AjoutOuvrier`, `AjoutVisageOuvrier`).
Un ouvrier est posé dans le niveau 1 et le bac à sable (près du départ du joueur) et dans la carte principale (en
ville, devant le diner). Réglages : `ReglagesRanch`, section « Employés ».
Relu le 2026-11-24 (loyauté de départ) ; 2026-11-22 (règles de loyauté revues ; PC refait : tâches en 4 étapes sur la vue iso) ; 2026-11-21 (les rôles remplacés par 2 tâches, page Salariés refaite en cartes ; clics du PC dans la scène d'essai) ; 2026-11-18 (Stanley envoie un message au 2e poulailler acheté : on peut embaucher Marcel ; voir `Telephone.md`) ; avant : 2026-10-16.

## Le nouveau recrutement (validé par Benjamin le 2026-11-18 ; première version codée le même jour, compile, pas vue en jeu)

**Décidé** :
- **N'importe quel PNJ peut être embauché**, plus seulement « Marcel ».
- **Par le système de dialogue** : une branche « Est-ce que ça vous intéresserait de travailler pour moi ? » dans la conversation.
- **La loyauté à l'embauche** (revu le 2026-11-24, Benjamin : 85 sans embauche ni Renommée « n'a pas de sens » ; « minimum 40 ») : 40 pour
  tous, + jusqu'à 20 selon son trait Loyauté (`CaracterePnj.loyaute`, 0-100), + jusqu'à 10 selon la Renommée du joueur, 60 au plus
  (`loyauteDepartBase` / `Caractere` / `Renommee` / `Max`). Sans Renommée : Earl (85) 57, Dale (50) 50, Ray (20) 44. Une offre plus basse
  acceptée la baisse encore, sous 40 s'il le faut. Elle bouge ensuite. **Arrivée à un seuil (80), elle ne descend plus** (verrouillée).
- **Règles revues le 2026-11-22 (Benjamin)** : une journée payée **ne rapporte plus** de loyauté ; à **50 ou moins**, il peut **râler** et ne pas
  travailler de la journée, même payé ; à **25 ou moins**, il peut **décider de démissionner ou non** ; une **prime tous les 2 jours** au plus.

**Codé** (`Employe`) : `Embaucher()` (loyauté = `LoyauteDepart`, la règle ci-dessus ; les bilans du dialogue partent aussi de là), `Loyaute`, `LoyauteVerrouillee`, `Rale`, `ChangerLoyaute(écart, pourquoi)`,
`DonnerPrime()` / `PeutRecevoirPrime` / `JourProchainePrime`, `Demissionner()` (→ `Renvoyer`, annonce « X a démissionné »). À chaque
changement de jour : journée pas payée −`perteLoyauteJourNonPaye` (10) ; puis, **le matin**, tirages au sort (chance nulle au-dessus du
seuil ; au seuil la chance « au seuil », puis elle monte jusqu'à la chance « à zéro » quand la loyauté descend à 0) :
`DecideDeDemissionner` (≤ `seuilDemissionPossible` 25 : `chanceDemissionAuSeuil` 10 % → `chanceDemissionAZero` 50 %), puis `DecideDeRaler`
(≤ `seuilRaleLoyaute` 50 : `chanceRaleAuSeuil` 15 % → `chanceRaleAZero` 75 %) ; il râle : `Empechement` « râle : il ne travaille pas
aujourd'hui », sa réponse « J'en ai marre. Aujourd'hui, je ne fais rien. », au PC « Râle aujourd'hui » (rouge). ≥ `seuilVerrouLoyaute` (80) :
verrouillée (les baisses sont ignorées). Prime : `primeEmploye` (20 $) → +`gainLoyautePrime` (5), au plus tous les `joursEntrePrimes` (2)
jours (le choix du dialogue est grisé avant). Réglages : `ReglagesRanch` > Employés (les anciens `seuilGreveLoyaute`,
`seuilDemissionLoyaute`, `gainLoyauteJourPaye` sont retirés). Événement
`Employe.Evenement` (journal). Un employé qui a un `DialoguePnj` parle par lui ([E]) ; sinon l'ancienne conversation codée.
**Dialogue** (catégorie « L'embauche », `DialoguesEmploye`) : Si… « On peut l'embaucher », « Il travaille pour le joueur », « Sa loyauté est
d'au moins… », « Le joueur peut lui donner une prime » ; Faire… « L'embaucher », « Lui donner une prime » (grisé sans argent, caché sans
objet). Graphe prototype `Dialogues/Graphes/CandidatEmploye.asset`.
**La barre de loyauté** (`BarreLoyaute`, 2026-11-23, Benjamin : « faut plus de feedback, on ne voit pas sa loyauté ») : sous la barre de
Renommée, « Loyauté de X  50 / 100 » (les points suivent le curseur ; + « loyal » s'il l'est ; montrée aussi AVANT l'embauche, quand le candidat
annonce son prix, à sa loyauté de départ : 2026-11-24, « il faut afficher le nombre de points », « au moment de la négociation »), rail 0-100 rempli rouge (≤ démission 25) / orange (≤ râle 50) / vert / or (verrouillée),
trois repères (Démission, Râle, **Loyal** — « Verrou » renommé le 2026-11-23, « faut marquer loyal » : à partir de 80 elle ne baisse
plus ; aussi « · loyal » au PC —, d'après les réglages), l'écart (« −15 », « +5 ») au-dessus du curseur qui glisse. Montrée quand sa
loyauté change (`ChangerLoyaute` : prime, journée pas payée, essai), à l'embauche (sa loyauté de départ ; après une négociation acceptée, la
baisse depuis `LoyauteDepart`) et quand le joueur parle à un employé ; montrée par une conversation, elle reste tant que celle-ci est ouverte, **tout en haut de l'écran** sur un fond sombre (Renommée à gauche,
loyauté à droite ; seule : au milieu ; `BarreRenommee.HautDialogue`, `EcartDialogue`) : avant, elle tombait sur le visage du PNJ.
**Le salaire à l'embauche et la négociation** (2026-11-23, Benjamin, validé : salaire par jour, paliers, choix fixes, refus pour 1 journée) :
le salaire que le PNJ demande (`Employe.SalaireDemande`, mot `@SalaireDemande`) dépend de la **Renommée du joueur** (`RenommeeDuJoueur`, 0 à
100, toute la ville ; 2026-11-23 : « ce n'est pas le statut social ça ? » — d'abord branché sur le respect d'un clan, corrigé) en **trois
paliers** (ReglagesRanch > Employés) : sous `renommeePalierBas` (30) +`majorationStatutBas` (30 %) ; de 30 à `renommeePalierHaut` (70) le
salaire des réglages ; 70 et plus
−`remiseStatutHaut` (20 %). **Négociation** : « D'accord. » (`embaucher_au_prix`), « Et pour @SalaireMoins10 ? » / « Et pour @SalaireMoins25 ? » (le
MONTANT, pas le pourcentage : 2026-11-23, « affiche plutôt le prix » ; `SalairePropose`, −10 % / −25 % arrondis ; `proposer_moins_10` /
`_25` → `Employe.Proposer`) : **une chance d'accepter** (2026-11-23, Benjamin : « il n'y a aucune négo vu qu'à chaque fois il dit non »,
choix validé « une chance d'accepter ») selon le palier de Renommée, pour −10 % / −25 % (`chanceNegociationBas` 50 % / 15 %, `Moyen` 80 % /
45 %, `Haut` 95 % / 75 %), × (0,8 + 0,4 × trait Loyauté / 100) (`ChanceDAccepter`). **Accepté** : il est embauché à ce salaire
(`salaireConclu`, celui payé chaque jour au PC) **et sa loyauté de départ baisse** (`perteLoyauteNegociationBas` 15 / 30, `Moyen` 8 / 20,
`Haut` 3 / 8 ; verrouillée seulement si elle reste ≥ 80) ; **mots à poser dans les choix** (feedback, 2026-11-23, « on ne sait pas » ;
choix validé : dans le texte des choix, posés par Benjamin) : `@ChanceMoins10` / `@ChanceMoins25` (« 50 % ») et `@PerteMoins10` /
`@PerteMoins25` (« −15 ») ; et le **bilan** de chaque choix (« on ne sait pas les conséquences : il faut que le joueur comprenne ce qu'il
gagne et ce qu'il perd ») : `@BilanPrix` (« 65 $/jour · loyauté 50 ») et `@BilanMoins10` / `@BilanMoins25` (« loyauté 50 → 35 » en
rouge · « 50 % de chances » ; l'économie retirée : « trop de mots ») — posés à sa demande dans CandidatEmploye : « D'accord. (@BilanPrix) »,
« @SalaireMoins10 ? (@BilanMoins10) », « @SalaireMoins25 ? (@BilanMoins25) » ; sinon il refuse et **on ne peut plus lui demander de
travailler pendant `joursApresRefusEmbauche` (1) jour** (`RefuseAujourdhui` ; `peut_embaucher` faux, choix caché). Conditions `offre_acceptee`,
`a_refuse_aujourdhui`. **La barre de Renommée** s'affiche quand il annonce son prix (2026-11-23, « affiche le statut social du joueur au
moment de la négo ») : action `montrer_statut_social` (nom gardé ; `BarreRenommee.MontrerPendantUnDialogue`, elle reste tant que la
conversation est ouverte : « laisse l'UI renommée au moment de la négo »), glissée avant la réplique du prix (`BarreAvantLePrix` pour un graphe déjà fait). Montrée avec `pendantUnDialogue` : sinon elle restait
invisible, l'interface du joueur étant cachée pendant une conversation (`InterfaceJeu.Masquer` de `MenuDialogue`) ; la console note le statut
et le prix demandé. Ajoutée au graphe des candidats par `AjouterNegociation` SEULEMENT quand ce dialogue est créé (depuis le 2026-11-23,
Benjamin : « j'avais changé les dialogues, garde-les » : « TOUT LANCER » ne retouche plus jamais un dialogue qui existe) ; le
journal `Logs/Tests/recrutement.txt` note la demande, l'offre, la marge et la réponse. (Au passage : les conditions « visible » des choix
cherchent maintenant les fonctions de dialogue dans toutes les classes, pas seulement PontYarn.)
**Essai** : « Tester › TOUT LANCER : le recrutement » (`Assets/Ranch/Scenes/Essais/Recrutement.unity`, `SceneEssaiRecrutement.cs`) : John,
la maison et son PC, un petit poulailler (œufs ajoutés toutes les 45 s, 2 paniers, un seau et un sac de graines de 10 kg dans son coffre — le seau et le sac depuis le 2026-11-22, branchés par « TOUT LANCER » sur une
scène déjà faite), 500 $, trois candidats (prefab
Ouvrier) : **Earl 85, Dale 50, Ray 20**. Panneau `EssaiRecrutement` : en Play, dans l'inspecteur, la loyauté de chacun (barre, verrou,
grève), payé du jour, ce qu'il fait, boutons Payer / Prime / −10 / +10 / Embaucher, jour suivant, 8 h, +500 $. Journal
`Logs/Tests/recrutement.txt`.
**Les pâturages de l'essai** (2026-11-24, Benjamin : « ajouter tous les pâturages actuels », pour essayer l'automatisation ; pas vu en jeu) :
`PaturagesEssaiRecrutement.cs`, ajoutés une fois par « TOUT LANCER » (copie de la scène dans `Sauvegardes/Scenes-essai/`) : TerrainNiveau1 à 4
autour d'une cour, 3 vaches dans chacun, une grange (remise de 100 de foin chaque minute par l'essai), 3 brouettes **dans la grange**, l'écurie avec un cheval par box, un seau dans le coffre de
chaque pâturage et de chaque box (coffre sur la façade, 2026-11-25) ; « Ton terrain » passe à 92 × 62 m et la vue du PC recule plus loin (cette scène seulement). Le journal note chaque
changement d'activité des employés et, toutes les 30 s, l'eau, le foin et les œufs. À la grange, **un seul employé charge à la fois**
(`chargeA`) : l'autre attend son tour, sinon deux brouettes se garaient l'une dans l'autre.
**Son terrain** (2026-11-18, Benjamin : « dans le dialogue, le joueur lui dit à quel terrain aller ») : Faire… « Lui dire sur quel
terrain travailler » (`choisir_terrain`, commande Yarn qui attend) : les terrains du joueur (`ZoneRanch`, un par nom) s'affichent comme
choix de réponse sous la dernière réplique du PNJ (`PresentateurDialogueRanch.DerniereReplique`) ; un seul terrain : choisi d'office.
`Employe.Affecter(zone)`, `Terrain` : il attend ses ordres devant la maison (le PC) de ce terrain ; un terrain sans maison : en son
milieu. Le dialogue des candidats reçoit ces cartes sans perdre ses textes (`AjouterChoixDuTerrain`, une fois) : après « L'embaucher »,
« Sur quel terrain je travaille ? » + le choix ; embauché, « Va travailler sur un autre terrain. ».
Pendant une conversation avec lui (`DialoguePnj.Parle`), il ne part pas : sa journée attend (`Vivre`) et sa marche s'arrête
(`MarcherDroit`) jusqu'à la fin (2026-11-18 : embauché, il s'en allait pendant le choix du terrain).
**La scène d'essai a la même maison et le même PC que le jeu** (Benjamin : « le PC doit être le même qu'en jeu ») : prefab
MaisonDepart, propriété « Ton terrain » (24 × 20 m, 92 × 62 m avec les pâturages), panneau du stock du PC ; plus un 2e terrain sans maison, « Terrain du nord ».
2026-11-21 : la scène n'avait ni EventSystem ni GraphicRaycaster (aucun clic dans le PC, onglet Salariés inaccessible) : ajoutés par
`BrancherClicsInterface`, à la construction et à chaque « TOUT LANCER : le recrutement » (scène déjà faite : sauvée avec).
**Les candidats sont de vrais PNJ** (2026-11-23, Benjamin : « arrête de tester avec des mesh, prends un PNJ au hasard ») : `HabillerCandidats`
(à la construction et à chaque « TOUT LANCER », scène sauvegardée) met sur chacun le corps des PNJ (`PnjModulaire` « Apparence », sans fiche :
**apparence tirée au hasard à chaque Play**) et cache les rendus de la capsule Ouvrier (collider, `Employe`, dialogue gardés). Un employé
habillé **marche par `CorpsPnj`** (`Employe.Corps` : `Marcher` / `MarcherDroit` → `SuivreChemin`, `Regarder` → `FaireFace`) ; sans
apparence, il glisse comme avant. Pas encore : les objets tenus restent à la main de l'ancienne capsule (pas l'os de la main du PNJ), et
la photo du PC est celle de l'Ouvrier.
**Pas encore** : les vrais habitants (CerveauPnj) embauchables (l'essai part du prefab Ouvrier, habillé) ; d'autres façons d'entretenir la
loyauté.

## Cycle de vie

- **Pas embauché** : [E] « Parler à Marcel » → dialogue (`MenuDialogue`) « T'embaucher » (gratuit) → `Recrute`.
- **Embauché** : tout se règle au PC, onglet Salariés : ses tâches, paie, renvoi. Parlé en
  jeu, il répond à « Pourquoi tu ne travailles pas ? » (`Raison`).
- **Paie** : `salaireEmploye` par jour, payé au PC (`Payer()` → `Argent.Depenser`, `jourPaye = Temps.Jour`). Pas payé
  du jour : il ne travaille pas. L'embauche ne coûte rien.
- **Horaires** : de `heureDebutTravail` à `heureFinTravail` (`EnService`).
- `Empechement` (pas payé, râle aujourd'hui, hors service, aucune tâche, aucune tâche complète) / `RaisonDEmpechement()` (sa réponse).
- Empêché ou sans rien à faire : il attend devant la maison (`PointAttente` : devant le PosteDeGestion, en rang, tourné
  vers la porte).
- **Renvoyer()** : sa brouette reste où elle est et n'est plus à lui ; seau, panier et sac retournent dans un rangement (sinon
  posés à ses pieds) ; ses tâches sont effacées.

## Tâches (`TacheEmploye`, 2026-11-21/22 ; remplace les rôles Soigneur / Ramasseur)

« Un employé peut s'occuper de deux choses maximum ; il doit pouvoir utiliser les objets en question et un endroit pour les récupérer. »
- Au plus `ReglagesRanch.tachesMaxEmploye` (2) tâches, de types mélangés (`TypeTache` : Eau, Foin, Graines, Oeufs — ajouter à la fin).
- **Les box à cheval sont des zones** (2026-11-24, Benjamin : « ajoute les chevaux » ; pas vu en jeu) : comme un pâturage, l'employé y remplit
  le bac d'eau et la mangeoire à foin (`TacheEmploye.EstZone`, `ZonesPossibles` : les box des propriétés du joueur seulement). Il passe par la
  porte du box (`PorteBox`) comme par une barrière : `IPassage` (Ouvrir / Fermer) ; quelqu'un dans l'embrasure, elle se ferme dès que c'est libre.
- **Déplacement** (2026-11-25, Benjamin : « ils montent sur les objets » ; pas vu en jeu) : l'employé suit son chemin de près (`CorpsPnj.Precis`),
  autour des objets et des grandes bêtes (`Chemin.BetesGenent`, pas les poules) ; une bête devant lui : il attend 1 s et cherche un autre chemin (8 fois,
  puis il passe). `PlaceDevant` ne choisit plus une place occupée (bac, mur). Dans un **box**, la brouette reste dans l'allée et il entre à pied avec
  une brassée de foin (`ViderAuBox`). Corrigé : il s'arrêtait 10 s après chaque livraison réussie (`rienCharge` lu trop tard).
- Une tâche se règle en **4 étapes, dans cet ordre** (maquette validée « PC du ranch », 2026-11-22) : 1. la **zone** qu'il entretient
  (`Zone` : poulailler, pâturage) ; 2. le **rangement** où il prend ses objets (`Prise` : armoire, coffre ; pour le foin, une brouette) ;
  3. ce qu'il **remplit** (`Lieu` : abreuvoir non relié à la source, râtelier, mangeoire de la zone, ou les œufs = le poulailler) — le
  **travail en découle** (`TypeDe`) ; 4. les **provisions** (`Provision` : une source pour l'eau, une grange pour le foin ; les graines
  sont les sacs du rangement) — **pour une tâche qui produit, l'étape 4 est « où il range »** (2026-11-22, Benjamin : « quand une action doit
  stocker quelque chose, le joueur doit pouvoir choisir ») : les œufs, « Range les œufs dans » (`Depot`, un coffre ou une armoire ; `AvecDepot`,
  `Etape4`). `EtapeSuivante`, `Complete` (le rangement doit convenir : `PriseConvient`).
  Une autre zone efface ce qu'il remplit et la provision ; un autre travail efface la provision et un rangement qui ne convient plus.
- `Employe` : `Taches`, `AjouterTache`, `RetirerTache`, `ReglerZone`, `ReglerPrise`, `ReglerLieu`, `ReglerProvision`,
  `QuiSOccupeDe(lieu)`, `AQuiEst(brouette)` ; le trajet d'une tâche : `TacheEmploye.Trajet()` (rangement → provision → ce qu'il remplit →
  retour), ses gestes : `Gestes(type)`.
- **Sa boucle** : parmi ses tâches complètes, la plus urgente qu'il peut faire (`TacheLaPlusUrgente`) : niveau / seuil
  (`seuilAbreuvoirEmploye` 0,6, `seuilRatelierEmploye` 0,5, `seuilMangeoireEmploye` 0,4) ; œufs : plus il y a d'œufs par nid, plus
  c'est urgent (1 → 0,2). Avant une autre tâche il range ce qu'il tient s'il n'en a plus besoin (panier ; seau avant les œufs).
  - **Eau** : seau pris dans le rangement de la tâche, rempli à SA source par le mini-jeu, versé par le mini-jeu `Versement` (ou
    directement), `SignalerEau`. Geste d'eau (`GesteEau`) : `PlaceDuGeste`, attendre `Libre`, `PoseDepart`, `Utiliser`, 40 s au plus.
  - **Foin** : la brouette de la tâche, là où elle est ; chargée à la fourche à SA grange (sinon la plus proche), vidée dans le
    râtelier, ramenée. Rien pu charger : 10 s d'attente.
  - **Graines** : sac pris dans le rangement de la tâche, versé à `grainesParSecondeEmploye` ; un sac vide disparaît.
  - **Œufs** : panier pas plein pris dans le rangement de la tâche, nid par nid (`secondesParOeufEmploye` par œuf) ; **plein, il va le
    ranger dans le rangement choisi (`Depot`), reprend un panier vide et continue** tant qu'il reste des œufs ; plus d'œufs (ou fin de
    journée, ou une autre tâche plus urgente) : il range le panier commencé et passe à la suite.
  - Fin de journée (ou plus de tâche de l'eau) : son seau va dans le rangement de la tâche de l'eau ou l'armoire la plus proche.
- Rien à faire : `Activite` dit pourquoi (« il manque un seau dans l'armoire », « attend : tout est fait »…).
- Le simulateur (`Editor/Simulateur`) garde ses rôles (`stocksMaxSoigneur`, `poulaillersMaxRamasseur`).
## Se déplacer

- `Rejoindre(but, zoneBut, arreter)` : sort de l'enclos où il est par sa barrière (`Traverser` : l'ouvre si elle est
  fermée, passe tout droit, la referme derrière lui), entre dans l'enclos du but par la sienne, puis `Marcher`.
- `Marcher` : `Chemin.Trouver` ; bloqué en route par un obstacle nouveau, il recalcule (3 essais) ; sans chemin, il va
  tout droit. Vitesse `vitesseEmploye` ; rayon 0,35 m (0,55 avec la brouette).
- Il n'a pas de corps physique : il glisse (position directe), traverse les bêtes et le joueur, mais contourne murs et
  clôtures et passe par les barrières.
- **Chemin** (classe statique) : tout droit si un CapsuleCast passe ; sinon A* sur une grille de 0,5 m (15 m de marge
  autour du départ et du but ; 250 000 cases et 40 000 explorations au plus), diagonales sans couper les coins, puis
  lissage. Obstacle = collider solide entre 0,3 et 1,8 m de haut, sauf le sol (Terrain), les CharacterController, les
  rigidbody non cinématiques, les animaux, le joueur, les employés et ce qu'on lui dit d'ignorer (lui, sa brouette).
  But dans un obstacle (contre un bac) : il s'arrête à la case libre la plus proche (1,2 m au plus) et finit tout droit.

## Statiques utiles

`Employe.Tous`, `ZoneDe(position)` (le poulailler, sinon le pâturage qui la contient), `Coins(zone)`,
`NomDeZone(zone, dans)`, `NomDeStock(stock, avecZone)`, `StocksDe(zone)`, `AQuiEst(brouette)`. Par employé : `Activite`
(ce qu'il fait, affiché au PC), `Raison`, `Seau`, `Brouette`, `Panier`, `Taches`, `Loyaute`, `Visage` (photo de sa tête, prise par la migration `AjoutVisageOuvrier`).

## Le PC : onglet Salariés et `VueTachesPC` (2026-11-22, maquette validée « PC du ranch » ; codé, pas encore vu en jeu)

- **Onglet Salariés** (`EcranPC`, voir `Ferme.md`) : « À payer aujourd'hui » + « Tout payer » ; une carte par salarié : avatar (photo ou
  initiale), salaire, état (Au travail en vert ; Attend sa paie / une tâche, Hors service en orange ; Ne veut plus travailler en rouge),
  loyauté (jauge, « verrouillée »), tâches (n/2 et une puce par emplacement : le travail, « À compléter », « Libre »), puis **« Renvoyer »** (rouge, à gauche ; un clic le
  remplace par « Oui, le renvoyer » / « Annuler » ; 2026-11-22, Benjamin : il n'a rien à faire dans le panneau des tâches), « Payer », « Gérer ».
- **« Gérer »** → la vue iso du ranch et, à droite, le panneau `VueTachesPC` : le salarié, « Tâche 1 / Tâche 2 » (✓ si prête), le travail
  (« Remplir la mangeoire · avec : Sac de graines »), les **4 étapes** (rond numéroté, ✓ vert quand c'est choisi, doré quand c'est
  ouvert, « À choisir » en orange), la liste de l'étape ouverte juste dessous (le choix fait en vert avec ✓ ; un rangement dit ce
  qu'il contient, une brouette ou un endroit dit quel autre salarié l'a), le **trajet** en liste, « Tâche prête » / « Tâche incomplète »,
  « Retirer cette tâche ». Une étape faite : ✓ dans son rond (en Source Sans 3 : Merriweather n'a pas ce caractère). Une tâche se crée au premier choix de zone.
- **Sur la vue** (dessinée dans l'interface : `TraceurUI` pour les traits, pastilles en pool) : ce qu'on peut choisir à l'étape ouverte,
  entouré de **pointillés blancs qui tournent** et nommé dans une pastille au bord doré (sous la souris : trait doré) ; ce qui est choisi en
  vert ; le **trajet** : les arrêts **numérotés** et le geste de chacun (« 1. Prend un sac · y range ») — ses pointillés entre les
  arrêts ont été retirés le 2026-11-22 à la demande de Benjamin ; une **icône de stock** sur chaque enclos
  qui a un rangement dedans. Les pastilles ne se chevauchent pas (déplacée : un trait la relie) et se cliquent aussi. Un clic dans la vue
  choisit (d'abord l'objet visé, sinon l'enclos sous la souris), puis l'étape suivante s'ouvre.
- **Qui s'occupe de quoi** (2026-11-23, Benjamin : « quand un personnage s'occupe d'une mangeoire, abreuvoir ou autre, mets-le en
  feedback », dans le PC) : `VisagesPC`, sur la vue iso (Gérer, Poser, Réorganiser), sous les panneaux : au-dessus de chaque chose qu'un
  salarié remplit, son visage (photo ou initiale), côte à côte s'ils sont plusieurs ; celui qui est **en train** de la remplir
  (`Employe.EnTrainDe`, posé pendant la tâche en cours) : anneau vert qui bat doucement.
- **La caméra** : à l'ouverture de « Gérer » et pour l'étape 1, **tout le terrain** (la propriété du PC et les enclos posés dessus :
  `CadrerToutLeTerrain`, 2026-11-22 : « faut qu'on voie tout le terrain à l'ouverture ») ; aux étapes suivantes elle cadre **la zone choisie, de près**
  (2026-11-22 : « une bonne vue dessus », puis « un plan plus proche » : marge 0,8, distance au plus près 3,5 m) et **en face** (« que la caméra soit en face du pâturage » : `LacetFace`, du côté de sa barrière,
  dans l'axe de l'enclos ; elle tourne en douceur, `PosteDeGestion.CadrerSur(…, lacetCible)` ; la vue d'ensemble reprend `LacetDeBase`) ; ce qui est choisi ou proposé n'élargit le cadre que s'il est à moins de 6 m de la zone
  (`PresDe`) : un rangement de la maison reste dans la liste, coupé au bord de la vue (`RectMask2D` sur le calque). `Cadrer` à chaque
  changement d'étape, de tâche ou de zone. Le cadrage tient compte
  du panneau de droite (`PosteDeGestion.CadrerSur(…, partCachee)`) : ce qu'on cadre est au milieu de la partie visible.
## Pas encore fait

**Sauvegarde** (2026-11-25, `EmployeSauvegarde.cs`) : embauche, salaire conclu, loyauté (et verrou), paie du jour, prime, râle, refus, terrain, tâches, position.
Les lieux d'une tâche sont retrouvés par genre et position (`LieuSauve`) ; un lieu qui n'est plus là : la tâche reste, à finir au PC (avertissement
en console). Ce qu'il porte est sauvé dans le rangement où il l'a pris (case libre), sinon à ses pieds. Repris une image après le reste (`Sauvegarde.RestaurerEmployes`).
Essai : « TOUT LANCER : le recrutement », bouton « Sauver les employés, relancer la scène et les reprendre » (le journal compare avant et après). Pas d'animation de marche.

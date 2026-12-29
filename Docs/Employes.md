# Employés : embauche, tâches, journée de travail, chemins ; la page Salariés du PC

Dossier : `Assets/Ranch/Scripts/Employes/` (`Employe`, `TacheEmploye`, `Chemin`) + `Scripts/Ferme/EcranPC.cs`, `VueTachesPC.cs`.
Prefab : `Prefabs/Employes/Ouvrier` (`ConstructeurEmployes` ; migrations `AjoutOuvrier`, `AjoutVisageOuvrier`).
Un ouvrier est posé dans le niveau 1 et le bac à sable (près du départ du joueur) et dans la carte principale (en
ville, devant le diner). Réglages : `ReglagesRanch`, section « Employés ».
Relu le 2026-12-29 (une tâche = une seule personne) ; 2026-12-28 (partir en livraison, mourir ; loger et nourrir ses gens) ; 2026-12-10 (panier qui disparaissait des mains du joueur : l'employé oublie au chargement ce qu'il portait, `VerifierPanier` ; Chemin : sans allocations, hommes de main pas obstacles ; son poste n'est plus dans la porte de la cabane ; salaire de base 25 $ au lieu de 50) ; 2026-12-07 (une journée pas payée ne coûte plus de loyauté) ; 2026-12-04 (il remet un objet là où il l'a pris ; une barrière qu'il ouvre ne laisse pas sortir les bêtes et se referme seule) ; 2026-12-03 (il reste sur son terrain ; journal des activités ; râler seulement SOUS 50 ; le travail qu'un salarié a prévu est à lui : le joueur ne peut pas le faire) ; 2026-12-02 (audit : leur contact dans le téléphone est déclaré par `ContactsEmployes`, voir `Telephone.md`) ; 2026-11-27 (emmené en voiture à son terrain ; une tâche = une zone + 2 choses à remplir + les œufs en plus ; viser plus facilement au PC) ; 2026-11-24 (loyauté de départ) ; 2026-11-22 (règles de loyauté revues ; PC refait : tâches en 4 étapes sur la vue iso) ; 2026-11-21 (les rôles remplacés par 2 tâches, page Salariés refaite en cartes ; clics du PC dans la scène d'essai) ; 2026-11-18 (Stanley envoie un message au 2e poulailler acheté : on peut embaucher Marcel ; voir `Telephone.md`) ; avant : 2026-10-16.

**Essai du ranch dans la forêt (2026-12-29, `RanchForet.md`)** : là, un homme mange au lieu d'être payé, et on l'envoie couper ou construire au PC (`EmployeForet`). Ailleurs, rien ne change.

**Essai « Le ranch qui grandit » (2026-12-29, `RanchQuiGrandit.md`)** : on recrute en ville, s'il reste un lit ; un homme se paie ET mange chaque jour. Les hommes du voisin (`DuVoisin`, `EmployeVoisin`) ne se recrutent pas et ne se paient pas.

## En livraison (2026-12-28, codé, pas vu en jeu)

Un salarié peut partir en livraison (page « Livraison » du PC, `LivraisonProtegee.md`). `EmployeLivraison.cs` : `PartirEnLivraison` (il rend ses affaires,
son corps du ranch se cache), `RentrerDeLivraison`, `Mourir` : perdu pour de bon, sauvé (`EmployeSauve.mort`), ses tâches sont libres. « C'est prêt » : il lâche tout
et il est tout de suite dans la voiture (2026-12-29) ; au retour il reprend ses tâches, sauf celles données à un autre entre-temps.

**Une tâche = une seule personne** (Benjamin, 2026-12-29 : « c'est pas possible que 2 employés peuvent prendre la même tâche » ; codé, pas vu en jeu).
- Un salarié présent l'a déjà : grisée au PC, avec son nom (`Employe.Cocher`, `PrisParUnAutre`). Deux tâches doublées dans une ancienne partie le restent.
- Il est en livraison : elle se donne à un autre, qui la garde (`LaisserSaTache`).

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
changement de jour : **une journée pas payée ne coûte plus de loyauté** (2026-12-07, Benjamin : « je trouve pas ça utile » ; `perteLoyauteJourNonPaye` retiré) ; **le matin**, tirages au sort (chance nulle au-dessus du
seuil ; au seuil la chance « au seuil », puis elle monte jusqu'à la chance « à zéro » quand la loyauté descend à 0) :
`DecideDeDemissionner` (≤ `seuilDemissionPossible` 25 : `chanceDemissionAuSeuil` 10 % → `chanceDemissionAZero` 50 %), puis `DecideDeRaler`
(**sous** `seuilRaleLoyaute` 50, plus « 50 ou moins » depuis le 2026-12-03 — Benjamin : « pas du tout agréable », un salarié embauché à 50 et bien payé râlait par hasard ; `chanceRaleAuSeuil` 15 % → `chanceRaleAZero` 75 % ; remonté à 50 dans la journée, par une prime, il reprend le travail) ; il râle : `Empechement` « râle : il ne travaille pas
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
loyauté change (`ChangerLoyaute` : prime, essai), à l'embauche (sa loyauté de départ ; après une négociation acceptée, la
baisse depuis `LoyauteDepart`) et quand le joueur parle à un employé ; montrée par une conversation, elle reste tant que celle-ci est ouverte, **tout en haut de l'écran** sur un fond sombre (Renommée à gauche,
loyauté à droite ; seule : au milieu ; `BarreRenommee.HautDialogue`, `EcartDialogue`) : avant, elle tombait sur le visage du PNJ.
**Le salaire à l'embauche et la négociation** (2026-11-23, Benjamin, validé : salaire par jour, paliers, choix fixes, refus pour 1 journée) :
le salaire que le PNJ demande (`Employe.SalaireDemande`, mot `@SalaireDemande`) dépend de la **Renommée du joueur** (`RenommeeDuJoueur`, 0 à
100, toute la ville ; 2026-11-23 : « ce n'est pas le statut social ça ? » — d'abord branché sur le respect d'un clan, corrigé) en **trois
paliers** (ReglagesRanch > Employés) : sous `renommeePalierBas` (30) +`majorationStatutBas` (0 depuis le 2026-12-10, Benjamin : « enlève le +30 % du début » ; avant 30 %) ; de 30 à `renommeePalierHaut` (70) le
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
choix de réponse sous la dernière réplique du PNJ (`PresentateurDialogueRanch.DerniereReplique`) ; **même un seul terrain s'affiche**
(2026-11-27 : « on ne voit aucun terrain du joueur au moment du recrutement » : il était choisi d'office, sans rien montrer) ; aucun :
son terrain par défaut (`ZoneRanch.DuJoueur`), avec un avertissement en console. La réplique « Sur quel terrain je travaille ? » est
en « Choix tout de suite » (`TerrainsToutDeSuite`, une fois) : les terrains apparaissent avec elle, sans cliquer d'abord sur « … ».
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
**Les habitants embauchables** (2026-11-26, Benjamin : « on peut recruter n'importe quel PNJ » ; « quand on le recrute, il ne fait plus ce
qu'il faisait avant ») : `RecrutementPnj` (posé tout seul dans toute scène qui a un joueur) fait de chaque habitant (`CerveauPnj`, ou qui
flâne : `FlanerPnj`, le promeneur, 2026-11-27) **sans dialogue à lui** (pas de métier : ni commerçant, ni boutique ; un `VendeurMenu` sans
menu de vente ne compte pas : `ABoutique`) un candidat, au Play, rien dans la scène : `DialoguePnj` sur le dialogue
`ReglagesRanch.dialogueRecrutement` (CandidatEmploye, rempli tout seul), une capsule s'il n'a aucun collider, un `Employe` (`Preparer` : son
nom de fiche, les réglages ; sa main = la main droite de son corps). Embauché : son cerveau est coupé (`VieDHabitant`) et il travaille comme les
autres ; renvoyé ou démissionnaire, sa vie reprend. Un employé sans dialogue (l'ancien Marcel de la carte) passe aussi par ce dialogue. **Jamais un homme des Hill** (2026-11-26,
Benjamin : « évidemment ») : la fiche du personnage (`ProfilPnj.clan`, « pour qui il travaille », Aucun par défaut) dit son clan ; Hill = pas
candidat (et `peut_embaucher` faux), les hommes de main du vol aussi. **Les autres clans** (Reed, Fox) : recrutables pour l'instant ; ce qui
changerait en recrutant quelqu'un d'un clan est **à décider avec Benjamin**. Un PNJ
qui a déjà son dialogue (métier) n'est pas recrutable pour l'instant (il faudrait la branche dans SON dialogue). Essai : « TOUT LANCER : le
recrutement » ajoute un habitant, Hank. Sauvegarde : comme les autres employés (retrouvé par chemin et nom, cerveau recoupé).
**Pas encore** : d'autres façons d'entretenir la
loyauté.

## Cycle de vie

- **Pas embauché** : [E] « Parler à Marcel » → dialogue (`MenuDialogue`) « T'embaucher » (gratuit) → `Recrute`.
- **Embauché** : tout se règle au PC, onglet Salariés : ses tâches, paie, renvoi. Parlé en
  jeu, il répond à « Pourquoi tu ne travailles pas ? » (`Raison`).
- **Paie** : `salaireEmploye` par jour (**25 $** depuis le 2026-12-08, avant 50 : Benjamin, « hyper cher au début, on perd beaucoup de
  sous » ; repère : au début, renommée sous 30, il demande 33 $ et une mission 1★ de 36 $ paie sa journée ; calcul dans le tableau
  Google « equilibrage_ranch », onglet **Salariés** ; un salarié déjà embauché garde le salaire conclu), payé au PC (`Payer()` → `Argent.Depenser`, `jourPaye = Temps.Jour`). Pas payé
  du jour : il ne travaille pas. L'embauche ne coûte rien.
- **Horaires** : de `heureDebutTravail` à `heureFinTravail` (`EnService`).
- `Empechement` (pas payé, râle aujourd'hui, hors service, aucune tâche, aucune tâche complète) / `RaisonDEmpechement()` (sa réponse).
- Empêché ou sans rien à faire : il attend devant la maison (`PointAttente` : devant le PosteDeGestion, en rang, tourné
  vers la porte).
- **Renvoyer()** : sa brouette reste où elle est et n'est plus à lui ; seau, panier et sac retournent dans un rangement (sinon
  posés à ses pieds) ; ses tâches sont effacées.

## Emmené en voiture à son terrain (`EmployePassager.cs`, 2026-11-27 ; codé, pas encore vu en jeu)

« On peut proposer à l'employé de l'emmener au terrain ; une fois au terrain, le PNJ descend de la voiture et va à son poste. »
- **Dialogue** (ajouté au dialogue des candidats par `AjouterEmmener`, une fois, à sa demande) : après « Sur quel terrain je travaille ? »
  et le choix du terrain, « Vous m'y emmenez, ou j'y vais à pied ? » → « Monte, je t'emmène. » (Faire… `emmener_au_terrain`, gris si
  `peut_etre_emmene` est faux) ou « Vas-y à pied. » ; les deux reprennent la suite d'avant.
- **La voiture** (`VoiturePourEmmener`) : celle où est le joueur, sinon la plus proche de lui à moins de `distanceVoiturePourEmmener`
  (30 m), avec une place passager (`PassagerVehicule.APlacePassager` : un volant, pas le quad), pas conduite par un PNJ.
- **Le trajet** (`Voyager`, au début de `Vivre`) : il marche jusqu'à la portière passager (il suit la voiture si elle bouge ; au bout de
  `patienceMonter`, 60 s, il y va à pied), monte (`PassagerVehicule.Monter` : portière, pose assise, il suit la carrosserie), attend.
  **Il descend quand la voiture est arrêtée** (moins de `vitesseArretee` 0,6 m/s depuis `dureeArret` 1 s) **à moins de
  `distanceTerrainPourDescendre` (25 m) du bord de son terrain**, puis sa journée reprend : son poste devant la maison du terrain, ou son travail.
- **Validé en jeu le 2026-11-27** (« ça fonctionne »). **À régler plus tard** (Benjamin, 2026-11-27) :
  1. le PNJ est **mal placé dans la voiture** (assise côté passager : `PassagerVehicule.Assise`, bassin depuis le volant en miroir) ;
  2. il **ne fait que regarder le joueur** au lieu de regarder devant lui ou ce qui l'entoure (le regard des PNJ pendant le trajet).
- **Son poste** (`PointAttente`) : devant la maison du PC de son terrain, mesuré depuis la maison (`MaisonDe` : le plus petit parent
  du PC qui est `Deplacable`, sinon celui qui contient sa `PorteMaison`). **2026-12-08** (Benjamin : « dans la cabane, les employés me
  bloquent, je ne peux plus sortir ») : la petite maison n'a pas de `PorteMaison`, le point se mesurait depuis le PC et tombait dans
  l'ouverture de la porte ; maintenant devant la façade (+Z), à gauche de la porte (x = centre − 2,2 − rang × 1,2 m), à 0,8 m de
  l'emprise : le passage reste libre. **2026-12-29** (« ils bloquent l'entrée ») : pareil pour une maison sans `Deplacable`, reconnue à son lit ou son armoire
  et mesurée sur ses maillages (à revoir en jeu). Corrigé le 2026-11-27 (« il s'en va ») : c'était `transform.root`, juste seulement quand la
  maison est à la racine de la scène ; dans la carte, le point tombait ailleurs. À la descente, `Logs/Tests/emmener.txt` écrit le
  terrain, le PC, le point visé et sa distance.
- Renvoyé en voiture : il descend tout de suite. **Sauvegarde** : assis en voiture, il est sauvé debout à côté de la portière passager
  (au chargement, il y va à pied ; le trajet en voiture n'est pas repris).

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
- **Une tâche = une zone + jusqu'à 2 choses à remplir + les œufs en plus** (2026-11-27, Benjamin : « l'employé peut faire 2 choses en
  1 tâche, remplir la mangeoire et l'abreuvoir, mais il peut AUSSI ramasser les œufs » ; maquette validée « Tâches des employés »).
  Chaque chose cochée est un **travail** (`TacheEmploye`, son `Groupe` = sa tâche du PC ; `Ramasse` : les œufs, hors des 2). La zone
  d'une tâche est dans `Employe.zonesTaches` (elle existe avant qu'on coche). Ordre au PC : 1. la **zone** (`ReglerZone(groupe, zone)` ;
  une autre zone efface ses travaux) ; 2. **ce qu'il fait**, coché (`Cocher(groupe, lieu)` : abreuvoir non relié à la source, râtelier,
  mangeoire de la zone, ou les œufs = le poulailler ; le travail en découle, `TypeDe` ; recocher décoche ; `PeutPrendre` : 2 à remplir,
  les œufs une fois) ; puis pour chaque travail : 3. le **rangement** où il prend ses objets (`Prise` : armoire, coffre ; pour le foin,
  une brouette) ; 4. la **provision** (`Provision` : une source pour l'eau, une grange pour le foin ; les graines : rien) — pour les œufs,
  **« Range les paniers pleins dans »** (`Depot`, `AvecDepot`, `Etape4`). `Complete` (le rangement doit convenir : `PriseConvient`).
- `Employe` : `Taches` (tous ses travaux), `TravauxDe(groupe)`, `ZoneDeTache`, `TacheComplete(groupe)`, `NomDeTache(groupe)`
  (« Remplir la mangeoire + Ramasser les œufs »), `RemplirDans`, `Cocher`, `RetirerGroupe`, `RetirerTache`, `ReglerPrise`,
  `ReglerProvision`, `QuiSOccupeDe(lieu)`, `AQuiEst(brouette)` ; le trajet d'un travail : `TacheEmploye.Trajet()` (rangement → provision →
  ce qu'il remplit → retour), ses gestes : `Gestes(type)`.
- **Sa boucle** : parmi ses tâches complètes, la plus urgente qu'il peut faire (`TacheLaPlusUrgente`) : niveau / seuil
  (`seuilAbreuvoirEmploye` 0,6, `seuilRatelierEmploye` 0,5, `seuilMangeoireEmploye` 0,4) ; œufs : plus il y a d'œufs par nid, plus
  c'est urgent (1 → 0,2). Avant une autre tâche il range ce qu'il tient s'il n'en a plus besoin (panier ; seau avant les œufs).
  - **Eau** : seau pris dans le rangement de la tâche, rempli à SA source par le mini-jeu, versé par le mini-jeu `Versement` (ou
    directement), `SignalerEau`. Geste d'eau (`GesteEau`) : `PlaceDuGeste`, attendre `Libre`, `PoseDepart`, `Utiliser`, 40 s au plus.
  - **Foin** : la brouette de la tâche, là où elle est ; chargée à la fourche à SA grange (sinon la plus proche), vidée dans le
    râtelier, ramenée. Rien pu charger : 10 s d'attente.
  - **Graines** : sac pris dans le rangement de la tâche, versé à `grainesParSecondeEmploye` ; un sac vide disparaît.
  - **Panier qui n'est plus dans sa main (2026-12-08)** : au chargement (`Restaurer` → `OublierCeQuIlPorte`), il reprend sa journée les mains libres, car la sauvegarde a remis son panier, son sac et son seau dans leur rangement. Avant, il croyait encore tenir son panier : le joueur le reprenait dans le coffre du poulailler, puis l'employé le « rangeait » et le panier disparaissait des mains du joueur. `VerifierPanier` (avant chaque œuf, avant de ranger, au renvoi, à la sauvegarde) : un panier qui n'est plus dans sa main n'est plus le sien.
  - **Œufs** : panier pas plein pris dans le rangement de la tâche, nid par nid (`secondesParOeufEmploye` par œuf) ; **plein, il le
    remet dans le coffre d'où il l'a pris, reprend un panier vide et continue** tant qu'il reste des œufs ; plus d'œufs (ou fin de
    journée, ou une autre tâche plus urgente) : il range le panier commencé et passe à la suite.
  - **Il reste sur SON terrain** (2026-12-03, Benjamin : « pourquoi mon employé va chez Stanley ? » puis « s'il est attribué à un terrain,
    il reste que sur ce terrain-là ; s'il n'a plus de place, il ne va pas ranger à l'autre bout de la carte ») : il rangeait son seau dans
    « l'armoire la plus proche » de TOUTE la carte (chez Stanley si elle était plus près), et le PC proposait tout ce qui existe sur la
    carte. Maintenant : `Employe.TerrainDeTravail` (son terrain affecté, sinon celui du PC du joueur), `SurSonTerrain(c)` : son seau ne va
    que dans le rangement de sa tâche ou une armoire de SON terrain (plus de place : il le garde) ; au PC, chaque étape ne propose que ce
    qui est sur son terrain (`VueTachesPC.Possibles`). Une tâche déjà réglée ailleurs n'est pas changée : à refaire au PC.
  - **Journal** `Logs/Tests/employes.txt` (éditeur) : chaque changement d'activité, l'heure du jeu, où il est (« sur son terrain » / « HORS DE SON
    TERRAIN »), combien de temps a duré la précédente et combien de mètres il a faits : pour mesurer sa lenteur.
  - **Ce qu'il prend garde sa place** (2026-12-03) : la case du rangement d'où il a pris un seau, un sac ou un panier est grisée pour le
    joueur jusqu'à ce qu'il y remette l'objet (ou le range ailleurs) ; voir `Stockage.md`.
  - **Le travail prévu est à lui** (2026-12-03, Benjamin : « s'il a décidé d'aller récupérer des œufs, je ne peux pas récupérer ces
    œufs-là ») : tant qu'un salarié a choisi un lieu (`EnTrainDe` : il y va ou le fait), `Employe.QuiFait(lieu)` le nomme et le joueur
    ne peut pas y faire le même geste : ramasser les œufs de ce poulailler, verser dans cet abreuvoir, remplir cette mangeoire, vider la
    brouette dans ce râtelier (le viseur ne s'entoure pas). Il redevient libre dès que le salarié passe à autre chose.
  - Fin de journée (ou plus de tâche de l'eau) : son seau va dans le rangement de la tâche de l'eau ou l'armoire la plus proche.
- Rien à faire : `Activite` dit pourquoi (« il manque un seau dans l'armoire », « attend : tout est fait »…).
- Le simulateur (`Editor/Simulateur`) garde ses rôles (`stocksMaxSoigneur`, `poulaillersMaxRamasseur`).
## Se déplacer

- `Rejoindre(but, zoneBut, arreter)` : sort de l'enclos où il est par sa barrière (`Traverser` : l'ouvre si elle est
  fermée, passe tout droit, la referme derrière lui), **passe le portail du terrain** si la clôture d'une propriété est entre lui et le
  but (`PortailEntre` / `PasserLePortail`, 2026-11-27, Benjamin : « il n'ouvre pas la barrière du terrain et tourne autour » : une
  `Barriere` hors pâturage et poulailler, à moins de 4 m du bord de la `ZoneRanch` ; ouverte, passée, refermée ; console « passe le
  portail »), entre dans l'enclos du but par la sienne, puis `Marcher`.
- **Il remet un objet là où il l'a pris** (2026-12-04, Benjamin : « je veux qu'il remette un objet là où il l'a pris ») : seau, sac de
  graines, panier retournent dans le rangement d'où il les a pris (leur case y est gardée) ; plus là ou plein : comme avant (sa réserve,
  une armoire de son terrain, à ses pieds). L'étape « Où ranger les œufs ? » du PC est retirée (`AvecDepot` faux : la tâche des œufs a 3
  étapes, comme les graines ; `Depot` reste sauvé, sans effet).
- **Une barrière ou un portail qu'il ouvre** (2026-12-04, Benjamin : « l'employé laisse le portail et les poules s'en vont ; quand c'est
  un employé qui ouvre, les animaux ne partent pas ») : `Barriere.OuvrirPar(employé)` : les bêtes la voient fermée
  (`OuvertePourLesBetes` : poules, vaches), elle se referme seule 1 s après qu'il en est à plus de 4 m (son passage coupé en route la
  laissait ouverte), et elle est sauvée fermée. Ouverte par le joueur : comme avant.
- `Marcher` : `Chemin.Trouver` ; bloqué en route par un obstacle nouveau, il recalcule (3 essais) ; sans chemin, il va
  tout droit. Vitesse `vitesseEmploye` ; rayon 0,35 m (0,55 avec la brouette).
- Il n'a pas de corps physique : il glisse (position directe), traverse les bêtes et le joueur, mais contourne murs et
  clôtures et passe par les barrières.
- **Chemin** (classe statique) : tout droit si un CapsuleCast passe ; sinon A* sur une grille de 0,5 m (15 m de marge
  autour du départ et du but ; 250 000 cases et 40 000 explorations au plus), diagonales sans couper les coins, puis
  lissage. Obstacle = collider solide entre 0,3 et 1,8 m de haut, sauf le sol (Terrain), les CharacterController, les
  rigidbody non cinématiques, les animaux, le joueur, les employés, les hommes de main des clans (2026-12-08) et ce qu'on
  lui dit d'ignorer (lui, sa brouette). Tableaux de la grille gardés d'une recherche à l'autre ; nature des colliders retenue
  le temps d'une image (2026-12-08, les saccades, voir `Performances.md`).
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
- **« Gérer »** → la vue iso du ranch et, à droite, le panneau `VueTachesPC` (refait le 2026-11-27, maquette « Tâches des employés ») :
  le salarié, « Tâche 1 / Tâche 2 » (✓ si prête), **1. Où il travaille**, **2. Ce qu'il fait** (cases : « Remplir · 2 au plus », puis
  « Ramasser · en plus » ; une case qui ne peut plus se cocher est grisée ; **la liste reste toujours visible**, 2026-11-27 : « on ne
  comprend pas qu'on peut en prendre une autre » ; plus de bouton « Continuer »), puis pour chaque chose
  cochée son titre (« Remplir la mangeoire ») et ses questions : « Où prendre les graines ? », « Où prendre le seau ? » puis « Où
  remplir le seau ? », « Quelle brouette ? » puis « Où prendre le foin ? », « Où prendre un panier ? » puis « Où ranger les œufs ? ».
  **Chose après chose** (2026-11-27, Benjamin : « quand je choisis la mangeoire, il faut qu'il choisisse où prendre la nourriture ») :
  une case cochée ouvre tout de suite sa première question ; ensuite **toujours dans l'ordre, de haut en bas** (« faut faire dans
  l'ordre 1 2 3 4 ») : la prochaine étape plus bas qui manque (`SuivanteApres`), jamais un retour en arrière ; plus rien : tout se
  referme. Les questions sont numérotées à la suite (3, 4, 5…). Rond numéroté, ✓ vert quand c'est choisi, doré quand c'est
  ouvert, « À choisir » en orange ; la liste de l'étape ouverte juste dessous (le choix fait en vert avec ✓ ; un rangement dit ce
  qu'il contient, une brouette ou un endroit dit quel autre salarié l'a), « Tâche prête » / « Tâche incomplète », « Retirer cette tâche » (la zone et ses choses). La carte du salarié (onglet
  Salariés) montre une puce par tâche : « Remplir la mangeoire + Ramasser les œufs », « À compléter », « Libre ».
- **Toujours cliquables dans la vue** (2026-11-27, Benjamin : « fais en sorte qu'il soit sélectionnable ») : la mangeoire, l'abreuvoir,
  les nids de la zone, à toutes les étapes après la 2 (`Cliquables`, `Cliquer`) : pas encore pris → se coche ; déjà pris → ouvre sa
  première question. Titres des étapes grossis (15, au lieu de 11,5), en noir gras ; titre de chaque chose en Merriweather 19.
  Quand une autre étape s'ouvre, **le panneau défile jusqu'à elle** (`Defiler` : elle s'ouvrait plus bas, hors de la vue) ; chaque
  changement d'étape s'écrit dans `Logs/Tests/clics_pc.txt`.
- **Viser plus facilement** (2026-11-27, Benjamin : « ça marche mal quand on clique sur un élément ») : le point visé est celui que le
  rayon touche (avant : un plan à hauteur 0, faux dès que le sol de la carte est plus haut) ; un petit objet se choisit aussi quand la
  souris passe à moins de `ReglagesRanch.margeClicPC` (0,8 m) de son bord (le plus proche), avant l'enclos. Chaque clic dans la vue
  s'écrit dans `Logs/Tests/clics_pc.txt` (étape, point, ce que le rayon touche, ce qui est choisi, les 3 objets les plus proches).
- **Sur la vue** (dessinée dans l'interface : `TraceurUI` pour les traits, pastilles en pool) — **seulement l'étape ouverte** (2026-11-27,
  Benjamin : « c'est encore le bordel, on ne comprend pas grand-chose ; supprime sa tournée ») : ce qu'on peut y choisir,
  entouré de **pointillés blancs qui tournent** et nommé dans une pastille au bord doré (sous la souris : trait doré) ; ce qui y est déjà
  choisi en vert ; aux étapes 3 et 4, la chose dont on parle (« Remplir l'abreuvoir » sur l'abreuvoir, en vert) ; la zone de la tâche :
  un contour vert pâle, sans nom. Plus de trajet numéroté ni de gestes (ni dans le panneau) ; une **icône de stock** sur chaque enclos
  qui a un rangement dedans. Les pastilles ne se chevauchent pas (déplacée : un trait la relie) et se cliquent aussi. Un clic dans la vue
  choisit (d'abord l'objet visé, sinon l'enclos sous la souris), puis l'étape suivante s'ouvre.
- **Qui s'occupe de quoi** (2026-11-23, Benjamin : « quand un personnage s'occupe d'une mangeoire, abreuvoir ou autre, mets-le en
  feedback », dans le PC) : `VisagesPC`, sur la vue iso (Gérer, Poser, Réorganiser), sous les panneaux : au-dessus de chaque chose qu'un
  salarié remplit, son visage (photo ou initiale), côte à côte s'ils sont plusieurs ; celui qui est **en train** de la remplir
  (`Employe.EnTrainDe`, posé pendant la tâche en cours) : anneau vert qui bat doucement.
- **La caméra** : à l'ouverture de « Gérer » et pour l'étape 1, **tout le terrain** (la propriété du PC et les enclos posés dessus :
  `CadrerToutLeTerrain`, 2026-11-22 : « faut qu'on voie tout le terrain à l'ouverture ») ; aux étapes suivantes elle cadre **la zone choisie, de près**
  (2026-11-22 : « une bonne vue dessus », puis « un plan plus proche » : marge 0,8, distance au plus près 3,5 m) et **en face** (« que la caméra soit en face du pâturage » : `LacetFace`, du côté de sa barrière,
  dans l'axe de l'enclos ; elle tourne en douceur, `PosteDeGestion.CadrerSur(…, lacetCible)` ; la vue d'ensemble reprend `LacetDeBase`) ; **toujours centrée sur la zone** (2026-11-27 : « plus centrée sur ce qu'on clique, notamment le pâturage sélectionné ») : ce qui est proposé à l'étape ouverte élargit le cadre autour d'elle sans la décentrer, seulement s'il est à moins de 6 m de la zone
  (`PresDe`) : un rangement de la maison reste dans la liste, coupé au bord de la vue (`RectMask2D` sur le calque). `Cadrer` à chaque
  changement d'étape, de tâche ou de zone. Le cadrage tient compte
  du panneau de droite (`PosteDeGestion.CadrerSur(…, partCachee)`) : ce qu'on cadre est au milieu de la partie visible.
## Pas encore fait

**Sauvegarde** (2026-11-25, `EmployeSauvegarde.cs`) : embauche, salaire conclu, loyauté (et verrou), paie du jour, prime, râle, refus, terrain, tâches, position.
Les lieux d'une tâche sont retrouvés par genre et position (`LieuSauve`) ; la zone de chaque tâche (`zonesTaches`) et la tâche de chaque
travail (`groupe` ; -1 dans une ancienne partie : une tâche par travail). Un lieu de travail qui n'est plus là : ce travail est retiré, à
recocher au PC ; un rangement ou une provision qui n'est plus là : à rechoisir (avertissement en console). Ce qu'il porte est sauvé dans le rangement où il l'a pris (case libre), sinon à ses pieds. Repris une image après le reste (`Sauvegarde.RestaurerEmployes`).
Essai : « TOUT LANCER : le recrutement », bouton « Sauver les employés, relancer la scène et les reprendre » (le journal compare avant et après). Pas d'animation de marche.

## Loger et nourrir ses gens (idée de Benjamin, 2026-12-28 ; RIEN DE CODÉ)

« Je trouve cette mécanique de jeu vraiment intéressante. » Pour les hommes de main et les employés du ranch.

- **Au début, l'hôtel** : un hôtel en ville, « ils iront là-bas pour dormir ».
- **Plus tard, le ranch** : en progressant, on pose « des demeures, comme des chalets » ; chaque employé y a sa chambre.
- **La vie ne remonte plus toute seule** (« le but, je pense, c'est de ne pas augmenter la vie toute seule ») : un homme de main blessé mange dans le chalet et récupère.
- **Les provisions** : « ça sera à nous de faire les provisions ».

Pas décidé, à voir avec lui : où ils mangent tant qu'il n'y a pas de chalet ; qui paie l'hôtel ; ce que sont les provisions et où on les trouve ; si le joueur récupère pareil ; combien de chambres par chalet. En attendant, leur vie remonte encore seule, lentement (`regenHommes`).

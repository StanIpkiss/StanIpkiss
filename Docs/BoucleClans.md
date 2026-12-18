# La boucle complète des clans (copie de la carte principale)

> **Game design en refonte (2026-12-11)** : la référence est maintenant [GameDesign.md](GameDesign.md). Cette boucle n'est plus
> forcément une règle.

Relu le 2026-12-16 (on n'achète plus de commerces : le permis de commerce n'est plus vendu) ; 2026-12-09 (patrouilles : hommes créés un par image, une recherche de chemin par image) ; 2026-12-07 (camion des Hill garé au parc de vente) ; 2026-12-03 (voitures des Hill et Hill à pied en ville ; 1, 2 ou 3 paniers au choix ; outil des réverbères sur la chaussée ; compile, pas encore joué). Copie de la carte : étapes 1 à 4 codées, mises de côté.

## NOUVELLE DIRECTION (2026-12-03, Benjamin : « je sais ce qui ne va pas »)

Après « la mairie n'a aucun intérêt, le shérif est moins cher et sans condition, c'est nul » : **on arrête de se concentrer sur la
renommée, les permis, le système** ; on se concentre d'abord sur **BÂTIR, VENDRE et SE PROTÉGER**. Ses idées (ses mots) :
- aujourd'hui, le seul danger, c'est un vol de quelques bêtes (le bétail) ;
- **vendre doit être dangereux, même avec des poules** : le joueur va vendre ses œufs, croise un clan en ville (les Hill) : s'il va vers
  eux avec ses paniers, il risque de se faire voler ses œufs, « voire de se faire voler tout court » ; s'il fait attention, **il attend
  que les Hill partent**, puis il vend ;
- **la défense** : les hommes de main qu'on arme (déjà pensé) ; et **avec des poules aussi, il faut se sentir en danger** : une
  mécanique exprès pour ça.
(La boucle des permis ci-dessous reste codée dans la copie, mise de côté.)
- **Puis (même jour)** : « on arrête avec la copie de la carte principale ; on met tout dans la carte principale ; pas le bureau du
  shérif, etc., on s'en fiche ; construire, vendre, défendre ». Première pièce : **la patrouille d'un clan** : « un véhicule avec quatre
  personnes, qui restent environ 20 secondes autour d'un commerce, et après ils s'en vont » ; nez à nez avec eux en portant ses œufs : le
  dialogue habituel, **donner ses œufs ou se battre**. (`BoucleClans` reste en sommeil : elle ne s'active que si « La mairie » est posée,
  jamais sur la carte principale.)

## LA VENTE DES ŒUFS (conception, 2026-12-03) — seulement ce que Benjamin a validé

- Constat (le jeu aujourd'hui) : un seul acheteur (Reed Feed, 5 $ l'œuf, toujours, sans limite), panier de 6 ; vendre ne demande aucune
  décision ; Benjamin : « pour l'instant c'est chiant », « il faut qu'il y ait du jeu ».
- **Validé (« très intéressant, pas mal »)** : la piste des **COMMANDES** : le téléphone reçoit des commandes de la ville (qui, combien,
  avant quand, à quel prix) ; le joueur choisit lesquelles accepter et livre lui-même ; en retard ou incomplet : moins payé, le client
  commande moins ; bien livré : des commandes plus grosses et mieux payées. (Le marché qui sature et la fraîcheur : proposés, pas validés.)
- **Validé, à préciser** : une **progression** ; les Hill **barrent un peu la route, sans être trop punitifs** ; **le joueur doit faire
  des choix**.
- **Validé : la progression passe par les livraisons (« les missions ») et la RENOMMÉE** : une commande réussie → +renommée ; ratée →
  −renommée ; il ne perd pas le client, mais il perd « les bénéfices que ça peut avoir », qu'il « rattrape » en réussissant les suivantes.
  Les clients plus gros arrivent avec la renommée. **Codé le 2026-12-03 : `Commandes.md`.**
- **Validé (« ça peut être intéressant, grave »)** : chaque client a une **confiance de 1 à 3 étoiles** envers le joueur (vue dans le
  téléphone, à côté de son nom, quand sa commande arrive) : 3 étoiles = son meilleur prix et ses **grosses commandes** ; une livraison
  ratée = une étoile de moins (il commande toujours, moins cher, moins) ; réussie = une étoile de plus.

## La patrouille des Hill (codée le 2026-12-03, carte principale) : `Scripts/Clans/PatrouilleClan.cs`, `PatrouillesClans.cs`

(2026-12-09, optimisation des à-coups) Les hommes d'une patrouille apparaissent un par image (hors de vue) ; la liste des commerces est
gardée 30 s ; une seule recherche de chemin par image pour tous les hommes de main (`HommeDeMain` : sinon il part tout droit vers son
but le temps qu'une image se libère). Détail : `Docs/Performances.md`.

Posée toute seule dans les scènes de la dette (`scenesAvecDette` : la carte principale). Réglages : `ReglagesRanch` > « Patrouilles des
clans ».
- **Quand** (changé le même jour, Benjamin : « trois jours que je joue et je n'ai vu aucun clan ; je me fiche de la renommée et du
  respect : tous les jours, une voiture des Hill doit être dans la ville et tourner ») : **chaque jour, pendant `heuresHillEnVille`
  (6 h-22 h ; avant 8 h-19 h : « quand je démarre la journée, il n'y a personne en ville »), les Hill sont en ville** (voitures et à
  pied ; au réveil, ceux retirés pendant la nuit reviennent tout de suite), sans tirage. Partie ou retirée dans la journée : une autre arrive 30 s plus tard ;
  repoussée (les quatre au sol) : plus de voiture ce jour-là. Le soir, elle quitte la ville par la route.
- **Où** : sa tournée, ce sont **les commerces de la ville** (les PNJ qui tiennent une boutique ou achètent des bêtes, à moins de 350 m
  du commerce qui rachète les œufs, `MenuBoutiqueTutoriel.AcheteLesOeufs` : Reed Feed & Supply). Elle arrive d'abord à Reed Feed, puis
  va d'un commerce à l'autre au hasard, et revient à Reed Feed une destination sur trois. Devant chacun, elle **passe** (sans s'arrêter, à
  12 m elle file vers le suivant) ou **s'arrête** (`chanceArretCommerce` 35 % ; devant Reed Feed : toujours) : une vraie place libre à
  40 m au plus, sinon le bord de la rue.
- **Plusieurs voitures, qui bougent** (même jour, Benjamin : « ils ne bougeaient pas, je veux sentir qu'ils patrouillent ; quitte à en
  mettre plusieurs ; le joueur doit les éviter pour vendre ses œufs ») : `voituresHillEnVille` (2) voitures en même temps, chacune avec
  ses hommes (`hommesPatrouille` par groupes de 4 : Carl Vance, Wes Turner, Roy Mercer, Dale Hill ; puis Buck, Rusty et Earl Hill) ;
  le joueur ne peut pas monter dans leur voiture (`VehiculeEnVitrine` ; 1er essai : il l'avait prise). Une voiture repoussée ne revient
  pas ce jour-là, les autres continuent.
  - **En roulant, ils le repèrent** : le joueur à pied avec des œufs, devant ou à côté de leur voiture, à moins de
    `distanceVoitureVoitOeufs` (14 m) : la voiture s'arrête là, ils descendent vers lui et le chef vient lui parler.
  - **Bloqués** (1er essai : 48 s derrière « Mat », sans doute le mât d'un réverbère, en (75, −26)) : après 5 s, ils contournent (grille
    au sol, jusqu'à la route 14-26 m plus loin, au pas) ; deux détours ratés : ils vont vers un autre commerce. Le journal dit ce qui
    les bloque (chemin, position).
- **Des Hill à pied** (même jour, Benjamin : « des gens du clan qui marchent dans la ville, des gens en voiture ; s'ils sont à côté et
  voient que j'ai un panier, ils m'interpellent et me rackettent » ; puis « la ville est vide, je n'en ai vu aucun à pied ; des petits
  groupes, pas tous au même endroit, cohérent : qu'ils marchent autour des commerces » ; journal : 2 groupes, dont un apparu chez
  l'éleveur, à 190 m de la ville, qui traversait toute la carte) :
  - `nombreGroupesHillAPied` (6) **groupes de `hommesParGroupeAPied` (3)** (même jour, « je vois encore très peu de gens du clan » ;
    journal : 4 groupes de 2 sur 240 × 120 m) ; `hommesAPied` : 18 Hill (Cody, Wyatt, Travis, Clay, Jed, Luke, Boone, Colt, Amos, Eli,
    Silas, Otis, Virgil, Floyd, Roscoe, Abel, Jasper, Emmett), créés tout seuls à la compilation (`Editor/Pnj/HommesDesHillAPied.cs`,
    clan Hill, une tenue des Hill) ;
  - **chacun son quartier** : parmi les commerces du centre (à moins de `rayonVilleAPied`, 140 m, de Reed Feed), le 1er à Reed Feed, puis
    chaque suivant le plus loin possible des autres ; il y marche (`rayonQuartierAPied`, 55 m) : 6 fois sur 10 vers un commerce proche, sinon
    un bout de trottoir au hasard ; il traîne devant un commerce (`chanceArretCommerce`, toujours devant Reed Feed) ; par les trottoirs
    (`HommeDeMain.MarcherEnVille`), le chef devant, l'autre derrière ;
  - **leur RONDE** (même jour, Benjamin : « des PNJ restent statiques ; une routine habituelle, qu'ils tournent ») : un circuit FERMÉ,
    toujours le même : le trottoir devant chaque commerce du quartier et 4 points de trottoir autour, dans l'ordre du tour ; ils le
    parcourent sans fin ; à chaque commerce, un coup d'œil (2-4 s), parfois une halte (`chanceArretCommerce`) ; **devant Reed Feed, ils
    tiennent la boutique `secondesGardeHill` (45 s), puis repartent pour un tour** : le joueur peut attendre qu'ils s'éloignent ;
  - **arrêtés, ils bougent** (voitures comprises) : chacun, toutes les 4-9 s, fait un pas (1,5 m au plus de sa place), se tourne vers un
    autre (ils discutent), vers la rue, ou vers le joueur s'il est à moins de 15 m ;
  - **écartés** (même jour, « ils sont tous au même endroit » ; journal : 2 groupes et une voiture devant le Vendeur de pâturages, qui
    était dans la ronde de plusieurs quartiers) : chaque commerce n'appartient qu'au quartier le plus proche (sa ronde ne prend que les
    siens) ; personne (groupe ou voiture) ne s'arrête devant un commerce où d'autres Hill traînent déjà ou sont à moins de 25 m
    (`PatrouillesClans.DejaQuelquUn`) : la voiture passe, le groupe jette un coup d'œil ;
  - ils **apparaissent dans leur quartier**, tous en même temps, sur un trottoir que le joueur ne voit pas (sinon à plus de 35 m de lui) ;
  - le joueur à pied avec des œufs à moins de `distancePatrouilleVoitOeufs` (9 m) de l'un d'eux : ils s'arrêtent, le chef vient lui
    parler (« PatrouillePaniers ») ; pour l'instant ils « voient » les œufs même dans un panier rangé ;
  - le soir, ils s'éloignent et disparaissent quand on ne les voit plus.
- **Les réverbères sur la chaussée** : l'outil « Retirer les réverbères et poteaux sur la route (carte principale) »
  (`Editor/Outils/RetirerObstaclesRoute.cs`) supprime ceux dont un collider touche la chaussée d'une route du réseau (demi-chaussée
  + 0,3 m), et le mobilier de Beckwood au même endroit ; liste et confirmation, copie de la scène avant. ConstructeurBeckwood les
  reposerait s'il était relancé.
- **Qui** : `voiturePatrouille` (PickUp4x4) et `hommesPatrouille` (Carl Vance, le chef, Wes Turner, Roy Mercer, Dale Hill : remplis tout
  seuls), avec leurs tenues de clan.
- **Le déroulé** : la voiture vient par la route (130-600 m, hors de vue, de préférence de chez les Hill ; `RouteVol.NaissancePour`) ;
  les quatre descendent et se postent en ligne entre la voiture et le commerce (le chef au milieu, un pas devant) ;
  `secondesPatrouille` (20 s) sans compter conversation ni bagarre, puis ils remontent et **reprennent leur tournée** (ceux au sol
  restent là). Le soir : `RouteVol.DepartDepuis` (200-600 m) ; la voiture disparaît dès que le joueur ne la voit plus. Le joueur passe à moins de 12 m : ils le regardent.
- **Les œufs** : le joueur à pied avec des œufs (n'importe quel panier de l'inventaire) à moins de `distancePatrouilleVoitOeufs` (9 m)
  de l'un d'eux, sans viser : le chef vient à lui et lui parle, dialogue **« PatrouilleOeufs »** (Systèmes, « Les Hill » ; créé tout
  seul à la compilation s'il manque, jamais retouché ensuite ; imposé au chef par `DialoguePnj.NoeudImpose`, sa fiche n'est pas touchée) ;
  **remplacé le même jour par « PatrouillePaniers »** (Benjamin : « pas qu'il prenne tous ses œufs ; tenez, prenez un panier, 2, 3 ;
  c'est lui qui choisit ») : « Tenez, un panier. / deux paniers. / trois paniers. » (`patrouille_donner_1/2/3`, grisé s'il n'a pas assez
  de paniers avec des œufs) : ils prennent les n paniers **les plus remplis**, avec leurs œufs ; « Venez les prendre. » : la bagarre.
  Après avoir donné (ou une bagarre), **aucune voiture des Hill ne l'arrête** pendant `secondesTranquilleApresPatrouille` (180 s).
  L'ancien dialogue « PatrouilleOeufs » (ci-dessous, tous les œufs) reste tel quel, plus utilisé :
  - « Tenez. Prenez-les. » (`patrouille_donner_oeufs`) : ils prennent **tous** ses œufs (« − N œufs : pris par les Hill ») et reprennent leur tournée ;
  - « Venez les prendre. » (`patrouille_se_battre`) : **les quatre** se battent aux poings ;
  - il s'éloigne sans répondre : le chef retourne à sa place, et revient 6 s plus tard s'il repasse avec ses œufs.
- **« Le racket ne fonctionne pas »** (même jour ; log d'Unity : « RacketHill n'est pas dans le projet de dialogues ») : Unity passait en
  Play juste après la compilation, la création du dialogue était sautée ; il se crée maintenant aussi au retour en édition, et en jeu,
  s'il manque encore, le chef prend l'ancien (« PatrouillePaniers ») plutôt que rien.
- **REFUSER : la poursuite** (2026-12-03, Benjamin : « on approfondit le racket ; s'il refuse, le clan le suit, une course-poursuite ; il
  essaie de les fuir ; s'il est à X mètres, c'est bon ») : nouveau dialogue **« RacketHill »** (créé tout seul, jamais retouché ; les
  anciens « PatrouilleOeufs » et « PatrouillePaniers » restent, plus utilisés) : **un seul panier** (« Tenez, un panier. » : le plus
  rempli ; Benjamin, même jour : « juste un panier, ça suffit ; même s'il en a plusieurs, ce sera toujours un »), **« Non. Je garde mes œufs. »**
  (`patrouille_refuser`, « Tu vas le regretter. »), « Venez les prendre. » (la bagarre). Refusé : à la fin de la conversation, tous ceux
  debout lui courent après à `vitessePoursuiteHill` (6,8 m/s ; mesures : le joueur marche à 5, sprinte à 8 sans endurance ; un PNJ court
  à 5,2 : `CorpsPnj.AllureCourse`), leur chemin refait toutes les 0,4 s. **Il leur échappe** : le plus proche à plus de `distanceFuite`
  (25 m), ou aucun ne le voit (rien de solide entre leurs yeux et lui) pendant `secondesHorsDeVueFuite` (3 s), ou il monte dans un
  véhicule (retiré le même jour : en voiture, ils lui courent après quand même, la distance le libère), ou ils abandonnent au bout de
  `dureeMaxPoursuite` (40 s) ; puis aucun Hill ne l'arrête pendant `secondesTranquilleApresFuite`
  (60 s) et ils reprennent leur ronde. **Attrapé** (à `distanceAttrape`, 1,6 m) : la bagarre. Journal : chaque seconde, la vitesse du
  joueur, s'il est vu, la distance et la vitesse de chacun.
- **Une limite au racket** (même jour, « il me demande à chaque fois un panier, ça devient pénible » ; puis « pas de case à cocher :
  dans le jeu ; si le joueur dort, ça réinitialise le racket ») : racketté (un panier donné, ou ses œufs pris au sol), **plus aucun Hill
  ne lui demande rien jusqu'à ce qu'il dorme** (`Temps.NuitSautee` → `PatrouilleClan.OublierLimite`) ; **sauvé**
  (`Partie.racketHillLibreA` ; -1 : pas racketté). [F8] > Clans : « Racket possible tout de suite » (essai).
- **La chasse en voiture** (même jour, « je ne me suis jamais fait poursuivre en voiture ») : pendant une poursuite, le joueur monte dans
  un véhicule : ceux d'une VOITURE des Hill courent à leur pick-up (8 s ; à 15 m ou moins, ils sautent dedans) et le prennent en chasse :
  par les rues (`PiloteVehicule` vers la rue la plus proche de lui, refait chaque seconde) à `vitessePoursuiteVoitureKmh` (70), en
  **conduite énervée** (`PiloteVehicule.Enerve`, même jour, « ils respectent le code de la route, je les sème en 2 secondes » : ni stop ni
  priorité, virages × 2,5 plus vite, freinage × 2,5 plus tard ; les obstacles restent évités), tout droit
  sur les 25 derniers mètres (`PiloteTrajet`). Il leur échappe à plus de `distanceFuiteVoiture` (90 m) ou au bout de
  `dureeMaxPoursuiteVoiture` (60 s) ; **rattrapé** (collés à moins de 9 m alors qu'il est presque arrêté, 1,5 s ; ou descendu à pied
  près d'eux) : ils descendent, la bagarre. Un groupe à pied court après lui quand même. Journal : chaque seconde, la distance et les
  vitesses. [F8] > Clans : « Essai : les plus proches me poursuivent » (comme s'il avait refusé).
- **Leur voiture ne fonce plus sur le joueur** (même jour, « quand je tape dans la voiture, ils essaient de m'écraser ») : leur détour
  autour d'un obstacle ignorait le joueur et sa voiture (le chemin passait à travers lui). Maintenant : le joueur (ou sa voiture) à moins
  de 7 m devant eux, ils attendent, sans détour ; plus de 4 s, ils descendent et l'attaquent ; leur voiture **percutée** par le joueur ou
  sa voiture (`ChocVoitureHill`, au-delà de 1,5 m/s) : ils s'arrêtent, descendent et l'attaquent (garés : ils l'attaquent tout de suite) ;
  s'il repart : la poursuite ; puis ils remontent et reprennent leur tournée (`PatrouilleClan.Riposte`).
- **Refusé puis il s'éloigne** (même jour, « son dialogue reste, il ne m'attaque pas » : « Tu vas le regretter. » attendait [E]) : dès que
  le joueur est à plus de 3,5 m, la conversation se ferme et la poursuite (ou la bagarre s'il a choisi « Venez les prendre ») commence.
- **LE PILOTE DE POURSUITE** (même jour, Benjamin : « la poursuite est catastrophique : de grands détours alors qu'il peut aller tout
  droit ; fais une IA intelligente » puis « ne prends pas des trucs déjà faits ») ; mesure d'avant : leur voiture bloquée à 8,1 m/s
  (29 km/h) pendant 10 s, la vitesse de virage du pilote de la circulation, pendant que le joueur roulait à 19 m/s. La chasse en voiture a
  désormais SON pilote (`Scripts/Vehicules/PilotePoursuite.cs`, écrit pour ce métier) :
  1. il vise là où sera le joueur (anticipation : distance / sa vitesse, 1,5 s au plus) ;
  2. tout droit tant qu'aucun bâtiment ne cache la ligne droite (une boîte de la largeur de la voiture ; passants et voitures ne
     comptent pas : on les dévie) ; caché depuis 0,4 s : l'itinéraire du réseau vers la rue du joueur, refait chaque seconde, en visant
     14 m devant lui, jusqu'à ce que la ligne se libère ;
  3. un éventail de 15 capteurs (−70° à +70° autour de la direction voulue), la distance libre dans chacun (8 m + 1,3 s de route) : il
     prend la direction qui a de la place et s'écarte le moins ; il dévie sans s'arrêter tant qu'il reste un passage ;
  4. pleine vitesse (`vitessePoursuiteVoitureKmh`, 90), freinage tard (10 → 7 m/s², « un tout petit peu moins sportive » ; il ralentit
     dès 10° d'écart, plus franchement) pour un virage serré ou un obstacle ; près d'une cible
     lente, il se cale sur elle ;
  5. coincé (gaz, moins de 0,6 m/s pendant 1 s) : il recule 1,2 s en braquant à l'opposé, puis repart.
  **Leur vitesse suit le véhicule du joueur** (même jour, « il y aura différents véhicules avec différentes vitesses » ; option A
  choisie) : en chasse, leur vitesse max (et leur reprise) = celle du véhicule qu'il conduit × `partVitesseJoueurChasse` (0,88),
  recalculée s'il change de véhicule (`VehiculeAMoteur.FacteurMoteur`, `VitesseMaxMs`) : la difficulté est la même quel que soit son
  véhicule. Historique : en chasse, leur moteur × `facteurMoteurChasse` ;
  1,25 au 1er essai : « impossible de les semer, il est sur mon véhicule » (mesure : eux 23 m/s, lui 19,4 au plus, collés à 4-6 m
  pendant 15 s) → 1 (à égalité) → **0,88** (« réduis un peu plus la vitesse du clan » : ~62 km/h au plus contre 70 pour lui), anticipation 1,5 → 0,6 s ; il les sème : à `distanceFuiteVoiture` (120 → **70 m**), ou **hors de
  leur vue** (un bâtiment entre eux) pendant `secondesHorsDeVueVoiture` (3 s). Journal : chaque seconde, distance, leur vitesse et la voulue, la sienne, « tout droit » / « par la
  route » / « dévie de N° », l'écart d'angle, la place devant ; à la fin, leur vitesse la plus haute. **[F8] > Clans > « Essai : chasse en
  voiture (au volant) »** : le joueur au volant, la voiture des Hill n° 1 est reposée sur la route 40 m derrière lui et le prend en chasse
  tout de suite. (L'ancienne chasse sur le pilote de la circulation, avec `Enerve` et `Evite`, n'est plus utilisée pour la chasse ;
  `Evite` reste pour leur tournée.)
- **Plus rapides, et ils évitent les obstacles** (même jour, « beaucoup trop lents, trop facile de leur échapper ; dès qu'il y a un obstacle,
  une personne, il s'arrête et attend : l'IA doit prendre des initiatives, dévier ») ; mesures : 1re chasse, leur voiture à −1,5 m/s (elle
  reculait à chaque nouveau but, une fois par seconde) ; 3e chasse, 13,8 m/s puis 0-2 m/s à 20-34 m de lui (le « tout droit » visait 5 m
  avant lui et attendait chaque passant) ; à pied, 6,8 m/s contre 8 en sprint :
  - à pied : 8,6 m/s essayé puis RETIRÉ (Benjamin : « je parlais de la voiture ; jamais plus vite que le joueur, mauvais game design ») :
    `vitessePoursuiteHill` 6,8 m/s, moins vite que son sprint (8) ;
  - en voiture : 90 km/h, fuite à 120 m ; jamais de marche arrière en chasse (`PiloteVehicule.DoitReculer`) ; par les rues, un nouveau but
    seulement s'il a bougé de 15 m ; à moins de 22 m (retour aux rues au-delà de 32), droit sur l'endroit où il sera dans 0,6 s, refait
    toutes les 0,3 s, à pleine vitesse ;
  - **ils dévient** (`EvitementVehicule`, `PiloteVehicule.Evite` / `PiloteTrajet.Evite`, toujours pour les voitures des Hill) : quelque
    chose devant à moins de 12 m (une personne, une voiture, un poteau) : ils braquent 1,2 s vers un côté libre (20°, 35° puis 50°,
    d'abord du côté où ils vont) et gardent de l'allure ; aucun côté libre : ils s'arrêtent comme avant.
- **On ne leur parle pas en bagarre ou en poursuite** (même jour, « j'ai appuyé sans faire exprès sur un dialogue et la bagarre s'est
  arrêtée » ; log : [E] sur Rusty Hill en pleine bagarre lançait son dialogue habituel) : `DialoguePnj.PeutParler` est faux pour un
  homme d'une patrouille hostile (`PatrouilleClan.Hostile` : bagarre, refus, poursuite) ; ni avec PERSONNE tant que quelqu'un se bat contre le joueur
  (`CombattantPnj.QuelquUnSeBatContreLeJoueur`) : un dialogue à choix ouvert bloquait ses poings (« tu ne peux plus riposter »).
- **Sorti de sa voiture** (même jour, « dans ma voiture à côté d'eux, ils ne savent plus quoi faire ; près de ma portière, à l'arrêt ou
  roulant très doucement, ils peuvent me sortir de la voiture » ; avant, au volant même arrêté, ils partaient prendre leur voiture) : le
  joueur au volant à moins de `vitesseSortieVoiture` (2,5 m/s ≈ 9 km/h) et à moins de 15 m d'eux : le plus proche (le chef pour un racket)
  court à la portière du conducteur ; à 1,6 m, il l'OUVRE, et au bout de `secondesSortieVoiture` (1,5 s ; « pas instantané, 1 à 2 s »)
  l'en sort (`Vehicule.Descendre`) ; s'il repart avant (ou s'éloigne), la portière se referme : racket → le chef lui parle ; bagarre ou poursuite →
  la bagarre reprend. La chasse en voiture ne part que s'il roule vraiment (plus de 3 m/s) ou est à plus de 12 m.
- **Fuir une bagarre = la poursuite** (même jour, « je refuse, je pars en voiture, ils ne bougent plus » ; journal : il avait choisi
  « Venez les prendre », la bagarre, puis il était parti ; ils restaient plantés) : plus personne ne se bat depuis 1 s et le joueur,
  debout, est à plus de 4 m : ils lui courent après (mêmes règles que le refus ; rattrapé : la bagarre reprend).
- **La bagarre** (aussi si le joueur frappe ou tire sur l'un d'eux) : joueur K.O. → ils prennent tous ses œufs et reprennent leur
  tournée ; les quatre au sol → il garde ses œufs, leur voiture reste garée jusqu'au lendemain 6 h (ceux au sol s'en vont comme les
  voleurs de bêtes), plus de voiture ce jour-là ; plus personne ne se bat depuis 10 s (il a fui) → ils reprennent leur tournée. Le chef
  au sol : le premier encore debout parle à sa place.
- **Pas sauvé** : la voiture en cours (au chargement, une nouvelle arrive hors de vue si c'est l'heure) ; « repoussée aujourd'hui ». Le joueur dort : plus personne au matin.
- **[F8] > Clans** : chaque voiture (où elle va, bloquée par quoi, paniers pris, « Y aller »), « Voitures des Hill maintenant », « Les retirer » ; (avant :) « Voiture des Hill maintenant », « Aller au commerce », « Aller à leur voiture »,
  « Retirer la patrouille ». **Journal** : `Logs/Tests/patrouille_clan.txt` (une mesure toutes les 2 s : voiture, chacun, joueur et ses œufs).
- Pas encore : les autres commerces, les Reed, les hommes de main armés du joueur, le danger pour les poules.

## D'où ça vient

Son GDD (Milanote, `ClansMecaniques.md` en tête) : **Construire → Protéger → Corrompre** ; « l'argent seul ne te protège pas » ; les
Hill tiennent le shérif, la police et la mairie ; son idée en attente : **des ressources soumises à un permis** (statut, argent,
illégalité). Le trou qu'il a nommé : « les clans ne font rien, il n'y a que nous qui jouons ». Benjamin, 2026-12-03 : « une autre scène
de la carte principale, une boucle complète : une petite scène où il n'y a rien, je ne vais pas m'immerger ».

**Validé (« exactement, c'est ça »)** : dans une COPIE de la carte principale,
1. **les clans jouent tout seuls**, chaque jour, avec de vrais PNJ et véhicules (les Fox réservent puis achètent des terrains, pancarte
   7 jours avant ; les Hill amènent leurs bêtes à l'abattoir et le prix du boucher baisse ; racket et vol des Hill et des Reed ; les Reed
   font varier le prix du foin) ;
2. **les permis** à la mairie (élevage au-delà de 10 bêtes, commerce, grand terrain, vente en gros) ;
3. **trois façons de les avoir** : le statut, payer, ou corrompre le shérif (plus vite, mais les Hill prennent une part de tes ventes,
   et ça peut se savoir) ; sans permis : contrôles du shérif, amendes, saisies ;
4. **le retour à l'écran** (pancartes, camions, le shérif qui vient, messages, statut) et [F8].
Pas dedans pour l'instant : l'élection.

**La mairie et le bureau du shérif** (Benjamin) : « les bâtiments importants du jeu ; n'hésite pas à ce que ça prenne de la place ; pas
dans la ville, juste à côté, là où il y a des gros terrains au centre ; ce seront des moments importants ».

## Étape 1 (codée le 2026-12-03) : la copie et les deux bâtiments

`Editor/Outils/CarteBoucle.cs`, « Outils et debug » > Tester en jeu > « La boucle complète (copie de la carte) » :
- **Créer la copie d'essai de la carte principale** : `Scenes/Essais/CartePrincipaleBoucle.unity` (copie de `CartePrincipale`) ; déjà
  faite : l'ouvre, ou la remplace sur demande (ce qui y a été posé est alors perdu).
- **Poser la mairie ici** / **Poser le bureau du shérif ici** : dans la copie seulement ; sur l'objet sélectionné, sinon au centre de
  la vue Scene, la façade (−Z du modèle) tournée vers la vue ; **au sol du jeu** (`PoserAuSolDuJeu` : `TerrainJeu.Sol` sous les 4 coins
  et le centre de son emprise, au plus haut ; le socle comble le côté bas) ; un seul exemplaire : **relancer l'outil remet le bâtiment
  au sol là où il est** (après l'avoir déplacé à la main). (1re version : posés à 183 m de haut, l'outil lisait le sol comme pour une
  enseigne, 60 m sous la vue puis le terrain de décor.)
- Prefabs `Prefabs/Ville/Mairie` (30 × 18 m, 8,5 m : socle, portique à 4 colonnes, « CITY HALL », tour de l'horloge, drapeau, place
  et lampadaires ; dedans le guichet et « Guichet de la mairie », la place de l'employé) et `Prefabs/Ville/BureauSherif` (20 × 14 m :
  fausse façade, porche couvert, « SHERIFF » et l'étoile, fenêtres à barreaux, deux cellules, parking de 3 places, drapeau ; dedans son
  bureau et « Bureau du shérif (place) »). En blocs simples (les vrais modèles viendront). Créés la 1re fois, jamais écrasés ensuite.

## Étapes 2 à 4 (codées le 2026-12-03, Benjamin : « fais toutes les étapes ») : `Scripts/Clans/BoucleClans.cs`

Active seulement dans une scène où « La mairie » est posée (la copie) ; la copie a son propre fichier de sauvegarde
(`sauvegarde_CartePrincipaleBoucle.json`) : la vraie partie n'est jamais touchée ; elle démarre comme une nouvelle partie. Réglages :
`ReglagesRanch` > « Boucle des clans » (chiffres FICTIFS).
- **Les personnages** (posés par les outils « Poser la mairie / le bureau du shérif ici », relancés : ils se mettent à leur place) :
  **Grace Miller** au guichet de la mairie (`MenuMairie`, prefab `NPC/PnjEmployeeMairie`) et **le shérif Wade Hill** à son bureau
  (`MenuSherif`, prefab `NPC/PnjSherif`) ; vrais personnages (fiche, corps, dialogue de base).
- **Les permis** (`ReglagesRanch.permis`) : élevage (au-delà de `betesSansPermis` 10 bêtes, renommée 20, 500 $), commerce (35, 2 000 $),
  grand terrain (> `surfaceGrandTerrain` 1 ha ; 50, 5 000 $), vente en gros (70, 10 000 $ ; pas encore d'acheteur en gros : sans effet).
  - **Mairie** : la renommée requise et le prix officiel (le menu prend l'argent).
  - **Shérif** : sans condition, à `partPrixCorruption` (50 %) ; une **dette envers les Hill** = le prix officiel ; tant qu'elle court,
    les Hill prennent `partVentesHill` (10 %) de chaque bête vendue au boucher ou à l'abattoir (pas des chevaux), et chaque semaine
    `risqueCorruptionParSemaine` (15 %) que ça se sache : renommée −`perteRenommeeMagouille` (20), permis arrangés retirés, dette effacée,
    message du shérif. « Régler ta dette » chez lui : d'un coup, permis propres.
  - **Sans permis** : tous les `joursEntreControles` (2) jours, à partir de 9 h, **contrôle** : s'il manque un permis (plus de 10 bêtes,
    un commerce, un grand terrain), amende = `amendeFoisPrix` (2) × son prix, les bêtes en trop **saisies** (d'abord au stock, puis
    celles qui ne sont pas avec John) ; **la voiture du shérif** (écriteau « SHERIFF ») garée devant ton terrain pour la journée ;
    message. Le 1er contrôle n'arrive qu'au bout de 2 jours.
- **Les clans jouent chaque jour** :
  - **Fox** : tous les `joursEntreReservationsFox` (4) jours, ils réservent le terrain libre **le plus proche de John** (pancarte orange
    « RESERVED – FOX REALTY » à côté de la sienne, message de Fox Realty) ; `joursReservationFox` (7) jours plus tard, s'il n'est pas à toi,
    il est à eux (« SOLD ») et se rachète à l'agence × `facteurPrixTerrainFox` (1,5 ; `MenuAgenceFox.FacteurPrix`). Acheté avant : la
    pancarte s'en va.
  - **Hill** : chaque jour, `chanceLivraisonHill` (30 %) : **leur camion** (écriteau « HILL CATTLE CO. ») garé devant l'abattoir (au parc de vente : à `PlaceCamionAbattoir`, devant le hangar ; 2026-12-07) pour la
    journée ; ce jour-là, le boucher et l'abattoir paient × `prixJourLivraisonHill` (0,75 ; `Acheteur.FacteurMarche`).
  - **Reed** : chaque semaine, le prix du foin de Reed Feed × `facteurFoinReed` (0,8 à 1,5 ; `MenuBoutiqueTutoriel.FacteurPrixFoin`).
- **Sauvé** : `Partie.boucleClans` (permis, arrangés, dette, contrôles, Fox : réservation et terrains, livraison des Hill, foin). Pas
  sauvés (une journée) : le camion des Hill et la voiture du shérif.
- **[F8] > Boucle** (retiré du menu le 2026-12-08 à la demande de Benjamin ; `BoucleClans.DessinerOnglet` reste dans le code) : tout l'état en clair ; boutons : contrôle maintenant, les Fox réservent, les Hill livrent, fin de réservation des
  Fox, magouille découverte, renommée +20. **Journal** : `Logs/Tests/boucle_clans.txt`.
- Pas encore : le shérif qui se déplace en vrai (sa voiture apparaît garée), l'agent des Fox qui vient planter sa pancarte, l'élection.

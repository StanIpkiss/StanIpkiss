# Les Reed effacent la dette : la voiture volée

⚠ **2026-11-16 : plus de voiture à voler sur la carte.** Les voitures garées de décor sont supprimées (`Vehicules.md`) : le vol
cherche une voiture garée dans une allée (`QuartierResidentiel.VoitureGaree`) et n'en trouve plus. Il reviendra avec les voitures des
habitants (vrais véhicules, circulation des PNJ, `Pnj.md`) : la voiture volée sera celle d'un habitant.

Relu le 2026-11-18 (lieux des tâches sur la boussole) ; avant : 2026-11-17 (audit : le témoin reposé au chargement), 2026-11-14 (création). Codé, compile ; pas vu en jeu. Validé avec Benjamin le 2026-11-14 (`ClansMecaniques.md` bloc ★) :
« les Reed peuvent demander au joueur de voler une voiture pour eux à un résident dans la ville, et ils effacent la dette du joueur ».

## Le déroulé

1. **Le chef des Reed** : prefab **Ranch > PNJ > Créer le prefab ChefReed** (capsule, « Parler » ; jamais écrasé) ; Benjamin l'habille,
   fait son dialogue et le pose à leur ranch du désert. C'est le JOUEUR qui demande de l'aide pour sa dette (comme chez la secrétaire
   des Fox).
2. **Le dialogue** (catégorie « Les Reed ») : Faire… « **Les Reed confient le vol d'une voiture** » (`reed_confient_vol` ; choix caché
   sans dette envers les Hill ou une fois confié) ; Si… « Les Reed peuvent effacer sa dette » (`vol_reed_possible`) ; « **Selon le vol
   pour les Reed…** » : Rien demandé / Voiture à voler / Voiture livrée. « Selon la dette… » a une sortie de plus : **Effacée par les Reed**.
3. **La voiture** (`VolReed.Confier`) : une maison au hasard du quartier résidentiel **qui a une voiture garée** dans son allée
   (`QuartierResidentiel.VoitureGaree`) ; ce modèle de décor devient un vrai véhicule (`VoitureVolee.Fabriquer` : un CharacterController et
   un siège comme le pick-up, les colliders du modèle coupés). Un modèle regroupé par Unity (statique) ne peut pas bouger : une autre
   maison. **Un témoin** (2026-11-14, Benjamin : « aucun PNJ aux alentours ») : un prefab de `temoinsVolReed` (PromeneurResidences, ajouté
   par son menu) est posé sur le trottoir de la maison voisine ; il s'y promène (`FlanerPnj`).
   **Deux objectifs** (2026-11-14, Benjamin) : « **Voler la voiture** » (coché quand il monte dedans), puis « **Ramener la voiture au chef
   des Reed** ». Chaque tâche a son lieu sur la boussole (2026-11-18, `Objectifs.Placer` ; avant : la flèche unique `Boussole.Viser`) :
   la voiture, puis la place devant le chef (la voiture s'il en descend ailleurs) ; livrée, plus de repère (le chef vient au joueur).
4. **Forcer la portière** : [E] côté conducteur ; il reste à côté (2,6 m) : l'**anneau** au milieu de l'écran se remplit
   (`AnneauAction`) en `tempsForcerJour` (8 s) ou `tempsForcerNuit` (4 s, de 20 h 30 à 6 h). S'éloigner, ou **[E] de nouveau** (2026-11-14, Benjamin),
   arrête (ce qui est fait reste fait). [E] est lu par la voiture elle-même pendant le crochetage : collé à la portière, la caméra est
   dans sa capsule (rayon 1,1 m) et ne la vise plus. Ouverte : [E] pour monter.
5. **Les témoins** (`Loi.md`) : **seul le crochetage** est un délit en cours (`GenreDelit.VolVoiture` ; 2026-11-14, Benjamin : « j'ai
   fini de crocheter mais il appelle quand même » : avant, rouler 40 m comptait aussi) ; il finit 2 s après un arrêt, tout de suite à
   l'ouverture. Un témoin qui le voit appelle : **Fox −`perteFoxVolVoitureVu`** (10 ; leur locataire). Un témoin qui appelait déjà va au
   bout (il a vu). Pas d'échec.
6. **Ramener au chef** (2026-11-14, remplace la casse : « aucun endroit pour la poser et valider ») : un **anneau jaune** au sol
   (`AnneauSol` : à plat, 0,4 m de large, posé sur le sol trouvé le plus près de la hauteur du chef — pas un toit ; « je n'ai aucun
   marquage » — et une **flèche jaune** qui flotte à 2,6 m au-dessus, plus grande de loin ; ligne de mesure « [Livraison] » dans la Console) à `distancePlaceChefReed` (7 m) devant le chef (son avant réel), rayon `rayonPlaceChefReed` (3,5 m). Le chef = le PNJ dont
   le dialogue s'appelle `dialogueChefReed` (« ChefDesReed »). Garée dedans et descendu : **livrée** ; le chef **vient vers le joueur**
   (CorpsPnj, jusqu'à 1,6 m de lui) et **lui parle** tout seul (Benjamin : « il se passe rien ») ; il la prend
   dans son dialogue (« **Les Reed prennent la voiture** », `reed_prennent_voiture`) → **toute la dette est effacée** (`Dette.EffacerParReed`
   : « Payer la banque » se coche), **Reed +`gainReedVolVoiture`** (5) ; on ne peut plus monter dans la voiture. L'objectif « Ramener… » se coche
   dès que la voiture est garée dans l'anneau (2026-11-14, Benjamin : « une fois la voiture dedans, le joueur coche la mission ») ;
   repartir avec : il revient.
   Le chef conseille la NUIT (« le soir, la plupart des gens sont chez eux ») : les promeneurs rentrent chez eux le soir, pas tous
   (`FlanerPnj`, `Loi.md`).
   Repartir avec avant : de nouveau « à ramener ».
   **Le contexte dans le dialogue** (Benjamin : « il me dit tu veux quoi ? alors que la mission c'est de lui ramener la voiture ») : le
   dialogue du chef commence par « **Selon le vol pour les Reed…** » (Voiture à voler / Voiture volée, pas encore ramenée / Voiture garée
   devant le chef / Dette effacée / Rien demandé) ; l'accueil et le menu ne viennent qu'ensuite (« Autre chose. »). Règle pour tous les
   dialogues de mission : la situation en cours d'abord.
7. La dette payée ou rachetée par les Fox avant : le vol est **annulé** (objectif retiré, la voiture reprend sa place si elle n'a pas
   bougé).

## Essayer étape par étape (2026-11-14, Benjamin : « mets les étapes de la mission pour que je puisse tester chaque étape »)

En Play, sélectionner l'objet **« Vol pour les Reed »** de la scène (posé tout seul) : l'inspecteur (`Editor/Outils/VolReedEditeur.cs`)
montre l'état (étape, maison, voiture fermée/ouverte, chef trouvé ou non, dette) et un bouton par étape ; chacun fait celles d'avant s'il
le faut : 1. le chef confie le vol ; 2. aller à la voiture (côté conducteur) / un témoin devant moi ; 3. voiture volée (ouverte, à côté
du joueur) ; 4. garer la voiture devant le chef (il vient parler) ; 5. le chef prend la voiture ; **tout recommencer** (voiture à sa
maison, objectifs retirés, dette de départ : `Dette.EssaiRemettre`).

## Réglages (`ReglagesRanch` > « Les Reed : voler une voiture »)

`gainReedVolVoiture` 5, `perteFoxVolVoitureVu` 10 (Benjamin, 2026-11-14), `tempsForcerJour` 8, `tempsForcerNuit` 4,
`dialogueChefReed`, `distancePlaceChefReed` 7, `rayonPlaceChefReed` 3,5, `temoinsVolReed`.

## Sauvegarde

`Sauvegarde.Partie.volReed` (état, maison ; `VolReed.Etat` : Aucun, AVoler, Reussi, Annule, ARamener, Livree — ajouter à la fin) ; en
cours : la voiture revient, fermée, devant sa maison (à revoler), avec un habitant témoin près d'elle (le même tirage que `Confier` ; un
seul à la fois, retiré par « tout recommencer » ; mission finie, il reste et fait sa vie) ; réussi : la voiture de décor de cette maison est cachée. `Dette.Instantane` : 7e valeur = effacée par les Reed.

## Pas encore

- Le shérif qui arrive après l'appel d'un témoin.
- Un geste du joueur pendant qu'il force (seulement l'anneau).

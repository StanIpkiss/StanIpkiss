# Les Reed effacent la dette : leur ramener une voiture

Relu le 2026-11-29 (**mission refaite simple**) ; avant : 2026-11-18, 2026-11-17, 2026-11-14 (création). Codé, compile ; **pas vu en jeu**.
Validé avec Benjamin le 2026-11-14 (`ClansMecaniques.md` bloc ★) : les Reed effacent la dette du joueur contre une voiture. **Refaite le
2026-11-29** (Benjamin : « la seule voiture utilisable c'est le pick-up, utilise-le ; il faudra juste prendre la voiture et la ramener aux
Reed ; pas de vol où un PNJ ne doit pas nous voir, on reste simple ») : plus de voiture de décor à voler, plus de portière à forcer, plus
de témoins ni de perte chez les Fox. Quand les vrais assets arriveront : une autre voiture (`voitureMissionReed`).

## Le contrat des Reed (codé le 2026-11-29 ; compile, pas vu en jeu ; `Scripts/Clans/ContratReed.cs`)

`ContratReed` (posé tout seul dans les scènes de la dette) : `Accepter` (la carte « reed_confient_vol », libellé « Les Reed confient
leur contrat » ; grisée si les Fox ont un contrat : Possible `contrat_clan_libre`) → la voiture confiée (`VolReed.Confier`) et deux
objectifs « Livrer les caisses d'armes des Reed », « Ramener les pièces de la casse aux Reed » (leurs missions : à faire ; [F8] les marque
faites) ; `ServiceReussi(ServiceReed)` (la voiture prise par le chef en est un) ; les 3 faits : **la dette est effacée**
(`Dette.EffacerParReed`) et le bilan Reed **+`gainContratClans` (15) au total**, comme les Fox (2026-11-29, Benjamin : « faut que les
deux soient pareils, donc les Reed 15 » ; raté : la part des services faits ; `gainReedParService` n'est plus utilisé) ; `Annuler` (carte « annuler_contrat_reed ») : Reed
−`perteAnnulerContrat` (10), objectifs retirés, voiture retirée ; la date (`joursContratClans`, 3 jours) passée : raté, Reed
−`perteReedParServiceManque` (10) par service manquant (et + les faits) ; la dette payée autrement : annulé sans perte. Sauvé :
`Sauvegarde.Partie.contratReed` (relu avant la voiture). Dialogue du chef mis à jour (`DialoguesContratCommun`) : son offre (« Rends-nous
trois services d'ici trois jours… »), « Commence par une voiture… ; on a aussi des caisses à livrer et des pièces à récupérer à la
casse », plus de « vas-y la nuit », la voiture prise (« Finis le reste, et les Hill n'entendront plus parler de ta dette ») ; dans son
menu : « Je veux arrêter notre accord. ». [F8] > Missions : le contrat, ses 3 services (fait d'un clic), accepter, annuler.

### Les deux livraisons (codées le 2026-11-29 ; compile, pas vues en jeu)

`LivraisonClan` (`Scripts/Clans/LivraisonClan.cs`, réutilise le déménagement : `DemenagementFox` devient une livraison réutilisable,
`Configurer(…, fini, enCours)`) : des objets portés (ObjetTransportable) posés en grille dans une zone de départ, une zone de dépôt
jaune à l'arrivée (objectif « … · 2 / 4 », boussole), une personne qui peut attendre là ; tout livré → le service compte ; le contrat
arrêté → tout est retiré. Les zones : là où rien ne gêne (`ZonesLibres.Autour` : en spirale autour d'un point, 4 × 4 m puis plus petit ;
devant une maison : `ContratFox.ChercherZone`).
- **Les caisses d'armes** : `caissesArmesReed` (4 × `CaisseArmes`) posées devant le chef, à sa droite ; à livrer devant une maison du
  quartier au hasard (zone sur sa pelouse) où attend **l'acheteur** `acheteurArmesReed` (**Russ Calloway**, vrai personnage, dialogue de
  base : « Vous venez de la part des Reed ? Posez les caisses là, sur la pelouse. » / livré : « Tout est là. Dites aux Reed que je suis
  content. », condition `armes_reed_livrees`).
- **Les pièces de la casse** : `piecesCasseReed` (moteur, 2 roues, portière : `MoteurCasse`, `RoueCasse`, `PortiereCasse`) posées à la
  « Casse auto » ; à rapporter dans une zone près du chef, à sa gauche.
- Prefabs provisoires (Prefabs/Objets, à remplacer par les vrais assets) et acheteur : créés par « TOUT LANCER : ramener la voiture aux
  Reed » (`PreparerReed`, réglages remplis s'ils sont vides). Le domaine : le chef des Reed, sinon l'objet « Domaine des Reed ».
- (2026-11-29, « il n'y a que 2 pièces sur 4 ») les 2 roues traversaient le sol : un MeshCollider pas convexe est ignoré par la
  physique d'un Rigidbody. Corrigé : `ObjetTransportable` rend ses MeshCollider convexes en apparaissant, et le prefab `RoueCasse` est
  réparé (`ReparerCollidersTransportables`, au lancement de l'essai des Reed).
- Sauvegarde : dans `contratReed`, après les services, chaque livraison (ses objets : état, place ; sa zone ; l'acheteur).
- [F8] > Missions > Reed : « Aux caisses », « À l'acheteur », « Aux pièces », « Zone des pièces » ; « Armes : fait » / « Pieces : fait ».

### La décision

Benjamin : les Reed, c'est « comme les Fox : un échange de services » contre la dette ; la dette est effacée **à la fin, une fois les 3
services faits** (en attendant, les échéances des Hill continuent). Les 3 services : **ramener la voiture** (ci-dessous), **livrer des
caisses d'armes** (les charger au domaine des Reed, les livrer à un acheteur dans une zone jaune), **ramener des pièces de la casse**
(de la « Casse auto » au domaine des Reed). **Un seul contrat à la fois** (Benjamin, 2026-11-29) : contrat en cours chez les Fox → le
choix « Les Hill me tiennent avec ma dette » des Reed est grisé ; pour changer : annuler chez le patron des Fox (statut perdu chez eux,
services perdus) ; et inversement chez le chef des Reed. **Durée : 3 jours** pour les 3 services (comme les Fox).

## Le déroulé (`Scripts/Clans/VolReed.cs` ; le nom interne et les cartes de dialogue ne changent pas : le dialogue du chef reste branché)

1. **Le chef des Reed** (prefab `ChefReed`, son dialogue `ChefDesReed`, à leur ranch du désert) : le joueur lui demande de l'aide pour sa
   dette ; son dialogue fait « **Les Reed confient le vol d'une voiture** » (`reed_confient_vol` ; possible s'il a encore une dette
   envers les Hill, pas rachetée, et rien en cours).
2. **La voiture** (`VolReed.Confier`) : le prefab `ReglagesRanch.voitureMissionReed` (le **pick-up 4x4** ; rempli tout seul à
   l'ouverture de l'éditeur s'il est vide) est **posé dans l'allée** d'une maison du quartier résidentiel tirée au hasard (repère du lot
   (5, 0, 6,8), le nez vers la maison), ouvert : on monte dedans normalement. Console : « la voiture est devant la maison N ».
3. Objectif **« Récupérer la voiture »** (boussole : la voiture) : coché quand il monte dedans.
4. Objectif **« Ramener la voiture au chef des Reed »** : un **anneau jaune** au sol à `distancePlaceChefReed` (7 m) devant le chef,
   rayon `rayonPlaceChefReed` (3,5 m) (boussole : la place, ou la voiture s'il en est descendu ailleurs). Garée dedans et descendu :
   **livrée** (objectif coché) ; le chef **vient vers le joueur** (CorpsPnj) et **lui parle** ; dans son dialogue « **Les Reed prennent
   la voiture** » (`reed_prennent_voiture`) → **toute la dette est effacée** (`Dette.EffacerParReed`), **Reed +`gainReedVolVoiture`** (5).
   La voiture reste chez eux : on ne la conduit plus (`Vehicule.HorsService`). Repartir avec avant : de nouveau « à ramener ».
5. La dette payée ou rachetée par les Fox avant : la mission est **annulée** (objectifs retirés, la voiture retirée si personne n'est dedans).
6. Le chef se trouve par son dialogue (`dialogueChefReed`, « ChefDesReed ») : son `DialoguePnj`, sinon (pas encore parlé) sa fiche.

## Dans les dialogues (catégorie « Les Reed », inchangé)

« Selon le vol pour les Reed… » : Rien demandé / Voiture à voler (= à récupérer) / Voiture volée, pas encore ramenée / Voiture garée devant
le chef / Dette effacée ; Si… « Les Reed peuvent effacer sa dette » (`vol_reed_possible`) ; « Selon la dette… » : Effacée par les Reed.
Les textes sont ceux de Benjamin (à relire s'ils parlent encore de « voler »).

## Essayer

- **« TOUT LANCER : ramener la voiture aux Reed »** (onglet Tester, « Missions des Reed ») : le petit quartier d'essai
  (`DemenagementContrat.unity`) avec le chef des Reed au bout ouest de la rue (x −38, l'anneau sur la rue) et la mission ; la dette reste
  aux Hill ; John est amené devant le chef (`EssaiDemenagementContrat`, mode Reed).
- **[F8] > Missions > Reed** : l'état ; le chef confie la mission ; aller au chef, à la voiture ; garer devant le chef ; le chef la prend ;
  tout recommencer. Et dans « Aller » : « Ranch des Reed (le chef) ».
- L'inspecteur de « Vol pour les Reed » (`VolReedEditeur`) : les mêmes étapes.

## Réglages (`ReglagesRanch` > « Les Reed »)

`voitureMissionReed` (le pick-up 4x4), `gainReedVolVoiture` 5, `dialogueChefReed`, `distancePlaceChefReed` 7, `rayonPlaceChefReed` 3,5.
Plus utilisés depuis le 2026-11-29 (gardés) : `perteFoxVolVoitureVu`, `tempsForcerJour`, `tempsForcerNuit`, `temoinsVolReed` ;
`VoitureVolee.cs` (la voiture de décor à forcer) n'est plus appelé.

## Sauvegarde

`Sauvegarde.Partie.volReed` : état, maison, puis la voiture (position en cm, rotation) ; à récupérer : elle revient devant sa maison ; à
ramener ou livrée : là où elle était (livrée : de nouveau « à ramener », le chef revient) ; réussie : chez les Reed, inutilisable. Une
partie d'avant (2 valeurs) : devant sa maison. La sauvegarde des véhicules conduits la laisse (`VolReed.EstSaVoiture`).
`Dette.Instantane` : 7e valeur = effacée par les Reed.

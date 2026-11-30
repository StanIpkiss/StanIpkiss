# Le téléphone de John

Relu le 2026-11-29 (employés des boutiques : contacts et messages du racket) ; 2026-11-27 (message du 2e pâturage) ; 2026-11-18 (création, tranche jouable étape 2 ; puis, le même jour : message au lieu d'un appel, icônes, interactif). Codé,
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
  dialogue, centré, ne le recouvre pas). En haut, le jour et l'heure (« Mercredi · 14:20 », 2026-11-18). Pages : **Accueil** ( les icônes Tâches — liste cochée sur fond ambre — et Contacts —
  silhouette sur fond bleu —, une pastille rouge sur Contacts s'il y a un message non lu), **Tâches** (`Objectifs.Taches` ; 2026-11-18,
  Benjamin : « que le joueur puisse gérer ses tâches comme bon lui semble » : chacune a un **interrupteur** ; allumé (vert), elle est
  **suivie** : écrite à gauche de l'écran et marquée sur la boussole à son lieu ; éteint (gris, texte grisé), seulement dans le
  téléphone ; un clic sur la ligne bascule ; sauvé, voir `UI.md` « Tâches suivies »), **Contacts** (Stanley : rond et initiale, pastille), **Conversation** (les bulles ; lue à l'ouverture). Flèche de retour en haut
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

## Les messages de la banque (2026-11-18)

Contact **« Hill National Bank »** (`ContactBanque`) : un message à chaque échéance manquée (voir `Dette.md`, « Le retour d'une échéance
manquée »). Clé `banque_retard|semaine|manqué|pénalité|à payer|jour limite` (les chiffres y sont gardés, sauvés avec les messages) ; ses
trois bulles sont écrites par le code (`BullesRetardBanque`), pas dans l'éditeur de dialogues.

## Les employés (2026-11-25)

`TelephoneJoueur.Contacts` : Stanley, la banque, puis **chaque employé recruté** (son `Nom`) ; renvoyé ou démissionnaire, il n'y est plus (ses anciens
messages reviennent s'il est repris). La page se refait quand la liste change ; au-delà de 6 contacts, les lignes se serrent. Message « les Hill volent »
d'un employé : clé `vol_hill|nom|jour|loyal|bêtes`, bulles par le code (`BullesVolHill`) ; qui l'envoie : `VolDeBetes.md`, « Prévenir ».

## Les employés des boutiques (2026-11-29)

Benjamin : « les messages, je t'ai dit que ça va dans le téléphone ; quand on recrute un employé, on a le contact ; je ne veux pas juste
un message en interface, je veux un message dans les messages des contacts ». `Contacts` : aussi **chaque employé d'une boutique du
joueur** (`CommerceAVendre.Equipe` des commerces achetés, pas en route ; le commerçant d'origine compris). Messages du racket
(`RacketClan.Prevenir`) : `EnvoyerBoutique(employé, sorte, clan, montant)`, clé `boutique|nom|numéro|sorte|clan|montant` (le numéro
rend chaque message unique), bulles par le code (`BullesBoutique`) : « arrivent » (le clan est là, joueur loin), « caisse » (ils ont
vidé la caisse : combien), « part » (la part de la semaine prise : combien), « arme » (il les a fait partir). Sauvés avec les autres
messages. **Règle : un PNJ qui prévient le joueur lui écrit sur le téléphone, jamais une ligne à l'écran.**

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

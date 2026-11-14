# La dette envers les Hill (la banque)

Relu le 2026-11-13 (création, demande de Benjamin). Codé, compile ; pas vu en jeu.

## L'idée (validée, `ClansMecaniques.md` bloc ★)

Le joueur commence avec la **dette de Stanley envers les Hill** : **4 800 $**, une **échéance de 1 600 $ par semaine**, donc **3 semaines**
(chiffres calés le 2026-11-13 sur le revenu de son tableau Google : 1re semaine ≈ 2 590 $ nets, journée de 15 min). Il paie **à la
banque**, et **choisit** de payer ou non. Payer plus est possible.

## Les classes

- **`Dette`** (`Scripts/Clans`) : posée toute seule (objet « Dette envers les Hill ») dans les scènes de `ReglagesRanch.scenesAvecDette`
  (par défaut `CartePrincipale` ; ni le tutoriel, ni le bac à sable). Une seule pour la partie (comme l'argent).
  - **La semaine** = `joursParSemaine` jours de jeu (`Temps.Jour`) : semaine 1 = jours 1 à 7. L'échéance se paie **avant la fin du
    dernier jour** : le passage au jour suivant (dormir) clôt la semaine.
  - **Échéance manquée** (décidé le 2026-11-13) : ce qui n'est pas payé passe sur l'échéance suivante, **plus une pénalité** de
    `penaliteRetard` % du manque, **ajoutée à la dette** (et à l'échéance suivante). Pas de changement de notoriété. Les **saisies de
    bêtes** par les Hill : une étape à part, pas encore.
  - **Objectif** (`Objectifs`, clé `dette_hill`) : « Payer la banque » tant que l'échéance de la semaine n'est pas payée ; coché quand
    elle l'est (il revient la semaine suivante) ; croix rouge si elle est manquée, puis l'objectif de la nouvelle semaine 3,5 s après.
  - API : `Existe`, `Restant`, `Finie`, `ResteCetteSemaine`, `EcheancePayee`, `Retards`, `JourLimite` ; `Payer(montant)` (borné à la
    dette ; faux et rien de pris s'il n'a pas assez), `PayerEcheance()`, `ToutRembourser()`. Chaque paiement est noté dans le suivi de
    partie (« Banque : dette des Hill ») ; il pèse sur le bilan de la journée.
  - **Essayer** (en Play, clic droit sur le composant) : « Essai : passer à la semaine suivante » (l'horloge saute au premier jour de la
    semaine suivante), « Essai : donner 2 000 $ ». L'état se lit dans l'inspecteur.
- **Prefab `Banquier`** (`Prefabs/NPC`, **Ranch > PNJ > Créer le prefab Banquier**, `Editor/Pnj/PnjQuiParlent.cs` ; créé une fois, jamais
  écrasé) : capsule en costume gris, `VendeurMenu` (« Parler »). **Tout passe par SON dialogue** (Benjamin, 2026-11-13 : « quand il y a
  un dialogue, tout se fait dans le système dialogue » ; il écrit ses textes) : sans dialogue, [E] ne fait rien. Un guichet codé (texte
  et choix écrits dans le code) a existé quelques heures et a été retiré à sa demande : ne pas le refaire. **À poser dans la HILL
  NATIONAL BANK** (Benjamin).

## Dans les dialogues (éditeur « Ranch > Dialogues », catégorie « La dette »)

- **Selon la dette…** (la plus simple, 2026-11-13) : une carte, quatre sorties : Dette remboursée / En retard (une échéance manquée pas
  encore rattrapée, `Dette.EnRetard`) / Échéance de la semaine due / Échéance payée.
- **Si…** : « La dette des Hill est remboursée » (`dette_finie`), « L'échéance de la semaine est payée » (`echeance_payee`), « Le joueur
  a de quoi payer l'échéance » (`peut_payer_echeance`), « Le joueur a déjà manqué une échéance » (`echeance_manquee`).
- **Faire…** : « Payer l'échéance de la dette » (`payer_echeance`), « Rembourser … $ de la dette » (`rembourser_dette`), « Rembourser
  toute la dette » (`tout_rembourser`). Elles paient sans rien dire : la réponse du banquier, c'est la carte Réplique qui suit.
- **Choix grisés** (2026-11-13) : un choix relié directement à une carte Faire… est grisé quand le joueur ne peut pas en faire les actions
  (`ActionDialogue.Possible` : `peut_payer_echeance`, `peut_rembourser`, `peut_tout_rembourser` ; « Prendre … $ au joueur » →
  `argent_min`). Voir `UI.md` (MenuDialogue).
- **Choix cachés** (2026-11-13) : quand le paiement n'a plus de sens, le choix disparaît (`ActionDialogue.Visible`) : « Payer
  l'échéance » si celle de la semaine est payée (`echeance_a_payer`) ; « Rembourser … $ » et « Rembourser toute la dette » s'il n'y a
  plus de dette (`dette_a_payer` : payée, et plus tard rachetée par les Fox).
- **Mots @** : `@DetteRestante`, `@Echeance` (reste à payer cette semaine), `@JourLimite` (montants écrits « 4 800 », `Dette.Montant`).

## Réglages (`ReglagesRanch` > « Dette envers les Hill (banque) »)

`detteDepart` 4 800, `echeanceParSemaine` 1 600, `joursParSemaine` 7, `penaliteRetard` 10 %,
`scenesAvecDette` { CartePrincipale }.

## Sauvegarde

`Sauvegarde.Partie.dette` (restant, à payer cette semaine, payé, semaine, retards ; relu après l'horloge). Vide (ancienne sauvegarde) :
la dette commence à la semaine du jour sauvé, sans retard. La carte principale n'a pas encore de `Sauvegarde` : la dette repart à
chaque Play.

## Rachat par les Fox

`Dette.Racheter()` (par `ContratFox.Racheter`, `ContratFox.md`) : dette envers les Hill à 0, `Rachetee`, l'objectif « Payer la banque »
se COCHE (2026-11-13, Benjamin : un retour au joueur qu'il ne doit plus rien aux Hill) ;
« Selon la dette… » → sortie « Rachetée par les Fox » ; les paiements disparaissent des choix.

## Pas encore

- Les **saisies de bêtes** (2e conséquence d'un retard) ; ce que la dette payée ouvre (prêt de la banque ?).
- Les **sorties Reed et Fox** : faites (`ContratFox.md` : rachat ; `VolReed.md` : `Dette.EffacerParReed`, `EffaceeParReed`, 7e valeur
  sauvée, sortie « Effacée par les Reed » de « Selon la dette… »).
- Un vrai banquier habillé et son dialogue (Benjamin) ; l'intérieur de la banque.

# La dette envers les Hill (la banque)

Relu le 2026-11-18 (objectif avec montant et jour) ; avant : 2026-11-13 (création, demande de Benjamin). Codé, compile ; pas vu en jeu.

## L'idée (validée, `ClansMecaniques.md` bloc ★)

**Rééquilibrée le 2026-11-18** (Benjamin : « les jours doivent durer 15 minutes, réduire la dette pour que ça reste réalisable ») : le
playtest a montré qu'une semaine se joue en ~50 min (journée de 12 min, la nuit sautée en dormant), pas 105 comme le tableau le
supposait ; revenu mesuré ~17 €/min net la 1re semaine. Journée remise à **15 min** (`minutesParJour`) → ~66 min de jeu par semaine
(6 h – 21 h) → ~1 100 € ; **échéance 1 000 $ / semaine, dette 3 000 $** (3 semaines). Le tableau Google (onglet Rythme, B11) compte encore
la journée entière (15 min) : à corriger avec Benjamin (minutes réellement jouées par jour).

Avant : le joueur commençait avec la **dette de Stanley envers les Hill** : **4 800 $**, une **échéance de 1 600 $ par semaine**, donc **3 semaines**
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
  - **Objectif** (`Objectifs`, clé `dette_hill`) : « Payer la banque : 1 600 $ avant dimanche » (2026-11-18 : ce qui reste à payer
    cette semaine et le nom du dernier jour, le jour 1 étant un lundi ; réécrit après un paiement partiel ; aussi sur le téléphone,
    `Telephone.md` ; son lieu sur la boussole : le bâtiment « HILL NATIONAL BANK », `Objectifs.Placer`) tant que l'échéance de la semaine n'est pas payée ; coché quand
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

## Le retour d'une échéance manquée (2026-11-18, Benjamin : « je n'ai aucun feedback de la dette ! »)

La semaine passe en dormant : sous l'écran noir du bilan de la nuit, jeu en pause, la croix rouge s'effaçait sans être vue. Désormais
`FinirSemaine` note le retard (`retardsANotifier`) et **`NotifierRetards` attend que le jeu reparte** (bilan fermé, `Time.timeScale` > 0,
1 s de jeu après, hors chargement) : la tâche prend la **croix rouge « Échéance manquée »** puis, 3,5 s après, revient avec le nouveau
montant ; et la **HILL NATIONAL BANK envoie un message** au téléphone (`TelephoneJoueur.CleRetardBanque` : bips, icône qui bat, contact
« Hill National Bank ») : « Votre échéance n'a pas été payée : 1 600 $ manquants. » / « Pénalité de retard : 160 $, ajoutée à votre
dette. » / « À payer avant dimanche : 3 360 $. » (textes dans le code, traduits ; les chiffres sont gardés dans la clé du message, sauvée).

## Réglages (`ReglagesRanch` > « Dette envers les Hill (banque) »)

`detteDepart` 3 000 (avant : 4 800), `echeanceParSemaine` 1 000 (avant : 1 600), `joursParSemaine` 7, `penaliteRetard` 10 %,
`scenesAvecDette` { CartePrincipale }.

## Sauvegarde

`Sauvegarde.Partie.dette` (restant, à payer cette semaine, payé, semaine, retards ; relu après l'horloge). Vide (ancienne sauvegarde) :
la dette commence à la semaine du jour sauvé, sans retard. La carte principale n'a pas encore de `Sauvegarde` : la dette repart à
chaque Play.

## Rachat par les Fox

`Dette.Racheter()` (par `ContratFox.Racheter`, `ContratFox.md`) : dette envers les Hill à 0, `Rachetee`, l'objectif « Payer la banque »
se COCHE (2026-11-13, Benjamin : un retour au joueur qu'il ne doit plus rien aux Hill) ;
« Selon la dette… » → sortie « Rachetée par les Fox » ; les paiements disparaissent des choix.

## Les saisies (validées le 2026-11-13, codées le 2026-11-29 ; compile, pas vues en jeu)

Benjamin : « appliquer les saisies dans la carte principale » ; une saisie se passe **comme un vol** (son choix 3) : payer, se battre,
laisser faire. `manquesDeSuite` compte les échéances manquées DE SUITE (une semaine payée le remet à 0 ; sauvé : 8e valeur) ; dès la 2e,
**une saisie par semaine manquée** (`VolsDesHill.DemanderSaisie`) : les Hill viennent en journée (`heuresVolBetes`, une tentative par jour
si la route manque) prendre **la bête la plus chère** du joueur (`VolsDesHill.LaPlusChere`, valeur = prix d'achat adulte, sinon veau),
avec le vol de bêtes (`VolDeBetes.Visee` : une seule bête, cette bête-là, même sous le troupeau minimum d'un vol). **Partis avec elle :
sa valeur est retirée de la dette** (`Dette.RetirerSaisie` ; et de ce qui reste à payer cette semaine si elle dépasse le reste) ; payés
ou repoussés : rien. Saisies en attente et saisie en cours : sauvées (`volsHill`, 4e valeur ; une saisie en cours revient par la route).
Essai : « TOUT LANCER : la saisie des Hill » (la scène du vol complet, la dette en plus) ; [F8] > Missions > Hill : « Semaine suivante
sans payer », « Saisie maintenant ».

## Pas encore

- Ce que la dette payée ouvre (prêt de la banque ?).
- **Pas de message de la banque** pour une saisie ou un vol des Hill (Benjamin, 2026-11-29 : « n'ajoute aucun message de la banque par
  rapport au vol de bêtes des Hill ») : le joueur le découvre quand ils arrivent (ou par un employé qui le prévient).
- Les **sorties Reed et Fox** : faites (`ContratFox.md` : rachat ; `VolReed.md` : `Dette.EffacerParReed`, `EffaceeParReed`, 7e valeur
  sauvée, sortie « Effacée par les Reed » de « Selon la dette… »).
- Un vrai banquier habillé et son dialogue (Benjamin) ; l'intérieur de la banque.

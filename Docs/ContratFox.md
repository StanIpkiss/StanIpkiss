# Le contrat des Fox (rachat de la dette)

Relu le 2026-11-28 (service « Livrer 6 œufs aux résidences » codé) ; avant : 2026-11-18 (lieux des tâches du bureau) ; avant : 2026-11-17 (audit : objectif de la secrétaire raté à l'échéance ; retour du bureau limité à `retourMax` ; puis l'aller à `allerMax`) ; avant : 2026-11-13
(création, demande de Benjamin ; puis le service de l'habitant). Codé, compile ; le rachat vu en jeu. Restent les
livraisons (œufs, bête).

## Le contrat commun (décidé et codé le 2026-11-29 ; compile, pas vu en jeu)

**Codé** : `ContratFox.Racheter` ACCEPTE le contrat sans racheter (la carte garde son nom « fox_rachetent_dette », libellé « Les Fox
acceptent le contrat ») ; durée `joursContratClans` (3) ; `Remplir` rachète la dette (`Dette.Racheter`) ; `ContratFox.Annuler`
(carte « Annuler le contrat des Fox », `annuler_contrat_fox`) : Fox −`perteAnnulerContrat` (10, après la conversation), objectifs,
habitants, affaires et déménagement retirés, argent porté perdu, état `Annule` (l'offre revient). Un seul contrat à la fois :
`ContratsDesClans.Libre` ; l'offre se montre (`rachat_possible` = `PeutProposer`) mais le choix est GRISÉ (Possible
`contrat_clan_libre`) si les Reed ont un contrat. Dialogue du patron mis à jour (`DialoguesContratCommun`, copie d'avant dans
`Sauvegardes/Dialogues-avant-contrat-commun/`) : son offre (« Rendez-moi quelques services d'ici trois jours, et je rachète votre dette
aux Hill… »), sa réplique à la remise de l'argent (« J'ai racheté votre dette aux Hill… »), et sous « Vous me devez encore des services »
deux choix : « Je m'en occupe. » / « Je veux annuler notre accord. ». [F8] : accepter, annuler.

### La décision

Benjamin : « la dette effacée à la fin, une fois les services faits ; fais la même chose pour les Fox aussi, c'est mieux » : les Fox ne
rachètent plus la dette au début ; ils promettent de la racheter, le joueur fait les services, et la dette envers les Hill est rachetée
**à la fin**, quand tous sont faits (en attendant, les échéances des Hill continuent). Même forme que le contrat des Reed (`VolReed.md`).
**Un seul contrat à la fois** (Benjamin, 2026-11-29, choix 1) : tant qu'un contrat est en cours chez un clan, l'autre refuse (son
choix « aidez-moi pour ma dette » est grisé) ; pour changer, le joueur retourne voir **le patron des Fox** (chez les Reed : leur chef) et
**annule** le contrat : statut perdu chez ce clan (−10 proposé), les services faits ne comptent plus.
**Durée : 3 jours** (Benjamin, 2026-11-29 : « 8 semaines c'est beaucoup trop, on peut le faire à 3 jours, les missions sont rapides à
faire »), pour les Fox comme pour les Reed.

## L'idée (validée, `ClansMecaniques.md` bloc ★)

Les Fox **rachètent la dette** du joueur aux Hill. En échange il leur doit **6 services avant 8 semaines**, dans l'ordre qu'il veut.
Chaque service **pas fait à la date** : **Fox −10**. Pas d'interdiction ni de minuteur de plus : les terres des Fox suivent son statut
chez eux (agence, `Clans.md`). Chaque service fait : **Fox +3, Hill −1, Reed −1** (barème, accepté le 2026-11-13).
**Le total à la fin** (2026-11-29, Benjamin : « on n'a aucun feedback à la fin ; au lieu d'ajouter des points à chaque tâche, affiche le
total à la fin des missions ») : plus rien à chaque service ; quand le contrat est **rempli** (argent remis au patron, ou dernier service
sans argent) ou **raté** à la date, `BilanDuContrat` applique UNE fois : Fox **+`gainContratClans` (15) au total** (2026-11-29,
Benjamin : « faut que les deux soient pareils », Fox et Reed ; raté : la part des services faits) − 10 × manqués, Hill −1 × faits,
Reed −1 × faits, **après la conversation en cours** (barres du statut l'une après l'autre : Fox, Hill, Reed) ; console « bilan ».

## Les classes

- **`ContratFox`** (`Scripts/Clans`) : posé tout seul (« Contrat des Fox ») dans les scènes de la dette (`scenesAvecDette`).
  - États : `Aucun`, `EnCours`, `Rempli`, `Rate` ; `Donnes` (la secrétaire a donné les services) ; `faits` (un par service).
  - `Racheter()` (dialogue du PATRON ; seulement s'il reste une dette envers les Hill et pas de contrat : `PeutRacheter`) :
    `Dette.Racheter()` (dette Hill à 0, `Dette.Rachetee`, l'objectif « Payer la banque » disparaît sans coche), contrat `EnCours`,
    un service par entrée de `servicesFox`, `jourLimite` = aujourd'hui + `semainesContratFox` semaines − 1. Objectif **« Parler à la
    secrétaire des Fox »** (2026-11-13, Benjamin : « le joueur peut oublier, partir ») : coché quand elle donne les services.
  - `DonnerServices()` (dialogue de la SECRÉTAIRE, 2026-11-13, Benjamin : « il parle à la secrétaire et elle lui dit ce qu'il faut
    faire ») : **un objectif par service, avec son nom** (Benjamin : « n'affiche pas 0/6, affiche chaque mission ») ; clés
    `contrat_fox_<n>`. Le joueur choisit celles qu'il suit dans le téléphone (2026-11-18, `Telephone.md`). **Lieux sur la boussole**
    (2026-11-18, `AjouterAuBureau`) : « Parler à la secrétaire » et « Voir la secrétaire pour les missions » → **la secrétaire
    elle-même** (`LieuDuBureau` : le PNJ dont le nom contient « Secretaire », sinon le « PosteSecretaire » de l'agence, sinon l'objet
    « FOX REALTY ») ; corrigé le 2026-11-29 (Benjamin : « FOX REALTY me spawn au General Store » : c'était la BOUTIQUE de Main Street,
    pas l'agence près de la villa) ; les
    services n'ont pas encore de lieu (quelle maison : à décider).
  - `ServiceReussi(genre?)` : le premier service pas fait (de cette sorte) est fait, son objectif se coche ; tous faits = `Rempli`
    (ou l'argent à rapporter d'abord) ; les statuts : au bilan de la fin (ci-dessus).
  - Le jour de jeu dépasse `jourLimite` : `Rate`, croix rouge sur chaque service pas fait, Fox −`perteFoxParServiceManque` × manquants.
    Services jamais donnés : c'est « Parler à la secrétaire des Fox » qui prend la croix (avant le 2026-11-17, il restait affiché).
- **`ServiceFox`** = une MISSION (nom = l'objectif, `GenreServiceFox` : Habitant, Oeufs, Bete ; `nombre` de fois ; `quantite` à chaque
  fois) : la liste `ReglagesRanch.servicesFox`. Une mission à faire plusieurs fois = **un seul objectif « nom · 0 / 2 »** (Benjamin,
  2026-11-13 : « deux missions pareilles, raccourcis-les ») ; le « · » laisse le nom se traduire seul. Par défaut (noms provisoires,
  traduits dans anglais.txt) : faire payer des habitants ×2, livrer 6 œufs aux résidences ×2, livrer des bêtes aux Fox ×2 (6 services).
  `faits` = un booléen par service, rangés mission par mission (`MissionDe`).
- **`Dette`** : `Racheter()`, `Rachetee` (sauvé : 6e valeur de `Dette.Instantane`).

## Dans les dialogues (catégorie « Les Fox »)

- **Faire…** : « Les Fox rachètent la dette du joueur » (`fox_rachetent_dette`, chez le PATRON ; choix CACHÉ quand le rachat n'a plus de
  sens) ; « **Donner les services des Fox au joueur** » (`donner_services_fox`, chez la SECRÉTAIRE ; caché une fois donnés) ;
  « Service des Fox : réussi » (`service_fox_reussi` ; caché sans service à faire) — derrière le choix qui réussit (l'habitant…).
- **Si…** : « Le joueur doit encore des services aux Fox » ; « La secrétaire a déjà donné les services des Fox ».
- **Selon le contrat des Fox…** : Pas de contrat / Services en cours / Contrat rempli / Contrat raté. **Selon la dette…** a une sortie de
  plus : **Rachetée par les Fox**.
- **Mots @** : `@ServicesFaits`, `@ServicesDus`, `@ServicesRestants`, `@JourLimiteFox`.
- Les statuts au moment du rachat (s'il y en a) : avec les cartes « Changer le statut… » dans le dialogue (rien d'automatique).

## Réglages (`ReglagesRanch` > « Contrat des Fox (rachat de la dette) »)

`servicesFox` (la liste), `semainesContratFox` 8, `perteFoxParServiceManque` 10, `gainFoxParService` 3, `perteHillParServiceFox` 1,
`perteReedParServiceFox` 1, `statutRendezVousToujours` 20, `statutRendezVousRefuse` −20.

## Sauvegarde

`Sauvegarde.Partie.contratFox` (détail : voir le service de l'habitant plus bas). Pas de `Sauvegarde` dans la carte principale pour
l'instant.
## Le patron des Fox (2026-11-13, Benjamin : « pas à la secrétaire de gérer ça : le joueur va parler au patron, dans son bureau »)

- **Prefab `PatronFox`** : **Ranch > PNJ > Créer le prefab PatronFox** (`Editor/Pnj/PnjQuiParlent.cs`, comme le Banquier : capsule,
  `VendeurMenu` « Parler », créé une fois, jamais écrasé). Benjamin l'habille et fait son dialogue ; le rachat de la dette passe dans
  le dialogue du PATRON.
- **Validé** : la secrétaire = la porte (« Je pourrais rencontrer M. Fox ? ») ; le rendez-vous selon le statut chez les Fox : sous −20
  refusé ; −20 à +20 seulement s'il y a une affaire (sa dette, pas encore rachetée) ; +20 et plus toujours.
- **L'intérieur de l'agence** (provisoire, très simple, en attendant les vrais bâtiments) : dans **l'AGENCE DES FOX** (le pavillon vitré
  près de leur villa, prefab `Ville/AgenceFox` ; PAS la boutique FOX REALTY de Main Street : erreur du 2026-11-13, corrigée).
  **Ranch > Migrations > Agence des Fox : intérieur et bureau du patron (carte ouverte)** (`Editor/ConstructeurInterieurAgence.cs`) :
  retire l'intérieur posé par erreur dans FOX REALTY ; fait `Prefabs/Ville/InterieurAgenceFox` aux mesures du pavillon (22 × 16 m,
  4,2 m, origine = milieu de la façade au sol, la pièce vers −Z) ; dans le prefab AgenceFox (copie d'avant :
  `Sauvegardes/AgenceFox-avant-interieur.prefab`), remplace le bloc plein « Pavillon », la vitre « Facade » et le panneau « Porte » par
  l'intérieur (posé en (−3, 0, −4)). L'intérieur : façade vitrée avec collider, ouverture de 2,6 m à la place de la porte noire, jambages
  et bandeaux de béton ; accueil (comptoir à gauche, `PosteSecretaire`) ; cloison à z −10 jusqu'au plafond, porte du bureau à x 4 ;
  bureau du patron (`PlacePatron`) ; le toit de l'agence fait le plafond. Relançable.
- **`BureauPatron`** (`Scripts/Clans`, sur l'intérieur) : `chemin` (4 points), la pièce (`centreBureau`, `tailleBureau`, en gizmo
  orange). `Accompagner(pnj, joueur)` : le PNJ marche (glisse) jusqu'au bureau ; le joueur DANS la pièce → le PNJ refait le chemin
  jusqu'à son poste, 0,4 s après le dialogue du patron (le `VendeurMenu` posé DANS la pièce) démarre. Le joueur à plus de
  `distanceAbandon` (25 m) : le PNJ revient. Coincé au retour : la visite finit quand même après `retourMax` (20 s, message dans la
  Console), une autre visite est alors possible. L'aller et l'attente que le joueur entre : `allerMax` (60 s) au plus, puis le PNJ
  revient (message) ; intérieur désactivé en pleine visite : visite arrêtée et finie. **Plus de porte invisible** (retirée le 2026-11-13, Benjamin : « elle sert à rien » ; copie
  du prefab d'avant : `Sauvegardes/InterieurAgenceFox-avant-retrait-porte.prefab`). Le patron doit être DANS la pièce (sinon : « aucun
  PNJ qui parle dans le bureau » dans la Console ; arrivé le 2026-11-13, il était posé devant la façade).
- **Cartes** : Si… « **Le patron des Fox accepte de le recevoir** » (`patron_fox_recoit` : le tableau validé, seuils
  `statutRendezVousToujours` 20 et `statutRendezVousRefuse` −20 dans ReglagesRanch) ; Faire… « **Accompagner le joueur chez le patron des
  Fox** » (`accompagner_patron_fox`, termine le dialogue) : le PNJ à qui l'on parle emmène le joueur au bureau des Fox le plus proche.
- Ouvert : le nom du patron (Benjamin s'en occupe dans le créateur).

## Service « Faire payer des habitants » (2026-11-13, codé ; rendu jouable le 2026-11-29 ; pas encore vu en jeu)

**2026-11-29 (Benjamin : « on part là-dessus »)** : le prefab n'avait jamais été créé (personne n'était posé) et c'était une capsule
sans fiche ni dialogue. L'outil **« Habitants qui doivent de l'argent aux Fox »** (Ranch > PNJ > Créer le prefab HabitantDebiteurFox,
`PnjQuiParlent.CreerHabitantDeMission`, base commune avec ceux des œufs) fait maintenant **2 vrais habitants**, chacun son prefab, sa
fiche et son dialogue : HabitantDebiteurFox « Vern Tucker », HabitantDebiteurFox2 « Lyle Barnes » ; ajoutés à
`habitantsDebiteursFox`. Dialogue de base (créé s'il manque, Benjamin le réécrit) : Si il doit → « Vous venez pour l'argent des Fox ? »
→ « Oui. Vous leur devez @SommeDueFox. » → il paie (`habitant_paie_fox`) → « Tenez. Et dites-leur de me laisser tranquille. » / « Non,
rien. » ; Si déjà payé → « J'ai déjà payé. Laissez-moi tranquille. » ; sinon « Bonjour. ». La façon de faire pression : plus tard.
**Essai** : « TOUT LANCER : faire payer les habitants » : le quartier d'essai (`DemenagementContrat.unity`), John devant la maison d'un
débiteur, le **patron des Fox** (son prefab et son dialogue) au bout de la rue (x 36) pour lui remettre l'argent, la **secrétaire** à
côté (x 33) et un repère « FOX REALTY » pour la boussole (sans bureau du patron dans l'essai, elle ne peut pas l'y emmener : on parle au
patron directement) ; crée les habitants s'ils manquent. **« Contrat des Fox : finir toutes les missions sauf faire payer »** (en Play,
`ContratFox.EssaiFaireToutSauf`) : œufs et déménagement marqués faits, pour essayer vite la fin.

Benjamin : « il récupère la somme et doit l'emmener au **patron** ; il ne peut pas garder les sous ».
- **`DebiteurFox`** (`Scripts/Clans`) sur un PNJ : `somme` due ($, 300 par défaut, réglée sur le prefab), `Maison` (lecture). Prefab :
  **Ranch > PNJ > Créer le prefab HabitantDebiteurFox** (capsule, `VendeurMenu` « Parler », `DebiteurFox` ; jamais écrasé ; ajouté tout
  seul à `ReglagesRanch.habitantsDebiteursFox`). Un habitant = une fiche (créateur) + un dialogue ; un 2e : dupliquer le prefab, autre
  fiche, l'ajouter à la liste.
- **Une maison au hasard** (2026-11-13, Benjamin : « prends une maison au hasard pour la mission ») : quand la secrétaire donne les
  services, le contrat tire une maison DIFFÉRENTE par habitant à faire payer parmi les `Lot` du groupe « Quartier résidentiel »
  (`ContratFox.ChoisirMaisons`) et y pose l'habitant (`PoserDebiteurs` : le prefab de la liste, un différent par maison tant qu'il y en
  a), **sur le porche, devant la porte, face à la rue** (la `Porte` de la maison, sinon (−2, 0, 4) dans le lot ; au sol par rayon). Payée
  ou non : sauvé par maison ; reposé au chargement. Personne n'est posé à la main.
- Dans le dialogue de l'HABITANT (catégorie « Les Fox ») : Si… « **Il doit de l'argent aux Fox** » (`doit_aux_fox`) / « **Il a déjà
  payé les Fox** » (`a_paye_fox`) ; Faire… « **Il paie ce qu'il doit aux Fox** » (`habitant_paie_fox` ; choix caché s'il a payé ou s'il ne
  reste plus d'habitant à faire payer dans le contrat) ; mot `@SommeDueFox`. La façon de le faire payer (menace, peur, négocier…) = ses
  répliques et les cartes qui existent (Peur, statut…).
- Quand il paie : `ContratFox.Encaisser` → **son service compte tout de suite** (objectif « · 1 / 2 », statuts ; 2026-11-29, Benjamin :
  « la mission ne compte pas quand j'ai fini de parler avec le PNJ ») ; la somme est **portée pour les Fox** (`ArgentPorte`, pas dans
  `Argent`) ; sa maison est marquée payée (il ne paie qu'une fois) ; console « l'habitant de la maison N a payé ». **Rapporter l'argent
  est la DERNIÈRE étape du contrat** (2026-11-29, Benjamin : « doit s'afficher quand TOUTES les missions sont faites ») : l'objectif
  « **Voir la secrétaire pour les missions** » (texte changé le 2026-11-29 à la demande de Benjamin, avant « Rapporter l'argent au patron
  des Fox » ; c'est elle qui l'emmène au patron ; boussole : l'agence) n'apparaît que quand plus aucun service n'est dû (habitants, œufs, déménagement :
  `ArgentEnDernier`), et le contrat n'est **rempli** qu'une fois l'argent remis (`RemettreArgent`) ; sans argent porté, rempli au dernier
  service comme avant.
- La SECRÉTAIRE (services donnés) : Si « Le joueur rapporte l'argent des habitants aux Fox » → « Vous avez l'argent pour Monsieur Fox ?
  Suivez-moi » → elle l'emmène au bureau. `patron_fox_recoit` compte aussi cet argent comme une affaire.
- Le PATRON (contrat en cours) : Si argent → « Alors, cet argent ? » → « Le voilà : @ArgentFox. » → Faire… « **Le joueur remet l'argent
  des habitants au patron** » (`remettre_argent_fox`) : l'objectif de l'argent se coche (depuis le 2026-11-29, les services ont déjà
  compté au paiement).
- Date passée avec l'argent en poche : l'objectif de l'argent prend une croix, l'argent est perdu (les services manqués comptent déjà).
- Sauvegarde : `contratFox` = état, donnés, jour limite, argent porté, paiements portés, nombre de services puis un par service, puis
  (numéro de maison, payée) par habitant.
- Pas encore : comment le joueur sait QUELLE maison (il attend sur son porche ; une icône sur la carte ou la boussole : à décider).

## Service « Livrer 6 œufs aux résidences » (2026-11-28, codé, compile ; pas vu en jeu)

Validé par Benjamin : comme les habitants à faire payer (maison au hasard, habitant sur son porche, tout dans son dialogue), mais **on ne
donne que les œufs, pas le panier** : les œufs sortent du panier, le panier reste au joueur.
- **`ClientOeufsFox`** (`Scripts/Clans`) sur un PNJ : `Maison` (lecture), `Attend`, `ALivraison`. Prefab : **Ranch > PNJ > Créer le
  prefab HabitantOeufsFox** (`VendeurMenu` « Parler », `ClientOeufsFox` ; jamais écrasé ; ajouté seul à
  `ReglagesRanch.habitantsOeufsFox`). **Un vrai personnage** (2026-11-28, Benjamin : « arrête d'utiliser des personnages en blockout »
  ; sans fiche, [E] ne lançait rien) : l'outil lui fait aussi sa fiche `CreatorPersonnages/HabitantOeufsFox` (« Martha Cole », apparence
  au hasard, à retoucher dans le créateur), l'habille (`HabillagePrefab.Appliquer` : corps « Apparence », capsule cachée) et crée son
  dialogue de base `Dialogues/Graphes/HabitantOeufsFox` (Si il attend → « Ah, vous m'apportez les œufs des Fox ? » → « Les voici. »
  (grisé sans assez d'œufs) → il les prend → merci / « Pas encore. » ; Si déjà reçu → « Merci encore pour les œufs. » ; sinon
  « Bonjour. »). Fiche et dialogue créés seulement s'ils manquent ; relancer l'outil sur le prefab existant les ajoute.
  **Un nom et un look différents pour chacun** (2026-11-28, Benjamin : « c'est important ») : l'outil fait 3 habitants, chacun son
  prefab, sa fiche et son dialogue (même forme) : HabitantOeufsFox « Martha Cole », HabitantOeufsFox2 « Earl Dawson »,
  HabitantOeufsFox3 « Walt Harper » ; le contrat pose un prefab différent par maison (dans l'ordre de la liste).
- Quand la secrétaire donne les services : une maison par livraison (**3** depuis le 2026-11-28, Benjamin : « un habitant de plus » ;
  le contrat compte donc 7 services), tirée au hasard parmi les `Lot` du quartier
  **qui ne sont pas déjà pris par un habitant à faire payer** (`ChoisirMaisonsOeufs`), habitant posé sur le porche (`PoserClients`).
- Cartes (catégorie « Les Fox ») : Si… « **Il attend des œufs des Fox** » (`attend_oeufs_fox`), « **Il a déjà reçu ses œufs des Fox** »
  (`a_recu_oeufs_fox`), « **Le joueur a assez d'œufs dans ses paniers…** » (`joueur_a_oeufs_fox`) ; Faire… « **Il prend les œufs des
  Fox** » (`livrer_oeufs_fox` : caché s'il a déjà reçu ou s'il ne reste plus de livraison ; **grisé** si le joueur n'a pas assez
  d'œufs) ; mot `@OeufsFox` (la quantité de la mission, 6).
- Il prend les œufs : `quantite` œufs sortent des paniers de l'inventaire (celui en main d'abord, puis les autres), sa maison est
  marquée livrée, et **le service compte tout de suite** (`ServiceReussi(Oeufs)` : objectif « · 1 / 2 », statuts) : pas de retour au
  patron.
- Sauvegarde : `Sauvegarde.Partie.contratFoxOeufs` (maison, livrée) par livraison ; absent (ancienne partie, services donnés) : les
  maisons sont tirées au chargement.
- Console : « … attend 6 œufs (lot « … ») » à la pose, « 6 œufs livrés à la maison N » à la livraison.
- **Boussole** (2026-11-28, Benjamin : « mettre les destinations dans la boussole comme d'habitude ») : un objectif n'a qu'un lieu ;
  l'objectif des œufs vise l'habitant qui attend encore **le plus proche du joueur** (revu toutes les 0,5 s, `PlacerReperes`), et
  pareil pour « Faire payer des habitants » (le débiteur pas encore payé le plus proche).
- Nom de la mission (2026-11-28, Benjamin : dire qu'il faut 6 œufs pour CHAQUE habitant) : « Livrer 6 œufs à chaque habitant des
  résidences · 0 / 2 » (changé aussi dans `ReglagesRanch.asset`, traduit).

## Service « Aider un locataire à déménager » (2026-11-28)

Mission d'immobilier : deux maisons au hasard, le locataire et ses affaires devant l'ancienne, la zone de dépôt devant la nouvelle ;
tout déposé, le service compte. Détail, sauvegarde : `Demenagement.md` (« Sur la carte principale »).

## Retiré

- **Livrer des bêtes aux Fox** (2026-11-29, Benjamin : « ramener une bête pour les Fox, tu peux supprimer ») : retirée de
  `servicesFox` (réglages et valeurs par défaut) ; `GenreServiceFox.Bete` reste dans l'énumération (ordre sauvegardé). Le contrat compte
  maintenant **6 services** : faire payer ×2, œufs ×3, déménagement ×1. Une partie dont le contrat est déjà en cours garde son ancien
  compte : il faut un nouveau contrat (Nouvelle partie).

## Pas encore
- La façon de mettre la pression sur l'habitant (refus, menace) : à décider avec Benjamin.
- La secrétaire habillée et son dialogue (Benjamin).

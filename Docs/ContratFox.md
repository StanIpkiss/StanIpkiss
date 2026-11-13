# Le contrat des Fox (rachat de la dette)

Relu le 2026-11-13 (création, demande de Benjamin). Codé, compile ; pas vu en jeu. Première étape : le rachat et le compte des services ;
les services eux-mêmes (livrer des œufs, une bête, mettre la pression sur un habitant) viennent ensuite.

## L'idée (validée, `ClansMecaniques.md` bloc ★)

Les Fox **rachètent la dette** du joueur aux Hill. En échange il leur doit **6 services avant 8 semaines**, dans l'ordre qu'il veut.
Chaque service **pas fait à la date** : **Fox −10**. Pas d'interdiction ni de minuteur de plus : les terres des Fox suivent son statut
chez eux (agence, `Clans.md`). Chaque service fait : **Fox +3, Hill −1, Reed −1** (barème, accepté le 2026-11-13).

## Les classes

- **`ContratFox`** (`Scripts/Clans`) : posé tout seul (« Contrat des Fox ») dans les scènes de la dette (`scenesAvecDette`).
  - États : `Aucun`, `EnCours`, `Rempli`, `Rate` ; `Donnes` (la secrétaire a donné les services) ; `faits` (un par service).
  - `Racheter()` (dialogue du PATRON ; seulement s'il reste une dette envers les Hill et pas de contrat : `PeutRacheter`) :
    `Dette.Racheter()` (dette Hill à 0, `Dette.Rachetee`, l'objectif « Payer la banque » disparaît sans coche), contrat `EnCours`,
    un service par entrée de `servicesFox`, `jourLimite` = aujourd'hui + `semainesContratFox` semaines − 1. Objectif **« Parler à la
    secrétaire des Fox »** (2026-11-13, Benjamin : « le joueur peut oublier, partir ») : coché quand elle donne les services.
  - `DonnerServices()` (dialogue de la SECRÉTAIRE, 2026-11-13, Benjamin : « il parle à la secrétaire et elle lui dit ce qu'il faut
    faire ») : **un objectif par service, avec son nom** (Benjamin : « n'affiche pas 0/6, affiche chaque mission ») ; clés
    `contrat_fox_<n>`. Plus tard : le joueur choisira ceux qu'il met en avant (le téléphone).
  - `ServiceReussi(genre?)` : le premier service pas fait (de cette sorte) est fait, son objectif se coche ; statuts (gain Fox, pertes
    Hill et Reed, réglables) ; tous faits = `Rempli`.
  - Le jour de jeu dépasse `jourLimite` : `Rate`, croix rouge sur chaque service pas fait, Fox −`perteFoxParServiceManque` × manquants.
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

`Sauvegarde.Partie.contratFox` (état, donnés, jour limite, puis 1 par service fait). Pas de `Sauvegarde` dans la carte principale pour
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
  `distanceAbandon` (25 m) : le PNJ revient. **Plus de porte invisible** (retirée le 2026-11-13, Benjamin : « elle sert à rien » ; copie
  du prefab d'avant : `Sauvegardes/InterieurAgenceFox-avant-retrait-porte.prefab`). Le patron doit être DANS la pièce (sinon : « aucun
  PNJ qui parle dans le bureau » dans la Console ; arrivé le 2026-11-13, il était posé devant la façade).
- **Cartes** : Si… « **Le patron des Fox accepte de le recevoir** » (`patron_fox_recoit` : le tableau validé, seuils
  `statutRendezVousToujours` 20 et `statutRendezVousRefuse` −20 dans ReglagesRanch) ; Faire… « **Accompagner le joueur chez le patron des
  Fox** » (`accompagner_patron_fox`, termine le dialogue) : le PNJ à qui l'on parle emmène le joueur au bureau des Fox le plus proche.
- Ouvert : le nom du patron (Benjamin s'en occupe dans le créateur).

## Pas encore

- Les services en jeu : **livrer des œufs** (aux résidences), **livrer une bête** (n'importe laquelle du troupeau), **mettre la pression
  sur un habitant** (son dialogue). Question ouverte : l'argent de l'habitant est-il rapporté à la secrétaire ?
- La secrétaire habillée et son dialogue (Benjamin).

# Joueur : déplacement, interaction, mains, inventaire, argent

Dossier : `Assets/Ranch/Scripts/Joueur/` (`Joueur`, `Interaction`, `Mains`, `InventaireJoueur`, `Argent`).
Prefab : `Prefabs/Joueur/Joueur` (Joueur, Mains, Interaction, InventaireJoueur, PoseObjets, la caméra, le seau de départ).
Relu le 2026-10-16.

## Joueur — le déplacement à la première personne

- `CharacterController` obligatoire. Clavier et souris lus directement (nouveau Input System, pas d'asset d'actions).
  Touches **physiques** : `wKey/aKey/sKey/dKey` = ZQSD en AZERTY, WASD en QWERTY.
- Marche 5 m/s, sprint 8 (Maj, seulement en avançant), accroupi 2,2 (Ctrl, maintenu ou bascule : `accroupiMaintenu`),
  saut 1,1 m (Espace, temps de grâce 0,12 s après avoir quitté le sol). On ne se relève pas sous un obstacle.
- Au sol, la vitesse suit un « élan » le long de deux courbes (`courbeDemarrage`, `courbeArret`) ; changement de
  direction limité (`vitesseVirage`), demi-tour = freiner puis repartir. En l'air : `accelerationAir`.
- Caméra : balancement des pas, roulis, penché en pas de côté, champ de vision élargi en sprint, tassement à
  l'atterrissage. Animée seulement si elle est enfant du joueur et que `RegardBloque` est faux.
- Drapeaux posés par les autres systèmes :
  - `DeplacementBloque` — recalculé chaque image par `Interaction` (geste, véhicule, monture, pancarte, siège) ;
  - `RegardBloque` — mini-jeux, menus, PC, cinématiques ;
  - `TangagePorte`, `RoulisPorte`, `ChampPorte` — ce que ressent le cavalier (Cheval) ;
  - `SecousseCamera` — une bête sauvage tire sur le lasso.
- `HauteurYeux`, `Accroupi`, `ReprendreRegard()` (après une cinématique qui a tenu la caméra : le corps prend le cap
  de la caméra et repart à l'arrêt).
- Dans l'éditeur, un clic gauche recapture le curseur (sauf si `RegardBloque`).

## Mains — l'état central : « qu'est-ce que le joueur tient ? »

Une seule chose à la fois. Chaque objet du jeu décide de ce qu'il propose en lisant `Mains`.

| Champ | Contenu |
|---|---|
| `Recipient` | le seau ou la bonbonne en main ; sinon le seau de départ, où qu'il soit (`EnMain` faux) |
| `Brouette` | la brouette poussée |
| `BeteMenee` | le bœuf mené au licol (ou au lasso) |
| `PouleTenue` | la poule dans les bras |
| `Pancarte` | la pancarte qu'on lit |
| `Vehicule` | le véhicule conduit |
| `Monture` | le cheval monté |
| `Siege` | la chaise à bascule où l'on est assis |
| `Tuyau` | le tuyau de la voiture citerne |
| `MiniJeuEnCours`, `Consigne` | un geste en cours, et ses commandes en bas de l'écran |
| `MenuOuvert` | un menu de PNJ ou flottant est ouvert (la barre d'inventaire reste visible) |

- `Occupe` = `MiniJeuEnCours` ou `Recipient.Occupe` : pas d'autre interaction ni de déplacement.
- `LibererRecipient`, `LibererBrouette` : phrases prêtes pour les refus (« Range le seau [1] ou pose-le [G] »).
- Accès : `Joueur`, `Inventaire`, `CameraJoueur`.
- Erreur au lancement si `seauDeDepart` ou `inventaire` ne sont pas liés.

## Interaction — la boucle de chaque image (ordre de priorité)

1. Calcule `Joueur.DeplacementBloque`.
2. Une seule action possible : pancarte en main (« Remettre la pancarte »), au volant (« Descendre »), assis (« Se
   lever »), à cheval (consigne du cheval, « Descendre » si `PeutDescendre`).
3. [G] (`toucheLacherSeau`, si `ActionsJoueur.Poser` et pas occupé) : poser la poule (peut être refusé), sinon lâcher
   la bête menée, sinon la brouette, sinon l'`ObjetTenu` en main, sinon le récipient.
4. Rayon depuis la caméra : un `Animal` touché à moins de `porteeInspection` (10 m) affiche sa fiche ; un
   `IInteractif` à moins de `porteeInteraction` (3 m) devient la cible (filtrée par `ActionsJoueur`).
5. Poule dans les bras : seulement « [G] Poser la poule ».
6. Geste en cours : seulement sa consigne.
7. Objet à poser en main (`ObjetAPoser`) : `PoseObjets.Gerer` prend la main (sauf si on vise un rangement, pour l'y
   ranger).
8. Tuyau en main : `TuyauCiterne.GererEnMain`.
9. Rien visé et une bête menée : « [G] Lâcher X ici » ou la raison du refus.
10. Rien visé : ordre au chien si on regarde un pâturage (`porteeOrdreChien`) : « [C] Chien : mener le troupeau ici ».
11. Sinon : commerce fermé ? → `Decrire` → invite → [E] → `Interagir`.

Retrouve l'`InterfaceJeu` de la scène si le lien est perdu ; sans interface, se désactive avec une erreur.

## InventaireJoueur — 6 cases

- Touches 1 à 6 (et pavé numérique). La touche de la case en main la range (mains libres) ; une autre touche range
  l'objet en main et sort celui de sa case. `CaseEnMain`, `EnMain`, `Cases`.
- API : `CasesLibres`, `APlace`, `Contient`, `Touche(objet)`, `Possede(type)` (inventaire, rangements, employés,
  posé dans le monde), `Choisir(i)`, `Prendre(objet)` (ramassé dans le monde → case libre, en main),
  `Ajouter(objet, eclairer)` (acheté → rangé, case verte 1,5 s), `Remplacer(i, objet)` (menu d'un rangement),
  `Retirer(objet)` (posé, installé ou consommé), `Restaurer(objets, enMain)` (sauvegarde), `Annoncer(message)`.
- Fabrique `Nouveau(type, niveau)` :
  - seau, bonbonne → copie de `modeleSeau` / `modeleBonbonne` ; brouette → copie de `modeleBrouette` ;
  - panier, cigarette, lasso → copie d'un exemplaire de la scène (`Tous[0]`), sinon (éditeur seulement) du prefab ;
  - sac de graines → prefab des réglages, sinon un sac de la scène, sinon (éditeur) le prefab ;
  - le reste → `new ObjetAPoser(type, niveau)`.
- `Image(objet)` : l'image d'un `ObjetTenu`, sinon les sprites du composant (seau, bonbonne, brouette, abreuvoirs,
  râtelier) ou des réglages (abreuvoirs et mangeoires de poulailler).
- Barre visible si `ActionsJoueur.Inventaire`, pas au volant, et pas pendant un geste (sauf menu ouvert). À cheval,
  l'inventaire reste utilisable (prendre le lasso). Texte au-dessus de la barre selon l'objet (œufs du panier, kg du
  sac, aide du lasso…).
- Bloqué si les mains tiennent la pancarte, une poule ou le tuyau ; avec une bête menée, on ne peut pas sortir un
  autre objet.
- Débogage : `deboguerCases` + `casesDebogage` (type, remplissage) appliqués au lancement et à chaque modification en
  Play. `IgnorerDebogage()` : le tutoriel les coupe. `Remplir(objet, part)` (statique) : eau d'un récipient, graines
  d'un sac, œufs d'un panier ; aussi utilisé par le débogage des rangements.
- `RetrouverBarre()` : si les liens vers la barre sont perdus, retrouve l'objet « Inventaire » (Case1…Case6, Image,
  EnMain) de l'interface au lancement.

## Argent (classe statique, pas un objet de la scène)

- `Solde`, `BilanJournee` (gagné moins dépensé depuis le matin).
- `Ajouter(montant)`, `Depenser(montant)` (faux et rien dépensé s'il n'y a pas assez), `Preter(montant)` (hors
  bilan), `Restaurer(montant, bilan)`, `FinirJournee()` (rend le bilan et le remet à zéro).
- Solde de départ lu au premier usage de la partie (via `ReglagesRanch.Charges`) : `argentDepartBacASable` si la scène
  s'appelle « BacASable », sinon `argentDepart`. Repart de zéro à chaque Play.
- Affiché en haut de l'écran par `InterfaceJeu`.

# Tutoriel : John chez son père Stanley (et l'ancien tutoriel de Walt)

Dossier : `Assets/Ranch/Scripts/Tutoriel/`. Scène : `Assets/Ranch/Tutoriel.unity` (une copie de la carte principale
+ un objet racine « Tutoriel »). Générateurs : `ConstructeurTutorielCarte` (menu « Ranch > Construire le tutoriel »),
`ConstructeurTutorielHill`. Histoire : mémoire « Histoire et tutoriel ».
Relu le 2026-10-16.

Il y a **deux systèmes** dans ce dossier :
1. **Le tutoriel actuel**, celui de Stanley : `MomentTutoriel` et ses étapes, dans Tutoriel.unity.
2. **L'ancien tutoriel de Walt** : `Tutoriel` + `EtapesTutoriel.cs` + `InterfaceTutoriel`. Plus aucun générateur ne le
   pose (`ConstruireInterfaceTutoriel` n'est appelée nulle part). Ses réglages restent dans ReglagesRanch (section
   Tutoriel), ainsi que les « prix imposés » des commerces et les drapeaux statiques de `Boeuf`.

## Le tutoriel de Stanley : déroulé

Chaque moment commence quand le précédent est fini (`precedent.Terminee`). [F9] passe le moment en cours (le résultat
est réglé d'office). La boussole montre où aller et la mission.

| # | Classe (objet sous « Tutoriel ») | Ce qui se passe | Réussi quand |
|---|---|---|---|
| 1 | `CinematiqueArrivee` | Trajet en voiture (on regarde, on ne bouge pas), John descend devant la ferme ; Stanley, sur sa chaise à bascule, l'appelle au portail ; il vient lui faire la bise ; conversation ; Stanley va devant le poulailler | John rejoint Stanley devant le poulailler |
| 2 | `EtapeCoffre` | Prendre le panier, le seau et le sac de graines dans le coffre du poulailler ([E] sur le coffre et l'inventaire se débloquent) | les objets sont dans l'inventaire |
| 3 | `EtapeMangeoire` | Remplir la mangeoire avec le sac (couper, verser) ; mangeoires vidées au départ | ≥ `grainesVoulues` (0,5 kg) |
| 4 | `EtapeEauPoules` | Remplir le seau à la source, le verser dans l'abreuvoir des poules ; abreuvoirs vidés au départ | ≥ 30 % (au plus 70 % d'un seau) |
| 5 | `EtapeOeufs` | Ramasser les œufs (les nids en reçoivent assez) | `oeufsAuPanier` (6) dans le panier |
| 6 | `EtapeMarche` (`EtapeEnCamionnette`) | Prendre la camionnette avec Stanley (il monte côté passager), aller chez Reed (zone limitée à la route), vendre les œufs | panier vide |
| 7 | `EtapeRetour` (`EtapeEnCamionnette`) | Rentrer à la ferme, descendre, rejoindre Stanley sous le porche | John près de Stanley au porche |
| 8 | `EtapeHillALaFerme` | Conversation sous le porche ; la voiture des Hill arrive ; Hill réclame, Stanley donne une enveloppe ; John se rebelle, les gardes s'interposent ; Hill emmène John dans sa voiture | John déposé au domaine des Hill |
| 9 | `EtapeVisiteHill` | Hill fait visiter son domaine (arrêts), les gardes suivent John ; John l'insulte et le frappe (le mot `motDeLaBagarre` dans une réplique de John la déclenche), les gardes le jettent à terre ; Hill parle puis s'en va ; écran noir, musique, titre « DON'T TOUCH MY RANCH » | fin (générique) |

## Les briques

### MomentTutoriel (base de tous les moments)
- Acteurs : `joueur`, `mains`, `ui` (InterfaceCinematique), `stanley` (Transform), `vitesseStanley`.
- `Terminee`, événement `Finie`, `Finir()` (efface la boussole).
- `Dire(repliques, ecoute, interruptions, stopSi)` : chaque réplique s'écrit puis reste le temps de la lire
  (`lecture` + longueur × 0,02 s) ; si `ecoute` devient faux (John est parti), Stanley dit une des `interruptions`,
  attend son retour et redit la réplique coupée. `PendantReplique(replique)` : un geste au moment d'une réplique.
- `AttendreEnRappelant(condition, rappels, but, direction)` : tant que la condition n'est pas remplie, si John marche
  ailleurs (`dureeAilleurs`), s'éloigne du but (`reculRappel`) ou traîne (`delaiRappel`), Stanley dit le rappel suivant
  (au plus un toutes les 4 s). Pas de rappel s'il est occupé (geste, menu) ou déjà au but (`AuBut`).
- Stanley et les PNJ : `Aller(cible)`, `Marcher(qui, cible, vitesse)` (statique), `Ensemble(...)` (plusieurs
  déplacements à la fois), `Regarder`, `RegarderJohn`.
- Scènes imposées : `FigerJoueur()` (tous les Joueur désactivés, contrôleur coupé), `LibererJoueur(position, rotation,
  hauteurYeux)`, `RegarderDepuisSiege(siege, …)` (assis en voiture : la souris tourne la tête dans la limite du cou).
- `Replique` : `qui` + `texte` (sérialisable : les répliques se modifient dans l'inspecteur).

### EtapeAvecStanley (base des étapes 2 à 9)
- Champs : `precedent`, `distanceBut`, `mission` (vide = celle de l'étape), répliques `explication`, `rappels`, `fin`
  (valeurs par défaut dans `Reset()` de chaque étape), `touchePasser` (F9).
- À écrire : `Preparer()` (au lancement, une image après : vider les mangeoires…), `Debloquer()` (ce qui devient
  utilisable), `Reussie()`, `But`, `Mission`, `Passer()` ; optionnels `BoussoleVisible`, `PeutPasser` (pas au milieu
  d'un geste), `Deroulement()` (par défaut : explication → attente avec rappels → fin).
- `DansLInventaire<T>()`.

### EtapeEnCamionnette (base de EtapeMarche, EtapeRetour)
Stanley marche jusqu'à la portière passager et monte (caché) ; la camionnette est `Immobilise` tant qu'il n'est pas
monté (« Attends-moi, fiston ! ») ; il monte au plus tard après `attenteMax` ou s'il est coincé. Arrivés (`Arrives`),
quand John descend, Stanley descend aussi. `GarerEtDescendre(place)` pour [F9].

### ActionsJoueur (statique)
- `Interagir` ([E]), `Inventaire` (touches 1–6 et barre), `Poser` ([G] et la pose d'objets). `ToutBloquer()` au début
  de la cinématique, `Permettre(objet)` débloque [E] pour un objet précis (la barrière de la cour, le coffre, la source,
  le versement, la camionnette, le marchand…), `ToutPermettre()`. Remis à « tout permis » à chaque Play (hors
  tutoriel, tout est permis).
- Lu par `Interaction` (`PeutUtiliser`) et `InventaireJoueur`.

### ZoneTutoriel
Des tronçons (A → B, demi-largeur) où John peut aller (la cour et la route jusqu'au magasin, le domaine des Hill…). Sorti
(à pied ou en camionnette), il est ramené là où il était encore dedans et Stanley fait une `remarque`. Désactivée,
elle ne retient rien : chaque étape l'active et la désactive. `[DefaultExecutionOrder(-50)]`.

### TrajetVoiture (statique)
Fait rouler une voiture scriptée le long de points (`PlacerAuDepart`, `Conduire(voiture, chemin, sArreter, vitesse,
virage, freinage, lancee)`), posée sur le terrain (`HauteurSol`). Utilisée pour la voiture qui dépose John et celle des
Hill.

### MarqueurObjectif
Losange jaune qui flotte au-dessus d'une cible (ancien tutoriel).

## Reconstruire le tutoriel sans perdre les réglages

« Ranch > Construire le tutoriel » recopie CartePrincipale.unity sous le nom Tutoriel.unity, puis pose tout sous
« Tutoriel ». **Avant**, il relève dans l'ancien Tutoriel.unity tout ce qui est sous « Tutoriel » (valeurs de chaque
script en JSON, place de chaque objet, par chemin) et le remet ensuite (les liens vers la scène restent ceux du nouveau).
Donc : les répliques, distances, vitesses et points déplacés sous « Tutoriel » sont gardés ; ce qui a été changé
ailleurs dans Tutoriel.unity est perdu (le faire dans CartePrincipale.unity). Tous les points (chemins des voitures,
places, arrêts de la visite) sont des objets de la scène qu'on déplace dans la vue Scene.

## L'ancien tutoriel (Walt) — pour mémoire

`Tutoriel` joue une liste d'`EtapeTutoriel` (classes simples, non MonoBehaviour, dans `EtapesTutoriel.cs`) : eau, nourrir,
foin, vêlage, vente du veau, parcelle, achat d'un veau, troupeau et chien, arrivée de Beck. Au départ il fige l'heure,
coupe la reproduction naturelle et les évasions, rend les bêtes immortelles (drapeaux statiques de `Boeuf`), impose les
prix (`MarchandFoin.ImposerPrix`, `VenteParcelle.ImposerPrix`, `MenuMarche.ImposerPrixVeaux`, `Acheteur.ImposerPrix`).
[F9] (`touchePasserEtape`) passe une étape ; Walt avance l'argent qui manque (`Argent.Preter`).

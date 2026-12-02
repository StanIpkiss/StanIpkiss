# Le vol de bêtes par les Hill

**2026-12-01 : le tirage quotidien des vols est repris par le MOTEUR DES CLANS** (`MoteurClans`, `ClansMecaniques.md` « LE MOTEUR DES
CLANS ») : la chance dépend maintenant du respect des Hill et de ta taille ; `VolsDesHill` ne tire plus seul (il garde les saisies de la
banque et lance le vol : `LancerVolDuMoteur`). Relu le 2026-11-25 (création ; 1er essai de Benjamin : ni dialogue, ni second homme dans la bagarre → ajoutés, **pas revus en jeu**). La conception validée : `ClansMecaniques.md` bloc ★,
« Les descentes ». Ici : ce qui est codé.

## Le déroulé (`Scripts/Clans/VolDeBetes`)

1. **Arrive** : leur pick-up (`PickUp4x4`, vraie voiture conduite par `PiloteTrajet` : il suit des points, freine si le joueur est devant) et sa
   remorque (`Remorque.Atteler` : enfant du pick-up, le joueur ne la décroche pas) s'arrêtent devant la barrière. Deux hommes (`HommeDeMain`).
2. **Charge** : le CHARGEUR ouvre la barrière, rejoint la bête la plus proche, lui passe le licol (`tempsLicol`), la mène à la remorque
   (`Bovin.PrendreParPnj`), la fait monter (`tempsMonter`, `Remorque.ChargerParPnj`), recommence jusqu'à `ReglagesRanch.BetesVolees(troupeau)` ou
   remorque pleine (2 places). Le GUETTEUR garde la barrière.
3. **Le joueur à moins de `distanceAlerte` (14 m)** : alerte ; le guetteur vient vers lui et lui **parle** (une fois ; dialogue « VolHill », rangé dans
   Systèmes, prototype jamais réécrit par un outil ; le joueur peut aussi leur parler, [E]) ; le chargeur se presse (× `presse`) et continue pendant
   la conversation. Cartes « Le vol de bêtes » (`DialoguesVol`) : **se battre**, **payer** (`@PrixVol` = `prixParBeteVoulue` 300 × bêtes voulues : ils
   rendent les bêtes chargées et partent), **laisser faire** (ils l'ignorent).
4. **La bagarre** : il les provoque, frappe, insiste (à moins de `distanceBagarre` pendant `patience`, 6 s) ou reprend une bête menée ([E]) : **les DEUX** se
   battent (`CombattantPnj.NeFuitPas` : jusqu'au K.O.) et le chargeur lâche sa bête. **Les deux battus** : ils repartent avec ce qui est déjà chargé.
   **Un homme tombé ne se relève plus** (Benjamin, 2026-11-25 : `Vie.ResteAuSol`, seulement eux) ; le lendemain à partir de 6 h, son corps n'est plus là
   (dès que le joueur ne le regarde pas). Les deux au sol : **Repoussé**, leur pick-up reste là. Le chargeur seul au sol : l'autre repart.
   **Le joueur K.O.** : ils reprennent le chargement. Il peut faire descendre une bête de la remorque ([E]).
5. **Repart** : le premier arrivé prend le volant, l'autre a 10 s ; personne en 30 s : **Repoussé** (le pick-up reste). Sinon **Parti** : le
   pick-up s'arrête au bout de son chemin, les bêtes sont dans la remorque.
6. **Le lendemain** (Benjamin, 2026-11-25, `FaireDisparaitre`) : à partir de 6 h, le pick-up et sa remorque ne sont plus là, dès que le joueur ne
   les regarde pas (150 m) et n'est pas au volant. Repoussé : les bêtes restées dedans descendent, libres ; Parti : elles sont emmenées (détruites).

Réglages : le rythme et les distances sur `VolDeBetes` ; le nombre de bêtes dans `ReglagesRanch` > Employés, « Le vol de bêtes »
(`betesMinVol` 4, `uneBeteSur` 4, `betesMaxVol` 3, `renommeeSansVol` 40).

## Sur la carte principale (2026-11-25, pas encore vu en jeu)

La carte n'est pas modifiée : tout se pose au Play.

- **Quand** (`VolsDesHill`, posé tout seul dans les scènes de `scenesAvecDette`) : **en journée** (Benjamin, 2026-11-25 : « sinon le joueur dort à chaque fois avant 20 h »), un tirage par
  jour, à une heure au hasard dans toute la journée jusqu'à 23 h (validé ; `heuresVolBetes` 6 h à 23 h).
  Renommée sous 20 : `chanceVolFort` (35 %) ; 20 à 39 : `chanceVolFaible` (12 %) ; 40 et plus : jamais ; moins de 4 bêtes : jamais ; au moins
  `joursEntreVols` (4) jours entre deux vols. Il dort avant l'heure : ils ne viennent pas ce jour-là. Heure figée : rien. (Chances et jours : provisoires,
  pas validés.) Réglages : ReglagesRanch, « Le vol de bêtes sur la carte ». Sauvé : jour du dernier vol et du dernier tirage, et un vol en cours (`volsHill`) : il
  reprend par la route au chargement ; une bête dans leur remorque est sauvée chez elle, sauf s'ils étaient déjà partis.
- **Où** : le pâturage qui a le plus de bêtes et où le pick-up peut venir. `RouteVol.Trouver` : un arrêt près de la barrière (place pour le pick-up et la
  remorque), un chemin à travers champs jusqu'à la route (`GrilleVehicule` : cases de 1 m, 3,8 m de large, pente au plus 0,4), puis la route
  (`ReseauRoutier.Itineraire`, jamais de demi-tour). Ils naissent à 130–700 m de route, hors de vue, de préférence chez les Hill.
- **Prévenir** (validé le 2026-11-25, `VolsDesHill.Prevenir`) : pendant qu'ils chargent, **si le joueur n'est pas dans le pâturage ou aux alentours** (`distanceJoueurAuxAlentours` 40 m de
  la clôture ; s'il s'éloigne ensuite, il est prévenu), UN message d'un employé. Les présents (en service, à
  moins de `distanceEmployePrevient` 120 m du pâturage), du plus loyal au moins loyal : loyauté ≥ `loyautePrevientToujours` (60, provisoire) il prévient
  toujours ; sinon sa loyauté est sa chance ; le premier qui se décide envoie. Personne sur place (aussi avant 7 h et après 21 h) : pas de message.
- **Pressés** (Benjamin, 2026-11-25 : « trop lent ») : ils courent (`ilsCourent`, 3,6 m/s au lieu de 1,35), licol 0,8 s, monter 1 s, 55 km/h sur la route
  (`vitesseRouteKmh`), pas d'arrêt avant de quitter la route. Mesuré avant : 51 s de trajet, puis 34 s pour la 1re bête.
- **Conduite** : `PiloteVehicule` sur la route (voies, bandes d'arrêt), `PiloteTrajet` hors route. Coincé 5 s : ils descendent là ; à plus de 90 m du
  pâturage : ils renoncent. La remorque suit le relief (`VolDeBetes.LateUpdate`).
- **Après** : partis, ils disparaissent au bout de leur route dès qu'on ne les voit plus (les bêtes avec) ; repoussés, le lendemain. Le joueur dort
  pendant le vol : ils repartent avec ce qui est déjà chargé.
- **Prefab** `Prefabs/Vehicules/VolDesHill` : créé tout seul une fois s'il manque (`OutilVolCarte`), mis dans `ReglagesRanch.prefabVolDesHill`.

## Ajouts ailleurs

- `Bovin` : `PrendreParPnj` / `LaisserParPnj` / `MeneeParPnj`. `Remorque` : `Atteler`, `ChargerParPnj`, `APlace`, `NombreBetes`.
- `Bovin.DescendreLibre`, `Remorque.ToutDecharger`. `DialoguePnj` : on ne parle pas à quelqu'un qui se bat. Un PC branché sur rien ne s'ouvre plus.
- `VehiculeEnVitrine` ne bloque jamais une bête (on peut la faire descendre de la remorque d'un véhicule qu'on ne conduit pas).

## Essayer

« TOUT LANCER : le vol de bêtes » (`Scenes/Essais/VolDeBetes.unity`, `SceneEssaiVolDeBetes.cs`) : la nuit, 8 vaches, le vol part au bout de 8 s. Inspecteur de
« Essai du vol » : état, Recommencer, Suivre le chargeur, Voir d'en haut, nuit / jour. Journal `Logs/Tests/vol_betes.txt` (étapes ; mesures toutes les 2 s).

**Le système complet** (route, employé, message) : « TOUT LANCER : le vol complet » ouvre `Scenes/Essais/VolComplet.unity` (`SceneEssaiVolComplet.cs`, `EssaiVolComplet` : une boucle de route à elle,
`ReseauRoutier.Remplacer`), 10 h, John à 70 m, départ au bout de 6 s, un employé embauché et loyal. Le téléphone s'ouvre sur les contacts à 2 s. Inspecteur de « Vols des Hill » (téléphone : contacts et
messages en clair, l'employé envoie son message, l'embaucher, le renvoyer). 1er essai : arrivée par la route, dialogue et bagarre vus. Journal `Logs/Tests/vol_carte.txt`.
**Jamais d'essai sur la carte principale** (Benjamin, 2026-11-25). Le 1er essai y avait figé Unity : `RouteVol` calculait des centaines d'itinéraires et un contrôle les rejetait
tous ; maintenant la longueur est estimée d'abord, 12 itinéraires au plus, 400 ms au plus.

## Les saisies de la banque (2026-11-29)

Le même déroulé sert aux **saisies** de la dette (`Dette.md`) : `VolDeBetes.Visee` (la bête la plus chère) → quota 1, le chargeur ne
prend qu'elle ; `VolsDesHill.LancerSaisie` (« Saisie des Hill ») ; partie avec eux : sa valeur retirée de la dette. Essai : « TOUT LANCER
: la saisie des Hill » (`EssaiVolComplet.saisie`, la dette ajoutée à la scène).

## Le pick-up coincé dans un portail (2026-11-29, 1er essai sur la carte principale)

Journal : arrêt prévu en (4, 116), le pick-up coincé en (16, 107), soulevé à 2,2 m (monté sur quelque chose), après 41 s au pas.
Correction : la grille hors route (`GrilleVehicule.Libre`) regarde de 0,2 à 2 m au-dessus du sol (avant : de 0,6 à 1,6 m, le bas d'un
portail passait pour libre). Mesure ajoutée au journal `vol_carte.txt` : ce que la caisse du pick-up toucherait le long du chemin
(`RouteVol.ObstaclesLe`, aller et retour, « obstacle » ou « IGNORÉ par la grille ») et, s'il est coincé, ce qui le touche
(`VolDeBetes.CeQuiLeTouche`). Pas encore revu en jeu.

**Conduite prudente, pour tout trajet hors route** (Benjamin : « il doit bien conduire, c'est pas juste une exception ; faut qu'il fasse
attention aux collisions ») : `PiloteTrajet` regarde devant lui le long de son trajet (boîtes de sa largeur, 0,2 à 2 m du sol, portée
`regardDevant` + 1,5 s de route), freine pour s'arrêter à `arretAvant` m, **contourne** un obstacle fixe (`GrilleVehicule.Vers`, détour
jusqu'au premier point libre 6 m après), attend une bête ou une personne (`AttendQuelquun`). Pas de détour possible : arrêté, « coincé »
au bout de 5 s pour le vol (le journal dit quoi est devant). Chaque obstacle vu et chaque détour vont dans `vol_carte.txt`.
Réglages sur le composant (ajouté au pick-up au premier trajet).

## Pas encore

Le racket de jour, les conséquences (respect des
Hill, renommée), aller reprendre ses bêtes, les armes.
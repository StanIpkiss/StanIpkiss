# Employés : embauche, rôles, journée de travail, chemins ; la page Salariés du PC

Dossier : `Assets/Ranch/Scripts/Employes/` (`Employe`, `Chemin`) + `Scripts/Ferme/PageSalaries.cs`.
Prefab : `Prefabs/Employes/Ouvrier` (`ConstructeurEmployes` ; migrations `AjoutOuvrier`, `AjoutVisageOuvrier`).
Un ouvrier est posé dans le niveau 1 et le bac à sable (près du départ du joueur) et dans la carte principale (en
ville, devant le diner). Réglages : `ReglagesRanch`, section « Employés ».
Relu le 2026-10-16.

## Cycle de vie

- **Pas embauché** : [E] « Parler à Marcel » → dialogue (`MenuDialogue`) « T'embaucher » (gratuit) → `Recrute`.
- **Embauché** : tout se règle au PC, onglet Salariés : rôle, ce qu'il entretient, matériel, paie, renvoi. Parlé en
  jeu, il répond à « Pourquoi tu ne travailles pas ? » (`Raison`).
- **Paie** : `salaireEmploye` par jour, payé au PC (`Payer()` → `Argent.Depenser`, `jourPaye = Temps.Jour`). Pas payé
  du jour : il ne travaille pas. L'embauche ne coûte rien.
- **Horaires** : de `heureDebutTravail` à `heureFinTravail` (`EnService`).
- `Empechement` (pas payé, hors service, pas de rôle, rien confié) / `RaisonDEmpechement()` (sa réponse).
- Empêché ou sans rien à faire : il attend devant la maison (`PointAttente` : devant le PosteDeGestion, en rang, tourné
  vers la porte).
- **Renvoyer()** : sa brouette reste où elle est et n'est plus à lui, sa source est oubliée ; seau, panier et sac
  retournent dans sa réserve, le coffre ou une armoire (sinon posés à ses pieds) ; rôle et zones effacés.

## Rôles (`RoleEmploye` : Aucun, Soigneur, Ramasseur — ajouter à la fin)

Changer de rôle efface ce qu'on lui avait confié.

### Soigneur (eau, foin, graines)
- On lui confie des **stocks** (au plus `stocksMaxSoigneur`, 4) : les abreuvoirs (sauf ceux reliés à la source) et
  râteliers d'un pâturage, les abreuvoirs et mangeoires d'un poulailler (`StocksDe(zone)`, `BasculerStock`).
- **Matériel**, selon ce qu'il entretient :
  - eau → une `Source` donnée au PC (`DonnerSource`) et un seau dans sa **réserve** ;
  - foin → une `Brouette` désignée (`DonnerBrouette` / `ConfierBrouette`, retirée à l'employé qui l'avait) ;
  - graines → des sacs dans sa réserve.
  La réserve est un rangement (armoire ou coffre) donné au PC (`DonnerReserve`).
- **Sa boucle** : pour chaque besoin, urgence = niveau / seuil (`seuilAbreuvoirEmploye` 0,6, `seuilRatelierEmploye`
  0,5, `seuilMangeoireEmploye` 0,4) ; il fait le plus urgent qu'il peut faire avec son matériel :
  - **Eau** : prend un seau dans sa réserve (va devant, l'ouvre, le referme), le remplit à SA source par le mini-jeu,
    puis le verse dans l'abreuvoir par le mini-jeu `Versement` (ou directement s'il n'y en a pas), et `SignalerEau`.
    Un mini-jeu fait par un employé (`GesteEau`) : se placer à `PlaceDuGeste`, attendre qu'il soit `Libre`, amener le
    seau à `PoseDepart`, `Utiliser`, attendre la fin (40 s au plus), `Liberer`, reprendre le seau.
  - **Foin** : va chercher sa brouette là où elle est, la gare à l'emplacement de la grange la plus proche, la charge
    à la fourche (`MiniJeuFourche` piloté, jusqu'à `GesteFini`), la pousse au râtelier, la vide (`Deposer`), la ramène
    là où il l'a prise. Rien pu charger : il attend 10 s avant de réessayer.
  - **Graines** : prend un sac dans sa réserve, se place devant la mangeoire, sac penché au-dessus, verse à
    `grainesParSecondeEmploye` ; un sac vide disparaît.
  - Fin de journée (ou plus soigneur) : il range son seau dans sa réserve ou l'armoire la plus proche qui a de la place.
- Rien à faire : son `Activite` dit pourquoi (« il manque un seau dans sa réserve », « tout est rempli »…).

### Ramasseur (œufs)
- On lui confie des **poulaillers** (au plus `poulaillersMaxRamasseur`, 2 ; `BasculerZone`, `ZoneUtile` = poulailler).
- Il prend un panier pas plein dans le coffre du poulailler, ramasse nid par nid (`secondesParOeufEmploye` par œuf ;
  la couverture disparaît, l'œuf vole au panier), et range le panier dans le coffre quand il est plein, qu'il n'y a
  plus d'œufs, ou à la fin de sa journée. Pas de panier dans le coffre : il attend et le dit.

## Se déplacer

- `Rejoindre(but, zoneBut, arreter)` : sort de l'enclos où il est par sa barrière (`Traverser` : l'ouvre si elle est
  fermée, passe tout droit, la referme derrière lui), entre dans l'enclos du but par la sienne, puis `Marcher`.
- `Marcher` : `Chemin.Trouver` ; bloqué en route par un obstacle nouveau, il recalcule (3 essais) ; sans chemin, il va
  tout droit. Vitesse `vitesseEmploye` ; rayon 0,35 m (0,55 avec la brouette).
- Il n'a pas de corps physique : il glisse (position directe), traverse les bêtes et le joueur, mais contourne murs et
  clôtures et passe par les barrières.
- **Chemin** (classe statique) : tout droit si un CapsuleCast passe ; sinon A* sur une grille de 0,5 m (15 m de marge
  autour du départ et du but ; 250 000 cases et 40 000 explorations au plus), diagonales sans couper les coins, puis
  lissage. Obstacle = collider solide entre 0,3 et 1,8 m de haut, sauf le sol (Terrain), les CharacterController, les
  rigidbody non cinématiques, les animaux, le joueur, les employés et ce qu'on lui dit d'ignorer (lui, sa brouette).
  But dans un obstacle (contre un bac) : il s'arrête à la case libre la plus proche (1,2 m au plus) et finit tout droit.

## Statiques utiles

`Employe.Tous`, `ZoneDe(position)` (le poulailler, sinon le pâturage qui la contient), `Coins(zone)`,
`NomDeZone(zone, dans)`, `NomDeStock(stock, avecZone)`, `StocksDe(zone)`, `AQuiEst(brouette)`. Par employé : `Activite`
(ce qu'il fait, affiché au PC), `Raison`, `Seau`, `Brouette`, `Source`, `Reserve`, `Panier`, `Stocks`, `Zones`,
`Visage` (photo de sa tête, prise par la migration `AjoutVisageOuvrier`).

## PageSalaries — l'onglet « Salariés » du PC

Créée par code à la première ouverture du PC (`PageSalaries.Creer`), à la place du panneau du stock. Le PC lui fournit
`Cadrer(zone)`, `QuitterCadrage()`, `CadrerSurPoint(centre, taille)`.
- **Liste** : nom, salaire, rôle, bouton « Payer N € » (grisé si déjà payé ou pas assez d'argent). Clic sur un salarié →
  sa configuration.
- **Configuration** : ce qu'il fait (`Activite`) ; rôle (Soigneur / Ramasseur, un second clic retire) ;
  « À entretenir (n/max) » ou « Poulaillers (n/max) » : la liste avec ✕, et « + Choisir… » qui montre tout ce qui
  peut l'être (liste à gauche + clics sur la vue ; soigneur : un clic sur une zone y amène la caméra, puis on coche ses
  stocks) ; « Matériel » du soigneur (lignes Source, Brouette, Réserve, chacune ouvre un choix : liste + vue, la caméra
  cadre ce qu'on peut choisir ; un seau rangé se choisit en visant son armoire) ; paniers du ramasseur ; horaires ;
  « Retour » et « Renvoyer » (avec confirmation).
- **Sur la vue du ciel** : ce qui lui est confié entouré en vert, ce qui est sous la souris en blanc, et le visage de
  chaque salarié au-dessus de lui (photo, ou son initiale) ; visages cachés quand on règle de près.
- Échap ou clic droit annule le choix en cours (géré par le PC).

## Pas encore fait

Rien des employés n'est sauvegardé (embauche, paie, rôles, matériel). Pas d'animation de marche.

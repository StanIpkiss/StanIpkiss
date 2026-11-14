# Ferme : le PC (vue du ciel), la propriété, les éléments déplaçables, le lit, la chaise

Dossier : `Assets/Ranch/Scripts/Ferme/` (`PosteDeGestion`, `PageSalaries` (voir `Employes.md`), `ZoneRanch`,
`Propriete`, `Deplacable`, `Lit`, `ChaiseABascule`).
Prefabs : `Prefabs/Ferme/` — MaisonRanch (le PC, l'armoire, le lit ; niveau 1 et bac à sable), MaisonStanley (plus
grande, avec porche ; carte principale), Grange, Source, Lit, ChaiseABascule ; et les maquettes des clans (GrandeMaison,
GrandeMaisonHill, EcurieHill, ArenaRodeoHill, PoulaillerHill, PaturageHill, MaisonReed, GrangeDelavee, GrangeRouge,
Eolienne, VillaFox, PortailFox, ArcheHill, ArcheReed : sans script de jeu).
Relu le 2026-10-16.

## PosteDeGestion — le PC du bureau (`[DefaultExecutionOrder(10)]`)

[E] « Gérer le ranch (vue du ciel) » : la caméra se détache du joueur et passe à la verticale au-dessus de la
propriété (`zone`, hauteur `hauteurDepart` 55), la limite est tracée en jaune, la souris est libre, le seau et l'objet
tenu sont cachés, `mains.MiniJeuEnCours` et `RegardBloque` sont vrais. [E] ou Échap : retour au joueur.

- **La vue** : clic molette + glisser = déplacer (on « attrape » le sol), molette = zoom (`limitesHauteur` 20–90 ; 5 au
  plus bas quand la caméra est cadrée sur une zone), déplacements en douceur vers une cible (`cibleVue`).
- **Onglet Stock** (panneau de gauche, lignes clonées de `modeleLigne` avec ses enfants Image, Nom, Description) : les
  terrains achetés qui attendent (`ZoneRanch.TerrainsEnAttente`) et les éléments rangés (`ElementsEnStock`). Un clic
  sur une ligne la prend pour l'installer.
- **Organiser** : l'élément sous la souris (le plus petit `Deplacable` qui la contient) est entouré en blanc avec son
  nom. Clic → il suit la souris (le centre de son emprise sous la souris, pas de 0,5 m), [R] tourne de 90°, contour
  vert s'il tient dans la propriété sans chevaucher un autre élément (se toucher est permis), rouge sinon ; aperçu
  `Fantome`. Clic gauche pose (`Deplacable.Poser`), clic droit ou Échap annule. Un terrain : `Instantiate` du modèle
  de son niveau (`Propriete.ModeleTerrain`), nommé `TerrainN`, `MarquerAchete()`.
- **Ranger dans le stock** : le bouton « Ranger un élément » (mode : clic sur l'élément, contour bleu si possible,
  rouge sinon), ou directement l'élément qu'on tient. Refus (`ZoneRanch.RefusStock`) : la maison (elle a le PC), un
  pâturage où vivent des bêtes.
- **Onglet Salariés** : `PageSalaries` (voir `Employes.md`) ; les clics sur la vue passent alors par `GererSalaries`.

## Poulaillers achetés (depuis le 2026-10-18)

L'agence foncière vend le petit, le moyen et le grand poulailler (`ZoneRanch.PoulaillersEnAttente`, rangs 1 à 3). Ils
apparaissent dans le stock du PC (`PosteDeGestion` : `Entree.poulailler`, `poulaillerAPoser`) et s'installent comme un
terrain (`Instantiate` du modèle de `Propriete.ModelePoulailler`, `Poulailler.MarquerAchete(rang)`, nommé `PoulaillerN`).
Les trois prefabs sont `Deplacable` : le PC peut aussi déplacer ou ranger un poulailler (refus s'il y a des poules ou
des œufs qui couvent ; un poulailler acheté rangé redevient un achat en attente) ; déplacé, ses poules le suivent
(`Poulailler.SuivreDeplacement`, `Poule.Teleporter`). Mise en place : migration « poulaillers à vendre à l'agence
foncière » (dans « Mettre à jour les prefabs et les scènes ») et `ConstruirePropriete`. Pas sauvegardés pour l'instant.

## ZoneRanch — une propriété

- Rectangle `taille` (56 × 54 par défaut), `nom` ; `Contient(position)` ; tracé (LineRenderer) visible seulement au PC.
- `TerrainsEnAttente` : niveaux des terrains achetés à l'agence pour cette propriété (`RecevoirTerrain`,
  `RetirerTerrain`, `RestaurerTerrains`).
- `ElementsEnStock` : `Stocker(element)` (un terrain acheté redevient un terrain en attente et est détruit ; un élément
  de départ est caché), `Sortir(element)`.
- Liste statique `Toutes` (l'agence propose d'envoyer le terrain dans l'une d'elles).

## Propriete — les achats de terrains

`Terrains` (pâturages posés + terrains en attente + pâturages rangés), `TerrainsMax` (`terrainsMaxNiveau1` des
réglages, ou `terrainsMaxScene` s'il est > 0 : 5 dans le bac à sable), `ModeleTerrain(niveau)` (prefabs
Paturage/TerrainNiveau1…5), `Refus()` (« Maximum de terrains atteint »).

## Deplacable — un élément organisable au PC

- Sur la maison, la grange, la source, la niche, les pâturages… : `nom`, `centreEmprise` et `emprise` (rectangle au
  sol, en local), `image` (photo prise par le générateur), `description` (affichée au PC). Le générateur les remplit
  avec `RendreDeplacable` (emprise = boîte des MeshRenderer).
- `Rectangle(position, rotY, centre, taille)` (rotations par quarts de tour), `RectangleActuel`.
- `Poser(position, rotY)` emmène ce qu'il contient : les bœufs de son pâturage (`Teleporter`), le joueur s'il est
  dedans ; puis recale les brouettes garées (`Recaler`) et les véhicules garés (`SuivrePlace`). Liste `Tous`.

## Lit (prefab Ferme/Lit)

[E] « Dormir jusqu'au matin (il est 21:40) » (refusé avec une bête menée, la brouette, la pancarte, le tuyau) :
ouvre `MenuBilanJournee` (gain du jour = `Argent.BilanJournee`, jours passés), `Argent.FinirJournee()`,
`Temps.Dormir()` (jour suivant, `heureReveil`). La nuit est sautée : bêtes, herbe et eau n'avancent pas pendant ce temps.
À minuit l'heure se bloque tant qu'on n'a pas dormi (voir `Systeme.md`).

## ChaiseABascule (prefab Ferme/ChaiseABascule)

- [E] « S'asseoir » (`mains.Siege`) : le joueur suit les `yeux` posés dans la partie qui bascule, la caméra penche avec
  la chaise (`suiviTete`) ; balancement doux (`amplitudeAssis`), [Z] le pousse (`amplitudeForte`), [S] le freine ;
  [E] « Se lever » (devant la chaise). On peut regarder, changer d'objet, fumer.
- La partie `bascule` roule sur ses patins (arcs de rayon `rayonPatins`) sans glisser.
- `OccupeeParUnPnj` : Stanley y est assis au début du tutoriel ; elle se balance seule et on ne peut pas s'y asseoir.

## La maison livrée avec un terrain acheté (depuis le 2026-10-20) — `MaisonDuTerrain`

Règle de jeu : **un terrain acheté a toujours une petite maison, avec un lit et un PC**. Un seul modèle pour l'instant ; d'autres types de maisons viendront.
- Prefab `Ferme/MaisonDepart` : la petite maison du ranch (6 × 5 m, même modèle que `MaisonRanch`) + son lit (contre le mur du fond, à gauche de la porte), le bureau et le PC à droite, l'armoire dehors. Construit par `ConstruireModeleMaisonDepart`.
- `MaisonDuTerrain` (sur le repère « Emplacement de la maison », au fond de la propriété, porte vers la route) : champ `modele` (le type de maison, un prefab : pour en changer, mettre un autre prefab, supprimer « Maison de ton terrain » et relancer la migration) et `maison` (l'instance cachée dans la scène). `PanneauTerrain.Acheter` appelle `Livrer()` : la maison sort du sol (`dureeConstruction`).
- Migration « Ton terrain : la maison de départ (carte ouverte) » (aussi dans « Mettre à jour la carte ouverte » et « Construire la carte principale ») : pose le repère (jamais déplacé s'il existe), l'instance cachée, la `ZoneRanch` « Zone de ton terrain » (24 × 20 m, sans piquets de plus : axe aligné sur la carte, la propriété est tournée de ~4,5°) et le panneau de stock du PC.
- Le lit se branche tout seul sur l'horloge et l'écran du bilan (`Lit.Awake`). La maison n'est pas encore `Deplacable` ; sa sauvegarde n'est pas faite (comme pour les autres éléments posés).
- Maison du terrain : la migration lit maintenant le rectangle VISIBLE des piquets (pied du bois), pas l'origine du groupe « Piquets » (décalée de ~5,6 m). Un repère hors du terrain est ramené au fond ; la zone du PC est recentrée.

## L'herbe ne traverse pas les bâtiments posés (2026-10-21) — `HerbeTerrain`

- `Commun/HerbeTerrain.Degager(Rect)` vide l'herbe du terrain (détails Unity) sous un rectangle. Appelée à la livraison de la maison du terrain (`MaisonDuTerrain.Livrer`, avant qu'elle sorte du sol) et à chaque `Deplacable.Poser` d'un élément qui n'est pas un pâturage (maison, poulailler, grange…).
- Dans l'éditeur, les cases vidées pendant le Play sont remises comme avant à la fermeture du jeu (sinon l'asset du terrain garderait les trous) ; un bâtiment déplacé laisse donc un trou jusqu'à la fin de la partie.
- La migration « Ton terrain : la maison de départ » dégage aussi l'herbe sous la maison dans la scène (même fonction que la construction de la carte, `DegagerHerbeDans`) : c'est ce qui se voit dans l'éditeur.
- **Une case sous un bâtiment ne repousse jamais** (`degagees`), même si elle avait été broutée.

## L'herbe de la carte se broute et repousse (2026-10-28) — `HerbeTerrain` (`HerbeTerrainBroutage.cs`)

- Seul `HerbeTerrain` touche aux brins du terrain en jeu (bâtiments et broutage), par terrain (`Terrain.activeTerrains` : celui qui couvre le point, au sol le plus proche en hauteur). La nourriture, ce sont les **brins** (pas la couche peinte) : part d'herbe d'une case = 1 si elle a des brins, 0 sinon ; broutée : la part du temps de repousse écoulé.
- `Herbe(point, rayon)` (moyenne des cases), `Brouter(point, rayon)` (les brins disparaissent, la case repart de 0 ; une case à peine repoussée et rebroutée repart aussi de 0), `ChercherHerbe(depuis, rayonMax, rayonBouchee, minimum, out point)` (la touffe la plus proche).
- **Repousse** : `ReglagesRanch.joursRepousseHerbeCarte` (1 jour de jeu = `minutesParJour`, 15 min réelles) ; progressive : les brins sont réécrits par paliers de 5 % (`Mathf.Round(origine × part)`), 96 cases par seconde au plus, par un petit objet caché « Herbe de la carte (repousse) ». L'horloge de l'herbe suit `Temps.MinutesEcoulees` : la nuit sautée en dormant ne compte pas (comme les pâturages). Revenue entière, la case est oubliée.
- **Sauvegarde** : `Partie.herbeBroutee` (terrain, case, âge) ; au chargement, l'herbe broutée de la session repousse d'un coup, puis celle de la partie est remise ; une ancienne sauvegarde = toute l'herbe entière.
- Qui broute : les chevaux seulement (voir `Chevaux.md`, « Dehors, il broute »). Banc : `ChevalBrouteCarte` (terrain d'essai 40 × 40 m couvert de brins).
- **Le Bac à sable n'a pas de terrain Unity** (son sol est un plan) : pas d'herbe de la carte à brouter (seulement les pâturages). Un pré d'essai
  (`PreHerbe`, migration `AjoutPreHerbe`) a servi le 2026-10-28 puis a été retiré à la demande de Benjamin (migration et terrain supprimés).

## Zoom du PC à la molette (2026-10-21)

Un cran de molette multiplie la hauteur de la caméra par `facteurZoom` (0,8 par défaut : 20 % plus près ; réglable sur `PosteDeGestion`) au lieu d'ajouter 0,05 m par unité de molette : quelques crans suffisent pour passer de 90 m à 20 m. La valeur brute de la molette est ramenée à un cran (1 ou 120 selon la souris). Le zoom est adouci et garde le point du sol sous la souris au même endroit (on zoome là où on regarde).

**Mise à jour (2026-10-21, plus tard)** :
- `HerbeTerrain.Degager(Rect)` est remplacé par `HerbeTerrain.DegagerSous(Transform)` : l'herbe du terrain ne traverse pas **les meshes** d'un objet, quel que soit son prefab (aucune liste par prefab). Un mesh compte s'il touche le sol (pied à moins de 0,6 m du terrain ; un toit ou un balcon en l'air laisse l'herbe dessous) ; son emprise est la boîte du mesh tournée avec lui ; les plans de plus de 900 m² (sols) sont ignorés. Appelée par `Deplacable.OnEnable` (tout élément déplaçable, sauf les pâturages) et `Deplacable.Poser`, et par `MaisonDuTerrain.Livrer`. Pour un nouveau prefab non déplaçable : appeler `HerbeTerrain.DegagerSous(transform)` à son apparition. Les trous faits pendant le Play sont remis à la fermeture du jeu.
- **Dézoom du PC limité** : la hauteur maximale est celle qui cadre toute la propriété (`ZoneRanch.Taille`, selon le champ de vision et le format de l'écran) × `margeDezoom` (1,3 par défaut), sans dépasser `limitesHauteur.y`. Le PC s'ouvre au plus à cette hauteur.

**PC de « Ton terrain » (2026-10-21)** : la maison et la source du terrain sont `Deplacable` (ajouté par la migration « Ton terrain : la maison de départ », relançable : elle ne fait que ce qui manque). La `ZoneRanch` « Zone de ton terrain » prend la même orientation et la même taille que le rectangle des barrières (`ZoneRanch` gère déjà la rotation : tracé jaune et `Contient`), le trait jaune du PC suit donc les barrières blanches. Seul le rectangle d'un élément déplacé reste aligné sur les axes (quarts de tour).
- Herbe : la migration « la maison de départ » dégage aussi l'herbe sous tout ce qui est posé sur la propriété (source, poulailler, chemin…) avec DegagerHerbeDans ; seul ce qui est Deplacable (ou qui appelle HerbeTerrain.DegagerSous) est dégagé en jeu.

**Placement dans l'axe de la propriété (2026-10-21)** : au PC, les éléments se placent maintenant dans l'axe de la `ZoneRanch` (tournée pour « Ton terrain », alignée sur la route) et non plus sur les axes de la carte. `Deplacable.EmpriseOrientee` (rectangle tourné d'un angle quelconque : `Coin`, `Contient`, `Chevauche` par axes séparateurs) remplace le `Rect` pour le contour, le survol, la validité (dans la zone, sans chevaucher) ; `Deplacable.EmpriseDe` / `EmpriseActuelle` la construisent. Les rotations se font par quarts de tour **à partir de l'angle de la zone** (`PosteDeGestion.AngleAligne`) : un élément pris au PC s'aligne sur la propriété. Les autres usages de `Deplacable.Rectangle` (coffres, objets à poser) restent alignés sur les axes. L'emprise d'un `Deplacable` se mesure sur la boîte de ses meshes (`MesurerEmprise`, éditeur), pas sur la boîte du monde (trop grande pour un objet tourné) ; la migration « Ton terrain : la maison de départ » remesure celle de la maison et de la source.

# Ferme : le PC (vue du ciel), la propriété, les éléments déplaçables, le lit, la chaise

Dossier : `Assets/Ranch/Scripts/Ferme/` (`PosteDeGestion`, `PageSalaries` (voir `Employes.md`), `ZoneRanch`,
`Propriete`, `Deplacable`, `Lit`, `ChaiseABascule`, `MaisonDuTerrain`) ; `Scripts/Commun/HerbeTerrain.cs` + `HerbeTerrainBroutage.cs`.
Prefabs : `Prefabs/Ferme/` : MaisonRanch (PC, armoire, lit ; niveau 1 et bac à sable), MaisonDepart (maison livrée avec un terrain), MaisonStanley
(plus grande, avec porche ; carte principale), Grange, Source, Lit, ChaiseABascule ; et les maquettes des clans (GrandeMaison,
GrandeMaisonHill, EcurieHill, ArenaRodeoHill, PoulaillerHill, PaturageHill, MaisonReed, GrangeDelavee, GrangeRouge,
Eolienne, VillaFox, PortailFox, ArcheHill, ArcheReed : sans script de jeu).
Relu le 2026-11-12 (fiche allégée : historique retiré).

## PosteDeGestion : le PC du bureau (`[DefaultExecutionOrder(10)]`)

[E] sur le PC : la caméra passe à la verticale au-dessus de la propriété (`zone`, `hauteurDepart` 55), limite tracée en jaune, souris libre, seau et objet
tenu cachés, `mains.MiniJeuEnCours` et `RegardBloque` vrais. [E] ou Échap : retour au joueur.

- **La vue** : clic molette + glisser = déplacer (on « attrape » le sol) ; déplacements en douceur vers une cible (`cibleVue`).
- **Zoom** : un cran de molette multiplie la hauteur par `facteurZoom` (0,8) ; valeur brute ramenée à un cran (1 ou 120 selon la souris) ; adouci, garde le point du sol sous la souris. `limitesHauteur` 20–90 (5 au plus bas quand la caméra est cadrée sur une zone). **Dézoom limité** à la hauteur qui cadre toute la propriété (`ZoneRanch.Taille`, champ de vision, format d'écran) × `margeDezoom` (1,3), sans dépasser `limitesHauteur.y` ; le PC s'ouvre au plus à cette hauteur.
- **Onglet Stock** (lignes clonées de `modeleLigne` : Image, Nom, Description) : terrains achetés en attente (`ZoneRanch.TerrainsEnAttente`), poulaillers achetés, éléments rangés (`ElementsEnStock`). Un clic sur une ligne la prend pour l'installer.
- **Organiser** : l'élément sous la souris (le plus petit `Deplacable` qui la contient) est entouré en blanc avec son nom. Clic → il suit la souris (centre de l'emprise, pas de 0,5 m), [R] tourne de 90°, contour vert s'il tient dans la propriété sans chevaucher (se toucher est permis), rouge sinon ; aperçu `Fantome`. Clic gauche pose (`Deplacable.Poser`), clic droit ou Échap annule. Un terrain : `Instantiate` du modèle de son niveau (`Propriete.ModeleTerrain`), nommé `TerrainN`, `MarquerAchete()`.
- **Dans l'axe de la propriété** : placement et rotations par quarts de tour **à partir de l'angle de la `ZoneRanch`** (`PosteDeGestion.AngleAligne`) ; contour, survol et validité par `Deplacable.EmpriseOrientee` (rectangle tourné : `Coin`, `Contient`, `Chevauche` par axes séparateurs), construite par `EmpriseDe` / `EmpriseActuelle`. Les autres usages de `Deplacable.Rectangle` (coffres, objets à poser) restent alignés sur les axes.
- **Ranger dans le stock** : bouton « Ranger un élément » (clic sur l'élément, contour bleu si possible, rouge sinon), ou l'élément qu'on tient. Refus (`ZoneRanch.RefusStock`) : la maison (elle a le PC), un pâturage où vivent des bêtes.
- **Onglet Salariés** : `PageSalaries` (voir `Employes.md`) ; les clics sur la vue passent alors par `GererSalaries`.
- Le trait de sélection du PC a son propre matériau `ContourPC` (URP Unlit), distinct de `Contour` (bouchon d'abreuvoir, voir `Eau.md`).

## Poulaillers achetés

- L'agence foncière vend le petit, le moyen et le grand poulailler (`ZoneRanch.PoulaillersEnAttente`, rangs 1 à 3). Ils apparaissent dans le stock du PC (`Entree.poulailler`, `poulaillerAPoser`) et s'installent comme un terrain (`Propriete.ModelePoulailler`, `Poulailler.MarquerAchete(rang)`, nommé `PoulaillerN`).
- Les trois prefabs sont `Deplacable` : déplacer ou ranger (refus s'il y a des poules ou des œufs qui couvent ; rangé, il redevient un achat en attente) ; déplacé, ses poules le suivent (`Poulailler.SuivreDeplacement`, `Poule.Teleporter`).
- Mise en place : `ConstruirePropriete` (et `LierModelesPoulailler` dans `Editor/AjoutPoulaillersEnVente.cs` ; l'ancienne commande `AjouterPoulaillersEnVente` est retirée le 2026-11-17). Pas sauvegardés pour l'instant.

## ZoneRanch : une propriété

- Rectangle `taille` (56 × 54 par défaut), `nom`, orientation quelconque (tracé jaune et `Contient` tournés) ; `Contient(position)` ; tracé (LineRenderer) visible seulement au PC.
- `TerrainsEnAttente` : niveaux des terrains achetés à l'agence pour cette propriété (`RecevoirTerrain`, `RetirerTerrain`, `RestaurerTerrains`).
- `ElementsEnStock` : `Stocker(element)` (un terrain acheté redevient un terrain en attente et est détruit ; un élément de départ est caché), `Sortir(element)`.
- Liste statique `Toutes` (l'agence propose d'envoyer le terrain dans l'une d'elles).

## Propriete : les achats de terrains

`Terrains` (pâturages posés + en attente + rangés), `TerrainsMax` (`terrainsMaxNiveau1` des réglages, ou `terrainsMaxScene` s'il est > 0 : 5 dans le
bac à sable), `ModeleTerrain(niveau)` (prefabs Paturage/TerrainNiveau1…5), `Refus()` (« Maximum de terrains atteint »).

## Deplacable : un élément organisable au PC

- Sur la maison, la grange, la source, la niche, les pâturages, les poulaillers… : `nom`, `centreEmprise` et `emprise` (rectangle au sol, en local), `image` (photo prise par le générateur), `description`. Le générateur les remplit avec `RendreDeplacable` ; l'emprise se mesure sur la boîte de ses meshes (`MesurerEmprise`, éditeur), pas sur la boîte du monde (trop grande pour un objet tourné).
- `Rectangle(position, rotY, centre, taille)` (quarts de tour), `RectangleActuel`.
- `Poser(position, rotY)` emmène ce qu'il contient : les bœufs de son pâturage (`Teleporter`), le joueur s'il est dedans ; puis recale les brouettes garées (`Recaler`) et les véhicules garés (`SuivrePlace`). Liste `Tous`.

## La maison livrée avec un terrain acheté : `MaisonDuTerrain`

Règle de jeu : **un terrain acheté a toujours une petite maison, avec un lit et un PC**. Un seul modèle pour l'instant ; d'autres types viendront.
- Prefab `Ferme/MaisonDepart` (6 × 5 m, même modèle que `MaisonRanch`) : lit contre le mur du fond à gauche de la porte, bureau et PC à droite, armoire dehors. Construit par `ConstruireModeleMaisonDepart`.
- `MaisonDuTerrain` (sur le repère « Emplacement de la maison », au fond de la propriété, porte vers la route) : `modele` (le type de maison : pour en changer, mettre un autre prefab, supprimer « Maison de ton terrain » et relancer « Mettre à jour la carte ouverte ») et `maison` (l'instance cachée). `PanneauTerrain.Acheter` appelle `Livrer()` : la maison sort du sol (`dureeConstruction`).
- Posée par `Editor/Tutoriel/AjoutMaisonTerrain.cs`, via « Ranch > Mettre à jour la carte ouverte » et « Construire la carte principale » (plus de menu à part) ; relançable, ne fait que ce qui manque : le repère (jamais déplacé s'il existe ; ramené au fond s'il est hors du terrain), l'instance cachée, la `ZoneRanch` « Zone de ton terrain » (même orientation et taille que le rectangle des barrières : le trait jaune du PC suit les barrières blanches), le panneau de stock du PC, `Deplacable` sur la maison et la source (emprises remesurées), l'herbe dégagée sous tout ce qui est posé sur la propriété (`DegagerHerbeDans`).
- **Piège** : le rectangle du terrain se lit sur le pied VISIBLE des piquets, pas sur l'origine du groupe « Piquets » (décalée de ~5,6 m).
- Le lit se branche tout seul sur l'horloge et l'écran du bilan (`Lit.Awake`). Maison et éléments posés : pas sauvegardés.

## Lit (prefab Ferme/Lit)

[E] pour dormir (refusé avec une bête menée, la brouette, la pancarte, le tuyau) : ouvre `MenuBilanJournee` (gain du jour = `Argent.BilanJournee`, jours passés),
`Argent.FinirJournee()`, `Temps.Dormir()` (jour suivant, `heureReveil`). La nuit est sautée : bêtes, herbe et eau n'avancent pas. À minuit l'heure se bloque tant
qu'on n'a pas dormi (voir `Systeme.md`).

## ChaiseABascule (prefab Ferme/ChaiseABascule)

- [E] pour s'asseoir (`mains.Siege`) : le joueur suit les `yeux` posés dans la partie qui bascule, la caméra penche avec la chaise (`suiviTete`) ; balancement doux (`amplitudeAssis`), [Z] le pousse (`amplitudeForte`), [S] le freine ; [E] pour se lever (devant la chaise). On peut regarder, changer d'objet, fumer.
- La partie `bascule` roule sur ses patins (arcs de rayon `rayonPatins`) sans glisser.
- `OccupeeParUnPnj` : Stanley y est assis au début du tutoriel ; elle se balance seule, on ne peut pas s'y asseoir.

## L'herbe du terrain : bâtiments et broutage (`HerbeTerrain`)

Seul `HerbeTerrain` touche aux brins du terrain Unity en jeu, par terrain (`Terrain.activeTerrains` : celui qui couvre le point, au sol le plus proche en hauteur).

**Sous les bâtiments** :
- `HerbeTerrain.DegagerSous(Transform)` : l'herbe ne traverse pas **les meshes** d'un objet, quel que soit son prefab (aucune liste par prefab). Un mesh compte s'il touche le sol (pied à moins de 0,6 m du terrain ; un toit en l'air laisse l'herbe dessous) ; emprise = boîte du mesh tournée avec lui ; plans de plus de 900 m² (sols) ignorés.
- Appelée par `Deplacable.OnEnable` et `Deplacable.Poser` (sauf pâturages) et `MaisonDuTerrain.Livrer` (avant la sortie du sol). **Nouveau prefab non déplaçable** : appeler `HerbeTerrain.DegagerSous(transform)` à son apparition.
- Une case sous un bâtiment ne repousse jamais (`degagees`). Dans l'éditeur, les cases vidées en Play sont remises à la fermeture (sinon l'asset du terrain garderait les trous) ; un bâtiment déplacé laisse donc un trou jusqu'à la fin de la partie.

**Broutage** (`HerbeTerrainBroutage.cs`) :
- La nourriture, ce sont les **brins** (pas la couche peinte) : part d'herbe d'une case = 1 si elle a des brins, 0 sinon ; broutée : la part du temps de repousse écoulé.
- `Herbe(point, rayon)` (moyenne des cases), `Brouter(point, rayon)` (brins retirés, la case repart de 0, même à peine repoussée), `ChercherHerbe(depuis, rayonMax, rayonBouchee, minimum, out point)` (la touffe la plus proche).
- **Repousse** : `ReglagesRanch.joursRepousseHerbeCarte` (1 jour = `minutesParJour`) ; brins réécrits par paliers de 5 % (`Mathf.Round(origine × part)`), 96 cases/s au plus, par un objet caché « Herbe de la carte (repousse) ». Horloge : `Temps.MinutesEcoulees` (la nuit sautée ne compte pas). Revenue entière, la case est oubliée.
- **Sauvegarde** : `Partie.herbeBroutee` (terrain, case, âge) ; au chargement, l'herbe broutée de la session repousse d'un coup, puis celle de la partie est remise ; ancienne sauvegarde = herbe entière.
- Qui broute : les chevaux seulement (voir `Chevaux.md`, « Dehors, il broute »).
- **Le Bac à sable n'a pas de terrain Unity** (sol plan) : pas d'herbe de carte à brouter. Un pré d'essai y a été retiré à la demande de Benjamin.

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

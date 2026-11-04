# Animation procédurale des bêtes

Relu le 2026-10-28.

Le jeu adapte les gestes des bêtes au monde par-dessus leurs clips (Benjamin, 2026-10-28 : « une animation procédurale : quand il mange, ça
dépend de la hauteur » ; « attention aux déformations : il peut reculer et garder une bonne forme » ; « juste à la bonne hauteur, naturel » ;
« cette logique est ancrée dans le jeu, reste cohérent »). Premier usage : le cheval qui mange et boit à toute hauteur.

**Ce que c'est, concrètement** : chaque image, après l'Animator, un script recalcule des os (ici le cou) pour amener un bout (le museau) sur un point
du monde ; la pose finale n'est dans aucun clip. **Ce que ce n'est pas (encore)** : la marche, les virages, les pattes viennent toujours des clips.

## Les règles (apprises en se trompant)

1. **La base vient de vrais clips mélangés** par l'Animator (un blend tree), jamais d'un mélange de quelques os : mélanger seulement le cou ne
   relevait pas la tête (elle descend surtout par le dos) ; plier le dos levait les pattes avant (elles pendent de `spine_4`).
2. **Le calcul ne fait que les derniers centimètres**, chaque os dans sa limite naturelle (`angleMax`) depuis la base : jamais de cou replié
   (première version sans limites : tête repliée sous l'encolure, capture de Benjamin).
3. **La bête se place** pour que son geste tombe juste (face au meuble, à la distance mesurée pour la hauteur ; elle recule ou avance) : ce qui
   manque n'est jamais forcé dans les os.
4. **Le geste ne compte que s'il est vrai** : le cheval ne mange que placé, tête en bas dans le clip ET museau au repas (moins de 12 cm).
5. **Un essai commun et court par geste** (`CouProceduralPortee`, ~30 s) : la bête seule, le geste forcé, la cible à plusieurs hauteurs et
   distances ; il mesure reste et déformation, donne le réglage (où se tenir) et vérifie qu'aucune patte ne dépend de la chaîne.

## Les pièces

- **Contrôleur** (`Modeles/Cheval/Cheval.controller`) : l'état « Manger » est un blend tree 1D sur `HauteurRepas` : 0 = `idle_eating` (tête au
  sol, comme avant), 1 = `idle_main` (tête haute). Posé par la migration « Cheval : régler le contrôleur » (`AjoutModeleCheval.MangerAHauteur`,
  relançable ; aussi à la construction d'un contrôleur neuf). Les deux clips durent 12 s : la descente de la tête reste au même moment.
- `ChevalAnimation` : `HauteurRepasVoulue` (suivie à 1,5 / s), `PhaseTeteEnBas` (0 tête haute → 1 tête en bas, d'après le temps du clip :
  rampes 0,10-0,21 et 0,90-0,97), `TeteBaissee` (0,21-0,90), `EnRepos`, `ForcerManger` (essais), `AHauteurRepas`.
- `Animaux/ChaineProcedurale` (commune, sérialisable) : `Lier(os, boutLocal)`, `Resoudre(point)` : passes (`passes` 10) où chaque os prend `part`
  de la rotation qui amène le bout au point, sans dépasser `angleMax` depuis sa pose animée. `Reste`, `Deformation` (0 : base ; 1 : un os à sa
  limite), `BoutBase` (le bout avant le calcul : où le geste tombe naturellement), `Os`.
- `Chevaux/CouProcedural` (ordre -50 : après l'Animator, avant le regard et la crinière) : chaîne `neck_1` → `neck_2` → `head`, limites 20 / 25 /
  25°. Bout = bout du museau, trouvé dans le maillage `Corps`. Mélange des clips voulu = hauteur du repas entre la bouche tête au sol (~0,13-0,19 m)
  et tête haute (~1,73 m), relevées sur le cheval. Tirage du cou = `PhaseTeteEnBas` × fondu. `PorteePour(h)` = **là où sa bouche tombe
  naturellement** avec ce mélange : `porteeAuSol` 1,12 + `porteeParMelange` 0,9 × mélange, + une correction apprise en mangeant (où tombe
  vraiment la bouche de base, tête en bas). (Une formule « au mieux pour le calcul » le plaçait à 1,85 m : sa bouche tombait à 1,6 m et restait
  sur la rambarde.) **Vue Scène, cheval sélectionné, en Play** : os du cou (vert → rouge selon la déformation), museau (blanc), repas visé (jaune).
- `Ratelier.ZoneRepas` / `Abreuvoir.ZoneRepas` : la boîte de ce qui se mange (le foin qu'on voit, `niveauFoin` ; la surface de l'eau,
  `surfaceEau`), pas celle de tout le meuble (rambardes, pieds). `Cheval.ZoneRepasDe(meuble)`.
- `Cheval.AuMeuble` : le côté du meuble = celui de ses 4 axes qui va vers le milieu du box ; le repas = **dans la zone de repas**, sur sa ligne
  du milieu, en face du cheval le long du meuble (15 cm des bouts), 3 cm sous le foin / 2 cm sous l'eau ; sa place = repas + côté × `PorteePour(h)` ;
  il y va (droit en avant / en arrière s'il est en face), se met dans l'axe (moins de 10°) ; placé à 10 cm, il ne se replace qu'au-delà de 20 cm.
  Tête baissée seulement une fois placé. Le foin baisse en étant mangé : le repas le suit.

## Mesures (2026-10-28)

- `CouProceduralPortee` (mélange des clips + cou) : bouche de la base seule à 0,38 / 0,72 / 1,14 m pour un repas à 0,5 / 0,9 / 1,2 m ; meilleure
  distance 1,0 (sol) / 1,6 / 1,8 / 1,8 m. Avec le réglage : sol 6 cm (déformation 0,23), 0,5 m 2 cm (0,25), 0,9 m 3 à 9 cm (0,37 à 0,46).
- `ChevalBoxMange` — **critère : le museau DANS ce qui se mange** (au-dessus de l'emprise du foin / de l'eau, à moins de 12 cm de sa surface), en
  part du temps tête en bas ; capture une fois installé depuis 3 s, de haut. Bac : 100 %, déformation au pire 0,76. Râtelier : 100 %, museau à 1-2 cm
  du point visé, déformation 0,60 ; le foin baisse de 0,98 à 0,84 m en étant mangé, le museau suit. (Version d'avant : « 11 cm du point visé », mais le
  point était sur la rambarde : le museau mangeait la rambarde, capture de Benjamin.)

## Pas encore fait

- La crinière physique et le regard pendant le repas (pas vérifiés dans ces poses).
- D'autres gestes et d'autres bêtes (bœufs, poules : `PouleAnimation` mélange déjà deux gestes par hauteur, sans chaîne).

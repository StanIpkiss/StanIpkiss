# Bruits qui font peur : ce qui fait du bruit, ce qui l'entend

Dossiers : `Scripts/Animaux/Bruits.cs` (commun) ; `Scripts/Chevaux/PeurCheval.cs`, `ChevalPeur.cs` (le cheval) ; `Scripts/Vehicules/SonsVehicules.cs` (le klaxon).
Relu le 2026-11-08 (journal « Aucune » retiré ; `DirectionLibre` rend le nom du gêneur et sa distance, le texte n'est composé qu'au journal de fin de fuite ; objets de la désensibilisation en prefabs). **Compilé, pas essayé en jeu.**

## Le principe (Benjamin, 2026-11-05)

Beaucoup de bruits feront peur (klaxon, tir, tonnerre…), aux chevaux ou aux autres bêtes. **La source et la bête ne se connaissent pas** :

- la source dit « j'ai fait ce bruit, ici » : `Bruits.Emettre(bruit, position)`, une ligne, sans savoir qui est là ;
- `Bruits` passe chaque bête inscrite et calcule la force qui lui parvient : `force × (1 − distance / portée)` ;
- la bête reçoit `Entendre(BruitEntendu)` et **décide seule de sa réaction**.

Un `Bruit` a un **genre** (`GenreBruit`), une **force** (0 à 1) et une **portée** (m) ; il se règle dans l'inspecteur de sa source.

## Recettes

- **Un nouveau bruit** : un champ `[SerializeField] Bruit monBruit = new Bruit(GenreBruit.X, force, portee);` sur le script de la source, et `Bruits.Emettre(monBruit, position)` au moment voulu. Rien d'autre à toucher : toutes les bêtes l'entendent déjà. Son genre s'ajoute **à la fin** de `GenreBruit`.
- **Une nouvelle bête qui entend** : implémenter `IEntendBruits` (`PositionOreilles`, `Entendre`), `Bruits.Inscrire(this)` dans `OnEnable`, `Bruits.Retirer(this)` dans `OnDisable`. Sa réaction est à elle.

Repères de force, tout près : 0,6 klaxon (volte-face et trot) ; 1 un tir, sur une grande portée (grosse frayeur) ; un bruit sourd ou lointain sous 0,35 (simple alerte).

## Le cheval (`PeurCheval`, bloc « Peur » de l'inspecteur du Cheval)

| Force reçue × `sensibilite` | Réaction |
|---|---|
| sous `seuilAlerte` 0,15 | rien |
| dès 0,15 | **Alerte** : il râle, regarde d'où ça vient et s'éloigne de `distanceAlerte` 4 m au trot ; monté, il regarde seulement, le joueur garde la main |
| dès `seuilEcart` 0,35 | **Écart** : il fait volte-face à l'opposé du bruit, d'où qu'il vienne (`dureeVolte` 0,5 s, bond `distanceBond` 1,5 m), puis `distanceEcartFuite` 12 m au trot |
| dès `seuilFrayeur` 0,7 | **Grosse frayeur** : il pile (`freinageFrayeur`), se cabre sur place, fait volte-face, puis `distanceFrayeurFuite` 28 m au galop |

- **Il part toujours à l'opposé du bruit** (règle de Benjamin, 2026-11-05 : râler ne suffit pas, « il faut qu'il bouge »). **La fuite se compte en mètres, pas en secondes** : 1 s de trot ne faisait que 1 m (mesuré : il restait à 5,8 m du pick-up).
- **Il va à la vitesse de son allure, même avec des stats basses** (`allureAlerte`, `allureEcart`, `allureFrayeur`) : à ×0,7, son trot à 2,8 m/s restait sous le seuil du clip de trot (3) et il avait l'air de marcher. Le même défaut existe sur le trot ordinaire d'un cheval au plus bas (`ChevalAnimation.VuParLeControleur` ne tient pas compte des stats) : pas corrigé.
- Tenu (monté ou à la longe), il ne fait que `partRetenu` 50 % de ces distances. Il démarre `accelerationFuite` 3 fois plus vite qu'à l'ordinaire. Il prend la direction libre la plus proche de l'opposé (`Cheval.DirectionLibre`, 5 m de place, testée 4 fois par seconde) : il longe une clôture au lieu de s'y coller. Bloqué de tous les côtés (box), il s'arrête.
- Pendant sa réaction, il n'écoute plus : pas de saut, pas de descente, puis il rend la main tout seul.
- **Jamais d'éjection**, et jamais de chute due à la peur : le freinage automatique reste actif devant une clôture.
- **`repit` 2,5 s** : un bruit qui n'est pas plus fort que le dernier ne fait plus rien. Klaxonner sans arrêt ne le fait pas sauter sans arrêt.
- **Il ne réagit pas** pendant une séance d'éducation, un soin ou un mini-jeu (`EnSoin`), le rodéo, le sprint, une chute, une glisse, ni en montant ou descendant (`Cheval.PeutAvoirPeur`).
- **La volte-face n'a pas de clip** : le corps pivote et glisse le temps du bond. À revoir si ça se voit trop.
- Monté, l'écran tremble un instant (`secousseVolte`, `secousseFrayeur`).
- Chaque bruit qui fait réagir un cheval s'écrit dans la console : `Ranch : peur : … entend … à … m, force reçue … : Reaction`, avec « occupé » ou « répit » s'il est ignoré (une force sous le seuil d'alerte, « Aucune », ne s'écrit plus : un klaxon faisait une ligne par cheval à portée) ; chaque fuite aussi : mètres parcourus, distance au bruit avant et après, écart à l'opposé, ce qui l'a gêné, dans un box ou non. C'est la mesure de départ pour régler.

## Le klaxon (`Vehicule`, tous les véhicules conduits)

[H] tenu au volant (`toucheKlaxon`). `bruitKlaxon` : force 0,6, portée 35 m, soit un écart à moins de 14 m environ, une alerte à moins de 26 m, rien au-delà. Tenu, les bêtes l'entendent toutes les `intervalleBruitKlaxon` 1,5 s. Son fabriqué par code (`SonsVehicules.Klaxon`, deux notes tenues et écrêtées), volume et distance réglables. Pas pendant la pause ni quand le tutoriel immobilise le véhicule.

## Essayer

- **À pied ou au volant** : klaxonner près d'un cheval libre et regarder.
- **Monté** (on ne peut pas klaxonner en selle) : dans l'éditeur, [J] (`toucheEssai`) fait un bruit à 3 m du cheval, de force `forceEssai` : 0,7 donne un écart, 1 une grosse frayeur. Ne marche pas dans le jeu compilé.

## La désensibilisation (2026-11-05, compilée, pas essayée)

Première compétence du cheval de particulier. Son niveau retire sa peur : force reçue × `sensibilite` × (1 − niveau / 100). Avec un klaxon à 5 m (0,51) : 0 % écart, 33 % alerte (0,34), 66 % alerte faible (0,17), 100 % rien.

**Séance** (`SeanceDesensibilisation`, bloc de `Cheval`), lancée depuis la fiche, onglet Particulier :

- **Dès le lancement, les objets sont dans la carrière** (`ObjetEffrayant`, `places`) : bâche, drapeau, bidon. **Ils disparaissent à la fin**, réussie, ratée ou abandonnée. Formes provisoires sans collider. (2026-11-08, optimisation invisible : leurs matériaux viennent de `MateriauxPartages`, un par couleur et un pour tous les traits, au lieu d'un par forme ; la touche d'apaisement est mise en cache.) **En prefabs depuis le 2026-11-08** (exercice gardé) : `Prefabs/Chevaux/Resources/SeancesCheval/ObjetEffrayantBache`, `…Drapeau`, `…Bidon`, créés par « Ranch > Migrations > Chevaux : prefabs des objets des séances », même forme que le code, réglables là (`mobile` : ce qui bouge) ; sans prefab, la forme est faite par code. Le cerne reste tracé par code (rayon `distanceContact`). Voir `Education.md`.
- Objectif « Aller à la carrière », puis, monté dans la carrière, « Amener le cheval à la bâche », avec un point par objet et un point rouge par erreur. L'objet à atteindre est cerné de jaune, à `distanceContact` 2,4 m : y entrer, c'est gagné.
- **Tension** (0 à 1) à moins de `rayonTension` 9 m de l'objet : elle monte quand il avance (`monteeLoin` 0,2 à `monteePres` 0,6 par seconde, `facteurVite` ×3 plus vite que le pas), descend à l'arrêt (`descente` 0,6/s). L'écran tremble avec elle (`secousseMax`) ; il râle à 0,7 et souffle quand elle retombe.
- **[H]** (`toucheApaiser`, le repère de l'approche) : pendant `dureeApaise` 1,5 s, elle monte 2 fois moins vite et descend 2 fois plus vite ; un appui toutes les `delaiApaiser` 2 s.
- **Il se cabre** (`nombreCabrages` 1 à 2 par séance, tirés au sort, chacun devant un objet différent, à une distance tirée entre 3,5 et 6,5 m : `distanceCabrage`) : il s'arrête, le joueur perd les commandes et le calme au **clic gauche**, comme au lasso : `calmeDepart` 0,35, `gainParClic` 0,08 par clic, `perteParSeconde` 0,22, soit au moins 3 clics par seconde. L'anneau `RepereCalme`, sous le viseur, sans texte, montre où il en est, avec en son centre une souris dessinée par code dont le bouton gauche clignote. Calmé : il souffle, sa tension revient à zéro, rien n'est compté. Calme à 0 : un écart, une erreur. Le clip en cours va toujours à son terme avant qu'il reparte.
- **Tension à 1** : vraie réaction de peur, un écart loin de l'objet (`PeurCheval.Effrayer`). C'est une erreur. À `erreursPourPerdre` 2 erreurs, la séance est ratée (Benjamin, 2026-11-05).
- 3 séances réussies = 100 %, une ratée n'apporte rien ni n'enlève rien.
- **Chaque séance réussie durcit un peu la suivante** (Benjamin, 2026-11-05 : « une petite difficulté en plus ») : la 1re ne change pas ; ensuite, par séance déjà réussie, sa tension monte `tensionParPalier` 10 % plus vite et son calme se perd `calmeParPalier` 15 % plus vite. Pour le tenir au clic : 2,75 clics par seconde à la 1re séance, 3,2 à la 2e, 3,6 à la 3e. Le niveau de la séance se lit sur le curseur de débogage : sous 34 %, 1re ; sous 67 %, 2e ; au-delà, 3e.
- Débogage : « Ranch > Débogage > Élevage » : curseur de niveau et bouton « Tester la désensibilisation » (cheval reposé, joueur dessus, séance relancée à neuf, en un clic). Journal : `Ranch : désensibilisation : …`.

**Pas encore fait** : pas de stats de particulier (`versParticulier`). Depuis la fiche, commencer une spécialisation efface l'autre, après confirmation (`Education.md`).

## La suite prévue

- `GenreBruit` permettra d'habituer un cheval à un bruit plutôt qu'à un autre.
- **Spécialités** (proposition validée le 2026-11-05, à coder avec elles) : tous les chevaux ont peur au départ ; compétition nerveux (plus sensible) ; centre équestre placide (moins sensible) ; **seul le particulier arrive au calme total**.
- **Bovins, poules** : pas encore branchés (`IEntendBruits` à ajouter). Piste pour un bovin : la même fuite que le rabattage, à l'opposé du bruit.
- **Cheval sauvage** : ignoré pour l'instant (`BeteSauvage` le mène). Piste : le faire fuir.
- **Autres sources de peur** : une bâche ou un taureau ne font pas de bruit ; ils pourront appeler la même réaction du cheval (`PeurCheval.Entendre`), à voir avec l'exercice de désensibilisation.

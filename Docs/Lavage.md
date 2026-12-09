# Saleté du cheval, lavage au tuyau et brossage

Dossier : `Assets/Ranch/Scripts/Chevaux/` (`Salissure`, `PosteLavage`, `RangementTuyau`, `LavageCheval`, `Pelage`, `PelageModele`), `Scripts/Objets/` (`TuyauArrosage`,
`Brosse`, `CordeSimulee`), `Scripts/Meteo/` (`ZoneSalissante`), `Scripts/Commun/MiniJeu.cs`.
Générateurs : `Editor/ConstructeurSalissure.cs` (texture et matériau de boue, zones d'essai), `Editor/ConstructeurLavage.cs` (poste, pistolet).
Résumé court dans `Chevaux.md`. Relu le 2026-12-09 (performances : la poussière de l'air seule ne redessine la peau sale que toutes
les 2 s, au lieu de 10 fois par seconde ; ce qui se voit — boue, lavage, séchage — reste à 10 par seconde ; couleur calculée par zone,
plus par sommet. Mesuré : 4,8 ms par image pour 5 chevaux avant) ; 2026-11-12 (fiche allégée : historique retiré).

## En une phrase

Le cheval se salit selon le sol (poussière, terre, boue), partie par partie ; le joueur le lave dans son box au tuyau, en arrosant chaque partie
sale au clic gauche : la boue part exactement là où le jet frappe. Le même mini-jeu sert à brosser le pelage.

## 1. La saleté (`Salissure`, sur le cheval)

- Cinq **zones** : 4 pattes (0 AvG, 1 AvD, 2 ArG, 3 ArD) et le corps (4). Chacune : **quantité** (0 propre, 1 couvert), **couleur**, **humidité** (boue fraîche sombre et luisante, sèche en 240 s). Visibles dans l'inspecteur (section « État »).
- **Ce qui salit** (`ZoneSalissante.Lire`, 4 fois/s sous les sabots), dans l'ordre : une `ZoneSalissante` de la scène (boîte X × Z : matière + force) ; sinon la couche du terrain (« Terre » → terre, « Sable » / « Eboulis » → poussière, « Boue » → boue ; herbe, roche, asphalte : rien) ; sinon un `SolPoussiereux` (sable de la carrière).
- **Trois matières** (`profils`) : poussière (0,004/m, plafond 0,45), terre (0,012, plafond 0,85), boue (0,03, plafond 1). Chaque patte reçoit `dépôt × mètres × force` jusqu'au plafond : la poussière ne couvre jamais le cheval, la boue oui. Le corps reçoit des éclaboussures (`eclaboussureCorps`, plus fortes à vitesse élevée). Couleur = dernière matière déposée. Empoussièrement lent avec le temps, même au box.
- **Propreté** (`Cheval.Proprete`, 0-100) = 100 × (1 − saleté), pattes 55 %, corps le reste. Sous 30, la santé remonte moins vite ; compte dans la qualité du cheval.
- **Rendu** (provisoire) : une « coque » de boue (copie un peu plus épaisse de chaque morceau, 3 cm) avec une texture générée (`Genere/Textures/BoueChevalCouleur.png`, alpha = masque qui monte vers le bas ; `BoueChevalNormale.png`). Le matériau découpe par seuil : plus c'est sale, plus la boue couvre (d'abord le bas des pattes, par taches). Couleur, seuil, lustre par morceau (`MaterialPropertyBlock`). Poil mouillé (`Mouiller`) : s'assombrit et luit, sèche en 90 s.

## 2. Le poste de lavage (`PosteLavage`)

Un seul poste, contre le mur d'entrée de l'écurie, à gauche de la porte (prefab `Chevaux/PosteLavage` dans l'`Ecurie`) : enrouleur, pistolet sur son bras, mini-jeu (objet « Lavage »), zone « Rangement ».

- **Prendre** : [E] sur le pistolet ou sur le rouleau (grande zone de visée, `RangementTuyau`). C'est un `ObjetTenu` (`TuyauArrosage`).
- **Le tuyau est une vraie corde** (`CordeSimulee`, Verlet, 32 points), attachée à l'enrouleur (`FixerFin`) et au pistolet. Il se déroule en s'éloignant (au plus `longueur`, 22 m) ; en revenant, le déroulé reste au sol en boucles. Frotte au sol (`gardeAuSol` 6 cm : la dalle et la paille n'ont pas de collider), s'accroche aux obstacles, ignore joueur, cheval et bêtes.
- **Le laisser, le ranger** : [G] le laisse par terre ; tuyau en main, [E] sur l'enrouleur le range. Jamais rangé tout seul. Trop loin de l'enrouleur, le pistolet échappe des mains (« Le tuyau est trop court »).
- Non sauvegardé : retourne au poste au chargement.

## 3. Le mini-jeu de lavage (`LavageCheval`, un `MiniJeu`)

1. **Lancer** : tuyau en main, viser un cheval **dans son box** (porte ouverte), [E]. Hors box ou cheval propre : refus.
2. **Les parties** : zones dont la saleté dépasse 0,02, **la plus sale d'abord**.
3. **Une partie à la fois** : caméra de profil face à la partie (patte : 1,1 m, basse ; corps : 1,6 m). **Clic gauche maintenu** : le jet coule ; la souris promène le point visé, borné à la partie ; le pistolet, en bas à droite près de la caméra, le vise.
4. **Les cases** (0,22 m) : le jet nettoie les cases à `rayonJet` du point visé, `secondesParCase` (0,6 s) chacune. Il faut arroser **toute** la partie ; à la fin, ce qui reste disparaît.
5. **Partie suivante** : pause 0,8 s, puis la caméra tourne autour du cheval (par l'arrière) jusqu'au côté de la partie suivante. Plus rien de sale : fin. [E] quitte à tout moment (les trous disparaissent, la saleté restante se réaffiche selon sa quantité).
6. Pendant le geste : cheval en place (`Cheval.EnSoin`), fiche des jauges cachée, souris plus douce (`sensibiliteSouris` 0,4, via `MiniJeu.FacteurSouris`).

## 4. Voir ce qu'on enlève

- **La boue part où le jet frappe** (`Salissure.Geler` / `Nettoyer` / `Degeler`) : au début d'une partie la saleté est figée ; à chaque image de clic, un rayon du pistolet vers le point visé est testé sur les triangles des coques de la zone (Möller-Trumbore, sans collider) et perce un trou de `rayonJet` dans une copie de la texture de boue (128 × 128, bord doux ; texels ramenés au monde par les UV du triangle). La texture d'origine doit être lisible (réglée par le générateur). **Limite connue** : les six faces d'un cube partagent les UV : laver un flanc perce aussi le flanc opposé.
- **L'eau** (particules étirées) : jet continu qui s'arrête sur le cheval (durée de vie selon la distance), éclaboussures et brume à l'impact (sous-systèmes de mort), filets qui ruissellent, poil qui s'assombrit. Impact volontairement discret ; réglages dans `LavageCheval.CreerEau`.
- **Ce qui gêne la vue est caché** : un tube de `rayonDegagement` (0,3 m) de la caméra à la partie, et autour de la caméra ; les rendus des colliders trouvés (bac, cloison, autre cheval…) sont désactivés, sauf cheval lavé, joueur, pistolet, terrain, puis rétablis. Seul ce qui a un collider est caché (pas les barreaux).

## 5. Le brossage (même mini-jeu, sur le pelage)

`LavageCheval.Brosser(cheval, mains, brosse)` (depuis « Brosser » dans la colonne des actions, `Brosse.Brosser`) : même geste avec la brosse à la place du pistolet, sur le **pelage** (`Pelage`), pas la saleté. Voir aussi `Elevage.md`, « les soins ».
- Un cheval sale ne se brosse pas : le laver d'abord. Pas besoin d'être au box.
- Composant créé par code sur un objet à part (`BrossageCheval`) : **pas d'inspecteur, les réglages du brossage sont sur le prefab `Objets/Brosse`**.
- Sans `PelageModele` sur le cheval, la brosse le pose au lancement, avec un avertissement.

**Vue du joueur** (`PoserVueJoueur`, Benjamin : « caméra au niveau du joueur, on doit voir ce qu'on brosse ») :
- Le joueur se tient à côté de la partie, de son côté, à `distanceAuCheval` (0,75 m) du poil, yeux à 1,60 m ; pour le dos, rehaussés de `rehausseDos` (0,5 m, comme sur un marchepied). Il regarde le milieu de la partie (médiane des racines des mèches au-dessus de 55 % de la hauteur du dos, ramenée sur la peau).
- Repère : un plan face à la caméra ; la souris promène la brosse à l'écran et la brosse se pose où le regard touche le cheval (`PelageModele.Contact`, rayon contre les triangles du corps posé, sans collider) ; hors du cheval, elle glisse le long du bord. Changement de vue en `dureeChangementVue` (0,7 s). Souris : `sensibiliteSouris` (0,4) sur la brosse. Brosse ramenée à `longueurMiniJeu` (20 cm).

**Tout le cheval, des deux côtés** : 8 parties, côté du joueur (encolure, dos, flanc, croupe : codes 10-13) puis l'autre en revenant (codes 20-23). D'un côté à l'autre, la vue fait le tour par l'arrière en s'écartant d'1 m (`AutourDuCheval`, 3 × `dureeChangementVue`). Une zone n'est finie qu'après ses deux côtés ; d'ici là, son emmêlement baisse de moitié par côté et l'autre côté reste figé (`Pelage.Geler`).

**La partie, c'est ce qu'on voit** (`PelageModele.CommencerPartie`) : les mèches de la zone visibles de l'œil. Leurs racines projetées donnent les limites de la brosse (5 % des plus isolées exclues de chaque côté). **Avancement = part de ces mèches couchées** ; finie à `partFinie` (85 %), pourcentage affiché de 0 à 100 % jusqu'à ce seuil. Durée mesurée : ~11,6 s de brossage par côté (+ ~1,5 s de glissements). Les cases ne servent plus qu'au lavage (et à un cheval sans maillage lisible).

**« Brossé ! » = plus rien de ce côté** (Benjamin : « il reste des poils et il dit que c'est terminé ») : `PelageModele.FinirPartie` couche tout ce qui reste de la zone côté œil (bas du flanc, avant-bras, bords compris) ; au dernier côté, tout ce qui reste. La zone passe à 0 à la fin de la pause (`FinirLaZone`), après l'animation : rien ne disparaît d'un coup.

**Ce qui est sous la brosse se brosse** (`PelageModele.Coucher`) : à `rayonPoils` (0,12 m) du regard vers le point frotté, à moins de 2 × ce rayon en profondeur (une sphère autour du point laissait debout des mèches visibles en biais). Les mèches se raccourcissent vers leur racine et s'enfoncent en 0,35 s, **dans tous les pelages du modèle** (complet et `Pelage_LOD1` : sans LODGroup, ils sont dessinés l'un sur l'autre). Une fois sur trois (`poussiereParMeche` 0,35), une petite bouffée de poussière très légère (opacité 0,14, beige clair). **Refusé** : les brins de poil qui volaient (retirés à la demande de Benjamin). Le corps perd ses nuances non brossées sous la brosse (alpha des couleurs de sommets sur une copie du maillage ; le shader multiplie le désordre par cet alpha). Pendant la partie, le reste garde le désordre du début (`Pelage.ZoneAffichee`).
- Le cou bouge d'environ 10 cm pendant `idle_main` : le joueur suit des yeux, mais un balayage mécanique peut manquer des poils.

**Le son** (`Brosse.Frotter`) : volume et hauteur suivent la vitesse de la brosse sur la peau (plein à `vitessePleinVolume`, 1,2 m/s) ; immobile ou sans clic, silence. Variantes : liste `sonsFrottement` du prefab `Brosse` ; à chaque coup (départ, demi-tour, ou plus de `dureeMaxVariante` 1,5 s), un autre son au hasard (jamais le même deux fois de suite), depuis un endroit au hasard du fichier, hauteur ±`variationHauteur` (6 %), volume −`variationVolume` (jusqu'à 15 %), fondu `fonduVariantes` (0,12 s) entre deux AudioSource. Liste vide : trois souffles fabriqués par le jeu.

## 6. Mise en place

Faite par les générateurs (`ConstructeurSalissure`, `ConstructeurLavage`) : texture et matériau de boue (jamais écrasés), `Salissure` sur le cheval, flaque de boue (22, 0, 28) et champ de terre (22, 0, 38) dans le bac à sable, prefabs `Objets/TuyauArrosage` et `Chevaux/PosteLavage` dans l'`Ecurie`. Les anciens menus de migration « Chevaux : … » sont retirés (migrations jouées).

## 7. Ce qui est provisoire

Eau du tuyau illimitée ; saleté non sauvegardée ; rendu en blockout (coques, copie de texture percée) : avec le vrai modèle, la saleté deviendra un matériau ou un shader à masques par zone (voir « À améliorer plus tard » dans `Chevaux.md`).

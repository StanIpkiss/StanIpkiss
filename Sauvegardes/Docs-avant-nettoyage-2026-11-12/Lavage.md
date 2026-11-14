# Saleté du cheval et lavage au tuyau d'arrosage

Dossier : `Assets/Ranch/Scripts/Chevaux/` (`Salissure`, `PosteLavage`, `RangementTuyau`, `LavageCheval`), `Scripts/Objets/` (`TuyauArrosage`,
`CordeSimulee`), `Scripts/Meteo/` (`ZoneSalissante`), `Scripts/Commun/MiniJeu.cs`.
Générateurs : `Editor/ConstructeurSalissure.cs` (texture et matériau de boue, zones d'essai), `Editor/ConstructeurLavage.cs` (poste, pistolet).
Résumé court dans `Chevaux.md` ; cette fiche explique la mécanique de bout en bout. Relu le 2026-11-01 ; brossage sur le modèle animé (cadrage, mèches couchées, son) revu le 2026-10-27.

## En une phrase

Le cheval se salit selon le sol sur lequel il marche (poussière, terre, boue), partie par partie ; le joueur le lave dans son box avec le tuyau
d'arrosage, en arrosant chaque partie sale au clic gauche, et la boue part exactement là où le jet frappe.

## 1. La saleté (`Salissure`, sur le cheval)

- Cinq **zones** : les 4 pattes (0 AvG, 1 AvD, 2 ArG, 3 ArD) et le corps (4). Chacune a une **quantité** (0 propre, 1 couvert), une **couleur** et une
  **humidité** (la boue fraîche est sombre et luisante, puis sèche en 240 s). Elles sont visibles dans l'inspecteur du cheval (section « État »).
- **Ce qui salit** (`ZoneSalissante.Lire`, 4 fois par seconde sous les sabots), par ordre : une `ZoneSalissante` de la scène (boîte X × Z : matière +
  force) ; sinon la couche de sol du terrain (« Terre » → terre, « Sable » / « Eboulis » → poussière, une couche « Boue » → boue ; l'herbe, la roche,
  l'asphalte ne salissent pas) ; sinon un `SolPoussiereux` (le sable de la carrière).
- **Trois matières** (`profils`) : poussière (0,004 par mètre, plafond 0,45), terre (0,012, plafond 0,85), boue (0,03, plafond 1). Chaque patte reçoit
  `dépôt × mètres × force` jusqu'au plafond de la matière : la poussière ne couvre jamais le cheval, la boue oui. Le corps reçoit des éclaboussures
  (`eclaboussureCorps`, plus fortes quand il va vite). La couleur est celle de la dernière matière déposée (la boue recouvre la terre). Il
  s'empoussière aussi doucement avec le temps, même au box.
- **Propreté** (`Cheval.Proprete`, 0-100, affichée avec faim, soif, santé) = 100 × (1 − saleté), les pattes comptant pour 55 %, le corps pour le reste.
  Sous 30, la santé remonte moins vite ; elle compte dans la qualité du cheval.
- **Rendu** : une « coque » de boue (copie un peu plus épaisse de chaque cube du modèle, 3 cm) avec une texture de boue générée par code
  (`Genere/Textures/BoueChevalCouleur.png`, dont l'alpha est un masque de couverture qui monte vers le bas, et `BoueChevalNormale.png`). Le matériau
  découpe par seuil : plus la zone est sale, plus le seuil baisse et plus la boue couvre (d'abord le bas des pattes, par taches). Couleur, seuil et lustre
  sont posés par morceau (`MaterialPropertyBlock`). Le poil mouillé (`Mouiller`) s'assombrit et luit, puis sèche en 90 s.

## 2. Le poste de lavage (`PosteLavage`)

Un seul poste, contre le mur d'entrée de l'écurie, à gauche de la porte (prefab `Chevaux/PosteLavage` dans l'`Ecurie`) : un enrouleur, le pistolet sur son
bras, le mini-jeu (objet « Lavage ») et la zone « Rangement ».

- **Prendre** : [E] sur le pistolet, ou sur le rouleau (grande zone de visée, `RangementTuyau`) : « Prendre le tuyau d'arrosage ». C'est un objet de
  l'inventaire (`TuyauArrosage`, un `ObjetTenu`).
- **Le tuyau est une vraie corde** : la physique du lasso (`CordeSimulee`, Verlet, 32 points), attachée à l'enrouleur par un bout
  (`FixerFin`) et au pistolet de l'autre. Il se **déroule à mesure qu'on s'éloigne** (jamais plus de `longueur`, 22 m) et, quand on revient, ce qui est
  déroulé **reste au sol en boucles**. Il tombe, frotte sur le sol (`gardeAuSol` 6 cm, car la dalle et la paille n'ont pas de collider) et s'accroche aux
  obstacles ; il ignore le joueur, son cheval et les bêtes.
- **Le laisser, le ranger** : [G] laisse le pistolet par terre (le tuyau derrière lui). Pour le ranger, tuyau en main, [E] sur l'enrouleur : « Ranger le
  tuyau d'arrosage ». Il ne se range jamais tout seul. Trop loin de l'enrouleur, le pistolet échappe des mains et reste au sol (« Le tuyau est trop court »).
- Non sauvegardé : au chargement d'une partie, il retourne au poste.

## 3. Le mini-jeu de lavage (`LavageCheval`, un `MiniJeu`)

1. **Lancer** : tuyau en main, viser un cheval **dans son box** (porte ouverte) : « Laver le cheval » ([E]). Hors box : « Il doit être dans son box pour
   être lavé ». Propre : « … est propre ».
2. **Les parties** : les zones dont la saleté dépasse 0,02, **la plus sale d'abord**. Le texte du bas donne « Partie 2/5 : patte avant droite (45 %) ».
3. **Une partie à la fois** : la caméra se met de profil face à la partie (patte : 1,1 m, basse ; corps : 1,6 m). **Clic gauche maintenu** : le jet coule ;
   la souris promène le point visé, borné à la partie ; le pistolet, tenu près de la caméra en bas à droite, le vise. Sans clic, pas de jet.
4. **Les cases** : la partie est découpée en cases (0,22 m). Le jet nettoie les cases à `rayonJet` du point visé ; chacune demande `secondesParCase` (0,6 s).
   Il faut arroser **toute** la partie ; le pourcentage monte avec les cases faites. Quand tout est fait, ce qui reste disparaît.
5. **Partie suivante** : « … : propre ! », une pause (0,8 s), puis la caméra **tourne autour du cheval** (par l'arrière) jusqu'au côté de la partie suivante
   (pattes gauches : côté gauche ; droites : côté droit ; corps : le côté où elle est). Plus rien de sale : « Le cheval est propre ! », le mini-jeu se ferme.
   [E] le quitte à tout moment (les trous de boue disparaissent et la saleté restante se réaffiche partout selon sa quantité).
6. Pendant le geste : le cheval reste en place (`Cheval.EnSoin`), la fiche des jauges est cachée, la souris est plus douce (`sensibiliteSouris` 0,4,
   par `MiniJeu.FacteurSouris`).

## 4. Voir ce qu'on enlève

- **La boue part où le jet frappe** (`Salissure.Geler` / `Nettoyer` / `Degeler`) : au début d'une partie la saleté s'affiche figée ; à chaque image de clic, un
  rayon du bout du pistolet vers le point visé est testé sur les triangles des coques de la zone (Möller-Trumbore, sans collider) et perce un trou de
  `rayonJet` dans une copie de la texture de boue (128 × 128, alpha à 0, bord doux ; chaque texel est ramené au monde par la carte UV du triangle). La
  texture d'origine doit être lisible (la migration règle son import). Les six faces d'un cube partagent les UV : laver un flanc perce aussi le même
  endroit du flanc opposé.
- **L'eau comme un fluide** (particules étirées, goutte douce) : un jet continu qui s'arrête sur le cheval (sa durée de vie suit la distance), à l'impact
  des éclaboussures et de la brume (sous-systèmes de mort des gouttes du jet), des filets qui ruissellent vers le bas, et le poil qui s'assombrit.
  L'impact est volontairement discret ; réglages dans `LavageCheval.CreerEau`.
- **Ce qui gêne la vue est caché** : un tube de `rayonDegagement` (0,3 m) est testé de la caméra à la partie, et autour de la caméra ; les rendus des
  colliders trouvés (le bac, une cloison, un autre cheval…) sont désactivés, sauf le cheval lavé, le joueur, le pistolet et le terrain, puis rétablis dès
  qu'ils ne gênent plus et à la fin. Seul ce qui a un collider est caché (pas les barreaux).

## 4 bis. Le même mini-jeu pour brosser (mais ce n'est pas du lavage)

`LavageCheval` sert aussi à **brosser** (voir `Elevage.md`, « les soins ») : `LavageCheval.Brosser(cheval, mains, brosse)` fait le même geste avec la brosse tenue (agrandie, détachée de la caméra) à la place du pistolet, mêmes cases,
mais sur le **pelage** (`Pelage`), pas sur la saleté : sans eau, par parties du corps (codes de partie 10 encolure, 11 dos, 12 flancs, 13 croupe), le **dos** vu d'en haut (repère à plat sur le dessus, `MiniJeu.HautCamera`). Un cheval sale ne se brosse pas : il faut le laver d'abord.
Le composant est créé par code sur un objet à part, `BrossageCheval` (`Brosse.Brosser`) ; le cheval n'a pas besoin d'être dans un box. **Il n'a donc pas d'inspecteur : les réglages du brossage sont sur le prefab de la brosse** (`Objets/Brosse`).

Sur le modèle animé (revu le 2026-10-27 après les retours de Benjamin : « trop long ; on ne voit pas ce qu'on brosse ; la caméra doit être au niveau du joueur » ;
banc : `ChevalBrossage`, `ChevalBrossageDuree`) :
- **La vue du joueur** (`PoserVueJoueur`) : le joueur se tient à côté de la partie, du côté où il est, à `distanceAuCheval` (0,75 m) du poil, les yeux à leur vraie
  hauteur (1,60 m mesuré) ; pour le dos, rehaussés de `rehausseDos` (0,5 m, comme sur un marchepied : à 1,60 m on ne voit pas le dessus du dos, à 1,74 m). Il regarde
  le milieu de la partie (médiane des racines de ses mèches au-dessus de 55 % de la hauteur du dos, ramenée sur la peau : les mèches des avant-bras tiraient le regard
  vers le ventre). Le repère est un plan face à la caméra, posé sur ce point (X le regard, Y le haut de l'écran) : la souris promène la brosse à l'écran, et la brosse
  se pose là où le regard touche le cheval (`PelageModele.Contact`, rayon contre les triangles du corps posé à l'image, sans collider). Hors du cheval, elle glisse
  le long du bord. D'une partie à l'autre, la vue glisse en `dureeChangementVue` (0,7 s). La vitesse de la souris pendant le brossage se règle sur la brosse (`sensibiliteSouris`, 0,4 ; 2026-10-28). La brosse est ramenée à une vraie longueur (`longueurMiniJeu`, 20 cm,
  mesurée sur ses maillages) et part du point regardé, sur la peau. Sans `PelageModele` sur le cheval (migration « Cheval : pelage non brossé » pas passée), la
  brosse le pose au lancement, avec un avertissement : avant, le brossage retombait sans rien dire sur l'ancien (cadrages du cheval en cubes, brosse ×1,6 devant la
  tête). Cette migration plantait (`?? AddComponent` sur un composant Unity absent : jamais ajouté) : corrigée le 2026-10-27.
- **Tout le cheval, des deux côtés** (2026-10-27, Benjamin : « pourquoi il ne brosse pas l'autre partie ? ») : 8 parties, le côté du joueur (encolure, dos,
  flanc, croupe : codes 10-13) puis l'autre en revenant (croupe, flanc, dos, encolure : codes 20-23). D'un côté à l'autre, la vue fait le tour par l'arrière du
  cheval en s'écartant d'1 m à mi-chemin (`AutourDuCheval`, en 3 × `dureeChangementVue`) : mesuré, jamais dans le cheval. Une zone n'est finie (emmêlement à 0,
  dégelée) qu'après ses deux côtés ; d'ici là, son emmêlement baisse de moitié par côté et ce qu'on voit de l'autre côté reste figé (`Pelage.Geler` garde le niveau
  du tout début). Avant, on ne brossait qu'un côté et la fin de chaque partie effaçait la zone entière, l'autre côté compris. Durée mesurée, cheval entier :
  21,9 s de brossage.
- **« Brossé ! » = plus rien de ce côté** (2026-10-27, Benjamin : « il reste des poils et il dit que c'est terminé ») : à la fin d'une partie,
  `PelageModele.FinirPartie` couche tout ce qui reste de la zone du côté de l'œil (mèches des deux pelages, y compris celles mal visibles : bas du flanc,
  avant-bras, bords) et le corps y reprend sa robe, avec l'animation habituelle ; au dernier côté d'une zone, tout ce qui reste de la zone. La zone ne passe à 0
  qu'à la fin de la pause (`FinirLaZone`), après l'animation : rien ne disparaît d'un coup. Mesuré avant : jusqu'à 101 + 62 mèches encore debout sur le flanc
  et 1 000 sommets non brossés sur la croupe après « brossé ! » ; après : 0 partout (banc `ChevalBrossageDuree`). Le cou bouge de 10 cm environ pendant l'animation
  de repos (`idle_main`) : le joueur suit les poils des yeux, mais un balayage mécanique peut en manquer.
- **La partie, c'est ce qu'on voit** (`PelageModele.CommencerPartie`) : les mèches de la zone visibles de l'œil (tirage sous le désordre, tournées vers lui, pas
  cachées par le corps). Leurs racines, projetées sur le plan, donnent les limites de la brosse (5 % des plus isolées laissées de chaque côté). **L'avancement est la
  part de ces mèches couchées** ; la partie est finie à `partFinie` (85 %) ; le pourcentage affiché va de 0 à 100 % jusqu'à ce seuil. Plus de cases (elles restent
  pour le lavage et pour un cheval sans maillage lisible). Mesuré (allers-retours en rangées de 18 cm à 1 m/s) : avant, l'encolure seule n'était pas finie en 40 s ;
  maintenant encolure 4,3 s, dos 1,3 s, flanc 4,6 s, croupe 1,5 s, 11,6 s en tout (+ ~1,5 s de glissement entre parties).
- **Ce qui est sous la brosse à l'écran se brosse** (`PelageModele.Coucher` avec le regard) : à `rayonPoils` (0,12 m) du regard de l'œil vers le point frotté, à moins
  de 2 × ce rayon en profondeur (en biais, sur le dos, une sphère autour du point touché laissait debout des mèches qu'on voyait sous la brosse : partie bloquée à 81 %).
  Les mèches s'y raccourcissent vers leur racine et s'enfoncent sous la peau en 0,35 s, **dans tous les pelages du modèle** (complet et allégé `Pelage_LOD1` :
  sans LODGroup, ils sont dessinés l'un sur l'autre ; seules celles du complet se couchaient, et rien ne semblait partir avant la fin du mini-jeu, 2026-10-27) ; celles qu'on voyait font monter, une fois sur trois (`poussiereParMeche` 0,35), une petite bouffée de poussière très légère (opacité 0,14, beige clair, qui flotte, grossit et s'efface ; les brins de poil d'avant ont été retirés à la demande de Benjamin). Et **le corps perd ses nuances non brossées sous la brosse** (alpha
  de ses couleurs de sommets, sur une copie de son maillage ; le shader multiplie le désordre de la zone par cet alpha). Pendant la partie, corps et mèches gardent le
  désordre du début (`Pelage.ZoneAffichee`) : rien ne change ailleurs. Partie finie : la zone passe à 0, tout ce qui en reste part.
- **Le son** (`Brosse.Frotter`) : un frottement dont le volume et la hauteur suivent la vitesse de la brosse sur la peau (plein à `vitessePleinVolume`,
  1,2 m/s) ; immobile ou sans clic, il se tait. **Plusieurs sons, en variantes** (2026-10-27) : la liste `sonsFrottement` du prefab `Brosse` (autant de fichiers
  qu'on veut) ; à chaque coup de brosse (on repart, on fait demi-tour, ou un coup dure plus de `dureeMaxVariante` 1,5 s), un autre son est tiré au hasard (jamais
  le même deux fois de suite), joué depuis un endroit au hasard du fichier, hauteur ±`variationHauteur` (6 %), volume -`variationVolume` (jusqu'à 15 %), avec un
  fondu enchaîné de `fonduVariantes` (0,12 s) entre deux voix (deux AudioSource sur la brosse). Liste vide = trois souffles de poils fabriqués par le jeu (bruit
  filtré, bandes et rythmes différents), en attendant les vrais sons. Banc : `ChevalBrossage` (3 coups → variantes différentes, aucune répétée d'affilée).

## 5. Migrations (menu « Ranch > Migrations »)

- « Chevaux : saleté évolutive (boue, terre, poussière) » : texture et matériau (une fois, jamais écrasés), composant `Salissure` sur le cheval, flaque de
  boue (22, 0, 28) et champ de terre (22, 0, 38) dans le bac à sable pour essayer.
- « Chevaux : tuyau d'arrosage de l'écurie » : prefabs `Objets/TuyauArrosage` et `Chevaux/PosteLavage`, poste ajouté à l'`Ecurie`, zones de visée, paille des
  box abaissée, texture de boue rendue lisible. Sans effet si déjà fait.

## 6. Ce qui est provisoire

L'eau du tuyau est illimitée ; la saleté n'est pas sauvegardée ; tout est en blockout (coques en cubes, copie de texture percée) : avec le vrai modèle de
cheval, la saleté deviendra un matériau ou un shader avec masques par zone (voir « À améliorer plus tard » dans `Chevaux.md`). La brosse du box reste un
accessoire sans effet.

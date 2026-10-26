# Saleté du cheval et lavage au tuyau d'arrosage

Dossier : `Assets/Ranch/Scripts/Chevaux/` (`Salissure`, `PosteLavage`, `RangementTuyau`, `LavageCheval`), `Scripts/Objets/` (`TuyauArrosage`,
`CordeSimulee`), `Scripts/Meteo/` (`ZoneSalissante`), `Scripts/Commun/MiniJeu.cs`.
Générateurs : `Editor/ConstructeurSalissure.cs` (texture et matériau de boue, zones d'essai), `Editor/ConstructeurLavage.cs` (poste, pistolet).
Résumé court dans `Chevaux.md` ; cette fiche explique la mécanique de bout en bout. Relu le 2026-11-01.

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

`LavageCheval` sert aussi à **brosser** (voir `Elevage.md`, « les soins ») : `LavageCheval.Brosser(cheval, mains, brosse)` fait le même geste avec la brosse tenue (agrandie, détachée de la caméra) à la place du pistolet, mêmes cases, même perçage de trous dans une texture,
mais sur le **pelage** (`Pelage`), pas sur la saleté : sans eau, par parties du corps (codes de partie 10 encolure, 11 dos, 12 flancs, 13 croupe), le **dos** vu d'en haut (repère à plat sur le dessus, `MiniJeu.HautCamera`). Un cheval sale ne se brosse pas : il faut le laver d'abord.
Le composant est créé par code sur un objet à part, `BrossageCheval` (`Brosse.Brosser`) ; le cheval n'a pas besoin d'être dans un box.

## 5. Migrations (menu « Ranch > Migrations »)

- « Chevaux : saleté évolutive (boue, terre, poussière) » : texture et matériau (une fois, jamais écrasés), composant `Salissure` sur le cheval, flaque de
  boue (22, 0, 28) et champ de terre (22, 0, 38) dans le bac à sable pour essayer.
- « Chevaux : tuyau d'arrosage de l'écurie » : prefabs `Objets/TuyauArrosage` et `Chevaux/PosteLavage`, poste ajouté à l'`Ecurie`, zones de visée, paille des
  box abaissée, texture de boue rendue lisible. Sans effet si déjà fait.

## 6. Ce qui est provisoire

L'eau du tuyau est illimitée ; la saleté n'est pas sauvegardée ; tout est en blockout (coques en cubes, copie de texture percée) : avec le vrai modèle de
cheval, la saleté deviendra un matériau ou un shader avec masques par zone (voir « À améliorer plus tard » dans `Chevaux.md`). La brosse du box reste un
accessoire sans effet.

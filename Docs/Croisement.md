# Croiser des bovins

Relu le 2026-12-30 (PROTOTYPE ; la boucle entière essayée et validée par Benjamin). Scène d'essai seulement : `Essais/Croisement.unity`.

- Code : `Animaux/` (`RaceBovin`, `ReglagesCroisement`, `BovinRace`, `CorpsBovinRace`, `FormeRace`, `BovinNaissance`, `CorpsBovinNaissance`, `NaissanceVeau`, `VeauMou`, `EssaiCroisement`), `Paturage/` (`EnclosCroisement`, `MangeoireMelange`), `UI/` (`InteractionMangeoire`, `EtiquetteBotte`).
- Une bête **sans race** (tout le jeu d'aujourd'hui) ne change pas : même poids, même reproduction, même vente.

## Validé en jeu (Benjamin, 2026-12-30)

- **La boucle** : mener les deux bêtes, mélanger deux nourritures à la fourche, faire naître le veau, découvrir sa race. « Franchement, c'est nickel », « la boucle, elle est cool ».
- **La naissance** comprise : la vache couchée, le veau qu'on tire par les pattes, la poche, le séchage tout doux.
- La sauvegarde n'est pas encore codée (elle était prévue à la validation).

## La nouvelle règle, à tester la prochaine fois (décidée par Benjamin, 2026-12-30 ; PAS CODÉE)

- **« Une race plus une race est égale une nouvelle race. »** Les parents font la race.
- **« Ingrédient plus ingrédient est égal caractéristique. »** La nourriture ne choisit plus la race : elle donne les caractéristiques.
- **Les deux ensemble = « un nouveau veau »** : une nouvelle race, avec de nouvelles caractéristiques. Deux veaux de la même race peuvent donc être différents.
- **Pour le test** : « faire quelques bêtes, genre 2 ou 3, pas plus », pour voir « si c'est pas mal ». Pareil pour les mélanges.
- Remplace « deux races + un mélange = une race », encore dans le code : Black, Blue et Golden Baldy ont aujourd'hui les mêmes parents.

Ce qu'il en attend :
- **À quoi ça sert, le plus important** : comme dans *Schedule I*, les bêtes remplissent les besoins des clients, « les besoins des commerçants, tout ça ».
- La race doit se voir. Peut-être un client qui veut « une race précise ».

Ouvert :
- **Quelles caractéristiques** (« environ 2 ou 3 »), et laquelle vient de quel mélange. Pas forcément le poids ni la santé, ni « juste la viande ».
  - Pistes de Claude, pas validées : trèfle = tendre (diner, boucher), luzerne = fougueuse (rodéo), foin = belle robe (sellerie).
  - Pas retenu, « c'est pas précis » : viande, cuir et caractère comme trois notes de la race.
- **L'entretien** : pas convaincu par la même nourriture après la naissance (« plein de bêtes mélangées » au pâturage) ; « je te dis pas non, mais à réfléchir » ; peut-être des mangeoires différentes.
- Pousser « le côté les besoins ».

## Décidé (Benjamin, 2026-12-30)

- **La première formule** (remplacée, voir « La nouvelle règle ») : deux races différentes + un mélange de nourriture = une nouvelle race.
- **Une interface à la mangeoire** : « on peut ajouter des ingrédients ». Premier essai : foin, luzerne, trèfle. « Chaque nourriture a des propriétés. »
- **Elle dit ce qui va en sortir**, « avec le veau, quelle race, et qu'est-ce que ça fait », seulement si cette race est déjà née.
- **Jamais née = un point d'interrogation** : « quand on l'a jamais fait, on peut pas voir ce que c'est à l'avance ». REFUSÉ : l'ombre de la vraie bête, on la reconnaissait.
- **Il faut un vrai mélange** : « le foin, ça suffit pas », « il faut le foin plus la luzerne ». Une seule nourriture ne donne pas de race croisée.
- **L'interface : son image de référence** : un panneau clair fixé sur la mangeoire, en 3D. Bêtes, Ingrédients, Résultat estimé. Son bouton « Faire naître » est remplacé par la fin du mélange.
- REFUSÉ : les bulles (« c'est absolument pas ce que je voulais », « une interface plus design »).
- « La caméra se redresse en haut. »
- **« L'expérience la plus agréable possible »** au clic et à la découverte. Race jamais découverte : « une image de veau avec un point d'interrogation », puis « un effet où on découvre quand on le fait naître ».
- Abandonné après essai : choisir les ingrédients dans le panneau avant de les mettre.
- REFUSÉ : mettre depuis le panneau (« je veux pas qu'on garde la mécanique de mettre tout seul »).
- **À la fourche** : « on garde la mécanique avec la fourche », « c'est au joueur de mettre dans la mangeoire ».
- **Après essai (« je suis pas trop fan »)** : le panneau « sert pas à grand-chose », mais « il faudrait quelque chose qu'on puisse voir quand même ».
- **Mélanger à la fourche** : « un peu comme le foin et le fumier », « c'est la même mécanique ». (Avant : « là, c'est trop court ».)
- REFUSÉ après essai : le panneau « comme une pancarte » sur la mangeoire. « C'est pas lisible », « il faudrait que ça soit plus explicite ».
- REFUSÉ après essai : la ligne, « Mélanger » et la carte de naissance à l'écran du joueur. « C'est horrible », « on comprend rien », « pourquoi c'est sur le joueur ? ».
- **Son idée, avec trois images (« c'est ça l'idée »)** : « quand il regarde la mangeoire, il faudrait qu'il y ait l'interaction qui s'ouvre, avec les races qu'il y a ». Validée avant le code : « c'est exactement », « vraiment comme l'exemple ». VALIDÉ.
  - Dans le creux de la mangeoire, sans cadre ni panneau : texte clair et petites images sur le bois et le foin assombris.
- **Après essai (« déjà c'est beaucoup mieux »)** : tout est montré d'avance, « on comprend bien ». VALIDÉ.
  - « En haut, les bêtes avec leur race », « juste en dessous, les cases des ingrédients à mettre ».
  - REFUSÉ : le bouton « Mélanger » (« il faudrait absolument que tu l'enlèves et que tu laisses les carrés »). (Voir « Trois temps ».)
  - REFUSÉ : les mots « Nouvelle race ». À la place : « un carré avec l'image d'un bœuf grisé et un point d'interrogation ».
- **Trois temps (2e essai)** : VALIDÉ.
  - Au début, « pas de point d'interrogation, ni la case égale » : les races et les deux cases, rien d'autre.
  - Les deux aliments mis : « un mélanger ou quelque chose comme ça, qui prend la place de tout ». REFUSÉ ensuite : un carré par coup (« pas très fan de mélanger avec chaque coup »).
  - **Un symbole à la place** : « une fois qu'il a mélangé, il disparaît, et le joueur mélange, tout simplement. On pourrait essayer ça ». VALIDÉ.
  - **Le mélange fini, plus rien ne s'affiche** : « il faudrait qu'il ne voit plus le truc », « important ». Le « = » et le bœuf grisé « ? » sont retirés.
  - Les bottes de gauche et leurs boutons ne sont pas à faire : il prend dans les bottes de foin, à la fourche.
  - Sans « Rare » ni notes sur 5 (croissance, gabarit, résistance) : on garde les deux qualités actuelles.
- **La naissance** : « une petite mécanique de jeu où on fait sortir le veau de la maman ». « On va tester ça ». VALIDÉ.
  - Il faut « que la vache s'agite, ou qu'on ait un feedback » ; « on interagit d'abord sur la vache ».
  - « Qu'on puisse tirer le veau avec la souris », avec « une belle animation, quelque chose de joli ».
  - **2e essai** : « la vache se couche au sol », et « comme un rigid body » : à la souris, « il tire son corps par les pattes », « qu'on sente qu'il tire ».
  - REFUSÉ : la corde aux pattes et le symbole de souris (« je t'ai pas demandé d'ajouter un symbole »).
  - **Après essai (« c'est vraiment pas mal »)** : « dès qu'il est sorti, le joueur ne peut plus le tirer » (il pouvait l'orienter dans tous les sens).
  - REFUSÉ : essuyer le veau à la paille (« je t'ai pas demandé »). À la place, le liquide « s'enlève petit à petit », tout seul.
  - **2e retour (« franchement, c'est pas mal »)** : attention à la clôture, il ne doit pas « cogner un poteau ». Le changement de couleur doit être « plus doux ».
  - « Ajouter un effet de poche », « les poches liquides sur le veau ».
  - Proposé et accepté : on ne peut pas rater, la vache attend, pas de sang.
- REFUSÉ : un nom au-dessus des bêtes (« je suis pas très fan des noms au-dessus des pâturages, c'est pas ce que je veux pour les bêtes »).
- **Il doit dire qu'il faut mélanger** (un symbole, voir « Trois temps ») une fois les deux nourritures dedans (« j'ai pas compris qu'il fallait mélanger »). Exception à « aucun texte d'aide ».
- **La race de chaque bête doit se voir** (« on sait pas du tout ce que c'est comme race »), et le résultat aussi.
- **À tester, son accord (« on peut tester, ouais »)** : un visuel sur la mangeoire « qui réagit à ce que je fais ».
- **Sa référence : Schedule 1** : « t'as un visuel, t'as toutes les caractéristiques des drogues » ; ici, ce sont les bêtes et les races.
- **Le retour est instantané, à la mangeoire** : « il faut pas que je regarde sur mon téléphone ». Le téléphone n'est pas refusé : « là on se concentre sur la mangeoire ».
- REFUSÉ : l'interface « carrée, en plein écran ».
- **Le but** : le joueur met lui-même le foin et la luzerne, « et là, boum, il découvre la nouvelle race ».
- **Le joueur mélange lui-même** : « il doit mettre la nourriture dans la mangeoire et faire le mélange ». Mettre les deux = le mélange.
- REFUSÉ : l'écran qui passe au noir pendant le croisement (« je t'ai jamais demandé de faire une transition noir »). On ne coupe jamais l'image.
- REFUSÉ après essai : la propriété la plus forte choisit la race (4 parts de foin donnaient une croisée).
- **Validé (« c'est ça »)** : une propriété par ingrédient ; une seule paire de races pour commencer ; une couleur par nouvelle race.
- **Retirés avec son accord** : les deux box et la règle trop maigre / trop grosse. Copie : `Sauvegardes/Croisement-avec-box_2026-12-30/`.
- **Le petit pâturage pour coupler**, séparé du grand : « ça j'aime bien ». Pas besoin de fermer la barrière.
- **Tout petit d'abord** : « surtout voir la mécanique » ; les caractéristiques des bêtes, après.
- **Ensuite** : une nouvelle race, mélangée à son tour, « ça fait une nouvelle bête ». Pas dans ce premier essai.
- **Du foin, jamais de grain** : « je t'ai jamais parlé de graine ». REFUSÉ.
- On mène la bête **au lasso** (« on va prendre l'assaut »), pas au licol. Au pâturage, son poids ne bouge pas.
- **Rien n'est sauvé** pour l'instant (race, vache pleine, mangeoire, races découvertes). Prévu à la validation : à coder, sans doute avec les caractéristiques (sa réponse manque).
- Les croisées ne s'achètent pas. Hors du test : négociation, commandes, Hill, hommes de main, arbres.
- « Je n'ai aucun feedback des races » : au lasso, la fiche dit la race, vache ou taureau, et « Prête à croiser » en vert, ou ce qui bloque en rouge.

## Une nourriture = un trait (proposé par Claude, à valider ; noms, couleurs et chiffres aussi)

Foin : mange moins. Luzerne : plus lourde. Trèfle : viande plus chère. Le veau a les deux traits de son mélange.

| Race | Mélange | Poids (vache) | Prix au kilo | Appétit | Robe |
|---|---|---|---|---|---|
| Hereford | | 400 kg | 2 $ | × 1 | rousse, tête blanche |
| Angus | | 400 kg | 2 $ | × 1 | noire |
| Black Baldy | foin + trèfle | 400 kg | 4,50 $ | × 0,5 | noire, tête blanche |
| Blue Baldy | foin + luzerne | 600 kg | 3 $ | × 0,5 | gris-bleu, tête blanche |
| Golden Baldy | luzerne + trèfle | 600 kg | 4,50 $ | × 1 | dorée, tête blanche |

- Un taureau pèse × 1,25. Même race des deux côtés : n'importe quel mélange donne un veau de cette race. Mâle ou femelle au hasard.

## Comment ça marche

- **La mangeoire** est dans la clôture de l'enclos, on y travaille de dehors. Rien ne se clique, pas de [E] : tout se fait à la fourche.
- **Verser** : une fourchée de deux nourritures, prises dans les grosses bottes. Une troisième, ou deux fois la même : refusée.
- Une seule dedans : la fourche vide la reprend. Deux : la fourche vide mélange.
- **Mélanger** : 3 coups, le geste du bac à compost. Chaque coup compte, où que l'on pique : les brins des deux couleurs se croisent.
- **Bien mélangé** : les deux bêtes, lâchées, viennent manger toutes seules (6 s), puis la vache est pleine.
- **L'interaction** s'ouvre quand on regarde la mangeoire à moins de 3,4 m (`distanceDuRegard`), avec ou sans fourche, et se ferme quand on regarde ailleurs.
  - 1. Remplir : en haut les deux bêtes et leur race, dessous deux cases. La prochaine à remplir bat en doré.
  - 2. Mélanger : un symbole (fourche, deux flèches qui tournent) prend la place de tout. Il part au premier coup et le creux s'éclaire ; 4 s sans remuer : il revient.
  - Il faut toujours 3 coups, mais on ne les compte plus à l'écran.
  - 3. Le mélange fini, elle se ferme et ne se rouvre pas avant la naissance. S'il manque une bête, ou qu'une est empêchée : les cases reviennent, avec la raison.
  - Une bête empêchée : la raison en orangé. Une bête absente : des pointillés, « Vache ? » ou « Taureau ? ».
  - Le veau ne s'annonce plus à la mangeoire, même une race déjà née : on le découvre à la naissance.
- Les têtes prennent les couleurs de la race (`RaceBovin`) : une nouvelle race n'a pas besoin d'image. Images : `Resources/Croisement/`, dessinées par `Tools/Icones/icones_croisement.py`.
- Les grosses bottes gardent leur nom sur leur support.
- Naissance 30 s après (la vache attend le joueur), adulte en 1 min. La barrière, ouverte ou fermée, ne change rien.
- Conditions : adultes, santé de 60 au moins, vache pas déjà pleine, pas croisées.
- Luzerne et trèfle sont deux nourritures (`Nourritures/`), en paille comme le foin : vert foncé, vert clair (`FormePaille.Teinte`).
- **L'abattoir** : adulte et en bonne santé. Prix = poids × prix au kilo ; une croisée × 1,5 (déjà compté dans le tableau).

## La naissance (`NaissanceVeau`, un mini-jeu ; bêtes de race seulement)

- **Elle prévient** : message « La vache va mettre bas. », elle va là où il y a 4 m libres derrière elle (ni clôture, ni poteau), piétine, se balance, regarde son flanc, meugle. Après 5 s, elle se couche ; deux sabots dépassent.
- **[E] sur elle, une fois couchée** : la caméra se met de côté, le curseur apparaît. [E] à nouveau : on s'en va, le veau reste où il en est.
- **Tirer** : clic gauche tenu sur une patte ou la tête, elle suit la souris. Ce qu'on peut attraper s'éclaire sous le curseur. Ni corde, ni symbole, ni mains.
- Son corps est mou (`VeauMou`, des points reliés aux articulations) : ce qui est dehors pend et touche l'herbe, ce qui est dedans suit lentement.
- Il vient bien quand elle pousse (flancs qui se serrent), à peine entre deux. Les épaules passent plus lentement ; les hanches dehors, il glisse. On relâche, on reprend plus près.
- **Dès qu'il est sorti, il échappe des mains** : on ne peut plus l'attraper. Il retombe tout mou, puis se met sur le ventre, brun et mouillé : le même pour toutes les races.
- **La poche** : une peau humide et transparente, sans sang, dès les sabots (`VeauPoche`). Elle se déchire quand on tire, puis glisse du dos vers le ventre.
- **Il sèche tout seul**, en 10 s : le poil sombre s'éclaircit tout doucement, du dos vers les pattes. Il finit de sécher en se levant.
- Trop près d'une clôture, il se tourne un peu ou se couche plus près de sa mère.
- Une race jamais vue : des brins volent autour de lui quand il est debout.
- Il se lève en tremblant, en deux fois ; le nom de sa race et ses deux qualités au-dessus de lui, puis plus rien. Le vrai veau prend sa place.
- Sa mère reste couchée et le regarde, puis se relève en même temps que lui.
- Les autres bêtes s'écartent. Au lasso pendant l'attente : elle cherche une autre place une fois lâchée.
- Le veau mouillé : shader `Resources/Croisement/VeauMouille`, qui coupe aussi ce qui est encore dans la vache.

## Les réglages (inspecteur, relus à chaque lancement, jamais écrasés)

- `Assets/Ranch/Races/Croisement` : ingrédients, leur propriété et leur `trait`, coups pour mélanger (3), durée du repas, quel mélange donne quelle race, durées, prix des croisées ; la naissance (temps avant de se coucher, poussées, vitesse du veau, secondes de séchage, durée du nom).
- `Assets/Ranch/Races/<race>` : robe, corps, taille, poids, appétit, prix au kilo.

## L'essai

- Outil « TOUT LANCER : préparer et croiser des bovins » : crée la scène (copie de `Cloture.unity`), puis lance le Play. Scène d'une version d'avant : elle se refait, même avec le bouton Play.
- Trois grosses bottes sans ficelle à gauche de la mangeoire, la fourche accrochée sur la plus proche.
- [F4] : temps ×1, ×5, ×10 (John aussi va plus vite). Il fait toujours jour, pas d'évasion, pas de fumier, l'eau et l'herbe ne manquent pas.
- Fenêtre « Croiser : en direct » : un couple déjà dans l'enclos, « Une naissance » (une vache prête, John à côté), « M'amener », l'état de chaque bête. Journal : `Logs/Tests/croisement.txt`.

## Ouvert

- Avec beaucoup de races et de mélanges, « comment le joueur, il saura tout ça ? » : « c'est ça qui pose problème ». À trancher avec lui.

- Un son pour la découverte, et pour la naissance : pas ajoutés, à demander (seul le meuglement déjà dans le jeu sert).
- Refaire tout le mini-jeu à chaque veau, ou seulement pour une race jamais née ?
- Son image dit « Montanoise » : juste un exemple, ou le nom d'une race ?
- D'où viennent le foin, la luzerne et le trèfle : dans l'essai, trois grosses bottes, pas encore reliées à son vrai stock.
- Recroiser les nouvelles races entre elles : la suite, si l'essai lui plaît.
- Le Wagyu et ses deux croisements : fichiers gardés, pas dans ce petit essai.
- Une fois les trois mélanges connus, il n'y a plus rien à chercher : il faudra plus de races ou d'ingrédients.

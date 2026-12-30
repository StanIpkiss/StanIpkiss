# Foin et nourriture : fiches, lots, grange, fourche, brouette, fournisseurs

Dossier : `Assets/Ranch/Scripts/Foin/` (`Nourriture` (+ `Lot`), `Grange`, `Fournisseur`, `MiniJeuFourche`, `Brouette`,
`IReceptacleFoin`, `SonsFoin`). Fiches : `Assets/Ranch/Nourritures/` (Herbe, FoinFaible, FoinMoyen, FoinEleve, Graines).
Prefabs : Ferme/Grange, Ferme/GrangeCompacte, Objets/Brouette. Le tas du fournisseur est construit dans la scène.
Relu le 2026-12-23 (support, botte et fourche compris dans le pâturage : validé ; neuf ou utilisé, chacun le sien) ; 2026-12-22 (la grosse botte en vraie paille, scène d'essai : validée en jeu) ; 2026-12-17 (foin de qualité en vente chez Reed, préféré à l'herbe ; à essayer) ; 2026-12-07 (le foin acheté va au stock du PC, puis dans une grange) ; 2026-12-04 (grange compacte vendue chez Reed ; la grange de Reed manquait : modèle cherché dans les enfants du prefab ; la brouette sauvée est recréée au chargement) ; 2026-12-02 (audit : la grange achetée porte `GrangeAchetee`, voir `Ferme.md` « Bâtiments achetés ») ; 2026-11-29 (foin vendu chez Reed Feed, livré dans la grange du joueur : `Commerces.md`) ; avant : 2026-10-16.

## Nourriture — une fiche par nourriture (ScriptableObject, Create > Ranch > Nourriture)

- `type` (`TypeNourriture` : Herbe, Foin, Cereales, Graines, Fumier, Compost, Luzerne, Trefle (ces deux-là : essai des croisements, `Croisement.md`) — **ajouter à la fin**), `qualite` (Faible, Moyenne,
  Elevee → sa note dans la qualité d'élevage : `ReglagesRanch.noteNourritureFaible/Moyenne/Elevee`).
- `valeurNutritive` (points de faim par unité), `gainPoids` (kg par unité), `effetSante` (Positif, Neutre,
  NegatifALaLongue) + `santeParMinute` + `minutesAvantEffetNegatif`, `conservationMinutes` (passé ce temps, le lot est
  perdu), `encombrement` (place prise par unité).
- `Nom` (« foin faible », « graines de qualité »…), `CouleurDebug` (gris, jaune, vert : la teinte du foin visible).
- Principe : aucune qualité n'est toujours la meilleure. Valeurs de départ (créées une fois par le générateur, jamais
  réécrites) : Herbe (2 ; 0,8), FoinFaible (1 ; 0,3 ; négatif à la longue ; se garde 400 min), FoinMoyen (2 ; 0,8 ;
  150 min), FoinEleve (3 ; 1,8 ; 50 min). Graines : créée par `ConstructeurGraines`.

**Foin de qualité (2026-12-17, Benjamin : « ajouter du foin moyen et du foin de qualité »)** : chez Reed, à côté du moyen (`foinQualiteVendu`,
`prixStockFoinQualite` 30 $, trois fois le moyen à 10 $ ; 200 $ refusé par Benjamin : « beaucoup trop cher »). Prise de poids × 1,5 (2026-12-17, son choix ; avant × 2), se garde 50 min. Les bêtes le mangent AVANT l'herbe
(`Paturage.MeilleurQueLHerbe`) ; le moyen, seulement quand l'herbe est finie (règle confirmée par Benjamin le 2026-12-17 : « on la garde »). Une grange ou un râtelier ne garde qu'un foin à la fois.

## La grosse botte est comprise dans le pâturage (2026-12-22, dans le vrai jeu ; validé le 2026-12-23)

- **Décidé** (Benjamin, 2026-12-22) : « le mieux c'est que ça soit compris dans le pâturage… c'est chiant d'acheter que des trucs séparés », « comme le râtelier et l'abreuvoir ».
  **REFUSÉ** : acheter le support à part (40 $, retiré de Reed Feed et du stock du PC). **Ouvert, plus tard** : où stocker le foin (« j'ai pas encore réfléchi »).
- Chaque pâturage (`TerrainCloture1…4`) porte son support, dos à la clôture (le 12 × 10 m aussi depuis le 2026-12-23 : `Paturage.md`). **Neuf** : une botte entière avec sa ficelle, et une fourche sur les chevilles (`PaturageCloture.Garnir`).
- **Une botte de plus** (geste proposé par Claude, à valider) : au PC, on prend le stock de foin et on clique sur un pâturage dont le support est vide (`PosteDeGestion.MettreBotte`). Il faut
  240 de foin ; un achat en donne 200 (`foinParAchat`) : deux achats pour une botte : « on verra plus tard » (Benjamin, 2026-12-22). Foin moyen ou de qualité. S'il reste du foin sur le support : refusé.
- **Une fourche de plus** s'achète chez Reed Feed (15 $, `prixFourche`, à valider).
- **Pâturage déplacé** : la botte et la fourche suivent. **Rangé ou vendu** : le foin restant va au stock du PC, la fourche reste par terre ; reposé, le support est vide (pas de botte gratuite à chaque pose). **Neuf ou non, chacun le sien** (2026-12-23, validé) : avant, un seul compteur, un petit déjà utilisé prenait la botte d'un grand tout juste acheté.
  Deux de la même taille au stock : on pose le neuf d'abord, on vend l'utilisé d'abord.
- **Sauvé** (`PaturageSauve.botte`, `ProprieteSauvee.neufs`) : la quantité, les creux, la ficelle, la fourche sur ses chevilles, et les pâturages achetés pas encore posés. Partie d'avant : ses pâturages reçoivent une botte neuve et une fourche.

## La paille plus fine (2026-12-22, VALIDÉE dans Blender, mise dans le jeu, à essayer)

- **Sa demande** : « je trouve pas que ça fait foin », « plus fine et plus », « ça fait des spaghettis », « joli de près… plus détaillé, plus qualité ». L'essai : « je kiffe, c'est exactement ça, mets ça ».
  Remplace les brins ronds de 24 à 40 mm décrits plus bas (copies : `Paturage/Sauvegardes/`, point11 et les anciens `.bytes`).
- **La paille** : `Paturage/Scripts/foin_fin.py` (le corps et la grille du creux restent dans `foin.py`). Rubans plats de 4 à 8 mm, bouts coupés net, en trois couches ; au fond 10 à 17 mm, sombres, pour
  boucher les trous. Botte 15 000 brins, 65 208 triangles ; fourchée 12 130 ; râtelier 32 120. Modèle changé : `foin_fin.exporter()` (botte, fourchée, râtelier).
- **LOD, sa règle** : « n'abuse pas, ça va pas changer au bout de 10 mètres ». Changements à **40 m et 90 m** pour la botte (avant 16 et 52), **40 m** pour le râtelier (avant 29) ; réglés sur le `LODGroup` des
  prefabs `SupportFoin` et `Ratelier`. De loin : moins de brins, plus larges, et le corps prend la couleur moyenne de la paille, sinon la botte brunit d'un coup. Botte 28 922 puis 11 392 triangles, râtelier 12 440.
- **Le creux** (`MaillageBotte`) : les brins sont reposés sur plusieurs cœurs, 10 à 15 ms par fourchée, mesuré hors de Unity avec le vrai code. Corrigé : une plaque nue au sillon de la ficelle, et le corps passait devant la
  paille. Le liseré brun du bas (« il faudrait l'améliorer ») : corrigé, à
  essayer ; la moitié des brins des côtés reste au bord et pend par-dessus (`ParDessusLeBord`).
- **La fourchée se voit** (2026-12-22, « la transition, elle est trop rapide… qu'elle se voie entre le moment où je prends du foin avec la fourche et le moment où je le sors » ; à essayer). Avant : 0,62 s, le trou et
  la touffe apparaissaient en une image. Puis 1,35 s : « plutôt pas mal », « un peu plus rapide quand même ». Maintenant 0,98 s (`Fourche.GesteFoin`) : piquer 0,2 ; forcer 0,16 (`dureeForcer` : le foin se soulève autour des dents, le manche tremble) ; arracher 0,32
  (`dureeArracher` : le trou se creuse en même temps) ; ramener 0,3 (`dureeRamener`). La botte passe d'une forme à l'autre dans `SupportFoin.SuivreLaFourchee` et
  `MaillageBotte.Melanger` (0,8 ms par image, hors de Unity). La dernière fourchée ramasse tout le reste ; le foin remis monte en 0,35 s. Fumier et compost : geste inchangé.
- **Les bras** (« si je recule, ils s'éloignent » ; corrigé, à essayer) : le but du geste est fixe dans le monde ; la fourche ne va plus jamais plus loin qu'au début du geste (`Fourche.Atteindre`), tous gestes.
- **La paille bouge brin par brin** (à essayer). Sa demande : « au moment où il verse dans le râtelier… que ça tombe… c'est satisfaisant ». Premier essai, des touffes agrandies ou écrasées : REFUSÉ (« il est
  tout petit et il grossit… l'effet, il est bizarre », « pareil quand je mets dans le râtelier… il faudrait plus que ça se disperse »). Règle : **un brin ne change jamais de taille**.
  - `MouvementPaille` (calcul, 0,4 ms par image hors de Unity) et `PailleEnMouvement` (ce qu'on voit) : les 2 799 brins de la fourchée. Premières versions : les brins venaient
    s'accumuler sur les dents (« ça se construit en haut de la fourche »), et la fourche passait de gauche à droite en versant : REFUSÉS tous les deux.
  - **Procédural, selon l'endroit** (demandé le 2026-12-22 ; râtelier et botte validés dans Blender, mis dans Unity) :
    - **Prendre** : « selon là où il pique, il faudrait que ça prenne une petite touffe au-dessus ». Les dents passent 17 cm sous le foin (`FoinAuDessus`) ; la touffe est déjà dans la botte, à cet endroit, et part d'un bloc ;
      des brins du bord et du dessous traînent. Piqué dessus, elle monte ; piqué bas dans le côté (`dansLeFlanc`), elle sort vers le joueur. Son sens change à chaque fois. La fourche recule avant de redescendre.
    - **Verser** : « là où il verse, il faut que sa fourche elle se retourne et que ça se disperse ». `dureeVerserFoin` : elle vient au-dessus de l'endroit regardé, se retourne sur place (180°), le foin tombe par petits
      paquets et s'étale autour.
    - **Le râtelier : les brins qui tombent sont ceux qui restent** (VALIDÉ dans Blender le 2026-12-22, « le râtelier, niquel ! » ; puis en jeu le même jour : « c'est niquel, on reste sur ça »). REFUSÉS avant : le tas qui s'étire depuis le plancher
      (« le fond, il monte »), le foin tombé remplacé par le tas (« ça s'actualise après », « ça monte direct »). `ChutePaille` (calcul) et `CoucheFoin` (ce qu'on voit) : chaque fourchée est une couche posée sur
      l'ancien foin, qui ne bouge pas ; posée en 0,6 s. `Ratelier.CompterLesCouches` : les bêtes mangent la dernière couche d'abord, par le dessus, puis le tas (`TasFoin` : son fond ne bouge jamais non plus).
      Les couches redeviennent un seul tas à plat quand on est à plus de 38 m, quand on remplit autrement (brouette, salarié), et au chargement (validé) ; 10 couches au plus. La quantité est toujours `contenu`.
    - **Plein, il se voit plein** (décidé le 2026-12-22 : « un peu plat, pas forcément tout plat, mais que ça remplisse un peu tout… on a l'impression qu'on peut mettre plus, alors que le jeu n'autorise pas » ;
      VALIDÉ en jeu : « c'est niquel, on reste sur ça »). Une fourchée va d'abord dans les creux (`ChutePaille.Repartir`) et son volume est sa vraie part de la contenance : petit plein en 4, grand en 8. Une bosse là où on verse, presque plus une fois
      plein (réglages : `Bosse`, `LargeBosse`, `Pente`).
    - **Le viseur ne s'agrandit que si on peut verser** (décidé le 2026-12-22 : « s'il peut pas, l'interaction, elle se montre pas, il doit se rapprocher plus » ; VALIDÉ en jeu) : `Fourche.PeutVerser`, la même question pour le
      viseur et pour le clic. Avant, le râtelier répondait oui sans regarder la distance.
    - **La fourche qui se plante dans la botte** (VALIDÉ dans Blender le 2026-12-22, « c'est bon pour la botte, mets-la dans Unity » ; puis en jeu le même jour). REFUSÉ avant (son image) : la touffe perçait le
      dessus comme une boule. La touffe est faite des brins qui étaient à la surface (`MaillageBotte.Partir`), à leur place exacte, clair contre clair ; le morceau se soulève d'un bloc et se resserre sur les dents
      en 0,42 s (`PrisePaille`). Le trou se calcule dès le clic (`SupportFoin.Preparer`), pour que l'échange tombe à l'instant où les dents entrent ; geste interrompu : la botte reprend sa forme en 1 s.
    - **Remettre du foin dans la botte** garde l'ancienne chute (`MouvementPaille`), pas celle du râtelier (proposé, il n'a pas répondu : « on reste sur ça »).
    - **La botte s'éboule** (« pareil, ça peut être amélioré ») : la place de la touffe se vide pendant qu'elle la cache, puis le bord du trou tombe dedans brin par brin, en s'éloignant (`MaillageBotte.Melanger`, `Eboule`).
      Avant, tous les brins glissaient ensemble.
    - **Rapide** (« quand je prends le foin à la fourche, il faut que ça soit rapide, pareil quand je le laisse ») : prendre 0,74 s (avant 0,98), verser 0,75 s (avant 1,1).
    - **Être proche** (« on peut verser quand même assez loin… il faut pouvoir verser proche ») : 1,5 m au plus du milieu du râtelier ou du bord de la botte (`Fourche.procheDuFoin`) ; plus loin, le viseur ne s'ouvre pas.
      Si on regarde le bout du râtelier, le foin tombe là où la fourche arrive.
    - Au chargement, le tas du râtelier est à plat : VALIDÉ (« c'est pas forcément obligé »).
  - **Viser le râtelier** (« il faut bien viser quelque part pour pouvoir le verser » ; corrigé, à essayer) : seuls ses barreaux de 4 cm se touchaient. Tout son volume compte maintenant
    (`Ratelier.Regarde`), et le viseur s'ouvre quand on peut verser.
  - Le foin est compté dès qu'il quitte la fourche : rien ne se perd en sauvegardant.

## Les bottes de foin (décidé le 2026-12-22 ; 2e essai VALIDÉ dans la scène d'essai ; dans le vrai jeu : ci-dessus)

Benjamin : « les bottes de foin, je suis grave d'accord, ça serait beaucoup mieux ». On achète des bottes, on les voit une par une, et on voit les places
vides : plus de tas de 300 unités qui monte et descend. **Ouvert** : comment on les reçoit, les porte et les range (il n'aime pas trop le clic au PC : « on la
pose, bon, sans plus »), et combien une botte nourrit.

- **La grange actuelle ne lui plaît pas** (2026-12-22) : « le système actuel du foin, dans cette espèce de remorque, je suis vraiment pas fan » ; la botte, « j'aime
  beaucoup, après, à voir comment ça se passe en jeu ».
- **Tout accrocher à la clôture : idée VALIDÉE** (2026-12-22, pas codée) : « ça gagne de l'espace au milieu, j'aime beaucoup l'idée, franchement c'est pas bête » ; la
  mécanique se juge en jeu. **Deux pâturages posés côte à côte ne doivent pas bloquer**.
- **Chaque pâturage garde SON râtelier et SON abreuvoir** ; un seul partagé entre deux pâturages : REFUSÉ (« le stock est important : un seul pour deux, ça va se vider en
  quelques minutes »). Maquette vue de dessus (4 vues) : https://claude.ai/artifact/ScrFigzxqeqgXTETxX6Bkx

**L'essai** (2026-12-22, « c'est top, fais-le dans une scène, avec quelques bêtes, que je puisse voir ») : `Essais/Cloture.unity`, générée (« TOUT LANCER : le
pâturage à la clôture », `SceneEssaiCloture.cs`, journal `Logs/Tests/cloture.txt`). Le jeu et les prefabs de pâturage ne changent pas.
- **Premier essai, petites bottes de 20 kg portées à la main : ABANDONNÉ** (2026-12-22, code supprimé) : « pas forcément fan », « perplexe », « dans la vraie vie, c'est des gros
  cubes » ; il manquait un **support** visible, et « j'aimais bien avec la fourche ».
- **La grosse botte sur son support, entamée à la fourche : À L'ESSAI** (2026-12-22, « j'aime bien ce que t'as proposé, on pourrait tester ») : essayée : « c'est grave intéressant, j'aime bien, franchement c'est propre ».
  - `SupportFoin` (prefab `Paturage/SupportFoin`, 1,8 × 1,35 m) : cadre en bois et petit toit contre la clôture, dehors, visible même vide. La botte (**240 kg**, `poidsBotte`) ne
    se porte pas ; chaque fourchée (**20 kg**, `parFourchee`) la creuse là où on regarde, jusqu'au support vide.
  - `Fourche` (celle du fumier) : [E] la prend, clic gauche pique dans la botte, clic gauche la vide dans le râtelier visé. Le foin ne se jette pas par terre : il reste sur
    les dents. Râtelier presque plein : ce qui n'entre pas reste sur la fourche.
  - **Détacher les ficelles d'une botte neuve** (« la première fois que le foin est nouveau, une petite mécanique qu'on puisse le détacher, genre très rapide, il faut que ça
    soit très satisfaisant »).
    - Premier essai, [E] et la ficelle part toute seule : REFUSÉ (« je suis pas trop fan de la mécanique »). Couper au couteau : REFUSÉ (« pas au couteau, ça sert à rien »).
    - Sa demande : « quelque chose avec la souris où le joueur doit tirer, comme un nœud, des ficelles… t'as la caméra qui change ». À L'ESSAI : `MiniJeuFicelle` (la caméra
      devant la botte, un peu au-dessus, on attrape un bout du nœud, clic tenu, on tire) et `FicelleBotte` (le nœud à deux oreilles : souple, puis dur, puis il lâche ; le foin se détend).
      `course` : combien tirer (0,24 m). Lâché trop tôt, le nœud reste à moitié défait. Les deux enlevées, la caméra revient seule.
    - Son retour : « c'est mieux », mais « ça tire un énorme long fil », « ça passe à travers » : toute la boucle (4 m) sortait par le nœud. Demande : « attaché au-dessus du foin
      et sur les côtés, et quand on tire, ça s'enlève ». Refait, à essayer : nœud sur le DESSUS, la ficelle s'ouvre en deux brins courts (1,25 et 1,75 m), celui de devant vient
      avec la main, l'autre part derrière ; rien n'entre dans le foin.
      Essayé : « c'est sympa ». Particules REFUSÉES (« pas fan ») : enlevées. Caméra « à recadrer un peu plus en haut » : remontée, à essayer.
    - **UN SEUL NŒUD** (décidé) : « le joueur, il tire une fois, il n'en faut pas deux, ça serait encore plus satisfaisant ». Une ficelle au milieu de la botte. **VALIDÉ EN JEU** (2026-12-22) : « j'aime beaucoup,
      c'est très bien, nickel comme ça ».
    - Tant qu'elle est là, la fourche ne prend rien : elle vibre.
    - Le son : de vrais enregistrements, il les écoute avant (« tu me fais écouter d'abord »). Rien de branché. Cinq de Freesound REFUSÉS
      (288932, 137711, 473583, 491960, 525268) : « pas quali », « il n'y a pas un son qui fait le bruit d'une ficelle ».
      Trois autres (841508, 465685, 463679) REFUSÉS : « c'est pas du tout ce que je cherche », « rien à voir ». Ne plus chercher là. Ce qu'il
      cherche : « un peu comme un petit coup de vent avec un coup de tissu ». Quatre essais fabriqués par calcul à sa demande, REFUSÉS :
      « la reverb est chelou », « un peu doublé », « pas encore assez quali ». Il faut un seul coup, sec.
      Tissu claqué (428336, 428337, 580967) et deux autres fabriqués REFUSÉS : « c'est pas encore ça, faudrait un truc plus avec du vent », mais
      « un bruit SEC, pas un vent avec beaucoup de reverb ». Trois coups d'air secs fabriqués
      REFUSÉS aussi : « pas quali », « pas un son de fouet », « il n'y a pas de reverb, il n'y a rien ». Le son de corde du lasso : REFUSÉ (« rien à voir »). ElevenLabs (`Logs/Sons/Ficelle_Botte`, recettes dans
      `essais.json`) : le n° 5 est « un peu » ça, « mais trop métallique » ; refait en plus mat (7 à 10), REFUSÉS :
      « vraiment pas de qualité », « pas agréable ». SON MIS DE CÔTÉ : ne plus en proposer pour ce geste sans qu'il le demande. Offre gratuite : à recréer avec un abonnement payant pour le jeu vendu. Rien de branché.
  - **Remettre le foin** (« si on a du foin sur la fourche, il faudrait qu'on puisse le remettre dans le bac à foin ») : fourche chargée, clic gauche sur la botte, ou sur le
    support vide ; le creux se remplit là. Jamais plus qu'une botte entière.
  - **Remettre la fourche** (« pareil pour la fourche, qu'on puisse la remettre sur le support ») : `AccrocheFourche`, deux chevilles sur le poteau de droite ; on les
    regarde, [E]. Elle garde le foin qu'elle porte.
  - Pas d'herbe dans la scène (foin moyen : mangé seulement quand l'herbe manque). (Sauvé depuis le passage dans le vrai jeu.)
- **Le beau modèle low poly** : commencé le 2026-12-22 (« j'aimerais bien qu'on attaque le foin dans Blender, juste le foin »). Les fichiers Blender restent **rangés et
  cohérents** : « il faut pas qu'il y en ait partout ».
  Un seul fichier pour tout le domaine : `D:/Blender/Projects/MyRanch/Paturage/Paturage.blend`, collection « Foin », refaite par `Scripts/foin.py`. Botte `Foin_GrosseBotte`, couleurs dans les sommets, sans texture. REFUSÉS : le bloc à facettes nues (« ça ressemble pas encore à un bloc de foin ») et les brins fins posés sur un cube (« trop collé… trop bizarre avec le côté cube, il faudrait que ça se marie plus »). 3e version : corps rectangulaire aux coins ronds, pincé au milieu par la ficelle, fait de 430 grosses mèches épaisses peignées dans le même sens et 240 brins fins (9 064 triangles). Creusement (`creuser`) : le corps descend, chaque mèche suit la facette où elle est couchée ; à refaire dans `SupportFoin` au branchement. Direction validée le 2026-12-22 (« tu gères, c'est beaucoup mieux ») ; « la paille, elle est longue… raccourcir un peu plus », puis brins pointus REFUSÉS (« il faut pas cet effet piquant, hyper pointu, il faudrait que ça soit plus doux, vraiment comme de la paille »). 4e version d'après sa photo (`Paturage/References/botte_paille_photo.png`) : brins courts, même largeur partout, bouts ronds, couchés à plat et croisés, dessus plus clair : « plutôt pas mal, mais il faudrait que le bloc soit un peu touffu ». 5e version : 210 petites touffes soulevées, surtout aux arêtes (réglage `TOUFFES`), 22 694 triangles, à alléger pour le jeu. Version lisse REFUSÉE (« je suis pas très fan de celui-là »), touffue préférée (« j'aime bien le côté un peu touffu ») mais ses brins raides et dressés REFUSÉS (« trop piquant, ça paraît bizarre »). 6e version : les brins font des arcs, les deux bouts rentrent dans la botte, et ils prennent la lumière de la botte (normales douces, à garder à l'export) ; « c'est bien, mais il faudrait que tu fasses un mix de avant et de maintenant, et après on sera bon ». 7e version, le mélange : 45 % des brins de touffe ont le bout libre, bas et courbé (réglage `LIBRES`), les autres restent en arc. Puis « la face en dessous, c'est trop plat, rajoute de la paille », « un peu plus fouillis et un peu moins doux ». 8e version : dessous bosselé et couvert de paille, brins plus croisés, 62 % de bouts libres, 270 touffes : « c'est pas mal » ; 30 668 triangles. **Dans l'essai depuis le 2026-12-22** (« nickel, tu peux le mettre dans la botte et on essaye ») : `exporter()` écrit `Assets/Ranch/Modeles/Foin/BotteFoin.bytes` (pas de FBX : le corps, la grille du dessus et la liste des 2 450 brins) ; `MaillageBotte.cs` en fait le maillage et le creux (même calcul que `Creux`), sur un autre fil (~14 ms par fourchée mesurés hors de Unity) ; `SupportFoin` pose les Mesh. De loin (LODGroup sur `Botte`) : 13 446 puis 5 470 triangles. On touche le corps seul. Matière `Paille` (shader `Ranch/CouleurSommets`). La ficelle suit les coins ronds. Modèle changé dans Blender : relancer `exporter()`. **Validée en jeu** (« ah oui en effet, niquel pour le foin »), puis remplacée (« La paille plus fine »).
  **La fourchée et le râtelier dans la même paille** (« on fait le foin sur la fourche et le râtelier ? ») : `exporter_tas()` → `Fourchee.bytes` (7 220 triangles) et `Ratelier.bytes` (15 934, 4 944 de loin), affichés par `FormePaille` : quand le râtelier se vide, le corps baisse et les brins gardent leur épaisseur ; la qualité du foin change la teinte (terne, blond, plus vert). Foin seulement : les autres nourritures, le fumier et le compost gardent leurs blocs. Fourche : ajouté au prefab (`chargeFoin`). Râtelier : dans le prefab `Ratelier`, donc dans tous les pâturages, box et écuries (**décidé le 2026-12-22** : « on peut le mettre dans tout le jeu, on peut enlever la phase de proto, on peut mettre la vraie paille » ; pas encore vu hors de la scène d'essai). **VALIDÉ EN JEU le 2026-12-22** (« t'as trop géré… incroyable »).
  **Le creux (à suivre à la lettre au branchement)** : « quand on prend du foin… les contours, ça paraît buggé, il faudra faire très attention ». Cause : les brins étaient étirés et le bord faisait une lame. Refait (classe `Creux` de `foin.py`) : une grille 17 × 13 dit le foin qui manque (seul état à sauver) ; la pente s'éboule (`PENTE` 1,15) ; une crête entre le trou et le vide tombe (`CRETE` 0,30) ; le bord du trou s'arrondit ; chaque brin est **reposé à sa vraie taille** sur la nouvelle surface, jamais étiré. Trois aperçus à côté de la botte (une fourchée, entamée, presque finie). Contours validés dans Blender le 2026-12-22 (« les contours, c'est beaucoup mieux »).
- **Clôture commune, support à part** (décidé le 2026-12-22 : « clôture commune, support à part ») : deux pâturages collés ont UNE seule clôture entre eux et ne fusionnent pas (validé en jeu le 2026-12-22 : « on reste comme ça c'est très bien ! ») (l'un déplacé ou
  vendu, l'autre garde la sienne) ; le support de la grosse botte n'est pas livré avec le pâturage, il se pose au PC et s'accroche à la clôture qu'on veut.
- **L'ordinateur à côté, dans l'essai, et la pose « côte à côte, pour que ça matche »** : codés le 2026-12-22, à essayer → `Paturage.md` « À la clôture ».

## Lot — le contenu d'un contenant

Une seule nourriture à la fois : `nourriture`, `quantite`, `age` (minutes). Utilisé par la grange, la benne, la
brouette, la fourche, le râtelier, le tas, la remorque du quad, la mangeoire.
- `Vide`, `Accepte(n)`, `QuantiteMax(n, capacitePlace)`, `Ajouter(n, q, age, capacite)` (l'âge devient la moyenne
  pondérée ; retourne ce qui est entré), `Retirer(q)`.
- `Vieillir(minutes)` / `VieillirCetteFrame()` (lit `Temps.MinutesEcoulees` ; au-delà de la conservation, quantité 0).
  À appeler une fois par image par le contenant.
- `Afficher(visuel, capacite)` (étire en Y selon la place prise, teinte, cache si vide), `Teinter`,
  `MinutesAvantAbime`, `Nom`.

## La chaîne du foin

Fournisseur (un tas, en ville) —fourche→ benne de la Camionnette garée sur la planche —[E], garée à la place du
stock→ Grange (le stock) —fourche→ Brouette garée à côté —poussée→ Ratelier ([E] : vidée d'un coup).

**Sur la carte principale (2026-12-07, Benjamin : « quand on va acheter du foin, il va dans le PC du terrain ; après on a juste à le
mettre ; plus tard on améliorera »)** : pas de tas ni de camionnette. Reed Feed vend un stock (`foinParAchat` 200) → « Où envoyer ? » → il
attend au **stock du PC** (`ZoneRanch.FoinEnAttente` : une ligne par nourriture, les achats s'additionnent ; il ne vieillit pas tant
qu'il attend) → au PC, onglet Stock, catégorie « Foin », « Poser » puis clic sur une grange du joueur (`ZoneRanch.GrangeAuJoueur` :
achetée, ou sur ses terres) : verte si elle accepte ce foin et a de la place, rouge sinon (« contient déjà du … », « plus de place ») ; le
foin y entre (âge 0), ce qui ne rentre pas reste au stock (`PosteDeGestion.MettreFoin`). Sauvé : `ProprieteSauvee.foinEnAttente`.

Variantes : le marchand de foin (`MarchandFoin`) livre un stock acheté sur un tas payant ; le quad et sa remorque
(`QuadFoin`) se chargent au stock et se vident dans un râtelier à débit fixe ; l'employé soigneur fait le trajet
grange → râtelier avec sa brouette.

## MiniJeuFourche — base de Grange et Fournisseur (`[DefaultExecutionOrder(50)]`)

- `DeplacementHorizontal` : la souris déplace la fourche comme une main (Z local et hauteur), sans inclinaison.
  Repère : le tas vers -Z, le réceptacle vers +Z, la caméra regarde depuis -X.
- **Piquer** : le bout des dents (`longueurDents`) dans le tas (`bordTas`, `hauteurTas`) charge la fourche
  (`vitesseRamassage` par seconde, capacité `ReglagesRanch.capaciteFourche`), jamais plus que ce que le réceptacle
  peut encore recevoir.
- **Clic gauche** au-dessus du réceptacle (`IReceptacleFoin.EstAuDessus`) : la fourche se retourne et le foin tombe
  (`Recevoir`). Ailleurs : elle secoue « non », le foin reste dessus (on ne perd jamais de foin). [E] : ce qui reste
  sur la fourche retourne au tas.
- Chaque lieu fournit : `Source` (le Lot où l'on pique), `CapaciteSource`, `Receptacle` (null si rien n'est garé là).
- **Employé** : `Utiliser(employe)`, `Liberer(employe)`, `GesteFini` (réceptacle plein ou tas vide) ; il enchaîne
  VersLeTas → Charger → Lever → VersReceptacle → Retourner, comme un joueur, avec une main qui va à 2 m/s.
- Son de froissement (`SonsFoin.Froissement`, fabriqué par code) pendant qu'on charge ou qu'on lâche.

## Grange (prefab Ferme/Grange, déplaçable au PC)

- Le stock : `contenance` 300, rempli au lancement avec `nourritureDepart` × `ReglagesRanch.stockDepart`.
  `tempsRemplissage` → `DebitEntree` (vitesse à laquelle la benne s'y vide).
- `emplacementBrouette` : n'importe quelle brouette garée là est le réceptacle de la fourche.
- `Contenu`, `CapacitePlace`, `Accepte(n)`, `AjouterAuStock(n, q, age)`.
- (2026-12-04) Le prefab Grange porte `Grange` sur son enfant « Stock », pas sur sa racine : `modeleGrange` (rempli tout seul) la
  cherche dans les enfants, et la grange achetée, sa sauvegarde, `Achetee` et `RefusRanger` aussi (avant, le modèle restait vide et Reed
  ne vendait pas de grange).
- **Grange compacte** (2026-12-04, Benjamin : « la grange c'est un bâtiment ; sinon il y a juste un espace pour la brouette et pour le
  foin ») : prefab `Ferme/GrangeCompacte`, même système (`Grange` sur l'enfant « Stock », fourche, `emplacementBrouette`, contenance
  300), sans murs, toit, lampe ni place du pick-up : le bac, la place de la brouette et un sol tassé, environ 2,4 × 5,2 m (la grande :
  8 × 13 m). Créée par l'outil « Grange compacte (vendue chez Reed) » (`ConstructeurGrangeCompacte.cs`), qui la met dans
  `ReglagesRanch.modeleGrange` : c'est elle que Reed vend et que la sauvegarde recrée. Raison : le pâturage prenait toute la place du
  terrain de départ (24 × 20 m) et la grande grange ne rentrait plus : des bêtes sans foin.
  Essai : outil « Mettre une grange compacte dans mon PC » (`Editor/Outils/DonnerGrangeAuPC.cs`) : Play lancé si besoin, puis 2 s après
  (la partie relue) une grange au stock du PC de Ton terrain (`ZoneRanch.RecevoirGrange`), sauvée à [F5] comme une achetée.
- Achetée chez Reed et posée au PC : elle porte le petit composant `GrangeAchetee` (`Foin/GrangeAchetee.cs`, base commune `BatimentAchete`) ; `Grange.Achetee` le lit. Son emprise : `Deplacable.EmpriseDe` (audit 2026-12-02).

## Fournisseur (un tas)

- Une `nourriture` ; réceptacle = la `camionnette` quand elle est garée à `placeCamionnette`.
- Gratuit : se remplit jusqu'à `disponibilite` en `minutesReapprovisionnement`. `payant` coché : vide tant qu'on n'a
  rien acheté ; `Livrer(q)` (appelé par MarchandFoin). Toujours frais (âge 0).
- `Quantite`, `Restaurer(q)` (sauvegarde), `tasVisible` caché quand il est vide.

## Brouette (prefab Objets/Brouette)

- `IInteractif`, `IReceptacleFoin`, `IObjetInventaire`. Contenance `contenanceSimple` 80 ou `contenanceMoyenne` 110 :
  la brouette moyenne est la même, à l'échelle 1,15 (`DefinirMoyenne`, `PasserAMoyenne`, `EstMoyenne`).
- [E] la prend (elle occupe une case d'inventaire) : poussée devant le joueur, colliders coupés (`mains.Brouette`).
  [G] la lâche ; près d'un de ses `emplacements` (`rayonAimant`), elle s'y gare (`Emplacement`). Poussée sur sa place
  après en être sortie, elle s'y gare toute seule (`rayonGarageAuto`). La roue tourne avec la distance.
- (2026-12-04) Se gare aussi à la place de **n'importe quelle grange** de la scène (`Grange.Toutes`, `EmplacementBrouette`) : une grange
  posée au PC et une brouette achetée (prefab : `emplacements` vide) ne se connaissaient pas, la brouette ne se garait pas.
- (2026-12-17) Déjà à sa place au lancement : reconnue garée à son `Start` (à son `Awake`, la grange n'était pas encore connue : il fallait la
  reprendre et la reposer).
- Employé : `PrendrePar(employe)` / `LacherPar(employe, pos, rot)`, `Employe`, `PousseeParLeJoueur`.
- `Recaler()` (la grange a été déplacée au PC), `PoserA`, `Copier(moyenne)` (achats), liste `Toutes`.
- Prix : `prixBrouette`, `prixBrouetteMoyenne`.
- Sauvée (en main ou posée, avec son foin : `Sauvegarde.SauverObjets`) ; recréée au chargement par `InventaireJoueur.NouvelleBrouette` :
  modèle du joueur, sinon `ReglagesRanch.modeleBrouette` (prefab Objets/Brouette, rempli tout seul), sinon une brouette de la scène
  (2026-12-04 : la carte principale n'en a pas, la brouette sauvée était perdue au chargement).

## IReceptacleFoin

`Contenu`, `CapacitePlace`, `EstAuDessus(point)`, `CentreOuverture` (là où un employé porte sa fourchée),
`Recevoir(n, q, age)`. Implémenté par Brouette et Camionnette.

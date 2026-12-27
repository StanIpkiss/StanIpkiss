# En cours

Demandes de Benjamin pour la tâche en cours, une ligne par point. Court : un point validé en jeu sort, tâche finie = liste vidée.

## Le pâturage à la clôture : VALIDÉ en jeu le 2026-12-23 (« tout marche, tout est nickel »)

1. au PC, « l'espace vert, ça prend beaucoup de place… est-ce que c'est normal » : 3 m gardés libres devant au lieu de 4 (« ça peut être mieux visuellement ») : fait, à voir ; le devant plus léger que le reste : seulement si 3 m ne suffit pas
2. stocker le foin, et un achat = 200 pour une botte = 240 : plus tard
3. après le point 1 : supprimer la scène d'essai et ses boutons

## La pancarte du pâturage (2026-12-23)

1. « pas du tout lisible », « on voit le nombre de bêtes… mais on voit pas lesquels c'est », « beaucoup trop de texte, ça fait mal au crâne » : refaite, à essayer
2. son idée : « tu vas sur la pancarte et après la caméra, elle s'oriente vers le pré et tu vois toutes les bêtes avec leur santé, leur poids » ; son doute : les très grands pâturages ; VALIDÉ le 2026-12-23 (« on peut partir là-dessus ») ; points 1 à 6 codés, à essayer
3. « vraiment lisible », « quelque chose de joli », « pas des trucs qui se chevauchent »
4. la caméra s'adapte à la taille du pré ; étiquettes de même taille à l'écran : poids, barre de santé, icône si pleine / malade / pas adulte
5. la souris sur une bête : entourée, nom, âge, qualité ; en haut « 12 / 18 bêtes » ; [E] entre, [E] sort
6. l'essai sur le plus grand pâturage avec 18 bêtes

## La paille du foin (2026-12-22) : prendre, verser, râtelier plein et viseur VALIDÉS en jeu (« c'est niquel, on reste sur ça »)

1. il n'en a pas reparlé, à regarder en passant : de loin (40 et 90 m), le liseré, les bêtes qui mangent au râtelier

## Avant la confrontation (2026-12-22)

3. « les PNJ en général, conduite, marche : un système solide et intelligent, autonome » : camion, Hill, voleurs faits ; à pied, un PNJ planté recalcule son chemin ; voitures de la ville et poursuite pas touchées
6. ensuite, la confrontation avec les Hill sur la route (voler les bêtes ou saboter : pas répondu)

## Le face-à-face avec les Hill sur la route (2026-12-26) : à travailler ensemble avant de coder (« il faut vraiment que ça soit bien »)

Ses mots :
1. les Hill veulent d'abord « m'empêcher de livrer et après peut-être voler mes bêtes »
2. « une confrontation », « avec des hommes de main », « avec des armes » ; « on va tester ça »
3. à éviter : comme le racket des œufs en ville (« il court sur toi », « pénible ») ; comme les barrages de police de Schedule I (« à chaque livraison, je trouve pas ça fun »)
4. sa question, ouverte : « est-ce qu'on peut faire une livraison seul, ou est-ce qu'il faut absolument des hommes de main ? » ; « il faut qu'on sente une différence, mais ça veut pas forcément dire qu'on peut pas livrer »
5. l'essai : dans la carte de debug, avec un pâturage, et livrer à partir de là ; pas une scène vide (« on sent pas quelque chose d'agréable »)

6. (2026-12-27) **le gameplay se refait à zéro** : l'ancien (vol, patrouilles, racket) « je trouvais pas du tout le gameplay bien » ; ne pas partir de ce qui est codé
7. deux sujets séparés : protéger sa livraison (MAINTENANT), protéger son ranch (plus tard, à refaire aussi)
8. sa question, ouverte : « quand on n'a pas d'armes, qu'est-ce qui se passe ? comment on fait pour se protéger ? »

9. (2026-12-27) **son idée** : des pick-up des Hill avec des hommes de main, arrêtés à des angles de route ; « c'est au joueur de faire attention et de choisir les bonnes routes » ; « ça peut être intéressant »
10. ses questions, ouvertes : la confrontation (« j'ai toujours pas d'idée ») ; la poursuite : « comment tu peux empêcher une poursuite, comment les semer ? »

### LE PLAN de la livraison à protéger (Benjamin, 2026-12-27 : « on va partir sur ça, j'aime beaucoup » ; commencer petit)

- **Rouler correctement** (« ça j'aime bien ») : le centre de la mécanique. Depuis son premier essai : c'est la REMORQUE qui s'abîme, un seul pourcentage, pas chaque bête. L'effet sur l'argent est à décider avec lui.
- **Les Hill postés à des angles de route** (son idée) : le joueur fait attention et choisit sa route. Vu : course-poursuite ; il veut rouler vite, et ça abîme ses bêtes.
- **S'ils l'arrêtent et le mettent K.O.** : une courte animation où ils le mettent dans une poubelle (pour faire peur, pas le tuer) ; la livraison est perdue ; ils volent QUELQUES bêtes, jamais toutes : 1 sur 2, 2 ou 3 sur 8 (« sans rester dans l'excès »).
- **Une progression** : les armes, les hommes de main, plus tard.
- Refusé : perdre tout le chargement (« beaucoup trop punitif ») ; mourir (« un peu trop »).
- Ouvert : comment ils arrêtent le joueur (proposé : un pick-up en travers devant, un collé derrière) ; rattraper les voleurs (proposé) ; ce que devient le délai du contrat après une livraison perdue.
- Ordre proposé : 1. la conduite qui abîme (la remorque) ; 2. les Hill postés et la poursuite ; 3. l'arrêt, le K.O., la poubelle, le vol ; 4. armes et hommes de main.

**L'essai à fabriquer (2026-12-27), ses mots ; CODÉ, ESSAYÉ DIX-NEUF FOIS** (`LivraisonProtegee.md`, « TOUT LANCER : la livraison sans arme ») :
1. « une map avec des petites routes, très simples, avec quelques carrefours où je peux éviter des hommes de main », « assez grandes… enfin pas grandes »
2. « deux groupes des hommes de main des Hill sur la map »
3. « une destination de l'abattoir » : « quand on arrive à l'abattoir, on a gagné, il nous arrive plus rien »
4. « la vie des bêtes : quand on roule mal, elles prennent des dégâts », « un feedback à l'écran »
5. « les Hill nous suivent et nous arrêtent »
6. « la confrontation : ils nous tapent avec les poings » ; K.O. : « petite animation, ils nous jettent dans une poubelle à côté »
7. « après, on a un message qui nous dit on a perdu tant de bêtes »
8. perdu : « moi, je pense qu'il faudrait recommencer »
9. ouvert : « pour le vol des bêtes, il faudra voir pour que ça soit équilibré », « qu'on se mette d'accord »
10. les vols de bêtes déjà dans le jeu : « c'était des protos, je suis pas encore satisfait », ne pas en tenir compte ; « qu'on retravaille tout pour que ça soit vraiment satisfaisant, impeccable, bien et cool à jouer »

**Son homme mal assis (2026-12-27), ses mots**
1. « il est mal installé sur le fauteuil. Il est dans le fauteuil », « il faut que tu fasses attention qu'il soit bien installé » : corrigé (dos contre le dossier, pieds au plancher, mains sur les cuisses) ; « c'est beaucoup mieux comme ça »
2. PLUS TARD, pas pour ce proto (« ça, c'est à voir pour plus tard […] mais à noter ») : « il y a des tailles différentes […] il faudra qu'on trouve un système. Quand il y a une personne qui rentre dans une voiture, il faut que ça s'adapte à la voiture », « il y a GTA 6 qui a fait un système comme ça » (`Vehicules.md`, « Un PNJ passager »)
3. les Hill de la livraison, conducteur et passager, avaient le même défaut : corrigé aussi (`GuetHill.Sieges`), à essayer
4. sa question : « quand l'homme de main est touché, il peut plus après tirer, c'est ça ? » : la règle de la troisième balle n'est pas claire pour lui en jouant
5. « c'est pas ouf que sa vie, elle se régénère au bout de 3 balles », « quand on est joueur, on comprend pas » : après la troisième balle, sa vie ne remonte plus ; VALIDÉ (« franchement, c'est nickel »)
6. « faudrait qu'on ait un feedback de l'arme qui tombe » : assis dans le pick-up, elle disparaissait ; elle tombe maintenant entre les deux sièges et y reste ; VALIDÉ (« franchement, c'est nickel »)

**VALIDÉ le 2026-12-27 : « yes c'est nickel ! on peut valider ça »** : l'escorte, le nombre de Hill selon ses hommes, les rétroviseurs.

**PROCHAINE SESSION, ses mots : « on essaye avec la boucle complète ».** Pas encore précisé : lui demander d'abord ce qu'il met dedans (où elle commence, où elle finit), avant de coder.

**Son essai de l'escorte (2026-12-27), ses mots** : « c'est pas mal » ; « une fois qu'on a validé tout ça […] on va pouvoir faire une pause et on reprendra les améliorations »
1. « j'avais l'impression qu'il y avait beaucoup moins d'ennemis » : vrai (au journal, 0 puis 1 groupe) ; ils lui coupent la route maintenant ; VALIDÉ (`LivraisonProtegee.md`, « Combien de Hill »)
2. « quand on est tout seul, que ça soit un peu plus facile », mais « de la confrontation » ; « quand on est avec des hommes de main […] vraiment plus dur », « il faut qu'on sente […] de la résistance » : trois niveaux, VALIDÉ
3. « des rétroviseurs », « gauche et droite et le rétroviseur central », « un truc propre » : pour son pick-up de la livraison, VALIDÉ (`Vehicules.md`, « Les rétroviseurs ») ; « dans le jeu […] pour les véhicules » : ensuite

**Une escorte (2026-12-27), ses mots** : VALIDÉ (`LivraisonProtegee.md`, « Une escorte »)
1. « est-ce qu'on n'essaierait pas avec un homme de main qui est en voiture », « genre qui nous suit, tout qui nous protège » : un pick-up bleu derrière lui, deux hommes
2. « ou alors devant, je sais pas trop » : pas codé, selon son retour
3. « je sais pas combien on pourra se faire escorter », « donc, faut qu'on teste » : une ou deux voitures, deux boutons

**Son retour sur la blessure grave (2026-12-27, assis dans le pick-up, capture)** : refait, à essayer
1. « y a aucun feedback quand il est touché, on ne voit rien » : du volant, son bras gauche cachait le sang et les mains, posés en plus à la ceinture. Maintenant à chaque balle : une secousse, une giclée rouge, et du sang en plus de son côté gauche
2. « pourquoi il regarde vers le bas » : la tête était pliée exprès ; il regarde devant lui

**Son dix-neuvième essai (2026-12-27, bloqué, descendu à pied avec son homme), ses mots** : tout est codé, à essayer
1. « quand on le tue, il tombe, il s'écroule et c'est instantané », « un rigid body et pas une animation », plus de « petite pause » : pour tout PNJ tué debout ; assis, il s'affaisse toujours sur son siège
2. « il est pas trop intelligent », « on le tirait dessus, il était bloqué ou il bougeait pas » (son homme ; au journal : une seule balle tirée en 10 s, des Hill à 4 m) : corrigé
3. « à une limite […] il fasse tomber son arme, et il peut plus tirer », « du sang sur lui », « il se tenait le ventre » : à sa troisième balle
4. « j'ai pas testé encore dans la voiture quand il est touché »
5. OUVERT : la même blessure grave pour les Hill ? Vu au journal, pas touché : un Hill en a tué un autre d'une balle dans la tête

**Son retour suivant (2026-12-27, les blessures de l'homme pas encore testées), ses mots** : « je suis trop fan du gameplay », « c'est vraiment lourd »
1. « quand il est en dehors, je peux traverser son corps à l'homme de main » : corrigé, à essayer
2. « quand je suis conducteur et que je vise derrière moi, ça bug […] faut que ça bloque à un moment » : le regard bute, à essayer
3. « dans le debug, quand il est touché, l'homme de main, pour que je puisse tester » : deux boutons dans la fenêtre « en direct »

**Son dix-huitième essai (2026-12-27, avec l'homme de main, plus dur), ses mots** :
1. « c'est pas mal, j'aime bien »
2. son homme est mort : « c'est un peu du hasard, non ? » ; « ça pourrait être intéressant qu'il meure, mais comment faire en sorte que ça soit pas trop du hasard » ; « s'il meurt, on pourrait en recruter un autre, mais je sais pas » : OUVERT. Au journal : tué 2 s après la rencontre, d'une seule balle dans la tête (une chance sur dix, `chanceTetePnj`). Idée de Claude, pas validée : jamais tué d'un coup ; à zéro il tombe blessé, il ne meurt que si John le laisse là
3. sa réponse : « on doit avoir un feedback quand il est touché, ça, je suis d'accord » ; « quand il est touché, on a l'occasion de faire attention, et après, ensuite, de livrer », « ça peut être intéressant » : codé, à essayer (quatre balles, il se replie, sa vie à l'écran)
4. « j'ai jamais eu l'occasion encore de sortir de la voiture », « peut-être dans la vraie map » : le sauvetage dehors est laissé de côté

**Son dix-septième essai (2026-12-27, avec une arme puis avec l'homme de main), ses mots** :
1. « j'aime beaucoup mieux là, le gameplay que je viens de jouer » ; « on va dans le bon sens » : VALIDÉ, la version sans barrages
2. « je suis vraiment pas fan des barrages » : refusés pour de bon
3. l'arme : « c'est plus satisfaisant à jouer » ; « l'homme de main qui tire et tout, franchement, incroyable, t'as géré » : VALIDÉ
4. « avec les hommes de main, ajouter de la difficulté, donc peut-être l'IA un peu plus nerveuse », « peut-être aussi un peu plus nombreux », « il faudra jauger » : codé, à essayer
5. « j'ai eu l'impression que le conducteur était mort. Et la voiture, elle faisait que des tonneaux […] comme si elle buguait » : cause trouvée, corrigé, à revoir en jeu

**Son troisième essai (2026-12-27), ses mots** :
1. la scène de la poubelle : « c'est sympa », « pas parfait », « pour le proto, c'est très bien » : on n'y touche plus
2. « quand on fait du hors-piste, on perd beaucoup trop de dégâts », « qu'on en prenne beaucoup moins » : cinq fois moins
3. « il faudra tester dans la vraie map », « je sais pas si on pourra rester sur les routes » : à faire, plus tard
4. « le joueur, il n'a pas de choix que de subir », « le clan, il fonce tout le temps dans sa remorque » ; « il faudrait que le clan essaye d'arrêter le joueur, et après il se fight » : ils ne tapent plus la remorque, ils barrent la route ; on s'arrête, on contourne, on tourne avant ou on leur fonce dedans ; deux barrages ratés, ils abandonnent
5. « c'est beaucoup mieux » ; « peut-être améliorer la boucle » : la paie selon l'état du transport (validé, plus haut)

**Son quatorzième essai (2026-12-27), le barrage, avec une arme, ses mots** :
1. « j'ai l'impression que le joueur, il subit », « j'ai pas l'impression qu'il a le choix », « quand il a une confrontation, il peut juste s'en aller », « est-ce que c'est bien ? », « je suis perplexe »
2. le journal : arrêté net au barrage, une balle (100 → 75), il repart 5 s après, poursuivi, il livre les 4 bêtes. Partir ne coûte rien, rester ne rapporte rien : ce n'est pas un choix
3. sûr de lui : « il faut que tu enlèves les dégâts quand on va sur l'herbe ou etc. », « c'est les chocs qui va dans la remorque qui prennent des dégâts » : fait, virages compris ; les chocs de son pick-up comptent encore (le lui dire)
4. proposé par Claude, PAS validé, rien de codé : donner une raison de rester. Battre les Hill au barrage : la ville l'apprend, elle a moins peur d'eux, un commerçant de plus ose le suivre (la colonne vertébrale, `Vision.md`). Partir : il livre et il est payé, mais la peur ne bouge pas. Les armes et les hommes de main sont ce qui permet de gagner ces combats
5. sa question : « si je reste et que je me bats, ça veut dire qu'il faut tuer tous les ennemis de la ville, il faut tuer les ennemis qui me poursuivent, ça se passe comment ? Et même si je les tue, qu'est-ce qui se passe après ? »
6. sur la proposition du point 4 : « tu m'apprends rien », « comment ça, la peur, elle baisse ? », « qu'est-ce que ça change dans mon jeu ? », « actuellement, est-ce qu'ils ont peur ? », « tu t'inventes ». Vérifié : la peur des Hill n'est codée nulle part (seulement écrite dans `Vision.md`). NE PLUS en parler comme d'un système du jeu ; partir de ce qui existe et se voit (les Hill livrent Sam et remplissent sa vitrine ; « Les Hill m'ont livré. Je n'ai besoin de rien pour l'instant »)
7. REFUSÉ aussi (idée de Claude) : battus au barrage, les Hill ratent leur livraison chez Sam et sa vitrine se vide. « c'est pas réfléchi, ça a aucun sens parce que si on a plusieurs commerces, ça a aucun rapport », « je suis pas fan », « c'est nul ». Ne plus chercher une récompense en dehors de la route : deux idées refusées de suite. Rester sur ce qui se passe au barrage lui-même
8. « bah, c'est exactement ce que j'ai testé », « j'ai essayé de foncer dedans, j'ai été bloqué », « ils ont fait que me tirer dessus », « j'ai pu contourner et me barrer », « il y a quoi que tu proposes de plus qu'avant, là ? » (Claude reproposait « fuir, mais ça fait mal »). La cause vue dans le code : au volant, il ne pouvait pas se servir de son arme
9. proposé par Claude : tirer depuis le pick-up. « Ouais, pourquoi pas, c'est intéressant […] on peut tester ça », mais « il faut vraiment que ça soit quali de ouf ». Ses règles : « le point pour viser » ; « il faudrait que l'arme il sorte la main à la fenêtre comme ça et il tire là où on vise » ; « il peut pas tirer à l'intérieur de la voiture » ; « le point d'interaction dans la voiture, il faut pas qu'il apparaisse ». Codé (`LivraisonProtegee.md`, « Tirer par la fenêtre ») ; **validé au 15e essai**

**Son seizième essai (2026-12-27), les Hill qui ripostent, avec une arme ; homme de main pas essayé, ses mots** :
1. « c'est pas du tout agréable à jouer », « il y a des barrages partout, impossible de les traverser », « c'est pas du tout ce que je t'avais demandé », « faudrait pas que tu fasses des barrages partout » : les barrages sont REFUSÉS, éteints. Le journal : trois posés à chaque départ, deux au même carrefour (huit hommes d'un coup), foncer dedans arrête net
2. « que ça soit avec une arme ou pas d'arme, y a rien qui est bien » ; « l'arme, c'est bien »
3. l'homme de main : « j'ai pas testé », « ça changera rien tant que le gameplay est nul » : d'abord la livraison elle-même
4. codé à la place, à essayer : les Hill qui roulent (« plutôt pas mal » au 11e), et l'un d'eux vient à sa rencontre si personne ne l'a vu

**Son quinzième essai (2026-12-27), le tir par la fenêtre, ses mots** :
1. « c'est vraiment sympa, c'est vraiment agréable à jouer » : le tir par la fenêtre est VALIDÉ
2. « c'est beaucoup trop facile », « on sent que c'est simple », « il n'y avait pas vraiment de confrontation », « il faut améliorer absolument ça », « un peu plus dur, même quand on est tout seul ». Le journal : les Hill n'ont pas tiré une seule balle (assis, ils ne savaient pas ; au barrage, ils remontaient dès qu'il roulait) ; trois tués, un renversé, livré à 90 %. Codé : ils ripostent (`LivraisonProtegee.md`, « Les Hill ripostent »), **à essayer**
3. « ensuite », « qu'on attaque avec les hommes de main avec nous et qui nous aident », « qu'on ressente la différence » : un premier homme, codé (`LivraisonProtegee.md`, « Un homme de main »), **à essayer**
4. « après, on verra comment ça se passe pour gérer les hommes de main », « si on veut qu'ils viennent dans la voiture », « qu'ils nous suivent avec une voiture » : À DÉCIDER avec lui, après l'essai

**Son treizième essai (2026-12-27), sans puis avec une arme, ses mots** :
1. « là, c'est encore pire », « c'est pareil, j'ai testé avec et sans armes, j'ai eu aucune interaction », « ça va pas du tout »
2. « je sais pas comment on pourrait rendre ça bien »
3. la cause (journal) : sans arme, vu seulement à 57 s, l'abattoir 5 s après ; avec une arme, 70 s de route, jamais vu. La rencontre dépend du hasard : régler les Hill (nombre, vitesse, routes) ne fait que changer les chances. Le banc compte « poursuivi » même une poursuite de 5 s : il ne dit pas ce que Benjamin vit
4. ce qu'il a aimé, lui, c'est la confrontation une fois arrêté (7e essai)
5. proposé par Claude : arrêter de régler ; une rencontre sûre à chaque livraison, sur la route qu'il prend, à un endroit qui change : deux pick-up en travers entre les haies. Pas les barrages du 4e essai (lointains, on les ignorait). Ce qu'on y perd : éviter les Hill en choisissant sa route (sa demande n° 1 de « L'essai à fabriquer »)
6. sa réponse à cette proposition : « comment on va jauger ça ? », « on va pas mettre le blocage juste à côté de l'abattoir, parce qu'il n'y a pas de course-poursuite », « il faut pas mettre ça non plus devant la maison », « il faut quand même une logique », « pourquoi pas essayer, mais… je sais pas » : codé avec sa règle, **à essayer, pas validé** (`LivraisonProtegee.md`, « Le barrage »)

**Son douzième essai (2026-12-27), avec puis sans arme, ses mots** :
1. « quand je réussis la livraison, j'aimerais pas que tu me mettes le menu, j'aimerais continuer à jouer » : codé, à essayer
2. « je trouve que la vitesse, elle a pas du tout changé » : pas compris de quelle vitesse il parle ; journal : lui à 70 km/h, sa vitesse max d'origine. Question posée
3. « sans arme, c'est beaucoup plus facile », « faudrait peut-être ajuster pour que ça soit un peu plus dur », « c'est pas ouf » : deux pick-up par groupe aussi sans arme ; codé, à essayer
4. « si on est sans arme et que les Hill ont des armes, ça pose problème, je sais pas comment on peut rendre ça sympa avec des armes ou non » : ils ont ce qu'il a (déjà le cas) ; ce qui rend chaque version sympa reste ouvert

**Son onzième essai (2026-12-27), avec une arme, ses mots** :
1. « ouais, c'est plutôt pas mal »
2. « j'ai l'impression que tu as changé la vitesse aussi. Je t'ai pas demandé ça » : son pick-up ralentissait à chaque choc (jusqu'à 45 km/h au journal) ; retiré
3. « je suis pas trop fan que tu mettes une jauge du véhicule », « je voudrais garder quand même la remorque » : jauge du pick-up retirée
4. « j'aimerais pouvoir tester avec une arme et sans arme » : deux boutons, « la livraison sans arme » et « la livraison avec une arme » ; pendant le Play, en haut de la fenêtre

**Son dixième essai (2026-12-27), les Hill qui roulent, ses mots** :
1. deux livraisons, deux réussies : « c'était trop facile, donc ça va toujours pas » (journal : 54 s sans être vu ; puis vu à 22 m, passé, à l'abattoir 8 s après)
2. sa question, ouverte : « dans la progression dans le jeu, pour se faire sentir puissant, est-ce que c'est les armes ? est-ce que c'est les hommes de main ? », « qu'est-ce qui fait que t'es protégé ? », « il faut qu'on sente la différence »
3. « pour l'instant, c'est juste la confrontation et la protection dans la livraison qui va pas », « il faudrait améliorer ça »
4. proposé par Claude : chaque coup reçu fait perdre de la vitesse à son pick-up. Sa réponse : « ouais, ça peut être pas mal, mais après, si je peux aller au point de livraison tranquille, bah c'est pas ça qui va régler le problème, quoi. Mais pourquoi pas, ouais. »
5. codé, joué au onzième : le pick-up qui s'abîme (retiré) ; les Hill roulent plutôt sur son chemin ; routes de 150 m au lieu de 100
6. proposé par Claude pour sa question du point 2, pas validé : l'arme sert à gagner le combat une fois arrêté, les hommes de main protègent pendant qu'il roule

**Son neuvième essai (2026-12-27), avec une arme, ses mots** :
1. « c'est beaucoup mieux », « la confrontation elle est mieux » ; les animations : « j'ai pas trop vu », « c'est pas grave »
2. « c'est trop facile pour livrer » : « je peux prendre une route là où il y a personne, je vérifie qu'il y a personne et voilà », « il n'y a aucune difficulté » ; « je sais pas trop encore »
3. la cause (journal) : 1re partie, deux groupes l'ont vu, il livre quand même en 59 s sans être arrêté ; 2e partie, aux carrefours, aucun Hill à moins de 110 m, personne ne le voit : au dernier carrefour en 39 s. Les Hill ne bougent pas et une règle de Claude garde toujours un trajet libre
4. proposé par Claude, accepté pour essayer (« il n'y a pas de souci, on peut essayer ») : deux groupes sur trois roulent sur les routes, une route vide ne le reste pas ; codé, à essayer (`LivraisonProtegee.md`, « Ceux qui roulent »)
5. la poursuite n'est pas durcie : une seule chose à la fois

**Son huitième essai (2026-12-27), avec une arme, ses mots ; corrigé, « beaucoup mieux » au neuvième** :
1. « quand ils essayent de m'arrêter devant, l'IA, elle est trop intelligente », « dès que je vais à droite, il me bloque direct à droite », « on peut pas le dépasser » : il réagit en retard, se trompe parfois, reste en travers, est surpris quand on le passe
2. « il est en arrêt », « il accélère direct », « on sent que c'est faux », « ça va beaucoup trop vite » : il met un temps à repartir et prend sa vitesse peu à peu
3. « les armes, c'est sympa » ; « quand il tire ou il est touché ou quoi, il bouge, mais son animation, elle est bloquée » : pas de côté en visant, recul au tir, sursaut quand il est touché
4. l'homme qui ouvrait la remorque : « je t'ai jamais demandé ça », « le vol des bêtes, il se fait que quand on est mort » : enlevé
5. à surveiller : que ce ne soit pas devenu trop facile

**Son septième essai (2026-12-27) : la confrontation sans rien, VALIDÉE** (« ouais, c'est beaucoup plus sympa, j'aime bien »).

**Son idée (2026-12-27), acceptée, codée étape par étape : la confrontation change selon ce qu'on a**
1. le problème : avec des armes, puis des hommes de main, « on est comme ça avec plus de support, ça sera beaucoup trop facile », « je vois pas comment on pourrait, pour que ça soit plus dur »
2. « à chaque fois quand le joueur livre et qu'il a des armes ou des hommes de main, j'aimerais que la confrontation, elle soit différente »
3. « 3 méthodes différentes » : « sans rien, sans homme de main » ; « une livraison avec seulement des armes » ; « avec des hommes de main, ou alors avec aussi les deux »
4. avec des armes : « ça serait plus sympa de rajouter plus de véhicules pour que ça soit un peu plus dur » ; avec des hommes de main : « un peu pareil », « avec plus de personnes »
5. d'accord sur le principe ; « il faut que le jeu il sache qu'est-ce qu'il a au moment de la livraison, des armes, des hommes de main, les deux »
6. sa question, ouverte : « qu'est-ce qu'on fait en sorte pour que ça soit un peu plus dur » ; proposé par Claude : deux pick-up ensemble (un devant, un derrière), les Hill armés ; l'homme qui va prendre les bêtes pendant qu'on se bat : REFUSÉ au huitième essai, enlevé
7. **La livraison avec une arme : codée le 2026-12-27, jouée au huitième essai, corrigée, à réessayer** (`LivraisonProtegee.md`, « Livrer avec une arme »). « Quand on a une arme, les hommes de main, ils ripostent aussi avec des armes » ; « faut faire vraiment attention à gérer », « si on fait pas attention, on peut vite mourir »
8. l'ordre : « pour l'instant, on s'occupe avec une arme », « une fois qu'on a validé ça, on passe aux hommes de main »

**Son sixième essai (2026-12-27), ses mots ; « c'est pas encore ça, mais ça va venir » ; codé, « beaucoup plus sympa » au septième** :
1. « le joueur, il peut toujours aller au point de livraison sans se faire attraper » : trois groupes au lieu de deux (il avait dit « deux » : à confirmer)
2. repéré « par une autre voiture […] hyper loin », « j'ai pas compris pourquoi » : plus d'appel entre groupes ; un groupe ne chasse que s'il l'a vu lui-même
3. « quand je pousse la voiture, faudrait que je sente que je puisse quand même gérer », « là, je suis bloqué par la voiture et je peux plus rien faire » : leur pick-up cède ; en visant un bout, il tourne
4. les hommes : « il faudrait que je puisse les écraser », « qu'il y ait un rigid body » : renversés à plus de 10 km/h, corps physiques, ils restent à terre
5. « ils traversent les voitures, c'est pas du tout agréable » : ils en font le tour
6. « que je peux sentir que je peux quand même les contrer. Et que s'ils m'arrêtent, faut que… » : phrase pas finie, à lui redemander

**Son cinquième essai (2026-12-27), ses mots** :
1. la poursuite en étau : « c'est un peu mieux, mais c'est pas encore ça », « c'est sympa », « je sais pas trop quoi changer » : à creuser avec lui
2. « le plus important » : « j'ai l'impression qu'ils sont postés tout le temps au même endroit », « que ça n'a pas de sens », « je t'avais dit de les changer » : 58 places au lieu de 11, jamais le même coin deux fois de suite ; il n'en a pas reparlé au sixième

**Son quatrième essai (2026-12-27), la poursuite en barrages : REFUSÉE ; refaite, « un peu mieux » au cinquième** :
1. « ça va pas du tout encore la course-poursuite » ; « je roule, mais il se passe rien », « on sent pas qu'on est attaqué » : ils rattrapent en une dizaine de secondes et tapent dans la cabine
2. « il faudrait vraiment qu'ils réussissent à nous arrêter », « qu'il y a de la confrontation » : l'un passe devant et freine, l'autre bloque la portière
3. « à un moment, ils sont partis », « je t'ai jamais demandé qu'ils partent » : ils ne partent plus ; seulement après 12 s sans le voir
4. « je me sens pas en danger », « j'ai l'impression que je peux aller très facilement au point B » ; « qu'on se concentre vraiment sur la confrontation, le trajet » : l'autre groupe arrive en renfort
5. « dès que je fais des petits virages, le 100 % devient rouge un peu, mais ça ne descend pas » : corrigé, rouge seulement quand le chiffre baisse
6. « la physique, j'aime bien »

**VALIDÉ par Benjamin (2026-12-27), à coder plus tard : l'état du transport change la paie.** « Bien sûr, je veux que l'abattoir il paye moins » ; l'abattoir dit que « le client, il est pas trop satisfait des bêtes », et « que tu vas être payé moins » ; « selon l'état du transport, la récompense n'est pas la même ». Le calcul : « je sais pas encore, faut qu'on voit après », avec lui.

**Où se postent les Hill (2026-12-27), ses mots ; première version REFUSÉE au cinquième essai, refaite** :
1. « améliorer le côté stratégique, là où tu poses les clans », « c'est pas assez intelligent » : chacun garde sa route, il reste toujours un passage libre
2. « à chaque livraison, que ça change, que ça soit pas toujours pareil » : pas aux carrefours des dernières livraisons
3. « tu as mis 2 clans sur la même route, donc ça va pas » : plus jamais sur la même route, ni côte à côte
4. proposé par Claude, à valider : ils retiennent sa dernière route et s'y postent plus souvent

**Son deuxième essai (2026-12-27), la confrontation, ses mots ; « beaucoup mieux » au troisième** :
1. « ils ne peuvent pas me faire descendre de la voiture », « il faut le mettre » : l'un s'accroche à la portière, l'ouvre et le sort de force
2. « j'ai pas senti qu'ils pouvaient me percuter », « il faudrait peut-être accentuer ça » : coup dans la remorque, coup d'épaule, barrage ; on le voit, on est poussé
3. la poubelle « ça va pas du tout », « mon corps, il est hyper rigide » ; « on a la caméra, on peut pas bouger, ils nous portent, et après ils nous jettent dans la poubelle » : refaite par ses yeux ; « juste décoratif »
4. les dégâts : « vraiment pas mal, c'est beaucoup mieux » ; « mettre la remorque à 100 % et quand on prend des dégâts, on réduit » : fait
5. les collisions, « pas du tout agréable », « la voiture elle s'arrête », « que ça soit agréable quand on s'arrête » : refaites, on est poussé et on glisse au lieu de s'arrêter net
6. à lui demander : un bruit de tôle quand ça tape ? (aucun son ajouté)

**Son premier essai (2026-12-27), ses mots ; dégâts VALIDÉS au deuxième (« beaucoup mieux »)** :
1. « je suis pas du tout fan que chaque bête a sa vie ; il faudrait que la remorque ait son propre pourcentage de dégâts » (« très important ») : fait
2. « c'est pas du tout agréable de conduire : dès que je fais un petit virage, elles prennent des dégâts, là je roule normalement » : seuls un choc, un vrai virage à plus de 55 km/h et foncer dans un champ abîment la remorque
3. « le fait que les bêtes elles gueulent, c'est insupportable » : plus de cris pendant la livraison. À lui demander : les enlever ailleurs aussi (lasso, corde, marquage, remorque qu'on vient de remplir, bête qui a faim) ?
4. « j'ai pas eu de confrontation encore », « après on pourra voir » : la suite, avec lui
5. à décider avec lui : à quoi servent les dégâts (bêtes payées moins cher, ou réparation), et ce qui se passe à 0 %

Proposé par Claude, à l'essai, pas validé : rare (la première livraison chez un nouveau commerçant) ; les Hill se voient de loin, sur la route ; les deux groupes se jaugent
(nombre d'hommes, armes) ; plus faibles, ils reculent sans un coup de feu ; sinon se battre ou faire demi-tour. Le dernier face-à-face : candidat pour la fin du jeu.

## Ce que demande le commerçant (2026-12-21), Sam seul : les 7 points codés, à essayer

1. « un nombre de taureaux et un nombre de vaches »
2. « le poids aussi : des commerçants, ils ont un poids, comme on avait dit »
3. « il faut que le joueur il puisse le faire, faut pas que ça soit random, sinon trop punitif »
4. « il faut qu'on puisse négocier », « un truc cohérent »
5. « un juste milieu entre ce qu'on peut livrer et un peu de défi », pas exactement le nombre de bêtes prêtes
6. délai loupé : « la fidélité, elle diminue, il faut que ça soit clair »
7. « chaque commerçant a plus une demande en particulier » : « on essaye avec Sam »
8. l'écran de négociation : « c'est vraiment pas lisible, il y en a partout » : refait en tableau, à revoir
9. « checker combien de bêtes on avait », et « dans la mission, on voyait sur combien de bêtes le joueur a pris » : codé, à essayer
10. après l'heure, « je pouvais plus interagir avec le commerçant… il faut un feedback » : codé, à essayer
11. « mettre à jour tous les commerçants possibles, chaque mission pour chaque commerçant, leurs spécificités » : on garde les cinq, le supermarché d'abord ; « on va rien coder », se mettre d'accord sur un tableau

## La bête au lasso ne se laisse pas faire (2026-12-21) : « franchement incroyable ! »

1. « elle se cabre et les pattes arrière se déplacent, en vrai c'est pas possible… faut que ça soit cohérent » : codé, à essayer

## Quand on bloque quelqu'un, il s'énerve (2026-12-21) : « merci c'est niquel »

1. « vérifier qu'il n'y a aucun problème si je livre à l'abattoir alors que les Hill livrent, et vice versa » : à essayer
2. « un debug pour tester quand je livre et que les Hill arrivent » : fait, à essayer
3. pas encore vu : le camion de l'abattoir et les voitures de la ville bloqués

## Quand les Hill livrent (2026-12-21) : codé, à essayer

1. « une tranche entre 10 h et 16 h, ou 17 h », « à chaque fois au hasard »
2. « que le joueur puisse voir que les livraisons, elles se font » : plus rien la nuit
3. les caisses rouges qui restent visibles : « j'aime bien, je suis d'accord »
4. « ok un jour sur deux »
5. le joueur reste au quai : « ils finissent par repartir »

## Le camion bloqué et la mauvaise bête (2026-12-21) : codé, à essayer

1. « le camion était bloqué et ne retournait plus à l'abattoir » : « il faudrait régler »
2. « un feedback si on se trompe de bête » : le poids n'est pas bon, on emmène une bête pas demandée

## Des caisses aux barquettes (2026-12-21) : « c'est sympa », « dans l'ensemble, c'est plutôt pas mal »

1. pas encore vu : les Hill qui livrent 4 bêtes (« oui fais ça »)
2. À valider : 1 caisse = 4 barquettes
3. À valider : un commerçant pas fidèle est moins pressé (les Hill gardent sa vitrine garnie), donc paye moins

## Livrer à l'abattoir (2026-12-21) : « ça fonctionne bien » (transpalette de Sam, livreurs qui repartent, bouton « directement chez Sam »)

1. À décider : « je sais pas ce qu'on peut faire de la palette » (essai : Sam la sort, les livreurs la reprennent)
2. pas encore vu : les Hill qui livrent à l'abattoir
3. ENSUITE : « l'employé du joueur livre automatiquement chez l'abattoir »

## Du veau au taureau, dans Blender (2026-12-20)

1. « importer vraiment le mesh réel du taureau » : il est déjà dans `Bovins/Taureau.blend` ; dans le jeu, à l'essai seulement (point 11)
2. « une évolution entre le veau et le taureau, cohérente » : 4 âges côte à côte (veau, jeune, presque adulte, taureau) : fait, à valider
3. « j'ai mon mesh de veau dans les fichiers du jeu » : pas trouvé ; veau fait à partir du taureau et de ses 4 images
4. relier la croissance à la santé : fait dans l'essai (la vache négligée), à valider
5. « que les animations soient de la même frame » que les chevaux : taureau et 4 âges passés de 24 à 30 images par seconde, même mouvement : fait
6. « teste la hauteur en comparant un caractère du jeu » : John et le cheval à côté, hauteur écrite dessous : fait, tailles à valider
7. « améliorer les petites cornes sur le deuxième veau », leur contour : refaites (jeune et presque adulte) : fait, à valider
8. « range les fichiers » : vache dans `Animals/Bovins`, deux remorques et camion-citerne dans `Vehicules/source`, 4 images dans `Bovins/References/Vache` : fait
9. la vache, dans l'ordre : topologie, rig, robe, animations
   - pis et museau refaits : « beaucoup mieux, j'aime bien »
   - ventre arrondi, creux des côtés, rig avec tétines : « vraiment pas mal »
   - tête, cou et tétines plus souples : « j'aime beaucoup »
   - la même chose « sur le taureau » : fait sur le taureau adulte (« merci beaucoup »), puis « à toutes les bêtes » : veau, jeune, presque adulte : fait, à valider
   - « une robe qui se différencie du taureau » : rousse et noire, « on va garder les deux robes »
   - « améliorer le contour des yeux de la vache marron » : fait, à valider
   - « une petite vache, et qu'on voit l'évolution de la vache » : 4 âges (petite vache, génisse, jeune vache, adulte), dans les deux robes : fait, à valider
10. le cheval : « laisse-le comme ça, c'est très bien »
11. « fais la A » (croissance par étapes) « et après montre-moi l'évolution » : scène d'essai, TOUT LANCER « la croissance des bêtes » : fait, à essayer
12. « les couleurs, c'est très foncé, il faut que ça soit un peu comme Blender » : corrigé, à revoir
13. « son cou, ça se balance trop, c'est pas du tout naturel » (marche, etc.) : calmé sur les 8 âges, à revoir
14. « elle marche trop vite, c'est pas naturel » : vitesse réglée sur les pattes : fait (« niquel »)
15. « quand elle tourne, il n'y a pas d'orientation » : tête, cou, puis corps, sabots plantés : fait (« niquel »)
16. « changer tous les prototypes, les supprimer et mettre les nouveaux » : fait ; à essayer en jeu : lasso, corde, marque au fer, van, boire et manger
17. « les veaux n'ont pas de tétines » : fait sur les petites femelles
Ensuite : **les textures des remorques** (`Vehicules/source`). Le lasso modélisé : « ça sera pas nécessaire » (2026-12-21).

## Du pâturage à la remorque, à pied et à cheval : VALIDÉ en jeu le 2026-12-20 (« c'est parfait, il y a tout qui marche »)

Reste, pour plus tard :
1. à cheval : les rênes dans la main gauche, puis voir John monter et descendre
2. la vraie selle, avec étriers : Benjamin la modélisera

Codés avant, à essayer : [E] → « Lâcher le lasso » ; corde au-dessus de la tête ; montée une par une au van ; fenêtre en 3 onglets.
Plus tard : la bête qui suit « reste en face de moi ».
**Ouvert, à voir avec la progression** (2026-12-20, « j'ai pas de réponse à donner, on verra le moment voulu ») ; ne rien coder avant :
- le lasso : John l'a-t-il dès le départ ? (aujourd'hui : non, et sans lui aucune bête ne se déplace) ; 120 $, « un peu excessif, il faudrait peut-être diminuer le prix »
- les pâturages : « voir comment ils s'adaptent sur les terrains », « comme le problème avec le pâturage et les poulaillers dans le pâturage niveau 1 » : « il faudra qu'on y travaille »

## Le déchargement chez l'acheteur (2026-12-20)

Liste confirmée (« il y a tout »). Codé, à essayer chez Sam (bouton « DÉCHARGER CHEZ SAM ») ; les autres commerçants s'il aime.
1. « on se gare devant la porte » de l'enclos du commerçant
2. « ensuite on descend la porte de la remorque » : le joueur, jamais toute seule
3. « c'est au joueur d'appuyer sur son bouton et faire descendre toutes les bêtes »
4. « automatiquement, les bêtes, elles vont dans l'enclos »
5. faire descendre UNE bête choisie, toutes, ou les deux : « je sais pas trop » : les deux
6. « pour le commerçant, ouais, on peut tester » : il regarde passer les bêtes une par une, referme, vient payer
7. aucun son ajouté
Après son essai (« c'est bien, mais sans plus ») :
8. « que les barrières puissent s'ouvrir une fois qu'on est proche d'elles » : codé, à essayer
9. une fois payé, « il faudrait pas que le dialogue autre chose s'affiche » : codé, à essayer
10. « on livre les bêtes et ensuite comment elles vont au commerce » : Sam les emmène derrière sa boutique, puis remplit sa vitrine (« c'est pas mal ») : essayé
11. « la navigation plus intelligente, il fait un grand détour » : portillon à l'arrière de l'enclos, en face de la porte : codé, à essayer
13. le radar de recul « sonne alors qu'il n'y a aucun obstacle derrière » : codé, à essayer
12. « que le joueur ne puisse pas rentrer » dans l'arrière-boutique : codé, à essayer

## La négociation avec un commerçant, en jeu (2026-12-16)

1. « installer ce code en jeu et voir comment ça fonctionne en jeu » : la maquette web, dans la scène d'essai de la boucherie
2. « un visuel clair », « très joli », pas un dialogue : l'écran prix / nombre de bêtes / délai
3. le commerçant fait sa demande ; s'il refuse, il dit ce qui le gêne et on y répond
4. « il a une patience », « 3 essais »
5. négociation « bien faite, on augmente le curseur ; mal faite, on le descend » : de « il s'en fiche » à « fidèle »
6. « quand il est fidèle, on peut quand même négocier plus »
7. patience à zéro : client ou fidèle, « il accepte le prix de base » ; il s'en fiche ou il teste, « il te dit non »
8. les paliers : 2, 4, puis 6 bonnes négociations (réglables)
9. « il faut quand même un dialogue pour négocier » : on parle d'abord, le joueur choisit son sujet ; « il faut pas que ça lance direct » l'écran
10. livrer pour de vrai avant la fin du délai ; pas à temps : « il le paye pas », « il baisse la fidélité », « le joueur, il perd pas ses bêtes »
11. l'ancienne négociation refusée (parts, homme des Hill) retirée de la scène
12. « le texte est énorme, retravaille-le » : l'écran refait en un seul petit bloc
13. « quand j'interagis avec une bête et que je veux qu'elle me suive, je veux la roue d'interaction » : la vraie colonne d'actions de [E]
14. « pour les transporter, je veux un pick-up avec un van » : les vrais
15. « base-toi sur le gameplay actuel » : plus rien d'inventé (bêtes, enclos)
16. « il touche l'argent une fois qu'il a fini et qu'il a réussi la mission » : payé d'un coup à la fin
17. « dans l'enclos, il faut qu'il les compte », « dans les noms des missions, 1 sur 4 »
18. « cliquer dans l'enclos et dire à la bête d'aller dedans » : elle y va seule, sans se heurter aux barrières
19. « la date butoir n'est pas du tout en rapport avec la mission » : « demain » = demain avant 18:00, à l'heure du jeu
20. « c'est hyper facile de négocier alors qu'on est personne », « il n'est pas très réticent » : fermé au début, il s'ouvre avec la fidélité (proposition validée : « ça me va »)
21. « pour pouvoir marchander avec un commerçant, il faudrait résoudre un problème qu'il a », « faire une liste de tous les problèmes » : il enlève « les Hill prennent de l'argent chaque semaine » et « payer sa dette » ; restent 5 pistes (`GameDesign.md`)
22. le problème de Sam (« oui ça me va pour Sam, code-le ») : les bêtes maigres des Hill ; lui amener une bête de 500 kg, il vient la voir, puis il accepte de négocier (« c'est nickel »)
23. « s'il me voit, hop, il m'interpelle » : Sam s'arrête et lui parle au lieu de continuer vers l'enclos
24. « il faut que la personne soit bien là » : Sam ne retourne plus à son poste pendant la négociation
25. « je vois pas du tout que je gagne de l'argent » : le gain se voit à l'écran
26. le problème d'un commerçant : « il faut pas que le joueur reçoive de l'argent »
27. « il lui donne des liasses de billets à la main, et après ça va dans la poche du joueur »
28. « une roue pour comprendre qu'on veut mettre la bête qui nous suit dans l'enclos » : la colonne d'actions de [E] sur l'enclos
29. « un bouton pour tester, pour qu'il me donne l'argent »
30. « le bras, il est trop tendu », « quelque chose de plus agréable » : les coudes pliés
31. « quand je lui ramène la bête, il ne la prend pas, elle reste ; si ensuite je fais une livraison, la bête est comptée » : il la prend

## Les seuils de poids (2026-12-17)

1. « on ajoute des seuils de poids », « un commerce prend pas en dessous d'un seuil » : Sam 500 kg, abattoir 350 kg
2. « autre commerce prend plus que le seuil habituel » → « réponse A » : Sam fidèle, une grosse commande à 620 kg
3. « faut faire attention que les prix soient réfléchis » → « oui les prix me vont »
4. « ajouter du foin moyen et du foin de qualité avec tes réglages »
5. « diminuer le temps d'une génisse qui devient adulte » : 30 → 10 min
6. négociation : « voir le nombre de bêtes prêtes à être vendues », « 1 / 3 » ; puis « affiche mon vrai total de bêtes prêtes »
7. « si le joueur choisit de livrer demain ou dans 3 jours, faut que le jeu sache si des bêtes seront prêtes »
8. « quand le commerçant demande de l'aide au début, le joueur peut accepter ou refuser »

## Les remorques (2026-12-17)

1. « des livraisons avec 6 bêtes alors que je peux en transporter que 2 »
2. « tester de livrer avec d'autres remorques de 4, 8, 12 places »
3. « une action qui les fait toutes descendre »
4. « une action pour faire descendre une bête qu'on choisit »
5. ajouter les bêtes, « on peut essayer avec A » : plusieurs suivent, un seul ordre pour toutes les faire monter
6. « quand je les fais descendre, faut qu'elles puissent toujours me suivre »
7. elles me suivent, j'interagis avec la remorque : « choisir mettre toutes les bêtes ou retour »
8. « c'est un peu flou pour savoir où on doit interagir pour ajouter les bêtes » : pas de carré jaune, « un bouton à l'intérieur du van »
9. « la livraison n'est pas agréable surtout quand on a plus de bêtes » : le quai (4 bêtes et plus) et à pied (2 ou 3), Sam vient tout seul ; « on peut tester et je te dis »
10. « améliorer la conduite avec la remorque car elle est trop statique »
11. « pour les 12 places on va mettre un camion et non une remorque »

## D'autres commerces dans la scène (2026-12-17)

1. « qu'on élargisse un peu plus la scène »
2. « ajouter un commerce qui demande plus de bêtes »
3. « un commerce supermarché qui demande minimum 10 bêtes »
4. « ajoute des pâturages avec des bêtes pour que je vois et test »
5. « pas encore convaincu sur le point de livraison » : à décider avec lui
6. « on ne peut pas voir le poids des bêtes qu'on prend »
7. « 12 ça paraît énorme, comment on juge ? » : un maximum par commerçant, il refuse au-dessus

## Le lasso (2026-12-17)

1. « quand on prend une bête, ça affiche son poids et sa qualité »
2. « une fois qu'on a pris au lasso la bête, on peut choisir qu'elle nous suive ou non »
3. « si oui, le lasso s'enlève et elle nous suit »

## Le marquage au fer (2026-12-18)

1. « pour l'instant, on va rester sur le lasso » pour le poids (bascule et balance retirées)
2. « qu'on marque les bêtes qu'on achète » : au fer, avec la marque du ranch
3. « il faudrait qu'on implémente cette mécanique », « qu'on teste »
4. « il peut pas se tromper le joueur », « que ça se fasse une fois », « s'il doit le faire beaucoup de fois, faut que ça soit satisfaisant », pas un mini-jeu
5. le fer : un vrai objet sur son brasero, pris et reposé avec [E] (« oui ça me va »)
6. « le fer offert au départ »
7. « s'il recule, le fer reste collé sur la bête » : une limite, il ne peut pas reculer au-delà
8. ce que le fer apporte : une bête volée marquée se retrouve dans l'enclos d'un acheteur, on la reprend (« oui j'aime bien »)
9. « seulement les clients fidèles me le signalent »
10. « ajoute le bouton pour que je debug »

## Les bêtes qui suivent, et les directives (2026-12-18)

1. « elle me suit hyper mal », « elle prend pas du tout en compte la navigation », « quand je recule, elle va tout droit »
2. « les directives, elles sont pas claires », « pas du tout intuitif »
3. « le lasso, ça peut être intéressant », « pousser ça avec le lasso », « rendre le gameplay vraiment utile avec le lasso »
4. pousser les bêtes : déjà essayé, « trop compliqué », « elles s'en allaient », pas agréable
5. « qu'on teste la mécanique où ça passe par le lasso » : attrapée = elle suit, sa corde se voit, le lasso revient ; clic droit lâche ; [E] pâturage/enclos/van la dépose
6. « pas du tout fan de pouvoir attraper plusieurs bêtes en même temps » : une seule au lasso
7. « je veux toujours qu'il y ait l'interaction où je peux faire suivre » ; le lasso améliore les directives : « fluide, efficace, cohérent »

## Sentir la négociation, et prendre la boutique (2026-12-18)

1. « sentir l'enjeu », « vraiment sentir la négociation » (la carte « poids promis » ne règle pas ça : « pas fan »)
2. il fait une offre, on peut accepter, demander plus (il fait une contre-offre) ou partir : « beaucoup plus intéressant »
3. une raison de partir : « la 2 » : son besoin se voit dans sa boutique (vitrine vide), attendre = il paye plus, mais les Hill peuvent le livrer avant
4. « améliorer l'aspect visuel de la boutique »
5. « sentir qu'on prend possession de la boutique », « un avant et un après »
6. quand la boutique reçoit la marchandise : « des clients qui viennent », « mettre en rayon »
7. « qu'on voit que c'est nos aliments à nous »
8. « très simple pour l'instant, phase de proto » ; « ce sentiment de puissance où on commence à acquérir le commerçant »
9. « des boîtes qui appartiennent aux Hill… on voit la marque » ; « pas fan du H devant la boutique »
10. « le quota change selon la fidélité » : il s'en fiche / teste beaucoup de Hill, client 50-50, fidèle (contrat) que le joueur
11. « reprendre comme avant » : choisir les jours et le nombre de bêtes en marchandant, « cohérent avec ce qu'il veut »
12. « pas le nom du clan, le logo des Hill », simple (le design plus tard)
13. « un bouton pour voir comment les Hill livrent » : « je vois les bêtes livrées », « que ça change le magasin », « que ça se voie visuellement »
14. « le commerçant qui récupère les bêtes dans le carton, ça va pas du tout » : les bêtes disparaissent, il emballe derrière son rayon, puis met en rayon
15. « qu'il les gare sur l'allée et pas sur la route »

## Le contrat d'un client fidèle (2026-12-17)

1. « fixer son prix, nombre de bêtes par semaine »
2. « faut trouver un bon rythme » : 1, 2 ou 3 livraisons par semaine, au choix
3. « après c'est lui qui négocie » : il écrit au téléphone pour changer une livraison
4. « à moins que la fidélité diminue » : seulement si une livraison manque, jusqu'à perdre le contrat
5. « une autre interface pour comprendre que c'est important et que c'est un contrat » : une feuille à signer
6. « pour le prix il faut qu'il dise le max pour qu'on puisse négocier »
7. « laisse le joueur signer » : il trace sa signature à la souris
8. PLUS TARD : « automatiser les livraisons » ; les Hill, « faire pression »

## Le fumier : la santé vient du lieu (2026-12-16, prototype dans la scène de la négociation)

1. « que tu refasses la scène négociation boucherie »
2. « que tu ajoutes un seul pâturage avec quelques bêtes »
3. « que tu implémentes la mécanique qu'on a parlé » : les bêtes font du fumier, on le voit au sol ; trop de fumier : leur santé baisse
4. le ramasser à la fourche, le charger dans la brouette (« c'est vraiment intéressant de ramasser le fumier »)
5. l'épandre sur l'herbe usée : elle repousse
6. « tu peux laisser la négociation »
7. « cliquer avec le clic gauche », « avec la fourche comme ça à prendre » : le geste de la fourche à la souris, pas juste [E]
8. « un système d'herbe qui permet de grandir », « qu'on l'utilise pour les pâturages et qu'on voie la différence » : les brins repoussent là où on épand
9. « un speed sur l'herbe pour qu'on la voie diminuer »
10. « je veux pas juste le jeter, normalement on doit pas le mélanger ? » : le bac à compost (« oui on peut essayer avec le compost ») : fumier + foin, mélanger à la fourche, il chauffe, on épand
11. « quand il a la fourche prise, il ne peut pas prendre un autre tas avant de l'avoir déposé ou jeté »
12. « je ne peux pas mettre le tas avec E, seulement avec clic gauche » ; « quand je veux prendre la brouette, le menu d'interaction s'ouvre et marque prendre la brouette » ; « cette règle est pour tous les objets »
13. « je veux que les tas tombent 1 fois par jour »
14. « code la sauvegarde du fumier »
15. « le fumier seul, il devrait être plus long que le compost » : la repousse
16. PLUS TARD (pas demandé pour ce proto) : la paille des poules, le quad, l'employé

## La progression avec les bêtes, dans la scène de la négociation (2026-12-16, codé, à essayer ; le point 4 reste à décider)

1. « qu'on puisse voir toutes les étapes d'amélioration » : entretenir, transporter les bêtes
2. « que des bêtes, pas des œufs »
3. « voir ce qu'on peut faire dans le jeu, la progression »
4. « pas encore satisfait de comment on peut entretenir les bêtes », « très primaire, très basique » : à trouver avec lui (3 idées proposées, pas de réponse)
5. « ajouter dans la scène tous les transports possibles, toutes les améliorations possibles pour les bêtes »
6. « que les pâturages ça soit plus explicite »
7. « qu'on comprenne avec l'évolution »
8. « pour chaque objet, que ça soit plus concret, parce que là c'est un peu le bazar »

## Supprimer l'achat de commerces (2026-12-16)

1. « tout l'aspect où on peut acheter les commerces » : supprimé
2. « gérer les commerces à l'intérieur avec les clients, etc. » : supprimé
3. « je veux plus de code par rapport à ça »
4. la boucherie du prototype : « garder sans l'achat »
5. les deux locaux à vendre de la carte : « oui, retire-les »

## Prototype économique (Studio, DEC-002 + DEC-003, 2026-12-11)

1. « développe les décisions validées à la réunion »
2. une scène d'essai : le joueur, un éleveur PNJ, un habitant PNJ et un commerce indépendant
3. le besoin d'un PNJ déclenche une action visible
4. puis une transaction qui change le stock et la trésorerie du commerce
5. ANNULÉ le 2026-12-16 : le joueur peut ensuite acquérir le commerce
6. chaque changement du stock ou de la situation du commerce se voit en jeu (rayons, actions des PNJ), sans menu de debug
7. le commerce : une boucherie ; l'éleveur livre de la viande
8. les deux besoins : l'habitant vient acheter, la boucherie qui manque appelle l'éleveur
9. ce qui se voit : « le stock qu'il y a dans le magasin, comme convenu »
10. ANNULÉ le 2026-12-16 : (DEC-004) après le rachat, le joueur dépose de son argent dans la caisse de la boucherie
11. (DEC-004) rayon vide et caisse insuffisante : le blocage se voit en jeu
12. ANNULÉ le 2026-12-16 : (DEC-004) le dépôt couvre la commande : le boucher commande, l'éleveur remplit le rayon sous nos yeux

## Les permis (2026-12-09)

1. « développer plus les permis avec ce qu'on y gagne, car je ne vois pas de différence »
2. « à chaque permis, on puisse débloquer la possibilité de vendre des bêtes » : le permis de vente alimentaire pour les bêtes
3. « un permis pour les chevaux »
4. « en plus du permis, on garde quand même les contacts »
5. sans permis, on peut toujours vendre (abattoir, boucherie) ; les missions gagnent plus, « c'est un bonus » ; « pareil pour les chevaux »
6. supprimer la licence de grossiste ; supprimer la coopérative
7. les permis s'achètent « au bureau du shérif »

## Les chevaux (2026-12-09)

1. « tu peux poser l'acheteur du particulier dans la carte »
2. permis des chevaux « similaire aux autres permis »
3. « combien de chevaux » : au début 4 box, améliorer un cheval prend du temps, « on peut pas demander direct 10 chevaux » ; « par exemple après 1 an » ; à réfléchir ensemble
4. 1★ : « un cheval qui est pas du tout précis » ; « plus ça monte et plus il y a des trucs précis » (la race, « plein de choses ») ; le client peut demander une spécialisation et des compétences (exercices)
5. les clients : les ranchs voisins, le centre équestre à côté de l'école, l'acheteur de compétition (pas les habitants)
6. « mets tous les chiffres dans le Google Sheet », « avec les prix des chevaux » ; une mission jamais sous le prix d'achat
7. 1★ : « juste une compétence, n'importe laquelle »
8. coder les missions de chevaux (les chiffres de l'onglet Chevaux)
9. « dans la carte de debug, un terrain avec des chevaux »
10. « que je puisse tester la mission pour les chevaux avec une remorque faite pour »
11. « un terrain un peu plus grand, où j'ai tout ce qu'il faut pour élever les chevaux » : écurie avec ses box, carrière, grange avec du foin
12. « ça bug énormément dans la carte de debug » : « je crois c'est le téléphone », « il reçoit gavé de messages »
13. « j'ai des missions de bêtes alors que je suis au palier Inconnu »
14. « est-ce que tu avais mis à jour tout ce qu'on a fait » dans la carte de debug ?
15. les contacts : « catégoriser avec les lettres de l'alphabet », « avec une molette »
16. « règle encore les saccades du jeu, ça bug encore trop à cause des messages » ; puis « toujours à 20-30 FPS », « ça va que dans la carte debug », « peut-être toutes les missions qui s'affichent en même temps » ; « cherche ce qui va pas, je vais pas faire des tests à chaque fois »
17. « les pâturages, etc., ne s'adaptent pas à l'inclinaison du terrain », « il faut qu'on le règle » ; (2026-12-10) « aussi les poulaillers » ; forte pente : « il suit, toujours »
18. PLUS TARD : la carrière posée par l'essai : « tu as mis une plateforme en dessous, c'est pas du tout ce que je veux, je voulais juste la plateforme pour les chevaux »
19. « un compteur de FPS, pour que je puisse voir »
20. (2026-12-10) « l'acheteur à qui je veux vendre mes bêtes, son menu ne marche pas » : celui « qui se trouve dans le désert »
21. (2026-12-10) « si je veux vendre 3 chevaux je ne peux pas, la remorque n'a que deux places » → un plus grand van (4 places), le petit reste
22. (2026-12-10) « génisse, c'est quoi ? » → « mets des noms explicites »
23. (2026-12-10) « attention à l'UI des missions, on ne comprend pas et c'est coupé »

## Le site Hogarth (2026-12-10)

1. « sur mon site, mettre tous les prix des terrains, etc., de tout ce qu'on peut acheter »
2. « mettre tout à jour sur mon site »
3. « ajouter le prix des terrains »

## Optimisation (2026-12-08)

1. « trouve les choses qui font baisser le nombre d'FPS de mon jeu » : ombres et forêt des collines validées (« c'est good ») ; reste la mesure du gain et le reste de la liste (`Docs/Performances.md` : PNJ, chemins, recherches dans la scène, scripts)
2. « on attaque les saccades » : mesurer les à-coups en jeu (outil « Mesurer les saccades »), puis corriger ce qui les cause (mesuré : commerce, commandes de bêtes, patrouilles ; corrigé, à re-mesurer)
3. « tu peux optimiser ? » → les arbres de la zone dessinés en série (son choix)
4. « tu peux supprimer tous les arbres côté désert »
5. (2026-12-09) « même dans la carte principale on descend à 35 fps, bon, on va faire une opti » ; après la passe : « correct mais sans plus »
6. « les LOD des arbres changent vite alors qu'on est proche, faut faire attention »

## Les ventes par palier (2026-12-08)

1. « à chaque palier, on augmente le prix de vente » : les prix de vente de tout ce qu'on vend (bêtes, œufs…)
2. « on augmente aussi les quantités demandées », « une bonne progression pour chaque palier » (pas de 18 à 42 d'un coup)
3. pas de plafond : « s'il a plein de pâturages, il faut qu'il sente qu'il peut en livrer plein »
4. « mets tout ça dans un tableau, il ne faut pas que ça dérègle le jeu »
5. le joueur compose son terrain comme il veut : rien qui impose une façon de jouer

## Les missions par palier dans l'appli (2026-12-08)

1. « dans l'icône des missions, fais pour chaque palier » : un onglet par palier
2. « quand tu cliques, tu peux vérifier toutes les missions vis-à-vis de ce palier »
3. « un petit bouton que tu peux cocher » pour activer ou désactiver les missions du palier
4. désactivé : « on ne peut plus recevoir de missions » de ce palier ; activé : on les reçoit
5. chaque palier a ses propres missions, à ses quantités et ses prix ; « comme d'habitude » (1★, 2★, 3★), dans son onglet, pas mélangées
6. les paliers pas encore atteints : onglet visible, fermé

## Le menu de debug [F8] (2026-12-08)

1. « mets-moi dans le debug tous les permis qu'on a actuellement »
2. « que je puisse les acheter et acquérir les bénéfices »
3. « pouvoir travailler avec les missions »
4. « retravaille le menu de debug : beaucoup trop de boutons, c'est vraiment pas lisible »
5. « réorganise tout »
6. « enlève les choses dont j'ai pas besoin et que j'utilise pas »
7. « c'est la même chose, améliore le design »
8. « supprime l'onglet viande et boucle »

## La progression (2026-12-07)

1. « fais une scène où je peux tester les choses et voir l'évolution »
2. les 5 étapes : Inconnu / Un nom / Quelqu'un / Une figure / Le boss (20/40/60/80), à qui tu vends et ce que tu peux obtenir
3. « le motel, le fast-food… est-ce que je peux le tester ? »
4. « fais-moi une scène avec tout ce qu'il faut pour vendre, et j'aimerais tester chaque palier »
5. la boulangerie, la supérette, le Grand Hotel : jamais de missions 2★ ; les étoiles = difficulté et récompense
6. le parc d'engraissement « pareil »
7. abattoir et Reed : ajouter leurs missions 3★
8. « je peux pas défiler les commandes »
9. « beaucoup trop de texte, les messages, on comprend pas, tout est illisible »
10. « je ne vois aucune différence entre chaque rang de renommée »
11. PLUS TARD : « tester les permis et les missions qu'on peut faire avec » (Un nom, Quelqu'un), « pour que je voie la différence » ; « j'avais senti aucune différence entre un connu et un nom » : que ce soit solide

## Reproduction au bouton (2026-12-07)

1. « quand on interagit avec un taureau ou une vache, dans la roue d'interaction » : une action pour lancer la reproduction
2. « si les conditions le permettent » (sinon la ligne est grisée)
3. plus de reproduction automatique : seulement au bouton
4. on voit le taureau aller à la vache, ils restent un moment ensemble, puis elle est pleine
5. « dans la pancarte, ajouter le temps que met une bête pour devenir adulte »

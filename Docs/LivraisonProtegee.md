# La livraison à protéger (2026-12-27, essayée seize fois, confrontation sans rien validée)

Amener ses bêtes du ranch à l'abattoir. Deux dangers : les chocs (la remorque s'abîme) et les Hill postés aux carrefours. Demandes de Benjamin, avec ses mots : `EnCours.md`, « L'essai à fabriquer ». Scripts : `Assets/Ranch/Scripts/Livraison/`.

**Écrit à neuf.** Rien de l'ancien vol (`VolDeBetes`, `VolsDesHill`) ni des patrouilles : « c'était des protos, je suis pas encore satisfait ». Ne pas s'en inspirer. Seules les briques de base servent : conduite, remorque, `HommeDeMain`, `CombattantPnj`, `Vie`.

**Essayer** : Ranch > Essais > « TOUT LANCER : la livraison sans arme » (scène générée `Scenes/Essais/LivraisonProtegee.unity`). État, boutons et réglages : fenêtre « Livraison à protéger ». Journal : `Logs/Tests/livraison_protegee.txt`. La partie d'avant : `livraison_protegee_avant.txt`. Quinze essais de Benjamin le 2026-12-27 ; au 7e, la confrontation sans armes ni hommes de main : « c'est beaucoup plus sympa, j'aime bien ». La suite, en discussion (elle change selon ce qu'on a) : `EnCours.md`, « Son idée ». Les dégâts de la remorque : « vraiment pas mal, c'est beaucoup mieux ». La scène de la poubelle : « c'est sympa », « pour le proto, c'est très bien ». La confrontation : « beaucoup mieux », mais « le joueur, il n'a pas de choix que de subir ». 4e essai : la poursuite en barrages **refusée** (« je roule, mais il se passe rien »). Refaite en étau, compilée, essayée au banc (`Tools/Test/PoursuiteHill`). 5e essai : « un peu mieux, mais c'est pas encore ça », « c'est sympa », « je sais pas trop quoi changer ». Les places des Hill, refaites après ce 5e essai : **pas encore jouées**.

## Ce que le joueur vit

1. Au volant, 4 bêtes dans la remorque (3 vaches, 1 taureau). 16 carrefours à 150 m environ les uns des autres (100 m jusqu'au 10e essai), 4 routes en moins, des haies qui cachent la route voisine. On peut couper par les champs (trou dans les haies).
2. Au milieu du trajet, un barrage (« Le barrage »). Barrage décoché : trois groupes des Hill (deux pick-up, quatre hommes, avec ou sans arme depuis le 12e essai ; deux groupes jusqu'au 6e essai : il livrait sans croiser personne), postés ailleurs à chaque livraison, à un angle ou embusqués au milieu d'une route (« Où ils se postent »).
3. En vue (60 m), ils le reconnaissent en 0,4 à 1,6 s, courent à leur pick-up et le rattrapent. Un groupe ne chasse que s'il l'a vu LUI-MÊME. Coup d'épaule dans la cabine, puis il passe devant et freine ; si un deuxième groupe l'a vu aussi, il reste à sa portière et tape (« La poursuite »).
4. Arrêté : ils descendent, l'un ouvre sa portière et le sort de force (vu par ses yeux), puis ils se battent aux poings ; le deuxième attend 3,5 s. Tant qu'on lui tient la portière (1,2 s), repartir à plus de 14 km/h fait lâcher l'homme.
5. Leur échapper : pousser leur pick-up en visant un bout, un coup de volant dans leur portière (ils calent), renverser les hommes, ou 12 s hors de leur vue (ils suivent ses traces en attendant). Ils n'abandonnent jamais d'eux-mêmes ; ils s'arrêtent à 18 m de l'abattoir (gagné à 16).
6. À l'abattoir : gagné, plus rien ne lui arrive. L'objectif se coche, pas de message, il continue à jouer (12e essai : « j'aimerais pas que tu me mettes le menu »).
7. K.O. : par ses yeux, sans pouvoir bouger, ils le portent et le jettent dans la poubelle du carrefour le plus proche (clic ou Espace : passer), puis un message dit combien de bêtes ils ont prises. « Recommencer » : tout repart du ranch, chargement complet.

## Livrer avec une arme (joué une fois, au 8e essai : « les armes, c'est sympa » ; corrigé depuis, **à réessayer**)

Benjamin : « quand on a une arme, les hommes de main, ils ripostent aussi avec des armes » ; « faut faire vraiment attention à gérer », « si on fait pas attention, on peut vite mourir ». D'abord l'arme ; les hommes de main une fois validé ; les deux ensemble en dernier.

**Essayer** : Ranch > Essais > « TOUT LANCER : la livraison avec une arme », ou dans la fenêtre « RECOMMENCER AVEC UNE ARME » (ou « SANS ARME », les deux en haut). Au départ, le jeu regarde s'il a un pistolet dans son sac (`LivraisonProtegee.AvecArme`) ; l'essai le lui donne ou le lui retire. Sans arme, rien ne change de la version validée.

- **Deux pick-up par groupe, quatre hommes armés** (`GuetHill.Binome`) : l'un barre, l'autre reste derrière la remorque (`PiloteTraqueHill`, consigne `Fermer`). L'un le voit, les deux partent.
- **Ils ne vont plus à la portière, ils tirent** (`TireurHill`) : à l'abri derrière leurs pick-up, ils sortent à deux au plus, 3 ou 4 balles, et se recachent. Touché, l'homme se remet à l'abri. Sans le voir pendant 5 s, l'un d'eux fait le tour.
- **Personne ne touche à la remorque pendant la livraison. REFUSÉ au 8e essai** : un des hommes ouvrait la remorque et emmenait une bête (idée de Claude). « Je t'ai jamais demandé ça » ; « le vol des bêtes, il se fait que quand on est mort » ; en livraison, « jamais il s'arrête comme ça ». Les bêtes ne se perdent qu'au K.O. Ne pas y revenir.
- **Leurs gestes** (8e essai : « quand il tire ou il est touché ou quoi, il bouge, mais son animation, elle est bloquée ») : en visant, il marche de côté ou à reculons, face à John (`CorpsPnj.Visee`) ; à chaque tir, l'arme saute et l'épaule encaisse (`ArmePnj`) ; touché en marchant, son buste part avec le coup et ses jambes continuent (`CorpsPnj.Sursauter`) ; touché à l'arrêt, il chancelle une demi-seconde, puis court s'abriter. Pas vu tourner avant son essai.
- **John** : [E] pour descendre, le pistolet est déjà en main ; ou il tire par sa fenêtre (« Tirer par la fenêtre ») ; réserve illimitée. Au volant, les balles passent par les vitres. Tirer sur leur pick-up ne fait rien, sur la remorque non plus.
- **K.O. et poubelle gardés**, pas de mort (il l'avait refusée : « un peu trop »).
- Pousser leur pick-up est plus lent tant que quelqu'un s'y défend (`vitessePousserArme`, 4 km/h) : idée de Claude, sinon on repart avant le combat.

**Mesuré au banc** (`Tools/Test/FusilladeHill`, vrai code des tireurs, l'adresse de John supposée, 200 combats) :

| John | K.O. | au bout de (médiane) |
|---|---|---|
| debout, ne fait rien | 100 % | 8 s |
| reste au volant, arrêté | 100 % | 10 s |
| debout, tire sans se cacher | 42 % | 12 s |
| court sans arrêt en tirant | 41 % | 17 s |
| à l'abri, sort tirer | 16 % | 17 s |
| à l'abri, attend | 85 % | 25 s |

La poursuite à deux (`Tools/Test/PoursuiteHill`, mode `4`) : en une minute, arrêté 73 % s'il ne fait que rouler, 26 % s'il esquive, 8 % avec les réflexes d'un joueur ordinaire ; le deuxième est derrière dans 50 à 66 % des cas. Pas au banc : les haies, l'animation, la sensation.

Piège trouvé au banc : l'homme s'arrêtait 30 cm avant le bout de son pas de côté, son abri lui cachait John et il ne tirait jamais (debout face à eux, 4 combats sur 10 finissaient figés).

## Plus de barrages (16e essai) : ils viennent à toi (**VALIDÉ au 17e** : « j'aime beaucoup mieux »)

16e essai : « il y a des barrages partout, impossible de les traverser », « c'est pas du tout ce que je t'avais demandé ». Les barrages posés sont éteints (`LivraisonProtegee.AvecBarrages`) ; ne pas les remettre sans qu'il le demande. Retour à « Ceux qui roulent ». En plus (`VenirALui`) : John a fait un peu de route (15 % à vol d'oiseau) et personne ne l'a vu : le groupe qui roule le plus proche, plutôt d'en face, vient vers lui par la route. Il doit quand même le voir pour le poursuivre. Banc (`tournee entier 150 humain`, variable `RABAT`) : poursuivi 90 % au lieu de 75 ; arrêté 32 % avec une arme (avant 10), 15 % sans arme (avant 5).

## Les Hill ripostent (codé après le 15e essai ; au barrage, il ne sert plus)

15e essai : « c'est beaucoup trop facile », « il n'y avait pas vraiment de confrontation ». Son journal : aucune balle des Hill. Seulement quand John a une arme.

- **En roulant** (`TirPassager`) : leur passager descend sa vitre, se penche dehors, tire 2 à 4 balles, rentre 1,4 à 2,4 s, recommence. La même pose que John, en miroir : il couvre sa droite et l'arrière, jusqu'à 32 m. **À leur gauche, on ne risque rien ; la remorque arrête les balles.** Passager tué : plus de tirs ; conducteur tué : en panne.
- **Au barrage** (`GuetHill.Attendre`) : dès que John est à moins de 48 m, ou qu'il tire, ils s'abritent et tirent 0,8 s après, même s'il roule. Avant, ils attendaient qu'il s'arrête, et remontaient dès qu'il roulait. Ils remontent s'il s'éloigne (14 m de plus que son point le plus proche) ou s'il reste à plus de 50 m pendant 5 s.
- **Penché à sa fenêtre, John n'est plus protégé** par la cabine (`LivraisonProtegee.Adresse`).
- Corrigé : une balle juste vers John touchait John à travers sa remorque.

**Mesuré** (l'adresse de John est supposée). `FusilladeHill`, `banc.exe arrivee 300`, K.O. seul / avec un homme de main :

| John au barrage | seul | avec un homme |
|---|---|---|
| s'arrête à 35 m, tire à sa fenêtre | 59 % | 22 % |
| s'arrête à 15 m, tire à sa fenêtre | 52 % | 16 % |
| s'arrête à 20 m, descend, à l'abri | 65 % | 24 % |
| fonce à 60 sans s'arrêter | 0 % (7 de vie en moins) | 0 % |

`PoursuiteHill`, `banc.exe tournee entier 100 humain arme` : environ 2 balles reçues par poursuite (50 de vie), 11 % de K.O. par ces balles seules. La conduite des Hill n'a pas changé.

## Un homme de main (`HommeDeJohn`, **VALIDÉ au 17e** : « incroyable, t'as géré »)

« qu'on attaque avec les hommes de main avec nous et qui nous aident », « qu'on ressente la différence ». Ranch > Essais > « TOUT LANCER : la livraison avec un homme de main ». Un seul, armé, à la place passager.

**Avec lui, c'est plus dur** (17e essai : « ajouter de la difficulté, peut-être l'IA un peu plus nerveuse », « un peu plus nombreux », « il faudra jauger » ; **à essayer**). `ReglagesLivraison.nerveux`, mis à chaque départ ; seul, rien ne change :
- quatre groupes au lieu de trois, dont trois qui roulent (huit pick-up au lieu de six) ;
- vu depuis 12 s (« Combien de Hill »), un autre groupe vient aussi : deux groupes à la fois au plus, et un groupe semé n'est pas rappelé (`LivraisonProtegee.VenirALui`) ;
- ils réagissent plus vite, devinent mieux de quel côté John part, donnent un coup d'épaule de plus, tirent plus souvent (rafales, et trois à la fois à pied au lieu de deux).

Banc (`NERVEUX=1 VAGUE=20 banc.exe tournee entier 120 humain arme`, sans compter l'aide de l'homme de main, que le banc ne simule pas) : arrêté 43 % au lieu de 31 ; poursuivi 96 % au lieu de 90 ; K.O. par les balles du passager 17 % des poursuites au lieu de 8. Trop ou pas assez : les nombres à côté de `nerveux`.

**La voiture qui « faisait que des tonneaux »** (17e essai), cause trouvée dans le journal (« Pick-up des Hill touché au corps : vie 100 → 60 ») : une balle dans la caisse trouvait l'homme assis dedans, et `CombattantPnj.De` prenait la voiture entière pour un PNJ ; blessée, elle « s'enfuyait en courant » et se tournait comme un homme. Pouvait arriver aussi au pick-up de John, son homme à bord. Corrigé dans `CombattantPnj.LuiMeme` (un véhicule, ou celui qui est assis dedans, n'est pas lui) ; pas revu en jeu.

- **Il fait comme John, sans ordre.** John conduit : il tire par sa fenêtre à droite, là où John ne peut pas. John descend : il descend, s'abrite derrière le pick-up ou la remorque, et tire. John remonte : il court à sa portière et remonte.
- John part sans lui : il court derrière, puis il reste là au-delà de 60 m.
- Il ne tire que sur des Hill qui ont vu John. Les Hill se partagent entre John et lui ; il peut mourir, jusqu'à la prochaine livraison.
- **Sa mort n'est plus un tirage au sort** (18e essai : « c'est un peu du hasard, non ? » ; au journal, tué 2 s après la rencontre, d'une balle dans la tête ; **à essayer**). Il encaisse comme John : quatre balles, jamais la tête (`ArmePnj`). Sa vie remonte quand on ne lui tire plus dessus depuis 8 s, comme celle de John : le mettre à l'abri le sauve.
- **Touché, ça se voit** (« on doit avoir un feedback quand il est touché ») : `EcranHomme`, à gauche de la remorque, son buste et sa vie ; caché tant qu'il va bien. Dans le pick-up, il rentre, se plie en deux et ne tire plus pendant 3,5 s ; blessé, il reste un peu voûté.
- John ne traverse plus son corps (19e retour) : avant, c'était fait exprès pour qu'il ne le gêne pas. Pour voir ses blessures sans attendre les Hill : fenêtre « La livraison à protéger, en direct », « MON HOMME PREND UNE BALLE », « MON HOMME MEURT ».
- **Jamais planté sous les balles** (19e essai : « on le tirait dessus, il était bloqué ou il bougeait pas » ; **à essayer**). Un Hill le voit à moins de 25 m : il tire d'où il est, ou file se cacher de tous si un abri est à moins de 6 m (`TireurHill.Riposter`, `Abrite`) ; touché, il se retourne contre le tireur ; caché sans pouvoir viser personne, il change d'abri ; aucun abri, il change de place entre deux rafales. Banc (`FusilladeHill`, `banc.exe allie 400`, quatre Hill tout près) : planté 4 % du temps où un Hill le voit au lieu de 30, au pire 0,2 s de suite au lieu de 3 (8,5 s quand John se cache) ; 17 balles par minute au lieu de 9. Les Hill n'ont pas changé.
- **Blessé gravement** (19e essai ; arme qui tombe et vie bloquée **VALIDÉES** : « franchement, c'est nickel ») : à 30 de vie ou moins (la troisième balle), son arme tombe pour de vrai (`ArmeTombee` ; dans le pick-up, entre les deux sièges, où elle reste jusqu'à la livraison suivante : `PassagerVehicule.Bac`), il ne tire plus de toute la livraison, les deux mains sur le ventre (`TenirLeVentre`), il respire fort et regarde devant lui.
- **Bien assis à côté de John** (« il est dans le fauteuil », puis « c'est beaucoup mieux comme ça ») ; les Hill aussi, **à essayer** : dos contre le dossier, pieds au plancher, mains sur les cuisses (`Vehicules.md`, « Un PNJ passager »).
- **Le sang se voit du volant** (« on ne voit rien ») : à chaque balle, une secousse, une giclée rouge (`EffetCoup.Sang`) et une étape de `TacheDeSang`, du côté gauche : le bras, puis la poitrine, puis ventre, cuisse, tempe et mains. Réglé sur des rendus Blender pris à la place des yeux de John ; l'os « Chest » de ce squelette est au nombril, ne pas s'en servir comme poitrine. Blessé gravement : Dans le pick-up il y reste, même si John descend ; à pied il se cache, moins vite, et remonte avec John. Sa vie ne remonte plus du tout (« c'est pas ouf que sa vie, elle se régénère au bout de 3 balles ») : la balle suivante le tue. Les Hill visent plutôt John (`LivraisonProtegee.Delaisse`), sans l'oublier. Bouton « MON HOMME EST GRAVEMENT BLESSÉ ».
- Pas gardé : aller le chercher blessé hors du pick-up (idée de Claude) : Benjamin reste au volant, « j'ai jamais eu l'occasion de sortir de la voiture ».
- Ni les balles de John ni son pick-up ne lui font du mal (`HommeDeMain.AvecJohn`).
- Toujours le même visage (`ApparencePnj.Habiller`), mais des habits du même catalogue que les Hill : le reconnaître peut être un problème.
- **Pas décidé** : combien, ce qu'ils coûtent, comment on les choisit. Dans une autre voiture : « Une escorte », juste en dessous.

**Pas vu dans Unity** : la pose du passager est dessinée dans Blender avec les vrais modèles ; le reste est compilé et calculé au banc.

## Combien de Hill, selon ses hommes (2026-12-27, **VALIDÉ** : « yes c'est nickel »)

Après l'essai de l'escorte : « beaucoup moins d'ennemis » ; seul « un peu plus facile », avec des hommes « vraiment plus dur ». Au journal : 0 groupe, puis 1. Cause : celui qui venait roulait vers l'endroit où John était, à 58 km/h ; John roule à 70, il ne le rattrapait jamais. Le banc ne le voyait pas : son John s'arrête regarder aux carrefours.

- `CarteLivraison.Couper` : le premier carrefour de la route de John où ils sont avant lui, puis droit vers lui, de face. À 76 km/h quand ils viennent, loin de ses yeux ; le deuxième pick-up ne se laisse plus distancer. Ils doivent toujours le voir pour le poursuivre.
- `ReglagesLivraison.niveau` : 0, seul (comme avant) ; 1, un homme de main ou une voiture (un autre groupe 12 s après la première rencontre, deux à la fois) ; 2, deux voitures (les quatre groupes roulent, un autre 6 s après, trois à la fois).

Banc (`JOHN=direct SURVIT=1 NERVEUX=0|1|2 ESCORTE=0|1|2 banc.exe tournee entier 200 humain arme` : John fonce ; arrêté, il gagne en 20 s et repart) :

| John | groupes après lui | un seul groupe, ou aucun | combats à l'arrêt |
|---|---|---|---|
| seul, avec une arme | 1,9 | 34 % | 0,5 |
| avec un homme de main | 2,9 | 6 % | 0,9 |
| une voiture d'escorte | 2,9 | 7 % | 0,9 |
| deux voitures | 3,5 | 3 % | 1,4 |

Trop ou pas assez : `AutreGroupe`, `GroupesEnsemble`, `QuiRoulent`.

## Une escorte (`VoitureDEscorte`, 2026-12-27, **VALIDÉE** : « c'est pas mal », puis « yes c'est nickel »)

« un homme de main qui est en voiture […] genre qui nous suit, tout qui nous protège […] ou alors devant, je sais pas trop […] je sais pas combien on pourra se faire escorter […] donc, faut qu'on teste. » Une ou deux voitures, derrière ; John est seul dans son pick-up, armé. Devant : pas codé. Choix retenu : `LivraisonProtegee.EscorteVoulue`.

- **Elle suit** la remorque à 9 m (la deuxième 8 m plus loin), par les traces de John. Même conducteur que les Hill (`PiloteTraqueHill.Escorter`), à la même vitesse maximale. Le passager tire à droite (`TirPassager`).
- **Elle percute** : un Hill à moins de 40 m de John, d'abord celui qui lui barre la route (`Repartir`, un Hill par voiture) ; choc au-dessus de 9 km/h, il cale (`Carambolages.LEscorte`). Puis 4 s de repos derrière John.
- **John arrêté, des Hill autour** : les deux descendent et se battent. Il repart, ou plus personne : ils remontent et le rattrapent.
- Conducteur mort au volant : la voiture est perdue pour cette livraison, l'autre descend. Mort à pied : l'autre prend le volant.
- John la pousse sans rien sentir. Peinte en bleu à l'exécution : tous les pick-up du jeu sont du même vert.
- Les Hill sont les mêmes qu'avec un homme de main (`nerveux`, huit pick-up).
- Pas pour eux : la blessure grave, la vie à l'écran. Morts à la quatrième balle.

Banc (`NERVEUX=1 VAGUE=20 ESCORTE=0|1|2 banc.exe tournee entier 300 humain arme`), sans leurs tirs ni leurs hommes à pied, qu'il ne simule pas :

| Voitures | John arrêté | balles reçues par poursuite | K.O. par ces balles | Hill percutés par livraison |
|---|---|---|---|---|
| 0 | 39 % | 2,4 | 15 % | |
| 1 | 39 % | 2,0 | 9 % | 2,2 |
| 2 | 38 % | 1,7 | 10 % | 2,7 |

Donc : par ses seuls chocs, elle fait prendre moins de balles à John, elle ne l'empêche pas d'être arrêté. À la traîne 13 % du temps (plus de 30 m derrière sa place). Essayé et retiré : reculer pour contourner la remorque quand John est bloqué (aucun gain, elle perd du terrain).

## Tirer par la fenêtre (`TirParLaVitre`, **validé au 15e essai** : « vraiment sympa », « vraiment agréable à jouer »)

Benjamin : « il faudrait que l'arme il sorte la main à la fenêtre comme ça et il tire là où on vise », « il peut pas tirer à l'intérieur de la voiture », « quali de ouf ». Marche dans tout le jeu, avec le `PickUp4x4` et un pistolet dans l'inventaire (`Armes.md`, « Par la fenêtre du pick-up »).

- **Au barrage** : il tire de son siège, sans descendre. **En poursuite** : les Hill assis se touchent à travers leurs vitres. Tête : mort d'une balle ; corps : deux balles.
- **Leur conducteur mort** (`GuetHill`, étape `EnPanne`) : plus personne n'appuie sur les gaz, leur pick-up dévie, ralentit et s'arrête (5 à 6 s depuis 100 km/h). Il en est débarrassé. Le passager descend, et tire si John est à moins de 45 m. Personne ne reprend le volant.
- **Passager mort** : ils continuent la poursuite, avec un homme de moins.
- Journal : chaque tir de John, avec sa vitesse et ce que la balle a touché.
- Ne change rien à la livraison sans arme.

## REFUSÉ et éteint : le barrage (`PlacementBarrage`, `GuetHill.Barrer`, codé après le 13e essai ; joué au 14e : la rencontre a lieu, mais « il subit », « il peut juste s'en aller »)

13e essai : « j'ai eu aucune interaction », « ça va pas du tout ». Tomber sur les Hill dépendait du hasard. Proposé par Claude : une rencontre sûre à chaque livraison. Benjamin : « pourquoi pas essayer », avec sa règle : « on va pas mettre le blocage juste à côté de l'abattoir, parce qu'il n'y a pas de course-poursuite », « il faut pas mettre ça non plus devant la maison », « il faut quand même une logique ».

- **Une fois par livraison**, deux pick-up nez à nez en travers de la route, entre les haies, quatre hommes derrière. Avec ou sans arme. Remplace les Hill postés et ceux qui roulent (`barrage`, à décocher pour les revoir).
- **Au milieu du trajet** : à la 3e ou à la 4e route après le ranch, au sort, avant ou après le trou de la haie. Il reste toujours au moins 300 m jusqu'à l'abattoir, pour la poursuite.
- **Sur la route qu'il prend** : décidé deux carrefours avant ; chaque route qui avance vers l'abattoir est barrée (trois au plus). Il fait un détour : on recommence devant lui. Jamais posé sous ses yeux.
- **Il s'arrête, pousse ou fonce dedans** : ils sont sur lui. Sans arme, à sa portière puis aux poings ; avec une arme, ils s'abritent et tirent. Leurs pick-up ont le frein à main (`poidsBlocage`) : foncer arrête net.
- **Il fait demi-tour, il passe, ou il attend plus de 8 s** : ils embarquent et le poursuivent. Passer par le champ ne suffit pas, ils l'entendent à 40 m.

Mesuré (`banc.exe barrage`) : 3 000 livraisons par des chemins au hasard, il tombe dessus 100 fois sur 100, après 390 à 630 m sur 1 000, sur 10 routes différentes. Foncer dedans : jamais traversé d'un coup ; pousser jusqu'à passer prend 5 à 9 s, et un homme peut être à la portière avant. **Pas mesuré** : les hommes, la portière et les tirs autour du barrage dans Unity, la sensation.

**Ce qu'on perd** : éviter les Hill en choisissant bien sa route (sa demande de départ). Accepté pour essayer.

## Ceux qui roulent (de nouveau en service depuis le 16e essai ; `TourneeHill`, codé après le 9e essai ; joué au 10e : « c'était trop facile » ; au 11e : « plutôt pas mal »)

9e essai : « c'est trop facile pour livrer », « je peux prendre une route là où il y a personne, je vérifie qu'il y a personne et voilà ». Les Hill ne bougeaient pas : une route vide le restait. Proposé par Claude, Benjamin : « on peut essayer ».

- **Deux groupes sur trois roulent** (`groupesQuiRoulent`), assis dans leur pick-up, à 45 km/h (`vitesseTournee`), à droite, de carrefour en carrefour, sans demi-tour. Le troisième attend, caché, embusqué si possible. À 0 : personne ne bouge.
- **Plutôt sur son chemin** (`surTonChemin` 1) : ils tirent leur route au hasard, mais surtout parmi les carrefours entre John et l'abattoir. Ils savent donc à peu près par où il passe ; ils doivent quand même le voir pour le poursuivre. À 0 : au hasard partout, comme au 10e essai. Deux groupes ne vont jamais au même carrefour, ni dans les cours ; pas à la sortie du ranch les 15 premières secondes.
- **Ils voient devant eux** (70° de chaque côté, 60 m), presque rien derrière (14 m) : caché, on les laisse passer et on file dans leur dos.
- **Ils le voient** : poursuite tout de suite, ils sont déjà au volant. Ils le perdent (12 s) : ils reprennent leur tournée de là où ils sont, pas de retour au poste.
- **Avec une arme** : le deuxième pick-up suit le premier à 13 m, sur ses traces ; perdu, il le rejoint par la route.
- La règle « toujours un bon trajet libre » (plus bas) ne vaut plus que pour les places de départ.

Mesuré (`banc.exe tournee`, vrai placement, vraie tournée, vraie conduite ; John simulé ; 200 livraisons par cas, jusqu'à ce qu'on le voie ou qu'il arrive). « Prudent » : il s'arrête presque à chaque carrefour, évite les routes où il voit quelqu'un, fait demi-tour.

**Cette mesure ne disait pas l'essentiel** : être repéré n'est pas être arrêté. Du ranch à l'abattoir (`banc.exe tournee entier`, 100 à 120 livraisons, une arme, un joueur aux réflexes ordinaires) : poursuivi 83 %, **arrêté 10 %**. Dix réglages essayés (plus de groupes, plus rapides, plus malins, qui voient plus loin, routes deux fois plus longues) : jamais plus de 18 %. Fuir ne coûte rien, et le trajet dure moins d'une minute. Ce n'est pas un réglage à trouver, c'est une règle qui manque. Un barrage à deux pick-up côte à côte : essayé au banc, 10 %, retiré.

| Groupes qui roulent | repéré, au hasard | repéré, prudent |
|---|---|---|
| 0 (avant) | 92 % | 50 % |
| 1 | 90 % | 66 % |
| **2** | 90 % | **77 %** |
| 3 | 86 % | 89 % |

Le prudent les voit en général 5 s avant qu'ils le reconnaissent ; moins d'une seconde dans 19 % des cas. Rondes de 3 minutes sans John : 43 km/h de moyenne, jamais hors de la route, aucun arrêt de plus de 4 s. Pas au banc : les vraies collisions entre pick-up, les hommes assis, la sensation.

## Essayé et retiré : le pick-up qui s'abîme (11e essai)

Après le 10e essai (« c'était trop facile »), chaque choc faisait perdre de la vitesse à son pick-up, avec une jauge à côté de celle de la remorque. Au 11e : « c'est plutôt pas mal », mais « j'ai l'impression que tu as changé la vitesse aussi, je t'ai pas demandé ça », « je suis pas trop fan que tu mettes une jauge du véhicule, je voudrais garder quand même la remorque ». **Tout est retiré** : son pick-up garde toujours sa vitesse, une seule jauge, la remorque. Ne pas le reproposer. La carte agrandie reste.

Ce 11e essai s'est joué avec deux groupes qui roulent à 45 km/h (`surTonChemin` 1), pas les trois à 55 km/h annoncés : Unity avait gardé en mémoire les valeurs d'une compilation intermédiaire. Ces valeurs-là, jugées « pas mal », sont maintenant celles du code.

Mesuré (`banc.exe tournee entier`, 150 livraisons, joueur aux réflexes ordinaires, à 8 points près) :

| | croise un groupe | poursuivi | **arrêté** | livre en |
|---|---|---|---|---|
| 10e essai, une arme (carte 100 m) | | 83 % | **10 %** | 51 s |
| 11e essai, une arme (pick-up qui s'abîme) | 90 % | 75 % | **20 %** | 72 s |
| 12e essai, une arme | 90 % | 75 % | **10 %** | 72 s |
| 12e essai, sans arme (un pick-up par groupe) | 90 % | 75 % | **0 %** | 75 s |
| maintenant, sans arme (deux pick-up) | 90 % | 75 % | **5 %** | 72 s |

12e essai : « sans arme, c'est beaucoup plus facile, faudrait peut-être ajuster pour que ça soit un peu plus dur quand même ». Journal : un seul groupe l'a vu, 29 s de poursuite sans le rattraper. **Sans arme aussi, deux pick-up par groupe** (`pickUpSansArme`) : un devant, un derrière, comme avec une arme. Seul, un pick-up n'arrête personne, même avec un moteur plus fort (1 %). À deux, l'écart avec l'arme se referme ; le reste (moteur 1,5 ou trois groupes à 55 km/h : 10 %) est gardé pour plus tard, une chose à la fois. **À essayer.**

**Sa question** : « si on est sans arme et que les Hill ont des armes, ça pose problème ». La règle en place : ils ont ce qu'il a. Sans arme, ils n'en ont pas, on se bat aux poings ; jamais des armes contre ses poings.

## Où ils se postent (`PlacementHill`)

Refait deux fois le 2026-12-27. Benjamin : « à chaque livraison, que ça change », « tu as mis 2 clans sur la même route, donc ça va pas », « que ça soit quand même réfléchi » ; puis, au 5e essai : « j'ai l'impression que c'est toujours les mêmes et que ça n'a pas de sens ». Les carrefours changeaient (3 et 13, puis 7 et 14), pas ce qu'il vivait : une seule place par carrefour, toujours le même angle et le même sens ; 13 et 14 sont voisins, juste avant l'abattoir ; l'autre groupe était dans un coin où l'on ne passe pas.

- **58 places** au lieu de 11 : trois angles à chaque carrefour (la poubelle est dans le quatrième), ou **embusqués** au milieu d'une route, dans le trou de la haie, le nez dehors.
- **Ça change vraiment** : ni au même endroit que les dernières livraisons, ni juste à côté (125 m).
- **Personne pour rien** : chaque groupe garde à lui seul au moins un cinquième des bons trajets (au plus 35 % plus longs que le plus court : 12 sur cette carte).
- **Tout le long** : l'un plus près du ranch, l'autre plus loin.
- **Chacun sa route** : jamais deux groupes sur la même route droite, ni à moins de 130 m, et le moins possible sur un même trajet.
- **Jamais bloqué** : toujours au moins un bon trajet libre ; à trois groupes, deux ou trois sur 12 le plus souvent.
- **Ils apprennent** (idée de Claude, à valider) : la dernière route du joueur les attire. Reprendre toujours la même devient risqué.

Chaque placement possible reçoit une note, le sort choisit. La mémoire tient d'une partie à l'autre (`PlayerPrefs`, hors de la sauvegarde). Au journal : « placement » et « posté… ». Le plan, avec en gris les places de la fois d'avant : fenêtre « Livraison à protéger ».

Mesuré sur 3 000 livraisons avec le vrai code, hors du jeu, deux groupes, un joueur qui prend toujours la même route :

| | avant | maintenant |
|---|---|---|
| il tombe sur eux | 65 % | 90 % |
| dans le même coin que la fois d'avant | 58 % | 20 % |
| au début, au milieu, à la fin du trajet | 31, 58, 10 % | 44, 29, 26 % |
| groupes postés pour rien | 37 % | 0 % |

À trois groupes (1 500 livraisons par cas), il tombe sur eux : 79 % en passant toujours par le bord (0, 1, 2, 3, 7, 11, 15, sa route du 6e essai ; 68 % à deux groupes), 94 % par le milieu, 80 % au hasard. Sur deux groupes dans la même livraison : 10 à 34 %. Trajets libres : 1 à 4, jamais 0.

Mesurer ce que le joueur RENCONTRE, pas les places tirées : la première mesure comptait les carrefours différents et disait que tout allait bien.

## Les dégâts de la remorque (`DegatsRemorque`)

Refait le 2026-12-27 après le premier essai de Benjamin : « il faudrait que la remorque ait son propre pourcentage de dégâts, et pas chaque bête individuelle » ; « je roule normalement et elles prennent des dégâts » ; les cris, « c'est insupportable ».

- Un seul pourcentage, son état : **de 100 % (intacte) à 0**, il baisse. Benjamin, 2e essai : « mettre la remorque à 100 % et quand on prend des dégâts, on réduit, pour qu'on comprenne mieux ». **Les bêtes ne perdent jamais de santé** : une bête qui en perd crie et clignote (`Detresse`), c'était la cause des cris.
- **Les chocs, rien d'autre** (14e essai : « il faut que tu enlèves les dégâts quand on va sur l'herbe […] c'est pas ça qui compte, c'est les chocs qui va dans la remorque ») :
  - un choc de son pick-up (mur, haie, Hill) : 2 % par m/s perdu au-delà de 10 km/h (un mur à 50 km/h : 22 % ; le barrage à 70 : 29 %) ;
  - un coup des Hill dans la remorque : 5 % à 30 km/h, rien sous 10 km/h (ils ne le font plus exprès) ; un coup d'épaule dans la cabine ne lui coûte rien.
- N'abîment jamais : l'herbe, les champs, les virages, freiner. Codé puis retiré : ne pas les remettre.
- À quoi ils servent : **validé, pas encore codé** : l'abattoir dit que le client n'est pas trop satisfait des bêtes, et paie moins selon l'état du transport. Le calcul, et ce qui se passe à 0 % : à voir avec Benjamin.

## La confrontation (refaite après le 2e essai)

Ses mots : « ils ne peuvent pas me faire descendre de la voiture » ; « j'ai pas senti qu'ils pouvaient me percuter » ; « la voiture elle s'arrête, j'avais même pas vu, je comprenais pas trop » ; « que ça soit agréable quand on s'arrête ».

**Les collisions** (`ChocsDeBoites`, `Carambolages`, `PareChocs`) : pick-up de John, remorque et pick-up des Hill sont des boîtes. Un contact fait passer l'élan de l'un à l'autre selon le poids (John 1,8, un Hill 1,2, la remorque 2,4) : on est poussé, on glisse, on tourne, la caisse penche. Une haie ou un mur : de face, petit rebond ; en biais ou du coin, on glisse le long au lieu de se bloquer. `CabineSecouee` : la tête part avec le choc, et la vue vibre quand il pousse contre eux. `EclatsDeChoc` : étincelles et morceaux au point de contact.

**La poursuite, l'étau** (`PiloteTraqueHill`, refaite après le 4e essai : « il faudrait vraiment qu'ils réussissent à nous arrêter », « qu'il y a de la confrontation », « je t'ai jamais demandé qu'ils partent »).
- **Rattraper** : moteur poussé, 100 km/h contre 70 ; à sa hauteur en une dizaine de secondes.
- **Barrer** : un coup d'épaule à l'aile avant (visible du siège), il passe devant, freine, finit en travers.
- **Comme un vrai conducteur** (8e essai : « dès que je vais à droite, il me bloque direct à droite », « il est en arrêt […] il accélère direct », « on peut pas le dépasser ») : il voit le joueur avec 0,6 s de retard (`tempsReaction`) et devine parfois son côté (`chanceDeviner`) ; arrêté, il met un temps à repartir et prend sa vitesse peu à peu (`repriseHill`) ; en travers, il n'en bouge plus ; dépassé, il est surpris et lève le pied (`repitDepasse`), puis revient devant en 13 s environ.
- **Flanquer** : le deuxième groupe reste à la portière, de l'autre côté, et tape sans arrêt.
- **En face** : le joueur roule vers lui, il se met en travers.
- **Pas de renfort** : enlevé après le 6e essai. Le groupe qui l'avait vu appelait l'autre, à 206 m : « j'ai pas compris pourquoi je me suis fait repérer par une autre voiture », « elle était hyper loin ». C'était une idée de Claude, pas la sienne.
- **Se défendre** : leur rentrer dedans, à plus de 15 km/h de côté ou 30 de face : ils calent 2,5 s, fument, et on peut les pousser. C'est le volant du joueur qui dit qui a tapé.
- **Pousser** (6e essai : « quand je pousse la voiture, faudrait que je sente que je puisse quand même gérer », « je suis bloqué par la voiture et je peux plus rien faire ») : le nez contre leur pick-up, en accélérant, il cède toujours, jusqu'à 9 km/h (12 sans conducteur). Au milieu, il recule tout droit : ça ne sort pas de là. Vers un bout, il tourne et le passage s'ouvre. Ses pneus fument, la cabine vibre. Écarté du passage, il lui faut 2 s pour repartir (`repitEcarte`) : au banc, sans ça, il rebloquait John en une seconde. Avant, il freinait quatre fois plus fort que le moteur de John ne pousse.
- Jamais la remorque exprès (3e essai : « le clan, il fonce tout le temps dans sa remorque »).
- À pied : deux hommes au plus frappent en même temps (`hommesEnsemble`), les autres attendent autour.

Pourquoi les barrages étaient ratés : un calcul de freinage bloquait les Hill à 81 km/h, même route dégagée et moteur poussé ; ils devaient prendre 14 à 34 m d'avance, jamais atteints (58 s sans rien dans sa partie) ; et ils partaient après deux ratés, ce qu'il n'avait pas demandé.

**Les hommes et les voitures** (`HommesEtVoitures`, `CorpsFauche` ; 6e essai : « il faudrait que je puisse les écraser », « qu'il y ait un rigid body », « ils traversent les voitures, c'est pas du tout agréable »).
- **Renversés** : touché à plus de 10 km/h par le pick-up ou la remorque, un homme devient un corps physique (11 morceaux reliés, comme `ChuteCheval`), part avec le choc et reste à terre, K.O. ; à terre, on lui roule dessus. Pas de sang. Moins vite : il est poussé de côté. Quand on fonce sur lui, il saute de côté une fois sur trois (`chanceEsquive`).
- **Les deux à terre, à n'importe quel moment, même au poste** : le groupe est battu. Un seul : l'autre prend le volant.
- **Ils ne traversent plus rien** : remis hors des voitures à chaque image, ils en font le tour pour aller à la portière, à leur siège ou vers John.

**La portière** (`GuetHill`) : le premier arrivé s'ACCROCHE et suit le pick-up. La gauche est collée contre un des leurs : portière passager. Puis `SortiDeForce` : saisi, jeté, à terre, debout, 2,1 s.

**Mesuré au banc** (`Tools/Test/PoursuiteHill` : le vrai code de la poursuite, des chocs et de la poussée, hors d'Unity, 60 s par partie, un groupe, joueur à 70 km/h, 38 dans les virages). Sorti de son pick-up :

| Le joueur | 60 images/s (128 parties) | 30 images/s (96) |
|---|---|---|
| ne fait rien d'autre que rouler | 77 % | 74 % |
| esquive, et pousse quand il est bloqué | 14 % | 18 % |
| esquive avec des réflexes ordinaires (0,5 s, se trompe une fois sur quatre) | 4 % | 4 % |
| se frotte à eux | 22 % | 26 % |
| leur donne de vrais coups de volant | 15 % | 15 % |

Avant le 8e essai, esquiver : arrêté 38 % en 45 s. Il le dépasse maintenant 1,5 à 2 fois par minute. Le risque s'est inversé : trop facile (4e essai : « il faudrait vraiment qu'ils réussissent à nous arrêter »). Pour durcir : `chanceDeviner` d'abord, puis `repitDepasse`.

Bloqué par un pick-up en travers, moteur à fond, temps pour en sortir en visant un bout : 2 à 4 s ; tout droit au milieu : plus de 7 s, ou jamais. Les hommes mettent 2 à 3 s à descendre, venir et le sortir. Leur pick-up dans le même sens que lui, conducteur au volant : 2 à 8 s.

Les hommes autour des voitures (vrai code, 2 000 placements tirés au sort) : ils arrivent dans plus de 99 % des cas, 1,5 s en médiane. Pas au banc : la physique du corps renversé, l'ouverture de la portière, la bagarre, les haies exactes, la sensation.

## À l'écran (images, pas de texte)

- `EcranRemorque`, en bas à droite : une remorque dessinée, son pourcentage, une barre pleine qui se vide ; ce qu'elle vient de perdre reste un instant en rouge. Elle ne rougit que si le chiffre baisse (4e essai : « il y a le 100 % qui devient rouge un peu, mais ça ne descend pas ») ; un choc qui coûte la fait sursauter.
- `ReperePoursuite` : une flèche vers les Hill qui l'ont vu, blanche (ils le reconnaissent) puis rouge (poursuite). Un groupe qui n'a rien vu n'est jamais signalé.
- `BilanLivraison` : le message quand il a perdu et le voile noir.

## Qui fait quoi

| Script | Rôle |
|---|---|
| `LivraisonProtegee` | la mission : départ, rôles des Hill, victoire, défaite, journal, boutons d'essai |
| `CarteLivraison` | carrefours, routes, places des Hill, poubelles ; retient les dernières places et la dernière route |
| `PlacementHill` | le calcul pur : où les poster |
| `PlacementBarrage` | le calcul pur : quelle route barrer, et quand le décider |
| `TourneeHill` | le calcul pur : par où roule un groupe, ce qu'il voit |
| `GuetHill` | un groupe : guette, embarque, poursuit, affronte, rentre |
| `PiloteTraqueHill` | leur conduite : rattraper, barrer, flanquer, caler, suivre les traces, rentrer |
| `PisteDeFuite` | les traces du joueur |
| `DegatsRemorque`, `EcranRemorque` | le pourcentage de la remorque ; son image à l'écran |
| `ChocsDeBoites` | le calcul pur : deux boîtes se touchent, où, dans quel sens, quel élan passe |
| `Carambolages` | les contacts convoi ↔ Hill et Hill ↔ Hill ; pousser leur pick-up ; prévient les dégâts et la cabine |
| `PareChocs` | un véhicule qui encaisse : poussé, il glisse, tourne, penche ; haies et murs |
| `CabineSecouee`, `EclatsDeChoc` | le choc vu du siège ; étincelles, morceaux, fumée |
| `HommesEtVoitures` | les hommes face aux véhicules : dehors, autour, renversés, écrasés ; où s'abriter |
| `TirParLaVitre`, `PoseFenetre` (`Vehicules`), `CorpsJoueurVolant` | John tire de son siège : ce qu'il demande, où sont sa tête et l'arme, son corps |
| `TireurHill` | un homme armé à pied (Hill, ou homme de John) : à l'abri, sort, tire ; les Hill contournent |
| `TirPassager` | un homme armé à la place passager : il se penche par sa fenêtre et tire |
| `HommeDeJohn` | l'homme de main de John : il fait comme lui |
| `VoitureDEscorte` | une voiture de ses hommes : suit, percute, descend, remonte ; la peinture bleue |
| `EcranHomme` | sa vie à l'écran, quand il est touché |
| `CorpsFauche` | un homme renversé, ou tué d'une balle : ses os deviennent des corps physiques |
| `TenirLeVentre`, `TacheDeSang`, `ArmeTombee` (`Combat`) | la blessure grave : les mains, le sang, l'arme au sol |
| `SortiDeForce` | John arraché de son pick-up, par ses yeux |
| `ScenePoubelle`, `PoubelleHill` | la scène après le K.O., par ses yeux |
| `ReglagesLivraison` | tous les réglages (`Assets/Ranch/ReglagesLivraison.asset`, créé une fois, jamais écrasé) |

Éditeur : `SceneEssaiLivraison.cs` (la carte ; monter `VersionLivraison` quand elle change), `FenetreLivraison.cs`.

## Pièges

- Changer la poursuite : passer le banc AVANT de le lui faire essayer. Une simulation recopiée à la main disait 20 esquives arrêtées sur 24, le vrai code en arrêtait 2.
- Derrière lui et à plus de 7 m de côté, un Hill est encore dans l'autre rue : il suit ses traces. Sinon il coupe le carrefour et percute la remorque (41 km/h au banc).
- L'écran du K.O. (`EcranCombat`) met 1,2 s à s'effacer après `Vie.Remettre` : la scène de la poubelle attend sous le voile noir.
- Pendant la scène, aucun corps de John n'est montré ; le vrai est caché sous la poubelle.
- Portière jamais ouverte au 2e essai : l'homme devait rester à 0,7 m d'un point qui bouge avec le pick-up, le moindre mouvement remettait le temps à zéro. D'où l'accroche.
- Barrage raté au 2e essai : dès le contact, il se remettait à doubler et s'en allait. D'où l'état « il est devant » gardé (`barre`).
- `PareChocs` ignore les véhicules qui encaissent ET leur remorque accrochée (elle est leur enfant) : ces contacts sont à `Carambolages`.
- Le bouton d'essai fait apparaître un groupe derrière lui : alerter un groupe à 300 m ne donnait rien, il abandonnait en 7 s.
- Une partie commence avec le seau en main : il est rangé au départ et à la sortie du pick-up, sinon pas de poings.
- `Physics.IgnoreCollision` se perd quand un collider est désactivé : refait chaque fois qu'un homme descend.

- Les angles des articulations (`CorpsFauche`) suivent l'outil Ragdoll d'Unity : négatif, le genou se plie. Le corps n'a été vu tourner nulle part avant son essai.
- `VehiculeAMoteur.Gaz` dit s'il accélère : la poussée ne marche que gaz en main, jamais en roue libre.

## Ouvert

- L'équilibre du vol : 1 bête sur 2, 1 ou 2 sur 4, 2 ou 3 sur 8. « Qu'on se mette d'accord. »
- On ne voit pas les Hill embarquer les bêtes. Les rattraper : proposé, pas codé.
- Dans le vrai jeu : recommencer avec quelles bêtes ? Et le délai du contrat ?
- Pas de sauvegarde. Pas de sons nouveaux. Les hommes de main à soi : comment les gérer.

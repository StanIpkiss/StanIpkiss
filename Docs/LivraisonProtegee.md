# La livraison à protéger (validée le 2026-12-29, à retravailler plus tard)

Amener ses bêtes du ranch à l'abattoir. Deux dangers : les chocs (la remorque s'abîme) et les Hill postés aux carrefours. Demandes de Benjamin, avec ses mots : `Archives/EnCours_2026-12-28.md`, « L'essai à fabriquer ». Scripts : `Assets/Ranch/Scripts/Livraison/`.

**Écrit à neuf.** Rien de l'ancien vol (`VolDeBetes`, `VolsDesHill`) ni des patrouilles : « c'était des protos, je suis pas encore satisfait ». Ne pas s'en inspirer. Seules les briques de base servent : conduite, remorque, `HommeDeMain`, `CombattantPnj`, `Vie`.

**VALIDÉE le 2026-12-29** (« on peut valider cette mécanique. Après, il faudra la retravailler […] on a notre boucle »). Ses boutons d'essai sont supprimés, sauf la boucle complète et la fenêtre en direct.

**Essayer** : « TOUT LANCER : la boucle complète » (la petite scène simple, `Scenes/Essais/LivraisonProtegee.unity`, n'a plus de bouton). État, boutons et réglages : fenêtre « Livraison à protéger ». Journal : `Logs/Tests/livraison_protegee.txt`. La partie d'avant : `livraison_protegee_avant.txt`. Quinze essais de Benjamin le 2026-12-27 ; au 7e, la confrontation sans armes ni hommes de main : « c'est beaucoup plus sympa, j'aime bien ». La suite, en discussion (elle change selon ce qu'on a) : `Archives/EnCours_2026-12-28.md`, « Son idée ». Les dégâts de la remorque : « vraiment pas mal, c'est beaucoup mieux ». La scène de la poubelle : « c'est sympa », « pour le proto, c'est très bien ». La confrontation : « beaucoup mieux », mais « le joueur, il n'a pas de choix que de subir ». 4e essai : la poursuite en barrages **refusée** (« je roule, mais il se passe rien »). Refaite en étau, compilée, essayée au banc (`Tools/Test/PoursuiteHill`). 5e essai : « un peu mieux, mais c'est pas encore ça », « c'est sympa », « je sais pas trop quoi changer ». Les places des Hill, refaites après ce 5e essai : **pas encore jouées**.

**Reprise dans l'essai « Le ranch qui grandit »** (2026-12-29, `RanchQuiGrandit.md`) : John commence chez lui (`placeJohn`), et la toute première livraison se fait sans les Hill (`premiereTranquille`). Décochés, rien ne change ici.

## Ce que le joueur vit

1. Au volant, 4 bêtes dans la remorque (3 vaches, 1 taureau). 16 carrefours à 150 m environ les uns des autres (100 m jusqu'au 10e essai), 4 routes en moins, des haies qui cachent la route voisine. On peut couper par les champs (trou dans les haies).
2. Au milieu du trajet, un barrage (« Le barrage »). Barrage décoché : trois groupes des Hill (deux pick-up, quatre hommes, avec ou sans arme depuis le 12e essai ; deux groupes jusqu'au 6e essai : il livrait sans croiser personne), postés ailleurs à chaque livraison, à un angle ou embusqués au milieu d'une route (« Où ils se postent »).
3. En vue (60 m), ils le reconnaissent en 0,4 à 1,6 s, courent à leur pick-up et le rattrapent. Un groupe ne chasse que s'il l'a vu LUI-MÊME. Coup d'épaule dans la cabine, puis il passe devant et freine ; si un deuxième groupe l'a vu aussi, il reste à sa portière et tape (« La poursuite »).
4. Arrêté : ils descendent, l'un ouvre sa portière et le sort de force (vu par ses yeux), puis ils se battent aux poings ; le deuxième attend 3,5 s. Tant qu'on lui tient la portière (1,2 s), repartir à plus de 14 km/h fait lâcher l'homme.
5. Leur échapper : pousser leur pick-up en visant un bout, un coup de volant dans leur portière (ils calent), renverser les hommes, ou 12 s hors de leur vue (ils suivent ses traces en attendant). Ils n'abandonnent jamais d'eux-mêmes ; ils s'arrêtent à 18 m de l'abattoir (gagné à 16).
6. À l'abattoir : gagné, plus rien ne lui arrive. L'objectif se coche, pas de message, il continue à jouer (12e essai : « j'aimerais pas que tu me mettes le menu »).
7. K.O. : par ses yeux, sans pouvoir bouger, ils le portent et le jettent dans la poubelle du carrefour le plus proche (clic ou Espace : passer), puis un message dit combien de bêtes ils ont prises. « Recommencer » : tout repart du ranch, chargement complet.

## La boucle complète (`LivraisonBoucle`, 2026-12-28, **jouée : « c'est nickel »**)

Benjamin : « j'ai un pâturage, je peux négocier avec un commerçant, ensuite je dois aller déposer les bêtes à l'abattoir ».

**Essayer** : Ranch > Essais > « TOUT LANCER : la boucle complète (pâturage, Sam, abattoir) ». Scène générée à part, `Scenes/Essais/BoucleLivraison.unity` (`Editor/Outils/SceneEssaiBoucle.cs`, `VersionBoucle`) : l'essai rapide de la livraison reste intact. Même journal, avec une ligne « ÉTAPE » à chaque étape (l'heure, l'argent).

1. À pied devant son pâturage (8 places, 8 bêtes dont 2 veaux et 1 trop légère), une arme, un homme de main, 1 500 $, 10 h. Le pick-up et la remorque de 4 places sont devant la barrière.
2. Il va en ville négocier avec Sam (« Il te teste », sans premier service à rendre). Remorque vide : aucun Hill.
3. Il revient, charge ses bêtes au lasso. Au volant avec au moins une bête, la livraison commence : les Hill se placent.
4. À 42 m du ranch (`rayonRanch`), ils ne lui font rien et il peut encore charger. Plus loin, la remorque est fermée jusqu'à la ville.
5. En ville : gagné. Les Hill font demi-tour et s'en vont. Il décharge au quai de l'abattoir, puis Sam le paye.
6. Revenu au ranch, tout recommence ; ses hommes descendent et reprennent leurs tâches. Un salarié tué est perdu pour de bon.

- **K.O. = la livraison est finie** (décidé le 2026-12-29 : « on ne peut pas la recommencer. Il faudrait qu'on renégocie avec le commerçant » ; il était reparti avec 3 bêtes sur 4 sans comprendre).
  - Les bêtes prises sont perdues, jamais toutes ; les autres reviennent au pâturage, la remorque est vide.
  - La vente est annulée (`NegociationCommercant.PerdueEnRoute`), dit sur l'écran « Livraison perdue », puis objectif « Renégocier avec Sam Miller » (sauvé).
  - **La fidélité ne bouge pas** (2026-12-29 : « si on meurt, la fidélité, elle bouge pas […] la perte de bêtes, elle est déjà suffisante »).
  - Sous contrat, le contrat continue, cette livraison est manquée ; une mise en jeu reste au commerçant (choix de Claude).
- **Les Hill s'en vont** (premier essai : « ils restent et ne bougent plus » ; confirmé au journal du 28/12), aussi dans la livraison simple. `GuetHill.Renoncer` : 0,5 à 3 s, demi-tour, et ils roulent vers le carrefour le plus loin de lui (`CarteLivraison.AuLoin`) ; à pied, ils remontent d'abord ; sans conducteur, le survivant part à pied. `RetirerLesHillPasVus` les enlève à 40 m au moins, hors de sa vue (au volant, dans son dos, 120 m : les rétroviseurs). Un pick-up sans personne pour conduire reste là jusque-là. Banc : `banc.exe tournee partir 150`, 598 pick-up sur 600 à plus de 120 m en une minute, médiane 14 s.
- Piège : un groupe figé ne met plus à jour `GuetHill.Distance` ; mesurer soi-même la distance avant de le retirer.
- **L'homme de main reste assis** au ranch (`ResteAssis`), pour ne pas gêner. En ville, il descend maintenant (ci-dessous).
- **Ses hommes le protègent à pied** (demandé le 2026-12-29 : « faut vraiment que le joueur, il sente […] ils le sécurisent », « rester autour, comme des agents de sécurité, comme une escorte » ; `GardeDuCorps`).
  - Hors de chez lui, il descend : ils descendent tous, celui à côté de lui et ceux des voitures (garées à moins de 70 m). Il remonte : eux aussi.
  - **REFUSÉ au 1er essai** : des places qui tournent avec lui (« ils courent dans tous les sens, je croyais que c'était un bug »).
  - Refait, validé le 2026-12-29 (« c'est mieux […] on va rester sur ça ») : chacun garde le même côté de lui ; ils avancent ensemble, à son allure, et s'arrêtent ensemble, dos à lui.
  - Il fait quelques pas ou se retourne : personne ne bouge. Pas la place : à la file derrière lui.
  - Choix de Claude : personne droit devant lui, ni derrière la remorque ; il entre quelque part, ils attendent dehors, hors du passage de la porte.
  - Des Hill arrivent : ils se battent comme avant, puis reprennent la garde.
- **Repris tels quels** : `ConstruirePaturageFumier`, la boutique de Sam, `ConstruireAbattoir` (le supermarché y est devenu facultatif). Construits autour de zéro, puis décalés (`ConstruireAilleurs`). En plus : sa maison, pour dormir (la boutique ferme le soir).
- **Ses hommes en voiture** : « Composer sa livraison », juste en dessous.
- **Pas là** : le supermarché, la livraison des Hill chez Sam, la sauvegarde [F5].
- L'arme est dans son sac : à pied, il la choisit lui-même s'il tenait le lasso en montant.
- **Sauter une étape** (fenêtre « Livraison à protéger ») : « J'AI DÉJÀ LA COMMANDE (4 bêtes) », « MES BÊTES DANS LA REMORQUE », « ALLER JUSTE AVANT L'ABATTOIR ». « RECOMMENCER AU RANCH », avec ou sans arme.

### Composer sa livraison (2026-12-28, **joué, « c’est beaucoup mieux »**)

Benjamin : « avant qu'il livre, il peut gérer sa livraison comme il veut. Par exemple, mettre une voiture devant, une voiture derrière, ou alors qu'une voiture devant » ; « il faudra des voitures » ; « ce qu'on peut faire, c'est déjà gérer ces hommes ».

- **Pour l'essai** : trois boutons oui / non dans la fenêtre « Livraison à protéger » : une voiture devant, un homme à côté de lui, une voiture derrière (`LivraisonProtegee.Composer`). Au ranch, tout de suite ; pendant une livraison, pour la prochaine. Retenu d'un lancement à l'autre.
- **Dans le jeu : sur le PC du ranch**, section suivante. Pas décidé : d'où viennent les voitures, ce qu'elles coûtent.
- **Au ranch**, elles attendent garées au bord de la route, à la sortie (`CarteLivraison.PlaceDAttente`). Celle de devant part dès qu'il roule vers la sortie, celle de derrière quand sa remorque est passée.
- **Celle de derrière restait en arrière** (2026-12-28, « il y a une confrontation […] elle est toujours bloquée à l'arrière » ; à voir en jeu). Simulé : le Hill percuté calait contre son capot, elle restait derrière lui à 2 km/h, à 100 m de John en 5 s. Corrigé (`PiloteTraqueHill`) : il ne l'arrête plus (`VientDePercuter`), en retard elle a le moteur de celle de devant (`Presse`), et quand John roule elle ne se retourne pas contre un Hill derrière elle. Banc (`tournee entier`, quatre réglages), à plus de 30 m de sa place : 9 à 17 % du temps avant, 3 à 7 % après ; elle revient en 5 à 6 s.
- **Au retour, elle ne faisait pas le trajet** : en repartant de chez Sam, elle reprenait les traces de l'aller, vers l'abattoir ; à plus de 150 m, `EntretenirLEscorte` l'enlevait et en posait une neuve au ranch. Corrigé : en ville, ses traces s'effacent quand il s'arrête ; elle n'est plus remplacée tant qu'il n'est pas rentré. Banc : `SAM=1 banc.exe tournee retour`.
- **Perdue quand même** (`VoitureDEscorte.Rattraper`, choix de Claude) : à plus de 180 m, 4 s, sans un Hill à 70 m et sans qu'il la voie, elle reprend la route derrière lui, hors de sa vue. Jamais pendant un combat.
- **Ses hommes dépendent de lui** (« s'il s'éloigne trop de ses hommes de main, il y a plus de chances qu'il meure » ; à voir en jeu) : les Hill les touchent normalement (× 1 ; 0,7 était trop facile) à moins de 30 m de John, plus (× 1,8) à partir de 80 m (`LivraisonProtegee.Risque` ; `risqueACoteDeToi`, `risqueLoinDeToi`, `distancesHommes`). Les chiffres : choix de Claude. Au journal : « est tombé, à X m de John ».
- **En ville** (2026-12-28, « il faudrait qu'ils m'accompagnent à l'abattoir et pas qu'ils partent ») : elles restent avec lui (`VoitureDEscorte.Accompagner`). Elles le suivent dans la rue, se garent sur le bas-côté en face du quai pendant qu'il décharge, font demi-tour derrière lui et rentrent avec lui, celle de devant repassant devant. Au ranch (`SeRanger`), elles se remettent à leur place pour la prochaine ; une voiture à qui il manque un homme y est remplacée, gratuitement, dès qu'il ne la voit plus (`EntretenirLEscorte`). Se garer en face, rentrer avec lui et le remplacement gratuit : choix de Claude.
- **Le retour en désordre** (essai du 2026-12-29 : « la voiture arrière bloque celle de devant », « elle n'arrive pas du tout au ranch » ; corrigé, à voir en jeu) :
  - **Demandé : « que la voiture arrière laisse passer la voiture avant pour aller à son poste »** : elle serre à droite et ralentit (`PiloteTraqueHill.Ceder`).
  - En ville, celle de devant repart la première ; l'autre attend qu'elle soit passée, 5 s au plus.
  - Celle de devant freinait à 42 km/h aux carrefours, même tout droit (`dansLAxe`) ; à l'arrêt, elle se croyait coincée et reculait.
  - John rentré, une voiture en retard rentre seule par les routes (`RentrerSeule`) ; après 40 s, une neuve est remise à sa place sans qu'il la voie.
- Banc : `banc.exe tournee retour` (ajouter `log` pour chaque seconde), quatre trajets de retour : garées en face du quai, demi-tour en 4 à 6 s, devant John 78 à 86 % du retour, droites à leur place au ranch. Il ne simule ni les bâtiments ni l'arrivée exacte de John chez lui.

### Préparer sa livraison au PC (`PageLivraison`, 2026-12-28 ; 7e version, d'après la maquette **VALIDÉE en jeu** : « c'est beaucoup mieux comme ça »)

Benjamin : « une fois qu'il a mis les bêtes, il faut qu'il aille dans son PC » ; « l'idée, c'est qu'on puisse organiser la livraison, c'est-à-dire comment on gère nos hommes de main, c'est ça le plus important » ; « stylé, clair, compréhensible, pas avec des boutons partout ».

- **Où** : troisième onglet « Livraison » du PC, seulement dans la boucle complète (`PageLivraison.Disponible`). Des bêtes dans la remorque : le PC s'ouvre dessus.
- **REFUSÉ, ne pas y revenir** : la route vue de dessus ; le convoi de côté avec des sièges en bulles et une petite croix ; deux étapes « Véhicules » puis « Hommes », la remorque et les bêtes dans la vue (« ça, on s'en fiche ») ; des cases vides à deviner pour armer (« on comprend pas du tout comment on les arme », « il n'y a rien qui nous dit ») ; tout afficher en même temps ; un titre et des phrases d'explication (« le joueur, à force, il connaîtra le jeu ») ; « Donner une arme » en toutes lettres (« il faut que tu fasses des icônes, faire un plus ») ; à l'inverse, des « + » et des images sans aucun mot (« on comprend rien du tout »).
- **CE QU'IL VEUT, ses mots** : « d'abord, il faut choisir des véhicules » (devant ou derrière) ; « on rentre dans la voiture et on a les sièges […] on peut cliquer sur les sièges » ; « quand on choisit un conducteur, on peut choisir ses armes » ; « un truc très épuré, très simple, très intuitif ». Sa maquette : « j'aime beaucoup », mais « la voiture au centre, elle est un peu trop à gauche ».
- **1. Les voitures** : les trois pick-up dehors, devant le ranch, le vrai ; la sienne au milieu de l'image, les deux autres au même écart, tournées pareil (`SceneConvoi.Aligner`, calculé sur l'image). Clic sur celle de devant ou de derrière, ou sur le « + » d'une place vide : une barre en bas montre le garage en images (celle de l'autre place n'y est pas), « Retirer ». La coche verte valide : on entre dedans. La sienne ne se change pas : on entre tout de suite.
- **2. Les hommes** : la caméra glisse jusque devant le pare-brise. Vitre, boîte à gants, levier et tableau de bord sont cachés ; le volant reste, il dit où est le conducteur. Une bulle « quelqu'un + » sur chaque siège vide ; clic : tous ses hommes, en photo, les libres d'abord. Déjà assis : grisé, pas cliquable, sa voiture en petit sur la photo (« qu'on comprenne qu'on ne peut pas le prendre », 2026-12-29 ; à revoir en jeu).
- **3. Ses armes** : une bulle à côté de chaque tête montre ce qu'il porte ; une arme grisée et un « + », il n'a rien ; lui aussi a la sienne, et tient son pistolet. La barre des armes (« les armes, j'aime bien ») s'ouvre dès qu'il est assis, ou d'un clic sur lui ou sur sa bulle. Un clic, il l'a ; un autre, il la rend. « OK » : retour aux voitures. Au volant, seulement ce qui se tient d'une main (`EquipeLivraison.PeutPorter`) : les fusils ne sont pas proposés, et il laisse le sien s'il passe au volant. Personne ne change de siège tout seul pendant la préparation.
- **4. « C'est prêt »** (ou « Fermer », ou Échap) : une voiture sans conducteur, le PC demande s'il faut en ajouter un. Oui : on entre, le siège du conducteur est choisi. Non : elle reste au ranch, avec son passager.
- **1er essai en jeu** : « on avance, mais c'est pas ça » ; « j'ai aucun feedback de pouvoir cliquer », « aucune indication de est-ce que mon joueur il est armé », « quand on clique sur les véhicules, il faut des feedbacks ». Corrigé, **à revoir** : une plaque sous chaque voiture (qui est dedans) et chaque homme (ce qu'il porte), avec un bouton, vert s'il manque quelque chose (« Choisir une arme »), beige sinon (« Changer ») ; la sienne dit « Toi », « Armé » ou « Sans arme » et ne se clique pas. Souris dessus : la voiture grossit, l'homme se penche et regarde. Clic : la voiture rebondit, la caméra s'en approche ; une voiture choisie tombe sur ses roues.
- **2e essai en jeu** : « on comprend rien » ; les « + » de la plaque ne faisaient pas ce qu'ils montraient ; « il faut choisir entre soit on sélectionne le véhicule, soit on choisit les employés » ; « changer, ça veut dire quoi, changer ? ». Refait en deux écrans, **refusé** : le premier ne parle que des voitures (« Changer de voiture », « Choisir une voiture » ; la sienne ne se clique pas) ; « Choisir les hommes », en bas à droite, mène au deuxième, qui ne parle que des hommes (leurs visages, « Choisir les hommes », « Hommes et armes ») : un clic, on entre. Règle : chaque bouton dit en toutes lettres ce qu'il fait, et rien dans une plaque ne ressemble à un bouton sans en être un.
- **3e retour** : « quand on a sélectionné la voiture, il faut qu'il y ait un bouton et qu'on comprenne qu'on peut ajouter des personnes dans le véhicule. Et après, les armer. C'est tout. Je te demande pas plus compliqué. » Refait, **à revoir** : un seul écran, la voiture, puis « Ajouter des hommes », puis leurs armes.
- **4e retour** : « Ok, c'est mieux », « les armes, j'aime bien », mais « les phrases, je suis pas fan […] c'est pas intuitif, il faudrait plus de symboles » ; pas fan « du petit rectangle de son nom avec choisir une arme » ; « il me dit que je suis armé, on voit rien » ; « quand on survole un homme de main, j'aimerais que ça soit surligné ». Refait, **à revoir** : des bulles avec un symbole et un « + » à la place des plaques et des phrases ; contour lumineux sous la souris (une deuxième caméra ne dessine que lui, `Resources/Interface/Lisere.shader` en trace le bord), sur les voitures aussi : choix de Claude.
- **5e retour** : « c'est pas mal » ; le trait au survol « beaucoup trop épais », il le veut blanc, fin, discret ; un passager « va direct au siège conducteur, ça, j'ai pas envie » (choix de Claude, retiré) ; pas de fusil d'assaut au volant ; prévenir quand il manque un conducteur, « c'est le joueur qui décide ». Fait, **validé** : « c'est beaucoup mieux comme ça maintenant ». Compétences des hommes : proposées, **REFUSÉES** (« non, ne mets pas les compétences »). **Pour plus tard** : « quand il y aura plein de véhicules, faudra les catégoriser » (le choix du garage) ; rien à faire tant qu'il n'y a que quatre pick-up.
- **Dans Unity** : des copies sans scripts (`CopieVisuelle`), là seulement quand la page est ouverte ; ses vrais véhicules sont cachés pendant ce temps. Le tableau de bord est découpé dans une copie du maillage : le FBX du pick-up doit rester en « Read/Write » (`isReadable: 1`), sinon il cache les genoux. Les hommes sont assis par code (`PoseHomme`), réglés sous Blender : mains au volant ou sur les cuisses, arme longue en travers, Uzi ou pistolet canon en l'air ; ce qu'il ne tient pas est posé entre les sièges.
- **Refusés avant** : 4e version (tout à la fois), 5e (« + » et images sans mots), 6e (panneau à onglets : « on n'arrive pas à comprendre qu'on peut cliquer sur les voitures »), les « grands plus » « Ajouter un conducteur », cliquer seulement sur les hommes, cercles au sol, contours lumineux, hommes debout à côté des voitures.
- **Les armes** (`ArmoireLivraison`, fichier `Assets/Ranch/Resources/ArmoireLivraison.asset`) : les modèles du pack « Low Poly Weapons VOL.1 » : AK-74, M4, fusil à pompe, sniper, Uzi, pistolet, grenade, fumigène. **PROTO** : elles se voient et se retiennent, mais seul le pistolet tire en livraison (`Homme.arme`). **Autant de pistolets que d'hommes** (2026-12-29 : « ajouter des pistolets à qui je veux » ; la limite de 3, choix de Claude, est retirée). Rien ne le dit sur la page. Pas de gilet ni de trousse : aucun modèle.
- **Le garage** (`EquipeLivraison.Garage`) : « il aura des voitures différentes, il pourra choisir la voiture qu'il veut ». Le jeu n'a qu'un modèle qui roule : le même pick-up en bleu, rouge, blanc et noir (`PeintureVoiture`). Celle qu'il choisit est celle qui part avec lui. D'autres modèles : à ajouter là (il leur faut des roues qui tournent et un volant pour asseoir les hommes). « Pour ce qui est des véhicules, on verra ça plus tard ».
- **« C'est prêt » : « un petit écran noir où ensuite il réapparaît dans sa voiture »** (2026-12-29 : « c'est rapide et qu'on comprenne » ; `MonterPourPartir` ; validé avec la mécanique).
- **« C'est prêt »** ferme le PC. L'équipe s'applique à la fermeture (`LivraisonBoucle.AppliquerLEquipe`), seulement si elle a changé ; retenue d'un lancement à l'autre (`EquipeLivraison`, PlayerPrefs `livraison_equipe_3`).
- **Sans pistolet**, un homme conduit ou accompagne mais ne tire pas et reste assis pendant un combat.
- **Choix de Claude, à confirmer** : pistolets et 4 pick-up donnés d'office ; changer l'équipe redonne leur vie pleine aux hommes.
- **CE SONT LES VRAIS SALARIÉS** (2026-12-28, validé avec la mécanique le 2026-12-29) : pas d'hommes de main à part (« ils peuvent tout faire, quand le joueur aura plein de personnel, il pourra décider qui fait le transport »). La liste suit `Employe.Tous` (`EquipeLivraison.Synchroniser` : embauché, renvoyé, démissionnaire). Dans la voiture et sur la photo, un corps qui sait se battre, habillé exactement comme lui (`ApparencePnj.Comme`).
  - **Tué : « perdu pour de bon, c'est intéressant ! »** (`Employe.Mourir`, annonce « X est mort ») : plus de remplaçant gratuit, sa place reste vide ; sauvé (`EmployeSauve.mort`), il ne revient pas au chargement. Son pistolet, lui, est rendu.
  - **« C'est prêt » : tous dans la voiture, tout de suite** (2026-12-29 : « direct dans la voiture et que les tâches, elles soient abandonnées », « il faut que ça soit rapide » ; à revoir en jeu). Ils lâchent ce qu'ils font (`Employe.PartirEnLivraison`) ; au retour, ils reprennent leurs tâches. **REFUSÉ** : finir, puis venir à pied (« j'attends, c'est pas du tout agréable en jeu »).
  - **« S'il meurt, les tâches, du coup, elles sont disponibles »** : tant qu'il vit, elles restent à lui ; mort, elles sont libres (« Ses tâches sont libres ») et se donnent à un autre au PC.
  - **Un remplaçant garde la tâche** (décidé le 2026-12-29 : « on fait le A alors, c'est plus simple » ; codé, pas vu en jeu). Celui qui rentre n'a plus cette tâche ; personne ne l'a remplacé : il la reprend.
  - **Partir avec ses hommes, sans bêtes** (demandé le 2026-12-29 : « que le joueur il puisse décider avec qui il part, pour qu'on sente la puissance » ; validé avec la mécanique). « C'est prêt », il prend la route : ils le suivent où il va et rentrent avec lui (`AvecSesHommes`, `VoitureDEscorte.balade`).
  - Sans bêtes, aucun Hill sur les routes. Sans « C'est prêt », il part seul : celui à côté de lui reste à son travail (choix de Claude).
  - Une bête dans la remorque les fait monter aussi (choix de Claude) ; au retour, ils descendent et reprennent leurs tâches ; la même équipe repart la fois d'après.
  - À voir avec lui : un salarié pas payé part quand même ; les places sont vides la première fois. Plus de 7 salariés libres : une flèche montre les suivants ; aucun : « Aucun salarié ».
  - **Dans l'essai** : cinq salariés déjà embauchés (Cole, Wyatt, Hank, Jesse, Travis), trois à recruter devant chez Sam (Boone, Clint, Mason). Rien n'est sauvé d'un Play à l'autre : les morts y reviennent. Plus tard : acheter armes et véhicules.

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

## Les Hill à pied voient clair (`TireurHill`, 2026-12-28, **à voir en jeu**)

Benjamin : « le clan, ils me tiraient pas dessus […] ils allaient vers les hommes de main […] alors que j'étais juste à côté » ; « qu'on sente qu'ils sont intelligents, que s'ils me voient, ils me tirent dessus, qu'ils se mettent à couvert » ; « c'est très important ». Cause : la cible était tirée au sort entre John et ses hommes, et ne changeait qu'au retour à l'abri. (Au journal : deux balles seulement avaient touché John.)

- **Qui viser** (`Note`) : John vu passe avant ses hommes, revu trois fois par seconde. De plus de 12 m, pas plus de `Tireurs` sur lui ; les autres prennent ses hommes. Celui qui vient de le toucher compte plus. Le passager assis : John d'abord aussi.
- **Surpris** : John apparaît à moins de 25 m et il le voit : 0,35 à 0,6 s pour réagir, puis il file à un abri à côté, ou il tire ; à moins de 9 m, il tire même en courant s'abriter.
- **Face à sa cible** (2026-12-28, « il tirait dans son dos » ; à voir en jeu) : arrivé en courant, il restait en mode course et ne se tournait plus. À l'arrêt il se tourne toujours (`CorpsPnj.EnVisant`) ; il ne lève le bras qu'à moins de 55°, ne tire qu'à moins de 30° (`ArmePnj.DeFace`).
- **À couvert** : derrière n'importe quelle voiture arrêtée (aussi celles de John, s'il n'est pas dedans), caché de tous ceux qui peuvent tirer sur lui, accroupi (`AccroupiPnj`).
- Choix de Claude : John à pied à moins de 14 m quand ils descendent, premiers tirs après 1,2 s au lieu de 2,5.
- Le journal note chaque changement de cible (« vise John, à 8 m »).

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
- Toujours le même visage (`ApparencePnj.Habiller`), en habits ordinaires ; les Hill, eux, portent leur tenue de clan (juste en dessous).
- **Le look des Hill** (2026-12-28, « je les reconnais pas du tout » ; à voir en jeu) : ils étaient habillés au hasard, comme n'importe qui. Maintenant, les vrais Hill de la ville (24 fiches, 4 tenues de `Clans.fbx`), tirés au sort à chaque livraison, deux tenues différentes par voiture (`LivraisonProtegee.EnHill`). La liste : `ReglagesLivraison.visagesHill`, remplie toute seule à la compilation si elle est vide.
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

**Arrêté, il se bat contre ceux qui sont là** (2026-12-28, « quand on se combat arrêté, y a plein de Hill qui viennent spawn ? » ; à voir en jeu). Journal : aucun n'apparaît, mais 4 pick-up de plus arrivaient en 23 s, K.O. `LivraisonProtegee.CombatArrete` (arrêté ou à pied depuis 1,5 s, déjà poursuivi) : plus aucun groupe appelé ; celui qui venait, ou qui roule à moins de 250 m, s'en va ; ceux qui roulent n'accourent plus aux coups de feu, ils doivent le voir. Il reprend la route : le suivant peut venir 6 ou 12 s après. 

**« C'est plus facile qu'avant […] trop facile »** (2026-12-28 ; à voir en jeu). Journal, par livraison : 26 balles des Hill avant, 10 après ; 8 touchaient, 2 ou 3 après. Causes : plus personne n'était appelé à l'arrêt, et ses hommes près de lui étaient moins touchés. Maintenant, avec des hommes :
- à l'arrêt, UN pick-up vient en renfort, un seul par arrêt (son idée : « 1 voiture qui est appelée, c'est tout ») : celui qui venait déjà, sinon le mieux placé après 6 ou 12 s (`LivraisonProtegee.Renfort`) ;
- ils visent 20 % mieux, premiers tirs après 1,5 s au lieu de 2,5, ils contournent après 3 s au lieu de 5 (`ReglagesLivraison.Precision`, `PremiersTirs`, `Patience`) ;
- ses hommes près de lui : touchés normalement (`risqueACoteDeToi` 1, avant 0,7) ; loin : toujours 1,8.
Seul, rien ne change.

## Une escorte (`VoitureDEscorte`, 2026-12-27, **VALIDÉE** : « c'est pas mal », puis « yes c'est nickel »)

« un homme de main qui est en voiture […] genre qui nous suit, tout qui nous protège […] ou alors devant, je sais pas trop […] je sais pas combien on pourra se faire escorter […] donc, faut qu'on teste. » Une ou deux voitures ; John est seul dans son pick-up, armé. Choix retenu : `LivraisonProtegee.EscorteVoulue`, `DevantVoulu` (dans la boucle complète, c'est l'équipe du PC qui les écrit).

- **Elle suit** la remorque à 9 m (la deuxième 8 m plus loin), par les traces de John. Même conducteur que les Hill (`PiloteTraqueHill.Escorter`), à la même vitesse maximale. Le passager tire à droite (`TirPassager`).
- **Elle protège la remorque d'abord** (2026-12-28, « ils font attention à que la cargaison, elle est pas touchée […] c'est ça, à la base, on a des hommes de main pour être protégé de ça » ; à voir en jeu) : un Hill vise la remorque, la voiture de derrière va sur lui avant tout autre, même pendant son repos ; percuté, il cale. Les tireurs (escorte et homme de main) le visent d'abord ; une balle touche quelqu'un dedans, il abandonne. Deux voitures : celle de devant garde sa place. Au journal : « LA REMORQUE EST PROTÉGÉE ».
- **Elle percute** : un Hill à moins de 40 m de John, d'abord celui qui lui barre la route (`Repartir`, un Hill par voiture) ; choc au-dessus de 9 km/h, il cale (`Carambolages.LEscorte`). Puis 4 s de repos derrière John.
- **Ils ne descendent que quand John descend** (2026-12-28, « ils descendent que quand je descends » ; à voir en jeu) : au volant, même arrêté, ils restent assis et le tireur tire par sa fenêtre. À pied avec des Hill autour : les deux descendent et se battent. John se remet au volant, ou plus personne depuis 1 s : ils remontent.
- Conducteur mort au volant : la voiture est perdue pour cette livraison, l'autre descend. Mort à pied : l'autre prend le volant.
- John la pousse sans rien sentir. Peinte en bleu à l'exécution : tous les pick-up du jeu sont du même vert.
- Les Hill sont les mêmes qu'avec un homme de main (`nerveux`, huit pick-up).
- Pas pour eux : la blessure grave. Morts à la quatrième balle.
- **Une voiture DEVANT** (`PiloteDevant`, 2026-12-28, **joué : « c’est beaucoup mieux »**). Elle roule à une quinzaine de mètres devant John, par le plus court chemin vers l'abattoir. Elle ne sait pas où il va tourner : avant un carrefour elle se rapproche ; il file, elle va tout droit ; il ralentit, elle s'attend à tourner ; dès que son capot braque, elle prend sa rue (`CarteLivraison.OuIlTourne`). Deux chemins qui se valent : elle parie sur le tout droit. Trompée quand même, elle fait demi-tour au frein à main, le rattrape et repasse devant, jamais juste avant un virage. Un Hill entre elle et lui : elle freine devant, si elle est seule ; avec une autre voiture derrière, elle garde sa place.
- **Son essai du 28/12** : « ça va pas du tout […] la voiture de devant, elle était rarement devant ». Journal : elle démarrait 2 s avant qu'il passe le premier carrefour à 51 km/h ; elle quittait sa place pour percuter ; ses hommes attendaient qu'il soit au volant pour remonter ; le nez dans une haie, elle y restait. Les quatre sont corrigés (**à voir en jeu**). Le journal dit maintenant ce qu'elle fait et la part du temps où elle est devant.

Banc à ses vitesses (`SURVIT=1 DEVANT=1 NERVEUX=2 ESCORTE=2 JOHN=direct VJOHN=53 VTOURNE=27 TRAJET=0,1,2,6,10,11,15,17`), 40 livraisons, part du temps passée devant John quand il roule : 83 % sur son trajet, 80 à 89 % sur trois autres. Seule, au hasard des routes : 75 %. Le banc ne simule ni les hommes à pied, ni la remontée exacte.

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
  - un Hill fonce exprès dans la remorque : 8 % à 30 km/h, 4 % au moins, 12 % au plus (`degatsBelier`) ;
  - un contact sans le vouloir : 5 % à 30 km/h, rien sous 10 km/h ; un coup d'épaule dans la cabine ne lui coûte rien.
- N'abîment jamais : l'herbe, les champs, les virages, freiner. Codé puis retiré : ne pas les remettre.
- **La paie** (2026-12-28, « plus on met des dégâts, on gagne moins de sous à la vente » ; à voir en jeu) : l'état de la remorque à l'arrivée reste sur les bêtes livrées (`Bovin.AbimeTransport`) ; plusieurs trajets : la moyenne. **Le commerçant le dit en donnant les sous** (« plutôt le commerçant ») : « Désolé, mais les bêtes ont pris des coups sur la route. Je te retire 120 $. » Barème validé (« niquel ») : 95 % et plus, rien ; sinon la moitié de ce qui manque (80 % : −10 % ; 50 % : −25 % ; 0 % : −50 %). **Jamais à perte à cause du transport** (« il peut perdre des sous, mais il faut faire attention qu'il soit pas à perte ») : il paye au moins le prix d'achat du veau (300 $ vache, 500 $ taureau) + 100 $ par bête (chiffre de Claude). Réglages sur le commerçant (`transportSansPerte`, `transportRetenue`, `transportGainMini`).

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
- **Le bélier dans la remorque** (2026-12-28, « il faudrait qu'ils puissent vouloir foncer dans le fourgon, pour faire perdre des dégâts » ; à voir en jeu) : celui de derrière prend son élan et tape l'arrière ; celui de côté se met à hauteur de la remorque et se rabat dedans ; celui qui barre, une fois, en remontant. Seulement quand John roule à plus de 14 km/h. Pas sans arrêt (3e essai : « il fonce tout le temps dans sa remorque ») : 9 à 15 s de repos par pick-up (`reposBelier`), 5 s entre deux Hill. `PiloteTraqueHill.Belier` ; le reste du temps, ils l'évitent (`SansToucher`).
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

- `EcranHomme`, à gauche de la remorque : la vie de l'homme de main, affichée pendant toute la livraison (2026-12-28 ; avant, seulement touché). Les hommes de l'escorte aussi. Depuis le 28/12 (« un peu trop chargé », « beaucoup plus petits », « qui se calent en ligne ») : 40 × 34 au lieu de 104 × 84, tous sur une seule ligne (joué : « c’est beaucoup mieux »).
- `EcranRemorque`, en bas à droite : une remorque dessinée, son pourcentage, une barre pleine qui se vide ; ce qu'elle vient de perdre reste un instant en rouge. Elle ne rougit que si le chiffre baisse (4e essai : « il y a le 100 % qui devient rouge un peu, mais ça ne descend pas ») ; un choc qui coûte la fait sursauter.
- `ReperePoursuite` : une flèche vers les Hill qui l'ont vu, blanche (ils le reconnaissent) puis rouge (poursuite). Un groupe qui n'a rien vu n'est jamais signalé. Elle montre un homme encore debout, pas un pick-up vide ; plus personne debout ou plus de conducteur : plus de flèche (2026-12-28, à voir en jeu).
- `BilanLivraison` : le message quand il a perdu et le voile noir.

## Qui fait quoi

| Script | Rôle |
|---|---|
| `LivraisonProtegee` | la mission : départ, rôles des Hill, victoire, défaite, journal, boutons d'essai |
| `EquipeLivraison`, `PageLivraison` | ses hommes, armes et voitures ; la page du PC où il les place |
| `SceneConvoi`, `CopieVisuelle` | le convoi en 3D dans la page ; copier un objet sans ses scripts |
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
| `AccroupiPnj` | un homme caché s'accroupit, se relève pour tirer |
| `PiloteDevant` | la voiture qui roule devant John (la suite de `PiloteTraqueHill`) |
| `EcranHomme` | sa vie à l'écran, quand il est touché |
| `CorpsFauche` | un homme renversé, ou tué d'une balle : ses os deviennent des corps physiques |
| `TenirLeVentre`, `TacheDeSang`, `ArmeTombee` (`Combat`) | la blessure grave : les mains, le sang, l'arme au sol |
| `SortiDeForce` | John arraché de son pick-up, par ses yeux |
| `ScenePoubelle`, `PoubelleHill` | la scène après le K.O., par ses yeux |
| `ReglagesLivraison` | tous les réglages (`Assets/Ranch/ReglagesLivraison.asset`, créé une fois, jamais écrasé) |

Éditeur : `SceneEssaiLivraison.cs` (la carte ; monter `VersionLivraison` quand elle change), `FenetreLivraison.cs`.

## Refusé, ne pas reproposer (14e essai)

- Battre les Hill fait baisser la peur en ville : « tu t'inventes ». Cette peur n'est codée nulle part.
- Battus, les Hill ratent leur livraison et la vitrine de Sam se vide : « ça a aucun sens ».
- Donc pas de récompense cherchée en dehors de la route : rester sur ce qui se passe pendant la livraison.

## Pièges

- Changer la poursuite : compiler, puis Benjamin essaie en jeu ; le banc seulement s'il le demande (règle du 2026-12-28, `CLAUDE.md`). S'il le demande, faire tourner le vrai code : une simulation recopiée à la main disait 20 esquives arrêtées sur 24, le vrai code en arrêtait 2.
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
- Pas de sauvegarde. Pas de sons nouveaux. Les hommes de main à soi : comment les gérer (ordinateur, téléphone, leur parler : pas décidé).

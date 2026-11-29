# Le déménagement (mission d'immobilier des Fox)

Relu le 2026-11-28 (sur la carte principale, dans le contrat des Fox ; avant : coffre par le stock, zone de dépôt, [E] ferme le menu
du coffre) ; création le même jour. Essai validé par Benjamin (« nickel ») ; la carte principale : codée, compile, **pas vue en jeu**.

## L'idée (validée le 2026-11-28)

Un nouveau locataire des Fox emménage. Ses affaires (des cartons, des meubles) sont devant son ancien logement : le joueur les **porte à
deux mains**, les **range dans le coffre du pick-up** (le système de stock : on voit les cases), **conduit** et les **porte dans la
nouvelle maison**. Benjamin : « utilise le système de stock et mets-le pour les véhicules avec un coffre ; quand j'ai quelque chose dans
la main et que je veux le mettre dans le coffre, l'UI du stock s'affiche avec le nombre de slots et le met dedans ; ensuite l'objet est
dans le coffre ». **Les objets ne tombent pas** (Benjamin : « non ») : la chute en conduisant mal est retirée.

## Les classes

- **`ObjetTransportable`** (`Scripts/Objets`, `Rigidbody` obligatoire ; `IObjetInventaire`, type `TypeObjet.Affaire`) : un objet qu'on
  porte, **jamais dans la barre d'inventaire**, un seul à la fois (`Mains.Porte`). États : `AuSol` (sa physique), `Porte` (accroché au
  point de tenue, colliders coupés ; le corps y pose les deux mains tout seul : prise automatique au-delà de 35 cm), `Range` (dans une
  case de rangement : visible à sa case dans un coffre de véhicule, caché ailleurs). Réglages : `nom`, `image` (sa case dans le coffre), `positionPorte` / `rotationPorte`, `facteurVitesse`
  (marche ralentie, lu par `Joueur`), `empecheDeCourir`.
  - [E] dessus, les mains libres (rien en main, ni poule, licol, brouette, pancarte, tuyau) : le prendre. Porté : l'inventaire ne change
    pas (`InventaireJoueur.Choisir` refuse), pas de coups de poing ; [E] ne sert qu'à le ranger dans un coffre de véhicule ; la touche de
    dépose le pose **devant soi, là où on regarde** (2026-11-28 : il tombait derrière, un meuble posé à 0,9 m chevauchait la capsule du
    joueur) : à rayon du joueur + sa demi-profondeur + 15 cm, et il ignore le joueur 0,5 s le temps de se poser.
- **`CoffreVehicule : Stockage`** (`Scripts/Vehicules`) : **le coffre d'un véhicule = un rangement comme les autres** (nom, nombre de
  cases, `MenuStockage`). À mettre sur le prefab de chaque véhicule qui a un coffre (son nombre de cases) ; le **pick-up 4x4** (boîte
  « Benne ») le reçoit tout seul au premier besoin : **« Benne », 6 cases** (`Stockage.Configurer`).
  - **Seulement en visant LE COFFRE** (2026-11-28, Benjamin : « le coffre se gère seulement en interagissant avec le coffre, pas la
    porte côté passager ou conducteur ») : pour le pick-up, la benne (sa `BennePoules`, sans poule en main, renvoie au coffre ;
    `CoffreVehicule.Vise`). Les portières et la cabine ne proposent jamais le coffre.
  - **La porte du coffre (le hayon) laisse le choix** (2026-11-28, Benjamin) : sa colonne propose « Ouvrir le hayon » (l'habituelle)
    puis « Ouvrir : Benne (2/6) », qui **ouvre le hayon** puis le menu (`CoffreVehicule.ActionPar`, `Vehicule.PorteDuCoffreVisee`). Une
    pièce est la porte du coffre si elle tourne de côté (un hayon) ou si sa case « Porte Du Coffre » est cochée (`PieceOuvrante`). Avec un
    carton porté : [E] sur le hayon l'ouvre et ouvre le menu.
  - **« Ouvrir : Benne (2/6) »** ([E]) ouvre le menu du coffre. **Rien n'y va tout seul** (2026-11-28, Benjamin : « ne mets pas
    automatiquement l'objet que tient le joueur dans le coffre ») : on glisse l'objet soi-même, depuis sa barre d'inventaire, ou depuis
    la **case « dans les mains »** (à gauche du panneau, seulement pour un coffre de véhicule ; choisie par Benjamin) qui montre ce qu'on
    porte à deux mains : glisser vers une case du coffre (ou un clic : la première case libre). Une affaire du coffre glissée sur cette
    case (ou un clic sur elle) revient dans les mains, si elles ne tiennent rien de l'inventaire ; deux affaires s'échangent. Pas
    pendant qu'on conduit.
  - **On voit ce qu'il y a dedans, rangé sans dépasser et en pile** (2026-11-28, Benjamin : « faut qu'on voie les objets dans le
    coffre » ; puis, captures à l'appui — la commode sortait par le hayon, le fauteuil par le côté — « faut pas que ça dépasse ; mets-les
    en pile ») : la place réelle est mesurée une fois dans le repère du véhicule (le plancher « Benne » entre « BenneGauche »,
    « BenneDroite » et « BenneAvant », jusqu'au bord arrière du plancher ; hauteur des ridelles) ; à chaque changement de contenu, chaque
    objet (ordre des cases) va, à sa vraie taille (tourné d'un quart de tour si besoin), là où il se pose LE PLUS BAS sur une carte des
    hauteurs (mailles de 5 cm) : au sol s'il y a de la place, sinon sur les autres ; à égalité, le plus à l'avant puis à gauche. Jamais
    au-delà des ridelles ni du hayon ; pile au plus `pileMax` (0,7 m) au-dessus des ridelles ; `jeu` 2 cm. Il suit le véhicule (sous
    « Contenu du coffre »), sans collider (on vise la benne à travers). Les affaires (`MontrerDans`), les objets tenus et les seaux
    (`Porter`) ; un objet à poser (abreuvoir…) reste invisible. **La vraie forme** (même jour, mesure de l'essai : les boîtes donnaient
    1,88 m de large, la commode rentrait dans la ridelle visible) : au démarrage (hayon fermé), les triangles du véhicule qui dépassent du
    plancher dans l'intérieur sont reportés sur la carte des hauteurs (`MesurerForme`, échantillonnés tous les 2,5 cm ; les maillages se
    lisent dans l'éditeur, « illisible » sinon) : plus de 75 % de la hauteur des ridelles = **interdit** (ridelles, hayon), plus bas =
    **appui** (passages de roue : on se pose dessus, jamais dedans). Carte vue de dessus dans **`Logs/Tests/coffre.txt`** (# interdit,
    + appui, . libre, 10 cm par lettre, l'avant en haut). À faire avant le jeu final : enregistrer cette forme sur le prefab (le maillage
    n'est pas lisible hors éditeur). **Console** : la place mesurée (« intérieur 1,45 × 1,62 m, ridelles à
    0,48 m ») et, à chaque changement, où va chaque objet (au sol / en pile, à quelle hauteur, tourné ou non, « PAS DE PLACE » sinon).
  - Préparé dès le démarrage du véhicule (`Vehicule.Awake` → `CoffreVehicule.De`, qui ajoute aussi la `BennePoules` si le prefab ne l'a
    pas).
  - Dans le menu : une affaire (carton, meuble) ne va jamais dans la barre d'inventaire (glisser refusé, même par échange) ; un **clic**
    la remet **dans les mains** (si elles sont libres) et ferme le menu.
- **`DemenagementFox`** (`Scripts/Clans`, sur la nouvelle maison) : `affaires` (la liste), la pièce (`centre`, `taille` ; gizmo vert),
  `commencerSeule`. Un objet compte quand il est posé, immobile, dans la pièce. Objectif « Déménager les affaires du locataire · 3 / 8 ».
  **La zone de dépôt** (2026-11-28, Benjamin : « faut la destination pour déposer les objets ») : un cadre jaune au sol de la pièce
  (`couleurZone`, `epaisseurZone` 7 cm, `retraitZone` 25 cm des murs ; comme les cernes des mini-jeux), discret au repos
  (`opaciteRepos`), qui pulse plus net quand on porte une affaire (`opacitePorte`) ; retiré quand la mission est faite. **Boussole** : la
  zone dès qu'une affaire est portée ou dans un coffre ; sinon l'affaire au sol hors de la maison la plus proche ; sinon la zone. Tout dans
  la zone : la mission est validée (objectif coché). Tout dedans : coché,
  « MISSION FAITE ». Cartes : Si… « Le déménagement du locataire est fait » (`demenagement_fini`) ; mot `@AffairesRestantes`.

## Sur la carte principale (2026-11-28, Benjamin : « push sur la carte principale »)

Une mission du **contrat des Fox** : « **Aider un locataire à déménager** » (`GenreServiceFox.Demenagement`, une fois ; ajoutée à
`ReglagesRanch.servicesFox` ; le contrat compte 6 services depuis le retrait des bêtes le 2026-11-29). Rien n'est posé dans la scène : tout vient du code, comme les habitants
des œufs (`ContratFox`, partie « Le déménagement ») :
- quand la secrétaire donne les services, **deux maisons** du quartier sont tirées au hasard, pas celles des autres missions
  (`ChoisirDemenagement`) ; devant l'**ancienne**, le **locataire** (`ReglagesRanch.locataireDemenagement`, Gus Whitaker) face à la rue
  et ses **affaires** sur la pelouse, entre le chemin et l'allée (`affairesDemenagement` : 6 cartons, un fauteuil, une commode ;
  `PlacesAffaires`) ; devant la **nouvelle**, la **zone de dépôt** sur la pelouse (**5 × 4,5 m**, agrandie le 2026-11-28 ; les maisons
  du quartier ne s'ouvrent pas) ;
- **une zone où rien ne gêne** (2026-11-29, Benjamin : « choisis une zone où il n'y a rien dedans ») : la maison d'arrivée est tirée
  parmi celles dont la pelouse a une place LIBRE (`ChoisirDemenagement`, `ChercherZone`, `GeneDansZone`) : des places essayées de la
  plus proche de (0,8 ; 7,2) du lot vers les côtés (`CentresZone`), en 5 × 4,5 m puis 4 × 3,5 puis 3,2 × 3 (`TaillesZone`) ; une place
  est libre si son volume (de 25 cm au-dessus du sol à 2 m) ne touche aucun collider (arbre, clôture, voiture, maison… ; pas le sol, ni
  le joueur, ni les personnages, ni les affaires), si aucun ARBRE DU TERRAIN n'y est (`ArbreDansZone`, 50 cm de marge) et si le sol y
  est à peu près plat (moins de 50 cm d'écart). Console : la place choisie et les places écartées (avec ce qui gênait). Aucune pelouse
  libre : la place prévue, avec un avertissement. La zone est sauvée (centre et taille, repère du lot) ;
- l'objectif est celui de la mission du contrat, avec le compte (« Aider un locataire à déménager · 3 / 8 ») ; tout déposé :
  `ContratFox.ServiceReussi(Demenagement)` (objectif coché, statuts) ; contrat raté à la date : la mission s'arrête ;
- les deux prefabs des réglages se remplissent tout seuls (une fois, s'ils sont vides) à l'ouverture de l'éditeur
  (`RemplirReglagesDemenagement`), à partir des prefabs de la scène d'essai.
- **Sauvegarde** : `Sauvegarde.Partie.contratFoxDemenagement` = les deux maisons, puis chaque affaire, puis la zone (centre, taille) (au sol ou portée : sa place ;
  dans un coffre : remise au chargement dans le coffre du véhicule le plus proche à 6 m, sinon posée là). Absent (ancienne partie,
  services déjà donnés) : maisons tirées au chargement. **Pas gardé** : une fois la mission faite, le locataire et les affaires
  livrées ne sont pas reposés au chargement (le service, lui, est compté).
- Une partie où les Fox ont déjà racheté la dette garde ses anciens services : le déménagement n'y apparaît que dans un nouveau contrat.
- **Essai : « TOUT LANCER : le déménagement du contrat des Fox (quartier) »** (2026-11-28 ; jamais sur la carte principale, règle du
  2026-11-25) : `Scenes/Essais/DemenagementContrat.unity` (créée la 1re fois ; « Refaire… » la reconstruit) : une rue, 8 maisons-blocs
  (« Quartier résidentiel », des « Lot » comme ceux de la carte), la dette et le contrat posés à la main, le pick-up.
  `EssaiDemenagementContrat` : attend la dette, les Fox la rachètent, la secrétaire donne les services (sans dialogue), puis John est
  amené sur le trottoir devant l'ANCIENNE maison et le pick-up garé dans la rue à côté ; la console dit les deux numéros de maison ;
  état dans son inspecteur (`etape`, `maisonDepart`, `maisonArrivee`).

## La scène d'essai

« Ranch > Outils et debug » → **TOUT LANCER : le déménagement** (`Editor/Outils/SceneEssaiDemenagement.cs`,
`Scenes/Essais/Demenagement.unity`, créée la 1re fois ; « Refaire la scène d'essai du déménagement » la reconstruit). John, le pick-up,
l'ancien logement (décor provisoire) avec **6 cartons, un fauteuil et une commode** (8 affaires, une case chacune : 6 cases dans la
benne, donc deux voyages), le locataire **Gus Whitaker** (vrai personnage : fiche `CreatorPersonnages/LocataireDemenagement`, dialogue
`LocataireDemenagement` créé s'il manque) et la **nouvelle maison** à ~65 m, derrière une clôture à contourner (sans toit, porte de 2 m).
Prefabs provisoires des affaires : `Prefabs/Objets/Carton`, `Fauteuil`, `Commode` (créés une fois, à remplacer par les vrais assets ;
leur image de case est une photo faite par l'outil s'ils n'en ont pas).

- Journal **`Logs/Tests/demenagement.txt`** : le début, où sont les affaires quand ça change (au sol, portée, dans un coffre, dans la
  maison), le compte dans la maison, la fin. Console : chaque objet rangé (« coffre « Benne » : objet rangé en case 3 (3/6) »).

## Réglages à toucher si le ressenti ne va pas

- Le nombre de cases : `CoffreVehicule` sur le prefab du véhicule (le pick-up : posé au Play, 6 ; à mettre sur son prefab une fois
  validé).
- Trop lent en portant : `facteurVitesse` de l'objet (carton 0,85, fauteuil 0,65, commode 0,6).
- L'objet cache la vue ou les mains sont mal posées : `positionPorte` / `rotationPorte`.

## Pas encore

- La benne : la place mesurée sur les boîtes de collision (1,88 m) est plus large que la benne visible : un gros objet peut encore
  dépasser. Laissé de côté à la demande de Benjamin (« c'est pas grave, on verra quand on aura les assets ») : avec les vrais assets,
  une boîte « intérieur » réglable sur le prefab (ou le maillage lisible).
- Un meuble prend une seule case comme un carton (le stock : un objet par case).
- Les poules de la benne (`BennePoules`) restent à part, sans case du coffre.

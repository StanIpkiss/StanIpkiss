# Le combat à mains nues

Relu le 2026-11-30 (la mort par arme : `Vie.Mort`, voir `Armes.md` ; l'employé du joueur ne fuit pas dehors) ; 2026-11-17 (audit : `PoingsJoueur` reposé à chaque scène chargée) ; avant : 2026-11-14 (création). Codé, compile ; pas vu en jeu. Benjamin : « le PNJ doit vraiment se battre, donc il faut un système de
combat ; le joueur peut attaquer aussi avec ses poings ». **Validé** : clic gauche les mains vides pour frapper ; clic droit tenu = garde ;
K.O. sans mort aux poings (la mort viendra avec les armes).

## Les animations

Les vraies, du contrôleur partagé `JoueurCorps.controller` (le pack) : `Fight_idle_1` (garde), `Jab_1` et `Punch_1` (coups, en
alternance), `Hit` (coup reçu), `Dying_1` (au sol, K.O.). Plus de coup de poing « fait par code » (refusé : « l'animation ne va pas »).

## Les classes

- **`Vie`** (`Scripts/Combat`) : sur le joueur et chaque PNJ qui se bat (posée toute seule : `Vie.De`). `maximum` 100 ;
  `Encaisser(dégâts, frappeur)` : garde levée → `reductionGarde` (70 %) en moins ; à 0 : **K.O.** `dureeKO` (6 s), puis debout avec 35 %
  de sa vie ; elle remonte (`regenVie` 5/s) après `delaiRegenVie` (8 s) sans coup. Événements `Touche`, `KoDebut`, `KoFin`.
- **`PoingsJoueur`** (`Scripts/Combat`, posé tout seul sur le joueur **à chaque scène chargée** — fin du tutoriel, [F10] > Charger ;
  avant le 2026-11-17, une seule fois par Play : le joueur de la scène suivante n'avait ni poings ni K.O.) : **clic gauche** (rien en main, ni menu, ni dialogue, ni véhicule,
  ni cheval, ni mini-jeu, curseur pris) : un coup (`CorpsJoueur.JouerGeste`), toutes les `cadencePoing` (0,55 s) ; 0,22 s après, ce qui
  est devant à `porteePoing` (1,8 m, une sphère de 0,35 m) : un PNJ prend `degatsPoingJoueur` (15). **Clic droit tenu** : la garde
  (`CorpsJoueur.Garde` → Fight_idle_1). Coup reçu : `Hit`, recul `reculBagarre` (0,6 m, `Bousculade`), l'écran rougit. K.O. : `Dying_1`,
  plus de déplacement (`Interaction`), l'écran s'assombrit.
- **`CorpsJoueur`** : `JouerGeste(état)` (un clip une fois, puis le déplacement), `Garde`, `KO` ; pendant ce temps ni virage ni vitesse de
  marche.
- **`EcranCombat`** (`Scripts/UI`) : la barre de vie (rouge, en bas au centre, seulement quand elle n'est pas pleine), l'écran qui rougit
  un instant à un coup, le voile noir du K.O. Des images, pas de texte.
- **`CombattantPnj`** (`_Sandbox/VieDesPnj/Scripts`, posé tout seul sur un PNJ frappé ou qui attaque) :
  - **frappé** par le joueur : il perd de la vie (il pare selon son caractère : 15 % + peur/400 + tempérament/500) ; c'est une
    **agression** (`Delits.Ponctuel` : clan du territoire −5, bruit 10 m ; les autres témoins réagissent, la victime non) ; s'il ne se
    battait pas : il se défend (`ChanceSeBattre` × 1,3) ou il fuit ; un témoin qui appelait lâche son appel ; **l'employé d'une
    boutique du joueur ne fuit jamais dehors** (2026-11-30, Benjamin : « il faut qu'il ait peur, mais qu'il reste dans le magasin ») :
    il recule de 1,4 m en marchant, face au danger, et reste à son poste (`CommerceAVendre.EstEmployeDuJoueur`, comme `TemoinPnj`) ;
  - **en combat** (`Engager`) : il court jusqu'au joueur, se met en garde, frappe toutes les 1,8 s (calme) à 1 s (sanguin) ; le coup
    touche si le joueur est encore à moins de 2 m (`degatsPoingPnj` 12) ; il **fuit** sous `0,15 + peur/400` de sa vie ; il abandonne
    si le joueur s'éloigne (15 m), monte en voiture, ou après 45 s ; joueur K.O. : il a gagné, il s'en va ;
  - **K.O.** : `Dying_1`, puis il se relève et s'éloigne.
  - Ses déplacements passent par `CorpsPnj` (suspendu pendant le combat, la routine attend).

## Retouches du 2026-11-14 (Benjamin : « on ne voit pas du tout qu'il frappe » ; « le PNJ n'est même pas orienté vers moi, ses
animations bug, il ne marche plus » ; « il faut un feedback de hit »)

- **Les poings dans la vue** (`CorpsJoueur.PoserPoings`, `Coup`) : la caméra est dans la tête, les bras du clip restaient sous la vue ;
  pendant la garde et un coup, les mains sont menées DEVANT la caméra (cinématique inverse, comme un objet tenu) : la garde = deux
  poings levés (0,3 m devant, 0,17 m sous la vue, 0,13 m de côté) ; un coup = le poing part à 0,55 m devant (0,09 s), tient (0,07 s),
  revient (0,2 s). Le regard part un peu avec le coup (`Joueur.SecousseCamera`), plus fort quand il porte et quand on en reçoit un.
- **L'impact** : une bouffée de poussière claire au point touché (`EffetCoup`) ; le PNJ joue `Hit` et **recule** d'un pas
  (`CorpsPnj.Reculer`, 0,35 m).
- **Les animations du PNJ** : après un coup (reçu ou donné), il revient TOUJOURS en garde (au contact) ou à son déplacement (marche,
  course) ; hors combat, jamais en pose de combat (`CombattantPnj.RevenirApresUnCoup`). En combat il se tourne par un **pivot vif**
  (`CorpsPnj.FaireFace(direction, vite)`, 540°/s) au lieu des pas de rotation Turn_L / Turn_R, qui se battaient avec les clips du combat ;
  pas de pas de rotation non plus quand il court.

## Réglages (`ReglagesRanch` > « Combat à mains nues » ; recul dans « Témoins »)

`degatsPoingJoueur` 15, `degatsPoingPnj` 12, `reductionGarde` 0,7, `cadencePoing` 0,55, `porteePoing` 1,8, `dureeKO` 6, `delaiRegenVie` 8,
`regenVie` 5, `reculBagarre` 0,6.

## Essayer

La scène d'essai des témoins (`Loi.md`) : frapper un habitant (clic gauche), le dur vient se battre ; « Ma vie pleine » et la vie de
chaque habitant sur « Essai des témoins ».

## Pas encore

- Esquiver, coups de pied (`Leg_kick` existe), se battre à plusieurs, les bêtes.
- **Les armes et la mort** : le pistolet est fait (2026-11-30, `Armes.md`) : `Vie.Encaisser(…, mortel)` → `Vie.Mort`, il reste au sol ;
  `CombattantPnj.PrendreCoup(…, arme)` → il fuit, mort = meurtre déclaré. Les poings ne tuent toujours pas.
- Ce que coûte une bagarre au-delà du statut (shérif, blessures, argent perdu au K.O.).

# Véhicules : conduite, pick-up, remorque à bétail, quad, voiture citerne

Dossier : `Assets/Ranch/Scripts/Vehicules/` (`Vehicule`, `Camionnette`, `Remorque`, `Quad`, `QuadFoin`,
`VoitureCiterne`). La cuve, le tuyau et la pompe de la voiture citerne : `Eau.md`.
Prefabs : `Prefabs/Vehicules/` — Camionnette (le pick-up du joueur), Remorque, Quad (avec sa remorque à foin),
VoitureCiterne ; décor et cinématiques sans conduite : PickUpBeck, PickUpBleu/Gris/Rouge, BerlineBlanche/Noire,
BusScolaire, VoitureDepot (dépose John), VoitureHill, WagonTremie.
Relu le 2026-11-05 (klaxon) ; avant : 2026-10-16.

## Vehicule — la base

- [E] « Monter dans … » : seulement du côté conducteur (à gauche du véhicule) ; refusé avec la brouette ou une bête
  menée. Le CharacterController du joueur est coupé ; le joueur est posé sur `siege` chaque image (il regarde
  librement). `mains.Vehicule` : `Interaction` ne propose plus que « Descendre ».
- Conduite : ZQSD (touches physiques), vitesse `vitesseCamionnette`, braquage `vitesseRotationCamionnette` (réglages,
  section Véhicules), marche arrière à mi-vitesse, on ne tourne qu'en roulant. Corps : CharacterController.
- **Garage** : en descendant à moins de `rayonGarage` d'une de ses `places`, il s'y range tout seul (`EstGareeA`,
  `IndexPlace`). Le joueur descend à 2,2 m à gauche.
- **Klaxon** : [H] tenu au volant ; il fait peur aux bêtes (`bruitKlaxon`, voir `Peur.md`).
- `Immobilise` (le tutoriel le bloque en attendant un passager), `Arreter()`, `Restaurer(position, rotation, place)`,
  `SuivrePlace()` (sa place a été déplacée au PC), `EstConduite`, `Corps`.
- Surcharges : `Refus(mains)`, `Decrire`, `Interagir`, `PeutSeGarerA(place)`.

## Camionnette — le pick-up

- **Benne** (`IReceptacleFoin`) : remplie à la fourche chez le fournisseur ; `contenance` 300 ; le foin y vieillit.
- Garée à la place du stock de la grange (`placeStock`), [E] « Verser le foin dans le stock » (de n'importe quel côté) :
  la benne bascule et le foin coule au plus lent des deux (`tempsVidage`, `stock.DebitEntree`). Si le stock contient
  une autre nourriture ou est plein, [E] fait seulement monter.
- **Attelage** : `attelage`, `RemorqueAccrochee` ; remorque accrochée, il ne peut pas se garer au stock.
- Une bête menée empêche de monter : « Fais monter X dans la remorque ».

## Remorque à bétail (2 places)

- Indépendante du pick-up. Pick-up arrêté, attelage à moins de `distanceAccroche` (4 m) : [E] l'accroche (elle se cale
  et devient enfant du pick-up) ; [E] la décroche.
- Avec une bête menée : [E] « Faire monter X dans la remorque » (`Bovin.MonterDans`). Viser la bête transportée :
  « Faire descendre » (`Decharger` : posée à côté, au licol).
- `Betes` (les places), `Accrochee`, `CorpsPickUp` (le pick-up roule à travers sa remorque).
- Les acheteurs prennent aussi une bête de la remorque si elle est à portée.

## Quad et QuadFoin

- `Quad` : un Vehicule sans rien de plus. `QuadFoin` : sa remorque (`contenance` 400). Garée à moins de `portee` (9 m)
  d'un râtelier, [E] la vide dedans (au plus lent des deux) ; près de la grange, [E] la charge depuis le stock
  (`tempsRemplissage`). Repartir arrête le transfert. Pas de mini-jeu.
- Acheté au magasin de matériel (il faut une brouette moyenne) ; caché devant le magasin jusqu'à l'achat.

## VoitureCiterne

Un Vehicule qui refuse de partir tant que le tuyau est sorti. Tout le reste est dans `Citerne`, `TuyauCiterne`,
`BoutonPompe`, `PoigneeTuyau` (voir `Eau.md`).

## Sauvegarde

Le pick-up (position, place de garage, benne), le quad (position, remorque) et la voiture citerne (position, eau) sont
sauvegardés s'ils sont actifs ; la remorque à bétail ne l'est pas (voir `Systeme.md`).

## Poules dans la benne du pick-up (2026-10-21)

`ITransportePoules` (`Camionnette` et `Remorque`) : avec une poule dans les bras, viser la benne du pick-up (ou la remorque) et [E] « Mettre la poule dans la benne ». `Camionnette` : `poulesMax` (4) et `placesPoules` (optionnel : sinon deux de front sur le plancher de la benne, une rangée tous les 0,6 m). La poule transportée est immobile (`Poule.Activite.Transportee`, jauges figées), suit le véhicule et ne le gêne pas ; la viser puis [E] la reprend dans les bras. Pas sauvegardé.

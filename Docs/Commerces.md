# Commerces : vente des bêtes, magasins, horaires

Dossier : `Assets/Ranch/Scripts/Commerces/` (`Acheteur`, `Abattoir`, `Boucher`, `MarchandFoin`, `VendeurMenu`,
`VenteParcelle`, `HorairesOuverture`) + menus dans `Scripts/UI/` (`MenuPnj`, `MenuMagasin`, `MenuMateriel`,
`MenuMarche`, `MenuTerrains`, `MenuVente`).
PNJ : `Prefabs/NPC/Pnj*`. Le rôle du PNJ et ses horaires sont sur **son prefab** ; seuls les liens vers la scène (menu,
tas…) sont sur l'instance (`Editor/OutilsPnj.cs`, `RoleDuPnj<T>`).
Relu le 2026-10-16.

## Qui vend quoi

| Commerce | Scripts | Ce qu'on y fait |
|---|---|---|
| Magasin de matériel (PnjVendeurMateriel) | `VendeurMenu` → `MenuMateriel` | seau, bonbonne, voiture citerne (après une bonbonne), brouettes, quad avec remorque (après une brouette moyenne), abreuvoirs simple/double/relié à la source, grand râtelier, abreuvoirs et mangeoires de poulailler, lasso |
| Magasin d'alimentation (PnjMarchandFoin ; dans le tutoriel : PnjMarchandReed, devant « REED FEED & SUPPLY », posé sous l'objet Tutoriel avec son menu « MenuReed ») | `VendeurMenu` → `MarchandFoin` (un `MenuMagasin`) | un stock de foin (posé sur le tas payant voisin), sacs de graines 5/10/20 kg, **rachat des œufs** des paniers de l'inventaire |
| Marché aux bêtes (PnjMarchandBetes) | `VendeurMenu` → `MenuMarche` | veau femelle, veau mâle, vache adulte, taureau adulte ; la bête apparaît à `pointArrivee`, déjà au licol (une à la fois) |
| Agence foncière (PnjVendeurTerrains) | `VendeurMenu` → `MenuTerrains` | un terrain par niveau des réglages ; on choisit la propriété où l'envoyer, il s'installe depuis son PC |
| Agent foncier (PnjAgentFoncier) | `VenteParcelle` | la parcelle de Walt, prix imposé (ancien tutoriel) |
| Abattoir (PnjAbattoir) | `Abattoir` → `MenuVente` | prend toute bête, au kilo, prix bas |
| Boucher (PnjBoucher) | `Boucher` → `MenuVente` | paliers d'exigence, paie la qualité |

Tous les prix sont dans `ReglagesRanch` (sections Matériel…, Achat de bêtes, Poules, Achat de foin, Terrains, Vente
des bêtes). Les contenances affichées viennent des prefabs eux-mêmes.

## HorairesOuverture

Sur le commerçant (ou un parent) : `ouverture`, `fermeture` (plus petite que l'ouverture = ouvert la nuit ; égale =
toute la journée), `ouvertAMinuit`. Fermé : `Interaction` n'appelle pas `Decrire` et affiche « Fermé · ouvre à 06:00 » ;
un menu ouvert se referme à la fermeture (`MenuPnj`). Posé par le générateur (`DonnerHorairesAuxCommercants`, migration
`AjoutHoraires`) ; des horaires déjà posés ne sont jamais touchés.

## Vendre une bête : Acheteur, Abattoir, Boucher, MenuVente

- `Acheteur` (base) : un PNJ immobile qui n'achète que la bête qu'on lui apporte, à moins de `rayonVente` (100 m) : la
  bête menée en priorité, sinon une de la remorque (`BeteApportee`). [E] « Montrer Gaston à l'abattoir » → `MenuVente`.
- Chaque acheteur donne : `PrixKgVache`, `PrixKgTaureau`, `NomAffiche`, `Titre`, `Refus(bete)`, `PrixPropose(bete)`,
  `DetailPrix(bete)`, `Tableau(bete)` (lignes alignées : Santé, Poids, Âge, Qualité ; `Ligne(...)`, `Exigence(...)`).
- **Abattoir** : prix = poids × `abattoirPrixKgVache` / `abattoirPrixKgTaureau` ; ne regarde pas la qualité.
- **Boucher** : `paliersBoucher` (Supérieur, Excellent : santé min, poids min, âge en mois min–max, qualité d'élevage
  min, multiplicateur) ; prix = poids × `boucherPrixKgVache/Taureau` × multiplicateur du plus haut palier atteint ;
  refuse une bête qui n'en atteint aucun. Le tableau a une colonne par palier, exigences en vert ou rouge.
- `ImposerPrix(bete, prix)` : un prix imposé par le tutoriel passe outre les exigences.
- `Vendre(bete)` : `Argent.Ajouter(prix)` puis la bête est détruite (elle libère le licol).
- `MenuVente` (un `MenuPnj` partagé par tous les acheteurs) : image selon le type (veau femelle/mâle, vache, taureau),
  nom et description, tableau, détail du calcul, prix ou « Refusée », bouton « Vendre ». Rafraîchi en continu.
- Les liens `remorque` et `menu` sont retrouvés au lancement s'ils manquent.

## Les magasins : MenuMagasin (base de MenuMateriel, MenuMarche, MenuTerrains, MarchandFoin)

- Un `MenuPnj` (panneau existant dans la scène, construit par `ConstructeurMagasin`) : à gauche la liste des produits
  rangés par groupe (lignes clonées de `modeleLigne` : Image, Nom, Etat, Prix ; titres de `modeleGroupe`) ; à droite la
  fiche (grande image, prix, détails, description), la quantité (− / +) et le bouton.
- Un dérivé donne `Titre` et `Produits()` : une liste de `Produit` :
  `groupe`, `nom`, `image`, `prix`, `details`, `description`, `refus` (grisé avec la raison), `limite`,
  `versInventaire` (une case libre par exemplaire), `donner` (ce que reçoit le joueur pour un exemplaire), `annonce`,
  `vente` (c'est le marchand qui achète : on reçoit le prix, `donner` retire un exemplaire), `destinations` + `donnerA`
  (« Où l'envoyer ? » : l'agence foncière).
- `Limiter` calcule le maximum (limite, cases libres, argent) et la raison d'un refus (« Inventaire plein », « Pas assez
  d'argent »…). Les produits sont recalculés 4 fois par seconde et juste après un achat.
- **MenuMateriel** : objets → `Inventaire.Nouveau(type)` ; véhicules → l'objet caché devant le magasin s'active (un
  seul exemplaire, « Possédé »).
- **MenuMarche** : `Instantiate(modele)` + `PreparerAchat(sexe, veau, mains)`, puis le menu se ferme ; refusé si les
  mains sont prises. `ImposerPrixVeaux`, `DerniereAchetee` (tutoriel).
- **MenuTerrains** : `ZoneRanch.RecevoirTerrain(niveau)` sur la propriété choisie ; limite `Propriete.TerrainsMax`.
- **MarchandFoin** : `tas.Livrer(foinParAchat)` ; sacs : `sac.Nouveau()` dans l'inventaire ; œufs : vend un œuf à la
  fois depuis les paniers de l'inventaire (`prixOeuf`). `ImposerPrix` (tutoriel).

## VendeurMenu, VenteParcelle

- `VendeurMenu` : [E] (texte `invite`) ouvre son `menu` (un `MenuPnj`), avec les horaires du commerçant.
- `VenteParcelle` : vend une parcelle précise à un prix imposé (`ImposerPrix`) ; vendue, la pancarte « À vendre » se
  cache (`Vendue`, `Vendre()`).

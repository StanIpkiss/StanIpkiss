# Stockage : coffres, armoire, menu glisser-déposer

Dossier : `Assets/Ranch/Scripts/Stockage/` (`Stockage`, `Coffre`, `Armoire`) + `Scripts/UI/MenuStockage.cs`,
`Scripts/UI/CaseGlissable.cs`.
Prefabs : `Prefabs/Stockage/Coffre` (un seul prefab pour tous les coffres), `Prefabs/Stockage/Armoire`.
Générateur : `ConstructeurStockage` ; migrations `AjoutCoffresPoulaillers`, `AjoutCoffresPaturages`, `AjoutArmoire`.
Relu le 2026-10-16.

## Stockage — base de tout rangement

- `nom` (titre du menu, invite), `nombreCases` (un objet par case), `casesParLigne` (le menu passe à la ligne).
  Réglés sur le prefab ou l'instance.
- Une case garde un `IObjetInventaire` rangé (caché, avec ce qu'il contient : eau, œufs, graines…).
- API : `Case(i)`, `Remplacer(i, objet)` (met l'objet ou rien, rend l'ancien), `CaseDe(objet)`, `CaseLibre` (-1 :
  plein), `Contient(type)`, `Occupees`, `NombreCases`, `Devant` (où se tient un employé : 1 m devant son +Z),
  `Ouvert` (vrai pendant que son menu est ouvert : le couvercle ou les portes s'ouvrent).
- [E] « Ouvrir : Coffre (2/6) » (refusé avec une bête menée ou la brouette) → `MenuStockage.Ouvrir(this, mains)`.
  Un rangement visé s'ouvre même avec un objet à poser en main (pour l'y ranger).
- Liste statique `Tous`. `InventaireJoueur.Possede(type)` regarde aussi dans les rangements.

## Coffre et Armoire

- **Coffre** : couvercle sur charnière qui s'ouvre (`angleOuvert`, `dureeOuverture`, en temps réel). Un par
  poulailler (dehors, contre le grillage de gauche ; 4/6/8 cases selon la taille) et un par pâturage (dehors, à gauche
  de l'entrée ; 4 à 12 cases selon le niveau). Le coffre du poulailler de Stanley contient au début du tutoriel le
  panier, le seau et un sac de graines.
- **Armoire** (8 cases, deux portes) : contre la maison du ranch (MaisonRanch, à droite de la porte) et sur le porche
  de Stanley. C'est par elle que passe le matériel des salariés (voir `Employes.md`). `Armoire.Toutes`.

## MenuStockage (un MenuFlottant, voir `UI.md`)

- Créé par code à la première ouverture ; centré, scène floutée derrière, souris libre ; [E] ou Échap ferme.
- Titre + cases du rangement en lignes centrées (`casesParLigne`), cadre blanc léger.
- Pendant qu'il est ouvert, les cases de la barre d'inventaire deviennent aussi des `CaseGlissable`.
- **Glisser-déposer** (clic gauche maintenu) entre n'importe quelles cases : rangement ↔ inventaire, ou pour
  réorganiser ; lâché sur une case occupée, les deux objets s'échangent.
- **Clic simple** sur un objet du rangement : il va dans la première case libre de l'inventaire (sans éclat vert).
- Se ferme si le rangement disparaît ou est désactivé.

## Pas encore fait

Le contenu des rangements n'est pas sauvegardé.

## Ajouter un rangement

Une classe qui hérite de `Stockage` (avec son animation d'ouverture), un prefab dans `Prefabs/Stockage`, et rien
d'autre : `MenuStockage` est réutilisé tel quel.

# Commun : interaction, mini-jeux, réglages

Dossier : `Assets/Ranch/Scripts/Commun/` (`IInteractif`, `MiniJeu`, `ReglagesRanch`, `SectionAttribute`, `RepereCarte`).
Relu le 2026-11-02 (terrain sans données ignoré par `CoucheTerrain`) ; 2026-10-28 (plus aucun texte d'aide : invites et consignes retirées) ; avant : 2026-10-16 ; `SolSonore` et `CoucheTerrain` ajoutés le 2026-10-26.

## IInteractif — tout ce qu'on utilise avec [E]

```csharp
string Decrire(Mains mains, out bool peutAgir); // ce qu'on ferait (texte NON affiché depuis le 2026-10-28) ; null ou "" = rien
void Interagir(Mains mains);                    // appelé sur [E], seulement si peutAgir
```

- Trouvé par `Interaction` (sur le joueur) : rayon depuis la caméra, `GetComponentInParent<IInteractif>()` sur le
  collider touché, portée 3 m, triggers ignorés. Il faut donc un collider non trigger sur l'objet ou un enfant.
- **Aucun texte à l'écran** (règle du 2026-10-28, voir CLAUDE.md) : le texte de `Decrire` n'est plus écrit ; seul `peutAgir` compte, et le viseur
  s'entoure d'un petit cercle quand il est vrai (`InterfaceJeu.Viser`). Ne pas ajouter de phrase d'aide ailleurs.
- Motif répandu dans `Decrire` : refuser quand les mains sont prises, avec les phrases toutes faites de `Mains` :
  `mains.BeteMenee`, `mains.Brouette` (`mains.LibererBrouette`), `mains.Recipient.EnMain` (`mains.LibererRecipient`),
  `mains.Pancarte`, `mains.PouleTenue`, `mains.Tuyau`.
- Le tutoriel peut bloquer [E] : `ActionsJoueur.PeutUtiliser(cible)` (voir `Tutoriel.md`).
- Commerce fermé : si un `HorairesOuverture` est sur l'objet ou un parent et qu'il est fermé, `Interaction` n'appelle
  pas `Decrire` et le viseur ne s'entoure pas.

Implémenté par : Bovin, Poule, Cheval, Barriere, Pancarte, Ratelier, Recipient (seau, bonbonne), ObjetTenu
(panier, sac, cigarette, lasso), Brouette, OeufAuSol, Stockage (coffre, armoire), Employe, Vehicule (et Camionnette),
Remorque, QuadFoin, Citerne, BoutonPompe, PoigneeTuyau, Acheteur, VendeurMenu, VenteParcelle, PosteDeGestion, Lit,
ChaiseABascule, et tous les `MiniJeu`.

## MiniJeu — base des gestes « caméra cadrée »

[E] : la caméra glisse de la tête du joueur vers un cadrage de profil ; la souris règle la HAUTEUR et l'INCLINAISON
de l'outil (ou sa position horizontale) ; [E] fait repartir.

- **Repère** : `repere` (vide = l'objet lui-même). L'outil vit dans le plan YZ local, la caméra regarde depuis -X.
  Cadrage : `positionCadrage`, `pointVise` (locaux), `dureeCamera`.
- **État** : `hauteur`, `inclinaison`, `distance` (le long de Z local), bornés par `limitesHauteur`,
  `limitesInclinaison`, `limitesDistance` ; départ `hauteurDepart`, `distanceOutil`. Vitesses propres au mini-jeu :
  `vitesseHauteur`, `vitesseInclinaison`.
- **Souris** : `FacteurSouris` (virtuel, 1 par défaut) multiplie tout le mouvement de la souris pour ce mini-jeu (le lavage du cheval le baisse).
- **Pendant le geste** : `mains.MiniJeuEnCours = true` (donc `mains.Occupe`), `Joueur.RegardBloque = true`. Aucune consigne ni
  commande à l'écran (retirées le 2026-10-28 avec `mains.Consigne` et `TexteConsigne()`). Remis à faux seulement quand la caméra est revenue (LateUpdate).
- **À écrire dans un dérivé** : `Decrire` (abstrait), `PlacerOutil()` (chaque image pendant le geste), `Terminer()`
  (à la sortie : rendre l'outil), `MettreAJour()` (chaque image, actif ou non). Optionnels : `Commencer()`,
  `DeplacementHorizontal` (la souris déplace l'outil en Z ; inclinaison à la molette ou à la
  touche), `InclinaisonActive`, `OutilALaSouris` (faux : la souris ne bouge plus l'outil, elle sert à autre chose,
  comme cliquer sur le bouchon de l'abreuvoir siphoïde), `HauteurMinimale(inclinaison)` (sert à faire flotter le seau), `PositionCadrage` /
  `PointVise` (cadrage qui suit l'outil).
- `Quitter()` : finit le geste depuis le code. `VersMonde(plan)` : point (Z, Y) du plan vers le monde.
  `Emettre(particules, position, parSeconde, ref accumulateur)` : émission continue.
- **Employés** : `utilisateur` (l'Employe qui s'en sert), `Libre`, `EnCours`, `PlaceDuGeste` (où se tenir),
  `PointDuGeste`. Seuls les mini-jeux de l'eau et de la fourche savent se piloter sans souris (voir `Eau.md`, `Foin.md`).
- **Réglages communs** (`ReglagesRanch`, section « Mini-jeux des points d'eau ») : `sensibiliteDeplacement`,
  `modeInclinaison` (Souris / ToucheMaintenue), `sensibiliteInclinaison`, `sensibiliteMolette`, `toucheInclinaison` (R).

Dérivés : `PointEauMiniJeu` → `Source`, `SourceDormante`, `Versement` ; `MiniJeuFourche` → `Grange`, `Fournisseur` ;
`RamassageOeufs` ; `RemplissageMangeoire` ; `LavageCheval` (laver un cheval au tuyau, voir `Chevaux.md` : clic gauche maintenu, caméra qui change de partie sale ; il surcharge `PositionCadrage` et `PointVise`, règle les `limites*` à chaque partie, et n'est pas visé : on y entre par `Cheval`, tuyau en main).

## ReglagesRanch — l'équilibrage (ScriptableObject)

- Un seul asset : `Assets/Ranch/ReglagesRanch.asset`, créé une fois par le générateur, jamais réécrit. Une valeur
  changée en Play est gardée (voulu).
- `ReglagesRanch.Charges` : l'instance chargée (posée dans `OnEnable`), pour le code qui n'a pas de lien (`Argent`).
- L'inspecteur est fait de volets repliables : chaque `[Section("…")]` (voir `SectionAttribute`), dessinés par
  `Editor/ReglagesRanchEditeur.cs` (état mémorisé dans EditorPrefs).
- **Règle** : tous les prix sont ici, jamais sur un prefab. Les contenances et temps de remplissage, eux, sont sur
  chaque prefab (seau, abreuvoir, citerne, remorque du quad…).
- Sections : Bœuf — besoins · Bœuf — valeurs de départ · Reproduction · Bœuf — comportement · Eau · Seau · Mini-jeux
  des points d'eau · Foin · Nourriture · Tutoriel (sert à l'ancien tutoriel de Walt) · Journée · Sauvegarde ·
  Interface · Argent · Terrains · Matériel d'eau · Matériel de foin · Matériel pour les bêtes · Achat de bêtes · Poules
  (sacs de graines, œuf, abreuvoirs et mangeoires de poulailler) · Employés · Achat de foin · Véhicules · Vente des
  bêtes (abattoir, boucher, paliers) · Qualité d'élevage et vente · Herbe.
- Touches réglables : `toucheLacherSeau` (G, poser/lâcher), `toucheInclinaison` (R),
  `touchePasserEtape` (F9, ancien tutoriel), `toucheSauvegarde` (F5), `toucheMasquerInterface` (F1).
- Types déclarés dans ce fichier : `ModeInclinaison`, `NiveauElevage` (Mauvais, Moyen, Bon, Excellent),
  `NiveauTerrain` (nom, taille, maxBetes, prix).
- Calculs utiles : `ConsommationHerbeParBeteParMinute`, `RepousseHerbeParMinute`, `NoteNourriture(n)`, `NiveauElevageDe(animal)`,
  `QualiteElevage(animal)`, `NomNiveau`, `NiveauPourTaille(taille)`, `Niveau(n)`.
- Listes « par rang » (0 simple, 1 moyen, 2 grand) : `sacsGraines`/`prixSacsGraines` (`PrixSac`, `SacDeType`),
  `abreuvoirsPoules`/`imagesAbreuvoirsPoules`/`prixAbreuvoirsPoules` (`AbreuvoirPoule(rang)`…),
  `mangeoires`/`imagesMangeoires`/`prixMangeoires` (`MangeoireDeRang(rang)`…). `RangAbreuvoirPoule(type)` et
  `RangMangeoire(type)` convertissent un `TypeObjet` en rang.

## SolSonore — ce qu'il y a sous un pas (2026-10-26)

`TypeSol` : Terre, Herbe, Sable, Cailloux, Bois, Beton, Boue, Eau, Neige. `SolSonore.Lire(collider, point)` (le collider touché par un rayon vers le bas)
donne le sol, dans cet ordre : un composant `SolSonore` sur l'objet ou un parent (champ `type` : un plancher, un pont, la dalle de l'écurie) ; sur le
TERRAIN seulement, une `ZoneSalissante` (boue -> Boue, terre -> Terre, poussière -> Sable ; un pont au-dessus d'une flaque sonne comme lui-même), sinon
la couche peinte la plus présente d'après son nom (les couches d'un même sol s'additionnent) ; un `SolPoussiereux` (Sable) ; un autre objet : le nom de son matériau puis de l'objet (deviné une fois par collider),
sinon Terre. Noms reconnus (`SolSonore.ParNom`, français ou anglais) : boue/mud, neige/snow, eau (en début de mot)/water/riviere, herbe/grass/prairie,
sable/sand/poussiere, eboulis/gravier/caillou/pierre/roche/rock/stone, bois/wood/planche/parquet, beton/concrete/asphalte/route/road/pave/dalle,
terre/dirt/chemin/piste. Couches du terrain de la carte : Herbe, HerbeSeche -> Herbe ; Terre ; Asphalte -> Beton ; Roche, Eboulis, RocheRouge ->
Cailloux ; Neige ; Sable. Un objet mal deviné : lui poser un `SolSonore`. Sert aux sabots du cheval (`Chevaux.md` « Bruit des sabots »).

`CoucheTerrain` : `Sous(position)` (le terrain actif sous un point) et `Poids(position, out couches, out poids)` (les poids des couches peintes),
partagés par `SolSonore` et `ZoneSalissante`. Un terrain actif sans données (`terrainData` vide) est ignoré (2026-11-02 : il faisait planter la lecture
du sol à chaque pas, la `NullReferenceException` de tous les essais du banc dans BacASable).

## Petits outils

- `SectionAttribute` : début d'un volet repliable dans l'inspecteur (remplace `[Header]`).
- `RepereCarte` : un nom, une couleur et une hauteur ; dessiné dans la vue Scene seulement
  (`Editor/RepereCarteEditeur.cs`), ne fait rien en jeu. Posé sur la racine des domaines des clans.

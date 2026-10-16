# Générateurs (éditeur) : scènes construites par code, prefabs, migrations

Dossier : `Assets/Ranch/Editor/` (namespace `Ranch.Editeur`). Toutes les commandes sont dans le menu **Ranch** d'Unity.
Le plugin de cartes : `Assets/Cartographe/` (lire `Assets/Cartographe/CARTOGRAPHE.md`).
Relu le 2026-10-16.

## Principe

- Les scènes sont **construites par code** : rien n'est placé à la main, on reconstruit en un clic.
- `ConstructeurScene` est une **classe partielle** répartie sur presque tous les fichiers `Constructeur*.cs`,
  `OutilsScenes.cs`, `OutilsPnj.cs` et les migrations : une même méthode peut servir à plusieurs scènes.
- **Rien n'est écrasé** :
  - `ReglagesRanch.asset` et les fiches `Nourritures/*.asset` sont créés une fois (`ChargerOuCreerReglages`,
    `ChargerOuCreerNourritures`) ;
  - chaque prefab est créé **une seule fois** (`PrefabModele(nom, construire, dossier)` / `InstancierPrefab(...)`) :
    s'il existe déjà (cherché dans tous les sous-dossiers de `Assets/Ranch/Prefabs` par `TrouverPrefab`), il est
    utilisé tel quel ; ensuite c'est celui de Benjamin ;
  - reconstruire une scène qui existe demande confirmation (`ConfirmerReconstruction`) : tout ce qui a été réglé à la
    main dans la scène est perdu (pas les prefabs ni les réglages).
- `VersionGenerateur` (101) : à incrémenter quand le générateur change. **Aucune reconstruction automatique** (coupée
  le 2026-10-11) : une scène plus ancienne est seulement signalée dans la console au lancement d'Unity.
- Les nouveaux prefabs vont dans le sous-dossier de leur domaine (constantes `DossierVehicules`, `DossierPnj` (« NPC »),
  `DossierAnimaux`, `DossierPoulailler`, `DossierFerme`, `DossierObjets`… ; d'autres fichiers passent directement
  « Stockage », « Paturage », « Chevaux », « Meteo », « Ville », « Decor », « Employes »).
- Les champs des scripts sont privés : on les remplit par `Regler(cible, "champ", p => …)` et `Lier(cible, "champ",
  valeur)` (via SerializedObject ; un nom de champ faux est signalé ; `Lier` ne remplace jamais un lien par null).
- Les modèles sont faits de primitives (`Bloc`, `Vide`) et de matériaux simples (`CreerMateriaux` : une couleur franche
  par élément, dans `Genere/Materiaux`). Les images des produits et des éléments du PC sont des photos prises à la
  construction (`Photographier`, `Genere/Icones`).

## Les scènes

| Scène | Menu | Fichier principal | Contenu |
|---|---|---|---|
| `RanchTest.unity` | Construire la scène de test | `ConstructeurScene.cs` (`Construire`) | deux pâturages reliés, troupeau (taureau + vache), grange, pick-up + remorque, fournisseur, source, abattoir, boucher, lit, chien ; sauvegarde |
| `Niveau1.unity` | Construire le niveau 1 | `ConstructeurNiveau1.cs` | la carte commune (`ConstruireCarte`) dans l'état de fin du tutoriel de Walt, agence foncière (`Propriete`), ouvrier ; sauvegarde |
| `BacASable.unity` | Construire le bac à sable | `ConstructeurBacASable.cs` | la carte commune + plus de bêtes, agence foncière, 5 terrains max, 100 000 €, ouvrier, carrière et cheval, lasso, bêtes sauvages ; **pas de sauvegarde** |
| `CartePrincipale.unity` | Construire la carte principale | `ConstructeurCartePrincipale.cs` | toute la carte du jeu (800 m) : ferme de Stanley, Beckwood, quartiers, clans, terrains à vendre, relief, routes, paysage, poussière, ambiance, nuages ; pas de chien ni de sauvegarde |
| `Tutoriel.unity` | Construire le tutoriel | `ConstructeurTutorielCarte.cs` (+ `ConstructeurTutorielHill.cs`) | copie de CartePrincipale + l'objet « Tutoriel » (voir `Tutoriel.md`) ; garde les réglages faits sous « Tutoriel » |

- **La carte commune** (Niveau1, BacASable) : `ConstruireCarte` dans **`ConstructeurTutoriel.cs`** (le nom du fichier
  est historique) : ton pâturage et la parcelle voisine reliés par une barrière, la grange, la source, le pick-up et sa
  remorque, la maison (`ConstruireMaison` : PC, armoire, lit), la niche et la zone du chien, le matériel d'eau (voiture
  citerne, quad, cachés devant le magasin), la ville et ses bâtiments (`ConstruireVilleCarte`).
- **La carte principale** : plan en coordonnées « du plan » (x vers l'est, y vers le sud, 800 × 800, `Plan(px, py)`),
  lieux (`LieuCarte` : ferme de Stanley, ton terrain, terrains A à G à vendre, Beckwood, quartiers, domaines des Hill,
  Fox et Reed…), routes et pistes (`RoutesCarte`, `PistesCarte`), collines et mesas. Pièces :
  - `ReliefCarte.cs` : le terrain Unity de 2 km (`Genere/Carte/Relief.asset`, recalculé à chaque construction ; ses
    couches de sol sont gardées), replats sous les lieux, collines, pente du bord, montagnes enneigées ;
  - `ConstructeurRoutes.cs` (asphalte qui épouse le relief, meshes dans `Genere/Carte/Routes`) ;
  - `ConstructeurBeckwood.cs` (centre-ville : Main Street, 2nd Street, 1st/2nd Avenue, façades en prefabs
    `Ville/Commerce<style><travées>x<étages>`, enseignes ; la liste des commerces est dans `CommercesBeckwood`) ;
  - `ConstructeurQuartiers.cs` + `ConstructeurModelesQuartiers.cs` (route commerciale, résidentiel, équipements, zone
    industrielle, voie ferrée ; prefabs `Ville/…`) ;
  - `ConstructeurClans.cs` (domaines Hill, Reed, Fox, panneau « WE BUY RANCHES ») et `ConstructeurRanchHill.cs`
    (maquettes du ranch des Hill, sans script) ;
  - `ConstructeurChezStanley.cs` (la ferme de Stanley : maison avec PC, armoire et lit, clôture et barrière, petit
    poulailler et ses poules, source, Stanley) ;
  - `ConstructeurMeteo.cs`, `ConstructeurAmbiance.cs`, `ConstructeurNuages.cs`, `ConstructeurJourNuit.cs`.
- Autres scènes du projet : `Assets/Scenes/SampleScene.unity` (modèle Unity), les cartes du Cartographe
  (`Assets/Cartographe/Scenes/`).

## Commandes « créer un prefab » (aucune scène touchée)

« Créer le prefab de la chaise à bascule », « Créer le prefab de la cigarette », « Créer les prefabs des poules et
poulaillers », « Régénérer la musique du générique » (`Genere/Audio/Generique.wav`, guitare synthétisée par code).

## Migrations — modifier l'existant sans reconstruire

- Dossier `Editor/Migrations/`. Chaque migration se relance sans risque : ce qui est déjà fait est laissé tel quel.
  Le générateur n'en dépend pas : une migration jouée partout peut être supprimée.
- Outils (`OutilsScenes.cs`) : `ModifierScenesGenerees(titre, modifier)` (ouvre chaque scène générée, applique,
  enregistre seulement si quelque chose a changé, revient à la scène d'origine, écrit un bilan ; une erreur n'arrête
  pas les autres scènes), `ModifierPrefab(chemin, modifier)`, `MettreDeCote(ancien)` (un panneau remplacé est caché et
  renommé « (ancienne version) », pas détruit).
- Outils des PNJ (`OutilsPnj.cs`) : `RoleDuPnj<T>` (le rôle est ajouté au **prefab** du PNJ s'il n'y est pas),
  `AjouterAuPrefab`, `EtalDuPnj`, `CopierValeursReglees` (ne recopie que les valeurs vraiment réglées), `Rediriger`
  (tout ce qui pointait vers l'ancien pointe vers le nouveau), `DonnerHorairesAuxCommercants`.
- **Deux commandes regroupent tout** (`ToutMettreAJour.cs`) :
  - « Ranch > Mettre à jour les prefabs et les scènes » : graines et mangeoires, remplissage de la mangeoire,
    abreuvoirs des poules (+ versement), ramassage des œufs, barrières, coffres et pancartes des poulaillers et des
    pâturages, armoire de la maison, visage de l'ouvrier, jour et nuit, horaires, boucher, ouvrier, doublons du joueur ;
  - « Ranch > Mettre à jour la carte ouverte » : poussière du désert, repères des clans.
- Migrations à lancer à la main (scène ouverte) : « Bêtes sauvages : case à cocher (bac à sable) », « Carrière et
  cheval (bac à sable) », « Lasso (prefab, et posé dans le bac à sable) », « Nuages, collines et herbe », « Colline des
  Hill (terrain E déplacé) », « Ranch des Hill (maquettes…) », « Montagnes découpées et ombres lointaines »,
  « Cigarette : placement et fumée améliorés », « Ambiance de la carte (ciel, brume, sol, herbe) ».
- Pour qu'une nouveauté arrive dans les scènes existantes : l'ajouter au générateur (pour les prochaines
  constructions) **et** écrire une migration (pour les scènes et prefabs déjà là), branchée dans `MettreToutAJour` si
  elle doit être jouée partout.

## Autres outils de l'éditeur

- « Ranch > Effacer les sauvegardes ».
- « Ranch > Débogage > Qu'est-ce qui bouche la vue ? » (`DiagnosticCamera` : en Play, liste ce qui est visible à moins
  d'un mètre de la caméra).
- « Ranch > Interface dans la vue Scene » (`InterfaceCacheeDansScene`).
- `ReglagesRanchEditeur` (volets de l'inspecteur des réglages), `RepereCarteEditeur` (repères dans la vue Scene).

## Règles de Benjamin pour les générateurs

- Ne jamais écraser ce qu'il a réglé ; ne pas recréer un prefab ou un asset de réglages sans le lui demander ; quand un
  changement exige une reconstruction, le dire et rappeler ce qui sera perdu.
- Toute commande qui reconstruit une scène doit garder ses réglages (comme « Construire le tutoriel »).
- Un nouveau modèle va toujours en prefab dans `Assets/Ranch/Prefabs/<Domaine>`.
- La position d'un objet tenu ou imbriqué se règle sur son propre script, pas en surcharge de prefab imbriqué.

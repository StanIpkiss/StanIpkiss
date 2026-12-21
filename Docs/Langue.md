# Langue : français et anglais

Dossier : `Assets/Ranch/Scripts/Commun/Langue.cs`, table `Assets/Ranch/Resources/Traductions/anglais.txt`.
Relu le 2026-12-21 (vérification par l'agent `traductions` : 131 répliques de dialogues ajoutées, modèle `à {0}` retiré car il cassait « à la bâche », lignes d'aide mortes et formats retirés ; vérifier avec `/verifier-traductions`) ; 2026-11-17 (audit : textes d'aide retirés de la table, doublons « Clan des … » enlevés, « Caractéristiques » → Features) ; avant : 2026-11-05.

## Le principe

Le jeu s'écrit toujours **en français** (code, scènes, prefabs) ; on traduit **au moment d'afficher**, jamais à la source. Une réplique
retouchée dans une scène reste donc la clé de sa traduction, et ce qui lit le texte pour décider reste en français (`Recipient.Feminin`,
`motDeLaBagarre`, `Employe`…).

- **Choisir** : boutons Français / English en haut du menu [F10] (`ChoixLangue`, dans `OutilsMenusDebug.cs`), Bac à sable et tutoriel de Stanley
  seulement. Le choix est gardé dans `PlayerPrefs` (« Ranch.Langue ») et vaut donc aussi pour les autres scènes.
- **Afficher** : `Langue.T(texte)`. Tous les `.text =` de l'interface passent par là, comme les libellés des menus IMGUI.
  **Tout nouveau texte visible doit y passer**, et sa traduction s'ajoute à la table.
- **Textes des scènes** (enseignes, boutons) : `Langue` les parcourt à chaque scène chargée et à chaque changement de langue
  (`RetraduireTextes`, objets cachés compris). Les textes déjà affichés repartent du français grâce à la table inverse.

## La table

Une ligne par texte : `français => anglais`. Elle se modifie sans toucher au code.

- `{0}`, `{1}`… : les parties variables, traduites à leur tour si elles sont dans la table (« {0} posé » + « Seau » = « Bucket placed »).
  Un modèle à trous peut les ranger autrement en anglais.
- Pas besoin de lister les textes assemblés : `Langue` les découpe par lignes, par balises (`<b>`…) et sur « · », puis traduit chaque morceau.
  Une majuscule de début est gérée (« Le cheval » utilise « le cheval »).
- L'ordre de recherche : texte exact, modèle précis (5 caractères fixes ou plus), découpage, majuscule, modèle très court (`{0} : {1}`).
- **Retiré le 2026-12-21** : `à {0} => {0}'s` (il traduisait « à la bâche » en « la bâche's ») : ne pas le remettre.
- **Attention** : un modèle à 5 caractères fixes passe avant le découpage. `{0} sur {1}` traduirait « Poser la corde sur la selle » en « … out of … » : garder assez de texte fixe (essai du 2026-11-05, retiré avant de servir).

**Texte oublié** : il reste en français et, dans l'éditeur, s'ajoute à `Logs/Verification/traductions_manquantes.txt`. Il suffit d'ajouter ces lignes à la table.
Ce journal ne voit que les écrans ouverts en jeu. Une vérification complète compare aussi la table aux chaînes du code et aux textes des scènes, prefabs et assets, **surcharges de prefab comprises** (`propertyPath`).

**Doublons** : une clé écrite deux fois, c'est la dernière qui gagne (« Clan des Hill » l'était, avec deux traductions) : une seule ligne par clé.

**Mots identiques** : un mot qui s'écrit pareil dans les deux langues se lit comme un oubli (« Fatigue » est devenu « Tiredness » pour ça). Restent identiques, exprès : Trot, Sprint, Lasso, Cigarette, Excellent (et excellent), Muscle, Transport, Contacts, Garage, Signature, Bar, Clans, Beckwood, et les lettres de la boussole (N, NE, E, SE, S, SW, W, NW : la boussole est en lettres anglaises dans les deux langues). Un format sans mot (`{0} kg`, `{0} × {1}`) ne s'écrit pas dans la table : il resterait identique.

## Ce qui n'est pas traduit, exprès

- Les textes `Decrire` : ils ne s'affichent plus (`AfficherInvite` ignore son texte, règle « aucun texte d'aide »).
- Le signalement [F11], écrit pour Benjamin et Claude ; les journaux du `PlaytestTracker` ; la console.
- Les enseignes déjà en anglais (BECKWOOD, SALOON, HILL RANCH…), les noms de bêtes et de personnes, le nom d'un poulailler (`Poulailler1`).
- `€` et le format des nombres (la virgule, les heures 24 h).

## À savoir

- Les touches sont physiques (`wKey` = Z en AZERTY) : la langue ne les change pas.
- Le menu [F10] n'existe que dans le Bac à sable et le tutoriel : ailleurs, la langue choisie s'applique mais ne se change pas.
- Pas encore fait : un vrai réglage de langue pour le joueur (il n'y a pas encore de menu d'options), et les textes dessinés dans des textures, s'il y en a.

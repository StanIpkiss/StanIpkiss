# Banc d'essai : scénarios joués dans Unity, avec mesures et images

Relu le 2026-11-12 (fiche allégée : historique retiré).

**Règle du projet (2026-11-04) : on ne lance plus de banc d'essai.** Benjamin teste en jeu, là où il joue. Le banc seulement **s'il le
redemande**. Ce qui suit sert dans ce cas-là. Ne jamais lui demander de fermer son éditeur.

Le banc vérifie **une chose précise** : un scénario joue la situation dans une vraie partie Unity (physique, vraies touches simulées), prend des
images, mesure des valeurs et écrit un rapport.

## Lancer dans l'éditeur de Benjamin (mode normal)

```powershell
.\Tools\Test\lancer-dans-editeur.ps1 -Scenarios JoueurCorps   # dans SON Unity ouvert, sa scène ouverte
```

- Benjamin coche une fois « Ranch > Tests > Laisser Claude lancer les essais ici » (`Editor/Tests/EssaisDansEditeur.cs`) ; sans la case, la
  demande est refusée (`Logs/Tests/etat_editeur.txt`).
- Le script écrit `Logs/Tests/demande_editeur.txt` ; l'éditeur la prend hors Play et hors compilation, lance le banc dans la scène ouverte
  (rien n'est perdu ; `ChargerScene` ne recharge pas une scène déjà ouverte), puis quitte le Play. Rapport dans `Logs/Tests/derniere/`.
- Avant chaque essai : `AssetDatabase.Refresh`, puis `VerificateurProjet.VerifierSceneOuverte` (`Logs/Verification/rapport.txt` : un lien
  cassé y explique souvent un échec).
- **Refuse un essai sur du vieux code** : si les scripts ne compilent pas (`EditorUtility.scriptCompilationFailed`), les erreurs vont dans
  `etat_editeur.txt`, le script sort avec le code 2 ; un rapport plus vieux que la demande est refusé.
- **Sans le focus** : pendant l'essai, `Application.runInBackground` et `QueuePlayerLoopUpdate` font avancer le jeu sans clic ; remis comme
  avant à la fin (`SessionState`).
- Une seule demande à la fois : deux sessions en même temps s'écrasent (relancer).
- `EssaisDansEditeur.Lancer(noms)` : lancer depuis un bouton de l'éditeur (atelier de prise en main).

## Lancer dans le miroir (seulement si Benjamin le demande)

```powershell
.\Tools\Test\lancer-tests.ps1                          # tous les scénarios
.\Tools\Test\lancer-tests.ps1 -Scenarios ChevalChute   # un seul (ou A,B)
.\Tools\Test\lancer-tests.ps1 -Scenarios X -Avant Ranch.Editeur.ConstructeurScene.Methode   # joue d'abord une méthode, dans le miroir
```

- Copie `Assets`, `Packages`, `ProjectSettings` dans `C:\Users\benja\DontTouchMyRanch_Banc` (sa propre `Library`) et lance Unity en batch ;
  l'original n'est jamais modifié (sauf `Logs\Tests\derniere\`). 15 à 20 s par scénario ; code de sortie 0 = tout réussi.
- `-Dossier` : dans le projet d'origine (éditeur fermé seulement). `-DelaiMax` (420 s) : garde-fou. Sans compilation : erreurs de
  `Logs\banc_unity.log` du miroir.
- Limite : le miroir partage sauvegardes et préférences mais n'a pas vu un défaut que Benjamin voyait en jouant ; d'où le lancement dans son éditeur.
- Le lanceur prépare d'abord les modèles que l'éditeur crée seul au chargement (`AjoutModeleJoueur.PreparerSiBesoin`).

## Résultat et nettoyage

- `Logs\Tests\derniere\rapport.txt` : OK/ÉCHEC par scénario, vérifications ratées, mesures (min, max, dernière). Les notes (`Note`) sont dans
  `<Scénario>\rapport.txt`. Images `<Scénario>\<étiquette>_<caméra>_t<temps>.png`, `mesure_*.csv`. Dossier vidé à chaque lancement.
- En fin de travail : `Tools\Test\nettoyer-captures.ps1` (jamais les références, textures ni images de Benjamin).

## Écrire un scénario

Un fichier dans `Assets/Ranch/Scripts/Test/Scenarios/` (sous `#if UNITY_EDITOR`, namespace `Ranch.Tests`), une classe qui hérite de
`Scenario` (constructeur par défaut, non imbriquée, sinon ignorée) ; le banc la trouve seul. Un scénario peut en dériver un autre en changeant
une propriété (`ChevalChuteBiais : ChevalChute`).

```csharp
public class MonScenario : Scenario
{
    public override string Description => "ce qui est vérifié";
    public override float DureeMax => 30f;
    public override IEnumerator Jouer(Banc banc)
    {
        banc.Sol();
        var objet = banc.Poser("Cheval", new Vector3(0, 0.05f, 0));   // un prefab du jeu, par son nom
        banc.CameraSuit("profil", objet.transform, new Vector3(7, 1.8f, 0), 1.3f, 35f);
        yield return banc.Attendre(1f);
        banc.Capturer("repos");
        banc.Mesurer("vitesse", ...);
        banc.Verifier(condition, "ce qui doit être vrai");
    }
}
```

Outils (`Scripts/Test/Banc.cs`) : `Sol`, `Boite`, `Poser`, `Placer`, `ChargerScene`, `Camera`, `CameraSuit`, `Capturer`, `Mesurer` /
`Derniere` / `Maximum` / `Minimum`, `Verifier`, `Note`, `Attendre`, `AttendreJusqua`, `Suivre` / `Trace` / `GlissementDesAppuis`, `Touche` /
`Appuyer` / `LacherLesTouches` (nouvel Input System), `Banc.Arene` (zone loin du décor dans une vraie scène).

## Scénarios existants (`Scripts/Test/Scenarios/`)

- Banc et outils : `BancSmoke` (le banc lui-même ; suppose un monde vide), `OutilSignalement` (F11), `InterfaceOrpheline` (panneaux d'interface
  affichés sans MenuPnj, après suppression de bâtiments ou PNJ).
- Joueur : `JoueurModele`, `JoueurCorps`, `JoueurApparition`, `JoueurObjets` (tous les objets tenus : seulement si l'on touche à la partie
  commune des mains) et ses ciblés `JoueurLasso`, `JoueurSeau`, `JoueurCigarette`, `JoueurPoule` (à lancer d'abord).
- Cheval, allures et chute : `ChevalAllures`, `ChevalChute`, `ChevalChuteBiais`, `ChevalEndurance`, `ChevalMorphologies`, `ChevalGlisseRetour`.
- Sabots : `ChevalSabots`, `ChevalSabotsFoulees`, `ChevalSabotsChute`, `ChevalSabotsVolume`, `ChevalSabotsBalade`, `PisteSols`, `PisteSolsMonte`,
  `EcurieSol` (l'allée doit sonner Béton).
- Crinière et pelage : `ChevalCriniere`, `ChevalCriniereSansPhysique`, `ChevalCriniereRepos`, `ChevalCriniereScene`, `ChevalCriniereLod`,
  `ChevalPelage`, `ChevalPelageVisible`, `ChevalPelageScene` (à lancer après chaque export du cheval), `ChevalBrossage`, `ChevalBrossageDuree`.
- Vie du cheval : `ChevalBalade`, `ChevalBroute`, `ChevalBrouteCarte`, `ChevalBoxMange`, `ChevalBoxVieLibre`, `CouProceduralPortee` (essai commun
  de l'animation procédurale : calcule `porteeAuSol` / `porteeParMetre`).
- Mini-jeux et approche : `LicolCheval`, `LicolVisee`, `LongeCheval`, `LongeBox`, `LongeReprise`, `LassoCouCheval`, `ChevalSauvageRond`,
  `ChevalRodeo`, `ChevauxAchetes`.
- Interface : `RoueEtatCheval`, `JaugesMontureCheval` (aucun texte d'aide à l'écran), `PancartesScene`.
- Maisons : `MaisonsImport`, `MaisonsCollisions`, `MaisonsCouleurs`, `MaisonsLits`, `MaisonsOuvertures`, `VitrineMaisons`.

Le détail de ce que vérifie chacun est dans sa `Description` et en tête de son fichier.

## Pièges

- **Claviers simulés accumulés** : un appareil ajouté survit au Play ; `Banc.RetirerClaviersDuBanc` les retire au début et à la fin (sinon
  « Control count per binding cannot exceed byte.MaxValue=255 »).
- Touches simulées en batch : `backgroundBehavior = IgnoreFocus` le temps de l'essai. Relâcher une touche : la remettre à 0 explicitement.
- Un CharacterController repose à sa marge (`skinWidth`) : mesurer la hauteur d'un pied par rapport au sol vu par le modèle.
- Un objet de scène réutilisé peut être tourné (cheval de `BacASable` à 90°) : le replacer en coupant son `CharacterController`.
- Un scénario avec un joueur charge la vraie scène (`ChargerScene("Assets/Ranch/Scenes/BacASable.unity")`) : le prefab Joueur seul plante.
- **Le banc charge la partie sauvegardée de Benjamin** : retirer ce qui dépend de la partie plutôt que supposer un état.
- Un obstacle de test doit ressembler au vrai (un mur plein cachait le défaut des clôtures à lisses).
- Tester un état **pendant** qu'il dure, pas après.
- Mise au point du ragdoll : variable d'environnement `CHUTE_ESSAI` (`sansjoint`, `sanscollider`, `librejoint`, lue par `ChuteCheval`) ; vide en jeu.

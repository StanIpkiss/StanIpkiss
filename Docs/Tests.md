# Banc d'essai : tester un script ou un comportement sans fermer Unity

Relu le 2026-10-26. Sert à vérifier **une chose précise** (une allure, une chute, un achat...) : un scénario joue la situation dans une vraie partie Unity (physique, vraies touches simulées), prend des images depuis des caméras posées par le scénario, mesure des valeurs et écrit un rapport. L'éditeur de Benjamin peut rester ouvert.

## Lancer — dans l'éditeur de Benjamin (mode normal depuis le 2026-10-26)

```powershell
.\Tools\Test\lancer-dans-editeur.ps1 -Scenarios JoueurCorps   # joué dans SON Unity ouvert, sa scène ouverte
```

- Benjamin coche une fois « Ranch > Tests > Laisser Claude lancer les essais ici » (`Editor/Tests/EssaisDansEditeur.cs`, gardé par machine). Sans la case : la demande est refusée (`Logs/Tests/etat_editeur.txt`).
- Le script écrit `Logs/Tests/demande_editeur.txt` ; l'éditeur la prend dès qu'il n'est ni en mode Play ni en compilation, lance le banc dans la scène ouverte (pas de nouvelle scène : rien n'est perdu ; `ChargerScene` ne recharge pas une scène déjà ouverte, on teste ce qu'il a en mémoire), puis quitte le mode Play. Rapport dans `Logs/Tests/derniere/`.
- Avant chaque essai, la vérification de la scène ouverte (`VerificateurProjet`, voir `Outils.md`) écrit `Logs/Verification/rapport.txt` : un lien cassé y explique souvent un échec. `EssaisDansEditeur.Lancer(noms)` lance un essai depuis un bouton de l'éditeur (atelier de prise en main).
- Une seule demande à la fois : une autre session qui lance un essai en même temps écrase la demande et le rapport (vu le 2026-10-26) ; relancer.
- Unity ne travaille presque plus quand sa fenêtre n'est pas au premier plan : le script la met devant (`AppActivate`). Avant de lancer, l'éditeur rafraîchit et compile (`AssetDatabase.Refresh`) : une compilation pendant la partie (réglage « recompiler et continuer ») coupait le banc.
- Pourquoi : le miroir teste les fichiers enregistrés dans un deuxième Unity qui partage les sauvegardes et préférences de Benjamin ; il n'a pas vu un défaut que Benjamin voyait en jouant (l'Animator du joueur qui perdait ses paramètres).

## Lancer — dans le miroir (seulement si Benjamin le demande)

```powershell
.\Tools\Test\lancer-tests.ps1                          # tous les scénarios
.\Tools\Test\lancer-tests.ps1 -Scenarios ChevalChute   # un seul (ou une liste : A,B)
.\Tools\Test\lancer-tests.ps1 -Scenarios JoueurCorps -Avant Ranch.Editeur.ConstructeurScene.MettreCorpsDansLeJoueur
                                                       # joue d'abord une migration, dans le miroir seulement
```

- Dure 15 à 20 s par scénario. Code de sortie 0 = tout réussi.
- **Pourquoi l'éditeur peut rester ouvert** : Unity refuse deux instances sur un même projet. Le script copie donc `Assets`, `Packages` et `ProjectSettings` dans un **miroir** `C:\Users\benja\DontTouchMyRanch_Banc` (avec sa propre `Library`, copiée une fois : 2 Go) et lance Unity en batch là-bas. Sens unique : l'original n'est jamais modifié, sauf `Logs\Tests\derniere\` où revient le rapport.
- `-Dossier` : lance directement dans le projet d'origine (seulement si l'éditeur est fermé).
- `-DelaiMax` (420 s par défaut) : garde-fou, Unity du miroir est arrêté au-delà.
- Si le projet ne compile pas : pas de rapport, le script affiche les erreurs du journal (`Logs\banc_unity.log` du miroir).

## Résultat

`Logs\Tests\derniere\rapport.txt` : une ligne OK/ÉCHEC par scénario, les vérifications ratées, les mesures (min, max, dernière), les notes. À côté : `<Scénario>\<étiquette>_<caméra>_t<temps>.png` (images) et `mesure_*.csv`. Ce dossier est vidé à chaque lancement : jamais un vieux rapport pris pour le nouveau.

## Nettoyer

Les captures prennent de la place : `Tools\Test\nettoyer-captures.ps1` les supprime (Logs des tests de l'original et du miroir, dossier temporaire de Claude ; jamais les références, textures ni images collées par Benjamin). À lancer en fin de travail.

## Écrire un scénario

Un fichier dans `Assets/Ranch/Scripts/Test/Scenarios/` (tout est sous `#if UNITY_EDITOR`, namespace `Ranch.Tests`), une classe qui hérite de `Scenario` ; le banc la trouve tout seul.

```csharp
public class MonScenario : Scenario
{
    public override string Description => "ce qui est vérifié";
    public override float DureeMax => 30f;
    public override IEnumerator Jouer(Banc banc)
    {
        banc.Sol();                                   // un sol, le monde est vide
        var objet = banc.Poser("Cheval", new Vector3(0, 0.05f, 0));   // un prefab du jeu, par son nom
        banc.CameraSuit("profil", objet.transform, new Vector3(7, 1.8f, 0), 1.3f, 35f);
        yield return banc.Attendre(1f);
        banc.Capturer("repos");
        banc.Mesurer("vitesse", ...);                 // séries chiffrées (min/max/dernière + csv)
        banc.Verifier(condition, "ce qui doit être vrai");
    }
}
```

Outils du banc (`Banc.cs`) : `Sol`, `Boite`, `Poser`, `ChargerScene` (une vraie scène du jeu), `Camera`, `CameraSuit`, `Capturer`, `Mesurer` / `Derniere` / `Maximum` / `Minimum`, `Verifier`, `Note`, `Attendre`, `AttendreJusqua(condition, max, quoi)`, `Suivre` / `Trace` / `GlissementDesAppuis` (un sabot posé glisse-t-il ?), `Touche` / `Appuyer` / `LacherLesTouches` (vraies touches du nouvel Input System), `Banc.Arene` (zone d'essai loin du décor quand on charge une vraie scène).

Scénarios existants : `BancSmoke` (le banc lui-même : si lui échoue, le problème n'est pas dans le jeu ; il suppose un monde vide : dans l'éditeur de Benjamin, sa scène ouverte, le cube peut tomber sur un objet — 0,60 m le 2026-10-26), `OutilSignalement` (la touche F11 : jeu figé, image et état écrits, jeu qui repart), `ChevalAllures` (pas/trot/galop : bon état du contrôleur, glissement des sabots), `ChevalSabots` (bruit des sabots avec les coups de Benjamin : sol reconnu sur des bandes et un terrain peint créé par le scénario, un appui et un coup par sabot et par foulée, allure annoncée ; l'AudioListener du joueur est coupé, une oreille suit le cheval) et `ChevalSabotsFoulees` (la même chose avec des foulées entières fabriquées par le scénario : calage sur l'animation), `ChevalSabotsChute` (les sabots sonnent encore après une chute et la remontée ; dérivé de `ChevalChute` par ses crochets `AvantGalop` / `ApresRemontee`), `ChevalSabotsVolume` (ce qui sort vraiment de l'oreille : crête en dB, en selle et à pied de 2 à 15 m, avec les sons de Benjamin ; relève la sourdine de l'éditeur), `ChevalSabotsBalade` (monté avec les vraies touches : marche, virages, galop, freinage, arrêt, demi-tour, recul, trot ; aucun doublon : deux coups à moins de 80 ms, un même sabot à moins de 0,25 s), `ChevalChute` et `ChevalChuteBiais` (galop contre une vraie clôture à lisses, de face puis à 40° : chute, cavalier projeté, ragdoll raisonnable et qui ne passe pas dans la clôture, relevage, remontée). Un scénario peut en dériver un autre en changeant une propriété (ici `Lacet`). `JoueurModele` (le modèle animé du joueur : Avatar Humanoid, taille, sens, clips sans pied sous le sol, quarts de tour de ±90°). `JoueurObjets` (tous les objets tenus, à lancer seulement si l'on touche à la partie commune des mains) et ses scénarios ciblés `JoueurLasso`, `JoueurCigarette`, `JoueurPoule` (un objet : ceux-là d'abord, règle 2). `JoueurCorps` (le corps dans le prefab Joueur : états de l'Animator par allure, glissement des pieds posés, caméra par rapport à la tête, vue en baissant les yeux ; demande `-Avant ...MettreCorpsDansLeJoueur` tant que la migration n'est pas passée chez Benjamin). Avant le mode Jeu, le lanceur met en place les modèles que l'éditeur crée seul au chargement (`AjoutModeleJoueur.PreparerSiBesoin`) : en batch, leur `delayCall` ne passe pas à temps.

## Pièges déjà rencontrés

- **Claviers simulés accumulés** (2026-10-26) : le banc ajoutait un clavier (« Clavier du banc ») à chaque essai sans le retirer ; dans l'éditeur, un
  appareil ajouté survit à la sortie du mode Play. Après une centaine d'essais : « NotSupportedException: Control count per binding cannot exceed
  byte.MaxValue=255 » (actions de l'interface, `DefaultInputActions`), un essai interrompu. Maintenant `Banc.RetirerClaviersDuBanc` les retire au début
  et à la fin de chaque essai (le rapport note les claviers branchés avant / après).

- Les touches simulées ne passent pas en batch sans `backgroundBehavior = IgnoreFocus` : le lanceur le règle le temps de l'essai puis le restaure.
- Relâcher une touche (`Touche(k, false)`, `LacherLesTouches`) : l'événement part de l'état actuel du clavier, la touche doit y être remise à 0 explicitement (corrigé le 2026-10-26 : avant, une touche relâchée restait enfoncée).
- Un CharacterController repose à sa marge (`skinWidth`) au-dessus du sol : mesurer une hauteur de pied par rapport au sol vu par le modèle, pas à 0.
- Un objet de scène réutilisé peut avoir une rotation quelconque (le cheval de `BacASable` est tourné de 90°) : le replacer avec `Deplacer` (couper le `CharacterController` le temps du déplacement).
- Un scénario avec un joueur doit charger la vraie scène (`ChargerScene("Assets/Ranch/BacASable.unity")`) : le prefab Joueur seul, dans une scène vide, plante (`InventaireJoueur`, `InterfaceJeu`).
- **Le banc charge la partie sauvegardée de Benjamin** (même dossier de sauvegarde) : un cheval de la scène peut être non débourré selon ce qu'il a joué, donc ne pas se laisser monter. Le scénario retire ce qui dépend de la partie (ex. le composant `Debourrage`) plutôt que de supposer un état.
- Un obstacle de test doit ressembler à l'obstacle réel : un mur plein cachait le défaut des clôtures à lisses.
- Les notes (`Note`) sont dans `<Scénario>
apport.txt`, pas dans le résumé.
- Tester un état **pendant** qu'il dure, pas après : le joueur éjecté reprend son corps à la fin de la chute.
- Une classe de scénario sans constructeur par défaut ou imbriquée est ignorée.
- Réglage de mise au point : la variable d'environnement `CHUTE_ESSAI` (`sansjoint`, `sanscollider`, `librejoint`) isole une cause dans le ragdoll ; vide en jeu.

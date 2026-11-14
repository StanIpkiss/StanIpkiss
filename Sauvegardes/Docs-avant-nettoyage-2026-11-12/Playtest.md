# Playtest : le suivi de partie

Script : `Assets/Ranch/Scripts/Systeme/PlaytestTracker.cs` (`PlaytestTracker`, et les classes de données `SessionPlaytest`,
`AchatPlaytest`, `GainPlaytest`). Relu le 2026-10-20 (création).

Un suivi de partie pour les playtests de la scène **BacASable** : il note l'argent de départ, l'argent dépensé et gagné
(par source), le temps réel et le temps de jeu, et chaque achat. Il ne change aucune règle du jeu : il est seulement
prévenu par quelques appels.

## Où il se pose
- Tout seul, quand la scène **BacASable** se charge (abonné à `SceneManager.sceneLoaded`). Singleton
  (`PlaytestTracker.Instance`), `DontDestroyOnLoad`. Ailleurs : l'ajouter à un objet de la scène.
- Sans tracker, les appels statiques `NoterAchat` / `NoterGain` ne font rien.

## Ce qu'il enregistre (`SessionPlaytest`)
`dateDebut`, `dateFin`, `scene`, `dureeReelleSecondes` (horloge réelle) et `dureeJeuSecondes` (`Time.time` : tient compte de
`Time.timeScale`), `argentDepart`, `argentActuel`, `totalDepense`, `totalGagne`, `gainsParSource` (liste source/montant),
`achats` : pour chacun `nom`, `quantite`, `prixUnitaire`, `total`, `minuteJeu` (minute de jeu depuis le début) et
`argentRestant` (le solde juste après l'achat).

## Les appels (rien d'autre n'a été changé dans la logique)
- `RegisterStartMoney(montant)` : au lancement (une image après le début, quand le solde est prêt).
- `RegisterPurchase(nom, quantité, prix)` / `PlaytestTracker.NoterAchat` : `MenuMagasin.Acheter` et `EnvoyerVers`
  (tous les achats des magasins : matériel, graines, foin, bêtes, poules, terrains, poulaillers…, un enregistrement par
  achat avec sa quantité) ; `Employe.Payer` (« Salaire : nom »).
- `RegisterEarning(montant, source)` / `PlaytestTracker.NoterGain` : `MenuMagasin.Acheter` pour les ventes (œufs…, source =
  nom du produit) ; `Acheteur.Vendre` (« Vente de vache », « Vente de taureau », « Vente de veau femelle/mâle »).
- Non suivis : le tutoriel (prêts, ventes imposées), `VenteParcelle` (ancien tutoriel).

## Sauvegarde
- `Application.persistentDataPath/Playtests/` : un JSON par partie (`playtest_AAAA-MM-JJ_HH-MM-SS.json`) et le CSV de ses
  achats (`…_achats.csv` : séparateur « ; », virgule décimale, UTF-8 avec BOM, pour Google Sheets).
- Écrit à chaque achat, toutes les 30 s (temps réel, même en pause) et à la fermeture (`OnApplicationQuit`). Une erreur
  d'écriture est signalée sans arrêter le jeu.
- Le chemin du dossier s'affiche dans la console au démarrage.

## Débogage
**[F9]** : résumé dans la console (argent de départ et actuel, dépensé, gagné par source, temps réel et de jeu, chaque achat
avec sa minute). Attention : [F9] passe aussi les étapes du tutoriel (scènes de tutoriel seulement : pas de conflit dans
le Bac à sable, où le tracker se pose seul).

## Le menu de partie ([F10])
Voir Systeme.md (« Les parties sauvegardées à la main ») : le menu montre ces statistiques pour la partie en cours et pour
chaque partie sauvegardée, et sauvegarde/charge la partie du jeu avec le composant `Sauvegarde`. `PlaytestTracker.Instantane()`
copie la session dans la sauvegarde ; `PlaytestTracker.Restaurer(session)` la reprend au chargement (durées comprises).

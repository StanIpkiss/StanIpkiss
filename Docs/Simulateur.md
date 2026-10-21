# Simulateur d'économie (outil de l'éditeur)

Dossier : `Assets/Ranch/Editor/Simulateur/` (namespace `Ranch.Editeur.Simulation`). Menu **Ranch > Simulateur
d'économie**. Paramètres : asset `ParametresSimulateur.asset` (créé par la fenêtre). Résultats : `Simulations/<date>/`
à la racine du projet (ignoré par git).
Écrit le 2026-10-16.

## À quoi il sert

Jouer des dizaines de parties sans joueur pour mesurer l'équilibrage : temps et argent pour chaque achat du plan,
revenus et dépenses par minute (par tranche de temps), temps passé à chaque tâche, bien-être des bêtes, ventes au
boucher et à l'abattoir. Plusieurs stratégies comparées, chacune jouée `partiesParStrategie` fois (durées des gestes
± `variationGestes`, sexe des veaux nés au hasard) → médiane, plus tôt, plus tard.

## Les fichiers

| Fichier | Rôle | Dépend de Unity |
|---|---|---|
| `ValeursJeu` | les valeurs du jeu (prix, contenances, réglages poule/bœuf, nourritures, paliers) ; défauts = ceux du code | non |
| `ParametresSimulation` | départ, durée des gestes, habitudes du joueur, stratégies (`Strategie`, `Achat`, `TypeAchat`) | attributs seulement |
| `Simulation` | le moteur (pas d'une seconde) et `Partie` (ce qui s'est passé) | non |
| `RapportSimulation` | joue tout (`JouerTout`), écrit `resume.md` + CSV (`Ecrire`) | non |
| `LectureValeurs` | remplit `ValeursJeu` depuis `ReglagesRanch`, les prefabs (SerializedObject, champs privés compris) et `Assets/Ranch/Nourritures` ; ce qui manque est listé | oui (éditeur) |
| `ParametresSimulateur` | l'asset qui garde `ParametresSimulation` | oui |
| `FenetreSimulateur` | la fenêtre : inspecteur des paramètres, « Lancer », résumé affiché, « Ouvrir les résultats » | oui |

Le moteur n'utilise pas Unity : on peut le compiler et le lancer dans un projet console (`dotnet`) avec des
attributs `Tooltip`/`Header`/`Min`/`Range` factices, pour le vérifier sans ouvrir l'éditeur.

## Le modèle

- **Poules** (mêmes règles que `Poule`) : soif et faim baissent, elles boivent dans l'abreuvoir du poulailler et
  mangent les graines de la mangeoire (`kgParMinute` de la poule en moyenne, par repas quand elles ont faim), pondent toutes les
  `minutesEntrePontes` quand elles sont bien nourries (nids pleins → par terre), santé par paliers de privation.
- **Bœufs** (mêmes règles que `Bovin`) : soif/faim, boire au bac (`eauParPointDeSoif` des réglages), brouter l'herbe
  puis le foin du râtelier (`FoinParPointDeFaim`, de `kgFoinParMinute`), prise de poids (`PoidsPris`, ×`multiplicateurCroissanceVeau`
  avant l'âge adulte), qualité d'élevage (jauges + note de la nourriture), santé, reproduction (vache + taureau
  adultes bien nourris, place dans le pâturage), herbe (usée par les bêtes, repousse sans bêtes).
- **Joueur et employés** : à chaque moment libre, la tâche la plus urgente (eau, graines, œufs, foin, ville, vendre
  ou acheter une bête, changer le troupeau de pâturage) ; elle dure le temps réglé (trajets + gestes + remplissages
  calculés avec les vraies contenances et vitesses) et son effet tombe à la fin. Ville : vend les œufs, rachète des
  graines (quand il en reste moins du tiers de `minutesDeGraines`), un stock de foin, le matériel du plan.
- **Vente** : boucher dès le meilleur palier encore possible (ou quand la fenêtre d'âge se referme), sinon abattoir
  quand la bête atteint `partPoidsAbattoir` de son poids max. Reproducteurs gardés selon la stratégie.
- **Journées** : `minutesParJour`, nuits sautées ; employés payés chaque matin et au travail selon leurs horaires.

## Pas simulé

Marcher dans les enclos, la difficulté des mini-jeux (durées fixes), horaires des commerces, évasions, foin gratuit
du tas de la ville, vente des poules, le chien, la voiture citerne pour autre chose que les abreuvoirs des pâturages.

## Ajouter un achat ou une mécanique

Un `TypeAchat` (à la fin), son nom dans `Achat.Nom`, son prix dans `Simulation.Prix`, son effet dans
`Simulation.Appliquer`, ses conditions dans `Simulation.Impossible` ; la valeur lue dans `LectureValeurs`.

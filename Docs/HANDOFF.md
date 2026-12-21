# Passation — 2026-12-21 (fusion avec GitHub finie, le but du jeu ; ensuite le lasso)

Dernier commit : la fusion avec GitHub (`git log -1 --oneline`), poussée ; dernier commit de jeu d'ici : `1594b06`. Pas encore commité : rien.

## En cours

**1. Le lasso** (Benjamin, 2026-12-20) : le modéliser dans Blender, « un truc réaliste », fait pour le jeu. Pas commencé. Prochaine action : lire `Docs/Objets.md` (Lasso) et lui demander son image de référence.

**2. Puis les textures** des deux remorques et du camion-citerne (`D:\Blender\Projects\MyRanch\Vehicules\source`).

## Codé, PAS encore vu en jeu

La liste complète, avec ses mots, est dans `EnCours.md`. Les plus récents :
- **Déchargement chez Sam** (bouton « DÉCHARGER CHEZ SAM ») : barrières qui s'ouvrent quand on approche, plus de dialogue après le paiement, portillon à l'arrière de l'enclos, radar de recul, arrière-boutique fermée au joueur.
- **Les nouveaux corps des bovins** avec : le lasso, la corde, la marque au fer, le van, boire et manger.
- **Croissance des bêtes** (scène d'essai, TOUT LANCER « la croissance des bêtes ») : couleurs éclaircies et balancement du cou à revoir ; tailles et âges à valider.
- **Le galop avec John en selle** : son essai ne montrait que le pas, à cru.

- **Arrivé de GitHub** (fait dans une autre session) : la ligne d'aide des magasins cachée, deux objectifs du tutoriel et la mission de la couvaison sans leur touche, 131 répliques traduites. Rien n'a été compilé ici après la fusion : regarder la console d'Unity au premier lancement.

## Validé en jeu (depuis la dernière passation)

- Rien dans cette conversation.
- Noté dans `EnCours.md` le 2026-12-20 : vitesse de marche et orientation des bovins quand ils tournent (« niquel »).
- Toujours valable, ne plus retoucher sans lui : la boucle pâturage → remorque, à pied et à cheval ; John visible en selle ; le son de la corde.

## Décisions de design prises (le détail est dans les fiches)

Dans cette conversation (`Vision.md`, `GameDesign.md`) :
- **Le but : devenir le plus gros fournisseur.** Remplace « contrôler Beckwood ».
- **La fin du jeu n'est pas trouvée** (« par la suite je verrai ») : question ouverte, ne rien inventer.
- `Vision.md` = la vision d'ensemble ; `GameDesign.md` = le détail (organisation proposée par Claude, pas contestée).

Arrivées par la fusion (`Vision.md`, 2026-12-21) :
- Le jeu en une phrase : « créer un empire et le protéger ».
- Trois piliers : construire, vendre, protéger. Corrompre n'en est plus un.
- Pas un jeu fait de plein de missions ; John, Stanley et la dette sont un contexte.
- Clans en réflexion : pour l'instant, on se concentre sur les Hill.

Refusé, ne pas reproposer :
- Clic maintenu pour calmer la bête ; bête trop violente ; sons fabriqués par code.
- Plusieurs bêtes au lasso à la fois ; relancer le lasso.
- Une bête pas choisie qui monte seule ; une rampe qui se ferme seule ; changer des réglages ou des stats sans qu'il le demande.

## À régler plus tard (noté par Benjamin)

« On verra le moment voulu », ne rien coder avant :
- Le lasso : John l'a-t-il dès le départ ? Aujourd'hui non, et sans lui aucune bête ne se déplace. 120 $ : « un peu excessif ».
- Les pâturages : comment ils s'adaptent aux terrains (le niveau 1 avec les poulaillers).
- La progression en général.

Reste à faire :
- Deux textes de la fiche des poules montrent encore une touche ([G], [E]) : `Poule.cs`, propriété `Ponte` (repéré par Claude, contraire à la règle « aucun texte d'aide »).
- À cheval : les rênes dans la main gauche, puis voir John monter et descendre.
- La vraie selle : Benjamin la modélisera ; les jambes se recalent seules sur sa largeur.
- **Pas sauvegardé** : les bêtes choisies, la place et la porte de la remorque. Dit à Benjamin, pas tranché.
- Le grand van à 4 places (à valider ou retirer), l'entretien des bêtes, le reste de `EnCours.md` à trier avec lui.

## Pièges

- La scène d'essai est **générée** : changer `SceneEssaiNegociation.cs` et monter `VersionNegociation`, jamais la scène à la main.
- Unity garde les anciens réglages : pour changer une valeur par défaut déjà compilée, renommer le champ de `ReglagesRanch`.
- Essayer la boucle : « Ranch > Outils et debug » > « Mettre les bêtes dans la remorque », boutons À PIED / À CHEVAL. [F3] : voir John de l'extérieur.
- Lire les journaux avant de corriger (`Logs/Tests/`) : `troupeau.txt` (bêtes, clics, corde), `cavalier.txt` (John en selle).

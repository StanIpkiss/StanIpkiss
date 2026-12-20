# Passation : session du 2026-12-20 (du pâturage à la remorque, le lasso, John en selle)

**Tout le code est commité** (`8317ef6`, pas poussé) ; seules `EnCours.md` et cette fiche ont changé depuis. Ne commiter que si Benjamin le demande.
Passation d'avant : `Sauvegardes/HANDOFF-avant-2026-12-20.md`.

## PROCHAINE SESSION (Benjamin, 2026-12-20) : le lasso, puis les textures des remorques
1. **Le lasso** : le modéliser dans Blender, « un truc réaliste », fait pour le jeu. Lire `Docs/Objets.md` (Lasso) ; lui demander son image de référence.
2. **Les textures** des deux remorques et du camion-citerne (`D:\Blender\Projects\MyRanch\Vehicules\source`).
Fait depuis, **pas commité** : déchargement chez Sam, vrais bovins de Blender dans tout le jeu (`Docs/Animaux.md`). Pas essayés avec ces corps : lasso, corde, marque au fer, van.

## Avant : l'arrivée chez l'acheteur (codée, voir EnCours.md)
Faire descendre les bêtes de la remorque et les vendre, aussi agréable que le chargement. Proposé par moi, accepté comme prochaine étape ;
**rien n'est décidé sur la forme** : partir de ce qu'il ressent en jeu, ne rien inventer, lui demander avant d'ajouter une mécanique.
- Ce qui existe : le bouton dans le van (toutes descendre / une), l'enclos de vente, le quai de livraison (à l'essai), l'écran de négociation.
  Lire `Docs/Vehicules.md` (remorque, quai) et `Docs/NegociationBoucherie.md`.

## VALIDÉ en jeu le 2026-12-20 (« c'est parfait, il y a tout qui marche ») : ne plus retoucher sans lui
La boucle, à pied ET à cheval :
1. **Lasso** sur une bête : elle se débat dès la prise. **3 clics** gauches la calment (jamais un clic à maintenir) ; aucun clic pendant 6 s :
   elle se libère et s'en va. Clic droit : la lâcher.
2. **Calmée, le menu s'ouvre tout seul** : « Choisir cette bête », « Reproduire », « Lâcher le lasso ». Pas de menu pendant la lutte.
3. **Choisie, on la pousse** vers la remorque ; John agite les mains (les deux à pied, la droite à cheval).
4. À 2 ou 3 m de la rampe, **elle monte seule**. La porte, c'est toujours le joueur qui l'ouvre et la ferme.
- **Plus aucune interaction avec une vache ou un taureau sans le lasso.** La corde retient le joueur (7,5 m à pied, 16 m au plus à cheval).
- **John est visible en selle** : pose calculée dans Unity, pas d'animation Blender.

Code : `BovinTire` (la lutte), `CordeTendue` (la corde qui retient, l'écran secoué), `LassoTraction` (mains et corde), `TroupeauChoisi` / `BovinChoisie`
(pousser), `CorpsJoueurAgite`, `CorpsJoueurSelle`. Détail : `Docs/Animaux.md`, `Docs/Joueur.md`.

## Refusé : ne pas reproposer
- Clic maintenu pour calmer la bête ; bête trop violente ; les sons fabriqués par code (la corde du lasso a maintenant un vrai enregistrement, VALIDÉ le 2026-12-20 : « nickel »).
- Plusieurs bêtes au lasso à la fois, relancer le lasso, la corde au-dessus de la tête.
- Une bête pas choisie qui monte seule ; une rampe qui se ferme seule ; changer des réglages ou des stats sans qu'il le demande.

## Ouvert : « on verra le moment voulu », ne rien coder avant
- **Le lasso** : John l'a-t-il dès le départ ? Aujourd'hui non, et sans lui aucune bête ne se déplace. 120 $ : « un peu excessif ».
- **Les pâturages** : comment ils s'adaptent aux terrains (le problème du pâturage niveau 1 avec les poulaillers).
- La progression en général.

## Reste à faire, plus tard
- À cheval : les rênes dans la main gauche, puis voir John monter et descendre.
- La vraie selle : Benjamin la modélisera (les cubes sont normaux) ; les jambes se recalent seules sur sa largeur.
- **Pas sauvegardé** : les bêtes choisies, la place et la porte de la remorque. Dit à Benjamin, pas encore tranché.
- Pas vérifié : le galop avec John en selle (le journal de son premier essai ne montre que le pas, à cru).
- D'avant, sans nouvelle : l'entretien des bêtes, le grand van à 4 places (à valider ou retirer), le reste de `EnCours.md` à trier avec lui.

## Pour travailler
- **Essayer** : « Ranch > Outils et debug » > « Mettre les bêtes dans la remorque », boutons À PIED / À CHEVAL. [F3] : voir John de l'extérieur.
- **Journaux** (`Logs/Tests/`) : `troupeau.txt` (bêtes, clics, corde), `cavalier.txt` (John en selle). Les lire avant de corriger : ils ont montré
  les vraies causes (une bête choisie avant d'avoir résisté ; 30 clics comptés mais chacun relançait la fin).
- La scène d'essai est **générée** : changer `SceneEssaiNegociation.cs` et monter `VersionNegociation`, jamais la scène à la main.
- Unity garde en mémoire les anciens réglages : pour changer une valeur par défaut déjà compilée, renommer le champ de `ReglagesRanch`.
- Répondre **en français**, court et concret ; point par point ; dire ce qui n'a pas été vu en jeu.

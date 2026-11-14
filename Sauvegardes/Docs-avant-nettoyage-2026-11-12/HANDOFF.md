# Passation — sessions du 2026-11-09 au 2026-11-12 (PNJ, dialogues, commerces, boutiques, cabine, garde-robe)

Rien n'est commité depuis 63f370d. Fiches à jour : `Docs/Pnj.md`, `Commerces.md`, `UI.md`, `Animaux.md`, `Exterieur.md`, `Systeme.md`.

## Fait
- **Dialogues** : nom de qui parle = sa fiche (`#qui:`), renommage suivi ; éditeur « Ranch > Dialogues » à 4 cartes (Réplique, Si…, Faire…,
  Fin), conditions/actions par attributs, **rangées en sous-menus** (Le joueur, Sa mémoire, Ses sentiments, Le moment, Commerce) ;
  mots @NomJoueur… ; copier/coller ; « L'a déjà rencontré » / « Il apprend le nom ». **« Ouvrir sa boutique »** = une seule action
  (marchand → sa boutique, acheteur → sa vente ; anciennes cartes « vente » converties).
- **Affichage des dialogues** : cadre anthracite arrondi, une bordure blanche, réponses numérotées (pastille or), sans touches clavier,
  avec sons ; HUD caché pendant le dialogue. **Commerçants** : chaque réplique attend le clic gauche (pastille qui respire) ; autres PNJ :
  « … » + temps de lecture (ReglagesRanch > Dialogues).
- **Statut social** (barre 0-100, achats de biens et terrains seulement).
- **Boucher** : PNJ posé, apparence, dialogue, menu `MenuBoucher` (cadre papier, tampon, paliers au choix, vente animée), **enclos de
  vente** (prefab, 5 bêtes, les bêtes restent dedans). **Abattoir** : même menu (un seul palier), même enclos, PNJ posé.
- **Bovins sans pâturage** (carte principale) : vivent dehors, licol OK. Commande d'essai « Deux bêtes à vendre » (place dégagée).
- **Interface des commerces `MenuCommerce`** (remplace l'ancien panneau de tout MenuMagasin sauf les terrains) : catégories à gauche
  (cartes bordées), produits, fiche (image centrée + fond découpé, phrase, « Caractéristiques » en lignes icône/nom/valeur : Stock max
  65 L, Longueur, Poids…), Acheter petit et centré, + / − gris au max, « Inventaire plein ». Sons partout.
- **Boutique réglable `Boutique`** (liste d'articles dans l'inspecteur, prix `ReglagesRanch.PrixObjet`, section « Sellerie ») ;
  **sellerie** : commande « Poser la sellerie » (enseigne BOOTS & SADDLES → SELLERIE, prefab `PnjSellier` créé tout seul).
  **Quincaillerie** : Transport (seau, panier, bonbonne), Utilitaire (brouette).
- **Cabine d'essayage** = boutique de vêtements : prix par sorte (ReglagesRanch > Vêtements : lunettes 15-20, chapeaux 40-50,
  pantalons 60-70, hauts 70-80, chaussures 50-60 provisoire), un vêtement = **une pièce dans une couleur** ; flèche retour,
  onglets à icônes, cartes, pastille d'argent dorée, « Acheter · 80 € » ; feuille de 920 px, perso à gauche ; objet en main caché.
- **Garde-robe** (`GardeRobe`) : vêtements possédés + tenue, fichier `garde_robe.json` **seulement dans le build** (pas en éditeur sauf
  case cochée) ; **armoire** `ArmoireVetements` (prefab Ferme, à poser dans la maison) → s'habiller avec ce qu'on possède.
- **Kit UI de Benjamin** (`Assets/Ranch/Resources/Interface/Cabine/`, import 9-slice auto `ImportKitCabine`, `KitCabine`) branché sur
  la cabine/armoire ; étiquettes de prix 51 (brune) / 52 (crème pleine) ; vert Acheter (148,152,93).
- **Carte** : herbe pas dans les prefabs, sapins des routes/jardins retirés + feuilles mortes recalculées, sauvegarde auto de l'herbe
  peinte ; **8 760 sapins en arbres du terrain** (Play 7,7 s → 2,7 s ; « Sapins : remettre en objets » pour revenir).
- Son de survol remonté de +15 dB (original dans `Sauvegardes/Sons-avant-gain/`).

## Décisions de Benjamin
- Toute interface a ses sons (survol, clic, refus, ouverture/fermeture). Aucun texte d'aide ; textes traduits (`anglais.txt`).
- Commerces : style papier « pro, pas cartoon » ; il trouve encore les couleurs sobres → enrichir plus tard avec ses images.
- Pas tout dans un seul magasin : quincaillerie, sellerie (licol, longe, selle, lasso, brosse, tuyau), Reed (grains), matériel agricole.
- En éditeur, il teste : rien ne doit s'écrire sur le disque (garde-robe).

## Pas fini / à vérifier
- **Chapeaux de cowboy « sans matériau »** : leurs FBX ont bien leurs couleurs de sommets ; attendre sa capture (en jeu ou dans
  l'aperçu Unity ?) avant de réexporter (`export_chapeaux_pnj.py`, lire `Personnages/Scripts/CHAPEAUX.md`).
- À lancer par lui : « Poser la sellerie », « Réimporter le kit de la cabine » (si images absentes).
- Fiches à créer : apparence + dialogue du sellier, de l'abattoir (« Ouvrir sa boutique »), du marchand de quincaillerie.
- Le vrai corps du joueur ne porte pas encore la tenue (seul le mannequin) ; agence des terrains garde l'ancien panneau.
- Pas de menu [F10] dans CartePrincipale (seulement Tutoriel et Bac à sable) ; `TutorielSuite` vide l'inventaire au lancement.
- 2 308 sapins cachés + rochers restent des objets (Play encore ~2,7 s) : laissé tel quel à sa demande.

## Pièges
- Python avec des `\` dans un heredoc bash : passer par un fichier .py (sinon chemins cassés).
- `FabriqueUI.Placer` met le pivot à l'ancre ; une image « preserveAspect » s'aligne sur son pivot → placer par le centre.
- Images 2× trop grandes : les réduire proprement (Lanczos, alpha prémultiplié) avant Unity, sinon grisâtres sans mipmaps.
- `Hauteur()` des rangées : `flexibleHeight = 0`, sinon un bouton prend la place vide.
- PlayRapide : un menu construit avant une modification garde ses anciens champs → relancer le Play.
- Vérification hors Unity : csc de Unity, `Library/ScriptAssemblies` + DLL Yarn ; jeu puis éditeur.

## Prochaine étape
1. Sa capture des chapeaux de cowboy → corriger l'affichage ou réexporter.
2. Brancher la tenue de la garde-robe sur le vrai corps du joueur (avec son accord).
3. Étendre le kit d'images aux autres boutiques (MenuCommerce, boucher) quand il fournit les pièces.

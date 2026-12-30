# Comment marche DontTouchMyRanch — index des fiches

Une fiche par système : ses classes, comment elles s'enchaînent, où se règlent les valeurs, ce qui n'est pas encore
fait, les pièges. **À lire à la place du code** au début d'une session ; n'ouvrir le code que pour la partie qu'on
modifie.

**Règle d'entretien** : quand on change le comportement d'un système, on met sa fiche à jour dans le même travail (et
la date « Relu le » en tête). Une fiche fausse est pire que pas de fiche.

Fiches écrites le 2026-10-16 en relisant le code ; les plus grosses allégées le 2026-11-12 (historique retiré, état actuel
seulement ; l'ancienne version de chaque fiche est dans `Sauvegardes/Docs-avant-nettoyage-2026-11-12/` et dans git).
Une fiche décrit **l'état actuel** : pas de journal des essais (« avant… puis… ») ; on garde les décisions et refus de
Benjamin, les pièges encore valables et ce qui reste à faire.

**Game design** : [GameDesign.md](GameDesign.md) (en refonte ; cap du 2026-12-16 : devenir le plus gros fournisseur de la carte et prendre les parts des Hill)
fait foi pour le détail, [Vision.md](Vision.md) pour la vision d'ensemble ; les anciennes fiches de design (clans, boucles, marché de la viande) ne sont plus forcément des règles.

## Les fiches

| Fiche | Système | Dossier de scripts |
|---|---|---|
| [**Vision**](Vision.md) | **LA VISION DU JEU (fait foi)** : la phrase, le public, les piliers, le but, les questions ouvertes. À lire avant toute discussion de game design | — |
| [**Le ranch qui grandit**](RanchQuiGrandit.md) | ESSAI REFUSÉ (2026-12-29, « non ya rien qui va »), ne pas le continuer : tout ensemble, John commence seul ; foin au voisin contre de la place, construire, vendre, recruter, protéger ; scène à part | `Construction`, `Employes`, `Commerces`, `Livraison` |
| [**Le ranch dans la forêt**](RanchForet.md) | PREMIER ESSAI (2026-12-29, « pas trop satisfait »), rien de validé : un seul ranch plein d'arbres ; les hommes coupent et construisent, le joueur ramène les troncs et les nourrit ; menu « Construire » du PC ; scène à part | `Construction`, `Employes`, `Ferme` |
| [Commun](Commun.md) | `IInteractif`, la base des mini-jeux `MiniJeu`, les réglages `ReglagesRanch` | `Commun` |
| [Joueur](Joueur.md) | déplacement, boucle d'interaction, `Mains`, inventaire à 6 cases, argent, modèle animé (Humanoid, pas encore branché) | `Joueur` |
| [Statut social](StatutSocial.md) | réputation du joueur 0–100 (un par joueur), barre qui n'apparaît que quand elle change, ce qui la fait monter ou baisser | `Joueur`, `UI` |
| [Renommée](Renommee.md) | la renommée du joueur (0–100, toute la ville) à côté du respect des clans : paliers, barre, essais (scène de la progression : tous les acheteurs, un bouton par palier), cartes, plan en 4 étapes | `Joueur`, `UI` |
| [Clans](Clans.md) | les clans (Hill, Reed, Fox), leurs territoires tracés sur la carte (`TerritoireClan.ClanEn`), le tracé à la souris, le debug en jeu (F6) | `Clans` |
| [Dette](Dette.md) | la dette des Hill : échéance chaque semaine, pénalité si manquée, objectif « Payer la banque », banquier (son dialogue), cartes de dialogue « La dette » | `Clans` |
| [Déménagement (Fox)](Demenagement.md) | mission d'immobilier : porter à deux mains (ObjetTransportable), coffre des véhicules = système de stock (CoffreVehicule, 6 cases dans la benne du pick-up), tout dans la nouvelle maison ; scène d'essai | `Clans`, `Objets`, `Vehicules` |
| [Contrat des Fox](ContratFox.md) | les Fox rachètent la dette : 6 services (faire payer ×2, œufs ×3, déménagement) avant 8 semaines, Fox −10 par service manquant, objectif, cartes « Les Fox » | `Clans` |
| [Missions](Missions.md) | CONCEPTION : des missions et leurs conséquences (pas d'histoire) ; un bloc par mission, des graphes par étape, qui passent avant le dialogue normal du PNJ | — |
| [Mission des Reed](VolReed.md) | les Reed effacent la dette contre une voiture qu'on leur ramène (refaite simple le 2026-11-29 : le pick-up posé devant une maison au hasard, le ramener dans l'anneau devant le chef ; plus de vol ni de témoin) ; cartes « Les Reed » | `Clans`, `Vehicules` |
| [Loi : délits et témoins](Loi.md) | `Delits` (un délit déclaré par sa source), `TemoinPnj` (un PNJ voit et réagit selon son caractère : appeler, fuir, confronter, s'en ficher), `CaracterePnj` ; promeneur `FlanerPnj` ; scène d'essai ; plus tard le shérif, les armes | `Loi` |
| [Vol de bêtes](VolDeBetes.md) | premier essai : deux hommes des Hill viennent la nuit charger des bêtes (pick-up, remorque, guetteur, bagarre) ; scène d'essai | `Clans`, `Animaux`, `Vehicules` |
| [Armes](Armes.md) | PROTOTYPE (2026-11-30) : le pistolet (M1911 du pack) : case d'inventaire, clic droit viser, clic gauche tirer, [R] recharger, par la fenêtre du pick-up aussi (validé), ça tue (Vie.Mort), bruit et meurtre déclarés ; scène d'essai | `Objets`, `Combat`, `UI` |
| [Combat](Combat.md) | combat à mains nues : `Vie` (K.O. sans mort), `PoingsJoueur` (clic gauche, garde au clic droit), `CombattantPnj`, `EcranCombat` ; vraies animations du pack | `Combat`, `UI` |
| [La livraison à protéger](LivraisonProtegee.md) | 2026-12-27, sans armes : validée en jeu : amener ses bêtes à l'abattoir ; dégâts de la remorque, Hill postés aux carrefours, poursuite, poings, poubelle ; avec une arme (deux pick-up, fusillade) : jouée, « mieux » ; un barrage sûr au milieu du trajet : joué, « il subit » ; tirer par la fenêtre du pick-up : validé ; sans barrages, les Hill qui ripostent et un homme de main avec John : validés au 17e ; avec lui, des Hill plus nombreux et plus nerveux : à essayer ; la boucle complète (pâturage, Sam, vrai abattoir) : jouée le 2026-12-28, « c'est nickel » ; composer sa livraison (une voiture devant, une derrière) : jouée, « ça va pas du tout » ; voiture de devant, Hill à pied et affichage refaits le même jour : à essayer ; carte d'essai | `Livraison` |
| [Quand le joueur bloque quelqu'un](Agacement.md) | `Agacement` : un PNJ gêné vient demander de bouger, insiste, se bat ; `EquipageBloque` : le véhicule bloqué (Hill, camion de l'abattoir, voitures de la ville) | `Combat`, `Vehicules` |
| [Boucle jouable (trailer)](BoucleJouable.md) | CONCEPTION 2026-12-02 : la boucle complète bétail + chevaux sur la carte principale pour le trailer ; décisions et état | — |
| [Clans : gagner et perdre](ClansMecaniques.md) | CONCEPTION à décider avec Benjamin : ce que chaque clan tient, ce que le joueur gagne et perd par palier, faveurs, progression vers l'empire | — |
| [Objets](Objets.md) | types d'objets, objets tenus (panier, sac, cigarette, lasso), pose des abreuvoirs/mangeoires | `Objets` |
| [Animaux](Animaux.md) | bœufs (besoins, comportement, reproduction, évasion), poules, chien, bêtes sauvages | `Animaux` |
| [Marquage au fer](Marquage.md) | prototype : le fer à marquer, son brasero, la marque du ranch sur la hanche (sauvée) | `Objets`, `Animaux` |
| [Préparer et croiser](Croisement.md) | prototype (2026-12-30) : deux races de bovins, la mangeoire où on mélange leur nourriture, le veau que ça donne | `Animaux`, `Paturage` |
| [Fumier](Fumier.md) | prototype : le fumier du pâturage, la santé des bêtes, la fourche, l'épandage sur l'herbe | `Paturage`, `Objets` |
| [Chevaux](Chevaux.md) | monter, allures, sauts, animation calculée, obstacles, besoins, écurie et box | `Chevaux` |
| [Peur](Peur.md) | les bruits qui font peur : `Bruits.Emettre` côté source, `IEntendBruits` côté bête ; réaction du cheval (`PeurCheval`), klaxon | `Animaux`, `Chevaux`, `Vehicules` |
| [Mini-jeux](MiniJeux.md) | la liste des mini-jeux du ranch (eau, foin, œufs, graines, lavage), ce qui n'en est pas un (le lasso) | `Commun` |
| [Téléphone](Telephone.md) | le téléphone de John ([Tab]) : dans la main, écran interactif (Tâches = objectifs en cours, Contacts = Stanley, Contrats = la semaine de livraisons) ; messages (Stanley le lendemain matin), sauvés | `Joueur`, `Objets`, `UI` |
| [Pancartes](Pancartes.md) | lire une pancarte tenue en main : caméra en plongée, interface cachée, planche qui flotte (la même logique pour toutes) | `Paturage`, `UI` |
| [Élevage du cheval](Elevage.md) | RÈGLE 2026-10-29 : achetés débourrés, sauvages à débourrer au lasso (le débourrage en étapes est supprimé) ; licol, longe et équipement du cheval (`EquipementCheval`), races, achat | — |
| [Éducation des chevaux](Education.md) | CONCEPTION, premier exercice codé (arrêt glissé) : éduquer un cheval pour la compétition, un particulier ou un centre équestre | — |
| [Animation procédurale](Procedural.md) | gestes adaptés au monde par-dessus les clips (`ChaineProcedurale`) : le cou du cheval qui mange à toute hauteur ; règles, essai commun | `Animaux`, `Chevaux` |
| [Lavage du cheval](Lavage.md) | saleté évolutive (poussière, terre, boue), tuyau d'arrosage, mini-jeu de lavage, feedback de l'eau | `Chevaux`, `Objets` |
| [Paturage](Paturage.md) | herbe, capacité, barrières, pancartes, râteliers | `Paturage` |
| [Eau](Eau.md) | seau/bonbonne, sources et versement (mini-jeux), abreuvoirs, voiture citerne | `Eau` |
| [Foin](Foin.md) | fiches de nourriture et lots, grange, fourche, brouette, fournisseurs | `Foin` |
| [Poulailler](Poulailler.md) | enclos, nids et œufs, ramassage, mangeoires et remplissage | `Poulailler` |
| [Stockage](Stockage.md) | coffres, armoire, menu glisser-déposer | `Stockage` |
| [Pnj](Pnj.md) | VISION (2026-11-09) : la ville vivante, IA de jeu (pas de LLM), mémoire et rumeurs, missions ; feuille de route en 11 étapes ; étape 0 codée : apparences au hasard (pièces du pack + morphologie) | (prototype : `Assets/_Sandbox/NPCLife/`) |
| [Employes](Employes.md) | embauche, soigneur et ramasseur, chemins (A*), page Salariés du PC | `Employes` |
| [Ferme](Ferme.md) | le PC (vue du ciel), propriété, éléments déplaçables, lit, chaise à bascule | `Ferme` |
| [Maisons](Maisons.md) | maisons et mobilier faits dans Blender : export FBX, import, prefabs, un matériau et des couleurs par zone (`CouleursPersonnalisables`) | `Ferme`, `Editor/Outils` |
| [Exterieur](Exterieur.md) | pierres, cactus, sapins, herbe faits dans Blender : export FBX, import, prefabs, shaders `Ranch/Pierre` et `Ranch/Sapin`, saisons | `Editor/Outils`, `Shaders` |
| [Commerces](Commerces.md) | magasins, vente des bêtes (abattoir, boucher), horaires | `Commerces`, `UI` |
| [Les commandes de bêtes](CommandesBetes.md) | 2026-12-07 : missions de vente de bêtes (abattoir, boucherie, parc d'engraissement, ranchs) dans l'appli « Commandes » ; livrer au van dans l'enclos du client | `Economie`, `Animaux`, `UI` |
| [Les commandes de chevaux](Education.md) (section « Missions de chevaux ») | 2026-12-09 : missions de vente de chevaux dressés (ranchs voisins, acheteur de compétition), ouvertes par le « Permis pour les chevaux » ; vendre à la colonne « Commande » du client | `Economie`, `Commerces`, `UI` |
| [Les commandes d'œufs](Commandes.md) | 2026-12-03 : la ville commande des œufs (téléphone, appli « Commandes ») ; livrer avant l'heure ; renommée et 1 à 3 étoiles par client | `Economie`, `UI` |
| [Les ventes par palier](VentesParPalier.md) | 2026-12-08 : le palier de renommée du joueur multiplie le prix de TOUT ce qu'il vend et fait la taille des missions (œufs, bêtes) ; `paliersDeVente` | `Commun`, `Economie`, `Commerces` |
| [La boucle des clans](BoucleClans.md) | EN COURS (2026-12-03) : construire, vendre, défendre, sur la carte principale ; la patrouille des Hill devant Reed Feed (donner ses œufs ou se battre) ; la copie de la carte (permis, mairie, shérif) mise de côté | `Editor/Outils`, `Clans` |
| [La boucherie indépendante](EconomieBoucherie.md) | PROTOTYPE (2026-12-11, Studio DEC-002 / DEC-003) : l'habitant a faim et vient acheter au rayon, le boucher appelle l'éleveur quand le rayon se vide ; le stock se voit sur le rayon, l'argent passe de main en main ; elle ne s'achète pas ; scène d'essai | `Economie` |
| [Négocier avec un commerçant](NegociationBoucherie.md) | 2026-12-16, prototype : l'écran de négociation (prix, nombre de bêtes, délai, patience), la fidélité du commerçant, la livraison ; scène d'essai avec les vraies bêtes, le pick-up et le van | `Economie`, `UI` |
| [Le grand abattoir](Abattoir.md) | Où l'on livre les bêtes ; dans la carte principale depuis le 2026-12-29 (il paye lui-même) ; dans la scène d'essai, son camion livre la viande chez Sam et au supermarché, qui remplissent leur vitrine | `Commerces`, `Vehicules` |
| [Vehicules](Vehicules.md) | conduite, pick-up et benne, remorque à bétail, quad | `Vehicules` |
| [Systeme](Systeme.md) | horloge et heure, jour/nuit, pause, sauvegarde (ce qui est sauvé ou non) | `Systeme` |
| [Playtest](Playtest.md) | suivi de partie pour les playtests du Bac à sable : argent, achats, ventes, temps (JSON + CSV) | `Systeme` |
| [Meteo](Meteo.md) | poussière du désert, brume, nuages | `Meteo` |
| [UI](UI.md) | HUD, les deux sortes de menus, dialogue, pancarte, bilan, boussole | `UI` |
| [Langue](Langue.md) | français / anglais : `Langue.T` à l'affichage, table `Resources/Traductions/anglais.txt`, choix dans le menu [F10] | `Commun` |
| [Tutoriel](Tutoriel.md) | le tutoriel de Stanley (moments, étapes), l'ancien tutoriel de Walt | `Tutoriel` |
| [Generateurs](Generateurs.md) | scènes construites par code, prefabs créés une fois, migrations, menus Ranch | `Editor` |
| [Simulateur](Simulateur.md) | simulateur d'économie : parties jouées sans joueur, temps de déblocage, revenus, travail | `Editor/Simulateur` |
| [Outils](Outils.md) | outils de travail : signaler [F11], vérifier le projet, ranger les migrations jouées, atelier de prise en main, pièces du cheval Blender → Unity, fiches à relire | `Editor/Outils` |
| [Performances](Performances.md) | ce qui fait baisser les FPS (audit du 2026-12-08 : rendu, PNJ, recherche de chemin, recherches dans la scène, scripts par image), avec fichiers et lignes | tout |
| Cartographe | plugin de cartes (Ollama, croquis, blockout) | `Assets/Cartographe/CARTOGRAPHE.md` |

## L'architecture en une page

- **Unity 6, URP, nouveau Input System** lu directement (`Keyboard.current`, `Mouse.current`), sans asset d'actions.
  Touches physiques : `wKey` = Z en AZERTY. Namespaces : `Ranch` (jeu), `Ranch.Editeur` (éditeur), `Cartographe`.
  Tout est en français (noms, commentaires, messages).
- **Interaction** : chaque image, `Interaction` (sur le joueur) lance un rayon depuis la caméra ; l'objet touché qui
  implémente `IInteractif` dit si l'on peut agir (`Decrire` : le viseur s'entoure ; **aucun texte d'aide n'est affiché**, règle du 2026-10-28) et agit
  sur [E] (`Interagir`). Ce que le joueur tient
  est dans **`Mains`** : chaque objet décide de ce qu'il propose en le lisant.
- **Réglages** : un seul asset `ReglagesRanch` pour l'équilibrage et **tous les prix** ; contenances et temps de
  remplissage sur chaque prefab ; les réglages propres à une espèce ou à un objet sur son prefab (poule, cheval…).
- **Temps** : une horloge `Temps` par scène ; toutes les durées des réglages sont en minutes réelles ; tout ce qui
  évolue lit `DeltaMinutes` ou `Temps.MinutesEcoulees`. Une journée = `minutesParJour` (15 min) ; minuit bloque l'heure
  jusqu'à ce qu'on dorme.
- **Registres statiques** : la plupart des classes tiennent une liste `Tous` / `Toutes` (remplie dans
  OnEnable/OnDisable ou Awake/OnDestroy) au lieu de chercher dans la scène à chaque image.
- **Statiques remis à zéro à chaque Play** par `[RuntimeInitializeOnLoadMethod(SubsystemRegistration)]` : `Argent`,
  `Pause`, `Boussole`, `ActionsJoueur`, la numérotation des bêtes.
- **Mini-jeux** : base `MiniJeu` (caméra cadrée, la souris règle l'outil). Les mini-jeux de l'eau et de la fourche
  peuvent être pilotés par un employé (mêmes gestes, sans souris).
- **Menus** : `MenuPnj` (panneau construit dans la scène : magasins, vente, bilan) et `MenuFlottant` (créé par code à
  la première ouverture : rangements, dialogues).
- **Scènes générées** par le menu « Ranch > Construire… » ; prefabs créés une fois puis jamais écrasés ; les scènes
  existantes se mettent à jour par des migrations (`Editor/Migrations`, rangées une fois jouées ; voir `Generateurs.md`).
  Les passes de la carte principale sont dans `Editor/Carte` (menus « Ranch > Carte »).

## Ordre d'exécution

`Temps` −100 → `ZoneTutoriel` −50 → défaut 0 (`Interaction`, `Joueur`, la plupart) → `PosteDeGestion`, `MenuPnj`,
`MenuFlottant` 10 → `MiniJeuFourche`, `Source`, `SourceDormante`, `Versement` 50 → `Recipient`, `Lasso` 100.

## Les scènes

Toutes dans `Assets/Ranch/Scenes` (2026-11-25, `RegroupementScenes`) : le jeu à la racine, `Essais/` les scènes d'essai, `Vitrines/` ; celles du Cartographe
restent dans le plugin.

| Scène | Usage | Sauvegarde |
|---|---|---|
| `Assets/Ranch/Scenes/Tutoriel.unity` | le début du jeu : John chez Stanley (copie de la carte principale + tutoriel) | non |
| `Assets/Ranch/Scenes/CartePrincipale.unity` | toute la carte du jeu (800 m, Beckwood, clans) | non |
| `Assets/Ranch/Scenes/Essais/CarteDebug.unity` | copie de la carte principale pour des parties de debug sauvées ([F8] ne bloque pas [F5]) ; `Outils.md` | non (copiée) |
| `Assets/Ranch/Scenes/Essais/RanchQuiGrandit.unity` | tout ensemble, John commence seul ; `RanchQuiGrandit.md` | oui |
| `Assets/Ranch/Scenes/Essais/RanchForet.unity` | l'essai du ranch dans la forêt ; `RanchForet.md` | oui |
| `Assets/Ranch/Scenes/Essais/Croisement.unity` | préparer et croiser des bovins (créée au premier « TOUT LANCER ») ; `Croisement.md` | non (copie de `Cloture.unity`) |
| `Assets/Ranch/Scenes/BacASable.unity` | tout tester librement (100 000 €, cheval, lasso, bêtes sauvages, ouvrier) | non |
| `Assets/Ranch/Scenes/Niveau1.unity` | ancienne suite du tutoriel de Walt (petite carte, agence foncière) | oui |
| `Assets/Ranch/Scenes/RanchTest.unity` | scène de test d'origine | oui |

## Recettes

- **Un objet qu'on utilise avec [E]** : un composant qui implémente `IInteractif`, un collider non trigger ; refuser
  dans `Decrire` quand les mains sont prises (copier le motif d'une classe voisine). Commerce : `HorairesOuverture`
  sur lui. Tutoriel : il faut l'autoriser (`ActionsJoueur.Permettre`).
- **Un objet d'inventaire** : une valeur à la **fin** de `TypeObjet` ; son nom dans `ObjetAPoser.Nom` ; s'il se tient
  devant soi, une classe qui hérite d'`ObjetTenu` (position en main sur le script, image sur le prefab), avec une liste
  `Tous` et `Copier()` ; sa création dans `InventaireJoueur.Nouveau` ; son texte dans `InventaireJoueur.Update` si
  besoin ; sa sauvegarde dans `Sauvegarde` (`SauverObjet`, `RestaurerObjets`, un booléen « …Sauves » pour les vieilles
  sauvegardes) ; son prix dans `ReglagesRanch` ; le produit dans `MenuMateriel` (ou `MarchandFoin`).
- **Un bruit qui fait peur** : un champ `Bruit` sur la source et `Bruits.Emettre(bruit, position)` ; une bête qui entend : `IEntendBruits` (`Peur.md`).
- **Un objet à poser** (comme un abreuvoir) : `TypeObjet` + un cas dans `PoseObjets.Gerer`.
- **Un bâtiment à acheter et poser au PC** (comme l'écurie) : une valeur à la fin de `TypeBatiment`, sa ligne dans la table de
  `BatimentAchete`, sa classe (hérite de `BatimentAchete`), son prefab ; la boutique appelle `ZoneRanch.RecevoirBatiment` (`Ferme.md`).
- **Un mini-jeu** : hériter de `MiniJeu` (`Decrire`, `PlacerOutil`, `Terminer`, `MettreAJour`) ; l'outil dans le plan
  YZ local du repère, la caméra regarde depuis -X.
- **Un prix** : un champ dans `ReglagesRanch` (dans la bonne section), jamais sur un prefab.
- **Un rangement** : hériter de `Stockage`, prefab dans `Prefabs/Stockage` ; `MenuStockage` est réutilisé.
- **Une étape du tutoriel** : hériter de `EtapeAvecStanley` (ou `EtapeEnCamionnette`), la poser dans
  `ConstructeurTutorielCarte` / `ConstructeurTutorielHill` avec son `precedent` ; répliques en champs sérialisés,
  valeurs par défaut dans `Reset()`.
- **Une donnée sauvegardée** : un champ dans les classes de `Sauvegarde` avec une valeur par défaut qui veut dire
  « absent » (les anciennes sauvegardes doivent se relire).
- **Un nouveau prefab généré** : `InstancierPrefab` / `PrefabModele(nom, construire, dossier)` dans le générateur, et
  une migration (`Editor/Migrations`) pour les scènes déjà construites ; le générateur n'appelle jamais une migration.
- **Un enum sérialisé** (`TypeObjet`, `TypeNourriture`, `RoleEmploye`, `GenreAbreuvoir`, `TypeBatiment`) : toujours ajouter à la fin.
- **Renommer un champ réglé dans l'inspecteur** : `[FormerlySerializedAs("ancienNom")]` pour garder la valeur.

## Ce qui n'existe pas encore (vue d'ensemble)

Sauvegarde des chevaux ; besoins des chevaux ; météo
(pluie, saisons) ; animations des PNJ (ils glissent). Le détail est en bas de chaque fiche.

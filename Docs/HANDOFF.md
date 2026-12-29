# Passation — 2026-12-28 (livraison à protéger, salariés en livraison, style des interfaces)

Dernier commit : 8d3d08b « Livraison à protéger validée… » (2026-12-27). Pas encore commité : tout le travail du 2026-12-28, et les règles de `CLAUDE.md`.
Pas de nous, laissé de côté : icônes Brouette, maison et source, réglage Yarn, `CartePrincipale.unity`, `Sauvegardes/` (herbe, anciennes cartes supprimées).

## En cours

- **La livraison à protéger** : la boucle complète marche (pâturage, Sam, route, abattoir, paiement).
- Dernier travail : les hommes de la page « Livraison » sont ses vrais salariés. Codé, compile, pas vu en jeu.
- **Prochaine action** : lui demander son verdict sur ces salariés. Il a dit : « à la prochaine session, je vais tester tout ça ».
- **Ensuite** : le prototype d'un seul ranch avec des arbres, comment l'agrandir, et « le plus important », la mécanique pour couper les arbres. En parler avant de coder.
- Piste de Claude, pas validée : couper les arbres serait la façon d'agrandir le ranch.

## Codé, PAS encore vu en jeu

« TOUT LANCER : la boucle complète (pâturage, Sam, abattoir) ». La liste numérotée est dans `EnCours.md`. À regarder d'abord :
- Au PC, payer Cole, lui donner une tâche, puis le mettre dans une voiture : il finit, range, marche jusqu'à la voiture et monte.
- Au retour, il descend et reprend sa tâche.
- S'il meurt : « Ses tâches sont libres », et on peut les donner à un autre (trois hommes à recruter devant chez Sam).
- Plus ancien, « TOUT LANCER : la pancarte du pâturage », et le bilan de l'abattoir quand une bête entre pendant qu'on parle. Le reste : `ResteAFaire.md`.

## Validé en jeu (depuis la dernière passation)

- La boucle complète : « c'est nickel ».
- La page « Livraison » du PC (voitures, sièges, armes) : « c'est beaucoup mieux comme ça maintenant ». Ne pas la redessiner.
- La voiture de devant et les petites icônes en ligne : « c'est beaucoup mieux ».
- Les Hill plus durs : « ok, c'est mieux ». Les Hill dans la remorque et la paie : « vraiment pas mal ».

## Décisions de design prises (le détail est dans les fiches)

- Le nom du jeu : Beckwood → `Vision.md`.
- Pas d'hommes de main à part : les salariés font tout, le joueur choisit qui part → `LivraisonProtegee.md`.
- Un salarié tué est perdu pour de bon, ses tâches sont libres → `LivraisonProtegee.md`, `Employes.md`.
- La paie baisse avec l'état du transport, jamais à perte, et le commerçant le dit → `LivraisonProtegee.md`.
- Sam et le supermarché payent 1 200 $ au départ, le taureau 1 100 $ → `NegociationBoucherie.md`.
- Style des interfaces : la base est le menu à la montagne, dialogue en bas au centre, rien de codé → `UI.md`.
- Refusé : les compétences des hommes, les fusils au volant, un passager envoyé seul au volant.
- Idée à garder, pas décidée : loger et nourrir ses gens (hôtel, chalets, provisions) → `Employes.md`.

## Questions ouvertes

- Un salarié pas payé part-il en livraison ? Aujourd'hui, oui.
- Style des interfaces : garde-t-on les boutons, le contrat et le dialogue tirés de la montagne ? Il n'a pas répondu.
- **La fin du jeu** : la direction est posée (`Vision.md`, « La colonne vertébrale »), mais pour lui « on n'a toujours pas la fin du jeu, c'est pas grave ». Ne pas resservir les fins refusées.

## À régler plus tard (noté par Benjamin)

- Ranger les véhicules par catégories quand il y en aura plein ; acheter armes et véhicules.
- Le stock de foin ; débloquer les commerçants ; l'employé qui livre seul ; le prix du lasso ; les textures des remorques.
- À cheval : les rênes, monter et descendre, la vraie selle, qu'il modélisera.

Repéré par Claude, pas corrigé :
- Des textes du 2026-12-28 n'ont pas leur traduction dans `anglais.txt` : « est mort. Ses tâches sont libres », « En livraison », la question du conducteur, la phrase de Sam sur les bêtes abîmées.
- Les boutiques et le bilan de la journée affichent des €, le reste du jeu des $.
- La tâche « Payer la banque » s'affiche par-dessus les boutiques et le PC.
- Pas sauvegardé : la négociation en cours, les vitrines, la tournée du camion, les bêtes choisies, la place et la porte de la remorque.
- `PiloteTrajet.Etat` plante s'il est lu avant le premier trajet. `Poule.cs` (`Ponte`) montre des touches.
- `C:\Users\benja\DontTouchMyRanch_Banc`, copie de l'ancien banc : regarder dedans et demander avant de supprimer.

## Pièges

- **Deux dossiers** : `/fin-de-conversation` n'existe que si VS Code est ouvert sur `DontTouchMyRanch`. Le 2026-12-28, le travail sur le jeu s'est fait depuis `D:\HogarthDreams`.
- Les scènes d'essai sont générées : changer leur script (`SceneEssaiBoucle.cs`, `SceneEssaiCloture.cs`, `SceneEssaiNegociation.cs`) et monter la version, jamais la scène.
- Le FBX du pick-up doit rester en « Read/Write », sinon le tableau de bord cache les hommes dans la page « Livraison ».
- La carte d'essai de la boucle n'a pas de sauvegarde : au Play suivant, les morts sont de nouveau là.
- Un groupe de Hill figé ne met plus à jour `GuetHill.Distance` : mesurer soi-même la distance.
- Unity garde les anciens réglages : une valeur par défaut déjà compilée ne change pas ; pour `ReglagesRanch`, renommer le champ.
- La paille : `foin.py` ; vers Unity, écrire les triangles (a, c, b). Le creux n'étire jamais les brins (`MaillageBotte.cs`).
- Les bêtes : ne pas faire dépendre une réaction de l'activité « Errance » seule.
- Les dialogues sont créés seulement s'ils manquent : ensuite ils sont à Benjamin.
- Abattoir : un virage de moins de 5,4 m est trop serré pour le camion ; une bête refusée attend le long de la remorque, jamais derrière.
- Des fiches sont en fins de ligne Windows : un script qui remplace plusieurs lignes doit en tenir compte.
- Lire les journaux avant de corriger (`Logs/Tests/livraison_protegee.txt` pour la livraison). [F3] : voir John de l'extérieur.

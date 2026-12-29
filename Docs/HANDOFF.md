# Passation — 2026-12-29 (livraison à protéger validée, gardes à pied, K.O. = vente à renégocier)

Dernier commit : 9f68ece « Livraison à protéger, boucle complète validée… », poussé. Ensuite, un commit de corrections après relecture du code, avec cette passation. Rien d'autre à commiter.
Pas de nous, laissé de côté : `CartePrincipale.unity` (2 valeurs), icônes Brouette, maison et source, un matériau, `Sauvegardes/` (19 anciennes copies supprimées, 4 copies d'herbe). Demandé à Benjamin si c'est lui : pas de réponse.

## En cours

- **La livraison à protéger est validée** : « on peut valider cette mécanique. Après, il faudra la retravailler […] on a notre boucle ». Rien en cours dessus.
- **Prochaine action** : lui demander par quoi continuer. Prévu dans `EnCours.md` : le prototype d'un seul ranch avec des arbres, puis comment l'agrandir.
- « Le plus important » : la mécanique pour couper les arbres. En parler avant de coder.
- Piste de Claude, pas validée : couper les arbres serait la façon d'agrandir le ranch.

## Codé, PAS encore vu en jeu

Avec « TOUT LANCER : la boucle complète (pâturage, Sam, abattoir) » :
- K.O. : la vente est annulée, dit en rouge sur « Livraison perdue », puis l'objectif « Renégocier avec Sam Miller ». La fidélité ne bouge plus.
- K.O. : les bêtes laissées par les Hill sont au pâturage, la remorque est vide.
- K.O. sous contrat : le contrat continue, cette livraison est manquée.
- Le retour corrigé : la voiture arrière laisse passer celle de devant, les deux rentrent au ranch. Il ne l'a pas commenté depuis.
- Après relecture : un salarié appelé en plein travail reprend bien ses tâches au retour ; les hommes à pied remontent quand les Hill abandonnent près du ranch.
- Plus ancien : « TOUT LANCER : la pancarte du pâturage », et le bilan de l'abattoir quand une bête entre pendant qu'on parle. Le reste : `ResteAFaire.md`.

## Validé en jeu (depuis la dernière passation)

- La boucle de la livraison avec ses vrais salariés, choisis au PC.
- Ses hommes qui le protègent à pied, refaits : « c'est mieux […] on va rester sur ça ».

## Décisions de design prises (le détail est dans les fiches)

- K.O. = la livraison est finie, on ne la recommence pas, on renégocie → `LivraisonProtegee.md`, `NegociationBoucherie.md`.
- K.O. : la fidélité ne bouge pas, « la perte de bêtes, elle est déjà suffisante » → `LivraisonProtegee.md`.
- Une tâche = une seule personne ; le remplaçant la garde au retour du premier → `LivraisonProtegee.md`.
- « C'est prêt » : écran noir, puis John au volant et ses hommes assis → `LivraisonProtegee.md`.
- Ses hommes le suivent même sans bêtes → `LivraisonProtegee.md`.
- Refusé : des gardes dont la place tourne avec John (« je croyais que c'était un bug ») → `LivraisonProtegee.md`.

## Questions ouvertes

- K.O. avec une mise en jeu : le commerçant la garde (choix de Claude). La lui rendre ?
- Pendant la garde à pied, pistolet en main ou rangé ? Aujourd'hui, rangé.
- Un salarié pas payé part-il en livraison ? Aujourd'hui, oui. Les autres questions : `EnCours.md`, 15 à 17.
- Style des interfaces : garde-t-on les boutons, le contrat et le dialogue tirés de la montagne ? Il n'a pas répondu.
- La fin du jeu : direction posée (`Vision.md`, « La colonne vertébrale »). Ne pas resservir les fins refusées.

## À régler plus tard (noté par Benjamin)

- Retravailler la livraison ; l'essayer dans la vraie carte.
- Ranger les véhicules par catégories quand il y en aura plein ; acheter armes et véhicules.
- Le stock de foin ; débloquer les commerçants ; l'employé qui livre seul ; le prix du lasso ; les textures des remorques.
- À cheval : les rênes, monter et descendre, la vraie selle, qu'il modélisera.

Repéré par Claude, pas corrigé :
- En ville, la voiture de devant se coince encore parfois pendant son demi-tour (journal du 29/12).
- Des textes du 2026-12-28 n'ont pas leur traduction dans `anglais.txt` : « est mort. Ses tâches sont libres », « En livraison », la question du conducteur, la phrase de Sam sur les bêtes abîmées.
- Les boutiques et le bilan de la journée affichent des €, le reste du jeu des $.
- La tâche « Payer la banque » s'affiche par-dessus les boutiques et le PC.
- Pas sauvegardé : la négociation en cours, les vitrines, la tournée du camion, les bêtes choisies, la place et la porte de la remorque.
- `PiloteTrajet.Etat` plante s'il est lu avant le premier trajet. `Poule.cs` (`Ponte`) montre des touches.
- `C:\Users\benja\DontTouchMyRanch_Banc`, copie de l'ancien banc : regarder dedans et demander avant de supprimer.
- `GardeDuCorps` écrit une ligne de mesure par garde au journal : à retirer avec son accord.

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

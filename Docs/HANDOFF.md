# Passation — session du 2026-11-14 (Fox, Reed, témoins, combat, renommée, missions, commerçants de la carte)

Rien n'est commité. Tout compile hors Unity (csc + rsp dans le dossier de travail) ; **peu de choses vues en jeu** sauf ce qui est marqué
« essayé ». Fiches à jour : `ContratFox.md`, `VolReed.md`, `Loi.md`, `Combat.md`, `Renommee.md`, `Missions.md`, `ClansMecaniques.md`
(bloc ★), `Commerces.md`, `UI.md`, `Pnj.md`, `Dette.md`.

## Règles de Benjamin apprises cette session (dans la mémoire)
- **Tout est relié** : un vol, une bagarre… passent par les mêmes mécanismes (délits, témoins selon leur caractère, statut, renommée,
  mémoire) ; jamais un cas codé à part (`systemes-relies`).
- **« Le système de dialogue »** peut vouloir dire SA fenêtre « Ranch > Dialogues », pas le jeu : demander (`dialogue-editeur-vs-jeu`).
- Dialogues : le contexte d'abord (le PNJ parle de la mission en cours avant tout le reste).

## Clans et dette
- **Services des Fox** : l'habitant débiteur (une maison au hasard) ; le joueur récupère l'argent et doit le rapporter au patron (il ne
  le garde pas). Le reste des missions Fox : en pause (« on ne développe pas encore »).
- **Vol pour les Reed** (`VolReed.md`) : le chef des Reed (le joueur lui demande, comme à la secrétaire des Fox) efface TOUTE la dette
  contre une voiture volée chez un habitant. Voiture désignée, portière à forcer ([E] pour arrêter ; plus rapide la nuit), objectifs
  « Voler la voiture » → « Ramener la voiture au chef des Reed », zone de dépôt marquée au sol devant lui ; Reed +5 ; vu par un témoin :
  Fox −10. Le chef conseille la nuit (des habitants rentrent chez eux le soir, pas tous). Boutons de debug pour chaque étape.
- **Respect et renommée** (bloc ★ de `ClansMecaniques.md`, `Renommee.md`) : respect PAR CLAN + une renommée (0–100, paliers Inconnu →
  Le boss) ; acheter un commerce : la renommée dit SI, le respect du clan propriétaire dit LE PRIX ; commerces toujours à vendre.
  Barre de renommée quelques secondes quand elle change (plus tard dans le téléphone). Onglets « Respect » et « Renommée » dans le
  tableau Google ; le rythme : plus tard, avec la boucle de jeu.

## PNJ : témoins, réactions, combat (`Loi.md`, `Combat.md`)
- **Témoins** : un PNJ voit (champ de vision, jour/nuit) ou entend un délit ; selon son **caractère** (civisme, peur, tempérament → des
  chances, puis un tirage) il **appelle** (icône téléphone, 5 s, une seule fois), **fuit**, **confronte** (vient parler ou se battre) ou
  **s'en fiche**. Mémoire du PNJ (confiance, peur) et renommée reliées.
- **Combat à mains nues** : clic gauche poings (mains vides), clic droit garde, K.O. sans mort, PNJ qui se battent, coups visibles en
  vue à la première personne, retour de coup.
- **Promeneur** (`FlanerPnj`) qui vit dans les résidences et rentre le soir. **Scène d'essai des témoins** : Ranch > Essais.
- **Retirés à sa demande** : la police (à refaire proprement plus tard), arracher le téléphone.

## Missions et éditeur de dialogues (`Missions.md`)
- **Pas d'histoire** : des missions et leurs conséquences. **Une mission = un bloc** avec un graphe par étape (passe en premier, ou choix
  au menu) ; trois sources de choix avec un PNJ (son rôle, ses missions, la situation). Missions du chef des Reed et des Fox converties.
- **Fenêtre « Ranch > Dialogues » — ESSAYÉ, validé** : un clic sur un personnage montre d'abord des **blocs** (« Dialogue de base » et
  la catégorie « Missions ») ; un clic sur un bloc montre ses cartes reliées ; « ← Accueil » y ramène. L'ancien panneau de droite est retiré.
- Un essai d'écran au centre EN JEU a été fait par erreur puis **entièrement retiré** : le dialogue en jeu est comme avant.
- Les `.yarn` se réécrivent tout seuls quand les règles d'export changent (`ExportYarn.Version`) ou qu'un graphe change sur le disque.

## Commerçants de la carte principale (`Commerces.md`)
- **Marché aux bêtes** — ESSAYÉ (« tout marche niquel ») : « Ranch > PNJ > Poser le marché aux bêtes ici » (posé par Benjamin) ; veaux
  et adultes, la bête arrive au licol ; fiche et dialogue de base.
- **Matériel agricole** — posé par Benjamin : abreuvoirs, grand râtelier, abreuvoirs et mangeoires de poulailler. **Pas de véhicules.**
- **Sellier** : son dialogue de base (« Voir la sellerie »). Sa fiche s'appelle encore « PnjSellerie » (à renommer dans le créateur).
- **Beckwood Trucks** (véhicules de travail), sur l'ancien concessionnaire : « Ranch > PNJ > Poser ou refaire Beckwood Trucks » (nettoie
  le parking : les 8 vieux pick-ups) ; vendeur devant la vitrine ; parking : voiture citerne, quad avec remorque, remorque à bétail
  (2 500, prix FICTIF) EXPOSÉS (on ne peut pas s'en servir) + pick-ups décor ; catégories « Véhicules de fonction » / « Support véhicule ».
  - **Acheter** : un véhicule NEUF à chaque achat (plusieurs possibles) ; question « Où récupérer … ? » : **Au magasin** (place de
    retrait marquée de blanc devant l'atelier ; prise : à côté) ou **Choisir mon ranch** (carte de l'agence, seulement ses habitations).
  - **Ramener un véhicule perdu** : choix « J'ai perdu un de mes véhicules. » dans le dialogue du vendeur → « Quel véhicule ramener ? »
    (grisé : dedans, remorque attelée, déjà au magasin).
- Outils : la vente de véhicules est générique (`Boutique.vehicules`) ; une remorque achetée s'accroche au pick-up de la scène ;
  « Ranch > Outils > Redresser la vue Scene » (sa vue était penchée de 1,7°).

## Choix des actions en colonne (après le commit) — VALIDÉ, remplace la roue
- Plusieurs actions sur ce qu'on vise (le cheval) : **[E] ouvre une colonne** à côté de la touche, la molette choisit, [E] fait l'action,
  « Retour » ou regarder ailleurs referme ; une seule action : [E] la fait tout de suite (`ChoixActions`, `Interaction.GererColonne`).
- **La roue d'actions est supprimée**, et l'« État » des bêtes avec (Benjamin : « on peut le voir via la pancarte ») ; renommés :
  `IActionsColonne`, `ActionColonne`, `Jauge`, `IconesDessinees`. Essai : « Ranch > Essais > Scène d'essai du choix des actions » (le cube).

## À lancer par lui (carte principale ouverte, puis Ctrl+S)
- Ranch > PNJ > **Poser ou refaire Beckwood Trucks** (pose la place de retrait et relie les véhicules ; relançable).
- Vérifier en jeu : achat d'un véhicule (au magasin / livré), ramener un véhicule, dialogue du sellier, choix du vendeur ajouté.

## Pièges
- Ne jamais écrire un graphe de dialogue sur le disque pendant qu'il est ouvert dans l'éditeur : passer par Unity (code en
  `[InitializeOnLoadMethod]` qui modifie l'asset, puis `ExportYarn.Ecrire`).
- Les fiches (`ProfilPnj`) sont renommées d'après leur nom (« Vendeur de Beckwood Trucks.asset ») : ne pas compter sur leur chemin.
- « Propriétés du joueur » n'existe pas en un seul endroit : `ProprietesJoueur` prend les zones qui ont son PC (habitations) et les
  terrains achetés aux Fox. Rien n'est sauvegardé sur la carte principale (argent, véhicules, terrains…).
- Compiler hors Unity : `dotnet exec <sdk>/Roslyn/bincore/csc.dll -target:library -out:… @args4.rsp` (rsp dans le dossier de travail de
  la session ; ajouter chaque nouveau fichier).

## Prochaine étape (son plan)
1. Finir de **poser tous les commerçants et PNJ dont le joueur a besoin** sur la carte (reste à voir : garage, autres services).
2. Puis **la vie des PNJ** (le « cerveau »).
3. Puis **la liste de missions** (il fera une liste d'idées, après la boucle de jeu simple).
- Plus tard : la police (proprement), s'interposer dans une bagarre, la sauvegarde de la carte principale, le rythme de la renommée.

# Négocier avec la boucherie : prendre un client aux Hill (prototype REFUSÉ)

**Refusé par Benjamin après essai (2026-12-16)** : « pas d'enjeu », « c'est juste le gameplay en lui-même que j'aime pas du tout ». Ne pas le
continuer ni le relier au jeu ; le code reste tant qu'il n'a pas demandé de le supprimer.

Relu le 2026-12-16 (création ; compile, pas encore essayé en jeu). Dossier : `Assets/Ranch/Scripts/Economie/`.

## Pourquoi

Benjamin, 2026-12-16 : « ce qui me pose problème, c'est comment faire en sorte de pouvoir avoir un client des Hill et comment fournir tes
propres bêtes », « une vraie mécanique de jeu où le joueur il peut choisir » ; puis « j'aime beaucoup ce que tu proposes », « tu mets des bêtes
fictives et on voit comment ça marche en jeu ». La question du prototype : **est-ce que promettre, livrer et prendre leur part est amusant ?**
Le sabotage viendra après.

## Comment ça marche

- **Les parts** : la boucherie a besoin de **10 bêtes par semaine** (une semaine = 3 min). Au début les Hill les livrent toutes, à 1 000 $.
- **Négocier** (dialogue du boucher, graphe `NegociationBoucher`) : le joueur choisit la **quantité** par semaine (2, 4, 6, 8, 10) et le
  **prix**. Plus il est cher, plus le boucher en veut d'un coup pour lâcher les Hill :

| Prix du joueur | Au moins, par semaine |
|---|---|
| 800 $ | 2 |
| 900 $ | 4 |
| 1 000 $ (celui des Hill) | 6 |
| 1 100 $ | 8 |

- **Le risque** : rien n'empêche de promettre plus que ce qu'on a (4 bêtes prêtes au départ).
- **Marché conclu** : la part des Hill baisse **tout de suite** (leurs bêtes en trop ressortent et rentrent chez eux) et une semaine entière
  commence pour livrer. Renégocié plus tard (seulement la semaine livrée) : à partir de la semaine d'après.
- **Livrer** : [E] sur une bête (elle suit, en file), aller à l'ouverture de l'enclos de la boucherie : celles qui sont dues entrent seules,
  payées une à une ; les autres restent avec le joueur. [E] sur une bête qui suit : elle rentre seule à l'enclos du joueur.
- **Tenue** : chaque semaine tenue d'affilée baisse de 2 ce que le boucher exige (la confiance). **Ratée** : les Hill reprennent tout, confiance à
  zéro, il ne négocie plus pendant une semaine.
- **Le troupeau** : chaque fin de semaine, une bête adulte **gardée** donne un veau, adulte la semaine d'après. Tout livrer = plus de veaux.
- **Le marché** : 4 bêtes par semaine, 800 $ ([E] : achetée, elle suit). Départ : 1 500 $, 4 bêtes, 2 veaux.

## Ce qui se voit

Bêtes **noires = les Hill**, **brunes = le joueur** : dans l'enclos de la boucherie, dans les files (celle de l'homme des Hill raccourcit
quand celle du joueur s'allonge), et sur le **tableau des fournisseurs** de la façade (`ArdoiseFournisseurs` : 10 vaches peintes, pâle =
promise mais pas livrée ; « HILL 6 · 1000 $ / JOHN 4 · 900 $ »). À l'écran, seulement l'objectif « Livrer 2/4 bêtes à la boucherie ».

## Le code

- `NegociationBoucherie` : tout l'état et **tous les chiffres** (inspecteur, FICTIFS). `DialoguesNegociation` : les cartes du dialogue.
- `BeteFictive` (corps de `VacheDecor` ; pas un `Bovin` : ni besoins, ni âge, ni poids), `EnclosFictif`, `FileDeBetes` (elles marchent dans les
  pas du meneur), `ConvoiDesHill` (l'homme des Hill), `EssaiNegociation` (argent de départ, vitesse).
- `Editor/Outils/SceneEssaiNegociation.cs` : la scène `Scenes/Essais/NegociationBoucherie.unity`, le boucher (fiche de Sam Miller copiée) et
  son dialogue (créé s'il manque, jamais retouché ensuite), la fenêtre.

## L'essai

« Outils et debug » > **TOUT LANCER : négocier avec la boucherie**. Fenêtre « Négocier : en direct » : parts, promesse, ce que le boucher
accepte, « Finir la semaine », « +2 bêtes », « +1 000 $ », vitesse ×1 / ×3 / ×6. Journal : `Logs/Tests/negociation_boucherie.txt`.

## Pas encore / limites connues

- **Rien n'est sauvé** (prototype).
- Attendre sans contrat ne coûte rien et le troupeau grandit quand même : à équilibrer si la mécanique plaît.
- Les Hill ne réagissent pas (ni colère, ni sabotage) ; un seul commerce ; rien n'est relié au vrai troupeau, au van ni à la renommée.

---
name: fin-de-conversation
description: Clôt une conversation de travail avant un /clear : écrit l'état du projet dans Docs/HANDOFF.md, reporte les décisions de game design dans leurs fiches, vérifie les fiches Docs/ touchées et propose un commit. Seulement quand Benjamin tape /fin-de-conversation.
disable-model-invocation: true
---

Benjamin va vider la conversation (`/clear`). Tout ce qui n'est pas écrit dans un fichier sera perdu. Ton travail : que la
prochaine conversation reparte exactement d'ici, sans qu'il ait à réexpliquer quoi que ce soit.

Ne code rien de nouveau ici. Ne commite rien sans son « oui ».

## 1. Faire le point (pour toi, pas encore à l'écran)

Relis la conversation et classe tout ce qui s'y est passé :

- **Validé en jeu** par Benjamin (il l'a dit explicitement).
- **Codé, pas encore vu en jeu** : ce qu'il doit regarder, et où (nom clair de l'outil dans « Ranch > Outils et debug »).
- **Décisions de game design** : ce qui a été décidé, refusé (avec sa raison), et les questions restées ouvertes.
- **Noté pour plus tard** par Benjamin.
- **Pièges** découverts (ce qui a coûté du temps et coûterait encore).

Si un point est flou (validé ou pas ? décidé ou juste évoqué ?), **demande-le à Benjamin en une seule question groupée**
avant d'écrire. Mieux vaut une question qu'une passation fausse.

## 2. Les décisions de game design

Normalement déjà écrites au fil de la conversation (règle de `CLAUDE.md`). Ici, tu **rattrapes celles qui ont été oubliées**.

Chaque décision ou refus de la conversation va dans la fiche du système concerné (`Docs/…md`), section décisions, avec la date
du jour. Si `Docs/Vision.md` existe et que la décision touche le jeu entier (piliers, boucle, ton), elle va là.
Une question ouverte s'écrit comme telle (« À décider : … »), jamais comme une décision.

## 3. Les fiches `Docs/`

Pour chaque système dont le comportement a changé dans la conversation : sa fiche décrit l'état actuel et sa date « Relu le »
est celle du jour. Corrige ce qui manque. Une fiche décrit l'état actuel, pas l'historique des essais.

## 4. Réécrire `Docs/HANDOFF.md`

**Réécris le fichier entier**, ne rajoute pas à la suite : c'est une photo de l'état actuel, pas un journal. Reprends de
l'ancien fichier seulement ce qui est encore vrai (points « à régler plus tard » non faits, pièges encore valables).

Structure fixe :

```
# Passation — <date du jour> (<les sujets en quelques mots>)

Dernier commit : <hash court et titre, depuis `git log -1 --oneline`>. Pas encore commité : <liste courte, ou « rien »>.

## En cours
<le sujet sur lequel on s'est arrêté, où on en est exactement, la prochaine action>

## Codé, PAS encore vu en jeu
<quoi regarder, et l'outil à lancer>

## Validé en jeu (depuis la dernière passation)

## Décisions de design prises (le détail est dans les fiches)
<une ligne par décision + la fiche où elle est écrite>

## À régler plus tard (noté par Benjamin)

## Pièges
```

**Court** : 80 lignes au plus, une idée par ligne, deux phrases au plus par ligne. Le récit des essais n'y va pas.

Ne recopie pas les règles de `CLAUDE.md` dans la passation : il est déjà lu à chaque conversation.

## 5. Ranger

- `Docs/EnCours.md` : 40 lignes au plus, sans les points validés. Ce qui attend va dans `Docs/ResteAFaire.md` (100 lignes au plus). Rien sur le site ni les packs : `D:\HogarthDreams\EnCours.md`.
- Si des captures ont été faites pendant la conversation : `Tools/Test/nettoyer-captures.ps1`.
- Si des lignes de diagnostic provisoires (logs de debug) ont été ajoutées et que le sujet est validé : les lister dans
  « À régler plus tard », ne pas les retirer sans accord.

## 6. Rappel d'optimisation (automatique, quelques secondes, aucun agent)

Compte les scripts du jeu modifiés depuis le dernier passage de l'optimiseur :
`git diff --name-only optim-last -- Assets/Ranch/Scripts` (si le tag `optim-last` n'existe pas : depuis le début du dépôt).
Si **20 scripts ou plus** ont changé, prévois une ligne pour la fin : « N scripts ont changé depuis la dernière optimisation :
pense à `/agent-optimisation` avant le trailer ou une version Steam, ou si le jeu rame. » Sous 20 : rien. Ne lance pas l'optimiseur.

## 7. Rendre la main

Montre à Benjamin, court :

1. Ce que contient la nouvelle passation (les titres et 1 ligne chacun).
2. Les fiches mises à jour.
3. Le rappel d'optimisation, s'il y en a un.
4. **Seulement si du code C# a changé pendant la conversation** (`git status` / `git diff --name-only` : des `.cs`) : demande
   « Relire le code avant le commit ? (environ 2 min) ». Ne la lance **pas** sans son oui. S'il dit oui : `/code-review low`
   sur les modifications non commitées, montre ce qui a été trouvé, corrige seulement ce qu'il valide. Aucun `.cs` modifié : ne
   pose pas la question.
5. Une proposition de commit : les fichiers, et un message qui ne nomme **que ce qui est validé** (un commit par mécanique
   validée si plusieurs). Demande : « Je commite et je pousse ? » (pousser = la sauvegarde sur GitHub, sans place en plus sur
   son PC).

Puis dis-lui qu'il peut faire `/clear`.

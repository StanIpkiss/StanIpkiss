---
name: agent-optimisation
description: Cherche des optimisations de performance invisibles pour le joueur via l'agent optimiseur, présente le rapport, puis n'applique que celles validées par l'utilisateur.
disable-model-invocation: true
---

Tu mènes une optimisation en deux phases. Ne passe jamais à la phase 2 sans la réponse de l'utilisateur.

## Phase 1 : rapport (aucune modification)

1. **Déterminer le périmètre.**
   - Si un périmètre est précisé ici (système, dossier, symptôme), utilise-le : $ARGUMENTS
   - Sinon, si le tag `optim-last` existe, liste les fichiers modifiés depuis :
     - `git diff --name-only optim-last` (modifs commitées et non commitées)
     - `git ls-files --others --exclude-standard` (nouveaux fichiers non suivis)
     Garde uniquement les scripts `.cs` sous `Assets/Ranch/Scripts/`. Si la liste est vide, dis qu'il n'y a rien de nouveau à optimiser et arrête-toi.
   - Sinon, analyse tout `Assets/Ranch/Scripts/` et signale que le tag `optim-last` sera posé pour les prochaines fois.
2. Lance l'agent `optimiseur` avec l'Agent tool (`run_in_background: false`), en lui transmettant le périmètre et cette consigne : **« Mode analyse seule : ne modifie, ne crée et ne supprime aucun fichier. Renvoie un rapport numéroté, classé par gain estimé, avec fichier:ligne, le problème, la correction proposée, pourquoi elle est invisible pour le joueur, et le risque. Sépare ce qui touche scènes, prefabs, réglages ou visuel (à valider) du reste. »
3. Présente son rapport à l'utilisateur, tel quel ou légèrement résumé, en gardant la numérotation et les références `fichier:ligne`.
4. Ne déplace **pas** encore le tag `optim-last` : si Benjamin n'applique rien, les points trouvés doivent rester dans le périmètre du prochain passage.
5. Termine en demandant quelles optimisations appliquer, par exemple : « Lesquelles j'applique ? (ex. `1, 3, 5`, `toutes les sûres`, `aucune`) ».
6. ARRÊTE-TOI là. Ne modifie aucun fichier dans cette phase.

## Phase 2 : application (seulement après la réponse de l'utilisateur)

- Applique uniquement les points explicitement validés (via l'agent `optimiseur` en lui donnant la liste exacte, ou directement).
- Relis chaque fichier avant de le modifier ; si le code a changé depuis le rapport, signale-le au lieu de forcer.
- Aucun changement de réglage, de scène, de prefab ou de visuel sans validation explicite du point concerné.
- Vérification rapide : compilation (résultat réel), pas de banc d'essai. Dis à Benjamin ce qu'il doit regarder en jeu.
- Une fois les points validés appliqués (ou si Benjamin répond `aucune` en connaissance de cause), déplace le tag : `git tag -f optim-last HEAD`. Si des points sont refusés mais à garder pour plus tard, note-les dans « À régler plus tard » de `Docs/HANDOFF.md`.
- Mets à jour la fiche `Docs/` des systèmes dont le fonctionnement a changé (avec la date « Relu le »).
- Termine par la liste de ce qui a été modifié et de ce qui a été ignoré, avec la raison.
- Ne commite rien toi-même : propose à l'utilisateur de commiter s'il est satisfait.

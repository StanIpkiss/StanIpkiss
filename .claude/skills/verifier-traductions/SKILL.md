---
name: verifier-traductions
description: Vérifie les traductions du jeu via l'agent traductions (textes non traduits, table anglais.txt), présente le rapport, puis n'applique que ce que Benjamin valide.
disable-model-invocation: true
---

Tu mènes une vérification des traductions en deux phases. Ne saute jamais la phase 2.

## Phase 1 : rapport (aucune modification)

1. **Le périmètre.**
   - Si Benjamin en donne un ici, utilise-le : $ARGUMENTS (« complet » = tout le jeu, scènes et prefabs compris).
   - Sinon, si le tag `trad-last` existe : les fichiers changés depuis (`git diff --name-only trad-last` et
     `git ls-files --others --exclude-standard`), en gardant les `.cs` de `Assets/Ranch/Scripts/`, les `.yarn` et `anglais.txt`.
     Liste vide : dis qu'il n'y a rien de nouveau à vérifier et arrête-toi.
   - Sinon : tout `Assets/Ranch/Scripts/`, les `.yarn` et la table (sans scènes ni prefabs), et dis que le tag sera posé ensuite.
2. Lance l'agent `traductions` (Agent tool, `run_in_background: false`) avec le périmètre et : « Mode analyse : ne modifie aucun
   fichier. »
3. Présente son rapport, légèrement résumé, en gardant la numérotation, les `fichier:ligne` et les lignes prêtes à coller.
4. Demande : « J'ajoute à la table toutes les traductions proposées ? Et dans le code, lesquels je branche ? (ex. `tout`, `1, 3`,
   `aucun`) ». Arrête-toi là.

## Phase 2 : application (après sa réponse)

- Relance l'agent `traductions` en mode application avec la liste exacte validée (ou applique directement si c'est court).
- Code modifié : compile. Dis à Benjamin quel écran regarder en anglais (menu [F10], boutons Français / English).
- Pose le tag : `git tag -f trad-last HEAD`. Des points refusés mais à garder : dans « À régler plus tard » de `Docs/HANDOFF.md`.
- Termine par ce qui a été ajouté, modifié, ignoré. Ne commite pas : propose-le.

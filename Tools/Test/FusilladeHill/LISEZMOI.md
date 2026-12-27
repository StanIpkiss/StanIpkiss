# Banc d'essai de la fusillade avec les Hill

Fait se battre le vrai code (`TireurHill`, `HommesEtVoitures`, `ReglagesLivraison`) hors d'Unity : John arrêté, un pick-up en travers devant, un derrière la remorque, quatre hommes armés. `FauxUnity.cs` remplace Unity ; les chances de toucher y sont recopiées de `ArmePnj` et `ReglagesRanch` : à remettre d'accord si elles changent. Rien n'est écrit dans le projet.

- Compiler : `dotnet build banc.csproj -c Release` ; le programme : `%TEMP%\FusilladeHill\bin\banc.exe`
- `banc.exe 200` : 200 combats par façon de jouer (debout, en courant, à l'abri, au volant) ; `banc.exe 60 7 "debout, tire"` : la partie 7 seconde par seconde
- `banc.exe arrivee 300` (`BancArrivee.cs`) : John arrive en roulant sur le barrage, s'arrête ou fonce, tire de sa fenêtre ou descend ; seul, puis avec son homme de main ; variable `AMI` : l'adresse de cet homme. Le tir du passager y est recopié en gros de `TirPassager`
- `banc.exe allie 300` (`BancAllie.cs`) : John bloqué, à pied avec son homme de main, quatre Hill tout près ; mesure le temps où cet homme reste PLANTÉ (vu d'un Hill, ni tir ni mouvement) ; `banc.exe allie 3 1` : la partie 1, demi-seconde par demi-seconde
- variables pour essayer un réglage : `PREC`, `DEG`, `ENS`, `CA` et `CB` (temps caché), `BA` (balles par sortie), `PAT`

Pas dedans : l'adresse de John est supposée (75 % de près, 35 % à 24 m), les haies, l'animation.

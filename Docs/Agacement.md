# Quand le joueur bloque quelqu'un

Relu le 2026-12-21 (création). Essayé avec les Hill qui reculent : « merci c'est niquel ». Pas encore vu : le camion de l'abattoir, les voitures de la ville.

**Décidé** (Benjamin, 2026-12-21) : « c'est pour tout le jeu : quand je bloque une situation, il faudrait que les Hill ou quelqu'un d'autre s'énerve et me le fait
ressentir… sortir de la voiture, venir vers moi et dire : bouge de là… s'ils voient que je bouge pas, ils commencent vraiment à s'énerver, et là ça rentre en bagarre ».

**Décidé** (Benjamin, 2026-12-21, le camion de l'abattoir lui avait foncé dessus alors qu'il était garé) : « il faut que ça soit plus intelligent… elle peut dévier sa trajectoire,
ok, c'est intéressant, mais elle va pas venir à chaque fois et se confronter ». Donc **contourner d'abord, venir le voir en dernier recours**. Codé, à essayer.

## Avant de râler : passer à côté

- Les Hill qui livrent et le camion de l'abattoir (`PiloteTrajet.Habile`, `PiloteHabile.cs`) : ils prévoient où leurs roues les emmènent et freinent à temps ; obstacle immobile
  (véhicule garé, personne qui ne bouge pas, mur) : ils cherchent un passage, marche arrière comprise (`DetourVehicule`), et rejoignent leur trajet ; ce qui bouge : ils attendent.
- Ils ne descendent que si `Coince` : aucun passage trouvé en deux essais, ou quelqu'un qui bouge devant eux depuis 12 s. En reculant vers le quai : comme avant.
- Les voitures de la ville : elles braquent d'abord vers un côté libre ; le conducteur ne descend qu'après 6 s.
- Quai gardé par une remorque vide : 15 s sans bouger avant qu'un Hill vienne ; si le joueur la déplace, personne ne vient.

## Ce qui se passe

1. Un véhicule de PNJ est arrêté parce que le joueur est dans les 4 m devant lui (derrière, s'il recule). Compte aussi : son cheval, ses bêtes (pas celles déjà dans un
   enclos de vente), le véhicule qu'il conduit ou a laissé là, sa remorque. Le joueur doit être à moins de 25 m.
2. Aucun passage à côté : au bout de 3 s, quelqu'un **descend et vient le voir** : « Hé, bouge de là. » (ou « bouge ton véhicule »).
3. Environ 5 s après, il **insiste**, fâché.
4. Environ 4 s après, **bagarre** (`CombattantPnj`). Un homme des Hill se bat toujours ; les autres selon leur caractère (tempérament d'au moins 40, peur sous 70), sinon ils
   continuent de râler. Le joueur au volant ou à cheval : pas de coups, il râle.
5. Le joueur **s'écarte** : « Ah, quand même. », il remonte et ils repartent. Bloqué de nouveau dans les 90 s, il commence déjà fâché.

Les temps sont plus courts pour un sanguin (× 0,6 à 1,4). Il ne s'approche pas pendant que le joueur vise ; il ne dit rien pendant une autre conversation.

## Qui est relié

| Qui | Qui descend | Où |
|---|---|---|
| Les Hill qui livrent (rue, recul, sous la rampe, départ, quai gardé par une remorque vide) | le passager | `LivraisonHill` |
| Le camion de l'abattoir | l'aide | `AbattoirCentral.Rouler` |
| Les voitures de la ville | le conducteur | `ConducteurPnj` |

**Pas reliés** : la patrouille des Hill et le vol de bêtes (ils ont déjà leurs réactions), un PNJ à pied (il contourne le joueur). Aucun effet sur le statut ou la renommée en
plus de ceux d'une bagarre. **Pas sauvé** : une dispute en cours ne reprend pas au chargement.

## Le code

- `Combat/Agacement` (sur le PNJ) : la dispute, `Regler(gene, parVehicule, noter)`. Pour un nouveau cas : l'appeler avec « est-ce encore bloqué ? », puis remettre le PNJ à sa tâche.
- `Vehicules/EquipageBloque` (sur le véhicule) : voit le blocage, garde le véhicule à l'arrêt (`VehiculeAMoteur.Retenu`). Le conducteur donne `Arrete`, `Descendre`, `Remonter`, et
  `Arriere` s'il recule.
- Les phrases : Ranch > Dialogues, Systèmes, « Le joueur bloque quelqu'un » (`BougeDeLa`), créé une fois s'il manque (`DialogueBougeDeLa.cs`), jamais retouché. Cartes « Si… » : `DialoguesAgacement`.
- Réglages : ReglagesRanch, « Quelqu'un que le joueur bloque » (`agacementAvantDescendre`, `AvantInsister`, `AvantBagarre`, `Souvenir`).
- Essai : « Livrer à l'abattoir » > « LES HILL LIVRENT, ET JE BLOQUE LE QUAI », « JE LIVRE, ET LES HILL ARRIVENT », et en jeu « LES HILL ARRIVENT MAINTENANT ». « LE CAMION, ET JE SUIS GARÉ SUR SA ROUTE ». Journal (lignes « (conduite) ») : `Logs/Tests/negociation_boucherie.txt`.

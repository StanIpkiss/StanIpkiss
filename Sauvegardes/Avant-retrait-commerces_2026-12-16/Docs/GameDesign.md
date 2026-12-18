# Game design : la conquête de Beckwood

Relu le 2026-12-11. Source : le récapitulatif de Benjamin (Hogarth, tableau Beckwood) et les décisions du Studio (DEC-002 à DEC-004).

**Cette fiche fait foi pour le game design.** Le game design est en refonte : les anciennes mécaniques (`ClansMecaniques.md`,
`BoucleClans.md`, `MarcheViande.md`, missions, renommée, permis…) **ne sont plus forcément des règles**. Avant de s'appuyer sur l'une
d'elles, vérifier qu'elle n'entre pas en conflit avec cette fiche ; en cas de doute, demander à Benjamin.

Chaque point porte son état : **[Décidé]** (Benjamin l'a dit ou validé), **[Proposition]** (direction, rien de programmé),
**[Ouvert]** (à définir, ne rien inventer). On ne code que le décidé, et seulement ce que Benjamin demande.

## 1. La vision

- **[Décidé]** Pas seulement un simulateur de ranch : un jeu de **progression, de conquête économique et de pouvoir**.
- **[Décidé]** Le joueur commence simple éleveur dans une ville tenue par des clans ; il développe son activité, s'enrichit, rachète des
  entreprises et gagne du pouvoir.
- **[Décidé]** **But final : prendre le contrôle de la mairie**, tenue par les Hill, **sans élections**.
- **[Décidé]** La phrase qui guide tout : **« Au début, le joueur dépend de Beckwood. À la fin, Beckwood dépend du joueur. »**

La question à garder en tête pour chaque mécanique : **comment le joueur sent-il sa montée en puissance ?**

## 2. Les phases (une direction, pas une progression imposée)

| Phase | Le joueur… |
|---|---|
| 1. Survivre | dépend des commerces et du pouvoir des clans |
| 2. Se développer | agrandit son ranch, ses revenus montent |
| 3. Investir | rachète des commerces, construit son réseau économique |
| 4. Dominer | affaiblit les clans et prend leurs richesses |
| 5. Gouverner | prend la mairie et doit garder son pouvoir |

**[Décidé]** Ce n'est pas un chemin linéaire : le joueur peut mélanger les phases.

## 3. Les clans

| Clan | Possède |
|---|---|
| Hill | Beckwood Hardware, la Sellerie, la Mairie |
| Reed | Reed Feed & Supply |
| Fox | Fox Realty |

- **[Décidé]** Les **Hill** sont le pouvoir dominant. Revenus : leurs commerces, le **racket**, le pouvoir de la mairie.
- **[Décidé]** Le joueur doit **sentir les contraintes** de leur pouvoir : il ne peut pas tout faire librement au début.
- **[Ouvert]** Les dépenses des clans ; comment leur influence s'exerce concrètement.

## 4. Les commerces

| Commerce | Propriétaire | Activité |
|---|---|---|
| Beckwood Hardware | Hill | quincaillerie, seaux, brouettes |
| Sellerie | Hill | selles, licols, longes |
| Reed Feed & Supply | Reed | foin, grain, poules, œufs |
| Fox Realty | Fox | immobilier |
| Beckwood Trucks | indépendant | véhicules, remorques |
| Boucherie / Abattoir | indépendant | vente d'animaux |
| Marché aux bêtes | indépendant | achat de bovins |
| Matériel agricole | indépendant | équipements agricoles |
| Vendeur de pâturages | indépendant | pâturages |

Pourquoi en racheter un :

| | Indépendant | Commerce d'un clan |
|---|---|---|
| Revenus | oui | oui |
| Réseau économique | oui | oui |
| Contrôler des ressources | peut-être | peut-être |
| Affaiblir un clan | non | **oui** |
| Pouvoir gagné | économique | économique **et** stratégique |

- **[Décidé]** Racheter des indépendants est **une possibilité**, pas un passage obligé.
- **[Décidé]** Un clan **ne vend pas de bon cœur** : le joueur doit pouvoir lui **causer des difficultés économiques** pour le forcer à céder.
- **[Ouvert]** Les conditions exactes de rachat.

## 5. L'économie (le système central)

Tout le reste doit en découler.

- **[Décidé]** L'économie **tourne même quand le joueur ne fait rien**.
- **[Décidé]** Un commerce ne gagne ni ne perd d'argent **au hasard** : sa situation vient de **vrais échanges** (clients, fournisseurs).
- **[Décidé]** Chaque commerce a un **stock**, une **trésorerie**, des **revenus** et des **dépenses** ; il dépend de ses clients et de son
  approvisionnement.
- **[Proposition]** Plus tard : des **chaînes** (une entreprise en fournit une autre) que le joueur peut influencer.

La règle de calcul, à chaque période : **trésorerie de demain = trésorerie d'aujourd'hui + revenus − dépenses.**

## 6. Les PNJ et leurs besoins

| PNJ | Rôle |
|---|---|
| Habitant | consomme |
| Éleveur | produit, vend, achète des ressources |
| Commerçant | achète et revend |

- **[Décidé]** La ville n'est pas un décor : ses habitants **font** son économie.
- **[Décidé]** La chaîne : **besoin → action dans le monde → transaction → conséquence économique → conséquence visible en jeu**.
  Exemple : l'habitant a faim, va au magasin, achète, repart ; le commerce gagne de l'argent et perd du stock.
- **[Décidé]** Premier besoin testé : **la faim**.
- **[Décidé]** On ne simule **pas encore** tous les besoins des habitants, ni chaque bête des ranchs PNJ.
- **[Ouvert]** Le nombre d'éleveurs et leur place sur la carte.

## 7. Prospérité et déclin d'un commerce

- **[Décidé]** Un commerce peut **prospérer ou décliner tout seul**, et le joueur doit **le voir dans le monde**.
- **[Proposition]** Quatre états (pas encore de seuils) :

| État | Ce qu'on voit |
|---|---|
| Prospère | rayons pleins, il se réapprovisionne normalement |
| En difficulté | il a du mal à renouveler ses marchandises |
| En crise | les marchandises deviennent rares |
| Fermé | il ne peut plus continuer |

- **[Décidé]** **Un rayon vide n'est pas une faillite** : un commerce prospère peut tout vendre. Ce qui montre les difficultés, c'est de
  **ne pas pouvoir se réapprovisionner, durablement**.

## 8. Prendre le pouvoir

- **[Proposition]** Direction : racheter des commerces, contrôler des ressources, perturber des chaînes d'approvisionnement, affaiblir les
  revenus des clans. Prendre leurs entreprises baisse leurs revenus et monte les siens. À la fin, **forcer les Hill à céder la mairie**.
- **[Ouvert]** Les actions concrètes. **Ne pas les inventer avant d'avoir testé l'économie.**

## 9. Le ranch

- **[Proposition]** Une progression naturelle : **poules** (début) → **bovins** (développement) → **chevaux** (activités avancées).
- **[Décidé]** Le joueur reste **libre** de ses activités ; pas de progression entièrement linéaire.
- **[Ouvert]** Les **permis** (vendre des bêtes plus cher) : évoqués, **à confirmer** dans ce nouveau game design.

## 10. La feuille de route

On construit l'économie **un prototype à la fois**.

| Prototype | Contenu | État |
|---|---|---|
| 1. Économie autonome | besoins des PNJ, achats, transactions, stocks, trésorerie, conséquences visibles | **en cours** : la boucherie (`EconomieBoucherie.md`, DEC-002 à DEC-004), à essayer |
| 2. Santé financière | prospérité, dépenses, difficultés, déclin naturel | à venir |
| 3. Influence du joueur | le joueur agit sur l'économie existante | à venir |
| 4. Acquisition | le joueur prend possession d'un commerce | à venir (un rachat simple existe déjà dans le prototype 1) |
| 5. Pouvoir économique | vérifier ce que rapporte la possession des commerces | à venir |

## 11. Ce qui heurte les anciennes règles (à trancher avec Benjamin)

Notés ici pour ne pas les appliquer en silence ; **aucun n'est tranché**.

- **Le cœur du jeu** : le 2026-12-01, « élever et dresser » ; maintenant, la conquête économique. Les deux vont-ils ensemble (le ranch =
  le moteur des revenus) ?
- **Le but final** : en novembre, « 100 de notoriété chez un clan puis tuer son chef » (`ClansMecaniques.md`) ; maintenant, la mairie
  par l'économie, sans élections. La force (armes, combat) garde-t-elle une place ?
- **La boucherie** : dans `MarcheViande.md`, elle est aux Hill ; ici, indépendante.
- **Les Hill** : avant, police, shérif et banque (HILL NATIONAL BANK) en plus ; ici, seulement Hardware, Sellerie, Mairie.
- **La renommée** (paliers, boucle de vente validée le 2026-12-10) et le **respect des clans** n'apparaissent pas ici : on les garde ?
- **Les permis** : un chantier était ouvert (`EnCours.md`, 2026-12-09) ; ils sont maintenant « à confirmer ».
- **La dette des Hill** et le tutoriel (Stanley) : toujours le point de départ de la phase « Survivre » ?

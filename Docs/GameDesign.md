# Game design : devenir le plus gros fournisseur de Beckwood

Relu le 2026-12-22 (commandes : délais et parts du troupeau décidés, § 8) ; 2026-12-21 (le but confirmé, la fin du jeu ouverte) ; 2026-12-17 (poids minimum par commerce ; nouveau cap : le plus gros fournisseur ; la mairie et l'achat de commerces : abandonnés). Source : le récapitulatif de Benjamin (Hogarth, tableau Beckwood) et les décisions du Studio (DEC-002 à DEC-004).

**Cette fiche fait foi pour le détail du game design ; la vision d'ensemble est dans `Vision.md`.** Le game design est en refonte : les anciennes mécaniques (`ClansMecaniques.md`,
`BoucleClans.md`, missions, renommée, permis…) **ne sont plus forcément des règles**. Avant de s'appuyer sur l'une
d'elles, vérifier qu'elle n'entre pas en conflit avec cette fiche ; en cas de doute, demander à Benjamin.

Chaque point porte son état : **[Décidé]** (Benjamin l'a dit ou validé), **[Proposition]** (direction, rien de programmé),
**[Ouvert]** (à définir, ne rien inventer), **[Direction]** (le cap de Benjamin, il le travaille encore), **[Abandonné]**. On ne code que le décidé, et seulement ce que Benjamin demande.

> **OÙ ON VA (Benjamin, 2026-12-16 ; il retravaille encore le game design : « je suis pas sûr, je suis un peu perdu en ce moment »)**
> - **[Direction] Devenir le PLUS GROS FOURNISSEUR de la carte** : « gravir les échelons comme ça, petit à petit, et manger les parts des
>   Hill » ; « c'est mon idée de base ».
> - **[Direction] L'image du jeu** : « tu pars de rien et à la fin, tu livres des livraisons énormes de bétail » : « des tonnes et des tonnes », alors
>   qu'au début on en vend quelques-uns (« 6-8 taureaux dans un camion » était une image : ce sera beaucoup plus).
> - **[Décidé] Les Hill PRODUISENT** : « ils ont des ranchs, avec du bétail, et ils les vendent, en grosse quantité ».
> - **[Décidé] Les Hill ont le MONOPOLE** : « ils gèrent la ville, un peu comme des gangsters » ; les commerces sont **fournis** par eux
>   (« c'est eux, ils leur donnent le bétail », « ils ont des prix »).
> - **[Décidé] L'ordre** : d'abord les Hill qui produisent et fournissent ; ensuite seulement, comment le joueur fournit à son tour.
> - **[Abandonné] Être maire / prendre la mairie** : « c'est plus du tout ce qui me donne envie de faire le jeu ».
> - **[Abandonné] Acheter et gérer des commerces** (code retiré). La boucherie du prototype continue de vivre seule.
> - **[Ouvert] La mécanique** : comment prendre aux Hill un commerce qu'ils fournissent. La négociation par dialogue a été essayée et
>   **refusée** (2026-12-16, § 8). Benjamin réfléchit : ne rien coder.
> - **[Direction] L'image du jeu avancé** (Benjamin, 2026-12-16) : le joueur a « un petit camion avec des bêtes » qu'il doit « protéger », parce que
>   les Hill « peuvent venir saboter, les voler » ; il les dépose au commerce. **Négocier** est possible dès le début, et
>   « plus tu es avancé et plus tu peux négocier des prix en ta faveur ». La confrontation avec les Hill sur la route : **plus tard**.
> - **[Décidé] Un commerçant tenu par les Hill a un PROBLÈME que le joueur peut résoudre** (Benjamin, 2026-12-16) ; « il faut trouver des raisons
>   qui sont intéressantes à jouer ». On valide les problèmes, puis on passe à un proto.
> - **[En cours] La rencontre** : « quand le joueur rencontre un commerçant, qu'est-ce qui se passe ? » : à fixer en premier.
> - **[Remis en question]** (Benjamin, 2026-12-22) **La première approche d'un commerçant** : « je suis pas encore fan », « donner une bête ou faire une mission », non, « à moins de trouver des
>   missions encore mieux » : « on sent pas le fait qu'on gagne la négociation », « c'est trop simple ». Il veut **sentir qu'il gagne l'accès** au commerçant. **[Ouvert]** : par quoi remplacer. Les deux
>   problèmes ci-dessous (Sam, supermarché) restent codés en attendant ; ne pas en faire d'autres sur ce modèle.
>   **[Refusé]** (même jour) Revenir quand sa vitrine est vide, avant les Hill, et gagner une première négociation difficile : « il faudrait qu'il regarde à chaque fois le magasin », « c'est que
>   du hasard ». **Ce qu'il cherche** : « un petit truc sympa », que le joueur sente « qu'il a un enjeu ».
>   **[Décidé : on teste la 1]** (Benjamin, 2026-12-22 : « On teste la première approche du commerçant : je mets mon argent sur la table. ») Validé le même jour (« on peut tester ça ») :
>   2 bêtes / 500 $, 4 / 1 000 $, 6 / 1 500 $ (« les chiffres, ils sont bons », « 2, 4, 6, c'est sympa, si le joueur il choisit ») ; raté : « on perd juste les sous et après on peut refaire ».
>   **Règle** (Benjamin, même jour) : une mécanique validée, on vérifie ensuite ses chiffres dans le tableau (Google Sheet), « pour que ça soit cohérent avec le jeu ». La 2 reste en réserve :
>   1. **Mettre son argent sur la table.** Le commerçant : « Les Hill me livrent toujours. Toi, qu'est-ce qui me le prouve ? » Le joueur choisit sa promesse et pose la mise en liasses, en 3 jours. Réussi : mise rendue, bêtes payées, il accepte de négocier ; plus la promesse est grosse, plus il fait confiance dès le
>      départ (4 : un peu ; 6 : client tout de suite). Raté : il garde l'argent. Faiblesse connue : il y a toujours une livraison au bout.
>   2. **Ta bête contre celle des Hill.** Pesées côte à côte devant le commerçant, la plus lourde gagne ; le poids des Hill est connu d'avance (ex. 560 kg). Perdu : pas de nouvel essai avant plusieurs
>      jours. Gagné : accès, et le joueur repart avec sa bête. Faiblesse connue : le résultat est connu d'avance.
>   **[Ouvert]** : ce que deviennent les problèmes de Sam et du supermarché (pour l'essai, la mise remplace celui de Sam).
> - **[Décidé] Le problème de Sam Miller, le boucher** (« oui ça me va pour Sam ») : les Hill lui vendent des bêtes maigres ; lui amener une belle
>   bête (500 kg) pour qu'il accepte de négocier. Régler un problème ne rapporte **pas d'argent** (Benjamin), sauf au supermarché : ses 6 bêtes sont payées au prix normal (Benjamin, 2026-12-21 : « il faut pas que ça soit gratuit »). Codé dans la scène d'essai, à essayer : `NegociationBoucherie.md`.
> - **[Décidé] Un poids minimum par commerce** (Benjamin, 2026-12-17 ; codé, à essayer) : chaque commerce a son seuil, pour chaque bête à chaque
>   livraison (avant : Sam ne regardait le poids que pour sa première bête). Trop légère : pas comptée, elle reste au joueur. Sam : 500 kg ; **une fois
>   fidèle, il propose en plus des commandes à 620 kg**, mieux payées (seul un taureau y arrive). Abattoir : 350 kg.
> - **[Décidé] Les prix qui vont avec** (« oui les prix me vont ») : Sam 1 000-1 100 $ au début, 1 150-1 250 $ fidèle, grosse commande 2 000-2 100 $
>   par bête, avant négociation ; abattoir 1,9 $/kg. 500 et 620 kg rapportent autant à la minute (environ 100 $ avec un veau mâle acheté 500 $).
> - **[Refusé] La carte « poids promis »** (2026-12-18, essayée : « t'as juste changé de carte », « pas fan »).
> - **[À l'essai] Marchander** (Benjamin, 2026-12-18 : « sentir l'enjeu », « beaucoup plus intéressant ») : accepter, demander plus (contre-offre),
>   partir ; la raison de partir : sa vitrine se vide (il paye plus), mais les Hill peuvent le livrer avant. Puis la boutique : avant / après,
>   des clients, nos produits (une couleur et un symbole). `NegociationBoucherie.md`.
> - **[Proposition] Les problèmes** (liste de Claude du 2026-12-16 ; un seul par commerçant, toujours le même pour lui ; pas encore confirmés un par un) :
>   les Hill lui vendent des bêtes maigres (élever une belle bête et la lui amener) ; ils ne l'ont pas livré, étal vide (des bêtes avant l'heure) ;
>   ils lui ont volé des bêtes (les reprendre la nuit) ; ils ont pris son cheval en gage (le ramener en le montant) ; ils ont pris son pick-up
>   (le retrouver, le ramener).
> - **[Refusé] Deux problèmes** (Benjamin, même jour, « ce que j'aime pas ») : les Hill viennent lui prendre de l'argent chaque semaine (être là, les
>   faire partir) ; il doit de l'argent aux Hill (payer sa dette).
> - **[Pour après] La satisfaction du client** (idée de Benjamin : « plus il est satisfait, plus le joueur aura de sous, pourra vendre plus de
>   bêtes ») : ce qui la fait monter et baisser reste à décider avec lui.

## 1. La vision

- **[Décidé]** Pas seulement un simulateur de ranch : un jeu de **progression, de conquête économique et de pouvoir**.
- **[Décidé]** Le joueur commence simple éleveur dans une ville tenue par des clans ; il développe son activité, s'enrichit
  et gagne du pouvoir (~~en rachetant des entreprises~~ : abandonné le 2026-12-16).
- **[Décidé]** (Benjamin, 2026-12-21) **Le but : être le plus gros fournisseur de la carte**, en montant les échelons et en prenant les parts des Hill.
  (~~Prendre le contrôle de la mairie~~ : abandonné le 2026-12-16.)
- **[Décidé]** La phrase qui guide tout : **« Au début, le joueur dépend de Beckwood. À la fin, Beckwood dépend du joueur. »**
  (Écrite avant le nouveau cap ; un fournisseur dont la ville dépend va dans ce sens. À confirmer avec lui.)

La question à garder en tête pour chaque mécanique : **comment le joueur sent-il sa montée en puissance ?**

- **[Ouvert]** **La fin du jeu** : pas encore trouvée (Benjamin, 2026-12-21 : « par la suite je verrai »).

## 2. Les phases (une direction, pas une progression imposée)

**À revoir avec le nouveau cap** : ces phases datent du 2026-12-11.

| Phase | Le joueur… |
|---|---|
| 1. Survivre | dépend des commerces et du pouvoir des clans |
| 2. Se développer | agrandit son ranch, ses revenus montent |
| 3. Investir | construit son réseau économique (~~rachète des commerces~~ : abandonné) |
| 4. Dominer | prend les parts des Hill |
| 5. ~~Gouverner~~ | ~~prend la mairie et doit garder son pouvoir~~ : abandonné |

**[Décidé]** Ce n'est pas un chemin linéaire : le joueur peut mélanger les phases.

## 3. Les clans

| Clan | Possède |
|---|---|
| Hill | Beckwood Hardware, la Sellerie, la Mairie ; des ranchs et leur bétail (2026-12-16) |
| Reed | Reed Feed & Supply |
| Fox | Fox Realty |

- **[Décidé]** Les **Hill** produisent du bétail dans leurs ranchs et le vendent en grosse quantité (2026-12-16). **[Ouvert]** : combien de
  ranchs, où, quelles bêtes ; leurs prix (imposés et chers, ou bas ?).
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

- **[Abandonné]** Racheter un commerce, indépendant ou d'un clan, et forcer un clan à vendre (2026-12-16, voir en tête).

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

## 8. Prendre les parts des Hill

- **[Direction]** Fournir de plus en plus de commerces et prendre petit à petit la place des Hill.
- **[Proposition, du 2026-12-11]** Contrôler des ressources, perturber des chaînes d'approvisionnement, affaiblir les revenus des clans.
  (~~Racheter des commerces~~, ~~forcer les Hill à céder la mairie~~ : abandonnés.)
- **[Décidé]** La « part » à prendre : le bétail que les Hill produisent et fournissent (§ 3).
- **[Décidé]** Pour prendre un client aux Hill, le joueur a **deux façons, au choix : NÉGOCIER ou SABOTER** (2026-12-16, « j'ai envie de
  faire les deux »). On travaille **d'abord la négociation, ensuite le sabotage**.
- **[Refusé après essai]** (2026-12-16, la 1re négociation, par dialogue, retirée : « c'est juste le gameplay en lui-même que j'aime pas du tout » ; il veut « vraiment un
  gameplay », avec « une évolution », pas choisir des réponses dans un dialogue) Les **parts** : un commerce a besoin de N bêtes par semaine, partagées
  entre les Hill et le joueur (10/0 au début). Négocier = choisir la **quantité** promise et le **prix** ; tenir = pouvoir demander plus de
  parts ; rater = les Hill les reprennent. Saboter = bloquer ou voler leurs livraisons : le rayon se vide, le commerçant a besoin du joueur.
- **[Décidé]** (Benjamin, 2026-12-16) Le PROBLÈME du commerçant est la **porte d'entrée** : le régler = être accepté, avoir le droit de lui vendre. Ensuite seulement vient la **négociation**, et c'est là que le curseur de fidélité monte ou descend, de « il s'en fiche » à « fidèle ». Le problème n'est pas une partie de la vente.
- **[Décidé]** (Benjamin, 2026-12-16) Négociation bien faite = le curseur de fidélité monte ; mal faite = il descend. Ce n'est PAS le prix obtenu qui le fait bouger. Il aime la **patience** du commerçant (« 3 essais par exemple ») ; la maquette à barre de prix : « dans l'ensemble c'est pas mal », à améliorer.
- **[Décidé]** (Benjamin, 2026-12-16 : maquette essayée : « j'aime beaucoup », « je suis vraiment fan ») Une bonne négociation = écouter : chaque refus du commerçant dit ce qui le gêne, et le joueur y répond en changeant le **prix**, le **nombre de bêtes** ou le **délai**. Répondre à côté = patience perdue ; accord avec sa patience intacte = la fidélité monte beaucoup ; 3 essais ratés = elle descend (la suite dépend du niveau, voir plus bas). **[Proposition]** de la maquette : sa première phrase laisse deviner ce qui compte pour lui ; on ne propose que les bêtes prêtes à temps ; accepter son offre sans négocier ne change pas la fidélité. Maquette : https://claude.ai/artifact/EgA4nA1AeafWPpAHhbmGMn
- **[Décidé]** (Benjamin, 2026-12-16) Plus il est fidèle, plus on peut **négocier** (pas seulement une meilleure offre de départ). **[Proposition]**, chiffres de la maquette : ce qu'il accepte au-dessus de son offre sans rien en échange, 0-30 $ / 50-100 $ / 120-200 $ / 200-320 $ par bête (s'en fiche / teste / client / fidèle) ; répondre à ce qui le gêne ajoute environ 200 $.
- **[Décidé]** (Benjamin, 2026-12-16) Patience à zéro : un **client** ou un **fidèle** ne part pas, il achète quand même à son prix de départ ; au niveau « il s'en fiche » ou « il te teste », il dit non et la vente est perdue. **[Proposition]** : la fidélité descend quand même un peu (−10 sur 100) pour un client ou un fidèle, −18 pour les autres.
- **[Décidé, à régler en jeu]** (Benjamin, 2026-12-16 : « ouais, j'aime bien, on peut tester ça ») Paliers de fidélité en bonnes négociations : 2 (il te teste), +4 (client), +6 (fidèle), 12 en tout. Accord avec toute sa patience = 1 ; patience entamée = ½ ; offre acceptée sans négocier = 0 ; négociation ratée = −1. Il veut maintenant l'essayer dans le jeu.
- **[Décidé]** (Benjamin, 2026-12-16) On parle d'abord : le joueur choisit de négocier dans le **dialogue**, l'écran ne s'ouvre jamais tout seul. Livraison pas faite à temps : il ne paye pas, la fidélité baisse, **le joueur garde ses bêtes**. Prototype codé dans sa scène d'essai, à essayer : `NegociationBoucherie.md`.
- **[Décidé]** Les Hill essayent de reprendre les clients du joueur ; il ne cède pas (pas de baisse de prix), il **fait pression sur les Hill**
  (2026-12-17, « le but est de garder et protéger son empire »). **[Ouvert]** : comment.
- **[Refusé]** Un client fidèle qui accepte une livraison des Hill, leur camion à arrêter (proposition de Claude, 2026-12-17) : « le client est
  fidèle donc il ne va pas accepter une commande des Hill, à moins que la fidélité diminue ». **[Ouvert]** : ce qui la fait baisser.
- **[Direction]** Un client fidèle ne se renégocie plus à chaque vente : un contrat (prix et nombre fixes), puis c'est lui qui écrit (2026-12-17, à tester).
- **[Décidé, à essayer]** (Benjamin, 2026-12-21 : « c'est pour tout le jeu ») Quand le joueur **bloque quelqu'un**, il le sent : on vient lui dire de bouger, on insiste, puis c'est la bagarre (`Agacement.md`).
- **[Refusé]** L'écran « balance » (maquette de Claude, 2026-12-16 : poser bêtes, cadeau, promesse contre le poids des Hill) : « pas du tout compréhensible ».
- **[Refusé]** Mener un grand troupeau à cheval jusqu'en ville (proposé par Claude le 2026-12-16 : « non, pas fan »).
- **[Ouvert, à revoir]** Ce que le joueur doit **sentir** : l'essai partait de « **j'ai pris un risque** » (il promet plus que ce qu'il a), puis, avec les
  semaines tenues, « je deviens quelqu'un » (le boucher accepte plus facilement).
- **[Ouvert]** Comment livrer de très grosses quantités à la fin : aujourd'hui, seulement un van (2 places, le grand 4 ; « jamais de
  camion », 2026-12-07). À voir quand on y sera.
- **[Décidé, à essayer]** (Benjamin, 2026-12-21 : « j'aimerai qu'on test ça ») **Un grand abattoir, seul point de livraison des bêtes** : on négocie
  chez les commerçants, on livre les bêtes à l'abattoir ; ses employés livrent ensuite des caisses de viande en ville, et le commerçant les
  récupère, les stocke et les met en vitrine. Le commerçant paye le joueur, comme avant (« pour l'instant on reste pareil ») ; les Hill livrent au même
  abattoir ; la première bête qui convainc Sam y passe aussi. Remplace la livraison de bêtes vivantes chez le commerçant (« je ne trouve pas ça logique »).
- **[Décidé, à essayer]** (Benjamin, 2026-12-21) **La vitrine montre le rapport de force avec les Hill** : « il faut qu'on voie vraiment que les Hill sont plus en
  avant quand on n'est pas fidèle avec le commerçant, c'est important ». Leurs places restent garnies, au premier rang ; la fidélité en donne au joueur.
  Ils livrent 4 bêtes à la fois. **[Proposé]** 1 caisse = 4 barquettes (`NegociationBoucherie.md`).
- **[Décidé, ensuite]** (même jour) **L'automatisation** : l'employé du joueur livre les bêtes à l'abattoir tout seul. C'est la réponse à sa crainte d'un
  seul point de livraison « répétitif ». **[Ouvert]** : quand et comment on la débloque, combien elle coûte.
- **[Décidé, à essayer]** (Benjamin, 2026-12-21) **Les Hill livrent à une heure au hasard entre 10 h et 17 h** (« 8 h, ça me paraît très tôt, le joueur doit s'occuper de son
  ranch »), toujours en vrai (« qu'il puisse voir que les livraisons se font ») : plus aucun remplissage la nuit, les caisses rouges se voient chez le commerçant.
  **Un jour sur deux** (« ok un jour sur deux »). Le joueur occupe le quai : ils attendent, puis **finissent par repartir** sans livrer (même jour).
  **[Proposé]** 4 bêtes ou 2 selon les places qu'ils tiennent ; ils attendent 90 s.
- **[Demandé]** (Benjamin, 2026-12-21) **Une règle globale et cohérente pour toutes les commandes** : « on ne saura pas combien de bêtes aura le joueur », ni ses pâturages, ni quand
  il débloque le supermarché ; « il faudrait qu'on trouve un game design global ». 7 jours de délai : trop long.
  Repères de temps : un jour = 15 min ; de la naissance à 500 kg, 27 min ; achetée adulte, 17 min ; un voyage, environ 6 min.
  **[Décidé]** (Benjamin, 2026-12-21) Délai : **3 jours**, « et on verra » en jeu. Le supermarché garde son minimum de 10 bêtes, que le joueur les ait ou non.
  **[Ouvert, pour plus tard]** **Comment on débloque les commerçants** : juste leur parler et recevoir une mission, « ça me paraît faible encore » ; « on n'est pas encore sur ça ».
  La part du troupeau : demander **tout** le troupeau est REFUSÉ (« il faudrait quand même qu'il ait du stock »). **Validé** (« nickel, ça me va ») : au supermarché, la moitié d'habitude,
  les trois quarts pour une promotion. Sam garde ses commandes selon ses bêtes prêtes.
- **[Ouvert]** Les actions concrètes. **Ne pas les inventer avant d'avoir testé l'économie.**

## 9. Le ranch

- **[Proposition]** Une progression naturelle : **poules** (début) → **bovins** (développement) → **chevaux** (activités avancées).
- **[Décidé]** Le joueur reste **libre** de ses activités ; pas de progression entièrement linéaire.
- **[Ouvert]** L'entretien des vaches et des taureaux : eau et foin seuls, « il n'y a pas vraiment de mécanique » (Benjamin, 2026-12-16).
- **[Décidé, à régler en jeu]** Le fumier (« j'aime bien ça ») : la santé vient du lieu ; trop de fumier la fait baisser ; ramassé et épandu, l'herbe repousse. Prototype : `Fumier.md`.
- **[Refusé]** Faire tourner les pâturages : essayé au tout début puis retiré, un petit terrain n'a pas la place pour deux pâturages.
- **[Pas convaincu]** Repérer et soigner la bête malade : « tu as 20 bêtes, comment tu fais pour checker ? » ; l'entretien doit tenir avec 20 bêtes.
- **[Refusé]** Préparer une bête avant la vente (enclos à part, meilleure nourriture, pesée) : « je suis pas fan » (2026-12-16).
- **[Décidé, à essayer]** Le marquage au fer des bêtes qu'on achète (2026-12-18 : « j'aimais bien l'idée », « il faudrait qu'on implémente cette mécanique ») ; on ne peut pas rater, un geste court et satisfaisant (pas un mini-jeu) ; le fer, offert au départ, vit sur son brasero. Ce qu'elle rapporte (validé le 2026-12-18) : une bête volée marquée est revendue par les Hill dans l'enclos d'un acheteur, où on peut la reprendre pendant 2 jours ; seuls les commerçants fidèles te préviennent ; sans marque, elle est perdue. Prototype : `Marquage.md`.
- **[Refusé]** Peser les bêtes avec un objet (balance au pied du van, bascule et couloir de tri au pâturage, 2026-12-18 : « pas réaliste », « ça prend trop de place ») : on garde le poids donné par le lasso.
- **[Ouvert]** Les **permis** (vendre des bêtes plus cher) : évoqués, **à confirmer** dans ce nouveau game design.

## 10. La feuille de route

On construit l'économie **un prototype à la fois**.

| Prototype | Contenu | État |
|---|---|---|
| 1. Économie autonome | besoins des PNJ, achats, transactions, stocks, trésorerie, conséquences visibles | **en cours** : la boucherie (`EconomieBoucherie.md`, DEC-002 à DEC-004), à essayer |
| 2. Santé financière | prospérité, dépenses, difficultés, déclin naturel | à venir |
| 3. Influence du joueur | le joueur agit sur l'économie existante | à venir |
| 4. Acquisition | ~~le joueur prend possession d'un commerce~~ | **abandonné** le 2026-12-16 |
| 5. Pouvoir économique | ~~vérifier ce que rapporte la possession des commerces~~ | **à redéfinir** : le joueur fournisseur |

## 11. Ce qui heurte les anciennes règles (à trancher avec Benjamin)

Notés ici pour ne pas les appliquer en silence ; **seul le but est tranché** (2026-12-21).

- **Le cœur du jeu** : le 2026-12-01, « élever et dresser » ; maintenant, devenir le plus gros fournisseur. Les deux vont-ils ensemble (le ranch =
  le moteur des revenus) ?
- **Le but final** : en novembre, « 100 de notoriété chez un clan puis tuer son chef » (`ClansMecaniques.md`) ; maintenant, devenir
  le plus gros fournisseur (**tranché le 2026-12-21** ; la fin du jeu reste ouverte). La force (armes, combat) garde-t-elle une place ?
- **Les Hill** : avant, police, shérif et banque (HILL NATIONAL BANK) en plus ; ici, seulement Hardware, Sellerie, Mairie.
- **La renommée** (paliers, boucle de vente validée le 2026-12-10) et le **respect des clans** n'apparaissent pas ici : on les garde ?
- **Les permis** : un chantier était ouvert (`EnCours.md`, 2026-12-09) ; ils sont maintenant « à confirmer ».
- **La dette des Hill** et le tutoriel (Stanley) : toujours le point de départ de la phase « Survivre » ?

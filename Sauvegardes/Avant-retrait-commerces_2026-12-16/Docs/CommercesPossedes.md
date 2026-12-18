# Les commerces que le joueur possède (PROTOTYPE : l'achat)

**2026-12-11 : déposer dans la caisse** (DEC-004) : `CaisseCommerce.AccepterDepots(montants)` ajoute « Déposer … $ » à la colonne de [E]
(l'argent du joueur passe dans la caisse) ; seule la boucherie du prototype l'appelle (`EconomieBoucherie.md`), les autres caisses ne changent pas.

**2026-12-11 : `clientsAutomatiques`** (coché par défaut) : décoché, les clients génériques ne viennent pas et la fiche ne promet pas de
recette (la boucherie du prototype économique a ses propres clients : `EconomieBoucherie.md`). Un commerce sans clan (`Clan.Aucun`) n'a
plus de ligne « Quartier » vide sur sa fiche.

**2026-12-02 : « LOCAL À LOUER »** (Benjamin : « ne mets pas des noms comme Barber : le joueur doit comprendre qu'il peut LOUER des
locaux » ; choisi : juste le nom, l'achat ne change pas) : `CommerceAVendre.NomAffiche` = « Local à louer » pour un local vide pas
encore à lui, puis ce qu'il en a fait (« Bar ») ou « Ton local » ; jamais l'ancienne enseigne. Partout où le joueur le voit : la carte du
téléphone, la fiche de la pancarte (« À LOUER », « Local à louer », « Par l'agence des Fox »), la pancarte de la façade (son texte « À
VENDRE » devient « À LOUER » au lancement ; la migration écrit « À LOUER »), la signature, le PC de la boutique, « Que devient ce
local ? », la caisse vidée, le mot `@NomCommerce` des dialogues (« local à louer »). `nomCommerce` reste l'identifiant (sauvegarde, debug).

**2026-12-02 : LES CLIENTS FONT LA RECETTE** (Benjamin : « il n'y a pas de clients qui viennent, comment rendre ça plus vivant ? » →
choisi : « les clients font la recette » ; pas choisis : les habitants qui font leurs courses par le cerveau des PNJ, du passage pour
l'ambiance). `CommerceAVendre.Clients.cs` : la recette ne coule plus toute seule dans la caisse (`CaisseCommerce` n'a plus d'Update ;
`Encaisser`). La recette de la semaine (`RecetteParSemaine` : type, employés au comptoir, qualité) se fait pendant `heuresClients` (8 h –
20 h) ; un client dépense `panierClient` (6 $ ± 50 %, FICTIF) : il en vient d'autant plus que la recette est grosse (400 $ / semaine ≈ 10
clients par jour, un toutes les 45 s réelles). Un vrai PNJ (`ReglagesRanch.clientsCommerce` : 6 personnages `PnjClientCommerce_…`, fiche +
corps + dialogue de base, créés par « Créer les clients des commerces » ou TOUT LANCER : acheter un commerce) apparaît au bout de la rue
(`PointArrivee`, hors de la vue du joueur ; **PROVISOIRE**, Benjamin : « ils ne vont pas du tout spawn, ce n'est pas le jeu que je veux
faire ; une vraie vie dans la ville, des PNJ à routines simples » : à refaire avec le chantier des PNJ de la ville), entre par la porte
(`Chemin`), **flâne** d'abord (Benjamin : « qu'ils se baladent un peu, regardent les produits, et après ils paient » : `arretsClient` 1 à
3 arrêts dans la salle devant le comptoir, dans `rayonFlanerBoutique` 2,5 m, sans mur ni meuble entre lui et l'espace des clients,
`secondesParArret` 2 à 4 s, tourné au hasard vers la salle), puis fait la queue devant le comptoir (`distanceClientComptoir` 1,6 m
devant la place du commerçant, la file tous les 0,9 m, `clientsMaxEnBoutique` 3), paie VITE (`secondesPourPayer` 0,8 s), PAIE (l'argent
entre, le son de la caisse si le joueur est à moins de 10 m ; diminué de la hausse des Fox), repart et n'est plus là une fois hors de vue.
Personne au comptoir ou la nuit : pas de client. **Racket en cours** : aucun client, ceux qui sont là s'enfuient en courant sans payer.
**Sans corps** (la vente compte quand même) : le joueur à plus de `distanceClientsVisibles` (120 m), la boutique pleine, ou le bout de la
rue en vue trop longtemps (3 paniers d'attente). Coincé 90 s en route : il renonce (vente perdue, au journal). Pas sauvé : les clients en
route (l'argent payé est dans la caisse, sauvée). Debug [F8] > Commerces : par boutique, l'état des clients, venus aujourd'hui (+ sans
corps), encaissé, « Un client ». Journal `Logs/Tests/clients_commerce.txt`. Pas encore vu en jeu.

**2026-12-01 : la hausse des Fox** (`MoteurClans`, `ClansMecaniques.md` « ÉTAPE 2 ») : pendant une hausse, chaque commerce paie en plus
30 % de sa recette à ses fournisseurs (`HausseFoxParSemaine`, retiré de ce qui entre dans la caisse ; case « Hausse des Fox » au PC).
Relu le 2026-12-11 (`clientsAutomatiques`) ; 2026-12-02 (audit : les commerces ne connaissent plus les clans, `MenacesCommerce` ; `Armer` retiré) ; 2026-11-30 (essai : renommée par seuils, minute affichée, rythme mesuré) ; 2026-11-29 (création). Codé, compile ; **pas encore vu en jeu**. La conception validée : `ClansMecaniques.md`, bloc ★, « L'empire » :
la boucle **Gagner → Posséder → Défendre** ; on avance petit à petit, et ce prototype ne fait que l'ACHAT (pas les attaques, ni les
gardes, ni les armes).

## Le déroulé (validé avec Benjamin)

1. **La pancarte « À VENDRE »** sur la façade (`PancarteCommerce`, se lit comme toutes les pancartes, `Pancartes.md`) : nom, prix,
   « Pour toi » (le prix selon le respect chez les Fox, s'il diffère), ce qu'il rapporte par semaine, le clan du quartier, « Vendu par
   l'agence des Fox » (`CommerceAVendre.Fiche`, écrite par `FichePancarte.Afficher(Func<string>, source)`).
2. **L'agent des Fox** devant le commerce (choix C : tout se passe sur place) : son dialogue (`AgentFoxCommerce`, base écrite une fois,
   Benjamin réécrit ses textes) ; « Je le prends » = action **acheter_commerce** (cachée si le commerce n'est plus à vendre, grisée s'il
   n'a pas assez : `commerce_a_vendre`, `peut_acheter_commerce`) ; mots `@NomCommerce`, `@PrixCommerce`, `@RecetteCommerce`.
3. **La signature** (A + B) : `SignatureContrat`, une feuille « Acte de vente » ; il trace sa signature à la souris sur la ligne ;
   **« Effacer »** : il recommence ; **« Valider »** (allumé à partir de 260 px d'encre ; Benjamin : « on peut annuler et recommencer,
   une fois fini on valide ») ; Échap / [E] : il renonce, rien n'est acheté. La **case** où signer (« on ne voit pas où signer ») :
   un fond plus foncé que le papier, bordé de brun, la ligne dedans.
4. **Payé**, puis **la scène** : l'agent se tourne vers lui, le tampon (son `sonTampon`), la caméra vole jusqu'à la façade (`vueFacade`),
   **l'enseigne prend son nom** (« GARAGE MORGAN » : `enseigneAchetee`, le nom de famille du joueur), elle saute, un son (`sonVictoire`,
   sinon celui de la vente), la renommée monte (`renommeeAchat`), la pancarte disparaît ; la caméra revient.
   Puis **l'agent s'en va** à pied (Benjamin : « il faudrait qu'elle s'en aille une fois acheté ») : `CorpsPnj.AllerA` vers
   `departAgent` (vide : 26 m plus loin le long de la façade) ; il n'est plus là seulement arrivé et hors de la vue du joueur (à plus de
   12 m et hors de son champ de vision) ; une partie rechargée avec le commerce acheté : l'agent n'est pas là.
5. **La caisse** (`CaisseCommerce`) : la recette y entre pendant la journée (`recetteParSemaine` ÷ 7 par journée de jeu, au fil des
   minutes) ; [E] la vide dans son porte-monnaie.

## Le local vide : choisir ce qu'il devient (choix B, 2026-11-29)

**CHANGÉ LE 2026-12-01 : UN SEUL PRIX, LE CHOIX À L'ACHAT** (Benjamin : « on ne paye plus un local avec un prix plus un autre prix avec
ce qu'on veut en faire ; quand on s'adresse à l'agent des Fox, il y a direct le menu où on choisit ce qu'on veut faire de notre local ;
un seul prix, sinon ça revient trop cher »). « Je le prends » chez l'agent (`acheter_commerce`) ouvre tout de suite **« Que devient ce
local ? »** (`ChoixAmenagement` en mode achat) : chaque carte a SON prix (`TypeCommerce.coutInstallation`, le local compris, selon le
respect chez les Fox : `CommerceAVendre.PrixDe`) ; « Acheter : … $ » (grisé s'il n'a pas de quoi) → la signature (« Bar · Local de … »)
→ payé une fois → le local devient aussitôt ce type (enseigne « BAR MORGAN », caisse ouverte, renommée d'achat + d'ouverture) → l'agent
s'en va. La pancarte d'un local vide dit « Prix : à partir de … $ » (le moins cher) ; « Je le prends » possible dès qu'il peut payer le
moins cher. `prixDeBase` d'un local vide ne sert plus. **Le dialogue de l'agent** (même jour, Benjamin : « change le dialogue et
propose une option pour voir les marchés ») : « Je le prends. » devient **« Voir les commerces possibles. »** (`voir_commerces_possibles` :
toujours possible, les prix trop chers sont grisés dans le choix) et ses phrases ne disent plus AUCUN prix (Benjamin : « arrête de dire
le prix du local dans le dialogue, vu que différents prix sont annoncés » : « Ce local est vide : à vous d'en faire ce que vous voulez.
Il vous intéresse ? », « Le local vous attend toujours. »)
(`VoirCommercesPossiblesDansLeDialogue`, appliqué au lancement de l'essai et par l'outil de la carte ; mes textes d'origine seulement ;
UNE SEULE FOIS par dialogue, retenu dans EditorPrefs (audit 2026-12-02, règle « dialogues jamais retouchés » : ce que Benjamin y écrit
ensuite n'est plus jamais réécrit) ; copie avant dans `Sauvegardes/Dialogues-avant-voir-commerces/`). Le paragraphe ci-dessous (la question de l'agent APRÈS l'achat) ne joue plus que
pour une partie d'avant (un local acheté sans choix).

Un commerce marqué `localVide` (« Local de Main Street », 3 500 $, son agent à lui : `AgentFoxCommerceLocal`) s'achète de la même
façon ; la fiche dit « Local vide : à toi de choisir ce qu'il devient », l'enseigne est vide, la caisse fermée. Une fois à lui,
**c'est l'agent des Fox qui demande** (Benjamin : « l'agent des Fox qui demande, pas une boîte » ; la table aux plans du 1er jet est
retirée) : après la scène de l'enseigne, il reste et vient lui parler (`VendeurMenu.Aborder`) ; son dialogue commence par une carte Si…
`local_a_amenager` → « Le local est à vous. Qu'est-ce que vous voulez en faire ? » : « Voir ce qu'on peut en faire. » (Faire…
`choisir_amenagement`) ou « Je verrai plus tard. » (il attend devant ; lui reparler repose la question ; cartes ajoutées par
`AjouterQuestionDuLocal`, une seule fois, retenu dans EditorPrefs : retirées par Benjamin, elles ne reviennent pas ; copie d'avant dans `Sauvegardes/Dialogues-avant-question-du-local/`). Le commerce ouvert, **il s'en va**. Le choix
**« Que devient ce local ? »** (`ChoixAmenagement`) :
une carte par type (`ReglagesRanch.typesCommerce`, section « Commerces possédés » : nom, coût d'installation, recette par semaine,
avantage) ; on clique une carte, puis « Ouvrir : … $ » (grisé s'il n'a pas de quoi) ; Échap / [E] : rien. Ouvert
(`CommerceAVendre.Amenager`) : l'installation payée, l'enseigne « BAR MORGAN » saute, un son, renommée + `renommeeOuverture`, la caisse
reçoit la recette du type. Sauvé : `CommerceSauve.amenagement`.
Types de départ (FICTIFS ; les avantages sont écrits, **pas encore appliqués**) : Garage 3 000 $ / 450 $ par semaine (véhicules réparés
gratuitement), Bar 2 500 / 500 (les rumeurs de la ville), Boutique de vêtements 4 000 / 350 (vêtements à prix coûtant), Épicerie
2 000 / 300 (œufs rachetés plus cher). Pas encore : embaucher le commerçant (le commerce tourne sans lui), choisir depuis le PC.

Prix : `prixDeBase` 6 000 $, recette 400 $ / semaine (FICTIFS) ; le prix suit le respect chez les Fox avec le même calcul que leurs
terrains (`ReglagesRanch.PrixTerrainFox` : apprécié −25 %, allié −40 %, mal vu +50 %, ennemi +100 %).

## Le personnel (2026-11-29)

- **Le commerçant** (`CommerceAVendre.commercant`) : un commerce racheté **garde son commerçant, qui travaille pour le joueur** (validé).
  Le garage de l'essai a son **garagiste** derrière le comptoir (`PnjCommercantGarage`, fiche `CommercantGarage`, dialogue : avant
  l'achat, il parle du garage à vendre ; à toi, `commerce_au_joueur` : « Bonjour patron. Le garage tourne : @RecetteCommerce $ par
  semaine, moins mon salaire de @SalaireCommercant $. » ; branche ajoutée par `AjouterBrancheAuDebut`, copie dans
  `Sauvegardes/Dialogues-avant-commerces/`).
- **Les deux cas de l'essai** : le garage **qui marche déjà, avec son employé** (le garagiste) ; le local **vide, sans employé**.
- **2 employés au plus par boutique** (Benjamin : « on ne peut pas recruter 10 000 personnes ; 2 maximum pour le proto ») :
  `employesMax` ; l'équipe (`CommerceAVendre.Personnel.cs`, `Equipe`) = le commerçant d'origine + les candidats embauchés. Recette :
  le meilleur employé à son poste × la recette, le 2e en plus × `partDeuxiemeEmploye` (50 %) × sa qualité. Chacun son salaire, ce
  qu'on lui doit, sa qualité ; un candidat qui travaille déjà quelque part ne se présente plus. Le 2e se tient 1,3 m à côté du poste.
  Le PC : une carte par employé ; les candidats tant qu'il reste une place (dans le local vide aussi, une fois aménagé). Sauvé :
  `CommerceSauve.equipe`.
- **Son salaire** (`salaireParSemaine`, 150 $, FICTIF) **s'accumule** jour après jour (`SalaireDu`) dès que le commerce est au joueur ;
  la caisse reçoit toute la recette (`RecetteParSemaine` × la qualité du commerçant) ; **le joueur paie le salaire au PC de la
  boutique**. **Sans commerçant à son poste, rien.** Pas encore : ce que fait un commerçant pas payé.
- **Le PC de la boutique** (`PCBoutique` sur le comptoir, « Gérer la boutique » une fois le commerce à lui ; `EcranBoutique`) : ne gère
  QUE ce commerce, **dans le style du PC du ranch** (Benjamin : « copier le style du PC de base, avec les employés » : `KitPC`, barre du
  haut, papier crème, cartes comme l'appli Salariés). « La semaine » (une carte à 4 colonnes) : recette, salaire, reste, caisse.
  « Employé » : une carte de salarié : pastille, nom, salaire « … $ / semaine » (− / + 10 $), état en couleur (Au travail ; En route ;
  « Je lui dois … $ » en orange), qualité en jauge (sur 5), **Renvoyer** (avec « Oui, le renvoyer » / « Annuler » ; on lui paie d'abord
  ce qu'on lui doit ; il s'en va à pied) et **Payer … $**. **Poste vide** : les **candidats** (`ReglagesRanch.candidatsCommerce` : Dale Porter 120 $ qualité 0,8 ;
  Rita Gomez 170 $ 1 ; Hank Ellison 240 $ 1,25 — FICTIFS ; vrais personnages `PnjCandidatCommerce_…`, faits par la scène d'essai), en
  cartes (pastille, salaire, qualité en jauge) et **Embaucher** : il arrive à pied du bout de la rue (`arriveeCandidat`) jusqu'à son poste (`posteCommercant`) ; la recette commence
  quand il y est. Un local pas encore aménagé : « Local vide », rien à gérer.
- Sauvé : salaire, salaire dû, candidat recruté et sa qualité, commerçant renvoyé (`CommerceSauve`).
- Le PC de chez soi qui gère TOUS les commerces : plus tard.
- **MAQUETTE VALIDÉE (2026-11-29, « on va rester sur ça, j'aime bien »)** : https://claude.ai/artifact/Wtt4fPbv6Eb9aTjVRsY7VH ; l'écran actuel
  (`EcranBoutique`) **est refait d'après elle** (2026-11-29, compile, pas vu en jeu ; « Renvoyer » : un 2e clic confirme). Une barre à gauche, trois catégories séparées : **Boutique**
  (cette semaine : recette, salaires, bénéfice ; en ce moment : caisse, employés 1 / 2, salaires à payer), **Employés** (« Salaires à
  payer » + « Tout payer » ; une ligne par employé : nom, ce qu'il fait, salaire, à payer, Payer, Renvoyer ; la place libre →
  « Recruter »), **Recrutement** (places libres ; une ligne par candidat : salaire demandé, « Vend » Moyen / Bien / Très bien,
  Embaucher). En haut : le nom, **« Ton argent : … $ »** (le porte-monnaie du joueur, pas la caisse), Fermer. Plus de changement de
  salaire.

## Le racket : LA SCÈNE (refaite le 2026-11-29 d'après la scène validée, `ClansMecaniques.md` ; compile, pas vue en jeu)

Benjamin : « l'IA est trop lente, trop calme ; l'employé armé : ils sont venus, pas de dialogue, ils sont repartis, j'ai pas compris ;
fais quelque chose de propre ». `RacketClan` (réécrit) : **« Ils arrivent »** ([F8] > Commerces) : leur **voiture** (le **PickUp4x4**
pour les trois clans : 1er essai, « la voiture ne bouge pas, ils restent sur place » : VoitureHill, PickUpRouge et BerlineNoire sont des
décors SANS VehiculeAMoteur, ils restaient assis dedans ; une voiture qui ne roule pas est maintenant posée devant la boutique et ils
viennent à pied, avec une erreur en console ; le journal mesure les mètres parcourus et la distance à l'arrêt) arrive du bout de la rue, s'arrête net devant la boutique, ils en descendent (`HommeDeMain.Asseoir` /
`SeLever`, comme le vol des Hill) et entrent vite (`CorpsPnj.AllureMarche` = `allure`, 2,1 m/s) ; **rôles** : chef au comptoir
face à l'employé, gros bras derrière le bout du comptoir collé à l'employé, guetteur à la porte qui fixe le joueur (Hill : Carl Vance,
Wes Turner, Roy Mercer ; Reed : Bo, Jesse, Ty). **LES FOX NE RACKETTENT JAMAIS** (2026-11-29, Benjamin : « les Fox ne vont jamais
aller voir les boutiques et demander de l'argent ; on n'en a jamais parlé ; il faut l'enlever ») : tout le racket des Fox est retiré
(boutique d'essai « Épicerie des Pins », Victor Hale et ses gardes, offre de rachat, rumeurs, `MultiplicateurRecette`,
`RendreAuxFox`, fonctions de dialogue `racket_*_fox`) ; leurs personnages et dialogues d'essai sont supprimés
définitivement (à sa demande) ; `RacketClan.Possible` : Hill et Reed seulement ; une scène d'essai qui a encore la boutique des
Fox est refaite par « TOUT LANCER ». **Dès qu'ils arrivent** (2026-11-29, Benjamin : « dès que les clans arrivent, l'employé envoie
un message ; pendant 1 minute, si le joueur n'est pas venu à la boutique, il s'est fait racketter, et le clan part »), son employé lui
écrit sur le TÉLÉPHONE (« Patron, les Hill sont là, à la boutique. Viens vite. » ; `Prevenir` → `MessagesBoutique.Envoyer`,
`Telephone.md`), où qu'il soit ; il a **`secondesPourVenir` (60 s, depuis le message)** pour entrer dans la boutique (le face-à-face) ;
passé ce temps : le chef vide la caisse, ils repartent, l'employé lui écrit combien ils ont pris (`distanceLoin` et
`attenteSansJoueur` sont retirés ; le journal note la distance du joueur au message et le temps qu'il lui restait en arrivant).
**La renommée se sent** (2026-11-30, Benjamin : « il faut vraiment sentir la différence » ; choisi : l'attitude en le voyant, le bras
de fer arme au poing, des visites beaucoup moins souvent au-dessus d'un seuil ; PAS les paroles ni la somme) : `RacketClan.attitudes`,
une ligne par palier de renommée (Inconnu, Un nom, Quelqu'un, Une figure, Le boss), valeurs PROPOSÉES à juger en jeu :
`hesitation` (en le voyant, ses hommes regardent le chef avant d'y aller : 0 → 2,5 s), `distanceEnPlus` (le chef s'arrête plus loin :
0 → 1,8 m), `encadrent` (ses hommes viennent l'encadrer : Inconnu et Un nom), `pressent` (gros bras qui colle, guetteur qui s'approche :
Inconnu seulement), `tension` (vitesse de la tension sans réponse : ×1 → ×0,3), `pasEnJoue` (tenus en joue : avancent à Inconnu et Un nom
(plus lentement), tiennent leur place à Quelqu'un, reculent à Une figure et Le boss, sans narguer, au plus `pasDeReculMax` (2) pas, puis
s'arrêtent et ATTENDENT ; un raté d'intimidation ou un ordre refusé les fait avancer quand même), `rythmeDesPas`. **C'est le joueur
qui décide du moment** (même jour, Benjamin : « il faut que le joueur puisse quand il veut ; là, c'est lui qui décide de partir ») :
ils ne partent jamais d'eux-mêmes en joue (seulement sur Intimider réussi ou Ordonner accepté) ; et dès qu'il les tient en joue, la
conversation du chef s'arrête (`DialoguePnj.Interrompre`) : elle cachait la colonne de l'arme. **La visite de la semaine**
(`VisiteDeLaSemaine`) : s'il paie, la part ; sinon ils viennent toujours, et seulement `chanceVisiteAuDessus` (25 %) à partir de
`renommeeMoinsSouvent` (60) ; pas encore appelée par le calendrier du jeu (À FAIRE 9) : bouton « Visite de la semaine » de l'essai.
**Armés** (2026-11-30, Benjamin : « arme aussi ceux qui rackettent ; l'employé armé doit pouvoir braquer et se défendre ; je veux voir
une situation où ça dégénère » ; `ArmePnj`, `Armes.md`) : chaque homme du clan a une arme (`hommesArmes`). Seuils PROPOSÉS sur la
renommée du joueur : sous `renommeeIlsTirent` (30) ils braquent et **tirent les premiers** ; entre les deux, ils braquent sans tirer les
premiers (ils ripostent) ; à partir de `renommeeIlsCedent` (60), intimidés, ils ne sortent pas leurs armes et **s'enfuient** au premier
coup de feu. Les moments :
- **l'employé armé** (`BraquageEmploye`, remplace « tout se fige ») braque le chef dès qu'ils sont en place (ou dès qu'ils voient le
  joueur) ; intimidés : ils reculent et repartent ; sinon ils le braquent aussi (le guetteur braque le joueur s'il est à moins de 12 m)
  pendant `secondesBraquage` (4 s), puis : sous le seuil, « Descendez-le ! » et la fusillade ; au-dessus, ils rangent et repartent ;
- **tenus en joue par le joueur** (le bras de fer) : sous `renommeeIlsCedent`, ils le braquent aussi (et avancent, tiennent ou reculent
  selon l'attitude ; armés, ils ne se jettent plus sur lui : ils s'arrêtent tout près) ; sous `renommeeIlsTirent`, au bout de
  `secondesAvantDeTirer` (6 s) sans qu'il agisse, ils tirent ; il baisse son arme : ils rangent les leurs ;
- **la fusillade** (`Fusillade`) : un tir du joueur à moins de 30 m du chef (`Pistolet.DernierTir`, même raté), une balle sur l'un
  d'eux, ou eux qui tirent. Toutes les 0,25 s : chaque homme tire sur la menace la plus proche (le joueur debout, un employé armé),
  ou s'enfuit s'ils sont intimidés ; l'employé armé tire sur l'homme le plus proche ; fini : tous au sol → défendu ; des fuyards → ils
  repartent en voiture ; le joueur K.O. → ils vident la caisse. Pendant une bagarre aux poings, l'employé armé braque le chef sans tirer.
**Le caractère de l'employé armé décide** (2026-11-30, Benjamin : « l'employé ne fait rien, c'est juste selon la renommée » ; choisi :
son CARACTÈRE, et le joueur absent, le clan se décide sur l'employé ; profils validés, « trop bonne idée ») :
`CommerceAVendre.ProfilDe` : **peureux** (peur ≥ `peurPeureux` 65, ou loyauté < `loyautePourRisquerSaVie` 60), **dur** (tempérament ≥
`temperamentDur` 60 et peur ≤ `peurMaxDur` 40), sinon **prudent** (`ReglagesRanch`, Commerces possédés, PROPOSITIONS). `BraquageEmploye` :
il braque le chef ; le clan : joueur LÀ (à moins de `distanceJoueurPresent` 12 m de la boutique) → sa renommée ; absent → recule devant
l'employé avec la chance de son profil (`clanReculePeureux` 0, `clanReculePrudent` 0,5, `clanReculeDur` 0,8), sinon sort ses armes ;
alors : peureux → il baisse la sienne en tremblant (absent : ils vident la caisse ; là : le racket reprend avec le joueur) ; dur → il
tire le premier (la fusillade) ; prudent → il tient `secondesBraquage`, ne tire que si on lui tire dessus, puis ils partent (sauf joueur
là sous `renommeeIlsTirent` : ils tirent). Dans la fusillade, un peureux baisse son arme et n'est pas visé.
**Essai (2026-11-30)** : [F8] > Commerces montre le profil de chaque employé et pourquoi ; « Toi ABSENT, employé : peureux / prudent /
dur » et « Toi LÀ, employé : … » (le caractère posé sur lui seul par `CaractereIci`, sa fiche n'est pas touchée ; loyauté 70 ; armé ;
le joueur posé dans la rue à 18 m ou à 5 m). Aussi : un bouton par MOMENT (il pose la renommée, arme ou désarme l'employé, relève tout le monde
et relance la visite) : « L'employé armé : ils cèdent / braquage, puis ils partent / ça dégénère », « Toi seul (vise-les) : ils te
braquent / ils te tirent dessus / ils fuient (tire) » ; « La fusillade, maintenant », « Relever tout le monde » ; « Armer les employés (gratuit) » / « Désarmer les employés » (sans loyauté
ni argent). Puis : [F8] > Commerces montre le temps qu'il reste pour venir, et la RENOMMÉE : une glissière 0-100, −10 / −1 / +1 / +10, et un bouton par seuil (0,
`renommeeOrdonner`, `renommeeTenirTete`, la moitié et le tout de `renommeeIntimiderSur`, 100) et ce qu'elle permet ; « Ils arrivent »
remplit d'abord une caisse presque vide d'une semaine de recette (sinon, rien à perdre à voir). Le journal note aussi, par homme, le
rythme de la mise en place (`MesurerMiseEnPlace`). **Face-à-face** à `distanceFaceAFace` (7 m) du chef : il se tourne et parle (`Replique.Demande`) :
« Je paie. » / « Sortez de ma boutique. » (`racket_tenir_tete` : renommée ≥ `renommeeTenirTete` 30 ou employé armé → « D'accord…
On reviendra. » et ils repartent ; sinon « T'aurais pas dû dire ça. » et la bagarre) / « Je ne paierai rien. » (« T'aurais
pas dû dire ça. » et la bagarre). **Sans réponse, la tension monte** (`secondesAvantExplosion` 18 s) : 0,3 le
gros bras bouscule l'employé ; 0,5 le chef relance ; 0,7 le guetteur vient se planter devant le joueur ; 1 : la bagarre. **Joueur absent**
: ils bousculent l'employé toutes les 9 s ; la minute passée, le chef vide la caisse, ils repartent. **Bagarre** (aussi
dès qu'on en frappe un) : tous courent et se battent jusqu'au K.O. ; tous au sol : défendu (+1 renommée, employés plus fidèles,
`Humiliations` + 1) ; joueur K.O. : le chef vide la caisse, ils repartent. **Employé armé** : l'arme dans sa main droite (`armeEmploye` = le M1911 du pack « Low Poly Weapons VOL.1 », point de prise
`priseArmePosition` / `priseArmeRotation` sur RacketClan ; matériaux du pack passés en URP par `ArmesDuPack`),
ils se figent face à lui ; joueur là : « Doucement… On repassera quand ton patron sera là. » ; sinon : il écrit au joueur sur le téléphone
(« Je les ai fait partir. ») ; ils repartent. **Repartir** : ils remontent en voiture, elle s'en va, plus là une fois hors de vue. Le dialogue du chef
(`RepliquesDuChef`) : branches `racket_demande`, `racket_recule`, `racket_enerve`, `racket_recule_arme` ;
l'ancienne branche du 1er prototype est retirée (`RetirerBranche`). Journal : arrivée, mise en place, face-à-face, tension, bagarre
(en secondes). **Correctifs du 2026-11-29** (« le dialogue de celui à l'entrée apparaît et disparaît vite ; si je paie, aucun retour de
combien j'ai donné ») : seul le chef parle (`NePasParler` retire `VendeurMenu` / `DialoguePnj` du gros bras et du guetteur) ; chaque
paiement DU JOUEUR s'annonce avec le son de la caisse (`Annoncer`) : la part payée.
**L'argent que le clan PREND** (la caisse vidée, la part de la semaine) : l'employé l'écrit au joueur sur le téléphone, avec le montant
(2026-11-29, Benjamin : « les messages, ça va dans le téléphone »). Des « paroles en jeu » (le chef parle sans arrêter le jeu, choix aux touches) ont été essayées le même
jour puis retirées (Benjamin : « j'aime pas, remets comme avant ») : le dialogue du chef est le rectangle habituel. Pas encore : le
rythme réglé sur mesures. **ILS TE REMARQUENT** (2026-11-30, étape 2 du plan ; Benjamin : « ils me calculent pas alors que je suis à côté ; c'est robotisé, ils
ont une tâche ; il faut que ce soit naturel ») : à TOUT moment de leur venue (descendus de voiture, en marchant, en place), le joueur à
moins de `distanceRemarque` (8 m) de l'un d'eux : ils **s'arrêtent net et se tournent vers lui** (`Remarquer`) ; puis **le chef vient
à lui** et s'arrête à `distanceParole` (2,2 m) pour lui faire sa demande là où ils sont (il le suit s'il bouge) ; **le gros bras et le
guetteur se placent de chaque côté**, un peu en retrait (`PlacerAutourDuJoueur`), au lieu de leurs marques ; la tension ne commence
qu'une fois la demande faite ; à la tension, le gros bras bouscule l'employé s'il est à côté, sinon **vient coller le joueur**
(`Presser`) ; le joueur part à plus de `distancePerdu` (20 m) avant d'avoir répondu : ils reprennent leur place (et la minute compte).
Journal : « ils remarquent le joueur (à … m) au bout de … s », « le chef lui fait sa demande à … m, au bout de … s ».
**Parler au chef le premier** (2026-11-30, Benjamin : « avant qu'il rentre, je lui parle et il me dit "il faut que tu parles au chef"
alors que je m'adresse à lui ; attention aux incohérences ») : pendant toute leur visite (arrivée, en place, face-à-face), son dialogue
donne SA DEMANDE (`Demande`), et le face-à-face commence ; quand ils repartent, le chef ne répond plus (`ChefMuetApres`, une fois sa
dernière réplique finie). Le gros bras et le guetteur ne parlent pas (sans dialogue depuis le 2026-11-29).
**Sous la menace** (2026-11-30, `Armes.md`) : le joueur tient l'un d'eux en joue : « Intimider » (selon sa renommée : ils détalent, ou
ça explose) ou « Ordonner de partir » ; tenus en joue, ils ne parlent plus et la tension s'arrête. **Bug des dialogues à l'entrée (2026-11-29, mesuré dans la console)** : le chef abordait le joueur à
`distanceFaceAFace` (7 m ; 10,5 m pour l'employé armé), plus loin que `ReglagesRanch.distanceFinConversation` (6 m) au-delà de laquelle
`RegardConversation` ferme toute conversation : elle s'ouvrait et se refermait aussitôt. Le face-à-face part maintenant à
`DistanceFaceAFace` = min(`distanceFaceAFace`, fin de conversation − 1 m) = 5 m, aussi pour l'employé armé ; le journal note
la distance. Pas encore : un homme qui s'en prend à l'employé pendant la bagarre, le retour plus nombreux,
les vraies armes (le pack de Benjamin), la carte principale.

## Le racket : 1er prototype (2026-11-29, remplacé par la scène ci-dessus ; tout ce qui y concerne les Fox est RETIRÉ)

Validé avec Benjamin (`ClansMecaniques.md`) : les hommes du clan du quartier réclament leur part ; payer ou refuser ; refusé, ils
reviennent punir, chacun à sa façon ; **jamais de boutique fermée** ; non protégée, **la caisse est perdue (tout)** ; les employés
défendent, et (plus tard, à un seuil de renommée) on peut les armer : armé, il ne démissionne pas.
`RacketClan` (sur la boutique) : **la visite** (`Lancer` : le chef, et un homme sauf chez les Fox, arrive à pied et aborde le joueur ;
dialogue : carte Si… `racket_demande` → « Je paie. » `racket_payer` / « Je ne paierai rien. » `racket_refuser`) ; payé : la part
(`partParSemaine` 50 $) puis chaque semaine prise dans la caisse ; refusé : **le retour** au bout de `delaiRetour` (45 s, l'essai) :
- **Hill** : deux « inconnus » viennent casser ; **Reed** : trois gars ; ils cassent pendant `dureeCasse` (30 s) : le joueur à 6 m :
  bagarre (HommeDeMain + CombattantPnj, jusqu'au K.O.) ; tous au sol : **défendu** (renommée + 4) ; **employés armés** (case d'essai,
  en attendant les armes) : ils repartent sans rien toucher ; personne : **puni** : la caisse vidée, la casse payée (`prixCasse` 150 $),
  un commerçant pas armé démissionne (`chanceDemission` 50 %) ;
- **Fox** : personne ne casse ; les clients fuient (recette × 0,5, `MultiplicateurRecette`) pendant `dureeFox` (40 s), puis l'agent
  revient avec une **offre** (`racket_offre_fox`) : « Je vends. » (`OffreFoxMontant` = 40 % du prix ; la boutique est aux Fox :
  `RendreAuxFox`), « Je paie pour que ça s'arrête. » (`prixPaixFox` 300 $), « Non. » (les clients restent partis).
**La scène d'essai** : trois boutiques déjà à toi (`EssaiAchatCommerce.possedesAuDebut`, 250 $ dans chaque caisse) : « Bazar de Main
Street » (Hill, Ned Collins ; Carl Vance, Wes Turner), « Bar du désert » (Reed, Lou Reyes ; Bo, Jesse, Ty Reed), « Épicerie des Pins »
(Fox, June Parker ; Victor Hale) ; vrais personnages `PnjEssai_…`. En haut à gauche, par boutique : son état, « La visite », « Ils
reviennent maintenant », « Aller voir » ; la case « Employés armés » ; « Une semaine » prend aussi les parts payées.
**Les frapper, à tout moment** (Benjamin, 1er essai : « si je ne paie pas et que je veux les attaquer, rien ne se passe ; si je les vois,
je veux les taper ») : chaque homme du clan est un `HommeDeMain` dès qu'il apparaît ; le joueur en frappe un (`Vie.Touche`) : ils se
battent TOUS jusqu'au K.O., pendant la visite, le retour ou l'offre des Fox ; tous au sol (`Vie.KoDebut`) : **défendu**, renommée +
`renommeeDefense` (1 par défaut ; la scène d'essai faite avant garde 4 : « Refaire la scène » ou le régler sur la boutique) ; l'agent des
Fox rossé : les rumeurs cessent. 2e essai (« si je tape l'un, l'autre s'en va comme si de rien n'était ») : ceux qui repartaient
étaient oubliés (`presents` vidé au départ) ; maintenant `enJeu` garde TOUS les hommes venus cette fois, même en train de repartir : la
bagarre les prend tous ; au sol, ils y restent ; debout après la bagarre, ils reprennent leur chemin. 3e essai (« l'employé s'en va ») :
il réagissait en témoin d'une bagarre (TemoinPnj : fuir, appeler…) ; l'employé d'une boutique du joueur reste maintenant à son poste
(`CommerceAVendre.EstEmployeDuJoueur`).
**Armer un employé** (2026-11-29 ; d'abord un seuil de renommée, puis, le même jour, Benjamin : « le seuil de LOYAUTÉ, c'est le
mieux ») : il faut que CET employé ait `ReglagesRanch.loyautePourArmer` (60, FICTIF). **Sa
loyauté** (`EmployeBoutique.loyaute`, 0 à 100 ; au départ : 50 le commerçant d'origine, celle du candidat sinon — Dale 30, Rita 45,
Hank 35) : + `loyautePaye` (5) à chaque salaire payé ; + `loyauteDefendu` (10) quand le joueur défend la boutique avec lui ;
− `loyauteParJourImpaye` (5) par jour quand on lui doit plus d'une semaine ; − `loyauteSaccage` (15) quand la boutique est saccagée
sans lui. Au PC, onglet Employés : une colonne « Loyauté » (verte au-dessus du seuil, rouge sous 25) et **un bouton « Arme »** par
employé (2026-11-30, Benjamin : « pas fan de payer pour armer l'employé ; ce que le joueur possède, quand le seuil de loyauté est
atteint ; le système, on le fera prochainement » ; 2e version le même jour : « l'UI ne va pas du tout : un bouton Arme ; sous 60,
grisé avec un pop-up "Doit être loyal minimum 60" ; quand on clique, on choisit l'arme et on la lui met ») : pas assez fidèle, grisé ;
son survol montre la bulle « Doit être loyal minimum 60 » (`SurvolBouton`, `MontrerBulle`) ; sinon un clic ouvre la fenêtre « Arme de
… » (voile, panneau, « Fermer » ; Échap / [E] la ferment d'abord) : « Tes armes », une ligne par arme de l'inventaire (image, nom,
« Donner » : elle quitte son inventaire, `DonnerArme`) ou « Aucune arme dans ton inventaire. » ; armé, le bouton dit « Armé » et la
fenêtre montre « Son arme » avec « Reprendre » (dans une case libre : un pistolet neuf, chargeur plein, `ReprendreArme`). Plus de
paiement (`Armer`, `PeutArmer`, `PrixArmer` retirés à l'audit du 2026-12-02, avec le réglage `prixArmerEmploye`). « · armé » sous son nom. Un employé armé à son poste : ceux qui viennent
casser repartent sans rien toucher ; il ne démissionne jamais. Sauvé (`EmployeSauve.arme`, `loyaute`). L'essai : « Loyauté +20 (tous
les employés) » (la case « Employés armés » est retirée). Pas encore : une arme visible dans sa main (le système des armes), les employés du ranch. 1er essai corrigé aussi : « ils cassent » partait avant qu'ils aient marché jusqu'à la boutique.
Pas encore : la carte principale, le jour annoncé, le respect chez le clan (qui rackette, qui protège ; ce que coûte de les rosser),
les vraies armes et le seuil.

## Le code : les commerces ne connaissent pas les clans (audit du 2026-12-02)

Le sens est **Clans → Commerces** (un clan agit sur un commerce). `CommerceAVendre*.cs` ne cite ni `RacketClan` ni `MoteurClans` ; il lit
`Commerces/MenacesCommerce.cs`, que les clans remplissent :
- `IMenaceCommerce` (`Commerce`, `MenaceEnCours`) : `RacketClan` l'implémente et s'inscrit (`MenacesCommerce.Inscrire`, dans son
  `Awake`) ; `MenacesCommerce.EnCoursSur(commerce)` (la première menace inscrite pour lui décide) : les clients ne viennent pas, ceux
  qui sont là s'enfuient. `RacketClan.AuCalme` (calme, payé, défendu, puni, reculé) sert aussi au moteur des clans.
- `IHausseFournisseurs` (`PartHausse`) : `MoteurClans` s'inscrit (`DonnerHausse`, dans son `Awake`) ; `MenacesCommerce.HausseFournisseurs`
  = `MoteurClans.HausseFox` (0 sans moteur) : retiré de chaque panier et compté dans `HausseFoxParSemaine`.
- Restent côté commerces : `Clan` (le quartier, `clanDuQuartier`) et `Clans.Nom` (la fiche de la pancarte), le vocabulaire commun.
- Le nom d'un PNJ (sous-titres, journaux, cible visée, employés) : `ProfilPnj.NomDe(pnj)` (sa fiche, sinon le nom de l'objet ; avant :
  `CommerceAVendre.NomPnj`).
- L'essai (`EssaiAchatCommerce`, debug [F8]) lit encore `RacketClan` directement : c'est l'outil d'essai, pas le jeu.

## Sauvegarde

`Sauvegarde.Partie.commerces` (nom, acheté, caisse) ; relu au chargement (`CommerceAVendre.Restaurer` : enseigne, pancarte cachée,
caisse). Vide (ancienne partie) : tous à vendre.

## Essayer

« TOUT LANCER : acheter un commerce » (`Scenes/Essais/AchatCommerce.unity`, `SceneEssaiAchatCommerce.cs` ; « Refaire la scène de l'achat
d'un commerce » après un changement du générateur) : le sol des essais, une rue, le garage (blockout), l'agent, John avec 8 000 $.
**La fenêtre de debug [F8], onglet « Commerces »** (Benjamin : « là je vois rien ; ajoute une catégorie et mets le commerce dedans » ;
plus de panneau à l'écran ; `EssaiAchatCommerce.DessinerOnglet`, appelé par DebugJeu) : l'étape, l'argent, le respect Fox, la renommée, le prix pour lui, la caisse ; boutons +5 000 $,
respect Fox ±30, une semaine de recette. Journal `Logs/Tests/achat_commerce.txt` (chaque moment avec l'heure depuis le début).
Clic droit sur `CommerceAVendre` en Play : « Essai : remettre à vendre ».

## À FAIRE (liste notée le 2026-11-29, à la demande de Benjamin : « on le fera prochainement »)

**D'abord : essayer en jeu ce qui vient d'être fait (codé, compile, pas vu)**
1. Le dialogue du chef qui ne se ferme plus en entrant dans la boutique (il parle à 5 m).
2. La minute pour venir : le message de l'employé dès l'arrivée, puis la caisse prise si le joueur n'est pas venu.
3. Les employés des boutiques dans les Contacts du téléphone, et leurs messages (arrivée, caisse vidée, part de la semaine, arme).
4. Le racket des Fox bien parti (la scène d'essai refaite par « TOUT LANCER » sans eux).

**Le racket**
5. **Le rythme, réglé sur des mesures** (journal) : aujourd'hui ~5 s de voiture, puis **16 s pour se mettre en place** (trop long) ;
   cibles proposées : voiture < 8 s, en place < 5 s, sans réponse ça explose en 8-10 s (aujourd'hui 18 s).
6. **La défense n'est pas encore bonne** (Benjamin : « A, B et C, tout l'ensemble ») : le combat lui-même, la tension, le rythme.
7. Un homme s'en prend à l'employé pendant la bagarre.
8. Le clan revient **plus nombreux** après une humiliation (`Humiliations` est compté, pas encore utilisé).
9. **La part de la semaine** prise toute seule chaque semaine de jeu (aujourd'hui : bouton « Une semaine » de l'essai).
10. ~~**La sauvegarde du racket**~~ FAIT (audit 2026-12-02) : `CommerceSauve.racket` (l'état qui dure : payé, défendu, puni, reculé ; une visite en cours repart au calme) et `racketHumiliations` (voir `Systeme.md`).
11. Le racket et les commerces **sur la carte principale** : **codé le 2026-12-01, pas vu en jeu** (Benjamin : « n'importe quel
    bâtiment sauf une boutique occupée ; la carte est en proto, on verra avec les assets »). Migration « Ranch > Migrations >
    Commerces achetables sur la carte (carte ouverte) » (`Editor/Migrations/CommercesSurLaCarte.cs`) : parmi les pièces de
    rez-de-chaussée des commerces de Beckwood (`PieceRdc` : `PorteDehors`, `PorteDedans`, `PlaceCommercant`, `Comptoir`), les LIBRES
    (pas de `RoutineCommercant` qui y travaille, aucun personnage dedans, pas un rôle : banque, shérif, mairie, Fox Realty, poste,
    quincaillerie, boucherie, sellerie, Reed Feed…), **TOUS** (2026-12-02, Benjamin : « tous les locaux libres » ; avant : au plus 2 par
    clan, il n'y en avait que 2, Barber et Bakery chez les Hill), dans tous les quartiers (le racket chez les Hill et les Reed seulement ;
    le bilan de la console compte par quartier et dit pourquoi les autres n'ont pas été pris), les petits d'abord
    (barbier, boulangerie, antiquaire, tailleur, librairie…) ; chacun : un objet « Commerces achetables / <nom> » à la porte (son avant
    vers l'intérieur) avec `CommerceAVendre` (local vide, 3 500 $ ; pancarte À VENDRE, caisse et PC sur le comptoir, agent des Fox
    (locaux) devant, vue de la façade, arrivée des candidats sur le trottoir) et `RacketClan` (hommes des essais, pick-up, arrivée 45 m
    plus loin dans la rue, **repères** déplaçables : chef, gros bras, guetteur, caisse, arrêt de la voiture). Copie de la scène avant,
    Ctrl+Z, relançable. Le code se sert des repères quand ils existent (`RacketClan.repere…`) et fait passer par la porte ceux qui
    entrent ou sortent (`CommerceAVendre.Chemin`, `porteDehors` / `porteDedans`) ; l'essai ne change pas. En jeu : [F8] > Commerces
    marche aussi sur la carte (`EssaiAchatCommerce.surLaCarte` : ni argent, ni boutiques, ni pistolet donnés ; bouton « Donner un
    pistolet ») ; (même jour, « je ne sais pas où ils sont ») une case « Montrer les commerces de loin » : un faisceau de 70 m
    au-dessus de chaque commerce (vert : à vendre ; or : à toi), et « Aller voir » sur chaque ligne (devant sa porte, à 5 m). Debug
    seulement. À voir : la voie où la voiture s'arrête, l'arrivée 45 m plus loin (un carrefour ?), un local Reed (seul Reed Feed est
    dans leur enclave : sans local libre chez eux, seulement des racket des Hill).

**Les armes**
12. ~~Le joueur tient une arme~~ : **fait en prototype le 2026-11-30** (le pistolet, `Armes.md` : case d'inventaire, viser, tirer,
    [R], ça tue) ; reste : les armes des employés (aujourd'hui le M1911 seulement dans la main de l'employé armé, qui ne tire pas).
13. Armer aussi les **employés du ranch** selon leur loyauté.
13 ter. **Le vrai système des armes** pour la case « Arme » du PC (2026-11-30 : « le système, tout ça, on le fera prochainement ») :
    plusieurs armes au choix, celle de l'employé gardée telle quelle (aujourd'hui : un seul modèle, le pistolet ; reprise = un pistolet
    neuf).
13 bis. ~~Les profils au recrutement~~ : **codés le 2026-12-01** (validé : colonne « Caractère » Peureux / Prudent / Courageux tirée
    de sa fiche, « Loyal » sous son nom s'il arrive à `loyautePourArmer` ; salaire = `salaireBaseCandidat` 170 × sa vente × courage
    (`salairePeureux` 0,7, `salairePrudent` 1, `salaireCourageux` 1,4) × `salaireLoyal` 1,2 s'il est loyal, arrondi à 5 $ ;
    `CommerceAVendre.SalaireDe`, `CaractereDe` ; le salaire écrit sur chaque candidat ne sert plus). L'essai donne un caractère aux 3
    candidats s'ils ont encore celui par défaut (Dale peureux, Rita prudente et loyale à 65, Hank courageux) : environ 95 $, 205 $,
    300 $. « Dur » s'appelle maintenant « Courageux » partout. Même jour (Benjamin : « "Loyal" n'est pas du tout lisible ; au lieu de
    "Vend", ce que le PNJ est ») : la colonne « Vend » est remplacée par **« Loyauté »** (Loyal en vert / Pas loyal), plus de petit mot
    sous le nom ; la vente ne s'affiche plus (elle compte toujours dans la recette et le salaire). **Question ouverte** : « quand il arrive à un seuil de loyauté, c'est
    différent pour payer, etc. » (à lui faire préciser).
13 quater. **Pas cette session** (2026-12-01, choix de Benjamin) : le calendrier automatique (visite et part de la semaine) et la
    sauvegarde du racket et des PNJ tués ; à reprendre.

**Les commerces**
14. **Gérer toutes ses boutiques depuis le PC de la maison** (appli « Commerces », maquette d'abord).
15. Ce que chaque **type de commerce** apporte de plus (ses avantages).
16. **La renommée qui décide si on peut acheter** un commerce (plus c'est gros, plus il faut être connu) : les seuils.
17. Ce que fait un **employé pas payé** (aujourd'hui : sa loyauté baisse, rien d'autre).
18. Lesquels sur la carte (vides et qui tournent), la poignée de main et les clés, l'agent qui rentre à l'agence.

**Questions restées ouvertes (à lui demander)**
19. Ce que le joueur paie lui-même (la part, ses achats) : une ligne à l'écran avec le son de la caisse, comme aujourd'hui, ou aussi
    dans le téléphone ?
20. « Quand il y a un client qui arrive… » (phrase coupée le 2026-11-29) : un message quand un client entre dans la boutique ?

**La paie des employés : par jour** (codé le 2026-12-01, Benjamin : « payer l'employé, c'est une fois par jour ; on ne peut pas le
payer continuellement ; avec un prix X, le payer chaque jour ; et un bouton qu'on peut activer : ça paye automatiquement tous les
jours ») : avant, ce qu'on lui devait montait en continu et chaque clic sur « Payer » donnait +5 de loyauté. Maintenant : son salaire
d'une JOURNÉE (`SalaireJour` = salaire de la semaine ÷ 7, affiché « X $ / jour », aussi au recrutement) lui est dû à chaque nouveau jour de
jeu passé à son poste (`jourCompte`) ; « Payer » règle ce qui est dû (puis rien jusqu'au lendemain) ; **« Paie auto : oui / non »**
(`payeAuto`, `BasculerPayeAuto`) le paie tout seul chaque jour (pas assez d'argent : noté au journal, la dette reste) ; plus d'une semaine
due : −5 de loyauté par jour. Sauvé (`EmployeSauve.jourCompte`, `payeAuto` ; ancienne partie : il recommence à compter).

**Les chiffres (game design)**
22. **Des prix et des chiffres cohérents** (2026-12-01, Benjamin : « pour les chiffres, il faut qu'on note pour mettre des prix
    cohérents, pour le game design ») : tout est FICTIF aujourd'hui (prix des commerces 3 500 / 5 000 / 6 000 $, recettes, salaires des
    candidats 95 à 300 $, part du racket 50 $, seuils de renommée et de loyauté) ; à régler ensemble avec le tableau Google des prix.

**L'interface**
23. **Le PC de la boutique à retravailler** (2026-12-01, Benjamin : « l'interface, il faudra vraiment qu'on la retravaille, mais ce
    n'est pas le but principal ») : recrutement, employés, arme ; maquette d'abord, après le prototype.
21. **Le rectangle de dialogue prend trop de place** à l'écran (2026-11-30, Benjamin : « pas du tout agréable » ; juste l'interface,
    pas important pour l'instant) : le refaire plus petit et discret, maquette d'abord (`UI.md`, MenuDialogue).

## Pas encore (notes d'avant, reprises dans la liste ci-dessus)

- **Quels commerces s'achètent** (validé le 2026-11-29 : « les deux ») : quelques **commerces vides** à vendre, et des **commerces qui
  tournent déjà** qu'on rachète ; le commerçant d'un commerce racheté travaille pour le joueur ; un local vide : on choisit ce qu'il
  devient dans une courte liste (choix B), puis il tourne comme les autres. À faire : lesquels sur la carte.
- **Gérer ses commerces sur le PC** (validé), depuis le PC de n'importe lequel de ses terrains : une appli « Commerces » (maquette
  d'abord, comme l'appli Stock / Salariés).
- La poignée de main et les clés dans la main (il faut un geste de PNJ et un objet tenu). Sur la carte, l'agent devra rentrer à
  l'agence des Fox au lieu d'aller au bout de la rue.
- La renommée qui décide SI on peut acheter (validé : plus c'est gros, plus il faut être connu) : pas encore de seuils.
- Les commerces de la carte principale ; défendre (attaques, gardes) ; les armes.

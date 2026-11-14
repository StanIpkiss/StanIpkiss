# La police

Relu le 2026-11-14 (création). Codé, compile ; pas vu en jeu. Benjamin : « quand un PNJ appelle, il faut que les policiers viennent…
selon la situation (si on est armé, plus tard) la police réagit différemment… ils nous mettent les menottes, on va au comico, on
réapparaît au comico, on a une amende ». Validé :
- la police vient de ce qui existe autour : un policier déjà sur la carte ; sinon à pied (ou en voiture : plus tard, quand les PNJ
  conduiront) ;
- on peut la **semer** ;
- l'**amende selon le délit** et des heures passées au poste ;
- on réapparaît **devant le bureau du shérif**.

## Le déroulé

1. Un délit est **dénoncé** (un témoin a fini d'appeler : `Loi.md`) → il va au **casier** du joueur (`Police`).
2. **La police vient** : le `Policier` libre le plus proche à moins de `distanceRenfortPolice` (200 m) ; sinon, au bout de
   `delaiArriveePolice` (8 s), un policier (`prefabPolicier`) **arrive à pied** à `distanceArriveePolice` (35 m), hors de la vue du joueur
   (derrière lui de préférence). Un policier qui **voit** lui-même un délit (`TemoinPnj`) ne téléphone pas : il poursuit, et c'est dénoncé
   tout de suite.
3. **La poursuite** (`Policier`) : il court vers le joueur, ou vers le dernier endroit où il l'a vu ; un **badge bleu à étoile**
   au-dessus de sa tête ; le joueur voit une **étoile bleue** en haut à droite tant qu'il est recherché (`EcranCombat`). Il voit le joueur
   jusqu'à 45 m de jour, la moitié la nuit, si rien ne le cache. **Semé** : il ne l'a pas vu depuis `tempsPourSemer` (15 s) → il
   abandonne et s'en va (venu pour l'appel : il disparaît ; sinon il reprend sa patrouille).
4. **L'arrestation** : au contact (1,6 m), s'il le voit, et le joueur à pied (un joueur K.O. aussi : un policier frappé se bat,
   `CombattantPnj`, puis l'arrête). Le joueur ne bouge plus ; le policier fait le geste (`Give_away_R`) ; `dureeMenottes` (2 s) ; l'écran
   au noir.
5. **Le poste** : l'heure avance (`heuresPoste` par délit : vol 2 h, vol de voiture 4 h, agression 2 h, meurtre 24 h) ; l'**amende**
   (`amendeVol` 100, `amendeVolVoiture` 500, `amendeAgression` 200, `amendeMeurtre` 2000, la somme du casier) est payée avec son
   argent ; ce qui manque est **dû** (objectif « Payer l'amende au shérif » ; `Police.PayerAmende`, à brancher sur le dialogue du shérif) ;
   le joueur réapparaît **devant le bureau du shérif** (la pastille « Bureau du shérif », sinon le bâtiment « SHERIFF » ; 6 m devant),
   la vie pleine ; le casier est vidé.

## Les classes (`Scripts/Loi`)

- **`Police`** : le casier, l'envoi, l'arrestation, le poste. Lit : `Recherche`, `Arrete` (Interaction bloque le déplacement),
  `AmendeDue`, `DelitsAuCasier`. Essai : `EssaiOublier`.
- **`Policier`** : sur le prefab Policier. `Tous`, `Libre`, `Poursuivre(joueur)`, `Rentrer()`. Ses déplacements par `CorpsPnj` ; en
  combat, la poursuite attend.
- **Prefab** : **Ranch > PNJ > Créer le prefab Policier** (capsule bleu foncé, « Parler », `Policier`, `TemoinPnj`, `FlanerPnj` : il
  patrouille autour de là où il est posé, `CaractereIci` 90 / 10 / 75 : il se bat ; mis tout seul dans ReglagesRanch > Police > Prefab
  Policier). Benjamin l'habille.

## Essayer

La scène d'essai des témoins (« Refaire la scène d'essai des témoins » après avoir créé le prefab Policier) : un bureau du shérif (le cube
« SHERIFF »), un policier en patrouille ; sur « Essai des témoins » : recherché ou non, délits au casier, amende due, « Oublier mon casier
et mon amende ».

## Pas encore

- **Armé** (Benjamin : « si on est armé, la police réagit différemment ») : avec les armes.
- La voiture de police (la conduite des PNJ) ; plusieurs policiers ; « recherché » qui dure après avoir semé ; payer l'amende au shérif
  (son dialogue) ; ce que l'arrestation coûte en respect (Hill) ou en renommée (à décider).

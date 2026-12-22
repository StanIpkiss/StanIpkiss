# Les mini-jeux du ranch (état au 2026-11-01)

Un **mini-jeu** est un geste où la caméra se cale sur le lieu de l'action, la souris règle l'outil, et [E] fait repartir. Tous héritent de `MiniJeu`
(`Scripts/Commun/MiniJeu.cs`, voir `Commun.md`). Cette fiche liste ceux qui existent, leur déclencheur et ce qu'on y fait ; les détails de chacun sont dans
la fiche du système indiqué. Relu le 2026-11-01.

## Ce qui est un mini-jeu

| Mini-jeu | Classe(s) | Déclencheur | Ce qu'on fait | Fiche |
|---|---|---|---|---|
| **Remplir le seau** à un jet | `Source` | seau ou bonbonne en main, [E] sur une source à jet | on place l'ouverture du seau sur le filet d'eau et on l'incline ; le débit dépend de l'alignement | `Eau.md` |
| **Remplir le seau** dans un bassin | `SourceDormante` | seau en main, [E] sur un bassin calme | le seau flotte : on le descend puis on le penche pour que le bord passe sous la surface | `Eau.md` |
| **Vider le seau** dans un abreuvoir | `Versement` (sur chaque abreuvoir) | seau en main, [E] sur l'abreuvoir | on tient le seau au bord du bac et on l'incline : le jet tombe dans le bac (ce qui tombe à côté est perdu) ; abreuvoir de poules : on ouvre d'abord le bouchon d'un clic | `Eau.md`, `Poulailler.md` |
| **Fourche à foin** : stock | `Grange` | [E] sur le stock de foin | piquer le tas, déplacer la fourche au-dessus du réceptacle (la brouette garée), clic gauche pour retourner la fourche | `Foin.md` |
| **Fourche à foin** : fournisseur | `Fournisseur` | [E] sur le tas d'un fournisseur | même geste, vers la camionnette garée là | `Foin.md` |
| **Dénouer la grosse botte** (à l'essai, scène de la clôture) | `MiniJeuFicelle` (sur `SupportFoin`) | [E] sur la ficelle de la botte neuve | attraper un bout du nœud, clic tenu, et tirer jusqu'à ce qu'il lâche, une seule fois | `Foin.md` |
| **Ramasser les œufs** | `RamassageOeufs` (sur chaque nid) | panier en main, [E] sur un nid qui a des œufs | dégager la paille d'un clic, porter chaque œuf jusqu'au panier | `Poulailler.md` |
| **Remplir la mangeoire** | `RemplissageMangeoire` | sac de graines en main, [E] sur la mangeoire | couper le haut du sac en suivant la ligne, puis le pencher au-dessus du bac | `Poulailler.md` |
| **Laver un cheval** | `LavageCheval` (sur le poste de lavage) | tuyau d'arrosage en main, [E] sur un cheval dans son box | arroser, clic gauche maintenu, chaque partie sale tour à tour ; la caméra tourne autour du cheval | `Lavage.md` |
| **Brosser un cheval** | `LavageCheval` en mode brosse (créé par `Brosse`) | brosse en main, colonne des actions du cheval ([E]) > « Brosser » | brosser, clic gauche maintenu, encolure, dos (vu d'en haut), flanc, croupe ; les mèches se couchent sous la brosse, elle frotte (son) | `Lavage.md` § 4 bis, `Elevage.md` |

Les employés refont à leur manière (sans caméra ni souris) le geste de l'eau et de la fourche (`Employes.md`).

## Ce qui n'est PAS un mini-jeu

- **Le lasso** est une **mécanique** (`Lasso`, `BeteSauvage`) : on le lance, la corde est simulée, une bête sauvage se débat et on la maîtrise à coups de clic
  (jauge de maîtrise) sans changer de caméra. Voir `Objets.md` et `Animaux.md` (section « lutte au lasso »).
- Mener une bête au licol, monter et conduire un cheval, poser un objet (abreuvoir, coffre…), acheter, dormir : des gestes ou des mécaniques, sans caméra cadrée.

## Ce qu'ils ont en commun

- Un seul à la fois ; pendant le geste, `mains.Occupe`, le regard est bloqué (les jauges du cheval monté sont cachées). Aucune consigne ni commande à l'écran (retirées le 2026-10-28) : seuls les refus passent
  par le message court du haut (« Panier plein », « Mangeoire pleine »).
- La souris règle l'outil (hauteur, inclinaison, ou position) ; `MiniJeu.FacteurSouris` permet à chacun d'être plus doux (le lavage : 0,4).
- [E] repart (ce que l'outil porte est rendu) ; un mini-jeu peut aussi se terminer seul (nid vide, panier plein, cheval propre).

## Ce qui n'existe pas encore

Pas de mini-jeu de soin pour les bovins ni pour les poules (nettoyage, brossage) ; la brosse des box est un accessoire sans effet ; le mini-jeu du pâturage (herbe) n'existe
pas. À décider avec Benjamin avant d'en écrire.

## Ajouter un mini-jeu

Voir `INDEX.md` (« Un mini-jeu ») : hériter de `MiniJeu` (`Decrire`, `PlacerOutil`, `Terminer`, `MettreAJour`), régler `Repere`, les limites et le cadrage ; ajouter ici une ligne.

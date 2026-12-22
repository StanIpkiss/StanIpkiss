using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // « Ranch > Outils et debug » : TOUS les outils du jeu dans une seule fenêtre (2026-11-16, Benjamin : « tous les debug du jeu,
    // réorganise-les dans une fenêtre : ça libère le menu Ranch, je peux debug plus facilement, je sais trouver tous mes boutons »).
    //  - Les outils sont les méthodes marquées [OutilRanch("Ranch/Catégorie/Nom")] (avant : [MenuItem]) : trouvés tout seuls (TypeCache).
    //  - Une catégorie par thème (le premier mot du chemin), avec une phrase qui dit à quoi elle sert ; dedans, un bouton par outil et,
    //    dessous, son explication : les lignes de commentaire écrites juste au-dessus de l'outil dans le code.
    //  - Recherche (nom, explication, catégorie) ; « Derniers utilisés » en haut ; un outil impossible maintenant est grisé ; une case à
    //    cocher montre son état.
    //  - Le menu Ranch ne garde que cette fenêtre. Un NOUVEL OUTIL : [OutilRanch(...)], jamais un [MenuItem("Ranch/...")].
    public class FenetreOutilsRanch : EditorWindow
    {
        [MenuItem("Ranch/Outils et debug", false, 0)]
        static void Ouvrir() => GetWindow<FenetreOutilsRanch>("Outils Ranch");

        class Outil
        {
            public string chemin, categorie, groupe, nom, aide, aideRangement;
            public MethodInfo methode, validation;
            public FieldInfo cocheChamp;
            public PropertyInfo cochePropriete;
            public int ordre;
            public bool? Coche => cocheChamp != null ? (bool?)(bool)cocheChamp.GetValue(null) : cochePropriete != null ? (bool?)(bool)cochePropriete.GetValue(null) : null;
        }

        // LE RANGEMENT (2026-11-16, Benjamin : « c'est encore illisible, tu as fait la même chose qu'avant dans une fenêtre ; catégorise tout
        // pour que je me retrouve facilement ») : par CE QU'IL VEUT FAIRE, avec un nom clair et une phrase pour chaque outil. Un outil
        // absent d'ici va dans « À ranger » (il ne disparaît jamais) : en ajouter un = une ligne ici. « (caché) » : un doublon.
        static readonly (string nom, string aide)[] Categories =
        {
            ("1. Tester en jeu", "Lancer un essai : un scénario complet, une petite scène, ou quelque chose dans la partie en cours."),
            ("2. Voir un problème", "Montrer ce qui se passe : fenêtres de debug, vue Scene, captures."),
            ("3. PNJ", "Les personnages : leur apparence, leurs dialogues, les poser dans la carte."),
            ("4. Circulation (voitures des PNJ)", "Les voitures des PNJ : le réseau de routes qu'ils suivent. (L'essai est dans « Tester en jeu ».)"),
            ("5. Carte principale", "La carte principale, par morceau : à relancer quand ce morceau change. Hors Play, carte ouverte, puis Ctrl+S."),
            ("6. Construire les autres scènes", "Refaire une autre scène depuis son générateur (ce qui y a été réglé à la main est perdu)."),
            ("7. Créer des objets (prefabs)", "Créer le prefab d'un objet (une seule fois : un prefab existant n'est jamais écrasé)."),
            ("8. Importer des assets", "Remettre en ordre des assets venus de Blender ou d'un pack."),
            ("9. Vérifier et réglages de travail", "Vérifier le projet et les réglages de ton éditeur."),
            ("10. Migrations (à lancer une fois)", "À lancer UNE fois sur une scène ou des prefabs existants (une copie d'avant est gardée). Déjà jouées : « Ranger »."),
            ("À ranger (nouveaux outils)", "Des outils pas encore rangés : à me signaler pour que je les range."),
        };

        // (chemin de l'outil sans « Ranch/ », catégorie, groupe, nom affiché, explication)
        static readonly (string chemin, string categorie, string groupe, string nom, string aide)[] Rangement =
        {
            ("Essais/TOUT LANCER : la carte de debug (parties sauvées)", "1. Tester en jeu", "La carte de debug", "TOUT LANCER : la carte de debug", "Ouvre la carte de debug (une copie de ta carte principale, faite la 1re fois) et lance le Play. Là, [F8] ne bloque pas la sauvegarde : [F5] sauve tout ce que tu as fait (terrains achetés, objets posés…), dans des parties à part de ta vraie partie."),
            ("Essais/Carte de debug : la refaire depuis la carte principale", "1. Tester en jeu", "La carte de debug", "Refaire la carte de debug", "Remplace la carte de debug par une nouvelle copie de ta carte principale (après l'avoir changée). Copie de l'ancienne dans Sauvegardes/ ; tes parties de debug sauvées restent."),
            ("Circulation/Retirer les réverbères et poteaux sur la route (carte principale)", "4. Circulation (voitures des PNJ)", "Le réseau routier", "Retirer les réverbères et poteaux sur la route", "Dans la carte principale : les réverbères, poteaux et le mobilier qui touchent la chaussée (ils bloquaient les voitures des Hill). La liste s'affiche avant ; une copie de la scène est faite dans Sauvegardes/Scenes-avant-retrait ; Ctrl+Z possible."),
            ("Circulation : TOUT LANCER (PNJ en voiture)", "1. Tester en jeu", "Un PNJ prend sa voiture", "TOUT LANCER : un PNJ prend sa voiture", "Lance le Play si besoin, pose un pick-up et un PNJ près de John : il monte, conduit, s'arrête aux bandes, se gare, entre dans une boutique. La caméra le suit."),
            ("Circulation : TOUT LANCER un habitant qui prend sa voiture", "1. Tester en jeu", "La circulation", "TOUT LANCER : un habitant prend sa voiture", "Un habitant sort de chez lui, monte dans sa voiture, sort de son allée en marche arrière, va au diner, se gare et finit à pied. John est à côté, la caméra le suit."),
            ("PNJ/Donner une voiture à chaque habitant (dans son allée)", "3. PNJ", "Habitants (carte principale)", "Donner une voiture à chaque habitant", "Un pick-up garé dans l'allée de chaque habitant ; il le prend quand c'est loin."),
            ("Circulation : TOUT LANCER la circulation (8 automobilistes)", "1. Tester en jeu", "La circulation", "TOUT LANCER : 8 automobilistes", "Huit voitures avec leur PNJ au volant, autour de John, qui roulent sans fin : voies, bandes d'arrêt, priorité à droite, distances. La caméra suit la première."),
            ("Circulation : TOUT LANCER l'essai du carrefour (priorité à droite)", "1. Tester en jeu", "La circulation", "TOUT LANCER : le carrefour (priorité à droite)", "Sur le carrefour le plus proche de John, une voiture par branche arrive en même temps : on voit qui laisse passer qui. Caméra au-dessus."),
            ("Circulation : essai PNJ en voiture à chaque Play", "1. Tester en jeu", "Un PNJ prend sa voiture", "Le lancer tout seul à chaque Play", "Coché : chaque Play de la carte principale lance l'essai du PNJ en voiture."),
            ("PNJ/TOUT LANCER : le commerçant ferme et rentre dormir", "1. Tester en jeu", "Les habitants", "TOUT LANCER : le commerçant ferme et rentre dormir", "Lance le Play si besoin, met l'heure 10 min avant la fermeture et amène John devant le comptoir ; la caméra suit le commerçant : il ferme, part à pied chez lui et s'y couche, sans jamais disparaître. État dans « Debug PNJ et circulation », journal Logs/Tests/commercant_habitant.txt."),
            ("Tutoriel : TOUT LANCER depuis le début (chez Stanley)", "1. Tester en jeu", "Le tutoriel", "TOUT LANCER : le tutoriel depuis le début", "Ouvre le tutoriel chez Stanley et lance le Play ; à la fin, la carte principale s'ouvre sur une partie neuve. [F9] passe l'étape en cours."),
            ("Tutoriel : TOUT LANCER au départ avec les Hill", "1. Tester en jeu", "Le tutoriel", "TOUT LANCER : le tutoriel au départ avec les Hill", "Reprend le tutoriel quand John monte dans la voiture des Hill (point de debug, sauvé à chaque montée) : le trajet jusqu'au domaine, puis la visite. Journal : Logs/Tests/tutoriel_hill.txt."),
            ("Tutoriel : TOUT LANCER la suite (arrivée sur Ton terrain)", "1. Tester en jeu", "Le tutoriel", "TOUT LANCER : la suite (arrivée sur Ton terrain)", "Ouvre le tutoriel directement quand Stanley donne Ton terrain (l'arrivée passée d'office) : son dialogue, puis PC, achats, poules, œufs, vente, puis les Hill. [F9] passe l'étape."),
            ("Téléphone : recevoir le message de Stanley maintenant", "1. Tester en jeu", "Le téléphone", "Recevoir le message de Stanley", "En Play : le message du lendemain matin arrive tout de suite, même déjà reçu. [Tab] sort le téléphone. Hors Play : lance le Play, puis reclique."),
            ("Essais/TOUT LANCER : le recrutement", "1. Tester en jeu", "Le recrutement", "TOUT LANCER : le recrutement", "Ouvre la scène d'essai du recrutement (la crée la 1re fois) et lance le Play : 3 candidats de loyautés différentes à embaucher par le dialogue, le PC, un poulailler. État et boutons dans l'inspecteur de « Essai du recrutement » ; journal Logs/Tests/recrutement.txt."),
            ("Essais/TOUT LANCER : le déménagement", "1. Tester en jeu", "Le déménagement (Fox)", "TOUT LANCER : le déménagement", "Ouvre la scène d'essai du déménagement (la crée la 1re fois) et lance le Play : porter les cartons et les meubles, les ranger dans le coffre du pick-up (le stock : 6 cases), conduire, tout porter dans la nouvelle maison. État dans l'inspecteur de « Nouvelle maison » ; journal Logs/Tests/demenagement.txt."),
            ("Essais/TOUT LANCER : le déménagement du contrat des Fox (quartier)", "1. Tester en jeu", "Le déménagement (Fox)", "TOUT LANCER : le déménagement du contrat", "Petit quartier de 8 maisons avec le vrai contrat des Fox (pas la carte principale) : la dette rachetée, les services donnés, John et le pick-up amenés devant l'ancienne maison du locataire ; la nouvelle est tirée au hasard (zone jaune, boussole)."),
            ("Dialogues : mettre à jour le patron des Fox et le chef des Reed (contrat commun)", "3. PNJ", "Dialogues", "Mettre à jour les dialogues du contrat commun", "Passe tout seul une fois : les répliques du patron des Fox et du chef des Reed sur le nouveau contrat, et le choix « annuler ». Ne touche pas une réplique réécrite ; copie d'avant dans Sauvegardes/Dialogues-avant-contrat-commun."),
            ("Objets/Armes du pack : réparer les matériaux (URP)", "8. Importer des assets", "Armes", "Armes du pack : réparer les matériaux", "Le pack Low Poly Weapons : ses matériaux passent en URP avec leur texture (se fait aussi tout seul à l'ouverture)."),
            ("Essais/TOUT LANCER : l'arme de poing", "1. Tester en jeu", "Armes", "TOUT LANCER : l'arme de poing", "Le pistolet en main (case 1) : clic droit viser, clic gauche tirer, [R] recharger ; des cibles à 10, 20 et 40 m et des habitants (ça tue). Onglet « Arme » de [F8], journal Logs/Tests/arme.txt."),
            ("Essais/Refaire la scène de l'arme de poing", "1. Tester en jeu", "Armes", "Refaire la scène de l'arme", "Reconstruit la scène d'essai de l'arme (après un changement du générateur)."),
            ("Objets/Créer le prefab du pistolet", "7. Créer des objets (prefabs)", "Armes", "Pistolet", "Le pistolet (M1911 du pack) : canon vers l'avant, crosse à l'origine, bout du canon, prise en main ; créé une fois, jamais écrasé ; relié dans les réglages s'il manque."),
            ("Boucle/Créer la copie d'essai de la carte principale", "1. Tester en jeu", "La boucle complète (copie de la carte)", "Créer la copie d'essai de la carte principale", "Une copie de ta carte principale pour essayer la boucle complète (clans qui jouent, permis, mairie, shérif) sans toucher ta vraie carte. Déjà faite : l'ouvre (ou la remplace, si tu le demandes)."),
            ("Boucle/Poser la mairie ici (objet sélectionné ou centre de la vue, copie de la carte)", "1. Tester en jeu", "La boucle complète (copie de la carte)", "Poser la mairie ici", "Dans la copie : la mairie (grand bâtiment, CITY HALL, horloge, place) sur l'objet sélectionné ou au centre de ta vue, la façade tournée vers toi. Puis Ctrl+S."),
            ("Boucle/Poser le bureau du shérif ici (objet sélectionné ou centre de la vue, copie de la carte)", "1. Tester en jeu", "La boucle complète (copie de la carte)", "Poser le bureau du shérif ici", "Dans la copie : le bureau du shérif (porche, SHERIFF, cellules, parking) sur l'objet sélectionné ou au centre de ta vue. Puis Ctrl+S."),
            ("Essais/TOUT LANCER : la croissance des bêtes", "1. Tester en jeu", "La croissance des bêtes", "TOUT LANCER : la croissance des bêtes", "Quatre veaux naissent dans un pâturage et deviennent adultes en une minute, avec les vrais modèles de Blender. Derrière toi, les âges côte à côte."),
            ("Essais/La croissance, en direct", "1. Tester en jeu", "La croissance des bêtes", "La croissance, en direct", "Pendant le Play : l'âge et la taille de chaque bête, une caméra qui la suit, revoir depuis la naissance, aller plus ou moins vite."),
            ("Essais/Refaire la scène de la croissance", "1. Tester en jeu", "La croissance des bêtes", "Refaire la scène de la croissance", "Reconstruit la scène d'essai de la croissance."),
            ("Construire/Les bovins et leurs âges (depuis Blender)", "7. Créer des objets (prefabs)", "Les bovins", "Les bovins et leurs âges (depuis Blender)", "Après un nouvel export de Blender : refait les corps (4 âges du taureau, 4 de la vache) et leurs animations. Les prefabs Vache et Taureau du jeu ne changent pas."),
            ("Essais/TOUT LANCER : le fumier (santé des bêtes)", "1. Tester en jeu", "Le fumier", "TOUT LANCER : le fumier", "Un pâturage, quelques bêtes : le fumier s'accumule et leur santé baisse. Tu le ramasses à la fourche (clic gauche), tu le charges dans la brouette, tu l'épands : les brins repoussent là où il est tombé."),
            ("Essais/Le fumier, en direct", "1. Tester en jeu", "Le fumier", "Le fumier, en direct", "Pendant le Play : le nombre de tas, la santé des bêtes, l'herbe, la brouette ; ajouter des tas, user l'herbe, accélérer le temps."),
            ("Essais/TOUT LANCER : le contrat d'un client fidèle", "1. Tester en jeu", "Négocier avec la boucherie", "TOUT LANCER : le contrat d'un client fidèle", "Tu arrives devant Sam, déjà fidèle, l'écran du contrat ouvert : un prix, des bêtes par semaine, en 1, 2 ou 3 livraisons. Ensuite, dans « Négocier : en direct », « Dormir jusqu'à demain » fait passer les jours."),
            ("Essais/TOUT LANCER : négocier avec la boucherie", "1. Tester en jeu", "Négocier avec la boucherie", "TOUT LANCER : négocier avec la boucherie", "D'abord son problème : amène-lui une bête d'au moins 500 kg. Ensuite, parle à Sam, choisis de lui vendre des bêtes, et négocie : le prix, le nombre de bêtes, le délai. Au début il refuse sans dire pourquoi ; plus il est fidèle, plus il parle. Puis amène tes vraies bêtes au van : vise son enclos, [E], la bête y va seule. Le compte y est : retourne le voir, il te paye. Chiffres fictifs."),
            ("Essais/TOUT LANCER : Sam me paye (liasses)", "1. Tester en jeu", "Négocier avec la boucherie", "TOUT LANCER : Sam me paye", "Juste le paiement : tu es face à Sam et il te donne ses liasses tout de suite. Dans la fenêtre « Négocier : en direct » : le refaire (face à face ou derrière son comptoir), au ralenti (×0.3), et régler les bras."),
            ("Essais/TOUT LANCER : la progression avec les bêtes", "1. Tester en jeu", "La progression avec les bêtes", "TOUT LANCER : la progression avec les bêtes", "Quatre pâturages équipés, du début au gros élevage, et tous les transports de l'eau, du foin et des bêtes, utilisables pour de vrai. Tu arrives à l'étape 1."),
            ("Essais/La progression avec les bêtes, en direct", "1. Tester en jeu", "La progression avec les bêtes", "La progression, en direct", "Pendant le Play : un bouton par étape et par transport pour y aller tout de suite, l'eau et le foin de chaque pâturage, ce que fait l'employé, la vitesse du temps."),
            ("Essais/Refaire la scène de la négociation avec la boucherie", "1. Tester en jeu", "Négocier avec la boucherie", "Refaire la scène de la négociation", "Reconstruit la scène d'essai de la négociation (générée). Les chiffres de Sam sont sur son prefab : ils ne sont pas touchés."),
            ("Essais/Mettre les bêtes dans la remorque", "1. Tester en jeu", "Mettre les bêtes dans la remorque", "Mettre les bêtes dans la remorque", "Les mettre dans la remorque, à pied ou à cheval : toi dans le pâturage, le lasso en main, le pick-up et la remorque de 4 places ouverte juste devant le portail."),
            ("Essais/Livrer à l'abattoir", "1. Tester en jeu", "Livrer à l'abattoir", "Livrer à l'abattoir", "Quatre boutons : livrer 4 bêtes pour Sam (déjà dans la remorque, du déchargement jusqu'à sa vitrine), sa première bête, seulement le camion, ou les Hill qui livrent. L'état de chacun s'écrit en direct."),
            ("Essais/Négocier avec la boucherie, en direct", "1. Tester en jeu", "Négocier avec la boucherie", "La négociation, en direct", "Pendant le Play : sa fidélité (et passer directement à Client ou Fidèle), ce qui compte pour lui, jusqu'où il irait, la livraison en cours, la vitesse du temps."),
            ("Essais/TOUT LANCER : la boucherie (prototype économique)", "1. Tester en jeu", "La boucherie (prototype économique)", "TOUT LANCER : la boucherie (prototype économique)", "Décisions du Studio DEC-002 et DEC-003 : une boucherie indépendante, un habitant qui a faim et vient acheter, un éleveur que le boucher appelle quand le rayon se vide. Le stock se voit sur le rayon, l'argent passe de main en main. Ouvre l'état en direct ; journal Logs/Tests/economie_boucherie.txt."),
            ("Essais/Refaire la scène de la boucherie (prototype économique)", "1. Tester en jeu", "La boucherie (prototype économique)", "Refaire la scène de la boucherie", "Reconstruit la scène d'essai de la boucherie (générée, rien de toi dedans)."),
            ("Essais/Économie : la boucherie, en direct", "1. Tester en jeu", "La boucherie (prototype économique)", "La boucherie, en direct", "Pendant le Play : le stock, la trésorerie, ce que font le boucher, l'habitant et l'éleveur (« Voir »), et la vitesse du temps."),
            ("Essais/TOUT LANCER : la saisie des Hill (dette pas payée)", "1. Tester en jeu", "Les Hill", "TOUT LANCER : la saisie des Hill", "La scène du vol complet, la dette en plus : les Hill viennent saisir la bête la plus chère (comme un vol : payer, se battre, laisser faire) ; partie avec eux, sa valeur est retirée de la dette."),
            ("Essais/TOUT LANCER : ramener la voiture aux Reed (quartier)", "1. Tester en jeu", "Les Reed", "TOUT LANCER : ramener la voiture aux Reed", "Le petit quartier d'essai avec le chef des Reed (bout ouest de la rue) : demande-lui de l'aide pour ta dette, récupère le pick-up posé devant une maison, ramène-le dans l'anneau jaune : il efface ta dette."),
            ("Essais/TOUT LANCER : faire payer les habitants (contrat des Fox, quartier)", "1. Tester en jeu", "Le déménagement (Fox)", "TOUT LANCER : faire payer les habitants", "Le même petit quartier avec le vrai contrat des Fox : John amené devant la maison d'un habitant qui doit de l'argent ; l'argent se remet au patron des Fox, au bout de la rue."),
            ("Essais/Contrat des Fox : finir toutes les missions sauf faire payer (en Play)", "1. Tester en jeu", "Le déménagement (Fox)", "Finir les autres missions du contrat", "En Play : les œufs et le déménagement sont marqués faits ; il ne reste que les habitants à faire payer, puis « Voir la secrétaire pour les missions »."),
            ("Essais/Refaire la scène d'essai du déménagement du contrat", "1. Tester en jeu", "Le déménagement (Fox)", "Refaire la scène du déménagement du contrat", "Reconstruit le petit quartier d'essai du déménagement du contrat."),
            ("Essais/Refaire la scène d'essai du déménagement", "1. Tester en jeu", "Le déménagement (Fox)", "Refaire la scène d'essai du déménagement", "Reconstruit la scène d'essai du déménagement (le locataire, son dialogue et les prefabs des affaires ne sont pas écrasés)."),
            ("Essais/Refaire la scène d'essai du recrutement", "1. Tester en jeu", "Le recrutement", "Refaire la scène d'essai du recrutement", "Reconstruit la scène d'essai du recrutement (le dialogue des candidats n'est pas écrasé)."),
            ("Clans/Créer le dialogue de la patrouille", "3. PNJ", "Dialogues des clans", "Créer le dialogue de la patrouille", "Le dialogue du racket des Hill (« RacketHill » : donner un panier, refuser et fuir, ou se battre). Il se crée tout seul à la compilation s'il manque ; ce bouton le sélectionne. Jamais retouché ensuite : à réécrire dans Ranch > Dialogues, Systèmes, « Les Hill »."),
            ("Essais/TOUT LANCER : livrer au parc de vente (carte principale)", "1. Tester en jeu", "La vente des bêtes", "TOUT LANCER : livrer au parc de vente (carte principale)", "Dans TA carte : ouvre la carte principale, lance le Play ; ton pick-up et le van garés au parc de vente, l'arrière contre l'enclos du boucher, la porte ouverte, un taureau et une vache prêts dedans, John à côté. La 1re fois, il pose le parc lui-même (copie avant) et enregistre la carte. Journal : Logs/Tests/parc_vente.txt."),
            ("Essais/TOUT LANCER : la progression", "1. Tester en jeu", "La progression", "TOUT LANCER : la progression", "Ouvre une scène à part (la crée la 1re fois) avec TOUS les acheteurs le long d'une rue (les clients des œufs, les maisons, le bureau du comté, la boucherie, l'abattoir, les ranchs), ton ranch, ton pick-up, le van et 10 paniers pleins ; lance le Play et ouvre [F8] > Progression : 5 boutons, un par palier de renommée (Inconnu → Le boss). Chaque clic met ta partie à l'étape (renommée, argent, permis, offres refaites) ; la liste dit qui t'achète (vert) et ce qui reste fermé (rouge, pourquoi). Journal Logs/Tests/progression.txt."),
            ("Essais/Refaire la scène de la progression", "1. Tester en jeu", "La progression", "Refaire la scène de la progression", "Reconstruit la scène d'essai de la progression (après un changement des clients ou des prefabs)."),
            ("Essais/TOUT LANCER : les commandes de bêtes (carte principale)", "1. Tester en jeu", "La vente des bêtes", "TOUT LANCER : les commandes de bêtes (carte principale)", "Dans TA carte : ouvre la carte principale, lance le Play ; ton pick-up et le van garés au bord de la route près de ton ranch, porte ouverte, une bête de chaque sorte demandée derrière (veaux sevrés, vache, génisses, taureau d'élite, bête pour le boucher), l'enclos de livraison de chaque client posé, une offre 1★, 2★ et 3★ dans l'appli Commandes du téléphone. Journal : Logs/Tests/commandes_betes.txt."),
            ("Essais/TOUT LANCER : les missions de chevaux (carte de debug)", "1. Tester en jeu", "La carte de debug", "TOUT LANCER : les missions de chevaux", "Dans la carte de debug : lance le Play, te donne la renommée 40 et le « Permis pour les chevaux », t'achète le « Ranch de la prairie » (135 × 130 m, à côté du tien) et y pose une écurie, une carrière et une grange (de vrais bâtiments : déplaçables au PC, sauvés à [F5]), grange pleine de foin, râteliers et bacs des box pleins ; tes chevaux d'essai dans les box (sans compétence, une compétence, celui qu'il faut pour la 2★ et pour la 3★ ; licol mis) ; ton pick-up et le van garés à la route la plus proche (porte ouverte), une longe dans tes mains, et une offre 1★, 2★ et 3★ dans l'appli Commandes. Relancé sur une partie sauvée : rien n'est posé deux fois. Journal : Logs/Tests/commandes_chevaux.txt."),
            ("Essais/TOUT LANCER : la vente des bêtes", "1. Tester en jeu", "La vente des bêtes", "TOUT LANCER : la vente des bêtes", "Ouvre une petite scène à part (la crée la 1re fois) et lance le Play : ton pâturage avec 3 taureaux et 3 vaches (prête Excellent, prête Supérieur, pas prête), ton pick-up et le van à bêtes, le boucher et l'abattoir avec leur enclos de vente. État : inspecteur de « Essai de la vente des bêtes » ; journal Logs/Tests/vente_betes.txt."),
            ("Essais/Refaire la scène de la vente des bêtes", "1. Tester en jeu", "La vente des bêtes", "Refaire la scène de la vente des bêtes", "Reconstruit la scène d'essai de la vente des bêtes."),
            ("Essais/TOUT LANCER : le vol de bêtes", "1. Tester en jeu", "Le vol de bêtes", "TOUT LANCER : le vol de bêtes", "Ouvre la scène du vol (la crée la 1re fois) et lance le Play : la nuit, deux hommes des Hill viennent charger des vaches. État et boutons sur « Essai du vol » ; journal Logs/Tests/vol_betes.txt."),
            ("Essais/TOUT LANCER : le vol complet (route, employé, message)", "1. Tester en jeu", "Le vol de bêtes", "TOUT LANCER : le vol complet", "Ouvre une petite scène à part (la crée la 1re fois) et lance le Play : les Hill viennent par la route, un employé prévient John par message, ils chargent des vaches et repartent. La carte principale n'est pas ouverte. État et boutons sur « Vols des Hill » ; journal Logs/Tests/vol_carte.txt."),
            ("Essais/Refaire la scène du vol complet", "1. Tester en jeu", "Le vol de bêtes", "Refaire la scène du vol complet", "Reconstruit la scène d'essai du vol complet."),
            ("Essais/Refaire la scène d'essai du vol de bêtes", "1. Tester en jeu", "Le vol de bêtes", "Refaire la scène du vol de bêtes", "Reconstruit la scène d'essai du vol de bêtes."),
            ("Essais/TOUT LANCER : la forêt des collines", "1. Tester en jeu", "La forêt des collines (performances)", "TOUT LANCER : la forêt des collines", "Une scène à part avec un morceau des vraies collines de ta carte (copiées, ta carte n'est pas touchée) : vole au bord de la zone de jeu et compare ce qui peut remplacer les sapins des collines. [1] vrais sapins, [2] la forêt des collines (sapins en série au pied, canopée au-delà de 150 m, sapins plantés en plus), [3] sans arbres ; [C] point de vue suivant ; [M] chiffre chaque effet (Logs/Tests/foret_collines.txt)."),
            ("Essais/Refaire la scène de la forêt des collines", "1. Tester en jeu", "La forêt des collines (performances)", "Refaire la scène de la forêt des collines", "Reconstruit la scène d'essai de la forêt des collines (après une retouche des sapins ou de la carte)."),
            ("Essais/TOUT LANCER : la vitrine des améliorations", "1. Tester en jeu", "Les améliorations", "TOUT LANCER : la vitrine des améliorations", "Ouvre la scène qui montre toutes les étapes d'amélioration (objets, abreuvoirs, coffres, poulaillers, pâturages…) avec leur prix (la crée la 1re fois) et lance le Play : John s'y promène."),
            ("Essais/Refaire la vitrine des améliorations", "1. Tester en jeu", "Les améliorations", "Refaire la vitrine des améliorations", "Reconstruit la vitrine des améliorations (prix, contenances et modèles à jour ; ce qui y a été déplacé à la main est perdu)."),
            ("Essais/Scène d'essai des témoins", "1. Tester en jeu", "Scènes d'essai (ouvrent une petite scène)", "Témoins d'un vol", "Une voiture à voler et quatre habitants de caractères différents : qui appelle, fuit, vient se battre, s'en fiche."),
            ("Essais/Refaire la scène d'essai des témoins", "1. Tester en jeu", "Scènes d'essai (ouvrent une petite scène)", "Témoins d'un vol : refaire la scène", "Reconstruit la scène d'essai des témoins (si elle a été abîmée ou a changé)."),
            ("Essais/Scène d'essai du choix des actions", "1. Tester en jeu", "Scènes d'essai (ouvrent une petite scène)", "Choix des actions (colonne à côté de [E])", "Un cube avec plusieurs actions pour essayer la colonne des actions."),
            ("Essais/Scène d'essai du menu du boucher", "1. Tester en jeu", "Scènes d'essai (ouvrent une petite scène)", "Menu du boucher", "Ouvre la petite scène qui affiche le menu du boucher tout seul au Play."),
            ("Essais/Refaire la scène d'essai du menu du boucher", "1. Tester en jeu", "Scènes d'essai (ouvrent une petite scène)", "Menu du boucher : refaire la scène", "Reconstruit la scène d'essai du menu du boucher."),
            ("Essais/Achats libres (terrain acheté, 5 000 €)", "1. Tester en jeu", "Dans la partie en cours (en Play)", "Achats libres : terrain acheté + 5 000 €", "Pour essayer les boutiques sans gagner l'argent avant."),
            ("Essais/Deux bêtes à vendre près du joueur", "1. Tester en jeu", "Dans la partie en cours (en Play)", "Deux bêtes à vendre près de John", "Pose deux bêtes à côté de John pour essayer la vente."),
            ("Essais/Menu du boucher (3 bêtes d'essai)", "1. Tester en jeu", "Dans la partie en cours (en Play)", "Menu du boucher avec 3 bêtes", "Ouvre le menu du boucher avec trois bêtes d'essai."),
            ("Débogage/Élevage (tester une compétence)", "1. Tester en jeu", "Dans la partie en cours (en Play)", "Élevage : tester une compétence", "Essayer une compétence de cheval (saut, sprint…) sans tout l'élevage."),
            ("Tests/Lancer les scénarios", "1. Tester en jeu", "Banc d'essai (plus utilisé)", "Lancer les scénarios du banc", "L'ancien banc d'essai automatique (on ne s'en sert plus, sauf si tu le redemandes)."),
            ("Tests/Ouvrir le dernier rapport", "1. Tester en jeu", "Banc d'essai (plus utilisé)", "Ouvrir le dernier rapport du banc", "Le rapport du dernier passage du banc."),
            ("Tests/Laisser Claude lancer les essais ici", "1. Tester en jeu", "Banc d'essai (plus utilisé)", "Laisser Claude lancer les essais ici", "Coché : Claude peut lancer le banc dans cet éditeur (hors Play)."),
            ("Debug PNJ et circulation", "2. Voir un problème", "Fenêtres de debug", "Debug PNJ et circulation (fenêtre)", "L'essai du PNJ en voiture en direct, ce que fait chaque habitant, et ce qui se dessine dans la vue Scene (voies, bandes d'arrêt, places)."),
            ("Interface dans la vue Scene", "2. Voir un problème", "Vue Scene", "Montrer l'interface dans la vue Scene", "Coché : les panneaux d'interface se voient aussi dans la vue Scene."),
            ("Débogage/Mesurer les performances (8 s en Play)", "2. Voir un problème", "Fenêtres de debug", "Mesurer les performances (8 s)", "Pendant que tu joues là où ça rame (ou lance le Play tout seul) : enregistre 8 s et écrit ce qui coûte, script par script, dans Logs/Tests/performances.txt. Ne change rien au jeu."),
            ("Débogage/Comparer les réglages de rendu (50 s en Play)", "2. Voir un problème", "Fenêtres de debug", "Comparer les réglages de rendu (50 s)", "Au même endroit, ne bouge pas : essaie chaque réglage 3 s (ombres plus courtes, SSAO, arbres, herbe, distance de vue) et chiffre ce que chacun coûte, carte graphique comprise, dans Logs/Tests/comparaison_rendu.txt. Remet tout comme avant : rien n'est gardé."),
            ("Débogage/Mesurer les saccades (60 s en Play)", "2. Voir un problème", "Fenêtres de debug", "Mesurer les saccades (60 s)", "Joue normalement pendant 60 s là où ça saccade (ou lance le Play tout seul) : chaque à-coup est noté avec ce qui l'a causé et qui l'a demandé, dans Logs/Tests/saccades.txt. Ne change rien au jeu."),
            ("Débogage/Qu'est-ce qui bouche la vue ?", "2. Voir un problème", "Vue Scene", "Qu'est-ce qui bouche la vue ?", "Dit quel objet est devant la caméra du jeu."),
            ("Outils/Redresser la vue Scene", "2. Voir un problème", "Vue Scene", "Redresser la vue Scene", "Remet la vue Scene droite (elle était penchée)."),
            ("Débogage/Captures des routes", "2. Voir un problème", "Captures", "Captures des routes", "~150 images des routes dans Captures/ (à supprimer ensuite)."),
            ("Circulation : fenêtre de l'essai et du réseau routier", "(caché)", "", "", ""),
            ("PNJ/Circulation : voir le réseau routier", "(caché)", "", "", ""),
            ("PNJ/Nouveau personnage", "3. PNJ", "Apparence des personnages", "Nouveau personnage (créateur)", "Crée une fiche de personnage et ouvre le créateur pour le retoucher."),
            ("PNJ/Donner un personnage au hasard aux habitants sans fiche", "3. PNJ", "Apparence des personnages", "Donner un personnage aux habitants sans fiche", "Chaque habitant sans fiche en reçoit une, tirée au hasard (il devient visible dans la scène)."),
            ("PNJ/Préparer l'essai des apparences", "3. PNJ", "Apparence des personnages", "Préparer les pièces des PNJ", "Copie et règle les pièces (têtes, habits…), le catalogue et la scène d'essai des apparences."),
            ("PNJ/Faire les vignettes des pièces", "3. PNJ", "Apparence des personnages", "Faire les vignettes des pièces", "Les petites images des pièces pour le créateur de personnages."),
            ("Dialogues", "3. PNJ", "Dialogues", "Éditeur de dialogues (fenêtre)", "Tes dialogues en cartes reliées, par personnage."),
            ("PNJ/Préparer les dialogues (Yarn)", "3. PNJ", "Dialogues", "Préparer les dialogues (Yarn)", "Refait le projet Yarn avec tous les dialogues."),
            ("PNJ/Dialogue de base du sellier (s'il n'en a pas)", "3. PNJ", "Dialogues", "Dialogue de base du sellier", "Lui crée son dialogue s'il n'en a pas."),
            ("PNJ/Poser les habitants et leurs lieux de vie (carte principale)", "3. PNJ", "Habitants (carte principale)", "Poser les habitants", "4 habitants avec leur cerveau, leurs maisons, le diner, les bancs (une seule fois)."),
            ("PNJ/Ouvrir les maisons des habitants", "3. PNJ", "Habitants (carte principale)", "Ouvrir les maisons des habitants", "Porte, pièce, lit, table, fauteuil et passage d'entrée dans leurs maisons."),
            ("PNJ/Refaire le lieu du diner", "3. PNJ", "Habitants (carte principale)", "Refaire le lieu du diner", "Ses places dans la salle, face au comptoir."),
            ("PNJ/Commerçant et promeneur : en faire des habitants", "3. PNJ", "Habitants (carte principale)", "Commerçant et promeneur : en faire des habitants", "Leur donne un cerveau et une vraie maison ouverte (le commerçant garde son travail au comptoir, aux mêmes heures) : ils ne disparaissent plus. Copie de la scène avant, Ctrl+Z, relançable ; puis Ctrl+S."),
            ("PNJ/Poser le commerçant du General Store (carte principale)", "3. PNJ", "Commerçants (carte principale)", "General Store", "Le commerçant et sa routine."),
            ("PNJ/Poser le boucher (boutique BUTCHER, carte principale)", "3. PNJ", "Commerçants (carte principale)", "Boucher", "Derrière le comptoir de BUTCHER."),
            ("PNJ/Poser l'abattoir (boutique Slaughterhouse, carte principale)", "3. PNJ", "Commerçants (carte principale)", "Abattoir", "Dans le Slaughterhouse."),
            ("PNJ/Poser la sellerie (boutique BOOTS & SADDLES → SELLERIE, carte principale)", "3. PNJ", "Commerçants (carte principale)", "Sellerie", "Renomme BOOTS & SADDLES en SELLERIE et y pose le sellier."),
            ("PNJ/Poser le marché aux bêtes ici (objet sélectionné ou centre de la vue, carte principale)", "3. PNJ", "Commerçants (carte principale)", "Marché aux bêtes ici", "À l'objet sélectionné, sinon au centre de la vue Scene."),
            ("PNJ/Poser le matériel agricole ici (objet sélectionné ou centre de la vue, carte principale)", "3. PNJ", "Commerçants (carte principale)", "Matériel agricole ici", "À l'objet sélectionné, sinon au centre de la vue Scene."),
            ("PNJ/Poser ou refaire Beckwood Trucks (vendeur et parking propre, carte principale)", "3. PNJ", "Commerçants (carte principale)", "Beckwood Trucks", "Le vendeur de véhicules et son parking (relançable)."),
            ("PNJ/Poser le vendeur de pâturages ici (objet sélectionné ou centre de la vue, carte principale)", "3. PNJ", "Commerçants (carte principale)", "Vendeur de pâturages ici", "Les 4 pâturages, livrés au PC de ton terrain. À l'objet sélectionné, sinon au centre de la vue Scene."),
            ("PNJ/Commerçants : les mettre devant leur bâtiment (carte principale)", "3. PNJ", "Commerçants (carte principale)", "Commerçants devant leur bâtiment", "Ceux qui sont à l'intérieur vont sur le trottoir devant leur porte (copie de la scène avant, Ctrl+Z)."),
            ("PNJ/Créer le prefab Banquier", "3. PNJ", "Prefabs de PNJ", "Banquier", "La HILL NATIONAL BANK (la dette)."),
            ("PNJ/Créer le prefab PatronFox", "3. PNJ", "Prefabs de PNJ", "Patron des Fox", "Dans son bureau de l'agence."),
            ("PNJ/Créer le prefab SecretaireFox", "3. PNJ", "Prefabs de PNJ", "Secrétaire des Fox", "À l'accueil de l'agence."),
            ("PNJ/Créer le prefab ChefReed", "3. PNJ", "Prefabs de PNJ", "Chef des Reed", "Au ranch des Reed, dans le désert."),
            ("PNJ/Créer le prefab HabitantDebiteurFox", "3. PNJ", "Prefabs de PNJ", "Habitants qui doivent de l'argent aux Fox", "Pour la mission des Fox : les 2 habitants à faire payer (nom, look et dialogue chacun)."),
            ("PNJ/Créer le prefab HabitantOeufsFox", "3. PNJ", "Prefabs de PNJ", "Habitants qui attendent des œufs des Fox", "Pour la mission des Fox : les 3 habitants (nom, look et dialogue chacun) à qui livrer 6 œufs."),
            ("PNJ/Créer le prefab PromeneurResidences", "3. PNJ", "Prefabs de PNJ", "Promeneur des résidences", "Un habitant qui se promène (témoin)."),
            ("PNJ/Circulation : générer le réseau routier", "4. Circulation (voitures des PNJ)", "Le réseau routier", "Générer le réseau routier", "Voies, bandes d'arrêt, places de parking (à relancer quand les routes ou les parkings changent)."),
            ("Véhicules/Pick-up 4x4 : collisions par morceaux (benne ouverte)", "7. Créer des objets (prefabs)", "Véhicules", "Pick-up 4x4 : collisions par morceaux", "Remplace la boîte unique du pick-up par des morceaux (châssis, cabine, capot, côtés de la benne, hayon) : la benne est ouverte. Toutes les copies suivent. Copie d'avant dans Sauvegardes/."),
            ("Carte/Dessiner la carte illustrée (carte ouverte)", "5. Carte principale", "Voir la carte", "Dessiner la carte illustrée (appli Carte)",
                "Dessine une fois la carte de toute la vallée dans le style validé (arbres, sapins, cactus, montagnes, bâtiments en relief) d'après ton vrai monde, pour l'appli Carte du téléphone. Ne change pas la scène. À relancer quand la carte change."),
            ("Carte/Photo de la carte vue du ciel (carte ouverte)", "5. Carte principale", "Voir la carte", "Photo de la carte vue du ciel",
                "Deux photos prises d'en haut (toute la carte, la ville) et les noms des lieux, dans Logs/Tests/CarteVueDuCiel : pour découper les quartiers avec Claude. Ne change rien à la scène."),
            ("Carte/Ton terrain : la clôture sur la carte (carte ouverte)", "5. Carte principale", "Ton terrain (tutoriel)", "Ton terrain : la clôture sur la carte", "Pose la clôture blanche et son portail sur les piquets de Ton terrain, dans la scène (les piquets sont cachés) : en jeu, elle est déjà là. Relançable. Puis Ctrl+S, puis « Construire le tutoriel »."),
            ("Carte/Ton terrain : la petite maison sur la carte (carte ouverte)", "5. Carte principale", "Ton terrain (tutoriel)", "Ton terrain : la petite maison sur la carte", "La petite maison du terrain (lit, PC) devient visible sur la carte (elle était cachée jusqu'à l'achat). Puis Ctrl+S, puis « Construire le tutoriel »."),
            ("Carte/Ton terrain : portail de la clôture (carte ouverte)", "5. Carte principale", "Ton terrain (tutoriel)", "Ton terrain : portail de la clôture", "Un portail (deux poteaux et une barrière) dans l'ouverture du chemin d'entrée : il apparaît avec la clôture quand Stanley donne le terrain. Puis Ctrl+S, puis « Construire le tutoriel »."),
            ("Carte/Ferme de Stanley : retirer son PC et sa propriété (carte ouverte)", "5. Carte principale", "Ton terrain (tutoriel)", "Ferme de Stanley : retirer son PC et sa propriété", "Stanley n'a pas de PC : il sort du prefab de sa maison (copie d'avant gardée), sa ferme n'est plus une propriété du joueur, et les zones « Ton terrain » en double sont nettoyées. Puis Ctrl+S, puis « Construire le tutoriel »."),
            ("Carte/Dialogue de Stanley : il donne Ton terrain (carte ouverte)", "5. Carte principale", "Ton terrain (tutoriel)", "Dialogue de Stanley : il donne Ton terrain", "Crée le dialogue (s'il n'existe pas : tes textes ne sont jamais écrasés) et le pose sur Stanley ; il l'aborde à l'arrivée. À réécrire dans Ranch > Dialogues (champ du dialogue en haut). Puis Ctrl+S."),
            ("Carte/Ferme de Stanley : clôture, portail et arrivée de John (carte ouverte)", "5. Carte principale", "Ton terrain (tutoriel)", "Ferme de Stanley : clôture, portail, arrivée de John", "Remet la clôture blanche et son portail autour de la ferme de Stanley, pose l'arrivée de John devant Stanley et relie Stanley à l'étape où il donne le terrain. Ne refait rien de ce qui existe. Puis Ctrl+S, puis « Construire le tutoriel »."),
            ("Carte/Brancher la sauvegarde (carte principale)", "5. Carte principale", "Sauvegarde", "Brancher la sauvegarde", "Le Play reprend la dernière sauvegarde ; [F5] sauvegarde ; [F10] parties nommées. Une fois, puis Ctrl+S."),
            ("Carte/Ton terrain : garer le pick-up du joueur devant (carte ouverte)", "5. Carte principale", "Ton terrain (tutoriel)", "Garer le pick-up de John devant Ton terrain", "Le pick-up 4x4 de John, garé à côté de l'endroit où il arrive à la fin du tutoriel ; déjà posé : il y est déplacé. Ajuste-le à la main si besoin, puis Ctrl+S."),
            ("Carte/Poser le pick-up du joueur ici (objet sélectionné ou centre de la vue)", "5. Carte principale", "Sauvegarde", "Poser le pick-up du joueur", "Le pick-up 4x4 de John, à côté de John (ou à l'objet sélectionné) ; déjà posé : il y est déplacé. Puis Ctrl+S. Sauvegardé à sa place."),
            ("Carte/Nouvelle partie (effacer la sauvegarde de la carte principale)", "5. Carte principale", "Sauvegarde", "Nouvelle partie (repartir de zéro)", "Demande d'abord, puis met de côté la sauvegarde automatique de la carte principale (dans Sauvegardes/Avant-nouvelle-partie_<date>/, récupérable) ; les parties nommées du menu [F10] sont gardées."),
            ("Construire la carte principale", "5. Carte principale", "Toute la carte", "Construire la carte principale (tout refaire)", "Refait toute la carte (long)."),
            ("Mettre à jour la carte ouverte", "5. Carte principale", "Toute la carte", "Mettre à jour la carte ouverte", "Ajoute ce qui manque à la carte ouverte sans tout refaire."),
            ("Carte/Relief, désert et montagnes (fenêtre)", "5. Carte principale", "Relief et terrain", "Relief, désert et montagnes (fenêtre)", "Régler et refaire le relief."),
            ("Carte/Affleurements rocheux (montagnes et flanc du plateau)", "5. Carte principale", "Relief et terrain", "Affleurements rocheux", "Les rochers des montagnes et du flanc du plateau."),
            ("Outils/Terrain : oublier mes retouches à la main", "5. Carte principale", "Relief et terrain", "Oublier mes retouches du terrain", "Les passes ne garderont plus ton relief sculpté."),
            ("Outils/Terrain : revenir au terrain d'avant la dernière passe", "5. Carte principale", "Relief et terrain", "Revenir au terrain d'avant la dernière passe", "Annule la dernière passe sur le relief."),
            ("Carte/Routes : refaire toutes les tuiles du pack", "5. Carte principale", "Routes", "Refaire toutes les routes", "Rubans, carrefours, collisions, terrain aplani dessous."),
            ("Carte/Forêt des collines : poser (sapins des collines en série, canopée, plus d'arbres)", "5. Carte principale", "Arbres", "Forêt des collines : poser", "Carte principale ouverte : plante beaucoup plus de sapins dans les collines hors de la zone de jeu, les retire du terrain et les dessine en série (sapins au pied, canopée au-delà de 150 m), dans toutes les scènes de ce terrain. Copie avant dans Sauvegardes/."),
            ("Carte/Arbres de la zone : dessiner en série (plus d'images par seconde)", "5. Carte principale", "Arbres", "Arbres de la zone : dessiner en série", "Carte principale ouverte : les arbres de la zone de jeu quittent le terrain et sont dessinés en série (mêmes sapins, mêmes détails, mêmes collisions) : plus d'images par seconde. Copie avant dans Sauvegardes/."),
            ("Carte/Arbres de la zone : remettre dans le terrain (pour les peindre ou les gommer)", "5. Carte principale", "Arbres", "Arbres de la zone : remettre dans le terrain", "Les arbres de la zone reviennent dans le terrain, pour les peindre ou les gommer à la main ; relance « dessiner en série » après."),
            ("Carte/Forêt des collines : remettre (les sapins des collines dans le terrain)", "5. Carte principale", "Arbres", "Forêt des collines : remettre", "Défait la pose : les sapins des collines reviennent dans le terrain, la forêt est retirée des scènes."),
            ("Carte/Peupler les arbres (vallée de l'ouest et montagnes)", "5. Carte principale", "Arbres", "Peupler les arbres", "Vallée de l'ouest et montagnes."),
            ("Carte/Remettre les arbres cachés par le peuplement", "5. Carte principale", "Arbres", "Remettre les arbres cachés", "Ceux que le peuplement avait cachés."),
            ("Carte/Poser au sol les arbres en l'air", "5. Carte principale", "Arbres", "Poser au sol les arbres en l'air", "Recolle au sol les arbres qui flottent."),
            ("Carte/Retirer tous les arbres du désert", "5. Carte principale", "Arbres", "Retirer les arbres du désert", ""),
            ("Carte/Supprimer les sapins sur les routes et trottoirs", "5. Carte principale", "Arbres", "Retirer les sapins sur les routes", ""),
            ("Carte/Gomme à arbres", "5. Carte principale", "Arbres", "Gomme à arbres", "Effacer des arbres à la main dans la vue Scene."),
            ("Carte/Refaire les feuilles mortes autour des arbres", "5. Carte principale", "Arbres", "Refaire les feuilles mortes", "Autour des arbres."),
            ("Carte/Sapins : passer en arbres du terrain (Play plus rapide)", "5. Carte principale", "Arbres", "Sapins → arbres du terrain", "Play plus rapide."),
            ("Carte/Sapins : remettre en objets (annuler le passage au terrain)", "5. Carte principale", "Arbres", "Sapins → objets (annuler)", ""),
            ("Carte/Sol des saisons et herbe 3D", "5. Carte principale", "Herbe et sol", "Sol des saisons et herbe 3D", ""),
            ("Carte/Sauvegarder l'herbe maintenant", "5. Carte principale", "Herbe et sol", "Sauvegarder mon herbe peinte", "Une copie de ton herbe peinte, tout de suite."),
            ("Carte/Remettre l'herbe peinte (choisir une copie)…", "5. Carte principale", "Herbe et sol", "Remettre une copie de mon herbe", "Choisir une copie de ton herbe peinte à remettre."),
            ("Carte/Oublier mes retouches d'herbe", "5. Carte principale", "Herbe et sol", "Oublier mes retouches d'herbe", "Les passes ne garderont plus ton herbe peinte."),
            ("Carte/Nature : les nouveaux assets dans la carte principale", "5. Carte principale", "Nature", "Poser la nouvelle nature", "Pierres, herbes, cactus, sapins du kit extérieur. Demande d'abord ; copie de la carte avant ; refuse si la carte ouverte a des changements pas enregistrés."),
            ("Carte/Ton terrain : garder mes emplacements", "5. Carte principale", "Ton terrain (tutoriel)", "Garder mes emplacements", "Les objets que tu as déplacés restent où tu les as mis."),
            ("Carte/Ton terrain : tout remettre à la place calculée (écrase mes déplacements)", "5. Carte principale", "Ton terrain (tutoriel)", "Tout remettre à la place calculée", "Écrase tes déplacements."),
            ("Carte/Dessiner la carte de l'agence (carte ouverte)", "5. Carte principale", "Agence des Fox", "Dessiner la carte de l'agence", "La carte des terrains affichée à l'agence."),
            ("Carte/Photographier les terrains à vendre (carte ouverte)", "5. Carte principale", "Agence des Fox", "Photographier les terrains à vendre", "Les photos de la carte de l'agence."),
            // (2026-11-17) Était rangé dans « Voir » sous « Centrer la vue » : il MODIFIE la scène (déplace un pivot).
            ("Carte/Gizmo au centre (sélection, sinon la casse auto)", "5. Carte principale", "Retouches de la scène", "Pivot au centre de l'objet (modifie la scène)", "Déplace le pivot de l'objet sélectionné (sinon de la casse auto) au centre de ce qu'il dessine, posé au sol ; ses enfants sont recalés pour ne pas bouger à l'écran. Modifie la scène : Ctrl+Z, puis Ctrl+S pour garder."),
            ("Construire le tutoriel", "6. Construire les autres scènes", "", "Refaire la carte du tutoriel", "Recopie la carte principale (enregistrée) dans le tutoriel et y repose la ferme de Stanley ; tes réglages sous « Tutoriel » sont gardés."),
            ("Construire le bac à sable", "6. Construire les autres scènes", "", "Bac à sable", "La scène des chevaux et des essais."),
            ("Construire le niveau 1", "6. Construire les autres scènes", "", "Niveau 1", ""),
            ("Construire la scène de test", "6. Construire les autres scènes", "", "Scène de test", ""),
            ("Construire la vitrine de l'extérieur", "6. Construire les autres scènes", "", "Vitrine de l'extérieur", "Pierres, herbes, arbres côte à côte."),
            ("Construire la vitrine des maisons", "6. Construire les autres scènes", "", "Vitrine des maisons", ""),
            ("Construire la vitrine des personnages", "6. Construire les autres scènes", "", "Vitrine des personnages", "Tous les personnages créés (fiches de Assets/Ranch/CreatorPersonnages) côte à côte, habillés, leur nom au-dessus ; caméra libre. Play pour leur morphologie."),
            ("Construire la porte (prefab)", "7. Créer des objets (prefabs)", "Objets", "Porte", "Une porte que les PNJ et le joueur ouvrent."),
            ("Créer le prefab de la chaise à bascule", "7. Créer des objets (prefabs)", "Objets", "Chaise à bascule", ""),
            ("Créer le prefab de la cigarette", "7. Créer des objets (prefabs)", "Objets", "Cigarette", ""),
            ("Téléphone : écrire le message du 2e pâturage", "3. PNJ", "Dialogues", "Écrire le message du 2e pâturage (téléphone)", "Ouvre l'éditeur de dialogues sur le message de Stanley quand John a son 2e pâturage (« tu peux aller recruter ») : chaque réplique est une bulle."),
            ("Téléphone : écrire le message du recrutement", "3. PNJ", "Dialogues", "Écrire le message du recrutement (téléphone)", "Ouvre l'éditeur de dialogues sur le message de Stanley au 2e poulailler acheté (il peut embaucher) : chaque réplique est une bulle."),
            ("Téléphone : écrire le message de Stanley", "3. PNJ", "Dialogues", "Écrire le message de Stanley (téléphone)", "Ouvre l'éditeur de dialogues sur le message que Stanley envoie le lendemain matin : chaque réplique est une bulle."),
            ("PNJ/Habiller les clans (tenues de Clans.fbx)", "3. PNJ", "Apparence des personnages", "Habiller les clans (tenues de Clans.fbx)", "Tes 12 tenues de clan (Clans.fbx) deviennent des prefabs ; chaque personnage des Hill, des Fox et des Reed reçoit une tenue de son clan (jamais changée si elle est déjà choisie ; à changer dans sa fiche, « Tenue de clan »)."),
            ("PNJ/Poser l'éleveur de chevaux ici (objet sélectionné ou centre de la vue, carte principale)", "3. PNJ", "Commerçants", "Poser l'éleveur de chevaux ici",
                "Pose l'éleveur de chevaux sur l'objet sélectionné (sinon au centre de la vue Scene) de la carte principale : il vend l'écurie et les chevaux. Copie de la scène avant ; déjà posé : il est sélectionné."),
            ("PNJ/Poser l'éleveur et les acheteurs autour de la carrière publique (carte principale)", "3. PNJ", "Commerçants", "Éleveur et acheteurs autour de la carrière",
                "Pose (ou déplace) l'éleveur de chevaux et les deux acheteurs le long du grand côté de la carrière publique tourné vers ta vue Scene, à 3 m de sa clôture, tournés vers elle. Copie de la scène avant."),
            ("PNJ/Poser une carrière publique ici (objet sélectionné ou centre de la vue, carte principale)", "3. PNJ", "Commerçants", "Poser une carrière publique ici",
                "Pose une carrière (sable, obstacles) que tout le monde peut utiliser pour dresser ses chevaux, sur l'objet sélectionné de la carte principale. Copie de la scène avant ; à tourner et déplacer à la main."),
            ("PNJ/Poser l'acheteur de chevaux de compétition ici (objet sélectionné ou centre de la vue, carte principale)", "3. PNJ", "Commerçants", "Poser l'acheteur de chevaux de compétition ici",
                "Pose l'acheteur des chevaux de compétition (saut, arrêt glissé, sprint) sur l'objet sélectionné de la carte principale. Copie de la scène avant ; déjà posé : il est sélectionné."),
            ("PNJ/Poser l'acheteur de chevaux de particulier ici (objet sélectionné ou centre de la vue, carte principale)", "3. PNJ", "Commerçants", "Poser l'acheteur de chevaux de particulier ici",
                "Pose l'acheteur des chevaux de particulier (désensibilisation, corde, troupeau) sur l'objet sélectionné de la carte principale. Copie de la scène avant ; déjà posé : il est sélectionné."),
            ("Téléphone : préparer (prefab + message de Stanley)", "7. Créer des objets (prefabs)", "Objets", "Téléphone (et le message de Stanley)", "Crée le prefab du téléphone et le texte du message de Stanley (un dialogue à réécrire dans Ranch > Dialogues ; jamais écrasés), et les relie dans les réglages. Aucune scène touchée."),
            ("Ferme/Mettre une grange compacte dans mon PC (Play)", "1. Tester en jeu", "La ferme", "Mettre une grange compacte dans mon PC", "Lance le Play si besoin, puis ajoute une grange compacte au stock du PC de ton terrain, comme si tu l'avais achetée chez Reed : au PC, onglet Stock, Bâtiments, tu la poses. Sauvée à [F5]."),
            ("Ferme/Créer la grange compacte (vendue chez Reed)", "7. Créer des objets (prefabs)", "Objets", "Grange compacte (vendue chez Reed)", "Le bac de foin et la place de la brouette, sans murs ni toit (environ 2 × 5 m) : elle rentre à côté d'un pâturage. Créée une fois, jamais écrasée ; mise dans ReglagesRanch > Modele Grange (c'est elle que Reed vend). L'ancienne grange n'est pas touchée."),
            ("Ferme/Créer le prefab de l'armoire à vêtements", "7. Créer des objets (prefabs)", "Objets", "Armoire à vêtements", "La garde-robe du joueur."),
            ("Commerces/Créer le prefab de l'enclos de vente", "7. Créer des objets (prefabs)", "Objets", "Enclos de vente", ""),
            ("Créer les prefabs des poules et poulaillers", "7. Créer des objets (prefabs)", "Animaux", "Poules et poulaillers", ""),
            ("Véhicules/Créer le prefab du pick-up 4x4", "7. Créer des objets (prefabs)", "Véhicules", "Pick-up 4x4", "Le pick-up qu'on conduit (et que les PNJ conduisent)."),
            ("Véhicules/Réparer le pick-up 4x4 (roues, texture)", "7. Créer des objets (prefabs)", "Véhicules", "Réparer le pick-up 4x4", "Recale ses roues et sa texture après un import."),
            ("Outils/Joueur : importer le modèle animé (Modular Man)", "8. Importer des assets", "", "Modèle animé du joueur", ""),
            ("Outils/Refaire les prefabs de l'extérieur (manquants)", "8. Importer des assets", "", "Prefabs de l'extérieur manquants", "Pierres, herbes, cactus, sapins."),
            ("Outils/Refaire les prefabs des maisons et du mobilier (manquants)", "8. Importer des assets", "", "Prefabs des maisons et du mobilier manquants", ""),
            ("Outils/Sons du cheval : réimporter en mono", "8. Importer des assets", "", "Sons du cheval en mono", ""),
            ("Interface/Réimporter le kit de la cabine", "8. Importer des assets", "", "Kit d'interface de la cabine", "Les images de la cabine d'essayage."),
            ("Outils/Photographier les races de chevaux", "8. Importer des assets", "", "Photos des races de chevaux", ""),
            ("Régénérer la musique du générique", "8. Importer des assets", "", "Musique du générique", ""),
            ("Outils/Vérifier le projet (prefabs, scènes, enums)", "9. Vérifier et réglages de travail", "Vérifier", "Vérifier tout le projet", "Prefabs, scènes, enums : le rapport dit ce qui ne va pas."),
            ("Outils/Vérifier la scène ouverte", "9. Vérifier et réglages de travail", "Vérifier", "Vérifier la scène ouverte", ""),
            ("Outils/Accepter les enums actuels (après un changement voulu)", "9. Vérifier et réglages de travail", "Vérifier", "Accepter les enums actuels", "Après un changement voulu d'une liste du jeu."),
            ("Outils/Contrôler les pièces du cheval", "9. Vérifier et réglages de travail", "Vérifier", "Contrôler les pièces du cheval", "Maillages animés et lisibles."),
            ("Outils/Play rapide (sans rechargement des scripts)", "9. Vérifier et réglages de travail", "Réglages de travail", "Play rapide", "Coché : le Play démarre plus vite (sans recharger les scripts)."),
            ("Effacer les sauvegardes", "9. Vérifier et réglages de travail", "Réglages de travail", "Effacer les sauvegardes", "Repartir d'une partie neuve."),
            ("Simulateur d'économie", "9. Vérifier et réglages de travail", "Réglages de travail", "Simulateur d'économie (fenêtre)", "Les prix et les gains sur la durée."),
            ("Migrations/Pâturages : supprimer le 18 × 14 m et mettre les nouveaux prix", "10. Migrations (à lancer une fois)", "Pâturages", "Supprimer le 18 × 14 m + nouveaux prix", "À lancer une fois : le pâturage 18 × 14 m disparaît, les niveaux d'au-dessus descendent d'un cran, prix 300 / 1 200 / 2 000 / 2 600 $. Copies dans Sauvegardes/Paturage-18x14."),
            ("Migrations/Occlusion : marquer et calculer (scène ouverte)", "10. Migrations (à lancer une fois)", "Performances", "Occlusion : marquer et calculer",
             "Sur la carte ouverte (principale, puis debug) : les objets fixes sont marqués, puis Unity calcule ce qui cache quoi (plusieurs minutes, en arrière-plan). Ce qui est caché derrière un bâtiment ou une colline n'est plus dessiné. Rien ne change à l'image. Copie de la scène avant ; bilan dans Logs/Tests/occlusion.txt."),
            ("Migrations/Occlusion : retirer le calcul (scène ouverte)", "10. Migrations (à lancer une fois)", "Performances", "Occlusion : retirer le calcul",
             "Efface le calcul de l'occlusion de la carte ouverte (tout redevient dessiné, comme avant)."),
            ("Migrations/Routes : ajouter les collisions", "10. Migrations (à lancer une fois)", "Routes et voitures", "Routes : ajouter les collisions", ""),
            ("Migrations/Voitures de décor : 1. les retirer de la scène ouverte", "10. Migrations (à lancer une fois)", "Routes et voitures", "Voitures de décor : 1. retirer de la scène ouverte", ""),
            ("Migrations/Voitures de décor : 2. supprimer leurs prefabs du projet", "10. Migrations (à lancer une fois)", "Routes et voitures", "Voitures de décor : 2. supprimer leurs prefabs", ""),
            ("Migrations/Agence des Fox : intérieur et bureau du patron (carte ouverte)", "10. Migrations (à lancer une fois)", "Agence des Fox", "Intérieur et bureau du patron", ""),
            ("Migrations/Agence des Fox : porte du bureau du patron", "10. Migrations (à lancer une fois)", "Agence des Fox", "Porte du bureau du patron", ""),
            ("Migrations/Agence des Fox : retirer l'accès par la porte (carte ouverte)", "10. Migrations (à lancer une fois)", "Agence des Fox", "Retirer l'accès par la porte", ""),
            ("Migrations/Agence des Fox : terrains à vendre (carte ouverte)", "10. Migrations (à lancer une fois)", "Agence des Fox", "Terrains à vendre", ""),
            ("Migrations/Territoires des clans (carte ouverte)", "10. Migrations (à lancer une fois)", "Clans et lieux", "Territoires des clans", ""),
            ("Migrations/Retracer les territoires des Hill (carte ouverte)", "10. Migrations (à lancer une fois)", "Clans et lieux", "Retracer les territoires des Hill", ""),
            ("Migrations/Retracer les territoires des Reed (carte ouverte)", "10. Migrations (à lancer une fois)", "Clans et lieux", "Retracer les territoires des Reed", ""),
            ("Migrations/Retracer les territoires des Fox (carte ouverte)", "10. Migrations (à lancer une fois)", "Clans et lieux", "Retracer les territoires des Fox", ""),
            ("Migrations/Retracer le désert des Reed (carte ouverte)", "10. Migrations (à lancer une fois)", "Clans et lieux", "Retracer le désert des Reed", ""),
            ("Migrations/Reed : garder seulement le désert (carte ouverte)", "10. Migrations (à lancer une fois)", "Clans et lieux", "Reed : garder seulement le désert", ""),
            ("Migrations/Repères des lieux (carte ouverte)", "10. Migrations (à lancer une fois)", "Clans et lieux", "Repères des lieux", ""),
            ("Migrations/Déplacer le ranch des Reed au centre de la vue Scene", "10. Migrations (à lancer une fois)", "Clans et lieux", "Déplacer le ranch des Reed (centre de la vue)", ""),
            ("Migrations/Déplacer la casse auto au centre de la vue Scene", "10. Migrations (à lancer une fois)", "Clans et lieux", "Déplacer la casse auto (centre de la vue)", ""),
            ("Migrations/Retirer les commerces à vendre des cartes", "10. Migrations (à lancer une fois)", "Clans et lieux", "Retirer les commerces à vendre des cartes", "Enlève les deux locaux à vendre (BAKERY, BARBER : pancarte, agent des Fox, caisse, PC) de la carte principale, de la carte de debug et de la copie de la boucle. Les bâtiments restent. Copie des trois scènes avant ; à lancer une fois."),
            ("Migrations/Parc de vente des bêtes au sud de la ville (carte ouverte)", "10. Migrations (à lancer une fois)", "Clans et lieux", "Parc de vente des bêtes (sud de la ville)", "Sur la carte principale ouverte : le boucher et l'abattoir quittent la rue pour le pré au sud de la ville : entrée par une route du pack (le carrefour en face devient un carrefour à quatre branches), cour au goudron, béton et peinture du pack, places, aires de chargement, la boucherie et l'abattoir (bureau + hangar), leurs enclos, clôture. Remplace le parc précédent ; refait toutes les routes du pack et le réseau routier des PNJ. Copie de la scène et du terrain d'abord. Puis Ctrl+S."),
            ("Migrations/Parc de vente : réparer la route (la diagonale retirée)", "10. Migrations (à lancer une fois)", "Clans et lieux", "Parc de vente : réparer la route", "Sur la carte principale ouverte : retire la route en diagonale qui traversait le parc (un vieux bout de 2nd Avenue revenu en refaisant les routes), refait les routes du pack et le réseau des PNJ, et rend l'herbe qu'elle avait effacée. Copie de la scène et du terrain d'abord. Puis Ctrl+S."),
            ("Migrations/Transformer la remorque à bétail en van", "10. Migrations (à lancer une fois)", "Véhicules", "Remorque à bétail → van", "Le prefab « Remorque » devient le van à bêtes : porte arrière en rampe, parois, toit, 2 places côte à côte (copie d'avant dans Sauvegardes/). « TOUT LANCER : la vente des bêtes » le fait tout seul la 1re fois."),
            ("Migrations/Déplacer le bureau du shérif (carte ouverte)", "10. Migrations (à lancer une fois)", "Clans et lieux", "Déplacer le bureau du shérif", ""),
            ("Migrations/Cheval : pelage non brossé (rendu et LOD)", "10. Migrations (à lancer une fois)", "Chevaux", "Pelage non brossé (rendu et LOD)", ""),
            ("Migrations/Chevaux : trois morphologies à essayer (bac à sable)", "10. Migrations (à lancer une fois)", "Chevaux", "Trois morphologies à essayer", ""),
            ("PNJ/Circulation : voir le réseau routier", "2. Voir un problème", "Circulation", "Voir le réseau routier", "La fenêtre du réseau de routes que suivent les voitures des PNJ."),
            ("Circulation : fenêtre de l'essai et du réseau routier", "2. Voir un problème", "Circulation", "Fenêtre de l'essai et du réseau routier", "L'essai de circulation en cours et le réseau routier, dans une fenêtre."),
            ("Outils/Ranger les migrations jouées", "10. Migrations (à lancer une fois)", "Ranger", "Ranger les migrations déjà jouées", "Les déplace dans Sauvegardes/Migrations-rangees (récupérables)."),
        };

        static List<Outil> outils;
        static Dictionary<string, string> aides;
        string recherche = "";
        Vector2 defil;
        readonly HashSet<string> ouvertes = new HashSet<string> { "1. Tester en jeu", "2. Voir un problème" };
        const string CleRecents = "Ranch.Outils.Recents";
        static GUIStyle styleAide, styleTitre;

        void OnEnable() => outils = null;
        void OnFocus() { if (outils == null) Charger(); }

        static void Charger()
        {
            aides = LireAides();
            var parChemin = new Dictionary<string, Outil>();
            var validations = new Dictionary<string, MethodInfo>();
            foreach (var m in TypeCache.GetMethodsWithAttribute<OutilRanchAttribute>())
                foreach (var a in m.GetCustomAttributes<OutilRanchAttribute>())
                {
                    if (string.IsNullOrEmpty(a.Chemin)) continue;
                    if (a.Validation) { validations[a.Chemin] = m; continue; }
                    var o = new Outil { chemin = a.Chemin, methode = m, ordre = a.priority };
                    Ranger(o);
                    if (!string.IsNullOrEmpty(a.Coche))
                    {
                        const BindingFlags Tout = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
                        o.cocheChamp = m.DeclaringType.GetField(a.Coche, Tout);
                        o.cochePropriete = o.cocheChamp == null ? m.DeclaringType.GetProperty(a.Coche, Tout) : null;
                    }
                    o.aide = aides.TryGetValue(a.Chemin, out var t) ? t : aides.TryGetValue("méthode:" + m.Name, out t) ? t : "";
                    parChemin[a.Chemin] = o;
                }
            foreach (var kv in validations) if (parChemin.TryGetValue(kv.Key, out var o)) o.validation = kv.Value;
            outils = parChemin.Values.OrderBy(o => o.ordre).ThenBy(o => o.groupe).ThenBy(o => o.nom).ToList();
        }

        // La place de l'outil : son entrée du rangement ; sinon « À ranger », sous son ancien chemin.
        static void Ranger(Outil o)
        {
            string court = o.chemin.StartsWith("Ranch/") ? o.chemin.Substring(6) : o.chemin;
            for (int i = 0; i < Rangement.Length; i++)
            {
                var r = Rangement[i];
                if (r.chemin != court) continue;
                o.categorie = r.categorie;
                o.groupe = r.groupe;
                o.nom = r.nom;
                o.aideRangement = r.aide;
                o.ordre = i;
                return;
            }
            o.categorie = "À ranger (nouveaux outils)";
            o.groupe = "";
            o.nom = court.Replace("/", " › ");
            o.ordre = 10000;
        }

        // Les explications : dans tous les scripts de l'éditeur, les lignes de commentaire juste au-dessus d'un [OutilRanch("…")] (par
        // son chemin écrit en toutes lettres, sinon par le nom de la méthode qui suit).
        static Dictionary<string, string> LireAides()
        {
            var resultat = new Dictionary<string, string>();
            var chemin = new Regex("OutilRanch\\(\\s*\"([^\"]+)\"");
            var signature = new Regex("static\\s+[\\w<>\\[\\],\\s]+?\\s(\\w+)\\s*\\(");
            foreach (var fichier in Directory.GetFiles("Assets", "*.cs", SearchOption.AllDirectories))
            {
                if (!fichier.Replace('\\', '/').Contains("/Editor/")) continue;
                string[] lignes;
                try { lignes = File.ReadAllLines(fichier); } catch { continue; }
                // le commentaire en tête du fichier (au-dessus de sa première classe) : l'explication des outils qui n'ont pas la leur
                string tete = null;
                for (int i = 0; i < lignes.Length && tete == null; i++)
                {
                    if (!Regex.IsMatch(lignes[i], "\\b(class|struct)\\s+\\w+")) continue;
                    var t = Commentaire(lignes, i);
                    tete = t.Length > 0 ? t : "";
                }
                for (int i = 0; i < lignes.Length; i++)
                {
                    if (!lignes[i].Contains("OutilRanch(") || lignes[i].TrimStart().StartsWith("//")) continue;
                    string aide = Commentaire(lignes, i);
                    if (aide.Length == 0) aide = tete ?? "";
                    if (aide.Length == 0) continue;
                    var m = chemin.Match(lignes[i]);
                    if (m.Success && !resultat.ContainsKey(m.Groups[1].Value)) resultat[m.Groups[1].Value] = aide;
                    for (int j = i + 1; j < Mathf.Min(lignes.Length, i + 6); j++)
                    {
                        var s = signature.Match(lignes[j]);
                        if (s.Success) { resultat["méthode:" + s.Groups[1].Value] = aide; break; }
                    }
                }
            }
            return resultat;
        }

        // Les lignes de commentaire juste au-dessus de la ligne « i » (en sautant les attributs), mises bout à bout.
        static string Commentaire(string[] lignes, int i)
        {
            int k = i - 1;
            while (k >= 0 && lignes[k].TrimStart().StartsWith("[")) k--;
            var texte = new List<string>();
            while (k >= 0 && lignes[k].TrimStart().StartsWith("//")) { texte.Insert(0, lignes[k].TrimStart().Substring(2).Trim()); k--; }
            return string.Join(" ", texte);
        }

        // LE MÉNAGE (2026-11-27, Benjamin : « fais le ménage, il y a tellement de trucs que je ne me retrouve plus ; fais une section
        // Récent où tu ajoutes le bouton le plus récent, pour que je le voie ») : un onglet « Récent » en premier, et des onglets découpés
        // par sujet (« # Sujet » : un titre). Rien n'est supprimé : tout reste dans « Tout le reste ».
        static readonly string[] Onglets = { "Récent", "Tester", "Voir", "Préparer", "Tout le reste" };
        const int OngletToutLeReste = 4;
        static int onglet;
        Vector2 defilOnglet;

        // LES NOUVEAUTÉS : le bouton le plus récent EN HAUT (date, chemin de l'outil, ce qui est nouveau). Règle pour Claude : chaque nouvel
        // outil, ou un outil qui a changé, s'ajoute ici en première ligne ; au-delà de 8 lignes, les plus vieilles s'enlèvent.
        static readonly (string date, string chemin, string quoi)[] Nouveautes =
        {
            ("21/12", "Ranch/Essais/Livrer à l'abattoir", "LE PROBLÈME DU SUPERMARCHÉ : bouton « LA PREMIÈRE FOIS AU SUPERMARCHÉ ». Les Hill lui imposent 4 bêtes ; tu lui livres les 6 qui manquent, payées, et ensuite il négocie. Son texte se change dans Ranch > Dialogues, Systèmes."),
            ("21/12", "Ranch/Essais/Livrer à l'abattoir", "LE SUPERMARCHÉ : bouton « LE SUPERMARCHÉ ME FAIT UNE COMMANDE ». 10 bêtes au moins, 3 jours, on livre à l'abattoir et le camion lui apporte ses palettes. Chez tous, on peut maintenant promettre des bêtes qu'on n'a pas."),
            ("21/12", "Ranch/Essais/Livrer à l'abattoir", "C'EST FERMÉ : bouton « Il est 22 h : Sam ferme ». Il te le dit, et la pancarte à côté de sa porte passe à FERMÉ. La mission compte les bêtes que tu as prises (dans la remorque), puis celles déjà à l'abattoir."),
            ("21/12", "Ranch/Essais/Livrer à l'abattoir", "SAM COMMANDE DES VACHES ET DES TAUREAUX, chacun son poids, selon ton troupeau : bouton « SAM ME FAIT UNE COMMANDE », puis un bouton par sorte de commande pour toutes les voir."),
            ("21/12", "Ranch/Essais/Livrer à l'abattoir", "LES LIVREURS PASSENT À CÔTÉ DE TOI : bouton « LE CAMION, ET JE SUIS GARÉ SUR SA ROUTE ». Ils freinent à temps, contournent (en reculant s'il le faut), et ne viennent te parler que s'il n'y a vraiment aucun passage."),
            ("21/12", "Ranch/Essais/Livrer à l'abattoir", "LES HILL SE GARENT quand le quai est pris : sur le bas-côté, hors de la route, le temps que tu finisses (bouton « JE LIVRE, ET LES HILL ARRIVENT »). Le poids en rouge ne s'affiche plus sur leurs bêtes."),
            ("21/12", "Ranch/Essais/Livrer à l'abattoir", "Nouveau bouton « JE LIVRE, ET LES HILL ARRIVENT » : ta remorque est pleine dans l'allée, ils arrivent en même temps. En jeu, « LES HILL ARRIVENT MAINTENANT » les fait venir quand tu veux, sans te déplacer."),
            ("21/12", "Ranch/Essais/Livrer à l'abattoir", "ON NE BLOQUE PLUS LES GENS SANS RIEN : bouton « LES HILL LIVRENT, ET JE BLOQUE LE QUAI ». Ils s'arrêtent derrière toi, un homme descend te dire de bouger, insiste, puis se bat. Pareil pour le camion de l'abattoir et les voitures de la ville. Et le Hill fait descendre la rampe : les bêtes sortent en vrai."),
            ("21/12", "Ranch/Essais/Livrer à l'abattoir", "LES HILL LIVRENT à une heure au hasard entre 10 h et 17 h, un jour sur deux, toujours en vrai : plus rien la nuit. La fenêtre écrit leur prochaine heure ; bouton « Avancer jusqu'à la livraison des Hill ». Réglages : la vitrine de Sam > Heures Hill, Jours Entre Livraisons Hill."),
            ("21/12", "Ranch/Essais/Mettre les bêtes dans la remorque", "Au lasso, la bête NE SE LAISSE PAS FAIRE : elle se dresse à la prise, puis secoue la tête, se jette en arrière, balance la croupe, rue, bondit (gestes deux fois plus grands, un par seconde), et file de côté même corde tendue ; queue qui fouette, oreilles couchées. Chaque clic la calme. Réglage : Réglages du ranch > Ampleur Lutte (0 à 1,3) et Vitesse Lutte."),
            ("21/12", "Ranch/Essais/Livrer à l'abattoir", "LE CAMION SAIT RECULER : coincé devant un mur, il recule, tourne et reprend sa route vers l'abattoir. MAUVAISE BÊTE : au lasso, son poids en rouge « 437 / 500 kg » (vert si elle convient), puis une croix rouge au-dessus d'elle tant que tu l'emmènes. Les clients de Sam arrivent de l'autre côté, plus dans le demi-tour du camion."),
            ("21/12", "Ranch/Essais/Livrer à l'abattoir", "1 caisse = 4 barquettes : Sam ouvre la caisse sur sa table, sort les barquettes à la main et les met en rayon sur un plateau. Boutons de fidélité : les Hill devant tant qu'il ne t'est pas fidèle."),
            ("21/12", "Ranch/Essais/Livrer à l'abattoir", "Nouveau bouton « DIRECTEMENT CHEZ SAM » : le camion est déjà garé devant chez lui, chargé, ils déchargent tout de suite. Pendant le jeu, il ajoute une livraison sans repartir de zéro."),
            ("21/12", "Ranch/Essais/Livrer à l'abattoir", "SAM A SON TRANSPALETTE : les livreurs posent la palette devant sa porte et repartent tout de suite ; il la rentre, prend ses caisses dessus, et sort la palette vide (reprise à la livraison d'après). Trajets plus courts : le camion fait demi-tour juste après chez Sam, l'employé de la barrière est du bon côté. Un détour s'écrit dans le journal."),
            ("21/12", "Ranch/Essais/Livrer à l'abattoir", "Choisis COMBIEN DE CAISSES arrivent (0 à 12). Une ou deux : portées à deux mains. À partir de 3 : le TRANSPALETTE, monté dans le camion par un plateau ; Sam le prend, rentre la palette, range, et le rend. Tous les PNJ marchent plus vite. Réglages : « Grand abattoir » > Caisses Transpalette ; le PNJ > Corps Pnj > Vitesse Marche."),
            ("21/12", "Ranch/Essais/Livrer à l'abattoir", "LE GRAND ABATTOIR : on négocie avec Sam, on livre les bêtes là-bas. Son employé les fait entrer, ses deux livreurs chargent les caisses dans leur camion et traversent la ville jusque chez Sam ; Sam les range dans sa réserve, puis remplit sa vitrine. C'est toujours Sam qui te paye. Les Hill livrent au même endroit (caisses rouges). Réglages : l'objet « Grand abattoir » > Betes Par Caisse, Vitesse Camion, Secondes Decoupe."),
            ("20/12", "Ranch/Essais/TOUT LANCER : la croissance des bêtes", "LES VRAIES BÊTES DE BLENDER remplacent les cubes dans tout le jeu ; elles marchent au rythme de leurs pattes et tournent la tête avant le corps. Ici : quatre veaux naissent dans un pâturage et grandissent en une minute (vache rousse, vache noire, taureau, et une vache négligée qui prend du retard). Dans la fenêtre : « Suivre » une bête, « Revoir depuis la naissance », arrêter le temps. Derrière toi, les âges côte à côte."),
            ("20/12", "Ranch/Essais/Mettre les bêtes dans la remorque", "On ENTEND la corde du lasso : un tirage quand la bête donne un coup, un plus court à chaque clic, rien quand la corde pend. Réglage : le prefab Lasso > Le son de la corde > Volume Corde."),
            ("20/12", "Ranch/Essais/Mettre les bêtes dans la remorque", "À CHEVAL : John agite la main droite pour pousser les bêtes choisies, et tire la corde à deux mains. Réglages : le joueur > Corps Joueur > Ampleur En Selle ; le lasso > Ressenti Traction."),
            ("20/12", "Ranch/Essais/Mettre les bêtes dans la remorque", "À CHEVAL : on voit le corps de John assis en selle (baisse les yeux). Réglages : le joueur > Corps Joueur > En selle. Journal : Logs/Tests/cavalier.txt."),
            ("20/12", "Ranch/Essais/Mettre les bêtes dans la remorque", "À pied, en poussant les bêtes choisies, John lève les mains et les agite. Réglages : le joueur > Corps Joueur > Mains Levees, Battements Mains, Ampleur Mains."),
            ("20/12", "Ranch/Essais/Mettre les bêtes dans la remorque", "Le lasso TIRE : la main gauche empoigne la corde, la bête arrache les mains vers elle, une onde court sur la corde. La colonne des actions s'ouvre quand la bête est calmée. Réglage : le lasso > Ressenti Traction."),
            ("20/12", "Ranch/Essais/Mettre les bêtes dans la remorque", "Au lasso, à pied ou à cheval, la bête se débat DÈS LA PRISE : l'écran secoue, la corde tire ; on ne peut la choisir qu'une fois maîtrisée. 3 clics gauches la calment ; sans clic pendant 6 s, elle se libère. Réglages : ReglagesRanch > Clics Pour Calmer, Secondes Avant Fuite, Vitesse Resistance, Secousse Lutte, Regard Lutte, Entre Ecarts."),
            ("20/12", "Ranch/Essais/Mettre les bêtes dans la remorque", "À PIED, la corde te retient à 7,5 m de la bête : elle freine, se tend et ne cède plus. À CHEVAL aussi, avec une corde plus longue (16 m au plus). Réglages : ReglagesRanch > Longueur Corde A Pied, Souplesse Corde, Reste Corde En Selle."),
            ("20/12", "Ranch/Essais/Mettre les bêtes dans la remorque", "Sans le lasso, [E] ne propose plus rien sur une vache ou un taureau. Au bout du lasso, [E] : choisir, reproduire, lâcher."),
            ("19/12", "Ranch/Essais/Mettre les bêtes dans la remorque", "Nouvelle fenêtre, deux boutons : « À PIED » ou « À CHEVAL ». Le Play démarre (ou repart à zéro) : toi dans le pâturage, le lasso en main, le pick-up et la remorque de 4 places ouverte juste devant le portail."),
            ("19/12", "Ranch/Essais/Mettre les bêtes dans la remorque", "À PIED, on pousse la bête : au lasso, « Choisir cette bête », puis marche derrière elle. Bien derrière, elle va vers la barrière puis la rampe ; de côté, elle part de travers : replace-toi. À 2,5 m de la rampe, elle monte. Réglage : ReglagesRanch > Conduire à cheval > Aide A Pied. Pas choisie, elle ne monte jamais. Les deux boutons d'essai garent la remorque au même endroit. Elle ne reste plus coincée derrière toi dans les coins. Réglage : ReglagesRanch > Conduire à cheval > Distance Montee A Pied."),
            ("19/12", "Ranch/Essais/Mettre les bêtes dans la remorque", "À PIED avec une bête à la corde : tu cours à son allure (3 m/s au lieu de 6), et elle te suit en douceur, sans à-coups. Réglage : ReglagesRanch > Conduire à cheval > Allure Avec Bete."),
            ("19/12", "Ranch/Essais/Mettre les bêtes dans la remorque", "La corde s'enlève toujours : regarde la bête et [E], même à quelques mètres, à pied ou en selle. Le cheval s'arrête devant la rampe."),
            ("19/12", "Ranch/Essais/Mettre les bêtes dans la remorque", "Une bête choisie garde la corde du lasso au cou (plus de ruban rouge). Le bouton rouge de la remorque ne sert plus qu'à faire descendre les bêtes."),
            ("19/12", "Ranch/Essais/Mettre les bêtes dans la remorque", "À CHEVAL : remorque pleine, on ne peut plus choisir une bête de plus (« remorque pleine », grisé). Feedback : poussière sous leurs sabots, un « clonk » de plus en plus aigu à chaque place remplie, et un final quand la remorque est pleine. Réglages : ReglagesRanch > Conduire à cheval > poussiereTroupeau, volumePlacePrise."),
            ("19/12", "Ranch/Essais/Mettre les bêtes dans la remorque", "À CHEVAL : les bêtes que tu n'as pas choisies restent dans le pâturage (elles font un pas de côté pour te laisser passer) ; celles qui étaient dehors rentrent seules par la barrière ouverte. Plus d'attroupement aux bacs : une bête n'y va que s'il y a une place."),
            ("19/12", "Ranch/Essais/Mettre les bêtes dans la remorque", "Toutes les bêtes : elles s'éparpillent au lieu de se mettre au même endroit, se contournent en marchant, et attendent à l'écart quand le bac est complet. Réglages : ReglagesRanch > Bœuf, comportement > espaceBetes, confortBetes, virageBetes. Journal : Logs/Tests/deplacements.txt."),
            ("19/12", "Ranch/Essais/Mettre les bêtes dans la remorque", "À CHEVAL : dehors, c'est toi qui conduis les bêtes ; chacune ne monte seule qu'à 2,5 m de la rampe (avant : toutes, dès qu'une était à 6 m). Réglages : ReglagesRanch > Conduire à cheval > rayonMontee, aideRampe."),
            ("19/12", "Ranch/Essais/Mettre les bêtes dans la remorque", "Les remorques : la porte ne se ferme plus jamais toute seule (ni après le chargement, ni en roulant) ; accrocher et décrocher seulement en regardant l'attache (la barre à l'avant)."),
            ("18/12", "Ranch/Essais/Négocier avec la boucherie, en direct", "« LASSO : le lasso en main, 3 bêtes libres devant moi » : tout passe par le lasso. Une bête attrapée te suit avec sa corde jusqu'à ta main, une seule à la fois (le lasso ne se relance pas tant qu'elle te suit) ; clic droit ou [E] sur elle la lâche."),
            ("18/12", "Ranch/Essais/Négocier avec la boucherie, en direct", "« SUIVRE : 3 bêtes me suivent, devant les granges » : les bêtes marchent maintenant sur TA TRACE, en file, et reculent si tu reviens sur elles (journal Logs/Tests/suivre.txt)."),
            ("18/12", "Ranch/Essais/Négocier avec la boucherie, en direct", "Bête volée : « Les Hill volent 2 bêtes (1 marquée, 1 non) » : la marquée attend dans l'enclos de Sam ([E] « Reprendre ») ; Sam fidèle t'écrit au téléphone. « Me mettre devant l'enclos de Sam », « Fin des jours »."),
            ("18/12", "Ranch/Essais/Négocier avec la boucherie, en direct", "Le MARQUAGE AU FER : le brasero devant le pâturage, [E] « Prendre le fer », clic gauche sur une bête pas marquée ; boutons « Le fer en main, 3 bêtes pas marquées devant moi » et « Effacer toutes les marques »."),
            ("18/12", "Ranch/Essais/Négocier avec la boucherie, en direct", "« Les Hill livrent : LES VOIR » : leur pick-up se gare dans l'allée et recule au quai, les bêtes entrent dans l'enclos ; Sam emballe derrière son comptoir puis met en rayon (la vue Scene suit le pick-up)."),
            ("18/12", "Ranch/Essais/TOUT LANCER : négocier avec la boucherie", "Marchander : tu choisis aussi le NOMBRE de bêtes et le JOUR de livraison (plus tôt, il paye plus). Sa vitrine : barquettes de marque (bleu tête de vache, rouge logo des Hill), ta part selon sa fidélité (⅙, ⅓, moitié, tout)."),
            ("18/12", "Ranch/Essais/TOUT LANCER : négocier avec la boucherie", "Nouveau : on MARCHANDE avec Sam (accepter, demander ton prix, partir : il peut te rappeler… ou te dire d'aller voir ailleurs). Sa VITRINE se vide avec ses clients : plus elle est vide, plus il paye. Livre-le : sa vitrine se remplit de TA viande (bleu), les clients viennent. La nuit, les Hill (rouge) peuvent passer avant toi."),
            ("17/12", "Ranch/Essais/TOUT LANCER : le contrat d'un client fidèle", "Nouveau : le contrat est une FEUILLE À SIGNER. Vous vous mettez d'accord (trop cher : il te dit son prix maximum), Sam signe, puis tu traces TA signature à la souris sur la ligne dorée et la feuille est tamponnée."),
            ("17/12", "Ranch/Essais/TOUT LANCER : le contrat d'un client fidèle", "Nouveau : le CONTRAT d'un client fidèle, en un bouton : tu arrives devant Sam, l'écran ouvert. Un prix, des bêtes par semaine, en 1, 2 ou 3 livraisons. Ensuite il t'écrit au téléphone. « Dormir jusqu'à demain » fait passer les jours."),
            ("17/12", "Ranch/Essais/TOUT LANCER : négocier avec la boucherie", "Nouveau : chaque commerçant a un MAXIMUM de bêtes. Propose trop : il refuse et te dit combien il peut en prendre (ça ne coûte pas d'essai)."),
            ("17/12", "Ranch/Essais/TOUT LANCER : négocier avec la boucherie", "Nouveau : le LASSO (dans ton inventaire). La bête prise : son poids et sa qualité s'affichent, et tu choisis : elle te suit (le lasso revient) ou tu la relâches. Tu peux en prendre plusieurs à la suite."),
            ("17/12", "Ranch/Essais/TOUT LANCER : négocier avec la boucherie", "Nouveau : la CAMÉRA DE RECUL. Recule avec le pick-up ou le camion : l'image de l'arrière (en miroir), les lignes à 1, 3 et 6 m, et un radar qui bipe ; à quai, le cadre passe au vert. Et le poids de chaque bête est écrit avec son nom quand tu la prends."),
            ("17/12", "Ranch/Essais/TOUT LANCER : négocier avec la boucherie", "Nouveau : la scène est agrandie. À l'est de Sam : l'ABATTOIR (6 bêtes et plus, dès 350 kg) et le SUPERMARCHÉ (10 bêtes et plus, dès 500 kg), chacun avec son enclos et son quai ; en face, deux pâturages pleins (30 bêtes) et le camion. En haut de « Négocier : en direct » : un bouton par commerçant t'amène devant chez lui."),
            ("17/12", "Ranch/Essais/TOUT LANCER : négocier avec la boucherie", "Nouveau : le CAMION à bêtes de 12 places remplace la remorque de 12. Bouton « CAMION 12 places » dans « Négocier : en direct » : il t'amène à sa portière."),
            ("17/12", "Ranch/Essais/TOUT LANCER : négocier avec la boucherie", "La conduite avec une remorque : elle penche, plonge et se balance, ses roues tournent, elle pèse (surtout pleine), et en marche arrière elle va du côté où tu tournes."),
            ("17/12", "Ranch/Essais/TOUT LANCER : négocier avec la boucherie", "Nouveau : le QUAI à droite de l'enclos de Sam. Recule la remorque contre lui (lampe verte), bouton rouge : les bêtes descendent droit dans l'enclos. Sam vient tout seul et te paye sur place. Pour y être tout de suite : « Me mettre dans l'allée du quai » dans « Négocier : en direct »."),
            ("17/12", "Ranch/Essais/TOUT LANCER : négocier avec la boucherie", "Nouveau : plusieurs bêtes peuvent te suivre ; ouvre le van : le bouton rouge à l'intérieur les fait monter ou descendre. « Faire descendre toutes les bêtes » : elles te suivent toutes, puis [E] sur l'enclos les y met d'un coup ; ou une seule, par son nom. Corrigé : une bête ne reste plus coincée au pied de la rampe."),
            ("17/12", "Ranch/Essais/TOUT LANCER : négocier avec la boucherie", "Nouveau : les remorques de 4, 8 et 12 places sont garées derrière le pick-up et son van. Recule le pick-up devant et accroche-la, ou clique sur sa taille dans la fenêtre « Négocier : en direct ». « La remplir tout de suite » met tes bêtes prêtes dedans, pour juger la route sans les mener une par une."),
            ("17/12", "Ranch/Essais/TOUT LANCER : négocier avec la boucherie", "Nouveau : Sam ne compte que les bêtes de 500 kg et plus, à chaque livraison, et il paye mieux. Une fois fidèle, il propose aussi une grosse commande (620 kg et plus, 2 000 $ et plus par bête). Pour l'essayer tout de suite : bouton « LA GROSSE COMMANDE » dans la fenêtre « Négocier : en direct ». Au départ : 8 bêtes (2 veaux, 5 prêtes pour Sam, 1 trop légère), et deux granges (foin moyen, jaune ; foin de qualité, vert)."),
            ("16/12", "Ranch/Essais/TOUT LANCER : le fumier (santé des bêtes)", "NOUVEAU : le bac à compost (fumier + foin de la grange, mélanger à la fourche, il fume, il devient noir, on l'épand : 3 fois plus d'herbe que le fumier frais) ; une seule fourchée à la fois. Le fumier s'accumule, trop de tas et la santé des bêtes baisse. CHANGÉ : la fourche au CLIC GAUCHE (elle pique là où tu regardes, soulève le tas, se vide dans la brouette) ; les brins d'herbe de la carte dans le pâturage, broutés autour des bêtes, qui repoussent là où tu as épandu (brouette poussée, [E] tenu). Dans la fenêtre en direct : « Les bêtes broutent ×5, ×15 » et « Herbe pleine », pour voir l'herbe baisser."),
            ("16/12", "Ranch/Essais/TOUT LANCER : la progression avec les bêtes", "Changé : la scène est rangée comme un tableau. Une bande par étape (l'étape 1 à gauche), un grand panneau au bord de la rue (bêtes, prix), puis trois rangées de couleur toujours dans le même ordre : Bêtes, Foin, Eau. La pancarte de chaque objet est à côté de lui et dit ce qu'il change (« 3 → 8 bêtes »). Elle a maintenant sa propre scène, construite au premier lancement."),
            ("16/12", "Ranch/Essais/TOUT LANCER : Sam me paye (liasses)", "Nouveau : juste le paiement, tout de suite, autant de fois que tu veux. Les bras sont pliés, le rectangle de dialogue s'efface pendant le geste. Réglages des bras dans la fenêtre « Négocier : en direct »."),
            ("16/12", "Ranch/Essais/TOUT LANCER : négocier avec la boucherie", "Nouveau : une bête te suit, vise l'enclos, [E] : la colonne « Mettre Noiraude dans l'enclos » s'ouvre, [E] encore : elle y va. Sam te paye en liasses de billets, de la main à la main, puis « +… $ » en vert à l'écran ; son problème ne rapporte plus d'argent. Corrigé : Sam s'arrête et t'interpelle s'il te voit en allant à l'enclos ; il reste avec toi pendant toute la négociation. Sam a un PROBLÈME (les Hill lui vendent des bêtes maigres). Amène-lui une bête d'au moins 500 kg : il vient la voir à l'enclos, puis il accepte de négocier. Une grange et une brouette pour nourrir tes bêtes ; bouton « +1 bête assez lourde » dans la fenêtre en direct. Sam est bien plus dur au début : 2 essais, « Non. Trop cher. » sans explication, 50 $ de plus au maximum ; il s'ouvre avec la fidélité. Le délai suit l'horloge du jeu : « avant demain 18:00 » ; une maison avec un lit (au nord-ouest) pour passer la nuit. Avant ça : refait avec ton vrai jeu : ton pâturage et tes vraies bêtes ([E] : la colonne d'actions), ton pick-up et le van, l'enclos de vente de la boucherie. Nouveau : une bête te suit, vise l'enclos (cerne jaune) et [E], elle y va seule ; l'objectif compte les bêtes de l'enclos (1/4) ; tout est payé d'un coup à la fin, en retournant voir Sam. La 1re fois, la scène se reconstruit (quelques secondes). Dans « La négociation, en direct » : passer directement à Client ou Fidèle."),
            ("16/12", "Ranch/Migrations/Retirer les commerces à vendre des cartes", "Nouveau : on n'achète plus de commerces. Un clic enlève les deux locaux à vendre (BAKERY, BARBER) de la carte principale, de la carte de debug et de la copie de la boucle ; les bâtiments restent. Copie des scènes avant."),
            ("16/12", "Ranch/Essais/TOUT LANCER : la boucherie (prototype économique)", "Changé : la boucherie ne s'achète plus (ni pancarte, ni agent des Fox, ni caisse à toi) ; l'habitant, le boucher et l'éleveur continuent pareil. La scène se refait toute seule au premier lancement."),
            ("11/12", "Ranch/Essais/TOUT LANCER : la boucherie (prototype économique)", "Nouveau (DEC-002 et DEC-003 du Studio) : l'habitant a faim et vient prendre de la viande sur le rayon, puis il paie ; le rayon bas, le boucher téléphone à l'éleveur, qui vient le remplir et se fait payer. Tout se voit sans menu. La fenêtre « La boucherie, en direct » s'ouvre avec : état, « Voir », vitesse ×3 / ×6."),
            ("09/12", "Ranch/Migrations/Occlusion : marquer et calculer (scène ouverte)", "2e version, plus légère (la 1re faisait 188 Mo) : relance-la sur la carte principale, Play arrêté, puis sur la carte de debug. Seuls les bâtiments cachent maintenant (plus le relief) ; la taille des données est écrite dans Logs/Tests/occlusion.txt."),
            ("09/12", "Ranch/Débogage/Mesurer les saccades (60 s en Play)", "Rien à cliquer : quand Claude le demande, la mesure se lance seule au Play suivant (« mesure 12 / 60 s » en haut à gauche). Elle mesure maintenant aussi l'éditeur de Unity, et ce que coûte une image ordinaire, pas seulement les à-coups."),
            ("09/12", "Ranch/Essais/TOUT LANCER : les missions de chevaux (carte de debug)", "Changé : au lieu d'une carrière seule, il t'achète le « Ranch de la prairie » (à côté du tien) et y pose une écurie (chevaux dans les box, foin et eau), une carrière et une grange pleine de foin : de vrais bâtiments, sauvés à [F5]. Le van est garé à la route la plus proche de ce terrain."),
            ("09/12", "Ranch/Essais/TOUT LANCER : les missions de chevaux (carte de debug)", "Nouveau : les commandes de chevaux dans l'appli Commandes (ranch du fleuve, Reed, acheteur de compétition), ouvertes par le « Permis pour les chevaux ». Ce bouton ouvre la carte de debug, te donne le permis, gare le van près de ton ranch, pose une carrière avec tes chevaux d'essai (licol mis, une longe dans tes mains) et fait arriver une offre 1★, 2★, 3★."),
            ("08/12", "Ranch/Carte/Retirer tous les arbres du désert", "Retire maintenant TOUT le côté désert (zone des Reed, sable, roche rouge, collines du désert), aussi les arbres dessinés en série (zone de jeu et forêt des collines) et leurs collisions dans toutes les scènes de ce terrain. Copie avant ; bilan dans Logs/Tests/arbres_desert.txt."),
            ("08/12", "Ranch/Carte/Arbres de la zone : dessiner en série (plus d'images par seconde)", "Nouveau : sur la carte principale ouverte, un clic : les arbres de la zone de jeu sont dessinés en série comme ceux des collines (mêmes sapins, mêmes détails, on bute toujours dedans). Pour les peindre ou les gommer : « Arbres de la zone : remettre dans le terrain », puis recommence."),
            ("08/12", "Ranch/Débogage/Comparer les réglages de rendu (50 s en Play)", "3e série : sans arbres du terrain, sans les arbres en série, sans aucun arbre, sans herbe, sans ombres. Même façon : ne bouge pas, tout est remis après."),
            ("08/12", "Ranch/Débogage/Mesurer les saccades (60 s en Play)", "Nouveau : sur la carte principale, clique (il lance le jeu), attends 8 s puis joue normalement 60 s là où ça saccade. Chaque à-coup est écrit avec sa cause dans Logs/Tests/saccades.txt. Ne change rien au jeu."),
            ("08/12", "Ranch/Carte/Forêt des collines : poser (sapins des collines en série, canopée, plus d'arbres)", "Nouveau : sur la carte principale ouverte, un clic : beaucoup plus de sapins dans les collines hors de la zone de jeu (plus serrés, plus haut sur les montagnes), dessinés en série (les vrais sapins au pied, la canopée au-delà de 150 m) au lieu d'être des arbres du terrain. Aussi posé dans le tutoriel et les autres scènes de ce terrain. Copie avant ; « Forêt des collines : remettre » défait tout."),
            ("08/12", "Ranch/Essais/TOUT LANCER : la forêt des collines", "La scène d'essai passe à la vraie forêt des collines : [1] vrais sapins, [2] la forêt des collines (avec les sapins plantés en plus), [3] sans arbres. Elle se refait toute seule au lancement."),
            ("08/12", "Ranch/Essais/TOUT LANCER : la forêt des collines", "Ton choix en [3] : faux sapins au pied des collines, canopée seulement au-delà de 150 m du bord. La canopée retouchée : lisière (la nappe reste en retrait, les sapins du bord se voient un par un, sur deux étages) et couleurs (bosquets plus clairs ou plus sombres, teintes jaunes ou bleues, sombre en bas). La scène se refait toute seule au lancement."),
            ("08/12", "Ranch/Essais/TOUT LANCER : la forêt des collines", "Nouveau : une scène à part avec un morceau de tes collines (copié, ta carte n'est pas touchée). La caméra vole au bord de la zone de jeu : [1] vrais sapins, [2] faux sapins fusionnés, [3] canopée en relief, [4] sans arbres. [C] change de point de vue, [M] chiffre chaque effet. B saison, V vent, N nuit. Choisis celui qui te plaît : c'est lui qui remplacera les sapins des collines."),
            ("08/12", "Ranch/Débogage/Comparer les réglages de rendu (50 s en Play)", "2e série : cache seulement les arbres des collines (hors de la zone de jeu, sans toucher ton terrain), essaie les ombres à 150 m en 4 ou 2 tranches et à 200 m en 3, puis les deux ensemble. Même façon : ne bouge pas, tout est remis après."),
            ("08/12", "Ranch/Débogage/Comparer les réglages de rendu (50 s en Play)", "Nouveau : sur la carte principale, [F8] fermé, clique et ne bouge plus (ou hors Play : il lance le jeu). Il essaie un à un les ombres à 250 m et 150 m, les ombres douces moyennes, sans ombres, le SSAO en demi-résolution ou coupé, sans lissage, les arbres à 400 m, sans arbres, sans herbe, la vue à 1000 m, et chiffre chacun. Tout est remis comme avant à la fin."),
            ("08/12", "Ranch/Essais/TOUT LANCER : la carte de debug (parties sauvées)", "Nouveau : la CARTE DE DEBUG, une copie de ta carte principale (faite au 1er clic). Tout y marche comme sur la vraie carte, mais [F8] ne bloque plus la sauvegarde : achète des terrains, pose des choses, [F5], et reprends ta partie de debug plus tard. Ses sauvegardes sont à part de ta vraie partie."),
            ("08/12", "Ranch/Essais/TOUT LANCER : la progression", "Le debug [F8] réorganisé : 5 onglets (Vendre, Partie, Aller, Clans, Autres essais) avec des sections qui se replient. Vendre : les 5 étapes, les PERMIS (acheter, retirer, ce qu'ils débloquent), les missions d'œufs et de bêtes. Ce bouton ouvre [F8] sur Vendre."),
            ("07/12", "Ranch/Essais/TOUT LANCER : la progression", "Nouveau : une scène à part avec TOUS les acheteurs (œufs : épicerie, boulangerie, café, Diner, supérette, pizzeria, saloon, Mint Bar, motel, fast-food, coopérative, Grand Hotel, Mme Parker et les maisons ; bêtes : boucherie, abattoir, ranch du fleuve, Reed ; le bureau du comté). [F8] > Progression : 5 boutons, un par palier ; « Remplir mes paniers d'œufs », « Me donner les bêtes des commandes »."),
            ("07/12", "Ranch/Essais/TOUT LANCER : les commandes de bêtes (carte principale)", "Nouveau : les commandes de bêtes dans l'appli Commandes (abattoir, boucherie, parc d'engraissement, ranch du fleuve, Reed ; une offre de chaque niveau). Ce bouton gare le van près de ton ranch avec une bête de chaque sorte demandée et fait arriver une offre 1★, 2★, 3★."),
            ("07/12", "Ranch/Migrations/Parc de vente : réparer la route (la diagonale retirée)", "Nouveau : retire la route en diagonale qui traversait le parc de vente (vieux bout de 2nd Avenue), refait les routes et le réseau des PNJ, rend l'herbe. À lancer une fois, puis Ctrl+S."),
            ("07/12", "Ranch/Essais/TOUT LANCER : livrer au parc de vente (carte principale)", "Parc de vente avec le pack de routes : l'entrée est une vraie route du pack (le carrefour en face a maintenant quatre branches, avec trottoirs et marquages), la cour a le goudron, les bordures de béton, les dalles et la peinture blanche et jaune du pack ; plus de réverbères. Relance le bouton : il remplace le parc d'avant et refait les routes tout seul."),
            ("07/12", "Ranch/Essais/TOUT LANCER : livrer au parc de vente (carte principale)", "Le parc de vente refait proprement : entrée en face du carrefour, cour goudronnée avec bordures et places, aires de chargement hachurées contre les barrières des enclos, la boucherie MILLER'S BUTCHER (boucher derrière son comptoir), l'abattoir (bureau + hangar de tôle), perrons, réverbères, clôture. Relance le bouton : il remplace le premier parc tout seul."),
            ("07/12", "Ranch/Essais/TOUT LANCER : livrer au parc de vente (carte principale)", "Nouveau : le parc de vente des bêtes au sud de la ville (boucher et abattoir déplacés, parking, enclos). Ce bouton fait tout : la 1re fois il pose le parc (copie avant) et enregistre la carte ; puis le van garé contre l'enclos du boucher, deux bêtes dedans, John à côté."),
            ("07/12", "Ranch/Essais/TOUT LANCER : la vente des bêtes", "Le van : la remorque à bétail devient un van (transformée toute seule au 1er lancement). Vise la porte : [E] l'ouvre en rampe. La bête qui te suit : vise une place (cerne jaune), [E], elle y va seule. [E] sur elle : « Faire sortir », elle recule."),
            ("07/12", "Ranch/Essais/TOUT LANCER : la vente des bêtes", "Nouveau : une petite scène à part pour travailler la vente des bêtes. Ton pâturage avec 3 taureaux et 3 vaches (prête Excellent, prête Supérieur, pas prête), ton pick-up et la remorque, le boucher et l'abattoir avec leur enclos de vente. État : inspecteur de « Essai de la vente des bêtes »."),
            ("04/12", "Ranch/Débogage/Mesurer les performances (8 s en Play)", "Nouveau : clique pendant que tu joues là où ça rame (ou hors Play : il lance le jeu et mesure après 8 s). 8 s plus tard, Logs/Tests/performances.txt dit à Claude ce qui coûte, script par script."),
            ("04/12", "Ranch/Ferme/Mettre une grange compacte dans mon PC (Play)", "Nouveau : un clic met une grange compacte dans le stock du PC de ton terrain (Play lancé tout seul), pour la poser sans passer chez Reed."),
            ("04/12", "Ranch/Ferme/Créer la grange compacte (vendue chez Reed)", "Nouveau : la GRANGE COMPACTE, juste le bac de foin et la place de la brouette (environ 2 × 5 m au lieu de 8 × 13 m). Un clic : le prefab est créé et Reed la vend à la place de la grande."),
            ("03/12", "Ranch/Clans/Créer le dialogue de la patrouille", "Nouveau : LIMITE DU RACKET (racketté : plus rien jusqu'à ce que tu dormes) et CHASSE EN VOITURE (tu fuis en voiture : ils courent à leur pick-up et te prennent en chasse). Essai : [F8] > Clans > « Essai : les plus proches me poursuivent »."),
            ("03/12", "Ranch/Clans/Créer le dialogue de la patrouille", "Nouveau : REFUSER LE RACKET. Au dialogue des Hill, « Non. Je garde mes œufs. » : ils te courent après. Sème-les (25 m d'avance, ou 3 s hors de leur vue, ou un véhicule) ; attrapé : la bagarre. Nouveau dialogue « RacketHill ». Réglages : ReglagesRanch > Patrouilles des clans."),
            ("03/12", "Ranch/Clans/Créer le dialogue de la patrouille", "Changé : les Hill à pied font une RONDE fixe dans leur quartier (commerce après commerce) ; ceux de Reed Feed gardent la boutique 45 s puis font un tour (attends qu'ils s'éloignent pour vendre) ; arrêtés, ils bougent, se tournent, discutent."),
            ("03/12", "Ranch/Clans/Créer le dialogue de la patrouille", "Changé : 4 PETITS GROUPES DE HILL À PIED, chacun dans son quartier du centre (loin les uns des autres) : ils marchent autour des commerces et sur les trottoirs, et apparaissent hors de ta vue. 4 Hill de plus créés tout seuls (Jed, Luke, Boone, Colt). [F8] > Clans > « Y aller » sur un groupe."),
            ("03/12", "Ranch/Circulation/Retirer les réverbères et poteaux sur la route (carte principale)", "Nouveau : retire de ta carte principale les réverbères et poteaux posés sur la chaussée (le journal : la voiture des Hill bloquée 40 s contre un réverbère de Beckwood). Liste et confirmation avant, copie de la scène."),
            ("03/12", "Ranch/Clans/Créer le dialogue de la patrouille", "Nouveau : DES HILL À PIED en ville (2 groupes de 2 : Cody, Wyatt, Travis, Clay Hill, créés tout seuls), en plus des voitures. S'ils te voient avec des œufs, ils t'interpellent : 1, 2 ou 3 paniers, ou la bagarre. [F8] > Clans > « Les Hill en ville maintenant »."),
            ("03/12", "Ranch/Clans/Créer le dialogue de la patrouille", "Changé : 2 VOITURES DES HILL tournent en ville (8 h-19 h) et te repèrent en roulant si tu as des œufs : elles s'arrêtent et le chef vient te parler. Tu choisis : 1, 2 ou 3 paniers, ou la bagarre ; ensuite on te laisse tranquille 3 min. Nouveau dialogue « PatrouillePaniers » (Ranch > Dialogues, Systèmes, Les Hill). [F8] > Clans."),
            ("03/12", "Ranch/Clans/Créer le dialogue de la patrouille", "Nouveau : LA VOITURE DES HILL sur la carte principale. Chaque jour de 8 h à 19 h, leur pick-up et 4 hommes tournent en ville : ils passent devant les commerces et s'arrêtent 20 s devant certains, toujours devant Reed Feed (là où tu vends tes œufs). Passe avec des œufs : le chef vient te parler (donner ou se battre). [F8] > Clans > « Voiture des Hill maintenant » ; journal Logs/Tests/patrouille_clan.txt. Ce bouton sélectionne leur dialogue."),
            ("03/12", "Ranch/PNJ/Habiller les clans (tenues de Clans.fbx)", "Nouveau : TES TENUES DE CLAN branchées. Un clic : les 12 tenues deviennent des prefabs, et chaque Hill, Fox et Reed porte une tenue de son clan (complète, avec ses couleurs et les tatouages des Reed). La console liste qui porte quoi ; à changer dans la fiche du personnage, champ « Tenue de clan »."),
            ("03/12", "Ranch/Boucle/Poser la mairie ici (objet sélectionné ou centre de la vue, copie de la carte)", "Nouveau : LA BOUCLE DES CLANS dans la copie de la carte. Relance « Poser la mairie ici » et « Poser le bureau du shérif ici » : Grace Miller (permis, honnêtement) et le shérif Wade Hill (permis arrangés) se mettent à leur place. En Play : les Fox réservent des terrains, le camion des Hill fait baisser le prix du boucher, le foin des Reed change de prix, le shérif contrôle. [F8] > Boucle."),
            ("03/12", "Ranch/Boucle/Poser la mairie ici (objet sélectionné ou centre de la vue, copie de la carte)", "Nouveau : la MAIRIE (30 × 18 m : portique, CITY HALL, horloge, drapeau, place, le guichet dedans). Dans la copie de la carte : sélectionne l'endroit (ou centre la vue), clique, déplace ou tourne à la main, Ctrl+S."),
            ("03/12", "Ranch/Boucle/Poser le bureau du shérif ici (objet sélectionné ou centre de la vue, copie de la carte)", "Nouveau : le BUREAU DU SHÉRIF (20 × 14 m : porche, SHERIFF et l'étoile, deux cellules, parking). Même façon que la mairie."),
            ("03/12", "Ranch/Boucle/Créer la copie d'essai de la carte principale", "Nouveau : une COPIE de ta carte principale pour essayer la boucle complète (les clans qui jouent, les permis, la mairie, le shérif) sans toucher ta vraie carte. Lance-le en premier."),
            ("02/12", "Ranch/PNJ/Poser l'éleveur et les acheteurs autour de la carrière publique (carte principale)", "Nouveau : en un clic, l'éleveur de chevaux et les deux acheteurs le long de ta carrière publique (le côté tourné vers ta vue Scene). Déjà posés : déplacés là."),
            ("02/12", "Ranch/PNJ/Poser une carrière publique ici (objet sélectionné ou centre de la vue, carte principale)", "Nouveau : une carrière publique pour dresser les chevaux (les séances se font dans la carrière la plus proche du cheval). L'éleveur vend aussi une carrière, posée depuis ton PC."),
            ("02/12", "Ranch/PNJ/Poser l'acheteur de chevaux de compétition ici (objet sélectionné ou centre de la vue, carte principale)", "Nouveau : l'acheteur des chevaux de compétition. Amène-lui un cheval (à moins de 30 m), descends, parle-lui : il paie la base + chaque compétence acquise de compétition, selon l'état du cheval."),
            ("02/12", "Ranch/PNJ/Poser l'acheteur de chevaux de particulier ici (objet sélectionné ou centre de la vue, carte principale)", "Nouveau : l'acheteur des chevaux de particulier (désensibilisation, corde, troupeau), même principe."),
            ("02/12", "Ranch/PNJ/Poser l'éleveur de chevaux ici (objet sélectionné ou centre de la vue, carte principale)", "Nouveau : l'éleveur de chevaux. Sélectionne un endroit de la carte principale (ou centre la vue), lance l'outil, Ctrl+S. En jeu : il vend l'écurie (posée depuis ton PC) et 5 races de chevaux débourrés, livrés dans un box libre."),
            ("02/12", "Ranch/Carte/Dessiner la carte illustrée (carte ouverte)", "Nouveau : la carte de l'appli Carte du téléphone, dans le style de la maquette validée (arbres, sapins, cactus, montagnes, bâtiments en relief), dessinée d'après ton vrai monde. Lance-le une fois sur la carte principale ouverte (une à deux minutes), puis regarde l'appli Carte en jeu."),
            ("02/12", "Ranch/Carte/Photo de la carte vue du ciel (carte ouverte)", "Changé : la photo prend TOUTE la vallée (la vallée de l'ouest et la colline en haut à gauche, avec leurs terrains à vendre ; avant, elle s'arrêtait à x −750 et z 420). Relance-la pour la maquette de la carte du téléphone."),
            ("01/12", "Ranch/Carte/Photo de la carte vue du ciel (carte ouverte)", "Nouveau : deux photos de ta carte prises d'en haut (toute la carte, la ville) + les noms des lieux, pour découper les quartiers. Ne change rien."),
            ("30/11", "Ranch/Essais/TOUT LANCER : l'arme de poing", "Nouveau (prototype) : le PISTOLET : case 1 pour le sortir et le ranger, clic droit viser, clic gauche tirer, [R] recharger ; ça tue. Cibles et habitants ; onglet « Arme » de [F8]."),
            ("29/11", "Ranch/Objets/Armes du pack : réparer les matériaux (URP)", "Nouveau : le pack d'armes n'est plus rose (matériaux en URP avec leur texture)."),
            ("29/11", "Ranch/PNJ/Commerçants : les mettre devant leur bâtiment (carte principale)", "Refait : les commerçants à l'intérieur sortent côté rue (vers la route la plus proche), plus besoin de porte. Puis Ctrl+S."),
            ("29/11", "Ranch/PNJ/Poser le vendeur de pâturages ici (objet sélectionné ou centre de la vue, carte principale)", "Nouveau : un vendeur des 4 pâturages, livrés au PC de ton terrain. Et chez Reed Feed : la grange (posée au PC) et le foin livré dedans."),
            ("29/11", "Ranch/Essais/TOUT LANCER : la saisie des Hill (dette pas payée)", "Nouveau : deux échéances manquées de suite = les Hill viennent saisir ta bête la plus chère (comme un vol) ; partie, sa valeur est retirée de la dette."),
            ("29/11", "Ranch/Essais/TOUT LANCER : ramener la voiture aux Reed (quartier)", "Nouveau : la mission des Reed refaite simple : récupérer le pick-up devant une maison et le ramener au chef (plus de vol ni de témoin). Étapes aussi dans [F8] > Missions."),
            ("29/11", "Ranch/Essais/Contrat des Fox : finir toutes les missions sauf faire payer (en Play)", "Nouveau : en Play, marque les œufs et le déménagement comme faits, pour essayer vite la fin (les habitants, puis « Voir la secrétaire pour les missions »)."),
            ("29/11", "Ranch/Essais/TOUT LANCER : faire payer les habitants (contrat des Fox, quartier)", "Nouveau : 2 vrais habitants qui doivent de l'argent aux Fox (Vern Tucker, Lyle Barnes, leur dialogue). Fais-les payer, puis remets l'argent au patron des Fox au bout de la rue."),
            ("28/11", "Ranch/Essais/TOUT LANCER : le déménagement du contrat des Fox (quartier)", "Nouveau : le déménagement tel qu'il est sur la carte principale, dans un petit quartier d'essai. John arrive devant l'ancienne maison ; suis la boussole jusqu'à la zone jaune de la nouvelle."),
            ("28/11", "Ranch/Essais/TOUT LANCER : le déménagement", "Le déménagement est aussi sur la carte principale : une mission du contrat des Fox (« Aider un locataire à déménager »), donnée par la secrétaire. Ici : l'essai seul, avec la zone de dépôt jaune."),
            ("28/11", "Ranch/PNJ/Créer le prefab HabitantOeufsFox", "Nouveau : les 3 habitants qui attendent 6 œufs des Fox, chacun son nom, son look et son dialogue (Martha Cole, Earl Dawson, Walt Harper). Relançable : il ne fait que ce qui manque. Le contrat les pose tout seuls sur les porches."),
            ("27/11", "Ranch/Téléphone : écrire le message du 2e pâturage", "Nouveau : au 2e pâturage, Stanley écrit « Si tu vois que tu t'en sors pas trop tout seul, tu peux aller recruter… ». Ce bouton ouvre son texte pour le changer."),
            ("27/11", "Ranch/Construire la vitrine des personnages", "Nouveau : tous les personnages créés côte à côte, habillés, leur nom au-dessus. Play pour leur morphologie."),
            ("27/11", "Ranch/Essais/TOUT LANCER : le recrutement", "Un pick-up à côté de John : embauche, choisis le Terrain du nord, « Monte, je t'emmène », conduis, arrête-toi."),
            ("26/11", "Ranch/Essais/TOUT LANCER : le vol complet (route, employé, message)", "Le vol des Hill dans une petite scène : route, employé, message sur le téléphone."),
            ("26/11", "Ranch/Téléphone : écrire le message du recrutement", "Le message de Stanley au 2e poulailler : on peut embaucher."),
        };

        // Ce que montrent les onglets Tester, Voir, Préparer : les outils qui servent souvent (leur chemin), dans l'ordre ; « # … » : un titre.
        static readonly string[][] ContenuOnglets =
        {
            new string[0],   // Récent : dessiné à part
            new[]
            {
                "# La carte de debug (parties sauvées)",
                "Ranch/Essais/TOUT LANCER : la carte de debug (parties sauvées)",
                "Ranch/Essais/Carte de debug : la refaire depuis la carte principale",
                "Ranch/Essais/TOUT LANCER : les missions de chevaux (carte de debug)",
                "# La croissance des bêtes",
                "Ranch/Essais/TOUT LANCER : la croissance des bêtes",
                "Ranch/Essais/La croissance, en direct",
                "# Le fumier",
                "Ranch/Essais/TOUT LANCER : le fumier (santé des bêtes)",
                "Ranch/Essais/Le fumier, en direct",
                "# La progression avec les bêtes",
                "Ranch/Essais/TOUT LANCER : la progression avec les bêtes",
                "Ranch/Essais/La progression avec les bêtes, en direct",
                "# Livrer à l'abattoir",
                "Ranch/Essais/Livrer à l'abattoir",
                "# Mettre les bêtes dans la remorque",
                "Ranch/Essais/Mettre les bêtes dans la remorque",
                "# Négocier avec la boucherie",
                "Ranch/Essais/TOUT LANCER : le contrat d'un client fidèle",
                "Ranch/Essais/TOUT LANCER : négocier avec la boucherie",
                "Ranch/Essais/TOUT LANCER : Sam me paye (liasses)",
                "Ranch/Essais/Négocier avec la boucherie, en direct",
                "Ranch/Essais/Refaire la scène de la négociation avec la boucherie",
                "# Nettoyer les cartes (une fois)",
                "Ranch/Migrations/Retirer les commerces à vendre des cartes",
                "# La boucherie (prototype économique)",
                "Ranch/Essais/TOUT LANCER : la boucherie (prototype économique)",
                "Ranch/Essais/Économie : la boucherie, en direct",
                "Ranch/Essais/Refaire la scène de la boucherie (prototype économique)",
                "# La progression",
                "Ranch/Essais/TOUT LANCER : la progression",
                "Ranch/Essais/Refaire la scène de la progression",
                "# La vente des bêtes",
                "Ranch/Essais/TOUT LANCER : livrer au parc de vente (carte principale)",
                "Ranch/Essais/TOUT LANCER : les commandes de bêtes (carte principale)",
                "Ranch/Migrations/Parc de vente : réparer la route (la diagonale retirée)",
                "Ranch/Essais/TOUT LANCER : la vente des bêtes",
                "Ranch/Essais/Refaire la scène de la vente des bêtes",
                "# Armes : le pistolet (prototype)",
                "Ranch/Essais/TOUT LANCER : l'arme de poing",
                "Ranch/Essais/Refaire la scène de l'arme de poing",
                "# La boucle complète (copie de la carte)",
                "Ranch/Boucle/Créer la copie d'essai de la carte principale",
                "Ranch/Boucle/Poser la mairie ici (objet sélectionné ou centre de la vue, copie de la carte)",
                "Ranch/Boucle/Poser le bureau du shérif ici (objet sélectionné ou centre de la vue, copie de la carte)",
                "# Les Hill",
                "Ranch/Essais/TOUT LANCER : la saisie des Hill (dette pas payée)",
                "# Missions des Reed",
                "Ranch/Essais/TOUT LANCER : ramener la voiture aux Reed (quartier)",
                "# Missions des Fox",
                "Ranch/Essais/TOUT LANCER : faire payer les habitants (contrat des Fox, quartier)",
                "Ranch/Essais/Contrat des Fox : finir toutes les missions sauf faire payer (en Play)",
                "Ranch/Essais/TOUT LANCER : le déménagement du contrat des Fox (quartier)",
                "Ranch/Essais/TOUT LANCER : le déménagement",
                "Ranch/Essais/Refaire la scène d'essai du déménagement",
                "# Employés et vols",
                "Ranch/Essais/TOUT LANCER : le recrutement",
                "Ranch/Essais/Refaire la scène d'essai du recrutement",
                "Ranch/Essais/TOUT LANCER : le vol complet (route, employé, message)",
                "# Tutoriel et nouvelle partie",
                "Ranch/Tutoriel : TOUT LANCER depuis le début (chez Stanley)",
                "Ranch/Tutoriel : TOUT LANCER au départ avec les Hill",
                "Ranch/Tutoriel : TOUT LANCER la suite (arrivée sur Ton terrain)",
                "Ranch/Téléphone : recevoir le message de Stanley maintenant",
                "Ranch/Carte/Nouvelle partie (effacer la sauvegarde de la carte principale)",
                "# PNJ et circulation",
                "Ranch/PNJ/TOUT LANCER : le commerçant ferme et rentre dormir",
                "Ranch/Circulation : TOUT LANCER un habitant qui prend sa voiture",
                "Ranch/Circulation : TOUT LANCER (PNJ en voiture)",
                "Ranch/Circulation : TOUT LANCER la circulation (8 automobilistes)",
                "Ranch/Circulation : TOUT LANCER l'essai du carrefour (priorité à droite)",
                "# Autres essais",
                "Ranch/Essais/TOUT LANCER : la forêt des collines",
                "Ranch/Essais/Refaire la scène de la forêt des collines",
                "Ranch/Essais/TOUT LANCER : la vitrine des améliorations",
                "Ranch/Essais/Scène d'essai des témoins",
                "Ranch/Essais/Scène d'essai du choix des actions",
                "Ranch/Essais/Achats libres (terrain acheté, 5 000 €)",
                "Ranch/Essais/Deux bêtes à vendre près du joueur",
            },
            new[]
            {
                // l'éditeur de dialogues (2026-11-23, Benjamin : « mets le système de dialogue dans Voir »)
                "# Dialogues",
                "Ranch/Dialogues",
                "# Pendant le jeu",
                "Ranch/Débogage/Mesurer les performances (8 s en Play)",
                "Ranch/Débogage/Comparer les réglages de rendu (50 s en Play)",
                "Ranch/Débogage/Mesurer les saccades (60 s en Play)",
                "Ranch/Debug PNJ et circulation",
                "Ranch/Interface dans la vue Scene",
                "# La vue Scene",
                "Ranch/Débogage/Qu'est-ce qui bouche la vue ?",
                "Ranch/Outils/Redresser la vue Scene",
            },
            new[]
            {
                "# Vérifier",
                "Ranch/Outils/Vérifier le projet (prefabs, scènes, enums)",
                "Ranch/Outils/Play rapide (sans rechargement des scripts)",
                "Ranch/Mettre à jour la carte ouverte",
                "# Forêt des collines (performances)",
                "Ranch/Carte/Forêt des collines : poser (sapins des collines en série, canopée, plus d'arbres)",
                "Ranch/Carte/Forêt des collines : remettre (les sapins des collines dans le terrain)",
                "Ranch/Carte/Arbres de la zone : dessiner en série (plus d'images par seconde)",
                "Ranch/Carte/Arbres de la zone : remettre dans le terrain (pour les peindre ou les gommer)",
                "# Tutoriel, ferme de Stanley et Ton terrain",
                "Ranch/Construire le tutoriel",
                "Ranch/Carte/Ferme de Stanley : clôture, portail et arrivée de John (carte ouverte)",
                "Ranch/Carte/Ferme de Stanley : retirer son PC et sa propriété (carte ouverte)",
                "Ranch/Carte/Dialogue de Stanley : il donne Ton terrain (carte ouverte)",
                "Ranch/Carte/Ton terrain : portail de la clôture (carte ouverte)",
                "Ranch/Carte/Ton terrain : la petite maison sur la carte (carte ouverte)",
                "Ranch/Carte/Ton terrain : la clôture sur la carte (carte ouverte)",
                "Ranch/Carte/Brancher la sauvegarde (carte principale)",
                "# Téléphone",
                "Ranch/Téléphone : préparer (prefab + message de Stanley)",
                "Ranch/Téléphone : écrire le message de Stanley",
                "Ranch/Téléphone : écrire le message du recrutement",
                "Ranch/Téléphone : écrire le message du 2e pâturage",
                "# Pick-up du joueur",
                "Ranch/Carte/Ton terrain : garer le pick-up du joueur devant (carte ouverte)",
                "Ranch/Carte/Poser le pick-up du joueur ici (objet sélectionné ou centre de la vue)",
                "Ranch/Véhicules/Pick-up 4x4 : collisions par morceaux (benne ouverte)",
                "# PNJ et circulation",
                "Ranch/PNJ/Poser les habitants et leurs lieux de vie (carte principale)",
                "Ranch/PNJ/Ouvrir les maisons des habitants",
                "Ranch/PNJ/Commerçant et promeneur : en faire des habitants",
                "Ranch/PNJ/Donner une voiture à chaque habitant (dans son allée)",
                "Ranch/PNJ/Circulation : générer le réseau routier",
            },
        };

        static readonly string[] PhraseOnglets =
        {
            "Les derniers boutons ajoutés ou changés, le plus récent en haut ; puis ceux que tu as utilisés.",
            "Lancer un essai. Hors Play, le bouton démarre le Play tout seul.",
            "Voir ce qui se passe.",
            "Hors Play, carte principale ouverte : à relancer quand la carte change, puis Ctrl+S.",
        };

        // L'onglet Récent : les nouveautés (date + ce qui est nouveau), puis les derniers outils que Benjamin a lancés.
        void DessinerRecent(GUIStyle gros)
        {
            var styleDate = new GUIStyle(EditorStyles.boldLabel) { fontSize = 11 };
            for (int i = 0; i < Nouveautes.Length; i++)
            {
                var (date, chemin, quoi) = Nouveautes[i];
                // (2026-12-02 : une nouveauté écrite sans « Ranch/ » devant ne s'affichait pas) les deux écritures du chemin
                var o = outils.FirstOrDefault(x => x.chemin == chemin || x.chemin == "Ranch/" + chemin);
                if (o == null) continue;
                EditorGUILayout.Space(i == 0 ? 2f : 8f);
                EditorGUILayout.LabelField(i == 0 ? $"LE PLUS RÉCENT · {date}" : date, styleDate);
                var avant = GUI.backgroundColor;
                if (i == 0) GUI.backgroundColor = new Color(0.55f, 0.85f, 0.55f);
                if (GUILayout.Button(new GUIContent("  ▶  " + o.nom, InfoBulle(o)), gros, GUILayout.Height(i == 0 ? 40f : 32f))) Lancer(o);
                GUI.backgroundColor = avant;
                EditorGUILayout.LabelField(quoi, styleAide);
            }
            var recents = Recents();
            if (recents.Count == 0) return;
            EditorGUILayout.Space(14f);
            EditorGUILayout.LabelField("Tes derniers lancés", EditorStyles.boldLabel);
            foreach (var c in recents)
            {
                var o = outils.FirstOrDefault(x => x.chemin == c);
                if (o != null && GUILayout.Button(new GUIContent("  " + o.nom, InfoBulle(o)), GUILayout.MinHeight(24f))) Lancer(o);
            }
        }

        void DessinerOnglet(int n)
        {
            EditorGUILayout.LabelField(PhraseOnglets[n], styleAide);
            defilOnglet = EditorGUILayout.BeginScrollView(defilOnglet);
            var gros = new GUIStyle(GUI.skin.button) { fontSize = 13, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
            if (n == 0) DessinerRecent(gros);
            foreach (var chemin in ContenuOnglets[n])
            {
                if (chemin.StartsWith("# "))
                {
                    EditorGUILayout.Space(10f);
                    var r = EditorGUILayout.GetControlRect(false, 20f);
                    EditorGUI.DrawRect(r, new Color(0.22f, 0.3f, 0.4f, 0.55f));
                    EditorGUI.LabelField(r, "  " + chemin.Substring(2), new GUIStyle(EditorStyles.boldLabel) { fontSize = 12 });
                    continue;
                }
                var o = outils.FirstOrDefault(x => x.chemin == chemin);
                if (o == null) continue;
                EditorGUILayout.Space(3f);
                var coche = o.Coche;
                if (coche.HasValue)
                {
                    bool nouveau = EditorGUILayout.ToggleLeft("  " + o.nom, coche.Value, new GUIStyle(EditorStyles.boldLabel) { fontSize = 13 });
                    if (nouveau != coche.Value) Lancer(o);
                }
                else if (GUILayout.Button(new GUIContent("  ▶  " + o.nom, InfoBulle(o)), gros, GUILayout.Height(32f))) Lancer(o);
                if (!string.IsNullOrEmpty(o.aideRangement)) EditorGUILayout.LabelField(o.aideRangement, styleAide);
            }
            if (n == 1) EssaiEnCours();
            EditorGUILayout.EndScrollView();
        }

        // L'onglet Tester : ce qui roule ou marche en ce moment (une ligne par PNJ conducteur), Voir / Suivre.
        void EssaiEnCours()
        {
            if (!Application.isPlaying) return;
            var conducteurs = conducteursEnCours;   // (cherchés une fois par seconde : OnInspectorUpdate)
            if (conducteurs.Length == 0) return;
            EditorGUILayout.Space(10f);
            EditorGUILayout.LabelField("En cours", EditorStyles.boldLabel);
            foreach (var c in conducteurs)
            {
                if (c.EtapeEnCours == ConducteurPnj.Etape.Attend) continue;   // un habitant à pied (sa voiture garée)
                using (new EditorGUILayout.HorizontalScope())
                {
                    var pilote = c.vehicule ? c.vehicule.GetComponent<PiloteVehicule>() : null;
                    string quoi = pilote && pilote.Actif ? $"{c.vehicule.Vitesse * 3.6f:0} km/h, {pilote.Etat}" : (c.Detail ?? c.EtapeEnCours.ToString());
                    EditorGUILayout.LabelField($"{c.name} : {quoi}", EditorStyles.wordWrappedLabel);
                    if (GUILayout.Button("Voir", GUILayout.Width(45f))) Ranch.EssaiConduite.Voir(c);
                    if (GUILayout.Button("Suivre", GUILayout.Width(55f))) CameraSuiviPnj.Suivre(c);
                }
            }
            if (CameraSuiviPnj.Active && GUILayout.Button("Revenir à la vue de John")) CameraSuiviPnj.Arreter();
        }

        // (2026-12-09, Benjamin : « ça saccade quand je joue », mesure : 94 saccades sur 107 dans l'éditeur, 65 à 100 ms) L'onglet Tester,
        // ouvert pendant le Play (on y lance les « TOUT LANCER »), se redessinait 10 fois par seconde EN ENTIER (tous ses boutons et leurs
        // phrases) et cherchait les conducteurs dans la scène à chaque fois. Maintenant : une fois par seconde, la liste des conducteurs ;
        // un redessin seulement s'il y en a un en route (la ligne « En cours » à tenir à jour).
        ConducteurPnj[] conducteursEnCours = new ConducteurPnj[0];
        double prochainsConducteurs;

        void OnInspectorUpdate()
        {
            if (!Application.isPlaying || onglet != 1) return;
            if (EditorApplication.timeSinceStartup < prochainsConducteurs) return;
            prochainsConducteurs = EditorApplication.timeSinceStartup + 1.0;
            conducteursEnCours = Object.FindObjectsByType<ConducteurPnj>(FindObjectsSortMode.InstanceID);
            foreach (var c in conducteursEnCours)
                if (c && c.EtapeEnCours != ConducteurPnj.Etape.Attend) { Repaint(); return; }
        }

        void OnGUI()
        {
            if (outils == null) Charger();
            if (styleAide == null)
            {
                styleAide = new GUIStyle(EditorStyles.wordWrappedMiniLabel) { richText = false };
                styleTitre = new GUIStyle(EditorStyles.foldout) { fontStyle = FontStyle.Bold, fontSize = 13 };
            }

            // LES ONGLETS (2026-11-16, Benjamin : « la fenêtre de debug est incompréhensible, il y a trop de boutons » ; choix : des onglets
            // avec peu de gros boutons, les 120 outils dans « Tout le reste »)
            onglet = GUILayout.Toolbar(onglet, Onglets, GUILayout.Height(28f));
            EditorGUILayout.Space(4f);
            if (onglet < OngletToutLeReste) { DessinerOnglet(onglet); return; }

            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label("Chercher :", GUILayout.Width(70f));
                recherche = EditorGUILayout.TextField(recherche);
                if (GUILayout.Button("×", GUILayout.Width(22f))) { recherche = ""; GUI.FocusControl(null); }
                if (GUILayout.Button("Relire", GUILayout.Width(55f))) Charger();
            }
            EditorGUILayout.LabelField("Rangés par ce que tu veux faire. Survole un bouton : son ancien nom (« Ranch > … », celui des fiches) et ce que dit le code.", styleAide);

            defil = EditorGUILayout.BeginScrollView(defil);
            string filtre = recherche.Trim().ToLowerInvariant();

            // (les derniers utilisés sont dans l'onglet Récent depuis le 2026-11-27)
            var categories = Categories.Select(c => c.nom);
            foreach (var cat in categories)
            {
                var dedans = outils.Where(o => o.categorie == cat && Correspond(o, filtre)).ToList();
                if (dedans.Count == 0) continue;
                string aideCat = Categories.FirstOrDefault(c => c.nom == cat).aide;
                bool ouverte = filtre.Length > 0 || ouvertes.Contains(cat);
                bool nouvelle = Bandeau($"{cat} ({dedans.Count})", aideCat, ouverte);
                if (filtre.Length == 0 && nouvelle != ouverte) { if (nouvelle) ouvertes.Add(cat); else ouvertes.Remove(cat); }
                if (!nouvelle) continue;
                string groupe = null;
                foreach (var o in dedans.OrderBy(x => x.ordre).ThenBy(x => x.nom))
                {
                    if (o.groupe != groupe)
                    {
                        groupe = o.groupe;
                        if (!string.IsNullOrEmpty(groupe)) EditorGUILayout.LabelField(groupe, EditorStyles.boldLabel);
                    }
                    Ligne(o, false);
                }
            }
            EditorGUILayout.EndScrollView();
        }

        static bool Correspond(Outil o, string filtre) =>
            filtre.Length == 0 || o.chemin.ToLowerInvariant().Contains(filtre) || (o.nom ?? "").ToLowerInvariant().Contains(filtre)
            || (o.aideRangement ?? "").ToLowerInvariant().Contains(filtre) || (o.groupe ?? "").ToLowerInvariant().Contains(filtre)
            || (o.aide ?? "").ToLowerInvariant().Contains(filtre);

        static bool Bandeau(string titre, string aide, bool ouvert)
        {
            EditorGUILayout.Space(6f);
            var r = EditorGUILayout.GetControlRect(false, 22f);
            EditorGUI.DrawRect(r, new Color(0.22f, 0.3f, 0.4f, 0.55f));
            bool resultat = EditorGUI.Foldout(r, ouvert, "  " + titre, true, styleTitre);
            if (!string.IsNullOrEmpty(aide)) EditorGUILayout.LabelField(aide, styleAide);
            return resultat;
        }

        void Ligne(Outil o, bool montrerCategorie)
        {
            bool possible = true;
            if (o.validation != null)
            {
                try { possible = (bool)o.validation.Invoke(null, null); } catch { possible = true; }
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Space(12f);
                using (new EditorGUILayout.VerticalScope())
                {
                    using (new EditorGUI.DisabledScope(!possible))
                    {
                        string nom = montrerCategorie ? $"{o.categorie} › {o.nom}" : o.nom;
                        var coche = o.Coche;
                        if (coche.HasValue)
                        {
                            bool nouveau = EditorGUILayout.ToggleLeft(nom, coche.Value, EditorStyles.boldLabel);
                            if (nouveau != coche.Value) Lancer(o);
                        }
                        else if (GUILayout.Button(new GUIContent(nom, InfoBulle(o)), GUILayout.MinHeight(22f))) Lancer(o);
                    }
                    if (!string.IsNullOrEmpty(o.aideRangement)) EditorGUILayout.LabelField(o.aideRangement, styleAide);
                    else if (o.categorie.StartsWith("À ranger") && !string.IsNullOrEmpty(o.aide))
                        EditorGUILayout.LabelField(o.aide.Length > 300 ? o.aide.Substring(0, 300) + "…" : o.aide, styleAide);
                }
            }
        }

        // L'info-bulle du bouton : l'ancien nom de menu (celui des fiches Docs) et le commentaire du code.
        static string InfoBulle(Outil o)
        {
            string code = string.IsNullOrEmpty(o.aide) ? "" : "\n\n" + (o.aide.Length > 500 ? o.aide.Substring(0, 500) + "…" : o.aide);
            return o.chemin.Replace("/", " > ") + code;
        }

        void Lancer(Outil o)
        {
            AjouterRecent(o.chemin);
            try { o.methode.Invoke(null, null); }
            catch (TargetInvocationException e) { Debug.LogException(e.InnerException ?? e); }
            catch (System.Exception e) { Debug.LogException(e); }
            Repaint();
        }

        static List<string> Recents() => EditorPrefs.GetString(CleRecents, "").Split('\n').Where(s => s.Length > 0).ToList();

        static void AjouterRecent(string chemin)
        {
            var liste = Recents();
            liste.Remove(chemin);
            liste.Insert(0, chemin);
            if (liste.Count > 8) liste.RemoveRange(8, liste.Count - 8);
            EditorPrefs.SetString(CleRecents, string.Join("\n", liste));
        }
    }
}

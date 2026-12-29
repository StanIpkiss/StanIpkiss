using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Ranch
{
    [Serializable]
    public class BeteSauvee
    {
        public int numero, sexe;
        public string paturage;
        public Vector3 position;
        public float rotationY;
        public float soif, faim, sante, poids, ageMinutes, gestationRestante, reposRestant;
        public float cumulJauges, minutesSuivies, cumulNoteNourriture, unitesMangees;
        // Une bête sauvage de la scène apprivoisée (le taureau noir…) : son chemin ; au chargement, c'est elle (copiée) qui revient, pas une
        // bête ordinaire, et la sauvage de la scène s'en va (2026-11-26 : elle revenait en double, sauvage).
        public string cheminSauvage;
        // (2026-12-18) la marque du ranch : 0 pas marquée (et toute ancienne partie), 1 hanche droite, −1 gauche.
        public int marque;
        // (2026-12-18) volée, marquée, dans l'enclos d'un acheteur jusqu'à ce jour (0 : chez toi) ; « position » est alors dans cet enclos.
        public int voleeJusqua;
        // (2026-12-22) dans l'enclos de l'abattoir : livrée à ce commerçant (vide : personne, et toute ancienne partie).
        public string pour;
    }

    // Un box de l'écurie (2026-11-26) : son foin, l'amélioration de son râtelier, l'eau de son bac.
    [Serializable]
    public class BoxSauve
    {
        public string chemin;
        public Vector3 position;
        public LotSauve foin;
        public int ameliorationRatelier;
        public bool aBac;
        public float eau;
    }

    // Une barrière ouverte ou fermée (2026-11-26).
    [Serializable]
    public class BarriereSauvee
    {
        public string chemin;
        public Vector3 position;
        public bool ouverte;
    }

    // Une poule (Poule.Sauver) : son poulailler (par son nom, vide : aucun), sa place et ses jauges.
    [Serializable]
    public class PouleSauvee
    {
        public string poulailler;
        public Vector3 position;
        public float rotationY;
        public float soif, faim, sante, poids, ageMinutes, minutesAvantPonte;
        public bool echappee;
        // (2026-12-08) rangée dans une case du coffre d'un véhicule : le chemin du coffre (vide : aucun, ancienne partie), sa place, la case
        public string coffre;
        public Vector3 positionCoffre;
        public int caseCoffre;
    }

    [Serializable]
    public class LotSauve
    {
        public string nourriture;
        public float quantite, age;
    }

    // Une petite sauvegarde, un fichier JSON par scène (dossier persistentDataPath) : écrite quand
    // on appuie sur la touche de sauvegarde (F5), relue au lancement. L'écriture passe par un fichier
    // temporaire et garde la version précédente (.bak), relue si la dernière est illisible. On garde l'argent, les
    // bêtes, les terrains achetés, l'inventaire du joueur, l'herbe, l'eau, le foin (râteliers, stock, brouette, benne,
    // tas) et les positions du joueur et de la camionnette. Menu « Ranch > Effacer les sauvegardes ».
    public class Sauvegarde : MonoBehaviour
    {
        [Serializable]
        class PaturageSauve
        {
            public string nom;
            public float herbe, eau;
            public int abreuvoir, ratelierAmelioration;
            public LotSauve ratelier;
            // Où l'abreuvoir a été posé dans le pâturage (repère du pâturage) ; faux dans les anciennes sauvegardes.
            public bool abreuvoirPlace;
            public Vector3 abreuvoirPosition;
            public float abreuvoirRotationY;
            // Les abreuvoirs posés en plus (repère du pâturage).
            public List<AbreuvoirSauve> abreuvoirsPoses = new List<AbreuvoirSauve>();
            // Le fumier, l'herbe par endroits, ce qui y repousse (2026-12-16) ; « present » faux : ancienne partie, ou pâturage sans fumier.
            public EtatFumier fumier;
            // La botte sur son support (2026-12-22) ; « botteSauvee » faux : partie d'avant, ou pâturage sans support.
            public bool botteSauvee;
            public SupportFoin.EtatBotte botte;
        }

        [Serializable]
        class AbreuvoirSauve
        {
            public Vector3 position;
            public float rotationY, eau;
            public int amelioration;
            // Relié à la source : le stock de sa citerne.
            public float stock;
        }

        // Un poulailler (2026-11-16) : acheté à l'agence (rang 1 à 3 : recréé à sa place) ou de la scène (rang 0), ses nids, ses
        // mangeoires et ses abreuvoirs.
        [Serializable]
        class PoulaillerSauve
        {
            public string nom;
            public int rang;
            public Vector3 position;
            public float rotationY;
            // Par nid : le nombre d'œufs, et les minutes avant l'éclosion de l'œuf qui couve (-1 : aucun).
            public int[] oeufsNids;
            public float[] eclosions;
            public List<EquipementSauve> mangeoires = new List<EquipementSauve>();
            public List<EquipementSauve> abreuvoirs = new List<EquipementSauve>();
        }

        // Une mangeoire ou un abreuvoir d'un poulailler : « index » dans sa liste ; au-delà de ceux d'origine, posé par le joueur
        // (rang du modèle dans les réglages, place dans le repère du poulailler).
        [Serializable]
        class EquipementSauve
        {
            public int index, rang;
            public Vector3 position;
            public float rotationY;
            public LotSauve lot;
            public float eau;
        }

        // Un rangement (coffre posé, coffre d'un poulailler, armoire… : Stockage) et ce qu'il contient (2026-11-18, Benjamin : « tu as
        // enlevé mes sacs de graines dans le coffre ? » : le contenu n'était pas sauvé). Retrouvé par son chemin dans la hiérarchie et sa
        // place ; ses objets, au format de ceux de l'inventaire (caseInventaire = la case du rangement).
        [Serializable]
        class StockageSauve
        {
            public string chemin;
            public Vector3 position;
            public List<ObjetSauve> objets = new List<ObjetSauve>();
        }

        // Un véhicule de la scène que John a conduit (ni le sien, ni acheté : le pick-up de Stanley…) : retrouvé par son chemin dans la
        // hiérarchie, remis où il l'a laissé (2026-11-18).
        [Serializable]
        class VehiculeConduit
        {
            public string chemin;
            public Vector3 position;
            public float rotationY;
            public bool auVolant;
        }

        // Un véhicule acheté en boutique (2026-11-17, audit) : le nom du modèle exposé (le véhicule en vitrine, copié à l'achat), son nom
        // dans la liste du joueur (« Voiture citerne 2 »), sa place ; l'eau de sa cuve, le foin de sa remorque.
        [Serializable]
        class VehiculeSauve
        {
            public string modele, nom;
            public Vector3 position;
            public float rotationY;
            public float eau;
            public LotSauve chargement;
        }

        // Un coffre acheté et posé (CoffrePose, 2026-11-17, audit) : sa taille (rang 0-2), sa place, le poulailler contre lequel il est
        // (vide : aucun), la propriété dont il est rangé dans le stock (vide : il est posé). Son contenu n'est pas sauvé.
        [Serializable]
        class CoffreSauve
        {
            public int rang;
            public Vector3 position;
            public float rotationY;
            public string poulailler, zoneStock;
        }

        [Serializable]
        class TasSauve
        {
            public string nom;
            public float quantite;
        }

        [Serializable]
        class ElementSauve
        {
            public string nom;
            public Vector3 position;
            public float rotationY;
        }

        [Serializable]
        class TerrainSauve
        {
            public string nom;
            public int niveau;
            public Vector3 position;
            public float rotationY;
        }

        // Un bâtiment acheté et posé au PC (grange, écurie, carrière… : la table de BatimentAchete), recréé à sa place ; une grange, avec son
        // stock (audit 2026-12-02 : un seul format pour tous les types ; un nouveau type n'a rien à ajouter ici).
        [Serializable]
        class BatimentSauve
        {
            public TypeBatiment type;
            public string nom;
            public Vector3 position;
            public float rotationY;
            public LotSauve stock;   // (une grange : son foin ; vide sinon)
        }

        // ANCIEN FORMAT (avant l'audit du 2026-12-02 ; relu, plus écrit) : une grange achetée chez Reed et posée au PC (2026-11-29).
        [Serializable]
        class GrangeSauvee
        {
            public string nom;
            public Vector3 position;
            public float rotationY;
            public LotSauve stock;
        }

        // ANCIEN FORMAT (relu, plus écrit) : une écurie (ou une carrière) achetée chez l'éleveur et posée au PC (2026-12-02).
        [Serializable]
        class EcurieSauvee
        {
            public string nom;
            public Vector3 position;
            public float rotationY;
        }

        // Un objet du joueur : dans une case de l'inventaire, ou posé dans le monde (case -1).
        [Serializable]
        class ObjetSauve
        {
            public string type;
            public int niveau;
            public int caseInventaire = -1;
            public Vector3 position;
            public float rotationY;
            public float eau;
            public LotSauve lot;
            public int oeufs;
            // Sac de graines : ce qui reste dedans (kg).
            public float graines;
            // Cigarette : ce qui reste à fumer (1 = neuve).
            public float reste;
            // Pistolet (2026-11-30) : les balles du chargeur (-1 : absent, chargeur plein).
            public int balles = -1;
        }

        [Serializable]
        class Partie
        {
            // 2 : les objets du joueur sont dans « objets » (avant : un seul seau, une seule brouette).
            // 3 (2026-11-25) : quatre niveaux de pâturage (avant : cinq, le 2e, 18 × 14 m, a été supprimé : voir ConvertirNiveauxDePaturage).
            public int version;
            public int argent;
            // Argent gagné (moins dépensé) depuis le début de la journée en cours.
            public int bilanJournee;
            // Ce qui reste de l'argent prêté (Argent.Preter : Walt, dans le tutoriel) ; 0 dans une ancienne sauvegarde.
            public int pretRestant;
            // L'ancien statut social unique (0 à 100, avant le 2026-11-12) : plus relu (c'était la notoriété seule).
            public float statutSocial = -1f;
            // Le statut social PAR CLAN (-100 à 100) ; statutParClan faux = ancienne sauvegarde (on garde les valeurs de départ).
            public bool statutParClan;
            public float statutHill, statutReed, statutFox;
            // La renommée (0 à 100) ; renommeeSauvee faux = ancienne sauvegarde (on garde la valeur de départ).
            public bool renommeeSauvee;
            public float renommee;
            // (2026-12-10) les missions réussies du paquet en cours (Renommee.MissionReussie) ; ancienne partie : 0
            public int missionsDuPaquet;
            // La dette envers les Hill (Dette.Instantane : restant, à payer cette semaine, payé, semaine, retards) ; vide = pas de dette
            // dans la scène, ou ancienne sauvegarde.
            public int[] dette;
            // Le contrat des Fox (ContratFox.Instantane : état, services faits, dus, jour limite) ; vide = pas de contrat.
            public int[] contratFox;
            // Les livraisons d'œufs du contrat des Fox (ContratFox.InstantaneOeufs : maison, livrée) ; vide = ancienne partie (tirées au chargement).
            public int[] contratFoxOeufs;
            // Le déménagement du contrat des Fox (ContratFox.InstantaneDemenagement : départ, arrivée, puis chaque affaire : état, position,
            // rotation) ; vide = pas de déménagement, ou ancienne partie (maisons tirées au chargement).
            public int[] contratFoxDemenagement;
            // Le vol de voiture pour les Reed (VolReed.Instantane : état, maison) ; vide = rien.
            public int[] volReed;
            // Le contrat des Reed (ContratReed.Instantane : état, jour limite, un par service) ; vide = pas de contrat, ou ancienne partie.
            public int[] contratReed;
            // Les vols de bêtes par les Hill (VolsDesHill.Instantane : jour du dernier vol, jour du dernier tirage) ; vide = rien.
            public int[] volsHill;
            // Le moteur des clans (MoteurClans.Instantane, 2026-12-01 : par clan, le jour de la dernière attaque et du dernier tirage) ; vide = rien.
            public int[] moteurClans;
            // (2026-12-03) la boucle des clans (BoucleClans : permis, faveur aux Hill, terrains des Fox, prix du foin) ; vide : ancienne partie ou pas de boucle
            public string boucleClans;
            // (2026-12-03) déjà racketté aujourd'hui (jusqu'à ce qu'il dorme : une très grande valeur) ; -1 : non (ou ancienne partie)
            public float racketHillLibreA = -1f;
            // (2026-12-03) les commandes d'œufs (CommandesOeufs : offres, commandes, étoiles des clients) ; vide : ancienne partie
            public string commandesOeufs;
            // (2026-12-07) les commandes de bêtes (CommandesBetes : offres, commandes, bêtes livrées) ; vide : ancienne partie, aucune
            public string commandesBetes;
            // (2026-12-09) les commandes de chevaux (CommandesChevaux : offres, commandes) ; vide : ancienne partie, aucune
            public string commandesChevaux;
            // (2026-12-22) les contrats et la fidélité des commerçants (NegociationCommercant.Sauver) ; vide : ancienne partie, rien ne change
            public string negociations;
            // (2026-12-04) les permis de vente obtenus au bureau du comté (BureauDuComte) ; vide : ancienne partie, aucun
            public List<string> permisVente = new List<string>();
            // (2026-12-08) les paliers dont le joueur a coupé les missions dans le téléphone (PaliersMissions) ; vide : tous cochés (ancienne partie aussi)
            public List<int> paliersMissionsCoupes = new List<int>();
            // (2026-12-02) le repère posé sur la carte du téléphone (x, y, z ; null : aucun) et son nom
            public float[] repereCarte;
            public string repereCarteNom;
            // Les employés (EmployeSauve, 2026-11-25) ; employesSauves faux = ancienne sauvegarde (personne n'est embauché).
            public bool employesSauves;
            public List<EmployeSauve> employes = new List<EmployeSauve>();
            // Les chevaux (ChevalSauve, 2026-11-26) ; chevauxSauves faux = ancienne sauvegarde (ceux de la scène restent tels quels).
            public bool chevauxSauves;
            public List<ChevalSauve> chevaux = new List<ChevalSauve>();
            // Les chevaux DE LA SCÈNE vendus à un acheteur (« chemin|nom », audit 2026-12-02) : retirés au chargement ; vide = aucun (ancienne partie).
            public List<string> chevauxVendus = new List<string>();
            // Selles, brosses, licols, longes DE LA SCÈNE qui ne sont pas à leur place (le licol porté par un cheval) : cachés au chargement.
            public List<string> equipementsCaches = new List<string>();
            // La mémoire des PNJ (MemoirePnj.ToJson, 2026-11-26) ; faux = ancienne sauvegarde (ils ne se souviennent de rien).
            public bool memoirePnjSauvee;
            public string memoirePnj;
            // Les box de l'écurie et les barrières (2026-11-26) ; faux = ancienne sauvegarde (ceux de la scène restent tels quels).
            public bool boxEtBarrieresSauves;
            public List<BoxSauve> box = new List<BoxSauve>();
            public List<BarriereSauvee> barrieres = new List<BarriereSauvee>();
            // Les messages du téléphone (TelephoneJoueur : leurs clés ; 2026-11-18) : reçus (dans l'ordre ; ils ne reviennent jamais) et lus.
            public string[] messagesRecus, messagesLus;
            // Les tâches que le joueur ne suit pas (éteintes dans le téléphone : Objectifs.Cachees ; 2026-11-18). Vide = toutes suivies.
            public string[] tachesCachees;
            // Le véhicule du joueur dans la carte principale (le pick-up 4x4, 2026-11-16) ; faux dans une ancienne sauvegarde.
            public bool vehiculeJoueurSauve;
            public Vector3 vehiculeJoueur;
            public float vehiculeJoueurRotationY;
            // Sauvé au volant de son pick-up : il y est remis au rechargement (2026-11-16, Benjamin : « il est à côté du véhicule »).
            public bool joueurAuVolant;
            // La suite du tutoriel (carte principale, 2026-11-16) : le nom de l'étape en cours (« fin » : toutes faites) ; vide = pas de suite dans
            // la scène, ou ancienne sauvegarde (rien n'est passé). Au chargement, les étapes d'avant sont passées d'office (comme [F9]).
            public string etapeSuite;
            // Les terrains achetés à leur pancarte (PanneauTerrain, « Ton terrain ») : par leur nom.
            public List<string> terrainsAchetes = new List<string>();
            // Les terrains achetés à l'agence des Fox (TerrainAVendre, par le nom de leur objet) ; vide dans une ancienne sauvegarde.
            public List<string> terrainsFox = new List<string>();
            // Les véhicules achetés en boutique (2026-11-17) ; vehiculesAchetesSauves faux = ancienne sauvegarde (rien n'est recréé).
            public bool vehiculesAchetesSauves;
            public List<VehiculeSauve> vehiculesAchetes = new List<VehiculeSauve>();
            // Le contenu des rangements (StockageSauve, 2026-11-18) ; stockagesSauves faux = ancienne sauvegarde (rien n'y est touché).
            public bool stockagesSauves;
            public List<StockageSauve> stockages = new List<StockageSauve>();
            // Les autres véhicules de la scène que John a conduits (VehiculeConduit, 2026-11-18) ; vide = aucun.
            public List<VehiculeConduit> vehiculesConduits = new List<VehiculeConduit>();
            // Les coffres achetés et posés (2026-11-17) ; coffresSauves faux = ancienne sauvegarde (rien n'est recréé).
            public bool coffresSauves;
            public List<CoffreSauve> coffres = new List<CoffreSauve>();
            // La garde-robe du joueur (vêtements possédés et tenue, 2026-11-17) ; gardeRobeSauvee faux = ancienne sauvegarde : l'ancien
            // fichier global garde_robe.json est relu à la place.
            public bool gardeRobeSauvee;
            public GardeRobe.Donnees gardeRobe;
            // Le jour (0 dans les anciennes sauvegardes : on garde alors l'heure de départ) et l'heure.
            public int jour;
            public float heure;
            public Vector3 joueur;
            public float joueurRotationY;
            public Vector3 camionnette;
            public float camionnetteRotationY;
            public int camionnettePlace;
            public LotSauve stock, brouette, benne;
            public bool bonbonne, citerne, brouetteMoyenne, quad;
            public Vector3 positionQuad;
            public float rotationQuadY;
            public LotSauve remorqueQuad;
            public Vector3 positionCiterne;
            public float rotationCiterneY, eauCiterne;
            public List<ElementSauve> elements = new List<ElementSauve>();
            public List<TerrainSauve> terrainsPoses = new List<TerrainSauve>();
            // Les bâtiments achetés et posés (grange, écurie, carrière… ; audit 2026-12-02) ; vide = aucun, ou ancienne partie.
            public List<BatimentSauve> batimentsAchetes = new List<BatimentSauve>();
            // ANCIEN FORMAT (avant l'audit du 2026-12-02) : relu au chargement, plus écrit (vides dans les nouvelles parties).
            public List<GrangeSauvee> grangesAchetees = new List<GrangeSauvee>();
            public List<EcurieSauvee> ecuriesAchetees = new List<EcurieSauvee>();
            public List<EcurieSauvee> carrieresAchetees = new List<EcurieSauvee>();
            // Ancien format : les terrains achetés, chargés dans le pick-up.
            public List<int> inventaire = new List<int>();
            public List<ObjetSauve> objets = new List<ObjetSauve>();
            // Faux dans les sauvegardes d'avant le panier : les paniers de la scène restent alors où ils sont.
            public bool paniersSauves;
            // Même chose pour les sacs de graines.
            public bool sacsSauves;
            // Même chose pour les cigarettes.
            public bool cigarettesSauvees;
            // Même chose pour les lassos.
            public bool lassosSauves;
            // Même chose pour les pistolets (2026-11-30).
            public bool pistoletsSauves;
            // Même chose pour les fourches à fumier, et les bacs à compost (2026-12-16).
            public bool fourchesSauvees;
            // Même chose pour le fer à marquer (2026-12-18) : faux (ancienne partie) : celui de la scène reste sur son brasero.
            public bool fersSauves;
            public List<EtatBac> bacs = new List<EtatBac>();
            // Vrai depuis le 2026-11-17 : selles, brosses, licols et longes ACHETÉS sont dans « objets » (ceux de la scène n'y sont jamais :
            // ils restent à leur place). Faux (ancienne sauvegarde) : une brosse, un licol ou une longe de « objets » est ignoré (c'était
            // celui de la scène, resté à sa place).
            public bool equipementsSauves;
            public int caseEnMain = -1;
            public List<PaturageSauve> paturages = new List<PaturageSauve>();
            // L'herbe de la carte broutée (cases du terrain et âge de leur repousse) ; vide dans les anciennes sauvegardes : toute l'herbe est entière.
            public List<HerbeTerrain.CaseBroutee> herbeBroutee = new List<HerbeTerrain.CaseBroutee>();
            public List<TasSauve> tas = new List<TasSauve>();
            public List<BeteSauvee> betes = new List<BeteSauvee>();
            // Les poules et les poulaillers (2026-11-16) ; poulesSauvees faux = ancienne sauvegarde (ceux de la scène restent tels quels).
            public bool poulesSauvees;
            public List<PoulaillerSauve> poulaillers = new List<PoulaillerSauve>();
            public List<PouleSauvee> poules = new List<PouleSauvee>();
            public List<Vector3> oeufsAuSol = new List<Vector3>();
            // Les terrains achetés qui attendent dans chaque propriété d'être installés.
            public List<ProprieteSauvee> proprietes = new List<ProprieteSauvee>();
            // Une partie sauvegardée à la main (menu de partie, [F10]) : son nom, sa date et les statistiques du playtest.
            // « aPlaytest » faux dans les autres sauvegardes (l'objet est alors vide).
            public string nom, dateSauvegarde;
            public bool aPlaytest;
            public SessionPlaytest playtest;
        }

        // Ce qu'on sait d'une partie sauvegardée sans la charger : de quoi la montrer dans une liste.
        public class ResumePartie
        {
            public string fichier, nom, date;
            public int argent;
            // La sauvegarde [F5] (automatique) : chargeable, mais le menu ne l'écrase ni ne la supprime.
            public bool automatique;
            // Les statistiques de playtest de la partie (null si elle n'en avait pas).
            public SessionPlaytest stats;
        }

        [Serializable]
        class ProprieteSauvee
        {
            public string nom;
            public List<int> terrainsEnAttente = new List<int>();
            public int terrainsNeufs = 99;   // (partie d'avant le 2026-12-23 : combien ont encore leur botte et leur fourche ; 99 : tous)
            public List<bool> neufs = new List<bool>();   // neuf ou non, un par pâturage en attente ; vide : partie d'avant
            public List<bool> Neufs()
            {
                if (neufs != null && neufs.Count == terrainsEnAttente.Count) return neufs;
                var liste = new List<bool>();
                for (int i = 0; i < terrainsEnAttente.Count; i++) liste.Add(i < terrainsNeufs);
                return liste;
            }
            // Les éléments de départ rangés dans le stock (par leur nom).
            public List<string> elementsEnStock = new List<string>();
            // Les poulaillers achetés pas encore posés (rangs).
            public List<int> poulaillersEnAttente = new List<int>();
            // Les bâtiments achetés pas encore posés : un par bâtiment, son type (audit 2026-12-02) ; vide = aucun, ou ancienne partie.
            public List<TypeBatiment> batimentsEnAttente = new List<TypeBatiment>();
            // ANCIEN FORMAT (avant l'audit du 2026-12-02) : relu au chargement, plus écrit (0 dans les nouvelles parties).
            public int grangesEnAttente;
            public int ecuriesEnAttente;
            public int carrieresEnAttente;
            // Les bêtes achetées au marché pas encore mises dans un pâturage (vide dans les anciennes sauvegardes).
            public List<ZoneRanch.BeteEnStock> betesEnAttente = new List<ZoneRanch.BeteEnStock>();
            // Les chevaux achetés pas encore mis dans une écurie (2026-12-02 ; vide dans les anciennes sauvegardes).
            public List<ZoneRanch.ChevalEnStock> chevauxEnAttente = new List<ZoneRanch.ChevalEnStock>();
            // Le foin acheté chez Reed pas encore mis dans une grange (2026-12-07 ; vide dans les anciennes sauvegardes).
            public List<ZoneRanch.FoinEnStock> foinEnAttente = new List<ZoneRanch.FoinEnStock>();
            // Les objets rendus au stock par un pâturage revendu (abreuvoirs, grand râtelier) (2026-12-08 ; vide dans les anciennes sauvegardes).
            public List<ZoneRanch.ObjetEnStock> objetsEnAttente = new List<ZoneRanch.ObjetEnStock>();
        }

        [SerializeField] ReglagesRanch reglages;
        [SerializeField] Joueur joueur;
        [SerializeField] Camionnette camionnette;
        [SerializeField] Grange grange;
        [Tooltip("Seulement pour relire les anciennes sauvegardes (une seule brouette).")]
        [SerializeField] Brouette brouette;
        [Tooltip("Facultatif (seulement s'il y a des terrains à acheter).")]
        [SerializeField] Propriete propriete;
        [Tooltip("Prefab de la bête, pour recréer le troupeau.")]
        [SerializeField] Bovin modele;
        [Tooltip("Toutes les nourritures, pour les retrouver par leur nom.")]
        [SerializeField] Nourriture[] nourritures;
        [Tooltip("Facultatif (seulement si la voiture citerne existe dans la scène).")]
        [SerializeField] Citerne citerne;
        [Tooltip("Facultatif (seulement si le quad existe dans la scène).")]
        [SerializeField] QuadFoin quad;
        [Tooltip("Facultatif : le véhicule du joueur (le pick-up 4x4 de la carte principale), sauvé à sa place.")]
        [SerializeField] Vehicule vehiculeJoueur;
        [Tooltip("Pour confirmer la sauvegarde à l'écran.")]
        [SerializeField] InterfaceJeu interfaceJeu;
        [Tooltip("Coché : la dernière sauvegarde ([F5]) est relue au lancement. Décoché (le Bac à sable) : la partie repart à neuf, " +
                 "et on ne charge que la sauvegarde choisie dans le menu de partie.")]
        [SerializeField] bool chargerAuLancement = true;

        Temps temps;
        string chemin;
        bool prete;

        public static string Chemin(string scene) => Path.Combine(Application.persistentDataPath, $"sauvegarde_{scene}.json");

        // Le dossier des parties sauvegardées à la main (une par fichier), pour cette scène.
        public static string DossierParties(string scene) => Path.Combine(Application.persistentDataPath, "Parties", scene);

        // La sauvegarde à charger après le prochain rechargement de la scène (survit au rechargement) : sans elle, la scène
        // rechargée repartirait à neuf.
        static string chargementEnAttente;
        public static void DemanderChargement(string fichier) => chargementEnAttente = fichier;

        // Vrai pendant le chargement d'une sauvegarde (étapes du tutoriel passées d'office, puis l'état remis) : un écran noir le
        // cache, les annonces se taisent, la clôture et la maison du terrain se posent sans animation.
        public static bool Reprise { get; private set; }

        const string FinSuite = "fin";

        // Une frame après le lancement : tout le monde a fait son Start (stock de départ, etc.),
        // on peut alors remplacer l'état de départ par celui de la sauvegarde.
        IEnumerator Start()
        {
            Reprise = false;
            chevauxVendus.Clear();   // (une nouvelle scène : rien de vendu ; une sauvegarde relue les remet)
            // Les selles, brosses, licols et longes de la scène (avant tout achat) : jamais sauvés, ils restent à leur place.
            NoterEquipementsDeDepart();
            // Le tutoriel (copie de la carte principale, qui a sa sauvegarde) : il a ses propres sauvegardes (SauvegardeTutoriel) ; celle-ci
            // ne lit ni n'écrit rien.
            if (FindFirstObjectByType<CinematiqueArrivee>(FindObjectsInactive.Include))
            {
                enabled = false;
                yield break;
            }
            chemin = Chemin(SceneManager.GetActiveScene().name);
            temps = FindAnyObjectByType<Temps>();
            // Liens perdus dans la scène (2026-11-17 : la carte principale n'avait plus de joueur relié : [F5] et le chargement plantaient) :
            // retrouvés et signalés.
            if (!joueur)
            {
                joueur = FindAnyObjectByType<Joueur>();
                Debug.LogWarning($"Ranch : sauvegarde : le joueur n'était plus relié : {(joueur ? "retrouvé au lancement" : "AUCUN joueur dans la scène")}.", this);
                if (!joueur) yield break;
            }
            if (!vehiculeJoueur)
            {
                var pickUp = GameObject.Find("Pick-up du joueur");
                if (pickUp) vehiculeJoueur = pickUp.GetComponent<Vehicule>();
            }
            // Réglages non reliés (2026-11-17, audit) : ceux déjà chargés par le jeu.
            if (!reglages) reglages = ReglagesRanch.Charges;
            if (!reglages)
            {
                Debug.LogError("Ranch : sauvegarde : aucun ReglagesRanch (ni relié, ni chargé) : rien n'est lu ni écrit dans cette scène.", this);
                yield break;
            }
            if (!reglages.sauvegardeActive) yield break;
            if (!vehiculeJoueur) vehiculeJoueur = CreerVehiculeJoueur();
            yield return null;
            string fichier = null;
            Partie partie = null;
            if (chargementEnAttente != null)
            {
                // Une partie choisie dans le menu : c'est elle qu'on charge, pas la dernière sauvegarde.
                fichier = chargementEnAttente;
                chargementEnAttente = null;
                partie = Lire(fichier);
            }
            else if (chargerAuLancement && File.Exists(chemin) && !PartieNeuve())
            {
                // Le fichier, sinon sa copie précédente (.bak) s'il est illisible.
                fichier = chemin;
                partie = Lire(chemin);
                if (partie == null && File.Exists(chemin + ".bak")) partie = Lire(fichier = chemin + ".bak");
            }
            if (partie != null)
            {
                FixerReprise(true);
                // (try/finally : une erreur pendant la reprise ne laisse jamais l'écran noir ni Reprise vrai)
                try
                {
                    // La suite du tutoriel d'abord : ses étapes passées d'office règlent le monde (terrain acheté, maison…), puis
                    // l'argent, les objets et la position de la sauvegarde remplacent ce qu'elles ont donné.
                    yield return AvancerSuiteSansErreur(partie.etapeSuite);
                    Appliquer(partie, fichier);
                    // Le suivi (temps de jeu, achats) reprend celui de la partie relue (2026-11-18 ; [F10] › Charger le faisait déjà).
                    if (partie.aPlaytest && partie.playtest != null && PlaytestTracker.Instance) PlaytestTracker.Instance.Restaurer(partie.playtest);
                }
                finally { FixerReprise(false); }
            }
            else
                // Une nouvelle partie : la garde-robe de départ (pas celle d'une partie jouée plus tôt dans ce Play).
                GardeRobe.RepartirDeZero();
            // Même après un échec de chargement, on peut sauvegarder à nouveau.
            prete = true;
        }

        void OnDestroy() => Reprise = false;

        // ───── Le véhicule de John (2026-11-18, Benjamin : « à la fin du tutoriel, le joueur doit avoir un véhicule à lui ; quand il sauve,
        // il ne disparaît pas ») : dans une carte de la dette (la carte principale) qui n'a pas de « Pick-up du joueur », il est CRÉÉ (prefab
        // ReglagesRanch.prefabVehiculeJoueur) devant Ton terrain, à côté de l'arrivée de John (repère DepartApresTutoriel ; même place que
        // l'outil « Ton terrain : garer le pick-up du joueur devant ») ; il est ensuite sauvé et relu comme le pick-up posé dans la scène. ─────
        const string NomVehiculeJoueur = "Pick-up du joueur";

        Vehicule CreerVehiculeJoueur()
        {
            string scene = SceneManager.GetActiveScene().name;
            if (!reglages.SceneAvecDette(scene)) return null;
            if (!reglages.prefabVehiculeJoueur)
            {
                Debug.LogWarning("Ranch : sauvegarde : John n'a pas de véhicule (pas de « Pick-up du joueur » dans la scène, ni de prefab dans ReglagesRanch > Sauvegarde > Prefab Vehicule Joueur).", this);
                return null;
            }
            var repere = GameObject.Find(ArriveeApresTutoriel.NomRepere);
            Vector3 ou;
            Quaternion orientation;
            if (repere)
            {
                var r = repere.transform;
                Vector3 avant = Vector3.ProjectOnPlane(r.forward, Vector3.up).normalized;
                Vector3 droite = Vector3.Cross(Vector3.up, avant);
                ou = r.position + droite * 6f + avant * 1f;
                orientation = Quaternion.LookRotation(droite, Vector3.up);
            }
            else
            {
                ou = joueur.transform.position + joueur.transform.right * 4f + joueur.transform.forward * 2f;
                orientation = Quaternion.Euler(0f, joueur.transform.eulerAngles.y, 0f);
            }
            ou.y = TrajetVoiture.HauteurSol(ou + Vector3.up * 2f, ou.y) + 0.05f;
            var v = Instantiate(reglages.prefabVehiculeJoueur, ou, orientation);
            v.name = NomVehiculeJoueur;
            Debug.Log($"Ranch : sauvegarde : John n'avait pas de véhicule dans « {scene} » : son pick-up est créé devant Ton terrain ({ou:F0}).", v);
            return v;
        }

        // Le GameObject désactivé en pleine reprise (2026-11-17, relecture) : la coroutine de Start s'arrête SANS passer par son finally :
        // Reprise et l'écran noir sont remis ici. (Seul le composant désactivé : la coroutine continue, et son finally les remet.)
        void OnDisable()
        {
            if (repriseEnCours && !gameObject.activeInHierarchy) FixerReprise(false);
        }

        // ───── Du tutoriel à la carte principale (2026-11-17, Benjamin : « on fait tout dans le tutoriel, et une fois fini, on continue dans
        // la carte principale ») ─────
        // Le tutoriel est une copie de la carte principale (mêmes objets, mêmes noms) : sa partie (argent, terrain, maison, poules, œufs,
        // objets, heure, dette…) est écrite comme la sauvegarde de la scène « sceneCible », et sera relue à son ouverture
        // (DemanderChargement). Faux : rien d'écrit (pas de Sauvegarde dans la scène, ou sauvegarde coupée dans les réglages) : l'appelant
        // le signale (EtapeVisiteHill). ATTENTION : le fichier écrit EST la sauvegarde automatique de la scène cible (Chemin) : il remplace
        // la partie de la carte qui s'y trouvait. Celle-ci est d'abord COPIÉE à côté (CopierAvantTutoriel, les 10 dernières gardées) :
        // le .bak seul ne suffisait pas (2026-11-17, relecture : rejouer le tutoriel puis un [F5] la perdait). Copie impossible : rien n'est
        // transmis (faux).
        public static bool TransmettreA(string sceneCible)
        {
            var s = FindFirstObjectByType<Sauvegarde>(FindObjectsInactive.Include);
            if (!s) return false;
            if (!s.reglages) s.reglages = ReglagesRanch.Charges;
            if (!s.reglages || !s.reglages.sauvegardeActive) return false;
            if (!s.joueur) s.joueur = FindAnyObjectByType<Joueur>();
            if (!s.joueur) return false;
            if (!s.temps) s.temps = FindAnyObjectByType<Temps>();
            if (!s.vehiculeJoueur)
            {
                var pickUp = GameObject.Find("Pick-up du joueur");
                if (pickUp) s.vehiculeJoueur = pickUp.GetComponent<Vehicule>();
            }
            string fichier = Chemin(sceneCible);
            Partie partie;
            try { partie = AvecPlaytest(s.Construire()); }
            catch (Exception e)
            {
                Debug.LogError($"Ranch : sauvegarde : la partie du tutoriel n'a pas pu être construite pour « {sceneCible} » : {e}");
                return false;
            }
            if (!CopierAvantTutoriel(sceneCible, fichier)) return false;
            if (!s.Ecrire(JsonUtility.ToJson(partie, true), fichier)) return false;
            DemanderChargement(fichier);
            Debug.Log($"Ranch : sauvegarde : la partie du tutoriel est transmise à « {sceneCible} » ({fichier}) : elle y sera reprise.");
            return true;
        }

        // Les copies de la partie de la carte mises de côté avant qu'une partie du tutoriel ne la remplace : à côté de la sauvegarde
        // (persistentDataPath), « sauvegarde_<scène>.avant-tutoriel_<date>.json ». Pour en reprendre une : la renommer en
        // « sauvegarde_<scène>.json » (Play fermé).
        const int CopiesAvantTutorielGardees = 10;

        // Copie (jamais d'écrasement) de la sauvegarde de la carte avant de la remplacer ; puis seules les 10 dernières copies sont
        // gardées. Vrai s'il n'y a rien à copier ou si la copie est faite ; faux si elle a échoué (rien ne doit alors être écrit).
        static bool CopierAvantTutoriel(string scene, string fichier)
        {
            if (!File.Exists(fichier)) return true;
            string dossier = Path.GetDirectoryName(fichier);
            string copie;
            try
            {
                string date = DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss");
                copie = Path.Combine(dossier, $"sauvegarde_{scene}.avant-tutoriel_{date}.json");
                // (deux passages dans la même seconde : un numéro de plus, jamais une copie écrasée)
                for (int n = 2; File.Exists(copie); n++)
                    copie = Path.Combine(dossier, $"sauvegarde_{scene}.avant-tutoriel_{date}_{n}.json");
                File.Copy(fichier, copie, false);
            }
            catch (Exception e)
            {
                Debug.LogError($"Ranch : sauvegarde : la partie de « {scene} » n'a pas pu être mise de côté avant d'être remplacée par celle du " +
                               $"tutoriel ({fichier}) : {e.Message}. Rien n'est transmis, l'ancienne partie reste intacte.");
                return false;
            }
            Debug.Log($"Ranch : sauvegarde : l'ancienne partie de « {scene} » est mise de côté : {copie} (la renommer en " +
                      $"{Path.GetFileName(fichier)} pour la reprendre).");
            // Au-delà de 10 copies, les plus anciennes sont supprimées (le nom contient la date : le tri par nom suit leur ordre).
            try
            {
                var copies = Directory.GetFiles(dossier, $"sauvegarde_{scene}.avant-tutoriel_*.json");
                Array.Sort(copies, string.CompareOrdinal);
                for (int i = 0; i < copies.Length - CopiesAvantTutorielGardees; i++) File.Delete(copies[i]);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"Ranch : sauvegarde : anciennes copies d'avant le tutoriel non supprimées ({dossier}) : {e.Message}");
            }
            return true;
        }

        // Une partie qui commence : la carte ouverte à la fin du tutoriel (une nouvelle partie, pas la reprise de l'ancienne) quand la
        // partie du tutoriel n'a pas pu être transmise. La sauvegarde automatique n'est alors pas relue ([F5] l'écrasera).
        // (2026-11-17, relecture : la clé d'EditorPrefs « Ranch.SansSauvegardeAuProchainPlay » n'était plus jamais posée : retirée.)
        static bool PartieNeuve()
        {
            bool neuve = ArriveeApresTutoriel.SuiteActive;
            if (neuve) Debug.Log("Ranch : sauvegarde : nouvelle partie (la sauvegarde automatique n'est pas relue ; [F5] la remplacera).");
            return neuve;
        }

        // Un écran noir pendant que les étapes d'avant sont passées (moins d'une seconde). Son OnGUI est porté par un petit composant, actif
        // seulement pendant la reprise : un OnGUI permanent est appelé plusieurs fois par image, même quand il ne dessine rien.
        DessinIMGUI ecranNoir;
        // Cette sauvegarde a lancé la reprise (OnDisable la termine si la coroutine est coupée).
        bool repriseEnCours;

        void FixerReprise(bool valeur)
        {
            Reprise = valeur;
            repriseEnCours = valeur;
            if (valeur && !ecranNoir) ecranNoir = DessinIMGUI.Poser(gameObject, DessinerEcranNoir);
            if (ecranNoir) ecranNoir.enabled = valeur;
        }

        void DessinerEcranNoir()
        {
            if (!Reprise) return;
            GUI.depth = -1000;
            GUI.color = Color.black;
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(20f, 20f, 400f, 30f), Langue.T("Chargement de la sauvegarde…"));
        }

        // L'étape de la suite du tutoriel en cours (« fin » : toutes faites ; null : pas de suite dans la scène).
        static string EtapeSuiteEnCours()
        {
            var etapes = EtapeAvecStanley.SuiteDuTutoriel();
            if (etapes.Count == 0) return null;
            foreach (var etape in etapes)
                if (!etape.Terminee) return etape.name;
            return FinSuite;
        }

        // Passe d'office (comme [F9]) les étapes de la suite d'avant celle sauvegardée, puis laisse celle-ci commencer (depuis son début) :
        // ce qu'elle donne en commençant (argent, inventaire vidé) passe AVANT que la sauvegarde ne remette l'argent et les objets.
        IEnumerator AvancerSuite(string etapeSauvee)
        {
            if (string.IsNullOrEmpty(etapeSauvee)) yield break;
            var etapes = EtapeAvecStanley.SuiteDuTutoriel();
            if (etapes.Count == 0) yield break;
            int cible = etapeSauvee == FinSuite ? etapes.Count : etapes.FindIndex(e => e.name == etapeSauvee);
            if (cible < 0)
            {
                Debug.LogWarning($"Ranch : sauvegarde : l'étape du tutoriel « {etapeSauvee} » n'existe plus dans la scène : la suite repart de sa première étape.");
                yield break;
            }
            for (int i = 0; i < cible; i++)
            {
                var etape = etapes[i];
                float limite = Time.unscaledTime + 10f;
                yield return new WaitUntil(() => etape.EnCours || etape.Terminee || Time.unscaledTime > limite);
                if (!etape.Terminee) etape.PasserMaintenant();
                if (!etape.Terminee)
                {
                    Debug.LogWarning($"Ranch : sauvegarde : l'étape du tutoriel « {etape.name} » n'a pas pu être passée : la suite reprend là.", etape);
                    yield break;
                }
            }
            if (cible < etapes.Count)
            {
                var visee = etapes[cible];
                float limite = Time.unscaledTime + 10f;
                yield return new WaitUntil(() => visee.EnCours || visee.Terminee || Time.unscaledTime > limite);
            }
            Debug.Log($"Ranch : sauvegarde : suite du tutoriel reprise à « {etapeSauvee} » ({cible} étape(s) passée(s)).");
        }

        // AvancerSuite, mais une erreur dans une étape passée d'office est signalée et arrête seulement l'avance (2026-11-17, audit : elle
        // arrêtait toute la reprise, écran noir compris) ; le reste de la sauvegarde est ensuite remis.
        IEnumerator AvancerSuiteSansErreur(string etapeSauvee)
        {
            var avance = AvancerSuite(etapeSauvee);
            while (true)
            {
                object attente;
                try
                {
                    if (!avance.MoveNext()) yield break;
                    attente = avance.Current;
                }
                catch (Exception e)
                {
                    Debug.LogError($"Ranch : sauvegarde : erreur en passant les étapes du tutoriel jusqu'à « {etapeSauvee} » : la suite reprend où elle " +
                                   $"en est, le reste de la sauvegarde est remis quand même. {e}", this);
                    yield break;
                }
                yield return attente;
            }
        }

        void Update()
        {
            var clavier = Keyboard.current;
            if (!prete || clavier == null || !clavier[reglages.toucheSauvegarde].wasPressedThisFrame) return;
            // Une erreur en rassemblant la partie (2026-11-17, audit) : signalée, rien n'est écrit (l'ancienne sauvegarde reste).
            string json;
            try { json = JsonUtility.ToJson(AvecPlaytest(Construire()), true); }
            catch (Exception e)
            {
                Debug.LogError($"Ranch : la partie n'a pas pu être sauvegardée (erreur en la rassemblant ; l'ancienne sauvegarde reste) : {e}", this);
                if (interfaceJeu) interfaceJeu.AfficherMessage("Échec de la sauvegarde (voir la console)");
                return;
            }
            if (Ecrire(json, chemin) && interfaceJeu) interfaceJeu.AfficherMessage("Partie sauvegardée");
        }

#if UNITY_EDITOR
        // L'essai (fenêtre « Fumier : en direct ») : écrit la partie et relance la scène dessus, d'un clic. Faux : pas prête, ou pas écrite.
        public bool EssaiSauverEtRecharger()
        {
            if (!prete || !Ecrire(JsonUtility.ToJson(AvecPlaytest(Construire()), true), chemin)) return false;
            DemanderChargement(chemin);
            Time.timeScale = 1f;
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(SceneManager.GetActiveScene().path, new LoadSceneParameters(LoadSceneMode.Single));
            return true;
        }
#endif

        // Sauvé en conduisant : John est remis à côté de la portière (pas assis dans le vide au rechargement).
        Vector3 PositionJoueurASauver()
        {
            var mains = joueur.GetComponent<Mains>();
            var v = mains ? mains.Vehicule : null;
            if (v) return v.transform.position - v.transform.right * 2.2f + Vector3.up * 0.05f;
            // en selle : à côté de son cheval (il y est sauvé, lui)
            var monture = mains ? mains.Monture : null;
            return monture ? monture.transform.position - monture.transform.right * 1.8f + Vector3.up * 0.05f : joueur.transform.position;
        }

        // ───── Les parties sauvegardées à la main (menu de partie) ─────

        // Sauvegarde la partie sous ce nom dans son propre fichier, avec les statistiques du playtest. Retourne le fichier
        // (null en cas d'échec).
        // « fichierAEcraser » : le fichier d'une sauvegarde existante, remplacée par la partie en cours (l'ancienne reste en .bak).
        public string SauverSous(string nomDeLaPartie, string fichierAEcraser = null)
        {
            Partie partie;
            try { partie = Construire(); }
            catch (Exception e)
            {
                Debug.LogError($"Ranch : la partie « {nomDeLaPartie} » n'a pas pu être sauvegardée (erreur en la rassemblant) : {e}", this);
                return null;
            }
            partie.nom = string.IsNullOrWhiteSpace(nomDeLaPartie) ? "Partie" : nomDeLaPartie.Trim();
            partie.dateSauvegarde = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            AvecPlaytest(partie);
            string dossier = DossierParties(SceneManager.GetActiveScene().name);
            string fichier = !string.IsNullOrEmpty(fichierAEcraser) && File.Exists(fichierAEcraser)
                ? fichierAEcraser
                : Path.Combine(dossier, "partie_" + DateTime.Now.ToString("yyyyMMdd_HHmmss_fff") + ".json");
            try { Directory.CreateDirectory(dossier); }
            catch (Exception e)
            {
                Debug.LogError($"Ranch : dossier des parties impossible à créer ({dossier}) : {e.Message}");
                return null;
            }
            return Ecrire(JsonUtility.ToJson(partie, true), fichier) ? fichier : null;
        }

        // Les statistiques du suivi de partie (temps de jeu, achats, gains) rangées dans la partie : les parties nommées, et depuis le
        // 2026-11-18 la sauvegarde [F5] et celle transmise par le tutoriel (Benjamin : « mes parties, tu vois le temps de jeu ? »).
        static Partie AvecPlaytest(Partie partie)
        {
            var tracker = PlaytestTracker.Instance;
            if (tracker)
            {
                partie.aPlaytest = true;
                partie.playtest = tracker.Instantane();
            }
            return partie;
        }

        // Les parties sauvegardées de cette scène, la plus récente d'abord.
        // EN PREMIER (2026-11-18, Benjamin : « quand je fais F5, la sauvegarde reste, et je peux la charger ») : la sauvegarde [F5] de la
        // scène (la sauvegarde automatique, aussi écrite à la fin du tutoriel), marquée « automatique » (ni écrasée ni supprimée par le menu).
        public static List<ResumePartie> Lister(string scene)
        {
            var liste = new List<ResumePartie>();
            var rapide = ResumeRapide(scene);
            string dossier = DossierParties(scene);
            if (!Directory.Exists(dossier))
            {
                if (rapide != null) liste.Add(rapide);
                return liste;
            }
            ListerParties(dossier, liste);
            if (rapide != null) liste.Insert(0, rapide);
            return liste;
        }

        static ResumePartie ResumeRapide(string scene)
        {
            string fichier = Chemin(scene);
            if (!File.Exists(fichier)) return null;
            try
            {
                var partie = JsonUtility.FromJson<Partie>(File.ReadAllText(fichier));
                if (partie == null) return null;
                return new ResumePartie
                {
                    fichier = fichier, nom = "Sauvegarde rapide [F5]", automatique = true,
                    date = File.GetLastWriteTime(fichier).ToString("yyyy-MM-dd HH:mm:ss"), argent = partie.argent,
                    stats = partie.aPlaytest ? partie.playtest : null,
                };
            }
            catch (Exception) { return null; }
        }

        static void ListerParties(string dossier, List<ResumePartie> liste)
        {
            foreach (var fichier in Directory.GetFiles(dossier, "partie_*.json"))
            {
                try
                {
                    var partie = JsonUtility.FromJson<Partie>(File.ReadAllText(fichier));
                    if (partie == null) continue;
                    liste.Add(new ResumePartie
                    {
                        fichier = fichier, nom = string.IsNullOrEmpty(partie.nom) ? "Partie" : partie.nom,
                        date = partie.dateSauvegarde, argent = partie.argent, stats = partie.aPlaytest ? partie.playtest : null,
                    });
                }
                catch (Exception) { /* un fichier illisible n'apparaît pas dans la liste */ }
            }
            // Le nom du fichier commence par la date : le tri par nom met les plus récentes en premier.
            liste.Sort((a, b) => string.CompareOrdinal(b.fichier, a.fichier));
        }

        public static void Supprimer(string fichier)
        {
            try { File.Delete(fichier); } catch (Exception e) { Debug.LogWarning($"Ranch : partie non supprimée ({e.Message})."); }
        }

        // L'état de la partie, prêt à être écrit.
        Partie Construire()
        {
            var partie = new Partie
            {
                argent = Argent.Solde,
                bilanJournee = Argent.BilanJournee,
                pretRestant = Argent.PretRestant,
                gardeRobeSauvee = true,
                gardeRobe = GardeRobe.Instantane(),
                statutParClan = true,
                statutHill = StatutSocial.ValeurDe(joueur, Clan.Hill),
                statutReed = StatutSocial.ValeurDe(joueur, Clan.Reed),
                statutFox = StatutSocial.ValeurDe(joueur, Clan.Fox),
                renommeeSauvee = true,
                renommee = Renommee.ValeurDe(joueur),
                missionsDuPaquet = Renommee.De(joueur) ? Renommee.De(joueur).MissionsDuPaquet : 0,
                dette = Dette.Instantane(),
                contratFox = ContratFox.Instantane(),
                contratFoxOeufs = ContratFox.InstantaneOeufs(),
                contratFoxDemenagement = ContratFox.InstantaneDemenagement(),
                volReed = VolReed.Instantane(),
                contratReed = ContratReed.Instantane(),
                volsHill = VolsDesHill.Instantane(),
                moteurClans = MoteurClans.Instantane(),
                boucleClans = BoucleClans.Sauver(),
                racketHillLibreA = PatrouilleClan.RacketLibreA,
                commandesOeufs = CommandesOeufs.Sauver(),
                commandesBetes = CommandesBetes.Sauver(),
                commandesChevaux = CommandesChevaux.Sauver(),
                negociations = NegociationCommercant.Sauver(),
                permisVente = BureauDuComte.Sauver(),
                paliersMissionsCoupes = PaliersMissions.Sauver(),
                repereCarte = CarteTelephone.Instantane(),
                repereCarteNom = CarteTelephone.NomRepere,
                messagesRecus = TelephoneJoueur.MessagesRecus(),
                messagesLus = TelephoneJoueur.MessagesLus(),
                tachesCachees = Objectifs.Cachees(),
                etapeSuite = EtapeSuiteEnCours(),
                jour = temps ? temps.Jour : 0,
                heure = temps ? temps.Heure : 0f,
                joueur = PositionJoueurASauver(),
                joueurRotationY = joueur.transform.eulerAngles.y,
                vehiculeJoueurSauve = vehiculeJoueur,
                vehiculeJoueur = vehiculeJoueur ? vehiculeJoueur.transform.position : Vector3.zero,
                vehiculeJoueurRotationY = vehiculeJoueur ? vehiculeJoueur.transform.eulerAngles.y : 0f,
                joueurAuVolant = vehiculeJoueur && joueur.GetComponent<Mains>() && joueur.GetComponent<Mains>().Vehicule == vehiculeJoueur,
                // (la carte principale n'a ni camionnette ni grange : 2026-11-16, sauvegarde de la carte principale)
                camionnette = camionnette ? camionnette.transform.position : Vector3.zero,
                camionnetteRotationY = camionnette ? camionnette.transform.eulerAngles.y : 0f,
                camionnettePlace = camionnette ? camionnette.IndexPlace : -1,
                stock = grange ? SauverLot(grange.Contenu) : null,
                version = QuatreNiveauxDePaturage ? 3 : 2,
                benne = camionnette ? SauverLot(camionnette.Contenu) : null,
            };
            if (quad && quad.gameObject.activeInHierarchy)
            {
                var vehicule = quad.GetComponentInParent<Vehicule>().transform;
                partie.quad = true;
                partie.positionQuad = vehicule.position;
                partie.rotationQuadY = vehicule.eulerAngles.y;
                partie.remorqueQuad = SauverLot(quad.Chargement);
            }
            if (citerne && citerne.gameObject.activeInHierarchy)
            {
                var voiture = citerne.GetComponentInParent<Vehicule>().transform;
                partie.citerne = true;
                partie.positionCiterne = voiture.position;
                partie.rotationCiterneY = voiture.eulerAngles.y;
                partie.eauCiterne = citerne.Eau;
            }
            SauverVehiculesAchetes(partie);
            SauverVehiculesConduits(partie);
            // La disposition du ranch (organisée au PC) : les éléments déplaçables, et les terrains posés.
            foreach (var element in Deplacable.Tous)
            {
                // (un poulailler acheté est sauvé avec les poulaillers : il est recréé ; un coffre posé, avec les coffres)
                var poulailler = element.GetComponent<Poulailler>();
                if (poulailler && poulailler.Rang > 0) continue;
                if (element.GetComponent<CoffrePose>()) continue;
                // un bâtiment acheté (grange, écurie, carrière… : BatimentAchete) : recréé au chargement ; une grange, avec son stock
                var batiment = element.GetComponent<BatimentAchete>();
                if (batiment)
                {
                    var grangeAchetee = element.GetComponentInChildren<Grange>(true);   // (le prefab Grange la porte sur son enfant « Stock »)
                    partie.batimentsAchetes.Add(new BatimentSauve
                    {
                        type = batiment.Type, nom = element.name, position = element.transform.position, rotationY = element.transform.eulerAngles.y,
                        stock = grangeAchetee ? SauverLot(grangeAchetee.Contenu) : null,
                    });
                    continue;
                }
                var paturage = element.GetComponent<Paturage>();
                Vector3 position = element.transform.position;
                float rotationY = element.transform.eulerAngles.y;
                if (paturage && paturage.Achete)
                    partie.terrainsPoses.Add(new TerrainSauve { nom = element.name, niveau = paturage.Niveau, position = position, rotationY = rotationY });
                else
                    partie.elements.Add(new ElementSauve { nom = element.name, position = position, rotationY = rotationY });
            }
            SauverObjets(partie);
            partie.employesSauves = true;
            foreach (var e in Employe.Tous) if (e) partie.employes.Add(e.Sauver());
            partie.employes.AddRange(Employe.SauverLesMorts());
            SauverChevaux(partie);
            partie.memoirePnjSauvee = true;
            partie.memoirePnj = MemoirePnj.ToJson();
            partie.boxEtBarrieresSauves = true;
            foreach (var b in BoxCheval.Tous)
            {
                if (!b) continue;
                partie.box.Add(new BoxSauve
                {
                    chemin = CheminDe(b.transform), position = b.transform.position,
                    foin = b.Manger ? SauverLot(b.Manger.Contenu) : null, ameliorationRatelier = b.Manger ? b.Manger.Amelioration : 0,
                    aBac = b.Bac, eau = b.Bac ? b.Bac.Eau : 0f,
                });
            }
            foreach (var b in Barriere.Toutes)
                if (b) partie.barrieres.Add(new BarriereSauvee { chemin = CheminDe(b.transform), position = b.transform.position, ouverte = b.Ouverte && !b.OuverteParUnEmploye });   // (2026-12-04 : celle d'un salarié est sauvée fermée)
            SauverPoules(partie);
            foreach (var panneau in FindObjectsByType<PanneauTerrain>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (panneau.Achete) partie.terrainsAchetes.Add(panneau.name);
            // (achetés : leur pancarte est cachée, d'où « Include »)
            foreach (var terrain in FindObjectsByType<TerrainAVendre>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (terrain.Achete) partie.terrainsFox.Add(terrain.name);
            // Tous les pâturages, même rangés au stock (inactifs) : le chargement les relit tous aussi.
            foreach (var paturage in FindObjectsByType<Paturage>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                // L'abreuvoir d'origine peut manquer (supprimé à la main dans la scène) : on sauve sans lui.
                var origine = paturage.Abreuvoir;
                var sauve = new PaturageSauve
                {
                    nom = paturage.name, herbe = paturage.Herbe, eau = origine ? origine.Eau : 0f, abreuvoir = origine ? (int)origine.Genre : 0,
                    ratelierAmelioration = paturage.Ratelier ? paturage.Ratelier.Amelioration : 0,
                    ratelier = paturage.Ratelier ? SauverLot(paturage.Ratelier.Contenu) : null,
                    abreuvoirPlace = origine,
                    abreuvoirPosition = origine ? paturage.transform.InverseTransformPoint(origine.transform.position) : Vector3.zero,
                    abreuvoirRotationY = origine ? origine.transform.eulerAngles.y - paturage.transform.eulerAngles.y : 0f,
                };
                foreach (var a in paturage.Abreuvoirs)
                    if (a && a != origine)
                        sauve.abreuvoirsPoses.Add(new AbreuvoirSauve
                        {
                            position = paturage.transform.InverseTransformPoint(a.transform.position),
                            rotationY = a.transform.eulerAngles.y - paturage.transform.eulerAngles.y,
                            eau = a.Eau, amelioration = (int)a.Genre, stock = a.StockCiterne,
                        });
                if (paturage.TryGetComponent<FumierPaturage>(out var fumier) && fumier.Paturage) sauve.fumier = fumier.Sauver();
                if (paturage.TryGetComponent<PaturageCloture>(out var enclos) && enclos.Support)
                {
                    sauve.botteSauvee = true;
                    sauve.botte = enclos.Support.Sauver();
                }
                partie.paturages.Add(sauve);
            }
            foreach (var bac in FindObjectsByType<BacCompost>(FindObjectsSortMode.None)) partie.bacs.Add(bac.Sauver());
            partie.herbeBroutee = HerbeTerrain.Sauver();
            foreach (var tas in FindObjectsByType<Fournisseur>(FindObjectsSortMode.None))
                partie.tas.Add(new TasSauve { nom = tas.name, quantite = tas.Quantite });
            // Les coffres posés (ceux rangés au stock d'une propriété sont ajoutés juste après, avec elle).
            partie.coffresSauves = true;
            foreach (var coffre in CoffrePose.Tous)
                if (coffre) partie.coffres.Add(SauverCoffre(coffre, null));
            foreach (var zone in ZoneRanch.Toutes)
            {
                var sauvee = new ProprieteSauvee
                {
                    nom = zone.name, terrainsEnAttente = new List<int>(zone.TerrainsEnAttente), neufs = new List<bool>(zone.TerrainsNeufs),
                    poulaillersEnAttente = new List<int>(zone.PoulaillersEnAttente),
                    betesEnAttente = new List<ZoneRanch.BeteEnStock>(zone.BetesEnAttente),
                    chevauxEnAttente = new List<ZoneRanch.ChevalEnStock>(zone.ChevauxEnAttente),
                    foinEnAttente = new List<ZoneRanch.FoinEnStock>(zone.FoinEnAttente),
                    objetsEnAttente = new List<ZoneRanch.ObjetEnStock>(zone.ObjetsEnAttente),
                };
                foreach (var fiche in BatimentAchete.Fiches)
                    for (int i = 0; i < zone.BatimentsEnAttente(fiche.type); i++) sauvee.batimentsEnAttente.Add(fiche.type);
                foreach (var element in zone.ElementsEnStock)
                {
                    if (!element) continue;
                    // un coffre posé rangé au stock : recréé puis rangé (plusieurs coffres portent le même nom)
                    var coffre = element.GetComponent<CoffrePose>();
                    if (coffre) partie.coffres.Add(SauverCoffre(coffre, zone.name));
                    else sauvee.elementsEnStock.Add(element.name);
                }
                partie.proprietes.Add(sauvee);
            }
            // Pas les bêtes sauvages : elles ne sont pas au joueur (elles reviennent sur leur territoire au rechargement).
            // Dans l'ordre de leur création (stable d'une sauvegarde à l'autre).
            var lesBetes = new List<Bovin>(Bovin.Toutes);
            lesBetes.Sort((a, b) => a.GetInstanceID().CompareTo(b.GetInstanceID()));
            foreach (var bete in lesBetes)
                if (!bete.Sauvage && (bete.Paturage || bete.AuJoueur))   // le troupeau du joueur (pas les bêtes du marché)
                {
                    // (dans la remorque des Hill : partis avec elle, elle n'est plus à lui ; pas encore partis, elle est sauvée chez elle)
                    int vol = VolsDesHill.SortDe(bete);
                    if (vol == 1) continue;
                    var sauvee = bete.Sauver();
                    if (vol == 2 && bete.Paturage) sauvee.position = bete.Paturage.PointAleatoire();
                    if (bete.GetComponent<BeteSauvage>()) sauvee.cheminSauvage = CheminDe(bete.transform);
                    partie.betes.Add(sauvee);
                }
            return partie;
        }

        // Écrit d'abord un fichier temporaire, puis le met à la place de l'ancien (gardé en .bak) :
        // un arrêt pendant l'écriture ne laisse jamais une sauvegarde tronquée. Faux en cas d'échec.
        bool Ecrire(string json, string fichier)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            // la fenêtre de debug [F8] a changé la partie : rien n'est écrit (2026-11-29, Benjamin : « ça ne doit pas compter dans la
            // sauvegarde, c'est juste pour débuguer ») ; l'ancienne sauvegarde reste
            // (2026-12-08) sauf sur la carte de debug (ScenesRanch.CarteDebug) : là, on sauve ce qu'on a fait en debug
            if (DebugJeu.BloqueLaSauvegarde)
            {
                Debug.LogWarning("Ranch : sauvegarde refusée : la fenêtre de debug [F8] a été utilisée pendant ce Play (rien n'est écrit, l'ancienne sauvegarde reste).", this);
                if (interfaceJeu) interfaceJeu.AfficherMessage("Sauvegarde bloquée : debug utilisé");
                return false;
            }
#endif
            string temporaire = fichier + ".tmp";
            try
            {
                File.WriteAllText(temporaire, json);
                if (File.Exists(fichier)) File.Replace(temporaire, fichier, fichier + ".bak");
                else File.Move(temporaire, fichier);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError($"Ranch : la partie n'a pas pu être sauvegardée ({fichier}) : {e.Message}");
                if (interfaceJeu) interfaceJeu.AfficherMessage("Échec de la sauvegarde (voir la console)");
                return false;
            }
        }

        // Les réglages n'ont plus que quatre niveaux de pâturage (la migration « Supprimer le 18 × 14 m » est jouée).
        static bool QuatreNiveauxDePaturage => ReglagesRanch.Charges && ReglagesRanch.Charges.niveauxTerrain.Length <= 4;

        // Une partie d'avant (cinq niveaux) : les anciens niveaux 3, 4 et 5 sont 2, 3 et 4 (les mêmes tailles) ; un ancien niveau 2 (18 × 14 m,
        // supprimé) devient le nouveau niveau 2 (20 × 16 m). Posés, en attente dans une propriété, ou dans l'inventaire.
        static void ConvertirNiveauxDePaturage(Partie partie)
        {
            if (partie.version >= 3 || !QuatreNiveauxDePaturage) return;
            static int Nouveau(int niveau) => niveau >= 3 ? niveau - 1 : niveau;
            foreach (var t in partie.terrainsPoses) t.niveau = Nouveau(t.niveau);
            foreach (var p in partie.proprietes)
                for (int i = 0; i < p.terrainsEnAttente.Count; i++) p.terrainsEnAttente[i] = Nouveau(p.terrainsEnAttente[i]);
            for (int i = 0; i < partie.inventaire.Count; i++) partie.inventaire[i] = Nouveau(partie.inventaire[i]);
            foreach (var o in partie.objets) if (o.type == nameof(TypeObjet.Terrain)) o.niveau = Nouveau(o.niveau);
        }

        // Null si le fichier est illisible : il est gardé à côté (.illisible) et rien n'est restauré.
        static Partie Lire(string fichier)
        {
            try
            {
                var partie = JsonUtility.FromJson<Partie>(File.ReadAllText(fichier));
                if (partie == null) throw new Exception("fichier vide");
                ConvertirNiveauxDePaturage(partie);
                return partie;
            }
            catch (Exception e)
            {
                Debug.LogError($"Ranch : sauvegarde illisible ({fichier}) : {e.Message}. Elle est gardée en .illisible, la partie repart de la scène.");
                try { File.Copy(fichier, fichier + ".illisible", true); } catch (Exception) { }
                return null;
            }
        }

        void Appliquer(Partie partie, string fichier)
        {
            try
            {
                Restaurer(partie);
            }
            catch (Exception e)
            {
                // Lu mais pas restauré jusqu'au bout : la partie est peut-être à moitié chargée, on le dit clairement.
                Debug.LogError($"Ranch : erreur pendant le chargement de la sauvegarde ({fichier}), la partie est peut-être " +
                               $"incomplète : {e}");
                if (interfaceJeu) interfaceJeu.AfficherMessage("Sauvegarde chargée en partie (voir la console)");
            }
        }

        void Restaurer(Partie partie)
        {
            Argent.Restaurer(partie.argent, partie.bilanJournee, partie.pretRestant);
            // La garde-robe de la partie ; une ancienne sauvegarde n'en a pas : l'ancien fichier global, s'il existe.
            if (partie.gardeRobeSauvee) GardeRobe.Restaurer(partie.gardeRobe);
            else GardeRobe.RestaurerAncienFichier();
            var statut = partie.statutParClan ? StatutSocial.De(joueur) : null;
            if (statut)
            {
                statut.Poser(Clan.Hill, partie.statutHill);
                statut.Poser(Clan.Reed, partie.statutReed);
                statut.Poser(Clan.Fox, partie.statutFox);
            }
            var renommee = partie.renommeeSauvee ? Renommee.De(joueur) : null;
            if (renommee) { renommee.Poser(partie.renommee); renommee.PoserPaquet(partie.missionsDuPaquet); }
            if (temps && partie.jour > 0) temps.Restaurer(partie.jour, partie.heure);
            // après l'horloge : une sauvegarde d'avant la dette la fait commencer à la semaine du jour sauvé
            Dette.Restaurer(partie.dette);
            ContratFox.Restaurer(partie.contratFox);
            ContratFox.RestaurerOeufs(partie.contratFoxOeufs);
            ContratFox.RestaurerDemenagement(partie.contratFoxDemenagement);
            ContratReed.Restaurer(partie.contratReed);   // (avant la voiture : elle fait partie du contrat)
            VolReed.Restaurer(partie.volReed);
            VolsDesHill.Restaurer(partie.volsHill);
            MoteurClans.Restaurer(partie.moteurClans);
            BoucleClans.Restaurer(partie.boucleClans);
            PatrouilleClan.RacketLibreA = partie.racketHillLibreA;
            CommandesOeufs.Restaurer(partie.commandesOeufs);
            CommandesBetes.Restaurer(partie.commandesBetes);
            CommandesChevaux.Restaurer(partie.commandesChevaux);
            BureauDuComte.Restaurer(partie.permisVente);
            PaliersMissions.Restaurer(partie.paliersMissionsCoupes);
            CarteTelephone.Restaurer(partie.repereCarte, partie.repereCarteNom);
            TelephoneJoueur.Restaurer(partie.messagesRecus, partie.messagesLus);
            NegociationCommercant.Restaurer(partie.negociations);   // (après l'horloge et les messages)
            Objectifs.RestaurerCachees(partie.tachesCachees);

            // Les terrains achetés à leur pancarte (d'ordinaire déjà achetés par les étapes du tutoriel passées) : clôture et maison
            // posées, AVANT la disposition (la maison livrée peut avoir été déplacée au PC).
            if (partie.terrainsAchetes != null)
                foreach (var panneau in FindObjectsByType<PanneauTerrain>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    if (!panneau.Achete && partie.terrainsAchetes.Contains(panneau.name)) panneau.AcheterGratuitement();
            // Les terrains achetés à l'agence des Fox : remis achetés, sans payer (ProprietesJoueur les retrouve comme lieux de livraison).
            if (partie.terrainsFox != null && partie.terrainsFox.Count > 0)
                foreach (var terrain in FindObjectsByType<TerrainAVendre>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    if (!terrain.Achete && partie.terrainsFox.Contains(terrain.name)) terrain.Acheter();
            // La disposition d'abord (elle emmène ce qu'elle contient), puis le reste à sa place.
            foreach (var sauve in partie.elements)
                foreach (var element in Deplacable.Tous)
                    if (element.name == sauve.nom)
                    {
                        element.Poser(sauve.position, sauve.rotationY);
                        break;
                    }
            // (Propriete non reliée : cherchée dans la scène, comme pour les poulaillers)
            // (2026-11-29 : sinon les modèles de ReglagesRanch.modelesTerrain, Propriete.ModeleDeTerrain : la carte principale n'a pas de Propriete)
            var proprieteModeles = propriete ? propriete : FindAnyObjectByType<Propriete>();
            foreach (var sauve in partie.terrainsPoses)
            {
                var modeleTerrain = Propriete.ModeleDeTerrain(sauve.niveau, proprieteModeles);
                if (!modeleTerrain)
                {
                    Debug.LogWarning($"Ranch : sauvegarde : pas de modèle pour recréer le pâturage « {sauve.nom} » (ni Propriete dans la scène, ni ReglagesRanch.modelesTerrain).", this);
                    continue;
                }
                var terrain = Instantiate(modeleTerrain, sauve.position, Quaternion.Euler(0f, sauve.rotationY, 0f));
                terrain.name = sauve.nom;
                terrain.MarquerAchete();
                terrain.SuivreLeRelief();   // (tout de suite : la fourche sauvée va retrouver ses chevilles)
            }
            // Les bâtiments achetés (grange, écurie, carrière… : BatimentAchete) : recréés à leur place (avant les chevaux, qui retrouvent leur
            // box) ; une grange, avec son stock.
            var reglagesBatiments = reglages ? reglages : ReglagesRanch.Charges;
            foreach (var sauve in BatimentsAchetes(partie))
            {
                if (sauve.type == TypeBatiment.SupportFoin) continue;   // (compris dans le pâturage)
                var batiment = BatimentAchete.Creer(sauve.type, reglagesBatiments, sauve.position, Quaternion.Euler(0f, sauve.rotationY, 0f), sauve.nom);
                if (!batiment)
                {
                    Debug.LogWarning($"Ranch : sauvegarde : pas de modèle pour le bâtiment acheté « {sauve.nom} » ({sauve.type} : ReglagesRanch) : non recréé.", this);
                    continue;
                }
                var grangeRecreee = batiment.GetComponentInChildren<Grange>(true);
                if (grangeRecreee) RestaurerLot(grangeRecreee.Contenu, sauve.stock);
            }
            // Plusieurs zones du même nom (2026-11-18 : 14 « Zone de ton terrain » en double dans la carte ; chaque ligne sauvée était
            // appliquée à TOUTES, la dernière, vide, effaçait le poulailler acheté) : les lignes d'un même nom sont réunies et vont dans la
            // vraie zone (ZoneRanch.Principale : celle du PC) ; les doublons sont vidés.
            var parNom = new Dictionary<string, ProprieteSauvee>();
            foreach (var sauvee in partie.proprietes)
            {
                if (sauvee == null || string.IsNullOrEmpty(sauvee.nom)) continue;
                if (!parNom.TryGetValue(sauvee.nom, out var reunie))
                    parNom[sauvee.nom] = reunie = new ProprieteSauvee { nom = sauvee.nom };
                reunie.neufs.AddRange(sauvee.Neufs());
                reunie.terrainsEnAttente.AddRange(sauvee.terrainsEnAttente);
                reunie.poulaillersEnAttente.AddRange(sauvee.poulaillersEnAttente);
                reunie.batimentsEnAttente.AddRange(BatimentsEnAttente(sauvee));
                if (sauvee.betesEnAttente != null) reunie.betesEnAttente.AddRange(sauvee.betesEnAttente);
                if (sauvee.chevauxEnAttente != null) reunie.chevauxEnAttente.AddRange(sauvee.chevauxEnAttente);
                if (sauvee.foinEnAttente != null) reunie.foinEnAttente.AddRange(sauvee.foinEnAttente);
                if (sauvee.objetsEnAttente != null) reunie.objetsEnAttente.AddRange(sauvee.objetsEnAttente);
                foreach (var e in sauvee.elementsEnStock) if (!reunie.elementsEnStock.Contains(e)) reunie.elementsEnStock.Add(e);
            }
            foreach (var sauvee in parNom.Values)
            {
                var zone = ZoneRanch.Principale(sauvee.nom);
                if (!zone) continue;
                foreach (var autre in ZoneRanch.Toutes)
                    if (autre && autre != zone && autre.name == sauvee.nom)
                    {
                        autre.RestaurerTerrains(System.Array.Empty<int>(), System.Array.Empty<bool>());
                        if (partie.poulesSauvees) autre.RestaurerPoulaillers(System.Array.Empty<int>());
                        autre.RestaurerBatiments(null);
                        autre.RestaurerBetes(null);
                        autre.RestaurerChevaux(null);
                        autre.RestaurerFoin(null);
                        autre.RestaurerObjets(null);
                    }
                zone.RestaurerTerrains(sauvee.terrainsEnAttente, sauvee.Neufs());
                if (partie.poulesSauvees) zone.RestaurerPoulaillers(sauvee.poulaillersEnAttente);
                zone.RestaurerBatiments(sauvee.batimentsEnAttente);
                zone.RestaurerBetes(sauvee.betesEnAttente);
                zone.RestaurerChevaux(sauvee.chevauxEnAttente);
                zone.RestaurerFoin(sauvee.foinEnAttente);
                zone.RestaurerObjets(sauvee.objetsEnAttente);
                foreach (var element in FindObjectsByType<Deplacable>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    if (sauvee.elementsEnStock.Contains(element.name)) zone.Stocker(element);
            }

            // À l'arrivée depuis le tutoriel, c'est ArriveeApresTutoriel qui place John (devant son terrain), après ce chargement ; s'il l'a
            // déjà placé (reprise plus longue que son attente : 2026-11-17, relecture), on n'y touche pas non plus.
            bool arriveePlaceJohn = ArriveeApresTutoriel.VaPlacerJohn || ArriveeApresTutoriel.JohnPlace;
            if (arriveePlaceJohn)
                Debug.Log("Ranch : sauvegarde : arrivée depuis le tutoriel : John n'est pas replacé ici (ArriveeApresTutoriel le pose devant son terrain).", this);
            else
            {
                var corpsJoueur = joueur.GetComponent<CharacterController>();
                if (corpsJoueur) corpsJoueur.enabled = false;
                joueur.transform.SetPositionAndRotation(partie.joueur, Quaternion.Euler(0f, partie.joueurRotationY, 0f));
                if (corpsJoueur) corpsJoueur.enabled = true;
            }
            if (camionnette)
            {
                camionnette.Restaurer(partie.camionnette, Quaternion.Euler(0f, partie.camionnetteRotationY, 0f), partie.camionnettePlace);
                RestaurerLot(camionnette.Contenu, partie.benne);
            }
            if (grange) RestaurerLot(grange.Contenu, partie.stock);
            if (partie.version >= 2) RestaurerObjets(partie);
            else RestaurerObjetsAncienFormat(partie);
            if (vehiculeJoueur && partie.vehiculeJoueurSauve)
            {
                vehiculeJoueur.Restaurer(partie.vehiculeJoueur, Quaternion.Euler(0f, partie.vehiculeJoueurRotationY, 0f), -1);
                if (partie.joueurAuVolant && !arriveePlaceJohn && joueur.GetComponent<Mains>()) vehiculeJoueur.MettreAuVolant(joueur.GetComponent<Mains>());
            }
            if (quad && partie.quad)
            {
                var vehicule = quad.GetComponentInParent<Vehicule>(true);
                vehicule.gameObject.SetActive(true);
                vehicule.Restaurer(partie.positionQuad, Quaternion.Euler(0f, partie.rotationQuadY, 0f), -1);
                RestaurerLot(quad.Chargement, partie.remorqueQuad);
            }
            if (citerne && partie.citerne)
            {
                var voiture = citerne.GetComponentInParent<Vehicule>(true);
                voiture.gameObject.SetActive(true);
                voiture.Restaurer(partie.positionCiterne, Quaternion.Euler(0f, partie.rotationCiterneY, 0f), -1);
                citerne.Restaurer(partie.eauCiterne);
            }
            RestaurerVehiculesAchetes(partie);
            RestaurerVehiculesConduits(partie, arriveePlaceJohn);

            var pose = FindAnyObjectByType<PoseObjets>();
            var paturages = new Dictionary<string, Paturage>();
            foreach (var paturage in FindObjectsByType<Paturage>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                paturages[paturage.name] = paturage;
            foreach (var sauve in partie.paturages)
            {
                if (!paturages.TryGetValue(sauve.nom, out var paturage)) continue;
                paturage.RestaurerHerbe(sauve.herbe);
                if (paturage.Abreuvoir)
                {
                    // (2026-12-22) à la clôture, il garde sa place : une partie d'avant le remettrait au milieu du pré, un trou dans la clôture
                    if (sauve.abreuvoirPlace && !paturage.GetComponent<PaturageCloture>())
                        paturage.Abreuvoir.transform.SetPositionAndRotation(paturage.transform.TransformPoint(sauve.abreuvoirPosition),
                            Quaternion.Euler(0f, paturage.transform.eulerAngles.y + sauve.abreuvoirRotationY, 0f));
                    paturage.Abreuvoir.Restaurer(sauve.eau);
                }
                foreach (var a in sauve.abreuvoirsPoses)
                    pose?.AjouterAbreuvoir(paturage, (GenreAbreuvoir)Mathf.Clamp(a.amelioration, 0, 2), paturage.transform.TransformPoint(a.position),
                        Quaternion.Euler(0f, paturage.transform.eulerAngles.y + a.rotationY, 0f), a.eau, a.stock);
                if (paturage.Ratelier)
                {
                    paturage.Ratelier.RestaurerAmelioration(sauve.ratelierAmelioration);
                    RestaurerLot(paturage.Ratelier.Contenu, sauve.ratelier);
                }
                if (paturage.TryGetComponent<FumierPaturage>(out var fumier)) fumier.Restaurer(sauve.fumier, NourritureNommee);
                if (paturage.TryGetComponent<PaturageCloture>(out var enclos) && enclos.Support)
                {
                    // (une partie d'avant : comme s'il venait de l'acheter)
                    if (!sauve.botteSauvee) enclos.Garnir(true);
                    else enclos.Support.Restaurer(sauve.botte, sauve.botte != null && !string.IsNullOrEmpty(sauve.botte.foin) ? NourritureNommee(sauve.botte.foin) : null);
                }
            }
            foreach (var bac in FindObjectsByType<BacCompost>(FindObjectsSortMode.None))
                foreach (var e in partie.bacs)
                    if ((e.position - bac.transform.position).sqrMagnitude < 1f) { bac.Restaurer(e); break; }
            RestaurerPoules(partie);
            // (après les poulaillers : un coffre se recale contre le grillage du sien, même acheté)
            RestaurerCoffres(partie);
            // (après les coffres posés et les poulaillers : leurs rangements existent)
            RestaurerStockages(partie);
            RemettreLesPoulesDansLesCoffres();
            if (partie.memoirePnjSauvee) MemoirePnj.DepuisJson(partie.memoirePnj);
            StartCoroutine(RestaurerApres(partie));
            HerbeTerrain.RestaurerBroutage(partie.herbeBroutee);
            foreach (var tas in FindObjectsByType<Fournisseur>(FindObjectsSortMode.None))
                foreach (var sauve in partie.tas)
                    if (sauve.nom == tas.name) tas.Restaurer(sauve.quantite);

            // Le troupeau de départ est remplacé par celui de la sauvegarde (les bêtes sauvages de la scène restent).
            // (seulement les bêtes de ses pâturages : la carte principale a d'autres bovins, au marché par exemple)
            if (modele)
                foreach (var bete in Bovin.Toutes)
                    if (!bete.Sauvage && (bete.Paturage || bete.AuJoueur)) Destroy(bete.gameObject);
            // les bêtes sauvages de la scène, par leur chemin (une apprivoisée sauvée est reprise d'elles)
            var sauvagesDeLaScene = new Dictionary<string, Bovin>();
            foreach (var bete in Bovin.Toutes)
                if (bete && bete.Sauvage && bete.GetComponent<BeteSauvage>()) sauvagesDeLaScene[CheminDe(bete.transform)] = bete;
            int prochainNumero = 0;
            foreach (var sauvee in partie.betes)
            {
                if (!modele) continue;
                // sans pâturage (pas encore posé, ou plus là) : elle est reprise quand même, là où elle était
                paturages.TryGetValue(sauvee.paturage ?? "", out var paturage);
                Bovin bete;
                if (!string.IsNullOrEmpty(sauvee.cheminSauvage) && sauvagesDeLaScene.TryGetValue(sauvee.cheminSauvage, out var sauvage) && sauvage)
                {
                    // la bête apprivoisée : une copie de la sauvage de la scène (son modèle à elle), qui n'est plus sauvage ; l'originale s'en va
                    sauvagesDeLaScene.Remove(sauvee.cheminSauvage);
                    bete = Instantiate(sauvage, sauvee.position, Quaternion.Euler(0f, sauvee.rotationY, 0f));
                    bete.name = sauvage.name;
                    bete.GetComponent<BeteSauvage>().PoserSauvage(false);
                    Destroy(sauvage.gameObject);
                }
                else
                {
                    // Le prefab du bon sexe (Vache ou Taureau, avec ses réglages), sinon le prefab Bovin.
                    var prefab = modele.ModelePour((Bovin.Sexe)sauvee.sexe) ?? modele;
                    bete = Instantiate(prefab, sauvee.position, Quaternion.Euler(0f, sauvee.rotationY, 0f));
                }
                bete.PreparerRestauration(sauvee, paturage);
                prochainNumero = Mathf.Max(prochainNumero, sauvee.numero + 1);
            }
            Paturage.ReprendreNumeros(prochainNumero);
        }

        // Ancien format (version 1) : un seul seau et une seule brouette (améliorés sur place), terrains dans le pick-up.
        void RestaurerObjetsAncienFormat(Partie partie)
        {
            if (brouette)
            {
                RestaurerLot(brouette.Contenu, partie.brouette);
                if (partie.brouetteMoyenne) brouette.PasserAMoyenne();
            }
            // (l'ancien seau « amélioré » en bonbonne : une bonbonne de plus dans l'inventaire)
            var inventaireJoueur = joueur.GetComponent<Mains>().Inventaire;
            if (partie.bonbonne) inventaireJoueur.Ajouter(inventaireJoueur.NouveauRecipient(TypeObjet.Bonbonne));
            foreach (int niveau in partie.inventaire) EnvoyerTerrainAuRanch(niveau);
        }

        // Les employés, une image après le reste : ce que la scène avait au départ est alors vraiment détruit, leurs lieux de travail sont les
        // bons. Chacun retrouvé par son chemin (puis son nom).
        IEnumerator RestaurerApres(Partie partie)
        {
            yield return null;
            if (partie.employesSauves) Employe.RestaurerTous(partie.employes);
            if (partie.chevauxSauves) RestaurerChevaux(partie);
            if (partie.boxEtBarrieresSauves) RestaurerBoxEtBarrieres(partie);
        }

        void RestaurerBoxEtBarrieres(Partie partie)
        {
            foreach (var s in partie.box)
            {
                BoxCheval box = null;
                float meilleure = 3f;
                foreach (var b in BoxCheval.Tous)
                {
                    if (!b) continue;
                    float d = Vector3.Distance(b.transform.position, s.position);
                    if (d < meilleure && (CheminDe(b.transform) == s.chemin || d < 0.5f)) { meilleure = d; box = b; }
                }
                if (!box) continue;
                if (box.Manger)
                {
                    box.Manger.RestaurerAmelioration(s.ameliorationRatelier);
                    RestaurerLot(box.Manger.Contenu, s.foin);
                }
                if (box.Bac && s.aBac) box.Bac.Restaurer(s.eau);
            }
            foreach (var s in partie.barrieres)
            {
                Barriere barriere = null;
                float meilleure = 0.75f;
                foreach (var b in Barriere.Toutes)
                {
                    if (!b) continue;
                    float d = Vector3.Distance(b.transform.position, s.position);
                    if (d < meilleure) { meilleure = d; barriere = b; }
                }
                if (!barriere || barriere.Ouverte == s.ouverte) continue;
                if (s.ouverte) barriere.Ouvrir();
                else barriere.Fermer();
            }
        }

        // Le lasso prêté par une séance « Tenir la corde » : il n'est pas au joueur (la séance reprise en donne un).
        static bool LassoDeSeance(IObjetInventaire objet)
        {
            if (!(objet is Lasso)) return false;
            foreach (var c in FindObjectsByType<Cheval>(FindObjectsSortMode.None))
                if (c && c.SeanceCorde != null && c.SeanceCorde.Prete(objet)) return true;
            return false;
        }

        // ───── Les chevaux (2026-11-26) ─────

        // La clé d'un équipement de la scène : sa place de départ (son support) et son nom.
        string CleDepart(ObjetTenu o) =>
            o && equipementsDeDepart.TryGetValue(o, out var place) ? $"{(place.parent ? CheminDe(place.parent) : "")}/{o.name}" : null;

        // Les chevaux DE LA SCÈNE vendus pendant la partie (audit 2026-12-02 : un cheval vendu, de départ ou capturé, revenait au chargement à
        // son état de départ ; les chevaux achetés, eux, ne sont simplement plus dans la sauvegarde).
        static readonly List<string> chevauxVendus = new List<string>();

        public static void NoterChevalVendu(Cheval c)
        {
            if (c && !c.Achete) chevauxVendus.Add($"{CheminDe(c.transform)}|{c.name}");
        }

        void SauverChevaux(Partie partie)
        {
            partie.chevauxSauves = true;
            partie.chevauxVendus.AddRange(chevauxVendus);
            foreach (var c in FindObjectsByType<Cheval>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (!c) continue;
                var s = c.Sauver();
                if (c.SelleSurLeDos) s.selle = CleDepart(c.SelleSurLeDos) is string cle ? "depart:" + cle : "achetee";
                partie.chevaux.Add(s);
            }
            // un équipement de la scène qui n'est ni à sa place, ni en main, ni rangé, ni posé : il est sur un cheval (le licol)
            var inventaireJoueur = joueur.GetComponent<Mains>().Inventaire;
            var ranges = new HashSet<IObjetInventaire>();
            foreach (var s in Stockage.Tous)
                if (s) for (int i = 0; i < s.NombreCases; i++) if (s.Case(i) != null) ranges.Add(s.Case(i));
            foreach (var o in equipementsDeDepart.Keys)
                if (o && !o.gameObject.activeSelf && !inventaireJoueur.Contient(o) && !ranges.Contains(o) && !(o is Selle selle && selle.Porteur))
                    partie.equipementsCaches.Add(CleDepart(o));
        }

        void RestaurerChevaux(Partie partie)
        {
            var inventaireJoueur = joueur.GetComponent<Mains>().Inventaire;
            foreach (var cle in partie.equipementsCaches)
                foreach (var o in equipementsDeDepart.Keys)
                    if (o && CleDepart(o) == cle) o.Ranger();
            var libres = new List<Cheval>(FindObjectsByType<Cheval>(FindObjectsInactive.Exclude, FindObjectsSortMode.None));
            foreach (var s in partie.chevaux)
            {
                var c = libres.Find(x => x && x.name == s.nom && CheminDe(x.transform) == s.chemin);
                if (!c)
                {
                    float meilleure = float.MaxValue;
                    foreach (var x in libres)
                        if (x && x.name == s.nom && Vector3.Distance(x.transform.position, s.position) < meilleure) { meilleure = Vector3.Distance(x.transform.position, s.position); c = x; }
                }
                // (2026-12-02) un cheval ACHETÉ n'est pas dans la scène : recréé avec le modèle des réglages
                if (!c && s.achete)
                {
                    var modeleCheval = reglages ? reglages.modeleCheval : ReglagesRanch.Charges ? ReglagesRanch.Charges.modeleCheval : null;
                    if (modeleCheval)
                    {
                        c = Instantiate(modeleCheval, s.position, Quaternion.Euler(0f, s.rotationY, 0f));
                        c.name = s.nom;
                        c.MarquerAchete((RaceCheval)s.race);
                    }
                }
                if (!c) { Debug.LogWarning($"Ranch : sauvegarde : le cheval « {s.nom} » n'est plus dans la scène.", this); continue; }
                libres.Remove(c);
                try
                {
                    c.Restaurer(s);
                    // le licol (comme le débogage du cheval : la pièce du prefab Licol)
                    var equipement = c.GetComponent<EquipementCheval>();
                    if (s.licol && !(equipement && equipement.Porte(Cheval.NomPieceLicol)) && inventaireJoueur.Nouveau(TypeObjet.Licol) is Licol licol)
                    {
                        if (!equipement) equipement = c.gameObject.AddComponent<EquipementCheval>();
                        if (licol.PieceSurLeCheval) equipement.Equiper(licol.PieceSurLeCheval);
                        Destroy(licol.gameObject);
                    }
                    else if (!s.licol && equipement && equipement.Porte(Cheval.NomPieceLicol)) equipement.Retirer(Cheval.NomPieceLicol);
                    // la selle : celle de la scène (prise sur son support), ou une achetée (refaite)
                    if (!c.EstSelle && !string.IsNullOrEmpty(s.selle))
                    {
                        Selle selle = null;
                        if (s.selle.StartsWith("depart:"))
                            foreach (var o in equipementsDeDepart.Keys) if (o is Selle x && CleDepart(x) == s.selle.Substring(7)) selle = x;
                        if (!selle) selle = inventaireJoueur.Nouveau(TypeObjet.Selle) as Selle;
                        if (selle) c.PoserSelle(selle);
                    }
                    // la séance d'éducation en cours reprend
                    var education = c.GetComponent<EducationCheval>();
                    if (education) education.ReprendreSeance(s, joueur.GetComponent<Mains>());
                }
                catch (Exception erreur) { Debug.LogError($"Ranch : sauvegarde : le cheval « {s.nom} » n'est repris qu'en partie : {erreur}", c); }
            }
            // les chevaux de la scène vendus : retirés (parmi ceux que la sauvegarde n'a pas repris ; par leur chemin, sinon leur nom)
            chevauxVendus.Clear();
            if (partie.chevauxVendus != null) chevauxVendus.AddRange(partie.chevauxVendus);
            foreach (var cle in chevauxVendus)
            {
                int barre = cle.LastIndexOf('|');
                if (barre < 0) continue;
                string cheminVendu = cle.Substring(0, barre), nomVendu = cle.Substring(barre + 1);
                var vendu = libres.Find(x => x && x.name == nomVendu && CheminDe(x.transform) == cheminVendu) ?? libres.Find(x => x && x.name == nomVendu);
                if (!vendu) continue;
                libres.Remove(vendu);
                Debug.Log($"Ranch : sauvegarde : « {vendu.name} » a été vendu : retiré de la scène.", this);
                Destroy(vendu.gameObject);
            }
        }

        // Les objets du joueur : ceux de l'inventaire (par case), puis les seaux posés et les brouettes laissées dans le monde.
        void SauverObjets(Partie partie)
        {
            var inventaireJoueur = joueur.GetComponent<Mains>().Inventaire;
            partie.caseEnMain = inventaireJoueur.CaseASauver;   // (au volant : la case rangée en montant)
            for (int i = 0; i < InventaireJoueur.NombreCases; i++)
            {
                var objet = inventaireJoueur.Cases[i];
                // Le tuyau d'arrosage n'est pas sauvegardé (ni les chevaux) : il reviendra à son poste. La selle, la brosse, le licol et la
                // longe de la scène non plus (ils reviendront à leur place) ; ceux achetés, si (recréés au chargement).
                if (objet == null || objet is TuyauArrosage || EstEquipementDeDepart(objet) || LassoDeSeance(objet)) continue;
                partie.objets.Add(SauverObjet(objet, i));
            }
            // Les selles, brosses, licols et longes ACHETÉS, posés dans le monde (pas sur un cheval : les chevaux ne sont pas sauvés).
            foreach (var o in FindObjectsByType<ObjetTenu>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                if (o && EstEquipementCheval(o.Type) && !equipementsDeDepart.ContainsKey(o) && o.EstPose && !inventaireJoueur.Contient(o) && !DansUnRangement(o)
                    && !(o is Selle selle && selle.Porteur))   // (une longe lâchée, encore au licol : sauvée là, détachée au chargement)
                    partie.objets.Add(SauverObjet(o, -1));
            partie.equipementsSauves = true;
            // ce que portent les employés (2026-11-25 : c'était perdu) : pas ici, voir SauverObjetsPortes
            var portes = new HashSet<IObjetInventaire>();
            foreach (var e in Employe.Tous)
                if (e) foreach (var (o, _) in e.ObjetsPortes()) portes.Add(o);
            // (2026-12-03, Benjamin : « les paniers que j'avais mis dans la benne du pick-up sont tous sur la carte, et je peux les doubler ») :
            // ce qui est dans un RANGEMENT est sauvé avec lui (SauverStockages), jamais aussi comme posé dans le monde. Un coffre de véhicule
            // MONTRE ses objets (actifs, pas en main : « posés » pour EstPose) : ils étaient sauvés deux fois.
            foreach (var st in Stockage.Tous)
                if (st) for (int i = 0; i < st.NombreCases; i++) if (st.Case(i) != null) portes.Add(st.Case(i));
            foreach (var r in Recipient.Tous)
                if (r.EstPose && !portes.Contains(r)) partie.objets.Add(SauverObjet(r, -1));
            foreach (var b in Brouette.Toutes)
                if (b.gameObject.activeSelf && !inventaireJoueur.Contient(b) && !portes.Contains(b)) partie.objets.Add(SauverObjet(b, -1));
            foreach (var p in Panier.Tous)
                if (p.EstPose && !portes.Contains(p)) partie.objets.Add(SauverObjet(p, -1));
            foreach (var s in SacGraines.Tous)
                if (s.EstPose && !portes.Contains(s)) partie.objets.Add(SauverObjet(s, -1));
            foreach (var c in Cigarette.Toutes)
                if (c.EstPose && !portes.Contains(c)) partie.objets.Add(SauverObjet(c, -1));
            foreach (var l in Lasso.Tous)
                if (l.EstPose && !portes.Contains(l)) partie.objets.Add(SauverObjet(l, -1));
            foreach (var p in Pistolet.Tous)
                if (p && p.EstPose && !portes.Contains(p)) partie.objets.Add(SauverObjet(p, -1));
            partie.paniersSauves = partie.sacsSauves = partie.cigarettesSauvees = partie.lassosSauves = partie.pistoletsSauves = partie.fourchesSauvees = true;
            foreach (var f in Fourche.Toutes)
                if (f && f.EstPose && !portes.Contains(f)) partie.objets.Add(SauverObjet(f, -1));
            partie.fersSauves = true;
            foreach (var f in FerAMarquer.Tous)
                if (f && f.EstPose && !portes.Contains(f)) partie.objets.Add(SauverObjet(f, -1));
            SauverStockages(partie);
            SauverObjetsPortes(partie);
        }

        // Dans un rangement (sauvé avec lui) : jamais aussi comme posé dans le monde (2026-12-03, la benne du pick-up).
        static bool DansUnRangement(IObjetInventaire objet)
        {
            foreach (var st in Stockage.Tous)
                if (st) for (int i = 0; i < st.NombreCases; i++) if (st.Case(i) == objet) return true;
            return false;
        }

        // Ce que porte un employé est sauvé dans le rangement où il l'a pris, s'il y a une case libre ; sinon au sol, à ses pieds.
        void SauverObjetsPortes(Partie partie)
        {
            var prises = new HashSet<(Stockage, int)>();
            foreach (var e in Employe.Tous)
            {
                if (!e) continue;
                float cote = 0.6f;
                foreach (var (o, rangement) in e.ObjetsPortes())
                {
                    int libre = -1;
                    for (int i = 0; rangement && libre < 0 && i < rangement.NombreCases; i++)
                        if (rangement.Case(i) == null && prises.Add((rangement, i))) libre = i;
                    if (libre >= 0)
                    {
                        string cheminRangement = CheminDe(rangement.transform);
                        var position = rangement.transform.position;
                        var sauve = partie.stockages.Find(s => s.chemin == cheminRangement && s.position == position);
                        if (sauve == null) partie.stockages.Add(sauve = new StockageSauve { chemin = cheminRangement, position = position });
                        sauve.objets.Add(SauverObjet(o, libre));
                        continue;
                    }
                    var auSol = SauverObjet(o, -1);
                    auSol.position = e.transform.position + e.transform.right * cote;
                    auSol.rotationY = e.transform.eulerAngles.y;
                    partie.objets.Add(auSol);
                    cote = -cote;
                }
            }
        }

        // ───── Le contenu des rangements (2026-11-18) ─────

        // Chaque rangement qui contient quelque chose : ses objets par case (pas le tuyau ni les selles, brosses, licols et longes de la
        // scène : ils retournent à leur place, comme depuis l'inventaire).
        void SauverStockages(Partie partie)
        {
            partie.stockagesSauves = true;
            foreach (var stockage in Stockage.Tous)
            {
                if (!stockage || stockage.Occupees == 0) continue;
                var sauve = new StockageSauve { chemin = CheminDe(stockage.transform), position = stockage.transform.position };
                for (int i = 0; i < stockage.NombreCases; i++)
                {
                    var objet = stockage.Case(i);
                    // (les affaires d'un déménagement : pas encore sauvées, Docs/Demenagement.md)
                    // (une poule : sauvée avec les poules, son coffre et sa case dans PouleSauvee)
                    if (objet == null || objet is TuyauArrosage || objet is ObjetTransportable || objet is Poule || EstEquipementDeDepart(objet) || objet.Type == TypeObjet.Terrain) continue;
                    sauve.objets.Add(SauverObjet(objet, i));
                }
                if (sauve.objets.Count > 0) partie.stockages.Add(sauve);
            }
        }

        // À la fin du chargement (les coffres posés et les poulaillers achetés sont recréés) : chaque rangement sauvé est retrouvé (même
        // chemin, au plus près de sa place ; sinon le rangement le plus proche à moins de 0,75 m), vidé, puis rempli d'objets NEUFS
        // (InventaireJoueur.Nouveau, comme les cases de débogage) remis dans leur état (eau, œufs, graines, foin, reste).
        void RestaurerStockages(Partie partie)
        {
            if (!partie.stockagesSauves || partie.stockages == null) return;
            // (2026-12-03) la benne d'un pick-up n'a son coffre qu'au premier besoin (CoffreVehicule.De) : il doit exister AVANT d'être
            // rempli, sinon ce qu'on y avait rangé était perdu au chargement
            foreach (var v in FindObjectsByType<Vehicule>(FindObjectsSortMode.None)) CoffreVehicule.De(v);
            var inventaireJoueur = joueur.GetComponent<Mains>().Inventaire;
            foreach (var sauve in partie.stockages)
            {
                Stockage cible = null;
                float meilleure = 3f;
                foreach (var s in Stockage.Tous)
                {
                    if (!s) continue;
                    float d = Vector3.Distance(s.transform.position, sauve.position);
                    if (d < meilleure && CheminDe(s.transform) == sauve.chemin) { meilleure = d; cible = s; }
                }
                if (!cible && PaturageCloture.AncienCoffre(sauve.position) is Stockage deplace && deplace && CheminDe(deplace.transform) == sauve.chemin) cible = deplace;
                if (!cible)
                {
                    meilleure = 0.75f;
                    foreach (var s in Stockage.Tous)
                    {
                        if (!s) continue;
                        float d = Vector3.Distance(s.transform.position, sauve.position);
                        if (d < meilleure) { meilleure = d; cible = s; }
                    }
                }
                if (!cible)
                {
                    Debug.LogWarning($"Ranch : sauvegarde : le rangement « {sauve.chemin} » n'est plus là : ses {sauve.objets.Count} objet(s) sont perdus.", this);
                    continue;
                }
                for (int i = 0; i < cible.NombreCases; i++) cible.Remplacer(i, null);
                foreach (var o in sauve.objets)
                {
                    if (!Enum.TryParse(o.type, out TypeObjet type) || o.caseInventaire < 0 || o.caseInventaire >= cible.NombreCases) continue;
                    var objet = inventaireJoueur.Nouveau(type, o.niveau);
                    if (objet == null) continue;   // pas de modèle (signalé par l'inventaire)
                    switch (objet)
                    {
                        case Recipient r: r.RestaurerEau(o.eau); break;
                        case Brouette b: RestaurerLot(b.Contenu, o.lot); break;
                        case Fourche f: RestaurerLot(f.Contenu, o.lot); break;
                        case Panier p: p.RestaurerOeufs(o.oeufs); break;
                        case SacGraines sac: sac.RestaurerQuantite(o.graines); break;
                        case Cigarette c: c.RestaurerReste(o.reste); break;
                        case Pistolet p: p.RestaurerBalles(o.balles); break;
                    }
                    cible.Remplacer(o.caseInventaire, objet);
                }
            }
        }

        static ObjetSauve SauverObjet(IObjetInventaire objet, int caseInventaire)
        {
            var sauve = new ObjetSauve { type = objet.Type.ToString(), niveau = objet.Niveau, caseInventaire = caseInventaire };
            if (objet is Component composant)
            {
                sauve.position = composant.transform.position;
                sauve.rotationY = composant.transform.eulerAngles.y;
            }
            if (objet is Recipient r) sauve.eau = r.Eau;
            if (objet is Brouette b) sauve.lot = SauverLot(b.Contenu);
            if (objet is Fourche f) sauve.lot = SauverLot(f.Contenu);
            if (objet is Panier p) sauve.oeufs = p.Oeufs;
            if (objet is SacGraines s) sauve.graines = s.Quantite;
            if (objet is Cigarette c) sauve.reste = c.Reste;
            if (objet is Pistolet pistolet) sauve.balles = pistolet.Balles;
            return sauve;
        }

        // ───── Selles, brosses, licols, longes (2026-11-17, audit : ils revenaient en « objets à poser » fantômes) ─────
        // CHOIX : comme la selle et le tuyau avant, l'exemplaire de la SCÈNE n'est jamais sauvé : il reste (ou retourne) à sa place de
        // départ, et ne peut donc jamais être en double. Un exemplaire ACHETÉ (absent de la scène au lancement) est sauvé comme les autres
        // objets (case ou place au sol) et recréé par InventaireJoueur.Nouveau, le même chemin que la boutique (Boutique.Donner).
        // Sur un cheval (selle portée, longe attachée) : pas sauvé (les chevaux ne le sont pas).

        // Les exemplaires de la scène et leur place de départ (parent, position et rotation locales), notés en tête de Start.
        readonly Dictionary<ObjetTenu, (Transform parent, Vector3 position, Quaternion rotation)> equipementsDeDepart =
            new Dictionary<ObjetTenu, (Transform, Vector3, Quaternion)>();

        static bool EstEquipementCheval(TypeObjet type) =>
            type == TypeObjet.Selle || type == TypeObjet.Brosse || type == TypeObjet.Licol || type == TypeObjet.Longe;

        bool EstEquipementDeDepart(IObjetInventaire objet) => objet is ObjetTenu tenu && tenu && equipementsDeDepart.ContainsKey(tenu);

        void NoterEquipementsDeDepart()
        {
            equipementsDeDepart.Clear();
            foreach (var o in FindObjectsByType<ObjetTenu>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (o && EstEquipementCheval(o.Type))
                    equipementsDeDepart[o] = (o.transform.parent, o.transform.localPosition, o.transform.localRotation);
        }

        // Un exemplaire de la scène retourne à sa place de départ (la selle : sur son support).
        void RemettreALaPlaceDeDepart(ObjetTenu objet)
        {
            if (objet is Selle selle)
            {
                selle.RemettreAuBox();
                return;
            }
            var (parent, position, rotation) = equipementsDeDepart[objet];
            objet.Ranger();
            Vector3 monde = parent ? parent.TransformPoint(position) : position;
            Quaternion tour = parent ? parent.rotation * rotation : rotation;
            objet.PoserA(monde, tour.eulerAngles.y);
            objet.transform.SetParent(parent, true);
            objet.transform.SetLocalPositionAndRotation(position, rotation);
        }

        // ───── Véhicules achetés en boutique (2026-11-17, audit) ─────

        // Chaque véhicule acheté (VehiculesDuJoueur), sauf ceux que la sauvegarde garde déjà à part (quad, voiture citerne, pick-up du joueur).
        void SauverVehiculesAchetes(Partie partie)
        {
            partie.vehiculesAchetesSauves = true;
            foreach (var (vehicule, nom) in VehiculesDuJoueur.Achetes())
            {
                if (!vehicule || DejaSauveAPart(vehicule)) continue;
                var sauve = new VehiculeSauve
                {
                    modele = vehicule.name, nom = nom,
                    position = vehicule.transform.position, rotationY = vehicule.transform.eulerAngles.y,
                };
                var cuve = vehicule.GetComponentInChildren<Citerne>(true);
                if (cuve) sauve.eau = cuve.Eau;
                var remorque = vehicule.GetComponentInChildren<QuadFoin>(true);
                if (remorque) sauve.chargement = SauverLot(remorque.Chargement);
                partie.vehiculesAchetes.Add(sauve);
            }
        }

        // ───── Les autres véhicules que John a conduits (2026-11-18, Benjamin : « je n'arrive pas à sauver le pick-up que j'ai pris à
        // Stanley ») : un véhicule de la scène (ni le sien, ni acheté, ni quad ni citerne) qu'il a conduit est gardé là où il l'a laissé. ─────

        internal static string CheminDe(Transform t)
        {
            string chemin = t.name;
            for (var p = t.parent; p; p = p.parent) chemin = p.name + "/" + chemin;
            return chemin;
        }

        void SauverVehiculesConduits(Partie partie)
        {
            var achetes = new HashSet<GameObject>();
            foreach (var (v, _) in VehiculesDuJoueur.Achetes()) if (v) achetes.Add(v);
            var mains = joueur.GetComponent<Mains>();
            foreach (var v in FindObjectsByType<Vehicule>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                // (la voiture de la mission des Reed est sauvée avec la mission : VolReed)
                if (!v || !v.ConduitParLeJoueur || v == vehiculeJoueur || DejaSauveAPart(v.gameObject) || VolReed.EstSaVoiture(v)) continue;
                bool achete = false;
                foreach (var a in achetes) if (v.transform.IsChildOf(a.transform)) { achete = true; break; }
                if (achete) continue;
                partie.vehiculesConduits.Add(new VehiculeConduit
                {
                    chemin = CheminDe(v.transform), position = v.transform.position, rotationY = v.transform.eulerAngles.y,
                    auVolant = mains && mains.Vehicule == v,
                });
            }
        }

        void RestaurerVehiculesConduits(Partie partie, bool arriveePlaceJohn)
        {
            if (partie.vehiculesConduits == null || partie.vehiculesConduits.Count == 0) return;
            var tous = FindObjectsByType<Vehicule>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var mains = joueur.GetComponent<Mains>();
            foreach (var sauve in partie.vehiculesConduits)
            {
                var v = System.Array.Find(tous, x => x && CheminDe(x.transform) == sauve.chemin);
                if (!v)
                {
                    Debug.LogWarning($"Ranch : sauvegarde : le véhicule conduit « {sauve.chemin} » n'est plus dans la scène : il n'est pas replacé.", this);
                    continue;
                }
                v.Restaurer(sauve.position, Quaternion.Euler(0f, sauve.rotationY, 0f), -1);
                v.ConduitParLeJoueur = true;
                if (sauve.auVolant && !arriveePlaceJohn && mains && !mains.Vehicule) v.MettreAuVolant(mains);
            }
        }

        bool DejaSauveAPart(GameObject vehicule) =>
            (quad && quad.transform.IsChildOf(vehicule.transform)) || (citerne && citerne.transform.IsChildOf(vehicule.transform))
            || (vehiculeJoueur && vehiculeJoueur.transform.IsChildOf(vehicule.transform));

        // Les véhicules achetés sont recréés par le chemin de l'achat (Boutique.RecreerVehicule), sans payer ; ceux déjà là (achetés avant
        // le chargement, dans ce Play) sont d'abord retirés : pas de doublon.
        void RestaurerVehiculesAchetes(Partie partie)
        {
            if (!partie.vehiculesAchetesSauves) return;
            foreach (var (vehicule, _) in VehiculesDuJoueur.Achetes())
                if (vehicule && !DejaSauveAPart(vehicule))
                {
                    VehiculesDuJoueur.Retirer(vehicule);
                    Destroy(vehicule);
                }
            foreach (var sauve in partie.vehiculesAchetes)
            {
                var neuf = Boutique.RecreerVehicule(sauve.modele, sauve.nom, sauve.position, Quaternion.Euler(0f, sauve.rotationY, 0f));
                if (!neuf)
                {
                    Debug.LogWarning($"Ranch : sauvegarde : le véhicule acheté « {sauve.nom} » (modèle « {sauve.modele} ») n'est exposé dans aucun magasin de " +
                                     "cette scène : il n'est pas recréé.", this);
                    continue;
                }
                var cuve = neuf.GetComponentInChildren<Citerne>(true);
                if (cuve) cuve.Restaurer(sauve.eau);
                var remorque = neuf.GetComponentInChildren<QuadFoin>(true);
                if (remorque) RestaurerLot(remorque.Chargement, sauve.chargement);
            }
        }

        // ───── Coffres achetés et posés (2026-11-17, audit) ─────

        static CoffreSauve SauverCoffre(CoffrePose coffre, string zoneStock) => new CoffreSauve
        {
            rang = coffre.Rang, position = coffre.transform.position, rotationY = coffre.transform.eulerAngles.y,
            poulailler = coffre.Poulailler ? coffre.Poulailler.name : "", zoneStock = zoneStock ?? "",
        };

        // Ceux de la scène (posés pendant les étapes du tutoriel passées d'office) sont remplacés par ceux de la sauvegarde : recréés à leur
        // place (CoffrePose.Recreer), recalés contre le grillage de leur poulailler, ou rangés au stock de leur propriété. Vides.
        void RestaurerCoffres(Partie partie)
        {
            if (!partie.coffresSauves) return;
            foreach (var ancien in FindObjectsByType<CoffrePose>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (ancien) ancien.Ramasser();
            foreach (var sauve in partie.coffres)
            {
                var coffre = CoffrePose.Recreer(reglages, sauve.rang, sauve.position, sauve.rotationY);
                if (!coffre)
                {
                    Debug.LogWarning($"Ranch : sauvegarde : pas de coffre de rang {sauve.rang} dans les réglages : un coffre posé n'est pas recréé.", this);
                    continue;
                }
                if (!string.IsNullOrEmpty(sauve.zoneStock))
                {
                    foreach (var zone in ZoneRanch.Toutes)
                        if (zone.name == sauve.zoneStock && coffre.TryGetComponent(out Deplacable element)) { zone.Stocker(element); break; }
                    continue;
                }
                if (!string.IsNullOrEmpty(sauve.poulailler))
                    foreach (var p in Poulailler.Tous)
                        if (p && p.name == sauve.poulailler) { coffre.AccrocherAuPoulailler(p); break; }
            }
        }

        // Les seaux, bonbonnes et brouettes de la scène servent d'abord (cachés, puis repris un à un, chacun pour
        // un objet de sa sorte) ; il en manque : on en copie.
        void RestaurerObjets(Partie partie)
        {
            var inventaireJoueur = joueur.GetComponent<Mains>().Inventaire;
            var recipients = new List<Recipient>(Recipient.Tous);
            var brouettes = new List<Brouette>(Brouette.Toutes);
            var paniers = new List<Panier>(Panier.Tous);
            foreach (var tuyau in TuyauArrosage.Tous)
                if (inventaireJoueur.Contient(tuyau)) { inventaireJoueur.Retirer(tuyau); tuyau.RemettreAuPoste(); }
            // Selles, brosses, licols, longes dans l'inventaire (donnés par les étapes du tutoriel passées d'office) : ceux de la scène
            // retournent à leur place ; les autres (des copies) sont détruits, la sauvegarde recrée ceux qu'avait le joueur.
            for (int i = 0; i < InventaireJoueur.NombreCases; i++)
            {
                if (!(inventaireJoueur.Cases[i] is ObjetTenu tenu) || !tenu || !EstEquipementCheval(tenu.Type)) continue;
                inventaireJoueur.Retirer(tenu);
                if (equipementsDeDepart.ContainsKey(tenu)) RemettreALaPlaceDeDepart(tenu);
                else if (partie.equipementsSauves) Destroy(tenu.gameObject);
                else tenu.Ranger();
            }
            // (les copies posées par terre par ces étapes aussi : la sauvegarde a les siennes)
            if (partie.equipementsSauves)
                foreach (var o in FindObjectsByType<ObjetTenu>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                    if (o && EstEquipementCheval(o.Type) && !equipementsDeDepart.ContainsKey(o) && o.EstPose
                        && !(o is Selle selle && selle.Porteur) && !(o is Longe longe && longe.Cheval))
                        Destroy(o.gameObject);
            inventaireJoueur.Restaurer(new IObjetInventaire[0], -1);
            foreach (var r in recipients) r.Ranger();
            foreach (var b in brouettes) b.Ranger();
            if (partie.paniersSauves) foreach (var p in paniers) p.Ranger();
            var sacs = new List<SacGraines>(SacGraines.Tous);
            if (partie.sacsSauves) foreach (var s in sacs) s.Ranger();
            var cigarettes = new List<Cigarette>(Cigarette.Toutes);
            if (partie.cigarettesSauvees) foreach (var c in cigarettes) c.Ranger();
            var lassos = new List<Lasso>(Lasso.Tous);
            if (partie.lassosSauves) foreach (var l in lassos) l.Ranger();
            var pistolets = new List<Pistolet>(Pistolet.Tous);
            if (partie.pistoletsSauves) foreach (var p in pistolets) if (p) p.Ranger();
            var fourches = new List<Fourche>(Fourche.Toutes);
            if (partie.fourchesSauvees) foreach (var f in fourches) if (f) f.Ranger();
            var fers = new List<FerAMarquer>(FerAMarquer.Tous);
            if (partie.fersSauves) foreach (var f in fers) if (f) f.Ranger();

            var cases = new IObjetInventaire[InventaireJoueur.NombreCases];
            foreach (var sauve in partie.objets)
            {
                if (!Enum.TryParse(sauve.type, out TypeObjet type)) continue;
                IObjetInventaire objet;
                if (type == TypeObjet.Seau || type == TypeObjet.Bonbonne)
                {
                    var s = recipients.Find(r => r.Type == type) ?? inventaireJoueur.NouveauRecipient(type);
                    if (!s) continue; // pas de modèle pour en recréer un (signalé par l'inventaire)
                    recipients.Remove(s);
                    s.RestaurerEau(sauve.eau);
                    if (sauve.caseInventaire < 0) s.PoserA(sauve.position, sauve.rotationY);
                    objet = s;
                }
                else if (type == TypeObjet.Brouette || type == TypeObjet.BrouetteMoyenne)
                {
                    var b = brouettes.Count > 0 ? brouettes[0] : inventaireJoueur.NouvelleBrouette(false);
                    if (!b)
                    {
                        Debug.LogWarning("Ranch : sauvegarde : une brouette sauvée n'a pas pu être recréée (pas de modèle : ReglagesRanch › Modele Brouette).", this);
                        continue;
                    }
                    brouettes.Remove(b);
                    b.DefinirMoyenne(type == TypeObjet.BrouetteMoyenne);
                    RestaurerLot(b.Contenu, sauve.lot);
                    if (sauve.caseInventaire < 0) b.PoserA(sauve.position, sauve.rotationY);
                    objet = b;
                }
                else if (type == TypeObjet.Panier)
                {
                    var p = paniers.Count > 0 ? paniers[0] : inventaireJoueur.NouveauPanier();
                    if (!p) continue; // aucun panier dans cette scène pour en copier un
                    paniers.Remove(p);
                    p.RestaurerOeufs(sauve.oeufs);
                    if (sauve.caseInventaire < 0) p.PoserA(sauve.position, sauve.rotationY);
                    objet = p;
                }
                else if (type == TypeObjet.SacGraines5 || type == TypeObjet.SacGraines10 || type == TypeObjet.SacGraines20)
                {
                    var s = sacs.Find(x => x.Type == type) ?? inventaireJoueur.NouveauSac(type);
                    if (!s) continue; // pas de sac de ce type dans les réglages
                    sacs.Remove(s);
                    s.RestaurerQuantite(sauve.graines);
                    if (sauve.caseInventaire < 0) s.PoserA(sauve.position, sauve.rotationY);
                    objet = s;
                }
                else if (type == TypeObjet.Cigarette)
                {
                    var c = cigarettes.Count > 0 ? cigarettes[0] : inventaireJoueur.NouvelleCigarette();
                    if (!c) continue; // aucune cigarette dans cette scène pour en copier une
                    cigarettes.Remove(c);
                    c.RestaurerReste(sauve.reste);
                    if (sauve.caseInventaire < 0) c.PoserA(sauve.position, sauve.rotationY);
                    objet = c;
                }
                else if (type == TypeObjet.Lasso)
                {
                    var l = lassos.Count > 0 ? lassos[0] : inventaireJoueur.NouveauLasso();
                    if (!l) continue; // aucun lasso dans cette scène pour en copier un
                    lassos.Remove(l);
                    if (sauve.caseInventaire < 0) l.PoserA(sauve.position, sauve.rotationY);
                    objet = l;
                }
                else if (type == TypeObjet.Pistolet)
                {
                    // (2026-11-30) un pistolet de la scène, sinon un neuf ; ses balles
                    var p = pistolets.Count > 0 ? pistolets[0] : inventaireJoueur.NouveauPistolet();
                    if (!p) continue; // aucun modèle (signalé par l'inventaire)
                    pistolets.Remove(p);
                    p.RestaurerBalles(sauve.balles);
                    if (sauve.caseInventaire < 0) p.PoserA(sauve.position, sauve.rotationY);
                    objet = p;
                }
                else if (type == TypeObjet.Fourche)
                {
                    // (2026-12-16) une fourche de la scène, sinon une neuve ; ce qu'elle porte
                    var f = fourches.Count > 0 ? fourches[0] : inventaireJoueur.Nouveau(type) as Fourche;
                    if (!f) continue; // aucun modèle (signalé par l'inventaire)
                    fourches.Remove(f);
                    RestaurerLot(f.Contenu, sauve.lot);
                    if (sauve.caseInventaire < 0) { f.RemettreA(sauve.position, sauve.rotationY); AccrocheFourche.Reprendre(f, sauve.position); }
                    objet = f;
                }
                else if (type == TypeObjet.FerAMarquer)
                {
                    // (2026-12-18) le fer de la scène (sur son brasero au départ), sinon un neuf
                    var f = fers.Count > 0 ? fers[0] : inventaireJoueur.Nouveau(type) as FerAMarquer;
                    if (!f) continue; // aucun modèle (signalé par l'inventaire)
                    fers.Remove(f);
                    if (sauve.caseInventaire < 0) f.PoserA(sauve.position, sauve.rotationY);
                    objet = f;
                }
                else if (type == TypeObjet.Terrain)
                {
                    // Ancienne sauvegarde : un terrain dans l'inventaire attend désormais dans la propriété.
                    EnvoyerTerrainAuRanch(sauve.niveau);
                    continue;
                }
                else if (EstEquipementCheval(type))
                {
                    // Une selle, une brosse, un licol ou une longe ACHETÉ : un vrai exemplaire neuf (avant le 2026-11-17, un « objet à poser »
                    // fantôme). Ancienne sauvegarde : c'était celui de la scène, resté à sa place : rien à recréer.
                    if (!partie.equipementsSauves) continue;
                    var o = inventaireJoueur.Nouveau(type) as ObjetTenu;
                    if (!o) continue; // aucun modèle (signalé par l'inventaire)
                    if (sauve.caseInventaire < 0) o.PoserA(sauve.position, sauve.rotationY);
                    objet = o;
                }
                else objet = new ObjetAPoser(type, sauve.niveau);
                if (sauve.caseInventaire >= 0 && sauve.caseInventaire < cases.Length) cases[sauve.caseInventaire] = objet;
            }
            inventaireJoueur.Restaurer(cases, partie.caseEnMain);
        }

        // ───── Les poules et les poulaillers (2026-11-16) ─────

        void SauverPoules(Partie partie)
        {
            partie.poulesSauvees = true;
            foreach (var p in Poulailler.Tous)
            {
                var sauve = new PoulaillerSauve
                {
                    nom = p.name, rang = p.Rang, position = p.transform.position, rotationY = p.transform.eulerAngles.y,
                    oeufsNids = new int[p.NombreDeNids], eclosions = new float[p.NombreDeNids],
                };
                for (int i = 0; i < p.NombreDeNids; i++)
                {
                    sauve.oeufsNids[i] = p.OeufsDans(i);
                    sauve.eclosions[i] = p.MinutesAvantEclosion(i);
                }
                for (int i = 0; i < p.Mangeoires.Count; i++)
                {
                    var m = p.Mangeoires[i];
                    if (!m) continue;
                    var e = new EquipementSauve { index = i, lot = SauverLot(m.Contenu) };
                    if (i >= p.MangeoiresDOrigine) PlaceDansLePoulailler(e, p, m.transform, RangDuModele(m.name, reglages.MangeoireDeRang));
                    sauve.mangeoires.Add(e);
                }
                for (int i = 0; i < p.Abreuvoirs.Count; i++)
                {
                    var a = p.Abreuvoirs[i];
                    if (!a) continue;
                    var e = new EquipementSauve { index = i, eau = a.Eau };
                    if (i >= p.AbreuvoirsDOrigine) PlaceDansLePoulailler(e, p, a.transform, RangDuModele(a.name, reglages.AbreuvoirPoule));
                    sauve.abreuvoirs.Add(e);
                }
                partie.poulaillers.Add(sauve);
            }
            foreach (var poule in Poule.Toutes)
                if (poule) partie.poules.Add(poule.Sauver());
            foreach (var oeuf in FindObjectsByType<OeufAuSol>(FindObjectsSortMode.None))
                if (!oeuf.Ramasse) partie.oeufsAuSol.Add(oeuf.transform.position);
        }

        static void PlaceDansLePoulailler(EquipementSauve e, Poulailler p, Transform objet, int rang)
        {
            e.rang = rang;
            e.position = p.transform.InverseTransformPoint(objet.position);
            e.rotationY = objet.eulerAngles.y - p.transform.eulerAngles.y;
        }

        // Le rang (0 à 2) du modèle des réglages qui porte ce nom (un objet posé prend le nom de son modèle) ; 0 par défaut.
        static int RangDuModele<T>(string nom, Func<int, T> modele) where T : UnityEngine.Object
        {
            for (int rang = 0; rang < 3; rang++)
                if (modele(rang) && modele(rang).name == nom) return rang;
            return 0;
        }

        // Après les étapes du tutoriel passées : les poulaillers achetés sont recréés, puis chaque poulailler retrouve ses nids, ses
        // mangeoires et abreuvoirs ; les œufs par terre et les poules de la scène sont remplacés par ceux de la sauvegarde.
        void RestaurerPoules(Partie partie)
        {
            if (!partie.poulesSauvees) return;
            foreach (var sauve in partie.poulaillers)
            {
                if (sauve.rang <= 0) continue;
                var modele = Propriete.ModeleDePoulailler(sauve.rang, propriete);
                if (!modele)
                {
                    Debug.LogWarning($"Ranch : sauvegarde : pas de modèle pour recréer le poulailler acheté « {sauve.nom} » (ni Propriete dans la scène, ni ReglagesRanch.modelesPoulailler).");
                    continue;
                }
                var nouveau = Instantiate(modele, sauve.position, Quaternion.Euler(0f, sauve.rotationY, 0f));
                nouveau.name = sauve.nom;
                nouveau.MarquerAchete(sauve.rang);
            }

            var libres = new List<Poulailler>(Poulailler.Tous);
            var parNom = new Dictionary<string, Poulailler>();
            foreach (var sauve in partie.poulaillers)
            {
                var p = libres.Find(x => x.name == sauve.nom);
                if (!p) continue;
                libres.Remove(p);
                parNom[sauve.nom] = p;
                p.RestaurerNids(sauve.oeufsNids, sauve.eclosions);
                foreach (var e in sauve.mangeoires)
                {
                    Mangeoire m = null;
                    if (e.index < p.MangeoiresDOrigine) m = e.index < p.Mangeoires.Count ? p.Mangeoires[e.index] : null;
                    else if (reglages.MangeoireDeRang(e.rang) is Mangeoire modele && modele)
                        m = p.AjouterMangeoire(modele, p.transform.TransformPoint(e.position), Quaternion.Euler(0f, p.transform.eulerAngles.y + e.rotationY, 0f));
                    if (m) RestaurerLot(m.Contenu, e.lot);
                }
                foreach (var e in sauve.abreuvoirs)
                {
                    Abreuvoir a = null;
                    if (e.index < p.AbreuvoirsDOrigine) a = e.index < p.Abreuvoirs.Count ? p.Abreuvoirs[e.index] : null;
                    else if (reglages.AbreuvoirPoule(e.rang) is Abreuvoir modele && modele)
                        a = p.AjouterAbreuvoir(modele, p.transform.TransformPoint(e.position), Quaternion.Euler(0f, p.transform.eulerAngles.y + e.rotationY, 0f));
                    if (a) a.Restaurer(e.eau);
                }
            }

            // Les modèles d'œuf au sol et de poule : ceux d'un poulailler de la scène.
            GameObject modeleOeuf = null;
            Poule modelePoule = null;
            foreach (var p in Poulailler.Tous)
            {
                if (!modeleOeuf) modeleOeuf = p.ModeleOeufAuSol;
                if (!modelePoule) modelePoule = p.ModelePoule;
            }
            if (modeleOeuf)
            {
                foreach (var oeuf in FindObjectsByType<OeufAuSol>(FindObjectsSortMode.None)) Destroy(oeuf.gameObject);
                foreach (var position in partie.oeufsAuSol)
                    Instantiate(modeleOeuf, position, Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f));
            }
            if (!modelePoule)
            {
                Debug.LogWarning("Ranch : sauvegarde : aucun poulailler n'a de modèle de poule : les poules de la scène restent telles quelles.");
                return;
            }
            foreach (var poule in new List<Poule>(Poule.Toutes))
                if (poule) Destroy(poule.gameObject);
            poulesDansUnCoffre.Clear();
            foreach (var sauvee in partie.poules)
            {
                var poule = Instantiate(modelePoule, sauvee.position, Quaternion.Euler(0f, sauvee.rotationY, 0f));
                poule.name = "Poule";
                parNom.TryGetValue(sauvee.poulailler ?? "", out var sonPoulailler);
                poule.PreparerRestauration(sauvee, sonPoulailler);
                if (!string.IsNullOrEmpty(sauvee.coffre)) poulesDansUnCoffre.Add((poule, sauvee));
            }
        }

        // (2026-12-08) les poules sauvées dans le coffre d'un véhicule : remises dans leur case APRÈS les rangements (RestaurerStockages vide
        // les cases du coffre avant de le remplir). Coffre introuvable ou case prise : elle reste là où elle a été recréée (son poulailler).
        readonly List<(Poule poule, PouleSauvee sauvee)> poulesDansUnCoffre = new List<(Poule, PouleSauvee)>();

        void RemettreLesPoulesDansLesCoffres()
        {
            foreach (var (poule, sauvee) in poulesDansUnCoffre)
            {
                if (!poule) continue;
                CoffreVehicule cible = null;
                float meilleure = 3f;
                foreach (var s in Stockage.Tous)
                {
                    if (s is not CoffreVehicule c || !c) continue;
                    float d = Vector3.Distance(c.transform.position, sauvee.positionCoffre);
                    if (d < meilleure && CheminDe(c.transform) == sauvee.coffre) { meilleure = d; cible = c; }
                }
                int i = sauvee.caseCoffre;
                if (cible && (i < 0 || i >= cible.NombreCases || cible.Case(i) != null)) i = cible.CaseLibre;
                if (!cible || i < 0)
                {
                    Debug.LogWarning($"Ranch : sauvegarde : le coffre « {sauvee.coffre} » de cette poule {(cible ? "est plein" : "n'est plus là")} : elle reste dans son poulailler.", poule);
                    continue;
                }
                cible.Ranger(i, poule);
            }
            poulesDansUnCoffre.Clear();
        }

        static void EnvoyerTerrainAuRanch(int niveau)
        {
            if (ZoneRanch.Toutes.Count > 0) ZoneRanch.Toutes[0].RecevoirTerrain(niveau);
        }

        // Les bâtiments achetés et posés d'une partie : l'ancien format d'abord (granges, écuries, carrières : avant l'audit du 2026-12-02),
        // puis le nouveau (une partie n'a que l'un des deux).
        static List<BatimentSauve> BatimentsAchetes(Partie partie)
        {
            var liste = new List<BatimentSauve>();
            if (partie.grangesAchetees != null)
                foreach (var g in partie.grangesAchetees)
                    if (g != null) liste.Add(new BatimentSauve { type = TypeBatiment.Grange, nom = g.nom, position = g.position, rotationY = g.rotationY, stock = g.stock });
            if (partie.ecuriesAchetees != null)
                foreach (var e in partie.ecuriesAchetees)
                    if (e != null) liste.Add(new BatimentSauve { type = TypeBatiment.Ecurie, nom = e.nom, position = e.position, rotationY = e.rotationY });
            if (partie.carrieresAchetees != null)
                foreach (var c in partie.carrieresAchetees)
                    if (c != null) liste.Add(new BatimentSauve { type = TypeBatiment.Carriere, nom = c.nom, position = c.position, rotationY = c.rotationY });
            if (partie.batimentsAchetes != null)
                foreach (var b in partie.batimentsAchetes)
                    if (b != null) liste.Add(b);
            return liste;
        }

        // Les bâtiments achetés pas encore posés d'une propriété sauvée, un par bâtiment : l'ancien format (des nombres par type), puis le nouveau.
        static List<TypeBatiment> BatimentsEnAttente(ProprieteSauvee p)
        {
            var liste = new List<TypeBatiment>();
            for (int i = 0; i < p.grangesEnAttente; i++) liste.Add(TypeBatiment.Grange);
            for (int i = 0; i < p.ecuriesEnAttente; i++) liste.Add(TypeBatiment.Ecurie);
            for (int i = 0; i < p.carrieresEnAttente; i++) liste.Add(TypeBatiment.Carriere);
            if (p.batimentsEnAttente != null) liste.AddRange(p.batimentsEnAttente);
            return liste;
        }

        static LotSauve SauverLot(Lot lot) =>
            lot.Vide ? null : new LotSauve { nourriture = lot.nourriture.name, quantite = lot.quantite, age = lot.age };

        void RestaurerLot(Lot lot, LotSauve sauve)
        {
            lot.nourriture = null;
            lot.quantite = 0f;
            lot.age = 0f;
            if (sauve == null || string.IsNullOrEmpty(sauve.nourriture)) return;
            var trouvee = NourritureNommee(sauve.nourriture);
            if (!trouvee)
            {
                Debug.LogWarning($"Ranch : sauvegarde : nourriture « {sauve.nourriture} » introuvable (à ajouter au champ « Nourritures » de la Sauvegarde).");
                return;
            }
            lot.nourriture = trouvee;
            lot.quantite = sauve.quantite;
            lot.age = sauve.age;
        }

        // Dans la liste « nourritures », sinon parmi celles déjà chargées (les graines des sacs, par exemple).
        Nourriture NourritureNommee(string nom)
        {
            if (nourritures != null)
                foreach (var nourriture in nourritures)
                    if (nourriture && nourriture.name == nom) return nourriture;
            foreach (var nourriture in Resources.FindObjectsOfTypeAll<Nourriture>())
                if (nourriture.name == nom) return nourriture;
            return null;
        }
    }
}

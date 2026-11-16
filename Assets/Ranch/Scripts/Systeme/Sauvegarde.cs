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
        }

        [Serializable]
        class Partie
        {
            // 2 : les objets du joueur sont dans « objets » (avant : un seul seau, une seule brouette).
            public int version;
            public int argent;
            // Argent gagné (moins dépensé) depuis le début de la journée en cours.
            public int bilanJournee;
            // L'ancien statut social unique (0 à 100, avant le 2026-11-12) : plus relu (c'était la notoriété seule).
            public float statutSocial = -1f;
            // Le statut social PAR CLAN (-100 à 100) ; statutParClan faux = ancienne sauvegarde (on garde les valeurs de départ).
            public bool statutParClan;
            public float statutHill, statutReed, statutFox;
            // La renommée (0 à 100) ; renommeeSauvee faux = ancienne sauvegarde (on garde la valeur de départ).
            public bool renommeeSauvee;
            public float renommee;
            // La dette envers les Hill (Dette.Instantane : restant, à payer cette semaine, payé, semaine, retards) ; vide = pas de dette
            // dans la scène, ou ancienne sauvegarde.
            public int[] dette;
            // Le contrat des Fox (ContratFox.Instantane : état, services faits, dus, jour limite) ; vide = pas de contrat.
            public int[] contratFox;
            // Le vol de voiture pour les Reed (VolReed.Instantane : état, maison) ; vide = rien.
            public int[] volReed;
            // Le véhicule du joueur dans la carte principale (le pick-up 4x4, 2026-11-16) ; faux dans une ancienne sauvegarde.
            public bool vehiculeJoueurSauve;
            public Vector3 vehiculeJoueur;
            public float vehiculeJoueurRotationY;
            // Sauvé au volant de son pick-up : il y est remis au rechargement (2026-11-16, Benjamin : « il est à côté du véhicule »).
            public bool joueurAuVolant;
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
            public int caseEnMain = -1;
            public List<PaturageSauve> paturages = new List<PaturageSauve>();
            // L'herbe de la carte broutée (cases du terrain et âge de leur repousse) ; vide dans les anciennes sauvegardes : toute l'herbe est entière.
            public List<HerbeTerrain.CaseBroutee> herbeBroutee = new List<HerbeTerrain.CaseBroutee>();
            public List<TasSauve> tas = new List<TasSauve>();
            public List<BeteSauvee> betes = new List<BeteSauvee>();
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
            // Les statistiques de playtest de la partie (null si elle n'en avait pas).
            public SessionPlaytest stats;
        }

        [Serializable]
        class ProprieteSauvee
        {
            public string nom;
            public List<int> terrainsEnAttente = new List<int>();
            // Les éléments de départ rangés dans le stock (par leur nom).
            public List<string> elementsEnStock = new List<string>();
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

        // Une frame après le lancement : tout le monde a fait son Start (stock de départ, etc.),
        // on peut alors remplacer l'état de départ par celui de la sauvegarde.
        IEnumerator Start()
        {
            chemin = Chemin(SceneManager.GetActiveScene().name);
            temps = FindAnyObjectByType<Temps>();
            if (!reglages.sauvegardeActive) yield break;
            yield return null;
            if (chargementEnAttente != null)
            {
                // Une partie choisie dans le menu : c'est elle qu'on charge, pas la dernière sauvegarde.
                string choisie = chargementEnAttente;
                chargementEnAttente = null;
                Charger(choisie);
            }
            // Le fichier, sinon sa copie précédente (.bak) s'il est illisible.
            else if (chargerAuLancement && File.Exists(chemin) && !Charger(chemin) && File.Exists(chemin + ".bak"))
                Charger(chemin + ".bak");
            // Même après un échec de chargement, on peut sauvegarder à nouveau.
            prete = true;
        }

        void Update()
        {
            var clavier = Keyboard.current;
            if (!prete || clavier == null || !clavier[reglages.toucheSauvegarde].wasPressedThisFrame) return;
            Ecrire(JsonUtility.ToJson(Construire(), true), chemin);
            if (interfaceJeu) interfaceJeu.AfficherMessage("Partie sauvegardée");
        }

        // Sauvé en conduisant : John est remis à côté de la portière (pas assis dans le vide au rechargement).
        Vector3 PositionJoueurASauver()
        {
            var mains = joueur.GetComponent<Mains>();
            var v = mains ? mains.Vehicule : null;
            return v ? v.transform.position - v.transform.right * 2.2f + Vector3.up * 0.05f : joueur.transform.position;
        }

        // ───── Les parties sauvegardées à la main (menu de partie) ─────

        // Sauvegarde la partie sous ce nom dans son propre fichier, avec les statistiques du playtest. Retourne le fichier
        // (null en cas d'échec).
        // « fichierAEcraser » : le fichier d'une sauvegarde existante, remplacée par la partie en cours (l'ancienne reste en .bak).
        public string SauverSous(string nomDeLaPartie, string fichierAEcraser = null)
        {
            var partie = Construire();
            partie.nom = string.IsNullOrWhiteSpace(nomDeLaPartie) ? "Partie" : nomDeLaPartie.Trim();
            partie.dateSauvegarde = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            var tracker = PlaytestTracker.Instance;
            if (tracker)
            {
                partie.aPlaytest = true;
                partie.playtest = tracker.Instantane();
            }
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

        // Les parties sauvegardées de cette scène, la plus récente d'abord.
        public static List<ResumePartie> Lister(string scene)
        {
            var liste = new List<ResumePartie>();
            string dossier = DossierParties(scene);
            if (!Directory.Exists(dossier)) return liste;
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
            return liste;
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
                statutParClan = true,
                statutHill = StatutSocial.ValeurDe(joueur, Clan.Hill),
                statutReed = StatutSocial.ValeurDe(joueur, Clan.Reed),
                statutFox = StatutSocial.ValeurDe(joueur, Clan.Fox),
                renommeeSauvee = true,
                renommee = Renommee.ValeurDe(joueur),
                dette = Dette.Instantane(),
                contratFox = ContratFox.Instantane(),
                volReed = VolReed.Instantane(),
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
                version = 2,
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
            // La disposition du ranch (organisée au PC) : les éléments déplaçables, et les terrains posés.
            foreach (var element in Deplacable.Tous)
            {
                var paturage = element.GetComponent<Paturage>();
                Vector3 position = element.transform.position;
                float rotationY = element.transform.eulerAngles.y;
                if (paturage && paturage.Achete)
                    partie.terrainsPoses.Add(new TerrainSauve { nom = element.name, niveau = paturage.Niveau, position = position, rotationY = rotationY });
                else
                    partie.elements.Add(new ElementSauve { nom = element.name, position = position, rotationY = rotationY });
            }
            SauverObjets(partie);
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
                partie.paturages.Add(sauve);
            }
            partie.herbeBroutee = HerbeTerrain.Sauver();
            foreach (var tas in FindObjectsByType<Fournisseur>(FindObjectsSortMode.None))
                partie.tas.Add(new TasSauve { nom = tas.name, quantite = tas.Quantite });
            foreach (var zone in ZoneRanch.Toutes)
            {
                var sauvee = new ProprieteSauvee { nom = zone.name, terrainsEnAttente = new List<int>(zone.TerrainsEnAttente) };
                foreach (var element in zone.ElementsEnStock) sauvee.elementsEnStock.Add(element.name);
                partie.proprietes.Add(sauvee);
            }
            // Pas les bêtes sauvages : elles ne sont pas au joueur (elles reviennent sur leur territoire au rechargement).
            // Dans l'ordre de leur création (stable d'une sauvegarde à l'autre).
            var lesBetes = new List<Bovin>(Bovin.Toutes);
            lesBetes.Sort((a, b) => a.GetInstanceID().CompareTo(b.GetInstanceID()));
            foreach (var bete in lesBetes)
                if (!bete.Sauvage && bete.Paturage) partie.betes.Add(bete.Sauver());   // le troupeau de SES pâturages (pas les bêtes du marché)
            return partie;
        }

        // Écrit d'abord un fichier temporaire, puis le met à la place de l'ancien (gardé en .bak) :
        // un arrêt pendant l'écriture ne laisse jamais une sauvegarde tronquée. Faux en cas d'échec.
        bool Ecrire(string json, string fichier)
        {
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

        // Faux si le fichier est illisible : il est gardé à côté (.illisible) et rien n'est restauré.
        bool Charger(string fichier)
        {
            Partie partie;
            try
            {
                partie = JsonUtility.FromJson<Partie>(File.ReadAllText(fichier));
                if (partie == null) throw new Exception("fichier vide");
            }
            catch (Exception e)
            {
                Debug.LogError($"Ranch : sauvegarde illisible ({fichier}) : {e.Message}. Elle est gardée en .illisible, la partie repart de la scène.");
                try { File.Copy(fichier, fichier + ".illisible", true); } catch (Exception) { }
                return false;
            }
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
            return true;
        }

        void Restaurer(Partie partie)
        {
            Argent.Restaurer(partie.argent, partie.bilanJournee);
            var statut = partie.statutParClan ? StatutSocial.De(joueur) : null;
            if (statut)
            {
                statut.Poser(Clan.Hill, partie.statutHill);
                statut.Poser(Clan.Reed, partie.statutReed);
                statut.Poser(Clan.Fox, partie.statutFox);
            }
            var renommee = partie.renommeeSauvee ? Renommee.De(joueur) : null;
            if (renommee) renommee.Poser(partie.renommee);
            if (temps && partie.jour > 0) temps.Restaurer(partie.jour, partie.heure);
            // après l'horloge : une sauvegarde d'avant la dette la fait commencer à la semaine du jour sauvé
            Dette.Restaurer(partie.dette);
            ContratFox.Restaurer(partie.contratFox);
            VolReed.Restaurer(partie.volReed);

            // La disposition d'abord (elle emmène ce qu'elle contient), puis le reste à sa place.
            foreach (var sauve in partie.elements)
                foreach (var element in Deplacable.Tous)
                    if (element.name == sauve.nom)
                    {
                        element.Poser(sauve.position, sauve.rotationY);
                        break;
                    }
            if (propriete)
                foreach (var sauve in partie.terrainsPoses)
                {
                    var terrain = Instantiate(propriete.ModeleTerrain(sauve.niveau), sauve.position, Quaternion.Euler(0f, sauve.rotationY, 0f));
                    terrain.name = sauve.nom;
                    terrain.MarquerAchete();
                }
            foreach (var sauvee in partie.proprietes)
                foreach (var zone in ZoneRanch.Toutes)
                    if (zone.name == sauvee.nom)
                    {
                        zone.RestaurerTerrains(sauvee.terrainsEnAttente);
                        foreach (var element in FindObjectsByType<Deplacable>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                            if (sauvee.elementsEnStock.Contains(element.name)) zone.Stocker(element);
                    }

            var corpsJoueur = joueur.GetComponent<CharacterController>();
            corpsJoueur.enabled = false;
            joueur.transform.SetPositionAndRotation(partie.joueur, Quaternion.Euler(0f, partie.joueurRotationY, 0f));
            corpsJoueur.enabled = true;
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
                if (partie.joueurAuVolant && joueur.GetComponent<Mains>()) vehiculeJoueur.MettreAuVolant(joueur.GetComponent<Mains>());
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
                    if (sauve.abreuvoirPlace)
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
            }
            HerbeTerrain.RestaurerBroutage(partie.herbeBroutee);
            foreach (var tas in FindObjectsByType<Fournisseur>(FindObjectsSortMode.None))
                foreach (var sauve in partie.tas)
                    if (sauve.nom == tas.name) tas.Restaurer(sauve.quantite);

            // Le troupeau de départ est remplacé par celui de la sauvegarde (les bêtes sauvages de la scène restent).
            // (seulement les bêtes de ses pâturages : la carte principale a d'autres bovins, au marché par exemple)
            if (modele)
                foreach (var bete in Bovin.Toutes)
                    if (!bete.Sauvage && bete.Paturage) Destroy(bete.gameObject);
            int prochainNumero = 0;
            foreach (var sauvee in partie.betes)
            {
                if (!modele || !paturages.TryGetValue(sauvee.paturage, out var paturage)) continue;
                // Le prefab du bon sexe (Vache ou Taureau, avec ses réglages), sinon le prefab Bovin.
                var prefab = modele.ModelePour((Bovin.Sexe)sauvee.sexe) ?? modele;
                var bete = Instantiate(prefab, sauvee.position, Quaternion.Euler(0f, sauvee.rotationY, 0f));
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

        // Les objets du joueur : ceux de l'inventaire (par case), puis les seaux posés et les brouettes laissées dans le monde.
        void SauverObjets(Partie partie)
        {
            var inventaireJoueur = joueur.GetComponent<Mains>().Inventaire;
            partie.caseEnMain = inventaireJoueur.CaseASauver;   // (au volant : la case rangée en montant)
            for (int i = 0; i < InventaireJoueur.NombreCases; i++)
            {
                var objet = inventaireJoueur.Cases[i];
                // La selle et le tuyau d'arrosage ne sont pas sauvegardés (ni les chevaux) : ils reviendront à leur place.
                if (objet != null && !(objet is Selle) && !(objet is TuyauArrosage)) partie.objets.Add(SauverObjet(objet, i));
            }
            foreach (var r in Recipient.Tous)
                if (r.EstPose) partie.objets.Add(SauverObjet(r, -1));
            foreach (var b in Brouette.Toutes)
                if (b.gameObject.activeSelf && !inventaireJoueur.Contient(b)) partie.objets.Add(SauverObjet(b, -1));
            foreach (var p in Panier.Tous)
                if (p.EstPose) partie.objets.Add(SauverObjet(p, -1));
            foreach (var s in SacGraines.Tous)
                if (s.EstPose) partie.objets.Add(SauverObjet(s, -1));
            foreach (var c in Cigarette.Toutes)
                if (c.EstPose) partie.objets.Add(SauverObjet(c, -1));
            foreach (var l in Lasso.Tous)
                if (l.EstPose) partie.objets.Add(SauverObjet(l, -1));
            partie.paniersSauves = partie.sacsSauves = partie.cigarettesSauvees = partie.lassosSauves = true;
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
            if (objet is Panier p) sauve.oeufs = p.Oeufs;
            if (objet is SacGraines s) sauve.graines = s.Quantite;
            if (objet is Cigarette c) sauve.reste = c.Reste;
            return sauve;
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
            foreach (var selle in Selle.Toutes)
                if (inventaireJoueur.Contient(selle)) { inventaireJoueur.Retirer(selle); selle.RemettreAuBox(); }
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
                    if (!b) continue; // pas de brouette modèle dans cette scène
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
                else if (type == TypeObjet.Terrain)
                {
                    // Ancienne sauvegarde : un terrain dans l'inventaire attend désormais dans la propriété.
                    EnvoyerTerrainAuRanch(sauve.niveau);
                    continue;
                }
                else objet = new ObjetAPoser(type, sauve.niveau);
                if (sauve.caseInventaire >= 0 && sauve.caseInventaire < cases.Length) cases[sauve.caseInventaire] = objet;
            }
            inventaireJoueur.Restaurer(cases, partie.caseEnMain);
        }

        static void EnvoyerTerrainAuRanch(int niveau)
        {
            if (ZoneRanch.Toutes.Count > 0) ZoneRanch.Toutes[0].RecevoirTerrain(niveau);
        }

        static LotSauve SauverLot(Lot lot) =>
            lot.Vide ? null : new LotSauve { nourriture = lot.nourriture.name, quantite = lot.quantite, age = lot.age };

        void RestaurerLot(Lot lot, LotSauve sauve)
        {
            lot.nourriture = null;
            lot.quantite = 0f;
            lot.age = 0f;
            if (sauve == null || string.IsNullOrEmpty(sauve.nourriture)) return;
            foreach (var nourriture in nourritures)
                if (nourriture.name == sauve.nourriture)
                {
                    lot.nourriture = nourriture;
                    lot.quantite = sauve.quantite;
                    lot.age = sauve.age;
                }
        }
    }
}

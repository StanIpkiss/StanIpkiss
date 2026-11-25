using System.IO;
using UnityEngine;

namespace Ranch
{
    // La SCÈNE D'ESSAI DU RECRUTEMENT (Ranch > Essais > Scène d'essai du recrutement ; 2026-11-18, Benjamin : « tu peux créer une scène où
    // on a besoin de tout, pour qu'on puisse tester »). Au Play : de l'argent pour John, des paniers dans le coffre du poulailler, des
    // œufs dans les nids (et d'autres régulièrement) ; trois candidats de loyautés différentes (CaractereIci) à embaucher par le dialogue.
    // Ses boutons et l'état de chaque employé (loyauté, verrou, ce qu'il fait) sont dans l'inspecteur, en Play (EssaiRecrutementEditeur).
    // Journal : Logs/Tests/recrutement.txt (chaque embauche, paie, prime, changement de loyauté, verrou, démission).
    public class EssaiRecrutement : MonoBehaviour
    {
        [Tooltip("L'argent de John au début de l'essai.")]
        [SerializeField, Min(0)] int argentDepart = 500;
        [Tooltip("Le poulailler de l'essai (ses nids reçoivent des œufs, son coffre des paniers).")]
        [SerializeField] Poulailler poulailler;
        [Tooltip("Le modèle des paniers mis dans le coffre (prefab Prefabs/Objets/Panier).")]
        [SerializeField] Panier modelePanier;
        [SerializeField, Min(0)] int paniersDansLeCoffre = 2;
        [Tooltip("Un seau mis dans le coffre au début (prefab Prefabs/Objets/Seau ; 2026-11-22, Benjamin) : pour une tâche de l'eau.")]
        [SerializeField] Recipient modeleSeau;
        [Tooltip("Un sac de graines mis dans le coffre au début (prefab Prefabs/Objets/SacGraines10kg) : pour une tâche des graines.")]
        [SerializeField] SacGraines modeleSac;
        [Tooltip("Œufs ajoutés dans les nids toutes les « minutes » (pour que le ramasseur ait du travail).")]
        [SerializeField, Min(0)] int oeufsAjoutes = 2;
        [SerializeField, Min(5f)] float secondesEntreOeufs = 45f;
        [Tooltip("Foin remis dans la grange toutes les « secondes » (personne ne va en chercher dans cette scène ; 0 : elle finit par se vider).")]
        [SerializeField, Min(0f)] float foinAjoute = 100f;
        [SerializeField, Min(5f)] float secondesEntreFoin = 60f;
        [Tooltip("L'automatisation dans le journal : les niveaux des abreuvoirs et des râteliers, toutes les … secondes.")]
        [SerializeField, Min(5f)] float secondesEntreNiveaux = 30f;
        // Ce que « TOUT LANCER » a déjà ajouté à cette scène (PaturagesEssaiRecrutement) : chaque ajout ne se fait qu'une fois.
        [SerializeField, HideInInspector] int versionPaturages;
        public int VersionPaturages => versionPaturages;

        const string Journal = "Logs/Tests/recrutement.txt";
        Temps temps;
        float prochainsOeufs, prochainFoin, prochainsNiveaux;
        // ce que chaque employé faisait la dernière fois (le journal n'écrit que les changements)
        readonly System.Collections.Generic.Dictionary<Employe, string> dernieres = new System.Collections.Generic.Dictionary<Employe, string>();

        void OnEnable() => Employe.Evenement += Noter;
        void OnDisable() => Employe.Evenement -= Noter;

        void Start()
        {
            temps = FindAnyObjectByType<Temps>();
            Argent.Restaurer(argentDepart);
            if (poulailler)
            {
                poulailler.AjouterOeufs(oeufsAjoutes * 2);
                var coffre = poulailler.GetComponentInChildren<Stockage>();
                for (int i = 0; coffre && modelePanier && i < paniersDansLeCoffre && coffre.CaseLibre >= 0; i++)
                {
                    var p = modelePanier.Copier();
                    if (p) coffre.Remplacer(coffre.CaseLibre, p);
                }
                // un seau et un sac de graines de 10 kg, dans le même coffre
                if (coffre && modeleSeau && coffre.CaseLibre >= 0)
                {
                    var seau = modeleSeau.Copier();
                    if (seau) coffre.Remplacer(coffre.CaseLibre, seau);
                }
                if (coffre && modeleSac && coffre.CaseLibre >= 0)
                {
                    var sac = modeleSac.Nouveau();
                    if (sac) coffre.Remplacer(coffre.CaseLibre, sac);
                }
                if (coffre && (!modeleSeau || !modeleSac))
                    Debug.LogWarning("Essai du recrutement : il manque le modèle du seau ou du sac (relance « TOUT LANCER : le recrutement » pour les brancher).", this);
                if (!coffre) Debug.LogWarning("Essai du recrutement : le poulailler n'a pas de coffre : le ramasseur n'aura pas de panier.", this);
            }
            prochainsOeufs = Time.time + secondesEntreOeufs;
            prochainFoin = Time.time + secondesEntreFoin;
            prochainsNiveaux = Time.time + secondesEntreNiveaux;
            // un seau dans le coffre de chaque pâturage et de chaque box (2026-11-24 : pour pouvoir automatiser l'eau partout)
            var coffres = new System.Collections.Generic.List<Stockage>();
            foreach (var p in Paturage.Tous) coffres.Add(p.GetComponentInChildren<Stockage>());
            foreach (var b in BoxCheval.Tous) coffres.Add(b.GetComponentInChildren<Stockage>());
            foreach (var c in coffres)
            {
                if (!c || !modeleSeau || c.CaseLibre < 0) continue;
                var seau = modeleSeau.Copier();
                if (seau) c.Remplacer(c.CaseLibre, seau);
            }
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Journal));
                File.WriteAllText(Journal, $"Essai du recrutement — {System.DateTime.Now:yyyy-MM-dd HH:mm:ss}\n" +
                    $"Réglages : verrou {R.seuilVerrouLoyaute} ; râle si ≤ {R.seuilRaleLoyaute} (chance {R.chanceRaleAuSeuil:P0} → {R.chanceRaleAZero:P0} à 0) ; " +
                    $"démission possible si ≤ {R.seuilDemissionPossible} ({R.chanceDemissionAuSeuil:P0} → {R.chanceDemissionAZero:P0}) ; " +
                    $"jour payé +0, pas payé -{R.perteLoyauteJourNonPaye} ; prime {R.primeEmploye} $ → +{R.gainLoyautePrime}, tous les {R.joursEntrePrimes} jours\n");
                foreach (var e in Employe.Tous)
                    File.AppendAllText(Journal, $"  candidat {e.Nom} : trait Loyauté {CaracterePnj.De(e.transform).loyaute}\n");
            }
            catch (System.Exception ex) { Debug.LogWarning($"Essai du recrutement : journal impossible ({ex.Message})."); }
            if (!string.IsNullOrEmpty(aReprendre)) StartCoroutine(Reprendre());
        }

        // ───── L'essai de la SAUVEGARDE des employés (2026-11-25) : leur état est écrit comme dans une vraie sauvegarde (texte), la scène est
        // relancée à neuf, puis il est relu ; le journal compare avant et après. ─────
        [System.Serializable]
        class Photo
        {
            public int jour;
            public float heure;
            public System.Collections.Generic.List<EmployeSauve> employes = new System.Collections.Generic.List<EmployeSauve>();
        }

        static string aReprendre;

        public void SauverEtRelancer()
        {
            var photo = new Photo { jour = temps ? temps.Jour : 1, heure = temps ? temps.Heure : 8f };
            foreach (var e in Employe.Tous) if (e) photo.employes.Add(e.Sauver());
            aReprendre = JsonUtility.ToJson(photo);
#if UNITY_EDITOR
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path,
                new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
#endif
        }

        System.Collections.IEnumerator Reprendre()
        {
            yield return null;
            yield return null;
            var photo = JsonUtility.FromJson<Photo>(aReprendre);
            aReprendre = null;
            if (temps) temps.Restaurer(photo.jour, photo.heure);
            Employe.RestaurerTous(photo.employes);
            foreach (var avant in photo.employes)
            {
                Employe e = null;
                foreach (var x in Employe.Tous) if (x && x.Nom == avant.nom) e = x;
                if (!e) { Ecrire($"SAUVEGARDE {avant.nom} : plus dans la scène"); continue; }
                var apres = e.Sauver();
                string Taches(EmployeSauve s)
                {
                    string r = "";
                    foreach (var t in s.taches) r += $" [{(TypeTache)t.type} : {t.zone.chemin} / {t.prise.chemin} / {t.lieu.chemin} / {t.provision.chemin} / {t.depot.chemin}]";
                    return r;
                }
                string Resume(EmployeSauve s) => $"embauché {s.recrute}, {s.salaire} $, loyauté {s.loyaute:0} (verrou {s.loyauteVerrouillee}), payé jour {s.jourPaye}, râle {s.jourRale}, prime {s.jourPrime}, "
                                                 + $"refus {s.jourRefus}, terrain « {s.terrain.chemin} », tâches{Taches(s)}";
                string a = Resume(avant), b = Resume(apres);
                Ecrire(a == b ? $"SAUVEGARDE {avant.nom} : IDENTIQUE ({a})" : $"SAUVEGARDE {avant.nom} : DIFFÉRENT\n    avant : {a}\n    après : {b}");
            }
        }

        static void Ecrire(string ligne)
        {
            Debug.Log("Ranch : essai du recrutement : " + ligne);
            try { File.AppendAllText(Journal, ligne + "\n"); } catch (System.Exception) { }
        }

        static ReglagesRanch R => ReglagesRanch.Charges;

        void Update()
        {
            if (poulailler && Time.time >= prochainsOeufs)
            {
                prochainsOeufs = Time.time + secondesEntreOeufs;
                poulailler.AjouterOeufs(oeufsAjoutes);
            }
            if (Time.time >= prochainFoin)
            {
                prochainFoin = Time.time + secondesEntreFoin;
                foreach (var g in FindObjectsByType<Grange>(FindObjectsSortMode.None))
                    if (g.Contenu.nourriture) g.AjouterAuStock(g.Contenu.nourriture, foinAjoute, 0f);
            }
            SuivreAutomatisation();
        }

        // Le journal de l'automatisation : chaque changement de ce que fait un employé, et régulièrement les niveaux de chaque enclos.
        void SuivreAutomatisation()
        {
            bool auTravail = false;
            foreach (var e in Employe.Tous)
            {
                if (!e.Recrute) continue;
                auTravail |= e.Taches.Count > 0;
                string activite = e.Activite ?? "";
                if (dernieres.TryGetValue(e, out var avant) && avant == activite) continue;
                dernieres[e] = activite;
                Noter2($"[{Quand}] {e.Nom} ({e.transform.position.x:0},{e.transform.position.z:0}) : {activite}");
            }
            if (!auTravail || Time.time < prochainsNiveaux) return;
            prochainsNiveaux = Time.time + secondesEntreNiveaux;
            var texte = new System.Text.StringBuilder($"[{Quand}] niveaux :");
            foreach (var p in Paturage.Tous)
            {
                texte.Append($" {p.NomAffiche}");
                foreach (var a in p.Abreuvoirs) texte.Append($" eau {a.Niveau:P0}");
                foreach (var r in p.Rateliers) if (r) texte.Append($" foin {(r.CapacitePlace > 0f ? r.Contenu.quantite / r.CapacitePlace : 0f):P0}");
                texte.Append($" ({p.Occupants} bêtes) ;");
            }
            foreach (var b in BoxCheval.Tous)
                texte.Append($" {b.name} eau {(b.Bac ? b.Bac.Niveau : 0f):P0} foin {(b.Manger && b.Manger.CapacitePlace > 0f ? b.Manger.Contenu.quantite / b.Manger.CapacitePlace : 0f):P0} ;");
            foreach (var q in Poulailler.Tous) texte.Append($" {q.name} {q.Oeufs} œufs ;");
            Noter2(texte.ToString());
        }

        string Quand => temps ? $"jour {temps.Jour} {Temps.FormatHeure(temps.Heure)}" : "";

        void Noter(Employe e, string quoi)
        {
            string ligne = $"[{Quand}]{e.Nom} : {quoi}";
            Debug.Log("Ranch : recrutement : " + ligne, e);
            try { File.AppendAllText(Journal, ligne + "\n"); } catch (System.Exception) { }
        }

        // ───── Les boutons de l'inspecteur ─────

        public void PasserAuJourSuivant()
        {
            if (!temps) return;
            temps.Dormir();
            Noter2($"→ jour {temps.Jour}");
        }

        public void Heure(float h)
        {
            if (temps) temps.Restaurer(temps.Jour, h);
        }

        public void DonnerArgent(int montant) => Argent.Ajouter(montant);

        void Noter2(string quoi)
        {
            try { File.AppendAllText(Journal, $"{quoi}\n"); } catch (System.Exception) { }
        }
    }
}

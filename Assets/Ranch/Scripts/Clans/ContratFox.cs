using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // Les sortes de services des Fox (toujours ajouter à la FIN : enum sérialisé).
    // (Bete : la mission « Livrer des bêtes aux Fox », retirée le 2026-11-29 à la demande de Benjamin ; la valeur reste pour l'ordre)
    public enum GenreServiceFox { Habitant, Oeufs, Bete, Demenagement }

    // Une mission due aux Fox : son nom (l'objectif affiché), sa sorte, combien de fois (un seul objectif « nom · 0 / 2 »), une quantité
    // (œufs à chaque fois…). Réglé dans ReglagesRanch > Contrat des Fox.
    [System.Serializable]
    public class ServiceFox
    {
        [Tooltip("Ce que dit l'objectif à gauche (une phrase courte : quoi faire).")]
        public string nom = "Service des Fox";
        public GenreServiceFox genre;
        [Tooltip("Combien de fois la faire (2 : un seul objectif « … · 0 / 2 »).")]
        [Min(1)] public int nombre = 1;
        [Tooltip("La quantité à chaque fois (œufs…).")]
        [Min(1)] public int quantite = 1;
    }

    // Le CONTRAT des Fox (Docs/ContratFox.md ; validé le 2026-11-12/13, ClansMecaniques.md bloc ★) : les Fox rachètent la dette des
    // Hill (Dette.Racheter, dans le dialogue du PATRON) ; en échange le joueur leur doit des services avant une date (8 semaines).
    //  - Les services sont DONNÉS par la secrétaire (2026-11-13, Benjamin : « il parle à la secrétaire et elle lui dit ce qu'il faut
    //    faire ») : chaque MISSION devient un OBJECTIF avec son nom (Benjamin : « n'affiche pas 0/6, affiche chaque mission ») ; une mission
    //    à faire plusieurs fois = un seul objectif « nom · 0 / 2 » (Benjamin : « deux missions pareilles, raccourcis-les »).
    //  - Un service fait (carte de dialogue « Service des Fox : réussi », plus tard les livraisons) : son objectif se coche ; Fox +3,
    //    Hill −1, Reed −1 (réglable). Tous faits : le contrat est rempli.
    //  - La date passée : chaque service pas fait prend une croix rouge ; Fox −10 par service (réglable) ; le contrat est raté. Pas
    //    d'interdiction : les terres des Fox suivent le statut (agence).
    // Posé tout seul dans les mêmes scènes que la dette (ReglagesRanch.scenesAvecDette).
    public class ContratFox : MonoBehaviour
    {
        const string PrefixeObjectif = "contrat_fox_";

        // (Annule : ajouté le 2026-11-29, annulé chez le patron ; sauvé en nombre : toujours ajouter à la fin)
        public enum Etat { Aucun, EnCours, Rempli, Rate, Annule }

        static ContratFox instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Oublier() => instance = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Brancher() => PoseAutomatique.Abonner<ContratFox>("Contrat des Fox", scene =>
        {
            var r = ReglagesRanch.Charges;
            return r && r.SceneAvecDette(scene.name);
        });

        [Header("État (lecture en Play)")]
        [SerializeField] Etat etat;
        [Tooltip("La secrétaire a donné les services (leurs objectifs sont affichés).")]
        [SerializeField] bool donnes;
        [Tooltip("Un par service à rendre (chaque mission en compte « nombre », dans l'ordre des réglages) : fait ou non.")]
        [SerializeField] List<bool> faits = new List<bool>();
        [Tooltip("Le dernier jour de jeu pour faire les services.")]
        [SerializeField] int jourLimite;
        [Tooltip("L'argent des habitants que le joueur porte POUR les Fox ($ ; pas dans son argent : il ne peut pas le garder).")]
        [SerializeField] int argentPorte;
        [Tooltip("Combien d'habitants ont payé sans que l'argent soit encore remis au patron (un service chacun, compté à la remise).")]
        [SerializeField] int paiementsPortes;
        [Tooltip("Les maisons des habitants à faire payer (numéro du « Lot » dans le quartier résidentiel), tirées au hasard.")]
        [SerializeField] List<int> maisons = new List<int>();
        [Tooltip("Pour chaque maison : l'habitant a payé.")]
        [SerializeField] List<bool> maisonsPayees = new List<bool>();

        [Tooltip("Les maisons des habitants qui attendent des œufs (numéro du « Lot »), tirées au hasard, autres que celles à faire payer.")]
        [SerializeField] List<int> maisonsOeufs = new List<int>();
        [Tooltip("Pour chaque maison qui attend des œufs : livrée.")]
        [SerializeField] List<bool> maisonsLivrees = new List<bool>();

        readonly List<GameObject> debiteursPoses = new List<GameObject>();
        readonly List<GameObject> clientsPoses = new List<GameObject>();

        Temps temps;

        // ───── Ce que le reste du jeu lit ─────

        public static Etat EtatActuel => instance ? instance.etat : Etat.Aucun;
        public static bool EnCours => EtatActuel == Etat.EnCours;
        public static bool Donnes => instance && instance.donnes;
        public static int ServicesFaits => instance ? instance.faits.FindAll(f => f).Count : 0;
        public static int ServicesDus => instance ? instance.faits.Count : 0;
        public static int ServicesRestants => ServicesDus - ServicesFaits;
        public static int JourLimite => instance ? instance.jourLimite : 0;

        static ReglagesRanch Reglages => ReglagesRanch.Charges;
        static ServiceFox[] Liste => Reglages && Reglages.servicesFox != null ? Reglages.servicesFox : new ServiceFox[0];

        // ───── Le rachat (dialogue du patron : « Les Fox rachètent la dette du joueur ») ─────

        // LE CONTRAT COMMUN (2026-11-29, Benjamin : « la dette effacée à la fin, une fois les services faits ; fais la même chose pour les
        // Fox » ; « un seul contrat à la fois » ; « 3 jours ») : le patron ACCEPTE le contrat (la carte s'appelle toujours « Les Fox
        // rachètent la dette ») ; la dette n'est rachetée qu'À LA FIN (Remplir) ; en attendant, les échéances des Hill continuent.
        // L'offre se montre s'il reste une dette envers les Hill (pas rachetée, pas effacée) et pas de contrat Fox en cours ; un contrat chez
        // les Reed GRISE le choix (ContratsDesClans.Libre).
        public static bool PeutRacheter => PeutProposer && ContratsDesClans.Libre;
        public static bool PeutProposer => instance && (instance.etat == Etat.Aucun || instance.etat == Etat.Annule)
                                           && Dette.Existe && !Dette.Finie && !Dette.Rachetee && !Dette.EffaceeParReed;

        public static bool Racheter()
        {
            if (!PeutRacheter) return false;
            var r = Reglages;
            instance.etat = Etat.EnCours;
            instance.donnes = false;
            int total = 0;
            foreach (var s in Liste) total += Mathf.Max(1, s.nombre);
            instance.faits = new List<bool>(new bool[Mathf.Max(1, total)]);
            instance.jourLimite = instance.Jour + (r ? Mathf.Max(1, r.joursContratClans) : 3) - 1;
            AjouterAuBureau(CleSecretaire, TexteSecretaire);
            Debug.Log($"Ranch : contrat des Fox accepté : {total} services avant la fin du jour {instance.jourLimite} (la dette sera rachetée à la fin).");
            return true;
        }

        // ANNULER chez le patron (2026-11-29, Benjamin : « pour changer, il faut aller voir le patron des Fox et annuler ») : Fox
        // −`perteAnnulerContrat`, les services faits ne comptent plus, tout ce que le contrat avait posé est retiré.
        public static bool Annuler()
        {
            if (!EnCours) return false;
            instance.Arreter();
            instance.etat = Etat.Annule;
            var r = Reglages;
            instance.StartCoroutine(instance.PerteApresConversation(r ? r.perteAnnulerContrat : 10f));
            Debug.Log("Ranch : contrat des Fox annulé chez le patron.");
            return true;
        }

        // Retire objectifs, habitants, affaires et mission du déménagement ; l'argent porté est perdu.
        void Arreter()
        {
            Objectifs.Retirer(CleSecretaire);
            Objectifs.Retirer(CleArgent);
            for (int m = 0; m < Liste.Length; m++) Objectifs.Retirer(PrefixeObjectif + m);
            foreach (var o in debiteursPoses) if (o) Destroy(o);
            foreach (var o in clientsPoses) if (o) Destroy(o);
            foreach (var o in demenagementPoses) if (o) Destroy(o);
            debiteursPoses.Clear(); clientsPoses.Clear(); demenagementPoses.Clear();
            maisons.Clear(); maisonsPayees.Clear(); maisonsOeufs.Clear(); maisonsLivrees.Clear();
            demenagementDepart = demenagementArrivee = -1;
            zoneTaille = Vector2.zero;
            donnes = false;
            argentPorte = 0;
            paiementsPortes = 0;
        }

        System.Collections.IEnumerator PerteApresConversation(float perte)
        {
            var mains = FindAnyObjectByType<Mains>();
            for (float limite = Time.unscaledTime + 120f; mains && (mains.MenuOuvert || mains.Occupe) && Time.unscaledTime < limite;) yield return null;
            yield return new WaitForSecondsRealtime(0.5f);
            if (!mains) mains = FindAnyObjectByType<Mains>();
            if (mains) StatutSocial.Changer(mains, Clan.Fox, -perte);
        }

        // Après le rachat, un objectif pour aller voir la secrétaire (2026-11-13, Benjamin : « le joueur peut oublier, partir ») ; coché
        // quand elle donne les services.
        const string CleSecretaire = "contrat_fox_secretaire", TexteSecretaire = "Parler à la secrétaire des Fox";

        // ───── Les services donnés (dialogue de la secrétaire : « Donner les services des Fox ») ─────

        public static bool PeutDonner => EnCours && !instance.donnes;

        public static bool DonnerServices()
        {
            if (!PeutDonner) return false;
            instance.donnes = true;
            Objectifs.Cocher(CleSecretaire);
            instance.Afficher();
            instance.ChoisirMaisons();
            instance.ChoisirMaisonsOeufs();
            instance.PoserDebiteurs();
            instance.PoserClients();
            instance.ChoisirDemenagement();
            instance.PoserDemenagement(null);
            return true;
        }

        // ───── Les maisons des habitants (2026-11-13, Benjamin : « prends une maison au hasard pour la mission ») ─────

        // Les maisons du quartier résidentiel des Fox (QuartierResidentiel).
        static List<Transform> Lots() => QuartierResidentiel.Lots();

        // Une maison différente par habitant à faire payer, au hasard.
        void ChoisirMaisons()
        {
            maisons.Clear();
            maisonsPayees.Clear();
            int n = 0;
            foreach (var s in Liste) if (s.genre == GenreServiceFox.Habitant) n += Mathf.Max(1, s.nombre);
            var libres = new List<int>();
            for (int i = 0; i < Lots().Count; i++) libres.Add(i);
            for (int k = 0; k < n && libres.Count > 0; k++)
            {
                int j = Random.Range(0, libres.Count);
                maisons.Add(libres[j]);
                maisonsPayees.Add(false);
                libres.RemoveAt(j);
            }
            if (n > 0 && maisons.Count == 0) Debug.LogWarning("Ranch : contrat des Fox : pas de maison (« Lot » sous « Quartier résidentiel ») dans la scène pour les habitants à faire payer.");
        }

        // Chaque habitant attend sur le porche de sa maison, face à la rue (le prefab de la liste ReglagesRanch.habitantsDebiteursFox, un
        // différent par maison tant qu'il y en a : chacun sa fiche).
        void PoserDebiteurs()
        {
            foreach (var d in debiteursPoses) if (d) Destroy(d);
            debiteursPoses.Clear();
            var r = Reglages;
            var modeles = r ? r.habitantsDebiteursFox : null;
            if (maisons.Count == 0) return;
            if (modeles == null || modeles.Length == 0)
            {
                Debug.LogWarning("Ranch : contrat des Fox : aucun habitant à poser (ReglagesRanch > Contrat des Fox > Habitants Debiteurs Fox ; Ranch > PNJ > Créer le prefab HabitantDebiteurFox).");
                return;
            }
            var lots = Lots();
            for (int k = 0; k < maisons.Count; k++)
            {
                if (maisons[k] < 0 || maisons[k] >= lots.Count) continue;
                var modele = modeles[k % modeles.Length];
                if (!modele) continue;
                var lot = lots[maisons[k]];
                Vector3 place = QuartierResidentiel.DevantPorte(lot);
                var habitant = Instantiate(modele, place, Quaternion.LookRotation(lot.forward, Vector3.up));
                habitant.name = $"{modele.name} (maison {maisons[k]})";
                var debiteur = habitant.GetComponentInChildren<DebiteurFox>(true);
                if (!debiteur) debiteur = habitant.AddComponent<DebiteurFox>();
                debiteur.Habiter(maisons[k]);
                debiteursPoses.Add(habitant);
            }
        }

        // Les maisons des habitants à faire payer (numéro du « Lot ») : l'essai y amène John.
        public static IReadOnlyList<int> MaisonsDebiteurs => instance ? instance.maisons : new List<int>();
        // Celles des habitants qui attendent des œufs (la fenêtre de debug y téléporte).
        public static IReadOnlyList<int> MaisonsOeufs => instance ? instance.maisonsOeufs : new List<int>();

        public static bool MaisonPayee(int maison)
        {
            if (!instance) return false;
            int k = instance.maisons.IndexOf(maison);
            return k >= 0 && k < instance.maisonsPayees.Count && instance.maisonsPayees[k];
        }

        // ───── Livrer des œufs aux résidences (2026-11-28, Benjamin : un habitant sur son porche ; « on donne seulement les œufs et pas
        // le panier : les œufs dans le panier se vident quand on lui donne ») ─────

        // Une maison par livraison à faire, au hasard, parmi celles qui ne sont pas déjà prises par un habitant à faire payer.
        void ChoisirMaisonsOeufs()
        {
            maisonsOeufs.Clear();
            maisonsLivrees.Clear();
            int n = 0;
            foreach (var s in Liste) if (s.genre == GenreServiceFox.Oeufs) n += Mathf.Max(1, s.nombre);
            var libres = new List<int>();
            for (int i = 0; i < Lots().Count; i++) if (!maisons.Contains(i)) libres.Add(i);
            for (int k = 0; k < n && libres.Count > 0; k++)
            {
                int j = Random.Range(0, libres.Count);
                maisonsOeufs.Add(libres[j]);
                maisonsLivrees.Add(false);
                libres.RemoveAt(j);
            }
            if (n > 0 && maisonsOeufs.Count < n) Debug.LogWarning($"Ranch : contrat des Fox : seulement {maisonsOeufs.Count} maison(s) libre(s) pour {n} livraison(s) d'œufs (« Lot » sous « Quartier résidentiel »).");
        }

        // Chaque habitant qui attend des œufs est sur le porche de sa maison, face à la rue (ReglagesRanch.habitantsOeufsFox).
        void PoserClients()
        {
            foreach (var c in clientsPoses) if (c) Destroy(c);
            clientsPoses.Clear();
            var r = Reglages;
            var modeles = r ? r.habitantsOeufsFox : null;
            if (maisonsOeufs.Count == 0) return;
            if (modeles == null || modeles.Length == 0)
            {
                Debug.LogWarning("Ranch : contrat des Fox : aucun habitant qui attend des œufs (ReglagesRanch > Contrat des Fox > Habitants Oeufs Fox ; Ranch > PNJ > Créer le prefab HabitantOeufsFox).");
                return;
            }
            var lots = Lots();
            for (int k = 0; k < maisonsOeufs.Count; k++)
            {
                if (maisonsOeufs[k] < 0 || maisonsOeufs[k] >= lots.Count) continue;
                var modele = modeles[k % modeles.Length];
                if (!modele) continue;
                var lot = lots[maisonsOeufs[k]];
                var habitant = Instantiate(modele, QuartierResidentiel.DevantPorte(lot), Quaternion.LookRotation(lot.forward, Vector3.up));
                habitant.name = $"{modele.name} (maison {maisonsOeufs[k]})";
                var client = habitant.GetComponentInChildren<ClientOeufsFox>(true);
                if (!client) client = habitant.AddComponent<ClientOeufsFox>();
                client.Habiter(maisonsOeufs[k]);
                clientsPoses.Add(habitant);
                Debug.Log($"Ranch : contrat des Fox : {habitant.name} attend {OeufsDemandes} œufs (lot « {lot.name} »).");
            }
        }

        public static bool MaisonLivree(int maison)
        {
            if (!instance) return false;
            int k = instance.maisonsOeufs.IndexOf(maison);
            return k >= 0 && k < instance.maisonsLivrees.Count && instance.maisonsLivrees[k];
        }

        // Combien d'œufs demande la prochaine livraison (la « quantité » de la première mission d'œufs pas finie ; 6 par défaut).
        public static int OeufsDemandes
        {
            get
            {
                var liste = Liste;
                if (instance)
                    for (int k = 0; k < instance.faits.Count; k++)
                    {
                        int m = MissionDe(k);
                        if (!instance.faits[k] && m < liste.Length && liste[m].genre == GenreServiceFox.Oeufs) return Mathf.Max(1, liste[m].quantite);
                    }
                foreach (var s in liste) if (s.genre == GenreServiceFox.Oeufs) return Mathf.Max(1, s.quantite);
                return 6;
            }
        }

        // Les œufs de tous les paniers du joueur (celui en main compris : il est dans une case).
        public static int OeufsDuJoueur(Mains mains)
        {
            if (!mains || !mains.Inventaire) return 0;
            int total = 0;
            foreach (var objet in mains.Inventaire.Cases) if (objet is Panier panier) total += panier.Oeufs;
            return total;
        }

        // Livrer a un sens : contrat en cours, services donnés, une livraison d'œufs encore à faire.
        public static bool PeutLivrer => EnCours && instance.donnes && RestantsDe(GenreServiceFox.Oeufs) > 0;

        // L'habitant prend les œufs : ils sortent des paniers (celui en main d'abord), le panier reste au joueur ; le service compte tout
        // de suite (pas d'argent à rapporter). Faux (rien de pris) s'il n'a pas assez d'œufs.
        public static bool Livrer(ClientOeufsFox client, Mains mains)
        {
            if (!PeutLivrer || !client || !client.Attend || !mains) return false;
            int k = instance.maisonsOeufs.IndexOf(client.Maison);
            int demandes = OeufsDemandes;
            if (k < 0 || OeufsDuJoueur(mains) < demandes) return false;
            int reste = demandes;
            if (mains.Inventaire.EnMain is Panier enMain) while (reste > 0 && enMain.RetirerOeuf()) reste--;
            foreach (var objet in mains.Inventaire.Cases)
                if (objet is Panier panier) while (reste > 0 && panier.RetirerOeuf()) reste--;
            instance.maisonsLivrees[k] = true;
            ServiceReussi(GenreServiceFox.Oeufs);
            Debug.Log($"Ranch : contrat des Fox : {demandes} œufs livrés à la maison {client.Maison} ; reste {RestantsDe(GenreServiceFox.Oeufs)} livraison(s).");
            return true;
        }

        // Sauvegarde des livraisons : pour chaque maison, son numéro et livrée (1). Null : pas de contrat.
        public static int[] InstantaneOeufs()
        {
            if (!instance || instance.etat == Etat.Aucun) return null;
            var v = new List<int>();
            for (int k = 0; k < instance.maisonsOeufs.Count; k++)
            {
                v.Add(instance.maisonsOeufs[k]);
                v.Add(k < instance.maisonsLivrees.Count && instance.maisonsLivrees[k] ? 1 : 0);
            }
            return v.ToArray();
        }

        // Relu APRÈS Restaurer. Absent (partie d'avant les livraisons) avec des services donnés : les maisons sont tirées maintenant.
        public static void RestaurerOeufs(int[] valeurs)
        {
            if (!instance) return;
            instance.maisonsOeufs.Clear();
            instance.maisonsLivrees.Clear();
            if (valeurs != null)
                for (int i = 0; i + 1 < valeurs.Length; i += 2)
                {
                    instance.maisonsOeufs.Add(valeurs[i]);
                    instance.maisonsLivrees.Add(valeurs[i + 1] == 1);
                }
            if (instance.etat != Etat.EnCours || !instance.donnes) return;
            if (valeurs == null || valeurs.Length == 0) instance.ChoisirMaisonsOeufs();   // (JsonUtility relit un tableau absent comme vide)
            instance.PoserClients();
        }

        // ───── Le déménagement d'un locataire (2026-11-28, Benjamin : mission d'immobilier ; « push sur la carte principale » ;
        // Docs/Demenagement.md) : deux maisons du quartier tirées au hasard (pas celles des autres missions) ; devant l'ANCIENNE, le
        // locataire et ses affaires sur la pelouse ; devant la NOUVELLE, la zone de dépôt (cadre jaune, sur la pelouse : les maisons du
        // quartier ne s'ouvrent pas). Tout déposé : le service compte (DemenagementFox). ─────

        [Tooltip("Le déménagement : la maison de départ et celle d'arrivée (numéro du « Lot »), -1 : pas de déménagement.")]
        [SerializeField] int demenagementDepart = -1, demenagementArrivee = -1;

        readonly List<GameObject> demenagementPoses = new List<GameObject>();

        // Sur la pelouse devant la maison (repère du lot : façade vers +Z, porte en (−2, 0, 4), allée du garage vers x 5) : les affaires
        // entre le chemin et l'allée ; la zone de dépôt au même endroit chez la nouvelle maison.
        static readonly Vector3[] PlacesAffaires =
        {
            new Vector3(-0.6f, 0f, 6.0f), new Vector3(0.2f, 0f, 6.0f), new Vector3(1.0f, 0f, 6.0f),
            new Vector3(-0.6f, 0f, 6.8f), new Vector3(0.2f, 0f, 6.8f), new Vector3(1.0f, 0f, 6.8f),
            new Vector3(2.3f, 0f, 6.1f), new Vector3(2.3f, 0f, 7.6f), new Vector3(-0.6f, 0f, 7.6f), new Vector3(0.6f, 0f, 7.6f),
        };
        bool DemenagementAFaire => EnCours && donnes && RestantsDe(GenreServiceFox.Demenagement) > 0;

        // Les maisons du déménagement (numéro du « Lot » ; -1 : aucun) : l'essai y amène John.
        public static int DemenagementDepart => instance ? instance.demenagementDepart : -1;
        public static int DemenagementArrivee => instance ? instance.demenagementArrivee : -1;

        // ───── Une zone de dépôt OÙ RIEN NE GÊNE (2026-11-29, Benjamin : « fais en sorte que rien ne gêne dans la zone ; choisis une zone
        // où il n'y a rien dedans ») : sur la pelouse de la nouvelle maison, la première place (la plus proche de la place prévue devant la
        // porte) dont le volume (du sol à 2 m) ne touche AUCUN collider — arbre, clôture, voiture, boîte aux lettres, maison… (pas le sol, ni
        // les personnages, ni les affaires) — et dont le sol est à peu près plat ; sinon une zone plus petite ; sinon une autre maison. La place
        // choisie est sauvée (repère du lot). ─────

        [Tooltip("La zone de dépôt choisie (repère du lot d'arrivée) : son centre (x, z) et sa taille (x, z). Taille nulle : pas encore choisie.")]
        [SerializeField] Vector2 zoneCentre, zoneTaille;

        static readonly Vector2[] CentresZone =
        {
            new Vector2(0.8f, 7.2f), new Vector2(-0.5f, 7.2f), new Vector2(2f, 7.2f), new Vector2(0.8f, 6.7f), new Vector2(0.8f, 7.7f),
            new Vector2(-1.8f, 7.2f), new Vector2(3.2f, 7.2f), new Vector2(-3f, 7.2f), new Vector2(4.4f, 7.2f), new Vector2(-4.2f, 7.2f),
            new Vector2(-1.8f, 6.7f), new Vector2(3.2f, 6.7f), new Vector2(-3f, 7.7f), new Vector2(4.4f, 7.7f),
        };
        static readonly Vector2[] TaillesZone = { new Vector2(5f, 4.5f), new Vector2(4f, 3.5f), new Vector2(3.2f, 3f) };
        const float HauteurZone = 2f;

        // Ce qui gêne dans cette zone (null : rien, elle est libre).
        internal static string GeneDansZone(Transform lot, Vector2 centre, Vector2 taille)
        {
            // le sol : au centre et aux quatre coins ; trop en pente, ou sans sol : refusée
            float bas = float.MaxValue, haut = float.MinValue;
            for (int k = 0; k < 5; k++)
            {
                Vector2 d = k == 0 ? Vector2.zero : new Vector2((k & 1) == 0 ? -0.5f : 0.5f, k < 3 ? -0.5f : 0.5f) * taille;
                var p = lot.TransformPoint(new Vector3(centre.x + d.x, 0f, centre.y + d.y));
                if (!Physics.Raycast(p + Vector3.up * 4f, Vector3.down, out var sol, 10f, ~0, QueryTriggerInteraction.Ignore)) return "pas de sol";
                bas = Mathf.Min(bas, sol.point.y);
                haut = Mathf.Max(haut, sol.point.y);
            }
            if (haut - bas > 0.5f) return $"sol en pente ({haut - bas:0.00} m)";
            // le volume, de 25 cm au-dessus du point le plus bas jusqu'à 2 m (le sol et l'herbe ne comptent pas)
            float plancher = bas + 0.25f;
            var c = lot.TransformPoint(new Vector3(centre.x, 0f, centre.y));
            c.y = plancher + (HauteurZone - 0.25f) * 0.5f;
            var demi = new Vector3(taille.x * 0.5f, (HauteurZone - 0.25f) * 0.5f, taille.y * 0.5f);
            foreach (var col in Physics.OverlapBox(c, demi, lot.rotation, ~0, QueryTriggerInteraction.Ignore))
            {
                // le terrain : son sol ne gêne pas, mais ses ARBRES oui (ils n'ont pas de collider à eux)
                if (col is TerrainCollider)
                {
                    string arbre = ArbreDansZone(col.GetComponent<Terrain>(), lot, centre, taille);
                    if (arbre != null) return arbre;
                    continue;
                }
                if (col.GetComponentInParent<Joueur>() || col.GetComponentInParent<ObjetTransportable>() || col.GetComponentInParent<ApparencePnj>()
                    || col.GetComponentInParent<VendeurMenu>() || col.GetComponentInParent<CorpsPnj>()) continue;
                // le sol (une grande dalle plate sous la zone) ne gêne pas
                if (col.bounds.max.y <= plancher + 0.05f) continue;
                return col.name;
            }
            return null;
        }

        // Un arbre du terrain dans la zone (avec 50 cm de marge pour son tronc et ses branches basses) : « arbre du terrain » ; null : aucun.
        static string ArbreDansZone(Terrain terrain, Transform lot, Vector2 centre, Vector2 taille)
        {
            if (!terrain || !terrain.terrainData) return null;
            var donnees = terrain.terrainData;
            Vector3 origine = terrain.GetPosition(), dimensions = donnees.size;
            foreach (var arbre in donnees.treeInstances)
            {
                var p = origine + Vector3.Scale(arbre.position, dimensions);
                var local = lot.InverseTransformPoint(p);
                if (Mathf.Abs(local.x - centre.x) <= taille.x * 0.5f + 0.5f && Mathf.Abs(local.z - centre.y) <= taille.y * 0.5f + 0.5f)
                    return "arbre du terrain";
            }
            // (2026-12-08) les arbres dessinés en série (sortis du terrain)
            foreach (var p in ForetDesCollines.Pieds())
            {
                var local = lot.InverseTransformPoint(p);
                if (Mathf.Abs(local.x - centre.x) <= taille.x * 0.5f + 0.5f && Mathf.Abs(local.z - centre.y) <= taille.y * 0.5f + 0.5f)
                    return "arbre du terrain";
            }
            return null;
        }

        // La zone libre de ce lot (la plus proche de la place prévue, puis plus petite) ; faux : aucune.
        internal static bool ChercherZone(Transform lot, out Vector2 centre, out Vector2 taille, List<string> refus)
        {
            foreach (var t in TaillesZone)
                foreach (var c in CentresZone)
                {
                    string gene = GeneDansZone(lot, c, t);
                    if (gene == null) { centre = c; taille = t; return true; }
                    refus?.Add($"({c.x:0.0} ; {c.y:0.0}) {t.x:0.0}×{t.y:0.0} : {gene}");
                }
            centre = CentresZone[0];
            taille = TaillesZone[0];
            return false;
        }

        void ChoisirDemenagement()
        {
            demenagementDepart = demenagementArrivee = -1;
            zoneTaille = Vector2.zero;
            bool voulu = false;
            foreach (var s in Liste) if (s.genre == GenreServiceFox.Demenagement) voulu = true;
            if (!voulu) return;
            var lots = Lots();
            var libres = new List<int>();
            for (int i = 0; i < lots.Count; i++) if (!maisons.Contains(i) && !maisonsOeufs.Contains(i)) libres.Add(i);
            if (libres.Count < 2) { Debug.LogWarning("Ranch : contrat des Fox : pas assez de maisons libres pour le déménagement."); return; }
            int a = Random.Range(0, libres.Count);
            demenagementDepart = libres[a];
            libres.RemoveAt(a);
            // l'arrivée : une maison au hasard DONT LA PELOUSE A UNE ZONE LIBRE
            for (int i = libres.Count - 1; i > 0; i--) { int j = Random.Range(0, i + 1); (libres[i], libres[j]) = (libres[j], libres[i]); }
            var refus = new List<string>();
            foreach (int candidat in libres)
            {
                var r = new List<string>();
                if (ChercherZone(lots[candidat], out var c, out var t, r))
                {
                    demenagementArrivee = candidat;
                    zoneCentre = c;
                    zoneTaille = t;
                    Debug.Log($"Ranch : contrat des Fox : zone de dépôt libre devant la maison {candidat} : centre ({c.x:0.0} ; {c.y:0.0}) du lot, {t.x:0.0} × {t.y:0.0} m" +
                              (r.Count > 0 ? $" (places écartées : {string.Join(" ; ", r.GetRange(0, Mathf.Min(4, r.Count)))}{(r.Count > 4 ? "…" : "")})" : "") + ".");
                    return;
                }
                refus.Add($"maison {candidat}");
            }
            // aucune pelouse libre : la place prévue, quand même (rare)
            demenagementArrivee = libres[0];
            zoneCentre = CentresZone[0];
            zoneTaille = TaillesZone[0];
            Debug.LogWarning($"Ranch : contrat des Fox : AUCUNE zone de dépôt libre ({string.Join(", ", refus)}) : la place prévue devant la maison {demenagementArrivee}, même encombrée.");
        }

        // Pose le locataire, ses affaires (au départ, ou là où la sauvegarde les a laissées : « etats ») et la mission devant la nouvelle maison.
        void PoserDemenagement(int[] etats)
        {
            foreach (var o in demenagementPoses) if (o) Destroy(o);
            demenagementPoses.Clear();
            if (!DemenagementAFaire || demenagementDepart < 0 || demenagementArrivee < 0) return;
            var lots = Lots();
            if (demenagementDepart >= lots.Count || demenagementArrivee >= lots.Count) return;
            var r = Reglages;
            if (!r || r.affairesDemenagement == null || r.affairesDemenagement.Length == 0)
            {
                Debug.LogWarning("Ranch : contrat des Fox : pas d'affaires pour le déménagement (ReglagesRanch > Contrat des Fox > Affaires Demenagement ; lance une fois « TOUT LANCER : le déménagement » pour créer les prefabs).");
                return;
            }
            var depart = lots[demenagementDepart];
            var arrivee = lots[demenagementArrivee];
            // le locataire, devant sa porte, face à la rue
            if (r.locataireDemenagement)
            {
                var l = Instantiate(r.locataireDemenagement, QuartierResidentiel.DevantPorte(depart), Quaternion.LookRotation(depart.forward, Vector3.up));
                l.name = "Locataire qui déménage";
                demenagementPoses.Add(l);
            }
            // ses affaires
            var affaires = new List<ObjetTransportable>();
            var aRanger = new List<(ObjetTransportable, Vector3)>();
            for (int i = 0; i < r.affairesDemenagement.Length; i++)
            {
                var modele = r.affairesDemenagement[i];
                if (!modele) continue;
                Vector3 position;
                Quaternion rotation;
                int etat = 0;
                int k = 3 + i * 5;
                if (etats != null && k + 4 < etats.Length)
                {
                    etat = etats[k];
                    position = new Vector3(etats[k + 1], etats[k + 2], etats[k + 3]) / 100f;
                    rotation = Quaternion.Euler(0f, etats[k + 4] / 10f, 0f);
                }
                else
                {
                    var place = PlacesAffaires[i % PlacesAffaires.Length];
                    position = QuartierResidentiel.AuSol(depart.TransformPoint(place), depart.position.y) + Vector3.up * 0.02f;
                    rotation = depart.rotation * Quaternion.Euler(0f, Random.Range(-12f, 12f), 0f);
                }
                var o = Instantiate(modele, position, rotation);
                o.name = $"{modele.name} (déménagement)";
                var affaire = o.GetComponent<ObjetTransportable>();
                if (!affaire) { Destroy(o); continue; }
                affaires.Add(affaire);
                demenagementPoses.Add(o);
                if (etat == 1) aRanger.Add((affaire, position));
            }
            // la mission, devant la nouvelle maison
            var mission = new GameObject("Déménagement des Fox (nouvelle maison)");
            mission.transform.SetPositionAndRotation(arrivee.position, arrivee.rotation);
            var demenagement = mission.AddComponent<DemenagementFox>();
            int m = MissionDuGenre(GenreServiceFox.Demenagement);
            // la zone : celle choisie (libre) ; pas encore choisie (partie d'avant) : cherchée maintenant
            if (zoneTaille.x <= 0f && !ChercherZone(arrivee, out zoneCentre, out zoneTaille, null))
                Debug.LogWarning($"Ranch : contrat des Fox : pas de zone de dépôt libre devant la maison {demenagementArrivee} : la place prévue, même encombrée.");
            demenagement.Configurer(affaires, new Vector3(zoneCentre.x, HauteurZone * 0.5f, zoneCentre.y), new Vector3(zoneTaille.x, HauteurZone, zoneTaille.y),
                PrefixeObjectif + m, m >= 0 ? Liste[m].nom : "Aider un locataire à déménager");
            demenagementPoses.Add(mission);
            demenagement.Commencer();
            // celles qui étaient dans le coffre d'un véhicule : remises dedans (une image après : les véhicules sont relus)
            if (aRanger.Count > 0) StartCoroutine(RemettreDansLesCoffres(aRanger));
            Debug.Log($"Ranch : contrat des Fox : déménagement de la maison {demenagementDepart} vers la maison {demenagementArrivee} ({affaires.Count} affaires{(etats != null ? ", reprises de la sauvegarde" : "")}).");
        }

        System.Collections.IEnumerator RemettreDansLesCoffres(List<(ObjetTransportable affaire, Vector3 ou)> liste)
        {
            yield return null;
            foreach (var (affaire, ou) in liste)
            {
                if (!affaire) continue;
                CoffreVehicule meilleur = null;
                float d2 = 36f;   // à 6 m au plus
                foreach (var v in FindObjectsByType<Vehicule>(FindObjectsSortMode.None))
                {
                    var c = CoffreVehicule.De(v);
                    if (!c || c.CaseLibre < 0) continue;
                    float d = (v.transform.position - ou).sqrMagnitude;
                    if (d < d2) { d2 = d; meilleur = c; }
                }
                if (meilleur) meilleur.Remplacer(meilleur.CaseLibre, affaire);
                else affaire.transform.position = QuartierResidentiel.AuSol(ou, ou.y) + Vector3.up * 0.05f;   // plus de véhicule : posée là
            }
        }

        static int MissionDuGenre(GenreServiceFox genre)
        {
            for (int m = 0; m < Liste.Length; m++) if (Liste[m].genre == genre) return m;
            return -1;
        }

        // Sauvegarde : départ, arrivée, nombre d'affaires, puis par affaire : état (0 au sol ou portée, 1 dans un coffre), position (cm),
        // rotation (dixièmes de degré) ; puis la zone de dépôt (centre x, z et taille x, z, en cm, repère du lot). Null : pas de déménagement.
        public static int[] InstantaneDemenagement()
        {
            if (!instance || instance.demenagementDepart < 0) return null;
            var v = new List<int> { instance.demenagementDepart, instance.demenagementArrivee };
            var affaires = new List<ObjetTransportable>();
            foreach (var o in instance.demenagementPoses)
                if (o && o.TryGetComponent(out ObjetTransportable a)) affaires.Add(a);
            v.Add(affaires.Count);
            foreach (var a in affaires)
            {
                var p = a.transform.position;
                v.Add(a.EtatActuel == ObjetTransportable.Etat.Range ? 1 : 0);
                v.Add(Mathf.RoundToInt(p.x * 100f)); v.Add(Mathf.RoundToInt(p.y * 100f)); v.Add(Mathf.RoundToInt(p.z * 100f));
                v.Add(Mathf.RoundToInt(a.transform.eulerAngles.y * 10f));
            }
            v.Add(Mathf.RoundToInt(instance.zoneCentre.x * 100f)); v.Add(Mathf.RoundToInt(instance.zoneCentre.y * 100f));
            v.Add(Mathf.RoundToInt(instance.zoneTaille.x * 100f)); v.Add(Mathf.RoundToInt(instance.zoneTaille.y * 100f));
            return v.ToArray();
        }

        // Relu APRÈS Restaurer. Absent (partie d'avant) avec le déménagement encore à faire : les maisons sont tirées maintenant.
        public static void RestaurerDemenagement(int[] valeurs)
        {
            if (!instance) return;
            if (valeurs != null && valeurs.Length >= 3)
            {
                instance.demenagementDepart = valeurs[0];
                instance.demenagementArrivee = valeurs[1];
                // la zone, après les affaires (absente : partie d'avant, cherchée à la pose)
                int z = 3 + valeurs[2] * 5;
                instance.zoneTaille = Vector2.zero;
                if (z + 3 < valeurs.Length)
                {
                    instance.zoneCentre = new Vector2(valeurs[z], valeurs[z + 1]) / 100f;
                    instance.zoneTaille = new Vector2(valeurs[z + 2], valeurs[z + 3]) / 100f;
                }
                instance.PoserDemenagement(valeurs);
                return;
            }
            if (!instance.DemenagementAFaire) return;
            instance.ChoisirDemenagement();
            instance.PoserDemenagement(null);
        }

        // ───── Un service fait ─────

        // Le premier service pas encore fait (de cette sorte, si elle est donnée).
        public static bool ServiceReussi(GenreServiceFox? genre = null)
        {
            if (!EnCours || !instance.donnes) return false;
            var liste = Liste;
            int i = -1;
            for (int k = 0; k < instance.faits.Count; k++)
                if (!instance.faits[k] && (genre == null || (MissionDe(k) < liste.Length && liste[MissionDe(k)].genre == genre.Value))) { i = k; break; }
            if (i < 0) return false;
            instance.faits[i] = true;
            int mission = MissionDe(i);
            Objectifs.Ajouter(PrefixeObjectif + mission, instance.Texte(mission));   // le compte « 1 / 2 »
            if (instance.FaitsDe(mission) >= NombreDe(mission)) Objectifs.Cocher(PrefixeObjectif + mission);
            // (plus de statut à chaque service : le TOTAL à la fin du contrat, BilanDuContrat)
            // tout est fait : l'argent des habitants à rapporter d'abord (dernière étape), sinon le contrat est rempli
            if (ServicesRestants <= 0)
            {
                if (instance.paiementsPortes > 0) ArgentEnDernier();
                else Remplir();
            }
            return true;
        }

        // ───── Le bilan du contrat (2026-11-29, Benjamin : « on n'a aucun feedback à la fin ; au lieu d'ajouter des points à chaque tâche
        // faite, affiche le total à la fin des missions ») : les statuts changent UNE fois, à la fin (rempli, ou raté à la date) : Fox +gain
        // × services faits (− la pénalité des services manqués s'il est raté), Hill et Reed −perte × services faits ; APRÈS la conversation
        // en cours (le patron), pour que les barres du statut se voient (Fox d'abord, puis Hill, puis Reed). ─────

        static void Remplir()
        {
            if (!instance || instance.etat == Etat.Rempli) return;
            instance.etat = Etat.Rempli;
            // la dette envers les Hill est rachetée MAINTENANT, à la fin (2026-11-29) : « Payer la banque » se coche
            if (Dette.Existe && !Dette.Finie) Dette.Racheter();
            Debug.Log("Ranch : contrat des Fox rempli : dette envers les Hill rachetée.");
            instance.StartCoroutine(instance.BilanDuContrat(0));
        }

        System.Collections.IEnumerator BilanDuContrat(int manquants)
        {
            var mains = FindAnyObjectByType<Mains>();
            // la conversation (ou un menu) d'abord : les barres ne se verraient pas derrière
            for (float limite = Time.unscaledTime + 120f; mains && (mains.MenuOuvert || mains.Occupe) && Time.unscaledTime < limite;) yield return null;
            yield return new WaitForSecondsRealtime(0.5f);
            if (!mains) mains = FindAnyObjectByType<Mains>();
            if (!mains) yield break;
            var r = Reglages;
            int faits = ServicesFaits;
            // le gain : le total du contrat (pareil que les Reed, 2026-11-29), en part des services faits
            float fox = (r ? r.gainContratClans : 15f) * faits / Mathf.Max(1, ServicesDus) - (r ? r.perteFoxParServiceManque : 10f) * manquants;
            float hill = -(r ? r.perteHillParServiceFox : 1f) * faits, reed = -(r ? r.perteReedParServiceFox : 1f) * faits;
            StatutSocial.Changer(mains, Clan.Fox, fox);
            StatutSocial.Changer(mains, Clan.Hill, hill);
            StatutSocial.Changer(mains, Clan.Reed, reed);
            Debug.Log($"Ranch : contrat des Fox {(manquants > 0 || etat == Etat.Rate ? "raté" : "rempli")} : bilan ({faits} service(s) faits, {manquants} manqué(s)) : Fox {fox:+0;-0}, Hill {hill:+0;-0}, Reed {reed:+0;-0}.");
        }

        // ESSAI (2026-11-29, Benjamin : pour essayer la fin sans tout faire) : chaque service pas fait, SAUF ceux de cette sorte, est marqué
        // fait (comme s'il était réussi : objectifs, statuts) ; le déménagement en cours s'arrête. Rend le nombre marqué.
        public static int EssaiFaireToutSauf(GenreServiceFox garder)
        {
            if (!EnCours || !instance.donnes) return 0;
            int n = 0;
            foreach (GenreServiceFox genre in System.Enum.GetValues(typeof(GenreServiceFox)))
            {
                if (genre == garder) continue;
                while (RestantsDe(genre) > 0 && ServiceReussi(genre)) n++;
            }
            if (garder != GenreServiceFox.Demenagement && DemenagementFox.Actuel) DemenagementFox.Actuel.Arreter();
            Debug.Log($"Ranch : contrat des Fox (essai) : {n} service(s) marqué(s) faits ; reste {ServicesRestants} ({garder}).");
            return n;
        }

        // DEBUG (fenêtre [F8], 2026-11-29) : un habitant paie comme dans son dialogue (le premier posé qui doit encore) : son service compte,
        // l'argent est porté pour les Fox. Faux : personne à faire payer.
        public static bool EssaiFairePayerUn()
        {
            if (!instance) return false;
            foreach (var d in instance.debiteursPoses)
            {
                var debiteur = d ? d.GetComponentInChildren<DebiteurFox>(true) : null;
                if (debiteur && debiteur.Doit) return Encaisser(debiteur);
            }
            return false;
        }

        // L'étape finale : « Voir la secrétaire pour les missions » est affichée (tout est fait, l'argent est à rapporter).
        public static bool VoirSecretaireAffiche => EnCours && ArgentARemettre && ServicesRestants <= 0;

        // Combien de services de cette sorte restent à faire.
        public static int RestantsDe(GenreServiceFox genre)
        {
            if (!instance) return 0;
            var liste = Liste;
            int n = 0;
            for (int k = 0; k < instance.faits.Count; k++)
            {
                int m = MissionDe(k);
                if (!instance.faits[k] && m < liste.Length && liste[m].genre == genre) n++;
            }
            return n;
        }

        // ───── L'argent des habitants (2026-11-13, Benjamin : « il récupère la somme et doit l'emmener au patron ; il ne peut pas garder
        // les sous ») ─────

        public static int ArgentPorte => instance ? instance.argentPorte : 0;
        public static bool ArgentARemettre => instance && instance.paiementsPortes > 0;

        // Faire payer un habitant a un sens : contrat en cours, services donnés, et encore un habitant à faire payer.
        public static bool PeutEncaisser => EnCours && instance.donnes && RestantsDe(GenreServiceFox.Habitant) > 0;

        // Un habitant paie (2026-11-29, Benjamin : « la mission ne compte pas quand j'ai fini de parler avec le PNJ pour l'argent ; et
        // " Rapporter l'argent " s'affiche quand le joueur a fini toutes les missions ») : SON SERVICE COMPTE TOUT DE SUITE (« · 1 / 2 »,
        // statuts) ; la somme est portée pour les Fox ; quand TOUS les habitants ont payé, l'objectif « Rapporter l'argent au patron des
        // Fox » apparaît.
        public static bool Encaisser(DebiteurFox habitant)
        {
            if (!PeutEncaisser || !habitant || !habitant.Doit) return false;
            int k = instance.maisons.IndexOf(habitant.Maison);
            if (k < 0) return false;
            instance.maisonsPayees[k] = true;
            instance.argentPorte += Mathf.Max(0, habitant.Somme);
            instance.paiementsPortes++;
            ServiceReussi(GenreServiceFox.Habitant);   // (s'il était le dernier service, l'objectif de l'argent apparaît là)
            Debug.Log($"Ranch : contrat des Fox : l'habitant de la maison {habitant.Maison} a payé {habitant.Somme} $ (porté : {instance.argentPorte} $) ; " +
                      $"encore {ServicesRestants} service(s) avant de rapporter l'argent au patron.");
            return true;
        }

        // (2026-11-29, Benjamin : « Rapporter l'argent doit s'afficher quand TOUTES les missions sont faites ») : c'est la DERNIÈRE étape du
        // contrat : l'objectif apparaît quand plus aucun service n'est dû, et le contrat n'est rempli qu'une fois l'argent remis.
        static void ArgentEnDernier()
        {
            if (instance && instance.paiementsPortes > 0 && ServicesRestants <= 0) AjouterAuBureau(CleArgent, TexteArgent);
        }

        // Le joueur remet l'argent au PATRON : l'objectif de l'argent se coche (les services ont compté au paiement) ; plus rien de dû : le
        // contrat est rempli.
        public static bool RemettreArgent()
        {
            if (!EnCours || !ArgentARemettre) return false;
            Debug.Log($"Ranch : contrat des Fox : {instance.argentPorte} $ remis au patron.");
            instance.paiementsPortes = 0;
            instance.argentPorte = 0;
            Objectifs.Cocher(CleArgent);
            if (ServicesRestants <= 0) Remplir();
            return true;
        }

        // (2026-11-29, Benjamin : « au lieu de ça, affiche " Voir la secrétaire pour les missions " » : c'est elle qui l'emmène au patron ;
        // le lieu sur la boussole : l'agence)
        const string CleArgent = "contrat_fox_argent", TexteArgent = "Voir la secrétaire pour les missions";

        // Les tâches qui se font au bureau des Fox (la secrétaire, le patron) : leur lieu sur la boussole est l'agence, le bâtiment
        // « FOX REALTY » de Beckwood (2026-11-18 : les tâches suivies ont leur repère). Les services eux-mêmes n'ont pas encore de lieu.
        public const string NomAgence = "FOX REALTY";
        static Transform agence;

        static void AjouterAuBureau(string cle, string texte)
        {
            Objectifs.Ajouter(cle, texte);
            var lieu = LieuDuBureau();
            if (lieu) Objectifs.Placer(cle, lieu);
        }

        // OÙ EST LE BUREAU DES FOX (2026-11-29, Benjamin : « FOX REALTY me spawn au General Store » : « FOX REALTY » est la BOUTIQUE de Main
        // Street ; la secrétaire et le patron sont dans l'AGENCE près de la villa — Docs/ContratFox.md) : la secrétaire elle-même (le PNJ
        // dont le nom contient « Secretaire »), sinon le poste de la secrétaire de l'agence (« PosteSecretaire »), sinon l'objet « FOX REALTY ».
        public static Transform LieuDuBureau()
        {
            if (agence && agence.gameObject.activeInHierarchy) return agence;
            agence = null;
            foreach (var v in FindObjectsByType<VendeurMenu>(FindObjectsSortMode.None))
                if (v.name.IndexOf("Secretaire", System.StringComparison.OrdinalIgnoreCase) >= 0 || v.name.IndexOf("Secrétaire", System.StringComparison.OrdinalIgnoreCase) >= 0)
                { agence = v.transform; return agence; }
            foreach (var b in FindObjectsByType<BureauPatron>(FindObjectsSortMode.None))
            {
                foreach (var t in b.GetComponentsInChildren<Transform>(true))
                    if (t.name == "PosteSecretaire") { agence = t; return agence; }
            }
            var a = GameObject.Find(NomAgence);
            agence = a ? a.transform : null;
            return agence;
        }

        // ───── La sauvegarde ─────

        // état, donnés (1), jour limite, argent porté, paiements portés, nombre de services puis un par service (1 = fait), puis pour
        // chaque maison d'habitant : son numéro et payée (1) (null : pas de contrat ici)
        public static int[] Instantane()
        {
            if (!instance) return null;
            var v = new List<int> { (int)instance.etat, instance.donnes ? 1 : 0, instance.jourLimite, instance.argentPorte, instance.paiementsPortes, instance.faits.Count };
            foreach (bool f in instance.faits) v.Add(f ? 1 : 0);
            for (int k = 0; k < instance.maisons.Count; k++)
            {
                v.Add(instance.maisons[k]);
                v.Add(k < instance.maisonsPayees.Count && instance.maisonsPayees[k] ? 1 : 0);
            }
            return v.ToArray();
        }

        public static void Restaurer(int[] valeurs)
        {
            if (!instance || valeurs == null || valeurs.Length < 6) return;
            instance.etat = (Etat)valeurs[0];
            instance.donnes = valeurs[1] == 1;
            instance.jourLimite = valeurs[2];
            instance.argentPorte = valeurs[3];
            instance.paiementsPortes = valeurs[4];
            int n = Mathf.Clamp(valeurs[5], 0, valeurs.Length - 6);
            instance.faits = new List<bool>();
            for (int i = 0; i < n; i++) instance.faits.Add(valeurs[6 + i] == 1);
            instance.maisons.Clear();
            instance.maisonsPayees.Clear();
            for (int i = 6 + n; i + 1 < valeurs.Length; i += 2)
            {
                instance.maisons.Add(valeurs[i]);
                instance.maisonsPayees.Add(valeurs[i + 1] == 1);
            }
            if (instance.etat == Etat.EnCours && instance.donnes) { instance.Afficher(); instance.PoserDebiteurs(); }
            else if (instance.etat == Etat.EnCours) AjouterAuBureau(CleSecretaire, TexteSecretaire);
            if (instance.etat == Etat.EnCours) ArgentEnDernier();
        }

        // ───── Le temps qui passe ─────

        int Jour => temps ? temps.Jour : 1;

        void Awake()
        {
            if (instance && instance != this) { Destroy(this); return; }
            instance = this;
        }

        void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        void Start() => temps = FindAnyObjectByType<Temps>();

        // Les destinations sur la boussole (2026-11-28, Benjamin : « mettre les destinations dans la boussole comme d'habitude ») : un
        // objectif n'a qu'un lieu, la mission vise donc l'habitant qui attend encore le plus PROCHE du joueur (revu toutes les 0,5 s).
        float prochainRepere;

        void PlacerReperes()
        {
            if (Time.time < prochainRepere) return;
            prochainRepere = Time.time + 0.5f;
            var joueur = FindAnyObjectByType<Mains>();
            Vector3 ici = joueur ? joueur.transform.position : Vector3.zero;
            Transform debiteur = PlusProche(debiteursPoses, ici, g => { var d = g.GetComponentInChildren<DebiteurFox>(true); return d && d.Doit; });
            Transform client = PlusProche(clientsPoses, ici, g => { var c = g.GetComponentInChildren<ClientOeufsFox>(true); return c && c.Attend; });
            for (int m = 0; m < Liste.Length; m++)
            {
                if (FaitsDe(m) >= NombreDe(m)) continue;
                if (Liste[m].genre == GenreServiceFox.Oeufs) Objectifs.Placer(PrefixeObjectif + m, client);
                else if (Liste[m].genre == GenreServiceFox.Habitant) Objectifs.Placer(PrefixeObjectif + m, debiteur);
            }
        }

        static Transform PlusProche(List<GameObject> poses, Vector3 ici, System.Predicate<GameObject> attend)
        {
            Transform meilleur = null;
            float d2 = float.MaxValue;
            foreach (var g in poses)
            {
                if (!g || !attend(g)) continue;
                float d = (g.transform.position - ici).sqrMagnitude;
                if (d < d2) { d2 = d; meilleur = g.transform; }
            }
            return meilleur;
        }

        void Update()
        {
            if (etat == Etat.EnCours && donnes) PlacerReperes();
            if (etat != Etat.EnCours || Jour <= jourLimite) return;
            // la date est passée : chaque service pas fait coûte chez les Fox
            etat = Etat.Rate;
            int manquants = ServicesRestants;
            for (int m = 0; donnes && m < Liste.Length; m++)
                if (FaitsDe(m) < NombreDe(m)) Objectifs.Echouer(PrefixeObjectif + m, Texte(m));
            // jamais allé voir la secrétaire : son objectif ne peut plus se faire, il prend une croix lui aussi (2026-11-17, audit : il
            // restait affiché pour toujours ; rechargé en « raté », il n'est plus remis)
            if (!donnes) Objectifs.Echouer(CleSecretaire, TexteSecretaire);
            if (paiementsPortes > 0) Objectifs.Echouer(CleArgent, TexteArgent);   // trop tard : l'argent n'est plus attendu
            paiementsPortes = 0;
            argentPorte = 0;
            // le bilan : le gain des services faits moins la pénalité des manqués (une fois)
            Debug.Log($"Ranch : contrat des Fox raté ({ServicesFaits}/{ServicesDus}).");
            StartCoroutine(BilanDuContrat(manquants));
        }

        // ───── Les missions (un objectif chacune) ─────

        static int NombreDe(int mission) => mission < Liste.Length ? Mathf.Max(1, Liste[mission].nombre) : 1;

        // La mission d'un service (les services sont rangés mission par mission, « nombre » chacune).
        static int MissionDe(int service)
        {
            int debut = 0;
            for (int m = 0; m < Liste.Length; m++)
            {
                debut += NombreDe(m);
                if (service < debut) return m;
            }
            return Mathf.Max(0, Liste.Length - 1);
        }

        int FaitsDe(int mission)
        {
            int n = 0;
            for (int i = 0; i < faits.Count; i++) if (faits[i] && MissionDe(i) == mission) n++;
            return n;
        }

        // « Livrer des bêtes aux Fox · 1 / 2 » (le « · » sépare : le nom se traduit seul) ; une mission à faire une fois : son nom seul.
        string Texte(int mission)
        {
            string nom = mission < Liste.Length ? Liste[mission].nom : "Service des Fox";
            int n = NombreDe(mission);
            return n > 1 ? $"{nom} · {FaitsDe(mission)} / {n}" : nom;
        }

        // Un objectif par mission pas encore finie.
        void Afficher()
        {
            for (int m = 0; m < Liste.Length; m++)
                if (FaitsDe(m) < NombreDe(m)) Objectifs.Ajouter(PrefixeObjectif + m, Texte(m));
        }
    }
}

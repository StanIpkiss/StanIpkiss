using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Ranch
{
    // L'ESSAI DU RANCH DANS LA FORÊT (2026-12-29, Docs/RanchForet.md) : l'état de départ, les ÉTAPES (Benjamin : « dans le debug une évolution, c'est-à-dire où on part du
    // point 0 et on part à la fin où on a tout »), le film de l'évolution, l'état en clair et le journal. La mécanique elle-même : ForetRanch et les scripts à côté.
    public class EssaiRanchForet : MonoBehaviour
    {
        [HideInInspector] public int version;
        [SerializeField] ForetRanch foret;
        [Tooltip("Le poulailler de départ.")]
        [SerializeField] Poulailler poulailler;
        [SerializeField] Panier modelePanier;
        [SerializeField] Recipient modeleSeau;
        [SerializeField] SacGraines modeleSac;
        [SerializeField] Lasso lasso;
        [Tooltip("Où arrive le cheval.")]
        [SerializeField] Transform placeCheval;
        [Tooltip("Où John arrive.")]
        [SerializeField] Vector3 depart;
        [Tooltip("Devant le PC de la cabane, et vers où il regarde.")]
        [SerializeField] Vector3 departPC, regardPC = Vector3.back;
        [Tooltip("L'ordre dans lequel les morceaux s'ouvrent, pour les étapes et le film (le départ est déjà ouvert).")]
        [SerializeField] MorceauForet[] ordre;
        [SerializeField] ConstructionRanch logement, poulaillerDePlus, chalet;
        [SerializeField] Vector3 placeLogement, placePoulailler, placeChalet;

        public static EssaiRanchForet Instance { get; private set; }
        public const string CleEtape = "Ranch.ForetEtape";
        public const int Film = 100, DerniereEtape = 6;
        const string Journal = "Logs/Tests/ranch_foret.txt";

        // Ce qu'il y a à chaque étape (cumulé) : morceaux ouverts après le départ, hommes, troncs au tas, œufs au garde-manger.
        static readonly (string nom, int ouverts, int hommes, int troncs, int oeufs)[] Etapes =
        {
            ("Le départ : une cabane, un poulailler, deux hommes, la forêt tout autour", 0, 2, 0, 0),
            ("Ils coupent : les premiers arbres tombent", 0, 2, 0, 6),
            ("Un morceau ouvert, son bois au tas", 1, 2, 7, 9),
            ("Un logement : deux hommes de plus", 1, 4, 6, 14),
            ("Un deuxième poulailler : de quoi les nourrir", 2, 4, 8, 20),
            ("Le chalet monte", 5, 4, 10, 24),
            ("La fin : toute la forêt ouverte, le chalet, huit hommes", 8, 8, 25, 30),
        };

        public int Etape { get; private set; }
        public float Vitesse { get; private set; } = 1f;
        public bool FilmEnCours { get; private set; }
        public ForetRanch Foret => foret;
        Cheval cheval;
        bool occupe;
        float prochain;

        void Awake() => Instance = this;

        void OnEnable()
        {
            ForetRanch.Evenement += Noter;
            Employe.Evenement += NoterHomme;
        }

        void OnDisable()
        {
            ForetRanch.Evenement -= Noter;
            Employe.Evenement -= NoterHomme;
        }

        void OnDestroy()
        {
            if (Instance == this) { Instance = null; Time.timeScale = 1f; }
        }

        IEnumerator Start()
        {
            Noter($"───── le ranch dans la forêt, {System.DateTime.Now:dd/MM HH:mm} ─────");
            occupe = true;
            if (Temps.Horloge) Temps.Horloge.Restaurer(1, 7f);
            foret.GardeManger.Mettre(foret.Reglages.oeufsDeDepart);
            for (int i = 0; i < foret.Reglages.litsDeDepart; i++) Venir();
            yield return null;
            yield return null;
            Garnir(poulailler);
            PreparerCheval();
            var mains = MainsDeJohn;
            if (mains && lasso && !mains.Inventaire.Possede(TypeObjet.Lasso)) mains.Inventaire.Ajouter(lasso);
            AllerAuRanch();
            occupe = false;
            int voulue = -1;
#if UNITY_EDITOR
            voulue = UnityEditor.SessionState.GetInt(CleEtape, -1);
            UnityEditor.SessionState.SetInt(CleEtape, -1);
#endif
            if (voulue == Film) VoirLEvolution();
            else if (voulue > 0) Aller(voulue);
        }

        static Mains MainsDeJohn => Joueur.Actuel ? Joueur.Actuel.GetComponentInChildren<Mains>() : null;

        // ───── Le départ ─────

        // Deux poules, de l'eau, des graines ; dans son coffre : deux paniers, un seau, un sac de graines.
        void Garnir(Poulailler p)
        {
            while (!p.Plein && p.ModelePoule && p.NombreDePoules < 2)
                if (!p.Accueillir(Instantiate(p.ModelePoule, p.PointAleatoire(), Quaternion.Euler(0f, Random.Range(0f, 360f), 0f)))) break;
            NourrirLesPoules(p);
            var coffre = p.Coffre;
            if (!coffre) return;
            void Ranger(IObjetInventaire o) { if (o != null && coffre.CaseLibre >= 0) coffre.Remplacer(coffre.CaseLibre, o); }
            for (int i = 0; i < 2; i++) Ranger(modelePanier.Copier());
            Ranger(modeleSeau.Copier());
            Ranger(modeleSac.Nouveau());
        }

        void NourrirLesPoules(Poulailler p)
        {
            foreach (var m in p.Mangeoires) if (m) m.Ajouter(modeleSac.Graines, 1000f);
            foreach (var a in p.Abreuvoirs) if (a) a.Restaurer(a.Capacite);
        }

        void PreparerCheval()
        {
            var modele = ReglagesRanch.Charges ? ReglagesRanch.Charges.modeleCheval : null;
            if (!modele || !placeCheval) return;
            cheval = Instantiate(modele, placeCheval.position, placeCheval.rotation);
            cheval.name = "Ton cheval";
            cheval.MarquerAchete(RaceCheval.QuarterHorse);
            var sauvage = cheval.GetComponent<BeteSauvage>();
            if (sauvage) sauvage.PoserSauvage(false);
        }

        Employe Venir()
        {
            var a = foret.Hommes.Count;
            var homme = foret.FaireVenir(new Vector3(depart.x + (a % 4 - 1.5f) * 1.2f, 0.05f, depart.z + 7f + a / 4 * 1.2f), Quaternion.LookRotation(Vector3.back));
            return homme;
        }

        // ───── Les boutons ─────

        public void AllerAuRanch() => EssaiNegociation.PlacerJohn(depart, Vector3.forward);
        public void AllerAuPC() => EssaiNegociation.PlacerJohn(departPC, regardPC);
        public void AjouterTroncs(int n) => foret.Tas.Ajouter(n);
        public void AjouterOeufs(int n) => foret.GardeManger.Mettre(n);

        public void ToutAuTas()
        {
            foreach (var t in new List<TroncRanch>(TroncRanch.Tous)) if (!t.Tenu) foret.Tas.Recevoir(t);
        }

        public void JourSuivant()
        {
            if (!Temps.Horloge) return;
            Temps.Horloge.Dormir();
            Noter($"jour {Temps.JourActuel}");
        }

        public void ChangerVitesse(float v)
        {
            Vitesse = v;
            Time.timeScale = v;
            Noter($"vitesse ×{v:0}");
        }

        // ───── Les étapes : en avant, on ajoute ce qui manque ; en arrière, la scène repart du début, puis va à l'étape ─────

        public static string NomEtape(int e) => Etapes[Mathf.Clamp(e, 0, DerniereEtape)].nom;

        public void Aller(int etape)
        {
            if (occupe || FilmEnCours) return;
            etape = Mathf.Clamp(etape, 0, DerniereEtape);
            if (etape <= Etape) { Relancer(etape); return; }
            StartCoroutine(Avancer(etape));
        }

        void Relancer(int etape)
        {
#if UNITY_EDITOR
            UnityEditor.SessionState.SetInt(CleEtape, etape);
            Time.timeScale = 1f;
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(gameObject.scene.path,
                new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
#endif
        }

        IEnumerator Avancer(int etape)
        {
            occupe = true;
            for (int e = Etape + 1; e <= etape; e++)
            {
                Ouvrir(Etapes[e].ouverts);
                if (e == 3) Batir(logement, placeLogement, 1f);
                if (e == 4) Batir(poulaillerDePlus, placePoulailler, 1f);
                if (e == 5) Batir(chalet, placeChalet, 0.4f);
                if (e == 6) FinirLesChantiers();
                Etape = e;
                yield return null;
            }
            var b = Etapes[etape];
            while (foret.Hommes.Count < b.hommes) Venir();
            if (foret.Troncs < b.troncs) foret.Tas.Ajouter(b.troncs - foret.Troncs);
            if (foret.GardeManger.Oeufs < b.oeufs) foret.GardeManger.Mettre(b.oeufs - foret.GardeManger.Oeufs);
            foreach (var p in Poulailler.Tous) NourrirLesPoules(p);
            foreach (var h in foret.Hommes) h.DejaMange();
            if (etape == 1)
            {
                // trois arbres tombent devant lui, et ses deux hommes s'y mettent
                int n = 0;
                foreach (var a in ordre[0].Arbres)
                    if (n < 3 && a.Debout && a.Grand) { a.Tomber(ordre[0].SensDeChute(a, a.transform.position + Vector3.left), ordre[0], true); n++; }
                foreach (var h in foret.Hommes) h.EnvoyerAuTravail(ordre[0]);
            }
            if (etape == 5)
            {
                var chantier = FindAnyObjectByType<Chantier>();
                if (chantier) foreach (var h in foret.Hommes) h.EnvoyerAuTravail(chantier);
            }
            Noter($"===== ÉTAPE {etape} : {b.nom} =====");
            occupe = false;
        }

        void Ouvrir(int nombre)
        {
            for (int i = 0; i < nombre && i < ordre.Length; i++)
            {
                ordre[i].OuvrirMaintenant();
                foreach (var t in new List<TroncRanch>(TroncRanch.Tous)) if (!t.Tenu && ordre[i].Contient(new Vector2(t.transform.position.x, t.transform.position.z))) Destroy(t.gameObject);
            }
        }

        Chantier Batir(ConstructionRanch c, Vector3 voulue, float part)
        {
            if (!foret.PlaceLibre(c, voulue, out var place, out var angle)) { Noter($"{c.titre} : pas de place libre"); return null; }
            var chantier = foret.Commencer(c, place, angle, false);
            if (chantier && part > 0f) chantier.Avancer(Mathf.CeilToInt(c.coups * part), true);
            return chantier;
        }

        void FinirLesChantiers()
        {
            foreach (var c in FindObjectsByType<Chantier>(FindObjectsSortMode.None)) c.Avancer(c.Construction.coups, true);
        }

        // ───── Le film : tout le ranch vu d'en haut, du départ à la fin ─────

        Camera camera_;
        float angle, titreDepuis;
        string titre;

        public void VoirLEvolution()
        {
            if (occupe || FilmEnCours) return;
            // (toujours depuis un départ neuf : ni le PC ouvert, ni rien de déjà coupé)
            if (Etape > 0 || Time.timeSinceLevelLoad > 5f) { Relancer(Film); return; }
            StartCoroutine(Filmer());
        }

        IEnumerator Filmer()
        {
            FilmEnCours = occupe = true;
            var mains = MainsDeJohn;
            var joueur = Joueur.Actuel;
            if (mains) mains.MiniJeuEnCours = true;
            if (joueur) joueur.RegardBloque = true;
            camera_ = new GameObject("Caméra du film").AddComponent<Camera>();
            var sienne = Camera.main;
            if (sienne)
            {
                camera_.CopyFrom(sienne);
                camera_.GetUniversalAdditionalCameraData().renderPostProcessing = sienne.GetUniversalAdditionalCameraData().renderPostProcessing;
            }
            if (Temps.Horloge) Temps.Horloge.Restaurer(1, 10f);   // (en plein jour)
            camera_.depth = 60f;
            camera_.fieldOfView = 42f;
            camera_.farClipPlane = 400f;
            angle = 0f;
            Cadrer();

            Titrer(0);
            yield return new WaitForSeconds(3.5f);
            for (int e = 1; e <= DerniereEtape; e++)
            {
                Titrer(e);
                yield return new WaitForSeconds(0.8f);
                int avant = Etapes[e - 1].ouverts, apres = Etapes[e].ouverts;
                if (e == 1) yield return Abattre(ordre[0], 6);
                // la dernière étape ouvre et finit le chalet en même temps ; les autres ouvrent d'abord
                Chantier chantier = null;
                if (e == 6) chantier = FindAnyObjectByType<Chantier>();
                for (int i = avant; i < apres; i++)
                {
                    if (chantier) chantier.Avancer(Mathf.CeilToInt(chalet.coups * 0.18f));
                    yield return Abattre(ordre[i], int.MaxValue);
                }
                if (e == 3) yield return Monter(Batir(logement, placeLogement, 0f), 1f);
                if (e == 4) yield return Monter(Batir(poulaillerDePlus, placePoulailler, 0f), 1f);
                if (e == 5) yield return Monter(Batir(chalet, placeChalet, 0f), 0.4f);
                if (e == 6) yield return Monter(chantier, 1f);
                while (foret.Hommes.Count < Etapes[e].hommes) { Venir(); yield return new WaitForSeconds(0.15f); }
                while (foret.Troncs < Etapes[e].troncs) { foret.Tas.Ajouter(1); yield return new WaitForSeconds(0.05f); }
                Etape = e;
                yield return new WaitForSeconds(1.6f);
            }
            yield return new WaitForSeconds(3f);

            foret.GardeManger.Mettre(Mathf.Max(0, Etapes[DerniereEtape].oeufs - foret.GardeManger.Oeufs));
            foreach (var p in Poulailler.Tous) NourrirLesPoules(p);
            foreach (var h in foret.Hommes) h.DejaMange();
            Destroy(camera_.gameObject);
            if (mains) mains.MiniJeuEnCours = false;
            if (joueur) joueur.RegardBloque = false;
            FilmEnCours = occupe = false;
            Noter("===== FILM FINI : John est au ranch de la fin =====");
        }

        void Titrer(int e)
        {
            titre = Etapes[e].nom;
            titreDepuis = Time.time;
            Noter($"film : {titre}");
        }

        // Ses arbres tombent l'un après l'autre, du sud vers le nord.
        IEnumerator Abattre(MorceauForet m, int nombre)
        {
            var arbres = new List<ArbreRanch>();
            foreach (var a in m.Arbres) if (a.Debout) arbres.Add(a);
            arbres.Sort((a, b) => a.transform.position.z.CompareTo(b.transform.position.z));
            int n = Mathf.Min(nombre, arbres.Count);
            for (int i = 0; i < n; i++)
            {
                arbres[i].Tomber(m.SensDeChute(arbres[i], arbres[i].transform.position + Quaternion.Euler(0f, Random.Range(-60f, 60f), 0f) * Vector3.forward), m, false);
                yield return new WaitForSeconds(nombre == int.MaxValue ? 0.09f : 0.25f);
            }
            yield return new WaitForSeconds(0.7f);
        }

        IEnumerator Monter(Chantier c, float part)
        {
            if (!c) yield break;
            int voulus = Mathf.CeilToInt(c.Construction.coups * part);
            float faits = c.Avancement * c.Construction.coups, pas = Mathf.Max(1f, (voulus - faits) / 45f);
            while (c && !c.Fini && Mathf.RoundToInt(c.Avancement * c.Construction.coups) < voulus)
            {
                c.Avancer(Mathf.CeilToInt(pas));
                yield return new WaitForSeconds(0.06f);
            }
        }

        void Cadrer()
        {
            var tour = Quaternion.Euler(0f, angle, 0f);
            Vector3 vise = foret.Zone.transform.position + Vector3.down * 2f;
            camera_.transform.position = vise + tour * new Vector3(0f, 52f, -58f);
            camera_.transform.LookAt(vise);
        }

        void LateUpdate()
        {
            if (!FilmEnCours || !camera_) return;
            angle += Time.deltaTime * 1.4f;
            Cadrer();
        }

        void OnGUI()
        {
            if (!FilmEnCours || titre == null) return;
            float h = Screen.height;
            var style = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(h * 0.03f), alignment = TextAnchor.MiddleCenter, font = StyleRanch.Grasse ? StyleRanch.Grasse.sourceFontFile : null };
            var place = new Rect(0f, h * 0.88f, Screen.width, h * 0.07f);
            float visible = Mathf.Clamp01((Time.time - titreDepuis) * 3f);
            GUI.color = new Color(0f, 0f, 0f, 0.55f * visible);
            GUI.DrawTexture(place, Texture2D.whiteTexture);
            GUI.color = new Color(1f, 0.96f, 0.88f, visible);
            GUI.Label(place, titre, style);
            GUI.color = Color.white;
        }

        // ───── L'état en clair, et le journal ─────

        public string Etat()
        {
            if (!foret || foret.Hommes == null) return "";
            var t = new StringBuilder();
            t.AppendLine($"Jour {Temps.JourActuel}, {(Temps.Horloge ? Temps.Horloge.HeureAffichee : "")}  ·  vitesse ×{Vitesse:0}");
            t.AppendLine($"Forêt : {foret.MorceauxOuverts} morceaux ouverts sur {foret.Morceaux.Count}");
            int auSol = 0;
            foreach (var tronc in TroncRanch.Tous) if (tronc) auSol++;
            t.AppendLine($"Bois : {foret.Troncs} troncs au tas, {auSol} au sol à ramener");
            t.AppendLine($"Œufs : {foret.GardeManger.Oeufs} au garde-manger ({foret.OeufsParJour} mangés par jour), {OeufsDansLesNids} dans les nids");
            foreach (var c in FindObjectsByType<Chantier>(FindObjectsSortMode.None)) t.AppendLine($"Chantier : {c.Nom}, {c.Avancement * 100f:0} %");
            t.AppendLine($"Hommes : {foret.Hommes.Count} pour {foret.Lits} lits");
            foreach (var h in foret.Hommes) if (h) t.AppendLine($"   {h.Nom} : {h.EtatAuRanch} ({h.Activite})");
            return t.ToString().TrimEnd();
        }

        static int OeufsDansLesNids { get { int n = 0; foreach (var p in Poulailler.Tous) if (p) n += p.Oeufs; return n; } }

        void Update()
        {
            if (Time.unscaledTime < prochain) return;
            prochain = Time.unscaledTime + 10f;
            if (prochain > 10.5f) Noter(Etat().Replace("\r", "").Replace("\n", " | "));
        }

        void NoterHomme(Employe e, string quoi) => Noter($"{e.Nom} : {quoi}");

        static void Noter(string ligne)
        {
#if UNITY_EDITOR
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Journal));
                File.AppendAllText(Journal, $"[{Time.time:0}s] {ligne}\n");
            }
            catch (IOException) { }
#endif
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Oublier() => Instance = null;
    }
}

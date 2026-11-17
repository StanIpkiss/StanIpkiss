using System;
using UnityEngine;

namespace Ranch
{
    // Là où John devrait aller pendant une partie du tutoriel : des tronçons (de A à B, sur une largeur), par exemple la
    // cour de la ferme et la route jusqu'au marchand, et (SuivreLesRoutes) toutes les routes. S'il en sort (à pied ou en
    // camionnette), rien ne le retient (2026-11-16) : Stanley lui dit de revenir (« rappelsEcart », de temps en temps, à tour de
    // rôle). Désactivée, elle ne retient rien : chaque étape l'active quand il le faut. Les tronçons sont des points
    // dans la scène (on les déplace dans la vue Scene).
    [DefaultExecutionOrder(-50)]
    public class ZoneTutoriel : MonoBehaviour
    {
        [Serializable]
        public struct Troncon
        {
            public Transform a, b;
            [Tooltip("Demi-largeur (m) : la distance au segment de A à B jusqu'où on peut aller.")]
            [Min(0.5f)] public float rayon;
        }

        [SerializeField] Mains mains;
        [SerializeField] InterfaceCinematique ui;
        [SerializeField] Troncon[] troncons;
        [Tooltip("Secondes au moins entre deux remarques de Stanley.")]
        [SerializeField, Min(1f)] float delaiRemarque = 6f;
        [Tooltip("Secondes que reste affichée une remarque.")]
        [SerializeField, Min(0.5f)] float dureeRemarque = 3f;
        [Tooltip("Anciennes remarques (quand John était ramené au bord) : plus utilisées.")]
        [SerializeField] Replique[] remarques =
        {
            new Replique("Stanley", "Pas par là, John. Le magasin, c'est par la route."),
            new Replique("Stanley", "On n'a pas le temps de se promener, fiston."),
        };
        [Tooltip("John s'écarte (rien ne le retient) : Stanley lui dit de revenir là où il faut aller (à tour de rôle).")]
        [SerializeField] Replique[] rappelsEcart =
        {
            new Replique("Stanley", "Ce n'est pas par là, John. Reviens sur la route."),
            new Replique("Stanley", "Fiston, on n'a rien à faire par ici. Reprends la route."),
        };

        [Header("Par les vraies routes")]
        [Tooltip("Coché (2026-11-16) : en plus des tronçons, la zone suit les VRAIES routes (le réseau routier de la circulation), par le plus " +
                 "court chemin du début du premier tronçon à la fin du dernier. Les tronçons du plan, faits avant la refonte des routes, ne " +
                 "collaient plus à la route (« il me dit que ce n'est pas par là alors que si »).")]
        [SerializeField] bool suivreLesRoutes;
        [Tooltip("Marge (m) de part et d'autre de la chaussée : trottoirs, bas-côtés, un écart de conduite.")]
        [SerializeField, Min(0f)] float margeRoute = 8f;

        [Header("Debug")]
        [Tooltip("Coché : la zone écrit son journal (console et Logs/Tests/tutoriel_zone.txt) : routes calculées, sorties de zone. Décoché, elle ne fait aucun travail de journal.")]
        [SerializeField] bool journalDebug = false;

        Vector3 dernierePlace;
        bool placeConnue;
        float derniereRemarque = float.NegativeInfinity, finRemarque = -1f;
        int prochaine;

        // Les morceaux d'axe des routes du chemin (a, b, demi-largeur permise), calculés à l'activation.
        readonly System.Collections.Generic.List<(Vector3 a, Vector3 b, float rayon)> routes =
            new System.Collections.Generic.List<(Vector3, Vector3, float)>();

        // Le trajet en voiture (EtapeMarche, EtapeRetour) le coche en activant la zone : ne dépend pas de la scène (la reconstruction du
        // tutoriel remettait la case à son ancienne valeur).
        public bool SuivreLesRoutes
        {
            get => suivreLesRoutes;
            set
            {
                if (suivreLesRoutes == value) return;
                suivreLesRoutes = value;
                if (isActiveAndEnabled) CalculerRoutes();
            }
        }

        void OnEnable()
        {
            placeConnue = false;
            CalculerRoutes();
        }

        // Ce que John déplace : la camionnette qu'il conduit, sinon lui-même.
        Transform Corps => mains.Vehicule ? mains.Vehicule.transform : mains.Joueur.transform;

        public bool Contient(Vector3 point)
        {
            if ((troncons == null || troncons.Length == 0) && routes.Count == 0) return true;
            // Dedans dès qu'un tronçon ou une route le contient : on s'arrête au premier (même résultat que le minimum de DistanceHors <= 0).
            if (troncons != null)
                for (int i = 0; i < troncons.Length; i++)
                {
                    var t = troncons[i];
                    if (t.a && t.b && DistanceAuSegment(point, t.a.position, t.b.position) - t.rayon <= 0f) return true;
                }
            // La route qui contenait John la dernière fois est la plus probable : on la teste d'abord.
            if (derniereRoute < routes.Count)
            {
                var r = routes[derniereRoute];
                if (DistanceAuSegment(point, r.a, r.b) - r.rayon <= 0f) return true;
            }
            for (int i = 0; i < routes.Count; i++)
            {
                var r = routes[i];
                if (DistanceAuSegment(point, r.a, r.b) - r.rayon <= 0f)
                {
                    derniereRoute = i;
                    return true;
                }
            }
            return false;
        }

        int derniereRoute;

        // De combien (m) le point est hors de la zone (0 ou moins : dedans).
        float DistanceHors(Vector3 point)
        {
            float meilleur = float.MaxValue;
            if (troncons != null)
                foreach (var t in troncons)
                    if (t.a && t.b) meilleur = Mathf.Min(meilleur, DistanceAuSegment(point, t.a.position, t.b.position) - t.rayon);
            foreach (var r in routes) meilleur = Mathf.Min(meilleur, DistanceAuSegment(point, r.a, r.b) - r.rayon);
            return meilleur;
        }

        // Les routes du réseau : chaque morceau de leur axe, élargi de la demi-chaussée + la marge.
        void CalculerRoutes()
        {
            routes.Clear();
            if (!suivreLesRoutes) return;
            var reseau = ReseauRoutier.Charge;
            if (!reseau || reseau.troncons.Count == 0)
            {
                Noter("PAS de réseau routier (Préparer › Générer le réseau routier) : seuls les tronçons du plan comptent");
                return;
            }
            // TOUTES les routes (2026-11-16, Benjamin : au retour il prenait une autre rue que le plus court chemin et était « bloqué ») :
            // n'importe quelle rue est bonne ; s'éloigner du but, l'étape le relève déjà (Stanley le relance).
            float longueur = 0f;
            foreach (var t in reseau.troncons)
                for (int i = 0; i + 1 < t.axe.Count; i++)
                {
                    routes.Add((t.axe[i], t.axe[i + 1], t.demiChaussee + margeRoute));
                    longueur += Vector3.Distance(t.axe[i], t.axe[i + 1]);
                }
            Noter($"zone « {name} » : toutes les routes du réseau ({reseau.troncons.Count}, {longueur:0} m), marge {margeRoute:0} m");
        }

        // Journal de mesure (Logs/Tests/tutoriel_zone.txt, éditeur) : le chemin calculé, et chaque sortie de zone (où, de combien).
        static System.IO.StreamWriter journal;
        void Noter(string ligne)
        {
            if (!journalDebug) return;
            Debug.Log("Ranch : tutoriel : " + ligne, this);
#if UNITY_EDITOR
            try
            {
                if (journal == null)
                {
                    System.IO.Directory.CreateDirectory("Logs/Tests");
                    journal = new System.IO.StreamWriter("Logs/Tests/tutoriel_zone.txt", false) { AutoFlush = true };
                    UnityEditor.EditorApplication.playModeStateChanged += e =>
                    {
                        if (e == UnityEditor.PlayModeStateChange.ExitingPlayMode) { journal?.Dispose(); journal = null; }
                    };
                }
                journal.WriteLine($"{Time.time,7:0.0}s {ligne}");
            }
            catch (Exception) { }
#endif
        }

        static float DistanceAuSegment(Vector3 p, Vector3 a, Vector3 b)
        {
            Vector2 p2 = new Vector2(p.x, p.z), a2 = new Vector2(a.x, a.z), b2 = new Vector2(b.x, b.z);
            Vector2 ab = b2 - a2;
            float t = ab.sqrMagnitude > 0.0001f ? Mathf.Clamp01(Vector2.Dot(p2 - a2, ab) / ab.sqrMagnitude) : 0f;
            return Vector2.Distance(p2, a2 + ab * t);
        }

        void LateUpdate()
        {
            if (!mains) return;
            if (finRemarque >= 0f && Time.time >= finRemarque)
            {
                finRemarque = -1f;
                ui.Taire();
            }
            var corps = Corps;
            if (Contient(corps.position))
            {
                dernierePlace = corps.position;
                placeConnue = true;
                return;
            }
            if (!placeConnue) return;
            // Sorti : RIEN ne le retient (2026-11-16, Benjamin : « enlève la mécanique qui bloque ») ; Stanley lui dit de revenir.
            if (journalDebug && Time.time - derniereRemarque >= delaiRemarque)
                Noter($"s'écarte de {DistanceHors(corps.position):0.0} m en {corps.position:F0} ({(mains.Vehicule ? "en voiture" : "à pied")}) : Stanley lui dit de revenir");
            Remarquer();
        }

        void Remarquer()
        {
            if (!ui || rappelsEcart == null || rappelsEcart.Length == 0 || Time.time - derniereRemarque < delaiRemarque) return;
            derniereRemarque = Time.time;
            var replique = rappelsEcart[prochaine++ % rappelsEcart.Length];
            ui.Dire(replique.qui, replique.texte, attendre: false);
            finRemarque = Time.time + dureeRemarque;
        }

        void OnDrawGizmosSelected()
        {
            if (troncons == null) return;
            // Vert : les tronçons posés ; bleu : les routes suivies (en Play).
            Gizmos.color = new Color(0.3f, 1f, 0.4f, 0.8f);
            foreach (var t in troncons)
            {
                if (!t.a || !t.b) continue;
                Gizmos.DrawLine(t.a.position, t.b.position);
                Gizmos.DrawWireSphere(t.a.position, t.rayon);
                Gizmos.DrawWireSphere(t.b.position, t.rayon);
            }
            Gizmos.color = new Color(0.3f, 0.6f, 1f, 0.9f);
            foreach (var r in routes) Gizmos.DrawLine(r.a + Vector3.up, r.b + Vector3.up);
        }
    }
}

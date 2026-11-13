using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Ranch
{
    // Le TERRITOIRE d'un clan (2026-11-12, Benjamin : « chaque clan aura une partie sur la map où ils ont des territoires à eux ; les gens y
    // seront plus influencés par ce clan ; le statut social du joueur influencera selon le territoire où il est »).
    //  - une zone fermée tracée par des points (au sol, vue de dessus), réglée dans la vue Scene (TerritoireClanEditeur : glisser un point,
    //    « + » au milieu d'un côté pour en ajouter un, Ctrl + clic pour en retirer un) ;
    //  - un clan peut avoir plusieurs zones (plusieurs objets) ; hors de toute zone : terre neutre (Clan.Aucun) ;
    //  - TerritoireClan.ClanEn(position) : le clan du territoire où est ce point (pour le statut par clan, plus tard).
    // DEBUG en jeu (pour Benjamin, jamais pour le joueur) : un mur transparent de la couleur du clan le long de la frontière et une ligne
    // au sol, CACHÉS au départ ; la touche de ReglagesRanch > Debug (F6) les montre et les cache (éditeur et builds de développement
    // seulement). Ces maillages sont faits au Play, jamais enregistrés. Le JOUEUR voit le clan du territoire sur la boussole (Boussole).
    public class TerritoireClan : MonoBehaviour
    {
        [Tooltip("Le clan à qui est ce territoire.")]
        public Clan clan = Clan.Hill;
        [Tooltip("La couleur des tracés (vue Scene et debug en jeu).")]
        public Color couleur = new Color(0.96f, 0.79f, 0.32f);
        [Tooltip("Les coins de la zone, dans le repère de cet objet (seuls X et Z comptent). Se règlent à la souris dans la vue Scene.")]
        public List<Vector3> points = new List<Vector3>();

        [Header("Debug en jeu")]
        [Tooltip("Hauteur du mur transparent (m).")]
        [Min(0.5f)] public float hauteurMur = 6f;
        [Tooltip("Opacité du mur en bas (il s'efface vers le haut).")]
        [Range(0f, 1f)] public float opaciteMur = 0.3f;
        [Tooltip("Largeur de la ligne au sol (m).")]
        [Min(0.1f)] public float largeurTrait = 3f;   // (2026-11-12, Benjamin : « plus épais » ; remplace largeurLigne, 0,8 m)
        [Tooltip("Épaisseur du tracé dans la vue Scene (pixels).")]
        [Min(1f)] public float epaisseurVueScene = 6f;

        public static readonly List<TerritoireClan> Tous = new List<TerritoireClan>();
        // CACHÉS au départ (2026-11-12, Benjamin : « le joueur ne doit pas du tout voir les rideaux, c'est mon debug ») : F6 les montre,
        // seulement dans l'éditeur et les builds de développement (jamais dans le jeu livré).
        static bool montres;
        static int imageTouche = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Oublier()
        {
            Tous.Clear();
            montres = false;
            imageTouche = -1;
        }

        void OnEnable() => Tous.Add(this);
        void OnDisable() => Tous.Remove(this);

        // ───── Lecture ─────

        // Le clan du territoire où est ce point (Aucun : terre neutre). Si des zones se chevauchent, la PLUS PETITE l'emporte : une enclave
        // (un commerce des Reed au milieu du centre-ville des Hill) gagne sur la grande zone qui l'entoure.
        public static Clan ClanEn(Vector3 position)
        {
            Clan clan = Clan.Aucun;
            float plusPetite = float.MaxValue;
            foreach (var t in Tous)
            {
                if (!t || !t.Contient(position)) continue;
                float aire = t.Aire();
                if (aire < plusPetite) { plusPetite = aire; clan = t.clan; }
            }
            return clan;
        }

        // L'aire de la zone vue de dessus (m²).
        public float Aire()
        {
            float somme = 0f;
            int n = points.Count;
            for (int i = 0, j = n - 1; i < n; j = i++)
            {
                Vector3 a = Monde(j), b = Monde(i);
                somme += a.x * b.z - b.x * a.z;
            }
            return Mathf.Abs(somme) / 2f;
        }

        // Le point est-il dans la zone (vue de dessus) ?
        public bool Contient(Vector3 position)
        {
            int n = points.Count;
            if (n < 3) return false;
            bool dedans = false;
            for (int i = 0, j = n - 1; i < n; j = i++)
            {
                Vector3 a = Monde(i), b = Monde(j);
                if ((a.z > position.z) != (b.z > position.z)
                    && position.x < (b.x - a.x) * (position.z - a.z) / (b.z - a.z) + a.x)
                    dedans = !dedans;
            }
            return dedans;
        }

        public Vector3 Monde(int i) => transform.TransformPoint(points[i]);

        // La hauteur du sol sous ce point (terrains de la scène, sinon un rayon vers le bas, sinon la hauteur de l'objet).
        public static float Sol(Vector3 p, float sinon)
        {
            foreach (var terrain in Terrain.activeTerrains)
            {
                if (!terrain || !terrain.terrainData) continue;
                Vector3 o = terrain.GetPosition(), taille = terrain.terrainData.size;
                if (p.x >= o.x && p.x <= o.x + taille.x && p.z >= o.z && p.z <= o.z + taille.z)
                    return o.y + terrain.SampleHeight(p);
            }
            if (Physics.Raycast(new Vector3(p.x, 2000f, p.z), Vector3.down, out var touche, 4000f, ~0, QueryTriggerInteraction.Ignore))
                return touche.point.y;
            return sinon;
        }

        // ───── Debug en jeu ─────

        GameObject trace;
        Material materiau;

        void Start() { if (montres && Debug.isDebugBuild) Montrer(true); }

        void Update()
        {
            if (!Debug.isDebugBuild) return;   // le jeu livré : jamais de tracés
            var r = ReglagesRanch.Charges;
            var touche = r ? r.toucheTerritoires : Key.F6;
            if (Keyboard.current != null && touche != Key.None && Keyboard.current[touche].wasPressedThisFrame && imageTouche != Time.frameCount)
            {
                imageTouche = Time.frameCount;   // une seule bascule par appui, quel que soit le nombre de territoires
                montres = !montres;
            }
            if (trace && trace.activeSelf != montres) Montrer(montres);
            else if (!trace && montres) Montrer(true);
        }

        // Une zone retouchée pendant le Play : les tracés sont refaits.
        void OnValidate()
        {
            if (Application.isPlaying && trace)
            {
                Destroy(trace);
                trace = null;
            }
        }

        void Montrer(bool oui)
        {
            if (!oui)
            {
                if (trace) trace.SetActive(false);
                return;
            }
            if (!trace) Construire();
            if (trace) trace.SetActive(true);
        }

        void Construire()
        {
            if (points.Count < 2) return;
            if (!materiau)
            {
                var shader = Shader.Find("Sprites/Default");
                if (!shader) return;
                materiau = new Material(shader) { name = "TraceTerritoire" };
            }
            trace = new GameObject("Tracé du territoire (debug)") { hideFlags = HideFlags.DontSave };
            trace.transform.SetParent(transform, false);   // (les sommets calculés dans le monde sont ramenés dans son repère : Maillage)

            var mur = new List<Vector3>();
            var murCouleurs = new List<Color>();
            var murTriangles = new List<int>();
            var ligne = new List<Vector3>();
            var ligneTriangles = new List<int>();
            Color bas = new Color(couleur.r, couleur.g, couleur.b, opaciteMur), haut = new Color(couleur.r, couleur.g, couleur.b, 0f);
            int n = points.Count;
            for (int i = 0; i < n; i++)
            {
                Vector3 a = Monde(i), b = Monde((i + 1) % n);
                a.y = b.y = 0f;
                float longueur = Vector3.Distance(a, b);
                if (longueur < 0.01f) continue;
                Vector3 cote = Vector3.Cross(Vector3.up, (b - a) / longueur) * (largeurTrait / 2f);
                int morceaux = Mathf.Max(1, Mathf.CeilToInt(longueur / 2f));   // un échantillon tous les 2 m : le tracé suit le relief
                int depart = mur.Count, departLigne = ligne.Count;
                for (int k = 0; k <= morceaux; k++)
                {
                    Vector3 p = Vector3.Lerp(a, b, k / (float)morceaux);
                    float y = Sol(p, transform.position.y);
                    mur.Add(new Vector3(p.x, y, p.z));
                    mur.Add(new Vector3(p.x, y + hauteurMur, p.z));
                    murCouleurs.Add(bas);
                    murCouleurs.Add(haut);
                    Vector3 g = p - cote, d = p + cote;
                    ligne.Add(new Vector3(g.x, Sol(g, y) + 0.15f, g.z));
                    ligne.Add(new Vector3(d.x, Sol(d, y) + 0.15f, d.z));
                }
                for (int k = 0; k < morceaux; k++)
                {
                    int m = depart + k * 2;
                    murTriangles.AddRange(new[] { m, m + 1, m + 2, m + 2, m + 1, m + 3 });
                    int l = departLigne + k * 2;
                    ligneTriangles.AddRange(new[] { l, l + 2, l + 1, l + 1, l + 2, l + 3 });
                }
            }
            Maillage("Mur", mur, murCouleurs, murTriangles);
            var pleine = new List<Color>(ligne.Count);
            for (int i = 0; i < ligne.Count; i++) pleine.Add(new Color(couleur.r, couleur.g, couleur.b, 0.9f));
            Maillage("Ligne au sol", ligne, pleine, ligneTriangles);
        }

        void Maillage(string nom, List<Vector3> sommets, List<Color> couleurs, List<int> triangles)
        {
            var objet = new GameObject(nom) { hideFlags = HideFlags.DontSave };
            objet.transform.SetParent(trace.transform, false);
            // les sommets sont dans le monde : on les ramène dans le repère du tracé
            var versLocal = objet.transform.worldToLocalMatrix;
            for (int i = 0; i < sommets.Count; i++) sommets[i] = versLocal.MultiplyPoint3x4(sommets[i]);
            var maillage = new Mesh { name = nom, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32, hideFlags = HideFlags.DontSave };
            maillage.SetVertices(sommets);
            maillage.SetColors(couleurs);
            maillage.SetTriangles(triangles, 0);
            maillage.RecalculateBounds();
            objet.AddComponent<MeshFilter>().sharedMesh = maillage;
            var rendu = objet.AddComponent<MeshRenderer>();
            rendu.sharedMaterial = materiau;
            rendu.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rendu.receiveShadows = false;
        }

        void OnDestroy()
        {
            if (trace) Destroy(trace);
            if (materiau) Destroy(materiau);
        }

        // ───── Vue Scene ─────

        void OnDrawGizmos()
        {
#if UNITY_EDITOR
            int n = points.Count;
            if (n < 2) return;
            // un trait épais (Handles : Gizmos ne dessine que des lignes d'un pixel), qui suit le relief
            var trace = new List<Vector3>();
            for (int i = 0; i < n; i++)
            {
                Vector3 a = Monde(i), b = Monde((i + 1) % n);
                int morceaux = Mathf.Clamp(Mathf.CeilToInt(Vector3.Distance(a, b) / 8f), 1, 64);
                for (int k = 0; k < morceaux; k++)
                {
                    Vector3 p = Vector3.Lerp(a, b, k / (float)morceaux);
                    p.y = Sol(p, p.y) + 0.5f;
                    trace.Add(p);
                }
            }
            trace.Add(trace[0]);
            UnityEditor.Handles.color = couleur;
            UnityEditor.Handles.DrawAAPolyLine(epaisseurVueScene, trace.ToArray());
#endif
        }
    }
}

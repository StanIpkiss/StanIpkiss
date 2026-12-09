using UnityEngine;

namespace Ranch
{
    // Le terrain où l'on joue. La carte a aussi des terrains de décor autour (les montagnes du fond) : Terrain.activeTerrain peut
    // tomber sur l'un d'eux, il ne faut donc pas s'en servir pour lire le sol.
    public static class TerrainJeu
    {
        const string Nom = "Relief";
        // Tant que « Relief » est introuvable, la recherche (qui alloue la liste des terrains) n'est refaite que toutes les 2 s en jeu.
        const float IntervalleRecherche = 2f;
        static Terrain principal;
        static float dernierEssai = float.NegativeInfinity;      // temps (unscaledTime) de la dernière recherche ; remis à zéro par PlayRapide

        public static Terrain Principal
        {
            get
            {
                if (principal) return principal;
                float maintenant = Time.unscaledTime;
                // Hors Play (outils de l'éditeur) ou si le temps est reparti de zéro (nouveau Play) : on cherche toujours.
                if (!Application.isPlaying || maintenant < dernierEssai || maintenant - dernierEssai >= IntervalleRecherche)
                {
                    dernierEssai = maintenant;
                    foreach (var terrain in Terrain.activeTerrains)
                        if (terrain && terrain.name == Nom) return principal = terrain;
                }
                return Terrain.activeTerrain;
            }
        }

        // LE SOL OÙ L'ON MARCHE sous ce point (2026-12-02, Benjamin : « la maison n'est pas en accord avec le terrain », « la remorque reste en
        // l'air ») : le plus haut des terrains AVEC collision (le relief, l'alpage) touché par un rayon vertical. Les terrains de décor « Fond »
        // passent 3 m sous le relief et n'ont pas de collision : Terrain.activeTerrains / SampleHeight pouvait tomber sur eux. Aucun
        // bâtiment, toit ni objet n'est compté. Faux : aucun terrain sous ce point.
        // Les terrains avec collision sont gardés jusqu'au prochain chargement de scène (avant : relus toutes les 5 s, et la recherche alloue un
        // tableau). Ceux qui sont détruits ou éteints entre-temps sont sautés ; s'il n'en reste aucun de vivant (un terrain créé en jeu par un
        // essai), on relit toutes les 5 s comme avant.
        static TerrainCollider[] collisions;
        static float collisionsLues = float.NegativeInfinity;
        static bool sceneChangee = true;
        static bool aucunVivant;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void OublierLesCollisions()
        {
            collisions = null;
            collisionsLues = float.NegativeInfinity;
            sceneChangee = true;
            aucunVivant = false;
            UnityEngine.SceneManagement.SceneManager.sceneLoaded -= SceneChargee;
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += SceneChargee;
        }

        static void SceneChargee(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode) => sceneChangee = true;

        public static bool Sol(Vector3 point, out float hauteur)
        {
            hauteur = point.y;
            float maintenant = Time.unscaledTime;
            if (collisions == null || sceneChangee || !Application.isPlaying || maintenant < collisionsLues || (aucunVivant && maintenant - collisionsLues > 5f))
            {
                collisions = Object.FindObjectsByType<TerrainCollider>(FindObjectsSortMode.None);
                collisionsLues = maintenant;
                sceneChangee = false;
                aucunVivant = false;
            }
            bool trouve = false;
            bool vivant = false;
            var rayon = new Ray(new Vector3(point.x, 5000f, point.z), Vector3.down);
            foreach (var c in collisions)
            {
                if (!c) continue;
                vivant = true;
                if (!c.enabled || !c.gameObject.activeInHierarchy) continue;
                if (!c.Raycast(rayon, out var impact, 10000f)) continue;
                if (!trouve || impact.point.y > hauteur) hauteur = impact.point.y;
                trouve = true;
            }
            aucunVivant = !vivant;
            if (trouve) return true;
            var terrain = Principal;
            if (!terrain) return false;
            hauteur = terrain.SampleHeight(point) + terrain.transform.position.y;
            return true;
        }

        // La même, avec une valeur si aucun terrain n'est là.
        public static float Sol(Vector3 point, float parDefaut) => Sol(point, out float h) ? h : parDefaut;

        // Le sol ou la ROUTE (un maillage posé un peu au-dessus du relief) sous ce point : le relief (Sol), puis ce qu'un rayon lancé de
        // 60 cm au-dessus touche jusqu'à 1 m plus bas (pas les personnages, ni « sauf » et ses enfants : le véhicule ou la remorque posés).
        static readonly RaycastHit[] impactsRoute = new RaycastHit[16];

        public static float SolOuRoute(Vector3 point, float parDefaut, Transform sauf = null)
        {
            float sol = Sol(point, parDefaut);
            int n = Physics.RaycastNonAlloc(new Vector3(point.x, sol + 0.6f, point.z), Vector3.down, impactsRoute, 1.6f, ~0, QueryTriggerInteraction.Ignore);
            float haut = sol;
            for (int i = 0; i < n; i++)
            {
                var c = impactsRoute[i].collider;
                if (c is CharacterController || c is CapsuleCollider || (sauf && c.transform.IsChildOf(sauf))) continue;
                haut = Mathf.Max(haut, impactsRoute[i].point.y);
            }
            return haut;
        }
    }
}

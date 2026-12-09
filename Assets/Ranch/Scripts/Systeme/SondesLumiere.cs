using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Ranch
{
    // LES SONDES DE LUMIÈRE COUPÉES QUAND IL N'Y EN A PAS (2026-12-09, optimisation validée par Benjamin, point 14 du rapport).
    // Aucune scène du jeu n'a de sondes de lumière cuites (pas de LightProbeGroup, système de sondes « classique » dans PC_RPAsset) :
    // chaque objet réglé sur « Blend Probes » faisait quand même chercher ses sondes à Unity, à chaque image (12 899 fois par image au
    // ranch, ~0,3 ms ; surtout les sapins dessinés en série, un calcul par arbre). « Off » donne exactement la même lumière : Unity
    // passe alors la sonde ambiante de la scène au shader, celle que « Blend Probes » utilise quand il n'y a aucune sonde (doc Unity,
    // LightProbeUsage.Off). Rien n'est changé dans les scènes ni les prefabs : c'est fait au chargement, en jeu, et seulement si la
    // scène n'a pas de sondes cuites (si on en cuit un jour, tout repasse en « Blend Probes » tout seul).
    public static class SondesLumiere
    {
        // Pour les dessins faits par code (ForetDesCollines, HerbeDessinee).
        public static LightProbeUsage Usage => Cuites ? LightProbeUsage.BlendProbes : LightProbeUsage.Off;

        public static bool Cuites
        {
            get
            {
                var sondes = LightmapSettings.lightProbes;
                return sondes != null && sondes.count > 0;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Brancher()
        {
            SceneManager.sceneLoaded -= QuandSceneChargee;
            SceneManager.sceneLoaded += QuandSceneChargee;
        }

        static void QuandSceneChargee(Scene scene, LoadSceneMode mode)
        {
            Couper("chargement de " + scene.name);
            // les PNJ, bêtes et véhicules posés juste après le chargement (sauvegarde relue, apparitions) : une 2e passe
            Relance.Lancer(5f);
        }

        // Tous les objets de la scène encore en « Blend Probes » passent en « Off » (un parcours, au chargement : ~quelques ms).
        public static void Couper(string pourquoi)
        {
            if (Cuites) return;
            int n = 0;
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (r.lightProbeUsage != LightProbeUsage.BlendProbes) continue;
                r.lightProbeUsage = LightProbeUsage.Off;
                n++;
            }
            if (n > 0) Debug.Log($"Ranch : sondes de lumière coupées sur {n} objets ({pourquoi} ; aucune sonde cuite, même lumière).");
        }

        // Un petit objet caché qui relance la coupure quelques secondes après le chargement.
        class Relance : MonoBehaviour
        {
            float quand;

            public static void Lancer(float delai)
            {
                var o = new GameObject("Sondes de lumière (relance)") { hideFlags = HideFlags.HideAndDontSave };
                o.AddComponent<Relance>().quand = Time.unscaledTime + delai;
            }

            void Update()
            {
                if (Time.unscaledTime < quand) return;
                Couper("5 s après le chargement");
                Destroy(gameObject);
            }
        }
    }
}

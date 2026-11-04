using UnityEngine;

namespace Ranch
{
    // Les ébrouements du cheval au galop (2026-11-02). Première version : un son à CHAQUE foulée (deux par seconde) ; avec les ébrouements du pack
    // « All In One Horse » (des grognements, pas une respiration), Benjamin : « des sons qui se répètent énormément, c'est cassé ». Maintenant : de temps
    // en temps au galop (`intervalleFrais`), plus souvent quand il fatigue (`intervalleFatigue`, selon son endurance, StatsCheval), toujours calé sur un
    // appui de l'antérieur gauche (SabotsCheval.Appui) pour tomber dans le rythme. Jamais deux fois de suite le même son.
    // Vide (pas de sons) : rien. La migration « Cheval : brancher le pack de sons » le pose sur le prefab Cheval avec les ébrouements.
    public class SouffleCheval : MonoBehaviour
    {
        [Tooltip("Les ébrouements (tirés au hasard, jamais deux fois de suite le même).")]
        [SerializeField] AudioClip[] souffles = new AudioClip[0];
        [Tooltip("Secondes entre deux ébrouements au galop, réserve pleine (tiré entre les deux valeurs).")]
        [SerializeField] Vector2 intervalleFrais = new Vector2(8f, 16f);
        [Tooltip("Secondes entre deux ébrouements quand la réserve est vide (il fatigue : plus souvent).")]
        [SerializeField] Vector2 intervalleFatigue = new Vector2(3f, 6f);
        [Tooltip("Volume réserve pleine, puis réserve vide (plus fort quand il fatigue).")]
        [SerializeField] Vector2 volumePleinVide = new Vector2(0.45f, 0.9f);
        [Tooltip("Variation au hasard de la hauteur (± part) et du volume (± part) à chaque ébrouement.")]
        [SerializeField, Range(0f, 0.3f)] float variationHauteur = 0.05f;
        [SerializeField, Range(0f, 0.3f)] float variationVolume = 0.1f;
        [Tooltip("Le sabot dont l'appui lance l'ébrouement (0 antérieur gauche, 1 antérieur droit, 2 postérieur gauche, 3 postérieur droit).")]
        [SerializeField, Range(0, 3)] int sabotDuSouffle = 0;

        SabotsCheval sabots;
        StatsCheval stats;
        AudioSource source;
        int dernier = -1;
        float prochain = -1f;   // pas avant ce moment (Time.time) ; -1 : à tirer au premier appui de galop

        // Le banc : les ébrouements joués (ou qui l'auraient été sans son).
        public int Souffles { get; private set; }

        void Start()
        {
            stats = GetComponent<StatsCheval>();
            sabots = GetComponentInChildren<SabotsCheval>();
            if (sabots) sabots.Appui += Appui;
        }

        void OnDestroy()
        {
            if (sabots) sabots.Appui -= Appui;
        }

        float Fatigue => stats ? 1f - stats.EndurancePourcent / 100f : 0f;

        float Intervalle()
        {
            float f = Fatigue;
            return Mathf.Lerp(Random.Range(intervalleFrais.x, intervalleFrais.y), Random.Range(intervalleFatigue.x, intervalleFatigue.y), f);
        }

        void Appui(int sabot, TypeSol sol, AllureSabots allure)
        {
            if (allure != AllureSabots.Galop || sabot != sabotDuSouffle) return;
            // Le premier appui de galop ne souffle pas : il tire le moment du premier ébrouement.
            if (prochain < 0f || Time.time > prochain + 30f) { prochain = Time.time + Intervalle(); return; }
            if (Time.time < prochain) return;
            prochain = Time.time + Intervalle();
            Souffles++;
            if (souffles == null || souffles.Length == 0) return;
            if (!source)
            {
                // Près de la tête : la source suit l'os « head » du modèle s'il existe.
                var tete = TrouverOs("head");
                var porteur = tete ? tete.gameObject : gameObject;
                source = porteur.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 1f;
                source.minDistance = 2f;
                source.maxDistance = 30f;
            }
            int i = Random.Range(0, souffles.Length);
            if (souffles.Length > 1 && i == dernier) i = (i + 1) % souffles.Length;
            dernier = i;
            source.pitch = 1f + Random.Range(-variationHauteur, variationHauteur);
            source.PlayOneShot(souffles[i], Mathf.Lerp(volumePleinVide.x, volumePleinVide.y, Fatigue) * (1f + Random.Range(-variationVolume, variationVolume)));
        }

        Transform TrouverOs(string nom)
        {
            foreach (var t in GetComponentsInChildren<Transform>(true))
                if (t.name == nom) return t;
            return null;
        }
    }
}

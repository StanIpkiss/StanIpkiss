using UnityEngine;

namespace Ranch
{
    // Le bruit de la selle (2026-11-02, Benjamin : « quand il court, ça ne vit pas ; ajoute des bruits de cuir, de selle ») : seulement quand le cheval
    // est sellé (Cheval.EstSelle), depuis la selle.
    //  - le CUIR qui grince : de temps en temps (`intervallePas` / `Trot` / `Galop`), discret (`volumeGrincement`), calé sur un appui de l'antérieur
    //    gauche (SabotsCheval.Appui) ; hauteur et volume varient un peu. (Première version : 3 foulées sur 4, « ça enchaîne, pas réaliste ».)
    //  - les BOUCLES et le mors qui cliquettent : sur certains appuis des antérieurs (`chanceCliquetis`), au trot et au galop seulement.
    // Vide (pas de sons) : rien. Ajouté par Cheval s'il n'est pas sur le prefab (le mettre sur le prefab pour lui donner ses sons).
    public class SelleSonore : MonoBehaviour
    {
        [Header("Cuir")]
        [Tooltip("Grincements de cuir de la selle (tirés au hasard, jamais deux fois de suite le même).")]
        [SerializeField] AudioClip[] grincements = new AudioClip[0];
        // Benjamin, 2026-11-02 : « beaucoup moins, ça enchaîne, pas réaliste, plus discret » (avant : 3 foulées sur 4, volume 0,3 / 0,55 / 0,75).
        // Champs renommés exprès : les anciennes valeurs posées sur le prefab ne s'appliquent plus.
        [Tooltip("Volume du cuir au pas, au trot, au galop.")]
        [SerializeField] Vector3 volumeGrincement = new Vector3(0.12f, 0.2f, 0.3f);
        [Tooltip("Secondes entre deux grincements (tiré entre les deux valeurs), au pas, au trot, au galop : le cuir grince de temps en temps.")]
        [SerializeField] Vector2 intervallePas = new Vector2(4f, 8f);
        [SerializeField] Vector2 intervalleTrot = new Vector2(3f, 6f);
        [SerializeField] Vector2 intervalleGalop = new Vector2(2f, 4f);

        [Header("Boucles et mors")]
        [Tooltip("Cliquetis métalliques (boucles, mors, étriers).")]
        [SerializeField] AudioClip[] cliquetis = new AudioClip[0];
        [Tooltip("Volume des cliquetis au trot, puis au galop (au pas : rien).")]
        [SerializeField] Vector2 volumeCliquetis = new Vector2(0.25f, 0.4f);
        [Tooltip("Chance qu'un appui d'un antérieur fasse cliqueter (au trot et au galop).")]
        [SerializeField, Range(0f, 1f)] float chanceCliquetis = 0.35f;

        [Header("Volume")]
        [Tooltip("Le volume de tous les sons de la selle (cuir et cliquetis), fois les volumes ci-dessus. La selle est juste sous l'oreille du cavalier : " +
                 "elle sonne fort même à petit volume (Benjamin, 2026-11-02 : « trop fort aussi » à 0,12 / 0,2 / 0,3 ; 0,4 : environ 8 dB de moins).")]
        [SerializeField, Range(0f, 1f)] float volumeSelle = 0.4f;

        [Header("Variation")]
        [SerializeField, Range(0f, 0.3f)] float variationHauteur = 0.06f;
        [SerializeField, Range(0f, 0.5f)] float variationVolume = 0.15f;

        Cheval cheval;
        SabotsCheval sabots;
        AudioSource source;
        int dernierCuir = -1, dernierCliquetis = -1;
        float prochainGrincement = -1f;

        // Le banc : les sons joués (ou qui l'auraient été sans fichiers).
        public int Grincements { get; private set; }
        public int Cliquetis { get; private set; }

        void Start()
        {
            cheval = GetComponent<Cheval>();
            sabots = GetComponentInChildren<SabotsCheval>();
            if (sabots) sabots.Appui += Appui;
        }

        void OnDestroy()
        {
            if (sabots) sabots.Appui -= Appui;
        }

        void Appui(int sabot, TypeSol sol, AllureSabots allure)
        {
            if (!cheval || !cheval.EstSelle) return;
            // Le cuir : de temps en temps, sur un appui de l'antérieur gauche (pour tomber dans le rythme). Le premier appui tire le moment du premier.
            if (sabot == 0)
            {
                var intervalle = allure == AllureSabots.Pas ? intervallePas : allure == AllureSabots.Trot ? intervalleTrot : intervalleGalop;
                if (prochainGrincement < 0f || Time.time > prochainGrincement + 20f) prochainGrincement = Time.time + Random.Range(intervalle.x, intervalle.y);
                else if (Time.time >= prochainGrincement)
                {
                    prochainGrincement = Time.time + Random.Range(intervalle.x, intervalle.y);
                    Grincements++;
                    float v = allure == AllureSabots.Pas ? volumeGrincement.x : allure == AllureSabots.Trot ? volumeGrincement.y : volumeGrincement.z;
                    Jouer(grincements, ref dernierCuir, v);
                }
            }
            if (sabot <= 1 && allure != AllureSabots.Pas && Random.value < chanceCliquetis)
            {
                Cliquetis++;
                Jouer(cliquetis, ref dernierCliquetis, allure == AllureSabots.Trot ? volumeCliquetis.x : volumeCliquetis.y);
            }
        }

        void Jouer(AudioClip[] sons, ref int dernier, float volume)
        {
            if (sons == null || sons.Length == 0) return;
            int i = Random.Range(0, sons.Length);
            if (sons.Length > 1 && i == dernier) i = (i + 1) % sons.Length;
            dernier = i;
            if (!sons[i]) return;
            var s = Source();
            s.pitch = 1f + Random.Range(-variationHauteur, variationHauteur);
            s.PlayOneShot(sons[i], volume * volumeSelle * (1f - Random.Range(0f, variationVolume)));
        }

        // La source suit la selle posée (sinon le dos du cheval).
        AudioSource Source()
        {
            var selle = cheval.SelleSurLeDos;
            if (source && selle && source.transform != selle.transform) { Destroy(source); source = null; }
            if (source) return source;
            var porteur = selle ? selle.gameObject : gameObject;
            source = porteur.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 1f;
            source.minDistance = 1.5f;
            source.maxDistance = 20f;
            return source;
        }
    }
}

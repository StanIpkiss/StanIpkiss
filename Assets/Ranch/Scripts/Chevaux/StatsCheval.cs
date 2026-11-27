using UnityEngine;

namespace Ranch
{
    // Les stats du cheval (2026-11-02, Docs/Education.md « Décisions de Benjamin (2026-11-02) ») : Endurance (combien de temps il peut courir),
    // Vitesse (à quelle allure il peut aller), Vie (sa santé : le maximum de points, la jauge de santé reste en %).
    // Au départ, un cheval est SANS SPÉCIALISATION (Benjamin, 2026-11-02 : stats basiques, morpho Équilibrée). L'éducation lui fera prendre petit à petit
    // une des trois spécialisations : Compétition (Athlétique), Particulier (Équilibré), Centre équestre (Robuste). La progression vers Compétition et Centre
    // équestre se lit dans les curseurs de MorphologieCheval (athlétique 0,5 = à mi-chemin de « sans spécialisation » vers Compétition) ; celle vers
    // Particulier, qui ne change pas la morpho, est `versParticulier`.
    // Endurance : seul le galop la vide ; le trot la remplit doucement, le pas mieux, l'arrêt le plus (Benjamin, 2026-11-02 : « quand il trotte, il peut
    // récupérer »). Vide, il ne galope plus : il ralentit seul au trot, et ne regalope qu'au-dessus d'un seuil (sinon il hoquetterait entre deux allures).
    public class StatsCheval : MonoBehaviour
    {
        [System.Serializable]
        public struct Profil
        {
            [Tooltip("Secondes de galop, réserve pleine.")] public float endurance;
            [Tooltip("Coefficient sur les vitesses du trot et du galop.")] public float vitesse;
            [Tooltip("Points de vie au maximum (la santé de 100 % vaut ces points).")] public float vieMax;
        }

        // Barème réglé par Benjamin en jeu le 2026-11-02 (au départ : 50 / 40 / 60 s, ×1,15 / ×1 / ×0,85).
        [Header("Barème des profils")]
        [Tooltip("Un cheval sans spécialisation (le départ) : le plus bas de tous (Benjamin, 2026-11-04 : « le plus bas possible »).")]
        [SerializeField] Profil auPlusBas = new Profil { endurance = 20f, vitesse = 0.7f, vieMax = 40f };
        [SerializeField] Profil competition = new Profil { endurance = 45f, vitesse = 1.3f, vieMax = 90f };
        [SerializeField] Profil particulier = new Profil { endurance = 35f, vitesse = 1f, vieMax = 100f };
        [SerializeField] Profil centreEquestre = new Profil { endurance = 60f, vitesse = 0.8f, vieMax = 120f };

        [Header("Endurance (par seconde)")]
        [Tooltip("Ce que le galop dépense (1 : une seconde de réserve par seconde).")]
        [SerializeField, Min(0f)] float depenseGalop = 1f;
        [Tooltip("Ce que le trot rend (il récupère en trottant, moins vite qu'au pas).")]
        [SerializeField, Min(0f), UnityEngine.Serialization.FormerlySerializedAs("recuperationTrotVide")] float recuperationTrot = 0.2f;
        [Tooltip("Ce que le pas rend.")]
        [SerializeField, Min(0f)] float recuperationPas = 0.5f;
        [Tooltip("Ce que l'arrêt rend.")]
        [SerializeField, Min(0f)] float recuperationArret = 1.5f;
        [Tooltip("Vidé au galop, il ne regalope qu'au-dessus de cette part de sa réserve.")]
        [SerializeField, Range(0f, 1f)] float seuilRegalop = 0.25f;

        [Header("Spécialisation")]
        [Tooltip("Progression vers Particulier (0 : sans spécialisation, 1 : Particulier). Compétition et Centre équestre se lisent dans MorphologieCheval.")]
        [SerializeField, Range(0f, 1f)] float versParticulier;

        [Header("État (modifiable en Play pour tester)")]
        [Tooltip("Réserve actuelle, en secondes de galop (-1 : pleine au départ).")]
        [SerializeField] float endurance = -1f;

        MorphologieCheval morpho;
        bool epuiseGalop;

        public float VersParticulier { get => versParticulier; set => versParticulier = Mathf.Clamp01(value); }

        // Le profil du cheval : « sans spécialisation », poussé vers chaque spécialisation selon sa progression.
        Profil Actuel
        {
            get
            {
                if (!morpho) morpho = GetComponent<MorphologieCheval>();   // posée après lui (banc, migration)
                float a = morpho ? morpho.PoidsAthletique : 0f, r = morpho ? morpho.PoidsRobuste : 0f, p = versParticulier;
                var b = auPlusBas;
                return new Profil
                {
                    endurance = b.endurance + a * (competition.endurance - b.endurance) + p * (particulier.endurance - b.endurance) + r * (centreEquestre.endurance - b.endurance),
                    vitesse = b.vitesse + a * (competition.vitesse - b.vitesse) + p * (particulier.vitesse - b.vitesse) + r * (centreEquestre.vitesse - b.vitesse),
                    vieMax = b.vieMax + a * (competition.vieMax - b.vieMax) + p * (particulier.vieMax - b.vieMax) + r * (centreEquestre.vieMax - b.vieMax),
                };
            }
        }

        public float EnduranceMax => Mathf.Max(1f, Actuel.endurance);
        public float Endurance => endurance;
        // La sauvegarde (ChevalSauvegarde) : la réserve telle qu'elle est (-1 : pas encore remplie).
        public float EnduranceSauvee => endurance;
        public void RestaurerEndurance(float valeur) { endurance = valeur; epuiseGalop = false; }
        // 0 (vidé) à 100 (pleine) : la jauge.
        public float EndurancePourcent => 100f * Mathf.Clamp01(endurance / EnduranceMax);
        public float FacteurVitesse => Actuel.vitesse;
        public float VieMax => Mathf.Max(1f, Actuel.vieMax);
        public bool EpuiseGalop => epuiseGalop;

        void Awake()
        {
            if (endurance < 0f) endurance = EnduranceMax;
        }

        // Réserve pleine (repos complet).
        public void Remplir()
        {
            endurance = EnduranceMax;
            epuiseGalop = false;
        }

        // Une image : la réserve suit l'allure à laquelle il va VRAIMENT (vitesse au sol), entre les vitesses du pas, du trot et du galop.
        public void Suivre(float dt, float vitesse, float vitessePas, float vitesseTrot, float vitesseGalop)
        {
            float v = Mathf.Abs(vitesse);
            float variation = v > (vitesseTrot + vitesseGalop) * 0.5f ? -depenseGalop
                            : v > (vitessePas + vitesseTrot) * 0.5f ? recuperationTrot
                            : v > 0.3f ? recuperationPas : recuperationArret;
            float max = EnduranceMax;
            endurance = Mathf.Clamp(endurance + variation * dt, 0f, max);
            if (endurance <= 0f) epuiseGalop = true;   // vidé : il ne galope plus
            if (epuiseGalop && endurance >= seuilRegalop * max) epuiseGalop = false;
        }

        // L'allure qu'il peut tenir : celle demandée, ou le trot s'il est vidé.
        public int Limiter(int allure, int trot, int galop) => epuiseGalop && allure >= galop ? trot : allure;
    }
}

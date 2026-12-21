using UnityEngine;

namespace Ranch
{
    // LE CORPS D'UN BOVIN À UN ÂGE (2026-12-20, Docs/Animaux.md « La croissance ») : un modèle de Blender, son squelette et ses 6 animations. Il se
    // règle seul sur ce que fait la bête : il mesure son déplacement et joue l'arrêt, la marche, la course, le demi-tour ou la tête baissée, à la
    // cadence qui garde les pieds au sol. Tailles et vitesses : mesurées dans Blender à l'export (Bovins.json), en mètres.
    // Le virage et les sabots au sol : CorpsBovinVirage. (Réglée avant les cordes et la marque, qui se posent sur ses os.)
    [DefaultExecutionOrder(-50)]
    public partial class CorpsBovin : MonoBehaviour
    {
        [SerializeField] string nomAge = "Adulte";
        [SerializeField] Animator animator;
        [SerializeField] SkinnedMeshRenderer peau;
        [Header("Mesuré dans Blender")]
        [Tooltip("Hauteur du dos (m).")]
        [SerializeField] float hauteur = 1.35f;
        [Tooltip("Du milieu de la bête au museau, et à la queue (m).")]
        [SerializeField] float avant = 1f, arriere = 1f;
        [Tooltip("Vitesse (m/s) où les pieds ne glissent pas : au pas, à la course.")]
        [SerializeField] float vitessePas = 0.67f, vitesseCourse = 2.2f;
        [Header("Ressenti")]
        [Tooltip("La longueur de ses foulées au pas (1 = celle de l'animation). Plus long : les pattes battent moins vite pour la même vitesse.")]
        [SerializeField, Range(1f, 1.6f)] float longueurPas = 1.3f;
        [Tooltip("Plus haut : les pattes peuvent battre plus vite avant de passer à la course.")]
        [SerializeField, Min(1f)] float pasPresse = 1.7f;
        [Tooltip("La cadence la plus rapide des pattes (au-delà, les pieds glissent un peu).")]
        [SerializeField, Min(1f)] float cadenceMax = 2.2f;
        [Tooltip("Vitesse à laquelle la tête se baisse et se relève.")]
        [SerializeField, Min(0.1f)] float vitesseTete = 0.9f;

        static readonly int Arret = Animator.StringToHash("Arret"), Marche = Animator.StringToHash("Marche"), Tour = Animator.StringToHash("Tour");
        static readonly int Allure = Animator.StringToHash("Allure"), Cadence = Animator.StringToHash("Cadence"), Tete = Animator.StringToHash("Tete"), Sens = Animator.StringToHash("Sens");
        const float DegresParSecondeDuTour = 90f / (80f / 30f);   // le clip : un quart de tour en 80 images

        Bovin bete;
        Vector3 avantPosition;
        float avantAngle, vitesse, virage, tete, depuis;
        Transform avantParent;
        int etat;
        bool pret;

        public string NomAge => nomAge;
        public float Hauteur => hauteur;
        public float Avant => avant;
        public float Arriere => arriere;
        public SkinnedMeshRenderer Peau => peau;
        public float Vitesse => vitesse;
        // Sa vitesse (m/s) quand ses pattes battent à leur rythme naturel, au pas.
        public float PasNaturel => vitessePas * longueurPas * Mathf.Abs(transform.lossyScale.z);
        public float CadenceActuelle => etat == Marche ? Mathf.Abs(animator.GetFloat(Cadence)) : 0f;
        public string EnClair => etat == Marche ? (animator.GetFloat(Allure) > 1.5f ? "court" : "marche") : etat == Tour ? "tourne" : tete > 0.5f ? "broute" : "à l'arrêt";

        // Sa robe : la première matière du maillage (bouche, langue et yeux ne changent pas).
        public void Habiller(Material robe)
        {
            if (!robe || !peau) return;
            var m = peau.sharedMaterials;
            m[0] = robe;
            peau.sharedMaterials = m;
        }

        // Un corps en remplace un autre : il reprend où l'autre en était, la bête ne sursaute pas.
        public void Reprendre(CorpsBovin ancien)
        {
            if (!ancien || !ancien.pret) return;
            Preparer();
            vitesse = ancien.vitesse;
            virage = ancien.virage;
            tete = ancien.tete;
            etat = ancien.etat;
            foreach (int p in new[] { Allure, Cadence, Tete, Sens }) animator.SetFloat(p, ancien.animator.GetFloat(p));
            var info = ancien.animator.GetCurrentAnimatorStateInfo(0);
            animator.Play(etat, 0, info.normalizedTime % 1f);
            animator.Update(0f);
            ReprendreVirage(ancien);
        }

        void Preparer()
        {
            if (pret) return;
            pret = true;
            bete = GetComponentInParent<Bovin>();
            animator.applyRootMotion = false;
            etat = Arret;
            if (!bete) animator.Play(Arret, 0, Random.value);   // (décor : chacune à son moment)
            Noter();
        }

        void Noter()
        {
            var t = bete ? bete.transform : transform;
            avantParent = t.parent;
            avantPosition = t.localPosition;
            avantAngle = t.localEulerAngles.y;
        }

        void LateUpdate()
        {
            Preparer();
            if (!bete) return;
            if (Time.deltaTime > 0f) Suivre(Time.deltaTime);
            if (peau.isVisible) Orienter(Time.deltaTime);
            else LacherLeSol();
        }

        void Suivre(float dt)
        {
            var t = bete.transform;
            if (t.parent != avantParent) { Noter(); return; }   // (elle monte dans le van : pas un déplacement)
            // dans le repère de son parent : dans un van qui roule, elle est à l'arrêt
            Vector3 pas = t.localPosition - avantPosition;
            pas.y = 0f;
            float angle = Mathf.DeltaAngle(avantAngle, t.localEulerAngles.y);
            Noter();
            float echelle = Mathf.Max(0.05f, Mathf.Abs(transform.lossyScale.z));
            float v = pas.magnitude / dt / echelle;
            if (v > 12f) v = 0f;                                 // (téléportée)
            else if (Vector3.Dot(pas, t.localRotation * Vector3.forward) < 0f) v = -v;
            float doux = 1f - Mathf.Exp(-8f * dt);
            vitesse = Mathf.Lerp(vitesse, v, doux);
            virage = Mathf.Lerp(virage, Mathf.Abs(angle) > 60f ? 0f : angle / dt, doux);
            tete = Mathf.MoveTowards(tete, Mathf.Abs(vitesse) > 0.15f ? 0f : bete.TeteVoulue, vitesseTete * dt);

            float allant = Mathf.Abs(vitesse);
            depuis += dt;
            // deux seuils par passage : elle n'hésite pas entre deux animations
            bool surPlace = allant < 0.18f && Mathf.Abs(virage) > (etat == Tour ? 9f : 16f) && tete < 0.3f;
            // (elle se débat : ses pas sont faits par CorpsBovinPas, l'animation ne marche pas par-dessus)
            int voulu = EnLutte ? Arret : surPlace ? Tour : allant > (etat == Marche ? 0.07f : 0.14f) ? Marche : Arret;
            if (voulu != etat && (depuis > 0.2f || EnLutte))
            {
                etat = voulu;
                depuis = 0f;
                animator.CrossFadeInFixedTime(etat, EnLutte ? 0.15f : 0.35f, 0);
            }
            animator.SetFloat(Tete, tete);
            if (etat == Marche)
            {
                float foulee = vitessePas * longueurPas, presse = vitessePas * pasPresse;
                float x = Mathf.InverseLerp(presse, Mathf.Max(presse + 0.1f, vitesseCourse), allant);
                animator.SetFloat(Allure, 1f + x);
                animator.SetFloat(Cadence, Mathf.Clamp(allant / Mathf.Lerp(foulee, vitesseCourse, x), 0.35f, cadenceMax) * (vitesse < 0f ? -1f : 1f));
            }
            else if (etat == Tour)
            {
                animator.SetFloat(Sens, virage < 0f ? -1f : 1f);
                animator.SetFloat(Cadence, Mathf.Clamp(Mathf.Abs(virage) / DegresParSecondeDuTour, 0.5f, cadenceMax));
            }
        }
    }
}

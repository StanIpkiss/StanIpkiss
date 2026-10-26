using UnityEngine;

namespace Ranch
{
    // Le regard du modèle animé du cheval (Assets/Ranch/Modeles/Cheval, prefab Chevaux/ChevalModele). Les clips du cheval n'animent
    // pas les globes d'œil : ils restent fixés à la tête. Ce script les tourne vers `cible` (la tête de quelqu'un, un objet...) ou, sans
    // cible, les laisse regarder devant eux. Il tourne APRÈS l'Animator (LateUpdate) : il n'est jamais écrasé par un clip.
    //  - `limite` : de combien (degrés) un œil peut s'écarter de sa direction de repos (celle d'un cheval qui regarde droit devant lui : vers
    //    l'extérieur, un peu vers l'avant et vers le bas) ; au-delà, il s'arrête au bord (pas d'œil qui se retourne).
    //  - `vitesse` : vivacité du mouvement (plus grand = plus vif) ; `poids` : 0 = yeux au repos, 1 = suivent la cible.
    // Les directions de repos sont données dans le repère du prefab (X à droite du cheval, Y en haut, Z devant) ; elles viennent de la
    // texture et de la forme des globes dans Blender (axe optique mesuré). Le repos est lu dans l'Awake, sur la pose du FBX.
    public class RegardCheval : MonoBehaviour
    {
        [SerializeField] Transform oeilGauche;
        [SerializeField] Transform oeilDroit;
        [Tooltip("Ce que le cheval regarde. Vide : il regarde droit devant lui.")]
        public Transform cible;
        [SerializeField, Range(0f, 45f)] float limite = 18f;
        [SerializeField, Min(0f)] float vitesse = 10f;
        [SerializeField, Range(0f, 1f)] float poids = 1f;
        [Tooltip("Direction de repos de l'œil gauche, dans le repère du prefab (X à droite du cheval).")]
        [SerializeField] Vector3 axeGauche = new Vector3(-0.85f, -0.16f, 0.51f);
        [Tooltip("Direction de repos de l'œil droit, dans le repère du prefab.")]
        [SerializeField] Vector3 axeDroit = new Vector3(0.85f, -0.16f, 0.51f);

        class Oeil
        {
            public Transform os;
            public Quaternion reposLocal;     // rotation locale du globe au repos
            public Vector3 axeParent;         // direction de repos, dans le repère de l'os parent (la tête)
            public Vector3 directionLocale;   // direction actuelle (lissée), dans le repère de l'os parent
        }

        Oeil gauche;
        Oeil droit;

        public float Poids { get => poids; set => poids = Mathf.Clamp01(value); }

        // Un point à regarder (sans Transform : la tête du joueur, par exemple) ; `Relacher` : retour au regard devant soi (ou à `cible`).
        Vector3 pointVise;
        bool aUnPoint;
        public void Viser(Vector3 point) { pointVise = point; aUnPoint = true; }
        public void Relacher() => aUnPoint = false;

        void Awake()
        {
            gauche = Creer(oeilGauche, axeGauche);
            droit = Creer(oeilDroit, axeDroit);
        }

        Oeil Creer(Transform os, Vector3 axeRepere)
        {
            if (!os || !os.parent) return null;
            Vector3 axeMonde = transform.TransformDirection(axeRepere).normalized;
            var axeParent = os.parent.InverseTransformDirection(axeMonde);
            return new Oeil { os = os, reposLocal = os.localRotation, axeParent = axeParent, directionLocale = axeParent };
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            Tourner(gauche, dt);
            Tourner(droit, dt);
        }

        void Tourner(Oeil oeil, float dt)
        {
            if (oeil == null) return;
            var parent = oeil.os.parent;
            Vector3 reposMonde = parent.TransformDirection(oeil.axeParent).normalized;
            Vector3 voulue = reposMonde;
            if ((cible || aUnPoint) && poids > 0f)
            {
                Vector3 vers = (cible ? cible.position : pointVise) - oeil.os.position;
                if (vers.sqrMagnitude > 1e-6f)
                {
                    vers.Normalize();
                    float angle = Vector3.Angle(reposMonde, vers);
                    voulue = angle > limite ? Vector3.Slerp(reposMonde, vers, limite / angle) : vers;
                }
            }
            Vector3 voulueLocale = parent.InverseTransformDirection(voulue);
            float k = vitesse > 0f ? 1f - Mathf.Exp(-vitesse * dt) : 1f;
            oeil.directionLocale = Vector3.Slerp(oeil.directionLocale, voulueLocale, k).normalized;

            Quaternion repos = parent.rotation * oeil.reposLocal;
            Quaternion tourne = Quaternion.FromToRotation(reposMonde, parent.TransformDirection(oeil.directionLocale)) * repos;
            oeil.os.rotation = poids >= 1f ? tourne : Quaternion.Slerp(repos, tourne, poids);
        }
    }
}

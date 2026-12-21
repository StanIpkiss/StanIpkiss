using UnityEngine;

namespace Ranch
{
    // L'AVANT RÉEL d'un PNJ (2026-11-13, Benjamin : « il marche sur le côté, en avançant » ; la secrétaire restait de profil en
    // conversation) : chez le PnjModulaire, le corps animé ne regarde pas forcément l'avant de l'objet qui le porte (le biais vient du modèle
    // et de ses animations, pas de la rotation de l'objet : elle est à 0). On mesure donc où le CORPS regarde, sur son squelette : à plat, la
    // perpendiculaire à la ligne des deux hanches. Tout ce qui oriente un PNJ (marcher, se tourner vers une place, vers le joueur) vise avec
    // cet avant-là, en tournant son porteur du bon angle.
    public static class OrientationPnj
    {
        // Où regarde le corps (à plat, normalisé) ; sans squelette humanoïde : l'avant de l'objet animé.
        public static Vector3 Avant(Animator animator, Transform repli)
        {
            if (animator && animator.isHuman)
            {
                var gauche = animator.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
                var droite = animator.GetBoneTransform(HumanBodyBones.RightUpperLeg);
                if (gauche && droite)
                {
                    var versDroite = Vector3.ProjectOnPlane(droite.position - gauche.position, Vector3.up);
                    if (versDroite.sqrMagnitude > 0.0001f) return Vector3.Cross(versDroite.normalized, Vector3.up).normalized;
                }
            }
            var t = animator ? animator.transform : repli;
            var avant = t ? Vector3.ProjectOnPlane(t.forward, Vector3.up) : Vector3.forward;
            return avant.sqrMagnitude > 0.0001f ? avant.normalized : Vector3.forward;
        }

        // L'angle (degrés, signé) entre l'avant du porteur et l'avant réel du corps.
        public static float Biais(Transform porteur, Animator animator) =>
            Vector3.SignedAngle(Vector3.ProjectOnPlane(porteur.forward, Vector3.up), Avant(animator, porteur), Vector3.up);

        // La rotation à donner au porteur pour que le CORPS regarde dans cette direction (à plat).
        public static Quaternion PourRegarder(Transform porteur, Animator animator, Vector3 direction, float biais)
        {
            direction = Vector3.ProjectOnPlane(direction, Vector3.up);
            if (direction.sqrMagnitude < 0.0001f) return porteur.rotation;
            return Quaternion.LookRotation(direction.normalized) * Quaternion.Euler(0f, -biais, 0f);
        }

        // Le biais d'un PNJ, mesuré au repos et gardé (la marche le fait un peu osciller : on ne le remesure pas à chaque pas).
        public static float BiaisGarde(Transform porteur, Animator animator)
        {
            if (!porteur) return 0f;
            var memoire = porteur.GetComponent<BiaisPnj>();
            if (!memoire) memoire = porteur.gameObject.AddComponent<BiaisPnj>();   // (pas « ?? » : un composant absent est un faux null)
            if (!memoire.mesure)
            {
                memoire.valeur = Biais(porteur, animator);
                memoire.mesure = true;
            }
            return memoire.valeur;
        }
    }

    // La MARCHE d'un PNJ (2026-11-13, Benjamin : « il ne marche pas, il glisse ») : un seul endroit règle son animation, à sa vitesse
    // réelle. Le clip de marche avance à 1,53 m/s (Docs/Joueur.md) : on joue la marche pleine (Avant = 1,53) à la vitesse de lecture
    // vitesse / 1,53 (bornée), au lieu de la mélanger avec l'arrêt (les pieds glissaient). 0 : à l'arrêt, lecture normale.
    // Au-delà de `DebutCourse` (2026-11-14 : un témoin qui fuit), la COURSE du même contrôleur (Avant = 4, le clip avance à 4 m/s).
    public static class MarchePnj
    {
        public const float VitesseClip = 1.53f, VitesseCourse = 4f, DebutCourse = 2.6f;

        static readonly int Avant = Animator.StringToHash("Avant");

        // « Ce contrôleur a-t-il le paramètre Avant ? », mémorisé par contrôleur (animator.parameters alloue un tableau à chaque appel).
        static readonly System.Collections.Generic.Dictionary<int, bool> aAvant = new System.Collections.Generic.Dictionary<int, bool>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Oublier() => aAvant.Clear();

        static bool ALeParametre(Animator animator)
        {
            var controleur = animator.runtimeAnimatorController;
            if (!controleur) return false;
            int cle = controleur.GetInstanceID();
            if (!aAvant.TryGetValue(cle, out bool a))
            {
                a = false;
                foreach (var p in animator.parameters)
                    if (p.name == "Avant") { a = true; break; }
                aAvant[cle] = a;
            }
            return a;
        }

        // À reculons (2026-12-21 : il tire un transpalette hors d'un camion) ; le recul du même contrôleur avance aussi à 1,53. Fini : Regler(0).
        public static void Reculer(Animator animator, float vitesse)
        {
            if (!animator || !animator.isActiveAndEnabled || !ALeParametre(animator)) return;
            animator.SetFloat(Avant, -VitesseClip);
            animator.speed = Mathf.Clamp(vitesse / VitesseClip, 0.5f, 1.6f);
        }

        public static void Regler(Animator animator, float vitesse)
        {
            if (!animator || !animator.isActiveAndEnabled || !ALeParametre(animator)) return;
            if (vitesse <= 0.05f)
            {
                animator.SetFloat(Avant, 0f);
                animator.speed = 1f;
                return;
            }
            if (vitesse >= DebutCourse)
            {
                animator.SetFloat(Avant, VitesseCourse);
                animator.speed = Mathf.Clamp(vitesse / VitesseCourse, 0.7f, 1.4f);
                return;
            }
            animator.SetFloat(Avant, VitesseClip);
            animator.speed = Mathf.Clamp(vitesse / VitesseClip, 0.5f, 1.6f);
        }
    }

    // La mesure du biais d'un PNJ, gardée sur son porteur (posée par OrientationPnj).
    public class BiaisPnj : MonoBehaviour
    {
        public bool mesure;
        public float valeur;
    }
}

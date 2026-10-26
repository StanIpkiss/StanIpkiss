using UnityEngine;

namespace Ranch
{
    // Le support de selle d'un box (un bras contre le mur, que la selle enfourche). Selle en main, [E] dessus : elle y est rangée. Libre
    // quand aucune selle n'y est posée. La selle d'un box y est déjà au départ (voir Selle) ; reprise, elle se range ici ou sur un autre support.
    public class SupportSelle : MonoBehaviour, IInteractif
    {
        [Tooltip("Où la selle se pose, par rapport à ce support (le bras est dessous).")]
        [SerializeField] Vector3 positionSelle = new Vector3(0f, 0.03f, 0f);
        [Tooltip("De combien la selle est tournée (degrés, autour de Y) : elle enfourche le bras, sa longueur le long de lui.")]
        [SerializeField] float rotationSelle = 90f;

        // Une selle est déjà posée ici ?
        bool Occupe
        {
            get
            {
                Vector3 place = transform.TransformPoint(positionSelle);
                foreach (var selle in Selle.Toutes)
                    if (selle.EstPose && !selle.Porteur && (selle.transform.position - place).sqrMagnitude < 0.25f) return true;
                return false;
            }
        }

        public string Decrire(Mains mains, out bool peutAgir)
        {
            peutAgir = false;
            if (!(mains.Inventaire && mains.Inventaire.EnMain is Selle)) return null;
            if (Occupe) return "Le support est déjà pris";
            peutAgir = true;
            return "Ranger la selle sur son support";
        }

        public void Interagir(Mains mains)
        {
            if (!(mains.Inventaire && mains.Inventaire.EnMain is Selle selle) || Occupe) return;
            mains.Inventaire.Retirer(selle);
            selle.Accrocher(transform.parent, transform.localPosition + transform.localRotation * positionSelle,
                transform.localRotation * Quaternion.Euler(0f, rotationSelle, 0f));
        }
    }
}

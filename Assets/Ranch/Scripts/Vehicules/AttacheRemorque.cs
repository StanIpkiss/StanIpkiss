using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // L'ATTACHE DE LA REMORQUE (2026-12-19, Benjamin : « l'interaction, elle doit se faire sur la partie de l'attache de la remorque, et on ne peut
    // pas le faire sur la porte ; chaque interaction doit correspondre à là où on regarde ») : accrocher et décrocher se font SEULEMENT en
    // regardant le timon. Posée par la remorque au lancement (Remorque.PreparerAttache).
    public class AttacheRemorque : MonoBehaviour, IInteractif, IActionsColonne
    {
        public Remorque Remorque { get; set; }
        static readonly RaycastHit[] touches = new RaycastHit[24];
        static readonly List<ActionColonne> rien = new List<ActionColonne>();

        // Le timon que ce regard touche en premier ; null : aucun. Le corps du véhicule (un gros cylindre invisible, qui dépasse à l'arrière) ne
        // le cache pas ; sa carrosserie, si.
        public static AttacheRemorque Vise(Ray regard, float portee, Transform joueur)
        {
            int n = Physics.RaycastNonAlloc(regard, touches, portee, ~0, QueryTriggerInteraction.Ignore);
            Collider premier = null;
            float mieux = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                var c = touches[i].collider;
                if (touches[i].distance >= mieux || c.transform.IsChildOf(joueur)) continue;
                if (c is CharacterController && c.GetComponent<Vehicule>()) continue;
                mieux = touches[i].distance;
                premier = c;
            }
            return premier ? premier.GetComponent<AttacheRemorque>() : null;
        }

        public string Decrire(Mains mains, out bool peutAgir)
        {
            peutAgir = false;
            return Remorque ? Remorque.TexteAttache(mains, out peutAgir) : null;
        }

        public void Interagir(Mains mains) { if (Remorque) Remorque.Atteler(); }

        // Toujours la colonne, même pour une seule ligne (2026-12-17 : [E] décrochait sans rien montrer).
        public bool ColonneMemeSeule => true;
        public List<ActionColonne> ActionsColonne(Mains mains) => rien;
    }
}

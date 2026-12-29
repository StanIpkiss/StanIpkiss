using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // UN CORPS QU'ON NE VOIT PAS (2026-12-28, les salariés qui vont à leur voiture : EmployeLivraison) : il est là, il vit, rien de lui ne se dessine, même ce
    // qu'il prend en main après.
    public class CorpsCache : MonoBehaviour
    {
        readonly List<Renderer> rendus = new List<Renderer>();

        public static void Cacher(Transform corps)
        {
            if (!corps) return;
            if (!corps.TryGetComponent(out CorpsCache c)) c = corps.gameObject.AddComponent<CorpsCache>();
            c.enabled = true;
            c.Eteindre(true);
        }

        public static void Montrer(Transform corps)
        {
            if (!corps || !corps.TryGetComponent(out CorpsCache c) || !c.enabled) return;
            c.enabled = false;
            c.Eteindre(false);
        }

        void LateUpdate() => Eteindre(true);

        void Eteindre(bool oui)
        {
            GetComponentsInChildren(true, rendus);
            foreach (var r in rendus) if (r.forceRenderingOff != oui) r.forceRenderingOff = oui;
        }
    }
}

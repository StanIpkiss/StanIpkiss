using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // UNE PALETTE et ses caisses (2026-12-21, Docs/Abattoir.md) : sur un transpalette, posée devant chez le commerçant, puis dans sa boutique. Posée, on
    // la contourne (son collider) ; levée, elle suit le transpalette. Repère : l'origine au sol, au milieu ; les fourches entrent le long de Z.
    public class Palette : MonoBehaviour
    {
        [SerializeField] PileCaisses pile;
        [SerializeField] Collider solide;
        public const float Longueur = 1.3f, Largeur = 1.2f, Epaisseur = 0.13f;

        public PileCaisses Pile => pile;
        public bool Solide { set { if (solide) solide.enabled = value; } }

        // Des palettes vides, debout l'une contre l'autre, pour les porter à deux mains (l'origine : leur milieu).
        public static GameObject Paquet(List<Palette> palettes)
        {
            var paquet = new GameObject("Palettes vides (portées)");
            for (int i = 0; i < palettes.Count; i++)
            {
                if (!palettes[i]) continue;
                palettes[i].Solide = false;
                var t = palettes[i].transform;
                t.SetParent(paquet.transform, false);
                t.localPosition = new Vector3(0f, 0f, i * Epaisseur);
                t.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            }
            return paquet;
        }
    }
}

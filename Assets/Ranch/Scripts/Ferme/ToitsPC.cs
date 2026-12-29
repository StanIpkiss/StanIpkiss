using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Ranch
{
    // Les TOITS pendant la vue iso du PC (2026-11-24, Benjamin : les brouettes restent dans la grange ; « quand ça gêne, tu peux mettre le toit
    // avec une opacité très faible ») : le toit et la charpente des granges et des écuries deviennent presque transparents (et ne font plus
    // d'ombre), pour voir et viser ce qui est dessous ; ils reviennent dès qu'on quitte la vue. Seulement pendant la vue : ni les prefabs ni
    // les matériaux du projet ne changent (copies).
    public class ToitsPC
    {
        const float Opacite = 0.12f;

        readonly List<(MeshRenderer rendu, Material[] materiaux, ShadowCastingMode ombre)> toits = new List<(MeshRenderer, Material[], ShadowCastingMode)>();
        readonly Dictionary<Material, Material> copies = new Dictionary<Material, Material>();
        bool transparents;

        public void Regler(bool oui)
        {
            if (oui == transparents) return;
            transparents = oui;
            if (oui)
            {
                foreach (var g in Object.FindObjectsByType<Grange>(FindObjectsSortMode.None)) Ajouter(g.transform.parent ? g.transform.parent : g.transform);
                foreach (var b in BoxCheval.Tous) if (b && b.transform.parent) Ajouter(b.transform.parent);
                return;
            }
            foreach (var (rendu, materiaux, ombre) in toits)
            {
                if (!rendu) continue;
                rendu.sharedMaterials = materiaux;
                rendu.shadowCastingMode = ombre;
            }
            toits.Clear();
        }

        // Ce collider est celui d'un toit rendu transparent (la souris passe à travers).
        public bool EstUnToit(Collider c)
        {
            foreach (var (rendu, _, _) in toits) if (rendu && rendu.gameObject == c.gameObject) return true;
            return false;
        }

        public void Detruire()
        {
            Regler(false);
            foreach (var copie in copies.Values) if (copie) Object.Destroy(copie);
            copies.Clear();
        }

        void Ajouter(Transform batiment)
        {
            foreach (Transform enfant in batiment)
            {
                if (enfant.name != "Toit" && enfant.name != "Poutre") continue;
                if (!enfant.TryGetComponent<MeshRenderer>(out var rendu) || toits.Exists(t => t.rendu == rendu)) continue;
                var origine = rendu.sharedMaterials;
                toits.Add((rendu, origine, rendu.shadowCastingMode));
                var clairs = new Material[origine.Length];
                for (int i = 0; i < origine.Length; i++) clairs[i] = Copie(origine[i]);
                rendu.sharedMaterials = clairs;
                rendu.shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        Material Copie(Material m)
        {
            if (!m) return m;
            if (copies.TryGetValue(m, out var copie) && copie) return copie;
            return copies[m] = Transparent(m, Opacite);
        }

        // Une copie presque transparente de cette matière (à détruire par celui qui la demande).
        public static Material Transparent(Material m, float opacite)
        {
            var copie = new Material(m) { name = m.name + " (transparent)" };
            copie.SetFloat("_Surface", 1f);
            copie.SetFloat("_Blend", 0f);
            copie.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            copie.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            copie.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            copie.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            copie.SetFloat("_ZWrite", 0f);
            copie.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            copie.SetOverrideTag("RenderType", "Transparent");
            copie.renderQueue = (int)RenderQueue.Transparent;
            if (copie.HasProperty("_BaseColor"))
            {
                var c = copie.GetColor("_BaseColor");
                c.a = opacite;
                copie.SetColor("_BaseColor", c);
            }
            return copie;
        }
    }
}

using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

namespace Ranch
{
    // UNE COPIE QUI SE VOIT, ET RIEN D'AUTRE (2026-12-28, la vue 3D de la page « Livraison ») : les formes, les matières, les os et les animations d'un objet de la
    // partie, sans aucun de ses scripts ni de ses colliders. La copie d'une vache respire, mais ce n'est pas une vache : ni faim, ni troupeau, ni sauvegarde.
    public static class CopieVisuelle
    {
        // « sans » : ce qu'on ne copie pas (avec tout ce qu'il porte). « eteints » : ce qui est caché en ce moment aussi (John, devant son PC).
        public static Transform De(Transform source, Transform parent, System.Predicate<Transform> sans = null, bool eteints = false, int couche = 0)
        {
            // (les versions allégées, vues de loin, ne s'ajoutent pas à celle de près)
            var deLoin = new HashSet<Renderer>();
            foreach (var groupe in source.GetComponentsInChildren<LODGroup>(true))
            {
                var niveaux = groupe.GetLODs();
                for (int i = 1; i < niveaux.Length; i++) deLoin.UnionWith(niveaux[i].renderers);
                if (niveaux.Length > 0) deLoin.ExceptWith(niveaux[0].renderers);
            }
            var lien = new Dictionary<Transform, Transform>();
            var racine = Copier(source, parent, sans, lien);
            racine.gameObject.SetActive(false);
            foreach (var paire in lien) Habiller(paire.Key, paire.Value, lien, deLoin, eteints, couche);
            foreach (var paire in lien) if (paire.Key.TryGetComponent(out Animator a)) Animer(a, paire.Value);
            racine.gameObject.SetActive(true);
            return racine;
        }

        static Transform Copier(Transform source, Transform parent, System.Predicate<Transform> sans, Dictionary<Transform, Transform> lien)
        {
            var t = new GameObject(source.name).transform;
            t.SetParent(parent, false);
            t.SetLocalPositionAndRotation(source.localPosition, source.localRotation);
            t.localScale = source.localScale;
            t.gameObject.SetActive(source.gameObject.activeSelf);
            lien[source] = t;
            foreach (Transform enfant in source) if (sans == null || !sans(enfant)) Copier(enfant, t, sans, lien);
            return t;
        }

        static readonly MaterialPropertyBlock bloc = new MaterialPropertyBlock();
        static void Habiller(Transform source, Transform copie, Dictionary<Transform, Transform> lien, HashSet<Renderer> deLoin, bool eteints, int couche)
        {
            copie.gameObject.layer = couche;
            if (!source.TryGetComponent(out Renderer r) || (!r.enabled && !eteints) || r.shadowCastingMode == ShadowCastingMode.ShadowsOnly || deLoin.Contains(r)) return;
            if (source.TryGetComponent(out TMP_Text _)) return;
            Renderer c;
            if (r is SkinnedMeshRenderer peau)
            {
                if (!peau.sharedMesh) return;
                var p = copie.gameObject.AddComponent<SkinnedMeshRenderer>();
                var os = peau.bones;
                for (int i = 0; i < os.Length; i++) os[i] = os[i] && lien.TryGetValue(os[i], out var o) ? o : null;
                p.sharedMesh = peau.sharedMesh;
                p.bones = os;
                p.rootBone = peau.rootBone && lien.TryGetValue(peau.rootBone, out var base_) ? base_ : null;
                p.localBounds = peau.localBounds;
                p.updateWhenOffscreen = true;   // (assis, il sort de la boîte de sa pose debout)
                for (int i = 0; i < peau.sharedMesh.blendShapeCount; i++) p.SetBlendShapeWeight(i, peau.GetBlendShapeWeight(i));
                c = p;
            }
            else if (r is MeshRenderer && source.TryGetComponent(out MeshFilter forme) && forme.sharedMesh)
            {
                copie.gameObject.AddComponent<MeshFilter>().sharedMesh = forme.sharedMesh;
                c = copie.gameObject.AddComponent<MeshRenderer>();
            }
            else return;
            c.sharedMaterials = r.sharedMaterials;
            c.shadowCastingMode = r.shadowCastingMode;
            c.receiveShadows = r.receiveShadows;
            if (!r.HasPropertyBlock()) return;
            r.GetPropertyBlock(bloc);
            c.SetPropertyBlock(bloc);
        }

        // Le même geste, au même moment ; il continue tout seul.
        static void Animer(Animator source, Transform copie)
        {
            if (!source.runtimeAnimatorController) return;
            var a = copie.gameObject.AddComponent<Animator>();
            a.runtimeAnimatorController = source.runtimeAnimatorController;
            a.avatar = source.avatar;
            a.applyRootMotion = false;
            a.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        }

        // La boîte de ses formes, dans le repère de « racine » (les corps animés n'y comptent pas). « garde » : seulement celles-là.
        public static Bounds Boite(Transform racine, Transform objet, System.Predicate<Transform> garde = null)
        {
            var b = new Bounds();
            bool vide = true;
            foreach (var forme in objet.GetComponentsInChildren<MeshFilter>())
            {
                if (garde != null && !garde(forme.transform)) continue;
                var m = racine.worldToLocalMatrix * forme.transform.localToWorldMatrix;
                var l = forme.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var p = m.MultiplyPoint3x4(l.center + Vector3.Scale(l.extents, new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f)));
                    if (vide) { b = new Bounds(p, Vector3.zero); vide = false; } else b.Encapsulate(p);
                }
            }
            return b;
        }
    }
}

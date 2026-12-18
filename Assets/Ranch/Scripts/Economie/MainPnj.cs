using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // CE QU'UN PNJ TIENT ET OÙ IL VA (2026-12-11, prototype économique du Studio, DEC-002 / DEC-003, Docs/EconomieBoucherie.md) : les petites
    // briques communes à l'habitant, à l'éleveur et au boucher.
    //  - Tenir : un objet simple (un morceau de viande, une caisse, un billet) accroché à l'os de SA MAIN DROITE (il suit le bras) ;
    //  - Marcher : il suit un chemin (CorpsPnj) jusqu'au bout ; garde-fou : `limite` secondes.
    public static class MainPnj
    {
        // L'os de la main droite (sans squelette humanoïde : le PNJ lui-même).
        public static Transform Main(Transform pnj)
        {
            if (!pnj) return null;
            var animator = pnj.GetComponentInChildren<Animator>();
            var os = animator && animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.RightHand) : null;
            return os ? os : pnj;
        }

        // Un pavé de cette taille (m, dans le monde) dans sa main : avec ce matériau, sinon de cette couleur. Sans collider.
        public static GameObject Tenir(Transform pnj, string nom, Vector3 taille, Material materiau, Color couleur)
        {
            var main = Main(pnj);
            if (!main) return null;
            var o = GameObject.CreatePrimitive(PrimitiveType.Cube);
            o.name = nom;
            Object.Destroy(o.GetComponent<Collider>());
            o.transform.SetParent(main, false);
            // (au creux de la main, un peu vers les doigts)
            var echelle = main.lossyScale;
            float ex = Mathf.Max(0.0001f, Mathf.Abs(echelle.x)), ey = Mathf.Max(0.0001f, Mathf.Abs(echelle.y)), ez = Mathf.Max(0.0001f, Mathf.Abs(echelle.z));
            o.transform.localPosition = new Vector3(0f, 0.07f / ey, 0.03f / ez);
            o.transform.localScale = new Vector3(taille.x / ex, taille.y / ey, taille.z / ez);
            var rendu = o.GetComponent<Renderer>();
            if (materiau) rendu.sharedMaterial = materiau;
            else rendu.material.color = couleur;
            return o;
        }

        public static void Lacher(ref GameObject tenu)
        {
            if (tenu) Object.Destroy(tenu);
            tenu = null;
        }

        // Il suit ce chemin jusqu'au bout (et se tourne vers « face ») ; faux s'il n'est pas arrivé avant la limite.
        public static IEnumerator Marcher(CorpsPnj corps, IList<Vector3> chemin, Vector3? face, float limite = 90f)
        {
            if (!corps || chemin == null || chemin.Count == 0) yield break;
            corps.SuivreChemin(chemin, face);
            float fin = Time.time + limite;
            yield return null;
            while (corps && !corps.Arrive && Time.time < fin) yield return new WaitForSeconds(0.2f);
        }

        // Un chemin fait de morceaux (les points de chacun, à la suite).
        public static List<Vector3> Chemin(params IEnumerable<Vector3>[] morceaux)
        {
            var points = new List<Vector3>();
            foreach (var m in morceaux) if (m != null) points.AddRange(m);
            return points;
        }
    }
}

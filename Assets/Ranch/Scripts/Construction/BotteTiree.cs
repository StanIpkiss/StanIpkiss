using UnityEngine;

namespace Ranch
{
    // UNE BOTTE QU'UN HOMME TIRE derrière lui, au bout d'une corde (essai « Le ranch qui grandit », 2026-12-29) : les hommes du voisin emportent le foin qu'on leur a donné.
    public class BotteTiree : MonoBehaviour
    {
        Transform homme;
        CordeTiree corde;

        public static BotteTiree Attacher(GameObject botte, Transform homme)
        {
            var b = botte.AddComponent<BotteTiree>();
            b.homme = homme;
            b.corde = CordeTiree.Creer(botte.transform);
            return b;
        }

        void LateUpdate()
        {
            if (!homme) { Destroy(gameObject); return; }
            float longueur = (ForetRanch.Actuelle ? ForetRanch.Actuelle.Reglages.cordeDesHommes : 2.2f);
            Vector3 ecart = transform.position - homme.position;
            ecart.y = 0f;
            if (ecart.magnitude > longueur)
            {
                ecart = ecart.normalized * longueur;
                Vector3 p = homme.position + ecart;
                p.y = TerrainJeu.Sol(p, homme.position.y);
                transform.SetPositionAndRotation(p, Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(-ecart), 120f * Time.deltaTime));
            }
            corde.Tendre(homme, transform.position + Vector3.up * 0.45f - ecart.normalized * 0.5f);
        }
    }

    // La corde entre la main d'un homme et ce qu'il tire.
    public class CordeTiree : MonoBehaviour
    {
        LineRenderer trait;
        Transform qui, main;

        public static CordeTiree Creer(Transform charge)
        {
            var o = new GameObject("Corde");
            o.transform.SetParent(charge, false);
            var c = o.AddComponent<CordeTiree>();
            c.trait = o.AddComponent<LineRenderer>();
            c.trait.useWorldSpace = true;
            c.trait.widthMultiplier = 0.028f;
            c.trait.positionCount = 5;
            c.trait.sharedMaterial = MateriauxPartages.Lit(new Color(0.62f, 0.5f, 0.33f));
            return c;
        }

        public void Tendre(Transform homme, Vector3 bout)
        {
            if (qui != homme)
            {
                qui = homme;
                main = null;
                foreach (var a in homme.GetComponentsInChildren<Animator>()) if (a.isHuman) { main = a.GetBoneTransform(HumanBodyBones.RightHand); break; }
            }
            Vector3 depart = main ? main.position : homme.position + Vector3.up * 0.95f;
            for (int i = 0; i < 5; i++)
            {
                float t = i / 4f;
                trait.SetPosition(i, Vector3.Lerp(depart, bout, t) + Vector3.down * (Mathf.Sin(t * Mathf.PI) * 0.06f));
            }
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // LE TAS DE FOIN (essai « Le ranch qui grandit », 2026-12-29) : les bottes qu'on a, visibles. Au ranch, il montre le foin du stock du PC (une botte par 240 kg), plus celles
    // promises au voisin tant que ses hommes ne les ont pas emportées. Chez le voisin (sans zone), il montre celles qu'on lui a données.
    public class TasDeFoin : MonoBehaviour
    {
        [Tooltip("Le ranch dont il montre le foin. Vide : il ne montre que les bottes qu'on y apporte (chez le voisin).")]
        [SerializeField] ZoneRanch zone;
        [Tooltip("Le modèle de la botte (Modeles/Foin/BotteFoin.bytes), le même que celle du support d'un pâturage.")]
        [SerializeField] TextAsset modele;
        [SerializeField] Material matiere;
        [Tooltip("Bottes côte à côte, et rangées : au-delà, elles montent.")]
        [SerializeField] Vector2Int rangees = new Vector2Int(3, 2);
        [Tooltip("Jamais plus de bottes visibles que cela.")]
        [SerializeField, Min(1)] int visiblesMax = 24;
        [Tooltip("Ce qui empêche de le traverser : il monte avec lui.")]
        [SerializeField] BoxCollider corps;

        static readonly Vector3 Botte = new Vector3(1.5f, 1.08f, 1.12f);   // la place d'une botte
        static Mesh forme;

        readonly List<GameObject> visibles = new List<GameObject>();
        int promises, apportees, montrees = -1;
        float prochain;

        public int Promises => promises;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Oublier() => forme = null;

        static float PoidsBotte => ForetRanch.Actuelle ? ForetRanch.Actuelle.Reglages.poidsBotte : 240f;

        // ───── Le stock du ranch ─────

        public static float Stock(ZoneRanch z)
        {
            float total = 0f;
            if (z) foreach (var f in z.FoinEnAttente) total += f.quantite;
            return total;
        }

        // Combien de bottes entières on peut donner.
        public int Disponibles => zone ? Mathf.FloorToInt((Stock(zone) + 0.5f) / PoidsBotte) : 0;

        // Données au voisin : elles sortent du stock, et restent sur le tas jusqu'à ce que ses hommes les emportent.
        public bool Promettre(int bottes)
        {
            if (bottes > Disponibles) return false;
            float reste = bottes * PoidsBotte;
            for (int i = zone.FoinEnAttente.Count - 1; i >= 0 && reste > 0f; i--)
            {
                float ici = zone.FoinEnAttente[i].quantite, pris = Mathf.Min(ici, reste);
                zone.ReduireFoin(i, ici - pris);
                reste -= pris;
            }
            promises += bottes;
            Montrer();
            return true;
        }

        // Un homme du voisin en prend une : elle quitte le tas.
        public BotteTiree Emporter(Transform homme)
        {
            if (promises <= 0) return null;
            Vector3 la = transform.TransformPoint(Place(Mathf.Max(0, Mathf.Min(montrees, visiblesMax) - 1)));
            promises--;
            Montrer();
            la.y = TerrainJeu.Sol(la, transform.position.y);
            var o = NouvelleBotte(null);
            o.transform.SetPositionAndRotation(la, transform.rotation);
            return BotteTiree.Attacher(o, homme);
        }

        public void Apporter(BotteTiree botte)
        {
            if (botte) Destroy(botte.gameObject);
            apportees++;
            Montrer();
        }

        // ───── Devant lui ─────

        public Vector3 Devant(int rang) => transform.TransformPoint(new Vector3((rang % 3 - 1) * 1.1f, 0f, rangees.y * Botte.z * 0.5f + 1.1f));

        // ───── Ce qu'on voit ─────

        void Start() => Montrer();

        void Update()
        {
            if (Time.time < prochain) return;
            prochain = Time.time + 0.4f;
            Montrer();
        }

        Vector3 Place(int i)
        {
            int parEtage = Mathf.Max(1, rangees.x * rangees.y), etage = i / parEtage;
            i %= parEtage;
            float x = (i % rangees.x - (rangees.x - 1) * 0.5f) * Botte.x, z = (rangees.y - 1) * 0.5f * Botte.z - i / rangees.x * Botte.z;
            // (un étage sur deux, un peu décalé : ça tient mieux à l'œil)
            return new Vector3(x + (etage % 2) * 0.12f, etage * Botte.y, z);
        }

        GameObject NouvelleBotte(Transform parent)
        {
            if (!forme && modele)
            {
                // de loin (12 % des brins, plus larges) : la même masse, beaucoup plus légère
                var n = new MaillageBotte(modele.bytes, new[] { 0.12f }, new[] { 5f }).niveaux[0];
                forme = new Mesh { name = "Botte du tas", indexFormat = n.points.Length > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
                forme.SetVertices(n.points);
                forme.SetNormals(n.normales);
                forme.SetColors(n.couleurs);
                forme.SetTriangles(n.triangles, 0);
                forme.RecalculateBounds();
            }
            var o = new GameObject("Botte de foin");
            if (parent) o.transform.SetParent(parent, false);
            o.AddComponent<MeshFilter>().sharedMesh = forme;
            o.AddComponent<MeshRenderer>().sharedMaterial = matiere;
            return o;
        }

        void Montrer()
        {
            int n = Disponibles + promises + apportees;
            if (n == montrees) return;
            montrees = n;
            n = Mathf.Min(n, visiblesMax);
            while (visibles.Count < n)
            {
                var o = NouvelleBotte(transform);
                o.transform.localPosition = Place(visibles.Count);
                o.transform.localRotation = Quaternion.Euler(0f, visibles.Count % 2 * 180f + (visibles.Count * 37 % 7 - 3), 0f);
                visibles.Add(o);
            }
            for (int i = 0; i < visibles.Count; i++) if (visibles[i].activeSelf != i < n) visibles[i].SetActive(i < n);
            if (!corps) return;
            corps.enabled = n > 0;
            if (n == 0) return;
            int parEtage = Mathf.Max(1, rangees.x * rangees.y);
            float haut = ((n - 1) / parEtage + 1) * Botte.y;
            corps.center = new Vector3(0f, haut * 0.5f, 0f);
            corps.size = new Vector3(rangees.x * Botte.x, haut, rangees.y * Botte.z);
        }

#if UNITY_EDITOR
        public void Configurer(TextAsset saBotte, Material saMatiere, BoxCollider sonCorps) { modele = saBotte; matiere = saMatiere; corps = sonCorps; }
#endif
    }
}

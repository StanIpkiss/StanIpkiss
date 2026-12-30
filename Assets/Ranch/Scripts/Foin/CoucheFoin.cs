using UnityEngine;

namespace Ranch
{
    // Une fourchée dans le râtelier (ChutePaille) : elle tombe des dents, se pose et reste là, jusqu'à ce que les bêtes la mangent. Créée et suivie par Ratelier.
    [DefaultExecutionOrder(50)]   // après la fourche
    public class CoucheFoin : MonoBehaviour
    {
        ChutePaille chute;
        Mesh mesh;
        MeshRenderer rendu;
        Transform charge;
        Vector3 ouCharge;
        Quaternion sensCharge;
        float debut, entiere, montree = 1f;
        bool posee;
        MouvementPaille.Brins brins;

        public float Quantite { get; private set; }
        public Bounds Boite => rendu.bounds;
        public float Epaisseur(float x, float z) => chute.Epaisseur(x, z) * (Quantite / entiere);

        // foin : le tas du râtelier (son repère) ; retournee : le sens de la charge une fois la fourche à l'envers (monde) ; x : où, le long du râtelier ; part, pleinApres : voir ChutePaille.Lancer.
        public static CoucheFoin Verser(Transform foin, FormePaille fourchee, Quaternion retournee, float x, float quantite, float part, float pleinApres, System.Func<float, float, float> sol)
        {
            var c = new GameObject("Fourchée de foin").AddComponent<CoucheFoin>();
            c.transform.SetParent(foin.parent, false);
            c.transform.SetLocalPositionAndRotation(foin.localPosition, foin.localRotation);
            c.Quantite = c.entiere = quantite;
            c.charge = fourchee.Rendu.transform;
            c.debut = Time.time;
            var b = c.brins = fourchee.Brins;
            c.chute = new ChutePaille(b);
            c.chute.Lancer(Quaternion.Inverse(c.transform.rotation) * retournee, c.charge.lossyScale.x, x, part, pleinApres, sol);
            c.mesh = new Mesh { name = "Fourchée de foin", hideFlags = HideFlags.DontSave };
            c.mesh.MarkDynamic();
            c.mesh.SetVertices(b.points);
            c.mesh.SetNormals(b.normales);
            c.mesh.SetColors(b.couleurs);
            c.mesh.SetTriangles(b.triangles, 0);
            c.mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 5f);
            c.gameObject.AddComponent<MeshFilter>().sharedMesh = c.mesh;
            c.rendu = c.gameObject.AddComponent<MeshRenderer>();
            c.rendu.sharedMaterial = fourchee.Rendu.sharedMaterial;
            c.rendu.shadowCastingMode = fourchee.Rendu.shadowCastingMode;
            var bloc = new MaterialPropertyBlock();
            fourchee.Rendu.GetPropertyBlock(bloc);   // (la teinte de ce foin)
            c.rendu.SetPropertyBlock(bloc);
            c.LateUpdate();
            return c;
        }

        // Rend ce qui a été mangé ici.
        public float Manger(float quantite)
        {
            float pris = Mathf.Min(quantite, Quantite);
            Quantite -= pris;
            return pris;
        }

        // Mêlée à une autre nourriture (la mangeoire des croisements) : des brins prennent la couleur de l'autre, jusqu'à la moitié.
        // melange : 0 à 1. Faux : elle tombe encore, à refaire.
        public bool Meler(Color mienne, Color autre, float melange)
        {
            if (!posee) return false;
            mienne = mienne.linear;   // (les couleurs des sommets sont en linéaire)
            autre = autre.linear;
            var couleurs = new Color[brins.couleurs.Length];
            for (int k = 0; k < brins.corps; k++) couleurs[k] = brins.couleurs[k] * Color.Lerp(mienne, autre, 0.5f * melange);
            for (int i = 0; i < brins.centres.Length; i++)
            {
                int debut = brins.debuts[i];
                float tirage = Mathf.Repeat(i * 0.61803f, 1f);   // (toujours les mêmes brins : ils changent un à un)
                var teinte = tirage < 0.5f * melange ? autre : mienne;
                for (int k = debut; k < brins.debuts[i + 1]; k++) couleurs[k] = brins.couleurs[k] * teinte;
            }
            mesh.SetColors(couleurs);
            var bloc = new MaterialPropertyBlock();
            bloc.SetColor("_Teinte", Color.white);
            rendu.SetPropertyBlock(bloc);
            return true;
        }

        void LateUpdate()
        {
            if (!posee)
            {
                float t = Time.time - debut;
                if (charge)
                {
                    ouCharge = transform.InverseTransformPoint(charge.position);
                    sensCharge = Quaternion.Inverse(transform.rotation) * charge.rotation;
                }
                chute.Calculer(t, ouCharge, sensCharge);
                posee = t >= ChutePaille.Duree;
                Montrer(posee);
                return;
            }
            float reste = Quantite / entiere;
            if (montree - reste < 0.01f) return;
            montree = reste;
            chute.Manger(reste);
            Montrer(true);
        }

        void Montrer(bool boite)
        {
            mesh.SetVertices(chute.points);
            mesh.SetNormals(chute.normales);
            if (boite) mesh.RecalculateBounds();
        }

        void OnDestroy()
        {
            if (mesh) Destroy(mesh);
        }
    }
}

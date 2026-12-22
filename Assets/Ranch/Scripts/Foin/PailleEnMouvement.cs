using UnityEngine;

namespace Ranch
{
    // Ce qu'on voit pendant qu'une fourchée se prend ou se verse (MouvementPaille). Créé par la fourche, réutilisé d'un geste à l'autre. Pour l'œil seulement :
    // le foin est déjà compté là où il va.
    [DefaultExecutionOrder(50)]   // après la fourche
    public class PailleEnMouvement : MonoBehaviour
    {
        FormePaille charge;
        MouvementPaille mouvement;
        PrisePaille sortie;
        Mesh mesh;
        MeshRenderer rendu;
        float debut;
        bool prise;

        static PailleEnMouvement Preparer(ref PailleEnMouvement p, FormePaille charge, Vector3 ou)
        {
            if (!p)
            {
                p = new GameObject("Paille en mouvement").AddComponent<PailleEnMouvement>();
                p.charge = charge;
                var b = charge.Brins;
                p.mouvement = new MouvementPaille(b);
                p.sortie = new PrisePaille(b);
                p.mesh = new Mesh { name = "Paille en mouvement", hideFlags = HideFlags.DontSave };
                p.mesh.MarkDynamic();
                p.mesh.SetVertices(b.points);
                p.mesh.SetNormals(b.normales);
                p.mesh.SetColors(b.couleurs);
                p.mesh.SetTriangles(b.triangles, 0);
                p.mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 6f);
                p.gameObject.AddComponent<MeshFilter>().sharedMesh = p.mesh;
                p.rendu = p.gameObject.AddComponent<MeshRenderer>();
                p.rendu.sharedMaterial = charge.Rendu.sharedMaterial;
            }
            var bloc = new MaterialPropertyBlock();
            charge.Rendu.GetPropertyBlock(bloc);   // (la teinte de ce foin)
            p.rendu.SetPropertyBlock(bloc);
            p.transform.SetPositionAndRotation(ou, Quaternion.identity);   // (les brins se calculent autour : précis même loin du centre de la carte)
            p.debut = Time.time;
            p.gameObject.SetActive(true);
            return p;
        }

        // De la botte aux dents, juste après SupportFoin.Prendre ; la charge de la fourche se montre quand tout y est.
        public static void Ramasser(ref PailleEnMouvement p, FormePaille charge, SupportFoin botte)
        {
            Preparer(ref p, charge, botte.Repere.position);
            p.transform.rotation = botte.Repere.rotation;
            p.prise = true;
            var t = charge.Rendu.transform;
            p.sortie.Lancer(botte.Partir(t.position), p.Ou(t), p.Sens(t), t.lossyScale.x);
            charge.Rendu.enabled = false;
            p.LateUpdate();
        }

        Vector3 Ou(Transform t) => transform.InverseTransformPoint(t.position);
        Quaternion Sens(Transform t) => Quaternion.Inverse(transform.rotation) * t.rotation;

        // Des dents au foin d'en dessous, dispersé autour de « ou » ; retournee : le sens de la charge une fois la fourche à l'envers.
        public static void Verser(ref PailleEnMouvement p, FormePaille charge, Vector3 ou, Quaternion retournee, System.Func<Vector3, (Vector3 point, float monte)> poser, float tasMonte)
        {
            Preparer(ref p, charge, ou);
            p.prise = false;
            p.mouvement.Verser(Vector3.zero, retournee, charge.Rendu.transform.lossyScale.x, l =>
            {
                var (point, monte) = poser(l + ou);
                return (point - ou, monte);
            }, tasMonte);
            p.LateUpdate();
        }

        public void Arreter()
        {
            if (prise && charge) charge.Rendu.enabled = true;
            prise = false;
            gameObject.SetActive(false);
        }

        void LateUpdate()
        {
            if (!charge) { Destroy(gameObject); return; }
            var t = charge.Rendu.transform;
            float s = Time.time - debut;
            bool reste;
            if (prise)
            {
                sortie.Calculer(s, Ou(t), Sens(t), t.lossyScale.x);
                reste = s < PrisePaille.Duree;
            }
            else reste = mouvement.Calculer(s, Ou(t), Sens(t), t.lossyScale.x);
            mesh.SetVertices(prise ? sortie.points : mouvement.points);
            mesh.SetNormals(prise ? sortie.normales : mouvement.normales);
            if (!reste) Arreter();
        }

        void OnDestroy()
        {
            if (mesh) Destroy(mesh);
        }
    }
}

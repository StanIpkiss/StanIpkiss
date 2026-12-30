using System.IO;
using UnityEngine;

namespace Ranch
{
    // DU FOIN EN VRAIE PAILLE (2026-12-22, Docs/Foin.md ; Benjamin : « on fait le foin sur la fourche et le râtelier ? ») : la même que la grosse botte (Blender,
    // foin_fin.py, exporter()). Le tas monte et descend selon ce qu'il y a dedans : le corps se tasse, les brins gardent leur épaisseur.
    public class FormePaille : MonoBehaviour
    {
        [Tooltip("Le modèle, exporté de Blender (Modeles/Foin/….bytes).")]
        [SerializeField] TextAsset modele;
        [Tooltip("De près, puis de loin (dans l'ordre du modèle).")]
        [SerializeField] MeshFilter[] niveaux = new MeshFilter[0];

        // Pour la montrer brin par brin (PailleEnMouvement).
        public Renderer Rendu => niveaux[0].GetComponent<Renderer>();
        public MouvementPaille.Brins Brins
        {
            get
            {
                if (formes == null) Lire();
                return brins;
            }
        }
        MouvementPaille.Brins brins;

        class Forme
        {
            public Mesh mesh;
            public Vector3[] pleine, points;
            public MouvementPaille.Brins brins;
            public TasFoin tas;
            public float[] bas;   // la hauteur du corps sous chaque point : c'est elle qui baisse
        }
        Forme[] formes;
        MaterialPropertyBlock bloc;
        float montree = -1f;
        Color teinteMontree;
        static readonly int IdTeinte = Shader.PropertyToID("_Teinte");

        // Le tas du râtelier : il se vide et se remplit par le dessus, le fond ne bouge jamais (TasFoin).
        public void MontrerTas(float part, Nourriture foin)
        {
            if (!modele) return;
            if (formes == null) Lire();
            if (Mathf.Abs(part - montree) > 0.002f)
            {
                montree = part;
                foreach (var f in formes)
                {
                    f.tas ??= new TasFoin(f.pleine, f.bas, f.brins);
                    f.tas.Calculer(part);
                    f.mesh.SetVertices(f.tas.points);
                    f.mesh.RecalculateBounds();
                }
            }
            Teindre(foin);
        }

        // part : de 0 (presque rien) à 1 (plein).
        public void Montrer(float part, Nourriture foin)
        {
            if (!modele) return;
            if (formes == null) Lire();
            part = Mathf.Clamp(part, 0.04f, 1f);
            if (Mathf.Abs(part - montree) > 0.004f || (part >= 1f && montree < 1f))
            {
                montree = part;
                foreach (var f in formes)
                {
                    for (int i = 0; i < f.points.Length; i++)
                    {
                        var p = f.pleine[i];
                        p.y += f.bas[i] * (part - 1f);
                        f.points[i] = p;
                    }
                    f.mesh.SetVertices(f.points);
                    f.mesh.RecalculateBounds();
                }
            }
            Teindre(foin);
        }

        void Teindre(Nourriture foin)
        {
            var teinte = Teinte(foin);
            if (bloc != null && teinte == teinteMontree) return;
            bloc ??= new MaterialPropertyBlock();
            teinteMontree = teinte;
            bloc.SetColor(IdTeinte, teinte);
            foreach (var n in niveaux) n.GetComponent<Renderer>().SetPropertyBlock(bloc);
        }

        // La qualité se voit : terne (faible), blond (moyen), plus vert (de qualité).
        public static Color Teinte(Nourriture foin) =>
            foin && foin.type == TypeNourriture.Luzerne ? new Color(0.36f, 0.72f, 0.5f)
            : foin && foin.type == TypeNourriture.Trefle ? new Color(0.72f, 1.2f, 0.75f)
            : !foin || foin.qualite == QualiteNourriture.Moyenne ? Color.white
            : foin.qualite == QualiteNourriture.Faible ? new Color(0.75f, 0.74f, 0.78f) : new Color(0.74f, 0.96f, 0.62f);

        // Là où les bêtes mangent : le tas, sans les brins qui dépassent.
        public Bounds Zone
        {
            get
            {
                var b = niveaux[0].GetComponent<Renderer>().bounds;
                b.Expand(-0.08f);
                return b;
            }
        }

        void Lire()
        {
            using var r = new BinaryReader(new MemoryStream(modele.bytes));
            formes = new Forme[Mathf.Min(r.ReadInt32(), niveaux.Length)];
            Vector3 V() => new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
            for (int k = 0; k < formes.Length; k++)
            {
                int n = r.ReadInt32(), t = r.ReadInt32() * 3;
                var f = formes[k] = new Forme { pleine = new Vector3[n], points = new Vector3[n], bas = new float[n] };
                var normales = new Vector3[n];
                var couleurs = new Color[n];
                var triangles = new int[t];
                for (int i = 0; i < n; i++)
                {
                    f.pleine[i] = V();
                    normales[i] = V();
                    couleurs[i] = new Color(r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), 1f);
                    f.bas[i] = r.ReadSingle();
                }
                for (int i = 0; i < t; i++) triangles[i] = r.ReadInt32();
                f.mesh = new Mesh { name = $"{modele.name} {k}", hideFlags = HideFlags.DontSave, indexFormat = n > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
                f.mesh.MarkDynamic();
                f.mesh.SetVertices(f.pleine);
                f.mesh.SetNormals(normales);
                f.mesh.SetColors(couleurs);
                f.mesh.SetTriangles(triangles, 0);
                niveaux[k].sharedMesh = f.mesh;
                f.brins = new MouvementPaille.Brins(f.pleine, normales, couleurs, triangles);
                if (k == 0) brins = f.brins;
            }
        }

        void OnDestroy()
        {
            if (formes != null) foreach (var f in formes) if (f?.mesh) Destroy(f.mesh);
        }
    }
}

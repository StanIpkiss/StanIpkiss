using UnityEngine;

namespace Ranch
{
    // Les couleurs choisies par le joueur pour un objet fait dans Blender (pièce de maison, porte, meuble, luminaire : voir Docs/Maisons.md).
    // Posé par l'importeur sur la racine de chaque prefab de Prefabs/Maisons et Prefabs/Mobilier.
    // Chaque face du modèle appartient à une zone (murs, encadrements, porte, tissu, meuble, métal) et prend une nuance de la palette de sa
    // zone (de la plus claire à la plus foncée) : on règle ici les nuances de chaque zone, le shader Ranch/Personnalisable les applique,
    // sans changer de maillage. Une petite image 8 x 8 par objet (rangée = zone, colonne = nuance), donnée à tous ses rendus par un
    // MaterialPropertyBlock. Les faces fixes (pierres, bardeaux, verre...) gardent leur couleur.
    // Le choix par le joueur (menu, prix, déblocage) n'est pas encore branché : à décider avec Benjamin.
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public class CouleursPersonnalisables : MonoBehaviour
    {
        public enum Zone { Fixe = 0, Murs = 1, Encadrements = 2, Porte = 3, Tissu = 4, Meuble = 5, Metal = 6 }

        // valeurs par défaut : celles de la maison faite dans Blender (bois délavé, porte brune, couverture verte, meubles miel)
        [Header("Nuances de chaque zone (de la plus claire à la plus foncée)")]
        [SerializeField] Color[] murs = Nuances(0.892f, 0.795f, 0.698f, 0.780f, 0.687f, 0.597f, 0.731f, 0.634f, 0.543f, 0.659f, 0.564f, 0.485f, 0.553f, 0.463f, 0.400f);
        [SerializeField] Color[] encadrements = Nuances(0.892f, 0.795f, 0.698f, 0.780f, 0.687f, 0.597f, 0.731f, 0.634f, 0.543f, 0.659f, 0.564f, 0.485f, 0.553f, 0.463f, 0.400f);
        [Tooltip("Cadre, planches")]
        [SerializeField] Color[] porte = Nuances(0.47f, 0.32f, 0.20f, 0.52f, 0.36f, 0.23f);
        [Tooltip("Fond, rayures, croisements")]
        [SerializeField] Color[] tissu = Nuances(0.33f, 0.42f, 0.27f, 0.66f, 0.62f, 0.43f, 0.74f, 0.70f, 0.50f);
        [SerializeField] Color[] meuble = Nuances(0.86f, 0.66f, 0.42f, 0.80f, 0.60f, 0.38f, 0.76f, 0.55f, 0.34f, 0.64f, 0.46f, 0.28f, 0.36f, 0.25f, 0.16f);
        [SerializeField] Color[] metal = Nuances(0.11f, 0.11f, 0.11f);

        const int Taille = 8;
        static readonly int IdPalette = Shader.PropertyToID("_Palette");
        Texture2D image;
        MaterialPropertyBlock bloc;

        static Color[] Nuances(params float[] rgb)
        {
            var c = new Color[rgb.Length / 3];
            for (int i = 0; i < c.Length; i++) c[i] = new Color(rgb[3 * i], rgb[3 * i + 1], rgb[3 * i + 2], 1f);
            return c;
        }

        /// <summary>Les nuances d'une zone (de la plus claire à la plus foncée) ; une seule couleur suffit pour une zone à une nuance.</summary>
        public void Choisir(Zone zone, params Color[] nuances)
        {
            switch (zone)
            {
                case Zone.Murs: murs = nuances; break;
                case Zone.Encadrements: encadrements = nuances; break;
                case Zone.Porte: porte = nuances; break;
                case Zone.Tissu: tissu = nuances; break;
                case Zone.Meuble: meuble = nuances; break;
                case Zone.Metal: metal = nuances; break;
            }
            Appliquer();
        }

        public Color[] Nuances(Zone zone) => zone switch
        {
            Zone.Murs => murs, Zone.Encadrements => encadrements, Zone.Porte => porte,
            Zone.Tissu => tissu, Zone.Meuble => meuble, Zone.Metal => metal, _ => null,
        };

        void OnEnable() => Appliquer();
        void OnValidate() => Appliquer();

        void OnDestroy()
        {
            if (image) { if (Application.isPlaying) Destroy(image); else DestroyImmediate(image); }
        }

        /// <summary>Refait l'image de la palette et la donne à tous les rendus de l'objet (à rappeler si on lui ajoute des enfants).</summary>
        public void Appliquer()
        {
            if (!image)
            {
                image = new Texture2D(Taille, Taille, TextureFormat.RGBA32, false, false)   // sRGB : les couleurs de l'inspecteur
                {
                    name = "Palette " + name, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp,
                    hideFlags = HideFlags.DontSave,
                };
            }
            var px = new Color[Taille * Taille];
            for (int i = 0; i < px.Length; i++) px[i] = Color.gray;
            for (int z = 1; z <= 6; z++)
            {
                var n = Nuances((Zone)z);
                if (n == null || n.Length == 0) continue;
                for (int k = 0; k < Taille; k++) px[z * Taille + k] = n[Mathf.Min(k, n.Length - 1)];   // au-delà : la dernière nuance
            }
            image.SetPixels(px);
            image.Apply(false);
            bloc ??= new MaterialPropertyBlock();
            foreach (var rendu in GetComponentsInChildren<Renderer>(true))
            {
                rendu.GetPropertyBlock(bloc);
                bloc.SetTexture(IdPalette, image);
                rendu.SetPropertyBlock(bloc);
            }
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // Le même pick-up, d'une autre couleur (2026-12-27, l'escorte bleue ; 2026-12-28, les voitures à choisir sur le PC) : une copie de sa palette (4 × 4 cases),
    // la case de la peinture changée. Tous les pick-up du jeu sont du même vert.
    public static class PeintureVoiture
    {
        static readonly Dictionary<(Material, Color), Material> repeints = new Dictionary<(Material, Color), Material>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Oublier() => repeints.Clear();

        public static void Peindre(Transform voiture, Color couleur)
        {
            foreach (var r in voiture.GetComponentsInChildren<MeshRenderer>(true))
            {
                var m = r.sharedMaterials;
                bool change = false;
                for (int i = 0; i < m.Length; i++)
                    if (m[i] && m[i].name.StartsWith("M_Ranch_Palette")) { m[i] = Repeint(m[i], couleur); change = true; }
                if (change) r.sharedMaterials = m;
            }
        }

        static Material Repeint(Material origine, Color couleur)
        {
            if (repeints.TryGetValue((origine, couleur), out var deja) && deja) return deja;
            var copie = new Material(origine) { name = "Peinture de voiture" };
            if (origine.mainTexture) copie.mainTexture = Palette(origine.mainTexture, couleur);
            return repeints[(origine, couleur)] = copie;
        }

        static Texture2D Palette(Texture source, Color couleur)
        {
            int l = source.width, h = source.height;
            // (la texture n'est pas lisible : recopiée par la carte graphique)
            var rt = RenderTexture.GetTemporary(l, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var avant = RenderTexture.active;
            Graphics.Blit(source, rt);
            RenderTexture.active = rt;
            var t = new Texture2D(l, h, TextureFormat.RGBA32, false) { name = "Palette de voiture", filterMode = source.filterMode, wrapMode = source.wrapMode };
            t.ReadPixels(new Rect(0f, 0f, l, h), 0, 0);
            RenderTexture.active = avant;
            RenderTexture.ReleaseTemporary(rt);
            // la peinture : deuxième colonne, troisième ligne en partant du bas
            for (int y = h / 2; y < h * 3 / 4; y++) for (int x = l / 4; x < l / 2; x++) t.SetPixel(x, y, couleur);
            t.Apply();
            return t;
        }
    }
}

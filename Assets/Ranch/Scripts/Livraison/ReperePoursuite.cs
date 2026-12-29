using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Ranch
{
    // OÙ SONT LES HILL QUI T'ONT VU (2026-12-27) : une flèche autour du centre de l'écran, vers eux. Blanche, elle apparaît pendant qu'ils te
    // reconnaissent ; rouge, ils te poursuivent (elle bat quand ils sont tout près) ; elle s'en va quand ils t'ont perdu. Aucun texte.
    // Elle montre un homme encore debout, pas un pick-up vide ; plus personne pour se battre, ou plus de conducteur : plus de flèche (2026-12-28, Benjamin).
    // Des Hill qui n'ont rien vu ne sont jamais signalés : c'est au joueur de les repérer.
    public class ReperePoursuite : MonoBehaviour
    {
        const float Rayon = 235f, Taille = 40f;
        static readonly Color Blanc = new Color(1f, 1f, 1f, 1f), Rouge = new Color(0.92f, 0.13f, 0.08f, 1f);

        static Sprite fleche;
        readonly List<Image> fleches = new List<Image>();
        readonly List<float> forces = new List<float>();
        IReadOnlyList<GuetHill> groupes;
        Transform vue;

        public static ReperePoursuite Creer(IReadOnlyList<GuetHill> groupes, Transform vue)
        {
            var r = EcranRemorque.CreerCanvas("Hill qui te cherchent (écran)", 33).gameObject.AddComponent<ReperePoursuite>();
            r.groupes = groupes;
            r.vue = vue;
            return r;
        }

        void LateUpdate()
        {
            if (!vue) return;
            while (fleches.Count < groupes.Count)
            {
                var image = FabriqueUI.Panneau(transform, "Flèche", Color.clear);
                image.sprite = Fleche();
                FabriqueUI.Placer(image.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(Taille, Taille));
                fleches.Add(image);
                forces.Add(0f);
            }
            for (int i = 0; i < fleches.Count; i++)
            {
                var g = i < groupes.Count ? groupes[i] : null;
                var lui = g ? LePlusPres(g) : null;
                bool chasse = lui && g.EnChasse;
                float voulue = !lui || InterfaceJeu.EstMasquee ? 0f : chasse ? 1f : g.EtapeEnCours == GuetHill.Etape.Guette || g.EtapeEnCours == GuetHill.Etape.Barre || g.EtapeEnCours == GuetHill.Etape.Tourne || g.EtapeEnCours == GuetHill.Etape.Rentre ? g.Soupcon * 0.85f : 0f;
                forces[i] = Mathf.MoveTowards(forces[i], voulue, Time.deltaTime * 3f);
                fleches[i].enabled = forces[i] > 0.01f;
                if (!lui) { forces[i] = 0f; fleches[i].enabled = false; }
                if (!fleches[i].enabled) continue;
                Vector3 vers = lui.position - vue.position;
                float angle = Vector3.SignedAngle(Vector3.ProjectOnPlane(vue.forward, Vector3.up), Vector3.ProjectOnPlane(vers, Vector3.up), Vector3.up);
                float bat = chasse && vers.magnitude < 25f ? 1f + 0.16f * Mathf.Sin(Time.time * 9f) : 1f;
                var r = fleches[i].rectTransform;
                r.anchoredPosition = Quaternion.Euler(0f, 0f, -angle) * Vector3.up * Rayon;
                r.localRotation = Quaternion.Euler(0f, 0f, -angle);
                r.localScale = Vector3.one * (bat * Mathf.Lerp(0.6f, 1f, forces[i]));
                var c = chasse ? Rouge : Blanc;
                c.a = forces[i] * 0.9f;
                fleches[i].color = c;
            }
        }

        // Celui du groupe qui peut encore se battre, le plus près de lui.
        Transform LePlusPres(GuetHill g)
        {
            Transform mieux = null;
            float loin = float.MaxValue;
            foreach (var h in g.Hommes)
            {
                if (!h || h.AuSol) continue;
                float d = (h.transform.position - vue.position).sqrMagnitude;
                if (d < loin) { loin = d; mieux = h.transform; }
            }
            return mieux;
        }

        // Un chevron vers le haut, bord doux.
        static Sprite Fleche()
        {
            if (fleche) return fleche;
            const int T = 64;
            var pixels = new Color32[T * T];
            for (int y = 0; y < T; y++)
                for (int x = 0; x < T; x++)
                {
                    float cote = Mathf.Abs(x + 0.5f - T / 2f), haut = 52f - cote * 1.15f;
                    float dedans = Mathf.Min(Mathf.Min(haut - y, y - (haut - 21f)), 29f - cote);
                    pixels[y * T + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(dedans / 1.5f));
                }
            var texture = new Texture2D(T, T, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            texture.SetPixels32(pixels);
            texture.Apply();
            return fleche = Sprite.Create(texture, new Rect(0f, 0f, T, T), new Vector2(0.5f, 0.5f));
        }
    }
}

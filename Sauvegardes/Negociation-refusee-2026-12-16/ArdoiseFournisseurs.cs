using TMPro;
using UnityEngine;

namespace Ranch
{
    // LE TABLEAU DES FOURNISSEURS sur la façade de la boucherie (2026-12-16, Benjamin : « il faut voir la différence » ;
    // Docs/NegociationBoucherie.md) : une vache peinte par bête de la semaine, NOIRE = les Hill, BRUNE = le joueur ; promise mais pas encore
    // livrée : pâle. Dessous, qui en livre combien et à quel prix.
    public class ArdoiseFournisseurs : MonoBehaviour
    {
        [SerializeField] TMP_Text ligneHill, ligneJoueur;
        [SerializeField] Color noir = new Color(0.1f, 0.09f, 0.09f), brun = new Color(0.62f, 0.33f, 0.13f);
        [Tooltip("La place des vaches (m) : largeur, hauteur ; 5 par rangée.")]
        [SerializeField] Vector2 place = new Vector2(3f, 1.1f);
        [Tooltip("Le milieu des vaches, en hauteur (m, local).")]
        [SerializeField] float hauteur = 0.4f;

        SpriteRenderer[] vaches;
        string vu;

        void Update()
        {
            var n = NegociationBoucherie.Instance;
            if (!n) return;
            string etat = $"{n.Besoin}/{n.Promis}/{n.Livrees}/{n.PrixConvenu}";
            if (etat == vu) return;
            vu = etat;
            if (vaches == null || vaches.Length != n.Besoin) Dessiner(n.Besoin);
            for (int i = 0; i < vaches.Length; i++)
            {
                bool hill = i < n.PartHill;
                var c = hill ? noir : brun;
                if (!hill && i - n.PartHill >= n.Livrees) c.a = 0.28f;
                vaches[i].color = c;
            }
            if (ligneHill) ligneHill.text = n.PartHill > 0 ? $"HILL  {n.PartHill}  ·  {n.PrixHill} $" : "HILL  0";
            if (ligneJoueur) ligneJoueur.text = n.Promis > 0 ? $"JOHN  {n.Promis}  ·  {n.PrixConvenu} $" : "JOHN  0";
        }

        void Dessiner(int nombre)
        {
            if (vaches != null) foreach (var v in vaches) if (v) Destroy(v.gameObject);
            vaches = new SpriteRenderer[nombre];
            var image = IconesBoucher.Decoupe();
            int rangees = Mathf.Max(1, Mathf.CeilToInt(nombre / 5f));
            for (int i = 0; i < nombre; i++)
            {
                var v = new GameObject($"Vache {i + 1}").AddComponent<SpriteRenderer>();
                v.transform.SetParent(transform, false);
                v.sprite = image;
                float lx = place.x / 5f, ly = place.y / rangees;
                v.transform.localPosition = new Vector3(((i % 5) - 2f) * lx, hauteur + ((rangees - 1) / 2f - i / 5) * ly, -0.06f);
                var b = image ? image.bounds.size : Vector3.one;
                v.transform.localScale = Vector3.one * Mathf.Min(lx * 0.88f / Mathf.Max(0.01f, b.x), ly * 0.88f / Mathf.Max(0.01f, b.y));
                vaches[i] = v;
            }
        }
    }
}

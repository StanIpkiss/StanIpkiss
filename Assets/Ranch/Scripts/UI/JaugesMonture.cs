using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Ranch
{
    // Les jauges du cheval monté, en bas à droite de l'écran (Benjamin, 2026-10-28) : pour chaque jauge (soif, faim, santé, propreté : Cheval.Jauges) son image
    // blanche dans un disque sombre, entourée d'un anneau blanc qui se remplit selon le pourcentage ; orange sous le seuil, rouge au plus bas. Aucun texte. Créées
    // toutes seules sur l'interface du jeu à la première monte (InterfaceJeu.AfficherMonture).
    public class JaugesMonture : MonoBehaviour
    {
        // Diamètre d'une jauge, distance entre deux centres, marge depuis le bord droit, hauteur depuis le bas (au-dessus de la ligne des commandes du cheval, qui
        // s'étend presque jusqu'au coin), taille de l'image, épaisseur de l'anneau (part du rayon).
        const float Diametre = 58f, Ecart = 70f, Marge = 24f, Hauteur = 76f, TailleImage = 26f, PartDuTrou = 0.86f;

        static readonly Color Disque = new Color(0f, 0f, 0f, 0.55f);
        static readonly Color Piste = new Color(1f, 1f, 1f, 0.18f);

        RectTransform racine;
        Cheval cheval;
        readonly List<(Jauge jauge, Image anneau)> jauges = new List<(Jauge, Image)>();
        readonly List<GameObject> objets = new List<GameObject>();

        public static JaugesMonture Creer(Transform canvas)
        {
            var racine = FabriqueUI.Rect("JaugesMonture", canvas);
            FabriqueUI.Placer(racine, new Vector2(1f, 0f), new Vector2(-Marge, Hauteur), new Vector2(Ecart * 4f, Diametre));
            var jaugesMonture = racine.gameObject.AddComponent<JaugesMonture>();
            jaugesMonture.racine = racine;
            racine.gameObject.SetActive(false);
            return jaugesMonture;
        }

        // Le cheval monté (null : rien). Appelé à chaque image.
        public void Afficher(Cheval pour)
        {
            if (pour != cheval)
            {
                cheval = pour;
                if (pour) Construire(pour.Jauges());
            }
            racine.gameObject.SetActive(pour);
            if (!pour) return;
            foreach (var (jauge, anneau) in jauges)
            {
                float valeur = Mathf.Clamp(jauge.valeur != null ? jauge.valeur() : 0f, 0f, 100f);
                anneau.fillAmount = valeur / 100f;
                anneau.color = valeur <= 20f ? CouleursTexte.Vers(CouleursTexte.Danger) : valeur <= jauge.seuil ? CouleursTexte.Vers(CouleursTexte.Attention) : Color.white;
            }
        }

        void Construire(List<Jauge> liste)
        {
            foreach (var o in objets) Destroy(o);
            objets.Clear();
            jauges.Clear();
            int n = liste.Count;
            racine.sizeDelta = new Vector2(Ecart * n, Diametre);
            for (int i = 0; i < n; i++)
            {
                var jauge = liste[i];
                var centre = new Vector2((i - (n - 1) / 2f) * Ecart, 0f);

                var disque = FabriqueUI.Panneau(racine, "Disque " + jauge.nom, Disque);
                disque.sprite = IconesDessinees.Cercle();
                FabriqueUI.Placer(disque.rectTransform, new Vector2(0.5f, 0.5f), centre, new Vector2(Diametre, Diametre));

                var piste = FabriqueUI.Panneau(racine, "Piste " + jauge.nom, Piste);
                piste.sprite = IconesDessinees.Anneau(PartDuTrou);
                FabriqueUI.Placer(piste.rectTransform, new Vector2(0.5f, 0.5f), centre, new Vector2(Diametre, Diametre));

                var anneau = FabriqueUI.Panneau(racine, "Anneau " + jauge.nom, Color.white);
                anneau.sprite = IconesDessinees.Anneau(PartDuTrou);
                anneau.type = Image.Type.Filled;
                anneau.fillMethod = Image.FillMethod.Radial360;
                anneau.fillOrigin = (int)Image.Origin360.Top;
                anneau.fillClockwise = true;
                FabriqueUI.Placer(anneau.rectTransform, new Vector2(0.5f, 0.5f), centre, new Vector2(Diametre, Diametre));

                var image = FabriqueUI.Panneau(racine, "Image " + jauge.nom, Color.white);
                image.sprite = jauge.icone;
                image.preserveAspect = true;
                image.enabled = jauge.icone;
                FabriqueUI.Placer(image.rectTransform, new Vector2(0.5f, 0.5f), centre, new Vector2(TailleImage, TailleImage));

                objets.Add(disque.gameObject);
                objets.Add(piste.gameObject);
                objets.Add(anneau.gameObject);
                objets.Add(image.gameObject);
                jauges.Add((jauge, anneau));
            }
        }
    }
}

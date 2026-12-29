using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Ranch
{
    // LE MESSAGE DE FIN (2026-12-27, Benjamin : « après, on a un message qui nous dit on a perdu tant de bêtes »), quand il a perdu : un titre, une phrase,
    // une image par bête (barrée si les Hill l'ont prise), un bouton. Et le voile noir entre deux moments.
    public class BilanLivraison : MonoBehaviour
    {
        public struct Bete { public Texture image; public bool volee; }

        const float Largeur = 560f, Cote = 78f, Ecart = 10f;
        Image voile;
        RectTransform carte;
        CanvasGroup groupe;
        System.Action suite;
        float noirVoulu, vitesseNoir = 2f;

        public bool Ouvert => carte;

        public static BilanLivraison Creer()
        {
            var canvas = EcranRemorque.CreerCanvas("Livraison : message et voile (écran)", 60);
            FabriqueUI.AssurerClics(canvas);
            var b = canvas.gameObject.AddComponent<BilanLivraison>();
            b.voile = FabriqueUI.Panneau(canvas.transform, "Voile", Color.black);
            FabriqueUI.Etirer(b.voile.rectTransform, 0f);
            b.noirVoulu = 1f;
            return b;
        }

        public void Noir(bool oui, float duree = 0.5f)
        {
            noirVoulu = oui ? 1f : 0f;
            vitesseNoir = 1f / Mathf.Max(0.01f, duree);
        }
        public bool ToutNoir => voile.color.a > 0.99f;

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            var c = voile.color;
            c.a = Mathf.MoveTowards(c.a, noirVoulu, dt * vitesseNoir);
            voile.color = c;
            voile.enabled = c.a > 0f;
            if (!carte) return;
            groupe.alpha = Mathf.MoveTowards(groupe.alpha, 1f, dt * 4f);
            carte.localScale = Vector3.one * Mathf.Lerp(0.94f, 1f, Mathf.SmoothStep(0f, 1f, groupe.alpha));
            // (quelqu'un d'autre a repris le curseur : le bouton doit rester cliquable)
            if (Cursor.lockState != CursorLockMode.None) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
        }

        public void Montrer(string titre, string phrase, List<Bete> betes, string bouton, System.Action apres, string dessous = "")
        {
            Fermer();
            suite = apres;
            int colonnes = Mathf.Min(6, Mathf.Max(1, betes.Count)), rangs = Mathf.CeilToInt(betes.Count / (float)colonnes);
            float ligne = dessous.Length > 0 ? 34f : 0f, hauteur = 218f + ligne + rangs * (Cote + 22f);
            carte = FabriqueUI.Rect("Carte", transform);
            FabriqueUI.Placer(carte, new Vector2(0.5f, 0.5f), new Vector2(0f, 40f), new Vector2(Largeur, hauteur));
            groupe = carte.gameObject.AddComponent<CanvasGroup>();
            groupe.alpha = 0f;
            StyleRanch.Ombre(carte, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(Largeur, hauteur));
            var fond = FabriqueUI.Panneau(carte, "Fond", Color.white);
            FabriqueUI.Etirer(fond.rectTransform, 0f);
            StyleRanch.PoserRelief(fond, Largeur, hauteur, 18f, StyleRanch.CremeClair, StyleRanch.Creme, StyleRanch.Brun);

            float y = hauteur / 2f;
            FabriqueUI.TexteCentre(carte, "Titre", Langue.T(titre), 30, new Color(0.68f, 0.16f, 0.1f), StyleRanch.Titre, new Vector2(0f, y - 44f), new Vector2(Largeur - 40f, 44f));
            FabriqueUI.TexteCentre(carte, "Phrase", phrase, 21, StyleRanch.Encre, StyleRanch.Moyenne, new Vector2(0f, y - 88f), new Vector2(Largeur - 60f, 34f));
            if (ligne > 0f) FabriqueUI.TexteCentre(carte, "Suite", dessous, 19, new Color(0.68f, 0.16f, 0.1f), StyleRanch.Grasse, new Vector2(0f, y - 120f), new Vector2(Largeur - 40f, 32f));

            for (int i = 0; i < betes.Count; i++)
            {
                int rang = i / colonnes, dansLeRang = Mathf.Min(colonnes, betes.Count - rang * colonnes);
                var place = new Vector2((i % colonnes - (dansLeRang - 1) / 2f) * (Cote + Ecart), y - 122f - ligne - Cote / 2f - rang * (Cote + 22f));
                Dessiner(betes[i], place);
            }

            var image = FabriqueUI.Panneau(carte, "Bouton", Color.white);
            FabriqueUI.Placer(image.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 24f), new Vector2(300f, 48f));
            StyleRanch.PoserRelief(image, 300f, 48f, 12f, new Color(0.6f, 0.4f, 0.25f), StyleRanch.Brun, StyleRanch.BrunFonce);
            image.raycastTarget = true;
            var clic = image.gameObject.AddComponent<Button>();
            clic.targetGraphic = image;
            clic.onClick.AddListener(() => { var a = suite; Fermer(); a?.Invoke(); });
            FabriqueUI.TexteCentre(image.rectTransform, "Libellé", Langue.T(bouton), 19, StyleRanch.CremeClair, StyleRanch.Grasse, Vector2.zero, new Vector2(290f, 40f));
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        void Dessiner(Bete b, Vector2 place)
        {
            var centre = new Vector2(0.5f, 0.5f);
            var fond = StyleRanch.Arrondi(carte, "Bête", b.volee ? new Color(0.68f, 0.16f, 0.1f, 0.18f) : new Color(0.26f, 0.17f, 0.12f, 0.1f), 3f);
            FabriqueUI.Placer(fond.rectTransform, centre, place, new Vector2(Cote, Cote));
            var image = new GameObject("Image", typeof(RectTransform)).AddComponent<RawImage>();
            image.transform.SetParent(fond.transform, false);
            FabriqueUI.Etirer(image.rectTransform, 7f);
            image.texture = b.image;
            image.raycastTarget = false;
            if (!b.volee) return;
            image.color = new Color(0.35f, 0.25f, 0.2f, 0.4f);
            foreach (float angle in new[] { 45f, -45f })
            {
                var trait = StyleRanch.Arrondi(fond.transform, "Prise", new Color(0.78f, 0.14f, 0.08f, 0.95f), 8f);
                FabriqueUI.Placer(trait.rectTransform, centre, Vector2.zero, new Vector2(Cote * 0.95f, 8f));
                trait.rectTransform.localRotation = Quaternion.Euler(0f, 0f, angle);
            }
        }

        public void Fermer()
        {
            if (!carte) return;
            Destroy(carte.gameObject);
            carte = null;
            suite = null;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }
}

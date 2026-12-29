using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ranch
{
    // Sur la vue iso du PC (Gérer, Poser, Réorganiser), qui s'occupe de quoi (2026-11-23, Benjamin : « quand un personnage s'occupe d'une
    // mangeoire, abreuvoir ou autre, mets-le en feedback », dans le PC) : au-dessus de chaque chose qu'un salarié remplit (abreuvoir,
    // râtelier, mangeoire, les œufs d'un poulailler), le VISAGE de ce salarié (sa photo, sinon son initiale) ; plusieurs salariés : côte à
    // côte. Celui qui est EN TRAIN de la remplir (Employe.EnTrainDe) : un anneau vert qui bat doucement autour de son visage.
    // Dessiné dans l'interface, sous les panneaux, coupé au bord de la vue. Créé par EcranPC.
    public class VisagesPC : MonoBehaviour
    {
        const float Taille = 34f, Ecart = 6f;

        PosteDeGestion poste;
        RectTransform calque;
        readonly Dictionary<Component, Bounds> boites = new Dictionary<Component, Bounds>();

        class Visage
        {
            public RectTransform rect;
            public Image anneau, fond, photo;
            public TMP_Text initiale;
        }
        readonly List<Visage> visages = new List<Visage>();

        public static VisagesPC Creer(RectTransform contenu, PosteDeGestion poste)
        {
            var rect = FabriqueUI.Rect("Visages", contenu);
            FabriqueUI.Etirer(rect);
            rect.gameObject.AddComponent<RectMask2D>();
            var v = rect.gameObject.AddComponent<VisagesPC>();
            v.poste = poste;
            v.calque = rect;
            return v;
        }

        // Chaque image pendant la vue iso (« visible » faux : tout est caché).
        public void Rafraichir(bool visible)
        {
            int n = 0;
            var camera = poste.CameraVue;
            if (visible && camera)
            {
                // chaque chose remplie, et les salariés qui s'en occupent
                var parChose = new Dictionary<Component, List<Employe>>();
                foreach (var e in Employe.Tous)
                {
                    if (!e || !e.Recrute) continue;
                    // (l'essai du ranch dans la forêt) le morceau qu'il coupe, le chantier qu'il monte
                    if (e.Travail)
                    {
                        if (!parChose.TryGetValue(e.Travail, out var bande)) parChose[e.Travail] = bande = new List<Employe>();
                        bande.Add(e);
                    }
                    foreach (var t in e.Taches)
                    {
                        if (!t.Lieu) continue;
                        if (!parChose.TryGetValue(t.Lieu, out var liste)) parChose[t.Lieu] = liste = new List<Employe>();
                        if (!liste.Contains(e)) liste.Add(e);
                    }
                }
                float battement = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 4f);
                foreach (var (chose, salaries) in parChose)
                {
                    if (!chose || !chose.gameObject.activeInHierarchy || !Point(camera, Haut(chose), out var p)) continue;
                    float largeur = salaries.Count * Taille + (salaries.Count - 1) * Ecart;
                    for (int i = 0; i < salaries.Count; i++)
                    {
                        var e = salaries[i];
                        var v = VisageUI(n++);
                        v.rect.anchoredPosition = p + new Vector2(-largeur / 2f + Taille / 2f + i * (Taille + Ecart), Taille * 0.9f);
                        Remplir(v, e, e.EnTrainDe == chose, battement);
                    }
                }
            }
            for (int i = n; i < visages.Count; i++) KitPC.Montrer(visages[i].rect, false);
        }

        void Remplir(Visage v, Employe e, bool auTravail, float battement)
        {
            v.photo.sprite = e.Visage;
            v.photo.enabled = e.Visage;
            var initiale = e.Visage ? "" : e.Nom.Substring(0, 1);
            if (v.initiale.text != initiale) v.initiale.text = initiale;
            float teinte = Mathf.Abs(e.Nom.GetHashCode() % 1000) / 1000f;
            v.fond.color = Color.HSVToRGB(Mathf.Lerp(0.02f, 0.3f, teinte), 0.45f, 0.5f);
            // l'anneau : blanc au repos ; vert qui bat quand il est en train de remplir
            v.anneau.color = auTravail ? Color.Lerp(KitPC.Vert, new Color(0.55f, 0.85f, 0.4f), battement) : new Color(1f, 1f, 1f, 0.9f);
            float echelle = auTravail ? 1f + 0.08f * battement : 1f;
            v.rect.localScale = new Vector3(echelle, echelle, 1f);
        }

        Visage VisageUI(int i)
        {
            while (visages.Count <= i)
            {
                var v = new Visage();
                v.anneau = FabriqueUI.Panneau(calque, "Visage", Color.white);
                v.anneau.sprite = IconesDessinees.Cercle();
                v.rect = v.anneau.rectTransform;
                v.rect.anchorMin = v.rect.anchorMax = new Vector2(0.5f, 0.5f);
                v.rect.sizeDelta = new Vector2(Taille, Taille);
                v.fond = FabriqueUI.Panneau(v.rect, "Fond", KitPC.Brun);
                v.fond.sprite = IconesDessinees.Cercle();
                FabriqueUI.Etirer(v.fond.rectTransform, 3f);
                v.photo = FabriqueUI.Panneau(v.rect, "Photo", Color.white);
                v.photo.preserveAspect = true;
                FabriqueUI.Etirer(v.photo.rectTransform, 4f);
                v.initiale = KitPC.Texte(v.rect, "Initiale", "", 16f, Color.white, StyleRanch.Titre, TextAlignmentOptions.Center);
                FabriqueUI.Etirer(v.initiale.rectTransform);
                visages.Add(v);
            }
            KitPC.Montrer(visages[i].rect, true);
            return visages[i];
        }

        // Le haut de la chose (un enclos : un peu au-dessus de son milieu).
        Vector3 Haut(Component c)
        {
            if (c is TravailRanch travail) return travail.PointVisages;
            if (TacheEmploye.EstZone(c)) return c.transform.position + Vector3.up * 2f;
            if (!boites.TryGetValue(c, out var b)) boites[c] = b = Abreuvoir.BoiteDesMeshes(c.transform);
            return c.transform.TransformPoint(b.center.x, b.max.y, b.center.z);
        }

        bool Point(Camera camera, Vector3 monde, out Vector2 point)
        {
            point = default;
            // (la caméra de la vue dessine dans une image posée dans l'écran du moniteur : son point, décalé, est un point de l'écran du jeu)
            Vector3 ecran = camera.WorldToScreenPoint(monde) + (Vector3)poste.DecalageVue;
            if (ecran.z <= 0.1f) return false;
            return RectTransformUtility.ScreenPointToLocalPointInRectangle(calque, ecran, null, out point);
        }
    }
}

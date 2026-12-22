using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ranch
{
    // LES TÂCHES du téléphone, par catégorie (2026-12-22, Benjamin : « catégoriser les systèmes de tâches pour que ça soit plus agréable à voir d'un coup
    // d'œil » ; maquette « Téléphone 1 » choisie : « je suis plus fan du téléphone 1 »).
    //  - Page Tâches : une grosse icône par catégorie (Objectifs.Categorie), son nom, son nombre ; toujours à la même place, pâle sans tâche ; sa
    //    CLOCHE dans le coin, pour la couper sans l'ouvrir.
    //  - Un clic : la page de la catégorie. En haut à droite, sa CLOCHE (« par catégorie, désactiver toutes les tâches avec un bouton ») : barrée, plus rien
    //    à l'écran ni sur la boussole, les nouvelles non plus. Dessous ses tâches : la phrase, le jour en doré, les exigences, et la cloche de chacune
    //    (2026-11-18, « gérer ses tâches comme bon lui semble »).
    // Refaites seulement quand quelque chose change.
    public partial class EcranTelephone
    {
        string signatureTaches;
        readonly StringBuilder motsTaches = new StringBuilder();
        Objectifs.Categorie categorieVue;
        Button clocheCategorie;
        static readonly Color JourTache = new Color(1f, 0.83f, 0.35f, 1f), FondTuile = new Color(0.19f, 0.205f, 0.23f, 1f);

        void MettreAJourTaches()
        {
            Objectifs.Taches(taches);
            motsTaches.Clear();
            for (int c = 0; c < Objectifs.NomsCategories.Length; c++) motsTaches.Append(Objectifs.CategorieSuivie((Objectifs.Categorie)c) ? '1' : '0');
            foreach (var t in taches) motsTaches.Append('|').Append(t.cle).Append(t.suivie ? '1' : '0').Append(t.texte).Append(t.detail).Append(t.quand);
            string signature = motsTaches.ToString();
            if (signature == signatureTaches) return;
            signatureTaches = signature;
            if (page == Page.Categorie) RemplirCategorie();
            else RemplirTuiles();
        }

        static RectTransform Vider(RectTransform contenu)
        {
            for (int i = contenu.childCount - 1; i >= 0; i--) Destroy(contenu.GetChild(i).gameObject);
            return contenu;
        }

        // ───── Les icônes ─────

        void RemplirTuiles()
        {
            const float Haute = 118f, Ecart = 12f;
            var contenu = Vider(ContenuDefilant(pages[Page.Taches]));
            float large = (contenu.rect.width - Ecart) / 2f;
            int combienDeTuiles = Objectifs.NomsCategories.Length;
            for (int c = 0; c < combienDeTuiles; c++)
            {
                var categorie = (Objectifs.Categorie)c;
                int combien = 0;
                foreach (var t in taches) if (t.categorie == categorie) combien++;
                var tuile = Bouton(contenu, Objectifs.NomsCategories[c], FondTuile, 0f, 0f);
                Colonne((Image)tuile.targetGraphic, c % 2 * (large + Ecart), -(c / 2) * (Haute + Ecart), large, Haute, 18f);
                tuile.onClick.AddListener(() => { categorieVue = categorie; Aller(Page.Categorie); });
                var icone = Objectifs.Icone(tuile.transform, categorie, 48f);
                icone.rectTransform.anchoredPosition = new Vector2(0f, 12f);
                if (combien == 0) icone.color = new Color(1f, 1f, 1f, 0.3f);
                var nom = FabriqueUI.Texte(tuile.transform, "Nom", Langue.T(Objectifs.NomsCategories[c]), 16, TextAnchor.LowerCenter, combien > 0 ? Blanc : Gris);
                nom.font = StyleRanch.Grasse;
                nom.textWrappingMode = TextWrappingModes.NoWrap;
                Remplit(nom.rectTransform, 4f, 4f);
                nom.rectTransform.offsetMin = new Vector2(4f, 14f);
                if (combien > 0)
                {
                    var nombre = FabriqueUI.Texte(tuile.transform, "Nombre", combien.ToString(), 19, TextAnchor.UpperRight, Objectifs.CouleurDe(categorie));
                    nombre.font = StyleRanch.Grasse;
                    Remplit(nombre.rectTransform, 0f, 12f);
                    nombre.rectTransform.offsetMax = new Vector2(-12f, -8f);
                }
                // sa cloche, sans ouvrir la catégorie (« que le bouton des notifications soit accessible sur les icônes ») ; à côté de la tuile, pas dedans :
                // le survol et le clic de l'une ne touchent pas l'autre
                bool suivie = Objectifs.CategorieSuivie(categorie);
                var cloche = Bouton(contenu, "Cloche", Color.clear, 0f, 0f);
                var r = (RectTransform)cloche.transform;
                r.anchorMin = r.anchorMax = r.pivot = new Vector2(0f, 1f);
                r.anchoredPosition = new Vector2(c % 2 * (large + Ecart) + 2f, -(c / 2) * (Haute + Ecart) - 2f);
                r.sizeDelta = new Vector2(42f, 42f);
                cloche.onClick.AddListener(() => Objectifs.SuivreCategorie(categorie, !suivie));
                Cloche(cloche.transform, suivie, 24f);
            }
            contenu.sizeDelta = new Vector2(contenu.sizeDelta.x, (combienDeTuiles + 1) / 2 * (Haute + Ecart) - Ecart);
        }

        // Blanche et pleine : allumée ; grise et barrée : coupée.
        static RectTransform Cloche(Transform parent, bool allumee, float cote) => Objectifs.Icone(parent, allumee ? "cloche" : "cloche-coupee", Color.white, cote).rectTransform;

        // ───── Une catégorie ─────

        void MontrerClocheCategorie(bool oui)
        {
            if (!clocheCategorie)
            {
                if (!oui) return;
                clocheCategorie = Bouton(barre, "Cloche", Color.clear, 0f, 0f);
                FabriqueUI.Placer((RectTransform)clocheCategorie.transform, new Vector2(1f, 0.5f), new Vector2(-14f, 0f), new Vector2(44f, 44f));
                clocheCategorie.onClick.AddListener(() => Objectifs.SuivreCategorie(categorieVue, !Objectifs.CategorieSuivie(categorieVue)));
            }
            clocheCategorie.gameObject.SetActive(oui);
        }

        void RemplirCategorie()
        {
            // (l'image de la cloche seulement : le voile du survol reste)
            var ancienne = clocheCategorie.GetComponentInChildren<RawImage>();
            if (ancienne) Destroy(ancienne.gameObject);
            Cloche(clocheCategorie.transform, Objectifs.CategorieSuivie(categorieVue), 28f);

            var contenu = Vider(ContenuDefilant(pages[Page.Categorie]));
            var icone = Objectifs.Icone(contenu, categorieVue, 64f);
            FabriqueUI.Placer(icone.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -10f), new Vector2(64f, 64f));
            float y = 94f;
            foreach (var t in taches) if (t.categorie == categorieVue) LigneTache(contenu, t, ref y);
            contenu.sizeDelta = new Vector2(contenu.sizeDelta.x, y);
        }

        void LigneTache(RectTransform contenu, Objectifs.Tache tache, ref float y)
        {
            const float Droite = 44f;
            float large = contenu.rect.width;
            string cle = tache.cle;
            bool suivie = tache.suivie;
            var clic = Bouton(contenu, "Tâche", Color.clear, 0f, 0f);
            clic.onClick.AddListener(() => Objectifs.SuivreTache(cle, !suivie));
            var texte = FabriqueUI.Texte(clic.transform, "Texte", "", 18, TextAnchor.UpperLeft, suivie ? Blanc : Gris);
            texte.font = StyleRanch.Moyenne;
            texte.textWrappingMode = TextWrappingModes.Normal;
            texte.text = tache.texte
                + (string.IsNullOrEmpty(tache.quand) ? "" : $"\n<color=#{ColorUtility.ToHtmlStringRGBA(suivie ? JourTache : Gris)}><b>{tache.quand}</b></color>")
                + (string.IsNullOrEmpty(tache.detail) ? "" : $"\n<size=16>{tache.detail}</size>");
            float haute = Mathf.Max(44f, texte.GetPreferredValues(texte.text, large - Droite - 8f, 0f).y + 14f);
            Remplit(texte.rectTransform, 8f, Droite);
            texte.rectTransform.offsetMax = new Vector2(-Droite, -7f);
            var r = (RectTransform)clic.transform;
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0f, 1f);
            r.anchoredPosition = new Vector2(0f, -y);
            r.sizeDelta = new Vector2(large, haute);
            FabriqueUI.Placer(Cloche(clic.transform, suivie, 22f), new Vector2(1f, 1f), new Vector2(-11f, -9f), new Vector2(22f, 22f));
            y += haute + 6f;
        }
    }
}

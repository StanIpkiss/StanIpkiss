using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ranch
{
    // La barre du STATUT SOCIAL (2026-11-10 ; un statut PAR CLAN depuis le 2026-11-12, toujours UNE seule barre : choix de Benjamin).
    // En haut, sous la boussole : le nom du clan dans sa couleur au-dessus ; « Détesté » à gauche, « Respecté » à droite, « Inconnu » au
    // milieu (un trait) ; le rail se remplit du milieu jusqu'au curseur, dans la couleur du clan. Le curseur glisse de l'ancienne valeur
    // à la nouvelle, l'écart (+5 en vert, -3 en rouge) au-dessus de lui ; puis tout s'efface (ReglagesRanch.dureeBarreStatut).
    //  - Montrer(clan, avant, après) : un statut a changé. Un autre changement du MÊME clan pendant qu'elle est là : le curseur repart
    //    d'où il est, l'écart se cumule. Un AUTRE clan : il attend son tour (le gain d'abord, puis la perte : le joueur voit les deux).
    //  - Rappeler(clan, valeur) : en entrant dans un territoire, sans écart (rien si la barre est déjà là).
    // Temps réel (marche aussi dans un menu en pause). Créée toute seule (un canvas par-dessus le jeu) ; cachée avec l'interface ([F1]).
    public class BarreStatutSocial : MonoBehaviour
    {
        const float Largeur = 520f, HauteurRail = 10f, TempsGlisse = 0.9f, TempsApparition = 0.25f, TempsFondu = 0.5f;
        static readonly Color Vert = new Color(0.45f, 0.95f, 0.45f, 1f), Rouge = new Color(1f, 0.38f, 0.32f, 1f);

        static BarreStatutSocial instance;
        CanvasGroup groupe;
        RectTransform remplissage, curseur;
        Image rempliImage;
        TextMeshProUGUI ecartTexte, titre;
        float depart, arrivee, affichee, debutGlisse, apparue = -10f, fin = -10f, ecartCumule;
        Clan clanAffiche = Clan.Aucun;
        readonly List<(Clan clan, float avant, float apres)> attente = new List<(Clan, float, float)>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Oublier() => instance = null;

        public static void Montrer(Clan clan, float avant, float apres)
        {
            var b = Instance;
            bool visible = Time.unscaledTime < b.fin;
            if (visible && clan != b.clanAffiche)
            {
                // un autre clan : il attend son tour (deux changements du même clan en attente se cumulent)
                int i = b.attente.FindIndex(a => a.clan == clan);
                if (i >= 0) b.attente[i] = (clan, b.attente[i].avant, apres);
                else b.attente.Add((clan, avant, apres));
                return;
            }
            b.Commencer(clan, avant, apres, true);
            b.forcee = false;
        }

        // « pendantUnDialogue » : la conversation elle-même la demande (la négociation d'une embauche) ; elle reste visible alors que
        // l'interface du joueur est cachée pendant la conversation (2026-11-23 : « je n'ai pas le statut social ? »).
        public static void Rappeler(Clan clan, float valeur, bool pendantUnDialogue = false)
        {
            var b = Instance;
            if (Time.unscaledTime < b.fin && !pendantUnDialogue) return;
            b.Commencer(clan, valeur, valeur, false);
            b.forcee = pendantUnDialogue;
        }

        // Montrée par un dialogue : visible même quand l'interface du joueur est cachée par la conversation (pas avec [F1]).
        bool forcee;

        void Commencer(Clan clan, float avant, float apres, bool avecEcart)
        {
            float t = Time.unscaledTime;
            bool visible = t < fin && clan == clanAffiche;
            depart = visible ? affichee : avant;
            ecartCumule = visible ? ecartCumule + (apres - avant) : apres - avant;
            arrivee = apres;
            debutGlisse = t + (visible ? 0f : TempsApparition);
            if (!visible) apparue = t;
            float duree = ReglagesRanch.Charges ? ReglagesRanch.Charges.dureeBarreStatut : 3.5f;
            fin = t + Mathf.Max(duree, TempsApparition + TempsGlisse + 0.5f);

            clanAffiche = clan;
            var couleur = Clans.Couleur(clan);
            titre.text = Clans.Nom(clan);
            titre.color = couleur;
            rempliImage.color = couleur;
            bool montrerEcart = avecEcart && !Mathf.Approximately(ecartCumule, 0f);
            ecartTexte.text = montrerEcart
                ? (ecartCumule > 0f ? "+" : "") + ecartCumule.ToString(Mathf.Approximately(ecartCumule, Mathf.Round(ecartCumule)) ? "0" : "0.0")
                : "";
            ecartTexte.color = ecartCumule >= 0f ? Vert : Rouge;
        }

        static BarreStatutSocial Instance
        {
            get
            {
                if (instance) return instance;
                var o = new GameObject("Statut social", typeof(Canvas), typeof(CanvasScaler));
                var canvas = o.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 44;
                var scaler = o.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                scaler.matchWidthOrHeight = 0.5f;
                instance = o.AddComponent<BarreStatutSocial>();
                instance.Construire(o.transform);
                return instance;
            }
        }

        void Construire(Transform racine)
        {
            var bloc = FabriqueUI.Rect("Barre", racine);
            FabriqueUI.Placer(bloc, new Vector2(0.5f, 1f), new Vector2(0f, -130f), new Vector2(Largeur, 70f));
            groupe = bloc.gameObject.AddComponent<CanvasGroup>();
            groupe.alpha = 0f;
            groupe.blocksRaycasts = false;

            // le nom du clan, dans sa couleur, au-dessus du milieu
            titre = FabriqueUI.Texte(bloc, "Clan", "", 22, TextAnchor.MiddleCenter, StyleRanch.Creme);
            titre.font = StyleRanch.Titre;
            FabriqueUI.Placer(titre.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 40f), new Vector2(Largeur, 30f));
            titre.textWrappingMode = TextWrappingModes.NoWrap;
            FabriqueUI.Contourer(titre, new Color(0f, 0f, 0f, 0.85f));

            // le rail : fond sombre, rempli du milieu jusqu'au curseur
            var rail = FabriqueUI.Panneau(bloc, "Rail", new Color(0f, 0f, 0f, 0.6f));
            FabriqueUI.Placer(rail.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -6f), new Vector2(Largeur, HauteurRail));
            var bord = rail.gameObject.AddComponent<Outline>();
            bord.effectColor = new Color(0f, 0f, 0f, 0.5f);
            rempliImage = FabriqueUI.Panneau(rail.transform, "Rempli", StyleRanch.Or);
            remplissage = rempliImage.rectTransform;
            remplissage.anchorMin = new Vector2(0f, 0f);
            remplissage.anchorMax = new Vector2(0f, 1f);
            remplissage.pivot = new Vector2(0f, 0.5f);
            remplissage.anchoredPosition = Vector2.zero;

            // « Inconnu » : un trait clair au milieu du rail
            var milieu = FabriqueUI.Panneau(rail.transform, "Milieu", StyleRanch.Creme);
            FabriqueUI.Placer(milieu.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(3f, HauteurRail + 8f));

            // le curseur : un losange crème cerclé de brun, au-dessus du rail
            curseur = FabriqueUI.Rect("Curseur", rail.transform);
            curseur.anchorMin = curseur.anchorMax = new Vector2(0f, 0.5f);
            curseur.sizeDelta = new Vector2(18f, 18f);
            var contour = FabriqueUI.Panneau(curseur, "Contour", StyleRanch.BrunFonce);
            FabriqueUI.Etirer(contour.rectTransform, 0f);
            contour.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            var losange = FabriqueUI.Panneau(contour.transform, "Losange", StyleRanch.CremeClair);
            FabriqueUI.Etirer(losange.rectTransform, 3f);

            ecartTexte = FabriqueUI.Texte(curseur, "Ecart", "", 20, TextAnchor.MiddleCenter, Vert);
            FabriqueUI.Placer(ecartTexte.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 24f), new Vector2(90f, 26f));
            ecartTexte.font = StyleRanch.Grasse;
            FabriqueUI.Contourer(ecartTexte, new Color(0f, 0f, 0f, 0.8f));

            Bout(bloc, Langue.T("Détesté"), 0f, TextAnchor.LowerLeft);
            Bout(bloc, Langue.T("Inconnu"), 0.5f, TextAnchor.LowerCenter);
            Bout(bloc, Langue.T("Respecté"), 1f, TextAnchor.LowerRight);
        }

        static void Bout(RectTransform bloc, string texte, float x, TextAnchor alignement)
        {
            var t = FabriqueUI.Texte(bloc, "Bout", texte, 17, alignement, StyleRanch.Creme);
            t.font = StyleRanch.Courante;
            t.rectTransform.anchorMin = t.rectTransform.anchorMax = new Vector2(x, 0.5f);
            t.rectTransform.pivot = new Vector2(x, 1f);
            t.rectTransform.anchoredPosition = new Vector2(0f, -14f);
            t.rectTransform.sizeDelta = new Vector2(200f, 24f);
            t.textWrappingMode = TextWrappingModes.NoWrap;
            FabriqueUI.Contourer(t, new Color(0f, 0f, 0f, 0.8f));
        }

        void Update()
        {
            float t = Time.unscaledTime;
            // Affichage fini, invisible (l'alpha 0 a déjà été écrit) et personne n'attend : rien à mettre à jour ; Montrer()/Rappeler() relancent tout.
            if (t >= fin && attente.Count == 0 && groupe.alpha <= 0f) return;
            // le suivant qui attendait (un autre clan) : dès que celle-ci a fini
            if (t >= fin && attente.Count > 0)
            {
                var (clan, avant, apres) = attente[0];
                attente.RemoveAt(0);
                Commencer(clan, avant, apres, true);
            }

            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - debutGlisse) / TempsGlisse));
            affichee = Mathf.Lerp(depart, arrivee, k);
            float x = Largeur * (affichee - StatutSocial.Minimum) / (StatutSocial.Maximum - StatutSocial.Minimum), centre = Largeur / 2f;
            remplissage.anchoredPosition = new Vector2(Mathf.Min(x, centre), 0f);
            remplissage.sizeDelta = new Vector2(Mathf.Abs(x - centre), 0f);
            curseur.anchoredPosition = new Vector2(x, 0f);

            float alpha = Mathf.Clamp01((t - apparue) / TempsApparition) * Mathf.Clamp01((fin - t) / TempsFondu);
            bool cachee = (InterfaceJeu.EstMasquee && !forcee) || (ReglagesRanch.Charges && ReglagesRanch.Charges.masquerInterface);
            groupe.alpha = cachee ? 0f : alpha;
        }
    }
}

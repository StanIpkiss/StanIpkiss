using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ranch
{
    // Le CHOIX DES ACTIONS (2026-11-14, Benjamin : « quand le joueur veut interagir et qu'il a plusieurs choix : une interface avec la
    // touche E et, à côté, en colonne, chaque interaction avec son nom ; le joueur choisit avec la molette »), SEULEMENT s'il y a au moins
    // 2 actions (une seule : le viseur, comme avant). En visant : seulement le viseur ; [E] OUVRE la colonne, la molette choisit, un 2e [E]
    // fait l'action ; Échap ou regarder ailleurs la referme (Benjamin : « E ouvre, molette, E valide »).
    //  - à droite du viseur : la touche [E] (carré arrondi sombre, bord blanc) ; à sa droite, la COLONNE des noms ; la ligne choisie est
    //    toujours en face de la touche (la colonne glisse en douceur), en blanc et en gras sur une pastille sombre avec un trait or clair ;
    //    les autres s'effacent en s'éloignant ; une action impossible pour l'instant est grisée ;
    //  - molette : la suivante / la précédente (son de survol) ; [E] : la touche s'enfonce, la ligne s'éclaire (son de clic ; refus si grisée).
    // Créé tout seul (son canvas par-dessus le jeu). Branché sur le jeu par Interaction.GererColonne (tout IActionsColonne : le cheval, les
    // bêtes) ; il a remplacé la roue d'actions (supprimée le 2026-11-14). Essai : « Ranch > Essais > Scène d'essai du choix des actions ».
    public class ChoixActions : MonoBehaviour
    {
        static ChoixActions instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Oublier() => instance = null;

        // Réglages du rendu (pixels de référence, 1920 × 1080).
        const float DecalageX = 42f, CoteTouche = 44f, EcartColonne = 16f, HauteurLigne = 36f, LargeurLigne = 380f;
        const float VitesseGlisse = 16f, DureeApparition = 0.12f;

        RectTransform racine, colonne, touche;
        CanvasGroup groupe;
        Image fondTouche, pastille, trait;
        readonly List<TMP_Text> lignes = new List<TMP_Text>();
        readonly List<string> noms = new List<string>();
        readonly List<bool> possibles = new List<bool>();        int choisi;
        float decalage, apparition = -10f, eclat = -10f;
        // montre : le joueur vise un objet à plusieurs actions ; ouvert : il a appuyé sur E, la colonne est à l'écran
        bool montre, ouvert;

        public static int Choisi => instance ? instance.choisi : 0;
        // La ligne choisie est « Retour » (la dernière, ajoutée d'office : elle referme la colonne sans rien faire).
        public static bool SurRetour => instance && instance.choisi >= instance.noms.Count;
        const string Retour = "Retour";
        // La colonne est-elle ouverte (E appuyé) ?
        public static bool Visible => instance && instance.ouvert;
        // Le joueur vise-t-il un objet à plusieurs actions (E ouvrirait la colonne) ?
        public static bool Disponible => instance && instance.montre && instance.noms.Count >= 1;   // Montrer a déjà filtré (minimum)

        static ChoixActions Instance
        {
            get
            {
                if (instance) return instance;
                var o = new GameObject("Choix des actions", typeof(Canvas), typeof(CanvasScaler));
                var canvas = o.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 46;
                var mise = o.GetComponent<CanvasScaler>();
                mise.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                mise.referenceResolution = new Vector2(1920f, 1080f);
                mise.matchWidthOrHeight = 0.5f;
                instance = o.AddComponent<ChoixActions>();
                instance.Construire((RectTransform)o.transform);
                return instance;
            }
        }

        // À appeler chaque image où le joueur vise un objet : ses actions (noms) et, si on veut, lesquelles sont possibles maintenant.
        // Rien ne s'affiche tant qu'il n'appuie pas sur E (Ouvrir). Une autre liste qu'avant (il vise autre chose) : la colonne se referme.
        // minimum : nombre d'actions à partir duquel la colonne existe (2 d'habitude ; 1 pour ce qui la veut même pour une seule
        // action : les pièces d'un véhicule, IActionsColonne.ColonneMemeSeule).
        public static void Montrer(IReadOnlyList<string> lesNoms, IReadOnlyList<bool> lesPossibles = null, int minimum = 2)
        {
            if (lesNoms == null || lesNoms.Count < Mathf.Max(1, minimum)) { Cacher(); return; }
            var c = Instance;
            bool pareil = c.noms.Count == lesNoms.Count;
            for (int i = 0; pareil && i < lesNoms.Count; i++) pareil = c.noms[i] == lesNoms[i];
            if (!pareil)
            {
                c.noms.Clear();
                c.noms.AddRange(lesNoms);
                c.ouvert = false;
                c.RefaireLignes();
            }
            c.possibles.Clear();
            for (int i = 0; i < c.noms.Count; i++) c.possibles.Add(lesPossibles == null || i >= lesPossibles.Count || lesPossibles[i]);
            c.montre = true;
        }

        // Il ne vise plus rien (ou un objet à une seule action) : la colonne se referme.
        public static void Cacher()
        {
            if (!instance) return;
            instance.montre = false;
            instance.ouvert = false;
        }

        // [E] (Benjamin, 2026-11-14 : « le joueur doit appuyer sur E ») : la colonne apparaît, sur la première action. Faux s'il ne vise
        // rien qui ait plusieurs actions.
        public static bool Ouvrir()
        {
            if (!Disponible) return false;
            instance.ouvert = true;
            instance.choisi = 0;
            instance.decalage = 0f;
            instance.apparition = Time.unscaledTime;
            SonsInterface.Sons.commun.survol.Jouer();
            return true;
        }

        // Échap : la colonne se referme sans rien faire.
        public static void Fermer()
        {
            if (instance) instance.ouvert = false;
        }

        // La molette : +1 = la suivante (vers le bas), -1 = la précédente ; s'arrête aux bouts.
        public static void Defiler(int pas)
        {
            if (!Visible || pas == 0) return;
            int avant = instance.choisi;
            instance.choisi = Mathf.Clamp(instance.choisi + pas, 0, instance.noms.Count);   // la dernière : « Retour »
            if (instance.choisi != avant) SonsInterface.Sons.commun.survol.Jouer();
        }

        // Le 2e [E] : vrai si l'action choisie est possible (son de clic, la touche s'enfonce, la colonne se referme : l'action se fait) ;
        // faux si elle est grisée (son de refus, la colonne reste ouverte).
        public static bool Valider()
        {
            if (!Visible) return false;
            instance.eclat = Time.unscaledTime;
            // « Retour » : la colonne se referme, rien n'est fait
            if (SurRetour)
            {
                SonsInterface.Sons.commun.clic.Jouer();
                instance.ouvert = false;
                return false;
            }            bool possible = instance.choisi < instance.possibles.Count && instance.possibles[instance.choisi];
            (possible ? SonsInterface.Sons.commun.clic : SonsInterface.Sons.commun.refus).Jouer();
            if (possible) instance.ouvert = false;
            return possible;
        }

        // ───── construction ─────

        void Construire(RectTransform canvas)
        {
            racine = FabriqueUI.Rect("Racine", canvas);
            racine.anchorMin = racine.anchorMax = new Vector2(0.5f, 0.5f);
            racine.pivot = new Vector2(0f, 0.5f);
            racine.anchoredPosition = new Vector2(DecalageX, 0f);
            racine.sizeDelta = new Vector2(CoteTouche + EcartColonne + LargeurLigne, CoteTouche);
            groupe = racine.gameObject.AddComponent<CanvasGroup>();
            groupe.alpha = 0f;
            groupe.blocksRaycasts = false;

            // la touche [E]
            touche = FabriqueUI.Rect("Touche", racine);
            touche.anchorMin = touche.anchorMax = new Vector2(0f, 0.5f);
            touche.pivot = new Vector2(0.5f, 0.5f);
            touche.anchoredPosition = new Vector2(CoteTouche / 2f, 0f);
            touche.sizeDelta = new Vector2(CoteTouche, CoteTouche);
            var ombre = StyleRanch.Arrondi(touche, "Ombre", new Color(0f, 0f, 0f, 0.35f), 3f);
            FabriqueUI.Etirer(ombre.rectTransform);
            ombre.rectTransform.anchoredPosition = new Vector2(0f, -3f);
            fondTouche = StyleRanch.Arrondi(touche, "Fond", new Color(0.08f, 0.08f, 0.09f, 0.88f), 3f);
            FabriqueUI.Etirer(fondTouche.rectTransform);
            FabriqueUI.Etirer(StyleRanch.Filet(touche, "Bord", new Color(1f, 1f, 1f, 0.9f), 3f).rectTransform);
            var lettre = FabriqueUI.Texte(touche, "E", "E", 24, TextAnchor.MiddleCenter, Color.white);
            lettre.font = StyleRanch.Grasse;
            FabriqueUI.Etirer(lettre.rectTransform);

            // la colonne : la pastille de la ligne choisie reste en face de la touche ; les lignes glissent
            var cadreColonne = FabriqueUI.Rect("Colonne", racine);
            cadreColonne.anchorMin = cadreColonne.anchorMax = new Vector2(0f, 0.5f);
            cadreColonne.pivot = new Vector2(0f, 0.5f);
            cadreColonne.anchoredPosition = new Vector2(CoteTouche + EcartColonne, 0f);
            cadreColonne.sizeDelta = new Vector2(LargeurLigne, HauteurLigne);
            pastille = StyleRanch.Arrondi(cadreColonne, "Pastille", new Color(0.08f, 0.08f, 0.09f, 0.62f), 3f);
            pastille.rectTransform.anchorMin = pastille.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            pastille.rectTransform.pivot = new Vector2(0f, 0.5f);
            pastille.rectTransform.anchoredPosition = new Vector2(-8f, 0f);
            trait = FabriqueUI.Panneau(cadreColonne, "Trait", StyleRanch.OrClair);
            trait.rectTransform.anchorMin = trait.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            trait.rectTransform.pivot = new Vector2(0f, 0.5f);
            trait.rectTransform.anchoredPosition = new Vector2(-8f, 0f);
            trait.rectTransform.sizeDelta = new Vector2(3f, HauteurLigne - 10f);
            colonne = FabriqueUI.Rect("Lignes", cadreColonne);
            colonne.anchorMin = colonne.anchorMax = new Vector2(0f, 0.5f);
            colonne.pivot = new Vector2(0f, 0.5f);
            colonne.sizeDelta = new Vector2(LargeurLigne, HauteurLigne);
        }

        void RefaireLignes()
        {
            foreach (var l in lignes) if (l) Destroy(l.gameObject);
            lignes.Clear();
            for (int i = 0; i <= noms.Count; i++)
            {
                var t = FabriqueUI.Texte(colonne, "Ligne", i < noms.Count ? noms[i] : Retour, 21, TextAnchor.MiddleLeft, Color.white);
                t.textWrappingMode = TextWrappingModes.NoWrap;
                t.font = StyleRanch.Moyenne;
                FabriqueUI.Contourer(t, new Color(0f, 0f, 0f, 0.75f), 0.18f);
                var r = t.rectTransform;
                r.anchorMin = r.anchorMax = new Vector2(0f, 0.5f);
                r.pivot = new Vector2(0f, 0.5f);
                r.sizeDelta = new Vector2(LargeurLigne, HauteurLigne);
                lignes.Add(t);
            }
        }

        // ───── chaque image ─────

        void LateUpdate()
        {
            float cible = ouvert ? Mathf.Clamp01((Time.unscaledTime - apparition) / DureeApparition) : 0f;
            groupe.alpha = Mathf.MoveTowards(groupe.alpha, cible, Time.unscaledDeltaTime / DureeApparition);
            if (groupe.alpha <= 0f) return;

            // la colonne glisse : la ligne choisie vient en face de la touche
            decalage = Mathf.Lerp(decalage, choisi * HauteurLigne, 1f - Mathf.Exp(-VitesseGlisse * Time.unscaledDeltaTime));
            float largeurChoisie = 0f;
            for (int i = 0; i < lignes.Count; i++)
            {
                var t = lignes[i];
                float y = -i * HauteurLigne + decalage;
                t.rectTransform.anchoredPosition = new Vector2(0f, y);
                float ecart = Mathf.Abs(y) / HauteurLigne;
                bool estChoisie = i == choisi;
                bool possible = i >= noms.Count || (i < possibles.Count && possibles[i]);   // « Retour » : toujours
                // la MÊME police pour toutes les lignes : changer de police en jeu sous un contour (Contourer) mélange les lettres
                // (Benjamin, 2026-11-14 : « je ne comprends pas ce qui est écrit ») ; la choisie : en gras et un peu plus grande
                t.fontStyle = estChoisie ? FontStyles.Bold : FontStyles.Normal;
                t.fontSize = estChoisie ? 23f : 20f;
                float alpha = estChoisie ? 1f : Mathf.Clamp01(0.75f - 0.22f * (ecart - 1f));
                if (!possible) alpha *= 0.4f;
                t.color = new Color(1f, 1f, 1f, alpha);
                if (estChoisie) largeurChoisie = t.GetPreferredValues(t.text).x;
            }

            // la pastille épouse la ligne choisie ; [E] : la touche s'enfonce et la pastille s'éclaire un instant
            float e = Mathf.Clamp01(1f - (Time.unscaledTime - eclat) / 0.25f);
            pastille.rectTransform.sizeDelta = Vector2.Lerp(pastille.rectTransform.sizeDelta, new Vector2(largeurChoisie + 24f, HauteurLigne),
                1f - Mathf.Exp(-VitesseGlisse * Time.unscaledDeltaTime));
            var or = StyleRanch.OrClair;
            pastille.color = Color.Lerp(new Color(0.08f, 0.08f, 0.09f, 0.62f), new Color(or.r, or.g, or.b, 0.55f), e);
            bool choisiePossible = choisi >= noms.Count || (choisi < possibles.Count && possibles[choisi]);
            trait.color = choisiePossible ? or : new Color(0.6f, 0.6f, 0.6f, 0.8f);
            touche.localScale = Vector3.one * (1f - 0.12f * e);
            fondTouche.color = Color.Lerp(new Color(0.08f, 0.08f, 0.09f, 0.88f), new Color(or.r * 0.6f, or.g * 0.6f, or.b * 0.6f, 0.95f), e);
        }
    }
}

using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ranch
{
    // L'INTERACTION DE LA MANGEOIRE DES CROISEMENTS (2026-12-30, Docs/Croisement.md ; les images de Benjamin : « vraiment comme l'exemple »). Elle s'ouvre quand John
    // regarde la mangeoire, DANS son creux : ni cadre ni pancarte, le creux s'assombrit et les images se posent dessus. Deux temps, une chose à la fois :
    //  1. REMPLIR : les deux bêtes et leur race ; dessous, deux cases. Une nourriture versée prend sa case.
    //  2. MÉLANGER : un symbole prend la place de tout (une fourche, deux flèches qui tournent). Au premier coup de fourche il disparaît, le creux s'éclaire : le joueur mélange.
    // Le mélange fini, elle se ferme : plus rien ne s'affiche (MangeoireMelange) ; le veau se découvre à sa naissance.
    // Rien n'est à cliquer : tout se fait à la fourche. MangeoireMelange la crée et la remplit. Les mesures sont en millimètres.
    public class InteractionMangeoire : MonoBehaviour
    {
        const float Largeur = 2200f, Hauteur = 420f, Millimetre = 0.001f;
        static readonly Color Clair = new Color32(250, 243, 228, 255), Doux = new Color32(214, 204, 186, 255), Or = new Color32(246, 205, 120, 255),
            Alerte = new Color32(255, 148, 116, 255), Ombre = new Color32(24, 17, 11, 255);

        public struct Parent
        {
            public RaceBovin race;   // (null : elle n'est pas dans l'enclos)
            public string genre, etat;
            public bool empeche;
        }

        // Un morceau qui apparaît en rebondissant un peu, et qui glisse jusqu'à sa place.
        class Morceau
        {
            public RectTransform cadre;
            public CanvasGroup groupe;
            public Vector2 place;
            public float retard;
            float vu, attente, saut = 1f;
            bool voulu;

            public void Voir(bool oui)
            {
                if (oui && !voulu) { attente = retard; if (vu <= 0f) cadre.anchoredPosition = place; }
                voulu = oui;
            }

            public void Sauter() => saut = 0f;

            public void Animer(float dt)
            {
                attente -= dt;
                vu = Mathf.MoveTowards(vu, voulu && attente <= 0f ? 1f : 0f, dt / (voulu ? 0.32f : 0.14f));
                saut = Mathf.MoveTowards(saut, 1f, dt / 0.35f);
                groupe.alpha = Mathf.Clamp01(vu * 1.6f);
                float r = vu - 1f, echelle = voulu ? 1f + 2.7f * r * r * r + 1.7f * r * r : Mathf.Lerp(0.9f, 1f, vu);
                cadre.localScale = Vector3.one * (Mathf.Lerp(0.7f, 1f, echelle) * (1f + 0.16f * Mathf.Sin(saut * Mathf.PI)));
                cadre.anchoredPosition = Vector2.Lerp(cadre.anchoredPosition, place, 1f - Mathf.Exp(-11f * dt));
            }
        }

        // Une tête de face, aux couleurs de sa race (quatre images l'une sur l'autre) ; les pointillés quand il n'y a personne.
        class Tete
        {
            readonly RawImage robe, face, mufle, traits, vide;

            public Tete(Transform parent, float x, float y, float cote)
            {
                robe = Dessin(parent, "Tete_Robe", x, y, cote);
                face = Dessin(parent, "Tete_Face", x, y, cote);
                mufle = Dessin(parent, "Tete_Mufle", x, y, cote);
                traits = Dessin(parent, "Tete_Traits", x, y, cote);
                vide = Dessin(parent, "Pointille", x + cote * 0.12f, y + cote * 0.12f, cote * 0.76f);
                vide.color = Doux;
            }

            public void Montrer(RaceBovin race)
            {
                robe.enabled = face.enabled = mufle.enabled = traits.enabled = race;
                vide.enabled = !race;
                if (!race) return;
                robe.color = Lisible(race.corps);
                face.color = Lisible(race.tete);
                mufle.color = race.tete.grayscale < 0.35f ? new Color(0.34f, 0.32f, 0.33f) : new Color(0.93f, 0.68f, 0.6f);
            }

            // (une robe noire se détache quand même du creux sombre)
            static Color Lisible(Color c) => new Color(Mathf.Max(c.r, 0.27f), Mathf.Max(c.g, 0.27f), Mathf.Max(c.b, 0.27f));
        }

        // Une case : en pointillés tant qu'elle attend, puis pleine.
        class Case
        {
            public Morceau morceau, contenu;
            public RawImage pointilles, cadre, image;
            public TMP_Text nom;
        }

        const float Cote = 200f, HautCases = 135f;
        readonly List<Morceau> morceaux = new List<Morceau>();
        CanvasGroup ombre, creux;
        readonly Tete[] tetes = new Tete[2];
        readonly RectTransform[] placesTetes = new RectTransform[2];
        readonly TMP_Text[] races = new TMP_Text[2];
        RectTransform croix;
        readonly Case[] cases = new Case[2];
        Morceau haut, plus, symbole;
        RawImage fleches, fondDuCreux;
        float ouverture, rempliA = -1f;
        float dernierCoup = -100f, ombrage = 1f;
        bool ouverte, remue;

        // Sans un coup pendant tant de temps, le symbole revient (s).
        const float SymboleRevient = 4f;
        // Les deux cases pleines restent un instant avant le symbole (s).
        const float CasesPleines = 0.9f;

        // bac : la mangeoire (le joueur est du côté −Z), dont le bord du haut est à 0,72 m et le creux fait 2,34 sur 0,56 m.
        public static InteractionMangeoire Creer(Transform bac)
        {
            var i = new GameObject("Interaction").AddComponent<InteractionMangeoire>();
            i.transform.SetParent(bac, false);
            i.DessinerLOmbre();
            i.DessinerLeCreux();
            i.Animer(0f);
            return i;
        }

        // ───── Les pièces ─────

        RectTransform Toile(string nom, Vector3 ou, float penche, float l, float h, Vector2 pivot, int ordre, out CanvasGroup groupe)
        {
            var o = new GameObject(nom, typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup));
            var canvas = o.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = ordre;
            var r = (RectTransform)o.transform;
            r.SetParent(transform, false);
            r.pivot = pivot;
            r.sizeDelta = new Vector2(l, h);
            r.localScale = Vector3.one * Millimetre;
            r.localPosition = ou;
            r.localRotation = Quaternion.Euler(penche, 0f, 0f);
            groupe = o.GetComponent<CanvasGroup>();
            groupe.interactable = groupe.blocksRaycasts = false;
            return r;
        }

        // Un morceau : son milieu est à (x, y) depuis le coin en haut à gauche ; dedans, on place aussi depuis son coin.
        Morceau Poser(Transform parent, string nom, float x, float y, float l, float h, float retard = 0f)
        {
            var r = FabriqueUI.Rect(nom, parent);
            r.anchorMin = r.anchorMax = new Vector2(0f, 1f);
            r.pivot = new Vector2(0.5f, 0.5f);
            r.sizeDelta = new Vector2(l, h);
            var m = new Morceau { cadre = r, groupe = r.gameObject.AddComponent<CanvasGroup>(), place = new Vector2(x, -y), retard = retard };
            r.anchoredPosition = m.place;
            morceaux.Add(m);
            return m;
        }

        internal static RawImage Dessin(Transform parent, string nom, float x, float y, float l, float h = 0f)
        {
            var image = FabriqueUI.Rect(nom, parent).gameObject.AddComponent<RawImage>();
            image.raycastTarget = false;
            image.texture = Image(nom);
            MenuNegociation.Case(image.rectTransform, x, y, l, h > 0f ? h : l);
            return image;
        }

        static Texture2D Image(string nom) => Resources.Load<Texture2D>("Croisement/" + nom);

        internal static TMP_Text Ecrire(Transform parent, float x, float y, float l, float h, int taille, Color couleur, TextAlignmentOptions ou = TextAlignmentOptions.Center, bool titre = false)
        {
            var t = MenuNegociation.Ecrire(parent, taille, couleur, titre ? StyleRanch.Titre : StyleRanch.Grasse, ou, x, y, l, h);
            MenuNegociation.Reduire(t, taille * 0.5f);
            return t;
        }

        // Le creux s'assombrit, sans dépasser du bois : une ombre à plat, juste sous le bord.
        void DessinerLOmbre()
        {
            var r = Toile("Ombre du creux", new Vector3(0f, 0.712f, 0f), 90f, 2330f, 556f, Vector2.one * 0.5f, 1, out ombre);
            var fond = FabriqueUI.Panneau(r, "Fond", new Color(Ombre.r, Ombre.g, Ombre.b, 0.5f));
            MenuNegociation.Case(fond.rectTransform, 0f, 0f, 2330f, 556f);
            Dessin(r, "Halo", -100f, -260f, 2530f, 1076f).color = new Color(Ombre.r, Ombre.g, Ombre.b, 0.75f);
            r.gameObject.AddComponent<RectMask2D>();
        }

        // Tout ce qui se lit, face aux yeux de John : ça part du bord de devant et ça monte vers le fond.
        void DessinerLeCreux()
        {
            var r = Toile("Dans le creux", new Vector3(0f, 0.735f, -0.25f), 38f, Largeur, Hauteur, new Vector2(0.5f, 0f), 2, out creux);
            // (un tas de foin qui dépasse du bois reste sombre derrière les mots)
            fondDuCreux = Dessin(r, "Halo", 0f, 30f, Largeur, 470f);
            fondDuCreux.color = new Color(Ombre.r, Ombre.g, Ombre.b, 0.6f);

            // en haut : les deux bêtes
            haut = Poser(r, "Les deux bêtes", Largeur / 2f, 60f, Largeur, 120f, 0.1f);
            Dessin(haut.cadre, "Halo", 250f, -60f, 1700f, 240f).color = new Color(Ombre.r, Ombre.g, Ombre.b, 0.8f);
            for (int k = 0; k < 2; k++)
            {
                placesTetes[k] = FabriqueUI.Rect("Tête", haut.cadre);
                MenuNegociation.Case(placesTetes[k], 0f, 0f, 120f, 120f);
                tetes[k] = new Tete(placesTetes[k], 0f, 0f, 120f);
                races[k] = Ecrire(haut.cadre, 0f, 15f, 600f, 90f, 66, Clair, TextAlignmentOptions.MidlineLeft);
            }
            var fois = Ecrire(haut.cadre, 0f, 15f, 60f, 90f, 70, Or);
            fois.text = "×";
            croix = fois.rectTransform;

            // dessous : case + case
            for (int k = 0; k < 2; k++)
            {
                var une = cases[k] = new Case { morceau = Poser(r, "Case", 940f + 320f * k, HautCases + Cote / 2f, Cote, Cote, 0.1f) };
                var m = une.morceau.cadre;
                EtiquetteBotte.Boite(m, 8f, 8f, Cote - 16f, Cote - 16f, new Color(Ombre.r, Ombre.g, Ombre.b, 0.55f), 34f);
                une.pointilles = Dessin(m, "Pointille", 0f, 0f, Cote);
                une.cadre = Dessin(m, "Cadre", 0f, 0f, Cote);
                une.contenu = Poser(m, "Nourriture", Cote / 2f, Cote / 2f, 150f, 150f);
                une.image = Dessin(une.contenu.cadre, "Foin", 0f, 0f, 150f);
                une.nom = Ecrire(m, Cote / 2f - 155f, 203f, 310f, 60f, 50, Doux);
            }
            plus = Poser(r, "Plus", 1100f, HautCases + Cote / 2f, 120f, 120f, 0.1f);
            Ecrire(plus.cadre, 0f, 0f, 120f, 120f, 100, Clair).text = "+";

            // à la place de tout : le symbole, les flèches tournent autour de la fourche
            symbole = Poser(r, "Mélanger", Largeur / 2f, 225f, 290f, 290f, 0.1f);
            fleches = Dessin(symbole.cadre, "Melanger_Fleches", 0f, 0f, 290f);
            fleches.color = Or;
            fleches.rectTransform.pivot = Vector2.one * 0.5f;
            fleches.rectTransform.anchoredPosition = new Vector2(145f, -145f);
            Dessin(symbole.cadre, "Melanger_Fourche", 0f, 0f, 290f).color = Clair;
        }

        // ───── Ce qu'elle montre (MangeoireMelange, à chaque image) ─────

        public void Ouvrir(bool oui) => ouverte = oui;

        // dedans : les nourritures versées, dans l'ordre. aMelanger : il reste à mélanger ; commence : au moins un coup de fourche est donné.
        public void Remplir(Parent vache, Parent taureau, IReadOnlyList<IngredientMelange> dedans, bool aMelanger, bool commence)
        {
            tetes[0].Montrer(vache.race);
            tetes[1].Montrer(taureau.race);
            if (Changer(races[0], EnUneLigne(vache)) | Changer(races[1], EnUneLigne(taureau))) Centrer();

            for (int k = 0; k < 2; k++)
            {
                bool versee = k < dedans.Count;
                var une = cases[k];
                une.contenu.Voir(versee);
                une.cadre.enabled = versee;
                une.pointilles.enabled = !versee;
                une.nom.color = versee ? Clair : Doux;
                Changer(une.nom, Langue.T(versee ? dedans[k].nom : k == 0 ? "1er aliment" : "2e aliment"));
                if (versee) une.image.texture = Image(dedans[k].icone.ToString());
            }

            // à quel temps on en est
            // (on voit d'abord la deuxième nourriture prendre sa case)
            if (!aMelanger) rempliA = -1f;
            else if (rempliA < 0f) rempliA = Time.unscaledTime;
            bool melange = aMelanger && (commence || Time.unscaledTime - rempliA > CasesPleines);
            haut.Voir(!melange);
            plus.Voir(!melange);
            foreach (var une in cases) une.morceau.Voir(!melange);

            // au premier coup le symbole s'en va ; il revient si le joueur s'arrête en route
            remue = melange && commence && Time.unscaledTime - dernierCoup < SymboleRevient;
            symbole.Voir(melange && !remue);
        }

        // Tête, race, ×, tête, race : la ligne reste au milieu, quels que soient les noms.
        void Centrer()
        {
            float l0 = Mathf.Min(600f, races[0].GetPreferredValues(races[0].text, 2000f, 90f).x), l1 = Mathf.Min(600f, races[1].GetPreferredValues(races[1].text, 2000f, 90f).x);
            float x = (Largeur - (120f + 15f + l0 + 35f + 60f + 35f + 120f + 15f + l1)) / 2f;
            void Mettre(RectTransform quoi, float ou) => quoi.anchoredPosition = new Vector2(ou, quoi.anchoredPosition.y);
            Mettre(placesTetes[0], x);
            Mettre(races[0].rectTransform, x += 135f);
            Mettre(croix, x += l0 + 35f);
            Mettre(placesTetes[1], x += 95f);
            Mettre(races[1].rectTransform, x + 135f);
        }

        static string EnUneLigne(Parent p) => !p.race ? $"<color=#{ColorUtility.ToHtmlStringRGB(Doux)}>{Langue.T(p.genre)} ?</color>"
            : p.empeche ? $"{p.race.nom} <color=#{ColorUtility.ToHtmlStringRGB(Alerte)}>({Langue.T(p.etat)})</color>" : p.race.nom;

        static bool Changer(TMP_Text t, string texte)
        {
            if (t.text == texte) return false;
            t.text = texte;
            return true;
        }

        // Un coup de fourche.
        public void Coup() => dernierCoup = Time.unscaledTime;

        // Déjà dedans, ou il y en a déjà deux : les deux cases sursautent.
        public void Refuser()
        {
            cases[0].morceau.Sauter();
            cases[1].morceau.Sauter();
        }

        void LateUpdate() => Animer(Time.unscaledDeltaTime);

        void Animer(float dt)
        {
            ouverture = Mathf.MoveTowards(ouverture, ouverte && !InterfaceJeu.EstMasquee ? 1f : 0f, dt / 0.2f);
            creux.alpha = Mathf.SmoothStep(0f, 1f, ouverture);
            // (pendant qu'il remue, le creux s'éclaire : on voit le foin se mêler)
            ombrage = Mathf.MoveTowards(ombrage, remue ? 0f : 1f, dt / 0.3f);
            ombre.alpha = creux.alpha * ombrage;
            fondDuCreux.color = new Color(Ombre.r, Ombre.g, Ombre.b, 0.6f * ombrage);
            fleches.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -Time.unscaledTime * 110f);
            foreach (var m in morceaux) m.Animer(dt);
            // la prochaine case à remplir bat en doré
            float bat = 0.5f - 0.5f * Mathf.Cos(Time.unscaledTime * 4f);
            bool trouvee = false;
            for (int k = 0; k < 2; k++)
            {
                bool elle = !trouvee && cases[k].pointilles.enabled;
                trouvee |= elle;
                cases[k].pointilles.color = elle ? Color.Lerp(Clair, Or, bat) : Doux;
                cases[k].cadre.color = Clair;
            }
        }
    }
}

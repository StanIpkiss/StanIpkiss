using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ranch
{
    // COMBIEN TU POSES (2026-12-22, Benjamin : « la caméra se mette correctement sur le comptoir… qu'il montre de l'argent, et qu'il y a un menu qui montre
    // choisir X somme… faut que ça soit sympa » ; avant, trois réponses dans le dialogue : « pas du tout agréable »). Ouvert depuis le dialogue (ProblemeMise).
    //  - John vient devant le comptoir ; l'image garde ensemble le comptoir et le commerçant. Celui-ci n'est pas à son comptoir : face à face, debout.
    //  - Trois sommes, en bas. Celle qu'on choisit est VRAIMENT dans la main de John (MiseSurComptoir), et le commerçant réagit.
    //  - « Poser l'argent » : les cartes s'en vont, on regarde John les poser et le commerçant les empocher, puis le jeu reprend.
    // [E], Échap ou « Partir » : l'argent retourne dans sa poche.
    public class MenuMise : MenuFlottant
    {
        static MenuMise instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Oublier() => instance = null;

        public static bool Affiche => instance && instance.EstOuvert;
        // Il reste là, tourné vers le joueur (MenuNegociation.Avec, DialoguePnj.Parle).
        public static bool Avec(Transform t) => t && Affiche && instance.mise && (t.IsChildOf(instance.mise.transform) || instance.mise.transform.IsChildOf(t));

        public static void FermerMaintenant() { if (Affiche) instance.Fermer(); }

        public static void Ouvrir(ProblemeMise mise, Mains mains)
        {
            var menu = Obtenir(ref instance);
            if (!menu || !mise || !mains || menu.EstOuvert) return;
            menu.mise = mise;
            menu.signe = SigneDeTete.De(mise.transform);
            menu.tete = MenuNegociation.TeteDe(mise.transform);
            menu.corps = mains.Joueur.GetComponentInChildren<CorpsJoueur>();
            menu.liasses = mise.Montrer(mains);
            menu.posee = false;
            menu.auComptoir = mise.AuComptoir;
            menu.OuvrirPour(mains);
            mains.Joueur.DeplacementBloque = true;
            if (menu.corps) menu.corps.VisibleMalgreMenu = true;   // (sa main est dans l'image)
            menu.ouverture = menu.paroleDepuis = Time.unscaledTime;
            menu.bas.gameObject.SetActive(true);
            InterfaceJeu.Masquer(true);
            SonsInterface.Ouverture();
            menu.Remplir();
            menu.Choisir(0, false);
            menu.Dire(Langue.T("Dans trois jours, tes bêtes sont à l'abattoir, et tu reprends ton argent. Sinon, je le garde."));
        }

        protected override bool Flouter => false;
        protected override bool ToucheFerme => !posee;

        static readonly Color Cuir1 = new Color(0.36f, 0.22f, 0.14f), Cuir2 = new Color(0.24f, 0.15f, 0.1f), BordCuir = new Color(0.14f, 0.09f, 0.06f);
        static readonly Color Papier = new Color(0.955f, 0.925f, 0.87f), Choisie = new Color(1f, 0.86f, 0.55f), Dore = new Color(0.9f, 0.68f, 0.28f);
        static readonly Color VertFonce = new Color(0.27f, 0.45f, 0.14f), RougeFonce = new Color(0.56f, 0.17f, 0.16f);
        static readonly Color[] CouleursNiveaux = { new Color(0.55f, 0.42f, 0.32f), new Color(0.72f, 0.45f, 0.14f), new Color(0.42f, 0.5f, 0.16f), new Color(0.3f, 0.5f, 0.18f) };

        const int Cartes = 3;
        const float LargeurCarte = 196f, HauteurCarte = 98f, Ecart = 10f, Marge = 14f, HauteurBouton = 38f, BasDuBloc = 24f;
        const float Largeur = Cartes * LargeurCarte + (Cartes - 1) * Ecart + 2f * Marge, Hauteur = 2f * Marge + HauteurCarte + 10f + HauteurBouton;
        const float DuComptoir = 0.74f, FaceAFace = 1.05f;   // où John se met (m)

        class Carte
        {
            public Button bouton;
            public RectTransform zone;
            public Image fond, bord;
            public TMP_Text somme, betes, asTu, confiance;
        }

        ProblemeMise mise;
        MiseSurComptoir liasses;
        SigneDeTete signe;
        Transform tete;
        CorpsJoueur corps;
        bool auComptoir, posee;
        int choix;
        float ouverture, paroleDepuis, finie, depot;

        CanvasGroup groupe;
        RectTransform bas, bulle;
        TMP_Text parole, quand;
        Button poser;
        readonly List<Carte> cartes = new List<Carte>();

        // ───── Construire ─────

        protected override void Construire(RectTransform racine)
        {
            FabriqueUI.Etirer(Panneau);
            Panneau.GetComponent<Image>().color = Color.clear;
            groupe = Panneau.gameObject.AddComponent<CanvasGroup>();

            bas = MenuNegociation.Plaque("Sommes", Panneau, Largeur, Hauteur, 12f, Cuir1, Cuir2, BordCuir);
            FabriqueUI.Placer(bas, new Vector2(0.5f, 0f), new Vector2(0f, BasDuBloc), new Vector2(Largeur, Hauteur));
            for (int i = 0; i < Cartes; i++) cartes.Add(FaireCarte(i));

            float y = Marge + HauteurCarte + 10f;
            var (partir, _) = MenuNegociation.Bouton(bas, 120f, HauteurBouton, false, "Partir");
            MenuNegociation.Case((RectTransform)partir.transform, Marge, y, 120f, HauteurBouton);
            partir.onClick.AddListener(() => { if (!posee) Fermer(); });
            quand = MenuNegociation.Ecrire(bas, 16, StyleRanch.CremeClair, StyleRanch.Courante, TextAlignmentOptions.Center, Marge + 126f, y, Largeur - 2f * Marge - 312f, HauteurBouton);
            MenuNegociation.Reduire(quand, 13f);
            (poser, _) = MenuNegociation.Bouton(bas, 180f, HauteurBouton, true, "Poser l'argent");
            MenuNegociation.Case((RectTransform)poser.transform, Largeur - Marge - 180f, y, 180f, HauteurBouton);
            poser.onClick.AddListener(Poser);

            // ce qu'il dit : en haut, au-dessus de lui (le bas de l'image est pour le comptoir et la main)
            var fond = StyleRanch.Arrondi(Panneau, "Bulle", StyleRanch.CremeClair, 2f);
            bulle = fond.rectTransform;
            FabriqueUI.Placer(bulle, new Vector2(0.5f, 1f), new Vector2(0f, -56f), new Vector2(400f, 44f));
            parole = FabriqueUI.Texte(bulle, "Parole", "", 19, TextAnchor.MiddleCenter, StyleRanch.Encre);
            if (StyleRanch.Courante) parole.font = StyleRanch.Courante;
            FabriqueUI.Etirer(parole.rectTransform);
        }

        Carte FaireCarte(int i)
        {
            var c = new Carte { zone = FabriqueUI.Rect("Somme", bas) };
            MenuNegociation.Case(c.zone, Marge + i * (LargeurCarte + Ecart), Marge, LargeurCarte, HauteurCarte);
            c.bord = StyleRanch.Arrondi(c.zone, "Bord", Dore, 3f);
            FabriqueUI.Etirer(c.bord.rectTransform, -3f);
            c.fond = StyleRanch.Arrondi(c.zone, "Papier", Papier, 3f);
            c.fond.raycastTarget = true;
            FabriqueUI.Etirer(c.fond.rectTransform);
            c.bouton = c.zone.gameObject.AddComponent<Button>();
            c.bouton.targetGraphic = c.fond;
            c.bouton.navigation = new Navigation { mode = Navigation.Mode.None };
            SonsInterface.Brancher(c.bouton);
            c.bouton.onClick.AddListener(() => Choisir(i, true));
            c.somme = MenuNegociation.Ecrire(c.zone, 27, StyleRanch.Encre, StyleRanch.Titre, TextAlignmentOptions.Center, 6f, 5f, LargeurCarte - 12f, 36f);
            c.betes = MenuNegociation.Ecrire(c.zone, 17, StyleRanch.Encre, StyleRanch.Grasse, TextAlignmentOptions.MidlineRight, 6f, 42f, LargeurCarte / 2f - 12f, 24f);
            c.asTu = MenuNegociation.Ecrire(c.zone, 15, VertFonce, StyleRanch.Grasse, TextAlignmentOptions.MidlineLeft, LargeurCarte / 2f + 2f, 42f, LargeurCarte / 2f - 8f, 24f);
            c.confiance = MenuNegociation.Ecrire(c.zone, 15, StyleRanch.Brun, StyleRanch.Grasse, TextAlignmentOptions.Center, 6f, 68f, LargeurCarte - 12f, 24f);
            MenuNegociation.Reduire(c.betes, 13f);
            MenuNegociation.Reduire(c.asTu, 12f);
            MenuNegociation.Reduire(c.confiance, 12f);
            return c;
        }

        // ───── Les sommes ─────

        void Remplir()
        {
            var commercant = mise.Commercant;
            const int delai = 1;   // (3 jours : NegociationCommercant.Promettre)
            int aurai = commercant.Pretes(delai, commercant.PoidsMin);
            for (int i = 0; i < cartes.Count; i++)
            {
                var c = cartes[i];
                c.zone.gameObject.SetActive(i < mise.Combien);
                if (i >= mise.Combien) continue;
                var p = mise.Celle(i);
                c.somme.text = Negociation.Dollars(p.mise);
                c.betes.text = Langue.T($"pour {p.betes} bêtes");
                c.asTu.text = $"({Langue.T($"tu en as {aurai}")})";
                c.asTu.color = aurai >= p.betes ? VertFonce : RougeFonce;
                // ce qu'il pensera du joueur si c'est tenu
                c.confiance.text = Langue.T(p.niveau == 0 ? "Il négocie" : NegociationCommercant.NomsNiveaux[p.niveau]);
                c.confiance.color = CouleursNiveaux[p.niveau];
                bool peut = mise.PeutMiser(i);
                c.bouton.interactable = peut;
                (c.zone.TryGetComponent<CanvasGroup>(out var g) ? g : c.zone.gameObject.AddComponent<CanvasGroup>()).alpha = peut ? 1f : 0.45f;
            }
            quand.text = $"{Langue.T("À livrer avant")} {commercant.Quand(delai)}";
        }

        void Choisir(int i, bool dire)
        {
            choix = i;
            for (int k = 0; k < cartes.Count; k++)
            {
                cartes[k].bord.enabled = k == i;
                cartes[k].fond.color = k == i ? Choisie : Papier;
            }
            poser.interactable = mise.PeutMiser(i);
            liasses.MontrerSomme(mise.Celle(i).mise);
            if (!dire) return;
            Dire(Langue.T(mise.Celle(i).reaction));
            if (signe && mise.Celle(i).niveau > 0) signe.Oui();
        }

        void Poser()
        {
            if (posee || !mise.Miser(choix)) return;
            posee = true;
            finie = -1f;
            depot = Time.unscaledTime;
            bas.gameObject.SetActive(false);
            Dire(Langue.T("Marché conclu. Tu as trois jours."));
            if (signe) signe.Oui();
        }

        void Dire(string texte)
        {
            MenuNegociation.EcrireBulle(bulle, parole, texte);
            paroleDepuis = Time.unscaledTime;
        }

        // ───── Chaque image ─────

        protected override bool Rafraichir()
        {
            if (!mise || !liasses || !Mains || !Mains.Joueur) return false;
            groupe.alpha = Mathf.SmoothStep(0f, 1f, (Time.unscaledTime - ouverture - 0.15f) / 0.3f);
            float e = Mathf.Min(1f, Panneau.rect.width / (Largeur + 40f));
            bas.localScale = Vector3.one * e;
            bulle.localScale = Vector3.one * e * Mathf.Lerp(0.9f, 1f, Mathf.SmoothStep(0f, 1f, (Time.unscaledTime - paroleDepuis) / 0.18f));
            SePlacer();
            if (!posee) return true;
            // il a empoché l'argent : un instant, et le jeu reprend (au plus tard après 8 s)
            if (finie < 0f && liasses.Prise) finie = Time.unscaledTime;
            return Time.unscaledTime - depot < 8f && (finie < 0f || Time.unscaledTime - finie < 0.5f);
        }

        // Il vient devant le comptoir (ou à portée de main du commerçant), en marchant vraiment : un mur ou un meuble l'arrête.
        void SePlacer()
        {
            if (Time.unscaledTime - ouverture > 1.2f) return;
            var joueur = Mains.Joueur.transform;
            var marche = joueur.GetComponent<CharacterController>();
            if (!marche || !marche.enabled) return;
            Vector3 sam = mise.transform.position, but;
            if (auComptoir) but = mise.Comptoir - Vector3.ProjectOnPlane(sam - mise.Comptoir, Vector3.up).normalized * DuComptoir;
            else but = sam + Vector3.ProjectOnPlane(joueur.position - sam, Vector3.up).normalized * FaceAFace;
            Vector3 ecart = Vector3.ProjectOnPlane(but - joueur.position, Vector3.up);
            marche.Move(Vector3.ClampMagnitude(ecart * (1f - Mathf.Exp(-7f * Time.deltaTime)), 3f * Time.deltaTime));
        }

        // L'image : le visage du commerçant en haut, le comptoir (ou la main de John) en bas, au-dessus des cartes.
        void LateUpdate()
        {
            if (!EstOuvert || !tete || !Mains || !Mains.CameraJoueur) return;
            var cam = Mains.CameraJoueur;
            Vector3 visage = (tete.position - cam.position).normalized;
            Vector3 table = auComptoir ? (mise.Comptoir - cam.position).normalized : (Vector3.ProjectOnPlane(visage, Vector3.up).normalized + Vector3.down * 0.45f).normalized;
            Vector3 vers = visage + table * 1.15f;
            if (Vector3.ProjectOnPlane(vers, Vector3.up).sqrMagnitude < 0.01f) return;
            var regard = Quaternion.Slerp(cam.rotation, Quaternion.LookRotation(vers), 1f - Mathf.Exp(-6f * Time.unscaledDeltaTime));
            // (le corps tourne avec le regard : sa main reste devant lui)
            Mains.Joueur.transform.rotation = Quaternion.Euler(0f, regard.eulerAngles.y, 0f);
            cam.rotation = regard;
        }

        protected override void Fermer()
        {
            if (!posee && liasses) liasses.Ranger();
            Rendre();
            SonsInterface.Fermeture();
            base.Fermer();
        }

        void Rendre()
        {
            if (corps) corps.VisibleMalgreMenu = false;
            if (Mains && Mains.Joueur)
            {
                Mains.Joueur.DeplacementBloque = false;
                Mains.Joueur.ReprendreRegard();   // il repart de là où la caméra regarde, sans saut
            }
            InterfaceJeu.Masquer(false);
        }

        // Détruit encore ouvert (scène changée) : l'interface du jeu revient.
        void OnDestroy() { if (EstOuvert) InterfaceJeu.Masquer(false); }
    }
}

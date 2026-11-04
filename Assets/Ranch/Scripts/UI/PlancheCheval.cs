using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Ranch
{
    // La fiche d'un cheval écrite sur la pancarte tenue en main (voir FichePancarte, FicheCheval) : ses soins en petites jauges, sa fatigue, puis la section ÉDUCATION,
    // avec ses onglets (Compétition, et plus tard Particulier et Centre équestre) et, pour l'onglet ouvert, le niveau de chaque compétition, une ligne chacune.
    // La souris est libre : une ligne qui a son mini-jeu se survole et se clique pour lancer sa séance (ou l'abandonner) ; ce qui n'existe pas encore est grisé.
    // [E] ou Échap raccroche la pancarte.
    // La lecture (planche qui se lève et flotte, caméra en plongée, interface cachée) est la même que pour toutes les pancartes : voir Pancarte et FichePancarte.
    // Ici, seulement la fiche et la souris libre.
    // Dessinée sur la planche (canvas dans le monde, 300 × 420 unités) : les lignes sont testées à la souris par leur place à l'écran, sans EventSystem.
    public class PlancheCheval : MonoBehaviour
    {
        const float Largeur = 300f;
        // Une encre bien foncée sur le papier clair : lisible.
        static readonly Color Encre = new Color(0.14f, 0.08f, 0.03f);
        static readonly Color EncreClaire = new Color(0.14f, 0.08f, 0.03f, 0.5f);
        static readonly Color Vert = new Color(0.22f, 0.5f, 0.15f);
        static readonly Color Orange = new Color(0.85f, 0.5f, 0.1f);
        static readonly Color Rouge = new Color(0.75f, 0.15f, 0.1f);
        static readonly Color Or = new Color(0.85f, 0.62f, 0.05f);
        static readonly Color Alerte = new Color(0.65f, 0.25f, 0.05f);
        static readonly string[] NomsJauges = { "Soif", "Faim", "Santé", "Propreté" };
        static readonly string[] NomsOnglets = { "Compétition", "Particulier", "Centre équestre" };
        // Les onglets qui s'ouvrent (les autres arrivent plus tard).
        const int OngletCompetition = 0;
        static bool OngletOuvrable(int i) => i == OngletCompetition;
        int ongletOuvert = OngletCompetition;
        readonly Image[] fondsOnglets = new Image[3];
        readonly TMP_Text[] nomsOnglets = new TMP_Text[3];
        RectTransform contenuCompetition;
        const int NombreCompetences = 3;

        RectTransform racine;
        TMP_Text titre, message, fatigueValeur;
        readonly TMP_Text[] valeurs = new TMP_Text[4];
        readonly Image[] remplissages = new Image[4];
        Image remplissageFatigue;
        readonly RectTransform[] lignes = new RectTransform[NombreCompetences];
        readonly Image[] fonds = new Image[NombreCompetences];
        readonly TMP_Text[] noms = new TMP_Text[NombreCompetences], pourcents = new TMP_Text[NombreCompetences];
        readonly Image[] niveaux = new Image[NombreCompetences];
        readonly TMP_Text[] degres = new TMP_Text[NombreCompetences];

        Cheval cheval;
        BoxCheval box;
        IEnclos rond;
        Pancarte fiche;
        Mains mains;
        Camera camera;
        float finMessage;
        int frameOuverture;

        // Le choix du cheval (pancarte du rond, plusieurs chevaux dedans) : leurs noms, une ligne chacun, qui se cliquent.
        const int ChoixMax = 8;
        RectTransform choix;
        readonly RectTransform[] lignesChoix = new RectTransform[ChoixMax];
        readonly Image[] fondsChoix = new Image[ChoixMax];
        readonly TMP_Text[] nomsChoix = new TMP_Text[ChoixMax];
        readonly System.Collections.Generic.List<Cheval> aChoisir = new System.Collections.Generic.List<Cheval>();
        TMP_Text texteSource;

        bool ChoixOuvert => choix && choix.gameObject.activeSelf;
        public bool EstOuverte => (racine && racine.gameObject.activeSelf) || ChoixOuvert;

        // La pancarte du rond : un seul cheval dedans, sa fiche tout de suite ; plusieurs, d'abord le choix (leurs noms).
        public void MontrerRond(System.Collections.Generic.List<Cheval> chevaux, IEnclos leRond, Pancarte pancarte, TMP_Text texte)
        {
            if (chevaux.Count == 1)
            {
                Montrer(chevaux[0], null, pancarte, texte, leRond);
                return;
            }
            if (!choix) ConstruireChoix(texte);
            texteSource = texte;
            rond = leRond;
            box = null;
            fiche = pancarte;
            cheval = null;
            if (!mains) mains = FindAnyObjectByType<Mains>();
            camera = mains && mains.CameraJoueur ? mains.CameraJoueur.GetComponent<Camera>() : Camera.main;
            aChoisir.Clear();
            aChoisir.AddRange(chevaux);
            texte.gameObject.SetActive(false);
            if (racine) racine.gameObject.SetActive(false);
            choix.gameObject.SetActive(true);
            for (int i = 0; i < ChoixMax; i++)
            {
                bool la = i < aChoisir.Count;
                lignesChoix[i].gameObject.SetActive(la);
                if (la) nomsChoix[i].text = string.IsNullOrEmpty(aChoisir[i].Nom) ? $"Cheval {i + 1}" : aChoisir[i].Nom;
            }
            frameOuverture = Time.frameCount;
            Souris(true);
        }

        void ConstruireChoix(TMP_Text texte)
        {
            var haut = new Vector2(0.5f, 1f);
            var gauche = new Vector2(0f, 1f);
            choix = FabriqueUI.Rect("ChoixCheval", texte.transform.parent);
            FabriqueUI.Etirer(choix);
            Ecrire("Titre", choix, haut, new Vector2(0f, -8f), new Vector2(284f, 30f), 24, TextAnchor.UpperCenter, Encre, true).text = "Chevaux";
            var trait = FabriqueUI.Panneau(choix, "Soulignement", EncreClaire);
            FabriqueUI.Placer(trait.rectTransform, haut, new Vector2(0f, -42f), new Vector2(272f, 2f));
            for (int i = 0; i < ChoixMax; i++)
            {
                var fond = FabriqueUI.Panneau(choix, $"Cheval{i}", new Color(0.14f, 0.08f, 0.03f, 0.1f));
                FabriqueUI.Placer(fond.rectTransform, haut, new Vector2(0f, -52f - 36f * i), new Vector2(Largeur - 28f, 32f));
                fondsChoix[i] = fond;
                lignesChoix[i] = fond.rectTransform;
                nomsChoix[i] = Ecrire("Nom", fond.transform, gauche, new Vector2(12f, 0f), new Vector2(Largeur - 52f, 32f), 18, TextAnchor.MiddleLeft, Encre, true);
            }
            choix.gameObject.SetActive(false);
        }

        // Le choix : la ligne survolée s'éclaire ; un clic ouvre la fiche de ce cheval.
        void SuivreChoix()
        {
            int survole = -1;
            for (int i = 0; i < aChoisir.Count && i < ChoixMax; i++)
            {
                bool dessus = aChoisir[i] && SousLaSouris(lignesChoix[i]);
                if (dessus) survole = i;
                fondsChoix[i].color = new Color(0.14f, 0.08f, 0.03f, dessus ? 0.26f : 0.1f);
            }
            var souris = Mouse.current;
            if (survole < 0 || souris == null || !souris.leftButton.wasPressedThisFrame) return;
            choix.gameObject.SetActive(false);
            Montrer(aChoisir[survole], null, fiche, texteSource, rond);
        }

        // Montre la fiche de ce cheval à la place du texte de la pancarte ; la souris est libérée et la planche recentrée. `leRond` : ouverte depuis la pancarte
        // du rond (elle se raccroche si le cheval en sort), sinon depuis le box.
        public void Montrer(Cheval source, BoxCheval boite, Pancarte pancarte, TMP_Text texte, IEnclos leRond = null)
        {
            if (!racine) Construire(texte);
            if (choix) choix.gameObject.SetActive(false);
            cheval = source;
            box = boite;
            rond = leRond;
            fiche = pancarte;
            if (!mains) mains = FindAnyObjectByType<Mains>();
            camera = mains && mains.CameraJoueur ? mains.CameraJoueur.GetComponent<Camera>() : Camera.main;
            message.text = "";
            finMessage = 0f;
            texte.gameObject.SetActive(false);
            racine.gameObject.SetActive(true);
            frameOuverture = Time.frameCount;
            Souris(true);
            Rafraichir();
        }

        public void Cacher(TMP_Text texte)
        {
            bool ouverte = EstOuverte;
            if (racine) racine.gameObject.SetActive(false);
            if (choix) choix.gameObject.SetActive(false);
            if (texte) texte.gameObject.SetActive(true);
            if (ouverte) Souris(false);
            cheval = null;
            aChoisir.Clear();
        }

        // La souris libre pendant qu'on lit (le regard est figé) ; à la fin, elle est reverrouillée (FicheCheval la reverrouille encore quelques images).
        void Souris(bool libre)
        {
            if (!mains) return;
            // Le regard est libéré par FicheCheval, une fois la caméra revenue.
            if (libre) mains.Joueur.RegardBloque = true;
            Cursor.lockState = libre ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = libre;
        }

        // ───── Le dessin ─────

        TMP_Text Ecrire(string nom, Transform parent, Vector2 ancre, Vector2 position, Vector2 taille, int corps, TextAnchor alignement, Color couleur, bool gras = false)
        {
            var texte = FabriqueUI.Texte(parent, nom, "", corps, alignement, couleur);
            FabriqueUI.Placer(texte.rectTransform, ancre, position, taille);
            texte.textWrappingMode = TextWrappingModes.NoWrap;
            if (gras) texte.fontStyle = FontStyles.Bold;
            return texte;
        }

        // Une barre : un fond sombre et un remplissage dont la largeur est réglée par « Remplir ».
        Image Barre(string nom, Transform parent, Vector2 ancre, Vector2 position, Vector2 taille)
        {
            var fond = FabriqueUI.Panneau(parent, nom, new Color(0.14f, 0.08f, 0.03f, 0.2f));
            FabriqueUI.Placer(fond.rectTransform, ancre, position, taille);
            var rempli = FabriqueUI.Panneau(fond.transform, "Remplissage", Vert);
            rempli.rectTransform.anchorMin = Vector2.zero;
            rempli.rectTransform.anchorMax = new Vector2(0f, 1f);
            rempli.rectTransform.offsetMin = rempli.rectTransform.offsetMax = Vector2.zero;
            return rempli;
        }

        static void Remplir(Image rempli, float part, Color couleur)
        {
            rempli.color = couleur;
            rempli.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(part), 1f);
            rempli.rectTransform.offsetMin = rempli.rectTransform.offsetMax = Vector2.zero;
        }

        void Construire(TMP_Text texte)
        {
            var haut = new Vector2(0.5f, 1f);
            var gauche = new Vector2(0f, 1f);
            racine = FabriqueUI.Rect("FicheCheval", texte.transform.parent);
            FabriqueUI.Etirer(racine);

            titre = Ecrire("Titre", racine, haut, new Vector2(0f, -8f), new Vector2(284f, 30f), 24, TextAnchor.UpperCenter, Encre, true);

            // Les soins : une jauge par ligne (le nom, la barre, la valeur). Serrées (17 au lieu de 22) pour laisser la place aux deux sections.
            const float PasJauge = 17f;
            for (int i = 0; i < 4; i++)
            {
                float y = 38f + PasJauge * i;
                Ecrire($"Nom{i}", racine, gauche, new Vector2(18f, -y), new Vector2(84f, PasJauge), 14, TextAnchor.MiddleLeft, Encre, true).text = NomsJauges[i];
                remplissages[i] = Barre($"Jauge{i}", racine, gauche, new Vector2(104f, -y - 4f), new Vector2(138f, 9f));
                valeurs[i] = Ecrire($"Valeur{i}", racine, gauche, new Vector2(246f, -y), new Vector2(40f, PasJauge), 14, TextAnchor.MiddleRight, Encre, true);
            }
            float yFatigue = 38f + PasJauge * 4f;
            Ecrire("NomFatigue", racine, gauche, new Vector2(18f, -yFatigue), new Vector2(84f, PasJauge), 14, TextAnchor.MiddleLeft, Encre, true).text = "Fatigue";
            remplissageFatigue = Barre("JaugeFatigue", racine, gauche, new Vector2(104f, -yFatigue - 4f), new Vector2(138f, 9f));
            fatigueValeur = Ecrire("ValeurFatigue", racine, gauche, new Vector2(246f, -yFatigue), new Vector2(40f, PasJauge), 14, TextAnchor.MiddleRight, Encre, true);

            // La section ÉDUCATION : ses onglets (Compétition se clique ; les autres arrivent plus tard).
            float yEducation = Section("Education", "ÉDUCATION", 126f);
            float[] largeursOnglets = { 86f, 78f, 100f };
            float xOnglet = 12f;
            for (int i = 0; i < NomsOnglets.Length; i++)
            {
                var onglet = FabriqueUI.Panneau(racine, $"Onglet{i}", new Color(0.14f, 0.08f, 0.03f, 0.1f));
                FabriqueUI.Placer(onglet.rectTransform, gauche, new Vector2(xOnglet, -yEducation), new Vector2(largeursOnglets[i], 20f));
                var nom = Ecrire("Nom", onglet.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(largeursOnglets[i], 20f), 10, TextAnchor.MiddleCenter, EncreClaire, true);
                nom.text = NomsOnglets[i];
                fondsOnglets[i] = onglet;
                nomsOnglets[i] = nom;
                xOnglet += largeursOnglets[i] + 3f;
            }
            contenuCompetition = FabriqueUI.Rect("Competition", racine);
            FabriqueUI.Etirer(contenuCompetition);

            // Les compétences de l'onglet Compétition : une grande ligne chacune (le nom et le niveau en % sur la première, la barre, puis le degré en mots) qui se clique.
            // Rien ne se chevauche : chaque texte a sa ligne.
            float yLigne = yEducation + 26f;
            for (int i = 0; i < NombreCompetences; i++)
            {
                const float HauteurLigne = 46f;
                var fond = FabriqueUI.Panneau(contenuCompetition, $"Competence{i}", new Color(0.14f, 0.08f, 0.03f, 0.1f));
                FabriqueUI.Placer(fond.rectTransform, haut, new Vector2(0f, -yLigne), new Vector2(Largeur - 28f, HauteurLigne));
                fonds[i] = fond;
                lignes[i] = fond.rectTransform;
                noms[i] = Ecrire("Nom", fond.transform, gauche, new Vector2(10f, -1f), new Vector2(170f, 20f), 16, TextAnchor.MiddleLeft, Encre, true);
                pourcents[i] = Ecrire("Pourcent", fond.transform, new Vector2(1f, 1f), new Vector2(-10f, -1f), new Vector2(90f, 20f), 15, TextAnchor.MiddleRight, Encre, true);
                niveaux[i] = Barre("Niveau", fond.transform, gauche, new Vector2(10f, -22f), new Vector2(Largeur - 48f, 6f));
                degres[i] = Ecrire("Degre", fond.transform, gauche, new Vector2(10f, -29f), new Vector2(Largeur - 48f, 15f), 11, TextAnchor.MiddleLeft, Encre, true);
                yLigne += HauteurLigne + 3f;
            }

            message = Ecrire("Message", racine, haut, new Vector2(0f, -Mathf.Max(yLigne + 2f, 396f)), new Vector2(288f, 18f), 12, TextAnchor.UpperCenter, Encre, true);
        }

        // Le titre souligné d'une section, à cette hauteur ; rend la hauteur où commence son contenu.
        float Section(string nom, string titreSection, float y)
        {
            var haut = new Vector2(0.5f, 1f);
            var trait = FabriqueUI.Panneau(racine, "Soulignement" + nom, EncreClaire);
            FabriqueUI.Placer(trait.rectTransform, haut, new Vector2(0f, -y), new Vector2(272f, 2f));
            Ecrire("Categorie" + nom, racine, haut, new Vector2(0f, -y - 2f), new Vector2(284f, 20f), 16, TextAnchor.UpperCenter, Encre, true).text = titreSection;
            return y + 24f;
        }

        // ───── La vie de la fiche ─────

        static Color CouleurJauge(float valeur) => valeur <= 20f ? Rouge : valeur <= 50f ? Orange : Vert;

        // Où en est l'éducation, en mots : on voit tout de suite si le cheval est novice, en progrès ou maître.
        static string Degre(float niveau, bool acquise) => acquise ? "maîtrisé" : niveau < 25f ? "maladroit" : "en progrès";

        void Update()
        {
            if (!EstOuverte) return;
            var clavier = Keyboard.current;
            if (Time.frameCount != frameOuverture && clavier != null && (clavier.eKey.wasPressedThisFrame || clavier.escapeKey.wasPressedThisFrame))
            {
                if (fiche) fiche.Remettre();
                return;
            }
            if (ChoixOuvert)
            {
                SuivreChoix();
                return;
            }
            // Le cheval est parti du box ou du rond (ou monté) : la fiche se raccroche.
            if (!cheval || cheval.EnSelle || (box && !box.Contient(cheval.transform.position)) || (rond != null && !rond.Contient(cheval.transform.position)))
            {
                if (fiche) fiche.Remettre();
                return;
            }
            Rafraichir();
            Cliquer();
        }

        void Rafraichir()
        {
            var education = cheval.GetComponent<EducationCheval>();
            titre.text = education && education.EstDeCompetition ? "Cheval de compétition" : "Cheval";
            float[] soins = { cheval.Soif, cheval.Faim, cheval.Sante, cheval.Proprete };
            for (int i = 0; i < 4; i++)
            {
                Remplir(remplissages[i], soins[i] / 100f, CouleurJauge(soins[i]));
                valeurs[i].text = soins[i].ToString("0");
            }
            float fatigue = education ? education.Fatigue : 0f;
            Remplir(remplissageFatigue, fatigue / 100f, CouleurJauge(100f - fatigue));
            fatigueValeur.text = fatigue.ToString("0");

            // Les onglets : l'ouvert en encre pleine ; ceux qui ne s'ouvrent pas encore, pâles.
            for (int i = 0; i < NomsOnglets.Length; i++)
            {
                bool ouvert = i == ongletOuvert;
                bool dessus = OngletOuvrable(i) && !ouvert && SousLaSouris(fondsOnglets[i].rectTransform);
                fondsOnglets[i].color = ouvert ? Encre : new Color(0.14f, 0.08f, 0.03f, dessus ? 0.26f : OngletOuvrable(i) ? 0.14f : 0.06f);
                nomsOnglets[i].color = ouvert ? new Color(0.97f, 0.93f, 0.82f) : OngletOuvrable(i) ? Encre : EncreClaire;
            }
            contenuCompetition.gameObject.SetActive(ongletOuvert == OngletCompetition);
            for (int i = 0; i < NombreCompetences; i++)
            {
                var c = (CompetenceCompetition)i;
                noms[i].text = EducationCheval.Nom(c);
                float niveau = education ? education.Niveau(c) : 0f;
                bool acquise = education && education.Acquise(c);
                bool enSeance = education && education.EnSeancePour(c);
                noms[i].color = Encre;
                pourcents[i].color = Encre;
                pourcents[i].text = $"{niveau:0} %";
                degres[i].color = enSeance ? Alerte : Encre;
                degres[i].text = enSeance ? $"Séance en cours : manche {education.Essais + 1}/{education.EssaisParSeance}" : Degre(niveau, acquise);
                Remplir(niveaux[i], niveau / 100f, acquise ? Or : Vert);
                bool dessus = SousLaSouris(lignes[i]);
                fonds[i].color = new Color(0.14f, 0.08f, 0.03f, dessus ? 0.26f : 0.1f);
            }
            // Un message (un refus) s'efface après son temps ; sinon rien n'est écrit (aucune aide à l'écran : la ligne survolée s'éclaire, c'est tout).
            if (finMessage > 0f && Time.time >= finMessage)
            {
                message.text = "";
                finMessage = 0f;
            }
        }

        bool SousLaSouris(RectTransform rect)
        {
            var souris = Mouse.current;
            return souris != null && camera && RectTransformUtility.RectangleContainsScreenPoint(rect, souris.position.ReadValue(), camera);
        }

        void Cliquer()
        {
            var souris = Mouse.current;
            if (souris == null || !souris.leftButton.wasPressedThisFrame) return;
            for (int i = 0; i < NomsOnglets.Length; i++)
                if (OngletOuvrable(i) && SousLaSouris(fondsOnglets[i].rectTransform)) { ongletOuvert = i; return; }
            if (ongletOuvert == OngletCompetition)
                for (int i = 0; i < NombreCompetences; i++)
                    if (SousLaSouris(lignes[i])) Choisir((CompetenceCompetition)i);
        }

        void Dire(string texte, float duree)
        {
            message.color = Alerte;
            message.text = texte;
            finMessage = Time.time + duree;
        }

        // Lancer une séance (la fiche se raccroche : on peut monter), ou abandonner celle qui est en cours.
        void Choisir(CompetenceCompetition c)
        {
            var education = cheval.GetComponent<EducationCheval>();
            if (!education) education = cheval.gameObject.AddComponent<EducationCheval>();
            if (education.EnSeancePour(c))
            {
                education.AnnulerSeance();
                Dire("Séance abandonnée", 3f);
                return;
            }
            if (!education.DemarrerSeance(c, out string refus))
            {
                Dire(refus, 4f);
                return;
            }
            // La séance s'écrit en objectif, à gauche (EducationCheval) : plus de phrase d'aide (« Monte le cheval et rends-toi sur la piste… »).
            if (fiche) fiche.Remettre();
        }
    }
}

using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Ranch
{
    // La fiche d'un cheval écrite sur la pancarte tenue en main (voir FichePancarte, FicheCheval) : ses soins en petites jauges, sa fatigue, puis deux
    // sections (Benjamin, 2026-10-29) : ÉLEVAGE, les compétences de base (Mener, Obéissance, Saut ; elle se remplira au fur et à mesure), et ÉDUCATION, avec
    // ses onglets (Compétition, et plus tard Particulier et Centre équestre) et, pour l'onglet ouvert, le niveau de chaque compétition, une ligne chacune.
    // La souris est libre : une ligne qui a son mini-jeu se survole et se clique pour préparer sa séance (ou l'abandonner) : Mener (SeanceMener, dans le
    // rond) et l'arrêt glissé ; ce qui n'existe pas encore est grisé. [E] ou Échap raccroche la pancarte.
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
        static readonly string[] NomsOnglets = { "Compétition", "Particulier", "Centre équestre", "Amélioration" };
        // Les onglets qui s'ouvrent (les autres arrivent plus tard) ; Amélioration (2026-10-30) : amener le cheval au max de ses capacités (le saut).
        const int OngletCompetition = 0, OngletAmelioration = 3;
        static bool OngletOuvrable(int i) => i == OngletCompetition || i == OngletAmelioration;
        int ongletOuvert = OngletCompetition;
        readonly Image[] fondsOnglets = new Image[4];
        readonly TMP_Text[] nomsOnglets = new TMP_Text[4];
        RectTransform contenuCompetition, contenuAmelioration;
        // La ligne de l'amélioration du saut (onglet Amélioration).
        RectTransform ligneSautMax;
        Image fondSautMax, niveauSautMax;
        TMP_Text pourcentSautMax, degreSautMax;
        // Les compétences qu'on peut déjà travailler (les autres arrivent un exercice à la fois).
        static bool Disponible(CompetenceCompetition c) => c == CompetenceCompetition.ArretGlisse;
        // La section ÉLEVAGE, dans l'ordre de la planche ; seule Mener a sa séance (les autres montent en selle, en sautant).
        static readonly CompetenceDeBase[] OrdreElevage = { CompetenceDeBase.Mener, CompetenceDeBase.Obeissance, CompetenceDeBase.Saut };
        // Les trois ont leur séance : Mener et Obéissance au rond, Saut à la carrière (2026-10-30).
        static bool ASeance(CompetenceDeBase c) => true;

        readonly RectTransform[] lignesElevage = new RectTransform[3];
        readonly Image[] fondsElevage = new Image[3], niveauxElevage = new Image[3];
        readonly TMP_Text[] nomsElevage = new TMP_Text[3], pourcentsElevage = new TMP_Text[3];

        RectTransform racine;
        TMP_Text titre, message, fatigueValeur;
        readonly TMP_Text[] valeurs = new TMP_Text[4];
        readonly Image[] remplissages = new Image[4];
        Image remplissageFatigue;
        readonly RectTransform[] lignes = new RectTransform[4];
        readonly Image[] fonds = new Image[4];
        readonly TMP_Text[] noms = new TMP_Text[4], pourcents = new TMP_Text[4];
        readonly Image[] niveaux = new Image[4];
        readonly TMP_Text[] degres = new TMP_Text[4];
        Image nonEleve;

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

            // La section ÉLEVAGE : les compétences de base, une petite ligne chacune (le nom, la barre, le %) ; celle qui a sa séance (Mener) se clique.
            float yElevage = Section("Elevage", "ÉLEVAGE", 126f);
            for (int i = 0; i < OrdreElevage.Length; i++)
            {
                var fond = FabriqueUI.Panneau(racine, $"Base{i}", new Color(0.14f, 0.08f, 0.03f, 0.1f));
                FabriqueUI.Placer(fond.rectTransform, haut, new Vector2(0f, -yElevage), new Vector2(Largeur - 28f, 22f));
                fondsElevage[i] = fond;
                lignesElevage[i] = fond.rectTransform;
                nomsElevage[i] = Ecrire("Nom", fond.transform, gauche, new Vector2(10f, 0f), new Vector2(110f, 22f), 15, TextAnchor.MiddleLeft, Encre, true);
                // La barre un peu plus courte : le % et le temps d'attente tiennent côte à côte à droite.
                niveauxElevage[i] = Barre("Niveau", fond.transform, gauche, new Vector2(116f, -8f), new Vector2(56f, 7f));
                pourcentsElevage[i] = Ecrire("Pourcent", fond.transform, new Vector2(1f, 1f), new Vector2(-8f, 0f), new Vector2(92f, 22f), 13, TextAnchor.MiddleRight, Encre, true);
                yElevage += 24f;
            }

            // La section ÉDUCATION : ses onglets (Compétition et Amélioration se cliquent ; les autres arrivent plus tard).
            float yEducation = Section("Education", "ÉDUCATION", yElevage + 4f);
            float[] largeursOnglets = { 66f, 58f, 76f, 70f };
            float xOnglet = 12f;
            for (int i = 0; i < 4; i++)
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
            contenuAmelioration = FabriqueUI.Rect("Amelioration", racine);
            FabriqueUI.Etirer(contenuAmelioration);

            // L'onglet Amélioration : le saut (son % vers sa hauteur max), une grande ligne qui se clique (sa séance : SeanceAmeliorationSaut, à la carrière).
            {
                float y = yEducation + 26f;
                fondSautMax = FabriqueUI.Panneau(contenuAmelioration, "SautMax", new Color(0.14f, 0.08f, 0.03f, 0.1f));
                FabriqueUI.Placer(fondSautMax.rectTransform, haut, new Vector2(0f, -y), new Vector2(Largeur - 28f, 46f));
                ligneSautMax = fondSautMax.rectTransform;
                Ecrire("Nom", fondSautMax.transform, gauche, new Vector2(10f, -1f), new Vector2(170f, 20f), 16, TextAnchor.MiddleLeft, Encre, true).text = EducationCheval.Nom(Amelioration.Saut);
                pourcentSautMax = Ecrire("Pourcent", fondSautMax.transform, new Vector2(1f, 1f), new Vector2(-10f, -1f), new Vector2(110f, 20f), 15, TextAnchor.MiddleRight, Encre, true);
                niveauSautMax = Barre("Niveau", fondSautMax.transform, gauche, new Vector2(10f, -22f), new Vector2(Largeur - 48f, 6f));
                degreSautMax = Ecrire("Degre", fondSautMax.transform, gauche, new Vector2(10f, -29f), new Vector2(Largeur - 48f, 15f), 11, TextAnchor.MiddleLeft, Encre, true);
            }

            // Les quatre compétences de l'onglet Compétition : celle qui existe est une grande ligne (le nom et le niveau en % sur la première, la barre, puis le
            // degré en mots) qui se clique ; les autres, de petites lignes grisées. Rien ne se chevauche : chaque texte a sa ligne.
            float yLigne = yEducation + 26f;
            for (int i = 0; i < 4; i++)
            {
                bool existe = Disponible((CompetenceCompetition)i);
                float hauteurLigne = existe ? 46f : 20f;
                var fond = FabriqueUI.Panneau(contenuCompetition, $"Competence{i}", new Color(0.14f, 0.08f, 0.03f, 0.1f));
                FabriqueUI.Placer(fond.rectTransform, haut, new Vector2(0f, -yLigne), new Vector2(Largeur - 28f, hauteurLigne));
                fonds[i] = fond;
                lignes[i] = fond.rectTransform;
                noms[i] = Ecrire("Nom", fond.transform, gauche, new Vector2(10f, existe ? -1f : 0f), new Vector2(existe ? 170f : 150f, existe ? 20f : hauteurLigne), existe ? 16 : 13, TextAnchor.MiddleLeft, Encre, true);
                pourcents[i] = Ecrire("Pourcent", fond.transform, new Vector2(1f, 1f), new Vector2(-10f, existe ? -1f : 0f), new Vector2(existe ? 90f : 100f, existe ? 20f : hauteurLigne), existe ? 15 : 12, TextAnchor.MiddleRight, Encre, true);
                if (existe)
                {
                    niveaux[i] = Barre("Niveau", fond.transform, gauche, new Vector2(10f, -22f), new Vector2(Largeur - 48f, 6f));
                    degres[i] = Ecrire("Degre", fond.transform, gauche, new Vector2(10f, -29f), new Vector2(Largeur - 48f, 15f), 11, TextAnchor.MiddleLeft, Encre, true);
                }
                yLigne += hauteurLigne + 3f;
            }

            // Pas élevé : une zone grise sur toute l'ÉDUCATION (onglets et compétences), « Cheval non élevé » au milieu (Benjamin, 2026-10-30).
            nonEleve = FabriqueUI.Panneau(racine, "NonEleve", new Color(0.35f, 0.33f, 0.3f, 0.72f));
            FabriqueUI.Placer(nonEleve.rectTransform, haut, new Vector2(0f, -(yEducation - 3f)), new Vector2(Largeur - 20f, yLigne - yEducation + 3f));
            var texteNonEleve = Ecrire("Texte", nonEleve.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(Largeur - 20f, 30f), 18, TextAnchor.MiddleCenter, new Color(0.97f, 0.93f, 0.82f), true);
            texteNonEleve.text = "Cheval non élevé";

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

            // ÉLEVAGE : le niveau de chaque compétence de base ; celle qui a sa séance dit si elle est prête (elle démarre dans le rond) ou en cours.
            for (int i = 0; i < OrdreElevage.Length; i++)
            {
                var c = OrdreElevage[i];
                float niveau = education ? education.Niveau(c) : 0f;
                bool acquise = education && education.Acquise(c);
                var seance = SeanceElevage.De(cheval, c);
                bool sienne = ASeance(c) && seance;
                // Après une séance réussie, le temps avant de pouvoir recommencer (minutes:secondes, en couleur) à côté du % (Benjamin, 2026-10-30).
                float attente = education ? education.AttenteRestante(c) : 0f;
                // À 100 % : « acquis », et elle ne se travaille plus (Benjamin, 2026-10-30). Le Saut : seulement après Mener et Obéissance à 100 % (grisé avant).
                bool finie = niveau >= 100f;
                bool bloquee = c == CompetenceDeBase.Saut && !SeanceSaut.PrerequisSaut(cheval);
                bool cliquable = ASeance(c) && !finie && !bloquee && attente <= 0f;
                nomsElevage[i].text = EducationCheval.Nom(c);
                nomsElevage[i].color = bloquee ? EncreClaire : Encre;
                pourcentsElevage[i].color = sienne ? Alerte : finie ? Or : bloquee ? EncreClaire : Encre;
                pourcentsElevage[i].text = sienne ? (seance.EnAttente ? "prête" : "en cours")
                    : finie ? "acquis"
                    : attente > 0f ? $"{niveau:0} %  <color=#{ColorUtility.ToHtmlStringRGB(Alerte)}>{Duree(attente)}</color>" : $"{niveau:0} %";
                Remplir(niveauxElevage[i], niveau / 100f, acquise ? Or : Vert);
                bool dessus = cliquable && SousLaSouris(lignesElevage[i]);
                fondsElevage[i].color = new Color(0.14f, 0.08f, 0.03f, dessus ? 0.26f : cliquable ? 0.1f : 0.05f);
            }

            bool eleve = education && education.Eleve;
            nonEleve.gameObject.SetActive(!eleve);

            // Les onglets : l'ouvert en encre pleine ; ceux qui ne s'ouvrent pas encore, pâles.
            for (int i = 0; i < 4; i++)
            {
                bool ouvert = i == ongletOuvert;
                bool dessus = eleve && OngletOuvrable(i) && !ouvert && SousLaSouris(fondsOnglets[i].rectTransform);
                fondsOnglets[i].color = ouvert ? Encre : new Color(0.14f, 0.08f, 0.03f, dessus ? 0.26f : OngletOuvrable(i) ? 0.14f : 0.06f);
                nomsOnglets[i].color = ouvert ? new Color(0.97f, 0.93f, 0.82f) : OngletOuvrable(i) ? Encre : EncreClaire;
            }
            contenuCompetition.gameObject.SetActive(ongletOuvert == OngletCompetition);
            contenuAmelioration.gameObject.SetActive(ongletOuvert == OngletAmelioration);
            if (ongletOuvert == OngletAmelioration) RafraichirAmelioration(education, eleve);
            for (int i = 0; i < 4; i++)
            {
                var c = (CompetenceCompetition)i;
                noms[i].text = EducationCheval.Nom(c);
                if (!Disponible(c))
                {
                    pourcents[i].text = "bientôt";
                    pourcents[i].color = EncreClaire;
                    noms[i].color = EncreClaire;
                    fonds[i].color = new Color(0.14f, 0.08f, 0.03f, 0.04f);
                    continue;
                }
                float niveau = education ? education.Niveau(c) : 0f;
                bool acquise = education && education.Acquise(c);
                bool enSeance = education && education.EnSeancePour(c);
                noms[i].color = Encre;
                pourcents[i].color = Encre;
                pourcents[i].text = $"{niveau:0} %";
                degres[i].color = enSeance ? Alerte : Encre;
                degres[i].text = enSeance ? $"Séance en cours : manche {education.Essais + 1}/{education.EssaisParSeance}" : Degre(niveau, acquise);
                Remplir(niveaux[i], niveau / 100f, acquise ? Or : Vert);
                bool dessus = eleve && SousLaSouris(lignes[i]);
                fonds[i].color = new Color(0.14f, 0.08f, 0.03f, dessus ? 0.26f : 0.1f);
            }
            // Un message (un refus) s'efface après son temps ; sinon rien n'est écrit (aucune aide à l'écran : la ligne survolée s'éclaire, c'est tout).
            if (finMessage > 0f && Time.time >= finMessage)
            {
                message.text = "";
                finMessage = 0f;
            }
        }

        // L'onglet Amélioration : le saut, en % vers sa hauteur max ; dessous, la barre qu'il passe et son max (en m). Grisé tant que le Saut n'est pas acquis.
        void RafraichirAmelioration(EducationCheval education, bool eleve)
        {
            float niveau = education ? education.Niveau(Amelioration.Saut) : 0f;
            float attente = education ? education.AttenteRestante(Amelioration.Saut) : 0f;
            bool bloquee = !education || education.Niveau(CompetenceDeBase.Saut) < 100f;
            bool auMax = niveau >= 100f;
            var seance = SeanceElevage.Courante as SeanceAmeliorationSaut;
            bool sienne = seance && seance.Cheval == cheval;
            bool cliquable = eleve && !bloquee && !auMax && attente <= 0f;
            pourcentSautMax.color = sienne ? Alerte : auMax ? Or : bloquee ? EncreClaire : Encre;
            pourcentSautMax.text = sienne ? (seance.EnAttente ? "prête" : "en cours")
                : auMax ? "max"
                : attente > 0f ? $"{niveau:0} %  <color=#{ColorUtility.ToHtmlStringRGB(Alerte)}>{Duree(attente)}</color>" : $"{niveau:0} %";
            Remplir(niveauSautMax, niveau / 100f, auMax ? Or : Vert);
            degreSautMax.color = bloquee ? EncreClaire : Encre;
            degreSautMax.text = $"{cheval.BarreA(niveau):0.00} m  /  max {cheval.HauteurBarreMax:0.00} m".Replace('.', ',');
            bool dessus = (cliquable || sienne) && SousLaSouris(ligneSautMax);
            fondSautMax.color = new Color(0.14f, 0.08f, 0.03f, dessus ? 0.26f : cliquable ? 0.1f : 0.05f);
        }

        // Des minutes en « m:ss » (arrondi à la seconde au-dessus : jamais « 0:00 » tant qu'il reste du temps).
        static string Duree(float minutes)
        {
            int secondes = Mathf.CeilToInt(minutes * 60f);
            return $"{secondes / 60}:{secondes % 60:00}";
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
            var educationClic = cheval.GetComponent<EducationCheval>();
            // Pas élevé : l'ÉDUCATION est grisée, elle ne se clique pas.
            if (educationClic && educationClic.Eleve)
            {
                for (int i = 0; i < 4; i++)
                    if (OngletOuvrable(i) && SousLaSouris(fondsOnglets[i].rectTransform)) { ongletOuvert = i; return; }
                if (ongletOuvert == OngletCompetition)
                    for (int i = 0; i < 4; i++)
                        if (Disponible((CompetenceCompetition)i) && SousLaSouris(lignes[i])) Choisir((CompetenceCompetition)i);
                if (ongletOuvert == OngletAmelioration && SousLaSouris(ligneSautMax)) ChoisirAmelioration(educationClic);
            }
            for (int i = 0; i < OrdreElevage.Length; i++)
                if (ASeance(OrdreElevage[i]) && SousLaSouris(lignesElevage[i]))
                {
                    // Il se repose (le temps s'affiche sur la ligne) : le clic ne fait rien, sauf abandonner une séance déjà préparée.
                    var c = OrdreElevage[i];
                    if (!SeanceElevage.De(cheval, c) && educationClic && (educationClic.AttenteRestante(c) > 0f || educationClic.Niveau(c) >= 100f)) continue;
                    if (c == CompetenceDeBase.Saut && !SeanceElevage.De(cheval, c) && !SeanceSaut.PrerequisSaut(cheval)) { Dire("Il faut d'abord Mener et Obéissance", 3f); continue; }
                    ChoisirSeance(c);
                }
        }

        // L'amélioration du saut (SeanceAmeliorationSaut, à la carrière) : la préparer, ou abandonner la sienne.
        void ChoisirAmelioration(EducationCheval education)
        {
            if (SeanceElevage.Courante is SeanceAmeliorationSaut sienne && sienne.Cheval == cheval)
            {
                sienne.Abandonner();
                Dire("Séance abandonnée", 3f);
                return;
            }
            if (SeanceElevage.Courante) { Dire("Une séance est en cours", 3f); return; }
            if (education.Niveau(CompetenceDeBase.Saut) < 100f) { Dire("Il faut d'abord le Saut", 3f); return; }
            if (education.Niveau(Amelioration.Saut) >= 100f || education.AttenteRestante(Amelioration.Saut) > 0f) return;
            if (SeanceAmeliorationSaut.Preparer(cheval, mains) && fiche) fiche.Remettre();
        }

        // Une compétence d'élevage (Mener : SeanceMener ; Obéissance : SeanceSelle) : préparer sa séance (la fiche se raccroche ; elle démarre quand le joueur mène
        // le cheval à la longe dans le rond), ou abandonner la sienne.
        void ChoisirSeance(CompetenceDeBase c)
        {
            var sienne = SeanceElevage.De(cheval, c);
            if (sienne)
            {
                sienne.Abandonner();
                Dire("Séance abandonnée", 3f);
                return;
            }
            if (SeanceElevage.Courante)
            {
                Dire("Une séance est en cours", 3f);
                return;
            }
            if (c == CompetenceDeBase.Obeissance) SeanceSelle.Preparer(cheval, mains);
            else if (c == CompetenceDeBase.Saut) SeanceSaut.Preparer(cheval, mains);
            else SeanceMener.Preparer(cheval, mains);
            if (fiche) fiche.Remettre();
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

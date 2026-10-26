using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Ranch
{
    // La fiche d'un cheval écrite sur la pancarte tenue en main (voir FichePancarte, FicheCheval) : ses soins en petites jauges, sa fatigue, puis la
    // catégorie ÉLEVAGE, avec ses onglets (Compétition, et plus tard Particulier et Centre équestre) et, pour l'onglet ouvert, le niveau de chaque
    // compétition, une ligne chacune. La souris est libre : la ligne de l'arrêt glissé se survole et se clique pour lancer une séance d'éducation (ou
    // l'abandonner) ; ce qui n'existe pas encore est grisé. [E] ou Échap raccroche la pancarte.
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
        // Les compétences qu'on peut déjà travailler (les autres arrivent un exercice à la fois).
        static bool Disponible(CompetenceCompetition c) => c == CompetenceCompetition.ArretGlisse;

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

        Cheval cheval;
        BoxCheval box;
        FicheCheval fiche;
        Mains mains;
        Camera camera;
        float finMessage;
        int frameOuverture;

        public bool EstOuverte => racine && racine.gameObject.activeSelf;

        // Montre la fiche de ce cheval à la place du texte de la pancarte ; la souris est libérée et la planche recentrée.
        public void Montrer(Cheval source, BoxCheval boite, FicheCheval pancarte, TMP_Text texte)
        {
            if (!racine) Construire(texte);
            cheval = source;
            box = boite;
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
            if (racine) racine.gameObject.SetActive(false);
            if (texte) texte.gameObject.SetActive(true);
            if (cheval) Souris(false);
            cheval = null;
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

            // Les soins : une jauge par ligne (le nom, la barre, la valeur).
            for (int i = 0; i < 4; i++)
            {
                float y = 42f + 22f * i;
                Ecrire($"Nom{i}", racine, gauche, new Vector2(18f, -y), new Vector2(84f, 22f), 16, TextAnchor.MiddleLeft, Encre, true).text = NomsJauges[i];
                remplissages[i] = Barre($"Jauge{i}", racine, gauche, new Vector2(104f, -y - 6f), new Vector2(138f, 10f));
                valeurs[i] = Ecrire($"Valeur{i}", racine, gauche, new Vector2(246f, -y), new Vector2(40f, 22f), 16, TextAnchor.MiddleRight, Encre, true);
            }
            float yFatigue = 42f + 22f * 4f;
            Ecrire("NomFatigue", racine, gauche, new Vector2(18f, -yFatigue), new Vector2(84f, 22f), 16, TextAnchor.MiddleLeft, Encre, true).text = "Fatigue";
            remplissageFatigue = Barre("JaugeFatigue", racine, gauche, new Vector2(104f, -yFatigue - 6f), new Vector2(138f, 10f));
            fatigueValeur = Ecrire("ValeurFatigue", racine, gauche, new Vector2(246f, -yFatigue), new Vector2(40f, 22f), 16, TextAnchor.MiddleRight, Encre, true);

            // La catégorie ÉLEVAGE : un titre souligné, puis ses onglets (Compétition ouvert ; les autres arrivent plus tard).
            var trait = FabriqueUI.Panneau(racine, "Soulignement", EncreClaire);
            FabriqueUI.Placer(trait.rectTransform, haut, new Vector2(0f, -158f), new Vector2(272f, 2f));
            Ecrire("Categorie", racine, haut, new Vector2(0f, -162f), new Vector2(284f, 24f), 18, TextAnchor.UpperCenter, Encre, true).text = "ÉLEVAGE";
            float[] largeursOnglets = { 92f, 80f, 92f };
            float xOnglet = 14f;
            for (int i = 0; i < 3; i++)
            {
                bool ouvert = i == 0;
                var onglet = FabriqueUI.Panneau(racine, $"Onglet{i}", ouvert ? Encre : new Color(0.14f, 0.08f, 0.03f, 0.1f));
                FabriqueUI.Placer(onglet.rectTransform, gauche, new Vector2(xOnglet, -188f), new Vector2(largeursOnglets[i], 22f));
                var nom = Ecrire("Nom", onglet.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(largeursOnglets[i], 22f), 11, TextAnchor.MiddleCenter, ouvert ? new Color(0.97f, 0.93f, 0.82f) : EncreClaire, true);
                nom.text = NomsOnglets[i];
                xOnglet += largeursOnglets[i] + 3f;
            }

            // Les quatre compétences de l'onglet ouvert : celle qui existe est une grande ligne (le nom et le niveau en % sur la première, la barre, puis le degré en
            // mots) qui se clique ; les autres, de petites lignes grisées. Rien ne se chevauche : chaque texte a sa ligne.
            float yLigne = 214f;
            for (int i = 0; i < 4; i++)
            {
                bool existe = Disponible((CompetenceCompetition)i);
                float hauteurLigne = existe ? 58f : 28f;
                var fond = FabriqueUI.Panneau(racine, $"Competence{i}", new Color(0.14f, 0.08f, 0.03f, 0.1f));
                FabriqueUI.Placer(fond.rectTransform, haut, new Vector2(0f, -yLigne), new Vector2(Largeur - 28f, hauteurLigne));
                fonds[i] = fond;
                lignes[i] = fond.rectTransform;
                noms[i] = Ecrire("Nom", fond.transform, gauche, new Vector2(10f, existe ? -3f : -3f), new Vector2(existe ? 170f : 150f, 22f), existe ? 18 : 15, TextAnchor.MiddleLeft, Encre, true);
                pourcents[i] = Ecrire("Pourcent", fond.transform, new Vector2(1f, 1f), new Vector2(-10f, -3f), new Vector2(existe ? 90f : 100f, 22f), existe ? 17 : 13, TextAnchor.MiddleRight, Encre, true);
                if (existe)
                {
                    niveaux[i] = Barre("Niveau", fond.transform, gauche, new Vector2(10f, -28f), new Vector2(Largeur - 48f, 7f));
                    degres[i] = Ecrire("Degre", fond.transform, gauche, new Vector2(10f, -38f), new Vector2(Largeur - 48f, 16f), 12, TextAnchor.MiddleLeft, Encre, true);
                }
                yLigne += hauteurLigne + 5f;
            }

            message = Ecrire("Message", racine, haut, new Vector2(0f, -394f), new Vector2(288f, 22f), 13, TextAnchor.UpperCenter, Encre, true);
        }

        // ───── La vie de la fiche ─────

        static Color CouleurJauge(float valeur) => valeur <= 20f ? Rouge : valeur <= 50f ? Orange : Vert;

        // Où en est l'éducation, en mots : on voit tout de suite si le cheval est novice, en progrès ou maître.
        static string Degre(float niveau, bool acquise) => acquise ? "maîtrisé" : niveau < 25f ? "refuse souvent" : niveau < 50f ? "hésitant" : "en progrès";

        void Update()
        {
            if (!EstOuverte) return;
            // Le cheval est parti du box (ou monté) : la fiche se raccroche.
            if (!cheval || cheval.EnSelle || (box && !box.Contient(cheval.transform.position)))
            {
                if (fiche) fiche.Remettre();
                return;
            }
            var clavier = Keyboard.current;
            if (Time.frameCount != frameOuverture && clavier != null && (clavier.eKey.wasPressedThisFrame || clavier.escapeKey.wasPressedThisFrame))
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

            bool survol = false;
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
                degres[i].text = enSeance ? $"Séance en cours : essai {education.Essais + 1}/{education.EssaisParSeance}" : Degre(niveau, acquise);
                Remplir(niveaux[i], niveau / 100f, acquise ? Or : Vert);
                bool dessus = SousLaSouris(lignes[i]);
                survol |= dessus;
                fonds[i].color = new Color(0.14f, 0.08f, 0.03f, dessus ? 0.26f : 0.1f);
            }
            // Sans message à lire : ce que fait un clic.
            if (finMessage > 0f && Time.time >= finMessage)
            {
                message.text = "";
                finMessage = 0f;
            }
            if (message.text.Length == 0 || finMessage == 0f)
            {
                message.color = EncreClaire;
                message.text = survol ? "Clic : lancer la séance" : "Clique une compétence    [E] ranger";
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
            for (int i = 0; i < 4; i++)
                if (Disponible((CompetenceCompetition)i) && SousLaSouris(lignes[i])) Choisir((CompetenceCompetition)i);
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
            var joueur = mains;
            if (fiche) fiche.Remettre();
            joueur.Inventaire.Annoncer($"Séance : {EducationCheval.Nom(c)}. Monte le cheval et rends-toi sur la piste ({education.EssaisParSeance} essais)");
        }
    }
}

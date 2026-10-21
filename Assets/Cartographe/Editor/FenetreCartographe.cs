using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Cartographe.Editeur
{
    // La fenêtre du Cartographe (Window > Cartographe). En haut, ce que tu donnes à Claude : la description, les images
    // de référence, le calage du plan, tes retours sur ce qui ne va pas. En bas, ce que Claude te rend (carte.json),
    // appliqué dans la scène dès qu'il change. demande.json est enregistré à chaque modification : rien ne se perd.
    public class FenetreCartographe : EditorWindow
    {
        const string CleCarte = "Cartographe.Carte", CleAuto = "Cartographe.AppliquerAuto", CleIdentifiants = "Cartographe.Identifiants",
            CleDossiersPrefabs = "Cartographe.DossiersPrefabs";
        const string DossiersPrefabsParDefaut = "Assets/Ranch/Prefabs";
        static readonly string[] Roles = { "plan", "ambiance", "detail" };
        static readonly string[] RolesAffiches = { "Plan vu du dessus", "Ambiance", "Détail d'un élément" };

        public static FenetreCartographe Ouverte { get; private set; }
        // Ctrl+clic dans la vue Scene : un retour à cet endroit (voir RetoursEnScene).
        public static bool ModeRetourAuClic;

        [SerializeField] string nomCarte = "";
        [SerializeField] string nouveauNom = "";
        [SerializeField] Vector2 defilement;
        [SerializeField] bool voletImages = true, voletPlan = true, voletRetours = true, voletClaude = true, voletBlockout = true;
        // Les étapes de la fabrication d'une carte, une par onglet : on ne passe à la suivante que quand la précédente plaît.
        static readonly string[] Etapes = { "1. Références", "2. Blockout", "3. Bâtiments", "4. Terrain", "5. Décor et jeu" };
        static readonly string[] EtapesAVenir =
        {
            "", "",
            "Remplace les maquettes du blockout par tes vrais prefabs, zone par zone : façades de commerces collées avec enseignes et auvents dans le centre-ville, maisons sur leur lot (allée, clôture, boîte aux lettres), supermarché, motel, station-service, granges, silos et pâturages clôturés dans les ranchs.",
            "Donne du relief au terrain (collines, replats sous les lieux, berges de la rivière) et peint ses couches (herbe, sable, roche, terre) d'après le plan, et une image de hauteurs si tu en donnes une.",
            "Végétation du terrain, props (réverbères, bancs, voitures garées, clôtures), lieux nommés, départ du joueur, PNJ et commerces, NavMesh : tout ce qu'il faut pour y jouer.",
        };
        [SerializeField] int etape = 1;
        [SerializeField] bool voletPlanCouleurs;
        int roleCroquis = 1, modeleCroquis;
        // L'aperçu du plan : où est le bonhomme (fractions de l'image depuis le coin haut-gauche) et la taille de la loupe.
        [SerializeField] Vector2 bonhomme = new Vector2(0.5f, 0.5f);
        [SerializeField] float loupeMetres = 30f;
        DemandeJson demande;
        bool sauvegardeEnAttente;
        DateTime derniereCarteVue, derniereBlockoutVue;
        double prochaineVerification;
        string bilan = "", messageClaude = "", texteRetour = "", aFocaliser;
        ElementCarte[] elementsCache;
        // Le calage du plan écrit par Claude dans carte.json, relu quand le fichier change.
        PlanJson planDeClaude;
        DateTime planDeClaudeDate;
        bool planDeClaudeLu;

        [MenuItem("Window/Cartographe")]
        public static void Ouvrir() => GetWindow<FenetreCartographe>("Cartographe");

        public IEnumerable<RetourJson> Retours => demande?.retours ?? new RetourJson[0];
        public bool AfficherIdentifiants => EditorPrefs.GetBool(CleIdentifiants, true);
        public ElementCarte[] Elements => elementsCache ??= Object.FindObjectsByType<ElementCarte>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        void OnEnable()
        {
            Ouverte = this;
            wantsMouseMove = true;   // pour afficher les coordonnées sous la souris dans l'aperçu du plan
            if (string.IsNullOrEmpty(nomCarte)) nomCarte = EditorPrefs.GetString(CleCarte, "");
            Charger();
            EditorApplication.update += Guetter;
            Selection.selectionChanged += Repaint;
            EditorApplication.hierarchyChanged += OublierElements;
        }

        void OnDisable()
        {
            Sauver();
            EditorApplication.update -= Guetter;
            Selection.selectionChanged -= Repaint;
            EditorApplication.hierarchyChanged -= OublierElements;
            if (Ouverte == this) Ouverte = null;
        }

        void OublierElements() => elementsCache = null;

        // ───────────────────────── demande.json ─────────────────────────

        void Charger()
        {
            demande = null;
            bilan = "";
            messageClaude = "";
            if (string.IsNullOrEmpty(nomCarte)) return;
            string chemin = Dossiers.CheminDemande(nomCarte);
            if (File.Exists(chemin))
            {
                try { demande = JsonUtility.FromJson<DemandeJson>(File.ReadAllText(chemin)); }
                catch (Exception e) { Debug.LogWarning($"Cartographe : {chemin} illisible ({e.Message}), on repart d'une demande vide."); }
            }
            demande ??= new DemandeJson();
            demande.nom = nomCarte;
            demande.images ??= new ImageJson[0];
            demande.retours ??= new RetourJson[0];
            demande.affichagePlan ??= new AffichagePlanJson();
            // L'ancienne valeur par défaut (0,5 m) posait le plan au-dessus des routes et cachait le blockout.
            if (demande.affichagePlan.hauteur >= 0.5f) demande.affichagePlan.hauteur = 0.02f;
            if (demande.legende == null || demande.legende.Length == 0) demande.legende = GenerateurBlockout.LegendeParDefaut();
            // L'ancienne finesse par défaut (1 m) faisait des rives en escalier.
            if (Mathf.Approximately(demande.cellule, 1f)) demande.cellule = 0.5f;
            planDeClaudeLu = false;
            // Une carte déjà écrite n'est pas appliquée à l'ouverture : on l'applique soi-même, ou à son prochain changement.
            string carte = Dossiers.CheminCarte(nomCarte);
            derniereCarteVue = File.Exists(carte) ? File.GetLastWriteTimeUtc(carte) : DateTime.MinValue;
            string blockout = Dossiers.CheminBlockout(nomCarte);
            derniereBlockoutVue = File.Exists(blockout) ? File.GetLastWriteTimeUtc(blockout) : DateTime.MinValue;
            // Un plan en couleurs plus récent que la carte n'a pas encore été transformé : le guetteur s'en charge.
            if (File.Exists(blockout) && (!File.Exists(carte) || File.GetLastWriteTimeUtc(blockout) > File.GetLastWriteTimeUtc(carte)))
                derniereBlockoutVue = DateTime.MinValue;
            messageClaude = MessageDeClaude();
        }

        string MessageDeClaude()
        {
            string chemin = Dossiers.CheminCarte(nomCarte);
            if (!File.Exists(chemin)) return "";
            try { return JsonUtility.FromJson<CarteJson>(File.ReadAllText(chemin))?.message ?? ""; }
            catch { return ""; }
        }

        void Sauver()
        {
            sauvegardeEnAttente = false;
            if (demande == null || string.IsNullOrEmpty(nomCarte)) return;
            Dossiers.Creer(Dossiers.DossierCarte(nomCarte));
            File.WriteAllText(Dossiers.CheminDemande(nomCarte), JsonUtility.ToJson(demande, true));
        }

        // Enregistre à la fin de l'événement en cours, pas à chaque frappe.
        void SauverBientot()
        {
            if (sauvegardeEnAttente) return;
            sauvegardeEnAttente = true;
            EditorApplication.delayCall += Sauver;
        }

        // ───────────────────────── La fenêtre ─────────────────────────

        void OnGUI()
        {
            defilement = EditorGUILayout.BeginScrollView(defilement);
            DessinerChoixCarte();
            if (demande != null)
            {
                EditorGUILayout.Space(8);
                etape = GUILayout.Toolbar(etape, Etapes, GUILayout.Height(26));
                EditorGUILayout.Space(4);
                EditorGUI.BeginChangeCheck();
                switch (etape)
                {
                    case 0:
                        DessinerDescription();
                        DessinerImages();
                        DessinerPlan();
                        break;
                    case 1:
                        DessinerBlockout();
                        break;
                    default:
                        EditorGUILayout.HelpBox($"Étape à venir — {EtapesAVenir[etape]}\n\nOn y passe quand l'étape précédente te plaît : dis-le-moi.", MessageType.Info);
                        break;
                }
                if (etape >= 1) DessinerRetours();
                if (EditorGUI.EndChangeCheck()) SauverBientot();
                DessinerEnvoi();
                DessinerCarteDeClaude();
            }
            EditorGUILayout.Space(10);
            EditorGUILayout.EndScrollView();
        }

        void DessinerChoixCarte()
        {
            EditorGUILayout.LabelField("Carte", EditorStyles.boldLabel);
            var noms = NomsCartes();
            var options = new string[noms.Length + 1];
            noms.CopyTo(options, 0);
            options[noms.Length] = "Nouvelle carte…";
            int actuel = Array.IndexOf(noms, nomCarte);
            if (actuel < 0) actuel = noms.Length;
            int choix = EditorGUILayout.Popup("Carte", actuel, options);
            if (choix != actuel)
            {
                Sauver();
                ChoisirCarte(choix == noms.Length ? "" : noms[choix]);
            }
            if (string.IsNullOrEmpty(nomCarte))
            {
                EditorGUILayout.BeginHorizontal();
                nouveauNom = EditorGUILayout.TextField("Nom de la nouvelle carte", nouveauNom);
                string propre = NomPropre(nouveauNom);
                using (new EditorGUI.DisabledScope(propre.Length == 0))
                    if (GUILayout.Button("Créer", GUILayout.Width(70)))
                    {
                        ChoisirCarte(propre);
                        Sauver();
                        // Sa scène, tout de suite (hors OnGUI : ouvrir une scène pendant le dessin de la fenêtre casse la mise en page).
                        string carte = propre;
                        EditorApplication.delayCall += () => ApplicateurCarte.OuvrirOuCreerScene(carte);
                    }
                EditorGUILayout.EndHorizontal();
                EditorGUILayout.HelpBox("Choisis une carte ou crée-en une. Tout ce que tu écris ici est gardé dans Assets/Cartographe/Cartes/<nom>/demande.json.", MessageType.Info);
                return;
            }
            EditorGUILayout.LabelField("Dossier", Dossiers.DossierCarte(nomCarte));
            string cheminScene = Dossiers.CheminScene(nomCarte);
            EditorGUILayout.LabelField("Scène de la carte", cheminScene + (File.Exists(cheminScene) ? "" : " (sera créée)"));
            if (ApplicateurCarte.SceneDeLaCarteOuverte(nomCarte)) return;
            EditorGUILayout.HelpBox($"La scène ouverte est « {SceneManager.GetActiveScene().name} ». La carte vit dans sa propre scène : elle sera ouverte (ou créée) quand la carte s'appliquera.", MessageType.None);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Ouvrir la scène de la carte"))
            {
                string carte = nomCarte;
                EditorApplication.delayCall += () => ApplicateurCarte.OuvrirOuCreerScene(carte);
            }
            if (ApplicateurCarte.TrouverRacine(nomCarte) && GUILayout.Button("Retirer la carte de la scène ouverte"))
            {
                string carte = nomCarte;
                EditorApplication.delayCall += () =>
                {
                    ApplicateurCarte.Retirer(carte);
                    OublierElements();
                };
            }
            EditorGUILayout.EndHorizontal();
        }

        void ChoisirCarte(string nom)
        {
            nomCarte = nom;
            EditorPrefs.SetString(CleCarte, nom);
            Charger();
        }

        static string[] NomsCartes()
        {
            if (!Directory.Exists(Dossiers.Cartes)) return new string[0];
            return Directory.GetDirectories(Dossiers.Cartes).Select(Path.GetFileName).OrderBy(n => n, StringComparer.Ordinal).ToArray();
        }

        // Un nom de dossier simple : minuscules, chiffres et tirets.
        static string NomPropre(string nom)
        {
            var sb = new StringBuilder();
            foreach (char c in (nom ?? "").Trim().ToLowerInvariant())
            {
                if (c < 128 && char.IsLetterOrDigit(c)) sb.Append(c);
                else if (c == ' ' || c == '-' || c == '_') sb.Append('-');
            }
            return sb.ToString().Trim('-');
        }

        void DessinerDescription()
        {
            EditorGUILayout.Space(6);
            EditorGUILayout.LabelField("Ce que tu veux (pour Claude)", EditorStyles.boldLabel);
            demande.description = EditorGUILayout.TextArea(demande.description ?? "", GUILayout.MinHeight(70));
        }

        void DessinerImages()
        {
            EditorGUILayout.Space(6);
            voletImages = EditorGUILayout.Foldout(voletImages, $"Images de référence ({demande.images.Length})", true);
            if (!voletImages) return;
            int aSupprimer = -1;
            for (int i = 0; i < demande.images.Length; i++)
            {
                var image = demande.images[i];
                EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                var texture = string.IsNullOrEmpty(image.chemin) ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(image.chemin);
                var choisie = (Texture2D)EditorGUILayout.ObjectField(texture, typeof(Texture2D), false, GUILayout.Width(72), GUILayout.Height(72));
                if (choisie != texture) image.chemin = choisie ? AssetDatabase.GetAssetPath(choisie) : "";
                EditorGUILayout.BeginVertical();
                int role = Mathf.Max(0, Array.IndexOf(Roles, image.role));
                int nouveauRole = EditorGUILayout.Popup(role, RolesAffiches);
                if (nouveauRole != role)
                {
                    image.role = Roles[nouveauRole];
                    if (image.role == "plan" && !string.IsNullOrEmpty(image.chemin)) PreparerImportPlan(image.chemin);
                }
                image.note = EditorGUILayout.TextArea(image.note ?? "", GUILayout.MinHeight(44));
                EditorGUILayout.EndVertical();
                if (GUILayout.Button("✕", GUILayout.Width(22), GUILayout.Height(22))) aSupprimer = i;
                EditorGUILayout.EndHorizontal();
            }
            if (aSupprimer >= 0)
            {
                demande.images = demande.images.Where((_, i) => i != aSupprimer).ToArray();
                SauverBientot();
            }
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Ajouter une image du projet"))
            {
                demande.images = demande.images.Append(new ImageJson()).ToArray();
                SauverBientot();
            }
            if (GUILayout.Button("Importer depuis le disque…")) ImporterImage();
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.LabelField("Rôles : « Plan vu du dessus » (posé au sol, calé ci-dessous), « Ambiance » (le style à viser), « Détail » (un bâtiment ou un objet précis). La note dit à Claude quoi en retenir.", EditorStyles.wordWrappedMiniLabel);
        }

        void ImporterImage()
        {
            string source = EditorUtility.OpenFilePanel("Importer une image de référence", "", "png,jpg,jpeg");
            if (string.IsNullOrEmpty(source)) return;
            Dossiers.Creer(Dossiers.References);
            string destination = $"{Dossiers.References}/{Path.GetFileName(source)}";
            // Pas d'écrasement : un numéro si le nom est déjà pris.
            for (int n = 2; File.Exists(destination); n++)
                destination = $"{Dossiers.References}/{Path.GetFileNameWithoutExtension(source)}-{n}{Path.GetExtension(source)}";
            File.Copy(source, destination);
            AssetDatabase.ImportAsset(destination);
            demande.images = demande.images.Append(new ImageJson { chemin = destination }).ToArray();
            SauverBientot();
        }

        // Un plan doit garder ses proportions et sa finesse : pas de mise à l'échelle en puissance de 2, grande taille.
        static void PreparerImportPlan(string chemin)
        {
            if (AssetImporter.GetAtPath(chemin) is not TextureImporter importeur) return;
            if (importeur.npotScale == TextureImporterNPOTScale.None && importeur.maxTextureSize >= 4096) return;
            importeur.npotScale = TextureImporterNPOTScale.None;
            importeur.maxTextureSize = 4096;
            importeur.SaveAndReimport();
        }

        string ImagePlan() => demande.images.FirstOrDefault(i => i.role == "plan" && !string.IsNullOrEmpty(i.chemin))?.chemin ?? "";

        void DessinerPlan()
        {
            EditorGUILayout.Space(6);
            voletPlan = EditorGUILayout.Foldout(voletPlan, "Plan vu du dessus", true);
            if (!voletPlan) return;
            string image = ImagePlan();
            if (string.IsNullOrEmpty(image))
            {
                EditorGUILayout.HelpBox("Donne à une image le rôle « Plan vu du dessus » : Claude en déduira l'échelle (barre d'échelle, taille des bâtiments et des voitures) et la posera au sol dans la scène de la carte.", MessageType.None);
                return;
            }
            if (GUILayout.Button("Générer la ville depuis cette image (vision locale)", GUILayout.Height(30))) EditorApplication.delayCall += GenererDepuisImage;
            EditorGUILayout.LabelField("Le plugin pose une grille repérée sur l'image, demande à un modèle de vision local (Ollama, gratuit, sur ta machine) le rôle de chaque case, complète l'eau et la forêt par les couleurs, puis génère la ville. Le croquis obtenu est visible dans l'onglet Blockout, modifiable.", EditorStyles.wordWrappedMiniLabel);
            DessinerReglagesVision();
            if (GUILayout.Button("Peindre le plan en couleurs par-dessus cette image… (avancé)"))
                PeintrePlan.Ouvrir(nomCarte, image, demande.legende);
            var affichage = demande.affichagePlan;
            affichage.visible = EditorGUILayout.Toggle("Visible dans la scène", affichage.visible);
            affichage.opacite = EditorGUILayout.Slider("Opacité", affichage.opacite, 0f, 1f);
            affichage.hauteur = EditorGUILayout.FloatField("Hauteur au-dessus du sol (m)", affichage.hauteur);
            var plan = PlanDeClaude();
            if (plan == null || plan.largeur <= 0f || plan.profondeur <= 0f)
            {
                EditorGUILayout.HelpBox("L'échelle du plan sera décidée par Claude quand il écrira la carte ; l'aperçu apparaîtra ici.", MessageType.None);
                return;
            }
            EditorGUILayout.LabelField("Échelle", $"{plan.largeur:0} × {plan.profondeur:0} m, centre ({plan.centreX:0}, {plan.centreZ:0})");
            if (ApplicateurCarte.SceneDeLaCarteOuverte(nomCarte) && ApplicateurCarte.TrouverRacine(nomCarte)
                && GUILayout.Button("Poser / mettre à jour le plan dans la scène"))
            {
                PreparerImportPlan(image);
                ApplicateurCarte.AfficherPlan(nomCarte, plan, affichage, image);
            }
            DessinerApercuPlan(plan, AssetDatabase.LoadAssetAtPath<Texture2D>(string.IsNullOrEmpty(plan.image) ? image : plan.image));
        }

        // ───────────────────────── Le blockout automatique depuis le plan en couleurs ─────────────────────────

        // L'image dont on fait le blockout : le plan en couleurs écrit par Claude (blockout.png), sinon l'image « plan ».
        string ImageBlockout()
        {
            string chemin = Dossiers.CheminBlockout(nomCarte);
            return File.Exists(chemin) ? chemin : ImagePlan();
        }

        void DessinerBlockout()
        {
            EditorGUILayout.Space(6);
            voletBlockout = EditorGUILayout.Foldout(voletBlockout, "Blockout automatique", true);
            if (!voletBlockout) return;
            DessinerCroquis();
            EditorGUILayout.Space(10);
            voletPlanCouleurs = EditorGUILayout.Foldout(voletPlanCouleurs, "Depuis un plan en couleurs (image) — avancé", true);
            if (!voletPlanCouleurs) return;
            string blockout = Dossiers.CheminBlockout(nomCarte);
            EditorGUILayout.LabelField(File.Exists(blockout)
                    ? $"Plan en couleurs : {blockout} ({File.GetLastWriteTime(blockout):dd/MM HH:mm}). Dès qu'il change, le blockout est régénéré et appliqué (si « Appliquer automatiquement » est coché)."
                    : "Claude fabrique le plan en couleurs (blockout.png) à partir de tes images de référence : routes, eau, quartiers remplis de bâtiments-maquettes, ranchs et forêt sont alors créés d'un coup, sans rien saisir. Tu peux aussi peindre ce plan toi-même avec la légende ci-dessous.",
                EditorStyles.wordWrappedMiniLabel);
            demande.echelleAuto = EditorGUILayout.Toggle(new GUIContent("Échelle automatique", "D'après l'épaisseur de tes traits de route : noir = 8 m, gris = 6 m, brun = 4 m."), demande.echelleAuto);
            if (demande.echelleAuto)
                EditorGUILayout.LabelField(string.IsNullOrEmpty(echelleTexte) ? "L'échelle se déduit de la largeur des routes peintes (route principale = 8 m). « Analyser » pour la voir." : echelleTexte, EditorStyles.wordWrappedMiniLabel);
            else
                demande.largeurCarte = Mathf.Max(10f, EditorGUILayout.FloatField(new GUIContent("Largeur de la carte (m)", "La largeur de l'image en mètres ; la profondeur suit ses proportions."), demande.largeurCarte));
            demande.cellule = EditorGUILayout.Slider(new GUIContent("Finesse (m par case)", "Plus petit = plus fidèle au dessin et plus lourd."), demande.cellule, 0.5f, 4f);
            demande.toleranceCouleur = EditorGUILayout.Slider(new GUIContent("Tolérance des couleurs", "Un pixel prend la classe de la couleur de légende la plus proche, si elle est à moins de cette distance."), demande.toleranceCouleur, 20f, 200f);

            EditorGUILayout.LabelField("Légende", EditorStyles.boldLabel);
            var classes = GenerateurBlockout.Classes;
            var nomsClasses = new string[classes.Length];
            for (int i = 0; i < classes.Length; i++) nomsClasses[i] = classes[i].nom;
            int aSupprimer = -1;
            for (int i = 0; i < demande.legende.Length; i++)
            {
                var entree = demande.legende[i];
                EditorGUILayout.BeginHorizontal();
                if (!ColorUtility.TryParseHtmlString(entree.couleur ?? "", out var couleur)) couleur = Color.white;
                var nouvelle = EditorGUILayout.ColorField(GUIContent.none, couleur, false, false, false, GUILayout.Width(60));
                if (nouvelle != couleur) entree.couleur = "#" + ColorUtility.ToHtmlStringRGB(nouvelle);
                EditorGUILayout.LabelField("#" + ColorUtility.ToHtmlStringRGB(nouvelle), GUILayout.Width(62));
                int indice = Mathf.Max(0, Array.FindIndex(classes, c => c.classe.ToString() == entree.classe));
                int nouvelIndice = EditorGUILayout.Popup(indice, nomsClasses);
                if (nouvelIndice != indice) entree.classe = classes[nouvelIndice].classe.ToString();
                EditorGUILayout.LabelField(classes[nouvelIndice].aPeindre, EditorStyles.miniLabel);
                if (GUILayout.Button("✕", GUILayout.Width(22))) aSupprimer = i;
                EditorGUILayout.EndHorizontal();
            }
            if (aSupprimer >= 0)
            {
                demande.legende = demande.legende.Where((_, i) => i != aSupprimer).ToArray();
                SauverBientot();
            }
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Ajouter une couleur"))
            {
                demande.legende = demande.legende.Append(new LegendeJson { couleur = "#FFFFFF", classe = ClasseBlockout.Rien.ToString() }).ToArray();
                SauverBientot();
            }
            if (GUILayout.Button("Légende par défaut"))
            {
                demande.legende = GenerateurBlockout.LegendeParDefaut();
                SauverBientot();
            }
            if (GUILayout.Button("Exporter la palette (PNG)"))
            {
                string chemin = GenerateurBlockout.ExporterPalette(demande.legende, $"{Dossiers.References}/palette-{nomCarte}.png");
                bilan = $"Palette écrite : {chemin} (ouvre-la dans ton outil de dessin pour y piper les couleurs).";
                EditorGUIUtility.PingObject(AssetDatabase.LoadAssetAtPath<Texture2D>(chemin));
            }
            EditorGUILayout.EndHorizontal();

            string image = ImageBlockout();
            EditorGUILayout.BeginHorizontal();
            using (new EditorGUI.DisabledScope(string.IsNullOrEmpty(image)))
            {
                if (GUILayout.Button("Analyser (aperçu)", GUILayout.Height(28))) AnalyserPlan();
                if (GUILayout.Button("Générer le blockout", GUILayout.Height(28))) EditorApplication.delayCall += () => GenererBlockout(true);
            }
            EditorGUILayout.EndHorizontal();
            if (string.IsNullOrEmpty(image))
                EditorGUILayout.HelpBox("Pas encore de plan en couleurs : prépare la demande et donne-la à Claude, il écrira blockout.png.", MessageType.None);
            if (apercu)
            {
                EditorGUILayout.LabelField("Ce que le plugin comprend de ton plan (blanc : rien) :", EditorStyles.miniBoldLabel);
                float largeurPx = Mathf.Max(120f, EditorGUIUtility.currentViewWidth - 44f);
                var cadre = GUILayoutUtility.GetRect(largeurPx, largeurPx * apercu.height / apercu.width, GUILayout.ExpandWidth(false));
                EditorGUI.DrawRect(cadre, new Color(0.12f, 0.12f, 0.12f));
                GUI.DrawTexture(cadre, apercu, ScaleMode.ScaleToFit);
                EditorGUILayout.HelpBox(apercuTexte, apercuAlerte ? MessageType.Warning : MessageType.None);
            }
        }

        Texture2D apercu;
        string apercuTexte = "", echelleTexte = "";
        bool apercuAlerte;

        // La largeur de la carte en mètres : mesurée sur les routes du plan si l'échelle est automatique.
        float LargeurCarte(Texture2D texture)
        {
            if (!demande.echelleAuto) return demande.largeurCarte;
            float metresParPixel = GenerateurBlockout.MetresParPixel(texture, demande.legende, demande.toleranceCouleur, out string explication);
            if (metresParPixel <= 0f)
            {
                echelleTexte = $"Échelle : {explication} → 800 m de large par défaut. Peins au moins une route pour une échelle juste.";
                return 800f;
            }
            float largeur = Mathf.Clamp(metresParPixel * texture.width, 50f, 20000f);
            demande.largeurCarte = largeur;
            echelleTexte = $"Échelle mesurée : {explication} → carte de {largeur:0} × {largeur * texture.height / texture.width:0} m.";
            return largeur;
        }

        // Classe le plan en basse résolution et montre le résultat : on voit tout de suite si l'image convient.
        void AnalyserPlan()
        {
            string image = ImageBlockout();
            if (string.IsNullOrEmpty(image)) return;
            var texture = GenerateurBlockout.ChargerLisible(image);
            if (!texture) { bilan = "Image du plan introuvable."; return; }
            LargeurCarte(texture);
            int nx = Mathf.Min(texture.width, 384), nz = Mathf.Max(1, Mathf.RoundToInt(nx * texture.height / (float)texture.width));
            var grille = GenerateurBlockout.Classer(texture, demande.legende, demande.toleranceCouleur, nx, nz, out int couleursValides);
            float fragmentation = GenerateurBlockout.Nettoyer(grille, nx, nz, 2);
            var parts = new Dictionary<ClasseBlockout, int>();
            foreach (var g in grille) parts[g] = parts.TryGetValue(g, out int n) ? n + 1 : 1;
            var lignes = new List<string>();
            foreach (var c in GenerateurBlockout.Classes)
                if (c.classe != ClasseBlockout.Rien && parts.TryGetValue(c.classe, out int n)) lignes.Add($"{c.nom} {100f * n / grille.Length:0.#} %");
            if (apercu) DestroyImmediate(apercu);
            apercu = GenerateurBlockout.ImageDesClasses(grille, nx, nz);
            apercuAlerte = couleursValides == 0 || lignes.Count == 0 || fragmentation > 0.35f;
            apercuTexte = lignes.Count == 0 ? "Aucune couleur de la légende reconnue." : string.Join(", ", lignes) + ".";
            if (fragmentation > 0.35f)
                apercuTexte += $" Attention : {fragmentation:P0} des cases reconnues sont de petites taches — cette image n'est pas un plan en aplats (photo ou carte dessinée), le blockout serait du bruit.";
            Repaint();
        }

        // ───────────────────────── La vision locale (Ollama) ─────────────────────────

        bool voletVision;
        string visionEtat = "";

        void DessinerReglagesVision()
        {
            voletVision = EditorGUILayout.Foldout(voletVision, "Modèle de vision local (Ollama)", true);
            if (!voletVision) return;
            string url = EditorGUILayout.TextField("Adresse", VisionLocale.Url);
            if (url != VisionLocale.Url) EditorPrefs.SetString(VisionLocale.CleUrl, url);
            string modele = EditorGUILayout.TextField("Modèle", VisionLocale.Modele);
            if (modele != VisionLocale.Modele) EditorPrefs.SetString(VisionLocale.CleModele, modele);
            if (GUILayout.Button("Vérifier"))
            {
                if (VisionLocale.Modeles(out var noms, out var probleme))
                    visionEtat = noms.Length == 0 ? $"Ollama répond, mais aucun modèle n'est installé : lance « ollama pull {VisionLocale.Modele} »."
                        : Array.Exists(noms, n => n.StartsWith(VisionLocale.Modele)) ? $"Prêt : {VisionLocale.Modele} est installé (modèles : {string.Join(", ", noms)})."
                        : $"Ollama répond ; modèles installés : {string.Join(", ", noms)}. Le modèle « {VisionLocale.Modele} » manque : « ollama pull {VisionLocale.Modele} », ou choisis-en un de la liste.";
                else visionEtat = probleme;
            }
            if (!string.IsNullOrEmpty(visionEtat)) EditorGUILayout.HelpBox(visionEtat, MessageType.None);
            EditorGUILayout.LabelField($"Installation (une fois) : ollama.com → installer → dans un terminal : ollama pull {VisionLocale.ModeleParDefaut}. Tout tourne sur ta machine, rien ne sort. Il faut une variante « instruct » : les variantes « thinking » partent en monologue et ne répondent pas.", EditorStyles.wordWrappedMiniLabel);
        }

        // Image de référence → croquis (modèle de vision local + couleurs) → ville générée et appliquée.
        void GenererDepuisImage()
        {
            string image = ImagePlan();
            if (string.IsNullOrEmpty(image) || demande == null) return;
            try
            {
                EditorUtility.DisplayProgressBar("Cartographe", "Lecture de l'image…", 0.05f);
                var texture = GenerateurBlockout.ChargerLisible(image);
                if (!texture) throw new Exception("Image introuvable : " + image);
                int taille = demande.croquis?.taille ?? 400;
                // Une grille de 10 colonnes, et autant de rangées que les proportions de l'image le demandent.
                int lignes = Mathf.Clamp(Mathf.RoundToInt(10f * texture.height / texture.width), 4, 10);
                var croquis = VisionLocale.Lire(texture, 10, lignes, (message, part) => EditorUtility.DisplayProgressBar("Cartographe", message, part), out string compteRendu);
                croquis.taille = taille;
                croquis.graine = demande.croquis?.graine ?? 1;
                demande.croquis = croquis;
                Sauver();
                EditorUtility.DisplayProgressBar("Cartographe", "Génération de la ville…", 0.85f);
                GenererVille();
                bilan = "Croquis lu sur l'image :\n" + string.Join("\n", croquis.rangees) + "\n\n" + bilan;
                Debug.Log("[Cartographe] Vision locale — " + compteRendu);
            }
            catch (Exception e)
            {
                bilan = "Lecture de l'image impossible : " + e.Message;
                Debug.LogException(e);
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
            Repaint();
        }

        // ───────────────────────── Le croquis de la ville ─────────────────────────

        void DessinerCroquis()
        {
            EditorGUILayout.LabelField("Générer une ville depuis un croquis", EditorStyles.boldLabel);
            if (demande.croquis == null || demande.croquis.rangees == null || demande.croquis.rangees.Length == 0)
            {
                demande.croquis = GenerateurVille.SilverCreek();
                SauverBientot();
            }
            var modeles = GenerateurVille.Modeles;
            var noms = new string[modeles.Length];
            for (int k = 0; k < modeles.Length; k++) noms[k] = modeles[k].nom;
            EditorGUILayout.BeginHorizontal();
            modeleCroquis = EditorGUILayout.Popup("Exemple", modeleCroquis, noms);
            if (GUILayout.Button("Charger", GUILayout.Width(70f)))
            {
                int taille = demande.croquis.taille;
                demande.croquis = modeles[modeleCroquis].croquis();
                demande.croquis.taille = taille;
                SauverBientot();
            }
            if (GUILayout.Button("Vider", GUILayout.Width(60f)))
            {
                var vide = GenerateurVille.Vide(demande.croquis.colonnes, demande.croquis.lignes);
                vide.taille = demande.croquis.taille;
                demande.croquis = vide;
                SauverBientot();
            }
            EditorGUILayout.EndHorizontal();
            var croquis = demande.croquis;
            int tailleIndex = croquis.taille <= 400 ? 0 : croquis.taille <= 800 ? 1 : 2;
            int nouvelleTaille = EditorGUILayout.Popup("Taille de la carte", tailleIndex, new[] { "Petite (400 m, pour tester)", "Moyenne (800 m)", "Grande (1 200 m)" });
            if (nouvelleTaille != tailleIndex) croquis.taille = nouvelleTaille == 0 ? 400 : nouvelleTaille == 1 ? 800 : 1200;

            // La palette des rôles, puis la grille : un clic donne le rôle choisi à la case (un second clic l'efface).
            EditorGUILayout.BeginHorizontal();
            for (int k = 0; k < GenerateurVille.Roles.Length; k++)
            {
                var r = GenerateurVille.Roles[k];
                var fond = GUI.backgroundColor;
                GUI.backgroundColor = roleCroquis == k ? r.couleur : Color.Lerp(r.couleur, Color.gray, 0.55f);
                if (GUILayout.Button(r.nom, roleCroquis == k ? EditorStyles.miniButtonMid : EditorStyles.miniButton, GUILayout.Height(22f))) roleCroquis = k;
                GUI.backgroundColor = fond;
            }
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.LabelField("Clique les cases. La rivière : les cases qu'elle traverse, d'un bord à l'autre. Les entrées de route : sur les bords. Le générateur fait le reste (tracés, rues, lots, ponts à venir).", EditorStyles.wordWrappedMiniLabel);
            float cote = Mathf.Clamp((EditorGUIUtility.currentViewWidth - 60f) / croquis.colonnes, 18f, 44f);
            for (int j = 0; j < croquis.lignes; j++)
            {
                EditorGUILayout.BeginHorizontal();
                for (int i = 0; i < croquis.colonnes; i++)
                {
                    char lettre = GenerateurVille.Case(croquis, i, j);
                    var r = GenerateurVille.RoleDe(lettre);
                    var fond = GUI.backgroundColor;
                    GUI.backgroundColor = r.couleur;
                    if (GUILayout.Button(lettre == '.' ? "" : lettre.ToString(), GUILayout.Width(cote), GUILayout.Height(cote)))
                    {
                        var choisi = GenerateurVille.Roles[roleCroquis];
                        GenerateurVille.Poser(croquis, i, j, lettre == choisi.lettre ? '.' : choisi.lettre);
                        SauverBientot();
                    }
                    GUI.backgroundColor = fond;
                }
                EditorGUILayout.EndHorizontal();
            }
            EditorGUILayout.BeginHorizontal();
            croquis.graine = EditorGUILayout.IntField("Variante (graine)", croquis.graine);
            if (GUILayout.Button("Autre variante", GUILayout.Width(110f)))
            {
                croquis.graine = new System.Random().Next(1, 100000);
                SauverBientot();
                EditorApplication.delayCall += GenererVille;
            }
            if (GUILayout.Button("Générer la ville", GUILayout.Height(24f))) EditorApplication.delayCall += GenererVille;
            EditorGUILayout.EndHorizontal();
        }

        void GenererVille()
        {
            if (demande?.croquis == null) return;
            try
            {
                var carte = GenerateurVille.Generer(demande.croquis, nomCarte, out string resume);
                string cheminCarte = Dossiers.CheminCarte(nomCarte);
                Dossiers.Creer(Dossiers.DossierCarte(nomCarte));
                File.WriteAllText(cheminCarte, JsonUtility.ToJson(carte, true));
                AssetDatabase.ImportAsset(cheminCarte);
                planDeClaudeLu = false;
                bilan = resume;
                Sauver();
                EditorApplication.delayCall += AppliquerCarte;
            }
            catch (Exception e)
            {
                bilan = "Erreur en générant la ville : " + e.Message;
                Debug.LogException(e);
            }
            Repaint();
        }

        // « confirmer » : depuis le bouton, on demande avant d'écraser carte.json ; depuis la surveillance de blockout.png
        // (écrit par Claude), on régénère sans rien demander.
        void GenererBlockout(bool confirmer)
        {
            string image = ImageBlockout();
            if (string.IsNullOrEmpty(image) || demande == null) return;
            string cheminCarte = Dossiers.CheminCarte(nomCarte);
            if (confirmer && File.Exists(cheminCarte) && !EditorUtility.DisplayDialog("Remplacer la carte ?",
                    "carte.json existe déjà (écrit par Claude ou par un blockout précédent). Le remplacer par le blockout du plan ?\n\n" +
                    "Ce que Claude y avait ajouté sera perdu. Ce que tu as déplacé ou validé dans la scène est gardé si l'identifiant existe encore.",
                    "Remplacer", "Annuler")) return;
            try
            {
                var texture = GenerateurBlockout.ChargerLisible(image);
                if (!texture) { bilan = "Image du plan introuvable."; Repaint(); return; }
                float largeur = LargeurCarte(texture);
                // Sous le blockout, c'est la référence qu'on pose (l'image « plan »), pas le plan en couleurs.
                string affichee = string.IsNullOrEmpty(ImagePlan()) ? image : ImagePlan();
                var carte = GenerateurBlockout.Generer(texture, affichee, demande.legende, largeur, demande.toleranceCouleur, demande.cellule, nomCarte, out string resume);
                resume = echelleTexte + " " + resume;
                Dossiers.Creer(Dossiers.DossierCarte(nomCarte));
                File.WriteAllText(cheminCarte, JsonUtility.ToJson(carte, true));
                AssetDatabase.ImportAsset(cheminCarte);
                planDeClaudeLu = false;
                bilan = resume;
                AnalyserPlan();
                Sauver();
                EditorApplication.delayCall += AppliquerCarte;
            }
            catch (Exception e)
            {
                bilan = "Erreur en générant le blockout : " + e.Message;
                Debug.LogException(e);
            }
            Repaint();
        }

        PlanJson PlanDeClaude()
        {
            string chemin = Dossiers.CheminCarte(nomCarte);
            if (!File.Exists(chemin)) return null;
            var date = File.GetLastWriteTimeUtc(chemin);
            if (planDeClaudeLu && date == planDeClaudeDate) return planDeClaude;
            try { planDeClaude = JsonUtility.FromJson<CarteJson>(File.ReadAllText(chemin))?.plan; }
            catch { planDeClaude = null; }
            planDeClaudeDate = date;
            planDeClaudeLu = true;
            return planDeClaude;
        }

        // ───────────────────────── L'aperçu du plan à l'échelle ─────────────────────────

        const float HauteurBonhomme = 1.8f;
        static readonly float[] LongueursBarre = { 1f, 2f, 5f, 10f, 20f, 50f, 100f, 200f, 500f, 1000f, 2000f };
        static readonly Color CouleurBonhomme = new Color(1f, 0.55f, 0.1f), Ombre = new Color(0f, 0f, 0f, 0.8f);
        static GUIStyle styleEtiquette, styleEtiquetteOmbre;

        // La vue d'ensemble (l'image étirée aux proportions largeur × profondeur, comme dans la scène) et une loupe
        // autour du bonhomme, qui fait 1,80 m : on voit tout de suite si une rue ou une maison a la bonne taille.
        void DessinerApercuPlan(PlanJson plan, Texture2D texture)
        {
            if (!texture)
            {
                EditorGUILayout.HelpBox("L'image du plan n'est pas encore importée.", MessageType.None);
                return;
            }
            styleEtiquette ??= new GUIStyle(EditorStyles.miniBoldLabel) { normal = { textColor = Color.white } };
            styleEtiquetteOmbre ??= new GUIStyle(EditorStyles.miniBoldLabel) { normal = { textColor = Color.black } };

            EditorGUILayout.Space(4);
            EditorGUILayout.LabelField("Aperçu à l'échelle — clique ou glisse sur la vue d'ensemble pour y mettre le bonhomme (1,80 m)", EditorStyles.miniBoldLabel);
            float rapport = plan.largeur / plan.profondeur;
            float disponible = Mathf.Max(120f, EditorGUIUtility.currentViewWidth - 44f);
            float largeurPx = Mathf.Min(disponible, 320f * rapport);
            var ensemble = GUILayoutUtility.GetRect(largeurPx, Mathf.Max(8f, largeurPx / rapport), GUILayout.ExpandWidth(false));
            var tout = new Rect(0f, 0f, 1f, 1f);
            // La loupe est carrée en mètres, et reste dans l'image.
            float metres = Mathf.Min(loupeMetres, plan.largeur, plan.profondeur);
            float fractionX = metres / plan.largeur, fractionZ = metres / plan.profondeur;
            var zoneLoupe = new Rect(Mathf.Clamp(bonhomme.x - fractionX / 2f, 0f, 1f - fractionX),
                Mathf.Clamp(bonhomme.y - fractionZ / 2f, 0f, 1f - fractionZ), fractionX, fractionZ);
            DessinerVuePlan(ensemble, texture, tout, plan);
            var contour = VersPixels(ensemble, tout, zoneLoupe);
            Cadre(new Rect(contour.x - 1f, contour.y - 1f, contour.width + 2f, contour.height + 2f), Ombre);
            Cadre(contour, Color.white);

            var e = Event.current;
            if ((e.type == EventType.MouseDown || e.type == EventType.MouseDrag) && e.button == 0 && ensemble.Contains(e.mousePosition))
            {
                bonhomme = new Vector2(Mathf.Clamp01((e.mousePosition.x - ensemble.x) / ensemble.width),
                    Mathf.Clamp01((e.mousePosition.y - ensemble.y) / ensemble.height));
                e.Use();
                Repaint();
            }
            else if (e.type == EventType.MouseMove && ensemble.Contains(e.mousePosition)) Repaint();

            EditorGUILayout.BeginHorizontal();
            var loupe = GUILayoutUtility.GetRect(240f, 240f, GUILayout.ExpandWidth(false));
            DessinerVuePlan(loupe, texture, zoneLoupe, plan);
            EditorGUILayout.BeginVertical();
            loupeMetres = EditorGUILayout.Slider(new GUIContent("Loupe (m)", "Ce que la loupe montre, en mètres de côté."), loupeMetres, 5f, 300f);
            Vector2 scene = VersScene(plan, bonhomme);
            EditorGUILayout.LabelField($"Bonhomme : x = {scene.x:0}, z = {scene.y:0} (repère de la scène)");
            if (ensemble.Contains(e.mousePosition))
            {
                Vector2 souris = VersScene(plan, new Vector2((e.mousePosition.x - ensemble.x) / ensemble.width, (e.mousePosition.y - ensemble.y) / ensemble.height));
                EditorGUILayout.LabelField($"Souris : x = {souris.x:0}, z = {souris.y:0}");
            }
            else EditorGUILayout.LabelField(" ");
            EditorGUILayout.LabelField("Si l'échelle te paraît fausse, dis-le dans un retour (« la rue principale fait 10 m »).", EditorStyles.wordWrappedMiniLabel);
            EditorGUILayout.EndVertical();
            EditorGUILayout.EndHorizontal();
        }

        // Dessine la partie « zone » de l'image (fractions depuis le coin haut-gauche) dans « cadre », avec une barre
        // d'échelle et le bonhomme s'il est dans la zone.
        void DessinerVuePlan(Rect cadre, Texture2D texture, Rect zone, PlanJson plan)
        {
            if (Event.current.type != EventType.Repaint) return;
            GUI.BeginClip(cadre);
            var local = new Rect(0f, 0f, cadre.width, cadre.height);
            EditorGUI.DrawRect(local, new Color(0.12f, 0.12f, 0.12f));
            // Les coordonnées de texture de Unity partent du bas de l'image.
            GUI.DrawTextureWithTexCoords(local, texture, new Rect(zone.x, 1f - zone.y - zone.height, zone.width, zone.height));
            float pxParMetre = local.width / (zone.width * plan.largeur);

            // La barre d'échelle : la plus longue des longueurs rondes qui tient dans 40 % de la largeur.
            float longueur = LongueursBarre[0];
            foreach (float l in LongueursBarre) if (l * pxParMetre <= local.width * 0.4f) longueur = l;
            float barre = longueur * pxParMetre, x = 8f, y = local.height - 10f;
            EditorGUI.DrawRect(new Rect(x - 1f, y - 1f, barre + 2f, 5f), Ombre);
            EditorGUI.DrawRect(new Rect(x, y, barre, 3f), Color.white);
            Etiquette(new Vector2(x, y - 17f), $"{longueur:0} m");

            // Le bonhomme, les pieds au point choisi (un simple point s'il est trop petit pour être dessiné).
            var pieds = new Vector2((bonhomme.x - zone.x) / zone.width * local.width, (bonhomme.y - zone.y) / zone.height * local.height);
            if (local.Contains(pieds))
            {
                float hauteur = HauteurBonhomme * pxParMetre;
                if (hauteur >= 4f)
                {
                    DessinerBonhomme(pieds + new Vector2(0f, 1f), hauteur + 2f, Ombre);
                    DessinerBonhomme(pieds, hauteur, CouleurBonhomme);
                }
                else
                {
                    Disque(pieds, 4f, Ombre);
                    Disque(pieds, 3f, CouleurBonhomme);
                }
            }
            GUI.EndClip();
        }

        // Un bonhomme vu de face, les pieds au point donné : tête, tronc, bras, jambes (des rectangles, qui suivent
        // le défilement de la fenêtre, contrairement aux Handles).
        static void DessinerBonhomme(Vector2 pieds, float h, Color couleur)
        {
            Disque(new Vector2(pieds.x, pieds.y - 0.89f * h), 0.11f * h, couleur);
            EditorGUI.DrawRect(new Rect(pieds.x - 0.15f * h, pieds.y - 0.78f * h, 0.30f * h, 0.38f * h), couleur);
            EditorGUI.DrawRect(new Rect(pieds.x - 0.24f * h, pieds.y - 0.76f * h, 0.08f * h, 0.34f * h), couleur);
            EditorGUI.DrawRect(new Rect(pieds.x + 0.16f * h, pieds.y - 0.76f * h, 0.08f * h, 0.34f * h), couleur);
            EditorGUI.DrawRect(new Rect(pieds.x - 0.14f * h, pieds.y - 0.42f * h, 0.11f * h, 0.42f * h), couleur);
            EditorGUI.DrawRect(new Rect(pieds.x + 0.03f * h, pieds.y - 0.42f * h, 0.11f * h, 0.42f * h), couleur);
        }

        // Un disque approché par trois rectangles.
        static void Disque(Vector2 centre, float r, Color couleur)
        {
            EditorGUI.DrawRect(new Rect(centre.x - r, centre.y - 0.6f * r, 2f * r, 1.2f * r), couleur);
            EditorGUI.DrawRect(new Rect(centre.x - 0.8f * r, centre.y - 0.85f * r, 1.6f * r, 1.7f * r), couleur);
            EditorGUI.DrawRect(new Rect(centre.x - 0.5f * r, centre.y - r, r, 2f * r), couleur);
        }

        static void Cadre(Rect r, Color couleur)
        {
            EditorGUI.DrawRect(new Rect(r.x, r.y, r.width, 1f), couleur);
            EditorGUI.DrawRect(new Rect(r.x, r.yMax - 1f, r.width, 1f), couleur);
            EditorGUI.DrawRect(new Rect(r.x, r.y, 1f, r.height), couleur);
            EditorGUI.DrawRect(new Rect(r.xMax - 1f, r.y, 1f, r.height), couleur);
        }

        static void Etiquette(Vector2 position, string texte)
        {
            var rect = new Rect(position.x, position.y, 140f, 16f);
            GUI.Label(new Rect(rect.x + 1f, rect.y + 1f, rect.width, rect.height), texte, styleEtiquetteOmbre);
            GUI.Label(rect, texte, styleEtiquette);
        }

        // Le rectangle « partie » (fractions de l'image) en pixels, dans un cadre qui montre « zone ».
        static Rect VersPixels(Rect cadre, Rect zone, Rect partie) => new Rect(
            cadre.x + (partie.x - zone.x) / zone.width * cadre.width, cadre.y + (partie.y - zone.y) / zone.height * cadre.height,
            partie.width / zone.width * cadre.width, partie.height / zone.height * cadre.height);

        // Un point de l'image (fractions depuis le coin haut-gauche) → (x, z) dans la scène, comme dans CARTOGRAPHE.md.
        static Vector2 VersScene(PlanJson plan, Vector2 fraction) =>
            new Vector2(plan.centreX + (fraction.x - 0.5f) * plan.largeur, plan.centreZ + (0.5f - fraction.y) * plan.profondeur);

        void DessinerRetours()
        {
            EditorGUILayout.Space(6);
            int aTraiter = demande.retours.Count(r => !r.fait);
            voletRetours = EditorGUILayout.Foldout(voletRetours, $"Retours : ce qui ne va pas ({aTraiter} à traiter)", true);
            if (!voletRetours) return;

            var selection = Selection.activeGameObject;
            var element = selection ? selection.GetComponentInParent<ElementCarte>() : null;
            string cible = element ? $"{element.id} — {element.etiquette}" : selection ? $"{selection.name} (hors carte)" : "rien (retour général)";
            EditorGUILayout.LabelField("Sélection", cible);
            if (element)
            {
                string texteVerrou = element.verrouille ? "Validé : Claude n'y touche plus (cliquer pour déverrouiller)" : "Valider cet élément : Claude n'y touchera plus";
                bool verrou = GUILayout.Toggle(element.verrouille, texteVerrou, "Button");
                if (verrou != element.verrouille)
                {
                    Undo.RecordObject(element, "Cartographe : validation");
                    element.verrouille = verrou;
                    EditorUtility.SetDirty(element);
                }
            }
            texteRetour = EditorGUILayout.TextArea(texteRetour, GUILayout.MinHeight(40));
            using (new EditorGUI.DisabledScope(string.IsNullOrWhiteSpace(texteRetour)))
            {
                if (GUILayout.Button(selection ? "Ajouter ce retour sur la sélection" : "Ajouter ce retour (général)"))
                {
                    AjouterRetour(element ? element.id : "", element || !selection ? "" : selection.name,
                        selection ? selection.transform.position : Vector3.zero, texteRetour);
                    texteRetour = "";
                    GUI.FocusControl(null);
                }
            }
            ModeRetourAuClic = GUILayout.Toggle(ModeRetourAuClic, "Ctrl+clic dans la vue Scene : un retour à cet endroit", "Button");

            int aSupprimer = -1;
            for (int i = 0; i < demande.retours.Length; i++)
            {
                var retour = demande.retours[i];
                EditorGUILayout.BeginHorizontal();
                retour.fait = EditorGUILayout.Toggle(retour.fait, GUILayout.Width(18));
                string visee = !string.IsNullOrEmpty(retour.element) ? retour.element
                    : !string.IsNullOrEmpty(retour.objet) ? retour.objet : $"({retour.x:0}, {retour.z:0})";
                EditorGUILayout.LabelField($"{retour.id} · {visee}", GUILayout.Width(150));
                GUI.SetNextControlName("retour-" + retour.id);
                retour.texte = EditorGUILayout.TextField(retour.texte ?? "");
                if (GUILayout.Button("Voir", GUILayout.Width(44))) Voir(retour);
                if (GUILayout.Button("✕", GUILayout.Width(22))) aSupprimer = i;
                EditorGUILayout.EndHorizontal();
                if (aFocaliser == retour.id)
                {
                    EditorGUI.FocusTextInControl("retour-" + retour.id);
                    aFocaliser = null;
                }
            }
            if (aSupprimer >= 0)
            {
                demande.retours = demande.retours.Where((_, i) => i != aSupprimer).ToArray();
                SauverBientot();
                SceneView.RepaintAll();
            }
            if (demande.retours.Any(r => r.fait) && GUILayout.Button("Enlever les retours faits"))
            {
                demande.retours = demande.retours.Where(r => !r.fait).ToArray();
                SauverBientot();
                SceneView.RepaintAll();
            }
        }

        void Voir(RetourJson retour)
        {
            var element = string.IsNullOrEmpty(retour.element) ? null : ApplicateurCarte.TrouverElement(nomCarte, retour.element);
            if (element) Selection.activeGameObject = element.gameObject;
            var vue = SceneView.lastActiveSceneView;
            if (vue) vue.Frame(new Bounds(new Vector3(retour.x, retour.y, retour.z), Vector3.one * 30f), false);
        }

        RetourJson AjouterRetour(string element, string objet, Vector3 position, string texte)
        {
            var retour = new RetourJson
            {
                id = "r" + demande.prochainRetour++, element = element ?? "", objet = objet ?? "",
                x = position.x, y = position.y, z = position.z, texte = texte ?? "", date = DateTime.Now.ToString("yyyy-MM-dd HH:mm"),
            };
            demande.retours = demande.retours.Append(retour).ToArray();
            SauverBientot();
            SceneView.RepaintAll();
            return retour;
        }

        // Un retour posé d'un Ctrl+clic dans la vue Scene : sur l'élément touché s'il y en a un, et le texte reste à écrire.
        public void AjouterRetourAuPoint(Vector3 point, GameObject touche)
        {
            if (demande == null) return;
            var element = touche ? touche.GetComponentInParent<ElementCarte>() : null;
            string objet = !element && touche && !touche.GetComponent<Terrain>() ? touche.name : "";
            var retour = AjouterRetour(element ? element.id : "", objet, point, "");
            aFocaliser = retour.id;
            voletRetours = true;
            Focus();
            Repaint();
        }

        void DessinerEnvoi()
        {
            EditorGUILayout.Space(10);
            EditorGUILayout.LabelField("Envoyer à Claude", EditorStyles.boldLabel);
            string dossiers = EditorPrefs.GetString(CleDossiersPrefabs, DossiersPrefabsParDefaut);
            string nouveaux = EditorGUILayout.TextField(new GUIContent("Dossiers de prefabs", "Séparés par des points-virgules : le catalogue envoyé à Claude liste les prefabs de ces dossiers."), dossiers);
            if (nouveaux != dossiers) EditorPrefs.SetString(CleDossiersPrefabs, nouveaux);
            if (GUILayout.Button("Préparer la demande (demande.json + catalogue des prefabs)", GUILayout.Height(28))) Envoyer();
            if (!string.IsNullOrEmpty(demande.dateEnvoi))
            {
                string phrase = $"Lis {Dossiers.CheminDemande(nomCarte)} et fais la carte.";
                EditorGUILayout.LabelField("Dernière demande", demande.dateEnvoi);
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.SelectableLabel(phrase, EditorStyles.textField, GUILayout.Height(18));
                if (GUILayout.Button("Copier", GUILayout.Width(60))) EditorGUIUtility.systemCopyBuffer = phrase;
                EditorGUILayout.EndHorizontal();
            }
        }

        string[] DossiersPrefabs() =>
            EditorPrefs.GetString(CleDossiersPrefabs, DossiersPrefabsParDefaut).Split(';').Select(d => d.Trim()).Where(d => d.Length > 0).ToArray();

        void Envoyer()
        {
            demande.scene = Dossiers.CheminScene(nomCarte);
            demande.dateEnvoi = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
            demande.elements = ApplicateurCarte.Etat(nomCarte);
            demande.terrain = ApplicateurCarte.InfosTerrain();
            demande.catalogue = CatalogueCartographe.Ecrire(DossiersPrefabs());
            Sauver();
            AssetDatabase.ImportAsset(Dossiers.CheminDemande(nomCarte));
            bilan = $"Demande prête : {demande.images.Length} image(s), {demande.retours.Count(r => !r.fait)} retour(s) à traiter, " +
                    $"{demande.elements.Length} élément(s) dans la scène. Copie la phrase ci-dessus et donne-la à Claude.";
        }

        void DessinerCarteDeClaude()
        {
            EditorGUILayout.Space(10);
            voletClaude = EditorGUILayout.Foldout(voletClaude, "Dans la scène (carte.json)", true);
            if (!voletClaude) return;
            string chemin = Dossiers.CheminCarte(nomCarte);
            if (!File.Exists(chemin))
                EditorGUILayout.HelpBox($"Pas encore de carte : Claude l'écrira dans {chemin}, et elle sera appliquée dans la scène.", MessageType.Info);
            else
            {
                EditorGUILayout.LabelField("carte.json", File.GetLastWriteTime(chemin).ToString("dd/MM HH:mm:ss"));
                bool ici = ApplicateurCarte.SceneDeLaCarteOuverte(nomCarte) && ApplicateurCarte.TrouverRacine(nomCarte);
                EditorGUILayout.LabelField("Dans sa scène", ici ? "appliquée" : "pas encore appliquée (ou sa scène n'est pas ouverte)");
            }
            bool auto = EditorPrefs.GetBool(CleAuto, true);
            bool nouveauAuto = EditorGUILayout.Toggle(new GUIContent("Appliquer automatiquement", "Dès que carte.json change, tant que cette fenêtre est ouverte."), auto);
            if (nouveauAuto != auto) EditorPrefs.SetBool(CleAuto, nouveauAuto);
            bool ids = AfficherIdentifiants;
            bool nouveauxIds = EditorGUILayout.Toggle("Identifiants dans la vue Scene", ids);
            if (nouveauxIds != ids)
            {
                EditorPrefs.SetBool(CleIdentifiants, nouveauxIds);
                SceneView.RepaintAll();
            }
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Appliquer maintenant", GUILayout.Height(24))) EditorApplication.delayCall += AppliquerCarte;
            if (GUILayout.Button("Voir la carte de dessus", GUILayout.Height(24))) VoirDeDessus();
            EditorGUILayout.EndHorizontal();
            if (!string.IsNullOrEmpty(messageClaude)) EditorGUILayout.HelpBox("Claude : " + messageClaude, MessageType.Info);
            if (!string.IsNullOrEmpty(bilan)) EditorGUILayout.HelpBox(bilan, MessageType.None);
        }

        // Cadre toute la carte dans la vue Scene, vue de dessus (orthographique) : le blockout d'un coup d'œil.
        void VoirDeDessus()
        {
            var vue = SceneView.lastActiveSceneView;
            if (!vue) return;
            var plan = PlanDeClaude();
            Vector3 centre = Vector3.zero;
            float taille = 300f;
            if (plan != null && plan.largeur > 0f)
            {
                centre = new Vector3(plan.centreX, 0f, plan.centreZ);
                taille = Mathf.Max(plan.largeur, plan.profondeur) * 0.55f;
            }
            else
            {
                var racine = ApplicateurCarte.TrouverRacine(nomCarte);
                if (racine)
                {
                    var bornes = new Bounds(racine.transform.position, Vector3.zero);
                    foreach (var element in racine.GetComponentsInChildren<ElementCarte>()) bornes.Encapsulate(element.transform.position);
                    centre = new Vector3(bornes.center.x, 0f, bornes.center.z);
                    taille = Mathf.Max(bornes.size.x, bornes.size.z, 50f) * 0.55f;
                }
            }
            vue.LookAt(centre, Quaternion.Euler(90f, 0f, 0f), taille, true);
            vue.Repaint();
        }

        void AppliquerCarte()
        {
            string chemin = Dossiers.CheminCarte(nomCarte);
            if (!File.Exists(chemin)) { bilan = "Pas de carte.json."; return; }
            if (EditorApplication.isPlayingOrWillChangePlaymode) { bilan = "Quitte le mode Play pour appliquer la carte."; return; }
            derniereCarteVue = File.GetLastWriteTimeUtc(chemin);
            try
            {
                // La carte vit dans sa propre scène : on l'ouvre (ou on la crée) avant d'appliquer.
                if (!ApplicateurCarte.OuvrirOuCreerScene(nomCarte))
                {
                    bilan = "Application annulée : la scène en cours n'a pas été enregistrée.";
                    return;
                }
                string json = File.ReadAllText(chemin);
                bilan = ApplicateurCarte.Appliquer(nomCarte, json, DossiersPrefabs(), demande, ImagePlan());
                messageClaude = MessageDeClaude();
                EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
                Sauver();
                OublierElements();
                SceneView.RepaintAll();
            }
            catch (Exception e)
            {
                bilan = "Erreur en appliquant carte.json : " + e.Message;
                Debug.LogException(e);
            }
            Repaint();
        }

        // Toutes les secondes : carte.json a-t-il changé ? (Claude l'écrit pendant que la fenêtre est ouverte.)
        void Guetter()
        {
            if (EditorApplication.timeSinceStartup < prochaineVerification) return;
            prochaineVerification = EditorApplication.timeSinceStartup + 1.0;
            if (demande == null || string.IsNullOrEmpty(nomCarte)) return;
            bool auto = EditorPrefs.GetBool(CleAuto, true);

            // Le plan en couleurs écrit par Claude : on en refait le blockout (qui écrit et applique carte.json).
            string blockout = Dossiers.CheminBlockout(nomCarte);
            if (File.Exists(blockout))
            {
                var dateBlockout = File.GetLastWriteTimeUtc(blockout);
                // Le fichier peut être en cours d'écriture : on attend qu'il n'ait plus bougé depuis une seconde.
                if (dateBlockout != derniereBlockoutVue && (DateTime.UtcNow - dateBlockout).TotalSeconds >= 1.0)
                {
                    derniereBlockoutVue = dateBlockout;
                    if (auto)
                    {
                        if (EditorApplication.isPlayingOrWillChangePlaymode) bilan = "blockout.png a changé : quitte le mode Play pour le générer.";
                        else { GenererBlockout(false); return; }
                    }
                    else bilan = "blockout.png a changé : « Générer le blockout » pour le voir dans la scène.";
                    Repaint();
                }
            }

            string chemin = Dossiers.CheminCarte(nomCarte);
            if (!File.Exists(chemin)) return;
            var date = File.GetLastWriteTimeUtc(chemin);
            if (date == derniereCarteVue) return;
            if ((DateTime.UtcNow - date).TotalSeconds < 1.0) return;
            if (auto) AppliquerCarte();
            else
            {
                derniereCarteVue = date;
                bilan = "carte.json a changé : « Appliquer maintenant » pour le voir dans la scène.";
                Repaint();
            }
        }
    }
}

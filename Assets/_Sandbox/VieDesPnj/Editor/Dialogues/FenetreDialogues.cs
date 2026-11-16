using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Experimental.GraphView;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Ranch.Editeur
{
    // L'éditeur visuel des dialogues (« Ranch > Dialogues », 2026-11-09, partie 1 : cartes, photos, choix, liens).
    // En haut : le dialogue ouvert, son nom (le nœud que le PNJ lance), le personnage qui parle par défaut, « Nouveau dialogue ».
    // Dans le graphe : clic droit dans le vide pour ajouter une carte (Réplique, Fin, Cabine d'essayage), glisser pour déplacer,
    // molette pour zoomer, tirer d'une prise (●) à une carte pour relier, Suppr pour effacer. Chaque modification est enregistrée
    // dans l'asset (GrapheDialogue) et le fichier Yarn est réécrit (ExportYarn) peu après : le jeu le joue tel quel.
    public partial class FenetreDialogues : EditorWindow
    {
        public const string DossierGraphes = "Assets/_Sandbox/VieDesPnj/Dialogues/Graphes";
        const string CleDernier = "Ranch.Dialogues.Dernier";

        GrapheDialogue graphe;
        VueDialogue vue;
        ObjectField champGraphe, champPersonnage;
        TextField champTitre;
        double exportA = -1;

        [OutilRanch("Ranch/Dialogues")]
        public static void Ouvrir()
        {
            var f = GetWindow<FenetreDialogues>();
            f.titleContent = new GUIContent("Dialogues");
            f.minSize = new Vector2(700, 400);
        }

        void OnEnable()
        {
            wantsMouseMove = true;   // le survol des PNJ sur la carte
            // les onglets : Carte (les PNJ sur la carte) et Dialogue (le graphe)
            var onglets = new Toolbar();
            ongletCarte = new ToolbarToggle { text = "Carte" };
            ongletDialogue = new ToolbarToggle { text = "Dialogue" };
            ongletCarte.RegisterValueChangedCallback(e => { if (e.newValue) Montrer(true); else if (!ongletDialogue.value) ongletCarte.SetValueWithoutNotify(true); });
            ongletDialogue.RegisterValueChangedCallback(e => { if (e.newValue) Montrer(false); else if (!ongletCarte.value) ongletDialogue.SetValueWithoutNotify(true); });
            onglets.Add(ongletCarte);
            onglets.Add(ongletDialogue);
            onglets.Add(new ToolbarSpacer { flex = true });
            boutonPhoto = new ToolbarButton(() => { if (Carte.DessinerPlan()) carteVue.MarkDirtyRepaint(); }) { text = "Redessiner le plan" };
            onglets.Add(boutonPhoto);
            rootVisualElement.Add(onglets);

            carteVue = new IMGUIContainer(DessinerCarte) { style = { flexGrow = 1 } };
            rootVisualElement.Add(carteVue);
            panneauDialogue = new VisualElement { style = { flexGrow = 1 } };
            rootVisualElement.Add(panneauDialogue);

            var barre = new Toolbar();
            champGraphe = new ObjectField("Dialogue") { objectType = typeof(GrapheDialogue), allowSceneObjects = false };
            champGraphe.style.minWidth = 300;
            champGraphe.RegisterValueChangedCallback(e => Charger(e.newValue as GrapheDialogue));
            barre.Add(champGraphe);
            champTitre = new TextField("Nom") { isDelayed = true };
            champTitre.style.minWidth = 220;
            champTitre.RegisterValueChangedCallback(e =>
            {
                if (!graphe || string.IsNullOrWhiteSpace(e.newValue)) return;
                Undo.RecordObject(graphe, "Nom du dialogue");
                string ancien = ExportYarn.Chemin(graphe);
                graphe.titre = e.newValue.Trim();
                if (ancien != ExportYarn.Chemin(graphe) && File.Exists(ancien)) AssetDatabase.DeleteAsset(ancien);
                Modifie();
            });
            barre.Add(champTitre);
            champPersonnage = new ObjectField("Qui parle") { objectType = typeof(ProfilPnj), allowSceneObjects = false };
            champPersonnage.style.minWidth = 260;
            champPersonnage.RegisterValueChangedCallback(e =>
            {
                if (!graphe) return;
                Undo.RecordObject(graphe, "Personnage du dialogue");
                graphe.personnage = e.newValue as ProfilPnj;
                Modifie();
                vue?.Recharger();
            });
            barre.Add(champPersonnage);
            barre.Add(new ToolbarSpacer { flex = true });
            barre.Add(new ToolbarButton(() => vue?.Ranger()) { text = "Ranger les cartes", tooltip = "Range les cartes en colonnes, dans l'ordre du dialogue (Ctrl+Z pour revenir)." });
            barre.Add(new ToolbarButton(Nouveau) { text = "Nouveau dialogue" });
            panneauDialogue.Add(barre);

            // à gauche : tous les personnages (photo, nom) ; à droite : le graphe de celui qu'on a choisi
            var rangee = new VisualElement { style = { flexDirection = FlexDirection.Row, flexGrow = 1 } };
            var cote = new VisualElement { style = { width = 230, backgroundColor = new Color(0.2f, 0.19f, 0.18f) } };
            var titreListe = new Label("Personnages") { style = { unityFontStyleAndWeight = FontStyle.Bold, marginLeft = 6, marginTop = 6 } };
            cote.Add(titreListe);
            recherche = new ToolbarSearchField();
            recherche.style.width = 218;
            recherche.RegisterValueChangedCallback(_ => RemplirListe());
            cote.Add(recherche);
            liste = new ScrollView();
            liste.style.flexGrow = 1;
            cote.Add(liste);
            rangee.Add(cote);

            var zone = new VisualElement { style = { flexGrow = 1 } };
            vue = new VueDialogue(this);
            vue.StretchToParentSize();
            zone.Add(vue);
            zone.Add(ConstruireAccueil());   // par-dessus : les blocs du personnage (Dialogue de base, Missions ; PanneauMissions.cs)
            sansDialogue =new VisualElement { style = { position = Position.Absolute, left = 0, right = 0, top = 0, bottom = 0, alignItems = Align.Center, justifyContent = Justify.Center } };
            sansDialogue.Add(boutonCreer = new Button(CreerPourLePersonnage) { style = { height = 40, fontSize = 15, paddingLeft = 16, paddingRight = 16 } });
            zone.Add(sansDialogue);
            rangee.Add(zone);
            panneauDialogue.Add(rangee);

            var commercant = DialogueDuCommercant();
            var dernier = AssetDatabase.LoadAssetAtPath<GrapheDialogue>(EditorPrefs.GetString(CleDernier, ""));
            Charger(dernier ? dernier : commercant);
            RemplirListe();
            Montrer(EditorPrefs.GetBool(CleOnglet, true));
            EditorApplication.hierarchyChanged += QuandLaSceneChange;
            Undo.undoRedoPerformed += ApresAnnulation;
            EditorApplication.update += ExporterPlusTard;
        }

        void OnDisable()
        {
            EditorApplication.hierarchyChanged -= QuandLaSceneChange;
            Undo.undoRedoPerformed -= ApresAnnulation;
            EditorApplication.update -= ExporterPlusTard;
            if (exportA > 0 && graphe) ExportYarn.Ecrire(graphe);
        }

        void ApresAnnulation()
        {
            if (!graphe) return;
            vue.Recharger();
            RemplirMissions();
            Modifie();
        }

        public GrapheDialogue Graphe => graphe;

        void Charger(GrapheDialogue g)
        {
            graphe = g;
            champGraphe.SetValueWithoutNotify(g);
            champTitre.SetValueWithoutNotify(g ? g.titre : "");
            champPersonnage.SetValueWithoutNotify(g ? g.personnage : null);
            if (g) EditorPrefs.SetString(CleDernier, AssetDatabase.GetAssetPath(g));
            if (g && g.ConvertirAnciennesCartes()) { EditorUtility.SetDirty(g); AssetDatabase.SaveAssetIfDirty(g); }
            if (g) BonjourRebonjour(g);
            if (g) ExportYarn.Ecrire(g);   // à jour (ex. les fiches #qui ajoutées le 2026-11-09) ; rien n'est écrit si rien n'a changé
            // un dialogue dont le personnage n'a pas encore de dialogue relié : on les relie
            if (g && g.personnage && !g.personnage.dialogue)
            {
                g.personnage.dialogue = g;
                EditorUtility.SetDirty(g.personnage);
            }
            if (g) personnageChoisi = g.personnage;
            Verrouiller(g && g.personnage && g.personnage.dialogue == g);
            sansDialogue.style.display = g ? DisplayStyle.None : DisplayStyle.Flex;
            vue.Recharger();
            MontrerAccueil();   // d'abord ses blocs ; un clic sur un bloc montre ses cartes
            MarquerListe();
        }

        // Le dialogue d'un personnage : son nom et celui qui parle viennent de sa fiche, on ne les change pas ici (2026-11-09,
        // demande de Benjamin) ; un renommage de la fiche suit tout seul. Seul un dialogue à plusieurs (« Nouveau dialogue ») se règle.
        void Verrouiller(bool duPersonnage)
        {
            champTitre.style.display = duPersonnage ? DisplayStyle.None : DisplayStyle.Flex;
            champPersonnage.SetEnabled(!duPersonnage);
        }

        // Une fiche a changé (renommée…) : la liste et les cartes reprennent son nom.
        public void Rafraichir()
        {
            if (champGraphe == null) return;
            RemplirListe();
            if (graphe) { vue.Recharger(); RemplirMissions(); }
            else if (personnageChoisi) boutonCreer.text = $"Créer le dialogue de {personnageChoisi.nom}";
        }

        // ───── l'onglet Carte ─────

        const string CleOnglet = "Ranch.Dialogues.OngletCarte";
        ToolbarToggle ongletCarte, ongletDialogue;
        ToolbarButton boutonPhoto;
        IMGUIContainer carteVue;
        VisualElement panneauDialogue;
        CarteDesPnj carte;
        CarteDesPnj Carte => carte ? carte : carte = CarteDesPnj.Obtenir();
        float zoom = 1f;
        Vector2 decalage;          // en pixels de la vue
        bool photoDemandee;

        void Montrer(bool laCarte)
        {
            ongletCarte.SetValueWithoutNotify(laCarte);
            ongletDialogue.SetValueWithoutNotify(!laCarte);
            carteVue.style.display = laCarte ? DisplayStyle.Flex : DisplayStyle.None;
            panneauDialogue.style.display = laCarte ? DisplayStyle.None : DisplayStyle.Flex;
            boutonPhoto.style.display = laCarte ? DisplayStyle.Flex : DisplayStyle.None;
            EditorPrefs.SetBool(CleOnglet, laCarte);
            if (laCarte && Carte.RelirePnj()) AssetDatabase.SaveAssetIfDirty(Carte);
            carteVue.MarkDirtyRepaint();
        }

        void QuandLaSceneChange()
        {
            if (carteVue == null || carteVue.style.display == DisplayStyle.None) return;
            if (Carte.RelirePnj()) carteVue.MarkDirtyRepaint();
        }

        // Scène (x, z) → point de la vue ; le nord en haut.
        Vector2 VersVue(Vector2 scene, Rect vue)
        {
            var c = Carte.couverture;
            float echelle = Mathf.Min(vue.width / c.width, vue.height / c.height) * zoom;
            return new Vector2(vue.center.x + (scene.x - c.center.x) * echelle, vue.center.y - (scene.y - c.center.y) * echelle) + decalage;
        }

        float Echelle(Rect vue) => Mathf.Min(vue.width / Carte.couverture.width, vue.height / Carte.couverture.height) * zoom;

        void DessinerCarte()
        {
            var vue = new Rect(0, 0, carteVue.contentRect.width, carteVue.contentRect.height);
            EditorGUI.DrawRect(vue, new Color(0.09f, 0.13f, 0.17f));
            var c = Carte.couverture;
            float e = Echelle(vue);
            var bas = VersVue(new Vector2(c.xMin, c.yMin), vue);
            var rectCarte = new Rect(bas.x, bas.y - c.height * e, c.width * e, c.height * e);
            if (Carte.PlanPret) GUI.DrawTexture(rectCarte, Carte.photo, ScaleMode.StretchToFill);
            else if (CarteDesPnj.CarteOuverte && Event.current.type == EventType.Repaint && !photoDemandee)
            {
                // la carte principale est ouverte et il n'y a pas encore de plan : on le dessine tout seul (une fois)
                photoDemandee = true;
                EditorApplication.delayCall += () => { if (Carte.DessinerPlan()) carteVue.MarkDirtyRepaint(); };
            }
            else if (!CarteDesPnj.CarteOuverte)
                GUI.Label(new Rect(10, 6, 600, 20), "Pas encore de plan : ouvre la scène CartePrincipale (il se dessine tout seul).", EditorStyles.whiteLabel);

            // les zones : un rectangle léger et leur nom
            // les espaces : une teinte légère, un contour net, et leur nom en gros, centré, sur une étiquette sombre (lisible à tout zoom)
            var styleZone = new GUIStyle(EditorStyles.boldLabel)
            {
                alignment = TextAnchor.MiddleCenter, fontSize = Mathf.Clamp((int)(11 + 2 * zoom), 12, 22), wordWrap = false,
                normal = { textColor = new Color(0.95f, 0.98f, 1f) },
            };
            foreach (var z in Carte.zones)
            {
                var a = VersVue(new Vector2(z.rect.xMin, z.rect.yMax), vue);
                var r = new Rect(a.x, a.y, z.rect.width * e, z.rect.height * e);
                if (!r.Overlaps(vue)) continue;
                EditorGUI.DrawRect(r, new Color(0.45f, 0.75f, 0.9f, 0.10f));
                Handles.DrawSolidRectangleWithOutline(r, new Color(0, 0, 0, 0), new Color(0.55f, 0.82f, 0.95f, 0.75f));
            }
            foreach (var z in Carte.zones)   // les noms par-dessus les contours de tous les espaces
            {
                var a = VersVue(new Vector2(z.rect.center.x, z.rect.center.y), vue);
                var mesure = styleZone.CalcSize(new GUIContent(z.nom));
                var etiquette = new Rect(a.x - mesure.x / 2 - 6, a.y - mesure.y / 2 - 2, mesure.x + 12, mesure.y + 4);
                if (!etiquette.Overlaps(vue)) continue;
                EditorGUI.DrawRect(etiquette, new Color(0.06f, 0.09f, 0.13f, 0.82f));
                GUI.Label(etiquette, z.nom, styleZone);
            }

            // les PNJ : leur photo et leur prénom ; clic = leur dialogue
            var styleNom = new GUIStyle(EditorStyles.boldLabel) { alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.white } };
            float taille = Mathf.Clamp(26f * Mathf.Sqrt(zoom), 22f, 56f);
            var evt = Event.current;
            CarteDesPnj.Pnj survole = null;
            foreach (var p in Carte.pnj)
            {
                var ou = VersVue(p.position, vue);
                var r = new Rect(ou.x - taille / 2, ou.y - taille / 2, taille, taille);
                if (!r.Overlaps(vue)) continue;
                bool dessus = r.Contains(evt.mousePosition);
                if (dessus) survole = p;
                EditorGUI.DrawRect(new Rect(r.x - 2, r.y - 2, r.width + 4, r.height + 4), dessus ? new Color(0.86f, 0.62f, 0.22f) : new Color(0.98f, 0.945f, 0.875f));
                var image = PortraitsPnj.Obtenir(p.fiche);
                if (image) GUI.DrawTexture(r, image, ScaleMode.ScaleAndCrop);
                else EditorGUI.DrawRect(r, new Color(0.45f, 0.29f, 0.18f));
                var etiquette = new Rect(ou.x - 70, r.yMax + 2, 140, 18);
                EditorGUI.DrawRect(new Rect(etiquette.center.x - styleNom.CalcSize(new GUIContent(p.nom)).x / 2 - 4, etiquette.y, styleNom.CalcSize(new GUIContent(p.nom)).x + 8, 18), new Color(0, 0, 0, 0.6f));
                GUI.Label(etiquette, p.nom, styleNom);
            }

            // la souris : molette = zoom (autour du pointeur), clic droit ou milieu glissé = se déplacer, clic gauche sur un PNJ = son dialogue
            if (evt.type == EventType.ScrollWheel)
            {
                float avant = zoom;
                zoom = Mathf.Clamp(zoom * (evt.delta.y > 0 ? 0.9f : 1.1f), 0.5f, 12f);
                var centre = vue.center + decalage;
                decalage += (evt.mousePosition - centre) * (1f - zoom / avant);
                evt.Use();
                carteVue.MarkDirtyRepaint();
            }
            else if (evt.type == EventType.MouseDrag && (evt.button == 1 || evt.button == 2))
            {
                decalage += evt.delta;
                evt.Use();
                carteVue.MarkDirtyRepaint();
            }
            else if (evt.type == EventType.MouseDown && evt.button == 0 && survole != null)
            {
                evt.Use();
                if (survole.fiche) { OuvrirPour(survole.fiche); Montrer(false); }
                else Debug.Log($"Carte des PNJ : « {survole.objet} » n'a pas de fiche de personnage (il est tiré au hasard) : donne-lui une fiche pour lui écrire un dialogue.");
            }
            else if (evt.type == EventType.MouseMove) carteVue.MarkDirtyRepaint();
            if (survole != null) EditorGUIUtility.AddCursorRect(vue, MouseCursor.Link);
        }

        // ───── la liste des personnages ─────

        ToolbarSearchField recherche;
        ScrollView liste;
        VisualElement sansDialogue;
        Button boutonCreer;
        ProfilPnj personnageChoisi;
        readonly List<(VisualElement ligne, ProfilPnj fiche)> lignes = new List<(VisualElement, ProfilPnj)>();

        void RemplirListe()
        {
            liste.Clear();
            lignes.Clear();
            string filtre = recherche.value?.Trim().ToLowerInvariant() ?? "";
            var fiches = AssetDatabase.FindAssets("t:ProfilPnj")
                .Select(guid => AssetDatabase.LoadAssetAtPath<ProfilPnj>(AssetDatabase.GUIDToAssetPath(guid)))
                .Where(f => f && (filtre.Length == 0 || f.nom.ToLowerInvariant().Contains(filtre)))
                .OrderBy(f => f.nom);
            foreach (var fiche in fiches)
            {
                var ligne = new VisualElement { style = { flexDirection = FlexDirection.Row, alignItems = Align.Center, paddingLeft = 4, paddingTop = 3, paddingBottom = 3 } };
                var photo = new Image { image = PortraitsPnj.Obtenir(fiche), scaleMode = ScaleMode.ScaleToFit };
                photo.style.width = 40; photo.style.height = 40; photo.style.marginRight = 6;
                ligne.Add(photo);
                var nom = new Label(fiche.nom) { style = { flexGrow = 1 } };
                ligne.Add(nom);
                if (!fiche.dialogue) ligne.Add(new Label("sans dialogue") { style = { color = new Color(0.6f, 0.6f, 0.6f), fontSize = 10, marginRight = 6 } });
                var f = fiche;
                ligne.RegisterCallback<MouseDownEvent>(_ => OuvrirPour(f));
                liste.Add(ligne);
                lignes.Add((ligne, fiche));
            }
            MarquerListe();
        }

        void MarquerListe()
        {
            foreach (var (ligne, fiche) in lignes)
            {
                ligne.style.backgroundColor = fiche == personnageChoisi ? new Color(0.45f, 0.29f, 0.18f) : new Color(0, 0, 0, 0);
                // la photo à jour (une fiche relue est rephotographiée)
                if (ligne.childCount > 0 && ligne[0] is Image photo && fiche) photo.image = PortraitsPnj.Obtenir(fiche);
            }
        }

        // Le dialogue de ce personnage (sinon : « Créer son dialogue »).
        void OuvrirPour(ProfilPnj fiche)
        {
            if (!fiche) return;
            personnageChoisi = fiche;
            if (fiche.dialogue) { Charger(fiche.dialogue); return; }
            graphe = null;
            champGraphe.SetValueWithoutNotify(null);
            champTitre.SetValueWithoutNotify("");
            champPersonnage.SetValueWithoutNotify(fiche);
            Verrouiller(true);
            boutonCreer.text = $"Créer le dialogue de {fiche.nom}";
            sansDialogue.style.display = DisplayStyle.Flex;
            vue.Recharger();
            RemplirMissions();
            MarquerListe();
        }

        void CreerPourLePersonnage()
        {
            var fiche = personnageChoisi;
            if (!fiche) return;
            var g = NouveauGraphe(fiche.nom);
            g.personnage = fiche;
            fiche.dialogue = g;
            EditorUtility.SetDirty(fiche);
            EditorUtility.SetDirty(g);
            AssetDatabase.SaveAssets();
            Charger(g);
            Modifie();
            RemplirListe();
        }

        // Sélectionner un PNJ dans la scène (ou une fiche dans le projet) : son dialogue s'ouvre.
        void OnSelectionChange()
        {
            ProfilPnj fiche = Selection.activeObject as ProfilPnj;
            if (!fiche && Selection.activeGameObject)
            {
                var apparence = Selection.activeGameObject.GetComponentInParent<ApparencePnj>();
                if (apparence) fiche = apparence.Profil;
            }
            if (fiche && fiche != personnageChoisi) OuvrirPour(fiche);
        }

        // Un graphe neuf, au nom unique parmi les dialogues (le nom du nœud Yarn ne doit pas exister deux fois).
        GrapheDialogue NouveauGraphe(string nom)
        {
            Directory.CreateDirectory(DossierGraphes);
            AssetDatabase.Refresh();
            var existants = AssetDatabase.FindAssets("t:GrapheDialogue")
                .Select(guid => AssetDatabase.LoadAssetAtPath<GrapheDialogue>(AssetDatabase.GUIDToAssetPath(guid)))
                .Where(x => x).Select(x => x.Titre).ToHashSet();
            string titre = string.IsNullOrWhiteSpace(nom) ? "Dialogue" : nom.Trim();
            string essai = titre;
            for (int n = 2; existants.Contains(ExportYarn.Titre(essai)); n++) essai = titre + n;
            string chemin = AssetDatabase.GenerateUniqueAssetPath($"{DossierGraphes}/{ExportYarn.Titre(essai)}.asset");
            var g = CreateInstance<GrapheDialogue>();
            g.titre = essai;
            var debut = g.Debut;
            var premiere = g.Ajouter(GrapheDialogue.TypeCarte.Replique, new Vector2(320f, 180f));
            debut.suivante = premiere.id;
            AssetDatabase.CreateAsset(g, chemin);
            return g;
        }

        // Chaque modification : l'asset est marqué, le fichier Yarn réécrit 0,8 s après la dernière (pas à chaque lettre).
        public void Modifie()
        {
            if (!graphe) return;
            EditorUtility.SetDirty(graphe);
            exportA = EditorApplication.timeSinceStartup + 0.8;
        }

        void ExporterPlusTard()
        {
            if (exportA < 0 || EditorApplication.timeSinceStartup < exportA) return;
            exportA = -1;
            if (!graphe) return;
            AssetDatabase.SaveAssetIfDirty(graphe);
            ExportYarn.Ecrire(graphe);
        }

        // Une seule fois (essai « ce que le PNJ sait du joueur », accord de Benjamin le 2026-11-09) : le dialogue du commerçant est
        // refait pour être logique — il ne dit ton prénom que si tu t'es présenté. Copie complète d'avant : Sauvegardes/Commercant-avant-nom.asset.
        //   Début → SI… Connaît le nom du joueur → Oui : « Salut @NomJoueur ! » → question
        //                                         → Non : SI… L'a déjà rencontré → Oui « Ah, rebonjour monsieur ! » / Non « Bonjour monsieur ! »
        //   ces deux-là : « Je m'appelle @NomJoueur. » → FAIRE… Il apprend le nom du joueur → « Enchanté, @NomJoueur ! » → question
        //                 « Bonjour. » → question
        //   question « Vous voulez tester nos habits ? » : ses choix d'avant (essayer → cabine ; retour → « Au revoir ! » 2 s → Fin).
        const string CleCommercant = "Ranch.Dialogues.CommercantSePresenteFait";

        static void BonjourRebonjour(GrapheDialogue g)
        {
            if (EditorPrefs.GetBool(CleCommercant, false) || AssetDatabase.GetAssetPath(g) != $"{DossierGraphes}/Commercant.asset") return;
            EditorPrefs.SetBool(CleCommercant, true);
            if (g.cartes.Exists(c => c.type == GrapheDialogue.TypeCarte.Faire && c.lignes.Exists(l => l.fonction == "apprendre_nom"))) return;

            // ce qu'on garde de l'ancien : les textes de ses choix et de son au revoir
            string texteEssayer = "Oui, je veux tester", texteRetour = "Retour", texteAuRevoir = "Au revoir !";
            foreach (var c in g.cartes)
            {
                if (c.type == GrapheDialogue.TypeCarte.Replique && (c.auto || c.duree > 0f) && !string.IsNullOrWhiteSpace(c.texte)) texteAuRevoir = c.texte;
                if (c.type != GrapheDialogue.TypeCarte.Replique) continue;
                foreach (var ch in c.choix)
                {
                    var cible = g.Trouver(ch.suivante);
                    if (cible == null || string.IsNullOrWhiteSpace(ch.texte)) continue;
                    if (cible.type == GrapheDialogue.TypeCarte.Faire && cible.lignes.Exists(l => l.fonction == "essayage")) texteEssayer = ch.texte;
                    else if (cible.type == GrapheDialogue.TypeCarte.Replique && (cible.auto || cible.duree > 0f)) texteRetour = ch.texte;
                }
            }

            Directory.CreateDirectory("Sauvegardes");
            AssetDatabase.SaveAssetIfDirty(g);
            File.Copy(AssetDatabase.GetAssetPath(g), "Sauvegardes/Commercant-avant-nom.asset", true);
            Undo.RecordObject(g, "Commerçant : il apprend ton nom");

            var debut = g.Debut;
            g.cartes.RemoveAll(c => c != debut);
            debut.position = new Vector2(40f, 300f);
            GrapheDialogue.Carte Replique(string texte, float x, float y)
            {
                var r = g.Ajouter(GrapheDialogue.TypeCarte.Replique, new Vector2(x, y));
                r.texte = texte;
                return r;
            }
            GrapheDialogue.Carte Si(string fonction, float x, float y)
            {
                var s = g.Ajouter(GrapheDialogue.TypeCarte.Si, new Vector2(x, y));
                s.lignes.Add(new GrapheDialogue.Ligne { fonction = fonction });
                return s;
            }

            var siNom = Si("connait_nom", 280f, 300f);
            var salut = Replique("Salut @NomJoueur !", 640f, 20f);
            var siVu = Si("connait", 640f, 440f);
            var rebonjour = Replique("Ah, rebonjour monsieur !", 1000f, 300f);
            var bonjour = Replique("Bonjour monsieur !", 1000f, 660f);
            var apprend = g.Ajouter(GrapheDialogue.TypeCarte.Faire, new Vector2(1400f, 420f));
            apprend.lignes.Add(new GrapheDialogue.Ligne { fonction = "apprendre_nom" });
            var enchante = Replique("Enchanté, @NomJoueur !", 1700f, 380f);
            var question = Replique("Vous voulez tester nos habits ?", 2080f, 160f);
            var cabine = g.Ajouter(GrapheDialogue.TypeCarte.Faire, new Vector2(2480f, 40f));
            cabine.lignes.Add(new GrapheDialogue.Ligne { fonction = "essayage" });
            var auRevoir = Replique(texteAuRevoir, 2480f, 320f);
            auRevoir.duree = 2f;
            var fin = g.Ajouter(GrapheDialogue.TypeCarte.Fin, new Vector2(2880f, 360f));

            debut.suivante = siNom.id;
            siNom.suivante = salut.id;
            siNom.sinon = siVu.id;
            salut.suivante = question.id;
            siVu.suivante = rebonjour.id;
            siVu.sinon = bonjour.id;
            foreach (var r in new[] { rebonjour, bonjour })
            {
                r.choix.Add(new GrapheDialogue.Choix { texte = "Je m'appelle @NomJoueur.", suivante = apprend.id });
                r.choix.Add(new GrapheDialogue.Choix { texte = "Bonjour.", suivante = question.id });
            }
            apprend.suivante = enchante.id;
            enchante.suivante = question.id;
            question.choix.Add(new GrapheDialogue.Choix { texte = texteEssayer, suivante = cabine.id });
            question.choix.Add(new GrapheDialogue.Choix { texte = texteRetour, suivante = auRevoir.id });
            auRevoir.suivante = fin.id;

            EditorUtility.SetDirty(g);
            AssetDatabase.SaveAssetIfDirty(g);
            Debug.Log("Dialogues : le commerçant ne dit ton prénom que si tu t'es présenté (« Je m'appelle … »). Copie d'avant : Sauvegardes/Commercant-avant-nom.asset.");
        }

        // Un dialogue qui n'appartient à aucun personnage (une scène à plusieurs, par exemple).
        void Nouveau()
        {
            var g = NouveauGraphe("Dialogue");
            AssetDatabase.SaveAssets();
            Charger(g);
            Modifie();
        }

        // Le dialogue du commerçant, refait en cartes (la première fois) : il remplace le Commercant.yarn écrit à la main (copié avant
        // dans Sauvegardes/). « Il se souvient de toi » (Bonjour / Rebonjour) reviendra avec les cartes Condition (partie 2).
        static GrapheDialogue DialogueDuCommercant()
        {
            string chemin = $"{DossierGraphes}/Commercant.asset";
            var existant = AssetDatabase.LoadAssetAtPath<GrapheDialogue>(chemin);
            if (existant) return existant;
            Directory.CreateDirectory(DossierGraphes);
            AssetDatabase.Refresh();
            string ancien = $"{PreparerDialogues.Dossier}/Commercant.yarn";
            if (File.Exists(ancien))
            {
                Directory.CreateDirectory("Sauvegardes");
                File.Copy(ancien, "Sauvegardes/Commercant-ecrit-a-la-main.yarn", true);
            }
            var g = CreateInstance<GrapheDialogue>();
            g.titre = "Commercant";
            foreach (var guid in AssetDatabase.FindAssets("t:ProfilPnj"))
            {
                var f = AssetDatabase.LoadAssetAtPath<ProfilPnj>(AssetDatabase.GUIDToAssetPath(guid));
                if (f && f.nom == "Commercant1") { g.personnage = f; break; }
            }
            var debut = g.Debut;
            debut.position = new Vector2(40f, 200f);
            var bonjour = g.Ajouter(GrapheDialogue.TypeCarte.Replique, new Vector2(300f, 150f));
            bonjour.texte = "Bonjour monsieur !";
            var cabine = g.Ajouter(GrapheDialogue.TypeCarte.Faire, new Vector2(760f, 80f));
            cabine.lignes.Add(new GrapheDialogue.Ligne { fonction = "essayage" });
            var auRevoir = g.Ajouter(GrapheDialogue.TypeCarte.Replique, new Vector2(760f, 260f));
            auRevoir.texte = "Au revoir !";
            auRevoir.duree = 2f;
            var fin = g.Ajouter(GrapheDialogue.TypeCarte.Fin, new Vector2(1180f, 300f));
            debut.suivante = bonjour.id;
            bonjour.choix.Add(new GrapheDialogue.Choix { texte = "Oui, je veux tester", suivante = cabine.id });
            bonjour.choix.Add(new GrapheDialogue.Choix { texte = "Retour", suivante = auRevoir.id });
            auRevoir.suivante = fin.id;
            AssetDatabase.CreateAsset(g, chemin);
            AssetDatabase.SaveAssets();
            ExportYarn.Ecrire(g);
            return g;
        }
    }

    // Le graphe : grille, zoom, déplacement, sélection ; il traduit chaque geste dans l'asset.
    public class VueDialogue : GraphView
    {
        readonly FenetreDialogues fenetre;
        bool rechargement, relaisSupprime;

        public VueDialogue(FenetreDialogues f)
        {
            fenetre = f;
            SetupZoom(ContentZoomer.DefaultMinScale, ContentZoomer.DefaultMaxScale);
            this.AddManipulator(new ContentDragger());
            this.AddManipulator(new SelectionDragger());
            this.AddManipulator(new RectangleSelector());
            var grille = new GridBackground();
            Insert(0, grille);
            grille.StretchToParentSize();
            style.backgroundColor = new Color(0.16f, 0.15f, 0.14f);
            graphViewChanged = QuandChange;
            // copier (Ctrl+C), couper (Ctrl+X), coller (Ctrl+V), dupliquer (Ctrl+D) des cartes, aussi d'un dialogue à l'autre
            serializeGraphElements = Copier;
            canPasteSerializedData = data => data != null && data.StartsWith(MarqueCopie);
            unserializeAndPaste = (_, data) => Coller(data);
            // double-clic sur un fil : un point de relais à cet endroit (comme les « reroute » des Blueprints d'Unreal)
            RegisterCallback<MouseDownEvent>(DoubleClicFil, TrickleDown.TrickleDown);
            // Ctrl + clic gauche sur une prise : ses fils sont enlevés (2026-11-13, Benjamin)
            RegisterCallback<MouseDownEvent>(CtrlClicPrise, TrickleDown.TrickleDown);
        }

        void CtrlClicPrise(MouseDownEvent e)
        {
            if (!e.ctrlKey || e.button != 0 || !G) return;
            var element = e.target as VisualElement;
            var prise = element as Port ?? element?.GetFirstAncestorOfType<Port>();
            if (prise == null) return;
            e.StopImmediatePropagation();
            var fils = prise.connections.ToList();
            if (fils.Count == 0) return;
            // passe par graphViewChanged (QuandChange) : les liens sont aussi coupés dans l'asset, Ctrl+Z les rend
            DeleteElements(fils);
        }

        void DoubleClicFil(MouseDownEvent e)
        {
            if (e.clickCount != 2 || e.button != 0 || !G) return;
            var element = e.target as VisualElement;
            var fil = element as Edge ?? element?.GetFirstAncestorOfType<Edge>();
            if (fil == null || !(fil.output?.userData is System.Action<string> poser) || !(fil.input?.node is CarteVue cible)) return;
            Undo.RecordObject(G, "Ajouter un relais");
            var ou = contentViewContainer.WorldToLocal(e.mousePosition) - new Vector2(12f, 12f);
            var relais = G.Ajouter(GrapheDialogue.TypeCarte.Relais, ou);
            relais.suivante = cible.Carte.id;
            poser(relais.id);
            e.StopImmediatePropagation();
            fenetre.Modifie();
            Recharger();
        }

        // ───── copier-coller ─────

        const string MarqueCopie = "RanchCartes:";
        int collages;

        [System.Serializable]
        class Copie { public List<GrapheDialogue.Carte> cartes = new List<GrapheDialogue.Carte>(); }

        // Les cartes choisies (pas le Début), telles quelles : leurs liens entre elles suivront, les liens vers les autres cartes non.
        string Copier(IEnumerable<GraphElement> elements)
        {
            var copie = new Copie();
            foreach (var e in elements)
                if (e is CarteVue v && v.Carte.type != GrapheDialogue.TypeCarte.Debut && v.Carte.type != GrapheDialogue.TypeCarte.Entree) copie.cartes.Add(v.Carte);
            collages = 0;
            return copie.cartes.Count > 0 ? MarqueCopie + JsonUtility.ToJson(copie) : null;
        }

        void Coller(string data)
        {
            if (!G || data == null || !data.StartsWith(MarqueCopie)) return;
            var copie = JsonUtility.FromJson<Copie>(data.Substring(MarqueCopie.Length));
            if (copie == null || copie.cartes.Count == 0) return;
            Undo.RecordObject(G, "Coller des cartes");
            collages++;
            var decalage = new Vector2(40f, 40f) * collages;
            // de nouveaux identifiants ; les liens internes à la copie suivent, les autres sont coupés
            var nouveaux = new Dictionary<string, string>();
            foreach (var c in copie.cartes) nouveaux[c.id] = G.NouvelId();
            string Suivre(string id) => id != null && nouveaux.TryGetValue(id, out var n) ? n : null;
            var colles = new HashSet<string>();
            foreach (var c in copie.cartes)
            {
                c.id = nouveaux[c.id];
                c.position += decalage;
                c.groupe = groupeCourant;   // collée là où l'on regarde (un sous-dialogue collé ailleurs garde son contenu : même « appel »)
                if (c.type == GrapheDialogue.TypeCarte.SousDialogue && G.TrouverGroupe(c.appel) == null) c.appel = null;   // d'un autre dialogue
                // une carte Retour collée seule garde sa réplique cible si elle existe dans ce dialogue
                c.suivante = c.type == GrapheDialogue.TypeCarte.Retour && !nouveaux.ContainsKey(c.suivante ?? "") && G.Trouver(c.suivante) != null
                    ? c.suivante : Suivre(c.suivante);
                c.sinon = Suivre(c.sinon);
                foreach (var ch in c.choix) ch.suivante = Suivre(ch.suivante);
                G.cartes.Add(c);
                colles.Add(c.id);
            }
            fenetre.Modifie();
            Recharger();
            ClearSelection();
            foreach (var n in nodes.ToList())
                if (n is CarteVue v && colles.Contains(v.Carte.id)) AddToSelection(v);
        }

        GrapheDialogue G => fenetre.Graphe;
        public GrapheDialogue Graphe => fenetre.Graphe;

        // ───── les sous-dialogues (2026-11-13, Benjamin : « une autre fenêtre visuelle, plus lisible ») ─────
        // La vue montre UN niveau : le dialogue principal, ou l'intérieur d'un sous-dialogue (double-clic sur sa carte). Un chemin en haut
        // à gauche (« Banquier › Guichet ») et « ← Remonter ».
        string groupeCourant = "";
        readonly List<string> chemin = new List<string>();
        GrapheDialogue grapheAffiche;
        VisualElement barreGroupe;
        Label filAriane;

        public string GroupeCourant => groupeCourant;

        void PreparerBarreGroupe()
        {
            if (barreGroupe != null) return;
            barreGroupe = new VisualElement { style = { position = Position.Absolute, left = 8, top = 8, flexDirection = FlexDirection.Row, alignItems = Align.Center,
                backgroundColor = new Color(0.1f, 0.1f, 0.1f, 0.85f), paddingLeft = 6, paddingRight = 10, paddingTop = 4, paddingBottom = 4,
                borderTopLeftRadius = 6, borderTopRightRadius = 6, borderBottomLeftRadius = 6, borderBottomRightRadius = 6 } };
            barreGroupe.Add(boutonRemonter = new Button(Remonter) { text = "← Remonter" });
            filAriane = new Label { style = { color = new Color(0.95f, 0.9f, 0.8f), fontSize = 14, marginLeft = 8, unityFontStyleAndWeight = FontStyle.Bold } };
            barreGroupe.Add(filAriane);
            Add(barreGroupe);
        }

        // Les blocs du personnage (l'accueil de la fenêtre, PanneauMissions.cs) : « ← Accueil » y ramène, depuis le premier niveau ouvert.
        public System.Action RetourAccueil;
        Button boutonRemonter;

        // Ouvert depuis un bloc : le dialogue de base (groupe vide) ou le graphe d'une étape de mission.
        public void OuvrirDepuisAccueil(string groupe)
        {
            if (!G) return;
            grapheAffiche = G;
            chemin.Clear();
            groupeCourant = G.TrouverGroupe(groupe) != null ? groupe : "";
            Recharger();
            schedule.Execute(() => FrameAll());
        }

        public void Entrer(string groupe)
        {
            if (!G || G.TrouverGroupe(groupe) == null || groupe == groupeCourant) return;
            chemin.Add(groupeCourant);
            groupeCourant = groupe;
            Recharger();
            schedule.Execute(() => FrameAll());
        }

        void Remonter()
        {
            if (chemin.Count == 0 && RetourAccueil != null) { RetourAccueil(); return; }
            if (chemin.Count == 0) groupeCourant = "";
            else { groupeCourant = chemin[chemin.Count - 1]; chemin.RemoveAt(chemin.Count - 1); }
            Recharger();
            schedule.Execute(() => FrameAll());
        }

        void MettreAJourFilAriane()
        {
            PreparerBarreGroupe();
            bool racine = string.IsNullOrEmpty(groupeCourant);
            barreGroupe.style.display = racine && RetourAccueil == null ? DisplayStyle.None : DisplayStyle.Flex;
            if (racine && RetourAccueil == null) return;
            boutonRemonter.text = chemin.Count == 0 && RetourAccueil != null ? "← Accueil" : "← Remonter";
            var noms = new List<string> { G.titre };
            if (racine) noms.Add("Dialogue de base");
            else
            {
                foreach (var id in chemin) noms.Add(string.IsNullOrEmpty(id) ? "Dialogue de base" : G.TrouverGroupe(id)?.nom ?? "?");
                noms.Add(G.TrouverGroupe(groupeCourant)?.nom ?? "?");
            }
            filAriane.text = string.Join("  ›  ", noms);
        }

        public void Recharger()
        {
            rechargement = true;
            DeleteElements(graphElements.ToList());
            rechargement = false;
            if (!G) { grapheAffiche = null; return; }
            // un autre dialogue, ou un sous-dialogue disparu : retour au dialogue principal
            if (G != grapheAffiche || (!string.IsNullOrEmpty(groupeCourant) && G.TrouverGroupe(groupeCourant) == null))
            {
                grapheAffiche = G;
                groupeCourant = "";
                chemin.Clear();
            }
            var vues = new Dictionary<string, CarteVue>();
            if (string.IsNullOrEmpty(groupeCourant)) G.Debut.ToString();   // assure la carte Début
            else G.EntreeDe(groupeCourant);                                 // et l'Entrée d'un sous-dialogue
            foreach (var c in G.cartes.Where(x => GrapheDialogue.Dans(x, groupeCourant)).ToList())
            {
                var v = new CarteVue(this, c);
                AddElement(v);
                vues[c.id] = v;
            }
            MettreAJourFilAriane();
            foreach (var v in vues.Values)
            {
                var c = v.Carte;
                if ((c.type == GrapheDialogue.TypeCarte.Replique || c.type == GrapheDialogue.TypeCarte.Selon || c.type == GrapheDialogue.TypeCarte.SousDialogue) && c.choix.Count > 0)
                {
                    for (int i = 0; i < c.choix.Count && i < v.SortiesChoix.Count; i++) Relier(v.SortiesChoix[i], c.choix[i].suivante, vues);
                }
                else if (v.Sortie != null) Relier(v.Sortie, c.suivante, vues);
                if (v.SortieNon != null) Relier(v.SortieNon, c.sinon, vues);
            }
        }

        void Relier(Port sortie, string id, Dictionary<string, CarteVue> vues)
        {
            if (sortie == null || string.IsNullOrEmpty(id) || !vues.TryGetValue(id, out var cible) || cible.Entree == null) return;
            AddElement(sortie.ConnectTo(cible.Entree));
        }

        public override List<Port> GetCompatiblePorts(Port depart, NodeAdapter adapter) =>
            ports.ToList().Where(p => p.direction != depart.direction && p.node != depart.node).ToList();

        public override void BuildContextualMenu(ContextualMenuPopulateEvent evt)
        {
            if (!G) return;
            var ou = contentViewContainer.WorldToLocal(evt.mousePosition);
            // toujours les mêmes 4 cartes : ce que vérifie un Si… ou ce que fait un Faire… se choisit DANS la carte (CatalogueDialogue)
            evt.menu.AppendAction("Ajouter une réplique", _ => Ajouter(GrapheDialogue.TypeCarte.Replique, ou));
            evt.menu.AppendAction("Ajouter : Si…", _ => Ajouter(GrapheDialogue.TypeCarte.Si, ou));
            evt.menu.AppendAction("Ajouter : Faire…", _ => Ajouter(GrapheDialogue.TypeCarte.Faire, ou));
            evt.menu.AppendAction("Ajouter : Fin", _ => Ajouter(GrapheDialogue.TypeCarte.Fin, ou));
            evt.menu.AppendAction("Ajouter : Retour", _ => Ajouter(GrapheDialogue.TypeCarte.Retour, ou));
            // une sortie par situation (SelonDialogue) : « Selon la dette… »
            foreach (var s in CatalogueDialogue.Selons)
            {
                var selon = s;
                evt.menu.AppendAction("Ajouter : Selon…/" + selon.libelle, _ => Ajouter(GrapheDialogue.TypeCarte.Selon, ou, selon.fonction));
            }
            // les sous-dialogues : un nouveau, ou un déjà fait (réutilisé : même contenu) ; pas celui où l'on est
            evt.menu.AppendAction("Ajouter : Sous-dialogue…/Nouveau sous-dialogue", _ => AjouterSousDialogue(ou, null));
            foreach (var gr in G.groupes.Where(x => x.id != groupeCourant && !chemin.Contains(x.id)))
            {
                var groupe = gr;
                evt.menu.AppendAction("Ajouter : Sous-dialogue…/" + groupe.nom, _ => AjouterSousDialogue(ou, groupe.id));
            }
            if (!string.IsNullOrEmpty(groupeCourant)) evt.menu.AppendAction("Ajouter : Sortie (du sous-dialogue)", _ => Ajouter(GrapheDialogue.TypeCarte.Sortie, ou));
            evt.menu.AppendSeparator();
            base.BuildContextualMenu(evt);
        }

        void Ajouter(GrapheDialogue.TypeCarte type, Vector2 ou, string selon = null)
        {
            Undo.RecordObject(G, "Ajouter une carte");
            var carte = G.Ajouter(type, ou);
            carte.selon = selon;
            carte.groupe = groupeCourant;
            if (type == GrapheDialogue.TypeCarte.Sortie) carte.texte = "Fini";
            // un Si… ou un Faire… arrive avec une première ligne (la première de la liste), à changer dans la carte
            var liste = type == GrapheDialogue.TypeCarte.Si ? CatalogueDialogue.Conditions : type == GrapheDialogue.TypeCarte.Faire ? CatalogueDialogue.Actions : null;
            if (liste != null && liste.Count > 0) carte.lignes.Add(CatalogueDialogue.Nouvelle(liste[0]));
            fenetre.Modifie();
            Recharger();
        }

        // Une carte qui ouvre un sous-dialogue : un nouveau (avec son Entrée et une Sortie « Fini ») ou un existant (réutilisé).
        void AjouterSousDialogue(Vector2 ou, string groupe)
        {
            Undo.RecordObject(G, "Ajouter un sous-dialogue");
            if (string.IsNullOrEmpty(groupe))
            {
                var nouveau = G.NouveauGroupe($"Sous-dialogue {G.groupes.Count + 1}");
                var sortie = G.Ajouter(GrapheDialogue.TypeCarte.Sortie, new Vector2(500f, 200f));
                sortie.groupe = nouveau.id;
                sortie.texte = "Fini";
                groupe = nouveau.id;
            }
            var carte = G.Ajouter(GrapheDialogue.TypeCarte.SousDialogue, ou);
            carte.groupe = groupeCourant;
            carte.appel = groupe;
            fenetre.Modifie();
            Recharger();
        }

        // Ce que la souris a fait dans le graphe → l'asset.
        GraphViewChange QuandChange(GraphViewChange changement)
        {
            if (rechargement || !G) return changement;
            Undo.RecordObject(G, "Modifier le dialogue");
            if (changement.elementsToRemove != null)
            {
                // les fils d'un relais supprimé partent avec lui : ne pas les couper dans les données (il est remplacé par un fil direct)
                var relaisRetires = new HashSet<Node>(changement.elementsToRemove.OfType<CarteVue>().Where(v => v.Carte.type == GrapheDialogue.TypeCarte.Relais));
                foreach (var e in changement.elementsToRemove.ToList())
                {
                    if (e is Edge lien)
                    {
                        if (relaisRetires.Contains(lien.input?.node) || relaisRetires.Contains(lien.output?.node)) continue;
                        Delier(lien);
                    }
                    else if (e is CarteVue carte)
                    {
                        if (carte.Carte.type == GrapheDialogue.TypeCarte.Debut || carte.Carte.type == GrapheDialogue.TypeCarte.Entree)
                        { changement.elementsToRemove.Remove(e); continue; }   // le Début et l'Entrée d'un sous-dialogue restent
                        G.cartes.Remove(carte.Carte);
                        // un relais supprimé : le fil continue tout droit vers la carte d'après ; une autre carte : ses fils sont coupés
                        string remplacant = carte.Carte.type == GrapheDialogue.TypeCarte.Relais ? carte.Carte.suivante : null;
                        foreach (var c in G.cartes)
                        {
                            if (c.suivante == carte.Carte.id) c.suivante = remplacant;
                            if (c.sinon == carte.Carte.id) c.sinon = remplacant;
                            foreach (var ch in c.choix) if (ch.suivante == carte.Carte.id) ch.suivante = remplacant;
                        }
                        if (remplacant != null) relaisSupprime = true;
                    }
                }
            }
            if (changement.edgesToCreate != null)
                foreach (var lien in changement.edgesToCreate)
                    if (lien.output?.userData is System.Action<string> poser && lien.input?.node is CarteVue cible) poser(cible.Carte.id);
            if (changement.movedElements != null)
                foreach (var e in changement.movedElements)
                    if (e is CarteVue carte) carte.Carte.position = carte.GetPosition().position;
            fenetre.Modifie();
            // le fil refait (sans le relais) se redessine après la suppression
            if (relaisSupprime) { relaisSupprime = false; schedule.Execute(Recharger); }
            return changement;
        }

        static void Delier(Edge lien)
        {
            if (lien.output?.userData is System.Action<string> poser) poser(null);
        }

        // « Ranger les cartes » (2026-11-13, Benjamin : « un bouton qui organise les fils, des placements beaucoup plus propres ») :
        // des COLONNES de gauche à droite selon la distance depuis le Début (la plus courte), chaque carte à hauteur de celles qui y mènent,
        // sans chevauchement. Les cartes qu'on n'atteint pas depuis le Début : rangées pareil, en dessous. Ctrl+Z défait.
        const float EcartColonnes = 110f, EcartCartes = 36f, EcartGroupes = 160f;

        static IEnumerable<string> Liens(GrapheDialogue.Carte c)
        {
            if (c.type != GrapheDialogue.TypeCarte.Retour && !string.IsNullOrEmpty(c.suivante)) yield return c.suivante;   // Retour : une cible, pas un fil
            if (!string.IsNullOrEmpty(c.sinon)) yield return c.sinon;
            foreach (var ch in c.choix) if (!string.IsNullOrEmpty(ch.suivante)) yield return ch.suivante;
        }

        public void Ranger()
        {
            if (!G) return;
            var tailles = new Dictionary<string, Vector2>();
            foreach (var n in nodes.OfType<CarteVue>())
            {
                var r = n.layout;
                tailles[n.Carte.id] = float.IsNaN(r.width) || r.width < 10f ? new Vector2(300f, 150f) : r.size;
            }
            Vector2 Taille(GrapheDialogue.Carte c) => tailles.TryGetValue(c.id, out var t) ? t : new Vector2(300f, 150f);

            Undo.RecordObject(G, "Ranger les cartes");
            var places = new HashSet<string>();
            // le niveau affiché seulement (le dialogue principal, ou l'intérieur d'un sous-dialogue), depuis son Début ou son Entrée
            var premiere = string.IsNullOrEmpty(groupeCourant) ? G.Debut : G.EntreeDe(groupeCourant);
            var ici = G.cartes.Where(c => GrapheDialogue.Dans(c, groupeCourant)).ToList();
            var departs = new List<GrapheDialogue.Carte> { premiere };
            departs.AddRange(ici.Where(c => c != premiere));
            float haut = premiere.position.y;
            float gauche = premiere.position.x;
            foreach (var depart in departs)
            {
                if (places.Contains(depart.id)) continue;
                // les colonnes de ce groupe (distance la plus courte depuis son départ)
                var colonne = new Dictionary<string, int> { [depart.id] = 0 };
                var colonnes = new List<List<GrapheDialogue.Carte>> { new List<GrapheDialogue.Carte> { depart } };
                var file = new Queue<GrapheDialogue.Carte>();
                file.Enqueue(depart);
                while (file.Count > 0)
                {
                    var c = file.Dequeue();
                    foreach (var id in Liens(c))
                    {
                        var cible = G.Trouver(id);
                        if (cible == null || !GrapheDialogue.Dans(cible, groupeCourant) || colonne.ContainsKey(id) || places.Contains(id)) continue;
                        int k = colonne[c.id] + 1;
                        colonne[id] = k;
                        while (colonnes.Count <= k) colonnes.Add(new List<GrapheDialogue.Carte>());
                        colonnes[k].Add(cible);
                        file.Enqueue(cible);
                    }
                }
                // la hauteur : la 1re colonne en pile ; les suivantes à hauteur moyenne de celles qui y mènent, puis poussées vers le bas
                var centre = new Dictionary<string, float>();
                float x = gauche, bas = haut;
                for (int k = 0; k < colonnes.Count; k++)
                {
                    var col = colonnes[k];
                    var voulu = new Dictionary<string, float>();
                    for (int i = 0; i < col.Count; i++)
                    {
                        var c = col[i];
                        var parents = ici.Where(p => colonne.TryGetValue(p.id, out int kp) && kp < k && centre.ContainsKey(p.id) && Liens(p).Contains(c.id)).ToList();
                        voulu[c.id] = parents.Count > 0 ? parents.Average(p => centre[p.id]) + i * 0.001f : haut + i * 1000f;
                    }
                    col.Sort((a, b) => voulu[a.id].CompareTo(voulu[b.id]));
                    float largeur = col.Max(c => Taille(c).x);
                    float suivant = haut;
                    foreach (var c in col)
                    {
                        var t = Taille(c);
                        float y = Mathf.Max(k == 0 ? suivant : voulu[c.id] - t.y / 2f, suivant);
                        c.position = new Vector2(x, y);
                        centre[c.id] = y + t.y / 2f;
                        suivant = y + t.y + EcartCartes;
                        bas = Mathf.Max(bas, y + t.y);
                        places.Add(c.id);
                    }
                    x += largeur + EcartColonnes;
                }
                haut = bas + EcartGroupes;
            }
            fenetre.Modifie();
            Recharger();
        }

        public void Modifie(string quoi)
        {
            if (G) Undo.RecordObject(G, quoi);
            fenetre.Modifie();
        }
    }

    // Une carte du graphe. Réplique : la photo et le nom de qui parle, sa fiche, le texte, « 2 s puis la suite » (pas pour un commerçant), ses choix (chacun
    // avec sa prise ●) ou une prise « suite ». Début : une prise. Fin, Cabine d'essayage : une entrée.
    public class CarteVue : Node
    {
        public GrapheDialogue.Carte Carte { get; }
        public Port Entree { get; private set; }
        public Port Sortie { get; private set; }
        public Port SortieNon { get; private set; }   // Si… : la sortie Non (Sortie = Oui)
        public readonly List<Port> SortiesChoix = new List<Port>();
        readonly VueDialogue vue;

        static readonly Color Creme = new Color(0.98f, 0.945f, 0.875f), Encre = new Color(0.2f, 0.12f, 0.07f), Or = new Color(0.86f, 0.62f, 0.22f);

        public CarteVue(VueDialogue v, GrapheDialogue.Carte carte)
        {
            vue = v;
            Carte = carte;
            SetPosition(new Rect(carte.position, Vector2.zero));
            switch (carte.type)
            {
                case GrapheDialogue.TypeCarte.Debut:
                    title = "▶ DÉBUT";
                    titleContainer.style.backgroundColor = new Color(0.25f, 0.45f, 0.2f);
                    Sortie = Prise(Direction.Output, "", id => carte.suivante = id);
                    outputContainer.Add(Sortie);
                    break;
                case GrapheDialogue.TypeCarte.Fin:
                    title = "■ FIN";
                    titleContainer.style.backgroundColor = new Color(0.45f, 0.18f, 0.15f);
                    Entree = Prise(Direction.Input, "", null);
                    inputContainer.Add(Entree);
                    break;
                case GrapheDialogue.TypeCarte.Retour:
                    // revient à la dernière réplique à choix (2026-11-13, Benjamin : « un bouton retour qui revient à la carte précédente »)
                    title = "↩ RETOUR";
                    titleContainer.style.backgroundColor = new Color(0.4f, 0.32f, 0.12f);
                    Entree = Prise(Direction.Input, "", null);
                    inputContainer.Add(Entree);
                    ConstruireRetour();
                    break;
                case GrapheDialogue.TypeCarte.Selon:
                    ConstruireSelon();
                    break;
                case GrapheDialogue.TypeCarte.SousDialogue:
                    ConstruireSousDialogue();
                    break;
                case GrapheDialogue.TypeCarte.Entree:
                    {
                        var gr = GrapheCourant() ? GrapheCourant().TrouverGroupe(carte.groupe) : null;
                        title = "▶ ENTRÉE" + (gr != null ? " — " + gr.nom : "");
                        titleContainer.style.backgroundColor = new Color(0.25f, 0.45f, 0.2f);
                        Sortie = Prise(Direction.Output, "", id => carte.suivante = id);
                        outputContainer.Add(Sortie);
                        break;
                    }
                case GrapheDialogue.TypeCarte.Sortie:
                    {
                        // on ressort du sous-dialogue par le fil de ce nom (dehors, sur sa carte)
                        title = "◀ SORTIE";
                        titleContainer.style.backgroundColor = new Color(0.45f, 0.18f, 0.15f);
                        Entree = Prise(Direction.Input, "", null);
                        inputContainer.Add(Entree);
                        var nom = new TextField { value = carte.texte, style = { minWidth = 140 } };
                        nom.tooltip = "Le nom de cette sortie : le fil du même nom, dehors, sur la carte du sous-dialogue.";
                        nom.RegisterValueChangedCallback(e => { vue.Modifie("Nom de la sortie"); carte.texte = e.newValue; });
                        extensionContainer.Add(nom);
                        break;
                    }
                case GrapheDialogue.TypeCarte.Relais:
                    // un petit point sans titre : une entrée, une sortie ; on le glisse pour faire passer le fil où l'on veut
                    titleContainer.style.display = DisplayStyle.None;
                    Entree = Prise(Direction.Input, "", null);
                    inputContainer.Add(Entree);
                    Sortie = Prise(Direction.Output, "", id => carte.suivante = id);
                    outputContainer.Add(Sortie);
                    style.minWidth = 0;
                    tooltip = "Relais : glisser pour faire passer le fil. Suppr : le fil reste, tout droit.";
                    break;
                case GrapheDialogue.TypeCarte.Essayage:
                    title = "Cabine d'essayage";
                    titleContainer.style.backgroundColor = new Color(0.25f, 0.3f, 0.5f);
                    Entree = Prise(Direction.Input, "", null);
                    inputContainer.Add(Entree);
                    break;
                case GrapheDialogue.TypeCarte.Si:
                case GrapheDialogue.TypeCarte.Faire:
                    ConstruireLignes(carte.type == GrapheDialogue.TypeCarte.Si);
                    break;
                default:
                    ConstruireReplique();
                    break;
            }
            RefreshExpandedState();
            RefreshPorts();
        }

        GrapheDialogue GrapheCourant() => vue.Graphe;

        // Échange le choix « rang » avec son voisin (sens −1 : au-dessus, +1 : au-dessous) ; son fil part avec lui.
        void Deplacer(int rang, int sens)
        {
            int autre = rang + sens;
            if (rang < 0 || autre < 0 || rang >= Carte.choix.Count || autre >= Carte.choix.Count) return;
            vue.Modifie("Ordre des choix");
            (Carte.choix[rang], Carte.choix[autre]) = (Carte.choix[autre], Carte.choix[rang]);
            vue.Recharger();
        }

        // La carte d'un sous-dialogue : son nom (le changer renomme le sous-dialogue partout), « Ouvrir ▸ » (ou double-clic) pour entrer ;
        // un fil par Sortie de son contenu (dans Carte.choix, texte = nom de la sortie, remis dans l'ordre à chaque affichage).
        void ConstruireSousDialogue()
        {
            var g = GrapheCourant();
            var gr = g ? g.TrouverGroupe(Carte.appel) : null;
            title = gr != null ? "▣ " + gr.nom : "⚠ Sous-dialogue disparu";
            titleContainer.style.backgroundColor = new Color(0.3f, 0.22f, 0.45f);
            Entree = Prise(Direction.Input, "", null);
            inputContainer.Add(Entree);
            if (gr == null) return;

            var corps = new VisualElement { style = { paddingLeft = 6, paddingRight = 6, paddingTop = 4, paddingBottom = 4 } };
            var nom = new TextField { value = gr.nom, style = { minWidth = 160 } };
            nom.tooltip = "Le nom du sous-dialogue (le même sur toutes ses cartes).";
            nom.RegisterValueChangedCallback(e => { vue.Modifie("Nom du sous-dialogue"); gr.nom = e.newValue; title = "▣ " + e.newValue; });
            corps.Add(nom);
            int poses = g.cartes.Count(c => c.type == GrapheDialogue.TypeCarte.SousDialogue && c.appel == gr.id);
            if (poses > 1) corps.Add(new Label($"posé {poses} fois (même contenu)") { style = { color = new Color(0.8f, 0.8f, 0.8f), fontSize = 10 } });
            corps.Add(new Button(() => vue.Entrer(gr.id)) { text = "Ouvrir ▸" });
            extensionContainer.Add(corps);

            var avant = Carte.choix;
            Carte.choix = new List<GrapheDialogue.Choix>();
            foreach (var sortie in g.SortiesDe(gr.id))
            {
                var ch = avant.Find(x => x.texte == sortie) ?? new GrapheDialogue.Choix { texte = sortie };
                Carte.choix.Add(ch);
                var prise = Prise(Direction.Output, sortie, id => ch.suivante = id);
                outputContainer.Add(prise);
                SortiesChoix.Add(prise);
            }
            // double-clic sur la carte (pas dans le champ du nom) : on entre
            RegisterCallback<MouseDownEvent>(e =>
            {
                if (e.clickCount != 2 || e.button != 0) return;
                if (e.target is VisualElement ve && (ve is TextField || ve.GetFirstAncestorOfType<TextField>() != null)) return;
                vue.Entrer(gr.id);
                e.StopPropagation();
            });
        }

        // La carte « Selon… » (2026-11-13, Benjamin) : une sortie par situation, lue sur la fonction (SelonDialogue) ; rien à régler dedans.
        // Ses sorties sont dans Carte.choix (texte = valeur du cas), remises dans l'ordre des cas à chaque affichage (un lien garde son cas).
        void ConstruireSelon()
        {
            var selon = CatalogueDialogue.TrouverSelon(Carte.selon);
            title = selon != null ? selon.libelle : $"⚠ Selon inconnu : {Carte.selon}";
            titleContainer.style.backgroundColor = new Color(0.16f, 0.4f, 0.42f);
            Entree = Prise(Direction.Input, "", null);
            inputContainer.Add(Entree);
            if (selon == null) return;
            var avant = Carte.choix;
            Carte.choix = new List<GrapheDialogue.Choix>();
            foreach (var (valeur, libelle) in selon.cas)
            {
                var ch = avant.Find(x => x.texte == valeur) ?? new GrapheDialogue.Choix { texte = valeur };
                Carte.choix.Add(ch);
                var prise = Prise(Direction.Output, libelle, id => ch.suivante = id);
                outputContainer.Add(prise);
                SortiesChoix.Add(prise);
            }
            // « Autre cas » (2026-11-13, Benjamin : un fil oublié ne doit jamais couper la conversation) : toute situation non reliée — ou
            // ajoutée plus tard — passe par là (Carte.sinon). Rien de relié du tout : ⚠ dans le titre.
            SortieNon = Prise(Direction.Output, "Autre cas", id => Carte.sinon = id, new Color(0.7f, 0.7f, 0.7f));
            SortieNon.tooltip = "Les situations qui ne sont pas reliées passent par ici.";
            outputContainer.Add(SortieNon);
            var g = GrapheCourant();
            bool trou = Carte.choix.Exists(c => g == null || g.Destination(c.suivante) == null) && (g == null || g.Destination(Carte.sinon) == null);
            if (trou)
            {
                title = "⚠ " + title;
                tooltip = "Une situation n'est reliée à rien et « Autre cas » non plus : dans cette situation, la conversation s'arrêterait.";
            }
        }

        // La carte Retour : la réplique où revenir, choisie dans une liste (2026-11-13, Benjamin : « dans le bouton retour je mets la case
        // que je souhaite retourner ») ; rien de choisi = la réplique à choix d'avant. Gardée dans Carte.suivante (sans prise : pas de lien).
        void ConstruireRetour()
        {
            var g = GrapheCourant();
            const string Precedente = "";
            var ids = new List<string> { Precedente };
            if (g)
                foreach (var c in g.cartes)
                    if (c.type == GrapheDialogue.TypeCarte.Replique && GrapheDialogue.Dans(c, Carte.groupe)) ids.Add(c.id);   // celles de son niveau
            string actuel = !string.IsNullOrEmpty(Carte.suivante) && ids.Contains(Carte.suivante) ? Carte.suivante : Precedente;
            string Nom(string id)
            {
                if (string.IsNullOrEmpty(id)) return "La réplique à choix d'avant";
                var c = GrapheCourant() ? GrapheCourant().Trouver(id) : null;
                if (c == null) return "(carte disparue)";
                string t = string.IsNullOrWhiteSpace(c.texte) ? "(réplique vide)" : c.texte.Replace("\n", " ").Trim();
                return t.Length > 45 ? t.Substring(0, 45) + "…" : t;
            }
            var liste = new PopupField<string>(ids, actuel, Nom, Nom) { style = { width = 260 } };
            liste.tooltip = "La réplique où revenir. « La réplique à choix d'avant » : celle d'avant celle d'où l'on vient.";
            liste.RegisterValueChangedCallback(e =>
            {
                vue.Modifie("Retour vers…");
                Carte.suivante = string.IsNullOrEmpty(e.newValue) ? null : e.newValue;
            });
            extensionContainer.Add(liste);
        }

        void ConstruireReplique()
        {
            var g = GrapheCourant();
            var qui = Carte.qui ? Carte.qui : g ? g.personnage : null;
            title = qui ? qui.nom : "(le PNJ)";
            titleContainer.style.backgroundColor = new Color(0.45f, 0.29f, 0.18f);
            Entree = Prise(Direction.Input, "", null);
            inputContainer.Add(Entree);

            var corps = new VisualElement();
            corps.style.backgroundColor = Creme;
            corps.style.paddingLeft = corps.style.paddingRight = 8;
            corps.style.paddingTop = corps.style.paddingBottom = 6;
            corps.style.width = 300;

            var haut = new VisualElement { style = { flexDirection = FlexDirection.Row } };
            var photo = new Image { image = PortraitsPnj.Obtenir(qui), scaleMode = ScaleMode.ScaleToFit };
            photo.style.width = 72; photo.style.height = 72; photo.style.marginRight = 6;
            photo.style.backgroundColor = new Color(0.9f, 0.86f, 0.78f);
            haut.Add(photo);
            var colonne = new VisualElement { style = { flexGrow = 1 } };
            var champQui = new ObjectField { objectType = typeof(ProfilPnj), allowSceneObjects = false, value = Carte.qui };
            champQui.tooltip = "Qui parle (vide : le personnage du dialogue)";
            champQui.RegisterValueChangedCallback(e =>
            {
                vue.Modifie("Qui parle");
                Carte.qui = e.newValue as ProfilPnj;
                var q = Carte.qui ? Carte.qui : GrapheCourant() ? GrapheCourant().personnage : null;
                photo.image = PortraitsPnj.Obtenir(q);
                title = q ? q.nom : "(le PNJ)";
            });
            colonne.Add(champQui);
            // la durée de la réplique seule (2026-11-13, Benjamin) : vide = none, le temps de base
            var duree = new TextField("⏱ durée (s)") { value = Carte.duree > 0f ? Carte.duree.ToString(System.Globalization.CultureInfo.InvariantCulture) : "" };
            duree.tooltip = "Combien de secondes la réplique reste seule avant les choix ou la suite. Vide : le temps de base.";
            duree.labelElement.style.minWidth = 70;
            duree.Q(TextField.textInputUssName).style.maxWidth = 50;
            duree.RegisterValueChangedCallback(e =>
            {
                float.TryParse((e.newValue ?? "").Trim().Replace(',', '.'), System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out float s);
                vue.Modifie("Durée de la réplique");
                Carte.duree = Mathf.Max(0f, s);
            });
            colonne.Add(duree);
            // son menu de sujets : les missions de ce PNJ y ajoutent leurs choix (Docs/Missions.md)
            var menu = new Toggle("☰ Menu de sujets") { value = Carte.menu, tooltip = "Les missions de ce PNJ (panneau Missions, « Choix au menu ») ajoutent leurs choix à cette réplique." };
            menu.labelElement.style.minWidth = 110;
            menu.RegisterValueChangedCallback(e =>
            {
                vue.Modifie("Menu de sujets");
                Carte.menu = e.newValue;
            });
            colonne.Add(menu);
            haut.Add(colonne);
            corps.Add(haut);

            var texte = new TextField { multiline = true, value = Carte.texte };
            texte.style.whiteSpace = WhiteSpace.Normal;
            texte.style.minHeight = 48;
            texte.style.marginTop = 4;
            texte.RegisterValueChangedCallback(e => { vue.Modifie("Texte"); Carte.texte = e.newValue; });
            corps.Add(texte);
            Arobase(texte);
            extensionContainer.Add(corps);

            // les choix du joueur (chacun sa prise) ; sans choix : une prise « suite »
            if (Carte.choix.Count == 0)
            {
                Sortie = Prise(Direction.Output, "suite", id => Carte.suivante = id);
                outputContainer.Add(Sortie);
            }
            for (int i = 0; i < Carte.choix.Count; i++)
            {
                var ch = Carte.choix[i];
                var ligne = new VisualElement { style = { flexDirection = FlexDirection.Row, alignItems = Align.Center } };
                var effacer = new Button(() => { vue.Modifie("Retirer un choix"); Carte.choix.Remove(ch); vue.Recharger(); }) { text = "✕" };
                effacer.style.width = 20;
                ligne.Add(effacer);
                // l'ordre des réponses du joueur (2026-11-13, Benjamin : « organiser l'ordre des réponses ») : monter / descendre, le fil suit
                int rang = i;
                var monter = new Button(() => Deplacer(rang, -1)) { text = "▲", tooltip = "Monter ce choix" };
                var descendre = new Button(() => Deplacer(rang, 1)) { text = "▼", tooltip = "Descendre ce choix" };
                monter.style.width = descendre.style.width = 18;
                monter.SetEnabled(i > 0);
                descendre.SetEnabled(i < Carte.choix.Count - 1);
                ligne.Add(monter);
                ligne.Add(descendre);
                var champ = new TextField { value = ch.texte };
                champ.style.minWidth = 190;
                // la prise toujours au bout de la ligne, alignée à droite de la carte (2026-11-13, Benjamin) : le texte prend la place libre
                champ.style.flexGrow = 1;
                ligne.style.alignSelf = Align.Stretch;
                champ.RegisterValueChangedCallback(e => { vue.Modifie("Choix"); ch.texte = e.newValue; });
                Arobase(champ);
                ligne.Add(champ);
                var prise = Prise(Direction.Output, "", id => ch.suivante = id);
                ligne.Add(prise);
                SortiesChoix.Add(prise);
                outputContainer.Add(ligne);
            }
            var ajouter = new Button(() =>
            {
                vue.Modifie("Ajouter un choix");
                if (Carte.choix.Count == 0) Carte.suivante = null;   // avec des choix, la « suite » ne sert plus
                Carte.choix.Add(new GrapheDialogue.Choix { texte = "…" });
                vue.Recharger();
            }) { text = "+ choix du joueur" };
            outputContainer.Add(ajouter);
        }

        // Taper @ dans ce texte : la liste des mots du jeu (@NomJoueur, @NomPnj…, CatalogueDialogue.Mots) s'ouvre sous le champ ;
        // en choisir un l'écrit juste après le @. Le champ garde sa valeur par son propre rappel (vue.Modifie, carte).
        static void Arobase(TextField champ)
        {
            champ.tooltip = "@ : les mots du jeu (nom du joueur, du PNJ…), remplacés en jeu";
            champ.RegisterValueChangedCallback(e =>
            {
                string avant = e.previousValue ?? "", apres = e.newValue ?? "";
                if (apres.Length != avant.Length + 1) return;   // une seule lettre tapée
                int i = 0;
                while (i < avant.Length && avant[i] == apres[i]) i++;
                if (apres[i] != '@' || CatalogueDialogue.Mots.Count == 0) return;
                int apresArobase = i + 1;
                var menu = new GenericDropdownMenu();
                foreach (var m in CatalogueDialogue.Mots)
                {
                    var mot = m;
                    menu.AddItem($"@{mot.mot}   ({mot.description})", false, () =>
                    {
                        string t = champ.value ?? "";
                        if (apresArobase > t.Length || t[apresArobase - 1] != '@') return;   // le texte a changé entre-temps
                        champ.value = t.Insert(apresArobase, mot.mot);
                        champ.Focus();
                        int curseur = apresArobase + mot.mot.Length;
                        champ.SelectRange(curseur, curseur);
                    });
                }
                menu.DropDown(champ.worldBound, champ, true);
            });
        }

        // Si… (bleu) : ses conditions, toutes vraies → Oui (vert), sinon → Non (rouge). Faire… (violet) : ses actions, puis « suite »
        // (aucune suite si une action ferme la conversation). Chaque ligne : ✕, la liste (tout le catalogue), ses réglages.
        static readonly Color Vert = new Color(0.35f, 0.75f, 0.3f), Rouge = new Color(0.85f, 0.3f, 0.25f);

        void ConstruireLignes(bool si)
        {
            var catalogue = si ? CatalogueDialogue.Conditions : CatalogueDialogue.Actions;
            title = si ? "SI…" : "FAIRE…";
            titleContainer.style.backgroundColor = si ? new Color(0.18f, 0.32f, 0.5f) : new Color(0.38f, 0.24f, 0.48f);
            Entree = Prise(Direction.Input, "", null);
            inputContainer.Add(Entree);

            var corps = new VisualElement();
            corps.style.backgroundColor = Creme;
            corps.style.paddingLeft = corps.style.paddingRight = 8;
            corps.style.paddingTop = corps.style.paddingBottom = 6;
            corps.style.width = 320;

            var libelles = catalogue.Select(e => e.Chemin).ToList();
            bool termine = false;
            for (int i = 0; i < Carte.lignes.Count; i++)
            {
                var l = Carte.lignes[i];
                var entree = CatalogueDialogue.Trouver(si, l.fonction);
                if (entree != null && entree.termine) termine = true;
                if (i > 0) corps.Add(new Label(si ? "et" : "puis") { style = { color = Encre, unityFontStyleAndWeight = FontStyle.Italic, marginLeft = 24 } });

                var ligne = new VisualElement { style = { flexDirection = FlexDirection.Row, alignItems = Align.Center } };
                var effacer = new Button(() => { vue.Modifie(si ? "Retirer une condition" : "Retirer une action"); Carte.lignes.Remove(l); vue.Recharger(); }) { text = "✕" };
                effacer.style.width = 20;
                ligne.Add(effacer);
                // rangées par catégorie (2026-11-11, Benjamin : « mieux catégoriser ce menu ») : « Catégorie/Libellé » fait un sous-menu ;
                // le champ ne montre que le libellé
                var choixListe = new List<string>(libelles);
                string actuel = entree != null ? entree.Chemin : $"⚠ inconnue : {l.fonction}";
                if (entree == null) choixListe.Insert(0, actuel);
                var liste = new PopupField<string>(choixListe, actuel,
                    formatSelectedValueCallback: v => v != null && v.Contains("/") ? v.Substring(v.LastIndexOf('/') + 1) : v,
                    formatListItemCallback: v => v) { style = { flexGrow = 1 } };
                liste.RegisterValueChangedCallback(e =>
                {
                    var nouvelle = catalogue.FirstOrDefault(x => x.Chemin == e.newValue);
                    if (nouvelle == null) return;
                    vue.Modifie(si ? "Condition" : "Action");
                    var n = CatalogueDialogue.Nouvelle(nouvelle);
                    l.fonction = n.fonction;
                    l.valeurs = n.valeurs;
                    vue.Recharger();
                });
                ligne.Add(liste);
                corps.Add(ligne);

                if (entree == null) continue;
                while (l.valeurs.Count < entree.reglages.Length) l.valeurs.Add(entree.reglages[l.valeurs.Count].defaut);
                for (int k = 0; k < entree.reglages.Length; k++) corps.Add(Reglage(entree.reglages[k], l, k));
            }

            var ajouter = new Button(() =>
            {
                if (catalogue.Count == 0) return;
                vue.Modifie(si ? "Ajouter une condition" : "Ajouter une action");
                Carte.lignes.Add(CatalogueDialogue.Nouvelle(catalogue[0]));
                vue.Recharger();
            }) { text = si ? "+ condition" : "+ action" };
            corps.Add(ajouter);
            extensionContainer.Add(corps);

            if (si)
            {
                Sortie = Prise(Direction.Output, "Oui", id => Carte.suivante = id, Vert);
                SortieNon = Prise(Direction.Output, "Non", id => Carte.sinon = id, Rouge);
                outputContainer.Add(Sortie);
                outputContainer.Add(SortieNon);
            }
            else if (!termine)
            {
                Sortie = Prise(Direction.Output, "suite", id => Carte.suivante = id);
                outputContainer.Add(Sortie);
            }
            // (une action qui ferme la conversation : pas de prise « suite », l'export écrit <<stop>>)
        }

        // Un réglage d'une ligne : un nombre, un texte, ou un souvenir (texte + liste des souvenirs déjà employés).
        VisualElement Reglage(CatalogueDialogue.Reglage r, GrapheDialogue.Ligne l, int k)
        {
            var rangee = new VisualElement { style = { flexDirection = FlexDirection.Row, alignItems = Align.Center, marginLeft = 24 } };
            var nom = new Label(r.nom) { style = { color = Encre, minWidth = 80 } };
            rangee.Add(nom);
            if (r.genre == CatalogueDialogue.Genre.Nombre)
            {
                float.TryParse((l.valeurs[k] ?? "0").Replace(',', '.'), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float f);
                var champ = new FloatField { value = f, style = { flexGrow = 1 } };
                champ.RegisterValueChangedCallback(e => { vue.Modifie("Réglage"); l.valeurs[k] = e.newValue.ToString(System.Globalization.CultureInfo.InvariantCulture); });
                rangee.Add(champ);
            }
            else
            {
                var champ = new TextField { value = l.valeurs[k], isDelayed = true, style = { flexGrow = 1 } };
                champ.RegisterValueChangedCallback(e => { vue.Modifie("Réglage"); l.valeurs[k] = e.newValue.Trim(); });
                rangee.Add(champ);
                if (r.genre == CatalogueDialogue.Genre.Souvenir)
                {
                    var connus = new Button(() =>
                    {
                        var menu = new GenericMenu();
                        foreach (var s in CatalogueDialogue.SouvenirsConnus())
                        {
                            string choisi = s;
                            menu.AddItem(new GUIContent(s), s == l.valeurs[k], () => { vue.Modifie("Réglage"); l.valeurs[k] = choisi; champ.SetValueWithoutNotify(choisi); });
                        }
                        menu.ShowAsContext();
                    }) { text = "▾", tooltip = "Les souvenirs déjà employés dans les dialogues" };
                    connus.style.width = 22;
                    rangee.Add(connus);
                }
            }
            return rangee;
        }

        Port Prise(Direction sens, string nom, System.Action<string> poser, Color? couleur = null)
        {
            var p = InstantiatePort(Orientation.Horizontal, sens, sens == Direction.Input ? Port.Capacity.Multi : Port.Capacity.Single, typeof(bool));
            p.portName = nom;
            p.portColor = couleur ?? Or;
            p.userData = poser;
            return p;
        }
    }
}

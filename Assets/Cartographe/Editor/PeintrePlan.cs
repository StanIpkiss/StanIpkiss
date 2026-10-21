using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Cartographe.Editeur
{
    // L'éditeur du plan en couleurs : la référence affichée dans la fenêtre, et des pinceaux par classe (route, eau,
    // quartiers…) pour surligner par-dessus ce que le blockout doit contenir. L'eau et la forêt peuvent être
    // pré-remplies d'après les couleurs de l'image. Enregistre Cartes/<nom>/blockout.png : la fenêtre principale le
    // voit changer et régénère le blockout. Aucune IA, aucune saisie de nombre.
    public class PeintrePlan : EditorWindow
    {
        enum Outil { Pinceau, Trait, Rectangle, Gomme }

        string nomCarte, cheminReference, cheminBlockout;
        LegendeJson[] legende;
        Texture2D reference, calque;
        Color32[] pixels;               // le plan en cours : alpha 0 = rien (blanc à l'enregistrement)
        int largeur, hauteur;
        Outil outil = Outil.Pinceau;
        int classeActive = 1;           // indice dans GenerateurBlockout.Classes
        float taillePinceau = 10f, zoom = 1f, opaciteReference = 1f;
        Vector2 defilement;
        Vector2? depart;                // trait / rectangle en cours (pixels image)
        Vector2 dernier;                // dernier point peint (pixels image)
        bool modifie, calqueAJour;
        readonly Stack<Color32[]> annulations = new Stack<Color32[]>();

        public static void Ouvrir(string nomCarte, string cheminReference, LegendeJson[] legende)
        {
            var fenetre = GetWindow<PeintrePlan>("Peindre le plan");
            fenetre.minSize = new Vector2(700f, 500f);
            fenetre.Charger(nomCarte, cheminReference, legende);
            fenetre.Show();
        }

        void Charger(string nom, string cheminRef, LegendeJson[] legendeCarte)
        {
            nomCarte = nom;
            cheminReference = cheminRef;
            cheminBlockout = Dossiers.CheminBlockout(nom);
            legende = legendeCarte ?? GenerateurBlockout.LegendeParDefaut();
            reference = GenerateurBlockout.ChargerLisible(cheminReference);
            if (!reference) return;
            largeur = reference.width;
            hauteur = reference.height;
            pixels = new Color32[largeur * hauteur];
            // Le plan déjà peint (ou écrit par un pré-remplissage) est repris s'il a la taille de la référence.
            if (File.Exists(cheminBlockout))
            {
                var existant = GenerateurBlockout.ChargerLisible(cheminBlockout);
                if (existant && existant.width == largeur && existant.height == hauteur)
                {
                    var anciens = existant.GetPixels32();
                    for (int i = 0; i < anciens.Length; i++)
                        if (anciens[i].r < 250 || anciens[i].g < 250 || anciens[i].b < 250) pixels[i] = new Color32(anciens[i].r, anciens[i].g, anciens[i].b, 255);
                }
            }
            if (calque) DestroyImmediate(calque);
            calque = new Texture2D(largeur, hauteur, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, hideFlags = HideFlags.HideAndDontSave };
            calqueAJour = false;
            modifie = false;
            annulations.Clear();
            zoom = Mathf.Clamp(650f / largeur, 0.25f, 3f);
        }

        void OnDisable()
        {
            if (modifie && EditorUtility.DisplayDialog("Plan non enregistré", "Enregistrer le plan en couleurs avant de fermer ?", "Enregistrer", "Abandonner")) Enregistrer();
            if (calque) DestroyImmediate(calque);
        }

        // ───────────────────────── La fenêtre ─────────────────────────

        void OnGUI()
        {
            if (!reference || pixels == null)
            {
                EditorGUILayout.HelpBox("Ouvre cet éditeur depuis la fenêtre Cartographe (onglet Références), avec une image « plan ».", MessageType.Info);
                return;
            }
            DessinerBarre();
            DessinerPalette();
            DessinerImage();
        }

        void DessinerBarre()
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
            GUILayout.Label($"{nomCarte} — {Path.GetFileName(cheminReference)} ({largeur} × {hauteur} px)", EditorStyles.miniLabel);
            GUILayout.FlexibleSpace();
            using (new EditorGUI.DisabledScope(annulations.Count == 0))
                if (GUILayout.Button("Annuler (Ctrl+Z)", EditorStyles.toolbarButton)) Annuler();
            if (GUILayout.Button("Tout effacer", EditorStyles.toolbarButton) && EditorUtility.DisplayDialog("Tout effacer ?", "Effacer tout le plan en couleurs ?", "Effacer", "Annuler"))
            {
                Sauvegarder();
                Array.Clear(pixels, 0, pixels.Length);
                calqueAJour = false;
                modifie = true;
            }
            using (new EditorGUI.DisabledScope(!modifie))
                if (GUILayout.Button("Enregistrer → blockout.png (Ctrl+S)", EditorStyles.toolbarButton)) Enregistrer();
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            outil = (Outil)GUILayout.Toolbar((int)outil, new[] { "Pinceau", "Trait droit", "Rectangle", "Gomme" }, GUILayout.Width(320f));
            taillePinceau = EditorGUILayout.Slider(new GUIContent("Taille (px)", "La largeur du pinceau et des traits, en pixels de l'image. Une route principale fait 8 m : à toi de la faire assez large par rapport aux bâtiments."), taillePinceau, 1f, 60f);
            zoom = EditorGUILayout.Slider("Zoom", zoom, 0.25f, 4f, GUILayout.Width(220f));
            opaciteReference = EditorGUILayout.Slider("Référence", opaciteReference, 0.2f, 1f, GUILayout.Width(220f));
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            GUILayout.Label("Pré-remplir d'après l'image :", EditorStyles.miniLabel, GUILayout.Width(160f));
            if (GUILayout.Button("Eau (bleu-vert)", GUILayout.Width(120f))) PreRemplir(ClasseBlockout.Eau, Eau);
            if (GUILayout.Button("Forêt (sombre)", GUILayout.Width(120f))) PreRemplir(ClasseBlockout.Foret, Foret);
            GUILayout.Label("Puis corrige à la gomme. Les routes et les quartiers, c'est au pinceau : trait droit pour une route, rectangle pour un quartier.", EditorStyles.wordWrappedMiniLabel);
            EditorGUILayout.EndHorizontal();
        }

        void DessinerPalette()
        {
            EditorGUILayout.BeginHorizontal();
            var classes = GenerateurBlockout.Classes;
            for (int i = 1; i < classes.Length; i++)
            {
                var c = classes[i];
                var couleur = CouleurDe(c.classe);
                var style = new GUIStyle(GUI.skin.button) { fontStyle = classeActive == i ? FontStyle.Bold : FontStyle.Normal };
                style.normal.textColor = Luminance(couleur) > 0.5f ? Color.black : Color.white;
                var fond = GUI.backgroundColor;
                GUI.backgroundColor = classeActive == i ? couleur : Color.Lerp(couleur, Color.gray, 0.35f);
                if (GUILayout.Button(c.nom, style, GUILayout.Height(24f)))
                {
                    classeActive = i;
                    if (outil == Outil.Gomme) outil = Outil.Pinceau;
                }
                GUI.backgroundColor = fond;
            }
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.LabelField(GenerateurBlockout.Classes[classeActive].aPeindre, EditorStyles.miniLabel);
        }

        void DessinerImage()
        {
            defilement = EditorGUILayout.BeginScrollView(defilement);
            var cadre = GUILayoutUtility.GetRect(largeur * zoom, hauteur * zoom, GUILayout.ExpandWidth(false), GUILayout.ExpandHeight(false));
            var e = Event.current;
            if (e.type == EventType.Repaint)
            {
                EditorGUI.DrawRect(cadre, new Color(0.15f, 0.15f, 0.15f));
                var teinte = GUI.color;
                GUI.color = new Color(1f, 1f, 1f, opaciteReference);
                GUI.DrawTexture(cadre, reference, ScaleMode.StretchToFill);
                GUI.color = teinte;
                if (!calqueAJour)
                {
                    calque.SetPixels32(pixels);
                    calque.Apply(false);
                    calqueAJour = true;
                }
                GUI.DrawTexture(cadre, calque, ScaleMode.StretchToFill, true);
                // Le trait ou le rectangle en cours.
                if (depart.HasValue && cadre.Contains(e.mousePosition))
                {
                    Vector2 a = VersEcran(cadre, depart.Value), b = e.mousePosition;
                    Handles.color = CouleurDe(GenerateurBlockout.Classes[classeActive].classe);
                    if (outil == Outil.Rectangle) Handles.DrawSolidRectangleWithOutline(new[] { new Vector3(a.x, a.y), new Vector3(b.x, a.y), new Vector3(b.x, b.y), new Vector3(a.x, b.y) }, new Color(1f, 1f, 1f, 0.15f), Handles.color);
                    else Handles.DrawAAPolyLine(Mathf.Max(1f, taillePinceau * zoom), new Vector3(a.x, a.y), new Vector3(b.x, b.y));
                }
                // Le curseur : la taille du pinceau.
                if (cadre.Contains(e.mousePosition) && (outil == Outil.Pinceau || outil == Outil.Gomme))
                {
                    Handles.color = Color.white;
                    Handles.DrawWireDisc(new Vector3(e.mousePosition.x, e.mousePosition.y, 0f), Vector3.forward, taillePinceau * zoom / 2f);
                }
            }
            GererSouris(cadre, e);
            EditorGUILayout.EndScrollView();
            if (e.type == EventType.MouseMove) Repaint();
        }

        Vector2 VersImage(Rect cadre, Vector2 ecran) => new Vector2((ecran.x - cadre.x) / zoom, (ecran.y - cadre.y) / zoom);
        Vector2 VersEcran(Rect cadre, Vector2 image) => new Vector2(cadre.x + image.x * zoom, cadre.y + image.y * zoom);

        void GererSouris(Rect cadre, Event e)
        {
            // Raccourcis.
            if (e.type == EventType.KeyDown && e.control)
            {
                if (e.keyCode == KeyCode.Z) { Annuler(); e.Use(); return; }
                if (e.keyCode == KeyCode.S) { Enregistrer(); e.Use(); return; }
            }
            if (e.button != 0) return;
            var p = VersImage(cadre, e.mousePosition);
            switch (e.type)
            {
                case EventType.MouseDown:
                    if (!cadre.Contains(e.mousePosition)) return;
                    Sauvegarder();
                    if (outil == Outil.Pinceau || outil == Outil.Gomme)
                    {
                        Disque(p, outil == Outil.Gomme ? (Color32?)null : CouleurActive());
                        dernier = p;
                    }
                    else depart = p;
                    e.Use();
                    Repaint();
                    break;
                case EventType.MouseDrag:
                    if (outil == Outil.Pinceau || outil == Outil.Gomme)
                    {
                        if (!cadre.Contains(e.mousePosition) && !modifie) return;
                        Segment(dernier, p, outil == Outil.Gomme ? (Color32?)null : CouleurActive());
                        dernier = p;
                    }
                    e.Use();
                    Repaint();
                    break;
                case EventType.MouseUp:
                    if (depart.HasValue)
                    {
                        if (outil == Outil.Trait) Segment(depart.Value, p, CouleurActive());
                        else if (outil == Outil.Rectangle) Rectangle(depart.Value, p, CouleurActive());
                        depart = null;
                        e.Use();
                        Repaint();
                    }
                    break;
            }
        }

        // ───────────────────────── Peindre ─────────────────────────

        Color32 CouleurActive() => CouleurDe(GenerateurBlockout.Classes[classeActive].classe);

        // La couleur de la légende pour une classe (celle que le générateur reconnaîtra), sinon celle par défaut.
        Color32 CouleurDe(ClasseBlockout classe)
        {
            foreach (var entree in legende)
                if (entree.classe == classe.ToString() && ColorUtility.TryParseHtmlString(entree.couleur ?? "", out var couleur)) return couleur;
            return ColorUtility.TryParseHtmlString(GenerateurBlockout.Infos(classe).couleurParDefaut, out var defaut) ? (Color32)defaut : new Color32(255, 255, 255, 255);
        }

        static float Luminance(Color c) => 0.3f * c.r + 0.59f * c.g + 0.11f * c.b;

        void Poser(int x, int y, Color32? couleur)
        {
            if (x < 0 || y < 0 || x >= largeur || y >= hauteur) return;
            pixels[x + (hauteur - 1 - y) * largeur] = couleur ?? new Color32(0, 0, 0, 0);   // les lignes de texture partent du bas
        }

        void Disque(Vector2 centre, Color32? couleur)
        {
            float r = Mathf.Max(0.5f, taillePinceau / 2f);
            int x0 = Mathf.FloorToInt(centre.x - r), x1 = Mathf.CeilToInt(centre.x + r), y0 = Mathf.FloorToInt(centre.y - r), y1 = Mathf.CeilToInt(centre.y + r);
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                    if ((x + 0.5f - centre.x) * (x + 0.5f - centre.x) + (y + 0.5f - centre.y) * (y + 0.5f - centre.y) <= r * r) Poser(x, y, couleur);
            calqueAJour = false;
            modifie = true;
        }

        void Segment(Vector2 a, Vector2 b, Color32? couleur)
        {
            float longueur = Vector2.Distance(a, b);
            int pas = Mathf.Max(1, Mathf.CeilToInt(longueur / Mathf.Max(0.5f, taillePinceau / 4f)));
            for (int i = 0; i <= pas; i++) Disque(Vector2.Lerp(a, b, i / (float)pas), couleur);
        }

        void Rectangle(Vector2 a, Vector2 b, Color32 couleur)
        {
            int x0 = Mathf.FloorToInt(Mathf.Min(a.x, b.x)), x1 = Mathf.CeilToInt(Mathf.Max(a.x, b.x)), y0 = Mathf.FloorToInt(Mathf.Min(a.y, b.y)), y1 = Mathf.CeilToInt(Mathf.Max(a.y, b.y));
            for (int y = y0; y < y1; y++)
                for (int x = x0; x < x1; x++)
                    Poser(x, y, couleur);
            calqueAJour = false;
            modifie = true;
        }

        // Pré-remplit une classe là où la couleur de la référence correspond (sans écraser ce qui est déjà peint).
        void PreRemplir(ClasseBlockout classe, Func<Color32, bool> test)
        {
            Sauvegarder();
            var source = reference.GetPixels32();
            var couleur = CouleurDe(classe);
            int n = 0;
            for (int i = 0; i < source.Length; i++)
                if (pixels[i].a == 0 && test(source[i])) { pixels[i] = couleur; n++; }
            // Les petites taches isolées (moins de 30 px) sont enlevées.
            Nettoyer(couleur, 30);
            calqueAJour = false;
            modifie = true;
            ShowNotification(new GUIContent($"{GenerateurBlockout.Infos(classe).nom} : {n} px pré-remplis. Corrige à la gomme si besoin."));
        }

        static bool Eau(Color32 c) => c.b > 55 && c.b < 160 && c.b > c.r + 15 && c.b >= c.g - 8 && c.b < c.g + 60;
        static bool Foret(Color32 c) => Mathf.Max(c.r, Mathf.Max(c.g, c.b)) < 75 && c.g >= c.r - 2 && c.g >= c.b - 10;

        // Enlève les composantes d'une couleur de moins de « minimum » pixels.
        void Nettoyer(Color32 couleur, int minimum)
        {
            var vu = new bool[pixels.Length];
            var file = new Queue<int>();
            var cellules = new List<int>();
            for (int depart = 0; depart < pixels.Length; depart++)
            {
                if (vu[depart] || !Meme(pixels[depart], couleur)) continue;
                cellules.Clear();
                file.Enqueue(depart);
                vu[depart] = true;
                while (file.Count > 0)
                {
                    int k = file.Dequeue();
                    cellules.Add(k);
                    int x = k % largeur, y = k / largeur;
                    foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                    {
                        int nx = x + dx, ny = y + dy;
                        if (nx < 0 || ny < 0 || nx >= largeur || ny >= hauteur) continue;
                        int nk = nx + ny * largeur;
                        if (!vu[nk] && Meme(pixels[nk], couleur)) { vu[nk] = true; file.Enqueue(nk); }
                    }
                }
                if (cellules.Count < minimum) foreach (int k in cellules) pixels[k] = new Color32(0, 0, 0, 0);
            }
        }

        static bool Meme(Color32 a, Color32 b) => a.a > 0 && a.r == b.r && a.g == b.g && a.b == b.b;

        // ───────────────────────── Annuler, enregistrer ─────────────────────────

        void Sauvegarder()
        {
            annulations.Push((Color32[])pixels.Clone());
            while (annulations.Count > 20)
            {
                // La pile n'a pas de « retirer le fond » : on la reconstruit sans son élément le plus ancien.
                var garde = annulations.ToArray();
                annulations.Clear();
                for (int i = garde.Length - 2; i >= 0; i--) annulations.Push(garde[i]);
            }
        }

        void Annuler()
        {
            if (annulations.Count == 0) return;
            pixels = annulations.Pop();
            calqueAJour = false;
            modifie = true;
            Repaint();
        }

        void Enregistrer()
        {
            var sortie = new Texture2D(largeur, hauteur, TextureFormat.RGB24, false);
            var couleurs = new Color32[pixels.Length];
            for (int i = 0; i < pixels.Length; i++) couleurs[i] = pixels[i].a > 0 ? new Color32(pixels[i].r, pixels[i].g, pixels[i].b, 255) : new Color32(255, 255, 255, 255);
            sortie.SetPixels32(couleurs);
            sortie.Apply();
            Dossiers.Creer(Dossiers.DossierCarte(nomCarte));
            File.WriteAllBytes(cheminBlockout, sortie.EncodeToPNG());
            DestroyImmediate(sortie);
            AssetDatabase.ImportAsset(cheminBlockout);
            modifie = false;
            ShowNotification(new GUIContent("blockout.png enregistré : le blockout se régénère dans la fenêtre Cartographe."));
        }
    }
}

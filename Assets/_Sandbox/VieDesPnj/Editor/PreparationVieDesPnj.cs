using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // Prototype des PNJ, étape « apparence » (Docs/Pnj.md) : « Ranch > PNJ > Préparer l'essai des apparences ».
    //  1. copie les pièces du pack (D:\Blender\Projects\MyRanch\Personnages\Parts, FBX tels quels) dans Assets/_Sandbox/VieDesPnj/Pieces ;
    //  2. règle leur import (Generic, sans animation, matériau du joueur JoueurCouleurs à la place du chrome du FBX) ;
    //  3. crée le catalogue (une fois ; ne remplit que les listes vides) ;
    //  4. crée le prefab PnjModulaire (une fois, jamais écrasé) : le squelette du joueur (Joueur.fbx) sans ses habits, son Animator
    //     (JoueurCorps.controller, lu sans être modifié), ApparencePnj et MorphologiePnj ;
    //  5. refait la scène d'essai VieDesPnj_Essai (à côté de la scène ouverte, qui n'est pas touchée) : 12 PNJ, une caméra libre.
    // Rien du jeu n'est modifié.
    public static class PreparationVieDesPnj
    {
        const string Racine = "Assets/_Sandbox/VieDesPnj";
        const string DossierPieces = Racine + "/Pieces";
        const string Source = @"D:\Blender\Projects\MyRanch\Personnages\Parts";
        const string CheminCatalogue = Racine + "/CataloguePiecesPnj.asset";
        const string CheminPrefab = Racine + "/Prefabs/PnjModulaire.prefab";
        const string CheminScene = "Assets/Ranch/Scenes/Essais/VieDesPnj_Essai.unity";
        const string CheminFbxJoueur = "Assets/Ranch/Modeles/Joueur/Joueur.fbx";
        const string CheminControleur = "Assets/Ranch/Modeles/Joueur/JoueurCorps.controller";
        const string CheminMateriau = "Assets/Ranch/Genere/Materiaux/JoueurCouleurs.mat";
        const string MateriauDuFbx = "M_Main_colors";
        // dans userData : l'import de cette pièce est déjà réglé (v2 : pièces réexportées de Blender avec les formes du corps ;
        // v3 : TOUT matériau de la pièce remplacé par celui du joueur, quel que soit son nom — « M_Main_colors.109 » restait blanc ;
        // v4 : Read/Write activé — sans lui, Unity libère les données des maillages et les couleurs écrites en jeu étaient perdues ou
        // jamais écrites : les PNJ gardaient les couleurs du pack, 2026-11-09)
        const string Marque = "VieDesPnj-import-4";

        [OutilRanch("Ranch/PNJ/Préparer l'essai des apparences")]
        public static void Preparer()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("PNJ : sortir du mode Play avant de préparer l'essai.");
                return;
            }
            var materiau = AssetDatabase.LoadAssetAtPath<Material>(CheminMateriau);
            var controleur = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(CheminControleur);
            var fbxJoueur = AssetDatabase.LoadAssetAtPath<GameObject>(CheminFbxJoueur);
            if (!materiau || !controleur || !fbxJoueur)
            {
                Debug.LogError($"PNJ : il manque le modèle du joueur ({CheminFbxJoueur}, {CheminControleur}, {CheminMateriau}) : lancer d'abord « Joueur : importer le modèle animé ».");
                return;
            }
            if (!CopierPieces()) return;
            ReglerImport(materiau);
            var catalogue = Catalogue();
            ReposDuJoueur(fbxJoueur, catalogue);
            PreparerCouleurs(catalogue);
            var prefab = Prefab(fbxJoueur, controleur, catalogue);
            if (!prefab) return;
            ConstruireScene(prefab);
            Debug.Log($"PNJ : essai des apparences prêt -> {CheminScene} (ouvrir la scène, Play ; R : nouvelles tenues).");
        }

        static bool CopierPieces()
        {
            Directory.CreateDirectory(DossierPieces);
            int copiees = 0;
            if (Directory.Exists(Source))
            {
                foreach (var fichier in Directory.GetFiles(Source, "*.fbx"))
                {
                    string cible = Path.Combine(DossierPieces, Path.GetFileName(fichier));
                    if (File.Exists(cible)) continue;
                    File.Copy(fichier, cible);
                    copiees++;
                }
            }
            if (copiees > 0) AssetDatabase.Refresh();
            bool vide = !Directory.GetFiles(DossierPieces, "*.fbx").Any();
            if (vide) Debug.LogError($"PNJ : aucune pièce trouvée dans {Source}.");
            else if (copiees > 0) Debug.Log($"PNJ : {copiees} pièces copiées dans {DossierPieces}.");
            return !vide;
        }

        static void ReglerImport(Material materiau)
        {
            var aRegler = Directory.GetFiles(DossierPieces, "*.fbx")
                .Select(f => f.Replace('\\', '/'))
                .Select(f => AssetImporter.GetAtPath(f) as ModelImporter)
                .Where(i => i != null && i.userData != Marque)
                .ToList();
            if (aRegler.Count == 0) return;
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (var importeur in aRegler)
                {
                    importeur.animationType = ModelImporterAnimationType.Generic;
                    importeur.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
                    importeur.importAnimation = false;
                    importeur.importNormals = ModelImporterNormals.Import;   // facettes plates du pack
                    importeur.isReadable = true;          // le PNJ copie et modifie le maillage en jeu (liaisons, couleurs des sommets)
                    importeur.importBlendShapes = true;   // formes du corps (toutes les pièces) et du visage (têtes)
                    importeur.importBlendShapeNormals = ModelImporterNormals.None;   // les normales de base : facettes plates gardées
                    importeur.importCameras = false;
                    importeur.importLights = false;
                    importeur.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), MateriauDuFbx), materiau);
                    foreach (var interne in AssetDatabase.LoadAllAssetsAtPath(importeur.assetPath).OfType<Material>())
                        importeur.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), interne.name), materiau);
                    importeur.userData = Marque;
                    importeur.SaveAndReimport();
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }
            Debug.Log($"PNJ : import réglé pour {aRegler.Count} pièces.");
        }

        static CataloguePiecesPnj Catalogue()
        {
            var catalogue = AssetDatabase.LoadAssetAtPath<CataloguePiecesPnj>(CheminCatalogue);
            if (!catalogue)
            {
                catalogue = ScriptableObject.CreateInstance<CataloguePiecesPnj>();
                AssetDatabase.CreateAsset(catalogue, CheminCatalogue);
            }
            // Les « _0 » du pack (Torso_0, Legs_0, Shoes_0) sont de la peau nue : pas tirés.
            GameObject[] Pieces(string prefixe) => Directory.GetFiles(DossierPieces, prefixe + "*.fbx")
                .Select(f => f.Replace('\\', '/'))
                .Where(f => !Path.GetFileNameWithoutExtension(f).EndsWith("_0"))
                .OrderBy(f => f)
                .Select(f => AssetDatabase.LoadAssetAtPath<GameObject>(f))
                .Where(g => g)
                .ToArray();
            bool Vide(GameObject[] l) => l == null || l.Length == 0;
            if (Vide(catalogue.tetes)) catalogue.tetes = Pieces("Head_");
            if (Vide(catalogue.hauts)) catalogue.hauts = Pieces("Torso_");
            if (Vide(catalogue.pantalons)) catalogue.pantalons = Pieces("Legs_");
            if (Vide(catalogue.chaussures)) catalogue.chaussures = Pieces("Shoes_");
            if (Vide(catalogue.chapeaux)) catalogue.chapeaux = Pieces("Hat_");
            if (Vide(catalogue.cheveux)) catalogue.cheveux = Pieces("Hair_");
            if (Vide(catalogue.barbes)) catalogue.barbes = Pieces("Beard_");
            if (Vide(catalogue.lunettes)) catalogue.lunettes = Pieces("Glasses_");
            // les chapeaux de cowboy validés de Benjamin (export_chapeaux_pnj.py)
            if (Vide(catalogue.chapeauxCowboy)) catalogue.chapeauxCowboy = Pieces("ChapeauCowboy_");
            EditorUtility.SetDirty(catalogue);
            AssetDatabase.SaveAssets();
            return catalogue;
        }

        const string CheminPaletteJoueur = "Assets/Ranch/Modeles/Joueur/Joueur_Couleurs.png";
        const string CheminPalettePnj = Racine + "/PalettePnj.png";
        const string CheminMateriauPnj = Racine + "/PnjCouleurs.mat";

        static Color C(string hex) => ColorUtility.TryParseHtmlString(hex, out var c) ? c : Color.magenta;
        static Color[] Liste(params string[] hex) => hex.Select(C).ToArray();

        // Couleurs (2026-11-09, choix de Benjamin : large palette de peaux, couleurs selon la pièce). Copie LISIBLE de la palette du joueur
        // (celle du joueur n'est pas touchée), matériau à couleurs de sommets (Ranch/CouleurSommets, celui du cheval), listes de départ :
        // ne remplit que ce qui est vide (ses réglages dans le catalogue sont gardés).
        static void PreparerCouleurs(CataloguePiecesPnj catalogue)
        {
            if (!File.Exists(CheminPalettePnj)) AssetDatabase.CopyAsset(CheminPaletteJoueur, CheminPalettePnj);
            var importeur = AssetImporter.GetAtPath(CheminPalettePnj) as TextureImporter;
            if (importeur != null && !importeur.isReadable)
            {
                importeur.isReadable = true;
                importeur.filterMode = FilterMode.Point;
                importeur.mipmapEnabled = false;
                importeur.textureCompression = TextureImporterCompression.Uncompressed;
                importeur.SaveAndReimport();
            }
            var materiau = AssetDatabase.LoadAssetAtPath<Material>(CheminMateriauPnj);
            if (!materiau)
            {
                var shader = Shader.Find("Ranch/CouleurSommets");
                if (!shader) { Debug.LogError("PNJ : shader Ranch/CouleurSommets introuvable."); return; }
                materiau = new Material(shader) { name = "PnjCouleurs" };
                materiau.SetFloat("_Lissage", 0.12f);
                AssetDatabase.CreateAsset(materiau, CheminMateriauPnj);
            }
            if (!catalogue.palette) catalogue.palette = AssetDatabase.LoadAssetAtPath<Texture2D>(CheminPalettePnj);
            if (!catalogue.materiauCouleurs) catalogue.materiauCouleurs = materiau;

            bool Vide(Color[] l) => l == null || l.Length == 0;
            // Les 6 teintes de peau données par Benjamin (2026-11-09, image de référence), de la plus claire à la plus foncée. Remplacent
            // mes 7 premières (elles ne sont remplacées que si la liste est vide ou encore la mienne).
            var mesPeaux = Liste("#F6D9C6", "#EFC4A4", "#DDA982", "#C08A62", "#9A6643", "#714630", "#4B2E20");
            bool CommeLesMiennes = catalogue.peaux != null && catalogue.peaux.Length == mesPeaux.Length
                && catalogue.peaux.Zip(mesPeaux, (a, b) => Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) < 0.01f).All(x => x);
            if (Vide(catalogue.peaux) || CommeLesMiennes)
                catalogue.peaux = Liste("#F8D2BB", "#EFBA9A", "#D69E7B", "#C08B6B", "#88593D", "#6F4932", "#78412C");   // + #78412C (Benjamin)

            // la peau et les cheveux du pack, mesurés dans la palette (la couleur la plus fréquente d'une tête, d'une pièce de cheveux)
            var palette = AssetDatabase.LoadAssetAtPath<Texture2D>(CheminPalettePnj);
            if (palette && palette.isReadable)
            {
                catalogue.peauDuPack = PlusFrequente(catalogue.tetes, palette);
                catalogue.cheveuxDuPack = PlusFrequente(catalogue.cheveux, palette);
                Debug.Log($"PNJ : peau du pack #{ColorUtility.ToHtmlStringRGB(catalogue.peauDuPack)}, cheveux du pack #{ColorUtility.ToHtmlStringRGB(catalogue.cheveuxDuPack)} (mesurées dans la palette).");
            }
            else Debug.LogError("PNJ : la palette des PNJ n'est pas lisible : peau et cheveux du pack non mesurés.");
            // noir, bruns, châtain, blonds, roux, gris, blanc
            if (Vide(catalogue.couleursCheveux)) catalogue.couleursCheveux = Liste("#1E1A18", "#3A2A20", "#5A3E2B", "#7A5536", "#A07C4E", "#CBAA6E", "#8E4224", "#8A8782", "#D2CEC6");
            // peaux foncées (à partir de la 5e teinte) : noir surtout, bruns foncés, gris, blanc (le noir compte double)
            if (Vide(catalogue.couleursCheveuxPeauFoncee)) catalogue.couleursCheveuxPeauFoncee = Liste("#1E1A18", "#1E1A18", "#2A211C", "#3A2A20", "#8A8782", "#D2CEC6");
            // chemises et vestes de ranch : brique, bordeaux, jean, marine, olive, kaki, beige, blanc cassé, gris, noir, brun, moutarde
            if (Vide(catalogue.couleursHauts)) catalogue.couleursHauts = Liste("#8A3B2E", "#6B2A2E", "#4A6A8A", "#2E3A55", "#5B6337", "#8A7F5A", "#C8B48C", "#E4DED0", "#7D7D7B", "#2B2B2B", "#6B4A33", "#B08A3A");
            // jeans (bleu, foncé, délavé), toile beige, kaki, brun, noir, gris
            if (Vide(catalogue.couleursPantalons)) catalogue.couleursPantalons = Liste("#3F5A7A", "#2C3A4F", "#6D87A3", "#B9A77F", "#7F7656", "#5A4433", "#2A2A2A", "#5F5F5D");
            // cuir brun, noir, beige, brun clair, gris
            if (Vide(catalogue.couleursChaussures)) catalogue.couleursChaussures = Liste("#5B3B25", "#222222", "#A58A64", "#8A6440", "#6A6A68");
            // noir, brun, beige, gris, brique, olive, marine, blanc cassé
            if (Vide(catalogue.couleursChapeaux)) catalogue.couleursChapeaux = Liste("#262626", "#5E4430", "#BFA77E", "#7A7A78", "#8A3B2E", "#5B6337", "#2E3A55", "#E4DED0");
            PreparerMetaux(catalogue);
            EditorUtility.SetDirty(catalogue);
            AssetDatabase.SaveAssets();
        }

        // Les métaux des chapeaux de cowboy, valeurs lues dans HatsCowBoy.blend le 2026-11-09 : (nom, couleur, métal, rugosité Blender).
        static readonly (string nom, string couleur, float metal, float rugosite)[] Metaux =
        {
            ("argent vif", "#95908A", 0.65f, 0.32f), ("argent", "#BDB8AE", 0.45f, 0.42f),
            ("argent sombre", "#3F3B37", 0.35f, 0.50f), ("or", "#D2A23C", 0.85f, 0.22f),
        };

        // Un matériau URP Lit par métal (créé une fois, jamais écrasé : ses réglages sont à Benjamin) ; la liste du catalogue n'est remplie
        // que si elle est vide.
        static void PreparerMetaux(CataloguePiecesPnj catalogue)
        {
            if (catalogue.metauxChapeaux != null && catalogue.metauxChapeaux.Length > 0) return;
            var liste = new List<CataloguePiecesPnj.Metal>();
            foreach (var (nom, hex, metal, rugosite) in Metaux)
            {
                string chemin = $"{Racine}/PnjMetal_{nom.Replace(' ', '_')}.mat";
                var materiau = AssetDatabase.LoadAssetAtPath<Material>(chemin);
                if (!materiau)
                {
                    materiau = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "PnjMetal_" + nom };
                    materiau.SetColor("_BaseColor", C(hex));
                    materiau.SetFloat("_Metallic", metal);
                    materiau.SetFloat("_Smoothness", 1f - rugosite);   // URP : lissé = 1 - rugosité de Blender
                    AssetDatabase.CreateAsset(materiau, chemin);
                }
                liste.Add(new CataloguePiecesPnj.Metal { nom = nom, couleur = C(hex), materiau = materiau });
            }
            catalogue.metauxChapeaux = liste.ToArray();
        }

        // La couleur de palette la plus fréquente (par sommet) sur la première pièce de la liste.
        static Color PlusFrequente(GameObject[] pieces, Texture2D palette)
        {
            var piece = pieces != null && pieces.Length > 0 ? pieces[0] : null;
            var rendu = piece ? piece.GetComponentInChildren<SkinnedMeshRenderer>(true) : null;
            if (!rendu || !rendu.sharedMesh) return Color.clear;
            var comptes = new Dictionary<Color32, int>();
            foreach (var uv in rendu.sharedMesh.uv)
            {
                int x = Mathf.Clamp(Mathf.FloorToInt(Mathf.Repeat(uv.x, 1f) * palette.width), 0, palette.width - 1);
                int y = Mathf.Clamp(Mathf.FloorToInt(Mathf.Repeat(uv.y, 1f) * palette.height), 0, palette.height - 1);
                Color32 c = palette.GetPixel(x, y);
                comptes[c] = comptes.TryGetValue(c, out int n) ? n + 1 : 1;
            }
            return comptes.Count == 0 ? Color.clear : (Color)comptes.OrderByDescending(kv => kv.Value).First().Key;
        }

        // La vraie pose de repos de chaque os, dans le repère du modèle, tirée des maillages du joueur : os au repos = maillage × liaison⁻¹.
        // (La pose de départ du FBX est la 1re image d'Idle, pas le repos.) Rangée dans le catalogue : c'est une donnée calculée, refaite
        // à chaque lancement ; le prefab n'est pas touché.
        static void ReposDuJoueur(GameObject fbxJoueur, CataloguePiecesPnj catalogue)
        {
            var copie = Object.Instantiate(fbxJoueur, Vector3.zero, Quaternion.identity);
            try
            {
                var versModele = copie.transform.worldToLocalMatrix;
                var repos = new Dictionary<string, Matrix4x4>();
                foreach (var rendu in copie.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    var liaisons = rendu.sharedMesh.bindposes;
                    var os = rendu.bones;
                    var maillage = versModele * rendu.transform.localToWorldMatrix;
                    for (int i = 0; i < os.Length && i < liaisons.Length; i++)
                        if (os[i] && !repos.ContainsKey(os[i].name)) repos[os[i].name] = maillage * liaisons[i].inverse;
                }
                catalogue.osAuRepos = repos.Keys.ToArray();
                catalogue.reposDesOs = repos.Values.ToArray();
                EditorUtility.SetDirty(catalogue);
                AssetDatabase.SaveAssets();

                // écart entre la pose de départ du FBX et le vrai repos, pour le journal
                float pire = 0f; string osPire = "";
                foreach (var t in copie.GetComponentsInChildren<Transform>(true))
                    if (repos.TryGetValue(t.name, out var m))
                    {
                        float d = Vector3.Distance((versModele * t.localToWorldMatrix).GetColumn(3), m.GetColumn(3));
                        if (d > pire) { pire = d; osPire = t.name; }
                    }
                Debug.Log($"PNJ : pose de repos du squelette rangée dans le catalogue ({repos.Count} os). Écart max avec la pose de départ du FBX : {pire * 100f:F1} cm ({osPire}).");
            }
            finally
            {
                Object.DestroyImmediate(copie);
            }
        }

        static GameObject Prefab(GameObject fbxJoueur, RuntimeAnimatorController controleur, CataloguePiecesPnj catalogue)
        {
            var existant = AssetDatabase.LoadAssetAtPath<GameObject>(CheminPrefab);
            if (existant) return existant;   // jamais écrasé : ses réglages sont à Benjamin
            Directory.CreateDirectory(Path.GetDirectoryName(CheminPrefab));
            AssetDatabase.Refresh();

            var racine = new GameObject("PnjModulaire");
            try
            {
                var modele = Object.Instantiate(fbxJoueur, racine.transform);
                modele.name = "Modele";
                modele.transform.localPosition = Vector3.zero;
                modele.transform.localRotation = Quaternion.identity;

                // Les habits du joueur sont retirés : seul reste le squelette, que les pièces viennent habiller.
                var habits = modele.GetComponentsInChildren<SkinnedMeshRenderer>(true).Select(r => r.gameObject).ToList();
                foreach (var habit in habits) Object.DestroyImmediate(habit);

                var animator = modele.GetComponent<Animator>();
                if (!animator) animator = modele.AddComponent<Animator>();
                animator.runtimeAnimatorController = controleur;
                animator.applyRootMotion = false;
                // pas CullUpdateTransforms : le squelette nu n'a aucun maillage au démarrage, l'Animator se croyait invisible
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

                // Face à +Z, comme le joueur : le bout du pied est devant la cheville.
                var pied = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
                var orteils = animator.GetBoneTransform(HumanBodyBones.LeftToes);
                if (pied && orteils && racine.transform.InverseTransformPoint(orteils.position).z < racine.transform.InverseTransformPoint(pied.position).z)
                    modele.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);

                var apparence = racine.AddComponent<ApparencePnj>();
                var so = new SerializedObject(apparence);
                so.FindProperty("catalogue").objectReferenceValue = catalogue;
                so.FindProperty("modele").objectReferenceValue = modele.transform;
                so.ApplyModifiedPropertiesWithoutUndo();

                var morphologie = racine.AddComponent<MorphologiePnj>();
                so = new SerializedObject(morphologie);
                so.FindProperty("modele").objectReferenceValue = modele.transform;
                so.ApplyModifiedPropertiesWithoutUndo();

                var prefab = PrefabUtility.SaveAsPrefabAsset(racine, CheminPrefab);
                Debug.Log($"PNJ : prefab créé -> {CheminPrefab}");
                return prefab;
            }
            finally
            {
                Object.DestroyImmediate(racine);
            }
        }

        // La scène d'essai est refaite à chaque fois (rien n'y est réglé à la main), construite à côté de la scène ouverte puis refermée.
        static void ConstruireScene(GameObject prefab)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(CheminScene));
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            var avant = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            EditorSceneManager.SetActiveScene(scene);
            try
            {
                var sol = GameObject.CreatePrimitive(PrimitiveType.Plane);
                sol.name = "Sol";
                sol.transform.localScale = Vector3.one * 4f;
                sol.GetComponent<Renderer>().sharedMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit"))
                    { name = "Sol essai PNJ", color = new Color(0.42f, 0.45f, 0.33f) };

                var soleil = new GameObject("Soleil").AddComponent<Light>();
                soleil.type = LightType.Directional;
                soleil.intensity = 1.2f;
                soleil.color = new Color(1f, 0.96f, 0.88f);
                soleil.shadows = LightShadows.Soft;
                soleil.transform.rotation = Quaternion.Euler(42f, 150f, 0f);

                var ambiance = new GameObject("Ambiance du jeu");
                var volume = ambiance.AddComponent<UnityEngine.Rendering.Volume>();
                volume.isGlobal = true;
                volume.sharedProfile = AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.VolumeProfile>("Assets/Ranch/Genere/Ambiance.asset");
                RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = new Color(0.55f, 0.62f, 0.76f);
                RenderSettings.ambientEquatorColor = new Color(0.42f, 0.42f, 0.4f);
                RenderSettings.ambientGroundColor = new Color(0.2f, 0.18f, 0.15f);

                var camera = new GameObject("Camera libre") { tag = "MainCamera" }.AddComponent<Camera>();
                camera.transform.SetPositionAndRotation(new Vector3(0f, 1.6f, -5.5f), Quaternion.Euler(8f, 0f, 0f));
                UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(camera).renderPostProcessing = true;
                camera.gameObject.AddComponent<EssaiApparencePnj>();

                // 2 rangs de 6, tournés vers la caméra ; le rang du fond marche sur place
                var groupe = new GameObject("PNJ").transform;
                for (int rang = 0; rang < 2; rang++)
                    for (int i = 0; i < 6; i++)
                    {
                        var pnj = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                        pnj.transform.SetParent(groupe, false);
                        pnj.name = $"Pnj {rang * 6 + i + 1}";
                        pnj.transform.SetPositionAndRotation(new Vector3((i - 2.5f) * 1.3f, 0f, rang * 2.5f), Quaternion.Euler(0f, 180f, 0f));
                    }

                EditorSceneManager.SaveScene(scene, CheminScene);
            }
            finally
            {
                if (avant.IsValid()) EditorSceneManager.SetActiveScene(avant);
                EditorSceneManager.CloseScene(scene, true);
            }
            AssetDatabase.Refresh();
        }
    }
}
